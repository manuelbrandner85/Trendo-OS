using System.Globalization;
using System.Text;
using Trendo.Core.Haus;

namespace Trendo.Core.PromptAction;

/// <summary>T-0823c: gemeinsame Zahlen der beiden Haus-Aufträge (Meter mit Komma oder Punkt).</summary>
static class HausFeld
{
    public static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    public static bool Meter(IReadOnlyDictionary<string, string> p, string k, double min, double max, out double cm)
    {
        var t = FieldKit.Text(p, k).Trim().Split(' ')[0].TrimEnd('m').Replace('.', ',');
        var ok = double.TryParse(t, NumberStyles.AllowDecimalPoint, De, out var v) && v >= min && v <= max; cm = v * 100; return ok;
    }
}

/// <summary>T-0823c STUDIO-GARDEN-01 „Garten planen“ (Auftrag außerhalb des Studios): wie viele Pflanzen in ein Beet passen, mit Abständen und Quelle.</summary>
public sealed class GartenBedarfAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-GARDEN-01";
    public string ActionId => "garten.bedarf";
    public string Label => "Pflanzen für ein Beet berechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0823c_Haus.Adapter_garten";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["pflanze", "breite", "laenge"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(parameters, "pflanze")) q.Add(new("pflanze", "pflanze", "Welche Pflanze, z. B. Möhre oder Tomate?", true));
        if (!FieldKit.Has(parameters, "breite")) q.Add(new("breite", "breite", "Wie breit ist das Beet in Metern?", true));
        if (!FieldKit.Has(parameters, "laenge")) q.Add(new("laenge", "laenge", "Wie lang ist das Beet in Metern?", true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        if (FieldKit.Has(parameters, "pflanze") && Garten.Finde(new(), FieldKit.Text(parameters, "pflanze")) is null) r.Add(new("pflanze", "Diese Pflanze ist nicht in der Liste. Im Studio kannst du eigene Pflanzen anlegen.", true));
        foreach (var k in new[] { "breite", "laenge" }) if (FieldKit.Has(parameters, k) && !HausFeld.Meter(parameters, k, 0.2, 200, out _)) r.Add(new(k, "Maße bitte in Metern zwischen 0,2 und 200.", true));
        return r;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        var p = Garten.Finde(new(), FieldKit.Text(call.Parameters, "pflanze")) ?? throw new ArgumentException("Pflanze unbekannt.");
        HausFeld.Meter(call.Parameters, "breite", 0.2, 200, out var b); HausFeld.Meter(call.Parameters, "laenge", 0.2, 200, out var l);
        var beet = new GartenElement { B = b, T = l }; var (n, reihen, je, _) = Garten.Anzahl(beet, p, Garten.Lang(beet)); var q = GartenKatalog.Quellen[0];
        var text = new StringBuilder().AppendLine($"# {p.Name} im Beet {Garten.Meter(b)} × {Garten.Meter(l)}").AppendLine().AppendLine($"**{Garten.Pflanzen(n)}**: {reihen} × {je}").AppendLine()
            .AppendLine($"- Reihenabstand {p.Reihe.ToString("0.#", HausFeld.De)} cm, in der Reihe {p.Abstand.ToString("0.#", HausFeld.De)} cm").AppendLine($"- Quelle: {q.Titel}, Stand: {q.Stand}").AppendLine().AppendLine(Garten.Hinweis).ToString();
        var qa = new QaResult(ActionId, n > 0, n > 0 ? "Abstände eingehalten." : "Das Beet ist für diese Pflanze zu klein.", null, Garten.Pflanzen(n), "Garten.Anzahl");
        return FieldKit.Save(call, FieldKit.Slot("garten", call.Version, "pflanzen.md"), text, $"{p.Name}: {Garten.Pflanzen(n)}", qa, ["Plan, Fruchtfolge und Kalender gibt es im Studio „Garten planen“."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier wird nur gerechnet.");
}

/// <summary>T-0823c STUDIO-RENOVATE-01 „Renovieren &amp; Material“ (Auftrag außerhalb des Studios): Wandfarbe für einen Raum mit Rechenweg.</summary>
public sealed class RenovierenFarbeAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-RENOVATE-01";
    public string ActionId => "renovieren.farbe";
    public string Label => "Wandfarbe für einen Raum berechnen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0823c_Haus.Adapter_farbe";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["laenge", "breite", "hoehe"];
    public IReadOnlyList<string> OutputKinds => ["md"];
    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> parameters)
    {
        var q = new List<ClarificationQuestion>();
        foreach (var (k, t) in new[] { ("laenge", "Wie lang ist der Raum in Metern?"), ("breite", "Wie breit ist der Raum in Metern?"), ("hoehe", "Wie hoch ist der Raum in Metern?") })
            if (!FieldKit.Has(parameters, k)) q.Add(new(k, k, t, true));
        return q;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> parameters)
    {
        var r = new List<ValidationFinding>();
        foreach (var k in new[] { "laenge", "breite", "hoehe" }) if (FieldKit.Has(parameters, k) && !HausFeld.Meter(parameters, k, k == "hoehe" ? 1 : 0.5, k == "hoehe" ? 20 : 100, out _)) r.Add(new(k, "Maße bitte in Metern (Länge und Breite 0,5 bis 100, Höhe 1 bis 20).", true));
        return r;
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        HausFeld.Meter(call.Parameters, "laenge", 0.5, 100, out var l); HausFeld.Meter(call.Parameters, "breite", 0.5, 100, out var b); HausFeld.Meter(call.Parameters, "hoehe", 1, 20, out var h);
        var buch = new RenoBuch(); var raum = Renovieren.NeuerRaum(buch, "Raum", l, b, h); raum.Arbeiten.Add(Renovieren.Neu("farbe"));
        var posten = Renovieren.Einkauf(buch).Single(); var q = Renovieren.Quellen[0]; var sb = new StringBuilder("# Wandfarbe für einen Raum\n\n");
        foreach (var z in Renovieren.Flaechen(raum).Rechenweg.Concat(Renovieren.Bedarf(raum).SelectMany(x => x.Rechenweg))) sb.Append("- ").Append(z).Append('\n');
        sb.Append($"\n**Einkaufen:** {Renovieren.PackText(posten)}\n\nQuelle: {q.Titel}. Stand: {q.Stand}.\n\n{Renovieren.Hinweis}\n");
        var inhalt = posten.Packungen.Sum(p => p.Inhalt * p.Anzahl); var ok = inhalt >= posten.Menge - 1e-6;
        var qa = new QaResult(ActionId, ok, ok ? "Die Packungen decken den Bedarf." : "Die Packungen reichen nicht.", null, $"{posten.Menge.ToString("0.#", HausFeld.De)} Liter", "Renovieren.Einkauf");
        return FieldKit.Save(call, FieldKit.Slot("renovieren", call.Version, "wandfarbe.md"), sb.ToString(), $"Wandfarbe: {posten.Menge.ToString("0.#", HausFeld.De)} Liter", qa, ["Ohne Fenster und Türen gerechnet. Die ziehst du im Studio „Renovieren & Material“ ab."]);
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier wird nur gerechnet.");
}
