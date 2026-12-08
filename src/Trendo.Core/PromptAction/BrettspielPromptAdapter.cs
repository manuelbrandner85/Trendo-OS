using System.Globalization;
using System.Text;
using Trendo.Core.Spiele.Brett;

namespace Trendo.Core.PromptAction;

/// <summary>T-0824c STUDIO-BOARDGAME-01 „Brettspiele entwerfen“ (Auftrag außerhalb des Studios): genaue Chance, mit einem Wurf mindestens eine Zahl zu erreichen.</summary>
public sealed class BrettWuerfelAdapter : IStudioActionAdapter
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public string StudioId => "STUDIO-BOARDGAME-01";
    public string ActionId => "brettspiel.wuerfelchance";
    public string Label => "Würfelchance berechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824c_Brett.Adapter_wuerfel";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["wuerfel", "mindestens"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    static bool Zahl(IReadOnlyDictionary<string, string> p, out int v) => int.TryParse(FieldKit.Text(p, "mindestens").Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v) && v is >= -10000 and <= 10000;

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "wuerfel")) q.Add(new("wuerfel", "wuerfel", "Welche Würfel, z. B. 2W6 oder 4W6b3 (beste drei)?", true));
        if (!FieldKit.Has(parameters, "mindestens")) q.Add(new("mindestens", "mindestens", "Welche Zahl soll mindestens fallen?", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "wuerfel") && Wuerfel.Problem(FieldKit.Text(parameters, "wuerfel")) is { } p) r.Add(new("wuerfel", p, true));
        if (FieldKit.Has(parameters, "mindestens") && !Zahl(parameters, out _)) r.Add(new("mindestens", "Mindestens bitte als ganze Zahl eintragen.", true));
        return r;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var w = FieldKit.Text(call.Parameters, "wuerfel").Trim(); if (!Zahl(call.Parameters, out var min)) throw new ArgumentException("Die Zahl fehlt.");
        var v = Wuerfel.Lesen(w).Rechnen(); var gut = v.Anzahl.Where(x => x.Key >= min).Aggregate(System.Numerics.BigInteger.Zero, (a, x) => a + x.Value); var p = (v.Mindestens(min) * 100).ToString("0.00", De);
        var text = new StringBuilder().AppendLine($"# {w}: mindestens {min}").AppendLine().AppendLine($"**{p} %**").AppendLine()
            .AppendLine($"- Gezählt: {gut.ToString("N0", De)} von {v.Alle.ToString("N0", De)} gleich wahrscheinlichen Würfen").AppendLine($"- Mittelwert {v.Mittel.ToString("0.00", De)}, Streuung {v.Streuung.ToString("0.00", De)}").ToString();
        return FieldKit.Save(call, FieldKit.Slot("brettspiel", call.Version, "wuerfelchance.md"), text, $"{p} %", new QaResult(ActionId, true, "Alle Würfe gezählt.", null, $"{gut} von {v.Alle}", "Wuerfel.Rechnen"), ["Plan, Karten, Testpartie und Druckbogen gibt es im Studio „Brettspiele entwerfen“."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier wird nur gerechnet.");
}
