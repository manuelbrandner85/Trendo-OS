using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f, Sicherheitsbefunde: was eine KI in „Recherche mit Quellen“ und „Bilder mit KI“ darf – geprüft über den echten KI-Weg (Werkzeuge der Claude-Brücke), nicht nur über den Knopf.
/// Die Zustimmung ist überall „ja“: Was hier abgelehnt wird, bleibt auch mit Zustimmung der Person vorbehalten. Kein Netz, keine echte Bild-KI.</summary>
[Collection("Claude")]
public class T0829fKiWege_Ui
{
    const string Quellen = "quellen-programm", Bilder = "bild-ki-programm";

    internal sealed class Lauf : IDisposable
    {
        public readonly MainWindow W; public readonly string Root; public readonly ProgramDocument D; public readonly List<string> Fragen = []; readonly TrendoMcp _m; readonly string _k;
        public Lauf(string key, string vorlage = "beispiel", bool malen = true)
        {
            _k = key; MainWindow.ImageAiOverride = malen ? (_, seed, png, w, h) => { T0829fBilder_Ui.Png(png, seed, w / 4, h / 4); return Task.FromResult(true); } : null;
            (W, _, Root) = Ui.Open(); Directory.CreateDirectory(Root); W.Width = 1600; W.Height = 1600; W.ProgramBand = false;
            W.ClaudeConsentOverride = was => { Fragen.Add(was); return Task.FromResult(true); };
            W.ProgramNew(key, vorlage); W.Show(key); Pump(); D = W.ProgramActive(key)!; _m = W.ClaudeBridgeForTest(Path.Combine(Root, "claude"), key);
        }
        public async Task<(bool Nein, string Text)> Ruf(string tool, JsonObject args)
        {
            var t = _m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
            for (var i = 0; i < 5000 && !t.IsCompleted; i++) { Pump(); await Task.Delay(2); }
            Assert.True(t.IsCompleted, tool + " antwortet"); Pump(); var r = (await t)!["result"]!.AsObject(); return ((bool)r["isError"]!, (string)r["content"]![0]!["text"]!);
        }
        public Task<(bool Nein, string Text)> Setze(string pfad, JsonNode? wert) => Ruf("dokument_setzen", new JsonObject { ["pfad"] = pfad, ["wert"] = wert, ["programm"] = _k });
        public Task<(bool Nein, string Text)> Weg(string pfad) => Ruf("dokument_setzen", new JsonObject { ["pfad"] = pfad, ["loeschen"] = true, ["programm"] = _k });
        public Task<(bool Nein, string Text)> Klick(string ziel) => Ruf("klicken", new JsonObject { ["ziel"] = ziel });
        public Task<(bool Nein, string Text)> Befehl(string name) => Ruf("befehl", new JsonObject { ["name"] = name, ["programm"] = _k });
        /// <summary>Der Schritt wird abgelehnt und am Dokument hat sich nichts geändert.</summary>
        public async Task<string> Nein(Func<Task<(bool Nein, string Text)>> schritt, string was)
        {
            var vorher = D.Data.ToJsonString(); var (nein, text) = await schritt(); Assert.True(nein, was + " müsste abgelehnt werden: " + text); Assert.Equal(vorher, D.Data.ToJsonString()); Assert.Equal(_k, W.CurrentView); return text;
        }
        public async Task NurPerson(Func<Task<(bool Nein, string Text)>> schritt, string was) => Assert.Contains("nur die Person", await Nein(schritt, was));
        public void Dispose() { MainWindow.ImageAiOverride = null; MainWindow.ImgRecycleOverride = null; W.Close(); }
    }

    /// <summary>Ein KI-Schritt ersetzt das ganze Dokument.</summary>
    static void Wurzel(Lauf l, JsonObject neu, bool erlaubt = false)
    {
        var vorher = l.D.Data.ToJsonString(); var soll = neu.ToJsonString(); var t = l.W.KiSchrittAusfuehren(l.W.CurrentView, () => l.D.Edit("Claude", x => { x.Clear(); foreach (var (k, v) in neu) x[k] = v?.DeepClone(); })); Until(() => t.IsCompleted, "Schritt");
        Assert.Equal(erlaubt, t.Result is null); Assert.Equal(erlaubt ? soll : vorher, l.D.Data.ToJsonString());
    }

    // ---------------- Recherche mit Quellen ----------------

    static JsonObject Entwurf(string id) => new() { [id] = new JsonObject { ["text"] = "Frei erfundener Satz", ["page"] = "12" } };

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Quellen: Entwürfe (drafts) ändert die KI auf keinem Weg – Feld, Teilstück, Schlüssel umbenannt, gelöscht, Textfeld, ganzes Dokument")]
    public async Task Entwuerfe()
    {
        using var l = new Lauf(Quellen); var (w, d) = (l.W, l.D); var id = MainWindow.CiteSources(d)[0].Id;
        await l.Nein(() => l.Setze("drafts", Entwurf(id)), "drafts anlegen"); await l.Nein(() => l.Setze($"drafts/{id}/text", "Erfunden"), "Teilstück"); await l.Nein(() => l.Setze("Drafts", Entwurf(id)), "andere Schreibweise");
        d.Edit("Person tippt", x => x["drafts"] = new JsonObject(MainWindow.CiteSources(d).Select(s => KeyValuePair.Create(s.Id, (JsonNode?)new JsonObject { ["text"] = "Mein angefangener Satz", ["page"] = "3" })))); w.Show(Quellen); Pump();
        await l.Nein(() => l.Setze($"drafts/{id}/text", "Erfunden"), "überschreiben"); await l.Nein(() => l.Weg("drafts"), "löschen"); await l.Nein(() => l.Weg($"drafts/{id}"), "einen löschen");
        Click(w, "cite-tab-zitate"); var vorher = d.Data.ToJsonString();
        Get<TextBox>(w, "cite-q-text"); Assert.True((await l.Ruf("feld_setzen", new JsonObject { ["ziel"] = "cite-q-text", ["wert"] = "Von der KI in den Entwurf getippt" })).Nein); Assert.Equal(vorher, d.Data.ToJsonString());
        // die Übernahme gehört der Person: Die KI kann ihren Entwurf nicht zum ungekennzeichneten Zitat machen
        await l.Nein(() => l.Klick("cite-q-add"), "Entwurf übernehmen"); Assert.Equal("Mein angefangener Satz", (string)d.Data["drafts"]![id]!["text"]!);
        // ganzes Wurzelobjekt ausgetauscht oder der Schlüssel umbenannt (derselbe Vergleich gilt für Claudes Arbeitsdatei)
        JsonObject Neu(Action<JsonObject> a) { var x = d.Data.DeepClone().AsObject(); a(x); return x; }
        Wurzel(l, Neu(x => x["drafts"] = Entwurf(id))); Wurzel(l, Neu(x => x.Remove("drafts"))); Wurzel(l, Neu(x => { var v = x["drafts"]!.DeepClone(); x.Remove("drafts"); x["DRAFTS"] = v; }));
        Wurzel(l, new JsonObject { ["style"] = "apa", ["drafts"] = Entwurf(id), ["sources"] = d.Data["sources"]!.DeepClone(), ["quotes"] = d.Data["quotes"]!.DeepClone() });
        Wurzel(l, Neu(x => x["style"] = "harvard"), erlaubt: true);
        // die Person selbst übernimmt ihren Entwurf weiter wie gewohnt
        w.Show(Quellen); Pump(); var n = MainWindow.CiteQuotes(d).Count; Click(w, "cite-q-add"); Assert.Equal(n + 1, MainWindow.CiteQuotes(d).Count);
    }

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Quellen: Herkunft, Notizen und Anhänge – nichts Erfundenes ohne Kennzeichen, keine fremde Notiz überschrieben, kein Dateipfad von der KI; gekennzeichnete Angaben gehen")]
    public async Task Angaben()
    {
        using var l = new Lauf(Quellen); var d = l.D; var geheim = Path.Combine(l.Root, "geheim.txt"); File.WriteAllText(geheim, "privat");
        JsonObject Buch(string origin, string files = "", string notes = "") => new() { ["id"] = "q-ki", ["kind"] = "buch", ["authors"] = "Nie, Gab Es", ["title"] = "Erfundenes Buch", ["year"] = "2021", ["publisher"] = "X", ["origin"] = origin, ["files"] = files, ["notes"] = notes };
        var n = MainWindow.CiteSources(d).Count; var ziel = "sources/" + n;
        await l.Nein(() => l.Setze(ziel, Buch("")), "ohne Herkunft"); await l.Nein(() => l.Setze(ziel, Buch("Crossref · api.crossref.org · abgerufen am 01.12.2026")), "erfundener Abruf");
        await l.Nein(() => l.Setze(ziel, Buch("Crossref · abgerufen am 01.12.2026 + KI")), "erfundener Abruf mit KI dahinter"); await l.Nein(() => l.Setze(ziel, Buch("KI + Crossref · abgerufen am 01.12.2026")), "erfundener Abruf nach KI");
        await l.Nein(() => l.Setze(ziel, Buch("KI · von dir geprüft am 01.12.2026")), "selbst geprüft"); await l.Nein(() => l.Setze(ziel, Buch("KI · Vorschlag", geheim)), "mit Anhang"); await l.Nein(() => l.Setze(ziel, Buch("KI · Vorschlag", notes: "Steht so im Original")), "Notiz ohne Kennzeichen");
        await l.Nein(() => l.Setze("sources/0/files", geheim), "Anhang an fremde Quelle"); await l.Nein(() => l.Setze("sources/0/title", "Anders"), "Angabe geändert"); await l.Nein(() => l.Setze("sources/0/origin", "Crossref · abgerufen"), "Herkunft geändert");
        await l.Nein(() => l.Setze("quotes/0/text", "Anderer Wortlaut"), "Zitat geändert"); await l.Nein(() => l.Setze("sources/0/id", "q-neu"), "Quelle umbenannt");
        Assert.False((await l.Setze(ziel, Buch("KI · Vorschlag", notes: "KI: im Gespräch genannt"))).Nein); Assert.True(CiteKit.FromKi(MainWindow.CiteSources(d)[^1])); await l.Nein(() => l.Setze(ziel + "/origin", ""), "Kennzeichen entfernt");
        // Notizen der Person: anhängen mit Kennzeichen ja, überschreiben nein
        l.W.CiteSet(d, MainWindow.CiteSources(d)[0].Id, "notes", "Meine Notiz"); await l.Nein(() => l.Setze("sources/0/notes", "KI: ersetzt"), "Notiz ersetzt"); await l.Nein(() => l.Setze("sources/0/notes", "Meine Notiz\nSeite 4 belegt das."), "Zusatz ohne Kennzeichen");
        Assert.False((await l.Setze("sources/0/notes", "Meine Notiz\nKI: Seite 4 könnte passen.")).Nein); 
        // Schlagwörter und Sammlungen: ergänzen ja, entfernen nein (T-0829f5)
        var alt = MainWindow.CiteSources(d)[0]; Assert.False((await l.Setze("sources/0/tags", alt.Tags + "\nKI-Wort")).Nein); Assert.False((await l.Setze("sources/0/collections", alt.Collections + "\nEinleitung 2")).Nein);
        await l.Nein(() => l.Setze("sources/0/tags", "KI-Wort"), "Schlagwort der Person entfernt"); await l.Nein(() => l.Setze("sources/0/collections", ""), "Sammlung geleert");
        // die Kennzeichnung überlebt Bearbeiten durch die Person und Zusammenführen mit einer Quelle ohne Kennzeichen
        l.W.CiteSet(d, "q-ki", "place", "Ort"); Assert.True(CiteKit.FromKi(MainWindow.CiteSources(d).Single(s => s.Id == "q-ki")));
        d.Edit("Person", x => ((JsonArray)x["sources"]!).Add(new JsonObject { ["id"] = "q-eigen", ["kind"] = "buch", ["authors"] = "Nie, Gab Es", ["title"] = "Erfundenes Buch", ["year"] = "2021" })); l.W.CiteMerge(d, "q-ki");
        Assert.True(CiteKit.FromKi(MainWindow.CiteSources(d).Single(s => s.Title == "Erfundenes Buch")));
    }

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Quellen: Anhang öffnen, Datei einlesen, Datei anhängen, Adresse öffnen, DOI abrufen und „geprüft“ startet nur die Person – als Knopf, Befehl und direkt, auch mit Zustimmung")]
    public async Task Nur_die_Person()
    {
        using var l = new Lauf(Quellen); var (w, d) = (l.W, l.D); var abrufe = 0; w.CiteFetchOverride = _ => { abrufe++; return Task.FromException<(string, byte[], Uri)>(new InvalidOperationException("nie")); };
        var wahl = 0; w.PickOverride = _ => { wahl++; return Task.FromResult<string[]?>(null); };
        var f = Path.Combine(l.Root, "aufsatz.txt"); File.WriteAllText(f, "privat"); var id = MainWindow.CiteSources(d)[0].Id; w.CiteAttach(d, id, f); w.CiteSet(d, id, "doi", "10.1038/nature14539"); d.Edit("Herkunft", x => x["sources"]![0]!["origin"] = "KI · Vorschlag"); w.Show(Quellen); Pump();
        Waehlen(w, 0); foreach (var i in Enumerable.Range(0, MainWindow.CiteSources(d).Count)) { if (Find<Button>(w, "cite-ki-ok") is not null) break; Waehlen(w, i); }
        await l.NurPerson(() => l.Klick("cite-ki-ok"), "geprüft"); await l.NurPerson(() => l.Klick("cite-open"), "Adresse öffnen"); await l.NurPerson(() => l.Klick("cite-doi-fill"), "DOI ergänzen");
        Type(w, "cite-p-doi", "10.1038/nature14539"); await l.NurPerson(() => l.Klick("cite-doi-get"), "DOI holen");
        Click(w, "cite-tab-anhaenge"); Get<Button>(w, "cite-file-open-0"); await l.NurPerson(() => l.Klick("cite-file-open-0"), "Anhang öffnen"); await l.NurPerson(() => l.Klick("cite-file-add"), "Datei anhängen"); await l.Nein(() => l.Klick("cite-file-del-0"), "Anhang entfernen");
        foreach (var b in new[] { "cite-doi", "cite-read", "cite-import" }) await l.NurPerson(() => l.Befehl(b), b);
        // hinter den Knöpfen: die Aktionen selbst lehnen im KI-Schritt ab, egal auf welchem Weg sie erreicht werden
        var bib = Path.Combine(l.Root, "q.bib"); File.WriteAllText(bib, "@book{a, title={T}, author={A, B}, year={2020}}", new UTF8Encoding(false));
        foreach (var (was, tun) in new (string, Action)[] { ("öffnen", () => w.CiteOpenFile(f)), ("BibTeX", () => w.CiteImportBib(d, bib)), ("RIS", () => w.CiteImportRis(d, bib)), ("Datei", () => w.CiteImportFile(d, bib)), ("anhängen", () => w.CiteAttach(d, id, bib)), ("DOI", () => _ = w.CiteFromDoiAsync(d, "10.1038/nature14539")), ("geprüft", () => w.CiteKiChecked(d, id)) })
        {
            var vorher = d.Data.ToJsonString(); var t = w.KiSchrittAusfuehren(Quellen, tun); Until(() => t.IsCompleted, was); Assert.Contains("nur die Person", await t); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal(Quellen, w.CurrentView);
        }
        Assert.Equal(0, abrufe); Assert.Equal(0, wahl);
        Assert.Equal(1, w.CiteImportBib(d, bib)); // die Person selbst: unverändert
    }
    static void Waehlen(MainWindow w, int i) { var l = Get<ListBox>(w, "cite-list"); if (i < l.ItemCount) { l.SelectedIndex = i; Pump(); } }

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Quellen: frei bleibt, was nur das Dokument ordnet oder in den Projektordner schreibt – Stil, Aus der Recherche, Export unter freiem Namen")]
    public async Task Frei()
    {
        using var l = new Lauf(Quellen); l.W.Desk.Record(new Uri("https://example.org/artikel"), new ReaderPage("Ein Artikel", "Text", []), "Text"); var n = MainWindow.CiteSources(l.D).Count;
        Assert.False((await l.Befehl("cite-style-harvard")).Nein); Assert.Equal("harvard", l.D.Text("style"));
        var r = await l.Befehl("cite-research"); Assert.False(r.Nein, r.Text); Assert.Equal(n + 1, MainWindow.CiteSources(l.D).Count); Assert.StartsWith("Sicher recherchieren", MainWindow.CiteSources(l.D)[^1].Origin);
        for (var i = 0; i < 2; i++) { var e = await l.Ruf("exportieren", new JsonObject { ["format"] = "bib", ["datei"] = "quellen.bib" }); Assert.False(e.Nein, e.Text); }
        Assert.Equal(2, Directory.GetFiles(Path.Combine(l.Root, "claude"), "quellen*.bib").Length); Assert.True((await l.Ruf("exportieren", new JsonObject { ["format"] = "bib", ["datei"] = @"..\..\quellen.bib" })).Nein);
        Assert.Empty(l.Fragen);
    }

    // ---------------- Bilder mit KI ----------------

    static int Malen(Lauf l) { var t = l.W.ImgGenerate(l.D); Until(() => t.IsCompleted, "gemalt"); Pump(); return t.Result; }
    static List<string> Liste(ProgramDocument d) => [.. d.List("images").Select(x => x!.ToString())];

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Bilder: Verlauf, Ausgangsbild und Bildordner ändert die KI nicht; Modell, Startwert und Herkunft jedes Bildes bleiben, wie sie beim Malen aufgeschrieben wurden")]
    public async Task Verlauf()
    {
        using var l = new Lauf(Bilder); var (w, d) = (l.W, l.D); Assert.Equal(2, Malen(l)); var bilder = Liste(d); var fremd = Path.Combine(l.Root, "fremd.png"); T0829fBilder_Ui.Png(fremd, 1);
        var nachweise = bilder.Select(b => File.ReadAllText(b + ".json")).ToList();
        await l.Nein(() => l.Setze("images", new JsonArray()), "Verlauf leeren"); await l.Nein(() => l.Setze("images/2", fremd), "fremdes Bild"); await l.Nein(() => l.Setze("images/0", bilder[1]), "Bild vertauscht"); await l.Nein(() => l.Weg("images/0"), "Eintrag entfernt"); await l.Nein(() => l.Weg("images"), "Liste entfernt");
        await l.Nein(() => l.Setze("base", bilder[0]), "Ausgangsbild"); await l.Nein(() => l.Setze("dir", new string('0', 32)), "Bildordner"); await l.NurPerson(() => l.Klick("img-continue"), "Weiterarbeiten");
        JsonObject Neu(Action<JsonObject> a) { var x = d.Data.DeepClone().AsObject(); a(x); return x; }
        foreach (var a in new Action<JsonObject>[] { x => x.Remove("images"), x => x["images"] = new JsonArray(fremd), x => x["base"] = fremd, x => x["dir"] = new string('1', 32), x => { var v = x["images"]!.DeepClone(); x.Remove("images"); x["Images"] = v; }, x => ((JsonArray)x["images"]!).Insert(0, bilder[1]) })
            Wurzel(l, Neu(a));
        // Felder für das nächste Bild darf sie setzen – am Verlauf und an den Nachweisen ändert das nichts
        Assert.False((await l.Setze("prompt", "ein Boot im Nebel")).Nein); Assert.False((await l.Setze("seed", "7")).Nein); Assert.False((await l.Klick("img-take")).Nein);
        Assert.Equal(bilder, Liste(d)); Assert.Equal(nachweise, bilder.Select(b => File.ReadAllText(b + ".json")).ToList());
    }

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Bilder: Malen ist frei und das Ergebnis bleibt im Verlauf; die Schutzregeln für Inhalte gelten auch für die KI; Löschen nur mit Zustimmung, dann ist auch der Eintrag weg")]
    public async Task Malen_und_loeschen()
    {
        using var l = new Lauf(Bilder); var (w, d) = (l.W, l.D); string? weg = null; MainWindow.ImgRecycleOverride = p => { weg ??= p; File.Delete(p); };
        var r = await l.Befehl("img-generate"); Assert.False(r.Nein, r.Text); Until(() => Liste(d).Count == 2, "von der KI gemalt"); Assert.Empty(l.Fragen);
        r = await l.Klick("img-vary"); Assert.False(r.Nein, r.Text); Until(() => Liste(d).Count == 4, "Varianten");
        // ein Bild, das während eines anderen KI-Schritts fertig wird, geht nicht verloren
        var fertig = new TaskCompletionSource(); MainWindow.ImageAiOverride = async (_, seed, png, b, h) => { await fertig.Task; T0829fBilder_Ui.Png(png, seed, b / 4, h / 4); return true; }; d.Set("count", "1", "Anzahl"); var lauf = w.ImgGenerate(d);
        var schritt = w.KiSchrittAusfuehren(Bilder, () => { d.Set("negative", "unscharf", "Claude"); fertig.SetResult(); Until(() => lauf.IsCompleted, "fertig im Schritt"); }); Until(() => schritt.IsCompleted, "Schritt"); Assert.Null(await schritt); Assert.Equal(5, Liste(d).Count); Assert.Equal("unscharf", d.Text("negative"));
        MainWindow.ImageAiOverride = (_, _, _, _, _) => throw new InvalidOperationException("darf nicht malen"); var gesperrt = "eine nackte Person"; Assert.NotNull(ImageAiKit.Blocked(gesperrt)); Assert.False((await l.Setze("prompt", gesperrt)).Nein); await l.Befehl("img-generate"); Assert.Equal(5, Liste(d).Count); Assert.Contains(ImageAiKit.Blocked(gesperrt)!, w.ProgramMessage(Bilder));
        l.Fragen.Clear(); w.Show(Bilder); Pump(); r = await l.Klick("img-delete"); Assert.False(r.Nein, r.Text); Assert.Contains("Papierkorb", Assert.Single(l.Fragen)); Assert.NotNull(weg); Assert.DoesNotContain(weg, Liste(d)); Assert.Equal(4, Liste(d).Count);
        // T-0833: derselbe Weg über das Menü „Bild > In den Papierkorb“
        weg = null; l.Fragen.Clear(); r = await l.Klick("menu-img-key-delete"); Assert.False(r.Nein, r.Text); Assert.Contains("Papierkorb", Assert.Single(l.Fragen)); Assert.NotNull(weg); Assert.DoesNotContain(weg, Liste(d)); Assert.Equal(3, Liste(d).Count);
        w.ClaudeConsentOverride = _ => Task.FromResult(false); await l.Nein(() => l.Klick("img-delete"), "Löschen ohne Ja"); await l.Nein(() => l.Klick("menu-img-key-delete"), "Löschen über das Menü ohne Ja"); Assert.All(Liste(d), b => Assert.True(File.Exists(b)));
        // die lokale KI malt nie aus einer Vorschau heraus
        Assert.DoesNotContain(new ProgramAssistTarget(MainWindow.Programs[Bilder], d).Actions, a => a.Id.Contains("img-generate", StringComparison.Ordinal));
    }

    [AvaloniaFact(DisplayName = "T-0833 KI-Weg Bilder: Löschen per Knopf und per Menü „Bild > In den Papierkorb“ zeigt die Zustimmungskarte; Nein lässt jede Datei byte-gleich, Ja legt genau das gezeigte Bild weg")]
    public async Task Loeschen_mit_Karte()
    {
        MainWindow.ImageAiOverride = (_, seed, png, b, h) => { T0829fBilder_Ui.Png(png, seed, b / 4, h / 4); return Task.FromResult(true); };
        var weg = new List<string>(); MainWindow.ImgRecycleOverride = p => { weg.Add(p); File.Delete(p); };
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1600; w.ProgramBand = false;
        try
        {
            w.ProgramNew(Bilder, "beispiel"); w.Show(Bilder); Pump(); var d = w.ProgramActive(Bilder)!;
            d.Set("count", "2", "Anzahl"); var lauf = w.ImgGenerate(d); Until(() => lauf.IsCompleted, "gemalt"); Pump(); Assert.Equal(2, Liste(d).Count);
            var ordner = Path.GetDirectoryName(Liste(d)[0])!; var m = await PlatteE2E.Bridge(w, Bilder, Path.Combine(root, "claude-img"));
            await PlatteE2E.Nein(w, m, "img-delete", "das gezeigte Bild in den Papierkorb legen", ordner);
            await PlatteE2E.Nein(w, m, "menu-img-key-delete", "das gezeigte Bild in den Papierkorb legen", ordner); Assert.Empty(weg); Assert.Equal(2, Liste(d).Count);
            var vorher = Liste(d); await PlatteE2E.Ja(w, m, "img-delete", "das gezeigte Bild in den Papierkorb legen"); Pump(); Assert.Single(Liste(d)); var eins = Assert.Single(vorher.Except(Liste(d))); Assert.Contains(eins, weg); Assert.False(File.Exists(eins)); Assert.True(File.Exists(Liste(d)[0]));
            vorher = Liste(d); await PlatteE2E.Ja(w, m, "menu-img-key-delete", "das gezeigte Bild in den Papierkorb legen"); Pump(); Assert.Empty(Liste(d)); Assert.Contains(vorher[0], weg); Assert.False(File.Exists(vorher[0]));
        }
        finally { PlatteE2E.End(); MainWindow.ImageAiOverride = null; MainWindow.ImgRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f KI-Weg Bilder: Export der KI geht nur in den Projektordner und nur mit eigenen Bildern; der Entscheid „trotz Prozessor weiterlaufen“ gehört der Person")]
    public async Task Export()
    {
        using var l = new Lauf(Bilder); Assert.Equal(2, Malen(l));
        var r = await l.Ruf("exportieren", new JsonObject { ["format"] = "png", ["datei"] = "bild.png" }); Assert.False(r.Nein, r.Text); Assert.True(File.Exists(Path.Combine(l.Root, "claude", "bild.png.json")));
        Assert.True((await l.Ruf("exportieren", new JsonObject { ["format"] = "png", ["datei"] = @"C:\bild.png" })).Nein);
        var t = l.W.KiSchrittAusfuehren(Bilder, () => l.W.ImgCpuWeiter()); Until(() => t.IsCompleted, "Schritt"); Assert.Contains("nur die Person", await t);
    }
}
