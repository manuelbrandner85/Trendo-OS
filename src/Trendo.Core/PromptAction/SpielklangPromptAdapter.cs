using System.Globalization;
using System.Text;
using Trendo.Core.Spiele.Klang;

namespace Trendo.Core.PromptAction;

/// <summary>T-0824c STUDIO-GAMEAUDIO-01 „Spiel-Sound &amp; Musik“ (Auftrag außerhalb des Studios): Länge einer taktgenauen Musikschleife in Sekunden und Samples.</summary>
public sealed class SpielSchleifeAdapter : IStudioActionAdapter
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public string StudioId => "STUDIO-GAMEAUDIO-01";
    public string ActionId => "spielklang.schleife";
    public string Label => "Länge einer Musikschleife berechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824c_Klang.Adapter_schleife";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["tempo", "takte"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    static bool Zahl(IReadOnlyDictionary<string, string> p, string k, int min, int max, out int v) => int.TryParse(FieldKit.Text(p, k).Trim().Split(' ')[0], NumberStyles.None, CultureInfo.InvariantCulture, out v) && v >= min && v <= max;

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "tempo")) q.Add(new("tempo", "tempo", "Wie schnell ist die Musik in Schlägen je Minute, z. B. 120?", true));
        if (!FieldKit.Has(parameters, "takte")) q.Add(new("takte", "takte", "Wie viele 4/4-Takte hat die Schleife?", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "tempo") && !Zahl(parameters, "tempo", 40, 240, out _)) r.Add(new("tempo", "Tempo bitte als ganze Zahl von 40 bis 240.", true));
        if (FieldKit.Has(parameters, "takte") && !Zahl(parameters, "takte", 1, 64, out _)) r.Add(new("takte", "Takte bitte als ganze Zahl von 1 bis 64.", true));
        return r;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        if (!Zahl(call.Parameters, "tempo", 40, 240, out var bpm) || !Zahl(call.Parameters, "takte", 1, 64, out var takte)) throw new ArgumentException("Tempo oder Takte fehlen.");
        var n = KlangNoten.SamplesJeTakt(new KlangMusik { Bpm = bpm, Schlaege = 4 }) * takte; var s = (n / (double)SpielKlang.Rate).ToString("0.000", De);
        var text = new StringBuilder().AppendLine($"# Schleife mit {bpm} Schlägen je Minute").AppendLine().AppendLine($"**{s} Sekunden**, {n.ToString("N0", De)} Samples bei 44.100 Hz").AppendLine()
            .AppendLine($"- Rechenweg: 60 ÷ {bpm} × 4 Schläge × {(takte == 1 ? "1 Takt" : takte + " Takte")}, jeder Takt auf ganze Samples gerundet").AppendLine("- Schneid die Datei genau auf diese Länge, dann läuft die Schleife im Takt weiter.").ToString();
        return FieldKit.Save(call, FieldKit.Slot("spielklang", call.Version, "schleife.md"), text, $"{s} Sekunden", new QaResult(ActionId, true, "Länge gerechnet.", null, $"{n} Samples", "KlangNoten.SamplesJeTakt"), ["Klänge, Ereignisse und Musik nach Spiellage gibt es im Studio „Spiel-Sound & Musik“."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier wird nur gerechnet.");
}
