using System.Diagnostics;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;
using Avalonia.Threading;
using Trendo.Core.Kreativ;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.App;

/// <summary>T-0824a: Pixel-Bilder als Bitmaps (gemerkt, solange sich Inhalt und Palette nicht ändern).</summary>
static class PixelGrafik
{
    static readonly Dictionary<string, WriteableBitmap> Merker = [];
    public static WriteableBitmap Aus(IReadOnlyList<string> farben, string t, int w)
    {
        var key = w + t + string.Concat(farben);
        if (Merker.TryGetValue(key, out var fertig)) return fertig;
        if (Merker.Count > 600) Merker.Clear();
        var p = new Pixmap(w, t.Length / w);
        for (var i = 0; i < t.Length; i++)
            if (PixelSpiel.Zeichen.IndexOf(t[i]) is > 0 and var c && c <= farben.Count) { var (r, g, b) = PixelExport.Rgb(farben[c - 1]); (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = (r, g, b, 255); }
        var bmp = new WriteableBitmap(new PixelSize(p.W, p.H), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul); ComicDraw.Copy(bmp, p, 0, 0, p.W - 1, p.H - 1);
        return Merker[key] = bmp;
    }
    public static WriteableBitmap Aus(PixelSpiel s, PixelBild b, int bild = 0) => Aus(s.Farben, b.Zusammen(bild), b.W);
    public static Image Bildchen(PixelSpiel s, PixelBild b, double groesse = 24, int bild = 0)
    { var i = new Image { Source = Aus(s, b, bild), Width = groesse, Height = groesse, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapInterpolationMode(i, BitmapInterpolationMode.None); return i; }

    public static readonly IImmutableBrush Hell = new ImmutableSolidColorBrush(Color.Parse("#3A332B")), Dunkel = new ImmutableSolidColorBrush(Color.Parse("#2C261F")), Gold = new ImmutableSolidColorBrush(Color.Parse("#E3BE6A")),
        Schatten = new ImmutableSolidColorBrush(Color.Parse("#C0150F0A")), Fest = new ImmutableSolidColorBrush(Color.Parse("#664FA8FF")), Einweg = new ImmutableSolidColorBrush(Color.Parse("#666FD08C")), Gefahr = new ImmutableSolidColorBrush(Color.Parse("#88E0483E"));
    public static readonly IPen Raster = new ImmutablePen(new ImmutableSolidColorBrush(Color.Parse("#30FFFFFF")), 1), Rahmen = new ImmutablePen(Gold, 2), RahmenDunkel = new ImmutablePen(new ImmutableSolidColorBrush(Color.Parse("#15100B")), 4);
    public static void Markiere(DrawingContext c, Rect r) { c.DrawRectangle(null, RahmenDunkel, r); c.DrawRectangle(null, Rahmen, r); }
    public static FormattedText Schrift(string t, double g = 13) => new(t, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Inter"), g, Brushes.White);
}

/// <summary>Gemeinsames Malen auf einem Feld aus Zeichen: Maus (links malt, rechts radiert, ein Strich = ein Schritt) und Tastatur (Pfeile bewegen, Eingabe malt).</summary>
public abstract class PixelFlaeche : Control
{
    public required PixelSpiel Spiel { get; init; }
    public required string Werkzeug { get; init; }
    public required char Farbe { get; init; }
    public bool SpiegelX { get; init; }
    public bool SpiegelY { get; init; }
    public (int X, int Y) Zeiger { get; set; }
    /// <summary>Nach jedem fertigen Strich. Tastatur: true, wenn er von der Tastatur kam.</summary>
    public Action<char[], bool>? Fertig { get; set; }
    public Action<char>? Aufgenommen { get; set; }
    public Action<int, int>? ZeigerBewegt { get; set; }
    protected char[] Feld = []; char[]? _vorher; int _x0, _y0, _lx, _ly; string _wz = ""; bool _rechts;
    protected abstract int Breit { get; }
    protected abstract int Hoch { get; }
    protected abstract (int X, int Y) Stelle(Point p);
    protected abstract char Nimm(int x, int y);

    protected PixelFlaeche() { Focusable = true; ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross); RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); }

    /// <summary>Klick oder Taste an einer Stelle; true = etwas hat es schon erledigt (z. B. Figur gesetzt).</summary>
    protected virtual bool Besonders(int x, int y, bool rechts) => false;
    void Anfang(int x, int y, bool rechts)
    {
        if (x < 0 || y < 0 || x >= Breit || y >= Hoch || Besonders(x, y, rechts)) return;
        if (Werkzeug == "pipette" && !rechts) { Aufgenommen?.Invoke(Nimm(x, y)); return; }
        _vorher = (char[])Feld.Clone(); (_x0, _y0, _lx, _ly, _rechts) = (x, y, x, y, rechts); _wz = rechts ? "radierer" : Werkzeug; Weiter(x, y);
    }
    void Weiter(int x, int y)
    {
        if (_vorher is null) return;
        // Stift und Radierer sammeln, Formen werden bei jeder Bewegung neu aus dem Ausgangsstand gezogen
        Feld = _wz is "stift" or "radierer" ? PixelMalen.Strich(Feld, Breit, Hoch, _wz, _lx, _ly, x, y, Farbe, SpiegelX, SpiegelY) : PixelMalen.Strich(_vorher, Breit, Hoch, _wz, _x0, _y0, x, y, Farbe, SpiegelX, SpiegelY);
        (_lx, _ly) = (x, y); InvalidateVisual();
    }
    void Ende(bool tastatur) { if (_vorher is not { } v) return; _vorher = null; if (!v.AsSpan().SequenceEqual(Feld)) Fertig?.Invoke(Feld, tastatur); }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    { base.OnPointerPressed(e); var (x, y) = Stelle(e.GetPosition(this)); e.Pointer.Capture(this); e.Handled = true; Zeiger = (Math.Clamp(x, 0, Breit - 1), Math.Clamp(y, 0, Hoch - 1)); ZeigerBewegt?.Invoke(Zeiger.X, Zeiger.Y); Anfang(x, y, e.GetCurrentPoint(this).Properties.IsRightButtonPressed); }
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); if (_vorher is null) return; var (x, y) = Stelle(e.GetPosition(this)); Weiter(x, y); }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); e.Pointer.Capture(null); Ende(false); }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); Ende(false); }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); var (x, y) = Zeiger;
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        switch (e.Key)
        {
            case Key.Left: x--; break; case Key.Right: x++; break; case Key.Up: y--; break; case Key.Down: y++; break;
            case Key.Enter or Key.Space: Anfang(x, y, false); Ende(true); e.Handled = true; return;
            case Key.Delete: Anfang(x, y, true); Ende(true); e.Handled = true; return;
            default: return;
        }
        Zeiger = (Math.Clamp(x, 0, Breit - 1), Math.Clamp(y, 0, Hoch - 1)); ZeigerBewegt?.Invoke(Zeiger.X, Zeiger.Y); e.Handled = true; this.BringIntoView(ZeigerFlaeche()); InvalidateVisual();
    }
    protected abstract Rect ZeigerFlaeche();
}

/// <summary>Zeichenfläche für ein Einzelbild: alle Ebenen übereinander, gemalt wird auf der gewählten, das vorige Einzelbild scheint durch (Zwiebelhaut).</summary>
public sealed class PixelBildFlaeche : PixelFlaeche
{
    readonly PixelBild _b; readonly int _bild, _ebene; readonly bool _haut;
    public PixelBildFlaeche(PixelBild b, int bild, int ebene, bool zwiebelhaut) { _b = b; _bild = bild; _ebene = ebene; _haut = zwiebelhaut; Feld = b.Bilder[bild][ebene].ToCharArray(); }
    protected override int Breit => _b.W;
    protected override int Hoch => _b.H;
    double Zelle => Math.Max(2, Math.Floor(Math.Min(Bounds.Width / _b.W, Bounds.Height / _b.H)));
    Point Ecke => new(Math.Floor((Bounds.Width - Zelle * _b.W) / 2), Math.Floor((Bounds.Height - Zelle * _b.H) / 2));
    protected override Size MeasureOverride(Size a) => new(double.IsInfinity(a.Width) ? 384 : a.Width, double.IsInfinity(a.Height) ? 384 : a.Height);
    protected override (int X, int Y) Stelle(Point p) => ((int)Math.Floor((p.X - Ecke.X) / Zelle), (int)Math.Floor((p.Y - Ecke.Y) / Zelle));
    protected override Rect ZeigerFlaeche() => new(Ecke.X + Zeiger.X * Zelle, Ecke.Y + Zeiger.Y * Zelle, Zelle, Zelle);
    /// <summary>Mitte eines Bildpunkts (für Tests).</summary>
    public Point Mitte(int x, int y) => new(Ecke.X + (x + 0.5) * Zelle, Ecke.Y + (y + 0.5) * Zelle);
    protected override char Nimm(int x, int y) => _b.Zusammen(_bild)[y * _b.W + x];

    public override void Render(DrawingContext c)
    {
        c.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size)); var z = Zelle; var r = new Rect(Ecke, new Size(z * _b.W, z * _b.H));
        for (var y = 0; y < _b.H; y += 4) for (var x = 0; x < _b.W; x += 4) c.FillRectangle((x + y) / 4 % 2 == 0 ? PixelGrafik.Hell : PixelGrafik.Dunkel, new Rect(Ecke.X + x * z, Ecke.Y + y * z, 4 * z, 4 * z));
        if (_haut && _b.Bilder.Count > 1) using (c.PushOpacity(0.3)) c.DrawImage(PixelGrafik.Aus(Spiel, _b, (_bild + _b.Bilder.Count - 1) % _b.Bilder.Count), r);
        for (var e = 0; e < _b.Ebenen.Count; e++) if (_b.Ebenen[e].Sichtbar || e == _ebene) c.DrawImage(PixelGrafik.Aus(Spiel.Farben, e == _ebene ? new string(Feld) : _b.Bilder[_bild][e], _b.W), r);
        if (z >= 6) { for (var x = 0; x <= _b.W; x++) c.DrawLine(PixelGrafik.Raster, new(Ecke.X + x * z, r.Y), new(Ecke.X + x * z, r.Bottom)); for (var y = 0; y <= _b.H; y++) c.DrawLine(PixelGrafik.Raster, new(r.X, Ecke.Y + y * z), new(r.Right, Ecke.Y + y * z)); }
        if (SpiegelX) c.DrawLine(PixelGrafik.Rahmen, new(r.Center.X, r.Y), new(r.Center.X, r.Bottom));
        if (SpiegelY) c.DrawLine(PixelGrafik.Rahmen, new(r.X, r.Center.Y), new(r.Right, r.Center.Y));
        if (IsFocused) PixelGrafik.Markiere(c, ZeigerFlaeche());
    }
}

/// <summary>Karte eines Levels: Kacheln malen, Figuren und Startpunkt setzen, Kollision anzeigen.</summary>
public sealed class PixelKarteFlaeche : PixelFlaeche
{
    readonly PixelLevel _l; readonly bool _hinten; readonly double _z; readonly Dictionary<char, (PixelKachel K, IImage Bild)> _k = [];
    /// <summary>Figur, die ein Klick setzt; „start“ setzt den Startpunkt, leer malt Kacheln.</summary>
    public string Setze { get; init; } = "";
    public bool Kollision { get; init; }
    public Action<int, int, bool>? Gesetzt { get; set; }
    public PixelKarteFlaeche(PixelSpiel s, PixelLevel l, bool hinten, double zelle)
    { _l = l; _hinten = hinten; _z = zelle; Feld = string.Concat(hinten ? l.Hinten : l.Boden).ToCharArray(); foreach (var k in s.Kacheln) _k[k.Z[0]] = (k, PixelGrafik.Aus(s, s.BildOf(k.Bild)!)); }
    protected override int Breit => _l.W;
    protected override int Hoch => _l.H;
    protected override Size MeasureOverride(Size a) => new(_l.W * _z, _l.H * _z);
    protected override (int X, int Y) Stelle(Point p) => ((int)Math.Floor(p.X / _z), (int)Math.Floor(p.Y / _z));
    protected override Rect ZeigerFlaeche() => new(Zeiger.X * _z, Zeiger.Y * _z, _z, _z);
    public Point Mitte(int x, int y) => new((x + 0.5) * _z, (y + 0.5) * _z);
    protected override char Nimm(int x, int y) => Feld[y * _l.W + x];
    protected override bool Besonders(int x, int y, bool rechts)
    {
        if (Setze.Length == 0) return false;
        Gesetzt?.Invoke(x, y, rechts || Werkzeug == "radierer"); return true;
    }
    /// <summary>Feld wieder in Zeilen.</summary>
    public static List<string> Zeilen(char[] f, int w) => [.. f.Chunk(w).Select(z => new string(z))];

    public override void Render(DrawingContext c)
    {
        var voll = new Rect(0, 0, _l.W * _z, _l.H * _z);
        c.FillRectangle(new ImmutableSolidColorBrush(Color.Parse(Spiel.Farben[PixelSpiel.Zeichen.IndexOf(_l.Himmel[0]) - 1])), voll);
        void Ebene(bool hinten)
        {
            for (var y = 0; y < _l.H; y++) for (var x = 0; x < _l.W; x++)
                    if ((hinten == _hinten ? Feld[y * _l.W + x] : (hinten ? _l.Hinten : _l.Boden)[y][x]) is var z && z != '.' && _k.TryGetValue(z, out var k))
                    {
                        var r = new Rect(x * _z, y * _z, _z, _z); c.DrawImage(k.Bild, r);
                        if (Kollision && !hinten && k.K.Art != "frei") c.FillRectangle(k.K.Art == "fest" ? PixelGrafik.Fest : k.K.Art == "einweg" ? PixelGrafik.Einweg : PixelGrafik.Gefahr, r);
                    }
        }
        Ebene(true); if (_hinten) using (c.PushOpacity(0.35)) Ebene(false); else Ebene(false);
        void Figur(string bild, int x, int y) { if (Spiel.BildOf(bild) is { } b) { double w = b.W * _z / 16, h = b.H * _z / 16; c.DrawImage(PixelGrafik.Aus(Spiel, b), new Rect((x + 0.5) * _z - w / 2, (y + 1) * _z - h, w, h)); } }
        foreach (var o in _l.Objekte) Figur(Spiel.ArtOf(o.Art)!.Bild, o.X, o.Y);
        Figur(Spiel.Spieler.Bild, _l.StartX, _l.StartY); c.DrawRectangle(null, PixelGrafik.Rahmen, new Rect(_l.StartX * _z, _l.StartY * _z, _z, _z));
        for (var x = 0; x <= _l.W; x++) c.DrawLine(PixelGrafik.Raster, new(x * _z, 0), new(x * _z, voll.Height));
        for (var y = 0; y <= _l.H; y++) c.DrawLine(PixelGrafik.Raster, new(0, y * _z), new(voll.Width, y * _z));
        if (IsFocused) PixelGrafik.Markiere(c, ZeigerFlaeche());
    }
}

/// <summary>Palette als ein Feld: Klick oder Pfeiltasten wählen die Farbe.</summary>
public sealed class PixelPalette : Control
{
    const int Spalten = 8; const double Z = 24;
    readonly IReadOnlyList<string> _f; public char Wahl { get; private set; } public Action<char>? Gewaehlt { get; set; }
    public PixelPalette(IReadOnlyList<string> farben, char wahl) { _f = farben; Wahl = wahl; Focusable = true; Cursor = new Cursor(StandardCursorType.Hand); AutomationProperties.SetName(this, "Palette, Pfeiltasten wählen die Farbe"); }
    protected override Size MeasureOverride(Size a) => new(Spalten * Z, (_f.Count + Spalten - 1) / Spalten * Z);
    void Nimm(int i) { if (i < 0 || i >= _f.Count) return; Wahl = PixelSpiel.Zeichen[i + 1]; InvalidateVisual(); Gewaehlt?.Invoke(Wahl); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); var p = e.GetPosition(this); Nimm((int)(p.Y / Z) * Spalten + Math.Clamp((int)(p.X / Z), 0, Spalten - 1)); e.Handled = true; }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); var d = e.Key switch { Key.Left => -1, Key.Right => 1, Key.Up => -Spalten, Key.Down => Spalten, _ => 0 }; if (d == 0) return;
        Nimm(PixelSpiel.Zeichen.IndexOf(Wahl) - 1 + d); e.Handled = true;
    }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); InvalidateVisual(); }
    public override void Render(DrawingContext c)
    {
        for (var i = 0; i < _f.Count; i++) c.FillRectangle(new ImmutableSolidColorBrush(Color.Parse(_f[i])), new Rect(i % Spalten * Z + 1, i / Spalten * Z + 1, Z - 2, Z - 2));
        var w = PixelSpiel.Zeichen.IndexOf(Wahl) - 1; if (w < 0) return; var r = new Rect(w % Spalten * Z + 2, w / Spalten * Z + 2, Z - 4, Z - 4); PixelGrafik.Markiere(c, r);
        if (IsFocused) c.DrawRectangle(null, PixelGrafik.Rahmen, new Rect(Bounds.Size).Deflate(1));
    }
}

/// <summary>Kleine laufende Vorschau einer Animation.</summary>
public sealed class PixelVorschau : Control
{
    readonly PixelSpiel _s; readonly PixelBild _b; readonly Stopwatch _uhr = Stopwatch.StartNew(); DispatcherTimer? _t;
    public PixelVorschau(PixelSpiel s, PixelBild b) { _s = s; _b = b; Width = Height = 64; RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); AutomationProperties.SetName(this, "Vorschau der Animation"); }
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); if (_b.Bilder.Count > 1 && _b.Fps > 0) { _t = new DispatcherTimer(TimeSpan.FromMilliseconds(1000.0 / _b.Fps), DispatcherPriority.Background, (_, _) => InvalidateVisual()); _t.Start(); } }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); _t?.Stop(); _t = null; }
    public override void Render(DrawingContext c) { c.FillRectangle(PixelGrafik.Dunkel, new Rect(Bounds.Size)); c.DrawImage(PixelGrafik.Aus(_s, _b, (int)(_uhr.ElapsedMilliseconds * _b.Fps / 1000 % _b.Bilder.Count)), new Rect((64 - 2 * Math.Min(32, _b.W)) / 2, 64 - 2 * Math.Min(32, _b.H), 2 * _b.W, 2 * _b.H)); }
}

/// <summary>Spielfläche: rechnet in festen Schritten von 1/60 Sekunde mit <see cref="PixelLauf"/>, egal wie schnell der Bildschirm ist.</summary>
public sealed class PixelSpielFlaeche : Control
{
    public PixelLauf Lauf { get; private set; }
    readonly PixelDaten _d; readonly int _level; readonly WriteableBitmap _bmp = new(new PixelSize(320, 180), new Vector(96, 96), PixelFormat.Rgba8888, AlphaFormat.Unpremul);
    readonly byte[] _feld = new byte[57600]; readonly Pixmap _px = new(320, 180); readonly (byte R, byte G, byte B)[] _rgb; readonly HashSet<Key> _unten = []; readonly Stopwatch _uhr = new(); double _rest; DispatcherTimer? _timer; bool _ende;
    /// <summary>Tasten des Controllers (0, wenn keiner da ist).</summary>
    public Func<int>? Controller { get; init; }
    /// <summary>Aufgezeichnete Tasten statt Eingabe (gefundener Weg).</summary>
    public byte[]? Band { get; private set; }
    int _bandPos;
    public bool Angehalten { get; private set; }
    public Action? Zuende { get; set; }
    public Action? Schluss { get; set; }
    /// <summary>Meldet nach jedem Schritt, was klingt (Bits von <see cref="PixelTon.Ereignisse"/>). Der Ablauf hängt nie davon ab.</summary>
    public Action<int>? Ton { get; init; }
    /// <summary>Taste M.</summary>
    public Action? TonTaste { get; init; }
    /// <summary>Die Fläche ist wirklich weg, nicht nur neu eingehängt.</summary>
    public Action? Verlassen { get; init; }

    public PixelSpielFlaeche(PixelDaten d, int level = 0)
    {
        _d = d; _level = Math.Clamp(level, 0, d.Levels.Length - 1); _rgb = [.. d.Farben.Select(PixelExport.Rgb)]; Lauf = Neu(); Focusable = true; ClipToBounds = true; Zeichne();
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None); AutomationProperties.SetName(this, "Spielfläche. Pfeiltasten bewegen, Leertaste ist A, X ist B, P hält an, Escape beendet.");
    }
    PixelLauf Neu() { var l = new PixelLauf(_d); if (_level > 0) l.Lade(_level); return l; }
    public void NeuStarten() { Lauf = Neu(); Band = null; _ende = false; Angehalten = false; Zeichne(); InvalidateVisual(); }
    /// <summary>Von vorn mit aufgezeichneten Tasten.</summary>
    public void BandAb(byte[] band) { NeuStarten(); _bandPos = 0; Band = band; InvalidateVisual(); }
    public void Anhalten() { Angehalten = !Angehalten; InvalidateVisual(); }
    protected override Size MeasureOverride(Size a) { var w = double.IsInfinity(a.Width) ? 960 : a.Width; var h = double.IsInfinity(a.Height) ? w * 9 / 16 : Math.Min(a.Height, w * 9 / 16); return new(w, h); }
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e); _uhr.Restart(); _rest = 0;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(8), DispatcherPriority.Render, (_, _) => Uhr()); _timer.Start(); UiThread.Post(() => Focus(), DispatcherPriority.Input);
    }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); _timer?.Stop(); _timer = null; _unten.Clear(); UiThread.Post(() => { if (_timer is null) Verlassen?.Invoke(); }); }

    void Uhr()
    {
        _rest += _uhr.Elapsed.TotalSeconds * 60; _uhr.Restart();
        if (Angehalten || !IsFocused && Band is null) { _rest = 0; return; }
        var n = Math.Min((int)_rest, 5); _rest = _rest > 5 ? 0 : _rest - n; // nach einer Pause des Rechners nicht vorspulen
        if (n > 0) Schritte(n);
    }
    int Gedrueckt()
    {
        int T(int bit, params Key[] k) => k.Any(_unten.Contains) ? bit : 0;
        return T(1, Key.Left, Key.A) | T(2, Key.Right, Key.D) | T(4, Key.Up, Key.W) | T(8, Key.Down, Key.S) | T(16, Key.Space) | T(32, Key.X) | (Controller?.Invoke() ?? 0);
    }
    /// <summary>Rechnet n Schritte (öffentlich für Tests; ohne Angabe gelten Tastatur, Controller oder Band).</summary>
    public void Schritte(int n, int? tasten = null)
    {
        for (var i = 0; i < n && Lauf.Modus == 0; i++)
        {
            if (Band is { } b && _bandPos >= b.Length) Band = null;
            var lv = Lauf.Lv; Lauf.Schritt(tasten ?? (Band is { } q ? q[_bandPos++] : Gedrueckt()));
            if (PixelTon.Bits(Lauf.Klang, Lauf.Lv != lv) is var k && k != 0) Ton?.Invoke(k);
        }
        Zeichne(); InvalidateVisual();
        if (Lauf.Modus != 0 && !_ende) { _ende = true; Zuende?.Invoke(); }
    }
    void Zeichne()
    {
        Lauf.Male(_feld); for (var i = 0; i < 57600; i++) { var (r, g, b) = _rgb[_feld[i] - 1]; (_px.Px[i * 4], _px.Px[i * 4 + 1], _px.Px[i * 4 + 2], _px.Px[i * 4 + 3]) = (r, g, b, 255); }
        ComicDraw.Copy(_bmp, _px, 0, 0, 319, 179);
    }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        if (e.Key == Key.Escape) { Schluss?.Invoke(); e.Handled = true; }
        else if (e.Key == Key.P) { Anhalten(); e.Handled = true; }
        else if (e.Key == Key.M && TonTaste is not null) { TonTaste(); e.Handled = true; }
        else if (e.Key == Key.Enter) { if (Lauf.Modus != 0) NeuStarten(); e.Handled = true; }
        else if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down or Key.A or Key.D or Key.W or Key.S or Key.Space or Key.X) { _unten.Add(e.Key); e.Handled = true; }
    }
    protected override void OnKeyUp(KeyEventArgs e) { base.OnKeyUp(e); _unten.Remove(e.Key); }
    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); _unten.Clear(); InvalidateVisual(); }
    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); Focus(); e.Handled = true; }

    public override void Render(DrawingContext c)
    {
        var k = Math.Min(Bounds.Width / 320, Bounds.Height / 180); var r = new Rect((Bounds.Width - 320 * k) / 2, (Bounds.Height - 180 * k) / 2, 320 * k, 180 * k);
        c.DrawImage(_bmp, r);
        var t = Angehalten ? "Pause. P spielt weiter." : Band is not null ? "Trendo spielt den gefundenen Weg vor." : !IsFocused && Lauf.Modus == 0 ? "Hier klicken und losspielen." : "";
        if (t == "") return; var ft = PixelGrafik.Schrift(t, 15); var box = new Rect(r.Center.X - ft.Width / 2 - 12, r.Y + r.Height * 0.14, ft.Width + 24, ft.Height + 12);
        c.DrawRectangle(PixelGrafik.Schatten, null, new RoundedRect(box, 6)); c.DrawText(ft, new(box.X + 12, box.Y + 6));
    }
}

/// <summary>Controller über die Windows-Schnittstelle XInput. Nur Steuerkreuz und linker Stick (mit großer Totzone), A und B (oder X).</summary>
public sealed class PixelController
{
    [StructLayout(LayoutKind.Sequential)] struct Zustand { public uint Nummer; public ushort Knoepfe; public byte LT, RT; public short LX, LY, RX, RY; }
    [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint nr, out Zustand z);
    int _nr = -1, _warten; bool _fehlt;
    public bool Da => _nr >= 0;
    /// <summary>Knöpfe und linker Stick als Tastenzahl des Spiels.</summary>
    public static int Aus(ushort k, short lx, short ly)
    {
        const int tot = 12000; // Totzone gegen driftende Sticks
        return ((k & 4) != 0 || lx < -tot ? 1 : 0) | ((k & 8) != 0 || lx > tot ? 2 : 0) | ((k & 1) != 0 || ly > tot ? 4 : 0) | ((k & 2) != 0 || ly < -tot ? 8 : 0) | ((k & 0x1000) != 0 ? 16 : 0) | ((k & 0x6000) != 0 ? 32 : 0);
    }
    public int Tasten()
    {
        if (_fehlt || !OperatingSystem.IsWindows()) return 0;
        try
        {
            if (_nr >= 0) { if (XInputGetState((uint)_nr, out var z) == 0) return Aus(z.Knoepfe, z.LX, z.LY); _nr = -1; }
            if (_warten-- > 0) return 0; _warten = 120; // leere Plätze nur alle zwei Sekunden abfragen
            for (var i = 0; i < 4; i++) if (XInputGetState((uint)i, out _) == 0) { _nr = i; break; }
            return 0;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { _fehlt = true; return 0; } // Windows ohne XInput: Tastatur bleibt
    }
}
