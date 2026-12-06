using Trendo.Core.Business.Gestalten;
using Trendo.Core.Kreativ;

namespace Trendo.Core.PromptAction;

/// <summary>T-0820b STUDIO-PRINT-01: Visitenkarte aus „Titel: …“, „Text: …“, „Kontakt: …“ als SVG (Datenformat mit Beschnitt) – ohne KI, ohne Netz.
/// Das Druck-PDF mit Schnittmarken entsteht im Studio.</summary>
public sealed class DruckSvgAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-PRINT-01";
    public string ActionId => "druck.svg";
    public string Label => "Visitenkarte oder Flyer als SVG";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820b_Druck";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["titel"];
    public IReadOnlyList<string> OutputKinds => ["svg"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "titel") ? [] : [new("titel", "titel", "Was steht groß auf der Karte? Schreib z. B. „Titel: Erika Muster“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "format") && DruckKit.Formate.All(x => x.Id != FieldKit.Text(p, "format").ToLowerInvariant())) f.Add(new("format", "Format: visitenkarte, din-lang, a6, a5 oder a4.", true));
        if (FieldKit.Text(p, "titel").Length > 120) f.Add(new("titel", "Der Titel ist zu lang (höchstens 120 Zeichen).", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        var d = DruckKit.Neu(FieldKit.Has(p, "format") ? FieldKit.Text(p, "format").ToLowerInvariant() : "visitenkarte");
        DruckKit.TextEinsetzen(d, "vorne", FieldKit.Text(p, "titel"), FieldKit.Text(p, "text"), FieldKit.Text(p, "kontakt"));
        var befunde = DruckKit.Pruefen(d).Where(b => b.Seite == "vorne").ToList();
        var fehler = befunde.Where(b => b.Stufe == "Fehler").ToList();
        var (bw, bh) = DruckKit.Endformat(d);
        var qa = new QaResult(ActionId, fehler.Count == 0, fehler.Count == 0 ? $"Endformat {bw} × {bh} mm, {DruckKit.Beschnitt(d)} mm Beschnitt, Text im Sicherheitsabstand." : fehler[0].Text, "mm", FieldKit.Text(p, "titel"), "DruckKit");
        return FieldKit.Save(call, FieldKit.Slot("drucksachen", call.Version, "vorderseite.svg"), VectorKit.ToSvg(DruckKit.Seite(d, "vorne")), FieldKit.Text(p, "titel"), qa,
            befunde.Where(b => b.Stufe == "Hinweis").Select(b => b.Text).Append("Druck-PDF mit Beschnitt und Schnittmarken im Studio „Flyer & Visitenkarten“.").ToList());
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gedruckt, gesendet oder bestellt.");
}

/// <summary>T-0820b STUDIO-SALESPAGE-01: Verkaufsseite aus „Angebot: …“, „Vorteile: …; …“ und Pflichtangaben als eigenständige HTML-Seite – ohne KI, ohne Netz.
/// Fehlen Impressum oder Datenschutz, entsteht die Seite mit Warnung; veröffentlicht wird nie von hier.</summary>
public sealed class VerkaufsseiteHtmlAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-SALESPAGE-01";
    public string ActionId => "verkaufsseite.html";
    public string Label => "Verkaufsseite als HTML";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820b_Verkaufsseite";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["angebot"];
    public IReadOnlyList<string> OutputKinds => ["html"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        FieldKit.Has(p, "angebot") ? [] : [new("angebot", "angebot", "Was bietest du an, in einem Satz? Schreib z. B. „Angebot: Fahrrad-Reparatur in 24 Stunden“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "email") && !MailCenter.ValidEmail(FieldKit.Text(p, "email"))) f.Add(new("email", "Die E-Mail-Adresse ist ungültig.", true));
        if (FieldKit.Has(p, "link") && GestaltenKit.SafeLink(FieldKit.Text(p, "link")) is null) f.Add(new("link", "Der Link geht nicht: erlaubt sind https://…, mailto:… und #abschnitt.", true));
        return f;
    }

    static List<string> Teile(string s) => [.. s.Replace("\r", "").Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).Where(x => x.Length > 0)];

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        var d = Verkaufsseite.Neu();
        d["titel"] = FieldKit.Text(p, "titel", "angebot");
        var l = new List<Verkaufsseite.Block>
        {
            Verkaufsseite.NeuerBlock("kopf") with { Titel = FieldKit.Text(p, "angebot"), Text = FieldKit.Text(p, "text"), Knopf = FieldKit.Text(p, "knopf") is { Length: > 0 } k ? k : "Jetzt anfragen", Link = FieldKit.Text(p, "link") is { Length: > 0 } li ? li : "#kontakt" },
        };
        if (FieldKit.Has(p, "vorteile")) l.Add(Verkaufsseite.NeuerBlock("vorteile") with { Eintraege = string.Join("\n", Teile(FieldKit.Text(p, "vorteile")).Take(12)) });
        if (FieldKit.Has(p, "preise")) l.Add(Verkaufsseite.NeuerBlock("preis") with { Eintraege = string.Join("\n", Teile(FieldKit.Text(p, "preise")).Take(6)) });
        Verkaufsseite.Speichern(d, l);
        foreach (var pk in new[] { "anbieter", "anschrift", "email", "telefon", "datenschutz" }) if (FieldKit.Has(p, pk)) Verkaufsseite.SetzePflicht(d, pk, FieldKit.Text(p, pk));
        var befunde = Verkaufsseite.Pruefen(d);
        var html = Verkaufsseite.Html(d);
        var qa = new QaResult(ActionId, true, $"{l.Count} Abschnitte, ein h1, ohne Skripte" + (Verkaufsseite.Bereit(d) ? ", Pflichtangaben vollständig." : " – vor dem Veröffentlichen fehlen Pflichtangaben."), null, FieldKit.Text(p, "angebot"), "Verkaufsseite");
        return FieldKit.Save(call, FieldKit.Slot("verkaufsseiten", call.Version, "index.html"), html, FieldKit.Text(p, "angebot"), qa,
            [.. befunde.Where(b => b.Stufe == "Fehler").Select(b => b.Text), "Veröffentlichen nur über „Webseite bauen“ nach deinem „Ja“."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts veröffentlicht. Veröffentlichen geht nur über „Webseite bauen“ nach deinem „Ja“.");
}

/// <summary>T-0820b STUDIO-NEWSLETTER-01: Newsletter aus „Betreff: …“, „Text: …“ und Pflichtangaben als E-Mail-HTML (Tabellen, Inline-Stile, 600 px) – ohne KI, ohne Netz, ohne Versand.</summary>
public sealed class NewsletterHtmlAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-NEWSLETTER-01";
    public string ActionId => "newsletter.html";
    public string Label => "Newsletter als E-Mail-HTML";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0820b_Newsletter";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["betreff", "text"];
    public IReadOnlyList<string> OutputKinds => ["html"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "betreff")) q.Add(new("betreff", "betreff", "Wie lautet der Betreff? Schreib z. B. „Betreff: Neuigkeiten im Dezember“.", true));
        if (!FieldKit.Has(p, "text")) q.Add(new("text", "text", "Was soll drinstehen? Schreib z. B. „Text: Hallo, …“.", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var f = new List<ValidationFinding>();
        if (FieldKit.Has(p, "email") && !MailCenter.ValidEmail(FieldKit.Text(p, "email"))) f.Add(new("email", "Die Absender-Adresse ist ungültig.", true));
        if (FieldKit.Has(p, "abmeldung") && GestaltenKit.SafeLink(FieldKit.Text(p, "abmeldung")) is null) f.Add(new("abmeldung", "Der Abmeldelink geht nicht: https://… oder mailto:….", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = call.Parameters;
        var d = Newsletter.Neu();
        d["betreff"] = FieldKit.Text(p, "betreff"); d["vorschau"] = FieldKit.Text(p, "vorschau");
        d["absenderName"] = FieldKit.Text(p, "absender", "name"); d["absenderEmail"] = FieldKit.Text(p, "email");
        d["abmeldung"] = FieldKit.Text(p, "abmeldung"); d["impressum"] = FieldKit.Text(p, "impressum").Replace(";", "\n");
        Newsletter.Speichern(d, [Newsletter.NeuerBlock("kopf") with { Titel = FieldKit.Text(p, "betreff"), Text = "" }, Newsletter.NeuerBlock("text") with { Titel = FieldKit.Text(p, "titel"), Text = FieldKit.Text(p, "text") }]);
        var html = Newsletter.Html(d, _ => null);
        var befunde = Newsletter.Pruefen(d, System.Text.Encoding.UTF8.GetByteCount(html));
        var qa = new QaResult(ActionId, Newsletter.OhneSkript(html), $"E-Mail-HTML 600 px mit Tabellen und Inline-Stilen, {html.Length / 1024 + 1} KB" + (Newsletter.Bereit(d) ? ", Pflichtangaben vollständig." : " – vor dem Senden fehlen Pflichtangaben."), null, FieldKit.Text(p, "betreff"), "Newsletter");
        return FieldKit.Save(call, FieldKit.Slot("newsletter", call.Version, "newsletter.html"), html, FieldKit.Text(p, "betreff"), qa,
            [.. befunde.Where(b => b.Stufe == "Fehler").Select(b => b.Text), "Senden nur über „E-Mails & Termine“ nach deinem „Ja“, an eine Adresse."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet. Senden geht nur über „E-Mails & Termine“ nach deinem „Ja“.");
}
