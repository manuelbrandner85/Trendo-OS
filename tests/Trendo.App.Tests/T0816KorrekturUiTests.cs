using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using Shape = Avalonia.Controls.Shapes.Path;

namespace Trendo.App.Tests;

/// <summary>Nachprüfung N4: die Tests schalten das statische Netz <see cref="CalmLook.GoldNet"/> ab – sie laufen allein, nie neben anderen Klassen.</summary>
[CollectionDefinition(nameof(GoldNetAllein), DisableParallelization = true)]
public sealed class GoldNetAllein;

/// <summary>T-0816 Korrekturen nach der unabhängigen Gegenprüfung (B1–B3, S1–S9): je Befund ein Test, der auf dem Stand 9112b5377 rot war.</summary>
[Collection(nameof(GoldNetAllein))]
public class T0816Korrektur_Ui
{
    static readonly List<string> Roots = [];

    static MainWindow Open(string style, int width, int height, double scale, int pins, string theme = "dunkel")
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root); lock (Roots) Roots.Add(root);
        var s = UserSettings.Load(root);
        s.SetupDone = true; s.Style = style; s.UiScale = scale; s.Theme = theme;
        s.PinnedStudios = [.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(pins)];
        s.Save(root);
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = width, Height = height };
        w.ProgramSetLevel(UserLevel.Erweitert);
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Show();
        Settle(w);
        return w;
    }

    static void Settle(MainWindow w) { for (var i = 0; i < 4; i++) { W2Ui.Settle(); w.UpdateLayout(); } }

    /// <summary>Stil, Design und Netz sind statisch: danach wieder Trendo/dunkel mit Netz; eigene Temp-Ordner wegräumen.</summary>
    static void Reset()
    {
        CalmLook.GoldNet = true; CalmLook.RecordGoldFixes = false;
        var w = Open("trendo", 1366, 768, 1.0, 0); w.Close();
        lock (Roots)
        {
            foreach (var r in Roots) try { Directory.Delete(r, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            Roots.Clear();
        }
    }

    static Color? Behind(Control c)
    {
        foreach (var a in c.GetVisualAncestors().OfType<Control>().Take(8))
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, ContentPresenter cp => cp.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is ISolidColorBrush { Color.A: > 0 } s) return s.Color;
            if (b is not null and not ISolidColorBrush) return null;
        }
        return null;
    }

    static bool Gold(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        if (c.A < 230 || max < 0.45 || max - min < 0.3 * max || max != r) return false;
        return 60 * ((g - b) / (max - min)) is >= 30 and <= 60;
    }

    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>Alle sichtbaren Texte und Symbole auf Gold mit weniger als 4,5 : 1.</summary>
    static List<string> LowOnGold(MainWindow w, string where) => LowOnGold(w, where, out _);
    /// <param name="measured">Anzahl der gemessenen Texte und Symbole auf Gold – Nachprüfung N4: ohne Mindestzahl könnte der Test leer laufen.</param>
    static List<string> LowOnGold(MainWindow w, string where, out int measured)
    {
        var bad = new List<string>();
        measured = 0;
        foreach (var c in w.GetVisualDescendants().OfType<Control>().Where(x => x is TextBlock or Shape && x.IsEffectivelyVisible))
        {
            var fg = c is TextBlock t ? t.Foreground : ((Shape)c).Fill;
            if (fg is not ISolidColorBrush { Color: var f } || f.A < 128 || (c is TextBlock tb && string.IsNullOrWhiteSpace(tb.Text))) continue;
            if (Behind(c) is not { } bg || !Gold(bg)) continue;
            measured++;
            var k = A11y.Contrast(Hex(f), Hex(bg));
            if (k < 4.5) bad.Add($"{where}: {(c is TextBlock x ? "„" + x.Text + "“" : "Symbol " + c.Name)} {Hex(f)} auf {Hex(bg)} = {k:0.00} : 1");
        }
        return bad;
    }

    /// <summary>T-0816c (D11): Gewählte Karten der Einstellungen tragen statt einer Goldfläche einen goldenen Rand. Gemessen werden
    /// Rand (≥ 3 : 1 gegen die Fläche dahinter, WCAG 1.4.11) und jede Schrift in der Karte (≥ 4,5 : 1); jede Messung zählt mit.</summary>
    static List<string> LowOnPicked(MainWindow w, string where, out int measured)
    {
        var bad = new List<string>();
        measured = 0;
        static Color Under(Control c)
        {
            foreach (var a in c.GetVisualAncestors().OfType<Control>())
            {
                IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, ContentPresenter cp => cp.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
                if (b is ISolidColorBrush { Color.A: >= 230 } s) return s.Color;
            }
            return MainWindow.ThemeIsLight ? Avalonia.Media.Colors.White : Color.Parse("#1E1E1E");
        }
        foreach (var card in w.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("picked") && b.IsEffectivelyVisible))
        {
            var bg = Under(card);
            if (card.BorderBrush is ISolidColorBrush { Color: var edge } && card.BorderThickness.Left >= 2)
            {
                measured++;
                var k = A11y.Contrast(Hex(edge), Hex(bg));
                if (k < 3) bad.Add($"{where}: Rand von {card.Name} {Hex(edge)} auf {Hex(bg)} = {k:0.00} : 1");
            }
            else bad.Add($"{where}: gewählte Karte {card.Name} ohne goldenen Rand");
            foreach (var t in card.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(t.Text)))
            {
                if (t.Foreground is not ISolidColorBrush { Color: var f } || f.A < 128) continue;
                measured++;
                var k = A11y.Contrast(Hex(f), Hex(bg));
                if (k < 4.5) bad.Add($"{where}: „{t.Text}“ in {card.Name} {Hex(f)} auf {Hex(bg)} = {k:0.00} : 1");
            }
        }
        return bad;
    }

    /// <summary>Kernseiten: Start, alle Bereiche der Einstellungen, Projekte, Studios, Startmenü.</summary>
    static List<string> CorePages(MainWindow w) => CorePages(w, out _);
    static List<string> CorePages(MainWindow w, out int measured)
    {
        var bad = new List<string>();
        var total = 0;
        void Measure(string where) { bad.AddRange(LowOnGold(w, where, out var n)); total += n; }
        foreach (var page in new[] { "start", "projects", "studios" }) { w.Show(page); Settle(w); Measure(page); }
        w.Show("settings"); Settle(w);
        foreach (var sec in SettingsSections) { NavPress(w, sec); Measure("settings/" + sec); }
        w.Show("start"); Settle(w); w.OpenStartMenu(); Settle(w); Measure("startmenü"); w.CloseStartMenu(); Settle(w);
        measured = total;
        return bad;
    }

    /// <summary>Mindestzahl gemessener Texte und Symbole auf Gold (Nachprüfung N4) – gemessen auf dem Stand der Nacharbeit, mit Abstand nach unten.</summary>
    const int MinGoldCore = 50, MinGoldSettings = 12;

    static readonly string[] SettingsSections = ["aussehen", "farbe", "hintergrund", "bedienung", "start", "mehr"];
    /// <summary>Bereich der Einstellungen öffnen – fehlt der Knopf, schlägt der Test fehl, statt den Bereich still zu überspringen.</summary>
    static void NavPress(MainWindow w, string sec)
    {
        var nav = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "settings-nav-" + sec);
        Assert.True(nav is not null, $"Bereich settings-nav-{sec} fehlt – die Messung liefe dort leer");
        nav!.Press(); Settle(w);
    }

    [AvaloniaFact(DisplayName = "T-0816 B2: Schrift auf Gold stimmt in der Quelle – mit abgeschaltetem Netz (CalmLook) ≥ 4,5 : 1 auf Start, Einstellungen (alle Bereiche), Projekte, Studios, Startmenü; mit Netz 0 Eingriffe")]
    public void Quelle_ohne_Netz_lesbar()
    {
        try
        {
            List<string> bad;
            int measured;
            CalmLook.GoldNet = false;
            try
            {
                var w = Open("trendo", 1536, 864, 1.0, 5);
                try { bad = CorePages(w, out measured); } finally { w.Close(); }
            }
            finally { CalmLook.GoldNet = true; }
            Assert.True(bad.Count == 0, "ohne Netz:" + Environment.NewLine + string.Join(Environment.NewLine, bad.Distinct().Take(40)));
            Assert.True(measured >= MinGoldCore, $"nur {measured} Texte/Symbole auf Gold gemessen (mindestens {MinGoldCore}) – Test prüft zu wenig");
            CalmLook.RecordGoldFixes = true; CalmLook.ResetGoldFixes();
            try
            {
                var w2 = Open("trendo", 1536, 864, 1.0, 5);
                try { CorePages(w2); } finally { w2.Close(); }
                Assert.True(CalmLook.GoldFixCount == 0 && CalmLook.GoldFixes.Count == 0, "Netz musste eingreifen:" + Environment.NewLine + string.Join(Environment.NewLine, CalmLook.GoldFixes.Distinct().Take(40)));
            }
            finally { CalmLook.RecordGoldFixes = false; }
        }
        finally { Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 B2: Zustände – Hover, gedrückt und deaktiviert: goldene Knöpfe behalten ihre Fläche, Schrift ≥ 4,5 : 1 (deaktiviert ≥ 3 : 1)")]
    public void Zustaende_auf_Gold()
    {
        var w = Open("trendo", 1536, 864, 1.0, 0);
        try
        {
            var bad = new List<string>(); var seen = new List<string>();
            foreach (var page in new[] { "settings", "projects" })
            {
                w.Show(page); Settle(w);
                foreach (var b in w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Background is ISolidColorBrush { Color: var c } && Gold(c)).ToList())
                    foreach (var state in new[] { ":pointerover", ":pressed", ":disabled" })
                    {
                        var pc = (Avalonia.Controls.IPseudoClasses)b.Classes;
                        pc.Set(state, true); b.ApplyStyling(); Settle(w);
                        var cp = b.GetVisualDescendants().OfType<ContentPresenter>().First();
                        seen.Add($"{b.Name} {state}");
                        if (cp.Background is not ISolidColorBrush { Color: var bg } || bg.A < 230) { bad.Add($"{page} {b.Name} {state}: Fläche {(cp.Background as ISolidColorBrush)?.Color} – Gold geht verloren"); }
                        else if (cp.Foreground is ISolidColorBrush { Color: var fg })
                        {
                            // Schrift mit Deckkraft auf die Fläche gemischt
                            double a = fg.A / 255.0;
                            var mixed = Color.FromRgb((byte)(fg.R * a + bg.R * (1 - a)), (byte)(fg.G * a + bg.G * (1 - a)), (byte)(fg.B * a + bg.B * (1 - a)));
                            var k = A11y.Contrast(Hex(mixed), Hex(bg));
                            if (k < (state == ":disabled" ? 3.0 : 4.5)) bad.Add($"{page} {b.Name} {state}: {Hex(mixed)} auf {Hex(bg)} = {k:0.00} : 1");
                        }
                        pc.Set(state, false); b.ApplyStyling();
                    }
            }
            Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct()));
            Assert.True(seen.Count >= 6, "zu wenige goldene Knöpfe geprüft – Test prüft nichts");
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 B2: wird eine Fläche ohne Seitenwechsel golden (Auswahl, Akzent), wird die helle Schrift sofort dunkel – und kehrt zurück, wenn die Fläche wieder dunkel wird")]
    public void Netz_ohne_Seitenwechsel()
    {
        var w = Open("trendo", 1366, 768, 1.0, 0);
        try
        {
            var light = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#ECEDEF"));
            var label = new TextBlock { Text = "Auswahl", Foreground = light };
            var chip = new Border { Background = Brushes.Transparent, Child = label };
            var btn = new Button { Content = "Knopf", Foreground = light, Background = Brushes.Transparent };
            var host = (Panel)w.GetVisualDescendants().OfType<Control>().First(c => c.Name == "desk-host").GetVisualDescendants().OfType<Panel>().First();
            host.Children.Add(chip); host.Children.Add(btn); Settle(w);
            chip.Background = new SolidColorBrush(Color.Parse("#B38B22")); btn.Background = new SolidColorBrush(Color.Parse("#B38B22")); Dispatcher.UIThread.RunJobs();
            Assert.Equal(A11y.OnAccentDark, Hex(((ISolidColorBrush)label.Foreground!).Color));
            Assert.Equal(A11y.OnAccentDark, Hex(((ISolidColorBrush)btn.Foreground!).Color));
            btn.Background = Brushes.Transparent; Dispatcher.UIThread.RunJobs();
            Assert.Same(light, btn.Foreground);
            // Nachprüfung N4: Rückweg auch beim Rahmen – Auswahl aufgehoben, die eigene helle Schrift kehrt zurück (nicht dunkel auf dunkel)
            chip.Background = Brushes.Transparent; Dispatcher.UIThread.RunJobs();
            Assert.Same(light, label.Foreground);
            // und wieder golden: wieder dunkel
            chip.Background = new SolidColorBrush(Color.Parse("#B38B22")); Dispatcher.UIThread.RunJobs();
            Assert.Equal(A11y.OnAccentDark, Hex(((ISolidColorBrush)label.Foreground!).Color));
            host.Children.Remove(chip); host.Children.Remove(btn);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 B1: Karte „Angeheftet“ rastet auf ganze Zeilen ein (Größe 130 %, 1366 × 768 und 1920 × 1080) – keine halb abgeschnittene Beschriftung, freier Platz genutzt; Gegenprobe: die Prüfung erkennt eine halbe Zeile")]
    public void Angeheftet_ganze_Zeilen()
    {
        try
        {
            foreach (var (wd, ht) in new[] { (1366, 768), (1920, 1080) })
            {
                var w = Open("trendo", wd, ht, 1.3, 10);
                try
                {
                    w.Show("start"); Settle(w);
                    var sv = w.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "pins-scroll");
                    Assert.True(sv.IsEffectivelyVisible, "Karte „Angeheftet“ sichtbar");
                    var tiles = sv.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("desk-pin-", StringComparison.Ordinal) == true).ToList();
                    // Zeilen sind verschieden hoch (ein- oder zweizeilige Namen): maßgeblich ist die erste Zeile
                    var top = tiles.Min(b => b.Bounds.Y);
                    var row = tiles.Where(b => Math.Abs(b.Bounds.Y - top) < 0.5).Max(b => b.Bounds.Bottom + b.Margin.Bottom);
                    var vis = sv.Bounds.Height;
                    Assert.True(vis >= row - 0.5, $"nicht einmal eine Zeile ({vis:0} < {row:0})");
                    var partial = tiles.Where(b => b.TranslatePoint(default, sv) is { } p && p.Y < vis - 0.5 && p.Y + b.Bounds.Height > vis + 0.5).Select(b => b.Name).ToList();
                    Assert.True(partial.Count == 0, $"{wd}: halb sichtbar: {string.Join(", ", partial)} (sichtbar {vis:0}, Zeile {row:0})");
                    Assert.Empty(w.ShellAudit(false));
                    // Gegenprobe: halbe Zeile → Prüfung schlägt an
                    sv.MaxHeight = vis - row / 2; Settle(w);
                    Assert.Contains(w.ShellAudit(false), x => x.Contains("nur teilweise sichtbar", StringComparison.Ordinal));
                }
                finally { w.Close(); }
            }
        }
        finally { Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 B1: angeheftete Kacheln im Startmenü und in der Karte zeigen ganze Namen („Videos & Fotos bearbeiten“) – kein senkrechtes Abschneiden, kein „…“")]
    public void Ganze_Namen_in_Kacheln()
    {
        var w = Open("trendo", 1536, 864, 1.0, 0);
        try
        {
            w.PinStudio("CORE-08"); w.PinStudio("STUDIO-DECKDESIGN-01"); w.Show("start"); Settle(w);
            w.OpenStartMenu(); Settle(w);
            var texts = w.GetVisualDescendants().OfType<Button>().Where(b => b.Name is "sm-pin-CORE-08" or "desk-pin-CORE-08" or "sm-pin-STUDIO-DECKDESIGN-01")
                .SelectMany(b => b.GetVisualDescendants().OfType<TextBlock>()).Where(t => t.IsEffectivelyVisible && t.Text?.Length > 3).ToList();
            Assert.Contains(texts, t => t.Text == "Videos & Fotos bearbeiten");
            foreach (var t in texts)
            {
                Assert.False(MainWindow.TextCut(t), $"„{t.Text}“ abgeschnitten ({t.Bounds.Width:0} × {t.Bounds.Height:0})");
                Assert.Equal(TextTrimming.None, t.TextTrimming);
            }
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S1/S9: Eintrag in „Weitere“ öffnet genau dieses Studio; Lösen und Fenster schließen gibt es auch dort (Untermenü), Rechtsklick-Befehle wirken")]
    public void Weitere_und_Rechtsklick()
    {
        var w = Open("trendo", 1366, 768, 1.3, 10);
        try
        {
            w.Show("start"); Settle(w);
            var pin = w.DockOverflowNames.First(n => n.StartsWith("pinbar-", StringComparison.Ordinal));
            var studio = pin["pinbar-".Length..];
            var more = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "dock-more");
            more.Flyout!.ShowAt(more); W2Ui.Settle();
            var item = ((MenuFlyout)more.Flyout).Items.OfType<MenuItem>().First(i => i.Name == "dock-more-item-" + pin);
            Assert.Contains(item.Items.OfType<MenuItem>(), i => i.Name == "dock-more-dock-pin-toggle-" + studio);
            item.Items.OfType<MenuItem>().First(i => i.Name == "dock-more-open-" + pin).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
            more.Flyout.Hide(); Settle(w);
            Assert.NotNull(w.Windows.Active);
            Assert.Equal(studio, w.WindowStudioForTests(w.Windows.Active!.Id));
            // Rechtsklick: Fenster schließen
            var task = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "task-" + w.Windows.Active!.Id);
            var id = w.Windows.Active!.Id;
            var close = task.ContextMenu!.Items.OfType<MenuItem>().First(i => i.Name == "dock-close-" + id);
            close.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle(w);
            Assert.Null(w.Windows.Get(id));
            // Rechtsklick: lösen
            var first = w.GetVisualDescendants().OfType<Button>().First(b => b.Name?.StartsWith("pinbar-", StringComparison.Ordinal) == true && b.IsEffectivelyVisible);
            var fid = first.Name!["pinbar-".Length..];
            first.ContextMenu!.Items.OfType<MenuItem>().First(i => i.Name == "dock-pin-toggle-" + fid).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle(w);
            Assert.DoesNotContain(fid, w.PinnedStudiosForTests);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S2: der Hinweis „Viele Fenster sind offen“ wandert nie in „Weitere“ und verschwindet nicht")]
    public void Hinweis_bleibt()
    {
        var w = Open("trendo", 1366, 768, 1.3, 10);
        try
        {
            w.Show("start"); Settle(w);
            var note = new TextBlock { Name = "windows-notice", Text = WindowManager_Notice, MaxWidth = 220, TextWrapping = TextWrapping.Wrap };
            w.DockTaskbarForTests.Children.Insert(0, note);
            w.DockFitNowForTests(); Settle(w);
            Assert.True(note.IsVisible, "Hinweis ausgeblendet");
            Assert.DoesNotContain("windows-notice", w.DockOverflowNames);
        }
        finally { w.Close(); Reset(); }
    }
    const string WindowManager_Notice = Trendo.Core.Shell.WindowManager.ManyWindowsNotice;

    [AvaloniaFact(DisplayName = "T-0816 S3: zehn Fenster bei 130 % – das aktive Fenster und die offenen Fenster bleiben sichtbar, zuerst wandern Angeheftete in „Weitere“ (Trendo und Windows)")]
    public void Offene_Fenster_zuerst_sichtbar()
    {
        try
        {
            foreach (var style in new[] { "trendo", "windows" })
            {
                var w = Open(style, 1366, 768, 1.3, 10);
                try
                {
                    foreach (var p in new[] { "brief", "spiele", "3d", "werkzeuge", "downloads", "medien", "projects", "settings" }) { w.Show(p); Dispatcher.UIThread.RunJobs(); }
                    Settle(w);
                    var activeId = w.Windows.Active!.Id;
                    var buttons = w.GetVisualDescendants().OfType<Button>().ToList();
                    if (style == "trendo")
                    {
                        var over = w.DockOverflowNames;
                        Assert.True(over.Count > 0, "kein Überlauf – Test prüft nichts");
                        // Nachprüfung N4 (kein leerer Assert): bei acht Fenstern sind zuerst Angeheftete gewandert, kein Fenster
                        Assert.Contains(over, n => n.StartsWith("pinbar-", StringComparison.Ordinal));
                        Assert.DoesNotContain(over, n => n.StartsWith("task-", StringComparison.Ordinal));
                        // Einstellungen ist offen und aktiv: der feste Knopf trägt den goldenen Strich, kein zweiter Eintrag
                        Assert.Null(buttons.FirstOrDefault(b => b.Name == "task-" + activeId && b.IsEffectivelyVisible && activeId == "settings"));
                        var mark = w.GetVisualDescendants().OfType<Border>().First(b => b.Name == "dock-settings-mark");
                        Assert.True(mark.IsEffectivelyVisible && mark.Width > 10, "aktives Einstellungs-Fenster ohne langen Strich");
                    }
                    else
                    {
                        Assert.True(buttons.First(b => b.Name == "os-app-settings").IsEffectivelyVisible, "aktives Programm in „•••“");
                        Assert.True(w.GetVisualDescendants().OfType<Border>().First(b => b.Name == "os-app-settings-mark").IsVisible, "kein Strich am laufenden Programm");
                        Assert.DoesNotContain(buttons, b => b.Name == "os-task-" + activeId);
                        var visTasks = buttons.Count(b => b.IsEffectivelyVisible && b.Name?.StartsWith("os-task-", StringComparison.Ordinal) == true);
                        var idleApps = buttons.Count(b => b.IsEffectivelyVisible && b.Name?.StartsWith("os-app-", StringComparison.Ordinal) == true && b.Name != "os-app-settings"
                            && !(w.GetVisualDescendants().OfType<Border>().FirstOrDefault(m => m.Name == b.Name + "-mark")?.IsVisible ?? false));
                        Assert.True(w.OsOverflowNames.Count > 0, "kein Überlauf – Test prüft nichts");
                        Assert.True(visTasks >= 1, "keine laufenden Fenster sichtbar");
                        // Nachprüfung N4: solange ein Fenster in „•••“ liegt, ist kein ruhendes Programm mehr sichtbar
                        if (w.OsOverflowNames.Any(n => n.StartsWith("os-task-", StringComparison.Ordinal))) Assert.Equal(0, idleApps);
                    }
                    Assert.Empty(w.ShellAudit(false));
                    // Nachprüfung N4: weitere Fenster öffnen, bis auch Fenster überlaufen – dann darf kein Angeheftetes bzw. ruhendes Programm mehr sichtbar sein.
                    // Der Fall muss wirklich eintreten, sonst prüft der Test die Reihenfolge nur zur Hälfte.
                    var tasksOver = false;
                    foreach (var p in new[] { "office", "fortschritt", "suche", "ressourcen", "system", "ki", "apps", "keys", "components", "approvals", "akten", "ausgabe" })
                    {
                        w.Show(p); Settle(w);
                        var all = w.GetVisualDescendants().OfType<Button>().ToList();
                        if (style == "trendo")
                        {
                            if (!w.DockOverflowNames.Any(n => n.StartsWith("task-", StringComparison.Ordinal))) continue;
                            tasksOver = true;
                            Assert.DoesNotContain(all, b => b.IsEffectivelyVisible && b.Name?.StartsWith("pinbar-", StringComparison.Ordinal) == true);
                        }
                        else
                        {
                            if (!w.OsOverflowNames.Any(n => n.StartsWith("os-task-", StringComparison.Ordinal))) continue;
                            tasksOver = true;
                            Assert.DoesNotContain(all, b => b.IsEffectivelyVisible && b.Name?.StartsWith("os-app-", StringComparison.Ordinal) == true
                                && !(w.GetVisualDescendants().OfType<Border>().FirstOrDefault(m => m.Name == b.Name + "-mark")?.IsVisible ?? false));
                        }
                        // das aktive Fenster bleibt sichtbar – als eigener Eintrag oder im festen Programm, zu dem es gehört
                        var act = w.Windows.Active!;
                        var own = style == "trendo" ? w.DockButtonNameForTests(act.Id)
                            : all.Any(b => b.Name == "os-task-" + act.Id) ? "os-task-" + act.Id : "os-app-" + w.FixedAppOf(act);
                        Assert.True(all.First(b => b.Name == own).IsEffectivelyVisible, $"{style}: aktives Fenster {p} ({own}) in „Weitere“");
                        break;
                    }
                    Assert.True(tasksOver, $"{style}: auch mit 20 Fenstern läuft kein Fenster über – der zweite Teil der Reihenfolge bleibt ungeprüft");
                }
                finally { w.Close(); }
            }
        }
        finally { Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S4/S5: jedes Wort in der Leiste nur einmal („Texte“, „Einstellungen“), ganze Alltagswörter, Hinweis mit vollem Namen")]
    public void Woerter_einmalig()
    {
        var w = Open("trendo", 1920, 1080, 1.0, 10);
        try
        {
            w.Show("settings"); w.Show("start"); Settle(w);
            var words = w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Name?.EndsWith("-word", StringComparison.Ordinal) == true && t.Name != "start-button-word")
                .Select(t => t.Text!).ToList();
            var dup = words.GroupBy(x => x, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Assert.True(dup.Count == 0, "doppelt: " + string.Join(", ", dup) + " in " + string.Join(" | ", words));
            Assert.DoesNotContain(words, x => x.EndsWith('…'));
            Assert.Equal("Folien", MainWindow.DockShortWord("Präsentationen gestalten"));
            Assert.Equal("Projekt", MainWindow.DockShortWord("Neues Projekt starten"));
            Assert.Equal("Werkzeuge", MainWindow.DockShortWord("Werkzeuge: Programme pflegen")); // kein Satzzeichen im Wort
            Assert.Equal("Fotos", MainWindow.DockShortWord("Medien", new HashSet<string>(MainWindow.DockWords.Values, StringComparer.OrdinalIgnoreCase))); // Fotoalbum neben festem „Medien“
            Assert.Equal("Tabellen", MainWindow.DockShortWord("Texte & Tabellen", new HashSet<string>(MainWindow.DockWords.Values, StringComparer.OrdinalIgnoreCase)));
            var pin = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "pinbar-STUDIO-DECKDESIGN-01");
            Assert.Equal("Präsentationen gestalten", Avalonia.Automation.AutomationProperties.GetName(pin));
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S7: Mac-Dock meldet sich beim erneuten Einhängen nicht mehrfach an (ein Größenwechsel = ein Einpassen)")]
    public void Mac_kein_Handler_Leck()
    {
        var w = Open("mac", 1366, 768, 1.0, 0);
        try
        {
            w.Show("start"); Settle(w);
            var dock = w.GetVisualDescendants().OfType<Border>().First(b => b.Name == "os-dock");
            var host = (Panel)dock.Parent!;
            for (var i = 0; i < 5; i++) { host.Children.Remove(dock); Settle(w); host.Children.Add(dock); Settle(w); }
            var before = w.OsFitCallsForTests;
            w.Width = 1300; Settle(w);
            var calls = w.OsFitCallsForTests - before;
            Assert.True(calls is >= 1 and <= 2, $"{calls} Aufrufe nach einem Größenwechsel");
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S8: fehlt eine Leiste, meldet die Prüfung das (je Stil) – sauber heißt nicht „nichts gefunden“")]
    public void Fehlende_Leiste_ist_Befund()
    {
        try
        {
            foreach (var (style, bar) in new[] { ("trendo", "dock-bar"), ("windows", "os-taskbar"), ("mac", "os-dock"), ("linux", "os-topbar") })
            {
                var w = Open(style, 1366, 768, 1.0, 0);
                try
                {
                    w.Show("start"); Settle(w);
                    Assert.Empty(w.ShellAudit(false));
                    var b = w.GetVisualDescendants().OfType<Control>().First(c => c.Name == bar);
                    b.IsVisible = false; Settle(w);
                    Assert.Contains(w.ShellAudit(false), x => x.Contains($"Leiste {bar} nicht gefunden", StringComparison.Ordinal));
                    b.IsVisible = true;
                }
                finally { w.Close(); }
            }
        }
        finally { Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S9: angeheftete Studios stehen in der Leiste (pinbar-*); die Prüfung schlägt an, wenn eines fehlt (Mutationswächter)")]
    public void Angeheftete_in_der_Leiste()
    {
        var w = Open("trendo", 1920, 1080, 1.0, 4);
        try
        {
            w.Show("start"); Settle(w);
            foreach (var id in w.PinnedStudiosForTests)
                Assert.Contains(w.DockTaskbarForTests.Children.OfType<Button>(), b => b.Name == "pinbar-" + id);
            Assert.Empty(w.ShellAudit(false));
            var gone = w.DockTaskbarForTests.Children.OfType<Button>().First(b => b.Name?.StartsWith("pinbar-", StringComparison.Ordinal) == true);
            w.DockTaskbarForTests.Children.Remove(gone);
            Assert.Contains(w.ShellAudit(false), x => x.Contains("fehlt in der Leiste", StringComparison.Ordinal));
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S6: keine Blau-Reste (Einstellungs-Seitenleiste, Startmenü-Profil) und einfarbige Symbole in Karte „Angeheftet“, Startmenü und Fenstertitel")]
    public void Keine_Blau_Reste()
    {
        static bool Blue(IBrush? b) => b is ISolidColorBrush { Color: var c } && c.A > 0x30 && c.B >= c.R + 10 && c.B > c.G + 5; // auch dunkles Marineblau (#0E131C)
        var w = Open("trendo", 1536, 864, 1.0, 4);
        try
        {
            var bad = new List<string>();
            w.Show("settings"); Settle(w);
            var nav = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "settings-nav-aussehen");
            foreach (var a in nav.GetVisualAncestors().OfType<Border>().Take(6).Where(a => Blue(a.Background))) bad.Add($"Einstellungs-Seitenleiste blau: {Hex(((ISolidColorBrush)a.Background!).Color)}");
            if (w.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "settings-side" && b.IsEffectivelyVisible) is { } side)
            {
                if (Blue(side.Background)) bad.Add($"Einstellungen-Seitenspalte blau: {Hex(((ISolidColorBrush)side.Background!).Color)}");
                foreach (var t in side.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text is { } x && (x.Contains("🖥") || x.Contains("🛡") || x.Contains("📈")))) bad.Add($"farbiges Emoji-Symbol: {t.Text}");
            }
            else bad.Add("Seitenspalte settings-side nicht gefunden – Test prüft nichts");
            w.Show("start"); Settle(w); w.OpenStartMenu(); Settle(w);
            var menu = w.GetVisualDescendants().OfType<Control>().First(c => c.Name == "start-menu");
            foreach (var b in menu.GetVisualDescendants().OfType<Border>().Where(b => b.IsEffectivelyVisible && Blue(b.Background))) bad.Add($"Startmenü blau: {b.Name} {Hex(((ISolidColorBrush)b.Background!).Color)}");
            // bunte Verlaufssymbole: Path mit Verlauf statt einer Farbe
            bool Colorful(Control host) => host.GetVisualDescendants().OfType<Shape>().Any(p => p.Fill is IGradientBrush);
            foreach (var b in w.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("sm-pin-", StringComparison.Ordinal) == true && Colorful(b))) bad.Add($"buntes Symbol: {b.Name}");
            w.CloseStartMenu(); Settle(w);
            foreach (var b in w.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("desk-pin-", StringComparison.Ordinal) == true && Colorful(b))) bad.Add($"buntes Symbol: {b.Name}");
            var sid = w.PinnedStudiosForTests.First();
            _ = w.OpenStudio(sid, StudioCatalog.NameOf(sid, sid)); Settle(w);
            Assert.Contains(w.GetVisualDescendants().OfType<ContentControl>(), c => c.Name?.StartsWith("win-icon-", StringComparison.Ordinal) == true);
            foreach (var c in w.GetVisualDescendants().OfType<ContentControl>().Where(c => c.Name?.StartsWith("win-icon-", StringComparison.Ordinal) == true && Colorful(c))) bad.Add($"buntes Symbol im Fenstertitel: {c.Name}");
            Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct()));
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 (KANN): Mac-Titelleiste – Titel passt zum Inhalt („Projekte“), „Zurück“ ohne vorige Seite ohne grauen Kasten und lesbar")]
    public void Mac_Titel_und_Zurueck()
    {
        var w = Open("mac", 1366, 768, 1.0, 0);
        try
        {
            w.Show("projects"); Settle(w);
            var title = w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "head-title" && t.IsEffectivelyVisible);
            Assert.Equal("Projekte", title.Text);
            var back = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "head-back" && b.IsEffectivelyVisible);
            Assert.False(back.IsEnabled);
            var cp = back.GetVisualDescendants().OfType<ContentPresenter>().First();
            var bar = (Border)back.GetVisualAncestors().OfType<Border>().First(b => b.Name == "auftrag-leiste");
            var barC = ((ISolidColorBrush)bar.Background!).Color;
            Assert.True(cp.Background is null || cp.Background is ISolidColorBrush { Color.A: 0 }, $"grauer Kasten: {(cp.Background as ISolidColorBrush)?.Color}");
            var fg = ((ISolidColorBrush)cp.Foreground!).Color;
            var k = A11y.Contrast(Hex(fg), Hex(barC));
            Assert.True(k >= 3, $"„Zurück“ {Hex(fg)} auf {Hex(barC)} = {k:0.00} : 1");
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 S9: heller Modus und Hoher Kontrast – Leisten sauber, Schrift auf Gold lesbar (in der Quelle, ohne Netz)")]
    public void Hell_und_Kontrast()
    {
        try
        {
            foreach (var theme in new[] { "hell", "kontrast" })
                foreach (var style in new[] { "trendo", "windows" })
                {
                    var w = Open(style, 1366, 768, 1.3, 10, theme);
                    try
                    {
                        w.Show("start"); Settle(w);
                        var bad = w.ShellAudit(false, $"{theme}/{style}: ");
                        // Schrift auf Gold auch hier in der Quelle (Netz aus, Gegenprüfung B2) – alle Bereiche der Einstellungen
                        var measured = 0;
                        CalmLook.GoldNet = false;
                        try
                        {
                            w.Show("settings"); Settle(w);
                            foreach (var sec in SettingsSections) { NavPress(w, sec); bad.AddRange(LowOnGold(w, $"{theme}/{style} settings/{sec}", out var n)); measured += n; }
                            // T-0816c (D11): die gewählten Karten haben keine Goldfläche mehr – ihr goldener Rand und ihre Schrift werden zusätzlich gemessen
                            bad.AddRange(LowOnPicked(w, $"{theme}/{style} settings", out var picked)); measured += picked;
                        }
                        finally { CalmLook.GoldNet = true; }
                        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct().Take(30)));
                        Assert.True(measured >= MinGoldSettings, $"{theme}/{style}: nur {measured} Texte/Symbole auf Gold gemessen (mindestens {MinGoldSettings}) – Test prüft zu wenig");
                    }
                    finally { w.Close(); }
                }
        }
        finally { Reset(); }
    }
    [AvaloniaFact(DisplayName = "T-0816 N2: Karte „Angeheftet“ mehrfach neu aufgebaut – ein Größenwechsel der Liste passt die linke Spalte genau einmal ein (kein Handler-Leck)")]
    public void Angeheftet_kein_Handler_Leck()
    {
        var w = Open("trendo", 1366, 768, 1.0, 6);
        try
        {
            w.Show("start"); Settle(w);
            for (var i = 0; i < 4; i++) { w.RebuildPinsCard(); Settle(w); }
            var sv = w.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.Name == "pins-scroll");
            Assert.True(sv.IsEffectivelyVisible, "neu aufgebaute Karte steht nicht in der Spalte");
            var panel = (Panel)sv.Content!;
            var before = w.FitLeftColumnRuns;
            panel.Width = panel.Bounds.Width - 20; Settle(w);
            Assert.Equal(1, w.FitLeftColumnRuns - before);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 N3: Eingriffe des Netzes werden nur gezählt – die Liste wächst nur, wenn ein Test sie einschaltet")]
    public void Netz_Liste_nur_im_Test()
    {
        var w = Open("trendo", 1366, 768, 1.0, 0);
        try
        {
            var host = (Panel)w.GetVisualDescendants().OfType<Control>().First(c => c.Name == "desk-host").GetVisualDescendants().OfType<Panel>().First();
            void Fix()
            {
                var label = new TextBlock { Text = "Auswahl", Foreground = new SolidColorBrush(Color.Parse("#ECEDEF")) };
                var chip = new Border { Background = Brushes.Transparent, Child = label };
                host.Children.Add(chip); Settle(w);
                chip.Background = new SolidColorBrush(Color.Parse("#B38B22")); Dispatcher.UIThread.RunJobs();
                Assert.Equal(A11y.OnAccentDark, Hex(((ISolidColorBrush)label.Foreground!).Color));
                host.Children.Remove(chip);
            }
            CalmLook.RecordGoldFixes = false; CalmLook.ResetGoldFixes();
            Fix(); Fix();
            Assert.Equal(2, CalmLook.GoldFixCount);
            Assert.Empty(CalmLook.GoldFixes);
            CalmLook.RecordGoldFixes = true; CalmLook.ResetGoldFixes();
            Fix();
            Assert.Equal(1, CalmLook.GoldFixCount);
            Assert.Single(CalmLook.GoldFixes);
        }
        finally { CalmLook.RecordGoldFixes = false; w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 N5: Startmenü – die Prüfung erfasst die angehefteten Kacheln (sm-pins-scroll): ganz sichtbar sauber, halb abgeschnitten ein Befund")]
    public void Startmenue_Kacheln_geprueft()
    {
        var w = Open("trendo", 1366, 768, 1.0, 8);
        try
        {
            w.Show("start"); Settle(w); w.OpenStartMenu(); Settle(w);
            var sv = w.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(s => s.Name == "sm-pins-scroll");
            Assert.True(sv is not null && sv.IsEffectivelyVisible, "Rollbereich des Startmenüs heißt nicht sm-pins-scroll – die Prüfung greift dort nicht");
            Assert.DoesNotContain(w.ShellAudit(false), x => x.Contains("sm-pins-scroll", StringComparison.Ordinal));
            // Gegenprobe: so weit rollen, dass die erste Kachel halb oben herausragt
            var tile = sv!.GetVisualDescendants().OfType<Button>().First(b => b.Name?.StartsWith("sm-pin-", StringComparison.Ordinal) == true);
            var y = tile.TranslatePoint(default, (Visual)sv.Content!)!.Value.Y;
            sv.Offset = new Vector(0, y + tile.Bounds.Height / 2); Settle(w);
            Assert.Contains(w.ShellAudit(false), x => x.Contains("in sm-pins-scroll ist nur teilweise sichtbar", StringComparison.Ordinal));
            w.CloseStartMenu(); Settle(w);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 (KANN): „Werkzeuge“ und „Fotos“ stehen in der Leiste mit verschiedenen Symbolen")]
    public void Werkzeuge_und_Fotos_eigene_Symbole()
    {
        var w = Open("trendo", 1536, 864, 1.0, 0);
        try
        {
            foreach (var p in new[] { "werkzeuge", "medien" }) { w.Show(p); Dispatcher.UIThread.RunJobs(); }
            Settle(w);
            string Glyph(string page)
            {
                var win = w.Windows.TaskOrder.First(x => x.Page == page);
                var b = w.GetVisualDescendants().OfType<Button>().First(x => x.Name == w.DockButtonNameForTests(win.Id));
                // Form als Raster: welche Punkte des Symbols gefüllt sind (gleiches Symbol = gleiches Raster)
                var g = b.GetVisualDescendants().OfType<Shape>().First().Data!;
                var r = g.Bounds;
                return string.Concat(Enumerable.Range(0, 24 * 24).Select(i => g.FillContains(new Point(r.X + (i % 24 + 0.5) * r.Width / 24, r.Y + (i / 24 + 0.5) * r.Height / 24)) ? '1' : '0'));
            }
            Assert.NotEqual(Glyph("werkzeuge"), Glyph("medien"));
        }
        finally { w.Close(); Reset(); }
    }
}
