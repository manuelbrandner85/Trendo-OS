using System.Reflection;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Desktop;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825a „Desktop-Programme“ vom Zeichnen bis zur EXE. Gebaute Programme laufen hier ohne sichtbares Fenster: Ihr erzeugter Code wird geladen und echt bedient.</summary>
[Collection("Claude")]
public class T0825aDesktop_Ui
{
    const string PA = MainWindow.DesktopappKey;
    static PaBuch B(ProgramDocument d) => MainWindow.PaBuchVon(d);
    static void Zeige(MainWindow w, ProgramDocument d, string a) { w.PaZeige(d, a); w.Show(PA); Settle(); Assert.Null(w.TryFind<Control>("pa-fehler")); }
    static void Waehle(MainWindow w, string name, string text) { var c = w.Find<ComboBox>(name); var i = c.Items.Cast<object>().ToList().FindIndex(x => (x as ComboBoxItem)?.Content?.ToString() == text || x.ToString() == text); Assert.True(i >= 0, name + ": " + text); c.SelectedIndex = i; Settle(); }
    static List<string> Ersatz(MainWindow w, int exit = 0, string fehler = "") { var l = new List<string>(); w.PaStartErsatz = (exe, _, _) => { Assert.True(File.Exists(exe)); l.Add(Path.GetFileName(exe)); return Task.FromResult(new EwProzess.Ergebnis(exit, "", fehler, false, false, TimeSpan.Zero)); }; return l; }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Menüleiste: Knopfleiste aus → jedes Element, Fenster, Menüpunkt, Regel, Code, Ausrichten, Entfernen und alle Ansichten über das Menü, ruhig in jeder Vorlage; der goldene Hauptschritt ist der nächste Schritt", Timeout = 300_000)]
    public void Menue_alles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(PA); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(PA)!; string Haupt() => MainWindow.Programs[PA].MainStep!(d)!; Assert.Equal("pa-neu-knopf", Haupt()); foreach (var a in Desktopbuch.Ansichten) { Menue(w, PA, "pa-v-" + a.Id); Assert.Equal(a.Id, B(d).Ansicht); Assert.Null(w.TryFind<Control>("pa-fehler")); T0825aHilfe.Ruhig(w, "pa-work"); }
            Menue(w, PA, "pa-neu-knopf"); Assert.Equal("pa-regel", Haupt()); foreach (var a in Desktopbuch.Arten) { Menue(w, PA, "pa-neu-" + a.Id); Assert.Equal(a.Id, B(d).Fenster[0].Elemente[^1].Art); T0825aHilfe.Ruhig(w, "pa-work"); } Menue(w, PA, "pa-doppelt"); Assert.Equal(11, B(d).Fenster[0].Elemente.Count); Menue(w, PA, "pa-weg"); Assert.Equal(10, B(d).Fenster[0].Elemente.Count); Menue(w, PA, "pa-tab"); Menue(w, PA, "pa-r-links"); Assert.Contains("mindestens zwei", w.ProgramMessage(PA));
            Menue(w, PA, "pa-menue"); T0825aHilfe.Ruhig(w, "pa-work"); Assert.Single(B(d).Fenster[0].Menue); Menue(w, PA, "pa-fenster"); Assert.Equal(2, B(d).Fenster.Count); T0825aHilfe.Ruhig(w, "pa-work"); Menue(w, PA, "pa-fenster-weg"); Assert.Single(B(d).Fenster); Menue(w, PA, "pa-regel"); T0825aHilfe.Ruhig(w, "pa-work"); Assert.Equal("klick", B(d).Regeln[0].Ereignis); Assert.Equal("pa-starten", Haupt()); Menue(w, PA, "pa-code"); Assert.Contains("Begruessen", B(d).Code); T0825aHilfe.Ruhig(w, "pa-work");
            foreach (var v in new[] { "notizen", "liste", "rechner", "bilder" }) { d = w.ProgramNew(PA, v); w.Show(PA); Settle(); Assert.Equal("pa-starten", Haupt()); foreach (var a in Desktopbuch.Ansichten) { Menue(w, PA, "pa-v-" + a.Id); Assert.Null(w.TryFind<Control>("pa-fehler")); T0825aHilfe.Ruhig(w, "pa-work"); } }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Zeichnen: Element aus der Liste ins Fenster ziehen, schieben mit Einrasten, Größe an der Ecke, Strg-Klick wählt mehrere und richtet aus, Pfeile, Umschalt und Entf; jede Aktion ist ein Rückgängig-Schritt", Timeout = 300_000)]
    public void Zeichnen()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1500; var d = Open(w, PA, "leer"); Zeige(w, d, "entwurf"); PaZeichner Z() => w.Find<PaZeichner>("pa-flaeche"); Point P(double x, double y) => Z().TranslatePoint(new(x, y), w)!.Value; void Zieh(Point a, Point b) { w.MouseMove(a); w.MouseDown(a, MouseButton.Left); w.MouseMove(new((a.X + b.X) / 2, (a.Y + b.Y) / 2)); w.MouseMove(b); w.MouseUp(b, MouseButton.Left); Settle(); } PaElement E(int i) => B(d).Fenster[0].Elemente[i];
            Point K(int i) => w.GetVisualDescendants().OfType<ListBox>().Single(x => x.Name == "pa-kiste").GetVisualDescendants().OfType<ListBoxItem>().ElementAt(i).TranslatePoint(new(20, 10), w)!.Value; Zieh(K(3), P(200, 120)); Assert.Equal(("knopf", 200, 120), (E(0).Art, E(0).X, E(0).Y)); Zieh(K(1), K(1)); Assert.Equal(("feld", 16, 160), (E(1).Art, E(1).X, E(1).Y));
            var h = d.History.Count; Zieh(P(210, 130), P(29, 60)); Assert.Equal((16, 48), (E(0).X, E(0).Y)); Assert.Equal(h + 1, d.History.Count); Zieh(P(16 + 120, 48 + 32), P(219, 88)); Assert.Equal((200, 40), (E(0).B, E(0).H));
            w.MouseDown(P(30, 170), MouseButton.Left, RawInputModifiers.Control); w.MouseUp(P(30, 170), MouseButton.Left, RawInputModifiers.Control); Settle(); Waehle(w, "pa-richten", "Gleiche Höhe"); Assert.Equal(40, E(1).H);
            Z().Focus(); void T(PhysicalKey k, RawInputModifiers m = 0) { w.KeyPressQwerty(k, m); Settle(); } T(PhysicalKey.ArrowRight); Assert.Equal((24, 24), (E(0).X, E(1).X)); T(PhysicalKey.PageDown); Assert.IsType<PaZeichner>(w.FocusManager!.GetFocusedElement()); var b0 = E(0).B + E(1).B; T(PhysicalKey.ArrowRight, RawInputModifiers.Shift); Assert.Equal(b0 + 8, E(0).B + E(1).B); T(PhysicalKey.Delete); Assert.Single(B(d).Fenster[0].Elemente); d.Undo(); Assert.Equal(2, B(d).Fenster[0].Elemente.Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Eigenschaften und Verhalten per Klick: Text, Anker, Einträge, Regel mit Bedingung und Schritt; Vorschau rechnet, filtert, wechselt Fenster und Größe; Befund springt zum Element", Timeout = 300_000)]
    public void Verhalten()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1100; var d = Open(w, PA, "leer"); foreach (var a in new[] { "knopf", "text", "auswahl" }) Tap(w, "prog-cmd-pa-neu-" + a); Zeige(w, d, "entwurf"); var t = w.Find<TextBox>("pa-e-eintraege"); t.Text = "Rot\nGrün"; t.Text += "\nBlau"; Settle(); Assert.Equal(["Rot", "Grün", "Blau"], B(d).Fenster[0].Elemente[2].Eintraege); w.Find<CheckBox>("pa-e-anker-r").IsChecked = true; Settle(); Assert.Equal("lro", B(d).Fenster[0].Elemente[2].Anker);
            Tap(w, "prog-cmd-pa-regel"); Waehle(w, "pa-r-element", "Knopf „Knopf“"); Waehle(w, "pa-r-bedingung", "ein Wert gleich ist"); Assert.Equal("{auswahl}", B(d).Regeln[0].Links); Tippe(w, "pa-r-rechts", "Rot"); Waehle(w, "pa-s0-tat", "Text setzen"); Waehle(w, "pa-s0-ziel", "Text „Text“"); Tippe(w, "pa-s0-wert", "Gewählt: {auswahl}"); Assert.Empty(Desktopbuch.Pruefen(B(d))); Zeige(w, d, "vorschau"); Control S(string n) => w.Find<ContentControl>("pa-schau").GetVisualDescendants().OfType<Control>().First(c => c.Name == n); void Klick(string n) { S(n).BringIntoView(); Settle(); RealClick(w, (Button)S(n)); Settle(); } Klick("knopf"); Assert.Equal("Gewählt: Rot", ((TextBlock)S("text")).Text);
            d = Open(w, PA, "rechner"); Zeige(w, d, "vorschau"); foreach (var k in new[] { "k5", "k16", "k6", "k8", "k14", "k20" }) Klick(k); Assert.Equal("23", ((TextBlock)S("anzeige")).Text); Klick("k6"); Assert.Equal("8", ((TextBlock)S("anzeige")).Text); Klick("k4"); Klick("k17"); Klick("k20"); Assert.Contains("Durch 0", w.Find<TextBlock>("pa-schau-meldung").Text); Assert.Equal("8÷0", ((TextBlock)S("anzeige")).Text);
            d = Open(w, PA, "liste"); d.Edit("x", x => x["fenster"]![0]!["elemente"]!.AsArray().First(e => e!["id"]!.ToString() == "eintrag")!["hinweis"] = "Datei oder Ordner"); Zeige(w, d, "vorschau"); Assert.False(((TextBox)S("eintrag")).IsReadOnly); ((TextBox)S("suche")).Text = "ro"; Settle(); Assert.Equal(1, ((ListBox)S("liste")).ItemCount); var b0 = S("liste").Bounds.Width; Waehle(w, "pa-schau-groesse", "Anderthalbmal so groß"); Assert.True(S("liste").Bounds.Width > b0 + 200); Assert.Equal("ro", ((TextBox)S("suche")).Text); Tap(w, "pa-b-neustart"); Assert.Equal("", ((TextBox)S("suche")).Text);
            d = Open(w, PA, "notizen"); d.Edit("x", x => x["fenster"]![0]!["elemente"]![0]!["name"] = ""); Zeige(w, d, "pruefung"); w.Find<ListBox>("pa-befunde").SelectedIndex = 0; Settle(); Assert.Equal(("entwurf", "notiz"), (B(d).Ansicht, B(d).AktivTeil)); Tippe(w, "pa-e-name", "Notiz"); Assert.Empty(Desktopbuch.Pruefen(B(d)));
        }
        finally { w.Close(); }
    }

    static Control C(Window w, string n) => w.GetLogicalDescendants().OfType<Control>().First(c => c.Name == n);
    static void K(Window w, string n) { C(w, n).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(C(w, n) is MenuItem ? MenuItem.ClickEvent : Button.ClickEvent)); Settle(); }
    /// <summary>Das erzeugte Programm wirklich bauen, laden und sein Hauptfenster ohne Bildschirm öffnen.</summary>
    static async Task<(dynamic Lauf, Window W)> Gebaut(string vorlage, string o, Assembly? fertig = null)
    {
        if (fertig is null) { var r = await DesktopBau.Bauen(DesktopVorlagen.Vorlage(vorlage), Path.Combine(o, vorlage), false, default); Assert.True(r.Ok, r.Meldung); fertig = Assembly.Load(File.ReadAllBytes(Path.ChangeExtension(r.Exe, ".dll"))); }
        var p = fertig.GetType("Programm.Program")!.GetMethod("Bauen")!.Invoke(null, [Path.Combine(o, "daten-" + vorlage)])!; var f = (string?)p.GetType().GetMethod("Laden", [])!.Invoke(p, null); if (f is not null) throw new InvalidDataException(f); var w = (Window)p.GetType().GetMethod("Fensterbau")!.Invoke(p, ["haupt"])!; w.Show(); Settle(); return (p, w);
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Gebaute Vorlagen wirklich bedient: Rechner mit Tastatur, Liste mit Suche, Nachfrage und Merken über den Neustart, Notizen mit zweitem Fenster, Bildbetrachter blättert; kaputte Daten werden zur Seite gelegt", Timeout = 600_000)]
    public async Task Vorlagen()
    {
        if (DesktopBau.Fehlt() is { } fehlt) { Assert.Skip(fehlt); return; } var o = Directory.CreateTempSubdirectory("trendo-pa-ui-").FullName; var offen = new List<Window>();
        try
        {
            var (_, w) = await Gebaut("rechner", o); offen.Add(w); foreach (var c in "(3+4)*2,5") w.KeyTextInput(c.ToString()); Settle(); Assert.Equal("(3+4)×2,5", ((TextBlock)C(w, "anzeige")).Text); C(w, "k5").Focus(); w.KeyPressQwerty(PhysicalKey.Enter, 0); Settle(); Assert.Equal("17,5", ((TextBlock)C(w, "anzeige")).Text); w.KeyPressQwerty(PhysicalKey.Backspace, 0); Settle(); Assert.Equal("17,", ((TextBlock)C(w, "anzeige")).Text); w.KeyPressQwerty(PhysicalKey.Escape, 0); Settle(); Assert.Equal("", ((TextBlock)C(w, "anzeige")).Text);
            var (l, v) = await Gebaut("liste", o); offen.Add(v); var liste = (ListBox)C(v, "liste"); var feld = (TextBox)C(v, "eintrag"); feld.Text = "Käse"; feld.Focus(); v.KeyPressQwerty(PhysicalKey.Enter, 0); Settle(); Assert.Equal((4, "4 Einträge"), (liste.ItemCount, ((TextBlock)C(v, "anzahl")).Text)); ((TextBox)C(v, "suche")).Text = "IL"; Settle(); Assert.Equal(["Milch"], liste.Items.Select(x => x!.ToString())); liste.SelectedIndex = 0; Settle(); Assert.Equal("Milch", feld.Text); feld.Text = "Hafermilch"; K(v, "aendern"); Assert.Equal(["Hafermilch"], liste.Items.Select(x => x!.ToString())); ((TextBox)C(v, "suche")).Text = ""; Settle(); K(v, "sortieren"); Assert.Equal(["Äpfel", "Brot", "Hafermilch", "Käse"], liste.Items.Select(x => x!.ToString()));
            foreach (var (knopf, soll) in new[] { ("dialog_nein", 4), ("dialog_ja", 3) }) { liste.SelectedIndex = 1; Settle(); K(v, "weg"); var frage = Assert.Single(v.OwnedWindows); Assert.Contains("„Brot“", string.Concat(frage.GetLogicalDescendants().OfType<TextBlock>().Select(x => x.Text))); K(frage, knopf); await Until(() => v.OwnedWindows.Count == 0, 5000); Settle(); Assert.Equal(soll, liste.ItemCount); }
            v.Close(); Settle(); Assembly a = ((object)l).GetType().Assembly; (_, v) = await Gebaut("liste", o, a); offen.Add(v); Assert.Equal(["Äpfel", "Hafermilch", "Käse"], ((ListBox)C(v, "liste")).Items.Select(x => x!.ToString())); Assert.Equal("3 Einträge", ((TextBlock)C(v, "anzahl")).Text); v.Close(); Settle(); var datei = Path.Combine(o, "daten-liste", "daten.json"); File.WriteAllText(datei, "{kaputt"); Assert.Contains("beschädigt", (await Assert.ThrowsAsync<InvalidDataException>(() => Gebaut("liste", o, a))).Message); Assert.Equal("{kaputt", File.ReadAllText(Assert.Single(Directory.GetFiles(Path.GetDirectoryName(datei)!, "daten-kaputt-*.json"))));
            var (n, x) = await Gebaut("notizen", o); offen.Add(x); K(x, "m_datum"); Assert.Contains(DateTime.Now.Year.ToString(), ((TextBox)C(x, "notiz")).Text); ((TextBox)C(x, "notiz")).Text = "Hallo 😀"; K(x, "m_ueber"); var zwei = (Window)((object)n).GetType().GetMethod("Fensterbau")!.Invoke((object)n, ["ueber"])!; Assert.True(zwei.IsVisible); Assert.Equal(360, zwei.Width); K(zwei, "zu"); Assert.False(zwei.IsVisible); x.Close(); Settle(); Assert.Equal("Hallo 😀", JsonNode.Parse(File.ReadAllText(Path.Combine(o, "daten-notizen", "daten.json")))!["notiz"]!.ToString());
            var bilder = Directory.CreateDirectory(Path.Combine(o, "fotos")).FullName; foreach (var i in new[] { 1, 2, 3 }) using (var bmp = new Avalonia.Media.Imaging.WriteableBitmap(new PixelSize(40, 30), new Vector(96, 96))) bmp.Save(Path.Combine(bilder, i + ".png")); var (g, y) = await Gebaut("bilder", o); offen.Add(y); ((object)g).GetType().GetMethod("BildZeigen")!.Invoke((object)g, ["bild", Path.Combine(bilder, "1.png")]); foreach (var soll in new[] { "2.png", "3.png", "1.png" }) { K(y, "weiter"); Assert.Equal(soll, ((TextBlock)C(y, "titel")).Text); } K(y, "groesse"); Assert.Equal(Avalonia.Media.Stretch.None, ((Image)C(y, "bild")).Stretch);
        }
        finally { foreach (var f in offen) f.Close(); Settle(); Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Bauen, Starten, Exporte: Verlassen springt nicht zurück, Absturz wird gemeldet, Codefehler springt zur Zeile, EXE, Projekt und Anleitung bleiben nacheinander, kein Benutzerpfad", Timeout = 600_000)]
    public async Task Bauen_Export()
    {
        if (DesktopBau.Fehlt() is { } fehlt) { Assert.Skip(fehlt); return; } var (w, _, root) = Ui.Open();
        try
        {
            var laeufe = Ersatz(w); var d = Open(w, PA, "rechner"); Tap(w, "prog-cmd-pa-starten"); w.Show("home"); Settle(); var wo = w.CurrentView; await T0825aHilfe.Fertig(w, PA); Assert.Equal(wo, w.CurrentView); Assert.Equal(["rechner.exe"], laeufe); Assert.Contains("lief", w.ProgramMessage(PA)); Ersatz(w, 3, "Unhandled: kaputt\n"); w.Show(PA); Settle(); Tap(w, "prog-cmd-pa-starten"); await T0825aHilfe.Fertig(w, PA); Assert.Contains("abgestürzt: Unhandled: kaputt", w.ProgramMessage(PA));
            await T0825aHilfe.Alle(w, PA, root, "programm", "projekt", "liesmich"); Tap(w, "prog-cmd-pa-code"); var t = w.Find<TextBox>("pa-eigen"); t.Text = t.Text!.Replace("_ = p.Meldung", "_ = p.GibtEsNicht"); Settle(); Tap(w, "prog-cmd-pa-bauen"); await T0825aHilfe.Fertig(w, PA); Assert.Contains("gescheitert", w.ProgramMessage(PA)); w.Find<ListBox>("pa-baufehler").SelectedIndex = 0; Settle(); t = w.Find<TextBox>("pa-eigen"); Assert.Contains("GibtEsNicht", t.SelectedText); Assert.DoesNotContain("\n", t.SelectedText);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Fremdes Programm: Öffnen baut und startet nichts, der eigene Code ist lesbar, Bauen und Exporte sind gesperrt, Claude kann nicht vertrauen", Timeout = 300_000)]
    public async Task Fremd()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var laeufe = Ersatz(w); var b = DesktopVorlagen.Vorlage("liste"); b.Code = DesktopCode.Muster + "// boese"; var f = Path.Combine(root, "fremd.tdoc"); new ProgramDocument(MainWindow.DesktopappStudio, "Fremd", Desktopbuch.Json(b)).Save(f); Open(w, PA); var d = w.ProgramOpen(PA, f); foreach (var a in Desktopbuch.Ansichten) { Zeige(w, d, a.Id); Assert.NotNull(w.TryFind<TextBlock>("pa-fremd")); } Zeige(w, d, "code"); Assert.Contains("boese", w.Find<TextBox>("pa-eigen").Text);
            foreach (var c in new[] { "pa-starten", "pa-bauen" }) { BueroAusbau_Ui.Cmd(w, "prog-cmd-" + c); Assert.Contains("kommt nicht von diesem PC", w.ProgramMessage(PA)); } foreach (var e in MainWindow.Programs[PA].Exports) { var z = Path.Combine(root, "x-" + e.Name + e.Extension); await Assert.ThrowsAsync<InvalidOperationException>(() => e.WriteAsync!(d, z)); Assert.False(File.Exists(z)); }
            var m = await PlatteE2E.Bridge(w, PA, Path.Combine(root, "c")); foreach (var (t, a) in new (string, JsonObject)[] { ("befehl", new() { ["name"] = "pa-vertrauen" }), ("klicken", new() { ["ziel"] = "pa-b-vertrauen" }) }) { var r = await PlatteE2E.Rufe(w, m, t, a, true); Assert.True(r.Failed, t + r.Text); } Assert.False(w.EwVertraut(d)); Assert.Empty(laeufe);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Claude baut: Element und Regel anlegen, ändern, bauen und starten, speichern, exportieren ohne Karte; im eigenen Projekt auch mit eigenem Code, über Befehl und Knopf; Autor bleibt", Timeout = 600_000)]
    public async Task Claude()
    {
        if (DesktopBau.Fehlt() is { } fehlt) { Assert.Skip(fehlt); return; } var (w, _, root) = Ui.Open();
        try
        {
            var laeufe = Ersatz(w); var d = Open(w, PA, "liste"); var m = await PlatteE2E.Bridge(w, PA, Path.Combine(root, "c")); async Task<string> Ok(string t, JsonObject a) { var x = await T0825aHilfe.Ok(w, m, t, a); Assert.DoesNotContain(root, x, StringComparison.OrdinalIgnoreCase); return x; }
            await Ok("befehl", new() { ["name"] = "pa-neu-knopf" }); await Ok("befehl", new() { ["name"] = "pa-regel" }); Assert.Equal("knopf", B(d).Regeln[^1].Element); await Ok("dokument_setzen", new() { ["pfad"] = "version", ["wert"] = "2.0.0" }); await Ok("befehl", new() { ["name"] = "pa-starten" }); await T0825aHilfe.Fertig(w, PA); Assert.Single(laeufe); await Ok("speichern", []); Assert.Equal("2.0.0", B(ProgramDocument.Load(d.Path!, d.Studio)).Version); await Ok("exportieren", new() { ["format"] = "projekt", ["datei"] = "von-claude" }); Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories));
            await Ok("befehl", new() { ["name"] = "pa-code" }); Zeige(w, d, "pruefung"); foreach (var (t, a) in new (string, JsonObject)[] { ("befehl", new() { ["name"] = "pa-starten" }), ("klicken", new() { ["ziel"] = "pa-b-starten" }) }) { var vor = laeufe.Count; await Ok(t, a); await T0825aHilfe.Fertig(w, PA); Assert.Equal(vor + 1, laeufe.Count); } await Ok("befehl", new() { ["name"] = "pa-bauen" }); await T0825aHilfe.Fertig(w, PA); Assert.Contains("Gebaut", w.ProgramMessage(PA)); Assert.Equal(3, laeufe.Count);
            var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "autor", ["wert"] = "x" }, true); Assert.True(r.Failed, r.Text); Assert.Equal("Erika Muster", B(d).Autor); PlatteE2E.End(); Tap(w, "pa-b-starten"); await T0825aHilfe.Fertig(w, PA); Assert.Equal(4, laeufe.Count);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 KI „elemente.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; nur neue Elemente im gezeigten Fenster, nie Code oder Regeln")]
    public async Task Ki()
    {
        var a = Desktopbuch.Json(DesktopVorlagen.Vorlage("liste")); JsonObject M(Action<PaBuch> f) { var b = Desktopbuch.Lesen(a); f(b); return Desktopbuch.Json(b); } Assert.Null(MainWindow.PaKiCheck(a, M(b => Desktopbuch.Dazu(b, "feld", "Ort")))); foreach (var f in new Action<PaBuch>[] { b => b.Code = "x", b => b.Regeln.Clear(), b => b.Fenster[0].Elemente.Clear(), b => b.Fenster[0].Elemente[0].Text = "x", b => b.Autor = "x", b => b.Fenster.Add(new() { Id = "neu", Titel = "Neu" }) }) Assert.NotNull(MainWindow.PaKiCheck(a, M(f)));
        Assert.Equal([("feld", "E-Mail: privat"), ("knopf", ""), ("feld", "Ort")], MainWindow.PaKiListe("feld:E-Mail: privat|Knopf|Eingabefeld=Ort")); foreach (var x in new[] { "", "skript:x" }) Assert.Throws<InvalidOperationException>(() => MainWindow.PaKiListe(x)); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, PA, Plan("elemente.anlegen", new() { ["elemente"] = "feld:Vorname|knopf:Speichern" }), "Leg ein Formular mit einem Feld für den Vornamen und einem Knopf zum Speichern an", _ => { }, d => Assert.Equal(["Vorname", "Speichern"], B(d).Fenster[0].Elemente.TakeLast(2).Select(x => x.Name)), "liste", false); T0825aHilfe.Vorschlaege(w, PA, "liste"); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a (STUDIO-DESKTOPAPP-01) ECHT: lokale KI (Ollama) legt Elemente an (nur mit TRENDO_T0825A_ECHT)")]
    public Task Real_local_ki() => Echt(PA, "Desktop-Programme", "echtlauf-lokale-ki-desktop.md", "Leg ein Formular mit Feldern für Vorname, Nachname und E-Mail und einem Knopf zum Speichern an", d => { var l = B(d).Fenster[0].Elemente; Assert.True(l.Count(x => x.Art == "feld") >= 3); Assert.Contains(l, x => x.Art == "knopf"); return "Elemente: " + string.Join(", ", l.Select(x => $"{x.Name} ({x.Art})")); }, "leer", T0825aHilfe.Schalter, "T-0825a");
}
