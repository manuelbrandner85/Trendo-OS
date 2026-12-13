using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.T0829b;

namespace Trendo.App.Tests;

/// <summary>T-0829f6: Ein Doppelklick oder eine gehaltene Taste beantwortet keine Frage; ein wartender Design-Wechsel nimmt keinen Text mit; zwei Felder zugleich; lesbare Startseite. Kein Netz, keine KI.</summary>
[Collection("Claude")]
public class T0829f6_Ui
{
    const string K = "quellen-programm", B = "terminbuchung-programm";
    static string Lang(int n) => string.Concat(Enumerable.Repeat(new string('x', 49) + (char)10, n / 50 + 1))[..n];
    static (MainWindow W, string Root, string Text) Zulang(string stil = "trendo")
    {
        var (w, root) = T0829dHilfe.Fenster(stil, hoehe: 1500); w.ProgramBand = false; w.AutoSaveDocs = false; w.ProgramNew(K, "beispiel"); w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); var text = Lang(200_300); Setze(w, "cite-tab-notizen", "cite-notes", text); return (w, root, text);
    }
    static void Setze(MainWindow w, string tab, string feld, string text) { if (tab.Length > 0) Click(w, tab); var t = Get<TextBox>(w, feld); t.Focus(); Pump(); t = Get<TextBox>(w, feld); t.Text = text; Pump(); }
    static void Ende(MainWindow w, string root, string stil = "trendo") { var neu = w.ReopenedAs; (neu ?? w).Close(); if (neu is null) T0829dHilfe.Zu(w, root, stil); else Farben(); }
    /// <summary>Die Farben gelten je Prozess: wieder der Ausgangsstand.</summary>
    static void Farben() { var (a, r) = T0829dHilfe.Fenster(); T0829dHilfe.Zu(a, r, "trendo", "hell"); }
    static void Druecken(MainWindow w, string name) { Get<Button>(w, name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(); }

    /// <summary>Zwei Klicks an derselben Stelle, so schnell wie ein Doppelklick.</summary>
    static void Doppelklick(MainWindow w, string name, int mal = 2)
    {
        var c = Get<Control>(w, name); c.BringIntoView(); Pump(); var p = At(w, c); w.MouseMove(p);
        for (var i = 0; i < mal; i++) { w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Pump(); Takt(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f6 Doppelklick bei zu langem Text: Der erste Klick stellt die Frage, der zweite beantwortet sie nicht – Text, Dokumente und Frage bleiben"),
     InlineData("prog-tab-0", 2), InlineData("prog-tab-close-1", 2), InlineData("prog-tab-0", 3), InlineData("prog-tab-close-1", 4), InlineData("prog-tab-new", 2), InlineData("cite-tab-angaben", 2), InlineData("cite-new", 2), InlineData("win-close-" + K, 3), InlineData("win-back-" + K, 2)]
    public void Doppelklick_ist_keine_Antwort(string knopf, int mal)
    {
        var (w, root, text) = Zulang();
        try
        {
            if (Find<Button>(w, knopf) is not { IsEffectivelyEnabled: true }) { Assert.StartsWith("win-back-", knopf); return; } // ohne Verlauf gesperrt
            var d = w.ProgramActive(K); Doppelklick(w, knopf, mal); T0829dHilfe.Bild(w, "f6-doppel-" + knopf);
            Assert.Equal(2, w.ProgramDocs(K).Count); Assert.Equal(d, w.ProgramActive(K)); Assert.Equal(K, w.CurrentView); Assert.Equal(text, Find<TextBox>(w, "cite-notes")?.Text);
            Assert.True(knopf == "cite-new" /* öffnet nur das Menü */ || Find<Control>(w, "eingabe-frage") is not null || Find<Control>(w, "prog-eingabe") is not null, "keine Frage da");
        }
        finally { Ende(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829f6 Strg+W gehalten oder schnell doppelt getippt bei zu langem Text: Das Dokument bleibt offen, der Text steht noch da")]
    public void Taste_gehalten()
    {
        var (w, root, text) = Zulang();
        try
        {
            for (var i = 0; i < 12; i++) { w.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control); Pump(); } // ohne Loslassen: Wiederholung
            w.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.Control); Pump(); Assert.Equal(2, w.ProgramDocs(K).Count); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text);
            w.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control); w.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.Control); Pump(); Assert.Equal(2, w.ProgramDocs(K).Count); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text);
        }
        finally { Ende(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f6 Zweiter schneller Klick oder Enter trifft „Ohne diesen Text weiter“ oder „Trotzdem schließen“: zählt nicht"), InlineData("eingabe-frage-weiter", false), InlineData("eingabe-frage-weiter", true), InlineData("prog-eingabe-zu", false)]
    public void Antwortknopf_zu_schnell(string knopf, bool taste)
    {
        var (w, root, text) = Zulang();
        try
        {
            if (knopf == "prog-eingabe-zu") { w.KeyPressQwerty(PhysicalKey.W, RawInputModifiers.Control); w.KeyReleaseQwerty(PhysicalKey.W, RawInputModifiers.Control); } else { w.KeyPressQwerty(PhysicalKey.N, RawInputModifiers.Control); w.KeyReleaseQwerty(PhysicalKey.N, RawInputModifiers.Control); }
            Pump(); var b = Get<Button>(w, knopf); if (taste) { b.Focus(); Pump(); w.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None); w.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None); Pump(); } else Doppelklick(w, knopf, 1);
            Assert.Equal(2, w.ProgramDocs(K).Count); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.NotNull(Find<Button>(w, knopf));
        }
        finally { Ende(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829f6 Trendo schließen oder Design wechseln, zweimal kurz hintereinander: fragt nur, verwirft nichts"), InlineData("schliessen"), InlineData("theme-hell")]
    public void Schnell_doppelt(string was)
    {
        var (w, root, text) = Zulang();
        try
        {
            if (was == "schliessen") { Assert.True(w.SchliessenHaelt(WindowCloseReason.WindowClosing, false)); Assert.True(w.SchliessenHaelt(WindowCloseReason.WindowClosing, false)); }
            else for (var i = 0; i < 2; i++) { w.Show("start"); Pump(); w.Show("settings"); Pump(); Druecken(w, was); }
            Assert.Null(w.ReopenedAs); Assert.Equal(text, Get<TextBox>(w, "cite-notes").Text); Assert.NotNull(Find<Button>(w, "prog-eingabe-zu"));
        }
        finally { Ende(w, root); }
    }

    // ---------------- wartender Design-Wechsel ----------------

    [AvaloniaTheory(DisplayName = "T-0829f6 Windows hat hell/dunkel gewechselt und Trendo wartet: Wird dieselbe Seite neu gezeichnet, bleibt der Text, und der Umbau wartet weiter"), InlineData("show"), InlineData("band"), InlineData("export"), InlineData("zweimal"), InlineData("termin")]
    public async Task Wartender_umbau(string was)
    {
        var (w, root, text) = Zulang(); var (key, feld) = (K, "cite-notes");
        try
        {
            if (was == "termin") { w.Show("start"); Pump(); w.ProgramNew(B, "beispiel"); Find<TextBox>(w, "cite-notes")!.Text = ""; Pump(); w.Show(B); Pump(); (key, feld, text) = (B, "bk-type-0-dauer", "abc?"); Setze(w, "", feld, text); Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Equal(text, Get<TextBox>(w, feld).Text); }
            w.DesignAndersOverride = () => true; w.DesignNachziehen(); Pump(); Assert.Null(w.ReopenedAs);
            switch (was)
            {
                case "show" or "termin": w.Show(key); break;
                case "zweimal": w.Show(key); Pump(); w.Show(key); w.DesignNachziehen(); break;
                case "band": w.ProgramBand = true; w.Show(key); break;
                case "export":
                    var spec = MainWindow.Programs[K]; var m = typeof(MainWindow).GetMethod("ExportInBackground", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                    var t = (Task)m.Invoke(w, [K, spec, w.ProgramActive(K)!, spec.Exports[0]])!; await T0829dHilfe.Bis(() => t.IsCompleted, "Export fertig"); break;
            }
            Pump(); Takt(w); Assert.Null(w.ReopenedAs); Assert.Equal(text, Get<TextBox>(w, feld).Text);
            Get<TextBox>(w, feld).Text = key == B ? "45" : "Kurz"; Pump(); w.Show("start"); Pump(); Assert.NotNull(w.ReopenedAs); // passt er, kommt der Umbau
        }
        finally { Ende(w, root); }
    }

    // ---------------- zwei Felder zugleich ----------------

    static (MainWindow W, string Root, string Text) ZweiFelder() { var x = Zulang(); Setze(x.W, "", "cite-tag-new", new string('z', 300)); return x; }
    static void Beide(MainWindow w, string text) { Assert.Equal(text, Find<TextBox>(w, "cite-notes")?.Text); Assert.Equal(new string('z', 300), Find<TextBox>(w, "cite-tag-new")?.Text); }

    [AvaloniaFact(DisplayName = "T-0829f6 Zwei zu lange Felder: Der Weg in die Einstellungen fragt einmal und nennt beide; „Ohne diesen Text weiter“ geht hin, dieselbe Wahl später noch einmal auch")]
    public void Zwei_felder_wechsel()
    {
        foreach (var knopf in new[] { true, false })
        {
            var (w, root, text) = ZweiFelder();
            try
            {
                Assert.Null(Find<Control>(w, "eingabe-frage")); Assert.Contains("zu lang", w.ProgramMessage(K)); // nur vom einen Feld ins andere: eine Meldung, aber kein wartender Befehl
                w.Show("settings"); Pump(); Takt(w); Assert.Equal(K, w.CurrentView); Beide(w, text); var frage = Get<TextBlock>(w, "eingabe-frage-text").Text!; Assert.Contains("Notizen", frage); Assert.Contains("Schlagwort", frage); Assert.DoesNotContain("Befehl", frage); Assert.Contains("Gehst du jetzt weiter", frage);
                if (knopf) Click(w, "eingabe-frage-weiter"); else { Weile(); w.Show("settings"); Pump(); }
                Assert.Equal("settings", w.CurrentView); w.Show(K); Pump(); Assert.Null(Find<Control>(w, "eingabe-frage"));
            }
            finally { Ende(w, root); }
        }
    }

    [AvaloniaFact(DisplayName = "T-0829f6 Zwei zu lange Felder und ein Design-Wechsel: eine Frage nennt beide, beide Texte bleiben stehen, die Antwort gilt für beide")]
    public void Zwei_felder_umbau()
    {
        foreach (var knopf in new[] { true, false })
        {
            var (w, root, text) = ZweiFelder();
            try
            {
                void Hell() { w.Show("start"); Pump(); w.Show("settings"); Pump(); Assert.Equal("settings", w.CurrentView); Druecken(w, "theme-hell"); }
                Hell(); Assert.Null(w.ReopenedAs); Beide(w, text); var frage = Get<TextBlock>(w, "prog-eingabe-text").Text!; Assert.Contains("Notizen", frage); Assert.Contains("Schlagwort", frage);
                if (knopf) Click(w, "prog-eingabe-zu"); else { Weile(); Hell(); }
                Assert.NotNull(w.ReopenedAs);
            }
            finally { Ende(w, root); }
        }
    }

    [AvaloniaFact(DisplayName = "T-0829f6 Zwei zu lange Felder und ein Befehl: Die Frage nennt alles, was verworfen würde")]
    public void Zwei_felder_befehl()
    {
        var (w, root, text) = ZweiFelder();
        try { Press(w, PhysicalKey.N, RawInputModifiers.Control); Beide(w, text); var frage = Get<TextBlock>(w, "eingabe-frage-text").Text!; Assert.Contains("Notizen", frage); Assert.Contains("Schlagwort", frage); Assert.Contains("der Befehl ist noch nicht ausgeführt", frage); Click(w, "eingabe-frage-weiter"); Assert.Equal(3, w.ProgramDocs(K).Count); }
        finally { Ende(w, root); }
    }

    // ---------------- andere Programme ----------------

    [AvaloniaTheory(DisplayName = "T-0829f6 Terminbuchung, Dauer „abc?“: Design-Wechsel fragt erst, der Text bleibt; „Text verbessern“ und „Ohne diesen Text weiter“ wirken"), InlineData(true), InlineData(false)]
    public void Andere_programme(bool gespeichert)
    {
        var (w, root) = T0829dHilfe.Fenster(hoehe: 1500); w.AutoSaveDocs = false;
        try
        {
            w.ProgramNew(B, "beispiel"); w.Show(B); Pump(); Setze(w, "", "bk-type-0-dauer", "abc?"); if (gespeichert) Press(w, PhysicalKey.S, RawInputModifiers.Control);
            void Kontrast() { w.Show("start"); Pump(); w.Show("settings"); Pump(); Druecken(w, "theme-kontrast"); }
            Kontrast(); Assert.Null(w.ReopenedAs); Assert.Equal(B, w.CurrentView); Assert.Equal("abc?", Get<TextBox>(w, "bk-type-0-dauer").Text); Assert.Contains("Dauer", Get<TextBlock>(w, "prog-eingabe-text").Text); Assert.Equal("Text verbessern", Get<Button>(w, "prog-eingabe-bleiben").Content); T0829dHilfe.Bild(w, "f6-termin");
            Click(w, "prog-eingabe-bleiben"); Assert.Equal("abc?", Get<TextBox>(w, "bk-type-0-dauer").Text); Assert.Null(Find<Control>(w, "prog-eingabe")); Kontrast(); Assert.Null(w.ReopenedAs); Click(w, "prog-eingabe-zu"); Assert.NotNull(w.ReopenedAs);
        }
        finally { Ende(w, root); }
    }

    // ---------------- KI ----------------

    [AvaloniaFact(DisplayName = "T-0829f6 Claude, zweistufig über die Brücke: Herkunft auf KI umschreiben oder Angaben leeren und dann entfernen geht nicht; auch „Rückgängig“ nimmt keine Quelle und kein Schlagwort der Person weg")]
    public async Task Claude_zweistufig()
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.AutoSaveDocs = false; w.ClaudeConsentOverride = _ => Task.FromResult(true); w.ProgramNew(K, "beispiel"); w.Show(K); Pump(); var d = w.ProgramActive(K)!; var m = w.ClaudeBridgeForTest(Path.Combine(root, "claude"), K);
        async Task<bool> R(string tool, JsonObject a) { a["programm"] = K; var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = a } }); await T0829dHilfe.Bis(() => t.IsCompleted, tool); return !(bool)(await t)!["result"]!["isError"]!; }
        try
        {
            var i = d.Data["sources"]!.AsArray().Select((x, n) => (x, n)).First(x => (string?)x.x!["id"] == "q-artikel").n; JsonObject Q() => (JsonObject)d.Data["sources"]![i]!.DeepClone(); Assert.NotEqual("", (string?)Q()["tags"]); var vorher = d.Data.ToJsonString();
            Assert.False(await R("dokument_setzen", new() { ["pfad"] = $"sources/{i}/origin", ["wert"] = "KI · Claude, bitte prüfen" })); Assert.Equal(vorher, d.Data.ToJsonString());
            var n = Q(); n["place"] = "Berlin"; n["origin"] = (string?)n["origin"] is { Length: > 0 } alt ? alt + " + KI · Ort ergänzt, bitte prüfen" : "KI · Ort ergänzt, bitte prüfen"; Assert.True(await R("dokument_setzen", new() { ["pfad"] = $"sources/{i}", ["wert"] = n })); // ergänzen bleibt erlaubt
            Assert.False(await R("dokument_setzen", new() { ["pfad"] = $"sources/{i}", ["loeschen"] = true })); n = Q(); n["title"] = ""; Assert.False(await R("dokument_setzen", new() { ["pfad"] = $"sources/{i}", ["wert"] = n })); Assert.Contains("q-artikel", d.Data.ToJsonString());
            var mitOrt = d.Data.ToJsonString(); Assert.False(await R("rueckgaengig", [])); Assert.Equal(mitOrt, d.Data.ToJsonString()); // die Herkunft verlöre den Vermerk der KI – das nimmt nur die Person zurück
            w.ProgramRun(K, () => d.Undo()); Pump(); Assert.Equal(vorher, d.Data.ToJsonString());
            d.Edit("Schlagwort", x => x["sources"]![i]!["tags"] = (string)x["sources"]![i]!["tags"]! + "\nMeins"); w.Show(K); Pump(); Assert.False(await R("rueckgaengig", [])); Assert.Contains("Meins", d.Data.ToJsonString());
            w.ProgramRun(K, () => d.Undo()); Pump(); Assert.Equal(vorher, d.Data.ToJsonString()); // die Person darf es
        }
        finally { w.Close(); }
    }

    // ---------------- lesbar ----------------

    [AvaloniaTheory(DisplayName = "T-0829f6 Lernen: Das Diagramm „Nächste 7 Tage“ passt zum Design und ist in jedem Stil lesbar"), MemberData(nameof(T0829f3_Ui.Stile), MemberType = typeof(T0829f3_Ui))]
    public void Diagramm_lesbar(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design, hoehe: 1300);
        try
        {
            for (var i = 0; i < 3; i++) w.Learn.Add("Test", "Vorne " + i, "Hinten"); w.Show("lernen"); Pump(); var f = Get<Border>(w, "learn-forecast"); f.BringIntoView(); Pump(); Takt(w); T0829dHilfe.Bild(w, $"f6-lernen-{stil}-{design}");
            var flaeche = w.LearnForecastFarben; Assert.Equal(design == "hell", Helligkeit(flaeche.Grund) > 0.5);
            foreach (var schrift in new[] { flaeche.Tag, flaeche.Zahl }) Assert.True(Trendo.Core.Sys.A11y.Contrast(schrift, flaeche.Grund) >= 4.5, $"{schrift} auf {flaeche.Grund}");
            foreach (var balken in new[] { flaeche.Heute, flaeche.Spaeter }) Assert.True(Trendo.Core.Sys.A11y.Contrast(balken, flaeche.Grund) >= 3, $"Balken {balken} auf {flaeche.Grund}");
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }
    static double Helligkeit(string hex) { var c = Avalonia.Media.Color.Parse(hex); return (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255; }

    [AvaloniaTheory(DisplayName = "T-0829f6 Startseite: Name, Datum, Uhrzeit und die Marken „Einrichten“, „Optional“, „Bereit“ sind in jedem Stil lesbar"), MemberData(nameof(T0829f3_Ui.Stile), MemberType = typeof(T0829f3_Ui))]
    public void Startseite_lesbar(string stil, string design)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, design, hoehe: 1100);
        try
        {
            w.Show("start"); Pump(); Takt(w); T0829dHilfe.Bild(w, $"f6-start-{stil}-{design}");
            var schlecht = Gemessen(w, w); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, design); }
    }

    /// <summary>Kontrast am gezeichneten Bild: Hinter der Schrift liegt ein Foto, das kennt nur der Bildpunkt. Ohne Bilder (TRENDO_TEST_BILDER) nur Name, Uhr, Hinweis und Marken, gemischt aus den Flächen.</summary>
    static List<string> Gemessen(MainWindow w, Control wo)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1") return [.. wo.GetVisualDescendants().OfType<Control>().Where(c => c.Name is "desk-brand" or "desk-clock" or "desk-empty-grund" || c is TextBlock { Name: { } n } && (n.StartsWith("router-") || n.StartsWith("agent-state-")) && c.Parent is Border).Select(c => c is TextBlock ? (Control)c.Parent! : c).SelectMany(T0829dHilfe.Kontraste)];
        Takt(w); var texte = wo.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.IsEffectivelyEnabled && t.Bounds.Width > 2 && t.Text?.Trim().Length > 0 && t.Foreground is Avalonia.Media.ISolidColorBrush)
            .Select(t => (T: t, Deck: t.Opacity * t.GetVisualAncestors().Where(v => v is not Window).Aggregate(1.0, (a, v) => a * v.Opacity))).ToList();
        foreach (var (t, _) in texte) t.Opacity = 0; Takt(w); using var ms = new MemoryStream(); w.CaptureRenderedFrame()!.Save(ms); ms.Position = 0; using var bild = SkiaSharp.SKBitmap.Decode(ms); var schlecht = new List<string>();
        foreach (var (t, deck) in texte)
        {
            if (t.TranslatePoint(default, w) is not { } p) continue; var r = new Rect(p, t.Bounds.Size).Intersect(new Rect(0, 0, bild.Width, bild.Height)); if (r.Width < 4 || r.Height < 4) continue;
            var f = ((Avalonia.Media.ISolidColorBrush)t.Foreground!); var a = f.Color.A / 255.0 * f.Opacity * deck; var werte = new List<double>();
            for (var y = (int)r.Y; y < r.Bottom - 1; y += 2) for (var x = (int)r.X; x < r.Right - 1; x += 3) { var g = bild.GetPixel(x, y); byte M(byte o, byte u) => (byte)Math.Round(o * a + u * (1 - a)); werte.Add(Trendo.Core.Sys.A11y.Contrast($"#{M(f.Color.R, g.Red):X2}{M(f.Color.G, g.Green):X2}{M(f.Color.B, g.Blue):X2}", $"#{g.Red:X2}{g.Green:X2}{g.Blue:X2}")); }
            werte.Sort(); var k = werte[werte.Count / 10]; if (k < 4.5) schlecht.Add($"„{t.Text![..Math.Min(30, t.Text.Length)]}“ {f.Color} = {k:0.00} bei {p}"); // 10 % schlechteste Bildpunkte außer Acht
            t.Opacity = 1;
        }
        return schlecht;
    }
}
