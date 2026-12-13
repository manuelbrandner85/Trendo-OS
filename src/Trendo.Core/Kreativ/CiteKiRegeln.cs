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
        if (KrummeKennung(before.Select(s => s.Id), after.Select(s => s.Id)) || KrummeKennung(quotesBefore.Select(q => q.Id), quotesAfter.Select(q => q.Id))) return "Kennungen (id) dürfen keine Leerzeichen und keine unsichtbaren Zeichen enthalten." + nichts;
        var had = Erste(before, s => s.Id); var empty = Facts(new Source()); var da = after.Select(s => s.Id).ToHashSet(StringComparer.Ordinal);

        // T-0829f6: Gleich, welche Herkunft dasteht – sonst hätte die KI sie im ersten Schritt auf „KI“ umgeschrieben und im zweiten die Quelle entfernt
        var zitiert = quotesBefore.Select(q => q.SourceId).ToHashSet(StringComparer.Ordinal); var mehrfach = before.CountBy(s => s.Id).Where(x => x.Value > 1).Select(x => x.Key).ToHashSet(StringComparer.Ordinal);
        foreach (var s in before.Where(s => !da.Contains(s.Id) || mehrfach.Contains(s.Id) && !after.Contains(s)))
            if (s.Files.Trim().Length > 0 || s.Notes.Trim().Length > 0) return $"Zu „{Short(s.Title)}“ gibt es Notizen oder Anhänge. Solche Quellen entfernst nur du selbst." + nichts;
            else if ((s.Tags + s.Collections).Trim().Length > 0) return $"„{Short(s.Title)}“ ist einsortiert (Schlagwörter oder Sammlungen). Solche Quellen entfernst nur du selbst." + nichts;
            else if (zitiert.Contains(s.Id)) return $"Zu „{Short(s.Title)}“ gibt es Zitate. Solche Quellen entfernst nur du selbst." + nichts;
        foreach (var s in after)
        {
            var old = had.GetValueOrDefault(s.Id);
            if (old is not null && (Fehlt(old.Tags, s.Tags) || Fehlt(old.Collections, s.Collections))) return OrdnenNein;
            if (old is null ? own.Contains(OwnKey(s)) : own.Contains(OwnKey(old, s))) continue;
            if (s.Files != (old?.Files ?? "")) return "Anhänge legst nur du selbst an.";
            if (s.Notes != (old?.Notes ?? "") && s.Notes.StartsWith(old?.Notes ?? "", StringComparison.Ordinal) && BehauptetPruefung(s.Notes[(old?.Notes ?? "").Length..])) return "Dass du etwas geprüft hast, trägst nur du selbst ein." + nichts;
            if (s.Notes != (old?.Notes ?? "") && !KiNotiz(s.Notes, old?.Notes ?? "")) return "Deine Notizen bleiben: Die KI darf nur etwas anhängen, und ihr Zusatz muss mit „KI:“ beginnen." + nichts;
            if (s.Url != (old?.Url ?? "") && s.Url.Trim().Length > 0 && !Regex.IsMatch(s.Url.Trim(), @"^https?://\S+$", RegexOptions.IgnoreCase)) return "Eine Adresse von der KI muss mit http:// oder https:// beginnen." + nichts;
            if (old is null ? Facts(s with { Kind = "buch", Accessed = "" }) == empty && s.Origin.Length == 0 : Facts(s) == Facts(old) && s.Origin == old.Origin) continue;
            if (old is not null && Facts(s) == Facts(old)) return $"Die Herkunft von „{Short(s.Title)}“ ändert sich nur zusammen mit einer neuen Angabe." + nichts;
            if (old is not null && Geleert(old, s) && (!NurKi(old.Origin) || zitiert.Contains(s.Id) || (old.Tags + old.Collections + old.Notes + old.Files).Trim().Length > 0)) return $"Bei „{Short(old.Title)}“ darf die KI ausgefüllte Angaben berichtigen, aber nicht leeren." + nichts;
            if (old is { Origin.Length: > 0 } && !NurKi(old.Origin) && !s.Origin.StartsWith(old.Origin + " + ", StringComparison.Ordinal)) return $"Die Herkunft von „{Short(s.Title)}“ bleibt stehen. Die KI hängt ihren Teil mit „ + KI · …“ an." + nichts;
            if (!KiHerkunft(s.Origin, old?.Origin ?? "")) return $"Die Angaben zu „{Short(s.Title)}“ kommen von der KI und müssen so gekennzeichnet sein (Herkunft beginnt mit „KI ·“, ohne einen Abruf oder eine Prüfung zu behaupten)." + nichts;
        }

        var jetzt = Erste(quotesAfter, q => q.Id); var vorher = Erste(quotesBefore, q => q.Id);
        foreach (var q in quotesBefore.Where(q => !KiMarke(q.Note)))
            if (!quotesAfter.Contains(q) || jetzt[q.Id] != q && quotesBefore.Count(x => x.Id == q.Id) == 1) return "Deine Zitate bleiben Wort für Wort stehen, samt Seite und Notiz. Die KI darf sie weder ändern noch entfernen." + nichts;
            else if (had.ContainsKey(q.SourceId) && !da.Contains(q.SourceId)) return "Zu dieser Quelle hast du Zitate gesammelt. Solche Quellen entfernst nur du selbst." + nichts;
        foreach (var q in quotesAfter)
        {
            if (vorher.TryGetValue(q.Id, out var o) && o == q || quotesBefore.Contains(q) || own.Contains(OwnKey(q))) continue;
            if (Versteckt(q.Text) || Versteckt(q.Page)) return "Das Zitat der KI enthält unsichtbare Zeichen." + nichts;
            if (BehauptetPruefung(q.Note)) return "Dass du etwas geprüft hast, trägst nur du selbst ein." + nichts;
            if (!KiMarke(q.Note) || Versteckt(q.Note)) return "Ein Zitat von der KI muss so gekennzeichnet sein (Notiz beginnt mit „KI:“)." + nichts;
            if (!da.Contains(q.SourceId)) return "Ein Zitat braucht eine Quelle aus dieser Liste." + nichts;
        }
        return null;

        static Dictionary<string, T> Erste<T>(IEnumerable<T> l, Func<T, string> id) { var d = new Dictionary<string, T>(StringComparer.Ordinal); foreach (var x in l) d.TryAdd(id(x), x); return d; }
        // T-0829f5: „q-buch “ sähe aus wie „q-buch“. Nur neue Kennungen: alte Dateien bleiben bearbeitbar
        static bool KrummeKennung(IEnumerable<string> a, IEnumerable<string> b) => b.Except(a, StringComparer.Ordinal).Any(id => id.Any(char.IsWhiteSpace) || Versteckt(id));
        // eine Kennung, die nachher öfter vorkommt als vorher und mehr als einmal
        static bool Neu(IEnumerable<string> a, IEnumerable<string> b) { var alt = a.CountBy(x => x).ToDictionary(); return b.CountBy(x => x).Any(g => g.Value > 1 && g.Value > alt.GetValueOrDefault(g.Key)); }
    }

    const string OrdnenNein = "Schlagwörter und Sammlungen bleiben: Die KI darf welche ergänzen, aber keine entfernen oder umbenennen. Nichts wurde übernommen.";
    static bool Fehlt(string vorher, string nachher) { var da = Lines(nachher).ToHashSet(StringComparer.Ordinal); return Lines(vorher).Any(x => !da.Contains(x)); }
    /// <summary>T-0829f5: Die Liste der Sammlungen im Dokument nach einer KI-Änderung. <paramref name="nachher"/> null = die Liste fehlt oder ist keine Liste aus Text.</summary>
    /// <returns>null = in Ordnung, sonst ein Satz für die Person.</returns>
    public static string? KiSammlungen(IReadOnlyList<string> vorher, IReadOnlyList<string>? nachher) => vorher.Count > 0 && (nachher is null || vorher.Except(nachher, StringComparer.Ordinal).Any()) ? OrdnenNein : null;

    /// <summary>T-0829f6: Stammt diese Herkunft ganz von der KI – ungeprüft und von der Person nicht angefasst? Nur die darf die KI ersetzen.</summary>
    static bool NurKi(string origin) => origin.Length > 0 && !origin.Contains(ByHand, StringComparison.Ordinal) && origin.Split(" + ").All(t => KiMarke(t) && UngeprueftRx().IsMatch(t));
    /// <summary>Steht in einer Angabe, die ausgefüllt war, nichts mehr?</summary>
    static bool Geleert(Source alt, Source neu) => Facts(alt).Split('\u001F').Zip(Facts(neu).Split('\u001F')).Any(x => x.First.Trim().Length > 0 && x.Second.Trim().Length == 0);

    /// <summary>Unsichtbare Zeichen (weiches Trennzeichen, Nullbreite, Schreibrichtung, Steuerzeichen) – damit ließe sich ein Wort an der Prüfung vorbeischmuggeln oder anders anzeigen. Der Verbinder ist nur in zusammengesetzten Emojis erlaubt.</summary>
    static bool Versteckt(string t)
    {
        for (var i = 0; i < t.Length; i++)
            if (t[i] is '\n' or '\r' or '\t') continue;
            else if (t[i] == '\u200D' && i > 0 && (char.IsLowSurrogate(t[i - 1]) || t[i - 1] == '\uFE0F' || char.GetUnicodeCategory(t[i - 1]) == UnicodeCategory.OtherSymbol)) continue;
            else if (char.GetUnicodeCategory(t[i]) is UnicodeCategory.Format or UnicodeCategory.Control or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned) return true;
        return false;
    }

    /// <summary>Behauptet dieser Zusatz, die Person habe etwas geprüft? Sachliche Sätze über Prüfungen („die Klinik hat geprüft“) sind erlaubt.</summary>
    [GeneratedRegex(@"(?:von\s+dir|durch\s+dich|von\s+hand|vo[nm]\s+(?:der\s+)?(?:nutzer|person|mensch)\w*)[\s,:]+(?:\w+\s+){0,2}(?:geprüft|bestätigt|kontrolliert|verifiziert|freigegeben|abgeglichen)|(?:geprüft|bestätigt|kontrolliert|verifiziert|freigegeben|abgeglichen)[\s,:]+(?:von\s+dir|durch\s+dich|vo[nm]\s+(?:der\s+)?(?:nutzer|person|mensch)|am\s+\d)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PruefungRx();
    static bool BehauptetPruefung(string t) => PruefungRx().IsMatch(t.Normalize(NormalizationForm.FormKC));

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
