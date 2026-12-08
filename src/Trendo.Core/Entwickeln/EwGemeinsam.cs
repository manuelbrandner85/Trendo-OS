using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln;

/// <summary>T-0825a: Text sicher in Quelltext und Einstellungsdateien schreiben. Jede Sprache hat ihre eigene Regel, nichts wird nur angehängt.</summary>
public static class EwText
{
    /// <summary>Halbe Ersatzzeichen (kaputter Text) durch das Ersatzzeichen tauschen, damit jede Datei gültiges UTF-8 bleibt.</summary>
    public static string Heil(string t) { if (!t.Any(char.IsSurrogate)) return t; var s = new StringBuilder(); foreach (var r in t.EnumerateRunes()) s.Append(r.ToString()); return s.ToString(); }

    /// <summary>Steuerzeichen, Zeilentrenner und Zeichen, die die Leserichtung umdrehen. Sie stehen im Quelltext nie roh (sonst lässt sich Code verstecken, Rust lehnt sie ab).</summary>
    static bool Heikel(char c) => char.IsControl(c) || c is '\u2028' or '\u2029' or '\ufeff' or '\u061c' or '\u200e' or '\u200f' or (>= '\u202a' and <= '\u202e') or (>= '\u2066' and <= '\u2069');

    static string Maske(string t, Func<char, string> heikel, string extra = "")
    {
        var s = new StringBuilder("\"");
        foreach (var c in Heil(t)) s.Append(c switch { '"' => "\\\"", '\\' => "\\\\", '\n' => "\\n", '\r' => "\\r", '\t' => "\\t", _ when Heikel(c) => heikel(c), _ when extra.Contains(c) => "\\" + c, _ => c.ToString() });
        return s.Append('"').ToString();
    }
    static string U4(char c) => "\\u" + ((int)c).ToString("x4", CultureInfo.InvariantCulture);
    public static string CSharp(string t) => Maske(t, U4);
    public static string Python(string t) => Maske(t, U4);
    public static string Rust(string t) => Maske(t, c => $"\\u{{{(int)c:x}}}");
    public static string Toml(string t) => Maske(t, U4);
    /// <summary>JavaScript: auch „&lt;/script&gt;“ und „&lt;!--“ bleiben harmlos, falls der Code je in einer Seite landet.</summary>
    public static string Js(string t) => Maske(t, U4).Replace("</", "<\\/", StringComparison.Ordinal).Replace("<!--", "<\\!--", StringComparison.Ordinal);
    /// <summary>Zeichenkette für GDScript und plugin.cfg von Godot.</summary>
    public static string Godot(string t) => Maske(t, U4);
    public static string Xml(string t) => System.Security.SecurityElement.Escape(new string([.. Heil(t).Where(c => c is '\n' or '\t' || !char.IsControl(c) && c is not ('\ufffe' or '\uffff'))]));
    /// <summary>Text in einer Projektdatei für MSBuild (csproj, props). Dort leiten $ @ % Ausdrücke ein, die beim Bauen ausgeführt werden. Prozentzeichen machen daraus wieder Text.</summary>
    public static string MsBuild(string t) => Xml(string.Concat(t.Select(c => "%$@();*?'".Contains(c) ? "%" + ((int)c).ToString("X2", CultureInfo.InvariantCulture) : c.ToString())));
    /// <summary>Text für Markdown: eine Zeile, ohne Formatierung und ohne HTML.</summary>
    public static string Markdown(string t) => Regex.Replace(Heil(t).ReplaceLineEndings(" "), @"[\\`*_{}\[\]<>#|~!]", m => "\\" + m.Value);
    public static string PowerShell(string t) => "'" + Regex.Replace(Heil(t).ReplaceLineEndings(" "), "['‘’‚‛]", m => m.Value + m.Value) + "'";
    public static string Bash(string t) => "'" + Heil(t).ReplaceLineEndings(" ").Replace("'", "'\\''", StringComparison.Ordinal) + "'";

    static readonly string[] Geraete = ["con", "prn", "aux", "nul", "com0", "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9", "lpt0", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9"];
    public static bool Geraetename(string n) => Geraete.Contains(n.Split('.')[0].Trim().ToLowerInvariant());
    /// <summary>Version mit drei Teilen, wie sie Setups, Cargo, VS Code und Obsidian verlangen.</summary>
    public static bool Version(string v) => Regex.IsMatch(v, @"^(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})\z");

    /// <summary>Kennung aus einem freien Namen: „Grüße & mehr“ wird „gruesse-mehr“.</summary>
    public static string Kennung(string name, char strich = '-', string sonst = "projekt")
    {
        var s = Heil(name).ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss").Normalize(NormalizationForm.FormD);
        s = Regex.Replace(Regex.Replace(s, @"\p{Mn}", ""), "[^a-z0-9]+", strich.ToString()).Trim(strich);
        if (s.Length > 40) s = s[..40].Trim(strich);
        return s.Length == 0 || !char.IsAsciiLetter(s[0]) || Geraetename(s) ? (sonst + strich + s).Trim(strich) : s;
    }

    /// <summary>Teilt eine eingegebene Zeile in Wörter. "…" und '…' halten Wörter zusammen, \" steht für ein Anführungszeichen. Es läuft nie eine Shell mit.</summary>
    public static string[] Woerter(string zeile)
    {
        if (zeile.Any(c => char.IsControl(c) && c is not ('\t' or '\r' or '\n'))) throw new ArgumentException("Im Aufruf steht ein unsichtbares Steuerzeichen. Schreib ihn neu."); var l = new List<string>(); var s = new StringBuilder(); var offen = '\0'; var da = false;
        for (var i = 0; i < zeile.Length; i++)
        {
            var c = zeile[i];
            if (c == '\\' && offen != '\'' && i + 1 < zeile.Length && zeile[i + 1] == '"') { s.Append('"'); da = true; i++; }
            else if (offen != 0) { if (c == offen) offen = '\0'; else s.Append(c); }
            else if (c is '"' or '\'') { offen = c; da = true; }
            else if (char.IsWhiteSpace(c)) { if (da) { l.Add(s.ToString()); s.Clear(); da = false; } }
            else { s.Append(c); da = true; }
        }
        if (offen != 0) throw new ArgumentException("Im Aufruf fehlt ein schließendes Anführungszeichen.");
        if (da) l.Add(s.ToString()); return [.. l];
    }
}

/// <summary>T-0825a: ein gestartetes Programm mit getrennter Ausgabe, Zeitlimit und Obergrenze. Immer Argumentliste, nie eine Shell. Alle Unterprozesse enden mit.</summary>
public static class EwProzess
{
    public sealed record Ergebnis(int Exit, string Aus, string Fehler, bool ZeitUm, bool Gekuerzt, TimeSpan Dauer) { public bool Ok => Exit == 0 && !ZeitUm; public string Alles => (Aus + "\n" + Fehler).Trim(); }

    /// <param name="fenster">Programm mit eigenem Fenster: sichtbar starten.</param>
    /// <param name="gestartet">Meldet die Prozessnummer.</param>
    public static async Task<Ergebnis> Lauf(string exe, IEnumerable<string> args, string ordner, TimeSpan zeit, CancellationToken ct, IReadOnlyDictionary<string, string?>? umgebung = null, int maxZeichen = 400_000, bool fenster = false, Action<int>? gestartet = null)
    {
        var psi = new ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = !fenster, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = ordner, StandardOutputEncoding = new UTF8Encoding(false), StandardErrorEncoding = new UTF8Encoding(false) };
        // NUL beendet einen Text für Windows: Das gestartete Programm sähe etwas anderes, als vorher geprüft wurde
        foreach (var a in args) psi.ArgumentList.Add(a.Any(c => char.IsControl(c) && c is not ('\t' or '\r' or '\n')) ? throw new ArgumentException("Im Aufruf steht ein unsichtbares Steuerzeichen. Nichts gestartet.") : a);
        foreach (var (k, v) in umgebung ?? new Dictionary<string, string?>()) if (v is null) psi.Environment.Remove(k); else psi.Environment[k] = v;
        var uhr = Stopwatch.StartNew(); using var job = new ProcessJob(); Process p;
        try { p = Process.Start(psi) ?? throw new InvalidOperationException("Das Programm ließ sich nicht starten."); }
        catch (Win32Exception e) { throw new InvalidOperationException($"„{Path.GetFileName(exe)}“ ließ sich nicht starten: {e.Message}", e); }
        using (p)
        {
            job.Add(p); gestartet?.Invoke(p.Id);
            try { p.StandardInput.Close(); } catch (IOException) { /* schon beendet */ }
            var zuViel = false;
            string Lesen(StreamReader r)
            {
                var s = new StringBuilder(); var b = new char[8192];
                try { int n; while ((n = r.Read(b, 0, b.Length)) > 0) { var platz = maxZeichen - s.Length; if (platz > 0) s.Append(b, 0, Math.Min(n, platz)); if (n > platz) zuViel = true; } } catch (Exception e) when (e is IOException or ObjectDisposedException) { /* Prozess beendet */ }
                return s.ToString();
            }
            var lesen = new[] { p.StandardOutput, p.StandardError }.Select(r => Task.Factory.StartNew(() => Lesen(r), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
            using var grenze = CancellationTokenSource.CreateLinkedTokenSource(ct); grenze.CancelAfter(zeit); var zeitUm = false;
            try { await p.WaitForExitAsync(grenze.Token).ConfigureAwait(false); }
            catch (OperationCanceledException)
            {
                zeitUm = !ct.IsCancellationRequested; job.Dispose(); try { p.Kill(true); } catch (Exception e) when (e is InvalidOperationException or Win32Exception or NotSupportedException) { /* schon beendet */ }
                await p.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10), CancellationToken.None).ConfigureAwait(false);
            }
            var exit = p.ExitCode; job.Dispose(); // was das Programm selbst noch gestartet hat, endet hier
            var fertig = Task.WhenAll(lesen); await Task.WhenAny(fertig, Task.Delay(10_000, CancellationToken.None)).ConfigureAwait(false); ct.ThrowIfCancellationRequested();
            string T(int i) => lesen[i].IsCompletedSuccessfully ? lesen[i].Result : ""; return new(exit, T(0), T(1), zeitUm, zuViel, uhr.Elapsed);
        }
    }
}

/// <summary>T-0825a: Projekte als Sammlung von Dateien: in einen Ordner oder ein ZIP schreiben. Pfade bleiben immer im Ziel.</summary>
public static class EwDateien
{
    public static string Unter(string ordner, string rel)
    {
        if (rel.Length is 0 or > 200 || rel.Contains('\\') || rel.Contains(':') || rel.Split('/').Any(t => t.Length == 0 || t is "." or ".." || t.EndsWith(' ') || t.EndsWith('.') || EwText.Geraetename(t) || t.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)) throw new InvalidDataException($"„{rel}“ ist kein gültiger Dateiname im Projekt.");
        return Path.Combine(ordner, rel.Replace('/', Path.DirectorySeparatorChar));
    }
    /// <summary>Alle Dateien eines Ordners. Verknüpfungen und zu viele Dateien sind ein Fehler, nie ein stilles Weglassen.</summary>
    public static List<string> Liste(string ordner, int max)
    {
        var l = new List<string>(); var offen = new Stack<string>([ordner]); while (offen.TryPop(out var o)) foreach (var e in new DirectoryInfo(o).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
        {
            if (e.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new InvalidOperationException($"„{e.Name}“ ist eine Verknüpfung. Damit arbeitet Trendo hier nicht."); if (e is DirectoryInfo) offen.Push(e.FullName); else l.Add(e.FullName); if (l.Count > max || offen.Count > 10_000) throw new InvalidOperationException($"Im Übungsordner liegen mehr als {max} Dateien. Leer ihn zuerst.");
        }
        return l;
    }
    public static void Ordner(string ordner, IReadOnlyDictionary<string, string> dateien) { foreach (var (n, t) in dateien) { var f = Unter(ordner, n); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, t, new UTF8Encoding(false)); } }
    public static byte[] Zip(IEnumerable<(string Name, byte[] Inhalt)> dateien, string wurzel = "")
    {
        using var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true)) foreach (var (n, b) in dateien) { Unter("x", n); var e = z.CreateEntry(wurzel.Length == 0 ? n : wurzel + "/" + n, CompressionLevel.Optimal); e.LastWriteTime = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); using var s = e.Open(); s.Write(b); }
        return m.ToArray();
    }
    public static byte[] Zip(IReadOnlyDictionary<string, string> dateien, string wurzel = "") => Zip(dateien.Select(d => (d.Key, Encoding.UTF8.GetBytes(d.Value))), wurzel);
}

/// <summary>T-0825a: Fremder Code ist gefährlich. Trendo merkt sich die Stände, die auf diesem PC entstanden sind (nur Prüfsummen). Ein Projekt, dessen Stand hier nie zu sehen war, baut und startet erst nach einem Ja der Person.</summary>
public sealed class EwVertrauen(string datei)
{
    const int Max = 20_000; readonly Lock _schloss = new(); HashSet<string>? _da;
    /// <summary>Nur diese Felder zählen nicht: Sie wählen aus, was zu sehen ist, und ändern nichts an dem, was gebaut oder gestartet wird.</summary>
    static readonly HashSet<string> NurAnsicht = ["ansicht", "aktivBefehl", "aktivTeil", "aktivSchritt", "aktivFall", "aktivDatei"];
    public static string Stand(string studio, JsonObject d)
    {
        var o = new JsonObject(); foreach (var (k, v) in d.OrderBy(x => x.Key, StringComparer.Ordinal)) if (!NurAnsicht.Contains(k)) o[k] = v?.DeepClone();
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(studio + "\n" + o.ToJsonString())));
    }
    HashSet<string> Da { get { if (_da is null) { _da = []; try { if (File.Exists(datei)) foreach (var z in File.ReadLines(datei).Where(z => z.Length == 64).TakeLast(Max)) _da.Add(z); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* unlesbar: lieber einmal mehr fragen */ } } return _da; } }
    public bool Kennt(string stand) { lock (_schloss) return Da.Contains(stand); }
    public void Merken(string stand)
    {
        lock (_schloss)
        {
            if (!Da.Add(stand)) return; try { Directory.CreateDirectory(Path.GetDirectoryName(datei)!); if (Da.Count > Max + 2000) { _da = [.. Da.TakeLast(Max)]; File.WriteAllLines(datei, _da); } else File.AppendAllText(datei, stand + "\n"); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* nur Merkhilfe: ohne sie fragt Trendo später noch einmal */ }
        }
    }
}
