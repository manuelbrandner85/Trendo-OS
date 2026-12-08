using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Trendo.Core.Sys;

namespace Trendo.Core.DreiD;

/// <summary>Ein Schlüsselbild: Zeit, Kurve und Haltung. Q enthält nur gedrehte Gelenke (Name der Rolle → x, y, z, w).</summary>
public sealed class FpBild
{
    public string Id { get; set; } = ""; public double T { get; set; } public string Kurve { get; set; } = "fliessend"; public Dictionary<string, float[]> Q { get; set; } = []; public float[] Becken { get; set; } = [0, 0, 0]; public float[] Faust { get; set; } = [.25f, .25f];
    public Pose Haltung() { var p = new Pose { Becken = new(Becken[0], Becken[1], Becken[2]), FaustL = Faust[0], FaustR = Faust[1] }; foreach (var (k, v) in Q) p.Q[(int)Enum.Parse<Rolle>(k)] = Quaternion.Normalize(new(v[0], v[1], v[2], v[3])); return p; }
    public void Setzen(Pose p) { static float R(float v) => MathF.Round(v, 5); Becken = [R(p.Becken.X), R(p.Becken.Y), R(p.Becken.Z)]; Faust = [R(p.FaustL), R(p.FaustR)]; Q = []; for (var i = 0; i < p.Q.Length; i++) if (MathF.Abs(p.Q[i].W) < .9999999f) Q[((Rolle)i).ToString()] = [R(p.Q[i].X), R(p.Q[i].Y), R(p.Q[i].Z), R(p.Q[i].W)]; }
}
/// <summary>Art: stehen, gehen, laufen, sitzen, springen (gerechnet), schluessel (eigene Haltungen) oder datei (eingelesene Bewegung). Sitz: Höhe eines Stuhls, auf dem die eigenen Haltungen beruhen.</summary>
public sealed class FpBewegung { public string Id { get; set; } = ""; public string Name { get; set; } = ""; public string Art { get; set; } = "stehen"; public double Wert { get; set; } public bool Schleife { get; set; } public string Datei { get; set; } = ""; public int Spur { get; set; } public double Sitz { get; set; }
    /// <summary>Woher die Bewegung stammt: leer (von Trendo gerechnet oder selbst gebaut), offen, eigen, andere oder mixamo. Umgewandelte Bewegungen behalten Angabe und Datei.</summary>
    public string Herkunft { get; set; } = ""; public List<FpBild> Bilder { get; set; } = []; }
public sealed class FpTeil { public string Bewegung { get; set; } = ""; public double Sek { get; set; } = 2; public double Blende { get; set; } = .4; }
public sealed class FigurProjekt
{
    public string Name { get; set; } = "Neue Figur"; public string Figur { get; set; } = ""; public string FigurName { get; set; } = ""; public string Herkunft { get; set; } = ""; /// <summary>Wie bei Bewegungen: offen, eigen, andere oder mixamo; leer bei der Beispielfigur. „mixamo“ setzt auch Trendo, wenn die Originaldatei es nennt.</summary>
    public string FigurQuelle { get; set; } = ""; public double Faktor { get; set; } public Dictionary<string, string> Rollen { get; set; } = [];
    public List<FpBewegung> Bewegungen { get; set; } = []; public List<FpTeil> Ablauf { get; set; } = []; public bool AmPlatz { get; set; }
}

/// <summary>T-0824b: Dokument des Studios „Figuren &amp; Animation“. Anzeige, Messung und Export holen ihre Bewegungen hier.</summary>
public static class FigurPlan
{
    public const int MaxBewegungen = 60, MaxBilder = 200, MaxTeile = 40;
    static readonly JsonSerializerOptions Opt = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, MaxDepth = 16, NumberHandling = JsonNumberHandling.Strict };
    /// <summary>Die mitgelieferte Figur (bekleideter Mann, 1,78 m, CC0, aus MakeHuman-Daten). Herkunft in THIRD_PARTY.md.</summary>
    public static byte[] Beispiel => _beispiel.Value;
    static readonly Lazy<byte[]> _beispiel = new(() => { using var s = typeof(FigurPlan).Assembly.GetManifestResourceStream("Trendo.Core.DreiD.figur-alltag.glb")!; using var m = new MemoryStream(); s.CopyTo(m); return m.ToArray(); });

    public static JsonObject Json(FigurProjekt p) => JsonSerializer.SerializeToNode(p, Opt)!.AsObject();
    public static FigurProjekt Lesen(JsonObject d)
    {
        const string K = "Das Figurendokument ist beschädigt und lässt sich nicht lesen."; FigurProjekt p; try { p = d.Deserialize<FigurProjekt>(Opt) ?? new(); } catch (Exception e) when (e is JsonException or InvalidOperationException or NotSupportedException) { throw new InvalidDataException(K, e); }
        if (p.Rollen is null || p.Bewegungen is null || p.Ablauf is null || p.Ablauf.Any(t => t is null) || p.Bewegungen.Any(b => b?.Bilder is null || b.Datei is null || b.Bilder.Any(k => k?.Q is null || k.Becken is not { Length: 3 } || k.Faust is not { Length: 2 } || k.Q.Values.Any(v => v is not { Length: 4 })))) throw new InvalidDataException(K);
        return Problem(p) is { } g ? throw new InvalidDataException(g) : p;
    }
    public static string? Problem(FigurProjekt p)
    {
        static bool In(double v, double a, double b) => double.IsFinite(v) && v >= a && v <= b; static bool Datei(string s) => s.Length == 0 || s.Length <= 80 && s == Path.GetFileName(s) && !s.Contains("..");
        if (p.Name is null || p.Name.Trim().Length is 0 or > 60) return "Der Name braucht 1 bis 60 Zeichen."; if (p.Herkunft is null || p.Herkunft.Length > 500 || p.FigurName is null || p.FigurName.Length > 120) return "Herkunft oder Figurname ist zu lang."; if (p.Figur is null || !Datei(p.Figur)) return "Der Dateiname der Figur ist ungültig."; if (p.FigurQuelle is not ("" or "offen" or "eigen" or "andere" or "mixamo")) return "Die Herkunft der Figur ist ungültig.";
        if (p.Faktor != 0 && !In(p.Faktor, 1e-5, 1000)) return "Der Maßstab ist ungültig."; if (p.Rollen.Count > FigurKern.Rollen || p.Rollen.Any(r => !Enum.TryParse<Rolle>(r.Key, out _) || r.Value is null || r.Value.Length > 200)) return "Die Zuordnung der Gelenke ist ungültig.";
        if (p.Bewegungen.Count > MaxBewegungen) return $"Mehr als {MaxBewegungen} Bewegungen gehen nicht."; if (p.Ablauf.Count > MaxTeile) return $"Mehr als {MaxTeile} Teile im Ablauf gehen nicht."; if (p.Bewegungen.Any(b => !DokumentIds.Gueltig(b.Id)) || p.Bewegungen.Select(b => b.Id).Distinct().Count() != p.Bewegungen.Count) return "Eine Bewegung hat eine ungültige Kennung.";
        foreach (var b in p.Bewegungen)
        {
            if (b.Name is null || b.Name.Trim().Length is 0 or > 60) return "Jede Bewegung braucht einen Namen mit 1 bis 60 Zeichen."; if (b.Art is null || b.Art is not ("schluessel" or "datei") && Bewegungen.Arten.All(a => a.Id != b.Art)) return "Diese Art von Bewegung gibt es nicht."; if (!Datei(b.Datei) || b.Spur is < 0 or > 9999 || b.Art == "datei" && b.Datei.Length == 0) return "Die eingelesene Bewegung ist ungültig."; if (b.Herkunft is not ("" or "offen" or "eigen" or "andere" or "mixamo")) return "Die Herkunft einer Bewegung ist ungültig."; if (!In(b.Sitz, 0, 1.5)) return "Die Sitzhöhe ist ungültig.";
            if (Bewegungen.Arten.FirstOrDefault(a => a.Id == b.Art) is { } art && !In(b.Wert, art.Von - 1e-6, art.Bis + 1e-6)) return $"{art.Wert} muss zwischen {art.Von:0.##} und {art.Bis:0.##} {art.Einheit} liegen.";
            if (b.Art == "schluessel" && b.Bilder.Count == 0 || b.Bilder.Count > MaxBilder) return $"Eine eigene Bewegung braucht 1 bis {MaxBilder} Schlüsselbilder."; for (var i = 0; i < b.Bilder.Count; i++)
            {
                var k = b.Bilder[i]; if (!DokumentIds.Gueltig(k.Id) || !In(k.T, 0, 600) || i > 0 && k.T <= b.Bilder[i - 1].T) return "Schlüsselbilder brauchen aufsteigende Zeiten zwischen 0 und 600 s."; if (Bewegungen.Kurven.All(c => c.Id != k.Kurve)) return "Diese Kurve gibt es nicht.";
                if (k.Becken.Any(v => !In(v, -50, 50)) || k.Faust.Any(v => !In(v, 0, 1)) || k.Q.Any(q => !Enum.TryParse<Rolle>(q.Key, out var r) || !Enum.IsDefined(r) || q.Value.Any(v => !In(v, -1.001, 1.001)) || q.Value.Sum(v => v * v) < .5f)) return "Eine Haltung enthält ungültige Werte.";
            }
        }
        foreach (var t in p.Ablauf) if (p.Bewegungen.All(b => b.Id != t.Bewegung) || !In(t.Sek, .1, 300) || !In(t.Blende, 0, 2)) return "Teile im Ablauf dauern 0,1 bis 300 s, der Übergang 0 bis 2 s."; return null;
    }

    public static FpBewegung Anfuegen(FigurProjekt p, string art, double? wert = null)
    {
        var a = Bewegungen.Art(art); if (wert is { } w && (w < a.Von || w > a.Bis)) throw new ArgumentException($"{a.Wert}: möglich sind {a.Von:0.##} bis {a.Bis:0.##} {a.Einheit}."); var b = new FpBewegung { Id = NeueId(p), Name = FreierName(p, a.Name), Art = a.Id, Wert = Math.Round(wert ?? a.Normal, 3), Schleife = a.Schleife }; p.Bewegungen.Add(b); return b;
    }
    public static string NeueId(FigurProjekt p) { for (var i = p.Bewegungen.Count + 1; ; i++) if (p.Bewegungen.All(b => b.Id != "b" + i)) return "b" + i; }
    public static string NeueId(FpBewegung b) { for (var i = b.Bilder.Count + 1; ; i++) if (b.Bilder.All(k => k.Id != "k" + i)) return "k" + i; }
    public static string FreierName(FigurProjekt p, string n) { n = n.Trim(); if (n.Length == 0) n = "Bewegung"; if (n.Length > 50) n = n[..50]; var e = n; for (var i = 2; p.Bewegungen.Any(b => b.Name == e); i++) e = $"{n} {i}"; return e; }

    /// <summary>Rechnet eine Bewegung für die Figur. <paramref name="datei"/> liefert eingelesene Dateien.</summary>
    public static Ablauf Rechnen(FpBewegung b, Skelett s, Func<string, byte[]> datei)
    {
        Ablauf a; if (b.Art == "schluessel") a = Bewegungen.AusSchluesseln(b.Name, [.. b.Bilder.Select(k => new Bewegungen.Schluessel((float)k.T, k.Haltung(), k.Kurve))], b.Schleife, b.Bilder.Any(k => Math.Abs(k.T * 30 - Math.Round(k.T * 30)) > .05) ? 60 : 30);
        else if (b.Art == "datei") { var (l, q) = Einlesen(datei(b.Datei), b.Datei, b.Spur); a = Anpassen(l, q, s); } else a = Bewegungen.Rechnen(b.Art, s, (float)b.Wert, b.Art is "laufen" or "springen" ? 60 : 30); // schnelle Bewegungen: bei 30 Bildern taucht der Fuß dazwischen mehrere Millimeter ein
        return new() { Name = b.Name, Bilder = a.Bilder, Weg = a.Weg, Rate = a.Rate, Schleife = b.Schleife, Quelle = Ablauf.QuelleAus([a.Quelle, b.Herkunft.Length == 0 && b.Art == "datei" ? "offen" : b.Herkunft]) };
    }
    /// <summary>Setzt die Herkunft für alle Bewegungen aus derselben Datei, auch umgewandelte. „Mixamo“ bleibt stehen.</summary>
    public static void HerkunftSetzen(FigurProjekt p, FpBewegung b, string h)
    {
        var l = p.Bewegungen.Where(x => x == b || b.Datei.Length > 0 && x.Datei == b.Datei).ToList(); if (h != "mixamo" && l.Any(x => x.Herkunft == "mixamo")) throw new InvalidOperationException("Diese Bewegung ist als Mixamo eingetragen. Das bleibt so. Eine falsche Wahl nimmst du mit „Rückgängig“ zurück."); foreach (var x in l) x.Herkunft = h;
    }
    /// <summary>Sucht „mixamo“ in einer beliebigen Datei (FBX, DAE, BVH), auch in 16-Bit-Text.</summary>
    public static bool NenntMixamo(ReadOnlySpan<byte> b)
    {
        var w = "mixamo"u8; for (var i = 0; ; i++) { var n = b[i..].IndexOfAny((byte)'m', (byte)'M'); if (n < 0) return false; i += n; foreach (var s in (ReadOnlySpan<int>)[1, 2]) { var k = 1; while (k < w.Length && i + k * s < b.Length && (b[i + k * s] | 32) == w[k]) k++; if (k == w.Length) return true; } }
    }
    /// <summary>Namen der Bewegungen in einer Datei (BVH: genau eine).</summary>
    public static IReadOnlyList<string> Spuren(byte[] b, string name) => name.EndsWith(".bvh", StringComparison.OrdinalIgnoreCase) ? [Einlesen(b, name, 0).A.Name] : new GlbDatei(b).Animationen is { Count: > 0 } l ? [.. l.Select((a, i) => a.Name.Length > 0 ? a.Name : $"Bewegung {i + 1}")] : throw new InvalidDataException("In der Datei ist keine Bewegung.");
    static Ablauf Mit(Ablauf a, string quelle) => new() { Name = a.Name, Bilder = a.Bilder, Weg = a.Weg, Rate = a.Rate, Schleife = a.Schleife, Quelle = quelle };
    /// <summary>Liest eine Bewegung. Nennt die Datei Mixamo, steht das in <see cref="Ablauf.Quelle"/>.</summary>
    public static (Ablauf A, Skelett S) Einlesen(byte[] b, string name, int spur, CancellationToken ct = default)
    {
        if (name.EndsWith(".bvh", StringComparison.OrdinalIgnoreCase)) { if (b.Length > 50 * 1024 * 1024) throw new InvalidDataException("Die BVH-Datei ist größer als 50 MB."); var a = Bvh.Lesen(Encoding.UTF8.GetString(b), "BVH-Bewegung", out var s); return (NenntMixamo(b) ? Mit(a, "mixamo") : a, s); }
        var f = new FigurDatei(b, ct: ct); if (!f.S.Brauchbar) throw new InvalidDataException("Der Figur in der Datei fehlen Gelenke: " + string.Join(", ", f.S.Fehlt) + "."); if (spur >= f.D.Animationen.Count) throw new InvalidDataException("In der Datei ist keine Bewegung."); var g = Bewegungen.AusGlb(f.D, f.S, f.G, f.D.Animationen[spur]); return (f.Mixamo ? Mit(g, "mixamo") : g, f.S);
    }
    /// <summary>Überträgt eine Bewegung auf andere Körpermaße: Beckenweg und Vorwärtsweg wachsen mit der Beinlänge, danach werden die Füße gehalten.</summary>
    public static Ablauf Anpassen(Ablauf a, Skelett von, Skelett zu)
    {
        var f = (zu.M.Ober + zu.M.Unter) / MathF.Max(1e-4f, von.M.Ober + von.M.Unter); var n = new Ablauf { Name = a.Name, Rate = a.Rate, Schleife = a.Schleife, Quelle = a.Quelle, Weg = [.. a.Weg.Select(w => w * f)], Bilder = [.. a.Bilder.Select(p => { var q = p.Kopie(); q.Becken *= f; return q; })] }; return Bewegungen.FuesseHalten(zu, n);
    }
    public static Ablauf Gesamt(FigurProjekt p, Skelett s, Func<string, byte[]> datei)
    {
        var c = new Dictionary<string, Ablauf>(); Ablauf A(string id) => c.TryGetValue(id, out var a) ? a : c[id] = Rechnen(p.Bewegungen.First(b => b.Id == id), s, datei); var l = p.Ablauf.Select(t => (A(t.Bewegung), (float)t.Sek, (float)t.Blende)).ToList(); return Bewegungen.Verbinden(s, "Ablauf", l, l.Any(x => x.Item1.Rate > 45) ? 60 : 30);
    }
    /// <summary>Alles für den Export: jede Bewegung einzeln und der Ablauf, wenn er mindestens zwei Teile hat.</summary>
    public static List<Ablauf> Alle(FigurProjekt p, Skelett s, Func<string, byte[]> datei) { var l = p.Bewegungen.Select(b => Rechnen(b, s, datei)).ToList(); if (p.Ablauf.Count > 1) l.Add(Gesamt(p, s, datei)); return l; }

    /// <summary>Sitzhöhe in Metern für diese Figur, 0 = kein Stuhl nötig.</summary>
    public static float Sitz(FpBewegung b, Skelett s) => b.Art == "sitzen" ? (float)b.Wert * (s.M.Ober + s.M.Unter) / .88f : b.Art == "schluessel" ? (float)b.Sitz : 0;
    /// <summary>Macht aus einer gerechneten Bewegung eigene Schlüsselbilder: so wenige, dass jede Hand und jeder Fuß auf 1 cm stimmt.</summary>
    public static List<FpBild> InSchluessel(Ablauf a, Skelett s, float genau = .01f)
    {
        var n = a.Bilder.Count; if (n < 2) return [Bild(a.Bilder[0], 0, "k1")]; var nimm = new SortedSet<int> { 0, n - 1 }; Rolle[] end = [Rolle.HandL, Rolle.HandR, Rolle.FussL, Rolle.FussR, Rolle.Kopf]; var soll = a.Bilder.Select(p => { var t = s.Stellen(p); return end.Select(t.Ort).ToArray(); }).ToArray(); if (a.Dauer > 60) throw new InvalidOperationException("Die Bewegung ist länger als eine Minute. Kürze sie zuerst.");
        while (nimm.Count < MaxBilder)
        {
            var l = nimm.ToList(); var k = l.Select(i => new Bewegungen.Schluessel(i / a.Rate, a.Bilder[i], "fliessend")).ToList(); var neu = new List<int>(); for (var j = 0; j + 1 < l.Count; j++) { var w = genau; var bei = -1; for (var i = l[j] + 1; i < l[j + 1]; i++) { var t = s.Stellen(Bewegungen.Zwischen(k, i / a.Rate)); for (var e = 0; e < end.Length; e++) { var d = (t.Ort(end[e]) - soll[i][e]).Length(); if (d > w) (w, bei) = (d, i); } } if (bei >= 0) neu.Add(bei); }
            if (neu.Count == 0) break; foreach (var i in neu.Take(MaxBilder - nimm.Count)) nimm.Add(i);
        }
        return [.. nimm.Select((i, j) => Bild(a.Bilder[i], i / a.Rate, "k" + (j + 1)))];
    }
    static FpBild Bild(Pose p, float t, string id) { var k = new FpBild { Id = id, T = Math.Round(t, 3) }; k.Setzen(p); return k; }

    public static readonly (string Id, string Name, string Satz)[] Vorlagen = [("gang", "Gehen und stehen bleiben", "Beispielfigur geht los und hält an"), ("sitz", "Hinsetzen", "Beispielfigur setzt sich auf einen Stuhl"), ("sprung", "Springen", "Beispielfigur springt aus dem Stand")];
    public static FigurProjekt Vorlage(string id)
    {
        var p = new FigurProjekt { FigurName = "Beispielfigur" }; void Teil(FpBewegung b, double s, double bl = .4) => p.Ablauf.Add(new() { Bewegung = b.Id, Sek = s, Blende = bl }); switch (id)
        {
            case "gang": p.Name = "Gehen und stehen bleiben"; var g = Anfuegen(p, "gehen"); var st = Anfuegen(p, "stehen"); Teil(st, 1.5); Teil(g, 4); Teil(st, 1.5); break;
            case "sitz": p.Name = "Hinsetzen"; Anfuegen(p, "sitzen"); break; case "sprung": p.Name = "Springen"; Anfuegen(p, "springen"); break;
        }
        return p;
    }
    public static string Dateiname(FigurProjekt p) { var s = new string([.. p.Name.Trim().Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : "äöüÄÖÜß".Contains(c) ? c switch { 'ä' => 'a', 'ö' => 'o', 'ü' => 'u', 'Ä' => 'A', 'Ö' => 'O', 'Ü' => 'U', _ => 's' } : '_')]).Trim('_'); return s.Length == 0 ? "Figur" : s; }
}
