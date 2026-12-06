using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trendo.Core;

/// <summary>Kontakt im Adressbuch (alle Felder außer Name sind freiwillig; ältere Daten ohne die neuen Felder bleiben lesbar).</summary>
public sealed record Contact(string Id, string Name, string Email, string Phone = "", string Note = "", string Mobile = "", string Company = "", string Street = "", string City = "",
    DateOnly? Birthday = null, List<string>? Groups = null, string Photo = "", bool Favorite = false, string Website = "");
/// <summary>E-Mail-Entwurf. <paramref name="Attachments"/>: Dateien, die als Anhang mitgehen (z. B. der Brief als PDF).</summary>
public sealed record MailDraft(string To, string Subject, string Body, string Cc = "", IReadOnlyList<string>? Attachments = null)
{
    /// <summary>Blindkopie – diese Empfänger bekommen die Nachricht, stehen aber in keiner Kopfzeile.</summary>
    public string Bcc { get; init; } = "";
    /// <summary>Formatierte Fassung (HTML). Leer = reine Textnachricht.</summary>
    public string Html { get; init; } = "";
    /// <summary>Kennung der Nachricht, auf die geantwortet wird, und die Kette davor (damit Mailprogramme die Unterhaltung erkennen).</summary>
    public string InReplyTo { get; init; } = "";
    public string References { get; init; } = "";
}
public sealed record ParsedMail(string From, string To, string Subject, string Date, string Body)
{
    /// <summary>Weitere Empfänger (Kopie) – für „Allen antworten“.</summary>
    public string Cc { get; init; } = "";
    /// <summary>Anhänge (Name, Art, Inhalt) – nur gelesen, nie automatisch geöffnet.</summary>
    public IReadOnlyList<MailAttachment> Attachments { get; init; } = [];
    /// <summary>HTML-Fassung der Nachricht (roh, ungeprüft – Anzeige nur über <see cref="MailHtml.Sanitize"/>).</summary>
    public string Html { get; init; } = "";
    public string MessageId { get; init; } = "";
    public string References { get; init; } = "";
    public string InReplyTo { get; init; } = "";
    /// <summary>Datum als Zeitpunkt, falls lesbar.</summary>
    public DateTimeOffset? When { get; init; }
}

public sealed record MailAttachment(string Name, string ContentType, byte[] Data)
{
    public long Size => Data.LongLength;
    /// <summary>Kennung eines eingebetteten Bildes („cid:“ in der HTML-Fassung).</summary>
    public string ContentId { get; init; } = "";
    public bool Inline { get; init; }
}

/// <summary>SYS-09 Communication Mail & Collaboration Center: Kontakte (mit vCard), Entwürfe als .eml oder mailto für dein Mailprogramm,
/// eingegangene .eml-Dateien lesen. Trendo verschickt selbst nichts – das macht immer dein Mailprogramm, nachdem du es geprüft hast.</summary>
public sealed partial class MailCenter
{
    private readonly string _file, _root; private readonly AuditLog _audit; private readonly List<Contact> _contacts;
    [GeneratedRegex(@"^[^@\s,;<>]+@[^@\s,;<>]+\.[A-Za-z]{2,}$")] private static partial Regex EmailRx();

    public MailCenter(string dataRoot, AuditLog audit)
    {
        _audit = audit; _root = dataRoot; _file = Path.Combine(dataRoot, "kontakte.json");
        try { _contacts = File.Exists(_file) ? JsonSerializer.Deserialize<List<Contact>>(File.ReadAllText(_file)) ?? [] : []; } catch (JsonException) { _contacts = []; }
    }

    public static bool ValidEmail(string e) => EmailRx().IsMatch(e.Trim());
    public IReadOnlyList<Contact> Contacts() => _contacts.OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    public Contact AddContact(string name, string email, string phone = "", string note = "")
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name fehlt.");
        if (email.Length > 0 && !ValidEmail(email)) throw new ArgumentException("Die E-Mail-Adresse sieht nicht richtig aus.");
        var c = new Contact(Guid.NewGuid().ToString("N")[..8], name.Trim(), email.Trim(), phone.Trim(), note.Trim());
        _contacts.Add(c); Save(); return c;
    }
    public bool RemoveContact(string id) { var n = _contacts.RemoveAll(c => c.Id == id); Save(); return n > 0; }
    public IReadOnlyList<Contact> Find(string q) => _contacts.Where(c => (c.Name + " " + c.Email).Contains(q.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList();

    public static IReadOnlyList<string> Check(MailDraft d)
    {
        var p = new List<string>();
        var to = d.To.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (to.Length == 0) p.Add("Empfänger fehlt.");
        p.AddRange(to.Concat(d.Cc.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Where(a => !ValidEmail(a)).Select(a => $"„{a}“ ist keine gültige E-Mail-Adresse."));
        if (string.IsNullOrWhiteSpace(d.Subject)) p.Add("Betreff fehlt.");
        if (Regex.IsMatch(d.Body, @"(?i)\b(anhang|anbei|im anhang|attached)\b")) p.Add("Du erwähnst einen Anhang – denk daran, ihn im Mailprogramm anzuhängen.");
        if (Regex.IsMatch(d.Body, @"(?i)(passwort|password|kennwort)\s*[:=]")) p.Add("Die Nachricht enthält ein Passwort. Passwörter besser nicht per E-Mail schicken.");
        return p;
    }

    public static string MailTo(MailDraft d) =>
        $"mailto:{string.Join(',', d.To.Split(',', ';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))}?subject={Uri.EscapeDataString(d.Subject)}&body={Uri.EscapeDataString(d.Body.Replace("\r\n", "\n").Replace("\n", "\r\n"))}{(d.Cc != "" ? "&cc=" + Uri.EscapeDataString(d.Cc) : "")}";

    /// <summary>RFC-5322-Entwurf mit „X-Unsent: 1“, damit Outlook/Thunderbird ihn als Entwurf zum Abschicken öffnen.</summary>
    public static string ToEml(MailDraft d, DateTimeOffset now)
    {
        // T-0820k (W1): Kopfwerte einzeilig – CR/LF in Empfänger, Kopie, Betreff oder Dateiname würden sonst eigene Kopfzeilen einschleusen (z. B. „Bcc:“).
        static string L(string? s) => MailMime.OneLine(s).Trim();
        static string H(string s) => L(s) is var t && t.All(c => c < 128) ? t : $"=?UTF-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(t))}?=";
        var body = Convert.ToBase64String(Encoding.UTF8.GetBytes(d.Body.Replace("\r\n", "\n").Replace("\n", "\r\n")), Base64FormattingOptions.InsertLineBreaks);
        var cc = L(d.Cc);
        var head = $"X-Unsent: 1\r\nTo: {L(d.To)}\r\n{(cc != "" ? $"Cc: {cc}\r\n" : "")}Subject: {MailMime.EncodeWord(L(d.Subject), 9)}\r\nDate: {now:ddd, dd MMM yyyy HH:mm:ss zzz}\r\nMIME-Version: 1.0\r\n".Replace("+01:00", "+0100").Replace("+02:00", "+0200");
        var files = (d.Attachments ?? []).Where(File.Exists).ToList();
        if (files.Count == 0) return head + $"Content-Type: text/plain; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{body}\r\n";
        // mit Anhängen: multipart/mixed (Brief als PDF u. a.)
        var b = "trendo-" + Guid.NewGuid().ToString("N");
        var sb = new StringBuilder(head + $"Content-Type: multipart/mixed; boundary=\"{b}\"\r\n\r\n");
        sb.Append($"--{b}\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Transfer-Encoding: base64\r\n\r\n{body}\r\n");
        foreach (var f in files)
        {
            var name = H(Path.GetFileName(f));
            var type = Path.GetExtension(f).ToLowerInvariant() switch { ".pdf" => "application/pdf", ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".png" => "image/png", ".jpg" or ".jpeg" => "image/jpeg", _ => "application/octet-stream" };
            sb.Append($"--{b}\r\nContent-Type: {type}; name=\"{name}\"\r\nContent-Disposition: attachment; filename=\"{name}\"\r\nContent-Transfer-Encoding: base64\r\n\r\n");
            sb.Append(Convert.ToBase64String(File.ReadAllBytes(f), Base64FormattingOptions.InsertLineBreaks)).Append("\r\n");
        }
        sb.Append($"--{b}--\r\n");
        return sb.ToString();
    }

    public string SaveDraft(MailDraft d, string folder, DateTimeOffset now)
    {
        Directory.CreateDirectory(folder);
        var safe = new string(d.Subject.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()).Trim();
        var f = Path.Combine(folder, $"{now:yyyy-MM-dd_HHmm} {(safe == "" ? "Entwurf" : safe[..Math.Min(60, safe.Length)])}.eml");
        AtomicFile.WriteAllText(f, ToEml(d, now)); // T-0711: atomar
        _audit.Append(Principal.LocalOwner.Name, "mail.draft", $"{Path.GetFileName(f)} an {d.To.Split(',').Length} Empfänger");
        return f;
    }

    /// <summary>Liest eine .eml-Datei (Text-Teil, Base64/Quoted-Printable, kodierte Kopfzeilen).</summary>
    public static ParsedMail ParseEml(string raw) => MailMime.Parse(raw);

    /// <summary>HTML-Mail als lesbarer Text (Skripte und Stile entfernt, Zeilenumbrüche erhalten).</summary>
    public static string HtmlToText(string html)
    {
        var t = Regex.Replace(html, @"<(script|style|head)\b[^>]*>.*?</\1>", "", RegexOptions.IgnoreCase | RegexOptions.Singleline);
        t = Regex.Replace(t, @"<(br|/p|/div|/li|/tr|/h[1-6])\b[^>]*>", "\n", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, "<[^>]+>", "");
        return Regex.Replace(System.Net.WebUtility.HtmlDecode(t), @"\n{3,}", "\n\n").Trim();
    }

    private static string Esc(string s) => s.Replace("\\", "\\\\").Replace(",", "\\,").Replace(";", "\\;").Replace("\n", "\\n");
    private void Save() => AtomicFile.WriteAllText(_file, JsonSerializer.Serialize(_contacts)); // T-0714: Adressbuch nie halb (vorher File.WriteAllText)
}
