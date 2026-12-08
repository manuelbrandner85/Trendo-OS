using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Entwickeln.Server;

public sealed record SvLauf(string Dienst, string Zustand, string Gesundheit, int Ende, string Behaelter)
{
    public string Text => Zustand switch { "running" => Gesundheit switch { "healthy" => "läuft, gesund", "unhealthy" => "läuft, aber krank", "starting" => "startet", _ => "läuft" }, "exited" => Ende == 0 ? "gestoppt" : $"abgebrochen (Code {Ende})", "restarting" => "startet immer wieder neu", "created" => "angelegt", "paused" => "angehalten", _ => Zustand };
}
public sealed record SvLast(string Behaelter, string Cpu, string Ram, string RamAnteil, string Netz);
public sealed record SvMotorDa(string Programm, string[] Davor, string Name);

/// <summary>T-0825c: Docker oder Podman bedienen. Immer mit Argumentliste, nie über eine Shell. Geheime Werte gehen nur als Umgebung an den Prozess, nie in eine Datei oder Befehlszeile.</summary>
public sealed class ServerMotor(SvMotorDa motor, string ordner, string projekt, IReadOnlyDictionary<string, string> geheim, IReadOnlyCollection<string>? vomPc = null)
{
    /// <summary>Docker bekommt nur diese Umgebung: nötige Systemwerte, von der Person bestätigte Werte dieses PCs und die Geheimnisse.</summary>
    readonly Dictionary<string, string> _umgebung = Umgebung(geheim, vomPc ?? []);
    static Dictionary<string, string> Umgebung(IReadOnlyDictionary<string, string> geheim, IReadOnlyCollection<string> vomPc)
    {
        if (geheim.Keys.FirstOrDefault(k => !ServerGeheim.Erlaubt(k)) is { } n) throw new ArgumentException($"„{n}“ steuert Docker oder Windows selbst und kann kein geheimer Wert sein."); var r = new Dictionary<string, string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        foreach (var k in ServerGeheim.Systemwerte.Concat(ServerGeheim.Systemwerte.Where(x => x.EndsWith("_PROXY", StringComparison.Ordinal)).Select(x => x.ToLowerInvariant())).Concat(vomPc)) if (Environment.GetEnvironmentVariable(k) is { } w) r[k] = w; foreach (var (k, w) in geheim) r[k] = w; return r;
    }
    public const string Merker = ".trendo-server.json";
    public static SvMotorDa? Suchen() => Cli.Find("docker") is { } d ? new(d, [], "Docker") : Cli.Find("podman") is { } p ? new(p, [], "Podman") : null;

    string[] Compose(params string[] a) => [.. motor.Davor, "compose", "-p", projekt, "-f", Path.Combine(ordner, "compose.yaml"), .. a];
    async Task<string> Lauf(IEnumerable<string> args, CancellationToken ct, Action<string>? zeile = null, int ms = 120_000, int grenze = 400_000)
    {
        var aus = new StringBuilder(); void Z(string s) { s = ServerGeheim.Schwaerzen(s, geheim.Values); lock (aus) if (aus.Length < grenze) aus.Append(s).Append('\n'); zeile?.Invoke(s); } var r = await Cli.RunStreamAsync(motor.Programm, args, ordner, Z, ct, ms, env: _umgebung, encoding: Encoding.UTF8, nurDieseUmgebung: true); ct.ThrowIfCancellationRequested();
        if (r.Exit != 0) throw new InvalidOperationException(Fehler(motor.Name, ServerGeheim.Schwaerzen(r.Out + (char)10 + r.Err, geheim.Values), r.Exit)); return aus.ToString();
    }
    /// <summary>Übersetzt die häufigen Fehler in einen verständlichen nächsten Schritt.</summary>
    public static string Fehler(string motor, string aus, int code)
    {
        bool H(params string[] w) => w.Any(x => aus.Contains(x, StringComparison.OrdinalIgnoreCase)); if (H("cannot connect to the docker daemon", "docker daemon is not running", "dockerDesktopLinuxEngine", "error during connect", "unable to connect to podman", "failed to connect to the docker api")) return $"{motor} ist installiert, läuft aber nicht. Starte {(motor == "Docker" ? "Docker Desktop" : "Podman")} und versuch es noch einmal.";
        if (H("port is already allocated", "address already in use", "ports are not available")) return "Ein Port ist auf diesem PC schon belegt. Wähl beim Dienst einen anderen Port außen."; if (H("is missing a value", "required variable")) return "Ein geheimer Wert fehlt. Trag ihn unter „Betrieb“ ein."; if (H("pull access denied", "manifest unknown", "manifest for", "not found: manifest")) return "Ein Abbild oder seine Version gibt es nicht. Prüfe den Namen des Abbilds."; if (H("is unhealthy", "dependency failed to start")) return "Ein Dienst ist gestartet, aber nicht gesund geworden. Sieh in sein Protokoll."; if (H("no space left")) return "Die Festplatte ist voll."; if (H("unknown command: docker compose", "'compose' is not a docker command", "looking up compose provider")) return $"{motor} fehlt der Zusatz Compose. Richte ihn ein und versuch es noch einmal.";
        var letzte = aus.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).LastOrDefault() ?? ""; return $"{motor} meldet einen Fehler (Code {code}). {(letzte.Length > 300 ? letzte[..300] + "…" : letzte)}".TrimEnd();
    }

    /// <summary>T-0825k: Docker fasst Container nur über den Projektnamen zusammen. Vor jedem Eingriff prüft Trendo deshalb, dass alle Container dieses Namens aus dem eigenen Projektordner stammen. Im Zweifel passiert nichts.</summary>
    public async Task Gehoert(CancellationToken ct)
    {
        const string V = "ordner="; var t = await Lauf([.. motor.Davor, "ps", "--all", "--filter", "label=com.docker.compose.project=" + projekt, "--format", V + "{{.Label `com.docker.compose.project.working_dir`}}"], ct); static string N(string p) => p.Trim().Replace('\\', '/').TrimEnd('/');
        foreach (var z in t.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith(V, StringComparison.Ordinal))) if (!N(z[V.Length..]).Equals(N(Path.GetFullPath(ordner)), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) throw new InvalidOperationException($"In {motor.Name} gibt es schon Container mit dem Namen „{projekt}“, die nicht nachweislich zu diesem Plan gehören. Trendo hat nichts geändert. Sieh sie dir in {motor.Name} an.");
    }
    public Task Pruefen(CancellationToken ct) => Lauf(Compose("config", "--quiet"), ct);
    public async Task Starten(Action<string>? zeile, CancellationToken ct) { await Pruefen(ct); await Gehoert(ct); await Lauf(Compose("up", "-d", "--build", "--wait", "--wait-timeout", "180"), ct, zeile, 1_800_000); }
    public async Task Stoppen(string? dienst, CancellationToken ct) { await Gehoert(ct); await Lauf(Compose(dienst is null ? ["stop"] : ["stop", "--", dienst]), ct); }
    public async Task Neustart(string dienst, CancellationToken ct) { await Gehoert(ct); await Lauf(Compose("restart", "--", dienst), ct); }
    /// <summary>Container und Netze entfernen. Gespeicherte Daten nur mit <paramref name="daten"/>, und nie Speicher mit eigenem Namen oder von außerhalb: Die können auch andere Projekte benutzen.</summary>
    public async Task Entfernen(bool daten, CancellationToken ct)
    {
        await Gehoert(ct); if (!daten) { await Lauf(Compose("down"), ct); return; } var b = Wirksam(ordner)?.Buch; if (b is null || ServerCompose.Speicher(b, projekt).All(s => s.Eigen || b.Speicher.First(x => x.Name == s.Name).Extern)) { await Lauf(Compose("down", "--volumes"), ct); return; }
        var f = Path.Combine(ordner, $"compose.loeschen-{Guid.NewGuid():N}.yaml"); try { AtomicFile.WriteAllText(f, ServerCompose.Schreiben(ServerCompose.NurEigeneSpeicher(b), projekt)); await Lauf([.. motor.Davor, "compose", "-p", projekt, "-f", f, "down", "--volumes"], ct); } finally { File.Delete(f); }
    }
    /// <summary>Der Plan, mit dem Docker zuletzt gearbeitet hat: die compose.yaml im Projektordner, nicht das Dokument. null = noch nie geschrieben. Eine von Hand geänderte Datei wird nicht benutzt.</summary>
    public static (string Text, SvBuch Buch)? Wirksam(string ordner)
    {
        var f = Path.Combine(ordner, "compose.yaml"); if (!File.Exists(f)) return null; if (new FileInfo(f).LinkTarget is not null) throw new InvalidOperationException("Die compose.yaml im Projektordner ist eine Verknüpfung. Trendo arbeitet damit nicht."); var t = Text(f); var mf = Path.Combine(ordner, Merker);
        if (!File.Exists(mf) || MerkerLesen(mf).GetValueOrDefault("compose.yaml") != Sha(t)) throw new InvalidOperationException("Die compose.yaml im Projektordner wurde außerhalb von Trendo geändert. Es ist nichts passiert. Benenne die Datei um, dann schreibt Trendo den Plan aus dem Studio neu."); return (t, ServerCompose.Lesen(t).Buch);
    }
    public async Task<string> Protokoll(string dienst, CancellationToken ct) { var t = await Lauf(Compose("logs", "--no-color", "--no-log-prefix", "--tail", "300", "--", dienst), ct); return t.Length > 60_000 ? t[^60_000..] : t; }
    public async Task<List<SvLauf>> Stand(CancellationToken ct) => StandLesen(await Lauf(Compose("ps", "--all", "--format", "json"), ct));
    public async Task<List<SvLast>> Auslastung(IReadOnlyList<SvLauf> stand, CancellationToken ct) { var l = stand.Where(s => s.Zustand == "running" && s.Behaelter.Length > 0).Select(s => s.Behaelter).ToList(); return l.Count == 0 ? [] : LastLesen(await Lauf([.. motor.Davor, "stats", "--no-stream", "--format", "json", "--", .. l], ct)); }

    /// <summary>Docker liefert je Version eine JSON-Liste oder eine Zeile je Container; Meldungen dazwischen werden übersprungen.</summary>
    static IEnumerable<JsonObject> Objekte(string t)
    {
        t = t.Trim(); if (t.StartsWith('[')) { JsonNode? n = null; try { n = JsonNode.Parse(t); } catch (JsonException) { /* keine zusammenhängende Liste: unten zeilenweise */ } if (n is JsonArray a) return a.OfType<JsonObject>(); }
        return t.Split('\n').Select(z => z.Trim()).Where(z => z.StartsWith('{')).Select(z => { try { return JsonNode.Parse(z) as JsonObject; } catch (JsonException e) { throw new InvalidDataException("Die Antwort von Docker ist nicht lesbar.", e); } }).OfType<JsonObject>();
    }
    static string W(JsonObject o, params string[] k) => k.Select(x => o[x] is JsonValue v ? v.ToString() : "").FirstOrDefault(v => v.Length > 0) ?? "";
    public static List<SvLauf> StandLesen(string t) => [.. Objekte(t).Select(o => new SvLauf(W(o, "Service") is { Length: > 0 } s ? s : o["Labels"] is JsonObject lb ? W(lb, "com.docker.compose.service") : "", W(o, "State").ToLowerInvariant(), W(o, "Health") is { Length: > 0 } h ? h.ToLowerInvariant() : W(o, "Status").Contains("(healthy)", StringComparison.Ordinal) ? "healthy" : "", int.TryParse(W(o, "ExitCode"), out var c) ? c : 0, W(o, "Name") is { Length: > 0 } n ? n : o["Names"] is JsonArray { Count: > 0 } na ? na[0]!.ToString() : W(o, "ID"))).Where(x => x.Dienst.Length > 0)];
    public static List<SvLast> LastLesen(string t) => [.. Objekte(t).Select(o => new SvLast(W(o, "Name", "name"), W(o, "CPUPerc", "cpu_percent"), W(o, "MemUsage", "mem_usage"), W(o, "MemPerc", "mem_percent"), W(o, "NetIO", "net_io")))];

    // ---------------- Projektordner ----------------

    static string Sha(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)));
    static string Text(string f) => File.ReadAllText(f).Replace("\r\n", "\n");
    /// <summary>Schreibt die verwalteten Dateien. Eine außerhalb geänderte Datei wird nie überschrieben, eigene Dateien der Person auch nicht, Verknüpfungen werden nicht verfolgt.</summary>
    public static void Schreiben(string ordner, SvBuch b, string? projekt = null)
    {
        var dateien = ServerDatei.Dateien(b, projekt); Directory.CreateDirectory(ordner); var mf = Path.Combine(ordner, Merker); var alt = File.Exists(mf) ? MerkerLesen(mf) : []; foreach (var (p, _, _) in dateien) for (var t = Path.Combine(ordner, p); t.Length > ordner.Length; t = Path.GetDirectoryName(t)!) if (new FileInfo(t).LinkTarget is not null) throw new InvalidOperationException($"„{p}“ ist eine Verknüpfung. Trendo schreibt dort nicht hinein.");
        if (dateien.FirstOrDefault(x => x.Verwaltet && File.Exists(Path.Combine(ordner, x.Pfad)) && Text(Path.Combine(ordner, x.Pfad)) is var da && da != x.Text && alt.GetValueOrDefault(x.Pfad) != Sha(da)) is { Pfad: { } fremd }) throw new InvalidOperationException($"„{fremd}“ wurde außerhalb von Trendo geändert. Lies die Datei ein oder benenne sie um, Trendo überschreibt sie nicht.");
        foreach (var (p, text, v) in dateien) { var f = Path.Combine(ordner, p); Directory.CreateDirectory(Path.GetDirectoryName(f)!); if (v ? !File.Exists(f) || Text(f) != text : !File.Exists(f)) AtomicFile.WriteAllText(f, text); if (v) alt[p] = Sha(text); } AtomicFile.WriteAllText(mf, JsonSerializer.Serialize(alt));
    }
    static Dictionary<string, string> MerkerLesen(string f) { try { return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(f)) ?? []; } catch (JsonException e) { throw new InvalidDataException($"Die Datei {Merker} im Projektordner ist beschädigt. Benenne sie um und versuch es noch einmal.", e); } }
}
