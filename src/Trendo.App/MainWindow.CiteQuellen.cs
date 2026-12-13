using Avalonia.Controls;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>STUDIO-CITE-01: was „Recherche mit Quellen“ mit dem Dokument tut – Quellen, Zitate, Sammlungen, Schlagwörter, Anhänge; Angaben aus einer DOI (Crossref, ohne Konto),
/// aus BibTeX/RIS und aus dem Recherche-Studio. Woher eine Angabe stammt, steht an der Quelle. Netzabrufe laufen nur nach Klick über <see cref="ReadOnlyWeb"/> (nie ins Heimnetz).</summary>
public partial class MainWindow
{
    // ---------------- Ansicht je Dokument ----------------

    /// <summary>Was die Seite gerade zeigt. Gehört zum geöffneten Dokument, wird nicht gespeichert.</summary>
    sealed class CiSicht
    {
        public string? Sel; public string Suche = "", Sort = "person", Filter = "alle", Ansicht = "liste", Tab = "angaben", Doi = ""; public bool Ab;
        public readonly HashSet<string> Tags = new(StringComparer.CurrentCultureIgnoreCase); public CancellationTokenSource? Abruf, Einlesen;
        /// <summary>T-0829f2: Zusammenführen, das gerade auf die Wahl der Person wartet: Quelle und je Angabe der gewählte Wert.</summary>
        public (string Id, Dictionary<string, string> Wahl)? Eins;
        /// <summary>T-0829f2: Was Trendo beim Öffnen an einer fremden Datei richten musste – bleibt stehen, bis die Person es gelesen hat.</summary>
        public string Gerichtet = "";
    }
    static readonly ConditionalWeakTable<ProgramDocument, CiSicht> CiSichten = [];
    static CiSicht CiS(ProgramDocument d)
    {
        if (!CiSichten.TryGetValue(d, out var s)) CiSichten.Add(d, s = new() { Sel = CiteKit.Sorted(CiteSources(d)).FirstOrDefault()?.Id });
        return s;
    }
    string? _ciFokus;
    /// <summary>Dokument oder Trendo schließt: ein laufender Abruf dazu endet.</summary>
    void CiDokumentZu(ProgramDocument? d)
    {
        foreach (var x in d is null ? ProgramDocs(CiteKey).ToList() : [d]) if (CiSichten.TryGetValue(x, out var s)) { s.Abruf?.Cancel(); s.Einlesen?.Cancel(); }
    }

    // ---------------- Daten ----------------

    // T-0829f2: großzügige Grenzen gegen unbedienbare Felder. Gekürzt wird nie: Was darüber liegt, lehnt Trendo ab und lässt es im Feld stehen (CiPasst).
    public const int CiMaxFeld = 20_000, CiMaxNotiz = 200_000, CiMaxZitat = 100_000, CiMaxName = 200;

    /// <summary>Text unverändert zurückgeben oder mit klarer Meldung ablehnen. <paramref name="bisher"/>: Was eingelesen schon länger war, darf so lang bleiben.</summary>
    static string CiPasst(string v, int max, string was, int bisher = 0) => v.Length <= Math.Max(max, bisher) ? v
        : throw new InvalidOperationException($"„{was}“ ist zu lang: {v.Length.ToString("N0", De)} Zeichen, höchstens {max.ToString("N0", De)}. Es wurde nichts gekürzt und nichts übernommen.");
    static string CiName(string key, string kind) => key switch { "notes" => "Notizen", "tags" => "Schlagwörter", "collections" => "Sammlungen", "files" => "Anhänge", "kind" => "Art", _ => CiFields.FirstOrDefault(f => f.Key == key && f.Kinds.Contains(kind)).Label ?? CiFields.First(f => f.Key == key).Label };

    static readonly (string Key, string Label, string Hint, string[] Kinds)[] CiFields =
    [
        ("authors", "Autorin / Autor", "Nachname, Vorname; weitere mit Semikolon. Einrichtung in {…}", ["buch", "beitrag", "artikel", "webseite"]),
        ("title", "Titel", "", ["buch", "beitrag", "artikel", "webseite"]),
        ("editors", "Herausgeber", "Nachname, Vorname; weitere mit Semikolon", ["buch", "beitrag"]),
        ("journal", "Titel des Sammelbands", "", ["beitrag"]),
        ("journal", "Zeitschrift", "", ["artikel"]),
        ("journal", "Name der Webseite", "", ["webseite"]),
        ("year", "Jahr", "z. B. 2024 oder o. J.", ["buch", "beitrag", "artikel", "webseite"]),
        ("volume", "Jahrgang (Band)", "", ["artikel"]),
        ("issue", "Heft", "", ["artikel"]),
        ("pages", "Seiten", "z. B. 45–67", ["beitrag", "artikel", "buch"]),
        ("publisher", "Verlag", "", ["buch", "beitrag"]),
        ("place", "Ort", "", ["buch", "beitrag"]),
        ("edition", "Auflage", "z. B. 2", ["buch", "beitrag"]),
        ("isbn", "ISBN", "z. B. 978-3-…", ["buch", "beitrag"]),
        ("url", "Adresse (URL)", "https://…", ["webseite", "artikel", "beitrag", "buch"]),
        ("doi", "DOI", "10.…/…", ["artikel", "beitrag", "buch"]),
        ("accessed", "Abgerufen am", "TT.MM.JJJJ", ["webseite"]),
    ];

    static CiteKit.Source CiSource(JsonObject o) => new()
    {
        Id = Js(o["id"]), Kind = CiteKit.Kinds.Any(k => k.Id == Js(o["kind"])) ? Js(o["kind"]) : "buch", Authors = Js(o["authors"]), Title = Js(o["title"]), Year = Js(o["year"]),
        Publisher = Js(o["publisher"]), Place = Js(o["place"]), Edition = Js(o["edition"]), Journal = Js(o["journal"]), Volume = Js(o["volume"]), Issue = Js(o["issue"]),
        Pages = Js(o["pages"]), Url = Js(o["url"]), Doi = Js(o["doi"]), Accessed = Js(o["accessed"]), Origin = Js(o["origin"]),
        Editors = Js(o["editors"]), Notes = Js(o["notes"]), Tags = Js(o["tags"]), Collections = Js(o["collections"]), Files = Js(o["files"]), Isbn = Js(o["isbn"]),
    };

    static JsonObject CiJson(CiteKit.Source s)
    {
        var o = new JsonObject
        {
            ["id"] = s.Id, ["kind"] = s.Kind, ["authors"] = s.Authors, ["title"] = s.Title, ["year"] = s.Year, ["publisher"] = s.Publisher, ["place"] = s.Place, ["edition"] = s.Edition,
            ["journal"] = s.Journal, ["volume"] = s.Volume, ["issue"] = s.Issue, ["pages"] = s.Pages, ["url"] = s.Url, ["doi"] = s.Doi, ["accessed"] = s.Accessed,
        };
        // T-0735/T-0829f: nur, wenn etwas drinsteht – ältere Dateien bleiben gleich
        foreach (var (k, v) in new[] { ("origin", s.Origin), ("editors", s.Editors), ("notes", s.Notes), ("tags", s.Tags), ("collections", s.Collections), ("files", s.Files), ("isbn", s.Isbn) }) if (v.Length > 0) o[k] = v;
        return o;
    }

    public static List<CiteKit.Source> CiteSources(ProgramDocument d) => CiSourcesOf(d.Data);
    static List<CiteKit.Source> CiSourcesOf(JsonObject data) => (data["sources"] as JsonArray)?.OfType<JsonObject>().Select(CiSource).Where(s => s.Id.Length > 0).ToList() ?? [];
    public static List<CiteKit.Quote> CiteQuotes(ProgramDocument d) => CiQuotesOf(d.Data);
    static List<CiteKit.Quote> CiQuotesOf(JsonObject data) =>
        (data["quotes"] as JsonArray)?.OfType<JsonObject>().Select(o => new CiteKit.Quote(Js(o["id"]), Js(o["source"]), Js(o["text"]), Js(o["page"]), Js(o["note"]))).Where(q => q.Id.Length > 0).ToList() ?? [];
    static string CiStyle(ProgramDocument d) => CiteKit.Styles.Any(s => s.Id == d.Text("style")) ? d.Text("style") : "apa";

    static JsonArray CiJsonList(IEnumerable<CiteKit.Source> list) => new([.. list.Select(s => (JsonNode)CiJson(s))]);
    static JsonArray CiJsonList(IEnumerable<CiteKit.Quote> list) => new([.. list.Select(q => (JsonNode)new JsonObject { ["id"] = q.Id, ["source"] = q.SourceId, ["text"] = q.Text, ["page"] = q.Page, ["note"] = q.Note })]);
    static void CiSave(ProgramDocument d, IEnumerable<CiteKit.Source> list, string label, IEnumerable<CiteKit.Quote>? quotes = null) =>
        d.Edit(label, x => { x["sources"] = CiJsonList(list); if (quotes is not null) x["quotes"] = CiJsonList(quotes); });
    static void CiSaveQuotes(ProgramDocument d, IEnumerable<CiteKit.Quote> list, string label) { var l = list.ToList(); d.Edit(label, x => x["quotes"] = CiJsonList(l)); }
    static string NewId(string p) => p + Guid.NewGuid().ToString("N")[..8];

    static JsonObject CiteDoc(IEnumerable<CiteKit.Source>? sources = null, IEnumerable<CiteKit.Quote>? quotes = null) => new() { ["style"] = "apa", ["claim"] = "", ["sources"] = CiJsonList(sources ?? []), ["quotes"] = CiJsonList(quotes ?? []) };

    static JsonObject CiteSample() => CiteDoc(
        [
            new() { Id = "q-buch", Kind = "buch", Authors = "Muster, Erika; Beispiel, Max", Title = "Gärten für Einsteiger", Year = "2024", Publisher = "Grünverlag", Place = "Musterstadt", Edition = "2", Collections = "Einleitung", Tags = "Grundlagen\nBoden" },
            new() { Id = "q-artikel", Kind = "artikel", Authors = "Erika Muster", Title = "Boden und Klima", Year = "2023", Journal = "Zeitschrift für Gartenbau", Volume = "12", Issue = "3", Pages = "45–67", Collections = "Hauptteil", Tags = "Boden" },
            new() { Id = "q-web", Kind = "webseite", Authors = "{Gartenverband Musterstadt}", Title = "Wasser sparen im Garten", Year = "2025", Journal = "example.org", Url = "https://example.org/wasser-sparen", Accessed = "2026-11-03", Collections = "Hauptteil", Tags = "Wasser" },
        ],
        [new("z-1", "q-buch", "Ein guter Boden braucht vor allem Zeit und Geduld.", "12", "Für die Einleitung")]);

    static List<CiteKit.Source> CiNeed(ProgramDocument d) { var s = CiteSources(d); return s.Count > 0 ? s : throw new InvalidOperationException("Noch keine Quellen."); }
    static CiteKit.Source CiGewaehlt(ProgramDocument d) => CiteSources(d).FirstOrDefault(s => s.Id == CiS(d).Sel) ?? throw new InvalidOperationException("Wähle zuerst eine Quelle.");

    /// <summary>Alle Sammlungen: angelegte (auch leere) und solche, in denen Quellen liegen.</summary>
    static List<string> CiSammlungen(ProgramDocument d, IEnumerable<CiteKit.Source> list) =>
        [.. d.List("collections").Select(Js).Concat(list.SelectMany(s => CiteKit.Lines(s.Collections))).Where(x => x.Length > 0).Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.Create(De, true))];

    // ---------------- Quellen ----------------

    public CiteKit.Source CiteAdd(ProgramDocument d, string kind)
    {
        if (!CiteKit.Kinds.Any(k => k.Id == kind)) throw new ArgumentException("Art: Buch, Buchbeitrag, Artikel oder Webseite.");
        EingabeMussPassen(CiteKey, d); var v = CiS(d);
        var s = new CiteKit.Source { Id = NewId("q"), Kind = kind, Accessed = kind == "webseite" ? DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "", Collections = v.Filter.StartsWith("s:", StringComparison.Ordinal) ? v.Filter[2..] : "" };
        CiSave(d, CiteSources(d).Append(s).ToList(), "Neue Quelle");
        CiZeige(v, s.Id); v.Tab = "angaben"; _ciFokus = "cite-f-title";
        DokMeldung(CiteKey, d, $"Neue Quelle ({CiteKit.Kinds.First(k => k.Id == kind).Label}) – rechts ausfüllen.");
        return s;
    }

    /// <summary>Eine Quelle auswählen und dafür sorgen, dass sie in der Liste steht (Suche und Filter würden sie sonst verstecken).</summary>
    static void CiZeige(CiSicht v, string id) { v.Sel = id; v.Suche = ""; v.Tags.Clear(); v.Ansicht = "liste"; if (!v.Filter.StartsWith("s:", StringComparison.Ordinal)) v.Filter = "alle"; }

    public void CiteSet(ProgramDocument d, string id, string key, string value) => CiSetze(d, id, key, value, 0);

    static readonly HashSet<string> CiErlaubt = [.. CiFields.Select(f => f.Key), "kind", "notes", "tags", "collections", "files"];

    static string CiGrenze(CiteKit.Source s, string key, string? value) => CiPasst((value ?? "").Trim(), key is "notes" or "files" or "tags" or "collections" ? CiMaxNotiz : CiMaxFeld, CiName(key, s.Kind), Js(CiJson(s)[key]).Length);

    /// <summary>Ein Feld einer Quelle ändern. Eine Eingabe am Stück ist ein Rückgängig-Schritt (<paramref name="schritt"/>).</summary>
    static long CiSetze(ProgramDocument d, string id, string key, string value, long schritt)
    {
        var list = CiteSources(d); var i = list.FindIndex(s => s.Id == id);
        if (i < 0) throw new InvalidOperationException("Diese Quelle gibt es nicht mehr.");
        if (!CiErlaubt.Contains(key)) throw new ArgumentException("Unbekanntes Feld.");
        if (key == "kind" && CiteKit.Kinds.All(k => k.Id != value)) throw new ArgumentException("Art: Buch, Buchbeitrag, Artikel oder Webseite.");
        var o = CiJson(list[i]);
        var v = CiGrenze(list[i], key, value);
        if (key == "accessed" && v.Length > 0 && CiteKit.Date(v) is { } dt) v = dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        o[key] = v; var neu = CiSource(o); if (neu == list[i]) return schritt;
        list[i] = CiteKit.SameFacts(neu, list[i]) ? neu : neu with { Origin = CiteKit.Edited(neu.Origin) };
        return d.EditWeiter("Quelle geändert", x => x["sources"] = CiJsonList(list), schritt);
    }

    public void CiteRemove(ProgramDocument d, string id)
    {
        if (CiS(d).Sel == id) EingabeMussPassen(CiteKey, d);
        var all = CiteSources(d); if (all.All(s => s.Id != id)) return; var quotes = CiteQuotes(d); var weg = quotes.Count(q => q.SourceId == id);
        var rest = all.Where(s => s.Id != id).ToList(); var v = CiS(d); var shown = CiGefiltert(d, all); var pos = shown.FindIndex(s => s.Id == id);
        d.Edit("Quelle entfernt", x => { x["sources"] = CiJsonList(rest); x["quotes"] = CiJsonList(quotes.Where(q => q.SourceId != id)); (x["drafts"] as JsonObject)?.Remove(id); });
        if (v.Sel == id) { shown.RemoveAll(s => s.Id == id); v.Sel = shown.Count > 0 ? shown[Math.Clamp(pos, 0, shown.Count - 1)].Id : rest.FirstOrDefault()?.Id; }
        DokMeldung(CiteKey, d, (weg == 0 ? "Quelle" : weg == 1 ? "Quelle mit 1 Zitat" : $"Quelle mit {weg} Zitaten") + " entfernt. Strg+Z holt sie zurück.");
    }

    public CiteKit.Quote CiteAddQuote(ProgramDocument d, string sourceId, string text, string page, string note = "")
    {
        if (CiteSources(d).All(s => s.Id != sourceId)) throw new InvalidOperationException("Wähle zuerst eine Quelle.");
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Trag das Zitat ein.");
        var q = new CiteKit.Quote(NewId("z"), sourceId, CiPasst(text.Trim(), CiMaxZitat, "Zitat"), CiPasst((page ?? "").Trim(), CiMaxFeld, "Seite"), CiPasst((note ?? "").Trim(), CiMaxFeld, "Notiz zum Zitat")); var all = CiteQuotes(d).Append(q).ToList();
        d.Edit("Zitat", x => { x["quotes"] = CiJsonList(all); (x["drafts"] as JsonObject)?.Remove(sourceId); });
        DokMeldung(CiteKey, d, string.IsNullOrWhiteSpace(page) ? "⚠ Zitat gespeichert – ohne Seitenangabe." : "✓ Zitat gespeichert.");
        return q;
    }

    /// <summary>Angefangenes Zitat einer Quelle. Es steht im Dokument, damit nichts Getipptes verloren geht.</summary>
    static string CiEntwurf(ProgramDocument d, string id, string feld) => (d.Data["drafts"] as JsonObject)?[id] is JsonObject o ? Js(o[feld]) : "";
    static string CiEntwurfGrenze(ProgramDocument d, string id, string feld, string v) => CiPasst(v, feld == "text" ? CiMaxZitat : CiMaxFeld, feld switch { "text" => "Zitat", "page" => "Seite", _ => "Notiz zum Zitat" }, CiEntwurf(d, id, feld).Length);
    static long CiEntwurfSetzen(ProgramDocument d, string id, string feld, string v, long schritt)
    {
        CiEntwurfGrenze(d, id, feld, v);
        return d.EditWeiter("Zitat geschrieben", x =>
    {
        if (x["drafts"] is not JsonObject all) x["drafts"] = all = []; if (all[id] is not JsonObject o) all[id] = o = []; o[feld] = v;
    }, schritt);
    }

    /// <summary>T-0829f3: Feld mit einer Grenze. Ein Wechsel, der es wegnähme, fragt vorher nach; <paramref name="stand"/> ist der Text im Dokument (zum Verwerfen).</summary>
    void CiPruefen(TextBox t, ProgramDocument d, string? id, Action<string> grenze, Func<string> stand, bool sammlung = false)
    {
        var v = CiS(d); bool Da() => id is null || CiteSources(d).Any(s => s.Id == id);
        EingabePruefen(t, CiteKey, d, x => Da() ? EingabeSatz(() => grenze(x)) : null, Sicht, () => { var alt = Da() ? stand() : ""; if (BueroAnzeigen.TryGetValue(t, out var f)) f(alt); else t.Text = alt; });
        (string, Action) Sicht()
        {
            if (sammlung) { var f = v.Filter; return (f, () => v.Filter = f); }
            if (id is null) return ("", () => { });
            var (sel, tab, eins) = (v.Sel, v.Tab, v.Eins); return ($"{sel} {tab} {eins?.Id}", () => (v.Sel, v.Tab, v.Eins) = (sel, tab, eins));
        }
    }

    static List<CiteKit.Source> CiGleiche(ProgramDocument d, string id) => CiteKit.Duplicates(CiteSources(d)).FirstOrDefault(g => g.Any(s => s.Id == id)) ?? [];

    /// <summary>T-0829f2: Knopf „Zusammenführen“. Stimmen alle Angaben überein, geschieht es sofort; sonst zeigt die rechte Spalte jeden Unterschied, und die Person wählt.</summary>
    public void CiteMergeStart(ProgramDocument d, string id)
    {
        if (NurPersonSperre(CiteKey, "Doppelte zusammenführen")) return;
        var same = CiGleiche(d, id); if (same.Count == 0 || CiteKit.Differences(same).Count == 0) { CiteMerge(d, id); return; }
        var v = CiS(d); v.Sel = id; v.Eins = (id, []); _ciFokus = "cite-merge-do"; DokMeldung(CiteKey, d, "Die Einträge unterscheiden sich. Wähle rechts, welche Angaben gelten.");
    }

    /// <summary>Doppelte Einträge der Quelle zu einem zusammenführen. Zitate, angefangene Zitate, Notizen, Anhänge, Schlagwörter und Sammlungen kommen zusammen;
    /// was von den Angaben nicht übernommen wird, steht danach in den Notizen. Ein Schritt im Rückgängig-Verlauf.</summary>
    /// <param name="wahl">Je Angabe der gewählte Wert; fehlt einer, gilt der vorgeschlagene (vollständigster Eintrag, KI zuletzt).</param>
    public int CiteMerge(ProgramDocument d, string id, IReadOnlyDictionary<string, string>? wahl = null)
    {
        if (NurPersonSperre(CiteKey, "Doppelte zusammenführen")) return 0; EingabeMussPassen(CiteKey, d);
        var all = CiteSources(d); var same = CiGleiche(d, id); if (same.Count == 0) throw new InvalidOperationException("Zu dieser Quelle gibt es keine doppelte.");
        var ids = same.Select(s => s.Id).ToHashSet(); var eins = CiteKit.Merge(same, wahl); var at = all.FindIndex(s => ids.Contains(s.Id));
        var rest = all.Where(s => !ids.Contains(s.Id)).ToList(); rest.Insert(Math.Min(at, rest.Count), eins);
        var quotes = CiteQuotes(d).Select(q => ids.Contains(q.SourceId) ? q with { SourceId = eins.Id } : q).ToList();
        d.Edit("Doppelte zusammengeführt", x =>
        {
            x["sources"] = CiJsonList(rest); x["quotes"] = CiJsonList(quotes);
            if (x["drafts"] is not JsonObject dr) return;
            foreach (var w in ids.Where(w => w != eins.Id))
            {
                var o = dr[w]?.DeepClone() as JsonObject; dr.Remove(w); if (o is null || o.All(p => Js(p.Value).Trim().Length == 0)) continue;
                if (dr[eins.Id] is not JsonObject da) { dr[eins.Id] = o; continue; }
                foreach (var (feld, trenner) in new[] { ("text", "\n"), ("page", "; "), ("note", " · ") }) // auch Seite und Notiz des zweiten Entwurfs bleiben
                {
                    var mehr = Js(o[feld]).Trim(); var schon = Js(da[feld]).Trim(); if (mehr.Length > 0 && mehr != schon) da[feld] = schon.Length > 0 ? schon + trenner + mehr : mehr;
                }
            }
        });
        var v = CiS(d); v.Eins = null; v.Sel = eins.Id; if (v.Filter == "doppelt" && CiteKit.Duplicates(rest).Count == 0) v.Filter = "alle";
        DokMeldung(CiteKey, d, $"✓ {same.Count} Einträge zu einem zusammengeführt." + (CiteKit.Differences(same).Count > 0 ? " Was du nicht übernommen hast, steht in den Notizen." : ""));
        return same.Count;
    }

    /// <summary>Die Person hat Angaben der KI geprüft.</summary>
    public void CiteKiChecked(ProgramDocument d, string id)
    {
        if (NurPersonSperre(CiteKey, "Angaben als geprüft markieren")) return;
        var all = CiteSources(d); var i = all.FindIndex(s => s.Id == id); if (i < 0) return;
        all[i] = all[i] with { Origin = CiteKit.Checked(all[i].Origin, DateTime.Today) }; CiSave(d, all, "Angaben geprüft");
        if (CiS(d) is { Filter: "ki" } v && all.All(s => !CiteKit.FromKi(s))) v.Filter = "alle";
    }

    // ---------------- Ordnen ----------------

    public void CiteTag(ProgramDocument d, string id, string tag, bool an) => CiListe(d, id, "tags", s => s.Tags, tag, an);
    public void CiteInCollection(ProgramDocument d, string id, string sammlung, bool an) => CiListe(d, id, "collections", s => s.Collections, sammlung, an);
    static void CiListe(ProgramDocument d, string id, string key, Func<CiteKit.Source, string> feld, string eintrag, bool an)
    {
        if (CiteSources(d).FirstOrDefault(s => s.Id == id) is not { } q) throw new InvalidOperationException("Wähle zuerst eine Quelle.");
        if (an) CiPasst(eintrag.Trim(), CiMaxName, key == "tags" ? "Schlagwort" : "Sammlung");
        var l = CiteKit.Lines(feld(q)).Where(x => !x.Equals(eintrag.Trim(), StringComparison.CurrentCultureIgnoreCase)); CiSetze(d, id, key, CiteKit.OneEach(an ? l.Append(eintrag) : l), 0);
    }

    public string CiteCollectionAdd(ProgramDocument d, string name)
    {
        var n = CiPasst(CiteKit.OneEach([name]), CiMaxName, "Sammlung"); if (n.Length == 0) throw new ArgumentException("Gib der Sammlung einen Namen.");
        if (CiSammlungen(d, CiteSources(d)).FirstOrDefault(x => x.Equals(n, StringComparison.CurrentCultureIgnoreCase)) is { } da) { CiS(d).Filter = "s:" + da; return da; }
        d.Edit("Sammlung angelegt", x => { if (x["collections"] is not JsonArray a) x["collections"] = a = []; a.Add(n); }); CiS(d).Filter = "s:" + n; return n;
    }

    /// <summary>Sammlung umbenennen oder (neuer Name null) auflösen. Die Quellen bleiben.</summary>
    public void CiteCollectionRename(ProgramDocument d, string alt, string? neu)
    {
        var n = neu is null ? "" : CiPasst(CiteKit.OneEach([neu]), CiMaxName, "Sammlung"); if (neu is not null && n.Length == 0) throw new ArgumentException("Gib der Sammlung einen Namen."); if (n == alt) return;
        string Um(string l) => CiteKit.OneEach(CiteKit.Lines(l).Select(x => x.Equals(alt, StringComparison.CurrentCultureIgnoreCase) ? n : x));
        var all = CiteSources(d).Select(s => CiteKit.Has(s.Collections, alt) ? s with { Collections = Um(s.Collections) } : s).ToList();
        d.Edit(n.Length == 0 ? "Sammlung aufgelöst" : "Sammlung umbenannt", x => { x["sources"] = CiJsonList(all); x["collections"] = new JsonArray([.. CiteKit.Lines(Um(string.Join('\n', (x["collections"] as JsonArray ?? []).Select(Js)))).Select(y => (JsonNode)y)]); });
        CiS(d).Filter = n.Length == 0 ? "alle" : "s:" + n;
    }

    // ---------------- Anhänge ----------------

    static readonly string[] CiAnhangArten = [".pdf", ".docx", ".odt", ".rtf", ".txt", ".md", ".xlsx", ".ods", ".csv", ".pptx", ".odp", ".png", ".jpg", ".jpeg"];

    /// <summary>Datei an eine Quelle hängen. Trendo merkt sich nur den Ort, die Datei bleibt, wo sie ist.</summary>
    public void CiteAttach(ProgramDocument d, string id, string file)
    {
        if (NurPersonSperre(CiteKey, "Datei anhängen")) return;
        if (!CiAnhangArten.Contains(Path.GetExtension(file).ToLowerInvariant())) throw new InvalidOperationException("Anhängen lassen sich PDF, Text, Tabellen, Präsentationen und Bilder.");
        if (CiAnhangProblem(file) is { } p) throw new InvalidOperationException($"„{Path.GetFileName(file)}“: {p}. Wähle eine Datei auf diesem Rechner.");
        var q = CiteSources(d).FirstOrDefault(s => s.Id == id) ?? throw new InvalidOperationException("Diese Quelle gibt es nicht mehr.");
        if (CiteKit.Lines(q.Files).Contains(file, StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Diese Datei hängt schon an der Quelle.");
        CiSetze(d, id, "files", string.Join('\n', CiteKit.Lines(q.Files).Append(file)), 0);
    }

    public void CiteDetach(ProgramDocument d, string id, string file)
    {
        if (NurPersonSperre(CiteKey, "Anhang entfernen")) return;
        if (CiteSources(d).FirstOrDefault(s => s.Id == id) is { } q) CiSetze(d, id, "files", string.Join('\n', CiteKit.Lines(q.Files).Where(f => !f.Equals(file, StringComparison.OrdinalIgnoreCase))), 0);
    }

    /// <summary>null = lässt sich öffnen, sonst warum nicht. Der Pfad steht in einer Datei, die jemand anders geschrieben haben kann – deshalb vor jedem Zugriff geprüft.</summary>
    static string? CiAnhangProblem(string file) =>
        !KreativSafe.LocalPath(file) ? "liegt nicht auf diesem Rechner und wird nicht geöffnet" : !CiAnhangArten.Contains(Path.GetExtension(file).ToLowerInvariant()) ? "diese Art Datei wird nicht geöffnet"
        : Dokumentdatei.Grund(file, CiAnhangArten, out _) is not null ? "liegt hinter einer Verknüpfung oder an keinem sicheren Ort und wird nicht geöffnet" // prüft jeden Teil des Pfades, bevor die Datei angefasst wird
        : !KreativSafe.LocalFile(file) ? "nicht gefunden – verschoben oder gelöscht?" : null;

    /// <summary>Anhang zeigen. Nur die Person: Sonst käme eine KI so an den Inhalt beliebiger Dateien dieses Rechners.</summary>
    public void CiteOpenFile(string file)
    {
        if (NurPersonSperre(CiteKey, "Anhang öffnen")) return;
        if (CiAnhangProblem(file) is { } p) throw new InvalidOperationException($"„{Path.GetFileName(file)}“: {p}.");
        if (Path.GetExtension(file).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg") { PhotoOpenForPreview(file); _mediaTab = "fotos"; Show("medien"); } else OpenOfficeDoc(file);
    }

    /// <summary>Adresse der Quelle (sonst ihre DOI) – nur http und https.</summary>
    static Uri CiLink(CiteKit.Source s)
    {
        var u = s.Url.Trim().Length > 0 ? s.Url.Trim() : CiteKit.ValidDoi(s.Doi) ? "https://doi.org/" + CiteKit.NormDoi(s.Doi) : "";
        if (u.Length == 0) throw new InvalidOperationException("Die gewählte Quelle hat keine Adresse.");
        return Uri.TryCreate(u, UriKind.Absolute, out var x) && (x.Scheme == Uri.UriSchemeHttp || x.Scheme == Uri.UriSchemeHttps) ? x : throw new InvalidOperationException("Trendo öffnet nur Adressen, die mit http:// oder https:// beginnen.");
    }
    /// <summary>Adresse im Lesemodus von „Sicher recherchieren“ zeigen.</summary>
    void CiLesen(ProgramDocument d)
    {
        if (NurPersonSperre(CiteKey, "Adresse öffnen")) return; // Netz nur auf Klick der Person: Die Adresse kann von der KI stammen
        var u = CiLink(CiGewaehlt(d)); _ = CiLesenAsync(u.ToString());
    }
    async Task CiLesenAsync(string u) { Show("recherche"); await ReadUrlAsync(u); if (CurrentView == "recherche") Show("recherche"); }

    // ---------------- Einlesen ----------------

    /// <summary>Angaben, die Trendo selbst geholt hat und die deshalb keine KI-Kennzeichnung brauchen. Gilt nur bis zum nächsten KI-Schritt (<c>KiStepGuarded</c> leert sie davor)
    /// und bei vorhandenen Quellen nur für den genauen Übergang – sonst ließe sich damit ein alter Importstand über die Berichtigung der Person schreiben.</summary>
    readonly HashSet<string> _ciEigene = [];

    int CiEinlesen(ProgramDocument d, string file, List<CiteKit.Source> got, List<string> warn, string art)
    {
        var all = CiteSources(d); var von = $"Datei „{Path.GetFileName(file)}“ · eingelesen am {DateTime.Now:dd.MM.yyyy}";
        // neue Kennungen, damit nichts überschrieben wird; steht in der Datei schon eine Herkunft, bleibt sie sichtbar – als Angabe dieser Datei
        var neu = got.Select(s => s with { Id = NewId("q"), Origin = s.Origin.Length > 0 ? $"{von} + {s.Origin}" : von }).ToList();
        if (neu.Count == 0) { DokMeldung(CiteKey, d, "In dieser Datei steht keine lesbare Quelle." + (warn.Count > 0 ? " " + warn[0] : "")); return 0; }
        all.AddRange(neu); CiSave(d, all, art + " eingelesen"); foreach (var s in neu) _ciEigene.Add(CiteKit.OwnKey(s));
        var v = CiS(d); CiZeige(v, neu[0].Id); v.Filter = "alle"; var dups = CiteKit.Duplicates(all).Count;
        DokMeldung(CiteKey, d, $"{(neu.Count == 1 ? "1 Quelle" : neu.Count + " Quellen")} aus {art} eingelesen" + (warn.Count > 0 ? $", {(warn.Count == 1 ? "1 Hinweis" : warn.Count + " Hinweise")} ({warn[0]})" : "") + (dups > 0 ? $". ⚠ {dups}× doppelt – links unter „Doppelt“." : "."));
        return neu.Count;
    }

    public int CiteImportBib(ProgramDocument d, string file) { if (NurPersonSperre(CiteKey, "Datei einlesen")) return 0; var (got, warn) = CiteKit.ParseBibTex(CiteKit.ReadText(file)); return CiEinlesen(d, file, got, warn, "BibTeX"); }
    /// <summary>Liest RIS (Zotero, Citavi, EndNote) aus einer Datei auf diesem Rechner und hängt die Quellen an.</summary>
    public int CiteImportRis(ProgramDocument d, string file) { if (NurPersonSperre(CiteKey, "Datei einlesen")) return 0; var (got, warn) = CiteKit.ParseRis(CiteKit.ReadText(file)); return CiEinlesen(d, file, got, warn, "RIS"); }

    /// <summary>BibTeX oder RIS – nach Endung, sonst am Inhalt erkannt.</summary>
    public int CiteImportFile(ProgramDocument d, string file) => NurPersonSperre(CiteKey, "Datei einlesen") ? 0 : Path.GetExtension(file).ToLowerInvariant() switch
    {
        ".ris" => CiteImportRis(d, file), ".bib" or ".bibtex" => CiteImportBib(d, file),
        _ => CiIstRis(file, CiteKit.ReadText(file)) ? CiteImportRis(d, file) : CiteImportBib(d, file),
    };
    static bool CiIstRis(string file, string text) => Path.GetExtension(file).ToLowerInvariant() switch { ".ris" => true, ".bib" or ".bibtex" => false, _ => System.Text.RegularExpressions.Regex.IsMatch(text[..Math.Min(text.Length, 4096)], @"(?m)^TY  ?- ") };

    /// <summary>T-0829f2: Datei im Hintergrund lesen (höchstens 30 Sekunden) – eine riesige oder präparierte Datei hält Trendo nicht an. Gehört zu seinem Dokument: wird es geschlossen, endet das Lesen.</summary>
    public async Task<int> CiteImportFileAsync(ProgramDocument d, string file)
    {
        if (NurPersonSperre(CiteKey, "Datei einlesen")) return 0;
        var v = CiS(d); if (v.Einlesen is not null) { DokMeldung(CiteKey, d, "Es wird schon eine Datei eingelesen."); SeiteNeu(CiteKey); return 0; }
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)); v.Einlesen = cts; DokMeldung(CiteKey, d, $"„{Path.GetFileName(file)}“ wird eingelesen …"); SeiteNeu(CiteKey);
        void Sagen(string text) { if (CurrentView == CiteKey && ProgramActive(CiteKey) == d) DokMeldung(CiteKey, d, text); else Toast($"„{d.Title}“: {text}"); SeiteNeu(CiteKey); }
        try
        {
            var (got, warn, art) = await Task.Run(() =>
            {
                var text = CiteKit.ReadText(file); var ris = CiIstRis(file, text); var (l, w) = ris ? CiteKit.ParseRis(text, cts.Token) : CiteKit.ParseBibTex(text, cts.Token); return (l, w, ris ? "RIS" : "BibTeX");
            });
            v.Einlesen = null; if (_ddZu || !DokOffen(CiteKey, d)) return 0;
            var vorn = CurrentView == CiteKey && ProgramActive(CiteKey) == d; if (vorn) EingabenFuersSichern();
            var n = CiEinlesen(d, file, got, warn, art); if (!vorn) Sagen($"{(n == 1 ? "1 Quelle" : n + " Quellen")} eingelesen."); else SeiteNeu(CiteKey); return n;
        }
        catch (Exception e) when (OffeneEingaben.AlsMeldung(e) || e is OperationCanceledException)
        {
            v.Einlesen = null; if (!_ddZu && DokOffen(CiteKey, d)) Sagen(e is OperationCanceledException ? "Die Datei war nach 30 Sekunden noch nicht gelesen und wurde nicht übernommen. Ist sie beschädigt?" : FriendlyError.Say(e)); return 0;
        }
        finally { v.Einlesen = null; }
    }

    async Task CiPickImport(ProgramDocument d)
    {
        if (NurPersonSperre(CiteKey, "Datei einlesen")) return;
        if (await PickMediaFile("cite-bib", "BibTeX- oder RIS-Datei", ["*.bib", "*.bibtex", "*.ris", "*.txt"]) is { } f && DokOffen(CiteKey, d)) await CiteImportFileAsync(d, f);
    }
    async Task CiPickAnhang(ProgramDocument d, string id)
    {
        if (NurPersonSperre(CiteKey, "Datei anhängen")) return;
        if (await PickMediaFile("cite-anhang", "Datei zur Quelle", [.. CiAnhangArten.Select(e => "*" + e)]) is { } f && DokOffen(CiteKey, d)) ProgramRun(CiteKey, () => CiteAttach(d, id, f));
    }

    static string CiWriteText(string file, string text) { File.WriteAllText(file, text, new UTF8Encoding(false)); return file; }

    /// <summary>Gelesene Seiten und Markierungen aus dem Recherche-Studio (SYS-08) übernehmen: Webseiten mit Abrufdatum, Markierungen als Zitate.</summary>
    public int CiteFromResearch(ProgramDocument d)
    {
        var all = CiteSources(d); var quotes = CiteQuotes(d); var added = new List<CiteKit.Source>();
        var known = all.Select(s => CiteKit.NormUrl(s.Url)).Where(u => u.Length > 0).ToHashSet();
        foreach (var r in Desk.SessionSources().GroupBy(s => s.Url).Select(g => g.First()))
        {
            if (!known.Add(CiteKit.NormUrl(r.Url))) continue;
            var host = Uri.TryCreate(r.Url, UriKind.Absolute, out var u) ? (u.Host.StartsWith("www.", StringComparison.Ordinal) ? u.Host[4..] : u.Host) : "";
            var s = new CiteKit.Source { Id = NewId("q"), Kind = "webseite", Title = r.Title, Url = r.Url, Journal = host, Accessed = r.At.LocalDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), Origin = $"Sicher recherchieren · gelesen am {r.At.LocalDateTime:dd.MM.yyyy}" };
            all.Add(s); added.Add(s); _ciEigene.Add(CiteKit.OwnKey(s));
            foreach (var h in Desk.Highlights(r.Url)) { var q = new CiteKit.Quote(NewId("z"), s.Id, h.Text, "", h.Note); quotes.Add(q); _ciEigene.Add(CiteKit.OwnKey(q)); }
        }
        if (added.Count > 0) { CiSave(d, all, "Aus der Recherche", quotes); CiZeige(CiS(d), added[0].Id); CiS(d).Filter = "alle"; }
        DokMeldung(CiteKey, d, added.Count == 0 ? "Im Recherche-Studio wurden in dieser Sitzung keine neuen Seiten gelesen." : $"{(added.Count == 1 ? "1 Seite" : added.Count + " Seiten")} aus der Recherche übernommen. Autorin und Jahr bitte ergänzen.");
        return added.Count;
    }

    // ---------------- DOI ----------------

    /// <summary>Tests: ersetzt den Abruf bei Crossref. Standard ist der echte Lese-Weg.</summary>
    public Func<Uri, Task<(string Type, byte[] Bytes, Uri Final)>>? CiteFetchOverride { get; set; }

    /// <summary>Holt die Angaben zu einer DOI bei Crossref und legt die Quelle an – oder ergänzt die vorhandene Quelle mit derselben DOI.
    /// Ein Schritt im Rückgängig-Verlauf; die Herkunft (Adresse, Zeit, SHA-256) steht danach an der Quelle. Der Abruf gehört zu seinem Dokument: wird es geschlossen, endet er.</summary>
    public async Task<CiteKit.Source?> CiteFromDoiAsync(ProgramDocument d, string doi)
    {
        if (NurPersonSperre(CiteKey, "Angaben zur DOI abrufen")) return null;
        var v = CiS(d); doi = (doi ?? "").Trim();
        void Sagen(string text) { if (CurrentView == CiteKey && ProgramActive(CiteKey) == d) DokMeldung(CiteKey, d, text); else Toast($"„{d.Title}“: {text}"); SeiteNeu(CiteKey); }
        if (v.Abruf is not null) { Sagen("Es wird schon eine DOI abgerufen."); return null; }
        using var cts = new CancellationTokenSource(); v.Doi = doi; v.Abruf = cts;
        try
        {
            if (_core.Offline) throw new InvalidOperationException("Offline-Modus: Trendo geht nicht ins Internet. Die Angaben bitte von Hand eintragen.");
            var url = CiteKit.CrossrefUrl(doi); SeiteNeu(CiteKey);
            var (_, bytes, final) = await (CiteFetchOverride is { } o ? o(url) : ReadOnlyWeb.GetAsync(url, cts.Token)).WaitAsync(cts.Token);
            if (_ddZu || !DokOffen(CiteKey, d)) return null;
            if (CurrentView == CiteKey) EingabenFuersSichern();
            var all = CiteSources(d); var same = all.FindIndex(s => s.Doi.Length > 0 && CiteKit.NormDoi(s.Doi) == CiteKit.NormDoi(doi));
            var alt = same >= 0 ? all[same] : null; var got = CiteKit.FromCrossref(bytes, final, DateTimeOffset.Now, alt?.Id ?? NewId("q"));
            if (same >= 0) all[same] = got = CiErgaenzt(got, all[same]); else all.Add(got);
            CiSave(d, all, "Quelle aus DOI"); _ciEigene.Add(alt is null ? CiteKit.OwnKey(got) : CiteKit.OwnKey(alt, got));
            CiZeige(v, got.Id); if (v.Filter.StartsWith("s:", StringComparison.Ordinal) && !CiteKit.Has(got.Collections, v.Filter[2..])) v.Filter = "alle"; v.Tab = "angaben"; v.Doi = "";
            _core.Audit.Append(Principal.LocalOwner.Name, "cite.doi", CiteKit.NormDoi(got.Doi));
            v.Abruf = null; Sagen($"✓ Angaben aus Crossref übernommen: {CiteKit.Kinds.First(k => k.Id == got.Kind).Label} „{KreativSafe.Cut(got.Title, 60)}“. Herkunft steht an der Quelle.");
            return got;
        }
        catch (Exception ex)
        {
            v.Abruf = null; if (_ddZu || !DokOffen(CiteKey, d)) return null;
            Sagen(ex is OperationCanceledException && cts.IsCancellationRequested ? "Abruf abgebrochen. Es wurde nichts geändert."
                : ex is HttpRequestException { StatusCode: System.Net.HttpStatusCode.NotFound } ? "Crossref kennt diese DOI nicht. Bitte prüfen."
                : ex is ArgumentException or InvalidDataException or InvalidOperationException ? ex.Message
                : ex is OperationCanceledException or TimeoutException ? "Crossref hat nicht rechtzeitig geantwortet. Versuch es später noch einmal." : "Abruf hat nicht geklappt: " + FriendlyError.Say(ex));
            return null;
        }
        finally { v.Abruf = null; }
    }

    /// <summary>Angaben von Crossref in eine vorhandene Quelle: Eigenes bleibt, wo Crossref nichts sagt – ungeprüfte KI-Angaben nicht.</summary>
    static CiteKit.Source CiErgaenzt(CiteKit.Source got, CiteKit.Source old)
    {
        got = got with { Notes = old.Notes, Tags = old.Tags, Collections = old.Collections, Files = old.Files }; if (CiteKit.FromKi(old)) return got;
        static string F(string neu, string alt) => neu.Trim().Length > 0 ? neu : alt;
        return got with
        {
            Authors = F(got.Authors, old.Authors), Editors = F(got.Editors, old.Editors), Year = F(got.Year, old.Year), Publisher = F(got.Publisher, old.Publisher), Place = F(got.Place, old.Place), Edition = F(got.Edition, old.Edition),
            Journal = F(got.Journal, old.Journal), Volume = F(got.Volume, old.Volume), Issue = F(got.Issue, old.Issue), Pages = F(got.Pages, old.Pages), Url = F(old.Url, got.Url), Isbn = F(got.Isbn, old.Isbn), Accessed = old.Accessed,
        };
    }

    // ---------------- KI ----------------

    void CiClaude(ProgramDocument d)
    {
        if (NurPersonSperre(CiteKey, "Mit Claude prüfen")) return;
        var v = CiS(d); var s = CiteSources(d).FirstOrDefault(x => x.Id == v.Sel); var claim = d.Text("claim").Trim();
        if (s is null) { DokMeldung(CiteKey, d, "Wähle zuerst eine Quelle."); Show(CiteKey); return; }
        if (claim.Length == 0) { v.Tab = "zitate"; _ciFokus = "cite-p-claim"; DokMeldung(CiteKey, d, "Schreib rechts unter „Aussage prüfen“, was die Quelle belegen soll."); Show(CiteKey); return; }
        var qs = CiteQuotes(d).Where(q => q.SourceId == s.Id).Select(q => $"- „{q.Text}“" + (q.Page.Length > 0 ? $" (S. {q.Page})" : "")).ToList();
        var text = $"Belegt diese Quelle die Aussage? Antworte mit „belegt“, „teilweise belegt“ oder „nicht belegt“ und begründe kurz. Erfinde nichts: Wenn du die Quelle nicht kennst oder nicht lesen kannst, sag das.\n\nAussage: {claim}\nQuelle: {CiteKit.Plain(CiteKit.Format(s, CiStyle(d)))}" + (qs.Count > 0 ? "\nZitate daraus:\n" + string.Join("\n", qs) : "");
        // T-0829f2: nie still einen Teil weglassen – Claude würde sonst „nicht belegt“ sagen, obwohl die Stelle gar nicht dabei war
        if (text.Length > 60_000) throw new InvalidOperationException($"Aussage und Zitate sind zusammen zu lang für eine Prüfung ({text.Length.ToString("N0", De)} Zeichen, höchstens 60.000). Es wurde nichts verschickt.");
        _ = KrClaude(CiteKey, "STUDIO-CITE-01", text);
    }

    /// <summary>Jede Änderung durch eine KI. Angefangene Zitate (drafts) sind ganz gesperrt (<see cref="ProgramSpec.KiLocked"/>): Beim Übernehmen würden sie sonst zu Angaben der Person.</summary>
    string? CiKiCheck(JsonObject vorher, JsonObject nachher) => CiRohProblem(vorher, nachher) ?? CiteKit.KiSammlungen(CiTexte(vorher["collections"]) ?? [], CiTexte(nachher["collections"])) ?? CiteKit.KiProblem(CiSourcesOf(vorher), CiQuotesOf(vorher), CiSourcesOf(nachher), CiQuotesOf(nachher), _ciEigene);

    static List<string>? CiTexte(JsonNode? n) => n is JsonArray a && a.All(x => x is JsonValue v && v.TryGetValue<string>(out _)) ? [.. a.Select(Js)] : null;

    static readonly HashSet<string> CiQuelleKeys = [.. CiJson(new() { Origin = "x", Editors = "x", Notes = "x", Tags = "x", Collections = "x", Files = "x", Isbn = "x" }).Select(p => p.Key)], CiZitatKeys = ["id", "source", "text", "page", "note"];

    /// <summary>T-0829f2: Was Trendo beim Lesen übergeht (anders geschriebene Schlüssel wie „Origin“, Listen statt Text), könnte an der Prüfung vorbei ins Dokument. Neue oder geänderte Einträge müssen deshalb genau die bekannte Form haben.</summary>
    static string? CiRohProblem(JsonObject vorher, JsonObject nachher)
    {
        const string nein = "Angaben zu Quellen und Zitaten müssen Text sein und die bekannten Feldnamen tragen. Nichts wurde übernommen."; string[] eigene = ["sources", "quotes"];
        if (nachher.Any(p => !eigene.Contains(p.Key) && eigene.Contains(p.Key.ToLowerInvariant()) && !vorher.ContainsKey(p.Key))) return nein;
        foreach (var (key, erlaubt) in new[] { ("sources", CiQuelleKeys), ("quotes", CiZitatKeys) })
        {
            if (nachher[key] is not JsonArray neu) { if (nachher[key] is null && vorher[key] is null or JsonArray { Count: 0 }) continue; return nein; }
            var da = (vorher[key] as JsonArray ?? []).Select(x => x?.ToJsonString() ?? "").ToHashSet(StringComparer.Ordinal);
            foreach (var x in neu) if (!da.Contains(x?.ToJsonString() ?? "") && (x is not JsonObject o || Js(o["id"]).Length == 0 || o.Any(p => !erlaubt.Contains(p.Key) || p.Value is not JsonValue w || !w.TryGetValue<string>(out _)))) return nein;
        }
        return null;
    }

    /// <summary>T-0829f2: Datei aus einer fremden Quelle richten, bevor etwas damit geschieht: doppelte und fehlende Kennungen neu vergeben, Zahlen und Listen in Text wandeln. Zitate bleiben bei der ersten Quelle mit ihrer Kennung.
    /// Was geschah, steht sichtbar über der Liste.</summary>
    static void CiRichten(ProgramDocument d)
    {
        var kennungen = 0; var werte = 0;
        static bool Krumm(JsonNode? x) => x is JsonArray || x is JsonValue v && !v.TryGetValue<string>(out _);
        static string Wort(JsonNode? x) => x is JsonArray a ? string.Join('\n', a.Select(Wort)) : x is JsonValue v && v.TryGetValue<string>(out var s) ? s : x?.ToJsonString() ?? "";
        static IEnumerable<JsonObject> L(JsonObject x, string k) => (x[k] as JsonArray)?.OfType<JsonObject>() ?? [];
        bool Noetig(string k, HashSet<string> keys) { var da = new HashSet<string>(StringComparer.Ordinal); return L(d.Data, k).Any(o => Js(o["id"]).Length == 0 || !da.Add(Js(o["id"])) || o.Any(p => keys.Contains(p.Key) && Krumm(p.Value))); }
        if (!Noetig("sources", CiQuelleKeys) && !Noetig("quotes", CiZitatKeys)) return;
        d.Track(x =>
        {
            foreach (var (k, keys, p) in new[] { ("sources", CiQuelleKeys, "q"), ("quotes", CiZitatKeys, "z") })
            {
                var da = new HashSet<string>(StringComparer.Ordinal);
                foreach (var o in L(x, k).ToList())
                {
                    foreach (var f in o.Where(y => keys.Contains(y.Key) && Krumm(y.Value)).Select(y => y.Key).ToList()) { o[f] = Wort(o[f]); werte++; }
                    if (Js(o["id"]) is { Length: > 0 } id && da.Add(id)) continue; o["id"] = NewId(p); da.Add(Js(o["id"])); kennungen++;
                }
            }
        });
        CiS(d).Gerichtet = string.Join(" ", new[]
        {
            kennungen == 0 ? "" : $"In dieser Datei {(kennungen == 1 ? "hatte 1 Eintrag keine eigene Kennung" : $"hatten {kennungen} Einträge keine eigene Kennung")}. Trendo hat neue vergeben. Prüf, ob die Zitate bei der richtigen Quelle stehen.",
            werte == 0 ? "" : $"{(werte == 1 ? "1 Angabe war" : werte + " Angaben waren")} in einer fremden Form gespeichert und {(werte == 1 ? "ist" : "sind")} jetzt lesbar.",
        }.Where(t => t.Length > 0));
    }
}
