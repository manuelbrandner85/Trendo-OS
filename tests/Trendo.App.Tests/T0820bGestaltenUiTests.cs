using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// T-0820b (Etappe 0.9.138 „Business &amp; Geld“, Gestalten): die drei Studios vom Klick bis zur Datei – Flyer &amp; Visitenkarten (Druck-PDF mit Beschnitt, PNG 300 dpi,
/// Logo aus „Logos &amp; Marken“), Verkaufsseiten (Abschnitte, Vorschau Desktop/Handy, Pflichtangaben, HTML/Ordner, axe-Lauf, Übergabe an „Webseite bauen“) und
/// Newsletter gestalten (Blöcke, Vorschau hell/dunkel/Handy, Textfassung, HTML/.eml, Entwurf an „E-Mails &amp; Termine“ mit Grenze von einer Adresse).
/// KI-Fachaktionen mit Vorschau, „Ja, behalten“ und einem Rückgängig-Schritt (KI ersetzt); <see cref="Real_local_ki"/> nur mit TRENDO_T0820B_ECHT=&lt;Belegordner&gt;.
[Collection("Claude")]
public class T0820bGestalten_Ui
{
    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Systems = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Systems.Add(messages[0].Content); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok()); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Tippe(MainWindow w, string name, string text)
    {
        var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle();
        t.Text = text; Settle();
        w.Find<TextBox>("auftrag-prompt").Focus(); Settle();
    }
    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(level);
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        return w.ProgramActive(key)!;
    }
    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle();
        Assert.True(w.ProgramMessage(key).StartsWith("Exportiert:", StringComparison.Ordinal), w.ProgramMessage(key));
        var file = w.ProgramMessage(key)["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(file) && new FileInfo(file).Length > 100, name + ": " + file);
        return file;
    }
    static (int W, int H) PngSize(string f) { var b = File.ReadAllBytes(f); int I(int o) => b[o] << 24 | b[o + 1] << 16 | b[o + 2] << 8 | b[o + 3]; return (I(16), I(20)); }
    static void Menue(MainWindow w, string owner, string item)
    {
        var mi = w.Find<Control>(owner).ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == item);
        mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
    }

    // ---------------- Flyer & Visitenkarten ----------------

    [AvaloniaFact(DisplayName = "T-0820b Flyer: leere Visitenkarte → erster Schritt setzt Text → Rückseite → Beschnitt 2 mm getippt → Logo aus „Logos & Marken“ → Druck-PDF (TrimBox 85 × 55 mm, 2 Seiten) und PNG 300 dpi (1004 × 650) → Rückgängig")]
    public void Flyer_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            const string K = MainWindow.FlyKey;
            w.ProgramNew("logo-programm", "cafe"); // ein offenes Logo in „Logos & Marken“
            var d = Open(w, K);
            Assert.NotNull(w.TryFind<Button>("prog-first-step"));
            Assert.NotNull(w.TryFind<Control>("fly-vec-surface")); // eigener Name des Editors, nicht „anim-vec“
            var ed = Avalonia.LogicalTree.LogicalExtensions.GetLogicalAncestors(w.Find<Control>("fly-vec-surface")).OfType<VectorEditor>().First();
            Assert.Equal(["#DC2626", "#16A34A"], ed.Guides.Select(g => g.Color)); // Schnittkante + Sicherheitsabstand (DR-03)
            Tap(w, "prog-first-step");
            var v = DruckKit.Seite(d.Data, "vorne");
            Assert.Contains(v.Shapes, s => s.Kind == "text" && s.Text == "Überschrift");
            Assert.DoesNotContain(DruckKit.Pruefen(d.Data), b => b.Stufe == "Fehler");
            Assert.NotNull(w.TryFind<TextBlock>("fly-befund-0")); // Hinweis: Rückseite leer
            // Rückseite und Logo
            Tap(w, "fly-side-hinten");
            Assert.Equal("hinten", w.FlySide(d));
            Tap(w, "fly-logo-0");
            Assert.True(DruckKit.Seite(d.Data, "hinten").Shapes.Count > 2, "Logo als Vektor-Formen eingesetzt");
            // Beschnitt tippen: Formen rücken mit
            var x0 = DruckKit.Seite(d.Data, "vorne").Shapes[0].X;
            Tippe(w, "fly-beschnitt", "2");
            Assert.Equal(2, DruckKit.Beschnitt(d.Data));
            Assert.Equal(x0 - 10, DruckKit.Seite(d.Data, "vorne").Shapes[0].X, 3);
            // Ausgaben
            var pdf = Exportiere(w, K, "pdf");
            using (var doc = PdfSharp.Pdf.IO.PdfReader.Open(pdf, PdfSharp.Pdf.IO.PdfDocumentOpenMode.Import))
            {
                Assert.Equal(2, doc.PageCount);
                var t = doc.Pages[0].TrimBox; var bl = doc.Pages[0].BleedBox;
                Assert.Equal(85 * 72 / 25.4, t.Width, 1); Assert.Equal(55 * 72 / 25.4, t.Height, 1);
                Assert.Equal(89 * 72 / 25.4, bl.Width, 1);
            }
            Assert.Contains("Überschrift", PdfView.Text(pdf, 0));
            var png = Exportiere(w, K, "png");
            Assert.Equal((1004, 650), PngSize(png));
            var back = Path.Combine(Path.GetDirectoryName(png)!, Path.GetFileNameWithoutExtension(png) + " – Rückseite.png");
            Assert.True(File.Exists(back)); Assert.Equal((1004, 650), PngSize(back));
            var svg = File.ReadAllText(Exportiere(w, K, "svg")); // Hilfslinien sind nur Anzeige – nie in der Ausgabe
            Assert.Contains("Überschrift", svg); Assert.DoesNotContain("#DC2626", svg, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("#16A34A", svg, StringComparison.OrdinalIgnoreCase);
            // Format wechseln: A5 über die Auswahl, ein Rückgängig-Schritt
            var hist = d.History.Count;
            w.Find<ComboBox>("fly-format").SelectedIndex = 3; Settle();
            Assert.Equal("a5", DruckKit.FormatVon(d.Data).Id); Assert.Equal(hist + 1, d.History.Count);
            Tap(w, "prog-undo");
            Assert.Equal("visitenkarte", DruckKit.FormatVon(w.ProgramActive(K)!.Data).Id);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Flyer: Beispiel A5 – Text außerhalb des Sicherheitsabstands meldet die Druckprüfung, Klick auf den Befund wählt die Form; CMYK schaltet das PDF auf k/K-Farben")]
    public void Flyer_pruefung_und_cmyk()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            const string K = MainWindow.FlyKey;
            var d = Open(w, K, "flyer-a5");
            Assert.DoesNotContain(DruckKit.Pruefen(d.Data), b => b.Stufe == "Fehler");
            d.Edit("Text verschoben", x => { var v = DruckKit.Seite(x, "vorne"); v.Shapes.First(s => s.Kind == "text").X = 5; DruckKit.SetzeSeite(x, "vorne", v); });
            w.Show(K); Settle();
            var f = DruckKit.Pruefen(d.Data).First(b => b.Stufe == "Fehler");
            Tap(w, "fly-befund-zeigen-" + DruckKit.Pruefen(d.Data).IndexOf(f));
            Assert.Contains(f.Form, w.VecState(d).Selected);
            var cmyk = w.Find<CheckBox>("fly-cmyk"); cmyk.BringIntoView(); Settle(); RealClick(w, cmyk); Settle();
            Assert.True(DruckKit.Cmyk(d.Data));
            Assert.Contains("CMYK", w.Find<TextBlock>("fly-cmyk-hinweis").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Flyer KI: „druck.text“ – Vorschau ändert nichts, „Ja, behalten“ setzt Text in den Sicherheitsbereich (ein Schritt), Rückgängig nimmt ihn heraus (KI ersetzt)")]
    public async Task Flyer_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var ki = new FixedKi(_ => Plan("druck.text", new JsonObject { ["titel"] = "Erika Muster", ["text"] = "Fahrradwerkstatt", ["kontakt"] = "erika@example.org", ["seite"] = "vorne" }));
        try
        {
            const string K = MainWindow.FlyKey;
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, K);
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, K, "Schreib den Text für meine Visitenkarte: Erika Muster, Fahrradwerkstatt, erika@example.org"));
            Assert.Contains("druck.text", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var v = DruckKit.Seite(d.Data, "vorne");
            Assert.Contains(v.Shapes, s => s.Text == "Erika Muster"); Assert.Equal(hist + 1, d.History.Count);
            Assert.DoesNotContain(DruckKit.Pruefen(d.Data), b => b.Stufe == "Fehler");
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(K)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    // ---------------- Verkaufsseiten ----------------

    [AvaloniaFact(DisplayName = "T-0820b Verkaufsseite: leer → Kopf (erster Schritt) → Überschrift tippen → Vorteile, Preise, Fragen über „Abschnitt hinzufügen“ → Rechtsklick nach oben → Vorschau Desktop/Handy → Pflichtangaben → HTML und Ordner → Übergabe an „Webseite bauen“")]
    public async Task Verkaufsseite_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open();
        string? parsed = null;
        // Ersatz für den Browser-Kern von „Webseite bauen“: liefert den Baum der übergebenen Seite (Überschrift und Absatz aus dem echten HTML)
        MainWindow.WebDesignParseOverride = html =>
        {
            parsed = html;
            var h1 = System.Text.RegularExpressions.Regex.Match(html, "<h1[^>]*>(.*?)</h1>").Groups[1].Value;
            var tree = new JsonObject { ["knoten"] = new JsonArray(new JsonObject { ["tag"] = "h1", ["attrs"] = new JsonObject(), ["kinder"] = new JsonArray(new JsonObject { ["text"] = h1 }) }) };
            return Task.FromResult<(string?, string?)>((tree.ToJsonString(), null));
        };
        try
        {
            const string K = MainWindow.VsKey;
            var d = Open(w, K);
            Tap(w, "prog-first-step");
            Tippe(w, "sp-titel", "Dein Fahrrad fährt morgen wieder");
            Tap(w, "prog-cmd-sp-add"); Tap(w, "prog-cmd-sp-add"); Tap(w, "prog-cmd-sp-add");
            var l = Verkaufsseite.Bloecke(d.Data);
            Assert.Equal(["kopf", "vorteile", "preis", "stimmen"], l.Select(b => b.Typ));
            Assert.Equal("Dein Fahrrad fährt morgen wieder", l[0].Titel);
            Tippe(w, "sp-eintraege", "Fehlerfrei: Echte Stimmen bitte selbst eintragen. – Kundin aus Musterstadt");
            // Rechtsklick: Stimmen nach oben
            Menue(w, "sp-item-3", "sp-m-up");
            Assert.Equal("stimmen", Verkaufsseite.Bloecke(d.Data)[2].Typ);
            // Vorschau
            Tap(w, "sp-mode-2"); Assert.Equal(390, w.Find<StackPanel>("sp-preview-phone").Width);
            Tap(w, "sp-mode-1"); Assert.Equal(1040, w.Find<StackPanel>("sp-preview-desktop").Width);
            Tap(w, "sp-mode-0");
            // Ohne Pflichtangaben: Übergabe gesperrt
            Assert.False(w.Find<Button>("sp-web").IsEnabled);
            Tippe(w, "sp-anbieter", "Fahrradwerkstatt Muster, Inhaberin Erika Muster");
            Tippe(w, "sp-anschrift", "Musterstraße 1\n12345 Musterstadt");
            Tippe(w, "sp-email", "werkstatt@example.org");
            Tippe(w, "sp-datenschutz", "Verantwortlich ist die oben genannte Anbieterin. Der Webhoster speichert technisch nötige Daten für sieben Tage. Du hast das Recht auf Auskunft und Löschung.");
            Assert.True(Verkaufsseite.Bereit(d.Data), string.Join(" | ", Verkaufsseite.Pruefen(d.Data).Select(b => b.Text)));
            Assert.True(w.Find<Button>("sp-web").IsEnabled);
            // Ausgaben
            var htmlDatei = Exportiere(w, K, "html"); var html = File.ReadAllText(htmlDatei);
            Assert.Contains("<html lang=\"de\">", html); Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, "<h1"));
            Assert.Contains("id=\"impressum\"", html); Assert.Contains("12345 Musterstadt", html); Assert.DoesNotContain("<script", html);
            var index = Exportiere(w, K, "ordner");
            Assert.Equal("index.html", Path.GetFileName(index));
            Assert.Contains("<link rel=\"stylesheet\" href=\"style.css\">", File.ReadAllText(index));
            Assert.Contains("--haupt:", File.ReadAllText(Path.Combine(Path.GetDirectoryName(index)!, "style.css")));
            // Übergabe: Datei geschrieben, „Webseite bauen“ liest sie ein; veröffentlicht wird dort erst nach „Ja“
            Tap(w, "sp-web");
            for (var i = 0; i < 500 && !(parsed is not null && w.WebDesignImportNote.StartsWith("Importiert", StringComparison.Ordinal)); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
            Assert.True(parsed is not null && w.WebDesignImportNote.StartsWith("Importiert", StringComparison.Ordinal), $"Import: {w.WebDesignImportNote} | Programm: {w.ProgramMessage(K)} | gelesen: {parsed is not null}");
            Assert.Contains("Dein Fahrrad fährt morgen wieder", parsed);
            Assert.Equal("dev", w.CurrentView);
            // Speichern für die Übergabe scheitert (am Zielort liegt ein Ordner mit diesem Namen): verständliche Meldung, keine Übergabe
            var ziel = Directory.GetFiles(Path.GetDirectoryName(htmlDatei)!, "* – für Webseite bauen.html").Single();
            File.Delete(ziel); Directory.CreateDirectory(ziel); parsed = null;
            Assert.Null(await w.VsToWebAsync(w.ProgramActive(K)!));
            Assert.StartsWith("Die Seite ließ sich nicht für „Webseite bauen“ speichern", w.ProgramMessage(K)); Assert.Null(parsed);
        }
        finally { MainWindow.WebDesignParseOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Verkaufsseite: Farben aus dem offenen Logo (ein Rückgängig-Schritt), Bild im Kopf verlangt Bildbeschreibung, axe-Lauf (ersetzt) meldet Befunde, Einfach zeigt die Hauptaktion")]
    public void Verkaufsseite_farben_axe()
    {
        var (w, _, _) = Ui.Open();
        var oldDir = MainWindow.AxeDirOverride; var oldRun = MainWindow.AxeRunOverride;
        try
        {
            const string K = MainWindow.VsKey;
            var logo = w.ProgramNew("logo-programm", "cafe");
            var erwartet = GestaltenKit.FarbenAusVektor(MainWindow.LogoVec(logo))!.Value;
            var d = Open(w, K, "beispiel");
            var hist = d.History.Count;
            Tap(w, "sp-farben-logo");
            Assert.Equal(erwartet.Haupt, Verkaufsseite.FarbenVon(d.Data).Haupt); Assert.Equal(hist + 1, d.History.Count);
            // axe (Lauf ersetzt: die echte Prüfung belegt T0820b_Verkaufsseite.Axe_echt im Kern)
            string[]? args = null;
            MainWindow.AxeDirOverride = Path.Combine(Path.GetTempPath(), "trendo-t0820b-axe-" + Guid.NewGuid().ToString("N")[..6]);
            MainWindow.AxeRunOverride = (_, a, _) => { args = [.. a]; return new Cli.Result(0, """{"axe":"4.14.0","results":[{"file":"index.html","passes":40,"violations":[{"id":"region","impact":"moderate","help":"Inhalt in Bereichen","nodes":1,"target":"p"}]}]}""", ""); };
            Tap(w, "sp-axe-run");
            for (var i = 0; i < 200 && !w.VsAxeMessage.StartsWith("axe-core 4", StringComparison.Ordinal); i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
            Assert.StartsWith("axe-core 4.14.0", w.VsAxeMessage);
            Assert.Contains(args!, a => a.EndsWith("index.html", StringComparison.Ordinal));
            Assert.False(File.Exists(args!.First(a => a.EndsWith("index.html", StringComparison.Ordinal))), "Prüfkopie im Temp-Ordner wieder gelöscht");
            // Einfach: genau eine goldene Hauptaktion
            w.ProgramSetLevel(UserLevel.Einfach); w.Show(K); Settle();
            Assert.NotNull(w.TryFind<Button>("prog-cmd-sp-add"));
        }
        finally { MainWindow.AxeDirOverride = oldDir; MainWindow.AxeRunOverride = oldRun; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Verkaufsseite KI: „abschnitt.anlegen“ legt Fragen an (Vorschau, „Ja, behalten“, ein Schritt), unsicherer Link wird #kontakt, Pflichtangaben bleiben gesperrt (KI ersetzt)")]
    public async Task Verkaufsseite_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var ki = new FixedKi(_ => Plan("abschnitt.anlegen", new JsonObject { ["typ"] = "faq", ["titel"] = "Häufige Fragen", ["eintraege"] = "Wie schnell geht es? | Meist in 24 Stunden.\nHolt ihr das Rad ab? | Ja, in Musterstadt.", ["knopf"] = "Fragen", ["link"] = "javascript:alert(1)" }));
        try
        {
            const string K = MainWindow.VsKey;
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, K, "beispiel");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var n = Verkaufsseite.Bloecke(d.Data).Count;
            Assert.Equal("vorschau", await Ask(w, K, "Schreib zwei häufige Fragen mit Antworten für meine Fahrradwerkstatt"));
            Assert.Contains("abschnitt.anlegen", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var l = Verkaufsseite.Bloecke(d.Data);
            Assert.Equal(n + 1, l.Count); Assert.Equal(hist + 1, d.History.Count);
            var faq = l.Last(b => b.Typ == "faq"); Assert.Equal("#kontakt", faq.Link);
            Assert.Equal("aufruf", l[^1].Typ); // Aufruf bleibt unten
            Assert.DoesNotContain("javascript:", Verkaufsseite.Html(d.Data));
            Assert.Equal("Impressum, Datenschutz und Farben ändert nur die Person selbst.", Verkaufsseite.KiCheck(d.Data, new JsonObject { ["pflicht"] = new JsonObject() }));
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(K)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    // ---------------- Newsletter ----------------

    [AvaloniaFact(DisplayName = "T-0820b Newsletter: leer → Kopf → Text → Pflichtangaben getippt → Vorschau hell/dunkel/Handy → Textfassung selbst → HTML, .eml (MIME geparst) und .txt")]
    public void Newsletter_klick_bis_datei()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            const string K = MainWindow.NlKey;
            var d = Open(w, K);
            Tap(w, "prog-first-step");
            Tippe(w, "nl-titel", "Neues aus dem Hofladen");
            Tap(w, "prog-cmd-nl-add-text");
            Tippe(w, "nl-text", "Hallo,\n\ndie ersten Äpfel sind da.");
            Assert.Equal(["kopf", "text"], Newsletter.Bloecke(d.Data).Select(b => b.Typ));
            Assert.False(w.Find<Button>("nl-mail").IsEnabled);
            Tippe(w, "nl-betreff", "Äpfel und Birnen sind da");
            Tippe(w, "nl-absender-name", "Hofladen Muster");
            Tippe(w, "nl-absender-email", "hofladen@example.org");
            Tippe(w, "nl-abmeldung", "https://example.org/abmelden");
            Tippe(w, "nl-impressum", "Hofladen Muster, Erika Muster\nMusterweg 2, 12345 Musterdorf");
            Assert.True(Newsletter.Bereit(d.Data), string.Join(" | ", Newsletter.Pruefen(d.Data).Select(b => b.Text)));
            Assert.True(w.Find<Button>("nl-mail").IsEnabled);
            // Vorschauen
            Tap(w, "nl-mode-1"); Assert.NotNull(w.TryFind<Border>("nl-preview-hell"));
            Tap(w, "nl-mode-2"); Assert.NotNull(w.TryFind<Border>("nl-preview-dunkel"));
            Tap(w, "nl-mode-3"); Assert.Equal(375, ((StackPanel)w.Find<Border>("nl-preview-handy").Child!).Width);
            Tap(w, "nl-mode-4");
            Assert.Contains("Newsletter abbestellen: https://example.org/abmelden", w.Find<SelectableTextBlock>("nl-text-vorschau").Text);
            var eigen = w.Find<CheckBox>("nl-text-eigen"); eigen.BringIntoView(); Settle(); RealClick(w, eigen); Settle();
            Tippe(w, "nl-text-box", "Hallo, die Äpfel sind da – kommt vorbei!");
            Assert.StartsWith("Hallo, die Äpfel sind da", Newsletter.Textfassung(d.Data));
            // Farbe aus dem offenen Logo in „Logos & Marken“ (NL-10): Akzentfarbe, ein Rückgängig-Schritt
            var logo = w.ProgramNew("logo-programm", "cafe");
            var logoFarbe = GestaltenKit.FarbenAusVektor(MainWindow.LogoVec(logo))!.Value.Haupt;
            w.Show(K); Settle(); var vorLogo = d.History.Count;
            Tap(w, "nl-farben-logo");
            Assert.Equal(logoFarbe, Newsletter.FarbenVon(d.Data).Akzent); Assert.Equal(vorLogo + 1, d.History.Count);
            // Ausgaben
            var html = File.ReadAllText(Exportiere(w, K, "html"));
            Assert.Contains("role=\"presentation\"", html); Assert.Contains("width=\"600\"", html); Assert.Contains("Newsletter abbestellen", html);
            Assert.True(Newsletter.OhneSkript(html));
            var eml = Exportiere(w, K, "eml");
            var m = MailMime.Parse(File.ReadAllBytes(eml));
            Assert.Equal("Äpfel und Birnen sind da", m.Subject); Assert.Contains("hofladen@example.org", m.From);
            Assert.Contains("Hallo, die Äpfel sind da", m.Body); Assert.Contains("role=\"presentation\"", m.Html);
            Assert.Contains("Newsletter abbestellen", File.ReadAllText(Exportiere(w, K, "txt")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0820b Newsletter → „E-Mails & Termine“: Entwurf mit dem gestalteten HTML, zwei Empfänger abgelehnt, ein Empfänger erst nach „Ja, jetzt senden“ – gesendet wird genau das Newsletter-HTML")]
    public async Task Newsletter_an_mail()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            const string K = MainWindow.NlKey;
            w.SetMailAccount("ich@example.org", "Ich", "geheim");
            var d = Open(w, K, "beispiel");
            Assert.True(Newsletter.Bereit(d.Data), string.Join(" | ", Newsletter.Pruefen(d.Data).Select(b => b.Text)));
            Tap(w, "nl-mail");
            Settle();
            Assert.Equal("posteingang", w.CurrentView); Assert.True(w.MailIsNewsletter);
            Assert.Equal(Text(d, "betreff"), w.Find<TextBox>("send-subject").Text);
            MailDraft? sent = null; w.SendOverride = x => { sent = x; return Task.CompletedTask; };
            w.Find<TextBox>("send-to").Text = "a@example.org, b@example.org";
            w.Find<Button>("send-ask").Press(); Settle();
            Assert.Equal(MainWindow.NewsletterNurEinEmpfaenger, w.PimMessage); Assert.Null(w.TryFind<Button>("send-confirm-yes"));
            w.Find<TextBox>("send-to").Text = "ich@example.org";
            w.Find<Button>("send-ask").Press(); Settle();
            Assert.Null(sent);
            w.Find<Button>("send-confirm-yes").Press();
            for (var i = 0; i < 50 && sent is null; i++) { Settle(); await Task.Delay(20); }
            Assert.NotNull(sent);
            Assert.Contains("role=\"presentation\"", sent!.Html); Assert.Contains("Newsletter abbestellen", sent.Html);
            Assert.Contains("Newsletter abbestellen:", sent.Body);
        }
        finally { w.SendOverride = null; w.Close(); }
    }

    static string Text(ProgramDocument d, string k) => d.Data[k]?.GetValue<string>() ?? "";

    [AvaloniaFact(DisplayName = "T-0820b Newsletter KI: „newsletter.text“ schreibt Betreff und Text (Vorschau, „Ja, behalten“, ein Schritt), Knopf ohne https fällt weg, Abmeldelink bleibt gesperrt (KI ersetzt)")]
    public async Task Newsletter_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var ki = new FixedKi(_ => Plan("newsletter.text", new JsonObject { ["betreff"] = "Kürbiszeit im Hofladen", ["vorschau"] = "Frische Kürbisse ab Samstag", ["titel"] = "Die Kürbisse sind da", ["text"] = "Hallo,\n\nab Samstag gibt es Kürbisse.", ["knopf"] = "Mehr", ["link"] = "http://example.org" }));
        try
        {
            const string K = MainWindow.NlKey;
            w.KiBackendsOverride = () => [ki];
            var d = Open(w, K, "beispiel");
            var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var n = Newsletter.Bloecke(d.Data).Count;
            Assert.Equal("vorschau", await Ask(w, K, "Schreib einen kurzen Newsletter, dass ab Samstag Kürbisse da sind"));
            Assert.Contains("newsletter.text", ki.Systems[^1]);
            Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            Assert.Equal("Kürbiszeit im Hofladen", Text(d, "betreff")); Assert.Equal(n + 1, Newsletter.Bloecke(d.Data).Count); Assert.Equal(hist + 1, d.History.Count);
            Assert.NotNull(Newsletter.KiCheck(d.Data, new JsonObject { ["abmeldung"] = "" })); // Abmeldelink ändert nur die Person
            Tap(w, "assist-undo");
            Assert.Equal(vorher, w.ProgramActive(K)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen"); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen", $"Phase {w.AssistLast?.Phase} ({w.AssistLastKey}) – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)} | KI: {w.AssistLastKiAnswer}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    // ---------------- Echtlauf mit lokaler KI ----------------

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0820B_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0820b ECHT: lokale KI (Ollama) – Visitenkarten-Text, Abschnitt der Verkaufsseite und Newsletter-Text je mit Vorschau, „Ja, behalten“ und Rückgängig (nur mit TRENDO_T0820B_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0820B_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var log = new StringBuilder();
        void L(string s) => log.AppendLine(s);
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0820b ECHT: lokale KI in den drei Gestalten-Studios"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt."); L("");
            async Task Run(string key, string tpl, string prompt, Func<ProgramDocument, string> zeige, Action<ProgramDocument> pruefe)
            {
                var d = Open(w, key, tpl);
                var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var ph = await Ask(w, key, prompt, 900_000); sw.Stop();
                L($"## {ProgTitle(w, key)}"); L($"- Auftrag: {prompt}");
                L($"- Phase: {ph} – {w.AssistLast?.Message}");
                L($"- Plan ({sw.Elapsed.TotalSeconds:F0} s): {string.Join(" → ", w.AssistLast!.Value.Steps)}");
                L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`");
                Assert.Equal("vorschau", ph); Assert.Equal(vorher, d.Data.ToJsonString());
                Tap(w, "assist-apply");
                await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
                L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}");
                Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
                L($"- Ergebnis: {zeige(d)}");
                L($"- Rückgängig-Liste: {hist} → {d.History.Count}, oben „{d.UndoLabel}“");
                pruefe(d); Assert.Equal(hist + 1, d.History.Count);
                Tap(w, "assist-undo");
                L($"- Rückgängig: wie vorher = {vorher == w.ProgramActive(key)!.Data.ToJsonString()}"); L("");
                Assert.Equal(vorher, w.ProgramActive(key)!.Data.ToJsonString());
            }
            await Run(MainWindow.FlyKey, "leer", "Schreib den Text für meine Visitenkarte: Erika Muster, Fahrradmechanikerin, Telefon 0123 456789",
                d => string.Join(" / ", DruckKit.Seite(d.Data, "vorne").Shapes.Where(s => s.Kind == "text").Select(s => s.Text.ReplaceLineEndings(" "))),
                d => Assert.Contains(DruckKit.Seite(d.Data, "vorne").Shapes, s => s.Kind == "text" && s.Text.Contains("Erika", StringComparison.Ordinal)));
            await Run(MainWindow.VsKey, "beispiel", "Schreib drei häufige Fragen mit Antworten für meine Fahrradwerkstatt als neuen Abschnitt",
                d => { var b = Verkaufsseite.Bloecke(d.Data).OrderBy(_ => 0).First(x => x.Id == w.VsSelected(d)); return $"{Verkaufsseite.ArtName(b.Typ)} „{b.Titel}“: {b.Eintraege.ReplaceLineEndings(" / ")}"; },
                d => Assert.Equal(7, Verkaufsseite.Bloecke(d.Data).Count));
            await Run(MainWindow.NlKey, "beispiel", "Schreib einen kurzen Newsletter, dass ab Samstag frische Kürbisse im Hofladen sind",
                d => $"Betreff „{Text(d, "betreff")}“, Text: {Newsletter.Bloecke(d.Data).First(x => x.Id == w.NlSelected(d)).Text.ReplaceLineEndings(" / ")}",
                d => Assert.True(Newsletter.Bloecke(d.Data).Count > 0));
            L("Ergebnis: bestanden.");
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close();
        }
    }

    static string ProgTitle(MainWindow w, string key) => MainWindow.Programs[key].Title;

    /// <summary>V10-Ersatzwege der drei Studios (Einfrier-Liste einfach-vorher-ausgeblendet.txt, Abschnitt T-0820b): in „Einfach“ fehlen die Eigenschaften der rechten
    /// Spalte und die Stufenwahl – „Mehr Werkzeuge“ holt sie, die SVG-Ausgabe läuft über „Datei ▸ Exportieren“.</summary>
    [AvaloniaFact(DisplayName = "T-0820b V10: in „Einfach“ holt „Mehr Werkzeuge“ Stufenwahl und alle Eigenschaften (Format, Beschnitt, Pflichtangaben, Farben, Versand) – SVG über „Datei ▸ Exportieren“ schreibt die Datei")]
    public void Einfach_ersatzwege()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            foreach (var (key, tpl, namen) in new (string, string, string[])[]
            {
                ("verkaufsseite-programm", "beispiel", ["sp-seitentitel", "sp-beschreibung", "sp-anbieter", "sp-anschrift", "sp-email", "sp-telefon", "sp-datenschutz", "sp-schrift",
                    "sp-farbe-haupt", "sp-farbe-akzent", "sp-farbe-hintergrund", "sp-farbe-schrift", "sp-farben-logo", "sp-axe-run", "sp-web"]),
                ("newsletter-programm", "beispiel", ["nl-betreff", "nl-vorschau", "nl-absender-name", "nl-absender-email", "nl-impressum", "nl-abmeldung",
                    "nl-farbe-akzent", "nl-farbe-flaeche", "nl-farbe-hintergrund", "nl-farbe-schrift", "nl-farben-logo", "nl-mail"]),
                ("flyer-programm", "flyer-a5", ["fly-format", "fly-quer", "fly-beschnitt", "fly-sicher", "fly-marken", "fly-cmyk", "fly-rueckseite", "fly-raster", "fly-logo-datei"]),
            })
            {
                Open(w, key, tpl, UserLevel.Einfach);
                Assert.Equal(UserLevel.Einfach, w.ProgramLevel);
                Assert.Null(w.TryFind<Button>("prog-level-profi"));
                foreach (var n in namen) Assert.True(w.TryFind<Control>(n) is null, key + ": " + n + " schon vor „Mehr Werkzeuge“ sichtbar");
                RealClick(w, w.Find<Button>("prog-tools-more")); Settle();
                foreach (var n in namen) Assert.True(w.TryFind<Control>(n) is not null, key + ": " + n + " fehlt nach „Mehr Werkzeuge“");
                w.Find<Button>("prog-level-erweitert").Press(); Settle();
                Assert.Equal(UserLevel.Erweitert, w.ProgramLevel);
                w.ProgramSetLevel(UserLevel.Einfach); w.Show(key); Settle();
                if (w.TryFind<Button>("prog-tools-more") is { Content: "Weniger Werkzeuge" } zu) { RealClick(w, zu); Settle(); }
            }
            // SVG der Visitenkarte (Flyer zuletzt offen): in „Einfach“ kein eigener Knopf, aber über die Menüleiste
            Assert.Null(w.TryFind<Button>("prog-export-svg"));
            var mi = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.ActiveMenuBar()!).OfType<MenuItem>().Single(m => m.Name == "menu-prog-export-svg");
            mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.True(w.ProgramMessage("flyer-programm").StartsWith("Exportiert: ", StringComparison.Ordinal), w.ProgramMessage("flyer-programm"));
            var svg = w.ProgramMessage("flyer-programm")["Exportiert: ".Length..].Trim();
            Assert.EndsWith(".svg", svg); Assert.Contains("<svg", File.ReadAllText(svg));
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); }
    }
}
