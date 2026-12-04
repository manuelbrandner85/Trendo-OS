using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trendo.Core;

public enum UrlKind { Lesemodus, NurTorBrowser, Abgelehnt }
public sealed record UrlVerdict(UrlKind Kind, string Reason, Uri? Uri = null);
public sealed record ReaderPage(string Title, string Text, IReadOnlyList<(string Text, string Href)> Links, bool IsArticle = false);
public sealed record ResearchSource(string Url, string Title, DateTimeOffset At, string Sha256, int Chars);

/// <summary>SYS-08 Deep Web & Dark Web READ-ONLY Research: legaler Lesemodus. Normale Seiten werden nur gelesen (GET, keine Formulare/Downloads/Logins),
/// als reiner Text angezeigt; .onion-Adressen öffnet Trendo nie selbst, nur der offizielle Tor Browser. Sitzung ist flüchtig und wird beim Beenden gelöscht.</summary>
public sealed partial class ResearchDesk
{
    public const int MaxBytes = 2 * 1024 * 1024;
    public static readonly (string Name, string Url, string Why)[] Sources =
    [
        ("Wikipedia", "https://de.wikipedia.org", "Überblick zu fast jedem Thema"),
        ("Internet Archive", "https://web.archive.org", "Alte Fassungen von Webseiten"),
        ("BSI für Bürger", "https://www.bsi.bund.de/dok/buerger", "Sicherheitstipps vom Bundesamt"),
        ("Have I Been Pwned", "https://haveibeenpwned.com", "Steckt meine E-Mail in einem Datenleck?"),
        ("Verbraucherzentrale Phishing-Radar", "https://www.verbraucherzentrale.de/phishingradar", "Aktuelle Betrugsmails"),
        ("Tor Project", "https://www.torproject.org/de/download/", "Offizieller Tor Browser für .onion-Seiten"),
    ];

    private string _dir; private readonly AuditLog _audit;
    private readonly string _tmpDir, _keepDir, _keepFlag;
    public ResearchDesk(string dataRoot, AuditLog audit)
    {
        _tmpDir = Path.Combine(dataRoot, "tmp", "recherche-sitzung");
        _keepDir = Path.Combine(dataRoot, "recherche", "sammlung"); _keepFlag = Path.Combine(dataRoot, "recherche", "sammlung-behalten.txt");
        _audit = audit; _dir = Keep ? _keepDir : _tmpDir; Directory.CreateDirectory(_dir);
    }

    /// <summary>T-0735: Sammlung behalten – Quellen, Suchen, Markierungen und Notizen bleiben über einen Neustart (Ordner „recherche/sammlung“).
    /// Aus (Standard): flüchtig wie bisher, jede App-Sitzung beginnt leer.</summary>
    public bool Keep => File.Exists(_keepFlag);
    /// <summary>T-0814: Ordner der Sitzung bzw. Sammlung (nennt die Zustimmungskarte vor dem Löschen).</summary>
    public string Folder => _dir;

    /// <summary>Schaltet „Sammlung behalten“ um und nimmt die bisherige Sammlung mit. Ganz oder gar nicht (Gegenprüfung T-0735):
    /// Scheitert ein Schritt (z. B. gesperrte Datei), wandert alles Verschobene zurück, der Schalter bleibt, wie er war, und es kommt
    /// eine <see cref="IOException"/> mit verständlicher Meldung („… Es wurde nichts geändert.“).</summary>
    public void SetKeep(bool keep)
    {
        if (keep == Keep) return;
        var target = keep ? _keepDir : _tmpDir;
        var moved = new List<(string From, string To, string? Backup)>();
        try
        {
            Directory.CreateDirectory(target);
            foreach (var f in Directory.GetFiles(_dir).OrderBy(p => p, StringComparer.Ordinal))
            {
                var to = Path.Combine(target, Path.GetFileName(f));
                string? bak = null;
                if (File.Exists(to)) { bak = to + ".trendo-alt"; File.Move(to, bak, true); }
                moved.Add((f, to, bak));
                File.Move(f, to);
            }
            if (keep) { Directory.CreateDirectory(Path.GetDirectoryName(_keepFlag)!); AtomicFile.WriteAllText(_keepFlag, "Die Recherche-Sammlung bleibt über einen Neustart erhalten.\n"); }
            else File.Delete(_keepFlag);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            for (var i = moved.Count - 1; i >= 0; i--) // zurück an den alten Platz
            {
                var (from, to, bak) = moved[i];
                try { if (File.Exists(to) && !File.Exists(from)) File.Move(to, from); if (bak is not null && File.Exists(bak)) File.Move(bak, to, true); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            if (keep) { try { File.Delete(_keepFlag); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            _audit.Append(Principal.LocalOwner.Name, "research.keep.fehler", ex.GetType().Name);
            throw new IOException((keep ? "Die Sammlung ließ sich nicht dauerhaft ablegen" : "Die Sammlung ließ sich nicht in den flüchtigen Ordner verschieben")
                + " – eine Datei ist gerade gesperrt oder nicht beschreibbar. Es wurde nichts geändert.", ex);
        }
        foreach (var (_, _, bak) in moved) if (bak is not null) { try { File.Delete(bak); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
        _dir = target;
        _audit.Append(Principal.LocalOwner.Name, "research.keep", keep ? "an" : "aus");
    }

    /// <summary>Beim Start der App: flüchtige Sitzung leeren, eine behaltene Sammlung bleibt.</summary>
    public void StartSession() { if (!Keep) EndSession(); }

    public static UrlVerdict Classify(string input)
    {
        var s = input.Trim();
        if (s == "") return new(UrlKind.Abgelehnt, "Bitte eine Adresse eingeben.");
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u)) return new(UrlKind.Abgelehnt, "Das ist keine gültige Adresse.");
        if (u.Scheme is not ("http" or "https")) return new(UrlKind.Abgelehnt, "Nur Webseiten (http/https) sind erlaubt.");
        if (u.Host.EndsWith(".onion", StringComparison.OrdinalIgnoreCase)) return new(UrlKind.NurTorBrowser, ".onion-Seiten öffnest du nur im offiziellen Tor Browser. Trendo ruft sie nicht selbst ab.", u);
        if (u.Host.EndsWith(".i2p", StringComparison.OrdinalIgnoreCase)) return new(UrlKind.Abgelehnt, "I2P wird nicht unterstützt.");
        if (IPAddress.TryParse(u.Host.Trim('[', ']'), out var ip) ? IsInternal(ip) : IsInternalName(u.Host))
            return new(UrlKind.Abgelehnt, "Geräte im eigenen Netz werden im Lesemodus nicht abgerufen.");
        if (u.UserInfo != "") return new(UrlKind.Abgelehnt, "Adressen mit Anmeldedaten sind nicht erlaubt.");
        return new(UrlKind.Lesemodus, "Wird nur gelesen – ohne Formulare, Anmeldung oder Downloads.", u);
    }

    /// <summary>Adressen, die nie aus dem Internet erreichbar sind: Loopback, unspezifiziert, Heimnetz, Link-Local, CGNAT,
    /// IPv6 ULA/Link-Local/Site-Local, Multicast, Broadcast – auch als IPv4-mapped IPv6 (Sicherheitsreview B1).</summary>
    public static bool IsInternal(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.Broadcast) || ip.Equals(IPAddress.IPv6None)) return true;
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] is 0 or 10 or 127 || b[0] >= 224 || b[0] == 169 && b[1] == 254 || b[0] == 172 && b[1] is >= 16 and <= 31 || b[0] == 192 && b[1] == 168 || b[0] == 100 && b[1] is >= 64 and <= 127;
        }
        if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || ip.IsIPv6UniqueLocal) return true;
        return false;
    }

    /// <summary>Namen, die nur im eigenen Netz gelten (localhost, .local, .lan, .home.arpa, .internal, .fritz.box, ein Name ohne Punkt).</summary>
    public static bool IsInternalName(string host)
    {
        var h = host.Trim().TrimEnd('.').ToLowerInvariant();
        if (h.Length == 0 || !h.Contains('.')) return true;
        return h == "localhost" || h.EndsWith(".localhost") || h.EndsWith(".local") || h.EndsWith(".lan") || h.EndsWith(".home") || h.EndsWith(".home.arpa")
            || h.EndsWith(".internal") || h.EndsWith(".intranet") || h.EndsWith(".corp") || h == "fritz.box" || h.EndsWith(".fritz.box");
    }

    [GeneratedRegex(@"<(script|style|noscript|form|iframe|svg|template|button|select|textarea|object|embed)\b.*?</\1\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex Drop();
    [GeneratedRegex(@"<a\b[^>]*href\s*=\s*[""']([^""']+)[""'][^>]*>(.*?)</a>", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex A();
    [GeneratedRegex(@"<title[^>]*>(.*?)</title>", RegexOptions.Singleline | RegexOptions.IgnoreCase)] private static partial Regex T();

    /// <summary>Macht aus HTML reinen Lesetext. Skripte, Formulare und eingebettete Inhalte fallen weg. Mit <paramref name="articleOnly"/> nur der eigentliche Artikel,
    /// falls einer sicher erkennbar ist (<see cref="ReaderPage.IsArticle"/>); die Links bleiben die der ganzen Seite.</summary>
    public static ReaderPage ToReader(string html, Uri baseUri, bool articleOnly = false)
    {
        var title = System.Web.HttpUtility.HtmlDecode(T().Match(html).Groups[1].Value).Trim();
        var h = Drop().Replace(html, " ");
        h = Regex.Replace(h, @"<!--.*?-->", " ", RegexOptions.Singleline);
        h = Regex.Replace(h, @"<title[^>]*>.*?</title>", " ", RegexOptions.Singleline | RegexOptions.IgnoreCase); // steht schon als Überschrift darüber
        var links = A().Matches(h).Select(m => (Text: Clean(m.Groups[2].Value), Href: m.Groups[1].Value)).Where(l => l.Text.Length > 0)
            .Select(l => Uri.TryCreate(baseUri, l.Href, out var u) && u.Scheme is "http" or "https" ? (l.Text, u.ToString()) : (l.Text, "")).Where(l => l.Item2 != "").Distinct().Take(100).ToList();
        var article = articleOnly ? ExtractArticle(h) : null;
        return new(title == "" ? baseUri.Host : title, PlainText(article ?? h), links, article is not null);
    }

    private static string PlainText(string h)
    {
        h = Regex.Replace(h, @"<(br|/p|/div|/h[1-6]|/li|/tr|/section|/article)\b[^>]*>", "\n", RegexOptions.IgnoreCase);
        h = Regex.Replace(h, @"<h[1-6][^>]*>", "\n## ", RegexOptions.IgnoreCase);
        h = Regex.Replace(h, @"<li[^>]*>", "\n• ", RegexOptions.IgnoreCase);
        var text = System.Web.HttpUtility.HtmlDecode(Regex.Replace(h, "<[^>]+>", " "));
        return string.Join("\n", text.Split('\n').Select(l => Regex.Replace(l, @"[ \t\u00a0]+", " ").Trim()).Where(l => l.Length > 0 && l != "##"));
    }

    private static string Clean(string s) => Regex.Replace(System.Web.HttpUtility.HtmlDecode(Regex.Replace(s, "<[^>]+>", " ")), @"\s+", " ").Trim();

    public ResearchSource Record(Uri u, ReaderPage p, string rawText)
    {
        var src = new ResearchSource(u.ToString(), p.Title, DateTimeOffset.Now, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawText))).ToLowerInvariant(), p.Text.Length);
        File.AppendAllText(Path.Combine(_dir, "quellen.jsonl"), JsonSerializer.Serialize(src) + "\n");
        _audit.Append(Principal.LocalOwner.Name, "research.read", $"{u.Host} {p.Text.Length}Z");
        return src;
    }

    public IReadOnlyList<ResearchSource> SessionSources() { var f = Path.Combine(_dir, "quellen.jsonl"); return !File.Exists(f) ? [] : File.ReadAllLines(f).Where(l => l.Length > 0).Select(l => JsonSerializer.Deserialize<ResearchSource>(l)!).ToList(); }
    public void SaveNote(string text) => AtomicFile.WriteAllText(Path.Combine(_dir, "notizen.txt"), text); // T-0711: atomar
    public string Note() { var f = Path.Combine(_dir, "notizen.txt"); return File.Exists(f) ? File.ReadAllText(f) : ""; }

    /// <summary>Beendet die Sitzung: Quellenliste und Notizen werden gelöscht (flüchtig). Optional vorher als Bericht exportieren.</summary>
    public void EndSession() { if (Directory.Exists(_dir)) Directory.Delete(_dir, true); Directory.CreateDirectory(_dir); _audit.Append(Principal.LocalOwner.Name, "research.session.end", ""); }

    public string ExportReport(string folder, string style = "einfach")
    {
        Directory.CreateDirectory(folder);
        var f = Path.Combine(folder, $"recherche-{DateTime.Now:yyyy-MM-dd_HHmm}.md");
        var sb = new StringBuilder("# Recherche (Lesemodus)\n\n## Notizen\n").Append(Note()).Append("\n\n## Quellen\n");
        foreach (var s in SessionSources()) sb.Append($"- {s.At:dd.MM.yyyy HH:mm} [{s.Title}]({s.Url}) · SHA-256 {s.Sha256[..16]}…\n");
        var searches = Searches();
        if (searches.Count > 0)
        {
            sb.Append("\n## Suchen\n");
            foreach (var q in searches) sb.Append($"- {q.At:dd.MM.yyyy HH:mm} „{q.Query}“ bei {q.Engine} · {q.Hits} Treffer · {q.QueryUrl} · SHA-256 {q.Sha256[..16]}…\n");
        }
        sb.Append(MarksMarkdown(style));
        AtomicFile.WriteAllText(f, sb.ToString()); return f; // T-0717: atomar
    }
}
