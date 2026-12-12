using System.Globalization;
using System.IO.Compression;
using System.Numerics;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Arch;
using Trendo.Core.Bibliothek;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;
using Zeichner = Trendo.Core.DreiD.Raster;

namespace Trendo.App;

/// <summary>T-0824b (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Architektur-Rundgang“ (STUDIO-ARCHTOUR-01). Vier Ansichten: Rundgang, Licht &amp; Räume, Kamera, Bild &amp; Video.
/// Kern: <see cref="Rundgang"/>, <see cref="RgHaus"/>, <see cref="RundgangAusgabe"/>, <see cref="Sonnenstand"/>. Vorbilder nur nach Arbeitsweise: Twinmotion, Enscape, Sweet Home 3D.
/// Abgrenzung: „Wohnung planen“ zeichnet den Grundriss, dieses Studio begeht eine Kopie davon.</summary>
public partial class MainWindow
{
    public const string RgKey = "rundgang-programm", RgStudio = "STUDIO-ARCHTOUR-01";
    public static readonly string[] RgModes = ["Rundgang", "Licht & Räume", "Kamera", "Bild & Video"];
    const int RgW = 960, RgH = 600, RgRate = 24;
    static readonly IBrush RgRaumFarbe = new ImmutableSolidColorBrush(Color.Parse("#24FFFFFF")), RgHier = new ImmutableSolidColorBrush(Color.Parse("#4DD9B45A"));
    sealed class RgLage { public Stand S = new(0, 0, 0); public double Blick, Neigung = -3; public HashSet<string> Offen = []; public string Punkt = ""; }
    readonly Dictionary<string, RgLage> _rgLage = [];
    readonly Dictionary<string, int> _rgMode = [], _rgTeil = [];
    readonly Dictionary<string, string> _rgFoto = [], _rgVideo = [], _rgRaum = [];
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, List<Netz3>?> _rgMoebel = new();
    (string Schluessel, RgHaus H)? _rgHaus; (RgHaus H, string Schluessel, List<Netz3> Netze, Zeichner.Schattenkarte? Schatten)? _rgSzene;
    bool _rgFein, _rgSpielt; int _rgPlanWahl;
    /// <summary>Für Tests: FFmpeg-Programm im abgeschotteten Modus.</summary>
    public string? RgFfmpegPath { get; set; }

    private void InitRundgang() => RegisterProgram(FachTabs, RgSpec(), "rundgang", "architektur", "begehen", "besichtigung", "tour", "hausrundgang", "visualisierung", "sonnenstand", "kamerafahrt", "twinmotion", "enscape", "virtuell");

    public static RgProjekt RgProjektVon(ProgramDocument d) => Rundgang.Lesen(d.Data);
    public int RgModeOf(ProgramDocument d) => _rgMode.GetValueOrDefault(d.Id);
    public void RgSetMode(ProgramDocument d, int m) { _rgMode[d.Id] = Math.Clamp(m, 0, RgModes.Length - 1); _rgSpielt = false; }
    void RgAendern(ProgramDocument d, string label, Action<RgProjekt> f) { var p = RgProjektVon(d); f(p); if (Rundgang.Problem(p) is { } g) throw new ArgumentException(g); GeldSetzen(d, label, Rundgang.Json(p)); }
    static bool RgLeer(RgProjekt p) => p.Plan.Count == 0;

    // ---------------- Haus und Licht: Ansicht, Bilder, Video und Export nehmen denselben Aufbau ----------------

    List<Netz3>? RgMoebelNetze(string typ) => _rgMoebel.GetOrAdd(typ, t =>
    {
        try { return RundgangAusgabe.ImKatalog(t) ? DdMoebel(t) : PlanModelFile(t) is { } f && f.EndsWith(".glb", StringComparison.OrdinalIgnoreCase) ? DdNetze(new GlbDatei(GtBytesDatei(f, [".glb"], GlbDatei.MaxBytes))) : null; }
        catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException or InvalidOperationException or UnauthorizedAccessException) { return null; } // der Kern stellt dann einen einfachen Körper in den Maßen des Plans hin
    });
    /// <summary>Haus zum Dokument. Neu gebaut wird nur, wenn sich Plan, Räume oder Gardinen ändern.</summary>
    public RgHaus RgBau(RgProjekt p)
    {
        if (RgLeer(p)) throw new InvalidOperationException("Der Rundgang ist noch leer. Übernimm zuerst einen Grundriss."); var s = p.Plan.ToJsonString() + p.Gardinen + string.Join(";", p.Raeume.OrderBy(r => r.Key, StringComparer.Ordinal).Select(r => $"{r.Key}={r.Value.Boden},{r.Value.Farbe},{r.Value.Lampe}")); if (_rgHaus is { } c && c.Schluessel == s) { c.H.P = p; return c.H; } var h = new RgHaus(p, RgMoebelNetze); _rgHaus = (s, h); return h;
    }
    RgLage RgOrt(ProgramDocument d, RgHaus h)
    {
        if (_rgLage.TryGetValue(d.Id, out var l)) { if (l.S.Geschoss < h.Plaene.Count && (l.S.Treppe is not null ? h.Treppen.Any(t => t.Id == l.S.Treppe) : h.Frei(l.S.Geschoss, new(l.S.X, l.S.Y), RgHaus.Koerper * .8f))) return l; l.S = h.FreierStand(Math.Min(l.S.Geschoss, h.Plaene.Count - 1), new(l.S.X, l.S.Y)); return l; }
        l = _rgLage[d.Id] = new() { Offen = [.. h.Tueren.Select(t => t.Id)] }; if (h.P.Punkte.FirstOrDefault(q => q.Geschoss < h.Plaene.Count) is { } p) { l.S = h.FreierStand(p.Geschoss, new((float)p.X, (float)p.Y)); l.Blick = p.Blick; l.Neigung = p.Neigung; l.Punkt = p.Id; } else if (h.Raeume.OrderByDescending(r => r.Flaeche).FirstOrDefault() is { } r) RgZuRaum(l, h, r); return l;
    }
    static void RgZuRaum(RgLage l, RgHaus h, HausRaum r) { var (x, y, b) = h.BesterBlick(r); l.S = new(r.Geschoss, x, y); l.Blick = b; l.Neigung = -3; l.Punkt = ""; }
    /// <summary>Ort und Blick für Tests: Geschoss, X, Y, Blick.</summary>
    public (int Geschoss, float X, float Y, double Blick, int Offen) RgStandort(ProgramDocument d) { var l = RgOrt(d, RgBau(RgProjektVon(d))); return (l.S.Geschoss, l.S.X, l.S.Y, l.Blick, l.Offen.Count); }

    byte[] RgMalen(RgHaus h, (double Hoehe, double Richtung) so, IReadOnlySet<string> offen, Vector3 auge, double blick, double neigung, int w, int hoch)
    {
        var s = string.Create(CultureInfo.InvariantCulture, $"{so.Hoehe:0.###}|{so.Richtung:0.###}|{string.Join(",", offen.Order(StringComparer.Ordinal))}"); if (_rgSzene is not { } c || !ReferenceEquals(c.H, h) || c.Schluessel != s) { List<Netz3> n = [.. h.Netze, .. h.Tueren.SelectMany(t => RgHaus.TuerNetze(t, offen.Contains(t.Id) ? 1 : 0))]; _rgSzene = c = (h, s, n, so.Hoehe > -.5 ? Zeichner.Schatten(n, Rundgang.ZurSonne(so, h.Nord), 2048) : null); }
        return Zeichner.Zeichnen(c.Netze, RgHaus.Kamera(auge, blick, neigung), h.LichtBei(so, auge), w, hoch, c.Schatten);
    }

    // ---------------- Gehen ----------------

    sealed class RgSicht : Canvas { public Action<bool> Malen = _ => { }; public Action<FahrtBild> Film = _ => { }; }
    /// <summary>Ein Schritt in Metern relativ zum Blick. Eine berührte geschlossene Tür geht auf.</summary>
    public void RgSchritt(ProgramDocument d, double vor, double seite)
    {
        var h = RgBau(RgProjektVon(d)); var l = RgOrt(d, h); var v = RgHaus.Richtung(l.Blick); var w = v * (float)vor + new Vector2(-v.Y, v.X) * (float)seite; l.S = h.Gehen(l.S, w, l.Offen, out var an); l.Punkt = ""; if (an is not null) l.Offen.Add(an);
    }
    public void RgTuer(ProgramDocument d)
    {
        var h = RgBau(RgProjektVon(d)); var l = RgOrt(d, h); var t = h.NaechsteTuer(l.S) ?? throw new InvalidOperationException("Hier ist keine Tür in der Nähe."); if (l.Offen.Contains(t.Id)) { var zu = l.Offen.Where(x => x != t.Id).ToHashSet(); if (l.S.Treppe is null && !h.Frei(l.S.Geschoss, new(l.S.X, l.S.Y), RgHaus.Koerper, zu)) throw new InvalidOperationException("Du stehst in der Tür. Geh einen Schritt weiter."); l.Offen = zu; _progMsg[RgKey] = "Tür geschlossen."; } else { l.Offen.Add(t.Id); _progMsg[RgKey] = "Tür geöffnet."; }
    }
    public void RgSprung(ProgramDocument d, int geschoss, double x, double y) { var h = RgBau(RgProjektVon(d)); var l = RgOrt(d, h); l.S = h.FreierStand(geschoss, new((float)x, (float)y)); l.Punkt = ""; }

    RgSicht RgAnsicht(ProgramDocument d, RgProjekt p, RgHaus h)
    {
        var l = RgOrt(d, h); var so = Rundgang.Sonne(p); var im = new Image { Name = "rg-bild", Width = RgW, Height = RgH, Stretch = Stretch.Fill }; AutomationProperties.SetName(im, "Blick in den Raum"); var cv = new RgSicht { Name = "rg-ansicht", Width = RgW, Height = RgH, Background = Brushes.Black, Focusable = true, ClipToBounds = true, Children = { im } }; AutomationProperties.SetName(cv, "Rundgang: W, A, S, D oder Pfeiltasten gehen, ziehen schaut um, E öffnet Türen");
        void Malen(bool grob) { int b = grob ? RgW / 2 : RgW * 4 / 3, hh = grob ? RgH / 2 : RgH * 4 / 3; im.Source = DdSchnell(b, hh, RgMalen(h, so, l.Offen, h.Auge(l.S), l.Blick, l.Neigung, b, hh)); }
        cv.Film = f => im.Source = DdSchnell(RgW / 2, RgH / 2, RgMalen(h, so, h.Tueren.Select(t => t.Id).ToHashSet(), f.Ort, f.Blick, f.Neigung, RgW / 2, RgH / 2)); var tasten = new HashSet<Key>(); var laeuft = false; Point? von = null;
        async Task Gehen()
        {
            if (laeuft) return; laeuft = true; var uhr = System.Diagnostics.Stopwatch.StartNew(); double alt = -.06;
            try
            {
                while (tasten.Count > 0 && TopLevel.GetTopLevel(cv) is not null)
                {
                    var t = uhr.Elapsed.TotalSeconds; var dt = Math.Min(.12, t - alt); alt = t; bool K(params Key[] k) => k.Any(tasten.Contains); var v = (K(Key.W, Key.Up) ? 1 : 0) - (K(Key.S, Key.Down) ? 1 : 0); var s = (K(Key.D) ? 1 : 0) - (K(Key.A) ? 1 : 0); var dr = (K(Key.Right) ? 1 : 0) - (K(Key.Left) ? 1 : 0); var ne = (K(Key.PageUp) ? 1 : 0) - (K(Key.PageDown) ? 1 : 0); var m = K(Key.LeftShift, Key.RightShift) ? 2.6 : 1.4;
                    l.Blick = (l.Blick + dr * dt * 85 + 360) % 360; l.Neigung = Math.Clamp(l.Neigung + ne * dt * 50, -70, 70); if (v != 0 || s != 0) { var n = m * dt / Math.Sqrt(v * v + s * s); RgSchritt(d, v * n, s * n); } Malen(true); await Task.Delay(10);
                }
            }
            finally { laeuft = false; }
            if (TopLevel.GetTopLevel(cv) is not null) Malen(false);
        }
        cv.KeyDown += (_, e) =>
        {
            if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return; if (e.Key == Key.E) { e.Handled = true; try { RgTuer(d); Malen(false); } catch (InvalidOperationException x) { ProgramRun(RgKey, () => throw x); } return; }
            if (e.Key is not (Key.W or Key.A or Key.S or Key.D or Key.Up or Key.Down or Key.Left or Key.Right or Key.PageUp or Key.PageDown or Key.LeftShift or Key.RightShift)) return; e.Handled = true; _rgSpielt = false; tasten.Add(e.Key); if (e.Key is not (Key.LeftShift or Key.RightShift)) _ = Gehen();
        };
        cv.KeyUp += (_, e) => tasten.Remove(e.Key); cv.LostFocus += (_, _) => tasten.Clear();
        cv.PointerPressed += (_, e) => { _rgSpielt = false; cv.Focus(); von = e.GetPosition(cv); e.Pointer.Capture(cv); e.Handled = true; };
        cv.PointerMoved += (_, e) => { if (von is not { } v) return; var q = e.GetPosition(cv); l.Blick = (l.Blick - (q.X - v.X) * .12 + 360) % 360; l.Neigung = Math.Clamp(l.Neigung + (q.Y - v.Y) * .1, -70, 70); von = q; if (!laeuft) Malen(true); };
        cv.PointerReleased += (_, e) => { if (von is null) return; von = null; e.Pointer.Capture(null); if (!laeuft) Malen(false); }; cv.PointerCaptureLost += (_, _) => von = null;
        cv.Malen = Malen; Malen(false); return cv;
    }

    /// <summary>Grundriss mit Räumen, Kamerapunkten, Weg und eigenem Standort. Ein Klick stellt dich dorthin.</summary>
    Control RgKarte(ProgramDocument d, RgProjekt p, RgHaus h, double breite = 268)
    {
        var l = RgOrt(d, h); var g = l.S.Geschoss; var r = h.Raeume.Where(x => x.Geschoss == g).ToList(); var cv = new Canvas { Name = "rg-karte", Width = breite, Background = FgFlaeche, ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(cv, "Grundriss, Klick stellt dich dorthin"); if (r.Count == 0) { cv.Height = 40; return cv; } var e = r.SelectMany(x => x.Ecken).ToList(); Vector2 lo = new(e.Min(x => x.X), e.Min(x => x.Y)), hi = new(e.Max(x => x.X), e.Max(x => x.Y)); var m = Math.Min((breite - 16) / Math.Max(.5, hi.X - lo.X), 250 / Math.Max(.5, hi.Y - lo.Y)); cv.Height = (hi.Y - lo.Y) * m + 16; Point B(double x, double y) => new(8 + (x - lo.X) * m, 8 + (y - lo.Y) * m);
        foreach (var x in r) cv.Children.Add(new Avalonia.Controls.Shapes.Polygon { Points = [.. x.Ecken.Select(q => B(q.X, q.Y))], Fill = h.RaumBei(g, l.S.X, l.S.Y) == x.Nr ? RgHier : RgRaumFarbe, Stroke = Muted, StrokeThickness = 1.5 });
        foreach (var x in r.Where(x => x.Flaeche * m * m > 2600)) { var t = new TextBlock { Text = x.Name, FontSize = Schrift.Hilfe, Foreground = Text, MaxWidth = 92, TextTrimming = TextTrimming.CharacterEllipsis, IsHitTestVisible = false }; var q = B(x.Mitte.X, x.Mitte.Y); Canvas.SetLeft(t, q.X - Math.Min(92, x.Name.Length * 6.4) / 2); Canvas.SetTop(t, q.Y - 8); cv.Children.Add(t); }
        var i = 0; foreach (var q in p.Punkte) { i++; if (q.Geschoss != g) continue; var o = B(q.X, q.Y); var b = new Border { Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = q.Id == l.Punkt ? Accent : Text, IsHitTestVisible = false, Child = new TextBlock { Text = i.ToString(CultureInfo.InvariantCulture), FontSize = Schrift.Hilfe, Foreground = HbDunkel, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; Canvas.SetLeft(b, o.X - 9); Canvas.SetTop(b, o.Y - 9); cv.Children.Add(b); }
        var ich = B(l.S.X, l.S.Y); var ri = RgHaus.Richtung(l.Blick); Point Z(double a, double s) => new(ich.X + ri.X * a - ri.Y * s, ich.Y + ri.Y * a + ri.X * s); cv.Children.Add(new Avalonia.Controls.Shapes.Polygon { Points = [Z(15, 0), Z(-6, 7), Z(-6, -7)], Fill = Accent, Stroke = HbDunkel, StrokeThickness = 1, IsHitTestVisible = false });
        cv.PointerPressed += (_, a) => { var q = a.GetPosition(cv); a.Handled = true; ProgramRun(RgKey, () => RgSprung(d, g, lo.X + (q.X - 8) / m, lo.Y + (q.Y - 8) / m)); }; return cv;
    }

    // ---------------- Befehle ----------------

    public void RgBeispiel(ProgramDocument d) { if (!RgLeer(RgProjektVon(d))) throw new InvalidOperationException("Hier gibt es schon einen Grundriss. Lege für das Beispiel ein neues Dokument an."); GeldSetzen(d, "Beispielwohnung", Rundgang.Json(Rundgang.Vorlage("wohnung"))); _rgLage.Remove(d.Id); RgSetMode(d, 0); _progMsg[RgKey] = "Klick ins Bild und geh mit W, A, S, D oder den Pfeiltasten."; }
    /// <summary>Übernimmt eine Kopie des Grundrisses. Kamerapunkte bleiben, wenn dort weiter Platz ist.</summary>
    public void RgPlanSetzen(ProgramDocument d, JsonObject plan, string titel)
    {
        var weg = 0; RgAendern(d, "Grundriss übernommen", p =>
        {
            var neu = new RgProjekt { Plan = plan.DeepClone().AsObject() }; var l = Rundgang.Geschosse(neu); if (l.All(x => x.Rooms.Count == 0)) throw new InvalidOperationException("In diesem Grundriss gibt es noch keine Räume."); Rundgang.PlanAendern(neu.Plan, g => g.Background = null); var leer = RgLeer(p); p.Plan = neu.Plan; /* Das Hintergrundbild bleibt weg, es enthält einen Dateipfad. */ var h = new RgHaus(p, RgMoebelNetze); weg = p.Punkte.RemoveAll(q => q.Geschoss >= h.Plaene.Count || h.RaumBei(q.Geschoss, (float)q.X, (float)q.Y) == 0 || !h.Frei(q.Geschoss, new((float)q.X, (float)q.Y))); if (leer || p.Name == new RgProjekt().Name) p.Name = titel.Trim().Length == 0 ? p.Name : titel.Trim().Length > 60 ? titel.Trim()[..60] : titel.Trim();
            foreach (var k in p.Raeume.Keys.Where(k => h.Raeume.All(r => r.Id != k)).ToList()) p.Raeume.Remove(k); if (p.Punkte.Count == 0) foreach (var r in h.Raeume.Where(r => r.Art is not ("bad" or "abstell" or "balkon")).Take(5)) Rundgang.Raumpunkt(p, h, r);
        });
        _rgLage.Remove(d.Id); RgSetMode(d, 0); _progMsg[RgKey] = "Grundriss als Kopie übernommen." + (weg == 0 ? "" : weg == 1 ? " 1 Kamerapunkt passte nicht mehr und ist weg, Rückgängig holt ihn zurück." : $" {weg} Kamerapunkte passten nicht mehr und sind weg, Rückgängig holt sie zurück.");
    }
    List<ProgramDocument> RgOffenePlaene() => [.. ProgramDocs(AK).Where(x => x.Data.Count > 0)];
    public void RgPlanOffen(ProgramDocument d) { if (NurPersonSperre(RgKey, "Grundriss übernehmen")) return; var l = RgOffenePlaene(); if (l.Count == 0) throw new InvalidOperationException("In „Wohnung planen“ ist kein Grundriss offen. Öffne dort einen oder nimm „Grundriss aus Datei“."); var q = l[Math.Clamp(_rgPlanWahl, 0, l.Count - 1)]; RgPlanSetzen(d, q.Data, q.Title); }
    public void RgPlanDatei(ProgramDocument d, string f)
    {
        if (NurPersonSperre(RgKey, "Grundriss übernehmen")) return; GtBytesDatei(f, [".tdoc"], 30_000_000); ProgramDocument q; try { q = ProgramDocument.Load(f, "SPEC-01"); } catch (Exception e) when (e is System.Text.Json.JsonException or FormatException or NotSupportedException) { throw new InvalidDataException("Die Datei ist kein lesbarer Grundriss.", e); } RgPlanSetzen(d, q.Data, q.Title);
    }
    async Task RgPlanWaehlen(ProgramDocument d) { if (NurPersonSperre(RgKey, "Grundriss übernehmen")) return; if (await PickMediaFile("rg-plan", "Grundriss aus „Wohnung planen“", ["*.tdoc"]) is { } f) ProgramRun(RgKey, () => RgPlanDatei(d, f)); }

    public void RgEinstellung(ProgramDocument d, string feld, string wert) => RgAendern(d, "Rundgang geändert", p =>
    {
        switch (feld)
        {
            case "name": p.Name = HbText(wert, 60); break; case "uhr": p.Uhr = Math.Min(23.98, MtZahl(wert, "Uhrzeit")); break; case "tempo": p.Tempo = MtZahl(wert.Replace("m/s", ""), "Tempo"); break; case "auge": p.Auge = MtZahl(wert.Replace("m", ""), "Augenhöhe"); break; case "gardinen": p.Gardinen = wert == "1"; break; case "sommerzeit": p.Sommerzeit = wert == "1"; break; case "zone": p.Zone = MtZahl(wert, "Zeitzone"); break;
            case "datum": p.Datum = DateTime.TryParseExact(wert.Trim(), ["d.M.yyyy", "yyyy-MM-dd"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t) ? t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : throw new ArgumentException("Datum bitte wie 21.06.2026."); break;
            case "ort": var o = Rundgang.Orte.First(x => x.Name == wert); (p.Ort, p.Breite, p.Laenge, p.Zone, p.Sommerzeit) = (o.Name, o.Breite, o.Laenge, 1, true); break; case "breite": p.Breite = MtZahl(wert.Replace("°", ""), "Breite"); p.Ort = ""; break; case "laenge": p.Laenge = MtZahl(wert.Replace("°", ""), "Länge"); p.Ort = ""; break;
            case "nord": var n = MtZahl(wert.Replace("°", ""), "Norden"); if (n is < -360 or > 360) throw new ArgumentException("Norden geht von −360 bis 360 Grad."); Rundgang.PlanAendern(p.Plan, g => g.North = n); break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    HausRaum RgRaumWahl(ProgramDocument d, RgHaus h) { if (h.Raeume.FirstOrDefault(r => r.Id == _rgRaum.GetValueOrDefault(d.Id)) is { } r) return r; var l = RgOrt(d, h); var n = h.RaumBei(l.S.Geschoss, l.S.X, l.S.Y); return h.Raeume.FirstOrDefault(x => x.Nr == n) ?? h.Raeume[0]; }
    public void RgRaumGehen(ProgramDocument d, string id) { var h = RgBau(RgProjektVon(d)); var r = h.Raeume.First(x => x.Id == id); RgZuRaum(RgOrt(d, h), h, r); _rgRaum[d.Id] = id; }
    public void RgRaumFeld(ProgramDocument d, string feld, string wert) => RgAendern(d, "Raum geändert", p =>
    {
        var r = RgRaumWahl(d, RgBau(p)); if (!p.Raeume.TryGetValue(r.Id, out var x)) p.Raeume[r.Id] = x = new() { Lampe = r.Lampe }; switch (feld) { case "boden": x.Boden = wert; break; case "farbe": x.Farbe = wert.Trim(); break; case "lampe": x.Lampe = wert == "1"; break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });
    public void RgLampen(ProgramDocument d, bool an) => RgAendern(d, an ? "Alle Lampen an" : "Alle Lampen aus", p => { foreach (var r in RgBau(p).Raeume.ToList()) { if (!p.Raeume.TryGetValue(r.Id, out var x)) p.Raeume[r.Id] = x = new(); x.Lampe = an; } });

    public void RgPunktNeu(ProgramDocument d)
    {
        var n = ""; RgAendern(d, "Kamerapunkt gemerkt", p => { var h = RgBau(p); var l = RgOrt(d, h); if (l.S.Treppe is not null) throw new InvalidOperationException("Auf der Treppe geht das nicht. Geh bis zum Ende."); var r = h.Raeume.FirstOrDefault(x => x.Nr == h.RaumBei(l.S.Geschoss, l.S.X, l.S.Y)); var q = Rundgang.Anfuegen(p, r?.Name ?? "Außen", l.S.Geschoss, l.S.X, l.S.Y, l.Blick, l.Neigung); n = q.Name; l.Punkt = q.Id; }); _progMsg[RgKey] = $"Kamerapunkt „{n}“ gemerkt.";
    }
    RgPunkt RgPunktWahl(ProgramDocument d, RgProjekt p) => p.Punkte.FirstOrDefault(q => q.Id == _rgLage.GetValueOrDefault(d.Id)?.Punkt) ?? throw new InvalidOperationException(p.Punkte.Count == 0 ? "Es gibt noch keinen Kamerapunkt." : "Wähl zuerst einen Kamerapunkt.");
    public void RgPunktGehen(ProgramDocument d, string id) { var p = RgProjektVon(d); var h = RgBau(p); var l = RgOrt(d, h); var q = p.Punkte.First(x => x.Id == id); l.S = new(Math.Min(q.Geschoss, h.Plaene.Count - 1), (float)q.X, (float)q.Y); l.Blick = q.Blick; l.Neigung = q.Neigung; l.Punkt = id; _rgSpielt = false; }
    public void RgPunktTun(ProgramDocument d, string was, string wert = "") => RgAendern(d, was == "weg" ? "Kamerapunkt gelöscht" : "Kamerapunkt geändert", p =>
    {
        var q = RgPunktWahl(d, p); var i = p.Punkte.IndexOf(q); switch (was) { case "weg": p.Punkte.RemoveAt(i); break; case "hoch": if (i > 0) (p.Punkte[i], p.Punkte[i - 1]) = (p.Punkte[i - 1], q); break; case "runter": if (i + 1 < p.Punkte.Count) (p.Punkte[i], p.Punkte[i + 1]) = (p.Punkte[i + 1], q); break; case "name": q.Name = HbText(wert, 60); break; case "blick": var l = _rgLage[d.Id]; q.Blick = Math.Round(l.Blick, 1); q.Neigung = Math.Round(l.Neigung, 1); break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });

    // ---------------- Fahrt, Bild, Video ----------------

    async Task RgAbspielen(ProgramDocument d, RgHaus h, RgSicht s)
    {
        if (_rgSpielt) { _rgSpielt = false; return; } var f = h.Fahrt(RgRate); _rgSpielt = true; var uhr = System.Diagnostics.Stopwatch.StartNew(); while (_rgSpielt && TopLevel.GetTopLevel(s) is not null) { var i = (int)(uhr.Elapsed.TotalSeconds * RgRate); if (i >= f.Count) break; s.Film(f[i]); await Task.Delay(10); } _rgSpielt = false; if (TopLevel.GetTopLevel(s) is not null) s.Malen(false);
    }
    /// <summary>Projekt mit allen Punkten oder nur dem gewählten Abschnitt der Fahrt.</summary>
    RgProjekt RgAbschnitt(ProgramDocument d) { var p = RgProjektVon(d); var t = _rgTeil.GetValueOrDefault(d.Id); if (t > 0 && t < p.Punkte.Count) p.Punkte = p.Punkte.GetRange(t - 1, 2); return p; }

    JsonObject RgSzene(RgProjekt p, (double, double) sonne, List<FahrtBild> bilder, Func<string, float> offen, string ordner) { var h = new RgHaus(p, RgMoebelNetze, 2048); var glb = Path.Combine(ordner, "haus.glb"); File.WriteAllBytes(glb, RundgangAusgabe.Glb(h, t => !RundgangAusgabe.ImKatalog(t), offen)); var s = RundgangAusgabe.Szene(h, sonne, bilder); s["haus"] = glb; return s; }
    static readonly string[] RgSkripte = ["trendo_rundgang.py", "trendo_moebel.py"];
    string RgZiel(string end) { var z = Path.Combine(_core.DataRoot, "cache", "foto", $"rundgang-{DateTime.Now:yyyyMMdd-HHmmss-fff}{end}"); Directory.CreateDirectory(Path.GetDirectoryName(z)!); return z; }
    public Task RgBildRechnen(ProgramDocument d)
    {
        RgSetMode(d, 3); if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); var p = RgProjektVon(d); var h = RgBau(p); var l = RgOrt(d, h); var k = new FahrtBild(h.Auge(l.S), (float)l.Blick, (float)l.Neigung); var offen = l.Offen.ToHashSet(); var (fein, ziel) = (_rgFein, RgZiel(".png"));
        return DdRechnen(d, RgKey, "Blender rechnet das Bild …", (_, o) => { var s = RgSzene(p, Rundgang.Sonne(p), [k], t => offen.Contains(t) ? 1 : 0, o); s["out"] = ziel; s["w"] = fein ? 1920 : 960; s["h"] = fein ? 1200 : 600; s["samples"] = fein ? 768 : 96; return (s, RgSkripte); }, () => { if (!File.Exists(ziel)) throw new InvalidDataException("Blender hat kein Bild geschrieben."); _rgFoto[d.Id] = ziel; return "Das Bild ist fertig. Speichern: Export „Bild aus Blender“."; }, TimeSpan.FromHours(1));
    }
    string RgFfmpeg => RgFfmpegPath ?? (_opt.Isolated ? null : FfmpegPath) ?? throw new InvalidOperationException("Für Videos braucht Trendo FFmpeg (kostenlos). Richte es unter „Programme einrichten“ ein.");
    public static string[] RgFfmpegArgs(string ziel) => ["-y", "-hide_banner", "-loglevel", "error", "-framerate", RgRate.ToString(CultureInfo.InvariantCulture), "-i", "bild%05d.jpg", "-map_metadata", "-1", "-c:v", "libx264", "-preset", "medium", "-crf", "18", "-vf", "format=yuv420p", "-movflags", "+faststart", ziel];
    /// <summary>Video der Kamerafahrt: Vorschau mit dem eingebauten Zeichner oder fotoreal mit Blender, beides auf demselben Weg.</summary>
    public Task RgVideoRechnen(ProgramDocument d, bool blender)
    {
        RgSetMode(d, 3); if (blender && !DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); var ff = RgFfmpeg; var p = RgAbschnitt(d); RgBau(RgProjektVon(d)); if (p.Punkte.Count < 2) throw new InvalidOperationException("Für eine Kamerafahrt brauchst du mindestens zwei Kamerapunkte."); var ziel = RgZiel(".mp4"); var fein = _rgFein; var so = Rundgang.Sonne(p); IProgress<double> stand = new Progress<double>(v => DdStand(RgKey, v)); var sek = 0.0;
        return DdRechnen(d, RgKey, blender ? "Blender rechnet das Video Bild für Bild, höchstens 8 Stunden lang …" : "Das Video entsteht …", (ct, o) =>
        {
            var h = new RgHaus(p, RgMoebelNetze); var f = h.Fahrt(RgRate, 1.5); if (f.Count > RgRate * 600) throw new InvalidOperationException("Das Video wäre länger als 10 Minuten. Wähl einen Abschnitt."); sek = f.Count / (double)RgRate; if (blender) { var s = RgSzene(p, so, f, _ => 1, o); s["ordner"] = o; s["w"] = 1280; s["h"] = 720; s["samples"] = fein ? 192 : 64; return (s, RgSkripte); }
            List<Netz3> n = [.. h.Netze, .. h.Tueren.SelectMany(t => RgHaus.TuerNetze(t, 1))]; var sch = so.Hoehe > -.5 ? Zeichner.Schatten(n, Rundgang.ZurSonne(so, h.Nord), 2048) : null; for (var i = 0; i < f.Count; i++) { ct.ThrowIfCancellationRequested(); RgJpg(Path.Combine(o, $"bild{i:00000}.jpg"), 1280, 720, Zeichner.Zeichnen(n, RgHaus.Kamera(f[i].Ort, f[i].Blick, f[i].Neigung), h.LichtBei(so, f[i].Ort), 1280, 720, sch)); if (i % 5 == 0) stand.Report(.95 * i / f.Count); } return ([], []);
        }, () => { if (!File.Exists(ziel)) throw new InvalidDataException("FFmpeg hat kein Video geschrieben."); _rgVideo[d.Id] = ziel; return $"Das Video ist fertig, {FgT(sek)}. Speichern: Export „Video der Kamerafahrt“."; }, TimeSpan.FromHours(8), async (ct, o) =>
        {
            using var job = new ProcessJob(); var r = await Cli.RunStreamAsync(ff, RgFfmpegArgs(ziel), o, null, ct, 1_800_000, id => { try { using var q = System.Diagnostics.Process.GetProcessById(id); job.Add(q); } catch (ArgumentException) { /* schon fertig */ } }); ct.ThrowIfCancellationRequested(); if (!r.Ok) throw new InvalidOperationException("FFmpeg konnte das Video nicht schreiben. " + (r.Err.Trim() is { Length: > 300 } e ? e[..300] : r.Err.Trim()));
        });
    }
    static void RgJpg(string f, int w, int h, byte[] rgb) { using var b = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Opaque)); var z = new byte[w * h * 4]; for (int i = 0, q = 0; i < z.Length; i += 4, q += 3) { z[i] = rgb[q]; z[i + 1] = rgb[q + 1]; z[i + 2] = rgb[q + 2]; z[i + 3] = 255; } System.Runtime.InteropServices.Marshal.Copy(z, 0, b.GetPixels(), z.Length); using var s = File.Create(f); b.Encode(s, SKEncodedImageFormat.Jpeg, 95); }

    string RgKopie(Dictionary<string, string> l, ProgramDocument d, string f, string fehlt) => l.TryGetValue(d.Id, out var q) && File.Exists(q) ? RzAtomic(f, t => File.Copy(q, t, true)) : throw new InvalidOperationException(fehlt);
    // ---------------- Fragen: Namen im Browser-Export, Nordrichtung ----------------

    (string Doc, TaskCompletionSource<bool?> Antwort)? _rgFrage;
    /// <summary>Antwort auf „Ort und Raumnamen mitgeben?“: true = mit, false = ohne, null = abbrechen.</summary>
    public void RgNamenAntwort(bool? mit) { if (NurPersonSperre(RgKey, "Namen im Export")) return; RgFrageZu(mit); if (CurrentView == RgKey) Show(RgKey); }
    void RgFrageZu(bool? mit) { var f = _rgFrage; _rgFrage = null; f?.Antwort.TrySetResult(mit); }
    async Task<string> RgHtmlFragen(ProgramDocument d, string ziel)
    {
        var v = RgVorbereiten(d); RgFrageZu(null); var t = new TaskCompletionSource<bool?>(TaskCreationOptions.RunContinuationsAsynchronously); _rgFrage = (d.Id, t); _progMsg[RgKey] = "Vor dem Export ist noch eine Frage offen."; _ui.Post(() => { if (_rgFrage?.Antwort == t && CurrentView == RgKey) Show(RgKey); });
        if (await t.Task is not { } mit) throw new InvalidOperationException("Abgebrochen. Es wurde nichts gespeichert."); _progMsg[RgKey] = $"Wird exportiert: {Path.GetFileName(ziel)} …"; var b = await Task.Run(() => RgAusgabe(v, mit ? "html-namen" : "html")); return RzAtomic(ziel, x => File.WriteAllBytes(x, b));
    }
    /// <summary>Setzt eine Nordrichtung für alle Geschosse des Rundgangs. Der Grundriss in „Wohnung planen“ bleibt, wie er ist.</summary>
    public void RgNordWahl(ProgramDocument d, double grad) { RgEinstellung(d, "nord", grad.ToString(CultureInfo.InvariantCulture).Replace('.', ',')); _progMsg[RgKey] = $"Norden steht jetzt in allen Geschossen auf {MtText(Math.Round(grad, 1))}°."; }
    static string RgGeschoss(RgHaus h, double grad) => string.Join(", ", h.Plaene.Where(g => Math.Abs(Math.IEEERemainder(g.North - grad, 360)) <= .5).Select(g => string.IsNullOrWhiteSpace(g.LevelName) ? $"Geschoss {h.Plaene.IndexOf(g) + 1}" : g.LevelName));
    /// <summary>Offene Fragen als Karte unter den Reitern, in jeder Ansicht.</summary>
    void RgFragen(Grid grid, ProgramDocument d, RgProjekt p)
    {
        var l = new List<Control>(); Border K(string name, string text, params Control[] knoepfe) { var w = new WrapPanel(); w.Children.AddRange(knoepfe); var b = GeldKarte(new StackPanel { Spacing = Raster.A8, Children = { P(text, Text), w } }); b.Name = name; b.Margin = new Thickness(0, 0, 0, Raster.A8); return b; }
        if (_rgFrage?.Doc == d.Id) l.Add(K("rg-frage-namen", "Die Datei für den Browser enthält den Titel, den Ort und die Namen deiner Räume und Kamerapunkte. Sollen sie mit hinein? Grundriss, Datum und Sonnenlauf sind immer dabei.", GeldKnopf("rg-namen-mit", "Mit Namen exportieren", () => RgNamenAntwort(true)), GeldKnopf("rg-namen-ohne", "Ohne Namen exportieren", () => RgNamenAntwort(false)), GeldKnopf("rg-namen-nein", "Abbrechen", () => RgNamenAntwort(null))));
        if (!RgLeer(p) && RgBau(p) is { Nordrichtungen: { Count: > 1 } n } h) l.Add(K("rg-frage-nord", "Die Geschosse haben verschiedene Nordrichtungen. Welche stimmt? Bis dahin gilt die des obersten Geschosses.", [.. n.Take(6).Select((g, i) => GeldKnopf($"rg-nord-{i}", $"{MtText(Math.Round(g, 1))}° ({RgGeschoss(h, g)})", () => ProgramRun(RgKey, () => RgNordWahl(d, g))))]));
        if (l.Count == 0) return; var s = new StackPanel(); s.Children.AddRange(l); foreach (var alt in grid.Children.Where(c => Grid.GetRow(c) == 1).ToList()) { grid.Children.Remove(alt); s.Children.Add(alt); } Grid.SetRow(s, 1); grid.Children.Add(s);
    }

    ProgramExport RgExport(string id, string label, string ext) => new(id, label, ext, (d, z) => { var b = RgAusgabe(RgVorbereiten(d), id); return RzAtomic(z, t => File.WriteAllBytes(t, b)); }) { WriteAsync = async (d, z) => { if (id == "html") return await RgHtmlFragen(d, z); var v = RgVorbereiten(d); var b = await Task.Run(() => RgAusgabe(v, id)); return RzAtomic(z, t => File.WriteAllBytes(t, b)); } };
    (RgProjekt P, FahrtBild Hier, HashSet<string> Offen) RgVorbereiten(ProgramDocument d) { var p = RgProjektVon(d); var h = RgBau(p); var l = RgOrt(d, h); return (p, new(h.Auge(l.S), (float)l.Blick, (float)l.Neigung), [.. l.Offen]); }
    byte[] RgAusgabe((RgProjekt P, FahrtBild Hier, HashSet<string> Offen) v, string id)
    {
        var h = new RgHaus(v.P, RgMoebelNetze); if (id is "html" or "html-namen") return new System.Text.UTF8Encoding(false).GetBytes(RundgangAusgabe.Html(h, ohneNamen: id == "html")); /* ohne Antwort der Person nie mit Namen */ if (id == "glb") return RundgangAusgabe.Glb(h); var so = Rundgang.Sonne(v.P); List<Netz3> n = [.. h.Netze, .. h.Tueren.SelectMany(t => RgHaus.TuerNetze(t, v.Offen.Contains(t.Id) ? 1 : 0))]; var sch = so.Hoehe > -.5 ? Zeichner.Schatten(n, Rundgang.ZurSonne(so, h.Nord), 4096) : null; byte[] B(FahrtBild k) => PngSchreiber.Bytes8(1920, 1200, 3, Zeichner.Zeichnen(n, RgHaus.Kamera(k.Ort, k.Blick, k.Neigung), h.LichtBei(so, k.Ort), 1920, 1200, sch));
        if (id == "ansicht") return B(v.Hier); if (v.P.Punkte.Count == 0) throw new InvalidOperationException("Es gibt noch keinen Kamerapunkt."); using var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true)) { var i = 0; foreach (var q in v.P.Punkte) { using var s = z.CreateEntry($"{++i:00}-{Rundgang.Dateiname(new() { Name = q.Name })}.png", CompressionLevel.NoCompression).Open(); s.Write(B(new(h.Auge(new(Math.Min(q.Geschoss, h.Plaene.Count - 1), (float)q.X, (float)q.Y)), (float)q.Blick, (float)q.Neigung))); } } return m.ToArray();
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction RgKi => new(new AssistAction("kamerapunkt.anlegen", "Einen Kamerapunkt in einem Raum hinzufügen", ["kamera", "kamerapunkt", "ansicht", "raum", "zeig", "punkt", "anlegen"], [new AssistParam("raum", "Name des Raums wie in der Liste „raeume“")]),
        (d, a) =>
        {
            var n = ""; RgAendern(d, "Kamerapunkt hinzugefügt (KI)", p => { var h = RgBau(p); var w = (a.GetValueOrDefault("raum") ?? "").Trim(); var ki = Rundgang.KiRaeume(h.Raeume.Select(x => x.Name)); bool Ist(string s) => s.Equals(w, StringComparison.CurrentCultureIgnoreCase); var i = ki.FindIndex(Ist); if (i < 0) i = h.Raeume.FindIndex(x => Ist(x.Name)); if (i < 0 && w.Length >= 3 && Enumerable.Range(0, ki.Count).Where(k => ki[k].Length >= 3 && !ki[k].StartsWith("Raum", StringComparison.Ordinal) && (w.StartsWith(ki[k], StringComparison.CurrentCultureIgnoreCase) || ki[k].StartsWith(w, StringComparison.CurrentCultureIgnoreCase))).ToList() is [var nah]) i = nah; if (i < 0) throw new ArgumentException($"Den Raum „{(w.Length > 40 ? w[..40] : w)}“ gibt es hier nicht. Räume: {string.Join(", ", ki.Take(20))}."); Rundgang.Raumpunkt(p, h, h.Raeume[i]); n = ki[i]; }); _progMsg[RgKey] = $"KI: Kamerapunkt in „{n}“ hinzugefügt.";
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Kamerapunkt dazu. Vorhandene Punkte bleiben. Ein Rückgängig-Schritt nimmt ihn zurück." };
    /// <summary>Die KI darf genau hinten anfügen, sonst nichts.</summary>
    public static string? RgKiCheck(JsonObject vorher, JsonObject nachher) { var a = Rundgang.Lesen(vorher); var b = Rundgang.Lesen(nachher); b.Punkte = [.. b.Punkte.Take(a.Punkte.Count)]; return Rundgang.Json(a).ToJsonString() == Rundgang.Json(b).ToJsonString() ? null : "Die KI darf nur einen Kamerapunkt hinzufügen. Alles andere änderst du selbst."; }
    /// <summary>Die KI sieht nur übliche Raumnamen, sonst „Raum“ mit Nummer. Eigene Namen, Plan und Standort bleiben weg.</summary>
    public static JsonObject RgKiView(JsonObject d)
    {
        try { var p = Rundgang.Lesen(d); return new() { ["raeume"] = new JsonArray([.. Rundgang.KiRaeume((RgLeer(p) ? [] : Rundgang.Geschosse(p)).SelectMany(g => g.Rooms).Where(RgHaus.Begehbar).Select(r => r.Name ?? "Raum")).Select(n => (JsonNode?)JsonValue.Create(n))]), ["kamerapunkte"] = p.Punkte.Count }; } catch (InvalidDataException) { return []; }
    }

    ProgramSpec RgSpec() => new(RgKey, RgStudio, "Architektur-Rundgang")
    {
        Sentence = "Durch den eigenen Grundriss gehen, mit echtem Sonnenstand, als Bild, Video oder Rundgang für den Browser.", Folder = "Rundgänge", FillHeight = true,
        Templates = [new("leer", "Leer", "Für deinen Grundriss aus „Wohnung planen“", () => Rundgang.Json(Rundgang.Vorlage("leer"))), .. Rundgang.Vorlagen.Select(v => new ProgramTemplate(v.Id, v.Name, v.Satz, () => Rundgang.Json(Rundgang.Vorlage(v.Id))))],
        GroupLevels = new() { ["Grundriss"] = 0, ["Kamera"] = 0, ["Ansicht"] = 0 },
        Ribbon =
        [
            ("Grundriss", [
                new ProgramCmd("rg-start", "Beispielwohnung begehen", RgBeispiel, Primary: true, Tip: "Füllt ein leeres Dokument") { NoKi = true },
                new ProgramCmd("rg-plan", "Offenen Grundriss übernehmen", RgPlanOffen, Tip: "Kopie aus „Wohnung planen“") { NurPerson = true },
                new ProgramCmd("rg-datei", "Grundriss aus Datei …", d => _ = RgPlanWaehlen(d), Tip: "Dokument aus „Wohnung planen“") { NurPerson = true }]),
            ("Kamera", [
                new ProgramCmd("rg-punkt", "Kamerapunkt merken", RgPunktNeu, Tip: "Merkt Ort und Blick") { NoKi = true },
                new ProgramCmd("rg-blick", "Blick neu setzen", d => RgPunktTun(d, "blick"), Tip: "Gewählter Punkt bekommt den jetzigen Blick", Level: 1) { NoKi = true },
                new ProgramCmd("rg-weg", "Kamerapunkt löschen", d => RgPunktTun(d, "weg"), Level: 1) { NoKi = true },
                new ProgramCmd("rg-tuer", "Tür öffnen oder schließen", RgTuer, Tip: "Nächste Tür (E)", Level: 1) { NoKi = true }]),
            ("Licht", [
                new ProgramCmd("rg-an", "Alle Lampen an", d => RgLampen(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("rg-aus", "Alle Lampen aus", d => RgLampen(d, false), Level: 1) { NoKi = true }]),
            ("Bild", [
                new ProgramCmd("rg-rechnen", "Bild rechnen", d => _ = RgBildRechnen(d), Tip: "Bild mit Blender (F5)") { NoKi = true },
                new ProgramCmd("rg-vorschau", "Vorschau-Video", d => _ = RgVideoRechnen(d, false), Tip: "Schnelles Video ohne Blender") { NoKi = true },
                new ProgramCmd("rg-film", "Video mit Blender", d => _ = RgVideoRechnen(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("rg-stopp", "Berechnung abbrechen", _ => DdAbbrechen(RgKey), Level: 1) { NoKi = true }]),
            ("Ansicht", [.. RgModes.Select((n, i) => new ProgramCmd("rg-v-" + i, n, d => RgSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => { var p = RgProjektVon(d); return RgLeer(p) ? "rg-start" : RgModeOf(d) switch { 0 => p.Punkte.Count < 2 ? "rg-punkt" : "rg-v-1", 1 => "rg-v-2", 2 => p.Punkte.Count < 2 ? "rg-punkt" : "rg-v-3", _ => DdBlenderDa ? "rg-rechnen" : "rg-vorschau" }; },
        PrimaryExport = "html", SimpleExports = 2, SimplePrefer = ["rg-start", "rg-plan", "rg-datei", "rg-punkt"],
        Exports = SkEigeneNamen([RgExport("html", "Rundgang für den Browser", ".html"), RgExport("ansicht", "Aktuelle Ansicht (PNG)", ".png"), RgExport("ansichten", "Alle Kamerapunkte als Bilder", ".zip"), RgExport("glb", "3D-Modell (GLB)", ".glb"), new("bild", "Bild aus Blender (PNG)", ".png", (d, f) => RgKopie(_rgFoto, d, f, "Rechne zuerst unter „Bild & Video“ ein Bild.")), new("video", "Video der Kamerafahrt", ".mp4", (d, f) => RgKopie(_rgVideo, d, f, "Rechne zuerst unter „Bild & Video“ ein Video."))], (_, _) => null),
        KiActions = [RgKi], KiCheck = RgKiCheck, KiView = RgKiView, KiNurSicht = true, KiLocked = ["name", "plan", "ort", "breite", "laenge", "zone", "sommerzeit", "datum", "uhr", "auge", "tempo", "gardinen", "raeume", "punkte"],
        KiHint = "Mit „kamerapunkt.anlegen“ fügst du GENAU EINEN Kamerapunkt hinzu. raum ist ein Name aus raeume. Heißt der Raum im Auftrag etwas anders, nimm den passenden Namen aus raeume (Badezimmer ist Bad). Frag nicht nach. Das ist der einzige Schritt: kein „dokument.setzen“ davor oder danach, alle übrigen Werte setzt Trendo selbst. Vorhandenes änderst du nicht.",
        Menus = d => [new("Bild", [new("rg-key-f5", "Bild rechnen", () => ProgramRun(RgKey, () => _ = RgBildRechnen(d)), "F5")])],
        FirstStep = new("Beispielwohnung begehen", "Geh durch eine möblierte Wohnung. Deinen eigenen Grundriss übernimmst du aus „Wohnung planen“.", RgBeispiel, d => RgLeer(RgProjektVon(d))) { Befehl = "rg-start" }, FirstStepStreifen = true,
        Workspace = RgWorkspace, DataCheck = d => RgProjektVon(d), Properties = RgProperties,
        Status = d => { var p = RgProjektVon(d); if (RgLeer(p)) return "Noch kein Grundriss"; try { var h = RgBau(p); var s = Rundgang.Sonne(p); return $"{(h.Raeume.Count == 1 ? "1 Raum" : h.Raeume.Count + " Räume")} · {(h.Plaene.Count == 1 ? "1 Geschoss" : h.Plaene.Count + " Geschosse")} · {(p.Punkte.Count == 1 ? "1 Kamerapunkt" : p.Punkte.Count + " Kamerapunkte")} · {Rundgang.UhrText(p.Uhr)} Uhr, Sonne {(s.Hoehe > 0 ? $"{s.Hoehe:0}° im {Rundgang.Himmelsrichtung(s.Richtung)}" : "unter dem Horizont")}"; } catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException) { return e.Message; } },
        Help = "Klick ins Bild: W, A, S, D oder Pfeil hoch und runter gehen, Pfeil links und rechts drehen, Umschalt geht schneller, E öffnet Türen. Wände, Möbel und geschlossene Türen halten auf. " + Sonnenstand.Quelle + ". Die Ansicht hier und der Rundgang für den Browser sind eine schnelle Vorschau mit vereinfachtem Licht, fotoreal rechnet Blender. Dein Grundriss in „Wohnung planen“ bleibt unverändert.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control RgWorkspace(ProgramDocument d)
    {
        var p = RgProjektVon(d); var m = RgModeOf(d); Control inhalt; try { inhalt = RgLeer(p) ? new StackPanel { Name = "rg-leer", Spacing = Raster.A8, Children = { RgPlanTeil(d) } } : RgTeilen(d, p, RgBau(p), m); } catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException) { inhalt = new StackPanel { Name = "rg-fehler", Spacing = Raster.A8, Children = { P(e.Message, K4Warn), RgPlanTeil(d) } }; }
        var grid = WorkSurface.Mark(GtRahmen("rg-work", RgKey, "rg", GtAnsichten(RgKey, "rg", RgModes, m, i => RgSetMode(d, i)), inhalt), "Ich-Ansicht mit Kollision und Türen, Grundrisskarte mit Kamerapunkten, Sonnenstand nach Ort und Zeit, Bild und Video aus Blender (wie Twinmotion und Enscape)"); BueroFileDrop(grid, RgKey, BueroExt([".tdoc"]), "einen Grundriss aus „Wohnung planen“", (doc, f) => ProgramRun(RgKey, () => RgPlanDatei(doc, f[0]))); DdStreifen(grid, RgKey, "rg", m == 3 && !RgLeer(p)); RgFragen(grid, d, p); return grid;
    }
    Control RgF(string n, string l, string w, Action<string> c, double b = 100) => GeldBeschriftet(l, GeldFeld(RgKey, n, w, l, c, b));
    Control RgHaken(string n, string l, bool an, Action<bool> s) { var c = new CheckBox { Name = n, Content = l, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, l); c.IsCheckedChanged += (_, _) => ProgramRun(RgKey, () => s(c.IsChecked == true)); return c; }
    Control RgPlanTeil(ProgramDocument d)
    {
        var sp = new StackPanel { Spacing = 4 }; sp.Children.Add(H("Grundriss", Schrift.Zwischentitel)); var l = RgOffenePlaene(); if (l.Count > 0) { _rgPlanWahl = Math.Clamp(_rgPlanWahl, 0, l.Count - 1); sp.Children.Add(HbWahl("rg-planwahl", "Offen in „Wohnung planen“", [.. l.Select(x => x.Title)], _rgPlanWahl, i => _rgPlanWahl = i, 220)); }
        sp.Children.Add(new WrapPanel { Children = { l.Count > 0 ? GeldKnopf("rg-b-plan", "Übernehmen", () => ProgramRun(RgKey, () => RgPlanOffen(d)), "Als Kopie, das Original bleibt") : new Control(), GeldKnopf("rg-b-datei", "Aus Datei …", () => _ = RgPlanWaehlen(d), "Dokument aus „Wohnung planen“") } }); return sp;
    }

    Control RgTeilen(ProgramDocument d, RgProjekt p, RgHaus h, int m)
    {
        var sicht = m == 3 ? null : RgAnsicht(d, p, h); var l = new StackPanel { Name = "rg-links", Spacing = 4 }; var r = new StackPanel { Spacing = Raster.A8 };
        switch (m)
        {
            case 1: RgLichtTeil(d, p, h, l); break; case 2: RgKameraTeil(d, p, h, l, sicht!); break; case 3: RgBildTeil(d, p, l, r); break;
            default:
                l.Children.Add(RgKarte(d, p, h)); if (h.Plaene.Count > 1) l.Children.Add(HbWahl("rg-geschoss", "Geschoss", [.. h.Plaene.Select((x, i) => string.IsNullOrWhiteSpace(x.LevelName) ? $"Geschoss {i + 1}" : x.LevelName)], RgOrt(d, h).S.Geschoss, i => ProgramRun(RgKey, () => { if (h.Raeume.FirstOrDefault(x => x.Geschoss == i) is { } z) RgRaumGehen(d, z.Id); }), 180));
                l.Children.Add(RgRaumListe(d, h, "rg-raum")); foreach (var x in h.Hinweise.Distinct()) l.Children.Add(P(x, K4Warn)); l.Children.Add(RgPlanTeil(d)); break;
        }
        if (sicht is not null) { r.Children.Add(FgRahmen(sicht, 600)); r.Children.Add(P("W, A, S, D gehen · Ziehen schaut um · E öffnet Türen. Schnelle Vorschau, kein fotoreales Bild.", Muted)); } return GtZweiSpalten("rg", l, r, 310);
    }
    Control RgRaumListe(ProgramDocument d, RgHaus h, string name)
    {
        var a = RgRaumWahl(d, h); if (name == "rg-raum") { var o = RgOrt(d, h); a = h.Raeume.FirstOrDefault(x => x.Nr == h.RaumBei(o.S.Geschoss, o.S.X, o.S.Y)) ?? a; } return HbWahl(name, name == "rg-raum" ? "Geh zu Raum" : "Raum", [.. h.Raeume.Select(x => h.Plaene.Count > 1 ? $"{x.Name} ({(string.IsNullOrWhiteSpace(h.Plaene[x.Geschoss].LevelName) ? x.Geschoss + 1 + ". Geschoss" : h.Plaene[x.Geschoss].LevelName)})" : x.Name)], h.Raeume.IndexOf(a), i => ProgramRun(RgKey, () => RgRaumGehen(d, h.Raeume[i].Id)), 220);
    }

    void RgLichtTeil(ProgramDocument d, RgProjekt p, RgHaus h, StackPanel l)
    {
        l.Children.Add(H("Sonne", Schrift.Zwischentitel)); l.Children.Add(MtRegler(RgKey, "rg-uhr", "Uhrzeit", p.Uhr, 0, 23.98, v => RgEinstellung(d, "uhr", v.ToString(CultureInfo.InvariantCulture)), Rundgang.UhrText)); var dat = DateOnly.ParseExact(p.Datum, "yyyy-MM-dd", CultureInfo.InvariantCulture); var orte = Rundgang.Orte.Select(o => o.Name).ToList(); if (!orte.Contains(p.Ort)) orte.Insert(0, "Eigene Koordinaten");
        l.Children.Add(new WrapPanel { Children = { RgF("rg-datum", "Datum", dat.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture), v => RgEinstellung(d, "datum", v), 104), HbWahl("rg-ort", "Ort", orte, Math.Max(0, orte.IndexOf(p.Ort)), i => ProgramRun(RgKey, () => RgEinstellung(d, "ort", orte[i])), 150) } }); l.Children.Add(RgF("rg-nord", "Norden in Grad, 0 ist oben", MtText(Math.Round(h.Nord, 1)), v => RgEinstellung(d, "nord", v), 104));
        var s = Rundgang.Sonne(p); var au = Sonnenstand.AufUnter(dat, p.Breite, p.Laenge, p.Zone, p.Sommerzeit); l.Children.Add(P(s.Hoehe > 0 ? $"Sonne {s.Hoehe.ToString("0.0", CultureInfo.GetCultureInfo("de-DE"))}° hoch im {Rundgang.Himmelsrichtung(s.Richtung)}." : "Die Sonne ist unter dem Horizont.").Also(x => x.Name = "rg-sonne")); if (au is { } a) l.Children.Add(P($"Aufgang {Rundgang.UhrText(a.Auf.TotalHours)}, Untergang {Rundgang.UhrText(a.Unter.TotalHours)}.", Muted));
        l.Children.Add(H("Einrichtung", Schrift.Zwischentitel).Also(x => x.Margin = new Thickness(0, Raster.A12, 0, 0))); l.Children.Add(RgRaumListe(d, h, "rg-raum-2")); var r = RgRaumWahl(d, h); var e = p.Raeume.GetValueOrDefault(r.Id) ?? new() { Lampe = r.Lampe }; string[] bo = ["Wie im Grundriss", .. Rundgang.Boeden.Select(b => b.Name)], fa = ["Wie im Grundriss", .. Rundgang.Farben.Select(b => b.Name)]; var fi = Array.FindIndex(Rundgang.Farben, b => b.Farbe == e.Farbe) + 1; if (fi == 0 && e.Farbe.Length > 0) { fa = [.. fa, "Eigene Farbe"]; fi = fa.Length - 1; }
        l.Children.Add(new WrapPanel { Children = { HbWahl("rg-boden", "Boden", bo, Array.FindIndex(Rundgang.Boeden, b => b.Id == e.Boden) + 1, i => ProgramRun(RgKey, () => RgRaumFeld(d, "boden", i == 0 ? "" : Rundgang.Boeden[i - 1].Id)), 130), HbWahl("rg-farbe", "Wandfarbe", fa, fi, i => ProgramRun(RgKey, () => { if (i <= Rundgang.Farben.Length) RgRaumFeld(d, "farbe", i == 0 ? "" : Rundgang.Farben[i - 1].Farbe); }), 130) } });
        l.Children.Add(new WrapPanel { Children = { RgHaken("rg-lampe", "Lampe an", r.Lampe, x => RgRaumFeld(d, "lampe", x ? "1" : "0")), RgHaken("rg-gardinen", "Gardinen", p.Gardinen, x => RgEinstellung(d, "gardinen", x ? "1" : "0")) } });
    }

    void RgKameraTeil(ProgramDocument d, RgProjekt p, RgHaus h, StackPanel l, RgSicht s)
    {
        l.Children.Add(RgKarte(d, p, h)); l.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8), Children = { GeldKnopf("rg-b-punkt", "Hier merken", () => ProgramRun(RgKey, () => RgPunktNeu(d)), "Merkt Ort und Blick"), GeldKnopf("rg-b-play", "Fahrt ansehen", () => ProgramRunFilm(d, h, s)) } }); l.Children.Add(H($"Kamerapunkte ({p.Punkte.Count})", Schrift.Zwischentitel)); var w = RgOrt(d, h).Punkt; for (var i = 0; i < p.Punkte.Count; i++)
        {
            var q = p.Punkte[i]; var u = h.Plaene.Count > 1 && q.Geschoss < h.Plaene.Count ? h.Plaene[q.Geschoss].LevelName ?? "" : $"Blick nach {Rundgang.Himmelsrichtung(q.Blick - h.Nord)}"; l.Children.Add(GtListenZeile("rg-item-" + i, $"{i + 1}. {q.Name}", u, q.Id == w, false, q.Name, () => ProgramRun(RgKey, () => RgPunktGehen(d, q.Id))).Also(x => x.ContextMenu = BueroMenu(RgKey, "rg-item-menu-" + i, () => RgPunktGehen(d, q.Id), ("rg-m-hoch", "Früher", () => RgPunktTun(d, "hoch"), i > 0), ("rg-m-runter", "Später", () => RgPunktTun(d, "runter"), i < p.Punkte.Count - 1), ("rg-m-weg", "Löschen", () => RgPunktTun(d, "weg"), true))));
        }
        if (p.Punkte.FirstOrDefault(q => q.Id == w) is { } g) { l.Children.Add(RgF("rg-p-name", "Name", g.Name, v => RgPunktTun(d, "name", v), 200)); l.Children.Add(new WrapPanel { Children = { GeldKnopf("rg-p-hoch", "Früher", () => ProgramRun(RgKey, () => RgPunktTun(d, "hoch"))), GeldKnopf("rg-p-blick", "Blick neu setzen", () => ProgramRun(RgKey, () => RgPunktTun(d, "blick"))) } }); }
        l.Children.Add(MtRegler(RgKey, "rg-tempo", "Gehtempo", p.Tempo, .2, 3, v => RgEinstellung(d, "tempo", v.ToString(CultureInfo.InvariantCulture)), v => v.ToString("0.0", CultureInfo.GetCultureInfo("de-DE")) + " m/s"));
    }
    /// <summary>Abspielen ohne Neuaufbau der Seite; nur Fehler gehen in die Meldungszeile.</summary>
    void ProgramRunFilm(ProgramDocument d, RgHaus h, RgSicht s) { try { if (!_rgSpielt) h.Fahrt(1); _ = RgAbspielen(d, h, s); } catch (InvalidOperationException e) { ProgramRun(RgKey, () => throw e); } }

    void RgBildTeil(ProgramDocument d, RgProjekt p, StackPanel l, StackPanel r)
    {
        l.Children.Add(HbWahl("rg-fein", "Qualität", ["Vorschau", "Fertig, Bild 1920 × 1200"], _rgFein ? 1 : 0, i => _rgFein = i == 1, 200)); string[] ab = ["Ganze Fahrt", .. p.Punkte.Skip(1).Select((q, i) => $"{p.Punkte[i].Name} bis {q.Name}")]; if (p.Punkte.Count > 1) l.Children.Add(HbWahl("rg-teil", "Video", ab, Math.Clamp(_rgTeil.GetValueOrDefault(d.Id), 0, ab.Length - 1), i => _rgTeil[d.Id] = i, 200));
        if (DdFortschritt(RgKey, "rg") is { } x) l.Children.Add(x); else l.Children.Add(new WrapPanel { Children = { DdBlenderDa ? GeldKnopf("rg-b-rechnen", "Bild rechnen", () => ProgramRun(RgKey, () => _ = RgBildRechnen(d)), "F5") : new Control(), p.Punkte.Count > 1 ? GeldKnopf("rg-b-vorschau", "Vorschau-Video", () => ProgramRun(RgKey, () => _ = RgVideoRechnen(d, false)), "Ohne Blender, 1280 × 720") : new Control(), DdBlenderDa && p.Punkte.Count > 1 ? GeldKnopf("rg-b-film", "Video mit Blender", () => ProgramRun(RgKey, () => _ = RgVideoRechnen(d, true)), "Fotoreal, 1280 × 720") : new Control() } });
        if (!DdBlenderDa) l.Children.Add(P(DdOhneBlender, K4Warn)); else l.Children.Add(P("Blender rechnet den Blick aus dem Rundgang. Ein Video hat 24 Bilder je Sekunde und braucht mehrere Sekunden je Bild. Beginne mit einem Abschnitt.", Muted)); if (_rgVideo.GetValueOrDefault(d.Id) is { } v && File.Exists(v)) l.Children.Add(GtZeile("rg-video-da", "Video ist fertig. Speichern über „Exportieren“.", true));
        if (_rgFoto.GetValueOrDefault(d.Id) is { } q && BibBitmap(q) is { } b) { var im = new Image { Name = "rg-foto-bild", Source = b, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, MaxHeight = 680, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(im, "Bild des Raums"); r.Children.Add(im); } else r.Children.Add(P("Noch kein Bild gerechnet.", Muted));
    }

    Control RgProperties(ProgramDocument d)
    {
        var p = RgProjektVon(d); var sp = new StackPanel { Spacing = 6 }; sp.Children.Add(H("Rundgang", Schrift.Zwischentitel)); sp.Children.Add(RgF("rg-e-name", "Name", p.Name, v => RgEinstellung(d, "name", v), 220)); sp.Children.Add(RgF("rg-e-auge", "Augenhöhe in m", MtText(p.Auge), v => RgEinstellung(d, "auge", v), 110)); sp.Children.Add(H("Standort", Schrift.Zwischentitel)); sp.Children.Add(new WrapPanel { Children = { RgF("rg-e-breite", "Breite in Grad", MtText(p.Breite), v => RgEinstellung(d, "breite", v), 104), RgF("rg-e-laenge", "Länge in Grad", MtText(p.Laenge), v => RgEinstellung(d, "laenge", v), 104) } });
        sp.Children.Add(RgF("rg-e-zone", "Zeitzone, Stunden zu UTC", MtText(p.Zone), v => RgEinstellung(d, "zone", v), 104)); sp.Children.Add(RgHaken("rg-e-sommer", "Sommerzeit der EU", p.Sommerzeit, x => RgEinstellung(d, "sommerzeit", x ? "1" : "0"))); sp.Children.Add(P(Sonnenstand.Quelle, Muted)); return sp;
    }
}
