using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f3: Text über der Grenze geht auf keinem Weg verloren; Antworten im Quiz bleiben unter der Maus lesbar. Kein Netz, keine Bild-KI.</summary>
[Collection("Claude")]
public class T0829f3_Ui
{
    const string K = "quellen-programm", B = "bild-ki-programm";

    static (MainWindow W, ProgramDocument D) Offen(string key = K)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1600; w.ProgramBand = false; w.AutoSaveDocs = false;
        w.ProgramNew(key, "beispiel"); w.ProgramNew(key, "beispiel"); w.Show(key); Pump(); return (w, w.ProgramActive(key)!);
    }
    static void Setze(MainWindow w, string feld, string text) { var b = Get<TextBox>(w, feld); b.BringIntoView(); b.Focus(); b.Text = text; Pump(); }
    /// <summary>Text mit genau n Zeichen; mehrzeilig in kurzen Zeilen, wie ihn jemand einfügt.</summary>
    static string Lang(int n, bool zeilen = true) => (zeilen ? string.Concat(Enumerable.Repeat("xxxx xxxx xxxx xxxx xxxx xxxx xxxx xxxx xxxx xxxx" + (char)10, n / 50 + 1)) : new string('x', n))[..(n - 6)] + " Ende.";
    static string Fuer(string feld) => Lang(Felder[feld].Laenge, feld is "cite-notes" or "cite-q-text");
    static string Daten(MainWindow w, string key = K) => string.Join("\n", w.ProgramDocs(key).Select(d => d.Data.ToJsonString()));

    static readonly Dictionary<string, (string Reiter, int Laenge, string Was)> Felder = new()
    {
        ["cite-notes"] = ("cite-tab-notizen", 200_300, "Notizen"), ["cite-q-text"] = ("cite-tab-zitate", 100_300, "Zitat"), ["cite-f-title"] = ("cite-tab-angaben", 20_300, "Titel"),
        ["cite-tag-new"] = ("cite-tab-notizen", 300, "Schlagwort"), ["cite-col-new"] = ("cite-tab-angaben", 300, "Sammlung"),
    };

    static Button FensterZu(MainWindow w) => w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "win-close-" + w.Windows.Active!.Id);
    static void Geh(MainWindow w, string weg)
    {
        Weile(); switch (weg)
        {
            case "reiter": Click(w, Get<Button>(w, "cite-tab-angaben") is not null && Find<TextBox>(w, "cite-f-title") is not null ? "cite-tab-notizen" : "cite-tab-angaben"); break;
            case "quelle": { var l = Get<ListBox>(w, "cite-list"); l.SelectedIndex = l.SelectedIndex == 0 ? 1 : 0; Pump(); break; }
            case "quelle-maus": { var l = Get<ListBox>(w, "cite-list"); ClickAt(w, At(w, l.ContainerFromIndex(l.SelectedIndex == 0 ? 1 : 0)!)); break; }
            case "dokument": Click(w, "prog-tab-" + (1 - w.ProgramDocs(K).IndexOf(w.ProgramActive(K)!))); break;
            case "programm": { var c = Get<Control>(w, "cite-count"); ClickAt(w, At(w, c)); w.Show("notes"); Pump(); break; } // nach einem Klick im Fenster öffnet das Ziel in demselben Fenster
            case "fenster": w.CloseWindow(w.Windows.Active!.Id); Pump(); break;
            default: throw new ArgumentException(weg);
        }
    }
    static bool Weg(MainWindow w, string weg, string feld, string? dok, string? sel) => weg switch
    {
        "dokument" => w.ProgramActive(K)!.Id != dok, "programm" => w.CurrentView == "notes", "fenster" => w.Windows.Stack.All(x => x.Page != K),
        "reiter" => Find<TextBox>(w, feld) is null, _ => w.ProgramActive(K)!.Id == dok && (string?)Aus(w) != sel,
    };
    static object? Aus(MainWindow w) { var l = Get<ListBox>(w, "cite-list"); return l.SelectedIndex.ToString(); }

    public static TheoryData<string, string> Wege()
    {
        var d = new TheoryData<string, string>();
        foreach (var weg in new[] { "reiter", "quelle", "quelle-maus", "dokument", "programm", "fenster" }) foreach (var f in new[] { "cite-notes", "cite-q-text", "cite-f-title", "cite-tag-new" }) if (weg is "dokument" or "programm" or "fenster" || f is "cite-notes" or "cite-tag-new" || weg == "reiter") d.Add(weg, f);
        foreach (var weg in new[] { "dokument", "programm", "fenster" }) d.Add(weg, "cite-col-new");
        return d;
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Zu langer Text: der Wechsel fragt nach, der Text bleibt, dieselbe Wahl noch einmal wechselt"), MemberData(nameof(Wege))]
    public void Wechsel_fragt(string weg, string feld)
    {
        var (w, d) = Offen(); var (reiter, _, was) = Felder[feld];
        try
        {
            Click(w, reiter); var sel = (string?)Aus(w); var vorher = Daten(w); var text = Fuer(feld); Setze(w, feld, text);
            Geh(w, weg); Assert.False(Weg(w, weg, feld, d.Id, sel), "gewechselt, ohne zu fragen");
            Assert.Equal(text, Get<TextBox>(w, feld).Text); Assert.Equal(vorher, Daten(w)); var frage = Get<TextBlock>(w, "eingabe-frage-text").Text!; Assert.Contains($"„{was}“ ist zu lang", frage); Assert.Contains("höchstens", frage);
            Assert.Null(Find<Control>(w, "prog-eingabe")); if (feld == "cite-notes") Bild(w, "frage-" + weg);
            Geh(w, weg); Assert.True(Weg(w, weg, feld, d.Id, sel), "die zweite Aufforderung wechselt nicht: Dauerblockade"); Assert.Equal(vorher, Daten(w));
            if (w.CurrentView != K) { w.Show(K); Pump(); } Assert.Null(Find<Control>(w, "eingabe-frage")); Assert.DoesNotContain("zu lang", w.ProgramMessage(K) ?? "");
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Zu langer Text: „Text verbessern“, kürzen, dann geht der Wechsel ohne Rückfrage und der Text steht im Dokument"), InlineData("reiter", "cite-notes"), InlineData("dokument", "cite-notes"), InlineData("fenster", "cite-notes"), InlineData("quelle", "cite-tag-new"), InlineData("dokument", "cite-col-new")]
    public void Verbessern(string weg, string feld)
    {
        var (w, d) = Offen(); var (reiter, n, _) = Felder[feld];
        try
        {
            Click(w, reiter); var sel = (string?)Aus(w); Setze(w, feld, Fuer(feld)); Geh(w, weg); Click(w, "eingabe-frage-bleiben"); Assert.Null(Find<Control>(w, "eingabe-frage")); var b = Get<TextBox>(w, feld); Assert.Equal(n, b.Text!.Length); Assert.True(b.IsFocused);
            b.Text = "Kurz und gut"; Pump(); Geh(w, weg); Assert.True(Weg(w, weg, feld, d.Id, sel)); Assert.Contains("Kurz und gut", d.Data.ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f3 Zu langer Text: der Knopf „Ohne diesen Text weiter“ wechselt; ein danach geänderter Text wird neu erfragt")]
    public void Knopf_weiter()
    {
        var (w, d) = Offen();
        try
        {
            Click(w, "cite-tab-notizen"); Setze(w, "cite-notes", Lang(200_300)); Geh(w, "dokument"); Setze(w, "cite-notes", Lang(200_400)); Geh(w, "dokument"); Assert.Equal(d, w.ProgramActive(K)); Assert.Equal(200_400, Get<TextBox>(w, "cite-notes").Text!.Length); // anderer Text: neue Frage
            Click(w, "eingabe-frage-weiter"); Assert.NotEqual(d, w.ProgramActive(K)); Assert.DoesNotContain("xxxx", Daten(w));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Zu langer Text: Sortieren, andere Ansicht und Startseite zeichnen neu, der Text bleibt im Feld"), InlineData("cite-notes"), InlineData("cite-tag-new"), InlineData("cite-col-new"), InlineData("cite-q-text")]
    public void Neuzeichnen(string feld)
    {
        var (w, _) = Offen(); var (reiter, n, _) = Felder[feld];
        try
        {
            Click(w, reiter); var text = Fuer(feld); Setze(w, feld, text); void Da(string wo) { Pump(); Assert.True(Get<TextBox>(w, feld).Text == text, wo); }
            foreach (var k in new[] { "cite-sort-titel", "cite-view-verzeichnis", "cite-view-liste" }) { Click(w, k); Da(k); }
            w.Show(K); Da("neu gezeichnet"); w.Show("start"); Pump(); w.Show(K); Da("Startseite und zurück");
            w.Show("start"); Pump(); w.FocusWindow(w.Windows.Stack.Last(x => x.Page == K).Id); Da("Startseite und zurück über die Taskleiste");
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Zu langer Text: Trendo schließen fragt einmal nach, auch wenn ein anderes Fenster vorn ist; Windows hält es nie auf"), InlineData("cite-notes", false), InlineData("cite-q-text", false), InlineData("cite-f-title", false), InlineData("cite-tag-new", false), InlineData("cite-col-new", false), InlineData("cite-notes", true), InlineData("cite-tag-new", true)]
    public void Trendo_schliessen(string feld, bool hinten)
    {
        var (w, d) = Offen(); var (reiter, n, _) = Felder[feld];
        try
        {
            Click(w, reiter); var vorher = Daten(w); Setze(w, feld, Fuer(feld)); if (hinten) { w.Show("start"); Pump(); }
            Assert.False(w.EingabeVorSchliessen(WindowCloseReason.OSShutdown, false)); Assert.True(Schliesst(w)); Pump(); Assert.Equal(K, w.CurrentView); Assert.Equal(n, Get<TextBox>(w, feld).Text!.Length); Assert.Contains("zu lang", Get<TextBlock>(w, "prog-eingabe-text").Text);
            Weile(); Assert.False(Schliesst(w)); Assert.Equal(vorher, Daten(w));
        }
        finally { w.Close(); }
    }
    /// <summary>true = Trendo hält das Schließen auf.</summary>
    static bool Schliesst(MainWindow w) { var m = typeof(MainWindow).GetMethod("SchliessenHaelt", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); return m is null ? w.EingabeVorSchliessen(WindowCloseReason.WindowClosing, false) : (bool)m.Invoke(w, [WindowCloseReason.WindowClosing, false])!; }

    [AvaloniaFact(DisplayName = "T-0829f3 Befehl mit zu langem Text: „Neue Quelle“ hält beim ersten Mal an, danach fragt der Wechsel; der Text landet nie bei einer anderen Quelle")]
    public void Befehl_wechselt_quelle()
    {
        var (w, d) = Offen();
        try
        {
            Click(w, "cite-tab-angaben"); var sel = (string?)Aus(w); var titel = Get<TextBox>(w, "cite-f-title").Text; Setze(w, "cite-f-title", Lang(20_300, false)); var n = MainWindow.CiteSources(d).Count;
            for (var i = 0; i < 2; i++) { var c = Get<Control>(w, "cite-count"); ClickAt(w, At(w, c)); Get<Button>(w, "cite-copy").Focus(); Pump(); w.ProgramRun(K, () => w.CiteAdd(d, "buch")); Pump(); }
            Assert.Equal(20_300, Get<TextBox>(w, "cite-f-title").Text!.Length); Assert.All(MainWindow.CiteSources(d), s => Assert.True(s.Title.Length < 1000)); Assert.Contains(MainWindow.CiteSources(d), s => s.Title == titel);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f3 Claude verwirft keinen Text der Person: er wechselt nicht, auch nicht beim zweiten Mal")]
    public async Task Claude_verwirft_nicht()
    {
        var (w, d) = Offen();
        try
        {
            Click(w, "cite-tab-notizen"); Setze(w, "cite-notes", Lang(200_300)); var ziel = "prog-tab-" + (1 - w.ProgramDocs(K).IndexOf(d));
            for (var i = 0; i < 2; i++) { var grund = await w.KiSchrittAusfuehren(K, () => Get<Button>(w, ziel).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent))); Pump(); Assert.Contains("zu lang", grund); Assert.Equal(d, w.ProgramActive(K)); Assert.Equal(200_300, Get<TextBox>(w, "cite-notes").Text!.Length); }
            Geh(w, "dokument"); Assert.Equal(d, w.ProgramActive(K)); // jetzt fragt Trendo die Person; Claude darf nicht für sie antworten
            Weile(); var g = await w.KiSchrittAusfuehren(K, () => Get<Button>(w, "eingabe-frage-weiter").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent))); Pump(); Assert.NotNull(g); Assert.Equal(200_300, Get<TextBox>(w, "cite-notes").Text!.Length);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Bilder mit KI: ein langer Auftrag geht beim Wechseln und Schließen nicht verloren; erst das Malen lehnt ihn ab"), InlineData("dokument"), InlineData("programm"), InlineData("fenster"), InlineData("start"), InlineData("trendo")]
    public void Bilder(string weg)
    {
        var (w, d) = Offen(B);
        try
        {
            foreach (var (feld, key) in new[] { ("img-prompt", "prompt") }.Where(f => Find<TextBox>(w, f.Item1) is not null))
            {
                var text = Lang(230_000); Setze(w, feld, text);
                switch (weg)
                {
                    case "dokument": Click(w, "prog-tab-" + (1 - w.ProgramDocs(B).IndexOf(d))); Assert.NotEqual(d, w.ProgramActive(B)); Click(w, "prog-tab-" + w.ProgramDocs(B).IndexOf(d)); break;
                    case "programm": w.Show("notes"); Pump(); w.Show(B); Pump(); break;
                    case "start": w.Show("start"); Pump(); w.Show(B); Pump(); break;
                    case "fenster": w.CloseWindow(w.Windows.Active!.Id); Pump(); w.Show(B); Pump(); break;
                    case "trendo": Assert.False(Schliesst(w)); break;
                }
                Assert.Equal(text, d.Text(key)); Assert.Equal(text, Get<TextBox>(w, feld).Text);
            }
            Assert.NotNull(Find<TextBox>(w, "img-prompt")); Assert.Contains("zu lang", ImageAiKit.TooLong(d.Text("prompt"), "Die Beschreibung"));
        }
        finally { w.Close(); }
    }

    // ---------------- Quiz: Maus über einer Antwort ----------------

    public static TheoryData<string, string> Stile() { var d = new TheoryData<string, string>(); foreach (var s in new[] { "trendo", "windows", "mac", "linux" }) foreach (var t in new[] { "dunkel", "hell" }) d.Add(s, t); return d; }

    internal static List<string> UnterDerMaus(MainWindow w, Func<Button, bool> welche)
    {
        var r = new List<string>(); var namen = w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled && b.Name is { Length: > 0 } && welche(b)).Select(b => b.Name!).ToList(); Assert.NotEmpty(namen);
        foreach (var n in namen)
        {
            var b = Get<Button>(w, n); b.BringIntoView(); Pump(); var p = At(w, Get<Button>(w, n)); w.MouseMove(new Point(1, 1)); w.MouseMove(p); Takt(w); b = Get<Button>(w, n); Assert.True(b.IsPointerOver, n + ": Maus liegt nicht darüber"); r.AddRange(T0829dHilfe.Kontraste(b).Select(x => n + " Maus: " + x));
            w.MouseDown(p, MouseButton.Left); Takt(w); Assert.True(b.IsPressed, n + " nicht gedrückt"); r.AddRange(T0829dHilfe.Kontraste(b).Select(x => n + " gedrückt: " + x)); w.MouseMove(new Point(1, 1)); w.MouseUp(new Point(1, 1), MouseButton.Left); Takt(w);
        }
        return r;
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Quiz: jede Antwort bleibt unter der Maus und gedrückt lesbar (mindestens 4,5:1), im Spiel und im Editor"), MemberData(nameof(Stile))]
    public void Quiz_maus(string stil, string design)
    {
        const string Q = "quiz-programm"; var (w, root) = T0829dHilfe.Fenster(stil, design);
        try
        {
            w.ProgramNew(Q, "leer"); var d = w.ProgramActive(Q)!; var schlecht = new List<string>(); var viele = string.Join(",", Enumerable.Range(0, QuizKit.MaxAntworten).Select(i => $$"""{"text":"Antwort {{i}}","richtig":{{(i == 0 ? "true" : "false")}}}"""));
            foreach (var typ in new[] { "auswahl", "mehrfach", "wahrfalsch", "reihenfolge" })
            {
                var antworten = typ == "wahrfalsch" ? """{"text":"Wahr","richtig":true},{"text":"Falsch","richtig":false}""" : viele;
                var q = QuizOf(d); q.Fragen.Clear(); q.Fragen.Add(new QuizFrage { Typ = typ, Text = "Welche?", Antworten = System.Text.Json.JsonSerializer.Deserialize<List<QuizAntwort>>($"[{antworten}]", new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })! });
                w.QuizChange(d, "Test", x => { x.Fragen.Clear(); x.Fragen.AddRange(q.Fragen); }); w.Show(Q); Pump();
                if (typ is "wahrfalsch") schlecht.AddRange(UnterDerMaus(w, b => b.Name!.EndsWith("-wahr", StringComparison.Ordinal) || b.Name!.EndsWith("-falsch", StringComparison.Ordinal)).Select(x => "Editor: " + x));
                w.QuizStartPlay(d, 1); w.Show(Q); Pump(); T0829dHilfe.Bild(w, $"quiz-maus-{stil}-{design}-{typ}");
                schlecht.AddRange(UnterDerMaus(w, b => b.Name!.Contains("-opt-") || typ == "reihenfolge" && System.Text.RegularExpressions.Regex.IsMatch(b.Name!, "-(auf|ab)-\\d+$")).Select(x => typ + ": " + x));
                Click(w, "quiz-play-stop");
            }
            Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }
    [AvaloniaTheory(DisplayName = "T-0829f3 Andere farbige Knöpfe mit heller Schrift (Not-Stopp, Kasse, Themen im Bilder-Finder, Markierfarben) bleiben unter der Maus und gedrückt lesbar"), MemberData(nameof(Stile))]
    public async Task Andere_knoepfe(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design);
        try
        {
            var schlecht = new List<string>(); w.MediaTab = "bilder"; w.Kasse.Shop.Products.Add(new("Kaffee", "", 0, 10.0, 5, 0, 0));
            w.Show("verkaufen"); Pump(); schlecht.AddRange(UnterDerMaus(w, b => b.Name!.StartsWith("kasse-art-", StringComparison.Ordinal)));
            if (Find<Button>(w, "nav-notstopp") is { IsEffectivelyVisible: true }) schlecht.AddRange(UnterDerMaus(w, b => b.Name == "nav-notstopp"));
            w.Show("assets"); Pump(); schlecht.AddRange(UnterDerMaus(w, b => b.Name!.StartsWith("mb-theme-", StringComparison.Ordinal)));
            w.ReaderFetchOverride = u => Task.FromResult(("text/html", "<html><head><title>Bienen</title></head><body><p>Wildbienen bestäuben viele Pflanzen. Sie brauchen offene Bodenstellen zum Nisten.</p></body></html>", u));
            await w.ReadUrlAsync("https://www.example.org/bienen"); w.Show("recherche"); Pump(); T0829dHilfe.Bild(w, $"marken-{stil}-{design}"); schlecht.AddRange(UnterDerMaus(w, b => b.Name is "rs-mark-gelb" or "rs-mark-gruen" or "rs-mark-blau" or "rs-mark-rot"));
            Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f3 Rückfrage beim Wechseln: Text und Knöpfe sind in jedem Stil lesbar, auch unter der Maus und gedrückt"), MemberData(nameof(Stile))]
    public void Frage_lesbar(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design);
        try
        {
            w.ProgramNew(K, "beispiel"); w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); Setze(w, "cite-col-new", Lang(300)); Geh(w, "dokument"); T0829dHilfe.Bild(w, $"frage-{stil}-{design}");
            var schlecht = T0829dHilfe.Kontraste(Get<Border>(w, "eingabe-frage")); schlecht.AddRange(UnterDerMaus(w, b => b.Name!.StartsWith("eingabe-frage-", StringComparison.Ordinal))); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }

    [AvaloniaFact(DisplayName = "T-0829f3 Zusammenführen: Claude ändert die Auswahl der Person nicht")]
    public async Task Claude_waehlt_nicht()
    {
        var (w, d) = Offen();
        try
        {
            static JsonObject Q(string id, string verlag) => new() { ["id"] = id, ["kind"] = "buch", ["title"] = "Gärten und Böden", ["authors"] = "Muster, Erika", ["year"] = "2024", ["publisher"] = verlag };
            d.Edit("Zwillinge", x => { x["sources"] = new JsonArray(Q("a", "Eins"), Q("b", "Zwei")); x["quotes"] = new JsonArray(); }); w.Show(K); Pump(); Click(w, "cite-merge"); Assert.True(Find<RadioButton>(w, "cite-m-publisher-0") is not null, w.ProgramMessage(K) + " / " + d.Data.ToJsonString() + " / " + string.Join(",", w.GetVisualDescendants().OfType<RadioButton>().Select(r => r.Name))); Assert.True(Get<RadioButton>(w, "cite-m-publisher-0").IsChecked);
            Assert.NotNull(await w.KiSchrittAusfuehren(K, () => Get<RadioButton>(w, "cite-m-publisher-1").IsChecked = true)); Pump(); Assert.True(Get<RadioButton>(w, "cite-m-publisher-0").IsChecked);
            Click(w, "cite-m-publisher-1"); Click(w, "cite-merge-do"); Assert.Equal("Zwei", Assert.Single(MainWindow.CiteSources(d)).Publisher);
        }
        finally { w.Close(); }
    }

    static Quiz QuizOf(ProgramDocument d) => MainWindow.QuizOf(d);
}
