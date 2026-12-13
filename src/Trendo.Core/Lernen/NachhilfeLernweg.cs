using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Programs;

namespace Trendo.Core.Lernen;

/// <summary>T-0829d: Auswahlknöpfe, falsche Aufgaben wiederholen, Einstufungstest (NH-12), Lernbericht (NH-13), Vorlesen und Sprechen (NH-14).
/// Neue Felder im Dokument: „nochmal“ (Aufgaben zum Wiederholen) und „einstufung“ (laufender Test). Ältere Dokumente haben sie nicht und laufen unverändert weiter.</summary>
public static partial class Nachhilfe
{
    /// <summary>T-0829d2: Sind die gespeicherten Daten so aufgebaut, wie die Nachhilfe sie braucht? Sonst eine Meldung, welcher Teil beschädigt ist (alte Dokumente ohne neuere Felder sind in Ordnung).</summary>
    public static void DatenPruefen(JsonObject d)
    {
        static void Muss(bool ok, string teil) { if (!ok) throw new Business.BizDatenException($"Die Daten der Nachhilfe sind beschädigt ({teil})."); }
        static bool Liste(JsonNode? n, bool objekte = false) => n is null || n is JsonArray a && (!objekte || a.All(x => x is JsonObject));
        static bool Tag(JsonNode? n) => n.AsText() is not { Length: > 0 } t || DateTime.TryParseExact(t, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _);
        static bool Aufgabe(JsonNode? n) => n is null || n is JsonObject o && Liste(o["antworten"]) && Liste(o["hinweise"]) && Liste(o["eingaben"]);
        Muss(Aufgabe(d["uebung"]), "die offene Aufgabe");
        Muss(Liste(d["eigene"], true) && (d["eigene"] as JsonArray ?? []).All(Aufgabe), "eigene Übungen"); Muss(Liste(d["nochmal"], true) && (d["nochmal"] as JsonArray ?? []).All(Aufgabe), "Aufgaben zum Wiederholen");
        Muss(Liste(d["verlauf"], true), "der Verlauf");
        Muss(d["themen"] is null or JsonObject && (d["themen"] as JsonObject ?? []).All(t => t.Value is JsonObject s && Liste(s["runden"], true) && s["runde"] is null or JsonObject && Tag(s["faellig"]) && Tag(s["zuletzt"])), "der Lernstand");
        Muss(d["einstufung"] is null || d["einstufung"] is JsonObject e && Liste(e["aufgaben"], true) && (e["aufgaben"] as JsonArray ?? []).All(Aufgabe) && Liste(e["ergebnis"]), "die Einstufung");
    }

    /// <summary>Alle Antworten, die bei einer Auswahl-Aufgabe zur Wahl stehen (aus der Klammer am Ende der Frage oder aus den Aufgaben des Themas); leer = frei eintippen.</summary>
    public static IReadOnlyList<string> Auswahl(JsonObject? uebung)
    {
        if (uebung is null || uebung["art"].AsText() != "wahl") return [];
        var frage = uebung["frage"].AsText() ?? ""; var richtig = (uebung["antworten"] as JsonArray)?.FirstOrDefault().AsText();
        if (KlammerAmEnde().Match(frage) is { Success: true } m)
        {
            var w = m.Groups[1].Value.Split([", ", " oder "], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (w.Length is >= 2 and <= 6 && w.Contains(richtig, StringComparer.Ordinal)) return w;
        }
        // Eigene oder erzeugte Aufgaben kennt das Thema nicht – dann nur anbieten, wenn die richtige Antwort dabei ist
        var alle = ThemaById(uebung["thema"].AsText())?.Items?.Where(i => i.Art == "wahl").Select(i => i.Antworten[0]).Distinct().OrderBy(a => a, StringComparer.Ordinal).ToList();
        return alle is { Count: >= 2 } && alle.Contains(richtig ?? "", StringComparer.Ordinal) ? alle : [];
    }
    [GeneratedRegex(@"\(([^()]*\soder\s[^()]*)\)\s*$")] private static partial Regex KlammerAmEnde();

    /// <summary>Nächstgelegene Klasse, für die es in diesem Fach einen Lernpfad gibt (bei Gleichstand die niedrigere).</summary>
    public static int PassendeKlasse(string fach, int klasse) =>
        Enumerable.Range(1, 13).Where(k => Pfad(fach, k).Count > 0).OrderBy(k => Math.Abs(k - klasse)).ThenBy(k => k).Cast<int?>().FirstOrDefault() ?? klasse;

    // ───────────────────────── Entwürfe ─────────────────────────

    /// <summary>Angefangener Text eines Felds. Er steht in den Begleitdaten des Dokuments: gespeichert mit jedem Speichern, aber kein Rückgängig-Schritt und nicht für die KI sichtbar.</summary>
    public static string Entwurf(ProgramDocument d, string feld) => (d.Meta["entwurf"] as JsonObject)?[feld].AsText() ?? "";
    public static void EntwurfSetzen(ProgramDocument d, string feld, string text)
    {
        if (Entwurf(d, feld) == text) return;
        d.EditMeta(m =>
        {
            if (m["entwurf"] is not JsonObject e) m["entwurf"] = e = [];
            // nur die Antwort der offenen Aufgabe bleibt – alte Antwortentwürfe räumen sich selbst weg
            if (feld.StartsWith("antwort:", StringComparison.Ordinal)) foreach (var k in e.Select(x => x.Key).Where(k => k.StartsWith("antwort:", StringComparison.Ordinal)).ToList()) e.Remove(k);
            if (text.Length == 0) e.Remove(feld); else e[feld] = text.Length > 4000 ? text[..4000] : text;
        });
    }
    /// <summary>Entwurfsfeld der Antwort zu genau dieser Aufgabe.</summary>
    public static string AntwortFeld(JsonObject? uebung) => "antwort:" + (uebung is null ? "" : Uid(uebung));

    // ───────────────────────── Falsche Aufgaben nochmal ─────────────────────────

    public const int MaxNochmal = 50;
    static IEnumerable<JsonObject> NochmalListe(ProgramDocument d) => d.List("nochmal").OfType<JsonObject>().Where(o => ThemaById(o["thema"].AsText())?.Fach == FachOf(d));
    /// <summary>Wie viele Aufgaben des Fachs zum Wiederholen warten.</summary>
    public static int NochmalAnzahl(ProgramDocument d) => NochmalListe(d).Count();

    /// <summary>Nach jeder gewerteten Übung: beim ersten Versuch richtig → aus der Liste, sonst die ganze Aufgabe merken (auch erzeugte).</summary>
    static void NochmalMerken(JsonObject x, JsonObject uebung, bool sofortRichtig)
    {
        var frage = uebung["frage"].AsText(); var thema = uebung["thema"].AsText(); var list = x["nochmal"] as JsonArray;
        if (list?.OfType<JsonObject>().FirstOrDefault(o => o["frage"].AsText() == frage && o["thema"].AsText() == thema) is { } alt) list.Remove(alt);
        if (sofortRichtig) return;
        if (list is null) x["nochmal"] = list = [];
        var o = new JsonObject(); foreach (var k in new[] { "thema", "frage", "antworten", "erklaerung", "hinweise", "art", "einheit", "quelle" }) o[k] = uebung[k]?.DeepClone();
        list.Add(o); while (list.Count > MaxNochmal) list.RemoveAt(0);
    }

    /// <summary>Älteste Aufgabe öffnen, die nicht auf Anhieb geklappt hat – zuerst aus dem aktuellen Thema. Null, wenn keine wartet.</summary>
    public static JsonObject? NochmalUeben(ProgramDocument d)
    {
        var letzte = Uebung(d)?["frage"].AsText(); var t = d.Text("thema");
        var o = NochmalListe(d).OrderBy(x => x["frage"].AsText() == letzte).ThenBy(x => x["thema"].AsText() != t).FirstOrDefault(); if (o is null) return null;
        var u = Json(ItemOf(o), o["thema"].AsText()!, o["quelle"].AsText() is "eigen" or "ki" ? o["quelle"].AsText()! : "nochmal");
        d.Edit("Aufgabe wiederholen", x => { x["thema"] = u["thema"].AsText(); x["uebung"] = u; x["einstufung"] = null; });
        return u;
    }

    // ───────────────────────── Einstufungstest ─────────────────────────

    public const int EinstufungJeThema = 2, EinstufungThemen = 6;
    static int PosOf(JsonObject e) => (int)ProgramDocument.ToNumber(e["pos"]);
    public static bool EinstufungLaeuft(ProgramDocument d) => d.Data["einstufung"] is JsonObject e && e["aufgaben"] is JsonArray a && PosOf(e) >= 0 && PosOf(e) < a.Count;
    public static (int Nummer, int Von) EinstufungStand(ProgramDocument d) => d.Data["einstufung"] is JsonObject e && e["aufgaben"] is JsonArray a ? (Math.Min(PosOf(e) + 1, a.Count), a.Count) : (0, 0);

    /// <summary>Einstufung starten: je zwei Aufgaben aus bis zu sechs Themen des Lernpfads, von leicht nach schwer. Zählt nicht in Verlauf und Wiederholungsplan.</summary>
    public static void EinstufungStarten(ProgramDocument d, Random? rng = null)
    {
        var pfad = Pfad(FachOf(d), KlasseOf(d)).ToList(); if (pfad.Count == 0) throw new InvalidOperationException("Für diese Klasse gibt es in diesem Fach noch keine Themen.");
        rng ??= new Random();
        // gleichmäßig über den Pfad verteilt, damit Leichtes und Schweres vorkommt
        var themen = pfad.Count <= EinstufungThemen ? pfad : [.. Enumerable.Range(0, EinstufungThemen).Select(i => pfad[(int)Math.Round(i * (pfad.Count - 1) / (double)(EinstufungThemen - 1))]).Distinct()];
        var list = new JsonArray();
        foreach (var t in themen)
        {
            var items = new List<Item>();
            if (t.Generator is { } g) for (var n = 0; items.Count < EinstufungJeThema && n < 50; n++) { var i = g(rng); if (items.All(x => x.Frage != i.Frage)) items.Add(i); }
            if (items.Count < EinstufungJeThema && t.Items is { } fest) items.AddRange(fest.OrderBy(_ => rng.Next()).Take(EinstufungJeThema - items.Count));
            foreach (var i in items) list.Add(Json(i, t.Id, "einstufung"));
        }
        d.Edit("Einstufung begonnen", x => { x["einstufung"] = new JsonObject { ["pos"] = 0, ["aufgaben"] = list, ["ergebnis"] = new JsonArray() }; x["uebung"] = null; });
    }

    public static JsonObject? EinstufungAufgabe(ProgramDocument d) => EinstufungLaeuft(d) && d.Data["einstufung"] is JsonObject e ? e["aufgaben"]![PosOf(e)] as JsonObject : null;

    /// <summary>Antwort der Einstufung; <paramref name="eingabe"/> null = „Weiß ich noch nicht“. Unlesbare Eingaben zählen nicht (<c>Zaehlt = false</c>).</summary>
    public static Pruefung EinstufungAntwort(ProgramDocument d, string? eingabe)
    {
        var a = EinstufungAufgabe(d) ?? throw new InvalidOperationException("Es läuft gerade keine Einstufung.");
        var p = eingabe is null ? new Pruefung(false, "Kein Problem – das lernst du hier.") : Vergleiche(ItemOf(a), eingabe);
        if (!p.Zaehlt) return p;
        var fertig = false;
        d.Edit(eingabe is null ? "Aufgabe übersprungen" : "Einstufung beantwortet", x =>
        {
            var e = (JsonObject)x["einstufung"]!; if (e["ergebnis"] is not JsonArray erg) e["ergebnis"] = erg = [];
            erg.Add(p.Richtig); e["pos"] = PosOf(e) + 1;
            if (PosOf(e) < ((JsonArray)e["aufgaben"]!).Count) return;
            fertig = true; EinstufungAuswerten(x, e);
        });
        return p with { Rueckmeldung = fertig ? EinstufungText(d) : p.Richtig ? "Richtig!" : eingabe is null ? p.Rueckmeldung : "Das üben wir noch." };
    }

    static void EinstufungAuswerten(JsonObject x, JsonObject e)
    {
        var aufgaben = ((JsonArray)e["aufgaben"]!).OfType<JsonObject>().ToList(); var erg = ((JsonArray)e["ergebnis"]!).Select(r => r.AsBool()).ToList();
        if (x["themen"] is not JsonObject themen) x["themen"] = themen = []; string? start = null;
        foreach (var g in aufgaben.Select((a, i) => (Thema: a["thema"].AsText()!, Ok: i < erg.Count && erg[i])).GroupBy(a => a.Thema))
        {
            var alle = g.All(a => a.Ok); if (!alle) start ??= g.Key;
            if (!alle && !g.Any(a => a.Ok)) continue;
            // Geübtes bleibt, wie es ist: Die Einstufung setzt nur Themen, die noch „neu“ sind
            if (themen[g.Key] is JsonObject alt && (alt["stufe"].AsText() ?? "neu") != "neu") continue;
            if (themen[g.Key] is not JsonObject st) themen[g.Key] = st = NeuerStand();
            st["stufe"] = alle ? "vertraut" : "versucht";
        }
        start ??= aufgaben[^1]["thema"].AsText();
        x["thema"] = start; x["uebung"] = null; e["start"] = start; e["richtig"] = erg.Count(r => r);
    }

    /// <summary>Ergebnis in einem Satz; leer, solange keine Einstufung fertig ist.</summary>
    public static string EinstufungText(ProgramDocument d)
    {
        if (d.Data["einstufung"] is not JsonObject e || ThemaById(e["start"].AsText()) is not { } t) return "";
        return $"Fertig! {(int)ProgramDocument.ToNumber(e["richtig"])} von {(e["aufgaben"] as JsonArray)?.Count} Aufgaben konntest du schon. Ein guter Startpunkt für dich: {t.Titel}.";
    }
    public static void EinstufungBeenden(ProgramDocument d) { if (d.Data["einstufung"] is not null) d.Edit("Einstufung beendet", x => x["einstufung"] = null); }

    // ───────────────────────── Lernbericht ─────────────────────────

    /// <summary>Bericht für Eltern und Lehrkräfte als Textdokument: Stand je Thema, geübte Tage, Wiederholungen, Aufgaben mit Schwierigkeiten. Sachlich, ohne Noten, der Name bleibt als Zeile frei.</summary>
    public static Office.TextDoc Bericht(ProgramDocument d, DateTime? heute = null)
    {
        var tag = (heute ?? DateTime.Today).Date; var de = CultureInfo.GetCultureInfo("de-DE");
        var fach = Faecher.FirstOrDefault(f => f.Id == FachOf(d))?.Name ?? ""; var doc = new Office.TextDoc { Title = "Lernbericht " + fach }; doc.Blocks.Clear();
        void P(string t, Office.ParaStyle s = Office.ParaStyle.Text) => doc.Blocks.Add(new Office.Para(t, s));
        P("Lernbericht: " + fach, Office.ParaStyle.Title);
        P($"Klasse {KlasseOf(d)} · Stand {tag.ToString("d. MMMM yyyy", de)}", Office.ParaStyle.Subtitle);
        P("Name: ______________________________");
        var verlauf = d.List("verlauf").OfType<JsonObject>().Where(v => ThemaById(v["thema"].AsText())?.Fach == FachOf(d)).ToList();
        P("Überblick", Office.ParaStyle.Heading1);
        if (verlauf.Count == 0) P("In diesem Fach wurde noch nichts geübt.");
        else
        {
            var sofort = verlauf.Count(v => v["richtig"].AsBool() && v["ersterVersuch"].AsBool()); var spaeter = verlauf.Count(v => v["richtig"].AsBool() && !v["ersterVersuch"].AsBool());
            var tage = verlauf.Select(v => v["datum"].AsText()).Distinct().Count();
            P($"{verlauf.Count} {(verlauf.Count == 1 ? "Aufgabe" : "Aufgaben")} an {tage} {(tage == 1 ? "Tag" : "Tagen")}: {sofort} sofort richtig, {spaeter} nach weiteren Versuchen, {verlauf.Count - sofort - spaeter} mit Lösungsweg.");
            P($"{Fortschritt(d)} % dieses Lernpfads sind geschafft.");
        }
        P("Stand je Thema", Office.ParaStyle.Heading1);
        var pfad = Pfad(FachOf(d), KlasseOf(d));
        foreach (var t in Themen.Where(t => t.Fach == FachOf(d) && (pfad.Contains(t) || Stand(d, t).Stufe != "neu")).OrderBy(t => t.VonKlasse).ThenBy(t => t.Titel, StringComparer.Ordinal))
        {
            var s = Stand(d, t);
            P($"{t.Titel}: {StufeName(s.Stufe)}" + (s.Richtig + s.Falsch > 0 ? $" – {s.Richtig} richtig, {s.Falsch} mit Lösungsweg" : s.Stufe != "neu" ? " – aus der Einstufung" : "") + (s.Faellig is { } f ? f.Date <= tag ? ", Wiederholung steht an" : $", Wiederholung am {f:dd.MM.yyyy}" : ""));
        }
        var offen = NochmalListe(d).TakeLast(12).ToList();
        if (offen.Count > 0)
        {
            P("Hier hilft noch Übung", Office.ParaStyle.Heading1);
            foreach (var o in offen) P($"{ThemaById(o["thema"].AsText())!.Titel}: {o["frage"].AsText()} Lösung: {Musterloesung((o["antworten"] as JsonArray)?.FirstOrDefault().AsText() ?? "", o["art"].AsText(), o["einheit"].AsText())}");
        }
        P("So liest man den Bericht", Office.ParaStyle.Heading1);
        P($"Eine Runde hat {RundeLaenge} Aufgaben. Der Stand eines Themas steigt, wenn in einer Runde fast alles auf Anhieb klappt; „gemeistert“ verlangt das an zwei verschiedenen Tagen. Der Bericht ist keine Note.");
        return doc;
    }

    // ───────────────────────── Vorlesen und Sprechen ─────────────────────────

    /// <summary>Aufgabentext zum Vorlesen: Rechenzeichen, Brüche und Lücken als Wörter.</summary>
    public static string Vorlesetext(string frage)
    {
        var s = frage.Replace('−', '-').Replace('–', '-');
        s = Regex.Replace(s, @"_+", " Lücke ");
        s = s.Replace("km/h", "Kilometer pro Stunde").Replace("g/cm³", "Gramm pro Kubikzentimeter");
        s = Regex.Replace(s, @"(\d+)/(\d+)", "$1 durch $2");
        s = Regex.Replace(s, @"=\s*\?", "ist gleich wie viel?");
        foreach (var (z, w) in new[] { ("=", " ist gleich "), ("·", " mal "), ("+", " plus "), ("²", " hoch 2"), ("³", " hoch 3"), ("⁴", " hoch 4"), ("⁵", " hoch 5"), ("⁶", " hoch 6"), ("%", " Prozent") }) s = s.Replace(z, w);
        s = Regex.Replace(s, @"(?<=\d)\s*:\s*(?=\d)", " geteilt durch ");
        s = Regex.Replace(s, @"(?<=[\p{L}\d)])\s+-\s+(?=\d)", " minus "); s = Regex.Replace(s, @"(?<![\p{L}\d])-(?=\d)", "minus ");
        return Regex.Replace(s, @"\s+", " ").Trim();
    }

    /// <summary>Gesprochene Antwort (Mitschrift) in eine Eingabe umsetzen: Satzzeichen weg, bei Zahlen Zahlwörter zu Ziffern, „Rest“, „durch“ und „Komma“ wie getippt.</summary>
    public static string AusSprache(JsonObject? uebung, string? gehoert)
    {
        var s = Regex.Replace(Regex.Replace(gehoert ?? "", @"\[[^\]]*\]|\([^)]*\)", " "), @"\s+", " ").Trim().Trim('.', '!', '?', ',', '„', '“', '"').Trim();
        if (s.Length > 120) s = s[..120].Trim();
        var art = uebung?["art"].AsText();
        if (art == "wahl") return Auswahl(uebung).FirstOrDefault(w => string.Equals(w, s, StringComparison.CurrentCultureIgnoreCase)) ?? s;
        if (art is not ("zahl" or "bruch" or "rest")) return s;
        var z = Regex.Replace(s.ToLowerInvariant(), @"^(das ist|das sind|es sind|es ist|ist|gleich)\s+", "");
        z = string.Join(" ", z.Split(' ').Select(w => Zahlwort(Flach(w))));
        z = Regex.Replace(z, @"^minus\s*(?=\d)", "-");
        if (art == "bruch") z = Regex.Replace(z, @"(\d+)\s*(?:geteilt\s+)?durch\s*(\d+)", "$1/$2");
        if (art == "rest") z = Regex.Replace(z, @"\s*rest\s*", " R ");
        return Regex.Replace(z, @"(\d+)\s*komma\s*(\d)", "$1,$2").Trim();
    }
}
