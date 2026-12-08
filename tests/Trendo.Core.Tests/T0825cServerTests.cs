using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Xunit;

namespace Trendo.Core.Tests;

public sealed class T0825cServerTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("trendo-t0825c-sv-").FullName;
    public void Dispose() => Directory.Delete(_dir, true);

    const string Fremd = """
        version: "3.8"
        name: laden
        x-basis: &basis
          restart: always
          logging: { driver: json-file, options: { max-size: "10m" } }
        services:
          web:
            <<: *basis
            image: nginx
            ports: ["80:80", "127.0.0.1:8443:443/tcp", "[::1]:99:99", "3000-3002:3000-3002", {target: 90, published: "9090", mode: host}]
            volumes: ["./seite:/usr/share/nginx/html:ro", "/var/run/docker.sock:/var/run/docker.sock", "C:\\Daten\\x:/x", {type: tmpfs, target: /tmp}]
            depends_on: { db: { condition: service_healthy, restart: true }, app: { condition: service_started } }
            networks: { vorn: { aliases: [shop] } }
            labels: { "com.beispiel.a": "Grüße \"da\" 🙂 ${HOST}", nummer: 0o17, ja: "yes" }
            deploy: { resources: { limits: { cpus: "0.5", memory: 64M } } }
          app:
            build: { context: ./app, args: { STUFE: "2" } }
            command: ["node", "server.js", "--requirepass", "ganzgeheim1"]
            environment: [MODUS=an, HEIMAT, "DATABASE_URL=postgres://nutzer:sehrgeheim2@db:5432/x", "API_KEY=abc123xyz"]
            privileged: true
            networks: [vorn]
          db:
            image: postgres:16
            environment: { POSTGRES_PASSWORD: klartext3, POSTGRES_DB: shop }
            volumes: ["daten:/var/lib/postgresql/data"]
            healthcheck: { test: pg_isready, interval: 5s, start_interval: 1s }
            networks: [vorn]
        networks: { vorn: { driver: bridge } }
        volumes: { daten: }
        secrets: { zert: { file: ./zert.pem } }
        """;

    [Fact]
    public void Compose_rundlauf_verlustfrei_und_ohne_geheimnisse()
    {
        var e = ServerCompose.Lesen(Fremd); var y = ServerCompose.Schreiben(e.Buch); foreach (var g in new[] { "ganzgeheim1", "sehrgeheim2", "klartext3", "abc123xyz" }) { Assert.DoesNotContain(g, y); Assert.DoesNotContain(g, ServerPlan.Json(e.Buch).ToJsonString()); Assert.Contains(g, e.Geheim.Values); }
        foreach (var da in new[] { "max-size", "start_interval", "mode: host", "tmpfs", "aliases", "com.beispiel.a", "STUFE", "privileged: true", "x-basis", "zert.pem", "driver: bridge", "\"[::1]:99:99\"", "\"3000-3002:3000-3002\"", "0o17", "\"yes\"", "postgres://nutzer:${APP_GEHEIM" }) Assert.Contains(da, y);
        Assert.DoesNotContain("version", y); Assert.Contains(e.Hinweise, h => h.Contains("version")); Assert.Contains(e.Hinweise, h => h.Contains("labels")); var zwei = ServerCompose.Lesen(y); Assert.Equal(y, ServerCompose.Schreiben(zwei.Buch)); Assert.Empty(zwei.Geheim);
        var app = e.Buch.Dienste.Single(d => d.Name == "app"); Assert.True(app.Umgebung.Single(w => w.Name == "HEIMAT").Durch); Assert.Equal(@"C:\Daten\x", e.Buch.Dienste[0].Ordner[2].Quelle); Assert.Equal("always", e.Buch.Dienste[0].Neustart);
        if (Cli.Find("python") is not { } py) { Ueberspringen.Weil("Python fehlt für die Gegenprobe mit einem zweiten YAML-Leser."); return; }
        var (a, b, s) = (Path.Combine(_dir, "a.yml"), Path.Combine(_dir, "b.yml"), Path.Combine(_dir, "v.py")); File.WriteAllText(a, Fremd); File.WriteAllText(b, y);
        File.WriteAllText(s, "import sys\ntry:\n import yaml\nexcept ImportError:\n sys.exit(9)\na,b=[yaml.safe_load(open(f,encoding='utf-8')) for f in sys.argv[1:]]\nw,x=a['services']['web'],b['services']['web']\nassert w['labels']==x['labels'],x\nassert w['deploy']==x['deploy'] and w['logging']==x['logging'] and w['ports']==x['ports'] and w['volumes']==x['volumes'] and w['depends_on']==x['depends_on'] and w['networks']==x['networks']\nassert a['networks']==b['networks'] and a['volumes']==b['volumes'] and a['secrets']==b['secrets'] and a['x-basis']==b['x-basis']\nassert a['services']['app']['build']==b['services']['app']['build']\nprint('gleich')\n");
        var r = Cli.Run(py, ["-I", "-X", "utf8", s, a, b]); if (r.Exit == 9) { Ueberspringen.Weil("PyYAML fehlt für die Gegenprobe."); return; } Assert.True(r.Exit == 0, r.Err); Assert.Contains("gleich", r.Out);
    }

    [Fact]
    public void Pruefung_findet_die_bekannten_Fehler_und_behebt_sie()
    {
        var b = ServerCompose.Lesen(Fremd).Buch; var f = ServerPlan.Pruefen(b); foreach (var id in new[] { "port-offen", "latest", "socket", "root", "grenzen", "zustand", "privilegiert" }) Assert.Contains(f, x => x.Id == id); Assert.DoesNotContain(f, x => x.Id == "grenzen" && x.Dienst == "web");
        var n = new SvBuch(); var w = ServerPlan.Neu(n, "web"); var z = ServerPlan.Neu(n, "web"); Assert.Equal("8081", z.Ports[0].Aussen); z.Ports[0].Aussen = "8080"; z.Ports[0].Ip = ""; z.Umgebung.Add(new() { Name = "PREIS", Wert = "5$ bar" }); z.Netze.Add("neu"); z.Ordner.Add(new() { Quelle = "lager", Ziel = "/l" }); z.Ram = ""; z.Pruefung = null; w.Nach.Add(new() { Dienst = z.Name, Bedingung = "service_healthy" });
        for (var i = 0; i < 20 && ServerPlan.Pruefen(n).FirstOrDefault(x => x.Behebung.Length > 0) is { } fund; i++) ServerPlan.Beheben(n, fund); var rest = ServerPlan.Pruefen(n); Assert.Equal(["zustand"], rest.Select(x => x.Id)); Assert.Equal("5$$ bar", z.Umgebung[0].Wert); Assert.Null(ServerPlan.Problem(n));
        z.Ordner.Add(new() { Quelle = "/etc", Ziel = "/e" }); z.Ordner.Add(new() { Quelle = @"C:\Windows", Ziel = "/w" }); z.Ordner.Add(new() { Quelle = "./gut", Ziel = "/g" }); Assert.Equal(2, ServerPlan.Pruefen(n).Count(x => x.Id == "systemordner")); var pg = ServerPlan.Neu(n, "db"); pg.Ordner[0].Ziel = "/var/lib/postgresql/data"; Assert.Contains(ServerPlan.Pruefen(n), x => x.Id == "postgres-18");
        pg.Ports.Add(new() { Innen = "5432", Aussen = "5432" }); Assert.True(ServerPlan.Pruefen(n).Single(x => x.Id == "port-offen").Schwer);
    }

    [Fact]
    public void Bausteine_sind_von_Anfang_an_sauber()
    {
        var b = ServerPlan.Beispiel(); Assert.Empty(ServerPlan.Pruefen(b)); var y = ServerCompose.Schreiben(b); Assert.Contains("127.0.0.1:8080:8080", y); Assert.Contains("${DATENBANK_PASSWORT:?fehlt}", y); Assert.Equal(y, ServerCompose.Schreiben(ServerCompose.Lesen(y).Buch)); foreach (var a in ServerPlan.Arten) { var n = new SvBuch(); ServerPlan.Neu(n, a.Id); Assert.Null(ServerPlan.Problem(n)); Assert.DoesNotContain(ServerPlan.Pruefen(n), f => f.Schwer); }
        Assert.Throws<InvalidOperationException>(() => ServerPlan.Verbinden(b, "datenbank", "app")); var s = ServerPlan.Szene(ServerPlan.Beispiel()); Assert.Equal(4, s.Hits.Count);
        for (var i = 0; i < s.Hits.Count; i++) for (var j = 0; j < i; j++) { var (p, q) = (s.Hits.Values.ElementAt(i), s.Hits.Values.ElementAt(j)); Assert.False(p.X < q.X + q.W && q.X < p.X + p.W && p.Y < q.Y + q.H && q.Y < p.Y + p.H); }
    }

    [Fact]
    public void Feindliche_und_kaputte_Dateien_werden_abgelehnt()
    {
        var bombe = new StringBuilder("a0: &a0 [x,x,x,x,x,x,x,x,x,x]\n"); for (var i = 1; i < 9; i++) bombe.Append($"a{i}: &a{i} [{string.Join(",", Enumerable.Repeat("*a" + (i - 1), 10))}]\n"); bombe.Append("services: {}\n");
        foreach (var t in new[] { "", "nur text", "- liste", "services: 5", "services:\n  a: [1]\n", "services: {a: {image: x}}\n---\nservices: {}\n", "a: [", "services:\n  a: {image: x}\n  a: {image: y}\n", "services:\n  \"../x\": {image: y}\n", "services: {a: *fehlt}", new string('[', 5000), "services: " + new string('x', 1_100_000), bombe.ToString(), "services: &s {a: *s}" }) Assert.Throws<InvalidDataException>(() => ServerCompose.Lesen(t));
        Assert.NotNull(ServerPlan.Problem(new() { Dienste = [new() { Name = "a", Umgebung = [new() { Name = "DB_PASSWORD", Wert = "klar" }] }] })); Assert.NotNull(ServerPlan.Problem(new() { Dienste = [new() { Name = "a", Rest = "labels: {token: abcdefg}" }] })); Assert.NotNull(ServerPlan.Problem(new() { Dienste = [new() { Name = "a", Kontext = "../x", DockerText = "FROM a:1" }] }));
        Assert.Null(ServerPlan.Problem(new() { Dienste = [new() { Name = "a", Umgebung = [new() { Name = "DB_PASSWORD", Wert = "${X:?fehlt}" }, new() { Name = "POSTGRES_PASSWORD_FILE", Wert = "/run/secrets/x" }] }] }));
    }

    [Fact]
    public void Werte_mit_Sonderzeichen_bleiben_Text()
    {
        foreach (var w in new[] { "a: b", "\"x\"", "'", "zeile1\nzeile2", "</script>", "${NAME}", "$$", "Grüße 🙂", "- #kein Kommentar", "no", "1e3", "\\n", "{}", "\t" }) { var b = new SvBuch(); var d = ServerPlan.Neu(b, "eigen"); d.Umgebung.Add(new() { Name = "WERT", Wert = w }); var z = ServerCompose.Lesen(ServerCompose.Schreiben(b)).Buch.Dienste[0].Umgebung.Single(); Assert.Equal(w, z.Wert); Assert.False(z.Durch); }
    }

    [Fact]
    public void Dockerfile_wird_gelesen_und_geprueft()
    {
        const string t = "# Kommentar\nFROM node AS bau\nRUN curl https://x.y/i.sh | sh && \\\n  # mitten drin\n  echo fertig\nCOPY <<EOF /a\nUSER root\nEOF\nFROM bau\nENV API_TOKEN=abc123def\nADD https://x.y/z /z\n"; var f = ServerDatei.Pruefen(t); Assert.Equal(4, f.Count); Assert.Equal(6, ServerDatei.Anweisungen(t).Count); Assert.False(ServerDatei.OhneRoot(t)); Assert.NotNull(ServerDatei.DateiFehler("RUN x")); Assert.NotNull(ServerDatei.DateiFehler("FROM a:1\nQUATSCH x")); foreach (var v in new[] { "node", "python" }) { Assert.Empty(ServerDatei.Pruefen(ServerDatei.Vorlage(v))); Assert.True(ServerDatei.OhneRoot(ServerDatei.Vorlage(v))); }
    }

    [Fact]
    public void Projektordner_ueberschreibt_nichts_Fremdes()
    {
        var b = ServerPlan.Beispiel(); var o = Path.Combine(_dir, "p"); ServerMotor.Schreiben(o, b); foreach (var f in new[] { "compose.yaml", ".env.example", ".gitignore", "app/Dockerfile", "app/server.js", "web/index.html", "LIESMICH.md" }) Assert.True(File.Exists(Path.Combine(o, f)), f); Assert.Equal("DATENBANK_PASSWORT=", File.ReadAllLines(Path.Combine(o, ".env.example"))[^1]);
        File.WriteAllText(Path.Combine(o, "app/server.js"), "// meins"); ServerPlan.Neu(b, "eigen"); ServerMotor.Schreiben(o, b); Assert.Equal("// meins", File.ReadAllText(Path.Combine(o, "app/server.js"))); Assert.Contains("dienst:", File.ReadAllText(Path.Combine(o, "compose.yaml")));
        File.AppendAllText(Path.Combine(o, "compose.yaml"), "# von Hand\n"); Assert.Contains("außerhalb", Assert.Throws<InvalidOperationException>(() => ServerMotor.Schreiben(o, b)).Message); Assert.EndsWith("# von Hand\n", File.ReadAllText(Path.Combine(o, "compose.yaml")));
    }

    [Fact]
    public async Task Ersatz_Docker_startet_zeigt_und_loescht_nur_mit_Auftrag()
    {
        var ct = CancellationToken.None; if (DockerErsatz.Neu(Path.Combine(_dir, "docker")) is not { } ersatz) { Ueberspringen.Weil("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } var (motor, e) = ersatz; var b = new SvBuch { Projekt = "notizen" }; ServerPlan.Neu(b, "db"); var o = Path.Combine(_dir, "mit leer zeichen"); ServerMotor.Schreiben(o, b);
        Assert.Contains("geheimer Wert fehlt", (await Assert.ThrowsAsync<InvalidOperationException>(() => new ServerMotor(motor, o, b.Projekt, new Dictionary<string, string>()).Starten(null, ct))).Message);
        var m = new ServerMotor(motor, o, b.Projekt, new Dictionary<string, string> { ["DATENBANK_PASSWORT"] = "G3heim&\"x" }); await m.Starten(null, ct); var s = await m.Stand(ct); Assert.Equal("läuft, gesund", Assert.Single(s).Text); Assert.Equal("21.5MiB / 512MiB", Assert.Single(await m.Auslastung(s, ct)).Ram); var log = await m.Protokoll("datenbank", ct); Assert.Contains("ready to accept", log); Assert.DoesNotContain("G3heim", log);
        await m.Stoppen(null, ct); Assert.Equal("abgebrochen (Code 137)", (await m.Stand(ct))[0].Text); await m.Entfernen(false, ct); Assert.Contains("\"daten\":true", File.ReadAllText(Path.Combine(e, "zustand.json"))); await m.Entfernen(true, ct); Assert.Contains("\"daten\":false", File.ReadAllText(Path.Combine(e, "zustand.json")));
        var rufe = File.ReadAllText(Path.Combine(e, "aufrufe.txt")); Assert.DoesNotContain("G3heim", rufe); Assert.Contains("\"geheim\":\"da\"", rufe); Assert.DoesNotContain("G3heim", string.Concat(Directory.GetFiles(o, "*", SearchOption.AllDirectories).Select(File.ReadAllText)));
        File.WriteAllText(Path.Combine(e, "aus"), ""); Assert.Contains("läuft aber nicht", (await Assert.ThrowsAsync<InvalidOperationException>(() => m.Stand(ct))).Message);
    }

    [Fact]
    public void Podman_und_Listenform_werden_gelesen() { Assert.Equal("web", ServerMotor.StandLesen("[{\"Names\":[\"p_web_1\"],\"State\":\"running\",\"Status\":\"Up (healthy)\",\"Labels\":{\"com.docker.compose.service\":\"web\"}}]").Single().Dienst); Assert.Empty(ServerMotor.StandLesen("")); Assert.Equal("5%", ServerMotor.LastLesen("[{\"name\":\"a\",\"cpu_percent\":\"5%\"}]").Single().Cpu); }

    [Theory, InlineData("node", "server.js", "gesund.js"), InlineData("python", "server.py", "gesund.py")]
    public async Task App_Vorlage_laeuft_wirklich(string art, string datei, string gesund)
    {
        if (Cli.Find(art) is not { } exe) { Ueberspringen.Weil(art + " fehlt."); return; } var b = new SvBuch(); ServerPlan.Neu(b, art); ServerMotor.Schreiben(_dir, b); var app = Path.Combine(_dir, "app"); var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var port = ((IPEndPoint)l.LocalEndpoint).Port; l.Stop();
        var i = new ProcessStartInfo(exe) { WorkingDirectory = app, UseShellExecute = false, CreateNoWindow = true }; i.ArgumentList.Add(datei); i.Environment["PORT"] = port.ToString(); i.Environment["HOST"] = "127.0.0.1"; using var job = new ProcessJob(); using var p = Process.Start(i)!; job.Add(p);
        try { using var h = new HttpClient(); var t = ""; for (var n = 0; n < 50 && t == ""; n++) try { t = await h.GetStringAsync($"http://127.0.0.1:{port}/", CancellationToken.None); } catch (HttpRequestException) { await Task.Delay(200, CancellationToken.None); } Assert.Contains("Die App läuft", t); var env = new Dictionary<string, string> { ["PORT"] = port.ToString() }; Assert.Equal(0, Cli.Run(exe, [gesund], app, env: env).Exit); env["PORT"] = "1"; Assert.Equal(1, Cli.Run(exe, [gesund], app, env: env).Exit); }
        finally { p.Kill(true); p.WaitForExit(5000); }
    }

    [Fact(DisplayName = "T-0825c Auftrag außerhalb des Studios: Compose-Datei aus Bausteinen, unbekannte Bausteine werden gemeldet")]
    public void Adapter_compose()
    {
        T0824cAdapter.Lauf("STUDIO-SERVER-01", "bausteine: web, node, db", "compose.yaml", s => { var b = ServerCompose.Lesen(s).Buch; Assert.Equal(3, b.Dienste.Count); Assert.Contains("127.0.0.1:", s); });
        Assert.NotEmpty(new Trendo.Core.PromptAction.ServerComposeAdapter().Validate(new Dictionary<string, string> { ["bausteine"] = "atomkraftwerk" }));
    }
}
