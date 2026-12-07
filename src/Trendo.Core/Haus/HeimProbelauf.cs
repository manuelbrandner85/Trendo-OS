using System.Globalization;
using static Trendo.Core.Haus.Heimautomation;

namespace Trendo.Core.Haus;

/// <summary>Eintrag im Probelauf. Art: ereignis, start, nein (Bedingung nicht erfüllt oder läuft schon), aktion, fehler.</summary>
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
        void Plan(int sek, Action tu) { if (sek < Tag) q.Enqueue(tu, (sek, nr++)); }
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
                var von = jetzt; Plan(jetzt + (int)Math.Round(w.Minuten * 60), () => { if (w.Art == "zustand" ? seit[e] == stand : spuren[e].Where(s => s.Item1 >= von).All(s => Zahl(s.Item2, w))) Start(a); });
            }
        }

        bool Erfuellt(HsBaustein u)
        {
            if (u.Art == "zustand") return zustand[u.Entity] == u.Wert && jetzt - seit[u.Entity] >= u.Minuten * 60;
            if (u.Art == "zahl") return Zahl(zustand[u.Entity], u);
            if (u.Tage.Count > 0 && !u.Tage.Contains(b.Wochentag)) return false;
            int? von = Sekunde(u.Zeit), bis = Sekunde(u.Bis);
            return von is { } v && bis is { } z && v > z ? jetzt >= v || jetzt < z : (von is null || jetzt >= von) && (bis is null || jetzt < bis);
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
                if (x.Art == "warten") { Plan(jetzt + Math.Max(1, (int)Math.Round(x.Minuten * 60)), () => Weiter(l)); return; }
                Log("aktion", Satz(b, x, "dann"), l.Ablauf);
                if (x.Art is "schalten" or "wert") Setzen(x.Entity, Danach(x, zustand[x.Entity]));
            }
            laeuft[l.Ablauf].Remove(l);
            if (schlange.GetValueOrDefault(l.Ablauf) > 0 && laeuft[l.Ablauf].Count == 0) { schlange[l.Ablauf]--; Plan(jetzt, () => Los(l.Ablauf, laeuft[l.Ablauf])); }
        }

        foreach (var a in ablaeufe) foreach (var w in a.Wenn)
        {
            if (w.Art == "zeit") Plan(Sekunde(w.Zeit)!.Value, () => Start(a));
            else if (w.Art == "sonne" && Sekunde(w.Wert == "sunrise" ? b.Aufgang : b.Untergang) is { } s && s + (int)Math.Round(w.Minuten * 60) is >= 0 and var t) Plan(t, () => Start(a));
        }
        foreach (var e in b.Ereignisse) if (Sekunde(e.Zeit) is { } s && zustand.ContainsKey(e.Entity)) Plan(s, () => { Log("ereignis", $"{NameVon(b, e.Entity)}: {ZustandText(e.Zustand, e.Entity.Split('.')[0], b.Geraete.First(g => g.Entity == e.Entity).Einheit)}"); Setzen(e.Entity, e.Zustand); });
        while (q.TryDequeue(out var tu, out var p))
        {
            jetzt = p.Item1; tu();
            if (log.Count > MaxSchritte) { ab = true; Log("fehler", "Abgebrochen: Die Abläufe lösen sich gegenseitig immer wieder aus."); break; }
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
