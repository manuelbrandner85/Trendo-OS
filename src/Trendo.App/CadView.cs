using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core;
using Trendo.Core.Cad;

namespace Trendo.App;

/// <summary>N23: 3D-Ansicht von Trendo CAD – schattierte Flächen mit Kanten, Boden-Raster und Achsen. Ziehen dreht, Mausrad zoomt,
/// Doppelklick setzt die Ansicht zurück. Zeichnet mit dem Maleralgorithmus (hinten zuerst), ohne Grafikkarte.</summary>
public sealed class CadView : Control, IWorkSurface
{
    /// <summary>T-0828a: meldet sich im Programmkatalog selbst als Arbeitsfläche.</summary>
    public string WorkSurfaceKind => "CAD-/3D-Zeichenfläche";
    public IReadOnlyList<(string Color, Solid Solid, bool Selected)> Parts { get; set; } = [];
    public double Yaw { get; set; } = -35;
    public double Pitch { get; set; } = 28;
    public double Zoom { get; set; } = 1;
    Point? _drag;

    // ---------- Bearbeiten (3D-Modelle erstellen): Teil anklicken, ausgewähltes Teil mit der Maus verschieben ----------
    /// <summary>Klick auf ein Teil (Index in <see cref="Parts"/>) oder ins Leere (−1).</summary>
    public Action<int>? PartClicked { get; set; }
    /// <summary>Ziehen des ausgewählten Teils beendet: Verschiebung in Weltkoordinaten (cm).</summary>
    public Action<int, Vec3>? PartMoved { get; set; }
    /// <summary>Raster für das Verschieben (cm, 0 = frei).</summary>
    public double Snap { get; set; } = 0.5;
    /// <summary>Feste Bildmitte und Größe (sonst aus den Teilen) – beim Bearbeiten springt die Ansicht so nicht mit.</summary>
    public (Vec3 Center, double Size)? Frame { get; set; }

    // ---------- Material-Vorschau und Anfasser (Profi-Ausbau 2, 05.11.2026) ----------
    /// <summary>PBR je Teil (gleiche Reihenfolge wie <see cref="Parts"/>): Metall, Rauheit, Glas; null = einfache Schattierung.</summary>
    public IReadOnlyList<(double Metallic, double Roughness, double Transmission)>? Looks { get; set; }
    /// <summary>Anfasser wie in Blender: „move“ (Pfeile), „rotate“ (Ringe), „scale“ (Würfel-Enden) am Punkt <see cref="GizmoAt"/>; leer = keiner.</summary>
    public string GizmoMode { get; set; } = "";
    public Vec3? GizmoAt { get; set; }
    /// <summary>Ziehen am Anfasser beendet: Achse (x, y, z), Art und Betrag (cm, Grad oder Faktor).</summary>
    public Action<char, string, double>? GizmoDragged { get; set; }
    /// <summary>Beim Ziehen am Anfasser: was gerade passiert (für die Anzeige und Tests).</summary>
    public string GizmoLabel { get; private set; } = "";
    readonly List<(char Axis, Point From, Point To, Point Dir, double PxPerUnit, Point[] Ring)> _handles = [];
    (char Axis, Point Start)? _gizmo;
    const double HandleLen = 72;
    Point _gizmoOrigin;
    /// <summary>Mittelpunkt des Anfassers auf dem Bildschirm (nach der letzten Darstellung).</summary>
    public Point GizmoAtScreen() => _gizmoOrigin;

    /// <summary>Anfasser unter einem Bildpunkt (nach der letzten Darstellung) oder null.</summary>
    public char? HandleAt(Point p, bool tipOnly = false)
    {
        foreach (var h in _handles)
        {
            if (GizmoMode == "rotate") { if (h.Ring.Any(q => Math.Abs(q.X - p.X) + Math.Abs(q.Y - p.Y) < (tipOnly ? 5 : 9))) return h.Axis; continue; }
            // äußeres Ende greift; liegt der Zeiger auf dem Teil selbst, nur die Spitze – sonst zieht man das Teil frei
            if (DistToSeg(p, Lerp(h.From, h.To, tipOnly ? 0.85 : 0.55), Lerp(h.From, h.To, 1.18)) < (tipOnly ? 6 : 9)) return h.Axis;
        }
        return null;
    }
    /// <summary>Griffstelle des Anfassers einer Achse auf dem Bildschirm (für Tests und Hinweise).</summary>
    public Point? HandleEnd(char axis)
    {
        foreach (var h in _handles) if (h.Axis == axis) return GizmoMode == "rotate" ? h.Ring[h.Ring.Length / 8] : h.To;
        return null;
    }
    static Point Lerp(Point a, Point b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
    static double DistToSeg(Point p, Point a, Point b)
    {
        var dx = b.X - a.X; var dy = b.Y - a.Y; var l2 = dx * dx + dy * dy; if (l2 < 1e-9) return Math.Abs(p.X - a.X) + Math.Abs(p.Y - a.Y);
        var t = Math.Clamp(((p.X - a.X) * dx + (p.Y - a.Y) * dy) / l2, 0, 1); var q = new Point(a.X + t * dx, a.Y + t * dy);
        return Math.Sqrt((p.X - q.X) * (p.X - q.X) + (p.Y - q.Y) * (p.Y - q.Y));
    }
    /// <summary>Betrag aus einer Mausbewegung (Pixel) am Anfasser einer Achse: Verschieben in cm (0,5er Raster), Drehen in Grad (5er Raster), Skalieren als Faktor.</summary>
    public double GizmoAmount(char axis, Point delta)
    {
        foreach (var h in _handles)
        {
            if (h.Axis != axis) continue;
            var along = delta.X * h.Dir.X + delta.Y * h.Dir.Y;
            return GizmoMode switch
            {
                "move" => Math.Round(along / Math.Max(1e-6, h.PxPerUnit) / 0.5) * 0.5,
                "rotate" => Math.Round((delta.X - delta.Y) * 0.6 / 5) * 5,
                "scale" => Math.Round(Math.Max(0.05, 1 + along / HandleLen) * 20) / 20,
                _ => 0,
            };
        }
        return GizmoMode == "scale" ? 1 : 0;
    }
    /// <summary>Ziehen am Anfasser nachspielen (Tests, Tastatur): ruft <see cref="GizmoDragged"/> wie beim Loslassen.</summary>
    public void DragHandle(char axis, Point delta) { var a = GizmoAmount(axis, delta); if (Math.Abs(a - (GizmoMode == "scale" ? 1 : 0)) > 1e-9) GizmoDragged?.Invoke(axis, GizmoMode, a); }
    string GizmoText(char axis, double a)
    {
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE"); var ax = char.ToUpperInvariant(axis);
        return GizmoMode switch
        {
            "move" => $"{ax} {(a >= 0 ? "+" : "")}{a.ToString("0.#", de)} cm",
            "rotate" => $"Drehen um {ax}: {a:0}°",
            _ => $"Skalieren {ax}: × {a.ToString("0.00", de)}",
        };
    }
    // ---------- T-0691: Bearbeitungsmodus (Punkte, Kanten, Flächen eines Netzes) ----------
    /// <summary>Punkte des bearbeiteten Netzes in Weltkoordinaten; null = Objektmodus.</summary>
    public IReadOnlyList<Vec3>? EditVerts { get; set; }
    /// <summary>Dreiecke des bearbeiteten Netzes (je drei Punktnummern).</summary>
    public IReadOnlyList<int>? EditTris { get; set; }
    public IReadOnlyList<(int A, int B)>? EditEdges { get; set; }
    /// <summary>„punkt“, „kante“ oder „flaeche“.</summary>
    public string EditMode { get; set; } = "punkt";
    public IReadOnlySet<int> EditSelVerts { get; set; } = new HashSet<int>();
    public IReadOnlySet<(int A, int B)> EditSelEdges { get; set; } = new HashSet<(int, int)>();
    public IReadOnlySet<int> EditSelFaces { get; set; } = new HashSet<int>();
    /// <summary>Klick im Bearbeitungsmodus: Art, Nummer(n) (−1 = ins Leere) und ob Umschalt gedrückt war (Auswahl erweitern).</summary>
    public Action<string, int, int, bool>? ElementClicked { get; set; }
    Point[] _editScreen = []; double[] _editDepth = [];

    /// <summary>Bildpunkt eines Netzpunkts (nach der letzten Darstellung).</summary>
    public Point? EditScreenOf(int v) => v >= 0 && v < _editScreen.Length ? _editScreen[v] : null;

    /// <summary>Element unter einem Bildpunkt je nach Auswahlart: Punkt (nächster im Umkreis von 9 px, vorderster zuerst),
    /// Kante (Abstand ≤ 6 px) oder Fläche (vorderstes nach vorn zeigendes Dreieck). (−1, −1) = nichts.</summary>
    public (int A, int B) EditPick(Point p)
    {
        if (EditVerts is null || EditTris is null || _editScreen.Length != EditVerts.Count) return (-1, -1);
        static double D2(Point a, Point b) => (a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y);
        switch (EditMode)
        {
            case "punkt":
            {
                var best = -1; var bestD = double.MinValue;
                for (var i = 0; i < _editScreen.Length; i++)
                    if (D2(_editScreen[i], p) <= 81 && _editDepth[i] > bestD) { best = i; bestD = _editDepth[i]; }
                return (best, -1);
            }
            case "kante":
            {
                (int, int) best = (-1, -1); var bestD = double.MaxValue;
                foreach (var (a, b) in EditEdges ?? [])
                {
                    var d = DistToSeg(p, _editScreen[a], _editScreen[b]);
                    var score = d - (_editDepth[a] + _editDepth[b]) * 1e-6; // gleich nah: die vordere
                    if (d <= 6 && score < bestD) { best = (a, b); bestD = score; }
                }
                return best;
            }
            default:
            {
                var best = -1; var bestD = double.MinValue;
                for (var t = 0; t + 2 < EditTris.Count; t += 3)
                {
                    var a = _editScreen[EditTris[t]]; var b = _editScreen[EditTris[t + 1]]; var c = _editScreen[EditTris[t + 2]];
                    if ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) > 0) continue; // Rückseite
                    if (!Inside([a, b, c], p)) continue;
                    var depth = (_editDepth[EditTris[t]] + _editDepth[EditTris[t + 1]] + _editDepth[EditTris[t + 2]]) / 3;
                    if (depth > bestD) { best = t / 3; bestD = depth; }
                }
                return (best, -1);
            }
        }
    }

    /// <summary>Klick im Bearbeitungsmodus nachspielen (Tests, Tastatur).</summary>
    public void EditClickAt(Point p, bool add = false) { var (a, b) = EditPick(p); ElementClicked?.Invoke(EditMode, a, b, add); }

    public Vec3 DragOffset { get; private set; }
    int _moving = -1; bool _dragged;
    readonly List<(int Part, double D, Point[] Pts)> _hit = [];
    (Vec3 Center, double K, double Cy, double Sy, double Cp, double Sp, double W, double H) _cam;

    /// <summary>Oberstes Teil unter einem Bildpunkt (nach der letzten Darstellung) oder −1.</summary>
    public int PickAt(Point p)
    {
        foreach (var (part, _, pts) in _hit.OrderByDescending(x => x.D)) if (Inside(pts, p)) return part;
        return -1;
    }
    /// <summary>Bildpunkt in der Mitte der sichtbaren Flächen eines Teils (nach der letzten Darstellung).</summary>
    public Point? ScreenOf(int part)
    {
        var top = _hit.Where(x => x.Part == part).ToList(); if (top.Count == 0) return null;
        foreach (var (_, _, pts) in top.OrderByDescending(x => x.D)) { var c = new Point(pts.Average(q => q.X), pts.Average(q => q.Y)); if (PickAt(c) == part) return c; }
        return null;
    }
    static bool Inside(Point[] poly, Point p)
    {
        var inside = false;
        for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            if ((poly[i].Y > p.Y) != (poly[j].Y > p.Y) && p.X < (poly[j].X - poly[i].X) * (p.Y - poly[i].Y) / (poly[j].Y - poly[i].Y) + poly[i].X) inside = !inside;
        return inside;
    }
    /// <summary>Bildschirm-Verschiebung → Welt: in der Bodenebene; bei fast waagrechtem Blick hoch/runter statt vor/zurück.</summary>
    public Vec3 ScreenToWorld(double dx, double dy)
    {
        var c = _cam; if (c.K <= 0) return new(0, 0, 0);
        var a = dx / c.K;
        if (Math.Abs(c.Sp) < 0.35) return new(a * c.Cy, -a * c.Sy, -dy / (Math.Max(0.2, c.Cp) * c.K));
        var b = -dy / (c.Sp * c.K);
        return new(a * c.Cy + b * c.Sy, -a * c.Sy + b * c.Cy, 0);
    }
    Vec3 Snapped(Vec3 v) => Snap <= 0 ? v : new(Math.Round(v.X / Snap) * Snap, Math.Round(v.Y / Snap) * Snap, Math.Round(v.Z / Snap) * Snap);

    public CadView() { ClipToBounds = true; Focusable = true; }

    /// <summary>T-0691: Linien einer 2D-Zeichnung (Weltkoordinaten, Farbe als #RRGGBB).</summary>
    public IReadOnlyList<(Vec3 A, Vec3 B, string Color)> Wires { get; set; } = [];
    /// <summary>T-0691: Texte der 2D-Zeichnung (Ort, Text, Farbe, Schrifthöhe in Weltmaß).</summary>
    public IReadOnlyList<(Vec3 At, string Text, string Color, double Size)> Labels { get; set; } = [];

    public void SetView(string v) { (Yaw, Pitch) = v switch { "vorne" => (0, 0), "oben" => (0, 90), "rechts" => (-90, 0), _ => (-35, 28) }; Zoom = 1; InvalidateVisual(); }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); Focus();
        var pos = e.GetPosition(this); _drag = pos; _dragged = false; _moving = -1; DragOffset = new(0, 0, 0);
        var onSelected = PickAt(pos) is var under and >= 0 && Parts[under].Selected;
        if (GizmoMode.Length > 0 && GizmoDragged is not null && HandleAt(pos, onSelected) is { } ax) { _gizmo = (ax, pos); e.Pointer.Capture(this); return; }
        if (e.ClickCount == 2 && PickAt(pos) < 0) { SetView("iso"); return; } // Doppelklick ins Leere: Ansicht zurück; auf einem Teil zählt er als neuer Griff
        // linke Taste auf dem ausgewählten Teil: verschieben; sonst drehen
        if (PartMoved is not null && !e.GetCurrentPoint(this).Properties.IsRightButtonPressed && PickAt(pos) is var hit and >= 0 && Parts[hit].Selected) _moving = hit;
        e.Pointer.Capture(this);
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); e.Pointer.Capture(null);
        var pos = e.GetPosition(this);
        if (_gizmo is { } g)
        {
            _gizmo = null; GizmoLabel = ""; _drag = null;
            if (_dragged) DragHandle(g.Axis, new Point(pos.X - g.Start.X, pos.Y - g.Start.Y));
            else if (e.InitialPressMouseButton == MouseButton.Left && ElementClicked is not null) EditClickAt(pos, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
            else if (e.InitialPressMouseButton == MouseButton.Left) PartClicked?.Invoke(PickAt(pos)); // nur geklickt, nicht gezogen: normale Auswahl
            InvalidateVisual(); return;
        }
        if (_moving >= 0 && _dragged) { var off = Snapped(DragOffset); var i = _moving; _moving = -1; DragOffset = new(0, 0, 0); PartMoved?.Invoke(i, off); }
        else if (!_dragged && e.InitialPressMouseButton == MouseButton.Left && ElementClicked is not null) EditClickAt(pos, e.KeyModifiers.HasFlag(KeyModifiers.Shift));
        else if (!_dragged && e.InitialPressMouseButton == MouseButton.Left) PartClicked?.Invoke(PickAt(pos));
        _moving = -1; _drag = null; DragOffset = new(0, 0, 0); InvalidateVisual();
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag is not { } d) return;
        var p = e.GetPosition(this);
        if (!_dragged && Math.Abs(p.X - d.X) + Math.Abs(p.Y - d.Y) < 4) return;
        _dragged = true;
        if (_gizmo is { } gz) { GizmoLabel = GizmoText(gz.Axis, GizmoAmount(gz.Axis, new Point(p.X - gz.Start.X, p.Y - gz.Start.Y))); InvalidateVisual(); return; }
        if (_moving >= 0) DragOffset += ScreenToWorld(p.X - d.X, p.Y - d.Y);
        else { Yaw += (p.X - d.X) * 0.5; Pitch = Math.Clamp(Pitch + (p.Y - d.Y) * 0.5, -89, 89); }
        _drag = p; InvalidateVisual();
    }
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); Zoom = Math.Clamp(Zoom * (e.Delta.Y > 0 ? 1.12 : 1 / 1.12), 0.1, 20); InvalidateVisual(); e.Handled = true; }

    /// <summary>T-0727: Kanten je Körper über alle Ansichten hinweg merken (schwach gehalten, verschwindet mit dem Körper). Die 3D-Seite baut bei jedem Schritt eine
    /// neue Ansicht, die Körper bleiben aber dieselben (<c>PartSolid</c>) – vorher rechnete jede neue Ansicht die Kanten neu (40 000 Dreiecke ≈ 120 ms).
    /// Die Flächenzahl wird mitgeprüft: ändert jemand einen Körper an Ort und Stelle, wird neu gerechnet.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Solid, Tuple<int, HashSet<((long, long, long), (long, long, long))>>> _sharp = [];

    static ((long, long, long), (long, long, long)) EdgeKey(Vec3 a, Vec3 b)
    {
        static (long, long, long) K(Vec3 p) => ((long)Math.Round(p.X * 1e4), (long)Math.Round(p.Y * 1e4), (long)Math.Round(p.Z * 1e4));
        var ka = K(a); var kb = K(b); return ka.CompareTo(kb) < 0 ? (ka, kb) : (kb, ka);
    }

    /// <summary>Echte Kanten (zwischen verschieden geneigten Flächen), je Körper einmal berechnet.</summary>
    HashSet<((long, long, long), (long, long, long))> SharpEdges(Solid s)
    {
        if (_sharp.TryGetValue(s, out var hit) && hit.Item1 == s.Polys.Count) return hit.Item2;
        var set = CadExport.FeatureEdges(s).Select(e => EdgeKey(e.A, e.B)).ToHashSet();
        _sharp.AddOrUpdate(s, Tuple.Create(s.Polys.Count, set));
        return set;
    }

    public override void Render(DrawingContext ctx)
    {
        var w = Bounds.Width; var h = Bounds.Height; if (w < 2 || h < 2) return;
        ctx.FillRectangle(new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative), GradientStops = { new GradientStop(Color.Parse("#FF1B2A44"), 0), new GradientStop(Color.Parse("#FF0B1424"), 1) } }, new Rect(Bounds.Size));
        // Umfang aller Teile → Maßstab und Mitte
        var boxes = Parts.Where(p => p.Solid.Polys.Count > 0).Select(p => p.Solid.Bounds()).ToList();
        if (Wires.Count > 0) // T-0691: die Zeichnung gehört mit ins Bild
            boxes.Add((new Vec3(Wires.Min(w => Math.Min(w.A.X, w.B.X)), Wires.Min(w => Math.Min(w.A.Y, w.B.Y)), 0), new Vec3(Wires.Max(w => Math.Max(w.A.X, w.B.X)), Wires.Max(w => Math.Max(w.A.Y, w.B.Y)), 0)));
        Vec3 min = boxes.Count == 0 ? new(-20, -20, 0) : new(boxes.Min(b => b.Min.X), boxes.Min(b => b.Min.Y), boxes.Min(b => b.Min.Z));
        Vec3 max = boxes.Count == 0 ? new(20, 20, 20) : new(boxes.Max(b => b.Max.X), boxes.Max(b => b.Max.Y), boxes.Max(b => b.Max.Z));
        var center = (min + max) * 0.5; var size = Math.Max(10, (max - min).Len);
        if (Frame is { } fr) { center = fr.Center; size = Math.Max(10, fr.Size); min = new(min.X, min.Y, Math.Min(min.Z, 0)); }
        var k = Math.Min(w, h) / size * 0.8 * Zoom;
        double cy = Math.Cos(Yaw * Math.PI / 180), sy = Math.Sin(Yaw * Math.PI / 180), cp = Math.Cos(Pitch * Math.PI / 180), sp = Math.Sin(Pitch * Math.PI / 180);
        _cam = (center, k, cy, sy, cp, sp, w, h); _hit.Clear();
        // Kamera: um Z drehen (Yaw), dann um X kippen (Pitch); Bildschirm: x nach rechts, y nach oben, Tiefe zum Betrachter
        (double X, double Y, double D) Proj(Vec3 p)
        {
            var q = p - center;
            var x1 = q.X * cy - q.Y * sy; var y1 = q.X * sy + q.Y * cy; var z1 = q.Z;
            var y2 = z1 * cp + y1 * sp; var d = -y1 * cp + z1 * sp;
            return (w / 2 + x1 * k, h / 2 - y2 * k, d);
        }
        var view = new Vec3(-sy * cp, -cy * cp, sp).Norm(); // Richtung zur Kamera
        var reach = Math.Max(1, (max.Z - min.Z) * 0.25); var groundTol = Math.Max(0.5, size * 0.004);
        // Boden-Raster bei min.Z
        var gridPen = new Pen(new SolidColorBrush(Color.Parse("#22FFFFFF")), 1);
        var step = Math.Pow(10, Math.Floor(Math.Log10(size / 2)));
        var gx0 = Math.Floor((center.X - size) / step) * step; var gy0 = Math.Floor((center.Y - size) / step) * step;
        for (var i = 0; i <= 2 * size / step + 1; i++)
        {
            var a = Proj(new Vec3(gx0 + i * step, gy0, min.Z)); var b = Proj(new Vec3(gx0 + i * step, gy0 + 2 * size, min.Z));
            ctx.DrawLine(gridPen, new Point(a.X, a.Y), new Point(b.X, b.Y));
            a = Proj(new Vec3(gx0, gy0 + i * step, min.Z)); b = Proj(new Vec3(gx0 + 2 * size, gy0 + i * step, min.Z));
            ctx.DrawLine(gridPen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
        // Flächen nach Tiefe sortiert; Bodenflächen (waagrecht, ganz unten) zuerst, darauf die Schatten, dann der Rest
        var faces = new List<(double D, Point[] Pts, ImmutableSolidColorBrush Fill, bool Sel, List<(Point, Point)> Edges)>();
        var ground = new List<(double D, Point[] Pts, ImmutableSolidColorBrush Fill, bool Sel, List<(Point, Point)> Edges)>();
        var casters = new List<Poly>(); var groundZ = min.Z;
        for (var pi = 0; pi < Parts.Count; pi++)
        {
            var (color, solid, sel) = Parts[pi];
            var sharp = solid.Smooth ? [] : SharpEdges(solid);
            var baseCol = Color.TryParse(color, out var bc) ? bc : Color.Parse("#2F86F6");
            var off = pi == _moving ? Snapped(DragOffset) : new Vec3(0, 0, 0);
            foreach (var poly in solid.Polys)
            {
                var pts = poly.Verts.Select(v => Proj(v + off)).ToList();
                var n = poly.Plane.Normal;
                // nach hinten zeigende Flächen weglassen
                var a = pts[0]; var b = pts[1]; var c = pts[2];
                var cross = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
                if (cross > 0) continue; // Bildschirm-y zeigt nach unten: Vorderseite hat negatives Kreuzprodukt
                var zMax = poly.Verts.Max(v => v.Z); var isGround = n.Z > 0.9 && zMax <= min.Z + groundTol * 8;
                var ao = isGround ? 1 : Shading.GroundAo(poly.Verts.Average(v => v.Z) - min.Z, reach);
                var look = Looks is { } lk && pi < lk.Count ? lk[pi] : ((double, double, double)?)null;
                var col = look is { } lo ? Shading.ShadePbr(baseCol, n, view, ao, lo.Item1, lo.Item2) : Shading.Shade(baseCol, n, view, ao, solid.Smooth ? 0.35 : 0.2);
                if (look is { Item3: > 0.5 }) col = Color.FromArgb(110, col.R, col.G, col.B); // Glas: halbdurchsichtig
                if (sel && PartClicked is not null) col = Color.FromRgb((byte)(col.R * 0.72 + 250 * 0.28), (byte)(col.G * 0.72 + 204 * 0.28), (byte)(col.B * 0.72 + 21 * 0.28)); // Auswahl beim Bearbeiten sichtbar, auch an runden Teilen
                var edges = new List<(Point, Point)>();
                for (var i = 0; i < poly.Verts.Count; i++) if (sharp.Contains(EdgeKey(poly.Verts[i], poly.Verts[(i + 1) % poly.Verts.Count]))) edges.Add((new Point(pts[i].X, pts[i].Y), new Point(pts[(i + 1) % pts.Count].X, pts[(i + 1) % pts.Count].Y)));
                var screen = pts.Select(x => new Point(x.X, x.Y)).ToArray();
                (isGround ? ground : faces).Add((pts.Average(x => x.D), screen, new ImmutableSolidColorBrush(col), sel, edges)); // T-0727: unveränderliche Pinsel – gleiches Bild, ohne Eigenschaftssystem je Fläche
                _hit.Add((pi, pts.Average(x => x.D), screen));
                if (isGround) groundZ = Math.Max(groundZ, zMax);
            }
            foreach (var poly in solid.Polys) if (poly.Verts.Max(v => v.Z) > min.Z + groundTol * 8) casters.Add(poly);
        }
        var edge = new Pen(new SolidColorBrush(Color.Parse("#B0101826")), 1); var selEdge = new Pen(new SolidColorBrush(Color.Parse("#FFFACC15")), 1.4);
        void DrawFace((double D, Point[] Pts, ImmutableSolidColorBrush Fill, bool Sel, List<(Point, Point)> Edges) f, Pen edgePen, Pen selPen)
        {
            ctx.DrawGeometry(f.Fill, new ImmutablePen(f.Fill, 0.8), new PolylineGeometry(f.Pts, true));
            foreach (var (a, b) in f.Edges) ctx.DrawLine(f.Sel ? selPen : edgePen, a, b);
        }
        foreach (var f in ground.OrderBy(f => f.D)) DrawFace(f, edge, selEdge);
        // Schlagschatten aller Körper auf den Boden (deckend in einer Deckkraft-Ebene – gleichmäßig dicht, auch wo Teile sich überlappen)
        if (casters.Count > 0)
        {
            var shadeBrush = new ImmutableSolidColorBrush(Color.FromRgb(6, 10, 18)); var shadePen = new ImmutablePen(shadeBrush, 0.8);
            using (ctx.PushOpacity(0.32))
                foreach (var poly in casters)
                {
                    var pts = poly.Verts.Select(v => { var g = Proj(Shading.OnGround(v, groundZ)); return new Point(g.X, g.Y); }).ToArray();
                    ctx.DrawGeometry(shadeBrush, shadePen, new PolylineGeometry(pts, true));
                }
        }
        foreach (var f in faces.OrderBy(f => f.D))
        {
            var seeThrough = f.Fill.Color.A < 255; // Glas: ohne Fugenstrich, sonst doppelt deckende Ränder (Gitter)
            ctx.DrawGeometry(f.Fill, seeThrough ? null : new ImmutablePen(f.Fill, 0.8), new PolylineGeometry(f.Pts, true)); // Fläche ohne Fugen
            foreach (var (a, b) in f.Edges) ctx.DrawLine(f.Sel ? selEdge : edge, a, b);
        }
        // T-0691: Netz im Bearbeitungsmodus – Kanten, Punkte, gewählte Flächen
        if (EditVerts is { } ev && EditTris is { } et)
        {
            _editScreen = new Point[ev.Count]; _editDepth = new double[ev.Count];
            for (var i = 0; i < ev.Count; i++) { var q = Proj(ev[i]); _editScreen[i] = new Point(q.X, q.Y); _editDepth[i] = q.D; }
            var gold = Color.Parse("#FFFACC15");
            if (EditSelFaces.Count > 0)
            {
                var fill = new SolidColorBrush(Color.FromArgb(110, gold.R, gold.G, gold.B));
                foreach (var f in EditSelFaces)
                {
                    if (f * 3 + 2 >= et.Count) continue;
                    var a = _editScreen[et[f * 3]]; var b = _editScreen[et[f * 3 + 1]]; var c = _editScreen[et[f * 3 + 2]];
                    if ((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X) > 0) continue; // Rückseite: verdeckt
                    ctx.DrawGeometry(fill, null, new PolylineGeometry([a, b, c], true));
                }
            }
            var wire = new Pen(new SolidColorBrush(Color.Parse("#99E5E7EB")), 0.8); var selPen = new Pen(new SolidColorBrush(gold), 2);
            var selVerts = EditSelVerts; var selEdges = EditSelEdges;
            var edgesOfFaces = new HashSet<(int, int)>();
            foreach (var f in EditSelFaces) if (f * 3 + 2 < et.Count) for (var j = 0; j < 3; j++) { var a = et[f * 3 + j]; var b = et[f * 3 + (j + 1) % 3]; edgesOfFaces.Add(a < b ? (a, b) : (b, a)); }
            foreach (var (a, b) in EditEdges ?? [])
            {
                var sel = selEdges.Contains((a, b)) || edgesOfFaces.Contains((a, b)) || EditMode == "punkt" && selVerts.Contains(a) && selVerts.Contains(b);
                ctx.DrawLine(sel ? selPen : wire, _editScreen[a], _editScreen[b]);
            }
            if (EditMode == "punkt")
            {
                var dot = new SolidColorBrush(Color.Parse("#FF111827")); var dotEdge = new Pen(new SolidColorBrush(Color.Parse("#FFE5E7EB")), 1);
                var selDot = new SolidColorBrush(gold);
                for (var i = 0; i < _editScreen.Length; i++)
                {
                    var s0 = selVerts.Contains(i); var r = s0 ? 3.5 : 2.4;
                    ctx.DrawRectangle(s0 ? selDot : dot, s0 ? null : dotEdge, new Rect(_editScreen[i].X - r, _editScreen[i].Y - r, 2 * r, 2 * r));
                }
            }
        }
        else { _editScreen = []; _editDepth = []; }
        // T-0691: 2D-Zeichnung (DXF) als Linien auf dem Boden, Texte als Beschriftung
        foreach (var (a, b, col) in Wires)
        {
            var pa = Proj(a); var pb = Proj(b);
            ctx.DrawLine(new Pen(new SolidColorBrush(Color.TryParse(col, out var wc) ? wc : Colors.White), 1.2), new Point(pa.X, pa.Y), new Point(pb.X, pb.Y));
        }
        foreach (var (at, text, col, textSize) in Labels)
        {
            var q = Proj(at); var px = Math.Clamp(textSize * k, 8, 28);
            ctx.DrawText(new FormattedText(text, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Inter"), px, new SolidColorBrush(Color.TryParse(col, out var tc) ? tc : Colors.White)), new Point(q.X, q.Y - px));
        }
        // Anfasser am ausgewählten Teil (oder der Gruppe)
        _handles.Clear();
        if (GizmoMode.Length > 0 && GizmoAt is { } ga)
        {
            var o0 = Proj(ga); var org = new Point(o0.X, o0.Y); _gizmoOrigin = org;
            foreach (var (ax, v, colHex) in new[] { ('x', new Vec3(1, 0, 0), "#EF4444"), ('y', new Vec3(0, 1, 0), "#22C55E"), ('z', new Vec3(0, 0, 1), "#3B82F6") })
            {
                var p1 = Proj(ga + v); var dx = p1.X - o0.X; var dy = p1.Y - o0.Y; var len = Math.Sqrt(dx * dx + dy * dy);
                var brush = new SolidColorBrush(Color.Parse(colHex)); var pen = new Pen(brush, 2.4);
                if (GizmoMode == "rotate")
                {
                    var (u, w2) = ax switch { 'x' => (new Vec3(0, 1, 0), new Vec3(0, 0, 1)), 'y' => (new Vec3(1, 0, 0), new Vec3(0, 0, 1)), _ => (new Vec3(1, 0, 0), new Vec3(0, 1, 0)) };
                    var rw = HandleLen * 0.8 / Math.Max(1e-6, k);
                    var ring = Enumerable.Range(0, 48).Select(i => { var t = i * Math.PI * 2 / 48; var q = Proj(ga + u * (Math.Cos(t) * rw) + w2 * (Math.Sin(t) * rw)); return new Point(q.X, q.Y); }).ToArray();
                    ctx.DrawGeometry(null, pen, new PolylineGeometry(ring, true));
                    _handles.Add((ax, org, org, new Point(1, 0), 1, ring));
                    continue;
                }
                if (len < 6) continue; // Achse zeigt genau auf den Betrachter
                var dir = new Point(dx / len, dy / len); var end = new Point(org.X + dir.X * HandleLen, org.Y + dir.Y * HandleLen);
                ctx.DrawLine(pen, org, end);
                if (GizmoMode == "move")
                {
                    var nrm = new Point(-dir.Y, dir.X);
                    ctx.DrawGeometry(brush, null, new PolylineGeometry([new Point(end.X + dir.X * 12, end.Y + dir.Y * 12), new Point(end.X + nrm.X * 6, end.Y + nrm.Y * 6), new Point(end.X - nrm.X * 6, end.Y - nrm.Y * 6)], true));
                }
                else ctx.FillRectangle(brush, new Rect(end.X - 6, end.Y - 6, 12, 12));
                _handles.Add((ax, org, end, dir, len, []));
            }
            ctx.DrawEllipse(Brushes.White, null, org, 3.5, 3.5);
            if (GizmoLabel.Length > 0)
            {
                var ft = new FormattedText(GizmoLabel, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Inter", FontStyle.Normal, FontWeight.SemiBold), 13, Brushes.White);
                ctx.FillRectangle(new SolidColorBrush(Color.Parse("#B0000000")), new Rect(org.X + 14, org.Y - 34, ft.Width + 12, ft.Height + 6));
                ctx.DrawText(ft, new Point(org.X + 20, org.Y - 31));
            }
        }
        // Achsenkreuz unten links
        var o = new Point(40, h - 40);
        foreach (var (v, col, label) in new[] { (new Vec3(1, 0, 0), "#EF4444", "X"), (new Vec3(0, 1, 0), "#22C55E", "Y"), (new Vec3(0, 0, 1), "#3B82F6", "Z") })
        {
            var x1 = v.X * cy - v.Y * sy; var y1 = v.X * sy + v.Y * cy; var y2 = v.Z * cp + y1 * sp;
            var e = new Point(o.X + x1 * 26, o.Y - y2 * 26);
            ctx.DrawLine(new Pen(new SolidColorBrush(Color.Parse(col)), 2), o, e);
            ctx.DrawText(new FormattedText(label, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface("Inter"), 11, new SolidColorBrush(Color.Parse(col))), e);
        }
    }
}
