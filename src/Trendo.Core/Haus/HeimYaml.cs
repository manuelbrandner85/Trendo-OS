using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Sys.Geraete;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;
using static Trendo.Core.Haus.Heimautomation;

namespace Trendo.Core.Haus;

/// <summary>T-0823a: Abläufe als Home-Assistant-YAML schreiben und lesen. Gelesen wird streng: Enthält ein Ablauf etwas, das das Studio nicht kennt (Vorlagen, Geräte-Auslöser …),
/// wird er ganz ausgelassen und gemeldet – ein halb übernommener Ablauf täte etwas anderes als das Original.</summary>
public static class HeimYaml
{
    static readonly JsonSerializerOptions O = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static string Q(string s) => JsonSerializer.Serialize(s, O);
    static string N(double v) => v.ToString("0.######", CultureInfo.InvariantCulture);
    static string Dauer(double min) { var s = (int)Math.Round(Math.Abs(min) * 60); return Q($"{(min < 0 ? "-" : "")}{s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}"); }
    static string Uhrzeit(string z) { var s = Sekunde(z)!.Value; return Q($"{s / 3600:00}:{s / 60 % 60:00}:{s % 60:00}"); }

    public static string Schreiben(HsBuch b, IEnumerable<HsAblauf>? nur = null)
    {
        var l = (nur ?? b.Ablaeufe).ToList(); if (l.Count == 0) throw new InvalidOperationException("Es gibt noch keinen Ablauf.");
        if (l.Select(a => (A: a, F: Pruefen(b, a))).FirstOrDefault(x => x.F.Count > 0) is { A: not null } k) throw new InvalidOperationException($"„{k.A.Name}“ ist noch nicht fertig: {k.F[0]}");
        var sb = new StringBuilder();
        foreach (var a in l)
        {
            sb.Append($"- id: {Q(a.HaId.Length > 0 ? a.HaId : "trendo_" + a.Id)}\n  alias: {Q(a.Name)}\n  description: {Q(a.Beschreibung)}\n");
            if (!a.Aktiv) sb.Append("  initial_state: false\n");
            void Teil(string name, List<HsBaustein> t, Func<HsBaustein, IEnumerable<string>> f) { if (t.Count == 0) { sb.Append($"  {name}: []\n"); return; } sb.Append($"  {name}:\n"); foreach (var x in t) { var z = f(x).ToList(); sb.Append("    - " + z[0] + "\n"); foreach (var y in z.Skip(1)) sb.Append("      " + y + "\n"); } }
            Teil("triggers", a.Wenn, x => Zustand(x, "trigger")); Teil("conditions", a.Und, x => Zustand(x, "condition")); Teil("actions", a.Dann, Aktion);
            sb.Append($"  mode: {a.Modus}\n");
        }
        return sb.ToString();
    }

    static IEnumerable<string> Zustand(HsBaustein x, string wort)
    {
        switch (x.Art)
        {
            case "zeit": yield return $"{wort}: time"; yield return "at: " + Uhrzeit(x.Zeit); break;
            case "sonne": yield return $"{wort}: sun"; yield return "event: " + x.Wert; if (x.Minuten != 0) yield return "offset: " + Dauer(x.Minuten); break;
            case "zustand": yield return $"{wort}: state"; yield return "entity_id: " + x.Entity; if (x.Wert.Length > 0) yield return (wort == "trigger" ? "to: " : "state: ") + Q(x.Wert); if (x.Minuten > 0) yield return "for: " + Dauer(x.Minuten); break;
            case "zahl": yield return $"{wort}: numeric_state"; yield return "entity_id: " + x.Entity; if (x.Ueber is { } u) yield return "above: " + N(u); if (x.Unter is { } o) yield return "below: " + N(o); if (x.Minuten > 0) yield return "for: " + Dauer(x.Minuten); break;
            case "uhrzeit": yield return $"{wort}: time"; if (x.Zeit.Length > 0) yield return "after: " + Uhrzeit(x.Zeit); if (x.Bis.Length > 0) yield return "before: " + Uhrzeit(x.Bis); if (x.Tage.Count > 0) yield return $"weekday: [{string.Join(", ", x.Tage)}]"; break;
        }
    }

    static IEnumerable<string> Aktion(HsBaustein x)
    {
        if (x.Art == "warten") { yield return "delay: " + Dauer(x.Minuten); yield break; }
        if (x.Art == "melden") { yield return "action: persistent_notification.create"; yield return "data:"; yield return "  message: " + Q(x.Text); yield break; }
        var (d, feld, wert) = Dienst(x); yield return "action: " + d; yield return "target:"; yield return "  entity_id: " + x.Entity;
        if (feld is not null) { yield return "data:"; yield return $"  {feld}: {N(wert!.Value)}"; }
    }

    // ---------------- Lesen ----------------

    sealed class Fremd(string was) : Exception(was);

    public static (int Neu, List<string> Hinweise) Lesen(HsBuch b, string text)
    {
        if (text.Length > 2_000_000) throw new InvalidDataException("Die Datei ist zu groß.");
        YamlNode wurzel;
        try { var y = new YamlStream(); y.Load(new StringReader(text)); wurzel = y.Documents.Count > 0 ? y.Documents[0].RootNode : throw new InvalidDataException("Die Datei ist leer."); }
        catch (YamlException e) { throw new InvalidDataException($"Das ist kein gültiges YAML (Zeile {e.Start.Line}).", e); }
        if (wurzel is YamlMappingNode m && Hol(m, "automation") is { } inner) wurzel = inner;
        var l = wurzel switch { YamlSequenceNode s => s.Children.ToList(), YamlMappingNode e => [e], _ => throw new InvalidDataException("In der Datei stehen keine Abläufe.") };
        var n = 0; var hin = new List<string>();
        for (var i = 0; i < l.Count && i < 1000; i++)
        {
            var name = l[i] is YamlMappingNode k && Hol(k, "alias") is YamlScalarNode a ? GeraeteRechte.Einzeilig(a.Value, 100) : $"Ablauf {i + 1}";
            try
            {
                var neu = Ablauf(l[i] as YamlMappingNode ?? throw new Fremd("unerwarteter Aufbau"), name);
                if (b.Ablaeufe.Any(x => x.HaId.Length > 0 && x.HaId == neu.HaId || "trendo_" + x.Id == neu.HaId)) { hin.Add($"„{name}“ gibt es schon, übersprungen."); continue; }
                var ents = neu.Wenn.Concat(neu.Und).Concat(neu.Dann).Select(x => x.Entity).Where(e => e.Length > 0).Distinct().Where(e => b.Geraete.All(g => g.Entity != e)).ToList();
                if (ents.FirstOrDefault(e => !GueltigeEntity(e)) is { } u) throw new Fremd($"ungültige Kennung {GeraeteRechte.Einzeilig(u, 60)}");
                var probe = new HsBuch { Geraete = [.. b.Geraete, .. ents.Select(e => new HsGeraet { Entity = e, Name = e })] };
                if (Pruefen(probe, neu) is { Count: > 0 } f) throw new Fremd(f[0]);
                foreach (var e in ents) NeuesGeraet(b, e.Split('.')[0], e.Split('.')[1].Replace('_', ' '), "", e);
                b.Ablaeufe.Add(neu); n++;
            }
            catch (Fremd e) { hin.Add($"„{name}“ nicht übernommen: {e.Message}"); }
            catch (ArgumentException e) { hin.Add($"„{name}“ nicht übernommen: {e.Message}"); }
        }
        return (n, hin);
    }

    static YamlNode? Hol(YamlMappingNode m, params string[] namen) => m.Children.FirstOrDefault(k => k.Key is YamlScalarNode s && namen.Contains(s.Value)).Value;
    static void Nur(YamlMappingNode m, params string[] erlaubt) { foreach (var k in m.Children.Keys) if (k is not YamlScalarNode s || !erlaubt.Contains(s.Value)) throw new Fremd($"„{GeraeteRechte.Einzeilig((k as YamlScalarNode)?.Value, 40)}“ kennt das Studio nicht"); }
    static string T(YamlNode? n, string sonst = "")
    {
        if (n is null) return sonst; if (n is not YamlScalarNode s) throw new Fremd("verschachtelter Wert");
        if (!s.Tag.IsEmpty && s.Tag.Value.StartsWith('!')) throw new Fremd("Verweis wie !secret oder !input");
        var v = s.Value ?? ""; if (v.Contains("{{") || v.Contains("{%")) throw new Fremd("enthält eine Vorlage ({{ … }})"); return v;
    }
    static List<string> Viele(YamlNode? n) => n switch { null => [], YamlSequenceNode s => s.Children.Select(c => T(c)).ToList(), _ => [.. T(n).Split(',').Select(x => x.Trim())] };
    static List<YamlMappingNode> Liste(YamlNode? n) => n switch { null => [], YamlScalarNode { Value: "" or null } => [], YamlMappingNode m => [m], YamlSequenceNode s => s.Children.Select(c => c as YamlMappingNode ?? throw new Fremd("Kurzform")).ToList(), _ => throw new Fremd("Kurzform") };
    static double? Zahl(YamlNode? n) => n is null ? null : double.TryParse(T(n), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : throw new Fremd("Grenze ist keine feste Zahl");

    static double Minuten(YamlNode? n)
    {
        if (n is null) return 0;
        if (n is YamlMappingNode m) { Nur(m, "hours", "minutes", "seconds"); return (Zahl(Hol(m, "hours")) ?? 0) * 60 + (Zahl(Hol(m, "minutes")) ?? 0) + (Zahl(Hol(m, "seconds")) ?? 0) / 60; }
        var t = T(n);
        if (Regex.Match(t, @"^([-+]?)([0-9]{1,3}):([0-5][0-9])(:([0-5][0-9]))?\z") is { Success: true } x) { int G(int i) => x.Groups[i].Success ? int.Parse(x.Groups[i].Value, CultureInfo.InvariantCulture) : 0; return (G(2) * 60 + G(3) + G(5) / 60.0) * (x.Groups[1].Value == "-" ? -1 : 1); }
        return double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && double.IsFinite(s) ? s / 60 : throw new Fremd($"Dauer „{GeraeteRechte.Einzeilig(t, 20)}“");
    }
    static string Zeit(YamlNode? n)
    {
        if (n is null) return ""; var t = T(n);
        // YAML 1.1 liest 22:00:00 ohne Anführungszeichen als Sekundenzahl
        if (int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var s) && s < 86400) return Uhr(s);
        return Sekunde(t) is { } x ? Uhr(x) : throw new Fremd($"Uhrzeit „{GeraeteRechte.Einzeilig(t, 40)}“");
    }

    static HsAblauf Ablauf(YamlMappingNode m, string name)
    {
        Nur(m, "id", "alias", "description", "mode", "initial_state", "trigger", "triggers", "condition", "conditions", "action", "actions");
        var a = new HsAblauf { Id = BizJson.NewId("ab"), Name = name, HaId = GeraeteRechte.Einzeilig(T(Hol(m, "id")), 100), Beschreibung = GeraeteRechte.Einzeilig(T(Hol(m, "description")), 400), Modus = T(Hol(m, "mode"), "single"), Aktiv = T(Hol(m, "initial_state"), "true").ToLowerInvariant() is not ("false" or "off" or "no") };
        if (Modi.All(x => x.Id != a.Modus)) throw new Fremd($"Modus „{GeraeteRechte.Einzeilig(a.Modus, 20)}“");
        foreach (var x in Liste(Hol(m, "triggers", "trigger"))) a.Wenn.AddRange(Baustein(x, true));
        foreach (var x in Liste(Hol(m, "conditions", "condition"))) a.Und.AddRange(Baustein(x, false));
        foreach (var x in Liste(Hol(m, "actions", "action"))) a.Dann.AddRange(Tun(x));
        return a;
    }
    static HsBaustein Neu(string art, string entity = "") => new() { Id = BizJson.NewId("hb"), Art = art, Entity = entity };

    static IEnumerable<HsBaustein> Baustein(YamlMappingNode m, bool wenn)
    {
        var wort = wenn ? "trigger" : "condition"; var art = T(wenn ? Hol(m, "trigger", "platform") : Hol(m, "condition")); var l = new List<HsBaustein>();
        switch (art)
        {
            case "time" when wenn: Nur(m, wort, "platform", "at", "id"); foreach (var t in Hol(m, "at") is YamlSequenceNode s ? s.Children : [Hol(m, "at") ?? throw new Fremd("Uhrzeit fehlt")]) { var x = Neu("zeit"); x.Zeit = Zeit(t); l.Add(x); } break;
            case "time": { Nur(m, wort, "after", "before", "weekday"); var x = Neu("uhrzeit"); x.Zeit = Zeit(Hol(m, "after")); x.Bis = Zeit(Hol(m, "before")); x.Tage = Viele(Hol(m, "weekday")); if (x.Tage.Any(t => !Wochentage.Contains(t))) throw new Fremd("Wochentag"); l.Add(x); break; }
            case "sun" when wenn: { Nur(m, wort, "platform", "event", "offset", "id"); var x = Neu("sonne"); x.Wert = T(Hol(m, "event")); x.Minuten = Minuten(Hol(m, "offset")); l.Add(x); break; }
            case "state": Nur(m, wenn ? [wort, "platform", "entity_id", "to", "for", "id"] : [wort, "entity_id", "state", "for"]); foreach (var e in Viele(Hol(m, "entity_id"))) { var x = Neu("zustand", e); x.Wert = T(Hol(m, wenn ? "to" : "state")); x.Minuten = Minuten(Hol(m, "for")); l.Add(x); } break;
            case "numeric_state": Nur(m, wenn ? [wort, "platform", "entity_id", "above", "below", "for", "id"] : [wort, "entity_id", "above", "below"]); foreach (var e in Viele(Hol(m, "entity_id"))) { var x = Neu("zahl", e); x.Ueber = Zahl(Hol(m, "above")); x.Unter = Zahl(Hol(m, "below")); x.Minuten = Minuten(Hol(m, "for")); l.Add(x); } break;
            default: throw new Fremd($"{(wenn ? "Auslöser" : "Bedingung")} „{GeraeteRechte.Einzeilig(art, 40)}“ kennt das Studio nicht");
        }
        return l.Count > 0 ? l : throw new Fremd("Gerät fehlt");
    }

    static IEnumerable<HsBaustein> Tun(YamlMappingNode m)
    {
        if (Hol(m, "delay") is { } d) { Nur(m, "delay"); var w = Neu("warten"); w.Minuten = Minuten(d); return [w]; }
        Nur(m, "action", "service", "target", "data", "entity_id", "metadata");
        if (Hol(m, "metadata") is YamlMappingNode { Children.Count: > 0 }) throw new Fremd("Zusatzangaben (metadata)");
        var dienst = T(Hol(m, "action", "service")); var daten = Hol(m, "data") as YamlMappingNode;
        if (dienst == "persistent_notification.create") { if (Hol(m, "target", "entity_id") is not null) throw new Fremd("Ziel bei einer Meldung"); Nur(daten ?? throw new Fremd("Text fehlt"), "message"); var x = Neu("melden"); x.Text = GeraeteRechte.Einzeilig(T(Hol(daten, "message")), 400); return [x]; }
        var ziel = Hol(m, "target") as YamlMappingNode; if (ziel is not null) Nur(ziel, "entity_id");
        var ents = Viele(ziel is not null ? Hol(ziel, "entity_id") : Hol(m, "entity_id")).Concat(daten is null ? [] : Viele(Hol(daten, "entity_id"))).ToList(); if (ents.Count == 0) throw new Fremd($"Aktion „{GeraeteRechte.Einzeilig(dienst, 60)}“ ohne Gerät");
        var werte = daten?.Children.Where(k => (k.Key as YamlScalarNode)?.Value != "entity_id").ToList() ?? [];
        var l = new List<HsBaustein>();
        foreach (var e in ents)
        {
            HsBaustein? x = null;
            foreach (var w in new[] { "ein", "aus", "um" }) { var p = Neu("schalten", e); p.Wert = w; if (werte.Count == 0 && !(e.StartsWith("lock.", StringComparison.Ordinal) && w == "um") && Dienst(p).Dienst == dienst) { x = p; break; } }
            if (x is null && werte.Count == 1 && e.Split('.')[0] is "light" or "cover" or "climate" or "number") { var p = Neu("wert", e); if (Dienst(p) is var (dn, feld, _) && dn == dienst && werte.Count == 1 && (werte[0].Key as YamlScalarNode)?.Value == feld) { p.Ueber = Zahl(werte[0].Value); x = p; } }
            l.Add(x ?? throw new Fremd($"Aktion „{GeraeteRechte.Einzeilig(dienst, 60)}“ für {GeraeteRechte.Einzeilig(e, 60)} kennt das Studio nicht"));
        }
        return l;
    }
}
