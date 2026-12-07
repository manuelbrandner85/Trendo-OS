using Trendo.Core.Business;
using Trendo.Core.Technik.Holz;
using Trendo.Core.Technik.Mcu;

namespace Trendo.Core.PromptAction;

/// <summary>T-0823b STUDIO-MCU-01: Pinplan (CSV) aus „Teile: led, taster“ und optional „Board: esp32“. Ohne KI, ohne Netz; kein Board wird angesprochen.</summary>
public sealed class PinplanAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-MCU-01";
    public string ActionId => "mcu.pinplan";
    public string Label => "Pinplan für einen Mikrocontroller";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0823b_Mcu.Adapter_pinplan";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["teile"];
    public IReadOnlyList<string> OutputKinds => ["csv"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "teile") ? [] : [new("teile", "teile", "Welche Bauteile? Schreib z. B. „Teile: led, taster, poti“.", true)];

    static McuProjekt Projekt(IReadOnlyDictionary<string, string> p)
    {
        var r = new McuProjekt { Board = McuBoards.Von(FieldKit.Has(p, "board") ? FieldKit.Text(p, "board").ToLowerInvariant() : "uno").Id };
        foreach (var t in FieldKit.Text(p, "teile").Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)) Mcu.Hinzu(r, t.ToLowerInvariant());
        return r;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        if (!FieldKit.Has(p, "teile")) return [];
        try { Projekt(p); return []; }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return [new("teile", ex.Message, true)]; }
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var r = Projekt(call.Parameters); var b = McuBoards.Von(r.Board); var f = Mcu.Pruefen(r); var n = f.Count(x => x.Fehler);
            var qa = new QaResult(ActionId, n == 0, n == 0 ? $"{r.Teile.Count} Bauteil(e) am {b.Name}, keine Fehler." : f[0].Text, null, b.Name, "Mcu");
            return FieldKit.Save(call, FieldKit.Slot("mikrocontroller", call.Version, "pinplan.csv"), Mcu.PinCsv(r), $"Pinplan für {b.Name}", qa, [.. f.Take(5).Select(x => x.Text), "Überschlag. Das Datenblatt des Bauteils geht vor."]);
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Auf ein Board lädt nur die Person selbst im Studio „Mikrocontroller“.");
}

/// <summary>T-0823b STUDIO-WOODWORK-01: Stückliste (CSV) aus „Art: Regal“, „Breite: 800“, „Höhe: 1800“, „Tiefe: 300“ in mm, optional „Dicke“, „Böden“, „Material“. Ohne KI, ohne Netz.</summary>
public sealed class HolzStuecklisteAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-WOODWORK-01";
    public string ActionId => "holz.stueckliste";
    public string Label => "Stückliste für ein Möbel";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0823b_Holz.Adapter_stueckliste";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["art", "breite", "hoehe", "tiefe"];
    public IReadOnlyList<string> OutputKinds => ["csv"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));

    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p)
    {
        var q = new List<ClarificationQuestion>();
        if (!FieldKit.Has(p, "art")) q.Add(new("art", "art", "Was möchtest du bauen? Schreib „Art: Regal“, „Art: Tisch“ oder „Art: Kasten“.", true));
        if (!FieldKit.Has(p, "breite")) q.Add(new("breite", "breite", "Wie breit in Millimetern? Schreib z. B. „Breite: 800“.", true));
        if (!FieldKit.Has(p, "hoehe")) q.Add(new("hoehe", "hoehe", "Wie hoch in Millimetern? Schreib z. B. „Höhe: 1800“.", true));
        if (!FieldKit.Has(p, "tiefe")) q.Add(new("tiefe", "tiefe", "Wie tief in Millimetern? Schreib z. B. „Tiefe: 300“.", true));
        return q;
    }

    static HolzProjekt Projekt(IReadOnlyDictionary<string, string> p)
    {
        double Z(string k, double sonst) => !FieldKit.Has(p, k) ? sonst : BizJson.TryBetrag(FieldKit.Text(p, k).Replace("mm", "").Trim(), out var v) ? (double)v : throw new ArgumentException($"„{k}“: bitte eine Zahl in Millimetern.");
        var art = FieldKit.Text(p, "art").ToLowerInvariant(); var n = art == "regal" ? Z("boeden", 3) : 0; if (n is < 0 or > 20 || n != Math.Floor(n)) throw new ArgumentException("Böden: 0 bis 20.");
        var r = new HolzProjekt(); r.Name = Holz.Anfuegen(r, art, Z("breite", 0), Z("hoehe", 0), Z("tiefe", 0), Z("dicke", 18), (int)n, FieldKit.Text(p, "material")); return r;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        if (RequiredFields.Any(k => !FieldKit.Has(p, k))) return [];
        try { Projekt(p); return []; } catch (ArgumentException ex) { return [new("art", ex.Message, true)]; }
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var r = Projekt(call.Parameters); var plan = Saege.Rechnen(r); var f = Saege.Pruefen(r, plan);
            var qa = new QaResult(ActionId, f.Count == 0, f.Count == 0 ? $"{r.Teile.Sum(t => t.Anzahl)} Stücke, Zuschnitt auf {plan.Tafeln.Count} Platten und Leisten geprüft." : f[0], null, r.Name, "Saege");
            return FieldKit.Save(call, FieldKit.Slot("holzbau", call.Version, "stueckliste.csv"), Holz.Csv(r), $"Stückliste {r.Name}", qa, [Holz.Hinweis]);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts bestellt oder gesendet.");
}
