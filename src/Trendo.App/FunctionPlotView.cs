using System.Globalization;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>Ein sichtbares Objekt der Graphfläche mit Farbe.</summary>
public sealed record PlotObjekt(string Name, string Art, GraphWert Wert, Color Farbe);

/// <summary>Ausschnitt der Graphfläche: x-Bereich, Mitte der y-Achse und Maßstab (y-Einheiten je x-Einheit bei gleicher Pixelzahl; 1 = unverzerrt).</summary>
public readonly record struct PlotBlick(double X0, double X1, double YMitte, double Skala)
{
    public bool Gueltig => double.IsFinite(X0) && double.IsFinite(X1) && X1 - X0 is > 1e-9 and < 1e9 && Math.Abs(X0) < 1e9 && Math.Abs(X1) < 1e9 && double.IsFinite(YMitte) && Math.Abs(YMitte) < 1e12 && Skala is > 1e-9 and < 1e9;
}

/// <summary>T-0829c: interaktive Graphfläche des Mathe-Helfers. Ziehen verschiebt, das Mausrad zoomt zum Mauszeiger (Umschalt: nur waagerecht, Strg: nur senkrecht),
/// Punkte lassen sich ziehen, zur gewählten Funktion stehen Nullstellen, Extrema, Polstellen und Schnittpunkte direkt an der Kurve.</summary>
public sealed class FunctionPlotView : Control, IWorkSurface
{
    public string WorkSurfaceKind => "Graphfläche mit Funktionen und Punkten";

    public IReadOnlyList<PlotObjekt> Objekte { get; private set; } = [];
    public string? Gewaehlt { get; set; }
    public PlotBlick Blick { get; private set; } = new(-10, 10, 0, 1);
    /// <summary>Ausschnitt, auf den „Start“ und Pos1 zurückspringen.</summary>
    public PlotBlick StartBlick { get; set; } = new(-10, 10, 0, 1);
    public Color Grund { get; set; } = Color.Parse("#14161A");
    public Color Schrift { get; set; } = Color.Parse("#ECEDEF");
    public Color Gedaempft { get; set; } = Color.Parse("#A3A6AD");

    /// <summary>Punkt verschoben: Name, neue Koordinaten, fertig (losgelassen) oder nur Vorschau.</summary>
    public Action<string, double, double, bool>? PunktBewegt;
    /// <summary>Objekt angeklickt (null: leere Fläche).</summary>
    public Action<string?>? Gewaehltes;
    public Action<PlotBlick>? BlickGeaendert;
    public Action<string>? Entfernen;

    /// <summary>Abgelesene Stellen der gewählten Funktion und Schnittpunkte mit den anderen sichtbaren Funktionen im Ausschnitt.</summary>
    public IReadOnlyList<(Stelle S, string Mit)> Stellen { get; private set; } = [];

    /// <summary>Gefundene Stellen der gewählten Funktion, die wegen der Menge nicht in <see cref="Stellen"/> stehen.</summary>
    public int Weitere { get; private set; }
    /// <summary>Satz für die Liste „Ablesen“, wenn noch gerechnet wird oder nicht alles untersucht werden konnte; sonst leer.</summary>
    public string Hinweis { get; private set; } = "";
    /// <summary>Im Hintergrund wird noch untersucht.</summary>
    public bool Rechnet { get; private set; }
    /// <summary>Neue abgelesene Stellen oder neuer Hinweis.</summary>
    public Action? Abgelesen;

    /// <summary>Fertige Linien je Funktion mit dem Schlüssel des Terms. Solange ein neuer Ausschnitt gerechnet wird, steht die vorige Linie an ihrer richtigen Stelle.</summary>
    readonly Dictionary<string, (string Schluessel, Kurvenbild Bild)> _bilder = [];
    readonly Dictionary<string, (Kurvenbild Bild, PlotBlick Blick, Size Groesse, int Nr, StreamGeometry Geo, Point? Name)> _linien = [];
    CancellationTokenSource? _stopp; Task _arbeit = Task.CompletedTask; int _lauf; bool? _da; TaskCompletionSource? _fertig;
    string _zuletzt = "";
    Point? _ziehAb; PlotBlick _ziehBlick; string? _punkt; bool _bewegt; (double X, double Y) _punktNeu; Point? _maus; bool _tastatur;

    public FunctionPlotView()
    {
        Focusable = true; ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross);
    }

    public void Zeige(IReadOnlyList<PlotObjekt> objekte, string? gewaehlt) { Objekte = objekte; Gewaehlt = gewaehlt; Lesen(); InvalidateVisual(); }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); _da = true; Lesen(); }
    /// <summary>Dokument gewechselt oder geschlossen: Die Arbeit im Hintergrund endet, ein spätes Ergebnis kommt nirgends mehr an.</summary>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); _da = false; Anhalten(); }

    public void Anhalten() { _lauf++; _stopp?.Cancel(); _stopp = null; Rechnet = false; _fertig?.TrySetResult(); _fertig = null; }

    /// <summary>Endet, wenn zum aktuellen Ausschnitt nichts mehr im Hintergrund gerechnet wird.</summary>
    public Task FertigAsync() => Rechnet ? (_fertig ??= new(TaskCreationOptions.RunContinuationsAsynchronously)).Task : Task.CompletedTask;

    public void SetzeBlick(PlotBlick b, bool melden = true)
    {
        if (!b.Gueltig) return;
        Blick = b; Lesen(); InvalidateVisual(); if (melden) BlickGeaendert?.Invoke(b);
    }

    // ---------- Umrechnen ----------
    double W => Math.Max(1, Bounds.Width);
    double Ho => Math.Max(1, Bounds.Height);
    double Ex => (Blick.X1 - Blick.X0) / W;            // x-Einheiten je Pixel
    double Ey => Ex * Blick.Skala;                      // y-Einheiten je Pixel
    public double Y0 => Blick.YMitte - Ey * Ho / 2;
    public double Y1 => Blick.YMitte + Ey * Ho / 2;
    public Point Pixel(double x, double y) => new((x - Blick.X0) / Ex, (Y1 - y) / Ey);
    public (double X, double Y) Welt(Point p) => (Blick.X0 + p.X * Ex, Y1 - p.Y * Ey);

    /// <summary>Vergrößern um den Punkt <paramref name="um"/> (Pixel): Die Stelle unter dem Mauszeiger bleibt stehen.</summary>
    public void Zoom(double faktor, Point um, bool nurX = false, bool nurY = false)
    {
        var (x, y) = Welt(um); double ex = nurY ? Ex : Ex / faktor, ey = nurX ? Ey : Ey / faktor;
        var x0 = x - um.X * ex; var y1 = y + um.Y * ey;
        SetzeBlick(new(x0, x0 + ex * W, y1 - ey * Ho / 2, ey / ex));
    }

    public void Verschiebe(double dxPixel, double dyPixel) => SetzeBlick(Blick with { X0 = Blick.X0 + dxPixel * Ex, X1 = Blick.X1 + dxPixel * Ex, YMitte = Blick.YMitte - dyPixel * Ey });

    /// <summary>Ausschnitt so wählen, dass Punkte, Figuren und die abgelesenen Stellen aller Funktionen hineinpassen.</summary>
    public void AllesZeigen()
    {
        var p = new List<(double X, double Y)> { (0, 0) };
        foreach (var o in Objekte)
        {
            if (o.Wert.Punkt is { } q) p.Add(q);
            foreach (var e in o.Wert.Ecken) { p.Add((e.X - o.Wert.Radius, e.Y - o.Wert.Radius)); p.Add((e.X + o.Wert.Radius, e.Y + o.Wert.Radius)); }
        }
        var l = Auftraege(); var paare = new List<(Kurvenauftrag A, Kurvenauftrag B)>();
        for (var i = 1; i < l.Count; i++) for (var j = l.Count <= 8 ? 0 : i - 1; j < i; j++) paare.Add(l.Count <= 8 ? (l[j], l[i]) : (l[0], l[i])); // viele Funktionen: nur Schnittpunkte mit der ersten (gewählten)
        List<(double X, double Y)> Suchen(CancellationToken stopp)
        {
            var r = new List<(double X, double Y)>();
            try
            {
                using var zeit = Rechenzeit.Grenze(PlotRechner.Zeit / 2, stopp);
                foreach (var a in l) foreach (var s in PlotRechner.Untersuche(a.Term, -50, 50).Stellen.Where(s => s.Art is not ("rand" or "unsicher")).OrderBy(s => Math.Abs(s.X)).Take(5)) r.Add((s.X, double.IsFinite(s.Y) ? s.Y : 0));
                foreach (var (a, b) in paare) foreach (var s in PlotRechner.Schnitt(a, b, -50, 50).OrderBy(s => Math.Abs(s.X)).Take(4)) r.Add((s.X, s.Y));
            }
            catch (OperationCanceledException) { } // was bis dahin gefunden ist, gilt
            return r;
        }
        if (Klein(l)) { p.AddRange(Suchen(default)); Einpassen(p); return; }
        Anhalten(); var lauf = _lauf; var quelle = _stopp = new(); var wartet = _arbeit; Melden(true, "Sucht den passenden Ausschnitt …");
        _arbeit = Task.Run(async () =>
        {
            await wartet; var r = Suchen(quelle.Token);
            Dispatcher.UIThread.Post(() => { if (lauf != _lauf) return; _zuletzt = ""; p.AddRange(r); Einpassen(p); if (lauf == _lauf) Lesen(); });
        });
    }

    void Einpassen(List<(double X, double Y)> p)
    {
        double x0 = p.Min(a => a.X), x1 = p.Max(a => a.X), y0 = p.Min(a => a.Y), y1 = p.Max(a => a.Y);
        double bx = Math.Max(4, (x1 - x0) * 1.3), by = Math.Max(4, (y1 - y0) * 1.3), m = (x0 + x1) / 2;
        // gleicher Maßstab, solange beide Richtungen ähnlich groß sind; sonst wird y gestaucht, damit die Kurve zu sehen ist
        var skala = by / Ho / (bx / W); if (skala < 1) { bx = by / Ho * W; skala = 1; } else if (skala < 4) { bx *= skala; skala = 1; }
        SetzeBlick(new(m - bx / 2, m + bx / 2, (y0 + y1) / 2, skala));
    }

    // ---------- Ablesen ----------
    /// <summary>Sichtbare Funktionen, die gewählte zuerst.</summary>
    List<Kurvenauftrag> Auftraege() => [.. Objekte.Where(o => o.Wert is { Term: not null, F: not null }).OrderBy(o => o.Name == Gewaehlt ? 0 : 1).Select(o => new Kurvenauftrag(o.Name, o.Wert.Term!, o.Wert.F!))];

    /// <summary>Wenige kleine Terme rechnet die Oberfläche selbst (dann folgt die Kurve dem Ziehen ohne Verzug), alles andere der Hintergrund.</summary>
    static bool Klein(List<Kurvenauftrag> l) => l.Count <= 6 && l.Sum(a => a.Term.Groesse) <= 160;

    int Abschnitte => W <= 500 ? 1000 : W <= 1000 ? 2000 : 4000;

    void Melden(bool rechnet, string hinweis) { Rechnet = rechnet; Hinweis = hinweis; if (!rechnet) { _fertig?.TrySetResult(); _fertig = null; } InvalidateVisual(); Abgelesen?.Invoke(); }

    /// <summary>Linien und Stellen zum aktuellen Stand holen: aus dem Zwischenspeicher, kurz selbst gerechnet oder im Hintergrund mit gemeinsamer Zeitgrenze.</summary>
    void Lesen()
    {
        if (_da == false || _da is null && Bounds.Width < 1) return; // abgelöst oder noch ohne Größe: gerechnet wird beim Anzeigen
        var l = Auftraege(); var (blick, n) = (Blick, Abschnitte); var (von, bis) = PlotRechner.Bereich(blick); var mitWahl = l.Count > 0 && l[0].Name == Gewaehlt;
        var stand = $"{blick}|{n}|{Gewaehlt}|{string.Join("|", l.Select(a => a.Name + a.Schluessel))}"; if (stand == _zuletzt && Rechnet) return; // dieselbe Arbeit läuft schon
        Anhalten(); _zuletzt = stand; var lauf = _lauf;
        foreach (var k in _bilder.Keys.Where(k => l.All(a => a.Name != k || a.Schluessel != _bilder[k].Schluessel)).ToList()) _bilder.Remove(k);
        var fehlt = false; var schnitte = new List<(Stelle, string)>(); Untersuchung? eigene = null;
        void Zeigen()
        {
            var alle = (eigene?.Stellen ?? []).Where(s => s.X >= blick.X0 - 1e-9 && s.X <= blick.X1 + 1e-9).Select(s => (s, "")).Concat(schnitte.Where(s => s.Item1.X >= blick.X0 && s.Item1.X <= blick.X1)).ToList();
            Stellen = alle; Weitere = eigene?.WeitereBei.Count(x => x >= blick.X0 && x <= blick.X1) ?? 0; InvalidateVisual();
        }
        // 1. was schon gerechnet ist, steht sofort da
        foreach (var a in l) if (PlotRechner.Vorhanden(a, blick, n) is { } b) _bilder[a.Name] = (a.Schluessel, b); else fehlt = true;
        if (mitWahl) { eigene = PlotRechner.Vorhanden(l[0].Term, blick); foreach (var a in l.Skip(1)) if (PlotRechner.Vorhanden(l[0], a, blick) is { } s) schnitte.AddRange(s.Select(x => (x, a.Name))); else fehlt = true; }
        // 2. Kleines rechnet die Oberfläche selbst, höchstens 60 ms
        if (fehlt && Klein(l))
            try
            {
                using var zeit = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(60)); var neu = new List<(Stelle, string)>();
                foreach (var a in l) _bilder[a.Name] = (a.Schluessel, PlotRechner.Bild(a, blick, n));
                if (mitWahl) { eigene = PlotRechner.Untersuche(l[0].Term, von, bis); foreach (var a in l.Skip(1)) neu.AddRange(PlotRechner.Schnitt(l[0], a, von, bis).Select(x => (x, a.Name))); schnitte = neu; }
                fehlt = false;
            }
            catch (OperationCanceledException) { }
        Zeigen(); if (!fehlt) { Melden(false, eigene?.Hinweis ?? ""); return; }
        // 3. der Rest im Hintergrund, Funktion für Funktion; es rechnet immer nur ein Auftrag je Graphfläche
        var quelle = _stopp = new(); var stopp = quelle.Token; var wartet = _arbeit; Melden(true, "Wird untersucht …");
        void An(Action a) => Dispatcher.UIThread.Post(() => { if (lauf == _lauf) a(); });
        _arbeit = Task.Run(async () =>
        {
            await wartet; var offen = new List<string>(); string? fehler = null;
            try
            {
                var ende = DateTime.UtcNow + PlotRechner.Zeit; TimeSpan Rest() => ende - DateTime.UtcNow is { Ticks: > 0 } r ? r : TimeSpan.Zero;
                foreach (var a in l)
                {
                    Kurvenbild? b = null;
                    try { using var zeit = Rechenzeit.Grenze(Rest(), stopp); b = PlotRechner.Bild(a, blick, n); }
                    catch (OperationCanceledException) when (!stopp.IsCancellationRequested)
                    {
                        offen.Add(a.Name); try { using var zeit = Rechenzeit.Grenze(TimeSpan.FromMilliseconds(300), stopp); b = PlotRechner.Bild(a, blick, n, untersuchen: false); } catch (OperationCanceledException) when (!stopp.IsCancellationRequested) { }
                    }
                    if (b is not null) An(() => { _bilder[a.Name] = (a.Schluessel, b); if (mitWahl && a == l[0]) { eigene = b.U; Zeigen(); Abgelesen?.Invoke(); } else InvalidateVisual(); });
                }
                if (mitWahl)
                {
                    var neu = new List<(Stelle, string)>();
                    foreach (var a in l.Skip(1))
                        try { using var zeit = Rechenzeit.Grenze(Rest(), stopp); neu.AddRange(PlotRechner.Schnitt(l[0], a, von, bis).Select(x => (x, a.Name))); }
                        catch (OperationCanceledException) when (!stopp.IsCancellationRequested) { if (!offen.Contains(a.Name)) offen.Add(a.Name); }
                    An(() => { schnitte = neu; Zeigen(); });
                }
            }
            catch (OperationCanceledException) { return; } // Ausschnitt geändert oder Dokument geschlossen
            catch (Exception ex) when (ex is ArithmeticException or ArgumentException or InvalidOperationException) { fehler = ex.Message; }
            An(() => Melden(false, fehler is not null ? "Nicht alles untersucht: " + fehler
                : offen.Count > 0 ? $"Nicht alles untersucht: Für {string.Join(", ", offen.Take(6))}{(offen.Count > 6 ? $" und {offen.Count - 6} weitere" : "")} reichte die Zeit nicht. Blende Funktionen aus oder zoome hinein." : eigene?.Hinweis ?? ""));
        });
    }

    // ---------- Zeichnen ----------
    static readonly Typeface Satz = new("Segoe UI, Inter, DejaVu Sans");
    FormattedText T(string s, double gr, IBrush b, bool fett = false) => new(s, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, fett ? new Typeface(Satz.FontFamily, weight: FontWeight.SemiBold) : Satz, gr, b);

    static double Schoen(double roh)
    {
        if (!(roh > 0) || !double.IsFinite(roh)) return 1;
        var e = Math.Pow(10, Math.Floor(Math.Log10(roh))); var f = roh / e;
        return (f < 1.5 ? 1 : f < 3.5 ? 2 : f < 7.5 ? 5 : 10) * e;
    }

    /// <summary>Abstand der beschrifteten Gitterlinien (x, y).</summary>
    public (double X, double Y) Raster => (Schoen(Ex * 80), Schoen(Ey * 60));

    static string Skalentext(double v, double schritt)
    {
        var n = Math.Max(0, (int)Math.Ceiling(-Math.Log10(schritt) - 1e-9)); v = Math.Round(v / schritt) * schritt; if (v == 0) v = 0;
        return (Math.Abs(v) >= 1e6 || schritt < 1e-5 ? v.ToString("0.###E+0", CultureInfo.GetCultureInfo("de-DE")) : v.ToString("F" + Math.Min(n, 6), CultureInfo.GetCultureInfo("de-DE"))).Replace('-', '−');
    }

    readonly List<Rect> _namen = [];
    public override void Render(DrawingContext g)
    {
        _namen.Clear(); g.FillRectangle(new SolidColorBrush(Grund), new Rect(Bounds.Size));
        var fein = new Pen(new SolidColorBrush(Schrift, 0.06)); var grob = new Pen(new SolidColorBrush(Schrift, 0.14)); var achse = new Pen(new SolidColorBrush(Schrift, 0.75), 1.3);
        var schrift = new SolidColorBrush(Gedaempft); var (rx, ry) = Raster; double y0 = Y0, y1 = Y1;
        void Linien(double von, double bis, double s, bool senkrecht, Pen p)
        {
            for (var i = Math.Ceiling(von / s); i * s <= bis && i - Math.Ceiling(von / s) < 400; i++)
                if (senkrecht) { var x = Math.Round(Pixel(i * s, 0).X) + 0.5; g.DrawLine(p, new(x, 0), new(x, Ho)); } else { var y = Math.Round(Pixel(0, i * s).Y) + 0.5; g.DrawLine(p, new(0, y), new(W, y)); }
        }
        Linien(Blick.X0, Blick.X1, rx / 5, true, fein); Linien(y0, y1, ry / 5, false, fein);
        Linien(Blick.X0, Blick.X1, rx, true, grob); Linien(y0, y1, ry, false, grob);

        foreach (var o in Objekte.Where(o => o.Art == "figur")) Figur(g, o);
        var n = 0; foreach (var o in Objekte.Where(o => o.Art == "funktion")) Kurve(g, o, n++);

        // Achsen mit Zahlen: am Rand festgehalten, wenn die Achse außerhalb liegt
        var o0 = Pixel(0, 0);
        if (o0.X >= 0 && o0.X <= W) g.DrawLine(achse, new(o0.X, 0), new(o0.X, Ho));
        if (o0.Y >= 0 && o0.Y <= Ho) g.DrawLine(achse, new(0, o0.Y), new(W, o0.Y));
        var zeileY = Math.Clamp(o0.Y + 3, 2, Ho - 17); var spalteX = Math.Clamp(o0.X - 5, 34, W - 4);
        void Zahl(string s, Point an, bool rechts)
        {
            var f = T(s, 11, schrift); var p = rechts ? new Point(Math.Max(2, an.X - f.Width), an.Y - f.Height / 2) : new Point(an.X - f.Width / 2, an.Y);
            if (p.X < 0 || p.X + f.Width > W || p.Y < 0 || p.Y + f.Height > Ho) return;
            g.FillRectangle(new SolidColorBrush(Grund, 0.72), new Rect(p.X - 1, p.Y, f.Width + 2, f.Height)); g.DrawText(f, p);
        }
        for (var i = Math.Ceiling(Blick.X0 / rx); i * rx <= Blick.X1; i++) if (i != 0) Zahl(Skalentext(i * rx, rx), new(Pixel(i * rx, 0).X, zeileY), false);
        for (var i = Math.Ceiling(y0 / ry); i * ry <= y1; i++) if (i != 0) Zahl(Skalentext(i * ry, ry), new(spalteX, Pixel(0, i * ry).Y), true);
        if (o0.X is > 14 && o0.X < W && o0.Y > 0 && o0.Y < Ho - 16) Zahl("0", new(o0.X - 4, o0.Y + 10), true);

        Marken(g);
        foreach (var o in Objekte) if (o.Wert.Punkt is { } p) Punkt(g, o, p);
        Ablesen(g);
        if (Rechnet || Hinweis.StartsWith("Nicht alles", StringComparison.Ordinal))
        {
            var t = T(Rechnet ? Hinweis : "Nicht alles untersucht", 11.5, schrift); var r = new Rect(8, Ho - t.Height - 10, t.Width + 12, t.Height + 4); g.DrawRectangle(new SolidColorBrush(Grund, 0.92), null, new RoundedRect(r, 4)); g.DrawText(t, new(r.X + 6, r.Y + 2));
        }
        if (IsFocused && _tastatur) g.DrawRectangle(new Pen(new SolidColorBrush(Schrift, 0.9), 2), new Rect(1, 1, W - 2, Ho - 2));
    }

    void Figur(DrawingContext g, PlotObjekt o)
    {
        if (o.Wert.Fehler is not null || o.Wert.Ecken.Count == 0) return;
        var pen = new Pen(new SolidColorBrush(o.Farbe), o.Name == Gewaehlt ? 3 : 2); var e = o.Wert.Ecken.Select(p => Pixel(p.X, p.Y)).ToList(); Point beschr;
        switch (o.Wert.Figur)
        {
            case "kreis":
                g.DrawEllipse(new SolidColorBrush(o.Farbe, 0.10), pen, e[0], o.Wert.Radius / Ex, o.Wert.Radius / Ey); beschr = e[0] + new Point(o.Wert.Radius / Ex * 0.72, -o.Wert.Radius / Ey * 0.72); break;
            case "strecke": g.DrawLine(pen, e[0], e[1]); beschr = (e[0] + e[1]) / 2; break;
            case "gerade":
                { // bis weit über den Rand verlängern
                    double dx = e[1].X - e[0].X, dy = e[1].Y - e[0].Y, l = Math.Sqrt(dx * dx + dy * dy); if (!(l > 1e-6)) return;
                    var k = (W + Ho) * 2 / l + Math.Max(Math.Abs(e[0].X), Math.Abs(e[0].Y)) / l; if (k > 1e7) return;
                    g.DrawLine(pen, new(e[0].X - dx * k, e[0].Y - dy * k), new(e[0].X + dx * k, e[0].Y + dy * k)); beschr = (e[0] + e[1]) / 2; break;
                }
            default:
                {
                    var geo = new StreamGeometry(); using (var c = geo.Open()) { c.BeginFigure(e[0], true); foreach (var p in e.Skip(1)) c.LineTo(p); c.EndFigure(true); }
                    g.DrawGeometry(new SolidColorBrush(o.Farbe, 0.14), pen, geo); beschr = new(e.Average(p => p.X), e.Average(p => p.Y)); break;
                }
        }
        g.DrawText(T(o.Name, 13, new SolidColorBrush(o.Farbe), true), beschr + new Point(6, -18));
    }

    void Kurve(DrawingContext g, PlotObjekt o, int nr)
    {
        if (!_bilder.TryGetValue(o.Name, out var eintrag)) return; var bild = eintrag.Bild;
        var farbe = new SolidColorBrush(o.Farbe); var dick = o.Name == Gewaehlt ? 3.2 : 2.2; var pen = new Pen(farbe, dick, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        if (!_linien.TryGetValue(o.Name, out var l) || !ReferenceEquals(l.Bild, bild) || l.Blick != Blick || l.Groesse != Bounds.Size || l.Nr != nr) { var (neu, name) = Linie(bild, nr); _linien[o.Name] = l = (bild, Blick, Bounds.Size, nr, neu, name); }
        g.DrawGeometry(null, pen, l.Geo); var beschr = l.Name;
        var asym = new Pen(new SolidColorBrush(o.Farbe, 0.55), 1.2, new DashStyle([5, 4], 0));
        foreach (var s in bild.U?.Stellen ?? [])
        {
            if (s.Art is "polstelle" or "randpol") { var x = Pixel(s.X, 0).X; g.DrawLine(asym, new(x, 0), new(x, Ho)); } // nur wo die Kurve ins Unbegrenzte geht; ein Sprung bekommt keine Linie
            else if (s.Art == "luecke") g.DrawEllipse(new SolidColorBrush(Grund), new Pen(farbe, 2), Pixel(s.X, s.Y), 4.5, 4.5);
        }
        if (beschr is { } q)
        {
            var t = T(o.Name, 14, farbe, true); var p = new Point(Math.Min(W - t.Width - 4, q.X + 6), Math.Clamp(q.Y - 22, 4, Math.Max(4, Ho - t.Height - 4))); var feld = new Rect(p.X - 2, p.Y, t.Width + 4, t.Height);
            for (var i = 0; i < 6 && _namen.Any(r => r.Intersects(feld)); i++) feld = feld.Translate(new Vector(0, t.Height + 1)); // Namen nie übereinander
            p = new Point(feld.X + 2, feld.Y); _namen.Add(feld);
            g.FillRectangle(new SolidColorBrush(Grund, 0.7), feld); g.DrawText(t, p);
        }
    }

    /// <summary>Linie in Pixeln aus den fertigen Abtastpunkten; NaN trennt. Punkte, die auf der Verbindung ihrer Nachbarn liegen, fallen weg.</summary>
    (StreamGeometry, Point?) Linie(Kurvenbild bild, int nr)
    {
        double y0 = Y0, y1 = Y1, sp = y1 - y0; var geo = new StreamGeometry(); Point? beschr = null;
        using (var c = geo.Open())
        {
            var offen = false; double letzt = double.NaN; Point an = default, wart = default, vor = default; var wartet = false;
            void Ende() { if (!offen) return; if (wartet) c.LineTo(wart); c.EndFigure(false); offen = wartet = false; }
            void Strich(Point p)
            {
                if (wartet)
                {
                    var d = p - an; var lg = Math.Sqrt(d.X * d.X + d.Y * d.Y); var ab = lg < 1e-9 ? double.MaxValue : Math.Abs(d.X * (wart.Y - an.Y) - d.Y * (wart.X - an.X)) / lg;
                    if (ab > 0.05 || lg > 24 || (wart.Y - an.Y) * (p.Y - wart.Y) < 0) { c.LineTo(wart); an = wart; }
                }
                wart = p; wartet = true;
            }
            for (var i = 0; i < bild.Xs.Length; i++)
            {
                double x = bild.Xs[i], y = bild.Ys[i];
                if (!double.IsFinite(y)) { Ende(); letzt = y; continue; }
                if (bild.U is null && double.IsFinite(letzt) && Math.Abs(y - letzt) > sp / 3) { Ende(); letzt = double.NaN; } // nicht untersucht: keine Verbindung über einen möglichen Sprung behaupten
                var weit = y > y1 + sp * 2 || y < y0 - sp * 2; var p = Pixel(x, Math.Clamp(y, y0 - sp * 2, y1 + sp * 2));
                if (weit && (!double.IsFinite(letzt) || letzt > y1 + sp * 2 || letzt < y0 - sp * 2)) { Ende(); letzt = y; vor = p; continue; }
                if (!offen) { offen = true; wartet = false; if (double.IsFinite(letzt)) { c.BeginFigure(vor, false); an = vor; Strich(p); } else { c.BeginFigure(p, false); an = p; } } else Strich(p); // von weit außerhalb kommend: ab dort zeichnen
                letzt = y;
                if (p.Y > 24 && p.Y < Ho - 24 && p.X > W * 0.12 && p.X < W * (0.93 - 0.05 * (nr % 4))) beschr = p;
            }
            Ende();
        }
        return (geo, beschr);
    }

    /// <summary>Nullstellen, Extrema, Achsen- und Schnittpunkte der gewählten Funktion als kleine Marken; beschriftet, solange es übersichtlich bleibt.</summary>
    void Marken(DrawingContext g)
    {
        if (Objekte.FirstOrDefault(o => o.Name == Gewaehlt) is not { } o) return;
        var farbe = new SolidColorBrush(o.Farbe); var text = new SolidColorBrush(Schrift); var sicht = Stellen.Where(s => double.IsFinite(s.S.Y) && s.S.Art is not "rand").Select(s => (s.S, P: Pixel(s.S.X, s.S.Y))).Where(s => s.P.X >= 0 && s.P.X <= W && s.P.Y >= 0 && s.P.Y <= Ho).ToList();
        var belegt = new List<Rect>();
        foreach (var (s, p) in sicht)
        {
            if (s.Art != "luecke") g.DrawEllipse(farbe, new Pen(new SolidColorBrush(Grund), 1.5), p, 4.5, 4.5);
            if (sicht.Count > 14) continue;
            var kurz = s.Art switch { "nullstelle" => "Nullstelle ", "hochpunkt" => "Hochpunkt ", "tiefpunkt" => "Tiefpunkt ", "schnittpunkt" => "Schnittpunkt ", "luecke" => "Lücke ", _ => "" };
            var t = T($"{kurz}({s.XText} | {s.YText})", 11.5, text);
            foreach (var an in new[] { new Point(p.X + 8, p.Y - 20), new(p.X + 8, p.Y + 6), new(p.X - t.Width - 8, p.Y - 20), new(p.X - t.Width - 8, p.Y + 6) })
            {
                var r = new Rect(an, new Size(t.Width + 4, t.Height)); if (r.X < 2 || r.Right > W - 2 || r.Y < 2 || r.Bottom > Ho - 2 || belegt.Any(b => b.Intersects(r))) continue;
                belegt.Add(r); g.FillRectangle(new SolidColorBrush(Grund, 0.82), r); g.DrawText(t, an + new Point(2, 0)); break;
            }
        }
    }

    void Punkt(DrawingContext g, PlotObjekt o, (double X, double Y) w)
    {
        if (_punkt == o.Name && _bewegt) w = _punktNeu;
        var p = Pixel(w.X, w.Y); if (p.X < -20 || p.X > W + 20 || p.Y < -20 || p.Y > Ho + 20) return;
        var b = new SolidColorBrush(o.Farbe); if (o.Name == Gewaehlt || _punkt == o.Name) g.DrawEllipse(new SolidColorBrush(o.Farbe, 0.28), null, p, 12, 12);
        g.DrawEllipse(b, new Pen(new SolidColorBrush(Grund), 1.5), p, 6, 6);
        var t = T(o.Name == Gewaehlt || _punkt == o.Name ? $"{o.Name} ({GraphWelt.Rund(w.X)} | {GraphWelt.Rund(w.Y)})" : o.Name, 13, b, true);
        var an = new Point(Math.Min(p.X + 9, W - t.Width - 3), Math.Max(2, p.Y - 22)); g.FillRectangle(new SolidColorBrush(Grund, 0.7), new Rect(an, new Size(t.Width, t.Height))); g.DrawText(t, an);
    }

    /// <summary>Wert der Funktion unter dem Mauszeiger.</summary>
    void Ablesen(DrawingContext g)
    {
        if (_maus is not { } m || _ziehAb is not null || FunktionBei(m) is not { Wert.F: { } f } o) return;
        var (x, _) = Welt(m); var y = f(x); if (!double.IsFinite(y)) return;
        var p = Pixel(x, y); g.DrawEllipse(new SolidColorBrush(Schrift), new Pen(new SolidColorBrush(o.Farbe), 2), p, 4, 4);
        var t = T($"{o.Name}({GraphWelt.Rund(x)}) = {GraphWelt.Rund(y)}", 12, new SolidColorBrush(Schrift));
        var an = new Point(Math.Clamp(p.X + 12, 4, Math.Max(4, W - t.Width - 12)), Math.Clamp(p.Y + 10, 4, Math.Max(4, Ho - t.Height - 10)));
        g.DrawRectangle(new SolidColorBrush(Grund, 0.94), new Pen(new SolidColorBrush(o.Farbe, 0.8)), new RoundedRect(new Rect(an.X - 6, an.Y - 4, t.Width + 12, t.Height + 8), 5)); g.DrawText(t, an);
    }

    // ---------- Treffer ----------
    PlotObjekt? PunktBei(Point m) => Objekte.Where(o => o.Wert.Punkt is not null).Select(o => (o, D: Abstand(Pixel(o.Wert.Punkt!.Value.X, o.Wert.Punkt!.Value.Y), m))).Where(t => t.D <= 13).OrderBy(t => t.D).Select(t => t.o).FirstOrDefault();

    PlotObjekt? FunktionBei(Point m)
    {
        PlotObjekt? best = null; var min = 14.0;
        foreach (var o in Objekte)
            if (o.Wert.F is { } f)
                for (var dx = -6; dx <= 6; dx += 2) { var x = Blick.X0 + (m.X + dx) * Ex; var y = f(x); if (double.IsFinite(y) && Abstand(Pixel(x, y), m) is var d && d < min) { min = d; best = o; } }
        return best;
    }

    PlotObjekt? FigurBei(Point m)
    {
        foreach (var o in Objekte)
        {
            if (o.Art != "figur" || o.Wert.Ecken.Count == 0) continue;
            var e = o.Wert.Ecken.Select(p => Pixel(p.X, p.Y)).ToList();
            if (o.Wert.Figur == "kreis") { var (x, y) = Welt(m); if (Math.Abs(Math.Sqrt(Math.Pow(x - o.Wert.Ecken[0].X, 2) + Math.Pow(y - o.Wert.Ecken[0].Y, 2)) - o.Wert.Radius) / Math.Max(Ex, Ey) < 9) return o; continue; }
            for (var i = 0; i < (o.Wert.Figur == "vieleck" ? e.Count : 1); i++)
            {
                Point a = e[i], d = e[(i + 1) % e.Count] - a; var l = d.X * d.X + d.Y * d.Y; var t = l < 1e-9 ? 0 : ((m.X - a.X) * d.X + (m.Y - a.Y) * d.Y) / l;
                if (o.Wert.Figur != "gerade") t = Math.Clamp(t, 0, 1);
                if (Abstand(a + d * t, m) < 9) return o;
            }
        }
        return null;
    }

    static double Abstand(Point a, Point b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    static bool Ziehbar(PlotObjekt o) => o.Wert.Punkt is not null && (o.Wert.Frei || o.Wert.AufKurve.Length > 0);

    /// <summary>Neue Lage eines gezogenen Punkts: auf ein Zwanzigstel des Gitters gerundet, rastet an Gitterlinien ein; Punkte auf einer Kurve bleiben auf ihr.</summary>
    (double X, double Y)? Lage(PlotObjekt o, double x, double y)
    {
        static double R(double v, double raster, double jePixel) { var linie = Math.Round(v / (raster / 5)) * (raster / 5); var s = raster / 20; return Math.Round(Math.Abs(v - linie) / jePixel < 5 ? linie : Math.Round(v / s) * s, 9); }
        var (rx, ry) = Raster; x = R(x, rx, Ex);
        if (o.Wert.AufKurve.Length > 0) { if (Objekte.FirstOrDefault(k => k.Name == o.Wert.AufKurve)?.Wert.F is not { } f) return null; y = f(x); return double.IsFinite(y) ? (x, y) : null; }
        return (x, R(y, ry, Ey));
    }

    // ---------- Maus und Tastatur ----------
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); _tastatur = false; Focus(); var p = e.GetCurrentPoint(this); if (!p.Properties.IsLeftButtonPressed && !p.Properties.IsMiddleButtonPressed) return;
        _ziehAb = p.Position; _ziehBlick = Blick; _bewegt = false; _punkt = p.Properties.IsLeftButtonPressed && PunktBei(p.Position) is { } o && Ziehbar(o) ? o.Name : null;
        e.Pointer.Capture(this); e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); var p = e.GetPosition(this); _maus = p;
        if (_ziehAb is { } ab)
        {
            if (!_bewegt && Abstand(ab, p) < 4) return;
            _bewegt = true; e.Handled = true;
            if (_punkt is { } n && Objekte.FirstOrDefault(o => o.Name == n) is { } o)
            {
                var (x, y) = Welt(p); if (Lage(o, x, y) is { } l && l != _punktNeu) { _punktNeu = l; PunktBewegt?.Invoke(n, l.X, l.Y, false); }
            }
            else
            {
                var ex = (_ziehBlick.X1 - _ziehBlick.X0) / W; var ey = ex * _ziehBlick.Skala; var d = p - ab;
                SetzeBlick(_ziehBlick with { X0 = _ziehBlick.X0 - d.X * ex, X1 = _ziehBlick.X1 - d.X * ex, YMitte = _ziehBlick.YMitte + d.Y * ey }, melden: false);
            }
        }
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); if (_ziehAb is not { } ab) return;
        var (bewegt, punkt, lage) = (_bewegt, _punkt, _punktNeu); _ziehAb = null; _punkt = null; _bewegt = false; e.Pointer.Capture(null); e.Handled = true;
        if (bewegt && punkt is not null) PunktBewegt?.Invoke(punkt, lage.X, lage.Y, true);
        else if (bewegt) BlickGeaendert?.Invoke(Blick);
        else if (e.InitialPressMouseButton == MouseButton.Left) Gewaehltes?.Invoke((PunktBei(ab) ?? FunktionBei(ab) ?? FigurBei(ab))?.Name);
        InvalidateVisual();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e); if (_ziehAb is null) return; // abgebrochen (z. B. Fensterwechsel): nichts übernehmen
        if (_punkt is null) SetzeBlick(_ziehBlick, melden: false); else PunktBewegt?.Invoke(_punkt, double.NaN, double.NaN, true); _ziehAb = null; _punkt = null; _bewegt = false; InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); _maus = null; InvalidateVisual(); }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e); var d = e.Delta.Y != 0 ? e.Delta.Y : e.Delta.X; if (d == 0) return;
        Zoom(Math.Pow(1.18, Math.Clamp(d, -5, 5)), e.GetPosition(this), e.KeyModifiers.HasFlag(KeyModifiers.Shift), e.KeyModifiers.HasFlag(KeyModifiers.Control)); e.Handled = true;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Handled || e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
        _tastatur = true; var mitte = new Point(W / 2, Ho / 2); var (dx, dy) = e.Key switch { Key.Left => (-1, 0), Key.Right => (1, 0), Key.Up => (0, 1), Key.Down => (0, -1), _ => (0, 0) };
        e.Handled = true;
        if ((dx, dy) != (0, 0))
        {
            if (Objekte.FirstOrDefault(o => o.Name == Gewaehlt) is { } o && Ziehbar(o) && o.Wert.Punkt is { } p)
            {
                var (rx, ry) = Raster; var fein = e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 20 : 5; var x = Math.Round(p.X + dx * rx / fein, 9);
                if (o.Wert.AufKurve.Length == 0) PunktBewegt?.Invoke(o.Name, x, Math.Round(p.Y + dy * ry / fein, 9), true);
                else if (Lage(o, x, 0) is { } l) PunktBewegt?.Invoke(o.Name, x, l.Y, true);
            }
            else Verschiebe(dx * W / 12, -dy * Ho / 12);
        }
        else if (e.Key is Key.Add or Key.OemPlus) Zoom(1.25, mitte);
        else if (e.Key is Key.Subtract or Key.OemMinus) Zoom(0.8, mitte);
        else if (e.Key == Key.Home) SetzeBlick(StartBlick);
        else if (e.Key == Key.Delete && Gewaehlt is { } w) Entfernen?.Invoke(w);
        else if (e.Key == Key.Escape && (_punkt is not null || _ziehAb is not null)) { if (_punkt is null) SetzeBlick(_ziehBlick, melden: false); else PunktBewegt?.Invoke(_punkt, double.NaN, double.NaN, true); _ziehAb = null; _punkt = null; _bewegt = false; }
        else if (e.Key == Key.Escape && Gewaehlt is not null) Gewaehltes?.Invoke(null);
        else e.Handled = false;
        InvalidateVisual();
    }

    protected override void OnGotFocus(FocusChangedEventArgs e) { base.OnGotFocus(e); _tastatur = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional; InvalidateVisual(); }
    protected override void OnLostFocus(FocusChangedEventArgs e) { base.OnLostFocus(e); _tastatur = false; InvalidateVisual(); }
    protected override void OnSizeChanged(SizeChangedEventArgs e) { base.OnSizeChanged(e); Lesen(); InvalidateVisual(); }

    protected override AutomationPeer OnCreateAutomationPeer() => new Beschreibung(this);

    /// <summary>Für Bildschirmleser: Ausschnitt, Objekte und abgelesene Stellen als Text.</summary>
    public string Vorlesetext() => $"Graphfläche, x von {GraphWelt.Rund(Blick.X0)} bis {GraphWelt.Rund(Blick.X1)}, y von {GraphWelt.Rund(Y0)} bis {GraphWelt.Rund(Y1)}. "
        + (Objekte.Count == 0 ? "Noch leer." : string.Join("; ", Objekte.Select(o => o.Wert.Anzeige)) + ".") + (Stellen.Count == 0 ? "" : $" {Gewaehlt}: " + string.Join("; ", Stellen.Take(12).Select(s => s.S.Name + " " + s.S.Text)) + (Stellen.Count + Weitere is > 12 and var m ? $"; und {m - 12} weitere" : "") + ".") + (Hinweis.Length == 0 ? "" : " " + Hinweis);

    sealed class Beschreibung(FunctionPlotView v) : ControlAutomationPeer(v)
    {
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;
        protected override bool IsContentElementCore() => true;
        protected override bool IsControlElementCore() => true;
        protected override string? GetNameCore() => ((FunctionPlotView)Owner).Vorlesetext();
    }
}
