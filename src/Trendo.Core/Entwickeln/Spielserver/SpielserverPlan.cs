using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Entwickeln.Spielserver;

/// <summary>Ablage: Unter diesem Namen liegen die Punkte auf der Platte. Er bleibt, wenn sich die Kennung ändert. Leer heißt: wie die Kennung.</summary>
public sealed class GsListe { public string Id { get; set; } = "punkte"; public string Ablage { get; set; } = ""; public string Name { get; set; } = "Punkte"; public bool Hoeher { get; set; } = true; public string Modus { get; set; } = "best"; public long Min { get; set; } public long Max { get; set; } = 100_000; public double JeSekunde { get; set; } public double MinSekunden { get; set; } }

/// <summary>T-0825c: Dokument von „Spiele-Server &amp; Bestenlisten“. Schlüssel und Spielerdaten stehen nie darin.</summary>
public sealed class GsBuch
{
    public int V { get; set; } = 1; public string Name { get; set; } = "Mein Spiel"; public List<GsListe> Listen { get; set; } = [];
    public int MeldungenJeMinute { get; set; } = 20; public int AnfragenJeMinute { get; set; } = 300; public int NeueJeStunde { get; set; } = 20; public int StandKb { get; set; } = 64; public int RaumSpieler { get; set; } = 4; public int LaufMinuten { get; set; } = 240; public string Zeitzone { get; set; } = "Europe/Berlin";
    public List<string> Webseiten { get; set; } = []; public List<string> GesperrteWoerter { get; set; } = []; public int Port { get; set; } = 8095; public string Kennung { get; set; } = "00000000"; public string Notiz { get; set; } = ""; public string Ansicht { get; set; } = "listen"; public string Aktiv { get; set; } = "";
}

/// <summary>Regeln, Vorlagen und das exportierbare Projekt. Der Server selbst ist eine einzige Datei (Trendo.Api/Spielserver/SpielServer.cs), die im Studio und im Export gleich ist.</summary>
public static partial class SpielserverPlan
{
    public static readonly (string Id, string Name)[] Ansichten = [("listen", "Bestenlisten"), ("schutz", "Schutz"), ("server", "Server"), ("last", "Lasttest"), ("code", "Anbindung")];
    public static readonly (string Id, string Name)[] Modi = [("best", "Der beste Lauf"), ("letzter", "Der letzte Lauf"), ("summe", "Alle Läufe zusammen")];
    [GeneratedRegex(@"\A[a-z0-9][a-z0-9-]{0,29}\z")] private static partial Regex Kurz(); [GeneratedRegex(@"\Ahttps?://[A-Za-z0-9.\-]+(:\d{1,5})?\z")] private static partial Regex Seite(); [GeneratedRegex(@"\A[a-f0-9]{8,32}\z")] private static partial Regex Hex();

    public static JsonObject Json(GsBuch b) => BizJson.To(b);
    public static GsBuch Lesen(JsonObject d) { var b = BizJson.From<GsBuch>(d); return Problem(b) is { } p ? throw new InvalidDataException(p) : b; }
    static bool Text(string? t, int max) => t is not null && t.Length <= max && !t.Any(char.IsControl);
    public static string? Problem(GsBuch b)
    {
        if (b.V != 1) return "Diese Datei stammt aus einer anderen Version."; if (b.Listen is null || b.Webseiten is null || b.GesperrteWoerter is null || b.Notiz is null || b.Aktiv is null || b.Zeitzone is null || b.Listen.Any(l => l?.Id is null || l.Modus is null || l.Ablage is null)) return "Im Dokument fehlen Angaben."; if (!Text(b.Name, 60) || b.Name.Trim().Length == 0) return "Der Name des Spiels braucht 1 bis 60 Zeichen."; if (!Hex().IsMatch(b.Kennung ?? "")) return "Die Kennung des Servers ist ungültig."; if (b.Notiz.Length > 20_000) return "Die Notiz ist zu lang."; if (Ansichten.All(a => a.Id != b.Ansicht)) return "Diese Ansicht gibt es nicht.";
        if (b.Listen.Count > 20) return "Mehr als 20 Bestenlisten gehen nicht."; if (b.Listen.GroupBy(l => l.Id).FirstOrDefault(g => g.Count() > 1) is { } doppelt) return $"Die Kennung „{doppelt.Key}“ gibt es zweimal."; if (b.Listen.GroupBy(Ort).FirstOrDefault(g => g.Count() > 1) is { } ort) return $"Unter „{ort.Key}“ liegen schon die Punkte von „{ort.First().Name}“. Nimm eine andere Kennung.";
        foreach (var l in b.Listen) { if (!Kurz().IsMatch(l.Id) || !Kurz().IsMatch(Ort(l))) return "Die Kennung braucht kleine Buchstaben, Ziffern oder Bindestrich, höchstens 30 Zeichen."; if (!Text(l.Name, 40) || l.Name.Trim().Length == 0) return "Eine Bestenliste braucht einen Namen mit höchstens 40 Zeichen."; if (Modi.All(m => m.Id != l.Modus)) return $"Bei „{l.Name}“ fehlt, was zählt."; if (l.Min > l.Max) return $"Bei „{l.Name}“ ist der kleinste Wert größer als der größte."; if (l.Min < -9_007_199_254_740_991 || l.Max > 9_007_199_254_740_991) return $"Bei „{l.Name}“ ist eine Grenze zu groß."; if (!double.IsFinite(l.JeSekunde) || l.JeSekunde is < 0 or > 1e12 || !double.IsFinite(l.MinSekunden) || l.MinSekunden is < 0 or > 86_400) return $"Bei „{l.Name}“ passt ein Grenzwert nicht."; }
        if (b.MeldungenJeMinute is < 1 or > 1000) return "Meldungen je Minute: 1 bis 1000."; if (b.AnfragenJeMinute is < 10 or > 100_000) return "Anfragen je Minute: 10 bis 100.000."; if (b.NeueJeStunde is < 1 or > 10_000) return "Neue Spieler je Stunde: 1 bis 10.000."; if (b.StandKb is < 1 or > 1024) return "Größe eines Spielstands: 1 bis 1024 KB."; if (b.RaumSpieler is < 2 or > 16) return "Spieler je Raum: 2 bis 16."; if (b.LaufMinuten is < 1 or > 1440) return "Ein Lauf dauert höchstens 1 bis 1440 Minuten."; if (b.Port is < 1024 or > 65535) return "Der Port liegt zwischen 1024 und 65535."; if (!TimeZoneInfo.TryFindSystemTimeZoneById(b.Zeitzone, out _)) return $"Die Zeitzone „{b.Zeitzone}“ gibt es nicht. Beispiel: Europe/Berlin";
        if (b.Webseiten.Count > 20 || b.Webseiten.FirstOrDefault(w => w is null || !Seite().IsMatch(w)) is not null) return "Webseiten stehen so: https://beispiel.de, ohne Pfad, höchstens 20."; return b.GesperrteWoerter.Count > 500 || b.GesperrteWoerter.Any(w => !Text(w, 40) || w.Trim().Length < 2) ? "Gesperrte Wörter haben 2 bis 40 Zeichen, höchstens 500 Stück." : null;
    }
    public static string Ort(GsListe l) => l.Ablage.Length == 0 ? l.Id : l.Ablage;
    /// <summary>Neue Kennung für den Spielcode. Die Punkte bleiben, wo sie sind.</summary>
    public static void Umbenennen(GsBuch b, GsListe l, string id) { l.Ablage = Ort(l); l.Id = id; b.Aktiv = id; }
    public static GsListe? Aktiv(GsBuch b) => b.Listen.FirstOrDefault(l => l.Id == b.Aktiv) ?? b.Listen.FirstOrDefault();
    static string Kennung(GsBuch b, string name) { var t = Regex.Replace(name.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss"), "[^a-z0-9]+", "-").Trim('-'); t = t.Length == 0 ? "liste" : t[..Math.Min(t.Length, 24)].Trim('-'); var k = t; for (var i = 2; b.Listen.Any(l => l.Id == k || Ort(l) == k); i++) k = t + "-" + i; return k; }
    public static GsListe Neu(GsBuch b, string name, bool hoeher) { if (b.Listen.Count >= 20) throw new InvalidOperationException("Mehr als 20 Bestenlisten gehen nicht."); name = name.Trim(); var id = Kennung(b, name); var l = new GsListe { Id = id, Ablage = id, Name = name, Hoeher = hoeher, Min = 0, Max = hoeher ? 1_000_000 : 3_600_000, JeSekunde = hoeher ? 1000 : 0, MinSekunden = 1 }; /* passt zu den Vorlagen aus „Pixel-Spiele“: bis 500 Punkte auf einmal, kurze Läufe */ b.Listen.Add(l); b.Aktiv = l.Id; return l; }
    public static GsBuch Beispiel() => new() { Name = "Fang den Punkt", Listen = [new() { Id = "punkte", Ablage = "punkte", Name = "Punkte", Max = 200, JeSekunde = 15, MinSekunden = 9 }, new() { Id = "schnellste-zeit", Ablage = "schnellste-zeit", Name = "Schnellste Zeit (ms)", Hoeher = false, Min = 5000, Max = 3_600_000, MinSekunden = 5 }], Aktiv = "punkte" };
    /// <summary>Was noch leicht zu umgehen ist, in Alltagswörtern.</summary>
    public static List<string> Hinweise(GsBuch b) => [.. b.Listen.SelectMany(l => new[] { l.Hoeher && l.JeSekunde == 0 ? $"„{l.Name}“: Ohne „Punkte je Sekunde“ geht sofort der Höchstwert." : "", l.MinSekunden == 0 ? $"„{l.Name}“: Ohne Mindestdauer zählt auch ein Lauf von null Sekunden." : "", !l.Hoeher && l.Min <= 0 ? $"„{l.Name}“: Der kleinste Wert ist null. Setz ihn auf die beste denkbare Leistung." : "" }).Where(t => t.Length > 0), .. b.Webseiten.Where(w => w.StartsWith("http:", StringComparison.Ordinal)).Select(w => $"{w} ist nicht verschlüsselt.")];

    // ---------------- Projekt ----------------

    static readonly JsonSerializerOptions Schoen = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    /// <summary>server.json: die Einstellungen ohne Kennung, Notiz und Ansicht.</summary>
    public static string Einstellungen(GsBuch b) { var j = Json(b); foreach (var k in new[] { "v", "kennung", "notiz", "ansicht", "aktiv", "port" }) j.Remove(k); j["hinterWebserver"] = false; return j.ToJsonString(Schoen).Replace("\r\n", "\n") + "\n"; }
    static string Quelle(string name) { using var s = typeof(SpielserverPlan).Assembly.GetManifestResourceStream("Trendo.Core.Spielserver." + name) ?? throw new InvalidOperationException("Baustein fehlt: " + name); using var r = new StreamReader(s); return r.ReadToEnd().Replace("\r\n", "\n"); }
    static string Js(string t) => JsonSerializer.Serialize(t)[1..^1];
    public static string Browser() => Quelle("spielserver.js");
    public static string Godot(string adresse) => Quelle("spielserver.gd").Replace("__ADRESSE__", Js(adresse));
    /// <summary>Beispielspiel. Leere Adresse: Der Server liefert die Seite selbst aus.</summary>
    public static string Spiel(GsBuch b, string adresse = "") => Quelle("beispiel.html").Replace("__LISTE__", Js((b.Listen.FirstOrDefault(l => l.Hoeher) ?? b.Listen.FirstOrDefault())?.Id ?? "punkte")).Replace("__ADRESSE__", Js(adresse));
    /// <summary>Dateiname ohne Endung, den der Server ausliefert. Nie „index“ und kein Gerätename von Windows.</summary>
    public static string SeitenName(string spiel)
    {
        var n = Regex.Replace(Regex.Replace(Regex.Replace(spiel, @"\p{C}", " ").Normalize(), @"[^\p{L}\p{N} _-]", " "), " +", " ").Trim(' ', '-', '_'); if (n.Length > 60) n = n[..60].Trim();
        return n.Length == 0 || Regex.IsMatch(n, @"\A(index|con|prn|aux|nul|com\d|lpt\d)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) ? ("Spiel " + n).Trim() : n;
    }
    public static string Einbau(GsBuch b, string ziel)
    {
        var l = Aktiv(b)?.Id ?? "punkte"; return ziel switch
        {
            "godot" => $"# spielserver.gd als Autoload „SpielServer“ eintragen (Projekteinstellungen, Globals)\nawait SpielServer.anmelden(\"Erika Muster\")\nawait SpielServer.start(\"{l}\")          # beim Spielbeginn\nvar e := await SpielServer.melden(punkte)   # am Spielende\nprint(e.get(\"fehler\", \"Platz %s\" % e.get(\"rang\")))\nvar top := await SpielServer.bestenliste(\"{l}\", \"woche\")\nfor p in top.get(\"plaetze\", []):\n\tprint(p.rang, \" \", p.name, \" \", p.punkte)\n",
            "pixel" => $"<!-- Der einfache Weg: In „Pixel-Spiele“ rechts unter „Spiel“ die Bestenliste einschalten und „Auf den Server legen“ drücken. -->\n<!-- Von Hand, wenn du die Seite selbst umbaust: -->\n<!-- 1. Im Kopf der exportierten Seite aus „Pixel-Spiele“ die Zeile Content-Security-Policy ersetzen, sonst sperrt die Seite den Server: -->\n<meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; script-src 'self' 'unsafe-inline'; connect-src 'self'; style-src 'unsafe-inline'; img-src data:\">\n\n<!-- 2. Vor dem Ende von body einfügen -->\n<!-- Die Seite liegt im Ordner www des Servers: http://127.0.0.1:{b.Port}/name.html -->\n<script src=\"spielserver.js\"></script>\n<script>\nconst server = new SpielServer(location.origin);\nasync function spielBeginnt(name) {{ await server.anmelden(name); await server.start(\"{l}\"); }}\nasync function spielEndet(punkte) {{ return server.melden(punkte); }}\n</script>\n",
            _ => $"<script src=\"spielserver.js\"></script>\n<script>\nconst server = new SpielServer(\"http://127.0.0.1:{b.Port}\");\nasync function beginn() {{\n  await server.anmelden(\"Erika Muster\");\n  await server.start(\"{l}\");               // beim Spielbeginn\n}}\nasync function ende(punkte) {{\n  const e = await server.melden(punkte);   // am Spielende\n  console.log(\"Platz\", e.rang);\n  console.table(await server.bestenliste(\"{l}\", \"woche\"));\n}}\n</script>\n",
        };
    }
    /// <summary>Vollständiges .NET-Projekt ohne Fremdpakete. Schlüssel entstehen erst beim ersten Start auf dem Server.</summary>
    public static List<(string Pfad, string Text)> Projekt(GsBuch b)
    {
        if (b.Listen.Count == 0) throw new InvalidOperationException("Leg zuerst eine Bestenliste an."); return
        [
            ("SpielServer.csproj", "<Project Sdk=\"Microsoft.NET.Sdk.Web\">\n  <PropertyGroup>\n    <TargetFramework>net10.0</TargetFramework>\n    <Nullable>enable</Nullable>\n    <ImplicitUsings>enable</ImplicitUsings>\n    <RootNamespace>SpielServer</RootNamespace>\n  </PropertyGroup>\n  <ItemGroup>\n    <Content Update=\"server.json\" CopyToOutputDirectory=\"PreserveNewest\" />\n    <None Include=\"www/**\" CopyToOutputDirectory=\"PreserveNewest\" />\n  </ItemGroup>\n</Project>\n"),
            ("Program.cs", Quelle("Program.cs.txt").Replace("__PORT__", b.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))), ("SpielServer.cs", Quelle("SpielServer.cs")), ("server.json", Einstellungen(b)), ("www/index.html", Spiel(b)), ("www/spielserver.js", Browser()), ("godot/spielserver.gd", Godot($"http://127.0.0.1:{b.Port}")),
            ("Dockerfile", Quelle("Dockerfile.txt").Replace("__PORT__", b.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))), (".dockerignore", "bin\nobj\ndaten\n.git\n"), (".gitignore", "bin/\nobj/\n# Spielerdaten und Schlüssel gehören nie ins Repository\ndaten/\n.env\n"), ("LIESMICH.md", Quelle("LIESMICH.md.txt").Replace("__NAME__", Regex.Replace(b.Name, @"[\\`*_{}\[\]<>#|]", "")).Replace("__PORT__", b.Port.ToString(System.Globalization.CultureInfo.InvariantCulture))),
        ];
    }
}
