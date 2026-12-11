using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Trendo.Core.Business;

// ===================== STUDIO-EXPENSE-01 „Belege & Spesen“ (T-0820a, Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach der Arbeitsweise von Pleo (Hauptvorbild: Verpflegungs- und Kilometerpauschale), Candis und Circula (Belegerfassung, DATEV-Export),
// Lexware Office (Beleg-Upload) und SAP Concur (Regelprüfung) – nur Vorbild, kein Code, keine Texte (Analyse docs/claude/vorbilder/spesen-pleo-candis.md).
// Werte mit Stand und Quelle, einstellbar. Keine Steuerberatung.

/// <summary>Ein Beleg (Quittung, Rechnung). Betrag brutto; Steuersatz 19/7/0 %.</summary>
public sealed class SpesenBeleg
{
    public string Id { get; set; } = "";
    public string Datum { get; set; } = "";
    public string Haendler { get; set; } = "";
    public decimal Brutto { get; set; }
    public decimal Satz { get; set; } = 19;
    public string Kategorie { get; set; } = "Sonstiges";
    /// <summary>„privat ausgelegt“ (wird erstattet) oder „Firmenkonto“ (nur Nachweis).</summary>
    public string Zahlart { get; set; } = "privat ausgelegt";
    public string Notiz { get; set; } = "";
    /// <summary>Kopie des Belegs im Ordner „Spesen/Belege“ (Foto, PDF, Scan) – nur der Dateiname; leer = noch keine Datei. Geöffnet wird sie
    /// ausschließlich über <see cref="Spesen.BelegPfad"/> (ältere Dokumente mit vollem Pfad gehen, solange er im Belege-Ordner liegt).</summary>
    public string Datei { get; set; } = "";
    /// <summary>Erkannter Text (Texterkennung) – nur zur Ansicht.</summary>
    public string Erkannt { get; set; } = "";
    /// <summary>„hand“ oder „texterkennung“.</summary>
    public string Quelle { get; set; } = "hand";
    /// <summary>Bewirtung: Anlass und Teilnehmer (Pflicht nach § 4 Abs. 5 Nr. 2 EStG).</summary>
    public string Anlass { get; set; } = "";
    public string Teilnehmer { get; set; } = "";
    public string Reise { get; set; } = "";
}

/// <summary>Eine Dienstreise: Beginn und Ende (Datum und Uhrzeit), gefahrene Kilometer, gestellte Mahlzeiten je Tag (F, M, A).</summary>
public sealed class SpesenReise
{
    public string Id { get; set; } = "";
    public string Zweck { get; set; } = "";
    public string Ziel { get; set; } = "";
    /// <summary>„yyyy-MM-ddTHH:mm“.</summary>
    public string Beginn { get; set; } = "";
    public string Ende { get; set; } = "";
    public decimal Km { get; set; }
    /// <summary>pkw, motor (andere motorbetriebene Fahrzeuge) oder keins.</summary>
    public string Fahrzeug { get; set; } = "pkw";
    /// <summary>Je Reisetag die gestellten Mahlzeiten, z. B. ["", "FM", "F"].</summary>
    public List<string> Mahlzeiten { get; set; } = [];
    /// <summary>T-0820k (W4): mit Übernachtung außerhalb der Wohnung. Ältere Dokumente ohne das Feld gelten als „mit“ (bisheriges Verhalten).
    /// Ohne Übernachtung über Mitternacht gibt es nur einmal die kleine Pauschale (§ 9 Abs. 4a Satz 3 Nr. 3 Halbsatz 2 EStG).</summary>
    public bool MitUebernachtung { get; set; } = true;
}

/// <summary>Pauschalen mit Stand und Quelle (einstellbar).</summary>
public sealed class SpesenSaetze
{
    public decimal Tag24 { get; set; } = 28m;
    public decimal Tag8 { get; set; } = 14m;
    public decimal KmPkw { get; set; } = 0.30m;
    public decimal KmMotor { get; set; } = 0.20m;
    /// <summary>Kürzung in Prozent der 24-Stunden-Pauschale.</summary>
    public decimal KuerzungFrueh { get; set; } = 20m;
    public decimal KuerzungMahlzeit { get; set; } = 40m;
    public string Stand { get; set; } = Spesen.StandVorgabe;
    public string Quelle { get; set; } = Spesen.QuelleVorgabe;
}

public sealed class SpesenBuch
{
    public string Person { get; set; } = "";
    public string Zeitraum { get; set; } = "";
    public SpesenSaetze Saetze { get; set; } = new();
    public List<SpesenBeleg> Belege { get; set; } = [];
    public List<SpesenReise> Reisen { get; set; } = [];
    /// <summary>T-0820k (W5): Gegen welches Konto privat Ausgelegtes und die Pauschalen gebucht werden: „verbindlichkeit“ (Erstattung an die Person) oder „privateinlage“.</summary>
    public string Auslage { get; set; } = "verbindlichkeit";
    /// <summary>Eigenes Konto dafür; leer = Vorschlag nach Kontenrahmen (<see cref="Spesen.AuslageVorschlag"/>).</summary>
    public string AuslageKonto { get; set; } = "";
}

public sealed record VerpflegungsTag(DateOnly Tag, double Stunden, decimal Pauschale, decimal Kuerzung, string Gestellt)
{
    public decimal Betrag => Math.Max(0, Pauschale - Kuerzung);
}
public sealed record ReiseSumme(IReadOnlyList<VerpflegungsTag> Tage, decimal Verpflegung, decimal Fahrt, decimal Belege)
{
    public decimal Gesamt => Verpflegung + Fahrt + Belege;
}
public sealed record SpesenKategorieSumme(string Kategorie, decimal Brutto, decimal Netto, decimal Vorsteuer, int Anzahl);
public sealed record SpesenSumme(IReadOnlyList<SpesenKategorieSumme> Kategorien, decimal Verpflegung, decimal Fahrt, decimal Vorsteuer, decimal Erstattung, decimal FirmaBezahlt)
{
    public decimal Belege => Kategorien.Sum(k => k.Brutto);
}
/// <summary>Was die Texterkennung auf dem Beleg gefunden hat (null = nicht gefunden).</summary>
public sealed record BelegVorschlag(DateOnly? Datum, decimal? Betrag, decimal? Satz, string? Haendler, string? Kategorie);

public static partial class Spesen
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const string StandVorgabe = "06.12.2026";
    public const string QuelleVorgabe = "§ 9 Abs. 4a EStG (Verpflegung 14 €/28 €, Kürzung 20 %/40 %), § 9 Abs. 1 Satz 3 Nr. 4a EStG mit § 5 BRKG (0,30 €/km Pkw, 0,20 €/km andere) – gesetze-im-internet.de, geprüft 06.12.2026. Keine Steuerberatung.";
    public const int MaxBelege = 5000, MaxReisen = 500;
    public static readonly string[] Kategorien = ["Reisekosten", "Übernachtung", "Fahrtkosten", "Bewirtung", "Büromaterial", "Software", "Fachliteratur", "Porto", "Telefon & Internet", "Werbung", "Sonstiges"];
    public static readonly string[] Zahlarten = ["privat ausgelegt", "Firmenkonto"];
    /// <summary>Bewirtungskosten: 70 % abziehbar (§ 4 Abs. 5 Satz 1 Nr. 2 EStG), Vorsteuer voll (§ 15 Abs. 1a Satz 2 UStG).</summary>
    public const decimal BewirtungAbziehbar = 70m;
    public const decimal Kleinbetrag = 250m;

    public static JsonObject Neu() => BizJson.To(new SpesenBuch());
    public static SpesenBuch Lesen(JsonObject d) => BizJson.From<SpesenBuch>(d);
    public static JsonObject Json(SpesenBuch b) => BizJson.To(b);

    public static decimal Netto(SpesenBeleg b) => b.Satz == 0 ? b.Brutto : Math.Round(b.Brutto / (1 + b.Satz / 100m), 2, MidpointRounding.AwayFromZero);
    public static decimal Vorsteuer(SpesenBeleg b) => b.Brutto - Netto(b);

    static DateTime? Zeit(string s) => DateTime.TryParseExact((s ?? "").Trim(), ["yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm", "dd.MM.yyyy HH:mm", "d.M.yyyy H:mm"], De, DateTimeStyles.None, out var t) ? t : null;
    public static string ZeitIso(DateTime t) => t.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
    public static string ZeitText(string iso) => Zeit(iso) is { } t ? t.ToString("dd.MM.yyyy HH:mm", De) : iso;
    public static DateTime? ZeitLesen(string s) => Zeit(s);

    /// <summary>Verpflegungsmehraufwand je Kalendertag (§ 9 Abs. 4a EStG): eintägig mehr als 8 Stunden → kleine Pauschale; mehrtägig An- und Abreisetag kleine,
    /// volle Zwischentage große Pauschale. Gestellte Mahlzeiten kürzen um 20 % (Frühstück) bzw. 40 % (Mittag, Abend) der großen Pauschale, nie unter 0.</summary>
    public static List<VerpflegungsTag> Verpflegung(SpesenReise r, SpesenSaetze s)
    {
        if (Zeit(r.Beginn) is not { } von || Zeit(r.Ende) is not { } bis) throw new FormatException("Beginn und Ende der Reise bitte als Datum mit Uhrzeit eintragen (TT.MM.JJJJ HH:MM).");
        if (bis <= von) throw new ArgumentException("Das Ende der Reise liegt vor dem Beginn.");
        if ((bis - von).TotalDays > 92) throw new ArgumentException("Eine Reise darf höchstens drei Monate dauern (Dreimonatsfrist).");
        var res = new List<VerpflegungsTag>();
        var tage = (DateOnly.FromDateTime(bis).DayNumber - DateOnly.FromDateTime(von).DayNumber) + 1;
        if (tage > 2 && !r.MitUebernachtung) throw new ArgumentException("Eine Reise über mehr als zwei Kalendertage hat mindestens eine Übernachtung – bitte „mit Übernachtung“ ankreuzen.");
        // T-0820k (W4): über Mitternacht ohne Übernachtung (§ 9 Abs. 4a Satz 3 Nr. 3 Halbsatz 2 EStG) – einmal 14 €, wenn insgesamt mehr als 8 Stunden,
        // für den Kalendertag mit dem größeren Teil der Abwesenheit
        var ohneNacht = tage == 2 && !r.MitUebernachtung;
        var ersterTagStd = (DateOnly.FromDateTime(von).AddDays(1).ToDateTime(TimeOnly.MinValue) - von).TotalHours;
        var pauschalTag = ohneNacht ? (ersterTagStd >= (bis - von).TotalHours - ersterTagStd ? 0 : 1) : -1;
        for (var i = 0; i < tage; i++)
        {
            var tag = DateOnly.FromDateTime(von).AddDays(i);
            var start = i == 0 ? von : tag.ToDateTime(TimeOnly.MinValue);
            var ende = i == tage - 1 ? bis : tag.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var std = (ende - start).TotalHours;
            decimal p = ohneNacht ? (i == pauschalTag && (bis - von).TotalHours > 8 ? s.Tag8 : 0)
                : tage == 1 ? (std > 8 ? s.Tag8 : 0) : i == 0 || i == tage - 1 ? s.Tag8 : s.Tag24;
            var g = (i < r.Mahlzeiten.Count ? r.Mahlzeiten[i] : "").ToUpperInvariant();
            var k = p == 0 ? 0 : Math.Round(s.Tag24 * ((g.Contains('F') ? s.KuerzungFrueh : 0) + (g.Contains('M') ? s.KuerzungMahlzeit : 0) + (g.Contains('A') ? s.KuerzungMahlzeit : 0)) / 100m, 2);
            res.Add(new(tag, Math.Round(std, 2), p, Math.Min(p, k), string.Concat(g.Where("FMA".Contains).Distinct())));
        }
        return res;
    }

    public static decimal Fahrt(SpesenReise r, SpesenSaetze s) => r.Km <= 0 ? 0 : Math.Round(r.Km * (r.Fahrzeug switch { "pkw" => s.KmPkw, "motor" => s.KmMotor, _ => 0 }), 2, MidpointRounding.AwayFromZero);

    public static ReiseSumme Reise(SpesenBuch b, SpesenReise r)
    {
        var tage = Verpflegung(r, b.Saetze);
        return new(tage, tage.Sum(t => t.Betrag), Fahrt(r, b.Saetze), b.Belege.Where(x => x.Reise == r.Id && x.Zahlart == "privat ausgelegt").Sum(x => x.Brutto));
    }

    /// <summary>Summen: Belege je Kategorie (brutto, netto, Vorsteuer), Pauschalen der Reisen, Erstattung (privat ausgelegte Belege + Pauschalen).</summary>
    public static SpesenSumme Summe(SpesenBuch b)
    {
        var kat = b.Belege.GroupBy(x => x.Kategorie).Select(g => new SpesenKategorieSumme(g.Key, g.Sum(x => x.Brutto), g.Sum(Netto), g.Sum(Vorsteuer), g.Count())).OrderByDescending(k => k.Brutto).ToList();
        decimal verpf = 0, fahrt = 0;
        foreach (var r in b.Reisen) { try { verpf += Verpflegung(r, b.Saetze).Sum(t => t.Betrag); } catch (Exception e) when (e is FormatException or ArgumentException) { } fahrt += Fahrt(r, b.Saetze); }
        var privat = b.Belege.Where(x => x.Zahlart == "privat ausgelegt").Sum(x => x.Brutto);
        return new(kat, verpf, fahrt, b.Belege.Sum(Vorsteuer), privat + verpf + fahrt, b.Belege.Where(x => x.Zahlart != "privat ausgelegt").Sum(x => x.Brutto));
    }

    static readonly string[] Geraetenamen = ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$"];

    /// <summary>Sicherheitsprüfung T-0820a: Die Belegdatei kommt aus dem Dokument (.tdoc) und darf nie auf ein Netzlaufwerk, ein Gerät oder einen Ort
    /// außerhalb des Belege-Ordners zeigen. Abgelehnt (Ergebnis null, ohne jeden Dateizugriff): UNC- und Gerätepfade (\\server\…, \\?\…, \\.\…, auch mit /),
    /// Doppelpunkt außer „C:\“ am Anfang (Datenströme, „C:datei“), ungültige Zeichen, Gerätenamen (CON, NUL, COM1 …), alles, was nach
    /// <see cref="Path.GetFullPath(string)"/> nicht innerhalb von <paramref name="belegOrdner"/> liegt („..“), und ein Belege-Ordner im Netz.
    /// Erlaubt: ein Dateiname (neue Belege speichern nur ihn) oder ein vollständiger lokaler Pfad innerhalb des Ordners (ältere Dokumente).</summary>
    public static string? BelegPfad(string? datei, string? belegOrdner)
    {
        if (string.IsNullOrWhiteSpace(datei) || string.IsNullOrWhiteSpace(belegOrdner)) return null;
        static bool Netz(string p) => p.Length >= 2 && (p[0] is '\\' or '/') && (p[1] is '\\' or '/');
        var d = datei.Trim();
        if (Netz(d) || Netz(belegOrdner.Trim())) return null;
        if (d.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || d.Contains('*') || d.Contains('?')) return null;
        var colon = d.IndexOf(':');
        if (colon >= 0 && !(colon == 1 && char.IsAsciiLetter(d[0]) && d.Length > 2 && d[2] is '\\' or '/' && d.IndexOf(':', 2) < 0)) return null;
        string full;
        try
        {
            var root = Path.GetFullPath(belegOrdner.Trim()).TrimEnd('\\', '/') + Path.DirectorySeparatorChar;
            if (Netz(root)) return null;
            full = Path.GetFullPath(Path.IsPathRooted(d) ? d : Path.Combine(root, d));
            if (Netz(full) || !full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || full.Length == root.Length) return null;
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException or System.Security.SecurityException) { return null; }
        var stamm = Path.GetFileNameWithoutExtension(full).TrimEnd(' ', '.').ToUpperInvariant();
        if (Geraetenamen.Contains(stamm) || (stamm.Length == 4 && (stamm.StartsWith("COM") || stamm.StartsWith("LPT")) && char.IsAsciiDigit(stamm[3]))) return null;
        return full;
    }

    /// <summary>Prüfungen wie in Spesen-Programmen: fehlende Datei, Doppelte, Bewirtung ohne Anlass/Teilnehmer, Beträge über der Kleinbetragsgrenze, Reisen ohne Zeiten.
    /// Die Belegdatei wird nur über <see cref="BelegPfad"/> im <paramref name="belegOrdner"/> gesucht; ohne Ordner greift die Prüfung auf keine Datei zu.</summary>
    public static List<(string Id, string Text)> Pruefen(SpesenBuch b, string? belegOrdner = null)
    {
        var res = new List<(string, string)>();
        foreach (var x in b.Belege)
        {
            var name = $"{BizJson.TextOf(x.Datum)} {x.Haendler}".Trim();
            if (x.Datei.Length == 0) res.Add((x.Id, $"„{name}“: Belegdatei fehlt (Foto, PDF oder Scan anhängen)."));
            else if (belegOrdner is not null)
            {
                if (BelegPfad(x.Datei, belegOrdner) is not { } pfad) res.Add((x.Id, $"„{name}“: Die Belegdatei liegt nicht im Ordner „Spesen/Belege“ – Trendo öffnet sie aus Sicherheitsgründen nicht. Bitte den Beleg neu hinzufügen."));
                else if (!File.Exists(pfad)) res.Add((x.Id, $"„{name}“: Die Belegdatei ist nicht mehr da."));
            }
            if (x.Brutto <= 0) res.Add((x.Id, $"„{name}“: Betrag fehlt."));
            if (BizJson.Datum(x.Datum) is null) res.Add((x.Id, $"„{name}“: Datum fehlt."));
            if (x.Kategorie == "Bewirtung" && (x.Anlass.Trim().Length == 0 || x.Teilnehmer.Trim().Length == 0)) res.Add((x.Id, $"„{name}“: Bei Bewirtung Anlass und Teilnehmer eintragen (§ 4 Abs. 5 Nr. 2 EStG)."));
            if (x.Brutto > Kleinbetrag && x.Satz > 0) res.Add((x.Id, $"„{name}“: Über {Kleinbetrag:0} € – für die Vorsteuer muss die Rechnung auf die Firma ausgestellt sein (§ 14 UStG)."));
            if (b.Belege.Any(y => y.Id != x.Id && y.Datum == x.Datum && y.Brutto == x.Brutto && string.Equals(y.Haendler.Trim(), x.Haendler.Trim(), StringComparison.OrdinalIgnoreCase)) && string.CompareOrdinal(x.Id, b.Belege.First(y => y.Datum == x.Datum && y.Brutto == x.Brutto && string.Equals(y.Haendler.Trim(), x.Haendler.Trim(), StringComparison.OrdinalIgnoreCase)).Id) != 0)
                res.Add((x.Id, $"„{name}“: Gleicher Beleg schon erfasst (Datum, Händler und Betrag gleich)."));
        }
        foreach (var r in b.Reisen)
            try { Verpflegung(r, b.Saetze); }
            catch (Exception e) when (e is FormatException or ArgumentException) { res.Add((r.Id, $"Reise „{r.Zweck}“: {e.Message}")); }
        return res;
    }

    public static SpesenBeleg NeuerBeleg(SpesenBuch b, DateOnly datum)
    {
        if (b.Belege.Count >= MaxBelege) throw new InvalidOperationException($"Höchstens {MaxBelege} Belege je Abrechnung.");
        var x = new SpesenBeleg { Id = BizJson.NewId("b"), Datum = BizJson.Iso(datum) };
        b.Belege.Add(x); return x;
    }

    public static SpesenReise NeueReise(SpesenBuch b, DateTime beginn, DateTime ende, string zweck = "", string ziel = "", decimal km = 0)
    {
        if (b.Reisen.Count >= MaxReisen) throw new InvalidOperationException($"Höchstens {MaxReisen} Reisen je Abrechnung.");
        var r = new SpesenReise { Id = BizJson.NewId("r"), Beginn = ZeitIso(beginn), Ende = ZeitIso(ende), Zweck = zweck.Trim(), Ziel = ziel.Trim(), Km = km };
        b.Reisen.Add(r); return r;
    }

    // ---------- Texterkennung auswerten ----------
    [GeneratedRegex(@"\b(\d{1,2})[.\-/](\d{1,2})[.\-/](\d{2,4})\b")] private static partial Regex RxDatum();
    [GeneratedRegex(@"(?<![\d,.])(\d{1,3}(?:[.\s]\d{3})*|\d+)[,.](\d{2})(?!\d)")] private static partial Regex RxBetrag();
    [GeneratedRegex(@"(?i)\b(summe|gesamt|total|zu zahlen|endbetrag|betrag|bar|ec-?karte|karte)\b")] private static partial Regex RxSumme();
    [GeneratedRegex(@"(?i)(19|7)[,.]?0{0,2}\s?%")] private static partial Regex RxSatz();

    /// <summary>Aus dem erkannten Text eines Belegs Datum, Betrag (Zeile mit „Summe/Gesamt/zu zahlen“, sonst der größte Betrag), Steuersatz, Händler (erste Textzeile)
    /// und eine Kategorie nach Stichwörtern vorschlagen. Nichts wird geraten, was nicht im Text steht.</summary>
    public static BelegVorschlag AusText(string text)
    {
        var lines = (text ?? "").Replace("\r", "").Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0).ToList();
        DateOnly? datum = null;
        foreach (Match m in RxDatum().Matches(text ?? ""))
        {
            var y = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture); if (y < 100) y += 2000;
            if (int.TryParse(m.Groups[1].Value, out var d) && int.TryParse(m.Groups[2].Value, out var mo) && mo is >= 1 and <= 12 && d >= 1 && d <= DateTime.DaysInMonth(Math.Clamp(y, 1, 9999), mo) && y is > 1990 and < 2100) { datum = new DateOnly(y, mo, d); break; }
        }
        decimal? Betr(string l) { decimal? best = null; foreach (Match m in RxBetrag().Matches(l)) if (decimal.TryParse(m.Groups[1].Value.Replace(".", "").Replace(" ", "") + "." + m.Groups[2].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var v)) best = best is null || v > best ? v : best; return best; }
        decimal? betrag = null;
        foreach (var l in lines.Where(l => RxSumme().IsMatch(l) && !l.Contains("MwSt", StringComparison.OrdinalIgnoreCase) && !l.Contains("Netto", StringComparison.OrdinalIgnoreCase)))
            if (Betr(l) is { } v && (betrag is null || v > betrag)) betrag = v;
        betrag ??= lines.Select(Betr).Where(v => v is not null).Max();
        decimal? satz = RxSatz().Match(text ?? "") is { Success: true } sm ? decimal.Parse(sm.Groups[1].Value, CultureInfo.InvariantCulture) : null;
        var haendler = lines.FirstOrDefault(l => l.Count(char.IsLetter) >= 3 && !RxDatum().IsMatch(l) && !RxSumme().IsMatch(l));
        return new(datum, betrag, satz, haendler is { Length: > 60 } h ? h[..60] : haendler, KategorieVon(text ?? ""));
    }

    /// <summary>Kategorie nach Stichwörtern (Tankstelle → Fahrtkosten, Hotel → Übernachtung …); null = keine erkannt.</summary>
    public static string? KategorieVon(string text)
    {
        var t = text.ToLowerInvariant();
        (string[] W, string K)[] map = [(["hotel", "übernachtung", "uebernachtung", "pension", "zimmer"], "Übernachtung"), (["tank", "benzin", "diesel", "super e10", "parkhaus", "parken", "bahn", "db fernverkehr", "ticket", "taxi"], "Fahrtkosten"),
            (["restaurant", "gaststätte", "bewirtung", "café", "cafe", "speisen", "getränke"], "Bewirtung"), (["papier", "druckerpatrone", "toner", "ordner", "büro", "buero"], "Büromaterial"),
            (["porto", "briefmarke", "deutsche post", "dhl"], "Porto"), (["lizenz", "abo", "software", "app store"], "Software"), (["buchhandlung", "buch", "fachbuch"], "Fachliteratur")];
        return map.FirstOrDefault(m => m.W.Any(t.Contains)).K;
    }

    // ---------- Ausgabe ----------
    /// <summary>Belegliste als CSV (Semikolon, für Calc/Excel und Steuerberatung).</summary>
    public static string Csv(SpesenBuch b)
    {
        var sb = new StringBuilder("Art;Datum;Händler/Zweck;Kategorie;Zahlart;Brutto;Steuersatz;Netto;Vorsteuer;Notiz\r\n");
        foreach (var x in b.Belege.OrderBy(x => x.Datum, StringComparer.Ordinal))
            sb.Append(string.Join(";", "Beleg", ExportZelle.Csv(BizJson.TextOf(x.Datum)), ExportZelle.Csv(x.Haendler), ExportZelle.Csv(x.Kategorie), ExportZelle.Csv(x.Zahlart), x.Brutto.ToString("0.00", De), x.Satz.ToString("0.##", De),
                Netto(x).ToString("0.00", De), Vorsteuer(x).ToString("0.00", De), ExportZelle.Csv((x.Notiz + (x.Kategorie == "Bewirtung" ? $" Anlass: {x.Anlass}; Teilnehmer: {x.Teilnehmer}" : "")).Trim()))).Append("\r\n");
        foreach (var r in b.Reisen)
        {
            ReiseSumme? s = null; try { s = Reise(b, r); } catch (Exception e) when (e is FormatException or ArgumentException) { }
            sb.Append(string.Join(";", "Verpflegung", ExportZelle.Csv(ZeitText(r.Beginn)), ExportZelle.Csv(r.Zweck + (r.Ziel.Length > 0 ? " – " + r.Ziel : "")), "Reisekosten", "Pauschale", (s?.Verpflegung ?? 0).ToString("0.00", De), "0", (s?.Verpflegung ?? 0).ToString("0.00", De), "0,00", ExportZelle.Csv($"{s?.Tage.Count ?? 0} Tag(e)"))).Append("\r\n");
            if (r.Km > 0) sb.Append(string.Join(";", "Fahrt", ExportZelle.Csv(ZeitText(r.Beginn)), ExportZelle.Csv(r.Zweck), "Fahrtkosten", "Pauschale", Fahrt(r, b.Saetze).ToString("0.00", De), "0", Fahrt(r, b.Saetze).ToString("0.00", De), "0,00", ExportZelle.Csv($"{BizJson.Num(r.Km)} km × {(r.Fahrzeug == "pkw" ? b.Saetze.KmPkw : b.Saetze.KmMotor).ToString("0.00", De)} €"))).Append("\r\n");
        }
        return sb.ToString();
    }

    // ---------- DATEV (T-0820k, W5) ----------
    public static readonly (string Id, string Name)[] AuslageArten =
    [
        ("verbindlichkeit", "Erstattung an die Person (Lohn- und Gehaltsverrechnung)"),
        ("privateinlage", "Privateinlage (Inhaberin oder Inhaber zahlt privat)"),
    ];
    public const string AuslageStand = "06.12.2026";

    /// <summary>Vorschlag für das Gegenkonto von privat Ausgelegtem nach Kontenrahmen (Stand <see cref="AuslageStand"/>, mit der Steuerberatung abstimmen):
    /// SKR 03 1755 Lohn- und Gehaltsverrechnung bzw. 1890 Privateinlagen; SKR 04 3790 bzw. 2180.</summary>
    public static string AuslageVorschlag(string art, string kontenrahmen)
    {
        var skr04 = (kontenrahmen ?? "").Replace(" ", "").Contains("SKR04", StringComparison.OrdinalIgnoreCase);
        return art == "privateinlage" ? (skr04 ? "2180" : "1890") : (skr04 ? "3790" : "1755");
    }
    public static string AuslageKontoVon(SpesenBuch b, DatevKonten k) => b.AuslageKonto.Trim().Length > 0 ? b.AuslageKonto.Trim() : AuslageVorschlag(b.Auslage, k.Kontenrahmen);

    /// <summary>Buchungen für den DATEV-Stapel mit dem richtigen Geldkonto: vom Firmenkonto bezahlte Belege gegen das Bankkonto, privat ausgelegte Belege
    /// und alle Pauschalen (Verpflegung, Kilometer) gegen das Konto für Auslagen. Was sich nicht buchen lässt, steht in <c>Fehler</c> – nichts fällt still weg.</summary>
    public static (List<(Entry Buchung, string Geldkonto)> Zeilen, List<string> Fehler) DatevZeilen(SpesenBuch b, DatevKonten k)
    {
        static string Geld(string kat) => kat switch { "Reisekosten" or "Übernachtung" or "Fahrtkosten" => "Fahrt", "Büromaterial" or "Porto" or "Telefon & Internet" or "Fachliteratur" => "Büro", "Software" => "Software", "Werbung" => "Werbung", _ => "Sonstiges" };
        var zeilen = new List<(Entry, string)>(); var fehler = new List<string>();
        var auslage = AuslageKontoVon(b, k);
        if (!Regex.IsMatch(auslage, @"^\d{4,8}$")) fehler.Add($"Das Konto für privat Ausgelegtes („{auslage}“) ist keine Kontonummer – bitte rechts unter „DATEV“ eintragen.");
        foreach (var x in b.Belege)
        {
            var name = $"{BizJson.TextOf(x.Datum)} {x.Haendler}".Trim();
            if (x.Brutto <= 0 || BizJson.Datum(x.Datum) is null) { fehler.Add($"Beleg „{(name.Length > 0 ? name : "ohne Angaben")}“: Betrag oder Datum fehlt."); continue; }
            zeilen.Add((new Entry(BizJson.Datum(x.Datum)!.Value, $"Beleg {x.Haendler} ({x.Kategorie})".Trim(), -x.Brutto, Geld(x.Kategorie), x.Satz), x.Zahlart == "privat ausgelegt" ? auslage : k.Bank));
        }
        foreach (var r in b.Reisen)
        {
            try
            {
                var s = Reise(b, r); var tag = s.Tage[0].Tag;
                if (s.Verpflegung > 0) zeilen.Add((new Entry(tag, $"Verpflegungspauschale {r.Zweck}".Trim(), -s.Verpflegung, "Fahrt", 0), auslage));
                if (s.Fahrt > 0) zeilen.Add((new Entry(tag, $"Kilometerpauschale {BizJson.Num(r.Km)} km {r.Zweck}".Trim(), -s.Fahrt, "Fahrt", 0), auslage));
            }
            catch (Exception e) when (e is FormatException or ArgumentException) { fehler.Add($"Reise „{(r.Zweck.Length > 0 ? r.Zweck : "ohne Zweck")}“: {e.Message}"); }
        }
        return (zeilen, fehler);
    }

    /// <summary>Für den vorhandenen DATEV-Weg (<see cref="Datev"/>) und die Auswertung von „Geld“: jede Ausgabe als Buchung (negativ). Kategorien auf die Konten von „Geld“ abgebildet.</summary>
    public static List<Entry> Buchungen(SpesenBuch b)
    {
        static string Geld(string k) => k switch { "Reisekosten" or "Übernachtung" or "Fahrtkosten" => "Fahrt", "Büromaterial" or "Porto" or "Telefon & Internet" or "Fachliteratur" => "Büro", "Software" => "Software", "Werbung" => "Werbung", _ => "Sonstiges" };
        var res = new List<Entry>();
        foreach (var x in b.Belege.Where(x => x.Brutto > 0 && BizJson.Datum(x.Datum) is not null))
            res.Add(new Entry(BizJson.Datum(x.Datum)!.Value, $"Beleg {x.Haendler} ({x.Kategorie})".Trim(), -x.Brutto, Geld(x.Kategorie), x.Satz));
        foreach (var r in b.Reisen)
        {
            try
            {
                var s = Reise(b, r); var tag = s.Tage[0].Tag;
                if (s.Verpflegung > 0) res.Add(new Entry(tag, $"Verpflegungspauschale {r.Zweck}".Trim(), -s.Verpflegung, "Fahrt", 0));
                if (s.Fahrt > 0) res.Add(new Entry(tag, $"Kilometerpauschale {BizJson.Num(r.Km)} km {r.Zweck}".Trim(), -s.Fahrt, "Fahrt", 0));
            }
            catch (Exception e) when (e is FormatException or ArgumentException) { }
        }
        return res;
    }

    /// <summary>Spesenabrechnung als PDF: Kopf, Reisen mit Tagen und Pauschalen, Belegliste, Summen, Unterschriftszeilen, Quelle der Werte.</summary>
    public static int Pdf(SpesenBuch b, string path)
    {
        var s = Summe(b);
        using var pdf = new BizPdf("Spesenabrechnung " + b.Zeitraum, b.Person) /* T-0826a: Autor ist die Person oder leer, nie Trendo */;
        pdf.Footer = "Pauschalen: " + b.Saetze.Quelle + " Stand " + b.Saetze.Stand;
        pdf.Write("Spesenabrechnung", 16, true);
        pdf.Write(string.Join(" · ", new[] { b.Person, b.Zeitraum }.Where(x => x.Trim().Length > 0)), 10.5, false, BizPdf.Grey);
        pdf.Y += 4;
        if (b.Reisen.Count > 0)
        {
            pdf.Write("Reisen", 12, true); pdf.Y += 1;
            var rows = new List<string[]>();
            foreach (var r in b.Reisen)
            {
                try
                {
                    var rs = Reise(b, r);
                    rows.Add([$"{r.Zweck}{(r.Ziel.Length > 0 ? " – " + r.Ziel : "")}\n{ZeitText(r.Beginn)} bis {ZeitText(r.Ende)}", string.Join("\n", rs.Tage.Select(t => $"{BizJson.Text(t.Tag)}: {BizJson.Euro(t.Pauschale)}" + (t.Kuerzung > 0 ? $" − {BizJson.Euro(t.Kuerzung)} ({t.Gestellt})" : ""))),
                        BizJson.Euro(rs.Verpflegung), r.Km > 0 ? $"{BizJson.Num(r.Km)} km\n{BizJson.Euro(rs.Fahrt)}" : "–"]);
                }
                catch (Exception e) when (e is FormatException or ArgumentException) { rows.Add([r.Zweck, e.Message, "–", "–"]); }
            }
            pdf.Table(["Reise", "Verpflegung je Tag", "Verpflegung", "Fahrt"], [60, 60, 25, 25], "llrr", rows, 9);
            pdf.Y += 4;
        }
        pdf.Write("Belege", 12, true); pdf.Y += 1;
        pdf.Table(["Datum", "Händler", "Kategorie", "Satz", "Vorsteuer", "Brutto"], [22, 50, 34, 14, 25, 25], "lllrrr",
            b.Belege.OrderBy(x => x.Datum, StringComparer.Ordinal).Select(x => new[] { BizJson.TextOf(x.Datum), x.Haendler + (x.Zahlart != "privat ausgelegt" ? " (Firmenkonto)" : ""), x.Kategorie, BizJson.Num(x.Satz) + " %", BizJson.Euro(Vorsteuer(x)), BizJson.Euro(x.Brutto) }), 9);
        pdf.Y += 4;
        pdf.Table(["Zusammenfassung", "Betrag"], [140, 30], "lr",
        [
            ["Belege privat ausgelegt", BizJson.Euro(b.Belege.Where(x => x.Zahlart == "privat ausgelegt").Sum(x => x.Brutto))],
            ["Verpflegungspauschalen", BizJson.Euro(s.Verpflegung)],
            ["Kilometerpauschale", BizJson.Euro(s.Fahrt)],
            ["Zu erstatten", BizJson.Euro(s.Erstattung)],
            ["Nachrichtlich: vom Firmenkonto bezahlt", BizJson.Euro(s.FirmaBezahlt)],
            ["Nachrichtlich: enthaltene Vorsteuer", BizJson.Euro(s.Vorsteuer)],
        ], 9.5, i => i == 3);
        pdf.Y += 14;
        pdf.Need(12);
        pdf.At("Datum, Unterschrift Antragsteller", 20, pdf.Y + 6, 70, 8, false, BizPdf.Grey);
        pdf.At("geprüft und freigegeben", 115, pdf.Y + 6, 70, 8, false, BizPdf.Grey);
        pdf.G.DrawLine(new PdfSharp.Drawing.XPen(BizPdf.Line, 0.3), 20 * 72 / 25.4, (pdf.Y + 5) * 72 / 25.4, 85 * 72 / 25.4, (pdf.Y + 5) * 72 / 25.4);
        pdf.G.DrawLine(new PdfSharp.Drawing.XPen(BizPdf.Line, 0.3), 115 * 72 / 25.4, (pdf.Y + 5) * 72 / 25.4, 180 * 72 / 25.4, (pdf.Y + 5) * 72 / 25.4);
        return pdf.Save(path);
    }

    public static JsonObject Beispiel(DateOnly heute)
    {
        var b = new SpesenBuch { Person = "Erika Muster", Zeitraum = heute.ToString("MMMM yyyy", De) };
        var r = NeueReise(b, heute.AddDays(-10).ToDateTime(new TimeOnly(7, 30)), heute.AddDays(-8).ToDateTime(new TimeOnly(18, 15)), "Kundentermin und Messe", "Musterstadt", 312);
        r.Mahlzeiten = ["", "F", "F"];
        var h = NeuerBeleg(b, heute.AddDays(-9)); h.Haendler = "Hotel am Markt"; h.Brutto = 178m; h.Satz = 7; h.Kategorie = "Übernachtung"; h.Reise = r.Id;
        var e = NeuerBeleg(b, heute.AddDays(-9)); e.Haendler = "Gasthaus Linde"; e.Brutto = 86.40m; e.Satz = 19; e.Kategorie = "Bewirtung"; e.Anlass = "Projektbesprechung"; e.Teilnehmer = "Erika Muster, Max Mustermann"; e.Reise = r.Id;
        var p = NeuerBeleg(b, heute.AddDays(-3)); p.Haendler = "Bürobedarf Beispiel"; p.Brutto = 23.80m; p.Kategorie = "Büromaterial"; p.Zahlart = "Firmenkonto";
        return Json(b);
    }
}
