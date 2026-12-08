using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.Core.Entwickeln.Server;

/// <summary>Port eines Dienstes. <see cref="Roh"/> hält eine Angabe, die das Studio nicht ausdrücken kann, unverändert als YAML.</summary>
public sealed class SvPort { public string Ip { get; set; } = ""; public string Aussen { get; set; } = ""; public string Innen { get; set; } = ""; public string Proto { get; set; } = ""; public string Roh { get; set; } = ""; }
public sealed class SvOrdner { public string Quelle { get; set; } = ""; public string Ziel { get; set; } = ""; public string Modus { get; set; } = ""; public string Roh { get; set; } = ""; }
/// <summary>Wert für den Dienst. Bei <see cref="Durch"/> steht nur der Name in der Datei, der Wert kommt aus der Umgebung des Rechners.</summary>
public sealed class SvWert { public string Name { get; set; } = ""; public string Wert { get; set; } = ""; public bool Durch { get; set; } }
public sealed class SvAb { public string Dienst { get; set; } = ""; public string Bedingung { get; set; } = "service_started"; public string Roh { get; set; } = ""; }
public sealed class SvPruefung { public List<string> Test { get; set; } = []; public string Abstand { get; set; } = ""; public string Zeit { get; set; } = ""; public string Versuche { get; set; } = ""; public string Anlauf { get; set; } = ""; public string Rest { get; set; } = ""; }
public sealed class SvDienst
{
    public string Name { get; set; } = ""; public string Art { get; set; } = "eigen"; public string Abbild { get; set; } = ""; public string Kontext { get; set; } = ""; public string Dockerdatei { get; set; } = ""; public string BauRoh { get; set; } = "";
    /// <summary>Inhalt des Dockerfile, wenn Trendo es verwaltet.</summary>
    public string DockerText { get; set; } = "";
    public List<SvPort> Ports { get; set; } = []; public List<SvOrdner> Ordner { get; set; } = []; public List<SvWert> Umgebung { get; set; } = []; public List<string> Netze { get; set; } = []; public string NetzeRoh { get; set; } = ""; public List<SvAb> Nach { get; set; } = [];
    /// <summary>Startbefehl als Text oder als JSON-Liste.</summary>
    public string Befehl { get; set; } = ""; public string Neustart { get; set; } = ""; public string Nutzer { get; set; } = ""; public string Cpu { get; set; } = ""; public string Ram { get; set; } = ""; public bool OhneNeueRechte { get; set; }
    public SvPruefung? Pruefung { get; set; } public string Rest { get; set; } = ""; public double X { get; set; } public double Y { get; set; }
}
public sealed class SvTeil { public string Name { get; set; } = ""; public bool Intern { get; set; } public bool Extern { get; set; } public string Rest { get; set; } = ""; }
public sealed class SvBuch
{
    public int V { get; set; } = 1; public string Projekt { get; set; } = "mein-server"; public List<SvDienst> Dienste { get; set; } = []; public List<SvTeil> Netze { get; set; } = []; public List<SvTeil> Speicher { get; set; } = []; public string Rest { get; set; } = "";
    /// <summary>Zufällige Kennung für Projektordner und Geheimnis-Speicher.</summary>
    public string Kennung { get; set; } = "00000000";
    /// <summary>Aus einer Datei eingelesen. Vor dem Start steht dann ein deutlicher Hinweis.</summary>
    public bool Fremd { get; set; } public string Ansicht { get; set; } = "plan"; public string Aktiv { get; set; } = ""; public string Notiz { get; set; } = "";
}

public sealed record SvFund(string Id, bool Schwer, string Dienst, string Text, string Rat, string Behebung = "");

/// <summary>T-0825c (Etappe 0.9.142 „Entwickeln“): Fachkern von „Server &amp; Container“. Dienste, Plan und Prüfung; Compose-Datei in <see cref="ServerCompose"/>, Start über <see cref="ServerMotor"/>.</summary>
public static partial class ServerPlan
{
    public const int MaxDienste = 60; public const string Stand = "08.12.2026";
    public static readonly (string Id, string Name)[] Ansichten = [("plan", "Plan"), ("liste", "Liste"), ("pruefung", "Prüfung"), ("dateien", "Dateien"), ("betrieb", "Betrieb")];
    public static readonly (string Id, string Name)[] Neustarts = [("", "Nicht angegeben"), ("no", "Nie"), ("unless-stopped", "Immer, außer ich stoppe ihn"), ("always", "Immer"), ("on-failure", "Nur nach einem Fehler")];
    public static readonly (string Id, string Name)[] Bedingungen = [("service_started", "gestartet ist"), ("service_healthy", "gesund ist"), ("service_completed_successfully", "fertig durchgelaufen ist")];
    public static readonly (string Id, string Name, string Farbe)[] Arten = [("web", "Webserver", "#7FA7C9"), ("db", "Datenbank (PostgreSQL)", "#8FB08A"), ("mariadb", "Datenbank (MariaDB)", "#8FB08A"), ("speicher", "Zwischenspeicher", "#B79AC8"), ("node", "Eigene App (Node.js)", "#D4A017"), ("python", "Eigene App (Python)", "#D4A017"), ("eigen", "Anderer Dienst", "#A3A7AE")];

    [GeneratedRegex(@"\A[a-zA-Z0-9][a-zA-Z0-9._-]{0,62}\z")] private static partial Regex NameForm();
    [GeneratedRegex(@"\A[a-z0-9][a-z0-9_-]{0,62}\z")] private static partial Regex ProjektForm();
    [GeneratedRegex(@"\A[A-Za-z_][A-Za-z0-9_.-]{0,200}\z")] private static partial Regex WertForm();
    [GeneratedRegex(@"\A\d{1,5}(-\d{1,5})?\z")] private static partial Regex PortForm();
    [GeneratedRegex(@"^([A-Za-z]:|/[a-z]|/mnt/[a-z])(/(Windows|Users|Program Files.*|ProgramData)(/[^/]*)?)?$", RegexOptions.IgnoreCase)] private static partial Regex WinSystem();

    public static JsonObject Json(SvBuch b) => BizJson.To(b);
    public static SvBuch Lesen(JsonObject d) { var b = BizJson.From<SvBuch>(d); return Problem(b) is { } p ? throw new InvalidDataException(p) : b; }
    static bool Platzhalter(string s) => s.Contains("${", StringComparison.Ordinal);
    static bool PortOk(string p) => Platzhalter(p) || PortForm().IsMatch(p) && p.Split('-') is var t && t.All(x => int.Parse(x) is >= 1 and <= 65535) && int.Parse(t[0]) <= int.Parse(t[^1]);

    internal static string? PortFehler(string name, SvPort p) { if (!PortOk(p.Innen)) return $"{name}: „{p.Innen}“ ist kein Port. Erlaubt sind 1 bis 65535."; if (p.Aussen.Length > 0 && !PortOk(p.Aussen)) return $"{name}: „{p.Aussen}“ ist kein Port. Erlaubt sind 1 bis 65535."; if (p.Proto is not ("" or "tcp" or "udp" or "sctp")) return $"{name}: Ein Port ist tcp oder udp."; if (p.Ip.Length > 0 && !Platzhalter(p.Ip) && !System.Net.IPAddress.TryParse(p.Ip.Trim('[', ']'), out _)) return $"{name}: „{p.Ip}“ ist keine Adresse."; return null; }
    internal static string? OrtFehler(string name, SvOrdner o) { if (!o.Ziel.StartsWith('/') && !Platzhalter(o.Ziel) && !(o.Ziel.Length > 2 && o.Ziel[1] == ':')) return $"{name}: Der Ordner im Container beginnt mit /, zum Beispiel /daten."; if ((o.Quelle + o.Ziel + o.Modus).Any(char.IsControl)) return $"{name}: Ein Ordnername enthält ein unerlaubtes Zeichen."; if (o.Ziel[1..].Contains(':') && !Platzhalter(o.Ziel) && o.Ziel[1] != ':' || o.Quelle.Length > 2 && !Platzhalter(o.Quelle) && o.Quelle[2..].Contains(':')) return $"{name}: Ein Ordnername darf keinen Doppelpunkt enthalten."; return null; }
    public static string? Problem(SvBuch b)
    {
        if (b.V != 1) return "Diese Datei stammt aus einer anderen Trendo-Version."; if (b.Kennung.Length is < 8 or > 32 || !b.Kennung.All(char.IsAsciiHexDigitLower)) return "Die Kennung des Projekts ist beschädigt."; if (!ProjektForm().IsMatch(b.Projekt)) return "Der Projektname besteht aus kleinen Buchstaben, Ziffern, - und _."; if (b.Dienste.Count > MaxDienste) return $"Höchstens {MaxDienste} Dienste."; if (Ansichten.All(a => a.Id != b.Ansicht)) return "Unbekannte Ansicht."; if (b.Notiz.Length > 20_000) return "Die Notiz ist zu lang.";
        foreach (var t in b.Netze.Concat(b.Speicher)) if (!NameForm().IsMatch(t.Name)) return $"„{t.Name}“ ist kein gültiger Name. Erlaubt sind Buchstaben, Ziffern, Punkt, - und _.";
        if (b.Netze.GroupBy(n => n.Name).Any(g => g.Count() > 1) || b.Speicher.GroupBy(n => n.Name).Any(g => g.Count() > 1)) return "Ein Netz oder Speicher hat denselben Namen wie ein anderer."; if (b.Dienste.GroupBy(x => x.Name).FirstOrDefault(g => g.Count() > 1) is { } doppelt) return $"„{doppelt.Key}“ gibt es zweimal.";
        foreach (var roh in b.Dienste.SelectMany(d => d.Ports.Select(p => p.Roh).Concat(d.Ordner.Select(o => o.Roh)).Concat(d.Nach.Select(a => a.Roh)).Append(d.Rest).Append(d.BauRoh).Append(d.NetzeRoh).Append(d.Pruefung?.Rest ?? "")).Concat(b.Netze.Concat(b.Speicher).Select(t => t.Rest)).Append(b.Rest)) if (roh.Length > 0 && ServerCompose.RohFehler(roh) is { } rf) return rf;
        foreach (var d in b.Dienste)
        {
            if (!NameForm().IsMatch(d.Name)) return $"„{d.Name}“ ist kein gültiger Dienstname. Erlaubt sind Buchstaben, Ziffern, Punkt, - und _."; if (d.Ports.Count > 100 || d.Ordner.Count > 100 || d.Umgebung.Count > 300 || d.Nach.Count > 60 || d.DockerText.Length > 100_000) return $"„{d.Name}“ hat zu viele Angaben.";
            if (d.Ports.Where(p => p.Roh.Length == 0).Select(p => PortFehler(d.Name, p)).FirstOrDefault(x => x is not null) is { } pf) return pf; if (d.Ordner.Where(o => o.Roh.Length == 0).Select(o => OrtFehler(d.Name, o)).FirstOrDefault(x => x is not null) is { } ortf) return ortf;
            foreach (var w in d.Umgebung) { if (!WertForm().IsMatch(w.Name)) return $"{d.Name}: „{w.Name}“ ist kein gültiger Name für einen Wert."; if (ServerGeheim.IstGeheim(w.Name, w.Wert)) return $"{d.Name}: Das Geheimnis in {w.Name} gehört nicht in das Dokument. Trag es unter „Geheime Werte“ ein."; }
            if (ServerGeheim.ImKlartext(d.Befehl) || d.Pruefung is { } pr && pr.Test.Any(ServerGeheim.ImKlartext) || ServerGeheim.ImKlartext(d.DockerText)) return $"{d.Name}: Im Befehl oder Dockerfile steht ein Passwort oder Schlüssel. Nimm einen Platzhalter wie ${{MEIN_PASSWORT}}.";
            if (d.Umgebung.GroupBy(w => w.Name).Any(g => g.Count() > 1)) return $"{d.Name}: Ein Wert steht doppelt in der Liste."; if (d.Nach.Any(a => a.Dienst == d.Name)) return $"{d.Name} kann nicht auf sich selbst warten."; if (!double.IsFinite(d.X + d.Y) || d.X is < 0 or > 8000 || d.Y is < 0 or > 8000) return "Ein Dienst liegt außerhalb des Plans.";
            if (new[] { d.Abbild, d.Nutzer, d.Cpu, d.Ram, d.Neustart, d.Kontext, d.Dockerdatei }.Any(s => s.Any(char.IsControl))) return $"{d.Name}: Eine Angabe enthält ein unerlaubtes Zeichen."; if (d.Befehl.StartsWith('[') && ServerCompose.Liste(d.Befehl) is null) return $"{d.Name}: Der Befehl ist keine gültige Liste.";
            if (d.DockerText.Length > 0 && ServerDatei.OrdnerFehler(d) is { } of) return of;
        }
        return ServerCompose.Abweichung(b);
    }

    /// <summary>T-0825k: Unter diesem Namen fasst Docker Container, Netze und Speicher zusammen. Die Kennung gehört dazu, sonst träfe „Löschen“ jeden anderen Plan mit gleichem Projektnamen.</summary>
    public static string Wirksam(SvBuch b) => $"{(b.Projekt.Length > 40 ? b.Projekt[..40] : b.Projekt)}-{b.Kennung}";
    public static SvDienst? Aktiv(SvBuch b) => b.Dienste.FirstOrDefault(d => d.Name == b.Aktiv);
    public static string Frei(IEnumerable<string> da, string name) { var s = da.ToHashSet(StringComparer.OrdinalIgnoreCase); if (!s.Contains(name)) return name; var i = 2; while (s.Contains(name + i)) i++; return name + i; }
    static int FreierPort(SvBuch b, int ab) { var s = b.Dienste.SelectMany(d => d.Ports).SelectMany(p => Bereich(p.Aussen)).ToHashSet(); while (s.Contains(ab)) ab++; return ab <= 65535 ? ab : throw new InvalidOperationException("Es ist kein Port mehr frei."); }
    static IEnumerable<int> Bereich(string p) { if (!PortForm().IsMatch(p)) return []; var t = p.Split('-'); int a = int.Parse(t[0]), e = int.Parse(t[^1]); return a > e || e > 65535 ? [] : Enumerable.Range(a, e - a + 1); }

    /// <summary>Baustein mit sicherer Vorgabe: feste Version, Grenzen, Zustandsprüfung und Ports nur auf diesem PC.</summary>
    public static SvDienst Neu(SvBuch b, string art)
    {
        if (b.Dienste.Count >= MaxDienste) throw new InvalidOperationException($"Mehr als {MaxDienste} Dienste passen nicht in ein Projekt.");
        string Name(string n) => Frei(b.Dienste.Select(d => d.Name), n); void Netz(SvDienst d, string n) { d.Netze.Add(n); if (b.Netze.All(x => x.Name != n)) b.Netze.Add(new() { Name = n, Intern = n == "intern" }); } string Platz(string n) { n = Frei(b.Speicher.Select(s => s.Name), n); b.Speicher.Add(new() { Name = n }); return n; } SvPort Port(int ab, string innen) => new() { Ip = "127.0.0.1", Aussen = FreierPort(b, ab).ToString(), Innen = innen };
        static SvPruefung Pr(params string[] t) => new() { Test = [.. t], Abstand = "10s", Zeit = "5s", Versuche = "5", Anlauf = "20s" }; var d = new SvDienst { Art = art, Neustart = "unless-stopped", Cpu = "1.0", Ram = "256m", OhneNeueRechte = true };
        switch (art)
        {
            case "web": d.Name = Name("web"); d.Abbild = "nginxinc/nginx-unprivileged:1.31-alpine"; d.Ports.Add(Port(8080, "8080")); d.Ordner.Add(new() { Quelle = "./" + d.Name, Ziel = "/usr/share/nginx/html", Modus = "ro" }); d.Pruefung = Pr("CMD-SHELL", "wget -q -O /dev/null http://127.0.0.1:8080/ || exit 1"); Netz(d, "aussen"); break;
            case "db": d.Name = Name("datenbank"); d.Abbild = "postgres:18-alpine"; d.Ram = "512m"; d.Umgebung = [new() { Name = "POSTGRES_DB", Wert = "app" }, new() { Name = "POSTGRES_USER", Wert = "app" }, new() { Name = "POSTGRES_PASSWORD", Wert = "${" + ServerGeheim.Name(d.Name, "PASSWORT") + ":?fehlt}" }]; d.Ordner.Add(new() { Quelle = Platz(d.Name + "-daten"), Ziel = "/var/lib/postgresql" }); d.Pruefung = Pr("CMD-SHELL", "pg_isready -U app -d app"); Netz(d, "intern"); break;
            case "mariadb": d.Name = Name("datenbank"); d.Abbild = "mariadb:11.8"; d.Ram = "512m"; d.Umgebung = [new() { Name = "MARIADB_DATABASE", Wert = "app" }, new() { Name = "MARIADB_USER", Wert = "app" }, new() { Name = "MARIADB_PASSWORD", Wert = "${" + ServerGeheim.Name(d.Name, "PASSWORT") + ":?fehlt}" }, new() { Name = "MARIADB_RANDOM_ROOT_PASSWORD", Wert = "1" }]; d.Ordner.Add(new() { Quelle = Platz(d.Name + "-daten"), Ziel = "/var/lib/mysql" }); d.Pruefung = Pr("CMD", "healthcheck.sh", "--connect", "--innodb_initialized"); Netz(d, "intern"); break;
            case "speicher": d.Name = Name("zwischenspeicher"); d.Abbild = "valkey/valkey:9-alpine"; d.Ram = "128m"; d.Pruefung = Pr("CMD", "valkey-cli", "ping"); Netz(d, "intern"); break;
            case "node" or "python": d.Name = Name("app"); d.Kontext = "./" + d.Name; d.DockerText = ServerDatei.Vorlage(art); d.Umgebung.Add(new() { Name = "PORT", Wert = "3000" }); d.Ports.Add(Port(3000, "3000")); d.Pruefung = art == "node" ? Pr("CMD", "node", "gesund.js") : Pr("CMD", "python", "gesund.py"); Netz(d, "aussen"); foreach (var x in b.Dienste.Where(x => x.Art is "db" or "mariadb" or "speicher")) { d.Nach.Add(new() { Dienst = x.Name, Bedingung = "service_healthy" }); if (!d.Netze.Contains("intern")) Netz(d, "intern"); } break;
            case "eigen": d.Name = Name("dienst"); d.Abbild = "caddy:2-alpine"; Netz(d, "aussen"); break;
            default: throw new ArgumentException("Diesen Baustein gibt es nicht.");
        }
        b.Dienste.Add(d); b.Aktiv = d.Name; for (var i = 0; ; i++) { double x = 40 + i % 3 * 280, y = 40 + i / 3 * 150; if (b.Dienste.All(o => o == d || Math.Abs(o.X - x) >= B + 20 || Math.Abs(o.Y - y) >= H + 20)) { (d.X, d.Y) = (x, y); break; } } return d;
    }
    public const double B = 210, H = 92;
    /// <summary>Von links nach rechts: Wer auf andere wartet, steht links davon.</summary>
    public static void Ordnen(SvBuch b)
    {
        var tiefe = b.Dienste.ToDictionary(d => d.Name, _ => 0); for (var r = 0; r < b.Dienste.Count; r++) foreach (var d in b.Dienste) foreach (var a in d.Nach) if (tiefe.TryGetValue(a.Dienst, out var t) && t < tiefe[d.Name] + 1 && tiefe[d.Name] + 1 < b.Dienste.Count) tiefe[a.Dienst] = tiefe[d.Name] + 1;
        var spalte = 0; foreach (var g in b.Dienste.GroupBy(d => tiefe[d.Name]).OrderBy(g => g.Key)) { var i = 0; foreach (var d in g) { (d.X, d.Y) = (Math.Min(7700, 40 + (spalte + i / 8) * 290), 40 + i % 8 * 150); i++; } spalte += (i - 1) / 8 + 1; }
    }
    public static void Umbenennen(SvBuch b, SvDienst d, string neu) { if (b.Dienste.Any(x => x != d && x.Name.Equals(neu, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException($"„{neu}“ gibt es schon."); foreach (var a in b.Dienste.SelectMany(x => x.Nach).Where(a => a.Dienst == d.Name)) a.Dienst = neu; if (b.Aktiv == d.Name) b.Aktiv = neu; d.Name = neu; }
    /// <summary>Entfernt den Dienst aus dem Plan. Gespeicherte Daten auf der Platte bleiben.</summary>
    public static void Entfernen(SvBuch b, SvDienst d) { b.Dienste.Remove(d); foreach (var x in b.Dienste) x.Nach.RemoveAll(a => a.Dienst == d.Name); b.Aktiv = b.Dienste.FirstOrDefault()?.Name ?? ""; }
    /// <summary>„von“ wartet auf „nach“. Besteht die Verbindung schon, wird sie gelöst.</summary>
    public static bool Verbinden(SvBuch b, string von, string nach)
    {
        var a = b.Dienste.First(d => d.Name == von); var z = b.Dienste.First(d => d.Name == nach); if (a == z) throw new ArgumentException("Ein Dienst kann nicht auf sich selbst warten."); if (a.Nach.RemoveAll(x => x.Dienst == nach) > 0) return false;
        a.Nach.Add(new() { Dienst = nach, Bedingung = z.Pruefung is null ? "service_started" : "service_healthy" }); if (Kreis(b) is { } k) throw new InvalidOperationException($"Das ergäbe einen Kreis: {k}. So startet keiner der Dienste."); if (a.NetzeRoh.Length == 0 && z.Netze.Count > 0 && !a.Netze.Intersect(z.Netze).Any()) a.Netze.Add(z.Netze[0]); return true;
    }
    public static string? Kreis(SvBuch b)
    {
        var farbe = new Dictionary<string, int>(); var weg = new List<string>(); string? Geh(string n) { if (farbe.GetValueOrDefault(n) == 2) return null; weg.Add(n); if (farbe.GetValueOrDefault(n) == 1) return string.Join(" → ", weg.Skip(weg.IndexOf(n))); farbe[n] = 1; foreach (var a in b.Dienste.FirstOrDefault(d => d.Name == n)?.Nach ?? []) if (Geh(a.Dienst) is { } k) return k; farbe[n] = 2; weg.RemoveAt(weg.Count - 1); return null; }
        foreach (var d in b.Dienste) { weg.Clear(); if (Geh(d.Name) is { } k) return k; } return null;
    }

    // ---------------- Prüfung ----------------

    /// <summary>Diese offiziellen Abbilder geben root nach dem Start selbst ab oder laufen von Anfang an ohne root.</summary>
    static readonly string[] OhneRoot = ["postgres", "mariadb", "mysql", "valkey/valkey", "redis", "nginxinc/nginx-unprivileged", "mongo", "rabbitmq", "memcached"];
    static readonly string[] Datenbanken = ["postgres", "mysql", "mariadb", "redis", "mongo", "valkey/valkey", "memcached"];
    static readonly string[] Gefaehrlich = ["/", "/etc", "/root", "/boot", "/dev", "/proc", "/sys", "/var", "/var/lib/docker", "/usr", "/bin", "/lib", "/home", "/run", "/var/run", "~", "${HOME}", "$HOME", "/Users", "/System", "/Library"];
    static string AbbildName(string a) { var i = a.IndexOf('@'); if (i >= 0) a = a[..i]; var k = a.IndexOf(':', a.LastIndexOf('/') + 1); a = k >= 0 ? a[..k] : a; foreach (var v in new[] { "docker.io/library/", "docker.io/", "library/" }) if (a.StartsWith(v, StringComparison.Ordinal)) return a[v.Length..]; return a; }
    public static string Marke(string a) { if (a.Contains('@')) return "fest"; var k = a.IndexOf(':', a.LastIndexOf('/') + 1); return k < 0 ? "" : a[(k + 1)..]; }
    internal static bool NurHier(string ip) => System.Net.IPAddress.TryParse(ip.Trim('[', ']'), out var a) && System.Net.IPAddress.IsLoopback(a);
    public static bool Offen(SvBuch b) => ServerCompose.Risiken(b).Any(r => r.Offen);
    static bool Systemordner(string q) => Gefaehrlich.Contains(q) || q.StartsWith("/etc/", StringComparison.Ordinal) || WinSystem().IsMatch(q);
    static bool Anschluss(string q) => q.EndsWith("docker.sock", StringComparison.Ordinal) || q.EndsWith("podman.sock", StringComparison.Ordinal) || q.Contains("docker_engine", StringComparison.Ordinal);
    /// <summary>Für diese Quelle gibt es schon eine eigene, deutlichere Warnung.</summary>
    internal static bool EigeneWarnung(string quelle) => Pfad(quelle) is var q && (Anschluss(q) || Systemordner(q));
    static string Pfad(string s) { s = ServerGeheim.MitVorgabe(s); var q = s.Replace('\\', '/').TrimEnd('/'); return q.Length == 0 && s.Length > 0 ? "/" : q; }

    public static List<SvFund> Pruefen(SvBuch b)
    {
        var l = ServerCompose.Risiken(b).Where(r => r.Id != "port").Select(r => new SvFund(r.Id, r.Schwer, r.Dienst, r.Text, r.Rat)).ToList(); if (Kreis(b) is { } kreis) l.Add(new("kreis", true, "", $"Die Dienste warten im Kreis aufeinander: {kreis}.", "Löse eine der Verbindungen im Plan."));
        var ports = b.Dienste.SelectMany(d => d.Ports.SelectMany(p => Bereich(p.Aussen).Take(1000).Select(n => (D: d, P: p, N: n, Ip: p.Ip.Trim('[', ']') is "" or "0.0.0.0" or "::" ? "" : p.Ip, Pr: p.Proto.Length == 0 ? "tcp" : p.Proto)))).ToList();
        foreach (var g in ports.GroupBy(p => (p.N, p.Pr)).Where(g => g.Count() > 1 && (g.Any(x => x.Ip == "") || g.GroupBy(x => x.Ip).Any(x => x.Count() > 1))).Take(20)) l.Add(new("port-doppelt", true, g.Last().D.Name, $"Port {g.Key.N} ist doppelt belegt: {string.Join(" und ", g.Select(x => x.D.Name).Distinct())}.", "Gib einem der Dienste einen anderen Port außen.", g.Last().P.Roh.Length == 0 && !g.Last().P.Aussen.Contains('-') ? "port:" + g.Last().D.Ports.IndexOf(g.Last().P) : ""));
        foreach (var d in b.Dienste)
        {
            void F(string id, bool schwer, string text, string rat, string fix = "") => l.Add(new(id, schwer, d.Name, text, rat, fix)); var name = AbbildName(d.Abbild); var baut = d.Kontext.Length > 0 || d.BauRoh.Length > 0; var rest = ServerCompose.Karte(d.Rest);
            foreach (var (p, i) in d.Ports.Select((p, i) => (p, i)).Where(x => !NurHier(x.p.Ip))) F("port-offen", Datenbanken.Contains(name), $"Port {(p.Aussen.Length > 0 ? p.Aussen : p.Innen)} ist für andere Geräte im Netz offen.", "Nur auf diesem PC erreichbar machen (127.0.0.1). Für Zugriff von außen gehört ein Webserver mit Verschlüsselung davor.", p.Roh.Length == 0 ? "lokal:" + i : "");
            if (!baut && d.Abbild.Length == 0 && !rest.ContainsKey("extends")) F("ohne-abbild", true, "Es fehlt ein Abbild oder ein Ordner mit Dockerfile.", "Trag zum Beispiel caddy:2-alpine ein."); if (d.Abbild.Length > 0 && !baut && !Platzhalter(d.Abbild) && Marke(d.Abbild) is "" or "latest" && d.Abbild.Length > 0 && !baut) F("latest", false, $"{d.Abbild} hat keine feste Version.", "Nenne eine Version, sonst ändert sich der Dienst beim nächsten Laden unbemerkt.");
            if (d.Nutzer.Split(':')[0] is "root" or "0") F("root", true, "Der Dienst läuft ausdrücklich als root.", "Nimm einen Nutzer ohne besondere Rechte, zum Beispiel 1000:1000."); else if (d.Nutzer.Length == 0 && (baut ? d.DockerText.Length == 0 || !ServerDatei.OhneRoot(d.DockerText) : d.Abbild.Length > 0 && !OhneRoot.Contains(name))) F("root", false, "Der Dienst läuft vermutlich als root.", "Trag unter „Nutzer“ eine Nummer ein, wenn das Abbild es erlaubt, zum Beispiel 1000:1000.");
            var grenzen = ServerCompose.Karte(ServerCompose.Karte(ServerCompose.Karte(rest.GetValueOrDefault("deploy") ?? "").GetValueOrDefault("resources") ?? "").GetValueOrDefault("limits") ?? ""); if (d.Ram.Length == 0 && !grenzen.ContainsKey("memory") || d.Cpu.Length == 0 && !grenzen.ContainsKey("cpus")) F("grenzen", false, "Es fehlt eine Grenze für Speicher oder Prozessor.", "Ohne Grenze kann ein Dienst den ganzen PC ausbremsen.", grenzen.Count == 0 ? "grenzen" : "");
            if (d.Pruefung is null && !ServerDatei.HatPruefung(d.DockerText)) F("zustand", false, "Es gibt keine Zustandsprüfung.", "Docker merkt sonst nicht, wenn der Dienst hängt."); if (d.Nach.Any(a => a.Bedingung == "service_healthy" && b.Dienste.FirstOrDefault(x => x.Name == a.Dienst) is { Pruefung: null } z && !ServerDatei.HatPruefung(z.DockerText))) F("warten", true, "Der Dienst wartet auf „gesund“, der andere hat aber keine Zustandsprüfung.", "Ergänze dort eine Prüfung oder warte nur auf „gestartet“.", "warten");
            foreach (var a in d.Nach.Where(a => b.Dienste.All(x => x.Name != a.Dienst))) F("fehlt", true, $"Der Dienst wartet auf „{a.Dienst}“, den es nicht gibt.", "Löse die Verbindung.", "fehlt:" + a.Dienst);
            foreach (var n in d.Netze.Where(n => n != "default" && b.Netze.All(x => x.Name != n))) F("netz", true, $"Das Netz „{n}“ ist nicht angelegt.", "Leg es an oder nimm ein anderes.", "netz:" + n); if (d.Netze.Count > 0 && d.Ports.Count > 0 && d.Netze.All(n => b.Netze.Any(x => x.Name == n && x.Intern))) F("netz-intern", true, "Der Dienst hat einen Port, hängt aber nur an internen Netzen. Von außen kommt niemand hin.", "Verbinde ihn zusätzlich mit einem Netz, das nicht intern ist.");
            if (d.Kontext.Length > 0 && Systemordner(Pfad(d.Kontext))) F("systemordner", true, $"Der Bau bekommt den Systemordner {d.Kontext}.", "Nimm einen eigenen Ordner im Projekt.");
            foreach (var o in d.Ordner)
            {
                var q = Pfad(o.Quelle); if (Anschluss(q)) F("socket", true, "Der Dienst bekommt den Docker-Anschluss und damit die volle Kontrolle über diesen Rechner.", "Entferne den Ordner, außer du vertraust dem Programm vollständig.");
                else if (Systemordner(q)) F("systemordner", true, $"Der Dienst bekommt den Systemordner {o.Quelle}.", "Gib nur den einen Ordner frei, den der Dienst braucht.");
                if (NameForm().IsMatch(o.Quelle) && b.Speicher.All(s => s.Name != o.Quelle)) F("speicher", true, $"Der Speicher „{o.Quelle}“ ist nicht angelegt.", "Leg ihn an.", "speicher:" + o.Quelle); if (name == "postgres" && int.TryParse(Marke(d.Abbild).Split('.', '-')[0], out var pg) && pg >= 18 && o.Ziel.TrimEnd('/') == "/var/lib/postgresql/data") F("postgres-18", true, "Ab PostgreSQL 18 liegen die Daten unter /var/lib/postgresql.", "Ändere den Ordner im Container, sonst landen die Daten nicht im Speicher.");
            }
            foreach (var w in d.Umgebung.Where(w => ServerGeheim.Dollar(w.Wert))) F("dollar", false, $"{w.Name} enthält ein einzelnes $. Docker hält das für einen Platzhalter.", "Schreib $$, wenn ein echtes Dollarzeichen gemeint ist.", "dollar:" + w.Name); if (d.DockerText.Length > 0) foreach (var f in ServerDatei.Pruefen(d.DockerText)) F("dockerfile", f.Schwer, f.Text, f.Rat);
        }
        return [.. l.OrderByDescending(f => f.Schwer)];
    }

    /// <summary>Behebt einen Fund, wenn es dafür genau eine richtige Änderung gibt.</summary>
    public static void Beheben(SvBuch b, SvFund f)
    {
        var d = b.Dienste.FirstOrDefault(x => x.Name == f.Dienst); if (d is null || f.Behebung.Length == 0) throw new InvalidOperationException("Das lässt sich nicht automatisch beheben."); var i = f.Behebung.IndexOf(':'); var (art, w) = i < 0 ? (f.Behebung, "") : (f.Behebung[..i], f.Behebung[(i + 1)..]);
        switch (art)
        {
            case "lokal": { var p = d.Ports[int.Parse(w)]; p.Ip = "127.0.0.1"; if (p.Aussen.Length == 0) p.Aussen = p.Innen; break; }
            case "port": { var p = d.Ports[int.Parse(w)]; p.Aussen = FreierPort(b, int.Parse(p.Aussen) + 1).ToString(); break; }
            case "grenzen": if (d.Ram.Length == 0) d.Ram = "512m"; if (d.Cpu.Length == 0) d.Cpu = "1.0"; break;
            case "warten": foreach (var a in d.Nach.Where(a => a.Bedingung == "service_healthy" && b.Dienste.FirstOrDefault(x => x.Name == a.Dienst) is { Pruefung: null })) { if (a.Roh.Length > 0) throw new InvalidOperationException("Die Verbindung hat eine eigene Angabe. Löse sie im Plan und verbinde neu."); a.Bedingung = "service_started"; } break;
            case "fehlt": d.Nach.RemoveAll(a => a.Dienst == w); break; case "netz": b.Netze.Add(new() { Name = w }); break; case "speicher": b.Speicher.Add(new() { Name = w }); break; case "dollar": { var e = d.Umgebung.First(x => x.Name == w); e.Wert = ServerGeheim.DollarFest(e.Wert); break; }
            default: throw new InvalidOperationException("Das lässt sich nicht automatisch beheben.");
        }
    }

    // ---------------- Plan ----------------

    static string Kurz(string s, int n) => s.Length > n ? s[..(n - 1)] + "…" : s;
    public static Scene Szene(SvBuch b, IReadOnlyDictionary<string, string>? stand = null)
    {
        var p = new List<Prim>(); var hits = new Dictionary<string, (double X, double Y, double W, double H)>(); foreach (var d in b.Dienste) foreach (var a in d.Nach) if (b.Dienste.FirstOrDefault(x => x.Name == a.Dienst) is { } z) Pfeil(p, (d.X, d.Y, B, H), (z.X, z.Y, B, H), "#8C929B", a.Bedingung == "service_started");
        foreach (var d in b.Dienste)
        {
            var farbe = Arten.FirstOrDefault(a => a.Id == d.Art).Farbe ?? "#A3A7AE"; hits[d.Name] = (d.X, d.Y, B, H); p.Add(new PRect(d.X, d.Y, B, H, "#1B1D22", "#3A3E46", 8, ItemId: d.Name)); p.Add(new PRect(d.X, d.Y + 10, 4, H - 20, farbe)); p.Add(new PText(d.X + 16, d.Y + 25, Kurz(d.Name, 21), 15, "#F2F0EA", true, -1)); p.Add(new PText(d.X + 16, d.Y + 45, Kurz(d.Abbild.Length > 0 ? d.Abbild : d.Kontext.Length > 0 ? "Dockerfile in " + d.Kontext : "eigener Bau", 29), 12, "#B8BCC4", false, -1));
            p.Add(new PText(d.X + 16, d.Y + 63, d.Ports.Count == 0 ? "kein Port nach außen" : Kurz("Port " + string.Join(", ", d.Ports.Select(x => x.Aussen.Length > 0 ? x.Aussen : x.Innen)) + (d.Ports.Any(x => !NurHier(x.Ip)) ? ", offen im Netz" : ""), 29), 12, d.Ports.Any(x => !NurHier(x.Ip)) ? "#E0A35C" : "#B8BCC4", false, -1)); var s = stand?.GetValueOrDefault(d.Name); p.Add(new PText(d.X + 16, d.Y + 81, Kurz(s ?? (d.Netze.Count > 0 ? "Netz " + string.Join(", ", d.Netze) : "Netz automatisch"), 29), 12, s is null ? "#9CA1A9" : "#E8C767", false, -1));
        }
        return new(Math.Max(400, b.Dienste.Select(d => d.X + B + 40).DefaultIfEmpty(400).Max()), Math.Max(260, b.Dienste.Select(d => d.Y + H + 40).DefaultIfEmpty(260).Max()), 0, 0, p, hits);
    }
    /// <summary>Verbindung mit Pfeilspitze von Kasten zu Kasten, gemeinsam mit dem Ablaufplan der Chatbots.</summary>
    public static void Pfeil(List<Prim> p, (double X, double Y, double B, double H) a, (double X, double Y, double B, double H) z, string farbe, bool strich = false)
    {
        static (double X, double Y) Rand((double X, double Y, double B, double H) k, double tx, double ty) { double vx = k.X + k.B / 2, vy = k.Y + k.H / 2, dx = tx - vx, dy = ty - vy; if (dx == 0 && dy == 0) return (vx, vy); var s = Math.Min(dx == 0 ? double.MaxValue : k.B / 2 / Math.Abs(dx), dy == 0 ? double.MaxValue : k.H / 2 / Math.Abs(dy)); return (vx + dx * s, vy + dy * s); }
        var s = Rand(a, z.X + z.B / 2, z.Y + z.H / 2); var e = Rand(z, a.X + a.B / 2, a.Y + a.H / 2); p.Add(new PLine(s.X, s.Y, e.X, e.Y, farbe, 1.6, strich)); var w = Math.Atan2(e.Y - s.Y, e.X - s.X); foreach (var v in new[] { 0.45, -0.45 }) p.Add(new PLine(e.X, e.Y, e.X - 11 * Math.Cos(w + v), e.Y - 11 * Math.Sin(w + v), farbe, 1.8));
    }

    public static SvBuch Beispiel() { var b = new SvBuch { Projekt = "notizen" }; Neu(b, "db"); Neu(b, "speicher"); Neu(b, "node"); var w = Neu(b, "web"); w.Nach.Add(new() { Dienst = "app", Bedingung = "service_healthy" }); Ordnen(b); b.Aktiv = "app"; return b; }
}
