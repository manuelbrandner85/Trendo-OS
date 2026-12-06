using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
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
using Shape = Avalonia.Controls.Shapes.Path;

namespace Trendo.App.Tests;

/// <summary>T-0816c (Design-Etappe C, freigegeben 04.12.2026): D3 eine Symbolsprache, D10 Dateien wie ein Profi-Explorer, D11 Einstellungen auf
/// einer Seite, D12 Bedienstile näher am Original. Die Prüfungen arbeiten nur über Namen, Farben, Einstellungsdatei und den echten Eingabeweg –
/// sie laufen deshalb auch gegen den Stand vor der Etappe (8147809ac) und sind dort rot.</summary>
[Collection(nameof(GoldNetAllein))]
public class T0816cDesign_Ui
{
    static readonly List<string> Roots = [];

    static MainWindow Open(string style, string theme = "dunkel", string? root = null, int width = 1536, int height = 864, Action<JsonObject>? edit = null)
    {
        if (root is null)
        {
            root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root); lock (Roots) Roots.Add(root);
            var s = UserSettings.Load(root);
            s.SetupDone = true; s.Style = style; s.Theme = theme;
            s.Save(root);
            if (edit is not null)
            {
                var file = SettingsFile(root);
                var json = JsonNode.Parse(File.ReadAllText(file))!.AsObject();
                edit(json);
                File.WriteAllText(file, json.ToJsonString());
            }
        }
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = width, Height = height };
        w.ProgramSetLevel(UserLevel.Erweitert);
        w.FreigabeConfirm = _ => Task.FromResult(true);
        w.Show();
        Settle(w);
        return w;
    }

    static string SettingsFile(string root) => Directory.GetFiles(root, "settings.json", SearchOption.AllDirectories).First();
    static string RootOf(MainWindow w) => Roots.Last(r => Directory.Exists(r));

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
    static T Find<T>(MainWindow w, string name) where T : Control => w.GetVisualDescendants().OfType<T>().First(c => c.Name == name && c.IsEffectivelyVisible);
    static T? TryFind<T>(MainWindow w, string name) where T : Control => w.GetVisualDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    /// <summary>Das Trendo-Logo ist eine Marke, kein Programmsymbol (bleibt in beiden Symbol-Arten).</summary>
    static bool IsLogo(Control c) => c.GetVisualAncestors().OfType<Control>().Any(a => a.Name == "trendo-logo");
    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    /// <summary>Emoji wie in der Zählung des Berichts: Bildzeichen, Dingbats/Verschiedene Symbole mit Emoji-Darstellung, ⏩–⏺ u. ä.;
    /// Pfeile, Häkchen, Punkte und Rechenzeichen zählen nicht. ⚠ ist Statuszeichen (Ausnahmeliste).</summary>
    static bool IsEmoji(int cp) => cp != 0x26A0 && !"✓✔✕✗✘★☆●◆○◉☐☑☒■□▲▼•·…–—".Contains(char.ConvertFromUtf32(cp), StringComparison.Ordinal)
        && (cp is >= 0x1F000 and <= 0x1FAFF or >= 0x2600 and <= 0x27BF or 0x2B50 or 0x2B55 or 0x231A or 0x231B or >= 0x23E9 and <= 0x23FA);
    static IEnumerable<string> EmojiIn(string? s)
    {
        if (string.IsNullOrEmpty(s)) yield break;
        for (var i = 0; i < s.Length; i++)
        {
            var cp = char.ConvertToUtf32(s, i);
            if (char.IsHighSurrogate(s[i])) i++;
            if (IsEmoji(cp)) yield return char.ConvertFromUtf32(cp);
        }
    }

    /// <summary>Sichtbare Emoji auf der Oberfläche (Texte und reine Zeichen-Inhalte von Knöpfen).</summary>
    static List<string> VisibleEmoji(Control root, string where) =>
        [.. root.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Bounds.Width > 0)
            .SelectMany(t => EmojiIn(t.Text).Select(e => $"{where}: {e} in „{t.Text}“ ({t.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 })?.Name})"))];

    /// <summary>Farbton (0–360) und Sättigung einer Farbe.</summary>
    static (double H, double S, double L) Hsl(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), l = (max + min) / 2, d = max - min;
        if (d < 1e-6) return (0, 0, l);
        var s = d / (1 - Math.Abs(2 * l - 1));
        var h = max == r ? 60 * (((g - b) / d) % 6) : max == g ? 60 * ((b - r) / d + 2) : 60 * ((r - g) / d + 4);
        return (h < 0 ? h + 360 : h, s, l);
    }

    /// <summary>Erlaubte Symbolfarbe: neutral (grau), Gold (aktiv) oder Status (grün/gelb/rot).</summary>
    static bool CalmColor(IBrush? b, out string what)
    {
        what = "";
        if (b is null) return true;
        if (b is not ISolidColorBrush sb) { what = "Verlauf " + b.GetType().Name; return false; }
        var (h, s, _) = Hsl(sb.Color);
        if (sb.Color.A < 40 || s < 0.25) return true;            // neutral
        if (h is >= 30 and <= 60) return true;                      // Gold / Gelb (Status „Achtung“)
        if (h is >= 90 and <= 160) return true;                     // Grün (Status „gut“)
        if (h is <= 12 or >= 345) return true;                      // Rot (Status „Fehler“)
        what = $"{Hex(sb.Color)} (Farbton {h:0})"; return false;
    }

    static Color Behind(Control c)
    {
        foreach (var a in c.GetVisualAncestors().OfType<Control>())
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, ContentPresenter cp => cp.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is ISolidColorBrush { Color.A: >= 230 } s) return s.Color;
        }
        return MainWindow.ThemeIsLight ? Avalonia.Media.Colors.White : Color.Parse("#1E1E1E");
    }

    // ---------------- D3 ----------------

    [AvaloniaFact(DisplayName = "T-0816c D3: „Schlicht“ ist Standard – auch bei alten Einstellungen ohne Eintrag; Leiste und Desktop ohne Foto-Symbole, Linien-Symbol hell auf Graphit (≥ 3 : 1)")]
    public void D3_Schlicht_ist_Standard()
    {
        // alte settings.json ohne den neuen Eintrag (bestehende Nutzer)
        var w = Open("trendo", edit: j =>
        {
            j.Remove("Symbole"); // vor der Etappe gab es den Eintrag nicht; danach wird er hier entfernt
            Assert.False(j.ContainsKey("Symbole"));
            j["DesktopIcons"] = new JsonArray([.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(3).Select(k => (JsonNode)JsonValue.Create(k)!)]);
        });
        try
        {
            var dock = Find<Control>(w, "dock-bar");
            var photos = dock.GetVisualDescendants().OfType<Image>().Where(i => i.IsEffectivelyVisible && !IsLogo(i) && !i.GetVisualAncestors().OfType<Button>().Any(b => b.Name?.StartsWith("dock-app-", StringComparison.Ordinal) == true)).ToList();
            Assert.True(photos.Count == 0, $"{photos.Count} Foto-Symbole in der Leiste");
            w.Show("start"); Settle(w);
            var desk = w.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name is { } n && (n.StartsWith("tile-", StringComparison.Ordinal) || n.StartsWith("module-", StringComparison.Ordinal))).ToList();
            Assert.NotEmpty(desk);
            var deskPhotos = desk.Where(b => b.GetVisualDescendants().OfType<Image>().Any(i => i.IsEffectivelyVisible)).Select(b => b.Name).ToList();
            Assert.True(deskPhotos.Count == 0, "Foto auf Desktop-Kacheln: " + string.Join(", ", deskPhotos));
            // Linien-Symbole der Leiste: neutral hell auf Graphit, Kontrast als Bedienelement mindestens 3 : 1
            var icons = dock.GetVisualDescendants().OfType<Shape>().Where(p => p.IsEffectivelyVisible && p.Bounds.Width >= 18 && p.Fill is ISolidColorBrush).ToList();
            Assert.True(icons.Count >= 6, $"nur {icons.Count} Linien-Symbole in der Leiste");
            foreach (var p in icons)
            {
                Assert.True(CalmColor(p.Fill, out var bad), $"bunte Leistenfarbe {bad} ({p.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 })?.Name})");
                var k = A11y.Contrast(Hex(((ISolidColorBrush)p.Fill!).Color), Hex(Behind(p)));
                Assert.True(k >= 3, $"Symbol {Hex(((ISolidColorBrush)p.Fill!).Color)} auf {Hex(Behind(p))} = {k:0.00} : 1");
            }
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D3: Umschalter „Symbole: Schlicht | Foto“ unter Aussehen wirkt sofort ohne Neustart, wird gespeichert und gilt nach dem Neustart")]
    public void D3_Umschalter_Foto_Schlicht()
    {
        var w = Open("trendo");
        try
        {
            var root = RootOf(w);
            w.Show("settings"); Settle(w);
            var foto = Find<Button>(w, "symbols-foto");
            Assert.Contains("Foto", AutomationProperties.GetName(foto) ?? "", StringComparison.Ordinal);
            Press(foto); Settle(w);
            Assert.Null(w.ReopenedAs); // ohne Neustart
            int Photos(MainWindow x) => Find<Control>(x, "dock-bar").GetVisualDescendants().OfType<Image>().Count(i => i.IsEffectivelyVisible && !IsLogo(i));
            Assert.True(Photos(w) >= 4, $"nach „Foto“ nur {Photos(w)} Foto-Symbole");
            Assert.Equal("foto", JsonNode.Parse(File.ReadAllText(SettingsFile(root)))!["Symbole"]?.GetValue<string>());
            Assert.Contains("gewählt", AutomationProperties.GetName(Find<Button>(w, "symbols-foto")) ?? "", StringComparison.Ordinal);
            w.Close();
            // Neustart mit derselben Einstellungsdatei
            w = Open("trendo", root: root); Settle(w);
            Assert.True(Photos(w) >= 4, "„Foto“ ist nach dem Neustart nicht mehr gewählt");
            w.Show("settings"); Settle(w);
            Press(Find<Button>(w, "symbols-schlicht")); Settle(w);
            Assert.Equal(0, Photos(w));
            Assert.Equal("schlicht", JsonNode.Parse(File.ReadAllText(SettingsFile(root)))!["Symbole"]?.GetValue<string>());
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D3: Hülle ohne Emoji – Startbildschirm, Startmenü, Einstellungen, KI-Zentrale, Dateien, Alle Studios (⚠ bleibt Statuszeichen)")]
    public void D3_Huelle_ohne_Emoji()
    {
        var w = Open("trendo");
        try
        {
            var bad = new List<string>();
            foreach (var page in new[] { "start", "settings", "ki-fragen", "studios", "dateien" })
            {
                w.Show(page); Settle(w);
                bad.AddRange(VisibleEmoji(w, page));
            }
            // T-0816c2 (K4): auch Zustände, die erst nach einer Handlung erscheinen – angehängte Dateien im Chat (Bild, Text) mit Hinweis
            var png = Path.Combine(RootOf(w), "bild.png"); var txt = Path.Combine(RootOf(w), "notiz.txt");
            File.WriteAllBytes(png, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]); File.WriteAllText(txt, "Notiz");
            w.AskAttach([png, txt]); Settle(w);
            Assert.NotNull(TryFind<Control>(w, "ask-file-0"));
            bad.AddRange(VisibleEmoji(w, "ki-fragen mit Anhängen"));
            w.OpenStartMenu(); Settle(w);
            bad.AddRange(VisibleEmoji(w, "Startmenü"));
            Assert.True(bad.Count == 0, string.Join("\n", bad.Distinct().Take(30)));
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D3: Seitensymbole einfarbig – Startbildschirm, Alle Studios und Startmenü ohne bunte Symbolfarben (nur grau, Gold, Status)")]
    public void D3_Seitensymbole_einfarbig()
    {
        var w = Open("trendo");
        try
        {
            var bad = new List<string>(); var seen = 0;
            void Check(string where)
            {
                foreach (var p in w.GetVisualDescendants().OfType<Shape>().Where(p => p.IsEffectivelyVisible && p.Bounds.Width >= 10))
                {
                    // Web-App-Originalzeichen und Studio-Bildkarten sind Bilder, keine Pfade; das Trendo-Logo ist eine Marke
                    if (p.GetVisualAncestors().OfType<Control>().Any(a => a.Name is { } n && (n.StartsWith("logo", StringComparison.Ordinal) || n.Contains("brand", StringComparison.Ordinal)))) continue;
                    seen++;
                    if (!CalmColor(p.Fill, out var what)) bad.Add($"{where}: {what} ({p.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 })?.Name})");
                }
            }
            foreach (var page in new[] { "start", "studios" }) { w.Show(page); Settle(w); Check(page); }
            w.OpenStartMenu(); Settle(w); Check("Startmenü");
            Assert.True(seen >= 20, $"nur {seen} Symbole gemessen");
            Assert.True(bad.Count == 0, $"{bad.Count} bunte Symbole:\n" + string.Join("\n", bad.Distinct().Take(25)));
        }
        finally { w.Close(); Reset(); }
    }

    // ---------------- D10 ----------------

    [AvaloniaFact(DisplayName = "T-0816c D10: Dateien – Befehle in Gruppen mit Trennern, Bearbeiten-Befehle als Linien-Symbole mit Hinweis und Namen, „Neu“ und „Ansicht“ mit Wort")]
    public void D10_Werkzeugleiste()
    {
        var w = Open("windows");
        try
        {
            w.FilesGo(Path.Combine(RootOf(w))); Settle(w);
            w.Show("dateien"); Settle(w);
            var cmd = Find<WrapPanel>(w, "fb-commands");
            var seps = cmd.Children.OfType<Border>().Count(b => b.Width <= 2 && b.IsVisible);
            Assert.True(seps >= 3, $"nur {seps} Trenner in der Befehlsleiste");
            foreach (var (name, word) in new[] { ("fb-cut", "Ausschneiden"), ("fb-copy", "Kopieren"), ("fb-paste", "Einfügen"), ("fb-rename", "Umbenennen"), ("fb-delete", "Löschen") })
            {
                var b = cmd.GetVisualDescendants().OfType<Button>().First(x => x.Name == name);
                Assert.Contains(word, AutomationProperties.GetName(b) ?? "", StringComparison.Ordinal);
                Assert.NotNull(ToolTip.GetTip(b));
                Assert.True(b.GetVisualDescendants().OfType<Shape>().Any(), $"{name}: kein Linien-Symbol");
                Assert.Empty(b.GetVisualDescendants().OfType<TextBlock>().SelectMany(t => EmojiIn(t.Text)));
            }
            foreach (var (name, word) in new[] { ("fb-new-folder", "Neu"), ("fb-view", "Ansicht") })
            {
                var b = cmd.GetVisualDescendants().OfType<Button>().First(x => x.Name == name);
                Assert.True(b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == word && t.IsEffectivelyVisible), $"{name} ohne Wort „{word}“");
            }
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D10: Laufwerk heißt „Lokaler Datenträger (C:)“ – ohne Pfad und ohne Abschneiden, in der Seitenleiste und auf „Dieser PC“")]
    public void D10_Laufwerksname()
    {
        var w = Open("windows");
        try
        {
            w.FilesGo(MainWindow.PcPlace); Settle(w);
            w.Show("dateien"); Settle(w);
            var rx = new System.Text.RegularExpressions.Regex(@"^\S.* \([A-Z]:\)$");
            var tile = Find<Button>(w, "fb-drive-0");
            var tileText = tile.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text is { } x && x.Contains('(', StringComparison.Ordinal));
            Assert.Matches(rx, tileText.Text!);
            Assert.True(tileText.TextTrimming == TextTrimming.None || tileText.DesiredSize.Width <= tileText.Bounds.Width + 0.5, "Laufwerksname abgeschnitten");
            var side = w.GetVisualDescendants().OfType<Button>().First(b => b.Name?.StartsWith("fb-side-drive-", StringComparison.Ordinal) == true && b.IsEffectivelyVisible);
            var sideText = side.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text is { Length: > 0 });
            Assert.Matches(rx, sideText.Text!);
            Assert.DoesNotContain("\\", sideText.Text!, StringComparison.Ordinal);
        }
        finally { w.Close(); Reset(); }
    }

    // ---------------- D11 ----------------

    [AvaloniaFact(DisplayName = "T-0816c D11: Einstellungen auf einer scrollbaren Seite – alle Abschnitte da, Sprungmarke bringt „Bedienung“ in Sicht, linke Spalte bleibt")]
    public void D11_Eine_Seite_mit_Sprungmarken()
    {
        var w = Open("trendo", height: 760);
        try
        {
            w.Show("settings"); Settle(w);
            foreach (var id in new[] { "aussehen", "farbe", "hintergrund", "bedienung", "start", "mehr" })
                Assert.True(w.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "settings-section-" + id && c.IsEffectivelyVisible), $"Abschnitt {id} nicht auf der Seite");
            Assert.NotNull(TryFind<Control>(w, "settings-side")); // linke Spalte der Einstellungen bleibt
            var sec = Find<Control>(w, "settings-section-bedienung");
            var scroll = sec.GetVisualAncestors().OfType<ScrollViewer>().First();
            Press(Find<Button>(w, "settings-nav-bedienung")); Settle(w);
            sec = Find<Control>(w, "settings-section-bedienung"); scroll = sec.GetVisualAncestors().OfType<ScrollViewer>().First();
            var top = sec.TranslatePoint(new Point(0, 0), scroll)!.Value.Y;
            Assert.True(scroll.Offset.Y > 0, "Sprungmarke hat nicht gescrollt");
            Assert.InRange(top, -1, scroll.Viewport.Height / 2);
            // nach einem Klick in „Bedienung“ (Neuaufbau) bleibt die Stelle
            Press(Find<Button>(w, "density-kompakt")); Settle(w);
            sec = Find<Control>(w, "settings-section-bedienung"); scroll = sec.GetVisualAncestors().OfType<ScrollViewer>().First();
            Assert.InRange(sec.TranslatePoint(new Point(0, 0), scroll)!.Value.Y, -1, scroll.Viewport.Height / 2);
            Press(Find<Button>(w, "density-normal")); Settle(w);
        }
        finally { w.Close(); Reset(); }
        // „Einfach“: hintere Abschnitte stehen hinter „Mehr anzeigen“ – die Sprungmarke öffnet sie und bringt den Abschnitt in Sicht
        w = Open("trendo", height: 760);
        try
        {
            w.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Einfach); w.Show("settings"); Settle(w);
            Assert.False(w.GetLogicalDescendants().OfType<Control>().First(c => c.Name == "settings-section-hintergrund").IsVisible, "erwartet: „Hintergrund“ steht in „Einfach“ hinter „Mehr anzeigen“");
            Press(Find<Button>(w, "settings-nav-hintergrund")); Settle(w);
            var sec = Find<Control>(w, "settings-section-hintergrund");
            Assert.True(sec.IsEffectivelyVisible, "Sprungmarke öffnet „Mehr anzeigen“ nicht");
            var scroll = sec.GetVisualAncestors().OfType<ScrollViewer>().First();
            Assert.InRange(sec.TranslatePoint(new Point(0, 0), scroll)!.Value.Y, -1, scroll.Viewport.Height / 2);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D11: gewählte Karte mit goldenem Rand statt Goldfläche, Schrift ≥ 4,5 : 1, Rand ≥ 3 : 1 – dunkel und hell; Bildschirmleser hört „gewählt“")]
    public void D11_Goldrand_statt_Goldflaeche()
    {
        foreach (var theme in new[] { "dunkel", "hell" })
        {
            var w = Open("trendo", theme);
            try
            {
                w.Show("settings"); Settle(w);
                foreach (var name in new[] { "theme-" + theme, "style-trendo", "size-100", "density-normal", "power-auto" })
                {
                    var b = Find<Button>(w, name);
                    Assert.True(b.Background is null or ISolidColorBrush { Color.A: < 40 }, $"{theme}/{name}: Goldfläche {(b.Background as ISolidColorBrush)?.Color}");
                    var edge = Assert.IsAssignableFrom<ISolidColorBrush>(b.BorderBrush).Color;
                    Assert.True(b.BorderThickness.Left >= 2, $"{theme}/{name}: Rand {b.BorderThickness.Left}");
                    var bg = Behind(b);
                    var (h, s, _) = Hsl(edge);
                    Assert.True(s > 0.3 && h is >= 30 and <= 60, $"{theme}/{name}: Rand nicht golden {Hex(edge)}");
                    Assert.True(A11y.Contrast(Hex(edge), Hex(bg)) >= 3, $"{theme}/{name}: Rand {Hex(edge)} auf {Hex(bg)} = {A11y.Contrast(Hex(edge), Hex(bg)):0.00}");
                    foreach (var t in b.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text is { Length: > 1 }))
                    {
                        var fg = ((ISolidColorBrush)t.Foreground!).Color;
                        Assert.True(A11y.Contrast(Hex(fg), Hex(bg)) >= 4.5, $"{theme}/{name}: „{t.Text}“ {Hex(fg)} auf {Hex(bg)} = {A11y.Contrast(Hex(fg), Hex(bg)):0.00}");
                    }
                    Assert.Contains("gewählt", AutomationProperties.GetName(b) ?? "", StringComparison.Ordinal);
                }
            }
            finally { w.Close(); }
        }
        Reset();
    }

    [AvaloniaFact(DisplayName = "T-0816c D11: Suche findet einzelne Einstellungen („Dichte“, „Symbole“) und springt zum Abschnitt")]
    public void D11_Suche_springt_zum_Abschnitt()
    {
        var w = Open("trendo", height: 760);
        try
        {
            w.Show("settings"); Settle(w);
            Assert.Single(w.SettingsSearch("Dichte")); // sonst springt Enter bewusst nicht (mehrere Seiten) – früh und verständlich melden
            var search = Find<TextBox>(w, "settings-search");
            search.Text = "Dichte";
            search.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter }); Settle(w);
            Assert.Equal("settings", w.CurrentView);
            var b = Find<Button>(w, "density-normal");
            var scroll = b.GetVisualAncestors().OfType<ScrollViewer>().First();
            var y = b.TranslatePoint(new Point(0, 0), scroll)!.Value.Y;
            Assert.InRange(y, 0, scroll.Viewport.Height - b.Bounds.Height);
            Assert.Contains(w.SettingsSearch("Symbole"), h => h.Key == "settings");
        }
        finally { w.Close(); Reset(); }
    }

    // ---------------- D12 ----------------

    [AvaloniaFact(DisplayName = "T-0816c D12 Windows: Start-Logo 24 px, Aufgabenansicht, Chevron im Infobereich, „Desktop anzeigen“ ganz rechts mit echter Funktion")]
    public void D12_Windows_Taskleiste()
    {
        var w = Open("windows");
        try
        {
            var start = Find<Button>(w, "os-toggle-start");
            var logo = start.GetVisualDescendants().OfType<Viewbox>().First(c => c.Name == "trendo-logo");
            Assert.InRange(logo.Bounds.Width, 23.5, 24.5);
            var tv = Find<Button>(w, "os-taskview");
            Assert.Equal("Aufgabenansicht", AutomationProperties.GetName(tv));
            var more = Find<Button>(w, "os-tray-more");
            Assert.Contains("Ausgeblendete Symbole", AutomationProperties.GetName(more) ?? "", StringComparison.Ordinal);
            Assert.Null(TryFind<Button>(w, "os-cloud")); // Online-Dienste stehen hinter dem Chevron
            Assert.Contains(Assert.IsType<MenuFlyout>(more.Flyout).Items.OfType<MenuItem>(), m => m.Name == "os-cloud" && (m.Header as string) == "Online-Dienste");
            var sliver = Find<Button>(w, "os-show-desktop"); // WCAG 2.5.8 (Ausnahme Abstand): 24-px-Kreis um die Mitte erreicht den Nachbarn nicht
            Assert.True(sliver.Width >= 24 || sliver.Margin.Left + sliver.Width / 2 >= 12, "Fläche „Desktop anzeigen“ zu klein und zu nah am Nachbarn (WCAG 2.5.8)");
            var bar = Find<Control>(w, "os-taskbar");
            var desk = Find<Button>(w, "os-show-desktop");
            var right = desk.TranslatePoint(new Point(desk.Bounds.Width, 0), bar)!.Value.X;
            Assert.InRange(bar.Bounds.Width - right, -0.5, 1.5); // ganz rechts am Rand
            Assert.Equal("Desktop anzeigen", AutomationProperties.GetName(desk));
            // echte Funktion: zwei Fenster – erster Klick minimiert alle, zweiter holt genau diese zurück
            w.Show("brief"); Settle(w); w.Show("projects"); Settle(w);
            var open = w.Windows.TaskOrder.Where(x => !x.Minimized).Select(x => x.Id).ToList();
            Assert.True(open.Count >= 2);
            var active = w.Windows.Active!.Id;
            Press(Find<Button>(w, "os-show-desktop")); Settle(w);
            Assert.All(w.Windows.TaskOrder, x => Assert.True(x.Minimized));
            Press(Find<Button>(w, "os-show-desktop")); Settle(w);
            Assert.All(open, id => Assert.False(w.Windows.Get(id)!.Minimized));
            Assert.Equal(active, w.Windows.Active!.Id);
            // Wird zwischendurch ein Fenster einzeln zurückgeholt, vergisst der nächste Klick die übrigen nicht
            Press(Find<Button>(w, "os-show-desktop")); Settle(w);
            w.Windows.Activate(active); Settle(w);
            Press(Find<Button>(w, "os-show-desktop")); Settle(w);
            Assert.All(w.Windows.TaskOrder, x => Assert.True(x.Minimized));
            Press(Find<Button>(w, "os-show-desktop")); Settle(w);
            Assert.All(open, id => Assert.False(w.Windows.Get(id)!.Minimized, "nicht zurückgeholt: " + id));
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D12 GNOME: Uhr mit Datum, Mitteilungen im Uhr-Menü, Einstellungen im Systemmenü – keine Glocke, kein Zahnrad in der Leiste")]
    public void D12_Gnome_Leiste()
    {
        var w = Open("linux");
        try
        {
            var clock = Find<TextBlock>(w, "os-clock");
            // Uhrtext kann kurz vor dem Ablesen gesetzt sein (Mitternacht/Monatswechsel): jetzt oder vor zwei Minuten muss passen
            var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
            bool Fits(DateTime d) => (clock.Text ?? "").Contains(d.Day.ToString(System.Globalization.CultureInfo.InvariantCulture) + ". " + d.ToString("MMM", de).TrimEnd('.'), StringComparison.Ordinal);
            Assert.True(Fits(DateTime.Now) || Fits(DateTime.Now.AddMinutes(-2)), "Uhr ohne Datum: " + clock.Text);
            Assert.Null(TryFind<Button>(w, "os-bell"));
            Assert.Null(TryFind<Button>(w, "os-settings"));
            Press(Find<Button>(w, "os-toggle-clock")); Settle(w);
            Assert.NotNull(TryFind<Control>(w, "os-notes"));
            w.ToggleOsWidgets(); Settle(w);
            Press(Find<Button>(w, "os-toggle-quick")); Settle(w);
            Press(Find<Button>(w, "os-q-settings")); Settle(w);
            Assert.Equal("settings", w.CurrentView);
        }
        finally { w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D12 Mac: „Zurück“ in der Titelzeile als schlichtes Symbol ohne Fläche – auch in „Einfach“ ohne angehängtes Wort, Name „Zurück“")]
    public void D12_Mac_Zurueck_schlicht()
    {
        var w = Open("mac");
        try
        {
            w.ProgramSetLevel(UserLevel.Einfach);
            w.Show("projects"); Settle(w); w.Show("brief"); Settle(w);
            var back = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "head-back" && b.IsEffectivelyVisible);
            Assert.Equal("Zurück", AutomationProperties.GetName(back));
            Assert.IsAssignableFrom<Shape>(back.Content);
            Assert.DoesNotContain(back.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text is { Length: > 0 });
            foreach (var cp in back.GetVisualDescendants().OfType<ContentPresenter>())
                Assert.True(cp.Background is null or ISolidColorBrush { Color.A: 0 }, $"graue Fläche {(cp.Background as ISolidColorBrush)?.Color}");
            // auch Fenster mit eigener Titelleiste (3D): Zurück als Chevron, ohne vorige Seite ohne grauen Kasten
            w.Show("3d"); Settle(w);
            var winBack = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "win-back-" + w.Windows.Active!.Id && b.IsEffectivelyVisible);
            Assert.IsAssignableFrom<Shape>(winBack.Content);
            Assert.Equal("Zurück", AutomationProperties.GetName(winBack));
            foreach (var cp in winBack.GetVisualDescendants().OfType<ContentPresenter>())
                Assert.True(cp.Background is null or ISolidColorBrush { Color.A: 0 }, $"win-back: graue Fläche {(cp.Background as ISolidColorBrush)?.Color}");
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); Reset(); }
    }

    [AvaloniaFact(DisplayName = "T-0816c D12: Not-Stopp in allen Stilen sichtbar und das einzige Zusatzsymbol (Mac/GNOME ohne Glocke, Windows ohne Wolke)")]
    public void D12_Not_Stopp_in_allen_Stilen()
    {
        foreach (var style in new[] { "trendo", "windows", "mac", "linux" })
        {
            var w = Open(style);
            try
            {
                var halt = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible && b.Name is "os-halt" or "nav-notstopp");
                Assert.True(halt is not null, $"{style}: Not-Stopp nicht sichtbar");
                Assert.True(halt!.Bounds.Width > 0 && halt.Bounds.Height > 0);
                var extras = new[] { "os-cloud", "os-settings" }.Concat(style is "mac" or "linux" ? ["os-bell"] : []).Where(n => TryFind<Button>(w, n) is not null).ToList();
                Assert.True(extras.Count == 0, $"{style}: Zusatzsymbole {string.Join(", ", extras)}");
            }
            finally { w.Close(); }
        }
        Reset();
    }
}
