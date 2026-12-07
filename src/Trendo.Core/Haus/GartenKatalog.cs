using System.Globalization;

namespace Trendo.Core.Haus;

/// <summary>Eine Pflanze mit Abständen (cm), Pflanzfenster und Zeit bis zur Ernte (Tage). Eigene Pflanzen füllt die Person aus, z. B. von der Samentüte.</summary>
public sealed class GartenPflanze
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Familie { get; set; } = "";
    /// <summary>Abstand der Reihen und Abstand in der Reihe in cm.</summary>
    public double Reihe { get; set; }
    public double Abstand { get; set; }
    public double Tiefe { get; set; }
    /// <summary>true = Jungpflanzen setzen, false = direkt säen (oder Knollen/Zwiebeln stecken).</summary>
    public bool Jungpflanze { get; set; }
    /// <summary>Wochen Vorzucht vor dem Auspflanzen; 0 = unbekannt oder nicht nötig.</summary>
    public int Vorzucht { get; set; }
    /// <summary>Tage vom Säen/Setzen bis zur Ernte; 0 = unbekannt.</summary>
    public int ErnteVon { get; set; }
    public int ErnteBis { get; set; }
    /// <summary>Nur eigene Pflanzen: Pflanzfenster als „TT.MM.“; leer = kein Termin.</summary>
    public string Ab { get; set; } = "";
    public string Bis { get; set; } = "";
    public string Quelle { get; set; } = "";
    /// <summary>Dieselbe Pflanze mit anderen Abständen (Kopie).</summary>
    public GartenPflanze MitAbstand(double reihe, double abstand) { var p = (GartenPflanze)MemberwiseClone(); (p.Reihe, p.Abstand) = (reihe, abstand); return p; }
}

/// <summary>Quelle mit Stand und Rechtslage – im Programm sichtbar.</summary>
public sealed record HausQuelle(string Id, string Titel, string Stand, string Adresse, string Recht);

/// <summary>Pflanzenkatalog von „Garten planen“. Abstände, Saattiefen und frostbezogene Pflanzfenster stammen aus USDA Home and Garden Bulletin 202 (Tabellen 2 und 4),
/// die Tage bis zur Ernte aus dem USDA Yearbook 1977 und HGB 202. Zoll-Angaben stehen hier wie in der Quelle und werden umgerechnet (Mitte der Spanne).
/// Was die Quellen nicht nennen, bleibt leer und wird nicht geschätzt.</summary>
public static class GartenKatalog
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static readonly IReadOnlyList<HausQuelle> Quellen =
    [
        new("hgb202", "USDA Home and Garden Bulletin 202, „Growing Vegetables in the Home Garden“ (Abstände, Saattiefe, Pflanzzeit, Wasser, Mulch)", "Ausgabe 1972, überarbeitet November 1985",
            "https://webarchive.library.unt.edu/eot2008/20081204200745/http://agnic.msu.edu/hgpubs/modus/morefile/hg202_85.pdf", "Werk der US-Bundesregierung, in den USA gemeinfrei (17 U.S.C. § 105). Übernommen sind nur Zahlen."),
        new("yoa1977", "USDA Yearbook of Agriculture 1977, „Gardening for Food and Fun“ (Tage bis zur Ernte)", "1977", "https://archive.org/details/yoa1977",
            "Laut Angabe im Archiv nicht urheberrechtlich geschützt; einzelne Beiträge stammen von Hochschulen. Übernommen sind nur einzelne Zahlen, kein Text."),
        new("bund", "BUND-Pflanzplan „Mischkultur: Gute und schlechte Nachbarn“ (Auswahl einzelner Paare)", "abgerufen 07.12.2026",
            "https://www.bund.net/fileadmin/user_upload_bund/publikationen/naturnahes-gaertnern/Mischkultur-Gemuese-BUND.pdf", "Geschützte Broschüre; genannt sind nur einzelne Aussagen mit Quelle, nicht die Tabelle. Mischkultur ist Erfahrungswissen, Ratgeber widersprechen sich teils."),
        new("pause", "Stuttgarter Zeitung, „Gemüsebeet planen“ (Anbaupausen je Pflanzenfamilie)", "22.08.2026",
            "https://www.stuttgarter-zeitung.de/wissen/gartenideen/gemuesebeet-planen-wie-man-gemuese-richtig-anpflanzt-79317337.html", "Übernommen sind nur die Jahreszahlen. Andere Ratgeber nennen leicht abweichende Werte."),
    ];

    public const string Kreuz = "Kreuzblütler", Dolden = "Doldenblütler", Huelsen = "Hülsenfrüchte", Zwiebel = "Zwiebelgewächse", Fuchs = "Fuchsschwanzgewächse",
        Korb = "Korbblütler", Nacht = "Nachtschattengewächse", Kuerbis = "Kürbisgewächse", Gras = "Süßgräser", Geissblatt = "Geißblattgewächse", Andere = "Andere";

    /// <summary>Frühestens nach so vielen Jahren wieder auf dasselbe Beet (kleinster Wert der Quelle; 0 = die Quelle nennt keinen).</summary>
    public static readonly IReadOnlyDictionary<string, int> Pausen = new Dictionary<string, int>
    {
        [Kreuz] = 4, [Dolden] = 3, [Huelsen] = 5, [Zwiebel] = 5, [Fuchs] = 3, [Korb] = 3, [Nacht] = 4, [Kuerbis] = 3, [Gras] = 0, [Geissblatt] = 0, [Andere] = 0,
    };

    /// <summary>So zählt Trendo die Anbaupause – steht bei der Fruchtfolge und in der Hilfe.</summary>
    public const string PausenZaehlung = "So zählt Trendo: Bei 4 Jahren darf eine Familie, die 2026 im Beet stand, 2030 wieder dorthin. Dazwischen liegen drei Gartenjahre ohne sie.";

    /// <summary>Für diese vier nennt die US-Quelle nur ein Frühjahrsfenster. Eine freie, zitierbare Quelle mit deutschen Terminen fand sich nicht (Suche am 07.12.2026), darum ein Hinweis statt geschätzter Daten.</summary>
    static readonly HashSet<string> NurFruehjahr = ["feldsalat", "knoblauch", "gruenkohl", "rosenkohl"];
    public static string? TerminHinweis(string id) => NurFruehjahr.Contains(id) ? "Der Termin kommt aus einer US-Quelle und nennt nur das Frühjahr. Hierzulande ist oft eine andere Zeit üblich. Schau auf die Samentüte und trag den Pflanztag selbst ein." : null;

    /// <summary>Spalten der Tabelle 4: mittleres Datum des letzten Frosts (Tag im Jahr, ohne Schalttag).</summary>
    public static readonly IReadOnlyList<int> FrostSpalten = [.. new[] { "10.4", "20.4", "30.4", "10.5", "20.5", "30.5" }.Select(Tag)];

    static int Tag(string s) { var p = s.Split('.'); return new DateOnly(2025, int.Parse(p[1], Inv), int.Parse(p[0], Inv)).DayOfYear; }

    sealed record Zeile(GartenPflanze P, (int Von, int Bis)?[] Fenster);

    static double Zoll(string s) => s.Split('-').Select(x => double.Parse(x, Inv)).Average() * 2.54;
    /// <summary>Zoll „14-16“ → cm (Mitte der Spanne, auf ganze cm).</summary>
    public static double Cm(string zoll) => Math.Round(Zoll(zoll), MidpointRounding.AwayFromZero);

    static Zeile Z(string id, string name, string fam, string reihe, string abstand, string tiefe, bool jung, int vorzucht, int von, int bis, string fenster)
    {
        var p = new GartenPflanze
        {
            Id = id, Name = name, Familie = fam, Reihe = Cm(reihe), Abstand = Cm(abstand), Tiefe = Math.Round(Zoll(tiefe), 1), Jungpflanze = jung, Vorzucht = vorzucht, ErnteVon = von, ErnteBis = bis,
            Quelle = von > 0 && id != "radieschen" ? "USDA HGB 202, USDA Yearbook 1977" : "USDA HGB 202",
        };
        return new(p, [.. fenster.Split('|').Select(f => { if (f == "x") return ((int, int)?)null; var t = f.Split('-'); return (Tag(t[0]), Tag(t[1])); })]);
    }

    // Maße in Zoll (Reihenabstand bei Handarbeit | in der Reihe | Saattiefe), Jungpflanze, Vorzucht in Wochen, Tage bis zur Ernte, Pflanzfenster je Frost-Spalte (x = keine Angabe).
    static readonly List<Zeile> Daten =
    [
        Z("aubergine", "Aubergine", Nacht, "24-30", "36", "0.5", true, 8, 85, 90, "1.5-1.6|10.5-1.6|15.5-10.6|20.5-15.6|1.6-15.6|x"),
        Z("blattsalat", "Pflücksalat", Korb, "14-16", "6", "0.5", false, 0, 40, 50, "15.3-15.5|20.3-15.5|1.4-1.6|15.4-15.6|1.5-30.6|10.5-30.6"),
        Z("blumenkohl", "Blumenkohl", Kreuz, "24-30", "14-24", "0.5", true, 0, 0, 0, "1.3-20.3|15.3-20.4|10.4-10.5|15.4-15.5|10.5-15.6|20.5-1.6"),
        Z("brokkoli", "Brokkoli", Kreuz, "24-30", "14-24", "0.5", true, 0, 50, 85, "15.3-15.4|25.3-20.4|1.4-1.5|15.4-1.6|1.5-15.6|10.5-10.6"),
        Z("buschbohne", "Buschbohne", Huelsen, "24", "3-4", "1-1.5", false, 0, 55, 75, "10.4-30.6|25.4-30.6|10.5-30.6|10.5-30.6|15.5-30.6|25.5-15.6"),
        Z("endivie", "Endivie", Korb, "18-24", "12", "0.5", false, 0, 85, 95, "15.3-15.4|25.3-15.4|1.4-1.5|15.4-15.5|1.5-30.5|1.5-30.5"),
        Z("erbse", "Erbse", Huelsen, "18-36", "1", "2-3", false, 0, 55, 80, "20.2-20.3|10.3-10.4|20.3-1.5|1.4-15.5|15.4-1.6|1.5-15.6"),
        Z("feldsalat", "Feldsalat", Geissblatt, "14-16", "12", "0.5", false, 0, 0, 0, "1.2-1.4|15.2-15.4|1.3-1.5|1.4-1.6|15.4-1.6|1.5-15.6"),
        Z("fenchel", "Knollenfenchel", Dolden, "18-24", "4-6", "0.5", false, 0, 0, 0, "15.3-15.4|25.3-15.4|1.4-1.5|15.4-15.5|1.5-30.5|1.5-30.5"),
        Z("gruenkohl", "Grünkohl", Kreuz, "18-24", "12-15", "0.5", false, 0, 50, 60, "10.3-1.4|20.3-10.4|1.4-20.4|10.4-1.5|20.4-10.5|1.5-30.5"),
        Z("gurke", "Gurke", Kuerbis, "72-84", "36", "0.5", false, 0, 48, 56, "20.4-1.6|1.5-15.6|15.5-15.6|20.5-15.6|1.6-15.6|x"),
        Z("kartoffel", "Kartoffel", Nacht, "24-30", "10-18", "4", false, 0, 0, 0, "10.3-1.4|15.3-10.4|20.3-10.5|1.4-1.6|15.4-15.6|1.5-15.6"),
        Z("knoblauch", "Knoblauch", Zwiebel, "14-16", "2-3", "1-2", false, 0, 0, 0, "20.2-20.3|10.3-1.4|15.3-15.4|1.4-1.5|15.4-15.5|1.5-30.5"),
        Z("knollensellerie", "Knollensellerie", Dolden, "18-24", "4-6", "0.125", true, 10, 56, 84, "1.4-20.4|10.4-1.5|15.4-1.5|20.4-15.6|10.5-15.6|20.5-1.6"),
        Z("kohlrabi", "Kohlrabi", Kreuz, "14-16", "5-6", "0.5", false, 0, 55, 65, "10.3-10.4|20.3-1.5|1.4-10.5|10.4-15.5|20.4-20.5|1.5-30.5"),
        Z("kopfkohl", "Kopfkohl", Kreuz, "24-30", "14-24", "0.5", true, 6, 55, 120, "1.3-1.4|10.3-1.4|15.3-10.4|1.4-15.5|1.5-15.6|10.5-15.6"),
        Z("kopfsalat", "Kopfsalat", Korb, "14-16", "12-15", "0.5", true, 0, 60, 80, "10.3-1.4|20.3-15.4|1.4-1.5|15.4-15.5|1.5-30.6|10.5-30.6"),
        Z("lauch", "Lauch", Zwiebel, "14-16", "2-3", "0.5-1", false, 0, 0, 0, "1.3-1.4|15.3-15.4|1.4-1.5|15.4-15.5|1.5-20.5|1.5-15.5"),
        Z("mais", "Zuckermais", Gras, "24-36", "14-16", "2", false, 0, 0, 0, "10.4-1.6|25.4-15.6|10.5-15.6|10.5-1.6|15.5-1.6|20.5-1.6"),
        Z("mangold", "Mangold", Fuchs, "18-24", "6", "1", false, 0, 50, 60, "15.3-15.6|1.4-15.6|15.4-15.6|20.4-15.6|10.5-15.6|20.5-1.6"),
        Z("melone", "Zuckermelone", Kuerbis, "72-84", "72", "1", false, 0, 130, 140, "20.4-1.6|1.5-15.6|15.5-15.6|1.6-15.6|x|x"),
        Z("moehre", "Möhre", Dolden, "14-16", "2-3", "0.5", false, 0, 60, 85, "10.3-20.4|1.4-15.5|10.4-1.6|20.4-15.6|1.5-1.6|10.5-1.6"),
        Z("paprika", "Paprika", Nacht, "24-36", "18-24", "0.5", true, 8, 70, 130, "1.5-1.6|10.5-1.6|15.5-10.6|20.5-10.6|25.5-15.6|1.6-15.6"),
        Z("pastinake", "Pastinake", Dolden, "18-24", "2-3", "0.5", false, 0, 100, 130, "10.3-10.4|20.3-20.4|1.4-1.5|15.4-15.5|1.5-20.5|10.5-1.6"),
        Z("petersilie", "Petersilie", Dolden, "14-16", "4-6", "0.125", false, 0, 0, 0, "10.3-10.4|20.3-20.4|1.4-1.5|15.4-15.5|1.5-20.5|10.5-1.6"),
        Z("radieschen", "Radieschen", Kreuz, "14-16", "1", "0.5", false, 0, 20, 40, "1.3-1.5|10.3-10.5|20.3-10.5|1.4-1.6|15.4-15.6|1.5-15.6"),
        Z("rosenkohl", "Rosenkohl", Kreuz, "24-30", "14-24", "0.5", true, 0, 0, 0, "15.3-15.4|25.3-20.4|1.4-1.5|15.4-1.6|1.5-15.6|10.5-10.6"),
        Z("rotebete", "Rote Bete", Fuchs, "14-16", "2-3", "1", false, 0, 55, 80, "10.3-1.6|20.3-1.6|1.4-15.6|15.4-15.6|25.4-15.6|1.5-15.6"),
        Z("schalotte", "Schalotte", Zwiebel, "12-18", "2-3", "1-2", false, 0, 0, 0, "1.3-1.4|15.3-15.4|1.4-1.5|10.4-1.5|20.4-10.5|1.5-1.6"),
        Z("speiseruebe", "Speiserübe", Kreuz, "14-16", "2-3", "0.25-0.5", false, 0, 45, 75, "1.3-1.4|10.3-1.4|20.3-1.5|1.4-1.6|15.4-1.6|1.5-15.6"),
        Z("spinat", "Spinat", Fuchs, "14-16", "3-4", "0.5", false, 0, 35, 45, "15.2-1.4|1.3-15.4|20.3-20.4|1.4-15.6|10.4-15.6|20.4-15.6"),
        Z("tomate", "Tomate", Nacht, "24-36", "18-36", "0.5", true, 7, 60, 90, "20.4-1.6|5.5-10.6|10.5-15.6|15.5-10.6|25.5-15.6|5.6-20.6"),
        Z("zucchini", "Zucchini", Kuerbis, "48-60", "15-18", "1-2", false, 0, 48, 56, "20.4-1.6|1.5-15.6|1.5-30.5|10.5-10.6|20.5-15.6|1.6-20.6"),
        Z("zwiebel", "Steckzwiebel", Zwiebel, "14-16", "2-3", "1-2", false, 0, 0, 0, "1.3-1.4|10.3-1.4|10.3-10.4|10.4-1.5|20.4-15.5|1.5-30.5"),
    ];

    public static readonly IReadOnlyList<GartenPflanze> Alle = [.. Daten.Select(z => z.P).OrderBy(p => p.Name, StringComparer.Create(CultureInfo.GetCultureInfo("de-DE"), false))];
    public static GartenPflanze? Hole(string id) => Daten.FirstOrDefault(z => z.P.Id == id)?.P;

    /// <summary>Pflanzfenster für ein mittleres Datum des letzten Frosts (Tag im Jahr): zwischen den Spalten der Tabelle geradlinig gerechnet.
    /// Außerhalb 10. April bis 30. Mai gilt die Randspalte (<paramref name="rand"/> = true). null = die Quelle nennt dort keinen sicheren Termin.</summary>
    public static (int Von, int Bis)? Fenster(string id, int frostTag, out bool rand)
    {
        rand = frostTag < FrostSpalten[0] || frostTag > FrostSpalten[^1];
        if (Daten.FirstOrDefault(z => z.P.Id == id) is not { } z) return null;
        var t = Math.Clamp(frostTag, FrostSpalten[0], FrostSpalten[^1]);
        var i = 0; while (i < FrostSpalten.Count - 2 && t > FrostSpalten[i + 1]) i++;
        if (t == FrostSpalten[i]) return z.Fenster[i];
        if (t == FrostSpalten[i + 1]) return z.Fenster[i + 1];
        if (z.Fenster[i] is not { } a || z.Fenster[i + 1] is not { } b) return null;
        var f = (t - FrostSpalten[i]) / (double)(FrostSpalten[i + 1] - FrostSpalten[i]);
        int L(int x, int y) => (int)Math.Round(x + (y - x) * f, MidpointRounding.AwayFromZero);
        return (L(a.Von, b.Von), L(a.Bis, b.Bis));
    }

    static readonly string[] Kohl = ["brokkoli", "rosenkohl", "kopfkohl", "blumenkohl", "gruenkohl"];
    static HashSet<(string, string)> Satz(string text)
    {
        static string[] A(string s) => s == "kohl" ? Kohl : [s];
        var r = new HashSet<(string, string)>();
        foreach (var x in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var p = x.Split('+');
            foreach (var a in A(p[0])) foreach (var b in A(p[1])) { r.Add((a, b)); r.Add((b, a)); }
        }
        return r;
    }

    static readonly HashSet<(string, string)> Schlecht = Satz("buschbohne+zwiebel buschbohne+lauch buschbohne+knoblauch buschbohne+fenchel buschbohne+erbse erbse+tomate erbse+lauch erbse+knoblauch erbse+kartoffel "
        + "fenchel+tomate gurke+radieschen kartoffel+tomate kartoffel+knollensellerie kartoffel+rotebete kartoffel+kohl kohl+zwiebel kohl+knoblauch kopfsalat+petersilie lauch+rotebete "
        + "mais+knollensellerie mais+rotebete mais+tomate paprika+fenchel spinat+rotebete spinat+mangold endivie+tomate endivie+paprika");
    static readonly HashSet<(string, string)> Gut = Satz("moehre+zwiebel moehre+lauch moehre+radieschen moehre+erbse moehre+tomate gurke+zwiebel gurke+buschbohne gurke+kopfsalat buschbohne+kohl buschbohne+rotebete "
        + "buschbohne+tomate kopfsalat+radieschen kopfsalat+kohl erbse+kohlrabi spinat+kohlrabi spinat+kartoffel lauch+knollensellerie tomate+knollensellerie tomate+petersilie kohl+knollensellerie "
        + "mais+gurke zucchini+zwiebel paprika+moehre mangold+moehre");

    /// <summary>Nachbarschaft zweier Pflanzen laut Auswahl aus dem BUND-Pflanzplan: 1 gut, −1 schlecht, 0 keine Angabe.</summary>
    public static int Nachbarn(string a, string b) => Schlecht.Contains((a, b)) ? -1 : Gut.Contains((a, b)) ? 1 : 0;
}
