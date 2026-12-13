using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Kreativ;

/// <summary>T-0829f2: Was eine KI an Quellen und Zitaten darf. Grundregel: Was von der Person stammt, bleibt Wort für Wort stehen; was von der KI kommt, beginnt mit dem Kennwort „KI“.</summary>
public static partial class CiteKit
{
    /// <summary>So beginnt die Herkunft einer Angabe und die Notiz eines Zitats, die eine KI gemacht hat.</summary>
    public const string KiOrigin = "KI";

    /// <summary>„KI“ als ganzes Kennwort: allein oder gefolgt von Doppelpunkt, Mittelpunkt oder Gedankenstrich – nicht „KIT“, „KInderbuch“ oder „KI-frei“.</summary>
    [GeneratedRegex(@"^KI(?:[ \t]*$|[ \t]*[:·]|[ \t]+[–—-][ \t])", RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex KennwortRx();
    /// <summary>Trägt dieser Text (Notiz eines Zitats, Zusatz zu einer Notiz) vorn das Kennwort der KI?</summary>
    public static bool KiMarke(string? text) => KennwortRx().Match((text ?? "").TrimStart()) is { Success: true, Index: 0 };

    /// <summary>Nur dieser genaue Zusatz, den Trendo nach der Bestätigung durch die Person schreibt, hebt die Warnung auf.</summary>
    [GeneratedRegex(@"(^|\+ )KI\b(?! · von dir geprüft am \d\d\.\d\d\.\d{4})")]
    private static partial Regex UngeprueftRx();
    /// <summary>Stammen Angaben dieser Quelle von einer KI und hat sie noch niemand geprüft?</summary>
    public static bool FromKi(Source s) => UngeprueftRx().IsMatch(s.Origin);
    public static string Checked(string origin, DateTime at) => UngeprueftRx().Replace(origin, $"$1KI · von dir geprüft am {at:dd.MM.yyyy}");

    /// <summary>Kennung einer Angabe, die Trendo selbst geholt hat. Sie gilt nur für genau diesen Inhalt: Ändert die KI danach etwas daran, zählt sie nicht mehr.</summary>
    public static string OwnKey(Source s) => "q\u001F" + s.Id + "\u001F" + s.Origin + "\u001F" + s.Notes + "\u001F" + s.Files + "\u001F" + Facts(s);
    public static string OwnKey(Quote q) => string.Join('\u001F', "z", q.Id, q.SourceId, q.Text, q.Page, q.Note);
    /// <summary>Kennung eines Abrufs, der eine vorhandene Quelle ergänzt hat: gilt nur für genau diesen Übergang, nicht um einen später geänderten Eintrag auf den alten Stand zurückzusetzen.</summary>
    public static string OwnKey(Source vorher, Source nachher) => OwnKey(vorher) + "\u001E" + OwnKey(nachher);

    /// <summary>Prüft, was eine KI am Dokument geändert hat. <paramref name="own"/> = Kennungen der Angaben, die Trendo selbst aus Crossref, einer Datei oder dem Recherche-Studio geholt hat.</summary>
    /// <returns>null = in Ordnung, sonst ein Satz für die Person.</returns>
    public static string? KiProblem(IReadOnlyList<Source> before, IReadOnlyList<Quote> quotesBefore, IReadOnlyList<Source> after, IReadOnlyList<Quote> quotesAfter, IReadOnlySet<string> own)
    {
        const string nichts = " Nichts wurde übernommen.";
        if (Neu(before.Select(s => s.Id), after.Select(s => s.Id)) || Neu(quotesBefore.Select(q => q.Id), quotesAfter.Select(q => q.Id))) return "Jede Quelle und jedes Zitat braucht eine eigene Kennung (id)." + nichts;
        var had = Erste(before, s => s.Id); var empty = Facts(new Source()); var da = after.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);

        foreach (var s in before.Where(s => !da.Contains(s.Id)))
            if (s.Files.Length > 0 || NotizDerPerson(s.Notes)) return $"„{Short(s.Title)}“ enthält Notizen oder Anhänge von dir. Solche Quellen entfernst nur du selbst." + nichts;
        foreach (var s in after)
        {
            var old = had.GetValueOrDefault(s.Id);
            if (old is null ? own.Contains(OwnKey(s)) : own.Contains(OwnKey(old, s))) continue;
            if (s.Files != (old?.Files ?? "")) return "Anhänge legst nur du selbst an.";
            if (s.Notes != (old?.Notes ?? "") && !KiNotiz(s.Notes, old?.Notes ?? "")) return "Deine Notizen bleiben: Die KI darf nur etwas anhängen, und ihr Zusatz muss mit „KI:“ beginnen." + nichts;
            if (s.Url != (old?.Url ?? "") && s.Url.Trim().Length > 0 && !Regex.IsMatch(s.Url.Trim(), @"^https?://\S+$", RegexOptions.IgnoreCase)) return "Eine Adresse von der KI muss mit http:// oder https:// beginnen." + nichts;
            if (old is null ? Facts(s with { Kind = "buch", Accessed = "" }) == empty && s.Origin.Length == 0 : Facts(s) == Facts(old) && s.Origin == old.Origin) continue;
            if (!KiHerkunft(s.Origin, old?.Origin ?? "")) return $"Die Angaben zu „{Short(s.Title)}“ kommen von der KI und müssen so gekennzeichnet sein (Herkunft beginnt mit „KI ·“, ohne einen Abruf oder eine Prüfung zu behaupten)." + nichts;
        }

        var jetzt = Erste(quotesAfter, q => q.Id); var vorher = Erste(quotesBefore, q => q.Id);
        foreach (var q in quotesBefore.Where(q => !KiMarke(q.Note)))
            if (!quotesAfter.Contains(q) || jetzt[q.Id] != q && quotesBefore.Count(x => x.Id == q.Id) == 1) return "Deine Zitate bleiben Wort für Wort stehen, samt Seite und Notiz. Die KI darf sie weder ändern noch entfernen." + nichts;
            else if (had.ContainsKey(q.SourceId) && !da.Contains(q.SourceId)) return "Zu dieser Quelle hast du Zitate gesammelt. Solche Quellen entfernst nur du selbst." + nichts;
        foreach (var q in quotesAfter)
        {
            if (vorher.TryGetValue(q.Id, out var o) && o == q || quotesBefore.Contains(q) || own.Contains(OwnKey(q))) continue;
            if (!KiMarke(q.Note) || Versteckt(q.Note)) return "Ein Zitat von der KI muss so gekennzeichnet sein (Notiz beginnt mit „KI:“)." + nichts;
            if (!da.Contains(q.SourceId)) return "Ein Zitat braucht eine Quelle aus dieser Liste." + nichts;
        }
        return null;

        static Dictionary<string, T> Erste<T>(IEnumerable<T> l, Func<T, string> id) { var d = new Dictionary<string, T>(StringComparer.Ordinal); foreach (var x in l) d.TryAdd(id(x), x); return d; }
        // eine Kennung, die nachher öfter vorkommt als vorher und mehr als einmal
        static bool Neu(IEnumerable<string> a, IEnumerable<string> b) { var alt = a.CountBy(x => x).ToDictionary(); return b.CountBy(x => x).Any(g => g.Value > 1 && g.Value > alt.GetValueOrDefault(g.Key)); }
    }

    /// <summary>Steht in dieser Notiz etwas, das nicht als Zeile der KI gekennzeichnet ist?</summary>
    static bool NotizDerPerson(string notes) => Lines(notes).Any(l => !KiMarke(l));

    /// <summary>Unsichtbare Zeichen (weiches Trennzeichen, Schreibrichtung, Steuerzeichen) – damit ließe sich ein Wort an der Prüfung vorbeischmuggeln oder anders anzeigen.</summary>
    static bool Versteckt(string t) => t.Any(c => c is not ('\n' or '\r' or '\t' or '‍') && char.GetUnicodeCategory(c) is UnicodeCategory.Format or UnicodeCategory.Control or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned);

    /// <summary>Wörter, mit denen eine Herkunft etwas behauptet, das die KI nicht behaupten darf.</summary>
    [GeneratedRegex(@"gepr|bestätig|verifizier|kontrollier|abgeglichen|freigegeben|crossref|abgerufen|eingelesen|gelesen am|sicher recherchieren|sha-?256|von dir|von hand|handeingabe|eigene eingabe", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BehauptetRx();

    /// <summary>Kennzeichnet diese Herkunft die Angabe ehrlich als KI-Angabe? Erlaubt sind „KI …“ allein oder hinter der unveränderten alten Herkunft – kein behaupteter Abruf, kein „geprüft“. Zerlegte und breite Zeichen werden vorher vereinheitlicht.</summary>
    static bool KiHerkunft(string neu, string alt)
    {
        // gleich geblieben: nur, wenn die Angabe schon ganz von der KI ist und die Person daran nichts geändert hat
        if (neu == alt) return UngeprueftRx().IsMatch(alt) && !alt.Contains(ByHand, StringComparison.Ordinal);
        var rest = alt.Length > 0 && neu.StartsWith(alt + " + ", StringComparison.Ordinal) ? neu[(alt.Length + 3)..] : neu;
        if (Versteckt(rest) || rest.AsSpan().IndexOfAny('\n', '\r') >= 0 || rest.Length > 300) return false;
        rest = rest.Normalize(NormalizationForm.FormKC); return KiMarke(rest) && !rest.Contains(" + ", StringComparison.Ordinal) && !BehauptetRx().IsMatch(rest);
    }

    /// <summary>Notiz nach einer KI-Änderung: Was dastand, bleibt vorn stehen; der Zusatz beginnt in einer neuen Zeile mit „KI“.</summary>
    static bool KiNotiz(string neu, string alt)
    {
        if (!neu.StartsWith(alt, StringComparison.Ordinal)) return false; var zusatz = neu[alt.Length..];
        return !Versteckt(zusatz) && KiMarke(zusatz) && (alt.Trim().Length == 0 || Regex.IsMatch(zusatz, @"^[ \t\r]*\n"));
    }
}
