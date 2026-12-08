using Trendo.Core.Entwickeln.Browser;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825b STUDIO-BROWSEREXT-01: erklärt Rechte einer Browser-Erweiterung aus „Rechte: storage, tabs, &lt;all_urls&gt;“. Ohne KI, ohne Netz.</summary>
public sealed class ErwRechteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-BROWSEREXT-01";
    public string ActionId => "erweiterung.rechte";
    public string Label => "Rechte einer Erweiterung erklären";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825bErweiterungTests.Adapter_rechte";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["rechte"];
    public IReadOnlyList<string> OutputKinds => ["md"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "rechte") ? [] : [new("rechte", "rechte", "Welche Rechte soll ich erklären? Schreib zum Beispiel „Rechte: storage, tabs“.", true)];
    static List<string> Liste(IReadOnlyDictionary<string, string> p) => [.. FieldKit.Text(p, "rechte").Split([',', ';', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim('"', '`', '„', '“')).Where(x => x != "").Distinct()];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "rechte") && Liste(p) is var l && (l.Count is 0 or > 40 || l.Any(x => x.Length > 120)) ? [new("rechte", "Nenn 1 bis 40 Rechte, getrennt mit Komma.", true)] : [];
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Missing(call.Parameters).Count > 0) return FieldKit.Fail("Die Rechte fehlen."); if (Validate(call.Parameters) is { Count: > 0 } v) return FieldKit.Fail(v[0].Message);
        var l = Liste(call.Parameters).Select(x => (Id: x, R: ErwPruefung.Erklaer(x))).OrderByDescending(x => x.R.Ampel).ToList();
        var t = "# Rechte der Erweiterung\n\n" + string.Concat(l.Select(x => $"- **{ErwPruefung.Ampel[x.R.Ampel]}** `{x.Id.Replace('`', ' ')}`: {x.R.Darf}\n"));
        return FieldKit.Save(call, FieldKit.Slot("erweiterung-rechte", call.Version, "rechte.md"), t, "Rechte der Erweiterung", new QaResult(ActionId, true, "Aus der festen Liste in Trendo.", null, "Rechte", "ErwPruefung"), ["Eine eigene Erweiterung baust du im Studio „Browser-Erweiterungen“."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier gibt es nichts auszulösen.");
}
