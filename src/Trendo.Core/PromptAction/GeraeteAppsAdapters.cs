using System.Globalization;
using Trendo.Core.Entwickeln.Geraete;

namespace Trendo.Core.PromptAction;

/// <summary>T-0825b STUDIO-ANDROID-01: Store-Checkliste aus „Kennung: de.muster.einkauf“ und optional Name, Version, Nummer. Ohne KI, ohne Netz.</summary>
public sealed class AndroidCheckAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-ANDROID-01";
    public string ActionId => "android.checkliste";
    public string Label => "Store-Checkliste für eine App";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825bGeraeteTests.Adapter_checkliste";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["kennung"];
    public IReadOnlyList<string> OutputKinds => ["md"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "kennung") ? [] : [new("kennung", "kennung", "Welche Kennung soll die App haben? Schreib zum Beispiel „Kennung: de.muster.einkauf“.", true)];
    static AppPlan Plan(IReadOnlyDictionary<string, string> p)
    {
        var a = AppVorlagen.Neu("leer", "check"); a.Paket = FieldKit.Text(p, "kennung"); if (FieldKit.Has(p, "name")) a.Name = FieldKit.Text(p, "name"); if (FieldKit.Has(p, "version")) a.Version = FieldKit.Text(p, "version");
        return a.Problem() is { } g ? throw new ArgumentException(g) : a;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) { if (!FieldKit.Has(p, "kennung")) return []; try { Plan(p); return []; } catch (ArgumentException ex) { return [new("kennung", ex.Message, true)]; } }
    public AdapterOutcome Produce(AdapterCall call)
    {
        try { var a = Plan(call.Parameters); return FieldKit.Save(call, FieldKit.Slot("android-store", call.Version, "checkliste.md"), AppExport.Checkliste(a), $"Store-Checkliste „{a.Name}“", new QaResult(ActionId, true, "Kennung und Version geprüft.", null, a.Paket, "AppPlan"), ["Die App selbst baust du im Studio „Android-Apps“."]); }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Trendo veröffentlicht keine Apps.");
}

/// <summary>T-0825b STUDIO-TVWATCH-01: lesbare Schriftgröße auf dem Fernseher aus Abstand und Bildschirmgröße. Großbuchstaben mit 20 Bogenminuten Sehwinkel.</summary>
public sealed class TvSchriftAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-TVWATCH-01";
    public string ActionId => "tv.schriftgroesse";
    public string Label => "Schriftgröße für den Fernseher";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0825bGeraeteTests.Adapter_schrift";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["abstand", "zoll"];
    public IReadOnlyList<string> OutputKinds => ["md"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) =>
        [.. new[] { ("abstand", "Wie viele Meter sitzt du vom Fernseher weg? Schreib „Abstand: 3“."), ("zoll", "Wie groß ist der Fernseher? Schreib „Zoll: 55“.") }.Where(f => !FieldKit.Has(p, f.Item1)).Select(f => new ClarificationQuestion(f.Item1, f.Item1, f.Item2, true))];
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        var l = new List<ValidationFinding>(); if (FieldKit.Has(p, "abstand") && !(FieldKit.TryNum(p, "abstand", out var a) && a is >= 0.5 and <= 15)) l.Add(new("abstand", "Der Abstand braucht eine Zahl von 0,5 bis 15 Metern.", true));
        if (FieldKit.Has(p, "zoll") && !(FieldKit.TryNum(p, "zoll", out var z) && z is >= 15 and <= 150)) l.Add(new("zoll", "Die Größe braucht eine Zahl von 15 bis 150 Zoll.", true)); return l;
    }
    /// <summary>Höhe eines Großbuchstabens in mm und Schriftgröße auf einem Bild mit 540 dp Höhe.</summary>
    public static (double Mm, double Sp) Rechne(double meter, double zoll) { var mm = 2000 * meter * Math.Tan(10.0 / 60 * Math.PI / 180); var hoch = zoll * 25.4 * 9 / Math.Sqrt(337); return (mm, mm / hoch * 540 / 0.71); }
    public AdapterOutcome Produce(AdapterCall call)
    {
        if (Missing(call.Parameters).Count > 0) return FieldKit.Fail("Abstand und Zoll fehlen."); if (Validate(call.Parameters) is { Count: > 0 } v) return FieldKit.Fail(v[0].Message);
        FieldKit.TryNum(call.Parameters, "abstand", out var a); FieldKit.TryNum(call.Parameters, "zoll", out var z); var (mm, sp) = Rechne(a, z); var de = CultureInfo.GetCultureInfo("de-DE"); string N(double x) => x.ToString("0.#", de);
        var t = $"# Schriftgröße für den Fernseher\n\n- Abstand: {N(a)} m\n- Größe: {N(z)} Zoll\n- Großbuchstaben mindestens **{N(mm)} mm** hoch (Sehwinkel 20 Bogenminuten)\n- Schriftgröße mindestens **{Math.Ceiling(sp).ToString(de)} sp** bei 960 × 540 dp, auf einem Bild mit 1080 Zeilen {Math.Ceiling(sp * 2).ToString(de)} Bildpunkte\n\nRechenweg: 2 × Abstand × tan(10 Bogenminuten), geteilt durch die Bildhöhe von {N(z * 25.4 * 9 / Math.Sqrt(337))} mm, mal 540 dp, geteilt durch 0,71 (Anteil der Großbuchstaben an der Schriftgröße).\n";
        return FieldKit.Save(call, FieldKit.Slot("tv-schrift", call.Version, "schriftgroesse.md"), t, "Schriftgröße für den Fernseher", new QaResult(ActionId, true, "Formel mit geprüften Eingaben gerechnet.", null, "Schriftgröße", "TvSchriftAdapter"), ["Die Vorlagen im Studio „TV- & Uhr-Apps“ nehmen mindestens 21 sp."]);
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Hier gibt es nichts auszulösen.");
}
