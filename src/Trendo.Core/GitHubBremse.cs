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

    /// <summary>Wartezeit laut GitHub: <c>Retry-After</c> (Sekunden oder HTTP-Datum), sonst <c>x-ratelimit-reset</c> (Unix-Sekunden).</summary>
    public static TimeSpan? Wartezeit(Func<string, string?> header, DateTimeOffset jetzt)
    {
        if (header("retry-after") is { Length: > 0 } ra)
        {
            if (long.TryParse(ra.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var s)) return TimeSpan.FromSeconds(Math.Max(0, s));
            if (DateTimeOffset.TryParse(ra.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)) return d > jetzt ? d - jetzt : TimeSpan.Zero;
        }
        if (header("x-ratelimit-reset") is { Length: > 0 } rs && long.TryParse(rs.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var unix))
        {
            var d = DateTimeOffset.FromUnixTimeSeconds(unix);
            return d > jetzt ? d - jetzt : TimeSpan.Zero;
        }
        return null;
    }

    /// <summary>Verständliche Meldung mit Wartezeit (auf volle Minuten aufgerundet, mindestens 1).</summary>
    public static string Meldung(TimeSpan? warten)
    {
        const string Grund = "GitHub bremst gerade die Anfragen ohne Anmeldung.";
        if (warten is not { } w) return Grund + " Versuch es in ein paar Minuten noch mal – mit GitHub-Anmeldung gilt eine höhere Grenze.";
        var min = Math.Max(1, (int)Math.Ceiling(w.TotalMinutes));
        return Grund + (min == 1 ? " Versuch es in einer Minute noch mal." : $" Versuch es in {min} Minuten noch mal.") + " Mit GitHub-Anmeldung gilt eine höhere Grenze.";
    }
}
