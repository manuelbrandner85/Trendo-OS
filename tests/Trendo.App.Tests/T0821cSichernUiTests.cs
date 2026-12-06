using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821c „Daten sichern“: zwei Studios vom Klick bis zur echten Datei – Dateien synchronisieren (Ordner wählen, Vergleichen, Richtung je Zeile,
/// Plan, Ja, Papierkorb, Protokoll, Profile) und Sicherung &amp; Wiederherstellen (Auftrag, Jetzt sichern, Prüfen, Öffnen, Zurückspielen mit Ja, verschlüsselt,
/// Aufräumen). Kinderprofil darf ansehen und prüfen, aber nichts ändern. KI-Fachaktionen mit ersetzter KI; Echtlauf mit lokaler KI nur mit TRENDO_T0821C_ECHT=&lt;Belegordner&gt;.
/// Alle Dateien liegen in eigenen Ordnern %TEMP%\t0821c-ui-*, die jeder Test selbst löscht; der echte Papierkorb wird nie berührt (Ordner-Ersatz).</summary>
[Collection("Claude")]
public class T0821cSichern_Ui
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
    static async Task Until(Func<bool> ok, int ms = 20000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }
    static void Type(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<Button>("prog-undo").Focus(); Settle(); }

    static string Exported(MainWindow w, string key, string export)
    {
        Tap(w, "prog-export-" + export);
        var msg = w.ProgramMessage(key);
        Assert.StartsWith("Exportiert: ", msg);
        var f = msg["Exportiert: ".Length..].Trim();
        Assert.True(File.Exists(f), f);
        return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000, bool real = false)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        bool Planned() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.plan" or "assist.hinweis" or "assist.rechte" && a.Detail.StartsWith(key));
        bool Done() => NoPlan() || Planned() && w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen" or "fragen";
        for (var i = 0; i < ms / 20 && !Done(); i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Done(), $"nach {ms / 1000} s noch Phase „{w.AssistLast?.Phase}“ – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)}");
        if (real && NoPlan()) return "ohne-plan";
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    /// <summary>Eigener Datenordner %TEMP%\t0821c-ui-…, wird im finally gelöscht.</summary>
    static string Daten() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821c-ui-" + Guid.NewGuid().ToString("N")[..10])).FullName;
    static void Weg(string dir) { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    static void Datei(string f, string inhalt, DateTime utc) { Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, inhalt); File.SetLastWriteTimeUtc(f, utc); }

    static (MainWindow W, string Root) Kind()
    {
        var kroot = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(kroot);
        new UserSettings { Child = true, Name = "Kind" }.Save(kroot);
        var core = new TrendoCore(kroot, new InMemorySecretStore(), new FakeLauncher(), offline: false);
        var k = new MainWindow(core, new AppOptions(kroot, null, 0, false, Isolated: true), new Probe("browser"));
        k.ProgramBand = true; // T-0822/T-0821i: wie Ui.Open – die Klick-Helfer treffen echte Knöpfe der Knopfleiste; Standard „aus“ prüft T0822Menueleiste_Ui
        k.Show(); Settle();
        Assert.Equal(Principal.ChildProfile.Name, k.CurrentPrincipal.Name);
        return (k, kroot);
    }

    static readonly DateTime Alt = new(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc), Neu = new(2026, 12, 5, 16, 30, 0, DateTimeKind.Utc);

    // ======================= Dateien synchronisieren =======================

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-FILESYNC-01 Abgleich (UI): erster Schritt wählt links, „Ordner …“ rechts (Umlaute, Pfad über 260 Zeichen) → Vergleichen ändert nichts → Richtung per Klick und Rechtsklick → Plan → „Ja, synchronisieren“ → kopiert, Altes im Papierkorb, Protokoll, CSV und Profil als echte Dateien")]
    public async Task Abgleich_click_to_files()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten();
        var korb = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.PapierkorbOverride = korb;
        try
        {
            var l = Path.Combine(dir, "Arbeit Ä"); var r = Path.Combine(dir, "USB-Stick Ö");
            Datei(Path.Combine(l, "gleich.txt"), "gleich", Alt); Datei(Path.Combine(r, "gleich.txt"), "gleich", Alt);
            Datei(Path.Combine(l, "Angebot Müller.txt"), "links neu", Neu); Datei(Path.Combine(r, "Angebot Müller.txt"), "rechts alt", Alt);
            Datei(Path.Combine(l, "neu links.txt"), "neu", Neu);
            Datei(Path.Combine(r, "nur rechts.txt"), "nur rechts", Neu);
            Datei(Path.Combine(r, "weg rechts.txt"), "soll weg", Alt);
            var tief = Path.Combine(l, string.Join("\\", Enumerable.Range(1, 6).Select(i => $"Unterordner Nummer {i} mit einem recht langen Namen")), "Datei mit langem Namen.txt");
            Assert.True(tief.Length > 260, "Pfad soll länger als 260 Zeichen sein: " + tief.Length);
            Datei(tief, "tief", Neu);
            var vorher = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToDictionary(f => f, File.ReadAllText);

            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.AbgleichKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.AbgleichKey)!;
            var wahl = new Queue<string>([l, r]); MainWindow.OrdnerWahlOverride = _ => wahl.Dequeue();
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.FsAktiv(w.ProgramActive(MainWindow.AbgleichKey)!)?.Links == l);
            w.Show(MainWindow.AbgleichKey); Settle(); Tap(w, "fs-rechts-wahl");
            Assert.Equal(r, MainWindow.FsAktiv(d)!.Rechts);
            Assert.Equal(r, w.Find<TextBox>("fs-rechts").Text);

            BueroAusbau_Ui.Cmd(w, "prog-cmd-fs-vergleichen");
            await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is not null, what: "Vergleich fertig");
            Settle();
            var plan = w.FsPlan(d)!;
            AbgleichZeile Z(string rel) => plan.Zeilen.Single(z => z.Pfad.EndsWith(rel, StringComparison.Ordinal));
            Assert.Equal((AbgleichKategorie.Gleich, AbgleichAktion.Nichts), (Z("gleich.txt").Kategorie, Z("gleich.txt").Aktion));
            Assert.Equal((AbgleichKategorie.LinksNeuer, AbgleichAktion.NachRechts), (Z("Angebot Müller.txt").Kategorie, Z("Angebot Müller.txt").Aktion));
            Assert.Equal(AbgleichAktion.NachRechts, Z("neu links.txt").Aktion);
            Assert.Equal(AbgleichAktion.NachRechts, Z("Datei mit langem Namen.txt").Aktion);
            Assert.Equal((AbgleichKategorie.NurRechts, AbgleichAktion.LoeschenRechts), (Z("nur rechts.txt").Kategorie, Z("nur rechts.txt").Aktion)); // Spiegeln
            // Vergleichen hat nichts angefasst
            foreach (var (f, t) in vorher) Assert.Equal(t, File.ReadAllText(f));
            Assert.Empty(korb.Weggeworfen);
            Assert.NotNull(w.Find<Grid>("fs-tabelle"));
            Assert.NotNull(w.Find<Avalonia.Controls.Primitives.ToggleButton>("fs-zeige-nurlinks"));

            // Richtung per Klick ändern: „nur rechts.txt“ nicht löschen, sondern nach links holen
            Button Knopf(string rel) => w.GetLogicalDescendants().OfType<Button>().Single(b => b.Name is { } n && n.StartsWith("fs-z-") && !n.Contains("-w") && (AutomationProperties.GetName(b) ?? "").StartsWith(Z(rel).Pfad + ":"));
            for (var i = 0; i < 4 && Z("nur rechts.txt").Aktion != AbgleichAktion.NachLinks; i++) { var k = Knopf("nur rechts.txt"); k.BringIntoView(); Settle(); RealClick(w, k); Settle(); }
            Assert.Equal(AbgleichAktion.NachLinks, Z("nur rechts.txt").Aktion);
            // und per Rechtsklick: „weg rechts.txt“ bleibt (nichts tun)
            var kn = Knopf("weg rechts.txt"); var wahlen = Abgleich.Wahl(Z("weg rechts.txt")).ToList();
            BueroAusbau_Ui.Menu(w, kn.Name!, kn.Name!.Replace("fs-z-", "fs-z-") + "-w" + wahlen.IndexOf(AbgleichAktion.Nichts));
            Assert.Equal(AbgleichAktion.Nichts, Z("weg rechts.txt").Aktion);

            // Plan → Ja
            BueroAusbau_Ui.Cmd(w, "prog-cmd-fs-sync");
            Assert.NotNull(w.Find<Border>("fs-frage"));
            Assert.Contains("Angebot Müller.txt", w.Find<TextBlock>("fs-plan-liste").Text);
            foreach (var (f, t) in vorher) Assert.Equal(t, File.ReadAllText(f)); // der Plan allein ändert nichts
            Tap(w, "fs-run-yes");
            await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is null, what: "Abgleich fertig");
            Settle();
            Assert.Equal("links neu", File.ReadAllText(Path.Combine(r, "Angebot Müller.txt")));
            Assert.Equal("neu", File.ReadAllText(Path.Combine(r, "neu links.txt")));
            Assert.Equal("nur rechts", File.ReadAllText(Path.Combine(l, "nur rechts.txt")));
            Assert.Equal("tief", File.ReadAllText(Path.Combine(r, Path.GetRelativePath(l, tief))));
            Assert.True(File.Exists(Path.Combine(r, "weg rechts.txt")));
            Assert.Contains("kopiert", w.Find<TextBlock>("fs-letztes").Text); // das Ergebnis steht sichtbar auf der Seite
            Assert.Equal(new DateTime(Neu.Ticks, DateTimeKind.Utc), File.GetLastWriteTimeUtc(Path.Combine(r, "neu links.txt")));
            var alt = Assert.Single(korb.Weggeworfen); Assert.EndsWith("Angebot Müller.txt", alt); // überschriebene Fassung liegt im Papierkorb
            Assert.Equal("rechts alt", File.ReadAllText(Directory.EnumerateFiles(korb.Ordner, "*Angebot Müller*", SearchOption.AllDirectories).Single()));
            var b = MainWindow.FsBuch(d);
            var e = Assert.Single(b.Protokoll); Assert.Equal((4, 0), (e.Kopiert, e.Fehler));
            Assert.NotEqual("", b.Paare.Single().LetzterLauf);
            Assert.Contains(w.Core.Audit.ReadAll(), a => a.Action == "abgleich.lauf");

            // erneut vergleichen: nur noch „weg rechts.txt“ ist anders
            BueroAusbau_Ui.Cmd(w, "prog-cmd-fs-vergleichen");
            await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is not null);
            Assert.Equal(["weg rechts.txt"], w.FsPlan(d)!.Arbeit.Select(z => z.Pfad).ToArray());

            // Dateien raus: Vorschau-CSV, Protokoll-CSV, Profile (JSON) – und das Profil wieder einlesen
            var csv = File.ReadAllText(Exported(w, MainWindow.AbgleichKey, "vorschau"), Encoding.UTF8);
            Assert.Contains("weg rechts.txt", csv);
            var prot = File.ReadAllText(Exported(w, MainWindow.AbgleichKey, "protokoll"), Encoding.UTF8);
            Assert.Contains(b.Paare.Single().Name, prot);
            var json = Exported(w, MainWindow.AbgleichKey, "profile");
            Assert.Equal("trendo-abgleich", JsonNode.Parse(File.ReadAllText(json))!["format"]!.GetValue<string>());
            var vorEin = d.History.Count;
            w.FsProfileAus(d, json);
            Assert.Equal(2, MainWindow.FsBuch(d).Paare.Count); Assert.Equal(vorEin + 1, d.History.Count);
            Assert.Equal(l, MainWindow.FsBuch(d).Paare[1].Links);
        }
        finally { MainWindow.PapierkorbOverride = null; MainWindow.OrdnerWahlOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-FILESYNC-01 Abgleich Rechte: Kinderprofil darf vergleichen und den Plan sehen, „Ja, synchronisieren“ ist gesperrt; der Aufruf wird vom Rechte-Kern abgelehnt (rbac.denied), keine Datei ändert sich")]
    public async Task Abgleich_kind_darf_nicht()
    {
        var dir = Daten(); var korb = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.PapierkorbOverride = korb;
        using var frei = ChildWrite.TestScope(dir); // Testordner wie ein freigegebener Ordner (Dokumente …)
        var (k, kroot) = Kind();
        try
        {
            var l = Path.Combine(dir, "L"); var r = Path.Combine(dir, "R");
            Datei(Path.Combine(l, "a.txt"), "neu", Neu); Datei(Path.Combine(r, "b.txt"), "soll bleiben", Alt);
            var d = k.ProgramNew(MainWindow.AbgleichKey, "leer"); k.Show(MainWindow.AbgleichKey); Settle();
            k.FsSetzeOrdner(d, true, l); k.FsSetzeOrdner(d, false, r);
            k.FsVergleichen(d); await Until(() => k.FsLauf is { IsCompleted: true } && k.FsPlan(d) is not null);
            k.FsFragen(d); k.Show(MainWindow.AbgleichKey); Settle();
            var ja = k.Find<Button>("fs-run-yes");
            Assert.False(ja.IsEffectivelyEnabled);
            var ex = Assert.Throws<UnauthorizedAccessException>(() => k.FsJa(d));
            Assert.Equal(Abgleich.NurErwachsene, ex.Message);
            Assert.False(File.Exists(Path.Combine(r, "a.txt"))); Assert.True(File.Exists(Path.Combine(r, "b.txt"))); Assert.Empty(korb.Weggeworfen);
            Assert.Contains(k.Core.Audit.ReadAll(), a => a.Action == "rbac.denied");
        }
        finally { MainWindow.PapierkorbOverride = null; k.Close(); Weg(dir); Weg(kroot); }
    }

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-FILESYNC-01 Abgleich KI: „filter.vorschlagen“ – Vorschau ändert nichts, „Ja, behalten“ ergänzt nur Ausschlussmuster (EIN Rückgängig-Schritt); Laufwerkspfad und Ordner-Änderung werden abgelehnt (KI ersetzt)")]
    public async Task Abgleich_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var reply = ""; var ki = new FixedKi(_ => reply);
        try
        {
            w.KiBackendsOverride = () => [ki];
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.AbgleichKey); Settle(); Tap(w, "prog-tpl-beispiel");
            var d = w.ProgramActive(MainWindow.AbgleichKey)!; var before = d.Data.ToJsonString(); var history = d.History.Count;
            reply = Plan("filter.vorschlagen", new JsonObject { ["muster"] = "*" });
            Assert.Equal("fehler", await Ask(w, MainWindow.AbgleichKey, "Schließ alles aus."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("filter.vorschlagen", new JsonObject { ["muster"] = "C:\\Windows\\*" });
            Assert.Contains(await Ask(w, MainWindow.AbgleichKey, "Schließ den Windows-Ordner aus."), new[] { "fehler", "fragen" }); // Pfad: die Kette fragt nach oder lehnt ab – nie übernommen
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("dokument.setzen", new JsonObject { ["pfad"] = "paare/0/rechts", ["wert"] = "D:\\Fremd" });
            Assert.Equal("fehler", await Ask(w, MainWindow.AbgleichKey, "Stell das Ziel auf D:\\Fremd."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("filter.vorschlagen", new JsonObject { ["muster"] = "*.log, node_modules\\, *.bak", ["grund"] = "Protokolle und Bau-Ordner sind groß und entstehen neu." });
            Assert.Equal("vorschau", await Ask(w, MainWindow.AbgleichKey, "Schlag Filter vor: Protokolle, Sicherungskopien und node_modules sollen nicht mit."));
            Assert.Contains("filter.vorschlagen", ki.Systems[^1]);
            Assert.Equal(before, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var p = MainWindow.FsAktiv(d)!;
            Assert.Contains("*.log", p.Ausschliessen); Assert.Contains("node_modules\\", p.Ausschliessen); Assert.Contains("*.bak", p.Ausschliessen);
            Assert.Equal(history + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(before, w.ProgramActive(MainWindow.AbgleichKey)!.Data.ToJsonString());
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    // ======================= Sicherung & Wiederherstellen =======================

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-BACKUP-01 Sicherung (UI): Ordner und Ziel wählen → „Jetzt sichern“ legt ZIP mit Inhaltsliste an (Explorer-lesbar) → Prüfen → Öffnen → Datei wählen → Plan (vorhandene bleiben) → „ersetzen“ → Ja → Inhalt zurück, heutige Fassung im Papierkorb → Aufräumen mit Ja → Inhaltsliste als CSV")]
    public async Task Sicherung_click_to_files()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten();
        var korb = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.PapierkorbOverride = korb;
        try
        {
            var q = Path.Combine(dir, "Dokumente Ü"); var z = Path.Combine(dir, "USB-Platte");
            Datei(Path.Combine(q, "Steuer", "Belege Übersicht.txt"), "Belege 2025", Alt); Datei(Path.Combine(q, "Lebenslauf.txt"), "Lebenslauf alt", Alt);
            Directory.CreateDirectory(z);
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SicherungKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.SicherungKey)!;
            var wahl = new Queue<string>([q, z]); MainWindow.OrdnerWahlOverride = _ => wahl.Dequeue();
            Tap(w, "prog-first-step");
            await Until(() => MainWindow.SbAktiv(w.ProgramActive(MainWindow.SicherungKey)!)?.Quellen.Count == 1);
            w.Show(MainWindow.SicherungKey); Settle(); Tap(w, "sb-ziel-wahl");
            Assert.Equal(z, MainWindow.SbAktiv(d)!.Ziel);
            Assert.Equal(q, w.Find<TextBlock>("sb-quelle-0").Text);

            BueroAusbau_Ui.Cmd(w, MainWindow.SbJetztKnopf);
            await Until(() => w.SbLauf is { IsCompleted: true }, 60000, "Sicherung fertig");
            Settle();
            var a = MainWindow.SbAktiv(d)!;
            var st = Assert.Single(Sicherung.Staende(a));
            Assert.Equal(StandArt.Zip, st.Art);
            Assert.Contains("Gesichert: 2 Dateien", w.Find<TextBlock>("sb-letztes").Text); // das Ergebnis steht sichtbar auf der Seite
            using (var zip = ZipFile.OpenRead(st.Pfad)) // mit der Standardbibliothek lesbar wie im Explorer
            {
                Assert.NotNull(zip.GetEntry("manifest.json"));
                Assert.Equal(2, zip.Entries.Count(x => x.FullName.StartsWith("daten/", StringComparison.Ordinal)));
            }
            Assert.Equal("Sichern", Assert.Single(MainWindow.SbBuch(d).Protokoll).Was);
            Assert.NotEqual("", MainWindow.SbAktiv(d)!.LetzterLauf);

            Tap(w, "sb-stand-pruefen-0");
            await Until(() => w.SbLauf is { IsCompleted: true } && w.SbBericht(st) is not null);
            Settle();
            Assert.True(w.SbBericht(st)!.Gut); Assert.StartsWith("Geprüft: alle 2", w.Find<TextBlock>("sb-stand-bericht-0").Text);

            Tap(w, "sb-stand-oeffnen-0");
            await Until(() => w.SbLauf is { IsCompleted: true } && w.SbInhalt is not null);
            Settle();
            Assert.Equal(2, w.SbInhalt!.Dateien.Count);
            // heute geändert – soll zurück auf den gesicherten Stand
            File.WriteAllText(Path.Combine(q, "Lebenslauf.txt"), "heute kaputt");
            var cb = w.GetLogicalDescendants().OfType<CheckBox>().Single(c => c.Name is { } n && n.StartsWith("sb-datei-") && (AutomationProperties.GetName(c) ?? "").EndsWith("Lebenslauf.txt"));
            cb.BringIntoView(); Settle(); RealClick(w, cb); Settle();
            Tap(w, "sb-rueck-wahl");
            await Until(() => w.SbLauf is { IsCompleted: true } && w.SbRueckPlan is not null);
            Settle();
            var plan = w.SbRueckPlan!; var zeile = Assert.Single(plan.Zeilen);
            Assert.True(zeile.Vorhanden); Assert.Equal(RueckAktion.Ueberspringen, zeile.Aktion); // nie ohne Rückfrage überschreiben
            Assert.Equal("heute kaputt", File.ReadAllText(Path.Combine(q, "Lebenslauf.txt")));
            var ers = w.Find<CheckBox>("sb-rueck-ersetzen"); ers.BringIntoView(); Settle(); RealClick(w, ers); Settle();
            Assert.Equal(RueckAktion.Ersetzen, zeile.Aktion);
            Tap(w, "sb-rueck-yes");
            await Until(() => w.SbLauf is { IsCompleted: true } && w.SbRueckPlan is null && MainWindow.SbBuch(d).Protokoll.Count >= 3);
            Assert.Equal("Lebenslauf alt", File.ReadAllText(Path.Combine(q, "Lebenslauf.txt")));
            Assert.Equal("heute kaputt", File.ReadAllText(Directory.EnumerateFiles(korb.Ordner, "*Lebenslauf*", SearchOption.AllDirectories).Single()));
            Assert.Contains(w.Core.Audit.ReadAll(), x => x.Action == "sicherung.zurueck");

            var csv = File.ReadAllText(Exported(w, MainWindow.SicherungKey, "inhalt"), Encoding.UTF8);
            Assert.Contains("Belege Übersicht.txt", csv);

            // zweiter Stand, Regel „nur den letzten behalten“ → Aufräumen zeigt den alten, Ja legt ihn in den Papierkorb
            w.SbFeld(d, "letzte", "1"); w.SbFeld(d, "tage", "0"); w.SbFeld(d, "monate", "0");
            await Task.Delay(1100); // Stand-Namen haben Sekunden
            w.SbSichern(d); await Until(() => w.SbLauf is { IsCompleted: true } && Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == 2, 60000);
            BueroAusbau_Ui.Cmd(w, "prog-cmd-sb-aufraeumen");
            Assert.NotNull(w.Find<Border>("sb-weg-frage"));
            Assert.Equal(2, Sicherung.Staende(MainWindow.SbAktiv(d)!).Count); // der Plan allein ändert nichts
            Tap(w, "sb-weg-yes");
            var rest = Assert.Single(Sicherung.Staende(MainWindow.SbAktiv(d)!));
            Assert.NotEqual(st.Pfad, rest.Pfad);
            Assert.Contains(korb.Weggeworfen, x => x == st.Pfad);
        }
        finally { MainWindow.PapierkorbOverride = null; MainWindow.OrdnerWahlOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-BACKUP-01 Sicherung verschlüsselt (UI): Passwortfeld, Stand „.zip.tsich“ ohne Klartext, falsches Passwort → klare Meldung, richtiges → Prüfen bestanden; das Passwort steht nirgends im Dokument")]
    public async Task Sicherung_verschluesselt()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.TresorWiederholungenOverride = 1000;
        try
        {
            var q = Path.Combine(dir, "Fotos"); var z = Path.Combine(dir, "Ziel");
            Datei(Path.Combine(q, "Urlaub.txt"), "GEHEIMER-INHALT-4711", Alt); Directory.CreateDirectory(z);
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SicherungKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.SicherungKey)!;
            w.SbQuelleDazu(d, q); w.SbSetzeZiel(d, z); w.Show(MainWindow.SicherungKey); Settle();
            var v = w.Find<CheckBox>("sb-verschl"); v.BringIntoView(); Settle(); RealClick(w, v); Settle();
            Assert.True(MainWindow.SbAktiv(d)!.Verschluesselt);
            const string pw = "Pferd-Batterie-Heftklammer 9";
            Type(w, "sb-pw", pw);
            Type(w, "sb-pw2", pw); // T-0821k W4: verschlüsselt wird erst, wenn die Wiederholung passt
            BueroAusbau_Ui.Cmd(w, MainWindow.SbJetztKnopf);
            await Until(() => w.SbLauf is { IsCompleted: true }, 60000);
            var st = Assert.Single(Sicherung.Staende(MainWindow.SbAktiv(d)!));
            Assert.Equal(StandArt.Tresor, st.Art); Assert.EndsWith(".zip.tsich", st.Pfad);
            Assert.DoesNotContain("GEHEIMER-INHALT-4711", Encoding.Latin1.GetString(File.ReadAllBytes(st.Pfad)));
            Assert.DoesNotContain(pw, d.Data.ToJsonString());
            Assert.DoesNotContain(pw, File.ReadAllText(w.Core.Audit.FilePath));

            w.SbPasswort("falsches Passwort 123");
            w.SbPruefen(d, st); await Until(() => w.SbLauf is { IsCompleted: true });
            Assert.Contains(Tresor.FalschOderVeraendert, w.ProgramMessage(MainWindow.SicherungKey));
            Assert.Null(w.SbBericht(st));
            w.SbPasswort(pw);
            w.SbPruefen(d, st); await Until(() => w.SbLauf is { IsCompleted: true } && w.SbBericht(st) is not null);
            Assert.True(w.SbBericht(st)!.Gut);
        }
        finally { MainWindow.PapierkorbOverride = null; MainWindow.TresorWiederholungenOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-BACKUP-01 Sicherung Rechte: Kinderprofil darf Stände prüfen und öffnen; „Jetzt sichern“ und „Ja, zurückspielen“ lehnt der Rechte-Kern ab (rbac.denied), kein Stand entsteht, keine Datei ändert sich")]
    public async Task Sicherung_kind_darf_nicht()
    {
        var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb"));
        using var frei = ChildWrite.TestScope(dir); // Testordner wie ein freigegebener Ordner (Dokumente …)
        var (k, kroot) = Kind();
        try
        {
            var q = Path.Combine(dir, "Q"); var z = Path.Combine(dir, "Z");
            Datei(Path.Combine(q, "a.txt"), "gesichert", Alt); Directory.CreateDirectory(z);
            var d = k.ProgramNew(MainWindow.SicherungKey, "leer"); k.ProgramSetLevel(UserLevel.Profi); k.Show(MainWindow.SicherungKey); Settle();
            k.SbQuelleDazu(d, q); k.SbSetzeZiel(d, z);
            BueroAusbau_Ui.Cmd(k, MainWindow.SbJetztKnopf);
            Assert.Contains(Sicherung.NurErwachsene, k.ProgramMessage(MainWindow.SicherungKey));
            Assert.Empty(Sicherung.Staende(MainWindow.SbAktiv(d)!));
            Assert.Contains(k.Core.Audit.ReadAll(), a => a.Action == "rbac.denied");
            // ein Erwachsener hat gesichert – das Kind darf prüfen und ansehen
            Sicherung.Sichern(Principal.LocalOwner, MainWindow.SbAktiv(d)!, null, DateTimeOffset.UtcNow, null);
            var st = Assert.Single(Sicherung.Staende(MainWindow.SbAktiv(d)!));
            k.SbPruefen(d, st); await Until(() => k.SbLauf is { IsCompleted: true } && k.SbBericht(st) is not null);
            Assert.True(k.SbBericht(st)!.Gut);
            k.SbOeffnen(d, st); await Until(() => k.SbLauf is { IsCompleted: true } && k.SbInhalt is not null);
            File.WriteAllText(Path.Combine(q, "a.txt"), "heute");
            k.SbPlanen(d, true, null); await Until(() => k.SbLauf is { IsCompleted: true } && k.SbRueckPlan is not null);
            k.SbErsetzen(true); k.Show(MainWindow.SicherungKey); Settle();
            Assert.False(k.Find<Button>("sb-rueck-yes").IsEffectivelyEnabled);
            Assert.Throws<UnauthorizedAccessException>(() => k.SbRueckJa(d));
            Assert.Equal("heute", File.ReadAllText(Path.Combine(q, "a.txt")));
        }
        finally { MainWindow.PapierkorbOverride = null; k.Close(); Weg(dir); Weg(kroot); }
    }

    [AvaloniaFact(DisplayName = "T-0821c Lehre Kinderprofil: nur freigegebene Ordner – fremder Ordner für links/rechts, Quelle, Ziel oder Stand wird abgelehnt (rbac.denied); ein Paar, dessen Ordner nicht (mehr) freigegeben ist, wird nicht verglichen")]
    public async Task Kind_nur_freigegebene_ordner()
    {
        var dir = Daten(); var (k, kroot) = Kind();
        try
        {
            var l = Path.Combine(dir, "L"); var r = Path.Combine(dir, "R");
            Datei(Path.Combine(l, "a.txt"), "neu", Neu); Directory.CreateDirectory(r);
            var fs = k.ProgramNew(MainWindow.AbgleichKey, "leer");
            var vorher = k.Core.Audit.ReadAll().Count(a => a.Action == "rbac.denied");
            Assert.Equal(Rbac.NurErwachseneOrt, Assert.Throws<UnauthorizedAccessException>(() => k.FsSetzeOrdner(fs, true, l)).Message);
            var ds = k.ProgramNew(MainWindow.SicherungKey, "leer");
            Assert.Throws<UnauthorizedAccessException>(() => k.SbQuelleDazu(ds, l));
            Assert.Throws<UnauthorizedAccessException>(() => k.SbSetzeZiel(ds, r));
            Assert.Throws<UnauthorizedAccessException>(() => k.SbStandAus(ds, Path.Combine(r, "stand-20261206-120000Z.zip")));
            Assert.Equal(vorher + 4, k.Core.Audit.ReadAll().Count(a => a.Action == "rbac.denied"));
            Assert.Null(MainWindow.SbAktiv(ds)?.Ziel is { Length: > 0 } ? "Ziel gesetzt" : null);
            // freigegeben: geht; Freigabe weg: Vergleichen wird abgelehnt
            using (ChildWrite.TestScope(dir)) { k.FsSetzeOrdner(fs, true, l); k.FsSetzeOrdner(fs, false, r); }
            Assert.Throws<UnauthorizedAccessException>(() => k.FsVergleichen(fs));
            Assert.Null(k.FsPlan(fs));
            Assert.False(File.Exists(Path.Combine(r, "a.txt")));
            await Task.CompletedTask;
        }
        finally { k.Close(); Weg(dir); Weg(kroot); }
    }

    [AvaloniaFact(DisplayName = "T-0821c STUDIO-BACKUP-01 Sicherung KI: „auftrag.anlegen“ – Vorschau ändert nichts, „Ja, behalten“ legt einen Auftrag ohne Ziel an (Quellen nur bekannte Ordner, EIN Rückgängig-Schritt); fremder Pfad und Änderung bestehender Aufträge werden abgelehnt (KI ersetzt)")]
    public async Task Sicherung_ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var dir = Daten();
        var reply = ""; var ki = new FixedKi(_ => reply);
        var vorher = Sicherung.BekannterOrdner;
        var bilder = Directory.CreateDirectory(Path.Combine(dir, "Bilder")).FullName;
        Sicherung.BekannterOrdner = n => n.Trim().Equals("bilder", StringComparison.OrdinalIgnoreCase) ? bilder : null;
        try
        {
            w.KiBackendsOverride = () => [ki];
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SicherungKey); Settle(); Tap(w, "prog-tpl-beispiel");
            var d = w.ProgramActive(MainWindow.SicherungKey)!; var before = d.Data.ToJsonString(); var history = d.History.Count;
            reply = Plan("auftrag.anlegen", new JsonObject { ["name"] = "System", ["quellen"] = "Programme" });
            Assert.Equal("fehler", await Ask(w, MainWindow.SicherungKey, "Nimm bitte die Programme mit."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("auftrag.anlegen", new JsonObject { ["name"] = "System", ["quellen"] = "C:\\Windows" });
            Assert.Contains(await Ask(w, MainWindow.SicherungKey, "Nimm bitte den Windows-Ordner mit."), new[] { "fehler", "fragen" });
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("dokument.setzen", new JsonObject { ["pfad"] = "auftraege/0/name", ["wert"] = "Umbenannt" });
            Assert.Equal("fehler", await Ask(w, MainWindow.SicherungKey, "Nenn den ersten Eintrag um in Umbenannt."));
            Assert.Equal(before, d.Data.ToJsonString());
            reply = Plan("auftrag.anlegen", new JsonObject { ["name"] = "Fotos monatlich", ["quellen"] = "Bilder", ["format"] = "zip", ["behalten"] = "12", ["erinnern"] = "30" });
            var phase = await Ask(w, MainWindow.SicherungKey, "Meine Fotos bitte einmal im Monat, zwölf Stände.");
            Assert.True(phase == "vorschau", $"{phase}: {w.AssistLast?.Message} | Schritte: {string.Join(" → ", w.AssistLast?.Steps ?? [])} | KI: {w.AssistLastKiAnswer} | {string.Join(" | ", w.AssistLog)}");
            Assert.Contains("auftrag.anlegen", ki.Systems[^1]);
            Assert.Equal(before, d.Data.ToJsonString());
            Tap(w, "assist-apply");
            await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message);
            var neu = MainWindow.SbBuch(d).Auftraege.Single(x => x.Name == "Fotos monatlich");
            Assert.Equal([bilder], neu.Quellen); Assert.Equal(("", 12, 30, false), (neu.Ziel, neu.BehaltenLetzte, neu.ErinnernTage, neu.Verschluesselt));
            Assert.Equal(history + 1, d.History.Count);
            Tap(w, "assist-undo");
            Assert.Equal(before, w.ProgramActive(MainWindow.SicherungKey)!.Data.ToJsonString());
        }
        finally { Sicherung.BekannterOrdner = vorher; MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); Weg(dir); }
    }

    // ======================= Claude: jede Plattenaktion fragt vorher (E2E über die echte Brücke) =======================

    /// <summary>T-0821c (Lehre Paket a): Claude drückt einen Plattenknopf, die Person sagt auf der Karte sogar „Ja“ – der Knopf lehnt trotzdem ab, weil ein KI-Schritt läuft
    /// (<c>_kiActing &gt; 0</c>). Auf der Platte bleibt alles byte-gleich, im Protokoll steht „ki.denied“, die Meldung sagt, dass das nur die Person selbst macht.</summary>
    /// <summary>T-0821i: Knopf eines „nur für die Person“-Befehls – Claude klickt, die Brücke lehnt sofort ab: keine Karte, nichts auf der Platte, Protokoll „claude.nur-person“.</summary>
    static async Task NurPersonAbgelehnt(MainWindow w, TrendoMcp m, string ziel, params string[] wurzeln)
    {
        var vorher = PlatteE2E.Snap(wurzeln); var audits = w.Core.Audit.ReadAll().Count;
        var a = await PlatteE2E.Klick(w, m, ziel, ja: true);
        Assert.True(a.Failed, $"{ziel}: lief über Claude – {a.Text}");
        Assert.Contains("startet nur die Person selbst", a.Text);
        Assert.Equal("", a.Karte);
        for (var i = 0; i < 20; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.Equal(vorher, PlatteE2E.Snap(wurzeln));
        Assert.Contains(w.Core.Audit.ReadAll().Skip(audits), x => x.Action == "claude.nur-person");
    }

    static async Task KiJaAbgelehnt(MainWindow w, TrendoMcp m, string key, string ziel, string wirkung, params string[] wurzeln)
    {
        var vorher = PlatteE2E.Snap(wurzeln); var audits = w.Core.Audit.ReadAll().Count;
        var a = await PlatteE2E.Klick(w, m, ziel, ja: true);
        Assert.True(a.Karte.Contains(wirkung, StringComparison.Ordinal), $"{ziel}: Karte nennt „{wirkung}“ nicht: {a.Karte}");
        for (var i = 0; i < 20; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.Equal(vorher, PlatteE2E.Snap(wurzeln));
        Assert.Contains(w.Core.Audit.ReadAll().Skip(audits), x => x.Action == "ki.denied");
        Assert.Contains(MainWindow.NurPersonSelbst, w.ProgramMessage(key) + "\n" + a.Text);
    }

    [AvaloniaFact(DisplayName = "T-0821c E2E Claude Abgleich: „Ja, synchronisieren“ (fs-run-yes) – Karte nennt Wirkung und Ordnerpaar; Nein: beide Ordner byte-gleich; auch nach Ja auf der Karte lehnt der Knopf während des KI-Schritts ab (ki.denied); die Person selbst führt genau den Plan aus")]
    public async Task Abgleich_platte()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; var dir = Daten();
        MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb"));
        try
        {
            var l = Path.Combine(dir, "Links"); var r = Path.Combine(dir, "Rechts");
            Datei(Path.Combine(l, "Angebot.txt"), "neu", Neu); Datei(Path.Combine(r, "Alt.txt"), "weg", Alt);
            var d = w.ProgramNew(MainWindow.AbgleichKey, "leer"); w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r);
            w.FsVergleichen(d); await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is not null);
            w.FsFragen(d);
            var m = await PlatteE2E.Bridge(w, MainWindow.AbgleichKey, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "fs-run-yes", "zwei Ordner nach dem gezeigten Plan abgleichen", l, r);
            Assert.Contains(MainWindow.FsAktiv(d)!.Name, nein.Karte);
            w.FsFragen(d); w.Show(MainWindow.AbgleichKey); Settle();
            await KiJaAbgelehnt(w, m, MainWindow.AbgleichKey, "fs-run-yes", "zwei Ordner nach dem gezeigten Plan abgleichen", l, r);
            Tap(w, "fs-run-yes"); // die Person selbst
            await Until(() => w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is null);
            Assert.Equal("neu", File.ReadAllText(Path.Combine(r, "Angebot.txt"))); Assert.False(File.Exists(Path.Combine(r, "Alt.txt")));
        }
        finally { PlatteE2E.End(); MainWindow.PapierkorbOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821c E2E Claude Sicherung: „Jetzt sichern“, „Ja, zurückspielen“ und „Ja, aufräumen“ – jede Karte nennt die Wirkung; Nein: Ziel und Quelle byte-gleich; auch nach Ja lehnt jeder Knopf während des KI-Schritts ab (ki.denied); die Person selbst löst genau diese Wirkung aus")]
    public async Task Sicherung_platte()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; var dir = Daten();
        MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb"));
        try
        {
            var q = Path.Combine(dir, "Quelle"); var z = Path.Combine(dir, "Ziel");
            Datei(Path.Combine(q, "Brief.txt"), "gesichert", Alt); Directory.CreateDirectory(z);
            var d = w.ProgramNew(MainWindow.SicherungKey, "leer"); w.ProgramSetLevel(UserLevel.Profi);
            w.SbQuelleDazu(d, q); w.SbSetzeZiel(d, z); w.SbFeld(d, "letzte", "1"); w.SbFeld(d, "tage", "0"); w.SbFeld(d, "monate", "0");
            var m = await PlatteE2E.Bridge(w, MainWindow.SicherungKey, Path.Combine(root, "bruecke"));
            // Jetzt sichern
            // T-0821i (Sicherheitsprüfung Befund 1): „Jetzt sichern“ ist „nur für die Person“ (NurPerson) – auch als Knopf lehnt die Brücke vor jeder Karte ab
            await NurPersonAbgelehnt(w, m, "prog-cmd-sb-jetzt", q, z);
            w.SbSichern(d); // die Person selbst
            await Until(() => w.SbLauf is { IsCompleted: true } && Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == 1, 60000);
            // Zurückspielen
            var st = Sicherung.Staende(MainWindow.SbAktiv(d)!)[0];
            w.SbOeffnen(d, st); await Until(() => w.SbLauf is { IsCompleted: true } && w.SbInhalt is not null);
            File.WriteAllText(Path.Combine(q, "Brief.txt"), "heute");
            w.SbPlanen(d, true, null); await Until(() => w.SbLauf is { IsCompleted: true } && w.SbRueckPlan is not null);
            w.SbErsetzen(true); w.Show(MainWindow.SicherungKey); Settle();
            var nein = await PlatteE2E.Nein(w, m, "sb-rueck-yes", "Dateien aus einem Sicherungsstand zurückspielen", q, z);
            Assert.Contains(st.Name, nein.Karte);
            await KiJaAbgelehnt(w, m, MainWindow.SicherungKey, "sb-rueck-yes", "Dateien aus einem Sicherungsstand zurückspielen", q, z);
            Tap(w, "sb-rueck-yes"); // die Person selbst
            await Until(() => w.SbLauf is { IsCompleted: true } && w.SbRueckPlan is null && File.ReadAllText(Path.Combine(q, "Brief.txt")) == "gesichert");
            // Aufräumen: zweiter Stand, dann bleibt nur der neueste
            await Task.Delay(1100);
            w.SbSichern(d); await Until(() => w.SbLauf is { IsCompleted: true } && Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == 2, 60000);
            w.SbAufraeumenFragen(d); w.Show(MainWindow.SicherungKey); Settle();
            await PlatteE2E.Nein(w, m, "sb-weg-yes", "alte Sicherungsstände entfernen", q, z);
            await KiJaAbgelehnt(w, m, MainWindow.SicherungKey, "sb-weg-yes", "alte Sicherungsstände entfernen", q, z);
            Tap(w, "sb-weg-yes"); // die Person selbst
            Assert.Single(Sicherung.Staende(MainWindow.SbAktiv(d)!));
        }
        finally { PlatteE2E.End(); MainWindow.PapierkorbOverride = null; w.Close(); Weg(dir); }
    }

    // ======================= Echtlauf mit lokaler KI =======================

    static string? Beleg() => Environment.GetEnvironmentVariable("TRENDO_T0821C_ECHT") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;

    [AvaloniaFact(DisplayName = "T-0821c (STUDIO-FILESYNC-01, STUDIO-BACKUP-01) ECHT: lokale KI (Ollama) – Filter vorschlagen und Sicherungsauftrag anlegen in den offenen Dokumenten (nur mit TRENDO_T0821C_ECHT)")]
    public async Task Real_local_ki()
    {
        if (Beleg() is not { } beleg) { Assert.Skip("Echtlauf nur mit TRENDO_T0821C_ECHT=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        var log = new StringBuilder(); void L(string s) => log.AppendLine(s);
        var seen = 0;
        void KiAudit() { var all = w.Core.Audit.ReadAll(); foreach (var a in all.Skip(seen).Where(a => a.Action.StartsWith("ki.", StringComparison.Ordinal) || a.Action.StartsWith("assist.", StringComparison.Ordinal))) L($"  - Protokoll: {a.Action} {a.Detail}"); seen = all.Count; }
        var ergebnis = new List<string>();
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()];
            Ui.UseRealModels(w);
            w.Intel.LocalFirstAnswerTimeout = TimeSpan.FromMinutes(8);
            _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            var choice = w.KiModelChoice;
            L("# T-0821c ECHT: lokale KI schreibt in die offenen Dokumente der zwei Studios"); L("");
            L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · KI: Ollama 127.0.0.1:11434 · Modell: {choice.Model} ({choice.Reason})");
            L("Bedienung über die Oberfläche (Vorlage, Auftragszeile „Los“, „Ja, behalten“, „Rückgängig“), Fenster headless. Claude nicht beteiligt. Es wird nichts abgeglichen und nichts gesichert – die KI ändert nur das Dokument."); L("");
            w.Width = 1600; w.Height = 1600; w.ProgramSetLevel(UserLevel.Profi);

            async Task<bool> Lauf(string key, string tpl, string prompt, Func<ProgramDocument, string> check)
            {
                for (var versuch = 1; versuch <= 2; versuch++)
                {
                    L($"## {key} – Versuch {versuch}");
                    var r = await Versuch(key, tpl, prompt, check);
                    if (r is { } done) return done;
                }
                return false;
            }

            async Task<bool?> Versuch(string key, string tpl, string prompt, Func<ProgramDocument, string> check)
            {
                w.Show(key); Settle(); Tap(w, tpl);
                var d = w.ProgramActive(key)!; w.Show(key); Settle();
                var before = d.Data.ToJsonString(); var history = d.History.Count;
                seen = w.Core.Audit.ReadAll().Count;
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var phase = await Ask(w, key, prompt, 900_000, real: true); sw.Stop();
                L($"- Auftrag: {prompt}");
                L($"- Phase nach {sw.Elapsed.TotalSeconds:F0} s: {phase} – {w.AssistLast?.Message}");
                L($"- Plan: {(phase == "ohne-plan" ? "–" : string.Join(" → ", w.AssistLast?.Steps ?? []))}");
                L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); KiAudit();
                Assert.Equal(before, d.Data.ToJsonString()); // Vorschau ändert nichts
                if (phase != "vorschau")
                {
                    L("- Ergebnis: KEINE Vorschau – die KI hat keinen gültigen Plan geliefert."); L("");
                    if (phase is "fragen" or "fehler") { Tap(w, "assist-close"); Settle(); } // offene Rückfrage schließen, sonst fehlen im zweiten Versuch die Vorlagen
                    return null;
                }
                Tap(w, "assist-apply");
                await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
                L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} {w.AssistLast.Value.Message}");
                var ok = w.AssistLast.Value.Phase == "fertig";
                if (ok) { L($"- Im Dokument: {check(d)}"); L($"- Rückgängig-Liste: {history} → {d.History.Count}"); ok = d.History.Count == history + 1; }
                Tap(w, "assist-undo");
                L($"- Rückgängig: Dokument wie vorher = {before == w.ProgramActive(key)!.Data.ToJsonString()}");
                L($"- Ergebnis: {(ok ? "bestanden" : "NICHT bestanden")}"); L("");
                return ok;
            }

            ergebnis.Add("Abgleich: " + await Lauf(MainWindow.AbgleichKey, "prog-tpl-beispiel",
                "Schlag Ausschlussmuster für das Ordnerpaar vor: Protokolldateien (.log), Sicherungskopien (.bak) und der Ordner node_modules sollen nicht abgeglichen werden.",
                d => { var p = MainWindow.FsAktiv(d)!; return $"„{p.Name}“ · Ausschließen: {string.Join(", ", p.Ausschliessen)}"; }));
            ergebnis.Add("Sicherung: " + await Lauf(MainWindow.SicherungKey, "prog-tpl-beispiel",
                "Leg einen Sicherungsauftrag „Fotos monatlich“ für meine Bilder an: als ZIP, 12 Stände behalten, erinnere mich alle 30 Tage.",
                d => { var b = MainWindow.SbBuch(d); var a = b.Auftraege.Last(); return $"{b.Auftraege.Count} Aufträge · neu: „{a.Name}“ · Quellen {string.Join(", ", a.Quellen.Select(Path.GetFileName))} · Ziel „{a.Ziel}“ · {a.Format} · behalten {a.BehaltenLetzte} · erinnern {a.ErinnernTage} Tage"; }));
            L("## Zusammenfassung"); foreach (var e in ergebnis) L("- " + e);
        }
        catch (Exception e) { L(""); L("FEHLER: " + e.Message); throw; }
        finally
        {
            File.WriteAllText(Path.Combine(beleg, "echtlauf-lokale-ki.md"), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false));
            MainWindow.AssistStepDelayMs = 140;
            w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close();
        }
        Assert.All(ergebnis, e => Assert.EndsWith("True", e));
    }
}
