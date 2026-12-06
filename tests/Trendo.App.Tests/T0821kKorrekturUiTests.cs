using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821k Korrekturrunde Etappe System – Oberfläche: geschwärzte KI-Sicht je Programm (W3), „Passwort wiederholen“ beim verschlüsselten Sichern (W4),
/// „1 Stunde ignorieren“ automatisch nur bei FAT (K4). Alle Dateien in eigenen Ordnern %TEMP%\t0821k-ui-*, die der Test löscht; Papierkorb ist ein Ersatz.</summary>
[Collection("Claude")]
public class T0821kKorrektur_Ui
{
    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) => Task.FromResult(reply(messages[^1].Content));
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 20000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }
    static void Type(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<Button>("prog-undo").Focus(); Settle(); }
    static string Daten() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821k-ui-" + Guid.NewGuid().ToString("N")[..10])).FullName;
    static void Weg(string dir) { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        w.Find<TextBox>("auftrag-prompt").Text = prompt;
        Tap(w, "auftrag-pruefen");
        bool Planned() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.plan" or "assist.hinweis" or "assist.rechte" && a.Detail.StartsWith(key));
        bool Done() => NoPlan() || Planned() && w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen" or "fragen";
        for (var i = 0; i < ms / 20 && !Done(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Done(), $"nach {ms / 1000} s noch Phase „{w.AssistLast?.Phase}“ – {w.AssistLast?.Message}");
        Assert.False(NoPlan(), $"kein Plan aus der KI-Antwort: {w.AssistLastKiAnswer}");
        return w.AssistLast!.Value.Phase;
    }

    static string Profil => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');

    static void KeinBenutzer(string key, string json)
    {
        var user = Path.GetFileName(Profil);
        Assert.False(json.Contains(Profil.Replace("\\", "\\\\"), StringComparison.OrdinalIgnoreCase) || json.Contains(Profil, StringComparison.OrdinalIgnoreCase), key + ": KI-Sicht enthält den Benutzerordner");
        if (user.Length > 2) Assert.False(System.Text.RegularExpressions.Regex.IsMatch(json, $@"(?<![\w]){System.Text.RegularExpressions.Regex.Escape(user)}(?![\w])", System.Text.RegularExpressions.RegexOptions.IgnoreCase), key + ": KI-Sicht enthält den Benutzernamen");
    }

    [AvaloniaFact(DisplayName = "T-0821k W3: Speicher, Fernzugriff, Abgleich und Datensicherung – die KI-Sicht enthält keinen echten Benutzerordner (auch nicht über die Claude-Brücke); die Seiten sind sensibel wie Autostart und Protokolle")]
    public void W3_ki_sicht_je_programm()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var doc = Path.Combine(Profil, "Documents", "Steuer 2026");
            var faelle = new (string Key, JsonObject Daten)[]
            {
                (MainWindow.SpeicherKey, Speicher.Json(new SpeicherBuch { Ordner = Profil, Gross = [new SpeicherDatei { Pfad = Path.Combine(doc, "Scan.pdf"), Bytes = 5 }],
                    Doppelt = [new DoppelGruppe { Bytes = 3, Dateien = [Path.Combine(doc, "a.txt"), Path.Combine(doc, "b.txt")] }] })),
                (MainWindow.FernKey, Fernzugriff.Json(new FzBuch { Profile = [new FzProfil { Id = "a", Name = "NAS", Art = "ssh", Host = "nas.familie-beispiel.example", Port = 22, Benutzer = "erika.beispiel", Schluessel = Path.Combine(Profil, ".ssh", "id_ed25519") }] })),
                (MainWindow.AbgleichKey, Abgleich.Json(new AbgleichBuch { Paare = [new AbgleichPaar { Id = "p", Name = "Dokumente", Links = doc, Rechts = @"E:\Sicherung" }], Aktiv = "p" })),
                (MainWindow.SicherungKey, Sicherung.Json(new SicherBuch { Auftraege = [new SicherAuftrag { Id = "s", Name = "Fotos", Quellen = [Path.Combine(Profil, "Pictures")], Ziel = @"F:\Backup" }], Aktiv = "s" })),
            };
            foreach (var (key, daten) in faelle)
            {
                var spec = MainWindow.Programs[key];
                var d = w.ProgramNew(key, "leer");
                d.Edit("T-0821k Testdaten", x => { foreach (var (k, v) in daten) x[k] = v?.DeepClone(); });
                Assert.Contains(Profil.Replace("\\", "\\\\"), d.Data.ToJsonString(), StringComparison.OrdinalIgnoreCase); // Vorbedingung: Rohdaten enthalten den Ordner
                var sicht = (spec.KiView?.Invoke(d.Data.DeepClone().AsObject()) ?? d.Data).ToJsonString();
                KeinBenutzer(key, sicht);
                Assert.True(spec.KiNurSicht, key + ": Claude bekäme über Export/Speichern die Rohdaten");
                Assert.Contains(key, MainWindow.ClaudeSensitivePages);
                if (key == MainWindow.FernKey) { Assert.DoesNotContain("nas.familie-beispiel.example", sicht); Assert.DoesNotContain("erika.beispiel", sicht); }
                w.ProgramClose(key, 0);
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k W3: Speicher-KI nennt den geschwärzten Pfad aus ihrer Sicht – Trendo merkt die echte Datei vor (Vorschau → Ja, behalten), verschoben wird nichts")]
    public async Task W3_speicher_ki_geschwaerzter_pfad()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var dir = Daten();
        string antwort = "";
        try
        {
            var gross = Path.Combine(dir, "Installationsdatei alt.exe"); File.WriteAllBytes(gross, new byte[2 * 1024 * 1024]);
            w.KiBackendsOverride = () => [new FixedKi(_ => antwort)];
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert);
            var d = w.ProgramNew(MainWindow.SpeicherKey, "leer"); w.Show(MainWindow.SpeicherKey); Settle();
            w.DcEinstellung(d, "gross", "1"); await w.DcEinlesen(d, dir); Settle();
            Assert.Contains(MainWindow.DcBuch(d).Gross, x => x.Pfad == gross);
            var sicht = MainWindow.Programs[MainWindow.SpeicherKey].KiView!(d.Data.DeepClone().AsObject()).ToJsonString();
            var ki = KiSchwaerzen.Text(gross);
            Assert.NotEqual(gross, ki); // der Testordner liegt im Benutzerordner – die KI sieht ihn geschwärzt
            Assert.Contains(System.Text.Json.JsonSerializer.Serialize(ki)[1..^1], sicht);
            antwort = Plan("aufraeumen.vorschlagen", new JsonObject { ["pfade"] = ki, ["grund"] = "alte Installationsdatei" });
            Assert.Equal("vorschau", await Ask(w, MainWindow.SpeicherKey, "Schlag mir bitte vor, welche Dateien ich hier aufräumen kann."));
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler");
            Assert.Equal("fertig", w.AssistLast!.Value.Phase);
            Assert.Equal(gross, Assert.Single(MainWindow.DcBuch(d).Plan).Pfad);
            Assert.True(File.Exists(gross));
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821k W4: Datensicherung verschlüsselt erst, wenn „Passwort wiederholen“ übereinstimmt – sonst verständliche Meldung und kein Stand")]
    public async Task W4_passwort_wiederholen()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb")); MainWindow.TresorWiederholungenOverride = 1000;
        try
        {
            var q = Path.Combine(dir, "Fotos"); var z = Path.Combine(dir, "Ziel");
            Directory.CreateDirectory(q); File.WriteAllText(Path.Combine(q, "Urlaub.txt"), "Inhalt"); Directory.CreateDirectory(z);
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            w.Show(MainWindow.SicherungKey); Settle(); Tap(w, "prog-tpl-leer");
            var d = w.ProgramActive(MainWindow.SicherungKey)!;
            w.SbQuelleDazu(d, q); w.SbSetzeZiel(d, z); w.Show(MainWindow.SicherungKey); Settle();
            var v = w.Find<CheckBox>("sb-verschl"); v.BringIntoView(); Settle(); RealClick(w, v); Settle();
            Assert.True(MainWindow.SbAktiv(d)!.Verschluesselt);
            var wdh = w.Find<TextBox>("sb-pw2");
            Assert.Equal('•', wdh.PasswordChar);
            Assert.Equal("Passwort wiederholen", Avalonia.Automation.AutomationProperties.GetName(wdh));
            Type(w, "sb-pw", "Pferd-Batterie-Heftklammer 9");
            Type(w, "sb-pw2", "Pferd-Batterie-Heftklammer 8");
            BueroAusbau_Ui.Cmd(w, MainWindow.SbJetztKnopf); Settle();
            Assert.Contains("stimmen nicht überein", w.ProgramMessage(MainWindow.SicherungKey));
            Assert.Empty(Sicherung.Staende(MainWindow.SbAktiv(d)!));
            Type(w, "sb-pw2", "Pferd-Batterie-Heftklammer 9");
            BueroAusbau_Ui.Cmd(w, MainWindow.SbJetztKnopf);
            await Until(() => w.SbLauf is { IsCompleted: true } && Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == 1, 60000, w.ProgramMessage(MainWindow.SicherungKey));
            Assert.Equal(StandArt.Tresor, Sicherung.Staende(MainWindow.SbAktiv(d)!)[0].Art);
            Assert.DoesNotContain("Heftklammer", d.Data.ToJsonString());
        }
        finally { MainWindow.PapierkorbOverride = null; MainWindow.TresorWiederholungenOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821k W2: Abgleich – ein Ordner links ist nicht lesbar: kein Löschvorschlag rechts, sichtbarer Hinweis „nicht lesbar – übersprungen“, Ausführen lässt rechts alles stehen")]
    public async Task W2_nicht_lesbar_hinweis()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb"));
        try
        {
            var l = Directory.CreateDirectory(Path.Combine(dir, "Links")).FullName; var r = Directory.CreateDirectory(Path.Combine(dir, "Rechts")).FullName;
            Directory.CreateDirectory(Path.Combine(l, "Belege")); File.WriteAllText(Path.Combine(l, "Belege", "Rechnung.pdf"), "x");
            Directory.CreateDirectory(Path.Combine(r, "Belege")); File.WriteAllText(Path.Combine(r, "Belege", "Rechnung.pdf"), "x"); File.WriteAllText(Path.Combine(r, "Belege", "Quittung.pdf"), "y");
            File.WriteAllText(Path.Combine(l, "Neu.txt"), "neu");
            // Simulierter Lesefehler: „Belege“ links liefert nichts und gilt als nicht lesbar (wie „Zugriff verweigert“)
            MainWindow.AbgleichLeserOverride = (wurzel, f, h, ct) =>
            {
                var e = Abgleich.EinlesenMitFehlern(wurzel, f, h, ct);
                if (!string.Equals(wurzel, l, StringComparison.OrdinalIgnoreCase)) return e;
                foreach (var k in e.Dateien.Keys.Where(k => k.StartsWith("Belege\\", StringComparison.OrdinalIgnoreCase)).ToList()) e.Dateien.Remove(k);
                e.Unlesbar.Add("Belege"); h.Add($"Ordner nicht lesbar, übersprungen: {Path.Combine(wurzel, "Belege")} (Zugriff verweigert – Test)");
                return e;
            };
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert);
            var d = w.ProgramNew(MainWindow.AbgleichKey, "leer"); w.Show(MainWindow.AbgleichKey); Settle();
            MainWindow.LaufwerksFormatOverride = _ => "NTFS";
            w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r); w.Show(MainWindow.AbgleichKey); Settle();
            Assert.Equal(AbgleichArt.Spiegeln, MainWindow.FsAktiv(d)!.Art);
            w.FsVergleichen(d);
            await Until(() => w.FsPlan(d) is not null, what: w.ProgramMessage(MainWindow.AbgleichKey));
            var plan = w.FsPlan(d)!;
            Assert.DoesNotContain(plan.Zeilen, z => z.Pfad.StartsWith("Belege", StringComparison.OrdinalIgnoreCase) && z.Aktion is AbgleichAktion.LoeschenRechts or AbgleichAktion.OrdnerWegRechts);
            Assert.Contains(plan.Hinweise, h => h.Contains("nicht lesbar", StringComparison.Ordinal) && h.Contains("übersprungen", StringComparison.Ordinal));
            w.Show(MainWindow.AbgleichKey); Settle();
            Assert.Contains("nicht lesbar", w.Find<TextBlock>("fs-hinweise").Text);

        }
        finally { MainWindow.AbgleichLeserOverride = null; MainWindow.LaufwerksFormatOverride = null; MainWindow.PapierkorbOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K4: Abgleich – „1 Stunde ignorieren“ bleibt beim Ordnerwählen aus (NTFS) und geht nur an, wenn eine Seite FAT/exFAT ist")]
    public void K4_stunde_automatisch()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten();
        try
        {
            var l = Directory.CreateDirectory(Path.Combine(dir, "L")).FullName; var r = Directory.CreateDirectory(Path.Combine(dir, "R")).FullName;
            var d = w.ProgramNew(MainWindow.AbgleichKey, "leer"); w.Show(MainWindow.AbgleichKey); Settle();
            MainWindow.LaufwerksFormatOverride = _ => "NTFS";
            w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r);
            Assert.False(MainWindow.FsAktiv(d)!.StundeIgnorieren);
            MainWindow.LaufwerksFormatOverride = x => x.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? "FAT32" : "NTFS";
            w.FsSetzeOrdner(d, false, r);
            Assert.True(MainWindow.FsAktiv(d)!.StundeIgnorieren);
            Assert.Contains("FAT", w.ProgramMessage(MainWindow.AbgleichKey));
        }
        finally { MainWindow.LaufwerksFormatOverride = null; w.Close(); Weg(dir); }
    }
}
