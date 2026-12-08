using Trendo.Core.Entwickeln.Chatbot;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825c STUDIO-CHATBOT-01 „Chatbots bauen“ (Auftrag außerhalb des Studios): kleiner Antwort-Bot als Seite ohne Internet.</summary>
public sealed class ChatbotSeiteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-CHATBOT-01";
    public string ActionId => "chatbot.seite";
    public string Label => "Antwort-Bot als Webseite erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825cChatbotTests.Adapter_seite";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["wissen"];
    public IReadOnlyList<string> OutputKinds => ["html"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    static List<string[]> Liste(IReadOnlyDictionary<string, string> p) => [.. FieldKit.Text(p, "wissen").Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=', 2, StringSplitOptions.TrimEntries))];
    static string? Fehler(IReadOnlyDictionary<string, string> p) => Liste(p) is var l && l.Count is 0 or > 100 ? "Nenne 1 bis 100 Antworten." : l.Any(x => x.Length < 2 || x[0].Length is 0 or > 120 || x[1].Length is 0 or > 5000) ? "Schreib jede Antwort so: Öffnungszeiten = Montag bis Freitag 9 bis 18 Uhr" : null;
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "wissen") ? [] : [new("wissen", "wissen", "Was soll der Bot wissen, z. B. Öffnungszeiten = 9 bis 18 Uhr; Preis = 12 Euro?", true)];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters) => FieldKit.Has(parameters, "wissen") && Fehler(parameters) is { } f ? [new("wissen", f, true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Fehler(call.Parameters) is { } f) throw new ArgumentException(f); var b = new CbBuch(); ChatbotPlan.Neu(b, "wissen"); foreach (var x in Liste(call.Parameters)) ChatbotPlan.NeuText(b, x[0], x[1]);
        var schlecht = b.Wissen.Count(w => ChatbotSuche.Suchen(ChatbotSuche.Stuecke(b), w.Titel, b.Schwelle) is null); return FieldKit.Save(call, FieldKit.Slot("chatbot", call.Version, "chatbot.html"), ChatbotGespraech.Seite(b), $"{b.Wissen.Count} Antworten", new QaResult(ActionId, schlecht == 0, "Jede Überschrift als Frage gestellt.", null, $"{schlecht} ohne Treffer", "ChatbotSuche.Suchen"), ["Läuft ohne Internet. Gesprächsplan und Übergabe an einen Menschen baust du im Studio „Chatbots bauen“."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Veröffentlichen macht nur die Person.");
}
