using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Trendo.App;

/// <summary>D1/P3 (Vorgabe 13.11.2026 „nicht KI-generiert“): nachträglicher Ruhe-Durchgang über die sichtbare Oberfläche.
/// Farbverläufe auf Flächen werden zu einer ruhigen Einzelfarbe (Mittel der Verlaufsfarben, leicht entsättigt), Leucht-Effekte entfallen,
/// Kartenschatten verschwinden. Unangetastet bleiben: Bilder und Verläufe, die über einem Bild liegen (Lesbarkeit), Logo und Hintergrund,
/// eigene Zeichenflächen (3D, Wellenform, Platine, Karte – die zeichnen selbst) sowie Fensterrahmen (dürfen einen weichen Schatten haben).</summary>
public static class CalmLook
{
    static readonly string[] KeepNames = ["wall", "backdrop", "trendo-logo", "splash"];

    static bool OverImage(Control c) =>
        c.GetVisualParent() is Panel p && p.Children.Any(s => !ReferenceEquals(s, c) && (s is Image || s.GetVisualDescendants().OfType<Image>().Any()));

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<IBrush, object> _keep = new();
    /// <summary>Verlauf bewusst behalten (z. B. Symbole der Stile Windows/Mac/Linux, die wie das Original aussehen sollen).</summary>
    public static T Keep<T>(T brush) where T : IBrush { _keep.AddOrUpdate(brush, true); return brush; }

    public static IBrush Flatten(GradientBrush g)
    {
        if (_keep.TryGetValue(g, out _)) return g;
        var stops = g.GradientStops;
        if (stops.Count == 0) return Brushes.Transparent;
        double a = 0, r = 0, gr = 0, b = 0;
        foreach (var s in stops) { a += s.Color.A; r += s.Color.R; gr += s.Color.G; b += s.Color.B; }
        var n = stops.Count;
        var c = Color.FromArgb((byte)(a / n), (byte)(r / n), (byte)(gr / n), (byte)(b / n));
        var grey = c.R * 0.3 + c.G * 0.59 + c.B * 0.11;
        byte M(byte v) => (byte)Math.Clamp(grey + (v - grey) * 0.6, 0, 255);
        return new SolidColorBrush(Color.FromArgb(c.A, M(c.R), M(c.G), M(c.B)));
    }

    /// <summary>Einmal über einen Teilbaum gehen (ein Durchlauf, geschützte Teilbäume werden ganz übersprungen).</summary>
    public static void Apply(Visual root)
    {
        for (var x = root; x is not null; x = x.GetVisualParent())
            if (x is Control k && k.Name is { Length: > 0 } kn && KeepNames.Any(n => kn.StartsWith(n, StringComparison.Ordinal))) return;
        var stack = new Stack<Visual>(); stack.Push(root);
        while (stack.Count > 0)
        {
            var v = stack.Pop();
            if (v is Control c)
            {
                if (c.Name is { Length: > 0 } nm && KeepNames.Any(n => nm.StartsWith(n, StringComparison.Ordinal))) continue;
                Calm(c);
            }
            foreach (var ch in v.GetVisualChildren()) stack.Push(ch);
        }
    }

    static void Calm(Control c)
    {
        // nur Leuchten (Schatten ohne Versatz) entfernen – echte Schatten aus Entwürfen, Video-Titeln und Systemstilen bleiben
        if (c.Effect is DropShadowEffect { OffsetX: 0, OffsetY: 0 } && c is not TextBlock && c is not Avalonia.Controls.Shapes.Shape) c.Effect = null;
        switch (c)
        {
            case Border bd:
                if (bd.Background is GradientBrush bg && !OverImage(bd)) bd.Background = Flatten(bg);
                if (bd.BorderBrush is GradientBrush bb) bd.BorderBrush = Flatten(bb);
                if (bd.BoxShadow.Count > 0 && bd.GetType().Name != "DeskFrame" && !(bd.Background is { } kb && _keep.TryGetValue(kb, out _))) bd.BoxShadow = default; // Fensterrahmen behalten ihren weichen Schatten
                break;
            case Panel p when p.Background is GradientBrush pg && !OverImage(p):
                p.Background = Flatten(pg); break;
        }
        if (c is Avalonia.Controls.Primitives.TemplatedControl tc)
        {
            if (tc.Background is GradientBrush tb) tc.Background = Flatten(tb);
            if (tc.BorderBrush is GradientBrush tbb) tc.BorderBrush = Flatten(tbb);
            if (tc.Foreground is GradientBrush tf) tc.Foreground = Flatten(tf);
        }
        if (c is TextBlock tx && tx.Foreground is GradientBrush txf) tx.Foreground = Flatten(txf);
        ReadableOnGold(c);
    }

    // ---------- T-0816 (D2): helle Schrift auf Gold wird dunkel (WCAG 2.2 AA, gemessen) ----------
    /// <summary>Eigene Schrift bzw. Füllung der Elemente, die das Netz auf Gold dunkel gesetzt hat (schwach gehalten, für den Rückweg).</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, IBrush> _ownInk = new();
    static readonly IBrush DarkOnGold = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(Trendo.Core.Sys.A11y.OnAccentDark));

    /// <summary>Text oder Symbol auf einer goldenen (bzw. der gewählten Akzent-) Fläche: liegt der Kontrast unter 4,5 : 1 und ist die Schrift hell,
    /// bekommt sie die dunkle Schrift. Andere Flächen (Rot beim Not-Stopp, Grün, Bilder) bleiben unangetastet.</summary>
    public static void ReadableOnGold(Control c)
    {
        if (!GoldNet) return;
        if (c is Avalonia.Controls.Primitives.TemplatedControl tc) { GoldButton(tc); QuietGoldInk(tc); return; }
        // T-0816b2 (H1): Text in einem Knopf mit ruhigem Gold richtet sich nach der sichtbaren Mischfläche, nicht nach dem vollen Gold
        if (c.GetVisualAncestors().OfType<Avalonia.Controls.Primitives.TemplatedControl>().FirstOrDefault() is { Background: ISolidColorBrush qb } quiet && qb.Color.A / 255.0 * qb.Opacity is > 0.02 and < 0.9) { QuietGoldInk(quiet); return; }
        var fg = c switch { TextBlock t => t.Foreground, Avalonia.Controls.Shapes.Path p => p.Fill, _ => null };
        if (fg is not ISolidColorBrush { Color: var f } || f.A < 128 || GoldLike(f)) return;
        if (SurfaceBehind(c) is not { } bg || bg.A < 230 || !GoldLike(bg)) return;
        var bgHex = Hex(bg);
        if (Trendo.Core.Sys.A11y.Contrast(Hex(f), bgHex) >= 4.5 || Trendo.Core.Sys.A11y.TextOn(bgHex) != Trendo.Core.Sys.A11y.OnAccentDark) return;
        _ownInk.AddOrUpdate(c, fg); // Rückweg: wird die Fläche wieder dunkel, bekommt das Element seine eigene Schrift zurück
        if (c is TextBlock tb) tb.Foreground = DarkOnGold; else if (c is Avalonia.Controls.Shapes.Path path) path.Fill = DarkOnGold;
        Note(c, Hex(f), bgHex);
    }

    /// <summary>Gegenprüfung B2: das Netz ist nur Absicherung. Jede Stelle, an der es eingreifen muss, wird gezählt – Tests verlangen auf den Kernseiten 0
    /// (dort stimmt die Schrift schon in der Quelle). Abschaltbar, um die Quelle allein zu prüfen.</summary>
    public static bool GoldNet { get; set; } = true;
    /// <summary>Nachprüfung N3: die Liste der Eingriffe wird nur gesammelt, wenn ein Test das einschaltet – im Betrieb wächst sie nicht.
    /// Der Zähler <see cref="GoldFixCount"/> läuft immer (eine Zahl, kein Speicherwachstum).</summary>
    public static bool RecordGoldFixes { get; set; }
    static readonly List<string> _goldFixes = [];
    static int _goldFixCount;
    /// <summary>Eingriffe seit dem letzten <see cref="ResetGoldFixes"/> (Element, Schrift, Fläche) – nur bei <see cref="RecordGoldFixes"/>.</summary>
    public static IReadOnlyList<string> GoldFixes { get { lock (_goldFixes) return [.. _goldFixes]; } }
    /// <summary>Anzahl der Eingriffe seit dem letzten <see cref="ResetGoldFixes"/>.</summary>
    public static int GoldFixCount => Volatile.Read(ref _goldFixCount);
    public static void ResetGoldFixes() { lock (_goldFixes) _goldFixes.Clear(); Interlocked.Exchange(ref _goldFixCount, 0); }
    static void Note(Control c, string fg, string bg)
    {
        Interlocked.Increment(ref _goldFixCount);
        if (!RecordGoldFixes) return;
        var what = c switch { TextBlock t => "„" + t.Text + "“", _ => c.Name is { Length: > 0 } n ? n : c.GetType().Name };
        var owner = c.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 })?.Name;
        lock (_goldFixes) _goldFixes.Add($"{what} in {owner}: {fg} auf {bg}");
    }

    static bool _classHooks;
    /// <summary>Gegenprüfung B2: wird eine Fläche nachträglich golden (Auswahl, Akzentwechsel ohne Seitenwechsel), prüft das Netz sofort den Knopf bzw.
    /// die Texte und Symbole darin – nicht erst beim nächsten Seitenwechsel.</summary>
    public static void HookSurfaceChanges()
    {
        if (_classHooks) return;
        _classHooks = true;
        Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty.Changed.AddClassHandler<Avalonia.Controls.Primitives.TemplatedControl>((tc, _) =>
        {
            if (tc is Button gb) AccentStates(gb); // Gestaltung, kein Netz: gilt auch bei abgeschaltetem Netz
            if (tc.IsAttachedToVisualTree()) QuietGoldInk(tc); // T-0816b2 (H1): ruhiges Gold (halbdurchsichtig) bekommt sofort lesbare Schrift
            if (!tc.IsAttachedToVisualTree()) return;
            if (!IsGoldSurface(tc.Background)) { RestoreInk(tc); return; } // erst prüfen, dann den Teilbaum laufen (KANN der Nachprüfung)
            if (!GoldNet) return;
            GoldButton(tc);
            foreach (var d in tc.GetVisualDescendants().OfType<Control>().Where(x => x is TextBlock or Avalonia.Controls.Shapes.Path).Take(40)) ReadableOnGold(d);
        });
        Border.BackgroundProperty.Changed.AddClassHandler<Border>((bd, _) =>
        {
            if (!bd.IsAttachedToVisualTree()) return;
            if (!IsGoldSurface(bd.Background)) { RestoreInk(bd); return; } // Nachprüfung N4: Rückweg auch für Rahmen (Auswahl aufgehoben)
            if (!GoldNet) return;
            foreach (var d in bd.GetVisualDescendants().OfType<Control>().Where(x => x is TextBlock or Avalonia.Controls.Shapes.Path).Take(40)) ReadableOnGold(d);
        });
    }

    static bool IsGoldSurface(IBrush? b) => b is ISolidColorBrush { Color: var c } s && c.A * s.Opacity >= 230 && GoldLike(c); // T-0816b2 (H1): Deckkraft des Pinsels zählt mit

    /// <summary>Texte und Symbole, die das Netz auf Gold dunkel gesetzt hat, unter einer Fläche, die nicht mehr golden ist: eigene Schrift zurück –
    /// sonst stünde dunkle Schrift auf dunklem Grund. Läuft nur über die gemerkten Elemente (im Betrieb meist keine), nicht über den ganzen Teilbaum.</summary>
    static void RestoreInk(Visual surface)
    {
        List<(Control C, IBrush Own)>? back = null;
        foreach (var (c, own) in _ownInk)
        {
            var ink = c switch { TextBlock t => t.Foreground, Avalonia.Controls.Shapes.Path p => p.Fill, _ => null };
            if (!ReferenceEquals(ink, DarkOnGold) || !surface.IsVisualAncestorOf(c)) continue;
            if (SurfaceBehind(c) is { } bg && bg.A >= 230 && GoldLike(bg)) continue; // eine andere goldene Fläche liegt noch dahinter
            (back ??= []).Add((c, own));
        }
        if (back is null) return;
        foreach (var (c, own) in back)
        {
            if (c is TextBlock t) t.Foreground = own; else if (c is Avalonia.Controls.Shapes.Path p) p.Fill = own;
            _ownInk.Remove(c);
        }
    }

    static readonly string[] StateKeys = ["ButtonBackgroundPointerOver", "ButtonForegroundPointerOver", "ButtonBorderBrushPointerOver", "ButtonBackgroundPressed",
        "ButtonForegroundPressed", "ButtonBorderBrushPressed", "ButtonBackgroundDisabled", "ButtonForegroundDisabled", "ButtonBorderBrushDisabled"];
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, object> _statesSet = new();

    /// <summary>Gegenprüfung B2 (Zustände): Knöpfe auf der Akzentfläche (Gold oder gewählter Akzent) behalten beim Darüberfahren, Drücken und im
    /// deaktivierten Zustand ihre Fläche – sonst setzt die Fluent-Vorlage eine eigene helle Fläche mit heller Schrift ein. Darüber: etwas heller,
    /// gedrückt: leicht heller, Schrift gemessen (<see cref="Trendo.Core.Sys.A11y.TextOn"/>); deaktiviert: Fläche bleibt, Schrift blasser.
    /// Verliert der Knopf die Akzentfläche, gelten wieder die Werte der Vorlage.</summary>
    public static void AccentStates(Button b)
    {
        if (b.Background is not ISolidColorBrush { Color: var c } abr || c.A * abr.Opacity < 230 || !GoldLike(c))
        {
            if (_statesSet.TryGetValue(b, out _)) { foreach (var k in StateKeys) b.Resources.Remove(k); _statesSet.Remove(b); }
            return;
        }
        static Color Mix(Color a, Color t, double f) => Color.FromRgb((byte)(a.R + (t.R - a.R) * f), (byte)(a.G + (t.G - a.G) * f), (byte)(a.B + (t.B - a.B) * f));
        var fgHex = Trendo.Core.Sys.A11y.TextOn(Hex(c));
        var fg = Color.Parse(fgHex);
        var toward = fgHex == "#FFFFFF" ? Colors.Black : Colors.White; // vom Text weg: so steigt der Kontrast im Zustand, statt zu sinken
        IBrush B(Color x) => new Avalonia.Media.Immutable.ImmutableSolidColorBrush(x);
        b.Resources["ButtonBackgroundPointerOver"] = B(Mix(c, toward, 0.12));
        b.Resources["ButtonBackgroundPressed"] = B(Mix(c, toward, 0.05));
        b.Resources["ButtonBackgroundDisabled"] = B(c);
        b.Resources["ButtonForegroundPointerOver"] = B(fg);
        b.Resources["ButtonForegroundPressed"] = B(fg);
        b.Resources["ButtonForegroundDisabled"] = B(Color.FromArgb(0xB8, fg.R, fg.G, fg.B));
        foreach (var k in new[] { "ButtonBorderBrushPointerOver", "ButtonBorderBrushPressed", "ButtonBorderBrushDisabled" }) b.Resources[k] = Brushes.Transparent;
        _statesSet.AddOrUpdate(b, true);
    }

    /// <summary>T-0816b2 (H1): Knopf mit ruhigem Gold (halbdurchsichtige Goldfläche, z. B. gewählter Reiter): gemessen wird die sichtbare Mischfläche
    /// (Gold über dem Grund dahinter). Liegt die Schrift darauf unter 4,5 : 1, bekommt sie die stärkere Farbe – auf dunklem Grund hell, auf hellem dunkel.
    /// Gilt für den Knopf selbst und für Texte darin mit eigener Schriftfarbe. Dunkle Schrift bleibt der vollen Goldfläche vorbehalten.</summary>
    public static void QuietGoldInk(Avalonia.Controls.Primitives.TemplatedControl tc)
    {
        if (tc.Background is not ISolidColorBrush { Color: var c } sb) return;
        var alpha = c.A / 255.0 * sb.Opacity;
        if (alpha <= 0.02 || alpha >= 0.9 || !GoldLike(Color.FromRgb(c.R, c.G, c.B))) return;
        Color under = MainWindow.ThemeIsLight ? Colors.White : Color.Parse("#FF1E1E1E");
        foreach (var a in tc.GetVisualAncestors().OfType<Control>().Take(12))
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is ISolidColorBrush { Color: var u } ub && u.A / 255.0 * ub.Opacity >= 0.9) { under = u; break; }
            if (b is not null and not ISolidColorBrush) break;
        }
        var mix = Color.FromRgb((byte)(under.R + (c.R - under.R) * alpha), (byte)(under.G + (c.G - under.G) * alpha), (byte)(under.B + (c.B - under.B) * alpha));
        var mixHex = Hex(mix);
        IBrush? Better(IBrush? fg)
        {
            if (fg is not ISolidColorBrush { Color: var f } || Trendo.Core.Sys.A11y.Contrast(Hex(f), mixHex) >= 4.5) return null;
            var light = Trendo.Core.Sys.A11y.Contrast("#F2F2F2", mixHex); var dark = Trendo.Core.Sys.A11y.Contrast("#1B1B1B", mixHex);
            return new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(light >= dark ? "#FFF2F2F2" : "#FF1B1B1B"));
        }
        if (Better(tc.Foreground) is { } nf) tc.Foreground = nf;
        foreach (var t in tc.GetVisualDescendants().OfType<TextBlock>().Take(20))
            if (t.IsSet(TextBlock.ForegroundProperty) && Better(t.Foreground) is { } tf) t.Foreground = tf;
    }

    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Avalonia.Controls.Primitives.TemplatedControl, IBrush> _ownFg = new();

    /// <summary>Knopf mit goldener Fläche und eigener (geerbter) heller Schrift: Schrift dunkel. Wechselt die Fläche später (Auswahl aufgehoben),
    /// bekommt der Knopf seine vorige Schrift zurück – sonst stünde dunkle Schrift auf dunklem Grund.</summary>
    static void GoldButton(Avalonia.Controls.Primitives.TemplatedControl tc)
    {
        if (_ownFg.TryGetValue(tc, out _)) return; // schon beobachtet
        if (tc.Background is not ISolidColorBrush { Color: var bg } gbr || bg.A * gbr.Opacity < 230 || !GoldLike(bg)) return;
        if (tc.Foreground is not ISolidColorBrush { Color: var f } || Trendo.Core.Sys.A11y.Contrast(Hex(f), Hex(bg)) >= 4.5 || Trendo.Core.Sys.A11y.TextOn(Hex(bg)) != Trendo.Core.Sys.A11y.OnAccentDark) return;
        _ownFg.AddOrUpdate(tc, tc.Foreground);
        tc.Foreground = DarkOnGold;
        Note(tc, Hex(f), Hex(bg));
        tc.PropertyChanged += (_, e) =>
        {
            if (e.Property != Avalonia.Controls.Primitives.TemplatedControl.BackgroundProperty || !_ownFg.TryGetValue(tc, out var own)) return;
            var gold = tc.Background is ISolidColorBrush { Color: var nb } nbr && nb.A * nbr.Opacity >= 230 && GoldLike(nb);
            if (!gold && ReferenceEquals(tc.Foreground, DarkOnGold)) tc.Foreground = own;
            else if (gold && own is ISolidColorBrush { Color: var of } && Trendo.Core.Sys.A11y.Contrast(Hex(of), Hex(((ISolidColorBrush)tc.Background!).Color)) < 4.5) tc.Foreground = DarkOnGold;
        };
    }

    /// <summary>Nächste deckende Fläche hinter einem Element (Rahmen, Panel, Knopf-Inhalt); null bei Bild oder Verlauf.</summary>
    static Color? SurfaceBehind(Control c)
    {
        foreach (var a in c.GetVisualAncestors().OfType<Control>().Take(8))
        {
            IBrush? b = a switch
            {
                Border x => x.Background, Panel p => p.Background, Avalonia.Controls.Presenters.ContentPresenter cp => cp.Background,
                Avalonia.Controls.Primitives.TemplatedControl tc => tc.Background, _ => null,
            };
            if (b is ISolidColorBrush s && s.Color.A * s.Opacity > 0) return Color.FromArgb((byte)Math.Round(s.Color.A * s.Opacity), s.Color.R, s.Color.G, s.Color.B); // T-0816b2 (H1): Deckkraft zählt mit
            if (b is not null and not ISolidColorBrush) return null;
            if (a is Image) return null;
        }
        return null;
    }

    /// <summary>Gold, Bernstein und die eingestellte Akzentfarbe (Farbton 30–60°, deutlich gesättigt) – nicht Rot, Grün oder Blau der Statusfarben.</summary>
    static bool GoldLike(Color c)
    {
        if (MainWindow.AccentColorNow is { A: > 0 } acc && Math.Abs(acc.R - c.R) + Math.Abs(acc.G - c.G) + Math.Abs(acc.B - c.B) < 24) return true;
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        if (max < 0.45 || max - min < 0.3 * max || max != r) return false;
        var hue = 60 * ((g - b) / (max - min));
        return hue is >= 30 and <= 60;
    }

    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
}
