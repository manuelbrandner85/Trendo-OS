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

    /// <summary>Text ohne Leerraum, Anführungszeichen und „file:“ außen herum.</summary>
    static string Kern(string text, out bool file)
    {
        char[] rand = [' ', '\t', '\r', '\n', '\u00A0', '"', '\'', '“', '”', '„', '‚', '‘', '’', '«', '»']; file = false;
        var p = text.Trim(rand); if (p.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) { file = true; p = p[5..].Trim(rand); } return p;
    }
    static bool Kernform(string p) => p.StartsWith(@"\??\", StringComparison.Ordinal);
    /// <summary>Wird der Text als Pfad benutzt, zählt jede Form, die <see cref="Business.SichererPfad.Netz"/> kennt. „\\?\C:\…“ ist die Langform eines Pfads auf diesem PC.</summary>
    static bool AlsPfadFremd(string text) { var p = Kern(text, out var file); return (Business.SichererPfad.Netz(p) || Kernform(p)) && !Langform().IsMatch(p) && !(file && Laufwerk().IsMatch(p)); }
    [GeneratedRegex(@"^\\\\\?\\[a-z]:\\", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Langform();
    [GeneratedRegex(@"^[\\/]*[a-z]:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Laufwerk();

    /// <summary>Zeigt der Text auf einen anderen Rechner oder ein Gerät? Es wird nur der Text betrachtet, nie die Datei. Ein Text, der nur mit „//“ anfängt („//TODO Einkaufen“, „//---“), ist kein Pfad:
    /// Bei Schrägstrichen gehört hinter den Rechnernamen noch ein Trenner.</summary>
    public static bool IstFremd(string? text)
    {
        if (text is not { Length: > 2 } || !AlsPfadFremd(text)) return false;
        var p = Kern(text, out _); if (p.AsSpan().IndexOfAny('\r', '\n') >= 0) return false;
        if (Geraet(p)) return true;
        var rest = p.TrimStart('\\', '/'); var i = rest.AsSpan().IndexOfAny('\\', '/'); var rechner = i < 0 ? rest : rest[..i];
        if (!rechner.Any(char.IsLetterOrDigit)) return false;
        return (i >= 0 || !p.StartsWith("//", StringComparison.Ordinal)) && (!rechner.Any(char.IsWhiteSpace) || Datei(p));
    }
    static bool Geraet(string p) => Kernform(p) || p.TrimStart('\\', '/') is ['.' or '?', '\\' or '/', ..];
    static bool Datei(string p) => Dateiarten.Contains(System.IO.Path.GetExtension(p));
    static readonly HashSet<string> Dateiarten = new(StringComparer.OrdinalIgnoreCase) { ".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif", ".svg", ".tif", ".tiff", ".ico", ".heic", ".avif", ".wav", ".mp3", ".ogg", ".flac", ".m4a", ".opus", ".mid",
        ".mp4", ".mov", ".mkv", ".webm", ".avi", ".pdf", ".docx", ".xlsx", ".pptx", ".odt", ".ods", ".csv", ".txt", ".md", ".json", ".xml", ".tdoc", ".zip", ".glb", ".gltf", ".obj", ".stl", ".3mf", ".ply", ".las", ".xyz", ".fbx", ".blend", ".ttf", ".otf", ".exe", ".msi", ".bat", ".cmd", ".ps1", ".lnk", ".url", ".dll" };

    /// <summary>Felder, in die nur geschrieben und aus denen nie eine Datei geöffnet wird. Dort ist „//cdn…/a.js“ Text; gesperrt wird nur der vollständige Pfad einer Datei.</summary>
    static bool Textfeld(string feld) => Textfelder.Contains(feld) || Textenden.Any(e => feld.EndsWith(e, StringComparison.OrdinalIgnoreCase));
    static readonly string[] Textenden = ["text", "titel", "title", "notiz", "notizen", "kommentar", "beschreibung", "hinweis"];
    static readonly HashSet<string> Textfelder = new(StringComparer.OrdinalIgnoreCase) { "note", "notes", "comment", "description", "subtitle", "tagline", "logline", "inhalt", "code", "css", "html", "js", "lua", "skript", "script", "gcode", "zeilen", "lines", "aufgabe", "aufgaben", "task",
        "was", "frage", "antwort", "antworten", "question", "answer", "problem", "idea", "ideas", "idee", "ideen", "thema", "topic", "betreff", "anschreiben", "nachricht", "message", "prompt", "eingabe", "erklaerung", "stichwoerter", "tags", "schlagwoerter", "zweck", "motif", "zusammenfassung" };
    /// <summary>T-0830d: Felder für Webadressen. „//cdn.beispiel.de/a.png“ ist dort eine Adresse ohne „https:“ und bleibt Text: Solche Felder gehen nur an den Browser (<c>LaunchWeb</c> lässt nur http und https zu),
    /// nie als Datei auf. Der Rechner muss wie im Web einen Punkt im Namen haben, und hinter dem Namen darf keine Windows-Freigabe stehen.</summary>
    static bool Webadresse(string feld, string s) => (Webfelder.Contains(feld) || feld.EndsWith("Url", StringComparison.Ordinal)) && Webform().IsMatch(s.Trim());
    static readonly HashSet<string> Webfelder = new(StringComparer.OrdinalIgnoreCase) { "url", "link", "website", "webseite", "homepage", "adresse", "webadresse", "href" };
    [GeneratedRegex(@"^//(?![\d.]+(?:[:/]|$))[a-z0-9-]+(?:\.[a-z0-9-]+)*\.[a-z]{2,}(?::\d+)?(?:[/?#](?![a-z]\$)[^\\]*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex Webform();
    /// <summary>Was in einem Feld dieses Namens gesperrt wird.</summary>
    static bool Sperrt(string feld, string s) => !Webadresse(feld, s) && SperrtAlsPfad(feld, s);
    static bool SperrtAlsPfad(string feld, string s) => Textfeld(feld) ? IstFremd(s) && Kern(s, out _) is var p && (Geraet(p) || Datei(p)) : IstFremd(s);

    /// <summary>„\\rechner\freigabe“, klein geschrieben – der Teil, für den eine Freigabe gilt. Leer bei Gerätepfaden und allem, was sich nicht eindeutig lesen lässt.</summary>
    public static string Ort(string? pfad)
    {
        var p = Kern(pfad ?? "", out _).Replace('/', '\\');
        if (p.StartsWith(@"\\\", StringComparison.Ordinal)) p = @"\\" + p.TrimStart('\\'); // „///rechner“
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
        return !AlsPfadFremd(p) || Vertraut(p) ? null
            : "Die Datei liegt nicht auf diesem PC, sondern auf einem anderen Rechner im Netz. Trendo öffnet sie nicht von selbst, weil der Pfad aus einem Dokument stammt. Wähle die Datei selbst aus, dann geht es.";
    }

    /// <summary>Wie <see cref="File.Exists"/>, für Pfade aus Dokumenten: ein gesperrter Ort wird gar nicht erst gefragt.</summary>
    public static bool Da(string? pfad) => Grund(pfad) is null && File.Exists(pfad);
    /// <summary>Wie <see cref="Directory.Exists"/>, für Pfade aus Dokumenten.</summary>
    public static bool OrdnerDa(string? pfad) => Grund(pfad) is null && Directory.Exists(pfad);
    /// <summary>Pfad zum Öffnen – oder eine verständliche Meldung.</summary>
    public static string Pruefen(string pfad) => Grund(pfad) is { } g ? throw new InvalidDataException(g) : pfad;

    /// <summary>Pfad so, wie er in der Datei steht.</summary>
    public static string Ohne(string text) => text.StartsWith(Marke, StringComparison.Ordinal) && AlsPfadFremd(text[Marke.Length..]) ? text[Marke.Length..] : text;

    /// <summary>Alle Texte eines Dokuments durchgehen: Fremdes bekommt die Marke, inzwischen Freigegebenes verliert sie. Liefert die gesperrten Pfade und ob sich etwas geändert hat.</summary>
    public static (List<string> Pfade, bool Neu) Sperren(JsonNode? wurzel)
    {
        var l = new List<string>(); var neu = Gehen(wurzel, (feld, s) => { var roh = Ohne(s); if (!Sperrt(feld, roh) || Vertraut(roh)) return roh; l.Add(roh); return Marke + roh; }); return (l, neu);
    }
    /// <summary>Für die Datei: ohne Marken.</summary>
    public static void Freilegen(JsonNode? wurzel) => Gehen(wurzel, (_, s) => Ohne(s));

    static bool Gehen(JsonNode? wurzel, Func<string, string, string> neu)
    {
        var anders = false;
        var offen = new Stack<(JsonNode, string)>(); if (wurzel is JsonObject or JsonArray) offen.Push((wurzel, ""));
        while (offen.TryPop(out var x))
        {
            var (n, name) = x;
            if (n is JsonObject o)
            {
                List<(string, string)>? tausch = null;
                foreach (var (k, v) in o) if (v is JsonObject or JsonArray) offen.Push((v, k)); else if (Text(v) is { } s && !Rohdaten(k, s) && neu(k, s) is var t && t != s) (tausch ??= []).Add((k, t));
                foreach (var (k, t) in tausch ?? []) { o[k] = t; anders = true; }
            }
            else if (n is JsonArray a)
                for (var i = 0; i < a.Count; i++) if (a[i] is JsonObject or JsonArray) offen.Push((a[i]!, name)); else if (Text(a[i]) is { } s && !Rohdaten(name, s) && neu(name, s) is var t && t != s) { a[i] = t; anders = true; }
        }
        return anders;
        // Töne und Bilder im Dokument (Base64) können mit „//“ anfangen. Diese Felder werden nur entschlüsselt, nie als Datei geöffnet.
        static bool Rohdaten(string feld, string s) => feld is "daten" or "png" or "symbol" && s.Length % 4 == 0 && Convert.TryFromBase64String(s, new byte[s.Length / 4 * 3], out _);
        static string? Text(JsonNode? v) => v is JsonValue x && x.TryGetValue<string>(out var s) ? s : null;
    }

    /// <summary>Beginnt im JSON-Text irgendein Text mit zwei Trennern (auch hinter Leerraum, Anführungszeichen oder „file:“ und in jeder Maskierung)? Spart bei gewöhnlichen Dokumenten den Durchgang; „https://“ zählt nicht.</summary>
    public static bool Moeglich(string json)
    {
        var alles = json.AsSpan(); int ab = 0, nein = -1;
        while (alles[ab..].IndexOfAny(Trenner) is >= 0 and var i)
        {
            var treffer = ab + i; if (AmAnfang(alles[..treffer], nein)) return true;
            nein = treffer; ab = treffer + 2;
        }
        return false;
    }
    static readonly System.Buffers.SearchValues<string> Trenner = System.Buffers.SearchValues.Create(["//", @"\\", @"\/", @"/", @"\"], StringComparison.OrdinalIgnoreCase);
    /// <summary>Steht vor der Stelle bis zum Beginn des JSON-Texts nur Beiwerk? <paramref name="nein"/>: eine frühere Stelle, für die das schon nicht galt.</summary>
    static bool AmAnfang(ReadOnlySpan<char> davor, int nein)
    {
        while (davor.Length > 0 && davor.Length > nein)
        {
            var c = davor[^1]; var maskiert = davor.Length > 1 && davor[^2] == '\\';
            if (c == '"') { if (!maskiert) return true; davor = davor[..^2]; }
            else if (maskiert && c is 't' or 'n' or 'r') davor = davor[..^2];
            else if (davor.Length > 5 && davor[^6] == '\\' && davor[^5] == 'u') davor = davor[..^6];
            else if (char.IsWhiteSpace(c) || "/\\'“”„‚‘’«»".Contains(c)) davor = davor[..^1];
            else if (davor.EndsWith("file:", StringComparison.OrdinalIgnoreCase)) davor = davor[..^5];
            else if (davor.EndsWith(Marke.AsSpan().TrimEnd(), StringComparison.Ordinal)) davor = davor[..^(Marke.Length - 1)];
            else return false;
        }
        return false;
    }
}
