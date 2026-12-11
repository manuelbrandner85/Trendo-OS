using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using PdfSharp.Drawing;

namespace Trendo.Core.Business;

// ===================== STUDIO-DUNNING-01 „Mahnungen“ (T-0820a, Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach der Arbeitsweise von sevdesk (Hauptvorbild: beliebig viele Stufen, Rechnung → Erinnerung → Mahnung), lexware office (Stufentexte, Mahngebühr
// als eigene Position) und WISO MeinBüro (Mahnlauf) – nur Vorbild, kein Code, keine Texte. Baut auf den Rechnungen im Programm „Geld“ auf (Rechnungen.cs,
// Status „überfällig“). Verzugszinsen nach § 288 BGB mit einstellbarer Basiszins-Tabelle (§ 247 BGB, Deutsche Bundesbank), Verzug nach § 286 BGB,
// Pauschale 40 € nur gegenüber Unternehmen (§ 288 Abs. 5 BGB, auf Mahnkosten anzurechnen). Keine Rechtsberatung.

/// <summary>Eine Mahnstufe: Name, Frist in Tagen, Gebühr und Text mit Platzhaltern ({nummer}, {datum}, {faellig}, {betrag}, {frist}, {summe}).</summary>
public sealed class MahnStufe
{
    public string Name { get; set; } = "";
    public int Tage { get; set; } = 10;
    public decimal Gebuehr { get; set; }
    public string Text { get; set; } = "";
}

/// <summary>Basiszinssatz nach § 247 BGB, gültig ab einem Tag (Prozent, kann negativ sein).</summary>
public sealed class BasiszinsSatz
{
    public string Ab { get; set; } = "";
    public decimal Satz { get; set; }
}

public sealed class MahnEinstellungen
{
    public List<MahnStufe> Stufen { get; set; } = [];
    public List<BasiszinsSatz> Basiszins { get; set; } = [];
    /// <summary>Wann die Basiszins-Tabelle zuletzt geprüft wurde (TT.MM.JJJJ).</summary>
    public string BasiszinsStand { get; set; } = Mahnwesen.BasiszinsStandVorgabe;
    public string BasiszinsQuelle { get; set; } = Mahnwesen.BasiszinsQuelleVorgabe;
    public bool ZinsenBerechnen { get; set; } = true;
    /// <summary>40-€-Pauschale gegenüber Unternehmen (§ 288 Abs. 5 BGB) verlangen.</summary>
    public bool Pauschale40 { get; set; } = true;
}

/// <summary>Ein verschicktes (bzw. erstelltes) Mahnschreiben im Verlauf eines Falls.</summary>
public sealed class MahnEintrag
{
    public int Stufe { get; set; }
    public string Datum { get; set; } = "";
    public string FristBis { get; set; } = "";
    public decimal Gebuehr { get; set; }
    public decimal Zinsen { get; set; }
    public decimal Pauschale { get; set; }
    public decimal Summe { get; set; }
    public string Hinweis { get; set; } = "";
}

/// <summary>Eine offene Rechnung im Mahnwesen.</summary>
public sealed class MahnFall
{
    public string Id { get; set; } = "";
    public string Rechnung { get; set; } = "";
    public string RechnungDatum { get; set; } = "";
    public string Faellig { get; set; } = "";
    public string Kunde { get; set; } = "";
    public string Anschrift { get; set; } = "";
    public string Email { get; set; } = "";
    /// <summary>Kunde ist Unternehmen (B2B): 9 Prozentpunkte über Basiszins, 40-€-Pauschale. Sonst Verbraucher: 5 Prozentpunkte, keine Pauschale.</summary>
    public bool Unternehmer { get; set; } = true;
    /// <summary>Bei Verbrauchern: Die Rechnung wies auf den Verzug nach 30 Tagen hin (§ 286 Abs. 3 Satz 1 Halbsatz 2 BGB).</summary>
    public bool HinweisVerzug { get; set; }
    /// <summary>Offener Betrag der Rechnung beim Anlegen (Hauptforderung, brutto).</summary>
    public decimal Betrag { get; set; }
    public decimal Bezahlt { get; set; }
    public string BezahltAm { get; set; } = "";
    /// <summary>-1 = noch nicht gemahnt, sonst Index der zuletzt erstellten Stufe.</summary>
    public int Stufe { get; set; } = -1;
    public List<MahnEintrag> Verlauf { get; set; } = [];
    /// <summary>Mahnsperre (z. B. Ratenzahlung vereinbart, Rückfrage offen).</summary>
    public bool Gesperrt { get; set; }
    public string Notiz { get; set; } = "";
    /// <summary>Eigener Text für das nächste Schreiben (ersetzt den Stufentext; leer = Stufentext).</summary>
    public string EigenerText { get; set; } = "";
    /// <summary>„geld“ = aus dem Programm Geld übernommen, „hand“ = von Hand angelegt.</summary>
    public string Quelle { get; set; } = "hand";
    public decimal Offen => Math.Max(0, Betrag - Bezahlt);
    public bool Erledigt => Betrag > 0 && Bezahlt >= Betrag;
}

public sealed class MahnBuch
{
    public Firma Absender { get; set; } = new();
    public MahnEinstellungen Einstellungen { get; set; } = Mahnwesen.Vorgabe();
    public List<MahnFall> Faelle { get; set; } = [];
}

/// <summary>Was als Nächstes zu tun ist. Art: bezahlt, gesperrt, nicht-faellig, mahnen, warten, ausgeschoepft.</summary>
public sealed record MahnSchritt(string Art, int Stufe, string Text);
/// <summary>Zinsabschnitt: von–bis (einschließlich), Tage, Zinssatz (Basiszins + Aufschlag), Zinsbetrag.</summary>
public sealed record ZinsAbschnitt(DateOnly Von, DateOnly Bis, int Tage, decimal Satz, decimal Zins);
public sealed record ZinsRechnung(DateOnly? Verzugsbeginn, string Grund, IReadOnlyList<ZinsAbschnitt> Abschnitte)
{
    public decimal Summe => Abschnitte.Sum(a => a.Zins);
}
/// <summary>Forderung zu einem Stichtag: Hauptforderung, Gebühren, Pauschale (nach Anrechnung), Zinsen, Gesamt.</summary>
public sealed record MahnForderung(decimal Haupt, decimal Gebuehren, decimal Pauschale, decimal Zinsen, ZinsRechnung Rechnung)
{
    public decimal Gesamt => Haupt + Gebuehren + Pauschale + Zinsen;
}

public static class Mahnwesen
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const int MaxFaelle = 2000, MaxStufen = 6;
    public const string BasiszinsStandVorgabe = "06.12.2026";
    public const string BasiszinsQuelleVorgabe = "Deutsche Bundesbank, Basiszinssatz nach § 247 BGB – bundesbank.de (geprüft 06.12.2026)";
    public const string Rechtsquelle = "§ 286 BGB (Verzug), § 288 BGB (Verzugszinsen 5 bzw. 9 Prozentpunkte über Basiszins, 40-€-Pauschale gegenüber Unternehmen), § 247 BGB (Basiszins) – gesetze-im-internet.de, geprüft 06.12.2026. Keine Rechtsberatung.";
    /// <summary>Aufschläge auf den Basiszins (§ 288 Abs. 1 und 2 BGB).</summary>
    public const decimal AufschlagVerbraucher = 5m, AufschlagUnternehmen = 9m, Pauschale = 40m;

    /// <summary>Basiszins-Tabelle der Bundesbank seit 2023 (abgerufen 06.12.2026). Neue Werte trägt die Person unter „Einstellungen“ nach.</summary>
    public static List<BasiszinsSatz> BasiszinsVorgabe() =>
    [
        new() { Ab = "2023-01-01", Satz = 1.62m }, new() { Ab = "2023-07-01", Satz = 3.12m },
        new() { Ab = "2024-01-01", Satz = 3.62m }, new() { Ab = "2024-07-01", Satz = 3.37m },
        new() { Ab = "2025-01-01", Satz = 2.27m }, new() { Ab = "2025-07-01", Satz = 1.27m },
        new() { Ab = "2026-01-01", Satz = 1.27m }, new() { Ab = "2026-07-01", Satz = 1.52m },
    ];

    public static MahnEinstellungen Vorgabe() => new()
    {
        Stufen =
        [
            new() { Name = "Zahlungserinnerung", Tage = 7, Gebuehr = 0, Text = "sicher ist es Ihrer Aufmerksamkeit entgangen: Unsere Rechnung {nummer} vom {datum} über {betrag} war am {faellig} fällig. Bitte überweisen Sie den offenen Betrag bis zum {frist}. Sollten Sie inzwischen gezahlt haben, betrachten Sie dieses Schreiben bitte als gegenstandslos." },
            new() { Name = "1. Mahnung", Tage = 10, Gebuehr = 5, Text = "leider konnten wir zu unserer Rechnung {nummer} vom {datum} noch keinen Zahlungseingang feststellen. Wir bitten Sie, den offenen Gesamtbetrag von {summe} bis zum {frist} zu überweisen." },
            new() { Name = "2. Mahnung", Tage = 7, Gebuehr = 10, Text = "trotz unserer bisherigen Schreiben ist die Rechnung {nummer} vom {datum} weiterhin offen. Bitte überweisen Sie den Gesamtbetrag von {summe} spätestens bis zum {frist}. Danach behalten wir uns weitere Schritte vor, etwa das gerichtliche Mahnverfahren." },
        ],
        Basiszins = BasiszinsVorgabe(),
    };

    public static JsonObject Neu() => BizJson.To(new MahnBuch());
    public static MahnBuch Lesen(JsonObject data) { var b = BizJson.From<MahnBuch>(data); if (b.Einstellungen.Stufen.Count == 0) b.Einstellungen = Vorgabe(); return b; }
    public static JsonObject Json(MahnBuch b) => BizJson.To(b);

    static DateOnly Tag(string iso, string was) => BizJson.Datum(iso) ?? throw new FormatException($"{was} fehlt oder ist kein Datum (TT.MM.JJJJ).");

    /// <summary>Basiszins an einem Tag (letzter Eintrag mit „ab“ ≤ Tag). Ohne passenden Eintrag: null.</summary>
    public static decimal? Basiszins(MahnEinstellungen e, DateOnly tag) =>
        e.Basiszins.Select(b => (Ab: BizJson.Datum(b.Ab), b.Satz)).Where(x => x.Ab is { } a && a <= tag).OrderBy(x => x.Ab).Select(x => (decimal?)x.Satz).LastOrDefault();

    /// <summary>„01.07.2026 1,52; 01.01.2027 …“ bzw. eine Zeile je Satz lesen. Fehler = FormatException mit klarem Satz.</summary>
    public static List<BasiszinsSatz> BasiszinsLesen(string text)
    {
        var res = new List<BasiszinsSatz>();
        foreach (var raw in (text ?? "").Replace("\r", "").Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var p = raw.Replace("%", "").Split([' ', '\t', '='], StringSplitOptions.RemoveEmptyEntries);
            if (p.Length < 2 || BizJson.Datum(p[0]) is not { } d || !BizJson.TryBetrag(p[1], out var s) || s is < -20 or > 30)
                throw new FormatException($"„{raw}“ verstehe ich nicht. Bitte je Zeile: Datum und Satz, z. B. „01.07.2026 1,52“.");
            res.RemoveAll(x => x.Ab == BizJson.Iso(d)); res.Add(new() { Ab = BizJson.Iso(d), Satz = s });
        }
        if (res.Count == 0) throw new FormatException("Bitte mindestens einen Basiszins eintragen, z. B. „01.07.2026 1,52“.");
        return [.. res.OrderBy(x => x.Ab, StringComparer.Ordinal)];
    }

    /// <summary>Beginn des Verzugs (erster Verzugstag): der Tag nach dem ersten Mahnschreiben (Zugang am Tag des Schreibens angenommen, § 286 Abs. 1 BGB)
    /// oder der 31. Tag nach Fälligkeit (§ 286 Abs. 3 BGB; bei Verbrauchern nur mit Hinweis in der Rechnung) – was früher ist. Ohne beides: kein Verzug.</summary>
    public static (DateOnly? Beginn, string Grund) Verzugsbeginn(MahnFall f)
    {
        if (BizJson.Datum(f.Faellig) is not { } faellig) return (null, "Fälligkeit fehlt");
        DateOnly? ausMahnung = f.Verlauf.Select(v => BizJson.Datum(v.Datum)).Where(x => x is { } d && d > faellig).Min() is { } m ? m.AddDays(1) : null;
        DateOnly? aus30 = f.Unternehmer || f.HinweisVerzug ? faellig.AddDays(31) : null;
        if (ausMahnung is null && aus30 is null) return (null, "noch kein Verzug: Verbraucher ohne Hinweis in der Rechnung und noch keine Mahnung");
        if (aus30 is null || ausMahnung is { } am && am <= aus30) return (ausMahnung, $"Verzug durch das erste Mahnschreiben vom {BizJson.Text(ausMahnung!.Value.AddDays(-1))} (§ 286 Abs. 1 BGB)");
        return (aus30, $"Verzug 30 Tage nach Fälligkeit am {BizJson.Text(faellig)} (§ 286 Abs. 3 BGB)");
    }

    /// <summary>Verzugszinsen bis einschließlich <paramref name="stichtag"/> auf den offenen Betrag – je Basiszins-Halbjahr ein Abschnitt, Tage/365, auf Cent gerundet.</summary>
    public static ZinsRechnung Zinsen(MahnFall f, MahnEinstellungen e, DateOnly stichtag)
    {
        var (beginn, grund) = Verzugsbeginn(f);
        if (!e.ZinsenBerechnen) return new(beginn, "Zinsen ausgeschaltet (Einstellungen)", []);
        if (beginn is not { } von || von > stichtag || f.Offen <= 0) return new(beginn, beginn is null ? grund : f.Offen <= 0 ? "nichts mehr offen" : "Verzug beginnt erst später", []);
        var aufschlag = f.Unternehmer ? AufschlagUnternehmen : AufschlagVerbraucher;
        var wechsel = e.Basiszins.Select(b => BizJson.Datum(b.Ab)).OfType<DateOnly>().Where(d => d > von && d <= stichtag).Distinct().Order().ToList();
        var res = new List<ZinsAbschnitt>(); var start = von;
        foreach (var ende in wechsel.Select(w => w.AddDays(-1)).Append(stichtag))
        {
            if (ende < start) continue;
            var basis = Basiszins(e, start) ?? throw new InvalidOperationException($"Für den {BizJson.Text(start)} steht kein Basiszins in der Tabelle – bitte unter „Einstellungen“ ergänzen.");
            var satz = basis + aufschlag; var tage = ende.DayNumber - start.DayNumber + 1;
            res.Add(new(start, ende, tage, satz, Math.Round(f.Offen * satz / 100m * tage / 365m, 2, MidpointRounding.AwayFromZero)));
            start = ende.AddDays(1);
        }
        return new(beginn, grund, res);
    }

    /// <summary>Forderung zum Stichtag. Bei Unternehmen gilt die 40-€-Pauschale; Mahngebühren werden darauf angerechnet (§ 288 Abs. 5 Satz 3 BGB) –
    /// verlangt wird also höchstens der größere der beiden Beträge.</summary>
    public static MahnForderung Forderung(MahnFall f, MahnEinstellungen e, DateOnly stichtag)
    {
        var z = Zinsen(f, e, stichtag);
        var geb = f.Verlauf.Sum(v => v.Gebuehr);
        var pauschale = f.Unternehmer && e.Pauschale40 && z.Verzugsbeginn is { } vb && vb <= stichtag ? Math.Max(0, Pauschale - geb) : 0;
        return new(f.Offen, geb, pauschale, z.Summe, z);
    }

    public static MahnSchritt Naechster(MahnBuch b, MahnFall f, DateOnly heute)
    {
        if (f.Erledigt) return new("bezahlt", -1, "Bezahlt" + (f.BezahltAm.Length > 0 ? " am " + BizJson.TextOf(f.BezahltAm) : "") + " – der Mahnlauf ist beendet.");
        if (f.Gesperrt) return new("gesperrt", -1, "Mahnsperre – wird im Mahnlauf übersprungen.");
        if (BizJson.Datum(f.Faellig) is not { } faellig) return new("nicht-faellig", -1, "Fälligkeit fehlt – bitte eintragen.");
        if (heute <= faellig) return new("nicht-faellig", -1, $"Noch nicht fällig (fällig am {BizJson.Text(faellig)}).");
        var stufen = b.Einstellungen.Stufen;
        if (f.Stufe < 0) return new("mahnen", 0, $"{stufen[0].Name} fällig – seit {heute.DayNumber - faellig.DayNumber} Tagen überfällig.");
        var last = f.Verlauf.LastOrDefault();
        if (last is not null && BizJson.Datum(last.FristBis) is { } frist && heute <= frist) return new("warten", f.Stufe, $"Frist der {stufen[Math.Min(f.Stufe, stufen.Count - 1)].Name} läuft bis {BizJson.Text(frist)}.");
        if (f.Stufe + 1 < stufen.Count) return new("mahnen", f.Stufe + 1, $"{stufen[f.Stufe + 1].Name} fällig – Frist abgelaufen.");
        return new("ausgeschoepft", f.Stufe, "Alle Stufen sind durch. Nächster Schritt: gerichtliches Mahnverfahren (online-mahnantrag.de) oder Inkasso prüfen.");
    }

    /// <summary>Nächstes Mahnschreiben für einen Fall anlegen (Verlauf, Stufe). Gebühr nur, wenn der Kunde schon vor diesem Schreiben im Verzug war –
    /// das Schreiben, das den Verzug erst auslöst, kostet nichts (Kosten erst ab Verzug, § 280 Abs. 2 BGB).</summary>
    public static MahnEintrag Mahnen(MahnBuch b, MahnFall f, DateOnly heute)
    {
        var s = Naechster(b, f, heute);
        if (s.Art != "mahnen") throw new InvalidOperationException(s.Text);
        var stufe = b.Einstellungen.Stufen[s.Stufe];
        var vorher = Verzugsbeginn(f).Beginn;
        var imVerzug = vorher is { } v && v <= heute;
        var e = new MahnEintrag { Stufe = s.Stufe, Datum = BizJson.Iso(heute), FristBis = BizJson.Iso(heute.AddDays(Math.Max(1, stufe.Tage))), Gebuehr = imVerzug ? Math.Max(0, stufe.Gebuehr) : 0 };
        if (!imVerzug && stufe.Gebuehr > 0) e.Hinweis = "Ohne Gebühr: Dieses Schreiben löst den Verzug erst aus.";
        f.Verlauf.Add(e); f.Stufe = s.Stufe; f.EigenerText = "";
        var fo = Forderung(f, b.Einstellungen, heute);
        e.Zinsen = fo.Zinsen; e.Pauschale = fo.Pauschale; e.Summe = fo.Gesamt;
        return e;
    }

    /// <summary>Mahnlauf: für jeden Fall mit fälliger Stufe ein Schreiben. Gesperrte, bezahlte und wartende Fälle bleiben unberührt.</summary>
    public static List<(MahnFall Fall, MahnEintrag Eintrag)> Mahnlauf(MahnBuch b, DateOnly heute) =>
        [.. b.Faelle.Where(f => Naechster(b, f, heute).Art == "mahnen").ToList().Select(f => (f, Mahnen(b, f, heute)))];

    /// <summary>Zahlungseingang: mindert den offenen Betrag; ist alles bezahlt, endet der Mahnlauf.</summary>
    public static void Zahlung(MahnFall f, decimal betrag, DateOnly am)
    {
        if (betrag <= 0) throw new ArgumentException("Der Betrag muss größer als 0 sein.");
        if (f.Erledigt) throw new InvalidOperationException("Dieser Fall ist schon bezahlt.");
        f.Bezahlt += betrag; f.BezahltAm = BizJson.Iso(am);
    }

    public static MahnFall Anlegen(MahnBuch b, string rechnung, string kunde, decimal betrag, DateOnly faellig, bool unternehmer, string anschrift = "", string email = "", DateOnly? rechnungDatum = null)
    {
        if (b.Faelle.Count >= MaxFaelle) throw new InvalidOperationException($"Höchstens {MaxFaelle} Fälle je Mahnbuch.");
        if (rechnung.Trim().Length == 0) throw new ArgumentException("Bitte die Rechnungsnummer eintragen.");
        if (kunde.Trim().Length == 0) throw new ArgumentException("Bitte den Kunden eintragen.");
        if (betrag <= 0) throw new ArgumentException("Der offene Betrag muss größer als 0 sein.");
        if (b.Faelle.Any(f => string.Equals(f.Rechnung, rechnung.Trim(), StringComparison.OrdinalIgnoreCase) && !f.Erledigt)) throw new InvalidOperationException($"Zur Rechnung {rechnung.Trim()} läuft schon ein Fall.");
        var f = new MahnFall { Id = BizJson.NewId("m"), Rechnung = rechnung.Trim(), Kunde = kunde.Trim(), Anschrift = anschrift.Trim().Length > 0 ? anschrift.Trim() : kunde.Trim(), Email = email.Trim(),
            Betrag = Math.Round(betrag, 2), Faellig = BizJson.Iso(faellig), Unternehmer = unternehmer, RechnungDatum = rechnungDatum is { } rd ? BizJson.Iso(rd) : "" };
        b.Faelle.Add(f);
        return f;
    }

    /// <summary>Aus dem Programm „Geld“: überfällige festgeschriebene Rechnungen werden zu Fällen (nicht doppelt). Abgleich: Ist eine übernommene Rechnung dort inzwischen bezahlt,
    /// endet ihr Mahnlauf („Zahlungseingang aus Geld“), Teilzahlungen mindern den offenen Betrag. Rückgabe: neu angelegt, beendet, Teilzahlungen.</summary>
    public static (int Neu, int Beendet, int Teil) AusGeld(MahnBuch b, RechnungsBuch rb, IEnumerable<Vorgang> archiv, DateOnly heute)
    {
        if (b.Absender.Name.Trim().Length == 0 && rb.Firma.Name.Trim().Length > 0) b.Absender = BizJson.Clone(rb.Firma);
        var alle = rb.Vorgaenge.Concat(archiv).Where(v => v.Art == "rechnung" && !v.Entwurf).GroupBy(v => v.Nummer).Select(g => g.OrderByDescending(v => v.Bezahlt).First()).ToList();
        int neu = 0, ende = 0, teil = 0;
        foreach (var v in alle)
        {
            var fall = b.Faelle.FirstOrDefault(f => f.Quelle == "geld" && f.Rechnung == v.Nummer);
            if (fall is not null)
            {
                if (fall.Erledigt) continue;
                var bezahltDort = Math.Round(fall.Betrag - Rechnungen.Offen(v), 2);
                if (v.Storniert || Rechnungen.Offen(v) <= 0) { fall.Bezahlt = fall.Betrag; fall.BezahltAm = v.BezahltAm.Length > 0 ? v.BezahltAm : BizJson.Iso(heute); fall.Notiz = (fall.Notiz + (v.Storniert ? " Rechnung storniert." : " Zahlungseingang aus Geld.")).Trim(); ende++; }
                else if (bezahltDort > fall.Bezahlt) { fall.Bezahlt = bezahltDort; fall.BezahltAm = v.BezahltAm; teil++; }
                continue;
            }
            if (Rechnungen.Status(v, heute).Id != "ueberfaellig") continue;
            var kunde = v.KundeAnschrift.Split('\n')[0].Trim();
            var k = rb.Kunden.FirstOrDefault(x => x.Id == v.KundeId && x.Id.Length > 0);
            var f2 = Anlegen(b, v.Nummer, kunde.Length > 0 ? kunde : "Kunde", Rechnungen.Offen(v), Rechnungen.Faellig(v)!.Value, v.KundeUnternehmer, v.KundeAnschrift, k?.Email is { Length: > 0 } m ? m : v.KundeEmail, BizJson.Datum(v.Datum));
            f2.Quelle = "geld"; neu++;
        }
        return (neu, ende, teil);
    }

    public static string Platzhalter(string text, MahnFall f, MahnEintrag e, MahnForderung fo) => text
        .Replace("{nummer}", f.Rechnung).Replace("{datum}", BizJson.TextOf(f.RechnungDatum.Length > 0 ? f.RechnungDatum : f.Faellig)).Replace("{faellig}", BizJson.TextOf(f.Faellig))
        .Replace("{betrag}", BizJson.Euro(f.Offen)).Replace("{frist}", BizJson.TextOf(e.FristBis)).Replace("{summe}", BizJson.Euro(fo.Gesamt)).Replace("{kunde}", f.Kunde);

    /// <summary>Text des Schreibens zu einem Verlaufseintrag (eigener Text des Falls, sonst Stufentext).</summary>
    public static string Brieftext(MahnBuch b, MahnFall f, MahnEintrag e, string? eigener = null)
    {
        var stufe = b.Einstellungen.Stufen[Math.Clamp(e.Stufe, 0, b.Einstellungen.Stufen.Count - 1)];
        var fo = Forderung(f, b.Einstellungen, BizJson.Datum(e.Datum) ?? DateOnly.FromDateTime(DateTime.Today));
        var t = eigener is { Length: > 0 } ? eigener : stufe.Text;
        return Platzhalter(t, f, e, fo);
    }

    /// <summary>Offene-Posten-Liste als CSV einlesen (aus Calc, Excel oder einer anderen Buchhaltung; Semikolon oder Komma, RFC 4180).
    /// Mit Kopfzeile werden die Spalten am Namen erkannt (Rechnung/Nr./Beleg, Kunde/Name/Debitor, Betrag/Offen, Fällig/Fälligkeit, E-Mail, Art/Kundenart);
    /// ohne Kopfzeile gilt die Reihenfolge Rechnung;Kunde;Betrag;Fällig[;E-Mail;Art]. „Verbraucher“/„privat“ in der Art = kein Unternehmen.
    /// Zeilen mit Fehlern werden nicht übernommen, sondern mit Zeilennummer gemeldet. Schon laufende Fälle bleiben unverändert.</summary>
    public static (int Neu, List<string> Fehler) OpCsv(MahnBuch b, string csv)
    {
        var rows = Shop.ParseCsv(csv ?? "");
        var fehler = new List<string>(); var neu = 0;
        if (rows.Count == 0) { fehler.Add("Die Datei enthält keine Zeilen."); return (0, fehler); }
        static string N(string s) => s.Trim().ToLowerInvariant().Replace("ä", "ae").Replace("ü", "ue").Replace("ö", "oe").Replace("-", "").Replace(".", "").Replace(" ", "");
        var head = rows[0].Select(N).ToArray();
        int Col(params string[] names) => Array.FindIndex(head, h => names.Any(n => h == n || h.StartsWith(n, StringComparison.Ordinal)));
        var hatKopf = head.Any(h => h.StartsWith("rechnung", StringComparison.Ordinal) || h is "nr" or "belegnr" or "belegnummer" or "kunde" or "betrag");
        int cR = 0, cK = 1, cB = 2, cF = 3, cM = 4, cA = 5;
        if (hatKopf)
        {
            cR = Col("rechnung", "rechnungsnr", "belegnr", "belegnummer", "beleg", "nr", "nummer"); cK = Col("kunde", "name", "debitor", "empfaenger");
            cB = Col("offen", "betrag", "summe", "brutto"); cF = Col("faellig", "faelligkeit", "faelligam"); cM = Col("email", "mail"); cA = Col("art", "kundenart", "typ");
            if (cR < 0 || cK < 0 || cB < 0 || cF < 0) { fehler.Add("In der Kopfzeile fehlen Spalten – nötig sind Rechnung, Kunde, Betrag und Fällig."); return (0, fehler); }
        }
        for (var i = hatKopf ? 1 : 0; i < rows.Count; i++)
        {
            var r = rows[i]; string C(int c) => c >= 0 && c < r.Length ? r[c].Trim() : "";
            if (r.All(x => x.Trim().Length == 0)) continue;
            try
            {
                if (!BizJson.TryBetrag(C(cB).Replace("€", "").Replace("EUR", ""), out var betrag)) throw new FormatException($"Betrag „{C(cB)}“ ist keine Zahl.");
                var faellig = BizJson.Datum(C(cF)) ?? throw new FormatException($"Fällig „{C(cF)}“ ist kein Datum.");
                var art = N(C(cA));
                var f = Anlegen(b, C(cR), C(cK), betrag, faellig, !(art.StartsWith("verbraucher", StringComparison.Ordinal) || art.StartsWith("privat", StringComparison.Ordinal)), "", C(cM));
                f.Quelle = "csv"; neu++;
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException) { fehler.Add($"Zeile {i + 1}: {ex.Message}"); }
        }
        return (neu, fehler);
    }

    /// <summary>Mahnschreiben als PDF (A4, Absender, Empfänger, Betreff, Text, Aufstellung mit Zinsrechnung, neue Frist, Bankverbindung).</summary>
    public static int Pdf(MahnBuch b, MahnFall f, MahnEintrag e, string path, string? eigenerText = null)
    {
        var stufe = b.Einstellungen.Stufen[Math.Clamp(e.Stufe, 0, b.Einstellungen.Stufen.Count - 1)];
        var tag = BizJson.Datum(e.Datum) ?? DateOnly.FromDateTime(DateTime.Today);
        var fo = Forderung(f, b.Einstellungen, tag);
        var a = b.Absender;
        using var pdf = new BizPdf($"{stufe.Name} {f.Rechnung}", a.Name) /* T-0826a: Autor ist der Absender oder leer, nie Trendo */;
        pdf.Footer = string.Join(" · ", new[] { a.Name, a.Strasse, a.PlzOrt, a.Email, a.Iban.Length > 0 ? "IBAN " + a.Iban : "", a.Bank, a.SteuerNr.Length > 0 ? "St.-Nr. " + a.SteuerNr : "" }.Where(x => x.Trim().Length > 0));
        pdf.At(string.Join(" · ", new[] { a.Name, a.Strasse, a.PlzOrt }.Where(x => x.Trim().Length > 0)), 20, 45, 90, 7, false, BizPdf.Grey);
        var y = 51.0;
        foreach (var line in f.Anschrift.Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0).Take(6)) { pdf.At(line.Trim(), 20, y, 90, 10.5); y += BizPdf.LineH(10.5); }
        var right = 125.0; var ry = 45.0;
        foreach (var (k, v) in new[] { ("Datum", BizJson.Text(tag)), ("Rechnung", f.Rechnung), ("Fällig seit", BizJson.TextOf(f.Faellig)) }) { pdf.At(k, right, ry, 25, 9, false, BizPdf.Grey); pdf.At(v, right + 25, ry, 40, 9); ry += 5; }
        pdf.Y = 98;
        pdf.Write($"{stufe.Name} zur Rechnung {f.Rechnung}", 13, true);
        pdf.Y += 4;
        pdf.Write("Sehr geehrte Damen und Herren,", 10.5);
        pdf.Y += 2;
        pdf.Write(Platzhalter(eigenerText is { Length: > 0 } ? eigenerText : stufe.Text, f, e, fo), 10.5);
        pdf.Y += 5;
        var rows = new List<string[]> { new[] { $"Rechnung {f.Rechnung}" + (f.RechnungDatum.Length > 0 ? $" vom {BizJson.TextOf(f.RechnungDatum)}" : ""), "offen", BizJson.Euro(fo.Haupt) } };
        if (fo.Gebuehren > 0) rows.Add(["Mahngebühren bisher", "", BizJson.Euro(fo.Gebuehren)]);
        if (fo.Pauschale > 0) rows.Add(["Pauschale nach § 288 Abs. 5 BGB" + (fo.Gebuehren > 0 ? " (abzüglich Mahngebühren)" : ""), "", BizJson.Euro(fo.Pauschale)]);
        foreach (var z in fo.Rechnung.Abschnitte) rows.Add([$"Verzugszinsen {BizJson.Text(z.Von)} – {BizJson.Text(z.Bis)} ({z.Tage} Tage)", BizJson.Num(z.Satz, "0.00") + " % p. a.", BizJson.Euro(z.Zins)]);
        rows.Add(["Gesamtbetrag", "", BizJson.Euro(fo.Gesamt)]);
        pdf.Table(["Posten", "Satz", "Betrag"], [110, 30, 30], "lrr", rows, 9.5, i => i == rows.Count - 1);
        pdf.Y += 3;
        if (fo.Rechnung.Abschnitte.Count > 0) pdf.Write($"Zinssatz: Basiszins (Tabelle der Deutschen Bundesbank, Stand {b.Einstellungen.BasiszinsStand}) plus {(f.Unternehmer ? AufschlagUnternehmen : AufschlagVerbraucher):0} Prozentpunkte (§ 288 BGB). {fo.Rechnung.Grund}.", 8.5, false, BizPdf.Grey);
        pdf.Y += 3;
        pdf.Write($"Bitte überweisen Sie {BizJson.Euro(fo.Gesamt)} bis zum {BizJson.TextOf(e.FristBis)}" + (a.Iban.Length > 0 ? $" auf das Konto IBAN {a.Iban}" + (a.Bank.Length > 0 ? $" ({a.Bank})" : "") : "") + $", Verwendungszweck: {f.Rechnung}.", 10.5, true);
        pdf.Y += 5;
        pdf.Write("Mit freundlichen Grüßen", 10.5);
        pdf.Y += 2;
        pdf.Write(a.Name.Length > 0 ? a.Name : "", 10.5);
        return pdf.Save(path);
    }

    /// <summary>Mahnliste als CSV (Semikolon, für Calc/Excel): alle Fälle mit Stand, nächster Schritt und Forderung zum Stichtag.</summary>
    public static string ListeCsv(MahnBuch b, DateOnly heute)
    {
        var sb = new StringBuilder("Rechnung;Kunde;Art;Fällig;Tage überfällig;Stufe;Offen;Gebühren;Pauschale;Zinsen;Gesamt;Nächster Schritt\r\n");
        foreach (var f in Sortiert(b, heute))
        {
            var fo = Forderung(f, b.Einstellungen, heute); var n = Naechster(b, f, heute);
            var tage = BizJson.Datum(f.Faellig) is { } d && heute > d ? heute.DayNumber - d.DayNumber : 0;
            sb.Append(string.Join(";", ExportZelle.Csv(f.Rechnung), ExportZelle.Csv(f.Kunde), f.Unternehmer ? "Unternehmen" : "Verbraucher", ExportZelle.Csv(BizJson.TextOf(f.Faellig)), tage.ToString(CultureInfo.InvariantCulture),
                ExportZelle.Csv(f.Stufe < 0 ? "–" : b.Einstellungen.Stufen[Math.Min(f.Stufe, b.Einstellungen.Stufen.Count - 1)].Name),
                fo.Haupt.ToString("0.00", De), fo.Gebuehren.ToString("0.00", De), fo.Pauschale.ToString("0.00", De), fo.Zinsen.ToString("0.00", De), fo.Gesamt.ToString("0.00", De), ExportZelle.Csv(n.Text))).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Reihenfolge der Mahnliste: zuerst „mahnen“, dann „warten“, „ausgeschöpft“, „noch nicht fällig“, „gesperrt“, „bezahlt“; innerhalb nach Fälligkeit.</summary>
    public static List<MahnFall> Sortiert(MahnBuch b, DateOnly heute) =>
        [.. b.Faelle.OrderBy(f => Naechster(b, f, heute).Art switch { "mahnen" => 0, "ausgeschoepft" => 1, "warten" => 2, "nicht-faellig" => 3, "gesperrt" => 4, _ => 5 }).ThenBy(f => f.Faellig, StringComparer.Ordinal)];

    /// <summary>Zahlen für die Kopfleiste: offen gesamt, Anzahl „jetzt mahnen“, in Mahnung, gesperrt, bezahlt.</summary>
    public static (decimal Offen, int Faellig, int InMahnung, int Gesperrt, int Bezahlt) Kennzahlen(MahnBuch b, DateOnly heute) =>
        (b.Faelle.Where(f => !f.Erledigt).Sum(f => f.Offen), b.Faelle.Count(f => Naechster(b, f, heute).Art == "mahnen"), b.Faelle.Count(f => !f.Erledigt && f.Stufe >= 0),
         b.Faelle.Count(f => f.Gesperrt && !f.Erledigt), b.Faelle.Count(f => f.Erledigt));

    /// <summary>Beispiel mit neutralen Daten.</summary>
    public static JsonObject Beispiel(DateOnly heute)
    {
        var b = new MahnBuch { Absender = new() { Name = "Erika Muster Webdesign", Strasse = "Musterstraße 1", PlzOrt = "12345 Musterstadt", Email = "rechnung@example.org", Iban = "DE89370400440532013000", Bank = "Beispielbank", SteuerNr = "12/345/67890" } };
        var a = Anlegen(b, "RE-2026-014", "Beispiel GmbH", 1428m, heute.AddDays(-45), true, "Beispiel GmbH\nHauptstraße 5\n54321 Beispielhausen", "einkauf@example.com", heute.AddDays(-59));
        a.Verlauf.Add(new() { Stufe = 0, Datum = BizJson.Iso(heute.AddDays(-20)), FristBis = BizJson.Iso(heute.AddDays(-13)) }); a.Stufe = 0;
        Anlegen(b, "RE-2026-019", "Max Mustermann", 249.90m, heute.AddDays(-12), false, "Max Mustermann\nGartenweg 3\n12345 Musterstadt", "max@example.net", heute.AddDays(-26));
        var c = Anlegen(b, "RE-2026-022", "Muster & Partner", 560m, heute.AddDays(-30), true, "Muster & Partner\nAm Markt 2\n12345 Musterstadt", "", heute.AddDays(-44));
        c.Gesperrt = true; c.Notiz = "Ratenzahlung vereinbart";
        return Json(b);
    }

    /// <summary>Was die KI sieht und ändern darf, steht in der Seite; hier nur die Prüfung eines KI-Texts: keine Drohungen über das Gesetz hinaus, keine erfundenen Beträge.</summary>
    public static string? KiTextProblem(string text, MahnFall f)
    {
        var t = (text ?? "").Trim();
        if (t.Length < 30) return "Der Text ist zu kurz.";
        if (t.Length > 2500) return "Der Text ist zu lang (höchstens 2500 Zeichen).";
        foreach (var w in new[] { "strafanzeige", "polizei", "schufa", "pfändung", "gerichtsvollzieher", "haft" })
            if (t.Contains(w, StringComparison.OrdinalIgnoreCase)) return $"Der Text droht mit „{w}“ – das gehört nicht in ein Mahnschreiben. Nicht übernommen.";
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(t, @"\d{1,3}(?:\.\d{3})*,\d{2}\s*(?:€|EUR|Euro)"))
            return $"Der Text nennt selbst einen Betrag („{m.Value}“). Beträge setzt Trendo über {{betrag}} oder {{summe}} ein – nicht übernommen.";
        return null;
    }
}
