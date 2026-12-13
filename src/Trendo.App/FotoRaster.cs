using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Trendo.Core.Kreativ;

namespace Trendo.App;

/// <summary>Farben des Rasters aus dem gerade gewählten Aussehen (dunkel oder hell).</summary>
public sealed record FotoFarben(IBrush Text, IBrush Muted, IBrush Tile, IBrush TileSelected, IBrush Gold, IBrush Edge, IBrush Star);

/// <summary>T-0828b: Kachel eines Fotos – Vorschaubild, Name, Sterne, Farbmarke. Wird beim Scrollen wiederverwendet.</summary>
public sealed class FotoKachel : Border
{
    readonly Image _img = new() { Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _empty = new() { FontSize = 11.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _name = new() { FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _stars = new() { FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
    readonly Border _label = new() { Height = 4, CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Bottom };
    public int Index { get; private set; } = -1;
    public PhotoItem? Photo { get; private set; }
    public bool HasImage => _img.Source is not null;
    int _edge, _ticket;

    public FotoKachel()
    {
        Focusable = true; CornerRadius = new CornerRadius(6); Padding = new Thickness(6, 6, 6, 4); BorderThickness = new Thickness(2); Cursor = new Cursor(StandardCursorType.Hand);
        AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ListItem);
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Height = 20, Children = { _name, _stars } }; Grid.SetColumn(_stars, 1);
        var g = new Grid { RowDefinitions = new RowDefinitions("*,6,20"), Children = { _empty, _img, _label, row } };
        Grid.SetRow(_label, 1); Grid.SetRow(row, 2); Child = g;
    }

    public void Bind(int index, PhotoItem p, int edge, FotoBilder pics)
    {
        Index = index; AutomationProperties.SetAutomationId(this, "fv-tile-" + index); // Name lässt sich nach dem ersten Zeichnen nicht mehr ändern
        if (ReferenceEquals(Photo, p) && _edge == edge) return;
        Clear(pics); Photo = p; _edge = edge;
        _empty.Text = p.CloudOnly ? "Nur online – Enter lädt das Foto" : "";
        var t = ++_ticket; // T-0828e: dasselbe Foto kann während des Ladens ein zweites Mal gebunden werden – nur die jüngste Anforderung behält das Bild
        pics.Request(p, edge, () => t == _ticket, b =>
        {
            if (t != _ticket) { pics.Release(p, edge); return; }
            _img.Source = b; if (b is null) { pics.Release(p, edge); if (!p.CloudOnly) _empty.Text = "Keine Vorschau möglich"; }
        });
    }

    /// <summary>Bild zurückgeben – danach darf der Zwischenspeicher es freigeben.</summary>
    public void Clear(FotoBilder pics)
    {
        if (Photo is null) return;
        if (_img.Source is not null) { _img.Source = null; pics.Release(Photo, _edge); }
        Photo = null; _ticket++;
    }

    /// <summary>Aussehen und Ansage nach Auswahl und Angaben.</summary>
    public void Paint(FotoFarben f, bool selected, bool current, int count)
    {
        if (Photo is not { } p) return;
        var m = p.Mark;
        Background = selected ? f.TileSelected : f.Tile; BorderBrush = selected ? f.Gold : current ? f.Muted : Brushes.Transparent;
        _name.Text = p.Name; _name.Foreground = f.Text; _empty.Foreground = f.Muted;
        _stars.Text = m.Rating switch { > 0 => new string('★', m.Rating), -1 => "abgelehnt", _ => "" }; _stars.Foreground = m.Rating > 0 ? f.Star : f.Muted;
        _img.Opacity = m.Rating == -1 ? 0.45 : 1;
        var l = PhotoXmp.Labels.FirstOrDefault(x => x.Id == m.Label);
        _label.Background = l.Id is null ? null : Brush.Parse(l.Hex);
        AutomationProperties.SetName(this, $"{p.Name}, {p.Taken:dd.MM.yyyy}" + (m.Rating switch { -1 => ", abgelehnt", 0 => "", 1 => ", 1 Stern", _ => $", {m.Rating} Sterne" }) + (l.Id is null ? "" : $", Farbmarke {l.Name}") + (selected ? ", ausgewählt" : "") + $", {Index + 1} von {count}");
        AutomationProperties.SetItemStatus(this, selected ? "ausgewählt" : "");
        ToolTip.SetTip(this, $"{p.Name}\n{p.Taken:dd.MM.yyyy HH:mm}" + (p.Camera.Length > 0 ? "\n" + p.Camera : "") + (m.Keywords.Count > 0 ? "\n" + string.Join(", ", m.Keywords) : ""));
    }
}

/// <summary>T-0828b: Vorschau-Raster der Fotobibliothek. Nur die sichtbaren Kacheln gibt es wirklich (plus eine Reihe Vorlauf) – so bleibt es auch mit
/// zehntausenden Fotos flüssig. Auswahl wie im Explorer (Klick, Strg, Umschalt, Pfeile, Pos1/Ende, Bild auf/ab, Strg+A).
/// Liegt in einem <see cref="ScrollViewer"/> und meldet ihm die volle Höhe.</summary>
public sealed class FotoRaster : Panel
{
    const double Gap = 8, HeadHeight = 34;
    readonly FotoBilder _pics; readonly FotoFarben _colors;
    List<(string Title, List<PhotoItem> Photos)> _sections = [];
    readonly List<PhotoItem> _all = []; readonly List<int> _first = [];
    double[] _top = [0]; int _cols = 1; double _tile = 170, _width;
    readonly Dictionary<int, FotoKachel> _live = []; readonly Stack<FotoKachel> _spare = []; readonly Dictionary<int, TextBlock> _heads = [];
    ScrollViewer? _scroll; int _current = -1, _anchor = -1; double? _restore;

    public HashSet<string> Selection { get; }
    public event Action? SelectionChanged;
    public event Action<PhotoItem>? Opened;

    public FotoRaster(FotoBilder pics, FotoFarben colors, HashSet<string> selection)
    {
        _pics = pics; _colors = colors; Selection = selection; Background = Brushes.Transparent; Focusable = false;
        AutomationProperties.SetControlTypeOverride(this, AutomationControlType.List); AutomationProperties.SetName(this, "Fotos");
    }

    public int Count => _all.Count;
    public IReadOnlyList<PhotoItem> Photos => _all;
    public int Columns => _cols;
    /// <summary>So viele Kacheln gibt es gerade wirklich (für Tests und Messung).</summary>
    public int LiveTiles => _live.Count;
    public int LiveWithImage => _live.Values.Count(t => t.HasImage);
    public PhotoItem? Current => _current >= 0 && _current < _all.Count ? _all[_current] : null;
    double TileHeight => Math.Round(_tile * 0.82) + 34;
    double Step => TileWidth + Gap;
    double TileWidth => Math.Max(60, Math.Floor((_width - (_cols - 1) * Gap) / _cols));

    public double TileSize { get => _tile; set { if (Math.Abs(_tile - value) < 0.5) return; _tile = value; Relayout(); if (_current >= 0) BringCurrentIntoView(); } }

    /// <summary>Inhalt setzen. Auswahl bleibt, soweit die Fotos noch dabei sind; <paramref name="offset"/> stellt die Rollposition wieder her.</summary>
    public void SetPhotos(List<(string Title, List<PhotoItem> Photos)> sections, string? current = null, double? offset = null)
    {
        _sections = sections; _all.Clear(); _first.Clear();
        foreach (var s in sections) { _first.Add(_all.Count); _all.AddRange(s.Photos); }
        foreach (var t in _live.Values) { t.Clear(_pics); t.IsVisible = false; _spare.Push(t); }
        _live.Clear(); _anchor = -1;
        _current = current is null ? -1 : _all.FindIndex(p => p.Path.Equals(current, StringComparison.OrdinalIgnoreCase));
        _restore = offset; Relayout();
    }

    public void SetCurrent(string path) { var i = _all.FindIndex(p => p.Path.Equals(path, StringComparison.OrdinalIgnoreCase)); if (i >= 0) { _current = _anchor = i; BringCurrentIntoView(); Realize(); } }

    /// <summary>Sterne, Farben oder Auswahl haben sich geändert: sichtbare Kacheln neu zeichnen, ohne Bilder neu zu laden.</summary>
    public void Repaint() { foreach (var (i, t) in _live) t.Paint(_colors, Selection.Contains(_all[i].Path), i == _current, _all.Count); }

    // ---------- Anordnen ----------

    void Relayout()
    {
        _cols = Math.Max(1, (int)((_width + Gap) / (_tile + Gap)));
        _top = new double[_sections.Count + 1]; var y = 0.0;
        for (var i = 0; i < _sections.Count; i++) { _top[i] = y; y += HeadHeight + (_sections[i].Photos.Count + _cols - 1) / _cols * (TileHeight + Gap) + 6; }
        _top[^1] = y; InvalidateMeasure(); InvalidateArrange(); Realize();
    }

    Rect RectOf(int index)
    {
        var s = SectionOf(index); var i = index - _first[s];
        return new(i % _cols * Step, _top[s] + HeadHeight + i / _cols * (TileHeight + Gap), TileWidth, TileHeight);
    }
    int SectionOf(int index) { var s = _first.BinarySearch(index); s = s >= 0 ? s : ~s - 1; while (_sections[s].Photos.Count == 0) s++; return s; }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _scroll = Parent as ScrollViewer;
        if (_scroll is not null) _scroll.PropertyChanged += OnScroll;
        UiThread.Post(Realize); // nach einem Fensterwechsel sind die Kacheln wieder leer
    }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_scroll is not null) _scroll.PropertyChanged -= OnScroll;
        _scroll = null; foreach (var t in _live.Values) t.Clear(_pics); // Vorschaubilder freigeben, wenn die Seite verschwindet
        base.OnDetachedFromVisualTree(e);
    }
    void OnScroll(object? s, AvaloniaPropertyChangedEventArgs e) { if (e.Property == ScrollViewer.OffsetProperty || e.Property == ScrollViewer.ViewportProperty) Realize(); }

    protected override Size MeasureOverride(Size available)
    {
        var w = double.IsInfinity(available.Width) ? 800 : available.Width;
        if (Math.Abs(w - _width) > 0.5)
        {
            // beim Breiterziehen bleibt das gewählte Foto im Bild
            var keep = _current >= 0 && _width > 0; _width = w; Relayout(); if (keep) UiThread.Post(BringCurrentIntoView);
        }
        foreach (var (i, t) in _live) t.Measure(RectOf(i).Size);
        foreach (var h in _heads.Values) h.Measure(new Size(w, HeadHeight));
        return new Size(w, _top[^1]);
    }

    protected override Size ArrangeOverride(Size final)
    {
        foreach (var (i, t) in _live) t.Arrange(RectOf(i));
        foreach (var (s, h) in _heads) h.Arrange(new Rect(2, _top[s] + 10, Math.Max(0, final.Width - 4), HeadHeight - 10));
        if (_restore is { } o && _scroll is { } sv) { _restore = null; UiThread.Post(() => sv.Offset = new Vector(0, o)); }
        return final;
    }

    /// <summary>Kacheln für den sichtbaren Ausschnitt bereitstellen, den Rest wiederverwenden.</summary>
    void Realize()
    {
        if (_width <= 0 || _scroll is null) return;
        double from = _scroll.Offset.Y - TileHeight, to = _scroll.Offset.Y + Math.Max(200, _scroll.Viewport.Height) + TileHeight;
        var want = new HashSet<int>(); var heads = new HashSet<int>();
        for (var s = 0; s < _sections.Count; s++)
        {
            if (_top[s + 1] < from) continue; if (_top[s] > to) break;
            heads.Add(s); var n = _sections[s].Photos.Count; var y0 = _top[s] + HeadHeight; var rh = TileHeight + Gap;
            int r0 = Math.Max(0, (int)Math.Floor((from - y0) / rh)), r1 = (int)Math.Floor((to - y0) / rh);
            for (var i = r0 * _cols; i < Math.Min(n, (r1 + 1) * _cols); i++) want.Add(_first[s] + i);
        }
        if (_current >= 0 && _current < _all.Count) want.Add(_current); // trägt den Tastaturfokus, auch wenn weggerollt wurde
        foreach (var i in _live.Keys.Where(i => !want.Contains(i)).ToList()) { var t = _live[i]; _live.Remove(i); t.Clear(_pics); t.IsVisible = false; _spare.Push(t); }
        var edge = FotoBilder.EdgeFor(_tile * (TopLevel.GetTopLevel(this)?.RenderScaling ?? 1));
        foreach (var i in want.OrderDescending()) // zuletzt angefordert = zuerst geladen: oben links beginnt
        {
            if (!_live.TryGetValue(i, out var t))
            {
                if (_spare.Count > 0) { t = _spare.Pop(); t.IsVisible = true; } else { t = new FotoKachel(); t.PointerPressed += TilePressed; Children.Add(t); }
                _live[i] = t;
            }
            t.Bind(i, _all[i], edge, _pics); t.Paint(_colors, Selection.Contains(_all[i].Path), i == _current, _all.Count);
        }
        foreach (var s in _heads.Keys.Where(s => !heads.Contains(s)).ToList()) { Children.Remove(_heads[s]); _heads.Remove(s); }
        foreach (var s in heads)
        {
            if (!_heads.TryGetValue(s, out var h)) Children.Add(_heads[s] = h = new TextBlock { FontSize = 14, FontWeight = FontWeight.SemiBold, Foreground = _colors.Text, TextTrimming = TextTrimming.CharacterEllipsis });
            h.Text = $"{_sections[s].Title} · {_sections[s].Photos.Count}"; AutomationProperties.SetHeadingLevel(h, 2);
        }
        InvalidateMeasure(); InvalidateArrange();
    }

    // ---------- Auswahl und Tastatur ----------

    void TilePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not FotoKachel { Photo: { } p } t) return;
        var pt = e.GetCurrentPoint(t).Properties; var i = t.Index;
        if (pt.IsRightButtonPressed) { if (!Selection.Contains(p.Path)) Go(i, false, false); else { _current = i; Repaint(); } return; } // das Menü öffnet sich danach
        if (!pt.IsLeftButtonPressed) return;
        e.Handled = true; t.Focus(NavigationMethod.Pointer);
        if (e.ClickCount >= 2) { Opened?.Invoke(p); return; }
        if (e.KeyModifiers.HasFlag(KeyModifiers.Control)) { if (!Selection.Remove(p.Path)) Selection.Add(p.Path); _current = _anchor = i; Realize(); Repaint(); SelectionChanged?.Invoke(); }
        else Go(i, e.KeyModifiers.HasFlag(KeyModifiers.Shift), false);
    }

    /// <summary>Foto wählen; <paramref name="extend"/> erweitert ab dem zuletzt einzeln gewählten.</summary>
    public void Go(int index, bool extend, bool focus = true)
    {
        if (_all.Count == 0) return;
        index = Math.Clamp(index, 0, _all.Count - 1);
        if (extend && _anchor < 0) _anchor = Math.Max(0, _current);
        if (!extend) _anchor = index;
        Selection.Clear(); for (var i = Math.Min(_anchor, index); i <= Math.Max(_anchor, index); i++) Selection.Add(_all[i].Path);
        _current = index; BringCurrentIntoView(); Realize(); Repaint();
        if (focus) FocusCurrent();
        SelectionChanged?.Invoke();
    }

    public void FocusCurrent()
    {
        if (_all.Count == 0) return;
        if (_current < 0) { _current = 0; Realize(); }
        if (_live.TryGetValue(_current, out var t)) t.Focus(NavigationMethod.Directional);
    }

    public void SelectAll() { Selection.Clear(); foreach (var p in _all) Selection.Add(p.Path); Repaint(); SelectionChanged?.Invoke(); }
    public void SelectNone() { Selection.Clear(); Repaint(); SelectionChanged?.Invoke(); }

    void BringCurrentIntoView()
    {
        if (_scroll is null || _current < 0 || _current >= _all.Count || _width <= 0) return;
        var r = RectOf(_current); var top = _current - _first[SectionOf(_current)] < _cols ? r.Top - HeadHeight : r.Top; // erste Reihe: Überschrift mit zeigen
        var o = _scroll.Offset.Y; var vh = _scroll.Viewport.Height;
        if (top < o) _scroll.Offset = new Vector(0, Math.Max(0, top)); else if (r.Bottom > o + vh) _scroll.Offset = new Vector(0, r.Bottom + Gap - vh);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Handled || _all.Count == 0) return;
        var ext = e.KeyModifiers.HasFlag(KeyModifiers.Shift); var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control);
        if (ctrl && e.Key == Key.A) { SelectAll(); e.Handled = true; return; }
        if (e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
        var page = Math.Max(1, (int)((_scroll?.Viewport.Height ?? 400) / (TileHeight + Gap)));
        int? to = e.Key switch
        {
            Key.Left => _current - 1, Key.Right => _current + 1, Key.Up => Vertical(-1), Key.Down => Vertical(1),
            Key.Home => 0, Key.End => _all.Count - 1, Key.PageUp => Vertical(-page), Key.PageDown => Vertical(page), _ => null,
        };
        if (to is { } n) { Go(_current < 0 ? 0 : n, ext); e.Handled = true; }
        else if (e.Key == Key.Space && Current is { } sp) { if (!Selection.Remove(sp.Path)) Selection.Add(sp.Path); _anchor = _current; Repaint(); SelectionChanged?.Invoke(); e.Handled = true; }
        else if (e.Key == Key.Enter && Current is { } p) { Opened?.Invoke(p); e.Handled = true; }
        else if (e.Key == Key.Escape && Selection.Count > 0) { SelectNone(); e.Handled = true; }
    }

    /// <summary>Reihen auf/ab in derselben Spalte – über die Monatsgrenzen hinweg.</summary>
    int Vertical(int rows)
    {
        if (_current < 0) return 0;
        var i = _current; var dir = Math.Sign(rows);
        for (var k = 0; k < Math.Abs(rows); k++)
        {
            var s = SectionOf(i); var local = i - _first[s]; var col = local % _cols; var n = _sections[s].Photos.Count; var row = local / _cols + dir;
            if (row >= 0 && row <= (n - 1) / _cols) { i = _first[s] + Math.Min(n - 1, row * _cols + col); continue; }
            var t = s + dir; while (t >= 0 && t < _sections.Count && _sections[t].Photos.Count == 0) t += dir;
            if (t < 0 || t >= _sections.Count) return dir < 0 ? i : i;
            var m = _sections[t].Photos.Count; i = _first[t] + (dir > 0 ? Math.Min(m - 1, col) : Math.Min(m - 1, (m - 1) / _cols * _cols + col));
        }
        return i;
    }
}
