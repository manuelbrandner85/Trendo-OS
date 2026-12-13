using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Buero;

/// <summary>T-0830: Ein Pfad auf einen anderen Rechner (\\rechner\freigabe\…) oder ein Gerät (\\.\…), der in einem Dokument steht. Schon die Frage, ob es die Datei gibt,
/// meldet Windows dort an und gibt die Anmeldedaten preis. Deshalb stehen solche Pfade nach dem Laden mit dem Wort <see cref="Marke"/> davor im Dokument: Kein Programm
/// kann sie so versehentlich öffnen, und wo sie angezeigt werden, sieht man, warum nichts kommt. Beim Speichern fällt die Marke wieder weg, die Datei bleibt, wie sie war.
/// Orte, die die Person selbst gewählt, hineingezogen, eingetippt oder freigegeben hat, gehen weiter (<see cref="Vertrauen"/>); das gilt je Rechner und Freigabe.
/// Verbundene Netzlaufwerke (Z:\…) zählen als eigener Ort: Dorthin hat sich die Person selbst angemeldet, ein fremdes Dokument kann keinen neuen Rechner nennen.</summary>
public static partial class Fremdpfad
{
    public const string Marke = "gesperrt: ";

    // „\\rechner…“ auch mit /, hinter Leerzeichen, Anführungszeichen oder „file:“; „\??\“ ist die Schreibweise des Windows-Kerns. „// Text“ mit Leerzeichen ist ein Kommentar, kein Pfad. „\\?\C:\…“ ist die Langform eines Pfads auf diesem PC.
    [GeneratedRegex("""^[\s"']*(?!\\\\\?\\[a-z]:\\)(?:(?:file:)?[\\/]{2}[^\\/\s"'][^\r\n]*|(?:file:)?[\\/]{4,}[^\\/\s][^\r\n]*|\\{3,}[^\\/\s][^\r\n]*|\\\?\?\\[^\r\n]*)\s*$""", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Form();

    /// <summary>Zeigt der Text auf einen anderen Rechner oder ein Gerät? Es wird nur der Text betrachtet, nie die Datei.</summary>
    public static bool IstFremd(string? text) => text is { Length: > 2 } && Form().IsMatch(text);

    /// <summary>„\\rechner\freigabe“, klein geschrieben – der Teil, für den eine Freigabe gilt. Leer bei Gerätepfaden und allem, was sich nicht eindeutig lesen lässt.</summary>
    public static string Ort(string? pfad)
    {
        var p = (pfad ?? "").Trim().Trim('"', '\'', ' ').Replace('/', '\\');
        if (p.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) p = p[5..];
        if (p.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) p = @"\\" + p[8..];
        if (!p.StartsWith(@"\\", StringComparison.Ordinal)) return "";
        var t = p[2..].Split('\\');
        return t.Length >= 2 && t[0] is not ("" or "." or "?") && t[1].Length > 0 && !t.Contains("..") ? $@"\\{t[0]}\{t[1]}".ToLowerInvariant() : "";
    }

    static readonly Lock s_schloss = new();
    static readonly HashSet<string> s_orte = new(StringComparer.OrdinalIgnoreCase);
    static readonly HashSet<string> s_texte = new(StringComparer.Ordinal); // selbst getippt, sieht aber nur aus wie ein Pfad („//Überschrift“): gilt bis zum Beenden
    static string? s_datei;

    /// <summary>Freigegebene Orte aus der eigenen Datei laden und dort weiterführen (Programmstart).</summary>
    public static void Laden(string datei)
    {
        lock (s_schloss)
        {
            s_datei = datei.Length > 0 ? datei : null; s_orte.Clear(); s_texte.Clear();
            try { if (File.Exists(datei)) foreach (var z in File.ReadAllLines(datei)) if (Ort(z) is { Length: > 0 } o) s_orte.Add(o); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // dann fragt Trendo noch einmal
        }
    }

    /// <summary>Die Person hat diesen Ort selbst gewählt. Pfade auf diesem PC ändern nichts.</summary>
    public static void Vertrauen(string? pfad)
    {
        if (Ort(pfad) is not { Length: > 0 } o)
        {
            if (pfad?.Trim() is { Length: > 2 } t && t.TrimStart('\\', '/').IndexOfAny(['\\', '/']) < 0 && IstFremd(t)) lock (s_schloss) s_texte.Add(t);
            return;
        }
        lock (s_schloss)
        {
            if (!s_orte.Add(o) || s_datei is null) return;
            try { AtomicFile.WriteAllText(s_datei, string.Join('\n', s_orte.Order(StringComparer.OrdinalIgnoreCase))); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } // gilt dann nur bis zum Beenden
        }
    }
    static bool Vertraut(string p) { var o = Ort(p); lock (s_schloss) return o.Length > 0 ? s_orte.Contains(o) : s_texte.Contains(p.Trim()); }

    /// <summary>Warum Trendo diesen Pfad aus einem Dokument nicht öffnet (ganzer Satz) – oder null.</summary>
    public static string? Grund(string? pfad)
    {
        var p = Ohne(pfad ?? "");
        return !IstFremd(p) || Vertraut(p) ? null
            : "Die Datei liegt nicht auf diesem PC, sondern auf einem anderen Rechner im Netz. Trendo öffnet sie nicht von selbst, weil der Pfad aus einem Dokument stammt. Wähle die Datei selbst aus, dann geht es.";
    }

    /// <summary>Wie <see cref="File.Exists"/>, für Pfade aus Dokumenten: ein gesperrter Ort wird gar nicht erst gefragt.</summary>
    public static bool Da(string? pfad) => Grund(pfad) is null && File.Exists(pfad);
    /// <summary>Wie <see cref="Directory.Exists"/>, für Pfade aus Dokumenten.</summary>
    public static bool OrdnerDa(string? pfad) => Grund(pfad) is null && Directory.Exists(pfad);
    /// <summary>Pfad zum Öffnen – oder eine verständliche Meldung.</summary>
    public static string Pruefen(string pfad) => Grund(pfad) is { } g ? throw new InvalidDataException(g) : pfad;

    /// <summary>Pfad so, wie er in der Datei steht.</summary>
    public static string Ohne(string text) => text.StartsWith(Marke, StringComparison.Ordinal) && IstFremd(text[Marke.Length..]) ? text[Marke.Length..] : text;

    /// <summary>Alle Texte eines Dokuments durchgehen: Fremdes bekommt die Marke, inzwischen Freigegebenes verliert sie. Liefert die gesperrten Pfade und ob sich etwas geändert hat.</summary>
    public static (List<string> Pfade, bool Neu) Sperren(JsonNode? wurzel)
    {
        var l = new List<string>(); var neu = Gehen(wurzel, s => { var roh = Ohne(s); if (!IstFremd(roh) || Vertraut(roh)) return roh; l.Add(roh); return Marke + roh; }); return (l, neu);
    }
    /// <summary>Für die Datei: ohne Marken.</summary>
    public static void Freilegen(JsonNode? wurzel) => Gehen(wurzel, Ohne);

    static bool Gehen(JsonNode? wurzel, Func<string, string> neu)
    {
        var anders = false;
        var offen = new Stack<(JsonNode, string)>(); if (wurzel is JsonObject or JsonArray) offen.Push((wurzel, ""));
        while (offen.TryPop(out var x))
        {
            var (n, name) = x;
            if (n is JsonObject o)
            {
                List<(string, string)>? tausch = null;
                foreach (var (k, v) in o) if (v is JsonObject or JsonArray) offen.Push((v, k)); else if (Text(v) is { } s && !Rohdaten(k, s) && neu(s) is var t && t != s) (tausch ??= []).Add((k, t));
                foreach (var (k, t) in tausch ?? []) { o[k] = t; anders = true; }
            }
            else if (n is JsonArray a)
                for (var i = 0; i < a.Count; i++) if (a[i] is JsonObject or JsonArray) offen.Push((a[i]!, name)); else if (Text(a[i]) is { } s && !Rohdaten(name, s) && neu(s) is var t && t != s) { a[i] = t; anders = true; }
        }
        return anders;
        // Töne und Bilder im Dokument (Base64) können mit „//“ anfangen. Diese Felder werden nur entschlüsselt, nie als Datei geöffnet.
        static bool Rohdaten(string feld, string s) => feld is "daten" or "png" or "symbol" && s.Length % 4 == 0 && Convert.TryFromBase64String(s, new byte[s.Length / 4 * 3], out _);
        static string? Text(JsonNode? v) => v is JsonValue x && x.TryGetValue<string>(out var s) ? s : null;
    }

    /// <summary>Kann im JSON-Text überhaupt ein solcher Pfad stehen? Spart bei gewöhnlichen Dokumenten den Durchgang.</summary>
    public static bool Moeglich(string json) => json.Contains(@"\\\\", StringComparison.Ordinal) || json.Contains("//", StringComparison.Ordinal) || json.Contains(@"\\??", StringComparison.Ordinal) || json.Contains(@"/\\", StringComparison.Ordinal) || json.Contains(@"\\/", StringComparison.Ordinal);
}
