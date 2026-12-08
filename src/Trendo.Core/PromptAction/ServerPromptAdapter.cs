using Trendo.Core.Entwickeln.Server;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825c STUDIO-SERVER-01 „Server &amp; Container“ (Auftrag außerhalb des Studios): Compose-Datei aus Bausteinen. Gestartet wird nichts.</summary>
public sealed class ServerComposeAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-SERVER-01";
    public string ActionId => "server.compose";
    public string Label => "Compose-Datei erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825cServerTests.Adapter_compose";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["bausteine"];
    public IReadOnlyList<string> OutputKinds => ["yaml"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    static List<string> Liste(IReadOnlyDictionary<string, string> p) => [.. FieldKit.Text(p, "bausteine").ToLowerInvariant().Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
    static string? Fehler(IReadOnlyDictionary<string, string> p) { var l = Liste(p); return l.Count is 0 or > 20 ? "Nenne 1 bis 20 Bausteine." : l.FirstOrDefault(x => ServerPlan.Arten.All(a => a.Id != x)) is { } u ? $"„{u}“ ist kein Baustein. Erlaubt sind {string.Join(", ", ServerPlan.Arten.Select(a => a.Id))}." : null; }
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "bausteine") ? [] : [new("bausteine", "bausteine", "Welche Bausteine, z. B. web, node, db?", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "bausteine") && Fehler(parameters) is { } f ? [new("bausteine", f, true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Fehler(call.Parameters) is { } f) throw new ArgumentException(f); var b = new SvBuch(); foreach (var a in Liste(call.Parameters).OrderBy(x => x is "db" or "mariadb" or "speicher" ? 0 : x == "web" ? 2 : 1)) ServerPlan.Neu(b, a); var y = ServerCompose.Schreiben(b); var funde = ServerPlan.Pruefen(b);
        return FieldKit.Save(call, FieldKit.Slot("server", call.Version, "compose.yaml"), y, $"{b.Dienste.Count} Dienste", new QaResult(ActionId, funde.All(x => !x.Schwer), "Datei eingelesen und geprüft.", null, $"{funde.Count} Funde", "ServerPlan.Pruefen"), ["Es wurde nichts gestartet. Passwörter trägst du im Studio „Server & Container“ ein."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Dienste startet nur die Person im Studio.");
}
