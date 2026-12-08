using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core.Entwickeln.Geraete;

namespace Trendo.App;

/// <summary>T-0825b: ein Bildschirm in echter Größe (dp) mit denselben Maßen wie MainActivity.kt. Ohne Lauf ist er die Baufläche (wählen, ziehen), mit Lauf ist die App bedienbar.</summary>
public sealed class GeraetSchirm : UserControl
{
    public static readonly (string Id, string Geraet, string Name, int W, int H)[] Groessen =
    [
        ("klein", "handy", "Kleines Handy, 360 × 640", 360, 640), ("gross", "handy", "Großes Handy, 412 × 915", 412, 915), ("quer", "handy", "Handy quer, 915 × 412", 915, 412), ("klapp", "handy", "Klapphandy offen, 673 × 841", 673, 841), ("tablet", "handy", "Tablet, 800 × 1280", 800, 1280),
        ("tv", "tv", "Fernseher, 960 × 540", 960, 540), ("rund", "uhr", "Runde Uhr, 192 × 192", 192, 192), ("rundgross", "uhr", "Große runde Uhr, 227 × 227", 227, 227), ("eckig", "uhr", "Eckige Uhr, 180 × 216", 180, 216),
    ];

    readonly AppPlan _p; readonly AppLauf _l; readonly bool _spielt, _tv, _uhr, _rund; readonly AppFarben _f; readonly double _schrift; readonly int _w, _h;
    readonly List<Action> _frisch = []; readonly List<Func<List<List<Control>>>> _wege = []; readonly Dictionary<string, Border> _teile = [];
    readonly ScrollViewer _rollen = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden }; readonly Canvas _nummern = new() { IsHitTestVisible = false };
    string _gezeigt, _zieht = ""; Point _von; DispatcherTimer? _takt; DateTime _zuletzt = DateTime.UtcNow, _bildSeit = DateTime.UtcNow; int _bild; bool _bildPause, _selbst;

    /// <summary>Baufläche: ein Teil wurde gewählt.</summary>
    public Action<string>? Gewaehlt { get; init; }
    /// <summary>Baufläche: ein Teil soll an eine andere Stelle (Kennung, Schritte).</summary>
    public Action<string, int>? Verschoben { get; init; }
    public Action<string>? Loeschen { get; init; }
    /// <summary>Ausprobieren: nach jeder Änderung, mit den Wirkungen der App (Meldung, Vibrieren, Internetseite, Ende).</summary>
    public Action<IReadOnlyList<string>>? Geschehen { get; set; }
    public string Wahl { get; }
    public bool Fokusweg { get; }
    public double Faktor { get; private set; } = 1;

    static ImmutableSolidColorBrush B(string hex) => new(Color.Parse(hex));
    static readonly FuncControlTemplate<Button> Nackt = new((b, _) => new ContentPresenter { Name = "PART_ContentPresenter", [~ContentPresenter.ContentProperty] = b[~ContentControl.ContentProperty] });

    /// <param name="lauf">Laufende App oder null für die Baufläche.</param>
    public GeraetSchirm(AppPlan plan, AppLauf? lauf, string seite, string groesse, bool dunkel, double schrift, string wahl = "", bool fokusweg = false)
    {
        var g = Groessen.FirstOrDefault(x => x.Id == groesse && x.Geraet == plan.Geraet); if (g.Id is null) g = Groessen.First(x => x.Geraet == plan.Geraet);
        (_p, _spielt, _tv, _uhr, _rund, _w, _h, _schrift) = (plan, lauf is not null, plan.Geraet == "tv", plan.Geraet == "uhr", g.Id.StartsWith("rund", StringComparison.Ordinal), g.W, g.H, schrift); Wahl = wahl; Fokusweg = fokusweg;
        _l = lauf ?? new AppLauf(plan); _f = AppFarben.Fuer(plan, dunkel); _gezeigt = _spielt ? _l.Seite : seite; dunkel |= plan.Geraet != "handy";
        var schirm = new Border { Width = _w, Height = _h, Background = B(_f.Grund), ClipToBounds = true, CornerRadius = new CornerRadius(_rund ? _w / 2.0 : _tv ? 4 : _uhr ? 28 : 22), Child = new Panel { Children = { _rollen, _nummern } } };
        if (_rund) schirm.Clip = new EllipseGeometry(new Rect(0, 0, _w, _h));
        var gehaeuse = new Border { Background = B("#050505"), BorderBrush = B("#4a453d"), BorderThickness = new Thickness(1), Padding = new Thickness(_tv ? 10 : _uhr ? 12 : 9), CornerRadius = new CornerRadius(_rund ? _w : _tv ? 10 : _uhr ? 40 : 30), Child = schirm, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var gross = new LayoutTransformControl { Child = new ThemeVariantScope { RequestedThemeVariant = dunkel ? ThemeVariant.Dark : ThemeVariant.Light, Child = gehaeuse }, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Content = new ScrollViewer { Content = gross, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        // Nie kleiner als drei Viertel: darunter wäre die Schrift nicht mehr lesbar, dann wird gerollt.
        SizeChanged += (_, e) => { var m = _uhr ? 28 : 24; Faktor = Math.Clamp(Math.Min(e.NewSize.Width / (_w + m), e.NewSize.Height / (_h + m)), 0.75, _uhr ? 2 : 1.25); gross.LayoutTransform = new ScaleTransform(Faktor, Faktor); };
        Focusable = !_spielt; FocusAdorner = null; AutomationProperties.SetName(this, (_spielt ? "App zum Ausprobieren, " : "Baufläche. Pfeiltasten wählen ein Teil, Alt und Pfeiltasten verschieben es. ") + g.Name);
        if (Fokusweg) _rollen.ScrollChanged += (_, _) => Nummern();
        if (!_spielt) { GotFocus += (_, _) => Markieren(); LostFocus += (_, _) => Markieren(); }
        AddHandler(KeyDownEvent, TasteUnten, RoutingStrategies.Tunnel); Bauen();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e); if (!_spielt && !_p.Seiten.Any(s => s.Teile.Any(t => t.Art == "diashow"))) return;
        _zuletzt = DateTime.UtcNow; _takt = new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, (_, _) => Takt()); _takt.Start();
    }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); _takt?.Stop(); _takt = null; }
    void Takt()
    {
        var n = DateTime.UtcNow; if (_spielt && _l.Timer) { var s = (long)(n - _zuletzt).TotalSeconds; if (s > 0) { _zuletzt = _zuletzt.AddSeconds(s); Sekunden(s); } } else _zuletzt = n;
        if (_p.SeiteOf(_gezeigt)?.Teile.FirstOrDefault(t => t.Art == "diashow") is { } d && !_bildPause && (n - _bildSeit).TotalSeconds >= d.Zahl) { _bild++; _bildSeit = n; Auffrischen(); }
    }
    /// <summary>Lässt Sekunden vergehen (Uhr der App; Tests rufen es direkt).</summary>
    public void Sekunden(long s) { _l.Takt(s); Nachher(); }
    public void Zurueck() { _l.Zurueck(); Nachher(); }

    // ---------------- Aufbau ----------------

    void Auffrischen() { _selbst = true; try { foreach (var f in _frisch.ToList()) f(); } finally { _selbst = false; } }
    void Nachher()
    {
        if (_gezeigt != _l.Seite) { _gezeigt = _l.Seite; Bauen(); if (_tv) ErsterFokus(); } else Auffrischen();
        var w = _l.Wirkung.ToList(); _l.Wirkung.Clear(); Geschehen?.Invoke(w); if (Fokusweg) LayoutUpdated += EinmalNummern;
    }
    public void ErsterFokus() => UiThread.Post(() => Wege().FirstOrDefault()?.FirstOrDefault()?.Focus(NavigationMethod.Directional));

    void Bauen()
    {
        _frisch.Clear(); _wege.Clear(); _teile.Clear(); _bildSeit = DateTime.UtcNow; var s = _p.SeiteOf(_gezeigt) ?? _p.Seiten[0]; var voll = s.Teile.Count == 1 && s.Teile[0].Art == "diashow";
        var sp = new StackPanel { Spacing = voll ? 0 : _uhr ? 6 : 12 };
        foreach (var r in AppFokus.Reihen(s))
        {
            if (r.Count == 1) { sp.Children.Add(Rahmen(r[0], Teil(r[0], voll))); continue; }
            var vorher = _wege.Count; var z = new Grid { ColumnSpacing = 8 };
            foreach (var t in r) { z.ColumnDefinitions.Add(new(1, GridUnitType.Star)); var c = Rahmen(t, Teil(t, false)); c.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(c, z.Children.Count); z.Children.Add(c); }
            var ziele = _wege.Skip(vorher).SelectMany(f => f()).SelectMany(x => x).ToList(); _wege.RemoveRange(vorher, _wege.Count - vorher); if (ziele.Count > 0) _wege.Add(() => [ziele]); sp.Children.Add(z);
        }
        var (seitlich, oben) = voll ? (0, 0) : _tv ? (48, 27) : _rund ? (_w * 12 / 100, _w * 20 / 100) : _uhr ? (8, 16) : (Math.Max(16, (_w - 640) / 2), 16);
        _rollen.Content = new Border { Padding = new Thickness(seitlich, oben), Child = sp }; _rollen.Offset = default; Auffrischen(); if (!_spielt) Markieren(); if (Fokusweg) LayoutUpdated += EinmalNummern;
    }
    void EinmalNummern(object? s, EventArgs e) { LayoutUpdated -= EinmalNummern; Nummern(); }

    /// <summary>Auf der Baufläche liegt um jedes Teil ein Rahmen zum Wählen und Ziehen.</summary>
    Control Rahmen(AppTeil t, Control c)
    {
        if (_spielt) return c; c.IsHitTestVisible = false;
        var b = new Border { Name = "teil-" + t.Id, Child = c, Background = Brushes.Transparent, BorderThickness = new Thickness(2), Margin = new Thickness(-2), CornerRadius = new CornerRadius(6), Cursor = new Cursor(StandardCursorType.Hand) }; _teile[t.Id] = b; AutomationProperties.SetName(b, t.Kurz);
        b.PointerPressed += (_, e) => { if (!e.GetCurrentPoint(b).Properties.IsLeftButtonPressed) return; _zieht = t.Id; _von = e.GetPosition(_rollen); e.Handled = true; };
        b.PointerReleased += (_, e) =>
        {
            if (_zieht != t.Id) return; _zieht = ""; var y = e.GetPosition(_rollen); e.Handled = true; if (Math.Abs(y.Y - _von.Y) < 12) { Gewaehlt?.Invoke(t.Id); return; }
            var l = _p.SeiteOf(_gezeigt)!.Teile; var alt = l.FindIndex(x => x.Id == t.Id);
            var neu = l.Where(x => x.Id != t.Id).Count(x => _teile[x.Id].TranslatePoint(new Point(0, _teile[x.Id].Bounds.Height / 2), _rollen) is { } m && m.Y < y.Y); Verschoben?.Invoke(t.Id, neu - alt);
        };
        return b;
    }
    void Markieren()
    {
        foreach (var (id, b) in _teile) { b.BorderBrush = id == Wahl ? B(AppFarben.Kontrast("#d9a441", _f.Grund) >= 3 ? "#d9a441" : "#8a5a1c") : Brushes.Transparent; b.BorderThickness = new Thickness(id == Wahl && IsFocused ? 3 : 2); }
    }

    TextBlock Schrift(double sp, string farbe, bool fett = false) => new() { FontSize = sp * (_tv ? 1.5 : 1) * _schrift, Foreground = B(farbe), FontWeight = fett ? FontWeight.Bold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, TextAlignment = _uhr ? TextAlignment.Center : TextAlignment.Left, VerticalAlignment = VerticalAlignment.Center };
    TextBlock Mit(AppTeil t, TextBlock b) { _frisch.Add(() => { var x = _l.Fuelle(t.Text); b.Text = !_spielt && x.Trim() == "" ? t.Text : x; }); return b; }
    double Ecke => _uhr ? 24 : 12;

    /// <summary>Fläche, die man wählen kann: sichtbarer Rand, beim Fokus 4 dp in Schriftfarbe.</summary>
    Control Flaeche(string name, string sagt, Control inhalt, string grund, string? rand, double hoehe, Action? tun, Thickness innen)
    {
        var f = new Border { Background = B(grund), BorderBrush = rand is null ? null : B(rand), BorderThickness = new Thickness(rand is null ? 0 : 1), CornerRadius = new CornerRadius(Ecke), MinHeight = hoehe, Padding = innen, Child = inhalt };
        var ring = new Border { BorderThickness = new Thickness(4), CornerRadius = new CornerRadius(Ecke), IsHitTestVisible = false }; var p = new Panel { Children = { f, ring } };
        if (!_spielt) return p;
        var b = new Button { Name = name, Content = p, Template = Nackt, FocusAdorner = null, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = default, MinHeight = 0, Focusable = tun is not null || _tv };
        if (sagt != "") AutomationProperties.SetName(b, sagt);
        b.GotFocus += (_, e) => ring.BorderBrush = _tv || e.NavigationMethod != NavigationMethod.Pointer ? B(_f.Text) : null; b.LostFocus += (_, _) => ring.BorderBrush = null; if (tun is not null) b.Click += (_, _) => { tun(); Nachher(); };
        return b;
    }
    void Weg(Control c) => _wege.Add(() => [[c]]);

    Control Teil(AppTeil t, bool voll)
    {
        switch (t.Art)
        {
            case "titel": return Mit(t, Schrift(_uhr ? 16 : 26, _f.Text, true));
            case "text": return Mit(t, Schrift(_uhr ? 14 : 16, _f.Leise));
            case "gross": { var g = Mit(t, Schrift(_uhr ? 40 : 48, _f.Text)); g.FontWeight = FontWeight.Medium; return g; }
            case "knopf":
            {
                var x = Mit(t, Schrift(_uhr ? 15 : 16, t.Haupt ? _f.AufAkzent : _f.Text)); x.TextAlignment = TextAlignment.Center;
                var c = Flaeche("app-" + t.Id, "", x, t.Haupt ? _f.Akzent : _f.Flaeche, t.Haupt ? null : _f.Rand, _tv ? 56 : 48, () => _l.Tippen(t.Id), new Thickness(12, 8)); _frisch.Add(() => AutomationProperties.SetName(c, _l.Fuelle(t.Text))); Weg(c); return c;
            }
            case "eingabe" or "zahlfeld": return Feld(t);
            case "schalter":
            {
                var punkt = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), VerticalAlignment = VerticalAlignment.Center };
                var bahn = new Border { Width = 46, Height = 26, CornerRadius = new CornerRadius(13), BorderThickness = new Thickness(2), BorderBrush = B(_f.Rand), Padding = new Thickness(2, 0), Child = punkt, VerticalAlignment = VerticalAlignment.Center };
                var x = Mit(t, Schrift(16, _f.Text)); x.TextAlignment = TextAlignment.Left; var z = new DockPanel(); DockPanel.SetDock(bahn, Avalonia.Controls.Dock.Right); z.Children.Add(bahn); z.Children.Add(x);
                var c = Flaeche("app-" + t.Id, "", z, _f.Grund, null, 48, () => _l.Eingabe(t.Ziel, _l.Werte[t.Ziel] == "ja" ? "nein" : "ja"), new Thickness(8, 4));
                _frisch.Add(() => { var an = _l.Werte[t.Ziel] == "ja"; bahn.Background = B(an ? _f.Akzent : _f.Flaeche); punkt.Background = B(an ? _f.AufAkzent : _f.Rand); punkt.HorizontalAlignment = an ? HorizontalAlignment.Right : HorizontalAlignment.Left; AutomationProperties.SetName(c, _l.Fuelle(t.Text) + (an ? ", an" : ", aus")); });
                Weg(c); return c;
            }
            case "fortschritt":
            {
                var g = new Grid { ColumnDefinitions = new("0*,1*"), Children = { new Border { Background = B(_f.Akzent), CornerRadius = new CornerRadius(6) } } };
                _frisch.Add(() => { var n = Math.Clamp((AppLauf.Zahl(_l.Werte[t.Ziel]) ?? 0) / 100, 0, t.Zahl); g.ColumnDefinitions[0].Width = new(n, GridUnitType.Star); g.ColumnDefinitions[1].Width = new(t.Zahl - n, GridUnitType.Star); });
                return new StackPanel { Spacing = 4, Children = { Mit(t, Schrift(14, _f.Leise)), new Border { Height = 12, CornerRadius = new CornerRadius(6), Background = B(_f.Flaeche), BorderBrush = B(_f.Rand), BorderThickness = new Thickness(1), Child = g } } };
            }
            case "liste": return Liste(t);
            case "bild": { var i = new Image { Source = Foto(_p.BildOf(t.Ziel)!), Stretch = Stretch.Uniform }; AutomationProperties.SetName(i, t.Text); return i; }
            default:
            {
                var i = new Image { Stretch = Stretch.Uniform }; if (voll) i.Height = _h; _frisch.Add(() => { var q = _p.Bilder[_bild % _p.Bilder.Count]; i.Source = Foto(q); AutomationProperties.SetName(i, q.Name); });
                var c = Flaeche("app-" + t.Id, "Diashow, anhalten oder weiter", i, "#000000", null, 48, () => { _bildPause = !_bildPause; _bildSeit = DateTime.UtcNow; _l.Wirkung.Add("meldung:" + (_bildPause ? "Diashow angehalten" : "Diashow läuft")); }, default); Weg(c); return c;
            }
        }
    }
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<AppBild, Bitmap> Fotos = [];
    static Bitmap Foto(AppBild b) { if (Fotos.TryGetValue(b, out var q)) return q; q = Bitmap.DecodeToWidth(new MemoryStream(b.Bytes()!), 960); Fotos.AddOrUpdate(b, q); return q; }

    Control Feld(AppTeil t)
    {
        var f = new TextBox { Name = "app-" + t.Id, FontSize = 16 * (_tv ? 1.5 : 1) * _schrift, MinHeight = 48, MaxLength = t.Art == "zahlfeld" ? 13 : 500, CornerRadius = new CornerRadius(Ecke), Padding = new Thickness(12, 10), TextWrapping = TextWrapping.Wrap, Focusable = _spielt, Foreground = B(_f.Text), Background = B(_f.Flaeche), BorderBrush = B(_f.Rand), CaretBrush = B(_f.Text) };
        foreach (var (k, w) in new[] { ("TextControlBackgroundFocused", _f.Flaeche), ("TextControlBackgroundPointerOver", _f.Flaeche), ("TextControlForegroundFocused", _f.Text), ("TextControlForegroundPointerOver", _f.Text), ("TextControlBorderBrushFocused", _f.Text), ("TextControlBorderBrushPointerOver", _f.Text) }) f.Resources[k] = B(w);
        f.TextChanged += (_, _) => { if (!_spielt || _selbst || _l.Werte[t.Ziel] == (f.Text ?? "")) return; _l.Eingabe(t.Ziel, f.Text ?? ""); Nachher(); };
        _frisch.Add(() => { var w = _l.Werte[t.Ziel]; if ((f.Text ?? "") != w) { f.Text = w; f.CaretIndex = w.Length; } AutomationProperties.SetName(f, _l.Fuelle(t.Text)); });
        Weg(f); return new StackPanel { Spacing = 4, Children = { Mit(t, Schrift(14, _f.Leise)), f } };
    }

    Control Liste(AppTeil t)
    {
        var k = new StackPanel { Spacing = 6 }; var waehlbar = _p.Regeln.Any(r => r.Wenn == "zeile" && r.Ziel == t.Id); var alt = "?";
        _frisch.Add(() =>
        {
            var zeilen = _l.Listen[t.Ziel]; var neu = string.Join("\n", zeilen.Select(z => z.H + "\t" + string.Join("\t", z.F))); if (neu == alt) return; alt = neu;
            var fokus = k.Children.ToList().FindIndex(c => c.IsFocused); k.Children.Clear();
            if (zeilen.Count == 0 && t.Text != "") { var l = Schrift(16, _f.Leise); l.Text = _l.Fuelle(t.Text); k.Children.Add(l); }
            for (var i = 0; i < zeilen.Count; i++)
            {
                var z = zeilen[i]; var nr = i; var a = Schrift(_uhr ? 15 : 16, z.H ? _f.Leise : _f.Text); a.Text = (z.H ? "✓ " : "") + z.F[0]; if (z.H) a.TextDecorations = TextDecorations.Strikethrough;
                var s = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { a } };
                var rest = string.Join(" · ", z.F.Skip(1).Where(f => f != "" && !f.StartsWith("https://", StringComparison.Ordinal))); if (rest != "") { var b = Schrift(14, _f.Leise); b.Text = rest; b.MaxLines = 2; s.Children.Add(b); }
                k.Children.Add(Flaeche($"app-{t.Id}-{i}", (z.H ? "Erledigt: " : "") + z.F[0] + (rest == "" ? "" : ", " + rest), s, _f.Flaeche, _f.Rand, _tv ? 60 : 48, waehlbar ? () => _l.ZeileTippen(t.Id, nr) : null, new Thickness(16, 8)));
            }
            if (fokus >= 0 && zeilen.Count > 0) { var ziel = k.Children[Math.Min(fokus, zeilen.Count - 1)]; UiThread.Post(() => ziel.Focus(NavigationMethod.Directional)); }
        });
        _wege.Add(() => [.. k.Children.OfType<Button>().Where(b => b.Focusable).Select(b => new List<Control> { b })]); return k;
    }

    // ---------------- Tasten, Krone und Fokusweg ----------------

    public List<List<Control>> Wege() => [.. _wege.SelectMany(w => w())];
    /// <summary>Ein Druck auf das Steuerkreuz: links, rechts, hoch, runter oder ok.</summary>
    public void Kreuz(string richtung)
    {
        var r = Wege(); if (r.Count == 0) return; var z = r.FindIndex(l => l.Any(c => c.IsFocused)); if (z < 0) { r[0][0].Focus(NavigationMethod.Directional); return; }
        var s = r[z].FindIndex(c => c.IsFocused); if (richtung == "ok") { if (r[z][s] is Button b) b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); return; }
        if (richtung == "hoch" && z == 0 || richtung == "runter" && z == r.Count - 1) { Krone(richtung == "hoch" ? -5 : 5); return; }
        var (nz, ns) = AppFokus.Nachbar([.. r.Select(l => l.Select(c => c.Name ?? "").ToList())], z, s, richtung); r[nz][ns].Focus(NavigationMethod.Directional); r[nz][ns].BringIntoView();
    }
    /// <summary>Die Krone der Uhr (Mausrad): rollt die Seite.</summary>
    public void Krone(int rasten) => _rollen.Offset = new(0, Math.Clamp(_rollen.Offset.Y + rasten * 40, 0, Math.Max(0, _rollen.Extent.Height - _rollen.Viewport.Height)));

    void TasteUnten(object? s, KeyEventArgs e)
    {
        if (_spielt)
        {
            if (e.Key == Key.Escape || e.Key == Key.Back && e.Source is not TextBox) { e.Handled = true; Zurueck(); return; }
            var d = e.Key switch { Key.Up => "hoch", Key.Down => "runter", Key.Left => "links", Key.Right => "rechts", _ => "" };
            if (d == "" || d is "links" or "rechts" && this.GetVisualDescendants().OfType<TextBox>().Any(t => t.IsFocused && t.Text is { Length: > 0 })) return; e.Handled = true; Kreuz(d); return;
        }
        var l = _p.SeiteOf(_gezeigt)?.Teile ?? []; if (l.Count == 0) return; var i = l.FindIndex(t => t.Id == Wahl);
        if (e.Key is Key.Up or Key.Down) { var w = e.Key == Key.Up ? -1 : 1; e.Handled = true; if (!e.KeyModifiers.HasFlag(KeyModifiers.Alt)) Gewaehlt?.Invoke(l[Math.Clamp(i + w, 0, l.Count - 1)].Id); else if (i >= 0) Verschoben?.Invoke(Wahl, w); }
        else if (e.Key == Key.Delete && i >= 0) { e.Handled = true; Loeschen?.Invoke(Wahl); }
    }

    /// <summary>Zeigt an jedem wählbaren Teil, der wievielte Halt es auf dem Weg des Steuerkreuzes ist.</summary>
    void Nummern()
    {
        _nummern.Children.Clear(); var n = 0;
        foreach (var c in Wege().SelectMany(x => x))
        {
            n++; if (c.TranslatePoint(default, _nummern) is not { } p || p.Y > _h || p.Y < -20) continue;
            var b = new Border { Background = B("#f5d78e"), CornerRadius = new CornerRadius(12), MinWidth = 24, Height = 24, Padding = new Thickness(4, 0), Child = new TextBlock { Text = $"{n}", FontSize = 16, Foreground = B("#141312"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
            Canvas.SetLeft(b, p.X - 10); Canvas.SetTop(b, p.Y - 10); _nummern.Children.Add(b);
        }
    }
}
