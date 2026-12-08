using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Konsole.Laufzeit;

namespace Trendo.Core.Entwickeln.Konsole;

public sealed class KbTeil
{
    public string Id { get; set; } = BizJson.NewId("t");
    public string Art { get; set; } = "option";
    public string Name { get; set; } = "";
    public string Kurz { get; set; } = "";
    public string Typ { get; set; } = "text";
    public string Hilfe { get; set; } = "";
    public bool Pflicht { get; set; }
    public bool Mehrfach { get; set; }
    public string Vorgabe { get; set; } = "";
    public string Umgebung { get; set; } = "";
    public List<string> Werte { get; set; } = [];
    public double? Min { get; set; }
    public double? Max { get; set; }
}

/// <summary>Ein Baustein. Was Ziel, A, B und An bedeuten, steht in <see cref="Konsolenbuch.Bausteine"/>. Wenn = leer heißt immer.</summary>
public sealed class KbSchritt
{
    public string Art { get; set; } = "drucke";
    public string Ziel { get; set; } = "";
    public string A { get; set; } = "";
    public string B { get; set; } = "";
    public bool An { get; set; }
    public string Wenn { get; set; } = "";
    public string WennName { get; set; } = "";
    public string WennWert { get; set; } = "";
}

public sealed class KbBefehl
{
    public string Id { get; set; } = BizJson.NewId("b");
    public string Eltern { get; set; } = "";
    public string Name { get; set; } = "";
    public string Hilfe { get; set; } = "";
    public List<KbTeil> Teile { get; set; } = [];
    public List<KbSchritt> Schritte { get; set; } = [];
}

public sealed class KbDatei { public string Name { get; set; } = ""; public string Inhalt { get; set; } = ""; }

/// <summary>Gespeicherter Testfall: ein Aufruf je Zeile im selben leeren Ordner, dazu Eingabedateien und das erwartete Ergebnis.</summary>
public sealed class KbFall
{
    public string Id { get; set; } = BizJson.NewId("f");
    public string Name { get; set; } = "";
    public string Aufrufe { get; set; } = "";
    public List<KbDatei> Dateien { get; set; } = [];
    public int Exit { get; set; }
    public string Ausgabe { get; set; } = "";
    public string Fehler { get; set; } = "";
}

public sealed class KbBuch
{
    public int V { get; set; } = 1;
    public string Name { get; set; } = "werkzeug";
    public string Hilfe { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Sprache { get; set; } = "csharp";
    /// <summary>Der erste Befehl ist das Programm selbst (Eltern leer). Alle anderen hängen darunter.</summary>
    public List<KbBefehl> Befehle { get; set; } = [];
    public List<KbFall> Faelle { get; set; } = [];
    public string Ansicht { get; set; } = "befehle";
    public string AktivBefehl { get; set; } = "";
    public string AktivTeil { get; set; } = "";
    public int AktivSchritt { get; set; } = -1;
    public string AktivFall { get; set; } = "";
    public string AktivDatei { get; set; } = "";
    public string AktivAufruf { get; set; } = "--help";
}

/// <summary>T-0825a STUDIO-CLI-01: Modell, Prüfung und Probelauf ohne Bauen. Die Laufzeit (<see cref="Programm"/>) ist dieselbe Datei, die ins C#-Projekt kommt.</summary>
public static partial class Konsolenbuch
{
    public static readonly (string Id, string Name)[] Ansichten = [("befehle", "Befehle"), ("probe", "Probelauf"), ("faelle", "Testfälle"), ("code", "Code")];
    public static readonly (string Id, string Name)[] Sprachen = [("csharp", "C#"), ("python", "Python"), ("rust", "Rust")];
    public static readonly (string Id, string Name)[] Arten = [("argument", "Angabe ohne Namen"), ("option", "Option mit Wert"), ("schalter", "Schalter"), ("zaehler", "Zähler (-vvv)")];
    public static readonly (string Id, string Name)[] Typen = [("text", "Text"), ("ganz", "Ganze Zahl"), ("zahl", "Zahl"), ("wahl", "Auswahl"), ("datei", "Vorhandene Datei"), ("ordner", "Vorhandener Ordner"), ("pfad", "Dateiname"), ("geheim", "Geheim (nur Umgebungsvariable)")];
    public static readonly (string Id, string Name)[] Vergleiche = [("", "immer"), ("da", "ist angegeben"), ("leer", "ist leer"), ("gleich", "ist gleich"), ("ungleich", "ist nicht gleich"), ("enthaelt", "enthält"), ("groesser", "ist größer als"), ("kleiner", "ist kleiner als")];
    /// <summary>Bezeichnung der Felder je Baustein. Leer heißt: Das Feld gibt es dort nicht. „f:“ ist eine Formel, „v:“ ein vorhandener Wert.</summary>
    public static readonly (string Id, string Name, string Ziel, string A, string B, string An)[] Bausteine =
    [
        ("drucke", "Text ausgeben", "", "Text", "", ""), ("jede", "Jede Zeile ausgeben", "v:Liste", "Text mit {nr} und {zeile}", "", ""), ("melde", "Hinweis in den Fehlerkanal", "", "Text", "", ""),
        ("rechne", "Rechnen", "Ergebnis heißt", "f:Formel", "", ""), ("setze", "Text merken", "Name", "Text", "", ""),
        ("lies", "Datei lesen", "Liste heißt", "Datei", "", "Fehlt die Datei, gilt sie als leer"), ("schreibe", "Datei schreiben", "v:Liste", "Datei", "", ""),
        ("haenge", "Zeile anhängen", "Liste", "Text", "", ""), ("entferne", "Zeile entfernen", "v:Liste", "f:Nummer", "", ""), ("filtere", "Nur Zeilen mit Text behalten", "v:Liste", "Text", "", "Umgekehrt: Zeilen mit dem Text weglassen"),
        ("ersetze", "Text ersetzen", "v:Liste", "Suchen", "Ersetzen durch", ""), ("sortiere", "Sortieren", "v:Liste", "", "", "Rückwärts"), ("kuerze", "Auf Anzahl kürzen", "v:Liste", "f:Höchstens", "", ""), ("worte", "In Wörter teilen", "Wörter heißen", "v:Aus Liste", "", ""),
        ("ende", "Beenden", "", "Text", "Exitcode 0 bis 125", ""),
    ];
    const int MaxText = 4000;

    [GeneratedRegex(@"^(?=.{1,31}\z)[a-z][a-z0-9]*(-[a-z][a-z0-9]*)*\z")] private static partial Regex Namen();
    [GeneratedRegex(@"^[A-Z_][A-Z0-9_]{0,60}\z")] private static partial Regex Umgebungen();
    [GeneratedRegex(@"\{\{|\}\}|\{([^{}]*)\}|[{}]")] private static partial Regex Platzhalter();
    static readonly HashSet<string> Gesperrt = ["test", "core", "std", "alloc", "proc-macro", "build", "deps", "examples", "incremental", "as", "break", "const", "continue", "crate", "else", "enum", "extern", "false", "fn", "for", "if", "impl", "in", "let", "loop", "match", "mod", "move", "mut", "pub", "ref", "return", "self", "static", "struct", "super", "trait", "true", "type", "unsafe", "use", "where", "while", "async", "await", "dyn", "abstract", "become", "box", "do", "final", "macro", "override", "priv", "typeof", "unsized", "virtual", "yield", "try", "gen"];
    public static bool NameOk(string n) => Namen().IsMatch(n);

    public static KbBefehl Wurzel(KbBuch b) => b.Befehle[0];
    public static KbBefehl Befehl(KbBuch b) => b.Befehle.FirstOrDefault(x => x.Id == b.AktivBefehl) ?? b.Befehle[0];
    public static KbTeil? Teil(KbBuch b) => Befehl(b).Teile.FirstOrDefault(t => t.Id == b.AktivTeil);
    public static KbFall? Fall(KbBuch b) => b.Faelle.FirstOrDefault(f => f.Id == b.AktivFall) ?? b.Faelle.FirstOrDefault();
    public static List<KbBefehl> Unter(KbBuch b, string id) => [.. b.Befehle.Where(x => x.Eltern == id)];
    public static List<KbBefehl> Kette(KbBuch b, KbBefehl x) { var l = new List<KbBefehl> { x }; while (b.Befehle.FirstOrDefault(y => y.Id == l[0].Eltern) is { } e && l.Count < 10) l.Insert(0, e); return l; }
    public static string Weg(KbBuch b, KbBefehl x) => string.Join(" ", Kette(b, x).Select((y, i) => i == 0 ? b.Name : y.Name));

    public static JsonObject Json(KbBuch b) => BizJson.To(b);
    /// <summary>Liest das Dokument und weist kaputte Dateien ab. Inhaltliche Lücken (fehlender Name …) bleiben erlaubt und stehen in <see cref="Pruefen"/>.</summary>
    public static KbBuch Lesen(JsonObject d)
    {
        var b = BizJson.From<KbBuch>(d); if (b.V > 1) throw new InvalidDataException("Dieses Programm wurde mit einer neueren Fassung von Trendo gespeichert. Aktualisiere Trendo."); if (Struktur(b) is { } p) throw new InvalidDataException(p); return b;
    }
    public static string? Struktur(KbBuch b)
    {
        static bool Lang(params string?[] t) => t.Any(x => x is null || x.Length > MaxText);
        if (b.Befehle is null || b.Faelle is null || b.Befehle.Count is 0 or > 120 || b.Faelle.Count > 300) return "Das Projekt hat keinen oder zu viele Befehle (höchstens 120) oder Testfälle (höchstens 300).";
        if (Lang(b.Name, b.Hilfe, b.Version, b.AktivAufruf, b.AktivBefehl, b.AktivDatei, b.AktivFall, b.AktivTeil) || Sprachen.All(s => s.Id != b.Sprache) || Ansichten.All(a => a.Id != b.Ansicht)) return "Die Angaben zum Programm sind ungültig.";
        if (b.Befehle[0].Eltern != "" || b.Befehle.Skip(1).Any(x => x.Eltern == "") || b.Befehle.Select(x => x.Id).Distinct().Count() != b.Befehle.Count) return "Der Befehlsbaum ist beschädigt.";
        foreach (var x in b.Befehle)
        {
            if (Lang(x.Id, x.Eltern, x.Name, x.Hilfe) || x.Teile is null || x.Schritte is null || x.Teile.Count > 60 || x.Schritte.Count > 200) return "Ein Befehl ist ungültig (höchstens 60 Angaben und 200 Bausteine).";
            var k = Kette(b, x); if (k.Count > 5 || k[0].Id != b.Befehle[0].Id) return "Befehle lassen sich höchstens vier Ebenen tief schachteln.";
            foreach (var t in x.Teile) if (Lang(t.Id, t.Name, t.Kurz, t.Hilfe, t.Vorgabe, t.Umgebung) || t.Werte is null || t.Werte.Count > 100 || Lang([.. t.Werte]) || Arten.All(a => a.Id != t.Art) || Typen.All(a => a.Id != t.Typ) || !(Math.Abs(t.Min ?? 0) < 1e15 && Math.Abs(t.Max ?? 0) < 1e15)) return $"Eine Angabe von „{x.Name}“ ist ungültig.";
            foreach (var s in x.Schritte) if (Lang(s.Ziel, s.A, s.B, s.Wenn, s.WennName, s.WennWert) || Bausteine.All(a => a.Id != s.Art) || Vergleiche.All(a => a.Id != s.Wenn)) return $"Ein Baustein von „{x.Name}“ ist ungültig.";
        }
        foreach (var f in b.Faelle) if (Lang(f.Id, f.Name, f.Aufrufe) || f.Ausgabe is null || f.Fehler is null || f.Ausgabe.Length > 100_000 || f.Fehler.Length > 100_000 || f.Dateien is null || f.Dateien.Count > 20 || f.Dateien.Any(d => d is null || Lang(d.Name) || d.Inhalt is null || d.Inhalt.Length > 100_000)) return $"Der Testfall „{f.Name}“ ist ungültig."; else foreach (var d in f.Dateien) try { EwDateien.Unter("x", d.Name); if (d.Name != d.Name.Trim()) return $"Der Testfall „{f.Name}“ hat einen ungültigen Dateinamen."; } catch (InvalidDataException) { return $"Der Testfall „{f.Name}“ will eine Datei außerhalb seines Ordners anlegen oder hat einen ungültigen Dateinamen."; }
        return null;
    }

    /// <summary>Befund mit Ort, damit ein Klick dorthin springt.</summary>
    public sealed record Befund(string Befehl, string Teil, int Schritt, string Text, bool Fehler);

    public static List<Befund> Pruefen(KbBuch b)
    {
        var r = new List<Befund>(); var w = b.Befehle[0].Id; void F(string t, string bef = "", string teil = "", int s = -1, bool hart = true) => r.Add(new(bef.Length == 0 ? w : bef, teil, s, t, hart));
        if (!NameOk(b.Name) || EwText.Geraetename(b.Name) || Gesperrt.Contains(b.Name)) F($"Der Programmname „{b.Name}“ geht nicht. Nimm Kleinbuchstaben, Ziffern und Bindestrich, zum Beispiel „mein-werkzeug“."); if (!EwText.Version(b.Version)) F("Die Version braucht drei Zahlen, zum Beispiel 1.0.0."); if (b.Hilfe.Trim().Length == 0) F("Beschreibe in einem Satz, was das Programm macht.", hart: false);
        foreach (var x in b.Befehle)
        {
            var unter = Unter(b, x.Id); var kette = Kette(b, x); var wo = x.Id == w ? "Das Programm" : $"„{x.Name}“"; void B(string t, string teil = "", int s = -1, bool hart = true) => F(t, x.Id, teil, s, hart);
            if (x.Id != w) { if (!NameOk(x.Name)) B($"Der Befehlsname „{x.Name}“ geht nicht. Nimm Kleinbuchstaben, Ziffern und Bindestrich."); if (x.Name is "hilfe" or "help") B("„hilfe“ und „help“ zeigt jedes Programm schon selbst. Nimm einen anderen Namen."); if (b.Befehle.Any(y => y != x && y.Eltern == x.Eltern && y.Name == x.Name)) B($"„{x.Name}“ gibt es auf dieser Ebene zweimal."); if (x.Hilfe.Trim().Length == 0) B($"{wo} hat noch keinen Hilfetext.", hart: false); }
            if (unter.Count > 0 && (x.Schritte.Count > 0 || x.Teile.Any(t => t.Art == "argument"))) B($"{wo} hat Unterbefehle. Bausteine und Angaben ohne Namen gehören dann in die Unterbefehle."); if (unter.Count == 0 && x.Schritte.Count == 0) B($"{wo} tut noch nichts. Füg einen Baustein dazu.", hart: false);
            var namen = kette.SelectMany(k => k.Teile).ToList(); var weg = false; var viele = false;
            foreach (var t in x.Teile)
            {
                void T(string s, bool hart = true) => B(s, t.Id, hart: hart); var n = t.Art == "argument" ? $"<{t.Name}>" : "--" + t.Name; if (!NameOk(t.Name) || t.Name is "nr" or "zeile") { T($"Der Name „{t.Name}“ geht nicht. Nimm Kleinbuchstaben, Ziffern und Bindestrich („nr“ und „zeile“ sind vergeben)."); continue; }
                if (t.Name is "help" or "version") T($"„{t.Name}“ hat jedes Programm schon selbst. Nimm einen anderen Namen."); if (t.Umgebung == Grenze.Name) T($"{n}: Die Umgebungsvariable {Grenze.Name} ist vergeben.");
                if (namen.Count(y => y.Name == t.Name) > 1) T($"{n} gibt es in diesem Befehl oder darüber schon."); if (t.Kurz.Length > 0 && (t.Kurz.Length != 1 || !char.IsAsciiLetter(t.Kurz[0]))) T($"{n}: Der Kurzname ist genau ein Buchstabe."); if (t.Kurz.Length > 0 && namen.Count(y => y.Kurz == t.Kurz) > 1) T($"{n}: Der Kurzname -{t.Kurz} ist schon vergeben."); if (t.Art == "argument" && t.Kurz.Length > 0) T($"{n}: Angaben ohne Namen haben keinen Kurznamen.");
                if (t.Art == "argument") { if (viele) T($"{n}: Nach einer Angabe, die mehrfach vorkommen darf, kann keine weitere stehen."); if (t.Pflicht && weg) T($"{n}: Pflichtangaben stehen vor den freiwilligen."); weg |= !t.Pflicht; viele |= t.Mehrfach; }
                if (t.Typ == "geheim" && (t.Art != "option" || !Umgebungen().IsMatch(t.Umgebung))) T($"{n}: Geheimes kommt nur aus einer Umgebungsvariable, zum Beispiel MEIN_SCHLUESSEL."); if (t.Typ == "geheim" && t.Vorgabe.Length > 0) T($"{n}: Für Geheimes gibt es keine Vorgabe."); if (t.Umgebung.Length > 0 && !Umgebungen().IsMatch(t.Umgebung)) T($"{n}: Eine Umgebungsvariable besteht aus Großbuchstaben, Ziffern und Unterstrich.");
                if (t.Typ != "geheim" && t.Art == "option" && Regex.IsMatch(t.Name, "passwor|kennwort|geheim|token|secret|api-?key|schluessel")) T($"{n}: Geheimes im Aufruf bleibt im Verlauf der Konsole stehen. Nimm den Typ „Geheim“.", false);
                if (t.Typ == "wahl" && (t.Werte.Count == 0 || t.Werte.Any(v => v.Trim().Length == 0 || v.Any(char.IsControl)))) T($"{n}: Trag die erlaubten Werte ein."); if (t.Min > t.Max) T($"{n}: Der kleinste Wert ist größer als der größte."); if (t.Hilfe.Trim().Length == 0) T($"{n} hat noch keinen Hilfetext.", false);
                if (t.Vorgabe.Length > 0 && t.Art is "argument" or "option") { if (t.Vorgabe.Any(char.IsControl)) T($"{n}: Die Vorgabe darf keinen Zeilenumbruch haben."); else if (t.Typ is "ganz" or "zahl" && (Zahlen.Unklar(t.Vorgabe) || Zahlen.Lies(t.Vorgabe) is not { } z || t.Typ == "ganz" && z != Math.Floor(z) || z < t.Min || z > t.Max) || t.Typ == "wahl" && !t.Werte.Contains(t.Vorgabe)) T($"{n}: Die Vorgabe „{t.Vorgabe}“ passt nicht zum Typ."); if (t.Pflicht) T($"{n}: Mit Vorgabe ist die Angabe keine Pflicht mehr.", false); }
            }
            var da = namen.Select(t => t.Name).ToHashSet(StringComparer.Ordinal); var i = -1;
            foreach (var s in x.Schritte)
            {
                i++; var nr = i; void S(string t) => B($"Baustein {nr + 1}: {t}", s: nr); var d = Bausteine.First(y => y.Id == s.Art); var mehr = s.Art == "jede" ? new[] { "nr", "zeile" } : [];
                void Wert(string n) { if (!da.Contains(n)) S(n.Length == 0 ? "Es fehlt die Auswahl, womit gearbeitet wird." : $"„{n}“ gibt es an dieser Stelle noch nicht."); }
                void Text(string t) { if (t.Any(c => c is '\r' or '\0')) S("Der Text enthält ein ungültiges Zeichen."); foreach (Match m in Platzhalter().Matches(t)) if (m.Value is "{" or "}") S("Eine geschweifte Klammer ist nicht geschlossen. Für das Zeichen selbst schreib {{ oder }}."); else if (m.Groups[1].Success && !da.Contains(m.Groups[1].Value) && !mehr.Contains(m.Groups[1].Value)) S($"{m.Value} gibt es an dieser Stelle nicht."); }
                void Feld(string art, string t) { if (art.StartsWith("f:", StringComparison.Ordinal)) { try { foreach (var v in KbFormel.Lesen(t).Namen()) Wert(v); } catch (ArgumentException e) { S(e.Message); } } else if (art.StartsWith("v:", StringComparison.Ordinal)) Wert(t); else if (art.Length > 0 && !(s.Art == "ende" && art == d.B)) Text(t); }
                if (s.Wenn.Length > 0) { Wert(s.WennName); if (s.Wenn is not ("da" or "leer")) Text(s.WennWert); }
                Feld(d.A, s.A); Feld(d.B, s.B); if (s.Art is "lies" or "schreibe" && s.A.Trim().Length == 0) S("Es fehlt der Dateiname."); if (s.Art == "ende" && !(int.TryParse(s.B, NumberStyles.None, CultureInfo.InvariantCulture, out var code) && code <= 125)) S("Der Exitcode ist eine Zahl von 0 bis 125.");
                if (d.Ziel.StartsWith("v:", StringComparison.Ordinal)) Wert(s.Ziel); else if (d.Ziel.Length > 0) { if (!NameOk(s.Ziel) || s.Ziel is "nr" or "zeile") S($"Der Name „{s.Ziel}“ geht nicht. Nimm Kleinbuchstaben, Ziffern und Bindestrich."); else da.Add(s.Ziel); }
            }
        }
        return r;
    }
    public static void Bereit(KbBuch b) { if (Pruefen(b).FirstOrDefault(p => p.Fehler) is { } f) throw new InvalidOperationException(f.Text); }

    // ---------------- Probelauf ohne Bauen ----------------

    public static Programm Bauen(KbBuch b)
    {
        Laufzeit.Befehl Eins(KbBefehl x, bool w)
        {
            var n = new Laufzeit.Befehl(w ? b.Name : x.Name, EwText.Heil(w ? b.Hilfe : x.Hilfe), x.Schritte.Count == 0 ? null : l => Tun(l, x.Schritte));
            n.Teile.AddRange(x.Teile.Select(t => new Teil(t.Art, t.Name, t.Kurz, t.Typ, EwText.Heil(t.Hilfe)) { Pflicht = t.Pflicht, Mehrfach = t.Mehrfach, Vorgabe = EwText.Heil(t.Vorgabe), Umgebung = t.Umgebung, Werte = t.Typ == "wahl" ? [.. t.Werte.Select(EwText.Heil)] : [], Min = t.Typ is "ganz" or "zahl" ? t.Min : null, Max = t.Typ is "ganz" or "zahl" ? t.Max : null })); n.Unter.AddRange(Unter(b, x.Id).Select(u => Eins(u, false))); return n;
        }
        return new(b.Version, Eins(b.Befehle[0], true));
    }
    /// <summary>Der Hilfetext eines Befehls. Führt nichts aus und fasst keine Datei an.</summary>
    public static string Hilfetext(KbBuch b, KbBefehl x) => Bauen(b).Hilfetext([.. Kette(b, x).Skip(1).Select(y => y.Name)]);
    static void Tun(Lauf l, List<KbSchritt> schritte)
    {
        foreach (var s in schritte)
        {
            if (s.Wenn.Length > 0 && !l.Ist(s.WennName, s.Wenn, EwText.Heil(s.WennWert))) continue; string a = EwText.Heil(s.A), b = EwText.Heil(s.B); double F() => KbFormel.Lesen(a).Rechnen(l);
            switch (s.Art)
            {
                case "drucke": l.Drucke(a); break; case "melde": l.Melde(a); break; case "jede": l.Jede(s.Ziel, a); break; case "setze": l.Setze(s.Ziel, a); break; case "rechne": l.Rechne(s.Ziel, F()); break; case "lies": l.Lies(s.Ziel, a, s.An); break; case "schreibe": l.Schreibe(s.Ziel, a); break;
                case "haenge": l.Haenge(s.Ziel, a); break; case "entferne": l.Entferne(s.Ziel, F()); break; case "filtere": l.Filtere(s.Ziel, a, s.An); break; case "ersetze": l.Ersetze(s.Ziel, a, b); break; case "sortiere": l.Sortiere(s.Ziel, s.An); break; case "kuerze": l.Kuerze(s.Ziel, F()); break; case "worte": l.Worte(s.Ziel, a); break;
                case "ende": l.Beende(int.Parse(b, CultureInfo.InvariantCulture), a); break;
            }
        }
    }

    /// <param name="Draussen">Das Programm wollte Dateien außerhalb des Probeordners.</param>
    public sealed record Probe(int Exit, string Ausgabe, string Fehler, string Womit, bool ZeitUm = false, bool Draussen = false, bool ZuViel = false);
    /// <summary>T-0825i: So viele Zeichen darf die Sofort-Probe bewegen. Mehrere Aufrufe teilen sich einen Vorrat, damit auch ein fremdes Dokument Trendo nicht lahmlegt.</summary>
    public sealed class Vorrat { public double Rest = 20_000_000; }
    /// <summary>Sofort-Probe in Trendo: Dateien liest und schreibt sie nur im Probeordner, Umgebungsvariablen des PCs sieht sie nicht.</summary>
    public static Probe Sofort(KbBuch b, string[] args, string ordner, Vorrat? vorrat = null)
    {
        var v = vorrat ?? new(); var zuViel = (v.Rest -= 10_000) < 0; const string voll = "Die Sofort-Probe hört hier auf: Der Aufruf bewegt zu viel Text."; if (zuViel) return new(1, "", voll + "\n", "Sofort-Probe", ZuViel: true);
        Bereit(b); var p = Bauen(b); p.Umgebung = _ => null; p.Menge = n => { if ((v.Rest -= n) < 0) { zuViel = true; throw new Ende(1, voll); } }; var wurzel = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ordner)) + Path.DirectorySeparatorChar; var draussen = false;
        // Dieselbe Grenze wie im gestarteten Programm. Jede Ausnahme dabei zählt als „draußen“.
        p.Pfad = f => { try { return Grenze.Pfad(f, wurzel); } catch (Exception e) { draussen = true; throw new UnauthorizedAccessException("draußen", e); } };
        using var aus = new MemoryStream(); using var err = new MemoryStream(); var c = p.Start([.. args.Select(EwText.Heil)], aus, err); if (draussen) err.Write("Die Sofort-Probe sieht nur Dateien im Probeordner.\n"u8);
        return new(c, Encoding.UTF8.GetString(aus.ToArray()), Encoding.UTF8.GetString(err.ToArray()), "Sofort-Probe", false, draussen, zuViel);
    }

    /// <summary>Zeilen eines Testfalls als Aufrufe. Der Programmname am Anfang darf fehlen.</summary>
    public static List<string[]> Aufrufe(KbBuch b, string text) => [.. EwText.Heil(text).Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(z => { var w = EwText.Woerter(z); return w.Length > 0 && w[0] == b.Name ? w[1..] : w; })];
    public static void FallOrdner(KbFall f, string ordner) { Directory.CreateDirectory(ordner); foreach (var d in f.Dateien) { var z = EwDateien.Unter(ordner, d.Name); Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.WriteAllText(z, d.Inhalt, new UTF8Encoding(false)); } }
    /// <summary>Führt alle Aufrufe eines Falls nacheinander aus. Die Ausgaben zählen zusammen, der Exitcode ist der letzte.</summary>
    public static async Task<Probe> FallLauf(KbBuch b, KbFall f, string ordner, Func<string[], string, Task<Probe>> lauf)
    {
        FallOrdner(f, ordner); string a = "", e = ""; Probe? p = null; foreach (var w in Aufrufe(b, f.Aufrufe)) { var weg = p?.Draussen ?? false; p = await lauf(w, ordner).ConfigureAwait(false); p = p with { Draussen = weg || p.Draussen }; a += p.Ausgabe; e += p.Fehler; if (p.ZeitUm || p.ZuViel) break; } return p is null ? throw new InvalidOperationException($"„{f.Name}“ hat noch keinen Aufruf.") : p with { Ausgabe = a, Fehler = e };
    }
    public static string? Abweichung(KbFall f, Probe p) => p.ZeitUm ? "Zeitlimit erreicht" : p.ZuViel ? "Zu viel Text für die Sofort-Probe" : p.Exit != f.Exit ? $"Exitcode {p.Exit} statt {f.Exit}" : p.Ausgabe != f.Ausgabe ? "Ausgabe weicht ab" : p.Fehler != f.Fehler ? "Fehlerkanal weicht ab" : null;
}

/// <summary>Formel aus Zahlen, Werten, + - * / % und Klammern sowie rund, boden, wurzel, abs, min, max, anzahl und laenge. Alle Sprachen rechnen sie in derselben Reihenfolge.</summary>
public sealed class KbFormel
{
    string _art = ""; double _zahl; string _name = ""; KbFormel[] _teile = [];
    static readonly Dictionary<string, int> Funktionen = new() { ["rund"] = 2, ["boden"] = 1, ["wurzel"] = 1, ["abs"] = 1, ["min"] = 2, ["max"] = 2 };
    public const string Hilfe = "+ - * / % ( ), rund(x, 2), boden(x), wurzel(x), abs(x), min(a, b), max(a, b), anzahl(liste), laenge(text)";

    public static KbFormel Lesen(string t)
    {
        if (t.Length > 500) throw new ArgumentException("Die Formel ist zu lang."); var i = 0; var tief = 0; void Weg() { while (i < t.Length && char.IsWhiteSpace(t[i])) i++; } bool Nimm(char c) { Weg(); if (i >= t.Length || t[i] != c) return false; i++; return true; } ArgumentException Falsch() => new(i >= t.Length ? "Die Formel ist unvollständig." : $"Die Formel ist ab „{t[i..Math.Min(t.Length, i + 12)]}“ nicht lesbar.");
        KbFormel Summe() { var l = Produkt(); while (true) { if (Nimm('+')) l = new() { _art = "+", _teile = [l, Produkt()] }; else if (Nimm('-')) l = new() { _art = "-", _teile = [l, Produkt()] }; else return l; } }
        KbFormel Produkt() { var l = Vorzeichen(); while (true) { if (Nimm('*')) l = new() { _art = "*", _teile = [l, Vorzeichen()] }; else if (Nimm('/')) l = new() { _art = "teile", _teile = [l, Vorzeichen()] }; else if (Nimm('%')) l = new() { _art = "rest", _teile = [l, Vorzeichen()] }; else return l; } }
        KbFormel Vorzeichen() { if (++tief > 60) throw new ArgumentException("Die Formel ist zu tief verschachtelt."); var r = Nimm('-') ? new() { _art = "neg", _teile = [Vorzeichen()] } : Wert(); tief--; return r; }
        KbFormel Wert()
        {
            if (Nimm('(')) { var s = Summe(); return Nimm(')') ? s : throw Falsch(); } Weg(); var a = i; while (i < t.Length && (char.IsAsciiDigit(t[i]) || t[i] == '.')) i++;
            if (i > a) return Zahlen.Lies(t[a..i]) is { } z ? new() { _art = "zahl", _zahl = z } : throw new ArgumentException($"„{t[a..i]}“ ist keine gültige Zahl."); while (i < t.Length && (char.IsAsciiLetterOrDigit(t[i]) || t[i] == '-' && i + 1 < t.Length && char.IsAsciiLetter(t[i + 1]) && i > a)) i++; if (i == a) throw Falsch(); var n = t[a..i];
            if (!Nimm('(')) return new() { _art = "wert", _name = n }; if (n is "anzahl" or "laenge") { Weg(); a = i; while (i < t.Length && (char.IsAsciiLetterOrDigit(t[i]) || t[i] == '-')) i++; var v = t[a..i]; return Nimm(')') ? new() { _art = n, _name = v } : throw Falsch(); }
            if (!Funktionen.TryGetValue(n, out var zahl)) throw new ArgumentException($"„{n}(…)“ gibt es nicht. Möglich: {Hilfe}"); var l = new List<KbFormel> { Summe() }; while (Nimm(',') || Nimm(';')) l.Add(Summe()); return Nimm(')') && l.Count == zahl ? new() { _art = n, _teile = [.. l] } : throw new ArgumentException($"{n} braucht {(zahl == 1 ? "eine Angabe" : "zwei Angaben")} in Klammern.");
        }
        var f = Summe(); Weg(); return i == t.Length ? f : throw Falsch();
    }

    public IEnumerable<string> Namen() => (_name.Length > 0 || _art is "anzahl" or "laenge" ? new[] { _name } : []).Concat(_teile.SelectMany(t => t.Namen()));
    public double Rechnen(Lauf l)
    {
        double T(int i) => _teile[i].Rechnen(l);
        return _art switch { "zahl" => _zahl, "wert" => l.Zahl(_name), "anzahl" => l.Anzahl(_name), "laenge" => l.Laenge(_name), "neg" => -T(0), "+" => T(0) + T(1), "-" => T(0) - T(1), "*" => T(0) * T(1), "teile" => Zahlen.Teile(T(0), T(1)), "rest" => Zahlen.Rest(T(0), T(1)), "rund" => Zahlen.Rund(T(0), T(1)), "boden" => Zahlen.Boden(T(0)), "wurzel" => Zahlen.Wurzel(T(0)), "abs" => Math.Abs(T(0)), "min" => Math.Min(T(0), T(1)), _ => Math.Max(T(0), T(1)) };
    }

    /// <summary>Die Formel als Quelltext. Werte liest „l“, die Hilfsfunktionen stehen in der Laufzeit der Sprache.</summary>
    public string Code(string sprache)
    {
        string T(int i, int rang) { var t = _teile[i]; var c = t.Code(sprache); return t.Rang < rang ? $"({c})" : c; } string F(string cs, string py, string rs) => sprache == "csharp" ? cs : sprache == "python" ? py : rs; var alle = string.Join(", ", _teile.Select(t => t.Code(sprache))); string H(string n, bool fehler) => F($"Zahlen.{char.ToUpperInvariant(n[0])}{n[1..]}({alle})", $"{n}({alle})", $"{n}({alle}){(fehler ? "?" : "")}"); var name = $"\"{_name}\"";
        return _art switch
        {
            "zahl" => ((decimal)_zahl).ToString("0.0##########################", CultureInfo.InvariantCulture), "wert" => F($"l.Zahl({name})", $"l.zahl({name})", $"l.zahl({name})?"), "anzahl" or "laenge" => F($"l.{char.ToUpperInvariant(_art[0])}{_art[1..]}({name})", $"l.{_art}({name})", $"l.{_art}({name})"),
            "neg" => "-" + T(0, 3), "+" or "-" => $"{T(0, 1)} {_art} {T(1, 2)}", "*" => $"{T(0, 2)} * {T(1, 3)}", "teile" or "rest" or "wurzel" => H(_art, true), "rund" or "boden" => H(_art, false),
            "abs" => F($"Math.Abs({alle})", $"abs({alle})", $"betrag({alle})"), _ => F($"Math.{char.ToUpperInvariant(_art[0])}{_art[1..]}({alle})", $"{_art}({alle})", $"f64::{_art}({alle})"),
        };
    }
    int Rang => _art switch { "+" or "-" => 1, "*" => 2, "neg" => 2, _ => 3 };
}
