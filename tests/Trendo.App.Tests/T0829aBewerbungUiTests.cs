using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a: „Bewerbung“ auf der echten Seite – mit Maus und Tastatur: Text auf dem Blatt ändern, Abschnitte ziehen/ausblenden/anlegen, Gestaltung, Seitenumbruch wie im PDF,
/// Anschreiben und Mappe als Seiten, Lebenslauf einlesen.</summary>
public class T0829aBewerbung_Ui
{
    const string K = MainWindow.CvKey;
    static (MainWindow W, ProgramDocument D, string Root) Auf(string tpl = "beispiel", int lv = UserLevel.Profi)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(lv); w.Show(K); Settle();
        RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
        return (w, w.ProgramActive(K)!, root);
    }
    static Lebenslauf Cv(ProgramDocument d) => MainWindow.CvOf(d).Cv;
    static void Tap(MainWindow w, string name) { V<Button>(w, name).BringIntoView(); Settle(); RealClick(w, V<Button>(w, name)); Settle(); }
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static TextBox? Offen(MainWindow w) { Settle(); return w.CvBlaetter.Select(b => b.Offen).FirstOrDefault(t => t is not null); }
    static Button Stelle(MainWindow w, string feld) => w.CvBlaetter.Select(b => b.Stelle(feld)).First(b => b is not null)!;
    static void Oeffne(MainWindow w, string feld) { Stelle(w, feld).BringIntoView(); Settle(); RealClick(w, Stelle(w, feld)); Settle(); Assert.Equal(feld, Offen(w)?.Tag); }
    static void Drag(MainWindow w, Point a, Point b)
    {
        w.MouseMove(a); w.MouseDown(a, MouseButton.Left); Settle();
        for (var i = 1; i <= 8; i++) { w.MouseMove(a + (b - a) * (i / 8.0)); Settle(); }
        w.MouseUp(b, MouseButton.Left); Settle();
    }
    static Point Mitte(MainWindow w, Control c) => c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value;
    static string SeitenText(MainWindow w) => string.Join("\n", w.CvBlaetter.SelectMany(b => b.Seite.Teile).Where(t => t.Art == "text").Select(t => t.Text));

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Name auf der Seite anklicken, tippen, Eingabe übernimmt; links steht der passende Abschnitt; Strg+Z holt den alten Namen zurück")]
    public void Edit_on_page()
    {
        var (w, d, _) = Auf();
        try
        {
            Oeffne(w, "person.name"); Assert.Equal("person", d.Text("teil", "")); Assert.Equal("Erika Muster", w.Find<TextBox>("cv-p-name").Text); Assert.Equal("Erika Muster", Offen(w)!.SelectedText);
            w.KeyTextInput("Erika Beispiel"); Taste(w, PhysicalKey.Enter);
            Assert.Null(Offen(w)); Assert.Equal("Erika Beispiel", Cv(d).Person.Name); Assert.Contains("Erika Beispiel", SeitenText(w)); Assert.Equal("Erika Beispiel", w.Find<TextBox>("cv-p-name").Text); Assert.Equal("Name", d.UndoLabel);
            Assert.True(d.Undo()); w.Show(K); Settle(); Assert.Contains("Erika Muster", SeitenText(w));
            // unverändert schließen legt keinen Rückgängig-Schritt an
            var v = d.UndoLabel; Oeffne(w, "person.titel"); Taste(w, PhysicalKey.Escape); Assert.Equal(v, d.UndoLabel);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Tab geht zur nächsten Angabe, Umschalt+Tab zurück, Klick auf eine andere Stelle übernimmt und öffnet sie; mehrzeilig bleibt Eingabe ein Absatz")]
    public void Tab_and_click_through()
    {
        var (w, d, _) = Auf();
        try
        {
            Oeffne(w, "person.name"); w.KeyTextInput("Erika Neu"); Taste(w, PhysicalKey.Tab); Assert.Equal("person.titel", Offen(w)?.Tag); Assert.Equal("Erika Neu", Cv(d).Person.Name);
            Taste(w, PhysicalKey.Tab, RawInputModifiers.Shift); Assert.Equal("person.name", Offen(w)?.Tag);
            w.KeyTextInput("Erika Drei"); RealClick(w, Stelle(w, "st.s1.titel")); Settle(); Assert.Equal("Erika Drei", Cv(d).Person.Name); Assert.Equal("st.s1.titel", Offen(w)?.Tag); Assert.Equal("beruf", d.Text("teil", ""));
            Taste(w, PhysicalKey.Escape); Oeffne(w, "st.s1.text"); Offen(w)!.CaretIndex = Offen(w)!.Text!.Length; Taste(w, PhysicalKey.Enter); w.KeyTextInput("Einarbeitung neuer Kräfte"); Assert.NotNull(Offen(w));
            Taste(w, PhysicalKey.Enter, RawInputModifiers.Control); Assert.Null(Offen(w)); Assert.Equal(4, Cv(d).Stationen[0].Text.Replace("\r", "").Split('\n').Length); Assert.Contains("Einarbeitung neuer Kräfte", SeitenText(w));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Abschnitt am Griff nach oben ziehen ändert die Seite, Auge blendet aus, Pfeiltaste verschiebt, alles rückgängig")]
    public void Sections()
    {
        var (w, d, _) = Auf();
        try
        {
            bool Vor(string a, string b) { var t = SeitenText(w).ToUpperInvariant(); return t.IndexOf(a, StringComparison.Ordinal) < t.IndexOf(b, StringComparison.Ordinal); }
            Assert.True(Vor("BERUFSERFAHRUNG", "AUSBILDUNG"));
            var a = Mitte(w, w.Find<Border>("cv-abs-griff-2")); Drag(w, a, Mitte(w, w.Find<Border>("cv-abs-griff-1")) - new Point(0, 12));
            Assert.Equal(["profil", "ausbildung", "beruf"], CvTeile.Alle(Cv(d)).Take(3).Select(x => x.Id)); Assert.False(Vor("BERUFSERFAHRUNG", "AUSBILDUNG\n")); Assert.Equal("Abschnitt verschoben", d.UndoLabel);
            w.Find<Border>("cv-abs-griff-1").Focus(); Taste(w, PhysicalKey.ArrowDown); Assert.Equal("beruf", CvTeile.Alle(Cv(d))[1].Id);
            Tap(w, "cv-abs-interessen-auge"); Assert.DoesNotContain("Laufen", SeitenText(w)); Assert.True(d.Undo()); w.Show(K); Settle(); Assert.Contains("Laufen", SeitenText(w));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: eigener Abschnitt – anlegen, umbenennen, auf der Seite schreiben, löschen")]
    public void Own_section()
    {
        var (w, d, _) = Auf();
        try
        {
            w.CvNeuerAbschnitt(d, "Projekte", "- Aufgabe"); w.Show(K); Settle(); var id = d.Text("teil", ""); Assert.True(CvTeile.IstFrei(id));
            w.Find<TextBox>("cv-abs-titel").Focus(); w.Find<TextBox>("cv-abs-titel").SelectAll(); w.KeyTextInput("Meine Projekte"); w.Find<TextBox>("cv-abs-text").Focus(); Settle(); Assert.Contains("MEINE PROJEKTE", SeitenText(w).ToUpperInvariant());
            Oeffne(w, "frei." + id); Offen(w)!.SelectAll(); w.KeyTextInput("- Digitale Ablage eingeführt"); Taste(w, PhysicalKey.Escape); Assert.Contains("Digitale Ablage eingeführt", SeitenText(w));
            Tap(w, $"cv-abs-{id}-del"); Assert.DoesNotContain("Digitale Ablage", SeitenText(w)); Assert.True(d.Undo()); Assert.Contains(CvTeile.Alle(Cv(d)), x => x.Id == id);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Vorlage, Farbe (auch eigene), Schrift, Größe, Abstände und Sprache wirken sofort auf die Seite; falsche Farbe wird erklärt")]
    public void Design()
    {
        var (w, d, _) = Auf();
        try
        {
            Tap(w, "cv-layout-modern"); Assert.Contains(w.CvBlaetter[0].Seite.Teile, t => t.Art == "flaeche" && t.H > 290);
            w.Find<TextBox>("cv-accent-eigen").Focus(); w.Find<TextBox>("cv-accent-eigen").SelectAll(); w.KeyTextInput("#112233"); w.Find<TextBox>("cv-abs-titel").Focus(); Settle(); Assert.Equal("#112233", Cv(d).Akzent); Assert.Equal("#112233", w.CvBlaetter[0].Seite.Teile.First(t => t.Art == "flaeche").Farbe);
            w.Find<TextBox>("cv-accent-eigen").Focus(); w.Find<TextBox>("cv-accent-eigen").SelectAll(); w.KeyTextInput("blau"); w.Find<TextBox>("cv-abs-titel").Focus(); Settle(); Assert.Equal("#112233", Cv(d).Akzent); Assert.Contains("#RRGGBB", w.ProgramMessage(K));
            void Wahl(string n, int i) { w.Find<ComboBox>(n).SelectedIndex = i; Settle(); }
            double Hoehe() => w.CvBlaetter.Sum(b => b.Seite.Teile.Where(t => t.Art == "text" && t.X > 70).Max(t => t.Basis)); var h = Hoehe();
            Wahl("cv-font", Array.IndexOf(CvSatz.Schriften, "Georgia")); Assert.All(w.CvBlaetter[0].Seite.Teile.Where(t => t.Art == "text"), t => Assert.Equal("Georgia", t.Schrift));
            Wahl("cv-size", 3); Wahl("cv-spacing", 2); Assert.True(Hoehe() > h + 10); Wahl("cv-kopfsprache", 1); Assert.Contains("PRESENT", SeitenText(w).ToUpperInvariant()); Assert.Equal("en", Cv(d).Sprache);
        }
        finally { w.Close(); }
    }

    static void Lang(MainWindow w, ProgramDocument d, string layout)
    {
        w.CvChange(d, "Test", a => { a.Cv.Layout = layout; for (var i = 0; i < 9; i++) a.Cv.Stationen.Add(new CvStation { Id = "x" + i, Titel = "Aushilfe im Verkauf " + i, Firma = "Beispielmarkt", Ort = "Musterstadt", Von = $"01.200{i}", Bis = $"12.200{i}", Text = "Kasse und Warenannahme im laufenden Betrieb mit wechselnden Schichten und Vertretung der Marktleitung\nBeratung an der Theke\nInventur" }); });
        w.Show(K); Settle();
    }

    [AvaloniaTheory(DisplayName = "T-0829a Bewerbung: Seite und PDF stimmen überein – gleiche Seitenzahl, gleicher Umbruch, Druckbild Zeile für Zeile an derselben Stelle")]
    [InlineData("klassisch")]
    [InlineData("modern")]
    [InlineData("kompakt")]
    public void Page_equals_pdf(string layout)
    {
        var (w, d, root) = Auf();
        try
        {
            Lang(w, d, layout); var pdf = Path.Combine(root, "cv.pdf"); var n = CvPdf.Write(Cv(d), pdf); Assert.True(n > 1); Assert.Equal(n, w.CvBlaetter.Count);
            for (var s = 0; s < n; s++)
            {
                var blatt = w.CvBlaetter[s]; using var rt = new RenderTargetBitmap(new PixelSize(2100, 2970), new Vector(240, 240)); rt.Render(blatt); using var ms = new MemoryStream(); rt.Save(ms); ms.Position = 0;
                // Pixel der Oberfläche gibt es nur mit TRENDO_TEST_BILDER=1; sonst prüft der Test das PDF gegen die Maße der Teile, die die Seite zeichnet
                using var a = Environment.GetEnvironmentVariable("TRENDO_TEST_BILDER") == "1" ? SkiaSharp.SKBitmap.Decode(ms) : null; using var b = PdfView.RenderSk(pdf, s, 254);
                Assert.InRange(Math.Abs(2100 - b.Width), 0, 3);
                // je Textstück: Tinte (Abweichung vom Grund) im Kasten – linke und rechte Kante und Grundlinie auf ±0,6 mm
                foreach (var t in blatt.Seite.Teile.Where(t => t.Art == "text" && t.Text.Trim().Length > 2))
                {
                    var y = Tinte(b, t); Assert.True(y[0] >= t.X * 10 - 7 && y[2] <= (t.X + t.W) * 10 + 7 && y[1] < t.Basis * 10 && y[3] >= t.Basis * 10 - 3, $"Seite {s + 1} „{t.Text}“: {string.Join(" ", y)} gegen X {t.X:0.0} W {t.W:0.0} Basis {t.Basis:0.0}");
                    if (a is null) continue;
                    var x = Tinte(a, t);
                    for (var i = 0; i < 4; i++) Assert.True(Math.Abs(x[i] - y[i]) <= 6, $"Seite {s + 1} „{t.Text}“ Kante {i}: Bildschirm {x[i] / 10.0:0.00} mm, PDF {y[i] / 10.0:0.00} mm");
                }
            }
        }
        finally { w.Close(); }
    }

    static double[] Tinte(SkiaSharp.SKBitmap b, SatzTeil t)
    {
        double l = 1e9, o = 1e9, r = -1, u = -1; var h = t.Pt * 0.3528; int x0 = Math.Max(0, (int)(t.X * 10) - 6), x1 = Math.Min(b.Width - 1, (int)((t.X + t.W) * 10) + 6), y0 = Math.Max(0, (int)((t.Basis - h * 0.95) * 10)), y1 = Math.Min(b.Height - 1, (int)((t.Basis + h * 0.28) * 10));
        var g = b.GetPixel(x0, y0);
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                var c = b.GetPixel(x, y); if (Math.Abs(c.Red - g.Red) + Math.Abs(c.Green - g.Green) + Math.Abs(c.Blue - g.Blue) < 150) continue;
                l = Math.Min(l, x); r = Math.Max(r, x); o = Math.Min(o, y); u = Math.Max(u, y);
            }
        return [l, o, r, u];
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Anschreiben auf der Seite schreiben – der Entwurf wird zum eigenen Text, Betreff ändert die Stelle; PDF hat dieselben Seiten")]
    public void Letter_on_page()
    {
        MainWindow.CvNowOverride = () => new DateTime(2026, 11, 15); var (w, d, root) = Auf();
        try
        {
            Tap(w, "cv-tab-anschreiben"); Assert.Contains("Entwurf aus deinen Angaben", w.Find<TextBlock>("cv-preview-pages").Text); Assert.Equal("", MainWindow.CvOf(d).Anschreiben);
            Oeffne(w, "brief.text"); Offen(w)!.SelectAll(); w.KeyTextInput("Ihre Anzeige passt genau zu mir."); Taste(w, PhysicalKey.Escape);
            Assert.Equal("Sehr geehrte Frau Beispiel,\n\nIhre Anzeige passt genau zu mir.", MainWindow.CvOf(d).Anschreiben.Replace("\r", "")); Assert.DoesNotContain("Entwurf aus", w.Find<TextBlock>("cv-preview-pages").Text);
            w.Find<TextBox>("cv-job-firma").Focus(); w.Find<TextBox>("cv-job-firma").SelectAll(); w.KeyTextInput("Neue Firma GmbH"); w.Find<TextBox>("cv-job-position").Focus(); Settle(); Assert.Contains("Neue Firma GmbH", SeitenText(w));
            Tap(w, "cv-tab-mappe"); Assert.Equal(3, w.CvBlaetter.Count); Assert.Contains("Neue Firma GmbH", string.Join(" ", w.CvBlaetter[0].Seite.Teile.Select(t => t.Text)));
            w.Find<CheckBox>("cv-cover").IsChecked = false; Settle(); Assert.Equal(2, w.CvBlaetter.Count);
        }
        finally { MainWindow.CvNowOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Stationen links ziehen, „Neueste zuerst“ stellt zurück; neue Station öffnet ihre Felder und erscheint beim Tippen auf der Seite")]
    public void Stations()
    {
        var (w, d, _) = Auf();
        try
        {
            V<Border>(w, "cv-st-griff-1").BringIntoView(); Settle();
            Drag(w, Mitte(w, w.Find<Border>("cv-st-griff-1")), Mitte(w, w.Find<Border>("cv-st-griff-0")) - new Point(0, 12)); Assert.Equal(["s2", "s1"], CvTeile.Stationen(Cv(d)).Select(s => s.Id)); Assert.True(Cv(d).StationenVonHand);
            Tap(w, "cv-st-datum"); Assert.Equal("s1", CvTeile.Stationen(Cv(d))[0].Id); Assert.DoesNotContain(w.GetVisualDescendants().OfType<Button>(), b => b.Name == "cv-st-datum");
            Tap(w, "cv-station-add"); var i = CvTeile.Stationen(Cv(d)).FindIndex(s => s.Id == d.Text("eintrag", "")); var t = w.Find<TextBox>($"cv-st-{i}-titel"); t.Focus(); w.KeyTextInput("Praktikum Versand"); w.Find<TextBox>($"cv-st-{i}-firma").Focus(); Settle();
            Assert.Contains("Praktikum Versand", SeitenText(w)); Assert.True(w.Find<TextBox>($"cv-st-{i}-firma").IsFocused, "das Feld links behält den Cursor");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: JSON-Resume-Datei einlesen behält Gestaltung und Foto, Strg+Z holt den alten Lebenslauf; kaputte Datei meldet Klartext und ändert nichts; Export schreibt sie zurück")]
    public void Import_export()
    {
        var (w, d, root) = Auf();
        try
        {
            w.CvChange(d, "x", a => { a.Cv.Layout = "modern"; a.Cv.Person.Foto = "bild.png"; }); var f = Path.Combine(root, "cv.json");
            File.WriteAllText(f, """{"basics":{"name":"Max Beispiel","label":"Koch"},"work":[{"name":"Gasthaus","position":"Koch","startDate":"2022-04"}]}"""); w.PickOverride = _ => Task.FromResult<string[]?>([f]);
            Tap(w, "prog-cmd-cv-import"); for (var i = 0; i < 200 && Cv(d).Person.Name != "Max Beispiel"; i++) { Thread.Sleep(10); Settle(); }
            Assert.Equal(("Max Beispiel", "modern", "bild.png"), (Cv(d).Person.Name, Cv(d).Layout, Cv(d).Person.Foto)); Assert.Contains("Gasthaus", SeitenText(w));
            var kaputt = Path.Combine(root, "k.json"); File.WriteAllText(kaputt, "{nein"); Assert.Contains("JSON", Assert.Throws<InvalidDataException>(() => w.CvImport(d, kaputt)).Message); Assert.Equal("Max Beispiel", Cv(d).Person.Name);
            var ex = MainWindow.Programs[K].Exports.Single(e => e.Name == "jsonresume"); var aus = ex.Write(d, Path.Combine(root, "aus.json")); Assert.Equal("Gasthaus", JsonResume.Lesen(File.ReadAllText(aus)).Stationen[0].Firma);
            Assert.True(d.Undo()); Assert.Equal("Erika Muster", Cv(d).Person.Name);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: leere Vorlage zeigt den Hinweis nur auf dem Bildschirm, erster Schritt springt zum Namen; Anzeigegröße wechselt, jede Stelle hat einen Namen für Bildschirmleser")]
    public void Empty_zoom_names()
    {
        var (w, d, _) = Auf("leer", UserLevel.Einfach);
        try
        {
            Assert.NotNull(w.Find<TextBlock>("cv-blatt-hinweis")); Assert.DoesNotContain("Hinweis", SeitenText(w));
            Oeffne(w, "person.name"); w.KeyTextInput("Erika Muster"); Taste(w, PhysicalKey.Tab); Assert.Equal("Erika Muster", Cv(d).Person.Name);
            var b = w.Find<Viewbox>("cv-seiten").Bounds.Width; w.Find<ComboBox>("cv-zoom").SelectedIndex = 1; Settle(); w.UpdateLayout(); Assert.True(w.Find<Viewbox>("cv-seiten").Bounds.Width < b); var sv = w.Find<ScrollViewer>("cv-seiten-scroll"); Assert.True(sv.Extent.Height <= sv.Viewport.Height + 2, "ganze Seite passt");
            w.Find<ComboBox>("cv-zoom").SelectedIndex = 3; Settle(); w.UpdateLayout(); Assert.Equal(1191, w.Find<Viewbox>("cv-seiten").Bounds.Width, 0);
            Tap(w, "cv-design"); Tap(w, "cv-layout-kompakt"); Assert.Equal("kompakt", Cv(d).Layout);
            foreach (var s in w.CvBlaetter[0].GetVisualDescendants().OfType<Button>()) Assert.False(string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(s)), s.Name);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a Bewerbung: Foto wählen, auf der Seite anklicken und wechseln, entfernen, rückgängig")]
    public void Photo_on_page()
    {
        var (w, d, root) = Auf();
        try
        {
            string Bild(string n) { var f = Path.Combine(root, n); File.WriteAllBytes(f, Trendo.Core.Mesh3D.Png(90, 120, new byte[90 * 120 * 3])); return f; }
            var (eins, zwei) = (Bild("eins.png"), Bild("zwei.png")); var wahl = eins; w.PickOverride = _ => Task.FromResult<string[]?>([wahl]);
            void Warte(string f) { for (var i = 0; i < 200 && Cv(d).Person.Foto != f; i++) { Thread.Sleep(10); Settle(); } Assert.Equal(f, Cv(d).Person.Foto); }
            Tap(w, "cv-abs-person"); Tap(w, "cv-photo-add"); Warte(eins); Assert.Contains(w.CvBlaetter[0].Seite.Teile, t => t.Art == "bild" && t.Datei == eins);
            wahl = zwei; RealClick(w, Stelle(w, "person.foto")); Warte(zwei); Tap(w, "cv-photo-del"); Assert.DoesNotContain(w.CvBlaetter[0].Seite.Teile, t => t.Art == "bild");
            Assert.True(d.Undo()); Assert.Equal(zwei, Cv(d).Person.Foto);
        }
        finally { w.Close(); }
    }
}
