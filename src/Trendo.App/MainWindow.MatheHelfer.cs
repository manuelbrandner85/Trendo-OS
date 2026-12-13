using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0781 STUDIO-MATH-01 „Mathe-Helfer“: Rechenblatt wie ein CAS-Arbeitsblatt (Vorbild in der Bedienung: Eingabezeile mit Aufgabenart, Ergebnis,
/// aufklappbarer Lösungsweg, Probe, Funktionsgraph). Gerechnet wird ausschließlich im eigenen Kern <see cref="MatheKern"/>; die KI übersetzt höchstens eine
/// Textaufgabe in eine Rechnung („mathe.rechnung“) – das Ergebnis rechnet der Kern.</summary>
public partial class MainWindow
{
    public const string MatheKey = "mathe-helfer-programm", MatheStudio = "STUDIO-MATH-01";
    /// <summary>Gewählte Rechnung je Dokument (nur Ansicht, kein Rückgängig-Schritt).</summary>
    readonly Dictionary<string, int> _mhSel = [];
    /// <summary>Getippte, noch nicht gerechnete Eingabe je Dokument.</summary>
    readonly Dictionary<string, string> _mhTyped = [];
    readonly Dictionary<string, bool> _mhTastenOffen = []; // T-0784 fix3: Zeichenbereich offen/zu je Dokument
    readonly Dictionary<string, (Loesung? L, string? Fehler)> _mhCache = [];

    static readonly (string Id, string Label, string Beispiel)[] MhArten =
    [
        ("auto", "Automatisch", "x² − 5x + 6 = 0"), ("gleichung", "Gleichung", "3x + 7 = 22"), ("system", "Gleichungssystem", "2x + 3y = 12; x − y = 1"),
        ("vereinfachen", "Vereinfachen", "4x²y + 3xy² − x²y"), ("ausmultiplizieren", "Ausmultiplizieren", "(x + 3)²"), ("faktorisieren", "Faktorisieren", "x² + x − 6"),
        ("bruch", "Bruchrechnen", "3/4 + 5/6"), ("ableiten", "Ableiten", "x²·sin(x)"), ("integrieren", "Integrieren", "x·e^x"), ("matrix", "Matrix", "[1 2; 3 4] * [2; 1]"), ("statistik", "Statistik", "4; 7; 7; 9; 13"),
    ];

    static JsonObject MhEintrag(string art, string eingabe, string variable = "", string von = "", string bis = "", string quelle = "") =>
        new() { ["art"] = art, ["eingabe"] = eingabe, ["variable"] = variable, ["von"] = von, ["bis"] = bis, ["quelle"] = quelle };

    static JsonObject MhDoc(string title, params JsonObject[] r) => new() { ["title"] = title, ["art"] = "auto", ["eingabe"] = "", ["rechnungen"] = new JsonArray([.. r]), ["graphVon"] = "-10", ["graphBis"] = "10" };

    private void InitMatheHelfer() => RegisterProgram(FachTabs, new ProgramSpec(MatheKey, MatheStudio, "Mathe-Helfer")
    {
        Sentence = "Funktionen zeichnen und untersuchen, Aufgaben mit Lösungsweg Schritt für Schritt rechnen – exakt mit Brüchen und mit Probe.",
        Folder = "Mathe",
        FillHeight = true, BandAnteil = 0.14, // T-0829c: Graphfläche in voller Höhe, Algebra-Liste links, Rechenweg rechts
        Templates =
        [
            new("leer", "Leeres Rechenblatt", "Funktion zeichnen oder Aufgabe rechnen", () => MhDoc("")),
            new("graph", "Beispiel: Funktionen und Graph", "Parabel mit Schieberegler, Gerade, Punkt auf der Kurve", MhGraphDoc),
            new("gleichungen", "Beispiel: Gleichungen", "Linear, quadratisch und ein Gleichungssystem", () => MhDoc("Gleichungen üben",
                MhEintrag("gleichung", "3x + 7 = 22"), MhEintrag("gleichung", "x^2 - 5x + 6 = 0"), MhEintrag("system", "2x + 3y = 12; x - y = 1"))),
            new("analysis", "Beispiel: Ableiten und Integrieren", "Produktregel, Kettenregel, Stammfunktion und Fläche", () => MhDoc("Analysis",
                MhEintrag("ableiten", "x^2 * sin(x)"), MhEintrag("ableiten", "e^(2x) + ln(x)"), MhEintrag("integrieren", "3x^2 + 2x"), MhEintrag("integrieren", "x^2", "", "0", "3"))),
            new("brueche", "Beispiel: Bruchrechnen", "Hauptnenner, Kürzen, Kehrwert", () => MhDoc("Brüche",
                MhEintrag("bruch", "3/4 + 5/6"), MhEintrag("bruch", "4/9 * 3/8"), MhEintrag("bruch", "(3/4) : (9/10)"))),
        ],
        Ribbon =
        [
            ("Rechnen", [
                new ProgramCmd("mh-run-rechnen", "Rechnen", d => MhRechnen(d), Primary: true, Tip: "Rechnet die Aufgabe aus der Eingabezeile mit Lösungsweg und Probe (Enter)."),
                new ProgramCmd("mh-zeichnen", "Zeichnen", d => MhZeichnen(d), Tip: "Zeichnet die Funktion, den Punkt oder beide Seiten der Gleichung aus der Eingabezeile.") { NoKi = true },
                new ProgramCmd("mh-beispiel", "Beispiel einsetzen", d => MhBeispiel(d), Tip: "Setzt ein Beispiel für die gewählte Aufgabenart in die Eingabezeile.") { NoKi = true },
            ]),
            ("Bearbeiten", [
                new ProgramCmd("mh-loeschen", "Rechnung löschen", d => MhLoeschen(d, MhAuswahl(d)), Tip: "Entfernt die gewählte Rechnung (Entf). Rückgängig holt sie zurück.") { NoKi = true },
                new ProgramCmd("mh-kopie", "Rechnung kopieren", d => MhKopie(d, MhAuswahl(d)), Tip: "Legt eine Kopie der gewählten Rechnung an.") { NoKi = true },
                new ProgramCmd("mh-hoch", "Nach oben", d => MhVerschieben(d, MhAuswahl(d), -1), Level: 1) { NoKi = true },
                new ProgramCmd("mh-runter", "Nach unten", d => MhVerschieben(d, MhAuswahl(d), 1), Level: 1) { NoKi = true },
            ]),
            ("Datei", [
                new ProgramCmd("mh-import", "Aufgabenblatt öffnen …", d => _ = MhImportPick(d), Tip: "Liest Aufgaben aus einer Text-, Markdown- oder CSV-Datei (eine Aufgabe je Zeile, optional „gleichung: 3x + 7 = 22“). Du kannst die Datei auch auf das Rechenblatt ziehen."),
                new ProgramCmd("mh-foto", "Foto einlesen …", d => _ = MhFotoPick(d), Tip: "Liest gedruckte Aufgaben aus einem Foto oder Scan. Du prüfst jede Zeile, bevor gerechnet wird.") { NoKi = true },
                new ProgramCmd("mh-bild", "Graph als Bild speichern", d => MhBildSpeichern(d), Tip: "Speichert die Graphfläche mit dem sichtbaren Ausschnitt als PNG im Ordner „Mathe“.") { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("pdf", "Lösungswege als PDF", ".pdf", (d, f) => { Rechenblatt.Pdf(f, MhTitel(d), MhBlatt(d)); return f; }),
            new("tex", "LaTeX (.tex)", ".tex", (d, f) => { AtomicFile.WriteAllText(f, Rechenblatt.Latex(MhTitel(d), MhBlatt(d))); return f; }),
            new("md", "Markdown (.md)", ".md", (d, f) => { AtomicFile.WriteAllText(f, Rechenblatt.Markdown(MhTitel(d), MhBlatt(d))); return f; }),
        ],
        SimpleExports = 1,
        KiActions = [MhKiRechnung],
        KiLocked = ["rechnungen", "objekte"], // Ergebnisse stehen nie im Dokument – die KI kann keine Rechnung „von Hand“ eintragen, nur über „mathe.rechnung“
        KiHint = "Für jede Rechnung nimmst du genau EINEN Schritt „mathe.rechnung“ (keine Menübefehle). Eine Textaufgabe übersetzt du mit „mathe.rechnung“ in eine Rechnung: „art“ (auto, gleichung, system, vereinfachen, ausmultiplizieren, faktorisieren, bruch, ableiten, integrieren) "
               + "und „eingabe“ in der Schreibweise des Rechenblatts, z. B. „3x + 7 = 22“, „2x + 3y = 12; x - y = 1“, „3/4 + 5/6“ oder „x^2 * sin(x)“; bei bestimmten Integralen dazu „von“ und „bis“. "
               + "Gib NUR die Aufgabe an, nie das Ergebnis: Lösen, Rechnen und die Probe übernimmt der Rechenkern des Programms. Eine Gleichung wie „x = 5“ ist schon ein Ergebnis und wird abgelehnt. "
               + "Beispiel für „Ein Rechteck ist 3 cm länger als breit und hat 40 cm² Fläche“: {\"steps\":[{\"action\":\"mathe.rechnung\",\"args\":{\"art\":\"gleichung\",\"eingabe\":\"x*(x+3) = 40\"}}]}",
        Workspace = MhWorkspace,
        Status = d => { var n = d.List("rechnungen").Count; var ob = d.List("objekte").Count; if (n == 0) return ob == 0 ? "Noch keine Rechnung" : $"{ob} Objekt(e) auf der Graphfläche"; var l = Enumerable.Range(0, n).Select(i => MhLoesungOderSpaeter(d, i)).ToList(); var offen = l.Count(x => x is null); var ohne = l.Count(x => x?.L is { OhneWert: true }); var fehl = l.Count(x => x is { } v && (v.L is { ProbeOk: false, OhneWert: false } || v.Fehler is not null)); return (ob > 0 ? $"{ob} Objekt(e) · " : "") + $"{n} Rechnung(en) · " + (offen > 0 ? $"{offen} rechnet noch" : fehl == 0 ? ohne > 0 ? $"{ohne} ohne Zahlenwert" : "alle Proben bestanden" : $"{fehl} ohne bestandene Probe"); },
        Help = "Alles beginnt in der Eingabezeile. Enter zeichnet Festlegungen wie f(x) = x² − 4, a = 2, A = (1; 2), Kreis(A; 3) oder Strecke(A; B) und rechnet alles andere: 3x + 7 = 22, 3/4 + 5/6, [1 2; 3 4]^-1. "
             + "Auf der Graphfläche verschiebst du den Ausschnitt durch Ziehen, das Mausrad zoomt zum Mauszeiger (mit Umschalt nur waagerecht, mit Strg nur senkrecht). Punkte lassen sich ziehen. Klick auf eine Kurve zeigt Nullstellen, Extrema, Polstellen und Schnittpunkte. "
             + "Tastatur auf der Graphfläche: Pfeile verschieben, + und − zoomen, Pos1 zurück zum Start, Entf löscht das gewählte Objekt. "
             + "Rechts stehen Ergebnis, Lösungsweg und Probe der gewählten Rechnung. Mehrere Gleichungen mit „;“ trennen. Gerechnet wird exakt mit Brüchen; Näherungen sind mit ≈ gekennzeichnet, Winkel im Bogenmaß.",
    }, "mathe", "mathematik", "rechnen", "gleichung", "gleichungssystem", "lösungsweg", "term", "vereinfachen", "faktorisieren", "ausmultiplizieren", "bruch", "brüche", "ableitung", "ableiten", "integral", "integrieren", "cas", "hausaufgaben", "graph", "funktion", "funktionsgraph", "zeichnen", "geometrie", "matrix", "statistik", "nullstelle");

    static JsonObject MhGraphDoc()
    {
        var d = MhDoc("Funktionen und Graph"); d["graphVon"] = "-8"; d["graphBis"] = "8";
        d["objekte"] = new JsonArray(MhObjektJson(new GraphObjekt("a", "regler", "0,5") { Min = -3, Max = 3 }, 0), MhObjektJson(new GraphObjekt("f", "funktion", "a*x^2 - 2"), 0),
            MhObjektJson(new GraphObjekt("g", "funktion", "x + 1"), 1), MhObjektJson(new GraphObjekt("A", "punkt", "(1; f(1))"), 2));
        return d;
    }

    /// <summary>Feld einer Rechnung oder eines Eintrags; bei beschädigten Einträgen leer.</summary>
    static string MhFeld(JsonNode? r, string feld) => r is JsonObject o ? Js(o[feld]) : "";

    static string MhTitel(ProgramDocument d) => d.Text("title") is { Length: > 0 } t ? t : "Rechenblatt";

    public int MhAuswahl(ProgramDocument d) { var n = d.List("rechnungen").Count; return n == 0 ? -1 : Math.Clamp(_mhSel.GetValueOrDefault(d.Id, n - 1), 0, n - 1); }
    public void MhWaehle(ProgramDocument d, int i) { _mhSel[d.Id] = i; _mhObj.Remove(d.Id); Show(MatheKey); }

    static MatheAuftrag MhAuftrag(JsonNode? r) => new(MatheKern.ArtVonId.GetValueOrDefault(Js(r?["art"]), MatheArt.Automatisch), Js(r?["eingabe"]),
        Js(r?["variable"]) is { Length: > 0 } v ? v : null, Js(r?["von"]) is { Length: > 0 } a ? a : null, Js(r?["bis"]) is { Length: > 0 } b ? b : null);

    /// <summary>Lösung der i-ten Rechnung – immer frisch aus dem Kern (zwischengespeichert nach Eingabe), nie aus dem Dokument.</summary>
    public (Loesung? L, string? Fehler) MhLoesung(ProgramDocument d, int i)
    {
        var r = d.List("rechnungen")[i];
        if (Defekt(r)) return (null, EintragDefekt); var key = r!.ToJsonString();
        if (_mhCache.TryGetValue(key, out var c)) return c;
        return MhMerken(key, MhRechneSicher(MhAuftrag(r)));
    }

    (Loesung? L, string? Fehler) MhMerken(string key, (Loesung? L, string? Fehler) res)
    {
        if (_mhCache.Count > 500) _mhCache.Clear();
        return _mhCache[key] = res;
    }

    /// <summary>Rechnen mit Zeitgrenze (3 s im Kern): Fehler und Abbruch werden zur Meldung, nie zum Absturz.</summary>
    static (Loesung? L, string? Fehler) MhRechneSicher(MatheAuftrag a)
    {
        try { return (MhKern(a, null), null); }
        catch (Exception e) when (e is FormatException or ArgumentException or DivideByZeroException or OverflowException or InvalidOperationException or OperationCanceledException) { return (null, e.Message); }
    }

    /// <summary>T-0781 (2. Prüfrunde): kurzer Versuch direkt (Rechenzeit im Kern höchstens 0,1 s, kein Warten auf einen anderen Thread).
    /// null = dauert länger – dann rechnet der Hintergrund mit der vollen Zeitgrenze weiter.</summary>
    static (Loesung? L, string? Fehler)? MhRechneKurz(MatheAuftrag a, int ms = 100)
    {
        try { return (MhKern(a, TimeSpan.FromMilliseconds(Math.Max(1, ms))), null); }
        catch (OperationCanceledException) { return null; }
        catch (Exception e) when (e is FormatException or ArgumentException or DivideByZeroException or OverflowException or InvalidOperationException) { return (null, e.Message); }
    }

    /// <summary>Nur für Tests: ersetzt den Kernaufruf (Zeitgrenze null = volle 3 s), um langsames Rechnen nachzustellen.</summary>
    internal static Func<MatheAuftrag, TimeSpan?, Loesung>? MhKernFuerTests;
    static Loesung MhKern(MatheAuftrag a, TimeSpan? zeit) => MhKernFuerTests is { } f ? f(a, zeit) : MatheKern.Rechne(a, zeit);

    /// <summary>Anzeige: direkt gerechnet wird höchstens 0,2 s je Sekunde (alle Zeilen zusammen), der Rest im Hintergrund.</summary>
    long _mhBudgetAb; long _mhBudgetMs;

    /// <summary>Lange Rechnungen laufen im Hintergrund; das Ergebnis kommt nur an, solange es noch gilt (Stand je Dokument).</summary>
    readonly HashSet<string> _mhLaeuft = [];
    /// <summary>T-0781 (2. Prüfrunde): Stand je Dokument – jedes „Rechnen“ zählt hoch; ein spätes Ergebnis eines älteren Stands wird verworfen.</summary>
    readonly Dictionary<string, int> _mhGen = [];
    /// <summary>T-0781 (3. Prüfrunde): neuester Stand je Fassung (Dokument + Art + Aufgabentext). Verworfen wird nur eine ältere Fassung derselben Zeile –
    /// eine andere, ältere Rechnung wird angehängt, auch wenn sie später fertig wird.</summary>
    readonly Dictionary<(string Doc, string Art, string Text), int> _mhNeueste = [];

    (Loesung? L, string? Fehler)? MhLoesungOderSpaeter(ProgramDocument d, int i)
    {
        var r = d.List("rechnungen")[i];
        if (Defekt(r)) return (null, EintragDefekt); var key = r!.ToJsonString();
        if (_mhCache.TryGetValue(key, out var c)) return c;
        if (_mhLaeuft.Contains(key)) return null;
        var auftrag = MhAuftrag(r);
        var jetzt = Environment.TickCount64;
        if (jetzt - _mhBudgetAb > 1000) { _mhBudgetAb = jetzt; _mhBudgetMs = 0; }
        if (_mhBudgetMs < 200)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var schnell = MhRechneKurz(auftrag, (int)Math.Min(100, 200 - _mhBudgetMs));
            _mhBudgetMs += sw.ElapsedMilliseconds;
            if (schnell is { } fertig) return MhMerken(key, fertig);
        }
        _mhLaeuft.Add(key);
        _ = MhLoesungSpaeter(key, auftrag);
        return null;
    }

    async Task MhLoesungSpaeter(string key, MatheAuftrag auftrag)
    {
        (Loesung? L, string? Fehler) res;
        try { res = await Task.Run(() => MhRechneSicher(auftrag)); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { res = (null, FriendlyError.Say(ex)); }
        try
        {
            _mhLaeuft.Remove(key); MhMerken(key, res); if (CurrentView != MatheKey) return;
            if (ProgramActive(MatheKey) is { } d && _mhPlotDoc == d.Id && _mhListeHost is { } s && TopLevel.GetTopLevel(s) is not null) MhFokusBehalten(() => MhErgebnisse(d)); else MhFokusBehalten(() => Show(MatheKey));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { _progMsg[MatheKey] = "Anzeige nach dem Rechnen fehlgeschlagen: " + FriendlyError.Say(ex); }
    }

    IEnumerable<BlattEintrag> MhBlatt(ProgramDocument d)
    {
        if (MhGraphEintrag(d) is { } graph) yield return graph;
        var l = d.List("rechnungen");
        for (var i = 0; i < l.Count; i++)
        {
            var (s, err) = MhLoesung(d, i);
            yield return s is not null ? BlattEintrag.Aus(s) : new BlattEintrag(MhFeld(l[i], "art"), MhFeld(l[i], "eingabe"), [], "", "", [], err);
        }
    }

    /// <summary>„Rechnen“: Eingabezeile prüfen (der Kern muss die Aufgabe verstehen), dann als neue Rechnung anlegen – ein Rückgängig-Schritt.
    /// T-0781 (2. Prüfrunde): kurze Aufgaben sofort, lange im Hintergrund ohne Blockieren; ein spätes Ergebnis gilt nur, wenn seitdem nicht neu gerechnet
    /// und das Dokument nicht geschlossen wurde, und es überschreibt nie neu Getipptes.</summary>
    public void MhRechnen(ProgramDocument d)
    {
        var text = (_mhTyped.GetValueOrDefault(d.Id) ?? d.Text("eingabe")).Trim();
        if (text.Length == 0) throw new ArgumentException("Tippe oben eine Aufgabe ein, z. B. 3x + 7 = 22.");
        var art = d.Text("art", "auto");
        var e = MhEintrag(art, text);
        var auftrag = MhAuftrag(e);
        var gen = _mhGen[d.Id] = _mhGen.GetValueOrDefault(d.Id) + 1;
        var fassung = (d.Id, art, text);
        _mhNeueste[fassung] = gen;
        if (MhRechneKurz(auftrag) is { } schnell) { MhUebernehmen(d, e, text, schnell); return; }
        Melde(MatheKey, d, "Rechnet … (höchstens 3 Sekunden – du kannst weiterarbeiten)");
        _ = MhRechnenSpaeter(d, e, text, gen, fassung, auftrag);
    }

    /// <summary>Für Tests: läuft gerade eine Rechnung im Hintergrund?</summary>
    public bool MhRechnetNoch => _mhSpaet > 0 || _mhLaeuft.Count > 0 || _mhPlot is { Rechnet: true };
    int _mhSpaet;

    async Task MhRechnenSpaeter(ProgramDocument d, JsonObject e, string text, int gen, (string, string, string) fassung, MatheAuftrag auftrag)
    {
        _mhSpaet++;
        try
        {
            (Loesung? L, string? Fehler) res;
            try { res = await Task.Run(() => MhRechneSicher(auftrag)); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { res = (null, FriendlyError.Say(ex)); }
            if (!ProgramDocs(MatheKey).Contains(d)) return;            // Dokument inzwischen geschlossen: nichts anfassen
            if (_mhNeueste.GetValueOrDefault(fassung) != gen)          // dieselbe Aufgabe wurde inzwischen neu abgeschickt: diese Fassung ist veraltet
            {
                Melde(MatheKey, d, $"Ältere Rechnung verworfen: „{(text.Length > 30 ? text[..30] + "…" : text)}“ wurde inzwischen neu abgeschickt – es gilt die neuere Fassung.");
                if (CurrentView == MatheKey) MhFokusBehalten(() => Show(MatheKey));
                return;
            }
            _mhNeueste.Remove(fassung);
            try { MhUebernehmen(d, e, text, res); }
            catch (ArgumentException ex) { Melde(MatheKey, d, ex.Message); }
            if (CurrentView == MatheKey) MhFokusBehalten(() => Show(MatheKey));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Melde(MatheKey, d, "Das Ergebnis ließ sich nicht übernehmen: " + FriendlyError.Say(ex)); }
        finally { _mhSpaet--; }
    }

    void MhUebernehmen(ProgramDocument d, JsonObject e, string text, (Loesung? L, string? Fehler) res)
    {
        var (l, err) = res;
        if (l is null) throw new ArgumentException(err!);
        MhMerken(e.ToJsonString(), res);
        // inzwischen neu Getipptes bleibt stehen
        var neuGetippt = _mhTyped.TryGetValue(d.Id, out var jetzt) && jetzt.Trim() != text;
        d.Edit("Rechnen: " + (text.Length > 30 ? text[..30] + "…" : text), x => { ((JsonArray)(x["rechnungen"] ??= new JsonArray())).Add(e); if (!neuGetippt) x["eingabe"] = ""; });
        if (!neuGetippt) _mhTyped.Remove(d.Id);
        _mhSel[d.Id] = d.List("rechnungen").Count - 1; _mhObj.Remove(d.Id);
        Melde(MatheKey, d, $"{MatheKern.ArtName(l.Art)}: {l.Ergebnis}" + (l.ProbeOk ? " – Probe bestanden." : l.OhneWert ? "." : l.Unsicher ? " – Achtung: Probe unsicher (gelb)." : " – Achtung: Probe nicht bestanden."));
    }

    (Loesung? L, string? Fehler) MhPruefen(JsonObject e) => MhRechneSicher(MhAuftrag(e));

    void MhBeispiel(ProgramDocument d)
    {
        var art = d.Text("art", "auto");
        var b = MhArten.FirstOrDefault(a => a.Id == art).Beispiel ?? MhArten[0].Beispiel;
        _mhTyped[d.Id] = b.Replace('−', '-');
        Melde(MatheKey, d, "Beispiel eingesetzt – mit Enter oder „Rechnen“ ausrechnen.");
    }

    void MhLoeschen(ProgramDocument d, int i)
    {
        if (i < 0) throw new ArgumentException("Es gibt noch keine Rechnung.");
        d.Edit("Rechnung löschen", x => ((JsonArray)x["rechnungen"]!).RemoveAt(i));
        _mhSel[d.Id] = Math.Max(0, i - 1);
        Melde(MatheKey, d, "Rechnung gelöscht – Rückgängig holt sie zurück.");
    }

    void MhKopie(ProgramDocument d, int i)
    {
        if (i < 0) throw new ArgumentException("Es gibt noch keine Rechnung.");
        if (Defekt(d.List("rechnungen")[i])) throw new ArgumentException("Ein beschädigter Eintrag lässt sich nicht kopieren.");
        d.Edit("Rechnung kopieren", x => { var a = (JsonArray)x["rechnungen"]!; a.Insert(i + 1, a[i]!.DeepClone()); });
        _mhSel[d.Id] = i + 1;
    }

    void MhVerschieben(ProgramDocument d, int i, int richtung)
    {
        var n = d.List("rechnungen").Count; var j = i + richtung;
        if (i < 0 || j < 0 || j >= n) return;
        d.Edit(richtung < 0 ? "Nach oben" : "Nach unten", x => { var a = (JsonArray)x["rechnungen"]!; var e = a[i]; a.RemoveAt(i); a.Insert(j, e); });
        _mhSel[d.Id] = j;
    }

    /// <summary>Eine Rechnung ändern (Art, Variable, Grenzen) – ein Rückgängig-Schritt.</summary>
    public void MhAendern(ProgramDocument d, int i, string feld, string wert)
    {
        if (i < 0) return;
        if (Defekt(d.List("rechnungen")[i])) throw new ArgumentException("Ein beschädigter Eintrag lässt sich nicht ändern, nur löschen.");
        if (MhFeld(d.List("rechnungen")[i], feld) == wert) return;
        d.Edit(feld switch { "art" => "Aufgabenart", "variable" => "Variable", "von" or "bis" => "Grenzen", _ => "Rechnung ändern" }, x => ((JsonArray)x["rechnungen"]!)[i]![feld] = wert);
    }

    // ---------- Aufgabenblatt einlesen (Datei oder Ziehen und Ablegen) ----------

    public static readonly string[] MhImportEndungen = [".txt", ".md", ".csv", ".tex"];

    async Task MhImportPick(ProgramDocument d)
    {
        if (await PickMediaFile("mh-import", "Aufgabenblatt (Text, Markdown, CSV)", [.. MhImportEndungen.Select(e => "*" + e)]) is { } f) await MhImportAsync(d, f);
    }

    /// <summary>Zeilen eines Aufgabenblatts lesen (ohne zu rechnen): eine Aufgabe je Zeile; „art: aufgabe“ wählt die Art; Aufzählungen, Nummern und Überschriften entfallen.</summary>
    static List<JsonObject> MhImportZeilen(string pfad)
    {
        var fi = new FileInfo(pfad);
        if (!fi.Exists) throw new FileNotFoundException("Die Datei gibt es nicht.");
        if (fi.Length > 2_000_000) throw new InvalidDataException("Die Datei ist zu groß (höchstens 2 MB).");
        var neu = new List<JsonObject>();
        foreach (var roh in File.ReadAllLines(pfad))
        {
            var z = roh.Trim().TrimStart('-', '*', '•', '\t', ' ');
            z = System.Text.RegularExpressions.Regex.Replace(z, @"^(\d+[.)]|[a-z][.)])\s+", "");
            if (z.Length is 0 or > 500 || z.StartsWith('#') || z.StartsWith('%') || z.StartsWith('\\')) continue;
            if (!System.Text.RegularExpressions.Regex.IsMatch(z, @"[\d=+\-*/^²³√:]")) continue; // Überschrift oder Fließtext (keine Zahl, kein Rechenzeichen)
            if (pfad.EndsWith(".csv", StringComparison.OrdinalIgnoreCase) && z.Contains(';')) { var c = z.Split(';', 2); z = c.Length == 2 && MatheKern.ArtVonId.ContainsKey(c[0].Trim()) ? c[0].Trim() + ": " + c[1].Trim() : z; }
            var art = "auto";
            var dp = z.IndexOf(':');
            if (dp > 0 && MatheKern.ArtVonId.ContainsKey(z[..dp].Trim().ToLowerInvariant())) { art = z[..dp].Trim().ToLowerInvariant(); z = z[(dp + 1)..].Trim(); }
            neu.Add(MhEintrag(art, z, quelle: Path.GetFileName(pfad)));
            if (neu.Count >= 200) break;
        }
        return neu;
    }

    /// <summary>T-0781 (2. Prüfrunde): Aufgabenblatt einlesen – gerechnet wird im Hintergrund (je Zeile höchstens 3 s, zusammen höchstens 30 s);
    /// die Oberfläche bleibt bedienbar, ein geschlossenes Dokument wird nicht angefasst.</summary>
    public async Task<int> MhImportAsync(ProgramDocument d, string pfad)
    {
        List<JsonObject> zeilen;
        try { zeilen = MhImportZeilen(pfad); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { Melde(MatheKey, d, FriendlyError.Say(ex)); Show(MatheKey); return 0; }
        Melde(MatheKey, d, $"„{Path.GetFileName(pfad)}“: rechnet {zeilen.Count} Aufgabe(n) … (die Oberfläche bleibt bedienbar)");
        Show(MatheKey);
        _mhSpaet++;
        try
        {
            List<(JsonObject E, (Loesung? L, string? Fehler) R)> erg;
            try
            {
                erg = await Task.Run(() =>
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew(); var res = new List<(JsonObject, (Loesung?, string?))>();
                    foreach (var e in zeilen) res.Add((e, sw.Elapsed.TotalSeconds > 30 ? (null, "Zeitgrenze für das Aufgabenblatt erreicht") : MhRechneSicher(MhAuftrag(e))));
                    return res;
                });
            }
            catch (Exception ex) when (ex is not OutOfMemoryException) { Melde(MatheKey, d, FriendlyError.Say(ex)); if (CurrentView == MatheKey) Show(MatheKey); return 0; }
            if (!ProgramDocs(MatheKey).Contains(d)) return 0; // inzwischen geschlossen
            var neu = erg.Where(x => x.R.L is not null).ToList(); var uebergangen = erg.Count - neu.Count;
            foreach (var (e, r) in neu) MhMerken(e.ToJsonString(), r);
            if (neu.Count == 0) { Melde(MatheKey, d, "In der Datei steht keine Aufgabe, die der Mathe-Helfer rechnen kann (eine Aufgabe je Zeile, z. B. „3x + 7 = 22“)."); if (CurrentView == MatheKey) Show(MatheKey); return 0; }
            d.Edit("Aufgabenblatt einlesen", x => { var a = (JsonArray)(x["rechnungen"] ??= new JsonArray()); foreach (var (e, _) in neu) a.Add(e.DeepClone()); if (string.IsNullOrWhiteSpace(Js(x["title"]))) x["title"] = Path.GetFileNameWithoutExtension(pfad); });
            _mhSel[d.Id] = d.List("rechnungen").Count - neu.Count; _mhObj.Remove(d.Id);
            Melde(MatheKey, d, $"„{Path.GetFileName(pfad)}“: {neu.Count} Aufgabe(n) gerechnet" + (uebergangen > 0 ? $", {uebergangen} Zeile(n) übergangen (nicht verstanden)." : ".") + " Die Datei bleibt unverändert.");
            if (CurrentView == MatheKey) Show(MatheKey);
            return neu.Count;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Melde(MatheKey, d, "Das Aufgabenblatt ließ sich nicht übernehmen: " + FriendlyError.Say(ex)); return 0; }
        finally { _mhSpaet--; }
    }

    // ---------- KI-Fachaktion: Textaufgabe → Rechnung (das Ergebnis rechnet der Kern) ----------

    ProgramKiAction MhKiRechnung => new(new AssistAction("mathe.rechnung", "Textaufgabe als Rechnung eintragen", ["textaufgabe"], // nur die KI übersetzt Textaufgaben – der Regel-Planer ohne KI soll diese Aktion nicht wählen (er kann die Rechnung nicht formulieren)
        [new AssistParam("art", "Aufgabenart", AssistKind.Choice, [.. MatheKern.ArtVonId.Keys], Default: "auto", Required: false, Words: ["art"]),
         new AssistParam("eingabe", "Rechnung (nur die Aufgabe, ohne Ergebnis)"),
         new AssistParam("variable", "Variable", Required: false, Words: ["variable"]),
         new AssistParam("von", "untere Grenze", Required: false, Words: ["von"]),
         new AssistParam("bis", "obere Grenze", Required: false, Words: ["bis"])]),
        (d, a) =>
        {
            var eingabe = (a.GetValueOrDefault("eingabe") ?? "").Trim().Replace('−', '-');
            if (eingabe.Length == 0) throw new InvalidOperationException("Die KI hat keine Rechnung genannt.");
            var art = a.GetValueOrDefault("art") is { Length: > 0 } ar && MatheKern.ArtVonId.ContainsKey(ar) ? ar.ToLowerInvariant() : "auto";
            MhKeinErgebnis(eingabe);
            var e = MhEintrag(art, eingabe, a.GetValueOrDefault("variable") ?? "", a.GetValueOrDefault("von") ?? "", a.GetValueOrDefault("bis") ?? "", "KI: Textaufgabe");
            var (l, err) = MhPruefen(e); // Zeitgrenze 3 s im Kern; das Ergebnis wird gemerkt, die Anzeige rechnet nicht noch einmal
            if (l is null) throw new InvalidOperationException($"Die Rechnung „{eingabe}“ versteht der Rechenkern nicht: {err}");
            MhMerken(e.ToJsonString(), (l, err));
            d.Edit("Rechnung aus Textaufgabe", x => ((JsonArray)(x["rechnungen"] ??= new JsonArray())).Add(e));
            _mhSel[d.Id] = d.List("rechnungen").Count - 1; _mhObj.Remove(d.Id);
        },
        (d, created) => [])
    {
        OnApplyNote = "Gerechnet hat der Rechenkern, nicht die KI – „Ja, behalten“ übernimmt die Rechnung ins Rechenblatt (ein Rückgängig-Schritt).",
    };

    /// <summary>Hat die KI schon ein Ergebnis eingesetzt („x = 5“, „x = 3; y = 2“)? Dann ablehnen – rechnen soll der Kern.</summary>
    static void MhKeinErgebnis(string eingabe)
    {
        var gl = eingabe.Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (gl.Length == 0 || !gl.All(g => g.Contains('='))) return;
        bool Fertig(string g)
        {
            var t = g.Split('=');
            if (t.Length != 2) return false;
            try
            {
                var l = TermLeser.Lies(t[0]); var r = TermLeser.Lies(t[1]);
                // Gegenprüfung T-0781: auch „x + 0 = 5“, „1x = 5“, „2x/2 = 5“ sind schon nach x aufgelöst
                l = Vereinfacher.Vereinfache(l); r = Vereinfacher.Vereinfache(r);
                return l is Var && !r.Variablen().Any() || r is Var && !l.Variablen().Any();
            }
            catch (FormatException) { return false; }
        }
        if (gl.All(Fertig)) throw new InvalidOperationException("Die KI hat schon ein Ergebnis eingesetzt („" + eingabe + "“) – gerechnet wird nur im Rechenkern. Bitte die Aufgabe selbst angeben (z. B. „3x + 7 = 22“).");
    }

    // ---------- Arbeitsfläche ----------

    /// <summary>Oben: Aufgabenart, Eingabezeile und Zeichentasten.</summary>
    Control MhEingabeBereich(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "mh-workspace", Spacing = 6 };
        // Aufgabenart
        var arten = new WrapPanel { Name = "mh-arten" };
        var aktArt = d.Text("art", "auto");
        foreach (var (id, label, _) in MhArten)
        {
            var b = new Button { Name = "mh-art-" + id, Content = label, FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 5, 2), CornerRadius = new CornerRadius(13) };
            if (id == aktArt) QuietGold(b);
            var i2 = id;
            b.Click += (_, _) => ProgramRun(MatheKey, () => { if (d.Text("art") != i2) d.Set("art", i2, "Aufgabenart"); });
            arten.Children.Add(b);
        }
        // Eingabezeile
        var box = new TextBox { Name = "mh-eingabe", FontFamily = Mono, FontSize = 18, PlaceholderText = aktArt == "auto" ? "Funktion oder Aufgabe, z. B. f(x) = x² − 4 oder 3x + 7 = 22" : "Aufgabe, z. B. " + (MhArten.FirstOrDefault(a => a.Id == aktArt).Beispiel ?? MhArten[0].Beispiel), AcceptsReturn = false, MaxLength = 2000 };
        Avalonia.Automation.AutomationProperties.SetName(box, "Eingabezeile"); FeldFuellen(box, _mhTyped.GetValueOrDefault(d.Id) ?? d.Text("eingabe"), d.ReadOnly, () =>
        {
            // Getipptes ist hier sonst kein Rückgängig-Schritt; das Leeren schon, sonst käme der bisherige Text nicht zurück
            MhEingabeSichern(d); d.Edit("Eingabe neu schreiben", x => x["eingabe"] = ""); _mhTyped[d.Id] = ""; BeimZuruecknehmen(d, _ => _mhTyped.Remove(d.Id));
        });
        FlaechenFeld(box, null, () => { _mhTyped[d.Id] = box.Text ?? ""; MhEingabeSichern(d); }); // T-0829c: sofort im Dokument
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; ProgramRun(MatheKey, () => MhEnter(d)); } };
        var los = new Button { Name = "mh-rechnen-zeile", Content = "Rechnen", Padding = new Thickness(16, 6), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch };
        QuietGold(los);
        los.Click += (_, _) => ProgramRun(MatheKey, () => MhRechnen(d));
        var zeichnen = new Button { Name = "mh-zeichnen-zeile", Content = "Zeichnen", Padding = new Thickness(16, 6), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch };
        ToolTip.SetTip(zeichnen, "Auf der Graphfläche zeichnen"); zeichnen.Click += (_, _) => ProgramRun(MatheKey, () => MhZeichnen(d));
        var tasten = new WrapPanel { Name = "mh-tasten", Margin = new Thickness(0, 6, 0, 0) };
        foreach (var t in new[] { "²", "³", "^", "√(", "π", "·", ":", "(", ")", "=", ";", "x", "y", "sin(", "cos(", "ln(", "e^", "[", "]" })
        {
            var b = new Button { Name = "mh-taste-" + (t switch { "²" => "hoch2", "³" => "hoch3", "^" => "hoch", "√(" => "wurzel", "π" => "pi", "·" => "mal", ":" => "geteilt", "(" => "auf", ")" => "zu", "=" => "gleich", ";" => "trenner", "e^" => "e-hoch", "[" => "eckig-auf", "]" => "eckig-zu", _ => t.TrimEnd('(') }), Content = t.TrimEnd('(') is { Length: > 0 } c && t.EndsWith('(') && t != "√(" ? c : t, FontSize = 13, MinWidth = 34, Padding = new Thickness(8, 3), Margin = new Thickness(0, 0, 4, 4), FontFamily = Mono };
            var ins = t;
            b.Click += (_, _) => { if (box.IsReadOnly) return; var c0 = Math.Clamp(box.CaretIndex, 0, box.Text?.Length ?? 0); box.Text = (box.Text ?? "").Insert(c0, ins); box.CaretIndex = c0 + ins.Length; box.Focus(); };
            tasten.Children.Add(b);
        }
        // T-0784 (V10 „Einfach“): die Zeichentasten in einem Bereich mit Wort; T-0829c: überall zugeklappt als Knopf neben der Eingabezeile, damit die Graphfläche hoch bleibt
        tasten.IsVisible = _mhTastenOffen.GetValueOrDefault(d.Id); var zeichen = new Button { Name = "mh-tasten-bereich", Padding = new Thickness(12, 6), Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch };
        void TastenKnopf() { zeichen.Content = tasten.IsVisible ? "Zeichen  ▴" : "Zeichen  ▾"; Avalonia.Automation.AutomationProperties.SetName(zeichen, tasten.IsVisible ? "Mathematische Zeichen ausblenden" : "Mathematische Zeichen einfügen (², √, π, sin …)"); }
        TastenKnopf(); ToolTip.SetTip(zeichen, "², √, π, sin, Klammern … einfügen"); zeichen.Click += (_, _) => { tasten.IsVisible = _mhTastenOffen[d.Id] = !tasten.IsVisible; TastenKnopf(); }; // T-0784 fix3: Zustand je Dokument, bleibt nach „Rechnen“
        var zeile = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto,Auto"), Children = { box, Pos(zeichen, 1), Pos(zeichnen, 2), Pos(los, 3) } };
        sp.Children.Add(arten); sp.Children.Add(zeile); sp.Children.Add(tasten);
        return MhBereich(sp, "mh-eingabe-karte");
    }

    /// <summary>Rechte Seite, solange nichts gewählt und nichts gerechnet ist.</summary>
    Control MhLeer() => MhBereich(new StackPanel { Spacing = 8, Children = {
        H("So geht's", 15),
        P("Zeichnen: f(x) = x² − 4 eintippen und Enter drücken. Ein Klick auf die Kurve zeigt Nullstellen und Scheitelpunkt.", Text, 13),
        P("Rechnen: 3x + 7 = 22 oder 3/4 + 5/6 eintippen. Hier stehen dann Ergebnis, Lösungsweg und Probe.", Text, 13),
        P("Ein Aufgabenblatt (Text, eine Aufgabe je Zeile) kannst du ins Fenster ziehen.", Muted, 12),
    } }, "mh-leer");

    void MhRechnungAuffrischen(ProgramDocument d) => _ui.Post(() =>
    {
        if (_mhPlotDoc != d.Id || CurrentView != MatheKey) return; if (_mhListeHost is { } l) l.Content = MhRechnungen(d); if (_mhDetailHost is { } r && MhGewaehlt(d) is null && MhAuswahl(d) is >= 0 and var i) r.Content = MhDetail(d, i);
    }, Avalonia.Threading.DispatcherPriority.Background);

    /// <summary>T-0829c5: Was im Hintergrund fertig wurde, erneuert nur Liste, Rechenweg und Statuszeile. Die ganze Seite neu aufzubauen kostete beim Öffnen mehrere hundert Millisekunden und nahm dem Eingabefeld den Fokus.</summary>
    void MhErgebnisse(ProgramDocument d)
    {
        if (_mhListeHost is { } l) Neu(l, MhRechnungen(d));
        if (_mhDetailHost is { } r && MhGewaehlt(d) is null && MhAuswahl(d) is >= 0 and var i) Neu(r, MhDetail(d, i));
        if (ActivePageRoot is { } seite) foreach (var st in seite.GetLogicalDescendants().OfType<TextBlock>().Where(t => t.Name == "prog-status-text").ToList()) st.Text = Programs[MatheKey].Status?.Invoke(d) ?? "";
        void Neu(ContentControl host, Control inhalt) { host.Content = inhalt; SimpleWords.PlainTexts(inhalt); SimplifyView(MatheKey, inhalt); ApplyAccessibility(inhalt); _ui.Post(() => CalmLook.Apply(inhalt)); } // wie beim Seitenaufbau (AfterShow)
    }

    /// <summary>T-0829c5: Fokus, Cursor und Auswahl überstehen das Erneuern. Wird das Feld selbst ersetzt, bekommt sein Nachfolger gleichen Namens alles zurück – sofort, damit kein Tastendruck dazwischen verloren geht.</summary>
    void MhFokusBehalten(Action erneuern)
    {
        var c = FocusManager?.GetFocusedElement() as Control; var t = c as TextBox; var (cursor, von, bis) = (t?.CaretIndex ?? 0, t?.SelectionStart ?? 0, t?.SelectionEnd ?? 0); var ziel = _mhFokus;
        erneuern(); if (c?.Name is not { Length: > 0 } name || ziel is not null || c.IsFocused || CurrentView != MatheKey) return;
        UpdateLayout(); if (ActivePageRoot?.GetLogicalDescendants().OfType<Control>().FirstOrDefault(x => x.Name == name && x.GetType() == c.GetType()) is not { } neu || !neu.Focus(NavigationMethod.Unspecified)) return;
        if (neu is not TextBox f) return; var n = f.Text?.Length ?? 0; f.CaretIndex = Math.Min(cursor, n); f.SelectionStart = Math.Min(von, n); f.SelectionEnd = Math.Min(bis, n);
    }

    /// <summary>T-0829c: sehr lange Texte nur gekürzt anzeigen (im Dokument bleiben sie vollständig) – sonst hielte allein das Zeichnen die Oberfläche an.</summary>
    static string MhKurz(string s) => s.Length <= 300 ? s : s[..300] + " …";


    Control MhRechnungen(ProgramDocument d)
    {
        var liste = d.List("rechnungen"); var sel = MhAuswahl(d); var ohneObjekt = MhGewaehlt(d) is null;
        var links = new StackPanel { Name = "mh-liste", Spacing = 4 };
        for (var i = 0; i < liste.Count; i++)
        {
            var (l, err) = MhLoesungOderSpaeter(d, i) ?? (null, "Rechnet …");
            var ok = l?.ProbeOk ?? false;
            var zeichen = new TextBlock { Text = err is not null ? "!" : ok ? "✓" : l!.Unsicher ? "?" : "✗", Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, Width = 18 };
            var inhalt = new StackPanel { Spacing = 1, Children = {
                new TextBlock { Text = Defekt(liste[i]) ? "Beschädigter Eintrag" : MhKurz(MhFeld(liste[i], "eingabe")), Foreground = Text, FontFamily = Mono, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = err ?? MhKurz(l!.Ergebnis), Foreground = Text, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }, // volle Schriftfarbe: lesbar auch gewählt und beim Darüberfahren, in jedem Stil
            } };
            var b = new Button { Name = $"mh-zeile-{i}", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 5),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { zeichen, Pos(inhalt, 1) } } };
            if (i == sel && ohneObjekt) QuietGold(b);
            var k = i;
            b.Click += (_, _) => MhWaehle(d, k);
            b.ContextMenu = MhKontext(d, k);
            links.Children.Add(b);
        }
        links.Focusable = true;
        links.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Delete) { e.Handled = true; ProgramRun(MatheKey, () => MhLoeschen(d, MhAuswahl(d))); }
            else if (e.Key is Key.Up or Key.Down) { e.Handled = true; var n = Math.Clamp(MhAuswahl(d) + (e.Key == Key.Up ? -1 : 1), 0, liste.Count - 1); MhWaehle(d, n); }
        };
        var sp = new StackPanel { Spacing = 6, Children = { H(liste.Count == 0 ? "Rechnungen" : $"Rechnungen ({liste.Count})", 14) } };
        sp.Children.Add(liste.Count == 0 ? P("Gerechnete Aufgaben erscheinen hier.", Muted, 12) : links);
        return MhBereich(sp, "mh-liste-karte");
    }

    ContextMenu MhKontext(ProgramDocument d, int i)
    {
        MenuItem M(string name, string text, Action a) { var m = new MenuItem { Name = name, Header = text }; m.Click += (_, _) => ProgramRun(MatheKey, a); return m; }
        return new ContextMenu { Items = {
            M($"mh-ctx-eingabe-{i}", "In die Eingabezeile holen", () => { if (Defekt(d.List("rechnungen")[i])) throw new ArgumentException("Aus einem beschädigten Eintrag lässt sich nichts holen."); _mhTyped[d.Id] = Js(d.List("rechnungen")[i]?["eingabe"]); d.Set("art", Js(d.List("rechnungen")[i]?["art"]) is { Length: > 0 } a ? a : "auto", "Aufgabenart"); }),
            M($"mh-ctx-kopie-{i}", "Kopieren", () => MhKopie(d, i)),
            M($"mh-ctx-hoch-{i}", "Nach oben", () => MhVerschieben(d, i, -1)),
            M($"mh-ctx-loeschen-{i}", "Löschen", () => MhLoeschen(d, i)),
        } };
    }

    Control MhDetail(ProgramDocument d, int i)
    {
        var (l, err) = MhLoesungOderSpaeter(d, i) ?? (null, "Rechnet … (höchstens 3 Sekunden, die Oberfläche bleibt bedienbar)");
        var sp = new StackPanel { Name = "mh-detail", Spacing = 10 };
        if (Defekt(d.List("rechnungen")[i]))
        {
            var weg = new Button { Name = "mh-defekt-loeschen", Content = "Eintrag löschen", FontSize = 12, Padding = new Thickness(10, 4), IsEnabled = !d.ReadOnly }; weg.Click += (_, _) => ProgramRun(MatheKey, () => MhLoeschen(d, i));
            sp.Children.Add(H("Beschädigter Eintrag", 15)); sp.Children.Add(P(EintragDefekt, MhWarn, 13)); sp.Children.Add(weg); return MhBereich(sp, "mh-detail-karte");
        }
        var lesart = new Lesart("mh-lesart", MatheKey, this, () => MhFeld(d.List("rechnungen").ElementAtOrDefault(i), "eingabe"), d.ReadOnly ? null : s => MhAendern(d, i, "eingabe", s));
        if (l is null)
        {
            sp.Children.Add(H(MhKurz(Js(d.List("rechnungen")[i]?["eingabe"])), 15));
            sp.Children.Add(P("Diese Aufgabe kann der Mathe-Helfer nicht rechnen: " + err, MhWarn, 13)); sp.Children.Add(lesart);
            return MhBereich(sp, "mh-detail-karte");
        }
        sp.Children.Add(P(MatheKern.ArtName(l.Art) + (Js(d.List("rechnungen")[i]?["quelle"]) is { Length: > 0 } q ? " · aus " + q : ""), Muted, 11));
        sp.Children.Add(new TextBlock { Name = "mh-aufgabe", Text = l.Aufgabe, Foreground = Text, FontSize = 15, TextWrapping = TextWrapping.Wrap, FontWeight = FontWeight.SemiBold });
        sp.Children.Add(new Border { Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#1AD4A017"), BorderBrush = Brush.Parse("#55D4A017"), BorderThickness = new Thickness(1),
            Child = new TextBlock { Name = "mh-ergebnis", Text = l.Ergebnis, Foreground = Text, FontSize = 20, FontWeight = FontWeight.SemiBold, FontFamily = Mono, TextWrapping = TextWrapping.Wrap } });
        sp.Children.Add(lesart);
        // Lösungsweg
        var schritte = new StackPanel { Name = "mh-weg", Spacing = 6 };
        var nr = 0;
        foreach (var s in l.Schritte)
        {
            nr++;
            schritte.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("26,*"), Children = {
                new TextBlock { Text = nr + ".", Foreground = PickedRim(), FontSize = 12.5, FontWeight = FontWeight.SemiBold },
                Pos(new StackPanel { Spacing = 2, Children = {
                    new TextBlock { Text = s.Text, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = s.Formel, Foreground = Text, FontSize = 13.5, FontFamily = Mono, TextWrapping = TextWrapping.Wrap },
                } }, 1) } });
            if (SchrittErklaerung.Zu(s.Text) is { } warum) ((StackPanel)((Grid)schritte.Children[^1]).Children[1]).Children.Add(MhWarum(nr, warum));
        }
        sp.Children.Add(new Expander { Name = "mh-weg-auf", Header = H($"Lösungsweg ({l.Schritte.Count} Schritte)", 13), IsExpanded = true, HorizontalAlignment = HorizontalAlignment.Stretch, Content = schritte });
        // Probe
        var probe = new StackPanel { Name = "mh-probe", Spacing = 3 };
        foreach (var p in l.Proben) probe.Children.Add(new TextBlock { Text = p.Text, Foreground = p.Unsicher ? MhWarn : p.Ok ? MhGut : MhFalsch, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new StackPanel { Spacing = 4, Children = { H("Probe", 13), probe } });
        if (ProgramLevel >= UserLevel.Profi) sp.Children.Add(new TextBlock { Name = "mh-latex", Text = "LaTeX: " + l.ErgebnisLatex, Foreground = Muted, FontSize = 11, FontFamily = Mono, TextWrapping = TextWrapping.Wrap });
        // Funktionsgraph (vorhandener GraphView des Rechners)
        if (l.Graph.Length > 0 && l.Variable == "x") sp.Children.Add(MhGraph(d, l));
        return MhBereich(sp, "mh-detail-karte");
    }

    /// <summary>MH-14: kurze Erklärung zum Schritt, auf Wunsch aufklappbar.</summary>
    static Control MhWarum(int nr, string text)
    {
        var t = new TextBlock { Name = $"mh-warum-text-{nr}", Text = text, Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false, Margin = new Thickness(0, 0, 0, 2) };
        var b = new Button { Name = $"mh-warum-{nr}", Content = "Warum?", FontSize = 11, Padding = new Thickness(7, 1), Background = Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(1), Foreground = Muted };
        Avalonia.Automation.AutomationProperties.SetName(b, $"Schritt {nr} erklären"); b.Click += (_, _) => { t.IsVisible = !t.IsVisible; b.Content = t.IsVisible ? "Erklärung schließen" : "Warum?"; };
        return new StackPanel { Spacing = 2, Children = { b, t } };
    }

    static IEnumerable<string> MhGraphTerme(string graph) => graph.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Take(2);

    /// <summary>T-0829c4: Kurven zum Rechenweg, zwischengespeichert nach Text und Bereich. Leere Liste = auch mit voller Zeitgrenze nicht fertig geworden.</summary>
    readonly Dictionary<(string Graph, double Von, double Bis), List<List<(double X, double Y)>?>> _mhKurven = [];

    static List<List<(double X, double Y)>?> MhKurven(string graph, double a, double b, int ms)
    {
        using var zeit = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(ms)); var res = new List<List<(double X, double Y)>?>();
        foreach (var f in MhGraphTerme(graph))
        {
            try
            {
                Calc.Eval(f, false, a + (b - a) / 3); // Fehler im Ausdruck sofort melden
                res.Add(Calc.Plot(x => { Rechenzeit.Pruefe(); try { return Calc.Eval(f, false, x) is var y && double.IsFinite(y) ? y : double.NaN; } catch (Exception e) when (e is FormatException or DivideByZeroException) { return double.NaN; } }, a, b, 500));
            }
            catch (Exception e) when (e is FormatException or DivideByZeroException or OverflowException) { res.Add(null); }
        }
        return res;
    }

    /// <summary>T-0829c4: kurzer Versuch direkt; lange Terme (Ableitung von cot(cot(cot(cot(x))))) hielten das Fenster Sekunden an – sie rechnet der Hintergrund, null = kommt noch.</summary>
    List<List<(double X, double Y)>?>? MhKurvenOderSpaeter(string graph, double a, double b, Action fertig)
    {
        var schluessel = (graph, a, b); if (_mhKurven.TryGetValue(schluessel, out var c)) return c;
        var key = FormattableString.Invariant($"graph {a:R} {b:R} {graph}"); if (_mhLaeuft.Contains(key)) return null;
        if (graph.Length <= 400) try { return Merken(MhKurven(graph, a, b, 80)); } catch (OperationCanceledException) { } // T-0829c5: bei langen Termen wäre der Versuch nur verlorene Zeit
        _mhLaeuft.Add(key); _ = Spaeter(); return null;

        List<List<(double X, double Y)>?> Merken(List<List<(double X, double Y)>?> k) { if (_mhKurven.Count > 100) _mhKurven.Clear(); return _mhKurven[schluessel] = k; }
        async Task Spaeter()
        {
            List<List<(double X, double Y)>?> res = []; string? meldung = null;
            try { res = await Task.Run(() => MhKurven(graph, a, b, 15_000)); } catch (OperationCanceledException) { }
            catch (Exception ex) when (ex is not OutOfMemoryException) { _progMsg[MatheKey] = meldung = "Der Graph ließ sich nicht berechnen: " + FriendlyError.Say(ex); }
            try { _mhLaeuft.Remove(key); Merken(res); if (meldung is not null && CurrentView == MatheKey) MhFokusBehalten(() => Show(MatheKey)); else fertig(); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { _progMsg[MatheKey] = "Anzeige nach dem Rechnen fehlgeschlagen: " + FriendlyError.Say(ex); if (CurrentView == MatheKey) MhFokusBehalten(() => Show(MatheKey)); }
        }
    }

    /// <summary>T-0829c5: Platz für den kleinen Graphen; kommt er später, tauscht nur er seinen Inhalt – Fokus, Cursor und Auswahl im Eingabefeld bleiben unberührt.</summary>
    ContentControl? _mhGraphHost;
    Control MhGraph(ProgramDocument d, Loesung l)
    {
        var host = _mhGraphHost = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch }; host.Tag = (d, l); host.Content = MhGraphInhalt(d, l);
        return host;
    }
    void MhGraphFertig(string graph) { if (_mhGraphHost is { Tag: (ProgramDocument d, Loesung l) } h && l.Graph == graph) { var neu = MhGraphInhalt(d, l); h.Content = neu; ApplyAccessibility(neu); } }

    Control MhGraphInhalt(ProgramDocument d, Loesung l)
    {
        double a = -10, b = 10;
        try { a = Calc.Eval(d.Text("graphVon", "-10")); b = Calc.Eval(d.Text("graphBis", "10")); } catch (Exception e) when (e is FormatException or DivideByZeroException or OverflowException) { }
        if (!(b > a) || !double.IsFinite(b - a)) (a, b) = (-10, 10);
        if (MhKurvenOderSpaeter(l.Graph, a, b, () => MhGraphFertig(l.Graph)) is not { } kurven) return new TextBlock { Name = "mh-graph-rechnet", Text = "Der Graph wird berechnet …", Foreground = Muted, FontSize = 12 };
        if (kurven.Count == 0) return new TextBlock { Name = "mh-graph-fehlt", Text = "Der Graph dieser Rechnung ist zu aufwendig zum Zeichnen.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        var gv = new GraphView { Name = "mh-graph", Height = 190, Background = Brush.Parse(C("#15171B", "#FFFFFF")), Foreground = Text, Farben = ThemeIsLight ? ["#8A6A00", "#0B7A6F"] : ["#D4A017", "#2BB3A3"] };
        var legende = new WrapPanel();
        var namen = l.Art switch { MatheArt.Ableiten => new[] { "f(x)", "f'(x)" }, MatheArt.Integrieren => ["f(x)", "F(x)"], MatheArt.Gleichung => ["linke Seite", "rechte Seite"], _ => ["vorher", "nachher"] };
        int k = 0, i = 0;
        foreach (var _ in MhGraphTerme(l.Graph))
        {
            if (kurven[i++] is not { } pts) continue;
            gv.Series.Add((namen[Math.Min(k, namen.Length - 1)], pts));
            legende.Children.Add(new TextBlock { Text = "— " + namen[Math.Min(k, namen.Length - 1)], Foreground = Brush.Parse(gv.Farben[k % gv.Farben.Length]), FontSize = 12, Margin = new Thickness(0, 0, 14, 0) });
            k++;
        }
        if (gv.Series.Count == 0) return new TextBlock { Text = "" };
        var gross = new Button { Name = "mh-graph-gross", Content = "Auf der Graphfläche zeigen", FontSize = 12, Padding = new Thickness(10, 4) };
        ToolTip.SetTip(gross, "Legt die Funktionen dieser Rechnung in der Algebra-Liste an"); gross.Click += (_, _) => ProgramRun(MatheKey, () => MhRechnungZeichnen(d, l.Graph));
        return new StackPanel { Spacing = 4, Children = { H("Graph", 13), legende, gv, gross } };
    }

    Control MhProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Spacing = 8, Name = "mh-props" };
        sp.Children.Add(H("Rechenblatt", 13));
        sp.Children.Add(WiBox(d, "title", "mh-titel", "Titel (für den Export)", 200));
        var i = MhAuswahl(d);
        if (i >= 0 && !Defekt(d.List("rechnungen")[i]))
        {
            var r = d.List("rechnungen")[i];
            sp.Children.Add(H("Gewählte Rechnung", 13));
            var art = new ComboBox { Name = "mh-prop-art", HorizontalAlignment = HorizontalAlignment.Stretch, ItemsSource = MhArten.Select(a => a.Label).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(MhArten, a => a.Id == Js(r?["art"]))) };
            art.SelectionChanged += (_, _) => { if (art.SelectedIndex >= 0) ProgramRun(MatheKey, () => MhAendern(d, i, "art", MhArten[art.SelectedIndex].Id)); };
            sp.Children.Add(P("Aufgabenart", Muted, 11)); sp.Children.Add(art);
            TextBox Feld(string name, string feld, string label)
            {
                var t = new TextBox { Name = name, PlaceholderText = label, MaxLength = 100 }; FeldFuellen(t, MhFeld(r, feld), d.ReadOnly);
                var schritt = new LaufenderSchritt(d, feld == "variable" ? "Variable" : "Grenzen");
                FlaechenFeld(t, schritt, () => { var neu = (t.Text ?? "").Trim(); if (d.List("rechnungen").ElementAtOrDefault(i) is { } z && Js(z[feld]) != neu) schritt.Schreibe(x => ((JsonArray)x["rechnungen"]!)[i]![feld] = neu); });
                t.LostFocus += (_, _) => MhRechnungAuffrischen(d); // nur Liste und Rechenweg, damit der Klick, der das Feld verlässt, ankommt
                t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; schritt.Beende(); _mhFokus = name; Show(MatheKey); } };
                return t;
            }
            sp.Children.Add(P("Variable (leer = automatisch)", Muted, 11)); sp.Children.Add(Feld("mh-prop-variable", "variable", "z. B. x oder t"));
            sp.Children.Add(P("Grenzen für ein bestimmtes Integral", Muted, 11));
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Children = { Feld("mh-prop-von", "von", "von"), Pos(Feld("mh-prop-bis", "bis", "bis"), 2) } });
        }
        sp.Children.Add(P("Graphfläche beim Öffnen: x von … bis …", Muted, 11));
        sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Children = { WiBox(d, "graphVon", "mh-graph-von", "x von", 60), Pos(WiBox(d, "graphBis", "mh-graph-bis", "x bis", 60), 2) } });
        return sp;
    }
}
