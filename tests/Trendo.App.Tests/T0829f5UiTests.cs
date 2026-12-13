using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f5: Befehle mit zu langem Text fragen nach, auch vor dem Design- und Stilwechsel; Lesetext und Knöpfe sind in jedem Stil lesbar. Kein Netz, keine KI.</summary>
[Collection("Claude")]
public class T0829f5_Ui
{
    const string K = "quellen-programm";
    static readonly Dictionary<string, (string Reiter, int Laenge)> Felder = new() { ["cite-notes"] = ("cite-tab-notizen", 200_300), ["cite-f-title"] = ("cite-tab-angaben", 20_300), ["cite-tag-new"] = ("cite-tab-notizen", 300) };

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<MainWindow, string> Ordner = [];
    static string Wo(MainWindow w) => Ordner.TryGetValue(w, out var o) ? o : throw new InvalidOperationException();
    static (MainWindow W, ProgramDocument D, string Text) Zulang(string feld = "cite-notes")
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); Ordner.Add(w, root); w.Width = 1600; w.Height = 1600; w.ProgramBand = false; w.AutoSaveDocs = false;
        w.ProgramNew(K, "beispiel"); w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); Click(w, Felder[feld].Reiter);
        var n = Felder[feld].Laenge - 6; var text = (feld == "cite-notes" ? string.Concat(Enumerable.Repeat(new string('x', 49) + (char)10, n / 50 + 1))[..n] : new string('x', n)) + " Ende."; var b = Get<TextBox>(w, feld); b.Focus(); b.Text = text; Pump(); return (w, w.ProgramActive(K)!, text);
    }
    static void Druecken(MainWindow w, string name) { Get<Button>(w, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(); }
    static string Daten(MainWindow w) => string.Join("\n", w.ProgramDocs(K).Select(d => d.Data.ToJsonString()));

    static string Gewaehlt(MainWindow w) => MainWindow.CiteSources(w.ProgramActive(K)!).Single(s => s.Title == "Wasser sparen im Garten").Id; // im Beispiel gewählt
    static void Befehl(MainWindow w, string was)
    {
        switch (was)
        {
            case "neu": Press(w, PhysicalKey.N, RawInputModifiers.Control); break;
            case "löschen": if (Find<Button>(w, "cite-remove") is { IsEffectivelyVisible: true }) Click(w, "cite-remove"); else { var d = w.ProgramActive(K)!; w.ProgramRun(K, () => w.CiteRemove(d, Gewaehlt(w))); Pump(); } break; // so ruft ihn die Entf-Taste in der Liste auf
            case "quelle": { var d = w.ProgramActive(K)!; w.ProgramRun(K, () => w.CiteAdd(d, "buch")); Pump(); break; }
            default: throw new ArgumentException(was);
        }
    }

    [AvaloniaTheory(DisplayName = "T-0829f5 Zu langer Text: „Neues Dokument“, „Quelle löschen“ und „Neue Quelle“ fragen nach; der Knopf „Ohne diesen Text weiter“ führt den Befehl aus"),
     InlineData("neu", "cite-notes"), InlineData("neu", "cite-f-title"), InlineData("neu", "cite-tag-new"), InlineData("löschen", "cite-notes"), InlineData("löschen", "cite-tag-new"), InlineData("löschen", "cite-f-title"), InlineData("quelle", "cite-notes")]
    public void Befehl_fragt(string was, string feld)
    {
        var (w, d, text) = Zulang(feld);
        try
        {
            var vorher = Daten(w); var quellen = MainWindow.CiteSources(d).Count;
            for (var i = 0; i < 3; i++)
            {
                Befehl(w, was); Assert.True(Find<TextBox>(w, feld)?.Text == text, $"Versuch {i + 1}: Text weg"); Assert.Equal(vorher, Daten(w)); Assert.Equal(2, w.ProgramDocs(K).Count);
                var frage = Get<TextBlock>(w, "eingabe-frage-text").Text!; Assert.Contains("zu lang", frage); Assert.Contains("Ohne diesen Text weiter", frage); Assert.Null(Find<Control>(w, "prog-msg"));
            }
            T0829dHilfe.Bild(w, $"befehl-{was}-{feld}"); Click(w, "eingabe-frage-weiter"); Assert.DoesNotContain("xxxx", Daten(w)); Assert.DoesNotContain("zu lang", w.ProgramMessage(K)); Assert.Null(Find<Control>(w, "eingabe-frage"));
            if (was == "neu") { Assert.Equal(3, w.ProgramDocs(K).Count); Assert.NotEqual(d, w.ProgramActive(K)); Assert.Equal(vorher, string.Join("\n", w.ProgramDocs(K).Take(2).Select(x => x.Data.ToJsonString()))); }
            else { Assert.Equal(quellen + (was == "löschen" ? -1 : 1), MainWindow.CiteSources(d).Count); w.ProgramRun(K, () => d.Undo()); Pump(); Assert.Equal(vorher, Daten(w)); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f5 Zu langer Text: „Quelle entfernen“ per Maus fragt beim ersten Klick; „Text verbessern“ lässt alles stehen")]
    public void Loeschen_maus()
    {
        var (w, d, text) = Zulang("cite-f-title");
        try
        {
            var n = MainWindow.CiteSources(d).Count; Click(w, "cite-remove"); Assert.Equal(n, MainWindow.CiteSources(d).Count); Assert.Equal(text, Get<TextBox>(w, "cite-f-title").Text);
            Click(w, "eingabe-frage-bleiben"); Assert.Null(Find<Control>(w, "eingabe-frage")); Assert.Equal(text, Get<TextBox>(w, "cite-f-title").Text); Assert.True(Get<TextBox>(w, "cite-f-title").IsFocused);
            Get<TextBox>(w, "cite-f-title").Text = "Kurz und gut"; Pump(); Click(w, "cite-remove"); Assert.Equal(n - 1, MainWindow.CiteSources(d).Count); Assert.Null(Find<Control>(w, "eingabe-frage"));
            Press(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Contains(MainWindow.CiteSources(d), s => s.Title == "Kurz und gut");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f5 Rückgängig nähme die neue Quelle samt zu langer Notiz weg: auch beim zweiten Klick fragt Trendo erst")]
    public void Rueckgaengig_fragt()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1600; w.ProgramBand = true; w.AutoSaveDocs = false;
        try
        {
            Directory.CreateDirectory(root); w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); var d = w.ProgramActive(K)!; var n = MainWindow.CiteSources(d).Count;
            w.ProgramRun(K, () => w.CiteAdd(d, "buch")); Pump(); Click(w, "cite-tab-notizen"); var text = new string('x', 200_300); var b = Get<TextBox>(w, "cite-notes"); b.Focus(); b.Text = text; Pump();
            for (var i = 0; i < 3; i++) { Click(w, "prog-undo"); Assert.Equal(n + 1, MainWindow.CiteSources(d).Count); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.Contains("zu lang", Get<TextBlock>(w, "eingabe-frage-text").Text); }
            Click(w, "eingabe-frage-weiter"); Assert.Equal(n, MainWindow.CiteSources(d).Count); Assert.Null(Find<Control>(w, "eingabe-frage"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f5 Zu langer Text: die Antwort auf einen Befehl geht auch nur mit der Tastatur; Claude darf sie nicht geben")]
    public async Task Tastatur_und_Claude()
    {
        var (w, _, text) = Zulang();
        try
        {
            Befehl(w, "neu"); var b = Get<Button>(w, "eingabe-frage-weiter"); Assert.True(b.Focusable && b.IsTabStop, "mit der Tastatur nicht erreichbar");
            Assert.NotNull(await w.KiSchrittAusfuehren(K, () => Get<Button>(w, "eingabe-frage-weiter").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)))); Pump(); Assert.Equal(2, w.ProgramDocs(K).Count); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text);
            Get<Button>(w, "eingabe-frage-weiter").Focus(NavigationMethod.Tab); Pump(); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.True(Get<Button>(w, "eingabe-frage-weiter").IsFocused); Press(w, PhysicalKey.Enter); Assert.Equal(3, w.ProgramDocs(K).Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f5 Nach „Trotzdem schließen“ steht die Meldung „zu lang“ nicht mehr da"), InlineData(false), InlineData(true)]
    public void Alte_meldung(bool knopf)
    {
        var (w, d, _) = Zulang();
        try
        {
            Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Contains("zu lang", Get<TextBlock>(w, "prog-eingabe-text").Text);
            if (knopf) Click(w, "prog-eingabe-zu"); else Press(w, PhysicalKey.W, RawInputModifiers.Control);
            Assert.DoesNotContain(d, w.ProgramDocs(K)); Assert.DoesNotContain("zu lang", w.ProgramMessage(K)); Assert.Null(w.ProgramError(K)); Assert.Null(Find<Control>(w, "prog-eingabe"));
        }
        finally { w.Close(); }
    }

    // ---------------- Design- und Stilwechsel ----------------

    static void Wechseln(MainWindow w, string was) { if (was == "schnell") { w.Show("start"); Pump(); typeof(MainWindow).GetMethod("ToggleOsQuick", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public)!.Invoke(w, null); Pump(); Druecken(w, "os-q-dark"); return; } w.Show("start"); Pump(); w.Show("settings"); Pump(); Assert.Equal("settings", w.CurrentView); if (was is "reduce-motion" or "accent-auto") { var c = Get<CheckBox>(w, was); c.IsChecked = c.IsChecked != true; Pump(); } else Druecken(w, was); }
    static string Stand(MainWindow w) { var s = UserSettings.Load(Wo(w)); return $"{s.Style} {s.Theme} {s.Accent} {s.AccentFromWallpaper} {s.ReduceMotion} {s.PowerProfile}"; }

    public static TheoryData<string> Umbauten() => ["style-mac", "style-windows", "theme-hell", "accent-blau", "accent-auto", "reduce-motion", "power-sparsam", "btn-apply-desktop"];

    [AvaloniaTheory(DisplayName = "T-0829f5 Zu langer Text in einem Fenster dahinter: Design, Stil, Farbe und „Neu aufbauen“ fragen erst nach; nichts ist umgestellt, der Text steht noch da"), MemberData(nameof(Umbauten))]
    public void Umbau_fragt(string was)
    {
        var (w, d, text) = Zulang(); MainWindow? neu = null;
        try
        {
            var vorher = Daten(w); var stand = Stand(w);
            Wechseln(w, was); Assert.Null(w.ReopenedAs); Assert.Equal(K, w.CurrentView); Assert.Equal(d, w.ProgramActive(K)); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.Equal(stand, Stand(w)); Assert.Equal(vorher, Daten(w));
            var frage = Get<TextBlock>(w, "prog-eingabe-text").Text!; Assert.Contains("zu lang", frage); Assert.Contains("neu auf", frage); Assert.DoesNotContain("schließt", frage); Assert.Equal("Ohne diesen Text weiter", Get<Button>(w, "prog-eingabe-zu").Content); T0829dHilfe.Bild(w, "umbau-" + was);
            Click(w, "prog-eingabe-bleiben"); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.Null(Find<Control>(w, "prog-eingabe"));
            Wechseln(w, was); Assert.Null(w.ReopenedAs); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text);
            Click(w, "prog-eingabe-zu"); neu = w.ReopenedAs; Assert.NotNull(neu); if (was != "btn-apply-desktop") Assert.NotEqual(stand, Stand(w)); Assert.Equal("settings", neu.CurrentView);
        }
        finally { (neu ?? w).Close(); if (neu is not null) Zurueck(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f5 Design wechseln: dieselbe Wahl noch einmal geht ohne den Text weiter; ein kurzer Text braucht keine Frage und ist danach gesichert")]
    public void Umbau_zweimal()
    {
        var (w, d, _) = Zulang(); MainWindow? neu = null;
        try
        {
            Wechseln(w, "theme-hell"); Assert.Null(w.ReopenedAs); Wechseln(w, "style-mac"); Assert.Null(w.ReopenedAs); Wechseln(w, "style-windows"); Assert.Null(w.ReopenedAs); // eine andere Wahl fragt neu
            Wechseln(w, "theme-hell"); Assert.Null(w.ReopenedAs); Weile(); Wechseln(w, "theme-hell"); neu = w.ReopenedAs; Assert.NotNull(neu); neu.Close(); neu = null;
            (w, d, _) = Zulang(); Get<TextBox>(w, "cite-notes").Text = "Kurz und gut"; Pump(); Wechseln(w, "theme-kontrast"); neu = w.ReopenedAs; Assert.NotNull(neu); Assert.Contains(MainWindow.CiteSources(d), s => s.Notes == "Kurz und gut");
            Assert.Contains(Directory.EnumerateFiles(Wo(w), "*", SearchOption.AllDirectories).Where(f => f.Contains("sicherung")), f => File.ReadAllText(f).Contains("Kurz und gut"));
        }
        finally { neu?.Close(); Zurueck(); }
    }

    [AvaloniaFact(DisplayName = "T-0829f5 Windows stellt von selbst auf hell um: Trendo wartet mit dem Umbau, solange ein Text nicht passt, und holt ihn danach nach")]
    public void Windows_stellt_um()
    {
        var (w, _, text) = Zulang(); MainWindow? neu = null;
        try
        {
            w.DesignAndersOverride = () => true; w.DesignNachziehen(); Pump(); Assert.Null(w.ReopenedAs); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.Null(Find<Control>(w, "prog-eingabe"));
            Get<TextBox>(w, "cite-notes").Text = "Kurz"; Pump(); w.Show("start"); Pump(); neu = w.ReopenedAs; Assert.NotNull(neu);
        }
        finally { (neu ?? w).Close(); Zurueck(); }
    }
    /// <summary>Die Farben gelten je Prozess: wieder der Ausgangsstand.</summary>
    static void Zurueck() { var (w, root) = T0829dHilfe.Fenster(); T0829dHilfe.Zu(w, root, "trendo", "hell"); }

    // ---------------- KI: Sammlungen ----------------

    [AvaloniaFact(DisplayName = "T-0829f5 KI: sie darf Sammlungen und Schlagwörter ergänzen, aber keine entfernen oder umbenennen – auch nicht in der Liste des Dokuments")]
    public async Task Ki_sammlungen()
    {
        var (w, d, _) = Zulang();
        try
        {
            Get<TextBox>(w, "cite-notes").Text = ""; Pump(); d.Edit("Sammlung", x => x["collections"] = new JsonArray("Leer", "Hauptteil")); w.Show(K); Pump(); var check = MainWindow.Programs[K].KiCheck!;
            string? Nach(Action<JsonObject> a) { var x = d.Data.DeepClone().AsObject(); a(x); return check(d.Data, x); }
            Assert.Null(Nach(x => x["collections"]!.AsArray().Add("Schluss"))); Assert.Null(Nach(x => x["sources"]![0]!["tags"] = "Grundlagen\nBoden\nWasser"));
            foreach (var a in new Action<JsonObject>[] { x => x["collections"] = new JsonArray(), x => x.Remove("collections"), x => x["collections"] = new JsonArray("Hauptteil"), x => x["collections"] = new JsonArray("leer", "Hauptteil"), x => x["collections"] = "Leer" }) Assert.Contains("Sammlungen", Nach(a));
            foreach (var a in new Action<JsonObject>[] { x => x["sources"]![0]!["tags"] = "", x => x["sources"]![0]!.AsObject().Remove("collections"), x => x["sources"]![0]!["tags"] = "Grundlagen" }) Assert.Contains("Schlagwörter", Nach(a));
            var vorher = d.Data.ToJsonString(); Assert.NotNull(await w.KiSchrittAusfuehren(K, () => w.CiteCollectionRename(d, "Hauptteil", null))); Pump(); Assert.Equal(vorher, d.Data.ToJsonString());
            w.CiteCollectionRename(d, "Hauptteil", null); Assert.NotEqual(vorher, d.Data.ToJsonString()); // die Person darf es
        }
        finally { w.Close(); }
    }

    // ---------------- Projektdaten (Profi) ----------------

    [AvaloniaFact(DisplayName = "T-0829f5 Projektdaten mit Tippfehler: Meldung auf Deutsch mit Zeile und Stelle, der eingefügte Text bleibt im Feld")]
    public void Projektdaten()
    {
        var (w, root) = T0829dHilfe.Fenster(hoehe: 1400, stufe: UserLevel.Profi);
        try
        {
            w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); var d = w.ProgramActive(K)!; var vorher = d.Data.ToJsonString(); const string falsch = "{\n  \"style\": \"apa\",\n  \"claim\": \"Äpfel\" \"mehr\"\n}";
            TextBox Feld() => (TextBox)((StackPanel)Inhalt(w, "prog-data")).Children.OfType<TextBox>().Single(); var t = Feld(); t.Text = falsch;
            ((StackPanel)Inhalt(w, "prog-data")).Children.OfType<Button>().Single(b => b.Name == "prog-data-apply").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump();
            var m = w.ProgramMessage(K); Assert.Contains("Zeile 3, Stelle 20", m); Assert.DoesNotContain("LineNumber", m); Assert.DoesNotContain("invalid", m); Assert.DoesNotContain("LineNumber", w.ProgramError(K)!.Technical); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal(falsch, Feld().Text);
        }
        finally { T0829dHilfe.Zu(w, root); }
    }
    static Control Inhalt(MainWindow w, string name) { var b = w.GetVisualDescendants().OfType<Button>().Last(x => x.Name == name); return (Control)((Flyout)b.Flyout!).Content!; }

    // ---------------- Lesbarkeit ----------------

    public static TheoryData<string, string> Stile() => T0829f3_Ui.Stile();

    [AvaloniaTheory(DisplayName = "T-0829f5 „Sicher recherchieren“: Lesetext, Überschriften, Markierungen und Links sind in jedem Stil lesbar"), MemberData(nameof(Stile))]
    public async Task Recherche_lesbar(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design, hoehe: 1300);
        try
        {
            w.Show("recherche"); Pump(); var schlecht = T0829dHilfe.Kontraste(Get<Grid>(w, "rs-browser")).Select(x => "leer: " + x).ToList();
            w.ReaderFetchOverride = u => Task.FromResult(("text/html", "<html><head><title>Bienen</title></head><body><h2>Nisten</h2><p>Wildbienen bestäuben viele Pflanzen. Sie brauchen offene Bodenstellen zum Nisten.</p><p>Auch Totholz hilft vielen Arten. Im Frühjahr fliegen die ersten.</p><a href='https://www.example.org/mehr'>Mehr über Bienen lesen</a></body></html>", u));
            await w.ReadUrlAsync("https://www.example.org/bienen"); w.Show("recherche"); Pump(); var lese = Get<SelectableTextBlock>(w, "rs-text"); var at = 0;
            foreach (var farbe in ResearchDesk.Colors) { lese = Get<SelectableTextBlock>(w, "rs-text"); (lese.SelectionStart, lese.SelectionEnd) = (at += 12, at + 8); Assert.NotNull(w.ResearchMark(farbe, "Notiz")); Pump(); at += 8; }
            T0829dHilfe.Bild(w, $"recherche-{stil}-{design}"); schlecht.AddRange(T0829dHilfe.Kontraste(Get<Grid>(w, "rs-browser")).Select(x => "Text: " + x));
            var grund = Grund(Get<SelectableTextBlock>(w, "rs-text")); foreach (var r in Get<SelectableTextBlock>(w, "rs-text").Inlines!.OfType<Avalonia.Controls.Documents.Run>().Where(r => r.Text?.Trim().Length > 0 && r.FontSize > 1))
            {
                var unter = r.Background is ISolidColorBrush b ? Ueber(grund, b.Color) : grund; var schrift = ((ISolidColorBrush)(r.Foreground ?? Get<SelectableTextBlock>(w, "rs-text").Foreground)!).Color; var k = Trendo.Core.Sys.A11y.Contrast(H(schrift), H(unter)); if (k < 4.5) schlecht.Add($"Lesetext „{r.Text!.Trim()[..Math.Min(20, r.Text.Trim().Length)]}“ {H(schrift)} auf {H(unter)} = {k:0.00}");
            }
            schlecht.AddRange(T0829f3_Ui.UnterDerMaus(w, b => b.Name!.StartsWith("rs-mark-", StringComparison.Ordinal) || b.Name == "rs-link-0" || b.Name == "rs-export"));
            Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }
    static string H(Color x) => $"#{x.R:X2}{x.G:X2}{x.B:X2}";
    static Color Ueber(Color u, Color o) { byte M(byte a, byte b) => (byte)Math.Round(a + (b - a) * (o.A / 255.0)); return Color.FromRgb(M(u.R, o.R), M(u.G, o.G), M(u.B, o.B)); }
    static Color Grund(Control c) { var weg = c.GetVisualAncestors().OfType<Control>().Reverse(); var f = Colors.Black; foreach (var v in weg) if ((v switch { Border b => b.Background, Panel p => p.Background, Window x => x.Background, _ => null }) is ISolidColorBrush s) f = Ueber(f, s.Color); return f; }

    [AvaloniaTheory(DisplayName = "T-0829f5 Lernen: „Nochmal“, „Schwer“, „Gut“, „Leicht“ sind lesbar – in Ruhe, unter der Maus und gedrückt"), MemberData(nameof(Stile))]
    public void Lernen_lesbar(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design);
        try
        {
            w.Learn.Add("Test", "Vorne", "Hinten"); w.Show("lernen"); Pump(); Click(w, "learn-show"); T0829dHilfe.Bild(w, $"lernen-{stil}-{design}");
            var schlecht = T0829dHilfe.Kontraste(Get<Control>(w, "learn-grades"));
            schlecht.AddRange(T0829dHilfe.Kontraste(Get<Control>(w, "learn-card")).Select(x => "Karte: " + x));
            if (Find<TextBlock>(w, "learn-reminder") is { } rem) schlecht.AddRange(T0829dHilfe.Kontraste((Control)rem.Parent!)); schlecht.AddRange(T0829f3_Ui.UnterDerMaus(w, b => b.Name!.StartsWith("learn-grade-", StringComparison.Ordinal))); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f5 Graue Standardknöpfe sind auch unter der Maus und gedrückt lesbar, und gedrückt sieht anders aus als in Ruhe"), MemberData(nameof(Stile))]
    public void Graue_knoepfe(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design);
        try
        {
            var umschalter = new Avalonia.Controls.Primitives.ToggleButton { Name = "grau-um", Content = "Umschalten" }; var wiederholen = new RepeatButton { Name = "grau-wdh", Content = "Mehr" }; var knopf = new Button { Name = "grau-knopf", Content = "Speichern" };
            w.Show("recherche"); Pump(); var platz = (Panel)Get<Button>(w, "rs-export").GetVisualAncestors().OfType<WrapPanel>().First(); platz.Children.Add(knopf); platz.Children.Add(umschalter); platz.Children.Add(wiederholen); Pump();
            var schlecht = new List<string>(); foreach (var b in new Button[] { knopf, umschalter, wiederholen })
            {
                b.BringIntoView(); Pump(); var p = At(w, b); string Flaeche() { Takt(w); return (b.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First().Background as ISolidColorBrush)?.Color.ToString() ?? ""; }
                w.MouseMove(new(1, 1)); var ruhe = Flaeche(); w.MouseMove(p); Takt(w); schlecht.AddRange(T0829dHilfe.Kontraste(b).Select(x => b.Name + " Maus: " + x)); w.MouseDown(p, MouseButton.Left); var unten = Flaeche(); Assert.True(b.IsPressed); schlecht.AddRange(T0829dHilfe.Kontraste(b).Select(x => b.Name + " gedrückt: " + x)); if (ruhe == unten) schlecht.Add(b.Name + " sieht gedrückt aus wie in Ruhe"); w.MouseMove(new(1, 1)); w.MouseUp(new(1, 1), MouseButton.Left); Takt(w);
            }
            Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }
}
