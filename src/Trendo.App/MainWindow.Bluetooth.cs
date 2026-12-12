using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821b (Etappe 0.9.139 „System“): Studio „Bluetooth“ (STUDIO-BLUETOOTH-01) als Programm der Hülle.
/// Zwei Ansichten wie in den Windows-Einstellungen „Bluetooth &amp; Geräte“ und in Bluetooth-Managern: Geräte (Liste links, Details rechts – Art, Akku, Verbindung)
/// und Fehlersuche (Schritt für Schritt). Lesen ist frei; Koppeln und Entkoppeln laufen als Plan mit Vorschau und „Ja, ausführen“ über die Windows-Schnittstelle
/// (WinRT). Kern: <see cref="BluetoothStudio"/>. Abgrenzung: „Handy per Bluetooth“ (X-08) schickt Dateien ans Handy – dieses Studio verwaltet die Geräte selbst.</summary>
public partial class MainWindow
{
    public const string BluetoothKey = "bluetooth-programm";
    public const string BluetoothStudioId = "STUDIO-BLUETOOTH-01";
    public static readonly string[] BtModes = ["Geräte", "Fehlersuche"];
    readonly Dictionary<string, int> _btMode = [];
    readonly Dictionary<string, string> _btSel = [];
    /// <summary>Tests: Test-Ersatz der Systemschicht. Ohne Ersatz liest Trendo im abgeschotteten Modus nichts vom echten System.</summary>
    public static IBluetoothSystem? BluetoothSystemOverride { get; set; }

    private void InitBluetooth() => RegisterProgram(FachTabs, BtSpec(), "bluetooth", "koppeln", "entkoppeln", "kopfhörer verbinden", "bluetooth-maus", "bluetooth-tastatur", "akku kopfhörer", "lautsprecher verbinden", "bluetooth geht nicht", "pairing");

    IBluetoothSystem? BtSystem => BluetoothSystemOverride ?? (_opt.Isolated ? null : new WindowsBluetoothSystem(new RealProcessRunner()));
    const string BtKeinSystem = "Im abgeschotteten Modus liest Trendo keine echten Geräte – hier läuft nur die Vorschau mit Beispielgeräten.";

    // ---------------- Zustand ----------------

    public static BtBuch BtBuchVon(ProgramDocument d) => BluetoothStudio.Lesen(d.Data);
    static void BtSpeichern(ProgramDocument d, BtBuch b, string label) => GeldSetzen(d, label, BluetoothStudio.Json(b));
    public int BtModeOf(ProgramDocument d) => _btMode.GetValueOrDefault(d.Id);
    public void BtSetMode(ProgramDocument d, int m) => _btMode[d.Id] = Math.Clamp(m, 0, BtModes.Length - 1);
    public BtGeraet? BtGewaehlt(ProgramDocument d) { var b = BtBuchVon(d); return _btSel.TryGetValue(d.Id, out var id) && b.Geraete.FirstOrDefault(x => x.Id == id) is { } x ? x : b.Geraete.FirstOrDefault(); }
    public void BtWaehlen(ProgramDocument d, string id) => _btSel[d.Id] = id;

    // ---------------- Lesen ----------------

    /// <summary>Geräte lesen (gekoppelte; mit <paramref name="suchen"/> auch sichtbare in der Nähe). Nur lesen – ändert nichts am System.</summary>
    public Task BtLesen(ProgramDocument d, bool suchen)
    {
        if (NurPersonSperre(BluetoothKey, "Geräte lesen")) return Task.CompletedTask; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (BtSystem is not { } sys) { _progMsg[BluetoothKey] = BtKeinSystem; Show(BluetoothKey); return Task.CompletedTask; }
        return GtLetzterLauf = GtLauf(BluetoothKey, suchen ? "Suche Geräte in der Nähe (etwa 10 Sekunden) …" : "Lese gekoppelte Geräte …", async () =>
        {
            var l = await sys.LesenAsync(suchen);
            if (!ProgramDocs(BluetoothKey).Contains(d)) { _progMsg[BluetoothKey] = "Das Dokument wurde geschlossen, während gelesen wurde – nichts übernommen."; return; }
            var b = BtBuchVon(d); var (neu, akt) = BluetoothStudio.Uebernehmen(b, l);
            if (b.FehlersucheFuer.Length > 0) b.Fehlersuche = BluetoothStudio.Fehlersuche(b, b.Geraete.FirstOrDefault(x => x.Id == b.FehlersucheFuer));
            BtSpeichern(d, b, suchen ? "Geräte gesucht" : "Geräte gelesen");
            _progMsg[BluetoothKey] = $"{GeraeteText.Anzahl(l.Geraete.Count, "Gerät", "Geräte")} gemeldet, {neu} neu, {akt} aktualisiert. Bluetooth {b.Funk}, Dienst {b.Dienst}." + (l.Hinweise.Count > 0 ? " " + string.Join(" ", l.Hinweise.Take(2)) : "");
        });
    }

    // ---------------- Ändern: nur als Plan ----------------

    public bool BtKoppelnPlan(ProgramDocument d)
    {
        if (NurPersonSperre(BluetoothKey, "Koppeln")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var g = BtGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst links ein Gerät – oder „In der Nähe suchen“.");
        if (g.Gekoppelt) throw new InvalidOperationException($"„{BluetoothStudio.Anzeigename(g)}“ ist schon gekoppelt.");
        if (BtSystem is not { } sys) { _progMsg[BluetoothKey] = BtKeinSystem; Show(BluetoothKey); return false; }
        var id = g.Id; var plan = BluetoothStudio.PlanKoppeln(g);
        return GtPlanZeigen(BluetoothKey, plan, async () => BtDanach(d, plan, await sys.KoppelnAsync(id)));
    }

    public bool BtEntkoppelnPlan(ProgramDocument d)
    {
        if (NurPersonSperre(BluetoothKey, "Entkoppeln")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var g = BtGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst links ein Gerät.");
        if (!g.Gekoppelt) throw new InvalidOperationException($"„{BluetoothStudio.Anzeigename(g)}“ ist nicht gekoppelt.");
        if (BtSystem is not { } sys) { _progMsg[BluetoothKey] = BtKeinSystem; Show(BluetoothKey); return false; }
        var id = g.Id; var plan = BluetoothStudio.PlanEntkoppeln(g);
        return GtPlanZeigen(BluetoothKey, plan, async () => BtDanach(d, plan, await sys.EntkoppelnAsync(id)));
    }

    /// <summary>Nach Koppeln/Entkoppeln: Protokoll und Zustand im Dokument nachziehen (ohne neue Lesung – die macht die Person mit „Geräte lesen“).</summary>
    SysErgebnis BtDanach(ProgramDocument d, SysPlan p, SysErgebnis r)
    {
        if (!ProgramDocs(BluetoothKey).Contains(d)) return r;
        var b = BtBuchVon(d);
        if (r.Ok && b.Geraete.FirstOrDefault(x => x.Id == p.Ziel) is { } g) { g.Gekoppelt = p.Art == "bt-koppeln"; if (!g.Gekoppelt) g.Verbunden = false; }
        GeraeteJson.Protokoll(b.Protokoll, (r.Ok ? "Ausgeführt: " : "Nicht geklappt: ") + p.Titel + " – " + r.Meldung);
        BtSpeichern(d, b, p.Titel);
        return r;
    }

    // ---------------- Bearbeiten (nur Trendo-Daten) ----------------

    public void BtFeld(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim();
        var b = BtBuchVon(d); var id = BtGewaehlt(d)?.Id ?? throw new InvalidOperationException("Wähle zuerst links ein Gerät.");
        var g = b.Geraete.First(x => x.Id == id);
        switch (feld)
        {
            case "name": g.EigenerName = GeraeteRechte.Einzeilig(v, 80); break;
            case "art": g.Art = BluetoothStudio.Arten.Contains(v) ? v : throw new ArgumentException("Unbekannte Art."); break;
            case "notiz": g.Notiz = v.Length > 500 ? v[..500] : v; break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
        BtSpeichern(d, b, "Gerät geändert");
    }

    public void BtAusListe(ProgramDocument d, string id)
    {
        var b = BtBuchVon(d); var g = b.Geraete.FirstOrDefault(x => x.Id == id); if (g is null) return;
        if (g.Gekoppelt) throw new InvalidOperationException("Gekoppelte Geräte bleiben in der Liste – erst entkoppeln.");
        b.Geraete.Remove(g); BtSpeichern(d, b, "Aus Liste entfernt"); _btSel.Remove(d.Id);
        _progMsg[BluetoothKey] = $"„{BluetoothStudio.Anzeigename(g)}“ aus der Liste entfernt (nur in Trendo) – Strg+Z holt es zurück.";
    }

    // ---------------- Fehlersuche ----------------

    public void BtFehlersucheStarten(ProgramDocument d)
    {
        if (NurPersonSperre(BluetoothKey, "Fehlersuche")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var b = BtBuchVon(d); var g = BtGewaehlt(d);
        b.FehlersucheFuer = g?.Id ?? ""; b.Fehlersuche = BluetoothStudio.Fehlersuche(b, g);
        GeraeteJson.Protokoll(b.Protokoll, "Fehlersuche gestartet" + (g is null ? "." : $" für „{BluetoothStudio.Anzeigename(g)}“."));
        BtSpeichern(d, b, "Fehlersuche"); _btMode[d.Id] = 1;
        _progMsg[BluetoothKey] = BluetoothStudio.Fazit(b.Fehlersuche);
    }

    public void BtAntwort(ProgramDocument d, string schritt, bool ok)
    {
        var b = BtBuchVon(d); BluetoothStudio.Antwort(b, schritt, ok); BtSpeichern(d, b, "Fehlersuche: Antwort");
        _progMsg[BluetoothKey] = BluetoothStudio.Fazit(b.Fehlersuche);
    }

    // ---------------- Import ----------------

    public void BtImport(ProgramDocument d, string datei)
    {
        if (GtKiSperre(BluetoothKey, "Geräteliste einlesen")) return;
        var text = GtTextDatei(datei, [".csv", ".txt"], 2_000_000);
        var b = BtBuchVon(d); var (neu, weg, hinweise) = BluetoothStudio.Importieren(b, text);
        BtSpeichern(d, b, "Geräteliste eingelesen");
        _progMsg[BluetoothKey] = $"Geräteliste eingelesen: {neu} neu, {weg} übersprungen." + (hinweise.Count > 0 ? " " + string.Join(" ", hinweise.Take(2)) : "");
    }

    async Task BtImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(BluetoothKey, "Geräteliste einlesen")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (GtKiSperre(BluetoothKey, "Geräteliste einlesen")) return; // vor der Dateiauswahl: kein Dialog für einen KI-Klick
        if (await PickMediaFile("bt-import", "Geräteliste (CSV aus Windows oder Trendo)", ["*.csv", "*.txt"]) is not { } f) return;
        ProgramRun(BluetoothKey, () => BtImport(d, f));
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Gerät einordnen“: Die KI wählt für das gewählte Gerät Art, eigenen Namen und Notiz aus Name und Geräteklasse. Koppeln, Entkoppeln und alles
    /// andere bleiben bei der Person. Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt.</summary>
    ProgramKiAction BtKiEinordnen => new(new AssistAction("geraet.einordnen", "Das gewählte Bluetooth-Gerät einordnen: art = eine der Arten, name = kurzer eigener Name, notiz = ein Satz (optional)",
        ["bluetooth", "gerät", "einordnen", "art", "benennen", "umbenennen", "kopfhörer", "maus", "tastatur", "lautsprecher"],
        [new AssistParam("art", "Art: " + string.Join(", ", BluetoothStudio.Arten)), new AssistParam("name", "Eigener Name (kurz, z. B. „Kopfhörer Arbeitszimmer“)", Required: false),
         new AssistParam("notiz", "Notiz (ein Satz)", Required: false)]),
        (d, a) =>
        {
            var art = (a.GetValueOrDefault("art") ?? "").Trim();
            var gueltig = BluetoothStudio.Arten.FirstOrDefault(x => string.Equals(x, art, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"Die KI hat keine gültige Art gewählt („{art}“). Nichts übernommen.");
            var name = GeraeteRechte.Einzeilig(a.GetValueOrDefault("name"), 80); var notiz = GeraeteRechte.Einzeilig(a.GetValueOrDefault("notiz"), 300);
            var b = BtBuchVon(d); var id = BtGewaehlt(d)?.Id ?? throw new InvalidOperationException("Es ist kein Gerät gewählt. Nichts übernommen.");
            var g = b.Geraete.First(x => x.Id == id); var alt = g.Art;
            g.Art = gueltig; if (name.Length > 0) g.EigenerName = name; if (notiz.Length > 0) g.Notiz = notiz;
            BtSpeichern(d, b, "Gerät eingeordnet (KI)");
            _progMsg[BluetoothKey] = $"KI: „{BluetoothStudio.Anzeigename(g)}“ als {gueltig} eingeordnet" + (alt != gueltig ? $" (vorher {alt})." : ".");
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ ändern sich Art, eigener Name und Notiz dieses Geräts – in Windows ändert sich nichts, ein Rückgängig-Schritt nimmt es zurück." };

    /// <summary>Nach jeder KI-Änderung: nur Art, eigener Name und Notiz von Geräten dürfen sich ändern; die Art muss gültig sein.</summary>
    public static string? BtKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = BluetoothStudio.Lesen(vorher); var b = BluetoothStudio.Lesen(nachher);
        if (b.Geraete.FirstOrDefault(x => !BluetoothStudio.Arten.Contains(x.Art)) is { } f) return $"Art „{f.Art}“ gibt es nicht.";
        static void Ohne(BtBuch s) { foreach (var x in s.Geraete) { x.Art = ""; x.EigenerName = ""; x.Notiz = ""; } s.Protokoll.Clear(); }
        Ohne(a); Ohne(b);
        return BluetoothStudio.Json(a).ToJsonString() == BluetoothStudio.Json(b).ToJsonString() ? null : "Die KI darf in „Bluetooth“ nur Art, eigenen Namen und Notiz eines Geräts setzen – koppeln, entkoppeln und alles andere bleibt bei dir.";
    }

    ProgramSpec BtSpec() => new(BluetoothKey, BluetoothStudioId, "Bluetooth")
    {
        Sentence = "Bluetooth-Geräte mit Art, Akku und Verbindung sehen, nach Vorschau koppeln oder entkoppeln, Probleme Schritt für Schritt finden und die Liste exportieren.",
        Folder = "Bluetooth",
        FillHeight = true,
        GroupLevels = new() { ["Geräte"] = 0, ["Ändern"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Meine Geräte", "Gekoppelte Geräte dieses PCs lesen", BluetoothStudio.Neu),
            new("beispiel", "Beispiel: Arbeitsplatz", "Kopfhörer, Maus, Tastatur und ein Lautsprecher", BluetoothStudio.Beispiel),
        ],
        Ribbon =
        [
            ("Geräte", [
                new ProgramCmd("bt-lesen", "Geräte lesen", d => _ = BtLesen(d, false), Primary: true, Tip: "Gekoppelte Geräte mit Verbindung und Akku lesen – ändert nichts (F5)") { NurPerson = true },
                new ProgramCmd("bt-suchen", "In der Nähe suchen", d => _ = BtLesen(d, true), Tip: "Sichtbare Geräte in der Nähe finden (etwa 10 Sekunden). Gerät vorher in den Kopplungsmodus bringen.") { NurPerson = true },
                new ProgramCmd("bt-import", "Geräteliste einlesen …", d => _ = BtImportWaehlen(d), Tip: "CSV aus Trendo oder aus Windows PowerShell (Get-PnpDevice -Class Bluetooth | Export-Csv)", Level: 1) { NurPerson = true },
            ]),
            ("Ändern", [
                new ProgramCmd("bt-koppeln", "Koppeln …", d => BtKoppelnPlan(d), Tip: "Zeigt erst eine Vorschau – gekoppelt wird nur nach „Ja, ausführen“") { NurPerson = true },
                new ProgramCmd("bt-entkoppeln", "Entkoppeln …", d => BtEntkoppelnPlan(d), Tip: "Zeigt erst eine Vorschau – entkoppelt wird nur nach „Ja, ausführen“") { NurPerson = true },
                new ProgramCmd("bt-windows", "Windows-Einstellungen", d => GtWindowsWeg(BluetoothKey, "ms-settings:bluetooth"), Tip: "Bluetooth-Seite der Windows-Einstellungen öffnen", Level: 1) { NurPerson = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("bt-v-geraete", "Geräte", d => BtSetMode(d, 0)) { NurPerson = true },
                new ProgramCmd("bt-v-hilfe", "Fehlersuche", d => BtFehlersucheStarten(d), Tip: "Schritt für Schritt herausfinden, warum ein Gerät nicht geht (Strg+Umschalt+H)") { NurPerson = true },
            ]),
        ],
        Exports =
        [
            new("csv", "Geräteliste (CSV für Calc/Excel)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, BluetoothStudio.Csv(BtBuchVon(d)), new System.Text.UTF8Encoding(true)))),
            new("json", "Geräteliste (JSON)", ".json", (d, f) => RzAtomic(f, t => File.WriteAllText(t, BluetoothStudio.Json(BtBuchVon(d)).ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }), new System.Text.UTF8Encoding(false)))),
        ],
        SimpleExports = 1,
        SimplePrefer = ["bt-lesen", "bt-suchen", "bt-koppeln", "bt-v-hilfe"],
        KiActions = [BtKiEinordnen],
        KiCheck = BtKiCheck,
        KiHint = "Mit „geraet.einordnen“ ordnest du das GEWÄHLTE Gerät ein – GENAU EIN Schritt mit art (Pflicht, genau eine von: " + string.Join(", ", BluetoothStudio.Arten) + "), name (kurzer eigener Name) und notiz (ein Satz). "
               + "Welches Gerät gemeint ist, weiß das Programm – gib keine Kennung, keinen Pfad und keinen Index an und schreib nicht mit „dokument.setzen“ in die Geräteliste. "
               + "Koppeln, entkoppeln, Kennungen, Akku und Verbindung änderst du nie. „geraet.einordnen“ ist der einzige Schritt: danach plane nichts weiter.",
        KiLocked = ["geraete", "funk", "dienst", "fehlersucheFuer", "fehlersuche"],
        Menus = d =>
        [
            new("Geräte",
            [
                new("bt-key-lesen", "Geräte lesen", () => _ = BtLesen(d, false), "F5"),
                new("bt-key-hilfe", "Fehlersuche", () => ProgramRun(BluetoothKey, () => BtFehlersucheStarten(d)), "Strg+Umschalt+H"), // T-0821i: Strg+Umschalt+F ist in Trendo die Suche im System
                new("bt-key-windows", "Windows-Einstellungen öffnen", () => ProgramRun(BluetoothKey, () => GtWindowsWeg(BluetoothKey, "ms-settings:bluetooth")), "Strg+Umschalt+W"),
            ]),
        ],
        FirstStep = new("Geräte lesen", "Trendo liest, welche Bluetooth-Geräte mit diesem PC gekoppelt sind – mit Art, Akku und Verbindung. Dabei ändert sich nichts.",
            d => _ = BtLesen(d, false), d => BtBuchVon(d).Geraete.Count == 0 && BtBuchVon(d).Stand.Length == 0) { Befehl = "bt-lesen" },
        Workspace = BtWorkspace, DataCheck = d => BtBuchVon(d),
        Properties = BtProperties,
        Status = d =>
        {
            var b = BtBuchVon(d);
            return $"{b.Geraete.Count(x => x.Gekoppelt)} gekoppelt · {b.Geraete.Count(x => x.Verbunden)} verbunden · {b.Geraete.Count(x => !x.Gekoppelt)} in der Nähe · Bluetooth {b.Funk} · {GtStandText(b.Stand)}";
        },
        Help = "Geräte lesen zeigt gekoppelte Geräte mit Verbindung und Akku (wenn das Gerät ihn an Windows meldet). „In der Nähe suchen“ findet sichtbare Geräte – das Gerät muss dazu im Kopplungsmodus sein. "
             + "Koppeln und Entkoppeln zeigen erst eine Vorschau; erst „Ja, ausführen“ ändert etwas. Fragt das Gerät nach einer Zahl oder PIN, bestätige sie dort und in Windows. "
             + "Bluetooth ein- oder ausschalten und Treiber gehören in die Windows-Einstellungen – Trendo öffnet sie, schaltet aber nichts selbst. Kinderprofile können sich alles ansehen, aber nichts koppeln.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control BtWorkspace(ProgramDocument d)
    {
        var b = BtBuchVon(d); var mode = BtModeOf(d);
        var kopf = GtAnsichten(BluetoothKey, "bt", BtModes, mode, i => { if (i == 1) ProgramRun(BluetoothKey, () => BtFehlersucheStarten(d)); else _btMode[d.Id] = i; },
            i => i == 0 ? $"Geräte ({b.Geraete.Count})" : b.Fehlersuche.Any(x => x.Stand == "problem") ? "Fehlersuche · Problem gefunden" : "Fehlersuche");
        Control body = mode == 1 ? BtHilfeView(d, b) : BtGeraeteView(d, b);
        var grid = WorkSurface.Mark(GtRahmen("bt-work", BluetoothKey, "bt", kopf, body), "Geräteliste mit Details, Plan-Vorschau und Fehlersuche (wie Bluetooth & Geräte in Windows)");
        BueroFileDrop(grid, BluetoothKey, BueroExt(".csv", ".txt"), "eine Geräteliste (CSV)", (doc, files) => ProgramRun(BluetoothKey, () => BtImport(doc, files[0])));
        return grid;
    }

    static string BtAkkuText(BtGeraet g) => g.Akku is { } a ? $"Akku {a} %" : "Akku: meldet Windows nicht";
    static string BtVerbindungText(BtGeraet g) => !g.Gekoppelt ? (g.Signal is { } s ? $"in der Nähe (Signal {s} dBm)" : "nicht gekoppelt") : g.Verbunden ? "verbunden" : "gekoppelt, nicht verbunden";

    Control BtGeraeteView(ProgramDocument d, BtBuch b)
    {
        var sel = BtGewaehlt(d);
        var left = new StackPanel { Name = "bt-liste", Spacing = 2 };
        foreach (var (titel, gruppe) in new[] { ("Gekoppelt", b.Geraete.Where(x => x.Gekoppelt).ToList()), ("In der Nähe", b.Geraete.Where(x => !x.Gekoppelt).ToList()) })
        {
            left.Children.Add(H($"{titel} ({gruppe.Count})", Schrift.Zwischentitel));
            if (gruppe.Count == 0) left.Children.Add(P(titel == "Gekoppelt" ? (b.Stand.Length == 0 ? "Noch nicht gelesen – oben „Geräte lesen“." : "Keine gekoppelten Geräte.") : "Nichts gefunden – „In der Nähe suchen“.", Muted));
            foreach (var g in gruppe)
            {
                var gid = g.Id; var idx = b.Geraete.IndexOf(g);
                var warn = g.Akku is < 15 || g.Problem.Length > 0;
                var row = GtListenZeile("bt-item-" + idx, BluetoothStudio.Anzeigename(g), $"{g.Art} · {BtVerbindungText(g)}" + (g.Akku is { } a ? $" · {a} %" : ""), g.Id == sel?.Id, warn,
                    $"{BluetoothStudio.Anzeigename(g)}, {g.Art}, {BtVerbindungText(g)}, {BtAkkuText(g)}" + (g.Problem.Length > 0 ? ", Problem gemeldet" : ""), () => { _btSel[d.Id] = gid; Show(BluetoothKey); });
                row.ContextMenu = BueroMenu(BluetoothKey, "bt-item-menu-" + idx, () => _btSel[d.Id] = gid,
                    ("bt-m-koppeln", "Koppeln …", () => BtKoppelnPlan(d), !g.Gekoppelt),
                    ("bt-m-entkoppeln", "Entkoppeln …", () => BtEntkoppelnPlan(d), g.Gekoppelt),
                    ("bt-m-hilfe", "Fehlersuche für dieses Gerät", () => BtFehlersucheStarten(d), true),
                    ("-", "", () => { }, true),
                    ("bt-m-weg", "Aus der Liste entfernen", () => BtAusListe(d, gid), !g.Gekoppelt));
                left.Children.Add(row);
            }
        }
        Control right = sel is null ? P("Wähle links ein Gerät – oder oben „Geräte lesen“.", Muted) : BtDetail(d, sel);
        return GtZweiSpalten("bt", left, right);
    }

    Control BtDetail(ProgramDocument d, BtGeraet g)
    {
        var sp = new StackPanel { Name = "bt-detail", Spacing = Raster.A8, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H(BluetoothStudio.Anzeigename(g), Schrift.Zwischentitel));
        var kz = new WrapPanel();
        kz.Children.Add(GeldKennzahl("bt-k-verbindung", "Verbindung", BtVerbindungText(g), g.Verbunden ? GtGut : null));
        kz.Children.Add(GeldKennzahl("bt-k-akku", "Akku", g.Akku is { } a ? a + " %" : "–", g.Akku is < 15 ? K4Warn : null));
        kz.Children.Add(GeldKennzahl("bt-k-funk", "Funk", g.Funk == "LE" ? "Bluetooth LE" : "Bluetooth Classic"));
        sp.Children.Add(kz);
        if (g.Akku is null) sp.Children.Add(P("Den Akkustand meldet dieses Gerät nicht an Windows – viele Mäuse und Kopfhörer zeigen ihn nur in der Hersteller-App.", Muted));
        if (g.Problem.Length > 0) sp.Children.Add(new TextBlock { Name = "bt-problem", Text = g.Problem, Foreground = K4Warn, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        var z = new WrapPanel();
        z.Children.Add(GeldBeschriftet("Eigener Name", GeldFeld(BluetoothKey, "bt-f-name", g.EigenerName, "Eigener Name des Geräts", v => BtFeld(d, "name", v), 240)));
        var art = new ComboBox { Name = "bt-f-art", ItemsSource = BluetoothStudio.Arten, SelectedItem = BluetoothStudio.Arten.Contains(g.Art) ? g.Art : null, MinWidth = 170 };
        AutomationProperties.SetName(art, "Art des Geräts");
        art.SelectionChanged += (_, _) => { if (art.SelectedItem is string s && s != g.Art) ProgramRun(BluetoothKey, () => BtFeld(d, "art", s)); };
        z.Children.Add(GeldBeschriftet("Art", art));
        sp.Children.Add(z);
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(BluetoothKey, "bt-f-notiz", g.Notiz, "Notiz zum Gerät", v => BtFeld(d, "notiz", v), 420, multi: true)));
        var k = new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0) };
        if (g.Gekoppelt) k.Children.Add(GeldKnopf("bt-d-entkoppeln", "Entkoppeln …", () => ProgramRun(BluetoothKey, () => BtEntkoppelnPlan(d)), "Erst Vorschau, dann „Ja, ausführen“"));
        else k.Children.Add(GeldKnopf("bt-d-koppeln", "Koppeln …", () => ProgramRun(BluetoothKey, () => BtKoppelnPlan(d)), "Erst Vorschau, dann „Ja, ausführen“"));
        k.Children.Add(GeldKnopf("bt-d-hilfe", "Fehlersuche", () => ProgramRun(BluetoothKey, () => BtFehlersucheStarten(d)), "Schritt für Schritt prüfen, warum das Gerät nicht geht"));
        sp.Children.Add(k);
        sp.Children.Add(P($"Zuletzt gesehen: {GeraeteZeit.Text(g.ZuletztGesehen)} · Kennung: {g.Id}", Muted));
        return sp;
    }

    Control BtHilfeView(ProgramDocument d, BtBuch b)
    {
        var sp = new StackPanel { Name = "bt-hilfe", Spacing = Raster.A8, MaxWidth = 860, HorizontalAlignment = HorizontalAlignment.Left };
        var g = b.Geraete.FirstOrDefault(x => x.Id == b.FehlersucheFuer);
        sp.Children.Add(H(g is null ? "Fehlersuche: Bluetooth am PC" : $"Fehlersuche: „{BluetoothStudio.Anzeigename(g)}“", Schrift.Zwischentitel));
        if (b.Fehlersuche.Count == 0) { sp.Children.Add(P("Links ein Gerät wählen und „Fehlersuche“ – Trendo prüft erst selbst, dann fragt es dich.", Muted)); return GeldKarte(sp, "bt-hilfe-karte"); }
        sp.Children.Add(new TextBlock { Name = "bt-fazit", Text = BluetoothStudio.Fazit(b.Fehlersuche), Foreground = b.Fehlersuche.Any(x => x.Stand == "problem") ? K4Warn : Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var i = 0;
        foreach (var s in b.Fehlersuche)
        {
            var sid = s.Id; var idx = i++;
            var box = new StackPanel { Spacing = 2, Margin = new Thickness(0, Raster.A8, 0, 0) };
            box.Children.Add(GtZeile("bt-schritt-" + idx, $"{idx + 1}. {s.Frage}", s.Stand switch { "ok" => true, "problem" => false, _ => null }));
            box.Children.Add(new TextBlock { Text = (s.Automatisch ? "Trendo prüft selbst: " : "") + s.Hinweis, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 0, 0, 0) });
            var k = new WrapPanel { Margin = new Thickness(16, 2, 0, 0) };
            if (!s.Automatisch)
            {
                k.Children.Add(GeldKnopf($"bt-ja-{idx}", "Ja", () => ProgramRun(BluetoothKey, () => BtAntwort(d, sid, true)), "Ja, das stimmt"));
                k.Children.Add(GeldKnopf($"bt-nein-{idx}", "Nein", () => ProgramRun(BluetoothKey, () => BtAntwort(d, sid, false)), "Nein – das ist wohl die Ursache"));
            }
            if (s.WindowsWeg.Length > 0 && s.Stand != "ok") { var weg = s.WindowsWeg; k.Children.Add(GeldKnopf($"bt-weg-{idx}", "In Windows öffnen", () => ProgramRun(BluetoothKey, () => GtWindowsWeg(BluetoothKey, weg)), "Passende Seite der Windows-Einstellungen")); }
            if (k.Children.Count > 0) box.Children.Add(k);
            sp.Children.Add(box);
        }
        sp.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A12, 0, 0), Children = {
            GeldKnopf("bt-hilfe-neu", "Neu prüfen", () => _ = BtLesen(d, false), "Geräte neu lesen – die Prüfungen laufen dann noch einmal") } });
        return GeldKarte(new ScrollViewer { Content = sp, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "bt-hilfe-karte");
    }

    Control BtProperties(ProgramDocument d)
    {
        var b = BtBuchVon(d);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Bluetooth am PC", Schrift.Zwischentitel));
        sp.Children.Add(GtZeile("bt-p-funk", b.Funk switch { "an" => "Bluetooth ist an.", "aus" => "Bluetooth ist aus.", "fehlt" => "Kein Bluetooth-Funk gefunden.", _ => "Noch nicht gelesen." }, b.Funk switch { "an" => true, "aus" or "fehlt" => false, _ => null }));
        sp.Children.Add(GtZeile("bt-p-dienst", b.Dienst switch { "läuft" => "Dienst „Bluetooth-Unterstützung“ läuft.", "gestoppt" => "Dienst „Bluetooth-Unterstützung“ ist gestoppt.", _ => "Dienst noch nicht geprüft." }, b.Dienst switch { "läuft" => true, "gestoppt" => false, _ => null }));
        sp.Children.Add(P(GtStandText(b.Stand), Muted));
        sp.Children.Add(GeldKnopf("bt-p-windows", "Windows-Einstellungen öffnen", () => ProgramRun(BluetoothKey, () => GtWindowsWeg(BluetoothKey, "ms-settings:bluetooth")), "Bluetooth ein- oder ausschalten und Geräte verwalten"));
        sp.Children.Add(P("Trendo schaltet Bluetooth nicht ein oder aus und installiert keine Treiber – das geht in den Windows-Einstellungen. Koppeln und Entkoppeln nur nach Vorschau und „Ja“.", Muted));
        sp.Children.Add(H("Verlauf", Schrift.Zwischentitel));
        var log = new StackPanel { Name = "bt-protokoll", Spacing = 2 };
        foreach (var e in b.Protokoll.AsEnumerable().Reverse().Take(8)) log.Children.Add(new TextBlock { Text = $"{GeraeteZeit.Text(e.Zeit)}: {e.Text}", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (b.Protokoll.Count == 0) log.Children.Add(P("Noch nichts.", Muted));
        sp.Children.Add(log);
        return sp;
    }
}
