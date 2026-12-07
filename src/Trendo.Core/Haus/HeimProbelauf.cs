using System.Globalization;
using static Trendo.Core.Haus.Heimautomation;

namespace Trendo.Core.Haus;

/// <summary>Eintrag im Probelauf. Art: ereignis, start, nein (Bedingung nicht erfüllt oder läuft schon), aktion, danach (käme erst nach 24 Uhr), fehler.</summary>
public sealed record HsSchritt(int Sekunde, string Art, string Text, string AblaufId = "");
public sealed record HsProbe(List<HsSchritt> Schritte, Dictionary<string, List<(int Sekunde, string Zustand)>> Spuren, bool Abgebrochen);

/// <summary>T-0823a: spielt einen gedachten Tag (0 bis 24 Uhr) mit den eingeschalteten Abläufen durch – nur im Speicher, kein Gerät wird geschaltet.
/// Regeln wie in Home Assistant: „zustand“ löst beim Wechsel aus, „zahl“ nur beim Überschreiten der Grenze, „seit“ erst nach der vollen Zeit.</summary>
public static class HeimProbelauf
{
    sealed class Lauf(HsAblauf a) { public HsAblauf Ablauf => a; public int Schritt; public bool Tot; }
    const int Tag = 86400, MaxSchritte = 2000;

    static bool Zahl(string s, HsBaustein x) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && (x.Ueber is not { } u || v > u) && (x.Unter is not { } o || v < o);

    public static HsProbe Laufen(HsBuch b, bool auchAus = false, string? nur = null)
    {
        var q = new PriorityQueue<Action, (int, int)>(); var nr = 0; var jetzt = 0; var log = new List<HsSchritt>(); var ab = false;
        var zustand = b.Geraete.ToDictionary(g => g.Entity, g => g.Zustand); var seit = b.Geraete.ToDictionary(g => g.Entity, _ => -Tag);
        var spuren = b.Geraete.ToDictionary(g => g.Entity, g => new List<(int, string)> { (0, g.Zustand) });
        var laeuft = new Dictionary<HsAblauf, List<Lauf>>(); var schlange = new Dictionary<HsAblauf, int>();
        var danach = new List<(int Sek, Func<string?> Text, HsAblauf A)>();
        void Plan(int sek, Action tu, HsAblauf? a = null, Func<string?>? spaeter = null) { if (sek < Tag) q.Enqueue(tu, (sek, nr++)); else if (a is not null && spaeter is not null) danach.Add((sek, spaeter, a)); }
        void Log(string art, string text, HsAblauf? a = null) => log.Add(new(jetzt, art, text, a?.Id ?? ""));
        var ablaeufe = b.Ablaeufe.Where(a => (nur is null ? a.Aktiv || auchAus : a.Id == nur) && Pruefen(b, a).Count == 0).ToList();
        foreach (var a in b.Ablaeufe.Where(a => (nur is null ? a.Aktiv || auchAus : a.Id == nur) && !ablaeufe.Contains(a))) Log("fehler", $"{a.Name} läuft nicht mit: {Pruefen(b, a)[0]}", a);

        void Setzen(string e, string neu)
        {
            if (!zustand.TryGetValue(e, out var alt) || alt == neu) return;
            zustand[e] = neu; seit[e] = jetzt; spuren[e].Add((jetzt, neu)); var stand = jetzt;
            foreach (var a in ablaeufe) foreach (var w in a.Wenn.Where(w => w.Entity == e))
            {
                if (!(w.Art == "zustand" ? w.Wert.Length == 0 || w.Wert == neu : w.Art == "zahl" && Zahl(neu, w) && !Zahl(alt, w))) continue;
                if (w.Minuten <= 0) { Plan(jetzt, () => Start(a)); continue; }
                // „seit“: Zustand darf bis dahin nicht wechseln; bei Zahlen muss der Wert durchgehend in der Grenze bleiben
                var von = jetzt; var stelle = spuren[e].Count - 1; bool Gilt() => w.Art == "zustand" ? seit[e] == stand && stelle == spuren[e].Count - 1 : spuren[e].Skip(stelle).All(s => Zahl(s.Item2, w));
                Plan(von + (int)Math.Round(w.Minuten * 60), () => { if (Gilt()) Start(a); }, a, () => Gilt() ? "Auslöser „" + Satz(b, w, "wenn") + "“" : null);
            }
        }

        bool Erfuellt(HsBaustein u)
        {
            if (u.Art == "zustand") return zustand[u.Entity] == u.Wert && jetzt - seit[u.Entity] >= u.Minuten * 60;
            if (u.Art == "zahl") return Zahl(zustand[u.Entity], u);
            if (u.Tage.Count > 0 && !u.Tage.Contains(b.Wochentag)) return false;
            int v = Sekunde(u.Zeit) ?? 0, z = Sekunde(u.Bis) ?? Tag; // wie Home Assistant: gleiche Zeiten heißen rund um die Uhr
            return v == z || (v > z ? jetzt >= v || jetzt < z : jetzt >= v && jetzt < z);
        }

        void Start(HsAblauf a)
        {
            if (a.Und.FirstOrDefault(u => !Erfuellt(u)) is { } nein) { Log("nein", $"{a.Name}: nicht erfüllt – {Satz(b, nein, "und")}", a); return; }
            if (!laeuft.TryGetValue(a, out var l)) laeuft[a] = l = [];
            if (l.Count > 0)
                switch (a.Modus)
                {
                    case "single": Log("nein", $"{a.Name} läuft noch, kein zweiter Start", a); return;
                    case "queued": if (schlange.GetValueOrDefault(a) >= 9) { Log("nein", $"{a.Name}: Warteschlange voll", a); return; } schlange[a] = schlange.GetValueOrDefault(a) + 1; Log("nein", $"{a.Name} wartet auf den laufenden Durchgang", a); return;
                    case "restart": foreach (var x in l) x.Tot = true; l.Clear(); break;
                    case "parallel": if (l.Count >= 10) { Log("nein", $"{a.Name}: schon 10 Durchgänge", a); return; } break;
                }
            Los(a, l);
        }
        void Los(HsAblauf a, List<Lauf> l) { Log("start", a.Name + " startet", a); var n = new Lauf(a); l.Add(n); Weiter(n); }

        void Weiter(Lauf l)
        {
            if (l.Tot) return;
            while (l.Schritt < l.Ablauf.Dann.Count)
            {
                var x = l.Ablauf.Dann[l.Schritt++];
                if (x.Art == "warten") { Plan(jetzt + Math.Max(1, (int)Math.Round(x.Minuten * 60)), () => Weiter(l), l.Ablauf, () => !l.Tot && l.Ablauf.Dann.Skip(l.Schritt).FirstOrDefault(y => y.Art != "warten") is { } y ? Satz(b, y, "dann") : null); return; }
                Log("aktion", Satz(b, x, "dann"), l.Ablauf);
                if (x.Art is "schalten" or "wert") Setzen(x.Entity, Danach(x, zustand[x.Entity]));
            }
            laeuft[l.Ablauf].Remove(l);
            if (schlange.GetValueOrDefault(l.Ablauf) > 0 && laeuft[l.Ablauf].Count == 0) { schlange[l.Ablauf]--; Plan(jetzt, () => Los(l.Ablauf, laeuft[l.Ablauf])); }
        }

        foreach (var a in ablaeufe) foreach (var w in a.Wenn)
        {
            if (w.Art == "zeit") Plan(Sekunde(w.Zeit)!.Value, () => Start(a));
            else if (w.Art == "sonne" && Sekunde(w.Wert == "sunrise" ? b.Aufgang : b.Untergang) is { } s && s + (int)Math.Round(w.Minuten * 60) is var t) { if (t < 0) danach.Add((t, () => "Start schon am Vortag", a)); else Plan(t, () => Start(a), a, () => "Start"); }
        }
        foreach (var e in b.Ereignisse) if (Sekunde(e.Zeit) is { } s && zustand.ContainsKey(e.Entity)) Plan(s, () => { Log("ereignis", $"{NameVon(b, e.Entity)}: {ZustandText(e.Zustand, e.Entity.Split('.')[0], b.Geraete.First(g => g.Entity == e.Entity).Einheit)}"); Setzen(e.Entity, e.Zustand); });
        while (q.TryDequeue(out var tu, out var p))
        {
            jetzt = p.Item1; tu();
            if (log.Count > MaxSchritte) { ab = true; Log("fehler", "Abgebrochen: Die Abläufe lösen sich gegenseitig immer wieder aus."); break; }
        }
        if (!ab)
        {
            jetzt = Tag;
            foreach (var (sek, text, a) in danach.OrderBy(x => x.Sek)) if (text() is { } t) Log("danach", sek < 0 ? $"{a.Name}: {t} um {Uhr(sek + Tag)} Uhr, nicht im Probetag" : $"{a.Name}: noch offen nach 24 Uhr – {t} {(sek < 2 * Tag ? "am nächsten Tag" : $"{sek / Tag} Tage später")} um {Uhr(sek % Tag)} Uhr", a);
        }
        return new(log, spuren, ab);
    }

    /// <summary>Zustand nach einer Aktion – so, wie Home Assistant ihn meldet.</summary>
    public static string Danach(HsBaustein x, string alt)
    {
        var b = x.Entity.Split('.')[0];
        if (x.Art == "wert") return b switch { "light" => x.Ueber > 0 ? "on" : "off", "cover" => x.Ueber > 0 ? "open" : "closed", "number" => x.Ueber!.Value.ToString(CultureInfo.InvariantCulture), _ => alt };
        if (b is "scene" or "script") return alt;
        var (an, aus) = b switch { "cover" => ("open", "closed"), "lock" => ("unlocked", "locked"), "climate" => ("heat", "off"), _ => ("on", "off") };
        return x.Wert switch { "ein" => an, "aus" => aus, _ => alt == aus ? an : aus };
    }
}
