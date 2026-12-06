using System.Globalization;
using System.Text.RegularExpressions;

namespace Trendo.Core.Sys.Aufraeumen;

/// <summary>T-0821a (Etappe 0.9.139 „System“): Rechte für Änderungen am System in den Studios „Speicher aufräumen“ und „Autostart aufräumen“.
/// Lesen ist frei; jede Änderung (Dateien in den Papierkorb, Autostart aus- oder einschalten, Wiederherstellen) braucht ein Erwachsenen-Profil
/// (<see cref="Permission.ManageSoftware"/> wie in T-0764). Ein Kinderprofil ändert nichts – auch mit „Ja“ nicht.</summary>
public static class SystemRechte
{
    public const string NurErwachseneSystem = "Änderungen am System (Dateien in den Papierkorb legen, Autostart aus- oder einschalten) macht nur ein Erwachsenen-Profil. Es wurde nichts geändert.";

    /// <summary>Darf diese Person das System ändern?</summary>
    public static bool Darf(Principal by) => Rbac.Has(by, Permission.ManageSoftware);

    /// <summary>Prüfung vor jeder Änderung. Ohne Recht: Protokolleintrag „rbac.denied“ und <see cref="UnauthorizedAccessException"/> mit verständlichem Satz.</summary>
    public static void Pruefen(Principal by, string was, AuditLog? audit = null)
    {
        if (Darf(by)) return;
        audit?.Append(by.Name, "rbac.denied", $"{by.Role} fehlt {Permission.ManageSoftware}: {was}");
        throw new UnauthorizedAccessException(NurErwachseneSystem);
    }
}

/// <summary>T-0821a: Zeitangaben der System-Studios immer mit Zeitzone (ISO 8601 mit Versatz, z. B. „2026-10-25T02:30:00+02:00“) –
/// so bleibt die Reihenfolge auch über die Zeitumstellung eindeutig (die doppelte Stunde im Oktober).</summary>
public static class SysZeit
{
    public static string Iso(DateTimeOffset t) => t.ToString("yyyy-MM-dd'T'HH:mm:ssK", CultureInfo.InvariantCulture);
    public static DateTimeOffset? Lesen(string? s) =>
        DateTimeOffset.TryParse((s ?? "").Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var t) ? t : null;
    /// <summary>Anzeige in Ortszeit mit Versatz, damit die doppelte Stunde unterscheidbar ist („25.10.2026 02:30 (+02:00)“).</summary>
    public static string Text(DateTimeOffset t) { var l = t.ToLocalTime(); return l.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) + $" ({l:zzz})"; }
    public static string TextOf(string? iso) => Lesen(iso) is { } t ? Text(t) : (iso ?? "");
}

/// <summary>T-0821a (Sicherheitsprüfung): Text, der an eine KI geht (lokal oder Claude), wird vorher geschwärzt – Benutzerpfade und -name, SIDs,
/// E-Mail-Adressen, Passwörter, Schlüssel und Token (Schalter wie <c>--token=…</c>, <c>/key:…</c>, <c>password=…</c>, <c>Bearer …</c>, JWT,
/// bekannte Schlüssel-Vorsilben). Der Sinn des Textes (Quelle, Ereignis-ID, Meldung) bleibt.</summary>
public static class KiSchwaerzen
{
    public const string Ersatz = "<geschwärzt>";
    const RegexOptions O = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    static readonly TimeSpan Frist = TimeSpan.FromMilliseconds(250);
    // T-0821a Befund 8: Schlüsselwörter auch mit Vor- und Nachsilben (db_password, X-Api-Key, accessToken, refresh_token_value).
    // Starke Wörter dürfen in einem Bezeichner irgendwo stehen; kurze, mehrdeutige (pass, pwd, auth, key, geheim) nur am Ende des Bezeichners,
    // damit „Autor:“, „Key: HKLM\…“ oder „Bypass-Modus“ im Ereignistext lesbar bleiben.
    const string Stark = @"(?:password|passwort|passphrase|kennwort|token|secret|geheimnis|api[_-]?key|apikey|access[_-]?key|private[_-]?key|client[_-]?secret|credentials?|session[_-]?id|cookie)";
    const string Bezeichner = @"(?<![\w.-])[\w.-]*?(?:" + Stark + @"[\w.-]*|(?:pass|pwd|auth|geheim))(?![\w.-])";
    const string SchalterName = @"[\w.-]*?(?:" + Stark + @"[\w.-]*|(?:pass|pwd|auth|geheim|key))(?![\w.-])";
    const string Schon = @"(?!<(?:geschwärzt|benutzer|SID|E-Mail)>)";
    const string Wert = @"(?:""[^""\r\n]*""?|'[^'\r\n]*'?|\S+)";
    static readonly (Regex Muster, string Ersatz)[] Regeln =
    [
        // Authorization/Proxy-Authorization: der ganze Wert samt Schema (Bearer, Basic, Digest, Negotiate, NTLM, AWS4-HMAC-SHA256, unbekannte).
        // T-0821i: für jedes Schema bis zum Zeilenende – auch über Kommas und Anführungszeichen hinweg (Digest username="…", response="…";
        // AWS4 Credential=…, SignedHeaders=…, Signature=…; undurchsichtige Schlüssel mit . + /). Lieber zu viel schwärzen als zu wenig.
        (new(@"(?<s>(?<![\w-])(?:Proxy-)?Authorization[""'\]]*\s*[=:]\s*)[^\r\n]+", O, Frist), "${s}" + Ersatz),
        // Zugangsdaten in Adressen: https://name:passwort@host, ftp://name@host. T-0821i: auch mit leerem Namen (redis://:pw@host) und gierig bis
        // zum letzten „@“ der Adresse, damit Passwörter mit „@“ und „/“ ganz verschwinden (https://u:p@ss/w@host/x)
        (new(@"(?<s>\b[a-z][a-z0-9+.-]*://)\S*@", O, Frist), "${s}" + Ersatz + "@"),
        (new(@"\bBearer\s+[A-Za-z0-9\-._~+/]+=*", O, Frist), "Bearer " + Ersatz),
        // allein stehende Anmeldedaten: Basic/NTLM/Negotiate + Base64 (mind. 8 Zeichen, mit Ziffer/Sonderzeichen oder Groß-klein-Wechsel – „Basic Einstellungen“ bleibt)
        (new(@"\b(?<s>Basic|NTLM|Negotiate)\s+(?-i:(?=[A-Za-z0-9+/=]*?(?:[0-9+/=]|[a-z][A-Z])))(?:[A-Za-z0-9+/]{4}){2,}(?:[A-Za-z0-9+/]{2}==|[A-Za-z0-9+/]{3}=)?(?![A-Za-z0-9+/=])", O, Frist), "${s} " + Ersatz),
        (new(@"\beyJ[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]{4,}\.[A-Za-z0-9_-]*", O, Frist), Ersatz),
        (new(@"\b(gh[pousr]_[A-Za-z0-9]{10,}|github_pat_[A-Za-z0-9_]{10,}|sk-[A-Za-z0-9_-]{10,}|xox[abposr]-[A-Za-z0-9-]{8,}|AKIA[0-9A-Z]{16}|AIza[0-9A-Za-z_-]{20,})", O, Frist), Ersatz),
        // Schalter mit Wert: --token=x, --password x, /pwd x, /key:x, -AccessToken x, --db-password x
        (new(@"(?<s>(?<![\w/\\.-])(?:--?|/)" + SchalterName + @")(?:\s*[=:]\s*|\s+)" + Schon + Wert, O, Frist), "${s} " + Ersatz),
        // Zuweisungen im Text: password=x, "password": "x", 'client_secret' : 'x', db_password=x, X-Api-Key: x, accessToken=x
        (new(@"(?<s>[""']?" + Bezeichner + @"[""']?\s*[=:]\s*)" + Schon + Wert, O, Frist), "${s}" + Ersatz),
        (new(@"\bS-1-5-21(?:-\d+){1,6}\b", O, Frist), "<SID>"),
        (new(@"[\w.+-]+@[\w-]+(?:\.[\w-]+)+", O, Frist), "<E-Mail>"),
        // Profilordner bis zum nächsten Pfadtrenner – auch mit Leerzeichen („C:\Users\Erika Muster\…“); ohne folgenden Trenner nur bis zum Leerzeichen
        (new(@"(?<s>\b[A-Za-z]:[\\/]+(?:Users|Benutzer|Dokumente und Einstellungen|Documents and Settings)[\\/]+|/home/|/Users/)(?:[^\\/\r\n""'<>|:*?]+?(?=[\\/])|[^\\/\s""'<>|]+)", O, Frist), "${s}<benutzer>"),
    ];

    public static string Text(string? s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        foreach (var (m, e) in Regeln)
        {
            try { s = m.Replace(s, e); }
            catch (RegexMatchTimeoutException) { return Ersatz; } // im Zweifel nichts weitergeben
        }
        var user = Environment.UserName;
        try { if (user.Length > 2) s = Regex.Replace(s, $@"(?<![\w]){Regex.Escape(user)}(?![\w])", "<benutzer>", O, Frist); }
        catch (RegexMatchTimeoutException) { return Ersatz; }
        return s;
    }
}
