using Trendo.Core.Business;
using Trendo.Core.DreiD;

namespace Trendo.Core.PromptAction;

/// <summary>T-0824b STUDIO-MATERIAL-01: nahtlose PBR-Karten (PNG im ZIP, 1024 px) aus „Art: ziegel“, wahlweise „Farbe: #8E5644“ und „Kachel: 200“ in cm. Ohne KI, ohne Netz.</summary>
public sealed class MaterialKartenAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-MATERIAL-01";
    public string ActionId => "material.karten";
    public string Label => "Materialkarten erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824b_Material.Adapter_karten";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["art"];
    public IReadOnlyList<string> OutputKinds => ["zip"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "art") ? [] : [new("art", "art", "Welches Material? Schreib „Art: “ und eines davon: " + string.Join(", ", MaterialKern.Arten.Where(a => MaterialKern.IstGrund(a.Id)).Select(a => a.Id)) + ".", true)];

    static MatProjekt Projekt(IReadOnlyDictionary<string, string> p)
    {
        var art = FieldKit.Text(p, "art").Trim().ToLowerInvariant(); if (!MaterialKern.Arten.Any(a => a.Id == art && MaterialKern.IstGrund(art))) throw new ArgumentException($"Das Material „{art}“ gibt es nicht. Möglich sind: {string.Join(", ", MaterialKern.Arten.Where(a => MaterialKern.IstGrund(a.Id)).Select(a => a.Id))}.");
        var m = new MatProjekt { Px = 1024, Cm = art == "stoff" ? 5 : art is "ziegel" or "holz" ? 200 : 50 }; if (FieldKit.Has(p, "kachel")) m.Cm = BizJson.TryBetrag(FieldKit.Text(p, "kachel").Replace("cm", "").Trim(), out var v) ? (double)v : throw new ArgumentException("Kachel: bitte eine Zahl in Zentimetern.");
        MaterialKern.Anfuegen(m, art, FieldKit.Has(p, "farbe") ? FieldKit.Text(p, "farbe").Trim() : null); m.Name = MaterialKern.Art(art).Name; return MaterialKern.Problem(m) is { } g ? throw new ArgumentException(g) : m;
    }

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        if (!FieldKit.Has(p, "art")) return []; try { Projekt(p); return []; } catch (ArgumentException ex) { return [new("art", ex.Message, true)]; }
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var m = Projekt(call.Parameters); var k = MaterialRechner.Rechnen(m, m.Px); var f = MaterialRechner.Pruefen(k).Where(x => x.Gut == false).ToList();
            return DreiDAusgabe.Bytes(call, FieldKit.Slot("material", call.Version, MaterialAusgabe.Name(m) + ".zip"), MaterialAusgabe.PngSatz(m, k), $"Material {m.Name}, {m.Cm:0.#} cm", new(ActionId, f.Count == 0, f.Count == 0 ? "Nahtlos, Farben, Rauheit, Metall und Normalen geprüft." : f[0].Text, "cm", m.Name, "MaterialRechner"), []);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet oder veröffentlicht.");
}

/// <summary>T-0824b STUDIO-CHARACTER-01: Beispielfigur mit einer Bewegung als GLB aus „Art: gehen“, wahlweise „Wert: 1,4“ (Tempo in m/s, Sitz- oder Sprunghöhe in m). Ohne KI, ohne Netz.</summary>
public sealed class FigurBewegungAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-CHARACTER-01";
    public string ActionId => "figur.bewegung";
    public string Label => "Figur mit Bewegung erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824b_Figur.Adapter_bewegung";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["art"];
    public IReadOnlyList<string> OutputKinds => ["glb"];
    static readonly Lazy<FigurDatei> Figur = new(() => new(FigurPlan.Beispiel));

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "art") ? [] : [new("art", "art", "Welche Bewegung? Schreib „Art: “ und eines davon: " + string.Join(", ", Bewegungen.Arten.Select(a => a.Id)) + ".", true)];
    static FigurProjekt Projekt(IReadOnlyDictionary<string, string> p)
    {
        var art = FieldKit.Text(p, "art").Trim().ToLowerInvariant(); if (Bewegungen.Arten.All(a => a.Id != art)) throw new ArgumentException($"Die Bewegung „{art}“ gibt es nicht. Möglich sind: {string.Join(", ", Bewegungen.Arten.Select(a => a.Id))}."); double? w = null;
        if (FieldKit.Has(p, "wert")) w = BizJson.TryBetrag(FieldKit.Text(p, "wert").Replace("m/s", "").Replace("m", "").Trim(), out var v) ? (double)v : throw new ArgumentException("Wert: bitte eine Zahl."); var f = new FigurProjekt(); f.Name = FigurPlan.Anfuegen(f, art, w).Name; return f;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) { if (!FieldKit.Has(p, "art")) return []; try { Projekt(p); return []; } catch (ArgumentException ex) { return [new("art", ex.Message, true)]; } }
    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var p = Projekt(call.Parameters); var f = Figur.Value; var a = FigurPlan.Rechnen(p.Bewegungen[0], f.S, _ => throw new InvalidOperationException("Es gibt keine eingelesene Datei.")); var m = Bewegungen.Messen(f.S, a); var ok = m.FuesseFest && m.UeberGrenze == 0;
            return DreiDAusgabe.Bytes(call, FieldKit.Slot("figur", call.Version, FigurPlan.Dateiname(p) + ".glb"), f.Glb([a], false), $"Figur, {p.Name}, {a.Dauer:0.0} s", new(ActionId, ok, ok ? "Füße stehen fest, alle Gelenke im möglichen Bereich." : "Die Bewegung besteht die Messung nicht.", "s", p.Name, "Bewegungen"), []);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet oder veröffentlicht.");
}

static class DreiDAusgabe
{
    /// <summary>Wie FieldKit.Save, aber für Binärdateien: schreiben, zurücklesen, vergleichen.</summary>
    public static AdapterOutcome Bytes(AdapterCall call, string relative, byte[] b, string preview, QaResult qa, IReadOnlyList<string> warnings)
    {
        var f = call.Projects.ResolveInProject(call.ProjectId, relative); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, b); var ok = File.ReadAllBytes(f).AsSpan().SequenceEqual(b); var gut = qa.Passed && ok;
        var c = qa with { Passed = gut, Detail = ok ? qa.Detail : "Die Datei stimmt nach dem Lesen nicht." }; return new(true, [new ProducedFile(relative, Path.GetExtension(relative).TrimStart('.'), true)], [c], preview, warnings, gut ? [] : [c.Detail], null);
    }
}

/// <summary>T-0824b STUDIO-ARCHTOUR-01: Rundgang als eine HTML-Datei aus „Haus: wohnung“ oder „Haus: haus“, wahlweise „Uhr: 15“. Ohne KI, ohne Netz.</summary>
public sealed class RundgangHtmlAdapter : IStudioActionAdapter
{
    public string StudioId => "STUDIO-ARCHTOUR-01";
    public string ActionId => "rundgang.html";
    public string Label => "Rundgang für den Browser erzeugen";
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0824b_Rundgang.Adapter_html";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => ["haus"];
    public IReadOnlyList<string> OutputKinds => ["html"];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => FieldKit.Has(p, "haus") ? [] : [new("haus", "haus", "Welches Beispiel? Schreib „Haus: wohnung“ oder „Haus: haus“.", true)];
    static RgProjekt Projekt(IReadOnlyDictionary<string, string> p)
    {
        var v = FieldKit.Text(p, "haus").Trim().ToLowerInvariant(); if (Rundgang.Vorlagen.All(x => x.Id != v)) throw new ArgumentException($"Das Beispiel „{v}“ gibt es nicht. Möglich sind: {string.Join(", ", Rundgang.Vorlagen.Select(x => x.Id))}."); var r = Rundgang.Vorlage(v); Rundgang.PlanAendern(r.Plan, g => g.Items.RemoveAll(i => i.Type != "treppe"));
        if (FieldKit.Has(p, "uhr")) r.Uhr = BizJson.TryBetrag(FieldKit.Text(p, "uhr").Replace("Uhr", "", StringComparison.OrdinalIgnoreCase).Trim(), out var u) ? (double)u : throw new ArgumentException("Uhr: bitte eine Zahl von 0 bis 23."); return Rundgang.Problem(r) is { } f ? throw new ArgumentException(f) : r;
    }
    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p) { if (!FieldKit.Has(p, "haus")) return []; try { Projekt(p); return []; } catch (ArgumentException ex) { return [new(ex.Message.StartsWith("Das Beispiel", StringComparison.Ordinal) ? "haus" : "uhr", ex.Message, true)]; } }
    public AdapterOutcome Produce(AdapterCall call)
    {
        try
        {
            var p = Projekt(call.Parameters); var h = new RgHaus(p, _ => []); var s = RundgangAusgabe.Html(h); var ok = !s.Contains("://", StringComparison.Ordinal) && h.Raeume.Count > 0; return DreiDAusgabe.Bytes(call, FieldKit.Slot("rundgang", call.Version, Rundgang.Dateiname(p) + ".html"), new System.Text.UTF8Encoding(false).GetBytes(s), $"Rundgang, {h.Raeume.Count} Räume, unmöbliert", new(ActionId, ok, ok ? "Eine Datei, lädt nichts aus dem Internet nach." : "Der Rundgang besteht die Prüfung nicht.", "", p.Name, "Rundgang"), []);
        }
        catch (ArgumentException ex) { return FieldKit.Fail(ex.Message); }
    }
    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Es wird nichts gesendet oder veröffentlicht.");
}
