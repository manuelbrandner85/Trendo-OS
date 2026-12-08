using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k Abschnitt A: Was ein Server-Plan von außerhalb seines Projektordners bekommt, ist ein wichtiger Fund.</summary>
public sealed class T0825kServerTests
{
    static SvBuch Lies(string dienst, string oben = "") => ServerCompose.Lesen("services:\n  a:\n    image: x:1\n    " + dienst + "\n" + oben).Buch;

    [Theory(DisplayName = "T-0825k S3: Jeder Ordner und jede Datei außerhalb des Projektordners ist ein wichtiger Fund")]
    [InlineData("volumes: [\"/srv/bilder:/x\"]", "", "/srv/bilder")]
    [InlineData("volumes: [\"~/Bilder:/x:ro\"]", "", "~/Bilder")]
    [InlineData("volumes: [\"${ORT}:/x\"]", "", "${ORT}")]
    [InlineData("volumes: [\"${ORT:-./a}:/x\"]", "", "${ORT}")]
    [InlineData("volumes: [\"../../geheim:/x\"]", "", "../../geheim")]
    [InlineData("volumes: [\"./a/../../b:/x\"]", "", "./a/../../b")]
    [InlineData(@"volumes: ['..\b:/x']", "", @"..\b")]
    [InlineData(@"volumes: ['D:\Fotos:/x']", "", @"D:\Fotos")]
    [InlineData(@"volumes: ['\\nas\fotos:/x']", "", @"\\nas\fotos")]
    [InlineData("volumes: [{type: bind, source: /srv/b, target: /x}]", "", "/srv/b")]
    [InlineData("volumes: [{type: bind, source: ../b, target: /x, read_only: true}]", "", "../b")]
    [InlineData("volumes: [\"v:/x\"]", "volumes: {v: {driver_opts: {type: none, o: bind, device: /srv/b}}}\n", "/srv/b")]
    [InlineData("secrets: [s]", "secrets: {s: {file: /srv/s.txt}}\n", "/srv/s.txt")]
    [InlineData("configs: [s]", "configs: {s: {file: ../s.txt}}\n", "../s.txt")]
    [InlineData("env_file: /srv/a.env", "", "/srv/a.env")]
    [InlineData("env_file: [./gut.env, ../a.env]", "", "../a.env")]
    [InlineData("env_file: [{path: ~/a.env, required: false}]", "", "~/a.env")]
    [InlineData("build: ../nebenan", "", "../nebenan")]
    [InlineData("build: {context: ., dockerfile: ../Dockerfile}", "", "../Dockerfile")]
    [InlineData("build: {context: ., additional_contexts: {b: /srv/b}}", "", "/srv/b")]
    [InlineData("build: https://example.org/x.git", "", "https://example.org/x.git")]
    public void Draussen(string dienst, string oben, string pfad) => Assert.Contains(ServerPlan.Pruefen(Lies(dienst, oben)), f => f.Schwer && f.Text.Contains(pfad, StringComparison.Ordinal));

    [Fact(DisplayName = "T-0825k S3 Gegenprobe: Ordner im Projekt, normale Speicher und die Bausteine sind kein Fund")]
    public void Drinnen()
    {
        var b = Lies(@"volumes: [""./a:/a"", ""./a/../b:/b:ro"", ""v:/v"", /anonym, {type: bind, source: ./c, target: /c}, {type: volume, source: v, target: /w}, {type: tmpfs, target: /t}]" + "\n    env_file: ./a.env\n    build: {context: ./app, dockerfile: bau/Dockerfile}", "volumes: {v: }\nsecrets: {s: {file: ./s.txt}}\n");
        Assert.DoesNotContain(ServerPlan.Pruefen(b), f => f.Schwer); Assert.Empty(ServerCompose.Freigaben(b)); Assert.Empty(ServerCompose.Freigaben(ServerPlan.Beispiel()));
    }

    [Fact(DisplayName = "T-0825k S3: Lesen und Schreiben werden unterschieden")]
    public void Rechte() => Assert.Equal([("/r", false), ("/w", true), ("/l", false), ("/d", true)], ServerCompose.Freigaben(Lies("volumes: [\"/r:/a:ro\", \"/w:/b\", {type: bind, source: /l, target: /c, read_only: true}, \"v:/v\"]", "volumes: {v: {driver_opts: {o: bind, device: /d}}}\n")).Select(f => (f.Pfad, f.Schreiben)));

    [Theory(DisplayName = "T-0825k S4: Rechte und Nutzerwechsel in post_start und pre_stop werden gefunden")]
    [InlineData("post_start: [{command: ./a.sh, privileged: true}]", "privilegiert")]
    [InlineData("pre_stop: [{command: ./a.sh, privileged: true}]", "privilegiert")]
    [InlineData("post_start: [{command: ./a.sh, user: root}]", "root")]
    [InlineData("pre_stop: [{command: ./a.sh, user: \"0:0\"}]", "root")]
    [InlineData("pre_stop: [{command: ./a.sh, user: \"${WER}\"}]", "root")]
    public void Haken(string dienst, string id) => Assert.Contains(ServerPlan.Pruefen(Lies(dienst)), f => f.Schwer && f.Id == id && f.Text.Contains("Befehl", StringComparison.Ordinal));

    [Fact(DisplayName = "T-0825k S2: Speicher mit eigenem Namen oder von außerhalb stehen als Fund in der Prüfung")]
    public void Fremde_Speicher()
    {
        var b = Lies("volumes: [\"v:/v\", \"w:/w\", \"u:/u\"]", "volumes: {v: {name: firmen-daten}, w: {external: true}, u: }\n"); var f = ServerPlan.Pruefen(b).Where(x => x.Id == "speicher-fremd").ToList(); Assert.Equal(2, f.Count); Assert.Contains("firmen-daten", f[0].Text);
        Assert.Equal(["firmen-daten", "w", "p_u"], ServerCompose.Speicher(b, "p").Select(s => s.Wirklich));
    }

    [Fact(DisplayName = "T-0825k S2: „Daten löschen“ nimmt Speicher mit eigenem Namen nie mit und rührt Container aus einem anderen Ordner nicht an (Ersatz für Docker)")]
    public async Task Loeschen()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0825k-").FullName;
        try
        {
            if (DockerErsatz.Neu(Path.Combine(dir, "docker")) is not { } e) { Ueberspringen.Weil("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } var ct = CancellationToken.None; var b = Lies("volumes: [\"v:/v\", \"u:/u\"]", "volumes: {v: {name: firmen-daten, driver: local}, u: }\n"); var o = Path.Combine(dir, "p"); ServerMotor.Schreiben(o, b); var m = new ServerMotor(e.Motor, o, b.Projekt, new Dictionary<string, string>());
            await m.Starten(null, ct); await m.Entfernen(true, ct); var plan = ServerCompose.Lesen(File.ReadAllText(Path.Combine(e.Ordner, "down.yaml"))).Buch; Assert.True(plan.Speicher.Single(s => s.Name == "v").Extern); Assert.False(plan.Speicher.Single(s => s.Name == "u").Extern); Assert.DoesNotContain(Directory.GetFiles(o), f => f.Contains("loeschen", StringComparison.Ordinal));
            await m.Starten(null, ct); File.WriteAllText(Path.Combine(e.Ordner, "fremd"), Path.Combine(dir, "anderer")); var n = File.ReadAllLines(Path.Combine(e.Ordner, "aufrufe.txt")).Count(z => z.Contains("\"-p\"", StringComparison.Ordinal)); foreach (var f in new Func<Task>[] { () => m.Entfernen(true, ct), () => m.Entfernen(false, ct), () => m.Stoppen(null, ct), () => m.Neustart("a", ct) }) Assert.Contains("nicht nachweislich", (await Assert.ThrowsAsync<InvalidOperationException>(f)).Message); Assert.Equal(n, File.ReadAllLines(Path.Combine(e.Ordner, "aufrufe.txt")).Count(z => z.Contains("\"-p\"", StringComparison.Ordinal)));
            File.Delete(Path.Combine(e.Ordner, "fremd")); File.AppendAllText(Path.Combine(o, "compose.yaml"), "# von Hand\n"); Assert.Contains("außerhalb von Trendo", (await Assert.ThrowsAsync<InvalidOperationException>(() => m.Entfernen(true, ct))).Message);
        }
        finally { Directory.Delete(dir, true); }
    }
}
