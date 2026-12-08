using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Trendo.Core.Entwickeln.Server;

/// <summary>Was der geschriebene Plan diesem Rechner abverlangt. <see cref="Offen"/>: andere Geräte kommen heran, oder Trendo kann es nicht ausschließen.</summary>
public sealed record SvRisiko(string Dienst, string Id, bool Offen, bool Schwer, string Text, string Rat);

/// <summary>Was der Plan von außerhalb seines Projektordners bekommt: ein Ordner, eine Datei oder ein fremder Speicher.</summary>
public sealed record SvFreigabe(string Dienst, string Pfad, bool Schreiben, string Art)
{
    public string Text => Art switch { "speicher" => $"{(Dienst.Length > 0 ? Dienst + " benutzt den" : "Der")} Speicher „{Pfad}“, der nicht nur zu diesem Plan gehört", "netz" => $"{Dienst} baut aus dem Internet: {Pfad}", _ => $"{(Dienst.Length > 0 ? Dienst : "Der Plan")} {(Schreiben ? "liest und ändert" : "liest")} {Pfad}" };
}
/// <summary>Speicher, wie er in Docker wirklich heißt. <see cref="Eigen"/>: Docker legt ihn nur für diesen Plan an.</summary>
public sealed record SvSpeicher(string Name, string Wirklich, bool Eigen);

/// <summary>T-0825c Sicherheit: Geprüft wird der Baum, der als compose.yaml bei Docker landet, nicht die Felder der Oberfläche.</summary>
public static partial class ServerCompose
{
    const string Marke = "tag:yaml.org,2002:";
    static readonly string[] Felder = ["image", "build", "restart", "user", "cpus", "mem_limit", "ports", "volumes", "environment", "networks", "depends_on", "healthcheck"];
    static string Schluessel(YamlNode n) => (n as YamlScalarNode)?.Value ?? "";
    static IEnumerable<(string Name, YamlNode Wert)> Paare(YamlNode? n) => n is YamlMappingNode m ? m.Children.Select(c => (Schluessel(c.Key), c.Value)) : [];
    static bool Da(YamlNode? n) => n is not null && !Null(n);
    static bool Wahr(YamlNode? n) => Da(n) && !(n is YamlScalarNode { Value: "false" or "no" or "off" });
    static InvalidDataException Sonder(string was) => new($"Die Datei enthält {was}. Trendo könnte sie anders verstehen als Docker und liest sie deshalb nicht ein.");

    /// <summary>Übliche Typ-Marken auflösen, alle anderen ablehnen: „!reset“, „!override“ und eigene Marken ändern sonst die Bedeutung.</summary>
    static YamlScalarNode OhneMarke(YamlScalarNode s)
    {
        if (s.Tag.IsEmpty) return Null(s) ? Z("null") : new YamlScalarNode(s.Value) { Style = s.Style };
        var t = s.Tag.Value; var v = s.Value ?? "";
        if (t is "!" or Marke + "str") return new(v) { Style = s.Style is ScalarStyle.Plain or ScalarStyle.Any ? ScalarStyle.DoubleQuoted : s.Style };
        if (t == Marke + "null" && v is "" or "~" or "null") return Z("null");
        return t is Marke + "int" or Marke + "float" or Marke + "bool" && v.Length > 0 && v.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '+' or '-') ? Z(v) : throw Sonder("eine besondere Typ-Marke (!)");
    }
    static void MarkePruefen(YamlNode n, string art) { if (!n.Tag.IsEmpty && n.Tag.Value != "!" && n.Tag.Value != Marke + art) throw Sonder("eine besondere Typ-Marke (!)"); }

    static (string Kontext, string Datei) Bau(YamlMappingNode m) => (T(G(m, "context")) ?? ".", T(G(m, "dockerfile")) ?? "");
    static string Bedingung(YamlNode? n) => T(G(n as YamlMappingNode, "condition")) ?? "service_started";
    static YamlNode PortKnoten(SvPort x) => x.Roh.Length > 0 ? Knoten(x.Roh) : new YamlScalarNode(PortText(x)) { Style = ScalarStyle.DoubleQuoted };
    static YamlNode OrdnerKnoten(SvOrdner x) => x.Roh.Length > 0 ? Knoten(x.Roh) : new YamlScalarNode((x.Quelle.Length > 0 ? x.Quelle + ":" : "") + x.Ziel + (x.Modus.Length > 0 ? ":" + x.Modus : "")) { Style = ScalarStyle.DoubleQuoted };

    /// <summary>Zusatzangaben dürfen kein Feld verdecken, und Felder und YAML müssen dasselbe sagen.</summary>
    internal static string? Abweichung(SvBuch b)
    {
        static string? Karte(string roh, string wo, Func<string, bool> gesperrt)
        {
            if (roh.Length == 0) return null; if (Knoten(roh) is not YamlMappingNode m) return $"{wo}: Eine eigene Angabe ist keine Liste von Namen und Werten.";
            return m.Children.Keys.Select(Schluessel).FirstOrDefault(gesperrt) is { } k ? $"{wo}: Die eigene Angabe „{k}“ hat ein festes Feld oder eine Form, die Trendo nicht kennt." : null;
        }
        static string Passt(string wo, string was) => $"{wo}: Die eigene Angabe zu „{was}“ passt nicht zu den Feldern.";
        if (Karte(b.Rest, "Projekt", k => k is "services" or "networks" or "volumes" or "name") is { } oben) return oben;
        foreach (var t in b.Netze.Concat(b.Speicher)) if (Karte(t.Rest, t.Name, k => k is "internal" or "external") is { } r) return r;
        foreach (var d in b.Dienste)
        {
            if (Karte(d.Rest, d.Name, k => Felder.Contains(k) || k == "security_opt" && d.OhneNeueRechte || k == "command" && d.Befehl.Length > 0) is { } r) return r;
            foreach (var p in d.Ports) { var q = Port(PortKnoten(p)); if ((q.Ip.Trim('[', ']'), q.Aussen, q.Innen, q.Proto) != (p.Ip.Trim('[', ']'), p.Aussen, p.Innen, p.Proto)) return Passt(d.Name, "ports"); }
            foreach (var o in d.Ordner) { var q = Ordner(OrdnerKnoten(o)); if ((q.Quelle, q.Ziel, q.Modus) != (o.Quelle, o.Ziel, o.Modus)) return Passt(d.Name, "volumes"); }
            if (d.BauRoh.Length > 0 && (Knoten(d.BauRoh) is not YamlMappingNode bm || Bau(bm) != (d.Kontext, d.Dockerdatei))) return Passt(d.Name, "build");
            if (d.NetzeRoh.Length > 0 && (Knoten(d.NetzeRoh) is not YamlMappingNode nm || !nm.Children.Keys.Select(Schluessel).ToHashSet().SetEquals(d.Netze))) return Passt(d.Name, "networks");
            foreach (var a in d.Nach) if (a.Roh.Length > 0 ? Bedingung(Knoten(a.Roh)) != a.Bedingung : ServerPlan.Bedingungen.All(x => x.Id != a.Bedingung)) return Passt(d.Name, "depends_on");
        }
        return null;
    }

    /// <summary>Liegt der Weg nachweislich im Projektordner? Platzhalter, ~, Laufwerke, feste Wege und zu viele „..“ gelten als außerhalb.</summary>
    internal static bool Drinnen(string q)
    {
        if (q.Contains('$') || q.Contains(':') || q.Any(char.IsControl)) return false; q = q.Replace('\\', '/'); if (q.StartsWith('/') || q.StartsWith('~')) return false; var tiefe = 0;
        foreach (var t in q.Split('/')) { if (t.Trim() is "" or ".") continue; if (t.Trim(' ', '.').Length == 0) { if (--tiefe < 0) return false; } else tiefe++; } return true;
    }
    static IEnumerable<YamlNode> Alle(YamlNode? n) => n switch { YamlSequenceNode s => s.Children, YamlMappingNode m => m.Children.Values, null => [], _ => Null(n) ? [] : [n] };
    /// <summary>Alle Ordner, Dateien und Speicher von außerhalb, gelesen aus dem wirksamen YAML. Sie stehen in der Startfrage, und keine KI trägt sie ein.</summary>
    public static List<SvFreigabe> Freigaben(SvBuch b)
    {
        var l = new List<SvFreigabe>(); var w = Baum(b); var fremd = Speicher(b, b.Projekt).Where(s => !s.Eigen).Select(s => s.Name).ToHashSet(); void P(string dienst, string pfad, bool schreiben, string art = "ordner") { if (!Drinnen(pfad)) l.Add(new(dienst, ServerGeheim.OhneVorgabe(pfad), schreiben, art)); }
        foreach (var (dienst, knoten) in Paare(G(w, "services")))
        {
            var m = knoten as YamlMappingNode;
            foreach (var v in Alle(G(m, "volumes")))
            {
                var o = Ordner(v); var vm = v as YamlMappingNode; var rw = vm is null ? !o.Modus.Split(',').Contains("ro") : T(G(vm, "read_only")) != "true"; var q = o.Quelle; if (fremd.Contains(q)) { l.Add(new(dienst, q, rw, "speicher")); continue; }
                if (vm is not null) { if (T(G(vm, "type")) is "volume" or "tmpfs" or "image" && !q.Contains('$')) continue; P(dienst, T(G(vm, "type")) == "bind" ? q : "/" + q.TrimStart('/'), rw); }
                else if (q.Length > 0 && !(char.IsAsciiLetterOrDigit(q[0]) && q.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_' or '-'))) P(dienst, q[0] is '.' or '/' or '~' or '\\' or '$' || q.Contains(':') ? q : "/" + q, rw);
            }
            foreach (var k in new[] { "env_file", "label_file" }) foreach (var v in G(m, k) is YamlMappingNode e ? [e] : Alle(G(m, k))) P(dienst, T(v) ?? T(G(v as YamlMappingNode, "path")) ?? "$?", false, "datei");
            if (T(G(G(m, "credential_spec") as YamlMappingNode, "file")) is { } cs) P(dienst, "/" + cs, false, "datei");
            if (G(m, "build") is { } bau && Da(bau))
            {
                var bm = bau as YamlMappingNode; var ktx = T(bau) ?? T(G(bm, "context")) ?? "."; void K(string x) { if (x.Contains("://", StringComparison.Ordinal) || x.StartsWith("git@", StringComparison.Ordinal) || x.StartsWith("github.com/", StringComparison.Ordinal)) l.Add(new(dienst, ServerGeheim.OhneVorgabe(x), false, "netz")); else if (!x.StartsWith("service:", StringComparison.Ordinal)) P(dienst, x, false, "bau"); }
                K(ktx); if (T(G(bm, "dockerfile")) is { } df) P(dienst, Drinnen(ktx) ? ktx.TrimEnd('/', '\\') + "/" + df : df, false, "datei"); if (T(G(bm, "dockerfile")) is { } dz && dz.TrimStart() is ['/' or '\\' or '~', ..]) P(dienst, dz, false, "datei");
                foreach (var x in G(bm, "additional_contexts") is YamlSequenceNode s ? s.Children.Select(Schluessel).Select(x => x[(x.IndexOf('=') + 1)..]) : Paare(G(bm, "additional_contexts")).Select(x => T(x.Wert) ?? "$?")) if (!x.StartsWith("docker-image://", StringComparison.Ordinal)) K(x);
                foreach (var k in new[] { "cache_from", "cache_to" }) foreach (var x in Alle(G(bm, k)).Select(Schluessel)) if (x.Contains("local", StringComparison.Ordinal)) l.Add(new(dienst, ServerGeheim.OhneVorgabe(x), k == "cache_to", "ordner"));
            }
            foreach (var v in Alle(G(m, "volumes_from")).Select(Schluessel)) if (v.StartsWith("container:", StringComparison.Ordinal) || v.Contains('$')) l.Add(new(dienst, v, !v.EndsWith(":ro", StringComparison.Ordinal), "ordner"));
        }
        foreach (var (n, v) in Paare(G(w, "volumes"))) if (G(v as YamlMappingNode, "driver_opts") is YamlMappingNode opt && (Da(G(opt, "device")) || (T(G(opt, "o")) ?? "") is var o && (o.Contains("bind", StringComparison.Ordinal) || o.Contains('$')))) l.Add(new("", T(G(opt, "device")) is { } g ? ServerGeheim.OhneVorgabe(g) : n, !(T(G(opt, "o")) ?? "").Split(',').Contains("ro"), "ordner"));
        foreach (var k in new[] { "secrets", "configs" }) foreach (var (_, v) in Paare(G(w, k))) if (T(G(v as YamlMappingNode, "file")) is { } f) P("", f, false, "datei");
        return [.. l.Distinct()];
    }
    /// <summary>Die Speicher des Plans mit ihrem wirklichen Namen in Docker.</summary>
    public static List<SvSpeicher> Speicher(SvBuch b, string projekt) => [.. b.Speicher.Select(s => { var eigen = s.Rest.Length > 0 && Knoten(s.Rest) is YamlMappingNode m ? T(G(m, "name")) : null; return new SvSpeicher(s.Name, eigen ?? (s.Extern ? s.Name : projekt + "_" + s.Name), eigen is null && !s.Extern); })];
    /// <summary>Derselbe Plan, in dem Speicher mit eigenem Namen als „gehört nicht dazu“ gelten. Docker löscht sie dann nicht mit.</summary>
    internal static SvBuch NurEigeneSpeicher(SvBuch b) { var r = ServerPlan.Lesen(ServerPlan.Json(b)); foreach (var s in Speicher(r, r.Projekt).Where(s => !s.Eigen)) { var t = r.Speicher.First(x => x.Name == s.Name); t.Extern = true; t.Rest = Roh(new YamlMappingNode { { Z("name"), S(s.Wirklich) } }); } return r; }

    /// <summary>Alles, was den Plan ins Netz stellt oder ihm Zugriff auf diesen Rechner gibt, gelesen aus dem wirksamen YAML.</summary>
    public static List<SvRisiko> Risiken(SvBuch b)
    {
        const string Weg = "Entferne die Angabe, wenn der Dienst sie nicht zwingend braucht.", Netz = "Nimm ein eigenes Netz ohne Zusatzangaben.";
        var l = new List<SvRisiko>(); var w = Baum(b); var netze = Paare(G(w, "networks")).ToDictionary(x => x.Name, x => x.Wert);
        if (Da(G(w, "include"))) l.Add(new("", "weitere-datei", true, true, "Der Plan lädt eine weitere Datei nach (include), die Trendo nicht prüft.", "Übernimm den Inhalt in diesen Plan."));
        foreach (var (dienst, knoten) in Paare(G(w, "services")))
        {
            var m = knoten as YamlMappingNode; void F(string id, bool offen, bool schwer, string text, string rat = Weg) => l.Add(new(dienst, id, offen, schwer, text, rat)); string V(string k) => T(G(m, k)) ?? "";
            if (G(m, "ports") is YamlSequenceNode ports) foreach (var p in ports.Children.Select(Port).Where(p => !ServerPlan.NurHier(p.Ip))) F("port", true, false, PortText(p));
            var modus = V("network_mode");
            if (modus == "host") F("host", true, true, "Der Dienst teilt sich das Netz mit diesem Rechner (network_mode: host).", "Nimm ein eigenes Netz.");
            else if (modus is not ("" or "none" or "bridge") && (!modus.StartsWith("service:", StringComparison.Ordinal) || modus.Contains('$'))) F("netz-offen", true, true, $"Trendo kann nicht prüfen, wer den Dienst erreicht (network_mode: {ServerGeheim.OhneVorgabe(modus)}).", Netz);
            if (Da(G(m, "extends"))) F("weitere-datei", true, true, "Der Dienst übernimmt Angaben von anderer Stelle (extends), die Trendo nicht prüft.", "Übernimm den Inhalt in diesen Plan.");
            if (Da(G(m, "provider"))) F("provider", true, true, "Der Dienst startet ein Programm direkt auf diesem Rechner (provider).");
            IEnumerable<string> an = G(m, "networks") switch { YamlSequenceNode s => s.Children.Select(Schluessel), YamlMappingNode s => s.Children.Keys.Select(Schluessel), _ => modus.Length > 0 ? [] : ["default"] };
            foreach (var n in an.Where(netze.ContainsKey))
                if (netze[n] is YamlMappingNode e && ((T(G(e, "driver")) ?? "bridge") is not ("bridge" or "none") || Da(G(e, "driver_opts")) || Wahr(G(e, "external")) || (T(G(e, "name")) ?? "").Contains('$')))
                    F("netz-offen", true, true, $"Das Netz „{n}“ hat eigene Einstellungen oder gehört nicht zu diesem Plan. Trendo kann nicht prüfen, wer den Dienst darüber erreicht.", Netz);

            if (Wahr(G(m, "privileged"))) F("privilegiert", false, true, "Der Dienst läuft mit allen Rechten (privileged).");
            foreach (var k in new[] { "post_start", "pre_stop" }) foreach (var h in (G(m, k) is YamlMappingNode eins ? [eins] : Alle(G(m, k))).OfType<YamlMappingNode>())
            {
                if (Wahr(G(h, "privileged"))) F("privilegiert", false, true, $"Ein Befehl des Dienstes läuft mit allen Rechten ({k}: privileged).");
                if (T(G(h, "user")) is { } nutzer) F("root", false, nutzer.Split(':')[0] is "root" or "0" || nutzer.Contains('$'), $"Ein Befehl des Dienstes läuft als anderer Nutzer ({k}: {ServerGeheim.OhneVorgabe(nutzer)}).", "Nimm denselben Nutzer wie beim Dienst.");
            }
            foreach (var k in new[] { "pid", "ipc", "userns_mode", "uts", "cgroup" }) if (V(k) is var v && (v == "host" || v.Contains('$'))) F("host", false, true, $"Der Dienst ist nicht sauber von diesem Rechner getrennt ({k}: {ServerGeheim.OhneVorgabe(v)}).");
            if (Wahr(G(m, "use_api_socket"))) F("socket", false, true, "Der Dienst bekommt den Docker-Anschluss und damit die volle Kontrolle über diesen Rechner.");
            if (Da(G(m, "devices")) || Da(G(m, "device_cgroup_rules"))) F("geraete", false, true, "Der Dienst bekommt direkten Zugriff auf Geräte dieses Rechners (devices).");
            if (G(m, "cap_add") is { } cap && Da(cap)) F("rechte", false, cap is not YamlSequenceNode c || c.Children.Select(x => Schluessel(x).ToUpperInvariant()).Any(x => x.Contains('$') || x is "ALL" or "SYS_ADMIN" or "CAP_ALL" or "CAP_SYS_ADMIN"), "Der Dienst bekommt zusätzliche Systemrechte (cap_add).", "Prüfe, ob er sie wirklich braucht.");
            if (G(m, "security_opt") is YamlSequenceNode so && so.Children.Select(Schluessel).Any(x => x.Contains("unconfined", StringComparison.Ordinal) || x.Contains("disable", StringComparison.Ordinal) || x.Contains('$'))) F("rechte", false, true, "Der Dienst schaltet einen Schutz von Docker ab (security_opt).");
            if (Da(G(m, "env_file"))) F("weitere-datei", false, false, "Der Dienst liest Werte aus einer weiteren Datei (env_file).", "Sieh nach, was darin steht.");
            if (Da(G(m, "volumes_from"))) F("weitere-datei", false, false, "Der Dienst übernimmt Ordner eines anderen Dienstes (volumes_from).", "Sieh nach, welche das sind.");
            if (G(m, "build") is YamlMappingNode bau && ((T(G(bau, "network")) ?? "") is not ("" or "none" or "default") || Wahr(G(bau, "privileged")) || Da(G(bau, "entitlements")) || Da(G(bau, "ssh")))) F("bau", false, true, "Der Bau bekommt Zugriff auf das Netz, die Rechte oder die Schlüssel dieses Rechners (build).");
        }
        foreach (var (n, v) in Paare(G(w, "volumes"))) if (G(G(v as YamlMappingNode, "driver_opts") as YamlMappingNode, "device") is { } g && Da(g)) l.Add(new("", "systemordner", false, true, $"Der Speicher „{n}“ zeigt auf einen Ordner oder ein Gerät dieses Rechners ({ServerGeheim.OhneVorgabe(T(g) ?? "")}).", "Nimm einen normalen Speicher ohne driver_opts."));
        foreach (var f in Freigaben(b).Where(f => f.Art != "speicher" && !(f.Art == "ordner" && (f.Dienst.Length == 0 || ServerPlan.EigeneWarnung(f.Pfad)))).DistinctBy(f => (f.Dienst, f.Text))) l.Add(new(f.Dienst, "ordner-ausserhalb", false, true, f.Art == "netz" ? $"Der Bau lädt fremden Code aus dem Internet: {f.Pfad}." : $"{f.Pfad} liegt nicht nachweislich im Projektordner. Der Plan kann dort {(f.Schreiben ? "lesen und ändern" : "lesen")}.", f.Art == "netz" ? "Leg den Code in den Projektordner." : "Leg die Dateien in den Projektordner."));
        foreach (var s in Speicher(b, b.Projekt).Where(s => !s.Eigen)) l.Add(new("", "speicher-fremd", false, false, $"Der Speicher „{s.Name}“ heißt in Docker fest „{ServerGeheim.OhneVorgabe(s.Wirklich)}“. Auch andere Projekte können ihn benutzen.", "Trendo löscht ihn nie mit. Nimm einen normalen Speicher, wenn er nur hierher gehört."));
        foreach (var k in new[] { "secrets", "configs" }) foreach (var (n, v) in Paare(G(w, k))) if (T(G(v as YamlMappingNode, "file")) is { } f) l.Add(new("", "weitere-datei", false, false, $"„{n}“ liest die Datei {ServerGeheim.OhneVorgabe(f)} von diesem Rechner.", "Sieh nach, ob der Dienst sie wirklich braucht."));
        return l;
    }

    /// <summary>Namen, deren Wert ohne „${…}“ aus der Umgebung dieses PCs käme.</summary>
    internal static IEnumerable<string> Durchgereicht(SvBuch b)
    {
        static IEnumerable<string> OhneWert(YamlNode? n) => n is YamlSequenceNode s ? s.Children.Select(Schluessel).Where(x => !x.Contains('=')) : Paare(n).Where(x => Null(x.Wert)).Select(x => x.Name);
        var w = Baum(b); var dienste = Paare(G(w, "services")).Select(d => d.Wert as YamlMappingNode).ToList();
        return dienste.SelectMany(d => OhneWert(G(d, "environment")).Concat(OhneWert(G(G(d, "build") as YamlMappingNode, "args")))).Concat(new[] { "secrets", "configs" }.SelectMany(k => Paare(G(w, k))).Select(x => T(G(x.Wert as YamlMappingNode, "environment")) ?? "")).Where(x => x.Length > 0);
    }

    static IEnumerable<string> RohTeile(SvBuch b)
    {
        static string Z(string wo, string roh) => roh.Length == 0 ? "" : wo + "\0" + roh;
        return b.Dienste.SelectMany(d => new[] { Z($"d {d.Name} rest", d.Rest), Z($"d {d.Name} bau", d.BauRoh), Z($"d {d.Name} netze", d.NetzeRoh), Z($"d {d.Name} pruefung", d.Pruefung?.Rest ?? "") }.Concat(d.Ports.Select(p => Z($"d {d.Name} port", p.Roh))).Concat(d.Ordner.Select(o => Z($"d {d.Name} ordner", o.Roh))).Concat(d.Nach.Select(a => Z($"d {d.Name} nach {a.Dienst}", a.Roh))))
            .Concat(b.Netze.Select(t => Z("n " + t.Name, t.Rest))).Concat(b.Speicher.Select(t => Z("s " + t.Name, t.Rest))).Append(Z("oben", b.Rest)).Where(x => x.Length > 0).Order(StringComparer.Ordinal);
    }
    public static bool HatRoh(SvBuch b) => RohTeile(b).Any();
    /// <summary>Sind alle eigenen YAML-Angaben unverändert? Wer einen ganzen Dienst, ein Netz oder einen Speicher entfernt, nimmt dessen Angaben mit.</summary>
    public static bool RohGleich(SvBuch a, SvBuch b) => RohTeile(new() { Rest = a.Rest, Dienste = [.. a.Dienste.Where(x => b.Dienste.Any(y => y.Name == x.Name))], Netze = [.. a.Netze.Where(x => b.Netze.Any(y => y.Name == x.Name))], Speicher = [.. a.Speicher.Where(x => b.Speicher.Any(y => y.Name == x.Name))] }).SequenceEqual(RohTeile(b));
}
