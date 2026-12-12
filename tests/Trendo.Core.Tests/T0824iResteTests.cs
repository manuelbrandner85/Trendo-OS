using System.Diagnostics;
using System.Text.Json.Nodes;
using Trendo.Core.Haus;
using Trendo.Core.Technik.Mcu;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0824i: kleine Reste aus 0.9.140 – Gradtage, YAML, Zugangsdaten in Listen, Verknüpfungen beim Aufräumen, tone() und PWM.</summary>
public class T0824iResteTests
{
    [Fact(DisplayName = "T-0824i Gradtage: Ein vorhandenes Jahr wird nie still ersetzt; mit Liste kommt der neue Wert dorthin, gleiche Werte ändern nichts")]
    public void Gradtage()
    {
        HzBuch Neu() => new() { Gradtage = [new() { Jahr = 2022, Wert = 3000 }, new() { Jahr = 2023, Wert = 3200 }] }; const string csv = "Jahr;Gradtage\n2022;3100\n2023;3200\n2024;2900\n";
        var b = Neu(); var (n, h) = Heizung.GradtageLesen(b, csv); Assert.Equal(1, n); Assert.Equal([3000, 3200, 2900], b.Gradtage.Select(g => g.Wert)); Assert.Contains(h, x => x.StartsWith("2022") && x.Contains("nicht ersetzt")); Assert.Contains(h, x => x.StartsWith("2023") && x.Contains("demselben"));
        b = Neu(); var offen = new Dictionary<int, double>(); Heizung.GradtageLesen(b, csv, offen); Assert.Equal((2022, 3100.0), offen.Select(x => (x.Key, x.Value)).Single()); Assert.Equal(3000, b.Gradtage[0].Wert);
    }

    [Fact(DisplayName = "T-0824i YAML: Doppelte Schlüssel mit Tag werden je Ablauf oder für die ganze Datei verständlich gemeldet, die übrigen Abläufe kommen an")]
    public void Yaml_doppelt()
    {
        const string gut = "- alias: Gut\n  triggers: [{trigger: time, at: '07:00:00'}]\n  actions: [{action: light.turn_on, target: {entity_id: light.x}}]\n";
        var b = new HsBuch(); var (n, h) = HeimYaml.Lesen(b, "- alias: a\n  !!str alias: b\n" + gut); Assert.Equal(1, n); Assert.Contains("„Ablauf 1“ nicht übernommen: „alias“ steht doppelt", Assert.Single(h)); Assert.Equal("Gut", b.Ablaeufe.Single().Name);
        Assert.Contains("nicht eindeutig: „automation“ steht doppelt", Assert.Throws<InvalidDataException>(() => HeimYaml.Lesen(new HsBuch(), "automation: []\n!!str automation: []\n")).Message);
    }

    [Fact(DisplayName = "T-0824i YAML: 20.000 zufällig kaputte Dateien enden als Hinweis oder als lesbare Meldung, nie mit einer anderen Ausnahme")]
    public void Yaml_kaputt()
    {
        string[] w = ["- ", "alias: ", "a", "!!str ", "!<", "! ", "&a ", "*a", "? ", ": ", "{", "}", "[", "]", ",", "\n", "\n  ", "'", "\"", "|", "|9", ">-", "%YAML 1.2", "%TAG ! x", "---\n", "...\n", "#", "\t", "\\x", "\\UFFFFFFFF", "<<: ", "automation: ", "triggers: ", "actions: ", "at: ", "99999999999999999999", "\0", "﻿", "~"]; var r = new Random(824);
        for (var i = 0; i < 20_000; i++) { var y = string.Concat(Enumerable.Range(0, r.Next(1, 25)).Select(_ => w[r.Next(w.Length)])); try { HeimYaml.Lesen(new HsBuch(), y); } catch (InvalidDataException) { /* gewollt: lesbare Meldung */ } catch (Exception e) { Assert.Fail($"{e.GetType().Name} bei {JsonValue.Create(y).ToJsonString()}: {e.Message}"); } }
    }

    public static TheoryData<string> Listen => [.. new[]
    {
        """const char* netze[][2] = {{"MeinNetz", "geheim123"}, {"Nachbar9", "geheim456"}};""",
        """Eintrag netze[] = {{"MeinNetz", "geheim123"}};""",
        """struct Eintrag { const char* name; const char* passwort; int kanal = 1; }; Eintrag liste[] = {{"MeinNetz", "geheim123", 6}, {"MeinNetz", "geheim456"}};""",
        """typedef struct { char ssid[33]; char pass[64]; } E; const E x[2] PROGMEM = { {"MeinNetz", "geheim123"} };""",
        """struct { String ssid, pw; } x[] = {{"MeinNetz", "geheim123"}};""",
        """struct E { E(int a) {} std::pair<int, int> p; const char* ssid; const char* pass; }; E x = {{1, 2}, "MeinNetz", "geheim123"};""",
        """WlanZugang heim = {"MeinNetz", "geheim123"};""",
        """WlanZugang heim{"MeinNetz", "geheim123"};""",
        """std::vector<std::pair<String, String>> wlan = {{"MeinNetz", "geheim123"}};""",
        """std::array<Zugang, 1> netze = {{ {"MeinNetz", "geheim123"} }};""",
        """Zugang netze[] = {Zugang("MeinNetz", "geheim123"), Zugang{"MeinNetz", "geheim456"}};""",
        """struct E { const char* ssid; const char* pass; }; E x[] = {"MeinNetz", "geheim123", "MeinNetz", "geheim456"};""",
        """netze.push_back({"MeinNetz", "geheim123"});""",
        """// netze[] = {{"MeinNetz", "geheim123"}};""",
    }];

    [Theory(DisplayName = "T-0824i Zugangsdaten in Listen und Strukturen werden erkannt; der gesäuberte Text bleibt beim zweiten Lauf gleich")]
    [MemberData(nameof(Listen))]
    public void Listen_erkannt(string code) { var (s, n) = McuGeheim.Saeubern(code); Assert.True(n > 0, s); foreach (var g in new[] { "geheim", "MeinNetz", "Nachbar9" }) Assert.DoesNotContain(g, s); Assert.Equal((s, 0), McuGeheim.Saeubern(s)); }

    [Theory(DisplayName = "T-0824i Harmlose Listen bleiben, wie sie sind")]
    [InlineData("""const char* menue[][2] = {{"Start", "Los"}, {"Stopp", "Halt"}};""")]
    [InlineData("""const char* wifiStatusText[][2] = {{"verbunden", "ok"}, {"getrennt", "Fehler"}};""")]
    [InlineData("""struct Taste { const char* name; int pin; }; Taste tasten[] = {{"links", 2}, {"rechts", 3}};""")]
    [InlineData("""const char* netzNamen[] = {"Zuhause", "Garten"};""")]
    [InlineData("""struct Befehl { const char* token; int nr; }; Befehl l[] = {{"an", 1}, {"aus", 2}};""")]
    [InlineData("""int netzteil[] = {1, 2}; void wlan() { Serial.println("x"); }""")]
    public void Listen_harmlos(string code) => Assert.Equal((code, 0), McuGeheim.Saeubern(code));

    [Fact(DisplayName = "T-0824i Zugangsdaten: Lange und kaputte Listen bleiben schnell und brechen nicht ab")]
    public void Listen_grenzen()
    {
        // T-0826f: gemessene Rechenzeit, Grenze 60 s wie bisher × Lastfaktor (Volltest 6: 58,0 s unter Last, ruhig etwa 3 s)
        var u = Lastmessung.Measure(() => { foreach (var x in new[] { "netze={", "netze[]={{", "struct a{", "struct netz{wlan x[]={{\"a\",", "netze.push_back({", "wlan={(\"a\"," }) McuGeheim.Saeubern(string.Concat(Enumerable.Repeat(x, 400_000 / x.Length))); }, parallel: false); Lastmessung.Below("lange und kaputte Listen", u, 60_000);
        string[] w = ["struct ", "netze", "wlan ", "E ", "{", "}", "[", "]", "(", ")", "<", ">", "=", ",", ";", "\"a\"", "\"b", ":", ".", "ssid ", "typedef ", "push_back", "\n"]; var r = new Random(824);
        for (var i = 0; i < 20_000; i++) McuGeheim.Saeubern(string.Concat(Enumerable.Range(0, r.Next(1, 30)).Select(_ => w[r.Next(w.Length)])));
    }

    [Fact(DisplayName = "T-0824i Arbeitsordner: Beim Löschen verschwindet von einer Verknüpfung nur sie selbst, ihr Ziel mit arduino_secrets.h bleibt")]
    public void Verknuepfung_bleibt_heil()
    {
        using var t = TempDir.Create("trendo-ui-"); var ziel = Directory.CreateDirectory(Path.Combine(t.Path, "eigener-sketch")).FullName; var tief = Directory.CreateDirectory(Path.Combine(ziel, "src")).FullName; var datei = Path.Combine(ziel, McuGeheim.Datei); File.WriteAllText(datei, "meins"); File.WriteAllText(Path.Combine(tief, "a.txt"), "meins");
        var temp = Directory.CreateDirectory(Path.Combine(t.Path, "temp")).FullName; const string name = "trendo-mcu-0123456789ab"; var d = Directory.CreateDirectory(Path.Combine(temp, name)).FullName; var sk = Directory.CreateDirectory(Path.Combine(d, "x", "unter")).FullName; File.WriteAllText(Path.Combine(d, "x", McuGeheim.Datei), "weg");
        File.WriteAllText(Path.Combine(d, "trendo-arbeitsordner.json"), new JsonObject { ["kennung"] = "trendo-mcu-arbeitsordner", ["ordner"] = name, ["pid"] = Environment.ProcessId, ["start"] = 1 }.ToJsonString());
        foreach (var link in new[] { Path.Combine(d, "link"), Path.Combine(sk, "link") }) if (!Verknuepfen(link, ziel)) { Ueberspringen.Weil("Dieses System erlaubt hier keine Ordner-Verknüpfung."); return; }
        Assert.True(File.Exists(Path.Combine(d, "link", McuGeheim.Datei))); Assert.Equal(1, McuCli.AltesAufraeumen(temp)); Assert.False(Directory.Exists(d)); Assert.Equal("meins", File.ReadAllText(datei)); Assert.Equal("meins", File.ReadAllText(Path.Combine(tief, "a.txt")));
    }
    /// <summary>Unter Windows eine Junction (geht ohne Sonderrechte), sonst ein Symlink.</summary>
    static bool Verknuepfen(string link, string ziel)
    {
        if (!OperatingSystem.IsWindows()) { Directory.CreateSymbolicLink(link, ziel); return true; }
        using var p = Process.Start(new ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "mklink", "/J", link, ziel }, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true })!; p.WaitForExit(); return p.ExitCode == 0;
    }

    [Theory(DisplayName = "T-0824i tone(): Auf Uno und Nano warnt Trendo bei dimmbaren LEDs an D3 und D11 und wählt selbst andere Pins; mit Servo bleiben D5 und D6")]
    [InlineData("uno"), InlineData("nano")]
    public void Tone(string board)
    {
        var p = new McuProjekt { Board = board }; Mcu.Hinzu(p, "summer"); var led = Mcu.Hinzu(p, "led-dimmbar"); Assert.DoesNotContain(led.Pins["Signal"], new[] { "D3", "D11" }); Assert.Empty(Mcu.Pruefen(p));
        foreach (var pin in new[] { "D3", "D11" }) { led.Pins["Signal"] = pin; var b = Assert.Single(Mcu.Pruefen(p)); Assert.False(b.Fehler); Assert.Equal((pin, led.Id), (b.Pin, b.TeilId)); Assert.Contains("tone()", b.Text); Assert.Contains("D5, D6, D9 oder D10", b.Text); }
        Mcu.Hinzu(p, "servo"); Assert.Contains("Nimm D5 oder D6.", Assert.Single(Mcu.Pruefen(p)).Text); led.Pins["Signal"] = "D9"; Assert.Contains("Nimm D5 oder D6.", Assert.Single(Mcu.Pruefen(p)).Text);
        p.Teile.RemoveAll(x => x.Art is "servo" or "summer"); led.Pins["Signal"] = "D3"; p.Code = "void loop() { noTone(8); }"; Assert.Empty(Mcu.Pruefen(p)); p.Code = "void loop() { tone (8, 440); }"; Assert.Contains("tone()", Assert.Single(Mcu.Pruefen(p)).Text);
        Assert.Contains(McuBoards.Von(board).Quellen, q => q.ToString()!.Contains("tone()")); p.Board = "esp32"; Assert.DoesNotContain(Mcu.Pruefen(p), x => x.Text.Contains("tone()"));
    }
}
