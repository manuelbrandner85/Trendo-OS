using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Threading;
using AvaloniaEdit;
using AvaloniaEdit.Document;
using AvaloniaEdit.Highlighting;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Technik.Mcu;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0823b (Etappe 0.9.140 „Technik“): Studio „Mikrocontroller“ (STUDIO-MCU-01) als Programm der Hülle. Drei Ansichten: Pins (Board-Zeichnung, Bauteile, Konfliktprüfung),
/// Code (Editor, Beispiele, Bibliotheken) und Board (übersetzen, hochladen, serieller Monitor). Übersetzt wird mit arduino-cli (GPL-3.0) als getrenntem Programm; es liegt Trendo nie bei.
/// Hochladen, Monitor und Downloads laufen nur nach Vorschau und „Ja“ der Person. Zugangsdaten und Monitor-Ausgabe bleiben im Arbeitsspeicher.
/// Vorbilder nur nach Arbeitsweise: Arduino IDE, PlatformIO, Wokwi. Schaltungen berechnen bleibt SPEC-02.</summary>
public partial class MainWindow
{
    public const string McuKey = "mikrocontroller-programm";
    public const string McuStudio = "STUDIO-MCU-01";
    public static readonly string[] McModes = ["Pins", "Code", "Board"];
    readonly Dictionary<string, int> _mcMode = [];
    readonly Dictionary<string, string> _mcSel = [], _mcRolle = [];
    /// <summary>Zugangsdaten je Dokument – nur im Arbeitsspeicher, nie im Dokument, Export oder Protokoll.</summary>
    readonly Dictionary<string, Dictionary<string, string>> _mcGeheim = [];
    string _mcNeu = "led", _mcPort = "", _mcBauFuer = "";
    TextDocument? _mcDoc; string? _mcFor; DispatcherTimer? _mcTimer;
    /// <summary>Editortext beim letzten Abgleich, der daraus ins Dokument geschriebene Code und ob im Editor noch Zugangsdaten stehen.</summary>
    string _mcSync = "", _mcCode = ""; bool _mcRoh;
    List<McuAnschluss> _mcPorts = [];
    McuBau? _mcBau;
    CancellationTokenSource? _mcMonitor;
    readonly List<string> _mcZeilen = [];
    SelectableTextBlock? _mcAusgabe;
    static readonly IBrush McPlatine = new ImmutableSolidColorBrush(Color.Parse("#1D3A34")), McBelegt = new ImmutableSolidColorBrush(Color.Parse("#D9B24A")), McStift = new ImmutableSolidColorBrush(Color.Parse("#2B2F36")), McEditorBg = new ImmutableSolidColorBrush(Color.Parse("#0E1117")), McEditorFg = new ImmutableSolidColorBrush(Color.Parse("#D4D4D4")), McEditorNr = new ImmutableSolidColorBrush(Color.Parse("#7D8797"));
    static readonly FontFamily McSchrift = new("Cascadia Code, Consolas, Menlo, monospace");

    /// <summary>Tests: Ersatz für arduino-cli. Ohne Ersatz startet Trendo im abgeschotteten Modus kein Programm und berührt keinen Anschluss.</summary>
    public static IMcuSystem? McuSystemOverride { get; set; }
    IMcuSystem? McSystem => McuSystemOverride ?? (_opt.Isolated || _deps.ResolvePath(DependencyCatalog.Get("arduino-cli")) is not { } exe ? null
        : new ArduinoCli(exe, Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoWerkzeuge", "arduino-daten")));
    const string McFehlt = "Zum Übersetzen fehlt arduino-cli. „arduino-cli einrichten …“ lädt es nach deinem Ja vom Hersteller.";

    private void InitMikrocontroller()
    {
        RegisterProgram(FachTabs, McSpec(), "mikrocontroller", "arduino", "esp32", "raspberry pi pico", "nano", "uno", "pinbelegung", "pinplan", "sketch", "ino", "platformio", "serieller monitor", "firmware", "basteln elektronik");
        Closed += (_, _) => _mcMonitor?.Cancel();
    }

    // ---------------- Zustand ----------------

    public static McuProjekt McProjekt(ProgramDocument d) => Mcu.Lesen(d.Data);
    public int McModeOf(ProgramDocument d) => _mcMode.GetValueOrDefault(d.Id);
    public void McSetMode(ProgramDocument d, int m) { McUebernehmen(d); _mcMode[d.Id] = Math.Clamp(m, 0, McModes.Length - 1); }
    McuTeil? McTeil(ProgramDocument d, McuProjekt p) => p.Teile.FirstOrDefault(t => t.Id == _mcSel.GetValueOrDefault(d.Id)) ?? p.Teile.FirstOrDefault();
    Dictionary<string, string> McGeheim(ProgramDocument d) => _mcGeheim.TryGetValue(d.Id, out var g) ? g : _mcGeheim[d.Id] = [];
    public bool McMonitorLaeuft => _mcMonitor is not null;
    public IReadOnlyList<string> McMonitorZeilen => _mcZeilen;

    void McAendern(ProgramDocument d, string label, Action<McuProjekt> change)
    {
        McUebernehmen(d); var p = McProjekt(d); change(p);
        if (Mcu.Problem(p) is { } g) throw new ArgumentException(g);
        GeldSetzen(d, label, Mcu.Json(p));
    }

    /// <summary>Getippten Code ins Dokument übernehmen. Erkannte Zugangsdaten werden vorher durch SECRET_… ersetzt, damit sie nie im Dokument landen.
    /// Mit <paramref name="editorLassen"/> (Automatik beim Tippen) wird nur die gesäuberte Fassung gesichert, der Text im Editor bleibt, wie er ist.</summary>
    public void McUebernehmen(ProgramDocument d, bool editorLassen = false)
    {
        if (_mcDoc is null || _mcFor != d.Id) return;
        _mcTimer?.Stop(); var p = McProjekt(d); var text = _mcDoc.Text; if (text == p.Code) { (_mcSync, _mcCode, _mcRoh) = (text, text, false); return; }
        var neu = text != _mcSync; if (!neu && (!_mcRoh || editorLassen)) return; // nichts getippt: Board gewechselt oder rückgängig gemacht, der Editor zieht beim Zeichnen nach
        var (code, n) = McuGeheim.Saeubern(text);
        if (neu && code != p.Code)
        {
            p.Code = code; if (Mcu.Problem(p) is { } g) { if (editorLassen) return; throw new ArgumentException(g); }
            GeldSetzen(d, "Code geändert", Mcu.Json(p));
        }
        (_mcSync, _mcCode, _mcRoh) = (text, code, n > 0);
        if (n > 0 && !editorLassen) { _mcDoc.Text = code; (_mcSync, _mcRoh) = (code, false); _progMsg[McuKey] = "Erkannte Zugangsdaten stehen nicht mehr im Sketch. Trag sie unter „Board“ ein, dort bleiben sie nur im Arbeitsspeicher."; }
    }

    /// <summary>T-0824i: Was seit dem letzten Takt getippt wurde, gesäubert ins Dokument holen. Läuft vor jedem Sichern und Schließen, damit auch die letzte Sekunde bleibt.</summary>
    void McSichern(ProgramDocument d) { if (_mcFor == d.Id && _mcDoc is { } t && t.TextLength <= Mcu.MaxCode) McUebernehmen(d, editorLassen: true); }

    void McTick(object? s, EventArgs e)
    {
        _mcTimer!.Stop();
        // Stehen Zugangsdaten im Text, kommt die gesäuberte Fassung ins Dokument; der Editor wird erst beim Verlassen, Speichern und vor jedem Befehl angepasst
        if (ProgramActive(McuKey) is { } d) McSichern(d);
    }

    // ---------------- Pins ----------------

    public void McBoard(ProgramDocument d, string board)
    {
        McAendern(d, "Board gewechselt", p => { var eigen = p.Code.Length > 0 && !McErzeugt(p); Mcu.BoardWechseln(p, board); if (!eigen && p.Code.Length > 0) p.Code = Mcu.Sketch(p); });
        _mcBau = null; _progMsg[McuKey] = $"Board: {McuBoards.Von(board).Name}. Die Pins sind neu verteilt.";
    }

    /// <summary>Stammt der Code unverändert aus dem Pinplan? Nur dann darf Trendo ihn neu erzeugen.</summary>
    static bool McErzeugt(McuProjekt p) { try { return p.Code == Mcu.Sketch(p); } catch (InvalidOperationException) { return false; /* Pinplan unvollständig: dann ist der Code nicht daraus erzeugt */ } }

    public void McTeilNeu(ProgramDocument d)
    {
        McAendern(d, "Bauteil hinzugefügt", p => { var t = Mcu.Hinzu(p, _mcNeu); _mcSel[d.Id] = t.Id; _progMsg[McuKey] = t.Pins.Values.Any(v => v.Length == 0) ? $"„{t.Name}“ ist da, aber es ist kein passender Pin mehr frei." : $"„{t.Name}“ liegt an {string.Join(", ", t.Pins.Values)}."; });
        _mcMode[d.Id] = 0;
    }

    public void McTeilWeg(ProgramDocument d) => McAendern(d, "Bauteil gelöscht", p => { var t = McTeil(d, p) ?? throw new InvalidOperationException("Es gibt kein Bauteil zum Löschen."); p.Teile.Remove(t); _progMsg[McuKey] = $"„{t.Name}“ gelöscht. Strg+Z holt es zurück."; });

    public void McTeilFeld(ProgramDocument d, string feld, string wert) => McAendern(d, "Bauteil geändert", p =>
    {
        var t = McTeil(d, p) ?? throw new InvalidOperationException("Wähl zuerst ein Bauteil."); double Z(string was) => (double)GeldBetrag(wert, was);
        switch (feld)
        {
            case "name": t.Name = Mcu.Einzeilig(wert, 40) is { Length: > 0 } n ? n : throw new ArgumentException("Das Bauteil braucht einen Namen."); break;
            case "ma": t.Ma = Z("Strom"); break;
            case "ohm": t.Ohm = Z("Widerstand"); break;
            case "uf": t.Uf = Z("Flussspannung"); break;
            case "adresse": t.Adresse = wert.Trim(); break;
            default: if (Mcu.ArtVon(t.Art).Rollen.All(r => r.Rolle != feld)) throw new ArgumentException("Unbekanntes Feld."); t.Pins[feld] = wert; break;
        }
    });

    /// <summary>Klick auf einen Stift: das gewählte Bauteil dorthin legen. Konflikte zeigt die Prüfung, sie verhindert nichts still.</summary>
    public void McPinKlick(ProgramDocument d, string pin)
    {
        var t = McTeil(d, McProjekt(d)) ?? throw new InvalidOperationException("Füg zuerst ein Bauteil hinzu."); var rollen = Mcu.ArtVon(t.Art).Rollen;
        var rolle = rollen.Select(r => r.Rolle).FirstOrDefault(r => r == _mcRolle.GetValueOrDefault(d.Id)) ?? rollen[0].Rolle;
        if (t.Pins.GetValueOrDefault(rolle) != pin) McTeilFeld(d, rolle, pin);
        _progMsg[McuKey] = $"„{t.Name}“ ({rolle}) liegt an {pin}.";
    }

    // ---------------- Code ----------------

    public void McSketch(ProgramDocument d) { McAendern(d, "Sketch erzeugt", p => { if (p.Teile.Count == 0) throw new InvalidOperationException("Füg zuerst ein Bauteil hinzu."); p.Code = Mcu.Sketch(p); p.Bibliotheken = [.. p.Bibliotheken.Union(Mcu.Noetig(p))]; }); _mcMode[d.Id] = 1; _progMsg[McuKey] = "Sketch aus dem Pinplan erzeugt. Strg+Z holt den alten Code zurück."; }
    public void McBeispiel(ProgramDocument d, string id) { var b = Mcu.Beispiele.First(x => x.Id == id); McAendern(d, "Beispiel geladen", p => p.Code = b.Code); _mcMode[d.Id] = 1; _progMsg[McuKey] = $"Beispiel „{b.Name}“ geladen. Strg+Z holt den alten Code zurück."; }
    public void McBibliothek(ProgramDocument d, string name, bool an) => McAendern(d, an ? "Bibliothek gemerkt" : "Bibliothek entfernt", p => { name = name.Trim(); if (!Mcu.BibliothekOk(name)) throw new ArgumentException("Der Name der Bibliothek ist ungültig."); p.Bibliotheken.Remove(name); if (an) p.Bibliotheken.Add(name); });

    /// <summary>Arduino-Projekt als neues Dokument öffnen; das offene Projekt bleibt, wie es ist.</summary>
    public void McImport(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(McuKey, "Arduino-Projekt einlesen")) return;
        var (p, n, hin) = Mcu.OrdnerLesen(datei); McUebernehmen(d);
        var neu = ProgramNew(McuKey, "leer"); neu.Title = Mcu.Einzeilig(Path.GetFileNameWithoutExtension(datei), 60); GeldSetzen(neu, "Arduino-Projekt eingelesen", Mcu.Json(p)); _mcMode[neu.Id] = 1; _mcBau = null;
        _progMsg[McuKey] = "Arduino-Projekt als neues Dokument geöffnet." + (n > 0 ? $" {(n == 1 ? "1 Stelle mit erkannten Zugangsdaten" : n + " Stellen mit erkannten Zugangsdaten")} ersetzt." : "") + (hin.Count > 0 ? " " + string.Join(" ", hin) : "");
    }

    async Task McImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Arduino-Projekt einlesen")) return;
        if (await PickMediaFile("mc-import", "Arduino-Projekt (.ino)", ["*.ino"]) is { } f) ProgramRun(McuKey, () => McImport(d, f));
    }

    // ---------------- arduino-cli ----------------

    IMcuSystem McCli() => McSystem ?? throw new InvalidOperationException(_opt.Isolated ? "Im abgeschotteten Modus startet Trendo kein arduino-cli." : McFehlt);

    public async Task McEinrichten(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "arduino-cli einrichten")) return;
        _mcMode[d.Id] = 2;
        var r = await InstallMitFreigabe(DependencyCatalog.Get("arduino-cli"), "Arduino-Programme übersetzen und hochladen", () => { _progMsg[McuKey] = "arduino-cli wird geladen (etwa 20 MB, Prüfsumme wird geprüft) …"; Show(McuKey); });
        _progMsg[McuKey] = r switch { null => "Abgebrochen. Es wurde nichts eingerichtet.", true => "arduino-cli ist eingerichtet. Als Nächstes: „Board-Paket laden …“.", _ => _opt.Isolated ? "Testmodus: nichts installiert." : "arduino-cli ließ sich nicht einrichten. Versuch es unter „Zusatzprogramme“ noch einmal." };
        Show(McuKey);
    }

    static async Task<CliAntwort> McLauf(IMcuSystem sys, IReadOnlyList<string> args, int minuten) { var a = await sys.LaufAsync(args, TimeSpan.FromMinutes(minuten)); return a.Code == 0 ? a : throw new InvalidOperationException("arduino-cli meldet: " + McuCli.Kurz(a.Fehler.Length > 0 ? a.Fehler : a.Aus)); }

    static async Task McPaketPruefen(IMcuSystem sys, McuBoard b) { if (!McuCli.PaketDa(b, await McLauf(sys, McuCli.PaketListe(b), 2))) throw new InvalidOperationException($"Das Board-Paket für {b.Name} fehlt noch. Hol es mit „Board-Paket laden …“."); }

    public Task McUebersetzen(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Übersetzen")) return Task.CompletedTask;
        McUebernehmen(d); var p = McProjekt(d); var sys = McCli(); var geheim = new Dictionary<string, string>(McGeheim(d)); _mcMode[d.Id] = 2;
        return GtLetzterLauf = GtLauf(McuKey, "Wird übersetzt …", async () =>
        {
            _mcBau = null; await McPaketPruefen(sys, McuBoards.Von(p.Board));
            var (bau, _) = await McuCli.BauenAsync<object>(sys, p, Mcu.SketchName(d.Title), geheim, Path.GetTempPath());
            _mcBau = bau; _mcBauFuer = McStand(d.Id, p); _progMsg[McuKey] = bau.Meldung + bau.Rest;
        });
    }
    static string McStand(string id, McuProjekt p) => id + "|" + p.Board + "|" + p.Code;
    /// <summary>Alles, was eine Vorschau zum Hochladen zeigt: Projekt samt noch nicht übernommenem Text, Anschluss und Zugangsdaten.</summary>
    string McPlanStand(ProgramDocument d) => string.Join("\n", [d.Data.ToJsonString(), _mcPort, _mcFor == d.Id && _mcDoc is { } t && t.Text != _mcSync ? t.Text : "", .. McGeheim(d).Where(x => x.Value.Length > 0).OrderBy(x => x.Key).Select(x => x.Key + "=" + x.Value)]);

    public bool McPaketPlan(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Board-Paket laden")) return false;
        var b = McuBoards.Von(McProjekt(d).Board); var sys = McCli(); _mcMode[d.Id] = 2;
        return GtPlanZeigen(McuKey, new("mc-paket", $"Board-Paket für {b.Name} laden", [$"„{b.Paket}“ vom Hersteller laden. Es braucht je nach Board etwa 400 MB bis mehrere GB Platz.", "Treiber und Systemeinstellungen bleiben unberührt."], "Den Ordner TrendoWerkzeuge\\arduino-daten löschen.", Ziel: b.Name),
            async () => { foreach (var a in McuCli.PaketLaden(b)) await McLauf(sys, a, 60); return new(true, $"Das Board-Paket für {b.Name} ist da."); }, GtAn(d, () => McProjekt(d).Board));
    }

    public bool McBibPlan(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Bibliotheken laden")) return false;
        McUebernehmen(d); var l = McProjekt(d).Bibliotheken; var sys = McCli(); if (l.Count == 0) throw new InvalidOperationException("Wähl zuerst unter „Code“ eine Bibliothek.");
        _mcMode[d.Id] = 2;
        return GtPlanZeigen(McuKey, new("mc-bibliothek", l.Count == 1 ? "1 Bibliothek laden" : $"{l.Count} Bibliotheken laden", [.. l.Select(x => $"„{x}“ aus dem Arduino-Verzeichnis, samt benötigten Bibliotheken")], "Den Ordner TrendoWerkzeuge\\arduino-daten löschen.", Ziel: string.Join(", ", l)),
            async () => { foreach (var x in l) await McLauf(sys, McuCli.BibliothekLaden(x), 10); return new(true, "Bibliotheken geladen."); }, GtAn(d, () => string.Join("|", McProjekt(d).Bibliotheken)));
    }

    public Task McSuchen(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Boards suchen")) return Task.CompletedTask;
        var sys = McCli(); _mcMode[d.Id] = 2;
        return GtLetzterLauf = GtLauf(McuKey, "Suche angeschlossene Boards …", async () =>
        {
            _mcPorts = McuCli.AnschluesseLesen(await sys.LaufAsync(McuCli.Anschluesse(), TimeSpan.FromMinutes(1)));
            var b = McuBoards.Von(McProjekt(d).Board); _mcPort = (_mcPorts.FirstOrDefault(x => x.Fqbn == b.Fqbn) ?? (_mcPorts.Count == 1 ? _mcPorts[0] : null))?.Port ?? "";
            _progMsg[McuKey] = _mcPorts.Count == 0 ? "Kein Board gefunden. Prüf das USB-Kabel (manche können nur laden)." : _mcPorts.Count == 1 ? "1 Anschluss gefunden." : $"{_mcPorts.Count} Anschlüsse gefunden. Wähl deinen aus.";
        });
    }

    McuAnschluss McAnschluss() => _mcPorts.FirstOrDefault(x => x.Port == _mcPort) ?? throw new InvalidOperationException("Such zuerst die Boards und wähl den Anschluss.");

    public bool McHochladenPlan(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Hochladen")) return false;
        McUebernehmen(d); var p = McProjekt(d); var b = McuBoards.Von(p.Board); var sys = McCli(); _mcMode[d.Id] = 2; var an = McAnschluss(); var geheim = new Dictionary<string, string>(McGeheim(d));
        if (an.Fqbn.Length > 0 && an.Fqbn != b.Fqbn) throw new InvalidOperationException($"Am gewählten Anschluss hängt ein anderes Board ({an.Board}). Stell das Board um oder wähl einen anderen Anschluss.");
        if (Mcu.Pruefen(p).FirstOrDefault(x => x.Fehler) is { } f) throw new InvalidOperationException("Der Pinplan hat noch einen Fehler: " + f.Text);
        return GtPlanZeigen(McuKey, new("mc-hochladen", $"Programm auf {b.Name} laden", ["Sketch übersetzen", $"Auf das Board an {an.Port} schreiben. Angeschlossene Motoren und Relais können sofort schalten."], "Keiner: Das alte Programm auf dem Board wird ersetzt.", Ziel: b.Name), async () =>
        {
            McMonitorStopp(); await McPaketPruefen(sys, b);
            var (bau, r) = await McuCli.BauenAsync(sys, p, Mcu.SketchName(d.Title), geheim, Path.GetTempPath(), (o, t) => sys.LaufAsync(McuCli.Hochladen(b, o, t, an.Port), TimeSpan.FromMinutes(5)));
            _mcBau = bau; _mcBauFuer = McStand(d.Id, p);
            return !bau.Ok ? new(false, bau.Meldung + bau.Rest) : r is { Code: 0 } ? new(true, $"Das Programm läuft auf dem {b.Name}.{bau.Rest}") : new(false, "Das Board hat das Programm nicht angenommen. " + McuGeheim.Schwaerzen(McuCli.Kurz(r?.Fehler ?? ""), geheim.Values) + bau.Rest);
        }, GtAn(d, () => McPlanStand(d)));
    }

    public bool McMonitorPlan(ProgramDocument d)
    {
        if (NurPersonSperre(McuKey, "Seriellen Monitor starten")) return false;
        if (McMonitorLaeuft) throw new InvalidOperationException("Der Monitor läuft schon.");
        var p = McProjekt(d); var sys = McCli(); _mcMode[d.Id] = 2; var an = McAnschluss();
        return GtPlanZeigen(McuKey, new("mc-monitor", "Seriellen Monitor starten", [$"Anschluss {an.Port} mit {p.Baud} Baud öffnen und mitlesen. Viele Boards starten dabei neu."], "„Monitor stoppen“ gibt den Anschluss frei.", Ziel: McuBoards.Von(p.Board).Name), () =>
        {
            var cts = _mcMonitor = new CancellationTokenSource(); _mcZeilen.Clear(); _ = McMitlesen(sys, an.Port, p.Baud, cts);
            return Task.FromResult(new SysErgebnis(true, "Der Monitor liest mit. Die Ausgabe wird nicht gespeichert."));
        }, GtAn(d, () => McProjekt(d) is var q ? $"{q.Board}|{q.Baud}|{_mcPort}" : ""));
    }

    const int McMaxZeilen = 300;

    async Task McMitlesen(IMcuSystem sys, string port, int baud, CancellationTokenSource cts)
    {
        var ende = "Der Monitor ist gestoppt."; var puffer = new Queue<string>(); var geplant = false;
        // Ein Board kann tausende Zeilen je Sekunde schicken: die erste sofort zeigen, danach höchstens alle 100 ms, nur die letzten 300 Zeilen
        void An(string z)
        {
            lock (puffer) { puffer.Enqueue(z.Length > 400 ? z[..400] + " …" : z); if (puffer.Count > McMaxZeilen) puffer.Dequeue(); if (geplant) return; geplant = true; }
            UiThread.Post(() => _ = Zeigen());
        }
        async Task Zeigen() { while (Leeren()) await Task.Delay(100); }
        bool Leeren() { List<string> l; lock (puffer) { if (puffer.Count == 0) return geplant = false; l = [.. puffer]; puffer.Clear(); } McZeilen(cts, l); return true; }
        try
        {
            var a = await sys.LaufAsync(McuCli.Monitor(port, baud), TimeSpan.FromHours(24), An, cts.Token);
            if (!cts.IsCancellationRequested) ende = a.Code == 0 ? "Die Verbindung zum Board ist beendet." : "Der Monitor wurde beendet: " + McuCli.Kurz(a.Fehler);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or TimeoutException or OperationCanceledException or System.ComponentModel.Win32Exception) { if (!cts.IsCancellationRequested) ende = "Der Monitor wurde beendet: " + FriendlyError.Say(ex); }
        UiThread.Post(() => { if (_mcMonitor != cts) return; Leeren(); _mcMonitor = null; _progMsg[McuKey] = ende; if (CurrentView == McuKey) Show(McuKey); });
    }

    void McZeilen(CancellationTokenSource cts, List<string> neu)
    {
        if (_mcMonitor != cts) return;
        _mcZeilen.AddRange(neu); if (_mcZeilen.Count > McMaxZeilen) _mcZeilen.RemoveRange(0, _mcZeilen.Count - McMaxZeilen);
        if (_mcAusgabe is { } t) t.Text = McMonitorText();
    }
    /// <summary>Neueste Zeile oben, damit sie ohne Scrollen sichtbar ist.</summary>
    string McMonitorText() => string.Join("\n", _mcZeilen.AsEnumerable().Reverse());

    public void McMonitorStopp() { if (_mcMonitor is { } c) { _mcMonitor = null; c.Cancel(); _progMsg[McuKey] = "Der Monitor ist gestoppt."; } }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction McKiTeile => new(new AssistAction("bauteile.anlegen", "Bauteile in den Pinplan legen: teile = Arten mit Komma getrennt. Trendo verteilt die Pins und schreibt den Sketch",
        ["bauteil", "led", "taster", "sensor", "servo", "display", "pin", "arduino", "esp32", "pico", "anlegen", "anschließen"],
        [new AssistParam("teile", "Arten mit Komma: " + string.Join(", ", Mcu.Arten.Select(a => a.Id))), new AssistParam("board", "uno, nano, esp32 oder pico; nur bei leerem Pinplan", Required: false)]),
        (d, a) =>
        {
            var arten = (a.GetValueOrDefault("teile") ?? "").Split([',', ';', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim('"', '[', ']', ' ').ToLowerInvariant()).ToList();
            if (arten.Count is 0 or > 15) throw new InvalidOperationException("Die KI hat keine brauchbare Bauteilliste geliefert. Nichts übernommen.");
            McAendern(d, "Bauteile hinzugefügt (KI)", p =>
            {
                var eigen = p.Code.Length > 0 && !McErzeugt(p); var board = (a.GetValueOrDefault("board") ?? "").Trim().ToLowerInvariant();
                if (board.Length > 0 && board != p.Board) { if (p.Teile.Count > 0 || eigen) throw new InvalidOperationException("Das Board wechselst du selbst, weil schon etwas geplant ist. Nichts übernommen."); Mcu.BoardWechseln(p, board); }
                foreach (var x in arten) { var t = Mcu.Hinzu(p, x); if (t.Pins.Values.Any(v => v.Length == 0)) throw new InvalidOperationException($"Für „{t.Name}“ ist kein passender Pin frei. Nichts übernommen."); }
                if (!eigen) { p.Code = Mcu.Sketch(p); p.Bibliotheken = [.. p.Bibliotheken.Union(Mcu.Noetig(p))]; }
            });
            _progMsg[McuKey] = $"KI: {(arten.Count == 1 ? "1 Bauteil" : arten.Count + " Bauteile")} hinzugefügt.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Bauteile dazu. Auf ein Board wird nichts geladen. Ein Rückgängig-Schritt nimmt es zurück." };

    /// <summary>Nach jeder KI-Änderung: vorhandene Bauteile und eigener Code bleiben; neuer Code nur genau so, wie Trendo ihn aus dem Pinplan erzeugt.</summary>
    public static string? McKiCheck(JsonObject vorher, JsonObject nachher)
    {
        const string nein = "Die KI darf hier nur Bauteile hinzufügen. Vorhandene Bauteile, eigener Code und Einstellungen bleiben bei dir.";
        var a = Mcu.Lesen(vorher); var b = Mcu.Lesen(nachher); var eigen = a.Code.Length > 0 && !McErzeugt(a);
        if (b.Code != a.Code && (eigen || !McErzeugt(b))) return nein;
        if (b.Board != a.Board && (a.Teile.Count > 0 || eigen)) return nein;
        if (!b.Bibliotheken.SequenceEqual(a.Bibliotheken) && !b.Bibliotheken.SequenceEqual(a.Bibliotheken.Union(Mcu.Noetig(b)))) return nein;
        b.Teile = [.. b.Teile.Take(a.Teile.Count)]; b.Code = a.Code; b.Bibliotheken = a.Bibliotheken; if (b.Board != a.Board) { b.Board = a.Board; b.Wlan = a.Wlan; }
        return Mcu.Json(a).ToJsonString() == Mcu.Json(b).ToJsonString() ? null : nein;
    }

    /// <summary>Sicht der KI: Board, Arten und Pins. Code, Namen und Notiz bleiben weg.</summary>
    public static JsonObject McKiView(JsonObject data) { var p = Mcu.Lesen(data); p.Code = ""; p.Notiz = ""; foreach (var t in p.Teile) t.Name = Mcu.ArtVon(t.Art).Name; return Mcu.Json(p); }

    ProgramSpec McSpec() => new(McuKey, McuStudio, "Mikrocontroller")
    {
        Sentence = "Bauteile an Arduino, ESP32 oder Pico planen, Pin-Konflikte finden, Sketch schreiben, übersetzen und nach deinem Ja hochladen.",
        Folder = "Mikrocontroller", FillHeight = true,
        GroupLevels = new() { ["Pinplan"] = 0, ["Code"] = 0, ["Board"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Leeres Projekt", "Arduino Uno, noch ohne Bauteile", Mcu.Neu),
            new("beispiel", "LED, Taster und Regler", "Arduino Uno mit fertigem Sketch", Mcu.Beispiel),
            new("esp32", "ESP32 mit Display", "Nachtlicht, Lichtsensor und I2C-Display", Mcu.BeispielEsp),
        ],
        Ribbon =
        [
            ("Pinplan", [
                new ProgramCmd("mc-teil", "Bauteil hinzufügen", McTeilNeu, Primary: true, Tip: "Trendo sucht einen passenden freien Pin") { NoKi = true },
                new ProgramCmd("mc-del", "Bauteil löschen", McTeilWeg, Level: 1) { NoKi = true },
            ]),
            ("Code", [
                new ProgramCmd("mc-sketch", "Sketch aus Pinplan", McSketch, Tip: "Testprogramm für alle Bauteile erzeugen") { NoKi = true },
                new ProgramCmd("mc-import", "Arduino-Projekt einlesen …", d => _ = McImportWaehlen(d), Tip: "Die .ino-Datei im Projektordner wählen", Level: 1) { NurPerson = true },
            ]),
            ("Board", [
                new ProgramCmd("mc-uebersetzen", "Übersetzen", d => _ = McUebersetzen(d), Tip: "Sketch mit arduino-cli prüfen, ohne Board (F5)") { NurPerson = true },
                new ProgramCmd("mc-suchen", "Boards suchen", d => _ = McSuchen(d), Tip: "Angeschlossene Boards auflisten") { NurPerson = true },
                new ProgramCmd("mc-hochladen", "Hochladen …", d => McHochladenPlan(d), Tip: "Erst Vorschau, dann dein Ja") { NurPerson = true },
                new ProgramCmd("mc-monitor", "Monitor starten …", d => McMonitorPlan(d), Tip: "Ausgaben des Boards mitlesen", Level: 1) { NurPerson = true },
                new ProgramCmd("mc-stopp", "Monitor stoppen", _ => { if (NurPersonSperre(McuKey, "Monitor stoppen")) return; if (!McMonitorLaeuft) throw new InvalidOperationException("Der Monitor läuft nicht."); McMonitorStopp(); }, Level: 1) { NurPerson = true },
                new ProgramCmd("mc-paket", "Board-Paket laden …", d => McPaketPlan(d), Tip: "Compiler und Dateien für das gewählte Board", Level: 1) { NurPerson = true },
                new ProgramCmd("mc-bib", "Bibliotheken laden …", d => McBibPlan(d), Level: 1) { NurPerson = true },
                new ProgramCmd("mc-einrichten", "arduino-cli einrichten …", d => _ = McEinrichten(d), Tip: "Werkzeug zum Übersetzen, GPL-3.0, etwa 20 MB") { NurPerson = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("mc-v-pins", "Pins", d => McSetMode(d, 0)) { NoKi = true },
                new ProgramCmd("mc-v-code", "Code", d => McSetMode(d, 1)) { NoKi = true },
                new ProgramCmd("mc-v-board", "Board", d => McSetMode(d, 2)) { NoKi = true },
            ]),
        ],
        MainStep = d =>
        {
            var p = McProjekt(d);
            return p.Code.Length == 0 ? p.Teile.Count == 0 ? "mc-teil" : "mc-sketch" : McSystem is null ? "mc-einrichten" : _mcBau is not { Ok: true } || _mcBauFuer != McStand(d.Id, p) ? "mc-uebersetzen" : _mcPort.Length == 0 ? "mc-suchen" : "mc-hochladen";
        },
        Exports =
        [
            new("ordner", "Arduino-Projekt (Ordner mit .ino)", ".ino", (d, f) => { McUebernehmen(d); return Mcu.OrdnerSchreiben(McProjekt(d), f); }) { Targets = (d, f) => Mcu.OrdnerZiele(McProjekt(d), f) },
            new("pdf", "Pinplan (PDF)", ".pdf", (d, f) => RzAtomic(f, t => File.WriteAllBytes(t, Mcu.PinPdf(McProjekt(d), d.Title)))),
            new("csv", "Pinplan (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Mcu.PinCsv(McProjekt(d)), new UTF8Encoding(true)))),
            new("zip", "Arduino-Projekt (ZIP)", ".zip", (d, f) => { McUebernehmen(d); return RzAtomic(f, t => Mcu.Zip(McProjekt(d), Mcu.SketchName(d.Title), t)); }),
        ],
        SimpleExports = 2,
        SimplePrefer = ["mc-teil", "mc-sketch", "mc-uebersetzen", "mc-hochladen"],
        KiActions = [McKiTeile], KiCheck = McKiCheck, KiView = McKiView, KiNurSicht = true, KiSichtExporte = ["csv"],
        KiLocked = ["board", "teile", "code", "bibliotheken", "baud", "wlan", "notiz"],
        KiHint = "Mit „bauteile.anlegen“ legst du Bauteile in den Pinplan – GENAU EIN Schritt mit teile (Arten mit Komma, nur aus dieser Liste: " + string.Join(", ", Mcu.Arten.Select(a => a.Id)) + "; zwei LEDs = „led, led“) und optional board (uno, nano, esp32, pico). "
               + "Pins und Sketch macht Trendo. Du lädst nie etwas auf ein Board und nennst keine Zugangsdaten. „bauteile.anlegen“ ist der einzige Schritt.",
        Menus = d => [new("Board", [new("mc-key-bau", "Übersetzen", () => ProgramRun(McuKey, () => _ = McUebersetzen(d)), "F5")])],
        FirstStepStreifen = true, FirstStep = new("Bauteil hinzufügen", "Wähl links Board und Bauteil. Trendo sucht einen passenden Pin und meldet Konflikte.", McTeilNeu, d => McProjekt(d) is { Teile.Count: 0, Code.Length: 0 }) { Befehl = "mc-teil" },
        Workspace = McWorkspace, DataCheck = d => McProjekt(d), Properties = McProperties,
        Status = d => { var p = McProjekt(d); var f = Mcu.Pruefen(p); int n = f.Count(x => x.Fehler), w = f.Count - n; return $"{McuBoards.Von(p.Board).Name} · {(p.Teile.Count == 1 ? "1 Bauteil" : p.Teile.Count + " Bauteile")} · " + (f.Count == 0 ? "keine Konflikte" : $"{(n == 1 ? "1 Fehler" : n + " Fehler")}, {(w == 1 ? "1 Hinweis" : w + " Hinweise")}"); },
        Help = "Unter „Pins“ legst du Bauteile an das Board. Trendo prüft doppelte Belegung, reine Eingänge, Boot-Pins, Spannung und Strom; die Grenzwerte stehen mit Quelle rechts. Ein Klick auf einen Stift legt das gewählte Bauteil dorthin. "
             + "„Sketch aus Pinplan“ schreibt ein Testprogramm, das du unter „Code“ weiterbearbeitest. Zum Übersetzen nutzt Trendo arduino-cli, ein getrenntes Programm unter GPL-3.0. Hochladen und Monitor starten nur nach Vorschau und deinem Ja und nur in Erwachsenen-Profilen. "
             + "WLAN-Name und Passwort trägst du unter „Board“ ein. Sie bleiben im Arbeitsspeicher und fehlen in jedem Export; auf das Board kommen sie beim Hochladen. Stehen Zugangsdaten im Sketch, ersetzt Trendo die erkannten. Sieh ihn vor dem Weitergeben trotzdem selbst kurz durch. Eine vorhandene arduino_secrets.h überschreibt der Export nicht. Der ältere Nano-Bootloader wird nicht unterstützt. 230 V gehören in Fachhand.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control McWorkspace(ProgramDocument d)
    {
        var p = McProjekt(d); var mode = McModeOf(d); _mcAusgabe = null; var fehler = Mcu.Pruefen(p).Count(x => x.Fehler);
        var kopf = GtAnsichten(McuKey, "mc", McModes, mode, i => ProgramRun(McuKey, () => McSetMode(d, i)), i => i == 0 && fehler > 0 ? $"Pins ({fehler} Fehler)" : McModes[i]);
        var grid = WorkSurface.Mark(GtRahmen("mc-work", McuKey, "mc", kopf, mode switch { 1 => McCodeView(d, p), 2 => McBoardView(d, p), _ => McPinView(d, p) }), "Board-Zeichnung mit Pinplan, Sketch-Editor und Monitor (wie Arduino IDE)");
        if (p.Code.Length > 0)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); var h = new TextBlock { Name = "mc-export-hinweis", Text = "Vor dem Export: " + McuGeheim.ExportHinweis, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, Raster.A8, 0, 0) };
            Grid.SetRow(h, 3); grid.Children.Add(h);
        }
        BueroFileDrop(grid, McuKey, BueroExt(".ino"), "eine .ino-Datei", (doc, files) => ProgramRun(McuKey, () => McImport(doc, files[0])));
        return grid;
    }

    Control McF(string name, string label, string wert, Action<string> commit, double breite = 110) => GeldBeschriftet(label, GeldFeld(McuKey, name, wert, label, commit, breite));

    Control McPinView(ProgramDocument d, McuProjekt p)
    {
        var b = McuBoards.Von(p.Board); var sel = McTeil(d, p); var bef = Mcu.Pruefen(p);
        var left = new StackPanel { Name = "mc-liste", Spacing = 2 };
        left.Children.Add(HbWahl("mc-board", "Board", [.. McuBoards.Alle.Select(x => x.Name)], Array.FindIndex(McuBoards.Alle, x => x.Id == p.Board), i => ProgramRun(McuKey, () => McBoard(d, McuBoards.Alle[i].Id)), 250));
        left.Children.Add(HbWahl("mc-neu", "Neues Bauteil", [.. Mcu.Arten.Select(x => x.Name)], Array.FindIndex(Mcu.Arten, x => x.Id == _mcNeu), i => _mcNeu = Mcu.Arten[i].Id, 250));
        left.Children.Add(new WrapPanel { Margin = new Thickness(0, 0, 0, Raster.A8), Children = { GeldKnopf("mc-neu-add", "Bauteil hinzufügen", () => ProgramRun(McuKey, () => McTeilNeu(d))) } });
        left.Children.Add(H($"Bauteile ({p.Teile.Count})", Schrift.Zwischentitel));
        if (p.Teile.Count == 0) left.Children.Add(P("Noch leer.", Muted));
        for (var i = 0; i < p.Teile.Count; i++)
        {
            var t = p.Teile[i]; var id = t.Id; var pins = string.Join(", ", t.Pins.Select(x => t.Pins.Count == 1 ? x.Value : $"{x.Key} {x.Value}")); var kaputt = bef.Any(x => x.Fehler && x.TeilId == t.Id);
            var row = GtListenZeile("mc-item-" + i, t.Name, (kaputt ? "Fehler · " : "") + (pins.Length > 0 ? pins : "kein Pin"), t.Id == sel?.Id, kaputt, $"{t.Name}, {pins}" + (kaputt ? ", Fehler" : ""), () => { _mcSel[d.Id] = id; Show(McuKey); });
            row.ContextMenu = BueroMenu(McuKey, "mc-item-menu-" + i, () => _mcSel[d.Id] = id, ("mc-m-del", "Löschen", () => McTeilWeg(d), true));
            left.Children.Add(row);
        }
        var right = new StackPanel { Name = "mc-detail", Spacing = Raster.A8 };
        var pruef = new StackPanel { Name = "mc-befunde", Spacing = 0 };
        if (p.Teile.Count > 0 && bef.Count == 0) pruef.Children.Add(GtZeile("mc-befund-ok", "Keine Konflikte gefunden.", true));
        for (var i = 0; i < bef.Count; i++) pruef.Children.Add(GtZeile("mc-befund-" + i, (bef[i].Fehler ? "Fehler: " : "Hinweis: ") + bef[i].Text, bef[i].Fehler ? false : null));
        right.Children.Add(pruef);
        if (sel is not null) right.Children.Add(McTeilDetail(d, p, b, sel));
        right.Children.Add(McZeichnung(d, p, b, sel, bef));
        return GtZweiSpalten("mc", left, right, 310);
    }

    Control McTeilDetail(ProgramDocument d, McuProjekt p, McuBoard b, McuTeil t)
    {
        var a = Mcu.ArtVon(t.Art); var sp = new StackPanel { Spacing = 2 }; var ids = b.Pins.Where(x => x.Sperre.Length == 0).Select(x => x.Id).ToList();
        var z = new WrapPanel { Children = { McF("mc-f-name", "Name", t.Name, v => McTeilFeld(d, "name", v), 180) } };
        foreach (var (rolle, _) in a.Rollen) z.Children.Add(HbWahl("mc-f-pin-" + rolle.ToLowerInvariant(), a.Rollen.Length == 1 ? "Pin" : "Pin für " + rolle, ids, ids.IndexOf(t.Pins.GetValueOrDefault(rolle) ?? ""), i => ProgramRun(McuKey, () => McTeilFeld(d, rolle, ids[i])), 100));
        if (t.Art.StartsWith("led", StringComparison.Ordinal)) { z.Children.Add(McF("mc-f-ohm", "Widerstand Ω", t.Ohm.ToString("0.##"), v => McTeilFeld(d, "ohm", v), 100)); z.Children.Add(McF("mc-f-uf", "Flussspannung V", t.Uf.ToString("0.##"), v => McTeilFeld(d, "uf", v))); }
        else if (a.Rollen.Any(r => (r.Braucht & PinKann.Aus) != 0)) z.Children.Add(McF("mc-f-ma", "Strom mA (0 = Vorgabe)", t.Ma.ToString("0.##"), v => McTeilFeld(d, "ma", v), 150));
        if (t.Art == "i2c") z.Children.Add(McF("mc-f-adresse", "I2C-Adresse, z. B. 0x3C", t.Adresse, v => McTeilFeld(d, "adresse", v), 150));
        sp.Children.Add(z);
        if (a.Rollen.Length > 1)
        {
            var w = new WrapPanel(); var aktiv = a.Rollen.Any(r => r.Rolle == _mcRolle.GetValueOrDefault(d.Id)) ? _mcRolle[d.Id] : a.Rollen[0].Rolle; w.Children.Add(new TextBlock { Text = "Klick auf das Board setzt:", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            foreach (var (rolle, _) in a.Rollen) w.Children.Add(GeldKnopf("mc-rolle-" + rolle.ToLowerInvariant(), rolle, () => { _mcRolle[d.Id] = rolle; Show(McuKey); }).Also(x => { if (rolle == aktiv) { x.BorderBrush = Accent; x.Background = GeldWahl; } }));
            sp.Children.Add(w);
        }
        var ma = Mcu.Strom(b, t); sp.Children.Add(new TextBlock { Name = "mc-strom", Text = (a.Rollen.Any(r => (r.Braucht & PinKann.Aus) != 0) ? $"{ma:0.#} mA am Pin. " : "") + a.Hinweis, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        return sp;
    }

    /// <summary>Eigene, vereinfachte Zeichnung: Board von oben, Stifte in echter Reihenfolge. Belegte Stifte in Gold, Konflikte mit rotem Rand.</summary>
    static readonly IBrush McGesperrt = new ImmutableSolidColorBrush(Color.Parse("#B8C4C0")); // T-0830c: das Board ist in jedem Design dunkelgrün
    Control McZeichnung(ProgramDocument d, McuProjekt p, McuBoard b, McuTeil? sel, List<McuBefund> bef)
    {
        const double Z = 24, PW = 68, X0 = 170, Breit = 190, T = 26; var n = Math.Max(b.Links.Length, b.Rechts.Length);
        var c = new Canvas { Name = "mc-zeichnung", Width = 2 * X0 + Breit, Height = n * Z + T + 14 };
        void An(Control x, double l, double t) { Canvas.SetLeft(x, l); Canvas.SetTop(x, t); c.Children.Add(x); }
        An(new Border { Width = Breit, Height = n * Z + 18, Background = McPlatine, CornerRadius = new CornerRadius(8), BorderBrush = GeldLinie, BorderThickness = new Thickness(1) }, X0, T - 10);
        An(new Border { Width = 50, Height = 24, Background = Muted, CornerRadius = new CornerRadius(3), Child = new TextBlock { Text = "USB", Foreground = ThemeIsLight ? Brushes.White : HbDunkel, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }, X0 + Breit / 2 - 25, b.UsbUnten ? T + n * Z - 10 : 2);
        An(new Border { Width = 46, Height = 90, Background = McStift, CornerRadius = new CornerRadius(4), Child = new LayoutTransformControl { LayoutTransform = new RotateTransform(90), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = b.Chip, Foreground = Brushes.White, FontSize = Schrift.Hilfe } } }, X0 + Breit / 2 - 23, T + n * Z / 2 - 45);
        foreach (var (reihe, seite) in new[] { (b.Links, 0), (b.Rechts, 1) })
            for (var i = 0; i < reihe.Length; i++)
            {
                var pin = reihe[i]; var id = pin.Id.Trim(); var y = T + (n - reihe.Length + i) * Z; var teile = p.Teile.Where(t => t.Pins.ContainsValue(pin.Id) && pin.IstGpio).ToList(); var x = seite == 0 ? X0 : X0 + Breit - PW;
                var fehler = pin.IstGpio && bef.Any(q => q.Fehler && q.Pin == pin.Id);
                var text = new TextBlock { Text = id, FontSize = Schrift.Hilfe, Foreground = pin.IstGpio && pin.Sperre.Length == 0 ? teile.Count > 0 ? HbDunkel : Brushes.White : McGesperrt, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                if (pin.IstGpio && pin.Sperre.Length == 0)
                {
                    var k = new Button { Name = "mc-pin-" + id, Width = PW, Height = Z - 1, MinHeight = 0, Padding = default, Content = text, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Background = teile.Count > 0 ? McBelegt : McStift, BorderThickness = new Thickness(fehler ? 2 : 1), BorderBrush = fehler ? K4Bad : teile.Contains(sel!) ? Accent : GeldLinie, CornerRadius = new CornerRadius(3) };
                    if (teile.Count > 0) k.Resources["ButtonBackgroundPointerOver"] = k.Resources["ButtonBackgroundPressed"] = McBelegt; // dunkle Schrift braucht auch unter der Maus den hellen Grund
                    var info = id + (teile.Count > 0 ? ": " + string.Join(", ", teile.Select(t => t.Name)) : ": frei") + (pin.Warnung.Length > 0 ? ". " + pin.Warnung : ""); ToolTip.SetTip(k, info); AutomationProperties.SetName(k, info + (fehler ? " Fehler." : ""));
                    var pid = pin.Id; k.Click += (_, _) => ProgramRun(McuKey, () => McPinKlick(d, pid)); An(k, x, y);
                }
                else { var s = new Border { Width = PW, Height = Z - 1, Child = text }; if (pin.Sperre.Length > 0) ToolTip.SetTip(s, pin.Sperre); An(s, x, y); }
                if (teile.Count > 0) An(new TextBlock { Text = string.Join(", ", teile.Select(t => t.Name)), Width = X0 - 10, TextAlignment = seite == 0 ? TextAlignment.Right : TextAlignment.Left, TextTrimming = TextTrimming.CharacterEllipsis, Foreground = fehler ? K4Bad : TextAkzent, FontSize = Schrift.Hilfe }, seite == 0 ? 0 : X0 + Breit + 10, y + 4);
            }
        AutomationProperties.SetName(c, $"{b.Name} von oben, USB-Buchse {(b.UsbUnten ? "unten" : "oben")}");
        return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
    }

    Control McCodeView(ProgramDocument d, McuProjekt p)
    {
        if (_mcFor is { } vorher && vorher != d.Id && ProgramDocs(McuKey).FirstOrDefault(x => x.Id == vorher) is { } alt) McSichern(alt); // anderer Reiter
        if (_mcFor != d.Id || _mcDoc is null) { _mcDoc = new TextDocument(p.Code); _mcFor = d.Id; (_mcSync, _mcCode, _mcRoh) = (_mcDoc.Text, p.Code, false); }
        else if (_mcDoc.Text != p.Code && _mcDoc.Text == _mcSync && (!_mcRoh || p.Code != _mcCode)) { (_mcSync, _mcCode, _mcRoh) = (p.Code, p.Code, false); _mcDoc.Text = p.Code; } // Rückgängig, Board gewechselt oder neuer Sketch
        CodeDarkColors();
        var ed = new TextEditor { Name = "mc-editor", Document = _mcDoc, ShowLineNumbers = true, FontFamily = McSchrift, FontSize = 14, Background = McEditorBg, Foreground = McEditorFg, LineNumbersForeground = McEditorNr, Padding = new Thickness(6, 4), SyntaxHighlighting = HighlightingManager.Instance.GetDefinition("C++") };
        ed.Options.ConvertTabsToSpaces = true; ed.Options.IndentationSize = 2; ed.Options.EnableHyperlinks = false; AutomationProperties.SetName(ed, "Sketch");
        _mcTimer ??= new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; _mcTimer.Tick -= McTick; _mcTimer.Tick += McTick;
        ed.TextChanged += (_, _) => { _mcTimer.Stop(); _mcTimer.Start(); };
        ed.AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.S && e.KeyModifiers.HasFlag(KeyModifiers.Control)) ProgramRun(McuKey, () => McUebernehmen(d)); }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        ed.LostFocus += (_, _) => { if (_mcDoc.Text != McProjekt(d).Code) ProgramRun(McuKey, () => McUebernehmen(d)); };
        var left = new StackPanel { Name = "mc-code-seite", Spacing = 4 };
        left.Children.Add(H("Beispiele", Schrift.Zwischentitel));
        foreach (var (id, name, _) in Mcu.Beispiele) { var i = id; left.Children.Add(GtListenZeile("mc-bsp-" + id, name, "ersetzt den Code", false, false, "Beispiel laden: " + name, () => ProgramRun(McuKey, () => McBeispiel(d, i)))); }
        left.Children.Add(H("Bibliotheken", Schrift.Zwischentitel));
        foreach (var name in Mcu.BibliothekListe.Select(x => x.Name).Union(p.Bibliotheken))
        {
            var wozu = Mcu.BibliothekListe.FirstOrDefault(x => x.Name == name).Wozu; var c = new CheckBox { Name = "mc-bib-" + name.Replace(' ', '-'), IsChecked = p.Bibliotheken.Contains(name), Content = new TextBlock { Text = name + (wozu is null ? "" : " – " + wozu), TextWrapping = TextWrapping.Wrap, MaxWidth = 230, FontSize = Schrift.Hilfe } }; AutomationProperties.SetName(c, "Bibliothek " + name);
            c.IsCheckedChanged += (_, _) => ProgramRun(McuKey, () => McBibliothek(d, name, c.IsChecked == true)); left.Children.Add(c);
        }
        left.Children.Add(McF("mc-bib-neu", "Andere Bibliothek (genauer Name)", "", v => { if (v.Trim().Length > 0) McBibliothek(d, v, true); }, 230));
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("310,12,*") };
        grid.Children.Add(GeldKarte(new ScrollViewer { Content = left }, "mc-code-karte"));
        var rahmen = new Border { CornerRadius = new CornerRadius(Raster.Ecke), ClipToBounds = true, MinHeight = 300, Child = ed }; Grid.SetColumn(rahmen, 2); grid.Children.Add(rahmen);
        return grid;
    }

    Control McBoardView(ProgramDocument d, McuProjekt p)
    {
        var b = McuBoards.Von(p.Board); var left = new StackPanel { Name = "mc-board-seite", Spacing = 4 };
        left.Children.Add(H("Werkzeug", Schrift.Zwischentitel));
        if (McSystem is null) { left.Children.Add(P(McFehlt, K4Warn)); left.Children.Add(new WrapPanel { Children = { GeldKnopf("mc-b-einrichten", "arduino-cli einrichten …", () => _ = McEinrichten(d)) } }); }
        else left.Children.Add(GtZeile("mc-b-da", "arduino-cli ist bereit.", true));
        left.Children.Add(H("Anschluss", Schrift.Zwischentitel));
        if (_mcPorts.Count > 0) left.Children.Add(HbWahl("mc-port", "Board am Anschluss", [.. _mcPorts.Select(x => $"{x.Port} ({x.Board})")], _mcPorts.FindIndex(x => x.Port == _mcPort), i => { _mcPort = _mcPorts[i].Port; Show(McuKey); }, 250));
        left.Children.Add(new WrapPanel { Children = { GeldKnopf("mc-b-suchen", "Boards suchen", () => ProgramRun(McuKey, () => _ = McSuchen(d))) } });
        left.Children.Add(HbWahl("mc-baud", "Geschwindigkeit des Monitors (Baud)", [.. Mcu.Bauds.Select(x => x.ToString())], Array.IndexOf(Mcu.Bauds, p.Baud), i => ProgramRun(McuKey, () => McAendern(d, "Baud geändert", q => q.Baud = Mcu.Bauds[i])), 120));
        var felder = McuGeheim.Felder.Where(f => p.Code.Contains(f.Name, StringComparison.Ordinal)).ToList();
        if (felder.Count > 0)
        {
            left.Children.Add(H("Zugangsdaten", Schrift.Zwischentitel)); left.Children.Add(P("Nur im Arbeitsspeicher, nie im Dokument oder Export.", Muted));
            foreach (var (name, text) in felder)
            {
                var t = new TextBox { Name = "mc-g-" + name.ToLowerInvariant().Replace('_', '-'), PasswordChar = '•', Text = McGeheim(d).GetValueOrDefault(name) ?? "", Width = 230, HorizontalAlignment = HorizontalAlignment.Left, Classes = { "revealPasswordButton" } };
                AutomationProperties.SetName(t, text); t.TextChanged += (_, _) => McGeheim(d)[name] = t.Text ?? ""; left.Children.Add(GeldBeschriftet(text, t));
            }
        }
        var right = new StackPanel { Name = "mc-ergebnis", Spacing = Raster.A8 };
        right.Children.Add(H("Übersetzen", Schrift.Zwischentitel));
        if (_mcBau is { } bau && _mcBauFuer == McStand(d.Id, p))
        {
            right.Children.Add(GtZeile("mc-bau", bau.Meldung, bau.Ok));
            foreach (var f in bau.Fehler) right.Children.Add(new SelectableTextBlock { Text = f, Foreground = K4Warn, FontFamily = McSchrift, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        }
        else right.Children.Add(P($"Dieser Stand ist noch nicht für {b.Name} übersetzt.", Muted));
        right.Children.Add(H("Serieller Monitor", Schrift.Zwischentitel));
        right.Children.Add(P(McMonitorLaeuft ? "Liest mit. Die neueste Zeile steht oben." : "Läuft nicht.", Muted));
        _mcAusgabe = new SelectableTextBlock { Name = "mc-monitor-text", Text = McMonitorText(), Foreground = McEditorFg, FontFamily = McSchrift, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
        right.Children.Add(new Border { Background = McEditorBg, CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A8), MinHeight = 160, Child = _mcAusgabe });
        return GtZweiSpalten("mc", left, right, 310);
    }

    Control McProperties(ProgramDocument d)
    {
        var p = McProjekt(d); var b = McuBoards.Von(p.Board); var sp = new StackPanel { Name = "mc-eigenschaften", Spacing = 6 };
        sp.Children.Add(H(b.Name, Schrift.Zwischentitel));
        sp.Children.Add(P($"{b.Volt:0.#} V an den Pins. {char.ToUpper(b.MaxMaText[0])}{b.MaxMaText[1..]}. {b.SummeText}.", Text));
        if (b.Wlan) { var c = new CheckBox { Name = "mc-wlan", Content = "WLAN wird benutzt", IsChecked = p.Wlan }; AutomationProperties.SetName(c, "WLAN wird benutzt"); c.IsCheckedChanged += (_, _) => ProgramRun(McuKey, () => McAendern(d, "WLAN geändert", q => q.Wlan = c.IsChecked == true)); sp.Children.Add(c); }
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(McuKey, "mc-notiz", p.Notiz, "Notiz", v => McAendern(d, "Notiz geändert", q => q.Notiz = v.Length > 2000 ? v[..2000] : v), 240, multi: true)));
        sp.Children.Add(H("Quellen", Schrift.Text));
        foreach (var (was, wo) in b.Quellen) sp.Children.Add(P($"{was}: {wo}", Muted));
        sp.Children.Add(P("Abruf 07.12.2026. Überschlag, das Datenblatt deines Bauteils geht vor.", Muted));
        return sp;
    }
}
