using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0828c (V3): „Desktop-Symbole“ als Startbildschirm-Editor. Bedient wird mit echten Maus- und Tastaturereignissen; jeder Test hat einen eigenen
/// Datenordner und prüft Vorschau, echten Trendo-Desktop und settings.json. Gewartet wird auf Zustände, nicht auf Zeit.</summary>
public class T0828cDesktop_Ui
{
    const string A = "CORE-05", B = "SYS-10", C = "SYS-09", D = "SPEC-11";

    static void Pump() => Dispatcher.UIThread.RunJobs();
    static void Until(Func<bool> ok, string what)
    {
        for (var i = 0; i < 400; i++) { Pump(); if (ok()) return; Thread.Sleep(10); }
        Assert.Fail("Nicht erreicht: " + what);
    }

    static (MainWindow W, string Root) Editor(params string[] icons)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        foreach (var i in icons) w.SetOnDesktop(i, true);
        Oeffnen(w); return (w, root);
    }
    static void Oeffnen(MainWindow w)
    {
        w.Show("desktop-symbole");
        Until(() => w.TryFind<DeskIconPanel>("de-icons") is { Bounds.Width: > 100 } p && p.Children.All(c => c.Bounds.Width > 0) && w.Find<Grid>("de-screen").Bounds.Width > 100, "Vorschau ist angeordnet");
    }
    static DeskEditIcon Icon(MainWindow w, string id) { Until(() => IconOrNull(w, id) is { Bounds.Width: > 0 } i && i.TranslatePoint(default, w) is not null, "Symbol " + id + " in der Vorschau"); return IconOrNull(w, id)!; }
    static DeskEditIcon? IconOrNull(MainWindow w, string id) => w.GetLogicalDescendants().OfType<DeskEditIcon>().FirstOrDefault(i => i.Id == id);
    static Point At(MainWindow w, Control c, double fx = 0.5, double fy = 0.5) => c.TranslatePoint(new Point(c.Bounds.Width * fx, c.Bounds.Height * fy), w)!.Value;
    static Point Cell(MainWindow w, double col, double row) { var p = w.Find<DeskIconPanel>("de-icons"); return p.TranslatePoint(new Point((p.FromRight ? p.Bounds.Width - col * p.CellW : col * p.CellW), row * p.CellH), w)!.Value; }
    static void Click(MainWindow w, Point p, RawInputModifiers m = RawInputModifiers.None, MouseButton b = MouseButton.Left) { w.MouseMove(p, m); w.MouseDown(p, b, m); w.MouseUp(p, b, m); Pump(); }
    static void Ziehen(MainWindow w, Point von, Point nach, Action? unterwegs = null)
    {
        w.MouseMove(von); w.MouseDown(von, MouseButton.Left);
        for (var i = 1; i <= 8; i++) { w.MouseMove(von + (nach - von) * (i / 8.0), RawInputModifiers.LeftMouseButton); Pump(); }
        unterwegs?.Invoke();
        w.MouseUp(nach, MouseButton.Left); Pump(); Pump();
    }
    static UserSettings Gespeichert(string root) => UserSettings.Load(root);
    static void Schalter(MainWindow w, string name, bool an) { w.Find<ToggleSwitch>(name).IsChecked = an; Pump(); }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: Programm aus der Bibliothek auf die Vorschau ziehen legt es an die gezeigte Stelle – sofort auf dem echten Desktop und gespeichert")]
    public void Ziehen_aus_bibliothek()
    {
        var (w, root) = Editor(A, B);
        try
        {
            w.Find<TextBox>("desk-icon-search").Text = "E-Mails & Termine"; Pump();
            Until(() => w.TryFind<Border>("de-lib-" + C) is { Bounds.Width: > 0 } r && r.IsEffectivelyVisible, "Treffer in der Bibliothek");
            var gezeigt = false;
            Ziehen(w, At(w, w.Find<Border>("de-lib-" + C), 0.4), At(w, Icon(w, B), 0.05), () => gezeigt = w.TryFind<Control>("de-ghost") is not null && w.TryFind<Control>("de-target") is { IsVisible: true });
            Assert.True(gezeigt, "Mitziehendes Symbol und Einfügestelle sind beim Ziehen zu sehen");
            Assert.Equal([A, C, B], Gespeichert(root).DesktopIcons);
            Assert.NotNull(w.TryFind<Button>("tile-" + C)); // echter Desktop, ohne Seitenwechsel
            Assert.Equal([C], w.DesktopSelection);
            Assert.Null(w.TryFind<Control>("de-ghost"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: außerhalb der Vorschau losgelassen oder mit Esc abgebrochen ändert das Ziehen nichts")]
    public void Ziehen_abbrechen()
    {
        var (w, root) = Editor(A, B);
        try
        {
            Ziehen(w, At(w, Icon(w, A)), At(w, w.Find<StackPanel>("de-props")));
            Assert.Equal([A, B], Gespeichert(root).DesktopIcons);
            var von = At(w, Icon(w, A)); w.MouseDown(von, MouseButton.Left);
            for (var i = 1; i <= 5; i++) w.MouseMove(von + (Cell(w, 3, 0.5) - von) * (i / 5.0), RawInputModifiers.LeftMouseButton);
            Pump(); Assert.NotNull(w.TryFind<Control>("de-ghost"));
            w.Key(PhysicalKey.Escape); Assert.Null(w.TryFind<Control>("de-ghost"));
            w.MouseUp(Cell(w, 3, 0.5), MouseButton.Left); Pump();
            Assert.Equal([A, B], Gespeichert(root).DesktopIcons); Assert.Equal("desktop-symbole", w.CurrentView);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: automatisch anordnen – Verschieben ändert die Reihenfolge lückenlos, mehrere Symbole zusammen")]
    public void Verschieben_automatisch()
    {
        var (w, root) = Editor(A, B, C, D);
        try
        {
            Ziehen(w, At(w, Icon(w, A)), At(w, Icon(w, C), 0.95)); // rechter Rand von C = dahinter
            Assert.Equal([B, C, A, D], Gespeichert(root).DesktopIcons);
            Click(w, At(w, Icon(w, B))); Click(w, At(w, Icon(w, C)), RawInputModifiers.Control);
            Assert.Equal([B, C], w.DesktopSelection);
            Ziehen(w, At(w, Icon(w, B)), At(w, Icon(w, D), 0.95));
            Assert.Equal([A, D, B, C], Gespeichert(root).DesktopIcons);
            var echt = w.Find<DeskIconPanel>("desk-icons"); Until(() => echt.Cells.Count == 4 || (echt = w.Find<DeskIconPanel>("desk-icons")).Cells.Count == 4, "echter Desktop angeordnet");
            Assert.Equal(w.Find<DeskIconPanel>("de-icons").Cells.OrderBy(x => x.Key), echt.Cells.OrderBy(x => x.Key));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: ohne automatisches Anordnen bleibt ein Symbol auf seinem Rasterfeld, ohne Raster genau an der Stelle; belegte Felder weichen aus")]
    public void Raster_an_aus()
    {
        var (w, root) = Editor(A, B);
        try
        {
            Schalter(w, "de-auto", false);
            Until(() => w.Find<DeskIconPanel>("de-icons").Cells.Count == 2, "angeordnet");
            Assert.Equal([1.0, 0.0], Gespeichert(root).DesktopLook.Places["trendo"][B]); // Lage unverändert übernommen
            Schalter(w, "de-grid", false); Pump();
            var von = At(w, Icon(w, B)); Ziehen(w, von, Cell(w, 2.8, 0.5)); // halbes Feld weiter als das Raster
            var frei = Gespeichert(root).DesktopLook.Places["trendo"][B];
            Assert.InRange(frei[0], 2.2, 2.4); Assert.InRange(frei[1], 0, 0.1);
            Schalter(w, "de-grid", true);
            Assert.Equal([2.0, 0.0], Gespeichert(root).DesktopLook.Places["trendo"][B]); // ans Raster gerückt
            Until(() => w.Find<DeskIconPanel>("de-icons").Cells[B].Col == 2, "ans Raster gerückt");
            Click(w, At(w, Icon(w, A))); Icon(w, A).Focus();
            w.Key(PhysicalKey.ArrowRight, RawInputModifiers.Control); Until(() => w.Find<DeskIconPanel>("de-icons").Cells[A].Col == 1, "ein Feld nach rechts");
            w.Key(PhysicalKey.ArrowRight, RawInputModifiers.Control); // belegt: die beiden tauschen
            var p = Gespeichert(root).DesktopLook.Places["trendo"]; Assert.Equal([2.0, 0.0], p[A]); Assert.Equal([1.0, 0.0], p[B]);
            Schalter(w, "de-auto", true);
            Assert.Equal([B, A], Gespeichert(root).DesktopIcons); // Reihenfolge wie zu sehen
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: ein Symbol auf ein anderes ziehen legt einen Ordner an; hineinlegen, umbenennen, herausnehmen, auflösen; der echte Ordner öffnet die Programme")]
    public void Ordner()
    {
        var (w, root) = Editor(A, B, C);
        try
        {
            Ziehen(w, At(w, Icon(w, B)), At(w, Icon(w, A)));
            var f = Assert.Single(Gespeichert(root).DesktopLook.Folders); Assert.Equal([A, B], f.Items); Assert.Equal([f.Id, C], Gespeichert(root).DesktopIcons);
            Assert.Equal([f.Id], w.DesktopSelection); Assert.True(w.OnDesktop(A));
            Ziehen(w, At(w, Icon(w, C)), At(w, Icon(w, f.Id)));
            Assert.Equal([A, B, C], Assert.Single(Gespeichert(root).DesktopLook.Folders).Items);
            var name = w.Find<TextBox>("de-name"); name.Focus(); name.Text = "  Büro   & Post "; w.Key(PhysicalKey.Enter);
            Assert.Equal("Büro & Post", Assert.Single(Gespeichert(root).DesktopLook.Folders).Name);

            // echter Desktop: Klick klappt den Ordner auf, Klick auf das Programm öffnet es
            w.Show("start"); Pump();
            var kachel = w.Find<Button>("tile-" + f.Id.Replace(':', '-')); Until(() => kachel.Bounds.Width > 0, "Ordnerkachel angeordnet"); kachel.Press();
            var inhalt = w.DeskFolderContentForTests; Assert.NotNull(inhalt);
            var b = inhalt.GetLogicalDescendants().OfType<Button>().Single(x => x.Name == "desk-in-" + A); b.Press();
            Until(() => MainWindow.StudioPages.FirstOrDefault(kv => kv.Value == w.CurrentView).Key == A, "Programm aus dem Ordner offen");

            Oeffnen(w); Click(w, At(w, Icon(w, f.Id)));
            w.Find<Button>("de-takeout-" + B).Press();
            Assert.Equal([f.Id, B], Gespeichert(root).DesktopIcons); Assert.Equal([A, C], Assert.Single(Gespeichert(root).DesktopLook.Folders).Items);
            w.Find<Button>("de-dissolve").Press();
            Assert.Equal([A, C, B], Gespeichert(root).DesktopIcons); Assert.Empty(Gespeichert(root).DesktopLook.Folders);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: Entfernen nimmt nur das Symbol weg, das Programm bleibt im Startmenü; Rückgängig und Wiederholen stellen jeden Schritt her")]
    public void Entfernen_rueckgaengig()
    {
        var (w, root) = Editor(A, B, C);
        try
        {
            Click(w, At(w, Icon(w, B))); w.Find<Button>("de-remove").Press();
            Assert.Equal([A, C], Gespeichert(root).DesktopIcons); Assert.Null(w.TryFind<Button>("tile-" + B));
            w.OpenStartMenu(); Assert.NotNull(w.TryFind<Button>("sm-az-" + B)); w.CloseStartMenu();
            w.Find<Button>("de-undo").Press();
            Assert.Equal([A, B, C], Gespeichert(root).DesktopIcons); Assert.NotNull(w.TryFind<Button>("tile-" + B));
            w.Find<Button>("de-redo").Press(); Assert.Equal([A, C], Gespeichert(root).DesktopIcons);
            Icon(w, A).Focus(); w.Key(PhysicalKey.Z, RawInputModifiers.Control); w.Key(PhysicalKey.Z, RawInputModifiers.Control);
            Assert.Equal([A, B], Gespeichert(root).DesktopIcons); // auch das Hinzufügen von außerhalb ist ein Schritt
            w.Key(PhysicalKey.Y, RawInputModifiers.Control); Assert.Equal([A, B, C], Gespeichert(root).DesktopIcons);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: auf die Leiste ziehen oder rechts schalten heftet an und löst wieder; Systemseiten werden mit Grund abgelehnt; Höchstzahl wird gemeldet")]
    public void Anheften()
    {
        var (w, root) = Editor(A, "page:ki");
        try
        {
            var leiste = w.Find<Grid>("de-screen").Children.OfType<ShellMirror>().Last();
            Ziehen(w, At(w, Icon(w, A)), At(w, leiste));
            Assert.Equal([A], Gespeichert(root).PinnedStudios); Assert.NotNull(w.TryFind<Button>("pinbar-" + A)); Assert.Equal([A, "page:ki"], Gespeichert(root).DesktopIcons);
            Click(w, At(w, Icon(w, A))); Assert.True(w.Find<ToggleSwitch>("de-pin").IsChecked); Schalter(w, "de-pin", false);
            Assert.Empty(Gespeichert(root).PinnedStudios);
            w.DesktopUndo(); Assert.Equal([A], Gespeichert(root).PinnedStudios);
            Ziehen(w, At(w, Icon(w, "page:ki")), At(w, w.Find<Grid>("de-screen").Children.OfType<ShellMirror>().Last()));
            Assert.Equal([A], Gespeichert(root).PinnedStudios); Assert.Contains("Nur Studios", w.Find<TextBlock>("de-status").Text);
            foreach (var id in StudioCatalog.ById.Keys.Where(k => k != B).Take(20)) w.PinStudio(id);
            w.SetOnDesktop(B, true); Until(() => IconOrNull(w, B) is { Bounds.Width: > 0 }, "Symbol da"); Click(w, At(w, Icon(w, B))); Schalter(w, "de-pin", true);
            Assert.DoesNotContain(B, Gespeichert(root).PinnedStudios); Assert.Contains("höchstens 12", w.Find<TextBlock>("de-status").Text); Assert.False(w.Find<ToggleSwitch>("de-pin").IsChecked);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: nur mit der Tastatur – Pfeile, Umschalt, Strg+Pfeil, Strg+A, Strg+G, F2, Entf; der Fokus bleibt im Editor")]
    public void Tastatur()
    {
        var (w, root) = Editor(A, B, C, D);
        try
        {
            Icon(w, A).Focus(NavigationMethod.Tab); w.Key(PhysicalKey.ArrowRight); Assert.Equal([B], w.DesktopSelection);
            w.Key(PhysicalKey.ArrowRight, RawInputModifiers.Shift); Assert.Equal([B, C], w.DesktopSelection);
            w.Key(PhysicalKey.ArrowLeft, RawInputModifiers.Control); Assert.Equal([B, C, A, D], Gespeichert(root).DesktopIcons);
            Assert.Equal(C, (w.FocusManager!.GetFocusedElement() as DeskEditIcon)?.Id); // Fokus bleibt auf dem Symbol
            w.Key(PhysicalKey.G, RawInputModifiers.Control); var f = Assert.Single(Gespeichert(root).DesktopLook.Folders); Assert.Equal([B, C], f.Items);
            Until(() => (w.FocusManager!.GetFocusedElement() as Control)?.Name == "de-name", "Name des neuen Ordners ist zum Tippen bereit");
            w.KeyTextInput("Alltag"); w.Key(PhysicalKey.Enter); Assert.Equal("Alltag", Assert.Single(Gespeichert(root).DesktopLook.Folders).Name);
            Until(() => w.FocusManager!.GetFocusedElement() is DeskEditIcon, "Fokus zurück auf dem Symbol");
            w.Key(PhysicalKey.A, RawInputModifiers.Control); Assert.Equal(3, w.DesktopSelection.Count);
            w.Key(PhysicalKey.Escape); Assert.Empty(w.DesktopSelection);
            Icon(w, D).Focus(); w.Key(PhysicalKey.F2); Until(() => (w.FocusManager!.GetFocusedElement() as Control)?.Name == "de-name", "F2 öffnet den Namen");
            w.KeyTextInput("Kasse"); w.Key(PhysicalKey.Enter); Assert.Equal("Kasse", Gespeichert(root).DesktopLook.Names[D]);
            Until(() => w.FocusManager!.GetFocusedElement() is DeskEditIcon, "Fokus zurück auf dem Symbol");
            w.Key(PhysicalKey.Delete); Assert.DoesNotContain(D, Gespeichert(root).DesktopIcons); Assert.NotEmpty(Gespeichert(root).DesktopIcons);
            Assert.IsType<DeskEditIcon>(w.FocusManager!.GetFocusedElement());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: Größe, Beschriftung und doppelte Größe wirken in Vorschau und echtem Desktop gleich; Zurück auf Werk fragt erst und lässt sich zurücknehmen")]
    public void Aussehen_und_werk()
    {
        var (w, root) = Editor(A, B);
        try
        {
            Assert.Equal(158, w.Find<DeskIconPanel>("desk-icons").CellW);
            w.Find<RadioButton>("de-size-gross").IsChecked = true; Pump();
            Assert.Equal(197.5, w.Find<DeskIconPanel>("desk-icons").CellW); Assert.Equal(197.5, w.Find<DeskIconPanel>("de-icons").CellW);
            var titel = StudioCatalog.NameOf(A, A);
            bool Beschriftet(string n) => w.Find<Button>(n).GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text == titel);
            Assert.True(Beschriftet("tile-" + A)); Schalter(w, "de-labels", false); Assert.False(Beschriftet("tile-" + A));
            Assert.Equal(titel, Avalonia.Automation.AutomationProperties.GetName(w.Find<Button>("tile-" + A))); // Screenreader-Name bleibt
            Until(() => Icon(w, A).Bounds.Width > 0, "Vorschau angeordnet"); Click(w, At(w, Icon(w, A))); Schalter(w, "de-large", true);
            Until(() => w.Find<DeskIconPanel>("desk-icons").Cells.GetValueOrDefault(A).Span == 2, "doppelt so groß auf dem echten Desktop");
            w.Find<Button>("de-reset").Press(); Assert.Equal([A, B], Gespeichert(root).DesktopIcons); // erst fragen
            w.Find<Button>("de-reset-no").Press(); Assert.Null(w.TryFind<Control>("de-reset-ask")); Assert.Equal("gross", Gespeichert(root).DesktopLook.Size);
            w.Find<Button>("de-reset").Press(); w.Find<Button>("de-reset-yes").Press();
            var s = Gespeichert(root); Assert.Empty(s.DesktopIcons); Assert.Equal("mittel", s.DesktopLook.Size); Assert.True(s.DesktopLook.Labels); Assert.NotNull(w.TryFind<Control>("desk-empty")); Assert.NotNull(w.TryFind<Control>("de-empty"));
            w.DesktopUndo(); Assert.Equal([A, B], Gespeichert(root).DesktopIcons); Assert.Equal("gross", Gespeichert(root).DesktopLook.Size);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: alles bleibt nach einem Neustart – Ordner, Namen, freie Plätze, Größe, Anheften")]
    public void Neustart()
    {
        var (w, root) = Editor(A, B, C, D);
        try
        {
            Ziehen(w, At(w, Icon(w, B)), At(w, Icon(w, A)));
            Schalter(w, "de-auto", false); Until(() => IconOrNull(w, D) is { Bounds.Width: > 0 }, "angeordnet");
            Ziehen(w, At(w, Icon(w, D)), Cell(w, 3.5, 1.5 - 1));
            var name = w.Find<TextBox>("de-name"); name.Text = "Haushalt"; name.Focus(); w.Key(PhysicalKey.Enter);
            w.PinStudio(C);
        }
        finally { w.Close(); }
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var n = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 };
        try
        {
            n.Show(); Pump(); n.Show("start"); Until(() => n.TryFind<DeskIconPanel>("desk-icons") is { Cells.Count: 3 }, "Desktop nach dem Neustart");
            var p = n.Find<DeskIconPanel>("desk-icons"); Assert.False(p.Auto); Assert.Equal((3.0, 0.0), (p.Cells[D].Col, p.Cells[D].Row));
            Assert.Contains(n.Find<Button>("tile-" + D).GetLogicalDescendants().OfType<TextBlock>(), t => t.Text == "Haushalt");
            Assert.NotNull(n.TryFind<Button>("tile-ordner-")); Assert.True(n.OnDesktop(B)); Assert.NotNull(n.TryFind<Button>("pinbar-" + C));
            Oeffnen(n); Assert.Equal((3.0, 0.0), (n.Find<DeskIconPanel>("de-icons").Cells[D].Col, 0.0)); Assert.False(n.DesktopCanUndo);
        }
        finally { n.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Desktop: Auswahlrahmen, Rechtsklick-Menü und Menüleiste bieten dieselben Befehle")]
    public void Rahmen_und_menues()
    {
        var (w, root) = Editor(A, B, C);
        try
        {
            var panel = w.Find<DeskIconPanel>("de-icons");
            Ziehen(w, Cell(w, 5.5, 0.9), At(w, Icon(w, B), 0.6, 0.4));
            Assert.Equal([B, C], w.DesktopSelection.Order().OrderBy(x => x == B ? 0 : 1));
            Click(w, At(w, Icon(w, B)), b: MouseButton.Right);
            var menu = Icon(w, B).ContextMenu!; Until(() => menu.IsOpen, "Rechtsklick-Menü offen");
            var items = menu.Items.OfType<MenuItem>().ToDictionary(m => m.Name!);
            Assert.True(items.ContainsKey("de-m-group") && items.ContainsKey("de-m-pin") && items.ContainsKey("de-m-remove"));
            items["de-m-remove"].RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); menu.Close(); Pump();
            Assert.Equal([A], Gespeichert(root).DesktopIcons);
            Assert.Contains(w.GetLogicalDescendants().OfType<MenuItem>(), i => i.Header?.ToString()?.Replace("_", "") == "Bearbeiten");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828c Katalog: die Seite meldet ihre Arbeitsfläche selbst")]
    public void Meldet_arbeitsflaeche()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try { var (ui, _) = w.ProgramCatalogInspect("desktop-symbole"); Assert.Contains(ui, u => u.StartsWith("Startbildschirm-Editor", StringComparison.Ordinal)); Assert.NotEmpty(w.ProgramCatalogSelfReported); }
        finally { w.Close(); }
    }

    static MainWindow Stil(MainWindow w, string style)
    {
        w.Show("settings"); Pump(); w.Find<Button>("style-" + style).Press(); Pump(); var n = w.ReopenedAs ?? w; Pump(); return n;
    }

    /// <summary>Mit TRENDO_TEST_BILDER=1 und TRENDO_BILD_ORDNER werden Bilder zum Ansehen abgelegt (nie im Repo).</summary>
    static void Bild(MainWindow w, string name)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") != "1" || Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is not { Length: > 0 } dir) return;
        for (var i = 0; i < 12; i++) { Pump(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Thread.Sleep(30); }
        w.CaptureRenderedFrame()?.Save(Path.Combine(dir, name + ".png"), new PngBitmapEncoderOptions());
    }

    [AvaloniaTheory(DisplayName = "T-0828c Desktop: in jedem Bedienstil zeigt die Vorschau genau die Plätze des echten Desktops, Leiste und Verschieben stimmen")]
    [InlineData("trendo")]
    [InlineData("windows")]
    [InlineData("mac")]
    [InlineData("linux")]
    public void Stile(string stil)
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w0.Width = 1600; w0.Height = 1000;
            foreach (var i in new[] { A, B, C, D, "page:ki", "STUDIO-MUSIK-01", "CORE-08", "SPEC-15", "STUDIO-TV-01" }) w0.SetOnDesktop(i, true);
            if (stil != "trendo") w = Stil(w0, stil);
            Assert.Equal(stil, MainWindow.StyleNow); w.Width = 1600; w.Height = 1000;
            w.PinStudio(B); w.Show("start"); Pump(); Bild(w, "desktop-" + stil);
            Oeffnen(w);
            var name = stil == "trendo" ? "desk-icons" : "os-desktop-icons";
            void Gleich() { Until(() => w.Find<DeskIconPanel>(name).Cells.Count > 0 && w.Find<DeskIconPanel>("de-icons").Bounds.Width > 0, "beide angeordnet"); Assert.Equal(w.Find<DeskIconPanel>(name).Cells.OrderBy(x => x.Key), w.Find<DeskIconPanel>("de-icons").Cells.OrderBy(x => x.Key)); }
            Gleich();
            Ziehen(w, At(w, Icon(w, B)), At(w, Icon(w, A))); Assert.Single(Gespeichert(root).DesktopLook.Folders); Gleich();
            Schalter(w, "de-auto", false); Until(() => IconOrNull(w, D) is { Bounds.Width: > 0 }, "angeordnet");
            Ziehen(w, At(w, Icon(w, D)), Cell(w, 4.5, 2.5), () => Bild(w, "ziehen-" + stil));
            Assert.Equal([4.0, 2.0], Gespeichert(root).DesktopLook.Places[stil][D]); Assert.Equal([stil], Gespeichert(root).DesktopLook.Places.Keys); Gleich();
            if (stil is "windows" or "mac") Assert.NotNull(w.TryFind<Button>("os-pin-" + B));
            else if (stil == "linux") { w.ToggleOsLauncher("apps"); Until(() => w.TryFind<Button>("os-pin-" + B) is { } p && p.IsEffectivelyVisible, "angeheftetes Studio in der Dash"); Bild(w, "dash-linux"); w.Key(PhysicalKey.Escape); if (w.OsLauncherOpen) w.ToggleOsLauncher("apps"); }
            Bild(w, "editor-" + stil);
            Click(w, At(w, Icon(w, Gespeichert(root).DesktopLook.Folders[0].Id))); Bild(w, "editor-" + stil + "-ordner");
            w.Show("start"); Pump(); Bild(w, "desktop-" + stil + "-danach");
        }
        finally { if (stil != "trendo") try { w = Stil(w, "trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }
}
