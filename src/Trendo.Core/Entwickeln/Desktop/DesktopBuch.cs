using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Fensterlauf;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Entwickeln.Desktop;

/// <summary>T-0825a STUDIO-DESKTOPAPP-01: ein Programm mit Fenstern, Regeln und wahlweise eigenem C#-Code.</summary>
public sealed class PaBuch
{
    public int V { get; set; } = 1;
    public string Name { get; set; } = "";
    /// <summary>Name der EXE und des Datenordners. Bleibt gleich, sonst findet das Programm seine Daten nicht wieder.</summary>
    public string Kennung { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Autor { get; set; } = "";
    public string Thema { get; set; } = "system";
    public string Akzent { get; set; } = "#1D4ED8";
    public List<PaFenster> Fenster { get; set; } = [];
    public List<PaRegel> Regeln { get; set; } = [];
    public string Code { get; set; } = "";
    public string Ansicht { get; set; } = "entwurf";
    /// <summary>Gewähltes Fenster.</summary>
    public string AktivSchritt { get; set; } = "";
    /// <summary>Gewähltes Element oder gewählter Menüpunkt.</summary>
    public string AktivTeil { get; set; } = "";
    /// <summary>Gewählte Regel.</summary>
    public string AktivFall { get; set; } = "";
    public string AktivDatei { get; set; } = "";
}

public sealed class PaFenster
{
    public string Id { get; set; } = "";
    public string Titel { get; set; } = "";
    public int B { get; set; } = 560;
    public int H { get; set; } = 400;
    public int MinB { get; set; } = 400;
    public int MinH { get; set; } = 300;
    /// <summary>Die Reihenfolge ist die Reihenfolge der Tabulatortaste.</summary>
    public List<PaElement> Elemente { get; set; } = [];
    public List<PaMenue> Menue { get; set; } = [];
}

public sealed class PaElement
{
    public string Id { get; set; } = "";
    public string Art { get; set; } = "text";
    public string Text { get; set; } = "";
    /// <summary>Beschriftung für Bildschirmleser.</summary>
    public string Name { get; set; } = "";
    public string Hinweis { get; set; } = "";
    public string Taste { get; set; } = "";
    public int X { get; set; }
    public int Y { get; set; }
    public int B { get; set; } = 120;
    public int H { get; set; } = 32;
    public string Anker { get; set; } = "lo";
    public int Schrift { get; set; } = 14;
    public bool Stark { get; set; }
    public string Farbe { get; set; } = "";
    public List<string> Eintraege { get; set; } = [];
    public bool Merken { get; set; }
}

public sealed class PaMenue { public string Id { get; set; } = ""; public string Gruppe { get; set; } = "Datei"; public string Text { get; set; } = ""; public string Taste { get; set; } = ""; }

public sealed class PaRegel
{
    public string Id { get; set; } = "";
    public string Element { get; set; } = "";
    public string Ereignis { get; set; } = "klick";
    public string Links { get; set; } = "";
    public string Bedingung { get; set; } = "";
    public string Rechts { get; set; } = "";
    public List<PaSchritt> Dann { get; set; } = [];
}

public sealed class PaSchritt { public string Tat { get; set; } = "meldung"; public string Ziel { get; set; } = ""; public string Wert { get; set; } = ""; }

public sealed record PaArt(string Id, string Name, int B, int H, string Anker, params string[] Ereignisse);
/// <param name="Ziele">Elementarten, auf die der Schritt wirkt. „fenster“ meint ein Fenster, leer braucht kein Ziel.</param>
/// <param name="Wert">Beschriftung des Wertfelds. Leer: kein Wert.</param>
public sealed record PaTat(string Id, string Name, string Ziele, string Wert);
public sealed record PaBefund(bool Fehler, string Text, string Ansicht, string Fenster = "", string Teil = "");

public static partial class Desktopbuch
{
    public static readonly (string Id, string Name)[] Ansichten = [("entwurf", "Fenster"), ("regeln", "Verhalten"), ("vorschau", "Vorschau"), ("code", "Code"), ("pruefung", "Prüfen"), ("programm", "Programm")];
    public static readonly (string Id, string Name)[] Themen = [("system", "Wie Windows"), ("hell", "Hell"), ("dunkel", "Dunkel")];
    public static readonly PaArt[] Arten =
    [
        new("text", "Text", 160, 24, "lo"), new("feld", "Eingabefeld", 200, 32, "lo", "eingabe", "aendert"), new("textfeld", "Großes Textfeld", 320, 160, "lrou", "aendert"), new("knopf", "Knopf", 120, 32, "lo", "klick"), new("haken", "Häkchen", 180, 28, "lo", "aendert"),
        new("auswahl", "Auswahl", 200, 32, "lo", "aendert"), new("liste", "Liste", 280, 180, "lrou", "aendert", "doppelklick"), new("bild", "Bild", 320, 220, "lrou"), new("rahmen", "Rahmen", 240, 120, "lo"),
    ];
    public static readonly (string Id, string Name)[] Ereignisse = [("klick", "geklickt wird"), ("eingabe", "Enter gedrückt wird"), ("aendert", "sich etwas ändert"), ("doppelklick", "doppelt geklickt wird"), ("start", "das Fenster aufgeht")];
    public static readonly (string Id, string Name)[] Bedingungen = [("", "immer"), ("gefuellt", "nicht leer ist"), ("leer", "leer ist"), ("gleich", "gleich ist"), ("ungleich", "anders ist"), ("enthaelt", "enthält"), ("groesser", "größer ist als"), ("kleiner", "kleiner ist als"), ("zahl", "eine Zahl ist")];
    const string Werte = "text feld textfeld knopf";
    public static readonly PaTat[] Taten =
    [
        new("setze", "Text setzen", Werte + " auswahl haken", "Neuer Text"), new("anhaengen", "Text anhängen", "text feld textfeld", "Was dazukommt"), new("zeichenweg", "Letztes Zeichen löschen", "text feld textfeld", ""), new("rechne", "Ausrechnen", Werte, "Rechnung, zum Beispiel {a} * 2"), new("leeren", "Leeren", "text feld textfeld liste", ""),
        new("dazu", "In die Liste eintragen", "liste", "Neuer Eintrag"), new("aendern", "Gewählten Eintrag ändern", "liste", "Neuer Text"), new("entfernen", "Gewählten Eintrag entfernen", "liste", ""), new("suchen", "Liste durchsuchen", "liste", "Suchtext"), new("sortieren", "Liste sortieren", "liste", ""),
        new("meldung", "Meldung zeigen", "", "Text der Meldung"), new("frage", "Ja oder Nein fragen", "", "Frage. Bei Nein endet die Regel"), new("fenster", "Fenster öffnen", "fenster", ""), new("schliessen", "Fenster schließen", "fenster", ""),
        new("oeffnen", "Textdatei öffnen", "textfeld", ""), new("sichern", "Als Datei speichern", "textfeld feld liste", "Vorschlag für den Namen"), new("kopieren", "In die Zwischenablage", "", "Text"),
        new("bild", "Bild öffnen", "bild", ""), new("weiter", "Nächstes Bild", "bild", ""), new("zurueck", "Voriges Bild", "bild", ""), new("groesse", "Bild einpassen oder Originalgröße", "bild", ""),
        new("zeigen", "Einblenden", "*", ""), new("verstecken", "Ausblenden", "*", ""), new("an", "Einschalten", "*", ""), new("aus", "Ausschalten", "*", ""), new("fokus", "Cursor hineinsetzen", "feld textfeld knopf liste auswahl haken", ""), new("code", "Eigenen Code ausführen", "", "Name der Methode"),
    ];
    public const int MaxElemente = 80;

    [GeneratedRegex(@"^[a-z][a-z0-9_]{0,29}\z")] private static partial Regex Ids();
    [GeneratedRegex(@"^[a-z][a-z0-9-]{0,39}\z")] private static partial Regex Kennungen();
    [GeneratedRegex(@"^#[0-9A-Fa-f]{6}\z")] private static partial Regex Farben();
    [GeneratedRegex(@"^(?:(?:Strg\+)?(?:Alt\+)?(?:Umschalt\+)?(?:[A-Z0-9]|F[1-9]|F1[0-2]|Entf|Enter|Esc|Rück|Links|Rechts)|[^\s\p{C}])\z")] private static partial Regex Tasten();
    [GeneratedRegex(@"\{([a-z][a-z0-9_]*)(\.anzahl)?\}")] private static partial Regex Verweise();
    [GeneratedRegex(@"\bpublic\s+static\s+void\s+([A-Z][A-Za-z0-9]*)\s*\(\s*Programmlauf\s+\w+\s*\)")] private static partial Regex Methoden();

    public static PaArt Art(PaElement e) => Arten.First(a => a.Id == e.Art);
    public static PaTat Tat(string id) => Taten.First(t => t.Id == id);
    public static PaFenster F(PaBuch b) => b.Fenster.FirstOrDefault(f => f.Id == b.AktivSchritt) ?? b.Fenster[0];
    public static IEnumerable<PaElement> Alle(PaBuch b) => b.Fenster.SelectMany(f => f.Elemente);
    public static List<string> MethodenIn(string code) => [.. Methoden().Matches(code).Select(m => m.Groups[1].Value).Distinct()];
    public static bool EigenerCode(PaBuch b) => b.Code.Trim().Length > 0;
    public static string AkzentSchrift(string akzent) => Kontrast(akzent, "#FFFFFF") >= Kontrast(akzent, "#111111") ? "#FFFFFF" : "#111111";
    public static double Kontrast(string a, string b) => LogoKit.Contrast(a, b);

    // ---------------- Bearbeiten ----------------

    static HashSet<string> Namen(PaBuch b) => [.. Alle(b).Select(e => e.Id), .. b.Fenster.Select(f => f.Id), .. b.Fenster.SelectMany(f => f.Menue).Select(m => m.Id), "datum", "uhrzeit"];
    public static string NeueId(PaBuch b, string name, string sonst) { var k = EwText.Kennung(name, '_', sonst); if (k.Length > 24) k = k[..24].TrimEnd('_'); var l = Namen(b); if (!l.Contains(k)) return k; for (var i = 2; ; i++) if (!l.Contains(k + i.ToString(CultureInfo.InvariantCulture))) return k + i.ToString(CultureInfo.InvariantCulture); }
    /// <summary>Neues Element unter den vorhandenen, so breit wie üblich. Wird das Fenster zu klein, wächst es mit.</summary>
    public static PaElement Dazu(PaBuch b, string art, string text = "", int x = -1, int y = -1)
    {
        var f = F(b); var a = Arten.FirstOrDefault(v => v.Id == art) ?? throw new ArgumentException("Dieses Element gibt es nicht."); if (f.Elemente.Count >= MaxElemente) throw new InvalidOperationException($"Mehr als {MaxElemente} Elemente passen nicht in ein Fenster."); text = text.Trim();
        var e = new PaElement { Id = NeueId(b, text.Length > 0 ? text : a.Name, "element"), Art = art, B = a.B, H = a.H, Anker = "lo", Text = art is "text" or "knopf" or "haken" ? text.Length > 0 ? text : a.Name : "", Name = text.Length > 0 ? text : art is "text" or "knopf" or "haken" or "rahmen" ? "" : a.Name, Eintraege = art == "auswahl" ? ["Eins", "Zwei"] : [] };
        e.X = x >= 0 ? x : 16; e.Y = y >= 0 ? y : f.Elemente.Count == 0 ? 16 : f.Elemente.Max(v => v.Y + v.H) + 8; f.B = Math.Clamp(Math.Max(f.B, e.X + e.B + 16), 200, 1920); f.H = Math.Clamp(Math.Max(f.H, e.Y + e.H + 16), 120, 1200); e.X = Math.Clamp(e.X, 0, f.B - 24); e.Y = Math.Clamp(e.Y, 0, f.H - 24); f.MinB = Math.Max(f.MinB, Math.Min(f.B, e.X + e.B + 8)); f.MinH = Math.Max(f.MinH, Math.Min(f.H, e.Y + e.H + 8)); f.Elemente.Add(e); b.AktivTeil = e.Id; return e;
    }
    public static void Weg(PaBuch b, IReadOnlyCollection<string> ids)
    {
        foreach (var f in b.Fenster) { f.Elemente.RemoveAll(e => ids.Contains(e.Id)); f.Menue.RemoveAll(m => ids.Contains(m.Id)); } b.Regeln.RemoveAll(r => ids.Contains(r.Element)); foreach (var r in b.Regeln) r.Dann.RemoveAll(s => ids.Contains(s.Ziel)); if (ids.Contains(b.AktivTeil)) b.AktivTeil = "";
    }
    public static void FensterWeg(PaBuch b, string id)
    {
        if (b.Fenster.Count < 2) throw new InvalidOperationException("Ein Programm braucht mindestens ein Fenster."); var f = b.Fenster.First(x => x.Id == id); Weg(b, [.. f.Elemente.Select(e => e.Id), .. f.Menue.Select(m => m.Id), id]); b.Fenster.Remove(f); b.AktivSchritt = b.Fenster[0].Id;
    }
    public static readonly (string Id, string Name)[] Richten = [("links", "Links ausrichten"), ("rechts", "Rechts ausrichten"), ("oben", "Oben ausrichten"), ("unten", "Unten ausrichten"), ("breite", "Gleiche Breite"), ("hoehe", "Gleiche Höhe"), ("waagerecht", "Waagerecht verteilen"), ("senkrecht", "Senkrecht verteilen")];
    /// <summary>Richtet Elemente am ersten gewählten aus oder verteilt sie mit gleichen Abständen.</summary>
    public static void Ausrichten(PaBuch b, IReadOnlyList<string> ids, string art)
    {
        var l = ids.Select(i => F(b).Elemente.FirstOrDefault(e => e.Id == i)).OfType<PaElement>().ToList(); var verteilen = art is "waagerecht" or "senkrecht"; if (l.Count < (verteilen ? 3 : 2)) throw new InvalidOperationException($"Wähl dafür mindestens {(verteilen ? "drei" : "zwei")} Elemente: Strg halten und klicken."); var a = l[0];
        if (verteilen) { var w = art == "waagerecht"; l = [.. l.OrderBy(e => w ? e.X : e.Y)]; int S(PaElement e) => w ? e.X : e.Y; int G(PaElement e) => w ? e.B : e.H; var frei = (S(l[^1]) + G(l[^1]) - S(l[0]) - l.Sum(G)) / (double)(l.Count - 1); double p = S(l[0]); foreach (var e in l) { var n = Math.Max(0, (int)Math.Round(p)); if (w) e.X = n; else e.Y = n; p += G(e) + frei; } return; }
        foreach (var e in l.Skip(1)) switch (art) { case "links": e.X = a.X; break; case "rechts": e.X = Math.Max(0, a.X + a.B - e.B); break; case "oben": e.Y = a.Y; break; case "unten": e.Y = Math.Max(0, a.Y + a.H - e.H); break; case "breite": e.B = a.B; break; default: e.H = a.H; break; }
    }
    /// <summary>Tabulatortaste: erst von oben nach unten, dann von links nach rechts. Elemente auf etwa gleicher Höhe zählen als eine Zeile.</summary>
    public static List<PaElement> TabVonSelbst(PaFenster f) { var l = new List<PaElement>(); var rest = f.Elemente.OrderBy(e => e.Y).ThenBy(e => e.X).ToList(); while (rest.Count > 0) { var a = rest[0]; var zeile = rest.Where(e => e.Y < a.Y + Math.Min(a.H, 32) / 2.0).OrderBy(e => e.X).ToList(); l.AddRange(zeile); rest.RemoveAll(zeile.Contains); } return l; }
    /// <summary>Hilfslinien: nächste Kante eines anderen Elements oder des Fensterrands (Abstand 16), sonst Raster 8.</summary>
    public static (int Wert, int? Linie) Einrasten(double start, double laenge, IEnumerable<(int A, int B)> andere, int ganz, double nah = 5)
    {
        var l = andere.SelectMany(a => new[] { a.A, a.B }).Append(16).Append(ganz - 16).Distinct().ToList(); var best = l.SelectMany(k => new[] { (Ab: Math.Abs(start - k), Wert: (double)k, Linie: k), (Ab: Math.Abs(start + laenge - k), Wert: k - laenge, Linie: k) }).OrderBy(x => x.Ab).First();
        return best.Ab <= nah ? (Math.Max(0, (int)Math.Round(best.Wert)), best.Linie) : (Math.Max(0, (int)(Math.Round(start / 8) * 8)), null);
    }

    // ---------------- Lesen und prüfen ----------------

    public static JsonObject Json(PaBuch b) => BizJson.To(b);
    public static PaBuch Lesen(JsonObject d) { var b = BizJson.From<PaBuch>(d); if (b.V > 1) throw new InvalidDataException("Dieses Programm wurde mit einer neueren Fassung von Trendo gespeichert. Aktualisiere Trendo."); if (Struktur(b) is { } p) throw new InvalidDataException(p); return b; }
    public static string? Struktur(PaBuch b)
    {
        static bool K(string? t, int max) => t is not null && t.Length <= max && !t.Any(char.IsControl); static bool Id(string? t) => t is not null && Ids().IsMatch(t); static bool Im(int v, int a, int z) => v >= a && v <= z;
        if (Ansichten.All(a => a.Id != b.Ansicht) || Themen.All(a => a.Id != b.Thema) || b.Akzent is null || !Farben().IsMatch(b.Akzent)) return "Ansicht, Aussehen oder Farbe sind unbekannt.";
        if (!K(b.Name, 60) || !K(b.Kennung, 40) || !K(b.Version, 40) || !K(b.Autor, 80) || !K(b.AktivSchritt, 40) || !K(b.AktivTeil, 40) || !K(b.AktivFall, 40) || !K(b.AktivDatei, 100) || b.Code is not { Length: <= 100_000 }) return "Die Angaben zum Programm sind ungültig oder zu lang.";
        if (b.Fenster is not { Count: > 0 and <= 12 } || b.Fenster.Any(f => f is null || !Id(f.Id) || !K(f.Titel, 80) || !Im(f.B, 200, 1920) || !Im(f.H, 120, 1200) || !Im(f.MinB, 100, 1920) || !Im(f.MinH, 60, 1200) || f.Elemente is null || f.Elemente.Count > MaxElemente || f.Menue is not { Count: <= 40 })) return "Ein Fenster ist ungültig.";
        if (Alle(b).Any(e => e is null || !Id(e.Id) || Arten.All(a => a.Id != e.Art) || e.Text is not { Length: <= 4000 } || !K(e.Name, 100) || !K(e.Hinweis, 200) || !K(e.Taste, 24) || !Im(e.X, 0, 1920) || !Im(e.Y, 0, 1200) || !Im(e.B, 8, 1920) || !Im(e.H, 8, 1200) || e.Anker is null || e.Anker.Length > 4 || e.Anker.Except("lrou").Any() || !Im(e.Schrift, 12, 72) || e.Farbe is null || e.Farbe.Length > 0 && !Farben().IsMatch(e.Farbe) || e.Eintraege is not { Count: <= 200 } || e.Eintraege.Any(x => !K(x, 200)))) return "Ein Element ist ungültig.";
        if (b.Fenster.SelectMany(f => f.Menue).Any(m => m is null || !Id(m.Id) || !K(m.Gruppe, 40) || !K(m.Text, 60) || !K(m.Taste, 24))) return "Ein Menüpunkt ist ungültig.";
        string[] ids = [.. Alle(b).Select(e => e.Id), .. b.Fenster.Select(f => f.Id), .. b.Fenster.SelectMany(f => f.Menue).Select(m => m.Id)]; if (ids.Distinct().Count() != ids.Length || ids.Contains("datum") || ids.Contains("uhrzeit")) return "Zwei Teile haben denselben Namen.";
        if (b.Regeln is not { Count: <= 300 } || b.Regeln.Any(r => r is null || !Id(r.Id) || !K(r.Element, 30) || Ereignisse.All(x => x.Id != r.Ereignis) || Bedingungen.All(x => x.Id != r.Bedingung) || !K(r.Links, 500) || !K(r.Rechts, 500) || r.Dann is not { Count: <= 10 } || r.Dann.Any(s => s is null || Taten.All(t => t.Id != s.Tat) || !K(s.Ziel, 30) || s.Wert is not { Length: <= 2000 })) || b.Regeln.DistinctBy(r => r.Id).Count() != b.Regeln.Count) return "Eine Regel ist ungültig oder doppelt."; return null;
    }

    public static bool ZielOk(PaBuch b, PaTat t, string ziel) => t.Ziele.Length == 0 || (t.Ziele == "fenster" ? b.Fenster.Any(f => f.Id == ziel) : Alle(b).FirstOrDefault(e => e.Id == ziel) is { } e && (t.Ziele == "*" || t.Ziele.Split(' ').Contains(e.Art)));
    /// <summary>Was eine Regel auslösen kann: Elemente, Menüpunkte und Fenster mit ihren Ereignissen.</summary>
    public static List<(string Id, string Name, string[] Ereignisse)> Ausloeser(PaBuch b) => [.. b.Fenster.SelectMany(f => f.Elemente.Where(e => Art(e).Ereignisse.Length > 0).Select(e => (e.Id, Titel(e), Art(e).Ereignisse)).Concat(f.Menue.Select(m => (m.Id, $"Menü {m.Gruppe}: {m.Text}", new[] { "klick" }))).Append((f.Id, "Fenster " + f.Titel, ["start"])))];
    public static string Titel(PaElement e) => $"{Art(e).Name} „{(e.Text.Length > 0 && e.Art is "text" or "knopf" or "haken" ? Kurz(e.Text) : e.Name.Length > 0 ? Kurz(e.Name) : e.Id)}“";
    static string Kurz(string t) { t = t.ReplaceLineEndings(" "); return t.Length > 30 ? t[..29] + "…" : t; }
    public static string Satz(PaBuch b, PaRegel r) => $"{Ausloeser(b).FirstOrDefault(a => a.Id == r.Element).Name ?? "?"}: {string.Join(", ", r.Dann.Select(s => Tat(s.Tat).Name))}";

    /// <summary>Fenster, die sich über „das Fenster aufgeht“ im Kreis öffnen. Null, wenn es keinen Kreis gibt.</summary>
    static List<string>? Kreis(PaBuch b)
    {
        List<string> Nach(string id) => [.. b.Regeln.Where(r => r.Element == id && r.Ereignis == "start").SelectMany(r => r.Dann).Where(s => s.Tat == "fenster" && b.Fenster.Any(f => f.Id == s.Ziel)).Select(s => s.Ziel).Distinct()];
        var fertig = new HashSet<string>(); var weg = new List<string>();
        List<string>? Suche(string id) { var i = weg.IndexOf(id); if (i >= 0) return weg[i..]; if (!fertig.Add(id)) return null; weg.Add(id); foreach (var n in Nach(id)) if (Suche(n) is { } k) return k; weg.RemoveAt(weg.Count - 1); return null; }
        return b.Fenster.Select(f => Suche(f.Id)).FirstOrDefault(k => k is not null);
    }

    public static List<PaBefund> Pruefen(PaBuch b)
    {
        var l = new List<PaBefund>(); void Z(bool f, string t, string a, string w = "", string teil = "") => l.Add(new(f, t, a, w, teil));
        if (b.Name.Trim().Length == 0) Z(true, "Gib dem Programm einen Namen.", "programm"); else if (!Kennungen().IsMatch(b.Kennung) || EwText.Geraetename(b.Kennung)) Z(true, "Die Kennung besteht aus Kleinbuchstaben, Ziffern und Bindestrich.", "programm"); if (!EwText.Version(b.Version)) Z(true, "Die Version braucht drei Zahlen, zum Beispiel 1.0.0.", "programm");
        foreach (var f in b.Fenster)
        {
            void E(PaElement e, bool fehler, string t) => Z(fehler, $"{Titel(e)}: {t}", "entwurf", f.Id, e.Id); var ft = f.Titel.Length > 0 ? f.Titel : f.Id; if (f.Titel.Trim().Length == 0) Z(true, "Ein Fenster braucht einen Titel.", "entwurf", f.Id); if (f.Elemente.Count == 0) Z(true, $"Im Fenster „{ft}“ ist noch nichts. Zieh ein Element hinein.", "entwurf", f.Id); if (f.MinB > f.B || f.MinH > f.H) Z(true, $"„{ft}“: Die kleinste Größe ist größer als das Fenster.", "entwurf", f.Id);
            var lagen = f.Elemente.ToDictionary(e => e, e => Kern.Lage(e.X, e.Y, e.B, e.H, e.Anker, f.MinB - f.B, f.MinH - f.H));
            foreach (var e in f.Elemente)
            {
                if (e.Art is "knopf" or "haken" or "text" && e.Text.Trim().Length == 0 && !(e.Art == "text" && b.Regeln.Any(r => r.Dann.Any(s => s.Ziel == e.Id)))) E(e, true, "Der Text fehlt."); if (e.Art is "feld" or "textfeld" or "auswahl" or "liste" or "bild" && e.Name.Trim().Length == 0) E(e, true, "Die Beschriftung fehlt. Bildschirmleser lesen sie vor."); if (e.Art == "auswahl" && e.Eintraege.Count(x => x.Trim().Length > 0) < 2) E(e, true, "Die Auswahl braucht mindestens zwei Einträge.");
                if (e.Art is not ("text" or "rahmen" or "bild") && (e.B < 24 || e.H < 24)) E(e, true, "Das ist zum Treffen zu klein. Mindestens 24 mal 24."); var (x, y, w, h) = lagen[e]; if (e.X + e.B > f.B || e.Y + e.H > f.H) E(e, true, "Es ragt aus dem Fenster."); else if (x < 0 || y < 0 || x + w > f.MinB + 0.5 || y + h > f.MinH + 0.5 || w < Math.Min(24, e.B) || h < Math.Min(20, e.H)) E(e, true, "Im kleinsten Fenster ist es abgeschnitten. Ändere die Anker oder die kleinste Größe.");
                foreach (var (thema, grund) in new[] { ("hell", "#FFFFFF"), ("dunkel", "#202020") }) if (e.Art == "text" && e.Farbe.Length > 0 && b.Thema is var t && (t == "system" || t == thema) && Kontrast(e.Farbe, grund) is var k && k < 4.5) E(e, true, $"Die Farbe ist auf {(thema == "hell" ? "hellem" : "dunklem")} Grund schlecht lesbar ({k.ToString("0.0", Kern.De)}, nötig sind 4,5).");
                if (e.Art == "knopf" && b.Regeln.All(r => r.Element != e.Id || r.Dann.Count == 0)) E(e, false, "Der Knopf tut noch nichts."); if (e.Merken && Regex.IsMatch(e.Id + " " + e.Name, "passw|kennwort|geheim|token|secret", RegexOptions.IgnoreCase)) E(e, false, "Gemerkte Werte liegen unverschlüsselt auf dem PC. Merk dir keine Passwörter.");
            }
            foreach (var m in f.Menue) { if (m.Text.Trim().Length == 0 || m.Gruppe.Trim().Length == 0) Z(true, "Ein Menüpunkt braucht Menü und Text.", "entwurf", f.Id, m.Id); else if (b.Regeln.All(r => r.Element != m.Id || r.Dann.Count == 0)) Z(false, $"Der Menüpunkt „{m.Text}“ tut noch nichts.", "entwurf", f.Id, m.Id); }
            var tasten = f.Elemente.Select(e => (e.Id, e.Taste)).Concat(f.Menue.Select(m => (m.Id, m.Taste))).Where(t => t.Taste.Length > 0).ToList(); var schreibt = f.Elemente.Any(e => e.Art is "feld" or "textfeld");
            foreach (var (id, t) in tasten) if (!Tasten().IsMatch(t)) Z(true, $"Schreib die Taste „{t}“ wie Strg+S, F5 oder Entf.", "entwurf", f.Id, id); else if (tasten.First(v => v.Taste == t).Id != id) Z(true, $"{t} ist im Fenster „{ft}“ doppelt vergeben.", "entwurf", f.Id, id); else if (schreibt && !t.StartsWith("Strg+", StringComparison.Ordinal) && !t.StartsWith("Alt+", StringComparison.Ordinal) && !Regex.IsMatch(t, @"^(Umschalt\+)?F\d+\z")) Z(true, $"Die Taste „{t}“ stört beim Tippen. Nimm sie mit Strg oder Alt.", "entwurf", f.Id, id); else if (schreibt && t is "Strg+C" or "Strg+V" or "Strg+X" or "Strg+A" or "Strg+Z") Z(true, $"{t} gehört in Textfeldern Windows. Nimm eine andere Taste.", "entwurf", f.Id, id);
            var d = f.Elemente.Where(e => e.Art != "rahmen").ToList(); for (var i = 0; i < d.Count; i++) for (var j = i + 1; j < d.Count; j++) { static bool Auf((double X, double Y, double B, double H) p, (double X, double Y, double B, double H) q) => p.X + 1 < q.X + q.B && q.X + 1 < p.X + p.B && p.Y + 1 < q.Y + q.H && q.Y + 1 < p.Y + p.H; if (Auf((d[i].X, d[i].Y, d[i].B, d[i].H), (d[j].X, d[j].Y, d[j].B, d[j].H)) || Auf(lagen[d[i]], lagen[d[j]])) E(d[j], false, $"Es liegt {(Auf((d[i].X, d[i].Y, d[i].B, d[i].H), (d[j].X, d[j].Y, d[j].B, d[j].H)) ? "" : "im kleinsten Fenster ")}über {Titel(d[i])}."); }
            static bool Bedienbar(PaElement e) => e.Art is not ("text" or "rahmen" or "bild"); if (!TabVonSelbst(f).Where(Bedienbar).SequenceEqual(f.Elemente.Where(Bedienbar))) Z(false, $"„{ft}“: Die Tabulatortaste springt kreuz und quer. „Tab-Reihenfolge ordnen“ hilft.", "entwurf", f.Id);
            if (f != b.Fenster[0] && b.Regeln.All(r => r.Dann.All(s => s.Tat != "fenster" || s.Ziel != f.Id))) Z(false, $"Das Fenster „{ft}“ wird nirgends geöffnet.", "regeln");
        }
        var aus = Ausloeser(b); var meth = MethodenIn(b.Code); var nm = Alle(b).ToDictionary(e => e.Id);
        foreach (var r in b.Regeln)
        {
            void R(bool f, string t) => Z(f, $"Regel {Kurz(Satz(b, r))}: {t}", "regeln", "", r.Id); if (aus.FirstOrDefault(a => a.Id == r.Element) is not { Id: not null } a || !a.Ereignisse.Contains(r.Ereignis)) R(true, "Der Auslöser passt nicht."); if (r.Dann.Count == 0) R(false, "Sie tut noch nichts.");
            foreach (var s in r.Dann) { var t = Tat(s.Tat); if (!ZielOk(b, t, s.Ziel)) R(true, $"Für „{t.Name}“ fehlt ein passendes Ziel."); if (s.Tat == "code" && !meth.Contains(s.Wert)) R(true, $"Die Methode „{s.Wert}“ steht nicht im eigenen Code."); if (s.Tat is "meldung" or "frage" or "rechne" or "dazu" && s.Wert.Trim().Length == 0) R(true, $"Bei „{t.Name}“ fehlt der Text."); }
            foreach (Match m in Verweise().Matches(string.Join(" ", r.Dann.Where(s => Tat(s.Tat).Wert.Length > 0).Select(s => s.Wert).Append(r.Links).Append(r.Rechts)))) if (m.Groups[1].Value is var n && (m.Groups[2].Success ? nm.GetValueOrDefault(n)?.Art != "liste" : n is not ("datum" or "uhrzeit") && !nm.ContainsKey(n) && b.Fenster.All(f => f.Menue.All(x => x.Id != n)))) R(false, $"{m.Value} gibt es nicht und bleibt als Text stehen.");
        }
        if (Kreis(b) is { } kreis) Z(true, $"„{string.Join("“ und „", kreis.Select(id => b.Fenster.First(f => f.Id == id).Titel))}“ öffnen sich beim Aufgehen gegenseitig. Nimm bei einem Fenster den Schritt „Fenster öffnen“ heraus.", "regeln", "", b.Regeln.First(r => r.Element == kreis[0] && r.Ereignis == "start" && r.Dann.Any(s => s.Tat == "fenster")).Id);
        return [.. l.OrderByDescending(x => x.Fehler)];
    }
}
