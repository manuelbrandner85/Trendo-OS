using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Lernen;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0829d: „Nachhilfe“ mit Lernpfad links, einer großen Aufgabe in der Mitte und Einstellungen rechts – echte Maus- und Tasteneingaben.</summary>
[Collection("Claude")]
public class T0829dNachhilfe_Ui
{
    const string Tu = MainWindow.TutorKey;
    static ProgramDocument Neu(MainWindow w, string vorlage = "leer") { MainWindow.TutorSeed = 7; w.Show(Tu); var d = w.ProgramNew(Tu, vorlage); w.Show(Tu); Settle(); return d; }
    static string Loesung(JsonObject u) => u["antworten"]![0]!.GetValue<string>();
    static string Anzeige(MainWindow w, string name) => Wenn<Control>(w, name) switch { SelectableTextBlock s => s.Text ?? "", TextBlock t => t.Text ?? "", _ => "" };
    /// <summary>Eine Aufgabe zum freien Eintippen holen (manche Themen haben Auswahlknöpfe).</summary>
    static JsonObject Tippaufgabe(MainWindow w, ProgramDocument d)
    {
        if (Wenn<Control>(w, "nh-start") is not null) Klick(w, "nh-start"); else { w.ProgramRun(Tu, () => Nachhilfe.NaechsteUebung(d, new Random(7))); Settle(); }
        var u = Nachhilfe.Uebung(d)!; Assert.NotNull(u); Assert.NotNull(Wenn<TextBox>(w, "nh-eingabe")); return u;
    }
    static void Antworte(MainWindow w, string text) { Tippe(w, "nh-eingabe", text); Taste(w, Key.Enter); }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Aufbau – Lernpfad links, Aufgabe in der Mitte, Einstellungen rechts; jedes Thema zeigt seinen Stand; genau ein goldener Knopf")]
    public void Aufbau()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w); double X(string n) => V<Control>(w, n).TranslatePoint(new Point(0, 0), w)!.Value.X;
            Assert.True(X("nh-pfad") < X("nh-mitte") && X("nh-mitte") < X("nh-fach"));
            var pfad = Nachhilfe.Pfad("mathe", 5); Assert.True(pfad.Count > 2); for (var i = 0; i < pfad.Count; i++) Assert.Contains(w.Find<Button>("nh-thema-" + i).GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Neu");
            int Gold() => w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Count(b => b.IsEffectivelyVisible && b.Bounds.Width > 0 && MainWindow.IsGold(b));
            Assert.Equal(1, Gold()); Tippaufgabe(w, d); Assert.Equal(1, Gold()); Assert.Equal("Prüfen", V<Button>(w, "prog-next").Content);
            Klick(w, "nh-thema-1"); Assert.Equal(pfad[1].Id, d.Text("thema"));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: falsch → freundliche Rückmeldung, Hinweise Stufe für Stufe, Lösungsweg nach dem Versuch; Weiter holt die nächste Aufgabe, der Cursor steht im Feld")]
    public void Ueben()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w); var u = Tippaufgabe(w, d); Assert.Equal(u["frage"]!.GetValue<string>(), Anzeige(w, "nh-frage")); Assert.True(V<TextBox>(w, "nh-eingabe").IsFocused); Assert.False(V<Button>(w, "nh-loesung").IsEnabled);
            Antworte(w, "-12345"); var r = Anzeige(w, "nh-rueckmeldung"); Assert.NotEqual("", r); Assert.DoesNotContain("✓", r);
            foreach (var hart in new[] { "falsch", "schlecht", "versagt", "zu langsam" }) Assert.DoesNotContain(hart, r, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(Loesung(u), r); Bild(w, "nachhilfe-versuch");
            Klick(w, "nh-hinweis"); Assert.StartsWith("💡 Hinweis 1", V<TextBlock>(w, "nh-hinweis-0").Text); if (V<Button>(w, "nh-hinweis").IsEnabled) { Klick(w, "nh-hinweis"); Assert.NotNull(Wenn<TextBlock>(w, "nh-hinweis-1")); }
            Klick(w, "nh-loesung"); Assert.Contains(Loesung(u), Anzeige(w, "nh-rueckmeldung")); Bild(w, "nachhilfe-loesungsweg");
            Klick(w, "nh-weiter"); var neu = Nachhilfe.Uebung(d)!; Assert.NotEqual(u["frage"]!.GetValue<string>(), neu["frage"]!.GetValue<string>()); Assert.Equal("", V<TextBox>(w, "nh-eingabe").Text ?? ""); Assert.True(V<TextBox>(w, "nh-eingabe").IsFocused);
            Antworte(w, Loesung(neu)); Assert.StartsWith("✓", Anzeige(w, "nh-rueckmeldung")); Assert.True(V<Button>(w, "nh-weiter").IsFocused); Bild(w, "nachhilfe-richtig");
            Taste(w, Key.Enter); Assert.NotEqual(neu["frage"]!.GetValue<string>(), Nachhilfe.Uebung(d)!["frage"]!.GetValue<string>()); // Eingabetaste geht weiter
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Auswahl-Aufgaben haben große Knöpfe; schon Versuchtes ist gesperrt, Zifferntasten wählen")]
    public void Auswahlknoepfe()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w, "deutsch"); var pfad = Nachhilfe.Pfad("deutsch", 4); var i = Enumerable.Range(0, pfad.Count).First(k => pfad[k].Items?.Any(x => x.Art == "wahl") == true); Klick(w, "nh-thema-" + i); Klick(w, "nh-start");
            for (var n = 0; n < 30 && Nachhilfe.Auswahl(Nachhilfe.Uebung(d)).Count < 3; n++) { w.ProgramRun(Tu, () => Nachhilfe.NaechsteUebung(d, new Random(n))); Settle(); }
            var u = Nachhilfe.Uebung(d)!; var wahl = Nachhilfe.Auswahl(u).ToList(); Assert.True(wahl.Count >= 2); Assert.Null(Wenn<TextBox>(w, "nh-eingabe"));
            var falsch = wahl.FindIndex(x => x != Loesung(u)); var gut = wahl.IndexOf(Loesung(u)); Bild(w, "nachhilfe-auswahl");
            Klick(w, "nh-wahl-" + falsch); Assert.False(V<Button>(w, "nh-wahl-" + falsch).IsEnabled); Assert.DoesNotContain("✓", Anzeige(w, "nh-rueckmeldung"));
            V<Button>(w, "nh-hinweis").Focus(); Taste(w, Key.D1 + gut); Assert.StartsWith("✓", Anzeige(w, "nh-rueckmeldung")); Assert.True(Nachhilfe.Uebung(d)!["geloest"]!.GetValue<bool>()); Assert.NotNull(Wenn<Button>(w, "nh-weiter"));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829d Nachhilfe: angefangene Antwort und eigene Übung gehen nicht verloren")]
    [InlineData("strg+s"), InlineData("auto"), InlineData("rueckgaengig"), InlineData("dokument"), InlineData("schliessen"), InlineData("fenster"), InlineData("stufe")]
    public void Text_bleibt(string weg)
    {
        var (w, root) = Fenster(); var zu = false;
        try
        {
            var d = Neu(w); var u = Tippaufgabe(w, d); w.ProgramSave(Tu); w.Show(Tu); Settle(); var pfad = d.Path!; if (weg is "auto" or "schliessen" or "fenster") w.AutoSaveDocs = true;
            Tippe(w, "nh-eigen-frage", "Wie viel ist 3 · 4?"); Tippe(w, "nh-eingabe", "4711"); Assert.True(V<TextBox>(w, "nh-eingabe").IsFocused); var datei = true;
            switch (weg)
            {
                case "strg+s": Taste(w, Key.S, RawInputModifiers.Control); Assert.False(d.Dirty); break;
                case "auto": Assert.True(w.ProgramAutosaveNow() > 0); break;
                case "rueckgaengig": Taste(w, Key.Z, RawInputModifiers.Control); Taste(w, Key.Y, RawInputModifiers.Control); datei = false; break;
                case "dokument": Neu(w, "englisch"); Assert.Equal("", V<TextBox>(w, "nh-eigen-frage").Text ?? ""); Klick(w, "prog-tab-0"); datei = false; break;
                case "stufe": w.ProgramSetLevel(UserLevel.Profi, Tu); Settle(); datei = false; break;
                case "schliessen": Taste(w, Key.W, RawInputModifiers.Control); Assert.DoesNotContain(d, w.ProgramDocs(Tu)); break;
                case "fenster": w.Close(); zu = true; Settle(); break;
            }
            var da = datei ? ProgramDocument.Load(pfad) : d; Assert.Equal("4711", Nachhilfe.Entwurf(da, Nachhilfe.AntwortFeld(Nachhilfe.Uebung(da)))); Assert.Equal("Wie viel ist 3 · 4?", Nachhilfe.Entwurf(da, "eigen-frage"));
            if (!datei) { Assert.Equal("4711", V<TextBox>(w, "nh-eingabe").Text); Assert.Equal("Wie viel ist 3 · 4?", V<TextBox>(w, "nh-eigen-frage").Text); }
        }
        finally { if (!zu) Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: der erste Klick nach dem Tippen wirkt, und ein altes Feld trifft nie die nächste Aufgabe oder ein anderes Dokument")]
    public void Erster_Klick_wirkt()
    {
        var (w, root) = Fenster();
        try
        {
            var a = Neu(w); var u = Tippaufgabe(w, a); Tippe(w, "nh-eingabe", Loesung(u)); RealClick(w, V<Control>(w, "nh-pruefen")); Settle(); Assert.StartsWith("✓", Anzeige(w, "nh-rueckmeldung"));
            Klick(w, "nh-weiter"); var alt = V<TextBox>(w, "nh-eingabe"); Tippe(w, "nh-eingabe", "99"); var b = Neu(w); Tippaufgabe(w, b); alt.Text = "spät"; Settle();
            Assert.Equal("", Nachhilfe.Entwurf(b, Nachhilfe.AntwortFeld(Nachhilfe.Uebung(b)))); Assert.Equal("", V<TextBox>(w, "nh-eingabe").Text ?? "");
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: nicht auf Anhieb Gelöstes wartet unter „nochmal üben“ und ist nach einer richtigen Antwort erledigt – auch nach Speichern und Öffnen")]
    public void Nochmal_ueben()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w); Assert.Null(Wenn<Button>(w, "nh-nochmal")); var u = Tippaufgabe(w, d); var frage = u["frage"]!.GetValue<string>(); Antworte(w, "-12345"); Antworte(w, Loesung(u));
            Assert.Contains("1 Aufgabe", V<Button>(w, "nh-nochmal").Content?.ToString()); Klick(w, "nh-weiter"); Assert.Equal(1, Nachhilfe.NochmalAnzahl(ProgramDocument.Load(w.ProgramSave(Tu))));
            Klick(w, "nh-nochmal"); Assert.Equal(frage, Anzeige(w, "nh-frage")); Bild(w, "nachhilfe-nochmal"); Antworte(w, Loesung(Nachhilfe.Uebung(d)!)); Assert.Equal(0, Nachhilfe.NochmalAnzahl(d)); Assert.Null(Wenn<Button>(w, "nh-nochmal"));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Einstufung – „Weiß ich noch nicht“ ist in Ordnung, der Fortschritt bleibt unberührt, am Ende steht ein Vorschlag")]
    public void Einstufung()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w); Klick(w, "nh-einst-los"); Assert.True(Nachhilfe.EinstufungLaeuft(d)); Assert.NotNull(Wenn<Control>(w, "nh-einst-balken")); Assert.False(V<TextBox>(w, "nh-ki-frage").IsEnabled); Bild(w, "nachhilfe-einstufung");
            var von = Nachhilfe.EinstufungStand(d).Von; Assert.InRange(von, 4, 12);
            for (var i = 0; i < von; i++)
            {
                var a = Nachhilfe.EinstufungAufgabe(d)!;
                if (i >= 2) Klick(w, "nh-weissnicht");
                else if (Nachhilfe.Auswahl(a) is { Count: > 0 } wahl) Klick(w, "nh-wahl-" + wahl.ToList().IndexOf(Loesung(a)));
                else Antworte(w, Loesung(a));
            }
            Assert.False(Nachhilfe.EinstufungLaeuft(d)); Assert.NotEqual("", Anzeige(w, "nh-einst-ergebnis")); Assert.Equal(0, Nachhilfe.Fortschritt(d)); Assert.NotNull(Wenn<Button>(w, "nh-start")); Bild(w, "nachhilfe-einstufung-ergebnis");
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Vorlesen liest die Aufgabe ohne Lösung; Gesprochenes landet im Feld und zählt erst nach „Prüfen“ (ohne Ton und Mikrofon)")]
    public async Task Vorlesen_und_Sprechen()
    {
        var (w, root) = Fenster(); var gelesen = new List<string>();
        try
        {
            var d = Neu(w); var u = Tippaufgabe(w, d); await w.TutorVorlesen(d); Settle(); Assert.Contains("fehlt noch eine Stimme", w.ProgramMessage(Tu));
            MainWindow.SpeakOverride = gelesen.Add; Klick(w, "nh-vorlesen"); await Bis(() => gelesen.Count == 1 && V<Button>(w, "nh-vorlesen").IsEnabled, "vorgelesen"); Assert.Equal(Nachhilfe.Vorlesetext(u["frage"]!.GetValue<string>()), gelesen[0]);
            MainWindow.DictateOverride = () => Task.FromResult<string?>("zweiundvierzig"); Klick(w, "nh-sprechen"); await Bis(() => V<TextBox>(w, "nh-eingabe").Text == "42", "verstanden"); Assert.Equal(0, Nachhilfe.VersucheEcht(d));
            MainWindow.DictateOverride = () => Task.FromResult<string?>(null); await w.TutorSprechen(d); Settle(); Assert.Contains("Mikrofon", w.ProgramMessage(Tu)); Assert.Equal("42", V<TextBox>(w, "nh-eingabe").Text);
        }
        finally { MainWindow.SpeakOverride = null; MainWindow.DictateOverride = null; Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Lernbericht als PDF, DOCX und ODT mit Thema, Stand und Datum")]
    public void Lernbericht()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Neu(w); var u = Tippaufgabe(w, d); Antworte(w, Loesung(u)); Klick(w, "nh-weiter");
            foreach (var id in new[] { "bericht-pdf", "bericht-docx", "bericht-odt" }) 
            {
                var x = MainWindow.Programs[Tu].Exports.First(e => e.Name == id); var f = x.Write(d, Path.Combine(root, "bericht-" + id + x.Extension)); Assert.True(new FileInfo(f).Length > 1000, id);
                if (id == "bericht-docx") { var t = Trendo.Core.Office.DocxFormat.Read(f).PlainText(); Assert.Contains(Nachhilfe.AktuellesThema(d)!.Titel, t); Assert.Contains(DateTime.Today.ToString("d. MMMM yyyy", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), t); }
            }
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Kinderprofil – Lösungsweg erst nach einem Versuch, keine Uhr, kein Zeitdruck; Üben geht ohne KI")]
    public void Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1400, Height = 900 };
        try
        {
            w.Show(); var d = Neu(w); var u = Tippaufgabe(w, d); Assert.False(V<Button>(w, "nh-loesung").IsEnabled); Bild(w, "nachhilfe-kind");
            var texte = w.Find<Control>("nh-flaeche").GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text ?? "").ToList(); Assert.DoesNotContain(texte, t => t.Contains("Sekunden") || t.Contains("Zeit läuft") || t.Contains("Zeitlimit"));
            Antworte(w, Loesung(u)); Assert.StartsWith("✓", Anzeige(w, "nh-rueckmeldung"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Nachhilfe: Fachwechsel springt auf eine Klasse mit Lernpfad und sagt es; sehr lange Wörter sprengen nichts; jedes Bedienelement hat einen Namen")]
    public void Fach_Namen_lange_Woerter()
    {
        var (w, root) = Fenster(breite: 1280, hoehe: 800);
        try
        {
            var d = Neu(w); foreach (var (f, i) in Nachhilfe.Faecher.Select((f, i) => (f, i))) { V<ComboBox>(w, "nh-fach").SelectedIndex = i; Settle(); Assert.Equal(f.Id, Nachhilfe.FachOf(d)); Assert.NotNull(Wenn<Button>(w, "nh-thema-0")); }
            V<ComboBox>(w, "nh-fach").SelectedIndex = 0; Settle(); Klick(w, "nh-thema-0");
            Tippe(w, "nh-eigen-antwort", "ja"); V<TextBox>(w, "nh-eigen-frage").Text = new string('W', 1500); Klick(w, "nh-eigen-anlegen"); Assert.Equal("", V<TextBox>(w, "nh-eigen-frage").Text ?? "");
            var frage = V<Control>(w, "nh-frage"); Assert.True(frage.TranslatePoint(new Point(frage.Bounds.Width, 0), w)!.Value.X <= V<Control>(w, "nh-fach").TranslatePoint(new Point(0, 0), w)!.Value.X); Bild(w, "nachhilfe-langes-wort");
            var ohne = OhneNamen(w.Find<Control>("prog-workspace")); Assert.True(ohne.Count == 0, string.Join(", ", ohne));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829d Nachhilfe: Text auf Lernpfad, Aufgabe und Einstellungen hat mindestens 4,5:1")]
    [InlineData("trendo", "dunkel", 1600, 1000), InlineData("trendo", "hell", 1600, 1000), InlineData("windows", "dunkel", 1280, 800), InlineData("windows", "hell", 1280, 800), InlineData("mac", "hell", 1600, 1000), InlineData("linux", "dunkel", 1600, 1000)]
    public void Kontrast(string stil, string design, int b, int h)
    {
        var (w, root) = Fenster(stil, design, b, h);
        try
        {
            var schlecht = new List<string>(); void Pruefe(string was) { Bild(w, $"nachhilfe-{stil}-{design}-{b}-{was}"); foreach (var n in new[] { "prog-workspace", "prog-properties" }) if (Wenn<Control>(w, n) is { } c) schlecht.AddRange(Kontraste(c).Select(x => was + ": " + x)); }
            var d = Neu(w); Pruefe("leer"); var u = Tippaufgabe(w, d); Pruefe("aufgabe"); Antworte(w, "-1"); Klick(w, "nh-hinweis"); Pruefe("hinweis"); Antworte(w, Loesung(u)); Pruefe("richtig");
            for (var i = 0; i < 4; i++) { Klick(w, "nh-weiter"); Antworte(w, Loesung(Nachhilfe.Uebung(d)!)); }
            Pruefe("runde"); w.ProgramSetLevel(UserLevel.Einfach, Tu); Settle(); Pruefe("einfach"); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { Zu(w, root, stil, design); }
    }
}
