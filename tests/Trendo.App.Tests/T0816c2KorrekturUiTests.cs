using System.Reflection;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using Path = System.IO.Path;
using Shape = Avalonia.Controls.Shapes.Shape;

namespace Trendo.App.Tests;

/// <summary>T-0816c2 (Korrekturrunde zu Etappe C): Symbole-Umschalter ehrlich (M1), gewählte Karte mit Häkchen (M2), GNOME-Uhrpunkt (K1),
/// feste Sprungmarken mit Fokus (K2), einheitliche Namen (K3), Abstände zwischen Wort und nächstem Symbol (K5), Laufwerk einzeilig (K6),
/// GNOME-Mitteilungen ohne fremde Knöpfe (E1). Alle Prüfungen laufen über Namen, Farben und den echten Eingabeweg – sie kompilieren
/// deshalb auch gegen den Stand ec46a05f7 und sind dort rot.</summary>
[Collection(nameof(GoldNetAllein))]
public class T0816c2Korrektur_Ui
{
    static readonly List<string> Roots = [];

    static MainWindow Open(string style, string theme = "dunkel", int width = 1536, int height = 864, int level = UserLevel.Erweitert)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root); lock (Roots) Roots.Add(root);
        var s = UserSettings.Load(root);
        s.SetupDone = true; s.Style = style; s.Theme = theme;
        s.Save(root);
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = width, Height = height };
        w.ProgramSetLevel(level);
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Show();
        Settle(w);
        return w;
    }

    static void Settle(MainWindow w) { for (var i = 0; i < 4; i++) { W2Ui.Settle(); w.UpdateLayout(); } }

    static void Reset()
    {
        CalmLook.GoldNet = true; CalmLook.RecordGoldFixes = false;
        var w = Open("trendo"); w.Close();
        lock (Roots)
        {
            foreach (var r in Roots) try { Directory.Delete(r, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            Roots.Clear();
        }
    }

    static void Press(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); W2Ui.Settle(); }
    static T Find<T>(Visual root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);
    static T? TryFind<T>(Visual root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static T? Any<T>(Visual root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    static Color Behind(Control c)
    {
        foreach (var a in c.GetVisualAncestors().OfType<Control>())
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, ContentPresenter cp => cp.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is ISolidColorBrush { Color.A: >= 230 } s) return s.Color;
        }
        return MainWindow.ThemeIsLight ? Avalonia.Media.Colors.White : Color.Parse("#1E1E1E");
    }

    static Rect In(Visual v, Visual to) => v.TranslatePoint(new Point(0, 0), to) is { } p ? new Rect(p, v.Bounds.Size) : default;

    // ---------------- M1 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 M1: in Windows, Mac und GNOME ist der Symbole-Umschalter sichtbar gesperrt – mit Grund im Namen für Bildschirmleser und ehrlichem Hinweistext; im Trendo-Stil wählbar")]
    public void M1_Symbole_nur_im_Trendo_Stil()
    {
        foreach (var style in new[] { "windows", "mac", "linux" })
        {
            var w = Open(style);
            try
            {
                w.Show("settings"); Settle(w);
                foreach (var id in new[] { "schlicht", "foto" })
                {
                    var b = Find<Button>(w, "symbols-" + id);
                    Assert.False(b.IsEnabled, $"{style}: „{id}“ ist anklickbar, wirkt aber nicht");
                    var name = AutomationProperties.GetName(b) ?? "";
                    Assert.Contains("Trendo-Stil", name, StringComparison.Ordinal);
                    Assert.Contains("Trendo-Stil", ToolTip.GetTip(b) as string ?? "", StringComparison.Ordinal);
                    Assert.NotNull(TryFind<Control>(b, "symbols-lock-" + id)); // sichtbares Schloss statt Häkchen
                    Assert.Null(TryFind<Control>(b, "picked-check"));
                }
                Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && (t.Text ?? "").Contains("gilt für den Trendo-Stil", StringComparison.Ordinal)
                    && (t.Text ?? "").Contains("gewohnten Symbole", StringComparison.Ordinal));
            }
            finally { w.Close(); }
        }
        var tw = Open("trendo");
        try
        {
            tw.Show("settings"); Settle(tw);
            Assert.True(Find<Button>(tw, "symbols-foto").IsEnabled, "im Trendo-Stil muss „Foto“ wählbar bleiben");
            Assert.True(Find<Button>(tw, "symbols-schlicht").IsEnabled);
        }
        finally { tw.Close(); Reset(); }
    }

    // ---------------- M2 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 M2: gewählte Karte nicht nur über Farbe – Häkchen in der Karte (wie Windows 11), in hell und dunkel mindestens 3 : 1")]
    public void M2_Gewaehlt_mit_Haekchen()
    {
        foreach (var theme in new[] { "dunkel", "hell" })
        {
            var w = Open("trendo", theme);
            try
            {
                w.Show("settings"); Settle(w);
                var picked = Find<Button>(w, "theme-" + theme);
                var check = picked.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "picked-check" && c.IsEffectivelyVisible);
                Assert.True(check is not null, $"{theme}: gewählte Karte ohne Häkchen");
                var other = Find<Button>(w, theme == "hell" ? "theme-dunkel" : "theme-hell");
                Assert.DoesNotContain(other.GetVisualDescendants().OfType<Control>(), c => c.Name == "picked-check" && c.IsEffectivelyVisible);
                // Häkchen-Fläche gegen die Karte und das Zeichen gegen die Fläche
                var badge = (Border)check!;
                var bg = ((ISolidColorBrush)badge.Background!).Color;
                var k1 = A11y.Contrast(Hex(bg), Hex(Behind(badge)));
                Assert.True(k1 >= 3, $"{theme}: Häkchen-Fläche {Hex(bg)} auf {Hex(Behind(badge))} = {k1:0.00} : 1");
                var glyph = badge.GetVisualDescendants().OfType<Shape>().First(s => s.IsEffectivelyVisible);
                var fg = ((ISolidColorBrush)glyph.Fill!).Color;
                var k2 = A11y.Contrast(Hex(fg), Hex(bg));
                Assert.True(k2 >= 3, $"{theme}: Häkchen {Hex(fg)} auf {Hex(bg)} = {k2:0.00} : 1");
                Assert.True(glyph.Bounds.Width >= 8, "Häkchen zu klein");
            }
            finally { w.Close(); }
        }
        Reset();
    }

    // ---------------- K1 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 K1: GNOME-Uhrpunkt erscheint sofort bei einer Mitteilung, verschwindet nach dem Öffnen des Uhrmenüs (gelesen) und kommt erst mit neuer Mitteilung wieder; „Leeren“ nimmt ihn sofort weg")]
    public void K1_Uhrpunkt_sofort_und_gelesen()
    {
        var w = Open("linux");
        try
        {
            Border Dot() => Any<Border>(w, "os-clock-dot")!;
            Assert.NotNull(Any<Border>(w, "os-clock-dot"));
            Assert.False(Dot().IsVisible, "ohne Mitteilung kein Punkt");
            w.Toast("Erste Mitteilung"); W2Ui.Settle();
            Assert.True(Dot().IsVisible, "Punkt erscheint nicht sofort (erst nach dem 15-Sekunden-Takt)");
            Press(Find<Button>(w, "os-toggle-clock")); Settle(w);
            Assert.True(w.OsWidgetsOpen);
            Assert.False(Dot().IsVisible, "nach dem Öffnen des Uhrmenüs gilt die Mitteilung als gelesen");
            w.ToggleOsWidgets(); Settle(w);
            Assert.False(Dot().IsVisible, "nach dem Schließen bleibt „gelesen“");
            // auch der 15-Sekunden-Takt bringt den Punkt nicht zurück
            foreach (var u in Updates(w)) u();
            Assert.False(Dot().IsVisible, "Takt bringt gelesenen Punkt zurück");
            w.Toast("Zweite Mitteilung"); W2Ui.Settle();
            Assert.True(Dot().IsVisible, "neue Mitteilung zeigt den Punkt wieder");
            Press(Find<Button>(w, "os-toggle-clock")); Settle(w);
            w.Toast("Dritte Mitteilung"); W2Ui.Settle();
            Assert.False(Dot().IsVisible, "bei offenem Uhrmenü steht die neue Mitteilung schon in der Liste – kein Punkt");
            Assert.Contains(Find<Border>(w, "os-widgets").GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Dritte Mitteilung");
            Press(Find<Button>(w, "os-notes-clear")); Settle(w);
            Assert.False(Dot().IsVisible, "nach „Leeren“ kein Punkt");
        }
        finally { w.Close(); Reset(); }
    }

    static List<Action> Updates(MainWindow w)
    {
        var f = typeof(MainWindow).GetField("_osClockUpdates", BindingFlags.NonPublic | BindingFlags.Instance)!;
        return f.GetValue(w) switch
        {
            IEnumerable<Action> l => [.. l],
            System.Collections.IDictionary d => [.. d.Values.OfType<Action>()],
            _ => [],
        };
    }

    [AvaloniaFact(DisplayName = "T-0816c2 K1: Neuaufbau der Leiste lässt die Liste der Uhr-Aktualisierungen nicht wachsen (alte Einträge fallen weg)")]
    public void K1_Uhr_Aktualisierungen_wachsen_nicht()
    {
        foreach (var (style, builder) in new[] { ("linux", "GnomeTopBar"), ("mac", "MacMenuBar") })
        {
            var w = Open(style);
            try
            {
                var before = Updates(w).Count;
                Assert.True(before > 0);
                var m = typeof(MainWindow).GetMethod(builder, BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.True(m is not null, builder + " fehlt");
                for (var i = 0; i < 3; i++) m.Invoke(w, null);
                Assert.Equal(before, Updates(w).Count);
            }
            finally { w.Close(); }
        }
        Reset();
    }

    // ---------------- K2 / K3 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 K2: Sprungmarken stehen fest über dem Bildlaufbereich; nach dem Sprung liegt der Fokus auf der Abschnittsüberschrift (mit Namen für Bildschirmleser)")]
    public void K2_Sprungmarken_fest_und_Fokus()
    {
        var w = Open("trendo", height: 720);
        try
        {
            w.Show("settings"); Settle(w);
            var nav = Find<Control>(w, "settings-jump");
            var scroll = Find<Control>(w, "settings-sections").GetVisualAncestors().OfType<ScrollViewer>().First();
            Assert.DoesNotContain(scroll, nav.GetVisualAncestors());
            foreach (var id in new[] { "start", "mehr", "hintergrund", "aussehen" })
            {
                Press(Find<Button>(w, "settings-nav-" + id)); Settle(w);
                // Sprungmarken bleiben im Bild
                var r = In(nav, w);
                Assert.True(r.Y >= 0 && r.Bottom <= w.Bounds.Height, $"{id}: Sprungmarken aus dem Bild ({r})");
                var focused = TopLevel.GetTopLevel(w)!.FocusManager!.GetFocusedElement() as Control;
                Assert.True(focused?.Name == "settings-head-" + id, $"{id}: Fokus auf {focused?.Name ?? focused?.GetType().Name ?? "nichts"}");
                Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(focused!)), $"{id}: Überschrift ohne Namen für Bildschirmleser");
            }
            // auch aus einer anderen Ansicht heraus (Seite wird dafür neu aufgebaut), auch zum ersten Abschnitt
            foreach (var id in new[] { "aussehen", "bedienung" })
            {
                w.Show("start"); Settle(w);
                w.JumpToSettingsSection(id); Settle(w);
                var focused = TopLevel.GetTopLevel(w)!.FocusManager!.GetFocusedElement() as Control;
                Assert.True(focused?.Name == "settings-head-" + id, $"von „start“ nach {id}: Fokus auf {focused?.Name ?? focused?.GetType().Name ?? "nichts"}");
            }
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c2 K3: Sprungmarke und Abschnitt heißen gleich („Weiteres“ statt „Weiteres“/„Mehr“)")]
    public void K3_Weiteres_einheitlich()
    {
        var w = Open("trendo");
        try
        {
            w.Show("settings"); Settle(w);
            var nav = Find<Button>(w, "settings-nav-mehr").GetVisualDescendants().OfType<TextBlock>().First(t => !string.IsNullOrWhiteSpace(t.Text)).Text;
            var sec = Any<StackPanel>(w, "settings-section-mehr")!;
            var head = sec.GetVisualDescendants().OfType<TextBlock>().First(t => !string.IsNullOrWhiteSpace(t.Text)).Text;
            Assert.Equal(nav, head);
            Assert.NotEqual("Mehr", head); // „Mehr“ ist schon „Mehr anzeigen“ der Stufe „Einfach“
        }
        finally { w.Close(); Reset(); }
    }

    // ---------------- K5 ----------------

    /// <summary>Für nebeneinanderliegende Knöpfe in <paramref name="row"/>: Abstand vom Wort des linken Knopfs bis zum ersten Zeichen des rechten.</summary>
    static List<string> TightGaps(MainWindow w, Panel row, string where)
    {
        var bad = new List<string>();
        var items = row.Children.Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0).ToList();
        for (var i = 0; i + 1 < items.Count; i++)
        {
            var a = items[i]; var b = items[i + 1];
            var words = a.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Bounds.Width > 0 && SimpleWords.Readable(t.Text ?? "")).ToList();
            if (words.Count == 0) continue;
            var wordRight = words.Max(t => In(t, w).Right);
            var leaves = b.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && c.Bounds.Width > 0 && c is TextBlock or Shape or Image).ToList();
            if (leaves.Count == 0) continue;
            var ra = In(a, w); var rb = In(b, w);
            if (Math.Abs(ra.Center.Y - rb.Center.Y) > 8) continue; // umgebrochen: andere Zeile
            var next = leaves.Min(c => In(c, w).X);
            if (next - wordRight < 6) bad.Add($"{where}: „{string.Join(" ", words.Select(t => t.Text))}“ ({a.Name}) → {b.Name}: {next - wordRight:0.0} px");
        }
        return bad;
    }

    [AvaloniaFact(DisplayName = "T-0816c2 K5: in Dateien („Einfach“) und im Fensterkopf liegen zwischen Wort und nächstem Symbol mindestens 6 px; in Windows, Mac und GNOME zeigen die Fensterknöpfe nur das Symbol (mit Hinweis und Namen)")]
    public void K5_Abstand_Wort_Symbol()
    {
        var bad = new List<string>();
        foreach (var style in new[] { "trendo", "windows", "mac", "linux" })
        {
            var w = Open(style, level: UserLevel.Einfach);
            try
            {
                w.Show("dateien"); Settle(w);
                if (TryFind<WrapPanel>(w, "fb-commands") is { } cmd) bad.AddRange(TightGaps(w, cmd, style + " Befehle"));
                var nav = Find<Button>(w, "fb-back").GetVisualAncestors().OfType<StackPanel>().First();
                bad.AddRange(TightGaps(w, nav, style + " Navigation"));
                // Fensterknöpfe: im Fensterrahmen (win-*), in der gemeinsamen Kopfleiste (head-*) oder in der Dateien-Kopfleiste (fb-close/-min/-max)
                static bool IsCap(string? n) => n is { } x && (x.StartsWith("win-min-", StringComparison.Ordinal) || x.StartsWith("win-max-", StringComparison.Ordinal) || x.StartsWith("win-close-", StringComparison.Ordinal)
                    || x is "head-min" or "head-max" or "head-close" or "fb-close" or "fb-min" or "fb-max");
                var capButtons = w.GetVisualDescendants().OfType<Button>().Where(b => IsCap(b.Name) && b.IsEffectivelyVisible).ToList();
                Assert.True(capButtons.Count > 0, $"{style}: keine Fensterknöpfe gefunden");
                foreach (var c in capButtons.Select(b => b.Parent).OfType<Panel>().Distinct())
                    bad.AddRange(TightGaps(w, c, style + " Fensterknöpfe"));
                if (style == "trendo") continue;
                foreach (var b in capButtons)
                {
                    var words = b.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && SimpleWords.Readable(t.Text ?? "")).Select(t => t.Text).ToList();
                    Assert.True(words.Count == 0, $"{style}: {b.Name} zeigt Wort „{string.Join(" ", words)}“ statt nur Symbol");
                    Assert.False(string.IsNullOrWhiteSpace(AutomationProperties.GetName(b)), $"{style}: {b.Name} ohne Namen für Bildschirmleser");
                    Assert.NotNull(ToolTip.GetTip(b));
                }
            }
            finally { w.Close(); }
        }
        Reset();
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    // ---------------- K6 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 K6: „Lokaler Datenträger (C:)“ steht in der Seitenleiste einzeilig wie im Windows-Explorer")]
    public void K6_Laufwerk_einzeilig()
    {
        foreach (var style in new[] { "windows", "trendo" })
        {
            var w = Open(style);
            try
            {
                w.Show("dateien"); Settle(w);
                var drives = w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name?.StartsWith("fb-side-drive-", StringComparison.Ordinal) == true).ToList();
                Assert.NotEmpty(drives);
                foreach (var d in drives)
                {
                    var t = d.GetVisualDescendants().OfType<TextBlock>().First(x => (x.Text ?? "").Contains('(', StringComparison.Ordinal));
                    // eine Zeile = Höhe desselben Texts ohne Umbruch (gleiche Schrift und Größe – unabhängig von der Schriftart des Testlaufs)
                    var probe = new TextBlock { Text = t.Text, FontSize = t.FontSize, FontFamily = t.FontFamily, FontWeight = t.FontWeight, TextWrapping = TextWrapping.NoWrap };
                    probe.Measure(Size.Infinity);
                    var line = probe.DesiredSize.Height + 1;
                    // Umbruch nur bei echtem Platzmangel: passt der Text nicht in eine Zeile, muss die Seitenleiste schon ihre größte Breite haben
                    var bar = d.GetVisualAncestors().OfType<Border>().First(x => x.Name == "fb-sidebar");
                    var room = bar.MaxWidth - (bar.Bounds.Width - t.Bounds.Width); // Platz für den Text bei größter Breite der Leiste
                    Assert.True(t.Bounds.Height < line || probe.DesiredSize.Width > room, $"{style}: „{t.Text}“ bricht um ({t.Bounds.Height:0.0} px hoch, eine Zeile < {line:0.0} px; einzeilig {probe.DesiredSize.Width:0} px; Text {t.Bounds.Width:0} px breit, Knopf {d.Bounds.Width:0} px, Feld {(t.Parent as Control)?.Bounds.Width:0} px, Symbol {((t.Parent as Panel)?.Children[0])?.Bounds.Width:0} px, Leiste {d.GetVisualAncestors().OfType<Border>().FirstOrDefault(x => x.Name == "fb-sidebar")?.Bounds.Width:0} px)");
                }
            }
            finally { w.Close(); }
        }
        Reset();
    }

    // ---------------- E1 ----------------

    [AvaloniaFact(DisplayName = "T-0816c2 E1: GNOME-Uhrmenü ohne Mitteilungen zeigt „Keine Mitteilungen“ – kein „Erstes Projekt anlegen“ im Mitteilungsbereich")]
    public void E1_Gnome_Mitteilungen_leer()
    {
        var w = Open("linux");
        try
        {
            Press(Find<Button>(w, "os-toggle-clock")); Settle(w);
            var panel = Find<Border>(w, "os-widgets");
            Assert.Null(TryFind<Button>(panel, "btn-first-project"));
            Assert.DoesNotContain(panel.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && (t.Text ?? "").Contains("Erstes Projekt", StringComparison.Ordinal));
            var empty = Find<StackPanel>(panel, "os-notes-empty");
            Assert.Contains(empty.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Keine Mitteilungen");
            // die Projekte bleiben erreichbar: über die Übersicht (Aktivitäten) und die Seite „Projekte“
            w.Show("projects"); Settle(w);
            Assert.Equal("projects", w.CurrentView);
        }
        finally { w.Close(); Reset(); }
    }
}
