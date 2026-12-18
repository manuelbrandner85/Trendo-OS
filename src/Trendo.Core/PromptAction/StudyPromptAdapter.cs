namespace Trendo.Core.PromptAction;

/// <summary>CORE-10: Eintrag ins eigene Wissen. Nichts wird hochgeladen.</summary>
public sealed class KnowledgeRememberAdapter : IStudioActionAdapter
{
    public string StudioId => "CORE-10";
    public string ActionId => "wissen.merken";
    public string Label => "Wissen merken";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Wissen_wird_gemerkt_und_gelesen";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["text"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "text") ? [] : [new("text", "text", "Text fehlt. Schreib „Text: …“.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Text(parameters, "text").Length > 8000 ? [new("text", "Der Text ist zu lang.", true)] : [];
    public AdapterOutcome Produce(AdapterCall call) => KnowledgeFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts hochgeladen.");
}

/// <summary>SPEC-06: eine Karteikarte über LearnBox.</summary>
public sealed class LearnCardAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-06";
    public string ActionId => "karte.anlegen";
    public string Label => "Karte anlegen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Karte_wird_angelegt_und_exportiert";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["frage", "antwort"];
    public IReadOnlyList<string> OutputKinds => ["csv"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var list = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "frage")) list.Add(new("frage", "frage", "Frage fehlt.", true));
        if (!FieldKit.Has(parameters, "antwort")) list.Add(new("antwort", "antwort", "Antwort fehlt.", true));
        return list;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call) => LearnFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es gibt keinen Kurs.");
}

/// <summary>CORE-12: Vorlage füllen und prüfen. Die KI wird nicht gefragt.</summary>
public sealed class PromptFillAdapter : IStudioActionAdapter
{
    public string StudioId => "CORE-12";
    public string ActionId => "anweisung.fuellen";
    public string Label => "Anweisung füllen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Anweisung_wird_gefuellt";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["text"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "text") || (FieldKit.Has(parameters, "rolle") && FieldKit.Has(parameters, "ziel"))
            ? []
            : [new("text", "text", "Text mit {{Platzhalter}} fehlt, oder schreib Rolle und Ziel.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => PromptFillFields.Validate(parameters);
    public AdapterOutcome Produce(AdapterCall call) => PromptFillFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Die KI wurde nicht gefragt.");
}

/// <summary>SPEC-08: Größe aus der eingebauten Tabelle.</summary>
public sealed class FashionSizeAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-08";
    public string ActionId => "groesse.pruefen";
    public string Label => "Größe prüfen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Groesse_kommt_aus_der_Tabelle";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["groesse"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "groesse") || (FieldKit.Has(parameters, "brust") && FieldKit.Has(parameters, "taille"))
            ? []
            : [new("groesse", "groesse", "EU-Größe fehlt, oder schreib Brust und Taille in Zentimetern.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => FashionFields.Validate(parameters);
    public AdapterOutcome Produce(AdapterCall call) => FashionFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts bestellt.");
}

/// <summary>STUDIO-TV-01: Senderliste (M3U) prüfen und ordnen – Sender, Filme, Serien je Gruppe. Abspielen und Aufnehmen macht das Studio selbst.</summary>
public sealed class TvListAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-TV-01";
    public string ActionId => "tv.liste.pruefen";
    public string Label => "Senderliste prüfen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "IpTvTests.Parse_m3u";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["liste"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new ActionDraft(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "liste") ? [] : [new("liste", "liste", "Senderliste fehlt. Füge den Inhalt der M3U-Datei als „Liste: …“ ein – oder öffne das Studio und füge sie unter „Quellen“ hinzu.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        Trendo.Core.Tv.M3u.Parse(FieldKit.Text(parameters, "liste")).Channels.Count == 0 ? [new("liste", "In der Liste steht kein Sender (#EXTINF und Adresse).", true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        var (ch, epg) = Trendo.Core.Tv.M3u.Parse(FieldKit.Text(call.Parameters, "liste"));
        var sb = new System.Text.StringBuilder($"Senderliste: {ch.Count(c => c.Kind == "live")} Sender, {ch.Count(c => c.Kind == "film")} Filme, {ch.Count(c => c.Kind == "serie")} Serienfolgen" + Environment.NewLine);
        if (epg is not null) sb.Append("Programmführer: ").AppendLine(epg);
        foreach (var g in ch.GroupBy(c => (c.Kind, c.Group)).OrderBy(g => g.Key.Kind).ThenBy(g => g.Key.Group))
        {
            sb.AppendLine().AppendLine($"[{(g.Key.Kind == "live" ? "Sender" : g.Key.Kind == "film" ? "Filme" : "Serien")}] {g.Key.Group} ({g.Count()})");
            foreach (var c in g.Take(50)) sb.AppendLine("  " + c.Name);
        }
        var qa = new QaResult("tv.liste", ch.Count > 0, "Liste gelesen.", null, $"{ch.Count} Einträge", "M3u");
        return FieldKit.Save(call, FieldKit.Slot("tv", call.Version, "senderliste.txt"), sb.ToString(), $"{ch.Count} Einträge", qa);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Abspielen und Aufnehmen gehen im Studio „TV & Live“.");
}

/// <summary>STUDIO-MUSIK-01: Liedplan aus Thema und Stil (Titel, Abschnitte, Vorschlag für Stil/Tempo). Das Lied selbst erzeugt das Studio „Trendo Musik“ mit ACE-Step.</summary>
public sealed class SongPlanAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-MUSIK-01";
    public string ActionId => "musik.lied.planen";
    public string Label => "Lied planen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Liedplan";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["thema"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "thema") ? [] : [new("thema", "thema", "Worum soll es im Lied gehen? Schreib z. B. „Thema: Roadtrip im Sommer“.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        var thema = FieldKit.Text(call.Parameters, "thema"); var stil = FieldKit.Text(call.Parameters, "stil");
        var title = SongLibrary.TitleFrom(thema, "");
        var body = $"Liedplan: {title}\nThema: {thema}\nStil: {(stil.Length > 0 ? stil : "Pop, eingängig, 100–120 BPM (Vorschlag)")}\n\n"
            + "[Intro]\n(4 Takte, Instrumente stellen sich vor)\n[Strophe]\n(Bild der Geschichte, 4 Zeilen)\n[Refrain]\n(Kernaussage, 4 Zeilen, Titel darin)\n[Strophe]\n(Wendung, 4 Zeilen)\n[Refrain]\n[Bridge]\n(Neuer Blick, 2–4 Zeilen)\n[Refrain]\n[Outro]\n\n"
            + "Erzeugen: im Studio „Trendo Musik“ (Profi) Stil und Text einsetzen und „Erstellen“ – läuft lokal mit ACE-Step.";
        var qa = new QaResult("musik.lied.planen", true, "Liedplan erstellt.", null, title, "SongLibrary");
        return FieldKit.Save(call, FieldKit.Slot("musik", call.Version, "liedplan.txt"), body, title, qa);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Das Lied entsteht im Studio „Trendo Musik“.");
}

/// <summary>STUDIO-FILM-01: Drehbuch-Gerüst aus einer Idee im Fountain-Format mit Shotliste – ohne KI, nur die Struktur (drei Akte, je Szene eine Einstellung).
/// T-0693: Das Studio „Filme machen“ übernimmt das Ergebnis ins offene Dokument (bearbeitbar, rückgängig). Ein ausgeschriebenes Drehbuch schreibt dort „Drehbuch mit KI schreiben“; gerendert wird nur auf Klick.</summary>
public sealed class FilmOutlineAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-FILM-01";
    public string ActionId => "film.drehbuch.geruest";
    public string Label => "Drehbuch-Gerüst anlegen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Filmgeruest";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["idee"];
    public IReadOnlyList<string> OutputKinds => ["fountain"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "idee") ? [] : [new("idee", "idee", "Worum geht es im Film? Schreib z. B. „Idee: Eine Frau verpasst den letzten Zug“.", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        var idee = FieldKit.Text(call.Parameters, "idee").Trim();
        var titel = FieldKit.Text(call.Parameters, "titel").Trim();
        if (titel.Length == 0) titel = idee.Length <= 40 ? idee : idee[..40].TrimEnd() + "…";
        var body = Trendo.Core.Film.Fountain.InsertSuggestedShots($"Titel: {titel}\n\n= {idee}\n\n# Anfang\n\nINNEN. ORT – TAG\n\nZeig, wer die Hauptfigur ist und was sie will.\n\n# Mitte\n\nAUSSEN. ORT – TAG\n\nEin Hindernis stellt sich in den Weg.\n\n# Schluss\n\nINNEN. ORT – NACHT\n\nDie Figur entscheidet sich. Was hat sich verändert?\n");
        var qa = new QaResult(ActionId, true, "Drehbuch-Gerüst mit Shotliste erstellt – es steht im Studio „Filme machen“ im offenen Dokument. Dort füllst du die Szenen, weist Clips und Fotos zu und renderst den Film.", null, titel, "Fountain");
        return FieldKit.Save(call, FieldKit.Slot("film", call.Version, "drehbuch.fountain"), body, titel, qa);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Den Film renderst du selbst im Studio „Filme machen“ mit „Film rendern“.");
}

/// <summary>STUDIO-POD-01: Preis und Gewinn je Stück rechnen. Es ist kein Anbieter angeschlossen, nichts wird eingestellt oder bestellt.</summary>
public sealed class PodPriceAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-POD-01";
    public string ActionId => "pod.preis.rechnen";
    public string Label => "Preis rechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Pod_preis";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["kosten", "preis"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    static readonly System.Globalization.CultureInfo De = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    internal static decimal? Number(IReadOnlyDictionary<string, string> p, string key) =>
        Finance.TryParseAmount(FieldKit.Text(p, key), out var v) && v >= 0 ? v : null; // T-0830f: gleiche Regel wie überall („0.5“ = 0,5, „1.250“ = 1250)
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "kosten")) q.Add(new("kosten", "kosten", "Was kostet die Herstellung beim Anbieter? Schreib z. B. „Kosten: 12,50“.", true));
        if (!FieldKit.Has(parameters, "preis")) q.Add(new("preis", "preis", "Zu welchem Preis willst du verkaufen? Schreib z. B. „Preis: 29,99“.", true));
        return q;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        [.. new[] { "kosten", "preis", "versand", "steuer", "gebuehr" }.Where(k => FieldKit.Has(parameters, k) && Number(parameters, k) is null).Select(k => new ValidationFinding(k, $"„{k}“ ist keine gültige Zahl.", true))];
    public AdapterOutcome Produce(AdapterCall call)
    {
        decimal Or(string key, decimal fallback) => Number(call.Parameters, key) ?? fallback;
        var input = new Trendo.Core.Pod.PodPriceInput(Or("kosten", 0), Or("versand", 0), Or("gebuehr", 0), 0, Or("steuer", 19));
        var r = Trendo.Core.Pod.PodPrice.Calc(input, Or("preis", 0));
        var body = string.Format(De, "Preisrechnung je Stück\nVerkaufspreis brutto: {0:0.00} €\nNetto: {1:0.00} €\nUmsatzsteuer: {2:0.00} €\nGebühren: {3:0.00} €\nHerstellung: {4:0.00} €\nVersand: {5:0.00} €\nGewinn: {6:0.00} € ({7:0.#} %)\n\nNur eine Rechnung aus deinen Zahlen. Es wurde nichts bestellt oder eingestellt.\n", r.Gross, r.Net, r.Vat, r.Fees, input.ProductCost, input.Shipping, r.Profit, r.MarginPercent);
        var qa = new QaResult(ActionId, true, "Preis gerechnet.", null, "Preisrechnung", "PodPrice");
        return FieldKit.Save(call, FieldKit.Slot("pod", call.Version, "preisrechnung.txt"), body, "Preisrechnung", qa);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es ist kein Anbieter angeschlossen. Trendo stellt nichts ein und bestellt nichts.");
}

/// <summary>STUDIO-CONSOLE-01: Plan für die Portierung eines eigenen Spiels. Beschafft nichts und startet nichts.</summary>
public sealed class ConsolePlanAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-CONSOLE-01";
    public string ActionId => "konsole.plan";
    public string Label => "Portierung planen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Konsolenplan";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["spiel", "besitz"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "spiel")) q.Add(new("spiel", "spiel", "Um welches Spiel geht es? Schreib z. B. „Spiel: …“.", true));
        if (!FieldKit.Has(parameters, "besitz")) q.Add(new("besitz", "besitz", "Besitzt du das Spiel und hast das Abbild von deiner eigenen Disc? Schreib „Besitz: ja“.", true));
        return q;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "besitz") && !FieldKit.Text(parameters, "besitz").Trim().Equals("ja", StringComparison.OrdinalIgnoreCase) ? [new("besitz", "Portiert werden nur Spiele, die du besitzt.", true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        var spiel = FieldKit.Text(call.Parameters, "spiel");
        var steps = string.Join("\n", Trendo.Core.ConsolePort.ConsolePortKit.Skills.Where(s => s.Stage == "Grundlage").Select((s, i) => $"{i + 1}. {s.Title}: {s.What}"));
        var body = $"Portierplan: {spiel}\n\nVoraussetzung: Abbild von deiner eigenen Disc. Trendo liefert keine Spiele und kein BIOS.\n\n{steps}\n\nDanach im Studio: Grafik, Ton, Controller und Pakete für deine Geräte. Experimentell: Viele Spiele laufen noch nicht vollständig.\n";
        var qa = new QaResult(ActionId, true, "Plan erstellt.", null, spiel, "ConsolePortKit");
        return FieldKit.Save(call, FieldKit.Slot("konsole", call.Version, "portierplan.txt"), body, spiel, qa);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Das Portieren läuft im Studio.");
}

/// <summary>SPEC-15: Senden und Stream bleiben aus. LiveBroadcast.Go wird nicht gerufen.</summary>
public sealed class StreamSendAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-15";
    public string ActionId => "sendung.senden";
    public string Label => "Sendung starten";
    public SideEffectClass Effect => SideEffectClass.Publish;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Blocked;
    public string Evidence => "PromptActionTests.Sendung_sendet_nichts";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => [];
    public IReadOnlyList<string> OutputKinds => [];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var fields = FieldKit.Read(prompt, known);
        return BroadcastFields.WantsLive(fields) ? new ActionDraft(ActionId, fields) : null;
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => [];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call) => FieldKit.Blocked("Der Stream ist nicht angeschlossen. Es wurde nichts gesendet.");
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Der Stream ist nicht angeschlossen. Es wurde nichts gesendet.");
}

/// <summary>SPEC-15: Sendeablauf mit BroadcastDesk. Nichts geht auf Sendung.</summary>
public sealed class RundownAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-15";
    public string ActionId => "sendung.planen";
    public string Label => "Sendeablauf";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Sendung_schreibt_ablauf";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["titel", "punkt"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var fields = FieldKit.Read(prompt, known);
        return BroadcastFields.WantsLive(fields) ? null : new ActionDraft(ActionId, fields);
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => BroadcastFields.Missing(parameters);
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => BroadcastFields.Validate(parameters);
    public AdapterOutcome Produce(AdapterCall call) => BroadcastFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wurde nichts gesendet.");
}

/// <summary>X-07 (T-0735): Freies Bild/Modell/HDRI von Poly Haven (CC0) ins Projekt laden – erst ein Plan, geladen wird nur nach der
/// einmaligen Freigabe (ApprovalGate). Abruf ausschließlich über den angeschlossenen Lese-Weg der App (nur öffentliche Adressen, höchstens
/// 2 MB je Datei), MD5 laut Katalog geprüft; je Datei ein Lizenz- und Quellenbeleg mit SHA-256 (HERKUNFT.txt, herkunft.json).</summary>
public sealed class LicenseFetchAdapter : IStudioActionAdapter
{
    public string StudioId => "X-07";
    public string ActionId => "quelle.holen";
    public string Label => "Quelle holen";
    public SideEffectClass Effect => SideEffectClass.Message;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "ConnectedPromptTests.Quelle_wird_nach_freigabe_geholt";
    public bool CanPerformSideEffect => true;
    public IReadOnlyList<string> RequiredFields => ["asset"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var fields = FieldKit.Read(prompt, known);
        return LicenseFields.WantsFetch(fields) ? new ActionDraft(ActionId, fields) : null;
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "asset") ? [] : [new("asset", "asset", "Welches Stück? Schreib „Asset: rock_09“ (Kennung aus der Adresse polyhaven.com/a/…).", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "asset") && !FreeAssets.ValidId(Id(parameters)) ? [new("asset", "Die Kennung besteht nur aus Kleinbuchstaben, Ziffern und _ (z. B. rock_09).", true)] : [];

    static string Id(IReadOnlyDictionary<string, string> p)
    {
        var raw = FieldKit.Text(p, "asset").Trim();
        var i = raw.IndexOf("/a/", StringComparison.OrdinalIgnoreCase);
        return (i >= 0 ? raw[(i + 3)..] : raw).Trim('/', ' ').ToLowerInvariant();
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Connected.Svc.Offline) return FieldKit.Blocked("Offline: es wird nichts geladen. Herunterladen braucht Internet.");
        var id = Id(call.Parameters);
        if (!FreeAssets.ValidId(id)) return FieldKit.Fail("Die Kennung ist ungültig.");
        var body = $"Plan: Poly Haven „{id}“ (https://polyhaven.com/a/{id}) · Lizenz CC0 1.0\nNoch nichts geladen. Die Dateien kommen erst nach der Freigabe, in 1k-Auflösung, höchstens 2 MB je Datei.\nZiel im Projekt: assets/{id}/ mit Lizenz- und Quellenbeleg je Datei (HERKUNFT.txt, herkunft.json).\n";
        return Connected.Text(call, FieldKit.Slot("assets", call.Version, "plan.txt"), body, "Noch nichts geladen", "quelle.plan", "FreeAssets", ["Noch nichts geladen."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => Connected.Run(() =>
    {
        if (!call.SideEffectAuthorized) return FieldKit.Blocked("Die Freigabe fehlt. Es wurde nichts geladen.");
        if (Connected.Svc.Offline) return FieldKit.Blocked("Offline: es wird nichts geladen.");
        if (Connected.Svc.ReadBytes is not { } read) return FieldKit.Blocked("Es ist kein Lesen angeschlossen. Es wurde nichts geladen.");
        var id = Id(call.Parameters);
        if (!FreeAssets.ValidId(id)) return FieldKit.Blocked("Die Kennung ist ungültig.");
        var (_, listBytes, _) = read(new Uri(FreeAssets.FilesUrl(id)), call.Cancellation).GetAwaiter().GetResult();
        var listJson = System.Text.Encoding.UTF8.GetString(listBytes);
        var plan = FreeAssets.Plan(listJson, FreeAssets.TypeOf(listJson));
        var fetched = new List<FreeAssets.FetchedFile>();
        var data = new List<(string Rel, byte[] Bytes)>();
        foreach (var f in plan)
        {
            var u = new Uri(f.Url);
            if (ResearchDesk.Classify(u.ToString()).Kind != UrlKind.Lesemodus) return FieldKit.Blocked("Unsichere Adresse im Katalog: " + f.Url, attempted: true);
            var (_, bytes, _) = read(u, call.Cancellation).GetAwaiter().GetResult();
            if (!FreeAssets.Md5Ok(bytes, f.Md5)) return FieldKit.Blocked("Datei beschädigt (Prüfsumme passt nicht): " + f.RelPath, attempted: true);
            data.Add((f.RelPath, bytes));
            fetched.Add(new(f.RelPath, f.Url, bytes.Length, FreeAssets.Sha256(bytes), f.Md5));
        }
        // erst alles geladen und geprüft, dann ins Projekt – ein Fehler unterwegs hinterlässt keine halbe Sammlung (Gegenprüfung T-0735):
        // alles zuerst in einen Zwischenordner, dort prüfen, dann Datei für Datei übernehmen; scheitert die Übernahme, kommt der alte Stand zurück
        var root = "assets/" + id + "/";
        var stage = "assets/.laden-" + id + "-" + Guid.NewGuid().ToString("N")[..8] + "/";
        var stageFull = call.Projects.ResolveInProject(call.ProjectId, stage.TrimEnd('/'));
        try
        {
            var (text, json) = FreeAssets.Provenance(id, id, fetched, DateTimeOffset.Now);
            var rels = data.Select(d => d.Rel.Replace('\\', '/')).Append("HERKUNFT.txt").Append("herkunft.json").ToList();
            foreach (var (rel, bytes) in data) call.Projects.WriteBytes(call.ProjectId, stage + rel.Replace('\\', '/'), bytes);
            call.Projects.WriteFile(call.ProjectId, stage + "HERKUNFT.txt", text);
            call.Projects.WriteFile(call.ProjectId, stage + "herkunft.json", json);
            foreach (var f in fetched)
            {
                var full = call.Projects.ResolveInProject(call.ProjectId, stage + f.RelPath.Replace('\\', '/'));
                if (!File.Exists(full) || FreeAssets.Sha256File(full) != f.Sha256) return FieldKit.Blocked("Die Datei liegt nach dem Laden nicht richtig im Projekt: " + f.RelPath, attempted: true);
            }
            Commit(call, stage, root, rels);
        }
        finally { try { if (Directory.Exists(stageFull)) Directory.Delete(stageFull, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
        Connected.Svc.Audit?.Append(Principal.LocalOwner.Name, "asset.fetch", $"{id} {fetched.Count} Dateien (KI-Auftrag)");
        var receipt = $"Geladen: {id}, {fetched.Count} Datei(en), {fetched.Sum(f => f.Size)} Bytes, Lizenz CC0 – Beleg in {root}HERKUNFT.txt";
        return new AdapterOutcome(true, [], [], receipt, [], [], receipt);
    });

    /// <summary>Übernimmt die geprüften Dateien aus dem Zwischenordner ins Projekt. Vorhandene Dateien gleichen Namens werden erst beiseitegelegt;
    /// scheitert ein Schritt, verschwinden die neuen Dateien wieder und die alten kommen zurück (ganz oder gar nicht).</summary>
    static void Commit(AdapterCall call, string stage, string root, IReadOnlyList<string> rels)
    {
        var rootFull = call.Projects.ResolveInProject(call.ProjectId, root.TrimEnd('/'));
        var rootExisted = Directory.Exists(rootFull);
        var done = new List<(string Dst, string? Backup)>();
        try
        {
            foreach (var rel in rels)
            {
                var src = call.Projects.ResolveInProject(call.ProjectId, stage + rel);
                var dst = call.Projects.ResolveInProject(call.ProjectId, root + rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                string? bak = null;
                if (File.Exists(dst)) { bak = dst + ".trendo-alt"; File.Move(dst, bak, true); }
                done.Add((dst, bak));
                File.Move(src, dst);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            for (var i = done.Count - 1; i >= 0; i--)
            {
                var (dst, bak) = done[i];
                try { if (File.Exists(dst)) File.Delete(dst); if (bak is not null && File.Exists(bak)) File.Move(bak, dst); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            if (!rootExisted) { try { Directory.Delete(rootFull, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            throw new IOException("Die Sammlung ließ sich nicht ins Projekt übernehmen – eine Datei ist gesperrt oder nicht beschreibbar. Es wurde nichts geändert.", ex);
        }
        foreach (var (_, bak) in done) if (bak is not null) { try { File.Delete(bak); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }
}

/// <summary>X-07: Lizenz nur mit OpenSource.Explain. Kein Netz.</summary>
public sealed class LicenseNoteAdapter : IStudioActionAdapter
{
    public string StudioId => "X-07";
    public string ActionId => "lizenz.merken";
    public string Label => "Lizenz merken";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Lizenz_wird_erklaert";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["name", "lizenz"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known)
    {
        var fields = FieldKit.Read(prompt, known);
        return LicenseFields.WantsFetch(fields) ? null : new ActionDraft(ActionId, fields);
    }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => LicenseFields.Missing(parameters);
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call) => LicenseFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wurde nichts heruntergeladen.");
}

/// <summary>„3D-Modelle ansehen“ (Kennung SPEC-04, T-0722): ein 3D-Modell aus dem Projekt prüfen – Maße, Dreiecke, Teile, Fehler im Modell.
/// Ersetzt den KI-Auftrag „Bildzeit prüfen“ (VR, entfernt auf Nutzerwunsch 16.11.2026). Liest nur; das Modell bleibt unverändert.</summary>
public sealed class ModelCheckAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-04";
    public string ActionId => "modell.pruefen";
    public string Label => "3D-Modell prüfen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "PromptActionTests.Modell_pruefen_liest_masse_und_fehler";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["datei"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Has(parameters, "datei") ? [] : [new("datei", "datei", "Das 3D-Modell fehlt. Schreib den Projektpfad als „Datei: …“ (GLB, glTF, OBJ oder STL).", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => ModelCheckFields.Validate(parameters);
    public AdapterOutcome Produce(AdapterCall call) => ModelCheckFields.Write(call);
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Das Modell wird nur gelesen, nicht verändert.");
}

/// <summary>SPEC-09: kein Scan und keine Punktwolke aus dem Auftrag.</summary>
public sealed class ScanBlockedAdapter : IStudioActionAdapter
{
    public string StudioId => "SPEC-09";
    public string ActionId => "scan.starten";
    public string Label => "Scan starten";
    public SideEffectClass Effect => SideEffectClass.Machine;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Blocked;
    public string Evidence => "PromptActionTests.Scan_erzeugt_keine_punktwolke";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => [];
    public IReadOnlyList<string> OutputKinds => [];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => [];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => [];
    public AdapterOutcome Produce(AdapterCall call) =>
        FieldKit.Blocked("Der Scan ist nicht angeschlossen. Es wurde keine Punktwolke erzeugt.");
    public AdapterOutcome SideEffect(AdapterCall call) =>
        FieldKit.Blocked("Der Scan ist nicht angeschlossen. Es wurde keine Punktwolke erzeugt.");
}

static class KnowledgeFields
{
    public static AdapterOutcome Write(AdapterCall call)
    {
        var text = FieldKit.Text(call.Parameters, "text");
        var title = FieldKit.Text(call.Parameters, "titel");
        if (text.Length == 0) return FieldKit.Fail("Text fehlt.");
        try
        {
            var root = FieldKit.DataRoot(call);
            var store = new KnowledgeStore(root, new AuditLog(Path.Combine(root, "audit", "audit.jsonl")));
            var item = store.Add(title, text, "Auftrag");
            var body = item.Title + "\n" + item.Text + "\n";
            var found = new KnowledgeStore(root, new AuditLog(Path.Combine(root, "audit", "audit.jsonl"))).All().Any(i => i.Id == item.Id && i.Text == text.Trim());
            var qa = new QaResult("wissen.eintrag", found, "Wissen gelesen.", null, item.Id, "KnowledgeStore");
            var preview = item.Title;
            return FieldKit.Save(call, FieldKit.Slot("wissen", call.Version, "eintrag.txt"), body, preview, qa, ["Bleibt auf diesem PC."]);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException) { return FieldKit.Fail(ex.Message); }
    }
}

static class LearnFields
{
    public static AdapterOutcome Write(AdapterCall call)
    {
        var front = FieldKit.Text(call.Parameters, "frage");
        var back = FieldKit.Text(call.Parameters, "antwort");
        var deck = FieldKit.Has(call.Parameters, "stapel") ? FieldKit.Text(call.Parameters, "stapel") : "Allgemein";
        if (front.Length == 0 || back.Length == 0) return FieldKit.Fail("Frage oder Antwort fehlt.");
        try
        {
            var box = new LearnBox(FieldKit.DataRoot(call));
            var card = box.Add(deck, front, back);
            var csv = box.Export(deck);
            var again = new LearnBox(FieldKit.DataRoot(call)).Store.Cards.Any(c => c.Id == card.Id && c.Front == front.Trim() && c.Back == back.Trim());
            var qa = new QaResult("karte.export", again && csv.Contains(front.Trim().Replace(';', ','), StringComparison.Ordinal), "Karte gelesen.", null, card.Id, "LearnBox");
            return FieldKit.Save(call, FieldKit.Slot("lernen", call.Version, "karten.csv"), csv, front.Trim() + " · " + back.Trim(), qa);
        }
        catch (Exception ex) when (ex is ArgumentException or IOException) { return FieldKit.Fail(ex.Message); }
    }
}

static class PromptFillFields
{
    public static IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        try
        {
            var (_, missing) = Build(parameters);
            return missing.Count == 0 ? [] : [new("text", "Es fehlt: " + string.Join(", ", missing) + ".", true)];
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { return [new("text", ex.Message, true)]; }
    }

    public static AdapterOutcome Write(AdapterCall call)
    {
        try
        {
            var (text, missing) = Build(call.Parameters);
            if (missing.Count > 0) return FieldKit.Fail("Es fehlt: " + string.Join(", ", missing) + ".");
            var hints = PromptLibrary.Check(text);
            var body = text + "\n" + string.Join("\n", hints.Select(h => h.Level + ": " + h.Text)) + "\n";
            var again = Build(call.Parameters).Text;
            var qa = new QaResult("anweisung.text", again == text, "Anweisung gelesen.", null, null, "PromptLibrary");
            var preview = text.Replace("\n", " ");
            if (preview.Length > 80) preview = preview[..80];
            return FieldKit.Save(call, FieldKit.Slot("anweisung", call.Version, "text.txt"), body, preview, qa, ["Die KI wurde nicht gefragt."]);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { return FieldKit.Fail(ex.Message); }
    }

    public static (string Text, IReadOnlyList<string> Missing) Build(IReadOnlyDictionary<string, string> parameters)
    {
        if (!FieldKit.Has(parameters, "text"))
        {
            var made = PromptLibrary.Master(FieldKit.Text(parameters, "rolle"), FieldKit.Text(parameters, "ziel"), FieldKit.Text(parameters, "hintergrund"), FieldKit.Text(parameters, "format"), FieldKit.Text(parameters, "regeln"));
            return (made, []);
        }
        var template = FieldKit.Text(parameters, "text");
        var values = new Dictionary<string, string>();
        foreach (var (name, _) in PromptLibrary.Variables(template))
        {
            var norm = PromptFields.Norm(name);
            if (norm is "text") continue;
            if (FieldKit.Has(parameters, norm)) values[name] = FieldKit.Text(parameters, norm);
        }
        return PromptLibrary.Fill(template, values);
    }
}

static class FashionFields
{
    public static IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        try { _ = Text(parameters); return []; }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { return [new("groesse", ex.Message, true)]; }
    }

    public static AdapterOutcome Write(AdapterCall call)
    {
        try
        {
            var body = Text(call.Parameters) + "\n";
            var again = Text(call.Parameters);
            var qa = new QaResult("groesse.tabelle", again + "\n" == body, "Größe gelesen.", null, again, "Fashion");
            var preview = again.Length > 80 ? again[..80] : again;
            return FieldKit.Save(call, FieldKit.Slot("mode", call.Version, "groesse.txt"), body, preview, qa, ["Nur die Größentabelle."]);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException) { return FieldKit.Fail(ex.Message); }
    }

    public static string Text(IReadOnlyDictionary<string, string> parameters)
    {
        if (FieldKit.Has(parameters, "groesse"))
            return Fashion.WomenSize((int)Math.Round(Fach.Num(FieldKit.Text(parameters, "groesse"), "groesse")));
        var women = !FieldKit.Yes(parameters, "herr");
        var hip = FieldKit.TryNum(parameters, "huefte", out var h) ? h : 0;
        var size = Fashion.FromBody(women, Fach.Num(FieldKit.Text(parameters, "brust"), "brust"), Fach.Num(FieldKit.Text(parameters, "taille"), "taille"), hip);
        return "EU " + size.Eu + " · " + size.Letter + " · " + size.Note;
    }
}

static class BroadcastFields
{
    public static bool WantsLive(IReadOnlyDictionary<string, string> parameters) =>
        FieldKit.Yes(parameters, "senden") || FieldKit.Yes(parameters, "stream");

    public static IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var list = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "titel")) list.Add(new("titel", "titel", "Titel der Sendung fehlt.", true));
        if (!FieldKit.Has(parameters, "punkt")) list.Add(new("punkt", "punkt", "Programmpunkt fehlt. Zum Beispiel „Punkt: Begrüßung | 30“.", true));
        return list;
    }

    public static IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        try { _ = Points(parameters); return []; }
        catch (Exception ex) when (ex is FormatException or ArgumentException) { return [new("punkt", ex.Message, true)]; }
    }

    public static AdapterOutcome Write(AdapterCall call)
    {
        try
        {
            var points = Points(call.Parameters);
            var root = Path.Combine(call.Projects.ProjectFilesRoot(call.ProjectId), "sendung", "v" + call.Version, "arbeit");
            Directory.CreateDirectory(root);
            var desk = new BroadcastDesk(root);
            desk.Plan.Show = FieldKit.Text(call.Parameters, "titel");
            desk.Plan.Start = new DateTime(2026, 10, 22, 20, 0, 0);
            desk.Plan.SlotMinutes = 60;
            foreach (var (title, seconds) in points) desk.Add(title, seconds);
            var body = desk.Sheet() + "Es wurde nichts gesendet.\n";
            var qa = new QaResult("sendung.ablauf", desk.Rows().Count == points.Count && desk.Total == TimeSpan.FromSeconds(points.Sum(p => p.Seconds)), "Ablauf gelesen.", null, desk.Plan.Show, "BroadcastDesk");
            var preview = desk.Plan.Show + " · " + BroadcastDesk.Clock(desk.Total);
            return FieldKit.Save(call, FieldKit.Slot("sendung", call.Version, "ablauf.txt"), body, preview, qa);
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or IOException) { return FieldKit.Fail(ex.Message); }
    }

    static List<(string Title, int Seconds)> Points(IReadOnlyDictionary<string, string> parameters)
    {
        var list = new List<(string, int)>();
        foreach (var line in FieldKit.Text(parameters, "punkt").Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = line.Split('|', 2);
            if (parts.Length < 2) throw new FormatException("Programmpunkt als „Titel | Dauer“, zum Beispiel „Begrüßung | 30“.");
            list.Add((parts[0].Trim(), BroadcastDesk.ParseDuration(parts[1])));
        }
        if (list.Count == 0) throw new FormatException("Programmpunkt fehlt.");
        return list;
    }
}

static class LicenseFields
{
    public static bool WantsFetch(IReadOnlyDictionary<string, string> parameters) => FieldKit.Yes(parameters, "holen");

    public static IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var list = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "name")) list.Add(new("name", "name", "Name der Quelle fehlt.", true));
        if (!FieldKit.Has(parameters, "lizenz")) list.Add(new("lizenz", "lizenz", "Lizenz fehlt. Zum Beispiel „Lizenz: MIT“.", true));
        return list;
    }

    public static AdapterOutcome Write(AdapterCall call)
    {
        var name = FieldKit.Text(call.Parameters, "name");
        var spdx = FieldKit.Text(call.Parameters, "lizenz");
        if (name.Length == 0 || spdx.Length == 0) return FieldKit.Fail("Name oder Lizenz fehlt.");
        var kind = OpenSource.Classify(spdx);
        var explain = OpenSource.Explain(spdx);
        var body = name + "\n" + explain + "\n" + kind + "\n";
        var again = OpenSource.Explain(spdx);
        var qa = new QaResult("lizenz.text", again == explain && OpenSource.Classify(spdx) == kind, "Lizenz gelesen.", null, spdx, "OpenSource");
        return FieldKit.Save(call, FieldKit.Slot("lizenz", call.Version, "hinweis.txt"), body, explain, qa, ["Es wurde nichts heruntergeladen."]);
    }
}

static class ModelCheckFields
{
    static readonly string[] Formats = [".glb", ".gltf", ".obj", ".stl"];

    public static IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var file = FieldKit.Text(parameters, "datei");
        if (file.Length > 0 && !Formats.Contains(Path.GetExtension(file).ToLowerInvariant()))
            return [new("datei", "Prüfen geht mit GLB, glTF, OBJ und STL.", true)];
        return [];
    }

    /// <summary>Maße in Zentimetern (Trendo-Netz: Z oben) als Breite × Tiefe × Höhe.</summary>
    static (double W, double D, double H) Size(Mesh m) => m.V.Count == 0 ? (0, 0, 0)
        : (m.V.Max(v => v.X) - m.V.Min(v => v.X), m.V.Max(v => v.Y) - m.V.Min(v => v.Y), m.V.Max(v => v.Z) - m.V.Min(v => v.Z));

    public static AdapterOutcome Write(AdapterCall call)
    {
        var rel = FieldKit.Text(call.Parameters, "datei");
        string path;
        try { path = call.Projects.ResolveInProject(call.ProjectId, rel); }
        catch (ProjectIsolationException ex) { return FieldKit.Blocked(ex.Message); }
        if (!File.Exists(path)) return FieldKit.Fail("Die Datei „" + rel + "“ gibt es im Projekt nicht.");
        try
        {
            var mesh = Mesh3D.ReadMeshFile(path);
            var (w, d, h) = Size(mesh);
            var gltf = Path.GetExtension(path).ToLowerInvariant() is ".glb" or ".gltf";
            var detail = gltf ? XrPlus.Detail(path) : null;
            var problems = new List<string>(detail is null ? (mesh.Triangles == 0 ? ["Keine Dreiecke – die Datei enthält keine sichtbare Form."] : []) : XrInspector.Problems(detail.Info));
            var body = new System.Text.StringBuilder("# 3D-Modell geprüft: " + Path.GetFileName(path) + "\n\n");
            body.Append("- Maße: " + Fach.F(w, 1) + " × " + Fach.F(d, 1) + " × " + Fach.F(h, 1) + " cm (Breite × Tiefe × Höhe)\n");
            body.Append("- Dreiecke: " + Fach.F(mesh.Triangles, 0) + "\n- Punkte: " + Fach.F(mesh.V.Count, 0) + "\n");
            if (detail is not null) body.Append("- Teile: " + detail.Info.Primitives + " · Materialien: " + detail.Info.Materials + " · Texturen: " + detail.Textures.Count + "\n- Maßstab: " + XrPlus.ScaleVerdict(detail) + "\n");
            body.Append("\n## Fehler im Modell\n\n").Append(problems.Count == 0 ? "- ✓ keine gefunden\n" : string.Concat(problems.Select(p => "- ⚠ " + p + "\n")));
            body.Append("\nDas Modell wurde nur gelesen und nicht verändert.\n");
            var again = Mesh3D.ReadMeshFile(path); var size2 = Size(again);
            var same = again.Triangles == mesh.Triangles && Math.Abs(size2.W - w) < 1e-6 && Math.Abs(size2.D - d) < 1e-6 && Math.Abs(size2.H - h) < 1e-6;
            var qa = new QaResult("modell.pruefen", same && mesh.Triangles > 0, mesh.Triangles > 0 ? "Maße und Dreiecke beim zweiten Lesen gleich." : "Die Datei enthält keine Dreiecke.", "cm", Fach.F(w, 1) + " × " + Fach.F(d, 1) + " × " + Fach.F(h, 1), "Mesh3D.ReadMeshFile");
            var preview = Fach.F(w, 1) + " × " + Fach.F(d, 1) + " × " + Fach.F(h, 1) + " cm · " + Fach.F(mesh.Triangles, 0) + " Dreiecke · " + (problems.Count == 0 ? "keine Fehler" : problems.Count + " Hinweis(e)");
            return FieldKit.Save(call, FieldKit.Slot("modell", call.Version, "pruefbericht.md"), body.ToString(), preview, qa);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or InvalidOperationException or FormatException or ArgumentException or System.Text.Json.JsonException) { return FieldKit.Fail("Das Modell ist nicht lesbar: " + ex.Message); }
    }
}
