using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Print3D;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Bambu Lab voll aus Trendo (Freigabe 05.11.2026): Drucker im Netz finden, Einrichtung samt WLAN, Steuerung (Licht, Tempo, Temperaturen, Lüfter),
/// Filamente im AMS, Fehlermeldungen in Klartext, Live-Kamera, Fertig-Meldung, Zeitraffer, Vorbereiten mit Bambu Studio, mehrere Drucker.
/// T-0819: Befehle melden, ob der Drucker sie übernommen hat; Vorbereiten mit echten Druckvorlagen; Suche gleicht neue IP-Adressen ab.</summary>
public partial class MainWindow
{
    List<BambuFound> _prFound = [];
    bool _prSearching, _prSetupOpen, _prLive, _prNothingFound;
    DispatcherTimer? _prLiveTimer;
    readonly Dictionary<string, BambuClient> _fleet = [];
    /// <summary>Für Tests: statt im Netz zu horchen.</summary>
    public Func<Task<List<BambuFound>>>? DiscoverOverride { get; set; }
    /// <summary>Für Tests: statt Bambu Studio (Modell, Ziel) → erfolgreich?</summary>
    public Func<string, string, Task<bool>>? SliceOverride { get; set; }
    public IReadOnlyList<BambuFound> PrintersFound => _prFound;
    public IReadOnlyList<BambuPrinter> PrinterList => BambuFleet.Load(PrintDir);
    public BambuDetails? PrinterDetails => _bambu?.Details;
    /// <summary>Für Tests: die Verbindung, als wäre ein Drucker verbunden.</summary>
    public BambuClient? PrinterClient => _bambu;
    /// <summary>Wie lange Trendo nach einem Steuerbefehl auf die Bestätigung im Druckerstatus wartet.</summary>
    public TimeSpan PrinterAckTimeout { get; set; } = TimeSpan.FromSeconds(6);

    /// <summary>Drucker im Heimnetz suchen (B1): einige Sekunden auf ihre Meldungen hören. T-0819: bekannte Drucker mit neuer IP werden aktualisiert.</summary>
    public async Task FindPrinters()
    {
        if (_prSearching) return;
        _prSearching = true; _prNothingFound = false; PrintSay("Suche Bambu-Drucker im Heimnetz …"); PrintRefresh();
        try
        {
            var all = DiscoverOverride is { } fake ? await fake() : _opt.Isolated ? [] : await BambuNetPro.DiscoverAsync(TimeSpan.FromSeconds(6));
            _prFound = [.. all.Where(f => BambuSerial.IsValid(f.Serial))]; // T-0819 Sicherheit: Seriennummer aus dem Netz streng prüfen
            // T-0819 Sicherheit: neue Adressen bekannter Drucker nie still übernehmen – nur als Angebot mit Rückfrage
            var rejected = OfferFoundIps(_prFound) + (all.Count - _prFound.Count);
            _prNothingFound = _prFound.Count == 0;
            PrintSay(_prFound.Count == 0 ? "Kein Drucker gefunden." : $"{_prFound.Count} Drucker gefunden – „Übernehmen“ trägt Name, IP und Seriennummer ein."
                + (_prIpOffers.Count > 0 ? " Ein bekannter Drucker meldet eine neue Adresse – bitte bestätigen." : "")
                + (rejected > 0 ? $" {rejected} Meldung(en) mit ungültiger Seriennummer oder Adresse außerhalb deines Heimnetzes ignoriert." : ""));
        }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or IOException) { _prNothingFound = true; PrintSay("Suchen ging nicht: " + FriendlyError.Say(ex) + " (Port 2021 ist belegt oder gesperrt.)"); }
        finally { _prSearching = false; }
        PrintRefresh();
    }

    /// <summary>Gefundenen Drucker übernehmen: Name, IP, Seriennummer, Modell und LAN-Modus – nur der Zugangscode fehlt dann noch.</summary>
    public void TakeFoundPrinter(BambuFound f)
    {
        var lan = f.Connect.Equals("lan", StringComparison.OrdinalIgnoreCase);
        SavePrinter(f.Name.Length > 0 ? f.Name : f.ModelName, f.Ip, f.Serial, null, PrinterModels.Contains(f.ModelName) ? f.ModelName : null, lan);
        if (PrinterModels.Contains(f.ModelName)) PrintPrefs = PrintPrefs with { Model = f.ModelName };
        PrintSay($"„{Printer!.Name}“ ({f.ModelName}) übernommen. Jetzt den Zugangscode vom Druckerbildschirm eintragen." + (lan ? "" : " Hinweis: Der Drucker ist noch im Cloud-Modus – für Steuern und Drucken „Nur LAN“ und den Entwicklermodus einschalten (siehe „Drucker einrichten“)."));
        if (_prWizStep == 0) { PrintWizard(1); return; }
        PrintRefresh();
    }

    public void SelectPrinter(string serial)
    {
        if (!BambuSerial.IsValid(serial) || BambuFleet.Load(PrintDir).FirstOrDefault(p => p.Serial == serial) is not { } p) return;
        Printer = p; AtomicFile.WriteAllText(Path.Combine(PrintDir, "drucker.json"), System.Text.Json.JsonSerializer.Serialize(p)); // T-0716: atomar
        _bambu = _fleet.GetValueOrDefault(serial); _prCamera = null; _prPlate = null; _prDiag = null; _prCertProblem = false;
        PrintSay($"„{p.Name}“ ausgewählt."); PrintRefresh();
    }

    /// <summary>Drucker entfernen: Liste, Zugangscode und – T-0819 – auch das gemerkte Zertifikat.</summary>
    public void RemovePrinter(string serial)
    {
        if (!BambuSerial.IsValid(serial)) { PrintSay("Diesen Eintrag kann Trendo nicht zuordnen (ungültige Seriennummer)."); return; } // T-0819 Sicherheit: kein Pfad aus fremden Angaben
        BambuFleet.Remove(PrintDir, serial); _core.Secrets.Delete(new BambuPrinter("", "", serial).SecretKey);
        try { if (File.Exists(CertFile(serial))) File.Delete(CertFile(serial)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { PrintSay("Das gemerkte Zertifikat ließ sich nicht löschen: " + FriendlyError.Say(e)); }
        _prIpOffers.RemoveAll(o => o.Serial == serial);
        if (_fleet.Remove(serial, out var c)) _ = c.DisposeAsync();
        if (Printer?.Serial == serial)
        {
            Printer = BambuFleet.Load(PrintDir).FirstOrDefault(); _bambu = Printer is { } np ? _fleet.GetValueOrDefault(np.Serial) : null;
            var f = Path.Combine(PrintDir, "drucker.json");
            if (Printer is null) { if (File.Exists(f)) File.Delete(f); } else AtomicFile.WriteAllText(f, System.Text.Json.JsonSerializer.Serialize(Printer));
        }
        PrintSay("Drucker entfernt (auch sein Zugangscode und das gemerkte Zertifikat)."); PrintRefresh();
    }

    /// <summary>Verbindung des aktiven Druckers in die Druckfarm übernehmen und Fertig-Meldung anhängen.</summary>
    void AttachFleet(BambuClient c, BambuPrinter p)
    {
        _fleet[p.Serial] = c;
        c.Finished += (st, ok) => _ui.Post(() =>
        {
            var text = ok ? $"✓ „{p.Name}“: Druck fertig – {st.File}" : $"⚠ „{p.Name}“: Druck fehlgeschlagen – {st.File}" + (ErrorText(st) is { } why ? $" ({why})" : "");
            Toast(text); _core.Audit.Append(Principal.LocalOwner.Name, ok ? "3ddruck.fertig" : "3ddruck.fehler", p.Name);
            try { PrintHistory.Finish(PrintDir, p.Serial, ok ? "fertig" : "fehler"); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Toast("Druckverlauf nicht gespeichert: " + FriendlyError.Say(e)); }
            // T-0819 Warteschlange: der Auftrag ist durch, die Platte ist jetzt belegt – der nächste startet erst nach „Platte ist frei“
            try { if (PrintQueue.Finish(PrintDir, p.Serial) is not null && PrintQueue.Next(PrintDir, p.Serial) is { } next) text += $" Nächster Auftrag: „{next.Name}“ – erst die Platte abräumen, dann „Platte ist frei“."; }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Toast("Warteschlange nicht gespeichert: " + FriendlyError.Say(e)); }
            OsNotify(ok ? "Druck fertig" : "Druck fehlgeschlagen", text.TrimStart('✓', '⚠', ' '), !ok); // T-0819: Windows-Meldung, auch wenn Trendo im Hintergrund ist
            if (CurrentView == "3d-druck") PrintSay(text);
            _ = RaiseEvent("druck-fertig", text); // n8n/Node-RED-Ereignis (N3), nur an Webhooks auf diesem PC
        });
    }

    /// <summary>Klartext zum print_error des Druckers (aus den Texten des installierten Slicers), sonst null.</summary>
    string? ErrorText(BambuStatus st) => st.ErrorCode == 0 ? null : BambuHmsText.Lookup(HmsDir, $"{st.ErrorCode:X8}") ?? $"Fehlercode {st.ErrorCode:X8}";

    // ───────────── Steuerung ─────────────
    /// <summary>Befehl senden und prüfen, ob der Drucker ihn übernommen hat (Status vorher/nachher). T-0819: vorher hieß es immer „gesendet“.</summary>
    /// <summary>Rückgabe (T-0819): true nur, wenn der Drucker den neuen Zustand nach dem Befehl gemeldet hat (bzw. ohne Prüfung: gesendet).</summary>
    async Task<bool> PrinterDo(string what, Func<BambuClient, Task> run, Func<BambuStatus, BambuDetails, bool>? done = null)
    {
        if (_bambu is not { } c) { PrintSay("Erst mit dem Drucker verbinden."); return false; }
        if (!c.Connected) { PrintSay("Die Verbindung zum Drucker ist getrennt – der Befehl wurde nicht gesendet."); return false; }
        var serial = Printer?.Serial ?? "";
        var warn = Printer?.LanOnly == false ? "Achtung: Der Drucker meldet den Cloud-Modus – Befehle wirken meist nur mit „Nur LAN“ und Entwicklermodus. " : "";
        var ok = false;
        try
        {
            var since = c.FeedCount; // T-0819: nur Meldungen nach dem Senden zählen
            await run(c);
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.steuerung", $"{Printer?.Name}: {what}");
            if (done is null) { PrintSay(warn + what + " – gesendet."); ok = true; }
            else
            {
                PrintSay(warn + what + " – gesendet, warte auf den Drucker …");
                ok = await c.WaitForAsync(done, PrinterAckTimeout, sinceFeed: since);
                _prDevOk[serial] = ok;
                PrintSay(ok ? $"✓ {what} – der Drucker hat es übernommen." : $"⚠ {what} – gesendet, aber der Drucker hat nicht reagiert. Meist ist der Entwicklermodus aus (am Drucker: Einstellungen → Netzwerk → Entwicklermodus).");
            }
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or ObjectDisposedException or InvalidOperationException) { PrintSay("Ging nicht: " + FriendlyError.Say(ex)); ok = false; }
        PrintLive();
        return ok;
    }
    public Task PrinterLight(bool on) => PrinterDo(on ? "Licht an" : "Licht aus", c => c.Light(on), (_, d) => d.LightOn == on);
    public Task PrinterSpeed(int level) => PrinterDo("Tempo " + BambuDetails.SpeedName(level), c => c.Speed(level), (_, d) => d.SpeedLevel == level);
    public Task PrinterNozzle(int celsius) => PrinterDo($"Düse {celsius} °C", c => c.Nozzle(celsius), (s, _) => Math.Abs(s.NozzleTarget - celsius) < 1);
    public Task PrinterBed(int celsius) => PrinterDo($"Bett {celsius} °C", c => c.Bed(celsius), (s, _) => Math.Abs(s.BedTarget - celsius) < 1);
    public Task PrinterFan(int percent) => PrinterDo($"Lüfter {percent} %", c => c.Fan(percent), (_, d) => d.PartFanPercent >= 0 && Math.Abs(d.PartFanPercent - percent) <= 7);

    /// <summary>Live-Kamera: alle zwei Sekunden ein neues Bild, solange die Seite offen ist. T-0819: tauscht nur das Bild.</summary>
    public void PrinterLive(bool on)
    {
        _prLive = on; _prLiveTimer?.Stop(); _prLiveTimer = null;
        var busy = false;
        if (on && !_opt.Isolated)
        {
            _prLiveTimer = new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, async (_, _) =>
            {
                if (CurrentView != "3d-druck" || _bambu is null) { PrinterLive(false); return; }
                if (busy) return; busy = true;
                try { await CameraSnapshot(); }
                catch (Exception ex) when (ex is not OutOfMemoryException) { PrintSay("Kamerabild ging nicht: " + FriendlyError.Say(ex)); } // Timer-Handler: nie den Prozess beenden
                finally { busy = false; }
            });
            _prLiveTimer.Start();
        }
        PrintSay(on ? "Live-Kamera an." : "Live-Kamera aus.");
    }

    async Task FetchTimelapse()
    {
        if (Printer is not { } p || _core.Secrets.Get(p.SecretKey) is not { } code || _opt.Isolated) { PrintSay("Erst den Drucker verbinden."); return; }
        PrintSay("Hole das neueste Zeitraffer-Video …");
        try
        {
            using var lim = new CancellationTokenSource(TimeSpan.FromMinutes(10));
            var f = await BambuNetPro.FetchNewestTimelapse(p.Ip, code, Path.Combine(PrintDir, "Zeitraffer"), () => Thumb(p), t => RememberThumb(p, t), lim.Token);
            PrintSay(f is null ? "Auf der Speicherkarte liegt noch kein Zeitraffer – beim Druckstart „Zeitraffer aufnehmen“ ankreuzen." : "Zeitraffer gespeichert: " + Path.GetFileName(f));
            if (f is not null) PrintRefresh(); // die Zeitraffer-Liste zeigt das neue Video
        }
        catch (Exception ex) when (ex is IOException or System.Net.Sockets.SocketException or System.Security.Authentication.AuthenticationException or TimeoutException or OperationCanceledException) { PrintSay("Zeitraffer holen ging nicht: " + FriendlyError.Say(ex)); }
    }

    bool _bambuGateOpen; // T-0762 N3b: Start läuft schon durch das Tor (GitHubGate)

    /// <summary>T-0762 Z3c: Sperre über die ausführbaren Inhalte von Bambu Studio (nur bei der Version von GitHub). Ok = Ordner unverändert seit der Freigabe.</summary>
    sealed class BambuLock(GitHubApps.FileLocks locks, bool ok) : IDisposable { public bool Ok { get; } = ok; public void Dispose() => locks.Dispose(); }
    BambuLock? BambuHold(string exe)
    {
        if (GitHubEntryFor(exe) is not { } e) return null;
        var dir = GitHubProgramDir(e);
        var locks = new GitHubApps.FileLocks(GitHubApps.ExecutableFiles(dir).Append(exe).Distinct(StringComparer.OrdinalIgnoreCase));
        var approved = GitHubApps.List(_deps.ToolsRoot).FirstOrDefault(x => x.Id == e.Id)?.StartApproved;
        var print = GitHubApps.Fingerprint(dir, GitHubApps.ExecSet(dir, exe)); // L1: Index + ausführbare Inhalte (wie beim Start-Tor)
        return new BambuLock(locks, approved is not null && approved == print.Key && print.LinkCount == 0);
    }

    bool _prSlicing; CancellationTokenSource? _prSliceCts;
    public bool PrintPreparing => _prSlicing;
    /// <summary>Zuletzt benutzte Druckvorlagen (Maschine, Druck, Filament) – für Anzeige und Tests.</summary>
    public BambuProfiles.Choice? PrintProfiles { get; private set; }

    /// <summary>B3/T-0819: Modell in Trendo für den Druck vorbereiten – der Slicer (Bambu Studio, sonst OrcaSlicer) läuft im Hintergrund mit aufgelösten Vorlagen
    /// für das gewählte Druckermodell, Qualität, Material und Stützen. Freigabe des Programms erscheint hier im Studio.</summary>
    public async Task PrepareForPrint()
    {
        if (PrintFile is not { } f) { PrintSay("Erst eine Datei wählen."); return; }
        if (f.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase) && _prSource is { } src && File.Exists(src)) f = src; // nie die fertige Druckdatei erneut vorbereiten
        if (_prSlicing) return;
        var out3mf = Path.Combine(PrintDir, Path.GetFileNameWithoutExtension(f) + ".gcode.3mf");
        if (SliceOverride is { } fake)
        {
            if (!await fake(f, out3mf) || !File.Exists(out3mf)) { PrintSay("Vorbereiten fehlgeschlagen."); PrintRefresh(); return; }
            PrintPrepared(out3mf); return;
        }
        if (SlicerExe() is not { } slicer) { PrintSay("Zum Vorbereiten braucht Trendo das kostenlose Programm Bambu Studio – links „Bambu Studio einrichten“. Ist OrcaSlicer installiert, nimmt Trendo das."); PrintRefresh(); return; }
        // T-0819 (M6): Programme starten nur Erwachsene (Kinderprofil) und nur nach Freigabe mit Fingerabdruck – auch Bambu Studio/OrcaSlicer aus dem Standardordner
        if (!CanManageSoftware) { PrintSay(Rbac.NurErwachseneProgramm); _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "User fehlt ManageSoftware: start " + slicer.Name); PrintRefresh(); return; }
        if (!_bambuGateOpen && SlicerExeOverride is null)
        {
            void Again() { _bambuGateOpen = true; _ = PrepareForPrint().ContinueWith(_ => _bambuGateOpen = false, TaskScheduler.FromCurrentSynchronizationContext()); }
            // T-0819: Freigabe-Karte im 3D-Druck zeigen (vorher landete sie auf der Seite „Projekte von GitHub“ und hier stand ewig „bereitet vor …“)
            _ghHome = "3d-druck";
            if (GitHubEntryFor(slicer.Exe) is { } ghe) GitHubGate(ghe, slicer.Exe, Again);
            else ExternalGate("slicer:" + slicer.Name.ToLowerInvariant().Replace(' ', '-'), slicer.Name, slicer.Exe, Again);
            PrintSay($"Trendo prüft {slicer.Name}, bevor es läuft …"); PrintRefresh();
            return;
        }
        if (_opt.Isolated && SlicerExeOverride is null) { // Tests dürfen einen echten Slicer ausdrücklich vorgeben
            PrintSay("In diesem Modus startet Trendo keine Programme."); PrintRefresh(); return; }
        _prSlicing = true; _prSliceCts = new CancellationTokenSource();
        PrintSay($"{slicer.Name} bereitet die Datei für deinen {PrintModel} vor …"); PrintRefresh();
        // T-0819 (L9): eigener Arbeitsordner je Lauf, danach aufgeräumt
        var work = Path.Combine(PrintDir, "vorbereiten", DateTime.Now.ToString("yyyyMMdd-HHmmss", System.Globalization.CultureInfo.InvariantCulture) + "-" + Guid.NewGuid().ToString("N")[..6]);
        try
        {
            // T-0762 Z3c: Programmdateien bis zum Ende des Laufs gesperrt; vorher prüfen, dass der Ordner noch der freigegebene ist
            using var held = await Task.Run(() => BambuHold(slicer.Exe)); // L1: Prüfen im Hintergrund
            if (held is { Ok: false }) { PrintSay($"{slicer.Name} hat sich seit der Freigabe verändert – bitte erneut „Für den Drucker vorbereiten“ und die Freigabe bestätigen."); return; }
            // Hat der Nutzer in Trendo gedreht, skaliert oder vervielfacht, zählt diese Lage: das aktuelle Netz als STL übergeben
            var model = f; var autoOrient = true;
            // glTF liest Bambu Studio nicht: dann ebenfalls als STL übergeben
            if (_prMesh is { } m && (_prChanged || Path.GetExtension(f).ToLowerInvariant() is ".glb" or ".gltf"))
            {
                Directory.CreateDirectory(work); model = Path.Combine(work, "trendo-lage.stl"); Trendo.Core.Cad.PrintPrep.WriteStlMm(m, model); autoOrient = false;
            }
            var req = new BambuSlice.SliceRequest(model, out3mf, PrintModel, PrintPrefs.Quality, PrintSettings.Material, PrintPrefs.Supports, PrintPro ? PrintSettings.Infill : null, autoOrient);
            var r = await BambuSlice.RunAsync(slicer.Exe, req, work, _prSliceCts.Token);
            PrintProfiles = r.Profiles;
            if (!r.Ok) { PrintSay("Vorbereiten ging nicht: " + r.Message + (PrintPro ? $" „In {slicer.Name} öffnen“ geht immer." : "")); _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.vorbereiten.fehler", r.Message); return; }
            _prSliceInfo = r.Info; _prSliceInfoFile = out3mf;
            if (!ApplyTowerIfNeeded(f, out3mf)) return; // T-0819 Kalibrierung: Temperaturturm bekommt seine Temperaturen je Stufe
            PrintPrepared(out3mf);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { PrintSay("Vorbereiten ging nicht: " + FriendlyError.Say(ex)); }
        catch (System.ComponentModel.Win32Exception ex) { PrintSay($"{slicer.Name} ließ sich nicht starten: {ex.Message}. Ist das Programm vollständig installiert?"); } // T-0819 (M1)
        catch (OperationCanceledException) { PrintSay("Vorbereiten abgebrochen."); }
        catch (InvalidDataException ex) { PrintSay("Vorbereiten ging nicht: " + ex.Message); }
        finally
        {
            _prSlicing = false; _prSliceCts?.Dispose(); _prSliceCts = null;
            try { if (Directory.Exists(work)) Directory.Delete(work, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // Zwischendateien: bleiben notfalls liegen
            PrintRefresh();
        }
    }

    void PrintPrepared(string out3mf)
    {
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.vorbereitet", Path.GetFileName(out3mf));
        _prMeshFile = out3mf; // Vorschau behält das aktuelle Modell und die Ansicht
        PrintFile = out3mf;
        var (t, g, e, _) = Numbers();
        if (!_prMsg.StartsWith("✓ Temperaturturm", StringComparison.Ordinal)) PrintSay($"✓ Druckfertig: {Path.GetFileName(out3mf)} – {t}, {g}, {e}. Jetzt „Drucken“.");
        PrintRefresh();
    }

    public bool PrintTimelapse { get; set; }

    // ───────────── Oberfläche ─────────────
    /// <summary>Karte „Drucker finden und einrichten“ (B1, B2, WLAN).</summary>
    private Control PrinterFindCard()
    {
        var sp = new StackPanel { Spacing = 6 };
        var find = new Button { Name = "print-find", Content = _prSearching ? "Suche …" : "Drucker im Netz finden", Background = Accent, Foreground = OnAccent, IsEnabled = !_prSearching };
        find.Click += (_, _) => _ = FindPrinters();
        var setup = new Button { Name = "print-setup", Content = _prSetupOpen ? "Hilfe schließen" : "Hilfe: WLAN, Nur LAN, Entwicklermodus" };
        setup.Click += (_, _) => { _prSetupOpen = !_prSetupOpen; PrintRefresh(); };
        sp.Children.Add(new WrapPanel { Children = { find, new Border { Width = 6 }, setup } });
        foreach (var (f, i) in _prFound.Select((f, i) => (f, i)))
        {
            var ff = f;
            var take = new Button { Name = $"print-found-{i}", Content = "Übernehmen", Padding = new Thickness(8, 2) }; take.Click += (_, _) => TakeFoundPrinter(ff);
            AutomationProperties.SetName(take, $"{f.ModelName} {f.Name} übernehmen");
            sp.Children.Add(new DockPanel { Children = { Dk(take, Avalonia.Controls.Dock.Right), P($"{f.ModelName} „{f.Name}“ · {f.Ip} · {(f.Connect.Equals("lan", StringComparison.OrdinalIgnoreCase) ? "Nur LAN" : "Cloud-Modus")}", Text, 12.5) } });
        }
        if (_prNothingFound)
            sp.Children.Add(new Border { Name = "print-firewall-hint", CornerRadius = new CornerRadius(8), Background = Brush.Parse("#33F5A524"), Padding = new Thickness(10), Child = new StackPanel { Spacing = 4, Children = {
                new TextBlock { Text = "Kein Drucker gefunden – so klappt es meistens", Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                P("1. Drucker einschalten und warten, bis er im WLAN ist (am Druckerbildschirm steht dann eine IP-Adresse).", Text, 12),
                P("2. PC und Drucker müssen am selben Router hängen – nicht im Gäste-WLAN.", Text, 12),
                P("3. Die Windows-Firewall lässt die Meldungen des Druckers nicht durch, wenn dein Netz als „Öffentliches Netzwerk“ eingestellt ist. Abhilfe: Windows-Einstellungen → Netzwerk und Internet → dein WLAN → Netzwerkprofil „Privates Netzwerk“. Trendo ändert das nicht selbst.", Text, 12),
                P("4. Oder ohne Suche: IP-Adresse und Seriennummer vom Druckerbildschirm abschreiben und bei „Profi“ von Hand eintragen.", Text, 12) } } });
        if (_prSetupOpen)
        {
            var model = Printer?.Model is { Length: > 0 } pm ? pm : _prFound.FirstOrDefault(f => f.Serial == Printer?.Serial)?.ModelName ?? "";
            var steps = new StackPanel { Name = "print-setup-steps", Spacing = 4 };
            foreach (var (s, i) in BambuSetup.Steps(model).Select((s, i) => (s, i)))
                steps.Children.Add(new StackPanel { Spacing = 1, Children = { new TextBlock { Text = $"{i + 1}. {s.Title}", Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold }, P(s.How, Muted, 11.5) } });
            steps.Children.Add(P("Achtung: Im Entwicklermodus geht die App „Bambu Handy“ nicht mehr.", SchriftFarbe("#F5A524"), 11.5));
            var ips = _opt.Isolated ? [] : BambuNetPro.OwnIps();
            var same = Printer is { } p0 && BambuDiscovery.SameNetwork(ips, p0.Ip);
            steps.Children.Add(P(Printer is null ? "Danach „Drucker im Netz finden“." : same ? $"✓ „{Printer.Name}“ ({Printer.Ip}) ist im selben Netz wie dieser PC." : $"⚠ „{Printer.Name}“ ({Printer.Ip}) scheint in einem anderen Netz zu sein als dieser PC – beide müssen im selben WLAN bzw. Router hängen.",
                same ? Brush.Parse("#2FBF71") : Brush.Parse("#F5A524"), 12));
            sp.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = Brush.Parse("#1A3D8BFF"), Padding = new Thickness(10), Child = steps });
        }
        return sp;
    }

    /// <summary>Liste aller Drucker (B5) mit Zustand (T-0819: Zustand ändert sich live).</summary>
    private Control? PrinterFleetCard()
    {
        var list = BambuFleet.Load(PrintDir); if (list.Count == 0) return null;
        var sp = new StackPanel { Name = "print-fleet", Spacing = 4, Children = { H("Meine Drucker", 14) } };
        foreach (var (p, i) in list.Select((p, i) => (p, i)))
        {
            var pp = p; var on = p.Serial == Printer?.Serial;
            var sel = new Button { Name = $"print-fleet-sel-{i}", Content = (on ? "● " : "") + p.Name, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, Padding = new Thickness(8, 2) }; sel.Click += (_, _) => SelectPrinter(pp.Serial);
            AutomationProperties.SetName(sel, $"Drucker {p.Name} auswählen");
            var del = new Button { Name = $"print-fleet-del-{i}", Content = "✕", Padding = new Thickness(6, 2) }; ToolTip.SetTip(del, "Drucker entfernen"); AutomationProperties.SetName(del, $"Drucker {p.Name} entfernen"); del.Click += (_, _) => RemovePrinter(pp.Serial);
            var state = new TextBlock { Name = $"print-fleet-state-{i}", Text = "  " + FleetStateText(p.Serial), Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
            _prFleetState[p.Serial] = state;
            sp.Children.Add(new DockPanel { Children = { Dk(del, Avalonia.Controls.Dock.Right), Dk(sel, Avalonia.Controls.Dock.Left), state } });
        }
        return sp;
    }

    /// <summary>T-0819: Spulen-Kacheln (AMS) und Meldungen des Druckers in Klartext mit „Was tun?“ – wird nur neu gezeichnet, wenn sich daran etwas ändert.</summary>
    Control PrinterDetailsView(BambuClient c)
    {
        var d = c.Details;
        var sp = new StackPanel { Spacing = 6 };
        if (d.Trays.Count > 0)
        {
            var ams = new WrapPanel { Name = "print-ams" };
            foreach (var t in d.Trays)
            {
                var color = t.ColorHex.Length == 7 ? Brush.Parse(t.ColorHex) : Brushes.Transparent;
                var rest = t.RemainPercent >= 0 ? t.RemainPercent : 0;
                var tile = new Border { Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(8, 6), CornerRadius = new CornerRadius(10), Width = 92, BorderThickness = new Thickness(t.Active ? 2 : 1), BorderBrush = t.Active ? Accent : Edge, Background = Brush.Parse("#141E2E"),
                    Child = new StackPanel { Spacing = 4, Children = {
                        new Border { Height = 26, CornerRadius = new CornerRadius(6), Background = color, BorderBrush = Edge, BorderThickness = new Thickness(1) },
                        new TextBlock { Text = t.Type.Length == 0 ? "leer" : t.Type, Foreground = Text, FontSize = 12, FontWeight = FontWeight.SemiBold },
                        new ProgressBar { Minimum = 0, Maximum = 100, Value = rest, Height = 5, IsVisible = t.RemainPercent >= 0 },
                        new TextBlock { Text = $"Fach {t.Ams}-{t.Slot}" + (t.RemainPercent >= 0 ? $" · {t.RemainPercent} %" : t.Type.Length > 0 ? " · Rest ?" : ""), Foreground = Muted, FontSize = 11 } } } };
                AutomationProperties.SetName(tile, $"Fach {t.Ams}-{t.Slot}: {t.Label}{(t.Active ? ", gerade in Benutzung" : "")}");
                ams.Children.Add(tile);
            }
            sp.Children.Add(H("Spulen", 13)); sp.Children.Add(ams);
        }
        var hmsDir = HmsDir;
        var problems = d.Hms.Select(h => (Text: BambuHmsText.Lookup(hmsDir, h.Id), Fallback: h.Text, Url: h.HelpUrl)).ToList();
        if (ErrorText(c.Status) is { } err) problems.Insert(0, (err, err, ""));
        if (problems.Count > 0)
        {
            sp.Children.Add(H("Meldungen des Druckers", 13));
            foreach (var ((text, fallback, url), i) in problems.Select((x, i) => (x, i)))
            {
                var (what, todo) = text is { } t ? BambuHmsText.Split(t) : (fallback, "Drucker prüfen. Der Text zu diesem Code fehlt hier – „Nachschlagen“ öffnet die Hilfe von Bambu Lab.");
                var box = new StackPanel { Name = $"print-problem-{i}", Spacing = 2, Children = { P("⚠ " + what, SchriftFarbe("#F5A524"), 12.5), P("Was tun? " + todo, Text, 12) } };
                AutomationProperties.SetName(box, $"Meldung: {what} Was tun: {todo}");
                if (url.Length > 0) { var look = new Button { Name = $"print-hms-{i - (problems.Count - d.Hms.Count)}", Content = "Nachschlagen", Padding = new Thickness(8, 2) }; var u = url; look.Click += (_, _) => Launch(u); sp.Children.Add(new DockPanel { Children = { Dk(look, Avalonia.Controls.Dock.Right), box } }); }
                else sp.Children.Add(box);
            }
        }
        return sp;
    }

    /// <summary>Steuerung des verbundenen Druckers (B4) – Profi.</summary>
    private Control? PrinterControlCard()
    {
        if (_bambu is not { } c) return null;
        var d = c.Details;
        var sp = new StackPanel { Name = "print-control", Spacing = 6, Children = { H("Steuern", 14), P(d.WifiText, d.WifiDbm >= -67 || d.WifiDbm == int.MinValue ? Muted : SchriftFarbe("#F5A524"), 12) } };
        _prLightBtn = new Button { Name = "print-light", Content = d.LightOn == true ? "Licht aus" : "Licht an" }; _prLightBtn.Click += (_, _) => _ = PrinterLight(_bambu?.Details.LightOn != true);
        _prSpeedBox = new ComboBox { Name = "print-speed", ItemsSource = new[] { "Leise", "Normal", "Sport", "Maximal" }, SelectedIndex = d.SpeedLevel is >= 1 and <= 4 ? d.SpeedLevel - 1 : 1, Width = 110 };
        AutomationProperties.SetName(_prSpeedBox, "Drucktempo");
        var speed = _prSpeedBox;
        speed.SelectionChanged += (_, _) => { if (_prSyncing) return; if (speed.SelectedIndex >= 0 && speed.SelectedIndex + 1 != _bambu?.Details.SpeedLevel) _ = PrinterSpeed(speed.SelectedIndex + 1); };
        sp.Children.Add(new WrapPanel { Children = { _prLightBtn, new Border { Width = 6 }, new TextBlock { Text = "Tempo", Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, speed } });
        TextBox Num(string name, string placeholder) { var t = new TextBox { Name = name, PlaceholderText = placeholder, Width = 70 }; AutomationProperties.SetName(t, placeholder); return t; }
        var noz = Num("print-nozzle", "Düse °C"); var bed = Num("print-bed", "Bett °C"); var fan = Num("print-fan", "Lüfter %");
        Button Set(string name, TextBox box, Func<int, Task> go) { var b = new Button { Name = name, Content = "Setzen", Padding = new Thickness(8, 2) }; AutomationProperties.SetName(b, AutomationProperties.GetName(box).Split(' ')[0] + " setzen"); b.Click += (_, _) => { if (int.TryParse(box.Text, out var v)) _ = go(v); else PrintSay("Bitte eine ganze Zahl."); }; return b; }
        sp.Children.Add(new WrapPanel { Children = { noz, Set("print-nozzle-set", noz, PrinterNozzle), new Border { Width = 8 }, bed, Set("print-bed-set", bed, PrinterBed), new Border { Width = 8 }, fan, Set("print-fan-set", fan, PrinterFan) } });
        var live = new Button { Name = "print-live", Content = _prLive ? "Live-Kamera aus" : "Live-Kamera" }; live.Click += (_, _) => { PrinterLive(!_prLive); live.Content = _prLive ? "Live-Kamera aus" : "Live-Kamera"; };
        var tl = new Button { Name = "print-timelapse", Content = "Zeitraffer holen" }; tl.Click += (_, _) => _ = FetchTimelapse();
        sp.Children.Add(new WrapPanel { Children = { live, new Border { Width = 6 }, tl } });
        if (TimelapseListCard() is { } tll) sp.Children.Add(tll);
        return sp;
    }
}
