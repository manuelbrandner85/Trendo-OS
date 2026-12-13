using System.Globalization;

namespace Trendo.Core.Wissen;

/// <summary>T-0829c (NW-12): Stoffmengen aus einer ausgeglichenen Reaktion. Zu jedem Ausgangsstoff kann eine Menge angegeben werden („100 g“, „0,5 mol“);
/// Stoffe ohne Angabe gelten als ausreichend vorhanden. Rein rechnerisch – keine Versuchsanleitung.</summary>
public static class Stoffmengen
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static readonly string[] Einheiten = ["g", "mg", "kg", "mol", "mmol"];

    public sealed record Zeile(Formel Stoff, int Faktor, double Molmasse, double? Vorhanden, double Umgesetzt, bool Produkt, bool Begrenzend)
    {
        public double? Rest => Vorhanden is { } v ? Math.Max(0, v - Umgesetzt) : null;
    }

    public sealed record Ergebnis(Reaktion Reaktion, IReadOnlyList<Zeile> Zeilen, BlattEintrag Blatt);

    /// <summary>„12,5 g“ → Stoffmenge in mol. Leere Angabe: null.</summary>
    public static double? Menge(string text, double molmasse)
    {
        var t = text.Trim(); if (t.Length == 0) return null; if (t.Length > 100) throw new FormatException("Die Mengenangabe ist zu lang.");
        var i = 0; while (i < t.Length && (char.IsAsciiDigit(t[i]) || t[i] is ',' or '.')) i++;
        if (i == 0 || !double.TryParse(t[..i].Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)) throw new FormatException($"„{t}“ ist keine Menge. Schreib z. B. 12,5 g oder 0,5 mol.");
        if (v <= 0) throw new FormatException("Eine Menge muss größer als 0 sein."); if (v > 1e12) throw new FormatException("Die Menge ist zu groß.");
        var einheit = t[i..].Trim(); if (molmasse <= 0 && einheit is ("" or "g" or "mg" or "kg")) throw new FormatException("Für Elektronen (e⁻) wird hier keine Masse gerechnet. Gib ihre Menge in mol oder mmol an.");
        return einheit switch
        {
            "g" or "" => v / molmasse, "mg" => v / 1000 / molmasse, "kg" => v * 1000 / molmasse, "mol" => v, "mmol" => v / 1000,
            var e => throw new FormatException($"Einheit „{e}“ geht hier nicht – möglich sind g, mg, kg, mol und mmol."),
        };
    }

    public static Ergebnis Rechne(string gleichung, IReadOnlyDictionary<string, string> mengen)
    {
        var r = Chemie.Ausgleichen(gleichung);
        var links = r.Links.Select(x => (x.K, x.F, M: Chemie.Molmasse(x.F.Text).Summe)).ToList(); var rechts = r.Rechts.Select(x => (x.K, x.F, M: Chemie.Molmasse(x.F.Text).Summe)).ToList();
        var n = links.Select(x => Menge(mengen.GetValueOrDefault(x.F.Text) ?? "", x.M)).ToList();
        if (n.All(v => v is null)) throw new FormatException("Gib für mindestens einen Ausgangsstoff eine Menge an, z. B. 10 g.");
        var umsatz = Enumerable.Range(0, links.Count).Where(i => n[i] is not null).Min(i => n[i]!.Value / links[i].K);
        bool Grenze(int i) => n[i] is { } v && v / links[i].K <= umsatz * (1 + 1e-9);
        var zeilen = links.Select((x, i) => new Zeile(x.F, x.K, x.M, n[i], umsatz * x.K, false, Grenze(i))).Concat(rechts.Select(x => new Zeile(x.F, x.K, x.M, null, umsatz * x.K, true, false))).ToList();
        var bekannt = Enumerable.Range(0, links.Count).Where(i => n[i] is not null).ToList(); var knapp = Enumerable.Range(0, links.Count).Where(Grenze).Select(i => Chemie.Schoen(links[i].F.Text)).ToList();
        var schritte = new List<Schritt>
        {
            new("Ausgeglichene Gleichung", r.Gleichung),
            new("Stoffmenge: n = m : M", string.Join("; ", bekannt.Select(i => $"n({Chemie.Schoen(links[i].F.Text)}) = {Zahl(n[i]!.Value * links[i].M)} g : {Chemie.G(links[i].M)} g/mol = {Zahl(n[i]!.Value)} mol"))),
            new("Durch den Faktor aus der Gleichung teilen", string.Join("; ", bekannt.Select(i => $"{Chemie.Schoen(links[i].F.Text)}: {Zahl(n[i]!.Value)} : {links[i].K} = {Zahl(n[i]!.Value / links[i].K)} mol"))),
            new("Begrenzender Stoff: der kleinste Wert", knapp.Count == bekannt.Count && bekannt.Count > 1 ? "Die Mengen passen genau zueinander." : string.Join(", ", knapp) + (bekannt.Count < links.Count ? " (Stoffe ohne Mengenangabe gelten als ausreichend vorhanden)" : "")),
            new("Entstehende Massen: m = Faktor · Umsatz · M", string.Join("; ", zeilen.Where(z => z.Produkt).Select(z => $"m({Chemie.Schoen(z.Stoff.Text)}) = {z.Faktor} · {Zahl(umsatz)} mol · {Chemie.G(z.Molmasse)} g/mol = {Zahl(z.Umgesetzt * z.Molmasse)} g"))),
        };
        if (Schreibweise.Satz(string.Join("; ", bekannt.Select(i => mengen[links[i].F.Text]))) is { Length: > 0 } punkt) schritte.Insert(0, new("Hinweis zur Schreibweise", punkt)); // T-0829c2: „1.000 g“ ist nie stillschweigend 1 g
        var rest = zeilen.Where(z => z is { Produkt: false, Begrenzend: false, Rest: not null }).ToList();
        if (rest.Count > 0) schritte.Add(new Schritt("Übrig bleibt", string.Join("; ", rest.Select(z => $"{Chemie.Schoen(z.Stoff.Text)}: {Zahl(z.Rest!.Value * z.Molmasse)} g ({Zahl(z.Rest.Value)} mol)"))));
        double ein = zeilen.Where(z => !z.Produkt).Sum(z => z.Umgesetzt * z.Molmasse), aus = zeilen.Where(z => z.Produkt).Sum(z => z.Umgesetzt * z.Molmasse); var ok = Math.Abs(ein - aus) <= 1e-6 * Math.Max(ein, 1e-9);
        var proben = new List<Probe>(r.Proben) { new(ok, $"{(ok ? "✓" : "✗")} Massenerhaltung: verbraucht {Zahl(ein)} g, entstanden {Zahl(aus)} g") };
        var erg = string.Join("; ", zeilen.Where(z => z.Produkt).Select(z => $"{Chemie.Schoen(z.Stoff.Text)}: {Zahl(z.Umgesetzt * z.Molmasse)} g ({Zahl(z.Umgesetzt)} mol)"));
        var aufgabe = r.Gleichung + " mit " + string.Join(", ", bekannt.Select(i => $"{(mengen[links[i].F.Text]).Trim()}{(char.IsAsciiDigit(mengen[links[i].F.Text].Trim()[^1]) ? " g" : "")} {Chemie.Schoen(links[i].F.Text)}"));
        return new(r, zeilen, new BlattEintrag("Stoffmengen", aufgabe, schritte, erg, "", proben));
    }

    /// <summary>Vier gültige Stellen, deutsch.</summary>
    public static string Zahl(double v)
    {
        if (v == 0) return "0"; if (Math.Abs(v) is < 1e-4 or >= 1e7) return MatheKern.Zahlwort(double.Parse(v.ToString("G4", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture));
        var st = Math.Max(0, 3 - (int)Math.Floor(Math.Log10(Math.Abs(v)))); return Math.Round(v, st).ToString("#,##0." + new string('#', st), De);
    }
}

/// <summary>T-0829c (NW-11): häufige Verbindungen zum Nachschlagen. Nur Name und Summenformel (Allgemeinwissen der Schulchemie); die Molmasse rechnet <see cref="Chemie"/>.</summary>
public static class Verbindungen
{
    public sealed record Verbindung(string Name, string Formel, IReadOnlyList<string> Elemente);

    const string Text = "Wasser H2O|Kohlenstoffdioxid CO2|Kohlenstoffmonoxid CO|Sauerstoff O2|Ozon O3|Stickstoff N2|Wasserstoff H2|Ammoniak NH3|Methan CH4|Ethan C2H6|Propan C3H8|Butan C4H10|Ethen C2H4|Ethin C2H2|Benzol C6H6|"
        + "Methanol CH3OH|Ethanol C2H5OH|Essigsäure CH3COOH|Aceton C3H6O|Glycerin C3H8O3|Traubenzucker C6H12O6|Rohrzucker C12H22O11|Zitronensäure C6H8O7|Harnstoff CH4N2O|Koffein C8H10N4O2|Vitamin_C C6H8O6|Acetylsalicylsäure C9H8O4|Glycin C2H5NO2|"
        + "Kochsalz NaCl|Kaliumchlorid KCl|Calciumchlorid CaCl2|Magnesiumchlorid MgCl2|Silberchlorid AgCl|Eisen(III)-chlorid FeCl3|Natriumfluorid NaF|Calciumfluorid CaF2|Kaliumiodid KI|Kaliumbromid KBr|Silberbromid AgBr|"
        + "Salzsäure HCl|Schwefelsäure H2SO4|Salpetersäure HNO3|Phosphorsäure H3PO4|Kohlensäure H2CO3|Borsäure H3BO3|Flusssäure HF|Schwefelwasserstoff H2S|"
        + "Natriumhydroxid NaOH|Kaliumhydroxid KOH|Calciumhydroxid Ca(OH)2|Magnesiumhydroxid Mg(OH)2|Aluminiumhydroxid Al(OH)3|"
        + "Natriumcarbonat Na2CO3|Natriumhydrogencarbonat NaHCO3|Calciumcarbonat CaCO3|Magnesiumcarbonat MgCO3|Kaliumcarbonat K2CO3|"
        + "Gips CaSO4·2H2O|Kupfer(II)-sulfat CuSO4|Kupfervitriol CuSO4·5H2O|Magnesiumsulfat MgSO4|Natriumsulfat Na2SO4|Bariumsulfat BaSO4|Eisen(II)-sulfat FeSO4|Zinksulfat ZnSO4|"
        + "Natriumnitrat NaNO3|Kaliumnitrat KNO3|Silbernitrat AgNO3|Kaliumpermanganat KMnO4|Kaliumdichromat K2Cr2O7|Calciumphosphat Ca3(PO4)2|"
        + "Eisen(III)-oxid Fe2O3|Magnetit Fe3O4|Aluminiumoxid Al2O3|Quarz SiO2|Calciumoxid CaO|Magnesiumoxid MgO|Kupfer(II)-oxid CuO|Kupfer(I)-oxid Cu2O|Zinkoxid ZnO|Titandioxid TiO2|Mangandioxid MnO2|Blei(II)-oxid PbO|Zinn(IV)-oxid SnO2|"
        + "Schwefeldioxid SO2|Schwefeltrioxid SO3|Stickstoffmonoxid NO|Stickstoffdioxid NO2|Distickstoffmonoxid N2O|Wasserstoffperoxid H2O2|"
        + "Pyrit FeS2|Zinksulfid ZnS|Bleiglanz PbS|Zinnober HgS|Siliciumcarbid SiC|Bornitrid BN|Galliumarsenid GaAs|Uran(IV)-oxid UO2|Uranhexafluorid UF6|Wolframcarbid WC|Lithiumcarbonat Li2CO3|Xenontetrafluorid XeF4";

    static readonly Lazy<IReadOnlyList<Verbindung>> _alle = new(() => [.. Text.Split('|').Select(t => { var i = t.LastIndexOf(' '); var f = t[(i + 1)..]; return new Verbindung(t[..i].Replace('_', ' '), f, [.. Chemie.Lies(f).Atome.Select(a => a.Symbol).Distinct()]); })]);
    public static IReadOnlyList<Verbindung> Alle => _alle.Value;

    /// <summary>Alle Verbindungen, die sämtliche genannten Elemente enthalten (kleine zuerst).</summary>
    public static IReadOnlyList<Verbindung> Mit(params string[] symbole) => [.. Alle.Where(v => symbole.All(v.Elemente.Contains)).OrderBy(v => v.Elemente.Count).ThenBy(v => Chemie.Molmasse(v.Formel).Summe)];
}
