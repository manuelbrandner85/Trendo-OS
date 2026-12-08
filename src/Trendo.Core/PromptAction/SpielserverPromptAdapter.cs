using Trendo.Core.Entwickeln.Spielserver;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825c STUDIO-GAMESERVER-01 „Spiele-Server &amp; Bestenlisten“ (Auftrag außerhalb des Studios): Einstellungsdatei mit Bestenlisten. Gestartet wird nichts.</summary>
public sealed class SpielserverListenAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-GAMESERVER-01";
    public string ActionId => "spielserver.listen";
    public string Label => "Einstellungen für Bestenlisten erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825cSpielserverTests.Adapter_listen";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["listen"];
    public IReadOnlyList<string> OutputKinds => ["json"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    static List<string> Liste(IReadOnlyDictionary<string, string> p) => [.. FieldKit.Text(p, "listen").Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)];
    static string? Fehler(IReadOnlyDictionary<string, string> p) => Liste(p) is var l && l.Count is 0 or > 20 ? "Nenne 1 bis 20 Bestenlisten." : l.Any(x => x.Length > 40) ? "Ein Name hat höchstens 40 Zeichen." : null;
    /// <summary>Zeiten, Schläge und Züge: weniger ist besser.</summary>
    static bool Weniger(string n) => new[] { "zeit", "schläge", "züge", "versuche", "fehler" }.Any(w => n.Contains(w, StringComparison.OrdinalIgnoreCase));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "listen") ? [] : [new("listen", "listen", "Welche Bestenlisten, z. B. Punkte, Schnellste Zeit?", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "listen") && Fehler(parameters) is { } f ? [new("listen", f, true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Fehler(call.Parameters) is { } f) throw new ArgumentException(f); var b = new GsBuch(); foreach (var n in Liste(call.Parameters)) SpielserverPlan.Neu(b, n, !Weniger(n)); var problem = SpielserverPlan.Problem(b);
        return FieldKit.Save(call, FieldKit.Slot("spielserver", call.Version, "server.json"), SpielserverPlan.Einstellungen(b), $"{b.Listen.Count} Bestenlisten", new QaResult(ActionId, problem is null, "Einstellungen geprüft.", null, problem ?? "keine Funde", "SpielserverPlan.Problem"), ["Es wurde nichts gestartet. Den Server startest du im Studio „Spiele-Server & Bestenlisten“."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Den Server startet nur die Person im Studio.");
}
