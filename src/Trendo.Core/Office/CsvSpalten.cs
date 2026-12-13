using System.Text.RegularExpressions;

namespace Trendo.Core.Office;

/// <summary>T-0829c9: Entscheidet je CSV-Spalte, ob Werte mit führender Null Kennziffern sind (Postleitzahl 01067, Text) oder Zahlen (Menge 05).
/// Im Zweifel Zahl: Eine fehlende Null sieht man, einen in der Summe fehlenden Wert nicht.</summary>
public static partial class CsvSpalten
{
    static readonly string[] WertWoerter = ["menge", "anzahl", "betrag", "summe", "preis", "stunde", "minute", "bestand", "wert", "netto", "brutto", "steuer", "soll", "haben", "saldo",
        "stück", "stueck", "kosten", "umsatz", "gesamt", "dauer", "rabatt", "gewicht", "amount", "price", "quantity", "qty", "total"];
    static readonly string[] KennEnden = ["plz", "postleitzahl", "telefon", "telefax", "vorwahl", "blz", "bankleitzahl", "nummer", "nummern", "nr", "gtin", "iban", "code", "phone", "number"];
    static readonly string[] KennGenau = ["tel", "mobil", "mobile", "handy", "fax", "id", "ean", "zip"];

    /// <summary>Wert, Kennziffer oder unklar (null) nach der Überschrift. „Steuer-Nr.“ ist eine Nummer, „Rechnungsbetrag“ ein Wert, „Anzahl Codes“ auch.</summary>
    static bool? Kennkopf(string kopf)
    {
        var woerter = Wort().Matches(kopf.Replace("-", "")).Select(m => (Klein: m.Value.ToLowerInvariant(), Id: m.Value.Length > 2 && m.Value.EndsWith("ID", StringComparison.Ordinal) && char.IsLower(m.Value[^3]))).ToList();
        if (woerter.Count == 0) return null;
        static bool Nummer(string w) => w.EndsWith("nummer", StringComparison.Ordinal) || w.EndsWith("nummern", StringComparison.Ordinal) || w.EndsWith("nr", StringComparison.Ordinal);
        if (Nummer(woerter[^1].Klein)) return true;
        bool Kenn((string Klein, bool Id) w) => w.Id || KennGenau.Contains(w.Klein) || KennEnden.Any(e => w.Klein.EndsWith(e, StringComparison.Ordinal));
        if (woerter.Any(w => !Nummer(w.Klein) && WertWoerter.Any(x => w.Klein.Contains(x, StringComparison.Ordinal)))) return false;
        return woerter.Any(Kenn) ? true : null;
    }

    /// <summary>Wie eine Kennziffer gebaut: mindestens eine Ziffer, sonst Buchstaben, Leerzeichen und Trennzeichen, aber kein Betrag wie 1,5 oder 12.50.</summary>
    static bool WieKennziffer(string w) => w.Length <= 64 && KennForm().IsMatch(w) && w.AsSpan().IndexOfAnyInRange('0', '9') >= 0 && !(w.Contains('.') && SheetFormat.TryNumber(w, out _));

    static bool NurZiffern(string w) => w.All(char.IsAsciiDigit);

    /// <summary>0170 1234567, 030/123456, +49 171 …, +491701234567. Nicht +10 000 und nicht 01/02/2026.</summary>
    static bool Telefonform(string w)
    {
        if (!TelForm().IsMatch(w) || w.Count(char.IsAsciiDigit) < 7) return false;
        if (w[0] == '+') return w.Count(char.IsAsciiDigit) >= 10 || SheetFormat.Kennziffer(w);
        var trenner = w.AsSpan().IndexOfAnyExceptInRange('0', '9'); return trenner >= 3;
    }

    /// <summary>Verlöre der Wert als Zahl etwas, nämlich die führende Null oder das Plus?</summary>
    static bool Verliert(string w) => w.Length > 1 && (w[0] == '+' || w[0] == '0' && w[1] is not (',' or '.')) && SheetFormat.TryNumber(w, out _);

    /// <summary>Nach dem Einlesen: Spalten mit Kennziffern ganz auf Text stellen. <paramref name="felder"/> = Zahl der Felder je Zeile, auch der leeren.</summary>
    internal static void Anwenden(Sheet s, IReadOnlyList<int> felder)
    {
        var verdacht = s.Cells.Where(z => Verliert(z.Value.Raw.Trim())).Select(z => z.Key.Col).Distinct().ToList(); if (verdacht.Count == 0) return;
        var kopf = Kopfzeile(s, felder);
        foreach (var c in verdacht)
        {
            var zellen = new List<Cell>(); for (var r = kopf; r <= s.MaxRow; r++) if (s.Get(r, c) is { Raw.Length: > 0 } z) zellen.Add(z);
            var titel = zellen.Count > 0 && s.Raw(kopf, c) is { Length: > 0 } t && !ZahlOderNummer(t.Trim()) ? t : ""; if (titel.Length > 0) zellen.RemoveAt(0);
            var werte = zellen.Select(z => z.Raw.Trim()).Where(w => w.Length > 0).ToList(); if (!werte.Any(Verliert)) continue;
            var kenn = Kennkopf(titel); if (kenn == false) continue;
            // T-0829c10: unter eindeutiger Überschrift stören Texte ohne Ziffern („unbekannt“, „-“) nicht – als Zahl ginge die Null der anderen Werte verloren
            if (!(kenn == true && werte.All(w => WieKennziffer(w) || !w.Any(char.IsDigit)) || werte[0].Length >= 5 && werte.All(w => w.Length == werte[0].Length && NurZiffern(w))
                || werte.Any(Telefonform) && werte.All(w => Telefonform(w) || w.Length >= 6 && w[0] == '0' && NurZiffern(w)))) continue;
            foreach (var z in zellen) { z.Format = NumFmt.Text; z.AusCsv = true; }
        }
    }

    static bool ZahlOderNummer(string w) => SheetFormat.TryNumber(w, out _) || Telefonform(w);

    /// <summary>Überschriftenzeile der Tabelle hinter einem Vorspann: die erste volle Zeile mit der üblichen Feldzahl; steht darin schon eine Zahl, die Zeile davor, wenn sie nur Text hat.</summary>
    static int Kopfzeile(Sheet s, IReadOnlyList<int> felder)
    {
        var voll = new int[s.MaxRow + 1]; var zahl = new bool[s.MaxRow + 1];
        foreach (var ((r, _), z) in s.Cells) if (z.Raw.Trim() is { Length: > 0 } w) { voll[r]++; zahl[r] |= ZahlOderNummer(w); }
        var zeilen = Enumerable.Range(0, Math.Min(voll.Length, felder.Count)).Where(r => voll[r] > 0).ToList(); if (zeilen.Count == 0) return 0;
        var breite = zeilen.GroupBy(r => felder[r]).OrderByDescending(g => (long)(g.Key - 1) * g.Count()).ThenByDescending(g => g.Key).First().Key;
        var tabelle = zeilen.Where(r => felder[r] == breite).ToList(); var max = tabelle.Max(r => voll[r]); var i = tabelle.FindIndex(r => voll[r] == max);
        return i > 0 && zahl[tabelle[i]] && !zahl[tabelle[i - 1]] && voll[tabelle[i - 1]] * 2 >= max ? tabelle[i - 1] : tabelle[i];
    }

    /// <summary>Spalten, die beim Öffnen der CSV zu Text wurden und es noch sind.</summary>
    public static IReadOnlyList<int> AlsText(Sheet s) => [.. s.Cells.Where(z => z.Value.AusCsv && z.Value.Format == NumFmt.Text && z.Value.Raw.Length > 0).Select(z => z.Key.Col).Distinct().Order()];

    public static string Meldung(IReadOnlyList<int> spalten)
    {
        var n = spalten.Select(Addr.Col).ToList(); if (n.Count == 0) return "";
        return n.Count == 1 ? $"Spalte {n[0]} als Text übernommen, damit führende Nullen bleiben. Sie zählt in Summen nicht mit."
            : $"Spalten {string.Join(", ", n.Take(n.Count - 1))} und {n[^1]} als Text übernommen, damit führende Nullen bleiben. Sie zählen in Summen nicht mit.";
    }

    /// <summary>„Als Zahl“: die aus der CSV als Text übernommenen Zellen der Spalte wieder rechnen lassen.</summary>
    public static void AlsZahl(Sheet s, int spalte)
    {
        foreach (var (k, z) in s.Cells) if (k.Col == spalte && z.AusCsv) { z.AusCsv = false; if (z.Format == NumFmt.Text) z.Format = NumFmt.Standard; }
    }

    [GeneratedRegex(@"\p{L}+")] private static partial Regex Wort();
    [GeneratedRegex(@"^\+?[\p{L}0-9(][\p{L}0-9 \u00A0/\-_().]*$", RegexOptions.NonBacktracking)] private static partial Regex KennForm();
    [GeneratedRegex(@"^[+0][0-9 \u00A0/\-()]*$", RegexOptions.NonBacktracking)] private static partial Regex TelForm();
}
