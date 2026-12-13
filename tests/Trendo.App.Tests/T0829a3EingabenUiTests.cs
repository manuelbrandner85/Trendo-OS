using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a2, zweite Abnahme: Eine Eingabe, die sich nicht übernehmen lässt, geht nicht still verloren; das Textfeld in der Leiste von Logo und Animation ist angeschlossen.</summary>
public class T0829a3Eingaben_Ui
{
    const string Bk = MainWindow.BookingKey, Pf = MainWindow.PhotoKey, Logo = "logo-programm", Anim = "animation-programm";
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static (MainWindow W, ProgramDocument D) Auf(string key)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Profi); var d = w.ProgramNew(key, "leer"); w.Show(key); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(key); Settle(); }
        if (key == Pf) { var c = w.Find<ComboBox>("pf-f-vorgabe"); c.SelectedIndex = Trendo.Core.Business.Produktfoto.Produktfoto.Vorgaben.ToList().FindIndex(v => v.Id == "eigen"); Settle(); }
        return (w, w.ProgramActive(key)!);
    }
    static TextBox Tippe(MainWindow w, string name, string text)
    {
        var t = w.Find<TextBox>(name); t.BringIntoView(); Settle(); t.Focus(); Settle(); Assert.True(t.IsFocused); t.SelectAll(); if (text.Length > 0) w.KeyTextInput(text); else Taste(w, PhysicalKey.Delete); Settle(); Assert.Equal(text, w.Find<TextBox>(name).Text); return t;
    }
    static void Steht(MainWindow w, string name, string text) { Settle(); var t = w.Find<TextBox>(name); Assert.Equal(text, t.Text); Assert.True(t.IsFocused, "Cursor ist nicht mehr im Feld"); Assert.Equal(text.Length, t.CaretIndex); }
    /// <summary>Fenster schließen wie über das X der Titelleiste; <c>true</c> = es wollte offen bleiben.</summary>
    static bool KreuzHaeltAn(MainWindow w)
    {
        var impl = typeof(TopLevel).GetProperty("PlatformImpl", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!;
        var f = (Delegate)impl.GetType().GetInterfaces().Select(i => i.GetProperty("Closing")).First(p => p is not null)!.GetValue(impl)!; var r = (bool)f.DynamicInvoke(WindowCloseReason.WindowClosing)!; Settle(); return r;
    }

    public static TheoryData<string, string, string, string> Felder => new()
    {
        { Bk, "bk-f-email", "abc", "keine E-Mail-Adresse" }, { Bk, "bk-f-day-0", "25:99-x", "" }, { Bk, "bk-type-0-dauer", "viel", "Dauer" }, { Pf, "pf-f-w", "breit", "Breite" }, { Pf, "pf-f-h", "5", "Höhe" },
    };

    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme, 1) Strg+S mit ungültiger Eingabe: nicht gespeichert, die Meldung bleibt, die Eingabe steht noch im Feld und lässt sich verbessern")]
    [MemberData(nameof(Felder))]
    public void Strg_s(string key, string feld, string text, string meldung)
    {
        var (w, d) = Auf(key); var gut = w.Find<TextBox>(feld).Text ?? "";
        try
        {
            for (var i = 0; i < 2; i++)
            {
                if (i == 0) Tippe(w, feld, text); Taste(w, PhysicalKey.S, RawInputModifiers.Control);
                Assert.Null(d.Path); Assert.DoesNotContain("Gespeichert", w.ProgramMessage(key)); Assert.Contains(meldung, w.ProgramMessage(key)); Assert.NotNull(w.ProgramError(key)); Steht(w, feld, text);
            }
            var besser = feld switch { "bk-f-email" => "erika@example.org", "bk-f-day-0" => "08:00-11:00", "bk-type-0-dauer" => "45", _ => "1234" };
            w.Find<TextBox>(feld).SelectAll(); w.KeyTextInput(besser); Taste(w, PhysicalKey.S, RawInputModifiers.Control);
            Assert.StartsWith("Gespeichert", w.ProgramMessage(key)); Assert.Null(w.ProgramError(key)); Assert.Contains(besser, ProgramDocument.Load(d.Path!).Data.ToJsonString()); Assert.NotEqual(gut, besser);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme, 1) Autosichern mit ungültiger Eingabe: stört nicht, leert nichts, der übrige Stand ist gesichert; auch die Pause beim Tippen")]
    [MemberData(nameof(Felder))]
    public void Autosichern(string key, string feld, string text, string meldung)
    {
        var (w, d) = Auf(key); _ = meldung;
        try
        {
            w.AutoSaveDocs = true; d.Set("notiz", "übriger Stand"); var t = Tippe(w, feld, text); var vorher = w.ProgramMessage(key);
            w.ProgramAutosaveNow(); Settle(); Steht(w, feld, text); Assert.Same(t, w.Find<TextBox>(feld)); Assert.Equal("übriger Stand", ProgramDocument.Load(d.Path!).Text("notiz")); Assert.Equal(vorher, w.ProgramMessage(key)); Assert.Null(w.ProgramError(key));
            var sw = System.Diagnostics.Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 1600) { Thread.Sleep(20); Settle(); } // der Zeitgeber des Felds ist dran
            w.ProgramAutosaveAll(); Settle(); Steht(w, feld, text); Assert.Same(t, w.Find<TextBox>(feld));
            Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.NotNull(w.ProgramError(key)); Steht(w, feld, text); // danach meldet Strg+S es trotzdem
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme, 1) Strg+W mit ungültiger Eingabe: erst eine Rückfrage, die Eingabe bleibt; „Trotzdem schließen“ oder ein zweites Strg+W schließt und sichert den übrigen Stand")]
    [InlineData(false)]
    [InlineData(true)]
    public void Strg_w(bool knopf)
    {
        var (w, d) = Auf(Bk);
        try
        {
            w.AutoSaveDocs = true; d.Set("notiz", "übriger Stand"); Tippe(w, "bk-f-email", "abc"); Taste(w, PhysicalKey.W, RawInputModifiers.Control);
            Assert.Contains(d, w.ProgramDocs(Bk)); Steht(w, "bk-f-email", "abc"); var karte = w.Find<Border>("prog-eingabe"); Assert.Contains("keine E-Mail-Adresse", string.Join(" ", karte.GetLogicalDescendants().OfType<TextBlock>().Select(x => x.Text)));
            T0829b.Weile(); if (knopf) RealClick(w, w.Find<Button>("prog-eingabe-zu")); else Taste(w, PhysicalKey.W, RawInputModifiers.Control); Settle();
            Assert.DoesNotContain(d, w.ProgramDocs(Bk)); var datei = ProgramDocument.Load(d.Path!); Assert.Equal("übriger Stand", datei.Text("notiz")); Assert.DoesNotContain("\"abc\"", datei.Data.ToJsonString()); Assert.Null(w.TryFind<Border>("prog-eingabe"));
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (2. Abnahme, 1) „Angabe verbessern“ nimmt die Rückfrage weg und setzt den Cursor ins Feld; ein erneutes Strg+W fragt wieder")]
    public void Verbessern()
    {
        var (w, d) = Auf(Bk);
        try
        {
            Tippe(w, "bk-f-email", "abc"); Taste(w, PhysicalKey.W, RawInputModifiers.Control); RealClick(w, w.Find<Button>("prog-eingabe-bleiben")); Assert.Null(w.TryFind<Border>("prog-eingabe")); Steht(w, "bk-f-email", "abc");
            Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Contains(d, w.ProgramDocs(Bk)); Assert.NotNull(w.TryFind<Border>("prog-eingabe"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (2. Abnahme, 1) Trendo-Fenster schließen mit ungültiger Eingabe: beim ersten Mal die Rückfrage, beim zweiten Mal geht es zu; ohne solche Eingabe sofort; von Windows oder vom Programm aus nie aufgehalten")]
    public void Fenster()
    {
        var (w, d) = Auf(Bk);
        try
        {
            Assert.False(w.EingabeVorSchliessen(WindowCloseReason.WindowClosing, false)); w.AutoSaveDocs = true; d.Set("notiz", "übriger Stand"); Tippe(w, "bk-f-email", "abc");
            Assert.False(w.EingabeVorSchliessen(WindowCloseReason.OSShutdown, false)); Assert.False(w.EingabeVorSchliessen(WindowCloseReason.WindowClosing, true));
            Assert.True(KreuzHaeltAn(w)); Assert.True(w.IsVisible); Steht(w, "bk-f-email", "abc"); Assert.NotNull(w.TryFind<Border>("prog-eingabe")); Assert.Equal("übriger Stand", ProgramDocument.Load(d.Path!).Text("notiz"));
            T0829b.Weile(); Assert.False(KreuzHaeltAn(w));
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (2. Abnahme, 1) Klick auf einen anderen Befehl mit ungültiger Eingabe: erst die Meldung, danach lässt sich weiterarbeiten; der Text bleibt stehen, und Speichern weist ihn weiter ab")]
    public void Anderer_befehl()
    {
        var (w, d) = Auf(Bk);
        try
        {
            int Arten() => MainWindow.BookingOf(d).Typen.Count; var n = Arten(); Tippe(w, "bk-f-email", "abc");
            Klick(w, "bk-type-add-btn"); Assert.Equal(n, Arten()); Assert.NotNull(w.ProgramError(Bk)); Assert.Equal("abc", w.Find<TextBox>("bk-f-email").Text);
            Klick(w, "bk-type-add-btn"); Assert.Equal(n + 1, Arten()); Assert.Equal("abc", w.Find<TextBox>("bk-f-email").Text);
            Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Null(d.Path); Assert.Contains("keine E-Mail-Adresse", w.ProgramMessage(Bk)); Assert.Equal("abc", w.Find<TextBox>("bk-f-email").Text);
            var t = w.Find<TextBox>("bk-f-email"); t.Focus(); t.SelectAll(); w.KeyTextInput("erika@example.org"); Klick(w, "bk-type-add-btn"); Assert.Equal(n + 2, Arten()); Assert.Null(w.ProgramError(Bk)); Assert.Contains("erika@example.org", d.Data.ToJsonString()); // der erste Klick nach einer guten Eingabe wirkt sofort
        }
        finally { w.Close(); }
        static void Klick(MainWindow w, string name) { var b = V<Button>(w, name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (2. Abnahme, 1) Menü „Datei“ öffnen mit ungültiger Eingabe: das Menü bleibt offen, „Speichern“ meldet den Fehler, die Eingabe steht noch da")]
    public void Menue()
    {
        var (w, d) = Auf(Bk);
        try
        {
            Tippe(w, "bk-f-email", "abc"); var m = w.Find<MenuItem>("menubar-Datei"); RealClick(w, m); Settle(); m = w.Find<MenuItem>("menubar-Datei"); Assert.True(m.IsSubMenuOpen);
            var s = m.GetLogicalDescendants().OfType<MenuItem>().First(x => x.Name == "menu-prog-save"); s.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.Null(d.Path); Assert.Contains("keine E-Mail-Adresse", w.ProgramMessage(Bk)); Assert.Equal("abc", w.Find<TextBox>("bk-f-email").Text);
        }
        finally { w.Close(); }
    }

    // ───────────── Logo und Animation ─────────────
    static VDoc Vec(string key, ProgramDocument d) => key == Logo ? MainWindow.LogoVec(d) : MainWindow.AnimVec(d);
    static string Text(string key, ProgramDocument d, string id) => Vec(key, d).Find(id)!.Text;
    static (MainWindow W, ProgramDocument D) AufVec(string key)
    {
        var (w, d) = Auf(key); Zwei(key, d); Waehle(w, key, d, "ta"); return (w, d);
    }
    static void Zwei(string key, ProgramDocument d)
    {
        var v = Vec(key, d); v.Shapes.Clear();
        foreach (var (id, y) in new[] { ("ta", 20.0), ("tb", 100.0) }) v.Shapes.Add(new VShape { Id = id, Kind = "text", Text = "Text " + id, X = 40, Y = y, W = 200, H = 50, FontSize = 36, Fill = "#111827" });
        d.Edit("Zwei Texte", j => { if (key == Logo) j["vector"] = VectorKit.ToJson(v); else j["layers"] = new System.Text.Json.Nodes.JsonArray(v.Shapes.Select(s => (System.Text.Json.Nodes.JsonNode)VectorKit.ShapeJson(s)).ToArray()); });
    }
    static void Waehle(MainWindow w, string key, ProgramDocument d, string id) { w.VecState(d).Tool = "select"; w.VecState(d).Selected.Clear(); w.VecState(d).Selected.Add(id); w.Show(key); Settle(); }
    static string Feld(string key) => key == Logo ? "logo-vec-text" : "anim-vec-text";

    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme, 2) Logo und Animation, Textfeld in der Leiste: Strg+S, Strg+W, Autosichern, Notsicherung und Fenster schließen nehmen den Text mit")]
    [InlineData(Logo, "s")] [InlineData(Logo, "w")] [InlineData(Logo, "auto")] [InlineData(Logo, "alle")] [InlineData(Logo, "zu")]
    [InlineData(Anim, "s")] [InlineData(Anim, "w")] [InlineData(Anim, "auto")] [InlineData(Anim, "alle")] [InlineData(Anim, "zu")]
    public void Leiste(string key, string weg)
    {
        var (w, d) = AufVec(key); var zu = false;
        try
        {
            w.AutoSaveDocs = weg != "s"; Tippe(w, Feld(key), "Neuer Text");
            switch (weg)
            {
                case "s": Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(key)); break;
                case "w": Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.DoesNotContain(d, w.ProgramDocs(key)); break;
                case "auto": w.ProgramAutosaveNow(); Steht(w, Feld(key), "Neuer Text"); w.KeyTextInput("!"); Settle(); w.ProgramAutosaveNow(); Steht(w, Feld(key), "Neuer Text!"); break;
                case "alle": w.ProgramAutosaveAll(); Steht(w, Feld(key), "Neuer Text"); break;
                default: w.Close(); zu = true; break;
            }
            Assert.NotNull(d.Path); Assert.Equal(("Neuer Text" + (weg == "auto" ? "!" : ""), "Text tb"), (Text(key, ProgramDocument.Load(d.Path), "ta"), Text(key, ProgramDocument.Load(d.Path), "tb")));
        }
        finally { w.AutoSaveDocs = false; if (!zu) w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (2. Abnahme, 2) Logo und Animation: nach Auswahl- oder Dokumentwechsel steht der getippte Text im richtigen Objekt")]
    [InlineData(Logo, "klick")] [InlineData(Logo, "auswahl")] [InlineData(Logo, "dokument")] [InlineData(Logo, "neu")]
    [InlineData(Anim, "klick")] [InlineData(Anim, "auswahl")] [InlineData(Anim, "dokument")] [InlineData(Anim, "neu")]
    public void Richtiges_objekt(string key, string weg)
    {
        var (w, d) = AufVec(key);
        try
        {
            if (weg == "dokument")
            {
                var d2 = w.ProgramNew(key, "leer"); Zwei(key, d2); w.VecState(d2).Tool = "select"; w.VecState(d2).Selected.Add("ta"); w.Show(key); Settle(); // dieselben Kennungen in beiden Dokumenten
                RealClick(w, V<Button>(w, "prog-tab-0")); Settle(); Assert.Same(d, w.ProgramActive(key));
            }
            Tippe(w, Feld(key), "Neuer Text");
            switch (weg)
            {
                case "klick": { var ed = w.VecEditors[key]; var s = ed.Doc.Find("tb")!; var p = ed.Surface.TranslatePoint(new Point(s.Cx, s.Cy), w)!.Value; w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); Assert.Equal(["tb"], w.VecState(d).Selected); Assert.Equal("Text tb", w.Find<TextBox>(Feld(key)).Text); break; }
                case "auswahl": { w.VecState(d).Selected.Clear(); w.VecState(d).Selected.Add("tb"); w.VecEditors[key].RefreshBar(); Settle(); Assert.Equal("Text tb", w.Find<TextBox>(Feld(key)).Text); break; } // Auswahl von anderer Stelle (Ebenenliste, Claude)
                case "dokument": RealClick(w, V<Button>(w, "prog-tab-1")); Settle(); Assert.NotSame(d, w.ProgramActive(key)); break;
                default: Taste(w, PhysicalKey.N, RawInputModifiers.Control); Assert.NotSame(d, w.ProgramActive(key)); break;
            }
            Assert.Equal(("Neuer Text", "Text tb"), (Text(key, d, "ta"), Text(key, d, "tb"))); foreach (var o in w.ProgramDocs(key).Where(o => o != d)) Assert.DoesNotContain("Neuer Text", o.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (2. Abnahme, 2) Felder, die nur beim Verlassen übernehmen: auch dort nehmen Strg+S und Strg+W das Getippte mit")]
    public void Verlassen()
    {
        foreach (var taste in new[] { PhysicalKey.S, PhysicalKey.W })
        {
            var (w, d) = Auf(MainWindow.FamKey);
            try
            {
                w.AutoSaveDocs = taste == PhysicalKey.W; Tippe(w, "fam-p-title", "Musterfirma Nord"); Taste(w, taste, RawInputModifiers.Control);
                Assert.NotNull(d.Path); Assert.Contains("Musterfirma Nord", ProgramDocument.Load(d.Path).Data.ToJsonString());
            }
            finally { w.AutoSaveDocs = false; w.Close(); }
        }
    }
}
