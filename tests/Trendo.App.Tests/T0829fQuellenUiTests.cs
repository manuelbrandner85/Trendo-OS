using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f (STUDIO-CITE-01): „Recherche mit Quellen“ als Arbeitsfläche. Kein Netz: der Abruf bei Crossref ist ersetzt.</summary>
[Collection("Claude")]
public class T0829fQuellen_Ui
{
    const string K = "quellen-programm";

    static (MainWindow W, string Root, ProgramDocument D) Offen(string vorlage = "beispiel")
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramBand = false;
        w.ProgramNew(K, vorlage); w.Show(K); Until(() => Find<Border>(w, "cite-edit") is { Bounds.Width: > 0 }, "Seite angeordnet");
        return (w, root, w.ProgramActive(K)!);
    }
    static CiteKit.Source Q(ProgramDocument d, string titel) => MainWindow.CiteSources(d).Single(s => s.Title.StartsWith(titel, StringComparison.Ordinal));
    static List<string> Zeilen(MainWindow w) { Pump(); w.UpdateLayout(); return [.. Get<ListBox>(w, "cite-list").GetVisualDescendants().OfType<ListBoxItem>().OrderBy(i => i.Bounds.Y).Select(i => i.GetVisualDescendants().OfType<TextBlock>().ElementAt(1).Text!)]; }
    static string Vorschau(MainWindow w) => (string)Get<SelectableTextBlock>(w, "cite-preview").Tag!;
    static string Datei(string root, string name, string text) { var f = Path.Combine(root, name); File.WriteAllText(f, text, new UTF8Encoding(false)); return f; }
    static void Warte(Task t) { Until(() => t.IsCompleted, "Aufgabe"); t.GetAwaiter().GetResult(); Pump(); }
    static void Waehle(MainWindow w, string titel)
    {
        var it = Get<ListBox>(w, "cite-list").GetVisualDescendants().OfType<ListBoxItem>().Single(i => i.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.StartsWith(titel, StringComparison.Ordinal) == true)); ClickAt(w, At(w, it, 0.3)); Until(() => Vorschau(w).Contains(titel), titel + " gewählt");
    }

    const string Bib = """
        @book{a, title={Grundlagen der Bodenkunde}, author={Müller, Jörg and Weiß, Anna}, year={2019}, publisher={Ackerverlag}, keywords={Boden, Garten}}
        @article{b, title={Mulch im Hausgarten}, author={Çelik, Derya}, year={2021}, journal={Gartenzeitschrift}, volume={12}, pages={3--9}, keywords={Garten}}
        @book{c, title={Grundlagen der Bodenkunde}, author={Müller, Jörg and Weiß, Anna}, year={2019}, note={Zweiter Eintrag}}
        """;

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Sammlungen, Liste und Angaben nebeneinander, schmal untereinander; Arbeitsfläche gemeldet, „Neue Quelle“ ist der eine goldene Knopf")]
    public void Flaeche()
    {
        var (w, _, _) = Offen();
        try
        {
            double X(string n) => At(w, Get<Border>(w, n), 0, 0).X; double Y(string n) => At(w, Get<Border>(w, n), 0, 0).Y;
            Assert.True(X("cite-side") < X("cite-middle") && X("cite-middle") < X("cite-edit")); Assert.NotEmpty(w.ProgramCatalogInspect(K).Item1); w.Show(K); Pump();
            Assert.Equal(["cite-new"], w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && MainWindow.IsGold(b) && b.Name is not ("auftrag-pruefen" or "desk-prompt-go")).Select(b => b.Name));
            Get<ScrollViewer>(w, "cite-scroll").MaxWidth = 700; Until(() => Y("cite-edit") > Y("cite-middle") + 50 && Y("cite-side") > Y("cite-edit"), "untereinander"); Assert.Equal(X("cite-side"), X("cite-middle"), 1);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Suche beim Tippen, Sortieren am Spaltenkopf, Pfeiltasten wählen, Entf entfernt und Strg+Z holt zurück")]
    public void Liste()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            w.CiteImportBib(d, Datei(root, "a.bib", Bib)); w.ProgramRun(K, () => w.CiteMerge(d, Q2(d))); w.ProgramRun(K, () => w.CiteAdd(d, "webseite")); MainWindow.CiteSources(d); w.CiteSet(d, MainWindow.CiteSources(d)[^1].Id, "title", "Äpfel lagern"); w.Show(K);
            Assert.Equal(3, Zeilen(w).Count); Click(w, "cite-sort-titel"); Assert.Equal(["Äpfel lagern", "Grundlagen der Bodenkunde", "Mulch im Hausgarten"], Zeilen(w)); Click(w, "cite-sort-titel"); Assert.Equal(["Mulch im Hausgarten", "Grundlagen der Bodenkunde", "Äpfel lagern"], Zeilen(w));
            Assert.True(w.FocusManager?.GetFocusedElement() is Button { Name: "cite-sort-titel" }); // Tastaturfokus bleibt am Kopf
            var feld = Get<TextBox>(w, "cite-search"); Type(w, "cite-search", "müller"); Assert.Equal(["Grundlagen der Bodenkunde"], Zeilen(w)); Assert.Same(feld, Get<TextBox>(w, "cite-search")); Assert.Equal("1 von 3 Quellen", Get<TextBlock>(w, "cite-count").Text);
            Type(w, "cite-search", "gibtesnicht"); Assert.Contains("Nichts gefunden", Get<TextBlock>(w, "cite-none").Text); Press(w, PhysicalKey.Escape); Assert.Equal(3, Zeilen(w).Count);
            Waehle(w, "Mulch im Hausgarten"); Press(w, PhysicalKey.ArrowDown); Until(() => Vorschau(w).Contains("Grundlagen"), "nächste Quelle"); Press(w, PhysicalKey.Delete); Assert.Equal(2, MainWindow.CiteSources(d).Count); Assert.Contains("Strg+Z", w.ProgramMessage(K));
            Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(3, MainWindow.CiteSources(d).Count); Assert.Equal(3, Zeilen(w).Count);
        }
        finally { w.Close(); }
    }
    static string Q2(ProgramDocument d) => MainWindow.CiteSources(d)[0].Id;

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Tippen im Feld zieht Liste und Vorschau nach, ohne das Feld neu zu bauen; ein Feld ist ein Rückgängig-Schritt; der Stil gilt für alle")]
    public void Felder_und_stile()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            w.ProgramRun(K, () => w.CiteAdd(d, "buch")); w.Show(K); Pump(); var id = MainWindow.CiteSources(d)[0].Id;
            Type(w, "cite-f-authors", "Müller, Jörg; Weiß, Anna"); Press(w, PhysicalKey.Enter); Type(w, "cite-f-title", "Bodenkunde"); Press(w, PhysicalKey.Enter); Type(w, "cite-f-year", "2019"); Press(w, PhysicalKey.Enter); var box = Get<TextBox>(w, "cite-f-publisher"); Type(w, "cite-f-publisher", "Ackerverlag"); Press(w, PhysicalKey.Enter);
            Assert.Equal("Müller, J., & Weiß, A. (2019). Bodenkunde. Ackerverlag.", Vorschau(w)); Assert.Equal(["Bodenkunde"], Zeilen(w)); Assert.Same(box, Get<TextBox>(w, "cite-f-publisher")); Assert.StartsWith("✓ Vollständig", Get<TextBlock>(w, "cite-missing").Text);
            Get<Button>(w, "cite-new").Focus(); Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal("", MainWindow.CiteSources(d)[0].Publisher); Assert.Equal("2019", MainWindow.CiteSources(d)[0].Year); d.Redo(); w.Show(K); Pump();
            var stil = Get<ComboBox>(w, "cite-style"); stil.SelectedIndex = CiteKit.Styles.ToList().FindIndex(s => s.Id.Contains("din", StringComparison.OrdinalIgnoreCase)); Pump(); Assert.Contains("din", d.Text("style"), StringComparison.OrdinalIgnoreCase); Assert.NotEqual("Müller, J., & Weiß, A. (2019). Bodenkunde. Ackerverlag.", Vorschau(w));
            // ohne Jahr: „o. J.“ und ein klarer Hinweis
            d.Set("style", CiteKit.Styles[0].Id, "Stil"); w.CiteSet(d, id, "year", ""); w.Show(K); Pump(); Assert.Contains("(o. J.)", Vorschau(w)); Assert.Contains("Fehlt", Get<TextBlock>(w, "cite-missing").Text); Assert.NotNull(Find<Button>(w, "cite-check-missing"));
            // die gesperrten Wege sagen, was fehlt
            Assert.Null(Find<Button>(w, "cite-open")); w.CiteSet(d, id, "url", "file:///C:/Windows/win.ini"); w.Show(K); Pump(); Click(w, "cite-open"); Assert.Contains("http://", w.ProgramMessage(K)); Assert.Equal(K, w.CurrentView);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Sammlung anlegen, zuordnen, umbenennen, auflösen; Schlagwörter filtern gemeinsam; keine Quelle geht dabei verloren")]
    public void Ordnen()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            w.CiteImportBib(d, Datei(root, "a.bib", Bib)); w.ProgramRun(K, () => w.CiteMerge(d, Q2(d))); w.Show(K); Pump();
            Type(w, "cite-col-new", "Hausarbeit"); Press(w, PhysicalKey.Enter); Until(() => Find<Button>(w, "cite-col-0") is not null, "Sammlung da"); Assert.Equal("0 von 2 Quellen", Get<TextBlock>(w, "cite-count").Text);
            Click(w, "cite-col-all"); Waehle(w, "Mulch"); Click(w, "cite-tab-notizen"); Click(w, "cite-in-0"); Assert.Equal("Hausarbeit", Q(d, "Mulch").Collections); Click(w, "cite-col-0"); Assert.Equal(["Mulch im Hausgarten"], Zeilen(w));
            Type(w, "cite-col-rename", "Bachelorarbeit"); Press(w, PhysicalKey.Enter); Assert.Equal("Bachelorarbeit", Q(d, "Mulch").Collections); Click(w, "cite-col-remove"); Assert.Equal("", Q(d, "Mulch").Collections); Assert.Equal(2, MainWindow.CiteSources(d).Count); Assert.Equal(2, Zeilen(w).Count);
            // Schlagwörter: Garten zeigt beide, zusammen mit Boden nur noch eine
            void Tag(string t) { var b = Get<WrapPanel>(w, "cite-tags").GetVisualDescendants().OfType<ToggleButton>().Single(x => x.Content as string == t || x.GetVisualDescendants().OfType<TextBlock>().Any(y => y.Text == t)); ClickAt(w, At(w, b)); }
            Tag("Garten"); Assert.Equal(2, Zeilen(w).Count); Tag("Boden"); Assert.Equal(["Grundlagen der Bodenkunde"], Zeilen(w)); Tag("Boden"); Tag("Garten");
            Waehle(w, "Mulch"); Click(w, "cite-tab-notizen"); Type(w, "cite-tag-new", "Wasser"); Press(w, PhysicalKey.Enter); Assert.Equal(["Garten", "Wasser"], CiteKit.Lines(Q(d, "Mulch").Tags)); Click(w, "cite-tag-del-0"); Assert.Equal("Wasser", Q(d, "Mulch").Tags);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Doppelte finden und zusammenführen – Zitate, Notizen und angefangene Zitate ziehen mit, Strg+Z stellt alles her")]
    public void Doppelte()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            w.CiteImportBib(d, Datei(root, "a.bib", Bib)); var s = MainWindow.CiteSources(d); w.CiteAddQuote(d, s[0].Id, "Erde ist lebendig.", "12"); w.CiteAddQuote(d, s[2].Id, "Humus speichert Wasser.", "40"); w.CiteSet(d, s[2].Id, "notes", "Ausleihe bis Mai"); w.Show(K); Pump();
            Click(w, "cite-check-dups"); Assert.Equal(2, Zeilen(w).Count); Assert.NotNull(Find<Border>(w, "cite-dup")); var vor = d.Data.ToJsonString(); Click(w, "cite-merge");
            Assert.Equal(2, MainWindow.CiteSources(d).Count); var eins = Q(d, "Grundlagen"); Assert.All(MainWindow.CiteQuotes(d), q => Assert.Equal(eins.Id, q.SourceId)); Assert.Contains("Ausleihe bis Mai", eins.Notes); Assert.Null(Find<Button>(w, "cite-check-dups"));
            Assert.True(d.Undo()); Assert.Equal(vor, d.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f Quellen: offene Felder und angefangene Zitate gehen auf keinem Weg verloren")]
    [InlineData("strg-s")] [InlineData("strg-w")] [InlineData("fenster")] [InlineData("wechsel")] [InlineData("auswahl")] [InlineData("export")] [InlineData("reiter")]
    public void Offenes_feld(string weg)
    {
        var (w, root, d) = Offen(); var zu = false;
        try
        {
            w.AutoSaveDocs = weg is "strg-w" or "fenster"; if (weg == "wechsel") { w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); d = w.ProgramActive(K)!; }
            var id = MainWindow.CiteSources(d).First(s => Vorschau(w).Contains(s.Title)).Id; Click(w, "cite-tab-zitate"); Type(w, "cite-q-text", "Halb getipptes Zitat"); Click(w, "cite-tab-angaben"); Type(w, "cite-f-title", "Noch im Feld");
            string T(ProgramDocument x) => MainWindow.CiteSources(x).Single(s => s.Id == id).Title; string E(ProgramDocument x) => x.Data["drafts"]![id]!["text"]!.ToString();
            switch (weg)
            {
                case "strg-s": Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(K)); var l = ProgramDocument.Load(d.Path!); Assert.Equal(("Noch im Feld", "Halb getipptes Zitat"), (T(l), E(l))); break;
                case "strg-w": Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Equal("Noch im Feld", T(ProgramDocument.Load(d.Path!))); break;
                case "fenster": zu = true; w.Close(); Pump(); Assert.Equal("Noch im Feld", T(ProgramDocument.Load(d.Path!))); break;
                case "wechsel": Click(w, "prog-tab-0"); Assert.NotSame(d, w.ProgramActive(K)); Assert.Equal("Noch im Feld", T(d)); Assert.DoesNotContain(MainWindow.CiteSources(w.ProgramActive(K)!), s => s.Title == "Noch im Feld"); Assert.DoesNotContain("Noch im Feld", Vorschau(w)); break;
                case "auswahl": Press(w, PhysicalKey.Escape); Type(w, "cite-f-title", "Noch im Feld"); var andere = MainWindow.CiteSources(d).First(s => s.Id != id); var name = andere.Title; Waehle(w, name[..Math.Min(12, name.Length)]); Assert.Equal("Noch im Feld", T(d)); Assert.Equal(name, MainWindow.CiteSources(d).Single(s => s.Id == andere.Id).Title); break;
                case "export": w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().First(m => m.Name == "menu-prog-export-txt").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Pump(); Assert.Contains("Noch im Feld", File.ReadAllText(w.ProgramMessage(K)!["Exportiert: ".Length..].Trim())); break;
                default: Click(w, "cite-tab-zitate"); Assert.Equal("Noch im Feld", T(d)); Assert.Equal("Halb getipptes Zitat", Get<TextBox>(w, "cite-q-text").Text); Click(w, "cite-q-add"); Assert.Contains(MainWindow.CiteQuotes(d), q => q.Text == "Halb getipptes Zitat"); Assert.Equal("", Get<TextBox>(w, "cite-q-text").Text ?? ""); break;
            }
        }
        finally { w.AutoSaveDocs = false; if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: der DOI-Abruf gehört zu seinem Dokument – abbrechen ändert nichts, Schließen beendet ihn, beim Reiterwechsel landet er im richtigen")]
    public void Doi_gehoert_zum_dokument()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            var json = Encoding.UTF8.GetBytes("""{"status":"ok","message":{"type":"journal-article","title":["Deep learning"],"author":[{"given":"Yann","family":"LeCun"}],"issued":{"date-parts":[[2015]]},"container-title":["Nature"],"DOI":"10.1038/nature14539"}}""");
            TaskCompletionSource<(string, byte[], Uri)> ant = new(); w.CiteFetchOverride = _ => ant.Task; var vor = d.Data.ToJsonString();
            Type(w, "cite-p-doi", "10.1038/nature14539"); Press(w, PhysicalKey.Enter); Until(() => Find<Button>(w, "cite-doi-cancel") is { IsEffectivelyVisible: true }, "läuft"); Click(w, "cite-doi-cancel"); Until(() => w.ProgramMessage(K)?.StartsWith("Abruf abgebrochen") == true, "abgebrochen"); Assert.Equal(vor, d.Data.ToJsonString()); Assert.Equal("10.1038/nature14539", Get<TextBox>(w, "cite-p-doi").Text);
            // anderes Dokument im Vordergrund: die Quelle kommt trotzdem ins richtige
            ant = new(); var lauf = w.CiteFromDoiAsync(d, "10.1038/nature14539"); var zwei = w.ProgramNew(K, "leer"); w.Show(K); Pump(); ant.SetResult(("application/json", json, new Uri("https://api.crossref.org/works/10.1038%2Fnature14539"))); Warte(lauf);
            Assert.Single(MainWindow.CiteSources(d)); Assert.Empty(MainWindow.CiteSources(zwei)); Assert.DoesNotContain("Crossref", w.ProgramMessage(K) ?? ""); Assert.StartsWith("Crossref", MainWindow.CiteSources(d)[0].Origin);
            // geschlossen: nichts mehr hineinschreiben, kein Erfolg
            ant = new(); var weg = w.CiteFromDoiAsync(zwei, "10.1038/nature14539"); w.ProgramClose(K, 1); w.Show(K); Warte(weg); ant.TrySetResult(("application/json", json, new Uri("https://api.crossref.org/"))); Pump(); Assert.Empty(MainWindow.CiteSources(zwei)); Assert.DoesNotContain("übernommen", w.ProgramMessage(K) ?? "");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Angaben der KI bleiben als ungeprüft sichtbar, bis die Person sie bestätigt; erfundene Herkunft lehnt Trendo ab")]
    public void Ki_angaben()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            var check = MainWindow.Programs[K].KiCheck!; JsonObject Mit(string origin) => new() { ["style"] = "apa", ["sources"] = new JsonArray(new JsonObject { ["id"] = "q1", ["kind"] = "buch", ["authors"] = "Muster, Max", ["title"] = "Vielleicht erfunden", ["year"] = "2020", ["publisher"] = "X", ["origin"] = origin }), ["quotes"] = new JsonArray() };
            Assert.NotNull(check(d.Data, Mit(""))); Assert.NotNull(check(d.Data, Mit("Crossref · api.crossref.org"))); Assert.NotNull(check(d.Data, Mit("KI · von dir geprüft am 01.01.2026"))); Assert.Null(check(d.Data, Mit("KI · aus dem Gespräch")));
            d.Edit("KI", x => { foreach (var (k, v) in Mit("KI · aus dem Gespräch")) x[k] = v?.DeepClone(); }); w.Show(K); Pump();
            Assert.Contains("ungeprüft", Seen(Get<Border>(w, "cite-ki"))); Click(w, "cite-check-ki"); Assert.Contains("Von der KI", Seen(Get<ListBox>(w, "cite-list"))); Click(w, "cite-ki-ok");
            Assert.Contains("von dir geprüft am", MainWindow.CiteSources(d)[0].Origin); Assert.Null(Find<Border>(w, "cite-ki")); Assert.Null(Find<Button>(w, "cite-check-ki")); Assert.Contains("von dir geprüft", Get<TextBlock>(w, "cite-origin").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: Anhänge – anhängen, fehlende benennen, Netzpfade und Programme nie öffnen, Entfernen lässt die Datei liegen")]
    public void Anhaenge()
    {
        var (w, root, d) = Offen();
        try
        {
            var f = Datei(root, "aufsatz.txt", "Text"); w.PickOverride = _ => Task.FromResult<string[]?>([f]); Click(w, "cite-tab-anhaenge"); Click(w, "cite-file-add"); Until(() => Find<Button>(w, "cite-file-open-0") is { IsEnabled: true }, "angehängt");
            Click(w, "cite-file-add"); Until(() => w.ProgramMessage(K)?.Contains("hängt schon") == true, "nicht doppelt");
            var exe = Datei(root, "boese.exe", "MZ"); w.PickOverride = _ => Task.FromResult<string[]?>([exe]); Click(w, "cite-file-add"); Until(() => w.ProgramMessage(K)?.Contains("PDF, Text") == true, "Programme abgelehnt");
            var id = MainWindow.CiteSources(d).First(s => s.Files.Length > 0).Id; w.CiteSet(d, id, "files", f + "\n" + Path.Combine(root, "weg.pdf") + "\n" + exe + "\n\\\\rechner\\freigabe\\x.pdf"); w.Show(K); Pump();
            Assert.Contains("nicht gefunden", Get<TextBlock>(w, "cite-file-problem-1").Text); Assert.Contains("diese Art", Get<TextBlock>(w, "cite-file-problem-2").Text); Assert.Contains("nicht auf diesem Rechner", Get<TextBlock>(w, "cite-file-problem-3").Text);
            for (var i = 1; i < 4; i++) Assert.False(Get<Button>(w, "cite-file-open-" + i).IsEnabled); Assert.Throws<InvalidOperationException>(() => w.CiteOpenFile(exe));
            Click(w, "cite-file-del-0"); Assert.True(File.Exists(f)); Assert.DoesNotContain(f, MainWindow.CiteSources(d).Single(s => s.Id == id).Files);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: ein altes Dokument lädt unverändert und bleibt beim Ansehen, wie es ist; alle fünf Ausgaben gehen; kaputte Werte machen nichts kaputt")]
    public void Altes_dokument()
    {
        var (w, root, _) = Offen();
        try
        {
            var alt = JsonNode.Parse("""{"style":"harvard","claim":"Mulchen spart Wasser.","sources":[{"id":"q1","kind":"buch","authors":"Muster, Erika","title":"Der Garten","year":"2020","publisher":"Grün","place":"Köln","edition":"2"},{"id":"q2","kind":"webseite","authors":"{Umweltamt}","title":"Regenwasser","url":"https://example.org/regen","accessed":"2026-01-05"}],"quotes":[{"id":"z1","sourceId":"q1","text":"Gießen","page":"5","note":""}]}""")!.AsObject();
            var f = Path.Combine(root, "alt.tdoc"); new ProgramDocument("STUDIO-CITE-01", "Alt", alt).Save(f); var d = w.ProgramOpen(K, f); w.Show(K); Pump(); var stand = d.Data.ToJsonString();
            Assert.Equal(2, Zeilen(w).Count); foreach (var t in new[] { "zitate", "notizen", "anhaenge", "angaben" }) Click(w, "cite-tab-" + t); foreach (var v in new[] { "verzeichnis", "zitate", "liste" }) Click(w, "cite-view-" + v); Assert.Equal(stand, d.Data.ToJsonString()); Assert.False(d.Dirty);
            foreach (var (n, muss) in new[] { ("md", "Der Garten"), ("txt", "Der Garten"), ("bib", "@book"), ("ris", "TY  - BOOK"), ("csl", "\"type\"") }) { var z = Path.Combine(root, "aus." + n); MainWindow.Programs[K].Exports.Single(x => x.Name == n).Write(d, z); Assert.Contains(muss, File.ReadAllText(z)); }
            d.Edit("kaputt", x => { x["sources"] = new JsonArray(1, null, "x", new JsonObject { ["id"] = 7, ["kind"] = "unsinn", ["title"] = new string('W', 5000), ["year"] = new JsonArray() }); x["quotes"] = "nein"; x["collections"] = 3; x["drafts"] = 4; }); w.Show(K); Pump(); Assert.NotNull(Find<Grid>(w, "cite-work")); foreach (var t in new[] { "zitate", "notizen", "anhaenge" }) if (Find<ToggleButton>(w, "cite-tab-" + t) is not null) Click(w, "cite-tab-" + t);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f Quellen: 3000 Quellen – die Seite steht in unter 2 Sekunden, gebaut werden nur die sichtbaren Zeilen")]
    public void Viele()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            d.Edit("viele", x => x["sources"] = new JsonArray([.. Enumerable.Range(0, 3000).Select(i => (JsonNode)new JsonObject { ["id"] = "q" + i, ["kind"] = "buch", ["authors"] = $"Name{i}, Vor", ["title"] = "Titel " + i, ["year"] = (1900 + i % 120).ToString(), ["publisher"] = "V" })]));
            w.Show(K); Pump(); var t = System.Diagnostics.Stopwatch.StartNew(); w.Show(K); Pump(); w.UpdateLayout(); t.Stop(); Assert.True(t.ElapsedMilliseconds < 2000, $"{t.ElapsedMilliseconds} ms"); TestContext.Current.SendDiagnosticMessage($"3000 Quellen: {t.ElapsedMilliseconds} ms");
            Assert.Equal(3000, Get<ListBox>(w, "cite-list").ItemCount); Assert.InRange(Get<ListBox>(w, "cite-list").GetVisualDescendants().OfType<ListBoxItem>().Count(), 5, 80);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f Quellen: in jedem Stil und Design bedienbar – jedes Element hat einen Namen, Text mindestens 4,5 : 1 (Bilder zum Ansehen)")]
    [InlineData("style-trendo", "theme-dunkel")] [InlineData("style-trendo", "theme-hell")] [InlineData("style-windows", "theme-hell")] [InlineData("style-mac", "theme-hell")] [InlineData("style-linux", "theme-dunkel")]
    public void Stile(string stil, string design)
    {
        var (w0, _, root) = Ui.Open(); Directory.CreateDirectory(root); var w = w0;
        try
        {
            w = Look(Look(w0, stil), design); w.Width = 1600; w.Height = 1000; var n = stil[6..] + "-" + design[6..]; w.ProgramBand = false;
            w.ProgramNew(K, "leer"); w.Show(K); Get<Button>(w, "cite-new"); if (Find<Border>(w, "splash") is { } start) { start.Transitions = null; start.IsVisible = false; } // Startbild der Hülle verdeckt sonst die Aufnahme
            Bild(w, "quellen-leer-" + n); Barrierefrei(w, "cite-work", "leer");
            w.ProgramNew(K, "beispiel"); var d = w.ProgramActive(K)!; w.CiteImportBib(d, Datei(root, "zotero.bib", Bib)); w.CiteCollectionAdd(d, "Hausarbeit Garten"); w.CiteInCollection(d, MainWindow.CiteSources(d)[0].Id, "Hausarbeit Garten", true);
            w.Show(K); Click(w, "cite-col-all"); Bild(w, "quellen-angaben-" + n); Barrierefrei(w, "cite-work", "Angaben");
            Click(w, "cite-tab-zitate"); Bild(w, "quellen-zitate-" + n); Barrierefrei(w, "cite-work", "Zitate"); Click(w, "cite-tab-notizen"); Bild(w, "quellen-notizen-" + n); Barrierefrei(w, "cite-work", "Notizen");
            Click(w, "cite-tab-anhaenge"); Click(w, "cite-view-verzeichnis"); Bild(w, "quellen-verzeichnis-" + n); Barrierefrei(w, "cite-work", "Verzeichnis"); Click(w, "cite-view-zitate"); Bild(w, "quellen-allezitate-" + n); Barrierefrei(w, "cite-work", "Alle Zitate");
            Click(w, "cite-view-liste"); Click(w, "cite-tab-angaben"); w.Width = 1180; w.Height = 760; w.Show(K); Pump(); Bild(w, "quellen-klein-" + n); Barrierefrei(w, "cite-work", "klein"); Get<ScrollViewer>(w, "cite-scroll").Width = 700; Pump(); Assert.Single(Get<Grid>(w, "cite-work").ColumnDefinitions); Bild(w, "quellen-schmal-" + n); Barrierefrei(w, "cite-work", "schmal");
        }
        finally { try { w = Look(Look(w, "style-trendo"), "theme-dunkel"); } catch (InvalidOperationException) { } w.Close(); }
    }
}
