using System.Text;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Haus;
using Trendo.Core.Office;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823c „Garten &amp; Renovieren“: beide Studios vom Klick bis zur Datei – Menüleiste im Standardzustand, Zeichenfläche mit Maus und Tasten, Eingaben, Exporte (ical.net, XML- und PDF-Leser),
/// CSV-Import, Übernahme aus „Wohnung planen“, KI-Fachaktionen mit ersetzter KI. Echtlauf mit lokaler KI nur mit TRENDO_T0823C_ECHT=&lt;Belegordner&gt;.</summary>
[Collection("Claude")]
public class T0823cHaus_Ui
{
    const string GK = MainWindow.GartenKey, RK = MainWindow.RenoKey;

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Alles = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Alles.AddRange(messages.Select(m => m.Content)); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 20000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static string PdfText(string pdf) => string.Join("\n", Enumerable.Range(0, PdfView.PageCount(pdf)).Select(i => PdfView.Text(pdf, i)));

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer")
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(key); Settle(); if (w.TryFind<Button>("prog-tpl-" + tpl) is { } t) RealClick(w, t); else { w.ProgramNew(key, tpl); w.Show(key); } Settle(); return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        Tap(w, "prog-export-" + name); var m = w.ProgramMessage(key); Assert.True(m.StartsWith("Exportiert: ", StringComparison.Ordinal), m);
        var f = m["Exportiert: ".Length..].Trim(); Assert.True(new FileInfo(f) is { Exists: true, Length: > 100 }, f); return f;
    }

    /// <summary>Befehl über die sichtbare Menüleiste auslösen; die Knopfleiste ist aus.</summary>
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.False(w.TryFind<Control>("prog-ribbon") is { IsEffectivelyVisible: true }, "Knopfleiste sichtbar"); Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine Menüleiste");
        var alle = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? m.SelectMany(t => Flat(t.Items)).Where(c => !c.IsSeparator).ToList() : [];
        var e = alle.FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"{key}: „{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true, befehl + " gesperrt"); e.Run!(); Settle();
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000, bool real = false)
    {
        var audits = w.Core.Audit.ReadAll().Count; bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        bool Planned() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.plan" or "assist.hinweis" or "assist.rechte" && a.Detail.StartsWith(key));
        bool Done() => NoPlan() || Planned() && w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen" or "fragen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !Done(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Done(), $"Phase „{w.AssistLast?.Phase}“ – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)}");
        if (real && NoPlan()) return "ohne-plan"; Assert.False(NoPlan(), $"kein Plan: {w.AssistLastKiAnswer}"); return w.AssistLast!.Value.Phase;
    }

    // ======================= Menüleiste =======================

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-GARDEN-01 Menüleiste: Knopfleiste aus → Beet anlegen, Pflanze setzen, Folgejahr und alle Ansichten über das Menü")]
    public void Garten_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(GK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(GK)!;
            Menue(w, GK, "ga-beet"); Assert.Equal("beet", Assert.Single(MainWindow.GaBuch(d).Elemente).Art);
            Menue(w, GK, "ga-setzen"); var p = Assert.Single(MainWindow.GaBuch(d).Pflanzungen); Menue(w, GK, "ga-folgejahr"); Assert.Equal(2, MainWindow.GaBuch(d).Pflanzungen.Count);
            foreach (var a in new[] { "folge", "aufgaben", "mengen", "pflanzen", "plan" }) { Menue(w, GK, "ga-" + a); Assert.Equal(a, MainWindow.GaBuch(d).Ansicht); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-RENOVATE-01 Menüleiste: Knopfleiste aus → Raum anlegen, jede Arbeit, Einkaufsliste und Ablauf über das Menü")]
    public void Reno_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(RK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(RK)!;
            Menue(w, RK, "re-neu"); Assert.Single(MainWindow.ReBuch(d).Raeume);
            foreach (var (art, _) in Renovieren.Arten) { Menue(w, RK, "re-a-" + art); Assert.Equal(art, Renovieren.AktiveArbeit(MainWindow.ReBuch(d))!.Art); Assert.Null(w.TryFind<Control>("re-bedarf-fehler")); }
            Menue(w, RK, "re-einkauf"); Assert.NotNull(w.TryFind<Grid>("re-liste")); Menue(w, RK, "re-ablauf"); Assert.NotNull(w.TryFind<Grid>("re-balken")); Menue(w, RK, "re-quellen"); Assert.NotNull(w.TryFind<Control>("re-quellen-liste"));
        }
        finally { w.Close(); }
    }

    // ======================= Garten =======================

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-GARDEN-01 Plan: erster Schritt legt ein Beet an, Maus zieht und vergrößert im 10-cm-Raster, Pfeiltaste und Entf wirken, je ein Rückgängig-Schritt; falsche Eingabe ändert nichts")]
    public void Garten_zeichnen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, GK); Tap(w, "prog-first-step"); GartenElement E() => MainWindow.GaBuch(d).Elemente.Single(); var e = E();
            HausCanvas C() => w.Find<HausCanvas>("ga-canvas"); Point Win(Point s) => C().TranslatePoint(C().ToScreen(s), w)!.Value;
            void Zieh(Point von, Point nach) { w.MouseDown(von, MouseButton.Left); for (var i = 1; i <= 4; i++) { w.MouseMove(von + (nach - von) * (i / 4.0)); Settle(); } w.MouseUp(nach, MouseButton.Left); Settle(); }
            var r = C().Scene.Hits[e.Id]; var hist = d.History.Count; var m = new Point(r.X + r.W / 2, r.Y + r.H / 2); Zieh(Win(m), Win(m + new Point(100, 50)));
            Assert.Equal((e.X + 100, e.Y + 50), (E().X, E().Y)); Assert.Equal(hist + 1, d.History.Count);
            r = C().Scene.Hits[e.Id]; var g = new Point(r.X + r.W, r.Y + r.H); Zieh(Win(g), Win(g + new Point(30, 60))); Assert.Equal((e.B + 30, e.T + 60), (E().B, E().T));
            C().Focus(); w.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null); Settle(); Assert.Equal(e.X + 110, E().X);
            var vorher = d.Data.ToJsonString(); Tippe(w, "ga-breite", "breit"); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Contains("Breite", w.ProgramMessage(GK));
            Tippe(w, "ga-frost", "31.02."); Assert.Equal("", MainWindow.GaBuch(d).Frost); Tippe(w, "ga-frost", "15.5."); Assert.NotEqual("", MainWindow.GaBuch(d).Frost);
            C().Focus(); w.KeyPress(Key.Delete, RawInputModifiers.None, PhysicalKey.Delete, null); Settle(); Assert.Empty(MainWindow.GaBuch(d).Elemente); Tap(w, "prog-undo"); Assert.Single(MainWindow.GaBuch(d).Elemente);
            // Pflanzenliste: suchen, mit den Pfeiltasten wählen, setzen
            w.Find<TextBox>("ga-suche").Text = "toma"; Settle(); var liste = w.Find<ListBox>("ga-liste"); Assert.Single(liste.Items); w.Find<ListBoxItem>("ga-p-tomate").Focus(NavigationMethod.Tab); Settle(); if (liste.SelectedItem is null) { w.KeyPress(Key.Space, RawInputModifiers.None, PhysicalKey.Space, null); Settle(); }
            Tap(w, "ga-k-setzen"); Assert.Equal("tomate", Assert.Single(MainWindow.GaBuch(d).Pflanzungen).Pflanze);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-GARDEN-01 Dateien: Beispiel → PDF, SVG, ICS (ical.net) und CSV; Pflanzenliste einlesen, Aufgabe abhaken und anlegen")]
    public async Task Garten_dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, GK, "beispiel"); var b = MainWindow.GaBuch(d);
            Assert.Contains(b.Elemente.First(e => e.Art == "beet").Name, PdfText(Exportiere(w, GK, "pdf"))); Assert.Equal("svg", XDocument.Load(Exportiere(w, GK, "svg")).Root!.Name.LocalName);
            Assert.Equal(Garten.Termine(b, b.Jahr).Count(t => !t.Erledigt), Ical.Net.Calendar.Load(File.ReadAllText(Exportiere(w, GK, "ics")))!.Events.Count); Exportiere(w, GK, "csv");
            var f = Path.Combine(root, "Pflanzen.csv"); File.WriteAllText(f, "Name;Reihenabstand cm;Abstand cm\nZuckerwurz;30;25\nkaputt;x;1\n", new UTF8Encoding(true)); w.PickOverride = _ => Task.FromResult<string[]?>([f]);
            BueroAusbau_Ui.Cmd(w, "prog-cmd-ga-csv-in"); await Until(() => MainWindow.GaBuch(d).Eigene.Any(p => p.Name == "Zuckerwurz"), what: w.ProgramMessage(GK)); Assert.Contains("Zeile 3", w.ProgramMessage(GK));
            w.GaZeige(d, "aufgaben"); w.Show(GK); Settle(); var c = w.Find<CheckBox>("ga-t-0"); c.IsChecked = true; Settle(); Assert.Single(MainWindow.GaBuch(d).Erledigt, x => !b.Erledigt.Contains(x));
            var n = MainWindow.GaBuch(d).Aufgaben.Count; w.Find<TextBox>("ga-neu-tag").Text = $"01.03.{b.Jahr}"; w.Find<TextBox>("ga-neu-text").Text = "Beete lockern"; Tap(w, "ga-neu"); Assert.Equal(n + 1, MainWindow.GaBuch(d).Aufgaben.Count);
        }
        finally { w.Close(); }
    }

    // ======================= Renovieren =======================

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-RENOVATE-01 Raumblatt: 5 × 4 × 2,5 m mit Tür zeigt 43,22 m² Wand; Farbe 13,58 Liter → Packungen, eigener Preis, Kosten; falsche Eingabe und unmögliche Öffnung ändern nichts")]
    public void Reno_raumblatt()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, RK); Tap(w, "prog-first-step"); Tippe(w, "re-l", "5"); Tippe(w, "re-b", "4"); Tap(w, "re-o-tuer");
            RenoRaum R() => MainWindow.ReBuch(d).Raeume.Single(); Assert.Equal(45 - 0.885 * 2.01, Renovieren.Flaechen(R()).Wand, 3); // 2 × (5 + 4) × 2,5 − Tür
            var vorher = d.Data.ToJsonString(); Tippe(w, "re-l", "lang"); Assert.Equal(vorher, d.Data.ToJsonString()); Tippe(w, "re-o-h-0", "9"); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.NotEqual("", w.ProgramMessage(RK));
            w.ReNeueArbeit(d, "farbe"); w.Show(RK); Settle(); var a = R().Arbeiten.Single(); var soll = Renovieren.Flaechen(R()).Wand * a.Anstriche / a.Verbrauch * (1 + a.Reserve / 100); Assert.Equal(soll, Renovieren.Bedarf(R()).Single().Menge, 2); Assert.Equal(13.58, soll, 2); // 43,22 × 2 ÷ 7 × 1,1
            Assert.Contains("Liter", w.Find<TextBlock>("re-bedarf-0").Text); for (var i = 0; i < a.Packungen.Count; i++) Tippe(w, $"re-p-{i}-preis", i == 0 ? "20" : "40,50"); Assert.All(R().Arbeiten[0].Packungen, p => Assert.True(p.Preis > 0));
            BueroAusbau_Ui.Cmd(w, "prog-cmd-re-einkauf"); var k = Renovieren.Kosten(MainWindow.ReBuch(d)); Assert.True(k.Summe > 0); Assert.Equal(0, k.OhnePreis); Assert.Contains("€", w.Find<TextBlock>("re-liste-0-3").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823c STUDIO-RENOVATE-01 Übernahme und Dateien: Räume aus „Wohnung planen“ (Grundriss bleibt gleich), CSV einlesen, PDF, zwei CSV und Verlegeplan-SVG; unpassende Rolle zeigt eine Meldung statt Absturz")]
    public async Task Reno_dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, RK); BueroAusbau_Ui.Cmd(w, "prog-cmd-re-grundriss"); Assert.Contains("Wohnung planen", w.ProgramMessage(RK)); Assert.Empty(MainWindow.ReBuch(d).Raeume);
            var plan = Open(w, "architektur", "wohnung"); var alt = plan.Data.ToJsonString(); w.Show(RK); Settle(); BueroAusbau_Ui.Cmd(w, "prog-cmd-re-grundriss"); var n = MainWindow.ReBuch(d).Raeume.Count; Assert.True(n >= 4, w.ProgramMessage(RK)); Assert.Equal(alt, plan.Data.ToJsonString());
            var f = Path.Combine(root, "Räume.csv"); File.WriteAllText(f, "Raum;Länge m;Breite m;Höhe m\nKeller;4;3;2,2\nX;?;1;2\n", new UTF8Encoding(true)); w.PickOverride = _ => Task.FromResult<string[]?>([f]);
            BueroAusbau_Ui.Cmd(w, "prog-cmd-re-csv-in"); await Until(() => MainWindow.ReBuch(d).Raeume.Count == n + 1, what: w.ProgramMessage(RK)); Assert.Contains("Zeile 3", w.ProgramMessage(RK));
            d = Open2(w); Assert.Contains("Laminat Eiche", PdfText(Exportiere(w, RK, "pdf"))); Assert.Contains("Wohnzimmer", File.ReadAllText(Exportiere(w, RK, "csv"))); Assert.Contains("Laminat Eiche", File.ReadAllText(Exportiere(w, RK, "einkauf")));
            Assert.True(XDocument.Load(Exportiere(w, RK, "svg")).Descendants().Count(x => x.Name.LocalName is "rect" or "path" or "polygon") > 30); // jede Diele ist gezeichnet
            w.ReNeueArbeit(d, "tapete"); w.Show(RK); Settle(); Tippe(w, "re-a-l", "1"); Assert.NotNull(w.TryFind<Control>("re-bedarf-fehler")); w.ReZeige(d, "einkauf"); w.Show(RK); Settle(); Assert.NotNull(w.TryFind<Control>("re-fehler"));
        }
        finally { w.Close(); }
        static ProgramDocument Open2(MainWindow w) { w.ProgramNew(RK, "beispiel"); w.Show(RK); Settle(); return w.ProgramActive(RK)!; }
    }

    // ======================= KI =======================

    [AvaloniaTheory(DisplayName = "T-0823c KI: „beet.anlegen“ und „raum.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ ein Schritt, Rückgängig; Notizen gehen nicht an die KI")]
    [InlineData(false)] [InlineData(true)] // true: genau die Antworten, an denen der erste Echtlauf mit qwen3:14b gescheitert ist (Zentimeter statt Meter, Liste mit Befehlsnamen)
    public async Task Ki_vorschau_ja_rueckgaengig(bool krumm)
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            async Task Lauf(string key, string antwort, string prompt, Action<JsonObject> notiz, Action<ProgramDocument> check)
            {
                var ki = new FixedKi(_ => antwort); w.KiBackendsOverride = () => [ki]; var d = Open(w, key, "beispiel"); notiz(d.Data); w.Show(key); Settle(); var vor = d.Data.ToJsonString(); var h = d.History.Count;
                var ph = await Ask(w, key, prompt); Assert.True(ph == "vorschau", ph + ": " + w.AssistLast?.Message); Assert.Equal(vor, d.Data.ToJsonString()); Assert.NotEmpty(ki.Alles); Assert.DoesNotContain(ki.Alles, t => t.Contains("GEHEIM-77"));
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message); check(d); Assert.Contains("GEHEIM-77", d.Data.ToJsonString()); Assert.Equal(h + 1, d.History.Count);
                Tap(w, "assist-undo"); Assert.Equal(vor, d.Data.ToJsonString());
            }
            if (!krumm)
            {
                await Lauf(GK, Plan("beet.anlegen", new() { ["name"] = "Wurzelbeet", ["breite"] = "1,2", ["laenge"] = "3", ["pflanzen"] = "Möhren, Steckzwiebel" }), "Leg ein Beet mit Möhren und Zwiebeln an",
                    j => { var b = Garten.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, Garten.Json(b)); }, d => { var b = MainWindow.GaBuch(d); var e = b.Elemente.Single(x => x.Name == "Wurzelbeet"); Assert.Equal(2, b.Pflanzungen.Count(p => p.Beet == e.Id)); });
                await Lauf(RK, Plan("raum.anlegen", new() { ["name"] = "Arbeitszimmer", ["laenge"] = "4", ["breite"] = "3", ["hoehe"] = "2,5", ["tueren"] = "1", ["fenster"] = "2", ["arbeiten"] = "farbe, boden" }), "Leg ein Arbeitszimmer 4 × 3 m an, streichen und Boden",
                    j => { var b = Renovieren.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, Renovieren.Json(b)); }, d => { var r = MainWindow.ReBuch(d).Raeume.Single(x => x.Name == "Arbeitszimmer"); Assert.Equal(["farbe", "boden"], r.Arbeiten.Select(a => a.Art)); Assert.Equal(3, r.Oeffnungen.Sum(o => o.Anzahl)); });
            }
            else
            {
                await Lauf(GK, Plan("beet.anlegen", new() { ["name"] = "Wurzelbeet", ["breite"] = 120, ["laenge"] = 300, ["pflanzen"] = "Möhre,Steckzwiebel" }), "Leg noch ein Beet mit Möhren und Zwiebeln an",
                    j => { var b = Garten.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, Garten.Json(b)); }, d => { var e = MainWindow.GaBuch(d).Elemente.Single(x => x.Name == "Wurzelbeet"); Assert.Equal((120d, 300d), (e.B, e.T)); });
                await Lauf(RK, Plan("raum.anlegen", new() { ["name"] = "Arbeitszimmer", ["laenge"] = 4, ["breite"] = 3, ["hoehe"] = 2.5, ["tueren"] = 1, ["fenster"] = 2, ["arbeiten"] = new JsonArray("a-farbe", "a-boden") }), "Leg noch ein Arbeitszimmer 4 × 3 m an, streichen und Boden",
                    j => { var b = Renovieren.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, Renovieren.Json(b)); }, d => { var r = MainWindow.ReBuch(d).Raeume.Single(x => x.Name == "Arbeitszimmer"); Assert.Equal(["farbe", "boden"], r.Arbeiten.Select(a => a.Art)); Assert.Equal((400d, 300d, 250d), (r.L, r.B, r.H)); });
            }
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
        static void Setze(JsonObject ziel, JsonObject neu) { ziel.Clear(); foreach (var (k, v) in neu) ziel[k] = v?.DeepClone(); }
    }

    [Fact(DisplayName = "T-0823c KiCheck: Die KI darf nur neue Beete und neue Räume ohne Preise anlegen; Änderungen an Vorhandenem werden abgelehnt, Notizen und eigene Aufgaben fehlen in der KI-Sicht")]
    public void Ki_check()
    {
        static GartenBuch G() { var x = Garten.Lesen(Garten.Json(Garten.BeispielBuch(2027))); x.Notiz = "privat"; return x; } static RenoBuch R() { var x = Renovieren.BeispielBuch(); x.Notiz = "privat"; return x; }
        var a = Garten.Json(G()); var g = G(); Garten.Neues(g, "beet", 100, 200, "Neu"); Assert.Null(MainWindow.GaKiCheck(a, Garten.Json(g)));
        g = G(); g.Elemente[0].X += 10; Assert.NotNull(MainWindow.GaKiCheck(a, Garten.Json(g))); g = G(); g.Notiz = ""; Assert.NotNull(MainWindow.GaKiCheck(a, Garten.Json(g))); Assert.DoesNotContain("privat", MainWindow.GaKiSicht(a).ToJsonString());
        var c = Renovieren.Json(R()); var r = R(); var n = Renovieren.NeuerRaum(r, "Neu", 300, 300, 250); n.Arbeiten.Add(Renovieren.Neu("farbe")); Assert.Null(MainWindow.ReKiCheck(c, Renovieren.Json(r)));
        n.Arbeiten[0].Packungen[0].Preis = 9; Assert.Contains("Preise", MainWindow.ReKiCheck(c, Renovieren.Json(r))); r = R(); r.Raeume[0].L = 501; Assert.NotNull(MainWindow.ReKiCheck(c, Renovieren.Json(r))); Assert.DoesNotContain("privat", MainWindow.ReKiSicht(c).ToJsonString());
    }

    [AvaloniaFact(DisplayName = "T-0823c (STUDIO-GARDEN-01, STUDIO-RENOVATE-01) ECHT: lokale KI (Ollama) legt ein Beet und einen Raum an (nur mit TRENDO_T0823C_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0823C_ECHT") is not { Length: > 0 } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0823C_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        Directory.CreateDirectory(beleg); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) => log.AppendLine(s); var ergebnis = new List<bool>();
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); w.Intel.LocalFirstAnswerTimeout = TimeSpan.FromMinutes(8); _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            L("# T-0823c ECHT: lokale KI in „Garten planen“ und „Renovieren & Material“"); L(""); L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · Ollama 127.0.0.1:11434 · Modell: {w.KiModelChoice.Model}"); L("");
            async Task<bool?> Versuch(string key, string prompt, Func<ProgramDocument, string> check)
            {
                var d = Open(w, key, "beispiel"); var vor = d.Data.ToJsonString(); var h = d.History.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); var phase = await Ask(w, key, prompt, 900_000, true);
                L($"- Auftrag: {prompt}"); L($"- Nach {sw.Elapsed.TotalSeconds:F0} s: {phase} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); Assert.Equal(vor, d.Data.ToJsonString());
                if (phase != "vorschau") { L("- KEINE Vorschau"); L(""); if (phase is "fragen" or "fehler") Tap(w, "assist-close"); return null; }
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000); var ok = w.AssistLast!.Value.Phase == "fertig" && d.History.Count == h + 1; L($"- Nach „Ja, behalten“: {w.AssistLast.Value.Phase}. {(ok ? check(d) : w.AssistLast.Value.Message)}");
                Tap(w, "assist-undo"); L($"- Rückgängig, Dokument wie vorher: {vor == d.Data.ToJsonString()}"); L($"- Ergebnis: {(ok ? "bestanden" : "NICHT bestanden")}"); L(""); return ok;
            }
            async Task Lauf(string key, string prompt, Func<ProgramDocument, string> check) { L("## " + key); ergebnis.Add(await Versuch(key, prompt, check) ?? await Versuch(key, prompt, check) ?? false); }
            await Lauf(GK, "Leg ein Beet „Wurzelbeet“ an, 1,2 m breit und 3 m lang, mit Möhre und Steckzwiebel.", d => { var b = MainWindow.GaBuch(d); var e = b.Elemente[^1]; return $"Beet „{e.Name}“ {e.B} × {e.T} cm, {string.Join(", ", b.Pflanzungen.Where(p => p.Beet == e.Id).Select(p => p.Pflanze))}"; });
            await Lauf(RK, "Leg ein Arbeitszimmer an, 4 m lang, 3 m breit, 2,5 m hoch, eine Tür, zwei Fenster. Ich will streichen und den Boden neu verlegen.", d => { var r = MainWindow.ReBuch(d).Raeume[^1]; return $"Raum „{r.Name}“ {r.L} × {r.B} × {r.H} cm, {r.Oeffnungen.Sum(o => o.Anzahl)} Öffnungen, {string.Join(", ", r.Arbeiten.Select(a => a.Art))}"; });
        }
        catch (Exception e) { L("FEHLER: " + e.Message); throw; }
        finally { File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false)); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close(); }
        Assert.All(ergebnis, Assert.True);
    }
}
