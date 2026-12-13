using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trendo.Core;

/// <summary>STUDIO-LETTER-01: Ein Brief – Felder nach DIN 5008 (Form B).</summary>
public sealed class LetterDraft
{
    public string Category { get; set; } = "frei";
    public string SenderName { get; set; } = "";
    public string SenderStreet { get; set; } = "";
    public string SenderCity { get; set; } = "";
    public string SenderContact { get; set; } = "";
    public string Recipient { get; set; } = "";          // mehrzeilig: Firma, Person, Straße, PLZ Ort
    public string Place { get; set; } = "";
    public DateTime Date { get; set; } = DateTime.Today;
    public string Reference { get; set; } = "";          // z. B. Kundennummer, Aktenzeichen
    /// <summary>DIN 5008: Form B (Anschriftfeld ab 45 mm, Standard) oder Form A (ab 27 mm, kleiner Briefkopf).</summary>
    public string Form { get; set; } = "B";
    /// <summary>Informationsblock: „Ihre Nachricht vom“ und „Unser Zeichen“ (freiwillig).</summary>
    public string YourMessage { get; set; } = "";
    public string OurReference { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Salutation { get; set; } = "Sehr geehrte Damen und Herren,";
    public string Body { get; set; } = "";
    public string Closing { get; set; } = "Mit freundlichen Grüßen";
    public string Attachments { get; set; } = "";
    /// <summary>F4: Bild der Unterschrift (PNG/JPEG). Ausdrücklich keine qualifizierte elektronische Signatur.</summary>
    public string SignatureFile { get; set; } = "";
    /// <summary>F3 Briefe: Falzmarken und Lochmarke nach DIN 5008 mitdrucken (DOCX/PDF und Vorschau).</summary>
    public bool PrintMarks { get; set; } = true;
    // Design (Wunsch 02.11.2026: z. B. Bewerbung „zeitgemäß in Blau mit schönen Elementen“) – „klassisch“ ist der reine DIN-5008-Brief ohne Gestaltung
    /// <summary>Stil: klassisch, modern, elegant, kreativ oder minimal.</summary>
    public string Design { get; set; } = "klassisch";
    /// <summary>Akzentfarbe als Hex (z. B. #1F5FA8) für Kopf, Linien und Betreff.</summary>
    public string Accent { get; set; } = "#1F5FA8";
    /// <summary>Zweite Farbe (z. B. Goldstreifen unter dem Navy-Band); leer = wie die Akzentfarbe.</summary>
    public string Accent2 { get; set; } = "";
    public string Font { get; set; } = "Arial";
    /// <summary>Kopf-Gestaltung: keiner, band, linie, seitenleiste, mittig, zweifarbig, fussband oder rahmen (siehe <see cref="LetterDesigns.Headers"/>).</summary>
    public string Header { get; set; } = "keiner";
    /// <summary>Zeile unter dem Namen, z. B. Beruf („Zahnmedizinische Fachangestellte“).</summary>
    public string Tagline { get; set; } = "";
    /// <summary>Bewerbungsfoto (Bilddatei), erscheint oben rechts.</summary>
    public string Photo { get; set; } = "";
    public bool Designed => Design != "klassisch" || Header != "keiner";
    public LetterDraft Copy() => (LetterDraft)MemberwiseClone();
}

/// <summary>Brief-Design: Stile mit passenden Voreinstellungen, erlaubte Werte, Anweisung für Claude. Die DIN-5008-Positionen (Anschriftfeld, Falzmarken) bleiben immer.</summary>
public static partial class LetterDesigns
{
    /// <summary>Fertige Vorlage wie in Canva: Schrift, Kopf-Layout und Farben passen zusammen (Wunsch 03.11.2026: viel mehr Farben und Designs).</summary>
    public sealed record Style(string Id, string Label, string Font, string Header, string Hint, string Accent = "#1F5FA8", string Accent2 = "");
    public static readonly Style[] Styles =
    [
        new("klassisch", "Klassisch (DIN 5008)", "Arial", "keiner", "Reiner Geschäftsbrief ohne Gestaltung", "#1F5FA8"),
        new("modern", "Modern", "Segoe UI", "band", "Farbband oben mit Name und Kontakt – zeitgemäß, z. B. für Bewerbungen", "#1F5FA8"),
        new("elegant", "Elegant", "Georgia", "linie", "Name in Akzentfarbe mit feiner Linie – seriös und ruhig", "#0F2E5C"),
        new("kreativ", "Kreativ", "Segoe UI", "seitenleiste", "Farbstreifen links, Name groß – für kreative Berufe", "#0E7C86"),
        new("minimal", "Minimal", "Calibri", "linie", "Schlicht, viel Weißraum, eine feine Akzentlinie", "#4A4F57"),
        new("frisch", "Frisch", "Calibri", "mittig", "Name mittig in Türkis – freundlich und offen", "#0F9D8A"),
        new("navy-gold", "Navy & Gold", "Georgia", "zweifarbig", "Dunkelblaues Band mit Goldstreifen – edel, z. B. für Kanzlei oder Führungskraft", "#1B2A4A", "#C9A227"),
        new("terrakotta", "Terrakotta", "Georgia", "seitenleiste", "Warmer Rotton als Seitenstreifen – handwerklich und herzlich", "#C0553A"),
        new("natur", "Natur", "Candara", "linie", "Waldgrün mit feiner Linie – ruhig und nachhaltig", "#3A7D44"),
        new("kontrast", "Kontrast", "Segoe UI", "zweifarbig", "Schwarzes Band mit gelbem Streifen – stark und auffällig", "#1A1A1A", "#F5C518"),
        new("rose", "Rosé", "Constantia", "mittig", "Beerenton, mittig gesetzt – fein und persönlich", "#B03A6F"),
        new("violett", "Violett", "Segoe UI", "fussband", "Name oben, Kontakt im Farbband unten – modern und klar", "#5B3CC4"),
        new("rahmen", "Rahmen", "Constantia", "rahmen", "Feiner Rahmen um die Seite – wie Briefpapier", "#455A64"),
        new("sonne", "Sonne", "Trebuchet MS", "band", "Warmes Orange als Band – fröhlich, z. B. für Kita oder Verein", "#D97706"),
        new("ozean", "Ozean", "Calibri", "zweifarbig", "Tiefblau mit hellem Streifen – frisch und vertrauensvoll", "#0B6E99", "#7FD1E8"),
        new("lavendel", "Lavendel", "Constantia", "mittig", "Sanftes Lila, mittig – ruhig und kreativ", "#7E57C2"),
        new("grafit", "Grafit", "Arial", "fussband", "Dunkelgrau mit Fußband – sachlich und modern", "#37474F"),
        new("bordeaux", "Bordeaux", "Georgia", "rahmen", "Weinrot mit Rahmen – klassisch-edel", "#8C2F39"),
        new("mint", "Mint", "Segoe UI", "linie", "Helles Grün mit Linie – leicht und freundlich", "#2E9E78"),
        new("koralle", "Koralle", "Trebuchet MS", "seitenleiste", "Korallrot als Streifen – lebendig", "#E4572E"),
    ];
    /// <summary>Schriften, die unter Windows mitkommen (Linux: ähnliche Ersatzschrift).</summary>
    public static readonly string[] Fonts = ["Arial", "Calibri", "Candara", "Constantia", "Corbel", "Segoe UI", "Georgia", "Garamond", "Verdana", "Trebuchet MS", "Tahoma"];
    public static readonly string[] Headers = ["keiner", "band", "linie", "seitenleiste", "mittig", "zweifarbig", "fussband", "rahmen"];
    public static readonly (string Id, string Label)[] HeaderLabels =
        [("band", "Farbband oben"), ("zweifarbig", "Band + Streifen"), ("linie", "Linie"), ("mittig", "Mittig"), ("seitenleiste", "Seitenleiste"), ("fussband", "Fußband"), ("rahmen", "Rahmen"), ("keiner", "Ohne")];
    /// <summary>Farbpalette (wie in Canva) – dunkel bis hell, alle auf Weiß gut lesbar.</summary>
    public static readonly (string Hex, string Name)[] Palette =
    [
        ("#1F5FA8", "Blau"), ("#0F2E5C", "Dunkelblau"), ("#1B2A4A", "Navy"), ("#0B6E99", "Ozean"), ("#0E7C86", "Petrol"), ("#0F9D8A", "Türkis"),
        ("#2E7D5B", "Grün"), ("#3A7D44", "Waldgrün"), ("#2E9E78", "Mint"), ("#6B8E23", "Oliv"), ("#B8862B", "Gold"), ("#D97706", "Orange"),
        ("#E4572E", "Koralle"), ("#C0553A", "Terrakotta"), ("#B3261E", "Rot"), ("#8C2F39", "Bordeaux"), ("#B03A6F", "Beere"), ("#C2185B", "Pink"),
        ("#7E57C2", "Lavendel"), ("#5B3CC4", "Violett"), ("#4A4F57", "Anthrazit"), ("#37474F", "Grafit"), ("#455A64", "Schiefer"), ("#1A1A1A", "Schwarz"),
    ];
    /// <summary>Zweite Farbe der Vorlage oder die Akzentfarbe.</summary>
    public static string Second(LetterDraft d) => HexRx().IsMatch(d.Accent2 ?? "") ? d.Accent2 : d.Accent;

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$")] private static partial Regex HexRx();

    /// <summary>Vorlage anwenden: Schrift, Kopf und Farben der Vorlage (danach frei änderbar).</summary>
    public static void Apply(LetterDraft d, string styleId)
    {
        var s = Styles.FirstOrDefault(x => x.Id == styleId) ?? Styles[0];
        d.Design = s.Id; d.Font = s.Font; d.Header = s.Header; d.Accent = s.Accent; d.Accent2 = s.Accent2;
    }

    /// <summary>Ungültige Werte (z. B. von Claude) auf sichere Werte zurücksetzen.</summary>
    public static void Normalize(LetterDraft d)
    {
        if (!Styles.Any(s => s.Id == d.Design)) d.Design = "klassisch";
        if (!HexRx().IsMatch(d.Accent ?? "")) d.Accent = "#1F5FA8";
        if (!HexRx().IsMatch(d.Accent2 ?? "")) d.Accent2 = "";
        if (!Fonts.Contains(d.Font)) d.Font = "Arial";
        if (!Headers.Contains(d.Header)) d.Header = d.Design == "klassisch" ? "keiner" : Styles.First(s => s.Id == d.Design).Header;
        d.Tagline = (d.Tagline ?? "").Trim(); if (d.Tagline.Length > 80) d.Tagline = d.Tagline[..80];
        d.Photo ??= "";
    }

    public const string Rule =
        "Der offene Brief liegt als „Brief.json“ im Projektordner – bearbeite genau diese Datei (gültiges JSON, Feldnamen beibehalten); Trendo zeigt jede Änderung sofort im Brief-Programm. " +
        "Text: Subject, Salutation, Body (Absätze mit Leerzeile), Closing, Recipient (mehrzeilig), Attachments; Absender: SenderName, SenderStreet, SenderCity, SenderContact. " +
        "Design, wenn der Nutzer es wünscht (z. B. „zeitgemäß in Blau“): Design = eine der Vorlagen (klassisch, modern, elegant, kreativ, minimal, frisch, navy-gold, terrakotta, natur, kontrast, rose, violett, rahmen, sonne, ozean, lavendel, grafit, bordeaux, mint, koralle); " +
        "Accent = Hex-Farbe wie #1F5FA8; Accent2 = zweite Farbe (optional, für zweifarbig); Font = Arial | Calibri | Candara | Constantia | Corbel | Segoe UI | Georgia | Garamond | Verdana | Trebuchet MS | Tahoma; " +
        "Header = keiner | band | linie | seitenleiste | mittig | zweifarbig | fussband | rahmen; Tagline = Zeile unter dem Namen (z. B. der Beruf); Photo = Bilddatei im Projekt (z. B. anhang/foto.jpg) für ein Bewerbungsfoto. " +
        "Halte DIN 5008 ein (Anschriftfeld, Datum, Betreff); Gestaltung nur im Kopf, mit Farbe sparsam und gut lesbar.";
}

public sealed record LetterCategory(string Id, string Label, string Subject, string Body, bool Legal = false, string Group = "Allgemein");
public sealed record LetterIssue(string Field, string Message, bool Blocking);

public static class Letters
{
    /// <summary>LETTER-002/004: Briefarten mit Vorlagen. Rechtlich heikle Arten tragen einen Hinweis – Trendo ersetzt keine Rechtsberatung.</summary>
    public static readonly LetterCategory[] Categories =
    [
        new("frei", "Freier Brief", "", ""),
        new("kuendigung", "Kündigung", "Kündigung meines Vertrags [Vertragsnummer]",
            "hiermit kündige ich den oben genannten Vertrag fristgerecht zum nächstmöglichen Zeitpunkt.\n\nBitte bestätigen Sie mir die Kündigung und das Vertragsende schriftlich.", Legal: true),
        new("widerspruch", "Widerspruch", "Widerspruch gegen Ihren Bescheid vom [Datum], Aktenzeichen [Az.]",
            "gegen den oben genannten Bescheid lege ich hiermit fristgerecht Widerspruch ein.\n\nBegründung:\n[Warum ist der Bescheid falsch?]\n\nBitte bestätigen Sie mir den Eingang dieses Widerspruchs.", Legal: true),
        new("mahnung", "Zahlungserinnerung", "Zahlungserinnerung zur Rechnung [Nummer] vom [Datum]",
            "sicher haben Sie übersehen, dass die oben genannte Rechnung über [Betrag] € noch offen ist.\n\nBitte überweisen Sie den Betrag bis zum [Datum] auf das bekannte Konto."),
        new("anfrage", "Anfrage / Angebot", "Anfrage: [Thema]",
            "ich interessiere mich für [Produkt/Leistung] und bitte Sie um ein unverbindliches Angebot.\n\nFolgende Punkte sind mir wichtig:\n[…]"),
        new("beschwerde", "Beschwerde / Reklamation", "Reklamation: [Produkt], Bestellung [Nummer]",
            "am [Datum] habe ich bei Ihnen [Produkt] gekauft. Leider [Mangel beschreiben].\n\nIch bitte Sie, den Mangel bis zum [Datum] zu beheben oder mir Ersatz zu liefern.", Legal: true),
        new("bewerbung", "Bewerbung", "Bewerbung als [Stelle]",
            "mit großem Interesse habe ich Ihre Stellenanzeige gelesen und bewerbe mich hiermit als [Stelle].\n\n[Warum passe ich gut?]\n\nÜber eine Einladung zu einem persönlichen Gespräch freue ich mich.", Group: "Beruf"),
        new("widerruf", "Widerruf (Kauf im Internet)", "Widerruf meiner Bestellung [Nummer] vom [Datum]",
            "hiermit widerrufe ich den von mir abgeschlossenen Vertrag über den Kauf der folgenden Waren: [Artikel].\n\nBestellt am [Datum], erhalten am [Datum].\n\nBitte erstatten Sie mir den Kaufpreis auf das bekannte Konto.", Legal: true, Group: "Verträge & Ämter"),
        new("umzug", "Adressänderung", "Neue Anschrift ab [Datum], Kundennummer [Nummer]",
            "ab dem [Datum] wohne ich unter folgender Anschrift:\n\n[Straße Hausnummer]\n[PLZ Ort]\n\nBitte ändern Sie meine Daten entsprechend.", Group: "Verträge & Ämter"),
    ];

    /// <summary>F1: Gruppen für die Vorlagen-Galerie (Reihenfolge der Anzeige).</summary>
    public static readonly string[] Groups = ["Allgemein", "Verträge & Ämter", "Geld & Einkauf", "Beruf"];
    public static string GroupOf(LetterCategory c) => c.Id switch { "kuendigung" or "widerspruch" => "Verträge & Ämter", "mahnung" or "anfrage" or "beschwerde" => "Geld & Einkauf", _ => c.Group };

    /// <summary>F2 Fristenrechner: Frist ab einem Tag in Tagen, Wochen oder Monaten. Endet sie auf Samstag/Sonntag, gilt der nächste Werktag
    /// (wie § 193 BGB; Feiertage kennt Trendo nicht – bitte selbst prüfen).</summary>
    public static (DateTime Date, bool Shifted) Deadline(DateTime start, int amount, string unit)
    {
        var d = (unit switch { "Wochen" => start.AddDays(7 * amount), "Monate" => start.AddMonths(amount), _ => start.AddDays(amount) }).Date;
        var shifted = false;
        while (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) { d = d.AddDays(1); shifted = true; }
        return (d, shifted);
    }

    /// <summary>Ersetzt den ersten Platzhalter „[Datum]“ (Text, dann Betreff). Liefert false, wenn keiner da ist.</summary>
    public static bool FillDate(LetterDraft d, DateTime date)
    {
        var t = date.ToString("dd.MM.yyyy", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));
        var i = d.Body.IndexOf("[Datum]", StringComparison.Ordinal);
        if (i >= 0) { d.Body = d.Body[..i] + t + d.Body[(i + 7)..]; return true; }
        i = d.Subject.IndexOf("[Datum]", StringComparison.Ordinal);
        if (i >= 0) { d.Subject = d.Subject[..i] + t + d.Subject[(i + 7)..]; return true; }
        return false;
    }

    // ---------- F3 Serienbrief: Felder «Spalte» oder {Spalte}; Anschrift aus den Spalten, wenn das Empfängerfeld leer ist ----------
    private static readonly Regex SerialField = new(@"«([^»\n]{1,40})»|\{\{?([^{}\n]{1,40})\}?\}");

    public static List<string> SerialFields(LetterDraft d) =>
        new[] { d.Recipient, d.Subject, d.Salutation, d.Body }.SelectMany(t => SerialField.Matches(t).Select(m => (m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim())).Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();

    public static List<LetterDraft> Serial(LetterDraft tpl, IReadOnlyList<string> headers, IEnumerable<IReadOnlyList<string>> rows)
    {
        var res = new List<LetterDraft>();
        foreach (var row in rows)
        {
            if (row.All(c => c.Trim().Length == 0)) continue;
            string V(params string[] names) { foreach (var n in names) { var i = headers.ToList().FindIndex(h => h.Trim().Equals(n, StringComparison.CurrentCultureIgnoreCase)); if (i >= 0 && i < row.Count && row[i].Trim().Length > 0) return row[i].Trim(); } return ""; }
            string Fill(string t) => SerialField.Replace(t, m => V((m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim()));
            var d = tpl.Copy();
            d.Subject = Fill(d.Subject); d.Salutation = Fill(d.Salutation); d.Body = Fill(d.Body);
            if (d.Recipient.Trim().Length > 0) d.Recipient = Fill(d.Recipient);
            else
            {
                var addr = V("Anschrift", "Adresse");
                if (addr.Length > 0) d.Recipient = addr.Replace("\r", "");
                else
                {
                    var name = V("Name") is { Length: > 0 } n ? n : string.Join(' ', new[] { V("Vorname"), V("Nachname") }.Where(x => x.Length > 0));
                    var plzOrt = (V("PLZ", "Postleitzahl") + " " + V("Ort", "Stadt")).Trim();
                    d.Recipient = string.Join("\n", new[] { V("Firma"), name, V("Straße", "Strasse"), plzOrt }.Where(x => x.Length > 0));
                }
            }
            res.Add(d);
        }
        return res;
    }

    public static LetterCategory Category(string id) => Categories.FirstOrDefault(c => c.Id == id) ?? Categories[0];

    public static void ApplyTemplate(LetterDraft d, string categoryId)
    {
        var c = Category(categoryId); d.Category = c.Id;
        if (c.Subject.Length > 0) d.Subject = c.Subject;
        if (c.Body.Length > 0) d.Body = c.Body;
    }

    private static readonly Regex Placeholder = new(@"\[[^\]\n]{1,40}\]");
    private static readonly Regex Plz = new(@"(^|\n)\s*(D-)?\d{5}\s+\S");

    /// <summary>LETTER-018: Fehlende Angaben und Unstimmigkeiten. Blockierend = so sollte der Brief nicht raus.</summary>
    public static IReadOnlyList<LetterIssue> Validate(LetterDraft d)
    {
        var l = new List<LetterIssue>();
        void Need(string v, string f, string m) { if (string.IsNullOrWhiteSpace(v)) l.Add(new(f, m, true)); }
        Need(d.SenderName, "Absender", "Dein Name fehlt.");
        Need(d.SenderStreet, "Absender", "Deine Straße fehlt.");
        Need(d.SenderCity, "Absender", "Deine PLZ und dein Ort fehlen.");
        Need(d.Recipient, "Empfänger", "Der Empfänger fehlt.");
        Need(d.Subject, "Betreff", "Der Betreff fehlt.");
        Need(d.Body, "Text", "Der Brieftext fehlt.");
        var rec = d.Recipient.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        if (rec.Length is > 0 and < 3) l.Add(new("Empfänger", "Die Anschrift wirkt unvollständig (Name, Straße, PLZ Ort).", true));
        if (rec.Length > 6) l.Add(new("Empfänger", "Das Anschriftfeld hat nach DIN 5008 höchstens 6 Zeilen.", true));
        if (rec.Length >= 3 && !Plz.IsMatch(d.Recipient)) l.Add(new("Empfänger", "In der Anschrift fehlt eine fünfstellige Postleitzahl (bei Auslandsbriefen ignorieren).", false));
        if (d.SenderCity.Length > 0 && !Regex.IsMatch(d.SenderCity, @"\d{4,5}")) l.Add(new("Absender", "Bei deinem Ort fehlt die Postleitzahl.", false));
        foreach (var (f, v) in new[] { ("Betreff", d.Subject), ("Text", d.Body), ("Empfänger", d.Recipient) })
            foreach (Match m in Placeholder.Matches(v)) l.Add(new(f, $"Platzhalter {m.Value} noch ausfüllen.", true));
        if (d.Subject.Length > 120) l.Add(new("Betreff", "Der Betreff ist sehr lang – kürzer ist besser lesbar.", false));
        if (d.Date.Date > DateTime.Today.AddDays(60) || d.Date.Date < DateTime.Today.AddYears(-1)) l.Add(new("Datum", "Das Datum wirkt ungewöhnlich.", false));
        var sal = d.Salutation.Trim();
        if (sal.Length == 0) l.Add(new("Anrede", "Die Anrede fehlt.", false));
        else if (sal.EndsWith(',') && d.Body.TrimStart().Length > 0 && char.IsUpper(d.Body.TrimStart()[0]) && !d.Body.TrimStart().StartsWith("Ich") )
            l.Add(new("Text", "Nach der Anrede mit Komma beginnt der Text klein (außer Namen und Nomen).", false));
        if (d.Closing.TrimEnd().EndsWith(',')) l.Add(new("Gruß", "Nach dem Gruß steht kein Komma (DIN 5008).", false));
        return l;
    }

    public static string FileStem(LetterDraft d)
    {
        var s = Regex.Replace(Placeholder.Replace(d.Subject, ""), @"[^\p{L}\p{N}]+", "-").Trim('-');
        if (s.Length > 50) s = s[..50].TrimEnd('-');
        return $"{d.Date:yyyy-MM-dd}-{(s.Length == 0 ? "brief" : s)}";
    }

    /// <summary>Informationsblock nach DIN 5008 (rechts neben dem Anschriftfeld): Zeichen, Nachricht vom, Ort und Datum.</summary>
    public static List<string> InfoBlock(LetterDraft d)
    {
        var l = new List<string>();
        if (d.Reference.Trim().Length > 0) l.Add("Ihr Zeichen: " + d.Reference.Trim());
        if (d.YourMessage.Trim().Length > 0) l.Add("Ihre Nachricht vom: " + d.YourMessage.Trim());
        if (d.OurReference.Trim().Length > 0) l.Add("Unser Zeichen: " + d.OurReference.Trim());
        l.Add((d.Place.Trim().Length > 0 ? d.Place.Trim() + ", " : "") + d.Date.ToString("d. MMMM yyyy", new System.Globalization.CultureInfo("de-DE")));
        return l;
    }

    /// <summary>Anschrift aus einem Adressbuch-Kontakt: Firma, Name, Straße, PLZ Ort.</summary>
    public static string RecipientOf(Contact c) =>
        string.Join("\n", new[] { c.Company, c.Name == c.Company ? "" : c.Name, c.Street, c.City }.Where(x => x.Trim().Length > 0).Select(x => x.Trim()));

    /// <summary>Anrede für einen Kontakt: „Guten Tag Vorname Nachname,“ (geschlechtsneutral, DIN-5008-üblich), nur Firma → „Sehr geehrte Damen und Herren,“.</summary>
    public static string SalutationFor(Contact c) => c.Name.Trim().Length == 0 || c.Name.Trim() == c.Company.Trim() ? "Sehr geehrte Damen und Herren," : $"Guten Tag {c.Name.Trim()},";

    /// <summary>Serienbrief an Kontakte: je Kontakt ein Brief; {Name}, {Vorname}, {Nachname}, {Firma}, {Ort} werden ersetzt; ohne eigenen Empfänger wird die Anschrift gesetzt,
    /// die Standard-Anrede persönlich. Kontakte ohne Straße oder Ort fallen heraus (Liste <paramref name="skipped"/>).</summary>
    public static List<LetterDraft> SerialFromContacts(LetterDraft tpl, IEnumerable<Contact> contacts, List<string>? skipped = null)
    {
        var res = new List<LetterDraft>();
        foreach (var c in contacts)
        {
            if (c.Street.Trim().Length == 0 || c.City.Trim().Length == 0) { skipped?.Add(c.Name); continue; }
            var parts = c.Name.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var city = Regex.Replace(c.City.Trim(), @"^\d{4,5}\s+", "");
            var map = new Dictionary<string, string>(StringComparer.CurrentCultureIgnoreCase) { ["Name"] = c.Name.Trim(), ["Vorname"] = parts.Length > 1 ? string.Join(' ', parts[..^1]) : c.Name.Trim(), ["Nachname"] = parts.Length > 0 ? parts[^1] : "", ["Firma"] = c.Company, ["Ort"] = city, ["Straße"] = c.Street, ["E-Mail"] = c.Email };
            string Fill(string t) => SerialField.Replace(t, m => map.TryGetValue((m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim(), out var v) ? v : m.Value);
            var d = tpl.Copy();
            d.Subject = Fill(d.Subject); d.Body = Fill(d.Body);
            d.Recipient = d.Recipient.Trim().Length > 0 ? Fill(d.Recipient) : RecipientOf(c);
            d.Salutation = d.Salutation.Trim() is "" or "Sehr geehrte Damen und Herren," ? SalutationFor(c) : Fill(d.Salutation);
            res.Add(d);
        }
        return res;
    }

    // ---------- LETTER-003/016: DOCX nach DIN 5008 Form B (Ränder 25/20 mm, Anschriftfeld ab 45 mm, Arial 11) ----------
    public static void WriteDocx(LetterDraft d, string path)
    {
        var body = new StringBuilder();
        LetterDesigns.Normalize(d);
        var font = d.Designed ? SecurityElement.Escape(d.Font) : "Arial"; var hex = d.Accent.TrimStart('#').ToUpperInvariant();
        string Run(string t, bool bold = false, int size = 22, string? color = null) =>
            $"<w:r><w:rPr><w:rFonts w:ascii=\"{font}\" w:hAnsi=\"{font}\" w:cs=\"{font}\"/>{(bold ? "<w:b/>" : "")}{(color is null ? "" : $"<w:color w:val=\"{color}\"/>")}<w:sz w:val=\"{size}\"/></w:rPr><w:t xml:space=\"preserve\">{SecurityElement.Escape(t)}</w:t></w:r>";
        void Para(string t, bool bold = false, int size = 22, int before = 0, int after = 0, string align = "left") =>
            body.Append($"<w:p><w:pPr><w:spacing w:before=\"{before}\" w:after=\"{after}\" w:line=\"264\" w:lineRule=\"auto\"/><w:jc w:val=\"{align}\"/></w:pPr>{Run(t, bold, size)}</w:p>");
        void Lines(string t, int after = 0) { foreach (var line in t.Replace("\r", "").Split('\n')) Para(line, after: after); }

        // Design-Kopf (Wunsch 02.11.2026): Name groß in Akzentfarbe (bzw. weiß auf Farbband), Zeile darunter, Kontakt, Linie in Akzentfarbe; Foto rechts
        byte[]? photo = d.Designed && Buero.Dokumentdatei.VorhandenesBild(d.Photo) is { } foto ? File.ReadAllBytes(foto) : null;
        var photoExt = photo is not null && photo.Length > 1 && photo[0] == 0x89 ? "png" : "jpeg";
        if (d.Designed)
        {
            var band = d.Header is "band" or "zweifarbig"; var fg = band ? "FFFFFF" : hex;
            var shd = (band ? $"<w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{hex}\"/>" : "") + (d.Header == "mittig" ? "<w:jc w:val=\"center\"/>" : "");
            var (pw, ph) = photo is null ? (0, 0) : XrPlus.ImageSize(photo);
            if (photo is not null && pw > 0 && ph > 0)
            {
                const long cx = 24L * 36000; var cy = cx * ph / pw; // 2,4 cm breit
                body.Append($"<w:p><w:pPr><w:jc w:val=\"right\"/><w:spacing w:before=\"0\" w:after=\"0\"/></w:pPr><w:r><w:drawing><wp:inline><wp:extent cx=\"{cx}\" cy=\"{cy}\"/><wp:docPr id=\"2\" name=\"Foto\" descr=\"Foto\"/><a:graphic><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"><pic:pic><pic:nvPicPr><pic:cNvPr id=\"2\" name=\"foto.{photoExt}\"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed=\"rIdPhoto\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{cx}\" cy=\"{cy}\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>");
            }
            else photo = null;
            body.Append($"<w:p><w:pPr>{shd}<w:spacing w:before=\"0\" w:after=\"0\"/></w:pPr>{Run(d.SenderName, true, 36, fg)}</w:p>");
            if (d.Tagline.Length > 0) body.Append($"<w:p><w:pPr>{shd}<w:spacing w:before=\"0\" w:after=\"0\"/></w:pPr>{Run(d.Tagline, false, 20, band ? "FFFFFF" : "5C6B7A")}</w:p>");
            var contact = string.Join(" · ", new[] { d.SenderStreet, d.SenderCity, d.SenderContact }.Where(s => s.Trim().Length > 0));
            var hex2 = LetterDesigns.Second(d).TrimStart('#').ToUpperInvariant();
            var line = d.Header switch
            {
                "linie" or "seitenleiste" or "rahmen" or "mittig" => $"<w:pBdr><w:bottom w:val=\"single\" w:sz=\"8\" w:space=\"4\" w:color=\"{hex}\"/></w:pBdr>",
                "zweifarbig" => $"<w:pBdr><w:bottom w:val=\"single\" w:sz=\"24\" w:space=\"0\" w:color=\"{hex2}\"/></w:pBdr>", // Streifen in der zweiten Farbe
                _ => "",
            };
            body.Append($"<w:p><w:pPr>{shd}{line}<w:spacing w:before=\"0\" w:after=\"0\"/></w:pPr>{Run(contact, false, 16, band ? "FFFFFF" : "5C6B7A")}</w:p>");
        }
        // Rücksendeangabe (klein) im Anschriftfeld; Seite beginnt bei 45 mm → 1 Zeile darüber (mit Design-Kopf entsprechend weniger Abstand)
        Para($"{d.SenderName} · {d.SenderStreet} · {d.SenderCity}", size: 16, before: d.Designed ? (d.Form == "A" ? 120 : 420) : d.Form == "A" ? 397 : 1134); // Form A: Anschriftfeld ab 27 mm, Form B ab 45 mm
        Lines(d.Recipient);
        // Informationsblock rechtsbündig: Datum (und Zeichen)
        var info = string.Join("\n", InfoBlock(d));
        var first = true;
        foreach (var line in info.Split('\n')) { Para(line, before: first ? 480 : 0, align: "right"); first = false; }
        if (d.Designed) body.Append($"<w:p><w:pPr><w:spacing w:before=\"480\" w:after=\"240\"/></w:pPr>{Run(d.Subject, true, 22, hex)}</w:p>"); // Betreff in Akzentfarbe
        else Para(d.Subject, bold: true, before: 480, after: 240);
        Para(d.Salutation, after: 240);
        foreach (var block in d.Body.Replace("\r", "").Split("\n\n")) { Lines(block); Para("", after: 0); }
        Para(d.Closing, before: 0);
        byte[]? sig = Buero.Dokumentdatei.VorhandenesBild(d.SignatureFile) is { } sigBild ? File.ReadAllBytes(sigBild) : null;
        var (sw, sh) = sig is null ? (0, 0) : XrPlus.ImageSize(sig);
        var sigExt = sig is not null && sig[0] == 0x89 ? "png" : "jpeg";
        if (sig is not null && sw > 0 && sh > 0)
        {
            const long cx = 45L * 36000; var cy = cx * sh / sw; // 4,5 cm breit
            body.Append($"<w:p><w:pPr><w:spacing w:before=\"120\" w:after=\"0\"/></w:pPr><w:r><w:drawing><wp:inline><wp:extent cx=\"{cx}\" cy=\"{cy}\"/><wp:docPr id=\"1\" name=\"Unterschrift\" descr=\"Unterschrift\"/><a:graphic><a:graphicData uri=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"><pic:pic><pic:nvPicPr><pic:cNvPr id=\"1\" name=\"unterschrift.{sigExt}\"/><pic:cNvPicPr/></pic:nvPicPr><pic:blipFill><a:blip r:embed=\"rIdSig\"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill><pic:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{cx}\" cy=\"{cy}\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></pic:spPr></pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r></w:p>");
            Para(d.SenderName);
        }
        else { sig = null; Para(d.SenderName, before: 720); }
        if (d.Attachments.Trim().Length > 0) { Para("Anlagen", bold: true, before: 360); Lines(d.Attachments.Trim()); }
        if (d.SenderContact.Trim().Length > 0) Para(d.SenderContact.Trim(), size: 16, before: 480);

        var hdr = d.PrintMarks ? MarksHeader(d.Form == "A") : null;
        string? ftr = null;
        if (d.Designed && d.Header == "fussband")
        {
            var c = string.Join("  ·  ", new[] { d.SenderName, d.SenderStreet, d.SenderCity, d.SenderContact }.Where(x => x.Trim().Length > 0));
            ftr = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:ftr xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\">" +
                  $"<w:p><w:pPr><w:shd w:val=\"clear\" w:color=\"auto\" w:fill=\"{hex}\"/><w:jc w:val=\"center\"/><w:spacing w:before=\"80\" w:after=\"80\"/></w:pPr>{Run(c, false, 17, "FFFFFF")}</w:p></w:ftr>";
        }
        var borders = d.Designed && d.Header == "rahmen"
            ? $"<w:pgBorders w:offsetFrom=\"page\"><w:top w:val=\"single\" w:sz=\"8\" w:space=\"22\" w:color=\"{hex}\"/><w:left w:val=\"single\" w:sz=\"8\" w:space=\"22\" w:color=\"{hex}\"/><w:bottom w:val=\"single\" w:sz=\"8\" w:space=\"22\" w:color=\"{hex}\"/><w:right w:val=\"single\" w:sz=\"8\" w:space=\"22\" w:color=\"{hex}\"/></w:pgBorders>" : "";
        var doc = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:document xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:pic=\"http://schemas.openxmlformats.org/drawingml/2006/picture\"><w:body>" + Office.DocxFormat.MitSchlussabsatz(body.ToString()) +
                  "<w:sectPr>" + (hdr is null ? "" : "<w:headerReference w:type=\"default\" r:id=\"rIdMarks\"/>") + (ftr is null ? "" : "<w:footerReference w:type=\"default\" r:id=\"rIdFoot\"/>") + "<w:pgSz w:w=\"11906\" w:h=\"16838\"/><w:pgMar w:top=\"1134\" w:right=\"1134\" w:bottom=\"1134\" w:left=\"1418\" w:header=\"709\" w:footer=\"709\" w:gutter=\"0\"/>" + borders + "</w:sectPr></w:body></w:document>";
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var tmpRest = AtomicFile.Zwischen(path); var tmp = tmpRest.Path; // T-0813 K2/K3: eindeutige Zwischendatei, beim Fehler gelöscht
        using (var fs = File.Create(tmp))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            void Add(string n, string c) { using var w = new StreamWriter(zip.CreateEntry(n).Open(), new UTF8Encoding(false)); w.Write(c); }
            Add("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" + string.Concat(new[] { sig is null ? null : sigExt, photo is null ? null : photoExt }.OfType<string>().Distinct().Select(e => $"<Default Extension=\"{e}\" ContentType=\"image/{e}\"/>")) + "<Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml\"/>" +
                (hdr is null ? "" : "<Override PartName=\"/word/header1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.header+xml\"/>") +
                (ftr is null ? "" : "<Override PartName=\"/word/footer1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml\"/>") + "</Types>");
            Add("_rels/.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"word/document.xml\"/></Relationships>");
            Add("word/document.xml", doc);
            if (hdr is not null) Add("word/header1.xml", hdr);
            if (ftr is not null) Add("word/footer1.xml", ftr);
            if (sig is not null || photo is not null || hdr is not null || ftr is not null)
            {
                const string img = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/image";
                Add("word/_rels/document.xml.rels", "<?xml version=\"1.0\" encoding=\"UTF-8\"?><Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
                    (sig is null ? "" : $"<Relationship Id=\"rIdSig\" Type=\"{img}\" Target=\"media/unterschrift.{sigExt}\"/>") + (photo is null ? "" : $"<Relationship Id=\"rIdPhoto\" Type=\"{img}\" Target=\"media/foto.{photoExt}\"/>") +
                    (hdr is null ? "" : "<Relationship Id=\"rIdMarks\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/header\" Target=\"header1.xml\"/>") +
                    (ftr is null ? "" : "<Relationship Id=\"rIdFoot\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer\" Target=\"footer1.xml\"/>") + "</Relationships>");
                if (sig is not null) { using var st = zip.CreateEntry($"word/media/unterschrift.{sigExt}").Open(); st.Write(sig); }
                if (photo is not null) { using var pt = zip.CreateEntry($"word/media/foto.{photoExt}").Open(); pt.Write(photo); }
            }
        }
        SafeFile.Move(tmp, path);
    }

    /// <summary>DIN 5008: Falzmarken (Form B 105/210 mm, Form A 87/192 mm) und Lochmarke (148,5 mm) am linken Rand, 3 mm vom Blattrand.</summary>
    public static IReadOnlyList<(string Name, double Y, double Length)> Marks(bool formA) =>
        [("Falzmarke", formA ? 87 : 105, 5), ("Lochmarke", 148.5, 7), ("Falzmarke", formA ? 192 : 210, 5)];

    /// <summary>Kopfzeile mit den Marken als verankerte Linien relativ zur Seite (Word und LibreOffice), hinter dem Text.</summary>
    static string MarksHeader(bool formA)
    {
        const long Mm = 36000; var sb = new StringBuilder(); var id = 100;
        foreach (var (name, y, len) in Marks(formA))
        {
            var cx = (long)(len * Mm);
            sb.Append($"<w:r><w:drawing><wp:anchor distT=\"0\" distB=\"0\" distL=\"0\" distR=\"0\" simplePos=\"0\" relativeHeight=\"{id}\" behindDoc=\"1\" locked=\"1\" layoutInCell=\"1\" allowOverlap=\"1\">" +
                $"<wp:simplePos x=\"0\" y=\"0\"/><wp:positionH relativeFrom=\"page\"><wp:posOffset>{3 * Mm}</wp:posOffset></wp:positionH><wp:positionV relativeFrom=\"page\"><wp:posOffset>{(long)(y * Mm)}</wp:posOffset></wp:positionV>" +
                $"<wp:extent cx=\"{cx}\" cy=\"0\"/><wp:effectExtent l=\"0\" t=\"0\" r=\"0\" b=\"0\"/><wp:wrapNone/><wp:docPr id=\"{id}\" name=\"{name}\"/><wp:cNvGraphicFramePr/>" +
                $"<a:graphic><a:graphicData uri=\"http://schemas.microsoft.com/office/word/2010/wordprocessingShape\"><wps:wsp><wps:cNvCnPr/><wps:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"{cx}\" cy=\"0\"/></a:xfrm>" +
                "<a:prstGeom prst=\"line\"><a:avLst/></a:prstGeom><a:ln w=\"6350\"><a:solidFill><a:srgbClr val=\"808080\"/></a:solidFill></a:ln></wps:spPr><wps:bodyPr/></wps:wsp></a:graphicData></a:graphic></wp:anchor></w:drawing></w:r>");
            id++;
        }
        return "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><w:hdr xmlns:w=\"http://schemas.openxmlformats.org/wordprocessingml/2006/main\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" " +
               "xmlns:wp=\"http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:wps=\"http://schemas.microsoft.com/office/word/2010/wordprocessingShape\">" +
               $"<w:p><w:pPr><w:spacing w:before=\"0\" w:after=\"0\" w:line=\"20\" w:lineRule=\"exact\"/></w:pPr>{sb}</w:p></w:hdr>";
    }

    /// <summary>Reiner Text der DOCX (für Vorschau/Tests).</summary>
    public static string ReadDocxText(string path)
    {
        using var z = ZipFile.OpenRead(path);
        using var r = new StreamReader(z.GetEntry("word/document.xml")!.Open());
        var x = r.ReadToEnd();
        return System.Net.WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(x, "</w:p>", "\n"), "<[^>]+>", ""));
    }
}

/// <summary>LETTER-022: Briefarchiv im Projektordner\Briefe – jede Speicherung ist eine neue Version, nichts wird überschrieben.</summary>
public sealed class LetterArchive(string projectsFolder)
{
    public string Dir => Path.Combine(projectsFolder, "Briefe");
    private static readonly JsonSerializerOptions J = new() { WriteIndented = true };

    public (string Docx, string Json, int Version) Save(LetterDraft d)
    {
        Directory.CreateDirectory(Dir);
        var stem = Letters.FileStem(d); var v = 1;
        while (File.Exists(Path.Combine(Dir, Name(stem, v) + ".docx"))) v++;
        var docx = Path.Combine(Dir, Name(stem, v) + ".docx"); var json = Path.ChangeExtension(docx, ".trendo-brief.json");
        Letters.WriteDocx(d, docx);
        AtomicFile.WriteAllText(json, JsonSerializer.Serialize(d, J)); // T-0708: nie eine halbe Briefdatei
        return (docx, json, v);
    }
    private static string Name(string stem, int v) => v == 1 ? stem : $"{stem}-v{v}";

    public IReadOnlyList<string> List() => Directory.Exists(Dir) ? Directory.GetFiles(Dir, "*.docx").OrderByDescending(File.GetLastWriteTimeUtc).ToList() : [];

    /// <summary>Wunsch 02.11.2026: Brief löschen – Word-Datei, Entwurf und PDF gemeinsam in den Trendo-Papierkorb (zurückholbar).</summary>
    public LetterTrash.Entry? Delete(string docx) =>
        Path.GetFullPath(Path.GetDirectoryName(docx)!).Equals(Path.GetFullPath(Dir), StringComparison.OrdinalIgnoreCase)
            ? new LetterTrash(projectsFolder).Move("Brief " + Path.GetFileNameWithoutExtension(docx), "brief", docx, Path.ChangeExtension(docx, ".trendo-brief.json"), Path.ChangeExtension(docx, ".pdf"))
            : throw new ArgumentException("Nur Briefe aus dem Ordner „Briefe“.");
    public static LetterDraft? Load(string docx)
    {
        var j = Path.ChangeExtension(docx, ".trendo-brief.json");
        try { return File.Exists(j) ? JsonSerializer.Deserialize<LetterDraft>(File.ReadAllText(j)) : null; } catch (JsonException) { return null; }
    }
}

/// <summary>SYS-10/LETTER-016: PDF über LibreOffice im Hintergrund (ohne Fenster), mit Zeitlimit.</summary>
public static class PdfExport
{
    public static Task<(bool Ok, string Message, string? Pdf)> ConvertAsync(IProcessRunner run, string soffice, string input, CancellationToken ct = default) => ConvertToAsync(run, soffice, input, "pdf", ct);

    /// <summary>LETTER-016: pdf oder odt. Ergebnis mit SHA-256 im Protokoll.</summary>
    public static async Task<(bool Ok, string Message, string? Pdf)> ConvertToAsync(IProcessRunner run, string soffice, string input, string format, CancellationToken ct = default)
    {
        if (format is not ("pdf" or "odt" or "docx")) throw new ArgumentException("Format");
        var outDir = Path.GetDirectoryName(Path.GetFullPath(input))!;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(TimeSpan.FromSeconds(90));
        // Eigenes LibreOffice-Profil pro Aufruf: parallele Exporte und ein offenes LibreOffice stören sich sonst (Exit 1).
        var profile = Path.Combine(Path.GetTempPath(), "trendo-lo-" + Guid.NewGuid().ToString("N"));
        try
        {
            var (exit, output) = await run.RunAsync(soffice, $"\"-env:UserInstallation={new Uri(profile).AbsoluteUri}\" --headless --norestore --convert-to {format} --outdir \"{outDir}\" \"{input}\"", null, cts.Token);
            var pdf = Path.ChangeExtension(input, "." + format);
            return exit == 0 && File.Exists(pdf) ? (true, $"{format.ToUpperInvariant()} erstellt (SHA-256 {LetterKit.Sha(pdf)[..16]}…)", pdf) : (false, $"LibreOffice meldet Fehler (Exit {exit})", null);
        }
        catch (OperationCanceledException) { return (false, "LibreOffice hat zu lange gebraucht und wurde beendet", null); }
        // T-0729: LibreOffice gibt das Profil nach dem Beenden oft erst nach Sekunden frei. RunAsync ist hier schon zurück (Prozess beendet bzw. beim
        // Abbruch beendet); die Wiederholungen warten mit Task.Delay im Thread-Pool und blockieren den Oberflächen-Thread nicht.
        finally { await TempDir.DeleteAsync(profile, attempts: 25, delayMs: 200).ConfigureAwait(false); }
    }
}

/// <summary>LETTER-012: Tesseract (deu) mit TSV-Ausgabe – Unsicherheiten werden markiert.</summary>
public static class Ocr
{
    public static readonly string[] ImageExt = [".png", ".jpg", ".jpeg", ".tif", ".tiff", ".bmp", ".webp"];
    /// <summary>Deutsches Sprachpaket (tessdata_fast, Apache-2.0) – pro Benutzer, ohne Admin, mit festem SHA-256.</summary>
    public const string GermanUrl = "https://github.com/tesseract-ocr/tessdata_fast/raw/main/deu.traineddata";
    public const string GermanSha256 = "19D219BBB6672C869D20A9636C6816A81EB9A71796CB93EBE0CB1530E2CDB22D";
    public static string UserTessdata(string dataRoot) => Path.Combine(dataRoot, "tessdata");
    public static bool HasUserGerman(string dataRoot) => File.Exists(Path.Combine(UserTessdata(dataRoot), "deu.traineddata"));

    public static async Task<IReadOnlyList<string>> LanguagesAsync(IProcessRunner run, string tesseract, string? tessdata = null)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var (_, o) = await run.RunAsync(tesseract, (tessdata is null ? "" : $"--tessdata-dir \"{tessdata}\" ") + "--list-langs", null, cts.Token);
            return o.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(l => !l.Contains(' ') && !l.Contains(':')).ToList();
        }
        catch (OperationCanceledException) { return []; }
    }

    /// <summary>Lädt deu.traineddata in den Benutzerordner; falscher Hash → Datei wird verworfen.</summary>
    public static async Task<(bool Ok, string Message)> DownloadGermanAsync(Func<string, Task<Stream>> fetch, string dataRoot, AuditLog audit, Principal by, string url = GermanUrl, string sha = GermanSha256)
    {
        var dir = UserTessdata(dataRoot); Directory.CreateDirectory(dir);
        var tmp = Path.Combine(dir, "deu.traineddata.part");
        try
        {
            await using (var s = await fetch(url)) await using (var f = File.Create(tmp)) await s.CopyToAsync(f);
            var got = LetterKit.Sha(tmp);
            if (got != sha) { File.Delete(tmp); audit.Append(by.Name, "ocr.lang.rejected", got); return (false, "Download verworfen: Prüfsumme stimmt nicht."); }
            SafeFile.Move(tmp, Path.Combine(dir, "deu.traineddata"));
            audit.Append(by.Name, "ocr.lang.installed", $"deu sha={got[..16]}");
            return (true, "Deutsches Sprachpaket installiert (1,5 MB, Apache-2.0).");
        }
        catch (Exception e) when (e is not OutOfMemoryException) { try { File.Delete(tmp); } catch { } return (false, "Download fehlgeschlagen: " + e.Message); }
    }

    public static async Task<(bool Ok, string Text, double Confidence, List<string> Unreadable, string Message)> RunAsync(IProcessRunner run, string tesseract, string image, CancellationToken ct = default, string? tessdata = null, string lang = "deu")
    {
        if (!ImageExt.Contains(Path.GetExtension(image).ToLowerInvariant())) return (false, "", 0, [], "Bitte ein Foto oder einen Scan als Bild (PNG/JPG/TIFF) wählen. PDF-Scans: Seite als Bild speichern.");
        var outBase = Path.Combine(Path.GetTempPath(), "trendo-ocr-" + Guid.NewGuid().ToString("N"));
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(TimeSpan.FromSeconds(120));
        try
        {
            var (exit, output) = await run.RunAsync(tesseract, (tessdata is null ? "" : $"--tessdata-dir \"{tessdata}\" ") + $"\"{image}\" \"{outBase}\" -l {lang} -c tessedit_create_tsv=1 -c tessedit_create_txt=0", null, cts.Token);
            if (exit != 0 || !File.Exists(outBase + ".tsv")) return (false, "", 0, [], $"Texterkennung fehlgeschlagen (Exit {exit}). Ist das deutsche Sprachpaket installiert?");
            var (text, conf, bad) = LetterKit.ParseTesseractTsv(File.ReadAllText(outBase + ".tsv"));
            return (true, text, conf, bad, $"Erkannt ({lang}) mit durchschnittlich {conf:0} % Sicherheit, {bad.Count} unsichere Wörter markiert.");
        }
        catch (OperationCanceledException) { return (false, "", 0, [], "Texterkennung hat zu lange gebraucht."); }
        finally { TempDir.Delete(outBase + ".tsv"); }
    }
}

/// <summary>LETTER-020: Korrekturlesen – sichtbare Prüfhinweise, nichts wird still geändert.</summary>
public static class Proofread
{
    public static IReadOnlyList<string> Check(LetterDraft d)
    {
        var l = new List<string>(); var t = d.Body;
        foreach (Match m in Regex.Matches(t, @"\b(\w+)\s+\1\b", RegexOptions.IgnoreCase)) l.Add($"Doppeltes Wort: „{m.Value}“");
        if (Regex.IsMatch(t, @"[^\S\n]{2,}")) l.Add("Doppelte Leerzeichen im Text.");
        foreach (var s in Regex.Split(t, @"(?<=[.!?])\s+")) if (s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 35) l.Add($"Sehr langer Satz ({s.Split(' ').Length} Wörter): „{s[..Math.Min(50, s.Length)]}…“");
        if (Regex.IsMatch(t, @" [,.;:!?]")) l.Add("Leerzeichen vor Satzzeichen.");
        if (Regex.IsMatch(t, @"!{2,}|\?{2,}")) l.Add("Mehrfache Ausrufe-/Fragezeichen wirken unsachlich.");
        if (Regex.IsMatch(t, @"\b[A-ZÄÖÜ]{6,}\b")) l.Add("Wörter in GROSSBUCHSTABEN wirken wie Schreien.");
        foreach (var (wrong, right) in new[] { ("seid langem", "seit langem"), ("wiederrum", "wiederum"), ("Standart", "Standard"), ("vorraus", "voraus"), ("nähmlich", "nämlich"), ("Addresse", "Adresse"), ("tod langweilig", "todlangweilig"), ("Rechtsanwält ", "Rechtsanwalt "), ("bezüglich Ihres", "bezüglich Ihres") }.Where(x => x.Item1 != x.Item2))
            if (t.Contains(wrong, StringComparison.OrdinalIgnoreCase)) l.Add($"Rechtschreibung: „{wrong}“ → „{right}“?");
        if (d.SenderName.Trim().Length == 0) l.Add("Unterschriftsbereich: Name fehlt.");
        return l;
    }
}
