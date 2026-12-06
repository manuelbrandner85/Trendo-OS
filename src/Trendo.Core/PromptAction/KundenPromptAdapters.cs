using System.Globalization;
using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Business.Produktfoto;
using Trendo.Core.Business.Social;
using Trendo.Core.Business.Termine;

namespace Trendo.Core.PromptAction;

/// <summary>T-0820c STUDIO-SOCIAL-01 „Social Media planen“ (Auftrag außerhalb des Studios): Zeilen „Datum | Uhrzeit | Kanäle | Titel | Text“ prüfen
/// (Zeichengrenzen je Kanal) und als Redaktionsplan (CSV) ablegen. Veröffentlicht wird nichts.</summary>
public sealed class SocialPlanAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-SOCIAL-01";
    public string ActionId => "social.redaktionsplan";
    public string Label => "Redaktionsplan als CSV";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820c_Social.Adapter";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["beitraege"];
    public IReadOnlyList<string> OutputKinds => ["csv"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var f = FieldKit.Read(prompt, known);
        if (!f.ContainsKey("beitraege") && prompt.Contains('|')) f["beitraege"] = string.Join("\n", prompt.Split('\n').Where(l => l.Contains('|')));
        return new(ActionId, f);
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "beitraege") ? [] : [new("beitraege", "beitraege", "Welche Beiträge? Eine Zeile je Beitrag, z. B. „12.12.2026 | 09:00 | instagram, linkedin | Neue Karte | Text …“.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "beitraege") && Lesen(FieldKit.Text(parameters, "beitraege")).Daten.Beitraege.Count == 0 ? [new("beitraege", "Keine Zeile ist lesbar.", true)] : [];

    public static (SocialDaten Daten, List<string> Fehler) Lesen(string text)
    {
        var csv = new StringBuilder("Datum;Uhrzeit;Kanäle;Titel;Text\n");
        foreach (var l in (text ?? "").Split('\n').Where(l => l.Contains('|')))
            csv.Append(string.Join(";", l.Split('|').Select(x => BizJson.Csv(x.Trim())))).Append('\n');
        var s = new SocialDaten();
        var (_, skip) = SocialPlan.CsvImport(s, csv.ToString());
        return (s, skip);
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var (s, skip) = Lesen(FieldKit.Text(call.Parameters, "beitraege"));
        var befunde = s.Beitraege.SelectMany(b => SocialPlan.Pruefen(b).Where(f => f.Fehler).Select(f => $"„{(b.Titel.Length > 0 ? b.Titel : b.Text[..Math.Min(20, b.Text.Length)])}“: {f.Text}")).ToList();
        var qa = new QaResult(ActionId, s.Beitraege.Count > 0 && befunde.Count == 0, $"{s.Beitraege.Count} Beiträge, {befunde.Count} über einer Grenze, {skip.Count} unlesbare Zeilen.", null, $"{s.Beitraege.Count} Beiträge", "SocialPlan.Pruefen");
        var notes = skip.Take(5).Concat(befunde.Take(5)).Append("Trendo veröffentlicht nichts – den Plan öffnest du in „Social Media planen“ oder einer Tabelle.").ToList();
        return FieldKit.Save(call, FieldKit.Slot("social", call.Version, "redaktionsplan.csv"), SocialPlan.CsvExport(s), $"{s.Beitraege.Count} Beiträge im Redaktionsplan", qa, notes);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo veröffentlicht nichts in sozialen Netzwerken.");
}

/// <summary>T-0820c STUDIO-PRODUCTPHOTO-01 (Auftrag außerhalb des Studios): Bildvorgaben eines Shops als Prüfliste mit Stand und Quelle.
/// Freistellen, Zuschnitt und Export der Fotos gibt es nur im Studio (dort mit Prüfung des fertigen Bildes).</summary>
public sealed class ProduktfotoVorgabenAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-PRODUCTPHOTO-01";
    public string ActionId => "produktfoto.vorgaben";
    public string Label => "Bildvorgaben eines Shops";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820c_Produktfoto.Adapter";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["shop"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var f = FieldKit.Read(prompt, known);
        if (!f.ContainsKey("shop") && Produktfoto.Vorgaben.FirstOrDefault(v => v.Id != "eigen" && prompt.Contains(v.Id, StringComparison.OrdinalIgnoreCase)) is { } v) f["shop"] = v.Id;
        return new(ActionId, f);
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "shop") ? [] : [new("shop", "shop", "Für welchen Shop? amazon, ebay, etsy oder shopify.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "shop") && Finde(FieldKit.Text(parameters, "shop")) is null ? [new("shop", "Diesen Shop kennt das Studio nicht (amazon, ebay, etsy, shopify).", true)] : [];
    static ShopVorgabe? Finde(string s) => Produktfoto.Vorgaben.FirstOrDefault(v => v.Id != "eigen" && (v.Id.Equals(s.Trim(), StringComparison.OrdinalIgnoreCase) || v.Name.Contains(s.Trim(), StringComparison.OrdinalIgnoreCase)));

    public AdapterOutcome Produce(AdapterCall call)
    {
        var v = Finde(FieldKit.Text(call.Parameters, "shop"))!;
        var md = new StringBuilder($"# Bildvorgaben: {v.Name}\n\nStand {v.Stand}. Quelle: {v.Quelle}.\n\n");
        md.Append($"- Größe im Studio: {v.Breite} × {v.Hoehe} px, Format {v.Format.ToUpperInvariant()}\n");
        if (v.MinKante > 0) md.Append($"- Mindestens {v.MinKante} px an der kürzeren Seite\n");
        if (v.MaxKante > 0) md.Append($"- Höchstens {v.MaxKante} px an der längeren Seite\n");
        if (v.MaxBytes > 0) md.Append($"- Datei höchstens {(v.MaxBytes / 1_000_000.0).ToString("0.#", CultureInfo.GetCultureInfo("de-DE"))} MB\n");
        md.Append($"- Hintergrund: {(v.WeissPflicht ? "reinweiß (Pflicht)" : "weiß empfohlen")}; Motiv füllt etwa {v.Fuellung * 100:0} %\n\n{v.Hinweis}\n\n");
        md.Append("Freistellen, Zuschnitt und Prüfung des fertigen Bildes: Studio „Produktfotos für Shops“.\n");
        var qa = new QaResult(ActionId, true, $"Vorgaben {v.Name}, Stand {v.Stand}.", null, v.Name, "Produktfoto.Vorgaben");
        return FieldKit.Save(call, FieldKit.Slot("produktfoto", call.Version, "vorgaben-" + v.Id + ".md"), md.ToString(), $"Bildvorgaben {v.Name}", qa, ["Werte mit Stand und Quelle – vor dem Hochladen beim Shop gegenprüfen."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo lädt nichts in einen Shop hoch.");
}

/// <summary>T-0820c STUDIO-BOOKING-01 (Auftrag außerhalb des Studios): eine Buchungsseite (HTML) aus Termintyp, Dauer und Wochenzeiten – freie Zeiten der
/// nächsten drei Wochen ohne den eigenen Kalender (den rechnet nur das Studio ein). Veröffentlicht wird nichts.</summary>
public sealed class TerminSeiteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-BOOKING-01";
    public string ActionId => "termin.seite";
    public string Label => "Buchungsseite (HTML)";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820c_Termine.Adapter";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["termin", "dauer", "zeiten"];
    public IReadOnlyList<string> OutputKinds => ["html"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "termin")) q.Add(new("termin", "termin", "Wie heißt der Termin, z. B. „Beratung“?", true));
        if (!FieldKit.Has(parameters, "dauer")) q.Add(new("dauer", "dauer", "Wie lange dauert er (Minuten)?", true));
        if (!FieldKit.Has(parameters, "zeiten")) q.Add(new("zeiten", "zeiten", "Wann bist du buchbar? Z. B. „Mo-Fr 09:00-12:00, 13:00-17:00“.", true));
        return q;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "dauer") && (!int.TryParse(FieldKit.Text(parameters, "dauer").Split(' ')[0], out var d) || d is < 5 or > 600)) r.Add(new("dauer", "Dauer bitte als Minuten zwischen 5 und 600.", true));
        if (FieldKit.Has(parameters, "zeiten")) try { Woche(FieldKit.Text(parameters, "zeiten")); } catch (FormatException e) { r.Add(new("zeiten", e.Message, true)); }
        return r;
    }

    /// <summary>„Mo-Fr 09:00-12:00, 13:00-17:00; Sa 10:00-13:00“ → sieben Einträge. Ohne Tagesangabe gilt Mo–Fr.</summary>
    public static List<string> Woche(string text)
    {
        var w = Enumerable.Repeat("", 7).ToList(); string[] kurz = ["mo", "di", "mi", "do", "fr", "sa", "so"];
        foreach (var part in text.Split(';').Select(p => p.Trim()).Where(p => p.Length > 0))
        {
            var m = System.Text.RegularExpressions.Regex.Match(part, @"^(mo|di|mi|do|fr|sa|so)\w*\.?(?:\s*(?:-|–|bis)\s*(mo|di|mi|do|fr|sa|so)\w*\.?)?\s+(.+)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var (von, bis, zeiten) = m.Success ? (Array.IndexOf(kurz, m.Groups[1].Value.ToLowerInvariant()), m.Groups[2].Success ? Array.IndexOf(kurz, m.Groups[2].Value.ToLowerInvariant()) : Array.IndexOf(kurz, m.Groups[1].Value.ToLowerInvariant()), m.Groups[3].Value) : (0, 4, part);
            var f = Terminbuchung.FensterText(Terminbuchung.Fenster(zeiten));
            for (var i = von; i <= bis && i < 7; i++) w[i] = f;
        }
        if (w.All(x => x.Length == 0)) throw new FormatException("Keine Zeiten erkannt.");
        return w;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var dauer = int.Parse(FieldKit.Text(call.Parameters, "dauer").Split(' ')[0], CultureInfo.InvariantCulture);
        var s = new BuchungsDaten { Anbieter = FieldKit.Text(call.Parameters, "anbieter"), Email = FieldKit.Text(call.Parameters, "email"), Woche = Woche(FieldKit.Text(call.Parameters, "zeiten")) };
        Terminbuchung.TypAnlegen(s, FieldKit.Text(call.Parameters, "termin"), dauer, 0, Math.Min(15, dauer / 3), FieldKit.Text(call.Parameters, "ort"), FieldKit.Text(call.Parameters, "beschreibung"));
        var now = DateTime.Now;
        var html = BuchungsSeite.Html(s, now);
        var n = BuchungsSeite.DatenAus(html)["typen"]![0]!["zeiten"]!.AsArray().Count;
        var qa = new QaResult(ActionId, n > 0, $"{n} freie Zeiten in den nächsten drei Wochen.", null, $"{n} freie Zeiten", "Terminbuchung.FreieZeiten");
        return FieldKit.Save(call, FieldKit.Slot("termine", call.Version, "buchungsseite.html"), html, $"Buchungsseite mit {n} freien Zeiten", qa,
            ["Ohne deinen Kalender gerechnet – im Studio „Terminbuchung“ werden deine Termine abgezogen.", "Kunden erreichen die Seite erst, wenn du sie selbst veröffentlichst."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo veröffentlicht die Buchungsseite nicht.");
}
