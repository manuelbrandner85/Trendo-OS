using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Entwickeln.Addon;

/// <summary>T-0825a STUDIO-ADDON-01: ein Add-on für genau ein Programm.</summary>
public sealed class AdBuch
{
    public int V { get; set; } = 1;
    public string Ziel { get; set; } = "blender";
    public string Name { get; set; } = "";
    /// <summary>Technischer Name. Bleibt über alle Versionen gleich, sonst gilt das Add-on als ein anderes.</summary>
    public string Kennung { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Autor { get; set; } = "";
    public string Satz { get; set; } = "";
    public string Webseite { get; set; } = "";
    public string Lizenz { get; set; } = "GPL-3.0-or-later";
    public string Ab { get; set; } = "4.2.0";
    /// <summary>Nur Blender: erste Version, mit der das Add-on nicht mehr läuft.</summary>
    public string Bis { get; set; } = "";
    public List<AdBefehl> Befehle { get; set; } = [];
    public List<AdEinstellung> Einstellungen { get; set; } = [];
    public string Ansicht { get; set; } = "addon";
    public string AktivBefehl { get; set; } = "";
    public string AktivTeil { get; set; } = "";
    public string AktivDatei { get; set; } = "";
}
public sealed class AdBefehl
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    /// <summary>Baustein oder „code“ für eigenen Quelltext.</summary>
    public string Baustein { get; set; } = "";
    public Dictionary<string, string> Werte { get; set; } = [];
    public string Code { get; set; } = "";
    public string Taste { get; set; } = "";
    public bool Knopf { get; set; } = true;
}
public sealed class AdEinstellung
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Typ { get; set; } = "text";
    public string Wert { get; set; } = "";
    public List<string> Wahl { get; set; } = [];
}

public sealed record AdFeld(string Id, string Name, string Vorgabe, string Typ = "text", double Min = 0, double Max = 0, string[]? Wahl = null);
public sealed record AdBaustein(string Id, string Name, string Hilfe, params AdFeld[] Felder);
/// <summary>Regeln eines Zielprogramms mit Quelle und Abrufdatum.</summary>
public sealed record AdZiel(string Id, string Name, string Sprache, string Endung, string Ab, string Knopf, string Regeln, string Quelle, string Stand, string Einbau, AdBaustein[] Bausteine);
public sealed record AdBefund(bool Fehler, string Text, string Ansicht, string Teil = "");

public static partial class Addonbuch
{
    public const string Code = "code", StandRegeln = "08.12.2026";
    public static readonly (string Id, string Name)[] Ansichten = [("addon", "Add-on"), ("befehle", "Befehle"), ("einstellungen", "Einstellungen"), ("code", "Code"), ("pruefung", "Prüfen")];
    public static readonly (string Id, string Name)[] Typen = [("text", "Text"), ("zahl", "Zahl"), ("schalter", "An oder aus"), ("wahl", "Auswahl")];
    public static readonly (string Id, string Name)[] Lizenzen = [("GPL-3.0-or-later", "GPL 3 oder neuer"), ("MIT", "MIT")];

    static readonly AdFeld NameFeld = new("name", "Neuer Name", "Teil");
    static readonly AdBaustein Einfuegen = new("einfuegen", "Text einfügen", "Schreibt an die Stelle des Cursors. {datum}, {uhrzeit} und {datei} werden ersetzt.", new AdFeld("text", "Text", "{datum}: ")), Sortieren = new("sortieren", "Zeilen sortieren", "Sortiert die markierten Zeilen von A bis Z und lässt doppelte weg."), Zaehlen = new("zaehlen", "Wörter zählen", "Zeigt Wörter und Zeichen der Markierung oder des ganzen Textes.");

    public static readonly AdZiel[] Ziele =
    [
        new("blender", "Blender", "Python", ".py", "4.2.0", "Knopf in der Seitenleiste (Taste N)", "Kurzbeschreibung höchstens 64 Zeichen und ohne Punkt am Ende, Version mit drei Zahlen, ab Blender 4.2. Für die offizielle Sammlung muss die Lizenz GPL 3 oder neuer sein.", "docs.blender.org/manual/en/latest/advanced/extensions/getting_started.html", StandRegeln, "Zieh das ZIP in ein Blender-Fenster und bestätige die Installation.",
        [
            new("boden", "Auf den Boden stellen", "Setzt jedes ausgewählte Objekt mit der Unterseite auf Höhe 0."),
            new("treppe", "Treppe bauen", "Baut eine Treppe aus massiven Stufen.", new AdFeld("stufen", "Stufen", "8", "ganz", 1, 200), new AdFeld("hoehe", "Höhe je Stufe in m", "0.18", "zahl", 0.01, 10), new AdFeld("tiefe", "Tiefe je Stufe in m", "0.28", "zahl", 0.01, 10), new AdFeld("breite", "Breite in m", "1", "zahl", 0.01, 100)),
            new("reihe", "In einer Reihe kopieren", "Kopiert das aktive Objekt mehrfach nach rechts.", new AdFeld("anzahl", "Kopien", "4", "ganz", 1, 500), new AdFeld("abstand", "Lücke in m", "0.2", "zahl", 0, 1000)),
            new("umbenennen", "Auswahl nummerieren", "Benennt die Auswahl um: Teil_01, Teil_02 und so weiter.", NameFeld),
        ]),
        new("godot", "Godot", "GDScript", ".gd", "4.6", "Knopf in einem eigenen Dock", "Alles liegt unter addons/<Kennung> mit plugin.cfg. Jedes Skript braucht @tool. Beim Abschalten entfernt das Add-on alles, was es angelegt hat.", "docs.godotengine.org/en/stable/tutorials/plugins/editor/making_plugins.html", StandRegeln, "Entpacke das ZIP in deinen Projektordner und schalte das Add-on in den Projekteinstellungen unter „Plugins“ ein.",
        [
            new("raster", "Am Raster ausrichten", "Rundet die Position der ausgewählten Knoten auf das Raster.", new AdFeld("schritt", "Rasterweite", "16", "zahl", 0.001, 10000)),
            new("reihe", "In einer Reihe anordnen", "Ordnet die ausgewählten Knoten ab dem ersten nach rechts an.", new AdFeld("abstand", "Abstand", "64", "zahl", 0.001, 100000)),
            new("umbenennen", "Auswahl nummerieren", "Benennt die Auswahl um: Teil_01, Teil_02 und so weiter.", NameFeld),
            new("zaehlen", "Szene zählen", "Zeigt, wie viele Knoten welcher Art in der Szene sind."),
        ]),
        new("vscode", "VS Code", "JavaScript", ".js", "1.90.0", "Eintrag im Rechtsklick-Menü des Editors", "Name in Kleinbuchstaben ohne Leerzeichen, Herausgeber und kleinste VS-Code-Version sind Pflicht. Ein Stern als Version ist nicht erlaubt.", "code.visualstudio.com/api/references/extension-manifest", StandRegeln, "Wähl in VS Code unter Erweiterungen im Menü mit den drei Punkten die Installation aus einer VSIX-Datei.",
        [
            Einfuegen, Sortieren, Zaehlen, new("schreibweise", "Groß oder klein schreiben", "Ändert die Schreibweise der Markierung.", new AdFeld("art", "Schreibweise", "GROSS", "wahl", Wahl: ["GROSS", "klein", "Wortanfang"])),
        ]),
        new("obsidian", "Obsidian", "JavaScript", ".js", "1.5.0", "Symbol in der Leiste links", "Kennung nur aus Kleinbuchstaben und Bindestrich, ohne „obsidian“ und nicht mit „plugin“ am Ende. Feste Tastenkürzel sind unerwünscht, die legt jeder selbst fest.", "docs.obsidian.md/Reference/Manifest", StandRegeln, "Entpacke das ZIP in deinem Notizordner unter .obsidian/plugins und schalte das Add-on in den Einstellungen ein.",
        [
            Einfuegen, Sortieren, Zaehlen, new("aufgaben", "Zeilen als Aufgaben", "Macht aus jeder markierten Zeile eine Aufgabe zum Abhaken."),
        ]),
    ];
    public static AdZiel Ziel(AdBuch b) => Ziele.First(z => z.Id == b.Ziel);
    public static AdBaustein? Baustein(AdBuch b, string id) => Ziel(b).Bausteine.FirstOrDefault(x => x.Id == id);
    public static bool EigenerCode(AdBuch b) => b.Befehle.Any(x => x.Baustein == Code);
    public static readonly HashSet<string> Platzhalter = ["datum", "uhrzeit", "datei"];

    [GeneratedRegex(@"^[a-z][a-z0-9]*(_[a-z0-9]+)*\z")] private static partial Regex Ids();
    [GeneratedRegex(@"^(?:Strg\+)?(?:Alt\+)?(?:Umschalt\+)?(?:[A-Z0-9]|F[1-9]|F1[0-2])\z")] private static partial Regex Tasten();
    [GeneratedRegex(@"^\{([a-z0-9_]+)\}\z")] private static partial Regex Verweis();
    public static bool TasteOk(string t) => Tasten().IsMatch(t) && (t.StartsWith("Strg+", StringComparison.Ordinal) || t.StartsWith("Alt+", StringComparison.Ordinal) || Regex.IsMatch(t, @"(^|\+)F\d+\z"));
    /// <summary>Steht im Feld genau „{schritt}“ und gibt es diese Einstellung, gilt ihr Wert.</summary>
    public static AdEinstellung? Aus(AdBuch b, string wert) => Verweis().Match(wert) is { Success: true } m ? b.Einstellungen.FirstOrDefault(e => e.Id == m.Groups[1].Value) : null;
    public static bool Zahl(string t, out double z) => double.TryParse(t.Trim().Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out z) && Math.Abs(z) <= 1e9;

    static string Kurz(string t, int max) => t.Length <= max ? t : t[..max].TrimEnd('_', '-');
    public static string KennungAus(AdBuch b)
    {
        if (b.Name.Length == 0) return ""; if (b.Ziel is "blender" or "godot") return Kurz(EwText.Kennung(b.Name, '_', "addon"), 30); var k = Kurz(EwText.Kennung(b.Name, '-', "addon"), 30); if (b.Ziel != "obsidian") return k;
        k = Regex.Replace(Regex.Replace(k.Replace("obsidian", "", StringComparison.Ordinal), "[0-9]+", ""), "-+", "-").Trim('-'); while (k.EndsWith("plugin", StringComparison.Ordinal)) k = k[..^6].TrimEnd('-'); return k.Length == 0 ? "addon" : k;
    }
    public static string NeueId(string name, IEnumerable<string> da, string sonst) { var k = Kurz(EwText.Kennung(name, '_', sonst), 20); var l = da.ToHashSet(); if (!l.Contains(k) && !Platzhalter.Contains(k)) return k; for (var i = 2; ; i++) { var n = Kurz(k, 16) + "_" + i.ToString(CultureInfo.InvariantCulture); if (!l.Contains(n)) return n; } }
    public static AdBefehl Dazu(AdBuch b, string baustein, string name = "")
    {
        if (b.Befehle.Count >= 40) throw new InvalidOperationException("Mehr als 40 Befehle passen nicht in ein Add-on."); var v = Baustein(b, baustein); if (v is null && baustein != Code) throw new ArgumentException("Diesen Baustein gibt es für das gewählte Programm nicht."); name = name.Trim().Length > 0 ? name.Trim() : v?.Name ?? "Eigener Befehl";
        var x = new AdBefehl { Id = NeueId(name, b.Befehle.Select(y => y.Id), "befehl"), Name = name, Baustein = baustein, Werte = v?.Felder.ToDictionary(f => f.Id, f => f.Vorgabe) ?? [], Code = v is null ? AddonCode.Muster(b.Ziel) : "" }; b.Befehle.Add(x); b.AktivBefehl = x.Id; return x;
    }
    /// <summary>Anderes Programm: Angaben bleiben, Befehle ohne Gegenstück fallen weg. Die Antwort nennt sie.</summary>
    public static List<string> Wechsel(AdBuch b, string ziel)
    {
        if (b.Ziel == ziel) return []; var auto = b.Kennung == KennungAus(b); b.Ziel = Ziele.First(z => z.Id == ziel).Id; var z0 = Ziel(b); var weg = b.Befehle.Where(x => Baustein(b, x.Baustein) is null).ToList(); b.Befehle.RemoveAll(weg.Contains);
        foreach (var x in b.Befehle) x.Werte = Baustein(b, x.Baustein)!.Felder.ToDictionary(f => f.Id, f => x.Werte.GetValueOrDefault(f.Id) ?? f.Vorgabe); (b.Ab, b.Bis) = (z0.Ab, ""); if (auto) b.Kennung = KennungAus(b); return [.. weg.Select(x => x.Name)];
    }

    // ---------------- Lesen und prüfen ----------------

    public static JsonObject Json(AdBuch b) => BizJson.To(b);
    public static AdBuch Lesen(JsonObject d) { var b = BizJson.From<AdBuch>(d); if (b.V > 1) throw new InvalidDataException("Dieses Add-on wurde mit einer neueren Fassung von Trendo gespeichert. Aktualisiere Trendo."); if (Struktur(b) is { } p) throw new InvalidDataException(p); return b; }
    public static string? Struktur(AdBuch b)
    {
        static bool K(string? t, int max) => t is not null && t.Length <= max && !t.Any(char.IsControl); static bool Id(string? t) => t is { Length: > 0 and <= 20 } && Ids().IsMatch(t);
        if (Ziele.All(z => z.Id != b.Ziel) || Ansichten.All(a => a.Id != b.Ansicht) || Lizenzen.All(l => l.Id != b.Lizenz)) return "Programm, Lizenz oder Ansicht sind unbekannt.";
        if (!K(b.Name, 60) || !K(b.Kennung, 60) || !K(b.Version, 40) || !K(b.Autor, 80) || !K(b.Satz, 200) || !K(b.Webseite, 200) || !K(b.Ab, 20) || !K(b.Bis, 20) || !K(b.AktivBefehl, 40) || !K(b.AktivTeil, 40) || !K(b.AktivDatei, 100)) return "Die Angaben zum Add-on sind ungültig oder zu lang.";
        if (b.Befehle is not { Count: <= 40 } || b.Befehle.Any(x => x is null || !Id(x.Id) || !K(x.Name, 60) || !K(x.Taste, 30) || x.Code is not { Length: <= 60_000 } || x.Werte is not { Count: <= 20 } || x.Werte.Any(w => !K(w.Key, 30) || w.Value is not { Length: <= 2000 }) || x.Baustein != Code && Baustein(b, x.Baustein) is null) || b.Befehle.DistinctBy(x => x.Id).Count() != b.Befehle.Count) return "Ein Befehl ist ungültig oder doppelt.";
        if (b.Einstellungen is not { Count: <= 40 } || b.Einstellungen.Any(e => e is null || !Id(e.Id) || Platzhalter.Contains(e.Id) || !K(e.Name, 60) || !K(e.Wert, 300) || Typen.All(t => t.Id != e.Typ) || e.Wahl is not { Count: <= 30 } || e.Wahl.Any(w => !K(w, 60) || w.Length == 0 || w.Contains(',') || w.Contains(':'))) || b.Einstellungen.DistinctBy(x => x.Id).Count() != b.Einstellungen.Count) return "Eine Einstellung ist ungültig oder doppelt."; return null;
    }

    static bool VersionOk(string v, bool zwei = false) => EwText.Version(v) || zwei && EwText.Version(v + ".0");
    public static Version Als(string v) => System.Version.TryParse(v, out var x) ? new(x.Major, x.Minor, Math.Max(0, x.Build)) : new(0, 0, 0);
    static bool KennungOk(AdBuch b) => b.Kennung.Length is > 0 and <= 40 && !EwText.Geraetename(b.Kennung) && b.Ziel switch
    {
        "blender" or "godot" => b.Kennung.Length <= 30 && Ids().IsMatch(b.Kennung), "obsidian" => Regex.IsMatch(b.Kennung, @"^[a-z]+(-[a-z]+)*\z") && !b.Kennung.Contains("obsidian") && !b.Kennung.EndsWith("plugin", StringComparison.Ordinal), _ => Regex.IsMatch(b.Kennung, @"^[a-z][a-z0-9]*(-[a-z0-9]+)*\z"),
    };
    public static List<AdBefund> Pruefen(AdBuch b)
    {
        var l = new List<AdBefund>(); var z = Ziel(b); void F(string t, string a = "addon", string teil = "") => l.Add(new(true, t, a, teil)); void H(string t, string a = "addon", string teil = "") => l.Add(new(false, t, a, teil)); var de = CultureInfo.GetCultureInfo("de-DE");
        if (b.Name.Trim().Length == 0) F("Gib dem Add-on einen Namen."); else if (!KennungOk(b)) F(b.Ziel switch { "blender" or "godot" => "Die Kennung besteht aus Kleinbuchstaben, Ziffern und Unterstrich, höchstens 30 Zeichen.", "obsidian" => "Die Kennung besteht aus Kleinbuchstaben und Bindestrich, ohne „obsidian“ und ohne „plugin“ am Ende.", _ => "Die Kennung besteht aus Kleinbuchstaben, Ziffern und Bindestrich, höchstens 40 Zeichen." });
        if (!EwText.Version(b.Version)) F("Die Version braucht drei Zahlen, zum Beispiel 1.0.0."); if (b.Satz.Trim().Length == 0) F("Beschreib in einem Satz, was das Add-on macht.");
        if (!VersionOk(b.Ab, b.Ziel == "godot")) F($"Schreib die kleinste {z.Name}-Version wie {z.Ab}."); else if (Als(b.Ab) < Als(z.Ab)) F($"Trendo erzeugt Add-ons ab {z.Name} {z.Ab}."); if (b.Ziel == "blender" && b.Bis.Length > 0 && (!VersionOk(b.Bis) || Als(b.Bis) <= Als(b.Ab))) F("„Nicht mehr ab“ muss eine neuere Blender-Version sein als „Läuft ab“.");
        if (b.Webseite.Length > 0 && !(Uri.TryCreate(b.Webseite, UriKind.Absolute, out var u) && u.Scheme == "https" && u.UserInfo.Length == 0)) F("Die Webseite muss mit https:// beginnen."); if (b.Autor.Trim().Length == 0) H("Trag ein, von wem das Add-on ist. Sonst steht dort „Unbekannt“.");
        if (b.Ziel == "blender") { if (b.Satz.Length > 64 || b.Satz.TrimEnd() is { Length: > 0 } s && char.IsPunctuation(s[^1])) F("Blender erlaubt für die Beschreibung höchstens 64 Zeichen und kein Satzzeichen am Ende."); if (b.Lizenz != "GPL-3.0-or-later") H("Die offizielle Blender-Sammlung nimmt nur Add-ons mit GPL 3 oder neuer an."); }
        if (b.Ziel == "obsidian" && (b.Name.Any(c => c is < ' ' or > '~') || b.Name.Contains("obsidian", StringComparison.OrdinalIgnoreCase) || b.Name.Contains("plugin", StringComparison.OrdinalIgnoreCase))) F("Obsidian erlaubt im Namen keine Umlaute und nicht die Wörter „Obsidian“ und „Plugin“.");
        if (b.Befehle.Count == 0) F("Das Add-on macht noch nichts. Leg einen Befehl an.", "befehle");
        foreach (var x in b.Befehle)
        {
            var n = x.Name.Length > 0 ? x.Name : "Befehl"; void B(string t) => F($"{n}: {t}", "befehle", x.Id); if (x.Name.Trim().Length == 0) B("Gib dem Befehl einen Namen.");
            if (x.Taste.Length > 0) { if (!TasteOk(x.Taste)) B("Schreib die Taste wie Strg+Alt+T oder F8."); else if (b.Ziel == "obsidian") H($"{n}: Obsidian legt keine festen Tasten an. Das macht jeder selbst in den Einstellungen.", "befehle", x.Id); else if (b.Befehle.First(y => y.Taste == x.Taste) != x) B($"{x.Taste} ist schon vergeben."); }
            if (x.Baustein == Code) { if (x.Code.Trim().Length == 0) B("Der eigene Code ist leer."); else if (!AddonCode.Einstieg(b.Ziel, x.Code)) B(b.Ziel switch { "blender" => "Im Code fehlt „def ausfuehren(context, einstellung):“.", "godot" => "Im Code fehlen „@tool“ und „func ausfuehren(editor, einstellung)“.", _ => "Im Code fehlt „module.exports =“." }); continue; }
            foreach (var f in Baustein(b, x.Baustein)!.Felder)
            {
                var w = x.Werte.GetValueOrDefault(f.Id) ?? ""; var e = Aus(b, w);
                if (f.Typ is "zahl" or "ganz") { if (e is not null ? e.Typ != "zahl" : !Zahl(w, out _)) B($"„{f.Name}“ braucht eine Zahl oder eine Einstellung vom Typ Zahl."); else { Zahl(e?.Wert ?? w, out var v); if (v < f.Min || v > f.Max || f.Typ == "ganz" && v != Math.Floor(v)) B($"„{f.Name}“ liegt zwischen {f.Min.ToString(de)} und {f.Max.ToString(de)}{(f.Typ == "ganz" ? ", ohne Komma" : "")}."); } }
                else if (f.Typ == "wahl" ? e is null ? !f.Wahl!.Contains(w) : e.Typ != "wahl" || e.Wahl.Except(f.Wahl!).Any() : w.Trim().Length == 0) B($"„{f.Name}“ fehlt oder passt nicht.");
            }
        }
        foreach (var e in b.Einstellungen)
        {
            var n = e.Name.Length > 0 ? e.Name : e.Id; void E(string t) => F($"{n}: {t}", "einstellungen", e.Id); if (e.Name.Trim().Length == 0) E("Gib der Einstellung einen Namen."); if (e.Typ == "zahl" && !Zahl(e.Wert, out _)) E("Die Vorgabe ist keine Zahl."); if (e.Typ == "schalter" && e.Wert is not ("ja" or "nein")) E("Die Vorgabe ist an oder aus."); if (e.Typ == "wahl" && (e.Wahl.Count < 2 || e.Wahl.Distinct().Count() != e.Wahl.Count || !e.Wahl.Contains(e.Wert))) E("Die Auswahl braucht mindestens zwei verschiedene Werte, und die Vorgabe muss dabei sein.");
            if (Regex.IsMatch(e.Id + " " + e.Name, "passw|kennwort|token|api.?key|geheim|secret", RegexOptions.IgnoreCase)) H($"{n}: Einstellungen liegen unverschlüsselt auf dem PC. Speichere dort keine Passwörter.", "einstellungen", e.Id);
        }
        return [.. l.OrderByDescending(x => x.Fehler)];
    }

    // ---------------- Vorlagen ----------------

    static AdBuch Neu(string ziel, string name, string satz, AdEinstellung[] e, params (string Baustein, string Name, string Taste, string Feld, string Wert)[] befehle)
    {
        var b = new AdBuch { Ziel = ziel, Name = name, Satz = satz, Autor = "Erika Muster", Lizenz = ziel == "blender" ? "GPL-3.0-or-later" : "MIT", Einstellungen = [.. e] }; b.Ab = Ziel(b).Ab; b.Kennung = KennungAus(b); foreach (var (bs, n, t, f, w) in befehle) { var x = Dazu(b, bs, n); x.Taste = t; if (f.Length > 0) x.Werte[f] = w; } b.AktivBefehl = b.Befehle[0].Id; return b;
    }
    public static AdBuch Vorlage(string id) => id switch
    {
        "blender" => Neu("blender", "Szenen-Helfer", "Stellt Objekte auf den Boden, nummeriert sie und baut Treppen", [new() { Id = "stufen", Name = "Stufen", Typ = "zahl", Wert = "8" }], ("boden", "", "Strg+Alt+B", "", ""), ("treppe", "", "", "stufen", "{stufen}"), ("reihe", "", "", "", ""), ("umbenennen", "", "", "", "")),
        "godot" => Neu("godot", "Raster-Helfer", "Richtet Knoten am Raster aus und ordnet sie in einer Reihe an.", [new() { Id = "rasterweite", Name = "Rasterweite", Typ = "zahl", Wert = "16" }], ("raster", "", "Strg+Alt+R", "schritt", "{rasterweite}"), ("reihe", "", "", "", ""), ("umbenennen", "", "", "", ""), ("zaehlen", "", "", "", "")),
        "vscode" => Neu("vscode", "Text-Helfer", "Fügt Kopfzeilen ein, sortiert Zeilen und zählt Wörter.", [new() { Id = "name", Name = "Dein Name", Wert = "Erika Muster" }], ("einfuegen", "Kopfzeile einfügen", "Strg+Alt+K", "text", "{datei}, {name}, {datum}\n"), ("sortieren", "", "", "", ""), ("schreibweise", "", "", "", ""), ("zaehlen", "", "", "", "")),
        "obsidian" => Neu("obsidian", "Notiz-Helfer", "Macht Zeilen zu Aufgaben, sortiert sie und setzt das Datum ein.", [], ("aufgaben", "", "", "", ""), ("einfuegen", "Datum einsetzen", "", "", ""), ("sortieren", "", "", "", ""), ("zaehlen", "", "", "", "")),
        _ => new(),
    };
}
