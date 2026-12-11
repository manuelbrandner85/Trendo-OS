using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Sys.Geraete;
using static Trendo.Core.Wissen.TimelineKit;

namespace Trendo.Core.Haus;

public sealed class NpGeraet
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Art { get; set; } = "PC";
    public string Ort { get; set; } = "";
    public double X { get; set; }
    public double Y { get; set; }
    public int Ports { get; set; } = 1;
    /// <summary>PoE-Quelle: Budget in Watt (0 = kein PoE) und höchste Klasse je Port.</summary>
    public double PoeBudget { get; set; }
    public int PoeBis { get; set; } = 4;
    /// <summary>PoE-Verbraucher: Klasse 1 bis 8, 0 = braucht kein PoE.</summary>
    public int PoeKlasse { get; set; }
    public string Ip { get; set; } = "";
    public string Ip6 { get; set; } = "";
}

public sealed class NpKabel
{
    public string Id { get; set; } = "";
    public string Von { get; set; } = "";
    public int VonPort { get; set; } = 1;
    public string Nach { get; set; } = "";
    public int NachPort { get; set; } = 1;
    public string Typ { get; set; } = "Cat 6A";
    public double Meter { get; set; } = 10;
}

public sealed class NpNetz
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Vlan { get; set; }
    public string Cidr { get; set; } = "";
    public string Cidr6 { get; set; } = "";
    public string Gateway { get; set; } = "";
    public string DhcpVon { get; set; } = "";
    public string DhcpBis { get; set; } = "";
}

public sealed class NpBuch
{
    public string Titel { get; set; } = "";
    /// <summary>Zuschlag auf die Kabelmeter in Prozent.</summary>
    public double Reserve { get; set; } = 10;
    public List<NpGeraet> Geraete { get; set; } = [];
    public List<NpKabel> Kabel { get; set; } = [];
    public List<NpNetz> Netze { get; set; } = [];
}

public sealed record NpBefund(bool Fehler, string Text, string ZielId = "");
public sealed record NpPoe(NpGeraet Quelle, double Bedarf, int Verbraucher) { public bool Passt => Bedarf <= Quelle.PoeBudget; }
public sealed record NpMaterial(string Art, int Anzahl, double Meter, string Hinweis);

/// <summary>T-0823a STUDIO-NETPLAN-01 „Netzwerk planen“: Zeichnung, Ports, Adressplan, Prüfung, PoE und Materialliste. Reine Planung – das Programm sucht und berührt keine Geräte.</summary>
public static class Netzplan
{
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public const double B = 152, H = 64;
    /// <summary>Schriftgrößen in der Zeichnung; ab <see cref="Lesbar"/> (Bildschirm-Zoom) haben Namen mindestens 12 und Adressen 11 Pixel.</summary>
    public const double NameGroesse = 14, AdressGroesse = 13, PortGroesse = 9, Lesbar = 0.86;
    const double Schritt = B + 24;
    static int Ebene(NpGeraet g) => Arten.FirstOrDefault(a => a.Name == g.Art) is { Name: not null } a ? a.Ebene : 3;
    /// <summary>Geräte je Reihe: vier, bei vielen Geräten so viele, dass der Plan etwa quadratisch bleibt.</summary>
    static int Spalten(int n) => Math.Max(4, (int)Math.Ceiling(Math.Sqrt(n)));

    /// <summary>Gerätearten mit üblicher Portzahl und Ebene im Plan (0 oben).</summary>
    public static readonly (string Name, int Ports, int Ebene)[] Arten =
        [("Router", 4, 0), ("Firewall", 4, 0), ("Switch", 8, 1), ("Patchfeld", 24, 2), ("Access Point", 1, 3), ("Server", 2, 3), ("NAS", 1, 3), ("PC", 1, 3), ("Drucker", 1, 3), ("Kamera", 1, 3), ("Telefon", 2, 3), ("Sonstiges", 1, 3)];
    public static readonly string[] Kabeltypen = ["Cat 5e", "Cat 6", "Cat 6A", "Cat 7", "LWL OM3", "LWL OM4", "LWL OS2", "WLAN"];
    /// <summary>Leistung, die der Switch je Klasse bereitstellen muss (W), Index = Klasse.</summary>
    public static readonly double[] PoeWatt = [0, 4, 7, 15.4, 30, 45, 60, 75, 90];
    static readonly double[] PoeGeraet = [0, 3.84, 6.49, 12.95, 25.5, 40, 51, 62, 71.3];
    public static string PoeText(int k) => k == 0 ? "kein PoE" : $"Klasse {k}: bis {HausZahl.Text(PoeGeraet[k])} W";

    public static readonly FachQuelle[] Quellen =
    [
        new("Netzgrößen", "2^(32 − Präfix) Adressen, ohne Netz- und Broadcast-Adresse", "RFC 4632", "2006"),
        new("Verbindungsnetz /31", "beide Adressen nutzbar", "RFC 3021", "abgerufen 07.12.2026"),
        new("Private Bereiche", "10/8, 172.16/12, 192.168/16; IPv6 fc00::/7", "RFC 1918 und RFC 4193", "1996 und 2005"),
        new("IPv6-Netz", "/64 je Netz, sonst keine automatische Adresse", "RFC 4291 Abschnitt 2.5.1 und 2.6.1", "abgerufen 07.12.2026"),
        new("VLAN-Nummer", "1 bis 4094", "IEEE 802.1Q (12 Bit, 0 und 4095 reserviert)", "Grenzwert"),
        new("Kupferkabel", "höchstens 100 m je Strecke samt Patchkabel", "IEEE 802.3, Twisted Pair", "Grenzwert"),
        new("PoE am Switch", "Klasse 1 bis 8: 4, 7, 15,4, 30, 45, 60, 75, 90 W", "IEEE 802.3af/at/bt, Überblick Ethernet Alliance und Wikipedia", "abgerufen 07.12.2026"),
    ];

    // ---------------- Dokument ----------------

    public static NpBuch Lesen(JsonObject o)
    {
        var b = BizJson.From<NpBuch>(o);
        static BizDatenException Kaputt(string was) => new(was + " Trendo hat nichts überschrieben.");
        var ids = new HashSet<string>();
        foreach (var g in b.Geraete)
        {
            if (g.Id.Length == 0 || !ids.Add(g.Id)) throw Kaputt("Zwei Geräte haben dieselbe Kennung.");
            if (g.Ports is < 1 or > 512 || g.PoeKlasse is < 0 or > 8 || g.PoeBis is < 1 or > 8 || !double.IsFinite(g.X + g.Y) || Math.Abs(g.X) > 20000 || Math.Abs(g.Y) > 20000) throw Kaputt($"Gerät „{g.Name}“ hat ungültige Werte.");
        }
        if (b.Kabel.Any(k => !ids.Contains(k.Von) || !ids.Contains(k.Nach))) throw Kaputt("Ein Kabel führt zu einem Gerät, das es nicht gibt.");
        return b;
    }
    public static JsonObject Json(NpBuch b) => BizJson.To(b);
    public static JsonObject Neu() => Json(new NpBuch { Titel = "Mein Netz" });

    public static NpGeraet NeuesGeraet(NpBuch b, string art, string name = "")
    {
        if (b.Geraete.Count >= 500) throw new InvalidOperationException("Mehr als 500 Geräte gehen nicht.");
        var a = Arten.FirstOrDefault(x => x.Name.Equals(art, StringComparison.OrdinalIgnoreCase)); if (a.Name is null) throw new ArgumentException($"Die Geräteart „{GeraeteRechte.Einzeilig(art, 30)}“ gibt es nicht.");
        name = GeraeteRechte.Einzeilig(name, 60);
        if (name.Length == 0) { var n = 1; while (b.Geraete.Any(g => g.Name == $"{a.Name} {n}")) n++; name = $"{a.Name} {n}"; }
        var spalten = Spalten(b.Geraete.Count); var platz = 0; double x, y;
        do { x = 20 + platz % spalten * Schritt; y = 20 + (a.Ebene + platz / spalten) * 120.0; platz++; } while (b.Geraete.Any(g => Math.Abs(g.Y - y) < H + 8 && Math.Abs(g.X - x) < B + 4));
        var neu = new NpGeraet { Id = BizJson.NewId("ng"), Name = name, Art = a.Name, Ports = a.Ports, X = x, Y = y, PoeKlasse = a.Name is "Access Point" ? 4 : a.Name is "Kamera" ? 3 : a.Name is "Telefon" ? 2 : 0 };
        b.Geraete.Add(neu); return neu;
    }

    static int Plaetze(NpGeraet g) => g.Art == "Patchfeld" ? 2 : 1;
    public static int Belegt(NpBuch b, string id, int port, string? ohne = null) => b.Kabel.Where(k => k.Id != ohne && k.Typ != "WLAN").Sum(k => (k.Von == id && k.VonPort == port ? 1 : 0) + (k.Nach == id && k.NachPort == port ? 1 : 0));
    public static int? FreierPort(NpBuch b, NpGeraet g) { for (var p = 1; p <= g.Ports; p++) if (Belegt(b, g.Id, p) == 0) return p; return null; }

    public static NpKabel Verbinden(NpBuch b, string von, string nach, string typ = "Cat 6A", double meter = 10)
    {
        if (von == nach) throw new ArgumentException("Ein Kabel braucht zwei verschiedene Geräte.");
        var a = b.Geraete.First(g => g.Id == von); var z = b.Geraete.First(g => g.Id == nach);
        if (!Kabeltypen.Contains(typ)) throw new ArgumentException("Diesen Kabeltyp gibt es nicht.");
        int P(NpGeraet g) => typ == "WLAN" ? 1 : FreierPort(b, g) ?? throw new ArgumentException($"„{g.Name}“ hat keinen freien Port mehr ({g.Ports} belegt).");
        var k = new NpKabel { Id = BizJson.NewId("nk"), Von = von, VonPort = P(a), Nach = nach, NachPort = P(z), Typ = typ, Meter = meter };
        b.Kabel.Add(k); return k;
    }

    public static void Loeschen(NpBuch b, string geraet) { b.Geraete.RemoveAll(g => g.Id == geraet); b.Kabel.RemoveAll(k => k.Von == geraet || k.Nach == geraet); }

    /// <summary>Plan ordnen: Router oben, darunter Switches, Patchfelder und Endgeräte; Endgeräte stehen nahe an ihrem Switch.</summary>
    public static void Ordnen(NpBuch b)
    {
        double y = 20; var platz = new Dictionary<string, double>();
        var groesste = b.Geraete.GroupBy(Ebene).Select(g => g.Count()).DefaultIfEmpty(1).Max(); var spalten = Spalten(groesste); var breit = Math.Min(spalten, groesste);
        foreach (var e in b.Geraete.GroupBy(Ebene).OrderBy(g => g.Key))
        {
            double Nachbar(NpGeraet g) => b.Kabel.Where(k => k.Von == g.Id || k.Nach == g.Id).Select(k => platz.GetValueOrDefault(k.Von == g.Id ? k.Nach : k.Von, 1e9)).DefaultIfEmpty(1e9).Min();
            var l = e.Select(g => (G: g, N: Nachbar(g))).OrderBy(x => x.N).ThenBy(x => x.G.Name, StringComparer.CurrentCultureIgnoreCase).Select(x => x.G).ToList();
            // Reihen mittig; jede zweite Reihe um eine halbe Breite versetzt, damit Kabel zwischen den Geräten hindurchlaufen
            for (var i = 0; i < l.Count; i++)
            {
                var reihe = i / spalten; var links = (breit - Math.Min(spalten, l.Count - reihe * spalten)) / 2.0;
                if (l.Count > spalten) links = Math.Floor(links) + reihe % 2 * 0.5;
                l[i].X = Math.Round(20 + (links + i % spalten) * Schritt); l[i].Y = y + reihe * (H + 46); platz[l[i].Id] = l[i].X;
            }
            y += (l.Count - 1) / spalten * (H + 46) + H + 56;
        }
    }

    // ---------------- Adressen ----------------

    public static NpNetz? NetzVon(NpBuch b, string ip)
    {
        if (!IpNetz.Adresse(ip, out var v6, out var a)) return null;
        return b.Netze.Select(n => (N: n, I: Netz(v6 ? n.Cidr6 : n.Cidr))).Where(x => x.I is { } i && i.V6 == v6 && i.Enthaelt(a)).OrderByDescending(x => x.I!.Praefix).Select(x => x.N).FirstOrDefault();
    }
    static IpNetz? Netz(string cidr) { if (cidr.Length == 0) return null; try { return IpNetz.Lesen(cidr); } catch (ArgumentException) { return null; /* ungültige Netze meldet Pruefen() */ } }

    /// <summary>Nächste freie Adresse im Netz – nicht Gateway, nicht im DHCP-Bereich, nicht vergeben.</summary>
    public static string FreieIp(NpBuch b, NpNetz n)
    {
        var netz = IpNetz.Lesen(n.Cidr); var weg = new HashSet<UInt128>();
        foreach (var t in b.Geraete.Select(g => g.Ip).Append(n.Gateway)) if (IpNetz.Adresse(t, out _, out var a)) weg.Add(a);
        var dhcp = IpNetz.Adresse(n.DhcpVon, out _, out var v) & IpNetz.Adresse(n.DhcpBis, out _, out var e);
        for (var i = netz.Erste; i <= netz.Letzte; i++)
        {
            if (dhcp && i >= v && i <= e) { i = e; continue; }
            if (!weg.Contains(i)) return IpNetz.Text(i, netz.V6);
        }
        throw new InvalidOperationException($"In „{n.Name}“ ist keine feste Adresse mehr frei.");
    }

    // ---------------- Prüfung ----------------

    public static List<NpBefund> Pruefen(NpBuch b)
    {
        var l = new List<NpBefund>(); void F(string t, string id = "") => l.Add(new(true, t, id)); void W(string t, string id = "") => l.Add(new(false, t, id));
        var netze = new List<(NpNetz N, IpNetz I)>();
        foreach (var n in b.Netze)
        {
            if (n.Vlan is < 0 or > 4094) F($"Netz „{n.Name}“: VLAN {n.Vlan} gibt es nicht (1 bis 4094).", n.Id);
            foreach (var (c, v6) in new[] { (n.Cidr, false), (n.Cidr6, true) })
            {
                if (c.Length == 0) continue;
                try
                {
                    var i = IpNetz.Lesen(c); if (i.V6 != v6) { F($"Netz „{n.Name}“: {c} steht im falschen Feld.", n.Id); continue; }
                    netze.Add((n, i)); if (v6 && i.Praefix != 64) W($"Netz „{n.Name}“: IPv6-Netze sind /64, sonst vergeben Geräte sich keine Adresse.", n.Id);
                }
                catch (ArgumentException e) { F($"Netz „{n.Name}“: {e.Message}", n.Id); }
            }
            if (netze.FirstOrDefault(x => x.N == n && !x.I.V6).I is not { } i4) continue;
            bool Drin(string ip) => IpNetz.Adresse(ip, out var s, out var a) && !s && a >= i4.Erste && a <= i4.Letzte;
            if (n.Gateway.Length > 0 && !Drin(n.Gateway)) F($"Netz „{n.Name}“: Das Gateway {n.Gateway} liegt nicht im Netz {i4}.", n.Id);
            if (n.DhcpVon.Length + n.DhcpBis.Length > 0)
            {
                if (!Drin(n.DhcpVon) || !Drin(n.DhcpBis)) F($"Netz „{n.Name}“: Der DHCP-Bereich liegt nicht im Netz {i4}.", n.Id);
                else { IpNetz.Adresse(n.DhcpVon, out _, out var v); IpNetz.Adresse(n.DhcpBis, out _, out var e); if (v > e) F($"Netz „{n.Name}“: Der DHCP-Bereich ist verkehrt herum.", n.Id); else if (IpNetz.Adresse(n.Gateway, out _, out var g) && g >= v && g <= e) F($"Netz „{n.Name}“: Das Gateway liegt im DHCP-Bereich.", n.Id); }
            }
        }
        for (var i = 0; i < netze.Count; i++) for (var j = i + 1; j < netze.Count; j++) if (netze[i].N != netze[j].N && netze[i].I.Ueberlappt(netze[j].I)) F($"„{netze[i].N.Name}“ und „{netze[j].N.Name}“ überschneiden sich ({netze[i].I}, {netze[j].I}).", netze[j].N.Id);
        foreach (var g in b.Netze.Where(n => n.Vlan > 0).GroupBy(n => n.Vlan).Where(g => g.Count() > 1)) F($"VLAN {g.Key} ist doppelt vergeben: {string.Join(", ", g.Select(n => n.Name))}.", g.Last().Id);

        var ips = new Dictionary<(bool, UInt128), NpGeraet>();
        foreach (var g in b.Geraete) foreach (var t in new[] { g.Ip, g.Ip6 })
        {
            if (t.Length == 0) continue;
            if (!IpNetz.Adresse(t, out var v6, out var a)) { F($"{g.Name}: „{t}“ ist keine gültige Adresse.", g.Id); continue; }
            if (!ips.TryAdd((v6, a), g)) F($"{t} ist doppelt vergeben: {ips[(v6, a)].Name} und {g.Name}.", g.Id);
            if (netze.Count == 0) continue;
            if (NetzVon(b, t) is not { } n) { W($"{g.Name}: {t} gehört zu keinem Netz im Plan.", g.Id); continue; }
            var i = netze.First(x => x.N == n && x.I.V6 == v6).I;
            if (a < i.Erste || a > i.Letzte) F($"{g.Name}: {t} ist die Netz- oder Broadcast-Adresse von „{n.Name}“.", g.Id);
            else if (!v6 && IpNetz.Adresse(n.DhcpVon, out _, out var v) && IpNetz.Adresse(n.DhcpBis, out _, out var e) && a >= v && a <= e) W($"{g.Name}: {t} liegt im DHCP-Bereich von „{n.Name}“.", g.Id);
            else if (!v6 && t == n.Gateway && g.Art is not ("Router" or "Firewall" or "Switch")) F($"{g.Name}: {t} ist schon das Gateway von „{n.Name}“.", g.Id);
        }
        foreach (var k in b.Kabel)
        {
            var a = b.Geraete.First(g => g.Id == k.Von); var z = b.Geraete.First(g => g.Id == k.Nach);
            if (k.Typ == "WLAN") continue;
            foreach (var (g, p) in new[] { (a, k.VonPort), (z, k.NachPort) }) if (p < 1 || p > g.Ports) F($"{g.Name} hat keinen Port {p}.", k.Id);
        }
        foreach (var (namen, kabel) in Strecken(b))
            if (kabel.Sum(k => k.Meter) is > 100 and var m) F($"{string.Join(" – ", namen)}: {(kabel.Count > 1 ? string.Join(" + ", kabel.Select(k => HausZahl.Text(k.Meter))) + " = " : "")}{HausZahl.Text(m)} m sind zu lang, Kupferkabel gehen bis 100 m{(kabel.Count > 1 ? " für die ganze Strecke" : "")}.", kabel[0].Id);
        foreach (var g in b.Geraete) for (var p = 1; p <= g.Ports; p++) if (Belegt(b, g.Id, p) > Plaetze(g)) F($"{g.Name}: Port {p} ist doppelt belegt.", g.Id);
        foreach (var g in b.Geraete.Where(g => b.Geraete.Count > 1 && b.Kabel.All(k => k.Von != g.Id && k.Nach != g.Id))) W($"{g.Name} ist nicht verbunden.", g.Id);
        foreach (var p in Poe(b).Where(p => !p.Passt)) F($"{p.Quelle.Name}: PoE reicht nicht – {HausZahl.Text(p.Bedarf)} W gebraucht, {HausZahl.Text(p.Quelle.PoeBudget)} W vorhanden.", p.Quelle.Id);
        foreach (var g in b.Geraete.Where(g => g.PoeKlasse > 0))
            if (PoeQuelle(b, g) is not { } q) W($"{g.Name} braucht PoE, hängt aber an keinem PoE-Switch.", g.Id);
            else if (g.PoeKlasse > q.PoeBis) F($"{g.Name} braucht PoE-Klasse {g.PoeKlasse}, {q.Name} liefert nur bis Klasse {q.PoeBis}.", g.Id);
        if (Schleife(b)) W("Im Plan gibt es einen Ring. Das geht nur, wenn die Switches STP können und es eingeschaltet ist.");
        return [.. l.OrderByDescending(x => x.Fehler)];
    }

    /// <summary>Kupferstrecken von aktivem Gerät zu aktivem Gerät. Ein Patchfeld verstärkt nichts: Kabel am selben Port gehören zu einer Strecke.</summary>
    static List<(List<string> Namen, List<NpKabel> Kabel)> Strecken(NpBuch b)
    {
        var geraet = b.Geraete.ToDictionary(g => g.Id); var cat = b.Kabel.Where(k => k.Typ.StartsWith("Cat", StringComparison.Ordinal)).ToList(); var fertig = new HashSet<string>(); var l = new List<(List<string>, List<NpKabel>)>();
        foreach (var start in cat)
        {
            if (!fertig.Add(start.Id)) continue;
            var namen = new List<string> { geraet[start.Von].Name, geraet[start.Nach].Name }; var kabel = new List<NpKabel> { start };
            foreach (var hinten in new[] { true, false })
            {
                var (id, port) = hinten ? (start.Nach, start.NachPort) : (start.Von, start.VonPort);
                while (geraet[id].Art == "Patchfeld" && cat.FirstOrDefault(x => !fertig.Contains(x.Id) && (x.Von == id && x.VonPort == port || x.Nach == id && x.NachPort == port)) is { } k)
                {
                    fertig.Add(k.Id); (id, port) = k.Von == id && k.VonPort == port ? (k.Nach, k.NachPort) : (k.Von, k.VonPort);
                    if (hinten) { namen.Add(geraet[id].Name); kabel.Add(k); } else { namen.Insert(0, geraet[id].Name); kabel.Insert(0, k); }
                }
            }
            l.Add((namen, kabel));
        }
        return l;
    }

    /// <summary>PoE-Quelle eines Geräts: entlang der Kabel, durch Patchfelder am selben Port hindurch.</summary>
    public static NpGeraet? PoeQuelle(NpBuch b, NpGeraet g)
    {
        foreach (var start in b.Kabel.Where(k => (k.Von == g.Id || k.Nach == g.Id) && k.Typ.StartsWith("Cat", StringComparison.Ordinal)))
        {
            var k = start; var hier = g.Id; var weg = new HashSet<string>();
            while (weg.Add(k.Id))
            {
                var (id, port) = k.Von == hier ? (k.Nach, k.NachPort) : (k.Von, k.VonPort); var n = b.Geraete.First(x => x.Id == id);
                if (n.PoeBudget > 0) return n;
                if (n.Art != "Patchfeld" || b.Kabel.FirstOrDefault(x => x.Id != k.Id && x.Typ.StartsWith("Cat", StringComparison.Ordinal) && (x.Von == id && x.VonPort == port || x.Nach == id && x.NachPort == port)) is not { } weiter) break;
                k = weiter; hier = id;
            }
        }
        return null;
    }

    public static List<NpPoe> Poe(NpBuch b)
    {
        var v = b.Geraete.Where(g => g.PoeKlasse > 0).Select(g => (G: g, Q: PoeQuelle(b, g))).Where(x => x.Q is not null).ToList();
        return b.Geraete.Where(g => g.PoeBudget > 0).Select(q => new NpPoe(q, v.Where(x => x.Q == q).Sum(x => PoeWatt[x.G.PoeKlasse]), v.Count(x => x.Q == q))).ToList();
    }

    /// <summary>Ring im Netz: Patchfelder zählen je Port als eigener Punkt, weil sie Ports nicht miteinander verbinden.</summary>
    static bool Schleife(NpBuch b)
    {
        var eltern = new Dictionary<string, string>();
        string Wurzel(string x) { while (eltern.TryGetValue(x, out var y) && y != x) x = y; return x; }
        string Punkt(string id, int port) => b.Geraete.First(g => g.Id == id).Art == "Patchfeld" ? id + "#" + port : id;
        foreach (var k in b.Kabel.Where(k => k.Typ != "WLAN")) { var a = Wurzel(Punkt(k.Von, k.VonPort)); var z = Wurzel(Punkt(k.Nach, k.NachPort)); if (a == z) return true; eltern[a] = z; }
        return false;
    }

    public static List<NpMaterial> Material(NpBuch b)
    {
        var l = b.Kabel.Where(k => k.Typ != "WLAN").GroupBy(k => k.Typ).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new NpMaterial("Kabel " + g.Key, g.Count(), Math.Ceiling(g.Sum(k => k.Meter) * (1 + b.Reserve / 100) - 1e-9), $"{HausZahl.Text(g.Sum(k => k.Meter))} m + {HausZahl.Text(b.Reserve)} % Reserve")).ToList();
        var enden = b.Kabel.Count(k => k.Typ.StartsWith("Cat", StringComparison.Ordinal)) * 2; if (enden > 0) l.Add(new("RJ45-Anschluss (Stecker oder Dose)", enden, 0, "zwei je Kupferkabel"));
        l.AddRange(b.Geraete.GroupBy(g => g.Art).OrderBy(g => Array.FindIndex(Arten, a => a.Name == g.Key)).Select(g => new NpMaterial(g.Key, g.Count(), 0, g.Key is "Switch" or "Router" or "Patchfeld" ? $"{g.Sum(x => x.Ports)} Ports, {g.Sum(x => Enumerable.Range(1, x.Ports).Count(p => Belegt(b, x.Id, p) == 0))} frei" : "")));
        return l;
    }

    // ---------------- Zeichnung ----------------

    static string KabelFarbe(string typ) => typ == "WLAN" ? "#6FA8DC" : typ.StartsWith("LWL", StringComparison.Ordinal) ? "#E0A040" : "#9AA3AD";

    /// <summary>Szene für Arbeitsfläche, SVG und PDF. <paramref name="hell"/> = auf weißem Grund (Druck).</summary>
    public static Scene Szene(NpBuch b, bool hell = false)
    {
        double w = Math.Max(500, b.Geraete.Select(g => g.X + B + 20).DefaultIfEmpty(0).Max()), h = Math.Max(300, b.Geraete.Select(g => g.Y + H + 20).DefaultIfEmpty(0).Max());
        var (text, leise, flaeche, rand) = hell ? ("#1A1D21", "#4A5158", "#F4F1E8", "#8A6A12") : ("#F2F2F2", "#B8BEC6", "#1E2126", "#4A4F57");
        var p = new List<Prim>(); var hits = new Dictionary<string, (double, double, double, double)>();
        if (hell) p.Add(new PRect(0, 0, w, h, "#FFFFFF"));
        KabelZeichnen(b, p, leise);
        foreach (var g in b.Geraete)
        {
            p.Add(new PRect(g.X, g.Y, B, H, flaeche, rand, 8, false, 1, g.Id)); hits[g.Id] = (g.X, g.Y, B, H);
            var poe = g.PoeKlasse > 0 || g.PoeBudget > 0; var name = Zeilen(g.Name, B - 16, NameGroesse, 2, true); var unten = g.Y + (name.Count > 1 ? 55 : 47);
            for (var i = 0; i < name.Count; i++) p.Add(new PText(g.X + 8, g.Y + (name.Count > 1 ? 19 + i * 17 : 26), name[i], NameGroesse, text, true, -1));
            p.Add(new PText(g.X + 8, unten, Zeilen(g.Ip.Length > 0 ? g.Ip : g.Ort.Length > 0 ? g.Art + " · " + g.Ort : g.Art, B - 16 - (poe ? 27 : 0), AdressGroesse, 1, false)[0], AdressGroesse, leise, false, -1));
            if (poe) p.Add(new PText(g.X + B - 7, unten, "PoE", 11, hell ? "#8A6A12" : "#D4A017", true, 1));
        }
        return new(w, h, 0, 0, p, hits);
    }

    /// <summary>Kabel rechtwinklig: jedes Kabel hat einen eigenen Platz an der Gerätekante, weit entfernte Ziele laufen auf der oberen Spur, damit sich Kabel eines Geräts nicht kreuzen.
    /// Portnummern stehen an der Kante; liegen sie zu eng, stehen sie nur in der Liste.</summary>
    static void KabelZeichnen(NpBuch b, List<Prim> p, string leise)
    {
        var enden = b.Kabel.Select(k => { var a = b.Geraete.First(g => g.Id == k.Von); var z = b.Geraete.First(g => g.Id == k.Nach); var (pa, pz) = (k.VonPort, k.NachPort); var hoch = Math.Abs(a.Y - z.Y) > H; if (hoch ? a.Y > z.Y : a.X > z.X) (a, z, pa, pz) = (z, a, pz, pa); return (K: k, A: a, Z: z, PA: pa, PZ: pz, Hoch: hoch); }).ToList();
        // Platz je Kante: oben/unten nach X des anderen Geräts, links/rechts nach Y
        (double Ort, double Abstand) Platz(int i, bool ersteSeite)
        {
            var e = enden[i]; var ich = ersteSeite ? e.A : e.Z;
            var l = enden.Select((x, n) => (x, n)).Where(x => x.x.Hoch == e.Hoch && (ersteSeite ? x.x.A : x.x.Z) == ich).OrderBy(x => { var o = ersteSeite ? x.x.Z : x.x.A; return e.Hoch ? o.X : o.Y; }).ThenBy(x => x.n).Select(x => x.n).ToList(); var s = (e.Hoch ? B : H) / (l.Count + 1); return (s * (l.IndexOf(i) + 1), s);
        }
        for (var i = 0; i < enden.Count; i++)
        {
            var (k, a, z, pa, pz, hoch) = enden[i]; var f = KabelFarbe(k.Typ); var wlan = k.Typ == "WLAN"; var (oa, sa) = Platz(i, true); var (oz, sz) = Platz(i, false);
            if (!hoch) { p.Add(new PLine(a.X + B, a.Y + oa, z.X, z.Y + oz, f, 2, wlan)); if (!wlan && sa >= 12) p.Add(new PText(a.X + B + 4, a.Y + oa - 4, pa.ToString(Inv), PortGroesse, leise, false, -1)); if (!wlan && sz >= 12) p.Add(new PText(z.X - 4, z.Y + oz - 4, pz.ToString(Inv), PortGroesse, leise, false, 1)); continue; }
            double ax = a.X + oa, ay = a.Y + H, zx = z.X + oz, zy = z.Y, luft = zy - ay;
            var gleich = enden.Where(x => x.Hoch && x.A == a && Math.Sign(x.Z.X - a.X) == Math.Sign(z.X - a.X)).ToList(); var rang = gleich.Count(x => Math.Abs(x.Z.X - a.X) > Math.Abs(z.X - a.X));
            var spur = ay + Math.Min(luft * 0.6, 18 + rang * Math.Min(5, 26.0 / gleich.Count) + b.Geraete.IndexOf(a) % 3 * 2);
            // Steht ein anderes Gerät im Weg, läuft das Kabel durch die nächste Lücke daneben
            var gasse = Gasse(b, a, z, zx, spur, rang % 3 * 4 - 4); var weg = new List<(double X, double Y)> { (ax, ay), (ax, spur), (gasse, spur) }; if (gasse != zx) { weg.Add((gasse, zy - 14)); weg.Add((zx, zy - 14)); } weg.Add((zx, zy));
            if (Math.Abs(ax - zx) < 1 && gasse == zx) weg = [(ax, ay), (zx, zy)];
            for (var n = 1; n < weg.Count; n++) if (weg[n] != weg[n - 1]) p.Add(new PLine(weg[n - 1].X, weg[n - 1].Y, weg[n].X, weg[n].Y, f, 2, wlan));
            if (wlan || luft < 40) continue;
            if (sa >= 14) p.Add(new PText(ax + 3, ay + 11, pa.ToString(Inv), PortGroesse, leise, false, -1)); if (sz >= 14) p.Add(new PText(zx + 3, zy - 4, pz.ToString(Inv), PortGroesse, leise, false, -1));
        }
    }
    /// <summary>Freie Senkrechte von der Spur bis über das Zielgerät: die eigene, sonst die nächste Lücke neben den Geräten dazwischen.</summary>
    static double Gasse(NpBuch b, NpGeraet a, NpGeraet z, double x, double von, double versatz)
    {
        var im = b.Geraete.Where(g => g != a && g != z && g.Y < z.Y - 14 && g.Y + H > von).ToList(); bool Frei(double q) => im.All(g => q < g.X - 2 || q > g.X + B + 2);
        return Frei(x) ? x : im.SelectMany(g => new[] { g.X - 12 + versatz, g.X + B + 12 + versatz }).Where(q => q > 0 && Frei(q)).OrderBy(q => Math.Abs(q - x)).Select(q => (double?)q).FirstOrDefault() ?? x;
    }

    /// <summary>Text auf höchstens <paramref name="max"/> Zeilen, umbrochen nach geschätzter Breite (eher zu breit gerechnet). Nur was dann noch übersteht, endet mit „…“.</summary>
    static List<string> Zeilen(string s, double breite, double groesse, int max, bool fett)
    {
        double W(string t) => t.Sum(c => c is ' ' or '.' or ',' or ':' or 'i' or 'l' or 'j' or 'I' or '|' or '\'' or '(' or ')' ? 0.3 : c is 't' or 'f' or 'r' or '-' or '·' or '/' ? 0.42 : c is 'm' or 'w' or 'M' or 'W' or '…' ? 0.95 : char.IsUpper(c) ? 0.72 : c < 0x250 ? 0.61 : 1.05) * groesse * (fett ? 1.04 : 1);
        var l = new List<string>(); var rest = s.Trim();
        while (l.Count < max - 1 && W(rest) > breite)
        {
            var n = rest.Length; while (n > 1 && W(rest[..n]) > breite) n--;
            var ende = n < rest.Length && rest[n] == ' ' ? n : rest.LastIndexOfAny([' ', '-'], n - 1) + 1; if (ende <= 0) ende = char.IsLowSurrogate(rest[n]) && n > 1 ? n - 1 : n;
            l.Add(rest[..ende].TrimEnd()); rest = rest[ende..].TrimStart();
        }
        if (W(rest) > breite) { while (rest.Length > 1 && W(rest + "…") > breite) rest = rest[..^1]; if (char.IsHighSurrogate(rest[^1])) rest = rest[..^1]; rest = rest.TrimEnd() + "…"; }
        l.Add(rest); return l;
    }

    public static string Pdf(NpBuch b, string datei)
    {
        using var p = new BizPdf("Netzplan", "") /* T-0826a: Trendo ist nicht der Autor */ { Footer = "Planung, nicht am echten Netz geprüft" };
        p.Write(b.Titel.Length > 0 ? b.Titel : "Netzplan", 18, true); p.Y += 3;
        // Kleinste Gerätezeile („PoE“, 11 Einheiten) braucht 7 pt. Reicht Hochformat nicht, kommt die Zeichnung quer, notfalls auf mehrere Seiten.
        const double mm = 72 / 25.4, min = 7 / (11 * mm); var s = Szene(b, true); double ox = p.Left, oy = p.Y, f = Math.Min(170 / s.Width, 110 / s.Height); if (f < min) f = Math.Min(min * 1.05, Math.Min(170 / s.Width, (p.Bottom - oy) / s.Height));
        PdfSharp.Drawing.XColor C(string hex) => PdfSharp.Drawing.XColor.FromArgb(Convert.ToInt32(hex[1..3], 16), Convert.ToInt32(hex[3..5], 16), Convert.ToInt32(hex[5..7], 16));
        double X(double x) => (ox + x * f) * mm; double Y(double y) => (oy + y * f) * mm;
        void Zeichnen() { foreach (var q in s.Prims.Skip(1))
            switch (q)
            {
                case PLine l: p.G.DrawLine(new PdfSharp.Drawing.XPen(C(l.Color), 0.9) { DashStyle = l.Dashed ? PdfSharp.Drawing.XDashStyle.Dash : PdfSharp.Drawing.XDashStyle.Solid }, X(l.X1), Y(l.Y1), X(l.X2), Y(l.Y2)); break;
                case PRect r: p.G.DrawRectangle(new PdfSharp.Drawing.XPen(C(r.Stroke!), 0.7), new PdfSharp.Drawing.XSolidBrush(C(r.Fill)), X(r.X), Y(r.Y), r.W * f * mm, r.H * f * mm); break;
                case PText t: p.G.DrawString(t.Text, BizPdf.F(Math.Max(7, t.Size * f * mm), t.Bold), new PdfSharp.Drawing.XSolidBrush(C(t.Color)), new PdfSharp.Drawing.XPoint(X(t.X), Y(t.Y)), t.Anchor > 0 ? PdfSharp.Drawing.XStringFormats.BaseLineRight : PdfSharp.Drawing.XStringFormats.BaseLineLeft); break;
            }
        }
        if (f >= min) { Zeichnen(); p.Y = oy + s.Height * f + 6; }
        else
        {
            const double w = 257, h = 150; f = Math.Max(min, Math.Min(w / s.Width, h / s.Height)); double tw = w / f, th = h / f;
            // Teile überlappen um eine Gerätekarte, damit jedes Gerät auf mindestens einer Seite ganz zu sehen ist
            int nx = s.Width <= tw + 0.01 ? 1 : (int)Math.Ceiling((s.Width - B) / (tw - B)), ny = s.Height <= th + 0.01 ? 1 : (int)Math.Ceiling((s.Height - H) / (th - H));
            var teile = (from r in Enumerable.Range(0, ny) from c in Enumerable.Range(0, nx) let x = c * (tw - B) let y = r * (th - H) where b.Geraete.Any(g => g.X + B > x && g.X < x + tw && g.Y + H > y && g.Y < y + th) select (r, c, x, y)).ToList();
            p.Write(teile.Count == 1 ? "Die Zeichnung steht auf der nächsten Seite im Querformat." : $"Die Zeichnung steht auf den nächsten {teile.Count} Seiten im Querformat. Die Teile überlappen sich am Rand.");
            foreach (var t in teile)
            {
                p.NewPage(true); p.At(teile.Count == 1 ? "Zeichnung" : $"Zeichnung, Reihe {t.r + 1} von {ny}, Spalte {t.c + 1} von {nx}", 20, 20, w, 11, true);
                var zustand = p.G.Save(); p.G.IntersectClip(new PdfSharp.Drawing.XRect(20 * mm, 30 * mm, w * mm, h * mm)); (ox, oy) = (20 - t.x * f, 30 - t.y * f); Zeichnen(); p.G.Restore(zustand);
            }
            p.NewPage();
        }
        string N(string id) => b.Geraete.First(g => g.Id == id).Name;
        void Teil(string titel, string[] kopf, double[] breiten, string aus, IEnumerable<string[]> zeilen) { var z = zeilen.ToList(); if (z.Count == 0) return; p.Need(22); p.Write(titel, 13, true); p.Y += 1; p.Table(kopf, breiten, aus, z); p.Y += 5; }
        Teil("Geräte", ["Name", "Art", "Ort", "IPv4", "IPv6", "Ports"], [38, 24, 30, 28, 38, 12], "lllllr", b.Geraete.Select(g => new[] { g.Name, g.Art, g.Ort, g.Ip, g.Ip6, g.Ports.ToString(Inv) }));
        Teil("Netze", ["Name", "VLAN", "IPv4", "Gateway", "DHCP", "IPv6"], [27, 13, 30, 26, 36, 38], "lrllll", b.Netze.Select(n => new[] { n.Name, n.Vlan > 0 ? n.Vlan.ToString(Inv) : "–", n.Cidr, n.Gateway, n.DhcpVon.Length > 0 ? n.DhcpVon + " bis " + n.DhcpBis : "–", n.Cidr6 }));
        Teil("Kabel", ["Von", "Port", "Nach", "Port", "Typ", "Meter"], [50, 14, 50, 14, 24, 18], "lrlrlr", b.Kabel.Select(k => new[] { N(k.Von), k.VonPort.ToString(Inv), N(k.Nach), k.NachPort.ToString(Inv), k.Typ, HausZahl.Text(k.Meter) }));
        Teil("Material", ["Was", "Anzahl", "Meter", "Hinweis"], [62, 18, 18, 72], "lrrl", Material(b).Select(m => new[] { m.Art, m.Anzahl.ToString(Inv), m.Meter > 0 ? HausZahl.Text(m.Meter) : "–", m.Hinweis }));
        var bef = Pruefen(b); p.Need(20); p.Write(bef.Count == 0 ? "Prüfung: keine Konflikte" : "Prüfung", 13, true); foreach (var x in bef) p.Write((x.Fehler ? "Fehler: " : "Hinweis: ") + x.Text, 9);
        p.Y += 4; foreach (var q in Quellen) p.Write($"{q.Was}: {q.Wert}. {q.Quelle} ({q.Stand}).", 8, c: BizPdf.Grey);
        File.WriteAllBytes(datei, p.ToBytes());
        return datei;
    }

    // ---------------- CSV ----------------

    public static string GeraeteCsvText(NpBuch b)
    {
        var sb = new StringBuilder("Name;Art;Ort;IPv4;IPv6;Ports;PoE-Klasse;PoE-Budget;VLAN\r\n");
        foreach (var g in b.Geraete) sb.Append($"{ExportZelle.Csv(g.Name)};{ExportZelle.Csv(g.Art)};{ExportZelle.Csv(g.Ort)};{ExportZelle.Csv(g.Ip)};{ExportZelle.Csv(g.Ip6)};{g.Ports};{g.PoeKlasse};{HausZahl.Feld(g.PoeBudget)};{(NetzVon(b, g.Ip) is { Vlan: > 0 } n ? n.Vlan : "")}\r\n");
        return sb.ToString();
    }
    public static string MaterialCsv(NpBuch b)
    {
        var sb = new StringBuilder("Was;Anzahl;Meter;Hinweis\r\n");
        foreach (var m in Material(b)) sb.Append($"{ExportZelle.Csv(m.Art)};{m.Anzahl};{(m.Meter > 0 ? HausZahl.Feld(m.Meter) : "")};{ExportZelle.Csv(m.Hinweis)}\r\n");
        return sb.ToString();
    }

    /// <summary>Geräteliste einlesen: Name (Pflicht), Art, Ort, IPv4, IPv6, Ports, PoE-Klasse, PoE-Budget; auch NetBox-Spalten (name, role, location/site, primary_ip4, primary_ip6).</summary>
    public static (int Neu, List<string> Hinweise) GeraeteLesen(NpBuch b, string text)
    {
        var c = new HausCsv(text, 2000);
        int iname = c.Spalte("name", "gerät", "geraet", "hostname"), iart = c.Spalte("art", "role", "device_role", "typ"), iort = c.Spalte("ort", "location", "site", "raum"), i4 = c.Spalte("ipv4", "ip", "ip-adresse", "primary_ip4"), i6 = c.Spalte("ipv6", "primary_ip6"), ip = c.Spalte("ports"), ik = c.Spalte("poe-klasse"), ib = c.Spalte("poe-budget");
        if (iname < 0) throw new InvalidDataException("Die Tabelle braucht eine Spalte „Name“ (dazu möglich: Art, Ort, IPv4, IPv6, Ports, PoE-Klasse, PoE-Budget).");
        var n = 0; var hin = new List<string>();
        foreach (var (nr, f) in c.Zeilen)
        {
            string W(int i) => GeraeteRechte.Einzeilig(HausCsv.Wert(f, i), 60);
            var name = W(iname); if (name.Length == 0) { hin.Add($"Zeile {nr}: ohne Namen, übersprungen."); continue; }
            if (b.Geraete.Any(g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) { hin.Add($"Zeile {nr}: „{name}“ gibt es schon, übersprungen."); continue; }
            try
            {
                string Ip(int i, bool v6) { var t = W(i).Split('/')[0]; return t.Length == 0 ? "" : IpNetz.Adresse(t, out var s, out _) && s == v6 ? t : throw new ArgumentException($"„{t}“ ist keine gültige {(v6 ? "IPv6" : "IPv4")}-Adresse."); }
                var (a4, a6) = (Ip(i4, false), Ip(i6, true)); var art = Art(W(iart));
                int? ports = W(ip).Length > 0 ? HausZahl.Ganz(W(ip), "Ports", 1, 512) : null; var klasse = W(ik).Length > 0 ? HausZahl.Ganz(W(ik), "PoE-Klasse", 0, 8) : -1; var budget = W(ib).Length > 0 ? HausZahl.Lesen(W(ib), "PoE-Budget", 0, 5000) : 0;
                var g = NeuesGeraet(b, art, name); g.Ort = W(iort); g.Ip = a4; g.Ip6 = a6; g.Ports = ports ?? g.Ports; g.PoeBudget = budget; if (klasse >= 0) g.PoeKlasse = klasse; n++;
                if (art == "Sonstiges" && W(iart) is { Length: > 0 } fremd && fremd != "Sonstiges") hin.Add($"Zeile {nr}: Art „{fremd}“ als „Sonstiges“ übernommen.");
            }
            catch (ArgumentException e) { hin.Add($"Zeile {nr}: {e.Message}"); }
        }
        return (n, hin);
    }

    public static string Art(string s)
    {
        var t = s.ToLowerInvariant(); bool E(params string[] w) => w.Any(t.Contains);
        return Arten.FirstOrDefault(a => a.Name.Equals(s, StringComparison.OrdinalIgnoreCase)).Name ?? (E("firewall") ? "Firewall" : E("access point", "wlan", "wifi", "accesspoint") || t is "ap" or "aps" ? "Access Point" : E("router", "fritz") ? "Router" : E("switch") ? "Switch" : E("patch") ? "Patchfeld"
            : E("nas") ? "NAS" : E("server") ? "Server" : E("kamera", "camera") ? "Kamera" : E("telefon", "phone") ? "Telefon" : E("drucker", "printer") ? "Drucker" : E("pc", "computer", "laptop", "notebook", "rechner") ? "PC" : "Sonstiges");
    }

    // ---------------- KI ----------------

    /// <summary>Die KI sieht nur Arten, Ports und PoE – keine Namen, Orte, Adressen oder Netze.</summary>
    public static NpBuch KiSicht(NpBuch b)
    {
        var id = b.Geraete.Select((g, i) => (g.Id, N: "geraet-" + (i + 1))).ToDictionary(x => x.Id, x => x.N);
        return new()
        {
            Reserve = b.Reserve, Geraete = b.Geraete.Select((g, i) => new NpGeraet { Id = id[g.Id], Name = $"Gerät {i + 1}", Art = g.Art, Ports = g.Ports, PoeBudget = g.PoeBudget, PoeBis = g.PoeBis, PoeKlasse = g.PoeKlasse }).ToList(),
            Kabel = b.Kabel.Select((k, i) => new NpKabel { Id = "kabel-" + (i + 1), Von = id[k.Von], VonPort = k.VonPort, Nach = id[k.Nach], NachPort = k.NachPort, Typ = k.Typ, Meter = k.Meter }).ToList(),
        };
    }

    /// <summary>KI-Fachaktion „geraete.anlegen“: 1 bis 20 Geräte einer Art, auf Wunsch am ersten Switch oder Router mit freiem Port.</summary>
    public static List<NpGeraet> KiGeraete(NpBuch b, IReadOnlyDictionary<string, string> a)
    {
        string T(string k) => GeraeteRechte.Einzeilig(a.GetValueOrDefault(k), 60);
        var art = Art(T("art")); if (art == "Sonstiges" && !T("art").Equals("Sonstiges", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException($"Die Geräteart „{T("art")}“ gibt es nicht.");
        var n = T("anzahl").Length == 0 ? 1 : HausZahl.Ganz(T("anzahl"), "Anzahl", 1, 20); var verbinden = T("verbinden").ToLowerInvariant() is "ja" or "true"; var l = new List<NpGeraet>();
        for (var i = 1; i <= n; i++)
        {
            var g = NeuesGeraet(b, art, T("name").Length == 0 ? "" : n == 1 ? T("name") : $"{T("name")} {i}"); g.Ort = T("ort"); l.Add(g);
            if (!verbinden) continue;
            var s = b.Geraete.Where(x => !l.Contains(x) && x.Art is "Switch" or "Router" && x != g && FreierPort(b, x) is not null).OrderBy(x => x.Art == "Switch" ? 0 : 1).FirstOrDefault() ?? throw new ArgumentException("Kein Switch oder Router mit freiem Port im Plan.");
            Verbinden(b, s.Id, g.Id);
        }
        return l;
    }

    public static string? KiPruefen(NpBuch a, NpBuch b)
    {
        if (b.Geraete.Count < a.Geraete.Count || b.Geraete.Count > a.Geraete.Count + 20 || b.Kabel.Count < a.Kabel.Count) return "Die KI darf nur neue Geräte anlegen, höchstens 20 je Auftrag.";
        var neu = b.Geraete.Skip(a.Geraete.Count).Select(g => g.Id).ToHashSet();
        if (b.Kabel.Skip(a.Kabel.Count).Any(k => !neu.Contains(k.Von) && !neu.Contains(k.Nach))) return "Die KI darf nur ihre neuen Geräte anschließen.";
        b.Geraete.RemoveRange(a.Geraete.Count, b.Geraete.Count - a.Geraete.Count); b.Kabel.RemoveRange(a.Kabel.Count, b.Kabel.Count - a.Kabel.Count);
        return Json(a).ToJsonString() == Json(b).ToJsonString() ? null : "Die KI darf vorhandene Geräte, Kabel und Netze nicht ändern.";
    }

    // ---------------- Beispiel ----------------

    /// <summary>Erfundenes Haus mit kleinem Büro.</summary>
    public static JsonObject Beispiel()
    {
        var b = new NpBuch { Titel = "Beispiel: Haus mit Büro" };
        NpGeraet G(string art, string name, string ort, string ip = "") { var g = NeuesGeraet(b, art, name); g.Ort = ort; g.Ip = ip; return g; }
        var r = G("Router", "Router", "Keller", "192.168.10.1"); var s = G("Switch", "Switch Keller", "Keller", "192.168.10.2"); s.Ports = 16; s.PoeBudget = 120;
        void K(NpGeraet a, NpGeraet z, double m, string typ = "Cat 6A") => Verbinden(b, a.Id, z.Id, typ, m);
        K(r, s, 2);
        K(s, G("Access Point", "WLAN Erdgeschoss", "Flur", "192.168.10.11"), 14); K(s, G("Access Point", "WLAN Oben", "Flur oben", "192.168.10.12"), 19); K(s, G("NAS", "NAS", "Keller", "192.168.10.20"), 2); K(s, G("PC", "PC Büro", "Büro", "192.168.10.30"), 16);
        K(s, G("Drucker", "Drucker", "Büro", "192.168.10.31"), 17); K(s, G("Kamera", "Kamera Eingang", "Eingang", "192.168.30.10"), 22); K(s, G("Telefon", "Telefon", "Büro", "192.168.10.40"), 16);
        b.Netze = [new() { Id = "nn-haus", Name = "Haus", Vlan = 10, Cidr = "192.168.10.0/24", Gateway = "192.168.10.1", DhcpVon = "192.168.10.100", DhcpBis = "192.168.10.199", Cidr6 = "fd12:3456:789a:10::/64" },
            new() { Id = "nn-gast", Name = "Gäste", Vlan = 20, Cidr = "192.168.20.0/24", Gateway = "192.168.20.1", DhcpVon = "192.168.20.50", DhcpBis = "192.168.20.250" }, new() { Id = "nn-kamera", Name = "Kameras", Vlan = 30, Cidr = "192.168.30.0/27", Gateway = "192.168.30.1" }];
        Ordnen(b); return Json(b);
    }
}
