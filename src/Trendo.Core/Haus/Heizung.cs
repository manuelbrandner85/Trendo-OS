using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Sys.Geraete;
using static Trendo.Core.Haus.HzTabellen;

namespace Trendo.Core.Haus;

/// <summary>T-0823a STUDIO-HEATING-01 „Heizung &amp; Energie“: überschlägige Heizlast, Zähler und Verbrauch, Gradtage, Heizkörper-Check, Maßnahmen und Heizarten.
/// Überschlag, kein Nachweis nach DIN EN 12831. Normtexte stehen nicht im Programm; Auslegungs-Außentemperatur, Preise und Jahresarbeitszahl gibt die Person ein.</summary>
public static class Heizung
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public const double LuftWh = 0.34;
    public const string Hinweis = "Überschlag für die eigene Planung. Vor Kesseltausch, Wärmepumpe oder Förderantrag rechnet ein Fachbetrieb die Heizlast nach Norm. Arbeiten an Gas und Heizung macht der Fachbetrieb.";

    // ---------------- Dokument ----------------

    public static HzBuch Lesen(JsonObject o)
    {
        var b = BizJson.From<HzBuch>(o);
        static BizDatenException Kaputt(string was) => new(was + " Trendo hat nichts überschrieben.");
        if (b.Klasse < 0 || b.Klasse >= Klassen.Length) throw Kaputt("Die Baualtersklasse in der Datei ist ungültig.");
        foreach (var t in b.Raeume.SelectMany(r => r.Bauteile)) if (Grenzen.All(g => g.Id != t.Grenze) || Arten.All(a => a.Id != t.Art)) throw Kaputt($"Bauteil „{t.Name}“ ist ungültig.");
        foreach (var z in b.Zaehler) foreach (var s in z.Staende) if (BizJson.Datum(s.Datum) is null) throw Kaputt($"Zähler „{z.Name}“: Datum „{s.Datum}“ ist ungültig.");
        if (b.Heizarten.Any(h => h.Faktor <= 0 || h.Jahre <= 0)) throw Kaputt("Eine Heizart hat keinen gültigen Wirkungsgrad.");
        return b;
    }
    public static JsonObject Json(HzBuch b) => BizJson.To(b);
    public static JsonObject Neu() => Json(new HzBuch { Titel = "Mein Haus", Heizarten = [new() { Id = "ha-heute", Name = "Heizung heute" }], HeizartId = "ha-heute" });

    public static double? UWert(string art, int klasse) => Arten.FirstOrDefault(a => a.Id == art)?.U[klasse];
    public static double Fx(string grenze) => Grenzen.First(g => g.Id == grenze).Fx;

    public static HzBauteil NeuesBauteil(HzBuch b, string art, double flaeche)
    {
        var a = Arten.FirstOrDefault(x => x.Id == art) ?? throw new ArgumentException("Diese Bauteilart gibt es nicht.");
        return new()
        {
            Id = BizJson.NewId("bt"), Name = a.Name, Art = art, Flaeche = flaeche, Grenze = a.Grenze,
            U = art == "eigen" ? 1 : a.U[b.Klasse] ?? throw new ArgumentException($"{a.Name}: Für Baujahr {Klassen[b.Klasse]} nennt die Tabelle keinen Wert – nimm „Eigener U-Wert“."),
        };
    }

    public static HzRaum NeuerRaum(HzBuch b, string name, double flaeche, double hoehe = 2.5, double innen = 20)
    {
        if (b.Raeume.Count >= 200) throw new InvalidOperationException("Mehr als 200 Räume gehen nicht.");
        var r = new HzRaum { Id = BizJson.NewId("rm"), Name = GeraeteRechte.Einzeilig(name, 60), Flaeche = flaeche, Hoehe = hoehe, Innen = innen };
        b.Raeume.Add(r); return r;
    }

    /// <summary>Baualtersklasse wechseln: U-Werte, die noch dem Tabellenwert entsprechen, ziehen mit; eigene bleiben. Liefert Bauteile ohne neuen Tabellenwert.</summary>
    public static List<string> KlasseSetzen(HzBuch b, int neu)
    {
        if (neu < 0 || neu >= Klassen.Length) throw new ArgumentException("Diese Baualtersklasse gibt es nicht.");
        var offen = new List<string>();
        foreach (var t in b.Raeume.SelectMany(r => r.Bauteile).Where(t => UWert(t.Art, b.Klasse) is { } alt && Math.Abs(alt - t.U) < 1e-9))
            if (UWert(t.Art, neu) is { } u) t.U = u; else offen.Add(t.Name);
        b.Klasse = neu; return offen;
    }

    // ---------------- Heizlast ----------------

    public static HzRaumlast Last(HzBuch b, HzRaum r)
    {
        var dt = Math.Max(0, r.Innen - (b.Aussen ?? throw new InvalidOperationException("Trag zuerst die Auslegungs-Außentemperatur deines Orts ein.")));
        return new(r, r.Bauteile.Sum(t => t.U * t.Flaeche * Fx(t.Grenze)) * dt, LuftWh * r.Luftwechsel * r.Flaeche * r.Hoehe * dt, HeizkoerperLeistung(r.HeizkoerperW, b.Vorlauf, b.Ruecklauf, r.Innen, b.Exponent));
    }
    public static List<HzRaumlast> Lasten(HzBuch b) => b.Aussen is null ? [] : b.Raeume.Select(r => Last(b, r)).ToList();

    /// <summary>Logarithmische Übertemperatur des Heizkörpers.</summary>
    public static double Uebertemperatur(double vorlauf, double ruecklauf, double raum)
    {
        if (ruecklauf <= raum || vorlauf < ruecklauf) return 0;
        return vorlauf - ruecklauf < 1e-6 ? vorlauf - raum : (vorlauf - ruecklauf) / Math.Log((vorlauf - raum) / (ruecklauf - raum));
    }
    public static double HeizkoerperLeistung(double normW, double vorlauf, double ruecklauf, double raum, double n) =>
        normW <= 0 ? 0 : normW * Math.Pow(Uebertemperatur(vorlauf, ruecklauf, raum) / Uebertemperatur(75, 65, 20), n);

    public static double NachDaemmung(double u, double dickeCm, double lambda)
    {
        if (u <= 0 || lambda <= 0 || dickeCm < 0) throw new ArgumentException("U-Wert und λ müssen größer als 0 sein.");
        return 1 / (1 / u + dickeCm / 100 / lambda);
    }

    // ---------------- Zähler ----------------

    /// <summary>Verbrauch je Abschnitt zwischen zwei Ständen (Einheit des Zählers), Zählerwechsel berücksichtigt. Fällt ein Stand ohne Wechsel, ist das ein Fehler und zählt nicht.</summary>
    public static (List<(DateOnly Von, DateOnly Bis, double Menge)> Teile, List<string> Fehler) Abschnitte(HzZaehler z)
    {
        // Ein Stand vom 31.12. ist der Jahresabschluss und zählt wie der 1.1. danach – außer für den 1.1. gibt es einen eigenen Stand.
        var tage = z.Staende.Select(x => BizJson.Datum(x.Datum)!.Value).ToHashSet();
        DateOnly Grenze(DateOnly d) => d is { Month: 12, Day: 31, Year: < 9999 } && !tage.Contains(d.AddDays(1)) ? d.AddDays(1) : d;
        var s = z.Staende.Select(x => (D: Grenze(BizJson.Datum(x.Datum)!.Value), S: x)).OrderBy(x => x.D).ToList();
        var teile = new List<(DateOnly, DateOnly, double)>(); var fehler = new List<string>();
        for (var i = 1; i < s.Count; i++)
        {
            var menge = s[i].S.Stand - (s[i - 1].S.NeuerAnfang ?? s[i - 1].S.Stand);
            if (s[i].D == s[i - 1].D) fehler.Add($"{z.Name}: zwei Stände am {BizJson.TextOf(s[i].S.Datum)}.");
            else if (menge < 0) fehler.Add($"{z.Name}: Der Stand am {BizJson.TextOf(s[i].S.Datum)} ist kleiner als davor. Zählerwechsel eintragen oder Stand berichtigen.");
            else teile.Add((s[i - 1].D, s[i].D, menge));
        }
        return (teile, fehler);
    }

    /// <summary>kWh je Monat eines Jahres und Zahl der erfassten Tage. Zwischen zwei Ständen gleichmäßig je Tag verteilt.</summary>
    public static (double[] Monate, int Tage) Monate(HzZaehler z, int jahr)
    {
        var m = new double[12]; var tage = 0;
        foreach (var (von, bis, menge) in Abschnitte(z).Teile)
        {
            var proTag = menge * z.KwhJeEinheit / (bis.DayNumber - von.DayNumber);
            for (var mo = 1; mo <= 12; mo++)
            {
                var a = new DateOnly(jahr, mo, 1);
                var n = Math.Min(a.AddMonths(1).DayNumber, bis.DayNumber) - Math.Max(a.DayNumber, von.DayNumber);
                if (n > 0) { m[mo - 1] += n * proTag; tage += n; }
            }
        }
        return (m, tage);
    }

    public static bool IstGas(HzZaehler z) => z.Energie.StartsWith("Erdgas", StringComparison.Ordinal);
    /// <summary>Faktor auf 32 kWh je m² nach HeizkostenV § 9 Abs. 2: 1,11 nur bei Brennwert-kWh, 0,30 nur bei einer Wärmepumpe ohne zweite Heizung.</summary>
    static double WarmwasserFaktor(HzZaehler z) => IstGas(z) && z.Brennwert ? 1.11 : z is { Energie: "Strom", Waermepumpe: true } ? 0.30 : 1;

    /// <summary>Zähler, über den das Warmwasser in diesem Jahr läuft: der gewählte, sonst der erste voll erfasste, sonst der erste mit Verbrauch. Ohne Jahr: nach dem letzten Jahr mit Verbrauch.</summary>
    public static HzZaehler? WarmwasserUeber(HzBuch b, int? jahr = null)
    {
        var l = b.Zaehler.Where(z => z.Heizung).ToList(); if (l.Count < 2) return l.FirstOrDefault();
        var j = jahr ?? l.SelectMany(z => Abschnitte(z).Teile).Select(t => t.Bis.AddDays(-1).Year).DefaultIfEmpty(0).Max();
        var mit = j < 1 ? [] : l.Select(z => (Z: z, T: Monate(z, j).Tage)).Where(x => x.T > 0).ToList(); if (mit.Count == 0) return l.FirstOrDefault(z => z.Id == b.WarmwasserZaehler) ?? l[0];
        return mit.OrderByDescending(x => b.WarmwasserZaehler.Length > 0 && x.Z.Id == b.WarmwasserZaehler).ThenByDescending(x => x.T >= (DateTime.IsLeapYear(j) ? 366 : 365)).First().Z;
    }

    /// <summary>Warmwasser in kWh dieses Zählers. Ein Haushalt hat nur ein Warmwasser: Bei mehreren Heizungszählern zählt es bei genau einem.</summary>
    public static double WarmwasserJahr(HzBuch b, HzZaehler z, int? jahr = null) => !b.Warmwasser || !z.Heizung || b.Zaehler.Contains(z) && WarmwasserUeber(b, jahr) != z ? 0 : b.WarmwasserKwh ?? 32 * b.Wohnflaeche * WarmwasserFaktor(z);
    public static double? Mittel(HzBuch b) => b.GradMittel ?? (b.Gradtage.Count > 0 ? b.Gradtage.Average(g => g.Wert) : null);

    public static double Bereinigen(double kwh, double warmwasser, double gradJahr, double gradMittel)
    {
        if (gradJahr <= 0 || gradMittel <= 0) throw new ArgumentException("Gradtage müssen größer als 0 sein.");
        var ww = Math.Min(kwh, Math.Max(0, warmwasser));
        return (kwh - ww) * gradMittel / gradJahr + ww;
    }

    /// <summary>Jahre mit Verbrauch. Bereinigt wird nur ein vollständig erfasstes Jahr eines Heizungszählers mit Gradtagen.</summary>
    public static List<HzJahr> Jahre(HzBuch b, HzZaehler z)
    {
        var teile = Abschnitte(z).Teile; var r = new List<HzJahr>(); if (teile.Count == 0) return r;
        var mittel = Mittel(b);
        for (var j = teile[0].Von.Year; j <= teile[^1].Bis.Year; j++)
        {
            var (mo, tage) = Monate(z, j); if (tage == 0) continue;
            var imJahr = DateTime.IsLeapYear(j) ? 366 : 365; var kwh = mo.Sum(); var g = b.Gradtage.FirstOrDefault(x => x.Jahr == j)?.Wert ?? 0;
            var geht = tage == imJahr && z.Heizung && g > 0 && mittel > 0;
            r.Add(new(j, kwh, tage, imJahr, geht ? Bereinigen(kwh, WarmwasserJahr(b, z, j), g, mittel!.Value) : null, geht ? mittel!.Value / g : null));
        }
        return r;
    }

    public static HzHeizart? Heute(HzBuch b) => b.Heizarten.FirstOrDefault(h => h.Id == b.HeizartId) ?? b.Heizarten.FirstOrDefault();

    /// <summary>Nutzwärme im Jahr: Mittel der bereinigten Jahre je Heizungszähler, summiert, mal Wirkungsgrad der heutigen Heizung. null = noch kein bereinigtes Jahr.</summary>
    public static double? Nutzwaerme(HzBuch b, bool ohneWarmwasser = false)
    {
        var l = b.Zaehler.Where(z => z.Heizung).Select(z => (Z: z, J: Jahre(b, z).Where(x => x.Bereinigt is not null).ToList())).Where(x => x.J.Count > 0)
            .Select(x => x.J.Average(j => Math.Max(0, j.Bereinigt!.Value - (ohneWarmwasser ? WarmwasserJahr(b, x.Z, j.Jahr) : 0)))).ToList();
        return l.Count == 0 ? null : l.Sum() * (Heute(b)?.Faktor ?? 0.9);
    }

    /// <summary>Gegenprobe: Heizlast aus dem bereinigten Verbrauch (Nutzwärme ohne Warmwasser ÷ (0,024 · Gradtage), mal 20 − außen).</summary>
    public static double? LastAusVerbrauch(HzBuch b) => b.Aussen is { } a && Mittel(b) is { } gt && gt > 0 && Nutzwaerme(b, true) is { } q ? q / (0.024 * gt) * (20 - a) : null;

    // ---------------- Vergleich ----------------

    public static HzVergleich Vergleich(HzHeizart h, double nutzwaerme)
    {
        var e = nutzwaerme / h.Faktor; var betrieb = e * h.PreisCt / 100 + h.GrundEuro;
        return new(h, e, betrieb, betrieb + h.InvestEuro / h.Jahre, Energien.FirstOrDefault(x => x.Name == h.Energie)?.Co2 is { } c ? e * c / 1000 : null, h.PreisCt <= 0);
    }

    public static HzWirkung Wirkung(HzBuch b, HzMassnahme m)
    {
        var t = b.Raeume.SelectMany(r => r.Bauteile).Where(x => x.Art == m.Art && x.Flaeche > 0 && Fx(x.Grenze) > 0).ToList();
        if (t.Count == 0) return new(m, 0, 0, 0, 0, null, null, "Dieses Bauteil kommt in keinem Raum vor.");
        double Neu(HzBauteil x) => Math.Min(x.U, m.NeuU > 0 ? m.NeuU : NachDaemmung(x.U, m.DickeCm, m.Lambda));
        double a = t.Sum(x => x.Flaeche), alt = t.Sum(x => x.U * x.Flaeche) / a, neu = t.Sum(x => Neu(x) * x.Flaeche) / a;
        if (Mittel(b) is not { } gt) return new(m, a, alt, neu, 0, null, null, "Für die Ersparnis fehlen die Gradtage.");
        var h = Heute(b); var kwh = 0.024 * gt * t.Sum(x => (x.U - Neu(x)) * x.Flaeche * Fx(x.Grenze)) / (h?.Faktor ?? 0.9);
        double? euro = h is { PreisCt: > 0 } ? kwh * h.PreisCt / 100 : null;
        return new(m, a, alt, neu, kwh, euro, euro > 0 && m.KostenEuro > 0 ? m.KostenEuro / euro : null, euro is null ? "Für Euro fehlt der Preis der Heizung heute." : "");
    }

    // ---------------- Einlesen ----------------

    /// <summary>Zählerstände: Datum;Stand (dazu möglich: Zähler, NeuerAnfang, Energie, KwhJeEinheit, Heizung). Unbekannte Zähler entstehen neu, doppelte Tage werden gemeldet statt überschrieben.</summary>
    public static (int Neu, List<string> Hinweise) StaendeLesen(HzBuch b, string text, string? zaehlerId = null)
    {
        var c = new HausCsv(text);
        int iz = c.Spalte("zähler", "zaehler", "meter", "name"), id = c.Spalte("datum", "date"), ist = c.Spalte("stand", "zählerstand", "zaehlerstand", "value", "reading"), iw = c.Spalte("neueranfang", "neuer anfang"),
            ie = c.Spalte("energie"), ik = c.Spalte("kwhjeeinheit"), ih = c.Spalte("heizung"), ib = c.Spalte("brennwert"), ip = c.Spalte("wärmepumpe", "waermepumpe");
        if (id < 0 || ist < 0) throw new InvalidDataException("Die Tabelle braucht die Spalten „Datum“ und „Stand“ (dazu möglich: Zähler, NeuerAnfang).");
        var n = 0; var hin = new List<string>();
        foreach (var (nr, f) in c.Zeilen)
        {
            try
            {
                var d = BizJson.Datum(HausCsv.Wert(f, id)) ?? throw new ArgumentException($"Datum „{GeraeteRechte.Einzeilig(HausCsv.Wert(f, id), 20)}“ ist ungültig.");
                var stand = HausZahl.Lesen(HausCsv.Wert(f, ist), "Stand", 0, 1e9); double? neu = HausCsv.Wert(f, iw) is { Length: > 0 } w ? HausZahl.Lesen(w, "Neuer Anfang", 0, 1e9) : null;
                var name = GeraeteRechte.Einzeilig(HausCsv.Wert(f, iz), 60);
                var z = name.Length > 0 ? b.Zaehler.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) : b.Zaehler.FirstOrDefault(x => x.Id == zaehlerId) ?? b.Zaehler.FirstOrDefault();
                if (z is null)
                {
                    var en = Energien.FirstOrDefault(e => e.Name.Equals(HausCsv.Wert(f, ie), StringComparison.OrdinalIgnoreCase));
                    if (en is null) hin.Add($"Zähler „{(name.Length > 0 ? name : "Zähler")}“ als {Energien[0].Name} angelegt – bitte prüfen.");
                    en ??= Energien[0];
                    z = new() { Id = BizJson.NewId("zl"), Name = name.Length > 0 ? name : "Zähler", Energie = en.Name, Einheit = en.Einheit, Heizung = HausCsv.Wert(f, ih) != "nein", Brennwert = HausCsv.Wert(f, ib) == "ja", Waermepumpe = HausCsv.Wert(f, ip) != "nein", KwhJeEinheit = HausCsv.Wert(f, ik) is { Length: > 0 } k ? HausZahl.Lesen(k, "kWh je Einheit", 0.01, 1000) : en.Kwh };
                    b.Zaehler.Add(z);
                }
                if (z.Staende.Any(s => BizJson.Datum(s.Datum) == d)) { hin.Add($"Zeile {nr}: {z.Name} hat am {BizJson.Text(d)} schon einen Stand."); continue; }
                z.Staende.Add(new() { Datum = BizJson.Iso(d), Stand = stand, NeuerAnfang = neu }); n++;
            }
            catch (ArgumentException e) { hin.Add($"Zeile {nr}: {e.Message}"); }
        }
        foreach (var z in b.Zaehler) z.Staende = [.. z.Staende.OrderBy(s => BizJson.Datum(s.Datum))];
        return (n, hin);
    }

    public static double Gradtag(double tagesmittel) => tagesmittel < 15 ? 20 - tagesmittel : 0;

    /// <summary>Gradtage aus „Jahr;Gradtage“, „Jahr;Monat;Gradtage“ oder Tagesmitteln („Datum;Tagesmittel“, auch DWD-Spalten MESS_DATUM und TMK). Nur vollständige Jahre werden übernommen.</summary>
    public static (int Jahre, List<string> Hinweise) GradtageLesen(HzBuch b, string text, IDictionary<int, double>? offen = null)
    {
        var c = new HausCsv(text);
        int ij = c.Spalte("jahr", "year"), im = c.Spalte("monat", "month"), ig = c.Spalte("gradtage", "gradtagzahl", "hdd"), id = c.Spalte("datum", "date", "mess_datum"), it = c.Spalte("tagesmittel", "temperatur", "tmk", "temperature");
        var taeglich = id >= 0 && it >= 0;
        if (!taeglich && (ij < 0 || ig < 0)) throw new InvalidDataException("Die Tabelle braucht „Jahr;Gradtage“, „Jahr;Monat;Gradtage“ oder „Datum;Tagesmittel“.");
        var werte = new SortedDictionary<int, Dictionary<int, double>>(); var hin = new List<string>();
        foreach (var (nr, f) in c.Zeilen)
        {
            try
            {
                int jahr, teil; double w;
                if (taeglich)
                {
                    var ds = HausCsv.Wert(f, id);
                    var d = BizJson.Datum(ds) ?? (DateOnly.TryParseExact(ds, "yyyyMMdd", Inv, DateTimeStyles.None, out var x) ? x : throw new ArgumentException($"Datum „{GeraeteRechte.Einzeilig(ds, 20)}“ ist ungültig."));
                    (jahr, teil, w) = (d.Year, d.DayOfYear, Gradtag(HausZahl.Lesen(HausCsv.Wert(f, it), "Tagesmittel", -60, 60)));
                }
                else (jahr, teil, w) = (HausZahl.Ganz(HausCsv.Wert(f, ij), "Jahr", 1900, 2200), im >= 0 ? HausZahl.Ganz(HausCsv.Wert(f, im), "Monat", 1, 12) : 1, HausZahl.Lesen(HausCsv.Wert(f, ig), "Gradtage", 0, 12000));
                if (!werte.TryGetValue(jahr, out var t)) werte[jahr] = t = [];
                if (!t.TryAdd(teil, w)) hin.Add($"Zeile {nr}: Zeitraum doppelt, der erste Wert gilt.");
            }
            catch (ArgumentException e) { hin.Add($"Zeile {nr}: {e.Message}"); }
        }
        var n = 0;
        foreach (var (jahr, t) in werte)
        {
            var soll = taeglich ? DateTime.IsLeapYear(jahr) ? 366 : 365 : im >= 0 ? 12 : 1; var summe = Math.Round(t.Values.Sum(), 1);
            if (t.Count != soll || summe <= 0) { hin.Add($"{jahr}: {t.Count} von {soll} Werten – nicht übernommen."); continue; }
            if (b.Gradtage.FirstOrDefault(g => g.Jahr == jahr) is { } da)
            { // vorhandene Jahre nie still ersetzen
                if (Math.Abs(da.Wert - summe) < 0.05) hin.Add($"{jahr} steht schon mit demselben Wert da.");
                else if (offen is null) hin.Add($"{jahr} steht schon mit {HausZahl.Text(da.Wert)} da – nicht ersetzt.");
                else offen[jahr] = summe;
                continue;
            }
            b.Gradtage.Add(new() { Jahr = jahr, Wert = summe }); n++;
        }
        b.Gradtage = [.. b.Gradtage.OrderBy(g => g.Jahr)];
        return (n, hin);
    }

    // ---------------- Ausgabe ----------------

    public static string StaendeCsv(HzBuch b)
    {
        var sb = new StringBuilder("Zähler;Energie;KwhJeEinheit;Heizung;Datum;Stand;NeuerAnfang;Brennwert;Wärmepumpe\r\n");
        foreach (var z in b.Zaehler) foreach (var s in z.Staende)
            sb.Append($"{ExportZelle.Csv(z.Name)};{ExportZelle.Csv(z.Energie)};{HausZahl.Feld(z.KwhJeEinheit)};{(z.Heizung ? "ja" : "nein")};{ExportZelle.Csv(s.Datum)};{HausZahl.Feld(s.Stand)};{(s.NeuerAnfang is { } n ? HausZahl.Feld(n) : "")};{(z.Brennwert ? "ja" : "nein")};{(z.Waermepumpe ? "ja" : "nein")}\r\n");
        return sb.ToString();
    }

    public static string RaeumeCsv(HzBuch b)
    {
        var sb = new StringBuilder("Raum;Fläche m²;Innen °C;Bauteile W;Lüftung W;Heizlast W;W je m²;Heizkörper W\r\n");
        foreach (var l in Lasten(b))
            sb.Append($"{ExportZelle.Csv(l.Raum.Name)};{HausZahl.Feld(l.Raum.Flaeche)};{HausZahl.Feld(l.Raum.Innen)};{HausZahl.Feld(l.Transmission, 0)};{HausZahl.Feld(l.Lueftung, 0)};{HausZahl.Feld(l.Summe, 0)};{(l.Raum.Flaeche > 0 ? HausZahl.Feld(l.Summe / l.Raum.Flaeche, 0) : "")};{HausZahl.Feld(l.Heizkoerper, 0)}\r\n");
        return sb.ToString();
    }

    public static string Pdf(HzBuch b, string datei)
    {
        using var p = new BizPdf("Heizung & Energie", "") /* T-0826a: Trendo ist nicht der Autor */ { Footer = "Überschlag, kein Nachweis nach DIN EN 12831" };
        static string Z(double v, int s = 0) => HausZahl.Text(v, s);
        p.Write(b.Titel.Length > 0 ? b.Titel : "Heizung & Energie", 18, true); p.Y += 2;
        p.Write($"Baujahr {Klassen[b.Klasse]} · außen {(b.Aussen is { } a ? Z(a, 1) + " °C" : "nicht eingetragen")} · Wohnfläche {Z(b.Wohnflaeche, 1)} m²", 10, c: BizPdf.Grey); p.Y += 4;
        var l = Lasten(b);
        if (l.Count > 0)
        {
            p.Write($"Heizlast gesamt: {Z(l.Sum(x => x.Summe) / 1000, 1)} kW", 13, true); p.Y += 1;
            p.Table(["Raum", "m²", "innen °C", "Bauteile W", "Lüftung W", "Summe W", "Heizkörper W"], [43, 15, 20, 22, 22, 22, 26], "lrrrrrr",
                l.Select(x => new[] { x.Raum.Name, Z(x.Raum.Flaeche, 1), Z(x.Raum.Innen, 1), Z(x.Transmission), Z(x.Lueftung), Z(x.Summe), x.Heizkoerper > 0 ? Z(x.Heizkoerper) : "–" }));
            if (LastAusVerbrauch(b) is { } g) { p.Y += 2; p.Write($"Gegenprobe aus dem Verbrauch: {Z(g / 1000, 1)} kW", 10); }
            p.Y += 5;
        }
        foreach (var z in b.Zaehler)
        {
            var j = Jahre(b, z); if (j.Count == 0) continue;
            p.Need(25); p.Write($"Verbrauch: {z.Name} ({z.Energie})", 13, true); p.Y += 1;
            p.Table(["Jahr", "erfasste Tage", "kWh", "Faktor", "bereinigt kWh"], [25, 35, 35, 30, 40], "lrrrr", j.Select(x => new[] { x.Jahr.ToString(Inv), $"{x.Tage} von {x.TageImJahr}", Z(x.Kwh), x.Faktor is { } f ? Z(f, 2) : "–", x.Bereinigt is { } w ? Z(w) : "–" }));
            p.Y += 5;
        }
        if (Nutzwaerme(b) is { } q && b.Heizarten.Count > 0)
        {
            p.Need(25); p.Write($"Heizarten bei {Z(q)} kWh Wärme im Jahr", 13, true); p.Y += 1;
            p.Table(["Heizart", "Energie kWh", "Betrieb €", "mit Anschaffung €", "CO2 kg"], [55, 28, 28, 34, 25], "lrrrr",
                b.Heizarten.Select(h => Vergleich(h, q)).Select(v => new[] { v.Art.Name, Z(v.Energie), v.PreisFehlt ? "Preis fehlt" : Z(v.Betrieb), v.PreisFehlt ? "–" : Z(v.Gesamt), v.Co2Kg is { } c ? Z(c) : "–" }));
            p.Y += 5;
        }
        if (b.Massnahmen.Count > 0)
        {
            p.Need(25); p.Write("Maßnahmen", 13, true); p.Y += 1;
            p.Table(["Maßnahme", "m²", "U alt", "U neu", "kWh/Jahr", "€/Jahr", "Jahre"], [58, 17, 17, 17, 22, 20, 19], "lrrrrrr",
                b.Massnahmen.Select(m => Wirkung(b, m)).Select(w => new[] { w.Massnahme.Name, Z(w.Flaeche, 1), Z(w.UAlt, 2), Z(w.UNeu, 2), Z(w.SparKwh), w.SparEuro is { } e ? Z(e) : "–", w.Jahre is { } y ? Z(y, 1) : "–" }));
            p.Y += 5;
        }
        p.Need(30); p.Write("Rechenwege und Quellen", 13, true); p.Y += 1;
        foreach (var s in Quellen) p.Write($"{s.Was}: {s.Wert}. {s.Quelle} ({s.Stand}).", 8, c: BizPdf.Grey);
        p.Y += 2; p.Write(Hinweis, 9);
        File.WriteAllBytes(datei, p.ToBytes());
        return datei;
    }

    // ---------------- KI ----------------

    /// <summary>Die KI sieht Baujahr, Temperaturen und Raummaße – keine Namen, Zählerstände oder Preise.</summary>
    public static HzBuch KiSicht(HzBuch b) => new()
    {
        Klasse = b.Klasse, Aussen = b.Aussen,
        Raeume = b.Raeume.Select((r, i) => new HzRaum { Id = "raum-" + (i + 1), Name = "Raum " + (i + 1), Innen = r.Innen, Flaeche = r.Flaeche, Hoehe = r.Hoehe, Luftwechsel = r.Luftwechsel,
            Bauteile = r.Bauteile.Select((t, k) => new HzBauteil { Id = "teil-" + (k + 1), Name = Arten.First(a => a.Id == t.Art).Name, Art = t.Art, Flaeche = t.Flaeche, U = t.U, Grenze = t.Grenze }).ToList() }).ToList(),
    };

    /// <summary>KI-Fachaktion „raum.anlegen“: ein Raum mit Außenwand und Fenster, U-Werte aus der Tabelle zum Baujahr.</summary>
    public static HzRaum KiRaum(HzBuch b, IReadOnlyDictionary<string, string> a)
    {
        string T(string k) => (a.GetValueOrDefault(k) ?? "").Trim();
        double W(string k, string was, double min, double max, double sonst) => T(k).Length == 0 ? sonst : HausZahl.Lesen(System.Text.RegularExpressions.Regex.Replace(T(k), @"\s*(m²|m2|qm|m|°C|Grad)$", ""), was, min, max);
        if (T("name").Length == 0) throw new ArgumentException("Der Raumname fehlt.");
        if (T("flaeche").Length == 0) throw new ArgumentException("Die Raumfläche fehlt.");
        double f = W("flaeche", "Fläche", 1, 1000, 0), wand = W("wand", "Außenwand", 0, 1000, 0), fen = W("fenster", "Fenster", 0, 1000, 0), h = W("hoehe", "Höhe", 1.5, 10, 2.5), innen = W("innen", "Innentemperatur", 5, 30, 20);
        var r = NeuerRaum(b, T("name"), f, h, innen);
        if (wand > 0) r.Bauteile.Add(NeuesBauteil(b, "wand-massiv", wand));
        if (fen > 0) r.Bauteile.Add(NeuesBauteil(b, "fenster-kunststoff", fen));
        return r;
    }

    public static string? KiPruefen(HzBuch a, HzBuch b)
    {
        if (b.Raeume.Count != a.Raeume.Count && b.Raeume.Count != a.Raeume.Count + 1) return "Die KI darf je Auftrag genau einen Raum anlegen.";
        if (b.Raeume.Count > a.Raeume.Count) b.Raeume.RemoveAt(b.Raeume.Count - 1);
        return Json(a).ToJsonString() == Json(b).ToJsonString() ? null : "Die KI darf hier nur einen neuen Raum anlegen – Zähler, Preise und vorhandene Räume bleiben.";
    }

    // ---------------- Beispiel ----------------

    /// <summary>Erfundenes Reihenhaus von 1975. Preise und Gradtage sind Beispielzahlen.</summary>
    public static JsonObject Beispiel()
    {
        var b = new HzBuch { Titel = "Beispiel: Reihenhaus 1975", Klasse = 4, Aussen = -10, Wohnflaeche = 100 };
        void R(string n, double f, double t, double hk, params (string Art, double M)[] teile) { var r = NeuerRaum(b, n, f, 2.5, t); r.HeizkoerperW = hk; foreach (var (a, m) in teile) r.Bauteile.Add(NeuesBauteil(b, a, m)); }
        R("Wohnzimmer", 32, 21, 4600, ("wand-massiv", 16), ("fenster-kunststoff", 7), ("keller-beton", 32));
        R("Küche", 12, 20, 1500, ("wand-massiv", 7), ("fenster-kunststoff", 1.8), ("keller-beton", 12));
        R("Flur", 14, 18, 1400, ("wand-massiv", 5), ("tuer-holz", 2.1), ("keller-beton", 14));
        R("Schlafzimmer", 18, 18, 1800, ("wand-massiv", 10), ("fenster-kunststoff", 2.4), ("decke-holz", 18));
        R("Kinderzimmer", 16, 20, 1800, ("wand-massiv", 9), ("fenster-kunststoff", 2.4), ("decke-holz", 16));
        R("Bad", 8, 24, 1000, ("wand-massiv", 5), ("fenster-kunststoff", 1), ("decke-holz", 8));
        static HzStand S(string d, double s, double? neu = null) => new() { Datum = d, Stand = s, NeuerAnfang = neu };
        b.Zaehler.Add(new() { Id = "zl-gas", Name = "Gaszähler", Staende = [S("2023-01-01", 41200), S("2023-04-01", 42010), S("2023-10-01", 42330), S("2024-01-01", 43000), S("2024-04-01", 43760), S("2024-07-01", 43930, 0), S("2024-10-01", 110), S("2025-01-01", 800), S("2025-04-01", 1640), S("2025-10-01", 1960), S("2026-01-01", 2650)] });
        b.Zaehler.Add(new() { Id = "zl-strom", Name = "Stromzähler", Energie = "Strom", Einheit = "kWh", KwhJeEinheit = 1, Heizung = false, Staende = [S("2024-01-01", 18400), S("2025-01-01", 21850), S("2026-01-01", 25210)] });
        b.Gradtage = [new() { Jahr = 2023, Wert = 3180 }, new() { Jahr = 2024, Wert = 3010 }, new() { Jahr = 2025, Wert = 3390 }]; b.GradMittel = 3500;
        b.Heizarten = [new() { Id = "ha-gas", Name = "Gasheizung heute", PreisCt = 11, GrundEuro = 320 }, new() { Id = "ha-wp", Name = "Wärmepumpe", Energie = "Strom", Faktor = 3.3, PreisCt = 27, GrundEuro = 150, InvestEuro = 18000 },
            new() { Id = "ha-pellet", Name = "Pelletkessel", Energie = "Holzpellets", Faktor = 0.85, PreisCt = 7, GrundEuro = 350, InvestEuro = 22000 }];
        b.HeizartId = "ha-gas";
        b.Massnahmen = [new() { Id = "ms-wand", Name = "Außenwand dämmen", Art = "wand-massiv", KostenEuro = 12000 }, new() { Id = "ms-decke", Name = "Oberste Decke dämmen", Art = "decke-holz", DickeCm = 20, KostenEuro = 2500 },
            new() { Id = "ms-fenster", Name = "Fenster tauschen", Art = "fenster-kunststoff", NeuU = 0.95, KostenEuro = 11000 }];
        return Json(b);
    }
}
