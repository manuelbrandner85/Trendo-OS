using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Office;

namespace Trendo.Core.Business;

// ===================== STUDIO-PRICING-01 „Preise kalkulieren“ (T-0820a, Etappe 0.9.138 Business & Geld) =====================
// Clean-Room nach der Arbeitsweise von STREIT V.1 (Hauptvorbild: Zuschlagskalkulation im Handwerk, Stundensatz), Addison „Betriebswirtschaft im Handwerk“
// und MONEYTOU (Deckungsbeitrag) – nur Vorbild, kein Code, keine Texte. Schema der Zuschlagskalkulation nach üblicher BWL-Lehre:
// Material + MGK + Lohn + FGK = Herstellkosten; + VwGK + VtGK = Selbstkosten; + Wagnis + Gewinn = Barverkaufspreis; + Skonto (im Hundert) = Zielverkaufspreis;
// + Rabatt (im Hundert) = Listenpreis netto; + USt = brutto. Rückwärts (Differenz) vom Marktpreis. Keine Steuer- oder Unternehmensberatung.

/// <summary>Eine Kalkulationsvariante. Alle Prozentwerte in Prozent, Beträge netto in Euro je Stück (bzw. Auftrag).</summary>
public sealed class KalkVariante
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Material { get; set; }
    public decimal MaterialGk { get; set; } = 10;
    public decimal Stunden { get; set; }
    public decimal Stundenlohn { get; set; } = 25;
    public decimal FertigungsGk { get; set; } = 120;
    public decimal VerwaltungsGk { get; set; } = 10;
    public decimal VertriebsGk { get; set; } = 5;
    public decimal Wagnis { get; set; } = 2;
    public decimal Gewinn { get; set; } = 10;
    public decimal Skonto { get; set; } = 2;
    public decimal Rabatt { get; set; }
    public decimal Ust { get; set; } = 19;
    /// <summary>Für Deckungsbeitrag und Break-even: Fixkosten je Zeitraum und geplante Menge.</summary>
    public decimal Fixkosten { get; set; }
    public decimal Menge { get; set; } = 100;
    /// <summary>Marktpreis (netto Listenpreis) für die Rückwärtsrechnung; 0 = keiner.</summary>
    public decimal Marktpreis { get; set; }
    /// <summary>Staffel: ab Menge → Nachlass in Prozent auf den Listenpreis.</summary>
    public List<KalkStaffel> Staffel { get; set; } = [];
    public string Notiz { get; set; } = "";
}

public sealed class KalkStaffel { public decimal AbMenge { get; set; } public decimal Nachlass { get; set; } }

public sealed class KalkBuch
{
    public List<KalkVariante> Varianten { get; set; } = [];
    public string Aktiv { get; set; } = "";
    /// <summary>Mindest-Deckungsbeitrag in Prozent vom Nettopreis (Ampel).</summary>
    public decimal MindestMarge { get; set; } = 25;
}

/// <summary>Eine Zeile des Kalkulationsschemas: Name, Prozent (null = Summe/Eingabe), Betrag, Zwischensumme ja/nein.</summary>
public sealed record KalkZeile(string Name, decimal? Prozent, decimal Betrag, bool Summe);
public sealed record KalkErgebnis(IReadOnlyList<KalkZeile> Zeilen, decimal Selbstkosten, decimal Barverkauf, decimal ListeNetto, decimal Brutto, decimal Variabel)
{
    /// <summary>Deckungsbeitrag je Stück: Nettoerlös (nach Rabatt und Skonto) minus variable Kosten.</summary>
    public decimal Db => Barverkauf - Variabel;
}
public sealed record RueckwaertsErgebnis(IReadOnlyList<KalkZeile> Zeilen, decimal Gewinn, decimal GewinnProzent, bool Lohnt);
public sealed record BreakEven(decimal? Menge, decimal? Umsatz, decimal DbJeStueck, decimal DbQuote);

public static class Kalkulation
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public const int MaxVarianten = 20;
    public const string Hinweis = "Kalkulationsschema nach üblicher Zuschlagskalkulation. Zuschlagssätze aus deinem Betriebsabrechnungsbogen bzw. den Vorjahreszahlen nehmen. Keine Unternehmens- oder Steuerberatung.";

    static decimal R(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    public static JsonObject Neu() { var b = new KalkBuch(); var v = Standard("Variante A"); b.Varianten.Add(v); b.Aktiv = v.Id; return BizJson.To(b); }
    public static KalkBuch Lesen(JsonObject d) => BizJson.From<KalkBuch>(d);
    public static JsonObject Json(KalkBuch b) => BizJson.To(b);
    public static KalkVariante Standard(string name) => new() { Id = BizJson.NewId("v"), Name = name };
    public static KalkVariante? Aktive(KalkBuch b) => b.Varianten.FirstOrDefault(v => v.Id == b.Aktiv) ?? b.Varianten.FirstOrDefault();

    /// <summary>Plausibilität: keine negativen Werte, Prozente in sinnvollen Grenzen, Skonto + Rabatt unter 100 %.</summary>
    public static string? Problem(KalkVariante v)
    {
        if (new[] { v.Material, v.Stunden, v.Stundenlohn, v.Fixkosten, v.Menge, v.Marktpreis }.Any(x => x < 0)) return "Beträge und Mengen dürfen nicht negativ sein.";
        if (new[] { v.MaterialGk, v.FertigungsGk, v.VerwaltungsGk, v.VertriebsGk, v.Wagnis, v.Gewinn }.Any(x => x is < 0 or > 1000)) return "Zuschläge bitte zwischen 0 und 1000 %.";
        if (v.Skonto is < 0 or >= 50 || v.Rabatt is < 0 or >= 90) return "Skonto bitte unter 50 %, Rabatt unter 90 %.";
        if (v.Ust is < 0 or > 100) return "Umsatzsteuer bitte zwischen 0 und 100 %.";
        return null;
    }

    /// <summary>Vorwärtskalkulation (Zuschlagskalkulation). Skonto und Rabatt „im Hundert“ (vom Zielverkaufs- bzw. Listenpreis gerechnet).</summary>
    public static KalkErgebnis Vorwaerts(KalkVariante v)
    {
        if (Problem(v) is { } p) throw new ArgumentException(p);
        var z = new List<KalkZeile>();
        var mek = R(v.Material); var mgk = R(mek * v.MaterialGk / 100); var mk = mek + mgk;
        var lohn = R(v.Stunden * v.Stundenlohn); var fgk = R(lohn * v.FertigungsGk / 100); var fk = lohn + fgk;
        var hk = mk + fk; var vw = R(hk * v.VerwaltungsGk / 100); var vt = R(hk * v.VertriebsGk / 100); var sk = hk + vw + vt;
        var wag = R(sk * v.Wagnis / 100); var gew = R(sk * v.Gewinn / 100); var bvp = sk + wag + gew;
        var zvp = v.Skonto > 0 ? R(bvp / (1 - v.Skonto / 100)) : bvp; var sko = zvp - bvp;
        var lvp = v.Rabatt > 0 ? R(zvp / (1 - v.Rabatt / 100)) : zvp; var rab = lvp - zvp;
        var ust = R(lvp * v.Ust / 100); var brutto = lvp + ust;
        z.Add(new("Materialeinzelkosten", null, mek, false)); z.Add(new("+ Materialgemeinkosten", v.MaterialGk, mgk, false)); z.Add(new("= Materialkosten", null, mk, true));
        z.Add(new($"Fertigungslohn ({BizJson.Num(v.Stunden)} Std. × {BizJson.Euro(v.Stundenlohn)})", null, lohn, false)); z.Add(new("+ Fertigungsgemeinkosten", v.FertigungsGk, fgk, false)); z.Add(new("= Fertigungskosten", null, fk, true));
        z.Add(new("= Herstellkosten", null, hk, true)); z.Add(new("+ Verwaltungsgemeinkosten", v.VerwaltungsGk, vw, false)); z.Add(new("+ Vertriebsgemeinkosten", v.VertriebsGk, vt, false)); z.Add(new("= Selbstkosten", null, sk, true));
        z.Add(new("+ Wagnis", v.Wagnis, wag, false)); z.Add(new("+ Gewinn", v.Gewinn, gew, false)); z.Add(new("= Barverkaufspreis", null, bvp, true));
        z.Add(new("+ Kundenskonto (im Hundert)", v.Skonto, sko, false)); z.Add(new("= Zielverkaufspreis", null, zvp, true));
        z.Add(new("+ Kundenrabatt (im Hundert)", v.Rabatt, rab, false)); z.Add(new("= Listenpreis netto", null, lvp, true));
        z.Add(new("+ Umsatzsteuer", v.Ust, ust, false)); z.Add(new("= Listenpreis brutto", null, brutto, true));
        // variable Kosten: Material und Lohn (Einzelkosten) – Gemeinkosten gelten als fix (Teilkostenrechnung)
        return new(z, sk, bvp, lvp, brutto, mek + lohn);
    }

    /// <summary>Rückwärtsrechnung (Differenzkalkulation): vom Marktpreis (Listenpreis netto) über Rabatt und Skonto zum Barverkaufspreis; Gewinn = Barverkaufspreis − Selbstkosten.</summary>
    public static RueckwaertsErgebnis Rueckwaerts(KalkVariante v, decimal marktpreisNetto)
    {
        if (marktpreisNetto <= 0) throw new ArgumentException("Bitte einen Marktpreis (netto) größer als 0 eintragen.");
        var vor = Vorwaerts(v);
        var rab = R(marktpreisNetto * v.Rabatt / 100); var zvp = marktpreisNetto - rab;
        var sko = R(zvp * v.Skonto / 100); var bvp = zvp - sko;
        var gew = bvp - vor.Selbstkosten; var proz = vor.Selbstkosten > 0 ? R(gew / vor.Selbstkosten * 100) : 0;
        var z = new List<KalkZeile>
        {
            new("Marktpreis (Listenpreis netto)", null, marktpreisNetto, true), new("− Kundenrabatt", v.Rabatt, rab, false), new("= Zielverkaufspreis", null, zvp, true),
            new("− Kundenskonto", v.Skonto, sko, false), new("= Barverkaufspreis", null, bvp, true), new("− Selbstkosten (aus der Vorwärtsrechnung)", null, vor.Selbstkosten, false),
            new(gew >= 0 ? "= Gewinn (inkl. Wagnis)" : "= Verlust", proz, gew, true),
        };
        return new(z, gew, proz, gew >= 0);
    }

    /// <summary>Staffelpreise: je Staffel Stückpreis netto und brutto (Nachlass auf den Listenpreis) und der Deckungsbeitrag je Stück.</summary>
    public static List<(decimal AbMenge, decimal Nachlass, decimal Netto, decimal Brutto, decimal Db)> Staffelpreise(KalkVariante v)
    {
        var e = Vorwaerts(v);
        var list = new List<(decimal, decimal, decimal, decimal, decimal)> { (1, 0, e.ListeNetto, e.Brutto, e.Db) };
        foreach (var s in v.Staffel.Where(s => s.AbMenge > 1).OrderBy(s => s.AbMenge))
        {
            var netto = R(e.ListeNetto * (1 - s.Nachlass / 100)); var erloes = R(netto * (1 - v.Rabatt / 100) * (1 - v.Skonto / 100));
            list.Add((s.AbMenge, s.Nachlass, netto, R(netto * (1 + v.Ust / 100)), erloes - e.Variabel));
        }
        return list;
    }

    /// <summary>Break-even: Fixkosten ÷ Deckungsbeitrag je Stück (aufgerundet). Ohne positiven Deckungsbeitrag gibt es keinen.</summary>
    public static BreakEven Gewinnschwelle(KalkVariante v)
    {
        var e = Vorwaerts(v);
        var quote = e.Barverkauf > 0 ? R(e.Db / e.Barverkauf * 100) : 0;
        if (e.Db <= 0) return new(null, null, e.Db, quote);
        var m = Math.Ceiling(v.Fixkosten / e.Db);
        return new(m, R(m * e.Barverkauf), e.Db, quote);
    }

    /// <summary>Punkte für das Diagramm: Menge → (Erlös, Gesamtkosten) von 0 bis über die Gewinnschwelle bzw. die geplante Menge.</summary>
    public static List<(decimal Menge, decimal Erloes, decimal Kosten)> Kurve(KalkVariante v, int punkte = 21)
    {
        var e = Vorwaerts(v); var be = Gewinnschwelle(v);
        var max = Math.Max(Math.Max(v.Menge, be.Menge is { } m ? m * 1.6m : 0), 10);
        return [.. Enumerable.Range(0, punkte).Select(i => { var q = Math.Round(max * i / (punkte - 1)); return (q, R(q * e.Barverkauf), R(v.Fixkosten + q * e.Variabel)); })];
    }

    /// <summary>Vergleich aller Varianten: Name, Selbstkosten, Listenpreis netto und brutto, DB je Stück, DB-Quote, Gewinnschwelle.</summary>
    public static List<string[]> Vergleich(KalkBuch b) =>
        [.. b.Varianten.Select(v =>
        {
            try { var e = Vorwaerts(v); var be = Gewinnschwelle(v); return new[] { v.Name, BizJson.Euro(e.Selbstkosten), BizJson.Euro(e.ListeNetto), BizJson.Euro(e.Brutto), BizJson.Euro(e.Db), BizJson.Num(be.DbQuote, "0.0") + " %", be.Menge is { } m ? BizJson.Num(m, "0") + " Stück" : "keine" }; }
            catch (ArgumentException ex) { return new[] { v.Name, ex.Message, "", "", "", "", "" }; }
        })];
    public static readonly string[] VergleichKopf = ["Variante", "Selbstkosten", "Netto", "Brutto", "DB je Stück", "DB-Quote", "Gewinnschwelle"];

    public static string Csv(KalkBuch b)
    {
        var sb = new StringBuilder();
        foreach (var v in b.Varianten)
        {
            sb.Append(ExportZelle.Csv(v.Name)).Append("\r\nPosten;Prozent;Betrag\r\n");
            try { foreach (var z in Vorwaerts(v).Zeilen) sb.Append($"{ExportZelle.Csv(z.Name)};{(z.Prozent is { } p ? p.ToString("0.##", De) : "")};{z.Betrag.ToString("0.00", De)}\r\n"); }
            catch (ArgumentException e) { sb.Append(ExportZelle.Csv(e.Message)).Append("\r\n"); }
            sb.Append("\r\n");
        }
        sb.Append(string.Join(";", VergleichKopf.Select(ExportZelle.Csv))).Append("\r\n");
        foreach (var r in Vergleich(b)) sb.Append(string.Join(";", r.Select(ExportZelle.Csv))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>XLSX über den vorhandenen Tabellen-Kern: je Variante ein Blatt mit dem Schema als FORMELN (Zuschläge änderbar, Calc/Excel rechnen nach), dazu „Vergleich“.</summary>
    public static void Xlsx(KalkBuch b, string path)
    {
        var doc = new SheetDoc(); doc.Sheets.Clear();
        // T() schreibt IMMER Text: Beschriftungen wie „= Materialkosten“ (sonst zeigte Calc #NAME? bzw. Fehler:509) und Freitexte wie der
        // Variantenname (auch von der KI) werden nie zur Formel (Sicherheitsprüfung T-0820a). Formeln schreibt nur F() bzw. Trendo selbst.
        void T(Sheet s, int r, int c, string t, bool bold = false) { var x = s.GetOrAdd(r, c); x.Raw = ExportZelle.Blatt(t); x.Bold = bold; }
        void N(Sheet s, int r, int c, decimal v, NumFmt fmt) { var x = s.GetOrAdd(r, c); x.Raw = v.ToString("0.####", De); x.Format = fmt; }
        void F(Sheet s, int r, int c, string f, bool bold = false) { var x = s.GetOrAdd(r, c); x.Raw = f; x.Format = NumFmt.Euro; x.Bold = bold; }
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var v in b.Varianten)
        {
            var name = new string((v.Name.Length > 0 ? v.Name : "Variante").Where(ch => !"[]:*?/\\".Contains(ch)).ToArray()); if (name.Length > 28) name = name[..28];
            for (var n = 2; !used.Add(name); n++) name = name[..Math.Min(name.Length, 25)] + " " + n;
            var s = new Sheet(name); doc.Sheets.Add(s);
            T(s, 0, 0, "Kalkulation " + v.Name, true); T(s, 1, 0, "Eingaben in Spalte B ändern – Calc/Excel rechnen das Schema neu.");
            T(s, 3, 0, "Posten", true); T(s, 3, 1, "Prozent / Menge", true); T(s, 3, 2, "Betrag", true);
            // Zeilen (1-basiert in Formeln): 5 Material … 25 brutto
            T(s, 4, 0, "Materialeinzelkosten"); N(s, 4, 2, v.Material, NumFmt.Euro);
            T(s, 5, 0, "+ Materialgemeinkosten"); N(s, 5, 1, v.MaterialGk, NumFmt.Zahl); F(s, 5, 2, "=RUNDEN(C5*B6/100;2)");
            T(s, 6, 0, "= Materialkosten", true); F(s, 6, 2, "=C5+C6", true);
            T(s, 7, 0, "Stunden"); N(s, 7, 1, v.Stunden, NumFmt.Zahl);
            T(s, 8, 0, "Stundenlohn"); N(s, 8, 2, v.Stundenlohn, NumFmt.Euro);
            T(s, 9, 0, "Fertigungslohn"); F(s, 9, 2, "=RUNDEN(B8*C9;2)");
            T(s, 10, 0, "+ Fertigungsgemeinkosten"); N(s, 10, 1, v.FertigungsGk, NumFmt.Zahl); F(s, 10, 2, "=RUNDEN(C10*B11/100;2)");
            T(s, 11, 0, "= Herstellkosten", true); F(s, 11, 2, "=C7+C10+C11", true);
            T(s, 12, 0, "+ Verwaltungsgemeinkosten"); N(s, 12, 1, v.VerwaltungsGk, NumFmt.Zahl); F(s, 12, 2, "=RUNDEN(C12*B13/100;2)");
            T(s, 13, 0, "+ Vertriebsgemeinkosten"); N(s, 13, 1, v.VertriebsGk, NumFmt.Zahl); F(s, 13, 2, "=RUNDEN(C12*B14/100;2)");
            T(s, 14, 0, "= Selbstkosten", true); F(s, 14, 2, "=C12+C13+C14", true);
            T(s, 15, 0, "+ Wagnis"); N(s, 15, 1, v.Wagnis, NumFmt.Zahl); F(s, 15, 2, "=RUNDEN(C15*B16/100;2)");
            T(s, 16, 0, "+ Gewinn"); N(s, 16, 1, v.Gewinn, NumFmt.Zahl); F(s, 16, 2, "=RUNDEN(C15*B17/100;2)");
            T(s, 17, 0, "= Barverkaufspreis", true); F(s, 17, 2, "=C15+C16+C17", true);
            T(s, 18, 0, "Kundenskonto (im Hundert)"); N(s, 18, 1, v.Skonto, NumFmt.Zahl); F(s, 18, 2, "=RUNDEN(C18/(1-B19/100)-C18;2)");
            T(s, 19, 0, "= Zielverkaufspreis", true); F(s, 19, 2, "=C18+C19", true);
            T(s, 20, 0, "Kundenrabatt (im Hundert)"); N(s, 20, 1, v.Rabatt, NumFmt.Zahl); F(s, 20, 2, "=RUNDEN(C20/(1-B21/100)-C20;2)");
            T(s, 21, 0, "= Listenpreis netto", true); F(s, 21, 2, "=C20+C21", true);
            T(s, 22, 0, "+ Umsatzsteuer"); N(s, 22, 1, v.Ust, NumFmt.Zahl); F(s, 22, 2, "=RUNDEN(C22*B23/100;2)");
            T(s, 23, 0, "= Listenpreis brutto", true); F(s, 23, 2, "=C22+C23", true);
            T(s, 25, 0, "Fixkosten"); N(s, 25, 2, v.Fixkosten, NumFmt.Euro);
            T(s, 26, 0, "Deckungsbeitrag je Stück (Barverkauf − Material − Lohn)"); F(s, 26, 2, "=C18-C5-C10");
            T(s, 27, 0, "Gewinnschwelle (Stück)"); var be = s.GetOrAdd(27, 2); be.Raw = "=WENN(C27>0;AUFRUNDEN(C26/C27;0);\"keine\")";
            s.ColWidths[0] = 48; s.ColWidths[1] = 16; s.ColWidths[2] = 16;
        }
        var cmp = new Sheet("Vergleich"); doc.Sheets.Add(cmp);
        for (var i = 0; i < VergleichKopf.Length; i++) T(cmp, 0, i, VergleichKopf[i], true);
        var rows = Vergleich(b);
        for (var r = 0; r < rows.Count; r++) for (var c = 0; c < rows[r].Length; c++) T(cmp, r + 1, c, rows[r][c]);
        cmp.ColWidths[0] = 24; for (var c = 1; c < VergleichKopf.Length; c++) cmp.ColWidths[c] = 15;
        SheetFiles.Save(doc, path);
    }

    /// <summary>PDF: je Variante das Schema, Rückwärtsrechnung (falls Marktpreis), Staffel, Deckungsbeitrag/Break-even mit Diagramm; am Ende der Vergleich.</summary>
    public static int Pdf(KalkBuch b, string path)
    {
        using var pdf = new BizPdf("Preiskalkulation", "") /* T-0826a: Trendo ist nicht der Autor */;
        pdf.Footer = Hinweis;
        pdf.Write("Preiskalkulation", 16, true); pdf.Y += 3;
        foreach (var v in b.Varianten)
        {
            KalkErgebnis e; try { e = Vorwaerts(v); } catch (ArgumentException ex) { pdf.Write($"{v.Name}: {ex.Message}", 10); continue; }
            pdf.Need(60); pdf.Write(v.Name, 13, true); pdf.Y += 1;
            pdf.Table(["Kalkulationsschema", "%", "Euro"], [120, 20, 30], "lrr", e.Zeilen.Select(z => new[] { z.Name, z.Prozent is { } p ? BizJson.Num(p, "0.##") : "", BizJson.Euro(z.Betrag) }), 9, i => e.Zeilen[i].Summe);
            if (v.Marktpreis > 0) { pdf.Y += 3; var r = Rueckwaerts(v, v.Marktpreis); pdf.Table(["Rückwärtsrechnung vom Marktpreis", "%", "Euro"], [120, 20, 30], "lrr", r.Zeilen.Select(z => new[] { z.Name, z.Prozent is { } p ? BizJson.Num(p, "0.##") : "", BizJson.Euro(z.Betrag) }), 9, i => r.Zeilen[i].Summe); }
            if (v.Staffel.Count > 0) { pdf.Y += 3; pdf.Table(["Staffel ab Menge", "Nachlass", "Netto", "Brutto", "DB je Stück"], [40, 25, 35, 35, 35], "rrrrr", Staffelpreise(v).Select(s => new[] { BizJson.Num(s.AbMenge, "0"), BizJson.Num(s.Nachlass) + " %", BizJson.Euro(s.Netto), BizJson.Euro(s.Brutto), BizJson.Euro(s.Db) }), 9); }
            var be = Gewinnschwelle(v);
            pdf.Y += 3;
            pdf.Write($"Deckungsbeitrag je Stück {BizJson.Euro(be.DbJeStueck)} ({BizJson.Num(be.DbQuote, "0.0")} %). Fixkosten {BizJson.Euro(v.Fixkosten)}. Gewinnschwelle: " + (be.Menge is { } m ? $"{BizJson.Num(m, "0")} Stück, Umsatz {BizJson.Euro(be.Umsatz!.Value)}." : "keine – der Deckungsbeitrag ist nicht positiv."), 9.5);
            Diagramm(pdf, v); pdf.Y += 6;
        }
        if (b.Varianten.Count > 1) { pdf.Need(30); pdf.Write("Vergleich der Varianten", 13, true); pdf.Y += 1; pdf.Table(VergleichKopf, [34, 23, 23, 23, 23, 20, 24], "lrrrrrr", Vergleich(b), 8.5); }
        return pdf.Save(path);
    }

    static void Diagramm(BizPdf pdf, KalkVariante v)
    {
        const double Mm = 72 / 25.4; const double H = 45, W = 160;
        pdf.Need(H + 10); var top = pdf.Y + 3; var left = pdf.Left + 8;
        var k = Kurve(v); var maxX = (double)k[^1].Menge; var maxY = (double)Math.Max(k.Max(p => p.Erloes), k.Max(p => p.Kosten)); if (maxY <= 0) maxY = 1;
        var g = pdf.G; var axis = new PdfSharp.Drawing.XPen(BizPdf.Line, 0.3);
        g.DrawLine(axis, left * Mm, (top + H) * Mm, (left + W) * Mm, (top + H) * Mm); g.DrawLine(axis, left * Mm, top * Mm, left * Mm, (top + H) * Mm);
        void Linie(Func<(decimal Menge, decimal Erloes, decimal Kosten), decimal> y, PdfSharp.Drawing.XColor c)
        {
            var pen = new PdfSharp.Drawing.XPen(c, 0.6 * Mm);
            for (var i = 1; i < k.Count; i++)
                g.DrawLine(pen, (left + (double)k[i - 1].Menge / maxX * W) * Mm, (top + H - (double)y(k[i - 1]) / maxY * H) * Mm, (left + (double)k[i].Menge / maxX * W) * Mm, (top + H - (double)y(k[i]) / maxY * H) * Mm);
        }
        Linie(p => p.Erloes, pdf.Accent); Linie(p => p.Kosten, BizPdf.Grey);
        if (Gewinnschwelle(v).Menge is { } m && (double)m <= maxX)
        {
            var x = left + (double)m / maxX * W; g.DrawLine(new PdfSharp.Drawing.XPen(BizPdf.Dark, 0.2 * Mm) { DashStyle = PdfSharp.Drawing.XDashStyle.Dash }, x * Mm, top * Mm, x * Mm, (top + H) * Mm);
            pdf.At($"Gewinnschwelle {BizJson.Num(m, "0")}", x + 1, top, 50, 7.5);
        }
        pdf.At("Erlös", left + W - 30, top + 2, 30, 7.5, true, pdf.Accent); pdf.At("Kosten", left + W - 30, top + 6, 30, 7.5, true, BizPdf.Grey);
        pdf.At("0", left - 4, top + H - 1, 4, 7); pdf.At(BizJson.Num((decimal)maxX, "0") + " Stück", left + W - 20, top + H + 1, 22, 7);
        pdf.Y = top + H + 6;
    }

    public static JsonObject Beispiel()
    {
        var b = new KalkBuch();
        var a = new KalkVariante { Id = "v-a", Name = "Holztisch Standard", Material = 180, MaterialGk = 12, Stunden = 6, Stundenlohn = 28, FertigungsGk = 110, VerwaltungsGk = 9, VertriebsGk = 4, Wagnis = 2, Gewinn = 12, Skonto = 2, Rabatt = 5, Fixkosten = 18000, Menge = 120, Marktpreis = 1150,
            Staffel = [new() { AbMenge = 5, Nachlass = 3 }, new() { AbMenge = 20, Nachlass = 6 }] };
        var c = new KalkVariante { Id = "v-b", Name = "Holztisch Eiche", Material = 290, MaterialGk = 12, Stunden = 7.5m, Stundenlohn = 28, FertigungsGk = 110, VerwaltungsGk = 9, VertriebsGk = 4, Wagnis = 2, Gewinn = 15, Skonto = 2, Rabatt = 5, Fixkosten = 18000, Menge = 60, Marktpreis = 1490 };
        b.Varianten.AddRange([a, c]); b.Aktiv = a.Id;
        return Json(b);
    }
}
