using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: Plan einer kleinen App für Handy, Fernseher oder Uhr. Derselbe Plan läuft im Studio (<see cref="AppLauf"/>), als Web-App (lauf.js) und als Kotlin-Projekt (Lauf.kt).</summary>
public sealed class AppPlan
{
    public string Kennung { get; set; } = "";
    public string Geraet { get; set; } = "handy";
    public string Name { get; set; } = "Meine App";
    public string Paket { get; set; } = "app.beispiel.meine";
    public string Version { get; set; } = "1.0";
    public int Code { get; set; } = 1;
    public string Farbe { get; set; } = "#1f6f5c";
    public string Symbol { get; set; } = "haken";
    public List<AppWert> Werte { get; set; } = [];
    public List<AppListe> Listen { get; set; } = [];
    public List<AppBild> Bilder { get; set; } = [];
    public List<AppSeite> Seiten { get; set; } = [];
    public List<AppRegel> Regeln { get; set; } = [];

    public const int MaxWerte = 60, MaxListen = 10, MaxBilder = 8, MaxSeiten = 20, MaxTeile = 30, MaxRegeln = 150, MaxTaten = 8, MaxZeilen = 500, MaxText = 500, MaxBildBytes = 700_000, MaxBilderBytes = 4_000_000;
    public static readonly (string Id, string Name)[] Geraete = [("handy", "Handy und Tablet"), ("tv", "Fernseher"), ("uhr", "Uhr")];
    public static readonly (string Id, string Name)[] WertArten = [("zahl", "Zahl"), ("text", "Text"), ("janein", "Ja oder Nein")];
    /// <summary>Was auf eine Seite kann. Ziel: worauf sich das Teil bezieht (zahl, text, janein, liste, bild oder leer).</summary>
    public static readonly (string Id, string Name, string Ziel)[] TeilArten =
    [
        ("titel", "Überschrift", ""), ("text", "Text", ""), ("gross", "Große Anzeige", ""), ("knopf", "Knopf", ""), ("eingabe", "Textfeld", "text"), ("zahlfeld", "Zahlenfeld", "zahl"),
        ("schalter", "Schalter", "janein"), ("liste", "Liste", "liste"), ("bild", "Bild", "bild"), ("diashow", "Diashow", ""), ("fortschritt", "Fortschritt", "zahl"),
    ];
    public static readonly (string Id, string Name, string Ziel)[] Ausloeser =
    [
        ("tippen", "Knopf gedrückt", "knopf"), ("zeile", "Zeile einer Liste gewählt", "liste"), ("start", "App startet", ""), ("seite", "Seite geöffnet", "seite"),
        ("aendert", "Wert ändert sich", "wert"), ("takt", "Jede Sekunde (Timer läuft)", ""),
    ];
    public static readonly (string Id, string Name)[] Vergleiche =
    [
        ("gleich", "ist gleich"), ("ungleich", "ist nicht gleich"), ("groesser", "ist größer als"), ("kleiner", "ist kleiner als"),
        ("mindestens", "ist mindestens"), ("hoechstens", "ist höchstens"), ("leer", "ist leer"), ("nichtleer", "ist nicht leer"),
    ];
    /// <summary>Ziel: wert, zahl, janein, liste, seite oder leer. Text: ob ein Wert oder Text dazugehört. „Gewählte Zeile“ ist die zuletzt angetippte.</summary>
    public static readonly (string Id, string Name, string Ziel, bool Text)[] Taten =
    [
        ("setze", "Wert setzen auf", "wert", true), ("plus", "Dazuzählen", "zahl", true), ("minus", "Abziehen", "zahl", true), ("mal", "Malnehmen mit", "zahl", true), ("geteilt", "Teilen durch", "zahl", true),
        ("umschalten", "Ja und Nein umschalten", "janein", false), ("liste_dazu", "In Liste eintragen", "liste", true), ("liste_leeren", "Liste leeren", "liste", false),
        ("liste_erledigte", "Abgehakte Zeilen löschen", "liste", false),
        ("zeile_haken", "Gewählte Zeile abhaken", "", false), ("zeile_aendern", "Gewählte Zeile ändern", "", true), ("zeile_weg", "Gewählte Zeile löschen", "", false), ("seite", "Seite öffnen", "seite", false), ("zurueck", "Zurück", "", false),
        ("meldung", "Meldung zeigen", "", true), ("timer_start", "Timer starten", "", false), ("timer_stop", "Timer anhalten", "", false), ("vibrieren", "Kurz vibrieren", "", false), ("oeffnen", "Internetseite öffnen", "", true),
    ];

    public AppSeite? SeiteOf(string id) => Seiten.FirstOrDefault(s => s.Id == id);
    public AppWert? WertOf(string id) => Werte.FirstOrDefault(s => s.Id == id);
    public AppListe? ListeOf(string id) => Listen.FirstOrDefault(s => s.Id == id);
    public AppBild? BildOf(string id) => Bilder.FirstOrDefault(s => s.Id == id);
    public AppTeil? TeilOf(string id) => Seiten.SelectMany(s => s.Teile).FirstOrDefault(t => t.Id == id);
    public bool Nutzt(string tat) => Regeln.Any(r => r.Dann.Any(t => t.Was == tat));

    public JsonObject Json() => BizJson.To(this);
    public static AppPlan Aus(JsonObject o)
    {
        var p = BizJson.From<AppPlan>(o) ?? throw new BizDatenException("Die App-Daten sind leer.");
        if (p.Werte is null || p.Listen is null || p.Bilder is null || p.Seiten is null || p.Regeln is null || p.Werte.Any(w => w is null) || p.Bilder.Any(b => b is null)
            || p.Seiten.Any(s => s?.Teile is null || s.Teile.Any(t => t is null || t.Text is null || t.Ziel is null)) || p.Listen.Any(l => l?.Felder is null || l.Start is null || l.Start.Any(z => z is null))
            || p.Regeln.Any(r => r?.Dann is null || r.Ziel is null || r.FallsWert is null || r.Dann.Any(t => t is null || t.Text is null || t.Ziel is null))) throw new BizDatenException("In den App-Daten fehlen Teile.");
        return p;
    }
    public AppPlan Kopie() => Aus(Json());

    static readonly string[] Worte = "as break class continue do else false for fun if in interface is null object package return super this throw true try typealias typeof val var when while abstract assert boolean byte case catch char const default double enum extends final finally float goto implements import instanceof int long native new private protected public short static strictfp switch synchronized throws transient void volatile".Split(' ');
    public static bool IdGut(string? s) => s is not null && Regex.IsMatch(s, @"^[a-z][a-z0-9_]{0,23}\z", RegexOptions.CultureInvariant);
    public static bool PaketGut(string? s) => s is { Length: <= 100 } && Regex.IsMatch(s, @"^[a-z][a-z0-9_]*(\.[a-z][a-z0-9_]*)+\z", RegexOptions.CultureInvariant) && !s.Split('.').Any(Worte.Contains);
    /// <summary>Aus einem frei getippten Namen wird eine Kennung: „Rest in Sekunden“ wird rest_in_sekunden.</summary>
    public static string AlsId(string? t, IEnumerable<string> belegt, string sonst)
    {
        var s = (t ?? "").ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        s = Regex.Replace(s, "[^a-z0-9]+", "_").Trim('_').TrimStart([.. "0123456789_"]);
        if (s.Length > 20) s = s[..20].TrimEnd('_');
        if (s is "" or "heute" or "uhrzeit" or "zeile") s = sonst;
        var id = s; var weg = belegt.ToHashSet(); for (var n = 2; weg.Contains(id); n++) id = s + n; return id;
    }
    public string DatenId(string? name, string sonst) => AlsId(name, Werte.Select(w => w.Id).Concat(Listen.Select(l => l.Id)), sonst);
    /// <summary>Neue Kennung für Teile, Seiten, Bilder und Regeln.</summary>
    public string Neu(string vorn) { var weg = Seiten.Select(s => s.Id).Concat(Seiten.SelectMany(s => s.Teile).Select(t => t.Id)).Concat(Regeln.Select(r => r.Id)).Concat(Bilder.Select(b => b.Id)).ToHashSet(); var n = 1; while (weg.Contains(vorn + n)) n++; return vorn + n; }

    static bool TextGut(string? s, int max) => s is not null && s.Length <= max && !s.Any(c => char.IsControl(c) && c != '\n');

    /// <summary>Das erste Hindernis oder null. Ein Plan ohne Problem lässt sich anzeigen, ausprobieren und exportieren.</summary>
    public string? Problem()
    {
        if (!Geraete.Any(g => g.Id == Geraet)) return "Das Gerät ist unbekannt.";
        if (!TextGut(Name, 40) || Name.Trim() == "" || Name.Contains('\n')) return "Der Name der App braucht 1 bis 40 Zeichen.";
        if (!PaketGut(Paket)) return "Die App-Kennung braucht die Form app.firma.name: kleine Buchstaben, mindestens ein Punkt, keine Leerzeichen.";
        if (!Regex.IsMatch(Version ?? "", @"^[0-9]{1,4}(\.[0-9]{1,4}){0,2}\z")) return "Die Version braucht die Form 1.0 oder 1.2.3.";
        if (Code is < 1 or > 2_100_000_000) return "Die Nummer für den Store muss mindestens 1 sein.";
        if (!Regex.IsMatch(Farbe ?? "", @"^#[0-9a-f]{6}\z")) return "Die Farbe braucht die Form #1f6f5c.";
        if (!AppSymbole.Alle.Any(s => s.Id == Symbol)) return "Das Symbol ist unbekannt.";
        if (Seiten.Count is 0 or > MaxSeiten) return $"Eine App braucht 1 bis {MaxSeiten} Seiten.";
        if (Werte.Count > MaxWerte) return $"Höchstens {MaxWerte} Werte.";
        if (Listen.Count > MaxListen) return $"Höchstens {MaxListen} Listen.";
        if (Bilder.Count > MaxBilder) return $"Höchstens {MaxBilder} Bilder.";
        if (Regeln.Count > MaxRegeln) return $"Höchstens {MaxRegeln} Regeln.";
        var ids = new HashSet<string>();
        return DatenProblem(ids) ?? SeitenProblem(ids) ?? RegelProblem(ids);
    }

    string? DatenProblem(HashSet<string> ids)
    {
        var daten = new HashSet<string> { "heute", "uhrzeit", "zeile" };
        foreach (var w in Werte)
        {
            if (!IdGut(w.Id) || !daten.Add(w.Id)) return $"Der Wert „{w.Id}“ ist doppelt oder hat einen ungültigen Namen.";
            if (!WertArten.Any(a => a.Id == w.Art)) return $"Der Wert „{w.Id}“ hat eine unbekannte Art.";
            if (!TextGut(w.Start, MaxText)) return $"Der Anfangswert von „{w.Id}“ ist zu lang.";
            if (w.Art == "zahl" && AppLauf.Zahl(w.Start) is null) return $"Der Anfangswert von „{w.Id}“ muss eine Zahl sein, zum Beispiel 0 oder 12,50.";
            if (w.Art == "janein" && w.Start is not ("ja" or "nein")) return $"Der Anfangswert von „{w.Id}“ muss ja oder nein sein.";
        }
        foreach (var l in Listen)
        {
            if (!IdGut(l.Id) || !daten.Add(l.Id)) return $"Die Liste „{l.Id}“ ist doppelt oder hat einen ungültigen Namen.";
            if (l.Felder.Count is 0 or > 4 || l.Felder.Any(f => !TextGut(f, 30) || f.Trim() == "")) return $"Die Liste „{l.Id}“ braucht 1 bis 4 benannte Spalten.";
            if (l.Start.Count > 100) return $"Die Liste „{l.Id}“ hat mehr als 100 Anfangszeilen.";
            if (l.Start.Any(z => z.Count != l.Felder.Count || z.Any(f => !TextGut(f, MaxText)))) return $"In der Liste „{l.Id}“ passt eine Anfangszeile nicht zu den Spalten.";
        }
        foreach (var b in Bilder)
        {
            if (!IdGut(b.Id) || !ids.Add(b.Id)) return "Ein Bild hat eine ungültige Kennung.";
            if (!TextGut(b.Name, 60) || !TextGut(b.Herkunft, 200)) return "Ein Bild hat einen ungültigen Namen oder eine zu lange Herkunft.";
            if (b.Daten is null || b.Daten.Length > MaxBildBytes * 4 / 3 + 4 || b.Bytes() is not { } q || !AppBild.IstJpeg(q)) return $"Das Bild „{b.Name}“ ist beschädigt oder zu groß.";
        }
        return Bilder.Sum(b => (long)b.Daten.Length * 3 / 4) > MaxBilderBytes ? "Alle Bilder zusammen sind zu groß. Nimm höchstens 4 MB." : null;
    }

    string? SeitenProblem(HashSet<string> ids)
    {
        foreach (var s in Seiten)
        {
            if (!IdGut(s.Id) || !ids.Add(s.Id)) return "Eine Seite hat eine ungültige oder doppelte Kennung.";
            if (!TextGut(s.Name, 40) || s.Name.Trim() == "" || s.Name.Contains('\n')) return "Jede Seite braucht einen Namen mit höchstens 40 Zeichen.";
            if (s.Teile.Count > MaxTeile) return $"Auf „{s.Name}“ sind mehr als {MaxTeile} Teile.";
        }
        foreach (var s in Seiten) foreach (var t in s.Teile)
        {
            if (!IdGut(t.Id) || !ids.Add(t.Id)) return $"Auf „{s.Name}“ hat ein Teil eine ungültige oder doppelte Kennung.";
            var art = TeilArten.FirstOrDefault(a => a.Id == t.Art); if (art.Id is null) return $"Auf „{s.Name}“ ist ein unbekanntes Teil.";
            if (!TextGut(t.Text, MaxText)) return $"Auf „{s.Name}“ ist ein Text zu lang.";
            if (t.Art is "knopf" or "eingabe" or "zahlfeld" or "schalter" or "fortschritt" or "bild" && t.Text.Trim() == "") return $"Auf „{s.Name}“ fehlt bei „{art.Name}“ die Beschriftung.";
            if (!ZielDa(art.Ziel, t.Ziel)) return $"„{t.Kurz}“ auf „{s.Name}“ braucht {art.Ziel switch { "liste" => "eine Liste", "bild" => "ein Bild", "janein" => "einen Ja-Nein-Wert", "zahl" => "eine Zahl", _ => "einen Textwert" }}. Leg das unter „Daten“ an.";
            if (t.Art == "diashow" && (t.Zahl is < 2 or > 600 || Bilder.Count == 0)) return "Eine Diashow braucht mindestens ein Bild und 2 bis 600 Sekunden je Bild.";
            if (t.Art == "fortschritt" && t.Zahl is < 1 or > 1_000_000) return $"„{t.Kurz}“ braucht einen Höchstwert zwischen 1 und 1.000.000.";
        }
        return null;
    }

    string? RegelProblem(HashSet<string> ids)
    {
        foreach (var r in Regeln)
        {
            if (!IdGut(r.Id) || !ids.Add(r.Id)) return "Eine Regel hat eine ungültige oder doppelte Kennung.";
            var a = Ausloeser.FirstOrDefault(x => x.Id == r.Wenn); if (a.Id is null) return "Eine Regel hat einen unbekannten Auslöser.";
            if (!(a.Ziel switch { "knopf" or "liste" => TeilOf(r.Ziel)?.Art == a.Ziel, "" => r.Ziel == "", _ => ZielDa(a.Ziel, r.Ziel) })) return $"Eine Regel mit „{a.Name}“ weiß nicht, worauf sie achten soll.";
            if (r.FallsWert != "")
            {
                if (!Vergleiche.Any(v => v.Id == r.FallsOp) || !TextGut(r.FallsZu, MaxText)) return "Eine Regel hat eine ungültige Bedingung.";
                if (!NamenGut(r.FallsWert)) return $"Eine Regel prüft „{r.FallsWert}“, das gibt es nicht.";
            }
            if (r.Dann.Count is 0 or > MaxTaten) return $"Eine Regel braucht 1 bis {MaxTaten} Folgen.";
            foreach (var t in r.Dann)
            {
                var x = Taten.FirstOrDefault(q => q.Id == t.Was); if (x.Id is null) return "Eine Regel hat eine unbekannte Folge.";
                if (!TextGut(t.Text, MaxText)) return "Ein Text in einer Regel ist zu lang.";
                if (!ZielDa(x.Ziel, t.Ziel)) return $"Die Folge „{x.Name}“ braucht ein Ziel. Leg es unter „Daten“ an.";
                if (t.Was == "oeffnen" && !t.Text.StartsWith('{') && !AppLauf.AdresseGut(t.Text)) return "Internetseiten brauchen eine Adresse, die mit https:// anfängt.";
                if (t.Was is "meldung" or "liste_dazu" or "zeile_aendern" && t.Text.Trim() == "") return $"„{x.Name}“ braucht einen Text.";
                if (x.Ziel == "zahl" && !t.Text.Contains('{') && AppLauf.Zahl(t.Text) is null) return $"„{x.Name}“ braucht eine Zahl oder einen Wert in Klammern, zum Beispiel {{betrag}}.";
            }
        }
        return null;
    }

    /// <summary>„punkte“, „rest.zeit“, „liste.anzahl“, „zeile.1“, „heute“ …: gibt es das in diesem Plan?</summary>
    public bool NamenGut(string key)
    {
        if (key is "heute" or "uhrzeit") return true;
        var t = key.Split('.'); if (t.Length > 2) return false;
        if (t[0] == "zeile") return t.Length == 2 && t[1] is "1" or "2" or "3" or "4";
        if (WertOf(t[0]) is { } w) return t.Length == 1 || (w.Art == "zahl" && t[1] is "zeit" or "geld");
        return ListeOf(t[0]) is { } l && t.Length == 2 && (t[1] is "anzahl" or "offen" || Enumerable.Range(1, l.Felder.Count).Any(n => t[1] == "summe" + n));
    }
    bool ZielDa(string art, string ziel) => art switch
    {
        "" => true, "wert" => WertOf(ziel) is not null, "zahl" or "text" or "janein" => WertOf(ziel)?.Art == art, "liste" => ListeOf(ziel) is not null,
        "seite" => SeiteOf(ziel) is not null, "bild" => BildOf(ziel) is not null, _ => false,
    };
    public IEnumerable<(string Id, string Name)> Ziele(string art) => art switch
    {
        "wert" => Werte.Select(w => (w.Id, w.Id)), "zahl" or "text" or "janein" => Werte.Where(w => w.Art == art).Select(w => (w.Id, w.Id)), "liste" => Listen.Select(l => (l.Id, l.Id)),
        "seite" => Seiten.Select(s => (s.Id, s.Name)), "bild" => Bilder.Select(b => (b.Id, b.Name)), _ => [],
    };
    /// <summary>Worauf ein Auslöser achten kann.</summary>
    public IEnumerable<(string Id, string Name)> AusloeserZiele(string wenn)
    {
        var z = Ausloeser.First(a => a.Id == wenn).Ziel;
        return z is "knopf" or "liste" ? Seiten.SelectMany(s => s.Teile.Where(t => t.Art == z).Select(t => (t.Id, z == "liste" ? $"{t.Ziel} ({s.Name})" : $"{t.Kurz} ({s.Name})"))) : Ziele(z);
    }

    /// <summary>Löscht ein Teil samt seinen Regeln. Antwort: wie viele Regeln mitgingen.</summary>
    public int TeilWeg(string id) { foreach (var s in Seiten) s.Teile.RemoveAll(t => t.Id == id); return Regeln.RemoveAll(r => r.Wenn is "tippen" or "zeile" && r.Ziel == id); }
    public int SeiteWeg(string id)
    {
        if (Seiten.Count == 1) throw new InvalidOperationException("Die letzte Seite bleibt.");
        var s = SeiteOf(id) ?? throw new InvalidOperationException("Die Seite gibt es nicht."); var n = 0;
        foreach (var t in s.Teile.ToList()) n += TeilWeg(t.Id);
        Seiten.Remove(s); n += Regeln.RemoveAll(r => r.Wenn == "seite" && r.Ziel == id);
        foreach (var r in Regeln) r.Dann.RemoveAll(t => t.Was == "seite" && t.Ziel == id);
        return n + Regeln.RemoveAll(r => r.Dann.Count == 0);
    }

    /// <summary>Was die Person noch ansehen sollte. Nichts davon verhindert den Export.</summary>
    public List<string> Hinweise()
    {
        var h = new List<string>();
        foreach (var s in Seiten) foreach (var t in s.Teile.Where(t => t.Art == "knopf" && !Regeln.Any(r => r.Wenn == "tippen" && r.Ziel == t.Id))) h.Add($"Der Knopf „{t.Kurz}“ auf „{s.Name}“ macht noch nichts.");
        foreach (var s in Seiten.Where(s => !AppFokus.ErreichbareSeiten(this).Contains(s.Id))) h.Add($"Zur Seite „{s.Name}“ führt kein Weg.");
        foreach (var t in Seiten.SelectMany(s => s.Teile).Select(t => t.Text).Concat(Regeln.SelectMany(r => r.Dann).Select(t => t.Text)).Concat(Regeln.Select(r => r.FallsZu)))
            foreach (Match m in AppLauf.Platz.Matches(t)) if (!NamenGut(m.Groups[1].Value)) h.Add($"„{m.Value}“ gibt es nicht und bleibt als Text stehen.");
        if (Regeln.Any(r => r.Wenn == "takt") && !Nutzt("timer_start")) h.Add("Keine Regel startet den Timer.");
        if (Geraet != "handy") h.AddRange(AppFokus.Pruefe(this));
        return [.. h.Distinct()];
    }

    public string RegelText(AppRegel r)
    {
        var z = AusloeserZiele(r.Wenn).FirstOrDefault(x => x.Id == r.Ziel).Name ?? "?";
        var s = r.Wenn switch { "tippen" => $"Wenn „{z}“ gedrückt wird", "zeile" => $"Wenn in {z} eine Zeile gewählt wird", "start" => "Wenn die App startet", "seite" => $"Wenn „{z}“ geöffnet wird", "aendert" => $"Wenn sich {z} ändert", _ => "Jede Sekunde, solange der Timer läuft" };
        if (r.FallsWert != "") s += $" und {r.FallsWert} {Vergleiche.First(v => v.Id == r.FallsOp).Name}{(r.FallsOp is "leer" or "nichtleer" ? "" : " " + r.FallsZu)}";
        return s + ": " + string.Join(", dann ", r.Dann.Select(TatText)) + ".";
    }
    string TatText(AppTat t) => t.Was switch
    {
        "setze" => t.Text == "" ? $"{t.Ziel} leeren" : $"{t.Ziel} auf {t.Text} setzen", "plus" => $"{t.Text} zu {t.Ziel} dazuzählen", "minus" => $"{t.Text} von {t.Ziel} abziehen", "mal" => $"{t.Ziel} mal {t.Text} nehmen", "geteilt" => $"{t.Ziel} durch {t.Text} teilen",
        "umschalten" => $"{t.Ziel} umschalten", "liste_dazu" => $"{t.Text.Replace("|", " und ")} in {t.Ziel} eintragen", "liste_leeren" => $"{t.Ziel} leeren", "liste_erledigte" => $"Abgehaktes in {t.Ziel} löschen", "zeile_aendern" => $"gewählte Zeile ändern in {t.Text.Replace("|", " und ")}", "seite" => $"„{SeiteOf(t.Ziel)?.Name}“ öffnen", "meldung" => $"„{t.Text}“ melden", "oeffnen" => $"{t.Text} öffnen",
        "zeile_haken" => "gewählte Zeile abhaken", "zeile_weg" => "gewählte Zeile löschen", "zurueck" => "zurückgehen", "timer_start" => "Timer starten", "timer_stop" => "Timer anhalten", _ => "kurz vibrieren",
    };
}

public sealed class AppWert { public string Id { get; set; } = ""; public string Art { get; set; } = "zahl"; public string Start { get; set; } = "0"; public bool Merken { get; set; } = true; }
public sealed class AppListe { public string Id { get; set; } = ""; public List<string> Felder { get; set; } = []; public List<List<string>> Start { get; set; } = []; public bool Merken { get; set; } = true; }
public sealed class AppBild
{
    public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Herkunft { get; set; } = ""; public string Daten { get; set; } = "";
    public byte[]? Bytes() { var b = new byte[(Daten?.Length ?? 0) * 3 / 4 + 3]; return Daten is { Length: > 0 } && Convert.TryFromBase64String(Daten, b, out var n) ? b[..n] : null; }
    public static bool IstJpeg(byte[] b) => b.Length > 100 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF;
}
public sealed class AppSeite { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public bool Wach { get; set; } public List<AppTeil> Teile { get; set; } = []; }
/// <summary>Neben: steht in derselben Zeile wie das Teil davor. Haupt: kräftig gefärbter Knopf. Zahl: Sekunden je Bild (Diashow) oder Höchstwert (Fortschritt).</summary>
public sealed class AppTeil
{
    public string Id { get; set; } = ""; public string Art { get; set; } = "text"; public string Text { get; set; } = ""; public string Ziel { get; set; } = ""; public int Zahl { get; set; } public bool Neben { get; set; } public bool Haupt { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string Kurz { get { var t = (Text ?? "").ReplaceLineEndings(" ").Trim(); if (t == "") t = AppPlan.TeilArten.FirstOrDefault(a => a.Id == Art).Name ?? Art; return t.Length <= 30 ? t : (char.IsHighSurrogate(t[28]) ? t[..28] : t[..29]) + "…"; } }
}
/// <summary>Wenn (Auslöser, Ziel), falls (Bedingung), dann (Folgen).</summary>
public sealed class AppRegel { public string Id { get; set; } = ""; public string Wenn { get; set; } = "tippen"; public string Ziel { get; set; } = ""; public string FallsWert { get; set; } = ""; public string FallsOp { get; set; } = "gleich"; public string FallsZu { get; set; } = ""; public List<AppTat> Dann { get; set; } = []; }
public sealed class AppTat { public string Was { get; set; } = "meldung"; public string Ziel { get; set; } = ""; public string Text { get; set; } = ""; }
