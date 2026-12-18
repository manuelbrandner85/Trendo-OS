using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Trendo.Core.Buero;

namespace Trendo.Core.Wissen;

// ===================== STUDIO-QUIZ-01 Quiz erstellen (T-0779) =====================
// Eigener Kern (Clean-Room, Anforderungen in docs/nachbau/quiz/anforderungen.md). Baut auf dem Lern-Kern von SPEC-06 auf:
// Karteikarten → Quiz und Quiz → Karteikarten über LearnBox; Lücken mit eigener, strengerer Regel (QuizKit.LueckeOk) – die Karteikarten bleiben unverändert.

/// <summary>Eine Antwortmöglichkeit (Auswahl, Mehrfachauswahl, Wahr/Falsch).</summary>
public sealed class QuizAntwort
{
    public string Text { get; set; } = "";
    public bool Richtig { get; set; }
    /// <summary>T-0829d: Kennung eines Bilds aus <see cref="Quiz.Bilder"/> (null = ohne Bild).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Bild { get; set; }
}

/// <summary>T-0829d: Schieberegler – eine Zahl zwischen <see cref="Von"/> und <see cref="Bis"/> schätzen; richtig ist <see cref="Ziel"/> ± <see cref="Toleranz"/>.</summary>
public sealed class QuizSchieber
{
    public double Von { get; set; }
    public double Bis { get; set; } = 100;
    public double Schritt { get; set; } = 1;
    public double Ziel { get; set; } = 50;
    public double Toleranz { get; set; }
    public string Einheit { get; set; } = "";
}

/// <summary>Ein Paar beim Zuordnen: links der Begriff, rechts das, was dazugehört.</summary>
public sealed class QuizPaar
{
    public string Links { get; set; } = "";
    public string Rechts { get; set; } = "";
}

/// <summary>Eine Frage. <see cref="Typ"/>: auswahl, mehrfach, wahrfalsch, luecke, zuordnen, reihenfolge, schieber, umfrage (die letzten drei seit T-0829d).
/// Reihenfolge: <see cref="Antworten"/> stehen in der richtigen Reihenfolge. Umfrage: keine Antwort ist richtig, es gibt keine Punkte.
/// Lückentext: Lücken stehen in eckigen Klammern im Text („Die Hauptstadt ist [Berlin].“), mehrere richtige Schreibweisen mit „|“ („[Rom|Roma]“).</summary>
public sealed class QuizFrage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string Typ { get; set; } = "auswahl";
    public string Text { get; set; } = "";
    public List<QuizAntwort> Antworten { get; set; } = [];
    public List<QuizPaar> Paare { get; set; } = [];
    public double Punkte { get; set; } = 1;
    /// <summary>Zeit für diese Frage in Sekunden; 0 = wie im Quiz eingestellt.</summary>
    public int Sekunden { get; set; }
    /// <summary>Erklärung nach der Antwort (und auf dem Lösungsblatt).</summary>
    public string Erklaerung { get; set; } = "";
    /// <summary>T-0829d: Kennung des Fragebilds aus <see cref="Quiz.Bilder"/> (null = ohne Bild). Alte Quizze kennen das Feld nicht und werden unverändert gelesen und geschrieben.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Bild { get; set; }
    /// <summary>T-0829d: was auf dem Fragebild zu sehen ist (für Vorlesehilfen).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? BildText { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public QuizSchieber? Schieber { get; set; }
}

/// <summary>Ein Quiz mit Einstellungen für den Spielmodus.</summary>
public sealed class Quiz
{
    public string Titel { get; set; } = "Neues Quiz";
    public string Beschreibung { get; set; } = "";
    public List<QuizFrage> Fragen { get; set; } = [];
    /// <summary>Zeit je Frage in Sekunden; 0 = ohne Zeitlimit.</summary>
    public int Sekunden { get; set; }
    public bool FragenMischen { get; set; } = true;
    public bool AntwortenMischen { get; set; } = true;
    /// <summary>Ab so viel Prozent der Punkte gilt das Quiz als bestanden.</summary>
    public int Bestehen { get; set; } = 60;
    /// <summary>Wie bei Spiele-Quizzen: Wer schnell richtig antwortet, bekommt bis zu 50 % Bonus (nur mit Zeitlimit).</summary>
    public bool TempoBonus { get; set; }
    /// <summary>T-0829d: Bilder der Fragen und Antworten (Kennung → data:-Adresse). Sie stecken im Quiz selbst: kein Dateipfad, und Webseite, PDF und Kurs nehmen sie mit.
    /// Steht absichtlich zuletzt, damit die Fragen im Dokument vor den langen Bilddaten kommen.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string, string>? Bilder { get; set; }

    internal static readonly JsonSerializerOptions O = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }; // Umlaute lesbar; '</' entschärft QuizHtml.ScriptJson
    public JsonObject ToJson() => JsonSerializer.SerializeToNode(this, O)!.AsObject();
    public static Quiz FromJson(JsonNode? n)
    {
        if (n is not JsonObject o) return new();
        try { return (o.Deserialize<Quiz>(O) ?? new()).Geglaettet(); } catch (JsonException) { return new(); }
    }
    /// <summary>T-0829d2: streng lesen – unlesbare Daten geben eine Meldung statt eines leeren Quiz (sonst überschreibt das nächste Speichern den Inhalt).</summary>
    public static Quiz Lesen(JsonNode? n) => QuizKit.Streng(n);
    /// <summary>Leere Einträge („null“) in Listen und Texten auffangen, damit keine Anzeige daran scheitert.</summary>
    internal Quiz Geglaettet()
    {
        Titel ??= ""; Beschreibung ??= ""; Fragen ??= []; Fragen.RemoveAll(f => f is null);
        foreach (var f in Fragen)
        {
            f.Id ??= Guid.NewGuid().ToString("N")[..8]; f.Typ ??= "auswahl"; f.Text ??= ""; f.Erklaerung ??= ""; f.Antworten ??= []; f.Antworten.RemoveAll(a => a is null); f.Paare ??= []; f.Paare.RemoveAll(p => p is null);
            foreach (var a in f.Antworten) a.Text ??= ""; foreach (var p in f.Paare) { p.Links ??= ""; p.Rechts ??= ""; } if (f.Schieber is { } s) s.Einheit ??= "";
        }
        return this;
    }
    public Quiz Copy() => FromJson(ToJson());
    /// <summary>T-0829d: Bilddaten zu einer Kennung, nur wenn sie gültig sind (sonst null).</summary>
    public string? BildDaten(string? id) => id is not null && Bilder is not null && Bilder.TryGetValue(id, out var d) && QuizBild.Gueltig(d) ? d : null;
    public string ToJsonText() => JsonSerializer.Serialize(this, O);
    public double MaxPunkte => Fragen.Sum(QuizKit.PunkteVon);
    public int ZeitFuer(QuizFrage f) => f.Sekunden > 0 ? f.Sekunden : Sekunden;
}

/// <summary>Was die Person bei einer Frage eingegeben hat. Auswahl-Indizes beziehen sich auf die Reihenfolge in der Frage (nicht die gemischte Anzeige);
/// Zuordnen: für jedes linke Element (Index) der gewählte rechte Index (-1 = leer).</summary>
public sealed record QuizEingabe(IReadOnlyList<int>? Gewaehlt = null, IReadOnlyList<string>? Luecken = null, IReadOnlyList<int>? Zuordnung = null, IReadOnlyList<int>? Reihe = null, double? Zahl = null)
{
    public static QuizEingabe Auswahl(params int[] idx) => new(Gewaehlt: idx);
    public static QuizEingabe Text(params string[] luecken) => new(Luecken: luecken);
    public static QuizEingabe Paare(params int[] rechts) => new(Zuordnung: rechts);
    /// <summary>Reihenfolge: Antwort-Indizes von oben nach unten, so wie die Person sie gelegt hat.</summary>
    public static QuizEingabe Folge(params int[] reihe) => new(Reihe: reihe);
    public static QuizEingabe Wert(double zahl) => new(Zahl: zahl);
}

public static partial class QuizKit
{
    public static readonly (string Id, string Name, string Hint)[] Typen =
    [
        ("auswahl", "Auswahl", "Eine Antwort ist richtig"),
        ("mehrfach", "Mehrfachauswahl", "Mehrere Antworten können richtig sein"),
        ("wahrfalsch", "Wahr oder falsch", "Eine Aussage bewerten"),
        ("luecke", "Lückentext", "Wörter in eckigen Klammern sind die Lücken"),
        ("zuordnen", "Zuordnen", "Paare verbinden"),
        ("reihenfolge", "Reihenfolge", "Antworten in die richtige Reihenfolge bringen"),
        ("schieber", "Schieberegler", "Eine Zahl schätzen"),
        ("umfrage", "Umfrage", "Meinung abfragen – ohne richtige Antwort, ohne Punkte"),
    ];
    public static string TypName(string id) => Typen.FirstOrDefault(t => t.Id == id).Name ?? id;
    public static bool IstTyp(string id) => Typen.Any(t => t.Id == id);
    /// <summary>T-0829d: Umfragen zählen nicht – alle anderen Arten bringen ihre Punkte.</summary>
    public static double PunkteVon(QuizFrage f) => f.Typ == "umfrage" ? 0 : f.Punkte;
    /// <summary>Arten mit Antwortflächen zum Antippen.</summary>
    public static bool HatAntwortwahl(string typ) => typ is "auswahl" or "mehrfach" or "wahrfalsch" or "umfrage";

    /// <summary>Neue Frage mit sinnvollem Anfangsinhalt (die Person überschreibt nur noch).</summary>
    public static QuizFrage Neu(string typ) => typ switch
    {
        "mehrfach" => new() { Typ = typ, Text = "Welche Antworten sind richtig?", Antworten = [new() { Text = "Richtige Antwort", Richtig = true }, new() { Text = "Noch eine richtige", Richtig = true }, new() { Text = "Falsche Antwort" }, new() { Text = "Falsche Antwort" }] },
        "wahrfalsch" => new() { Typ = typ, Text = "Diese Aussage stimmt.", Antworten = WahrFalsch(true) },
        "luecke" => new() { Typ = typ, Text = "Die Sonne geht im [Osten] auf und im [Westen] unter." },
        "zuordnen" => new() { Typ = typ, Text = "Ordne richtig zu.", Paare = [new() { Links = "Begriff 1", Rechts = "Bedeutung 1" }, new() { Links = "Begriff 2", Rechts = "Bedeutung 2" }, new() { Links = "Begriff 3", Rechts = "Bedeutung 3" }] },
        "reihenfolge" => new() { Typ = typ, Text = "Bring es in die richtige Reihenfolge.", Antworten = [new() { Text = "Zuerst" }, new() { Text = "Danach" }, new() { Text = "Zuletzt" }] },
        "schieber" => new() { Typ = typ, Text = "Schätze die Zahl.", Schieber = new() },
        "umfrage" => new() { Typ = typ, Text = "Was meinst du?", Antworten = [new() { Text = "Ja" }, new() { Text = "Nein" }, new() { Text = "Weiß nicht" }] },
        _ => new() { Typ = "auswahl", Text = "Deine Frage?", Antworten = [new() { Text = "Richtige Antwort", Richtig = true }, new() { Text = "Falsche Antwort" }, new() { Text = "Falsche Antwort" }, new() { Text = "Falsche Antwort" }] },
    };

    public static List<QuizAntwort> WahrFalsch(bool wahr) => [new() { Text = "Wahr", Richtig = wahr }, new() { Text = "Falsch", Richtig = !wahr }];

    /// <summary>Frage in einen anderen Typ umwandeln – Text und passende Teile bleiben erhalten.</summary>
    public static void TypWechseln(QuizFrage f, string typ)
    {
        if (!IstTyp(typ) || f.Typ == typ) return;
        var alt = f.Typ; f.Typ = typ;
        switch (typ)
        {
            case "wahrfalsch": f.Antworten = WahrFalsch(true); break;
            case "auswahl" or "mehrfach":
                if (alt is "umfrage" or "reihenfolge" && f.Antworten.Count >= 2) { for (var i = 0; i < f.Antworten.Count; i++) f.Antworten[i].Richtig = i == 0; } // T-0829d: Texte behalten, die erste gilt vorläufig als richtig
                else if (alt is not ("auswahl" or "mehrfach") || f.Antworten.Count < 2) f.Antworten = Neu(typ).Antworten;
                else if (typ == "auswahl" && f.Antworten.Count(a => a.Richtig) != 1) { var first = Math.Max(0, f.Antworten.FindIndex(a => a.Richtig)); for (var i = 0; i < f.Antworten.Count; i++) f.Antworten[i].Richtig = i == first; }
                break;
            case "luecke": if (Luecken(f.Text).Count == 0) f.Text = f.Text.TrimEnd() + " [Antwort]"; break;
            case "zuordnen": if (f.Paare.Count < 2) f.Paare = Neu("zuordnen").Paare; break;
            case "reihenfolge" or "umfrage":
                if (alt == "wahrfalsch" && typ == "reihenfolge" || f.Antworten.Count < 2) f.Antworten = Neu(typ).Antworten;
                foreach (var a in f.Antworten) a.Richtig = false;
                break;
            case "schieber": f.Schieber ??= new(); break;
        }
    }

    [GeneratedRegex(@"\[([^\[\]]+)\]")] private static partial Regex Gap();

    /// <summary>Lücken eines Lückentexts: je Lücke die erlaubten Schreibweisen.</summary>
    public static List<string[]> Luecken(string text) =>
        [.. Gap().Matches(text ?? "").Select(m => m.Groups[1].Value.Split('|').Select(s => s.Trim()).Where(s => s.Length > 0).ToArray()).Where(a => a.Length > 0)];

    /// <summary>Text mit leeren Lücken („____“) zum Anzeigen oder Drucken.</summary>
    public static string LueckenText(string text, string blank = "______") => Gap().Replace(text ?? "", blank);

    /// <summary>Text mit den Lösungen statt der Klammern.</summary>
    public static string MitLoesung(string text) => Gap().Replace(text ?? "", m => m.Groups[1].Value.Split('|')[0].Trim());

    /// <summary>Text, in dem eine Lücke offen bleibt und die übrigen gelöst sind (für Formate, die nur eine Lücke je Frage kennen).</summary>
    public static string NurLuecke(string text, int keep, string marker)
    {
        var i = 0;
        return Gap().Replace(text ?? "", m => i++ == keep ? marker : m.Groups[1].Value.Split('|')[0].Trim());
    }

    // ---------- Prüfen ----------

    /// <summary>Was vor dem Spielen oder Weitergeben noch fehlt (Fehler) oder auffällt (Hinweis).</summary>
    public static List<CvFinding> Pruefen(Quiz q)
    {
        var r = new List<CvFinding>();
        if (q.Titel.Trim().Length == 0) r.Add(new(true, "Quiz", "Das Quiz hat keinen Titel."));
        if (q.Fragen.Count == 0) r.Add(new(true, "Quiz", "Es gibt noch keine Frage."));
        if (q.Bestehen is < 0 or > 100) r.Add(new(true, "Quiz", "„Bestanden ab“ muss zwischen 0 und 100 % liegen."));
        if (q.Sekunden is < 0 or > 3600) r.Add(new(true, "Quiz", "Die Zeit je Frage muss zwischen 0 und 3600 Sekunden liegen."));
        if (q.TempoBonus && q.Sekunden == 0 && q.Fragen.All(f => f.Sekunden == 0)) r.Add(new(false, "Quiz", "Tempo-Bonus wirkt nur mit Zeitlimit."));
        for (var i = 0; i < q.Fragen.Count; i++)
        {
            var f = q.Fragen[i]; var n = $"Frage {i + 1}";
            if (f.Text.Trim().Length == 0) r.Add(new(true, n, "Der Fragetext fehlt."));
            if (f.Typ != "umfrage" && f.Punkte is <= 0 or > 1000) r.Add(new(true, n, "Die Punkte müssen größer als 0 sein."));
            switch (f.Typ)
            {
                case "auswahl":
                    if (f.Antworten.Count(Voll) < 2) r.Add(new(true, n, "Es braucht mindestens zwei Antworten."));
                    if (f.Antworten.Count(a => a.Richtig) != 1) r.Add(new(true, n, "Bei „Auswahl“ ist genau eine Antwort richtig."));
                    break;
                case "mehrfach":
                    if (f.Antworten.Count(Voll) < 2) r.Add(new(true, n, "Es braucht mindestens zwei Antworten."));
                    if (!f.Antworten.Any(a => a.Richtig)) r.Add(new(true, n, "Mindestens eine Antwort muss richtig sein."));
                    if (f.Antworten.All(a => a.Richtig)) r.Add(new(false, n, "Alle Antworten sind richtig – so ist die Frage zu leicht."));
                    break;
                case "wahrfalsch":
                    if (f.Antworten.Count != 2 || f.Antworten.Count(a => a.Richtig) != 1) r.Add(new(true, n, "Wahr/Falsch braucht genau eine richtige Antwort."));
                    break;
                case "luecke":
                    if (Luecken(f.Text).Count == 0) r.Add(new(true, n, "Im Text steht keine Lücke – setz das gesuchte Wort in eckige Klammern, z. B. [Berlin]."));
                    else if (Luecken(f.Text).Count > 1) r.Add(new(false, n, "Mehrere Lücken: Moodle (GIFT) bekommt je Lücke eine eigene Frage."));
                    break;
                case "zuordnen":
                    var ok = f.Paare.Count(p => p.Links.Trim().Length > 0 && p.Rechts.Trim().Length > 0);
                    if (ok < 2) r.Add(new(true, n, "Zum Zuordnen braucht es mindestens zwei vollständige Paare."));
                    else if (ok < 3) r.Add(new(false, n, "Moodle (GIFT) verlangt beim Zuordnen mindestens drei Paare."));
                    if (f.Paare.Select(p => p.Rechts.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() < f.Paare.Count) r.Add(new(true, n, "Rechts steht etwas doppelt – so ist die Zuordnung nicht eindeutig."));
                    break;
                case "reihenfolge":
                    if (f.Antworten.Count(Voll) < 2) r.Add(new(true, n, "Für eine Reihenfolge braucht es mindestens zwei Einträge."));
                    if (f.Antworten.Any(a => !Voll(a))) r.Add(new(true, n, "Ein Eintrag der Reihenfolge ist leer."));
                    r.Add(new(false, n, "Moodle (GIFT) kennt keine Reihenfolge – dort fehlt diese Frage."));
                    break;
                case "umfrage":
                    if (f.Antworten.Count(Voll) < 2) r.Add(new(true, n, "Es braucht mindestens zwei Antworten."));
                    r.Add(new(false, n, "Umfrage: ohne Punkte; in der Moodle-Datei (GIFT) fehlt sie."));
                    break;
                case "schieber":
                {
                    var sr = f.Schieber ?? new();
                    if (!double.IsFinite(sr.Von) || !double.IsFinite(sr.Bis) || sr.Bis <= sr.Von) r.Add(new(true, n, "Beim Schieberegler muss das Ende größer sein als der Anfang."));
                    else if (sr.Ziel < sr.Von || sr.Ziel > sr.Bis) r.Add(new(true, n, "Die richtige Zahl liegt außerhalb des Schiebereglers."));
                    else if (sr.Schritt <= 0 || (sr.Bis - sr.Von) / sr.Schritt > 10000) r.Add(new(true, n, "Die Schrittweite passt nicht zum Bereich."));
                    else if (!SchieberErreichbar(sr)) r.Add(new(true, n, "Die richtige Zahl ist mit dieser Schrittweite nicht einstellbar."));
                    if (sr.Toleranz < 0) r.Add(new(true, n, "Der Spielraum darf nicht negativ sein."));
                    break;
                }
                default: r.Add(new(true, n, $"Unbekannter Fragetyp „{f.Typ}“.")); break;
            }
            if (Math.Max(f.Antworten.Count, f.Paare.Count) > MaxAntworten) r.Add(new(true, n, $"Zu viele Antworten, höchstens {MaxAntworten} sind möglich."));
            foreach (var b in new[] { f.Bild }.Concat(f.Antworten.Select(a => a.Bild)).Where(b => b is not null)) if (q.BildDaten(b) is null) r.Add(new(true, n, "Ein Bild fehlt oder ist beschädigt – bitte neu einfügen."));
            if (f.Typ is "auswahl" or "mehrfach" or "umfrage" or "reihenfolge" && f.Antworten.Select(a => a.Text.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).Count() < f.Antworten.Count(a => a.Text.Trim().Length > 0))
                r.Add(new(false, n, "Eine Antwort steht doppelt."));
            // T-0829d2: vorher sagen, was bei reinen Bildantworten verloren geht
            if (NurBild(f)) r.Add(new(false, n, "Antworten nur als Bild: Als Text und in der Moodle-Datei (GIFT) stehen sie als „Bild A“, „Bild B“ …, die Bilder selbst fehlen dort. Schreib am besten ein Wort dazu."));
        }
        return r;
    }

    /// <summary>T-0829d: Eine Antwort braucht Text oder ein Bild.</summary>
    /// <summary>T-0829d2: Frage mit mindestens einer Antwort, die nur aus einem Bild besteht.</summary>
    public static bool NurBild(QuizFrage f) => (HatAntwortwahl(f.Typ) || f.Typ == "reihenfolge") && f.Antworten.Any(a => a.Text.Trim().Length == 0 && a.Bild is not null);
    /// <summary>T-0829d2: Die Lösung selbst steckt (auch) in einem Bild ohne Text – auf einer reinen Textkarte wäre sie nicht zu erkennen.</summary>
    public static bool LoesungNurBild(QuizFrage f) => NurBild(f) && f.Typ != "umfrage" && (f.Typ == "reihenfolge" || f.Antworten.Any(a => a.Richtig && a.Text.Trim().Length == 0 && a.Bild is not null));
    static string Buchstabe(int i) => i < 26 ? ((char)('A' + i)).ToString() : Buchstabe(i / 26 - 1) + (char)('A' + i % 26);
    /// <summary>T-0829d2: Name einer Antwort. Ein Bild ohne Text heißt „Bild A“, „Bild B“ … nach seinem Platz in der Anzeige (<paramref name="folge"/>; ohne sie nach dem Platz in der Frage) –
    /// nie nach dem Platz im Editor, denn dort steht die richtige Antwort oft zuerst.</summary>
    public static string AntwortName(QuizFrage f, int i, IReadOnlyList<int>? folge = null)
    {
        if (f.Antworten[i].Text.Trim().Length > 0 || f.Antworten[i].Bild is null) return f.Antworten[i].Text;
        var platz = i; if (folge is not null) for (var k = 0; k < folge.Count; k++) if (folge[k] == i) platz = k;
        return "Bild " + Buchstabe(platz);
    }

    // ---------- Daten prüfen (T-0829d2) ----------

    /// <summary>Felder, die im gespeicherten Quiz oder Kurs leer („null“) sein dürfen. T-0830c: auch reine Textfelder – ein fehlender Text ist ein leerer Text, kein Schaden.
    /// Listen, Zahlen, Kennungen und die Art einer Frage gehören nicht dazu: Dort ließe sich nicht sagen, was fehlt.</summary>
    static readonly HashSet<string> DarfLeer = ["bild", "bildText", "schieber", "bilder", "quiz", "titel", "beschreibung", "text", "erklaerung", "einheit", "links", "rechts", "name", "zuletzt", "datum"];
    internal static string Wo(string pfad)
    {
        var f = Regex.Match(pfad, @"fragen\[(\d+)\]"); var feld = Regex.Matches(pfad, @"[\p{L}]+(?=\W*$|\[\d+\]\W*$)").LastOrDefault()?.Value;
        return (f.Success ? $"bei Frage {int.Parse(f.Groups[1].Value, CultureInfo.InvariantCulture) + 1}" : "im Dokument") + (feld is { Length: > 0 } && !Regex.IsMatch(pfad, @"fragen\[\d+\]$") ? $" (Eintrag „{feld}“)" : "");
    }
    internal static void LeerePruefen(JsonNode? n, string pfad, string was)
    {
        if (n is JsonArray a) for (var i = 0; i < a.Count; i++) { if (a[i] is null) throw Kaputt(was, $"{pfad}[{i}]"); LeerePruefen(a[i], $"{pfad}[{i}]", was); }
        else if (n is JsonObject o) foreach (var (k, v) in o) { if (v is null) { if (!DarfLeer.Contains(k)) throw Kaputt(was, $"{pfad}.{k}"); } else LeerePruefen(v, $"{pfad}.{k}", was); }
    }
    internal static Business.BizDatenException Kaputt(string was, string pfad, Exception? e = null) => new($"Die Daten {was} sind {Wo(pfad)} beschädigt.", e);
    /// <summary>T-0829d2: Lässt sich das gespeicherte Quiz vollständig lesen? Sonst eine Meldung, wo es hakt. Ein fehlendes Quiz ist in Ordnung (neues Dokument).</summary>
    public static void DatenPruefen(JsonNode? n) => _ = Streng(n);
    internal static Quiz Streng(JsonNode? n)
    {
        if (n is null) return new(); if (n is not JsonObject o) throw Kaputt("des Quiz", "");
        LeerePruefen(o, "$", "des Quiz");
        try { return o.Deserialize<Quiz>(Quiz.O)!.Geglaettet(); } catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException) { throw Kaputt("des Quiz", (e as JsonException)?.Path ?? "", e); }
    }

    static bool Voll(QuizAntwort a) => a.Text.Trim().Length > 0 || a.Bild is not null;

    /// <summary>Grenzen, damit auch riesige oder veränderte Dateien bedienbar bleiben.</summary>
    public const int MaxFragen = 500, MaxAntworten = 50;

    /// <summary>Lässt sich mit der Schrittweite eine richtige Zahl (Ziel ± Spielraum) einstellen?</summary>
    public static bool SchieberErreichbar(QuizSchieber s)
    {
        var near = s.Von + Math.Round((s.Ziel - s.Von) / s.Schritt) * s.Schritt;
        return near <= s.Bis + 1e-9 && Math.Abs(near - s.Ziel) <= s.Toleranz + 1e-9;
    }
    static string Zahl(double v) => v.ToString("0.####", CultureInfo.GetCultureInfo("de-DE"));
    public static string ZahlText(double v, string einheit = "") => Zahl(v) + (einheit.Trim().Length > 0 ? " " + einheit.Trim() : "");

    // ---------- Bewerten ----------

    /// <summary>Anteil der Punkte (0 bis 1) für eine Eingabe. Mehrfachauswahl: richtige Treffer minus falsche Kreuze (nie unter 0);
    /// Lückentext und Zuordnen: Anteil der richtigen Lücken bzw. Paare. Lücken verzeihen Groß/klein und kleine Tippfehler (wie „Eintippen“ bei den Karteikarten).</summary>
    public static double Anteil(QuizFrage f, QuizEingabe e)
    {
        switch (f.Typ)
        {
            case "auswahl" or "wahrfalsch":
                return e.Gewaehlt is { Count: 1 } g && g[0] >= 0 && g[0] < f.Antworten.Count && f.Antworten[g[0]].Richtig ? 1 : 0;
            case "mehrfach":
            {
                var sel = (e.Gewaehlt ?? []).Where(i => i >= 0 && i < f.Antworten.Count).Distinct().ToList();
                var right = f.Antworten.Count(a => a.Richtig); var wrong = f.Antworten.Count - right;
                if (right == 0) return 0;
                var hit = sel.Count(i => f.Antworten[i].Richtig); var miss = sel.Count(i => !f.Antworten[i].Richtig);
                return Math.Clamp((double)hit / right - (wrong == 0 ? 0 : (double)miss / wrong), 0, 1);
            }
            case "luecke":
            {
                var gaps = Luecken(f.Text); if (gaps.Count == 0) return 0;
                var typed = e.Luecken ?? [];
                var ok = 0;
                for (var i = 0; i < gaps.Count; i++)
                    if (i < typed.Count && typed[i] is { } t && t.Trim().Length > 0 && gaps[i].Any(s => LueckeOk(s, t))) ok++;
                return (double)ok / gaps.Count;
            }
            case "zuordnen":
            {
                if (f.Paare.Count == 0) return 0;
                var z = e.Zuordnung ?? [];
                var ok = 0;
                for (var i = 0; i < f.Paare.Count; i++)
                    if (i < z.Count && z[i] >= 0 && z[i] < f.Paare.Count && string.Equals(f.Paare[z[i]].Rechts.Trim(), f.Paare[i].Rechts.Trim(), StringComparison.OrdinalIgnoreCase)) ok++;
                return (double)ok / f.Paare.Count;
            }
            case "reihenfolge": // Anteil der Einträge, die an der richtigen Stelle liegen (gleicher Text gilt als gleich)
            {
                var z = e.Reihe ?? []; if (f.Antworten.Count == 0 || z.Count != f.Antworten.Count || z.Distinct().Count() != z.Count) return 0;
                var ok = 0;
                for (var i = 0; i < z.Count; i++) if (z[i] >= 0 && z[i] < z.Count && Gleich(f.Antworten[z[i]], f.Antworten[i])) ok++;
                return (double)ok / z.Count;
            }
            case "schieber": return f.Schieber is { } sr && e.Zahl is { } zahl && double.IsFinite(zahl) && Math.Abs(zahl - sr.Ziel) <= Math.Max(0, sr.Toleranz) + 1e-9 ? 1 : 0;
            default: return 0;
        }
    }

    /// <summary>Punkte für eine Antwort; mit Tempo-Bonus bis zu +50 %, wenn voll richtig und schnell (nur mit Zeitlimit).</summary>
    public static double Punkte(Quiz q, QuizFrage f, QuizEingabe e, double sekunden)
    {
        if (f.Typ == "umfrage") return 0;
        var a = Anteil(f, e); var p = a * f.Punkte; var limit = q.ZeitFuer(f);
        if (limit > 0 && sekunden > limit) return 0; // Zeit abgelaufen
        if (q.TempoBonus && limit > 0 && a >= 1) p += f.Punkte * 0.5 * Math.Clamp(1 - sekunden / limit, 0, 1);
        return Math.Round(p, 2);
    }

    /// <summary>Bis zu dieser Länge muss eine Lücke genau stimmen.</summary>
    public const int ExactUpTo = 4;

    /// <summary>T-0779 (Gegenprüfung H1/M-A): Regel für Lücken im Quiz – Lösungen bis <see cref="ExactUpTo"/> Zeichen und Lösungen mit Ziffern nur genau
    /// („1988“ ist nicht „1989“, „Ast“ nicht „Ost“); längere Wörter wie bei den Karteikarten mit einem Tippfehler je 6 Zeichen (<see cref="LearnBox.CheckTyped"/>).
    /// Gilt nur im Quiz; „Eintippen“ der Karteikarten bleibt unverändert. Derselbe Ablauf steht als <c>tqTypo</c> im HTML-Spieler.</summary>
    public static bool LueckeOk(string expected, string typed)
    {
        static string N(string s) => string.Join(' ', (s ?? "").Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.', '!');
        var e = N(expected); var t = N(typed);
        if (e == t) return true;
        if (e.Length <= ExactUpTo || e.Any(char.IsDigit)) return false;
        return LearnBox.CheckTyped(expected, typed).Ok;
    }

    /// <summary>T-0829d2: gleicher Text und gleiches Bild – sonst wären Einträge, die nur aus Bildern bestehen, alle gleich.</summary>
    static bool Gleich(QuizAntwort a, QuizAntwort b) => string.Equals(a.Text.Trim(), b.Text.Trim(), StringComparison.OrdinalIgnoreCase) && a.Bild == b.Bild;

    /// <summary>Richtige Lösung in einem Satz (Rückmeldung, Auswertung, Lösungsblatt). <paramref name="folge"/>: Anzeige-Reihenfolge, nach der Bilder ohne Text benannt sind.</summary>
    public static string Loesung(QuizFrage f, IReadOnlyList<int>? folge = null) => f.Typ switch
    {
        "auswahl" or "wahrfalsch" or "mehrfach" => string.Join(", ", Enumerable.Range(0, f.Antworten.Count).Where(i => f.Antworten[i].Richtig).Select(i => AntwortName(f, i, folge))),
        "luecke" => string.Join(", ", Luecken(f.Text).Select(g => g[0])),
        "zuordnen" => string.Join("; ", f.Paare.Select(p => $"{p.Links} → {p.Rechts}")),
        "reihenfolge" => string.Join(" → ", Enumerable.Range(0, f.Antworten.Count).Select(i => AntwortName(f, i, folge))),
        "schieber" when f.Schieber is { } s => ZahlText(s.Ziel, s.Einheit) + (s.Toleranz > 0 ? $" (± {ZahlText(s.Toleranz)})" : ""),
        _ => "",
    };

    // ---------- Mischen ----------

    /// <summary>Reihenfolge der Fragen für einen Durchgang (gleicher Startwert = gleiche Reihenfolge).</summary>
    public static List<int> Reihenfolge(Quiz q, int seed)
    {
        var idx = Enumerable.Range(0, q.Fragen.Count).ToList();
        if (q.FragenMischen) { var r = new Random(seed); idx = [.. idx.OrderBy(_ => r.Next())]; }
        return idx;
    }

    /// <summary>Anzeige-Reihenfolge der Antworten (Wahr/Falsch bleibt immer „Wahr, Falsch“).</summary>
    public static List<int> AntwortReihenfolge(Quiz q, QuizFrage f, int seed)
    {
        var n = f.Typ == "zuordnen" ? f.Paare.Count : f.Antworten.Count;
        var idx = Enumerable.Range(0, n).ToList();
        if ((q.AntwortenMischen || f.Typ is "zuordnen" or "reihenfolge") && f.Typ is not ("wahrfalsch" or "umfrage")) 
        {
            // Eine Reihenfolge darf nie schon gelöst erscheinen: neu ziehen (T-0829d2), nicht verschieben – sonst käme eine bestimmte Reihenfolge doppelt so oft vor
            var r = new Random(seed ^ f.Id.GetHashCode(StringComparison.Ordinal)); var versuche = 0;
            do { for (var i = n - 1; i > 0; i--) { var j = r.Next(i + 1); (idx[i], idx[j]) = (idx[j], idx[i]); } }
            while (f.Typ == "reihenfolge" && n > 1 && idx.Select((v, i) => Gleich(f.Antworten[v], f.Antworten[i])).All(x => x) && ++versuche < 200);
        }
        return idx;
    }
}

/// <summary>Ein Durchgang im Spielmodus: Fragen der Reihe nach, Zeit je Frage, Punkte, Auswertung. Die Zeit misst die Oberfläche und gibt sie mit.</summary>
public sealed class QuizSpiel
{
    public sealed record Ergebnis(int Frage, double Anteil, double Punkte, double Sekunden, bool ZeitUm);
    public Quiz Quiz { get; }
    public int Seed { get; }
    public IReadOnlyList<int> Reihenfolge { get; }
    public List<Ergebnis> Ergebnisse { get; } = [];
    /// <summary>T-0829d: was die Person eingegeben hat, je Ergebnis (bei Umfragen steht es statt einer Lösung in der Auswertung).</summary>
    public List<QuizEingabe> Eingaben { get; } = [];
    /// <summary>T-0829d: Das Quiz besteht nur aus Umfragen – dann gibt es kein „bestanden“.</summary>
    public bool NurUmfrage => Quiz.Fragen.All(f => f.Typ == "umfrage");
    public QuizSpiel(Quiz q, int seed)
    {
        if (q.Fragen.Count == 0) throw new InvalidOperationException("Das Quiz hat noch keine Frage.");
        if (QuizKit.Pruefen(q).FirstOrDefault(x => x.Fehler) is { } err) throw new InvalidOperationException($"Vor dem Spielen: {err.Feld} – {err.Text}");
        Quiz = q.Copy(); Seed = seed; Reihenfolge = QuizKit.Reihenfolge(Quiz, seed);
    }
    public bool Fertig => Ergebnisse.Count >= Reihenfolge.Count;
    public int Position => Ergebnisse.Count;
    public QuizFrage? Aktuell => Fertig ? null : Quiz.Fragen[Reihenfolge[Position]];
    /// <summary>Wurde die aktuelle Frage schon beantwortet (Rückmeldung wird gezeigt)?</summary>
    public Ergebnis? Letztes => Ergebnisse.Count > 0 ? Ergebnisse[^1] : null;

    public Ergebnis Antworten(QuizEingabe e, double sekunden)
    {
        var f = Aktuell ?? throw new InvalidOperationException("Das Quiz ist schon zu Ende.");
        var limit = Quiz.ZeitFuer(f); var um = limit > 0 && sekunden > limit;
        var r = new Ergebnis(Reihenfolge[Position], um ? 0 : QuizKit.Anteil(f, e), QuizKit.Punkte(Quiz, f, e, sekunden), Math.Round(sekunden, 1), um);
        Ergebnisse.Add(r); Eingaben.Add(e); return r;
    }
    /// <summary>Zeit abgelaufen: Frage zählt 0 Punkte.</summary>
    public Ergebnis ZeitAbgelaufen() { var f = Aktuell ?? throw new InvalidOperationException("Das Quiz ist schon zu Ende."); var r = new Ergebnis(Reihenfolge[Position], 0, 0, Quiz.ZeitFuer(f), true); Ergebnisse.Add(r); Eingaben.Add(new()); return r; }

    public double Punkte => Math.Round(Ergebnisse.Sum(r => r.Punkte), 2);
    public double Max => Quiz.MaxPunkte;
    /// <summary>Punkte ohne Tempo-Bonus.</summary>
    public double Grundpunkte => Math.Round(Ergebnisse.Sum(r => r.Anteil * QuizKit.PunkteVon(Quiz.Fragen[r.Frage])), 2);
    /// <summary>Prozent der Grundpunkte (ohne Tempo-Bonus, damit „bestanden“ nicht von der Geschwindigkeit abhängt).</summary>
    public int Prozent => Max <= 0 ? 0 : (int)Math.Round(100 * Ergebnisse.Sum(r => r.Anteil * QuizKit.PunkteVon(Quiz.Fragen[r.Frage])) / Max);
    public bool Bestanden => Fertig && (NurUmfrage || Prozent >= Quiz.Bestehen);
}

/// <summary>Einfaches Textformat für Fragen – zum Einfügen, für Dateien und für die KI:
/// „? Frage“ (oder „F:“), darunter „+ richtig“ / „- falsch“; „L: Text mit [Lücke]“; „Z: Frage“ mit Zeilen „Begriff = Bedeutung“;
/// „W: Aussage“ mit „+ Wahr“ oder „+ Falsch“; „R: Frage“ mit „- Eintrag“ in der richtigen Reihenfolge; „S: Frage“ mit „0 bis 100 = 42 ± 2 m“;
/// „U: Umfrage“ mit „- Antwort“; optional „E: Erklärung“ und „P: 2“ (Punkte). Fragen trennt eine Leerzeile oder die nächste Fragezeile.</summary>
public static partial class QuizText
{
    [GeneratedRegex(@"^\s*(?:\d{1,3}[.)]\s*)?(\?|F:|Frage:|L:|Lücke:|Luecke:|Z:|Zuordnen:|W:|Wahr/Falsch:|R:|Reihenfolge:|S:|Schieberegler:|U:|Umfrage:)\s*(.*)$", RegexOptions.IgnoreCase)] private static partial Regex Head();
    [GeneratedRegex(@"^\s*([+\-*~=])\s+(.*)$")] private static partial Regex Opt();
    [GeneratedRegex(@"^\s*(.+?)\s*(?:=|->|→)\s*(.+)$")] private static partial Regex Pair();
    /// <summary>Schieberegler: „0 bis 9000 Schritt 10 = 2962 ± 50 m“ (Schritt, Spielraum und Einheit freiwillig).</summary>
    [GeneratedRegex(@"^\s*(-?[\d.,]+)\s*(?:bis|\.\.)\s*(-?[\d.,]+)(?:\s*Schritt\s*([\d.,]+))?\s*=\s*(-?[\d.,]+)(?:\s*(?:±|\+-|\+/-)\s*([\d.,]+))?\s*(.*)$", RegexOptions.IgnoreCase)] private static partial Regex Range();
    const int MaxZeile = 5000;
    [GeneratedRegex(@"[ \t]{3,}")] private static partial Regex VieleLeer();
    static bool Num(string s, out double v) => double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v);
    static string N(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);

    public static (List<QuizFrage> Fragen, List<string> Ausgelassen) Parse(string text)
    {
        var res = new List<QuizFrage>(); var skipped = new List<string>();
        QuizFrage? cur = null; string kind = "";
        void Close()
        {
            if (cur is null) return;
            var f = cur; cur = null;
            if (kind == "w")
            {
                var right = f.Antworten.FirstOrDefault(a => a.Richtig)?.Text.Trim().ToLowerInvariant();
                if (right is "wahr" or "richtig" or "stimmt" or "ja" or "true") f.Antworten = QuizKit.WahrFalsch(true);
                else if (right is "falsch" or "nein" or "false" or "stimmt nicht") f.Antworten = QuizKit.WahrFalsch(false);
                else { skipped.Add(Short(f.Text) + " (Wahr/Falsch ohne „+ Wahr“ oder „+ Falsch“)"); return; }
            }
            else if (kind == "q")
            {
                var right = f.Antworten.Count(a => a.Richtig);
                var names = f.Antworten.Select(a => a.Text.Trim().ToLowerInvariant()).ToList();
                if (f.Antworten.Count == 2 && names.Contains("wahr") && names.Contains("falsch")) { f.Typ = "wahrfalsch"; f.Antworten = QuizKit.WahrFalsch(f.Antworten.First(a => a.Text.Trim().Equals("wahr", StringComparison.OrdinalIgnoreCase)).Richtig); }
                else f.Typ = right > 1 ? "mehrfach" : "auswahl";
                if (f.Antworten.Count < 2 || right == 0) { skipped.Add(Short(f.Text) + " (keine richtige Antwort oder weniger als zwei Antworten)"); return; }
            }
            else if (kind == "l" && QuizKit.Luecken(f.Text).Count == 0) { skipped.Add(Short(f.Text) + " (keine Lücke in [ ])"); return; }
            else if (kind is "r" or "u" && f.Antworten.Count < 2) { skipped.Add(Short(f.Text) + " (weniger als zwei Antworten)"); return; }
            else if (kind == "s" && f.Schieber is null) { skipped.Add(Short(f.Text) + " (Schieberegler ohne Zeile wie „0 bis 100 = 42“)"); return; }
            else if (kind == "z" && f.Paare.Count < 2) { skipped.Add(Short(f.Text) + " (weniger als zwei Paare)"); return; }
            if (f.Text.Trim().Length == 0) { skipped.Add("(Frage ohne Text)"); return; }
            res.Add(f);
        }
        foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
        {
            var line = raw.TrimEnd();
            if (line.Trim().Length == 0) { Close(); continue; }
            if (line.Length > MaxZeile) { skipped.Add(Short(line) + $" (Zeile länger als {MaxZeile} Zeichen)"); continue; }
            line = VieleLeer().Replace(line, "  "); // lange Lücken würden die Muster unten sehr langsam machen
            if (line.TrimStart().StartsWith("//", StringComparison.Ordinal) || line.TrimStart().StartsWith('#')) continue;
            if (Head().Match(line) is { Success: true } h)
            {
                Close();
                var tag = h.Groups[1].Value.ToLowerInvariant();
                kind = tag switch { "l:" or "lücke:" or "luecke:" => "l", "z:" or "zuordnen:" => "z", "w:" or "wahr/falsch:" => "w", "r:" or "reihenfolge:" => "r", "s:" or "schieberegler:" => "s", "u:" or "umfrage:" => "u", _ => "q" };
                cur = new QuizFrage { Typ = kind switch { "l" => "luecke", "z" => "zuordnen", "w" => "wahrfalsch", "r" => "reihenfolge", "s" => "schieber", "u" => "umfrage", _ => "auswahl" }, Text = h.Groups[2].Value.Trim() };
                continue;
            }
            if (cur is null) continue;
            var t = line.Trim();
            if (t.StartsWith("E:", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Erklärung:", StringComparison.OrdinalIgnoreCase)) { cur.Erklaerung = t[(t.IndexOf(':') + 1)..].Trim(); continue; }
            if (t.StartsWith("P:", StringComparison.OrdinalIgnoreCase) || t.StartsWith("Punkte:", StringComparison.OrdinalIgnoreCase))
            { if (double.TryParse(t[(t.IndexOf(':') + 1)..].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var p) && p is > 0 and <= 1000) cur.Punkte = p; continue; }
            if (kind is "q" or "w" && Opt().Match(t) is { Success: true } o)
            { cur.Antworten.Add(new QuizAntwort { Text = o.Groups[2].Value.Trim(), Richtig = o.Groups[1].Value is "+" or "*" or "=" }); continue; }
            if (kind is "r" or "u" && Opt().Match(t) is { Success: true } ro) { cur.Antworten.Add(new QuizAntwort { Text = ro.Groups[2].Value.Trim() }); continue; }
            if (kind == "s" && cur.Schieber is null && Range().Match(t) is { Success: true } rm && Num(rm.Groups[1].Value, out var von) && Num(rm.Groups[2].Value, out var bis) && Num(rm.Groups[4].Value, out var ziel))
            {
                cur.Schieber = new QuizSchieber { Von = von, Bis = bis, Ziel = ziel, Schritt = rm.Groups[3].Success && Num(rm.Groups[3].Value, out var st) && st > 0 ? st : 1, Toleranz = rm.Groups[5].Success && Num(rm.Groups[5].Value, out var tol) ? tol : 0, Einheit = rm.Groups[6].Value.Trim() };
                continue;
            }
            if (kind == "z" && Pair().Match(t.TrimStart('-', '+', '*', ' ')) is { Success: true } pm)
            { cur.Paare.Add(new QuizPaar { Links = pm.Groups[1].Value.Trim(), Rechts = pm.Groups[2].Value.Trim() }); continue; }
            cur.Text = (cur.Text + " " + t).Trim(); // Fortsetzung des Fragetexts
        }
        Close();
        return (res, skipped);
    }

    static string Short(string s) => s.Length > 50 ? "„" + s[..50] + "…“" : "„" + s + "“";

    /// <summary>Fragen im selben Textformat ausgeben (Gegenstück zu <see cref="Parse"/>).</summary>
    public static string Write(IEnumerable<QuizFrage> fragen)
    {
        var sb = new StringBuilder();
        static string Z(string s) => s.ReplaceLineEndings(" "); // T-0829d: ein Zeilenumbruch im Text wäre im Format eine neue Zeile
        foreach (var g in fragen)
        {
            var f = new QuizFrage { Typ = g.Typ, Text = Z(g.Text), Punkte = g.Punkte, Erklaerung = Z(g.Erklaerung), Schieber = g.Schieber, Antworten = [.. g.Antworten.Select((a, i) => new QuizAntwort { Text = Z(QuizKit.AntwortName(g, i)), Richtig = a.Richtig })], Paare = [.. g.Paare.Select(p => new QuizPaar { Links = Z(p.Links), Rechts = Z(p.Rechts) })] };
            switch (f.Typ)
            {
                case "luecke": sb.AppendLine("L: " + f.Text); break;
                case "zuordnen": sb.AppendLine("Z: " + f.Text); foreach (var p in f.Paare) sb.AppendLine($"{p.Links} = {p.Rechts}"); break;
                case "wahrfalsch": sb.AppendLine("W: " + f.Text); sb.AppendLine("+ " + (f.Antworten.FirstOrDefault(a => a.Richtig)?.Text ?? "Wahr")); break;
                case "reihenfolge": sb.AppendLine("R: " + f.Text); foreach (var a in f.Antworten) sb.AppendLine("- " + a.Text); break;
                case "umfrage": sb.AppendLine("U: " + f.Text); foreach (var a in f.Antworten) sb.AppendLine("- " + a.Text); break;
                case "schieber": { var s = f.Schieber ?? new(); sb.AppendLine("S: " + f.Text); sb.AppendLine($"{N(s.Von)} bis {N(s.Bis)}" + (s.Schritt != 1 ? $" Schritt {N(s.Schritt)}" : "") + $" = {N(s.Ziel)}" + (s.Toleranz > 0 ? $" ± {N(s.Toleranz)}" : "") + (s.Einheit.Trim().Length > 0 ? " " + s.Einheit.Trim() : "")); break; }
                default: sb.AppendLine("? " + f.Text); foreach (var a in f.Antworten) sb.AppendLine((a.Richtig ? "+ " : "- ") + a.Text); break;
            }
            if (f.Punkte != 1) sb.AppendLine("P: " + f.Punkte.ToString("0.##", CultureInfo.InvariantCulture));
            if (f.Erklaerung.Trim().Length > 0) sb.AppendLine("E: " + f.Erklaerung.Trim());
            sb.AppendLine();
        }
        return sb.ToString();
    }
}

/// <summary>Moodle-Austauschformat GIFT (Klartext, UTF-8). Export von Auswahl, Mehrfach, Wahr/Falsch, Lücken, Zuordnen und Schieberegler (als Zahlenfrage); Reihenfolge, Umfrage und Bilder kennt GIFT nicht (Hinweiszeile). Import der üblichen Teile (Auswahl, Mehrfach mit Prozent, Wahr/Falsch,
/// Kurzantwort/fehlendes Wort, Zuordnen, Erklärung). Nicht unterstützt und gemeldet: Zahlenfragen, Freitext (Essay), Beschreibungen.</summary>
public static partial class QuizGift
{
    static readonly double[] MoodleWeights = [100, 50, 33.33333, 25, 20, 16.66667, 14.28571, 12.5, 11.11111, 10];
    static string W(int n) => n >= 1 && n <= MoodleWeights.Length ? MoodleWeights[n - 1].ToString("0.#####", CultureInfo.InvariantCulture) : (100.0 / n).ToString("0.#####", CultureInfo.InvariantCulture);

    public static string Esc(string s)
    {
        var sb = new StringBuilder();
        foreach (var c in (s ?? "").Replace("\r", "").Replace("\n", " ")) { if (c is '~' or '=' or '#' or '{' or '}' or ':' or '\\') sb.Append('\\'); sb.Append(c); }
        return sb.ToString();
    }

    public static string Write(Quiz q)
    {
        var sb = new StringBuilder();
        sb.AppendLine("// " + q.Titel.Replace("\n", " ") + " – Format GIFT für Moodle"); // T-0784: kein Trendo-Branding in Nutzer-Inhalten
        sb.AppendLine("$CATEGORY: $course$/top/" + Esc(q.Titel.Replace("/", "-")));
        sb.AppendLine();
        var n = 0;
        foreach (var orig in q.Fragen)
        {
            n++; var f = orig;
            if (QuizKit.NurBild(orig)) // T-0829d2: GIFT kennt keine Bilder – die Antwort behält einen Namen, der Hinweis steht davor
            {
                if (orig.Typ is "auswahl" or "mehrfach") sb.AppendLine($"// Frage {n}: Antworten aus Bildern heißen hier „Bild A“, „Bild B“ …; die Bilder in Moodle selbst einfügen.");
                f = new() { Typ = orig.Typ, Text = orig.Text, Punkte = orig.Punkte, Erklaerung = orig.Erklaerung, Antworten = [.. orig.Antworten.Select((a, i) => new QuizAntwort { Text = QuizKit.AntwortName(orig, i), Richtig = a.Richtig })] };
            }
            var name = $"::Frage {n}::";
            var fb = f.Erklaerung.Trim().Length > 0 ? " ####" + Esc(f.Erklaerung.Trim()) : "";
            switch (f.Typ)
            {
                case "auswahl":
                    sb.Append(name).Append(Esc(f.Text)).Append(" {");
                    foreach (var a in f.Antworten.Where(a => a.Text.Trim().Length > 0)) sb.Append(a.Richtig ? " =" : " ~").Append(Esc(a.Text.Trim()));
                    sb.Append(fb).AppendLine(" }");
                    break;
                case "mehrfach":
                {
                    var right = f.Antworten.Count(a => a.Richtig); var wrong = f.Antworten.Count(a => !a.Richtig);
                    sb.Append(name).Append(Esc(f.Text)).Append(" {");
                    foreach (var a in f.Antworten.Where(a => a.Text.Trim().Length > 0)) sb.Append(" ~%").Append(a.Richtig ? W(right) : "-" + W(Math.Max(1, wrong))).Append('%').Append(Esc(a.Text.Trim()));
                    sb.Append(fb).AppendLine(" }");
                    break;
                }
                case "wahrfalsch":
                {
                    var wahr = f.Antworten.FirstOrDefault(a => a.Text.Trim().Equals("Wahr", StringComparison.OrdinalIgnoreCase))?.Richtig ?? true;
                    sb.Append(name).Append(Esc(f.Text)).Append(wahr ? " {TRUE" : " {FALSE").Append(fb).AppendLine("}");
                    break;
                }
                case "luecke":
                {
                    var gaps = QuizKit.Luecken(f.Text);
                    for (var g = 0; g < gaps.Count; g++)
                    {
                        var t = QuizKit.NurLuecke(f.Text, g, "\u0001");
                        var parts = t.Split('\u0001');
                        var nm = gaps.Count == 1 ? name : $"::Frage {n}.{g + 1}::";
                        sb.Append(nm).Append(Esc(parts[0])).Append('{');
                        foreach (var alt in gaps[g]) sb.Append(" =").Append(Esc(alt));
                        sb.Append(fb).Append(" }").AppendLine(parts.Length > 1 ? Esc(parts[1]) : "");
                        if (g < gaps.Count - 1) sb.AppendLine();
                    }
                    break;
                }
                case "schieber": // Zahlenfrage „{#Ziel:Spielraum}“
                {
                    var s = f.Schieber ?? new(); string G(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
                    sb.Append(name).Append(Esc(f.Text + (s.Einheit.Trim().Length > 0 ? $" (in {s.Einheit.Trim()})" : ""))).Append(" {#").Append(G(s.Ziel)).Append(s.Toleranz > 0 ? ":" + G(s.Toleranz) : "").Append(fb).AppendLine("}");
                    break;
                }
                case "reihenfolge" or "umfrage":
                    sb.AppendLine($"// Frage {n} ({QuizKit.TypName(f.Typ)}) fehlt hier: Das Format GIFT kennt diese Art nicht.");
                    break;
                case "zuordnen":
                    sb.Append(name).Append(Esc(f.Text)).Append(" {");
                    foreach (var p in f.Paare.Where(p => p.Links.Trim().Length > 0)) sb.Append(" =").Append(Esc(p.Links.Trim())).Append(" -> ").Append(Esc(p.Rechts.Trim()));
                    sb.Append(fb).AppendLine(" }");
                    break;
            }
            sb.AppendLine();
        }
        return sb.ToString();
    }

    /// <summary>Text in Fragen-Blöcke zerlegen: Leerzeilen trennen, „//“-Zeilen und „$CATEGORY“ fallen weg; „\“ schützt Sonderzeichen.</summary>
    public static (Quiz Quiz, List<string> Ausgelassen) Read(string text, string titel = "Importiertes Quiz")
    {
        var q = new Quiz { Titel = titel, FragenMischen = false };
        var skipped = new List<string>();
        var blocks = new List<string>(); var cur = new StringBuilder();
        foreach (var raw in (text ?? "").Replace("\r", "").TrimStart('﻿').Split('\n'))
        {
            var l = raw.Trim();
            if (l.StartsWith("//", StringComparison.Ordinal)) { if (q.Fragen.Count == 0 && blocks.Count == 0 && cur.Length == 0 && l.Contains("–")) q.Titel = l[2..].Split('–')[0].Trim(); continue; }
            if (l.StartsWith("$CATEGORY", StringComparison.OrdinalIgnoreCase)) continue;
            if (l.Length == 0) { if (cur.Length > 0) { blocks.Add(cur.ToString()); cur.Clear(); } continue; }
            cur.Append(cur.Length > 0 ? " " : "").Append(l);
        }
        if (cur.Length > 0) blocks.Add(cur.ToString());
        foreach (var b in blocks)
            try { if (Block(b) is { } f) q.Fragen.Add(f); else skipped.Add(Kurz(b)); }
            catch (FormatException e) { skipped.Add(Kurz(b) + " – " + e.Message); }
        if (q.Titel.Trim().Length == 0) q.Titel = titel;
        return (q, skipped);
    }

    static string Kurz(string b) { var s = Unesc(b); return s.Length > 60 ? s[..60] + "…" : s; }

    /// <summary>Position des ersten nicht geschützten Zeichens.</summary>
    static int Find(string s, char c, int from = 0)
    {
        for (var i = from; i < s.Length; i++) { if (s[i] == '\\') { i++; continue; } if (s[i] == c) return i; }
        return -1;
    }

    static string Unesc(string s)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < s.Length; i++) { if (s[i] == '\\' && i + 1 < s.Length) { sb.Append(s[++i]); continue; } sb.Append(s[i]); }
        return sb.ToString().Trim();
    }

    /// <summary>Teile eines Antwortblocks an nicht geschützten „=“ und „~“ (Rückmeldung nach „#“ wird abgetrennt).</summary>
    static List<(char Mark, string Text)> Parts(string body)
    {
        var res = new List<(char, string)>(); var sb = new StringBuilder(); char mark = '\0';
        for (var i = 0; i < body.Length; i++)
        {
            var c = body[i];
            if (c == '\\' && i + 1 < body.Length) { sb.Append(c).Append(body[++i]); continue; }
            if (c is '=' or '~' && !(c == '=' && i + 1 < body.Length && body[i + 1] == '>'))
            {
                if (mark != '\0' || sb.ToString().Trim().Length > 0) res.Add((mark, sb.ToString()));
                sb.Clear(); mark = c; continue;
            }
            sb.Append(c);
        }
        if (mark != '\0' || sb.ToString().Trim().Length > 0) res.Add((mark, sb.ToString()));
        // Rückmeldung je Antwort („#…“) abschneiden
        return [.. res.Select(p => (p.Item1, Find(p.Item2, '#') is var h and >= 0 ? p.Item2[..h] : p.Item2))];
    }

    static QuizFrage? Block(string b)
    {
        var s = b.Trim();
        if (s.StartsWith("::", StringComparison.Ordinal) && s.IndexOf("::", 2, StringComparison.Ordinal) is var e and > 0) s = s[(e + 2)..].Trim();
        if (s.StartsWith('[') && s.IndexOf(']') is var fe and > 0 && s[1..fe] is "html" or "moodle" or "plain" or "markdown") s = s[(fe + 1)..].Trim();
        var open = Find(s, '{'); if (open < 0) return null; // reine Beschreibung
        var close = Find(s, '}', open); if (close < 0) throw new FormatException("„}“ fehlt");
        var before = s[..open]; var after = s[(close + 1)..]; var body = s[(open + 1)..close].Trim();
        var f = new QuizFrage();
        // allgemeine Rückmeldung „####“
        var gf = body.IndexOf("####", StringComparison.Ordinal);
        if (gf >= 0) { f.Erklaerung = Unesc(body[(gf + 4)..]); body = body[..gf].Trim(); }
        if (body.StartsWith('#')) throw new FormatException("Zahlenfragen nennen keinen Bereich für den Schieberegler");
        if (body.Length == 0) throw new FormatException("Freitextfragen (Essay) gibt es im Quiz nicht");
        var upper = body.Split('#')[0].Trim().ToUpperInvariant();
        if (upper is "T" or "TRUE" or "F" or "FALSE")
        {
            f.Typ = "wahrfalsch"; f.Text = Unesc(before + " " + after); f.Antworten = QuizKit.WahrFalsch(upper.StartsWith('T')); return f;
        }
        var parts = Parts(body);
        if (parts.Count == 0) return null;
        if (parts.All(p => p.Mark == '=') && parts.Any(p => Find(p.Text, '-') is var a and >= 0 && a + 1 < p.Text.Length && p.Text[a + 1] == '>'))
        {
            f.Typ = "zuordnen"; f.Text = Unesc(before + " " + after);
            foreach (var p in parts)
            {
                var a = p.Text.IndexOf("->", StringComparison.Ordinal);
                if (a < 0) continue;
                f.Paare.Add(new QuizPaar { Links = Unesc(p.Text[..a]), Rechts = Unesc(p.Text[(a + 2)..]) });
            }
            return f;
        }
        if (parts.All(p => p.Mark == '=')) // Kurzantwort bzw. fehlendes Wort → Lückentext
        {
            var alts = string.Join("|", parts.Select(p => Unesc(Regex.Replace(p.Text, @"^%-?[\d.]+%", "")).Replace("[", "(").Replace("]", ")").Replace("|", "/")).Where(x => x.Length > 0));
            f.Typ = "luecke";
            f.Text = after.Trim().Length > 0 ? (Unesc(before) + " [" + alts + "] " + Unesc(after)).Trim() : (Unesc(before) + " [" + alts + "]").Trim();
            return f;
        }
        // Auswahl oder Mehrfachauswahl
        f.Text = Unesc(before + (after.Trim().Length > 0 ? " ____ " + after : ""));
        var weights = new List<double>();
        foreach (var p in parts)
        {
            var t = p.Text.Trim(); var weight = p.Mark == '=' ? 100.0 : 0;
            if (Regex.Match(t, @"^%(-?[\d.]+)%") is { Success: true } m) { weight = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); t = t[m.Length..]; }
            f.Antworten.Add(new QuizAntwort { Text = Unesc(t), Richtig = weight > 0 }); weights.Add(weight);
        }
        var right = f.Antworten.Count(a => a.Richtig);
        if (right == 0) throw new FormatException("keine richtige Antwort");
        f.Typ = right == 1 && weights.Max() >= 100 ? "auswahl" : "mehrfach";
        return f;
    }
}
