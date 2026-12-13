using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0829c: Naturwissenschaft – interaktives Periodensystem als Hauptfläche, Steckbrief, Laborheft mit Notizen, Stoffmengen. Bedient mit Maus und Tastatur des Testfensters.
[Collection("Claude")]
public class T0829cNatur_Ui
{
    const string N = MainWindow.NaturKey;

    static ProgramDocument Oeffne(MainWindow w, string tpl = "leer", int level = UserLevel.Erweitert) { w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(level); w.ProgramNew(N, tpl); w.Show(N); Gross(w); return w.ProgramActive(N)!; }
    static void Gross(MainWindow w) { Settle(); if (w.Windows.Active is { Maximized: false } a) { w.Windows.ToggleMaximize(a.Id); w.Show(N); } Settle(); }
    static void Bis(Func<bool> ok, int ms = 8000) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!ok() && sw.ElapsedMilliseconds < ms) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(5); } Assert.True(ok(), "Zustand nicht erreicht"); }
    static void Klick(MainWindow w, string name) { w.Find<Button>(name).BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Settle(); }
    static void Tippe(MainWindow w, string n, string t) { var b = w.Find<TextBox>(n); b.Focus(); b.Text = t; Settle(); }
    static void Enter(MainWindow w, string n) { var b = w.Find<TextBox>(n); b.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter, Source = b }); Settle(); }
    static void Faerbe(MainWindow w, string label) { var c = w.Find<ComboBox>("nw-faerben"); c.SelectedIndex = c.Items.Cast<string>().ToList().IndexOf(label); Settle(); }
    static ElementZelle Zelle(MainWindow w, string s) => (ElementZelle)w.Find<Button>("nw-el-" + s).Content!;
    static string Alles(MainWindow w, string name) => string.Join(" ", w.Find<Control>(name).Texte());

    [AvaloniaFact(DisplayName = "T-0829c Natur: Klick auf ein Element zeigt Steckbrief mit Messwerten, ohne die Seite neu aufzubauen; Unbekanntes heißt „unbekannt“")]
    public void Element_waehlen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); var tafel = w.Find<Grid>("nw-pse"); Assert.Contains("Periodensystem", WorkSurface.KindOf(w.Find<Grid>("nw-workspace"))); Assert.Equal(118, Elemente.Alle.Count(e => w.TryFind<Button>("nw-el-" + e.Symbol) is not null));
            Klick(w, "nw-el-Hg"); Assert.Same(tafel, w.Find<Grid>("nw-pse")); Assert.True(Zelle(w, "Hg").Gewaehlt); Assert.False(Zelle(w, "Fe").Gewaehlt); Assert.Equal("Quecksilber", w.Find<TextBlock>("nw-el-name").Text); Assert.StartsWith("Quecksilber (Hg)", w.Find<TextBlock>("prog-status-text").Text);
            var t = Alles(w, "nw-steckbrief"); Assert.Contains("flüssig", t); Assert.Contains("234,3", t); Assert.Contains("13,5", t);
            Klick(w, "nw-el-Og"); Assert.Contains("unbekannt", Alles(w, "nw-steckbrief")); Assert.False(d.Dirty); // Ansehen ändert das Laborheft nicht
            w.Find<ComboBox>("nw-el-wahl").SelectedIndex = 5; Settle(); Assert.Equal("Kohlenstoff", w.Find<TextBlock>("nw-el-name").Text); Assert.True(Zelle(w, "C").Gewaehlt);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Färben nach allen Eigenschaften – Skala vom kleinsten bis zum größten Wert, Unbekanntes grau, Schrift immer ≥ 4,5:1 (hell und dunkel); Rückgängig; alte Befehle bleiben")]
    public void Faerben()
    {
        foreach (var hell in new[] { false, true })
        {
            var (w, _, _) = Ui.Open();
            try
            {
                w.Width = 1600; w.Height = 1000;
                if (hell) { w.Show("settings"); Settle(); if (w.TryFind<Button>("theme-hell") is null) { w.Find<Button>("settings-aussehen").Press(); Settle(); } w.Find<Button>("theme-hell").Press(); Settle(); w = w.ReopenedAs ?? w; }
                var d = Oeffne(w); var labels = w.Find<ComboBox>("nw-faerben").Items.Cast<string>().ToList(); Assert.Equal(11, labels.Count);
                foreach (var l in labels)
                {
                    Faerbe(w, l); var zellen = Elemente.Alle.Select(e => Zelle(w, e.Symbol)).ToList(); Assert.True(zellen.Select(z => z.Flaeche).Distinct().Count() > 2, l);
                    foreach (var z in zellen) { double a = ElementZelle.Helligkeit(z.Flaeche), b = ElementZelle.Helligkeit(ElementZelle.Schrift(z.Flaeche)); Assert.True((Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05) >= 4.5, $"{l} {z.Element.Symbol} {z.Flaeche}"); }
                }
                Faerbe(w, "Atomradius (kovalent)"); Assert.Equal("radius", d.Text("faerben")); Assert.Equal("31", Zelle(w, "H").Unten); Assert.Equal("260", Zelle(w, "Fr").Unten); Assert.Equal("unbekannt", Zelle(w, "Og").Unten); Assert.Contains("260 pm", Alles(w, "nw-legende"));
                Faerbe(w, "Gruppe"); Assert.Equal(Zelle(w, "Cu").Flaeche, Zelle(w, "Au").Flaeche); Assert.NotEqual(Zelle(w, "Cu").Flaeche, Zelle(w, "Zn").Flaeche);
                d.Undo(); w.Show(N); Settle(); Assert.Equal("Atomradius (kovalent)", w.Find<ComboBox>("nw-faerben").SelectedItem);
                foreach (var f in new[] { "en", "masse", "kategorie" }) { Klick(w, "prog-cmd-nw-farbe-" + f); Assert.Equal(f, d.Text("faerben")); } Assert.Equal("Eisen", Zelle(w, "Fe").Unten);
            }
            finally { w.Close(); }
        }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Aggregatzustand bei jeder Temperatur – der Regler färbt sofort um; Temperatur bleibt gespeichert, ohne Rückgängig-Schritt")]
    public void Temperatur()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Oeffne(w); Assert.False(w.Find<Slider>("nw-temperatur").IsEffectivelyVisible); Faerbe(w, "Aggregatzustand"); var s = w.Find<Slider>("nw-temperatur"); Assert.True(s.IsEffectivelyVisible); Assert.Equal("25 °C (298 K)", w.Find<TextBlock>("nw-temperatur-text").Text);
            var fest = Zelle(w, "Fe").Flaeche; Assert.NotEqual(fest, Zelle(w, "Hg").Flaeche); var fluessig = Zelle(w, "Hg").Flaeche; var h = d.History.Count;
            s.Value = 2000; Settle(); Assert.Equal(fluessig, Zelle(w, "Fe").Flaeche); Assert.Equal(Zelle(w, "O").Flaeche, Zelle(w, "Hg").Flaeche); Assert.Equal("1727 °C (2000 K)", w.Find<TextBlock>("nw-temperatur-text").Text); Assert.Equal(h, d.History.Count);
            var f = Path.Combine(root, "t" + ProgramDocument.Extension); d.Save(f); Assert.Equal(2000, ProgramDocument.Load(f, d.Studio).Meta["temperatur"]!.GetValue<double>());
            s.Value = 0; Settle(); Assert.Equal(fluessig, Zelle(w, "He").Flaeche); Assert.Equal(fest, Zelle(w, "O").Flaeche);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Suche hebt Treffer hervor, Enter wählt, Esc leert; Unsinn wird verständlich gemeldet und bleibt zum Verbessern stehen")]
    public void Suche()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Tippe(w, "nw-suche", "silber"); Assert.False(Zelle(w, "Ag").Blass); Assert.False(Zelle(w, "Hg").Blass); Assert.True(Zelle(w, "Fe").Blass); Enter(w, "nw-suche"); Assert.Equal("Silber", w.Find<TextBlock>("nw-el-name").Text);
            Tippe(w, "nw-suche", "79"); Enter(w, "nw-suche"); Assert.Equal("Gold", w.Find<TextBlock>("nw-el-name").Text);
            Tippe(w, "nw-suche", "Xyz"); Enter(w, "nw-suche"); Assert.Contains("ist kein Element", w.ProgramMessage(N)); Assert.Equal("Xyz", w.Find<TextBox>("nw-suche").Text); Assert.Equal(79, w.NwElement(d).Z);
            var b = w.Find<TextBox>("nw-suche"); b.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Escape, Source = b }); Settle(); Assert.Equal("", b.Text); Assert.False(Zelle(w, "Fe").Blass);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Natur: Periodensystem mit Pfeiltasten (Lücken werden übersprungen), genau ein Tabulator-Halt; in „Einfach“ ist die ganze Tabelle da und anklickbar")]
    [InlineData(UserLevel.Erweitert)]
    [InlineData(UserLevel.Einfach)]
    public void Tastatur(int stufe)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w, level: stufe); InputElement F(string s) => stufe == UserLevel.Einfach ? w.Find<ElementZelle>("nw-zelle-" + s) : w.Find<Button>("nw-el-" + s);
            void Taste(Key k) { var f = (InputElement)w.FocusManager!.GetFocusedElement()!; f.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = k, Source = f }); Settle(); }
            RealClick(w, (Control)F("H")); Settle(); Assert.Equal(1, w.NwElement(d).Z); Taste(Key.Right); Assert.Equal(2, w.NwElement(d).Z); Assert.True(F("He").IsFocused); Taste(Key.Down); Assert.Equal(10, w.NwElement(d).Z); Taste(Key.Left); Assert.Equal(9, w.NwElement(d).Z); Taste(Key.End); Assert.Equal(118, w.NwElement(d).Z); Taste(Key.Home); Assert.Equal(1, w.NwElement(d).Z);
            Assert.Equal(["H"], Elemente.Alle.Where(e => F(e.Symbol).IsTabStop).Select(e => e.Symbol));
            if (stufe != UserLevel.Einfach) return;
            var p = ControlAutomationPeer.CreatePeerForElement((Control)F("Cu")); Assert.Equal("Kupfer, Ordnungszahl 29", p.GetName()); Assert.Equal(AutomationControlType.Button, p.GetAutomationControlType()); ((IInvokeProvider)p).Invoke(); Settle(); Assert.Equal(29, w.NwElement(d).Z);
            Faerbe(w, "Schmelzpunkt"); Assert.Equal("1085", w.Find<ElementZelle>("nw-zelle-Cu").Unten); Assert.NotNull(w.Find<Button>("nw-el-molmasse"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Isotope mit Häufigkeit und Halbwertszeit; Verbindungen zu gewählten Elementen, Klick rechnet die Molmasse")]
    public void Isotope_und_Verbindungen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Klick(w, "nw-el-C"); w.Find<Expander>("nw-isotope-auf").IsExpanded = true; Settle(); var t = Alles(w, "nw-isotope"); Assert.Contains("C-12", t); Assert.Contains("stabil", t); Assert.Contains("C-14", t); Assert.Contains("5.700 Jahre", t);
            Klick(w, "nw-el-Na"); Assert.True(w.Find<Expander>("nw-isotope-auf").IsExpanded); Assert.Contains("Na-23", Alles(w, "nw-isotope")); // bleibt beim Wechsel offen
            w.Find<Expander>("nw-verbindungen-auf").IsExpanded = true; Settle(); Tippe(w, "nw-vb-mit", "Zz"); Assert.Contains("kein Element", Alles(w, "nw-verbindungen")); Tippe(w, "nw-vb-mit", "Cl"); Assert.Contains("Kochsalz", Alles(w, "nw-verbindungen")); Assert.Contains("58,4", Alles(w, "nw-verbindungen"));
            Klick(w, "nw-vb-0"); Assert.Equal("molmasse", d.Text("modus")); Assert.Equal("NaCl", w.Find<TextBox>("nw-mol").Text); Klick(w, "prog-undo"); Assert.Equal("pse", d.Text("modus"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Stoffmengen – begrenzender Stoff, Rest und Ausbeute; falsche Menge wird gemeldet; Eintrag bleibt nach dem Speichern rechenbar")]
    public void Stoffmengen_rechnen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Oeffne(w); Klick(w, "nw-tab-reaktion"); Tippe(w, "nw-rx", "H2 + O2 -> H2O"); Klick(w, "nw-rx-mengen"); Assert.Contains("mindestens einen", Alles(w, "nw-st-ergebnis"));
            Tippe(w, "nw-st-menge-0", "4 g"); Tippe(w, "nw-st-menge-1", "16 g"); var t = Alles(w, "nw-st-tabelle"); Assert.Contains("O₂ (begrenzt)", t); Assert.Contains("18", w.Find<TextBlock>("nw-st-live-wert").Text);
            Tippe(w, "nw-st-menge-1", "16 Löffel"); Assert.Contains("Löffel", Alles(w, "nw-st-ergebnis")); Enter(w, "nw-st-menge-1"); Assert.Empty(d.List("eintraege")); Assert.Contains("Löffel", w.ProgramMessage(N)); Assert.Equal("16 Löffel", w.Find<TextBox>("nw-st-menge-1").Text);
            Tippe(w, "nw-st-menge-1", "16 g"); Enter(w, "nw-st-menge-1"); Assert.Single(d.List("eintraege")); var f = Path.Combine(root, "st" + ProgramDocument.Extension); d.Save(f); var e = MainWindow.NwRechne(ProgramDocument.Load(f, d.Studio).List("eintraege")[0]); Assert.Null(e.Fehler); Assert.Contains("H₂O", e.Ergebnis); Assert.All(e.Proben, p => Assert.True(p.Ok));
            Tippe(w, "nw-st-gleichung", "H2 + O2 ->"); Assert.Null(w.TryFind<TextBox>("nw-st-menge-0")); Tippe(w, "nw-st-gleichung", "H2 + Cl2 -> HCl"); Assert.Equal("4 g", w.Find<TextBox>("nw-st-menge-0").Text); Assert.Equal("", w.Find<TextBox>("nw-st-menge-1").Text ?? "");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: Laborheft – Notiz schreiben, verschieben, löschen, alles rückgängig; Notizen stehen in Markdown, CSV und PDF")]
    public void Laborheft()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w, "chemie"); Assert.Equal(3, d.List("eintraege").Count); Klick(w, "nw-notiz-neu"); Bis(() => w.Find<TextBox>("nw-notiz-text").IsFocused); var h = d.History.Count;
            var t = w.Find<TextBox>("nw-notiz-text"); t.Text = "Beobachtung"; t.Text = "Beobachtung: blau;\nzweite Zeile"; Settle(); Assert.Equal(h + 1, d.History.Count); Assert.Contains("Beobachtung: blau;", Alles(w, "nw-heft-3"));
            Klick(w, "prog-cmd-nw-hoch"); Assert.Equal("notiz", d.List("eintraege")[2]!["art"]!.GetValue<string>()); Assert.Equal(2, w.NwAuswahl(d));
            string Datei(string n) { Klick(w, "prog-export-" + n); var f = w.ProgramMessage(N)["Exportiert: ".Length..].Trim(); Assert.True(new FileInfo(f).Length > 50); return f; }
            Assert.Contains("zweite Zeile", File.ReadAllText(Datei("md"))); Assert.Contains("\"Beobachtung: blau;\nzweite Zeile\"", File.ReadAllText(Datei("csv"))); Datei("pdf");
            var l = w.Find<StackPanel>("nw-heft-liste"); l.Focus(); l.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Delete, Source = l }); Settle(); Assert.Equal(3, d.List("eintraege").Count); Klick(w, "prog-undo"); Assert.Equal(4, d.List("eintraege").Count); Assert.Contains("Beobachtung", w.Find<StackPanel>("nw-heft-liste").Texte().Aggregate((a, b) => a + b));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: altes Laborheft lädt unverändert, alle Einträge rechnen wie bisher; Formelliste mit Suche; die Rechner melden sich nicht als Arbeitsfläche")]
    public void Altes_Dokument()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            static JsonObject E(string art, string ein, string formel = "", string gesucht = "", string ziel = "") => new() { ["art"] = art, ["eingabe"] = ein, ["formel"] = formel, ["gesucht"] = gesucht, ["ziel"] = ziel, ["quelle"] = "" };
            var alt = new JsonObject { ["title"] = "Alt", ["modus"] = "physik", ["faerben"] = "en", ["molEingabe"] = "H2SO4", ["rxEingabe"] = "Fe + O2 -> Fe2O3", ["einEingabe"] = "100 km/h in m/s", ["phFormel"] = "geschwindigkeit", ["phGesucht"] = "v", ["phWerte"] = "s = 42,195 km; t = 2,5 h", ["phZiel"] = "km/h",
                ["eintraege"] = new JsonArray(E("molmasse", "C6H12O6"), E("reaktion", "Fe + O2 -> Fe2O3"), E("physik", "s = 42,195 km; t = 2,5 h", "geschwindigkeit", "v", "km/h"), E("einheiten", "100 km/h in m/s"), E("element", "Cu")) };
            var f = Path.Combine(root, "alt" + ProgramDocument.Extension); new ProgramDocument(MainWindow.NaturStudio, "Alt", (JsonObject)alt.DeepClone()).Save(f); w.Width = 1600; w.Height = 1000; w.ProgramSetLevel(UserLevel.Erweitert); w.ProgramOpen(N, f); w.Show(N); Gross(w); var d = w.ProgramActive(N)!;
            Assert.True(JsonNode.DeepEquals(alt, d.Data), d.Data.ToJsonString()); Assert.Equal("v = 16,878 km/h", w.Find<TextBlock>("nw-ph-live-wert").Text); Assert.Null(WorkSurface.KindOf(w.Find<Grid>("nw-workspace")));
            var erg = d.List("eintraege").Select(x => MainWindow.NwRechne(x)).ToList(); Assert.All(erg, b => Assert.Null(b.Fehler)); Assert.Equal("M = 180,156 g/mol", erg[0].Ergebnis); Assert.Equal("4 Fe + 3 O₂ → 2 Fe₂O₃", erg[1].Ergebnis); Assert.StartsWith("Kupfer: 63,5", erg[4].Ergebnis);
            Tippe(w, "nw-fs-suche", "Fall"); Assert.True(w.Find<Button>("nw-fs-freier-fall").IsVisible); Assert.False(w.Find<Button>("nw-fs-geschwindigkeit").IsVisible); Klick(w, "nw-fs-freier-fall"); Assert.Equal("freier-fall", d.Text("phFormel")); Klick(w, "prog-undo"); Assert.Equal("geschwindigkeit", d.Text("phFormel"));
            Klick(w, "nw-tab-pse"); Assert.Equal("1,83", Zelle(w, "Fe").Unten); Assert.NotNull(WorkSurface.KindOf(w.Find<Grid>("nw-workspace")));
            var e2 = Oeffne(w, "elemente"); Assert.Equal(3, e2.List("eintraege").Count); Assert.Equal("166", Zelle(w, "Na").Unten); Assert.All(e2.List("eintraege"), x => Assert.Null(MainWindow.NwRechne(x).Fehler)); // neue Vorlage
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Natur: offener Text in Notiz, Titel und Rechner geht auf keinem Weg verloren; zwei offene Laborhefte bleiben getrennt")]
    [InlineData("speichern")]
    [InlineData("menue")]
    [InlineData("autosichern")]
    [InlineData("export")]
    [InlineData("rueckgaengig")]
    [InlineData("strg-w")]
    [InlineData("wechsel")]
    [InlineData("fenster")]
    public void Offener_Text(string weg)
    {
        var (w, _, root) = Ui.Open(); var zu = false;
        try
        {
            var d = Oeffne(w); Klick(w, "nw-notiz-neu"); Klick(w, "nw-tab-molmasse"); var datei = Path.Combine(root, "offen" + ProgramDocument.Extension); d.Save(datei); Tippe(w, "nw-titel", "Mein Heft"); Tippe(w, "nw-mol", "H2SO"); Tippe(w, "nw-notiz-text", "angefangener Sa");
            void Pruefe(ProgramDocument p) { Assert.Equal("Mein Heft", p.Text("title")); Assert.Equal("H2SO", p.Text("molEingabe")); Assert.Equal("angefangener Sa", p.List("eintraege")[0]!["eingabe"]!.GetValue<string>()); }
            void Kurz(Key k) { w.KeyPress(k, RawInputModifiers.Control, PhysicalKey.None, null); Settle(); }
            ProgramDocument Geschlossen() { var f = ProgramDocument.Load(datei, d.Studio); if (f.Text("title") == "Mein Heft") return f; var s = ProgramDocument.AutosaveFile(datei); var b = File.Exists(s) ? s : Directory.EnumerateFiles(w.Core.DataRoot, "*" + d.Id + "*", SearchOption.AllDirectories).First(); return ProgramDocument.Load(b, d.Studio); }
            switch (weg)
            {
                case "speichern": Kurz(Key.S); Bis(() => !d.Dirty); Pruefe(ProgramDocument.Load(datei, d.Studio)); break;
                case "menue": Klick(w, "prog-save"); Bis(() => !d.Dirty); Pruefe(ProgramDocument.Load(datei, d.Studio)); break;
                case "autosichern": w.ProgramAutosaveAll(); Pruefe(ProgramDocument.Load(ProgramDocument.AutosaveFile(datei), d.Studio)); break;
                case "export": Klick(w, "prog-export-md"); Assert.Contains("angefangener Sa", File.ReadAllText(w.ProgramMessage(N)["Exportiert: ".Length..].Trim())); Pruefe(d); Assert.Equal("angefangener Sa", w.Find<TextBox>("nw-notiz-text").Text); break;
                case "rueckgaengig": Klick(w, "prog-undo"); Assert.Equal("", w.Find<TextBox>("nw-notiz-text").Text ?? ""); Assert.Equal("H2SO", w.Find<TextBox>("nw-mol").Text); Klick(w, "prog-redo"); Pruefe(d); Assert.Equal("angefangener Sa", w.Find<TextBox>("nw-notiz-text").Text); break;
                case "strg-w": Kurz(Key.W); Bis(() => w.ProgramActive(N)?.Id != d.Id); Pruefe(d); Pruefe(Geschlossen()); break;
                case "wechsel":
                    w.ProgramNew(N, "leer"); w.Show(N); Settle(); var zwei = w.ProgramActive(N)!; Klick(w, "nw-notiz-neu"); Tippe(w, "nw-notiz-text", "anderes Heft"); Pruefe(d); Assert.Equal("anderes Heft", zwei.List("eintraege")[0]!["eingabe"]!.GetValue<string>());
                    w.ProgramOpen(N, datei); w.Show(N); Settle(); Assert.Equal(d.Id, w.ProgramActive(N)!.Id); Assert.Equal("angefangener Sa", w.Find<TextBox>("nw-notiz-text").Text); Pruefe(d); break;
                case "fenster": w.Close(); zu = true; Pruefe(d); Pruefe(Geschlossen()); break;
            }
        }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829c Natur: der erste Klick nach dem Tippen wirkt; sehr langer Text friert nichts ein und wird verständlich beantwortet")]
    public void Erster_Klick_und_lange_Eingabe()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Oeffne(w); Klick(w, "nw-tab-molmasse"); Tippe(w, "nw-mol", "NaCl"); RealClick(w, w.Find<Button>("nw-tab-reaktion")); Settle(); Assert.Equal("reaktion", d.Text("modus")); Assert.Equal("NaCl", d.Text("molEingabe"));
            Klick(w, "nw-tab-molmasse"); var sw = System.Diagnostics.Stopwatch.StartNew(); foreach (var lang in new[] { new string('C', 2000), string.Concat(Enumerable.Repeat("(", 1000)) + "H", string.Concat(Enumerable.Repeat("C9999999", 200)) }) { Tippe(w, "nw-mol", lang); Assert.NotEmpty(w.Find<ContentControl>("nw-mol-ergebnis").Texte()); }
            Klick(w, "nw-tab-pse"); Klick(w, "nw-notiz-neu"); Tippe(w, "nw-notiz-text", new string('w', 20000)); Assert.Equal(20000, d.List("eintraege")[0]!["eingabe"]!.GetValue<string>().Length); Assert.True(sw.ElapsedMilliseconds < 20000, sw.ElapsedMilliseconds + " ms");
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829c Natur: Text, den das Feld noch nicht gemeldet hat, wird über OffeneEingaben auf jedem Weg übernommen")]
    [InlineData("speichern")]
    [InlineData("autosichern")]
    [InlineData("export")]
    [InlineData("rueckgaengig")]
    [InlineData("schliessen")]
    [InlineData("wechsel")]
    [InlineData("fenster")]
    public void Ungemeldeter_Text(string weg)
    {
        var (w, _, root) = Ui.Open(); var zu = false;
        try
        {
            var d = Oeffne(w); Klick(w, "nw-notiz-neu"); Klick(w, "nw-tab-molmasse"); var datei = Path.Combine(root, "ungemeldet" + ProgramDocument.Extension); d.Save(datei);
            void Tippe(string n, string t) => w.Find<TextBox>(n).Text = t; // absichtlich ohne Settle: TextChanged ist noch nicht gemeldet
            Tippe("nw-titel", "Heft 7"); Tippe("nw-mol", "H2SO"); Tippe("nw-notiz-text", "angefangener Sa");
            void Pruefe(ProgramDocument p) { Assert.Equal("Heft 7", p.Text("title")); Assert.Equal("H2SO", p.Text("molEingabe")); Assert.Equal("angefangener Sa", p.List("eintraege")[0]!["eingabe"]!.GetValue<string>()); }
            switch (weg)
            {
                case "speichern": w.ProgramSave(N); Pruefe(ProgramDocument.Load(datei, d.Studio)); Assert.False(d.Dirty); break;
                case "autosichern": w.ProgramAutosaveAll(); var s = ProgramDocument.AutosaveFile(datei); Pruefe(ProgramDocument.Load(File.Exists(s) ? s : datei, d.Studio)); break;
                case "export": w.Find<Button>("prog-export-md").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pruefe(d); break;
                case "rueckgaengig": w.Find<Button>("prog-undo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Assert.True(d.CanRedo); w.Find<Button>("prog-redo").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); Pruefe(d); break;
                case "schliessen": w.Find<Button>("prog-tab-close-0").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pruefe(d); break;
                case "wechsel": w.ProgramNew(N, "leer"); Pruefe(d); Assert.NotEqual(d.Id, w.ProgramActive(N)!.Id); break;
                case "fenster": w.Close(); zu = true; Pruefe(d); break;
            }
        }
        finally { if (!zu) w.Close(); }
    }
}
