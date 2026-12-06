using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Sys;

namespace Trendo.Core.Business.Social;

// ===================== T-0820c STUDIO-SOCIAL-01 „Social Media planen“ (Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach dem Bedienkonzept von Later, Buffer, Hootsuite, Planable und Metricool (nur öffentlich beschriebene Arbeitsweise, kein Code, keine Grafiken):
// Redaktionskalender (Woche/Monat), Beiträge je Kanal mit Zeichengrenzen und Bildformaten, Hashtag-Sammlung, Status Idee → Entwurf → geplant → erledigt,
// Erinnerung im eigenen Kalender, Export ICS und CSV. Trendo VERÖFFENTLICHT NICHTS: es gibt nur „Text kopieren und Bild öffnen“ für die Person selbst.

/// <summary>Bildformat eines Kanals (empfohlene Pixel und erlaubtes Seitenverhältnis Breite/Höhe).</summary>
public sealed record BildFormat(string Id, string Name, int Breite, int Hoehe, double MinVerh, double MaxVerh)
{
    public double Verh => (double)Breite / Hoehe;
}

/// <summary>Ein Kanal mit seinen Grenzen. <paramref name="LinkZaehltAls"/>: so viele Zeichen zählt ein Link (0 = wie geschrieben).
/// <paramref name="Quelle"/> und <paramref name="Stand"/> nennen, woher der Wert stammt („offiziell“ oder „Sekundärquelle“).</summary>
public sealed record Kanal(string Id, string Name, int MaxZeichen, int MaxHashtags, int MaxTitel, int LinkZaehltAls, IReadOnlyList<BildFormat> Formate, string Quelle, string Stand);

public sealed class Beitrag
{
    public string Id { get; set; } = "";
    public string Titel { get; set; } = "";
    public string Text { get; set; } = "";
    public List<string> Kanaele { get; set; } = [];
    /// <summary>idee, entwurf, geplant, erledigt.</summary>
    public string Status { get; set; } = "idee";
    /// <summary>Geplanter Zeitpunkt (Ortszeit) „yyyy-MM-ddTHH:mm“, leer = noch ohne Termin.</summary>
    public string Zeit { get; set; } = "";
    public string Bild { get; set; } = "";
    /// <summary>Gewähltes Bildformat (Id aus <see cref="BildFormat"/>), leer = keins.</summary>
    public string Format { get; set; } = "";
    /// <summary>Erinnerung so viele Minuten vor dem Termin (−1 = keine).</summary>
    public int Erinnerung { get; set; } = 30;
    /// <summary>UID des Eintrags im eigenen Kalender (leer = nicht eingetragen).</summary>
    public string KalenderUid { get; set; } = "";
    public string Notiz { get; set; } = "";
    public string ErledigtAm { get; set; } = "";
    /// <summary>eigen, ki, csv.</summary>
    public string Herkunft { get; set; } = "eigen";
}

public sealed class HashtagGruppe
{
    public string Name { get; set; } = "";
    public List<string> Tags { get; set; } = [];
}

public sealed class SocialDaten
{
    public List<Beitrag> Beitraege { get; set; } = [];
    public List<HashtagGruppe> Hashtags { get; set; } = [];
    /// <summary>woche oder monat.</summary>
    public string Ansicht { get; set; } = "woche";
    /// <summary>Angezeigter Tag (ISO) – die Woche bzw. der Monat dieses Tages.</summary>
    public string Datum { get; set; } = "";
    public string Auswahl { get; set; } = "";
}

public sealed record SocialBefund(string Kanal, string Text, bool Fehler);

public static class SocialPlan
{
    public const string Stand = "06.12.2026";
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly string[] StatusFolge = ["idee", "entwurf", "geplant", "erledigt"];

    /// <summary>Kanäle mit Grenzen (Abruf 06.12.2026). „offiziell“ = Hilfe- oder Entwicklerseite des Anbieters gelesen; „Sekundärquelle“ = nicht offiziell bestätigt.</summary>
    public static readonly IReadOnlyList<Kanal> Kanaele =
    [
        new("instagram", "Instagram", 2200, 5, 0, 0,
            [new("ig-quadrat", "Quadrat 1080 × 1080", 1080, 1080, 0.8, 1.91), new("ig-hoch", "Hochformat 4:5 1080 × 1350", 1080, 1350, 0.8, 1.91), new("ig-story", "Story 9:16 1080 × 1920", 1080, 1920, 0.5625, 0.5625)],
            "Bildunterschrift 2200 Zeichen und Feed 4:5 bis 1,91:1 offiziell (Instagram Graph API); höchstens 5 Hashtags seit Dezember 2025 laut Instagram-Chef Adam Mosseri, " +
            "gelesen in der Sekundärquelle Yahoo Nachrichten/COMPUTER BILD vom 19.12.2025 (vorher 30); Pixelmaße 1080 × 1350/1920 Sekundärquelle", Stand), // T-0820k (K3)
        new("facebook", "Facebook-Seite", 63206, 0, 0, 0,
            [new("fb-hoch", "Hochformat 4:5 1080 × 1350", 1080, 1350, 0.5, 1.91), new("fb-quadrat", "Quadrat 1080 × 1080", 1080, 1080, 0.5, 1.91)],
            "Sekundärquelle (Textgrenze 63.206 und Bildmaß nicht offiziell bestätigt)", Stand),
        new("linkedin", "LinkedIn", 3000, 0, 0, 0,
            [new("li-quer", "Quer 1,91:1 1200 × 627", 1200, 627, 0.5, 2.0), new("li-quadrat", "Quadrat 1080 × 1080", 1080, 1080, 0.5, 2.0)],
            "offiziell: LinkedIn-Hilfe (Beitrag 3000 Zeichen, Bild 1200 × 627); Quadrat Sekundärquelle", Stand),
        new("x", "X", 280, 0, 0, 23,
            [new("x-quer", "Quer 16:9 1600 × 900", 1600, 900, 0.75, 2.0)],
            "offiziell: docs.x.com „Counting characters“ und twitter-text config v3 (280 gewichtete Zeichen; Emoji und CJK zählen 2, Links 23; Text in NFC); " +
            "Bilder 2:1 bis 3:4 laut Hilfe-Auszug; 1600 × 900 Sekundärquelle", Stand), // T-0820k (K2)
        new("tiktok", "TikTok", 2200, 0, 0, 0,
            [new("tt-hoch", "Hochformat 9:16 1080 × 1920", 1080, 1920, 0.5625, 0.5625)],
            "offiziell: TikTok Content Posting API (Video-Beschreibung 2200 Zeichen); 1080 × 1920 Sekundärquelle", Stand),
        new("pinterest", "Pinterest", 800, 0, 100, 0,
            [new("pin-hoch", "Pin 2:3 1000 × 1500", 1000, 1500, 0.5, 1.0)],
            "offiziell: Pinterest-Hilfe (Titel 100, Beschreibung 800 Zeichen, Standard-Pin 2:3 1000 × 1500)", Stand),
        new("threads", "Threads", 500, 0, 0, 0,
            [new("th-hoch", "Hochformat 4:5 1080 × 1350", 1080, 1350, 0.1, 10.0)],
            "offiziell: Threads-Entwicklerseite (500 Zeichen, Bild mindestens 320 px breit, bis 10:1)", Stand),
        new("mastodon", "Mastodon", 500, 0, 0, 23,
            [new("ma-quer", "Quer 16:9 1600 × 900", 1600, 900, 0.1, 10.0)],
            "offiziell: Instanz mastodon.social (500 Zeichen, Links zählen 23); andere Instanzen können andere Grenzen haben", Stand),
    ];

    public static Kanal? KanalOf(string id) => Kanaele.FirstOrDefault(k => k.Id == id);
    public static BildFormat? FormatOf(string id) => Kanaele.SelectMany(k => k.Formate).FirstOrDefault(f => f.Id == id);

    public static string StatusName(string s) => s switch { "idee" => "Idee", "entwurf" => "Entwurf", "geplant" => "Geplant", "erledigt" => "Erledigt", _ => s };

    // ---------- Dokument ----------

    public static JsonObject Neu(DateOnly heute) => BizJson.To(new SocialDaten
    {
        Datum = BizJson.Iso(heute),
        Hashtags = [new HashtagGruppe { Name = "Allgemein", Tags = [] }],
    });

    /// <summary>Beispielwoche mit drei Beiträgen (neutrale Namen, erfundenes Café).</summary>
    public static JsonObject Beispiel(DateOnly heute)
    {
        var mo = Montag(heute);
        return BizJson.To(new SocialDaten
        {
            Datum = BizJson.Iso(heute),
            Hashtags = [new() { Name = "Café", Tags = ["#cafeammarkt", "#frühstück", "#kaffeeliebe"] }, new() { Name = "Aktion", Tags = ["#angebot", "#wochenende"] }],
            Beitraege =
            [
                new() { Id = "b1", Titel = "Neue Herbstkarte", Text = "Unsere Herbstkarte ist da: Kürbissuppe, Zwetschgenkuchen und heißer Apfelpunsch. Kommt vorbei! #cafeammarkt #herbst", Kanaele = ["instagram", "facebook"], Status = "geplant", Zeit = Zeitpunkt(mo.AddDays(1), 9, 0), Format = "ig-hoch" },
                new() { Id = "b2", Titel = "Team stellt sich vor", Text = "Heute stellen wir Erika vor – sie backt jeden Morgen ab fünf Uhr unsere Brötchen.", Kanaele = ["instagram", "linkedin"], Status = "entwurf", Zeit = Zeitpunkt(mo.AddDays(3), 12, 0) },
                new() { Id = "b3", Titel = "Wochenend-Angebot", Text = "", Kanaele = ["instagram"], Status = "idee" },
            ],
        });
    }

    public static SocialDaten Lesen(JsonObject data) => BizJson.From<SocialDaten>(data);

    /// <summary>Neuen Stand ins Dokument schreiben (ersetzt alle Felder).</summary>
    public static void Schreiben(JsonObject data, SocialDaten s)
    {
        var n = BizJson.To(s);
        data.Clear();
        foreach (var (k, v) in n.ToList()) { n.Remove(k); data[k] = v; }
    }

    public static string Zeitpunkt(DateOnly tag, int h, int m) => tag.ToDateTime(new TimeOnly(h, m)).ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
    public static DateTime? ZeitOf(Beitrag b) =>
        DateTime.TryParseExact(b.Zeit, "yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t : null;

    /// <summary>„12.12.2026 9:30“, „12.12.2026, 09:30“ oder ISO lesen; Fehler = FormatException mit Satz.</summary>
    public static string ZeitLesen(string text)
    {
        var s = (text ?? "").Trim().Replace(",", " ").Replace(" Uhr", "");
        if (s.Length == 0) return "";
        string[] f = ["dd.MM.yyyy HH:mm", "d.M.yyyy H:mm", "d.M.yyyy HH:mm", "dd.MM.yyyy H:mm", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd HH:mm", "d.M.yy H:mm", "dd.MM.yy HH:mm"];
        var norm = Regex.Replace(s, @"\s+", " ");
        if (DateTime.TryParseExact(norm, f, De, DateTimeStyles.None, out var t)) return t.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        if (BizJson.Datum(norm) is { } d) return Zeitpunkt(d, 9, 0);
        throw new FormatException($"„{text}“ ist kein Termin. Bitte so: 12.12.2026 09:30.");
    }

    public static DateOnly Montag(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    /// <summary>Sieben Tage der Woche (Montag zuerst).</summary>
    public static IReadOnlyList<DateOnly> Woche(DateOnly d) { var m = Montag(d); return [.. Enumerable.Range(0, 7).Select(m.AddDays)]; }

    /// <summary>Monatsraster: volle Wochen (Montag bis Sonntag), die den Monat abdecken.</summary>
    public static IReadOnlyList<DateOnly> Monat(DateOnly d)
    {
        var first = new DateOnly(d.Year, d.Month, 1); var last = first.AddMonths(1).AddDays(-1);
        var start = Montag(first); var end = Montag(last).AddDays(6);
        return [.. Enumerable.Range(0, end.DayNumber - start.DayNumber + 1).Select(start.AddDays)];
    }

    public static IReadOnlyList<Beitrag> AmTag(SocialDaten s, DateOnly tag) =>
        [.. s.Beitraege.Where(b => ZeitOf(b) is { } t && DateOnly.FromDateTime(t) == tag).OrderBy(b => b.Zeit, StringComparer.Ordinal)];

    public static IReadOnlyList<Beitrag> OhneTermin(SocialDaten s) => [.. s.Beitraege.Where(b => ZeitOf(b) is null)];

    // ---------- Zählen und Prüfen ----------

    static readonly Regex UrlRx = new(@"https?://[^\s]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex TagRx = new(@"(?<![\p{L}\p{N}_#&])#([\p{L}\p{N}_]+)", RegexOptions.CultureInvariant);

    /// <summary>T-0820k (K2): Quelle der gewichteten Zählung bei X (Abruf 06.12.2026).</summary>
    public const string XZaehlungQuelle = "docs.x.com/resources/fundamentals/counting-characters und github.com/twitter/twitter-text config/v3.json";

    // twitter-text v3: Gewicht 100 (= 1 Zeichen) für diese Codepunkt-Bereiche, sonst 200 (= 2 Zeichen); Emoji (auch Folgen mit ZWJ) zählen als Ganzes 2.
    static readonly (int Von, int Bis)[] XEinfach = [(0, 4351), (8192, 8205), (8208, 8223), (8242, 8247)];

    /// <summary>Zeichen, wie der Kanal sie zählt: sichtbare Zeichen (Emoji und Umlaute je eins), Links zählen beim Kanal ggf. pauschal.
    /// T-0820k (K2): X zählt gewichtet – lateinische Schrift 1, CJK und andere Schriften 2, jedes Emoji 2, Links 23, nach NFC-Normalisierung.</summary>
    public static int Zeichen(string text, Kanal k)
    {
        text ??= "";
        if (k.Id == "x") return XGewichtet(text, k.LinkZaehltAls);
        if (k.LinkZaehltAls > 0)
        {
            var n = 0; var rest = UrlRx.Replace(text, m => { n++; return ""; });
            return new StringInfo(rest).LengthInTextElements + n * k.LinkZaehltAls;
        }
        return new StringInfo(text).LengthInTextElements;
    }

    /// <summary>T-0820k (K2): gewichtete Länge wie bei X (twitter-text v3).</summary>
    public static int XGewichtet(string text, int linkZaehltAls = 23)
    {
        var t = (text ?? "").Normalize(System.Text.NormalizationForm.FormC);
        var links = 0; t = UrlRx.Replace(t, m => { links++; return ""; });
        var n = links * linkZaehltAls;
        var e = StringInfo.GetTextElementEnumerator(t);
        while (e.MoveNext())
        {
            var g = (string)e.Current;
            if (IstEmoji(g)) { n += 2; continue; }
            foreach (var r in g.EnumerateRunes()) n += XEinfach.Any(b => r.Value >= b.Von && r.Value <= b.Bis) ? 1 : 2;
        }
        return n;
    }

    /// <summary>Ein Schriftzeichen-Block ist ein Emoji, wenn er ein Bildzeichen enthält (Emoji-Bereiche), mit Variante 16 (U+FE0F) oder als Tastenkappe/Flagge.</summary>
    static bool IstEmoji(string g)
    {
        foreach (var r in g.EnumerateRunes())
        {
            var c = r.Value;
            if (c is >= 0x1F000 and <= 0x1FAFF || c is >= 0x2600 and <= 0x27BF || c is 0xFE0F or 0x20E3 || c is >= 0x2B00 and <= 0x2BFF || c is 0x203C or 0x2049 or 0x2122 or 0x2139 || c is >= 0x2194 and <= 0x21AA || c is >= 0x231A and <= 0x23FF || c is >= 0x25AA and <= 0x25FE || c is 0x3030 or 0x303D or 0x3297 or 0x3299 || c is 0xA9 or 0xAE)
                return c is not (0xA9 or 0xAE) || g.Contains((char)0xFE0F); // © und ® ohne Emoji-Variante sind Text
        }
        return false;
    }

    public static IReadOnlyList<string> HashtagsIn(string text) => [.. TagRx.Matches(text ?? "").Select(m => "#" + m.Groups[1].Value).Distinct(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Hashtag sauber schreiben: „# Kaffee Liebe“ → „#kaffeeliebe“? Nein – Groß/Klein bleibt, Leerzeichen und Zeichen außer Buchstaben/Ziffern/_ fallen weg.</summary>
    public static string TagSauber(string tag)
    {
        var t = Regex.Replace((tag ?? "").Trim().TrimStart('#'), @"[^\p{L}\p{N}_]", "");
        return t.Length == 0 ? "" : "#" + t;
    }

    /// <summary>Befunde je gewähltem Kanal: Textlänge, Hashtags, Titel (Pinterest), Bildformat, Termin.</summary>
    public static IReadOnlyList<SocialBefund> Pruefen(Beitrag b, (int W, int H)? bild = null, DateTime? jetzt = null)
    {
        var r = new List<SocialBefund>();
        if (b.Kanaele.Count == 0) r.Add(new("", "Noch kein Kanal gewählt.", b.Status is "geplant" or "erledigt"));
        var tags = HashtagsIn(b.Text).Count;
        foreach (var id in b.Kanaele)
        {
            if (KanalOf(id) is not { } k) { r.Add(new(id, $"Unbekannter Kanal „{id}“.", true)); continue; }
            var n = Zeichen(b.Text, k);
            if (n > k.MaxZeichen) r.Add(new(k.Name, $"{k.Name}: {n} von höchstens {k.MaxZeichen} Zeichen – {n - k.MaxZeichen} zu viel.", true));
            if (k.MaxHashtags > 0 && tags > k.MaxHashtags) r.Add(new(k.Name, $"{k.Name}: {tags} Hashtags, erlaubt sind {k.MaxHashtags}.", true));
            if (k.MaxTitel > 0)
            {
                var tl = new StringInfo(b.Titel ?? "").LengthInTextElements;
                if (tl > k.MaxTitel) r.Add(new(k.Name, $"{k.Name}: Titel hat {tl} Zeichen, höchstens {k.MaxTitel}.", true));
            }
            if (bild is { W: > 0, H: > 0 } bi)
            {
                var v = (double)bi.W / bi.H;
                if (v < k.Formate.Min(f => f.MinVerh) - 0.01 || v > k.Formate.Max(f => f.MaxVerh) + 0.01)
                    r.Add(new(k.Name, $"{k.Name}: Bild {bi.W} × {bi.H} passt nicht (Seitenverhältnis {v.ToString("0.##", De)}) – „Im Kanalformat zuschneiden“ hilft.", false));
            }
        }
        if (b.Status is "geplant" && ZeitOf(b) is null) r.Add(new("", "Geplant, aber ohne Termin.", true));
        if (b.Status is "geplant" && ZeitOf(b) is { } t && jetzt is { } now && t < now) r.Add(new("", $"Der Termin {t:dd.MM.yyyy HH:mm} ist schon vorbei.", false));
        if (b.Status is "entwurf" or "geplant" && string.IsNullOrWhiteSpace(b.Text)) r.Add(new("", "Der Beitrag hat noch keinen Text.", b.Status == "geplant"));
        return r;
    }

    // ---------- Ändern ----------

    public static Beitrag Neuer(SocialDaten s, string titel, DateOnly? tag = null, string herkunft = "eigen")
    {
        var b = new Beitrag { Id = BizJson.NewId("b"), Titel = (titel ?? "").Trim(), Status = "idee", Herkunft = herkunft, Kanaele = ["instagram"] };
        if (tag is { } t) { b.Zeit = Zeitpunkt(t, 9, 0); b.Status = "entwurf"; }
        s.Beitraege.Add(b); s.Auswahl = b.Id;
        return b;
    }

    public static Beitrag Hole(SocialDaten s, string id) => s.Beitraege.FirstOrDefault(b => b.Id == id) ?? throw new InvalidOperationException("Diesen Beitrag gibt es nicht mehr.");

    /// <summary>Status setzen. „Geplant“ braucht Termin, Kanal, Text und keine Fehler; „erledigt“ merkt das Datum (die Person hat selbst veröffentlicht).</summary>
    public static void StatusSetzen(SocialDaten s, string id, string status, DateTime jetzt)
    {
        if (!StatusFolge.Contains(status)) throw new ArgumentException($"Unbekannter Status „{status}“.");
        var b = Hole(s, id);
        if (status is "geplant" or "erledigt")
        {
            var fehler = PruefenAls(b, status).Where(x => x.Fehler).ToList();
            if (fehler.Count > 0) throw new InvalidOperationException($"„{StatusName(status)}“ geht noch nicht: " + string.Join(" ", fehler.Select(f => f.Text)));
        }
        b.Status = status;
        b.ErledigtAm = status == "erledigt" ? jetzt.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture) : "";
    }

    static IReadOnlyList<SocialBefund> PruefenAls(Beitrag b, string status) { var c = BizJson.Clone(b); c.Status = status == "erledigt" ? "geplant" : status; return Pruefen(c); }

    /// <summary>Nächster Schritt: Idee → Entwurf → geplant → erledigt.</summary>
    public static string Weiter(SocialDaten s, string id, DateTime jetzt)
    {
        var b = Hole(s, id); var i = Array.IndexOf(StatusFolge, b.Status);
        if (i >= StatusFolge.Length - 1) throw new InvalidOperationException("Der Beitrag ist schon erledigt.");
        StatusSetzen(s, id, StatusFolge[i + 1], jetzt);
        return StatusFolge[i + 1];
    }

    /// <summary>Beitrag auf einen Tag legen (Uhrzeit bleibt, sonst 9:00). Idee wird dabei zum Entwurf.</summary>
    public static void AufTag(SocialDaten s, string id, DateOnly tag)
    {
        var b = Hole(s, id);
        var t = ZeitOf(b); b.Zeit = Zeitpunkt(tag, t?.Hour ?? 9, t?.Minute ?? 0);
        if (b.Status == "idee") b.Status = "entwurf";
    }

    /// <summary>Hashtags einer Gruppe anhängen (doppelte fallen weg).</summary>
    public static int TagsEinfuegen(Beitrag b, IEnumerable<string> tags)
    {
        var have = HashtagsIn(b.Text).ToHashSet(StringComparer.OrdinalIgnoreCase); var neu = new List<string>();
        foreach (var t in tags.Select(TagSauber).Where(t => t.Length > 0)) if (have.Add(t)) neu.Add(t);
        if (neu.Count > 0) b.Text = (b.Text ?? "").TrimEnd() + (string.IsNullOrWhiteSpace(b.Text) ? "" : "\n\n") + string.Join(" ", neu);
        return neu.Count;
    }

    public static void GruppeSetzen(SocialDaten s, string name, string tags)
    {
        name = (name ?? "").Trim(); if (name.Length == 0) throw new InvalidOperationException("Die Hashtag-Gruppe braucht einen Namen.");
        var list = Regex.Split(tags ?? "", @"[\s,;]+").Select(TagSauber).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (list.Count == 0) throw new InvalidOperationException("Trag mindestens einen Hashtag ein, z. B. #frühstück.");
        var g = s.Hashtags.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (g is null) s.Hashtags.Add(new HashtagGruppe { Name = name, Tags = list }); else g.Tags = list;
    }

    /// <summary>Häufigste Hashtags aller Beiträge (für die Sammlung).</summary>
    public static IReadOnlyList<(string Tag, int Anzahl)> Haeufig(SocialDaten s) =>
        [.. s.Beitraege.SelectMany(b => HashtagsIn(b.Text)).GroupBy(t => t, StringComparer.OrdinalIgnoreCase).Select(g => (g.First(), g.Count())).OrderByDescending(x => x.Item2).ThenBy(x => x.Item1, StringComparer.Ordinal)];

    /// <summary>Zum Kopieren: Text des Beitrags (bei Pinterest der Titel davor).</summary>
    public static string KopierText(Beitrag b, string? kanal = null) =>
        (kanal == "pinterest" && b.Titel.Length > 0 ? b.Titel + "\n\n" : "") + (b.Text ?? "").Trim();

    /// <summary>KI-Fachaktion: Entwurf eines Beitrags. Prüft die Grenzen jedes Kanals und lehnt mit Satz ab, statt still zu kürzen.</summary>
    public static Beitrag KiEntwurf(SocialDaten s, string titel, string text, string kanaele, string hashtags, string zeit)
    {
        var ids = Regex.Split(kanaele ?? "", @"[\s,;|]+").Select(k => k.Trim().ToLowerInvariant()).Where(k => k.Length > 0)
            .Select(k => Kanaele.FirstOrDefault(x => x.Id == k || x.Name.Equals(k, StringComparison.OrdinalIgnoreCase) || x.Name.StartsWith(k, StringComparison.OrdinalIgnoreCase))?.Id ?? throw new InvalidOperationException($"Den Kanal „{k}“ kennt das Programm nicht."))
            .Distinct().ToList();
        if (ids.Count == 0) throw new InvalidOperationException("Für welchen Kanal ist der Beitrag? (z. B. instagram, linkedin)");
        if (string.IsNullOrWhiteSpace(text)) throw new InvalidOperationException("Der Entwurf hat keinen Text.");
        var b = new Beitrag { Id = BizJson.NewId("b"), Titel = (titel ?? "").Trim(), Text = text.Trim(), Kanaele = ids, Status = "entwurf", Herkunft = "ki" };
        TagsEinfuegen(b, Regex.Split(hashtags ?? "", @"[\s,;]+"));
        if (!string.IsNullOrWhiteSpace(zeit)) b.Zeit = ZeitLesen(zeit);
        var fehler = Pruefen(b).Where(f => f.Fehler).ToList();
        if (fehler.Count > 0) throw new InvalidOperationException("Der Entwurf hält die Grenzen nicht ein: " + string.Join(" ", fehler.Select(f => f.Text)));
        s.Beitraege.Add(b); s.Auswahl = b.Id;
        return b;
    }

    // ---------- Austausch ----------

    static readonly string[] CsvKopf = ["Datum", "Uhrzeit", "Kanäle", "Status", "Titel", "Text", "Bild", "Notiz"];

    /// <summary>CSV mit Semikolon, UTF-8 mit BOM (öffnet in LibreOffice Calc und Excel). Mehrzeilige Texte in Anführungszeichen. Freitext, den eine
    /// Tabellenkalkulation als Formel lesen würde (=, +, -, @ am Anfang), bekommt wie in den Geld-Studios ein Apostroph davor (<see cref="ExportZelle"/>).</summary>
    public static string CsvExport(SocialDaten s)
    {
        var sb = new StringBuilder(string.Join(";", CsvKopf)).Append("\r\n");
        foreach (var b in s.Beitraege.OrderBy(b => b.Zeit.Length == 0 ? "9" : b.Zeit, StringComparer.Ordinal))
        {
            var t = ZeitOf(b);
            sb.Append(string.Join(";", new[] { t?.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) ?? "", t?.ToString("HH:mm", CultureInfo.InvariantCulture) ?? "",
                string.Join(", ", b.Kanaele.Select(k => KanalOf(k)?.Name ?? k)), StatusName(b.Status), b.Titel, b.Text, b.Bild, b.Notiz }.Select(ExportZelle.Csv))).Append("\r\n"); // T-0820i: Freitext entschärft (Formel-Einschleusung)
        }
        return sb.ToString();
    }

    /// <summary>CSV-Felder lesen (Semikolon oder Komma, Anführungszeichen, Zeilenumbrüche in Feldern).</summary>
    public static List<List<string>> CsvZeilen(string text)
    {
        text = (text ?? "").TrimStart('﻿');
        var first = text.Split('\n')[0];
        var sep = first.Count(c => c == ';') >= first.Count(c => c == ',') ? ';' : ',';
        var rows = new List<List<string>>(); var row = new List<string>(); var f = new StringBuilder(); var q = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (q) { if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { f.Append('"'); i++; } else q = false; } else f.Append(c); continue; }
            if (c == '"') q = true;
            else if (c == sep) { row.Add(f.ToString()); f.Clear(); }
            else if (c == '\n') { row.Add(f.ToString().TrimEnd('\r')); f.Clear(); rows.Add(row); row = []; }
            else f.Append(c);
        }
        if (f.Length > 0 || row.Count > 0) { row.Add(f.ToString().TrimEnd('\r')); rows.Add(row); }
        return [.. rows.Where(r => r.Any(x => x.Trim().Length > 0))];
    }

    /// <summary>CSV einlesen (Kopfzeile nötig: mindestens „Text“ oder „Titel“). Unlesbare Zeilen werden mit Grund übersprungen.</summary>
    public static (int Neu, List<string> Uebersprungen) CsvImport(SocialDaten s, string text)
    {
        var rows = CsvZeilen(text); var skip = new List<string>();
        if (rows.Count == 0) throw new InvalidDataException("Die Datei ist leer.");
        var head = rows[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
        int Col(params string[] n) => head.FindIndex(h => n.Contains(h));
        var (cd, cu, ck, cs, ct, cx, cb, cn) = (Col("datum", "date"), Col("uhrzeit", "zeit", "time"), Col("kanäle", "kanaele", "kanal", "channels"), Col("status"), Col("titel", "title"), Col("text", "beitrag"), Col("bild", "image"), Col("notiz", "note"));
        if (cx < 0 && ct < 0) throw new InvalidDataException("In der ersten Zeile fehlen die Spaltennamen (mindestens „Titel“ oder „Text“).");
        var n = 0;
        for (var i = 1; i < rows.Count; i++)
        {
            var r = rows[i]; string G(int c) => c >= 0 && c < r.Count ? r[c].Trim() : "";
            try
            {
                var b = new Beitrag { Id = BizJson.NewId("b"), Titel = ExportZelle.Zurueck(G(ct)), Text = ExportZelle.Zurueck(G(cx)), Bild = ExportZelle.Zurueck(G(cb)), Notiz = ExportZelle.Zurueck(G(cn)), Herkunft = "csv" }; // T-0820i: eigenes Entschärfungs-Apostroph fällt beim Einlesen weg
                // T-0820k (W3): Bildpfad aus fremder CSV nur als lokales Bild – kein Netzwerkpfad, kein „..“, keine .exe/.lnk/.bat; sonst Zeile mit Grund überspringen
                if (b.Bild.Length > 0)
                    b.Bild = SichererPfad.Grund(b.Bild, SichererPfad.BildEndungen, out var bildVoll) is { } bildGrund ? throw new FormatException($"Bild „{b.Bild}“ nicht übernommen: {bildGrund}") : bildVoll;
                foreach (var k in Regex.Split(G(ck), @"[,;|/]+").Select(x => x.Trim()).Where(x => x.Length > 0))
                    b.Kanaele.Add(Kanaele.FirstOrDefault(x => x.Id.Equals(k, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(k, StringComparison.OrdinalIgnoreCase))?.Id ?? throw new FormatException($"unbekannter Kanal „{k}“"));
                if (G(cd).Length > 0) b.Zeit = ZeitLesen(G(cd) + " " + (G(cu).Length > 0 ? G(cu) : "09:00"));
                var st = G(cs).ToLowerInvariant(); b.Status = StatusFolge.FirstOrDefault(x => x == st || StatusName(x).Equals(G(cs), StringComparison.OrdinalIgnoreCase)) ?? (b.Zeit.Length > 0 ? "entwurf" : "idee");
                if (b.Titel.Length == 0 && b.Text.Length == 0) throw new FormatException("ohne Titel und Text");
                if (b.Status is "geplant" or "erledigt" && Pruefen(b).Any(f => f.Fehler)) b.Status = "entwurf"; // eingelesen ungeprüft – erst nach eigener Prüfung planen
                s.Beitraege.Add(b); n++;
            }
            catch (FormatException e) { skip.Add($"Zeile {i + 1}: {e.Message}"); }
        }
        return (n, skip);
    }

    /// <summary>Kalendereintrag für einen geplanten Beitrag (15 Minuten, Erinnerung vorher). Ohne Termin: null.</summary>
    public static CalEvent? KalenderEintrag(Beitrag b)
    {
        if (ZeitOf(b) is not { } t) return null;
        var kan = string.Join(", ", b.Kanaele.Select(k => KanalOf(k)?.Name ?? k));
        return new CalEvent(b.KalenderUid.Length > 0 ? b.KalenderUid : "trendo-social-" + b.Id, t, t.AddMinutes(15), $"Beitrag veröffentlichen: {(b.Titel.Length > 0 ? b.Titel : "ohne Titel")} ({kan})",
            "", "Selbst veröffentlichen – Trendo veröffentlicht nichts.\n\n" + KopierText(b), false, b.Erinnerung);
    }

    /// <summary>ICS aller Beiträge mit Termin (geplant und erledigt; auf Wunsch auch Entwürfe) – mit Erinnerung (VALARM).</summary>
    public static string IcsExport(SocialDaten s, bool auchEntwuerfe = false) =>
        Ics.Export(s.Beitraege.Where(b => b.Status is "geplant" or "erledigt" || auchEntwuerfe && b.Status == "entwurf").Select(KalenderEintrag).OfType<CalEvent>());

    /// <summary>Zuschnitt (Ausschnitt in der Mitte) eines Bildes w × h auf das Seitenverhältnis des Formats.</summary>
    public static (int X, int Y, int W, int H) Zuschnitt(int w, int h, BildFormat f)
    {
        var target = f.Verh; var cur = (double)w / h;
        if (Math.Abs(cur - target) < 0.001) return (0, 0, w, h);
        if (cur > target) { var nw = (int)Math.Round(h * target); return ((w - nw) / 2, 0, nw, h); }
        var nh = (int)Math.Round(w / target); return (0, (h - nh) / 2, w, nh);
    }
}
