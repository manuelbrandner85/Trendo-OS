using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;

namespace Trendo.Core.Entwickeln.Server;

public sealed record SvEinlesen(SvBuch Buch, Dictionary<string, string> Geheim, List<string> Hinweise);

/// <summary>T-0825c: Compose-Datei schreiben und lesen. Bekanntes wird zu Feldern, alles andere bleibt als YAML-Stück am Dienst und kommt beim Schreiben unverändert zurück.
/// Grundlage: Compose-Spezifikation (github.com/compose-spec/compose-spec, Apache-2.0), eigener Leser.</summary>
public static partial class ServerCompose
{
    const int MaxZeichen = 1_000_000, MaxTiefe = 40, MaxKnoten = 50_000;

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9_./-]*(:[A-Za-z0-9_.-]+)*\z")] private static partial Regex Schlicht();
    static readonly HashSet<string> Woerter = new(["y", "n", "yes", "no", "on", "off", "true", "false", "null"], StringComparer.OrdinalIgnoreCase);
    static YamlScalarNode S(string s) => new(s) { Style = Schlicht().IsMatch(s) && !Woerter.Contains(s) ? ScalarStyle.Plain : ScalarStyle.DoubleQuoted };
    static YamlScalarNode Z(string s) => new(s) { Style = ScalarStyle.Plain };
    static YamlSequenceNode L(IEnumerable<YamlNode> l, bool eng = false) => new(l) { Style = eng ? SequenceStyle.Flow : SequenceStyle.Block };
    static string? T(YamlNode? n) => n is YamlScalarNode s && !Null(s) ? s.Value : null;
    static bool Null(YamlNode n) => n is YamlScalarNode { Style: ScalarStyle.Plain or ScalarStyle.Any } s && (s.Value is null or "" or "null" or "~");
    static YamlNode? G(YamlMappingNode? m, string k) => m?.Children.FirstOrDefault(c => c.Key is YamlScalarNode s && s.Value == k).Value;
    static bool Text(YamlNode n) => n is YamlScalarNode && n.Tag.IsEmpty;

    // ---------------- Grenzen ----------------

    /// <summary>Tiefe, Menge und Verweise vor dem eigentlichen Lesen begrenzen.</summary>
    internal static void Vorab(string text)
    {
        if (text.Length > MaxZeichen) throw new InvalidDataException("Die Datei ist zu groß. Erlaubt ist 1 MB."); var p = new Parser(new StringReader(text)); int tiefe = 0, n = 0, verweise = 0;
        while (p.MoveNext()) { if (++n > MaxKnoten) throw new InvalidDataException("Die Datei hat zu viele Einträge."); if (p.Current is MappingStart or SequenceStart && ++tiefe > MaxTiefe) throw new InvalidDataException("Die Datei ist zu tief verschachtelt."); if (p.Current is MappingEnd or SequenceEnd) tiefe--; if (p.Current is AnchorAlias && ++verweise > 500) throw new InvalidDataException("Die Datei hat zu viele Verweise."); }
    }
    static YamlNode? Laden(string text) { Vorab(text); var y = new YamlStream(); y.Load(new StringReader(text)); if (y.Documents.Count > 1) throw new InvalidDataException("Die Datei enthält mehrere Dokumente. Lies sie einzeln ein."); if (y.Documents.Count == 0) return null; var n = 0; return Kopie(y.Documents[0].RootNode, 0, ref n); }
    /// <summary>Löst Verweise und „&lt;&lt;“ auf. Die Menge bleibt begrenzt, auch wenn sich Verweise gegenseitig vervielfachen.</summary>
    static YamlNode Kopie(YamlNode q, int tiefe, ref int n)
    {
        if (++n > MaxKnoten || tiefe > MaxTiefe) throw new InvalidDataException("Die Verweise in der Datei ergeben zu viele Einträge.");
        switch (q)
        {
            case YamlScalarNode s: return OhneMarke(s);
            case YamlSequenceNode l: { MarkePruefen(l, "seq"); var r = new YamlSequenceNode { Style = l.Style }; foreach (var c in l.Children) r.Add(Kopie(c, tiefe + 1, ref n)); return r; }
            case YamlMappingNode m:
                {
                    MarkePruefen(m, "map"); var r = new YamlMappingNode { Style = m.Style }; var basis = new List<YamlMappingNode>(); foreach (var (k, v) in m.Children) if (k is YamlScalarNode { Value: "<<", Style: ScalarStyle.Plain } && k.Tag.IsEmpty) basis.AddRange((v is YamlSequenceNode vs ? vs.Children.AsEnumerable() : [v]).OfType<YamlMappingNode>()); else { if (k is not YamlScalarNode ks || ks.Value == "<<") throw Sonder("einen zusammengesetzten Namen"); var kk = OhneMarke(ks); if (r.Children.ContainsKey(kk)) throw Sonder($"„{kk.Value}“ doppelt"); r.Add(kk, Kopie(v, tiefe + 1, ref n)); }
                    foreach (var b in basis) foreach (var (k, v) in ((YamlMappingNode)Kopie(b, tiefe + 1, ref n)).Children) if (!r.Children.ContainsKey(k)) r.Add(k, v); return r;
                }
            default: throw new InvalidDataException("Die Datei enthält einen Verweis, den es nicht gibt.");
        }
    }
    static string Roh(YamlNode n) { var w = new StringWriter { NewLine = "\n" }; new YamlStream(new YamlDocument(n)).Save(w, false); var t = w.ToString().ReplaceLineEndings(((char)10).ToString()); return (t.EndsWith("...\n", StringComparison.Ordinal) ? t[..^4] : t).TrimEnd('\n'); }
    static YamlNode Knoten(string roh) => Laden(roh) ?? Z("null");
    public static string? RohFehler(string roh) { try { var k = Knoten(roh); return Leck(k, "") ? "Eine eigene Angabe enthält ein Passwort oder einen Schlüssel. Nimm einen Platzhalter wie ${MEIN_PASSWORT}." : null; } catch (Exception e) when (e is YamlException or InvalidDataException) { return "Eine eigene Angabe ist kein gültiges YAML."; } }
    static bool Leck(YamlNode n, string name) => n switch { YamlScalarNode s => name is not "secrets" && ServerGeheim.IstGeheim(name, s.Value ?? "") && !(Null(s)), YamlSequenceNode l => l.Children.Any(c => Leck(c, name is "secrets" ? name : "")), YamlMappingNode m => m.Children.Any(c => Leck(c.Value, c.Value is YamlScalarNode || ((c.Key as YamlScalarNode)?.Value) == "secrets" ? (c.Key as YamlScalarNode)?.Value ?? "" : "")), _ => false };
    /// <summary>Oberste Ebene eines YAML-Stücks als Name → YAML-Text.</summary>
    public static Dictionary<string, string> Karte(string roh) { if (roh.Length == 0) return []; try { return Knoten(roh) is YamlMappingNode m ? m.Children.Where(c => c.Key is YamlScalarNode).ToDictionary(c => ((YamlScalarNode)c.Key).Value ?? "", c => Roh(c.Value)) : []; } catch (Exception e) when (e is YamlException or InvalidDataException or ArgumentException) { return []; } }
    public static List<string>? Liste(string json) { try { return JsonNode.Parse(json) is JsonArray a && a.All(x => x is JsonValue v && v.GetValueKind() == JsonValueKind.String) ? [.. a.Select(x => (string)x!)] : null; } catch (JsonException) { return null; } }

    // ---------------- Schreiben ----------------

    static void Anhaengen(YamlMappingNode m, string rest) { if (rest.Length > 0 && Knoten(rest) is YamlMappingNode r) foreach (var (k, v) in r.Children) if (!m.Children.ContainsKey(k)) m.Add(k, v); }
    /// <param name="projekt">Wirksamer Projektname im Projektordner (<see cref="ServerPlan.Wirksam"/>). Ohne Angabe steht der Name aus dem Plan in der Datei.</param>
    public static string Schreiben(SvBuch b, string? projekt = null) { if (ServerPlan.Problem(b) is { } p) throw new InvalidOperationException(p); if (b.Dienste.Count == 0) throw new InvalidOperationException("Es gibt noch keinen Dienst."); return Roh(Baum(b, projekt)) + "\n"; }
    /// <summary>Genau dieser Baum wird zur Datei. Auch die Prüfung liest ihn.</summary>
    static YamlMappingNode Baum(SvBuch b, string? projekt = null)
    {
        var w = new YamlMappingNode { { Z("name"), S(projekt ?? b.Projekt) } }; var dienste = new YamlMappingNode();
        foreach (var d in b.Dienste)
        {
            var m = new YamlMappingNode(); if (d.Abbild.Length > 0) m.Add(Z("image"), S(d.Abbild)); if (d.BauRoh.Length > 0) m.Add(Z("build"), Knoten(d.BauRoh)); else if (d.Kontext.Length > 0) m.Add(Z("build"), d.Dockerdatei.Length == 0 ? S(d.Kontext) : new YamlMappingNode { { Z("context"), S(d.Kontext) }, { Z("dockerfile"), S(d.Dockerdatei) } });
            if (d.Befehl.Length > 0) m.Add(Z("command"), Liste(d.Befehl) is { } bl ? L(bl.Select(x => (YamlNode)S(x)), true) : S(d.Befehl)); if (d.Neustart.Length > 0) m.Add(Z("restart"), S(d.Neustart)); if (d.Nutzer.Length > 0) m.Add(Z("user"), new YamlScalarNode(d.Nutzer) { Style = ScalarStyle.DoubleQuoted });
            if (d.Ports.Count > 0) m.Add(Z("ports"), L(d.Ports.Select(PortKnoten))); if (d.Umgebung.Count > 0) { var u = new YamlMappingNode(); foreach (var x in d.Umgebung) u.Add(S(x.Name), x.Durch ? Z("null") : new YamlScalarNode(x.Wert) { Style = ScalarStyle.DoubleQuoted }); m.Add(Z("environment"), u); }
            if (d.Ordner.Count > 0) m.Add(Z("volumes"), L(d.Ordner.Select(OrdnerKnoten)));
            if (d.NetzeRoh.Length > 0) m.Add(Z("networks"), Knoten(d.NetzeRoh)); else if (d.Netze.Count > 0) m.Add(Z("networks"), L(d.Netze.Select(x => (YamlNode)S(x)))); if (d.Nach.Count > 0) { if (d.Nach.All(a => a.Roh.Length == 0 && a.Bedingung == "service_started")) m.Add(Z("depends_on"), L(d.Nach.Select(a => (YamlNode)S(a.Dienst)))); else { var a = new YamlMappingNode(); foreach (var x in d.Nach) a.Add(S(x.Dienst), x.Roh.Length > 0 ? Knoten(x.Roh) : new YamlMappingNode { { Z("condition"), Z(x.Bedingung) } }); m.Add(Z("depends_on"), a); } }
            if (d.Pruefung is { } pr) { var h = new YamlMappingNode(); if (pr.Test.Count > 0) h.Add(Z("test"), L(pr.Test.Select(x => (YamlNode)new YamlScalarNode(x) { Style = ScalarStyle.DoubleQuoted }), true)); if (pr.Abstand.Length > 0) h.Add(Z("interval"), Z(pr.Abstand)); if (pr.Zeit.Length > 0) h.Add(Z("timeout"), Z(pr.Zeit)); if (pr.Versuche.Length > 0) h.Add(Z("retries"), Zahl(pr.Versuche)); if (pr.Anlauf.Length > 0) h.Add(Z("start_period"), Z(pr.Anlauf)); Anhaengen(h, pr.Rest); m.Add(Z("healthcheck"), h); }
            if (d.Cpu.Length > 0) m.Add(Z("cpus"), Zahl(d.Cpu)); if (d.Ram.Length > 0) m.Add(Z("mem_limit"), S(d.Ram)); if (d.OhneNeueRechte) m.Add(Z("security_opt"), L([new YamlScalarNode("no-new-privileges:true") { Style = ScalarStyle.DoubleQuoted }])); Anhaengen(m, d.Rest); dienste.Add(S(d.Name), m);
        }
        w.Add(Z("services"), dienste); foreach (var (art, l) in new[] { ("networks", b.Netze), ("volumes", b.Speicher) }) if (l.Count > 0) { var m = new YamlMappingNode(); foreach (var t in l) { var e = new YamlMappingNode(); if (t.Intern) e.Add(Z("internal"), Z("true")); if (t.Extern) e.Add(Z("external"), Z("true")); Anhaengen(e, t.Rest); m.Add(S(t.Name), e.Children.Count == 0 ? Z("null") : e); } w.Add(Z(art), m); }
        Anhaengen(w, b.Rest); return w;
    }
    [GeneratedRegex(@"\A\d+(\.\d+)?\z")] private static partial Regex ZahlForm();
    static YamlScalarNode Zahl(string s) => ZahlForm().IsMatch(s) ? Z(s) : new YamlScalarNode(s) { Style = ScalarStyle.DoubleQuoted };
    public static string PortText(SvPort p) { var ip = p.Ip.Contains(':') && !p.Ip.StartsWith('[') && !p.Ip.Contains('$') ? $"[{p.Ip}]" : p.Ip; return (ip.Length > 0 ? ip + ":" + p.Aussen + ":" : p.Aussen.Length > 0 ? p.Aussen + ":" : "") + p.Innen + (p.Proto.Length > 0 ? "/" + p.Proto : ""); }

    // ---------------- Lesen ----------------

    /// <summary>Trennt an Doppelpunkten außerhalb von ${…} und […].</summary>
    static List<string> Teile(string s) { var l = new List<string> { "" }; var t = 0; foreach (var c in s) { if (c is '{' or '[') t++; else if (c is '}' or ']') t--; if (c == ':' && t == 0) l.Add(""); else l[^1] += c; } return l; }
    static SvPort Port(YamlNode n)
    {
        if (n is YamlScalarNode s && Text(s)) { var v = s.Value ?? ""; var pr = v.LastIndexOf('/') is var i && i > 0 && v[(i + 1)..] is "tcp" or "udp" or "sctp" ? v[(v.LastIndexOf('/') + 1)..] : ""; var t = Teile(pr.Length > 0 ? v[..^(pr.Length + 1)] : v); var p = new SvPort { Proto = pr, Innen = t[^1], Aussen = t.Count > 1 ? t[^2] : "", Ip = t.Count == 3 ? t[0] : "" }; return t.Count <= 3 && PortText(p) == v && ServerPlan.PortFehler("x", p) is null ? p : new() { Proto = pr, Innen = p.Innen, Aussen = p.Aussen, Ip = p.Ip, Roh = Roh(n) }; }
        var m = n as YamlMappingNode; string W(string k) => T(G(m, k)) ?? ""; return new() { Ip = W("host_ip"), Aussen = W("published"), Innen = W("target"), Proto = W("protocol"), Roh = Roh(n) };
    }
    static SvOrdner Ordner(YamlNode n)
    {
        if (n is YamlScalarNode s && Text(s)) { var v = s.Value ?? ""; var t = Teile(v); for (var i = 0; i + 1 < t.Count; i++) if (t[i].Length == 1 && char.IsAsciiLetter(t[i][0]) && t[i + 1].Length > 0 && t[i + 1][0] is '\\' or '/' && t[i].Length == 1) { t[i] += ":" + t[i + 1]; t.RemoveAt(i + 1); } var o = t.Count switch { 1 => new SvOrdner { Ziel = t[0] }, 2 => new() { Quelle = t[0], Ziel = t[1] }, 3 => new() { Quelle = t[0], Ziel = t[1], Modus = t[2] }, _ => new SvOrdner { Quelle = v, Ziel = "", Roh = Roh(n) } }; if (o.Roh.Length == 0 && ServerPlan.OrtFehler("x", o) is not null) o.Roh = Roh(n); return o; }
        var m = n as YamlMappingNode; string W(string k) => T(G(m, k)) ?? ""; return new() { Quelle = W("source"), Ziel = W("target"), Modus = W("read_only") == "true" ? "ro" : "", Roh = Roh(n) };
    }
    /// <summary>Port-Angabe aus einem Eingabefeld.</summary>
    public static SvPort PortAus(string t) => Port(new YamlScalarNode(t));
    public static IEnumerable<SvOrdner> OrdnerAus(IEnumerable<string> zeilen) => zeilen.Select(z => Ordner(new YamlScalarNode(z.Trim())) is { Roh.Length: 0 } o ? o : throw new ArgumentException($"„{z.Trim()}“ ist keine Ordner-Angabe. Beispiel: ./daten:/daten"));
    static YamlNode Saeubern(YamlNode n, string dienst, string name, Dictionary<string, string> tresor)
    {
        switch (n)
        {
            case YamlScalarNode s when !Null(s) && name != "secrets": { var neu = name.Length == 0 && s.Value!.IndexOf('=') is var i and > 0 && ServerGeheim.Schluesselwort(s.Value[..i]) ? s.Value[..(i + 1)] + ServerGeheim.Saeubern(dienst, s.Value[..i], s.Value[(i + 1)..], tresor) : ServerGeheim.Saeubern(dienst, name, s.Value!, tresor); if (neu != s.Value) { s.Value = neu; s.Style = ScalarStyle.DoubleQuoted; } break; }
            case YamlSequenceNode l: { for (var i = 0; i < l.Children.Count; i++) if (i > 0 && l.Children[i - 1] is YamlScalarNode { Value: { } vor } && vor.StartsWith('-') && !vor.Contains('=') && ServerGeheim.Schluesselwort(vor.TrimStart('-').Replace("requirepass", "pass").Replace("masterauth", "pass").Replace('-', '_')) && l.Children[i] is YamlScalarNode w && !(w.Value ?? "-").StartsWith('-')) { var neu = ServerGeheim.Saeubern(dienst, "PASSWORT", w.Value!, tresor); if (neu != w.Value) { w.Value = neu; w.Style = ScalarStyle.DoubleQuoted; } } else Saeubern(l.Children[i], dienst, name == "secrets" ? name : "", tresor); break; }
            case YamlMappingNode m: foreach (var (k, v) in m.Children) { var kn = (k as YamlScalarNode)?.Value ?? ""; Saeubern(v, dienst, v is YamlScalarNode || kn == "secrets" ? kn : "", tresor); } break;
        }
        return n;
    }

    public static SvEinlesen Lesen(string text)
    {
        YamlNode? w; try { w = Laden(text); } catch (YamlException e) { throw new InvalidDataException($"Das ist keine gültige YAML-Datei (Zeile {e.Start.Line}).", e); } if (w is not YamlMappingNode wurzel || G(wurzel, "services") is not YamlMappingNode dienste) throw new InvalidDataException("Das ist keine Compose-Datei: Der Abschnitt „services“ fehlt."); if (dienste.Children.Count > ServerPlan.MaxDienste) throw new InvalidDataException($"Die Datei hat mehr als {ServerPlan.MaxDienste} Dienste.");
        var b = new SvBuch { Fremd = true }; var geheim = new Dictionary<string, string>(); var hinweise = new List<string>(); var eigen = new SortedSet<string>(StringComparer.Ordinal); if (text.Split('\n').Any(z => z.TrimStart().StartsWith('#'))) hinweise.Add("Kommentare aus der Datei werden nicht übernommen."); if (Regex.IsMatch(text, @"(^|\s)&[A-Za-z0-9_-]+(\s|$)", RegexOptions.Multiline)) hinweise.Add("Verweise (&, *) sind aufgelöst, der Inhalt ist gleich.");
        foreach (var (kn, vn) in dienste.Children)
        {
            var d = new SvDienst { Name = (kn as YamlScalarNode)?.Value ?? "" }; if (Null(vn)) { b.Dienste.Add(d); continue; } if (vn is not YamlMappingNode m) throw new InvalidDataException($"Der Dienst „{d.Name}“ ist nicht lesbar."); Saeubern(m, d.Name, "", geheim); var rest = new YamlMappingNode();
            foreach (var (k, v) in m.Children)
            {
                var key = (k as YamlScalarNode)?.Value ?? ""; if (Null(v) && Felder.Contains(key)) continue; var ok = true;
                if (ok) switch (key)
                    {
                        case "image" when T(v) is { } x: d.Abbild = x; break; case "restart" when T(v) is { } x: d.Neustart = x; break; case "user" when T(v) is { } x: d.Nutzer = x; break; case "cpus" when T(v) is { } x: d.Cpu = x; break; case "mem_limit" when T(v) is { } x: d.Ram = x; break;
                        case "build" when T(v) is { } x: d.Kontext = x; break; case "build" when v is YamlMappingNode bm: { var karte = bm.Children.ToDictionary(c => (c.Key as YamlScalarNode)?.Value ?? "", c => T(c.Value)); d.Kontext = karte.GetValueOrDefault("context") ?? "."; d.Dockerdatei = karte.GetValueOrDefault("dockerfile") ?? ""; if (karte.Keys.Any(x => x is not ("context" or "dockerfile")) || d.Dockerdatei.Length == 0 || karte.GetValueOrDefault("context") is null) { d.BauRoh = Roh(v); if (karte.Keys.Any(x => x is not ("context" or "dockerfile"))) eigen.Add("build"); } break; }
                        case "command" when T(v) is { } x && !x.StartsWith('['): d.Befehl = x; break; case "command" when v is YamlSequenceNode cs && cs.Children.All(Text): d.Befehl = new JsonArray([.. cs.Children.Select(c => (JsonNode)JsonValue.Create((c as YamlScalarNode)!.Value ?? "")!)]).ToJsonString(new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }); break;
                        case "ports" when v is YamlSequenceNode ps: d.Ports = [.. ps.Children.Select(Port)]; break; case "volumes" when v is YamlSequenceNode os: d.Ordner = [.. os.Children.Select(Ordner)]; break;
                        case "environment" when v is YamlMappingNode em && em.Children.All(c => Text(c.Value)): d.Umgebung = [.. em.Children.Select(c => new SvWert { Name = (c.Key as YamlScalarNode)?.Value ?? "", Wert = Null(c.Value) ? "" : T(c.Value) ?? "", Durch = Null(c.Value) })]; break; case "environment" when v is YamlSequenceNode es && es.Children.All(Text): foreach (var x in es.Children.Select(c => ((YamlScalarNode)c).Value ?? "")) { var i = x.IndexOf('='); var e = i < 0 ? new SvWert { Name = x, Durch = true } : new SvWert { Name = x[..i], Wert = x[(i + 1)..] }; d.Umgebung.RemoveAll(y => y.Name == e.Name); d.Umgebung.Add(e); } break;
                        case "networks" when v is YamlSequenceNode ns && ns.Children.All(Text): d.Netze = [.. ns.Children.Select(c => ((YamlScalarNode)c).Value ?? "").Distinct()]; break; case "networks" when v is YamlMappingNode nm: d.Netze = [.. nm.Children.Keys.OfType<YamlScalarNode>().Select(x => x.Value ?? "")]; if (nm.Children.Values.Any(x => !Null(x))) { d.NetzeRoh = Roh(v); eigen.Add("networks"); } break;
                        case "depends_on" when v is YamlSequenceNode ds && ds.Children.All(Text): d.Nach = [.. ds.Children.Select(c => new SvAb { Dienst = ((YamlScalarNode)c).Value ?? "" })]; break; case "depends_on" when v is YamlMappingNode dm: d.Nach = [.. dm.Children.Select(c => { var cm = c.Value as YamlMappingNode; var bed = Bedingung(c.Value); return new SvAb { Dienst = (c.Key as YamlScalarNode)?.Value ?? "", Bedingung = bed, Roh = cm is { Children.Count: 1 } && ServerPlan.Bedingungen.Any(x => x.Id == bed) ? "" : Roh(c.Value) }; })]; break;
                        case "healthcheck" when v is YamlMappingNode hm: { var h = new SvPruefung(); var hr = new YamlMappingNode(); foreach (var (hk, hv) in hm.Children) switch ((hk as YamlScalarNode)?.Value) { case "test" when T(hv) is { } x: h.Test = ["CMD-SHELL", x]; break; case "test" when hv is YamlSequenceNode ts && ts.Children.All(Text): h.Test = [.. ts.Children.Select(c => ((YamlScalarNode)c).Value ?? "")]; break; case "interval" when T(hv) is { } x: h.Abstand = x; break; case "timeout" when T(hv) is { } x: h.Zeit = x; break; case "retries" when T(hv) is { } x: h.Versuche = x; break; case "start_period" when T(hv) is { } x: h.Anlauf = x; break; default: hr.Add(hk, hv); break; } if (hr.Children.Count > 0) h.Rest = Roh(hr); d.Pruefung = h; break; }
                        case "security_opt" when v is YamlSequenceNode { Children.Count: 1 } so && T(so.Children[0]) is "no-new-privileges:true" or "no-new-privileges=true" or "no-new-privileges": d.OhneNeueRechte = true; break; default: ok = false; break;
                    }
                if (!ok) { rest.Add(k, v); eigen.Add(key); }
            }
            if (d.Ports.Any(p => p.Roh.Length > 0)) eigen.Add("ports"); if (d.Ordner.Any(p => p.Roh.Length > 0)) eigen.Add("volumes"); if (rest.Children.Count > 0) d.Rest = Roh(rest); d.Art = Art(d); b.Dienste.Add(d);
        }
        var oben = new YamlMappingNode(); foreach (var (k, v) in wurzel.Children) switch ((k as YamlScalarNode)?.Value)
            {
                case "services": break; case "version": hinweise.Add("Die alte Angabe „version“ braucht Docker nicht mehr, sie fällt weg."); break; case "name" when T(v) is { } x && ServerPlan.Problem(new() { Projekt = x }) is null: b.Projekt = x; break; case "name": hinweise.Add("Der Projektname aus der Datei ist nicht fest und fällt weg. Du kannst ihn im Studio ändern."); break; case "networks" or "volumes" when Null(v): break;
                case "networks" when v is YamlMappingNode nm: b.Netze = Teilliste(nm); break; case "volumes" when v is YamlMappingNode vm: b.Speicher = Teilliste(vm); break; default: Saeubern(v, "projekt", (k as YamlScalarNode)?.Value is "secrets" ? "secrets" : "", geheim); oben.Add(k, v); eigen.Add((k as YamlScalarNode)?.Value ?? ""); break;
            }
        if (oben.Children.Count > 0) b.Rest = Roh(oben); if (eigen.Count > 0) hinweise.Add($"Diese Angaben kennt das Studio nicht als Feld, sie bleiben unverändert erhalten: {string.Join(", ", eigen.Take(12))}{(eigen.Count > 12 ? " und weitere" : "")}."); foreach (var f in new[] { "env_file", "extends", "include" }) if (eigen.Contains(f)) hinweise.Add($"„{f}“ verweist auf eine weitere Datei. Trendo liest sie nicht, leg sie in den Projektordner."); if (geheim.Count > 0) hinweise.Add(geheim.Count == 1 ? "1 Passwort oder Schlüssel liegt jetzt im Geheimnis-Speicher statt im Plan." : $"{geheim.Count} Passwörter oder Schlüssel liegen jetzt im Geheimnis-Speicher statt im Plan.");
        ServerPlan.Ordnen(b); b.Aktiv = b.Dienste.FirstOrDefault()?.Name ?? ""; if (ServerPlan.Problem(b) is { } p) throw new InvalidDataException(p); return new(b, geheim, hinweise);
    }
    static List<SvTeil> Teilliste(YamlMappingNode m) => [.. m.Children.Select(c => { var t = new SvTeil { Name = (c.Key as YamlScalarNode)?.Value ?? "" }; if (c.Value is YamlMappingNode e) { var r = new YamlMappingNode(); foreach (var (k, v) in e.Children) if (k is YamlScalarNode { Value: "internal" or "external" } && (Null(v) || T(v) == "false")) { /* ist ohnehin die Vorgabe */ } else if (k is YamlScalarNode { Value: "internal" } && T(v) == "true") t.Intern = true; else if (k is YamlScalarNode { Value: "external" } && T(v) == "true") t.Extern = true; else if (k is YamlScalarNode { Value: "external" } && v is YamlMappingNode { Children.Count: 1 } alt && G(alt, "name") is YamlScalarNode an && G(e, "name") is null) { t.Extern = true; r.Add(Z("name"), an); } else r.Add(k, v); if (r.Children.Count > 0) t.Rest = Roh(r); } return t; })];
    static string Art(SvDienst d) { var a = d.Abbild.Split('@')[0]; var n = a[(a.LastIndexOf('/') + 1)..].Split(':')[0]; return n switch { "postgres" => "db", "mysql" or "mariadb" => "mariadb", "redis" or "valkey" or "memcached" => "speicher", "nginx" or "nginx-unprivileged" or "caddy" or "httpd" or "traefik" => "web", _ => "eigen" }; }
}
