using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace Trendo.Core.Haus;

/// <summary>T-0823a: IP-Netz (IPv4 oder IPv6) als reine Rechnung – kein Netzzugriff. Grundlage: RFC 4632 (CIDR), RFC 3021 (/31), RFC 4291 (IPv6), RFC 1918, RFC 4193, RFC 6598.</summary>
public sealed record IpNetz(bool V6, UInt128 Start, int Praefix)
{
    public int Bits => V6 ? 128 : 32;
    public UInt128 Anzahl => Praefix == 0 && V6 ? UInt128.MaxValue : UInt128.One << (Bits - Praefix);
    public UInt128 Ende => Start + (Praefix == 0 && V6 ? UInt128.MaxValue : Anzahl - 1);
    /// <summary>Erste und letzte Adresse für Geräte. IPv4 bis /30 ohne Netz- und Broadcast-Adresse, /31 und /32 alle; IPv6 bis /126 ohne die Router-Anycast-Adresse.</summary>
    public UInt128 Erste => V6 ? Praefix <= 126 ? Start + 1 : Start : Praefix <= 30 ? Start + 1 : Start;
    public UInt128 Letzte => !V6 && Praefix <= 30 ? Ende - 1 : Ende;
    public UInt128 Nutzbar => Letzte - Erste + 1;
    public string Maske => V6 ? "/" + Praefix : Text(Praefix == 0 ? 0 : (UInt128)(uint.MaxValue << (32 - Praefix)), false);

    public bool Enthaelt(UInt128 ip) => ip >= Start && ip <= Ende;
    public bool Ueberlappt(IpNetz n) => V6 == n.V6 && Start <= n.Ende && n.Start <= Ende;
    public override string ToString() => Text(Start, V6) + "/" + Praefix.ToString(CultureInfo.InvariantCulture);

    public static string Text(UInt128 ip, bool v6)
    {
        var b = new byte[v6 ? 16 : 4];
        for (var i = b.Length - 1; i >= 0; i--) { b[i] = (byte)(ip & 0xFF); ip >>= 8; }
        return new IPAddress(b).ToString();
    }

    /// <summary>Adresse streng lesen: IPv4 mit vier Zahlen ohne führende Nullen, IPv6 ohne Zone.</summary>
    public static bool Adresse(string? s, out bool v6, out UInt128 ip)
    {
        s = (s ?? "").Trim(); v6 = s.Contains(':'); ip = 0;
        if (!v6 && !Regex.IsMatch(s, @"^(0|[1-9][0-9]{0,2})(\.(0|[1-9][0-9]{0,2})){3}$")) return false;
        if (s.Length > 45 || s.Contains('%') || s.Contains('[') || s.Contains('/') || !IPAddress.TryParse(s, out var a)) return false;
        foreach (var b in a.GetAddressBytes()) ip = ip << 8 | b;
        return true;
    }

    /// <summary>„192.168.10.0/24“, „192.168.10.5/24“ (Netz wird berechnet), „192.168.10.0 255.255.255.0“ oder „fd00:1::/64“.</summary>
    public static IpNetz Lesen(string? text)
    {
        var t = (text ?? "").Trim(); var i = t.IndexOfAny(['/', ' ']);
        if (i < 0) throw new ArgumentException("Bitte mit Netzgröße schreiben, z. B. 192.168.10.0/24.");
        if (!Adresse(t[..i], out var v6, out var ip)) throw new ArgumentException($"„{Sys.Geraete.GeraeteRechte.Einzeilig(t[..i], 45)}“ ist keine gültige IP-Adresse.");
        var g = t[(i + 1)..].Trim(); int p;
        if (!v6 && g.Contains('.') && Adresse(g, out _, out var m))
        {
            p = (int)UInt128.PopCount(m);
            if (m != (p == 0 ? 0 : (UInt128)(uint.MaxValue << (32 - p)))) throw new ArgumentException($"„{g}“ ist keine gültige Netzmaske.");
        }
        else if (!int.TryParse(g, NumberStyles.None, CultureInfo.InvariantCulture, out p) || p > (v6 ? 128 : 32)) throw new ArgumentException($"Die Netzgröße geht von /0 bis /{(v6 ? 128 : 32)}.");
        var host = (v6 ? 128 : 32) - p;
        return new(v6, host >= 128 ? 0 : ip >> host << host, p);
    }

    /// <summary>Netz in gleich große Teile zerlegen (höchstens <paramref name="max"/> werden geliefert, <c>Gesamt</c> nennt alle).</summary>
    public (List<IpNetz> Teile, UInt128 Gesamt) Teilen(int praefix, int max = 256)
    {
        if (praefix < Praefix || praefix > Bits) throw new ArgumentException($"Die neue Größe muss zwischen /{Praefix} und /{Bits} liegen.");
        if (praefix - Praefix >= 127) throw new ArgumentException("Das sind zu viele Teilnetze.");
        var n = UInt128.One << (praefix - Praefix); var l = new List<IpNetz>();
        for (UInt128 i = 0; i < n && l.Count < max; i++) l.Add(new(V6, Start + (i << (Bits - praefix)), praefix));
        return (l, n);
    }

    /// <summary>Netz nach Gerätezahl aufteilen (größte zuerst, jedes Teilnetz so klein wie möglich). Reihenfolge der Eingabe bleibt in der Ausgabe.</summary>
    public List<(string Name, int Geraete, IpNetz Netz)> NachGeraeten(IReadOnlyList<(string Name, int Geraete)> bedarf, bool mitRouter = false)
    {
        if (V6) throw new ArgumentException("Bei IPv6 bekommt jedes Netz ein /64 – nimm dafür „Gleich teilen“.");
        var erg = new (string, int, IpNetz)[bedarf.Count]; var frei = Start;
        foreach (var (b, i) in bedarf.Select((b, i) => (b, i)).OrderByDescending(x => x.b.Geraete))
        {
            if (b.Geraete < 1) throw new ArgumentException($"{b.Name}: mindestens 1 Gerät.");
            var p = 30; while (p > 0 && (UInt128.One << (32 - p)) - 2 < (UInt128)b.Geraete + (mitRouter ? 1u : 0u)) p--;
            var n = new IpNetz(false, frei, p);
            if (p < Praefix || n.Ende > Ende) throw new ArgumentException($"{this} ist zu klein: Für „{b.Name}“ mit {b.Geraete} {(b.Geraete == 1 ? "Gerät" : "Geräten")}{(mitRouter ? " und dem Router" : "")} ist kein Platz mehr.");
            erg[i] = (b.Name, b.Geraete, n); frei = n.Ende + 1;
        }
        return [.. erg];
    }

    static readonly (string Netz, string Text)[] Bereiche =
    [
        ("10.0.0.0/8", "privat (RFC 1918)"), ("172.16.0.0/12", "privat (RFC 1918)"), ("192.168.0.0/16", "privat (RFC 1918)"), ("100.64.0.0/10", "Provider-NAT (RFC 6598)"), ("169.254.0.0/16", "nur im Segment, ohne DHCP"),
        ("127.0.0.0/8", "eigener Rechner"), ("224.0.0.0/4", "Multicast"), ("fc00::/7", "privat, ULA (RFC 4193)"), ("fe80::/10", "nur im Segment (RFC 4291)"), ("ff00::/8", "Multicast"), ("::1/128", "eigener Rechner"), ("2000::/3", "öffentlich"),
    ];
    public string Bereich => Bereiche.Select(b => (N: Lesen(b.Netz), b.Text)).FirstOrDefault(b => b.N.V6 == V6 && b.N.Enthaelt(Start) && b.N.Enthaelt(Ende)).Text ?? (V6 ? "besonderer Bereich" : "öffentlich");

    public static string Zahl(UInt128 n) => n <= 999_999_999_999 ? ((long)n).ToString("#,##0", CultureInfo.GetCultureInfo("de-DE")) : "2^" + Math.Round(Math.Log2((double)n)).ToString(CultureInfo.InvariantCulture);
}
