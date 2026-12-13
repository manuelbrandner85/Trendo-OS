using System.Text.RegularExpressions;

namespace Trendo.Core.Business;

/// <summary>T-0820a (Sicherheitsprüfung): Freitext für Tabellen-Exporte (CSV, XLSX) unschädlich machen. Calc und Excel lesen einen Zelltext, der mit
/// = + - @ (oder Tab, Zeilenumbruch) beginnt, als Formel – ein Kundenname, Händler oder Variantenname wie „=HYPERLINK(…)“ würde so beim Öffnen
/// ausgeführt (CSV-/Formel-Einschleusung). Solche Texte bekommen beim Export ein Apostroph davor; im Dokument bleibt der Text unverändert.
/// Reine Zahlen und Beträge („-12,00 €“, „-3 %“) bleiben, wie sie sind – sie können keine Formel sein.
/// Gilt für alle Exporte der Geld-Studios (Mahnliste, Belegliste, Kalkulation CSV und XLSX) und seit T-0820i für den Redaktionsplan (Social Media planen, CSV); <see cref="BizJson.Csv"/> selbst bleibt unverändert,
/// damit andere Programme sich nicht ändern.</summary>
public static class ExportZelle
{
    static readonly Regex Zahl = new(@"^[-+]?\d[\d.,]*( ?(€|%|Stück))?$", RegexOptions.CultureInvariant);

    /// <summary>Würde eine Tabellenkalkulation diesen Text als Formel lesen?</summary>
    public static bool Gefaehrlich(string? s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        var t = s.TrimStart(' ');
        if (t.Length == 0) return false;
        return t[0] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\n' or '＝' or '＋' or '－' or '＠' && !Zahl.IsMatch(t);
    }

    /// <summary>Freitext für eine Exportzelle: gefährlicher Anfang → Apostroph davor, sonst unverändert.</summary>
    public static string Text(string? s) => Gefaehrlich(s?.TrimStart('\'')) ? "'" + s : s ?? ""; // auch „'=…“ bekommt eins dazu, sonst ginge beim Einlesen das eigene verloren

    /// <summary>T-0820i: Gegenstück zu <see cref="Text"/> für das Wiedereinlesen eigener Exporte – ein Apostroph, das nur zum Entschärfen davorsteht
    /// (danach folgt ein Text, den <see cref="Gefaehrlich"/> erkennt), fällt weg. Andere Texte bleiben unverändert.</summary>
    public static string Zurueck(string? s) => s is { Length: > 1 } && s[0] == '\'' && Gefaehrlich(s.TrimStart('\'')) ? s[1..] : s ?? "";

    /// <summary>Freitext als CSV-Feld (in Anführungszeichen, wie <see cref="BizJson.Csv"/>), vorher entschärft.</summary>
    public static string Csv(string? s) => BizJson.Csv(Text(s));

    /// <summary>Freitext als Rohwert einer Tabellenzelle (<c>SheetDoc</c>): nie eine Formel. Das Apostroph zwingt Text und wird beim Speichern
    /// als XLSX nicht mitgeschrieben – die Zelle ist dort eine Textzelle. Ein Text, der selbst mit Apostroph beginnt, behält es.</summary>
    public static string Blatt(string? s)
    {
        s ??= "";
        return s.Length > 0 && (s[0] == '\'' || s.TrimStart(' ').StartsWith('=') || Gefaehrlich(s)) ? "'" + s : s;
    }
}
