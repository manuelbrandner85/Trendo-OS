using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a: „Karten“ als freie Arbeitsfläche – mit echter Maus und Tastatur: ziehen, einrasten, skalieren, drehen, mehrere wählen, Ebenen, Text auf der Karte schreiben,
/// Vorlagen, Formen, Bilder; Druck-PDF an derselben Stelle wie die Fläche.</summary>
public class T0829aKarten_Ui
{
    const string K = MainWindow.CardKey;
    static (MainWindow W, ProgramDocument D, string Root) Auf(string tpl = "hochzeit", int lv = UserLevel.Profi)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(lv); w.Show(K); Settle();
        RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
        return (w, w.ProgramActive(K)!, root);
    }
    static VectorEditor Ed(MainWindow w) { Settle(); w.UpdateLayout(); return w.VecEditors[K]; }
    static Point At(MainWindow w, double x, double y) => Ed(w).Surface.TranslatePoint(new Point(x, y), w)!.Value;
    static void Drag(MainWindow w, Point a, Point b, RawInputModifiers m = RawInputModifiers.None)
    {
        w.MouseMove(a, m); w.MouseDown(a, MouseButton.Left, m); Settle();
        for (var i = 1; i <= 8; i++) { w.MouseMove(a + (b - a) * (i / 8.0), m); Settle(); }
        w.MouseUp(b, MouseButton.Left, m); Settle();
    }
    static void Klick(MainWindow w, Point p, RawInputModifiers m = RawInputModifiers.None, int n = 1) { for (var i = 0; i < n; i++) { w.MouseDown(p, MouseButton.Left, m); w.MouseUp(p, MouseButton.Left, m); } Settle(); }
    static void Tap(MainWindow w, string name) { var b = V<Button>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Button>(w, name)); Settle(); }
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static VDoc Doc(ProgramDocument d) => KartenKit.SeiteDoc(MainWindow.CardOf(d), MainWindow.CardPage(d));

    [AvaloniaFact(DisplayName = "T-0829a Karten: Text mit der Maus ziehen, Strg+Z holt ihn zurück, Pfeiltaste schiebt 1 mm, Entf löscht")]
    public void Drag_undo_keys()
    {
        var (w, d, _) = Auf();
        try
        {
            var s = Doc(d).Shapes[0]; Drag(w, At(w, s.Cx, s.Cy), At(w, s.Cx + 137, s.Cy + 223), RawInputModifiers.Alt); // Alt: ohne Einrasten
            var n = Doc(d).Find(s.Id)!; Assert.InRange(n.X - s.X, 130, 144); Assert.InRange(n.Y - s.Y, 216, 230); Assert.Equal("Verschoben", d.UndoLabel);
            Ed(w).Surface.Focus(); Taste(w, PhysicalKey.ArrowRight); Assert.Equal(n.X + 10, Doc(d).Find(s.Id)!.X, 1);
            Assert.True(d.Undo()); Assert.True(d.Undo()); w.Show(K); Settle(); Assert.Equal(s.X, Doc(d).Find(s.Id)?.X ?? Doc(d).Shapes[0].X, 1);
            Klick(w, At(w, s.Cx, s.Cy)); Ed(w).Surface.Focus(); Taste(w, PhysicalKey.Delete); Assert.DoesNotContain(Doc(d).Shapes, x => x.Text == s.Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Form rastet beim Ziehen an der Seitenmitte ein und zeigt die Linie; mit Alt bleibt sie frei")]
    public void Snap_to_center()
    {
        var (w, d, _) = Auf("geburtstag");
        try
        {
            Tap(w, "cards-lib-formen"); Tap(w, "cards-shape-rect");
            var s = Doc(d).Shapes[^1]; Assert.Equal("rect", s.Kind); Assert.Contains(s.Id, w.VecState(d).Selected);
            Drag(w, At(w, s.Cx, s.Cy), At(w, s.Cx + 200, s.Cy + 350), RawInputModifiers.Alt); s = Doc(d).Find(s.Id)!; Assert.InRange(s.Cx, 715, 735);
            // knapp neben die Mitte: rastet genau ein
            var a = At(w, s.Cx, s.Cy); var b = At(w, 525 + 6, s.Cy); w.MouseMove(a); w.MouseDown(a, MouseButton.Left); Settle();
            for (var i = 1; i <= 8; i++) { w.MouseMove(a + (b - a) * (i / 8.0)); Settle(); }
            Assert.NotNull(Ed(w).Surface.Children.OfType<VectorOverlay>().Single().SnapX);
            w.MouseUp(b, MouseButton.Left); Settle();
            Assert.Equal(525, Doc(d).Find(s.Id)!.Cx, 1); Assert.Null(Ed(w).Surface.Children.OfType<VectorOverlay>().Single().SnapX);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Seitengriff ändert die Textbreite (Umbruch), Eckgriff die Schriftgröße, runder Griff dreht")]
    public void Resize_rotate()
    {
        var (w, d, _) = Auf("einladung");
        try
        {
            Tap(w, "cards-page-innen-rechts"); var s = Doc(d).Shapes[1]; Klick(w, At(w, s.Cx, s.Cy)); Assert.Equal(1, MainWindow.CardSel(d)); var id = s.Id;
            var h = Ed(w).Handles(Ed(w).Frame()!.Value); Drag(w, At(w, h[3].X, h[3].Y), At(w, h[3].X - 480, h[3].Y));
            var n = Doc(d).Find(id)!; Assert.True(n.W < s.W - 400 && n.W > s.W - 560); Assert.Equal(s.FontSize, n.FontSize, 2); Assert.True(n.H > s.H, "Umbruch macht den Kasten höher");
            h = Ed(w).Handles(Ed(w).Frame()!.Value); Drag(w, At(w, h[4].X, h[4].Y), At(w, h[4].X + 120, h[4].Y + 60)); Assert.True(Doc(d).Find(id)!.FontSize > n.FontSize + 2);
            n = Doc(d).Find(id)!; h = Ed(w).Handles(Ed(w).Frame()!.Value); Drag(w, At(w, h[8].X, h[8].Y), At(w, n.Cx + 300, n.Cy)); Assert.Equal(90, Doc(d).Find(id)!.Rot, 0);
            Assert.Equal(90, MainWindow.CardOf(d).InnenRechts.Texte[1].Drehung, 0);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Umschalt-Klick und Rahmen wählen mehrere, gemeinsam ziehen, gruppieren, Schriftfarbe für beide; Strg+A")]
    public void Multi_select()
    {
        var (w, d, _) = Auf();
        try
        {
            var v = Doc(d); var (a, b) = (v.Shapes[0], v.Shapes[1]);
            Klick(w, At(w, a.Cx, a.Cy)); Klick(w, At(w, b.Cx, b.Cy), RawInputModifiers.Shift); Assert.Equal(2, w.VecState(d).Selected.Count);
            Assert.Contains("2 Elemente gewählt", V<StackPanel>(w, "cards-inspector").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
            Drag(w, At(w, a.Cx, a.Cy), At(w, a.Cx, a.Cy + 200), RawInputModifiers.Alt); v = Doc(d); Assert.InRange(v.Shapes[0].Y - a.Y, 194, 206); Assert.Equal(v.Shapes[0].Y - a.Y, v.Shapes[1].Y - b.Y, 1);
            Ed(w).Surface.Focus(); Taste(w, PhysicalKey.G, RawInputModifiers.Control); Assert.True(Doc(d).Shapes[0].Group.Length > 0 && Doc(d).Shapes[0].Group == Doc(d).Shapes[1].Group);
            w.CardSelChange(d, w.VecState(d).Selected.ToList(), "Schriftfarbe", x => x.Fill = "#7F1D1D"); Assert.All(MainWindow.CardOf(d).Vorne.Texte, t => Assert.Equal("#7F1D1D", t.Farbe));
            Ed(w).Surface.Focus(); Taste(w, PhysicalKey.Escape); Assert.Empty(w.VecState(d).Selected);
            Drag(w, At(w, 5, 5), At(w, 1040, 1470)); Assert.Equal(Doc(d).Shapes.Count, w.VecState(d).Selected.Count);
            Taste(w, PhysicalKey.Escape); Taste(w, PhysicalKey.A, RawInputModifiers.Control); Assert.Equal(Doc(d).Shapes.Count, w.VecState(d).Selected.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Doppelklick schreibt direkt auf der Karte, Esc übernimmt; leerer Text verschwindet")]
    public void Type_on_card()
    {
        var (w, d, _) = Auf("geburtstag");
        try
        {
            var s = Doc(d).Shapes[0]; Klick(w, At(w, s.Cx, s.Cy), n: 2); var box = Ed(w).OpenText; Assert.NotNull(box); Assert.Equal("Alles Gute", box.Text); Assert.True(box.IsFocused);
            w.KeyTextInput("Hoch sollst du leben"); Settle(); Taste(w, PhysicalKey.Escape); Assert.Null(Ed(w).OpenText); Assert.Equal("Hoch sollst du leben", MainWindow.CardOf(d).Vorne.Texte[0].Text); Assert.Equal("Text geändert", d.UndoLabel);
            var n = Doc(d).Shapes.Count; s = Doc(d).Shapes[0]; Klick(w, At(w, s.Cx, s.Cy), n: 2); Ed(w).OpenText!.Text = ""; Settle(); Klick(w, At(w, 60, 1440)); Assert.Equal(n - 1, Doc(d).Shapes.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Ebenen – am Griff ziehen ordnet um, Pfeiltaste ebenso, Auge blendet aus (auch im PDF-Dokument), Schloss sperrt gegen Ziehen")]
    public void Layers()
    {
        var (w, d, _) = Auf();
        try
        {
            w.CardAddOrnament(d, "konfetti"); w.CardSelect(d); w.Show(K); Settle(); Tap(w, "cards-lib-ebenen");
            var texte = Doc(d).Shapes.Where(s => s.Kind == "text").Select(s => s.Text).ToList();
            Assert.Contains("Konfetti (26)", V<StackPanel>(w, "cards-lib").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
            Point M(string n) { var c = V<Control>(w, n); return c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value; }
            Drag(w, M("cards-layers-griff-0"), M("cards-layers-griff-2") + new Point(0, 10)); // vorderster Text ganz nach hinten
            Assert.Equal("text", Doc(d).Shapes[0].Kind); Assert.Equal(texte[^1], Doc(d).Shapes[0].Text); Assert.Equal("Reihenfolge", d.UndoLabel); Assert.True(d.Undo()); w.Show(K); Settle();
            V<Border>(w, "cards-layers-griff-0").Focus(); Taste(w, PhysicalKey.ArrowDown); Assert.Equal(texte[^1], Doc(d).Shapes.Where(s => s.Kind == "text").First().Text);
            Tap(w, "cards-layer-0-auge"); Assert.True(Doc(d).Shapes[^1].Hidden); Tap(w, "cards-layer-0-auge"); Assert.False(Doc(d).Shapes[^1].Hidden);
            Tap(w, "cards-layer-0-schloss"); var s0 = Doc(d).Shapes[^1]; Assert.True(s0.Locked); Drag(w, At(w, s0.Cx, s0.Cy), At(w, s0.Cx + 100, s0.Cy + 100)); Assert.Equal(s0.X, Doc(d).Find(s0.Id)!.X, 1);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Vorlage links wechselt die Gestaltung, Gäste bleiben; Bild auf der Karte wird freies Element, Maße rechts in Millimetern")]
    public void Template_image_measures()
    {
        var (w, d, root) = Auf();
        try
        {
            w.CardAddGuests(d, "Erika Muster"); d.Data["ansicht"] = "karte"; w.Show(K); Settle(); Tap(w, "cards-lib-vorlagen"); Tap(w, "cards-tpl-weihnachten");
            Assert.Single(MainWindow.CardOf(d).Gaeste); Assert.Equal(KartenVorlagen.Neu("weihnachten").Hintergrund, MainWindow.CardOf(d).Hintergrund); Assert.StartsWith("Vorlage Weihnachten", d.UndoLabel);
            var f = Path.Combine(root, "foto.png"); File.WriteAllBytes(f, VectorRender.Png(new VDoc { W = 200, H = 100, Background = "#336699" }, 200));
            Assert.Equal(DragDropEffects.Copy, BueroAusbau_Ui.Drop(w, "cards-vec-surface", f)); var s = Doc(d).Shapes[^1]; Assert.Equal("image", s.Kind); Assert.Equal("", MainWindow.CardOf(d).Vorne.Bild);
            var box = V<TextBox>(w, "cards-w"); box.Text = "50"; Settle(); w.Show(K); Settle(); s = Doc(d).Shapes[^1]; Assert.Equal(500, s.W, 1); Assert.Equal(250, s.H, 1);
            Assert.Equal(DragDropEffects.Copy, BueroAusbau_Ui.Drop(w, "cards-pages", f)); Assert.Equal(f, MainWindow.CardOf(d).Vorne.Bild);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: Druck-PDF und Arbeitsfläche stimmen überein – Textblöcke liegen auf ±0,6 mm an derselben Stelle, auch verschoben und umbrochen")]
    public void Pdf_matches_canvas()
    {
        var (w, d, root) = Auf("einladung");
        try
        {
            d.Data["page"] = "innen-rechts"; var v = Doc(d); v.Shapes[1].X = 150; v.Shapes[1].W = 420; v.Shapes[1].Y = 620; VectorKit.FitWrapped(v.Shapes[1]);
            w.CardSelChange(d, [v.Shapes[1].Id], "Lage", s => { s.X = 150; s.W = 420; s.Y = 620; }); w.Show(K); Settle();
            var pdf = Path.Combine(root, "k.pdf"); KartenPdf.Write(MainWindow.CardOf(d), pdf); var (pw, _) = KartenPdf.PageSize(MainWindow.CardOf(d));
            // Seite 2 = Innenseiten; rechts beginnt die Karte nach 10 mm Rand, 3 mm Beschnitt und 105 mm linker Seite
            using var bmp = PdfView.RenderSk(pdf, 1, 254); var f = bmp.Width / pw; double x0 = (10 + 3 + 105) * f, y0 = 13 * f;
            using var flaeche = SkiaSharp.SKBitmap.Decode(VectorRender.Png(Doc(d), (int)(105 * f)));
            foreach (var s in Doc(d).Shapes)
            {
                var (a, b) = (Tinte(flaeche, 0, 0, s, f), Tinte(bmp, x0, y0, s, f));
                for (var i = 0; i < 4; i++) Assert.True(Math.Abs(a[i] - b[i]) / f < 0.6, $"„{s.Text}“ Kante {i}: Fläche {a[i] / f:0.00} mm, PDF {b[i] / f:0.00} mm");
            }
        }
        finally { w.Close(); }
    }

    /// <summary>Grenzen der dunklen Bildpunkte im Kasten des Textes (links, oben, rechts, unten), bezogen auf die Kartenecke.</summary>
    static double[] Tinte(SkiaSharp.SKBitmap b, double x0, double y0, VShape s, double f)
    {
        double l = 1e9, t = 1e9, r = -1, u = -1;
        for (var y = (int)(s.Y / 10 * f) - 4; y < (s.Y + s.H) / 10 * f + 4; y++)
            for (var x = (int)(s.X / 10 * f) - 4; x < (s.X + s.W) / 10 * f + 4; x++)
            {
                var c = b.GetPixel((int)(x0 + x), (int)(y0 + y)); if (c.Red + c.Green + c.Blue > 380) continue;
                l = Math.Min(l, x); r = Math.Max(r, x); t = Math.Min(t, y); u = Math.Max(u, y);
            }
        return [l, t, r, u];
    }

    [AvaloniaFact(DisplayName = "T-0829a Karten: in „Einfach“ öffnen sich die Eigenschaften beim Anklicken eines Textes; Umschläge aus der Gästeliste")]
    public void Simple_and_envelopes()
    {
        var (w, d, _) = Auf("geburtstag", UserLevel.Einfach);
        try
        {
            Assert.Null(w.TryFind<TextBox>("cards-t-text")); var s = Doc(d).Shapes[0]; Klick(w, At(w, s.Cx, s.Cy)); Assert.Equal("Alles Gute", V<TextBox>(w, "cards-t-text").Text);
            w.CardAddGuests(d, "Familie Muster, 4"); w.Show(K); Settle(); var a = V<TextBox>(w, "cards-g-0-anschrift"); a.Text = "Musterweg 1, 12345 Musterstadt"; Settle(); w.Show(K); Settle();
            Assert.Equal("Musterweg 1\n12345 Musterstadt", MainWindow.CardOf(d).Gaeste[0].Anschrift); Tap(w, "cards-envelopes"); Assert.StartsWith("1 Umschläge C6", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }
}
