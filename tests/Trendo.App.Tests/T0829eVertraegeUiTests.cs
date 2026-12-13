using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.BueroAusbau_Ui;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0829e: „Verträge“ als Vertragsmanager – bedient mit echter Maus und Tastatur im Auslieferungszustand (ohne Knopfleiste).</summary>
public class T0829eVertraege_Ui
{
    const string K = MainWindow.ConKey;
    static readonly DateTime Heute = new(2026, 11, 16);

    static (MainWindow W, ProgramDocument D, string Root) Auf(string tpl = "beispiel", int breit = 1600, int hoch = 1000, int lv = UserLevel.Einfach, bool band = false)
    {
        MainWindow.ConNowOverride = () => Heute;
        var (w, _, root) = Ui.Open(knopfleiste: band); Directory.CreateDirectory(root); w.Width = breit; w.Height = hoch; w.ProgramSetLevel(lv); w.ProgramNew(K, tpl); w.Show(K); Settle();
        if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
        return (w, w.ProgramActive(K)!, root);
    }
    static void Zu(MainWindow w) { MainWindow.ConNowOverride = null; w.Close(); }
    static void Taste(MainWindow w, PhysicalKey k, RawInputModifiers m = RawInputModifiers.None) { w.KeyPressQwerty(k, m); w.KeyReleaseQwerty(k, m); Settle(); }
    static Vertrag Sel(ProgramDocument d) => MainWindow.ConSelected(d)!;
    static string Txt(MainWindow w, string name) => w.Find<TextBlock>(name).Text ?? "";
    /// <summary>Ins Feld klicken und schreiben – ohne das Feld zu verlassen.</summary>
    static TextBox Tippe(MainWindow w, string feld, string text) { Click(w, feld); var t = V<TextBox>(w, feld); Assert.True(t.IsFocused, feld); t.SelectAll(); w.KeyTextInput(text); Settle(); return t; }
    static string Ics(MainWindow w) { Cmd(w, "prog-cmd-con-ics"); return System.Text.RegularExpressions.Regex.Match(w.ProgramMessage(K), "vorher: (.+?) – Doppelklick").Groups[1].Value; }
    static void Warte(Task t) { var sw = System.Diagnostics.Stopwatch.StartNew(); while (!t.IsCompleted && sw.ElapsedMilliseconds < 30000) { Thread.Sleep(5); Settle(); } Assert.True(t.IsCompleted); t.GetAwaiter().GetResult(); Settle(); }
    static void Waehle(MainWindow w, string feld, string text) { var c = V<ComboBox>(w, feld); c.BringIntoView(); Settle(); c.SelectedIndex = c.Items.Cast<string>().ToList().FindIndex(i => i == text); Assert.Equal(text, c.SelectedItem); Settle(); }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: leerer Ordner ist schon die echte Arbeitsfläche; ein Klick legt den ersten Vertrag an")]
    public void Leer()
    {
        var (w, d, _) = Auf("leer");
        try
        {
            foreach (var n in new[] { "con-kpi", "con-list", "con-strahl", "con-monate", "con-detail-card" }) Assert.True(V<Control>(w, n).Bounds.Width > 0, n);
            var (ui, _) = w.ProgramCatalogInspect(K); Assert.Contains(ui, u => u.StartsWith("Vertragsmanager", StringComparison.Ordinal));
            Click(w, "prog-first-step"); Assert.Single(MainWindow.ConOf(d).Vertraege); Assert.Equal("Neuer Vertrag", V<TextBox>(w, "con-f-name").Text);
            // Vollständig von Hand eintragen: alles zieht ohne Umschalten nach
            TypeInto(w, "con-f-name", "Stromvertrag"); TypeInto(w, "con-f-beginn", "1.1.2026"); TypeInto(w, "con-f-laufzeit", "12"); TypeInto(w, "con-f-frist", "6"); Waehle(w, "con-f-einheit", Vertraege.Einheiten.Single(x => x.Item1 == "wochen").Item2); TypeInto(w, "con-f-kosten", "80");
            Assert.StartsWith("Die Kündigung muss bis 19.11.2026 (in 3 Tagen) beim Anbieter sein", Txt(w, "con-stand-text")); Assert.Equal("19.11.2026", Txt(w, "con-fakt-bis")); Assert.Equal("31.12.2026", Txt(w, "con-fakt-ende")); Assert.Equal("960,00 €", Txt(w, "con-fakt-jahr"));
            Assert.Contains("19.11.2026", Txt(w, "con-row-0-text")); Assert.Contains("Stromvertrag", AutomationProperties.GetName(V<Button>(w, "con-row-0"))); Assert.Contains("1", w.Find<Border>("con-kpi-red").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: erster Klick nach dem Schreiben wirkt (Zeile, Monat, Kalender) und das Geschriebene steht im richtigen Vertrag")]
    public void Erster_klick()
    {
        var (w, d, _) = Auf();
        try
        {
            foreach (var (ziel, wirkt) in new (string, Func<bool>)[] {
                ("con-row-2", () => V<Button>(w, "con-row-2").BorderThickness.Left > 0 && AutomationProperties.GetName(V<Button>(w, "con-row-2"))!.EndsWith("(gewählt)", StringComparison.Ordinal)),
                ("con-monat-3", () => d.Text("kmonat") == "3"), ("con-zeit-kalender", () => d.Text("zeit") == "kalender"), ("con-kal-next", () => d.Text("kal") == "2026-12") })
            {
                var id = Sel(d).Id; var neu = "Geändert " + ziel; Tippe(w, "con-f-name", neu); var b = V<Button>(w, ziel);
                RealClick(w, b); Settle(); Assert.True(wirkt(), ziel); Assert.Equal(neu, MainWindow.ConOf(d).Vertraege.Single(v => v.Id == id).Name);
            }
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: offenes Feld geht auf keinem Weg verloren – Strg+S, Autosichern, Export, Dokumentwechsel, Strg+W; Rückgängig und Wiederholen")]
    public void Offene_eingaben()
    {
        var (w, d, _) = Auf(band: true);
        try
        {
            string Datei() => MainWindow.ConOf(ProgramDocument.Load(d.Path!)).Vertraege.Single(v => v.Id == "v1").Name; d.Data["sel"] = "v1"; w.Show(K); Settle(); var alt = Sel(d).Name;
            Tippe(w, "con-f-name", "Über Strg S"); Taste(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(K)); Assert.Equal("Über Strg S", Datei()); Assert.False(d.Dirty);
            w.AutoSaveDocs = true; var t = Tippe(w, "con-f-name", "Über Autosichern"); w.ProgramAutosaveNow(); Settle(); Assert.Equal("Über Autosichern", Datei()); Assert.True(t.IsFocused); w.KeyTextInput("!"); Settle(); Assert.Equal("Über Autosichern!", t.Text); w.AutoSaveDocs = false;
            Tippe(w, "con-f-name", "Über Export"); Assert.Contains("Über Export", File.ReadAllText(Ics(w)).Replace("\r\n ", ""));
            Taste(w, PhysicalKey.Z, RawInputModifiers.Control); w.Focus(); Settle();
            // Dokumentwechsel: der Text bleibt im ersten Ordner, der zweite bleibt, wie er ist
            Tippe(w, "con-f-name", "Im ersten Ordner"); w.ProgramNew(K, "beispiel"); w.Show(K); Settle(); var zwei = w.ProgramActive(K)!; Assert.NotSame(d, zwei);
            Assert.Equal("Im ersten Ordner", MainWindow.ConOf(d).Vertraege.Single(v => v.Id == "v1").Name); Assert.Equal(alt, MainWindow.ConOf(zwei).Vertraege.Single(v => v.Id == "v1").Name);
            var vor = Sel(zwei).Name; Tippe(w, "con-f-name", "Zweiter"); Tippe(w, "con-f-anbieter", "Firma Zwei"); Taste(w, PhysicalKey.Tab);
            Taste(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal("Zweiter", Sel(zwei).Name); Assert.NotEqual("Firma Zwei", Sel(zwei).Anbieter); Taste(w, PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(vor, Sel(zwei).Name); Assert.Equal(vor, V<TextBox>(w, "con-f-name").Text);
            Taste(w, PhysicalKey.Y, RawInputModifiers.Control); Assert.Equal("Zweiter", Sel(zwei).Name); Assert.Equal("Zweiter", V<TextBox>(w, "con-f-name").Text);
            Tippe(w, "con-f-name", "Über Strg W"); Taste(w, PhysicalKey.W, RawInputModifiers.Control); Assert.DoesNotContain(zwei, w.ProgramDocs(K)); Assert.Equal("Über Strg W", Sel(zwei).Name); Assert.Equal("Im ersten Ordner", MainWindow.ConOf(d).Vertraege.Single(v => v.Id == "v1").Name);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Zeitstrahl – Klick und Pfeiltasten wählen den Vertrag, die Raute steht am letzten Kündigungstag")]
    public void Zeitstrahl()
    {
        var (w, d, _) = Auf();
        try
        {
            var s = V<VertragsZeitstrahl>(w, "con-strahl"); Assert.Equal(MainWindow.ConOf(d).Vertraege.Count(v => Vertraege.Laeuft(v, Heute)), s.Zeilen.Count);
            foreach (var z in s.Zeilen) { var v = MainWindow.ConOf(d).Vertraege.Single(x => x.Id == z.Id); var st = Vertraege.Stand(v, Heute); Assert.Equal((st.Ende, st.KuendigenBis, st.Ampel), (z.Ende, z.Bis, z.Ampel)); }
            var ziel = s.Zeilen[^1]; w.UpdateLayout(); var p = s.TranslatePoint(s.Stelle(ziel.Id, Heute), w)!.Value; w.MouseMove(p); Settle(); Assert.Contains(ziel.Name, (string)ToolTip.GetTip(s)!);
            w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); Assert.Equal(ziel.Id, Sel(d).Id); Assert.Equal(ziel.Name, V<TextBox>(w, "con-f-name").Text);
            s = V<VertragsZeitstrahl>(w, "con-strahl"); Assert.Equal(ziel.Id, s.Auswahl); s.Focus(); Settle(); Taste(w, PhysicalKey.ArrowUp); Assert.Equal(s.Zeilen[^2].Id, Sel(d).Id);
            // Liste mit Pfeiltasten und Eingabetaste
            V<Button>(w, "con-row-0").Focus(); Settle(); Taste(w, PhysicalKey.ArrowDown); Assert.True(V<Button>(w, "con-row-1").IsFocused); Taste(w, PhysicalKey.Enter); Assert.EndsWith("(gewählt)", AutomationProperties.GetName(V<Button>(w, "con-row-1")), StringComparison.Ordinal);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Kalender zeigt letzten Kündigungstag, Ende und Zahltage am richtigen Tag; blättern und Eintrag anklicken")]
    public void Kalender()
    {
        var (w, d, _) = Auf(hoch: 1400);
        try
        {
            Click(w, "con-zeit-kalender"); Assert.Equal("November 2026", Txt(w, "con-kal-titel")); var o = MainWindow.ConOf(d);
            for (var m = 11; m <= 12; m++)
            {
                var soll = Vertraege.Kalender(o.Vertraege, Heute, 2026, m); foreach (var g in soll.GroupBy(e => e.Tag.Day)) for (var i = 0; i < Math.Min(3, g.Count()); i++) Assert.Contains(g.ElementAt(i).Name, AutomationProperties.GetName(w.Find<Button>($"con-kal-{g.Key}-{i}")));
                if (m == 11) Click(w, "con-kal-next");
            }
            var e = Vertraege.Kalender(o.Vertraege, Heute, 2026, 12).First(x => x.VertragId != Sel(d).Id); Click(w, $"con-kal-{e.Tag.Day}-0"); Assert.Contains(Sel(d).Name, Vertraege.Kalender(o.Vertraege, Heute, 2026, 12).Where(x => x.Tag == e.Tag).Select(x => x.Name));
            Click(w, "con-kal-heute"); Assert.Equal("November 2026", Txt(w, "con-kal-titel")); Click(w, "con-zeit-strahl"); Assert.NotNull(V<VertragsZeitstrahl>(w, "con-strahl"));
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Kosten je Monat und Jahr stimmen mit der Rechnung überein, Jahr und Monat lassen sich wählen")]
    public void Kosten()
    {
        var (w, d, _) = Auf();
        try
        {
            void Pruefe(int jahr) { var r = Vertraege.KostenJahr(MainWindow.ConOf(d).Vertraege, jahr); for (var m = 1; m <= 12; m++) Assert.Contains(r[m - 1].Betrag.ToString("#,##0.00", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), AutomationProperties.GetName(w.Find<Button>("con-monat-" + m))); Assert.Contains($"{jahr} zusammen {r.Sum(x => x.Betrag).ToString("#,##0.00", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} €", Txt(w, "con-jahr-text")); }
            Pruefe(2026); Click(w, "con-jahr-next"); Assert.Equal("2027", Txt(w, "con-jahr")); Pruefe(2027); Click(w, "con-monat-2"); Assert.StartsWith("Februar 2027: ", Txt(w, "con-monat-text"));
            TypeInto(w, "con-f-kosten", "1.234,50"); Assert.Equal(1234.50m, Sel(d).Kosten); Pruefe(2027);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: unverständliche Eingaben werden gemeldet und ändern nichts; nach der Korrektur verschwindet die Meldung")]
    public void Falsche_eingaben()
    {
        var (w, d, _) = Auf();
        try
        {
            foreach (var (feld, falsch, gut) in new[] { ("con-f-beginn", "31.02.2026", "28.02.2026"), ("con-f-laufzeit", "zwei", "24"), ("con-f-frist", "99999", "2"), ("con-f-verl", "-1", "1"), ("con-f-kosten", "viel", "12.50"), ("con-lead", "400", "7") })
            {
                var vor = MainWindow.ConOf(d).ToJson().ToJsonString(); Tippe(w, feld, falsch); Taste(w, PhysicalKey.Tab);
                Assert.True(w.Find<TextBlock>("con-fehler").IsVisible, feld); Assert.Contains("Bitte", Txt(w, "con-fehler")); Assert.Equal(vor, MainWindow.ConOf(d).ToJson().ToJsonString());
                Tippe(w, feld, gut); Taste(w, PhysicalKey.Tab); Assert.False(w.Find<TextBlock>("con-fehler").IsVisible, feld);
            }
            var v = Sel(d); Assert.Equal(("2026-02-28", 24, 2, 1, 12.50m), (v.Beginn, v.LaufzeitMonate, v.FristWert, v.VerlaengerungMonate, v.Kosten)); Assert.Equal(7, MainWindow.ConOf(d).VorlaufTage);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Kündigung zum Quartalsende wählbar; verstrichene Frist wird gesagt; gekündigt, Datum ändern, zurücknehmen")]
    public void Kuendigen()
    {
        var (w, d, _) = Auf("leer");
        try
        {
            w.ConAdd(d); w.ConChange(d, "x", o => { var v = o.Vertraege[0]; (v.Name, v.Beginn, v.LaufzeitMonate, v.FristWert, v.FristEinheit, v.VerlaengerungMonate) = ("Zeitung", "2026-01-01", 12, 3, "monate", 12); }); w.Show(K); Settle();
            Assert.Contains("Ende am 31.12.2026 ist seit dem 30.09.2026 verstrichen", Txt(w, "con-verpasst")); Assert.Contains("bis 31.12.2027", Txt(w, "con-verpasst"));
            Waehle(w, "con-f-zum", Vertraege.Termine.Single(x => x.Item1 == "quartalsende").Item2); Assert.Equal("quartalsende", Sel(d).KuendigungZum); Assert.Equal("31.03.2027", Txt(w, "con-fakt-ende")); Assert.Equal("31.12.2026", Txt(w, "con-fakt-bis"));
            Click(w, "con-done-btn"); Assert.Equal("2027-03-31", Sel(d).GekuendigtZum); TypeInto(w, "con-f-gekuendigt", "30.06.2027"); Assert.Equal("2027-06-30", Sel(d).GekuendigtZum); Assert.Equal("30.06.2027", Txt(w, "con-fakt-ende"));
            Click(w, "con-undone"); Assert.Equal("", Sel(d).GekuendigtZum); Assert.NotNull(V<Button>(w, "con-letter-btn"));
            Assert.Contains(w.GetLogicalTexts(), t => t.Contains("Keine Rechtsberatung")); Assert.NotEmpty(w.Find<StackPanel>("con-sonder-liste").Children);
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Dokument in den Ordner kopieren – Original bleibt, Vertrag zeigt auf die Kopie; die Auswahl gilt für den Vertrag, bei dem sie geöffnet wurde")]
    public void Dokumente()
    {
        var (w, d, root) = Auf();
        try
        {
            var f = Path.Combine(root, "rechnung.pdf"); File.WriteAllText(f, "Inhalt"); var erster = Sel(d).Id; var wahl = new TaskCompletionSource<string[]?>(); w.PickOverride = _ => wahl.Task;
            Click(w, "con-doc-add"); Click(w, "con-row-2"); var anderer = Sel(d).Id; Assert.NotEqual(erster, anderer); wahl.SetResult([f]); Settle();
            Assert.Equal([f], MainWindow.ConOf(d).Vertraege.Single(v => v.Id == erster).Dokumente); Assert.Empty(MainWindow.ConOf(d).Vertraege.Single(v => v.Id == anderer).Dokumente);
            d.Data["sel"] = erster; w.Show(K); Settle(); Assert.NotNull(V<Button>(w, "con-doc-0-copy")); Warte(w.ConDocKopieren(d, erster, f));
            var neu = Sel(d).Dokumente.Single(); Assert.NotEqual(f, neu); Assert.Equal("Inhalt", File.ReadAllText(neu)); Assert.True(File.Exists(f)); Assert.Contains("das Original bleibt", w.ProgramMessage(K)); Assert.Null(w.TryFind<Button>("con-doc-0-copy"));
            Assert.DoesNotContain(Directory.GetFiles(Path.GetDirectoryName(neu)!), x => x != neu); // kein Zwischenstand übrig
            // Entfernen nimmt nur den Verweis weg; fehlende Datei wird gesagt statt still nichts zu tun
            Click(w, "con-doc-0-del"); Assert.Empty(Sel(d).Dokumente); Assert.True(File.Exists(neu)); w.ConAttach(d, f); File.Delete(f); w.Show(K); Settle(); Assert.Contains("Fehlt: rechnung.pdf", w.GetLogicalTexts()); Click(w, "con-doc-0-open"); Assert.NotEqual("", w.ProgramMessage(K)); Assert.DoesNotContain("angehängt", w.ProgramMessage(K));
            // Dokument geschlossen, bevor die Auswahl fertig ist: nichts passiert
            wahl = new(); w.PickOverride = _ => wahl.Task; File.WriteAllText(f, "x"); Click(w, "con-doc-add"); var vor = MainWindow.ConOf(d).ToJson().ToJsonString(); w.ProgramClose(K, 0); Settle(); wahl.SetResult([f]); Settle(); Assert.Equal(vor, MainWindow.ConOf(d).ToJson().ToJsonString());
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Suche und Kategorie filtern Liste und Zeitstrahl, das Suchfeld behält den Cursor; 400 Verträge öffnen zügig und nur 150 Zeilen werden gebaut")]
    public void Suche_und_viele()
    {
        var (w, d, _) = Auf();
        try
        {
            var name = MainWindow.ConOf(d).Vertraege[1].Name; var t = Tippe(w, "con-suche", name[..5]); Assert.True(t.IsFocused); Assert.Equal(MainWindow.ConOf(d).Vertraege.Count(v => Vertraege.Passt(v, name[..5])), w.Find<StackPanel>("con-list").Children.Count);
            Tippe(w, "con-suche", "gibtesnicht"); Assert.Contains("Kein Vertrag passt zu Suche und Kategorie.", w.GetLogicalTexts()); Tippe(w, "con-suche", " "); Assert.Equal(4, w.Find<StackPanel>("con-list").Children.Count);
            w.ConChange(d, "viele", o => { for (var i = 0; i < 400; i++) o.Vertraege.Add(new Vertrag { Id = "x" + i, Name = i == 7 ? new string('W', 5000) : "Vertrag " + i, Beginn = "2025-01-01", Kosten = 5, Kategorie = "Sonstiges" }); });
            var sw = System.Diagnostics.Stopwatch.StartNew(); w.Show(K); Settle(); var ms = sw.ElapsedMilliseconds; Assert.Equal(150, w.Find<StackPanel>("con-list").Children.Count); Assert.Equal(60, w.Find<VertragsZeitstrahl>("con-strahl").Zeilen.Count); Assert.True(ms < 5000, $"{ms} ms");
            Click(w, "con-mehr"); Assert.Equal(404, w.Find<StackPanel>("con-list").Children.Count);
        }
        finally { Zu(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0829e Verträge: schmales Programmfenster – Bereiche wechseln über Reiter, nichts ragt heraus, alles bleibt erreichbar")]
    [InlineData(900)]
    [InlineData(560)]
    public void Schmal(int breit)
    {
        var (w, d, _) = Auf();
        try
        {
            T0829e.Klein(w, K, breit, 720);
            void Passt() { var r = V<Control>(w, "con-work"); Assert.True(r.Bounds.Width < breit, $"{r.Bounds.Width}"); foreach (var c in r.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Name?.StartsWith("con-") == true)) { var x = c.TranslatePoint(new Point(c.Bounds.Width, 0), r)!.Value.X; Assert.True(x <= r.Bounds.Width + 1, $"{c.Name} ragt heraus: {x} > {r.Bounds.Width}"); } }
            Passt(); Click(w, "con-ansicht-uebersicht"); Passt(); Assert.True(V<Control>(w, "con-strahl").IsEffectivelyVisible); Click(w, "con-ansicht-vertrag");
            Passt(); TypeInto(w, "con-f-name", "Schmal geändert"); Assert.Equal("Schmal geändert", Sel(d).Name);
            if (breit < 660) { Click(w, "con-ansicht-liste"); Passt(); Assert.Contains("Schmal geändert", w.GetLogicalTexts().Select(t => t).Where(t => t.Contains("Schmal")).FirstOrDefault() ?? ""); }
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: Dokument auf fremdem Netzrechner wird nie von selbst angesprochen – klare Meldung, erst „Zugriff erlauben“ oder eigene Auswahl gibt es frei")]
    public void Netzpfad()
    {
        var (w, _, root) = Auf();
        try
        {
            const string Netz = @"\\127.0.0.1\trendo-gibt-es-nicht\vertrag.pdf"; var fremd = new VertragsOrdner(); fremd.Vertraege.Add(new Vertrag { Id = "v1", Name = "Fremd", Beginn = "2026-01-01", Dokumente = [Netz, "//127.0.0.1/x/zwei.pdf", @"/\127.0.0.1\x\drei.pdf", "relativ.pdf"] });
            var doc = new ProgramDocument("STUDIO-CONTRACTS-01", "Fremd", new() { ["ordner"] = fremd.ToJson() }); var p = Path.Combine(root, "fremd" + ProgramDocument.Extension); doc.Save(p); w.ProgramOpen(K, p); w.Show(K); Settle(); var d = w.ProgramActive(K)!;
            foreach (var x in Sel(d).Dokumente) Assert.False(w.PfadFrei(x), x); Assert.True(w.PfadFrei(p));
            Assert.Contains("Im Netz, nicht geöffnet: vertrag.pdf", w.GetLogicalTexts()); Assert.Null(w.TryFind<Button>("con-doc-0-copy"));
            Click(w, "con-doc-0-open"); Assert.Contains("liegt auf einem anderen Rechner im Netz (127.0.0.1)", w.ProgramMessage(K)); Warte(w.ConDocKopieren(d, "v1", Netz)); Assert.Contains("anderen Rechner im Netz", w.ProgramMessage(K));
            Click(w, "con-doc-3-open"); Assert.Contains("keine vollständige Ortsangabe", w.ProgramMessage(K)); Assert.Null(w.TryFind<Button>("con-doc-3-frei")); Assert.Equal(4, Sel(d).Dokumente.Count); // nichts still gelöscht
            Click(w, "con-doc-1-frei"); Assert.True(w.PfadFrei("//127.0.0.1/x/zwei.pdf")); Assert.False(w.PfadFrei(Netz)); // nur die eine Datei
            w.PickOverride = _ => Task.FromResult<string[]?>([Netz]); Click(w, "con-doc-add"); Assert.True(w.PfadFrei(Netz)); // selbst gewählt
            var exe = Path.Combine(root, "rechnung.exe"); File.WriteAllText(exe, "x"); w.ConChange(d, "x", o => o.Vertraege[0].Dokumente.Insert(0, exe)); w.Show(K); Settle(); Click(w, "con-doc-0-open"); Assert.Contains("nur PDFs und Fotos", w.ProgramMessage(K));
        }
        finally { Zu(w); }
    }

    [AvaloniaFact(DisplayName = "T-0829e Verträge: alte und beschädigte Ordner öffnen ohne Absturz; unbekannte Fassung verliert keinen Vertrag")]
    public void Alte_daten()
    {
        var (w, _, root) = Auf();
        try
        {
            var alt = new ProgramDocument("STUDIO-CONTRACTS-01", "Alt", new() { ["sel"] = "gibtesnicht", ["filter"] = "weg", ["ansicht"] = "quatsch", ["kjahr"] = "9999", ["kal"] = "0000-99", ["ordner"] = System.Text.Json.Nodes.JsonNode.Parse("""{"vertraege":[{"id":"v1","name":"Alt","anbieter":"Firma","beginn":"2024-05-01","laufzeitMonate":24,"verlaengerungMonate":12,"fristWert":3,"fristEinheit":"monate","zumMonatsende":true,"kosten":19.99,"intervall":"monat","kategorie":"Handy"},{"id":"v1","name":null,"beginn":"kaputt","laufzeitMonate":-5,"dokumente":null}],"vorlaufTage":14}""") });
            var p = Path.Combine(root, "alt" + ProgramDocument.Extension); alt.Save(p); w.ProgramOpen(K, p); w.Show(K); Settle(); var d = w.ProgramActive(K)!; Assert.Equal(p, d.Path);
            Assert.Equal(2, MainWindow.ConOf(d).Vertraege.Count); Assert.Equal("Alt", Sel(d).Name); Assert.Equal("19,99", V<TextBox>(w, "con-f-kosten").Text); Assert.Equal("2026", Txt(w, "con-jahr")); Assert.Equal(2, w.Find<StackPanel>("con-list").Children.Count);
        }
        finally { Zu(w); }
    }

    [AvaloniaTheory(DisplayName = "T-0829e Verträge: Barrierefreiheit und Aussehen in jedem Bedienstil, dunkel und hell")]
    [InlineData("trendo", "dunkel")]
    [InlineData("trendo", "hell")]
    [InlineData("windows", "dunkel")]
    [InlineData("windows", "hell")]
    [InlineData("mac", "dunkel")]
    [InlineData("mac", "hell")]
    [InlineData("linux", "dunkel")]
    [InlineData("linux", "hell")]
    public void Stile(string stil, string design)
    {
        MainWindow.ConNowOverride = () => Heute; var w = T0829e.Fenster(stil, design, out var ende);
        try
        {
            foreach (var (b, h, tpl) in new[] { (1600, 1000, "leer"), (1600, 1000, "beispiel"), (900, 700, "beispiel"), (560, 700, "beispiel") })
            {
                w.ProgramNew(K, tpl); w.Show(K); Settle(); if (b < 1600) T0829e.Klein(w, K, b, h); else if (w.Windows.Active is { Maximized: false } pw) { w.Windows.ToggleMaximize(pw.Id); w.Show(K); Settle(); }
                foreach (var a in b < 1600 ? new[] { "uebersicht", "vertrag" } : tpl == "leer" ? [""] : ["", "kalender"])
                {
                    var d = w.ProgramActive(K)!; if (a == "kalender") d.Data["zeit"] = a; else if (a.Length > 0) d.Data["ansicht"] = a; w.Show(K); Settle();
                    T0829b.Barrierefrei(w, "con-work", $"{stil}/{design}/{b}/{tpl}/{a}"); T0829b.Bild(w, $"vertraege-{stil}-{design}-{b}-{tpl}-{a}");
                }
            }
        }
        finally { MainWindow.ConNowOverride = null; w.Close(); ende(); }
    }
}

/// <summary>T-0829e: Fenster in einem bestimmten Bedienstil und Design, im Auslieferungszustand ohne Knopfleiste.</summary>
static class T0829e
{
    /// <summary>Programm in einem kleinen Fenster auf Trendos Schreibtisch zeigen.</summary>
    public static void Klein(MainWindow w, string key, double b, double h)
    {
        if (w.Windows.Active is { Maximized: true } m) { w.Windows.ToggleMaximize(m.Id); w.Show(key); Settle(); }
        var p = w.Windows.Active!; (p.X, p.Y, p.W, p.H, p.Moved) = (20, 10, b, h, true); w.Show(key); Settle();
    }
    public static MainWindow Fenster(string stil, string design, out Action ende)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        var s = Trendo.Core.UserSettings.Load(root); (s.SetupDone, s.Style, s.Theme, s.Knopfleiste) = (true, stil, design, false); s.Save(root);
        MainWindow Neu() => new(new Trendo.Core.TrendoCore(root, new Trendo.Core.InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 };
        var w = Neu(); w.Show(); Settle();
        ende = () => { s.Style = "trendo"; s.Theme = "dunkel"; s.Save(root); Neu().Close(); };
        return w;
    }
}
