using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Technik.Mcu;

public sealed record CliAntwort(int Code, string Aus, string Fehler);
public sealed record McuAnschluss(string Port, string Board, string Fqbn);
public sealed record McuBau(bool Ok, string Meldung, long Flash, long FlashMax, long Ram, long RamMax, List<string> Fehler)
{
    /// <summary>Satz, wenn der Arbeitsordner nach dem Lauf nicht ganz weg ist; sonst leer.</summary>
    public string Rest { get; init; } = "";
}

/// <summary>Zugang zu arduino-cli. Tests setzen einen Ersatz ein; echte Boards und Ports berührt nur die Person.</summary>
public interface IMcuSystem
{
    Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default);
}

/// <summary>arduino-cli (GPL-3.0) als getrenntes Programm. Eigener Datenordner, keine Nutzungsdaten, nie mit Shell.</summary>
public sealed class ArduinoCli(string exe, string daten) : IMcuSystem
{
    public const string StartFehler = "arduino-cli ließ sich nicht starten. Vielleicht ist die Datei beschädigt oder ein Virenschutz hält sie auf. Richte es mit „arduino-cli einrichten …“ neu ein.";

    public async Task<CliAntwort> LaufAsync(IReadOnlyList<string> args, TimeSpan zeit, Action<string>? zeile = null, CancellationToken ct = default)
    {
        Directory.CreateDirectory(daten);
        var psi = new ProcessStartInfo(exe) { RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = daten, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.Environment["ARDUINO_DIRECTORIES_DATA"] = Path.Combine(daten, "data"); psi.Environment["ARDUINO_DIRECTORIES_DOWNLOADS"] = Path.Combine(daten, "staging"); psi.Environment["ARDUINO_DIRECTORIES_USER"] = Path.Combine(daten, "user");
        psi.Environment["ARDUINO_BUILD_CACHE_PATH"] = Path.Combine(daten, "cache"); psi.Environment["ARDUINO_METRICS_ENABLED"] = "false"; psi.Environment["ARDUINO_UPDATER_ENABLE_NOTIFICATION"] = "false";
        Process? start;
        try { start = Process.Start(psi); }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or PlatformNotSupportedException) { throw new InvalidOperationException(StartFehler, e); }
        using var p = start ?? throw new InvalidOperationException(StartFehler);
        using var ende = CancellationTokenSource.CreateLinkedTokenSource(ct); ende.CancelAfter(zeit);
        try
        {
            var aus = McuCli.LiesAsync(p.StandardOutput, zeile, ende.Token); var err = McuCli.LiesAsync(p.StandardError, null, ende.Token);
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
    public const int MaxZeile = 1000;

    /// <summary>Ausgabe in Blöcken lesen. Ohne <paramref name="zeile"/> bis 4 Mio. Zeichen sammeln; mit (serieller Monitor) nur die letzten Zeichen behalten und jede Zeile melden,
    /// nach <see cref="MaxZeile"/> Zeichen auch ohne Zeilenende – ein Board, das nie umbricht, füllt sonst den Speicher.</summary>
    public static async Task<string> LiesAsync(TextReader r, Action<string>? zeile, CancellationToken ct = default)
    {
        var sb = new StringBuilder(); var l = new StringBuilder(); var block = new char[4096]; var cr = false; int n;
        while ((n = await r.ReadAsync(block.AsMemory(), ct)) > 0)
        {
            if (zeile is null) { sb.Append(block, 0, Math.Min(n, Math.Max(0, 4_000_000 - sb.Length))); continue; }
            sb.Append(block, 0, n); if (sb.Length > 8192) sb.Remove(0, sb.Length - 4096);
            for (var i = 0; i < n; i++)
            {
                var c = block[i]; if (c == '\n' && cr) { cr = false; continue; }
                cr = c == '\r'; if (c is not ('\r' or '\n')) l.Append(c);
                if (c is '\r' or '\n' || l.Length >= MaxZeile) { zeile(l.ToString()); l.Clear(); }
            }
        }
        if (l.Length > 0) zeile!(l.ToString());
        return sb.ToString();
    }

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

    /// <summary>Sketch in einem eigenen Arbeitsordner übersetzen und auf Wunsch mit dem fertigen Programm weitermachen (hochladen). Der Ordner samt Zugangsdaten wird danach gelöscht; klappt das nicht, steht es in <see cref="McuBau.Rest"/>.</summary>
    public static async Task<(McuBau Bau, T? Danach)> BauenAsync<T>(IMcuSystem sys, McuProjekt p, string name, IReadOnlyDictionary<string, string> geheim, string temp, Func<string, string, Task<T>>? danach = null)
    {
        AltesAufraeumen(temp); McuBau? r = null; T? ergebnis = default; var rest = "";
        var b = McuBoards.Von(p.Board); var wurzel = Path.Combine(temp, "trendo-mcu-" + Guid.NewGuid().ToString("N")[..12]); string ordner = Path.Combine(wurzel, name), bau = Path.Combine(wurzel, "bau");
        lock (Aktiv) Aktiv.Add(wurzel);
        try
        {
            Directory.CreateDirectory(wurzel); File.WriteAllText(Path.Combine(wurzel, Marke), new JsonObject { ["kennung"] = Kennung, ["ordner"] = Path.GetFileName(wurzel), ["pid"] = Environment.ProcessId, ["start"] = Startzeit(Environment.ProcessId) }.ToJsonString());
            Directory.CreateDirectory(ordner); Directory.CreateDirectory(bau);
            foreach (var (n, inhalt) in Mcu.Ordner(p, name).Where(x => x.Name != Mcu.ProjektDatei)) File.WriteAllText(Path.Combine(ordner, n), n == McuGeheim.Datei ? McuGeheim.Inhalt(geheim) : inhalt, new UTF8Encoding(false));
            r = BauLesen(await sys.LaufAsync(Uebersetzen(b, ordner, bau), TimeSpan.FromMinutes(10)), ordner); r = r with { Fehler = [.. r.Fehler.Select(x => McuGeheim.Schwaerzen(x, geheim.Values))] };
            if (r.Ok && danach is not null) ergebnis = await danach(ordner, bau);
        }
        finally
        {
            // Ein Löschfehler darf weder das Ergebnis noch einen echten Fehler verdecken
            for (var i = 0; i < 5 && !Loeschen(wurzel); i++) await Task.Delay(150);
            if (Directory.Exists(wurzel)) rest = (File.Exists(Path.Combine(ordner, McuGeheim.Datei)) ? " Achtung: Der Arbeitsordner mit deinen Zugangsdaten ist gerade gesperrt" : " Der Arbeitsordner ist gerade gesperrt") + " und liegt noch im Temp-Ordner. Trendo löscht ihn beim nächsten Übersetzen.";
            lock (Aktiv) Aktiv.Remove(wurzel);
        }
        return (r! with { Rest = rest }, ergebnis);
    }

    // ---------------- Arbeitsordner aufräumen ----------------

    const string Marke = "trendo-arbeitsordner.json", Kennung = "trendo-mcu-arbeitsordner";
    static readonly HashSet<string> Aktiv = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Startzeit eines laufenden Prozesses, 0 = läuft nicht, -1 = nicht lesbar.</summary>
    static long Startzeit(int pid)
    {
        try { using var p = Process.GetProcessById(pid); return p.StartTime.ToUniversalTime().Ticks; }
        catch (ArgumentException) { return 0; }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException) { return -1; }
    }

    /// <summary>Zugangsdaten zuerst, die Marke zuletzt: Bleibt etwas liegen, erkennt Trendo den Ordner später wieder als eigenen.</summary>
    static bool Loeschen(string wurzel)
    {
        try
        {
            if (!Directory.Exists(wurzel)) return true;
            var w = new DirectoryInfo(wurzel); if (Verknuepft(w)) { w.Delete(); return true; }
            foreach (var f in w.GetDirectories().Where(d => !Verknuepft(d)).Select(d => Path.Combine(d.FullName, McuGeheim.Datei)).Where(File.Exists)) File.Delete(f);
            foreach (var d in w.GetDirectories()) Weg(d);
            foreach (var f in w.GetFiles().OrderBy(f => f.Name == Marke)) f.Delete();
            w.Delete(); return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    }

    static bool Verknuepft(FileSystemInfo f) => (f.Attributes & FileAttributes.ReparsePoint) != 0;
    /// <summary>Löscht einen Ordner. Von einer Verknüpfung verschwindet nur sie selbst, nie das, worauf sie zeigt.</summary>
    static void Weg(DirectoryInfo d)
    {
        if (!Verknuepft(d)) { foreach (var f in d.GetFiles()) f.Delete(); foreach (var u in d.GetDirectories()) Weg(u); }
        d.Delete();
    }

    /// <summary>Liegen gebliebene eigene Arbeitsordner löschen: nur mit passendem Namen und gültiger Marke, keine Verknüpfungen, und nur wenn das Trendo, das sie angelegt hat, nicht mehr damit arbeitet.</summary>
    public static int AltesAufraeumen(string temp)
    {
        var n = 0;
        foreach (var d in Directory.Exists(temp) ? Directory.GetDirectories(temp, "trendo-mcu-*") : [])
        {
            if (!System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(d), @"^trendo-mcu-[0-9a-f]{12}\z")) continue;
            lock (Aktiv) if (Aktiv.Contains(d)) continue;
            try
            {
                var f = new FileInfo(Path.Combine(d, Marke)); if ((File.GetAttributes(d) & FileAttributes.ReparsePoint) != 0 || !f.Exists || f.Length > 1000 || (f.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (Parse(File.ReadAllText(f.FullName)) is not JsonObject o || o["kennung"]?.ToString() != Kennung || o["ordner"]?.ToString() != Path.GetFileName(d) || !int.TryParse(o["pid"]?.ToString(), out var pid) || !long.TryParse(o["start"]?.ToString(), out var start)) continue;
                if (pid != Environment.ProcessId && Startzeit(pid) is var jetzt && (jetzt == -1 || jetzt != 0 && (start <= 0 || jetzt == start))) continue; // läuft noch oder nicht sicher
                if (Loeschen(d)) n++;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { continue; /* gerade gesperrt: beim nächsten Mal */ }
        }
        return n;
    }
}
