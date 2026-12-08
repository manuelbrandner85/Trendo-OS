namespace Trendo.Core.Spiele.Brett;

/// <summary>T-0824c: eine Partie nach den Regelbausteinen. Testpartie und Simulation benutzen dieselben Züge. Der Stand entsteht immer durch Nachspielen der Zugliste, Rückgängig nimmt den letzten Zug weg.</summary>
public sealed class BrettPartie
{
    public sealed record Karte(string Serie, int Zeile);
    readonly record struct Wirkung(string Art, int Wert);
    readonly BrettBuch _b; readonly Wuerfel _w; readonly Wirkung[] _feld; readonly string[] _ids; readonly BrettSerie? _ks; readonly Wirkung[] _karte; readonly bool _log; readonly Dictionary<string, (List<int> Stapel, List<int> Ablage)> _stapel = []; readonly int _max;

    public int Spieler { get; }
    /// <summary>Feld-Kennung je Person, leer = neben dem Start.</summary>
    public string[] Ort { get; }
    public int[] Nr { get; }
    public int[] Punkte { get; }
    public int[] Pause { get; }
    public List<Karte>[] Hand { get; }
    public int Dran { get; private set; }
    public int Runde { get; private set; } = 1;
    /// <summary>Leer, solange die Partie läuft. Mehrere = Gleichstand.</summary>
    public List<int> Sieger { get; } = [];
    public bool Vorbei => Sieger.Count > 0;
    public int LetzterWurf { get; private set; }
    /// <summary>Gespielte Züge, auch ausgesetzte. Die letzte Runde endet oft mittendrin, deshalb zählt die Dauer nach Zügen.</summary>
    public int Zuege { get; private set; }
    public List<string> Protokoll { get; } = [];

    public BrettPartie(BrettBuch b, int spieler, BrettZufall misch, bool protokoll = true)
    {
        _b = b; Spieler = spieler; _log = protokoll; _w = Wuerfel.Lesen(b.Regeln.Wuerfel); _max = _w.Max; var s = Brettspiel.Strecke(b); _feld = [default, .. s.Select(f => new Wirkung(f.Wirkung, f.Wert))]; _ids = ["", .. s.Select(f => f.Id)];
        Ort = [.. Enumerable.Repeat("", spieler)]; Nr = new int[spieler]; Punkte = new int[spieler]; Pause = new int[spieler]; Hand = [.. Enumerable.Range(0, spieler).Select(_ => new List<Karte>())];
        _ks = b.Serien.FirstOrDefault(x => x.Id == b.Regeln.Kartenserie); _karte = _ks is null ? [] : [.. _ks.Karten.Select(k => KartenWirkung(_ks, k))];
        foreach (var x in protokoll ? b.Serien : _ks is null ? [] : [_ks]) { var l = x.Karten.SelectMany((k, i) => Enumerable.Repeat(i, k.Anzahl)).ToList(); misch.Mischen(l); _stapel[x.Id] = (l, []); }
    }

    static Wirkung KartenWirkung(BrettSerie s, BrettKarte k)
    {
        var w = Brettspiel.Wert(s, k, "Wirkung").Trim(); var id = Brettspiel.Wirkungen.FirstOrDefault(x => x.Id.Equals(w, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(w, StringComparison.OrdinalIgnoreCase)).Id ?? "?"; return new(id, int.TryParse(Brettspiel.Wert(s, k, "Wert").Trim().Replace('−', '-'), out var v) ? Math.Clamp(v, -1000, 1000) : 0);
    }

    /// <summary>Karten, deren Wirkung Trendo nicht als Baustein kennt.</summary>
    public static int UnklareKarten(BrettBuch b) => b.Serien.FirstOrDefault(x => x.Id == b.Regeln.Kartenserie) is { } s ? s.Karten.Count(k => KartenWirkung(s, k) is { Art: "?" or "karte" } or { Art: "vor" or "zurueck" or "aussetzen", Wert: < 1 }) : 0;

    string Name(int s) => s < _b.Partie.Spieler.Count ? _b.Partie.Spieler[s] : $"Person {s + 1}";
    void Log(string t) { if (_log) Protokoll.Add(t); }
    public int Uebrig(string serie) => _stapel[serie].Stapel.Count;

    /// <summary>Warum der Wurf jetzt nicht geht, oder null.</summary>
    public string? WurfProblem => Vorbei ? "Die Partie ist zu Ende." : _ids.Length < 3 && _b.Regeln.Ende == "strecke" ? "Leg zuerst eine Laufstrecke mit mindestens 2 Feldern an." : Nr[Dran] == 0 && Ort[Dran].Length > 0 ? "Diese Figur steht nicht auf der Laufstrecke. Setz sie von Hand." : null;

    /// <summary>Ein ganzer Zug: aussetzen oder würfeln, ziehen, Feld und Karte ausführen, nächste Person.</summary>
    public void Zug(BrettZufall z)
    {
        if (WurfProblem is { } p) throw new InvalidOperationException(p); var s = Dran; var r = _b.Regeln; Zuege++; if (Pause[s] > 0) { Pause[s]--; Log($"{Name(s)} setzt aus."); Weiter(); return; }
        for (var mal = 0; mal < 10; mal++) // höchstens 10 Würfe je Zug, damit Zusatzwürfe nie endlos laufen
        {
            var w = LetzterWurf = _w.Wurf(z); var noch = r.Nochmal && w == _max && _max > _w.Min; Log($"{Name(s)} würfelt {w}."); var gezogen = Ziehen(s, w, r.Genau); if (Ziel(s)) return;
            noch |= gezogen && Wirken(s, _feld[Nr[s]], z); if (Ziel(s)) return; if (!noch) break; Log($"{Name(s)} würfelt noch einmal.");
        }
        Weiter();
    }

    /// <summary>Ergebnis: Die Figur hat das Feld gewechselt. Nur dann wirkt das Feld.</summary>
    bool Ziehen(int s, int schritte, bool genau)
    {
        var n = _ids.Length - 1; if (n == 0 || schritte == 0) return false; var ziel = Nr[s] + schritte; if (ziel > n && genau) { Log("Der Wurf ist zu hoch, die Figur bleibt stehen."); return false; } ziel = Math.Clamp(ziel, schritte < 0 ? Math.Min(1, Nr[s]) : 0, n); if (ziel == Nr[s]) return false; Nr[s] = ziel; Ort[s] = _ids[ziel]; if (_log) Log($"{Name(s)} steht auf Feld {ziel}.");
        if (_b.Regeln.Schlagen && ziel > 0 && ziel < n) for (var i = 0; i < Spieler; i++) if (i != s && Nr[i] == ziel) { Nr[i] = 0; Ort[i] = ""; Log($"{Name(i)} muss zurück neben den Start."); }
        return true;
    }

    /// <summary>Feld- oder Kartenwirkung. Das Feld, auf dem man dadurch landet, wirkt nicht noch einmal. Ergebnis: noch einmal würfeln.</summary>
    bool Wirken(int s, Wirkung w, BrettZufall z)
    {
        switch (w.Art)
        {
            case "vor": Ziehen(s, w.Wert, _b.Regeln.Genau); break;
            case "zurueck": Ziehen(s, -w.Wert, false); break;
            case "punkte": Punkte[s] += w.Wert; Log($"{Name(s)}: {w.Wert:+0;−0;0} Punkte, jetzt {Punkte[s]}."); break;
            case "aussetzen": Pause[s] += w.Wert; Log($"{Name(s)} setzt {(w.Wert == 1 ? "eine Runde" : w.Wert + " Runden")} aus."); break;
            case "nochmal": return true;
            case "karte" when _ks is not null:
                if (Abheben(_ks.Id, z) is not { } k) { Log("Der Stapel ist leer."); break; } _stapel[_ks.Id].Ablage.Add(k); if (_log) Log($"{Name(s)} zieht „{Titel(_ks, k)}“."); return _karte[k].Art is not ("karte" or "?") && Wirken(s, _karte[k], z);
        }
        return false;
    }

    int? Abheben(string serie, BrettZufall z) { var (st, ab) = _stapel[serie]; if (st.Count == 0) { if (ab.Count == 0) return null; st.AddRange(ab); ab.Clear(); z.Mischen(st); Log("Die Ablage wird neu gemischt."); } var k = st[^1]; st.RemoveAt(st.Count - 1); return k; }
    public static string Titel(BrettSerie s, int zeile) { var w = s.Karten[zeile].Werte[0]; return w.Length > 0 ? w : $"Karte {zeile + 1}"; }

    bool Ziel(int s)
    {
        if (_b.Regeln.Ende == "strecke" && Nr[s] == _ids.Length - 1 && Nr[s] > 0 || _b.Regeln.Ende == "punkte" && Punkte[s] >= _b.Regeln.Punkte) { Sieger.Add(s); Log($"{Name(s)} gewinnt in Runde {Runde}."); return true; } return false;
    }

    void Weiter()
    {
        if (++Dran < Spieler) return; Dran = 0; if (_b.Regeln.Ende == "runden" && Runde >= _b.Regeln.Runden) { var m = Punkte.Max(); for (var i = 0; i < Spieler; i++) if (Punkte[i] == m) Sieger.Add(i); Log(Sieger.Count == 1 ? $"{Name(Sieger[0])} gewinnt mit {m} Punkten." : $"Gleichstand mit {m} Punkten: {string.Join(", ", Sieger.Select(Name))}."); return; } Runde++;
    }

    void Hinzu(BrettZug g, BrettZufall z)
    {
        var s = g.Spieler is >= 0 && g.Spieler < Spieler ? g.Spieler : Dran; if (Vorbei) throw new InvalidOperationException("Die Partie ist zu Ende.");
        switch (g.Art)
        {
            case "wurf": Zug(z); break;
            case "weiter": Log($"{Name(Dran)} ist fertig."); Weiter(); break;
            case "setzen": var f = _b.Plan.Felder.FirstOrDefault(x => x.Id == g.Ziel) ?? throw new InvalidOperationException("Das Feld gibt es nicht mehr."); Ort[s] = f.Id; Nr[s] = f.Nr; Log($"{Name(s)} setzt die Figur auf {(f.Text.Length > 0 ? "„" + f.Text + "“" : f.Nr > 0 ? "Feld " + f.Nr : "ein Feld")}."); Ziel(s); break;
            case "punkte": Punkte[s] += Math.Clamp(g.Wert, -1000, 1000); Log($"{Name(s)}: {g.Wert:+0;−0;0} Punkte von Hand, jetzt {Punkte[s]}."); Ziel(s); break;
            case "ziehen": if (!_stapel.ContainsKey(g.Ziel)) throw new InvalidOperationException("Den Stapel gibt es nicht mehr."); if (Abheben(g.Ziel, z) is not { } k) throw new InvalidOperationException("Der Stapel ist leer."); Hand[s].Add(new(g.Ziel, k)); Log($"{Name(s)} nimmt eine Karte auf die Hand."); break;
            case "legen": if (g.Wert < 0 || g.Wert >= Hand[s].Count) throw new InvalidOperationException("Diese Karte ist nicht auf der Hand."); var h = Hand[s][g.Wert]; Hand[s].RemoveAt(g.Wert); _stapel[h.Serie].Ablage.Add(h.Zeile); Log($"{Name(s)} legt „{Titel(_b.Serien.First(x => x.Id == h.Serie), h.Zeile)}“ ab."); break;
            default: throw new InvalidOperationException("Unbekannter Zug.");
        }
    }

    /// <summary>Stand der gespeicherten Testpartie. Jeder Zug hat seinen eigenen Zufall aus Saat und Zugnummer.</summary>
    public static BrettPartie Stand(BrettBuch b)
    {
        if (b.Partie.Spieler.Count < 2) throw new InvalidOperationException("Starte zuerst eine Testpartie."); var p = new BrettPartie(b, b.Partie.Spieler.Count, BrettZufall.Aus(b.Partie.Saat, 0)); for (var i = 0; i < b.Partie.Zuege.Count; i++) p.Hinzu(b.Partie.Zuege[i], BrettZufall.Aus(b.Partie.Saat, i + 1)); return p;
    }

    // ---------------- Simulation ----------------

    public sealed record Platz(double Anteil, double Von, double Bis, int Siege);
    /// <param name="Runden">Runde, in der Schluss ist. Sie ist meist angebrochen; die Minuten zählen deshalb nach gespielten Zügen.</param>
    /// <param name="Offen">Partien, die nach 1000 Runden kein Ende hatten.</param>
    public sealed record Simulation(IReadOnlyList<Platz> Plaetze, int Partien, int Gleichstand, int Offen, double Runden, double Streuung, double Median, double Fruehe, double Spaete, double Minuten, IReadOnlyList<string> Nicht);
    public const int RundenGrenze = 1000;

    /// <summary>95-%-Bereich nach Wilson.</summary>
    public static (double Von, double Bis) Wilson(int k, int n) { const double z = 1.959964; var p = (double)k / n; var m = 1 + z * z / n; var c = p + z * z / (2 * n); var w = z * Math.Sqrt(p * (1 - p) / n + z * z / (4.0 * n * n)); return (Math.Max(0, (c - w) / m), Math.Min(1, (c + w) / m)); }

    /// <summary>Was die Simulation nicht abbildet.</summary>
    public static List<string> NichtSimuliert(BrettBuch b)
    {
        var l = b.Regeln.Freitext.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(t => "Freie Regel: " + t).ToList(); var u = UnklareKarten(b); if (u > 0) l.Add(u == 1 ? "1 Ereigniskarte hat keine Wirkung, die Trendo rechnen kann." : $"{u} Ereigniskarten haben keine Wirkung, die Trendo rechnen kann.");
        if (b.Plan.Felder.Any(f => f.Wirkung == "karte") && b.Regeln.Kartenserie.Length == 0) l.Add("Kartenfelder bleiben ohne Wirkung, weil keine Ereigniskarten gewählt sind."); var ab = b.Plan.Felder.Count(f => f.Nr == 0); if (ab > 0) l.Add(ab == 1 ? "1 Feld liegt abseits der Laufstrecke." : $"{ab} Felder liegen abseits der Laufstrecke.");
        var nr = b.Plan.Felder.ToDictionary(f => f.Id, f => f.Nr); if (b.Plan.Wege.Any(w => nr[w.Von] > 0 && nr[w.Nach] > 0 && Math.Abs(nr[w.Von] - nr[w.Nach]) != 1)) l.Add("Abzweigungen und Abkürzungen: Die Simulation geht immer die Nummern entlang."); if (b.Serien.Any(s => s.Id != b.Regeln.Kartenserie)) l.Add("Handkarten, Plättchen und Marker, über die Menschen entscheiden."); return l;
    }

    public static Simulation Simulieren(BrettBuch b, int spieler, int partien, int saat, CancellationToken ct = default)
    {
        if (Brettspiel.Strecke(b).Count < 2) throw new InvalidOperationException("Leg zuerst eine Laufstrecke mit mindestens 2 Feldern an."); var siege = new int[spieler]; int gleich = 0, offen = 0; var runden = new List<int>(partien); long zuege = 0;
        for (var i = 0; i < partien; i++)
        {
            if (i % 256 == 0) ct.ThrowIfCancellationRequested(); var z = BrettZufall.Aus(saat, i); var p = new BrettPartie(b, spieler, z, false); while (!p.Vorbei && p.Runde <= RundenGrenze) p.Zug(z);
            if (!p.Vorbei) { offen++; continue; } runden.Add(p.Runde); zuege += p.Zuege; if (p.Sieger.Count > 1) gleich++; else siege[p.Sieger[0]]++;
        }
        runden.Sort(); var n = runden.Count; double Q(double q) => n == 0 ? double.NaN : runden[(int)Math.Min(n - 1, Math.Floor(q * n))]; var m = n == 0 ? double.NaN : runden.Average(); var sd = n < 2 ? 0 : Math.Sqrt(runden.Sum(r => (r - m) * (r - m)) / (n - 1)); var med = n == 0 ? double.NaN : n % 2 == 1 ? runden[n / 2] : (runden[n / 2 - 1] + runden[n / 2]) / 2.0;
        return new([.. siege.Select(k => { var (von, bis) = Wilson(k, partien); return new Platz((double)k / partien, von, bis, k); })], partien, gleich, offen, m, sd, med, Q(0.05), Q(0.95), (double)zuege / n * b.Regeln.Sekunden / 60, NichtSimuliert(b));
    }
}
