using System.Text.Json.Nodes;
using Trendo.Core.Technik.Mcu;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0823k Mikrocontroller: Servo und PWM (11), Servo beim Pico (12), erkannte Zugangsdaten (16), Arbeitsordner und arduino_secrets.h (28), Monitor-Ausgabe (29).</summary>
public class T0823kMcuTests(ITestOutputHelper log)
{
    // ---------------- Servo ----------------

    [Theory]
    [InlineData("uno"), InlineData("nano")]
    public void Servo_nimmt_pwm_an_d9_und_d10(string board)
    {
        var p = new McuProjekt { Board = board }; Mcu.Hinzu(p, "servo"); var led = Mcu.Hinzu(p, "led-dimmbar");
        Assert.True((McuBoards.Von(board).Pin(p.Teile[0].Pins["Signal"])!.Kann & PinKann.Pwm) == 0, "Servo belegt unnötig einen PWM-Pin"); Assert.Empty(Mcu.Pruefen(p));
        foreach (var pin in new[] { "D9", "D10" }) { led.Pins["Signal"] = pin; var b = Assert.Single(Mcu.Pruefen(p)); Assert.False(b.Fehler); Assert.Equal((pin, led.Id), (b.Pin, b.TeilId)); Assert.Contains("D3, D5, D6 oder D11", b.Text); }
        p.Teile[0].Pins["Signal"] = "D2"; led.Pins["Signal"] = "D11"; Assert.Empty(Mcu.Pruefen(p)); led.Pins["Signal"] = "D9"; p.Teile.RemoveAt(0); Assert.Empty(Mcu.Pruefen(p));
    }

    [Fact]
    public void Servo_dimmbare_leds_weichen_d9_und_d10_aus()
    {
        var p = new McuProjekt(); Mcu.Hinzu(p, "servo"); for (var i = 0; i < 4; i++) Mcu.Hinzu(p, "led-dimmbar");
        Assert.Equal(["D3", "D5", "D6", "D11"], p.Teile.Skip(1).Select(t => t.Pins["Signal"])); Assert.Empty(Mcu.Pruefen(p));
        Mcu.Hinzu(p, "led-dimmbar"); Assert.Contains("schaltet PWM", Assert.Single(Mcu.Pruefen(p)).Text); // nichts anderes mehr frei: D9 mit Hinweis
    }

    [Fact]
    public void Servo_am_pico_nennt_die_bibliothek() { var p = new McuProjekt { Board = "pico" }; Mcu.Hinzu(p, "servo"); Assert.Equal(["Servo"], Mcu.Noetig(p)); Assert.Contains("Pico", Mcu.BibliothekListe.Single(b => b.Name == "Servo").Wozu); }

    // ---------------- Zugangsdaten ----------------

    [Theory]
    [InlineData("WiFi.begin(ssid, \"geheim123\");")]
    [InlineData("WiFi.begin(ssid, \"geheim123\", 6, bssid, true);")]
    [InlineData("WiFi.begin(\n  ssid,   // Name\n  \"geheim123\"\n);")]
    [InlineData("WiFi.begin(\"MeinNetz\", WPA2_AUTH_PEAP, \"nutzer9\", \"nutzer9\", \"geheim123\");")]
    [InlineData("WiFi.softAP(name, \"geheim123\");")]
    [InlineData("wm.autoConnect(\"MeinNetz\", \"geheim123\");")]
    [InlineData("Blynk.begin(auth, \"MeinNetz\", \"geheim123\");")]
    [InlineData("String pw = \"geheim123\";")]
    [InlineData("const char* wifiPw = \"geheim123\";")]
    [InlineData("#define WIFI_PW \"geheim123\"")]
    [InlineData("#define WIFI_PASS F(\"geheim123\")")]
    [InlineData("char kennwort[] = \"geheim123\";")]
    [InlineData("const char* wlanKey = \"geheim123\";")]
    [InlineData("String schlüssel = \"geheim123\";")]
    [InlineData("strcpy(pass, \"geheim123\");")]
    [InlineData("strcpy_P(cfg.pass, PSTR(\"geheim123\"));")]
    [InlineData("strlcpy(conf.password, \"geheim123\", sizeof(conf.password));")]
    [InlineData("if (strcmp(pass, \"geheim123\") == 0) auf();")]
    [InlineData("if (pass == \"geheim123\") auf();")]
    [InlineData("if (\"geheim123\" == eingabePasswort) auf();")]
    [InlineData("if (server.arg(\"pass\") == \"geheim123\") auf();")]
    [InlineData("if (passwort.equals(\"geheim123\")) auf();")]
    [InlineData("const char* pass = R\"(geheim123)\";")]
    [InlineData("const char* pass = R\"x(geheim\n123)x\";")]
    [InlineData("const char pass[] PROGMEM = \"geheim123\";")]
    [InlineData("const char pass[] PROGMEM = {\"geheim123\"};")]
    [InlineData("const char* pass = \"geheim\" \"123\";")]
    [InlineData("const char *a = \"x\", *pass = \"geheim123\";")]
    [InlineData("String pass = test ? \"geheim123\" : \"geheim123\";")]
    [InlineData("doc[\"pass\"] = \"geheim123\";")]
    [InlineData("client.setCredentials(user, \"geheim123\");")]
    [InlineData("client.setCredentials(\"nutzer9\", \"geheim123\");")]
    [InlineData("client.connect(id, user, \"geheim123\");")]
    [InlineData("client.connect(id, \"nutzer9\", \"geheim123\", \"t/w\", 0, true, \"aus\");")]
    [InlineData("ArduinoOTA.setPassword(\"geheim123\");")]
    [InlineData("http.addHeader(\"Authorization\", \"Bearer geheim123\");")]
    [InlineData("String s = \"{\\\"pass\\\":\\\"geheim123\\\"}\";")]
    [InlineData("String s = prefs.getString(\"pass\", \"geheim123\");")]
    [InlineData("struct N { N() : kanal(1), pass(\"geheim123\") {} };")]
    [InlineData("// WiFi.begin(\"MeinNetz\", \"geheim123\");")]
    [InlineData("/* Zugang\n * Passwort: geheim123\n */")]
    [InlineData("// Passwort: \"geheim123\"")]
    [InlineData("String url = \"https://api.telegram.org/bot1234567890:AAbbCCddEEffGGhhIIjjKKllMMnnOOppQQr/x\";")]
    [InlineData("WiFi.begin(ssid, \"geheim123")]
    public void Zugangsdaten_erkannt(string code)
    {
        var (s, n) = McuGeheim.Saeubern(code); Assert.True(n > 0, s); foreach (var g in new[] { "geheim", "123)", "nutzer9", "MeinNetz", "AAbb" }) Assert.DoesNotContain(g, s); Assert.Equal((s, 0), McuGeheim.Saeubern(s));
    }

    [Theory]
    [InlineData("if (tokenPruefen(\"abc\")) auf();")]
    [InlineData("tokenPruefen(\"abc\");")]
    [InlineData("return tokenPruefen(\"abc\");")]
    [InlineData("printPassword(\"falsch\");")]
    [InlineData("// Passwort: siehe Zettel")]
    [InlineData("// Token: wird unten gesetzt")]
    [InlineData("if (token == \"AN\") an();")]
    [InlineData("String pass = server.arg(\"pass\");")]
    [InlineData("String token = \"Bearer \" + wert;")]
    [InlineData("client.connect(\"esp\", \"haus/status\", 0, true, \"offline\");")]
    [InlineData("wifiClient.connect(\"example.org\", 80);")]
    [InlineData("const char* passend = \"ja\"; const char* kompass = \"Nord\"; int pwmPin = 3;")]
    [InlineData("char c = '\"'; Serial.print(\"Passwort = \");")]
    [InlineData("snprintf(pass, 20, \"%s\", x);")]
    [InlineData("if (pass == \"\") return;")]
    [InlineData("#include \"token.h\"\n#error \"password \"")]
    [InlineData("String s = \"{\\\"token\\\":\\\"%s\\\"}\";")]
    [InlineData("long x = 1'000'000; // 5 'x")]
    public void Harmloser_code_bleibt(string code) => Assert.Equal((code, 0), McuGeheim.Saeubern(code));

    [Fact]
    public void Eigene_define_zeile_ueberschreibt_die_werte_nicht()
    {
        var (s, _) = McuGeheim.Saeubern("#define SECRET_PASS \"geheim123\"\nvoid setup() { WiFi.begin(SECRET_SSID, SECRET_PASS); }\n");
        Assert.StartsWith("#include \"arduino_secrets.h\"", s); Assert.DoesNotContain("#define SECRET_PASS", s); Assert.Contains("WiFi.begin(SECRET_SSID, SECRET_PASS)", s);
    }

    [Fact]
    public void Erkennung_bleibt_schnell_und_stuerzt_nie_ab()
    {
        // T-0826f: gemessene Rechenzeit (einfädig) – Grenze 30 s wie bisher, unter Fremdlast × Lastfaktor (Lastmessung, höchstens × 4).
        // Volltest 6: 32,6 s bei voller Maschine, ruhig etwa 24 s; ein Rückfall in exponentielles Suchen bliebe weit darüber und rot.
        var m = Lastmessung.Measure(() => { foreach (var x in new[] { "(", "[", "WiFi.begin(", "pass=", "pass[", "\"", "//", "/*", "a://", "R\"(", "'", "\\", "pass(", "&key=", "#define pass ", "x == ", "pass\"a\"", "token ", "(pass)", "\"pass\":" }) McuGeheim.Saeubern(string.Concat(Enumerable.Repeat(x, 400_000 / x.Length))); }, parallel: false);
        Lastmessung.Below(log, "20 Grenzfälle à 400 000 Zeichen", m, 30_000);
        var r = new Random(823); string[] w = ["pass", "ssid", " ", "\n", "\"", "\"geheim\"", "(", ")", "[", "]", "{", "}", ",", ";", "=", "==", "+", "#define ", "//", "/*", "*/", "WiFi.begin", "strcpy", "R\"(", ")\"", "\\", "'", "x", ".", ":", "?", "String ", "token", "SECRET_PASS", "\r\n"];
        for (var i = 0; i < 20_000; i++) { var c = string.Concat(Enumerable.Range(0, r.Next(1, 25)).Select(_ => w[r.Next(w.Length)])); McuGeheim.Saeubern(c); }
    }

    // ---------------- Ordner und Dateien ----------------

    sealed class Ersatz(Func<IReadOnlyList<string>, CliAntwort> f) : IMcuSystem { public Task<CliAntwort> LaufAsync(IReadOnlyList<string> a, TimeSpan z, Action<string>? l = null, CancellationToken ct = default) => Task.FromResult(f(a)); }
    const string Gut = """{"success":true,"builder_result":{"executable_sections_size":[{"name":"text","size":924,"max_size":32256}]}}""";

    [Fact]
    public void Vorhandene_zugangsdatei_bleibt_beim_export()
    {
        var dir = Directory.CreateTempSubdirectory("t0823k-").FullName;
        try
        {
            var p = new McuProjekt { Board = "esp32", Code = Mcu.Beispiele.Single(b => b.Id == "wlan").Code }; var ziel = Path.Combine(dir, "Licht.ino"); var h = Path.Combine(dir, "Licht", McuGeheim.Datei);
            Mcu.OrdnerSchreiben(p, ziel); Assert.Contains("SECRET_PASS \"\"", File.ReadAllText(h)); Assert.DoesNotContain(h, Mcu.OrdnerZiele(p, ziel));
            File.WriteAllText(h, "// meine Werte"); Mcu.OrdnerSchreiben(p, ziel); Assert.Equal("// meine Werte", File.ReadAllText(h));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Loeschfehler_verdeckt_das_ergebnis_nicht_und_wird_spaeter_aufgeraeumt()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Gesperrte Dateien gibt es so nur unter Windows."); return; }
        var dir = Directory.CreateTempSubdirectory("t0823k-").FullName; FileStream? sperre = null;
        try
        {
            var fremd = Directory.CreateDirectory(Path.Combine(dir, "trendo-mcu-0123456789ab")).FullName; var falsch = Directory.CreateDirectory(Path.Combine(dir, "trendo-mcu-eigenes")).FullName; File.WriteAllText(Path.Combine(fremd, "wichtig.txt"), "x");
            var (b, _) = await McuCli.BauenAsync<int>(new Ersatz(a => { sperre = new FileStream(Path.Combine(a[^1], "halt.bin"), FileMode.Create, FileAccess.Write, FileShare.None); return new(0, Gut, ""); }), new McuProjekt(), "x", new Dictionary<string, string>(), dir);
            Assert.True(b.Ok); Assert.Contains("nächsten Übersetzen", (string?)b.GetType().GetProperty("Rest")?.GetValue(b) ?? ""); Assert.Equal(3, Directory.GetDirectories(dir).Length);
            sperre!.Dispose(); await McuCli.BauenAsync<int>(new Ersatz(_ => new(0, Gut, "")), new McuProjekt(), "x", new Dictionary<string, string>(), dir);
            Assert.Equal(new[] { fremd, falsch }.Order(), Directory.GetDirectories(dir).Order()); // ohne gültige Marke fasst Trendo nichts an
        }
        finally { sperre?.Dispose(); Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Ordner_eines_laufenden_trendo_bleibt()
    {
        var dir = Directory.CreateTempSubdirectory("t0823k-").FullName;
        try
        {
            using var ich = System.Diagnostics.Process.GetCurrentProcess(); string Neu(string name, int pid, long start) { var d = Directory.CreateDirectory(Path.Combine(dir, name)).FullName; File.WriteAllText(Path.Combine(d, "trendo-arbeitsordner.json"), new JsonObject { ["kennung"] = "trendo-mcu-arbeitsordner", ["ordner"] = name, ["pid"] = pid, ["start"] = start }.ToJsonString()); return d; }
            using var anderer = System.Diagnostics.Process.GetProcesses().Where(p => p.Id != ich.Id && p.ProcessName.Contains("dotnet", StringComparison.OrdinalIgnoreCase)).FirstOrDefault(); if (anderer is null) { Ueberspringen.Weil("Kein zweiter dotnet-Prozess zum Vergleichen."); return; }
            var lebt = Neu("trendo-mcu-00000000000a", anderer.Id, anderer.StartTime.ToUniversalTime().Ticks); var pidNeuVergeben = Neu("trendo-mcu-00000000000b", anderer.Id, 5); var tot = Neu("trendo-mcu-00000000000c", int.MaxValue - 7, 5);
            await McuCli.BauenAsync<int>(new Ersatz(_ => new(0, Gut, "")), new McuProjekt(), "x", new Dictionary<string, string>(), dir);
            Assert.True(Directory.Exists(lebt)); Assert.False(Directory.Exists(pidNeuVergeben)); Assert.False(Directory.Exists(tot));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact]
    public async Task Programm_das_nicht_startet_wird_verstaendlich_gemeldet()
    {
        var dir = Directory.CreateTempSubdirectory("t0823k-").FullName;
        try { var exe = Path.Combine(dir, "arduino-cli.exe"); File.WriteAllText(exe, "kein Programm"); var e = await Assert.ThrowsAsync<InvalidOperationException>(() => new ArduinoCli(exe, dir).LaufAsync(["version"], TimeSpan.FromSeconds(5))); Assert.Contains("ließ sich nicht starten", e.Message); }
        finally { Directory.Delete(dir, true); }
    }
}
