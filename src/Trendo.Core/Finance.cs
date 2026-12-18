using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Trendo.Core;

/// <summary>SPEC-11: Geld & Business – Einnahmen/Ausgaben, Monats- und Jahresübersicht (EÜR-artig), Mehrwertsteuer, CSV-Import/-Export, Rechnungen.</summary>
public sealed record Entry(DateOnly Date, string Text, decimal Amount, string Category = "Sonstiges", decimal VatRate = 0m)
{
    public decimal Net => VatRate == 0 ? Amount : Math.Round(Amount / (1 + VatRate / 100m), 2);
    public decimal Vat => Amount - Net;
}
public sealed record MonthSum(int Year, int Month, decimal Income, decimal Expenses) { public decimal Result => Income + Expenses; }
public sealed record InvoiceLine(string Text, decimal Qty, decimal UnitNet);
public sealed record Invoice(string Number, DateOnly Date, string Seller, string Buyer, IReadOnlyList<InvoiceLine> Lines, decimal VatRate, bool SmallBusiness, string TaxId = "");

public static partial class Finance
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly string[] Categories = ["Einnahmen", "Material", "Software", "Werbung", "Büro", "Fahrt", "Gebühren", "Sonstiges"];

    /// <summary>Geldbetrag oder Menge wie getippt oder aus einer Bankdatei. Geld hat höchstens zwei Stellen nach dem Komma: „1.234“ sind deshalb überall 1234 (T-0830d), „0.125“ und „12.50“ bleiben Dezimalzahlen.</summary>
    public static decimal ParseAmount(string s)
    {
        s = s.Trim().Replace("€", "").Replace(" ", "").Replace("\u00A0", "").Replace("\u202F", "").Replace("\u2009", "").Replace('−', '-'); s = Buero.Zahltext.OhneAbstand(s);
        if (TausenderPunkte().IsMatch(s)) s = s.Replace(".", "");
        else if (s.Contains(',') && s.Contains('.'))
        {
            var deutsch = s.LastIndexOf(',') > s.LastIndexOf('.'); var ganz = s[..s.IndexOf(deutsch ? ',' : '.')];
            // T-0830f: Tausenderstellen nur in Dreiergruppen – „1.25,5“ ist keine Zahl statt still 125,5
            if (!System.Text.RegularExpressions.Regex.IsMatch(ganz, deutsch ? @"^[+-]?\d{1,3}(\.\d{3})+$" : @"^[+-]?\d{1,3}(,\d{3})+$")) throw new FormatException($"„{s}“ ist keine eindeutige Zahl.");
            s = deutsch ? s.Replace(".", "").Replace(',', '.') : s.Replace(",", "");
        }
        else if (s.Contains(',')) s = s.Replace(',', '.');
        return decimal.Parse(s, NumberStyles.Number | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }

    [System.Text.RegularExpressions.GeneratedRegex(@"^[+-]?[1-9]\d{0,2}(\.\d{3})+$")] private static partial System.Text.RegularExpressions.Regex TausenderPunkte();

    /// <summary>T-0830f: <see cref="ParseAmount"/> ohne Ausnahme – für Felder und KI-Werte, die eine Zahl brauchen. Unlesbares ergibt <c>false</c>, nie still 0.</summary>
    public static bool TryParseAmount(string? s, out decimal v)
    {
        v = 0; if (string.IsNullOrWhiteSpace(s)) return false;
        try { v = ParseAmount(s); return true; } catch (Exception e) when (e is FormatException or OverflowException) { return false; }
    }

    /// <summary>T-0830e: Sieht der Text aus wie „1.250“? <see cref="ParseAmount"/> liest ihn als 1250, ein Rechner mit Dezimalpunkt als 1,25. Für Vorschauen, die das offen zeigen müssen.</summary>
    public static bool TausenderPunkt(string s) => TausenderPunkte().IsMatch(s.Trim());

    /// <summary>T-0830e: Eine Zahl aus JSON (KI, Claude) als Text für die Felder und Leser von Trendo. JSON schreibt immer mit Dezimalpunkt: 1.250 ist 1,25.
    /// Steht danach eine Form da, die auf Deutsch eine Tausenderstelle wäre („2.375“), kommt ein Komma hinein („2,375“) – so lesen <see cref="ParseAmount"/>, die Zahlenfelder und Leser mit Punkt-statt-Komma denselben Wert.</summary>
    public static string JsonZahl(string json)
    {
        if (!decimal.TryParse(json, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return json; // zu groß für decimal: bleibt, wie es ist
        var s = d.ToString("0.############################", CultureInfo.InvariantCulture);
        return TausenderPunkte().IsMatch(s) ? s.Replace('.', ',') : s;
    }
    /// <summary>Wert eines JSON-Felds als Text: Zeichenketten unverändert, Zahlen über <see cref="JsonZahl"/>.</summary>
    public static string JsonText(System.Text.Json.Nodes.JsonValue v) => v.GetValueKind() == JsonValueKind.Number ? JsonZahl(v.ToJsonString()) : v.ToString();
    /// <inheritdoc cref="JsonText(System.Text.Json.Nodes.JsonValue)"/>
    public static string JsonText(JsonElement e) => e.ValueKind switch { JsonValueKind.String => e.GetString() ?? "", JsonValueKind.Number => JsonZahl(e.GetRawText()), _ => e.ToString() };

    static string[] SplitCsv(string line, char sep)
    {
        var res = new List<string>(); var sb = new StringBuilder(); var q = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (c == '"') { if (q && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = !q; }
            else if (c == sep && !q) { res.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        res.Add(sb.ToString()); return res.ToArray();
    }

    /// <summary>Liest Bank-CSV (Trennzeichen ; oder ,). Spalten werden über Kopfzeile erkannt: Datum/Buchungstag, Betrag, Verwendungszweck/Text/Beschreibung.</summary>
    public static IReadOnlyList<Entry> ImportCsv(string csv) => ImportCsvGeprueft(csv).Eintraege;

    /// <summary>T-0830g: Ergebnis des CSV-Imports mit den Zeilen, die nicht gelesen werden konnten (Zeilennummer in der Datei, ab 1).</summary>
    public sealed record CsvImport(IReadOnlyList<Entry> Eintraege, IReadOnlyList<int> Uebersprungen)
    {
        /// <summary>Satz für die Person, null = alles gelesen.</summary>
        public string? Hinweis => Uebersprungen.Count == 0 ? null
            : $"{Uebersprungen.Count} {(Uebersprungen.Count == 1 ? "Zeile" : "Zeilen")} ohne lesbares Datum oder Betrag übersprungen (Zeile {string.Join(", ", Uebersprungen.Take(20))}{(Uebersprungen.Count > 20 ? " …" : "")}), z. B. Saldo- oder Fußzeilen.";
    }

    /// <summary>Wie <see cref="ImportCsv"/>, meldet aber jede übersprungene Zeile – nichts verschwindet still.</summary>
    public static CsvImport ImportCsvGeprueft(string csv)
    {
        var alle = csv.Replace("\r", "").Split('\n'); var nr = Enumerable.Range(0, alle.Length).Where(i => alle[i].Trim().Length > 0).ToArray(); var lines = nr.Select(i => alle[i]).ToArray();
        var hi = Array.FindIndex(lines, l => l.Contains("Betrag", StringComparison.OrdinalIgnoreCase) || l.Contains("Amount", StringComparison.OrdinalIgnoreCase));
        if (hi < 0) throw new InvalidDataException("Keine Spalte „Betrag“ gefunden.");
        var sep = lines[hi].Count(c => c == ';') >= lines[hi].Count(c => c == ',') ? ';' : ',';
        var h = SplitCsv(lines[hi], sep).Select(x => x.Trim().ToLowerInvariant()).ToArray();
        int Col(params string[] names) { foreach (var n in names) { var k = Array.FindIndex(h, x => x.Contains(n)); if (k >= 0) return k; } return -1; }
        int cd = Col("buchungstag", "datum", "date"), ca = Col("betrag", "amount"), ct = Col("verwendungszweck", "beschreibung", "text", "empfänger", "name", "description");
        // Empfänger/Auftraggeber eigens (T-0301): erst er sagt, wofür das Geld war („Stadtwerke – Abschlag“ statt nur „Abschlag“)
        var cp = Col("empfänger", "auftraggeber", "begünstigter", "beguenstigter", "zahlungspflichtiger", "payee", "name"); if (cp == ct) cp = -1;
        if (cd < 0) throw new InvalidDataException("Keine Spalte „Datum“ oder „Buchungstag“ gefunden."); // T-0830g: vorher Absturz beim ersten Eintrag
        var res = new List<Entry>(); var weg = new List<int>();
        for (var li = hi + 1; li < lines.Length; li++)
        {
            var l = lines[li]; var zeile = nr[li] + 1;
            var f = SplitCsv(l, sep); if (f.Length <= Math.Max(cd, ca)) { weg.Add(zeile); continue; }
            if (!DateOnly.TryParse(f[cd].Trim(), De, out var d) && !DateOnly.TryParse(f[cd].Trim(), CultureInfo.InvariantCulture, out d)) { weg.Add(zeile); continue; }
            if (!TryParseAmount(f[ca], out var a)) { weg.Add(zeile); continue; }
            var purpose = ct >= 0 && ct < f.Length ? f[ct].Trim() : ""; var payee = cp >= 0 && cp < f.Length ? f[cp].Trim() : "";
            var text = payee.Length == 0 ? purpose : purpose.Length == 0 || purpose.StartsWith(payee, StringComparison.OrdinalIgnoreCase) ? (purpose.Length == 0 ? payee : purpose) : payee + " – " + purpose;
            res.Add(new(d, text, a, a > 0 ? "Einnahmen" : Guess(text)));
        }
        return new(res, weg);
    }

    public static string Guess(string text)
    {
        var t = text.ToLowerInvariant();
        if (new[] { "adobe", "microsoft", "github", "software", "lizenz", "hosting", "domain" }.Any(t.Contains)) return "Software";
        if (new[] { "google ads", "meta", "werbung", "facebook" }.Any(t.Contains)) return "Werbung";
        if (new[] { "tank", "db ", "bahn", "aral", "shell" }.Any(t.Contains)) return "Fahrt";
        if (new[] { "gebühr", "entgelt", "paypal fee", "kontoführung" }.Any(t.Contains)) return "Gebühren";
        if (new[] { "büro", "papier", "drucker" }.Any(t.Contains)) return "Büro";
        return "Sonstiges";
    }

    public static string ExportCsv(IEnumerable<Entry> e)
    {
        static string Q(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";
        var sb = new StringBuilder("Datum;Text;Betrag;Kategorie;MwSt-Satz;Netto;MwSt\n");
        foreach (var x in e.OrderBy(x => x.Date))
            sb.Append($"{x.Date.ToString("dd.MM.yyyy", De)};{Q(x.Text)};{x.Amount.ToString("0.00", De)};{Q(x.Category)};{x.VatRate.ToString("0.##", De)};{x.Net.ToString("0.00", De)};{x.Vat.ToString("0.00", De)}\n");
        return sb.ToString();
    }

    public static IReadOnlyList<MonthSum> Months(IEnumerable<Entry> e) =>
        e.GroupBy(x => (x.Date.Year, x.Date.Month)).OrderBy(g => g.Key)
         .Select(g => new MonthSum(g.Key.Year, g.Key.Month, g.Where(x => x.Amount > 0).Sum(x => x.Amount), g.Where(x => x.Amount < 0).Sum(x => x.Amount))).ToList();

    /// <summary>Jahresübersicht: Einnahmen/Ausgaben netto je Kategorie, eingenommene und gezahlte Mehrwertsteuer.</summary>
    public static (decimal IncomeNet, decimal ExpenseNet, decimal VatIn, decimal VatOut, IReadOnlyDictionary<string, decimal> ByCategory) Year(IEnumerable<Entry> e, int year)
    {
        var y = e.Where(x => x.Date.Year == year).ToList();
        return (y.Where(x => x.Amount > 0).Sum(x => x.Net), y.Where(x => x.Amount < 0).Sum(x => x.Net),
            y.Where(x => x.Amount > 0).Sum(x => x.Vat), y.Where(x => x.Amount < 0).Sum(x => x.Vat),
            y.GroupBy(x => x.Category).ToDictionary(g => g.Key, g => g.Sum(x => x.Net)));
    }

    public static string NextInvoiceNumber(IEnumerable<string> existing, DateOnly date)
    {
        var prefix = $"RE-{date.Year}-";
        var max = existing.Where(n => n.StartsWith(prefix)).Select(n => int.TryParse(n[prefix.Length..], out var k) ? k : 0).DefaultIfEmpty(0).Max();
        return prefix + (max + 1).ToString("000");
    }

    public static (decimal Net, decimal Vat, decimal Gross) Totals(Invoice i)
    {
        var net = i.Lines.Sum(l => Geld.Runden(l.Qty * l.UnitNet));
        var vat = i.SmallBusiness ? 0 : Geld.Runden(net * i.VatRate / 100m);
        return (net, vat, net + vat);
    }

    public static string InvoiceHtml(Invoice i, string heading = "Rechnung")
    {
        if (heading is not ("Rechnung" or "Angebot")) heading = "Rechnung";
        string E(string s) => WebUtility.HtmlEncode(s).Replace("\n", "<br>");
        string M(decimal d) => d.ToString("N2", De) + " €";
        var (net, vat, gross) = Totals(i);
        var sb = new StringBuilder($"<!doctype html><html lang=\"de\"><head><meta charset=\"utf-8\"><title>{heading} {E(i.Number)}</title><style>body{{font-family:system-ui,sans-serif;max-width:720px;margin:2rem auto;color:#111}}table{{width:100%;border-collapse:collapse}}td,th{{padding:6px;border-bottom:1px solid #ddd;text-align:left}}.r{{text-align:right}}</style></head><body>");
        sb.Append($"<p>{E(i.Seller)}</p><p><b>An:</b><br>{E(i.Buyer)}</p><h2>{heading} {E(i.Number)}</h2><p>Datum: {i.Date.ToString("dd.MM.yyyy", De)} · Leistungsdatum: {i.Date.ToString("dd.MM.yyyy", De)}</p>");
        sb.Append("<table><tr><th>Leistung</th><th class=r>Menge</th><th class=r>Einzelpreis</th><th class=r>Summe</th></tr>");
        foreach (var l in i.Lines) sb.Append($"<tr><td>{E(l.Text)}</td><td class=r>{l.Qty.ToString("0.##", De)}</td><td class=r>{M(l.UnitNet)}</td><td class=r>{M(Geld.Runden(l.Qty * l.UnitNet))}</td></tr>");
        sb.Append($"<tr><td colspan=3 class=r>Netto</td><td class=r>{M(net)}</td></tr>");
        if (!i.SmallBusiness) sb.Append($"<tr><td colspan=3 class=r>MwSt {i.VatRate.ToString("0.##", De)} %</td><td class=r>{M(vat)}</td></tr>");
        sb.Append($"<tr><td colspan=3 class=r><b>Gesamt</b></td><td class=r><b>{M(gross)}</b></td></tr></table>");
        if (i.SmallBusiness) sb.Append("<p>Gemäß § 19 UStG wird keine Umsatzsteuer berechnet.</p>");
        if (i.TaxId.Length > 0) sb.Append($"<p>Steuernummer / USt-IdNr.: {E(i.TaxId)}</p>");
        return sb.Append("</body></html>").ToString();
    }
}

public sealed class Ledger(string dataRoot)
{
    private readonly string _file = Path.Combine(dataRoot, "finanzen", "buchungen.json");
    public string InvoiceDir => Path.Combine(dataRoot, "finanzen", "rechnungen");
    /// <summary>T-0694: Hinweis, falls die Buchungen nach einem Schaden aus der Sicherung zurückgeholt wurden (die Oberfläche zeigt ihn einmal).</summary>
    public string RecoveryNoteFile => Path.Combine(dataRoot, "finanzen", "wiederhergestellt.txt");
    public string? RecoveryNote() { try { return File.Exists(RecoveryNoteFile) ? File.ReadAllText(RecoveryNoteFile) : null; } catch (IOException) { return null; } }
    public void RecoveryNoteSeen() { try { File.Delete(RecoveryNoteFile); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }

    /// <summary>Alle Buchungen. T-0694: Eine beschädigte Datei wirft nicht mehr und wird nicht still geleert – sie wird beiseitegelegt und der letzte
    /// gesicherte Stand (.bak) zurückgeholt; <see cref="RecoveryNote"/> sagt es.</summary>
    public List<Entry> All()
    {
        var (text, note) = Business.SichereDatei.Lesen(_file);
        if (note is not null) try { AtomicFile.WriteAllText(RecoveryNoteFile, note); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        if (text is null) return [];
        try { return JsonSerializer.Deserialize<List<Entry>>(text) ?? []; }
        catch (JsonException) { return []; } // gültiges JSON, aber keine Buchungsliste: wie leer behandeln, die Datei bleibt bis zum nächsten Speichern liegen
    }
    /// <summary>Speichern absturzsicher (Zwischendatei + Umbenennen), die vorige Fassung bleibt als .bak daneben.</summary>
    public void Save(List<Entry> all) => Business.SichereDatei.Schreiben(_file, JsonSerializer.Serialize(all.OrderByDescending(e => e.Date).ToList()));
    public string Raw() => File.Exists(_file) ? File.ReadAllText(_file) : "";
    /// <summary>Für Rückgängig: genau diesen früheren Stand zurückschreiben (leer = keine Buchungen).</summary>
    public void RawSet(string json) => Business.SichereDatei.Schreiben(_file, json.Length == 0 ? "[]" : json);
    public void Add(Entry e) { var a = All(); a.Add(e); Save(a); }
    /// <summary>Fügt importierte Buchungen hinzu, doppelte (gleiches Datum, Betrag, Text) werden übersprungen.</summary>
    public int Import(IEnumerable<Entry> e)
    {
        var a = All(); var keys = a.Select(x => (x.Date, x.Amount, x.Text)).ToHashSet(); var n = 0;
        foreach (var x in e) if (keys.Add((x.Date, x.Amount, x.Text))) { a.Add(x); n++; }
        Save(a); return n;
    }
    /// <summary>Eine Buchung ändern (Index wie in <see cref="All"/>); Rückgabe ist die alte Fassung.</summary>
    public Entry Replace(int i, Entry e) { var a = All(); if (i < 0 || i >= a.Count) throw new ArgumentException("Diese Buchung gibt es nicht."); var old = a[i]; a[i] = e; Save(a); return old; }
    public void RemoveAt(int i) { var a = All(); if (i >= 0 && i < a.Count) { a.RemoveAt(i); Save(a); } }

    public const string ReversalPrefix = "Storno: ";
    /// <summary>T-0253 (105): Buchung stornieren statt löschen – eine Gegenbuchung mit umgekehrtem Betrag, die ursprüngliche bleibt nachvollziehbar.
    /// Eine schon stornierte Buchung und eine Storno-Buchung selbst lassen sich nicht noch einmal stornieren.</summary>
    public Entry Reverse(int i, DateOnly date)
    {
        var a = All();
        if (i < 0 || i >= a.Count) throw new ArgumentException("Diese Buchung gibt es nicht.");
        var e = a[i];
        if (e.Text.StartsWith(ReversalPrefix, StringComparison.Ordinal)) throw new InvalidOperationException("Das ist schon eine Storno-Buchung.");
        if (IsReversed(a, e)) throw new InvalidOperationException("Diese Buchung ist schon storniert.");
        var r = new Entry(date, ReversalPrefix + e.Text + $" (vom {e.Date:dd.MM.yyyy})", -e.Amount, e.Category, e.VatRate);
        a.Add(r); Save(a); return r;
    }

    /// <summary>Gibt es zu dieser Buchung schon eine Gegenbuchung?</summary>
    public static bool IsReversed(IEnumerable<Entry> all, Entry e) =>
        all.Any(x => x.Text == ReversalPrefix + e.Text + $" (vom {e.Date:dd.MM.yyyy})" && x.Amount == -e.Amount);
    /// <summary>Kategorie einer Buchung ändern (Index wie in <see cref="All"/>).</summary>
    public void SetCategory(int i, string category) { var a = All(); if (i >= 0 && i < a.Count) { a[i] = a[i] with { Category = category }; Save(a); } }
    /// <summary>Vergebene Rechnungsnummern: eigene HTML-Rechnungen und (T-0675) die im Studio „Rechnungen &amp; Angebote“ festgeschriebenen (RE-*.json) – ein gemeinsamer Nummernkreis.</summary>
    public IEnumerable<string> InvoiceNumbers() => Directory.Exists(InvoiceDir) ? Directory.GetFiles(InvoiceDir, "RE-*.html").Concat(Directory.GetFiles(InvoiceDir, "RE-*.json")).Select(f => Path.GetFileNameWithoutExtension(f)).Distinct() : [];
    public string WriteInvoice(Invoice i) { Directory.CreateDirectory(InvoiceDir); var p = Path.Combine(InvoiceDir, i.Number + ".html"); if (File.Exists(p)) throw new IOException("Diese Rechnungsnummer gibt es schon."); AtomicFile.WriteAllText(p, Finance.InvoiceHtml(i)); return p; }
}
