using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Trendo.Core.Business;

namespace Trendo.Core.Spiele.Pixel;

/// <summary>Ein Pixel-Bild (Figur, Gegenstand oder Kachel): Einzelbilder aus Ebenen, ein Zeichen je Bildpunkt (<see cref="PixelSpiel.Zeichen"/>, „.“ = durchsichtig).</summary>
public sealed class PixelBild
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int W { get; set; } = 16;
    public int H { get; set; } = 16;
    /// <summary>Bilder je Sekunde (0 bis 30).</summary>
    public int Fps { get; set; } = 6;
    public List<PixelEbene> Ebenen { get; set; } = [];
    /// <summary>Je Einzelbild eine Zeichenkette je Ebene (unten zuerst), jede genau W × H Zeichen lang.</summary>
    public List<List<string>> Bilder { get; set; } = [];
    /// <summary>Herkunft und Lizenz; leer = selbst gezeichnet.</summary>
    public string Herkunft { get; set; } = "";

    /// <summary>Alle sichtbaren Ebenen eines Einzelbilds übereinander.</summary>
    public string Zusammen(int bild)
    {
        var o = new char[W * H]; Array.Fill(o, '.');
        var eb = Bilder[Math.Clamp(bild, 0, Bilder.Count - 1)];
        for (var e = 0; e < eb.Count; e++)
            if (e >= Ebenen.Count || Ebenen[e].Sichtbar)
                for (var i = 0; i < o.Length; i++) if (eb[e][i] != '.') o[i] = eb[e][i];
        return new(o);
    }
    public static PixelBild Leer(string id, string name, int w, int h) => new()
    { Id = id, Name = name, W = w, H = h, Ebenen = [new() { Name = "Ebene 1" }], Bilder = [[new string('.', w * h)]] };
}

public sealed class PixelEbene { public string Name { get; set; } = ""; public bool Sichtbar { get; set; } = true; }

/// <summary>Baustein der Karte. Art: frei, fest, einweg (nur von oben fest), gefahr.</summary>
public sealed class PixelKachel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Zeichen auf der Karte.</summary>
    public string Z { get; set; } = "";
    public string Bild { get; set; } = "";
    public string Art { get; set; } = "frei";
}

/// <summary>Figur oder Gegenstand mit Verhalten. Tempo in Bildpunkten je Sekunde.</summary>
public sealed class PixelArt
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Bild { get; set; } = "";
    public string Verhalten { get; set; } = "steht";
    public int Tempo { get; set; } = 30;
    public int Leben { get; set; } = 1;
    /// <summary>Versperrt den Weg (nur bei Verhalten „steht“).</summary>
    public bool Fest { get; set; }
    /// <summary>Art, die verschossen wird (leer = schießt nicht).</summary>
    public string Feuert { get; set; } = "";
    /// <summary>Pause zwischen zwei Schüssen in Zehntelsekunden.</summary>
    public int Takt { get; set; } = 20;
    /// <summary>Aus einem eingelesenen Mod. Den Namen bekommt die KI nicht zu sehen.</summary>
    public bool Fremd { get; set; }
}

public sealed class PixelObjekt { public string Art { get; set; } = ""; public int X { get; set; } public int Y { get; set; } }

public sealed class PixelLevel
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Zeilen der Karte, ein Zeichen je Kachel („.“ = leer). Hinten wird nur gemalt, Boden trägt und versperrt.</summary>
    public List<string> Hinten { get; set; } = [];
    public List<string> Boden { get; set; } = [];
    /// <summary>Zeichen der Hintergrundfarbe.</summary>
    public string Himmel { get; set; } = "0";
    public int StartX { get; set; } = 1;
    public int StartY { get; set; } = 1;
    public List<PixelObjekt> Objekte { get; set; } = [];
    [JsonIgnore] public int W => Boden.Count == 0 ? 0 : Boden[0].Length;
    [JsonIgnore] public int H => Boden.Count;
}

public sealed class PixelSpieler
{
    public string Bild { get; set; } = "";
    public string BildLauf { get; set; } = "";
    public string BildSprung { get; set; } = "";
    /// <summary>Bildpunkte je Sekunde.</summary>
    public int Tempo { get; set; } = 90;
    /// <summary>Sprunghöhe in Bildpunkten (nur Seitenansicht).</summary>
    public int Sprung { get; set; } = 52;
    public int Leben { get; set; } = 3;
    /// <summary>Art, die der Spieler verschießt (leer = kein Schuss).</summary>
    public string Schuss { get; set; } = "";
    /// <summary>Pause zwischen zwei Schüssen in Zehntelsekunden.</summary>
    public int Takt { get; set; } = 3;
}

public sealed class PixelTat { public string Was { get; set; } = "punkte"; public int N { get; set; } = 1; public string Art { get; set; } = ""; public string Text { get; set; } = ""; }

/// <summary>Spielregel: Wenn … (und der Spieler hat …) dann …</summary>
public sealed class PixelRegel
{
    public string Id { get; set; } = "";
    public string Wenn { get; set; } = "beruehrt";
    public string Art { get; set; } = "";
    public int N { get; set; } = 1;
    public string UndArt { get; set; } = "";
    public int UndN { get; set; } = 1;
    public List<PixelTat> Dann { get; set; } = [];
}

/// <summary>T-0824a: ganzes Pixel-Spiel als Daten. Einzige Quelle für Studio, HTML-Datei und Godot-Projekt (siehe <see cref="PixelBau"/>).</summary>
public sealed class PixelSpiel
{
    /// <summary>Zeichen für Farben und Kacheln: „.“ ist leer, danach 62 Plätze.</summary>
    public const string Zeichen = ".0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    public const int MaxFarben = 48, MaxBilder = 120, MaxEinzelbilder = 16, MaxEbenen = 8, MaxKacheln = 62, MaxArten = 60, MaxRegeln = 100, MaxTaten = 6, MaxLevel = 20,
        MaxBreite = 200, MaxHoehe = 200, MinBreite = 20, MinHoehe = 12, MaxObjekte = 250, MaxFelder = 12_000;
    public static readonly int[] Groessen = [8, 16, 24, 32];

    public int V { get; set; } = 1;
    /// <summary>Feste Kennung des Spiels, damit Mods wissen, wozu sie gehören.</summary>
    public string Kennung { get; set; } = "";
    public string Name { get; set; } = "Mein Pixel-Spiel";
    /// <summary>seite, oben oder weltraum.</summary>
    public string Ansicht { get; set; } = "seite";
    public List<string> Farben { get; set; } = [];
    public List<PixelBild> Bilder { get; set; } = [];
    public List<PixelKachel> Kacheln { get; set; } = [];
    public List<PixelArt> Arten { get; set; } = [];
    public List<PixelRegel> Regeln { get; set; } = [];
    public List<PixelLevel> Level { get; set; } = [];
    public PixelSpieler Spieler { get; set; } = new();
    public PixelTon Ton { get; set; } = new();
    /// <summary>T-0825i: Die HTML-Datei meldet Punkte an den Spiele-Server. Aus steht nicht in der Datei, alte Spiele behalten so ihre Prüfsumme.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Bestenliste { get; set; }

    public static readonly (string Id, string Name)[] Ansichten = [("seite", "Von der Seite"), ("oben", "Von oben"), ("weltraum", "Weltraum, läuft von selbst")];
    public static readonly (string Id, string Name)[] KachelArten = [("frei", "Frei, nur Bild"), ("fest", "Fest, versperrt"), ("einweg", "Nur von oben fest"), ("gefahr", "Gefahr, kostet Leben")];
    public static readonly (string Id, string Name)[] Verhalten =
        [("steht", "Steht still"), ("laeuft", "Läuft hin und her"), ("fliegt", "Fliegt hin und her"), ("schwebt", "Schwebt auf und ab"), ("verfolgt", "Verfolgt den Spieler"),
         ("faellt", "Fällt nach unten"), ("wellen", "Kommt in Schlangenlinien"), ("boss", "Boss, bleibt oben im Bild"), ("schuss", "Ist ein Schuss")];
    /// <summary>Auslöser. Mit: braucht eine Art, Zahl: braucht eine Zahl.</summary>
    public static readonly (string Id, string Name, bool Mit, bool Zahl)[] Ausloeser =
        [("start", "das Level beginnt", false, false), ("beruehrt", "der Spieler berührt", true, false), ("springt", "der Spieler springt auf", true, false),
         ("trifft", "ein Schuss trifft", true, false), ("punkte", "der Spieler so viele Punkte hat:", false, true), ("alleweg", "alle weg sind:", true, false),
         ("zeit", "so viele Sekunden vorbei sind:", false, true), ("takt", "immer nach so vielen Sekunden:", false, true), ("taste", "die Taste B gedrückt wird", false, false),
         ("besiegt", "besiegt ist:", true, false)];
    /// <summary>Folgen. Objekt: braucht eine beteiligte Figur.</summary>
    public static readonly (string Id, string Name, bool Mit, bool Zahl, bool Objekt)[] Taten =
        [("weg", "verschwindet es", false, false, true), ("sammeln", "wird es eingesammelt", false, false, true), ("punkte", "gibt es Punkte", false, true, false),
         ("leben", "ändern sich die Leben um", false, true, false), ("treffer", "verliert der Spieler Leben", false, true, false), ("zurueck", "geht es zurück zum Startpunkt", false, false, false),
         ("speichern", "ist hier der neue Startpunkt", false, false, false), ("hoch", "fliegt der Spieler hoch (Bildpunkte)", false, true, false), ("schaden", "verliert es Leben", false, true, true),
         ("entfernen", "verschwinden alle", true, false, false), ("erzeugen", "erscheint", true, false, false), ("text", "steht da", false, false, false),
         ("weiter", "kommt das nächste Level", false, false, false), ("gewonnen", "ist das Spiel gewonnen", false, false, false), ("verloren", "ist das Spiel verloren", false, false, false),
         ("verbrauchen", "werden verbraucht", true, true, false)];

    public JsonObject Json() => BizJson.To(this);
    public static PixelSpiel Aus(JsonNode? n) => BizJson.From<PixelSpiel>(n);
    public PixelSpiel Kopie() => BizJson.Clone(this);
    /// <summary>Prüfsumme über den ganzen Inhalt.</summary>
    public string Summe() => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Json().ToJsonString())));

    /// <summary>Prüfsumme ohne Ton und Bestenliste: Beide ändern den Spielverlauf nie.</summary>
    public string SpielSumme() { var j = Json(); j.Remove("ton"); j.Remove("bestenliste"); return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(j.ToJsonString()))); }

    public PixelBild? BildOf(string id) => Bilder.FirstOrDefault(b => b.Id == id);
    public PixelArt? ArtOf(string id) => Arten.FirstOrDefault(a => a.Id == id);
    public string ArtName(string id) => ArtOf(id)?.Name ?? "?";
    /// <summary>Name einer Figur, wie ihn die KI sieht.</summary>
    public string KiName(PixelArt a) => a.Fremd ? $"Figur {Arten.IndexOf(a) + 1}" : a.Name;
    /// <summary>Kopie ohne Namen aus eingelesenen Mods und ohne Texte im Spiel.</summary>
    public PixelSpiel FuerKi()
    {
        var s = Kopie(); foreach (var a in s.Arten) a.Name = s.KiName(a);
        foreach (var t in s.Regeln.SelectMany(r => r.Dann)) if (t.Was == "text") t.Text = "…";
        return s;
    }
    public char NeuesZeichen()
    {
        foreach (var c in Zeichen.AsSpan(1)) if (Kacheln.All(k => k.Z != c.ToString())) return c;
        throw new ArgumentException($"Mehr als {MaxKacheln} Kacheln gehen nicht.");
    }

    /// <summary>Regel als ganzer Satz, so wie sie im Studio und in Mod-Vergleichen steht.</summary>
    public string RegelText(PixelRegel r)
    {
        var f = $"„{ArtName(r.Art)}“";
        var satz = "Wenn " + r.Wenn switch
        {
            "beruehrt" => $"der Spieler {f} berührt", "springt" => $"der Spieler auf {f} springt", "trifft" => $"ein Schuss {f} trifft", "alleweg" => $"alle {f} weg sind", "besiegt" => $"{f} besiegt ist",
            "punkte" => r.N == 1 ? "der Spieler 1 Punkt hat" : $"der Spieler {r.N} Punkte hat", "zeit" => r.N == 1 ? "1 Sekunde vorbei ist" : $"{r.N} Sekunden vorbei sind", "takt" => r.N == 1 ? "wieder 1 Sekunde vorbei ist" : $"wieder {r.N} Sekunden vorbei sind",
            _ => Ausloeser.FirstOrDefault(x => x.Id == r.Wenn).Name,
        };
        if (r.UndArt != "") satz += $" und der Spieler {r.UndN} × „{ArtName(r.UndArt)}“ hat";
        var t = r.Dann.Select(TatText).ToList();
        satz += ", dann " + (t.Count > 1 ? string.Join(", ", t.Take(t.Count - 1)) + " und " + t[^1] : t.FirstOrDefault());
        return satz.EndsWith(".“", StringComparison.Ordinal) || satz.EndsWith("!“", StringComparison.Ordinal) || satz.EndsWith("?“", StringComparison.Ordinal) ? satz : satz + ".";
    }
    public string TatText(PixelTat t)
    {
        var d = Taten.FirstOrDefault(x => x.Id == t.Was);
        return t.Was switch
        {
            "text" => $"steht da „{t.Text}“",
            "punkte" => t.N == 1 ? "gibt es 1 Punkt" : $"gibt es {t.N} Punkte",
            "treffer" => t.N == 1 ? "verliert der Spieler 1 Leben" : $"verliert der Spieler {t.N} Leben",
            "schaden" => t.N == 1 ? "verliert es 1 Leben" : $"verliert es {t.N} Leben",
            "leben" => t.N >= 0 ? $"bekommt der Spieler {t.N} Leben" : $"verliert der Spieler sofort {-t.N} Leben",
            "hoch" => $"fliegt der Spieler {t.N} Bildpunkte hoch",
            "verbrauchen" => $"werden {t.N} × „{ArtName(t.Art)}“ verbraucht",
            _ => d.Name + (d.Mit ? $" „{ArtName(t.Art)}“" : ""),
        };
    }

    static bool Hex(string s) => s is { Length: 7 } && s[0] == '#' && s.AsSpan(1).IndexOfAnyExcept("0123456789abcdefABCDEF") < 0;
    static bool IdOk(string? s) => s is { Length: > 0 and <= 40 } && s.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_');
    static string? Doppelt(IEnumerable<string> ids, string was) => ids.GroupBy(x => x).FirstOrDefault(g => g.Count() > 1) is { } g ? $"{was} „{g.Key}“ gibt es doppelt." : null;

    /// <summary>Erster Fehler in Alltagswörtern oder null. Läuft vor jedem Spielen, Speichern, Einlesen und Export – auch für fremde Dateien.</summary>
    public string? Problem()
    {
        if (Farben is null || Bilder is null || Kacheln is null || Arten is null || Regeln is null || Level is null || Spieler is null || Ton is null) return "Dem Spiel fehlen Teile.";
        if (V != 1) return "Dieses Spiel stammt aus einer anderen Version von Trendo.";
        if (!IdOk(Kennung)) return "Die Kennung des Spiels fehlt.";
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 60) return "Der Name des Spiels darf 1 bis 60 Zeichen haben.";
        if (Ansichten.All(a => a.Id != Ansicht)) return "Die Ansicht des Spiels ist unbekannt.";
        if (Farben.Count is < 1 or > MaxFarben) return $"Die Palette braucht 1 bis {MaxFarben} Farben.";
        if (Farben.FirstOrDefault(f => !Hex(f)) is { } falsch) return $"„{falsch}“ ist keine Farbe wie #C9A24B.";
        if (Bilder.Count is < 1 or > MaxBilder) return $"Ein Spiel hat 1 bis {MaxBilder} Bilder.";
        if (Kacheln.Count > MaxKacheln) return $"Mehr als {MaxKacheln} Kacheln gehen nicht.";
        if (Arten.Count > MaxArten) return $"Mehr als {MaxArten} Figuren und Gegenstände gehen nicht.";
        if (Regeln.Count > MaxRegeln) return $"Mehr als {MaxRegeln} Regeln gehen nicht.";
        if (Level.Count is < 1 or > MaxLevel) return $"Ein Spiel hat 1 bis {MaxLevel} Level.";
        if (Bilder.Any(x => x is null) || Kacheln.Any(x => x is null) || Arten.Any(x => x is null) || Regeln.Any(x => x is null) || Level.Any(x => x is null)) return "Dem Spiel fehlen Teile.";
        if (Bilder.Select(b => b.Id).Concat(Kacheln.Select(b => b.Id)).Concat(Arten.Select(b => b.Id)).Concat(Regeln.Select(b => b.Id)).Concat(Level.Select(b => b.Id)).Any(i => !IdOk(i)))
            return "Eine Kennung im Spiel ist ungültig.";
        if ((Doppelt(Bilder.Select(b => b.Id), "Das Bild") ?? Doppelt(Kacheln.Select(b => b.Id), "Die Kachel") ?? Doppelt(Kacheln.Select(b => b.Z ?? ""), "Das Kachelzeichen") ??
             Doppelt(Arten.Select(b => b.Id), "Die Figur") ?? Doppelt(Regeln.Select(b => b.Id), "Die Regel") ?? Doppelt(Level.Select(b => b.Id), "Das Level")) is { } dop) return dop;
        foreach (var b in Bilder) if (BildProblem(b) is { } p) return p;
        foreach (var k in Kacheln)
        {
            if (k.Z is not { Length: 1 } || Zeichen.IndexOf(k.Z[0]) < 1) return $"Die Kachel „{k.Name}“ hat kein gültiges Zeichen.";
            if (NameFalsch(k.Name)) return "Eine Kachel braucht einen Namen mit höchstens 40 Zeichen.";
            if (BildOf(k.Bild) is not { } kb) return $"Der Kachel „{k.Name}“ fehlt das Bild.";
            if (kb.W != 16 || kb.H != 16) return $"Die Kachel „{k.Name}“ braucht ein Bild mit 16 × 16 Bildpunkten.";
            if (KachelArten.All(a => a.Id != k.Art)) return $"Die Kachel „{k.Name}“ hat eine unbekannte Eigenschaft.";
        }
        foreach (var a in Arten)
        {
            if (NameFalsch(a.Name)) return "Jede Figur braucht einen Namen mit höchstens 40 Zeichen.";
            if (BildOf(a.Bild) is null) return $"„{a.Name}“ hat noch kein Bild.";
            if (Verhalten.All(v => v.Id != a.Verhalten)) return $"„{a.Name}“ hat ein unbekanntes Verhalten.";
            if (a.Tempo is < 0 or > 240) return $"Das Tempo von „{a.Name}“ geht von 0 bis 240.";
            if (a.Leben is < 1 or > 99) return $"„{a.Name}“ kann 1 bis 99 Leben haben.";
            if (a.Takt is < 2 or > 600) return $"Die Schusspause von „{a.Name}“ geht von 0,2 bis 60 Sekunden.";
            if (a.Fest && a.Verhalten != "steht") return $"„{a.Name}“ kann nur versperren, wenn es stillsteht.";
            if (a.Feuert is null || a.Feuert != "" && ArtOf(a.Feuert) is not { Verhalten: "schuss" }) return $"„{a.Name}“ verschießt etwas, das kein Schuss ist.";
        }
        var s = Spieler;
        if (BildOf(s.Bild) is null) return "Die Spielfigur hat noch kein Bild.";
        if (s.BildLauf is null || s.BildSprung is null || s.BildLauf != "" && BildOf(s.BildLauf) is null || s.BildSprung != "" && BildOf(s.BildSprung) is null) return "Ein Bild der Spielfigur fehlt.";
        if (s.Tempo is < 10 or > 240) return "Das Tempo der Spielfigur geht von 10 bis 240.";
        if (s.Sprung is < 8 or > 160) return "Die Sprunghöhe der Spielfigur geht von 8 bis 160 Bildpunkten.";
        if (s.Leben is < 1 or > 9) return "Die Spielfigur hat 1 bis 9 Leben.";
        if (s.Takt is < 1 or > 100) return "Die Schusspause der Spielfigur geht von 0,1 bis 10 Sekunden.";
        if (s.Schuss is null || s.Schuss != "" && ArtOf(s.Schuss) is not { Verhalten: "schuss" }) return "Die Spielfigur verschießt etwas, das kein Schuss ist.";
        foreach (var r in Regeln) if (RegelProblem(r) is { } p) return p;
        var kz = Kacheln.Select(k => k.Z[0]).Append('.').ToHashSet();
        foreach (var l in Level)
        {
            if (NameFalsch(l.Name)) return "Jedes Level braucht einen Namen mit höchstens 40 Zeichen.";
            if (l.Boden is null || l.Hinten is null || l.Objekte is null || l.Boden.Any(z => z is null) || l.Hinten.Any(z => z is null) || l.Objekte.Any(o => o is null)) return $"Dem Level „{l.Name}“ fehlen Teile.";
            if (l.W is < MinBreite or > MaxBreite || l.H is < MinHoehe or > MaxHoehe || l.W * l.H > MaxFelder) return $"„{l.Name}“: {MinBreite} bis {MaxBreite} Felder breit, {MinHoehe} bis {MaxHoehe} hoch und höchstens {MaxFelder} Felder.";
            if (Ansicht == "weltraum" && l.W != MinBreite) return $"„{l.Name}“: Im Weltraum ist jedes Level genau {MinBreite} Felder breit.";
            if (l.Boden.Any(z => z.Length != l.W) || l.Hinten.Count != l.H || l.Hinten.Any(z => z.Length != l.W)) return $"Die Karte „{l.Name}“ ist nicht rechteckig.";
            if (l.Boden.Concat(l.Hinten).Any(z => z.Any(c => !kz.Contains(c)))) return $"Auf der Karte „{l.Name}“ liegt eine Kachel, die es nicht gibt.";
            if (l.Himmel is not { Length: 1 } || Zeichen.IndexOf(l.Himmel[0]) is var hi && (hi < 1 || hi > Farben.Count)) return $"Die Hintergrundfarbe von „{l.Name}“ fehlt in der Palette.";
            if (l.StartX < 0 || l.StartX >= l.W || l.StartY < 0 || l.StartY >= l.H) return $"Der Start von „{l.Name}“ liegt neben der Karte.";
            if (l.Objekte.Count > MaxObjekte) return $"„{l.Name}“ hat mehr als {MaxObjekte} Figuren und Gegenstände.";
            foreach (var o in l.Objekte)
            {
                if (ArtOf(o.Art) is null) return $"In „{l.Name}“ steht eine Figur, die es nicht mehr gibt.";
                if (o.X < 0 || o.X >= l.W || o.Y < 0 || o.Y >= l.H) return $"In „{l.Name}“ steht eine Figur neben der Karte.";
            }
        }
        return Ton.Problem();
    }
    static bool NameFalsch(string? n) => string.IsNullOrWhiteSpace(n) || n.Length > 40;

    /// <summary>Prüft ein einzelnes Bild (auch aus fremden Dateien).</summary>
    public string? BildProblem(PixelBild b)
    {
        if (NameFalsch(b.Name)) return "Jedes Bild braucht einen Namen mit höchstens 40 Zeichen.";
        if (!Groessen.Contains(b.W) || !Groessen.Contains(b.H)) return $"„{b.Name}“: Seitenlängen 8, 16, 24 oder 32 Bildpunkte.";
        if (b.Fps is < 0 or > 30) return $"„{b.Name}“ kann 0 bis 30 Bilder je Sekunde zeigen.";
        if (b.Herkunft is null || b.Herkunft.Length > 200) return $"„{b.Name}“: Die Herkunft darf höchstens 200 Zeichen haben.";
        if (b.Ebenen is null || b.Bilder is null || b.Ebenen.Count is < 1 or > MaxEbenen || b.Ebenen.Any(e => e is null || NameFalsch(e.Name))) return $"„{b.Name}“ braucht 1 bis {MaxEbenen} benannte Ebenen.";
        if (b.Bilder.Count is < 1 or > MaxEinzelbilder) return $"„{b.Name}“ braucht 1 bis {MaxEinzelbilder} Einzelbilder.";
        foreach (var f in b.Bilder)
        {
            if (f is null || f.Count != b.Ebenen.Count) return $"„{b.Name}“: Einem Einzelbild fehlen Ebenen.";
            foreach (var e in f)
            {
                if (e is null || e.Length != b.W * b.H) return $"„{b.Name}“: Eine Ebene hat die falsche Größe.";
                foreach (var c in e) if (Zeichen.IndexOf(c) is var i && (i < 0 || i > Farben.Count)) return $"„{b.Name}“ nutzt eine Farbe, die nicht in der Palette ist.";
            }
        }
        return null;
    }

    /// <summary>Prüft eine Regel (auch von der KI oder aus einem Mod).</summary>
    public string? RegelProblem(PixelRegel r)
    {
        var a = Ausloeser.FirstOrDefault(x => x.Id == r.Wenn);
        if (a.Id is null) return "Eine Regel hat einen unbekannten Auslöser.";
        if (a.Mit && ArtOf(r.Art) is null) return $"Regel „Wenn {a.Name} …“: Bitte eine Figur wählen.";
        if (a.Zahl && r.N is < 1 or > 9999) return $"Regel „Wenn {a.Name} …“: Die Zahl geht von 1 bis 9999.";
        if (r.Wenn == "springt" && Ansicht != "seite") return "Auf Figuren springen geht nur in der Ansicht von der Seite.";
        if (r.UndArt is null || r.UndArt != "" && ArtOf(r.UndArt) is null) return "Eine Regel fragt nach einem Gegenstand, den es nicht gibt.";
        if (r.UndArt != "" && r.UndN is < 1 or > 999) return "Eine Regel fragt nach 1 bis 999 Gegenständen.";
        if (r.Dann is null || r.Dann.Count is < 1 or > MaxTaten || r.Dann.Any(t => t is null)) return $"Jede Regel braucht 1 bis {MaxTaten} Folgen.";
        var mitObjekt = r.Wenn is "beruehrt" or "springt" or "trifft";
        foreach (var t in r.Dann)
        {
            var d = Taten.FirstOrDefault(x => x.Id == t.Was);
            if (d.Id is null) return "Eine Regel hat eine unbekannte Folge.";
            if (d.Objekt && !mitObjekt) return $"Die Folge „{d.Name}“ geht nur bei berühren, draufspringen oder Schuss.";
            if (d.Mit && ArtOf(t.Art) is null) return $"Folge „{d.Name}“: Bitte eine Figur wählen.";
            if (d.Zahl && (t.Was == "leben" ? t.N is < -9 or > 9 or 0 : t.N < 1 || t.N > (t.Was == "punkte" ? 9999 : t.Was == "hoch" ? 160 : 99))) return $"Folge „{d.Name}“: Die Zahl passt nicht.";
            if (t.Was == "text" && (string.IsNullOrWhiteSpace(t.Text) || t.Text.Length > 90)) return "Ein Text im Spiel hat 1 bis 90 Zeichen.";
        }
        return null;
    }

    /// <summary>Hinweise, die das Spielen nicht verhindern.</summary>
    public List<string> Hinweise()
    {
        var h = new List<string>();
        if (!Regeln.Any(r => r.Dann.Any(t => t.Was is "weiter" or "gewonnen"))) h.Add("Es gibt noch kein Ziel: Keine Regel führt zum nächsten Level oder zum Sieg.");
        foreach (var a in Arten.Where(a => a.Verhalten != "schuss" && Regeln.All(r => r.Art != a.Id && r.UndArt != a.Id)))
            if (!a.Fest && Level.Any(l => l.Objekte.Any(o => o.Art == a.Id))) h.Add($"„{a.Name}“ kommt in keiner Regel vor und tut nichts.");
        foreach (var l in Level)
            if (Kacheln.FirstOrDefault(k => k.Z[0] == l.Boden[l.StartY][l.StartX]) is { Art: "fest" or "gefahr" }) h.Add($"Der Start von „{l.Name}“ liegt auf einer festen oder gefährlichen Kachel.");
        return h;
    }
}
