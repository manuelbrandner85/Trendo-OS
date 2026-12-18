using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>STUDIO-PDFTOOLS-01 PDF-Werkstatt (T-0672, Freigabe 09.11./15.11.2026): Stapel-Arbeit an PDF-Dateien wie in PDF24 oder PDFsam – links das Werkzeug,
/// in der Mitte das Seitenraster (MainWindow.PdfWerkstattFlaeche.cs), hier Daten und Ablauf. Nutzt den Kern von „Trendo PDF“ (PdfTools) und dessen Seitenbilder (PdfView, PDFium).
/// Jede Aktion schreibt neue Dateien in „Ergebnisse“ – das Original bleibt. Anforderungen: docs/nachbau/pdf-werkstatt/anforderungen.md.</summary>
public partial class MainWindow
{
    public const string PwKey = "pdf-werkstatt-programm";
    const string PwStudio = "STUDIO-PDFTOOLS-01";

    /// <summary>Werkzeuge: Id, Zeichen, Name, was es tut.</summary>
    static readonly (string Id, string Icon, string Name, string What)[] PwTools =
    [
        ("zusammenfuegen", "⧉", "Zusammenfügen", "Alle PDFs der Liste in dieser Reihenfolge zu einer Datei."),
        ("teilen", "✂", "Teilen", "Jede PDF nach Bereichen („1-3; 4-z“) oder alle n Seiten in mehrere Dateien."),
        ("ordnen", "▦", "Seiten ordnen", "Seiten in der Übersicht verschieben, drehen oder löschen – auch über mehrere Dateien hinweg."),
        ("bilder", "🖼", "Bilder zu PDF", "PNG- und JPG-Bilder der Liste werden Seiten einer PDF."),
        ("komprimieren", "⇲", "Komprimieren", "Bilder verkleinern und neu packen – die Größe vorher/nachher wird gemessen."),
        ("wasserzeichen", "▨", "Wasserzeichen", "Text schräg und halbdurchsichtig über die Seiten."),
        ("stempel", "▣", "Stempel", "Stempel wie „GEPRÜFT“ oder „KOPIE“ mit Datum in eine Ecke."),
        ("seitenzahlen", "#", "Seitenzahlen", "„Seite 1 von 5“ unten, oben, links oder rechts – Deckblatt auf Wunsch ohne."),
        ("metadaten", "ⓘ", "Metadaten", "Titel, Verfasser und Thema setzen – oder alle Angaben entfernen."),
        ("passwort", "🔒", "Passwort", "Mit Passwort schützen – oder mit dem bekannten Passwort entsperren."),
        ("schwaerzen", "▬", "Schwärzen", "Balken über Stellen ziehen; die Seite wird zum Bild, der Inhalt darunter ist danach wirklich weg."),
        ("vergleichen", "⇄", "Vergleichen", "Text zweier PDFs Zeile für Zeile vergleichen – mit Seitenangabe."),
    ];

    /// <summary>Werkzeuge, die je Datei der Liste laufen (Stapel).</summary>
    static readonly string[] PwPerFile = ["teilen", "komprimieren", "wasserzeichen", "stempel", "seitenzahlen", "metadaten", "passwort"];

    /// <summary>Was nur im Speicher steht und fest zu einem Dokument gehört: Auswahl, Passwort, letzter Vergleich, gezeigte Seite, laufende Arbeit.</summary>
    sealed class PwStand
    {
        /// <summary>Gewählte Seiten als (Datei, Seite) – nicht als Stelle, damit Rückgängig nie eine andere Seite auswählt. <see cref="SelDateien"/>: Dateiliste, für die das gilt.</summary>
        public readonly HashSet<(int F, int P)> Sel = []; public string SelDateien = "";
        public (int F, int P)? Zeigt, Anker; public bool Gross, Tastatur; public string Ansicht = "seiten"; public int Zoom = 1;
        public string Passwort = ""; public PdfCompare? Vergleich; public PwLauf? Lauf;
    }
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProgramDocument, PwStand> _pwStand = [];
    PwStand PwSt(ProgramDocument d) => _pwStand.GetValue(d, _ => new());
    /// <summary>Passwort für „Passwort“ am offenen Dokument – nur im Speicher, nie im Dokument oder Protokoll.</summary>
    public string PwPassword { get => ProgramActive(PwKey) is { } d ? PwSt(d).Passwort : ""; set { if (ProgramActive(PwKey) is { } d) PwSt(d).Passwort = value; } }
    public PdfCompare? PwLastCompare => ProgramActive(PwKey) is { } d ? PwSt(d).Vergleich : null;
    public IReadOnlyCollection<int> PwSelection => ProgramActive(PwKey) is { } d ? PwGewaehlt(d) : [];

    static JsonObject PwNew(string tool) => new()
    {
        ["tool"] = tool, ["files"] = new JsonArray(), ["pages"] = new JsonArray(), ["results"] = new JsonArray(), ["boxes"] = new JsonArray(),
        ["ranges"] = "1-z", ["splitMode"] = "bereiche", ["every"] = "1", ["level"] = "mittel", ["wmText"] = "VERTRAULICH", ["wmOpacity"] = "18", ["wmPages"] = "",
        ["stampText"] = "GEPRÜFT", ["stampPos"] = "oben-rechts", ["stampDate"] = true, ["numFormat"] = "Seite {n} von {N}", ["numPos"] = "unten-mitte", ["numStart"] = "1",
        ["numSkipFirst"] = false, ["metaMode"] = "setzen", ["pwMode"] = "setzen", ["imgSize"] = "a4", ["redactPage"] = 0,
    };

    private void InitPdfWerkstatt() => RegisterProgram(FachTabs, new ProgramSpec(PwKey, PwStudio, "PDF-Werkstatt")
    {
        Sentence = "Stapel-Arbeit an PDFs: zusammenfügen, teilen, ordnen, verkleinern, stempeln, schwärzen und vergleichen – jede Aktion ergibt eine neue Datei.",
        Folder = "PDF-Werkstatt",
        FillHeight = true, BandAnteil = 0.14,
        GroupLevels = new() { ["Dateien"] = 0, ["Seiten"] = 0, ["Ergebnis"] = 0 },
        Templates =
        [
            new("zusammenfuegen", "PDFs zusammenfügen", "Mehrere Dateien zu einer", () => PwNew("zusammenfuegen")),
            new("teilen", "PDF teilen", "Nach Bereichen oder alle n Seiten", () => PwNew("teilen")),
            new("ordnen", "Seiten ordnen", "Verschieben, drehen, löschen", () => PwNew("ordnen")),
            new("komprimieren", "PDF verkleinern", "Für E-Mail und Upload", () => PwNew("komprimieren")),
            new("bilder", "Bilder zu PDF", "Fotos und Scans als PDF", () => PwNew("bilder")),
            new("schwaerzen", "Schwärzen", "Stellen wirklich entfernen", () => PwNew("schwaerzen")),
            new("vergleichen", "Zwei PDFs vergleichen", "Was hat sich geändert?", () => PwNew("vergleichen")),
        ],
        Ribbon =
        [
            ("Dateien", [
                new ProgramCmd("pw-add", "Dateien hinzufügen …", d => _ = PwPick(d), Primary: true, Tip: "PDFs (bei „Bilder zu PDF“ auch PNG und JPG) zur Liste hinzufügen."),
                new ProgramCmd("pw-run", "Ausführen", d => PwStart(d), Primary: true, Tip: "Das gewählte Werkzeug auf die Liste anwenden – das Ergebnis ist eine neue Datei."),
                new ProgramCmd("pw-clear", "Liste leeren", d => PwSetFiles(d, [], "Liste leeren")),
            ]),
            ("Seiten", [
                new ProgramCmd("pw-rot-left", "⟲ Drehen", d => PwRotate(d, -90), Tip: "Gewählte Seiten nach links drehen"),
                new ProgramCmd("pw-rot-right", "⟳ Drehen", d => PwRotate(d, 90), Tip: "Gewählte Seiten nach rechts drehen"),
                new ProgramCmd("pw-del", "Seiten löschen", d => PwDeletePages(d)),
                new ProgramCmd("pw-earlier", "Nach vorn", d => PwMove(d, -1)),
                new ProgramCmd("pw-later", "Nach hinten", d => PwMove(d, 1)),
                new ProgramCmd("pw-reset", "Alle Seiten zurück", d => PwResetPages(d), Level: 1),
            ]),
            ("Ergebnis", [
                new ProgramCmd("pw-folder", "Ergebnis-Ordner öffnen", d => { var dir = PwOutDir(); var last = d.List("results").OfType<JsonObject>().LastOrDefault()?["file"].AsText(); if (last is not null && PwErgebnisDa(last)) RevealInFolder(last); else Launch(dir); }),
                new ProgramCmd("pw-results-clear", "Ergebnisliste leeren", d => d.Set("results", new JsonArray(), "Ergebnisliste leeren"), Level: 1),
            ]),
        ],
        Exports =
        [
            new("pdf", "Ergebnis als PDF", ".pdf", (d, f) => PwRunTo(d, f)) { WriteAsync = PwExportAsync },
            new("vergleich", "Vergleich als Text (.txt)", ".txt", (d, f) => { foreach (var x in PwFiles(d)) PfadPruefen(x); return PwVergleichTo(f, PwVergleichen(PwFiles(d), default)); }) { WriteAsync = PwVergleichAsync },
        ],
        // T-0774 (Q1): die KI arbeitet mit denselben Fachaktionen wie die Knöpfe – „Seiten 1–3 heraus“ ergibt eine neue PDF im offenen Programm, ein Rückgängig-Schritt
        KiActions = [PwKiPages, PwKiRun], KiCheck = PwKiCheck,
        KiHint = "Eine neue PDF entsteht nur mit „pdf.seiten_heraus“ (Seiten wie „1-3“ oder „2,5-z“) oder „pdf.ausfuehren“ (Werkzeug auf die Dateiliste anwenden); "
               + "„dokument.setzen“ ändert nur Einstellungen wie Wasserzeichen-Text oder Stempel und erzeugt keine Datei. Die Originale bleiben immer unverändert.",
        Tools = [.. PwTools.Select(t => new ProgramTool("pw-tool-" + t.Id, t.Icon, t.Name, t.What, d => PwSetTool(d, t.Id), () => ProgramActive(PwKey)?.Text("tool") == t.Id))],
        // T-0702 (V-02): leere Liste – erst Dateien holen
        FirstStepStreifen = true, FirstStep = new("Dateien hinzufügen …", "Wähl die PDFs (oder Bilder) oder zieh sie aus dem Explorer hierher – die Originale bleiben unverändert, jedes Ergebnis wird eine neue Datei.",
            d => _ = PwPick(d), d => PwFiles(d).Count == 0 && d.List("results").Count == 0),
        Workspace = PwWorkspace,
        Status = d => { var files = PwFiles(d); var pages = d.List("pages").Count; return $"{PwToolName(d)} · {files.Count} Datei(en)" + (pages > 0 ? $" · {pages} Seiten" : "") + $" · {d.List("results").Count} Ergebnis(se)"; },
        Help = "PDFs in das Fenster ziehen oder „Dateien hinzufügen“, Werkzeug wählen, einstellen, dann „Ausführen“. Alles landet als neue Datei unter „Ergebnisse“ – die Originale bleiben unverändert. "
             + "Seiten anklicken (Strg für mehrere, Umschalt für einen Bereich), dann drehen, löschen oder an eine andere Stelle ziehen. Gedrehte, gelöschte und umgestellte Seiten gelten für jedes Werkzeug außer „Vergleichen“. "
             + "Tasten im Seitenraster: Pfeile bewegen, Leertaste wählt, Entf löscht, Strg+A wählt alle.",
    }, "pdf-werkstatt", "pdf zusammenfügen", "pdf teilen", "pdf komprimieren", "pdf verkleinern", "schwärzen", "wasserzeichen", "seitenzahlen", "pdf vergleichen", "bilder zu pdf", "pdf24", "pdfsam", "metadaten");

    // ---------- T-0774: Fachaktionen für die KI ----------

    /// <summary>„Seiten herausziehen“: Bereich aus jeder PDF der Liste als neue Datei (Werkzeug „Teilen“ mit genau einem Bereich).</summary>
    ProgramKiAction PwKiPages => new(new AssistAction("pdf.seiten_heraus", "Seiten als neue PDF herausziehen", ["seiten", "heraus", "herausziehen", "herausnehmen", "extrahieren", "auszug", "neue", "pdf"],
        [new AssistParam("seiten", "Seiten", Words: ["seiten", "seite"])]),
        (d, a) =>
        {
            var spec = PwPageSpec(a.GetValueOrDefault("seiten") ?? "");
            var pdfs = PwFiles(d).Where(f => !PwIsImage(f)).ToList();
            if (pdfs.Count == 0) throw new InvalidOperationException("Es ist noch keine PDF in der Liste – erst „Dateien hinzufügen …“.");
            foreach (var f in pdfs) { PfadPruefen(f); if (!File.Exists(f)) throw new FileNotFoundException("Datei nicht gefunden: " + Path.GetFileName(f)); PdfTools.ParsePages(spec, PdfView.PageCount(f)); } // prüft schon in der Vorschau
            d.Edit("Seiten herausziehen", x => { x["tool"] = "teilen"; x["splitMode"] = "bereiche"; x["ranges"] = spec; });
        },
        PwKiProduce);

    /// <summary>„Werkzeug ausführen“: das gewählte (oder genannte) Werkzeug auf die Liste – wie der Knopf „Ausführen“.</summary>
    ProgramKiAction PwKiRun => new(new AssistAction("pdf.ausfuehren", "Werkzeug ausführen (neue Datei)", ["ausfuehren", "anwenden", "zusammenfuegen", "komprimieren", "verkleinern", "wasserzeichen", "stempel", "seitenzahlen", "metadaten", "vergleichen", "bilder"],
        [new AssistParam("werkzeug", "Werkzeug", AssistKind.Choice, [.. PwTools.Select(t => t.Id)], Required: false)]),
        (d, a) =>
        {
            if (a.GetValueOrDefault("werkzeug") is { Length: > 0 } t && PwTools.Any(x => x.Id == t)) d.Edit("Werkzeug: " + PwTools.First(x => x.Id == t).Name, x => x["tool"] = t);
            if (PwFiles(d).Count == 0) throw new InvalidOperationException("Es ist noch keine Datei in der Liste – erst „Dateien hinzufügen …“.");
            PwKiAllowed(d);
        },
        PwKiProduce);

    /// <summary>T-0774 (Gegenprüfung 2): KI-Pläne führen keine Passwort-Werkzeuge aus (weder schützen noch entsperren) – geprüft am Stand, der wirklich läuft.</summary>
    static void PwKiAllowed(ProgramDocument d)
    {
        if (d.Text("tool") == "passwort") throw new InvalidOperationException("Passwörter setzt oder entfernt nur die Person selbst (Werkzeug „Passwort“) – die KI führt das nicht aus.");
    }

    /// <summary>Erzeugen bei „Ja, behalten“: dieselbe Prüfung noch einmal am echten Dokument, dann dieselbe Funktion wie der Knopf „Ausführen“.</summary>
    List<string> PwKiProduce(ProgramDocument d, Action<string> created) { PwKiAllowed(d); return PwRun(d, created); }

    /// <summary>Füllwörter rund um eine Seitenangabe („Seiten 1 bis 3 als neue PDF heraus“) – alles andere ist eine unbekannte Angabe und wird gemeldet.</summary>
    static readonly HashSet<string> PwSpecFill = ["seite", "seiten", "s", "und", "als", "neue", "neuen", "pdf", "datei", "heraus", "herausziehen", "herausnehmen", "raus", "aus", "der", "die", "das", "dem", "den", "von",
        "nur", "bitte", "zieh", "ziehe", "nimm", "nehmen", "extrahieren", "mach", "mache", "daraus", "eine", "einer", "ein"];

    /// <summary>Seitenangabe aus KI oder Alltagssprache: „1–3“, „1 bis 3“, „Seite 2 und 5“, „3 bis Ende“, „3-“ → „1-3“, „2,5“, „3-z“.
    /// Wirft, wenn keine Seite darin steht oder ein Teil keine Seitenangabe ist (nichts wird still verworfen).</summary>
    public static string PwPageSpec(string raw)
    {
        var t = raw.ToLowerInvariant().Replace('–', '-').Replace('—', '-');
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\b(?:zum\s+|bis\s+zum\s+|bis\s+)?(?:ende|schluss|letzten?\s+seite|letzte)\b", m => m.Value.StartsWith("bis") || m.Value.StartsWith("zum") ? "-z" : "z");
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\s*\bbis\b\s*", "-");
        t = System.Text.RegularExpressions.Regex.Replace(t, @"\s*-\s*", "-").Replace("--", "-");
        t = System.Text.RegularExpressions.Regex.Replace(t, @"(\d)-(?=$|[\s,;]|und\b)", "$1-z"); // „3-“ = bis zum Ende
        var parts = new List<string>(); var unknown = new List<string>();
        foreach (var tok in System.Text.RegularExpressions.Regex.Split(t, @"[\s,;:.]+").Where(x => x.Length > 0))
        {
            if (System.Text.RegularExpressions.Regex.IsMatch(tok, @"^(\d{1,6}|z)(-(\d{1,6}|z))?$")) parts.Add(tok);
            else if (!PwSpecFill.Contains(tok)) unknown.Add(tok);
        }
        if (unknown.Count > 0) throw new ArgumentException($"Diese Seitenangabe verstehe ich nicht: „{string.Join(" ", unknown)}“. Beispiel: „1-3“, „2,5“ oder „3 bis Ende“.");
        if (parts.Count == 0) throw new ArgumentException("Welche Seiten? Zum Beispiel „1-3“ oder „2,5-z“.");
        return string.Join(",", parts);
    }

    // ---------- Modell ----------

    static List<string> PwFiles(ProgramDocument d) => [.. d.List("files").Select(n => n.AsText()).OfType<string>()];
    static string PwToolName(ProgramDocument d) => PwTools.FirstOrDefault(t => t.Id == d.Text("tool")).Name ?? "Zusammenfügen";
    static bool PwIsImage(string f) => PwInfo.IstBild(f);
    string PwOutDir() => PwNewDir(Path.Combine(WorkFolder("PDF-Werkstatt"), "Ergebnisse"));
    /// <summary>Ordner anlegen; legt ihn dieser Lauf neu an, bekommt <paramref name="created"/> Bescheid (leer gebliebene Ordner werden bei einem Fehler wieder entfernt).</summary>
    static string PwNewDir(string d, Action<string>? created = null) { var isNew = !Directory.Exists(d); Directory.CreateDirectory(d); if (isNew) created?.Invoke(d); return d; }

    void PwSetTool(ProgramDocument d, string id)
    {
        if (d.Text("tool") == id) return;
        d.Set("tool", id, "Werkzeug: " + PwTools.First(t => t.Id == id).Name);
        _progMsg[PwKey] = PwTools.First(t => t.Id == id).What;
    }

    // ---------- Dateien ----------

    readonly Dictionary<string, PwInfo> _pwInfo = new(StringComparer.OrdinalIgnoreCase); readonly HashSet<string> _pwLiest = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>So lange wartet die Oberfläche höchstens, bevor eine Arbeit sichtbar im Hintergrund weiterläuft (kurze Arbeit ist ohne Flackern sofort fertig).</summary>
    public TimeSpan PwGeduld { get; set; } = PwGeduldStandard;
    public static TimeSpan PwGeduldStandard { get; set; } = TimeSpan.FromMilliseconds(120);

    /// <summary>Angaben zur Datei; noch unbekannt (oder Datei geändert): null, sie werden im Hintergrund gelesen und danach wird neu gezeichnet.</summary>
    PwInfo? PwInfoVon(string f)
    {
        if (!PfadFrei(f)) return new("netz", PfadGrund(f));
        try
        {
            var i = new FileInfo(f); if (!i.Exists) return new("fehlt", "Datei nicht gefunden – verschoben oder gelöscht?");
            if (_pwInfo.TryGetValue(f, out var da) && da.Stand == i.LastWriteTimeUtc.Ticks && da.Laenge == i.Length) return da;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return new("abgelehnt", "Nicht lesbar"); }
        if (_pwLiest.Add(f)) _ = Task.Run(() => { var neu = PwInfo.Lesen(f); _ui.Post(() => { _pwLiest.Remove(f); _pwInfo[f] = neu; PwNeu(); }); });
        return null;
    }

    readonly Dictionary<(string, long), PdfBestand?> _pwBestand = []; readonly HashSet<(string, long)> _pwBestandLiest = [];
    /// <summary>T-0829e2 (B3): Was beim Ausführen nicht erhalten bleibt oder trotz fehlender Seiten bleibt – als Satz vor dem Knopf „Ausführen“. Gelesen wird im Hintergrund, eine Datei nach der anderen.</summary>
    string PwVorherSatz(ProgramDocument d)
    {
        var files = PwFiles(d); var verlust = new List<string>(); var anlagen = new List<string>(); var fehlt = new List<(string, long)>(); var nurErste = d.Text("tool") == "schwaerzen";
        for (var i = 0; i < files.Count; i++)
        {
            if (PwIsImage(files[i])) continue;
            if (PwInfoVon(files[i]) is { Zustand: "ok" } info && PwEingriff(d, i, info.Seiten) is { } e)
            {
                var k = (files[i], info.Stand);
                if (!_pwBestand.TryGetValue(k, out var b)) { if (_pwBestandLiest.Add(k)) fehlt.Add(k); }
                else if (b is not null) { foreach (var v in b.Verlust(e)) if (!verlust.Contains(v)) verlust.Add(v); if (b.AnlagenHinweis(e) is { } h && !anlagen.Contains(h)) anlagen.Add(h); }
            }
            if (nurErste) break;
        }
        if (fehlt.Count > 0) _ = Task.Run(() =>
        {
            var neu = new List<((string, long) K, PdfBestand? B)>();
            foreach (var k in fehlt) { PdfBestand? b = null; try { b = PdfBestand.Lesen(k.Item1); } catch (Exception x) when (x is not OutOfMemoryException) { } neu.Add((k, b)); } // unlesbar: das meldet die Dateiliste bzw. der Lauf
            _ui.Post(() => { foreach (var (k, b) in neu) { _pwBestand[k] = b; _pwBestandLiest.Remove(k); } if (_pwDoc is { } o && CurrentView == PwKey && ProgramActive(PwKey) == o) PwVerlustZeigen(o); });
        });
        return PwVerlustSatz("Das geht dabei verloren", verlust, anlagen);
    }

    void PwPruefeArt(IEnumerable<string> add)
    {
        foreach (var f in add)
        {
            PfadPruefen(f); if (!File.Exists(f)) throw new ArgumentException("Datei nicht gefunden: " + Path.GetFileName(f));
            if (!Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase) && !PwIsImage(f)) throw new ArgumentException($"„{Path.GetFileName(f)}“ ist keine PDF und kein Bild (PNG, JPG).");
        }
    }

    /// <summary>Dateien hinzufügen und dabei warten (Übergabe aus anderen Programmen, Tests). Unbekannte Arten werden abgelehnt.</summary>
    public void PwAddFiles(ProgramDocument d, IEnumerable<string> add)
    {
        var l = add.ToList(); PwPruefeArt(l); PwAufnehmen(d, [.. l.Select(f => (Path.GetFullPath(f), PwInfo.Lesen(f)))]);
    }

    /// <summary>Dateien über die Oberfläche hinzufügen: gelesen wird im Hintergrund. Schließt die Person das Dokument vorher, geschieht nichts mehr.</summary>
    void PwHinzu(ProgramDocument d, IReadOnlyList<string> add)
    {
        PwPruefeArt(add);
        PwArbeit(d, "Dateien werden gelesen", (ct, stand) =>
        {
            var l = new List<(string, PwInfo)>();
            foreach (var f in add) { ct.ThrowIfCancellationRequested(); stand($"Datei {l.Count + 1} von {add.Count} wird gelesen"); l.Add((Path.GetFullPath(f), PwInfo.Lesen(f))); }
            return () => PwAufnehmen(d, l);
        });
    }

    void PwAufnehmen(ProgramDocument d, List<(string Datei, PwInfo Info)> neu)
    {
        foreach (var (f, i) in neu) _pwInfo[f] = i;
        var weg = neu.Where(x => x.Info.Zustand is "abgelehnt" or "fehlt").ToList(); var rein = neu.Except(weg).ToList();
        static string Namen(IEnumerable<(string Datei, PwInfo Info)> l) { var n = l.Select(x => $"„{Path.GetFileName(x.Datei)}“").ToList(); return string.Join(", ", n.Take(3)) + (n.Count > 3 ? $" und {n.Count - 3} weitere" : ""); }
        if (rein.Count == 0) throw new InvalidOperationException(weg.Count == 1 ? $"„{Path.GetFileName(weg[0].Datei)}“ wurde nicht hinzugefügt: {weg[0].Info.Text}" : $"{weg.Count} Dateien wurden nicht hinzugefügt ({Namen(weg)}): {weg[0].Info.Text}");
        var alt = PwFiles(d); PwDateien(d, [.. alt, .. rein.Select(x => x.Datei)], [.. Enumerable.Range(0, alt.Count)], false, "Dateien hinzufügen");
        var m = $"{rein.Count} {(rein.Count == 1 ? "Datei" : "Dateien")} hinzugefügt – jetzt „Ausführen“.";
        if (weg.Count > 0) m += $" {weg.Count} übersprungen ({Namen(weg)}): {weg[0].Info.Text}";
        if (rein.Where(x => x.Info.Zustand == "geschuetzt").ToList() is { Count: > 0 } g) m += $" Mit Passwort geschützt: {Namen(g)} – erst mit „Passwort“ entsperren.";
        if (rein.Where(x => x.Info.Zustand == "kaputt").ToList() is { Count: > 0 } k) m += $" Nicht lesbar (beschädigt): {Namen(k)}.";
        _progMsg[PwKey] = m; _core.Audit.Append(Principal.LocalOwner.Name, "pdfw.add", $"{rein.Count} Dateien");
    }

    /// <summary>Dateiliste ersetzen (Übergabe aus dem Großprojekt): alle Seiten aller PDFs von vorn.</summary>
    void PwSetFiles(ProgramDocument d, List<string> files, string label) => PwDateien(d, files, [.. PwFiles(d).Select(_ => -1)], false, label);

    /// <summary>Wie <see cref="PwSetFiles"/>; noch unbekannte oder geänderte Dateien werden vorher im Hintergrund gelesen, nie im Oberflächenfaden.</summary>
    void PwSetFilesGelesen(ProgramDocument d, List<string> files, string label, string? meldung)
    {
        foreach (var f in files) PfadPruefen(f);
        void Setzen() { PwSetFiles(d, files, label); if (meldung is not null) _progMsg[PwKey] = meldung; }
        var fehlt = files.Where(f => !PwIsImage(f) && !(_pwInfo.TryGetValue(f, out var da) && File.Exists(f) && da.Stand == File.GetLastWriteTimeUtc(f).Ticks && da.Laenge == new FileInfo(f).Length)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (fehlt.Count == 0) { Setzen(); return; }
        PwArbeit(d, "Dateien werden gelesen", (ct, _) =>
        {
            var l = new List<(string F, PwInfo I)>(); foreach (var f in fehlt) { ct.ThrowIfCancellationRequested(); l.Add((f, PwInfo.Lesen(f))); }
            return () => { foreach (var (f, i) in l) _pwInfo[f] = i; Setzen(); };
        });
    }

    /// <summary>Neue Dateiliste. <paramref name="neu"/>[alter Index] = neuer Index oder −1; Drehungen, Löschungen und die Folge der bleibenden Dateien gehen nicht verloren, neue Dateien kommen hinten dran.</summary>
    void PwDateien(ProgramDocument d, List<string> files, IReadOnlyList<int> neu, bool gruppieren, string label)
    {
        var erste = PwFiles(d).FirstOrDefault(f => !PwIsImage(f)); var st = PwSt(d); var gewaehlt = PwSelKeys(d).ToList();
        var pages = PdfRaster.DateienNeu(PwPages(d), neu, gruppieren); var da = neu.ToHashSet();
        for (var i = 0; i < files.Count; i++)
        {
            if (da.Contains(i) || PwIsImage(files[i])) continue;
            PfadPruefen(files[i]); if (!_pwInfo.TryGetValue(files[i], out var info)) _pwInfo[files[i]] = info = PwInfo.Lesen(files[i]); // gelesen wird vorher (PwHinzu, PwSetFilesGelesen); hier nur noch der Notfall
            if (pages.Count + info.Seiten > PdfRaster.MaxSeiten) throw new InvalidOperationException($"Das wären mehr als {PdfRaster.MaxSeiten:#,##0} Seiten in einer Liste – bitte in mehreren Durchgängen arbeiten.");
            for (var p = 0; p < info.Seiten; p++) pages.Add(new(i, p, 0));
        }
        var bleibt = files.FirstOrDefault(f => !PwIsImage(f)) == erste; // Schwärz-Balken gehören zur ersten PDF
        d.Edit(label, x => { x["files"] = new JsonArray([.. files.Select(f => (JsonNode)f)]); x["pages"] = PdfRaster.Json(pages); if (!bleibt) { x["boxes"] = new JsonArray(); x["redactPage"] = 0; } });
        st.Sel.Clear(); foreach (var (f, p) in gewaehlt) if (f < neu.Count && neu[f] >= 0) st.Sel.Add((neu[f], p));
        st.SelDateien = string.Join('|', files); st.Vergleich = null; st.Zeigt = st.Zeigt is { } z && z.F < neu.Count && neu[z.F] >= 0 ? (neu[z.F], z.P) : null; st.Anker = null;
    }

    async Task PwPick(ProgramDocument d)
    {
        var img = d.Text("tool") == "bilder";
        var req = new PickRequest("pw-add", false, true, img ? ["png", "jpg", "jpeg"] : ["pdf"]);
        string[]? got;
        if (PickOverride is { } fake) got = await fake(req);
        else got = (await PickOpenFiles(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = img ? "Bilder wählen" : "PDF-Dateien wählen", AllowMultiple = true,
            FileTypeFilter = [img ? new Avalonia.Platform.Storage.FilePickerFileType("Bilder") { Patterns = ["*.png", "*.jpg", "*.jpeg"] } : new Avalonia.Platform.Storage.FilePickerFileType("PDF") { Patterns = ["*.pdf"] }] }))
            .Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        if (got is { Length: > 0 }) { PfadErlauben(got); if (ProgramDocs(PwKey).Contains(d)) ProgramRun(PwKey, () => PwHinzu(d, got)); }
    }

    public void PwMoveFile(ProgramDocument d, int index, int by) => PwDateiNach(d, index, index + by);
    void PwDateiNach(ProgramDocument d, int von, int nach)
    {
        var l = PwFiles(d); if (von < 0 || von >= l.Count || nach < 0 || nach >= l.Count || von == nach) return;
        var folge = Enumerable.Range(0, l.Count).ToList(); folge.RemoveAt(von); folge.Insert(nach, von);
        var neu = new int[l.Count]; for (var i = 0; i < folge.Count; i++) neu[folge[i]] = i;
        PwDateien(d, [.. folge.Select(i => l[i])], neu, true, "Reihenfolge der Dateien");
    }
    void PwDateiWeg(ProgramDocument d, int index) => PwDateien(d, [.. PwFiles(d).Where((_, k) => k != index)], [.. PwFiles(d).Select((_, k) => k == index ? -1 : k > index ? k - 1 : k)], false, "Datei entfernen");

    // ---------- Seiten ----------

    static List<RasterSeite> PwPages(ProgramDocument d) => PdfRaster.Lesen(d.Data["pages"], d.List("files").Count);
    static void PwSavePages(ProgramDocument d, IEnumerable<RasterSeite> pages, string label) => d.Edit(label, x => x["pages"] = PdfRaster.Json(pages));

    HashSet<(int F, int P)> PwSelKeys(ProgramDocument d)
    {
        var st = PwSt(d); var jetzt = string.Join('|', PwFiles(d)); if (st.SelDateien != jetzt) { st.Sel.Clear(); st.SelDateien = jetzt; } return st.Sel; // andere Dateiliste (z. B. nach Rückgängig): nichts bleibt gewählt
    }
    /// <summary>Stellen der gewählten Seiten im Raster, aufsteigend.</summary>
    List<int> PwGewaehlt(ProgramDocument d) { var k = PwSelKeys(d); if (k.Count == 0) return []; var l = PwPages(d); return [.. Enumerable.Range(0, l.Count).Where(i => k.Contains((l[i].Datei, l[i].Seite)))]; }
    void PwWaehle(ProgramDocument d, IEnumerable<int> stellen) { var k = PwSelKeys(d); var l = PwPages(d); var neu = stellen.ToList(); k.Clear(); foreach (var i in neu) if (i >= 0 && i < l.Count) k.Add((l[i].Datei, l[i].Seite)); }
    public void PwSelect(params int[] pages) { if (ProgramActive(PwKey) is { } d) PwWaehle(d, pages); }
    List<int> PwNeedSel(ProgramDocument d) { var s = PwGewaehlt(d); return s.Count > 0 ? s : throw new InvalidOperationException("Bitte zuerst Seiten in der Übersicht anklicken."); }

    public void PwRotate(ProgramDocument d, int deg) { var s = PwNeedSel(d).ToHashSet(); PwSavePages(d, PwPages(d).Select((p, i) => s.Contains(i) ? p with { Dreh = PdfRaster.Viertel(p.Dreh + deg) } : p), "Seiten drehen"); }
    public void PwDeletePages(ProgramDocument d)
    {
        var s = PwNeedSel(d).ToHashSet(); var rest = PwPages(d).Where((_, i) => !s.Contains(i)).ToList();
        if (rest.Count == 0) throw new InvalidOperationException("Es muss mindestens eine Seite übrig bleiben.");
        var st = PwSt(d); var z = Math.Min(s.Min(), rest.Count - 1); PwSavePages(d, rest, "Seiten löschen"); st.Sel.Clear(); st.Zeigt = (rest[z].Datei, rest[z].Seite);
        _progMsg[PwKey] = (s.Count == 1 ? "Seite" : $"{s.Count} Seiten") + " aus der Liste genommen – die Originaldatei bleibt, Strg+Z holt sie zurück.";
    }
    public void PwMove(ProgramDocument d, int by)
    {
        var sel = PwNeedSel(d); var l = PwPages(d);
        if (by < 0 && sel[0] == 0 || by > 0 && sel[^1] == l.Count - 1) return;
        var weg = sel.ToHashSet(); var moving = sel.Select(i => l[i]).ToList(); var rest = l.Where((_, i) => !weg.Contains(i)).ToList();
        var at = Math.Clamp(sel[0] + by, 0, rest.Count); rest.InsertRange(at, moving);
        PwSavePages(d, rest, by < 0 ? "Nach vorn" : "Nach hinten");
    }
    void PwResetPages(ProgramDocument d) => PwSetFilesGelesen(d, PwFiles(d), "Alle Seiten zurück", "Alle Seiten stehen wieder ungedreht in der ursprünglichen Reihenfolge.");

    /// <summary>T-0705: Seite <paramref name="from"/> an die Stelle von Seite <paramref name="to"/> ziehen (wie in PDF24/PDFsam). Ist die gezogene Seite gewählt,
    /// wandern alle gewählten Seiten gemeinsam. Nach hinten gezogen landet sie hinter dem Ziel, nach vorn davor. Rückgängig machbar.</summary>
    public void PwMoveTo(ProgramDocument d, int from, int to)
    {
        var l = PwPages(d); if (from < 0 || from >= l.Count || to < 0 || to >= l.Count || from == to) return;
        var sel = PwGewaehlt(d); var moving = sel.Contains(from) ? sel : [from]; var (folge, at) = PdfRaster.Verschieben(l.Count, moving, from, to); if (at < 0) return;
        PwSavePages(d, folge.Select(i => l[i]), moving.Count > 1 ? $"{moving.Count} Seiten verschieben" : "Seite verschieben"); PwWaehle(d, Enumerable.Range(at, moving.Count));
        _progMsg[PwKey] = (moving.Count > 1 ? $"{moving.Count} Seiten" : "Seite") + $" jetzt an Stelle {at + 1} – „Ausführen“ speichert die neue Reihenfolge als neue Datei.";
    }

    /// <summary>Schwärz-Balken auf einer Seite der ersten PDF (Punkte von links/oben).</summary>
    public void PwAddBox(ProgramDocument d, int page, double x, double y, double w, double h)
    {
        if (w < 2 || h < 2) return;
        d.Edit("Balken setzen", j => { if (j["boxes"] is not JsonArray a) j["boxes"] = a = []; a.Add(new JsonObject { ["p"] = page, ["x"] = Math.Round(x, 1), ["y"] = Math.Round(y, 1), ["w"] = Math.Round(w, 1), ["h"] = Math.Round(h, 1) }); });
        _progMsg[PwKey] = $"{d.List("boxes").Count} Balken gesetzt – „Ausführen“ entfernt den Inhalt darunter.";
    }
    /// <summary>T-0829e2 (B4): Dateipfade trägt nur die Person ein – die KI darf vorhandene umordnen oder aus der Liste nehmen. Ergebnisse kommen nur aus einem echten Lauf.</summary>
    string? PwKiCheck(JsonObject vorher, JsonObject nachher)
    {
        static List<string> L(JsonObject o, string k) => o[k] is JsonArray a ? [.. a.Select(x => (x is JsonObject j ? j["file"] : x).AsText() ?? "")] : [];
        return PfadKiCheck(L(vorher, "files"), L(nachher, "files")) ?? PfadKiCheck(L(vorher, "results"), L(nachher, "results"));
    }
    static List<RedactBox> PwBoxes(ProgramDocument d) => [.. d.List("boxes").OfType<JsonObject>().Select(o => new RedactBox((int)ProgramDocument.ToNumber(o["p"]), ProgramDocument.ToNumber(o["x"]), ProgramDocument.ToNumber(o["y"]), ProgramDocument.ToNumber(o["w"]), ProgramDocument.ToNumber(o["h"])))];

    // ---------- Ausführen ----------

    static int PwInt(ProgramDocument d, string key, int def, int min, int max) =>
        int.TryParse(d.Text(key).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, min, max) : d.Data[key] is JsonValue jv && jv.TryGetValue<double>(out var dv) ? Math.Clamp((int)dv, min, max) : def;
    static bool PwBool(ProgramDocument d, string key) => d.Data[key].AsBool();

    void PwResult(ProgramDocument d, IEnumerable<(string File, string Note)> items)
    {
        var list = items.ToList();
        d.Edit("Ergebnis", x => { if (x["results"] is not JsonArray a) x["results"] = a = []; foreach (var (f, n) in list) { _pfadTrendo.Add(f); a.Add(new JsonObject { ["file"] = f, ["note"] = n, ["tool"] = x["tool"]?.DeepClone() }); } });
    }

    static string Kb(long b) => PwInfo.Groesse(b);

    /// <summary>Eine laufende Arbeit. Sie gehört genau einem Dokument; beim Schließen wird sie abgebrochen und meldet nichts mehr.</summary>
    sealed class PwLauf(string was) { public string Was => was; public string Stand = was; public readonly CancellationTokenSource Cts = new(); }
    /// <summary>Für Tests: nach jeder fertigen Ergebnisdatei (im Hintergrundfaden) – so lässt sich „mitten im Lauf“ ohne Zeitannahmen herstellen.</summary>
    internal Action<string>? PwNachDatei { get; set; }
    readonly List<PwLauf> _pwLaeufe = []; internal static readonly SemaphoreSlim PwNacheinander = new(1, 1);

    /// <summary>Läuft am offenen Dokument gerade etwas im Hintergrund?</summary>
    public bool PwArbeitet => ProgramActive(PwKey) is { } d && PwSt(d).Lauf is not null;

    PwLauf PwBeginn(ProgramDocument d, string was)
    {
        var st = PwSt(d); if (st.Lauf is { } da) throw new InvalidOperationException($"{da.Was} noch. Warte kurz oder brich es ab.");
        var l = new PwLauf(was); st.Lauf = l; _pwLaeufe.Add(l); return l;
    }
    void PwEnde(ProgramDocument d, PwLauf l) { _pwLaeufe.Remove(l); var st = PwSt(d); if (st.Lauf == l) st.Lauf = null; }

    /// <summary>Arbeit im Hintergrund, fest an <paramref name="d"/> gebunden. <paramref name="tun"/> läuft ohne Oberfläche und liefert, was danach im Oberflächenfaden zu übernehmen ist.
    /// Ist sie schon nach <see cref="PwGeduld"/> fertig, wird sofort übernommen (Fehler gehen dann an <see cref="ProgramRun"/>).</summary>
    void PwArbeit(ProgramDocument d, string was, Func<CancellationToken, Action<string>, Action> tun)
    {
        var l = PwBeginn(d, was); var ct = l.Cts.Token;
        var arbeit = Task.Run(async () =>
        {
            // Hält eine kaputte Datei einen früheren (auch abgebrochenen) Lauf fest, wartet niemand endlos dahinter
            while (!await PwNacheinander.WaitAsync(500, ct).ConfigureAwait(false)) if (PdfView.Haengt) throw new PdfBesetztException(PdfView.HaengtText);
            try { return tun(ct, t => { l.Stand = t; _ui.Post(() => { if (_pwStandText is { } b && b.Tag == l) b.Text = t + " …"; }); }); } finally { PwNacheinander.Release(); }
        }, CancellationToken.None);
        bool fertig; try { fertig = arbeit.Wait(PwGeduld); } catch (AggregateException) { fertig = true; }
        if (fertig) { PwEnde(d, l); arbeit.GetAwaiter().GetResult()(); return; }
        _ = arbeit.ContinueWith(_ => _ui.Post(Spaet), TaskScheduler.Default);

        void Spaet()
        {
            PwEnde(d, l);
            if (l.Cts.IsCancellationRequested || _ddZu || !ProgramDocs(PwKey).Contains(d)) { _ = arbeit.Exception; return; } // abgebrochen oder Dokument zu: nichts übernehmen, nichts melden
            var offen = ProgramActive(PwKey) == d; var vorher = _progMsg.GetValueOrDefault(PwKey);
            try { arbeit.GetAwaiter().GetResult()(); if (offen) _progErr.Remove(PwKey); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { var fe = FriendlyError.From(ex); _progMsg[PwKey] = fe.Sentence; if (offen) _progErr[PwKey] = (fe, null); }
            if (offen && CurrentView == PwKey) { PwNeu(); return; }
            // anderes Dokument oder andere Seite offen: als Hinweis mit dem Namen des Dokuments, nie als Meldung im falschen Reiter
            Toast($"PDF-Werkstatt, „{d.Title}“: {_progMsg.GetValueOrDefault(PwKey)}");
            if (!offen) { if (vorher is null) _progMsg.Remove(PwKey); else _progMsg[PwKey] = vorher; }
        }
    }
    /// <summary>Abbrechen: wirkt sofort; was gerade noch gerechnet wird, wird verworfen.</summary>
    void PwAbbrechen(ProgramDocument d)
    {
        if (PwSt(d).Lauf is not { } l) return; l.Cts.Cancel(); PwEnde(d, l); _progMsg[PwKey] = $"Abgebrochen: {l.Was}. Es wurde nichts gespeichert.";
    }
    /// <summary>Dokument wird geschlossen: seine Arbeit endet.</summary>
    void PwDokumentZu(ProgramDocument d) { if (_pwStand.TryGetValue(d, out var st) && st.Lauf is { } l) { l.Cts.Cancel(); PwEnde(d, l); } }
    void PwAllesZu() { foreach (var l in _pwLaeufe) l.Cts.Cancel(); _pwLaeufe.Clear(); }

    /// <summary>Was ein Lauf braucht, abgelesen im Oberflächenfaden: Änderungen danach gelten erst für den nächsten Lauf.</summary>
    sealed record PwAuftrag(ProgramDocument D, string Passwort, string Ziel, Action<string>? Created);
    sealed record PwErgebnis(List<(string File, string Note)> Dateien, PdfCompare? Vergleich, string Hinweis);
    PwAuftrag PwNeuerAuftrag(ProgramDocument d, Action<string>? created)
    {
        foreach (var f in PwFiles(d)) PfadPruefen(f); // vor dem ersten Zugriff
        return new(new ProgramDocument(PwStudio, d.Title, (JsonObject)d.Data.DeepClone()), PwSt(d).Passwort, Path.Combine(WorkFolder("PDF-Werkstatt"), "Ergebnisse"), created);
    }
    /// <summary>Gibt es die Ergebnisdatei noch? Pfade außerhalb des eigenen Ordners werden vorher geprüft (die Liste steht im Dokument).</summary>
    bool PwErgebnisDa(string f)
    {
        try { f = Path.GetFullPath(f); return (PfadFrei(f) || f.StartsWith(Path.GetFullPath(WorkFolder("PDF-Werkstatt")) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) && File.Exists(f); } catch (Exception e) when (e is ArgumentException or NotSupportedException or IOException) { return false; }
    }

    /// <summary>„Ausführen“ in der Oberfläche: im Hintergrund, mit Abbrechen. Im Vorschau-Lauf des Assistenten ohne Hintergrund.</summary>
    void PwStart(ProgramDocument d)
    {
        if (AssistQuiet > 0) { PwRun(d); return; }
        PwVorab(d); var a = PwNeuerAuftrag(d, null); var name = PwToolName(d);
        PwArbeit(d, $"„{name}“ läuft", (ct, stand) => { var e = PwArbeiten(a, ct, stand); return () => PwUebernehmen(d, e); });
    }

    /// <summary>Werkzeug auf die Liste anwenden und warten. Ergebnis: neue Dateien (auch im Dokument unter „results“).</summary>
    public List<string> PwRun(ProgramDocument d, Action<string>? created = null)
    {
        PwVorab(d); var e = PwArbeiten(PwNeuerAuftrag(d, created), default, _ => { }); PwUebernehmen(d, e); return [.. e.Dateien.Select(o => o.File)];
    }

    void PwUebernehmen(ProgramDocument d, PwErgebnis e)
    {
        PwResult(d, e.Dateien); if (e.Vergleich is { } v) PwSt(d).Vergleich = v;
        _progMsg[PwKey] = (e.Dateien.Count == 1 ? $"Fertig: {Path.GetFileName(e.Dateien[0].File)} – {SatzEnde(e.Dateien[0].Note)}" : $"Fertig: {e.Dateien.Count} neue Dateien unter „Ergebnisse“. Die Originale sind unverändert.") + e.Hinweis;
        NotifyFileResult(_progMsg[PwKey]);
    }

    static string SatzEnde(string t) => t.TrimEnd() is var s && s.Length > 0 && s[^1] is '.' or '!' or '?' ? s : s + ".";

    /// <summary>Wie das Werkzeug in eine PDF der Liste eingreift (für den Hinweis davor und danach); null = diese PDF wird nicht verändert.</summary>
    static PdfEingriff? PwEingriff(ProgramDocument d, int datei, int seiten)
    {
        var tool = d.Text("tool", "zusammenfuegen"); if (tool is "bilder" or "vergleichen") return null;
        var pages = PwPages(d); var eigene = pages.Where(p => p.Datei == datei).ToList(); if (pages.Count > 0 && eigene.Count == 0) return null;
        var gleich = pages.Count == 0 || PdfRaster.Unveraendert(eigene, seiten); var alle = pages.Count == 0 || eigene.Select(p => p.Seite).Distinct().Count() >= seiten;
        var folge = pages.Count == 0 || eigene.Select(p => p.Seite).SequenceEqual(Enumerable.Range(0, seiten));
        return tool switch
        {
            "zusammenfuegen" => new(true, alle, false), "ordnen" => new(true, alle, folge && pages.All(p => p.Datei == datei)), "schwaerzen" => new(true, alle, folge, Schwaerzen: true),
            "teilen" => d.Text("splitMode") == "alle" ? new(true, alle && PwInt(d, "every", 1, 1, 10000) >= seiten, folge) : new(true, alle && d.Text("ranges", "1-z").Trim() is "1-z", folge),
            _ => new(!gleich, alle, folge, Metadaten: tool == "metadaten"),
        };
    }
    static string PwVerlustSatz(string anfang, IReadOnlyCollection<string> verlust, IReadOnlyCollection<string> anlagen) => string.Join(" ", new[] { verlust.Count > 0 ? $"{anfang}: {string.Join("; ", verlust)}." : "" }.Concat(anlagen).Where(x => x.Length > 0));

    /// <summary>Fehlt etwas Offensichtliches, sofort sagen – ohne erst zu rechnen.</summary>
    void PwVorab(ProgramDocument d)
    {
        var tool = d.Text("tool", "zusammenfuegen"); var files = PwFiles(d); var pdfs = files.Count(f => !PwIsImage(f));
        if (tool == "bilder") { if (pdfs == files.Count) throw new InvalidOperationException("Bitte erst Bilder (PNG oder JPG) hinzufügen."); return; }
        if (pdfs == 0) throw new InvalidOperationException("Bitte erst PDF-Dateien hinzufügen.");
        if (tool == "zusammenfuegen" && pdfs < 2) throw new InvalidOperationException("Zum Zusammenfügen bitte mindestens zwei PDFs hinzufügen.");
        if (tool == "vergleichen" && pdfs < 2) throw new InvalidOperationException("Zum Vergleichen bitte zwei PDFs hinzufügen (A zuerst, dann B).");
        if (tool == "passwort" && string.IsNullOrEmpty(PwSt(d).Passwort)) throw new InvalidOperationException("Bitte bei den Einstellungen ein Passwort eingeben.");
        if (tool == "schwaerzen" && PwBoxes(d).Count == 0) throw new InvalidOperationException("Bitte zuerst Bereiche zum Schwärzen markieren: mit der Maus einen Rahmen über die Stelle ziehen.");
    }

    /// <summary>Die eigentliche Arbeit – ohne Oberfläche, in jedem Faden. Jede Datei entsteht erst in einem eigenen Zwischenordner und erscheint dann fertig unter „Ergebnisse“ (nie halb, nie über eine vorhandene).
    /// Bei Abbruch oder Fehler verschwinden die Dateien dieses Laufs wieder; räumt ein KI-Lauf selbst auf (<c>Created</c>), bleiben sie dafür liegen.</summary>
    PwErgebnis PwArbeiten(PwAuftrag a, CancellationToken ct, Action<string> stand)
    {
        var d = a.D; var tool = d.Text("tool", "zusammenfuegen"); var files = PwFiles(d); var pages = PwPages(d); var pdfs = Enumerable.Range(0, files.Count).Where(i => !PwIsImage(files[i])).ToList();
        var outs = new List<(string File, string Note)>(); PdfCompare? vergleich = null; var leer = 0; List<string> verlust = [], anlagen = []; var arbeit = Directory.CreateTempSubdirectory("trendo-pdfw-").FullName; var aktuell = "";
        string Stamm(int i) => Path.GetFileNameWithoutExtension(files[i]);
        string Neu(string stem, string suffix, string ext) => Path.Combine(arbeit, DevStudio.SafeName(stem) + suffix + ext);
        void Fertig(string datei, string note, string unter)
        {
            ct.ThrowIfCancellationRequested(); var dir = PwNewDir(a.Ziel, a.Created); if (unter.Length > 0) dir = PwNewDir(Path.Combine(dir, unter), a.Created);
            using var z = AtomicFile.Zwischen(Path.Combine(dir, Path.GetFileName(datei))); File.Copy(datei, z.Path);
            for (var versuch = 0; ; versuch++)
            {
                var ziel = PdfTools.Free(Path.Combine(dir, Path.GetFileName(datei))); a.Created?.Invoke(ziel);
                try { File.Move(z.Path, ziel); outs.Add((ziel, note)); File.Delete(datei); PwNachDatei?.Invoke(ziel); return; } catch (IOException) when (versuch < 5 && File.Exists(ziel) && File.Exists(z.Path)) { } // Name inzwischen vergeben: nächster
            }
        }
        // Eingabe eines Werkzeugs: die Originaldatei oder – wenn im Raster gedreht, gelöscht oder umgestellt – eine Zwischendatei mit genau diesen Seiten. null: alle Seiten gelöscht.
        string? Quelle(int i, string? statt = null)
        {
            var f = statt ?? files[i]; if (pages.Count == 0) return f;
            var eigene = pages.Where(p => p.Datei == i).ToList(); var info = PwInfo.Lesen(files[i]); if (info.Zustand != "ok") return f; // das Werkzeug meldet selbst, was fehlt („Passwort“ braucht die geschützte Datei)
            if (eigene.Count == 0) return null; if (PdfRaster.Unveraendert(eigene, info.Seiten)) return f;
            var q = Path.Combine(Directory.CreateDirectory(Path.Combine(arbeit, $"ein-{i}")).FullName, Stamm(i) + ".pdf"); PdfTools.Rearrange([.. eigene.Select(p => new PageOp(f, p.Seite, p.Dreh))], q, verlust: verlust); return q;
        }
        // was die Werkzeuge selbst nicht melden: Unterschrift und PDF/A bei Änderungen an Ort und Stelle, weiter enthaltene Anlagen
        void Merken(int i, bool geaendert = true)
        {
            if (PwInfo.Lesen(files[i]) is not { Zustand: "ok" } info || PwEingriff(d, i, info.Seiten) is not { } e) return;
            var b = PdfBestand.Lesen(files[i]); if (geaendert && !e.Neu) foreach (var v in b.Verlust(e)) if (!verlust.Contains(v)) verlust.Add(v); if (b.AnlagenHinweis(e) is { } h && !anlagen.Contains(h)) anlagen.Add(h);
        }
        // Werkzeuge über mehrere Dateien: jede muss lesbar sein, sonst fehlten still Seiten
        void AlleLesbar() { foreach (var i in pdfs) if (PwInfo.Lesen(files[i]) is { Zustand: not "ok" } x) throw new InvalidOperationException($"„{Path.GetFileName(files[i])}“ geht nicht: {x.Text}." + (x.Zustand == "geschuetzt" ? " Erst mit „Passwort“ entsperren oder aus der Liste nehmen." : " Bitte aus der Liste nehmen.")); }
        try
        {
            switch (tool)
            {
                case "zusammenfuegen" or "ordnen":
                    {
                        AlleLesbar(); ct.ThrowIfCancellationRequested(); var zus = tool == "zusammenfuegen"; var o = Neu(Stamm(pdfs[0]), zus ? "-zusammengefuegt" : "-geordnet", ".pdf");
                        if (!zus && pages.Count == 0) throw new InvalidOperationException("In der Übersicht steht keine Seite.");
                        var n = pages.Count == 0 ? PdfTools.Merge([.. pdfs.Select(i => files[i])], o, _core.Audit, verlust) : PdfTools.Rearrange([.. pages.Select(p => new PageOp(files[p.Datei], p.Seite, p.Dreh))], o, audit: _core.Audit, verlust: verlust); foreach (var i in pdfs) Merken(i);
                        Fertig(o, zus ? $"{(pages.Count == 0 ? pdfs.Count : pages.Select(p => p.Datei).Distinct().Count())} Dateien, {n} Seiten" : $"{n} Seiten in neuer Reihenfolge", "");
                    }
                    break;
                case "bilder":
                    { var images = files.Where(PwIsImage).ToList(); var o = Neu(Path.GetFileNameWithoutExtension(images[0]), "-bilder", ".pdf"); foreach (var b in images) PdfRaster.Pruefen(b); var n = PdfTools.ImagesToPdf(images, o, d.Text("imgSize", "a4"), audit: _core.Audit); Fertig(o, $"{n} Seiten aus Bildern", ""); }
                    break;
                case "schwaerzen":
                    {
                        var i = pdfs[0]; var src = files[i]; aktuell = src; var o = Neu(Stamm(i), "-geschwaerzt", ".pdf"); PdfRaster.Pruefen(src);
                        var n = PdfTools.Redact(src, o, PwBoxes(d), (vorlage, page, dpi) => { ct.ThrowIfCancellationRequested(); stand($"Seite {page + 1} wird geschwärzt"); using var bmp = PdfView.RenderSk(vorlage, page, dpi); using var data = bmp.Encode(SKEncodedImageFormat.Png, 100); return data.ToArray(); }, 150, audit: _core.Audit, verlust: verlust);
                        var q = Quelle(i, o) ?? throw new InvalidOperationException("Alle Seiten dieser PDF sind aus der Liste genommen."); if (q != o) { File.Delete(o); File.Move(q, o); }
                        Fertig(o, $"{n} Seite(n) geschwärzt – dort ist der Inhalt jetzt nur noch Bild, der Text darunter ist entfernt (im Ergebnis nachgeprüft). Derselbe Text auf anderen Seiten bleibt stehen. Formularfelder sind nicht mehr ausfüllbar, Lesezeichen und Anlagen sind entfernt.", "");
                    }
                    break;
                case "vergleichen":
                    {
                        stand("Text wird verglichen"); var (c, na, nb) = PwVergleichen(files, ct); vergleich = c; var o = Neu(Path.GetFileNameWithoutExtension(na), "-vergleich", ".txt");
                        File.WriteAllText(o, PdfTools.CompareText(c, na, nb)); Fertig(o, c.Identical ? "Der Text ist gleich." : $"{c.Removed} Zeilen nur in A, {c.Added} nur in B", "");
                    }
                    break;
                default:
                    foreach (var i in pdfs)
                    {
                        ct.ThrowIfCancellationRequested(); aktuell = files[i]; if (pdfs.Count > 1) stand($"Datei {pdfs.IndexOf(i) + 1} von {pdfs.Count}");
                        PdfRaster.Pruefen(files[i]); if (Quelle(i) is not { } f) { leer++; continue; }
                        var gleich = PwOne(d, a.Passwort, tool, f, Stamm(i), arbeit, Neu, Fertig, verlust, ct); Merken(i, !gleich);
                    }
                    if (outs.Count == 0) throw new InvalidOperationException("Alle Seiten sind aus der Liste genommen – es gibt nichts zu tun.");
                    break;
            }
            var satz = PwVerlustSatz("Nicht übernommen", verlust, anlagen);
            return new(outs, vergleich, (satz.Length > 0 ? " " + satz : "") + (leer > 0 ? $" {leer} Datei(en) übersprungen, weil alle ihre Seiten gelöscht sind." : ""));
        }
        catch (Exception e)
        {
            if (a.Created is null) foreach (var (f, _) in outs) try { File.Delete(f); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } // nur die eben selbst angelegten
            // T-0829e2 (W5): was nicht schon ein eigener Satz ist, kommt vom Lesen der Datei – nie als allgemeiner Programmfehler weiterreichen
            var eigen = e is PdfNichtLesbarException or OperationCanceledException or OutOfMemoryException or IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or ArgumentException;
            var lesen = !eigen || e is PdfSharp.Pdf.IO.PdfReaderException or PDFtoImage.Exceptions.PdfException || e is not PdfNichtLesbarException && e.InnerException is PdfSharp.Pdf.IO.PdfReaderException;
            if (!lesen) throw;
            var name = aktuell.Length > 0 ? $"„{Path.GetFileName(aktuell)}“" : "Diese PDF";
            if (e.Message.Contains("password", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException(tool == "passwort" && d.Text("pwMode") == "entfernen" ? $"{name}: Das Passwort stimmt nicht – bitte noch einmal eingeben." : $"{name} ist mit Passwort geschützt – erst mit „Passwort“ entsperren.", e);
            throw new InvalidDataException($"{name} lässt sich nicht lesen – ist sie beschädigt?", e);
        }
        finally { DdWeg(arbeit); }
    }

    /// <summary>Ein Werkzeug, das je Datei läuft. <paramref name="f"/> ist die Eingabe, <paramref name="stem"/> der Name der Originaldatei.</summary>
    /// <returns>true: die Datei ließ sich nicht verkleinern und blieb, wie sie war.</returns>
    bool PwOne(ProgramDocument d, string passwort, string tool, string f, string stem, string arbeit, Func<string, string, string, string> neu, Action<string, string, string> fertig, List<string> verlust, CancellationToken ct)
    {
        var gleich = false;
        switch (tool)
        {
            case "teilen":
                var dir = Directory.CreateDirectory(Path.Combine(arbeit, "teile-" + Guid.NewGuid().ToString("N")[..6])).FullName;
                var parts = d.Text("splitMode") == "alle" ? PdfTools.Split(f, dir, PwInt(d, "every", 1, 1, 10000), _core.Audit, _ => ct.ThrowIfCancellationRequested(), verlust) : PdfTools.SplitRanges(f, dir, d.Text("ranges", "1-z"), _core.Audit, _ => ct.ThrowIfCancellationRequested(), verlust);
                foreach (var p in parts) fertig(p, $"Teil von {stem}.pdf", DevStudio.SafeName(stem) + "-teile");
                break;
            case "komprimieren":
                {
                    var o = neu(stem, "-klein", ".pdf"); var lv = CompressLevel.Get(d.Text("level", "mittel"));
                    var r = PdfTools.Compress(f, o, lv, PwJpeg, PwJpegDecode, _core.Audit); gleich = r.KeptOriginal;
                    fertig(o, r.KeptOriginal ? r.Note : $"{Kb(r.Before)} → {Kb(r.After)} ({r.Saved:P0} kleiner) · {r.Note}", "");
                }
                break;
            case "wasserzeichen":
                { var o = neu(stem, "-wasserzeichen", ".pdf"); PdfTools.Watermark(f, o, d.Text("wmText", "VERTRAULICH"), PwInt(d, "wmOpacity", 18, 3, 100) / 100.0, spec: d.Text("wmPages").Trim().Length > 0 ? d.Text("wmPages") : null, audit: _core.Audit); fertig(o, "Wasserzeichen „" + d.Text("wmText") + "“", ""); }
                break;
            case "stempel":
                { var o = neu(stem, "-stempel", ".pdf"); PdfTools.Stamp(f, o, d.Text("stampText", "GEPRÜFT"), d.Text("stampPos", "oben-rechts"), withDate: PwBool(d, "stampDate"), spec: "1", audit: _core.Audit); fertig(o, "Stempel auf Seite 1", ""); }
                break;
            case "seitenzahlen":
                { var o = neu(stem, "-seitenzahlen", ".pdf"); var n = PdfTools.PageNumbers(f, o, d.Text("numFormat", "Seite {n} von {N}"), d.Text("numPos", "unten-mitte"), PwInt(d, "numStart", 1, 0, 100000), PwBool(d, "numSkipFirst"), audit: _core.Audit); fertig(o, $"{n} Seiten nummeriert", ""); }
                break;
            case "metadaten":
                {
                    var o = neu(stem, d.Text("metaMode") == "entfernen" ? "-ohne-metadaten" : "-metadaten", ".pdf");
                    if (d.Text("metaMode") == "entfernen") { PdfTools.RemoveMeta(f, o, _core.Audit); fertig(o, "Alle Metadaten entfernt", ""); }
                    else
                    {
                        var vals = new Dictionary<string, string>();
                        foreach (var (k, _) in PdfTools.MetaNames.Where(m => m.Key is "Title" or "Author" or "Subject" or "Keywords")) if (d.Data["meta" + k] is not null) vals[k] = d.Text("meta" + k);
                        PdfTools.WriteMeta(f, o, vals, _core.Audit); fertig(o, "Metadaten gesetzt", "");
                    }
                }
                break;
            case "passwort":
                if (d.Text("pwMode") == "entfernen") { var o = neu(stem, "-entsperrt", ".pdf"); PdfTools.Decrypt(f, o, passwort, _core.Audit); fertig(o, "Passwortschutz entfernt", ""); }
                else { var o = neu(stem, "-geschuetzt", ".pdf"); PdfTools.Encrypt(f, o, passwort, audit: _core.Audit); fertig(o, "Mit Passwort geschützt (AES-256)", ""); }
                break;
            default: throw new InvalidOperationException("Unbekanntes Werkzeug.");
        }
        return gleich;
    }

    /// <summary>Export „Ergebnis als PDF“ (Claude, Export-Wächter): Werkzeug ausführen und das (eine) Ergebnis an den gewählten Ort kopieren.</summary>
    string PwRunTo(ProgramDocument d, string target) => PwKopie(PwRun(d), target);
    /// <summary>Derselbe Export über den Knopf: gerechnet wird im Hintergrund, am Dokument sichtbar und abbrechbar.</summary>
    async Task<string> PwExportAsync(ProgramDocument d, string target)
    {
        PwVorab(d); var a = PwNeuerAuftrag(d, null); var l = PwBeginn(d, "Export läuft");
        try
        {
            var t = Task.Run(() => PwArbeiten(a, l.Cts.Token, _ => { }), CancellationToken.None); bool fertig; try { fertig = t.Wait(PwGeduld); } catch (AggregateException) { fertig = true; }
            if (!fertig) PwNeu(); var e = await t; l.Cts.Token.ThrowIfCancellationRequested(); PwUebernehmen(d, e); return PwKopie([.. e.Dateien.Select(o => o.File)], target);
        }
        finally { PwEnde(d, l); }
    }
    static string PwKopie(List<string> alle, string target)
    {
        var outs = alle.Where(f => f.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)).ToList();
        if (outs.Count != 1) throw new InvalidOperationException(outs.Count == 0 ? "Dieses Werkzeug ergibt keine PDF." : "Dieses Werkzeug ergibt mehrere Dateien – sie liegen unter „Ergebnisse“.");
        using var z = AtomicFile.Zwischen(target); File.Copy(outs[0], z.Path); SafeFile.Move(z.Path, target); return target;
    }

    /// <summary>Text der ersten zwei PDFs vergleichen – immer die Originaldateien, ohne Änderungen im Raster.</summary>
    static (PdfCompare Result, string A, string B) PwVergleichen(List<string> files, CancellationToken ct)
    {
        var pdfs = files.Where(f => !PwIsImage(f)).ToList();
        if (pdfs.Count < 2) throw new InvalidOperationException("Zum Vergleichen bitte zwei PDFs hinzufügen (A zuerst, dann B).");
        foreach (var f in pdfs.Take(2)) if (PwInfo.Lesen(f) is { Zustand: not "ok" } x) throw new InvalidOperationException($"„{Path.GetFileName(f)}“ geht nicht: {x.Text}.");
        return (PdfTools.Compare(PdfView.Texts(pdfs[0], PdfRaster.MaxSeiten, ct), PdfView.Texts(pdfs[1], PdfRaster.MaxSeiten, ct)), Path.GetFileName(pdfs[0]), Path.GetFileName(pdfs[1]));
    }
    static string PwVergleichTo(string f, (PdfCompare Result, string A, string B) c) { AtomicFile.WriteAllText(f, PdfTools.CompareText(c.Result, c.A, c.B)); return f; }
    async Task<string> PwVergleichAsync(ProgramDocument d, string f) { var l = PwFiles(d); foreach (var x in l) PfadPruefen(x); return PwVergleichTo(f, await Task.Run(() => PwVergleichen(l, default))); }

    /// <summary>JPEG kodieren mit SkiaSharp (für „Komprimieren“).</summary>
    static byte[]? PwJpeg(byte[] px, int w, int h, int c, int q)
    {
        try
        {
            var rgba = c == 1 ? px : new byte[w * h * 4];
            if (c == 3) for (int i = 0, k = 0; i < w * h; i++, k += 3) { rgba[i * 4] = px[k]; rgba[i * 4 + 1] = px[k + 1]; rgba[i * 4 + 2] = px[k + 2]; rgba[i * 4 + 3] = 255; }
            using var bmp = new SKBitmap(new SKImageInfo(w, h, c == 1 ? SKColorType.Gray8 : SKColorType.Rgba8888, SKAlphaType.Opaque));
            if (bmp.RowBytes != w * (c == 1 ? 1 : 4)) return null;
            Marshal.Copy(rgba, 0, bmp.GetPixels(), rgba.Length);
            using var data = bmp.Encode(SKEncodedImageFormat.Jpeg, q);
            return data?.ToArray();
        }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return null; }
    }

    /// <summary>JPEG lesen mit SkiaSharp – Pixel als RGB (3) oder Grau (1).</summary>
    static (byte[] Pixels, int Width, int Height, int Channels)? PwJpegDecode(byte[] jpeg)
    {
        using var bmp = SKBitmap.Decode(jpeg);
        if (bmp is null) return null;
        if (bmp.ColorType == SKColorType.Gray8) { var g = new byte[bmp.Width * bmp.Height]; for (var y = 0; y < bmp.Height; y++) Marshal.Copy(bmp.GetPixels() + y * bmp.RowBytes, g, y * bmp.Width, bmp.Width); return (g, bmp.Width, bmp.Height, 1); }
        using var rgba = bmp.Copy(SKColorType.Rgba8888);
        if (rgba is null) return null;
        var all = new byte[rgba.RowBytes * rgba.Height]; Marshal.Copy(rgba.GetPixels(), all, 0, all.Length);
        var rgb = new byte[rgba.Width * rgba.Height * 3];
        for (var y = 0; y < rgba.Height; y++) for (var x = 0; x < rgba.Width; x++) { var s = y * rgba.RowBytes + x * 4; var t = (y * rgba.Width + x) * 3; rgb[t] = all[s]; rgb[t + 1] = all[s + 1]; rgb[t + 2] = all[s + 2]; }
        return (rgb, rgba.Width, rgba.Height, 3);
    }
}
