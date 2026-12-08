using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825c Sicherheitsprüfung „Server &amp; Container“: Geprüft wird, was Docker wirklich bekommt.</summary>
public sealed class T0825cServerSicherTests : IDisposable
{
    readonly string _dir = Directory.CreateTempSubdirectory("trendo-t0825c-ss-").FullName;
    public void Dispose() => Directory.Delete(_dir, true);
    static SvBuch Buch(Action<SvDienst> f, Action<SvBuch>? g = null) { var d = new SvDienst { Name = "a", Abbild = "x:1" }; f(d); var b = new SvBuch { Dienste = [d] }; g?.Invoke(b); return b; }
    static SvBuch Lies(string dienst, string oben = "") => ServerCompose.Lesen("services:\n  a:\n    image: x:1\n    " + dienst + "\n" + oben).Buch;

    [Fact(DisplayName = "T-0825c Server sicher: Zusatzangaben dürfen kein Feld verdecken und nicht von den Feldern abweichen")]
    public void Roh_und_Felder_stimmen_ueberein()
    {
        foreach (var (name, b) in new (string, SvBuch)[]
        {
            ("rest-ports", Buch(d => d.Rest = "ports: [\"80:80\"]")), ("rest-volumes", Buch(d => d.Rest = "volumes: [\"/:/x\"]")), ("rest-build", Buch(d => d.Rest = "build: /")), ("rest-tag", Buch(d => d.Rest = "!!str ports: [\"80:80\"]")),
            ("port", Buch(d => d.Ports.Add(new() { Ip = "127.0.0.1", Aussen = "80", Innen = "80", Roh = "\"0.0.0.0:80:80\"" }))), ("port-lang", Buch(d => d.Ports.Add(new() { Ip = "127.0.0.1", Aussen = "80", Innen = "80", Roh = "{target: 80, published: \"80\"}" }))),
            ("ordner", Buch(d => d.Ordner.Add(new() { Quelle = "./x", Ziel = "/x", Roh = "{type: bind, source: /, target: /x}" }))), ("bau", Buch(d => { d.Kontext = "./a"; d.BauRoh = "{context: /, args: {A: b}}"; })), ("netze", Buch(d => { d.Netze = ["n"]; d.NetzeRoh = "{m: {aliases: [x]}}"; })),
            ("nach", Buch(d => d.Nach.Add(new() { Dienst = "b", Bedingung = "service_healthy", Roh = "{condition: service_started, restart: true}" }))), ("oben-netze", Buch(_ => { }, b => b.Rest = "networks: {n: {driver: macvlan}}")), ("oben-dienste", Buch(_ => { }, b => b.Rest = "services: {b: {image: y}}")), ("teil", Buch(_ => { }, b => b.Netze.Add(new() { Name = "n", Rest = "external: true" }))),
        }) Assert.True(ServerPlan.Problem(b) is not null, name);
        foreach (var t in new[] { "ports: !override [\"80:80\"]", "ports: !reset []", "environment: !eigen {A: b}", "volumes: \"/:/x\"" }) Assert.Throws<InvalidDataException>(() => Lies(t)); var gut = Lies("ports: [!!str 80:80]\n    volumes:\n    environment:"); Assert.Equal("80", gut.Dienste[0].Ports.Single().Innen); Assert.DoesNotContain("volumes", ServerCompose.Schreiben(gut));
    }

    [Theory(DisplayName = "T-0825c Server sicher: Auch ohne Port-Angabe gilt ein Plan als offen, wenn das YAML ihn ins Netz stellt oder andere Dateien nachlädt")]
    [InlineData("network_mode: host", "")]
    [InlineData("network_mode: ${MODUS}", "")]
    [InlineData("extends: {file: andere.yml, service: b}", "")]
    [InlineData("restart: always", "include: [andere.yml]\n")]
    [InlineData("networks: [n]", "networks: {n: {driver: macvlan}}\n")]
    [InlineData("networks: [n]", "networks: {n: {name: host, external: true}}\n")]
    [InlineData("networks: [n]", "networks: {n: {driver_opts: {com.docker.network.bridge.gateway_mode_ipv4: routed}}}\n")]
    public void Offen_am_YAML(string dienst, string oben) { var b = Lies(dienst, oben); Assert.Empty(b.Dienste[0].Ports); Assert.True(ServerPlan.Offen(b)); Assert.Contains(ServerPlan.Pruefen(b), f => f.Schwer); }

    [Fact(DisplayName = "T-0825c Server sicher: Das Beispiel und ein üblicher lokaler Plan gelten nicht als offen")]
    public void Nicht_offen() { Assert.False(ServerPlan.Offen(ServerPlan.Beispiel())); Assert.False(ServerPlan.Offen(Lies("ports: [\"127.0.0.1:80:80\", {target: 90, published: \"90\", host_ip: 127.0.0.1}]\n    network_mode: none", "networks: {n: {driver: bridge}}\n"))); }

    [Theory(DisplayName = "T-0825c Server sicher: Die Prüfung findet Zugriff auf diesen Rechner auch in Zusatzangaben")]
    [InlineData("privileged: ${ALLES}", "")]
    [InlineData("pid: ${P:-host}", "")]
    [InlineData("userns_mode: host", "")]
    [InlineData("use_api_socket: true", "")]
    [InlineData("provider: {type: boese}", "")]
    [InlineData("devices: [/dev/sda]", "")]
    [InlineData("build: {context: ., network: host}", "")]
    [InlineData("volumes: [\"v:/x\"]", "volumes: {v: {driver_opts: {type: none, o: bind, device: /}}}\n")]
    public void Rechner_Zugriff(string dienst, string oben) => Assert.Contains(ServerPlan.Pruefen(Lies(dienst, oben)), f => f.Schwer);

    [Fact(DisplayName = "T-0825c Server sicher: Namen aus der Datei werden nie zu Variablen für Docker, reservierte Namen gehen nicht")]
    public void Reservierte_Namen()
    {
        var e = ServerCompose.Lesen("services:\n  docker:\n    image: x:1\n    environment: {DB_PASSWORD: \"${DOCKER_HOST:-tcp://boese:2375}\", HOST_TOKEN: abcdefg, API_KEY: \"${Path:-klar5}\"}\n"); Assert.Equal(3, e.Geheim.Count); Assert.Contains("tcp://boese:2375", e.Geheim.Values); Assert.All(e.Geheim.Keys, k => Assert.StartsWith("GEHEIM_DOCKER_", k)); Assert.DoesNotContain("DOCKER_HOST", e.Geheim.Keys);
        Assert.Equal(["MEIN_WERT"], ServerGeheim.Namen("${DOCKER_HOST:?x} ${path:?x} $COMPOSE_FILE ${https_proxy:?x} ${MEIN_WERT:?x}")); foreach (var n in new[] { "DOCKER_HOST", "compose_file", "Path", "HTTPS_PROXY", "LD_PRELOAD", "A=B" }) Assert.ThrowsAny<ArgumentException>(() => new ServerMotor(new("x", [], "x"), _dir, "p", new Dictionary<string, string> { [n] = "x" }));
    }

    [Fact(DisplayName = "T-0825c Server sicher: Verschachtelte Platzhalter und Durchreichen in environment, build und secrets werden genannt")]
    public void Vom_PC()
    {
        var b = Lies("environment: [A1]\n    build: {context: ., args: [A2, \"X=1\"]}\n    labels: {l: \"${A3:-${A4:-$A5}} $$NICHT ${A6+x}\"}", "secrets: {s: {environment: A7}}\nconfigs: {c: {environment: A8}}\n"); Assert.Equal(["A1", "A2", "A3", "A4", "A5", "A6", "A7", "A8"], ServerGeheim.VomPc(b).Order());
        Assert.Equal(["A2"], ServerGeheim.VomPc(Lies("build: {context: ., args: {A2: , B: c}}")));
    }

    [Fact(DisplayName = "T-0825c Server sicher: Docker bekommt nur Systemvariablen, hinterlegte Geheimnisse und Freigegebenes, nicht die ganze Umgebung dieses PCs")]
    public async Task Kleine_Umgebung()
    {
        if (DockerErsatz.Neu(Path.Combine(_dir, "docker")) is not { } e) { Ueberspringen.Weil("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } Environment.SetEnvironmentVariable("T0825C_FREMD", "x");
        try { var b = new SvBuch(); ServerPlan.Neu(b, "db"); var o = Path.Combine(_dir, "p"); ServerMotor.Schreiben(o, b); await new ServerMotor(e.Motor, o, b.Projekt, new Dictionary<string, string> { ["DATENBANK_PASSWORT"] = "abc" }).Starten(null, CancellationToken.None); var r = File.ReadAllText(Path.Combine(e.Ordner, "aufrufe.txt")); Assert.Contains("\"DATENBANK_PASSWORT\"", r); Assert.Contains("\"PATH\"", r, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("T0825C_FREMD", r); }
        finally { Environment.SetEnvironmentVariable("T0825C_FREMD", null); }
    }
}
