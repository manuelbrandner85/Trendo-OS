using System.Globalization;
using System.Text;
using Trendo.Core.Sys.Sichern;

namespace Trendo.Core.PromptAction;

/// <summary>T-0821c STUDIO-FILESYNC-01 „Dateien synchronisieren“ (Auftrag außerhalb des Studios): ein Abgleich-Profil (JSON) mit Name, Art, Ablage und
/// Ausschlussmustern – ohne Ordner (die wählt die Person im Studio über „Profile einlesen“). Abgeglichen wird hier nichts.</summary>
public sealed class AbgleichProfilAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-FILESYNC-01";
    public string ActionId => "abgleich.profil";
    public string Label => "Abgleich-Profil (JSON)";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821c_Sichern.Adapter_profil";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["name", "art"];
    public IReadOnlyList<string> OutputKinds => ["json"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "name")) q.Add(new("name", "name", "Wie soll das Ordnerpaar heißen, z. B. „Dokumente auf USB-Stick“?", true));
        if (!FieldKit.Has(parameters, "art")) q.Add(new("art", "art", "Spiegeln (rechts wird genau wie links), Aktualisieren (nur Neues nach rechts) oder Zweiseitig?", true));
        return q;
    }

    public static AbgleichArt? Art(string t) => t.Trim().ToLowerInvariant() switch
    {
        "spiegeln" or "spiegel" or "mirror" => AbgleichArt.Spiegeln,
        "aktualisieren" or "update" or "nur neues" => AbgleichArt.Aktualisieren,
        "zweiseitig" or "beidseitig" or "two-way" => AbgleichArt.Zweiseitig,
        _ => null,
    };

    static List<string> Muster(string t) => [.. t.Split([',', ';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct(StringComparer.OrdinalIgnoreCase)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "name") && FieldKit.Text(parameters, "name").Trim().Length > 80) r.Add(new("name", "Der Name hat höchstens 80 Zeichen.", true));
        if (FieldKit.Has(parameters, "art") && Art(FieldKit.Text(parameters, "art")) is null) r.Add(new("art", "Art bitte „spiegeln“, „aktualisieren“ oder „zweiseitig“.", true));
        var m = Muster(FieldKit.Text(parameters, "ausschliessen"));
        if (m.Count > DateiFilter.MaxMuster) r.Add(new("ausschliessen", $"Höchstens {DateiFilter.MaxMuster} Muster.", true));
        foreach (var x in m) if (DateiFilter.MusterProblem(x) is { } p) r.Add(new("ausschliessen", p, true));
        return r;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var b = new AbgleichBuch(); var p = Abgleich.NeuesPaar(b);
        p.Name = FieldKit.Text(call.Parameters, "name").Trim();
        p.Art = Art(FieldKit.Text(call.Parameters, "art")) ?? throw new ArgumentException("Art unbekannt.");
        if (FieldKit.Text(call.Parameters, "ablage").Trim().ToLowerInvariant().StartsWith("version", StringComparison.Ordinal)) p.Ablage = AbgleichAblage.Versionsordner;
        foreach (var m in Muster(FieldKit.Text(call.Parameters, "ausschliessen"))) if (!p.Ausschliessen.Contains(m, StringComparer.OrdinalIgnoreCase)) p.Ausschliessen.Add(m);
        var json = Abgleich.ProfileJson(b);
        var (neu, ab) = Abgleich.ProfileEinlesen(json); // Gegenprobe: genau dieses Profil muss das Studio wieder einlesen können
        var ok = neu.Count == 1 && ab.Count == 0;
        var qa = new QaResult(ActionId, ok, ok ? "Profil lässt sich im Studio einlesen." : "Profil ließe sich nicht einlesen: " + string.Join(" ", ab), null, $"{Abgleich.ArtName(p.Art)}, {p.Ausschliessen.Count} Ausschlussmuster", "Abgleich.ProfileEinlesen");
        return FieldKit.Save(call, FieldKit.Slot("abgleich", call.Version, "abgleich-profil.json"), json, $"Ordnerpaar „{p.Name}“ ({Abgleich.ArtName(p.Art)})", qa,
            ["Ohne Ordner: im Studio „Dateien synchronisieren“ über „Profile einlesen“ übernehmen und dort links und rechts wählen.", "Abgeglichen wird erst nach Vergleich, Plan und deinem Ja im Studio."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Abgleichen geht nur im Studio – nach Vorschau und Ja.");
}

/// <summary>T-0821c STUDIO-BACKUP-01 „Sicherung &amp; Wiederherstellen“ (Auftrag außerhalb des Studios): Aufbewahrung durchrechnen – welche Stände nach
/// einem Jahr bei gegebenem Rhythmus und den Regeln (letzte N, je Tag, je Monat) bleiben. Rechnet mit derselben Regel wie das Studio; gesichert wird nichts.</summary>
public sealed class SicherungAufbewahrungAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-BACKUP-01";
    public string ActionId => "sicherung.aufbewahrung";
    public string Label => "Aufbewahrung durchrechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0821c_Sichern.Adapter_aufbewahrung";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["rhythmus", "letzte"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "rhythmus")) q.Add(new("rhythmus", "rhythmus", "Wie oft sicherst du – alle wie viele Tage (1 = täglich, 7 = wöchentlich)?", true));
        if (!FieldKit.Has(parameters, "letzte")) q.Add(new("letzte", "letzte", "Wie viele letzte Stände sollen immer bleiben?", true));
        return q;
    }

    static bool Zahl(IReadOnlyDictionary<string, string> p, string k, int min, int max, int vor, out int n)
    {
        var t = FieldKit.Text(p, k).Trim();
        if (t.Length == 0) { n = vor; return true; }
        return int.TryParse(t.Split(' ')[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) && n >= min && n <= max;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "rhythmus") && !Zahl(parameters, "rhythmus", 1, 90, 7, out _)) r.Add(new("rhythmus", "Rhythmus bitte als Tage zwischen 1 und 90.", true));
        if (FieldKit.Has(parameters, "letzte") && !Zahl(parameters, "letzte", 1, 999, 5, out _)) r.Add(new("letzte", "Letzte Stände: 1 bis 999.", true));
        if (!Zahl(parameters, "tage", 0, 365, 7, out _)) r.Add(new("tage", "Je Tag behalten: 0 bis 365.", true));
        if (!Zahl(parameters, "monate", 0, 120, 6, out _)) r.Add(new("monate", "Je Monat behalten: 0 bis 120.", true));
        return r;
    }

    /// <summary>Simuliert ein Jahr: alle <paramref name="rhythmus"/> Tage ein Stand um 20:00 Uhr Ortszeit, nach jedem Stand wird aufgeräumt.</summary>
    public static List<SicherStand> Simulieren(SicherAuftrag a, int rhythmus, DateTimeOffset start, int tage = 365)
    {
        var staende = new List<SicherStand>();
        for (var t = 0; t <= tage; t += rhythmus)
        {
            var lokal = TimeZoneInfo.ConvertTime(start, Zeit.Zone()).Date.AddDays(t).AddHours(20);
            var zeit = new DateTimeOffset(lokal, Zeit.Zone().GetUtcOffset(lokal)).ToUniversalTime();
            staende.Add(new SicherStand("stand-" + zeit.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "Z.zip", StandArt.Zip, zeit, 0));
            var weg = Sicherung.Aussortieren(a, staende).Select(s => s.Pfad).ToHashSet();
            staende.RemoveAll(s => weg.Contains(s.Pfad));
        }
        return [.. staende.OrderByDescending(s => s.Zeit)];
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        Zahl(call.Parameters, "rhythmus", 1, 90, 7, out var rh); Zahl(call.Parameters, "letzte", 1, 999, 5, out var le);
        Zahl(call.Parameters, "tage", 0, 365, 7, out var ta); Zahl(call.Parameters, "monate", 0, 120, 6, out var mo);
        var a = new SicherAuftrag { Name = "Rechnung", BehaltenLetzte = le, BehaltenTage = ta, BehaltenMonate = mo };
        var bleiben = Simulieren(a, rh, DateTimeOffset.Now);
        var sb = new StringBuilder();
        sb.AppendLine("# Aufbewahrung durchgerechnet").AppendLine();
        sb.AppendLine($"Sicherung alle {rh} Tag(e); es bleiben die letzten {le} Stände, je Tag der neueste der letzten {ta} Tage und je Monat der neueste der letzten {mo} Monate. Der neueste Stand bleibt immer.").AppendLine();
        sb.AppendLine($"Nach einem Jahr liegen **{bleiben.Count} Stände** auf dem Ziel:").AppendLine();
        foreach (var s in bleiben) sb.AppendLine("- " + Zeit.Text(s.Zeit));
        sb.AppendLine().AppendLine("Platzbedarf: ungefähr Anzahl der Stände × Größe eines Stands (ZIP spart je nach Dateiart etwas). Gesichert wurde nichts – das geht nur im Studio „Sicherung & Wiederherstellen“.");
        var ok = bleiben.Count >= 1 && bleiben.Count >= Math.Min(le, 365 / rh + 1);
        var qa = new QaResult(ActionId, ok, ok ? $"{bleiben.Count} Stände bleiben, der neueste ist dabei." : "Die Rechnung ergibt weniger Stände als die Regel „letzte N“ verlangt.", null, $"{bleiben.Count} Stände nach einem Jahr", "Sicherung.Aussortieren");
        return FieldKit.Save(call, FieldKit.Slot("sicherung", call.Version, "aufbewahrung.md"), sb.ToString(), $"{bleiben.Count} Stände nach einem Jahr", qa,
            ["Gerechnet mit festen Zeitpunkten (20:00 Uhr) – echte Stände können abweichen.", "Gesichert wird nur im Studio, nach deinem Klick auf „Jetzt sichern“."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Gesichert wird nur im Studio.");
}
