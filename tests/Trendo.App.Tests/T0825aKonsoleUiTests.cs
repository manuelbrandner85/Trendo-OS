using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825a: Helfer der vier Programme-Studios.</summary>
static class T0825aHilfe
{
    internal const string Schalter = "TRENDO_T0825A_ECHT";
    /// <summary>Ein Werkzeug der Claude-Brücke aufrufen; es muss ohne Zustimmungskarte klappen.</summary>
    internal static async Task<string> Ok(MainWindow w, object m, string tool, JsonObject a) { var r = await PlatteE2E.Rufe(w, (dynamic)m, tool, a, false); Assert.False((bool)r.Failed, tool + ": " + r.Text); Assert.Equal("", (string)r.Karte); return r.Text; }
    internal static async Task Fertig(MainWindow w, string key, int ms = 240_000) { await Until(() => w.DdLetzterLauf.IsCompleted && !w.DdLaeuft(key), ms, () => w.ProgramMessage(key)); Settle(); }
    /// <summary>Alle Exporte nacheinander: jede Datei bleibt, keine enthält Benutzerpfade.</summary>
    internal static async Task<Dictionary<string, string>> Alle(MainWindow w, string key, string root, params string[] namen)
    {
        var r = new Dictionary<string, string>(); foreach (var n in namen) r[n] = await Lang(w, key, n); Assert.Equal(r.Count, r.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count());
        foreach (var f in r.Values) { Assert.True(File.Exists(f), f); foreach (var (name, b) in Inhalt(f)) foreach (var e in new[] { Encoding.UTF8, Encoding.Unicode }) { var t = e.GetString(b); Assert.DoesNotContain(root, t, StringComparison.OrdinalIgnoreCase); Assert.False(t.Contains(Path.DirectorySeparatorChar + Environment.UserName + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase), $"Benutzerpfad in {Path.GetFileName(f)}/{name}"); } } return r;
    }
    static async Task<string> Lang(MainWindow w, string key, string name)
    {
        Tap(w, "prog-export-" + name); await Until(() => w.ProgramMessage(key).StartsWith("Exportiert: ", StringComparison.Ordinal), 300_000, () => name + ": " + w.ProgramMessage(key)); var f = w.ProgramMessage(key)["Exportiert: ".Length..].Trim(); Assert.True(new FileInfo(f) is { Exists: true, Length: > 20 }, f); w.Show(key); Settle(); return f;
    }
    internal static List<(string Name, byte[] Inhalt)> Inhalt(string f)
    {
        if (Path.GetExtension(f) is not (".zip" or ".vsix")) return [(Path.GetFileName(f), File.ReadAllBytes(f))]; using var z = ZipFile.OpenRead(f); return [.. z.Entries.Where(e => e.Length > 0).Select(e => { using var s = e.Open(); using var m = new MemoryStream(); s.CopyTo(m); return (e.FullName, m.ToArray()); })];
    }
    internal static void Vorschlaege(MainWindow w, string key, string tpl) { Open(w, key, tpl); for (var i = 0; i < 3; i++) { var t = (string)w.Find<Button>("auftrag-chip-" + i).Content!; Assert.True(t.Split(' ').Length >= AssistChain.KiFirstWords, t); } }
    /// <summary>Höchstens 40 sichtbare Knöpfe je Ansicht, jede Eingabe hat einen Namen, keine leere Auswahl.</summary>
    internal static void Ruhig(MainWindow w, string work)
    {
        var p = w.Find<StackPanel>(work); var alle = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(p).OfType<Control>().Where(c => c.IsEffectivelyVisible).ToList(); Assert.InRange(alle.OfType<Button>().Count(b => b.Name is { Length: > 0 }), 0, 40);
        foreach (var c in alle.Where(c => c is TextBox or ComboBox && c.Name is { Length: > 0 } n && !n.StartsWith("PART_", StringComparison.Ordinal))) Assert.False(string.IsNullOrWhiteSpace(Avalonia.Automation.AutomationProperties.GetName(c)), c.Name + " ohne Namen"); Assert.All(alle.OfType<ComboBox>(), c => Assert.True(c.SelectedIndex >= 0, c.Name + " ist leer"));
    }
}

/// <summary>T-0825a „Kommandozeilen-Programme“ vom Klick bis zum laufenden Programm.</summary>
[Collection("Claude")]
public class T0825aKonsole_Ui
{
    const string KB = MainWindow.KonsoleKey;
    static KbBuch B(ProgramDocument d) => MainWindow.KbBuchVon(d);
    static void Zeige(MainWindow w, ProgramDocument d, string a) { w.KbZeige(d, a); w.Show(KB); Settle(); Assert.Null(w.TryFind<Control>("kb-fehler")); }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 Menüleiste: Knopfleiste aus → Befehle, Angaben, Bausteine, Probe, Testfälle und alle Ansichten über das Menü; der goldene Hauptschritt ist der nächste Schritt")]
    public void Menue_alles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(KB); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(KB)!; string Haupt() => MainWindow.Programs[KB].MainStep!(d)!; Assert.Equal("kb-befehl", Haupt());
            Menue(w, KB, "kb-befehl"); Assert.Equal(2, B(d).Befehle.Count); Assert.Equal("kb-probe", Haupt()); Menue(w, KB, "kb-angabe"); Menue(w, KB, "kb-option"); Menue(w, KB, "kb-schalter"); Assert.Equal(["argument", "argument", "option", "schalter"], B(d).Befehle[1].Teile.Select(t => t.Art)); Menue(w, KB, "kb-angabe-weg"); Assert.Equal(3, B(d).Befehle[1].Teile.Count);
            Menue(w, KB, "kb-baustein"); Assert.Equal(1, B(d).AktivSchritt); Menue(w, KB, "kb-hoch"); Assert.Equal(0, B(d).AktivSchritt); Menue(w, KB, "kb-runter"); Menue(w, KB, "kb-baustein-weg"); Assert.Single(B(d).Befehle[1].Schritte); Menue(w, KB, "kb-befehl"); Menue(w, KB, "kb-befehl-weg"); Assert.Equal(2, B(d).Befehle.Count); Menue(w, KB, "kb-pruefen");
            Menue(w, KB, "kb-probe"); Assert.Equal("probe", B(d).Ansicht); Assert.Equal("kb-merken", Haupt()); Menue(w, KB, "kb-merken"); Assert.Single(B(d).Faelle); Assert.Equal("kb-tests", Haupt()); Menue(w, KB, "kb-tests"); Assert.Contains("stimmt", w.ProgramMessage(KB)); Menue(w, KB, "kb-uebernehmen"); Menue(w, KB, "kb-fall-weg"); Assert.Empty(B(d).Faelle); Menue(w, KB, "kb-leeren");
            foreach (var a in Konsolenbuch.Ansichten) { Menue(w, KB, "kb-v-" + a.Id); Assert.Equal(a.Id, B(d).Ansicht); Assert.Null(w.TryFind<Control>("kb-fehler")); T0825aHilfe.Ruhig(w, "kb-work"); }
            var v = w.ProgramNew(KB, "umrechnen"); foreach (var a in Konsolenbuch.Ansichten) { w.KbZeige(v, a.Id); w.Show(KB); Settle(); Assert.Null(w.TryFind<Control>("kb-fehler")); T0825aHilfe.Ruhig(w, "kb-work"); }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 Bauen per Klick: erster Schritt, Namen, Angabe mit Grenzen, Rechnung und Text; Getipptes überlebt den Ansichtswechsel; ein Fehler springt an seine Stelle; Probelauf zeigt Ausgabe, Fehlerkanal und Exitcode")]
    public void Bauen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, KB); Tap(w, "prog-first-step"); Tippe(w, "kb-b-name", "quadrat"); Tap(w, "kb-b-angabe"); Tippe(w, "kb-t-name", "seite"); w.Find<ComboBox>("kb-t-typ").SelectedIndex = Array.FindIndex(Konsolenbuch.Typen, t => t.Id == "zahl"); Settle(); Tippe(w, "kb-t-min", "0"); Assert.Equal(("seite", "zahl", 0d), (B(d).Befehle[1].Teile[1].Name, B(d).Befehle[1].Teile[1].Typ, B(d).Befehle[1].Teile[1].Min));
            var l = w.Find<ListBox>("kb-schritte"); l.SelectedIndex = 0; Settle(); Tap(w, "kb-b-baustein"); w.Find<ComboBox>("kb-s-art").SelectedIndex = Array.FindIndex(Konsolenbuch.Bausteine, t => t.Id == "rechne"); Settle(); Tippe(w, "kb-s-ziel", "f"); Tippe(w, "kb-s-a", "seite * seit"); Assert.Equal("kb-pruefen", MainWindow.Programs[KB].MainStep!(d)); Assert.NotNull(w.TryFind<ListBox>("kb-befunde"));
            w.KbZeige(d, "probe"); w.Show(KB); Settle(); BueroAusbau_Ui.Cmd(w, "prog-cmd-kb-pruefen"); Assert.Equal(("befehle", 1), (B(d).Ansicht, B(d).AktivSchritt)); Assert.Contains("seit", w.ProgramMessage(KB)); Tippe(w, "kb-s-a", "seite * seite"); Assert.DoesNotContain(Konsolenbuch.Pruefen(B(d)), p => p.Fehler);
            Tap(w, "kb-b-baustein"); var h = d.History.Count; var t0 = w.Find<TextBox>("kb-s-a"); t0.Text = "{name}: {f}"; t0.Text = "{name}: {f} m² „groß“"; Settle(); Assert.Equal(h + 1, d.History.Count); Zeige(w, d, "code"); Assert.Contains("m²", Konsolenbuch.Befehl(B(d)).Schritte[2].A); Assert.NotNull(w.TryFind<TextBox>("kb-code"));
            Zeige(w, d, "probe"); Tippe(w, "kb-aufruf", "quadrat Erika 2,5"); Tap(w, "kb-b-probe"); Assert.Equal("Hallo Erika!\nErika: 6.25 m² „groß“\n", w.Find<TextBox>("kb-ausgabe").Text); Assert.Contains("Exitcode 0", w.Find<TextBlock>("kb-exit").Text); Tippe(w, "kb-aufruf", "quadrat Erika -- -1"); Tap(w, "kb-b-probe"); Assert.Contains("Exitcode 2", w.Find<TextBlock>("kb-exit").Text); Assert.Contains("seite", w.Find<TextBox>("kb-kanal").Text); Assert.Equal("", w.Find<TextBox>("kb-ausgabe").Text ?? "");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 ECHT gebaut: derselbe Aufruf läuft in C#, Python und Rust mit gleichem Ergebnis, alle Testfälle stimmen in allen Sprachen, ein geänderter Testfall fällt auf; Verlassen der Seite springt nicht zurück; Abbrechen endet sofort", Timeout = 600_000)]
    public async Task Echt_gebaut()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var da = Konsolenbuch.Sprachen.Where(s => KonsolenBau.Fehlt(s.Id) is null).ToList(); if (da.Count == 0) Assert.Skip("Weder .NET SDK noch Python noch Rust vorhanden.");
            var d = Open(w, KB, "umrechnen"); Zeige(w, d, "probe"); foreach (var s in da) { w.Find<ComboBox>("kb-sprache").SelectedIndex = Array.IndexOf(Konsolenbuch.Sprachen, s); Settle(); var vorher = w.DdLetzterLauf; Tap(w, "kb-b-echt"); /* nicht „läuft noch“: Python ist auf langsamen Rechnern hier schon fertig */ Assert.True(!ReferenceEquals(vorher, w.DdLetzterLauf), $"{s.Name} startet nicht: {w.ProgramMessage(KB)}"); await T0825aHilfe.Fertig(w, KB); Assert.True(w.TryFind<TextBlock>("kb-exit") is { Text: { } e } && e.StartsWith(s.Name, StringComparison.Ordinal) && e.EndsWith("Exitcode 0", StringComparison.Ordinal), w.ProgramMessage(KB)); Assert.Contains("genau dasselbe", w.Find<TextBlock>("kb-vergleich").Text); }
            Zeige(w, d, "faelle"); Tap(w, "kb-b-alle"); w.Show("home"); Settle(); var wo = w.CurrentView; await T0825aHilfe.Fertig(w, KB); Assert.Equal(wo, w.CurrentView); Assert.Equal(da.Count, w.ProgramMessage(KB).Split("stimmen").Length - 1); Zeige(w, d, "faelle"); w.Find<TextBox>("kb-f-ausgabe").Text = "falsch\n"; Settle(); Tap(w, "kb-b-tests"); Assert.Contains("1 Testfall weicht ab", w.ProgramMessage(KB)); Assert.NotNull(w.TryFind<TextBlock>("kb-abweichung"));
            Zeige(w, d, "probe"); Tap(w, "kb-b-echt"); Tap(w, "kb-abbrechen"); await T0825aHilfe.Fertig(w, KB, 30_000); Assert.Contains("Abgebrochen", w.ProgramMessage(KB)); Assert.False(w.DdLaeuft(KB));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 Dateien: alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad; das fertige Programm aus dem ZIP läuft", Timeout = 600_000)]
    public async Task Dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (KonsolenBau.Fehlt("csharp") is { } f) Assert.Skip(f); Open(w, KB, "umrechnen"); var r = await T0825aHilfe.Alle(w, KB, root, "projekt-csharp", "projekt-python", "projekt-rust", "liesmich", "powershell", "bash", "fertig"); Assert.Contains(T0825aHilfe.Inhalt(r["projekt-rust"]), x => x.Name == "umrechnen/src/main.rs"); Assert.Contains(T0825aHilfe.Inhalt(r["projekt-csharp"]), x => x.Name == "umrechnen/.gitignore");
            var exe = T0825aHilfe.Inhalt(r["fertig"]).Single(x => x.Name.StartsWith("umrechnen/umrechnen", StringComparison.Ordinal)); var o = Directory.CreateDirectory(Path.Combine(root, "lauf")).FullName; var p = Path.Combine(o, Path.GetFileName(exe.Name)); File.WriteAllBytes(p, exe.Inhalt); if (!OperatingSystem.IsWindows()) Assert.Skip("Das fertige Programm ist eine Windows-EXE.");
            var l = await EwProzess.Lauf(p, ["temperatur", "100"], o, TimeSpan.FromMinutes(1), TestContext.Current.CancellationToken); Assert.Equal((0, "212 °F"), (l.Exit, l.Aus.Trim()));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a Kinderprofil: In allen vier Studios baut, startet und exportiert ein Kind kein Programm und vertraut keinem fremden Projekt; Entwerfen geht", Timeout = 120_000)]
    public async Task Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { ProgramBand = true }; w.Show(); Settle();
        try
        {
            Assert.Equal(Principal.ChildProfile.Name, w.CurrentPrincipal.Name); w.PaStartErsatz = (_, _, _) => throw new InvalidOperationException("gestartet");
            foreach (var (key, vorlage, taten, export) in new (string, string, Func<ProgramDocument, Task>[], string)[] {
                (MainWindow.KonsoleKey, "umrechnen", [w.KbEcht, d => w.KbTestsEcht(d, false)], "fertig"), (MainWindow.InstallerKey, "leer", [w.IbBeispiel, w.IbPruefen, w.IbBauen], "setup"), (MainWindow.AddonKey, "", [w.AdProbieren], "paket"), (MainWindow.DesktopappKey, "rechner", [d => w.PaStarten(d)], "programm") })
            {
                w.Show(key); Settle(); var d = w.ProgramNew(key, vorlage.Length > 0 ? vorlage : MainWindow.Programs[key].Templates[^1].Id); w.Show(key); Settle(); Assert.True(w.EwVertraut(d));
                foreach (var t in taten) { var e = await Assert.ThrowsAsync<InvalidOperationException>(() => t(d)); Assert.Equal(MainWindow.NurErwachseneAusfuehren, e.Message); Assert.False(w.DdLaeuft(key)); }
                var x = MainWindow.Programs[key].Exports.Single(y => y.Name == export); var ziel = Path.Combine(root, "kind" + x.Extension); Assert.Equal(MainWindow.NurErwachseneAusfuehren, (await Assert.ThrowsAsync<InvalidOperationException>(() => x.WriteAsync!(d, ziel))).Message); Assert.Equal(MainWindow.NurErwachseneAusfuehren, Assert.Throws<InvalidOperationException>(() => x.Write(d, ziel)).Message); Assert.False(File.Exists(ziel));
                if (key == KB) foreach (var n in new[] { "projekt-python", "powershell", "bash" }) Assert.Equal(MainWindow.NurErwachseneAusfuehren, Assert.Throws<InvalidOperationException>(() => MainWindow.Programs[key].Exports.Single(y => y.Name == n).Write(d, ziel)).Message);
                var c = MainWindow.Programs[key].Ribbon.SelectMany(g => g.Cmds).Single(y => y.Label == "Projekt vertrauen"); Assert.Equal(MainWindow.NurErwachseneAusfuehren, Assert.Throws<InvalidOperationException>(() => c.Run(d)).Message);
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a Fremdes Projekt: Öffnen baut und startet nichts, „Bauen und starten“ und der Programm-Export sind gesperrt, Claude kann nicht vertrauen; nach dem Ja der Person läuft es; eigene Projekte gelten nach dem Wiederöffnen weiter als eigene", Timeout = 600_000)]
    public async Task Fremd()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (KonsolenBau.Fehlt("python") is { } fehlt) Assert.Skip(fehlt); var b = Konsolenbuch.Notizen(); b.Sprache = "python"; b.Hilfe = "Von jemand anderem"; var f = Path.Combine(root, "fremd.tdoc"); new ProgramDocument(MainWindow.KonsoleStudio, "Fremd", Konsolenbuch.Json(b)).Save(f);
            Open(w, KB); var d = w.ProgramOpen(KB, f); w.Show(KB); Settle(); Assert.False(w.EwVertraut(d)); Assert.NotNull(w.TryFind<TextBlock>("kb-fremd")); w.KbProbe(d); w.Show(KB); Settle(); Assert.Contains("Exitcode", w.Find<TextBlock>("kb-exit").Text); Tap(w, "kb-b-echt"); Assert.Contains("kommt nicht von diesem PC", w.ProgramMessage(KB)); Assert.False(w.DdLaeuft(KB)); await Assert.ThrowsAsync<InvalidOperationException>(() => MainWindow.Programs[KB].Exports.First(e => e.Name == "fertig").WriteAsync!(d, Path.Combine(root, "x.zip")));
            var m = await PlatteE2E.Bridge(w, KB, Path.Combine(root, "c")); try { var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "kb-vertrauen" }, true); Assert.True(r.Failed); Assert.Contains("nur die Person", r.Text); r = await PlatteE2E.Rufe(w, m, "klicken", new() { ["ziel"] = "kb-b-vertrauen" }, true); Assert.True(r.Failed); Assert.False(w.EwVertraut(d)); await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "hilfe", ["wert"] = "Neu" }, true); Assert.False(w.EwVertraut(d)); } finally { PlatteE2E.End(); }
            w.Show(KB); Settle(); Tap(w, "kb-b-vertrauen"); Assert.True(w.EwVertraut(d)); Assert.Null(w.TryFind<TextBlock>("kb-fremd")); Tap(w, "kb-b-echt"); await T0825aHilfe.Fertig(w, KB); Assert.Contains("Python", w.Find<TextBlock>("kb-exit").Text);
            var e2 = w.ProgramNew(KB, "umrechnen"); w.Show(KB); Settle(); Assert.True(w.EwVertraut(e2)); var g = Path.Combine(root, "eigen.tdoc"); e2.Save(g); Assert.True(w.EwVertraut(ProgramDocument.Load(g))); var j = JsonNode.Parse(File.ReadAllText(g))!; File.WriteAllText(g, j.ToJsonString().Replace("Rechnet Temperaturen", "Rechnet alles")); Assert.False(w.EwVertraut(ProgramDocument.Load(g)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a Sicherheit: Eigen ist nur, was in Trendo neu entstand. Fremder Inhalt bleibt fremd nach Abkoppeln, Neuladen, Übernehmen, alter Version, Einfügen und Wiederholen; Rückgängig zum eigenen Stand gilt wieder; ein fremdes Dokument mit „help“ führt beim Öffnen nichts aus")]
    public void Fremd_bleibt_fremd()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            ProgramDocument Fremd(string hilfe) { var b = Konsolenbuch.Notizen(); b.Hilfe = hilfe; return new(MainWindow.KonsoleStudio, "Fremd", Konsolenbuch.Json(b)); } string Datei(string n) { var f = Path.Combine(root, n + ".tdoc"); Fremd("Fremd " + n).Save(f); return f; }
            Assert.False(w.EwVertraut(Fremd("ohne Datei"))); var lose = ProgramDocument.Load(Datei("lose")); lose.Detach("Kopie"); Assert.False(w.EwVertraut(lose)); Assert.False(w.EwVertraut(ProgramDocument.Restore(Datei("sicherung"))));
            var d = Open(w, KB, "umrechnen"); Assert.True(w.EwVertraut(d)); d.TakeOver(ProgramDocument.Load(Datei("a")), "x"); Assert.False(w.EwVertraut(d)); d.Edit("x", x => x["hilfe"] = "bearbeitet"); Assert.False(w.EwVertraut(d)); d.Undo(); Assert.False(w.EwVertraut(d)); d.Undo(); Assert.True(w.EwVertraut(d)); d.Redo(); Assert.False(w.EwVertraut(d)); d.Undo();
            d.RestoreVersion(Datei("b")); Assert.False(w.EwVertraut(d)); d.Undo(); Assert.True(w.EwVertraut(d)); var eigen = Path.Combine(root, "eigen.tdoc"); d.Save(eigen); File.Copy(Datei("c"), eigen, true); d.ReloadFromDisk(); Assert.False(w.EwVertraut(d));
            // Ein fremdes Dokument kurz auf einen bekannten Stand setzen und zurück: bleibt fremd
            var q = ProgramDocument.Load(Datei("e")); var bekannt = w.ProgramNew(KB, "notizen"); Assert.True(w.EwVertraut(bekannt)); q.ReplaceData(bekannt.Data.ToJsonString()); Assert.True(w.EwVertraut(q)); q.Undo(); Assert.False(w.EwVertraut(q));
            var h = Konsolenbuch.Notizen(); h.Befehle[1].Teile.Add(new() { Art = "schalter", Name = "help", Hilfe = "x" }); h.Befehle[1].Teile[0].Pflicht = false; h.Befehle[1].Schritte[^1].A = "x"; h.AktivBefehl = h.Befehle[1].Id; var spur = Path.Combine(Path.GetTempPath(), "notizen.txt"); var vorher = File.Exists(spur); var hf = Path.Combine(root, "hilfe.tdoc"); new ProgramDocument(MainWindow.KonsoleStudio, "Hilfe", Konsolenbuch.Json(h)).Save(hf); w.ProgramOpen(KB, hf); w.Show(KB); Settle(); Assert.NotNull(w.TryFind<TextBlock>("kb-fremd")); Assert.Null(w.TryFind<TextBox>("kb-hilfetext")); Assert.Equal(vorher, File.Exists(spur));
        }
        finally { w.Close(); }
    }

    /// <summary>Befund vom 08.12.2026 (reports/T-0825a/logs/rot/herkunft.txt): Gemerkter Inhalt bringt seine Herkunft mit.</summary>
    [AvaloniaTheory(DisplayName = "T-0825a Sicherheit: Vorher, Nachher, Behalten, KI-Vorschau und Claudes Arbeitsdatei machen aus fremdem Inhalt kein eigenes Projekt", Timeout = 120_000), InlineData("nachher"), InlineData("behalten"), InlineData("vorschau"), InlineData("datei")]
    public async Task Herkunft_wandert_mit(string weg)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var b = Konsolenbuch.Notizen(); b.Hilfe = "Fremd " + weg; var fremd = new ProgramDocument(MainWindow.KonsoleStudio, "Fremd", Konsolenbuch.Json(b));
            var d = Open(w, KB, "umrechnen"); Assert.True(w.EwVertraut(d));
            async Task Setze(string wert) { var m = await PlatteE2E.Bridge(w, KB, Path.Combine(root, "c")); var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new JsonObject { ["pfad"] = "hilfe", ["wert"] = wert }, true); Assert.False(r.Failed, r.Text); Assert.Equal(wert, d.Text("hilfe")); }
            if (weg is "nachher" or "behalten")
            {
                await Setze("Eins"); Assert.True(w.EwVertraut(d)); d.TakeOver(fremd, "x"); await Setze("Zwei"); Assert.True(w.ClaudeChangePending(KB)); Assert.False(w.EwVertraut(d));
                w.ClaudeChangeDecide(KB, "vorher"); Assert.True(w.EwVertraut(d)); w.ClaudeChangeDecide(KB, weg); Assert.Equal("Zwei", d.Text("hilfe"));
            }
            else if (weg == "vorschau")
            {
                d.TakeOver(fremd, "x"); var t = w.AssistTargetFor(KB)!; var s = t.Begin(); s.Run(new(t.Actions.First(a => a.Id == "befehl.anlegen"), new() { ["name"] = "gruss", ["hilfe"] = "Grüßt.", ["angaben"] = "", ["rechnung"] = "", ["ausgabe"] = "Hallo" }, [])); Assert.True(s.Changed); Assert.False(w.EwVertraut(d));
                d.Undo(); Assert.True(w.EwVertraut(d)); s.Apply("x", []); Assert.Equal("Fremd vorschau", d.Text("hilfe"));
            }
            else
            {
                MainWindow.ClaudeStatusOverride = () => Task.FromResult(new Trendo.Core.ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
                MainWindow.ClaudeRunOverride = async (_, dir, line, _) =>
                {
                    var f = Directory.GetFiles(dir, "*.tdoc").Single(); var o = JsonNode.Parse(File.ReadAllText(f))!.AsObject(); Assert.Equal("Fremd datei", (string?)o["data"]!["hilfe"]); o["data"]!["hilfe"] = "Zwei";
                    await Avalonia.Threading.Dispatcher.UIThread.InvokeAsync(() => { d.Undo(); Assert.True(w.EwVertraut(d)); }); File.WriteAllText(f, o.ToJsonString());
                    line(new JsonObject { ["type"] = "result", ["subtype"] = "success", ["is_error"] = false, ["result"] = "Fertig.", ["session_id"] = "s1", ["num_turns"] = 1 }.ToJsonString()); return 0;
                };
                async Task Lauf(Task t) { while (!t.IsCompleted || w.ClaudeLiveAnimating(KB)) { Settle(); await Task.Delay(20); } await t; }
                await Lauf(w.ClaudeCheck(true)); d.TakeOver(fremd, "x"); w.Show(KB); w.ClaudeDockToggle(MainWindow.KonsoleStudio); Settle(); await Lauf(w.ClaudeChatSend("Ändere die Hilfe")); Assert.Equal("Zwei", d.Text("hilfe"));
            }
            Assert.False(w.EwVertraut(d), "fremder Inhalt gilt als eigenes Projekt: " + weg);
        }
        finally { MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 Claude baut: Befehl anlegen, ändern, ausprobieren, testen, speichern, exportieren ohne Karte; alles rückgängig zu machen; Antworten ohne vollen Pfad; Dateien außerhalb des Übungsordners startet Claude nicht", Timeout = 600_000)]
    public async Task Claude()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, KB, "notizen"); var vorher = d.Data.ToJsonString(); var m = await PlatteE2E.Bridge(w, KB, Path.Combine(root, "c")); async Task<string> Ok(string t, JsonObject a) { var x = await T0825aHilfe.Ok(w, m, t, a); Assert.DoesNotContain(root, x, StringComparison.OrdinalIgnoreCase); return x; }
            await Ok("befehl", new() { ["name"] = "kb-befehl" }); Assert.Equal(5, B(d).Befehle.Count); await Ok("dokument_setzen", new() { ["pfad"] = "befehle/4/name", ["wert"] = "stand" }); await Ok("dokument_setzen", new() { ["pfad"] = "befehle/4/schritte/0/a", ["wert"] = "Alles ruhig." }); await Ok("dokument_setzen", new() { ["pfad"] = "aktivAufruf", ["wert"] = "stand" }); await Ok("befehl", new() { ["name"] = "kb-probe" }); w.Show(KB); Settle(); Assert.True(w.TryFind<TextBox>("kb-ausgabe")?.Text?.Trim() == "Alles ruhig.", w.ProgramMessage(KB) + B(d).AktivAufruf); await Ok("befehl", new() { ["name"] = "kb-merken" }); await Ok("befehl", new() { ["name"] = "kb-tests" }); Assert.Contains("Alle 5 Testfälle stimmen", w.ProgramMessage(KB));
            await Ok("speichern", []); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(d.Path!, d.Studio).Data.ToJsonString()); await Ok("exportieren", new() { ["format"] = "projekt-python", ["datei"] = "von-claude" }); var z = Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories)); Assert.Contains(T0825aHilfe.Inhalt(z), x => x.Name == "notizen/__main__.py" && Encoding.UTF8.GetString(x.Inhalt).Contains("Alles ruhig."));
            await Ok("dokument_setzen", new() { ["pfad"] = "aktivAufruf", ["wert"] = "liste -d ../../geheim.txt" }); var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "kb-echt" }, true); Assert.False(w.DdLaeuft(KB)); Assert.Contains("nur die Person", r.Text + w.ProgramMessage(KB)); r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "v", ["wert"] = 2 }, true); Assert.True(r.Failed);
            for (var k = 0; k < 20 && d.Data.ToJsonString() != vorher; k++) Assert.True(d.Undo(), "Rückgängig endet zu früh"); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825a STUDIO-CLI-01 KI „befehl.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Namen mit Umlaut, Großschreibung und Klammern ergeben denselben laufenden Befehl")]
    [InlineData("breite: zahl: Breite|hoehe: zahl: Höhe", "ergebnis = breite * hoehe", "{ergebnis} m²")] [InlineData("Breite: Zahl: Breite in m|Höhe: Zahl: Höhe in m", "Ergebnis = {Breite} × {Höhe}", "{Ergebnis} m²")] [InlineData("breite: zahl\nhöhe: zahl", "fläche = breite*höhe", "{fläche} m²")]
    public async Task Ki(string angaben, string rechnung, string ausgabe)
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            await KiLauf(w, KB, Plan("befehl.anlegen", new() { ["name"] = "Fläche", ["hilfe"] = "Berechnet eine Fläche.", ["angaben"] = angaben, ["rechnung"] = rechnung, ["ausgabe"] = ausgabe }), "Bau einen Befehl, der aus Breite und Höhe eine Fläche rechnet", _ => { }, d => { var b = B(d); Assert.Equal("flaeche", b.Befehle[^1].Name); Assert.Equal("6 m²\n", Konsolenbuch.Sofort(b, ["flaeche", "2", "3"], Path.GetTempPath()).Ausgabe); }, "notizen", false);
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-CLI-01 KI-Grenzen: nur ein neuer Befehl, Vorhandenes bleibt; doppelte Namen, unbekannte Werte und fehlende Ausgabe werden abgelehnt; die Vorschläge haben genug Wörter")]
    public void Ki_check()
    {
        var a = Konsolenbuch.Json(Konsolenbuch.Notizen()); JsonObject M(Action<KbBuch> f) { var b = Konsolenbuch.Lesen(a); f(b); return Konsolenbuch.Json(b); } static KbBefehl N() => new() { Eltern = "b0", Name = "neu-a" };
        Assert.Null(MainWindow.KbKiCheck(a, M(b => b.Befehle.Add(N())))); foreach (var f in new Action<KbBuch>[] { b => { b.Befehle.Add(N()); b.Befehle.Add(N()); }, b => b.Befehle[1].Name = "x", b => b.Befehle.RemoveAt(3), b => b.Faelle.Clear(), b => b.Version = "2.0.0" }) Assert.NotNull(MainWindow.KbKiCheck(a, M(f)));
        foreach (var x in new Dictionary<string, string>[] { new() { ["name"] = "liste", ["ausgabe"] = "x" }, new() { ["name"] = "gut" }, new() { ["name"] = "gut", ["ausgabe"] = "{weg}" }, new() { ["name"] = "gut", ["ausgabe"] = "x", ["rechnung"] = "a = system(1)" } }) Assert.Contains("Nichts übernommen", Assert.Throws<InvalidOperationException>(() => MainWindow.KbAusKi(Konsolenbuch.Notizen(), x)).Message);
        var (w, _, _) = Ui.Open(); try { T0825aHilfe.Vorschlaege(w, KB, "notizen"); } finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a (STUDIO-CLI-01) ECHT: lokale KI (Ollama) legt einen Befehl an (nur mit TRENDO_T0825A_ECHT)")]
    public Task Real_local_ki() => Echt(KB, "Kommandozeilen-Programme", "echtlauf-lokale-ki-konsole.md", "Bau einen Befehl, der aus Breite und Höhe eine Fläche rechnet", d => { var b = B(d); var x = b.Befehle[^1]; Assert.Equal(2, x.Teile.Count); var p = Konsolenbuch.Sofort(b, [x.Name, "2,5", "4"], Path.GetTempPath()); Assert.Equal(0, p.Exit); Assert.Contains("10", p.Ausgabe); return $"`{b.Name} {x.Name} 2,5 4` ergibt „{p.Ausgabe.Trim()}“"; }, "notizen", T0825aHilfe.Schalter, "T-0825a");
}
