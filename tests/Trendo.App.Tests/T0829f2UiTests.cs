using System.Collections;
using System.Reflection;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f2: Befunde der Abnahme zu „Recherche mit Quellen“ und „Bilder mit KI“ auf der Oberfläche und auf dem KI-Weg. Kein Netz, keine Bild-KI.</summary>
[Collection("Claude")]
public class T0829f2_Ui
{
    const string K = "quellen-programm", B = "bild-ki-programm";

    static (MainWindow W, string Root, ProgramDocument D) Offen(string vorlage = "beispiel", string key = K)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1600; w.ProgramBand = false;
        w.ProgramNew(key, vorlage); w.Show(key); Pump(); return (w, root, w.ProgramActive(key)!);
    }
    static List<CiteKit.Source> S(ProgramDocument d) => MainWindow.CiteSources(d);
    static string Datei(string root, string name, string text) { var f = Path.Combine(root, name); File.WriteAllText(f, text, new UTF8Encoding(false)); return f; }
    static void Setze(TextBox b, string text) { b.BringIntoView(); b.Focus(); b.Text = text; Pump(); }
    static JsonObject Q(string id, string titel, params (string, string)[] mehr) { var o = new JsonObject { ["id"] = id, ["kind"] = "buch", ["title"] = titel }; foreach (var (k, v) in mehr) o[k] = v; return o; }

    // ---------------- Doppelte ----------------

    static void Zwillinge(ProgramDocument d) => d.Edit("Zwillinge", x =>
    {
        x["sources"] = new JsonArray(Q("a", "Gärten und Böden", ("authors", "Muster, Erika"), ("year", "2024"), ("doi", "10.1234/x"), ("publisher", "Grünverlag"), ("place", "Musterstadt"), ("tags", "Boden"), ("notes", "Ausleihe bis Mai"), ("files", @"C:\a.pdf"), ("collections", "Einleitung")),
            Q("b", "Gärten", ("authors", "Muster, E."), ("year", "2024"), ("doi", "10.1234/X"), ("publisher", "Verlag Grün"), ("tags", "Garten"), ("notes", "Gut erklärt"), ("files", @"C:\b.pdf"), ("collections", "Hauptteil"), ("origin", "Datei „b.bib“")));
        x["quotes"] = new JsonArray(new JsonObject { ["id"] = "z1", ["source"] = "a", ["text"] = "Erde lebt.", ["page"] = "3", ["note"] = "n1" }, new JsonObject { ["id"] = "z2", ["source"] = "b", ["text"] = "Humus.", ["page"] = "4", ["note"] = "n2" });
        x["drafts"] = new JsonObject { ["a"] = new JsonObject { ["text"] = "Erster Entwurf", ["page"] = "7" }, ["b"] = new JsonObject { ["text"] = "Zweiter Entwurf", ["page"] = "40", ["note"] = "für Kapitel 2" } };
    });

    [AvaloniaFact(DisplayName = "T-0829f2 Doppelte: Unterschiede werden gezeigt, die Person wählt; nichts geht verloren; „Getrennt lassen“ ändert nichts; Strg+Z stellt alles her")]
    public void Zusammenfuehren_mit_wahl()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            Zwillinge(d); w.Show(K); Pump(); var vor = d.Data.ToJsonString(); Click(w, "cite-merge"); Assert.Equal(vor, d.Data.ToJsonString());
            var wahl = Get<StackPanel>(w, "cite-merge-choice"); var texte = string.Join("\n", wahl.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)); foreach (var t in new[] { "Grünverlag", "Verlag Grün", "Gärten und Böden", "Muster, E.", "Titel", "Verlag" }) Assert.Contains(t, texte);
            Bild(w, "quellen-zusammenfuehren"); Assert.Null(Find<Button>(w, "cite-merge")); Barrierefrei(w, "cite-work", "Auswahl"); Assert.All(wahl.GetVisualDescendants().OfType<RadioButton>(), r => Assert.Contains(": ", AutomationProperties.GetName(r)));
            Click(w, "cite-merge-cancel"); Assert.Equal(vor, d.Data.ToJsonString()); Assert.Null(Find<StackPanel>(w, "cite-merge-choice"));
            Click(w, "cite-merge"); Click(w, "cite-m-publisher-1"); Click(w, "cite-merge-do");
            var e = Assert.Single(S(d)); Assert.Equal(("Gärten und Böden", "Verlag Grün", "Musterstadt"), (e.Title, e.Publisher, e.Place));
            foreach (var t in new[] { "Ausleihe bis Mai", "Gut erklärt", "Verlag: Grünverlag", "Titel: Gärten\n", "Autorin / Autor: Muster, E." }) Assert.Contains(t, e.Notes + "\n"); Assert.Contains("b.bib", e.Origin);
            Assert.Equal(["Boden", "Garten"], CiteKit.Lines(e.Tags)); Assert.Equal(["Einleitung", "Hauptteil"], CiteKit.Lines(e.Collections).Order()); Assert.Equal([@"C:\a.pdf", @"C:\b.pdf"], CiteKit.Lines(e.Files));
            Assert.Equal([("Erde lebt.", "3", "n1"), ("Humus.", "4", "n2")], MainWindow.CiteQuotes(d).Select(q => (q.Text, q.Page, q.Note))); Assert.All(MainWindow.CiteQuotes(d), q => Assert.Equal(e.Id, q.SourceId));
            var entwurf = d.Data["drafts"]![e.Id]!.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); foreach (var t in new[] { "Erster Entwurf", "Zweiter Entwurf", "7", "40", "für Kapitel 2" }) Assert.Contains(t, entwurf);
            Assert.True(d.Undo()); Assert.Equal(vor, d.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f2 Doppelte: zwei Editorials verschiedener Zeitschriften werden nie als doppelt angeboten")]
    public void Editorials()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            w.CiteImportBib(d, Datei(root, "e.bib", "@article{a, title={Editorial}, author={Adam, Anna}, year={2020}, journal={Nature}, volume={1}, pages={1--2}}\n@article{b, title={Editorial}, author={Cohn, Carl}, year={2020}, journal={Science}, volume={99}, pages={7--8}}\n"));
            w.Show(K); Pump(); Assert.Null(Find<Button>(w, "cite-check-dups")); Assert.Null(Find<Button>(w, "cite-merge")); Assert.Throws<InvalidOperationException>(() => w.CiteMerge(d, S(d)[0].Id)); Assert.Equal(2, S(d).Count);
        }
        finally { w.Close(); }
    }

    // ---------------- Kürzung ----------------

    [AvaloniaFact(DisplayName = "T-0829f2 lange Texte: Notiz, Feld und Zitat werden ganz gespeichert; über der Grenze bleibt der Text im Feld und Trendo sagt es; eingelesene lange Notizen bleiben beim Tippen ganz")]
    public void Nie_still_kuerzen()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            w.ProgramRun(K, () => w.CiteAdd(d, "buch")); w.Show(K); Pump(); var id = S(d)[0].Id; var lang = string.Concat(Enumerable.Range(0, 3000).Select(i => $"Satz {i:0000}. ")).Trim();
            Setze(Get<TextBox>(w, "cite-f-title"), lang[..9000]); Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Equal(lang[..9000].Trim(), S(d)[0].Title); w.CiteSet(d, id, "title", "Kurz"); w.Show(K); Pump();
            Click(w, "cite-tab-notizen"); Setze(Get<TextBox>(w, "cite-notes"), lang); Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Equal(lang, S(ProgramDocument.Load(d.Path!))[0].Notes);
            // über der Grenze: abgelehnt, nichts gekürzt, der Text steht noch da, nicht als gespeichert gemeldet
            var zuLang = new string('x', 250_000); Setze(Get<TextBox>(w, "cite-notes"), zuLang); Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Equal(lang, S(d)[0].Notes); Assert.Equal(zuLang, Get<TextBox>(w, "cite-notes").Text); Assert.Contains("zu lang", Meldung(w));
            Setze(Get<TextBox>(w, "cite-notes"), lang); Pump();
            // Schlagwort und Sammlung: nicht still auf 80 Zeichen
            var wort = new string('w', 150); Type(w, "cite-tag-new", wort); Press(w, PhysicalKey.Enter); Assert.Equal(wort, S(d)[0].Tags); var zuViel = new string('v', 500); Type(w, "cite-tag-new", zuViel); Press(w, PhysicalKey.Enter); Until(() => Meldung(w).Contains("zu lang"), "gemeldet"); Assert.Equal(wort, S(d)[0].Tags); Assert.Equal(zuViel, Get<TextBox>(w, "cite-tag-new").Text); Press(w, PhysicalKey.Escape);
            Click(w, "cite-tab-zitate"); Setze(Get<TextBox>(w, "cite-q-text"), lang); Type(w, "cite-q-page", "12–15, 20–22 und die Tafeln im Anhang ab Seite 400"); Click(w, "cite-q-add"); var q = Assert.Single(MainWindow.CiteQuotes(d)); Assert.Equal((lang, "12–15, 20–22 und die Tafeln im Anhang ab Seite 400"), (q.Text, q.Page));
            // eingelesen und danach ein Zeichen getippt
            var sehrLang = string.Concat(Enumerable.Repeat(lang + " ", 8)).Trim(); Assert.True(sehrLang.Length > 250_000); w.CiteImportRis(d, Datei(root, "x.ris", "TY  - BOOK\r\nTI  - Importiert\r\nN1  - " + sehrLang + "\r\nKW  - " + wort + "\r\nER  - \r\n")); var neu = S(d)[^1]; Assert.Equal((sehrLang, wort), (neu.Notes, neu.Tags));
            w.CiteSet(d, neu.Id, "notes", "!" + sehrLang[1..]); Assert.Equal("!" + sehrLang[1..], S(d)[^1].Notes); Assert.Throws<InvalidOperationException>(() => w.CiteSet(d, neu.Id, "notes", "!!" + sehrLang)); Assert.Equal(sehrLang.Length, S(d)[^1].Notes.Length);
        }
        finally { w.Close(); }
    }
    static string Meldung(MainWindow w) { Pump(); return string.Join(" ", w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text?.Contains("zu lang") == true).Select(t => t.Text)); }

    [AvaloniaFact(DisplayName = "T-0829f2 Bilder: lange Beschreibung und „Nicht im Bild“ stehen ganz im Nachweis; über der Grenze wird nicht gemalt und der Text bleibt")]
    public void Bilder_texte()
    {
        var gemalt = 0; MainWindow.ImageAiOverride = (_, seed, png, _, _) => { gemalt++; T0829fBilder_Ui.Png(png, seed, 32, 32); return Task.FromResult(true); }; var (w, _, d) = Offen("leer", B);
        try
        {
            var lang = string.Join(", ", Enumerable.Range(0, 250).Select(i => "Apfelbaum " + i)); Assert.InRange(lang.Length, 3000, 4000);
            d.Edit("x", x => { x["prompt"] = lang; x["negative"] = lang; x["count"] = "1"; }); var t = w.ImgGenerate(d); Until(() => t.IsCompleted, "gemalt"); Assert.True(gemalt > 0, w.ProgramMessage(B)); var p = ImageAiKit.ReadProvenance(d.List("images")[0]!.ToString())!; Assert.Equal((lang, lang), (p.Prompt, p.Negative));
            var vorher = gemalt; foreach (var feld in new[] { "prompt", "negative" }) { d.Set(feld, lang + lang, "x"); t = w.ImgGenerate(d); Until(() => t.IsCompleted, "abgelehnt"); Assert.Contains("zu lang", w.ProgramMessage(B)); Assert.Equal(lang + lang, d.Text(feld)); d.Set(feld, "Garten", "x"); }
            Assert.Equal(vorher, gemalt);
        }
        finally { MainWindow.ImageAiOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f2 Kinderprofil: „Bilder mit KI“ verhält sich wie die anderen Bildprogramme – malen geht, gesperrte Inhalte nicht")]
    public void Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root); var gemalt = 0;
        MainWindow.ImageAiOverride = (_, seed, png, _, _) => { gemalt++; T0829fBilder_Ui.Png(png, seed, 32, 32); return Task.FromResult(true); };
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")); w.Show(); Pump();
        try
        {
            Assert.False(Rbac.Has(w.CurrentPrincipal, Permission.ManageSoftware)); var d = w.ProgramNew(B, "leer"); w.Show(B); d.Edit("x", x => { x["prompt"] = "Ein Garten"; x["count"] = "1"; }); var t = w.ImgGenerate(d); Until(() => t.IsCompleted, "gemalt"); Assert.True(gemalt > 0, w.ProgramMessage(B)); var vorher = gemalt;
            d.Set("prompt", "nackte Frau", "x"); Assert.NotNull(ImageAiKit.Blocked(d.Text("prompt"))); t = w.ImgGenerate(d); Until(() => t.IsCompleted, "abgelehnt"); Assert.Equal(vorher, gemalt); Assert.Contains("malt Trendo nicht", w.ProgramMessage(B));
        }
        finally { MainWindow.ImageAiOverride = null; w.Close(); }
    }

    // ---------------- KI ----------------

    [AvaloniaFact(DisplayName = "T-0829f2 KI-Weg: Zitate und Notizen der Person ändert oder löscht die KI nicht; andere Schreibweisen, Listen und doppelte Kennungen fallen auf; ein KI-Zitat mit Kennwort geht")]
    public async Task Ki_weg()
    {
        using var l = new T0829fKiWege_Ui.Lauf(K); var d = l.D; var ids = S(d).Select(s => s.Id).ToList(); var zitat = MainWindow.CiteQuotes(d)[0]; l.W.CiteSet(d, ids[1], "notes", "Meine Notiz"); l.W.Show(K); Pump();
        JsonObject Z(string text, string note, string id = "neu", string? quelle = null) => new() { ["id"] = id, ["source"] = quelle ?? ids[0], ["text"] = text, ["page"] = "12", ["note"] = note };
        await l.Nein(() => l.Setze("quotes/0", Z("Gefälscht", "KIT-Archiv, Karlsruhe", zitat.Id)), "Wortlaut"); await l.Nein(() => l.Setze("quotes/0/text", ""), "geleert"); await l.Nein(() => l.Setze("quotes/0/note", "KI: anders"), "Notiz"); await l.Nein(() => l.Setze("quotes/0/page", "99"), "Seite"); await l.Nein(() => l.Weg("quotes/0"), "gelöscht"); await l.Nein(() => l.Setze("quotes", new JsonArray()), "alle weg");
        await l.Nein(() => l.Setze("quotes/1", Z("Neu", "KInderbuch-Kapitel")), "KInderbuch"); await l.Nein(() => l.Setze("quotes/1", Z("Neu", "KI", zitat.Id)), "Kennung doppelt"); Assert.False((await l.Setze("quotes/1", Z("Neu", "KI: Vorschlag"))).Nein); Assert.Equal(2, MainWindow.CiteQuotes(d).Count);
        await l.Nein(() => l.Weg("sources/1"), "Quelle mit Notiz"); await l.Nein(() => l.Weg("sources/0"), "Quelle mit Zitat"); await l.Nein(() => l.Setze("sources", new JsonArray()), "alle Quellen");
        foreach (var (pfad, wert) in new (string, JsonNode)[] { ("sources/0/Origin", "Crossref"), ("sources/0/Files", @"C:\Windows\win.ini"), ("sources/0/notes", new JsonArray("a")), ("sources/0/files", new JsonArray(@"C:\x.pdf")), ("Sources", new JsonArray()), ("sources/0/url", @"\\server\frei") }) await l.Nein(() => l.Setze(pfad, wert), pfad);
        await l.Nein(() => l.Setze("sources/3", Q(ids[0], "Zwilling", ("origin", "KI"))), "Kennung der Quelle"); Assert.False((await l.Setze("sources/3", Q("q-neu", "Vorschlag", ("origin", "KI")))).Nein);
        foreach (var o in new[] { "KI · von dir gepru\u0308ft", "KI · von dir ge\u00ADprüft", "KI-frei, von Hand eingetragen", "KI · Crossref · abgerufen" }) await l.Nein(() => l.Setze("sources/3", Q("q-neu", "Vorschlag 2", ("origin", o))), o);
        await l.NurPerson(async () => { var t = l.W.KiSchrittAusfuehren(K, () => l.W.CiteMerge(d, ids[0])); Until(() => t.IsCompleted, "Schritt"); return (true, await t ?? ""); }, "Zusammenführen");
    }

    [AvaloniaFact(DisplayName = "T-0829f2 KI-Weg: ein eingelesener Stand ohne Kennzeichen kommt nicht über die Berichtigung der Person zurück")]
    public void Importstand()
    {
        using var l = new T0829fKiWege_Ui.Lauf(K, "leer"); var (w, d) = (l.W, l.D); w.CiteImportBib(d, Datei(l.Root, "a.bib", "@book{a, title={Falscher Titel}, author={Muster, Erika}, year={2020}}")); var import = S(d)[0]; var alt = d.Data["sources"]![0]!.DeepClone();
        w.CiteSet(d, import.Id, "title", "Richtiger Titel"); var vor = d.Data.ToJsonString();
        foreach (var weg in new Action[] { () => d.Edit("KI", x => x["sources"]![0] = alt.DeepClone()), () => { w.CiteSet(d, import.Id, "title", "Falscher Titel"); d.Edit("KI", x => x["sources"]![0] = alt.DeepClone()); } }) { var t = w.KiSchrittAusfuehren(K, weg); Until(() => t.IsCompleted, "Schritt"); Assert.NotNull(t.Result); Assert.Equal(vor, d.Data.ToJsonString()); }
        w.ProgramRun(K, () => w.CiteRemove(d, import.Id)); var weg2 = w.KiSchrittAusfuehren(K, () => d.Edit("KI", x => ((JsonArray)x["sources"]!).Add(alt.DeepClone()))); Until(() => weg2.IsCompleted, "Schritt"); Assert.NotNull(weg2.Result); Assert.Empty(S(d));
    }

    // ---------------- fremde Dateien ----------------

    [AvaloniaFact(DisplayName = "T-0829f2 fremde Datei mit doppelten und fehlenden Kennungen: jede Ansicht geht auf, alles ist da, Trendo sagt, was es gerichtet hat")]
    public void Fremde_datei()
    {
        var (w, root, _) = Offen();
        try
        {
            var doc = new JsonObject { ["style"] = "apa", ["sources"] = new JsonArray(Q("q1", "Erste"), Q("q1", "Zweite"), Q("", "Dritte"), new JsonObject { ["id"] = "q4", ["kind"] = "buch", ["title"] = "Vierte", ["year"] = 2024, ["tags"] = new JsonArray("a", "b") }), ["quotes"] = new JsonArray(new JsonObject { ["id"] = "z", ["source"] = "q1", ["text"] = "hallo" }, new JsonObject { ["id"] = "z", ["source"] = "q1", ["text"] = "welt" }) };
            var p = Path.Combine(root, "fremd.tdoc"); new ProgramDocument("STUDIO-CITE-01", "Fremd", doc).Save(p); var d = w.ProgramOpen(K, p); w.Show(K); Pump();
            Assert.Equal(["Erste", "Zweite", "Dritte", "Vierte"], S(d).Select(s => s.Title)); Assert.Equal(4, S(d).Select(s => s.Id).Distinct().Count()); Assert.Equal(["hallo", "welt"], MainWindow.CiteQuotes(d).Select(q => q.Text)); Assert.All(MainWindow.CiteQuotes(d), q => Assert.Equal(S(d)[0].Id, q.SourceId)); Assert.Equal(("2024", "a\nb"), (S(d)[3].Year, S(d)[3].Tags));
            Bild(w, "quellen-gerichtet"); Barrierefrei(w, "cite-work", "Hinweis"); Assert.Contains("Kennung", string.Join(" ", Get<Border>(w, "cite-gerichtet").GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text)));
            foreach (var v in new[] { "zitate", "verzeichnis", "liste" }) { Click(w, "cite-view-" + v); Assert.NotNull(Find<Grid>(w, "cite-work")); } Click(w, "cite-gerichtet-ok"); Assert.Null(Find<Border>(w, "cite-gerichtet"));
            // nach Speichern und Öffnen ist nichts mehr zu richten
            d.Save(p); var l = ProgramDocument.Load(p); Assert.Equal(S(d).Select(s => s.Id), S(l).Select(s => s.Id));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f2 Einlesen läuft im Hintergrund: die Oberfläche bleibt frei, das Ergebnis landet im richtigen Dokument, Schließen beendet es")]
    public void Einlesen_im_hintergrund()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            var f = Datei(root, "bombe.bib", string.Concat(Enumerable.Repeat("@comment{\n", 60_000)) + "\n@book{gut, title={Ein gutes Buch}}"); w.PickOverride = _ => Task.FromResult<string[]?>([f]);
            var uhr = System.Diagnostics.Stopwatch.StartNew(); Click(w, "cite-empty-file"); Assert.True(uhr.ElapsedMilliseconds < 5000, uhr.Elapsed.ToString()); Until(() => S(d).Count == 1, "eingelesen"); Assert.Equal("Ein gutes Buch", S(d)[0].Title); Assert.Contains("1 Quelle aus BibTeX", w.ProgramMessage(K));
            // ein anderes Dokument liegt vorn
            File.WriteAllText(f, string.Concat(Enumerable.Range(0, 4000).Select(i => $"@book{{k{i}, title={{Buch {i}}}}}\n"))); Click(w, "cite-new"); Pump(); var t = w.CiteImportFileAsync(d, f); var zwei = w.ProgramNew(K, "leer"); w.Show(K); Until(() => t.IsCompleted, "fertig"); Assert.Equal(4001, S(d).Count); Assert.Empty(S(zwei));
            t = w.CiteImportFileAsync(zwei, f); w.ProgramClose(K, 1); w.Show(K); Until(() => t.IsCompleted, "beendet"); Assert.Equal(0, t.Result); Assert.Empty(S(zwei));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f2 Anhang: eine Verknüpfung oder Junction irgendwo im Pfad wird weder angehängt noch geöffnet")]
    public void Anhang_verknuepfung()
    {
        var (w, root, d) = Offen();
        try
        {
            var ordner = Directory.CreateDirectory(Path.Combine(root, "weg", "tief")).FullName; var f = Datei(ordner, "a.pdf", "%PDF"); var id = S(d)[0].Id; var link = Path.Combine(root, "weg");
            foreach (var (pfad, tag) in new[] { (link, 0xA0000003u), (link, 0xA000000Cu), (f, 0xA000000Cu) })
                using (Verknuepfung.Testweise(p => p.Equals(pfad, StringComparison.OrdinalIgnoreCase) ? tag : null)) { Assert.Throws<InvalidOperationException>(() => w.CiteAttach(d, id, f)); Assert.Equal("", S(d)[0].Files); Assert.Throws<InvalidOperationException>(() => w.CiteOpenFile(f)); Assert.Equal(K, w.CurrentView); }
            w.CiteAttach(d, id, f); Assert.Equal(f, S(d)[0].Files);
        }
        finally { w.Close(); }
    }

    // ---------------- Schließen, Speicher, Kopfzeile ----------------

    [AvaloniaFact(DisplayName = "T-0829f2 Schließen: Malen und DOI-Abruf enden beide mit ihrem Dokument (nach dem Zusammenführen mit main)")]
    public void Schliessen_beendet()
    {
        var bild = new TaskCompletionSource<bool>(); var gemalt = 0; MainWindow.ImageAiOverride = (_, seed, png, _, _) => { gemalt++; T0829fBilder_Ui.Png(png, seed, 32, 32); return bild.Task; }; var (w, _, b) = Offen("beispiel", B);
        try
        {
            b.Edit("x", x => x["count"] = "3"); var malen = w.ImgGenerate(b); Until(() => gemalt == 1, "malt"); var antwort = new TaskCompletionSource<(string, byte[], Uri)>(); w.CiteFetchOverride = _ => antwort.Task; var c = w.ProgramNew(K, "leer"); w.Show(K); Pump(); var doi = w.CiteFromDoiAsync(c, "10.1038/nature14539"); Pump(); Assert.False(doi.IsCompleted);
            w.ProgramClose(K, 0); Until(() => doi.IsCompleted, "DOI beendet"); Assert.Null(doi.Result); Assert.Empty(S(c)); Assert.False(malen.IsCompleted); var vor = b.Data.ToJsonString();
            w.ProgramClose(B, 0); bild.SetResult(true); Until(() => malen.IsCompleted, "Malen beendet"); Assert.Equal(1, gemalt); Assert.Equal(vor, b.Data.ToJsonString());
        }
        finally { MainWindow.ImageAiOverride = null; w.Close(); }
    }

    /// <summary>Speicher der gemerkten Vorschaubilder – auch am Stand vor dieser Aufgabe messbar.</summary>
    static long Vorschau(MainWindow w)
    {
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; if (typeof(MainWindow).GetField("ImgVorschau", F)?.GetValue(w) is { } neu) return (long)neu.GetType().GetProperty("Bytes")!.GetValue(neu)!;
        return ((IDictionary)typeof(MainWindow).GetField("_imgKlein", F)!.GetValue(w)!).Values.OfType<Bitmap>().Sum(b => 4L * b.PixelSize.Width * b.PixelSize.Height);
    }

    [AvaloniaFact(DisplayName = "T-0829f2 Bilder: viele große Bilder nacheinander belegen höchstens 100 MB Vorschau-Speicher; das gezeigte Bild bleibt, ein altes kommt wieder")]
    public void Bildspeicher()
    {
        var (w, root, d) = Offen("leer", B);
        try
        {
            var dir = Directory.CreateDirectory(Path.Combine(root, "ki-bilder", d.Text("dir"))).FullName; var l = new List<string>(); for (var i = 0; i < 24; i++) { var p = Path.Combine(dir, $"bild-{i:000}.png"); T0829fBilder_Ui.Png(p, i, 1536, 1536); l.Add(p); }
            d.Edit("viele", x => x["images"] = new JsonArray([.. l.Select(p => (JsonNode)p)])); w.Show(B); Pump(); long hoch = 0;
            foreach (var i in Enumerable.Range(0, 24).Append(0)) { Click(w, "img-thumb-" + i); Until(() => Find<Image>(w, "img-big")?.Source is not null, "Bild " + i); hoch = Math.Max(hoch, Vorschau(w)); }
            Assert.True(hoch <= 100L << 20, $"{hoch >> 20} MB"); w.Show("home"); Pump(); w.Show(B); Until(() => Find<Image>(w, "img-big")?.Source is not null, "wieder da"); Takt(w);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f2 Kopfzeile: mit zwei und drei offenen Dokumenten ist jeder Knopf ganz zu sehen, in jedem Stil bei 1600, 1180 und 900 Punkten (Bilder zum Ansehen)")]
    [InlineData("style-trendo")] [InlineData("style-windows")] [InlineData("style-mac")] [InlineData("style-linux")]
    public void Kopfzeile(string stil)
    {
        var (w0, _, root) = Ui.Open(); Directory.CreateDirectory(root); var w = w0;
        try
        {
            w = Look(w0, stil); w.ProgramBand = false; w.ProgramSetLevel(UserLevel.Profi); var fehler = new List<string>(); if (Find<Border>(w, "splash") is { } start) { start.Transitions = null; start.IsVisible = false; }
            // ohne echten Zeichner sind Buchstaben fast doppelt so breit: dann gilt dieselbe Prüfung bei entsprechend breiterem Fenster
            var m = new TextBlock { Text = "Professionell", FontSize = 100 }; m.Measure(Avalonia.Size.Infinity); var faktor = Math.Max(1, m.DesiredSize.Width / 590); int[] breiten = [(int)(1600 * faktor), (int)(1180 * faktor), (int)(900 * faktor)]; var mitZeile = 0;
            foreach (var key in new[] { K, B })
                for (var n = 1; n <= 4; n++)
                {
                    w.ProgramNew(key, "beispiel");
                    foreach (var breite in breiten)
                    {
                        w.Width = breite; w.Height = 900; w.Show(key); Takt(w); Takt(w); Takt(w); var kopf = w.GetVisualDescendants().OfType<Border>().Single(b => b.Name == "prog-band" && b.IsEffectivelyVisible && b.GetVisualDescendants().OfType<TextBlock>().Any(x => x.Name == "prog-name" && x.Text == (key == K ? "Recherche mit Quellen" : "Bilder mit KI"))); var rechts = Math.Min(breite, At(w, kopf, 1, 0).X); var links = At(w, kopf, 0, 0).X;
                        foreach (var b in kopf.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name is { } x && (x.StartsWith("prog-", StringComparison.Ordinal) || x == "btn-help")))
                            if (b.Bounds.Width < b.DesiredSize.Width - b.Margin.Left - b.Margin.Right - 1 || At(w, b, 1, 0).X > rechts + 1 || At(w, b, 0, 0).X < links - 1 || Verdeckt(w, b)) fehler.Add($"{stil[6..]} {breite} {key} {n} Dokumente: {b.Name} {At(w, b, 0, 0).X:0}–{At(w, b, 1, 0).X:0} von {rechts:0}");
                        if (kopf.GetVisualDescendants().OfType<Control>().FirstOrDefault(x => x.Name == "prog-tabs") is not { } reiter) mitZeile++; // Windows, Mac und GNOME: Reiter stehen im Kopf des Stils
                        else if (n is 2 or 3 && (Grid.GetRow(reiter) > 0 || kopf.GetVisualDescendants().OfType<TextBox>().Any(x => x.Parent is Grid g && g.Children.Any(c => c is Panel && Grid.GetRow(c) > 0 && c != reiter)))) mitZeile++; // T-0829e3: erst wird der Name kürzer, dann rutscht der Hauptschritt oder die Reiter in eine eigene Zeile
                        if (n is 2 or 3 && faktor == 1) Bild(w, $"kopf-{stil[6..]}-{breite}-{(key == K ? "quellen" : "bilder")}-{n}");
                    }
                }
            Assert.True(fehler.Count == 0, $"Faktor {faktor:0.00}\n" + string.Join("\n", fehler)); Assert.True(mitZeile > 0, "der volle Fall kam nicht vor");
        }
        finally { try { w = Look(w, "style-trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }
    /// <summary>Liegt ein anderes Element der Kopfzeile über der Mitte des Knopfs?</summary>
    static bool Verdeckt(MainWindow w, Button b) => w.InputHitTest(At(w, b)) is Avalonia.Visual v && v != b && !b.IsVisualAncestorOf(v);
}
