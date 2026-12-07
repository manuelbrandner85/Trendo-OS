using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Sys.Geraete;

// ===================== T-0821b (Etappe 0.9.139 „System“): Geräte & Verbindung =====================
// Gemeinsame Bausteine der Studios Bluetooth (STUDIO-BLUETOOTH-01), Drucker & Scanner (STUDIO-PRINTSCAN-01) und Fernzugriff (STUDIO-REMOTE-01).
// Regel der Etappe: Lesen ist frei. Jede Änderung am System läuft als Plan mit genauer Liste → Vorschau → Ja-Knopf, wo möglich mit Rückweg.
// Kinderprofile und Nicht-Verwalter ändern nichts am System (Rechte-Kern wie in T-0764: Permission.ManageSoftware).
// Was Administratorrechte bräuchte, sagt Trendo ehrlich und öffnet den Windows-eigenen Weg (Einstellungsseite) – kein stilles Hochstufen, kein eigener Dienst.
// Die Systemschicht steht hinter Schnittstellen (IBluetoothSystem, IDruckSystem, IFernSystem); Tests nutzen Test-Ersatz und berühren das echte System nie.

/// <summary>Ein geplanter Eingriff ins System: was genau passiert (Schritte), wie man es zurücknimmt, ob Windows Verwalterrechte verlangt,
/// und welche Windows-Seite es ohne Trendo erledigt. Die Oberfläche zeigt den Plan als Vorschau; erst „Ja, ausführen“ startet ihn.</summary>
public sealed record SysPlan(string Art, string Titel, IReadOnlyList<string> Schritte, string Rueckweg, bool BrauchtVerwalter = false, string? WindowsWeg = null, string Ziel = "")
{
    /// <summary>Text der Vorschau (für Zustimmungskarte, Protokoll und Bildschirmleser).</summary>
    public string Vorschau() => Titel + ": " + string.Join(" · ", Schritte) + (Rueckweg.Length > 0 ? " · Rückweg: " + Rueckweg : "") + (BrauchtVerwalter ? " · Braucht Verwalterrechte – Trendo macht das nicht still." : "");
}

/// <summary>Ergebnis eines Eingriffs: geklappt, Satz für die Person, und ob Windows Verwalterrechte verlangt hat (dann gibt es den Windows-Weg).</summary>
public sealed record SysErgebnis(bool Ok, string Meldung, bool VerwalterNoetig = false);

/// <summary>Rechte für Systemänderungen (T-0764: wie <c>CanManageSoftware</c>). Lesen dürfen alle; ändern nur Erwachsene.</summary>
public static class GeraeteRechte
{
    public const string NurErwachseneSystem = "Geräte koppeln und schalten, Drucker umstellen, drucken, scannen, Mikrocontroller beschreiben oder mitlesen und Fernverbindungen starten kann nur ein Erwachsenen-Profil. Ansehen geht weiter. Es wurde nichts geändert.";

    public static bool DarfAendern(Principal p) => Rbac.Has(p, Permission.ManageSoftware);

    /// <summary>Wirft <see cref="UnauthorizedAccessException"/> mit verständlichem Satz und schreibt „rbac.denied“ ins Protokoll, wenn die Person nichts ändern darf.</summary>
    public static void Pruefen(Principal p, string was, AuditLog? audit)
    {
        if (DarfAendern(p)) return;
        audit?.Append(p.Name, "rbac.denied", "User fehlt ManageSoftware: system " + Einzeilig(was, 120));
        throw new UnauthorizedAccessException(NurErwachseneSystem);
    }

    /// <summary>Text einzeilig und kurz – für Protokoll, Dateiköpfe und Meldungen (CR, LF und Steuerzeichen werden entfernt).</summary>
    public static string Einzeilig(string? s, int max = 200)
    {
        var sb = new StringBuilder();
        foreach (var c in s ?? "") sb.Append(char.IsControl(c) ? ' ' : c);
        var t = sb.ToString().Trim();
        return t.Length > max ? t[..max] : t;
    }
}

/// <summary>Zeitangaben der Geräte-Studios: immer mit Zeitzone (ISO 8601 mit Abstand zu UTC), damit Sommer- und Winterzeit eindeutig bleiben.</summary>
public static class GeraeteZeit
{
    /// <summary>Tests: „jetzt“ festlegen. null = Uhr des Rechners.</summary>
    public static Func<DateTimeOffset>? Uhr { get; set; }
    public static DateTimeOffset Jetzt => Uhr?.Invoke() ?? DateTimeOffset.Now;
    public static string Iso(DateTimeOffset t) => t.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    public static string JetztIso() => Iso(Jetzt);
    public static DateTimeOffset? Lesen(string? s) =>
        DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var t) ? t : null;
    /// <summary>Zeit für die Anzeige in Ortszeit, mit Zonenabstand („06.12.2026 14:05 (+01:00)“).</summary>
    public static string Text(string? iso) => Lesen(iso) is { } t ? t.ToLocalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + " (" + t.ToLocalTime().ToString("zzz", CultureInfo.InvariantCulture) + ")" : "–";
}

/// <summary>Eintrag im Protokoll eines Geräte-Dokuments (was wann geplant, bestätigt, ausgeführt oder abgelehnt wurde).</summary>
public sealed class GeraeteEintrag
{
    public string Zeit { get; set; } = "";
    public string Text { get; set; } = "";
}

/// <summary>JSON-Hilfe (camelCase) wie <see cref="Business.BizJson"/>: unpassende Daten werfen eine verständliche Ausnahme statt still leer zu werden –
/// die Programm-Hülle öffnet die Datei dann nicht und überschreibt sie nicht (T-0820k K5).</summary>
public static class GeraeteJson
{
    public static JsonObject To<T>(T value) => Business.BizJson.To(value);
    public static T From<T>(JsonNode? n) where T : new() => Business.BizJson.From<T>(n);

    /// <summary>Protokoll ergänzen (höchstens 300 Einträge, älteste fallen weg).</summary>
    public static void Protokoll(List<GeraeteEintrag> log, string text)
    {
        log.Add(new GeraeteEintrag { Zeit = GeraeteZeit.JetztIso(), Text = GeraeteRechte.Einzeilig(text, 400) });
        if (log.Count > 300) log.RemoveRange(0, log.Count - 300);
    }
}

/// <summary>Windows PowerShell für die Systemschicht: Skript als -EncodedCommand (keine Anführungszeichen-Fallen), WinRT-Brücke geladen.
/// Werte, die ins Skript kommen, laufen vorher durch eine strenge Prüfung und werden nur in einfachen Anführungszeichen eingesetzt.</summary>
public static class GeraetePs
{
    /// <summary>Lädt die Brücke zu WinRT (ohne sie fehlt in Windows PowerShell 5.1 <c>System.WindowsRuntimeSystemExtensions</c>).</summary>
    public const string WinRtVorspann =
        """
        $ErrorActionPreference = 'Stop'
        Add-Type -AssemblyName System.Runtime.WindowsRuntime
        function Await($op, $type) {
          $asTask = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' })[0]
          $task = $asTask.MakeGenericMethod($type).Invoke($null, @($op)); $task.Wait() | Out-Null; $task.Result
        }

        """;

    /// <summary>Windows PowerShell 5.1 schreibt in der OEM-Codepage (850), gelesen wird je nach Umgebung als UTF-8 –
    /// aus „läuft“ wurde im Echtlauf „l?uft“ (Ersatzzeichen), Drucker- und Gerätenamen mit Umlauten wären ebenso verstümmelt.
    /// Darum gibt jedes Skript nur ASCII aus: Zeichen über 126 werden als \uXXXX geschrieben (gültiges JSON, in <see cref="Zeilen"/> zurückgewandelt).</summary>
    public const string AsciiFilter = "filter Trendo-Ascii { $s = [string]$_; $b = New-Object System.Text.StringBuilder; foreach ($c in $s.ToCharArray()) { if ([int]$c -gt 126) { [void]$b.Append('\\u' + ([int]$c).ToString('x4')) } else { [void]$b.Append($c) } }; $b.ToString() }\n";

    public static string Verpackt(string script) => AsciiFilter + "& {\n" + script + "\n} | Trendo-Ascii\n";

    public static (string File, string Args) Befehl(string script) =>
        ("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(Verpackt(script))));

    public static string Entschluesselt(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\\u([0-9a-fA-F]{4})", m => ((char)Convert.ToInt32(m.Groups[1].Value, 16)).ToString());

    /// <summary>Wert für ein PowerShell-Skript, ohne ihn je als Skripttext einzusetzen: UTF-16LE als Base64, im Skript decodiert.
    /// Sicherheitsbefund 06.12.2026: PowerShell wertet auch ‘ ’ ‚ ‛ als einfaches Anführungszeichen – das frühere Verdoppeln von ' ließ einen
    /// Druckernamen wie „x’; Remove-Item …; ’“ aus dem Text ausbrechen. Base64 enthält keine Anführungszeichen, $ oder `; Steuerzeichen bleiben verboten.</summary>
    public static string Literal(string s)
    {
        if (s.Any(char.IsControl)) throw new ArgumentException("Der Wert enthält Steuerzeichen.");
        return "([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('" + Convert.ToBase64String(Encoding.Unicode.GetBytes(s)) + "')))";
    }

    /// <summary>JSON-Zeilen aus der Ausgabe lesen (alles andere – Warnungen, leere Zeilen – wird übersprungen, Fehlerzeilen „ERR …“ gesammelt).</summary>
    public static (List<JsonElement> Zeilen, List<string> Fehler) Zeilen(string output)
    {
        var l = new List<JsonElement>(); var f = new List<string>();
        foreach (var raw in (output ?? "").Split('\n'))
        {
            var t = raw.Trim();
            if (t.StartsWith("ERR ", StringComparison.Ordinal)) { f.Add(GeraeteRechte.Einzeilig(Entschluesselt(t[4..]), 300)); continue; }
            if (!t.StartsWith('{')) continue;
            try { using var doc = JsonDocument.Parse(t); l.Add(doc.RootElement.Clone()); }
            catch (JsonException e) { f.Add("Unlesbare Zeile der Windows-Abfrage: " + e.Message); }
        }
        return (l, f);
    }

    public static string Str(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : e.TryGetProperty(name, out var w) && w.ValueKind is JsonValueKind.Number ? w.GetRawText() : "";
    public static bool Bool(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
    public static int? Int(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;
    public static long? Long(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt64(out var n) ? n : null;
}

/// <summary>Zahlen mit richtiger Einzahl und Mehrzahl („1 Seite“, „2 Seiten“) statt „Seite(n)“.</summary>
public static class GeraeteText
{
    public static string Anzahl(int n, string eins, string mehr) => $"{n} {(n == 1 ? eins : mehr)}";
}

/// <summary>Kleine CSV-Hilfe für Importe (Felder in Anführungszeichen, verdoppelte Anführungszeichen, Komma oder Semikolon).</summary>
public static class GeraeteCsv
{
    public static List<string> Feld(string line, char sep)
    {
        var r = new List<string>(); var sb = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (ch == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; }
            else if (ch == sep && !q) { r.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(ch);
        }
        r.Add(sb.ToString());
        return r;
    }

    /// <summary>Trennzeichen raten: Semikolon (deutsches Excel) oder Komma.</summary>
    public static char Trenner(string kopf) => kopf.Count(c => c == ';') > kopf.Count(c => c == ',') ? ';' : ',';
}
