using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829a2 (Befunde der Abnahme): Text in einem Feld, das direkt auf der Fläche offen ist, geht auf keinem Weg verloren – je Weg einmal für „Bewerbung“ und „Karten“,
/// mit echter Maus und Tastatur und Blick in die geschriebene Datei.</summary>
public class T0829a2Sicher_Ui
{
    const string Cv = MainWindow.CvKey, Card = MainWindow.CardKey;
    static (MainWindow W, ProgramDocument D, string Root) Auf(string key, int lv = UserLevel.Profi)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(lv); w.Show(key); Settle();
        RealClick(w, w.Find<Button>("prog-tpl-" + (key == Cv ? "beispiel" : "geburtstag"))); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(key); Settle(); }
        return (w, w.ProgramActive(key)!, root);
    }
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static TextBox? Offen(MainWindow w, string key) { Settle(); return key == Cv ? w.CvBlaetter.Select(b => b.Offen).FirstOrDefault(t => t is not null) : w.VecEditors[Card].OpenText; }
    static string Wert(ProgramDocument d, string key) => key == Cv ? MainWindow.CvOf(d).Cv.Person.Name : MainWindow.CardOf(d).Vorne.Texte[0].Text;
    static string Alt(string key) => key == Cv ? "Erika Muster" : "Alles Gute";
    static Point Auf(MainWindow w) { var ed = w.VecEditors[Card]; w.UpdateLayout(); var s = ed.Doc.Shapes[0]; return ed.Surface.TranslatePoint(new Point(s.Cx, s.Cy), w)!.Value; }
    /// <summary>T-0829e5: zwei Klicks mit fest gleichem Zeitstempel. Unter Last lagen zwischen ihnen mehr als die 500 ms eines Doppelklicks – dann öffnete sich das Feld nicht.
    /// Die Prüfumgebung nimmt die Zeit aus einer Stoppuhr im Fenster; sie steht während der Klicks still. Ohne Stoppuhr schlägt der Test fehl, statt still wieder von der Last abzuhängen.</summary>
    internal static void Doppelklick(MainWindow w, Point p, int pause = 0)
    {
        var fenster = w.PlatformImpl!; var uhr = fenster.GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Select(f => f.GetValue(fenster)).OfType<System.Diagnostics.Stopwatch>().Single();
        Assert.True(uhr.IsRunning); uhr.Stop(); try { for (var i = 0; i < 2; i++) { if (i > 0 && pause > 0) Thread.Sleep(pause); w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); } } finally { uhr.Start(); }
    }

    [AvaloniaFact(DisplayName = "T-0829e5: der Doppelklick des Tests öffnet das Kartenfeld auch, wenn der Rechner zwischen den Klicks 700 ms hängt")]
    public void Doppelklick_unter_last()
    {
        var (w, _, _) = Auf(Card); try { Doppelklick(w, Auf(w), 700); Assert.Equal(Alt(Card), Offen(w, Card)?.Text); } finally { w.Close(); }
    }

    /// <summary>Das Feld auf der Fläche mit der Maus öffnen und (freiwillig) etwas schreiben – es bleibt offen.</summary>
    static TextBox Oeffne(MainWindow w, string key, string? text)
    {
        if (key == Cv) { var b = w.CvBlaetter[0].Stelle("person.name")!; b.BringIntoView(); Settle(); RealClick(w, b); }
        else { var p = Auf(w); Doppelklick(w, p); }
        var t = Offen(w, key); Assert.NotNull(t); Assert.True(t.IsFocused); Assert.Equal(Alt(key), t.Text);
        if (text is not null) { w.KeyTextInput(text); Settle(); Assert.Equal(text, Offen(w, key)?.Text); }
        return t;
    }
    static void Menue(MainWindow w, Key k, PhysicalKey p, string eintrag)
    {
        void Press(Key x, RawInputModifiers m, PhysicalKey q) { w.KeyPress(x, m, q, null); Settle(); w.KeyRelease(x, m, q, null); Settle(); }
        w.KeyPress(Key.LeftAlt, RawInputModifiers.Alt, PhysicalKey.AltLeft, null); Settle(); Press(k, RawInputModifiers.Alt, p); w.KeyRelease(Key.LeftAlt, RawInputModifiers.None, PhysicalKey.AltLeft, null); Settle();
        // der Eintrag kann auch unter „…“ stehen (schmale Leiste) – deshalb nach der Beschriftung suchen, wie es die Person tut
        string Da() => (w.FocusManager?.GetFocusedElement() as MenuItem)?.Header switch { Grid g => g.Children.OfType<Avalonia.Controls.Primitives.AccessText>().First().Text ?? "", string t => t, _ => "" };
        for (var i = 0; i < 25 && Da().Replace("_", "") != eintrag; i++) Press(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown);
        Assert.Equal(eintrag, Da().Replace("_", ""));
        Press(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter);
    }
    static string Datei(ProgramDocument d) { Assert.NotNull(d.Path); return Wert2(ProgramDocument.Load(d.Path)); }
    static string Wert2(ProgramDocument d) => Wert(d, d.Data.ContainsKey("akte") ? Cv : Card);

    [AvaloniaTheory(DisplayName = "T-0829a2 (1, 3) Strg+S bei offenem Feld: der Text steht in der Datei, erst dann heißt es „Gespeichert“")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Strg_s(string key)
    {
        var (w, d, _) = Auf(key);
        try { Oeffne(w, key, "Neuer Text"); Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(key)); Assert.Equal("Neuer Text", Datei(d)); Assert.False(d.Dirty); }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1, 3) Datei ▸ Speichern bei offenem Feld: der Text steht in der Datei")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Menue_speichern(string key)
    {
        var (w, d, _) = Auf(key);
        try { Oeffne(w, key, "Neuer Text"); Menue(w, Key.D, PhysicalKey.D, "Speichern"); Assert.Equal("Neuer Text", Datei(d)); Assert.False(d.Dirty); Assert.StartsWith("Gespeichert", w.ProgramMessage(key)); }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1) Autosichern bei offenem Feld: der Text steht in der Datei, das Feld bleibt offen und man schreibt weiter; alles zusammen ist ein Rückgängig-Schritt")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Autosichern(string key)
    {
        var (w, d, _) = Auf(key);
        try
        {
            w.AutoSaveDocs = true; var t = Oeffne(w, key, "Neuer"); w.ProgramAutosaveNow(); Settle(); Assert.Equal("Neuer", Datei(d)); Assert.Same(t, Offen(w, key)); Assert.True(t.IsFocused);
            w.KeyTextInput(" Text"); Settle(); w.ProgramAutosaveAll(); Settle(); Assert.Equal("Neuer Text", Datei(d)); Assert.Same(t, Offen(w, key));
            Taste(w, PhysicalKey.Escape); Assert.Equal("Neuer Text", Wert(d, key)); Assert.Null(Offen(w, key)); Taste(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(Alt(key), Wert(d, key));
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1) Notsicherung (automatisches Speichern aus) nimmt den Text aus dem offenen Feld mit")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Notsicherung(string key)
    {
        var (w, d, root) = Auf(key);
        try { Oeffne(w, key, "Neuer Text"); w.ProgramAutosaveAll(); var f = Directory.GetFiles(root, "*" + d.Id + "*", SearchOption.AllDirectories).Single(x => x.EndsWith(ProgramDocument.Extension)); Assert.Equal("Neuer Text", Wert2(ProgramDocument.Load(f))); Assert.NotNull(Offen(w, key)); }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1) Zeitgeber: eine Sekunde nach dem Tippen steht der Text im Dokument, das Feld bleibt offen")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public async Task Zeitgeber(string key)
    {
        var (w, d, _) = Auf(key);
        try { var t = Oeffne(w, key, "Neuer Text"); var sw = System.Diagnostics.Stopwatch.StartNew(); while (Wert(d, key) != "Neuer Text" && sw.ElapsedMilliseconds < 8000) { await Task.Delay(20); Settle(); } Assert.Equal("Neuer Text", Wert(d, key)); Assert.Same(t, Offen(w, key)); }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (3) Datei ▸ Exportieren bei offenem Feld: die Ausgabe enthält den Text")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Export(string key)
    {
        var (w, _, root) = Auf(key);
        try
        {
            Oeffne(w, key, "Neuer Text"); var mi = w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().First(m => m.Name == "menu-prog-export-" + (key == Cv ? "jsonresume" : "pdf"));
            mi.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle(); var f = w.ProgramMessage(key)["Exportiert: ".Length..].Trim(); Assert.True(File.Exists(f), f);
            if (key == Cv) { Assert.Contains("Neuer Text", File.ReadAllText(f)); return; }
            // Druck-PDF: Bild für Bild wie eine Karte, in der der Text schon steht
            var soll = KartenVorlagen.Neu("geburtstag"); soll.Vorne.Texte[0].Text = "Neuer Text"; var g = Path.Combine(root, "soll.pdf"); KartenPdf.Write(soll, g);
            var alt = Path.Combine(root, "alt.pdf"); KartenPdf.Write(KartenVorlagen.Neu("geburtstag"), alt); byte[] Seiten(string x) => [.. Enumerable.Range(0, 2).SelectMany(i => { using var b = PdfView.RenderSk(x, i, 72); return b.Bytes; })];
            Assert.Equal(Seiten(g), Seiten(f)); Assert.NotEqual(Seiten(alt), Seiten(f));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (2) Bearbeiten ▸ Rückgängig bei offenem Feld nimmt genau das Getippte zurück, Wiederholen bringt es wieder; ohne Änderung bleibt Wiederholen erhalten")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Menue_rueckgaengig(string key)
    {
        var (w, d, _) = Auf(key);
        try
        {
            if (key == Cv) w.CvChange(d, "Vorher", a => a.Cv.Person.Titel = "Vorher"); else w.CardChange(d, "Vorher", k => k.Ort = "Vorher");
            string Vor() => key == Cv ? MainWindow.CvOf(d).Cv.Person.Titel : MainWindow.CardOf(d).Ort; w.Show(key); Settle();
            Oeffne(w, key, "Neuer Text"); Menue(w, Key.B, PhysicalKey.B, "Rückgängig: " + (key == Cv ? "Name" : "Text geändert")); Assert.Equal(Alt(key), Wert(d, key)); Assert.Equal("Vorher", Vor()); Assert.True(d.CanRedo); Assert.Null(Offen(w, key));
            Menue(w, Key.B, PhysicalKey.B, "Wiederholen"); Assert.Equal("Neuer Text", Wert(d, key)); Assert.Equal("Vorher", Vor());
            // offen, aber nichts geändert: Rückgängig nimmt den vorigen Schritt, Wiederholen bleibt möglich
            Taste(w, PhysicalKey.Z, RawInputModifiers.Control); if (Wert(d, key) != Alt(key)) { Assert.True(d.Undo()); w.Show(key); Settle(); }
            Oeffne(w, key, null); Menue(w, Key.B, PhysicalKey.B, "Wiederholen"); Assert.Equal("Neuer Text", Wert(d, key));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1) Strg+W bei offenem Feld: der Text steht in der Datei (automatisches Speichern) bzw. in der Notsicherung")]
    [InlineData(Cv, true)]
    [InlineData(Card, true)]
    [InlineData(Cv, false)]
    [InlineData(Card, false)]
    public void Strg_w(string key, bool auto)
    {
        var (w, d, root) = Auf(key);
        try
        {
            w.AutoSaveDocs = auto; Oeffne(w, key, "Neuer Text"); Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Empty(w.ProgramDocs(key));
            if (auto) Assert.Equal("Neuer Text", Datei(d)); else Assert.Equal("Neuer Text", Wert2(ProgramDocument.Load(Directory.GetFiles(root, "*" + d.Id + "*", SearchOption.AllDirectories).Single(x => x.EndsWith(ProgramDocument.Extension)))));
        }
        finally { w.AutoSaveDocs = false; w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1) Fenster schließen bei offenem Feld: der Text steht in der Datei")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Fenster_zu(string key)
    {
        var (w, d, _) = Auf(key); w.AutoSaveDocs = true; Oeffne(w, key, "Neuer Text"); w.Close(); Settle(); Assert.Equal("Neuer Text", Datei(d));
    }

    [AvaloniaTheory(DisplayName = "T-0829a2 (1, 4) Anderes Dokument wählen bei offenem Feld: der Text bleibt im richtigen Dokument, die Fläche zeigt das gewählte")]
    [InlineData(Cv)]
    [InlineData(Card)]
    public void Dokumentwechsel(string key)
    {
        var (w, d, _) = Auf(key);
        try
        {
            var zwei = w.ProgramNew(key, key == Cv ? "beispiel" : "geburtstag"); w.Show(key); Settle(); Assert.Same(zwei, w.ProgramActive(key));
            Oeffne(w, key, "Im zweiten"); RealClick(w, V<Button>(w, "prog-tab-0")); Settle(); Assert.Same(d, w.ProgramActive(key)); Assert.Equal("Im zweiten", Wert(zwei, key)); Assert.Equal(Alt(key), Wert(d, key)); Zeigt(w, key, Alt(key));
            Oeffne(w, key, "Im ersten"); Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Equal("Im ersten", Wert(d, key)); Assert.Same(zwei, w.ProgramActive(key)); Assert.Equal("Im zweiten", Wert(zwei, key)); Zeigt(w, key, "Im zweiten");
        }
        finally { w.Close(); }
    }
    static void Zeigt(MainWindow w, string key, string text)
    {
        if (key == Cv) { var host = V<Viewbox>(w, "cv-seiten"); var blatt = host.GetLogicalDescendants().OfType<SatzBlatt>().First(); Assert.Contains(blatt.Seite.Teile, t => t.Text == text); Assert.Contains(w.CvBlaetter[0], host.GetLogicalDescendants().OfType<SatzBlatt>()); }
        else Assert.Equal(text, w.VecEditors[Card].Doc.Shapes[0].Text);
    }

    [AvaloniaFact(DisplayName = "T-0829a2 (4) Ein Feld des verdeckten Dokuments zeichnet nie über das sichtbare – Bewerbung und Karten")]
    public void Verdecktes_dokument_zeichnet_nicht()
    {
        foreach (var key in new[] { Cv, Card })
        {
            var (w, d, _) = Auf(key);
            try
            {
                if (key == Cv) { w.Find<TextBox>("cv-abs-titel").Focus(); w.KeyTextInput("X"); } // Feld links, das beim Wechsel erst durch das Ablösen übernimmt
                else { var p = Auf(w); RealClickAt(w, p); w.Find<TextBox>("cards-t-text").Focus(); w.Find<TextBox>("cards-t-text").SelectAll(); w.KeyTextInput("Verdeckt"); }
                var zwei = w.ProgramNew(key, key == Cv ? "beispiel" : "geburtstag"); w.Show(key); Settle(); Assert.Same(zwei, w.ProgramActive(key)); Zeigt(w, key, Alt(key));
                if (key == Card) { Assert.Equal("Verdeckt", Wert(d, key)); w.CardSelChange(d, [MainWindow.CardOf(d).Vorne.Texte[0].Id], "Text", s => s.Text = "Noch einmal"); Zeigt(w, key, Alt(key)); }
                else Assert.Contains("X", CvTeile.Titel(MainWindow.CvOf(d).Cv, CvTeile.Alle(MainWindow.CvOf(d).Cv).First(x => x.Id == "beruf")));
            }
            finally { w.Close(); }
        }
    }
    static void RealClickAt(MainWindow w, Point p) { w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); }

    [AvaloniaFact(DisplayName = "T-0829a2 Erster Klick nach dem Schreiben wirkt: Karten „＋ Text“ und Seitenwechsel")]
    public void Erster_klick_karten()
    {
        var (w, d, _) = Auf(Card);
        try
        {
            RealClick(w, V<Button>(w, "cards-lib-text")); Settle(); Oeffne(w, Card, "Hoch sollst du leben"); var n = MainWindow.CardOf(d).Vorne.Texte.Count;
            RealClick(w, V<Button>(w, "cards-text-titel")); Settle(); Assert.Equal("Hoch sollst du leben", Wert(d, Card)); Assert.Equal(n + 1, MainWindow.CardOf(d).Vorne.Texte.Count);
            if (Offen(w, Card) is not null) Taste(w, PhysicalKey.Escape);
            var p = Auf(w); for (var i = 0; i < 2; i++) { w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); } Assert.NotNull(Offen(w, Card)); w.KeyTextInput("Noch einer"); Settle();
            RealClick(w, V<Button>(w, "cards-page-hinten")); Settle(); Assert.Equal("hinten", MainWindow.CardPage(d)); Assert.Equal("Noch einer", Wert(d, Card));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829a2 Erster Klick nach dem Schreiben wirkt: Bewerbung – linke Liste, linkes Feld (Cursor bleibt dort, Anzeige zieht nach) und Ansicht wechseln")]
    public void Erster_klick_bewerbung()
    {
        var (w, d, _) = Auf(Cv);
        try
        {
            Oeffne(w, Cv, "Erika Eins"); RealClick(w, V<Button>(w, "cv-abs-kenntnisse")); Settle(); Assert.Equal("kenntnisse", d.Text("teil", "")); Assert.Equal("Erika Eins", Wert(d, Cv)); Zeigt(w, Cv, "Erika Eins");
            RealClick(w, V<Button>(w, "cv-abs-person")); Settle(); var b = w.CvBlaetter[0].Stelle("person.name")!; RealClick(w, b); w.KeyTextInput("Erika Zwei"); Settle();
            RealClick(w, V<TextBox>(w, "cv-p-telefon")); Settle(); Assert.Equal("cv-p-telefon", (w.FocusManager?.GetFocusedElement() as Control)?.Name); Assert.Equal("Erika Zwei", w.Find<TextBox>("cv-p-name").Text); Zeigt(w, Cv, "Erika Zwei");
            RealClick(w, w.CvBlaetter[0].Stelle("person.name")!); w.KeyTextInput("Erika Drei"); Settle(); RealClick(w, V<Button>(w, "cv-tab-anschreiben")); Settle(); Assert.Equal("anschreiben", d.Text("view", "")); Assert.Equal("Erika Drei", Wert(d, Cv));
            // umgekehrt: links schreiben, dann eine Stelle auf der Seite anklicken – sie öffnet sich mit dem ersten Klick
            RealClick(w, V<Button>(w, "cv-tab-lebenslauf")); Settle(); var links = V<TextBox>(w, "cv-p-telefon"); links.Focus(); links.SelectAll(); w.KeyTextInput("0171 5550000"); RealClick(w, w.CvBlaetter[0].Stelle("person.name")!); Settle();
            Assert.Equal("0171 5550000", MainWindow.CvOf(d).Cv.Person.Telefon); Assert.Equal("Erika Drei", Offen(w, Cv)?.Text); Zeigt(w, Cv, "Erika Drei"); Assert.Contains(w.CvBlaetter[0].Seite.Teile, t => t.Text.Contains("0171 5550000"));
        }
        finally { w.Close(); }
    }
}
