using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Programs;

/// <summary>T-0829f4: Doppelte Schlüssel in JSON. System.Text.Json nimmt sie erst an und wirft später beim Zugriff eine englische Meldung.
/// Deshalb: beim Laden gilt der letzte Wert (<see cref="Lesen"/>), beim Schreiben lehnt Trendo sie ab (<see cref="Finden(string)"/>).</summary>
public static class JsonDoppelt
{
    static readonly JsonDocumentOptions Streng = new() { AllowDuplicateProperties = false };

    public static string Meldung(string name) => $"„{name}“ steht doppelt in derselben Gruppe. Jeder Name darf nur einmal vorkommen. Es wurde nichts geändert.";

    /// <summary>Text lesen. Kommt ein Schlüssel mehrfach vor, gilt der letzte Wert, auch verschachtelt.</summary>
    public static JsonNode? Lesen(string json)
    {
        try { return JsonNode.Parse(json, documentOptions: Streng); }
        catch (JsonException) { using var d = JsonDocument.Parse(json); return Bauen(d.RootElement); } // wirklich ungültiges JSON wirft hier noch einmal
    }

    /// <summary>T-0829f5: Wo im Text der Fehler steckt, auf Deutsch. .NET zählt ab 0 und in Bytes; hier zählen Zeile und Stelle ab 1 und in Zeichen, wie man sie im Feld sieht.</summary>
    public static string Fehlerstelle(string json, JsonException ex)
    {
        if (json.Trim().Length == 0) return "Das Feld ist leer.";
        var zeile = (int)(ex.LineNumber ?? 0); var von = 0; for (var i = 0; i < zeile && json.IndexOf('\n', von) is >= 0 and var n; i++) von = n + 1;
        var rest = ex.BytePositionInLine ?? 0; var at = von; var stelle = 1;
        foreach (var r in json.AsSpan(von).EnumerateRunes()) { if (rest <= 0) break; rest -= r.Utf8SequenceLength; at += r.Utf16SequenceLength; stelle++; }
        return at >= json.TrimEnd().Length ? "Der Text hört mittendrin auf. Am Ende fehlt eine Klammer oder ein Anführungszeichen."
            : $"Der Fehler steht in Zeile {zeile + 1}, Stelle {stelle}. Oft fehlt dort oder kurz davor ein Komma, ein Anführungszeichen oder eine Klammer.";
    }

    static JsonNode? Bauen(JsonElement e)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object: var o = new JsonObject(); foreach (var p in e.EnumerateObject()) o[p.Name] = Bauen(p.Value); return o;
            case JsonValueKind.Array: var a = new JsonArray(); foreach (var x in e.EnumerateArray()) a.Add(Bauen(x)); return a;
            case JsonValueKind.Null: return null;
            default: return JsonValue.Create(e.Clone());
        }
    }

    /// <summary>Erster doppelter Schlüssel oder null. Ungültiges JSON wirft <see cref="JsonException"/>.</summary>
    public static string? Finden(string json) { using var d = JsonDocument.Parse(json); return Suche(d.RootElement); }
    public static string? Finden(JsonNode? n) => n is JsonObject or JsonArray ? Finden(n.ToJsonString()) : null;

    static string? Suche(JsonElement e)
    {
        if (e.ValueKind == JsonValueKind.Array) { foreach (var x in e.EnumerateArray()) if (Suche(x) is { } n) return n; }
        else if (e.ValueKind == JsonValueKind.Object) { var da = new HashSet<string>(StringComparer.Ordinal); foreach (var p in e.EnumerateObject()) if (!da.Add(p.Name)) return p.Name; else if (Suche(p.Value) is { } n) return n; }
        return null;
    }
}
