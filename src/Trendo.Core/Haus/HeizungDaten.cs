namespace Trendo.Core.Haus;

// T-0823a STUDIO-HEATING-01: Datenmodell und Tabellen mit Quelle. Rechnen: Heizung.cs.

public sealed class HzBauteil
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Art { get; set; } = "eigen";
    public double Flaeche { get; set; }
    public double U { get; set; }
    /// <summary>aussen, dachboden, unbeheizt, erdreich oder beheizt.</summary>
    public string Grenze { get; set; } = "aussen";
}

public sealed class HzRaum
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public double Innen { get; set; } = 20;
    public double Flaeche { get; set; }
    public double Hoehe { get; set; } = 2.5;
    public double Luftwechsel { get; set; } = 0.5;
    /// <summary>Summe der Heizkörper-Normleistungen (75/65/20) in Watt; 0 = nicht angegeben.</summary>
    public double HeizkoerperW { get; set; }
    public List<HzBauteil> Bauteile { get; set; } = [];
}

public sealed class HzStand
{
    public string Datum { get; set; } = "";
    public double Stand { get; set; }
    /// <summary>Zählerwechsel an diesem Tag: <see cref="Stand"/> ist der Endstand des alten, das hier der Anfangsstand des neuen Zählers.</summary>
    public double? NeuerAnfang { get; set; }
}

public sealed class HzZaehler
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Energie { get; set; } = "Erdgas H";
    public string Einheit { get; set; } = "m³";
    public double KwhJeEinheit { get; set; } = 10;
    public bool Heizung { get; set; } = true;
    /// <summary>Nur Erdgas: Die kWh sind über den Brennwert gerechnet (so steht es meist auf der Gasrechnung). Die Vorgabe 10 kWh/m³ ist der Heizwert.</summary>
    public bool Brennwert { get; set; }
    /// <summary>Nur Strom: Wärmepumpe, die allein heizt. false = Strom heizt direkt.</summary>
    public bool Waermepumpe { get; set; } = true;
    public List<HzStand> Staende { get; set; } = [];
}

public sealed class HzGradjahr { public int Jahr { get; set; } public double Wert { get; set; } }

public sealed class HzHeizart
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Energie { get; set; } = "Erdgas H";
    /// <summary>Nutzwärme je kWh Energie: Kessel z. B. 0,9, Wärmepumpe = Jahresarbeitszahl.</summary>
    public double Faktor { get; set; } = 0.9;
    public double PreisCt { get; set; }
    public double GrundEuro { get; set; }
    public double InvestEuro { get; set; }
    public double Jahre { get; set; } = 20;
}

public sealed class HzMassnahme
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Bauteilart (Schlüssel aus <see cref="HzTabellen.Arten"/>), auf die sie wirkt.</summary>
    public string Art { get; set; } = "";
    public double DickeCm { get; set; } = 14;
    public double Lambda { get; set; } = 0.035;
    /// <summary>Neuer U-Wert (Fenster, Tür); 0 = aus Dicke und λ rechnen.</summary>
    public double NeuU { get; set; }
    public double KostenEuro { get; set; }
}

public sealed class HzBuch
{
    public string Titel { get; set; } = "";
    public int Klasse { get; set; } = 4;
    /// <summary>Auslegungs-Außentemperatur; null = noch nicht eingetragen.</summary>
    public double? Aussen { get; set; }
    public double Wohnflaeche { get; set; }
    public double Vorlauf { get; set; } = 55;
    public double Ruecklauf { get; set; } = 45;
    public double Exponent { get; set; } = 1.3;
    /// <summary>Warmwasser läuft über die Heizung.</summary>
    public bool Warmwasser { get; set; } = true;
    /// <summary>Eigener Warmwasserwert in kWh/Jahr; null = 32 kWh je m² Wohnfläche (HeizkostenV § 9).</summary>
    public double? WarmwasserKwh { get; set; }
    /// <summary>Bei mehreren Heizungszählern: der Zähler, über den das Warmwasser läuft. Leer = der erste voll erfasste.</summary>
    public string WarmwasserZaehler { get; set; } = "";
    /// <summary>Langjähriges Mittel der Gradtage; null = Mittel der eingetragenen Jahre.</summary>
    public double? GradMittel { get; set; }
    public string HeizartId { get; set; } = "";
    public List<HzRaum> Raeume { get; set; } = [];
    public List<HzZaehler> Zaehler { get; set; } = [];
    public List<HzGradjahr> Gradtage { get; set; } = [];
    public List<HzHeizart> Heizarten { get; set; } = [];
    public List<HzMassnahme> Massnahmen { get; set; } = [];
}

public sealed record HzArt(string Id, string Name, string Grenze, double?[] U);
public sealed record HzGrenze(string Id, string Name, double Fx);
public sealed record HzEnergie(string Name, string Einheit, double Kwh, double? Co2);
public sealed record HzRaumlast(HzRaum Raum, double Transmission, double Lueftung, double Heizkoerper) { public double Summe => Transmission + Lueftung; }
public sealed record HzJahr(int Jahr, double Kwh, int Tage, int TageImJahr, double? Bereinigt, double? Faktor);
public sealed record HzVergleich(HzHeizart Art, double Energie, double Betrieb, double Gesamt, double? Co2Kg, bool PreisFehlt);
public sealed record HzWirkung(HzMassnahme Massnahme, double Flaeche, double UAlt, double UNeu, double SparKwh, double? SparEuro, double? Jahre, string Hinweis);

public static class HzTabellen
{
    public static readonly string[] Klassen = ["bis 1918", "1919–1948", "1949–1957", "1958–1968", "1969–1978", "1979–1983", "1984–1994", "1995–2001", "ab 2002"];

    /// <summary>Temperatur-Korrekturfaktoren aus EnEV 2007 Anlage 1, vereinfachtes Verfahren (außer Kraft, hier nur als Überschlag).</summary>
    public static readonly HzGrenze[] Grenzen =
        [new("aussen", "an Außenluft", 1), new("dachboden", "zum kalten Dachboden", 0.8), new("unbeheizt", "zu unbeheiztem Raum", 0.5), new("erdreich", "an Keller oder Erdreich", 0.6), new("beheizt", "zu beheiztem Raum", 0)];

    static double?[] Fenster(double? a, double? b, double? c, double? d, double? e) => [a, a, a, a, a, b, c, d, e];
    static double?[] Alt(double u) => [u, u, u, null, null, null, null, null, null];
    static double?[] Immer(double u) => [u, u, u, u, u, u, u, u, u];

    /// <summary>Pauschale U-Werte (W/m²K) je Baualtersklasse – BAnz AT 04.12.2020 B1, Tabellen 2 und 3. null = die Tabelle nennt keinen Wert.</summary>
    public static readonly HzArt[] Arten =
    [
        new("wand-massiv", "Außenwand massiv über 20 cm", "aussen", [2.2, 2.2, 2.2, 1.4, 1.0, 0.80, 0.60, 0.50, 0.40]),
        new("wand-duenn", "Außenwand massiv bis 20 cm", "aussen", [3.0, 3.0, 3.0, 1.4, 1.0, 0.80, 0.70, 0.70, 0.40]),
        new("wand-hochloch", "Außenwand Hochlochziegel", "aussen", [1.4, 1.4, 1.4, 1.4, 1.0, 0.80, 0.60, 0.50, 0.40]),
        new("wand-vollziegel", "Außenwand Vollziegel über 30 cm", "aussen", Alt(1.5)),
        new("wand-zweischalig", "Außenwand zweischalig ohne Dämmung", "aussen", [1.3, 1.3, 1.3, 1.4, 1.0, 0.80, 0.60, 0.50, 0.40]),
        new("wand-holz", "Außenwand Holzrahmen oder Massivholz", "aussen", [0.50, 0.50, 0.50, 0.50, 0.50, 0.50, 0.40, 0.40, 0.30]),
        new("wand-fachwerk", "Außenwand Fachwerk mit Lehm", "aussen", Alt(1.5)),
        new("fenster-kunststoff", "Fenster Kunststoff, 2 Scheiben", "aussen", Fenster(3.0, 3.0, 3.0, 1.9, 1.5)),
        new("fenster-holz", "Fenster Holz, 2 Scheiben", "aussen", Fenster(2.7, 2.7, 2.7, 1.6, 1.5)),
        new("fenster-einfach", "Fenster Holz, 1 Scheibe", "aussen", Fenster(5.0, null, null, null, null)),
        new("fenster-alu", "Fenster Alu oder Stahl, 2 Scheiben", "aussen", Fenster(4.3, 4.3, 3.2, 1.9, 1.5)),
        new("tuer-holz", "Haustür Holz oder Kunststoff", "aussen", Immer(2.9)),
        new("tuer-metall", "Haustür Metall", "aussen", Immer(4.0)),
        new("dach-holz", "Dach Holzkonstruktion", "aussen", [2.6, 1.4, 1.4, 1.4, 0.80, 0.70, 0.50, 0.30, 0.20]),
        new("dach-massiv", "Dach massiv", "aussen", [2.1, 2.1, 2.1, 1.3, 1.3, 0.60, 0.40, 0.30, 0.20]),
        new("decke-holz", "Oberste Decke Holzbalken", "dachboden", [1.0, 1.0, 0.80, 0.70, 0.60, 0.40, 0.30, 0.30, 0.20]),
        new("decke-massiv", "Oberste Decke massiv", "dachboden", [2.1, 2.1, 2.1, 2.1, 0.60, 0.60, 0.30, 0.30, 0.20]),
        new("keller-beton", "Kellerdecke Stahlbeton", "erdreich", [1.6, 1.6, 2.3, 1.0, 1.0, 0.80, 0.60, 0.60, 0.50]),
        new("keller-holz", "Kellerdecke Holzbalken", "erdreich", [1.0, 1.0, 1.0, 0.80, 0.60, 0.60, 0.40, 0.40, 0.40]),
        new("boden-beton", "Boden auf Erdreich, Stahlbeton", "erdreich", [1.6, 1.6, 2.3, 1.2, 1.2, 0.80, 0.60, 0.60, 0.50]),
        new("eigen", "Eigener U-Wert", "aussen", [null, null, null, null, null, null, null, null, null]),
    ];

    /// <summary>Energieträger: kWh je Einheit (HeizkostenV § 9) und CO2-Äquivalent in g/kWh (Anlage 9 GModG). Fernwärme hängt vom Netz ab, darum ohne festen Wert.</summary>
    public static readonly HzEnergie[] Energien =
    [
        new("Erdgas H", "m³", 10, 240), new("Erdgas L", "m³", 9, 240), new("Heizöl EL", "l", 10, 310), new("Flüssiggas", "kg", 13, 270), new("Holzpellets", "kg", 5, 20), new("Brennholz", "kg", 4.1, 20),
        new("Strom", "kWh", 1, 560), new("Fernwärme", "kWh", 1, null),
    ];

    public static readonly FachQuelle[] Quellen =
    [
        new("Wärme durch Bauteile", "Σ(U · A · Fx) · (innen − außen)", "Wärmedurchgang; Fx aus EnEV 2007 Anlage 1, vereinfachtes Verfahren (außer Kraft, nur Überschlag)", "abgerufen 07.12.2026"),
        new("Lüftung", "0,34 · Luftwechsel · Volumen · (innen − außen)", "Luft: 1,2 kg/m³ · 1005 J/kgK ÷ 3600 ≈ 0,34 Wh/m³K", "Physik"),
        new("U-Werte nach Baujahr", "Pauschalwerte ohne nachträgliche Dämmung", "Bekanntmachung Wohngebäudebestand, BAnz AT 04.12.2020 B1, Tabellen 2 und 3", "08.10.2020"),
        new("U-Wert nach Dämmung", "1 ÷ (1 ÷ U + Dicke ÷ λ)", "Reihenschaltung der Wärmewiderstände", "Physik"),
        new("Gradtage Gt20/15", "20 − Tagesmittel, nur an Tagen unter 15 °C", "Deutscher Wetterdienst, Datensatzbeschreibung Gradtage", "abgerufen 07.12.2026"),
        new("Witterungsbereinigung", "(Verbrauch − Warmwasser) · Mittel ÷ Jahr + Warmwasser", "Faktor wie bei den Bereinigungsfaktoren Berlin (berlin.de, Daten FU Berlin)", "2006–2025"),
        new("Volles Jahr", "Verbrauch zwischen zwei Ständen gleichmäßig je Tag; ein Stand vom 31.12. gilt als Jahresende", "Rechenweg in Trendo", "T-0823k"),
        new("Warmwasser", "32 kWh je m² Wohnfläche und Jahr; Erdgas mit Brennwert-kWh · 1,11, Wärmepumpe ohne zweite Heizung · 0,30. Je Haushalt einmal abgezogen", "Heizkostenverordnung § 9 Abs. 2", "abgerufen 07.12.2026"),
        new("Heizwerte", "Gas H 10 und L 9 kWh/m³, Öl 10 kWh/l, Pellets 5 kWh/kg", "Heizkostenverordnung § 9 Abs. 3; genauer ist der Wert auf der Rechnung", "abgerufen 07.12.2026"),
        new("CO2-Äquivalent", "Gramm je kWh und Energieträger", "Gebäudemodernisierungsgesetz (früher GEG), Anlage 9", "abgerufen 07.12.2026"),
        new("Heizkörper", "Normleistung · (ΔT ÷ 49,83)^n, ΔT logarithmisch", "Normpunkt 75/65/20 °C; n steht im Datenblatt, üblich 1,3", "Herstellerangabe"),
        new("Ersparnis durch Dämmung", "0,024 · Gradtage · ΔU · A · Fx ÷ Wirkungsgrad", "Gradtagverfahren ohne Sonnen- und innere Gewinne", "Überschlag"),
    ];
}
