using Trendo.Core.Entwickeln.Doku;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825c STUDIO-DOCS-01 „Dokumentation schreiben“ (Auftrag außerhalb des Studios): kleine Dokumentation als Webseite mit Suche.</summary>
public sealed class DokuWebseiteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-DOCS-01";
    public string ActionId => "doku.webseite";
    public string Label => "Dokumentation als Webseite erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825cDokuTests.Adapter_webseite";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["seiten"];
    public IReadOnlyList<string> OutputKinds => ["html", "css", "js"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    static List<string[]> Liste(IReadOnlyDictionary<string, string> p) => [.. FieldKit.Text(p, "seiten").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=', 2, StringSplitOptions.TrimEntries))];
    static string? Fehler(IReadOnlyDictionary<string, string> p) => Liste(p) is var l && l.Count is 0 or > 100 ? "Nenne 1 bis 100 Seiten." : l.Any(x => x.Length < 2 || x[0].Length is 0 or > 120 || x[1].Length is 0 or > 5000) ? "Schreib jede Seite so: Einrichten = Lade das Programm und starte es" : null;
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "seiten") ? [] : [new("seiten", "seiten", "Welche Seiten, z. B. Start = So beginnst du; Einrichten = Lade das Programm?", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "seiten") && Fehler(parameters) is { } f ? [new("seiten", f, true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Fehler(call.Parameters) is { } f) throw new ArgumentException(f); var b = new DkBuch { Name = "Dokumentation" }; foreach (var x in Liste(call.Parameters)) DokuPlan.Neu(b, x[0], "", x[1]); if (DokuPlan.Problem(b) is { } p) throw new ArgumentException(p); b.Aktiv = b.Seiten[0].Id; var n = DokuPlan.Pruefen(b).Count(x => x.Schwer);
        var web = DokuExport.Web(b).Select(x => (x.Pfad, Text: System.Text.Encoding.UTF8.GetString(x.Daten))).ToList(); var rest = new List<ProducedFile>(); string Ort(string x) => FieldKit.Slot("doku", call.Version, x); foreach (var (pfad, text) in web.Where(x => x.Pfad != "index.html")) { call.Projects.WriteFile(call.ProjectId, Ort(pfad), text); rest.Add(new(Ort(pfad), Path.GetExtension(pfad).TrimStart('.'), true)); }
        var r = FieldKit.Save(call, Ort("index.html"), web.First(x => x.Pfad == "index.html").Text, $"{b.Seiten.Count} Seiten", new QaResult(ActionId, n == 0, "Verweise, Bilder und leere Seiten geprüft.", null, $"{n} Fehler", "DokuPlan.Pruefen"), ["Öffne index.html. Die Dateien bleiben zusammen in ihrem Ordner und laufen ohne Internet."]); return r with { Files = [.. r.Files, .. rest] };
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Veröffentlichen macht nur die Person.");
}
