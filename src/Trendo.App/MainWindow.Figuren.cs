using System.Globalization;
using System.Numerics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Zeichner = Trendo.Core.DreiD.Raster;

namespace Trendo.App;

/// <summary>T-0824b (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Figuren &amp; Animation“ (STUDIO-CHARACTER-01). Vier Ansichten: Figur, Haltung, Bewegung, Bild.
/// Kern: <see cref="FigurPlan"/>, <see cref="FigurDatei"/>, <see cref="Skelett"/>, <see cref="Bewegungen"/>, <see cref="Bvh"/>. Vorbilder nur nach Arbeitsweise: Cascadeur, Mixamo, Rigify.
/// Abgrenzung: „Animation &amp; Motion“ bewegt 2D-Grafik; Mixamo-Dateien gehen nur über „Spiele bauen“ ins fertige Spiel.</summary>
public partial class MainWindow
{
    public const string FigKey = "figuren-programm", FigStudio = "STUDIO-CHARACTER-01";
    public static readonly string[] FgModes = ["Figur", "Haltung", "Bewegung", "Bild"];
    const int FgW = 660, FgH = 600; const string FgGesamt = "ablauf";
    static readonly Rolle[] FgGriffe = [Rolle.HandL, Rolle.HandR, Rolle.FussL, Rolle.FussR, Rolle.Becken];
    static readonly IBrush FgLinie = new ImmutableSolidColorBrush(Color.Parse("#B3F0D27A")), FgFlaeche = new ImmutableSolidColorBrush(Color.Parse("#1AFFFFFF")), FgBlau = new ImmutableSolidColorBrush(Color.Parse("#7DB7E8")), FgGruen = new ImmutableSolidColorBrush(Color.Parse("#8CCB90"));
    readonly Dictionary<string, int> _fgMode = [], _fgGelenk = [], _fgTeil = [];
    readonly Dictionary<string, string> _fgSel = [], _fgFoto = [];
    readonly Dictionary<string, double> _fgZeit = [];
    readonly Dictionary<string, (float Dreh, float Hoch, float Nah)> _fgKam = [];
    string _fgNeu = "gehen", _fgRolle = nameof(Rolle.Becken); bool _fgSkelett = true, _fgFein, _fgSpielt;
    (string Schluessel, FigurDatei F, Dictionary<int, Textur?> Bild)? _fgFigur; readonly Dictionary<string, Ablauf> _fgAblauf = []; Netz3? _fgBoden;

    private void InitFiguren() => RegisterProgram(FachTabs, FgSpec(), "figur", "figuren", "charakter", "animation", "skelett", "rig", "pose", "gehen", "laufen", "bvh", "motion capture", "gelenke", "bewegung", "cascadeur");

    public static FigurProjekt FgProjekt(ProgramDocument d) => FigurPlan.Lesen(d.Data);
    public int FgModeOf(ProgramDocument d) => _fgMode.GetValueOrDefault(d.Id);
    public void FgSetMode(ProgramDocument d, int m) { _fgMode[d.Id] = Math.Clamp(m, 0, FgModes.Length - 1); _fgSpielt = false; }
    void FgAendern(ProgramDocument d, string label, Action<FigurProjekt> f) { var p = FgProjekt(d); f(p); if (FigurPlan.Problem(p) is { } g) throw new ArgumentException(g); GeldSetzen(d, label, FigurPlan.Json(p)); }
    FpBewegung? FgWahl(ProgramDocument d, FigurProjekt p) => _fgSel.GetValueOrDefault(d.Id) == FgGesamt && p.Ablauf.Count > 0 ? null : p.Bewegungen.FirstOrDefault(b => b.Id == _fgSel.GetValueOrDefault(d.Id)) ?? (_fgSel.ContainsKey(d.Id) || p.Ablauf.Count == 0 ? p.Bewegungen.FirstOrDefault() : null);
    public void FgWaehlen(ProgramDocument d, string id) { _fgSel[d.Id] = id; _fgZeit[d.Id] = 0; _fgSpielt = false; }
    public void FgZeitSetzen(ProgramDocument d, double t) { _fgZeit[d.Id] = Math.Max(0, t); _fgSpielt = false; }
    byte[] FgBytes(string n) => File.ReadAllBytes(DdDatei(n));

    // ---------------- Figur und Bewegung: Anzeige, Messung und Export nehmen denselben Weg ----------------

    static string FgSchluessel(FigurProjekt p) => p.Figur + "|" + p.FigurQuelle + "|" + p.Faktor.ToString("R", CultureInfo.InvariantCulture) + "|" + string.Join(";", p.Rollen.OrderBy(r => r.Key).Select(r => r.Key + "=" + r.Value));
    static FigurDatei FgBauen(FigurProjekt p, byte[] b, CancellationToken ct = default) => new(b, p.Rollen, (float)p.Faktor, ct, p.FigurQuelle == "mixamo") { Offen = p.Figur.Length > 0 && p.FigurQuelle is "" or "offen" };
    public FigurDatei FgFigur(FigurProjekt p)
    {
        var s = FgSchluessel(p); if (_fgFigur is { } c && c.Schluessel == s) return c.F; var f = FgBauen(p, p.Figur.Length == 0 ? FigurPlan.Beispiel : FgBytes(p.Figur));
        _fgFigur = (s, f, DdTexturen(f.D, f.D.Stoffe.Select(x => x.Bild))); _fgAblauf.Clear(); return f;
    }
    Ablauf FgRechnen(FigurProjekt p, FigurDatei f, FpBewegung? b)
    {
        var s = b is null ? FigurPlan.Json(p).ToJsonString() : System.Text.Json.JsonSerializer.Serialize(b); if (_fgAblauf.TryGetValue(s, out var a)) return a; if (_fgAblauf.Count > 60) _fgAblauf.Clear(); return _fgAblauf[s] = b is null ? FigurPlan.Gesamt(p, f.S, FgBytes) : FigurPlan.Rechnen(b, f.S, FgBytes);
    }
    /// <summary>Stühle, auf die sich die Figur setzt: Ort des Beckens am Boden und Sitzhöhe.</summary>
    List<(Vector3 Ort, float Sitz)> FgStuehle(FigurProjekt p, FigurDatei f, FpBewegung? b)
    {
        var l = new List<(Vector3, float)>(); if (b is not null) { if (FigurPlan.Sitz(b, f.S) is > 0 and var s) l.Add((default, s)); return l; } var a = FgRechnen(p, f, null); double t = 0; foreach (var x in p.Ablauf) { var q = p.Bewegungen.First(z => z.Id == x.Bewegung); if (FigurPlan.Sitz(q, f.S) is > 0 and var s) { a.Bei((float)Math.Min(a.Dauer, t + x.Blende), out var w); l.Add((w, s)); } t += x.Sek; } return l;
    }
    /// <summary>So weit steht die Stuhlmitte vor dem Becken (m): das Gesäß bleibt vor der Lehne und ganz auf dem Polster.</summary>
    const float StuhlVor = .06f;
    static readonly string[] FgSkripte = ["trendo_figur.py", "trendo_moebel.py"];
    /// <summary>Der mitgelieferte Stuhl, in der Höhe an den Sitz angepasst. Das Polster gibt 2 cm nach.</summary>
    IEnumerable<Netz3> FgStuhl(FigurDatei f, (Vector3 Ort, float Sitz) s) { var g = s.Sitz / .493f; var o = s.Ort + new Vector3(0, 0, -Bewegungen.SitzTiefe(f.S) + StuhlVor); return DdMoebel("stuhl").Select(n => new Netz3 { P = [.. n.P.Select(p => new Vector3(p.X, p.Y <= .5f ? p.Y * g : p.Y - .5f + .5f * g, p.Z) + o)], N = n.N, Uv = n.Uv, I = n.I, A = n.A, Name = n.Name }); }

    Netz3 FgBoden()
    {
        if (_fgBoden is { } b) return b; var px = new byte[256 * 256 * 4]; for (var y = 0; y < 256; y++) for (var x = 0; x < 256; x++) { var v = (byte)(x < 3 || y < 3 ? 96 : 128); var i = (y * 256 + x) * 4; px[i] = v; px[i + 1] = v; px[i + 2] = (byte)(v + 2); px[i + 3] = 255; }
        const int N = 30; var P = new List<Vector3>(); var I = new List<int>(); for (var z = -N; z <= N; z += 2) for (var x = -N; x <= N; x += 2) { P.Add(new(x, 0, z)); } var br = N + 1; for (var z = 0; z < N; z++) for (var x = 0; x < N; x++) { var i = z * br + x; I.AddRange([i, i + br, i + 1, i + 1, i + br, i + br + 1]); }
        return _fgBoden = new Netz3 { P = [.. P], N = [.. P.Select(_ => Vector3.UnitY)], Uv = [.. P.Select(q => new Vector2(q.X * 2, q.Z * 2))], I = [.. I], A = new(Vector3.One, new(256, 256, px), 0, .95f), Schatten = false, Name = "Boden" };
    }
    Kamera3 FgKamera(string id, FigurDatei f, Vector3 weg) { var (dr, ho, na) = _fgKam.GetValueOrDefault(id, (.55f, .12f, 1)); var h = Math.Clamp(f.Hoehe * f.S.Faktor, .05f, 50); var z = new Vector3(weg.X, h * .5f, weg.Z); var w = h * 2.75f / na; return new(z + new Vector3(MathF.Sin(dr) * MathF.Cos(ho), MathF.Sin(ho), MathF.Cos(dr) * MathF.Cos(ho)) * w, z, .48f); }
    byte[] FgZeichnen(FigurDatei f, Pose? po, Vector3 weg, IEnumerable<(Vector3, float)> stuehle, Kamera3 k, int w, int h)
    {
        var l = new Licht3(); var n = f.Netze(po, i => _fgFigur?.Bild.GetValueOrDefault(i), weg); foreach (var s in stuehle) n.AddRange(FgStuhl(f, s)); var sch = Zeichner.Schatten(n, l.ZurSonne, 1024); n.Add(FgBoden()); return Zeichner.Zeichnen(n, k, l, w, h, sch);
    }

    /// <summary>Drehbare Ansicht. Mit Griffen lassen sich Hände, Füße und Becken ziehen; erst beim Loslassen ändert sich das Dokument.</summary>
    sealed class FgSicht : Canvas { public Action<Pose?, Vector3, bool> Zeigen = (_, _, _) => { }; }
    FgSicht FgAnsicht(ProgramDocument d, FigurDatei f, Pose? pose, Vector3 weg, List<(Vector3, float)> stuehle, Action<Pose>? fertig)
    {
        var im = new Image { Name = "fg-bild", Width = FgW, Height = FgH, Stretch = Stretch.Fill }; AutomationProperties.SetName(im, "Figur in 3D"); var oben = new Canvas { Width = FgW, Height = FgH, IsHitTestVisible = false };
        var cv = new FgSicht { Name = "fg-ansicht", Width = FgW, Height = FgH, Background = Brushes.Transparent, Focusable = true, ClipToBounds = true, Children = { im, oben } }; AutomationProperties.SetName(cv, "Ansicht drehen: ziehen oder Pfeiltasten, Plus und Minus für den Abstand"); var jetzt = pose; var ort = weg; Kamera3 kam = null!; Skelett.Stellung? st = null;
        void Malen(Pose? p, Vector3 w, bool grob)
        {
            jetzt = p; ort = w; kam = FgKamera(d.Id, f, w); int b = grob ? FgW : FgW * 3 / 2, h = grob ? FgH : FgH * 3 / 2; im.Source = DdSchnell(b, h, FgZeichnen(f, p, w, stuehle, kam, b, h)); oben.Children.Clear(); if (!f.S.Brauchbar) return; st = f.S.Stellen(p ?? new(), w); Point B(Vector3 q) { var v = kam.Bildpunkt(q, FgW, FgH); return new(v.X, v.Y); }
            Vector3 O(Rolle r) => p is null ? f.S.RuheOrt(r) : st.Ort(r); if (_fgSkelett) for (var r = 1; r < FigurKern.Rollen; r++) if (f.S.Von[r].Length > 0) oben.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = B(O(FigurKern.Eltern((Rolle)r))), EndPoint = B(O((Rolle)r)), Stroke = FgLinie, StrokeThickness = 2 });
            if (fertig is not null) foreach (var g in FgGriffe) { var q = B(st.Ort(g)); var e = new Avalonia.Controls.Shapes.Ellipse { Width = 18, Height = 18, Fill = Accent, Stroke = HbDunkel, StrokeThickness = 2 }; SetLeft(e, q.X - 9); SetTop(e, q.Y - 9); oben.Children.Add(e); }
        }
        static void SetLeft(Control c, double v) => Canvas.SetLeft(c, v); static void SetTop(Control c, double v) => Canvas.SetTop(c, v);
        Rolle? griff = null; Pose? basis = null; Vector3 start = default; Point? von = null; var geaendert = false;
        cv.PointerPressed += (_, e) =>
        {
            _fgSpielt = false; cv.Focus(); von = e.GetPosition(cv); griff = null; geaendert = false; if (fertig is not null && st is not null && jetzt is not null) foreach (var g in FgGriffe) { var q = kam.Bildpunkt(st.Ort(g), FgW, FgH); if (Math.Abs(q.X - von.Value.X) < 15 && Math.Abs(q.Y - von.Value.Y) < 15) { griff = g; basis = jetzt; start = st.Ort(g); break; } } e.Pointer.Capture(cv); e.Handled = true;
        };
        cv.PointerMoved += (_, e) =>
        {
            if (von is not { } v) return; var q = e.GetPosition(cv); if (griff is { } g) { var r = kam.Strahl((float)q.X, (float)q.Y, FgW, FgH); var n = Vector3.Normalize(kam.Ziel - kam.Ort); var t = Vector3.Dot(start - kam.Ort, n) / Vector3.Dot(r, n); geaendert = true; Malen(FgZiehen(f.S, basis!, g, kam.Ort + r * t - ort), ort, true); }
            else { var (dr, ho, na) = _fgKam.GetValueOrDefault(d.Id, (.55f, .12f, 1)); _fgKam[d.Id] = (dr - (float)(q.X - v.X) * .01f, Math.Clamp(ho + (float)(q.Y - v.Y) * .008f, -.1f, 1.4f), na); von = q; Malen(jetzt, ort, true); }
        };
        cv.PointerReleased += (_, e) => { if (von is null) return; von = null; e.Pointer.Capture(null); if (griff is not null && geaendert && jetzt is { } p) { griff = null; ProgramRun(FigKey, () => fertig!(p)); } else Malen(jetzt, ort, false); };
        void Kam(float x, float y, float z) { var (dr, ho, na) = _fgKam.GetValueOrDefault(d.Id, (.55f, .12f, 1)); _fgKam[d.Id] = (dr + x, Math.Clamp(ho + y, -.1f, 1.4f), Math.Clamp(na * z, .4f, 5)); Malen(jetzt, ort, false); }
        cv.PointerWheelChanged += (_, e) => { Kam(0, 0, e.Delta.Y > 0 ? 1.12f : 1 / 1.12f); e.Handled = true; };
        cv.KeyDown += (_, e) => { var k = e.Key switch { Key.Left => (-.15f, 0f, 1f), Key.Right => (.15f, 0, 1), Key.Up => (0, .1f, 1), Key.Down => (0, -.1f, 1), Key.Add or Key.OemPlus => (0, 0, 1.12f), Key.Subtract or Key.OemMinus => (0, 0, 1 / 1.12f), _ => default }; if (k == default) return; Kam(k.Item1, k.Item2, k.Item3); e.Handled = true; };
        cv.Zeigen = Malen; Malen(pose, weg, false); return cv;
    }
    static Control FgRahmen(Control c, double hoehe = 600) => new Viewbox { Child = c, Stretch = Stretch.Uniform, MaxHeight = hoehe, HorizontalAlignment = HorizontalAlignment.Left };

    /// <summary>Zieht eine Hand, einen Fuß oder das Becken an einen Ort. Füße bleiben beim Becken stehen, Gelenke in ihren Grenzen.</summary>
    public static Pose FgZiehen(Skelett s, Pose von, Rolle r, Vector3 ziel)
    {
        var p = von.Kopie(); var st = s.Stellen(p); if (r == Rolle.Becken) { Vector3 l = st.Ort(Rolle.FussL), q = st.Ort(Rolle.FussR); Quaternion ql = st.Rq[(int)Rolle.FussL], qr = st.Rq[(int)Rolle.FussR]; p.Becken += ziel - st.Ort(r); s.Greifen(p, Rolle.FussL, l, null, ql); s.Greifen(p, Rolle.FussR, q, null, qr); } else { if (r is Rolle.FussL or Rolle.FussR) ziel.Y = MathF.Max(ziel.Y, s.M.Knoechel); s.Greifen(p, r, ziel); } return FigurKern.Begrenzen(p);
    }

    // ---------------- Befehle ----------------

    public void FgNeu(ProgramDocument d, string? art = null) { var n = ""; FgAendern(d, "Bewegung hinzugefügt", p => { var b = FigurPlan.Anfuegen(p, art ?? _fgNeu); n = b.Name; FgWaehlen(d, b.Id); }); if (FgModeOf(d) != 2) FgSetMode(d, 2); _progMsg[FigKey] = $"„{n}“ hinzugefügt."; }
    FpBewegung FgPflicht(ProgramDocument d, FigurProjekt p) => FgWahl(d, p) ?? throw new InvalidOperationException(p.Bewegungen.Count == 0 ? "Es gibt noch keine Bewegung." : "Wähl zuerst eine einzelne Bewegung.");
    public void FgFeld(ProgramDocument d, string feld, string wert) => FgAendern(d, "Bewegung geändert", p =>
    {
        var b = FgPflicht(d, p); switch (feld) { case "name": b.Name = HbText(wert, 60); break; case "wert": b.Wert = MtZahl(wert, "Wert"); break; case "schleife": b.Schleife = wert == "1"; break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });
    static readonly (string Id, string Name)[] FgQuellen = [("offen", "Bitte wählen"), ("eigen", "Selbst gemacht"), ("andere", "Andere Quelle, Weitergabe erlaubt"), ("mixamo", "Mixamo, nur im fertigen Spiel")];
    /// <summary>Woher eine eingelesene Bewegung stammt. Das sagt nur die Person; „Mixamo“ sperrt die einzelne Ausgabe.</summary>
    public void FgHerkunft(ProgramDocument d, string wert) { if (NurPersonSperre(FigKey, "Herkunft angeben")) return; FgAendern(d, "Herkunft angegeben", p => FigurPlan.HerkunftSetzen(p, FgPflicht(d, p), wert)); _progMsg[FigKey] = wert == "mixamo" ? "Als Mixamo eingetragen. Einzeln ausgeben geht damit nicht, im fertigen Spiel über „Spiele bauen“ schon." : "Herkunft eingetragen."; }
    /// <summary>T-0824m: Woher die eingelesene Figur stammt, gefragt wie bei Bewegungen. Ohne Angabe gibt Trendo die Figur nicht aus.</summary>
    public void FgFigurHerkunft(ProgramDocument d, string wert)
    {
        if (NurPersonSperre(FigKey, "Herkunft angeben")) return; FgAendern(d, "Herkunft der Figur angegeben", p => { if (wert != "mixamo" && (p.FigurQuelle == "mixamo" || FgFigur(p).Mixamo)) throw new InvalidOperationException("Diese Figur ist als Mixamo eingetragen. Das bleibt so. Eine falsche Wahl nimmst du mit „Rückgängig“ zurück."); p.FigurQuelle = wert; });
        _progMsg[FigKey] = wert == "mixamo" ? FigurDatei.MixamoFigur : wert == "offen" ? FigurDatei.FigurOffen : "Herkunft eingetragen.";
    }
    public void FgFigurMixamo(ProgramDocument d) => FgFigurHerkunft(d, "mixamo");
    public void FgWeg(ProgramDocument d) { FgAendern(d, "Bewegung gelöscht", p => { var b = FgPflicht(d, p); p.Bewegungen.Remove(b); p.Ablauf.RemoveAll(t => t.Bewegung == b.Id); }); _fgSel.Remove(d.Id); }
    /// <summary>Macht aus einer gerechneten oder eingelesenen Bewegung eine eigene. Das Original bleibt.</summary>
    public void FgUmwandeln(ProgramDocument d)
    {
        var p0 = FgProjekt(d); var f = FgFigur(p0); var b0 = FgPflicht(d, p0); if (b0.Art == "schluessel") throw new InvalidOperationException("Diese Bewegung besteht schon aus Schlüsselbildern."); var l = FigurPlan.InSchluessel(FgRechnen(p0, f, b0), f.S);
        FgAendern(d, "In Schlüsselbilder umgewandelt", p => { var b = new FpBewegung { Id = FigurPlan.NeueId(p), Name = FigurPlan.FreierName(p, b0.Name + " eigene"), Art = "schluessel", Schleife = b0.Schleife, Datei = b0.Datei, Herkunft = FgRechnen(p0, f, b0).Quelle is { Length: > 0 } q ? q : b0.Herkunft, Sitz = Math.Round(FigurPlan.Sitz(b0, f.S), 4), Bilder = l }; p.Bewegungen.Add(b); FgWaehlen(d, b.Id); }); _fgMode[d.Id] = 1; _progMsg[FigKey] = $"{l.Count} Schlüsselbilder angelegt. Das Original bleibt erhalten.";
    }
    public void FgHaltungNeu(ProgramDocument d)
    {
        var f = FgFigur(FgProjekt(d)); var st = Bewegungen.Rechnen("stehen", f.S, 0).Bilder[0]; FgAendern(d, "Eigene Bewegung angelegt", p => { var k = new FpBild { Id = "k1" }; k.Setzen(st); var b = new FpBewegung { Id = FigurPlan.NeueId(p), Name = FigurPlan.FreierName(p, "Eigene Bewegung"), Art = "schluessel", Bilder = [k] }; p.Bewegungen.Add(b); FgWaehlen(d, b.Id); }); _fgMode[d.Id] = 1; _progMsg[FigKey] = "Zieh die goldenen Griffe. Wähl eine andere Zeit, dann entsteht dort das nächste Schlüsselbild.";
    }
    static Pose FgPoseBei(FpBewegung b, double t) => Bewegungen.Zwischen([.. b.Bilder.Select(k => new Bewegungen.Schluessel((float)k.T, k.Haltung(), k.Kurve))], (float)t);
    static FpBild? FgBildBei(FpBewegung b, double t) => b.Bilder.FirstOrDefault(k => Math.Abs(k.T - t) < .017);
    /// <summary>Schreibt eine Haltung an die aktuelle Zeit: ins vorhandene Schlüsselbild oder in ein neues.</summary>
    public void FgHaltung(ProgramDocument d, Func<Pose, Pose> f, string label = "Haltung geändert")
    {
        var t = Math.Round(_fgZeit.GetValueOrDefault(d.Id), 3); FgAendern(d, label, p => { var b = FgPflicht(d, p); if (b.Art != "schluessel") throw new InvalidOperationException("Wandle die Bewegung zuerst in Schlüsselbilder um."); var h = f(FgPoseBei(b, t)); var k = FgBildBei(b, t); if (k is null) { if (b.Bilder.Count >= FigurPlan.MaxBilder) throw new InvalidOperationException($"Mehr als {FigurPlan.MaxBilder} Schlüsselbilder gehen nicht."); k = new() { Id = FigurPlan.NeueId(b), T = t, Kurve = b.Bilder.LastOrDefault(x => x.T < t)?.Kurve ?? "fliessend" }; b.Bilder.Add(k); b.Bilder.Sort((x, y) => x.T.CompareTo(y.T)); } k.Setzen(h); });
    }
    public void FgBildTun(ProgramDocument d, string was, string wert = "") => FgAendern(d, was == "weg" ? "Schlüsselbild gelöscht" : "Schlüsselbild geändert", p =>
    {
        var b = FgPflicht(d, p); var k = b.Art == "schluessel" ? FgBildBei(b, _fgZeit.GetValueOrDefault(d.Id)) : null; if (k is null) throw new InvalidOperationException("Wähl zuerst ein Schlüsselbild auf der Zeitleiste.");
        if (was == "weg") { if (b.Bilder.Count == 1) throw new InvalidOperationException("Das letzte Schlüsselbild bleibt. Lösch stattdessen die Bewegung."); b.Bilder.Remove(k); } else if (was == "kurve") k.Kurve = wert; else { k.T = Math.Round(MtZahl(wert.Replace("s", ""), "Zeit"), 3); b.Bilder.Sort((x, y) => x.T.CompareTo(y.T)); _fgZeit[d.Id] = k.T; }
    });
    public void FgGleichgewicht(ProgramDocument d) { var s = FgFigur(FgProjekt(d)).S; FgHaltung(d, s.Ausgleichen, "Ins Gleichgewicht gebracht"); _progMsg[FigKey] = "Der Schwerpunkt liegt wieder über den Füßen."; }

    public void FgTeilNeu(ProgramDocument d) => FgAendern(d, "Teil im Ablauf", p => { var f = FgFigur(p); var b = FgPflicht(d, p); var a = FgRechnen(p, f, b); p.Ablauf.Add(new() { Bewegung = b.Id, Sek = b.Schleife ? 3 : Math.Round(Math.Clamp(a.Dauer, .1, 300), 2), Blende = p.Ablauf.Count == 0 ? 0 : .4 }); _fgTeil[d.Id] = p.Ablauf.Count - 1; });
    public void FgTeilTun(ProgramDocument d, string was, string wert = "") => FgAendern(d, "Ablauf geändert", p =>
    {
        var i = _fgTeil.GetValueOrDefault(d.Id); if (i < 0 || i >= p.Ablauf.Count) throw new InvalidOperationException("Wähl zuerst einen Teil des Ablaufs."); var t = p.Ablauf[i];
        switch (was) { case "weg": p.Ablauf.RemoveAt(i); _fgTeil[d.Id] = Math.Max(0, i - 1); break; case "hoch": if (i > 0) { (p.Ablauf[i], p.Ablauf[i - 1]) = (p.Ablauf[i - 1], p.Ablauf[i]); _fgTeil[d.Id] = i - 1; } break; case "sek": t.Sek = MtZahl(wert.Replace("s", ""), "Dauer"); break; default: t.Blende = MtZahl(wert.Replace("s", ""), "Übergang"); break; }
    });
    public void FgEinstellung(ProgramDocument d, string feld, string wert) => FgAendern(d, "Figur geändert", p =>
    {
        switch (feld)
        {
            case "name": p.Name = HbText(wert, 60); break; case "herkunft": p.Herkunft = HbText(wert, 500); break; case "amplatz": p.AmPlatz = wert == "1"; break;
            case "hoehe": var m = MtZahl(wert.Replace("m", ""), "Größe"); if (m is < .05 or > 50) throw new ArgumentException("Die Größe muss zwischen 0,05 und 50 m liegen."); p.Faktor = m / FgFigur(p).Hoehe; break;
            case "gelenk": if (wert.Length == 0) p.Rollen.Remove(_fgRolle); else p.Rollen[_fgRolle] = wert; FgFigur(p); break; case "beispiel": (p.Figur, p.FigurName, p.Herkunft, p.FigurQuelle, p.Faktor, p.Rollen) = ("", "Beispielfigur", "", "", 0, []); break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });

    static readonly string[] FgFigurEnd = [".glb", ".fbx", ".dae", ".gltf"], FgBewegungEnd = [".bvh", ".glb", ".fbx", ".dae"];
    /// <summary>GLB direkt, andere Formate über den vorhandenen Umwandler (eigener Prozess).</summary>
    (byte[] B, string Endung, bool Mixamo) FgLesen(string datei, string[] endungen, CancellationToken ct)
    {
        var e = Path.GetExtension(datei).ToLowerInvariant(); var b = GtBytesDatei(datei, endungen, GlbDatei.MaxBytes); ct.ThrowIfCancellationRequested(); var mix = Path.GetFileName(datei).Contains("mixamo", StringComparison.OrdinalIgnoreCase) || e != ".glb" && FigurPlan.NenntMixamo(b); if (e is ".glb" or ".bvh") return (b, e, mix); if (e == ".gltf") throw new InvalidOperationException("Speichere die Figur als GLB. Bei glTF liegen Teile in weiteren Dateien.");
        if (AssimpDll is null) throw new InvalidOperationException($"Für {e.TrimStart('.').ToUpperInvariant()} braucht Trendo den kostenlosen Umwandler assimp. Richte ihn im 3D-Studio unter „In GLB umwandeln“ ein oder speichere die Datei als GLB.");
        var o = DdZwischen(); try { var z = Path.Combine(o, "figur.glb"); var (ok, msg) = AssimpConvert.Convert(Environment.ProcessPath ?? "TrendoOS", AssimpDll, datei, z, run: AssimpRunOverride ?? (_opt.Isolated ? (_, _, _) => new Cli.Result(-1, "", "Testmodus: assimp wird nicht gestartet.") : (x, a, t) => Cli.RunStreamAsync(x, a, null, null, ct, t).GetAwaiter().GetResult())); ct.ThrowIfCancellationRequested(); if (!ok) throw new InvalidDataException(msg); return (GtBytesDatei(z, [".glb"], GlbDatei.MaxBytes), ".glb", mix); } finally { DdWeg(o); }
    }
    const string FgMixHinweis = " Trendo erkennt Mixamo an den Namen in der Datei. Wurden sie geändert, kann Trendo das nicht sehen.";
    // Lesen und Rechnen laufen im Hintergrund, erst das Übernehmen ändert das Dokument
    Func<string> FgFigurLesen(ProgramDocument d, string datei, CancellationToken ct)
    {
        var (b, e, mix) = FgLesen(datei, FgFigurEnd, ct); var name = Path.GetFileNameWithoutExtension(datei); var neu = new FigurProjekt { FigurQuelle = mix ? "mixamo" : "" }; var f = FgBauen(neu, b, ct); var tex = DdTexturen(f.D, f.D.Stoffe.Select(x => x.Bild)); ct.ThrowIfCancellationRequested(); var n = DdAblegen(b, e);
        return () => { if (neu.FigurQuelle.Length == 0) neu.FigurQuelle = f.Mixamo ? "mixamo" : FgProjekt(d) is var da && da.Figur == n && da.FigurQuelle.Length > 0 ? da.FigurQuelle : "offen"; /* dieselbe Datei noch einmal: Angabe bleibt */ FgAendern(d, "Figur eingelesen", p => (p.Figur, p.FigurName, p.Herkunft, p.FigurQuelle, p.Faktor, p.Rollen) = (n, name.Length > 80 ? name[..80] : name, f.Herkunft.Length > 500 ? f.Herkunft[..500] : f.Herkunft, neu.FigurQuelle, 0, [])); f.Offen = neu.FigurQuelle == "offen"; if (neu.FigurQuelle == "mixamo" == f.Mixamo) _fgFigur = (FgSchluessel(FgProjekt(d)), f, tex); _fgAblauf.Clear(); FgSetMode(d, 0); return (f.S.Brauchbar ? $"„{name}“ eingelesen. Deine Bewegungen gelten jetzt für diese Figur." : "Figur eingelesen. Ordne die fehlenden Gelenke von Hand zu.") + (neu.FigurQuelle == "mixamo" ? " Sie stammt von Mixamo und lässt sich nur im fertigen Spiel weitergeben." : (neu.FigurQuelle == "offen" ? " Wähl noch, woher die Figur stammt." : "") + FgMixHinweis); };
    }
    Func<string> FgBewegungLesen(ProgramDocument d, string datei, CancellationToken ct)
    {
        var (b, e, mix) = FgLesen(datei, FgBewegungEnd, ct); var l = FigurPlan.Spuren(b, "x" + e); ct.ThrowIfCancellationRequested(); mix |= FigurPlan.Einlesen(b, "x" + e, 0, ct).A.Quelle == "mixamo"; ct.ThrowIfCancellationRequested(); var n = DdAblegen(b, e); var stamm = Path.GetFileNameWithoutExtension(datei);
        return () =>
        {
            var platz = FigurPlan.MaxBewegungen - FgProjekt(d).Bewegungen.Count; if (platz < 1) throw new InvalidOperationException($"Mehr als {FigurPlan.MaxBewegungen} Bewegungen gehen nicht."); var zahl = Math.Min(Math.Min(20, platz), l.Count); var bekannt = FgProjekt(d).Bewegungen.FirstOrDefault(x => x.Datei == n)?.Herkunft is { Length: > 0 } h ? h : "offen"; // dieselbe Datei noch einmal: Angabe bleibt
            FgAendern(d, "Bewegung eingelesen", p => { for (var i = 0; i < zahl; i++) { var x = new FpBewegung { Id = FigurPlan.NeueId(p), Name = FigurPlan.FreierName(p, e == ".bvh" ? stamm : l[i]), Art = "datei", Datei = n, Spur = i, Herkunft = mix ? "mixamo" : bekannt }; p.Bewegungen.Add(x); if (i == 0) FgWaehlen(d, x.Id); } }); FgSetMode(d, 2);
            return $"{(zahl == 1 ? "1 Bewegung" : zahl + " Bewegungen")} eingelesen und auf die Figur übertragen." + (mix ? " Sie stammt von Mixamo: einzeln ausgeben geht nicht, im fertigen Spiel über „Spiele bauen“ schon." : " Wähl noch, woher sie stammt." + FgMixHinweis);
        };
    }
    /// <summary>Einlesen ohne Hintergrund (Tests). Die Oberfläche nimmt <see cref="FgEinlesen"/>.</summary>
    public void FgFigurLaden(ProgramDocument d, string datei) { if (!NurPersonSperre(FigKey, "Figur einlesen")) _progMsg[FigKey] = FgFigurLesen(d, datei, default)(); }
    public void FgBewegungLaden(ProgramDocument d, string datei) { if (!NurPersonSperre(FigKey, "Bewegung einlesen")) _progMsg[FigKey] = FgBewegungLesen(d, datei, default)(); }
    public void FgEinlesen(ProgramDocument d, string datei, bool figur) { if (!NurPersonSperre(FigKey, figur ? "Figur einlesen" : "Bewegung einlesen")) _ = DdArbeit(d, FigKey, "Die Datei wird gelesen …", async ct => { var f = await Task.Run(() => figur ? FgFigurLesen(d, datei, ct) : FgBewegungLesen(d, datei, ct), ct); ct.ThrowIfCancellationRequested(); return f(); }, true); }
    async Task FgDateiWaehlen(ProgramDocument d, bool figur)
    {
        if (NurPersonSperre(FigKey, figur ? "Figur einlesen" : "Bewegung einlesen")) return; if (await PickMediaFile(figur ? "fg-figur" : "fg-motion", figur ? "3D-Figur mit Skelett" : "Bewegung", [.. (figur ? FgFigurEnd : FgBewegungEnd).Select(x => "*" + x)]) is { } f) FgEinlesen(d, f, figur);
    }

    // ---------------- Abspielen, Bild und Ausgabe ----------------

    async Task FgSpielen(ProgramDocument d, Ablauf a, FgSicht sicht, Slider leiste, bool amPlatz)
    {
        if (_fgSpielt) { _fgSpielt = false; return; } _fgSpielt = true; var t0 = _fgZeit.GetValueOrDefault(d.Id); if (t0 >= a.Dauer - .02) t0 = 0; var uhr = System.Diagnostics.Stopwatch.StartNew();
        while (_fgSpielt && TopLevel.GetTopLevel(sicht) is not null)
        {
            var t = t0 + uhr.Elapsed.TotalSeconds; if (t > a.Dauer) { if (a.Schleife && a.Dauer > 0) { uhr.Restart(); t0 = t = 0; } else { t = a.Dauer; _fgSpielt = false; } } _fgZeit[d.Id] = t; leiste.Value = t; var p = a.Bei((float)t, out var w); sicht.Zeigen(p, amPlatz ? default : w, true); await Task.Delay(15);
        }
        _fgSpielt = false;
    }

    /// <summary>Liest jetzt, was zu sehen ist, und schreibt später im Hintergrund. Ein Bild ist nur eine Haltung, die .blend-Datei enthält alle Bewegungen und damit dieselbe Sperre wie die GLB.</summary>
    Func<string, JsonObject> FgSzene(ProgramDocument d, bool bild)
    {
        var p = FgProjekt(d); var f = FgFigur(p); if (f.Mixamo || f.Offen) f.Glb([], true); var b = FgWahl(d, p); var st = p.Bewegungen.Count == 0 ? [] : FgStuehle(p, f, b); Vector3 w = default; var po = new Pose(); if (bild && f.S.Brauchbar && p.Bewegungen.Count > 0) po = FgRechnen(p, f, b).Bei((float)_fgZeit.GetValueOrDefault(d.Id), out w); var dreh = _fgKam.GetValueOrDefault(d.Id, (.55f, .12f, 1)).Dreh;
        return o =>
        {
        var glb = Path.Combine(o, "figur.glb"); File.WriteAllBytes(glb, bild && f.S.Brauchbar ? f.Glb([new() { Name = "Haltung", Bilder = [po, po], Weg = [default, default] }], true) : f.Glb(f.S.Brauchbar ? FigurPlan.Alle(p, f.S, FgBytes) : [], p.AmPlatz));
        var s = new JsonObject { ["figur"] = glb, ["hoehe"] = f.Hoehe * f.S.Faktor, ["dreh"] = dreh }; if (st.Count > 0) { s["stuhl"] = true; s["sitz"] = st[0].Sitz; s["sitzZ"] = st[0].Ort.Z - w.Z - Bewegungen.SitzTiefe(f.S) + StuhlVor; } return s;
        };
    }
    public Task FgBildRechnen(ProgramDocument d)
    {
        _fgMode[d.Id] = 3; _fgSpielt = false; if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); var fein = _fgFein; var ziel = Path.Combine(_core.DataRoot, "cache", "foto", $"figur-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png"); Directory.CreateDirectory(Path.GetDirectoryName(ziel)!); var sz = FgSzene(d, true);
        return DdRechnen(d, FigKey, "Blender rechnet das Bild …", (_, o) => { var s = sz(o); s["w"] = fein ? 1600 : 800; s["h"] = fein ? 2000 : 1000; s["samples"] = fein ? 512 : 96; s["out"] = ziel; return (s, FgSkripte); }, () => { if (!File.Exists(ziel)) throw new InvalidDataException("Blender hat kein Bild geschrieben."); _fgFoto[d.Id] = ziel; return "Das Bild ist fertig. Speichern: Export „Bild aus Blender“."; });
    }
    string FgFotoExport(ProgramDocument d, string f) => _fgFoto.TryGetValue(d.Id, out var q) && File.Exists(q) ? RzAtomic(f, t => File.Copy(q, t, true)) : throw new InvalidOperationException("Rechne zuerst unter „Bild“ ein Bild.");
    async Task<string> FgBlendExport(ProgramDocument d, string f) { if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); var s = FgSzene(d, false); return await DdBlendExport(d, FigKey, "figur.blend", FgSkripte, f, (_, o) => s(o)); }
    ProgramExport FgExport(string id, string label, string ext) => new(id, label, ext, (d, z) => { var b = FgAusgabe(FgProjekt(d), id); return RzAtomic(z, t => File.WriteAllBytes(t, b)); }) { WriteAsync = async (d, z) => { var p = FgProjekt(d); FgFigur(p); var b = await Task.Run(() => FgAusgabe(p, id)); return RzAtomic(z, t => File.WriteAllBytes(t, b)); } };
    byte[] FgAusgabe(FigurProjekt p, string ziel) { var f = FgBauen(p, p.Figur.Length == 0 ? FigurPlan.Beispiel : FgBytes(p.Figur)); var l = f.S.Brauchbar ? FigurPlan.Alle(p, f.S, FgBytes) : []; return ziel == "glb" ? f.Glb(l, p.AmPlatz) : f.Paket(ziel, FigurPlan.Dateiname(p), l, p.AmPlatz, p.Herkunft); }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction FgKi => new(new AssistAction("bewegung.anlegen", "Eine Bewegung hinzufügen: art und Wert", ["bewegung", "gehen", "laufen", "rennen", "sitzen", "stehen", "springen", "sprung", "animation", "anlegen"],
        [new AssistParam("art", "Bewegung", AssistKind.Choice, [.. Bewegungen.Arten.Select(a => a.Id)]), new AssistParam("wert", "Tempo in m/s, Sitzhöhe oder Sprunghöhe in m, ohne Angabe der übliche Wert", Required: false)]),
        (d, a) =>
        {
            var w = a.GetValueOrDefault("wert")?.Trim(); var n = ""; FgAendern(d, "Bewegung hinzugefügt (KI)", p => { var b = FigurPlan.Anfuegen(p, (a.GetValueOrDefault("art") ?? "").Trim().ToLowerInvariant(), string.IsNullOrEmpty(w) ? null : MtZahl(w.Replace("m/s", "").Replace("m", ""), "Wert")); n = Bewegungen.Art(b.Art).Name; _fgSel[d.Id] = b.Id; }); _progMsg[FigKey] = $"KI: „{n}“ hinzugefügt.";
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Bewegung dazu. Vorhandene Bewegungen bleiben. Ein Rückgängig-Schritt nimmt sie zurück." };
    /// <summary>Die KI darf genau hinten anfügen, sonst nichts.</summary>
    public static string? FgKiCheck(JsonObject vorher, JsonObject nachher) { var a = FigurPlan.Lesen(vorher); var b = FigurPlan.Lesen(nachher); b.Bewegungen = [.. b.Bewegungen.Take(a.Bewegungen.Count)]; return FigurPlan.Json(a).ToJsonString() == FigurPlan.Json(b).ToJsonString() ? null : "Die KI darf nur eine Bewegung hinzufügen. Alles andere änderst du selbst."; }
    /// <summary>Die KI sieht Arten, Werte und Reihenfolge. Namen und Kennungen können aus fremden Dateien stammen und bleiben weg; an ihrer Stelle stehen eingebaute Namen und Nummern.</summary>
    public static JsonObject FgKiView(JsonObject d)
    {
        FigurProjekt p; try { p = FigurPlan.Lesen(d); } catch (InvalidDataException) { return []; }
        return new() { ["bewegungen"] = new JsonArray([.. p.Bewegungen.Select((b, i) => (JsonNode)new JsonObject { ["nr"] = i + 1, ["art"] = b.Art, ["name"] = b.Art switch { "datei" => "Eingelesene Bewegung", "schluessel" => "Eigene Bewegung", _ => Bewegungen.Art(b.Art).Name }, ["wert"] = b.Wert, ["schleife"] = b.Schleife, ["herkunft"] = b.Herkunft })]), ["ablauf"] = new JsonArray([.. p.Ablauf.Select(t => (JsonNode)new JsonObject { ["bewegung"] = p.Bewegungen.FindIndex(b => b.Id == t.Bewegung) + 1, ["sek"] = t.Sek, ["blende"] = t.Blende })]), ["amPlatz"] = p.AmPlatz };
    }

    ProgramSpec FgSpec() => new(FigKey, FigStudio, "Figuren & Animation")
    {
        Sentence = "Figuren mit Skelett laden, in Haltung bringen, gehen, laufen, sitzen und springen lassen und für Spiele ausgeben.", Folder = "Figuren", FillHeight = true,
        Templates = [new("leer", "Beispielfigur", "Ohne Bewegung, eigene Figur später laden", () => FigurPlan.Json(FigurPlan.Vorlage("leer"))), .. FigurPlan.Vorlagen.Select(v => new ProgramTemplate(v.Id, v.Name, v.Satz, () => FigurPlan.Json(FigurPlan.Vorlage(v.Id))))],
        GroupLevels = new() { ["Bewegung"] = 0, ["Haltung"] = 0, ["Einlesen"] = 0, ["Ansicht"] = 0 },
        Ribbon =
        [
            ("Bewegung", [
                new ProgramCmd("fg-neu", "Bewegung hinzufügen", d => FgNeu(d), Primary: true, Tip: "Fügt die gewählte Bewegung an") { NoKi = true },
                new ProgramCmd("fg-teil", "An den Ablauf hängen", FgTeilNeu, Tip: "Gewählte Bewegung als nächster Teil", Level: 1) { NoKi = true },
                new ProgramCmd("fg-um", "In Schlüsselbilder umwandeln", FgUmwandeln, Tip: "Eigene Kopie zum Bearbeiten", Level: 1) { NoKi = true },
                new ProgramCmd("fg-weg", "Bewegung löschen", FgWeg, Level: 1) { NoKi = true }]),
            ("Haltung", [
                new ProgramCmd("fg-eigene", "Eigene Haltung beginnen", FgHaltungNeu) { NoKi = true },
                new ProgramCmd("fg-gleich", "Ins Gleichgewicht bringen", FgGleichgewicht, Tip: "Schwerpunkt über die Füße, Füße bleiben stehen", Level: 1) { NoKi = true },
                new ProgramCmd("fg-key", "Schlüsselbild setzen", d => FgHaltung(d, p => p, "Schlüsselbild gesetzt"), Level: 1) { NoKi = true },
                new ProgramCmd("fg-key-weg", "Schlüsselbild löschen", d => FgBildTun(d, "weg"), Level: 1) { NoKi = true }]),
            ("Einlesen", [
                new ProgramCmd("fg-figur", "Figur einlesen …", d => _ = FgDateiWaehlen(d, true), Tip: "GLB, sonst FBX oder DAE über assimp") { NurPerson = true },
                new ProgramCmd("fg-motion", "Bewegung einlesen …", d => _ = FgDateiWaehlen(d, false), Tip: "BVH oder GLB, sonst FBX oder DAE über assimp") { NurPerson = true }]),
            ("Bild", [
                new ProgramCmd("fg-rechnen", "Bild rechnen", d => _ = FgBildRechnen(d), Tip: "Bild mit Blender (F5)") { NoKi = true },
                new ProgramCmd("fg-stopp", "Berechnung abbrechen", _ => DdAbbrechen(FigKey), Level: 1) { NoKi = true }]),
            ("Ansicht", [.. FgModes.Select((n, i) => new ProgramCmd("fg-v-" + i, n, d => FgSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => { var p = FgProjekt(d); return p.Bewegungen.Count == 0 ? "fg-neu" : FgModeOf(d) switch { 0 => "fg-v-2", 1 => FgWahl(d, p) is { Art: not "schluessel" } ? "fg-eigene" : "fg-v-2", 2 => "fg-v-3", _ => "fg-rechnen" }; },
        PrimaryExport = "glb", SimpleExports = 2, SimplePrefer = ["fg-neu", "fg-eigene", "fg-figur", "fg-motion"],
        Exports = SkEigeneNamen([FgExport("glb", "GLB mit Bewegungen", ".glb"), FgExport("unreal", "Für Unreal", ".zip"), FgExport("godot", "Für Godot 4", ".zip"), new("blend", "Für Blender (.blend)", ".blend", (d, f) => Task.Run(() => FgBlendExport(d, f)).GetAwaiter().GetResult()) { WriteAsync = FgBlendExport }, new("bild", "Bild aus Blender (PNG)", ".png", FgFotoExport)], (_, _) => null),
        KiActions = [FgKi], KiCheck = KiOderClaude(FgKiCheck, FgClaudeCheck), KiView = FgKiView, KiNurSicht = true, KiDarfSichern = true, KiLocked = ["figur", "figurName", "figurQuelle"],
        KiHint = "Mit „bewegung.anlegen“ fügst du GENAU EINE Bewegung hinzu. art ist eine von: " + string.Join(", ", Bewegungen.Arten.Select(a => string.Create(CultureInfo.InvariantCulture, $"{a.Id} ({a.Wert} {a.Von:0.##} bis {a.Bis:0.##} {a.Einheit})"))) + ". wert ist optional, nur die Zahl. Das ist der einzige Schritt: kein „dokument.setzen“ davor oder danach, alle übrigen Werte setzt Trendo selbst. Vorhandenes änderst du nicht.",
        Menus = d => [new("Bild", [new("fg-key-f5", "Bild rechnen", () => ProgramRun(FigKey, () => _ = FgBildRechnen(d)), "F5")])],
        FirstStep = new("Figur gehen lassen", "Beginne mit einer gehenden Figur. Tempo und Haltung änderst du danach, deine eigene Figur lädst du über „Einlesen“.", d => FgNeu(d, "gehen"), d => FgProjekt(d).Bewegungen.Count == 0) { Befehl = "fg-neu" }, FirstStepStreifen = true,
        Workspace = FgWorkspace, DataCheck = d => FgProjekt(d), Properties = FgProperties,
        Status = d => { var p = FgProjekt(d); try { var f = FgFigur(p); return string.Create(CultureInfo.GetCultureInfo("de-DE"), $"{(p.FigurName.Length > 0 ? p.FigurName : "Figur")} · {f.Hoehe * f.S.Faktor:0.00} m · {f.G.Length} Gelenke · {(p.Bewegungen.Count == 1 ? "1 Bewegung" : p.Bewegungen.Count + " Bewegungen")}"); } catch (Exception e) when (e is IOException or InvalidDataException) { return e.Message; } },
        Help = "Trendo erkennt die Gelenke an ihren Namen und rechnet jede Bewegung für die Maße deiner Figur. Füße stehen dabei fest auf dem Boden. Beim Ziehen eines Griffs folgen Arm oder Bein, Gelenke bleiben in ihren Grenzen. " + FigurKern.GrenzQuelle + ". " + FigurKern.MassenQuelle + ". Die eingebaute Ansicht ist eine schnelle Vorschau. Mixamo-Figuren und Mixamo-Bewegungen gibst du nur im fertigen Spiel über „Spiele bauen“ weiter, hier ist ihre einzelne Ausgabe gesperrt. Bei eingelesenen Bewegungen fragt Trendo, woher sie stammen.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control FgWorkspace(ProgramDocument d)
    {
        var p = FgProjekt(d); var m = FgModeOf(d); Control inhalt; try { var f = FgFigur(p); inhalt = m switch { 1 => FgHaltungView(d, p, f), 2 => FgBewegungView(d, p, f), 3 => FgBildView(d, p, f), _ => FgFigurView(d, p, f) }; } catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException) { inhalt = new StackPanel { Name = "fg-fehler", Spacing = Raster.A8, Children = { P(e.Message, K4Warn), new WrapPanel { Children = { GeldKnopf("fg-b-beispiel", "Beispielfigur verwenden", () => ProgramRun(FigKey, () => FgEinstellung(d, "beispiel", ""))) } } } }; }
        var grid = WorkSurface.Mark(GtRahmen("fg-work", FigKey, "fg", GtAnsichten(FigKey, "fg", FgModes, m, i => FgSetMode(d, i)), inhalt), "Drehbare Figur mit Griffen, Zeitleiste mit Winkelkurven, Bewegungsliste mit Messung und Blender-Bild (wie Cascadeur)"); BueroFileDrop(grid, FigKey, BueroExt([.. FgFigurEnd, ".bvh"]), "eine Figur oder eine BVH-Bewegung", (doc, f) => FgEinlesen(doc, f[0], !f[0].EndsWith(".bvh", StringComparison.OrdinalIgnoreCase))); DdStreifen(grid, FigKey, "fg", m == 3); return grid;
    }
    Control FgF(string n, string l, string w, Action<string> c, double b = 100) => GeldBeschriftet(l, GeldFeld(FigKey, n, w, l, c, b));
    Control FgHaken(string n, string l, bool an, Action<bool> s) { var c = new CheckBox { Name = n, Content = l, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, l); c.IsCheckedChanged += (_, _) => ProgramRun(FigKey, () => s(c.IsChecked == true)); return c; }
    static string FgT(double t) => t.ToString("0.00", CultureInfo.GetCultureInfo("de-DE")) + " s";

    Control FgFigurView(ProgramDocument d, FigurProjekt p, FigurDatei f)
    {
        var l = new StackPanel { Name = "fg-figurteil", Spacing = 4 }; l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-b-figur", "Figur einlesen …", () => _ = FgDateiWaehlen(d, true), "GLB, FBX oder DAE"), p.Figur.Length > 0 ? GeldKnopf("fg-b-beispiel", "Beispielfigur verwenden", () => ProgramRun(FigKey, () => FgEinstellung(d, "beispiel", ""))) : new Control() } });
        if (p.Figur.Length > 0) l.Children.Add(HbWahl("fg-figurquelle", "Woher stammt diese Figur?", [.. FgQuellen.Select(x => x.Name)], Math.Max(0, Array.FindIndex(FgQuellen, x => x.Id == (f.Mixamo ? "mixamo" : p.FigurQuelle))), i => ProgramRun(FigKey, () => FgFigurHerkunft(d, FgQuellen[i].Id)), 260));
        l.Children.Add(H("Prüfung", Schrift.Zwischentitel)); foreach (var q in f.Pruefen()) l.Children.Add(GtZeile("fg-p-" + q.Was, q.Was + ": " + q.Text, q.Gut)); l.Children.Add(FgF("fg-hoehe", "Größe in m", MtText(Math.Round(f.Hoehe * f.S.Faktor, 3)), v => FgEinstellung(d, "hoehe", v), 110));
        l.Children.Add(H("Gelenke zuordnen", Schrift.Zwischentitel)); var ro = Enum.GetValues<Rolle>(); var r = Enum.Parse<Rolle>(_fgRolle); string[] namen = ["Automatisch", .. f.S.Namen.Distinct()]; l.Children.Add(HbWahl("fg-rolle", "Körperteil", [.. ro.Select(x => FigurKern.Info(x).Name)], (int)r, i => { _fgRolle = ro[i].ToString(); Show(FigKey); }, 220)); l.Children.Add(HbWahl("fg-knochen", "Gelenk in der Datei", namen, Math.Max(0, Array.IndexOf(namen, p.Rollen.GetValueOrDefault(_fgRolle) ?? "Automatisch")), i => ProgramRun(FigKey, () => FgEinstellung(d, "gelenk", i == 0 ? "" : namen[i])), 220));
        l.Children.Add(P(f.S.Von[(int)r] is { Length: > 0 } v ? "Erkannt: " + string.Join(", ", v.Select(i => f.S.Namen[i])) : "Nicht erkannt.", Muted)); var re = new StackPanel { Spacing = Raster.A8 }; re.Children.Add(FgHaken("fg-skelett", "Skelett zeigen", _fgSkelett, x => _fgSkelett = x)); re.Children.Add(FgRahmen(FgAnsicht(d, f, null, default, [], null))); re.Children.Add(P("Ziehen dreht die Ansicht. Schnelle Vorschau, kein fotoreales Bild.", Muted)); return GtZweiSpalten("fg", l, re, 400);
    }

    Control FgListe(ProgramDocument d, FigurProjekt p, bool ablauf)
    {
        var sp = new StackPanel { Name = "fg-liste", Spacing = 2 }; var sel = FgWahl(d, p); sp.Children.Add(H($"Bewegungen ({p.Bewegungen.Count})", Schrift.Zwischentitel)); for (var i = 0; i < p.Bewegungen.Count; i++)
        {
            var b = p.Bewegungen[i]; var id = b.Id; var u = b.Art == "schluessel" ? b.Bilder.Count == 1 ? "1 Schlüsselbild" : b.Bilder.Count + " Schlüsselbilder" : b.Art == "datei" ? "Eingelesen" : $"{Bewegungen.Art(b.Art).Wert} {MtText(b.Wert)} {Bewegungen.Art(b.Art).Einheit}"; sp.Children.Add(GtListenZeile("fg-item-" + i, b.Name, u, b.Id == sel?.Id, false, $"{b.Name}, {u}", () => { FgWaehlen(d, id); Show(FigKey); }).Also(x => x.ContextMenu = BueroMenu(FigKey, "fg-item-menu-" + i, () => FgWaehlen(d, id), ("fg-m-teil", "An den Ablauf hängen", () => FgTeilNeu(d), true), ("fg-m-um", "In Schlüsselbilder umwandeln", () => FgUmwandeln(d), b.Art != "schluessel"), ("fg-m-weg", "Löschen", () => FgWeg(d), true))));
        }
        if (ablauf && p.Ablauf.Count > 0) sp.Children.Add(GtListenZeile("fg-item-ablauf", "Ganzer Ablauf", $"{p.Ablauf.Count} {(p.Ablauf.Count == 1 ? "Teil" : "Teile")} · {FgT(p.Ablauf.Sum(t => t.Sek))}", sel is null, false, "Ganzer Ablauf", () => { FgWaehlen(d, FgGesamt); Show(FigKey); })); return sp;
    }

    Control FgBewegungView(ProgramDocument d, FigurProjekt p, FigurDatei f)
    {
        var l = new StackPanel { Spacing = 4 }; l.Children.Add(HbWahl("fg-art", "Neue Bewegung", [.. Bewegungen.Arten.Select(a => a.Name)], Bewegungen.Arten.ToList().FindIndex(a => a.Id == _fgNeu), i => _fgNeu = Bewegungen.Arten[i].Id, 200)); l.Children.Add(new WrapPanel { Margin = new Thickness(0, 0, 0, Raster.A8), Children = { GeldKnopf("fg-add", "Hinzufügen", () => ProgramRun(FigKey, () => FgNeu(d))), GeldKnopf("fg-b-motion", "Einlesen …", () => _ = FgDateiWaehlen(d, false), "BVH, GLB, FBX oder DAE") } });
        l.Children.Add(FgListe(d, p, true)); if (p.Bewegungen.Count == 0) return GtZweiSpalten("fg", l, FgRahmen(FgAnsicht(d, f, null, default, [], null)), 400); var b = FgWahl(d, p); var a = FgRechnen(p, f, b); var m = Bewegungen.Messen(f.S, a);
        if (b is not null)
        {
            l.Children.Add(H(b.Name, Schrift.Zwischentitel).Also(x => x.Margin = new Thickness(0, Raster.A12, 0, 0))); l.Children.Add(FgF("fg-f-name", "Name", b.Name, v => FgFeld(d, "name", v), 200)); if (Bewegungen.Arten.FirstOrDefault(x => x.Id == b.Art) is { } art) l.Children.Add(MtRegler(FigKey, "fg-f-wert", art.Wert, b.Wert, art.Von, art.Bis, v => FgFeld(d, "wert", v.ToString(CultureInfo.InvariantCulture)), v => $"{v.ToString("0.00", CultureInfo.GetCultureInfo("de-DE"))} {art.Einheit}")); else l.Children.Add(FgHaken("fg-f-schleife", "Als Schleife abspielen", b.Schleife, v => FgFeld(d, "schleife", v ? "1" : "0")));
            if (b.Art == "datei" || b.Herkunft.Length > 0) l.Children.Add(HbWahl("fg-quelle", "Woher stammt diese Bewegung?", [.. FgQuellen.Select(x => x.Name)], Math.Max(0, Array.FindIndex(FgQuellen, x => x.Id == (a.Quelle == "mixamo" ? "mixamo" : b.Herkunft))), i => ProgramRun(FigKey, () => FgHerkunft(d, FgQuellen[i].Id)), 260));
            l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-b-teil", "An den Ablauf hängen", () => ProgramRun(FigKey, () => FgTeilNeu(d))) } });
        }
        else
        {
            l.Children.Add(H("Teile", Schrift.Zwischentitel).Also(x => x.Margin = new Thickness(0, Raster.A12, 0, 0))); var s = Math.Clamp(_fgTeil.GetValueOrDefault(d.Id), 0, p.Ablauf.Count - 1); var t = p.Ablauf[s]; l.Children.Add(HbWahl("fg-teile", "Teil", [.. p.Ablauf.Select((x, i) => $"{i + 1}. {p.Bewegungen.First(y => y.Id == x.Bewegung).Name}, {FgT(x.Sek)}")], s, i => { _fgTeil[d.Id] = i; Show(FigKey); }, 260));
            l.Children.Add(new WrapPanel { Children = { FgF("fg-t-sek", "Dauer in s", MtText(t.Sek), v => FgTeilTun(d, "sek", v), 90), FgF("fg-t-blende", "Übergang in s", MtText(t.Blende), v => FgTeilTun(d, "blende", v), 90) } }); l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-t-hoch", "Früher", () => ProgramRun(FigKey, () => FgTeilTun(d, "hoch"))), GeldKnopf("fg-t-weg", "Entfernen", () => ProgramRun(FigKey, () => FgTeilTun(d, "weg"))) } });
        }
        string Cm(float v) => (v * 100).ToString("0.0", CultureInfo.GetCultureInfo("de-DE")) + " cm"; l.Children.Add(H("Messung", Schrift.Zwischentitel).Also(x => x.Margin = new Thickness(0, Raster.A12, 0, 0))); l.Children.Add(GtZeile("fg-mess-fuss", m.FuesseFest ? "Füße stehen fest." : $"Ein Fuß rutscht {Cm(m.Gleiten)}.", m.FuesseFest ? true : m.Gleiten < .05f ? null : false)); if (a.Schleife) l.Children.Add(GtZeile("fg-mess-schleife", m.SchleifeGlatt ? "Schleife läuft ohne Sprung." : $"Schleife springt um {Cm(m.Schleifensprung)}.", m.SchleifeGlatt)); l.Children.Add(GtZeile("fg-mess-gelenk", m.UeberGrenze == 0 ? "Alle Gelenke im möglichen Bereich." : $"{m.Schlimmstes} ist überdreht.", m.UeberGrenze == 0)); if (a.Weg.Count > 1 && (a.Weg[^1] - a.Weg[0]).Length() > .05f) l.Children.Add(GtZeile("fg-mess-weg", $"Weg {MtText(Math.Round((a.Weg[^1] - a.Weg[0]).Length(), 2))} m in {FgT(a.Dauer)}.", null));
        var z = Math.Min(_fgZeit.GetValueOrDefault(d.Id), a.Dauer); var po = a.Bei((float)z, out var w); var sicht = FgAnsicht(d, f, po, p.AmPlatz ? default : w, FgStuehle(p, f, b), null); var zt = new TextBlock { Name = "fg-zeit", Text = $"{FgT(z)} von {FgT(a.Dauer)}", Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center }; var sl = new Slider { Name = "fg-leiste", Minimum = 0, Maximum = Math.Max(.01, a.Dauer), Value = z, Width = 330, SmallChange = 1 / 30.0, LargeChange = .25, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(sl, "Zeit");
        sl.PropertyChanged += (_, e) => { if (e.Property != Slider.ValueProperty) return; zt.Text = $"{FgT(sl.Value)} von {FgT(a.Dauer)}"; if (_fgSpielt) return; _fgZeit[d.Id] = sl.Value; var q = a.Bei((float)sl.Value, out var v); sicht.Zeigen(q, p.AmPlatz ? default : v, true); };
        return GtZweiSpalten("fg", l, new StackPanel { Spacing = Raster.A8, Children = { new WrapPanel { Children = { FgHaken("fg-skelett", "Skelett zeigen", _fgSkelett, x => _fgSkelett = x), FgHaken("fg-platz", "Am Platz, ohne Vorwärtsweg", p.AmPlatz, x => FgEinstellung(d, "amplatz", x ? "1" : "0")) } }, FgRahmen(sicht, 560), new WrapPanel { Children = { GeldKnopf("fg-play", "Abspielen oder anhalten", () => _ = FgSpielen(d, a, sicht, sl, p.AmPlatz)), sl, zt } } } }, 400);
    }

    Control FgHaltungView(ProgramDocument d, FigurProjekt p, FigurDatei f)
    {
        var l = new StackPanel { Spacing = 4 }; l.Children.Add(FgListe(d, p, false)); l.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8), Children = { GeldKnopf("fg-b-eigene", "Eigene Haltung beginnen", () => ProgramRun(FigKey, () => FgHaltungNeu(d))) } }); var b = FgWahl(d, p) ?? p.Bewegungen.FirstOrDefault();
        if (b is null) { l.Children.Add(P("Beginne mit einer eigenen Haltung oder wandle eine fertige Bewegung um.", Muted)); return GtZweiSpalten("fg", l, FgRahmen(FgAnsicht(d, f, null, default, [], null)), 400); } if (FgWahl(d, p) is null) _fgSel[d.Id] = b.Id; var a = FgRechnen(p, f, b);
        if (b.Art != "schluessel") { l.Children.Add(P("Diese Bewegung rechnet Trendo. Zum Bearbeiten machst du daraus Schlüsselbilder, das Original bleibt.", Muted)); l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-b-um", "In Schlüsselbilder umwandeln", () => ProgramRun(FigKey, () => FgUmwandeln(d))) } }); return GtZweiSpalten("fg", l, FgRahmen(FgAnsicht(d, f, a.Bei((float)Math.Min(_fgZeit.GetValueOrDefault(d.Id), a.Dauer), out _), default, FgStuehle(p, f, b), null)), 400); }
        var t = _fgZeit.GetValueOrDefault(d.Id); var po = FgPoseBei(b, t); var gi = Math.Clamp(_fgGelenk.GetValueOrDefault(d.Id, (int)Rolle.OberarmR), 0, FigurKern.Rollen - 1); var r = (Rolle)gi; var g = FigurKern.Info(r); var e = FigurKern.InGrad(r, po.Q[gi]); l.Children.Add(HbWahl("fg-gelenk", "Gelenk", [.. FigurKern.Gelenke.Select(x => x.Name)], gi, i => { _fgGelenk[d.Id] = i; Show(FigKey); }, 220));
        void R(string n, string la, float v, (float Von, float Bis) gr, Func<Vector3, float, Vector3> s, string cfg) { if (gr.Bis - gr.Von < 1) return; l.Children.Add(MtRegler(FigKey, n, la, Math.Clamp(v, gr.Von, gr.Bis), gr.Von, gr.Bis, x => FgHaltung(d, q => { q = q.Kopie(); q.Q[gi] = FigurKern.AusGrad(r, s(FigurKern.InGrad(r, q.Q[gi]), (float)x)); return q; }), x => $"{x:0}° {cfg}")); }
        R("fg-g-b", g.Beugen, e.X, g.B, (q, x) => q with { X = x }, "(blau)"); R("fg-g-n", g.Neigen, e.Y, g.N, (q, x) => q with { Y = x }, "(grün)"); R("fg-g-d", g.Drehen, e.Z, g.D, (q, x) => q with { Z = x }, "(gold)"); if (r is Rolle.HandL or Rolle.HandR) l.Children.Add(MtRegler(FigKey, "fg-g-faust", "Finger schließen", r == Rolle.HandL ? po.FaustL : po.FaustR, 0, 1, x => FgHaltung(d, q => { q = q.Kopie(); if (r == Rolle.HandL) q.FaustL = (float)x; else q.FaustR = (float)x; return q; })));
        var st = f.S.Stellen(po); var gl = f.S.Gleichgewicht(st); l.Children.Add(GtZeile("fg-gleichgewicht", b.Sitz > 0 ? "Mit Stuhl: Gleichgewicht nicht geprüft." : gl is null ? "Kein Fuß steht am Boden." : gl >= 0 ? "Im Gleichgewicht." : "Die Figur würde umfallen.", b.Sitz > 0 || gl is null ? null : gl >= 0)); l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-b-gleich", "Ins Gleichgewicht bringen", () => ProgramRun(FigKey, () => FgGleichgewicht(d))) } });
        var re = new StackPanel { Spacing = Raster.A8 }; re.Children.Add(FgRahmen(FgAnsicht(d, f, po, default, FgStuehle(p, f, b), q => FgHaltung(d, _ => q)), 440)); re.Children.Add(FgZeitleiste(d, b, r, t)); var k = FgBildBei(b, t); var ze = new WrapPanel(); ze.Children.Add(FgF("fg-z", "Zeit in s", MtText(Math.Round(t, 3)), v => FgZeitSetzen(d, Math.Min(600, MtZahl(v.Replace("s", ""), "Zeit"))), 90));
        if (k is not null) { ze.Children.Add(FgF("fg-k-t", "Bild verschieben auf s", MtText(k.T), v => FgBildTun(d, "zeit", v), 130)); ze.Children.Add(HbWahl("fg-k-kurve", "Kurve bis zum nächsten Bild", [.. Bewegungen.Kurven.Select(c => c.Name)], Bewegungen.Kurven.ToList().FindIndex(c => c.Id == k.Kurve), i => ProgramRun(FigKey, () => FgBildTun(d, "kurve", Bewegungen.Kurven[i].Id)), 190)); } else ze.Children.Add(P("Hier ist kein Schlüsselbild. Ziehen legt eines an.", Muted)); re.Children.Add(ze); return GtZweiSpalten("fg", l, re, 400);
    }

    /// <summary>Zeitleiste mit Schlüsselbildern und den drei Winkelkurven des gewählten Gelenks. Klick oder Pfeiltasten wählen die Zeit.</summary>
    Control FgZeitleiste(ProgramDocument d, FpBewegung b, Rolle r, double t)
    {
        const double W = 660, H0 = 112, L = 14; var ende = Math.Max(2, Math.Ceiling(Math.Max(b.Bilder[^1].T, t) + 1)); double X(double z) => L + z / ende * (W - 2 * L); var cv = new Canvas { Name = "fg-zeitleiste", Width = W, Height = H0, Background = FgFlaeche, Focusable = true, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(cv, $"Zeitleiste, {FgT(t)}, {b.Bilder.Count} Schlüsselbilder, Pfeiltasten ändern die Zeit");
        var sch = ende > 120 ? 30 : ende > 40 ? 10 : ende > 12 ? 5 : 1; for (var s = 0; s <= ende; s += sch) { cv.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = new(X(s), 20), EndPoint = new(X(s), H0), Stroke = GeldLinie, StrokeThickness = 1 }); var q = new TextBlock { Text = s + " s", FontSize = Schrift.Hilfe, Foreground = Muted }; Canvas.SetLeft(q, Math.Min(W - 34, X(s) + 2)); Canvas.SetTop(q, 2); cv.Children.Add(q); }
        var ks = b.Bilder.Select(k => new Bewegungen.Schluessel((float)k.T, k.Haltung(), k.Kurve)).ToList(); var pr = Enumerable.Range(0, 161).Select(i => (T: ende * i / 160, E: FigurKern.InGrad(r, Bewegungen.Zwischen(ks, (float)(ende * i / 160)).Q[(int)r]))).ToList(); var max = Math.Max(20, pr.Max(x => Math.Max(Math.Abs(x.E.X), Math.Max(Math.Abs(x.E.Y), Math.Abs(x.E.Z))))); double Y(double v) => 62 - v / max * 38;
        cv.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = new(L, 62), EndPoint = new(W - L, 62), Stroke = GeldLinie, StrokeThickness = 1 }); foreach (var (br, fu) in new (IBrush, Func<Vector3, float>)[] { (Accent, e => e.Z), (FgGruen, e => e.Y), (FgBlau, e => e.X) }) cv.Children.Add(new Avalonia.Controls.Shapes.Polyline { Points = [.. pr.Select(x => new Point(X(x.T), Y(fu(x.E))))], Stroke = br, StrokeThickness = 2 });
        foreach (var k in b.Bilder) { var an = Math.Abs(k.T - t) < .017; var q = new Border { Width = 11, Height = 11, Background = an ? Accent : Text, BorderBrush = HbDunkel, BorderThickness = new Thickness(1), RenderTransform = new RotateTransform(45) }; Canvas.SetLeft(q, X(k.T) - 5.5); Canvas.SetTop(q, H0 - 15); cv.Children.Add(q); } cv.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = new(X(t), 18), EndPoint = new(X(t), H0), Stroke = Accent, StrokeThickness = 2 });
        void Zu(double z) { z = Math.Clamp(Math.Round(z * 30) / 30, 0, 600); FgZeitSetzen(d, b.Bilder.FirstOrDefault(k => Math.Abs(k.T - z) < ende / 160)?.T ?? Math.Round(z, 3)); Show(FigKey); } cv.PointerPressed += (_, e) => { Zu((e.GetPosition(cv).X - L) / (W - 2 * L) * ende); e.Handled = true; };
        cv.KeyDown += (_, e) => { double? z = e.Key switch { Key.Left => b.Bilder.LastOrDefault(k => k.T < t - .02)?.T ?? 0, Key.Right => b.Bilder.FirstOrDefault(k => k.T > t + .02)?.T ?? t + .5, Key.Home => 0, _ => null }; if (z is null) return; FgZeitSetzen(d, z.Value); Show(FigKey); this.Find<Canvas>("fg-zeitleiste")?.Focus(); e.Handled = true; }; return new Viewbox { Child = cv, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
    }

    Control FgBildView(ProgramDocument d, FigurProjekt p, FigurDatei f)
    {
        var l = new StackPanel { Name = "fg-real", Spacing = Raster.A8 }; l.Children.Add(HbWahl("fg-fein", "Qualität", ["Vorschau (Sekunden)", "Fertig, 1600 × 2000"], _fgFein ? 1 : 0, i => _fgFein = i == 1, 200)); if (!DdBlenderDa) l.Children.Add(P(DdOhneBlender, K4Warn)); else if (DdFortschritt(FigKey, "fg") is { } x) l.Children.Add(x); else l.Children.Add(new WrapPanel { Children = { GeldKnopf("fg-b-rechnen", "Bild rechnen", () => ProgramRun(FigKey, () => _ = FgBildRechnen(d)), "F5") } });
        l.Children.Add(P("Blender rechnet die gewählte Haltung im Fotostudio, mit dem Blickwinkel der Ansicht.", Muted)); var r = new StackPanel { Spacing = Raster.A8 }; if (_fgFoto.GetValueOrDefault(d.Id) is { } q && BibBitmap(q) is { } b) { var im = new Image { Name = "fg-foto-bild", Source = b, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 640, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(im, "Bild der Figur"); r.Children.Add(im); } else r.Children.Add(P("Noch kein Bild gerechnet.", Muted)); return GtZweiSpalten("fg", l, r, 340);
    }

    Control FgProperties(ProgramDocument d)
    {
        var p = FgProjekt(d); var sp = new StackPanel { Spacing = 6 }; sp.Children.Add(H("Figur", Schrift.Zwischentitel)); sp.Children.Add(FgF("fg-e-name", "Name", p.Name, v => FgEinstellung(d, "name", v), 220)); sp.Children.Add(GeldBeschriftet("Herkunft und Lizenz", GeldFeld(FigKey, "fg-e-herkunft", p.Herkunft, "Herkunft und Lizenz", v => FgEinstellung(d, "herkunft", v), 220, multi: true))); sp.Children.Add(P("Steht in jedem Paket für Unreal und Godot.", Muted)); return sp;
    }
}
