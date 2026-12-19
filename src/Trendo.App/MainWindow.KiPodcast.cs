using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Media;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0834 (Entscheidung 19.12.2026): Studio „KI-Podcast (Wondercraft)“. Die Folgen macht ausschließlich die kostenlose Seite von Wondercraft –
/// die Person bedient sie selbst im eingebauten Browser (eigenes Profil wie bei Mixamo) oder im normalen Browser. Trendo füllt, klickt und liest dort nichts.
/// Trendo plant die Reihe, schreibt je Folge den Text zum Einfügen, führt die Checkliste und übernimmt fertige MP3 aus dem Download-Ordner (nur nach
/// Zustimmung, nur nach dem Start einer Folge, jede Übernahme bestätigt die Person) ins Studio „Podcast aufnehmen“. Kinderprofil: Seite nur nach Freigabe
/// eines Erwachsenen.</summary>
public partial class MainWindow
{
    public const string WcKey = "ki-podcast-programm";
    const string WcStudio = "STUDIO-AIPODCAST-01";
    const string WcAktion = "kipodcast.seite";
    /// <summary>Knöpfe, die die gespeicherte Wondercraft-Anmeldung löschen – Claude darf sie nur mit Zustimmung drücken (ClaudeActions.PlattenKnoepfe).</summary>
    internal static readonly string[] WcPlattenKnoepfe = ["prog-cmd-wc-abmelden", "wc-seite-abmelden"];

    /// <summary>Tests: Ersatzseite (z. B. auf 127.0.0.1) statt der echten Wondercraft-Seite.</summary>
    public Uri? WcSeiteOverride { get; set; }
    /// <summary>Zuletzt geöffnete Adresse (eingebaut oder im normalen Browser) – für Tests und die Anzeige.</summary>
    public string WcLetzteAdresse { get; private set; } = "";
    /// <summary>Gerade angebotener Fund im Download-Ordner (wartet auf Ja oder Nein der Person).</summary>
    public string? WcFund { get; private set; }
    /// <summary>Tests: Spracherkennung ersetzen (16-kHz-WAV → whisper.cpp-JSON). Ohne Ersatz läuft whisper.cpp aus der KI-Bibliothek, falls eingerichtet.</summary>
    public Func<string, Task<string?>>? WcWhisperOverride { get; set; }

    bool _wcWebOpen; NativeWebView? _wcWeb; FileSystemWatcher? _wcWatch; Avalonia.Threading.DispatcherTimer? _wcTimer; string? _wcDoc; bool _wcSucht;
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProgramDocument, string> _wcBegriffNeu = new();
    bool _wcFeinAuf; ApprovalRequest? _wcFreigabe; DateTime _wcLetzterStart = DateTime.MinValue;

    Uri WcSeite => WcSeiteOverride ?? new Uri(WondercraftReihe.Url);

    private void InitKiPodcast() => RegisterProgram(FachTabs, new ProgramSpec(WcKey, WcStudio, "KI-Podcast (Wondercraft)")
    {
        Sentence = "Podcast-Folgen mit der kostenlosen Seite von Wondercraft machen: Trendo plant die Reihe, schreibt den Text zum Einfügen und übernimmt die fertige MP3 ins Studio „Podcast aufnehmen“.",
        Folder = "Podcast",
        ScrollWorkspace = true,
        Templates =
        [
            new("reihe", "Neue Reihe", "Titel, Anzahl der Folgen und Thema je Folge", () => WondercraftReihe.NeueReihe("", 3, 5)),
            new("beispiel", "Beispiel: Balkongarten", "Drei Folgen zum Ausprobieren", () =>
            {
                var r = WondercraftReihe.NeueReihe("Gärtnern auf dem Balkon", 3, 5);
                WondercraftReihe.Thema(r, 1, "Welche Pflanzen auf zwei Quadratmetern gut wachsen");
                WondercraftReihe.Thema(r, 2, "Gießen, Erde und Dünger ohne Fehler");
                WondercraftReihe.Thema(r, 3, "Ernten und für das nächste Jahr planen");
                return r;
            }),
        ],
        Ribbon =
        [
            ("Wondercraft", [
                new ProgramCmd("wc-oeffnen", "Seite öffnen", d => _ = WcOeffnen(d, false), Primary: true, Tip: "Den kostenlosen Podcast-Generator von Wondercraft hier in Trendo öffnen – du bedienst ihn selbst.") { NurPerson = true },
                new ProgramCmd("wc-browser", "Im Browser öffnen", d => _ = WcOeffnen(d, true), Tip: "Dieselbe Seite im normalen Browser – Trendo übernimmt die MP3 genauso aus dem Download-Ordner.") { NurPerson = true },
                new ProgramCmd("wc-abmelden", "Abmelden (Sitzung löschen)", _ => WcAbmelden(), Tip: "Die Wondercraft-Anmeldung im eingebauten Browser verwerfen."),
            ]),
            ("Übernehmen", [
                new ProgramCmd("wc-nachsehen", "Nach neuer MP3 sehen", d => _ = WcNachsehen(d), Tip: "Im Download-Ordner nach einer neuen MP3 sehen (nur nach deiner Zustimmung).") { NurPerson = true },
                new ProgramCmd("wc-ordner", "Podcast-Ordner öffnen", d => Launch(WcOrdner(d)), Tip: "Ordner mit den übernommenen MP3 dieser Reihe öffnen"), // Ordner baut Trendo selbst (SafeName), kein Pfad aus dem Dokument
            ]),
        ],
        Exports =
        [
            new("wc-texte", "Alle Einfügetexte (.txt)", ".txt", (d, f) => { AtomicFile.WriteAllText(UserFile(f), WcAlleTexte(d)); return $"Texte gespeichert: {f}"; }),
        ],
        Workspace = WcFlaeche,
        Status = d =>
        {
            var f = WondercraftReihe.Folgen(d.Data);
            return $"{f.Count} Folge(n) · {f.Count(x => x.Datei.Length > 0)} MP3 übernommen" + (WondercraftReihe.Beobachten(d.Data) ? " · Download-Ordner wird beobachtet" : "");
        },
        Help = "Reihe planen: Titel, Anzahl der Folgen und Thema je Folge eintragen. „Folge starten“ kopiert den fertigen Text und öffnet die Wondercraft-Seite. Dort fügst du ihn ein, "
            + "wählst die Sprache „German“, klickst „Generate“ und lädst die Folge mit „Download“ herunter (dafür verlangt Wondercraft ein kostenloses Konto, das du selbst anlegst). "
            + "Wenn du zugestimmt hast, findet Trendo die neue MP3 im Download-Ordner und fragt, zu welcher Folge sie gehört. „Im Studio „Podcast aufnehmen“ anlegen“ macht daraus "
            + "eine Folge zum Schneiden, mit Kapiteln, Intro und Outro. " + WondercraftReihe.LaengeEhrlich,
    }, "wondercraft", "ki podcast", "ki-podcast", "ai podcast", "podcast generator", "podcast reihe", "podcast-reihe", "podcast erstellen lassen");

    internal string WcOrdner(ProgramDocument d)
    {
        var titel = WondercraftReihe.Titel(d.Data);
        var dir = Path.Combine(WcWurzel, DevStudio.SafeName(titel.Length > 0 ? titel : "Reihe"));
        Directory.CreateDirectory(dir); return dir;
    }

    /// <summary>Podcast-Ordner aller Reihen. Übernommene MP3 liegen darunter; ein umbenannter Reihentitel lässt ältere Folgen im alten Unterordner gültig.</summary>
    internal string WcWurzel => Path.Combine(WorkFolder("Podcast"), "Wondercraft");

    /// <summary>Geprüfter MP3-Pfad einer Folge (<see cref="WondercraftReihe.DateiGrund"/>) – null ohne Datei oder bei Ablehnung (dann mit Grund).
    /// Vor jedem File.Exists, Abspielen, Prüfen und Anlegen.</summary>
    internal string? WcDatei(WondercraftReihe.Folge f, out string? grund)
    {
        grund = null;
        if (f.Datei.Length == 0) return null;
        grund = WondercraftReihe.DateiGrund(f.Datei, WcWurzel, out var voll);
        return grund is null ? voll : null;
    }

    /// <summary>Vorhandene, geprüfte MP3 einer Folge für einen Befehl – sonst null mit verständlicher Meldung.</summary>
    string? WcMp3(ProgramDocument d, int nr, string ohneDatei)
    {
        var f = WondercraftReihe.Folgen(d.Data).ElementAtOrDefault(nr - 1);
        string? meldung = null, pfad = null;
        if (f is null || f.Datei.Length == 0) meldung = ohneDatei;
        else if (WcDatei(f, out var grund) is not { } p) meldung = $"Die MP3 von Folge {nr} nutzt Trendo nicht: {grund} Übernimm die Folge neu aus dem Download-Ordner.";
        else if (!File.Exists(p)) meldung = ohneDatei;
        else pfad = p;
        if (meldung is not null) { _progMsg[WcKey] = meldung; Show(WcKey); }
        return pfad;
    }

    /// <summary>„Abspielen“: im Trendo-Player (Medien), nie über die Windows-Dateizuordnung.</summary>
    public void WcAbspielen(ProgramDocument d, int nr)
    {
        if (WcMp3(d, nr, $"Folge {nr} hat noch keine MP3 – erst herunterladen und übernehmen.") is not { } pfad) return;
        _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.abspielen", $"Folge {nr}");
        MusicPlay([pfad], 0, WcKey);
    }

    static string WcAlleTexte(ProgramDocument d)
    {
        var sb = new StringBuilder(); var titel = WondercraftReihe.Titel(d.Data);
        sb.Append(titel.Length > 0 ? titel : "Podcast-Reihe").Append("\n\n");
        foreach (var f in WondercraftReihe.Folgen(d.Data))
        {
            sb.Append($"Folge {f.Nr}: {(f.Thema.Length > 0 ? f.Thema : "(noch ohne Thema)")}\n");
            if (f.Thema.Length > 0) sb.Append(WondercraftReihe.Text(d.Data, f.Nr)).Append('\n');
            sb.Append('\n');
        }
        sb.Append(WondercraftReihe.LaengeEhrlich).Append('\n').Append(WondercraftReihe.BedingungenHinweis).Append('\n');
        return sb.ToString();
    }

    // ───────────── Seite öffnen (eingebaut oder im normalen Browser), Kinderprofil nur mit Freigabe ─────────────

    /// <summary>Profilordner des eingebauten Browsers (nicht in der Sicherung). Nach „Abmelden“ ein neues, leeres Profil, falls das alte noch belegt ist.</summary>
    string WcProfil
    {
        get
        {
            var zeiger = Path.Combine(_core.DataRoot, "web-wondercraft.aktuell");
            try { if (File.ReadAllText(zeiger).Trim() is { Length: > 0 } n && n.StartsWith("web-wondercraft", StringComparison.Ordinal) && !n.Contains("..") && !n.Contains('/') && !n.Contains('\\')) return Path.Combine(_core.DataRoot, n); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            return Path.Combine(_core.DataRoot, "web-wondercraft");
        }
    }

    /// <summary>Fremde Adresse im normalen Browser – höchstens einmal je 3 Sekunden, damit eine Seite keine Fensterflut auslöst.
    /// Im Kinderprofil nur nach Freigabe eines Erwachsenen: erst eine Anfrage unter „Freigaben“, nach der Freigabe öffnet „Freigegebene Adresse öffnen“
    /// sie genau einmal. Öffentlich für Tests.</summary>
    public void WcExtern(Uri u)
    {
        if (u.Scheme != "https" || _core.Offline) return;
        if (!CanApprove)
        {
            WcExternAufraeumen();
            if (_wcExternFreigaben.Any(f => f.State is ApprovalState.Pending or ApprovalState.Approved && f.Target == u.AbsoluteUri)) return; // schon gefragt oder schon erlaubt
            try { _wcExternFreigaben.Add(_core.Approvals.Request(CurrentPrincipal, WcExternAktion, "Adresse aus dem KI-Podcast im Browser öffnen: " + u.Host, u.AbsoluteUri, TimeSpan.FromMinutes(30))); }
            catch (UnauthorizedAccessException) { _progMsg[WcKey] = NurErwachsene; return; }
            _progMsg[WcKey] = $"„{u.Host}“ öffnet sich erst, wenn ein Erwachsener es unter „Freigaben“ erlaubt."; Show(WcKey);
            return;
        }
        if (DateTime.UtcNow - _wcLetzterStart < TimeSpan.FromSeconds(3)) return;
        _wcLetzterStart = DateTime.UtcNow; LaunchWeb(u.AbsoluteUri);
    }

    const string WcExternAktion = "kipodcast.extern";
    /// <summary>Alle Anfragen des Kindes nach fremden Adressen (nicht nur die letzte): jede freigegebene bekommt einen eigenen Knopf.</summary>
    readonly List<ApprovalRequest> _wcExternFreigaben = [];
    /// <summary>Abgelehnte, abgelaufene und schon ausgeführte Anfragen fallen weg.</summary>
    void WcExternAufraeumen() => _wcExternFreigaben.RemoveAll(f => f.State is not (ApprovalState.Pending or ApprovalState.Approved));
    /// <summary>Freigegebene, noch nicht geöffnete Adressen des Kindes (für Knöpfe und Tests).</summary>
    public IReadOnlyList<ApprovalRequest> WcExternFreigegeben { get { WcExternAufraeumen(); return [.. _wcExternFreigaben.Where(f => f.State == ApprovalState.Approved)]; } }

    /// <summary>Kinderprofil: eine von einem Erwachsenen freigegebene Adresse genau einmal öffnen.</summary>
    public void WcExternOeffnen(string id)
    {
        if (_wcExternFreigaben.FirstOrDefault(x => x.Id == id) is not { State: ApprovalState.Approved } f) return;
        _wcExternFreigaben.Remove(f);
        try { _core.Approvals.Execute(f.Id, WcExternAktion, f.Target, () => true); }
        catch (ApprovalException e) { _progMsg[WcKey] = "Die Freigabe gilt nicht mehr (" + e.Message + ")."; Show(WcKey); return; }
        LaunchWeb(f.Target); _progMsg[WcKey] = ""; Show(WcKey);
    }

    /// <summary>Darf dieser Seitenaufruf in der eingebauten Ansicht laufen? (Ersatzseite der Tests nur mit Rechner und Anschluss.)</summary>
    internal bool WcInnen(Uri u) => WondercraftReihe.Erlaubt(u) || WcSeiteOverride is { } o && u.Scheme == o.Scheme && u.Host == o.Host && u.Port == o.Port;

    /// <summary>Seitenaufruf der Hauptansicht: erlaubt → weiter; sonst abbrechen und (geprüft) im normalen Browser. Öffentlich für Tests.</summary>
    public bool WcSeitenaufruf(Uri u) { if (WcInnen(u)) return true; WcExtern(u); return false; }

    /// <summary>Neues Fenster einer Seite: nie ein eigenes Popup (dafür gälte der Filter nicht). Erlaubte Adressen lädt die vorhandene, gefilterte
    /// Ansicht; alles andere geht geprüft an den normalen Browser. Liefert die Adresse, die die Ansicht laden soll, sonst null. Öffentlich für Tests.</summary>
    public Uri? WcNeuesFenster(Uri? u)
    {
        if (u is null) return null;
        if (WcInnen(u)) return u;
        WcExtern(u); return null;
    }

    NativeWebView WcWeb()
    {
        if (_wcWeb is not null) return _wcWeb;
        var profil = WcProfil;
        var web = new NativeWebView { Name = "wc-web", Height = 640 };
        // eigenes Profil: die Anmeldung bleibt in Trendo, Trendo liest keine Anmeldedaten; „Abmelden“ verwirft es
        web.EnvironmentRequested += (_, e) => { if (e is WindowsWebView2EnvironmentRequestedEventArgs w) { Directory.CreateDirectory(profil); w.UserDataFolder = profil; } };
        web.NavigationStarted += (_, e) => { if (e.Request is { } u && !WcSeitenaufruf(u)) e.Cancel = true; };
        web.NewWindowRequested += (_, e) =>
        {
            e.Handled = true; // immer: ein eigenes Popup-Fenster liefe am Filter vorbei (Sicherheitsprüfung T-0834)
            if (WcNeuesFenster(e.Request) is { } ziel) web.Navigate(ziel);
        };
        return _wcWeb = web;
    }

    /// <summary>Seite öffnen. Erwachsene: sofort (eigener Klick der Person). Kinderprofil: erst eine Anfrage, die ein Erwachsener unter „Freigaben“ erlaubt;
    /// danach öffnet der nächste Klick die Seite genau einmal.</summary>
    public async Task WcOeffnen(ProgramDocument d, bool imBrowser)
    {
        await Task.Yield();
        if (NurPersonSperre(WcKey, imBrowser ? "Im Browser öffnen" : "Seite öffnen")) { Show(WcKey); return; }
        if (_core.Offline) { _progMsg[WcKey] = "Im Offline-Modus öffnet Trendo keine Webseiten."; Show(WcKey); return; }
        var ziel = WcSeite.AbsoluteUri;
        if (!CanApprove)
        {
            if (_wcFreigabe is { } f && f.Target == ziel && f.State == ApprovalState.Approved)
            {
                try { _core.Approvals.Execute(f.Id, WcAktion, ziel, () => true); }
                catch (ApprovalException e) { _wcFreigabe = null; _progMsg[WcKey] = "Die Freigabe gilt nicht mehr (" + e.Message + "). Frag noch einmal."; Show(WcKey); return; }
                _wcFreigabe = null;
            }
            else
            {
                if (_wcFreigabe is { State: ApprovalState.Pending } offen && offen.Target == ziel) { _progMsg[WcKey] = WcKindWartet; Show(WcKey); return; }
                try { _wcFreigabe = _core.Approvals.Request(CurrentPrincipal, WcAktion, "Wondercraft-Seite öffnen (KI-Podcast)", ziel, TimeSpan.FromMinutes(30)); }
                catch (UnauthorizedAccessException) { _progMsg[WcKey] = NurErwachsene; Show(WcKey); return; }
                _progMsg[WcKey] = WcKindWartet; Show(WcKey); return;
            }
        }
        _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.seite", imBrowser ? "browser" : "eingebaut");
        WcLetzteAdresse = ziel;
        if (imBrowser) { LaunchWeb(ziel); _progMsg[WcKey] = "Die Seite ist im normalen Browser offen. Lade die Folge dort herunter – Trendo findet sie im Download-Ordner."; }
        else
        {
            _wcWebOpen = true; _wcDoc = d.Id;
            if (!_opt.Isolated) WcWeb().Navigate(WcSeite);
        }
        WcBeobachten(d);
        Show(WcKey);
    }

    public const string WcStartenGesperrt = "„Folge starten“ ist gesperrt: Diese Folge hat schon eine MP3. Für eine neue Fassung erst „MP3 von der Folge lösen“.";

    public const string WcKindWartet = "Diese Seite öffnet sich erst, wenn ein Erwachsener es erlaubt: im Erwachsenen-Profil unter „Freigaben“. Danach tippst du noch einmal auf „Seite öffnen“.";

    /// <summary>Abmelden: Browser schließen und die Sitzung verwerfen. Lässt sich das Profil nicht löschen (noch belegt), nimmt der Browser beim nächsten Mal
    /// ein neues, leeres Profil – die alte Sitzung wird nie wieder benutzt.</summary>
    public void WcAbmelden()
    {
        _wcWebOpen = false; _wcWeb = null;
        var profil = WcProfil;
        try { if (Directory.Exists(profil)) Directory.Delete(profil, true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            try { File.WriteAllText(Path.Combine(_core.DataRoot, "web-wondercraft.aktuell"), "web-wondercraft-" + DateTime.UtcNow.Ticks); } catch (IOException) { }
        }
        _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.abmelden", "");
        _progMsg[WcKey] = "Abgemeldet – die Wondercraft-Sitzung in Trendo wird nicht mehr benutzt.";
        Show(WcKey);
    }

    // ───────────── Download-Ordner (nur nach Zustimmung) ─────────────

    void WcBeobachten(ProgramDocument d)
    {
        if (!WondercraftReihe.Beobachten(d.Data)) { WcBeobachtungAus(); return; }
        _wcDoc = d.Id;
        if (_wcWatch is not null || _opt.Isolated || !Directory.Exists(BibDownloads)) return;
        try
        {
            _wcWatch = new FileSystemWatcher(BibDownloads, "*.mp3") { NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size, EnableRaisingEvents = true };
            void Gesehen(object? _, FileSystemEventArgs __) => _ui.Post(WcBald);
            _wcWatch.Created += Gesehen; _wcWatch.Renamed += (s, e) => Gesehen(s, e); _wcWatch.Changed += Gesehen;
        }
        catch (Exception e) when (e is IOException or ArgumentException or UnauthorizedAccessException) { _wcWatch = null; }
    }

    void WcBeobachtungAus() { if (_wcWatch is { } w) { w.EnableRaisingEvents = false; w.Dispose(); _wcWatch = null; } }

    /// <summary>Viele Ereignisse beim Schreiben einer Datei: erst 2 s nach dem letzten wird nachgesehen – in der Reihe, in der die Beobachtung begann.</summary>
    void WcBald()
    {
        _wcTimer ??= new Avalonia.Threading.DispatcherTimer(TimeSpan.FromSeconds(2), Avalonia.Threading.DispatcherPriority.Background, async (_, _) =>
        {
            _wcTimer!.Stop();
            if (ProgramActive(WcKey) is { } d && (_wcDoc is null || d.Id == _wcDoc)) await WcNachsehen(d, still: true);
        });
        _wcTimer.Stop(); _wcTimer.Start();
    }

    public void WcZustimmen(ProgramDocument d, bool ja)
    {
        if (NurPersonSperre(WcKey, ja ? "Download-Ordner beobachten" : "Beobachtung beenden")) { Show(WcKey); return; }
        d.Edit(ja ? "Download-Ordner beobachten" : "Beobachtung beendet", x => x["beobachten"] = ja);
        _core.Audit.Append(CurrentPrincipal.Name, ja ? "kipodcast.beobachten.ja" : "kipodcast.beobachten.nein", "");
        if (!ja) WcFund = null;
        WcBeobachten(d);
        _progMsg[WcKey] = ja ? "Trendo sieht im Download-Ordner nach neuen MP3-Dateien, die nach dem Start einer Folge entstehen, und fragt vor jeder Übernahme." : "Trendo beobachtet den Download-Ordner nicht mehr.";
        Show(WcKey);
    }

    /// <summary>Im Download-Ordner nach einer neuen, fertig geschriebenen MP3 sehen und sie zur Bestätigung anbieten.</summary>
    public async Task WcNachsehen(ProgramDocument d, bool still = false)
    {
        if (!still && NurPersonSperre(WcKey, "Nach neuer MP3 sehen")) { Show(WcKey); return; }
        if (!WondercraftReihe.Beobachten(d.Data)) { if (!still) { _progMsg[WcKey] = "Stimme zuerst zu, dass Trendo im Download-Ordner nachsehen darf (Feld „Fertige Folgen übernehmen“)."; Show(WcKey); } return; }
        if (WondercraftReihe.OffenSeit(d.Data) is not { } seit) { if (!still) { _progMsg[WcKey] = "Starte zuerst eine Folge – nur MP3-Dateien, die danach entstehen, kommen in Frage."; Show(WcKey); } return; }
        if (_wcSucht || WcFund is not null) { Show(WcKey); return; }
        _wcSucht = true;
        try
        {
            var dl = BibDownloads;
            var fertig = await Task.Run(() =>
            {
                foreach (var f in WondercraftReihe.Kandidaten(dl, seit, d.Data))
                {
                    try
                    {
                        var vorher = new FileInfo(f).Length; Thread.Sleep(400);
                        if (new FileInfo(f).Length != vorher) continue; // wird noch geschrieben
                        using (File.Open(f, FileMode.Open, FileAccess.Read, FileShare.None)) { }
                        return f;
                    }
                    catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                }
                return null;
            });
            if (fertig is null) { if (!still) _progMsg[WcKey] = "Noch keine neue, fertig geladene MP3 im Download-Ordner."; }
            else { WcFund = fertig; _progMsg[WcKey] = $"Neue MP3 gefunden: „{Path.GetFileName(fertig)}“. Wähle die Folge und bestätige."; }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _progMsg[WcKey] = "Der Download-Ordner ließ sich nicht lesen: " + e.Message; }
        finally { _wcSucht = false; }
        Show(WcKey);
    }

    /// <summary>Ja der Person: Fund der gewählten Folge zuordnen und in den Podcast-Ordner kopieren (das Original bleibt im Download-Ordner).</summary>
    public void WcUebernehmen(ProgramDocument d, int nr)
    {
        if (NurPersonSperre(WcKey, "Übernehmen")) { Show(WcKey); return; }
        if (WcFund is not { } fund) return;
        var ordner = WcOrdner(d); string ziel = "";
        d.Edit($"MP3 für Folge {nr}", x =>
        {
            ziel = WondercraftReihe.Uebernehmen(x, nr, fund, ordner);
            WondercraftReihe.Abhaken(x, nr, WondercraftReihe.Checkliste.Length - 1, true);
            WondercraftReihe.Abhaken(x, nr, WondercraftReihe.Checkliste.Length - 2, true);
        });
        WcFund = null;
        _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.uebernommen", $"Folge {nr} {Path.GetFileName(ziel)}");
        _progMsg[WcKey] = $"Folge {nr} übernommen: {Path.GetFileName(ziel)} ({WondercraftReihe.Herkunft}). Weiter mit „Im Studio „Podcast aufnehmen“ anlegen“.";
    }

    public void WcIgnorieren(ProgramDocument d)
    {
        if (WcFund is not { } fund) return;
        d.Edit("Fund nicht übernommen", x => WondercraftReihe.Ignorieren(x, fund));
        WcFund = null;
        _progMsg[WcKey] = $"„{Path.GetFileName(fund)}“ wird nicht übernommen und nicht wieder angeboten.";
    }

    /// <summary>Übernommene Folge als neues Dokument im Studio „Podcast aufnehmen“ anlegen (Titel, Beschreibung mit Herkunft, erstes Kapitel, Spur).</summary>
    public async Task<ProgramDocument?> WcImPodcastStudio(ProgramDocument d, int nr)
    {
        if (WcMp3(d, nr, $"Folge {nr} hat noch keine MP3 – erst herunterladen und übernehmen.") is not { } mp3) return null;
        var f = WondercraftReihe.Folgen(d.Data)[nr - 1];
        var titel = WondercraftReihe.Titel(d.Data);
        var p = ProgramNew(PodcKey, "leer");
        p.Edit("Aus KI-Podcast (Wondercraft)", x =>
        {
            x["title"] = (titel.Length > 0 ? titel + " – " : "") + $"Folge {nr}: {f.Thema}";
            x["description"] = WondercraftReihe.Beschreibung(d.Data, nr);
            x["chapters"] = "00:00 " + f.Thema + "\n";
            x["herkunft"] = WondercraftReihe.Herkunft;
        });
        await PodcAddFiles(p, [mp3]);
        _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.podcaststudio", $"Folge {nr}");
        return p;
    }

    internal async Task WcStarten(ProgramDocument d, int nr)
    {
        if (NurPersonSperre(WcKey, "Folge starten")) { Show(WcKey); return; }
        if (WondercraftReihe.Folgen(d.Data).ElementAtOrDefault(nr - 1) is { Datei.Length: > 0 }) { _progMsg[WcKey] = WcStartenGesperrt; Show(WcKey); return; } // auch am Befehl, nicht nur am Knopf
        string text;
        try { text = WondercraftReihe.Text(d.Data, nr); d.Edit($"Folge {nr} gestartet", x => { WondercraftReihe.Starten(x, nr, DateTime.Now); WondercraftReihe.Abhaken(x, nr, 0, true); }); }
        catch (InvalidOperationException e) { _progMsg[WcKey] = e.Message; Show(WcKey); return; }
        await WcKopieren(text, $"Text für Folge {nr}");
        if (!_wcWebOpen) await WcOeffnen(d, false);
        else Show(WcKey);
    }

    async Task WcKopieren(string text, string was)
    {
        LastClipboardText = text;
        try { if (Clipboard is { } cb) await cb.SetTextAsync(text); _progMsg[WcKey] = $"{was} kopiert. Auf der Seite einfügen (Strg+V), Sprache „German“ wählen, dann „Generate“."; }
        catch (Exception e) when (e is not OutOfMemoryException) { _progMsg[WcKey] = "Kopieren ging nicht – markiere den Text und kopiere ihn mit Strg+C."; }
    }

    // ───────────── Aussprache- und Klangprüfung (B3) ─────────────

    const string WcOhneWhisper = "Ausspracheprüfung: Auf diesem PC fehlt die Spracherkennung (Whisper). In der KI-Bibliothek unter „Sprache zu Text“ ein Modell laden, dann erneut prüfen. Tonhöhe, Lautstärke und Pausen sind trotzdem gemessen.";

    /// <summary>Ist whisper.cpp mit einem Modell „Sprache zu Text“ aus der KI-Bibliothek eingerichtet?</summary>
    public bool WcWhisperBereit => WhisperModel() is not null;

    /// <summary>whisper.cpp auf einer 16-kHz-WAV: Deutsch, ein Wort je Abschnitt, Sicherheit je Token (-ojf). Null, wenn nicht eingerichtet oder fehlgeschlagen.</summary>
    public async Task<string?> WcWhisperLauf(string wav)
    {
        if (WhisperModel() is not { } modell) return null;
        using var gpu = await GpuSlot("sprache", "KI-Podcast: Aussprache prüfen");
        var basis = Path.Combine(Path.GetDirectoryName(wav)!, Path.GetFileNameWithoutExtension(wav) + "-woerter");
        try
        {
            var r = await Task.Run(() => Cli.Run(KiStore.RuntimeExe(KiRuntime.WhisperCpp), ["-m", KiStore.ModelFile(modell, modell.Files[0]), "-f", wav, "-l", "de", "-ml", "1", "-sow", "-ojf", "-of", basis], timeoutMs: 1_800_000));
            return r.Ok && File.Exists(basis + ".json") ? await File.ReadAllTextAsync(basis + ".json") : null;
        }
        finally { TryDelete(basis + ".json"); }
    }

    /// <summary>Übernommene MP3 lokal prüfen: Klang (Tonhöhe, Lautstärke, Pausen, Tempo) immer, Aussprache mit Whisper gegen die Begriffsliste, wenn
    /// die Spracherkennung eingerichtet ist. Nichts verlässt den PC. Das Ergebnis steht an der Folge.</summary>
    public async Task<bool> WcPruefen(ProgramDocument d, int nr)
    {
        if (WcMp3(d, nr, $"Folge {nr} hat keine MP3 zum Prüfen – erst herunterladen und übernehmen.") is not { } mp3) return false;
        _progMsg[WcKey] = $"Folge {nr} wird geprüft …"; Show(WcKey);
        string? wav = null;
        try
        {
            var buf = await Task.Run(() => AudioFile.Read(mp3));
            string? json = null; string? ohne = null;
            if (WcWhisperOverride is not null || (WcWhisperBereit && !_opt.Isolated))
            {
                wav = Path.Combine(Path.GetTempPath(), "trendo-kipodcast-" + Guid.NewGuid().ToString("N") + ".wav");
                await Task.Run(() => AudioFile.WriteWav(WondercraftKlang.Mono16k(buf), wav));
                json = WcWhisperOverride is { } o ? await o(wav) : await WcWhisperLauf(wav);
                if (json is null) ohne = "Ausspracheprüfung: Die Spracherkennung lief nicht durch. Tonhöhe, Lautstärke und Pausen sind trotzdem gemessen.";
            }
            else ohne = WcOhneWhisper;
            var woerter = json is null ? null : WondercraftKlang.Woerter(json);
            var klang = await Task.Run(() => WondercraftKlang.Messen(buf, woerter));
            var funde = woerter is null ? null : WondercraftKlang.Abgleich(woerter, WondercraftKlang.Begriffe(d.Data));
            d.Edit($"Folge {nr} geprüft", x => WondercraftReihe.PruefungSetzen(x, nr, WondercraftKlang.Ergebnis(klang, funde, ohne, DateTime.Now)));
            _core.Audit.Append(CurrentPrincipal.Name, "kipodcast.pruefen", $"Folge {nr}");
            _progMsg[WcKey] = funde is null ? $"Folge {nr}: Klang gemessen. {(ohne ?? "")}" : $"Folge {nr} geprüft: {funde.Count} {(funde.Count == 1 ? "Stelle" : "Stellen")} zum Anhören.";
            return true;
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or FormatException or System.Text.Json.JsonException or InvalidOperationException or NotSupportedException)
        {
            _progMsg[WcKey] = $"Die Prüfung von Folge {nr} ging nicht: {e.Message}";
            return false;
        }
        finally { if (wav is not null) TryDelete(wav); Show(WcKey); }
    }

    // ───────────── Oberfläche ─────────────

    static readonly IBrush WcWahl = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#26C9A227"));

    static TextBlock WcTitel(string t) => new() { Text = t, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, Raster.A8) };

    static Button WcKnopf(string name, string label, Action click, bool primaer = false, string? tip = null, bool an = true)
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(Raster.A12, 6), Margin = new Thickness(0, 0, Raster.A8, Raster.A8), IsEnabled = an, MinHeight = Raster.Knopf };
        if (primaer) { b.Background = Accent; b.Foreground = OnAccent; }
        AutomationProperties.SetName(b, label);
        if (tip is not null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => click();
        return b;
    }

    Control WcFlaeche(ProgramDocument d)
    {
        WcBeobachten(d);
        var r = d.Data; var folgen = WondercraftReihe.Folgen(r);
        var sp = new StackPanel { Name = "wc-flaeche", Spacing = Raster.A12, MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Raster.A4) };

        // 1. Reihe planen
        var reihe = new StackPanel { Spacing = 6 };
        reihe.Children.Add(WcTitel("Reihe planen"));
        reihe.Children.Add(GeldBeschriftet("Titel der Reihe", GeldFeld(WcKey, "wc-titel", WondercraftReihe.Titel(r), "Titel der Reihe", v =>
        {
            v = v.Trim(); if (v.Length > WondercraftReihe.MaxTitel) throw new ArgumentException($"Der Titel ist zu lang (höchstens {WondercraftReihe.MaxTitel} Zeichen).");
            d.Edit("Titel der Reihe", x => x["titel"] = v);
        }, 520)));
        var anzahl = new ComboBox { Name = "wc-anzahl", ItemsSource = Enumerable.Range(1, WondercraftReihe.MaxFolgen).Select(i => i == 1 ? "1 Folge" : $"{i} Folgen").ToList(), SelectedIndex = Math.Max(0, folgen.Count - 1), MinWidth = 160 };
        AutomationProperties.SetName(anzahl, "Anzahl der Folgen");
        anzahl.SelectionChanged += (_, _) => { var n = anzahl.SelectedIndex + 1; if (n >= 1 && n != WondercraftReihe.Folgen(d.Data).Count) ProgramRun(WcKey, () => d.Edit("Anzahl der Folgen", x => WondercraftReihe.Anzahl(x, n))); };
        reihe.Children.Add(new StackPanel { Spacing = 2, Children = { new TextBlock { Text = "Anzahl der Folgen", Foreground = Muted, FontSize = Schrift.Hilfe }, anzahl } });
        var laengen = new WrapPanel { Name = "wc-laenge" };
        foreach (var m in new[] { 1, 3, 5, 10, 15 })
        {
            var gewaehlt = WondercraftReihe.Minuten(r) == m;
            var b = new Button { Name = $"wc-laenge-{m}", Content = $"{m} Min.", Padding = new Thickness(Raster.A12, 5), Margin = new Thickness(0, 0, 6, 6), MinHeight = Raster.KnopfKlein,
                Background = gewaehlt ? WcWahl : Brushes.Transparent, BorderBrush = gewaehlt ? Accent : Edge, BorderThickness = new Thickness(1) };
            AutomationProperties.SetName(b, $"Wunschlänge: {m} Minuten{(gewaehlt ? ", gewählt" : "")}");
            b.Click += (_, _) => ProgramRun(WcKey, () => d.Edit("Wunschlänge", x =>
            {
                x["minuten"] = m;
                foreach (var f in WondercraftReihe.Folgen(x).Where(f => f.Datei.Length == 0)) WondercraftReihe.FolgeMinuten(x, f.Nr, m);
            }));
            laengen.Children.Add(b);
        }
        reihe.Children.Add(new StackPanel { Spacing = 2, Children = { new TextBlock { Text = "Wunschlänge je Folge", Foreground = Muted, FontSize = Schrift.Hilfe }, laengen } });
        if (WondercraftReihe.LaengeHinweis(WondercraftReihe.Minuten(r)) is { } ehrlich)
            reihe.Children.Add(new TextBlock { Name = "wc-laenge-hinweis", Text = ehrlich, Foreground = TextWarn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(GeldKarte(reihe, "wc-reihe"));

        // 1b. Aussprache: Begriffsliste der Reihe (B2)
        var bg = new StackPanel { Spacing = 6 };
        bg.Children.Add(WcTitel("Aussprache und Begriffe"));
        bg.Children.Add(new TextBlock { Text = "Englische Wörter, Abkürzungen und Namen mit Aussprachehinweis – für den Einfügetext und die Prüfung der MP3.", Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        bg.Children.Add(GeldBeschriftet("Notizen zur Reihe (Namen, Fachwörter, Stil)", GeldFeld(WcKey, "wc-notizen", WondercraftKlang.Notizen(r), "Notizen zur Reihe", v => d.Edit("Notizen", x => WondercraftKlang.NotizenSetzen(x, v)), 640, multi: true)));
        var begriffe = WondercraftKlang.Begriffe(r);
        for (var i = 0; i < begriffe.Count; i++)
        {
            var b = begriffe[i]; var idx = i;
            var zeile = new WrapPanel { Name = $"wc-begriff-{idx}" };
            zeile.Children.Add(new TextBlock { Text = $"„{b.Wort}“ · {b.Art}", Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, MinWidth = 220, Margin = new Thickness(0, 0, Raster.A8, Raster.A8) });
            var hw = GeldFeld(WcKey, $"wc-begriff-hinweis-{idx}", b.Hinweis, $"Aussprachehinweis für {b.Wort}", v => d.Edit($"Aussprache „{b.Wort}“", x => WondercraftKlang.BegriffSetzen(x, b.Wort, v, b.Art)), 360);
            hw.Margin = new Thickness(0, 0, Raster.A8, Raster.A8);
            zeile.Children.Add(hw);
            zeile.Children.Add(WcKnopf($"wc-begriff-weg-{idx}", "Entfernen", () => ProgramRun(WcKey, () => d.Edit($"„{b.Wort}“ entfernt", x => WondercraftKlang.BegriffEntfernen(x, b.Wort))), tip: $"„{b.Wort}“ aus der Begriffsliste nehmen"));
            bg.Children.Add(zeile);
        }
        if (begriffe.Count == 0) bg.Children.Add(new TextBlock { Name = "wc-begriffe-leer", Text = "Noch keine Begriffe. „Begriffe vorschlagen“ sucht in Titel, Themen und Notizen.", Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        // T-0830d: ein Feld zum Hinzufügen übernimmt nicht beim Verlassen oder Autosichern (sonst würde halb Getipptes ein Begriff) – erst „Hinzufügen“ oder Eingabetaste.
        // Der Text ist Ansichtszustand je Dokument: eine abgelehnte Eingabe bleibt nach dem Neuzeichnen stehen (T-0829a2).
        var neu = new TextBox { Name = "wc-begriff-neu", Width = 360, MaxLength = 200, PlaceholderText = "Wort oder Name", Text = _wcBegriffNeu.TryGetValue(d, out var getippt) ? getippt : "" };
        AutomationProperties.SetName(neu, "Eigenen Begriff hinzufügen");
        neu.TextChanged += (_, _) => _wcBegriffNeu.AddOrUpdate(d, neu.Text ?? "");
        void Hinzu() => ProgramRun(WcKey, () =>
        {
            var v = (neu.Text ?? "").Trim();
            if (v.Length == 0) throw new ArgumentException("Schreib erst das Wort oder den Namen ins Feld.");
            d.Edit("Begriff hinzugefügt", x => WondercraftKlang.BegriffSetzen(x, v, "Aussprache prüfen")); // zu lang oder zu viele: Ausnahme, Text bleibt
            _wcBegriffNeu.AddOrUpdate(d, ""); Show(WcKey);
        });
        neu.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Hinzu(); } };
        bg.Children.Add(new WrapPanel { Children = { GeldBeschriftet("Eigenen Begriff hinzufügen (z. B. einen Namen)", neu), GeldBeschriftet(" ", WcKnopf("wc-begriff-hinzu", "Hinzufügen", Hinzu)) } });
        bg.Children.Add(new WrapPanel { Children = { WcKnopf("wc-begriffe-vorschlagen", "Begriffe vorschlagen", () => ProgramRun(WcKey, () =>
        {
            var neu = 0; d.Edit("Begriffe vorgeschlagen", x => neu = WondercraftKlang.Vorschlagen(x));
            _progMsg[WcKey] = neu == 0 ? "Keine neuen Begriffe gefunden. Namen trägst du selbst ein." : $"{neu} {(neu == 1 ? "Begriff" : "Begriffe")} vorgeschlagen – bitte die Hinweise prüfen.";
        }), tip: "Englische Wörter, Abkürzungen und Fremdwörter in Titel, Themen und Notizen finden") } });
        sp.Children.Add(GeldKarte(bg, "wc-begriffe"));

        // 2. Wondercraft-Seite
        var seite = new StackPanel { Spacing = 6 };
        seite.Children.Add(WcTitel("Wondercraft"));
        seite.Children.Add(new TextBlock { Text = "Den Podcast macht die kostenlose Seite von Wondercraft. Du bedienst sie selbst – Trendo füllt dort nichts aus und klickt nichts.", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        seite.Children.Add(new TextBlock { Name = "wc-konto", Text = WondercraftReihe.KontoHinweis, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        seite.Children.Add(new TextBlock { Name = "wc-bedingungen", Text = WondercraftReihe.BedingungenHinweis, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        if (!CanApprove) seite.Children.Add(new TextBlock { Name = "wc-kind", Text = "Im Kinderprofil öffnet sich die Seite erst, wenn ein Erwachsener es erlaubt.", Foreground = TextWarn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        if (!CanApprove)
            foreach (var (ef, i) in WcExternFreigegeben.Select((x, i) => (x, i)))
            {
                var id = ef.Id;
                seite.Children.Add(WcKnopf($"wc-extern-oeffnen-{i}", "Freigegebene Adresse öffnen: " + (Uri.TryCreate(ef.Target, UriKind.Absolute, out var eu) ? eu.Host : ""), () => WcExternOeffnen(id), primaer: true,
                    tip: "Ein Erwachsener hat diese Adresse erlaubt – sie öffnet sich einmal im normalen Browser: " + ef.Target));
            }
        seite.Children.Add(new WrapPanel { Children = {
            WcKnopf("wc-seite-oeffnen", _wcWebOpen ? "Seite schließen" : "Seite in Trendo öffnen", () => { if (_wcWebOpen) { _wcWebOpen = false; Show(WcKey); } else _ = WcOeffnen(d, false); }, true),
            WcKnopf("wc-seite-browser", "Im Browser öffnen", () => _ = WcOeffnen(d, true), tip: "Falls die Anmeldung im Trendo-Fenster nicht klappt: dieselbe Seite im normalen Browser."),
        } });
        if (_wcWebOpen)
        {
            Control view = _opt.Isolated ? new TextBlock { Name = "wc-web", Text = "Testmodus: " + WcSeite.AbsoluteUri + " wird nicht geladen.", Foreground = Muted, Margin = new Thickness(8), TextWrapping = TextWrapping.Wrap } : WcWeb();
            if (view.Parent is Panel alt) alt.Children.Remove(view); else if (view.Parent is Decorator dec) dec.Child = null;
            seite.Children.Add(new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = Edge, BorderThickness = new Thickness(1), Child = view });
            seite.Children.Add(new TextBlock { Text = "Anmeldung klappt hier nicht? „Im Browser öffnen“ – Trendo übernimmt die MP3 genauso aus dem Download-Ordner.", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        }
        if (_wcWebOpen || Directory.Exists(WcProfil)) seite.Children.Add(PlatteZiel(WcKnopf("wc-seite-abmelden", "Bei Wondercraft abmelden (Sitzung löschen)", WcAbmelden), $"die gespeicherte Wondercraft-Anmeldung im Ordner „{WcProfil}“"));
        seite.Children.Add(new WrapPanel { Children = { WcKnopf("wc-bedingungen-oeffnen", "Bedingungen von Wondercraft lesen", () => WcExtern(new Uri(WondercraftReihe.BedingungenUrl)), tip: "Öffnet die Nutzungsbedingungen auf der Seite von Wondercraft im Browser") } });
        var fein = new StackPanel { Name = "wc-feintuning", Spacing = 4 };
        for (var i = 0; i < WondercraftKlang.Feintuning.Length; i++)
        {
            var (schritt, quelle) = WondercraftKlang.Feintuning[i];
            var tb = new TextBlock { Name = $"wc-fein-{i}", Text = $"{i + 1}. {schritt}" + (quelle.Length > 0 ? $" (Quelle: {quelle})" : ""), Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetName(tb, $"Feintuning Schritt {i + 1}: {schritt}");
            fein.Children.Add(tb);
        }
        fein.Children.Add(new TextBlock { Text = WondercraftKlang.FeintuningEhrlich, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        // zugeklappt: die Seite bleibt ruhig (V10: „Einfach“ höchstens 400 Wörter), aufgeklappt mit Tastatur erreichbar
        var feinAuf = new Expander { Name = "wc-feintuning-auf", Header = "Feintuning im Wondercraft-Studio (nach Anmeldung)", IsExpanded = _wcFeinAuf, HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = new Border { Padding = new Thickness(Raster.A4, Raster.A8), Child = fein } };
        AutomationProperties.SetName(feinAuf, "Feintuning im Wondercraft-Studio");
        feinAuf.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty) _wcFeinAuf = feinAuf.IsExpanded; };
        seite.Children.Add(feinAuf);
        sp.Children.Add(GeldKarte(seite, "wc-seite"));

        // 3. Fertige Folgen übernehmen
        var dl = new StackPanel { Spacing = 6 };
        dl.Children.Add(WcTitel("Fertige Folgen übernehmen"));
        if (!WondercraftReihe.Beobachten(r))
        {
            dl.Children.Add(new TextBlock { Text = "Darf Trendo im Download-Ordner nach der fertigen MP3 sehen? Trendo schaut nur nach neuen MP3-Dateien, die nach dem Start einer Folge entstehen, und fragt vor jeder Übernahme.", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
            dl.Children.Add(new WrapPanel { Children = { WcKnopf("wc-beobachten-ja", "Ja, Download-Ordner beobachten", () => WcZustimmen(d, true), true) } });
        }
        else
        {
            dl.Children.Add(new TextBlock { Text = $"Trendo beobachtet den Download-Ordner „{Path.GetFileName(Path.TrimEndingDirectorySeparator(BibDownloads))}“ – nur neue MP3-Dateien nach dem Start einer Folge.", Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
            dl.Children.Add(new WrapPanel { Children = {
                WcKnopf("wc-nachsehen-knopf", "Jetzt nachsehen", () => _ = WcNachsehen(d)),
                WcKnopf("wc-beobachten-aus", "Beobachtung beenden", () => WcZustimmen(d, false)),
            } });
        }
        if (WcFund is { } fund)
        {
            var offen = folgen.Where(f => f.Datei.Length == 0).ToList();
            var fundSp = new StackPanel { Spacing = 6 };
            long groesse = 0; try { groesse = new FileInfo(fund).Length; } catch (IOException) { }
            fundSp.Children.Add(new TextBlock { Name = "wc-fund", Text = $"Neue MP3: „{Path.GetFileName(fund)}“ ({groesse / 1024.0 / 1024.0:0.0} MB). Gehört sie zu dieser Folge?", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
            if (offen.Count == 0) fundSp.Children.Add(new TextBlock { Text = "Alle Folgen haben schon eine MP3.", Foreground = TextWarn, FontSize = Schrift.Text });
            else
            {
                var aktiv = WondercraftReihe.Aktiv(r);
                var wahl = new ComboBox { Name = "wc-fund-folge", ItemsSource = offen.Select(f => $"Folge {f.Nr}: {(f.Thema.Length > 0 ? f.Thema : "ohne Thema")}").ToList(), SelectedIndex = Math.Max(0, offen.FindIndex(f => f.Nr == aktiv)), MinWidth = 320 };
                AutomationProperties.SetName(wahl, "Folge für die gefundene MP3");
                fundSp.Children.Add(wahl);
                fundSp.Children.Add(new WrapPanel { Children = {
                    WcKnopf("wc-fund-ja", "Ja, übernehmen", () => ProgramRun(WcKey, () => WcUebernehmen(d, offen[Math.Max(0, wahl.SelectedIndex)].Nr)), true),
                    WcKnopf("wc-fund-nein", "Nein, nicht übernehmen", () => ProgramRun(WcKey, () => WcIgnorieren(d))),
                } });
            }
            dl.Children.Add(new Border { Padding = new Thickness(Raster.A12), CornerRadius = new CornerRadius(8), BorderBrush = Accent, BorderThickness = new Thickness(1), Background = WcWahl, Child = fundSp });
        }
        sp.Children.Add(GeldKarte(dl, "wc-downloads"));

        // 4. Folgen
        // Checkliste nur bei der aktuellen Folge (gestartet, sonst die erste ohne MP3) – die übrigen zeigen ihren Stand in einer Zeile.
        // Hält die Seite bei 30 Folgen überschaubar (V10: höchstens 40 Knöpfe in „Einfach“); „Folge starten“ macht eine Folge zur aktuellen.
        var aktuell = WondercraftReihe.Aktiv(d.Data) is var akt && akt > 0 ? akt : folgen.FirstOrDefault(f => f.Datei.Length == 0)?.Nr ?? 0;
        foreach (var f in folgen) sp.Children.Add(GeldKarte(WcFolgeKarte(d, f, folgen.Count, f.Nr == aktuell), $"wc-folge-{f.Nr}"));

        if (_progMsg.TryGetValue(WcKey, out var msg) && msg.Length > 0)
            sp.Children.Add(new TextBlock { Name = "wc-meldung", Text = msg, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    Control WcFolgeKarte(ProgramDocument d, WondercraftReihe.Folge f, int anzahl, bool aktuell)
    {
        var nr = f.Nr; var sp = new StackPanel { Spacing = 6 };
        var kopf = f.Datei.Length > 0 ? "MP3 übernommen" : f.Gestartet is { } g ? $"gestartet {g.ToLocalTime():dd.MM. HH:mm}" : "noch nicht gestartet";
        sp.Children.Add(new TextBlock { Text = $"Folge {nr} von {anzahl} · {kopf}", Foreground = Text, FontSize = Schrift.Abschnitt, FontWeight = FontWeight.SemiBold });
        sp.Children.Add(GeldBeschriftet($"Thema von Folge {nr}", GeldFeld(WcKey, $"wc-thema-{nr}", f.Thema, $"Thema von Folge {nr}", v => d.Edit($"Thema Folge {nr}", x => WondercraftReihe.Thema(x, nr, v)), 640)));
        if (f.Thema.Length > 0)
        {
            var text = WondercraftReihe.Text(d.Data, nr);
            sp.Children.Add(new Border { Padding = new Thickness(Raster.A12, Raster.A8), CornerRadius = new CornerRadius(8), BorderBrush = Edge, BorderThickness = new Thickness(1),
                Child = new SelectableTextBlock { Name = $"wc-text-{nr}", Text = text, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap } });
            sp.Children.Add(new WrapPanel { Children = {
                WcKnopf($"wc-starten-{nr}", "Folge starten", () => _ = WcStarten(d, nr), primaer: f.Datei.Length == 0,
                    tip: f.Datei.Length == 0 ? "Text kopieren, Seite öffnen und ab jetzt nach der MP3 dieser Folge sehen" : WcStartenGesperrt, an: f.Datei.Length == 0),
                WcKnopf($"wc-kopieren-{nr}", "Text kopieren", () => _ = WcKopieren(text, $"Text für Folge {nr}").ContinueWith(_ => _ui.Post(() => Show(WcKey)), TaskScheduler.Default)),
            } });
            if (f.Datei.Length > 0) sp.Children.Add(new TextBlock { Name = $"wc-starten-hinweis-{nr}", Text = WcStartenGesperrt, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        }
        else sp.Children.Add(new TextBlock { Text = "Gib ein Thema ein, dann schreibt Trendo den Text zum Einfügen.", Foreground = Muted, FontSize = Schrift.Text });

        var liste = new StackPanel { Name = $"wc-checkliste-{nr}", Spacing = 2 };
        var erledigt = f.Erledigt.Count(e => e);
        if (!aktuell)
        {
            var stand = $"Checkliste: {erledigt} von {WondercraftReihe.Checkliste.Length} Schritten erledigt" + (f.Datei.Length > 0 ? "" : " – erscheint ganz, wenn du diese Folge startest");
            var tb = new TextBlock { Name = $"wc-stand-{nr}", Text = stand, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
            AutomationProperties.SetName(tb, $"Folge {nr}: {stand}");
            sp.Children.Add(tb);
        }
        else for (var k = 0; k < WondercraftReihe.Checkliste.Length; k++)
        {
            var schritt = k;
            var cb = new CheckBox { Name = $"wc-schritt-{nr}-{k}", Content = WondercraftReihe.Checkliste[k], IsChecked = f.Erledigt[k], Foreground = Text };
            AutomationProperties.SetName(cb, $"Folge {nr}, Schritt {k + 1}: {WondercraftReihe.Checkliste[k]}");
            cb.IsCheckedChanged += (_, _) => { var ja = cb.IsChecked == true; if (ja != WondercraftReihe.Folgen(d.Data)[nr - 1].Erledigt[schritt]) ProgramRun(WcKey, () => d.Edit($"Folge {nr}: Schritt {schritt + 1}", x => WondercraftReihe.Abhaken(x, nr, schritt, ja))); };
            liste.Children.Add(cb);
        }
        sp.Children.Add(liste);

        if (f.Datei.Length > 0)
        {
            var pfad = WcDatei(f, out var abgelehnt); // geprüft, bevor Trendo die Datei auch nur sucht
            var da = pfad is not null && File.Exists(pfad);
            var anzeige = abgelehnt is not null ? "Diese MP3 nutzt Trendo nicht: " + abgelehnt + " Übernimm die Folge neu aus dem Download-Ordner."
                : (da ? "MP3: " : "Die MP3 fehlt im Ordner: ") + Path.GetFileName(pfad) + $" ({WondercraftReihe.Herkunft})";
            sp.Children.Add(new TextBlock { Name = $"wc-datei-{nr}", Text = anzeige, Foreground = da ? Text : TextWarn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(new WrapPanel { Children = {
                WcKnopf($"wc-anlegen-{nr}", "Im Studio „Podcast aufnehmen“ anlegen", () => _ = WcImPodcastStudio(d, nr), true, "Folge zum Schneiden, mit Kapiteln, Intro und Outro, MP3 und Feed", da),
                WcKnopf($"wc-abspielen-{nr}", "Abspielen", () => WcAbspielen(d, nr), tip: "Im Trendo-Player anhören", an: da),
                WcKnopf($"wc-loesen-{nr}", "MP3 von der Folge lösen", () => ProgramRun(WcKey, () => d.Edit($"Folge {nr}: MP3 gelöst", x => WondercraftReihe.Loesen(x, nr))), tip: "Die Datei bleibt im Ordner, die Folge kann eine neue MP3 bekommen."),
                WcKnopf($"wc-pruefen-{nr}", "Aussprache und Klang prüfen", () => _ = WcPruefen(d, nr), tip: "Lokal: Begriffe mit Whisper abgleichen, Tonhöhe, Lautstärke und Pausen messen", an: da),
            } });
            var ergebnis = WondercraftKlang.Zeilen(WondercraftReihe.Pruefung(d.Data, nr));
            if (ergebnis.Count > 0)
            {
                var pr = new StackPanel { Name = $"wc-pruefung-{nr}", Spacing = 2 };
                pr.Children.Add(new TextBlock { Text = "Prüfung", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold });
                foreach (var z in ergebnis) pr.Children.Add(new SelectableTextBlock { Text = z, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
                pr.Children.Add(new TextBlock { Text = WondercraftKlang.Ehrlich, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
                sp.Children.Add(new Border { Padding = new Thickness(Raster.A12, Raster.A8), CornerRadius = new CornerRadius(8), BorderBrush = Edge, BorderThickness = new Thickness(1), Child = pr });
            }
        }
        return sp;
    }
}
