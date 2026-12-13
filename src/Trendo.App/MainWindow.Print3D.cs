using System.Text.Json;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Trendo.Core;
using Trendo.Core.Print3D;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>N24 Trendo 3D-Druck mit Bambu Lab: Datei aus Trendo CAD oder vom PC, für den Drucker vorbereiten (Bambu Studio im Hintergrund), Drucker im Heimnetz mit
/// Status, Kamera und Fortschritt. Ein Druck startet nur nach ausdrücklicher Bestätigung – der Drucker heizt auf und bewegt sich.
/// T-0819: Statusmeldungen und Kamerabilder bauen die Seite nicht mehr neu (siehe MainWindow.Print3DLive.cs).</summary>
public partial class MainWindow
{
    public string? PrintFile { get; private set; }
    public BambuPrinter? Printer { get; private set; }
    public BambuStatus? PrinterStatus => _bambu?.Status;
    public bool PrintConfirmOpen { get; private set; }
    private BambuClient? _bambu;
    private string _prMsg = "", _prCodeDraft = "";
    private byte[]? _prCamera;
    /// <summary>T-0819: Hat der Drucker auf einen Steuerbefehl sichtbar reagiert? (je Seriennummer; fehlt = noch nicht probiert)</summary>
    readonly Dictionary<string, bool> _prDevOk = [];

    private void InitPrint3D()
    {
        _showMap["3d-druck"] = PrintPageView;
        PageModules["3d-druck"] = "CORE-05";
        ExtraPages.Add(("Trendo 3D-Druck", "3d-druck", ["3d-druck", "3d druck", "drucken 3d", "bambu", "bambu lab", "slicer", "filament", "drucker a1", "p1s", "x1"]));
        Printer = LoadPrinter();
        Closing += (_, _) => { ClosePrint3D(); WinNotify.RemoveAll(); }; // T-0819 (L1, L5)
    }

    bool _closingWindow3d;

    /// <summary>T-0819 (L1): Beim Schließen des Fensters alles des 3D-Druck-Studios beenden: offene Einstellungen speichern, Browser und Zeitgeber,
    /// laufendes Vorbereiten (der Slicer wird samt Unterprozessen beendet) und alle Druckerverbindungen.</summary>
    public void ClosePrint3D()
    {
        _closingWindow3d = true; _prUserDisconnect = true;
        FlushPrintPrefs();
        PrintBrowserClose();
        _prLiveTimer?.Stop(); _prLiveTimer = null; _prLive = false;
        _prScaleTimer?.Stop();
        try { _prSliceCts?.Cancel(); } catch (ObjectDisposedException) { }
        var clients = _fleet.Values.Append(_bambu).OfType<BambuClient>().Distinct().ToList();
        _fleet.Clear(); _bambu = null;
        foreach (var c in clients)
            try { c.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2)); } catch (AggregateException) { } // Fenster schließt trotzdem
    }

    string PrintDir { get { var d = Path.Combine(_core.DataRoot, "3d-druck"); Directory.CreateDirectory(d); return d; } }
    BambuPrinter? LoadPrinter()
    {
        try { var f = Path.Combine(_core.DataRoot, "3d-druck", "drucker.json"); return File.Exists(f) && JsonSerializer.Deserialize<BambuPrinter>(File.ReadAllText(f)) is { } p && BambuSerial.IsValid(p.Serial) ? p : null; } // T-0819: ungültige Seriennummer = kein Drucker
        catch (JsonException) { return null; }
    }
    string? Thumb(BambuPrinter p) { var f = CertFile(p.Serial); return File.Exists(f) ? File.ReadAllText(f).Trim() is { Length: > 0 } t ? t : null : null; }
    void RememberThumb(BambuPrinter p, string t) => AtomicFile.WriteAllText(CertFile(p.Serial), t);

    /// <summary>Datei für den Druck wählen (aus Trendo CAD oder vom PC) und die Seite öffnen.</summary>
    public void Open3dPrint(string file) { PrintFile = file; _prSource = file.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase) ? null : file; _prOfferConnect = false; _prMsg = $"Datei: {Path.GetFileName(file)}"; Show("3d-druck"); }

    /// <summary>Drucker speichern: Name, IP-Adresse, Seriennummer; der Zugangscode kommt in den Geheimnisspeicher, nie in eine Datei.</summary>
    public void SavePrinter(string name, string ip, string serial, string? accessCode, string? model = null, bool? lanOnly = null)
    {
        if (!System.Net.IPAddress.TryParse(ip.Trim(), out var addr) || !PhoneAccessLike(addr)) throw new ArgumentException("Bitte die IP-Adresse des Druckers im Heimnetz eintragen (z. B. 192.168.1.40).");
        var sn = BambuSerial.Normalize(serial); // T-0819 Sicherheit: nur Buchstaben und Ziffern – die Seriennummer steckt in Dateinamen
        var old = BambuFleet.Load(PrintDir).FirstOrDefault(p => p.Serial == sn) ?? (Printer?.Serial == sn ? Printer : null);
        // T-0819 Sicherheit: Von Hand gespeichert = die Person hat die Adresse selbst eingetragen. Als „geprüft“ gilt sie nur, wenn sich das gemerkte Zertifikat dort schon gemeldet hat.
        Printer = new BambuPrinter(name.Trim().Length > 0 ? name.Trim() : "Bambu-Drucker", ip.Trim(), sn) { Model = model ?? old?.Model ?? "", LanOnly = lanOnly ?? old?.LanOnly, IpAuto = false,
            CertVerifiedAtIp = old?.CertVerifiedAtIp == ip.Trim() ? ip.Trim() : null };
        _prIpOffers.RemoveAll(o => o.Serial == sn);
        AtomicFile.WriteAllText(Path.Combine(PrintDir, "drucker.json"), JsonSerializer.Serialize(Printer)); // T-0716: atomar
        BambuFleet.Upsert(PrintDir, Printer); // mehrere Drucker (B5)
        if (accessCode is { Length: > 0 }) _core.Secrets.Set(Printer.SecretKey, accessCode.Trim());
        _prPlate = null;
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.drucker", $"{Printer.Name} {Printer.Ip}");
    }

    /// <summary>Nur Adressen im eigenen Netz (privat, Tailscale, Loopback) – der LAN-Modus ist nie aus dem Internet erreichbar.</summary>
    static bool PhoneAccessLike(System.Net.IPAddress a) => PhoneAccess.AllowedAddress(a);

    /// <summary>MQTT-Port des Druckers (Bambu: 8883). Nur Tests stellen einen anderen ein (TLS-Testdrucker auf 127.0.0.1).</summary>
    internal static int PrinterMqttPort { get; set; } = 8883;

    /// <summary>Höchstdauer für die Anmeldung am Drucker nach dem Verbindungsaufbau.</summary>
    public static TimeSpan PrinterLoginLimit { get; set; } = TimeSpan.FromSeconds(10);

    /// <param name="quiet">Beim automatischen Neuverbinden: Fehler nicht als Hinweis zeigen.</param>
    public async Task<bool> ConnectPrinter(Func<Task<Stream>>? openStream = null, bool quiet = false)
    {
        if (Printer is not { } p) { PrintSay("Erst den Drucker eintragen."); return false; }
        var code = _core.Secrets.Get(p.SecretKey);
        if (code is null) { PrintSay("Der Zugangscode fehlt (am Drucker: Einstellungen → Netzwerk → LAN-Modus)."); return false; }
        // Beim Neuverbinden bleibt die abgebrochene Verbindung stehen, bis eine neue klappt – so zeigt das Studio „Getrennt“ statt „Nicht verbunden“
        BambuClient? lostOld = null;
        if (!quiet) { await DisconnectPrinter(); _prUserDisconnect = false; }
        else lostOld = _bambu;
        _prOpenStream = openStream;
        Stream? stream = null;
        // T-0819 Sicherheit: Eine Adresse aus der Netzsuche nie per „erstes Zertifikat merken“ verbinden – ohne gemerkten Fingerabdruck zurück zur alten Adresse
        if ((p.IpAuto || p.IpFromDiscovery) && Thumb(p) is null)
        {
            RevertMovedIp(p);
            if (!quiet) PrintSay($"Für die neue Adresse von „{p.Name}“ fehlt das gemerkte Sicherheitszertifikat – Trendo nimmt die alte Adresse zurück. Bitte die Adresse am Druckerbildschirm prüfen und unter „Profi“ von Hand speichern.");
            return false;
        }
        try
        {
            stream = openStream is not null ? await openStream() : await BambuNet.OpenTls(p.Ip, PrinterMqttPort, () => Thumb(p), t => RememberThumb(p, t), CancellationToken.None);
            var c = new BambuClient(p, code);
            c.Changed += _ => PrintLiveSoon(); // T-0819: nur Werte nachziehen, kein Neuaufbau der Seite
            c.Lost += why => _ui.Post(() => OnPrinterLost(c, p, why));
            using (var login = new CancellationTokenSource(PrinterLoginLimit))
                try { await c.ConnectAsync(stream, login.Token); }
                catch (OperationCanceledException) { await c.DisposeAsync(); throw new TimeoutException("Der Drucker hat sich nicht rechtzeitig gemeldet."); }
            if (quiet && (_prUserDisconnect || !ReferenceEquals(_bambu, lostOld) || Printer?.Serial != p.Serial)) { await c.DisposeAsync(); return false; } // inzwischen getrennt oder anders verbunden
            if (lostOld is not null) { _fleet.Remove(p.Serial); await lostOld.DisposeAsync(); }
            _bambu = c; AttachFleet(c, p); _prCertProblem = false;
            if (openStream is null && Thumb(p) is not null) MarkCertVerified(p.Serial, p.Ip); // echte TLS-Verbindung mit gemerktem Fingerabdruck
            if (!quiet) PrintSay($"Verbunden mit „{p.Name}“." + (p.LanOnly == false ? " Hinweis: Der Drucker ist im Cloud-Modus – Steuern und Drucken gehen erst mit „Nur LAN“ und Entwicklermodus." : ""));
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.verbunden", p.Name);
            // T-0819 (L8): Drucke, die beim Schließen von Trendo noch liefen und deren Ende niemand gesehen hat, als „Ende unbekannt“ abschließen
            try { PrintHistory.Reconcile(PrintDir, p.Serial, c.Status.State, DateTimeOffset.Now); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            PrintLive();
            return true;
        }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or InvalidOperationException or System.Security.Authentication.AuthenticationException or TimeoutException or OperationCanceledException)
        {
            if (stream is not null) try { await stream.DisposeAsync(); } catch (IOException) { }
            // T-0819 Sicherheit: Nach einem Adresswechsel nie „Zertifikat zurücksetzen“ anbieten – unter der neuen Adresse könnte ein fremdes Gerät sitzen.
            var certChanged = ex is BambuNet.CertificateChangedException;
            if (certChanged && (p.IpAuto || p.IpFromDiscovery))
            {
                RevertMovedIp(p);
                if (!quiet) PrintSay($"Unter der neuen Adresse meldet sich ein Gerät mit einem anderen Sicherheitszertifikat als „{p.Name}“. Trendo verbindet nicht und nimmt die alte Adresse zurück. Bitte die IP-Adresse am Druckerbildschirm prüfen.");
                return false;
            }
            _prCertProblem = certChanged;
            // T-0819: Drucker antwortet nicht – vielleicht hat er eine neue IP. Per Seriennummer suchen; automatisch nur, wenn dort das gemerkte Zertifikat antwortet.
            if (!quiet && openStream is null && !_opt.Isolated && ex is TimeoutException or System.Net.Sockets.SocketException && await RefreshPrinterIp(p) is { } moved)
            {
                PrintSay($"„{p.Name}“ hat eine neue IP-Adresse ({moved}). Dort meldet sich derselbe Drucker (gleiches Zertifikat) – Trendo verbindet neu …");
                return await ConnectPrinter(null, quiet: false);
            }
            if (!quiet && _prIpOffers.Any(o => o.Serial == p.Serial))
            {
                PrintSay($"„{p.Name}“ antwortet nicht unter {p.Ip}. Die Suche hat ihn unter einer anderen Adresse gefunden – bitte unten bestätigen, ob das dein Drucker ist.");
                return false;
            }
            if (!quiet)
                PrintSay(_prCertProblem ? "Der Drucker meldet sich mit einem anderen Sicherheitszertifikat als beim ersten Mal – aus Sicherheit nicht verbunden. Nach einem Firmware-Update ist das normal: dann „Zertifikat zurücksetzen“."
                    : "Verbinden ging nicht: " + FriendlyError.Say(ex) + " – Ist „Nur LAN“ am Drucker an und der PC im selben Netz? „Verbindung prüfen“ zeigt, woran es liegt.");
            return false;
        }
    }

    /// <summary>T-0819: Drucker per Seriennummer im Heimnetz suchen. Eine neue Adresse gilt automatisch nur, wenn dort das gemerkte Zertifikat antwortet
    /// (ohne gemerkten Fingerabdruck nie) – sonst wird sie zur Bestätigung angeboten. Rückgabe: neue IP oder null.</summary>
    internal async Task<string?> RefreshPrinterIp(BambuPrinter p)
    {
        List<BambuFound> found;
        try { found = DiscoverOverride is { } fake ? await fake() : await BambuNetPro.DiscoverAsync(TimeSpan.FromSeconds(6)); }
        catch (Exception e) when (e is System.Net.Sockets.SocketException or IOException) { return null; }
        _prFound = found;
        OfferFoundIps(found);
        if (_prIpOffers.FirstOrDefault(o => o.Serial == p.Serial) is not { } offer || Thumb(p) is not { } thumb) return null;
        bool same;
        try { same = await (PrinterCertProbe ?? DefaultCertProbe)(offer.NewIp, thumb); }
        catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException or TimeoutException or System.Security.Authentication.AuthenticationException or OperationCanceledException) { same = false; }
        if (!same) return null;
        ApplyIp(offer, auto: true, verified: true);
        return offer.NewIp;
    }

    /// <summary>Für Tests: statt der echten TLS-Probe (IP, gemerkter Fingerabdruck) → meldet sich dort dasselbe Zertifikat?</summary>
    public Func<string, string, Task<bool>>? PrinterCertProbe { get; set; }

    /// <summary>TLS-Verbindung zur neuen Adresse (Port 8883) nur mit dem gemerkten Fingerabdruck – merkt sich nie ein neues Zertifikat und sendet keine Zugangsdaten.</summary>
    static async Task<bool> DefaultCertProbe(string ip, string thumb)
    {
        try { await using var s = await BambuNet.OpenTls(ip, PrinterMqttPort, () => thumb, _ => { }, CancellationToken.None); return true; }
        catch (BambuNet.CertificateChangedException) { return false; }
    }

    /// <summary>Neue Adressen bekannter Drucker aus der Suche: geprüft (Heimnetz, selbes Netz), aber nie still übernommen – nur als Angebot zur Bestätigung.
    /// Rückgabe: Anzahl abgelehnter Adressen (außerhalb des Heimnetzes).</summary>
    int OfferFoundIps(IEnumerable<BambuFound> found)
    {
        var rejected = 0; var own = _opt.Isolated || DiscoverOverride is not null ? OwnIpsOverride ?? [] : BambuNetPro.OwnIps();
        foreach (var f in found)
        {
            if (!BambuSerial.IsValid(f.Serial)) { rejected++; continue; }
            foreach (var known in BambuFleet.Load(PrintDir).Where(k => k.Serial == f.Serial && k.Ip != f.Ip))
            {
                if (BambuIpChange.Reject(known.Ip, f.Ip, own) is { } why)
                {
                    rejected++; _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.ip.abgelehnt", $"{known.Name}: {f.Ip} ({why})");
                    continue;
                }
                _prIpOffers.RemoveAll(o => o.Serial == f.Serial);
                _prIpOffers.Add(new(f.Serial, known.Name, known.Ip, f.Ip));
            }
        }
        return rejected;
    }

    /// <summary>Für Tests: eigene Adressen dieses PCs (sonst aus den Netzwerkkarten).</summary>
    public List<string>? OwnIpsOverride { get; set; }
    readonly List<BambuIpChange.Offer> _prIpOffers = [];
    public IReadOnlyList<BambuIpChange.Offer> PrinterIpOffers => _prIpOffers;

    /// <summary>Die Person bestätigt: Das ist mein Drucker unter der neuen Adresse. T-0819 Sicherheit: Übernommen wird sie trotzdem nur, wenn sich dort
    /// das gemerkte Zertifikat meldet (TLS-Probe, sendet keine Zugangsdaten). Ohne gemerkten Fingerabdruck nie – dann von Hand unter „Profi“ eintragen.</summary>
    public async Task<bool> AcceptPrinterIp(string serial)
    {
        if (_prIpOffers.FirstOrDefault(o => o.Serial == serial) is not { } offer) return false;
        var known = BambuFleet.Load(PrintDir).FirstOrDefault(k => k.Serial == serial);
        if (known is null || Thumb(known) is not { } thumb)
        {
            _prIpOffers.RemoveAll(o => o.Serial == serial);
            PrintSay($"Die neue Adresse lässt sich nicht prüfen: Trendo kennt das Sicherheitszertifikat von „{offer.Name}“ noch nicht. Bitte die Adresse am Druckerbildschirm ablesen und unter „Profi“ von Hand speichern.");
            PrintRefresh(); return false;
        }
        bool same;
        try { same = await (PrinterCertProbe ?? DefaultCertProbe)(offer.NewIp, thumb); }
        catch (Exception e) when (e is IOException or System.Net.Sockets.SocketException or TimeoutException or System.Security.Authentication.AuthenticationException or OperationCanceledException)
        {
            PrintSay($"Unter {offer.NewIp} antwortet gerade kein Drucker ({FriendlyError.Say(e)}). Adresse nicht übernommen – später noch einmal suchen.");
            PrintRefresh(); return false;
        }
        if (!same)
        {
            _prIpOffers.RemoveAll(o => o.Serial == serial);
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.ip.fremd", $"{offer.Name}: {offer.NewIp}");
            PrintSay($"Unter {offer.NewIp} meldet sich ein Gerät mit einem anderen Sicherheitszertifikat als „{offer.Name}“. Trendo übernimmt die Adresse nicht. Bitte am Druckerbildschirm nachsehen.");
            PrintRefresh(); return false;
        }
        ApplyIp(offer, auto: false, verified: true);
        PrintSay($"„{offer.Name}“ hat jetzt die Adresse {offer.NewIp}. Dort meldet sich dasselbe Sicherheitszertifikat wie bisher.");
        PrintRefresh();
        return true;
    }

    public void RejectPrinterIp(string serial)
    {
        if (_prIpOffers.RemoveAll(o => o.Serial == serial) > 0) { _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.ip.nein", serial); PrintSay("Adresse nicht übernommen."); PrintRefresh(); }
    }

    /// <param name="verified">Die TLS-Probe mit dem gemerkten Fingerabdruck hat an der neuen Adresse geklappt.</param>
    void ApplyIp(BambuIpChange.Offer offer, bool auto, bool verified)
    {
        _prIpOffers.RemoveAll(o => o.Serial == offer.Serial);
        if (BambuFleet.Load(PrintDir).FirstOrDefault(k => k.Serial == offer.Serial) is not { } known) return;
        // Herkunft „Netzsuche“ und alte Adresse bleiben gemerkt – zum Zurücknehmen und damit kein Zertifikat-Reset angeboten wird
        var upd = known with { Ip = offer.NewIp, IpAuto = auto, IpFromDiscovery = true, PreviousIp = known.IpAuto || known.IpFromDiscovery ? known.PreviousIp ?? known.Ip : known.Ip,
            CertVerifiedAtIp = verified ? offer.NewIp : null };
        StorePrinter(upd);
        _core.Audit.Append(Principal.LocalOwner.Name, auto ? "3ddruck.ip.auto" : "3ddruck.ip", $"{known.Name}: {offer.OldIp} → {offer.NewIp}");
    }

    void StorePrinter(BambuPrinter upd)
    {
        BambuFleet.Upsert(PrintDir, upd);
        if (Printer?.Serial == upd.Serial) { Printer = upd; AtomicFile.WriteAllText(Path.Combine(PrintDir, "drucker.json"), JsonSerializer.Serialize(upd)); }
    }

    /// <summary>T-0819 Sicherheit: Nach einer echten TLS-Verbindung mit gemerktem Fingerabdruck merken, an welcher Adresse das war.</summary>
    void MarkCertVerified(string serial, string ip)
    {
        var cur = BambuFleet.Load(PrintDir).FirstOrDefault(k => k.Serial == serial) ?? (Printer?.Serial == serial ? Printer : null);
        if (cur is null || cur.Ip != ip || cur.CertVerifiedAtIp == ip) return;
        try { StorePrinter(cur with { CertVerifiedAtIp = ip }); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // nur ein Merker – ohne ihn bleibt FFmpeg gesperrt
    }

    /// <summary>Adresse aus der Netzsuche (automatisch oder per Rückfrage) zurücknehmen – unter der neuen meldete sich ein anderes oder gar kein gemerktes Zertifikat.</summary>
    void RevertMovedIp(BambuPrinter p)
    {
        if (!(p.IpAuto || p.IpFromDiscovery)) return;
        if (p.PreviousIp is not { } old) { StorePrinter(p with { IpAuto = false, CertVerifiedAtIp = null }); return; } // bleibt „aus der Suche“ → kein Reset
        var back = p with { Ip = old, IpAuto = false, IpFromDiscovery = false, PreviousIp = null };
        StorePrinter(back);
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.ip.zurueck", $"{p.Name}: {p.Ip} → {old}");
    }

    public async Task DisconnectPrinter() { _prUserDisconnect = true; if (_bambu is { } c) { _bambu = null; if (Printer is { } p) _fleet.Remove(p.Serial); PrinterLive(false); await c.DisposeAsync(); } }

    /// <summary>Datei hochladen und den Druck starten – nur über die Bestätigung <see cref="ConfirmPrint"/>.</summary>
    public void AskPrint()
    {
        if (PrintFile is null || !PrintFile.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) { PrintSay("Drucken geht mit einer vorbereiteten Datei: erst „Für den Drucker vorbereiten“."); return; }
        if (_bambu is null) { PrintSay("Erst mit dem Drucker verbinden."); return; }
        if (!_bambu.Connected) { PrintSay("Die Verbindung zum Drucker ist getrennt. Bitte warten, bis Trendo neu verbunden hat, oder „Verbinden“."); return; }
        PrintConfirmOpen = true;
    }

    public async Task ConfirmPrint(bool yes, Func<string, Task>? upload = null)
    {
        PrintConfirmOpen = false;
        if (!yes || _bambu is not { } c || Printer is not { } p || PrintFile is not { } f) { PrintSay("Druck nicht gestartet."); return; }
        PrintSay("Datei wird zum Drucker übertragen …"); PrintRefresh();
        await UploadAndStart(c, p, f, upload ?? PrintUploadOverride);
        PrintRefresh();
    }

    /// <summary>Für Tests: statt der echten Übertragung per FTPS.</summary>
    public Func<string, Task>? PrintUploadOverride { get; set; }
    /// <summary>T-0819: Prüfungen vor dem Druck (Bett vermessen, Fluss, Vibration) – in der Bestätigung wählbar.</summary>
    public PrintStartChecks PrintChecks { get; set; } = new();

    /// <summary>T-0819: AMS-Zuordnung nach dem Material in der Druckdatei (nicht nach der Auswahl im Studio).</summary>
    public AmsPlan PrintAmsPlan(BambuClient c, string file)
    {
        IReadOnlyList<SliceFilament> fils;
        try { fils = SliceInfo.Read(file).Filaments; }
        catch (Exception e) when (e is InvalidDataException or IOException or System.Xml.XmlException or UnauthorizedAccessException or InvalidOperationException) { fils = []; }
        return AmsPlan.For(c.Details.Trays, fils);
    }

    /// <summary>Datei übertragen und den Druck starten (Bestätigung und Warteschlange). true = gestartet.</summary>
    async Task<bool> UploadAndStart(BambuClient c, BambuPrinter p, string f, Func<string, Task>? upload)
    {
        var plan = PrintAmsPlan(c, f);
        if (!plan.Ok) { PrintSay("Nicht gestartet: " + string.Join(" ", plan.Warnings) + " Spule einlegen oder die Datei mit dem eingelegten Material neu vorbereiten."); return false; }
        try
        {
            if (upload is not null) await upload(f);
            else
            {
                using var limit = new CancellationTokenSource(TimeSpan.FromMinutes(20));
                await BambuFtp.UploadAsync(p.Ip, _core.Secrets.Get(p.SecretKey) ?? "", f, () => Thumb(p), t => RememberThumb(p, t), ct: limit.Token);
            }
            await c.StartPrint(Path.GetFileName(f), useAms: plan.Mapping is not null, timelapse: PrintTimelapse, amsMapping: plan.Mapping, checks: PrintChecks);
            HistoryStart(p, f);
            var trays = plan.Mapping?.Where(t => t >= 0).Select(t => $"{t / 4 + 1}-{t % 4 + 1}").ToList() ?? [];
            PrintSay($"Druck gestartet: {Path.GetFileName(f)}." + (trays.Count > 0 ? $" Filament aus Fach {string.Join(", ", trays)}." : " Filament von der Spule außen.") + (plan.Warnings.Count > 0 ? " " + string.Join(" ", plan.Warnings) : ""));
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.start", $"{p.Name} {Path.GetFileName(f)}");
            return true;
        }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException or TimeoutException or OperationCanceledException or ObjectDisposedException or InvalidOperationException) { PrintSay("Übertragen ging nicht: " + FriendlyError.Say(ex)); return false; }
    }

    async Task PrinterCommand(string cmd)
    {
        if (_bambu is null) return;
        var what = cmd switch { "pause" => "Pause", "resume" => "Weiter", _ => "Druck abbrechen" };
        Func<BambuStatus, BambuDetails, bool> done = cmd switch { "pause" => (s, _) => s.State == "PAUSE", "resume" => (s, _) => s.State is "RUNNING" or "PREPARE", _ => (s, _) => s.State is "IDLE" or "FAILED" or "FINISH" };
        var ok = await PrinterDo(what, c => c.Command(cmd), done);
        // T-0819: „abgebrochen“ nur eintragen, wenn der Drucker das Ende bestätigt hat
        if (ok && cmd == "stop" && Printer is { } p)
            try { PrintHistory.Finish(PrintDir, p.Serial, "abgebrochen"); PrintQueue.Finish(PrintDir, p.Serial); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { PrintSay("Druck abgebrochen – nur der Eintrag im Druckverlauf ging nicht: " + FriendlyError.Say(e)); }
    }

    async Task CameraSnapshot()
    {
        if (Printer is not { } p || _core.Secrets.Get(p.SecretKey) is not { } code) return;
        try { using var lim = new CancellationTokenSource(TimeSpan.FromSeconds(10)); SetCameraImage(await BambuCameraNet.SnapshotAsync(p.Ip, code, () => Thumb(p), t => RememberThumb(p, t), lim.Token)); }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException or TimeoutException or OperationCanceledException)
        {
            // T-0819 Sicherheit: FFmpeg prüft das Zertifikat nicht. Kein Ausweichen bei Zertifikats-/Anmeldefehler, ohne gemerkten Fingerabdruck
            // oder an eine automatisch gewechselte Adresse – sonst ginge der Zugangscode womöglich an ein fremdes Gerät.
            if (!CameraFfmpegAllowed(p, ex)) { PrintSay(ex is System.Security.Authentication.AuthenticationException ? "Kamerabild ging nicht: Der Drucker hat sich nicht mit dem gemerkten Sicherheitszertifikat gemeldet. Trendo schickt den Zugangscode deshalb nicht weiter." : "Kamerabild ging nicht: " + FriendlyError.Say(ex) + (p.IpAuto || p.CertVerifiedAtIp != p.Ip ? " Das Ausweichen über FFmpeg geht erst, wenn sich der Drucker unter dieser Adresse einmal mit seinem gemerkten Sicherheitszertifikat gemeldet hat („Verbinden“)." : "")); return; }
            // X1-Drucker: Kamera über RTSPS mit FFmpeg
            if (FfmpegPath is { } ff)
            {
                var o = Path.Combine(Path.GetTempPath(), "trendo-kamera-" + Guid.NewGuid().ToString("N") + ".jpg");
                var r = await Task.Run(() => Cli.Run(ff, BambuCamera.RtspArgs(p.Ip, code, o), timeoutMs: 20_000));
                if (r.Ok && File.Exists(o)) { var bytes = await File.ReadAllBytesAsync(o); TryDelete(o); SetCameraImage(bytes); return; }
                TryDelete(o);
            }
            PrintSay("Kamerabild ging nicht: " + FriendlyError.Say(ex));
        }
    }

    /// <summary>Darf das Kamerabild über FFmpeg (RTSPS, ohne Zertifikatsprüfung) geholt werden?</summary>
    /// T-0819 Sicherheit: nur, wenn sich das gemerkte Zertifikat an genau dieser Adresse schon gemeldet hat.
    public bool CameraFfmpegAllowed(BambuPrinter p, Exception ex) =>
        ex is not System.Security.Authentication.AuthenticationException && !p.IpAuto && p.CertVerifiedAtIp == p.Ip && Thumb(p) is not null;

    /// <summary>T-0819: Kamerabild tauschen – nur das Bild, nicht die Seite.</summary>
    public void SetCameraImage(byte[] jpg)
    {
        _prCamera = jpg;
        if (_prCamHost is not { } host) return;
        try
        {
            using var ms = new MemoryStream(jpg);
            var bmp = new Avalonia.Media.Imaging.Bitmap(ms);
            if (host.Content is Image img) { var old = img.Source as IDisposable; img.Source = bmp; old?.Dispose(); }
            else host.Content = CameraImage(bmp);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException) { PrintSay("Das Kamerabild ließ sich nicht anzeigen."); }
    }

    static Image CameraImage(Avalonia.Media.Imaging.Bitmap bmp)
    {
        var img = new Image { Name = "print-camera-image", Source = bmp, MaxWidth = 480, HorizontalAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(img, "Kamerabild des Druckers");
        return img;
    }

    /// <summary>Bambu Studio: installiert über „Programme von GitHub“ oder im Standardordner.</summary>
    string? BambuStudioExe()
    {
        var gh = GitHubApps.List(_deps.ToolsRoot).FirstOrDefault(e => e.Repo.Equals("bambulab/BambuStudio", StringComparison.OrdinalIgnoreCase));
        if (gh is not null && Path.Combine(_deps.ToolsRoot, gh.Id, gh.Exe.Replace('/', Path.DirectorySeparatorChar)) is var exe && File.Exists(exe)) return exe;
        foreach (var p in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) + "\\Programs" })
            if (Path.Combine(p, "Bambu Studio", "bambu-studio.exe") is var f && File.Exists(f)) return f;
        return null;
    }

    async Task PickPrintFile()
    {
        var req = new PickRequest("3d-druck-datei", false, false, ["3mf", "stl", "step", "obj"]);
        var f = PickOverride is { } fake ? (await fake(req))?.FirstOrDefault() : (await PickOpenFiles(new FilePickerOpenOptions { Title = "Datei für den 3D-Druck", FileTypeFilter = [new FilePickerFileType("3D-Modelle") { Patterns = ["*.3mf", "*.stl", "*.step", "*.stp", "*.obj"] }] })).Select(x => x.TryGetLocalPath()).OfType<string>().FirstOrDefault();
        if (f is not null) Open3dPrint(f);
    }

    // ---------- Oberfläche ----------
    Control PrintPageView()
    {
        PrintPageBuilds++;
        _prFleetState.Clear(); _prStateBlock = _prInfoBlock = _prLinkBlock = null; _prBar = null; _prPauseBtn = _prLightBtn = null; _prSpeedBox = null; _prDetailsHost = _prCamHost = null; _prDetailsSig = "";
        var pro = PrintPro;
        // Aufbau wie ein Slicer (Bambu Studio/Cura, Clean-Room): Werkzeugleiste, links Datei und Drucker, Mitte Druckplatte in 3D, rechts Eigenschaften
        var sp = new StackPanel { Spacing = 10 };
        if (WizardCard() is { } wiz) sp.Children.Add(wiz);
        var file = new StackPanel { Spacing = 6, Children = { H("Datei", 14) } };
        file.Children.Add(P(PrintFile is null ? "Noch keine Datei. Aus Trendo CAD weitergeben, „Modell suchen“ oder eine Datei wählen (3MF, STL, STEP, OBJ)." : $"{Path.GetFileName(PrintFile)} · {(File.Exists(PrintFile) ? new FileInfo(PrintFile).Length / 1024.0 : 0):0.#} KB" + (PrintFile.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase) ? " · druckfertig" : " · noch vorzubereiten"), null, 13));
        var pick = new Button { Name = "print-pick", Content = "Datei wählen …" }; pick.Click += (_, _) => _ = PickPrintFile();
        var fromCad = new Button { Name = "print-from-cad", Content = "Aus Trendo CAD" }; fromCad.Click += (_, _) => { try { Open3dPrint(CadExportAs("3mf")); } catch (Trendo.Core.Cad.CadError ex) { PrintSay(ex.Message); } };
        var search = new Button { Name = "print-search-models", Content = "Modell suchen" }; search.Click += (_, _) => { _prSearchOpen = !_prSearchOpen; PrintRefresh(); };
        var simple = new ToggleButton { Name = "print-level-simple", Content = "Einfach", IsChecked = !pro }; simple.Click += (_, _) => { PrintPro = false; PrintRefresh(); };
        var full = new ToggleButton { Name = "print-level-pro", Content = "Profi", IsChecked = pro }; full.Click += (_, _) => { PrintPro = true; PrintRefresh(); };
        AutomationProperties.SetName(simple, "Stufe Einfach: wenige Regler"); AutomationProperties.SetName(full, "Stufe Profi: alle Einstellungen");
        var setup = new Button { Name = "print-wizard-open", Content = "Drucker einrichten" }; setup.Click += (_, _) => PrintWizard(0);
        var toolbar = new DockPanel { Name = "print-toolbar", Children = { Dk(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { simple, full } }, Avalonia.Controls.Dock.Right),
            new WrapPanel { Children = { pick, new Border { Width = 6 }, fromCad, new Border { Width = 6 }, search, new Border { Width = 6 }, setup } } } };
        sp.Children.Add(Card(file));
        if (ModelSearchCard() is { } ms) sp.Children.Add(Card(ms));
        var preview = PrintPreviewCard();
        // Vorbereiten (Bambu Studio im Hintergrund, OrcaSlicer als Alternative)
        var slicer = new StackPanel { Spacing = 6, Children = { H("Für den Drucker vorbereiten", 14) } };
        var exe = SlicerExe();
        slicer.Children.Add(P(exe is { } se ? $"Trendo rechnet mit {se.Name} die Bahnen für deinen {PrintModel} – „Drucken“ macht das automatisch." : "Dafür braucht Trendo das kostenlose Programm Bambu Studio.", null, 13));
        slicer.Children.Add(PrinterModelBox());
        if (exe is { } ex0)
        {
            if (pro)
            {
                var open = new Button { Name = "print-open-studio", Content = $"In {ex0.Name} öffnen", IsEnabled = PrintFile is not null };
                open.Click += (_, _) => { if (!CanManageSoftware) { PrintSay(Rbac.NurErwachseneProgramm); Toast(Rbac.NurErwachseneProgramm); _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "User fehlt ManageSoftware: start bambu-studio"); return; } // T-0764 (6. Prüfrunde A): Bambu Studio nicht in der Erlaubnisliste
                    if (PrintFile is { } f && !_opt.Isolated) { void Go() { try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(ex0.Exe) { ArgumentList = { f }, UseShellExecute = false }); _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.slicer", Path.GetFileName(f)); } catch (System.ComponentModel.Win32Exception wex) { PrintSay(wex.Message); } } _ghHome = "3d-druck"; if (GitHubEntryFor(ex0.Exe) is { } ghe) GitHubGate(ghe, ex0.Exe, Go); else ExternalGate("slicer:" + ex0.Name.ToLowerInvariant().Replace(' ', '-'), ex0.Name, ex0.Exe, Go); } }; // T-0762 N3b; T-0819 (M6): auch der Standardordner nur über das Freigabe-Tor
                slicer.Children.Add(open);
            }
        }
        else
        {
            var install = new Button { Name = "print-install-studio", Content = "Bambu Studio einrichten (kostenlos)" };
            install.Click += (_, _) => _ = GitHubInstall(new OssRepo("bambulab/BambuStudio", "Slicer von Bambu Lab für die Drucker A1, P1 und X1.", "https://github.com/bambulab/BambuStudio", "https://github.com/bambulab/BambuStudio.git", 0, "AGPL-3.0", "C++", DateTimeOffset.UtcNow));
            slicer.Children.Add(install);
            slicer.Children.Add(P("Installation nur nach deiner Zustimmung, aus der offiziellen GitHub-Seite von Bambu Lab. Ist OrcaSlicer installiert, nimmt Trendo das.", null, 12));
        }
        if (PrintFile is { } pf0 && !pf0.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase))
        {
            var prep = new Button { Name = "print-prepare", Content = _prSlicing ? "Wird vorbereitet …" : "Für den Drucker vorbereiten", Background = Accent, Foreground = OnAccent, IsEnabled = !_prSlicing };
            prep.Click += (_, _) => _ = PrepareForPrint();
            slicer.Children.Add(prep);
        }
        if (_prSlicing) { var cancel = new Button { Name = "print-prepare-cancel", Content = "Vorbereiten abbrechen" }; cancel.Click += (_, _) => _prSliceCts?.Cancel(); slicer.Children.Add(cancel); }
        // T-0819: Freigabe des Programms (erster Start) hier im Studio statt auf einer anderen Seite
        if ((_ghCheckHome == "3d-druck" && GitHubStartChecking) || (_ghStart is not null && _ghStartHome == "3d-druck")) { slicer.Children.Add(GitHubCheckCard()); slicer.Children.Add(GitHubStartCard()); }
        sp.Children.Add(Card(slicer));
        if (PrinterFleetCard() is { } fleet && (pro || BambuFleet.Load(PrintDir).Count > 1)) sp.Children.Add(Card(fleet));
        sp.Children.Add(Card(PrinterCard(pro)));
        if (Printer is not null) sp.Children.Add(Card(QueueCard()));
        if (pro && Printer is not null) sp.Children.Add(Card(CalibrationCard()));
        if (pro) sp.Children.Add(Card(HistoryCard()));
        // rechts: Ampel, Einstellungen (Einfach: fünf Regler), Zahlen, Drucken
        var right = new StackPanel { Name = "print-props", Spacing = 10 };
        if (TrafficCard() is { } traffic) right.Children.Add(traffic);
        if (!pro && _prMesh is not null) right.Children.Add(SimpleSettingsCard());
        right.Children.Add(NumbersCard());
        var go = new Button { Name = "print-go", Content = _prSlicing ? "Wird vorbereitet …" : "Drucken", Background = Accent, Foreground = OnAccent, FontSize = 16, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Padding = new Thickness(12, 10), IsEnabled = PrintFile is not null && !_prSlicing };
        AutomationProperties.SetName(go, "Drucken: vorbereiten, Zahlen prüfen, bestätigen");
        go.Click += (_, _) => _ = PrintGo();
        right.Children.Add(go);
        if (_prOfferConnect && PrintFile is { } ready && ready.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase))
        {
            var bc = new Button { Name = "print-bambu-connect", Content = "An Bambu Connect übergeben" };
            bc.Click += (_, _) => { Launch(BambuConnectLink(ready)); _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.bambuconnect", Path.GetFileName(ready)); PrintSay("Übergeben. Bambu Connect öffnet die Datei – dort Drucker wählen und starten."); };
            right.Children.Add(new StackPanel { Spacing = 4, Children = { bc, P("Für Drucker im Cloud-Modus: Bambu Connect ist das offizielle Programm von Bambu Lab und muss installiert sein.", Muted, 11.5) } });
        }
        _prMsgBlock = new TextBlock { Name = "print-msg", Text = _prMsg, Foreground = Muted, FontSize = 13, TextWrapping = TextWrapping.Wrap, IsVisible = _prMsg.Length > 0 };
        AutomationProperties.SetLiveSetting(_prMsgBlock, AutomationLiveSetting.Polite);
        right.Children.Add(_prMsgBlock);
        if (pro) right.Children.Add(preview ?? P("Eigenschaften erscheinen, sobald ein Modell auf der Platte liegt: Größe, Schichten, Filament, Zeit und Prüfungen (passt auf die Platte, Überhang).", Muted, 12));
        else if (_prMesh is null) right.Children.Add(P("Modell wählen – dann zeigt Trendo hier, ob es druckbar ist, was es kostet und wie lange es dauert.", Muted, 12));
        var center = new Border { Name = "print-center", CornerRadius = new CornerRadius(12), ClipToBounds = true, Background = Brush.Parse("#0B1424"), MinHeight = 480, Child = PrintPlate() };
        var work = new Grid { Name = "print-workspace", ColumnDefinitions = new ColumnDefinitions("300,10,*,10,330"), Children = {
            new ScrollViewer { Content = sp }, Pos(center, 2), Pos(Card(new ScrollViewer { Content = right }), 4) } };
        var page = new DockPanel { Children = { Dk(new StackPanel { Spacing = 6, Children = { PageHead("Trendo 3D-Druck"), Card(toolbar) } }, Avalonia.Controls.Dock.Top), work } };
        return new Border { Name = "print-page-root", Background = PageSurface, CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = page };
    }

    Control PrinterModelBox()
    {
        var box = new ComboBox { Name = "print-model", ItemsSource = PrinterModels, SelectedItem = PrinterModels.Contains(PrintModel) ? PrintModel : null, MinWidth = 140, PlaceholderText = "Druckermodell" };
        AutomationProperties.SetName(box, "Druckermodell");
        box.SelectionChanged += (_, _) => { if (box.SelectedItem is string m && m != PrintModel) { SetPrintModel(m); PrintRefresh(); } };
        return new WrapPanel { Children = { new TextBlock { Text = "Drucker", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, box } };
    }

    /// <summary>Drucker im Heimnetz: finden, Angaben, Verbinden, Status (live), Kamera, Steuerung (Profi).</summary>
    Control PrinterCard(bool pro)
    {
        var pr = new StackPanel { Spacing = 6, Children = { H("Drucker im Heimnetz (WLAN oder Kabel)", 14) } };
        _prLinkBlock = new TextBlock { Name = "print-link", Text = LinkText(), FontSize = 12.5, FontWeight = FontWeight.SemiBold, Foreground = _bambu is { Connected: true } ? Brush.Parse("#2FBF71") : Brush.Parse("#F5A524") };
        AutomationProperties.SetLiveSetting(_prLinkBlock, AutomationLiveSetting.Polite);
        if (Printer is not null) pr.Children.Add(_prLinkBlock);
        if (_prWizStep != 0) pr.Children.Add(PrinterFindCard());
        if (pro || Printer is null)
        {
            var name = new TextBox { Name = "print-name", Text = Printer?.Name ?? "", PlaceholderText = "Name, z. B. Werkstatt", Width = 230 };
            var ip = new TextBox { Name = "print-ip", Text = Printer?.Ip ?? "", PlaceholderText = "IP, z. B. 192.168.1.40", Width = 230 };
            var serial = new TextBox { Name = "print-serial", Text = Printer?.Serial ?? "", PlaceholderText = "Seriennummer", Width = 230 };
            var code = new TextBox { Name = "print-code", Text = _prCodeDraft, PasswordChar = '•', PlaceholderText = Printer is not null && _core.Secrets.Get(Printer.SecretKey) is not null ? "Zugangscode gespeichert" : "Zugangscode", Width = 150 };
            AutomationProperties.SetName(name, "Name des Druckers"); AutomationProperties.SetName(ip, "IP-Adresse des Druckers"); AutomationProperties.SetName(serial, "Seriennummer"); AutomationProperties.SetName(code, "Zugangscode");
            code.TextChanged += (_, _) => _prCodeDraft = code.Text ?? "";
            var save = new Button { Name = "print-save", Content = "Speichern" };
            save.Click += (_, _) => { try { SavePrinter(name.Text ?? "", ip.Text ?? "", serial.Text ?? "", _prCodeDraft); _prCodeDraft = ""; PrintSay("Drucker gespeichert."); } catch (ArgumentException ex) { PrintSay(ex.Message); } PrintRefresh(); };
            pr.Children.Add(new WrapPanel { Children = { name, new Border { Width = 4 }, ip, new Border { Width = 4 }, serial, new Border { Width = 4 }, code, new Border { Width = 4 }, save } });
            pr.Children.Add(P("Am einfachsten über „Drucker einrichten“. Von Hand: am Drucker Einstellungen → Netzwerk → „Nur LAN“; dort stehen IP-Adresse und Zugangscode, die Seriennummer unter Einstellungen → Gerät. Der Zugangscode wird geschützt gespeichert.", null, 12));
        }
        var connect = new Button { Name = "print-connect", Content = _bambu is null ? "Verbinden" : "Trennen", Background = _bambu is null ? Accent : Brushes.Transparent, Foreground = _bambu is null ? OnAccent : Text, IsEnabled = Printer is not null };
        connect.Click += async (_, _) => { if (_bambu is null) await ConnectPrinter(); else { await DisconnectPrinter(); PrintSay("Getrennt."); } PrintRefresh(); };
        var diag = new Button { Name = "print-diagnose", Content = _prDiagRunning ? "Prüfe …" : "Verbindung prüfen", IsEnabled = Printer is not null && !_prDiagRunning };
        diag.Click += (_, _) => _ = RunPrinterDiagnosis();
        pr.Children.Add(new WrapPanel { Children = { connect, new Border { Width = 6 }, diag } });
        // T-0819 Sicherheit: Zertifikat zurücksetzen nie im selben Ablauf wie eine Adressänderung anbieten
        if (IpOfferCard() is { } offerCard) pr.Children.Add(offerCard);
        else if (_prCertProblem && CertResetAllowed(Printer)) pr.Children.Add(CertResetCard());
        if (_prWizStep != 3 && PrinterDiagCard() is { } dc) pr.Children.Add(dc);
        if (_bambu?.Status is { } st)
        {
            _prBar = new ProgressBar { Name = "print-progress", Value = st.Percent, Maximum = 100, Height = 10, Width = 260, HorizontalAlignment = HorizontalAlignment.Left };
            AutomationProperties.SetName(_prBar, "Druckfortschritt in Prozent");
            _prStateBlock = new TextBlock { Name = "print-state", Text = $"{st.StateText}{(st.File.Length > 0 ? $" · {st.File}" : "")}", Foreground = Text, FontSize = 15, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetLiveSetting(_prStateBlock, AutomationLiveSetting.Polite);
            _prInfoBlock = P(StatusLine(st), null, 13); _prInfoBlock.Name = "print-info";
            pr.Children.Add(_prStateBlock); pr.Children.Add(_prBar); pr.Children.Add(_prInfoBlock);
            _prPauseBtn = new Button { Name = "print-pause", Content = st.State == "PAUSE" ? "Weiter" : "Pause" }; _prPauseBtn.Click += (_, _) => _ = PrinterCommand(_bambu?.Status.State == "PAUSE" ? "resume" : "pause");
            var stop = new Button { Name = "print-stop", Content = "Abbrechen …" }; stop.Click += (_, _) => { PrintSay("Wirklich abbrechen? Dann „Ja, abbrechen“ drücken."); PrintRefresh(); };
            var cam = new Button { Name = "print-camera", Content = "Kamerabild" }; cam.Click += (_, _) => _ = CameraSnapshot();
            var row = new WrapPanel { Children = { _prPauseBtn, new Border { Width = 4 }, stop, new Border { Width = 4 }, cam } };
            if (_prMsg.StartsWith("Wirklich abbrechen", StringComparison.Ordinal)) { var yes = new Button { Name = "print-stop-yes", Content = "Ja, abbrechen", Background = Brush.Parse("#DC2626") }; yes.Click += (_, _) => _ = PrinterCommand("stop"); row.Children.Add(new Border { Width = 4 }); row.Children.Add(yes); }
            pr.Children.Add(row);
            if (pro) { var printBtn = new Button { Name = "print-start", Content = "Hochladen und drucken …", Background = Accent, Foreground = OnAccent, IsEnabled = PrintFile?.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase) == true }; printBtn.Click += (_, _) => { AskPrint(); PrintRefresh(); }; pr.Children.Add(printBtn); }
            _prDetailsHost = new ContentControl { Name = "print-details" };
            if (_bambu is { } bc) { _prDetailsSig = DetailsSig(bc); _prDetailsHost.Content = PrinterDetailsView(bc); }
            pr.Children.Add(_prDetailsHost);
            if (pro && PrinterControlCard() is { } ctl) pr.Children.Add(ctl);
            else if (!pro) { var live = new Button { Name = "print-live", Content = _prLive ? "Live-Kamera aus" : "Live-Kamera" }; live.Click += (_, _) => PrinterLive(!_prLive); pr.Children.Add(live); }
        }
        if (PrintConfirmOpen && Printer is { } pp && PrintFile is { } pf) pr.Children.Add(ConfirmCard(pp, pf));
        _prCamHost = new ContentControl { Name = "print-camera-host" };
        if (_prCamera is { } jpg) try { using var ms = new MemoryStream(jpg); _prCamHost.Content = CameraImage(new Avalonia.Media.Imaging.Bitmap(ms)); } catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException) { }
        pr.Children.Add(_prCamHost);
        return pr;
    }

    Control ConfirmCard(BambuPrinter pp, string pf)
    {
        var (t, g, e, _) = Numbers();
        var yes = new Button { Name = "print-confirm-yes", Content = "Ja, jetzt drucken", Background = Accent, Foreground = OnAccent }; yes.Click += (_, _) => _ = ConfirmPrint(true);
        var no = new Button { Name = "print-confirm-no", Content = "Abbrechen" }; no.Click += (_, _) => { _ = ConfirmPrint(false); PrintRefresh(); };
        var plan = _bambu is { } c ? PrintAmsPlan(c, pf) : new AmsPlan(null, []);
        var trays = plan.Mapping?.Where(t => t >= 0).Select(t => $"{t / 4 + 1}-{t % 4 + 1}").ToList() ?? [];
        return new Border { Name = "print-confirm", Background = Brush.Parse("#33F59E0B"), CornerRadius = new CornerRadius(8), Padding = new Thickness(12), Child = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = $"„{pp.Name}“ druckt „{Path.GetFileName(pf)}“.", Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            new TextBlock { Name = "print-confirm-numbers", Text = $"Dauer {t} · {g} Filament · {e}", Foreground = Text, FontSize = 16, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap },
            P(!plan.Ok ? "⚠ " + string.Join(" ", plan.Warnings) : (trays.Count > 0 ? $"Filament laut Druckdatei aus dem AMS, Fach {string.Join(", ", trays)}." : "Filament von der Spule außen.") + (plan.Warnings.Count > 0 ? " " + string.Join(" ", plan.Warnings) : ""), plan.Ok && plan.Warnings.Count == 0 ? Muted : SchriftFarbe("#F5A524"), 12),
            P("Der Drucker heizt auf und bewegt sich. Ist die Druckplatte leer und sauber, und ist das richtige Filament eingelegt?", null, 13),
            TimelapseBox(), StartChecksPanel(),
            new WrapPanel { Children = { yes, new Border { Width = 6 }, no } } } } };
    }

    /// <summary>T-0819: Prüfungen, die der Drucker vor dem Druck selbst macht (Felder im Druckauftrag).</summary>
    Control StartChecksPanel()
    {
        CheckBox Box(string name, string text, bool on, Func<bool, PrintStartChecks> set)
        {
            var cb = new CheckBox { Name = name, Content = text, IsChecked = on };
            cb.IsCheckedChanged += (_, _) => PrintChecks = set(cb.IsChecked == true);
            return cb;
        }
        return new StackPanel { Spacing = 2, Children = {
            new TextBlock { Text = "Vor dem Druck prüft der Drucker selbst:", Foreground = Muted, FontSize = 12 },
            Box("print-confirm-bed", "Druckplatte vermessen (empfohlen)", PrintChecks.BedLevelling, v => PrintChecks with { BedLevelling = v }),
            Box("print-confirm-flow", "Fluss kalibrieren (dauert ein paar Minuten länger)", PrintChecks.FlowCalibration, v => PrintChecks with { FlowCalibration = v }),
            Box("print-confirm-vibration", "Vibration ausgleichen", PrintChecks.VibrationCalibration, v => PrintChecks with { VibrationCalibration = v }) } };
    }

    CheckBox TimelapseBox() { var cb = new CheckBox { Name = "print-confirm-timelapse", Content = "Zeitraffer aufnehmen", IsChecked = PrintTimelapse }; cb.IsCheckedChanged += (_, _) => PrintTimelapse = cb.IsChecked == true; return cb; }
}
