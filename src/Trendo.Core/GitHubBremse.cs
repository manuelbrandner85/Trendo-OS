using System.Globalization;

namespace Trendo.Core;

/// <summary>T-0807: GitHub bremst Anfragen ohne Anmeldung (60 je Stunde, dazu eine Bremse für kurze Spitzen). Erkennbar an HTTP 429 oder 403 mit
/// <c>x-ratelimit-remaining: 0</c>, <c>Retry-After</c> oder dem Hinweis „rate limit“ in der Antwort. Andere 403 (z. B. gesperrt, verboten) sind
/// keine Bremse. Die Wartezeit kommt aus <c>Retry-After</c> (Sekunden oder Datum) bzw. <c>x-ratelimit-reset</c> (Unix-Zeit).
/// Erbt von <see cref="InvalidOperationException"/>, damit bestehende Fehlerbehandlungen die Meldung unverändert zeigen.</summary>
public sealed class GitHubBremseException(string message, TimeSpan? warten) : InvalidOperationException(message)
{
    /// <summary>Wie lange GitHub nach eigener Angabe bremst (null: keine Angabe).</summary>
    public TimeSpan? Warten { get; } = warten;
}

public static class GitHubBremse
{
    /// <summary>Ist die Antwort die GitHub-Bremse? <paramref name="header"/>: Kopfzeile nach Name (ohne Groß-/Kleinschreibung) oder null.</summary>
    public static bool Ist(int status, Func<string, string?> header, string? body)
    {
        if (status == 429) return true;
        if (status != 403) return false;
        if (header("x-ratelimit-remaining") is { } rest && rest.Trim() == "0") return true;
        if (header("retry-after") is { Length: > 0 }) return true;
        return body is not null && body.Contains("rate limit", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Längste Wartezeit, die Trendo nennt (T-0807 Gegenprüfung: unsinnige Angaben wie 99999999999999 s warfen bzw. ergaben „2147483647 Minuten“).</summary>
    public static readonly TimeSpan MaxWarten = TimeSpan.FromHours(24);

    static TimeSpan Klemmen(double sekunden) => TimeSpan.FromSeconds(Math.Clamp(sekunden, 0, MaxWarten.TotalSeconds));

    /// <summary>Nur Ziffern (ohne Vorzeichen, Punkt, Leerzeichen)? Dann eine Sekundenzahl – zu große werden auf <see cref="MaxWarten"/> geklemmt.</summary>
    static bool Ganzzahl(string t, out double wert)
    {
        wert = 0;
        if (t.Length == 0 || !t.All(char.IsAsciiDigit)) return false;
        wert = long.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var l) ? l : double.MaxValue;
        return true;
    }

    /// <summary>Wartezeit laut GitHub, 0 s bis <see cref="MaxWarten"/>: <c>Retry-After</c> als Sekunden (nur Ziffern) oder als HTTP-Datum (RFC 1123, z. B.
    /// „Wed, 02 Dec 2026 10:05:00 GMT“), sonst <c>x-ratelimit-reset</c> (Unix-Sekunden). Andere Angaben (z. B. „1.5“, „-5“) gelten als keine Angabe.</summary>
    public static TimeSpan? Wartezeit(Func<string, string?> header, DateTimeOffset jetzt)
    {
        if (header("retry-after")?.Trim() is { Length: > 0 } ra)
        {
            if (Ganzzahl(ra, out var s)) return Klemmen(s);
            if (DateTimeOffset.TryParseExact(ra, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)) return Klemmen((d - jetzt).TotalSeconds);
        }
        if (header("x-ratelimit-reset")?.Trim() is { Length: > 0 } rs && Ganzzahl(rs, out var unix))
            return Klemmen(unix - jetzt.ToUnixTimeSeconds()); // ohne FromUnixTimeSeconds: kein Überlauf bei unsinnigen Werten
        return null;
    }

    /// <summary>Verständliche Meldung mit Wartezeit (auf volle Minuten aufgerundet, mindestens 1).</summary>
    public static string Meldung(TimeSpan? warten)
    {
        const string Grund = "GitHub bremst gerade die Anfragen ohne Anmeldung.";
        if (warten is not { } w) return Grund + " Versuch es in ein paar Minuten noch mal – mit GitHub-Anmeldung gilt eine höhere Grenze.";
        var min = Math.Max(1, (int)Math.Ceiling(Math.Min(w.TotalMinutes, MaxWarten.TotalMinutes)));
        return Grund + (min == 1 ? " Versuch es in einer Minute noch mal." : $" Versuch es in {min} Minuten noch mal.") + " Mit GitHub-Anmeldung gilt eine höhere Grenze.";
    }
}
