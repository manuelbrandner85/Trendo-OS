using System.Globalization;
using System.Text;
using Trendo.Core.Business;
using Trendo.Core.Haus;
using Trendo.Core.Sys.Geraete;

namespace Trendo.Core.PromptAction;

/// <summary>T-0823a: gemeinsamer Teil der Fachaktionen „Haus &amp; Netz“. Schreibt genau eine Datei ins Projekt, ohne Netz und ohne Geräte.</summary>
public abstract class HausAdapter(string studio, string aktion, string label, string art, string[] pflicht, string frage) : IStudioActionAdapter
{
    public string StudioId => studio;
    public string ActionId => aktion;
    public string Label => label;
    public SideEffectClass Effect => SideEffectClass.None;
    public CapabilityLevel DeclaredLevel => CapabilityLevel.Partial;
    public string Evidence => "T0823a_Haus";
    public bool CanPerformSideEffect => false;
    public IReadOnlyList<string> RequiredFields => pflicht;
    public IReadOnlyList<string> OutputKinds => [art];

    public ActionDraft? TryParse(string prompt, IReadOnlyDictionary<string, string> known) => new(ActionId, FieldKit.Read(prompt, known));
    public IReadOnlyList<ClarificationQuestion> Missing(IReadOnlyDictionary<string, string> p) => pflicht.Where(f => !FieldKit.Has(p, f)).Select(f => new ClarificationQuestion(f, f, frage, true)).ToList();

    public IReadOnlyList<ValidationFinding> Validate(IReadOnlyDictionary<string, string> p)
    {
        if (Missing(p).Count > 0) return [];
        try { Bauen(p); return []; }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return [new(pflicht[0], e.Message, true)]; }
    }

    public AdapterOutcome Produce(AdapterCall call)
    {
        try { var (datei, text, titel, pruefung) = Bauen(call.Parameters); return FieldKit.Save(call, FieldKit.Slot("haus", call.Version, datei), text, titel, new QaResult(ActionId, true, pruefung, null, titel, "Trendo.Core.Haus")); }
        catch (Exception e) when (e is ArgumentException or InvalidOperationException) { return FieldKit.Fail(e.Message); }
    }

    public AdapterOutcome SideEffect(AdapterCall call) => FieldKit.Blocked("Diese Aktion schreibt nur eine Datei. Geräte schaltest du selbst im Studio.");
    protected abstract (string Datei, string Text, string Titel, string Pruefung) Bauen(IReadOnlyDictionary<string, string> p);
}

/// <summary>STUDIO-SMARTHOME-01: Ablauf für Home Assistant aus „Zeit“, „Kennung“ und „Aktion“; zurückgelesen und im Probelauf geprüft.</summary>
public sealed class HeimAblaufAdapter() : HausAdapter("STUDIO-SMARTHOME-01", "heim.ablauf", "Ablauf für Home Assistant", "yaml", ["zeit", "kennung", "aktion"], "Schreib z. B. „Zeit: 22:00“, „Kennung: light.flur“ und „Aktion: aus“, je Zeile eines.")
{
    protected override (string, string, string, string) Bauen(IReadOnlyDictionary<string, string> p)
    {
        var b = new HsBuch(); var e = FieldKit.Text(p, "kennung"); var g = Heimautomation.NeuesGeraet(b, e.Split('.')[0], e, "", e);
        var a = Heimautomation.KiAblauf(b, new Dictionary<string, string> { ["ausloeser"] = "zeit", ["wert"] = FieldKit.Text(p, "zeit"), ["dann_geraet"] = g.Entity, ["aktion"] = FieldKit.Text(p, "aktion"), ["name"] = FieldKit.Text(p, "name") });
        if (Heimautomation.Pruefen(b, a) is { Count: > 0 } f) throw new ArgumentException(f[0]);
        var yaml = HeimYaml.Schreiben(b); var z = new HsBuch(); Heimautomation.NeuesGeraet(z, g.Bereich, g.Name, "", g.Entity);
        if (HeimYaml.Lesen(z, yaml).Neu != 1 || HeimProbelauf.Laufen(z, true).Schritte.Count(s => s.Art == "aktion") != 1) throw new InvalidOperationException("Der Ablauf ließ sich nicht zurücklesen.");
        return ("ablauf.yaml", yaml, $"Ablauf {a.Name}", "YAML zurückgelesen, Probelauf schaltet genau einmal. Der Ablauf ist noch ausgeschaltet.");
    }
}

/// <summary>STUDIO-HEATING-01: überschlägige Heizlast eines Raums aus Fläche, Außentemperatur und optional Außenwand, Fenster und Baujahr.</summary>
public sealed class HeizlastAdapter() : HausAdapter("STUDIO-HEATING-01", "heizung.raumlast", "Heizlast eines Raums überschlagen", "md", ["flaeche", "aussen"], "Schreib z. B. „Fläche: 20“ und „Außen: -12“ (Auslegungstemperatur am Ort), dazu „Außenwand: 12“, „Fenster: 3“ und „Baujahr: 1975“.")
{
    protected override (string, string, string, string) Bauen(IReadOnlyDictionary<string, string> p)
    {
        var b = new HzBuch { Aussen = HausZahl.Lesen(FieldKit.Text(p, "aussen"), "Außen", -30, 10) };
        if (FieldKit.Has(p, "baujahr")) { var j = HausZahl.Ganz(FieldKit.Text(p, "baujahr"), "Baujahr", 1500, 2100); int[] bis = [1918, 1948, 1957, 1968, 1978, 1983, 1994, 2001]; b.Klasse = Array.FindIndex(bis, x => j <= x) is >= 0 and var k ? k : bis.Length; }
        var a = new Dictionary<string, string> { ["name"] = FieldKit.Has(p, "name") ? FieldKit.Text(p, "name") : "Raum", ["flaeche"] = FieldKit.Text(p, "flaeche") }; foreach (var (von, nach) in new[] { ("aussenwand", "wand"), ("fenster", "fenster"), ("hoehe", "hoehe"), ("innen", "innen") }) if (FieldKit.Has(p, von)) a[nach] = FieldKit.Text(p, von);
        var r = Heizung.KiRaum(b, a); var l = Heizung.Last(b, r);
        var sb = new StringBuilder($"# Heizlast (Überschlag): {r.Name}\n\n{HausZahl.Text(l.Summe, 0)} W bei {HausZahl.Text(b.Aussen.Value, 1)} °C außen und {HausZahl.Text(r.Innen, 1)} °C innen, Baujahr {HzTabellen.Klassen[b.Klasse]}.\n\n- Bauteile: {HausZahl.Text(l.Transmission, 0)} W\n- Lüften: {HausZahl.Text(l.Lueftung, 0)} W ({HausZahl.Text(r.Luftwechsel)} je Stunde)\n");
        foreach (var t in r.Bauteile) sb.Append($"- {t.Name}: {HausZahl.Text(t.Flaeche)} m², U {HausZahl.Text(t.U)} W/m²K\n");
        sb.Append("\nQuellen:\n"); foreach (var q in HzTabellen.Quellen) sb.Append($"- {q.Was}: {q.Wert}. {q.Quelle} ({q.Stand}).\n"); sb.Append('\n').Append(Heizung.Hinweis).Append('\n');
        return ("heizlast.md", sb.ToString(), $"Heizlast {r.Name}: {HausZahl.Text(l.Summe, 0)} W", $"{HausZahl.Text(l.Transmission, 0)} W + {HausZahl.Text(l.Lueftung, 0)} W = {HausZahl.Text(l.Summe, 0)} W");
    }
}

/// <summary>STUDIO-NETPLAN-01: ein IPv4- oder IPv6-Netz in gleich große Teile zerlegen (CSV, höchstens 256 Zeilen).</summary>
public sealed class SubnetzAdapter() : HausAdapter("STUDIO-NETPLAN-01", "netz.teilen", "Netz in Teilnetze zerlegen", "csv", ["netz", "praefix"], "Schreib z. B. „Netz: 192.168.10.0/24“ und „Präfix: 26“, je Zeile eines.")
{
    protected override (string, string, string, string) Bauen(IReadOnlyDictionary<string, string> p)
    {
        var n = IpNetz.Lesen(FieldKit.Text(p, "netz")); var (teile, gesamt) = n.Teilen(HausZahl.Ganz(FieldKit.Text(p, "praefix").TrimStart('/'), "Präfix", 0, 128)); var sb = new StringBuilder("Netz;Maske;Erste Adresse;Letzte Adresse;Nutzbar\r\n");
        foreach (var t in teile) sb.Append(CultureInfo.InvariantCulture, $"{ExportZelle.Csv(t.ToString())};{ExportZelle.Csv(t.Maske)};{ExportZelle.Csv(IpNetz.Text(t.Erste, t.V6))};{ExportZelle.Csv(IpNetz.Text(t.Letzte, t.V6))};{ExportZelle.Csv(IpNetz.Zahl(t.Nutzbar))}\r\n");
        return ("teilnetze.csv", sb.ToString(), $"{n}: {IpNetz.Zahl(gesamt)} Teilnetze", $"{teile.Count} von {IpNetz.Zahl(gesamt)} Teilnetzen in der Datei");
    }
}
