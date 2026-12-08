using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Server;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.Core.Entwickeln.Chatbot;

/// <summary>Antwort zum Anklicken (Auswahl) oder eine Regel (Bedingung).</summary>
public sealed class CbWeg { public string Text { get; set; } = ""; public string Ziel { get; set; } = ""; public string Variable { get; set; } = ""; public string Vergleich { get; set; } = "gleich"; public string Wert { get; set; } = ""; }
public sealed class CbSchritt { public string Id { get; set; } = ""; public string Art { get; set; } = "nachricht"; public string Name { get; set; } = ""; public string Text { get; set; } = ""; public string Variable { get; set; } = ""; public string Eingabe { get; set; } = "text"; public string Nach { get; set; } = ""; public List<CbWeg> Wege { get; set; } = []; public double X { get; set; } public double Y { get; set; } }
/// <summary>Wissenstext. Er wird nur durchsucht und gezeigt, nie als Anweisung gelesen. <see cref="Datei"/>: von der Person eingelesen.</summary>
public sealed class CbText { public string Id { get; set; } = ""; public string Titel { get; set; } = ""; public string Text { get; set; } = ""; public string Woerter { get; set; } = ""; public bool Datei { get; set; } }
public sealed class CbFall { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public List<string> Eingaben { get; set; } = []; public string Erwartet { get; set; } = ""; public bool OhneAntwort { get; set; } }
public sealed class CbOffen { public string Frage { get; set; } = ""; public int Zahl { get; set; } = 1; }

/// <summary>T-0825c: Dokument von „Chatbots bauen“.</summary>
public sealed class CbBuch
{
    public int V { get; set; } = 1; public string Name { get; set; } = "Mein Chatbot"; public string Start { get; set; } = ""; public List<CbSchritt> Schritte { get; set; } = []; public List<CbText> Wissen { get; set; } = []; public List<CbFall> Faelle { get; set; } = []; public List<CbOffen> Offen { get; set; } = [];
    public string Nichts { get; set; } = "Dazu habe ich nichts gefunden."; public string Hinweis { get; set; } = ""; public string Farbe { get; set; } = "#D9A82E"; public double Schwelle { get; set; } = 0.5; public bool Merken { get; set; }
    public string KontaktName { get; set; } = ""; public string KontaktMail { get; set; } = ""; public string KontaktTelefon { get; set; } = ""; public string KontaktWeb { get; set; } = "";
    public string Notiz { get; set; } = ""; public string Ansicht { get; set; } = "ablauf"; public string Aktiv { get; set; } = ""; public string Text { get; set; } = "";
}
public sealed record CbFund(bool Schwer, string Schritt, string Text);

/// <summary>Regeln, Plan und Prüfung des Gesprächsablaufs.</summary>
public static partial class ChatbotPlan
{
    public const string Mensch = "Mit einem Menschen sprechen", Fertig = "Fertig", Offenlegung = "Du sprichst mit einem Chatbot, nicht mit einem Menschen.";
    public static readonly (string Id, string Name)[] Ansichten = [("ablauf", "Ablauf"), ("wissen", "Wissen"), ("gespraech", "Testgespräch"), ("faelle", "Testfälle"), ("offen", "Offene Fragen"), ("aussehen", "Kontakt und Aussehen")];
    public static readonly (string Id, string Name, string Farbe)[] Arten = [("nachricht", "Nachricht", "#8FB7E0"), ("auswahl", "Auswahl", "#E8C767"), ("frage", "Frage", "#D8A35C"), ("wissen", "Wissen fragen", "#8CC79A"), ("bedingung", "Bedingung", "#C39AD6"), ("setzen", "Wert merken", "#A3A7AE"), ("mensch", "An einen Menschen", "#E08F8F"), ("ende", "Ende", "#8C929B")];
    public static readonly (string Id, string Name)[] Eingaben = [("text", "Text"), ("zahl", "Zahl"), ("email", "E-Mail-Adresse"), ("datum", "Datum")];
    public static readonly (string Id, string Name)[] Vergleiche = [("gleich", "ist gleich"), ("ungleich", "ist nicht"), ("enthaelt", "enthält"), ("groesser", "ist größer als"), ("kleiner", "ist kleiner als"), ("leer", "ist leer")];
    [GeneratedRegex(@"\A[a-z0-9]{1,20}\z")] private static partial Regex Kurz();
    [GeneratedRegex(@"\A[a-zäöüß][a-zäöüß0-9_]{0,29}\z")] private static partial Regex VarName();
    [GeneratedRegex(@"\A#[0-9A-Fa-f]{6}\z")] private static partial Regex Farbwert();
    [GeneratedRegex(@"\{([a-zäöüß][a-zäöüß0-9_]{0,29})\}")] public static partial Regex Platzhalter();
    [GeneratedRegex(@"\A[^\s@<>""'?&%]{1,64}@[^\s@<>""'?&%]{1,180}\.[^\s@<>""'?&%]{2,20}\z")] private static partial Regex Mail();
    [GeneratedRegex(@"\A[+0-9][0-9 /()\-]{3,30}\z")] private static partial Regex Telefon();
    public static string ArtName(string a) => Arten.First(x => x.Id == a).Name;

    public static JsonObject Json(CbBuch b) => BizJson.To(b);
    public static CbBuch Lesen(JsonObject d) { var b = BizJson.From<CbBuch>(d); return Problem(b) is { } p ? throw new InvalidDataException(p) : b; }
    static bool T(string? t, int max) => t is not null && t.Length <= max && !t.Any(c => char.IsControl(c) && c is not '\n' and not '\t');
    public static string? Problem(CbBuch b)
    {
        if (b.V != 1) return "Diese Datei stammt aus einer anderen Version.";
        if (b.Schritte is null || b.Wissen is null || b.Faelle is null || b.Offen is null || b.Schritte.Any(s => s?.Wege is null || s.Wege.Any(w => w is null)) || b.Wissen.Any(w => w is null) || b.Faelle.Any(f => f?.Eingaben is null) || b.Offen.Any(o => o is null)) return "Im Dokument fehlen Angaben.";
        if (b.Schritte.Count > 300) return "Mehr als 300 Schritte gehen nicht.";
        if (b.Wissen.Count > 300) return "Mehr als 300 Wissenstexte gehen nicht.";
        if (b.Faelle.Count > 300) return "Mehr als 300 Testfälle gehen nicht.";
        if (b.Offen.Count > 500) return "Mehr als 500 offene Fragen gehen nicht.";
        if (b.Wissen.Sum(w => (long)(w.Text?.Length ?? 0)) > 3_000_000) return "Die Wissenstexte sind zusammen zu groß.";
        if (!T(b.Name, 60) || b.Name.Trim().Length == 0) return "Der Chatbot braucht einen Namen mit höchstens 60 Zeichen.";
        if (!T(b.Nichts, 500) || b.Nichts.Trim().Length == 0) return "Trag ein, was der Bot sagt, wenn er nichts findet.";
        if (!T(b.Hinweis, 500) || !T(b.Notiz, 20_000) || b.Aktiv is null || b.Text is null || b.Start is null) return "Ein Text ist zu lang oder fehlt.";
        if (b.Farbe is null || !Farbwert().IsMatch(b.Farbe)) return "Die Farbe steht so: #D9A82E";
        if (!double.IsFinite(b.Schwelle) || b.Schwelle is < 0.2 or > 1) return "Die Trefferschwelle liegt zwischen 20 und 100 Prozent.";
        if (Ansichten.All(a => a.Id != b.Ansicht)) return "Diese Ansicht gibt es nicht.";
        if (!T(b.KontaktName, 80) || b.KontaktMail is null || b.KontaktTelefon is null || b.KontaktWeb is null) return "Der Kontakt ist nicht lesbar.";
        if (b.KontaktMail.Length > 0 && !Mail().IsMatch(b.KontaktMail)) return "Die E-Mail-Adresse stimmt nicht.";
        if (b.KontaktTelefon.Length > 0 && !Telefon().IsMatch(b.KontaktTelefon)) return "Die Telefonnummer enthält andere Zeichen als Ziffern.";
        if (b.KontaktWeb.Length > 0 && !(b.KontaktWeb.Length <= 300 && Uri.TryCreate(b.KontaktWeb, UriKind.Absolute, out var u) && u.Scheme == "https" && u.UserInfo.Length == 0)) return "Die Webadresse beginnt mit https://";
        foreach (var ids in new[] { b.Schritte.Select(s => s.Id), b.Wissen.Select(w => w.Id), b.Faelle.Select(f => f.Id) }) { var l = ids.ToList(); if (l.Any(i => i is null || !Kurz().IsMatch(i)) || l.Distinct().Count() != l.Count) return "Eine Kennung ist doppelt oder ungültig."; }
        var da = b.Schritte.Select(s => s.Id).ToHashSet(); bool Z(string? z) => z is not null && (z.Length == 0 || da.Contains(z)); if (!Z(b.Start)) return "Der erste Schritt fehlt.";
        foreach (var s in b.Schritte)
        {
            var n = s.Name is { Length: > 0 } ? s.Name : s.Id; if (Arten.All(a => a.Id != s.Art) || Eingaben.All(e => e.Id != s.Eingabe)) return $"„{n}“ hat eine unbekannte Art.";
            if (!T(s.Name, 40) || s.Name.Trim().Length == 0) return "Ein Schritt braucht einen Namen mit höchstens 40 Zeichen.";
            if (!T(s.Text, 2000)) return $"„{n}“ hat einen Text über 2000 Zeichen oder mit Steuerzeichen.";
            if (s.Variable is null || s.Variable.Length > 0 && !VarName().IsMatch(s.Variable)) return "Merken als: kleine Buchstaben, Ziffern und Unterstrich, zum Beispiel name.";
            if (!Z(s.Nach) || s.Wege.Any(w => !Z(w.Ziel))) return $"„{n}“ führt zu einem Schritt, den es nicht gibt.";
            if (s.Wege.Count > 12) return $"„{n}“ hat mehr als 12 Wege.";
            if (s.Wege.Any(w => !T(w.Text, 80) || !T(w.Wert, 200) || w.Variable is null || w.Variable.Length > 0 && !VarName().IsMatch(w.Variable) || Vergleiche.All(v => v.Id != w.Vergleich))) return $"„{n}“ hat einen ungültigen Weg.";
            if (!double.IsFinite(s.X) || !double.IsFinite(s.Y) || s.X is < 0 or > 8000 || s.Y is < 0 or > 8000) return $"„{n}“ liegt außerhalb des Plans.";
        }
        foreach (var w in b.Wissen) { if (!T(w.Titel, 120) || w.Titel.Trim().Length == 0) return "Ein Wissenstext braucht eine Überschrift mit höchstens 120 Zeichen."; if (!T(w.Text, 1_000_000) || !T(w.Woerter, 500)) return $"„{w.Titel}“ ist zu lang oder enthält Steuerzeichen."; }
        foreach (var f in b.Faelle) if (!T(f.Name, 80) || f.Name.Trim().Length == 0 || !T(f.Erwartet, 300) || f.Eingaben.Count > 30 || f.Eingaben.Any(e => !T(e, 500))) return "Ein Testfall ist ungültig.";
        return b.Offen.Any(o => !T(o.Frage, 500) || o.Zahl < 1) ? "Eine offene Frage ist ungültig." : null;
    }

    // ---------------- Bauen ----------------

    static string Id(IEnumerable<string> da, string v) { var s = da.ToHashSet(); for (var i = 1; ; i++) if (!s.Contains(v + i)) return v + i; }
    public static CbSchritt? Aktiv(CbBuch b) => b.Schritte.FirstOrDefault(s => s.Id == b.Aktiv) ?? b.Schritte.FirstOrDefault();
    /// <summary>Neuer Schritt hinter dem gewählten. Dessen offener Weg führt dann hierher.</summary>
    public static CbSchritt Neu(CbBuch b, string art)
    {
        if (b.Schritte.Count >= 300) throw new InvalidOperationException("Mehr als 300 Schritte gehen nicht.");
        var v = Aktiv(b); var n = ArtName(art); var name = n; for (var i = 2; b.Schritte.Any(s => s.Name == name); i++) name = n + " " + i;
        var s = new CbSchritt { Id = Id(b.Schritte.Select(x => x.Id), "s"), Art = art, Name = name, X = Math.Min(7700, (v?.X ?? -250) + 290), Y = v?.Y ?? 40 };
        (s.Text, s.Variable) = art switch { "nachricht" => ("Schön, dass du da bist.", ""), "auswahl" => ("Worum geht es?", ""), "frage" => ("Wie heißt du?", "name"), "wissen" => ("Was möchtest du wissen?", ""), "mensch" => ("Hier hilft dir ein Mensch weiter.", ""), "ende" => ("Danke für das Gespräch.", ""), "setzen" => ("ja", "merker"), _ => ("", "") };
        if (art == "auswahl") s.Wege = [new() { Text = "Ja" }, new() { Text = "Nein" }]; if (art == "bedingung") s.Wege = [new() { Variable = b.Schritte.FirstOrDefault(x => x.Variable.Length > 0)?.Variable ?? "name", Vergleich = "leer" }];
        while (b.Schritte.Any(x => Math.Abs(x.X - s.X) < B && Math.Abs(x.Y - s.Y) < H) && s.Y < 7800) s.Y += 130;
        b.Schritte.Add(s); if (b.Start.Length == 0) b.Start = s.Id; else if (v is not null) { if (v.Art == "auswahl" && v.Wege.FirstOrDefault(w => w.Ziel.Length == 0) is { } w) w.Ziel = s.Id; else if (v.Nach.Length == 0 && v.Art is not ("mensch" or "ende" or "auswahl")) v.Nach = s.Id; }
        b.Aktiv = s.Id; return s;
    }
    public static void Entfernen(CbBuch b, CbSchritt s) { b.Schritte.Remove(s); foreach (var x in b.Schritte) { if (x.Nach == s.Id) x.Nach = ""; foreach (var w in x.Wege) if (w.Ziel == s.Id) w.Ziel = ""; } if (b.Start == s.Id) b.Start = b.Schritte.FirstOrDefault()?.Id ?? ""; b.Aktiv = b.Schritte.FirstOrDefault()?.Id ?? ""; }
    public static CbText NeuText(CbBuch b, string titel, string text, bool datei = false) { if (b.Wissen.Count >= 300) throw new InvalidOperationException("Mehr als 300 Wissenstexte gehen nicht."); var w = new CbText { Id = Id(b.Wissen.Select(x => x.Id), "w"), Titel = titel, Text = text, Datei = datei }; b.Wissen.Add(w); b.Text = w.Id; return w; }
    public static CbFall NeuFall(CbBuch b, string name, IEnumerable<string> eingaben, string erwartet, bool ohne) { if (b.Faelle.Count >= 300) throw new InvalidOperationException("Mehr als 300 Testfälle gehen nicht."); var f = new CbFall { Id = Id(b.Faelle.Select(x => x.Id), "t"), Name = name.Length > 80 ? name[..80] : name, Eingaben = [.. eingaben], Erwartet = erwartet, OhneAntwort = ohne }; b.Faelle.Add(f); return f; }
    public static void Merke(CbBuch b, string frage, int zahl = 1) { frage = new string([.. frage.Where(c => !char.IsControl(c))]).Trim(); if (frage.Length is 0 or > 500 || zahl < 1) return; if (b.Offen.FirstOrDefault(o => o.Frage.Equals(frage, StringComparison.OrdinalIgnoreCase)) is { } o) o.Zahl = (int)Math.Min(1_000_000L, (long)o.Zahl + zahl); else if (b.Offen.Count < 500) b.Offen.Add(new() { Frage = frage, Zahl = Math.Min(1_000_000, zahl) }); }
    /// <summary>Liest „offene-fragen.json“ aus der Auswertung der fertigen Seite.</summary>
    public static int MerkeDatei(CbBuch b, string json)
    {
        JsonNode? n; try { n = JsonNode.Parse(json, null, new() { MaxDepth = 6 }); } catch (System.Text.Json.JsonException e) { throw new InvalidDataException("Die Datei ist keine Auswertung eines Chatbots.", e); }
        if ((n as JsonObject)?["offen"] is not JsonArray { Count: <= 500 } l) throw new InvalidDataException("Die Datei ist keine Auswertung eines Chatbots.");
        var r = 0; foreach (var x in l) if (x is JsonObject o && o["frage"] is JsonValue f && f.TryGetValue<string>(out var t) && o["zahl"] is JsonValue z && z.TryGetValue<int>(out var i) && i > 0) { Merke(b, t, i); r++; } return r;
    }
    /// <summary>Wohin ein Schritt führen kann.</summary>
    public static IEnumerable<string> Ziele(CbSchritt s) => (s.Art switch { "mensch" or "ende" => [], "auswahl" => s.Wege.Select(w => w.Ziel.Length > 0 ? w.Ziel : s.Nach), "bedingung" => s.Wege.Select(w => w.Ziel).Append(s.Nach), _ => new[] { s.Nach } }).Where(z => z.Length > 0).Distinct();
    public static void Ordnen(CbBuch b)
    {
        var da = b.Schritte.ToDictionary(s => s.Id); var tiefe = new Dictionary<string, int>(); var q = new Queue<string>(); void Auf(string id, int t) { if (tiefe.TryAdd(id, t)) q.Enqueue(id); }
        if (b.Start.Length > 0) Auf(b.Start, 0); while (q.TryDequeue(out var id)) foreach (var z in Ziele(da[id])) Auf(z, tiefe[id] + 1); var rest = tiefe.Count == 0 ? 0 : tiefe.Values.Max() + 1; foreach (var s in b.Schritte) tiefe.TryAdd(s.Id, rest);
        foreach (var g in b.Schritte.GroupBy(s => tiefe[s.Id])) { var i = 0; foreach (var s in g) (s.X, s.Y) = (Math.Min(7700, 40 + i++ * 270), Math.Min(7800, 40 + g.Key * 140)); } // von oben nach unten: so passt ein Gespräch lesbar ins Fenster
    }

    /// <summary>Prüft den Ablauf, ohne ihn zu ändern.</summary>
    public static List<CbFund> Pruefen(CbBuch b)
    {
        if (b.Schritte.Count == 0 || b.Start.Length == 0) return [new(true, "", "Der Ablauf ist leer.")]; var r = new List<CbFund>(); var da = b.Schritte.ToDictionary(s => s.Id);
        var erreicht = b.Schritte.Where(s => s.Art == "mensch").Take(1).Select(s => s.Id).ToHashSet(); /* der Knopf nach einer offenen Frage führt immer dorthin */ var q = new Stack<string>([b.Start]); while (q.TryPop(out var id)) if (erreicht.Add(id)) foreach (var z in Ziele(da[id])) q.Push(z);
        var gesetzt = b.Schritte.Where(s => s.Art is "frage" or "auswahl" or "setzen" && s.Variable.Length > 0).Select(s => s.Variable).ToHashSet();
        foreach (var s in b.Schritte)
        {
            void F(bool schwer, string t) => r.Add(new(schwer, s.Id, t));
            if (!erreicht.Contains(s.Id)) F(false, "Kein Weg führt hierher."); if (s.Text.Trim().Length == 0 && s.Art is not ("bedingung" or "setzen")) F(true, "Der Text fehlt."); if (s.Art == "setzen" && s.Variable.Length == 0) F(true, "Es fehlt, unter welchem Namen der Wert gemerkt wird.");
            if (s.Art == "auswahl") { if (s.Wege.Count == 0) F(true, "Es gibt keine Antwort zum Auswählen."); if (s.Wege.Any(w => w.Text.Trim().Length == 0)) F(true, "Eine Antwort ist leer."); if (s.Wege.GroupBy(w => ChatbotSuche.Falten(w.Text)).Any(g => g.Count() > 1)) F(true, "Zwei Antworten heißen gleich."); foreach (var w in s.Wege.Where(w => w.Ziel.Length == 0 && s.Nach.Length == 0)) F(false, $"Nach „{w.Text}“ endet das Gespräch."); }
            if (s.Art == "bedingung" && s.Wege.Any(w => w.Variable.Length == 0)) F(true, "Bei einer Regel fehlt der Wert, der geprüft wird.");
            foreach (var v in Platzhalter().Matches(s.Text).Select(m => m.Groups[1].Value).Concat(s.Art == "bedingung" ? s.Wege.Select(w => w.Variable).Where(x => x.Length > 0) : []).Distinct().Where(v => !gesetzt.Contains(v))) F(true, $"„{v}“ wird nirgends gemerkt.");
            if (s.Art == "mensch" && b.KontaktMail.Length + b.KontaktTelefon.Length + b.KontaktWeb.Length == 0) F(true, "Trag unter „Kontakt und Aussehen“ ein, wie man einen Menschen erreicht."); if (s.Art == "wissen" && b.Wissen.All(w => w.Text.Trim().Length == 0)) F(true, "Es gibt noch keinen Wissenstext.");
        }
        static bool Still(CbSchritt s) => s.Art is "nachricht" or "setzen" or "bedingung";
        foreach (var s in b.Schritte.Where(Still)) { var weg = new HashSet<string>(); var st = new Stack<string>(Ziele(s)); while (st.TryPop(out var id)) if (Still(da[id]) && weg.Add(id)) foreach (var z in Ziele(da[id])) st.Push(z); if (weg.Contains(s.Id)) { r.Add(new(true, s.Id, "Der Ablauf dreht sich hier im Kreis, ohne etwas zu fragen.")); break; } }
        return r;
    }

    // ---------------- Plan ----------------

    public const double B = 220, H = 84;
    static string K(string s, int n) => s.Length > n ? s[..(n - 1)] + "…" : s;
    public static Scene Szene(CbBuch b)
    {
        var p = new List<Prim>(); var hits = new Dictionary<string, (double X, double Y, double W, double H)>(); var da = b.Schritte.ToDictionary(s => s.Id);
        var nr = b.Schritte.Select((s, i) => (s.Id, i)).ToDictionary(x => x.Id, x => x.i); PlanWege.Zeichne(p, [.. b.Schritte.Select(s => (s.X, s.Y, B, H))], b.Schritte.SelectMany((s, i) => Ziele(s).Where(z => z != s.Id).Select(z => (i, nr[z], s.Art == "bedingung" && z == s.Nach))));
        foreach (var s in b.Schritte)
        {
            hits[s.Id] = (s.X, s.Y, B, H); p.Add(new PRect(s.X, s.Y, B, H, "#1B1D22", "#3A3E46", 8, ItemId: s.Id)); p.Add(new PRect(s.X, s.Y + 10, 4, H - 20, Arten.First(a => a.Id == s.Art).Farbe)); p.Add(new PText(s.X + 16, s.Y + 25, K(s.Name, 23), 15, "#F2F0EA", true, -1));
            p.Add(new PText(s.X + 16, s.Y + 46, (s.Id == b.Start ? "Start, " : "") + ArtName(s.Art), 12, s.Id == b.Start ? "#E8C767" : "#B8BCC4", false, -1)); p.Add(new PText(s.X + 16, s.Y + 67, K(s.Art == "auswahl" ? string.Join(" | ", s.Wege.Select(w => w.Text)) : s.Art == "bedingung" ? string.Join(", ", s.Wege.Select(w => w.Variable + " " + Vergleiche.First(v => v.Id == w.Vergleich).Name + " " + w.Wert)) : s.Text.Replace('\n', ' '), 31), 12, "#B8BCC4", false, -1));
        }
        return new(Math.Max(400, b.Schritte.Select(d => d.X + B + 40).DefaultIfEmpty(400).Max()), Math.Max(260, b.Schritte.Select(d => d.Y + H + 40).DefaultIfEmpty(260).Max()), 0, 0, p, hits);
    }

    public static CbBuch Beispiel()
    {
        var b = new CbBuch { Name = "Hilfe im Fahrradladen", Start = "s1", KontaktName = "Erika Muster", KontaktMail = "hallo@example.org", KontaktTelefon = "+49 30 000000" };
        b.Schritte =
        [
            new() { Id = "s1", Art = "auswahl", Name = "Begrüßung", Text = "Hallo! Worum geht es?", Wege = [new() { Text = "Frage zum Laden", Ziel = "s2" }, new() { Text = "Reparatur anmelden", Ziel = "s3" }, new() { Text = "Mit jemandem sprechen", Ziel = "s7" }] },
            new() { Id = "s2", Art = "wissen", Name = "Fragen zum Laden", Text = "Frag mich zu Öffnungszeiten, Reparatur oder Leihrädern.", Nach = "s8" },
            new() { Id = "s3", Art = "frage", Name = "Name", Text = "Wie heißt du?", Variable = "name", Nach = "s4" },
            new() { Id = "s4", Art = "frage", Name = "Alter des Rads", Text = "Hallo {name}, wie viele Jahre alt ist dein Rad?", Variable = "alter", Eingabe = "zahl", Nach = "s5" },
            new() { Id = "s5", Art = "bedingung", Name = "Altes Rad?", Wege = [new() { Variable = "alter", Vergleich = "groesser", Wert = "15", Ziel = "s6" }], Nach = "s7" },
            new() { Id = "s6", Art = "nachricht", Name = "Ersatzteile", Text = "Bei Rädern über 15 Jahren müssen wir Ersatzteile oft bestellen.", Nach = "s7" },
            new() { Id = "s7", Art = "mensch", Name = "Werkstatt", Text = "Die Werkstatt hilft dir gern weiter." },
            new() { Id = "s8", Art = "ende", Name = "Abschied", Text = "Gute Fahrt!" },
        ];
        NeuText(b, "Öffnungszeiten", "# Laden\n\nDer Laden ist Montag bis Freitag von 9 bis 18 Uhr geöffnet, am Samstag von 10 bis 14 Uhr.\n\n# Werkstatt\n\nDie Werkstatt nimmt Räder bis 17 Uhr an.").Woerter = "offen, auf, zu, geschlossen";
        NeuText(b, "Reparatur", "Eine Inspektion kostet 59 Euro und dauert zwei Werktage.\n\nEinen platten Reifen reparieren wir für 15 Euro, meist am selben Tag.").Woerter = "Preis, kaputt, Platten, Schlauch";
        NeuText(b, "Leihräder", "Ein Leihrad kostet 12 Euro am Tag. Bring bitte einen Ausweis mit.").Woerter = "mieten, ausleihen"; b.Text = "w1";
        NeuFall(b, "Samstag", ["Frage zum Laden", "Wann habt ihr am Samstag offen?"], "10 bis 14 Uhr", false); NeuFall(b, "Unbekanntes", ["Frage zum Laden", "Verkauft ihr Boote?"], "", true); NeuFall(b, "Altes Rad", ["Reparatur anmelden", "Erika", "20"], "Ersatzteile", false); Ordnen(b); b.Aktiv = "s1"; return b;
    }
}
