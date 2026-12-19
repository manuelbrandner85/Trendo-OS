using System.Text;
using Trendo.Core.Kreativ;

namespace Trendo.Core.PromptAction;

/// <summary>T-0834 STUDIO-AIPODCAST-01 „KI-Podcast (Wondercraft)“ (Auftrag außerhalb des Studios): plant eine Podcast-Reihe und schreibt je Folge den
/// deutschen Text zum Einfügen auf der kostenlosen Wondercraft-Seite, dazu die Checkliste. Die Seite öffnen, Folgen erzeugen und herunterladen macht nur
/// die Person selbst im Studio.</summary>
public sealed class KiPodcastTexteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-AIPODCAST-01";
    public string ActionId => "kipodcast.einfuegetexte";
    public string Label => "Podcast-Reihe planen (Texte für Wondercraft)";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0834KiPodcastTests.Adapter_einfuegetexte";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["themen"];
    public IReadOnlyList<string> OutputKinds => ["txt"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    static List<string> Themen(IReadOnlyDictionary<string, string> p) =>
        [.. FieldKit.Text(p, "themen").Split([';', '\n', '|'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(t => t.Length > 0)];

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters) =>
        Themen(parameters).Count > 0 ? [] : [new("themen", "text", "Welche Themen sollen die Folgen haben? Schreib „Themen: Erstes; Zweites; Drittes“.", true)];

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var t = Themen(parameters); var f = new List<ValidationFinding>();
        if (t.Count > WondercraftReihe.MaxFolgen) f.Add(new("themen", $"Höchstens {WondercraftReihe.MaxFolgen} Folgen.", true));
        if (t.Any(x => x.Length > WondercraftReihe.MaxThema)) f.Add(new("themen", $"Ein Thema hat höchstens {WondercraftReihe.MaxThema} Zeichen.", true));
        if (FieldKit.Text(parameters, "titel").Length > WondercraftReihe.MaxTitel) f.Add(new("titel", $"Der Titel hat höchstens {WondercraftReihe.MaxTitel} Zeichen.", true));
        return f;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var titel = FieldKit.Text(call.Parameters, "titel"); var themen = Themen(call.Parameters);
        var minuten = int.TryParse(FieldKit.Text(call.Parameters, "minuten"), out var m) ? m : 5;
        var r = WondercraftReihe.NeueReihe(titel, Math.Max(1, themen.Count), minuten);
        for (var i = 0; i < themen.Count; i++) WondercraftReihe.Thema(r, i + 1, themen[i]);
        var sb = new StringBuilder().Append(titel.Length > 0 ? titel : "Podcast-Reihe").Append("\n\n");
        foreach (var f in WondercraftReihe.Folgen(r)) sb.Append($"Folge {f.Nr}: {f.Thema}\n{WondercraftReihe.Text(r, f.Nr)}\n\n");
        sb.Append("Checkliste je Folge:\n");
        for (var k = 0; k < WondercraftReihe.Checkliste.Length; k++) sb.Append($"{k + 1}. {WondercraftReihe.Checkliste[k]}\n");
        sb.Append('\n').Append(WondercraftReihe.LaengeEhrlich).Append('\n').Append(WondercraftReihe.KontoHinweis).Append('\n').Append(WondercraftReihe.BedingungenHinweis).Append('\n');
        var qa = new QaResult(ActionId, themen.Count > 0, $"{themen.Count} Folge(n) mit Einfügetext.", null, titel, "WondercraftReihe");
        return FieldKit.Save(call, FieldKit.Slot("kipodcast", call.Version, "einfuegetexte.txt"), sb.ToString(), titel.Length > 0 ? titel : "Podcast-Reihe", qa,
            ["Im Studio „KI-Podcast (Wondercraft)“ öffnest du die Seite selbst und übernimmst die fertigen MP3."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Die Wondercraft-Seite bedient nur die Person im Studio.");
}
