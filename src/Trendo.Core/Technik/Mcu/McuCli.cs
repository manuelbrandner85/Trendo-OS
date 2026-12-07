using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Technik.Mcu;

public sealed record CliAntwort(int Code, string Aus, string Fehler);
public sealed record McuAnschluss(string Port, string Board, string Fqbn);
public sealed record McuBau(bool Ok, string Meldung, long Flash, long FlashMax, long Ram, long RamMax, List<string> Fehler);

/// <summary>Zugang zu arduino-cli. Tests setzen einen Ersatz ein; echte Boards und Ports berührt nur die Person.</summary>
public interface IMcuSystem
{
    Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default);
}

/// <summary>arduino-cli (GPL-3.0) als getrenntes Programm. Eigener Datenordner, keine Nutzungsdaten, nie mit Shell.</summary>
public sealed class ArduinoCli(string exe, string daten) : IMcuSystem
{
    public async Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(daten);
        var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = daten, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["ARDUINO_DIRECTORIES_DATA"] = Path.Combine(daten, "data"); psi.Environment["ARDUINO_DIRECTORIES_DOWNLOADS"] = Path.Combine(daten, "staging"); psi.Environment["ARDUINO_DIRECTORIES_USER"] = Path.Combine(daten, "user");
        psi.Environment["ARDUINO_BUILD_CACHE_PATH"] = Path.Combine(daten, "cache"); psi.Environment["ARDUINO_METRICS_ENABLED"] = "false"; psi.Environment["ARDUINO_UPDATER_ENABLE_NOTIFICATION"] = "false";
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("arduino-cli ließ sich nicht starten.");
        using var ende = CancellationTokenSource.CreateLinkedTokenSource(ct); ende.CancelAfter(zeit);
        async Task<string> Lies(StreamReader r, bool melden)
        {
            var sb = new StringBuilder();
            while (await r.ReadLineAsync(ende.Token) is { } l) { if (sb.Length < 4_000_000) sb.Append(l).Append('\n'); if (melden) zeile?.Invoke(l); }
            return sb.ToString();
        }
        try
        {
            var aus = Lies(p.StandardOutput, true); var err = Lies(p.StandardError, false);
            await Task.WhenAll(aus, err); await p.WaitForExitAsync(ende.Token);
            return new(p.ExitCode, await aus, await err);
        }
        catch (OperationCanceledException)
        {
            if (!p.HasExited) p.Kill(entireProcessTree: true);
            if (ct.IsCancellationRequested) return new(-1, "", "abgebrochen");
            throw new TimeoutException($"arduino-cli hat nach {zeit.TotalMinutes:0} Minuten nicht geantwortet und wurde beendet.");
        }
    }
}

/// <summary>T-0823b: Aufrufe von arduino-cli 1.6 bauen und Antworten lesen. Doku: docs.arduino.cc/arduino-cli, Abruf 07.12.2026.</summary>
public static class McuCli
{
    static List<string> Mit(McuBoard b, params string[] a) { return b.PaketUrl.Length > 0 ? ["--additional-urls", b.PaketUrl, .. a] : [.. a]; }
    public static List<string> Uebersetzen(McuBoard b, string ordner, string bau) => Mit(b, "compile", "--fqbn", b.Fqbn, "--build-path", bau, "--json", ordner);
    public static List<string> Hochladen(McuBoard b, string ordner, string bau, string port) => Mit(b, "upload", "--fqbn", b.Fqbn, "--port", Port(port), "--input-dir", bau, ordner);
    public static List<string> Anschluesse() => ["board", "list", "--json"];
    public static List<string> Monitor(string port, int baud) => ["monitor", "--port", Port(port), "--config", "baudrate=" + baud.ToString(System.Globalization.CultureInfo.InvariantCulture), "--quiet"];
    public static List<string> PaketListe(McuBoard b) => Mit(b, "core", "list", "--json");
    /// <summary>Board-Paket laden. --skip-post-install: keine Treiber und keine Verwalterrechte.</summary>
    public static List<string>[] PaketLaden(McuBoard b) => [Mit(b, "core", "update-index"), Mit(b, "core", "install", b.Paket, "--skip-post-install")];
    public static List<string> BibliothekLaden(string name) => Mcu.BibliothekOk(name) ? ["lib", "install", name] : throw new ArgumentException("Der Name der Bibliothek ist ungültig.");

    /// <summary>Nur echte Anschlussnamen (COM3, /dev/ttyUSB0) – nie ein Schalter oder Netzwerkziel.</summary>
    public static string Port(string p) => System.Text.RegularExpressions.Regex.IsMatch(p ?? "", @"^(COM[0-9]{1,3}|/dev/(tty|cu)[A-Za-z0-9._-]{1,40})\z") ? p! : throw new ArgumentException("Dieser Anschluss ist ungültig. Such die Boards neu und wähl einen aus der Liste.");

    static JsonNode? Parse(string s) { try { return JsonNode.Parse(s); } catch (JsonException) { return null; } }

    public static List<McuAnschluss> AnschluesseLesen(CliAntwort a)
    {
        if (a.Code != 0 || Parse(a.Aus) is not JsonObject o) throw new InvalidOperationException("arduino-cli konnte die Anschlüsse nicht lesen. " + Kurz(a.Fehler));
        var r = new List<McuAnschluss>();
        foreach (var d in (o["detected_ports"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (d["port"] is not JsonObject po || (string?)po["protocol"] != "serial" || (string?)po["address"] is not { } adr) continue;
            var m = (d["matching_boards"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault(); r.Add(new(adr, (string?)m?["name"] ?? "Unbekanntes Board", (string?)m?["fqbn"] ?? ""));
        }
        return r;
    }

    public static bool PaketDa(McuBoard b, CliAntwort a) => Parse(a.Aus) is JsonObject o && (o["platforms"] as JsonArray ?? []).OfType<JsonObject>().Any(x => (string?)x["id"] == b.Paket && (string?)x["installed_version"] is { Length: > 0 });

    public static McuBau BauLesen(CliAntwort a, string ordner)
    {
        var o = Parse(a.Aus) as JsonObject; long f = 0, fm = 0, r = 0, rm = 0;
        foreach (var s in ((o?["builder_result"] as JsonObject)?["executable_sections_size"] as JsonArray ?? []).OfType<JsonObject>())
        { long Z(string k) => (long?)s[k] ?? 0; if ((string?)s["name"] == "text") { f = Z("size"); fm = Z("max_size"); } else if ((string?)s["name"] == "data") { r = Z("size"); rm = Z("max_size"); } }
        var err = ((string?)o?["compiler_err"] ?? "") + "\n" + ((string?)o?["error"] ?? "") + "\n" + a.Fehler; err = err.Replace(ordner + Path.DirectorySeparatorChar, "").Replace(ordner, "");
        var zeilen = err.Split('\n').Select(x => x.Trim()).Where(x => x.Contains("error:", StringComparison.OrdinalIgnoreCase) || x.Contains("No such file", StringComparison.OrdinalIgnoreCase)).Distinct().Take(20).ToList();
        var ok = a.Code == 0 && (bool?)o?["success"] == true;
        if (!ok && zeilen.Count == 0) zeilen.Add(Kurz(err));
        return new(ok, ok ? $"Übersetzt: {f:N0} von {fm:N0} Byte Programmspeicher" + (rm > 0 ? $", {r:N0} von {rm:N0} Byte Arbeitsspeicher." : ".") : "Der Sketch hat Fehler.", f, fm, r, rm, ok ? [] : zeilen);
    }

    public static string Kurz(string s) { s = string.Join(' ', (s ?? "").Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)); return s.Length > 300 ? s[..300] + " …" : s; }

    /// <summary>Sketch in einem eigenen Arbeitsordner übersetzen und auf Wunsch mit dem fertigen Programm weitermachen (hochladen). Der Ordner samt Zugangsdaten wird immer gelöscht.</summary>
    public static async Task<(McuBau Bau, T? Danach)> BauenAsync<T>(IMcuSystem sys, McuProjekt p, string name, IReadOnlyDictionary<string, string> geheim, string temp, Func<string, string, Task<T>>? danach = null)
    {
        var b = McuBoards.Von(p.Board); var wurzel = Path.Combine(temp, "trendo-mcu-" + Guid.NewGuid().ToString("N")[..12]); string ordner = Path.Combine(wurzel, name), bau = Path.Combine(wurzel, "bau");
        Directory.CreateDirectory(ordner); Directory.CreateDirectory(bau);
        try
        {
            foreach (var (n, inhalt) in Mcu.Ordner(p, name).Where(x => x.Name != Mcu.ProjektDatei)) File.WriteAllText(Path.Combine(ordner, n), n == McuGeheim.Datei ? McuGeheim.Inhalt(geheim) : inhalt, new UTF8Encoding(false));
            var r = BauLesen(await sys.LaufAsync(Uebersetzen(b, ordner, bau), TimeSpan.FromMinutes(10)), ordner); r = r with { Fehler = [.. r.Fehler.Select(x => McuGeheim.Schwaerzen(x, geheim.Values))] };
            return (r, r.Ok && danach is not null ? await danach(ordner, bau) : default);
        }
        finally { Directory.Delete(wurzel, true); }
    }
}
