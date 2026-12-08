using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Sys;

namespace Trendo.Core.Spiele.Klang;

/// <summary>Ein Klang: entweder erzeugt (Art + Saat + Regler) oder eine Aufnahme (Art „datei“ mit Pfad, Prüfsumme und Lizenz).</summary>
public sealed class KlangDef
{
    public string Id { get; set; } = BizJson.NewId("k");
    public string Name { get; set; } = "Klang";
    public string Art { get; set; } = "sprung";
    /// <summary>Unterart, zum Beispiel der Untergrund bei Schritten.</summary>
    public string Sorte { get; set; } = "";
    public int Saat { get; set; } = 1;
    /// <summary>Halbtöne, −24 bis 24.</summary>
    public double Ton { get; set; }
    /// <summary>Sekunden ohne Hall.</summary>
    public double Laenge { get; set; } = 0.3;
    public double Hell { get; set; } = 50;
    public double Hart { get; set; }
    public double Hall { get; set; }
    public bool Schleife { get; set; }
    /// <summary>Lautstärke gegenüber −3 dBFS Spitze.</summary>
    public double PegelDb { get; set; }
    // nur Aufnahmen
    public string Datei { get; set; } = "";
    public string Sha { get; set; } = "";
    /// <summary>Ausschnitt in Sekunden; Bis 0 = Ende.</summary>
    public double Von { get; set; }
    public double Bis { get; set; }
    /// <summary>Überblendung an der Schleifennaht in Millisekunden.</summary>
    public double Naht { get; set; } = 30;
    public string Lizenz { get; set; } = "";
    public string Urheber { get; set; } = "";
    public string Quelle { get; set; } = "";
    public string Abruf { get; set; } = "";
}

public sealed class KlangVariante { public string Klang { get; set; } = ""; public int Gewicht { get; set; } = 1; }

/// <summary>Was das Spiel auslöst: eine von mehreren Varianten, Tonhöhe und Lautstärke zufällig in Grenzen.</summary>
public sealed class KlangEreignis
{
    public string Id { get; set; } = BizJson.NewId("e");
    public string Name { get; set; } = "Ereignis";
    public string Gruppe { get; set; } = "effekte";
    public List<KlangVariante> Varianten { get; set; } = [];
    public double TonVon { get; set; } = -1;
    public double TonBis { get; set; } = 1;
    public double LautVon { get; set; } = -2;
    public double LautBis { get; set; }
    /// <summary>1 unwichtig bis 5 sehr wichtig.</summary>
    public int Prioritaet { get; set; } = 3;
    public int Hoechstens { get; set; } = 4;
    /// <summary>aeltester, leisester oder keiner.</summary>
    public string WennVoll { get; set; } = "aeltester";
    /// <summary>Mindestabstand zwischen zwei Auslösungen in Sekunden.</summary>
    public double Abstand { get; set; }
    public bool NichtZweimal { get; set; } = true;
}

public sealed class KlangNote
{
    public string Spur { get; set; } = "";
    /// <summary>Beginn und Länge in Sechzehnteln.</summary>
    public int Start { get; set; }
    public int Laenge { get; set; } = 1;
    public int Ton { get; set; } = 60;
    public int Staerke { get; set; } = 96;
}

public sealed class KlangSpur
{
    public string Id { get; set; } = BizJson.NewId("s");
    public string Name { get; set; } = "Spur";
    public string Instrument { get; set; } = "bass";
    /// <summary>Die Spur ist zu hören, sobald die Spiellage diesen Wert erreicht.</summary>
    public int AbLage { get; set; }
    public double PegelDb { get; set; } = -6;
    /// <summary>−100 links bis 100 rechts.</summary>
    public int Seite { get; set; }
}

public sealed class KlangAbschnitt
{
    public string Id { get; set; } = BizJson.NewId("a");
    public string Name { get; set; } = "Abschnitt";
    public int Takte { get; set; } = 2;
    public int AbLage { get; set; }
    public List<KlangNote> Noten { get; set; } = [];
}

public sealed class KlangMusik
{
    public int Bpm { get; set; } = 110;
    public int Schlaege { get; set; } = 4;
    /// <summary>Wann ein Lagewechsel greift: schlag, takt oder ende.</summary>
    public string Wechsel { get; set; } = "takt";
    public List<KlangSpur> Spuren { get; set; } = [];
    public List<KlangAbschnitt> Abschnitte { get; set; } = [];
}

public sealed class KlangGruppe { public string Id { get; set; } = ""; public double PegelDb { get; set; } public bool Stumm { get; set; } }

/// <summary>Schritt im Probelauf: Lage setzen, Ereignis starten oder stoppen.</summary>
public sealed class KlangPunkt { public double Zeit { get; set; } public string Art { get; set; } = "start"; public string Ereignis { get; set; } = ""; public int Lage { get; set; } }

public sealed class KlangBuch
{
    public string Ansicht { get; set; } = "klaenge";
    public string AktivKlang { get; set; } = "";
    public string AktivEreignis { get; set; } = "";
    public string AktivAbschnitt { get; set; } = "";
    public string AktivSpur { get; set; } = "";
    public List<KlangDef> Klaenge { get; set; } = [];
    public List<KlangEreignis> Ereignisse { get; set; } = [];
    public KlangMusik Musik { get; set; } = new();
    public List<KlangGruppe> Gruppen { get; set; } = [];
    /// <summary>So weit sinkt die Musik, solange Sprache läuft.</summary>
    public double AbsenkenDb { get; set; } = -10;
    public double AbsenkenAn { get; set; } = 80;
    public double AbsenkenAb { get; set; } = 400;
    /// <summary>Stimmen insgesamt.</summary>
    public int Stimmen { get; set; } = 32;
    public double ZielLufs { get; set; } = -18;
    public List<KlangPunkt> Ablauf { get; set; } = [];
    public double Dauer { get; set; } = 20;
    public int Saat { get; set; } = 1;
    public string Notiz { get; set; } = "";
}

/// <summary>T-0824c (Etappe 0.9.141 „3D &amp; Spiele“): Dokument von „Spiel-Sound &amp; Musik“ (STUDIO-GAMEAUDIO-01). Erzeugen: <see cref="KlangErzeuger"/>, Musik: <see cref="KlangNoten"/>,
/// Mischen und Probelauf: <see cref="KlangMotor"/>, Ausgabe: <see cref="SpielklangPaket"/>.</summary>
public static class SpielKlang
{
    public const int Rate = 44100, MaxKlaenge = 200, MaxEreignisse = 200, MaxSpuren = 8, MaxAbschnitte = 12, MaxNoten = 1000, MaxPunkte = 200;

    public static readonly (string Id, string Name)[] Gruppen = [("effekte", "Effekte"), ("musik", "Musik"), ("sprache", "Sprache"), ("umgebung", "Umgebung"), ("oberflaeche", "Oberfläche"), ("summe", "Summe")];
    public static readonly (string Id, string Name)[] Voll = [("aeltester", "ältesten beenden"), ("leisester", "leisesten beenden"), ("keiner", "neuen weglassen")];
    public static readonly (string Id, string Name)[] Wechsel = [("schlag", "am nächsten Schlag"), ("takt", "am nächsten Takt"), ("ende", "am Ende des Abschnitts")];
    /// <summary>Lizenzen, mit denen ein Klang in ein Spiel darf. „Name nötig“: Urheber muss genannt sein.</summary>
    public static readonly (string Id, string Name, bool Urheber, bool Quelle)[] Lizenzen =
    [
        ("eigen", "Selbst aufgenommen", false, false), ("cc0", "CC0, gemeinfrei", false, true), ("ccby", "CC BY 4.0, Name nennen", true, true),
        ("ccbysa", "CC BY-SA 4.0, Name nennen und gleich weitergeben", true, true), ("erlaubnis", "Erlaubnis liegt schriftlich vor", true, true),
    ];
    public static readonly (double Lufs, string Name)[] Ziele = [(-14, "−14 LUFS, Musikdienste"), (-16, "−16 LUFS, Handy laut"), (-18, "−18 LUFS, Handy und tragbar"), (-23, "−23 LUFS, EBU R128 und Konsole"), (-24, "−24 LUFS, ATSC A/85 und Konsole")];

    public static readonly FachQuelle[] Quellen =
    [
        new("Lautheit messen", "K-Filter, Blöcke 400 ms, Gates −70 LUFS und −10 LU", "ITU-R BS.1770-4, EBU R128", "Verfahren im Programm, Norm 2015 und 2020"),
        new("Ziel −23 LUFS, Spitze höchstens −1 dBTP", "Programmlautheit im Rundfunk", "EBU R128", "2020"),
        new("Ziele −18 und −24 LUFS für Spiele", "Branchenwerte, keine verbindliche Norm. Maßgeblich ist die Vorgabe deiner Plattform", "Sekundärquellen, 07.12.2026", "Richtwert"),
        new("Tonhöhe", "f = 440 Hz · 2^((Note − 69) / 12)", "gleichstufige Stimmung, MIDI-Note 69 = a′", "allgemeine Formel"),
        new("Taktlänge", "Sekunden je Takt = 60 / Tempo · Schläge, auf ganze Samples gerundet", "allgemeine Formel", "fest"),
        new("Retro-Klänge", "sfxr-Verfahren, eigener Code", "nach DrPetter", "2007"),
    ];
    public const string Hinweis = "Alle erzeugten Klänge rechnet Trendo selbst, ohne fremde Aufnahmen. Du darfst sie frei verwenden.";

    public static string GruppenName(string id) => Gruppen.FirstOrDefault(g => g.Id == id).Name ?? id;
    public static KlangDef? Klang(KlangBuch b, string id) => b.Klaenge.FirstOrDefault(k => k.Id == id);
    public static KlangDef? AktiverKlang(KlangBuch b) => Klang(b, b.AktivKlang) ?? b.Klaenge.FirstOrDefault();
    public static KlangEreignis? AktivesEreignis(KlangBuch b) => b.Ereignisse.FirstOrDefault(e => e.Id == b.AktivEreignis) ?? b.Ereignisse.FirstOrDefault();
    public static KlangAbschnitt? AktiverAbschnitt(KlangBuch b) => b.Musik.Abschnitte.FirstOrDefault(a => a.Id == b.AktivAbschnitt) ?? b.Musik.Abschnitte.FirstOrDefault();
    public static KlangSpur? AktiveSpur(KlangBuch b) => b.Musik.Spuren.FirstOrDefault(s => s.Id == b.AktivSpur) ?? b.Musik.Spuren.FirstOrDefault();
    public static double Linear(double db) => Math.Pow(10, db / 20);
    public static KlangGruppe Gruppe(KlangBuch b, string id) => b.Gruppen.First(g => g.Id == id);

    // ---------------- Lesen und prüfen ----------------

    public static JsonObject Json(KlangBuch b) { GruppenErgaenzen(b); return BizJson.To(b); }
    internal static void GruppenErgaenzen(KlangBuch b) { foreach (var g in Gruppen) if (b.Gruppen.All(x => x.Id != g.Id)) b.Gruppen.Add(new() { Id = g.Id }); }

    public static KlangBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<KlangBuch>(d);
        if (b.Klaenge is null || b.Ereignisse is null || b.Musik?.Spuren is null || b.Musik.Abschnitte is null || b.Musik.Wechsel is null || b.Gruppen is null || b.Ablauf is null || b.Notiz is null || b.Ansicht is null
            || b.AktivKlang is null || b.AktivEreignis is null || b.AktivAbschnitt is null || b.AktivSpur is null
            || b.Klaenge.Any(k => k?.Id is null || k.Name is null || k.Art is null || k.Sorte is null || k.Datei is null || k.Sha is null || k.Lizenz is null || k.Urheber is null || k.Quelle is null || k.Abruf is null)
            || b.Ereignisse.Any(e => e?.Id is null || e.Name is null || e.Gruppe is null || e.WennVoll is null || e.Varianten is null || e.Varianten.Any(v => v?.Klang is null))
            || b.Musik.Spuren.Any(s => s?.Id is null || s.Name is null || s.Instrument is null) || b.Musik.Abschnitte.Any(a => a?.Id is null || a.Name is null || a.Noten is null || a.Noten.Any(n => n?.Spur is null))
            || b.Gruppen.Any(g => g?.Id is null) || b.Ablauf.Any(p => p?.Art is null || p.Ereignis is null))
            throw new BizDatenException("In diesem Klangprojekt fehlen Angaben. Trendo hat nichts überschrieben.");
        foreach (var k in b.Klaenge) k.Id = DokumentIds.Sicher(k.Id);
        foreach (var e in b.Ereignisse) { e.Id = DokumentIds.Sicher(e.Id); foreach (var v in e.Varianten) v.Klang = DokumentIds.Sicher(v.Klang); }
        foreach (var s in b.Musik.Spuren) s.Id = DokumentIds.Sicher(s.Id);
        foreach (var a in b.Musik.Abschnitte) { a.Id = DokumentIds.Sicher(a.Id); foreach (var n in a.Noten) n.Spur = DokumentIds.Sicher(n.Spur); }
        GruppenErgaenzen(b);
        if (Problem(b) is { } p) throw new BizDatenException(p + " Trendo hat nichts überschrieben.");
        return b;
    }

    static bool M(double v, double von, double bis) => v >= von && v <= bis; // NaN fällt durch

    public static string? Problem(KlangBuch b)
    {
        if (b.Klaenge.Count > MaxKlaenge) return $"Höchstens {MaxKlaenge} Klänge.";
        if (b.Ereignisse.Count > MaxEreignisse) return $"Höchstens {MaxEreignisse} Ereignisse.";
        if (b.Musik.Spuren.Count > MaxSpuren) return $"Höchstens {MaxSpuren} Spuren.";
        if (b.Musik.Abschnitte.Count > MaxAbschnitte) return $"Höchstens {MaxAbschnitte} Abschnitte.";
        if (b.Ablauf.Count > MaxPunkte) return $"Höchstens {MaxPunkte} Schritte im Probelauf.";
        if (b.Klaenge.Select(k => k.Id).Concat(b.Ereignisse.Select(e => e.Id)).Concat(b.Musik.Spuren.Select(s => s.Id)).Concat(b.Musik.Abschnitte.Select(a => a.Id)).GroupBy(x => x).Any(g => g.Count() > 1)) return "Eine Kennung kommt doppelt vor.";
        foreach (var k in b.Klaenge) if (KlangProblem(k) is { } p) return $"„{k.Name}“: {p}";
        foreach (var e in b.Ereignisse)
        {
            var w = $"„{e.Name}“: ";
            if (e.Name.Trim().Length is 0 or > 60) return "Der Name eines Ereignisses braucht 1 bis 60 Zeichen.";
            if (e.Gruppe is "musik" or "summe" || Gruppen.All(g => g.Id != e.Gruppe)) return w + "unbekannte Gruppe.";
            if (Voll.All(v => v.Id != e.WennVoll)) return w + "unbekanntes Verhalten.";
            if (!M(e.TonVon, -24, 24) || !M(e.TonBis, -24, 24) || e.TonVon > e.TonBis) return w + "Tonhöhe bitte von −24 bis 24 Halbtönen, der erste Wert nicht größer als der zweite.";
            if (!M(e.LautVon, -40, 12) || !M(e.LautBis, -40, 12) || e.LautVon > e.LautBis) return w + "Lautstärke bitte von −40 bis 12 dB, der erste Wert nicht größer als der zweite.";
            if (e.Prioritaet is < 1 or > 5) return w + "Wichtigkeit bitte 1 bis 5."; if (e.Hoechstens is < 1 or > 32) return w + "Gleichzeitig bitte 1 bis 32."; if (!M(e.Abstand, 0, 60)) return w + "Mindestabstand bitte 0 bis 60 Sekunden.";
            if (e.Varianten.Count > 32 || e.Varianten.Any(v => v.Gewicht is < 1 or > 100)) return w + "höchstens 32 Varianten mit Gewicht 1 bis 100.";
            if (e.Varianten.Any(v => Klang(b, v.Klang) is null)) return w + "eine Variante verweist auf einen fehlenden Klang.";
        }
        var m = b.Musik;
        if (m.Bpm is < 40 or > 240) return "Tempo bitte 40 bis 240."; if (m.Schlaege is < 2 or > 7) return "Schläge je Takt bitte 2 bis 7."; if (Wechsel.All(w => w.Id != m.Wechsel)) return "Unbekannter Wechsel.";
        foreach (var s in m.Spuren) if (s.Name.Trim().Length is 0 or > 60 || KlangNoten.Instrumente.All(i => i.Id != s.Instrument) || s.AbLage is < 0 or > 100 || !M(s.PegelDb, -40, 6) || s.Seite is < -100 or > 100) return $"Spur „{s.Name}“: Name, Instrument, Lage 0 bis 100, Lautstärke −40 bis 6 dB und Seite prüfen.";
        foreach (var a in m.Abschnitte)
        {
            if (a.Name.Trim().Length is 0 or > 60 || a.Takte is < 1 or > 8 || a.AbLage is < 0 or > 100) return $"Abschnitt „{a.Name}“: 1 bis 8 Takte, Lage 0 bis 100.";
            if (a.Noten.Count > MaxNoten) return $"Höchstens {MaxNoten} Noten je Abschnitt."; var n16 = a.Takte * m.Schlaege * 4;
            if (a.Noten.Any(n => n.Start < 0 || n.Start >= n16 || n.Laenge is < 1 or > 224 || n.Ton is < 12 or > 108 || n.Staerke is < 1 or > 127 || m.Spuren.All(s => s.Id != n.Spur))) return $"Abschnitt „{a.Name}“ enthält eine Note außerhalb des Rasters.";
        }
        if (b.Gruppen.Any(g => Gruppen.All(x => x.Id != g.Id) || !M(g.PegelDb, -60, 12)) || b.Gruppen.GroupBy(g => g.Id).Any(g => g.Count() > 1)) return "Mischpult: Lautstärke bitte −60 bis 12 dB.";
        if (!M(b.AbsenkenDb, -40, 0)) return "Absenken bitte 0 bis −40 dB."; if (!M(b.AbsenkenAn, 5, 2000) || !M(b.AbsenkenAb, 5, 5000)) return "Absenken: Zeiten bitte 5 bis 5000 ms.";
        if (b.Stimmen is < 4 or > 64) return "Stimmen insgesamt bitte 4 bis 64."; if (!M(b.ZielLufs, -40, -8)) return "Ziel bitte −40 bis −8 LUFS."; if (!M(b.Dauer, 1, 180)) return "Der Probelauf dauert 1 bis 180 Sekunden.";
        foreach (var p in b.Ablauf) if (!M(p.Zeit, 0, 180) || p.Art is not ("lage" or "start" or "stopp") || p.Lage is < 0 or > 100 || p.Art != "lage" && b.Ereignisse.All(e => e.Id != p.Ereignis)) return "Ein Schritt im Probelauf ist ungültig.";
        return null;
    }

    public static string? KlangProblem(KlangDef k)
    {
        if (k.Name.Trim().Length is 0 or > 60) return "Der Name braucht 1 bis 60 Zeichen.";
        if (k.Art != "datei" && KlangErzeuger.Arten.All(a => a.Id != k.Art)) return "unbekannte Klangart.";
        if (k.Art != "datei" && KlangErzeuger.Art(k.Art).Sorten is { Length: > 0 } so && so.All(s => s.Id != k.Sorte)) return "unbekannte Sorte.";
        if (!M(k.Ton, -24, 24)) return "Tonhöhe bitte −24 bis 24 Halbtöne."; if (!M(k.Hell, 0, 100) || !M(k.Hart, 0, 100) || !M(k.Hall, 0, 100)) return "Regler bitte 0 bis 100."; if (!M(k.PegelDb, -60, 24)) return "Lautstärke bitte −60 bis 24 dB.";
        if (k.Art != "datei" && !M(k.Laenge, KlangErzeuger.Art(k.Art).Min, KlangErzeuger.Art(k.Art).Max)) return $"Länge bitte {Z(KlangErzeuger.Art(k.Art).Min)} bis {Z(KlangErzeuger.Art(k.Art).Max)} Sekunden.";
        if (!M(k.Von, 0, 600) || !M(k.Bis, 0, 600) || k.Bis != 0 && k.Bis <= k.Von) return "Der Ausschnitt braucht ein Ende nach dem Anfang."; if (!M(k.Naht, 0, 1000)) return "Überblendung bitte 0 bis 1000 ms.";
        if (k.Lizenz.Length > 0 && Lizenzen.All(l => l.Id != k.Lizenz)) return "unbekannte Lizenz."; if (k.Urheber.Length > 200 || k.Quelle.Length > 500 || k.Abruf.Length > 20) return "Lizenzangaben sind zu lang.";
        return null;
    }
    static string Z(double v) => v.ToString("0.##", System.Globalization.CultureInfo.GetCultureInfo("de-DE"));

    /// <summary>Was für einen Export noch fehlt, oder null.</summary>
    public static string? LizenzFehlt(KlangDef k)
    {
        if (k.Art != "datei") return null; if (Lizenzen.FirstOrDefault(l => l.Id == k.Lizenz) is not { Id: not null } l) return "Lizenz fehlt";
        return l.Urheber && k.Urheber.Trim().Length == 0 ? "Urheber fehlt" : l.Quelle && k.Quelle.Trim().Length == 0 ? "Quelle fehlt" : null;
    }
    public static string LizenzText(KlangDef k) => k.Art != "datei" ? "selbst erzeugt, frei verwendbar" : Lizenzen.FirstOrDefault(l => l.Id == k.Lizenz).Name ?? "ohne Lizenz";

    public static string LizenzCsv(KlangBuch b) => "Klang;Lizenz;Urheber;Quelle;Abruf;Hinweis\r\n" + string.Concat(b.Klaenge.Select(k => string.Join(';', new[] { k.Name, LizenzText(k), k.Art == "datei" ? k.Urheber : "", k.Art == "datei" ? k.Quelle : "Trendo", k.Abruf, LizenzFehlt(k) ?? "" }.Select(ExportZelle.Csv)) + "\r\n"));

    // ---------------- Ändern ----------------

    public static string FreierName(IEnumerable<string> da, string name)
    {
        var s = da.ToHashSet(StringComparer.OrdinalIgnoreCase); if (!s.Contains(name)) return name; for (var i = 2; ; i++) if (!s.Contains($"{name} {i}")) return $"{name} {i}";
    }

    public static KlangDef NeuerKlang(KlangBuch b, string art, string? sorte = null, int? saat = null, string? name = null)
    {
        if (b.Klaenge.Count >= MaxKlaenge) throw new InvalidOperationException($"Höchstens {MaxKlaenge} Klänge."); var a = KlangErzeuger.Art(art);
        var k = new KlangDef { Art = art, Sorte = sorte ?? (a.Sorten.Length > 0 ? a.Sorten[0].Id : ""), Saat = saat ?? b.Klaenge.Count + 1, Laenge = a.Standard, Schleife = a.Schleife };
        k.Name = FreierName(b.Klaenge.Select(x => x.Name), name ?? (a.Sorten.FirstOrDefault(s => s.Id == k.Sorte).Name is { } sn ? $"{a.Name} {sn}" : a.Name)); b.Klaenge.Add(k); b.AktivKlang = k.Id; return k;
    }

    /// <summary>Aus einem Klang mehrere Geschwister mit fester Saat: gleiche Art, Regler leicht verändert. Gleiche Saat gibt dieselben Varianten.</summary>
    public static List<KlangDef> Varianten(KlangBuch b, KlangDef k, int anzahl, int saat)
    {
        if (anzahl is < 1 or > 16) throw new ArgumentException("Bitte 1 bis 16 Varianten."); if (k.Art == "datei") throw new InvalidOperationException("Varianten gibt es nur von erzeugten Klängen."); if (b.Klaenge.Count + anzahl > MaxKlaenge) throw new InvalidOperationException($"Höchstens {MaxKlaenge} Klänge.");
        var r = new Random(saat); var neu = new List<KlangDef>(); var art = KlangErzeuger.Art(k.Art); double W(double s) => (r.NextDouble() * 2 - 1) * s;
        for (var i = 0; i < anzahl; i++)
        {
            var v = BizJson.Clone(k); v.Id = BizJson.NewId("k"); v.Name = FreierName(b.Klaenge.Select(x => x.Name), k.Name); v.Ton = Math.Round(Math.Clamp(k.Ton + W(1.5), -24, 24), 2); v.Hell = Math.Round(Math.Clamp(k.Hell + W(10), 0, 100));
            // Retro-Klänge würfelt die Saat ganz neu; dort bleibt sie gleich, damit die Variante erkennbar dieselbe Münze bleibt
            if (!art.Retro) v.Saat = r.Next(1, 100000); v.Laenge = Math.Round(Math.Clamp(k.Laenge * (1 + W(0.12)), art.Min, art.Max), 3); neu.Add(v); b.Klaenge.Add(v);
        }
        return neu;
    }

    public static KlangEreignis NeuesEreignis(KlangBuch b, string name, string gruppe, IEnumerable<string> klaenge)
    {
        if (b.Ereignisse.Count >= MaxEreignisse) throw new InvalidOperationException($"Höchstens {MaxEreignisse} Ereignisse.");
        var e = new KlangEreignis { Name = FreierName(b.Ereignisse.Select(x => x.Name), name), Gruppe = gruppe, Varianten = [.. klaenge.Select(k => new KlangVariante { Klang = k })] }; b.Ereignisse.Add(e); b.AktivEreignis = e.Id; return e;
    }

    public static void KlangWeg(KlangBuch b, string id) { b.Klaenge.RemoveAll(k => k.Id == id); foreach (var e in b.Ereignisse) e.Varianten.RemoveAll(v => v.Klang == id); if (b.AktivKlang == id) b.AktivKlang = ""; }
    public static void EreignisWeg(KlangBuch b, string id) { b.Ereignisse.RemoveAll(e => e.Id == id); b.Ablauf.RemoveAll(p => p.Art != "lage" && p.Ereignis == id); if (b.AktivEreignis == id) b.AktivEreignis = ""; }
    public static void SpurWeg(KlangBuch b, string id) { b.Musik.Spuren.RemoveAll(s => s.Id == id); foreach (var a in b.Musik.Abschnitte) a.Noten.RemoveAll(n => n.Spur == id); if (b.AktivSpur == id) b.AktivSpur = ""; }

    /// <summary>Note an dieser Stelle setzen oder wegnehmen.</summary>
    public static void Umschalten(KlangAbschnitt a, string spur, int ton, int start, int laenge)
    {
        if (a.Noten.FirstOrDefault(n => n.Spur == spur && n.Ton == ton && start >= n.Start && start < n.Start + n.Laenge) is { } da) a.Noten.Remove(da); else a.Noten.Add(new() { Spur = spur, Ton = ton, Start = start, Laenge = laenge });
    }

    /// <summary>Takte oder Schläge ändern: Noten, die nicht mehr ins Raster passen, fallen weg. Liefert ihre Zahl.</summary>
    public static int Kuerzen(KlangBuch b) => b.Musik.Abschnitte.Sum(a => a.Noten.RemoveAll(n => n.Start >= a.Takte * b.Musik.Schlaege * 4));

    // ---------------- Beispiel ----------------

    public static KlangBuch BeispielBuch()
    {
        var b = new KlangBuch { Saat = 7 }; string K(string art, string? sorte, int saat, string? name = null) => NeuerKlang(b, art, sorte, saat, name).Id;
        var sprung = K("sprung", null, 3); NeuesEreignis(b, "Sprung", "effekte", [sprung]);
        var muenze = K("muenze", null, 5); NeuesEreignis(b, "Münze", "effekte", [muenze]).Hoechstens = 6;
        var schritte = Enumerable.Range(1, 4).Select(i => K("schritte", "holz", i, "Schritt Holz")).ToList(); var s = NeuesEreignis(b, "Schritte", "effekte", schritte); (s.Prioritaet, s.Hoechstens, s.Abstand) = (2, 2, 0.15);
        var treffer = Enumerable.Range(1, 3).Select(i => K("treffer", "metall", i, "Treffer Metall")).ToList(); NeuesEreignis(b, "Treffer", "effekte", treffer).Prioritaet = 4;
        NeuesEreignis(b, "Tür", "effekte", [K("tuer", "knarren", 2)]);
        var w = NeuesEreignis(b, "Wind", "umgebung", [K("wind", null, 4)]); (w.Hoechstens, w.TonVon, w.TonBis, w.LautVon, w.LautBis, w.Prioritaet) = (1, 0, 0, -14, -14, 1);
        var an = NeuesEreignis(b, "Ansage", "sprache", [K("glocke", null, 1, "Ansage Platzhalter")]); (an.Hoechstens, an.Prioritaet, an.TonVon, an.TonBis) = (1, 5, 0, 0); Klang(b, an.Varianten[0].Klang)!.Laenge = 2;
        NeuesEreignis(b, "Menü", "oberflaeche", [K("auswahl", null, 2, "Menü")]);
        KlangNoten.Beispiel(b.Musik);
        b.Ablauf = [new() { Zeit = 0, Art = "lage", Lage = 10 }, new() { Zeit = 0, Ereignis = w.Id }, new() { Zeit = 2, Ereignis = s.Id }, new() { Zeit = 2.5, Ereignis = s.Id }, new() { Zeit = 3, Ereignis = b.Ereignisse[0].Id }, new() { Zeit = 3.6, Ereignis = b.Ereignisse[1].Id },
            new() { Zeit = 5, Art = "lage", Lage = 50 }, new() { Zeit = 9, Art = "lage", Lage = 90 }, new() { Zeit = 10.4, Ereignis = b.Ereignisse[3].Id }, new() { Zeit = 11, Ereignis = b.Ereignisse[3].Id }, new() { Zeit = 13, Ereignis = an.Id }, new() { Zeit = 16, Art = "lage", Lage = 10 }];
        b.AktivKlang = sprung; b.AktivEreignis = s.Id; return b;
    }
}
