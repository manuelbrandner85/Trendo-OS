using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Entwickeln.Geraete;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

static class T0825bHilfe
{
    internal static ProgramDocument Auf(MainWindow w, string key, string tpl) { var d = Open(w, key, tpl); if (w.Windows.Active is { Maximized: false } g) { w.Windows.ToggleMaximize(g.Id); w.Show(key); Settle(); } return d; }
    internal static void Waehle(MainWindow w, string name, string text) { var c = w.Find<ComboBox>(name); var i = c.Items.Cast<object>().ToList().FindIndex(x => ((x as ContentControl)?.Content ?? x)?.ToString() == text); Assert.True(i >= 0, name + ": „" + text + "“ fehlt"); c.SelectedIndex = i; Settle(); }
    internal static void Haken(MainWindow w, string name) { var b = w.Find<CheckBox>(name); b.IsChecked = !b.IsChecked; Settle(); }
    internal static void Zieh(MainWindow w, Control c, double dy) { var p = c.TranslatePoint(new Point(c.Bounds.Width / 2, c.Bounds.Height / 2), w)!.Value; w.MouseDown(p, MouseButton.Left); for (var i = 1; i <= 4; i++) w.MouseMove(p + new Point(0, dy * i / 4)); w.MouseUp(p + new Point(0, dy), MouseButton.Left); Settle(); }
    internal static async Task Fertig(MainWindow w, int ms = 20000) { await Until(() => w.DdLetzterLauf.IsCompleted, ms); Settle(); }

    /// <summary>Echtlauf mit der lokalen KI, Rohantwort im Beleg. Nur mit TRENDO_T0825B_ECHT=&lt;Belegordner&gt;.</summary>
    internal static async Task Echt(string key, string vorlage, string titel, string datei, string prompt, Func<ProgramDocument, string> check)
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825B_ECHT") is not { Length: > 0 } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0825B_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        Directory.CreateDirectory(beleg); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) => log.AppendLine(s); bool? gut = null;
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); w.Intel.LocalFirstAnswerTimeout = TimeSpan.FromMinutes(8); _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            L($"# T-0825b ECHT: lokale KI in „{titel}“"); L(""); L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · Ollama 127.0.0.1:11434 · Modell: {w.KiModelChoice.Model}"); L("");
            for (var v = 0; v < 2 && gut is null; v++)
            {
                var d = Open(w, key, vorlage); var vor = d.Data.ToJsonString(); var h = d.History.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); var phase = await Ask(w, key, prompt, 400_000, true);
                L($"- Auftrag: {prompt}"); L($"- Nach {sw.Elapsed.TotalSeconds:F0} s: {phase} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); Assert.Equal(vor, d.Data.ToJsonString());
                if (phase != "vorschau") { L("- KEINE Vorschau"); L(""); if (phase is "fragen" or "fehler") Tap(w, "assist-close"); continue; }
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000); gut = w.AssistLast!.Value.Phase == "fertig" && d.History.Count == h + 1; L($"- Nach „Ja, behalten“: {w.AssistLast.Value.Phase}. {(gut.Value ? check(d) : w.AssistLast.Value.Message)}");
                Tap(w, "assist-undo"); L($"- Rückgängig, Dokument wie vorher: {vor == d.Data.ToJsonString()}"); L($"- Ergebnis: {(gut.Value ? "bestanden" : "NICHT bestanden")}");
            }
        }
        catch (Exception e) { L("FEHLER: " + e.Message); throw; }
        finally { File.WriteAllText(Path.Combine(beleg, datei), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false)); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close(); }
        Assert.True(gut);
    }
}

/// <summary>T-0825b „Android-Apps“ und „TV- &amp; Uhr-Apps“ vom Klick bis zur Datei. Gradle wird ersetzt, der Browserlauf ist echt (unsichtbar, leeres Profil, nur 127.0.0.1).</summary>
[Collection("Claude")]
public class T0825bGeraete_Ui
{
    const string AN = MainWindow.AndroidKey, TU = MainWindow.TvUhrKey;
    static AppPlan P(ProgramDocument d) => MainWindow.GappPlan(d);

    [AvaloniaTheory(DisplayName = "T-0825b Knopfleiste aus: jeder Befehl geht über die Menüleiste")]
    [InlineData(AN, "an", "einkauf")]
    [InlineData(TU, "tu", "uhrzaehler")]
    public void Menue_reicht(string key, string px, string vorlage)
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = T0825bHilfe.Auf(w, key, vorlage); var alt = P(d); void M(string b) => Menue(w, key, px + "-" + b);
            M("seite"); Assert.Equal(alt.Seiten.Count + 1, P(d).Seiten.Count); M("seite-weg"); Assert.Equal(alt.Seiten.Count, P(d).Seiten.Count); M("regel"); Assert.Equal(alt.Regeln.Count + 1, P(d).Regeln.Count); Assert.Equal(1, w.GappS(d).Modus); M("regel-weg"); Assert.Equal(alt.Regeln.Count, P(d).Regeln.Count);
            M("zahl"); M("text"); M("janein"); Assert.Equal(alt.Werte.Count + 3, P(d).Werte.Count); M("liste"); Assert.Equal(alt.Listen.Count + 1, P(d).Listen.Count); M("daten-weg"); Assert.Equal(alt.Listen.Count, P(d).Listen.Count);
            M("v-0"); w.GappS(d).Teil = alt.Seiten[0].Teile[1].Id; M("hoch"); Assert.Equal(alt.Seiten[0].Teile[1].Id, P(d).Seiten[0].Teile[0].Id); M("runter"); Assert.Equal(alt.Seiten[0].Teile[0].Id, P(d).Seiten[0].Teile[0].Id); M("teil-weg"); Assert.Equal(alt.Seiten[0].Teile.Count - 1, P(d).Seiten[0].Teile.Count);
            for (var i = 0; i < 3; i++) { M("v-" + i); Assert.Equal(i, w.GappS(d).Modus); } M("fertig"); Assert.Equal(4, w.GappS(d).Modus); M("stop"); Assert.Contains("läuft nichts", w.ProgramMessage(key)); M("apk"); Assert.Contains("fehlt das Android-SDK", w.ProgramMessage(key)); M("probe"); Assert.NotNull(w.TryFind<GeraetSchirm>(px + "-app"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Bauen: Teil hinzufügen, anklicken, ziehen, mit Tasten verschieben und löschen; Regel einstellen; die App verhält sich danach so")]
    public void Bauen_und_spielen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, AN, "leer"); GeraetSchirm F() => w.Find<GeraetSchirm>("an-flaeche"); T0825bHilfe.Waehle(w, "an-teil-neu", "Knopf"); var knopf = P(d).Seiten[0].Teile[^1]; Assert.Equal(("knopf", knopf.Id), (knopf.Art, w.GappS(d).Teil)); Tippe(w, "an-t-text", "Drück mich „jetzt“"); Assert.Equal("Drück mich „jetzt“", P(d).TeilOf(knopf.Id)!.Text);
            Tap(w, "an-t-regel"); Assert.Equal(1, w.GappS(d).Modus); T0825bHilfe.Waehle(w, "an-r-was-0", AppPlan.Taten.First(t => t.Id == "meldung").Name); Tippe(w, "an-r-text-0", "Es klappt"); Tap(w, "an-r-dazu"); Assert.Equal(2, P(d).Regeln[0].Dann.Count);
            var vor = d.Data.ToJsonString(); T0825bHilfe.Waehle(w, "an-r-was-1", AppPlan.Taten.First(t => t.Id == "plus").Name); Assert.Contains("fehlt noch etwas Passendes", w.ProgramMessage(AN)); Assert.Equal(vor, d.Data.ToJsonString());
            Tap(w, "an-mode-2"); T0825bHilfe.Waehle(w, "an-daten-neu", "Zahl"); Tippe(w, "an-d-name", "Punkte"); Assert.NotNull(P(d).WertOf("punkte")); Tap(w, "an-mode-1"); T0825bHilfe.Waehle(w, "an-r-was-1", AppPlan.Taten.First(t => t.Id == "plus").Name); Tippe(w, "an-r-text-1", "5"); Assert.Null(P(d).Problem());
            // Anklicken, ziehen, Tasten
            Tap(w, "an-mode-0"); RealClick(w, F().GetVisualDescendants().OfType<Border>().First(b => b.Name == "teil-t1")); Settle(); Assert.Equal("t1", w.GappS(d).Teil); T0825bHilfe.Zieh(w, F().GetVisualDescendants().OfType<Border>().First(b => b.Name == "teil-t1"), 90); Assert.Equal("t1", P(d).Seiten[0].Teile[^1].Id);
            F().Focus(); Settle(); Taste(w, Key.Up, PhysicalKey.ArrowUp, RawInputModifiers.Alt); Assert.Equal("t1", P(d).Seiten[0].Teile[0].Id); Dispatcher.UIThread.RunJobs(); Assert.True(F().IsFocused, "Fokus nach dem Verschieben weg"); Taste(w, Key.Down, PhysicalKey.ArrowDown); Assert.Equal(knopf.Id, w.GappS(d).Teil);
            var ganz = d.Data.ToJsonString(); Dispatcher.UIThread.RunJobs(); Taste(w, Key.Delete, PhysicalKey.Delete); Assert.Null(P(d).TeilOf(knopf.Id)); Assert.Empty(P(d).Regeln); Assert.Contains("dazu 1 Regel", w.ProgramMessage(AN)); Assert.True(d.Undo()); Assert.Equal(ganz, d.Data.ToJsonString()); w.Show(AN); Settle();
            // Spielen
            Tap(w, "an-mode-3"); Tap(w, "app-" + knopf.Id); Assert.Contains("Meldung: Es klappt", w.Find<TextBlock>("an-verlauf").Text); Assert.Equal("5", w.GappS(d).Lauf!.Value.Lauf.Werte["punkte"]); Assert.Equal(ganz, d.Data.ToJsonString());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Ausprobieren: Einkauf eintragen, abhaken, Erledigtes löschen; Notiz öffnen und mit Esc zurück; dunkel und 200 % Schrift")]
    public void Handy_spielen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, AN, "einkauf"); Tap(w, "an-mode-3"); AppLauf L() => w.GappS(d).Lauf!.Value.Lauf; w.Find<TextBox>("app-t3").Text = "Käse \"mild\""; Settle(); Tap(w, "app-t4"); Assert.Equal("Käse \"mild\"", L().Listen["einkauf"][^1].F[0]); Assert.Equal("", w.Find<TextBox>("app-t3").Text ?? "");
            Tap(w, "app-t5-0"); Assert.True(L().Listen["einkauf"][0].H); Tap(w, "app-t6"); Assert.Equal(3, L().Listen["einkauf"].Count); T0825bHilfe.Waehle(w, "an-hell", "Dunkel"); T0825bHilfe.Waehle(w, "an-schrift", "Sehr groß, 200 %"); Assert.Equal(3, L().Listen["einkauf"].Count); Assert.Equal(32, w.Find<TextBox>("app-t3").FontSize); Tap(w, "an-neu"); Assert.Equal("Brot", L().Listen["einkauf"][0].F[0]);
            foreach (var g in GeraetSchirm.Groessen.Where(x => x.Geraet == "handy")) { T0825bHilfe.Waehle(w, "an-groesse", g.Name); Assert.Contains(g.Name, Avalonia.Automation.AutomationProperties.GetName(w.Find<GeraetSchirm>("an-app"))); }
            d = T0825bHilfe.Auf(w, AN, "notizen"); Tap(w, "an-mode-3"); Tap(w, "app-t4-0"); Assert.Equal("s2", L().Seite); w.Find<TextBox>("app-t6").Focus(); Settle(); Taste(w, Key.Escape, PhysicalKey.Escape); Assert.Equal("s1", L().Seite);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Fernseher: nur mit Steuerkreuz bis zur Mediathek und zurück, Fokus immer sichtbar; Uhr: Krone rollt, Timer läuft ab und vibriert")]
    public void Tv_und_uhr()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, TU, "medien"); Tap(w, "tu-mode-3"); Dispatcher.UIThread.RunJobs(); GeraetSchirm S() => w.Find<GeraetSchirm>("tu-app"); string Fokus() { Dispatcher.UIThread.RunJobs(); return S().GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.IsFocused)?.Name ?? "keiner"; }
            Assert.Equal("app-t2-0", Fokus()); Assert.All(S().GetVisualDescendants().OfType<TextBlock>(), t => Assert.True(t.FontSize >= 21, t.Text)); // auf 3 m lesbar
            Taste(w, Key.Down, PhysicalKey.ArrowDown); Assert.Equal("app-t2-1", Fokus()); Taste(w, Key.Enter, PhysicalKey.Enter); Assert.Equal("app-t5", Fokus()); Taste(w, Key.Right, PhysicalKey.ArrowRight); Assert.Equal("app-t6", Fokus()); Taste(w, Key.Left, PhysicalKey.ArrowLeft); Taste(w, Key.Enter, PhysicalKey.Enter);
            Assert.Contains("Öffnet am Gerät: https://www.zdf.de/", w.Find<TextBlock>("tu-verlauf").Text); Taste(w, Key.Escape, PhysicalKey.Escape); Assert.Equal("s1", w.GappS(d).Lauf!.Value.Lauf.Seite); Tap(w, "tu-k-runter"); Assert.StartsWith("app-t2-", Fokus()); T0825bHilfe.Haken(w, "tu-weg"); Dispatcher.UIThread.RunJobs(); Assert.Contains(S().GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "3");
            d = T0825bHilfe.Auf(w, TU, "uhrtimer"); Tap(w, "tu-mode-3"); var rollen = S().GetVisualDescendants().OfType<ScrollViewer>().First(r => r.Extent.Height > r.Viewport.Height); Tap(w, "tu-krone-runter"); Assert.True(rollen.Offset.Y > 0); Tap(w, "tu-krone-hoch"); Assert.Equal(0, rollen.Offset.Y);
            foreach (var b in S().Wege().SelectMany(x => x)) Assert.True(b.Bounds.Height >= 48 && b.Bounds.Width >= 48, $"{b.Name}: {b.Bounds}"); // Tippziele
            Tap(w, "app-t4"); Assert.True(w.GappS(d).Lauf!.Value.Lauf.Timer); S().Sekunden(60); Assert.Equal("120", w.GappS(d).Lauf!.Value.Lauf.Werte["rest"]); S().Sekunden(200); Assert.Contains("Das Gerät vibriert", w.Find<TextBlock>("tu-verlauf").Text); Assert.False(w.GappS(d).Lauf!.Value.Lauf.Timer);
            Assert.DoesNotContain(w.Find<ComboBox>("tu-groesse").Items.Cast<object>(), x => x.ToString()!.Contains("Handy"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Bild einlesen: nur mit Herkunft, ohne Aufnahmeort, kaputte und falsche Dateien ändern nichts, Uhr lehnt ab")]
    public void Bild_einlesen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, TU, "rahmen"); var vor = d.Data.ToJsonString(); var gut = Path.Combine(root, "urlaub.jpg"); using (var b = new SKBitmap(2400, 1600)) { b.Erase(SKColors.SteelBlue); using var j = b.Encode(SKEncodedImageFormat.Jpeg, 90); var roh = j.ToArray(); var exif = "Exif\0\0GPS-GEHEIM-77"u8.ToArray(); File.WriteAllBytes(gut, [.. roh[..2], 0xFF, 0xE1, 0, (byte)(exif.Length + 2), .. exif, .. roh[2..]]); }
            foreach (var (n, b) in new (string, byte[])[] { ("leer.jpg", []), ("kaputt.png", [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]), ("text.webp", "kein Bild"u8.ToArray()) }) { var f = Path.Combine(root, n); File.WriteAllBytes(f, b); Assert.ThrowsAny<Exception>(() => w.GappBildLesen(d, f)); Assert.Null(w.GappS(d).Bild); } Assert.ThrowsAny<Exception>(() => w.GappBildLesen(d, Path.Combine(root, "x.exe")));
            w.GappBildLesen(d, gut); w.Show(TU); Settle(); Assert.Equal(vor, d.Data.ToJsonString()); Tap(w, "tu-bild-ja"); Assert.Contains("woher das Bild stammt", w.ProgramMessage(TU)); Assert.Equal(vor, d.Data.ToJsonString()); Tippe(w, "tu-bild-herkunft", "selbst fotografiert"); Tap(w, "tu-bild-ja"); var neu = P(d).Bilder[^1]; Assert.Equal(("urlaub", "selbst fotografiert"), (neu.Name, neu.Herkunft));
            Assert.DoesNotContain("GEHEIM-77", Encoding.Latin1.GetString(neu.Bytes()!)); Assert.True(neu.Bytes()!.Length <= AppPlan.MaxBildBytes); Assert.True(d.Undo()); Assert.Equal(vor, d.Data.ToJsonString());
            var u = T0825bHilfe.Auf(w, TU, "uhrtimer"); Assert.Contains("keine Bilder", Assert.Throws<InvalidOperationException>(() => w.GappBildLesen(u, gut)).Message);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825b Exporte nacheinander: jede Datei eigener Name und noch da, ZIP vollständig, Uhr ohne Web-App")]
    [InlineData(AN, "ausgaben")]
    [InlineData(TU, "medien")]
    [InlineData(TU, "uhrzaehler")]
    public async Task Exporte(string key, string vorlage)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, key, vorlage); w.GappAppFeld(d, "name", "Größe & <b>\"$x\"</b> 😀"); w.Show(key); Settle(); var f = new List<string>(); foreach (var e in vorlage == "uhrzaehler" ? ["kotlin", "liste"] : new[] { "kotlin", "web", "liste" }) f.Add(await Exportiere(w, key, e));
            Assert.Equal(f.Count, f.Distinct(StringComparer.OrdinalIgnoreCase).Count()); Assert.All(f, x => Assert.True(File.Exists(x), x)); using var z = ZipFile.OpenRead(f[0]); var n = z.Entries.Select(x => x.FullName).ToList(); foreach (var soll in new[] { "gradlew", "gradle/wrapper/gradle-wrapper.jar", "app/src/main/AndroidManifest.xml", ".github/workflows/", "LIESMICH.md", ".gitignore" }) Assert.Contains(n, x => x.StartsWith(soll, StringComparison.Ordinal));
            if (vorlage != "uhrzaehler") { using var web = ZipFile.OpenRead(f[1]); Assert.Contains(web.Entries, x => x.FullName == "sw.js"); Assert.Contains(web.Entries, x => x.FullName.EndsWith(".webmanifest", StringComparison.Ordinal) || x.FullName == "manifest.json"); }
            else { Tap(w, "prog-export-web"); await Until(() => w.ProgramMessage(key).Contains("keinen Browser")); }
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825b ECHT: Web-App im Browser (unsichtbar, leeres Profil) startet, läuft nach dem Abschalten des Servers weiter")]
    [InlineData(AN, "einkauf")]
    [InlineData(TU, "tvtimer")]
    public async Task Web_app_offline(string key, string vorlage)
    {
        if (WebsitePreview.FindBrowser() is null) Assert.Skip("Edge und Chrome fehlen auf diesem PC.");
        var (w, _, _) = Ui.Open();
        try { var d = T0825bHilfe.Auf(w, key, vorlage); _ = w.GappWebPruefen(d); await T0825bHilfe.Fertig(w, 90000); Assert.True(w.GappS(d).Geprueft?.Contains("läuft ohne Verbindung weiter") == true, w.GappS(d).Geprueft + " | " + w.ProgramMessage(key)); Assert.Contains("Sie lässt sich installieren", w.GappS(d).Geprueft); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b APK mit ersetztem Gradle: erst fragen, Argumente als Liste, Datei nie überschrieben, Fehler ohne Pfad, Abbruch und Schließen beenden den Lauf, Claude baut ohne Netz")]
    public async Task Apk_bau()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, AN, "einkauf"); var laeufe = new List<IReadOnlyList<string>>(); var code = 0; var warten = false; var ende = 0; var da = false; w.GappSdkSuche = () => ("C:\\sdk", "java.exe"); w.GappGradleDa = () => da;
            w.GappGradle = async (_, a, o, z, ct) => { laeufe.Add(a); Assert.True(File.Exists(Path.Combine(o, "app", "src", "main", "AndroidManifest.xml"))); if (warten) try { await Task.Delay(-1, ct); } finally { ende++; } if (code != 0) { z("e: file:///" + o.Replace('\\', '/') + "/app/Plan.kt:3:1 Unresolved reference"); z("e2 C:\\Users\\jemand\\x"); return code; } var q = Path.Combine(o, "app", "build", "outputs", "apk", "debug"); Directory.CreateDirectory(q); File.WriteAllText(Path.Combine(q, "app-debug.apk"), "PK"); return 0; };
            w.GappApk(d); w.Show(AN); Settle(); Assert.Empty(laeufe); Tap(w, "an-bau-nein"); Assert.Empty(laeufe); w.GappApk(d); w.Show(AN); Settle(); Tap(w, "an-bau-ja"); await T0825bHilfe.Fertig(w); Assert.Single(laeufe); Assert.Contains("assembleDebug", laeufe[0]); Assert.DoesNotContain("--offline", laeufe[0]); var eins = w.GappS(d).Apk; Assert.EndsWith(".apk", eins); Assert.DoesNotContain(":\\", w.ProgramMessage(AN));
            da = true; w.GappApk(d); await T0825bHilfe.Fertig(w); Assert.Equal(2, laeufe.Count); Assert.NotEqual(eins, w.GappS(d).Apk);
            code = 1; w.GappApk(d); await T0825bHilfe.Fertig(w); Assert.Contains("ließ sich nicht bauen", w.ProgramMessage(AN)); Assert.Contains("Unresolved reference", w.ProgramMessage(AN)); Assert.DoesNotContain(":/", w.ProgramMessage(AN)); Assert.DoesNotContain(":\\", w.ProgramMessage(AN)); code = 0;
            warten = true; w.GappApk(d); w.Show(AN); Settle(); await Until(() => laeufe.Count == 4); Tap(w, "an-mode-1"); Assert.Equal(1, w.GappS(d).Modus); Tap(w, "an-abbrechen"); await T0825bHilfe.Fertig(w); Assert.Equal(1, ende); Assert.Equal(1, w.GappS(d).Modus); w.GappApk(d); await Until(() => laeufe.Count == 5); w.Close(); await Until(() => ende == 2);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Projekt von der Platte ist fremd: Claude baut und prüft es nicht, auch nicht nach einer eigenen Änderung; die Person wird gefragt, gebaut wird nur der bestätigte Stand")]
    public async Task Fremdes_projekt()
    {
        var (a, _, root) = Ui.Open(); string datei; try { var x = T0825bHilfe.Auf(a, AN, "einkauf"); datei = Path.Combine(root, "von-der-platte.tdoc"); x.Save(datei); } finally { a.Close(); }
        var (w, _, ziel) = Ui.Open();
        try
        {
            var d = w.ProgramOpen(AN, datei); w.Show(AN); Settle(); var laeufe = new List<string>(); w.GappSdkSuche = () => (@"C:\sdk", "java.exe"); w.GappGradleDa = () => true; w.GappGradle = (_, _, o, _, _) => { laeufe.Add(File.ReadAllText(Path.Combine(o, "app", "src", "main", "res", "values", "texte.xml"))); return Task.FromResult(1); };
            var m = await PlatteE2E.Bridge(w, AN, Path.Combine(ziel, "c")); foreach (var b in new[] { "an-apk", "an-pruefen", "an-seite", "an-apk", "an-pruefen" }) await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); await T0825bHilfe.Fertig(w); Assert.Empty(laeufe); Assert.Null(w.GappS(d).Geprueft); Assert.Null(w.GappS(d).Frage); PlatteE2E.End();
            w.GappApk(d); w.Show(AN); Settle(); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("kam aus einer Datei") == true); w.GappAppFeld(d, "name", "Nach der Frage"); w.GappFrage(d, true); await T0825bHilfe.Fertig(w); Assert.Empty(laeufe); Assert.Contains("geändert", w.ProgramMessage(AN));
            w.GappFrage(d, true); await T0825bHilfe.Fertig(w); Assert.Contains("Nach der Frage", Assert.Single(laeufe)); w.GappAppFeld(d, "name", "Danach"); w.GappApk(d); await T0825bHilfe.Fertig(w); Assert.Contains("Danach", laeufe[1]);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825b Claude über die Brücke: anlegen, ändern, speichern, exportieren, rückgängig")]
    [InlineData(AN, "einkauf", "an")]
    [InlineData(TU, "medien", "tu")]
    public async Task Claude_baut(string key, string vorlage, string px)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, key, vorlage); var vorher = d.Data.ToJsonString(); var m = await PlatteE2E.Bridge(w, key, Path.Combine(root, "c")); async Task Ok(string tool, JsonObject a) { var r = await PlatteE2E.Rufe(w, m, tool, a, false); Assert.False(r.Failed, tool + ": " + r.Text); Assert.Equal("", r.Karte); Assert.DoesNotContain(root, r.Text); }
            var n = P(d).Seiten.Count; await Ok("befehl", new() { ["name"] = px + "-seite" }); Assert.Equal(n + 1, P(d).Seiten.Count); await Ok("dokument_setzen", new() { ["pfad"] = $"seiten/{n}/name", ["wert"] = "Von Claude" }); Assert.Equal("Von Claude", P(d).Seiten[n].Name);
            await Ok("befehl", new() { ["name"] = px + "-regel" }); await Ok("speichern", []); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(d.Path!, d.Studio).Data.ToJsonString()); await Ok("exportieren", new() { ["format"] = "kotlin", ["datei"] = "von-claude" });
            using (var z = ZipFile.OpenRead(Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories)))) Assert.NotNull(z.GetEntry("gradlew")); for (var k = 0; k < 10 && d.Data.ToJsonString() != vorher; k++) Assert.True(d.Undo(), "Rückgängig endet zu früh"); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Grenzen für Claude: Kennung, Gerät, Bilder und Herkunft gesperrt, Einlesen nur Person, kaputter Plan abgelehnt; den ersten Gradle-Lauf startet Claude selbst, sichtbar und mit Abbrechen")]
    public async Task Claude_grenzen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, TU, "rahmen"); var m = await PlatteE2E.Bridge(w, TU, Path.Combine(root, "c")); var vorher = d.Data.ToJsonString();
            foreach (var (pfad, wert) in new (string, JsonNode)[] { ("kennung", "x"), ("geraet", "handy"), ("bilder/0/herkunft", "CC0"), ("bilder/0/daten", "AAAA"), ("bilder", new JsonArray()), ("paket", "Nicht Gut"), ("seiten", new JsonArray()) }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = pfad, ["wert"] = wert }, true); Assert.True(r.Failed, pfad + ": " + r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
            var b = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "tu-bild" }, true); Assert.True(b.Failed, b.Text); Assert.Contains("nur die Person", b.Text); var lauf = 0; IReadOnlyList<string> args = []; var da = false; w.GappSdkSuche = () => ("C:\\sdk", "java.exe"); w.GappGradleDa = () => da; var weiter = new TaskCompletionSource(); w.GappGradle = async (_, a, _, z, ct) => { lauf++; args = a; if (lauf == 1) { z("Downloading https://services.gradle.org/distributions/gradle-9-bin.zip"); await weiter.Task.WaitAsync(ct); } if (lauf == 2) z("Failed to install the following Android SDK packages as some licences have not been accepted."); return 1; };
            await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "tu-apk" }, true); await Until(() => lauf == 1); Assert.Null(w.GappS(d).Frage); Assert.DoesNotContain("--offline", args); Assert.Contains("mehrere hundert MB", w.ProgramMessage(TU)); await Until(() => { w.Show(TU); Settle(); return w.TryFind<TextBlock>("tu-zeile")?.Text == "Lädt gradle-9-bin.zip"; }); Tap(w, "tu-abbrechen"); await T0825bHilfe.Fertig(w); Assert.Contains("Abgebrochen", w.ProgramMessage(TU));
            await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "tu-apk" }, true); await T0825bHilfe.Fertig(w); Assert.Equal(2, lauf); Assert.Contains("Lizenz des Android-SDK", w.ProgramMessage(TU)); lauf = 2; da = true; await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "tu-apk" }, true); await T0825bHilfe.Fertig(w); Assert.Equal(3, lauf); Assert.Contains("--offline", args);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b lokale KI (ersetzt): ein Knopf mit Folge, Vorschau ändert nichts, ein Rückgängig-Schritt; Bilder und Dateinamen gehen nicht an die KI")]
    public async Task Ki_knopf()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            var ki = new FixedKi(_ => Plan("knopf.anlegen", new() { ["text"] = "+10", ["tat"] = "plus", ["ziel"] = "stand", ["wert"] = "10" })); w.KiBackendsOverride = () => [ki]; var d = T0825bHilfe.Auf(w, TU, "uhrzaehler"); var vor = d.Data.ToJsonString(); var h = d.History.Count;
            var ph = await Ask(w, TU, "Füg einen Knopf hinzu, der 10 dazuzählt"); Assert.True(ph == "vorschau", ph + ": " + w.AssistLast?.Message); Assert.Equal(vor, d.Data.ToJsonString()); Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            Assert.Equal("+10", P(d).Seiten[0].Teile[^1].Text); Assert.Equal(h + 1, d.History.Count); Tap(w, "assist-undo"); Assert.Equal(vor, d.Data.ToJsonString());
            var r = T0825bHilfe.Auf(w, TU, "rahmen"); w.GappS(r).Daten = "b1"; w.GappDatenFeld(r, "name", "GEHEIM-77"); ki.Alles.Clear(); await Ask(w, TU, "Füg einen Knopf hinzu, der vibriert"); Assert.NotEmpty(ki.Alles); Assert.DoesNotContain(ki.Alles, t => t.Contains("GEHEIM-77") || t.Contains(P(r).Bilder[0].Daten[..80]));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Kotlin-Projekte aller Vorlagen für den echten Bau ablegen, genau wie der Export (TRENDO_T0825B_AUS)")]
    public void Kotlin_Projekte_ablegen()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825B_AUS") is not { Length: > 0 } aus) { Assert.Skip("Nur für den echten Bau."); return; }
        foreach (var v in AppVorlagen.Alle) foreach (var (datei, inhalt) in MainWindow.GappKotlin(AppVorlagen.Neu(v.Id, "k"))) { var f = Path.Combine(aus, v.Id, datei); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, inhalt); }
    }

    [AvaloniaFact(DisplayName = "T-0825b ECHT lokale KI Android-Apps")]
    public Task Echt_android() => T0825bHilfe.Echt(AN, "einkauf", "Android-Apps", "echtlauf-lokale-ki-android.md", "Füg einen Knopf „Liste leeren“ hinzu, der die ganze Einkaufsliste leert.", d => { var r = P(d).Regeln[^1]; Assert.Equal(("liste_leeren", "einkauf"), (r.Dann[0].Was, r.Dann[0].Ziel)); return P(d).RegelText(r); });
    [AvaloniaFact(DisplayName = "T-0825b ECHT lokale KI TV- & Uhr-Apps")]
    public Task Echt_tvuhr() => T0825bHilfe.Echt(TU, "uhrzaehler", "TV- & Uhr-Apps", "echtlauf-lokale-ki-tvuhr.md", "Füg einen Knopf „+10“ hinzu, der 10 zum Stand dazuzählt.", d => { var r = P(d).Regeln[^1]; Assert.Equal(("plus", "stand", "10"), (r.Dann[0].Was, r.Dann[0].Ziel, r.Dann[0].Text)); return P(d).RegelText(r); });
}
