using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

using Avalonia.Media.Immutable;
namespace Trendo.App;

/// <summary>Level-Editor der Spiele-Werkstatt: Kachelraster zum Malen. Linke Maustaste malt die gewählte Kachel (auch ziehend),
/// rechte Maustaste radiert; ein Strich ist beim Loslassen ein Schritt im Rückgängig. Start (S) gibt es nur einmal.</summary>
public sealed class LevelCanvas : Control, IWorkSurface
{
    /// <summary>T-0828a: meldet sich im Programmkatalog selbst als Arbeitsfläche.</summary>
    public string WorkSurfaceKind => "Level-Editor";
    public List<string> Rows { get; set; } = [];
    public char Tile { get; set; } = '#';
    public double Cell { get; set; } = 22;
    public Action<List<string>>? LevelChanged { get; set; }
    /// <summary>Spiel-Editor: Werkzeug „Auswählen“ (Tile = '?') meldet die angeklickte Kachel statt zu malen.</summary>
    public Action<int, int>? Picked { get; set; }
    public (int X, int Y)? Selected { get; set; }
    public const char PickTool = '?';
    /// <summary>Die andere Ebene blass anzeigen (Hintergrund beim Malen des Spiels, Spiel beim Malen des Hintergrunds).</summary>
    public List<string>? Ghost { get; set; }
    /// <summary>T-0690: Blick von oben – Mauern grau ohne Grasrand.</summary>
    public bool TopDown { get; set; }
    char[][] _grid = [];
    bool _painting, _changed; char _brush;

    public LevelCanvas() { ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross); }
    int Cols => Rows.Count == 0 ? 0 : Rows.Max(r => r.Length);
    protected override Size MeasureOverride(Size available) => new(Math.Max(1, Cols) * Cell + 1, Math.Max(1, Rows.Count) * Cell + 1);
    public Point CenterOf(int col, int row) => new(col * Cell + Cell / 2, row * Cell + Cell / 2);

    void Load() => _grid = Rows.Select(r => r.PadRight(Cols, '.').ToCharArray()).ToArray();
    void Paint(Point p)
    {
        int cx = (int)(p.X / Cell), cy = (int)(p.Y / Cell);
        if (cy < 0 || cy >= _grid.Length || cx < 0 || cx >= _grid[cy].Length || _grid[cy][cx] == _brush) return;
        if (_brush == 'S') foreach (var row in _grid) for (var i = 0; i < row.Length; i++) if (row[i] == 'S') row[i] = '.';
        _grid[cy][cx] = _brush; _changed = true; InvalidateVisual();
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); Load(); // kein Focus(): der Fokus würde die Seite scrollen und den Strich versetzen
        if (Tile == PickTool) { var p = e.GetPosition(this); Pick((int)(p.X / Cell), (int)(p.Y / Cell)); e.Handled = true; return; }
        _brush = e.GetCurrentPoint(this).Properties.IsRightButtonPressed ? '.' : Tile; _painting = true; _changed = false;
        Paint(e.GetPosition(this)); e.Pointer.Capture(this); e.Handled = true;
    }
    /// <summary>Kachel auswählen (auch für Tests).</summary>
    public void Pick(int col, int row)
    {
        if (row < 0 || row >= Rows.Count || col < 0 || col >= Cols) return;
        Selected = (col, row); InvalidateVisual(); Picked?.Invoke(col, row);
    }
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); if (_painting) Paint(e.GetPosition(this)); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null); if (!_painting) return; _painting = false;
        if (_changed) { Rows = _grid.Select(r => new string(r)).ToList(); LevelChanged?.Invoke(Rows); }
    }

    internal static readonly IBrush Sky = new ImmutableSolidColorBrush(Color.Parse("#FF303030")), Ground = new ImmutableSolidColorBrush(Color.Parse("#FF5B3A1E")), Grass = new ImmutableSolidColorBrush(Color.Parse("#FF3FBF5A")),
        Coin = new ImmutableSolidColorBrush(Color.Parse("#FFFACC15")), Foe = new ImmutableSolidColorBrush(Color.Parse("#FFE0475B")), Spike = new ImmutableSolidColorBrush(Color.Parse("#FFC9CED6")), Start = new ImmutableSolidColorBrush(Color.Parse("#FF4FB3FF")), White = Brushes.White;

    public override void Render(DrawingContext ctx)
    {
        var rows = _painting ? _grid.Select(r => new string(r)).ToList() : Rows;
        var c = Cell; ctx.FillRectangle(Sky, new Rect(0, 0, Bounds.Width, Bounds.Height));
        var grid = new Pen(new SolidColorBrush(Color.Parse("#14FFFFFF")), 1);
        if (Ghost is { } g)
            using (ctx.PushOpacity(0.35))
                for (var y = 0; y < g.Count; y++)
                    for (var x = 0; x < g[y].Length; x++) DrawTile(ctx, g[y][x], new Rect(x * c, y * c, c, c), !TopDown && (y == 0 || x >= g[y - 1].Length || g[y - 1][x] != '#'), TopDown);
        for (var y = 0; y < rows.Count; y++)
            for (var x = 0; x < rows[y].Length; x++)
            {
                var r = new Rect(x * c, y * c, c, c);
                DrawTile(ctx, rows[y][x], r, !TopDown && (y == 0 || x >= rows[y - 1].Length || rows[y - 1][x] != '#'), TopDown);
                ctx.DrawRectangle(null, grid, r);
            }
        if (Selected is { } sel) ctx.DrawRectangle(null, new Pen(Coin, 2.5), new Rect(sel.X * c + 1, sel.Y * c + 1, c - 2, c - 2));
    }

    /// <summary>Eine Kachel zeichnen (auch im Probespiel): Boden mit Gras oben, Münze, Gegner, Stacheln, Start, Ziel-Flagge.</summary>
    static readonly IBrush Wall = new ImmutableSolidColorBrush(Color.Parse("#FF4B5563")), WallTop = new ImmutableSolidColorBrush(Color.Parse("#FF6B7280"));
    internal static void DrawTile(DrawingContext ctx, char ch, Rect r, bool grassTop, bool topDown = false)
    {
        var c = r.Width;
        if (topDown && ch == '#') { ctx.FillRectangle(Wall, r); ctx.FillRectangle(WallTop, new Rect(r.X + c * 0.06, r.Y + c * 0.06, c * 0.88, c * 0.66)); return; }
        switch (ch)
        {
            case '#': ctx.FillRectangle(Ground, r); if (grassTop) ctx.FillRectangle(Grass, new Rect(r.X, r.Y, c, c * 0.22)); break;
            case 'o': ctx.DrawEllipse(Coin, null, r.Center, c * 0.26, c * 0.26); break;
            case 'F': ctx.FillRectangle(new SolidColorBrush(Color.Parse("#64748B")), new Rect(r.X, r.Bottom - c * 0.25, c, c * 0.25)); ctx.FillRectangle(new SolidColorBrush(Color.Parse("#22C55E")), new Rect(r.X + c * 0.1, r.Bottom - c * 0.5, c * 0.8, c * 0.18)); break;
            case 'C': ctx.FillRectangle(new SolidColorBrush(Color.Parse("#94A3B8")), new Rect(r.X + c * 0.4, r.Y + c * 0.12, c * 0.12, c * 0.85)); ctx.FillRectangle(new SolidColorBrush(Color.Parse("#22C55E")), new Rect(r.X + c * 0.52, r.Y + c * 0.12, c * 0.36, c * 0.25)); break;
            case 'K': ctx.DrawEllipse(Coin, null, new Point(r.X + c * 0.35, r.Center.Y), c * 0.18, c * 0.18); ctx.FillRectangle(Coin, new Rect(r.X + c * 0.45, r.Center.Y - c * 0.06, c * 0.45, c * 0.12)); break;
            case 'D': ctx.FillRectangle(new SolidColorBrush(Color.Parse("#7C4A1E")), r.Deflate(new Thickness(c * 0.08, 0))); ctx.FillRectangle(Coin, new Rect(r.Right - c * 0.3, r.Center.Y, c * 0.12, c * 0.12)); break;
            case 'V': ctx.FillRectangle(new SolidColorBrush(Color.Parse("#F97316")), new Rect(r.X + c * 0.06, r.Y + c * 0.44, c * 0.88, c * 0.36)); ctx.DrawEllipse(Brushes.Black, null, new Point(r.X + c * 0.28, r.Bottom - c * 0.16), c * 0.14, c * 0.14); ctx.DrawEllipse(Brushes.Black, null, new Point(r.Right - c * 0.28, r.Bottom - c * 0.16), c * 0.14, c * 0.14); break;
            case 'G': ctx.DrawGeometry(new SolidColorBrush(Color.Parse("#A855F7")), null, new PolylineGeometry([new Point(r.Center.X, r.Y + c * 0.18), new Point(r.Right - c * 0.18, r.Center.Y), new Point(r.Center.X, r.Bottom - c * 0.12), new Point(r.X + c * 0.18, r.Center.Y)], true)); break;
            case 'N': { var tb = new SolidColorBrush(Color.Parse("#14B8A6")); ctx.FillRectangle(tb, new Rect(r.X + c * 0.28, r.Y + c * 0.44, c * 0.44, c * 0.56)); ctx.DrawEllipse(tb, null, new Point(r.Center.X, r.Y + c * 0.28), c * 0.19, c * 0.19); break; }
            case 'E': ctx.FillRectangle(Foe, r.Deflate(c * 0.12)); ctx.FillRectangle(White, new Rect(r.X + c * 0.55, r.Y + c * 0.3, c * 0.18, c * 0.18)); break;
            case '^': for (var i = 0; i < 3; i++) ctx.DrawGeometry(Spike, null, new PolylineGeometry([new Point(r.X + i * c / 3, r.Bottom), new Point(r.X + i * c / 3 + c / 6, r.Y + c * 0.35), new Point(r.X + (i + 1) * c / 3, r.Bottom)], true)); break;
            case 'S': ctx.DrawRectangle(Start, null, new RoundedRect(r.Deflate(c * 0.18), 4)); ctx.DrawText(new FormattedText("S", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Inter", FontStyle.Normal, FontWeight.Bold), c * 0.5, White), new Point(r.X + c * 0.33, r.Y + c * 0.18)); break;
            // Hintergrund-Ebene (nur Deko)
            case 'w': ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#C8FFFFFF")), null, new Point(r.X + c * 0.35, r.Center.Y + c * 0.08), c * 0.28, c * 0.2); ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#C8FFFFFF")), null, new Point(r.X + c * 0.62, r.Center.Y - c * 0.05), c * 0.3, c * 0.26); break;
            case 'b': ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#2E8B3E")), null, new Point(r.Center.X, r.Bottom - c * 0.3), c * 0.4, c * 0.3); break;
            case 't': ctx.FillRectangle(new SolidColorBrush(Color.Parse("#6B4423")), new Rect(r.X + c * 0.42, r.Y + c * 0.45, c * 0.16, c * 0.55)); ctx.DrawEllipse(new SolidColorBrush(Color.Parse("#2F7D3A")), null, new Point(r.Center.X, r.Y + c * 0.35), c * 0.36, c * 0.32); break;
            case 'm': ctx.DrawGeometry(new SolidColorBrush(Color.Parse("#99788AA0")), null, new PolylineGeometry([new Point(r.X, r.Bottom), new Point(r.Center.X, r.Y), new Point(r.Right, r.Bottom)], true)); break;
            case 'g': for (var i = 0; i < 4; i++) ctx.FillRectangle(Grass, new Rect(r.X + c * (0.1 + i * 0.22), r.Bottom - c * 0.28, c * 0.09, c * 0.28)); break;
            case 'Z': ctx.FillRectangle(White, new Rect(r.X + c * 0.25, r.Y + c * 0.1, c * 0.1, c * 0.85)); ctx.DrawGeometry(Coin, null, new PolylineGeometry([new Point(r.X + c * 0.35, r.Y + c * 0.1), new Point(r.X + c * 0.9, r.Y + c * 0.3), new Point(r.X + c * 0.35, r.Y + c * 0.5)], true)); break;
        }
    }
}
