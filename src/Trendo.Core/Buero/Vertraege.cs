using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Sys;

namespace Trendo.Core.Buero;

// ===================== STUDIO-CONTRACTS-01 Verträge-Ordner (T-0671) =====================
// Clean-Room nach dem Bedienkonzept von Vertragsverwaltungen (Volders, Aboalarm, Finanzguru): Verträge erfassen, Kündigungsfrist berechnen,
// Fristen-Ampel, Erinnerungen als Kalenderdatei, Kosten im Überblick, Kündigungsschreiben als Brief-Entwurf. Es wird nichts versendet.

public sealed class Vertrag
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Anbieter { get; set; } = "";
    /// <summary>Anschrift des Anbieters (für das Kündigungsschreiben), mehrzeilig.</summary>
    public string Anschrift { get; set; } = "";
    public string Kategorie { get; set; } = "Sonstiges";
    public string Kundennummer { get; set; } = "";
    /// <summary>Vertragsbeginn als JJJJ-MM-TT.</summary>
    public string Beginn { get; set; } = "";
    /// <summary>Mindestlaufzeit in Monaten; 0 = unbefristet (jederzeit mit Frist kündbar).</summary>
    public int LaufzeitMonate { get; set; } = 24;
    /// <summary>Verlängerung nach Ablauf in Monaten; 0 = endet von selbst. Bei unbefristeten Verträgen ohne Bedeutung.</summary>
    public int VerlaengerungMonate { get; set; } = 1;
    public int FristWert { get; set; } = 1;
    /// <summary>tage, wochen oder monate.</summary>
    public string FristEinheit { get; set; } = "monate";
    /// <summary>Unbefristet: Kündigung nur zum Monatsende (häufig bei Abos und Mietverträgen).</summary>
    public bool ZumMonatsende { get; set; } = true;
    /// <summary>T-0829e: wozu gekündigt werden kann – laufzeitende, monatsende, quartalsende oder jederzeit. Leer (Ordner von früher) = wie bisher:
    /// mit Mindestdauer zum Laufzeitende, unbefristet nach <see cref="ZumMonatsende"/>.</summary>
    public string KuendigungZum { get; set; } = "";
    public decimal Kosten { get; set; }
    /// <summary>monat, quartal, halbjahr, jahr oder einmalig.</summary>
    public string Intervall { get; set; } = "monat";
    public List<string> Dokumente { get; set; } = [];
    /// <summary>Gekündigt zum (JJJJ-MM-TT); leer = läuft.</summary>
    public string GekuendigtZum { get; set; } = "";
    public string Notiz { get; set; } = "";
}

public sealed class VertragsOrdner
{
    public List<Vertrag> Vertraege { get; set; } = [];
    /// <summary>Erinnerung so viele Tage vor dem letzten Kündigungstag.</summary>
    public int VorlaufTage { get; set; } = 14;

    static readonly JsonSerializerOptions O = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
    public JsonObject ToJson() => JsonSerializer.SerializeToNode(this, O)!.AsObject();
    public static VertragsOrdner FromJson(JsonNode? n)
    {
        if (n is not JsonObject o) return new();
        try { return Geordnet(o.Deserialize<VertragsOrdner>(O) ?? new()); } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException) { return new(); }
    }

    /// <summary>T-0829e2 (W6): Wie <see cref="FromJson"/>, aber ein Wert, der nicht passt, wird gemeldet statt übergangen. Alles, was den Ordner ändert, liest ihn so –
    /// sonst würde die nächste Änderung die unlesbaren Verträge überschreiben.</summary>
    public static VertragsOrdner Streng(JsonNode? n)
    {
        if (n is null) return new(); if (n is not JsonObject o) throw Kaputt("");
        VertragsOrdner r; try { r = o.Deserialize<VertragsOrdner>(O)!; } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException or FormatException) { throw Kaputt((e as JsonException)?.Path ?? "", e); }
        var falsch = r.Vertraege?.FindIndex(v => v is not null && v.Kosten is < 0 or > MaxKosten) ?? -1;
        return falsch < 0 ? Geordnet(r) : throw Kaputt($"$.vertraege[{falsch}].kosten");
    }

    /// <summary>Lässt sich der gespeicherte Vertragsordner vollständig lesen? Sonst <see cref="BizDatenException"/> mit der Stelle; die Datei bleibt dann unverändert.</summary>
    public static void DatenPruefen(JsonObject daten) => _ = Streng(daten["ordner"]);

    static BizDatenException Kaputt(string pfad, Exception? e = null)
    {
        var m = System.Text.RegularExpressions.Regex.Match(pfad, @"^\$\.vertraege\[(\d+)\](?:\.(\w+))?"); var wo = "";
        if (m.Success) wo = $" bei Vertrag {int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) + 1}" + (m.Groups[2].Success ? $" (Angabe „{m.Groups[2].Value}“)" : "");
        else if (pfad.TrimStart('$', '.') is { Length: > 0 } f) wo = $" bei der Angabe „{f}“";
        return new($"Die Daten im Vertragsordner sind{wo} beschädigt.", e);
    }

    /// <summary>Gespeicherte Ordner können beschädigt oder von Hand geändert sein: fehlende Texte, doppelte Kennungen und unsinnige Beträge dürfen weder abstürzen
    /// noch zwei Verträge verwechseln. Gültige Angaben bleiben unverändert.</summary>
    static VertragsOrdner Geordnet(VertragsOrdner o)
    {
        o.Vertraege = [.. (o.Vertraege ?? []).Where(v => v is not null)]; o.VorlaufTage = Math.Clamp(o.VorlaufTage, 0, 365);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < o.Vertraege.Count; i++)
        {
            var v = o.Vertraege[i];
            v.Name ??= ""; v.Anbieter ??= ""; v.Anschrift ??= ""; v.Kategorie ??= "Sonstiges"; v.Kundennummer ??= ""; v.Beginn ??= ""; v.FristEinheit ??= "monate"; v.KuendigungZum ??= ""; v.Intervall ??= "monat"; v.GekuendigtZum ??= ""; v.Notiz ??= "";
            v.Dokumente = [.. (v.Dokumente ?? []).Where(x => !string.IsNullOrWhiteSpace(x))];
            v.Kosten = Math.Clamp(v.Kosten, 0m, MaxKosten);
            if (string.IsNullOrEmpty(v.Id) || !ids.Add(v.Id)) { var n = i; while (!ids.Add("nr" + n)) n++; v.Id = "nr" + n; }
        }
        return o;
    }
    public const decimal MaxKosten = 100_000_000m;
}

/// <summary>Stand eines Vertrags an einem Tag: nächstes mögliches Ende, letzter Tag für den Zugang der Kündigung, Ampel.</summary>
public sealed record VertragsStand(DateTime? Ende, DateTime? KuendigenBis, int? TageBis, string Ampel, string Text);

public static class Vertraege
{
    public static readonly string[] Kategorien = ["Handy & Internet", "Strom & Gas", "Versicherung", "Streaming & Abos", "Fitness & Verein", "Wohnen & Miete", "Auto & Mobilität", "Finanzen", "Sonstiges"];
    public static readonly (string Id, string Name, int Monate)[] Intervalle = [("monat", "monatlich", 1), ("quartal", "vierteljährlich", 3), ("halbjahr", "halbjährlich", 6), ("jahr", "jährlich", 12), ("einmalig", "einmalig", 0)];
    public static readonly (string Id, string Name)[] Einheiten = [("tage", "Tage"), ("wochen", "Wochen"), ("monate", "Monate")];
    /// <summary>T-0829e: wozu gekündigt werden kann.</summary>
    public static readonly (string Id, string Name)[] Termine = [("laufzeitende", "zum Laufzeitende"), ("monatsende", "zum Monatsende"), ("quartalsende", "zum Quartalsende"), ("jederzeit", "jederzeit, taggenau")];
    /// <summary>Größte Laufzeit, Verlängerung und Frist (Anzahl) – mehr ist ein Tippfehler.</summary>
    public const int MaxWert = 1200;
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static DateTime? Datum(string s) =>
        DateTime.TryParseExact((s ?? "").Trim(), ["yyyy-MM-dd", "dd.MM.yyyy", "d.M.yyyy", "dd.MM.yy"], De, DateTimeStyles.None, out var d) ? d.Date : null;
    /// <summary>Betrag wie getippt: „12,50“, „1.234,50“, „12.50“, „12 €“. Null, wenn es kein Betrag von 0 bis <see cref="VertragsOrdner.MaxKosten"/> ist oder sich nicht
    /// eindeutig lesen lässt („12.5555“, „1.2.3“) – dann fragt die Oberfläche nach, statt etwas anderes einzutragen.</summary>
    public static decimal? Betrag(string s)
    {
        s = (s ?? "").Replace("€", "").Trim(); if (s.Length is 0 or > 24) return null; s = Zahltext.OhneAbstand(s);
        if (!System.Text.RegularExpressions.Regex.IsMatch(s, @"^([0-9]+|[1-9][0-9]{0,2}(\.[0-9]{3})+)(,[0-9]{0,2})?$"))
            { if (!System.Text.RegularExpressions.Regex.IsMatch(s, @"^[0-9]+\.[0-9]{1,2}$")) return null; s = s.Replace('.', ','); }
        return decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands, De, out var d) && d <= VertragsOrdner.MaxKosten ? d : null;
    }
    public static string Iso(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Text(DateTime d) => d.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);

    /// <summary>Letzter Tag, an dem die Kündigung beim Anbieter eingehen muss, damit der Vertrag zum <paramref name="ende"/> endet: der späteste Tag, dessen volle Frist
    /// bis dahin abgelaufen ist (Ende 30.06., 3 Monate → 31.03.; Ende 28.02., 1 Monat → 31.01.; Ende 30.03., 1 Monat → 28.02.). Wochen und Tage genau.</summary>
    public static DateTime KuendigenBis(DateTime ende, int wert, string einheit)
    {
        if (wert < 0) throw new ArgumentException("Die Kündigungsfrist kann nicht negativ sein.");
        if (wert > MaxWert) throw new ArgumentException($"Die Kündigungsfrist ist zu lang (höchstens {MaxWert}).");
        if (einheit is not ("tage" or "wochen" or "monate")) throw new ArgumentException("Fristeinheit: tage, wochen oder monate.");
        if (einheit == "tage") return ende.AddDays(-wert);
        if (einheit == "wochen") return ende.AddDays(-7 * wert);
        var bis = ende.AddMonths(-wert);
        while (bis.AddDays(1).AddMonths(wert) <= ende) bis = bis.AddDays(1); // höchstens drei Schritte (kurze Monate)
        return bis;
    }

    static DateTime Frist(DateTime ab, int wert, string einheit) => einheit switch { "tage" => ab.AddDays(wert), "wochen" => ab.AddDays(7 * wert), "monate" => ab.AddMonths(wert), _ => throw new ArgumentException("Fristeinheit: tage, wochen oder monate.") };

    static DateTime MonthEnd(DateTime d) => new DateTime(d.Year, d.Month, 1).AddMonths(1).AddDays(-1);
    static DateTime QuarterEnd(DateTime d) => MonthEnd(new DateTime(d.Year, (d.Month - 1) / 3 * 3 + 3, 1));

    /// <summary>Letzter Tag nach <paramref name="monate"/> Monaten ab <paramref name="beginn"/>: der Tag vor dem gleichen Datum (15.03. + 24 Monate → 14.03.).
    /// Gibt es das Datum im Zielmonat nicht, der Monatsletzte (31.01. + 1 Monat → 28.02.; 29.02.2024 + 12 Monate → 28.02.2025).</summary>
    public static DateTime LaufzeitEnde(DateTime beginn, int monate)
    {
        var z = beginn.AddMonths(monate);
        return z.Day < beginn.Day ? z : z.AddDays(-1);
    }

    /// <summary>Wozu dieser Vertrag gekündigt werden kann (Ordner von früher ohne die Angabe: wie damals gerechnet).</summary>
    public static string Termin(Vertrag v) => v.KuendigungZum switch
    {
        "monatsende" or "quartalsende" or "jederzeit" => v.KuendigungZum,
        "laufzeitende" when v.LaufzeitMonate > 0 => "laufzeitende",
        _ => v.LaufzeitMonate > 0 ? "laufzeitende" : v.ZumMonatsende ? "monatsende" : "jederzeit",
    };

    /// <summary>Endet nach der Mindestdauer ohne Kündigung.</summary>
    public static bool EndetVonSelbst(Vertrag v) => v.LaufzeitMonate > 0 && v.VerlaengerungMonate == 0 && Termin(v) == "laufzeitende";

    static DateTime Geprueft(Vertrag v)
    {
        var beginn = Datum(v.Beginn) ?? throw new FormatException($"„{v.Name}“: Beginn bitte als Datum, z. B. 2025-03-15 oder 15.03.2025.");
        if (v.FristWert < 0 || v.LaufzeitMonate < 0 || v.VerlaengerungMonate < 0) throw new ArgumentException($"„{v.Name}“: Laufzeit, Verlängerung und Frist dürfen nicht negativ sein.");
        if (v.FristWert > MaxWert || v.LaufzeitMonate > MaxWert || v.VerlaengerungMonate > MaxWert) throw new ArgumentException($"„{v.Name}“: Laufzeit, Verlängerung oder Frist ist zu groß (höchstens {MaxWert}).");
        if (v.FristEinheit is not ("tage" or "wochen" or "monate")) throw new ArgumentException($"„{v.Name}“: Die Kündigungsfrist braucht Tage, Wochen oder Monate.");
        if (beginn.Year is < 1900 or > 2200) throw new ArgumentException($"„{v.Name}“: Beginn bitte zwischen 1900 und 2200.");
        return beginn;
    }

    /// <summary>Nächstes Vertragsende, zu dem man heute noch kündigen kann. Zum Laufzeitende: Mindestdauer (Beginn 15.03.2025, 24 Monate → 14.03.2027), danach je Verlängerung weiter.
    /// Zum Monats- oder Quartalsende und jederzeit: frühestes Ende ab heute plus Frist, aber nie vor dem Ende der Mindestdauer.
    /// Null, wenn der Vertrag ohne Kündigung endet und schon vorbei ist.</summary>
    public static DateTime? NaechstesEnde(Vertrag v, DateTime heute)
    {
        heute = heute.Date; var beginn = Geprueft(v); var termin = Termin(v);
        if (termin != "laufzeitende")
        {
            var e = Frist(heute < beginn ? beginn : heute, v.FristWert, v.FristEinheit);
            if (v.LaufzeitMonate > 0 && LaufzeitEnde(beginn, v.LaufzeitMonate) is var mindest && mindest > e) e = mindest;
            return termin switch { "monatsende" => MonthEnd(e), "quartalsende" => QuarterEnd(e), _ => e };
        }
        if (EndetVonSelbst(v)) return LaufzeitEnde(beginn, v.LaufzeitMonate) is var fest && fest >= heute ? fest : null;
        return LaufzeitEnde(beginn, v.LaufzeitMonate + Verlaengerungen(v, beginn, heute) * v.VerlaengerungMonate);
    }

    /// <summary>Wie oft sich der Vertrag verlängert hat oder nicht mehr verhindern lässt.</summary>
    static int Verlaengerungen(Vertrag v, DateTime beginn, DateTime heute)
    {
        // gleich in die Nähe springen (ein alter Vertrag mit Verlängerung um einen Monat hätte sonst Tausende Schritte)
        var monate = (heute.Year - beginn.Year) * 12 + heute.Month - beginn.Month - v.LaufzeitMonate;
        var n = Math.Max(0, monate / v.VerlaengerungMonate - 1);
        while (KuendigenBis(LaufzeitEnde(beginn, v.LaufzeitMonate + n * v.VerlaengerungMonate), v.FristWert, v.FristEinheit) < heute) n++;
        return n;
    }

    /// <summary>T-0829e: Die letzte Frist ist verstrichen, das Ende aber noch nicht erreicht – der Vertrag verlängert sich. Null, wenn nichts verpasst wurde.</summary>
    public static (DateTime Ende, DateTime Bis, DateTime NeuesEnde)? Verpasst(Vertrag v, DateTime heute)
    {
        heute = heute.Date;
        if (Datum(v.GekuendigtZum) is not null || Termin(v) != "laufzeitende" || EndetVonSelbst(v)) return null;
        DateTime beginn; try { beginn = Geprueft(v); } catch (Exception e) when (e is FormatException or ArgumentException) { return null; }
        var n = Verlaengerungen(v, beginn, heute); if (n == 0) return null;
        var ende = LaufzeitEnde(beginn, v.LaufzeitMonate + (n - 1) * v.VerlaengerungMonate);
        return ende < heute ? null : (ende, KuendigenBis(ende, v.FristWert, v.FristEinheit), LaufzeitEnde(beginn, v.LaufzeitMonate + n * v.VerlaengerungMonate));
    }

    /// <summary>Beginn des laufenden Zeitraums (Mindestdauer oder Verlängerung), für den Balken im Zeitstrahl.</summary>
    public static DateTime? Zeitraum(Vertrag v, DateTime heute)
    {
        DateTime beginn; try { beginn = Geprueft(v); } catch (Exception e) when (e is FormatException or ArgumentException) { return null; }
        if (Termin(v) != "laufzeitende" || EndetVonSelbst(v) || v.LaufzeitMonate == 0) return beginn;
        var erstes = LaufzeitEnde(beginn, v.LaufzeitMonate); if (erstes >= heute) return beginn;
        var n = 0; while (n < 20000 && LaufzeitEnde(beginn, v.LaufzeitMonate + n * v.VerlaengerungMonate) < heute) n++;
        return LaufzeitEnde(beginn, v.LaufzeitMonate + (n - 1) * v.VerlaengerungMonate).AddDays(1);
    }

    /// <summary>Stand mit Ampel: rot = höchstens 14 Tage bis zum letzten Kündigungstag, gelb = höchstens 60 Tage, grün = mehr Zeit, grau = gekündigt oder abgelaufen.</summary>
    public static VertragsStand Stand(Vertrag v, DateTime heute)
    {
        heute = heute.Date;
        if (Datum(v.GekuendigtZum) is { } gz) return new(gz, null, null, "grau", gz < heute ? $"Beendet am {Text(gz)}" : $"Gekündigt zum {Text(gz)}");
        DateTime? ende;
        try { ende = NaechstesEnde(v, heute); }
        catch (Exception e) when (e is FormatException or ArgumentException) { return new(null, null, null, "grau", e.Message); }
        if (ende is null) return new(null, null, null, "grau", "Abgelaufen (endet ohne Kündigung)");
        if (EndetVonSelbst(v)) return new(ende, null, (int)(ende.Value - heute).TotalDays, "grau", $"Endet von selbst am {Text(ende.Value)}");
        var bis = KuendigenBis(ende.Value, v.FristWert, v.FristEinheit); var tage = (int)(bis - heute).TotalDays;
        var ampel = tage <= 14 ? "rot" : tage <= 60 ? "gelb" : "gruen";
        var when = tage == 0 ? "heute" : tage == 1 ? "morgen" : $"in {tage} Tagen";
        return new(ende, bis, tage, ampel, $"Die Kündigung muss bis {Text(bis)} ({when}) beim Anbieter sein – dann endet er am {Text(ende.Value)}");
    }

    /// <summary>Kosten auf einen Monat umgerechnet (einmalige Kosten zählen nicht).</summary>
    public static decimal ProMonat(Vertrag v) => Intervalle.FirstOrDefault(i => i.Id == v.Intervall).Monate is var m and > 0 ? Math.Round(v.Kosten / m, 2, MidpointRounding.AwayFromZero) : 0m;
    public static decimal ProJahr(Vertrag v) => Intervalle.FirstOrDefault(i => i.Id == v.Intervall).Monate is var m and > 0 ? Math.Round(v.Kosten * 12m / m, 2, MidpointRounding.AwayFromZero) : 0m;

    /// <summary>Laufende Verträge (nicht gekündigt oder Ende noch nicht erreicht).</summary>
    public static bool Laeuft(Vertrag v, DateTime heute) => Schluss(v) is not { } e || e >= heute.Date;

    /// <summary>Festes Ende: gekündigt oder Mindestdauer ohne Verlängerung; null = läuft weiter.</summary>
    static DateTime? Schluss(Vertrag v)
    {
        if (Datum(v.GekuendigtZum) is { } g) return g;
        if (!EndetVonSelbst(v)) return null;
        try { return LaufzeitEnde(Geprueft(v), v.LaufzeitMonate); } catch (Exception e) when (e is FormatException or ArgumentException) { return null; }
    }

    // ---------- T-0829e: Zeitstrahl, Kalender, Kosten je Monat ----------

    /// <summary>Ein Tag im Fristenkalender. Art: kuendigen (letzter Kündigungstag), ende (Vertrag endet) oder zahlung.</summary>
    public sealed record Ereignis(DateTime Tag, string Art, string VertragId, string Name, string Ampel, decimal Betrag);

    /// <summary>Rechnerische Zahltage zwischen <paramref name="von"/> und <paramref name="bis"/> (höchstens 20 Jahre): ab Beginn im Abstand der Zahlweise, bis zum festen Ende.
    /// Der wirkliche Abbuchungstag steht auf der Rechnung.</summary>
    public static List<DateTime> Zahltage(Vertrag v, DateTime von, DateTime bis)
    {
        var tage = new List<DateTime>(); if (Datum(v.Beginn) is not { } b || b.Year is < 1900 or > 2200 || v.Kosten <= 0) return tage;
        var art = Intervalle.FirstOrDefault(i => i.Id == v.Intervall); if (art.Id is null) return tage;
        if (Schluss(v) is { } s && s < bis) bis = s;
        if (bis > von.AddYears(20)) bis = von.AddYears(20);
        if (art.Monate == 0) { if (b >= von && b <= bis) tage.Add(b); return tage; }
        var n = Math.Max(0, ((von.Year - b.Year) * 12 + von.Month - b.Month) / art.Monate - 1);
        for (; b.AddMonths(n * art.Monate) is var t && t <= bis; n++) if (t >= von) tage.Add(t);
        return tage;
    }

    public sealed record MonatsKosten(int Jahr, int Monat, decimal Betrag, List<(string Id, string Name, decimal Betrag)> Posten);

    /// <summary>Was in jedem Monat des Jahres fällig wird (rechnerisch nach Beginn und Zahlweise), teuerste Posten zuerst.</summary>
    public static List<MonatsKosten> KostenJahr(IEnumerable<Vertrag> list, int jahr)
    {
        jahr = Math.Clamp(jahr, 1900, 2300); var von = new DateTime(jahr, 1, 1); var bis = new DateTime(jahr, 12, 31);
        var posten = Enumerable.Range(0, 12).Select(_ => new List<(string Id, string Name, decimal Betrag)>()).ToArray();
        foreach (var v in list) foreach (var g in Zahltage(v, von, bis).GroupBy(t => t.Month)) posten[g.Key - 1].Add((v.Id, v.Name, v.Kosten * g.Count()));
        return [.. posten.Select((p, i) => new MonatsKosten(jahr, i + 1, p.Sum(x => x.Betrag), [.. p.OrderByDescending(x => x.Betrag)]))];
    }

    /// <summary>Alle Tage eines Monats, an denen etwas ansteht: letzter Kündigungstag, Vertragsende, Zahlung.</summary>
    public static List<Ereignis> Kalender(IEnumerable<Vertrag> list, DateTime heute, int jahr, int monat)
    {
        var von = new DateTime(Math.Clamp(jahr, 1900, 2300), Math.Clamp(monat, 1, 12), 1); var bis = MonthEnd(von); var l = new List<Ereignis>();
        foreach (var v in list)
        {
            var s = Stand(v, heute);
            if (s.KuendigenBis is { } k && k >= von && k <= bis) l.Add(new(k, "kuendigen", v.Id, v.Name, s.Ampel, 0));
            if (s.Ende is { } e && e >= von && e <= bis && s.KuendigenBis is null) l.Add(new(e, "ende", v.Id, v.Name, s.Ampel, 0));
            foreach (var z in Zahltage(v, von, bis)) l.Add(new(z, "zahlung", v.Id, v.Name, s.Ampel, v.Kosten));
        }
        return [.. l.OrderBy(x => x.Tag).ThenBy(x => x.Art switch { "kuendigen" => 0, "ende" => 1, _ => 2 }).ThenBy(x => x.Name, StringComparer.Ordinal)];
    }

    /// <summary>Suche über Name, Anbieter, Kundennummer, Kategorie, Notiz und Dateinamen der Dokumente; mehrere Wörter müssen alle vorkommen.</summary>
    public static bool Passt(Vertrag v, string suche)
    {
        if (string.IsNullOrWhiteSpace(suche)) return true;
        var alles = string.Join("\n", v.Name, v.Anbieter, v.Kundennummer, v.Kategorie, v.Notiz, string.Join("\n", v.Dokumente.Select(Path.GetFileName)));
        return suche.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => alles.Contains(w, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>Prüfpunkte für eine Kündigung außer der Reihe (CON-11) – Fragen und Hinweise, keine Rechtsberatung und keine Aussage, dass ein Recht besteht.</summary>
    public static IReadOnlyList<string> Sonderkuendigung(Vertrag v)
    {
        var l = new List<string> { "Wurde der Preis erhöht oder die Leistung geändert? Dann steht im Schreiben des Anbieters oft eine eigene Frist.", "Ist der Vertrag erst ein paar Tage alt und online oder am Telefon geschlossen? Dann die Widerrufsbelehrung ansehen." };
        switch (v.Kategorie)
        {
            case "Handy & Internet": l.Add("Ziehst du um oder ist der Anschluss dauerhaft langsamer als versprochen? Beim Anbieter nachfragen, was dann gilt."); break;
            case "Strom & Gas": l.Add("Ziehst du um? Viele Verträge haben dafür eine eigene, kurze Frist."); break;
            case "Versicherung": l.Add("Gab es gerade einen Schadenfall oder fällt das versicherte Risiko weg? Die Bedingungen nennen dafür eigene Fristen."); break;
            case "Fitness & Verein": l.Add("Kannst du dauerhaft nicht mehr trainieren? Das Studio verlangt dafür meist einen Nachweis."); break;
            case "Wohnen & Miete": l.Add("Kommt eine Mieterhöhung oder Modernisierung? Im Schreiben steht, bis wann du reagieren kannst."); break;
        }
        return l;
    }

    public sealed record KostenUebersicht(decimal Monat, decimal Jahr, List<(string Kategorie, decimal Monat, decimal Jahr, int Anzahl)> Kategorien, decimal Gespart);
    /// <summary>Kosten pro Monat und Jahr, nach Kategorie (teuerste zuerst). <see cref="KostenUebersicht.Gespart"/> = Jahreskosten gekündigter Verträge.</summary>
    public static KostenUebersicht Kosten(IEnumerable<Vertrag> list, DateTime heute)
    {
        var l = list.ToList(); var run = l.Where(v => Laeuft(v, heute)).ToList();
        var cats = run.GroupBy(v => v.Kategorie.Trim().Length > 0 ? v.Kategorie.Trim() : "Sonstiges")
            .Select(g => (g.Key, g.Sum(ProMonat), g.Sum(ProJahr), g.Count())).OrderByDescending(x => x.Item3).ToList();
        return new(run.Sum(ProMonat), run.Sum(ProJahr), cats, l.Where(v => Datum(v.GekuendigtZum) is not null).Sum(ProJahr));
    }

    /// <summary>Erinnerungen als Kalenderdatei (vorhandener ICS-Weg des Kalenders): je Vertrag ein ganztägiger Termin am letzten Kündigungstag mit Erinnerung <paramref name="vorlaufTage"/> vorher.</summary>
    public static string Ics(IEnumerable<Vertrag> list, DateTime heute, int vorlaufTage = 14)
    {
        if (vorlaufTage is < 0 or > 365) throw new ArgumentException("Die Erinnerung muss zwischen 0 und 365 Tagen vorher liegen.");
        var events = new List<CalEvent>();
        foreach (var v in list)
        {
            var s = Stand(v, heute);
            if (s.KuendigenBis is not { } bis || s.Ende is not { } ende) continue;
            var notes = $"Vertrag: {v.Name} bei {v.Anbieter}" + (v.Kundennummer.Trim().Length > 0 ? $", Kundennummer {v.Kundennummer.Trim()}" : "") +
                        $"\nDie Kündigung muss bis {Text(bis)} beim Anbieter sein – dann endet der Vertrag am {Text(ende)}.";
            events.Add(new CalEvent($"vertrag-{(v.Id.Length > 0 ? v.Id : Guid.NewGuid().ToString("N")[..8])}-{bis:yyyyMMdd}@vertraege", bis, bis.AddDays(1),
                $"Kündigung muss heute beim Anbieter sein: {v.Name}", "", notes, AllDay: true, RemindMin: vorlaufTage * 24 * 60));
        }
        if (events.Count == 0) throw new InvalidOperationException("Kein laufender Vertrag mit Kündigungsfrist – nichts zu erinnern.");
        return Sys.Ics.Export(events);
    }

    /// <summary>Kündigungsschreiben als Brief-Entwurf (Vorlage „Kündigung“ des Brief-Kerns), zum berechneten Ende und hilfsweise zum nächstmöglichen Zeitpunkt.
    /// Wird nicht versendet – der Entwurf geht an „Briefe schreiben“ oder wird als PDF gespeichert.</summary>
    public static LetterDraft Kuendigung(Vertrag v, DateTime heute, LetterDraft? absender = null)
    {
        var t = LetterKit.TemplateById("kuendigung") ?? throw new InvalidOperationException("Die Brief-Vorlage „Kündigung“ fehlt.");
        var s = Stand(v, heute);
        var nr = v.Kundennummer.Trim().Length > 0 ? v.Kundennummer.Trim() : "[Vertragsnummer]";
        var zum = s.Ende is { } e && s.Ampel != "grau" ? $"fristgerecht zum {Text(e)}, hilfsweise zum nächstmöglichen Zeitpunkt" : "fristgerecht zum nächstmöglichen Zeitpunkt";
        var body = t.Body.Replace("fristgerecht zum nächstmöglichen Zeitpunkt", zum);
        body += "\n\nHiermit widerrufe ich eine erteilte Einzugsermächtigung (SEPA-Lastschriftmandat) zum Vertragsende. Bitte senden Sie mir keine Angebote zur Vertragsverlängerung.";
        var recipient = string.Join("\n", new[] { v.Anbieter.Trim(), v.Anschrift.Trim() }.Where(x => x.Length > 0));
        var d = new LetterDraft
        {
            Category = "kuendigung", Recipient = recipient.Length > 0 ? recipient : "[Anbieter und Anschrift]", Date = heute.Date,
            Subject = t.Subject.Replace("[Vertragsnummer]", nr) + (v.Name.Trim().Length > 0 ? $" ({v.Name.Trim()})" : ""), Reference = v.Kundennummer.Trim(), Body = body,
        };
        if (absender is not null) { d.SenderName = absender.SenderName; d.SenderStreet = absender.SenderStreet; d.SenderCity = absender.SenderCity; d.SenderContact = absender.SenderContact; d.Place = absender.Place; }
        return d;
    }

    /// <summary>Übersicht als CSV (Excel, Tabellen).</summary>
    public static string Csv(IEnumerable<Vertrag> list, DateTime heute)
    {
        static string Q(string s) => ExportZelle.Csv(s);
        var sb = new StringBuilder("Name;Anbieter;Kategorie;Kundennummer;Beginn;Kosten;Intervall;Pro Monat;Nächstes Ende;Kündigung beim Anbieter bis;Ampel\r\n");
        foreach (var v in list)
        {
            var s = Stand(v, heute);
            sb.Append(string.Join(";", Q(v.Name), Q(v.Anbieter), Q(v.Kategorie), Q(v.Kundennummer), Q(v.Beginn), v.Kosten.ToString("0.00", De), Q(Intervalle.FirstOrDefault(i => i.Id == v.Intervall).Name ?? v.Intervall),
                ProMonat(v).ToString("0.00", De), s.Ende is { } e ? Text(e) : "", s.KuendigenBis is { } b ? Text(b) : "", s.Ampel)).Append("\r\n");
        }
        return sb.ToString();
    }

    /// <summary>Beispielordner mit neutralen Anbietern.</summary>
    public static VertragsOrdner Beispiel(DateTime heute) => new()
    {
        Vertraege =
        [
            new() { Id = "v1", Name = "Handyvertrag", Anbieter = "Beispiel Mobilfunk GmbH", Anschrift = "Postfach 1000\n12345 Musterstadt", Kategorie = "Handy & Internet", Kundennummer = "KD-123456",
                Beginn = Iso(heute.AddMonths(-23).AddDays(20)), LaufzeitMonate = 24, VerlaengerungMonate = 1, FristWert = 1, FristEinheit = "monate", Kosten = 29.99m, Intervall = "monat" },
            new() { Id = "v2", Name = "Hausratversicherung", Anbieter = "Muster Versicherung AG", Anschrift = "Versicherungsplatz 1\n54321 Beispielhausen", Kategorie = "Versicherung", Kundennummer = "HR-778899",
                Beginn = Iso(new DateTime(heute.Year - 2, 1, 1)), LaufzeitMonate = 12, VerlaengerungMonate = 12, FristWert = 3, FristEinheit = "monate", Kosten = 84m, Intervall = "jahr" },
            new() { Id = "v3", Name = "Streaming-Abo", Anbieter = "Beispiel Stream", Kategorie = "Streaming & Abos", Beginn = Iso(heute.AddMonths(-8)), LaufzeitMonate = 0, FristWert = 0, FristEinheit = "tage",
                ZumMonatsende = true, Kosten = 13.99m, Intervall = "monat" },
            new() { Id = "v4", Name = "Fitnessstudio", Anbieter = "Muster Fitness", Anschrift = "Sportweg 3\n12345 Musterstadt", Kategorie = "Fitness & Verein", Kundennummer = "M-4711",
                Beginn = Iso(heute.AddMonths(-5)), LaufzeitMonate = 12, VerlaengerungMonate = 1, FristWert = 4, FristEinheit = "wochen", Kosten = 39.90m, Intervall = "monat" },
        ],
    };
}
