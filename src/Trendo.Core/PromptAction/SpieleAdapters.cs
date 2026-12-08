using Trendo.Core.Business;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.Core.PromptAction;

/// <summary>T-0824a STUDIO-PIXELGAME-01: fertiges Pixel-Spiel als eine HTML-Datei aus „Vorlage: abenteuer“ und optional „Titel: …“. Ohne KI, ohne Netz.</summary>
public sealed class PixelSpielAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-PIXELGAME-01";
    public string ActionId => "pixel.spiel";
    public string Label => "Pixel-Spiel als HTML-Datei";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824aPixelTests.Adapter_spiel";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["vorlage"];
    public IReadOnlyList<string> OutputKinds => ["html"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "vorlage") ? [] : [new("vorlage", "vorlage", "Welche Art Spiel? Schreib „Vorlage: huepfen“, „Vorlage: abenteuer“ oder „Vorlage: weltraum“.", true)];

    static PixelSpiel Spiel(IReadOnlyDictionary<string, string> p)
    {
        var v = FieldKit.Text(p, "vorlage").ToLowerInvariant().Replace("ü", "ue");
        if (v is not ("huepfen" or "abenteuer" or "weltraum")) throw new ArgumentException("Es gibt die Vorlagen huepfen, abenteuer und weltraum.");
        var s = PixelVorlagen.Neu(v, BizJson.NewId("px")); if (FieldKit.Has(p, "titel")) s.Name = FieldKit.Text(p, "titel");
        return s.Problem() is { } g ? throw new ArgumentException(g) : s;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        if (!FieldKit.Has(p, "vorlage")) return [];
        try { Spiel(p); return []; } catch (ArgumentException ex) { return [new("vorlage", ex.Message, true)]; }
    }
    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var s = Spiel(call.Parameters); var qa = new QaResult(ActionId, true, $"{s.Level.Count} Level, {s.Regeln.Count} Regeln, Daten geprüft.", null, s.Name, "PixelSpiel");
            return FieldKit.Save(call, FieldKit.Slot("pixel-spiel", call.Version, "spiel.html"), PixelExport.Html(s), $"Pixel-Spiel „{s.Name}“", qa, ["Umbauen kannst du das Spiel im Studio „Pixel-Spiele“."]);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo veröffentlicht keine Spiele.");
}
