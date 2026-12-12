using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821b (Etappe 0.9.139 „System“): Studio „Drucker &amp; Scanner“ (STUDIO-PRINTSCAN-01) als Programm der Hülle.
/// Drei Ansichten wie in den Windows-Einstellungen „Drucker &amp; Scanner“ und in Scan-Programmen: Drucker (Liste, Warteschlange), Scannen (Scanner, Auflösung,
/// Seiten → PDF) und Fehlersuche (hängende Warteschlange, offline, Papier, Toner). Lesen ist frei. Standarddrucker, Testseite, Auftrag abbrechen und Scannen
/// laufen als Plan mit Vorschau und „Ja, ausführen“ – kein Druck und kein Scan ohne Klick. Seiten bereitet der vorhandene <see cref="DocScan"/> auf.
/// Kern: <see cref="DruckScan"/>. Abgrenzung: „Dokumente scannen“ (Fotos zu PDF) bleibt; hier geht es um echte Drucker und Scanner am PC.</summary>
public partial class MainWindow
{
    public const string DruckScanKey = "druckscan-programm";
    public const string DruckScanStudio = "STUDIO-PRINTSCAN-01";
    public static readonly string[] DsModes = ["Drucker", "Scannen", "Fehlersuche"];
    static readonly string[] DsBildExt = [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff", ".webp"];
    readonly Dictionary<string, int> _dsMode = [];
    readonly Dictionary<string, string> _dsSel = [];
    readonly Dictionary<string, string> _dsScanner = [];
    /// <summary>Tests: Test-Ersatz der Systemschicht. Ohne Ersatz liest Trendo im abgeschotteten Modus nichts vom echten System.</summary>
    public static IDruckSystem? DruckSystemOverride { get; set; }

    private void InitDruckScan() => RegisterProgram(FachTabs, DsSpec(), "drucker", "scanner", "druckerwarteschlange", "standarddrucker", "testseite", "druckt nicht", "drucker offline", "scannen", "wia", "druckauftrag abbrechen");

    IDruckSystem? DsSystem => DruckSystemOverride ?? (_opt.Isolated ? null : new WindowsDruckSystem(new RealProcessRunner()));
    const string DsKeinSystem = "Im abgeschotteten Modus liest Trendo keine echten Drucker – hier läuft nur die Vorschau mit Beispieldruckern.";
    /// <summary>Ordner der Scans (Datenordner des Profils).</summary>
    string DsScanOrdner => WorkFolder(Path.Combine("Drucker und Scanner", "Scans"));

    // ---------------- Zustand ----------------

    public static DsBuch DsBuchVon(ProgramDocument d) => DruckScan.Lesen(d.Data);
    static void DsSpeichern(ProgramDocument d, DsBuch b, string label) => GeldSetzen(d, label, DruckScan.Json(b));
    public int DsModeOf(ProgramDocument d) => _dsMode.GetValueOrDefault(d.Id);
    public void DsSetMode(ProgramDocument d, int m) => _dsMode[d.Id] = Math.Clamp(m, 0, DsModes.Length - 1);
    public DsDrucker? DsGewaehlt(ProgramDocument d) { var b = DsBuchVon(d); return _dsSel.TryGetValue(d.Id, out var n) && b.Drucker.FirstOrDefault(x => x.Name == n) is { } x ? x : b.Drucker.FirstOrDefault(x => x.Standard) ?? b.Drucker.FirstOrDefault(); }
    public void DsWaehlen(ProgramDocument d, string name) => _dsSel[d.Id] = name;
    public DsScanner? DsScannerVon(ProgramDocument d) { var b = DsBuchVon(d); return _dsScanner.TryGetValue(d.Id, out var id) && b.Scanner.FirstOrDefault(x => x.Id == id) is { } x ? x : b.Scanner.FirstOrDefault(); }
    public string? DsSeitenDatei(DsSeite s) => DruckScan.SeitenPfad(s.Datei, DsScanOrdner);

    // ---------------- Lesen ----------------

    public Task DsLesen(ProgramDocument d)
    {
        if (NurPersonSperre(DruckScanKey, "Drucker lesen")) return Task.CompletedTask; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (DsSystem is not { } sys) { _progMsg[DruckScanKey] = DsKeinSystem; Show(DruckScanKey); return Task.CompletedTask; }
        return GtLetzterLauf = GtLauf(DruckScanKey, "Lese Drucker, Warteschlangen und Scanner …", async () =>
        {
            var l = await sys.LesenAsync();
            if (!ProgramDocs(DruckScanKey).Contains(d)) { _progMsg[DruckScanKey] = "Das Dokument wurde geschlossen, während gelesen wurde – nichts übernommen."; return; }
            var b = DsBuchVon(d); var (neu, weg) = DruckScan.Uebernehmen(b, l);
            DsSpeichern(d, b, "Drucker gelesen");
            var befunde = DruckScan.Fehlersuche(b, GeraeteZeit.Jetzt).Count;
            _progMsg[DruckScanKey] = $"{b.Drucker.Count} Drucker ({neu} neu{(weg > 0 ? $", {weg} nicht mehr da" : "")}), {b.Drucker.Sum(x => x.Auftraege.Count)} Aufträge, {b.Scanner.Count} Scanner."
                + (befunde > 0 ? $" {GeraeteText.Anzahl(befunde, "Auffälligkeit", "Auffälligkeiten")} – siehe „Fehlersuche“." : " Keine Störung erkennbar.") + (l.Hinweise.Count > 0 ? " " + string.Join(" ", l.Hinweise.Take(2)) : "");
        });
    }

    // ---------------- Ändern: nur als Plan ----------------

    public bool DsStandardPlan(ProgramDocument d)
    {
        if (NurPersonSperre(DruckScanKey, "Als Standard")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var dr = DsGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst links einen Drucker – oder oben „Drucker lesen“.");
        if (dr.Standard) throw new InvalidOperationException($"„{dr.Name}“ ist schon der Standarddrucker.");
        if (DsSystem is not { } sys) { _progMsg[DruckScanKey] = DsKeinSystem; Show(DruckScanKey); return false; }
        var b = DsBuchVon(d); var plan = DruckScan.PlanStandard(b, dr); var name = dr.Name; var vorher = b.Drucker.FirstOrDefault(x => x.Standard)?.Name ?? "";
        return GtPlanZeigen(DruckScanKey, plan, async () => DsNach(d, plan, await sys.StandardSetzenAsync(name), x =>
        {
            foreach (var p in x.Drucker) p.Standard = p.Name == name;
            if (vorher.Length > 0) x.StandardVorher = vorher;
        }));
    }

    /// <summary>Rückweg: den bisherigen Standarddrucker wieder als Standard planen.</summary>
    public bool DsStandardZurueckPlan(ProgramDocument d)
    {
        var b = DsBuchVon(d);
        var alt = b.Drucker.FirstOrDefault(x => x.Name == b.StandardVorher) ?? throw new InvalidOperationException("Es gibt keinen früheren Standarddrucker, zu dem Trendo zurückkehren kann.");
        _dsSel[d.Id] = alt.Name;
        return DsStandardPlan(d);
    }

    public bool DsTestseitePlan(ProgramDocument d)
    {
        if (NurPersonSperre(DruckScanKey, "Testseite")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var dr = DsGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst links einen Drucker.");
        if (DsSystem is not { } sys) { _progMsg[DruckScanKey] = DsKeinSystem; Show(DruckScanKey); return false; }
        var plan = DruckScan.PlanTestseite(dr); var name = dr.Name;
        return GtPlanZeigen(DruckScanKey, plan, async () => DsNach(d, plan, await sys.TestseiteAsync(name), null));
    }

    public bool DsAbbrechenPlan(ProgramDocument d, string drucker, int auftrag)
    {
        var b = DsBuchVon(d);
        var dr = b.Drucker.FirstOrDefault(x => x.Name == drucker) ?? throw new InvalidOperationException("Diesen Drucker gibt es nicht mehr – bitte neu lesen.");
        var a = dr.Auftraege.FirstOrDefault(x => x.Id == auftrag) ?? throw new InvalidOperationException("Diesen Auftrag gibt es nicht mehr – bitte neu lesen.");
        if (DsSystem is not { } sys) { _progMsg[DruckScanKey] = DsKeinSystem; Show(DruckScanKey); return false; }
        var plan = DruckScan.PlanAbbrechen(dr, a);
        return GtPlanZeigen(DruckScanKey, plan, async () => DsNach(d, plan, await sys.AuftragAbbrechenAsync(drucker, auftrag), x =>
        {
            if (x.Drucker.FirstOrDefault(p => p.Name == drucker) is { } p) p.Auftraege.RemoveAll(j => j.Id == auftrag);
        }));
    }

    public bool DsScanPlan(ProgramDocument d)
    {
        if (NurPersonSperre(DruckScanKey, "Scannen")) return false; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        var s = DsScannerVon(d) ?? throw new InvalidOperationException("Kein Scanner gefunden. Scanner einschalten, per USB oder WLAN verbinden und oben „Drucker lesen“.");
        if (DsSystem is not { } sys) { _progMsg[DruckScanKey] = DsKeinSystem; Show(DruckScanKey); return false; }
        var b = DsBuchVon(d); var plan = DruckScan.PlanScan(b, s);
        var dir = DsScanOrdner; var ziel = DocScan.Unique(dir, DocScan.FileName(GeraeteZeit.Jetzt.LocalDateTime, b.Titel, ".png"));
        var id = s.Id; var dpi = b.Dpi; var farbe = b.Farbe;
        return GtPlanZeigen(DruckScanKey, plan, async () =>
        {
            Directory.CreateDirectory(dir); UserFile(ziel);
            var r = await sys.ScannenAsync(id, dpi, farbe, ziel);
            return DsNach(d, plan, r, x => { if (r.Ok) x.Seiten.Add(new DsSeite { Datei = Path.GetFileName(ziel), Modus = farbe == "sw" ? "dokument" : farbe == "grau" ? "grau" : "original", Quelle = "Scanner", Zeit = GeraeteZeit.JetztIso() }); });
        });
    }

    /// <summary>Nach einem Eingriff: Protokoll und Zustand im Dokument nachziehen, an das der Plan gebunden ist.</summary>
    SysErgebnis DsNach(ProgramDocument d, SysPlan p, SysErgebnis r, Action<DsBuch>? wennOk)
    {
        if (!ProgramDocs(DruckScanKey).Contains(d)) return r;
        var b = DsBuchVon(d);
        if (r.Ok) wennOk?.Invoke(b);
        GeraeteJson.Protokoll(b.Protokoll, (r.Ok ? "Ausgeführt: " : "Nicht geklappt: ") + p.Titel + " – " + r.Meldung);
        DsSpeichern(d, b, p.Titel);
        return r;
    }

    // ---------------- Bearbeiten (nur Trendo-Daten) ----------------

    public void DsEinstellung(ProgramDocument d, string feld, string wert)
    {
        var v = (wert ?? "").Trim(); var b = DsBuchVon(d);
        switch (feld)
        {
            case "dpi": b.Dpi = int.TryParse(v, out var n) && DruckScan.DpiWerte.Contains(n) ? n : throw new ArgumentException("Auflösung: " + string.Join(", ", DruckScan.DpiWerte) + " dpi."); break;
            case "farbe": b.Farbe = DruckScan.Farben.Any(f => f.Id == v) ? v : throw new ArgumentException("Unbekannte Farbart."); break;
            case "titel": b.Titel = GeraeteRechte.Einzeilig(v, 64); break;
            case "notiz":
                var dr = DsGewaehlt(d) ?? throw new InvalidOperationException("Wähle zuerst links einen Drucker.");
                b.Drucker.First(x => x.Name == dr.Name).Notiz = v.Length > 500 ? v[..500] : v; break;
            default: throw new ArgumentException("Unbekannte Einstellung.");
        }
        DsSpeichern(d, b, "Einstellung geändert");
    }

    /// <summary>Fremdformat: Bilder (Foto vom Handy, Scan aus einem anderen Programm) als Seiten übernehmen – Datei wird in den Scan-Ordner kopiert, das Original bleibt.</summary>
    public int DsBilderHinzu(ProgramDocument d, IReadOnlyList<string> dateien)
    {
        if (GtKiSperre(DruckScanKey, "Bilder als Seiten übernehmen")) return 0;
        var b = DsBuchVon(d); var dir = DsScanOrdner; Directory.CreateDirectory(dir); var n = 0; var fehler = new List<string>();
        foreach (var f in dateien)
        {
            if (SichererPfad.Grund(f, DsBildExt, out var voll) is { } g) { fehler.Add($"„{Path.GetFileName(f)}“: {g}"); continue; }
            if (!File.Exists(voll)) { fehler.Add($"„{Path.GetFileName(f)}“ gibt es nicht."); continue; }
            if (new FileInfo(voll).Length > 60L * 1024 * 1024) { fehler.Add($"„{Path.GetFileName(f)}“ ist größer als 60 MB."); continue; }
            try { using var _ = File.OpenRead(voll); ScanDecode(voll, 64); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or NotSupportedException or UnauthorizedAccessException) { fehler.Add($"„{Path.GetFileName(f)}“ ist kein lesbares Bild."); continue; }
            var ziel = DocScan.Unique(dir, DocScan.FileName(GeraeteZeit.Jetzt.LocalDateTime, Path.GetFileNameWithoutExtension(voll), Path.GetExtension(voll).ToLowerInvariant()));
            File.Copy(voll, UserFile(ziel));
            b.Seiten.Add(new DsSeite { Datei = Path.GetFileName(ziel), Modus = "original", Quelle = "Datei", Zeit = GeraeteZeit.JetztIso() }); n++;
        }
        if (n > 0) { GeraeteJson.Protokoll(b.Protokoll, $"{n} Bild(er) als Seite übernommen."); DsSpeichern(d, b, "Seiten hinzugefügt"); _dsMode[d.Id] = 1; }
        _progMsg[DruckScanKey] = (n > 0 ? $"{GeraeteText.Anzahl(n, "Seite", "Seiten")} übernommen." : "Keine Seite übernommen.") + (fehler.Count > 0 ? " " + string.Join(" · ", fehler.Take(3)) : "");
        if (n == 0 && fehler.Count > 0) throw new InvalidOperationException(_progMsg[DruckScanKey]);
        return n;
    }

    async Task DsBilderWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(DruckScanKey, "Bild als Seite")) return; // T-0821i Nachtrag (Befund 4): nur die Person – auf jedem Weg (Knopf, Menü, erster Schritt, Plan)
        if (GtKiSperre(DruckScanKey, "Bilder als Seiten übernehmen")) return; // vor der Dateiauswahl: kein Dialog für einen KI-Klick
        if (await PickMediaFile("ds-bild", "Bild als Seite (Foto oder Scan)", [.. DsBildExt.Select(x => "*" + x)]) is not { } f) return;
        ProgramRun(DruckScanKey, () => DsBilderHinzu(d, [f]));
    }

    public void DsSeiteEntfernen(ProgramDocument d, int i)
    {
        var b = DsBuchVon(d); if (i < 0 || i >= b.Seiten.Count) return;
        b.Seiten.RemoveAt(i); DsSpeichern(d, b, "Seite entfernt");
        _progMsg[DruckScanKey] = "Seite entfernt – Strg+Z holt sie zurück. Die Bilddatei bleibt im Ordner „Scans“.";
    }

    public void DsSeiteModus(ProgramDocument d, int i, string modus)
    {
        if (!DocScan.Modes.Any(m => m.Id == modus)) throw new ArgumentException("Unbekannte Aufbereitung.");
        var b = DsBuchVon(d); if (i < 0 || i >= b.Seiten.Count) return;
        b.Seiten[i].Modus = modus; DsSpeichern(d, b, "Aufbereitung geändert");
    }

    /// <summary>Alle Seiten als eine PDF – jede Seite aufbereitet mit <see cref="DocScan.Process"/> (Dokument, Graustufen, Schwarzweiß, Foto).</summary>
    string DsPdf(ProgramDocument d, string f)
    {
        var b = DsBuchVon(d);
        if (b.Seiten.Count == 0) throw new InvalidOperationException("Es gibt noch keine Seite – erst „Scannen …“ oder ein Bild hinzufügen.");
        var seiten = new List<Trendo.Core.Kreativ.Pixmap>();
        foreach (var s in b.Seiten)
        {
            var p = DsSeitenDatei(s) ?? throw new InvalidOperationException($"Die Seite „{s.Datei}“ liegt nicht im Ordner „Scans“ – Trendo liest sie aus Sicherheitsgründen nicht.");
            if (!File.Exists(p)) throw new FileNotFoundException($"Die Seite „{s.Datei}“ fehlt im Ordner „Scans“.", p);
            seiten.Add(DocScan.Process(ScanDecode(p), null, 0, DocScan.Modes.Any(m => m.Id == s.Modus) ? s.Modus : "dokument"));
        }
        RzAtomic(f, t => DocScan.WritePdf(seiten, t, b.Titel));
        _progMsg[DruckScanKey] = $"PDF mit {GeraeteText.Anzahl(seiten.Count, "Seite", "Seiten")} gespeichert: {Path.GetFileName(f)}.";
        return f;
    }

    // ---------------- Fehlersuche ----------------

    /// <summary>Befunde der Prüfung als Diagnosen merken (Quelle „Trendo“) – ersetzt frühere Diagnosen von Trendo, die der KI bleiben.</summary>
    public int DsBefundeMerken(ProgramDocument d)
    {
        var b = DsBuchVon(d); var bf = DruckScan.Fehlersuche(b, GeraeteZeit.Jetzt);
        b.Diagnosen.RemoveAll(x => x.Quelle == "Trendo");
        foreach (var f in bf) b.Diagnosen.Add(new DsDiagnose { Drucker = f.Drucker, Ursache = DruckScan.Ursache(f), Hinweis = f.NaechsterSchritt, Quelle = "Trendo", Zeit = GeraeteZeit.JetztIso() });
        if (bf.Count == 0) b.Diagnosen.Add(new DsDiagnose { Ursache = "Keine Störung erkennbar", Hinweis = "Windows meldet keine Störung.", Quelle = "Trendo", Zeit = GeraeteZeit.JetztIso() });
        DsSpeichern(d, b, "Befunde gemerkt"); _dsMode[d.Id] = 2;
        _progMsg[DruckScanKey] = bf.Count == 0 ? "Keine Störung erkennbar." : $"{GeraeteText.Anzahl(bf.Count, "Befund", "Befunde")} gemerkt.";
        return bf.Count;
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Drucker-Diagnose“: Die KI liest Zustand, Störungen und Warteschlangen und legt genau eine Diagnose an (Drucker, Ursache aus der festen Liste, Hinweis).
    /// Sie druckt, scannt, bricht ab und stellt nichts um. Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt.</summary>
    ProgramKiAction DsKiDiagnose => new(new AssistAction("drucker.diagnose", "Eine Diagnose für einen Drucker anlegen: drucker = Name aus der Liste, ursache = eine der Ursachen, hinweis = nächster Schritt in einem Satz",
        ["drucker", "druckt nicht", "diagnose", "warteschlange", "offline", "fehler", "störung", "ursache", "papier", "toner"],
        [new AssistParam("drucker", "Name des Druckers (genau wie in der Liste)"), new AssistParam("ursache", "Ursache: " + string.Join(", ", DruckScan.Ursachen)),
         new AssistParam("hinweis", "Nächster Schritt in einem Satz", Required: false)]),
        (d, a) =>
        {
            var b = DsBuchVon(d);
            var name = (a.GetValueOrDefault("drucker") ?? "").Trim();
            var dr = b.Drucker.FirstOrDefault(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"Den Drucker „{GeraeteRechte.Einzeilig(name, 60)}“ gibt es in der Liste nicht. Nichts übernommen.");
            var u = (a.GetValueOrDefault("ursache") ?? "").Trim();
            var ursache = DruckScan.Ursachen.FirstOrDefault(x => string.Equals(x, u, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException($"Ursache „{GeraeteRechte.Einzeilig(u, 60)}“ gibt es nicht. Nichts übernommen.");
            b.Diagnosen.Add(new DsDiagnose { Drucker = dr.Name, Ursache = ursache, Hinweis = GeraeteRechte.Einzeilig(a.GetValueOrDefault("hinweis"), 300), Quelle = "KI", Zeit = GeraeteZeit.JetztIso() });
            DsSpeichern(d, b, "Diagnose (KI)"); _dsMode[d.Id] = 2;
            _progMsg[DruckScanKey] = $"KI: „{dr.Name}“ – {ursache}.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ steht die Diagnose in der Liste – gedruckt, gescannt oder umgestellt wird nichts; ein Rückgängig-Schritt nimmt sie zurück." };

    /// <summary>Nach jeder KI-Änderung: nur neue Diagnosen, Ursache aus der festen Liste, Drucker aus der Liste; alles andere bleibt.</summary>
    public static string? DsKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = DruckScan.Lesen(vorher); var b = DruckScan.Lesen(nachher);
        if (b.Diagnosen.Count < a.Diagnosen.Count) return "Die KI darf keine Diagnosen löschen.";
        for (var i = 0; i < a.Diagnosen.Count; i++)
            if (GeraeteJson.To(a.Diagnosen[i]).ToJsonString() != GeraeteJson.To(b.Diagnosen[i]).ToJsonString()) return "Die KI darf bestehende Diagnosen nicht ändern.";
        foreach (var x in b.Diagnosen.Skip(a.Diagnosen.Count))
        {
            if (!DruckScan.Ursachen.Contains(x.Ursache)) return $"Ursache „{x.Ursache}“ gibt es nicht.";
            if (x.Drucker.Length > 0 && !b.Drucker.Any(p => p.Name == x.Drucker)) return $"Drucker „{x.Drucker}“ gibt es nicht.";
        }
        a.Diagnosen.Clear(); b.Diagnosen.Clear(); a.Protokoll.Clear(); b.Protokoll.Clear();
        return DruckScan.Json(a).ToJsonString() == DruckScan.Json(b).ToJsonString() ? null : "Die KI darf in „Drucker & Scanner“ nur Diagnosen anlegen – drucken, scannen, Aufträge und Einstellungen bleiben bei dir.";
    }

    ProgramSpec DsSpec() => new(DruckScanKey, DruckScanStudio, "Drucker & Scanner")
    {
        Sentence = "Drucker und Warteschlangen sehen, Standarddrucker und Testseite nach Vorschau, hängende Aufträge finden und abbrechen, mit dem Scanner scannen und als PDF speichern.",
        Folder = "Drucker und Scanner",
        FillHeight = true,
        GroupLevels = new() { ["Geräte"] = 0, ["Drucken"] = 0, ["Scannen"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Meine Drucker", "Drucker und Scanner dieses PCs lesen", DruckScan.Neu),
            new("beispiel", "Beispiel: Büro", "Ein hängender Auftrag, ein Drucker offline, ein Scanner", DruckScan.Beispiel),
        ],
        Ribbon =
        [
            ("Geräte", [
                new ProgramCmd("ds-lesen", "Drucker lesen", d => _ = DsLesen(d), Primary: true, Tip: "Drucker, Warteschlangen und Scanner lesen – ändert nichts (F5)") { NurPerson = true },
                new ProgramCmd("ds-windows", "Windows-Einstellungen", d => GtWindowsWeg(DruckScanKey, "ms-settings:printers"), Tip: "„Drucker & Scanner“ der Windows-Einstellungen öffnen", Level: 1) { NurPerson = true },
            ]),
            ("Drucken", [
                new ProgramCmd("ds-standard", "Als Standard …", d => DsStandardPlan(d), Tip: "Erst Vorschau, dann „Ja, ausführen“") { NurPerson = true },
                new ProgramCmd("ds-testseite", "Testseite …", d => DsTestseitePlan(d), Tip: "Erst Vorschau – gedruckt wird nur nach „Ja, ausführen“") { NurPerson = true },
            ]),
            ("Scannen", [
                new ProgramCmd("ds-scan", "Scannen …", d => DsScanPlan(d), Tip: "Erst Vorschau – gescannt wird nur nach „Ja, ausführen“ (Strg+Umschalt+E)") { NurPerson = true },
                new ProgramCmd("ds-bild", "Bild als Seite …", d => _ = DsBilderWaehlen(d), Tip: "Foto oder Scan aus einem anderen Programm als Seite übernehmen", Level: 1) { NurPerson = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("ds-v-drucker", "Drucker", d => DsSetMode(d, 0)) { NurPerson = true },
                new ProgramCmd("ds-v-scannen", "Scannen", d => DsSetMode(d, 1)) { NurPerson = true },
                new ProgramCmd("ds-v-hilfe", "Fehlersuche", d => DsSetMode(d, 2), Tip: "Warum druckt es nicht? (Strg+Umschalt+H)") { NurPerson = true },
            ]),
        ],
        Exports =
        [
            new("pdf", "Scan als PDF", ".pdf", (d, f) => DsPdf(d, f)),
            new("csv", "Drucker und Warteschlangen (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, DruckScan.Csv(DsBuchVon(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2,
        SimplePrefer = ["ds-lesen", "ds-scan", "ds-testseite", "ds-v-hilfe"],
        KiActions = [DsKiDiagnose],
        KiCheck = DsKiCheck,
        KiHint = "Mit „drucker.diagnose“ legst du GENAU EINE Diagnose an – ein Schritt mit drucker (Pflicht, Name genau wie in der Liste), ursache (Pflicht, genau eine von: " + string.Join(", ", DruckScan.Ursachen) + ") und hinweis (nächster Schritt, ein Satz). "
               + "Schreib nicht mit „dokument.setzen“ in Drucker, Aufträge oder Diagnosen. Du druckst, scannst, brichst nichts ab und stellst nichts um. „drucker.diagnose“ ist der einzige Schritt: danach plane nichts weiter.",
        KiLocked = ["drucker", "scanner", "seiten", "diagnosen", "windowsVerwaltetStandard", "standardVorher"],
        Menus = d =>
        [
            new("Geräte",
            [
                new("ds-key-lesen", "Drucker lesen", () => _ = DsLesen(d), "F5"),
                new("ds-key-scan", "Scannen …", () => ProgramRun(DruckScanKey, () => DsScanPlan(d)), "Strg+Umschalt+E"), // T-0821i: Strg+Umschalt+S ist „Speichern unter“ – E wie „Einscannen“
                new("ds-key-hilfe", "Fehlersuche", () => { DsSetMode(d, 2); Show(DruckScanKey); }, "Strg+Umschalt+H"), // T-0821i: Strg+Umschalt+F ist die Suche im System
            ]),
        ],
        FirstStep = new("Drucker lesen", "Trendo liest Drucker, Warteschlangen und Scanner dieses PCs. Dabei wird nichts gedruckt und nichts umgestellt.",
            d => _ = DsLesen(d), d => DsBuchVon(d).Drucker.Count == 0 && DsBuchVon(d).Stand.Length == 0) { Befehl = "ds-lesen" },
        Workspace = DsWorkspace, DataCheck = d => DsBuchVon(d),
        Properties = DsProperties,
        Status = d =>
        {
            var b = DsBuchVon(d); var f = DruckScan.Fehlersuche(b, GeraeteZeit.Jetzt).Count;
            return $"{b.Drucker.Count} Drucker · Standard: {b.Drucker.FirstOrDefault(x => x.Standard)?.Name ?? "keiner"} · {GeraeteText.Anzahl(b.Drucker.Sum(x => x.Auftraege.Count), "Auftrag", "Aufträge")} · {GeraeteText.Anzahl(b.Seiten.Count, "Seite", "Seiten")}" + (f > 0 ? " · " + GeraeteText.Anzahl(f, "Auffälligkeit", "Auffälligkeiten") : " · keine Störung");
        },
        Help = "Drucker lesen zeigt alle Drucker mit Zustand und Warteschlange. Standarddrucker, Testseite, Auftrag abbrechen und Scannen zeigen erst eine Vorschau; erst „Ja, ausführen“ tut es. "
             + "Fehlersuche: Trendo wertet aus, was Windows meldet – hängende Aufträge, offline, Papier, Toner, Klappe. Die Druckwarteschlange von Windows neu zu starten braucht Verwalterrechte; "
             + "Trendo macht das nicht, sondern nennt den Windows-Weg (oder: PC neu starten). Scannen läuft über WIA – Auflösung und Farbe stehen rechts. Seiten werden wie bei „Dokumente scannen“ aufbereitet und als PDF gespeichert.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control DsWorkspace(ProgramDocument d)
    {
        var b = DsBuchVon(d); var mode = DsModeOf(d); var befunde = DruckScan.Fehlersuche(b, GeraeteZeit.Jetzt);
        var kopf = GtAnsichten(DruckScanKey, "ds", DsModes, mode, i => _dsMode[d.Id] = i,
            i => i switch { 0 => $"Drucker ({b.Drucker.Count})", 1 => $"Scannen ({b.Seiten.Count})", _ => befunde.Count > 0 ? $"Fehlersuche · {befunde.Count}" : "Fehlersuche" });
        Control body = mode switch { 1 => DsScanView(d, b), 2 => DsHilfeView(d, b, befunde), _ => DsDruckerView(d, b) };
        var grid = WorkSurface.Mark(GtRahmen("ds-work", DruckScanKey, "ds", kopf, body), "Drucker mit Warteschlange, Scannen zu PDF und Fehlersuche (wie Drucker & Scanner)");
        BueroFileDrop(grid, DruckScanKey, BueroExt(DsBildExt), "Bilder als Seiten (PNG, JPG, TIFF)", (doc, files) => ProgramRun(DruckScanKey, () => DsBilderHinzu(doc, files)));
        return grid;
    }

    Control DsDruckerView(ProgramDocument d, DsBuch b)
    {
        var sel = DsGewaehlt(d);
        var left = new StackPanel { Name = "ds-liste", Spacing = 2 };
        left.Children.Add(H($"Drucker ({b.Drucker.Count})", Schrift.Zwischentitel));
        if (b.Drucker.Count == 0) left.Children.Add(P(b.Stand.Length == 0 ? "Noch nicht gelesen – oben „Drucker lesen“." : "Windows meldet keinen Drucker.", Muted));
        var i = 0;
        foreach (var dr in b.Drucker)
        {
            var name = dr.Name; var idx = i++;
            var stoerung = DruckScan.StatusText(dr) is "offline" or "offline gestellt" || DruckScan.FehlerText(dr.Fehler).Length > 0;
            var row = GtListenZeile("ds-item-" + idx, dr.Name + (dr.Standard ? " · Standard" : ""), $"{DruckScan.StatusText(dr)}" + (dr.Auftraege.Count > 0 ? " · " + GeraeteText.Anzahl(dr.Auftraege.Count, "Auftrag", "Aufträge") : "") + (dr.Fehler != 9 && DruckScan.FehlerText(dr.Fehler) is { Length: > 0 } ft ? " · " + ft : ""),
                dr.Name == sel?.Name, stoerung, $"{dr.Name}{(dr.Standard ? ", Standarddrucker" : "")}, {DruckScan.StatusText(dr)}, {GeraeteText.Anzahl(dr.Auftraege.Count, "Auftrag", "Aufträge")}", () => { _dsSel[d.Id] = name; Show(DruckScanKey); });
            row.ContextMenu = BueroMenu(DruckScanKey, "ds-item-menu-" + idx, () => _dsSel[d.Id] = name,
                ("ds-m-standard", "Als Standard …", () => DsStandardPlan(d), !dr.Standard),
                ("ds-m-testseite", "Testseite …", () => DsTestseitePlan(d), true),
                ("-", "", () => { }, true),
                ("ds-m-windows", "In Windows öffnen", () => GtWindowsWeg(DruckScanKey, "ms-settings:printers"), true));
            left.Children.Add(row);
        }
        Control right = sel is null ? P("Wähle links einen Drucker – oder oben „Drucker lesen“.", Muted) : DsDetail(d, b, sel);
        return GtZweiSpalten("ds", left, right);
    }

    Control DsDetail(ProgramDocument d, DsBuch b, DsDrucker dr)
    {
        var sp = new StackPanel { Name = "ds-detail", Spacing = Raster.A8, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H(dr.Name, Schrift.Zwischentitel));
        var kz = new WrapPanel();
        var off = DruckScan.StatusText(dr) is "offline" or "offline gestellt";
        kz.Children.Add(GeldKennzahl("ds-k-zustand", "Zustand", DruckScan.StatusText(dr), off ? K4Warn : dr.Status == 3 ? GtGut : null));
        kz.Children.Add(GeldKennzahl("ds-k-auftraege", "Warteschlange", dr.Auftraege.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        kz.Children.Add(GeldKennzahl("ds-k-art", "Art", DruckScan.Virtuell(dr) ? "Datei (virtuell)" : dr.Netzwerk ? "Netzwerk" : "USB/lokal"));
        sp.Children.Add(kz);
        if (dr.Fehler != 9 && DruckScan.FehlerText(dr.Fehler) is { Length: > 0 } ft) sp.Children.Add(new TextBlock { Name = "ds-fehler", Text = "Der Drucker meldet: " + ft + ".", Foreground = K4Warn, FontSize = Schrift.Text });
        sp.Children.Add(P($"Treiber: {dr.Treiber} · Anschluss: {dr.Anschluss}", Muted));
        var k = new WrapPanel();
        if (!dr.Standard) k.Children.Add(GeldKnopf("ds-d-standard", "Als Standard …", () => ProgramRun(DruckScanKey, () => DsStandardPlan(d)), "Erst Vorschau, dann „Ja, ausführen“"));
        if (b.StandardVorher.Length > 0 && b.Drucker.Any(x => x.Name == b.StandardVorher && !x.Standard)) k.Children.Add(GeldKnopf("ds-d-zurueck", $"Zurück auf „{b.StandardVorher}“ …", () => ProgramRun(DruckScanKey, () => DsStandardZurueckPlan(d)), "Den früheren Standarddrucker wieder setzen (mit Vorschau)"));
        k.Children.Add(GeldKnopf("ds-d-testseite", "Testseite …", () => ProgramRun(DruckScanKey, () => DsTestseitePlan(d)), "Erst Vorschau – gedruckt wird nur nach „Ja“"));
        sp.Children.Add(k);
        sp.Children.Add(H("Warteschlange", Schrift.Zwischentitel));
        if (dr.Auftraege.Count == 0) sp.Children.Add(P("Leer – nichts wartet auf den Druck.", Muted));
        var tab = new StackPanel { Name = "ds-auftraege", Spacing = 4 };
        var i = 0;
        foreach (var a in dr.Auftraege)
        {
            var aid = a.Id; var idx = i++;
            var haengt = (a.Bits & (2 | 1024)) != 0 || GeraeteZeit.Lesen(a.Zeit) is { } t && GeraeteZeit.Jetzt - t > TimeSpan.FromMinutes(15) && (a.Bits & 16) == 0;
            var zeile = new DockPanel { Name = "ds-auftrag-" + idx };
            var ab = GeldKnopf("ds-abbrechen-" + idx, "Abbrechen …", () => ProgramRun(DruckScanKey, () => DsAbbrechenPlan(d, dr.Name, aid)), "Erst Vorschau, dann „Ja, ausführen“");
            DockPanel.SetDock(ab, Avalonia.Controls.Dock.Right); zeile.Children.Add(ab);
            zeile.Children.Add(new StackPanel { Spacing = 1, Children = {
                new TextBlock { Text = a.Dokument.Length > 0 ? a.Dokument : "(ohne Namen)", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = $"{DruckScan.AuftragZustand(a)} · {GeraeteText.Anzahl(a.Seiten, "Seite", "Seiten")} · {GeraeteZeit.Text(a.Zeit)}" + (haengt ? " · hängt" : ""), Foreground = haengt ? K4Warn : Muted, FontSize = Schrift.Hilfe } } });
            AutomationProperties.SetName(zeile, $"Auftrag {a.Dokument}, {DruckScan.AuftragZustand(a)}" + (haengt ? ", hängt" : ""));
            tab.Children.Add(zeile);
        }
        sp.Children.Add(tab);
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(DruckScanKey, "ds-f-notiz", dr.Notiz, "Notiz zum Drucker (z. B. wo der Toner liegt)", v => DsEinstellung(d, "notiz", v), 420, multi: true)));
        return sp;
    }

    Control DsScanView(ProgramDocument d, DsBuch b)
    {
        var sp = new StackPanel { Name = "ds-scan", Spacing = Raster.A8, MaxWidth = 980, HorizontalAlignment = HorizontalAlignment.Left };
        var z = new WrapPanel();
        var sc = DsScannerVon(d);
        var cb = new ComboBox { Name = "ds-f-scanner", ItemsSource = b.Scanner.Select(s => s.Name).ToList(), SelectedIndex = sc is null ? -1 : b.Scanner.IndexOf(b.Scanner.First(s => s.Id == sc.Id)), MinWidth = 220 };
        AutomationProperties.SetName(cb, "Scanner");
        cb.SelectionChanged += (_, _) => { if (cb.SelectedIndex >= 0 && cb.SelectedIndex < b.Scanner.Count) { _dsScanner[d.Id] = b.Scanner[cb.SelectedIndex].Id; } };
        z.Children.Add(GeldBeschriftet("Scanner", b.Scanner.Count == 0 ? P("Kein Scanner gefunden.", Muted) : cb));
        var dpi = new ComboBox { Name = "ds-f-dpi", ItemsSource = DruckScan.DpiWerte.Select(x => x + " dpi").ToList(), SelectedIndex = Math.Max(0, Array.IndexOf(DruckScan.DpiWerte, b.Dpi)), MinWidth = 110 };
        AutomationProperties.SetName(dpi, "Auflösung");
        dpi.SelectionChanged += (_, _) => { var v = DruckScan.DpiWerte[Math.Max(0, dpi.SelectedIndex)]; if (v != b.Dpi) ProgramRun(DruckScanKey, () => DsEinstellung(d, "dpi", v.ToString(System.Globalization.CultureInfo.InvariantCulture))); };
        z.Children.Add(GeldBeschriftet("Auflösung", dpi));
        var fa = new ComboBox { Name = "ds-f-farbe", ItemsSource = DruckScan.Farben.Select(x => x.Name).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(DruckScan.Farben, x => x.Id == b.Farbe)), MinWidth = 150 };
        AutomationProperties.SetName(fa, "Farbe");
        fa.SelectionChanged += (_, _) => { var v = DruckScan.Farben[Math.Max(0, fa.SelectedIndex)].Id; if (v != b.Farbe) ProgramRun(DruckScanKey, () => DsEinstellung(d, "farbe", v)); };
        z.Children.Add(GeldBeschriftet("Farbe", fa));
        z.Children.Add(GeldBeschriftet("Titel der PDF", GeldFeld(DruckScanKey, "ds-f-titel", b.Titel, "Titel der PDF", v => DsEinstellung(d, "titel", v), 200)));
        sp.Children.Add(z);
        var k = new WrapPanel();
        k.Children.Add(GeldKnopf("ds-s-scan", "Scannen …", () => ProgramRun(DruckScanKey, () => DsScanPlan(d)), "Erst Vorschau – gescannt wird nur nach „Ja, ausführen“"));
        k.Children.Add(GeldKnopf("ds-s-bild", "Bild als Seite …", () => _ = DsBilderWaehlen(d), "Foto oder Scan aus einem anderen Programm übernehmen"));
        sp.Children.Add(k);
        sp.Children.Add(H($"Seiten ({b.Seiten.Count})", Schrift.Zwischentitel));
        if (b.Seiten.Count == 0) sp.Children.Add(P("Noch keine Seite. „Scannen …“ – oder Bilder hierher ziehen.", Muted));
        var seiten = new WrapPanel { Name = "ds-seiten" };
        for (var i = 0; i < b.Seiten.Count; i++)
        {
            var s = b.Seiten[i]; var ii = i; var pfad = DsSeitenDatei(s);
            Control bild;
            try
            {
                if (pfad is null || !File.Exists(pfad)) throw new FileNotFoundException("Seite fehlt");
                using var fs = File.OpenRead(pfad);
                bild = new Image { Source = Avalonia.Media.Imaging.Bitmap.DecodeToWidth(fs, 240), Stretch = Stretch.Uniform, Height = 170 };
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or UnauthorizedAccessException)
            { bild = new TextBlock { Text = pfad is null ? "Seite liegt nicht im Ordner „Scans“" : "Bild fehlt", Foreground = K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, Width = 120, Margin = new Thickness(Raster.A8) }; }
            var modus = new ComboBox { Name = $"ds-seite-modus-{i}", ItemsSource = DocScan.Modes.Select(m => m.Name).ToList(), SelectedIndex = Math.Max(0, DocScan.Modes.ToList().FindIndex(m => m.Id == s.Modus)), MinWidth = 120 };
            AutomationProperties.SetName(modus, $"Aufbereitung Seite {i + 1}");
            modus.SelectionChanged += (_, _) => { var v = DocScan.Modes[Math.Max(0, modus.SelectedIndex)].Id; if (v != s.Modus) ProgramRun(DruckScanKey, () => DsSeiteModus(d, ii, v)); };
            var karte = new Border { Name = "ds-seite-" + i, BorderBrush = GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A8), Margin = new Thickness(0, 0, Raster.A8, Raster.A8),
                Child = new StackPanel { Spacing = 4, Children = { bild, new TextBlock { Text = $"Seite {i + 1} · {s.Quelle}", Foreground = Muted, FontSize = Schrift.Hilfe }, modus,
                    GeldKnopf($"ds-seite-weg-{i}", "Entfernen", () => ProgramRun(DruckScanKey, () => DsSeiteEntfernen(d, ii)), "Seite aus dem Dokument nehmen (Strg+Z holt sie zurück)") } } };
            AutomationProperties.SetName(karte, $"Seite {i + 1}, {s.Quelle}");
            seiten.Children.Add(karte);
        }
        sp.Children.Add(seiten);
        sp.Children.Add(P("Fertig? Oben „Export“ → „Scan als PDF“. Die Bilder liegen im Ordner „Drucker und Scanner/Scans“.", Muted));
        return GeldKarte(new ScrollViewer { Content = sp, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "ds-scan-karte");
    }

    Control DsHilfeView(ProgramDocument d, DsBuch b, List<DsBefund> befunde)
    {
        var sp = new StackPanel { Name = "ds-hilfe", Spacing = Raster.A8, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        sp.Children.Add(H(b.Stand.Length == 0 ? "Fehlersuche – erst „Drucker lesen“" : befunde.Count == 0 ? "Keine Störung erkennbar" : GeraeteText.Anzahl(befunde.Count, "Auffälligkeit", "Auffälligkeiten"), Schrift.Zwischentitel));
        var i = 0;
        foreach (var f in befunde)
        {
            var idx = i++;
            var box = new StackPanel { Spacing = 2, Margin = new Thickness(0, Raster.A8, 0, 0) };
            box.Children.Add(GtZeile("ds-befund-" + idx, (f.Drucker.Length > 0 ? f.Drucker + ": " : "") + f.Text, false));
            box.Children.Add(new TextBlock { Text = "Nächster Schritt: " + f.NaechsterSchritt, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(16, 0, 0, 0) });
            var k = new WrapPanel { Margin = new Thickness(16, 2, 0, 0) };
            if (f.AuftragId is { } aid) { var dn = f.Drucker; k.Children.Add(GeldKnopf($"ds-befund-abbrechen-{idx}", "Auftrag abbrechen …", () => ProgramRun(DruckScanKey, () => DsAbbrechenPlan(d, dn, aid)), "Erst Vorschau, dann „Ja, ausführen“")); }
            if (f.WindowsWeg is { } weg) k.Children.Add(GeldKnopf($"ds-befund-weg-{idx}", "In Windows öffnen", () => ProgramRun(DruckScanKey, () => GtWindowsWeg(DruckScanKey, weg)), "Passende Seite der Windows-Einstellungen"));
            if (k.Children.Count > 0) box.Children.Add(k);
            sp.Children.Add(box);
        }
        sp.Children.Add(P("Hängt die Warteschlange auch nach dem Abbrechen? Dann muss der Windows-Dienst „Druckwarteschlange“ neu starten – das braucht Verwalterrechte. Trendo macht das nicht still; ein Neustart des PCs hilft auch.", Muted));
        sp.Children.Add(new WrapPanel { Children = {
            GeldKnopf("ds-hilfe-neu", "Neu prüfen", () => _ = DsLesen(d), "Drucker neu lesen"),
            GeldKnopf("ds-hilfe-merken", "Befunde merken", () => ProgramRun(DruckScanKey, () => DsBefundeMerken(d)), "Ergebnis mit Zeit in der Liste unten speichern") } });
        sp.Children.Add(H("Gemerkte Diagnosen", Schrift.Zwischentitel));
        var dl = new StackPanel { Name = "ds-diagnosen", Spacing = 2 };
        foreach (var x in b.Diagnosen.AsEnumerable().Reverse().Take(20))
            dl.Children.Add(new TextBlock { Text = $"{GeraeteZeit.Text(x.Zeit)} · {(x.Drucker.Length > 0 ? x.Drucker + " · " : "")}{x.Ursache}{(x.Hinweis.Length > 0 ? " – " + x.Hinweis : "")} ({x.Quelle})", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (b.Diagnosen.Count == 0) dl.Children.Add(P("Noch keine. „Befunde merken“ oder die KI fragen („Warum druckt der Drucker nicht?“).", Muted));
        sp.Children.Add(dl);
        return GeldKarte(new ScrollViewer { Content = sp, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, "ds-hilfe-karte");
    }

    Control DsProperties(ProgramDocument d)
    {
        var b = DsBuchVon(d);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Drucker & Scanner", Schrift.Zwischentitel));
        sp.Children.Add(P(GtStandText(b.Stand), Muted));
        sp.Children.Add(GtZeile("ds-p-standard", b.Drucker.FirstOrDefault(x => x.Standard) is { } s ? $"Standarddrucker: {s.Name}" : "Kein Standarddrucker gesetzt.", b.Drucker.Any(x => x.Standard) ? true : b.Drucker.Count > 0 ? false : null));
        if (b.WindowsVerwaltetStandard) sp.Children.Add(P("Windows verwaltet den Standarddrucker selbst (nimmt den zuletzt benutzten). Ausschalten geht in den Windows-Einstellungen.", K4Warn));
        sp.Children.Add(GtZeile("ds-p-scanner", b.Scanner.Count > 0 ? $"{b.Scanner.Count} Scanner (WIA)" : "Kein Scanner gefunden.", b.Scanner.Count > 0 ? true : null));
        sp.Children.Add(GeldKnopf("ds-p-windows", "Windows-Einstellungen öffnen", () => ProgramRun(DruckScanKey, () => GtWindowsWeg(DruckScanKey, "ms-settings:printers")), "Drucker hinzufügen, entfernen, offline-Schalter, Standard von Windows verwalten lassen"));
        sp.Children.Add(P("Drucker hinzufügen oder entfernen, Treiber und die Druckwarteschlange neu starten gehen in Windows. Trendo druckt und scannt nur nach Vorschau und „Ja“.", Muted));
        sp.Children.Add(H("Verlauf", Schrift.Zwischentitel));
        var log = new StackPanel { Name = "ds-protokoll", Spacing = 2 };
        foreach (var e in b.Protokoll.AsEnumerable().Reverse().Take(8)) log.Children.Add(new TextBlock { Text = $"{GeraeteZeit.Text(e.Zeit)}: {e.Text}", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (b.Protokoll.Count == 0) log.Children.Add(P("Noch nichts.", Muted));
        sp.Children.Add(log);
        return sp;
    }
}
