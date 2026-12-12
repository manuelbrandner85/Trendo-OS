using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Fensterlauf;
using Trendo.Core.Entwickeln.Desktop;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a: Zeichenfläche über dem echten Fensterinhalt. Klick wählt, Ziehen schiebt mit Hilfslinien, die Ecke ändert die Größe, alles auch mit der Tastatur.</summary>
public sealed class PaZeichner : Panel
{
    static readonly IBrush Gold = new ImmutableSolidColorBrush(Color.Parse("#D4A017")), Linie = new ImmutableSolidColorBrush(Color.Parse("#E11D74"));
    readonly PaFenster _f; readonly List<string> _wahl; readonly Canvas _auf = new(); Rect? _zug; (int? X, int? Y) _linien; Point _start; bool _eck, _zieht; PaElement? _e;
    public Action<string, bool>? Waehlt; public Action<IReadOnlyList<(string Id, int X, int Y, int B, int H)>>? Aendert; public Action? Loescht;

    public PaZeichner(PaFenster f, Flaeche inhalt, List<string> wahl)
    {
        (_f, _wahl) = (f, wahl); Width = f.B; Height = f.H; Focusable = true; ClipToBounds = false; Background = Brushes.Transparent; inhalt.IsHitTestVisible = false; KeyboardNavigation.SetTabNavigation(inhalt, KeyboardNavigationMode.None); _auf.IsHitTestVisible = false; Children.Add(inhalt); Children.Add(_auf); Malen();
    }
    static Rect R(PaElement e) => new(e.X, e.Y, e.B, e.H);
    PaElement? Bei(Point p) => _f.Elemente.LastOrDefault(e => e.Art != "rahmen" && R(e).Contains(p)) ?? _f.Elemente.LastOrDefault(e => R(e).Contains(p));
    PaElement? Eins => _wahl.Count == 1 ? _f.Elemente.FirstOrDefault(e => e.Id == _wahl[0]) : null;

    void Malen()
    {
        _auf.Children.Clear(); void K(Rect r, IBrush farbe, double dick, IBrush? fuell = null) { var b = new Border { BorderBrush = farbe, BorderThickness = new Thickness(dick), Background = fuell, Width = r.Width, Height = r.Height }; Canvas.SetLeft(b, r.X); Canvas.SetTop(b, r.Y); _auf.Children.Add(b); }
        foreach (var e in _f.Elemente.Where(e => _wahl.Contains(e.Id))) { var r = _zug is { } z && e == _e ? z : R(e); K(r.Inflate(2), Gold, 2); if (_wahl.Count == 1) K(new Rect(r.Right - 4, r.Bottom - 4, 12, 12), Brushes.White, 1, Gold); }
        if (_zug is not null) { if (_linien.X is { } x) K(new Rect(x, 0, 1, _f.H), Linie, 1); if (_linien.Y is { } y) K(new Rect(0, y, _f.B, 1), Linie, 1); }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e); var p = e.GetPosition(this); Focus(); e.Handled = true; if (Eins is { } s && new Rect(s.X + s.B - 8, s.Y + s.H - 8, 24, 24).Contains(p) && !e.KeyModifiers.HasFlag(KeyModifiers.Control)) { (_e, _eck, _start, _zieht) = (s, true, p, true); e.Pointer.Capture(this); return; }
        var t = Bei(p); if (t is null || e.KeyModifiers.HasFlag(KeyModifiers.Control)) { Waehlt?.Invoke(t?.Id ?? "", t is not null); return; } if (!_wahl.Contains(t.Id)) { _wahl.Clear(); _wahl.Add(t.Id); Malen(); } (_e, _eck, _start, _zieht) = (t, false, p, true); e.Pointer.Capture(this);
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e); if (!_zieht || _e is null) return; var d = e.GetPosition(this) - _start; if (_zug is null && Math.Abs(d.X) + Math.Abs(d.Y) < 4) return; var andere = _f.Elemente.Where(x => !_wahl.Contains(x.Id)).ToList(); var ax = andere.Select(x => (x.X, x.X + x.B)); var ay = andere.Select(x => (x.Y, x.Y + x.H));
        if (_eck) { var (r, lx) = Desktopbuch.Einrasten(_e.X + _e.B + d.X, 0, ax, _f.B); var (u, ly) = Desktopbuch.Einrasten(_e.Y + _e.H + d.Y, 0, ay, _f.H); _zug = new Rect(_e.X, _e.Y, Math.Clamp(r - _e.X, 16, _f.B - _e.X), Math.Clamp(u - _e.Y, 16, _f.H - _e.Y)); _linien = (lx, ly); }
        else { var (x, lx) = Desktopbuch.Einrasten(_e.X + d.X, _e.B, ax, _f.B); var (y, ly) = Desktopbuch.Einrasten(_e.Y + d.Y, _e.H, ay, _f.H); _zug = new Rect(Math.Clamp(x, 0, Math.Max(0, _f.B - _e.B)), Math.Clamp(y, 0, Math.Max(0, _f.H - _e.H)), _e.B, _e.H); _linien = (lx, ly); } Malen();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e); if (!_zieht || _e is not { } t) return; _zieht = false; e.Pointer.Capture(null); e.Handled = true; if (_zug is not { } z) { Waehlt?.Invoke(t.Id, false); return; } _zug = null; if (_eck) { Aendert?.Invoke([(t.Id, t.X, t.Y, (int)z.Width, (int)z.Height)]); return; }
        Schieben((int)z.X - t.X, (int)z.Y - t.Y);
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); if (_zieht) { _zieht = false; _zug = null; Malen(); } }
    void Schieben(int dx, int dy) { var l = _f.Elemente.Where(x => _wahl.Contains(x.Id)).ToList(); if (l.Count == 0) return; dx = Math.Max(dx, -l.Min(x => x.X)); dy = Math.Max(dy, -l.Min(x => x.Y)); Aendert?.Invoke([.. l.Select(x => (x.Id, Math.Min(x.X + dx, _f.B - 8), Math.Min(x.Y + dy, _f.H - 8), x.B, x.H))]); }
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e); if (e.Handled) return; var n = e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? 1 : 8; var (x, y) = e.Key switch { Key.Left => (-n, 0), Key.Right => (n, 0), Key.Up => (0, -n), Key.Down => (0, n), _ => (0, 0) };
        if ((x, y) != (0, 0) && _wahl.Count > 0) { e.Handled = true; if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) Aendert?.Invoke([.. _f.Elemente.Where(v => _wahl.Contains(v.Id)).Select(v => (v.Id, v.X, v.Y, Math.Clamp(v.B + x, 8, 1920), Math.Clamp(v.H + y, 8, 1200)))]); else Schieben(x, y); }
        else if (e.Key == Key.Delete && _wahl.Count > 0) { e.Handled = true; Loescht?.Invoke(); }
        else if (e.Key is Key.PageDown or Key.PageUp && _f.Elemente.Count > 0) { e.Handled = true; var i = _f.Elemente.FindIndex(v => _wahl.Count > 0 && v.Id == _wahl[^1]); var z = _f.Elemente.Count; Waehlt?.Invoke(_f.Elemente[((e.Key == Key.PageDown ? i + 1 : i < 0 ? z - 1 : i - 1) + z) % z].Id, false); }
    }
}

/// <summary>T-0825a: Ansichten von „Desktop-Programme“.</summary>
public partial class MainWindow
{
    Control PaFeld(string n, string label, string wert, Action<string> set, double w = 130) => GeldBeschriftet(label, GeldFeld(DesktopappKey, n, wert, label, set, w));
    static int PaZahl(string t, int min, int max) => int.TryParse(t.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var z) && z >= min && z <= max ? z : throw new ArgumentException($"Schreib eine ganze Zahl von {min} bis {max}.");

    Control PaWorkspace(ProgramDocument d)
    {
        var b = PaBuchVon(d); var root = new FuellStapel { Dehnt = b.Ansicht is not ("regeln" or "vorschau" or "code" or "pruefung" or "programm"), Name = "pa-work", [WorkSurface.KindProperty] = "Fenster-Designer mit Elementen, Eigenschaften und Hilfslinien, Verhalten als Wenn und Dann, Vorschau, Code und Prüfung (wie Visual Studio, Qt Designer, Lazarus)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(DesktopappKey, "pa", Desktopbuch.Ansichten, b.Ansicht, a => PaZeige(d, a)));
        if (EwFremd(d, DesktopappKey, "pa", "unter „Code“") is { } fremd) root.Children.Add(fremd); if (DdFortschritt(DesktopappKey, "pa") is { } fort) root.Children.Add(fort);
        try { root.Children.Add(b.Ansicht switch { "regeln" => PaRegelSicht(d, b), "vorschau" => PaVorschauSicht(d, b), "code" => PaCodeSicht(d, b), "pruefung" => PaPruefSicht(d, b), "programm" => PaProgrammSicht(d, b), _ => PaEntwurfSicht(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException or FormatException) { root.Children.Add(HausZeile(e.Message, K4Bad, "pa-fehler")); }
        return root;
    }

    // ---------------- Entwurf ----------------

    /// <summary>Dieselben Bausteine wie im fertigen Programm. Regeln kommen nur in der Vorschau dazu. Eigener Code läuft hier nie.</summary>
    static Programmlauf PaLauf(PaBuch b, bool regeln)
    {
        var p = new Programmlauf(b.Name, b.Akzent, Desktopbuch.AkzentSchrift(b.Akzent), null) { Vorschau = (_, _) => { } };
        foreach (var f in b.Fenster) { var x = p.Neu(f.Id, f.Titel, f.B, f.H, f.MinB, f.MinH); foreach (var m in f.Menue) x.Menue(m.Id, m.Gruppe, m.Text, m.Taste); foreach (var e in f.Elemente) x.Dazu(e.Art, e.Id, e.Text, e.X, e.Y, e.B, e.H, e.Anker, e.Name, e.Hinweis, e.Taste, e.Schrift, e.Stark, e.Farbe, [.. e.Eintraege], e.Merken); if (regeln) x.Fertig(); }
        if (regeln) foreach (var r in b.Regeln.Where(r => r.Dann.Count > 0)) p.Wenn(r.Element, r.Ereignis, () => r.Bedingung.Length == 0 || p.Gilt(r.Links, r.Bedingung, r.Rechts), async () => { foreach (var s in r.Dann) if (s.Tat == "code") p.Vorschau!("meldung", "Eigener Code läuft erst im gestarteten Programm."); else if (!await p.Tun(s.Tat, s.Ziel, s.Wert)) return; });
        return p;
    }
    static Control PaRahmen(PaBuch b, string titel, Control inhalt, double breite, double hoehe)
    {
        var dunkel = b.Thema == "dunkel"; var leiste = new Border { Background = new ImmutableSolidColorBrush(Color.Parse(dunkel ? "#2B2B2B" : "#E5E7EB")), Padding = new Thickness(10, 5), Child = new TextBlock { Text = titel, FontSize = 12, Foreground = new ImmutableSolidColorBrush(Color.Parse(dunkel ? "#FFFFFF" : "#111111")) } }; DockPanel.SetDock(leiste, Avalonia.Controls.Dock.Top);
        var platz = new Border { Width = breite, Height = hoehe, Background = new ImmutableSolidColorBrush(Color.Parse(dunkel ? "#202020" : "#FFFFFF")), Child = inhalt }; var aussen = new Border { BorderBrush = new ImmutableSolidColorBrush(Color.Parse("#6B7280")), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = new DockPanel { Children = { leiste, platz } } }; aussen.SetValue(SimpleWords.EigenesProperty, true);
        return new Viewbox { StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left, Child = new ThemeVariantScope { RequestedThemeVariant = dunkel ? ThemeVariant.Dark : ThemeVariant.Light, Child = aussen } };
    }

    Control PaEntwurfSicht(ProgramDocument d, PaBuch b)
    {
        var f = Desktopbuch.F(b); var wahl = PaWahl(d, b); var z = new PaZeichner(f, PaLauf(b, false).Fenster[f.Id], [.. wahl]) { Name = "pa-flaeche" }; AutomationProperties.SetName(z, "Fenster zeichnen. Bild auf und ab wählt, Pfeile schieben."); void Los(Action a) { ProgramRun(DesktopappKey, a); UiThread.Post(() => this.GetVisualDescendants().OfType<PaZeichner>().FirstOrDefault()?.Focus()); }
        z.Waehlt = (id, dazu) => Los(() => PaWaehle(d, id, dazu)); z.Loescht = () => Los(() => PaWeg(d)); z.Aendert = l => Los(() => { var ids = l.Select(v => v.Id).ToList(); if (!ids.ToHashSet().SetEquals(PaWahl(d, PaBuchVon(d)))) _paWahl[d.Id] = ids; var aktiv = _paWahl.TryGetValue(d.Id, out var w0) && w0.Count > 0 && ids.Contains(w0[^1]) ? w0[^1] : ids[^1]; PaTun(d, "Verschoben", x => { x.AktivTeil = aktiv; foreach (var (id, px, py, w, h) in l) { var e = Desktopbuch.F(x).Elemente.First(v => v.Id == id); (e.X, e.Y, e.B, e.H) = (px, py, w, h); } }); });
        var kiste = new ListBox { Name = "pa-kiste", ItemsSource = Desktopbuch.Arten.Select(a => a.Name).ToList(), SelectedIndex = 0, FontSize = Schrift.Text }; AutomationProperties.SetName(kiste, "Elemente. Enter setzt ein, Ziehen legt ab");
        kiste.KeyDown += (_, e) => { if (e.Key == Key.Enter && kiste.SelectedIndex >= 0) { e.Handled = true; Los(() => PaNeu(d, Desktopbuch.Arten[kiste.SelectedIndex].Id)); } };
        // Loslassen über dem Fenster legt das Element dort ab, Loslassen in der Liste setzt es unter die vorhandenen
        var griff = -1; kiste.AddHandler(PointerPressedEvent, (_, e) => { griff = (e.Source as Visual)?.FindAncestorOfType<ListBoxItem>(true) is { } i ? kiste.IndexFromContainer(i) : -1; if (griff >= 0) { kiste.SelectedIndex = griff; kiste.Cursor = new Cursor(StandardCursorType.DragCopy); e.Pointer.Capture(kiste); e.Handled = true; } }, RoutingStrategies.Tunnel);
        kiste.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            if (griff < 0) return; var a = Desktopbuch.Arten[griff]; griff = -1; kiste.Cursor = Cursor.Default; e.Pointer.Capture(null); e.Handled = true; var p = e.GetPosition(z); if (new Rect(z.Bounds.Size).Contains(p)) { int L(double v, int ganz) => Math.Clamp((int)(Math.Round(v / 8) * 8), 0, Math.Max(0, ganz)); Los(() => PaNeu(d, a.Id, L(p.X, f.B - a.B), L(p.Y, f.H - a.H))); }
            else if (new Rect(kiste.Bounds.Size).Contains(e.GetPosition(kiste))) Los(() => PaNeu(d, a.Id));
        }, RoutingStrategies.Tunnel);
        var links = BgS(H("Elemente"), kiste, P("In das Fenster ziehen oder anklicken")); var mitte = BgS(PaRahmen(b, f.Titel, z, f.B, f.H));
        if (f.Menue.Count > 0) mitte.Children.Insert(0, P("Menü: " + string.Join(", ", f.Menue.GroupBy(m => m.Gruppe).Select(g => $"{g.Key} ({string.Join(", ", g.Select(m => m.Text))})")))); if (b.Fenster.Count > 1) mitte.Children.Insert(0, SkWahl(DesktopappKey, "pa-fensterwahl", "Fenster", [.. b.Fenster.Select(x => (x.Id, x.Titel.Length > 0 ? x.Titel : x.Id))], f.Id, t => PaTun(d, "Fenster gewählt", x => (x.AktivSchritt, x.AktivTeil) = (t, "")), 220));
        Control rechts = wahl.Count > 1 ? BgS(H($"{wahl.Count} Elemente gewählt"), P("Unter „Ausrichten“ bringst du sie auf eine Linie. Das zuerst gewählte gibt den Ton an.", null, Schrift.Text), SkWahl(DesktopappKey, "pa-richten", "Ausrichten", [("", "Wähl aus …"), .. Desktopbuch.Richten], "", t => { if (t.Length > 0) PaTun(d, "Ausgerichtet", x => Desktopbuch.Ausrichten(x, wahl, t)); }, 230)) : wahl.Count == 1 ? PaElementSicht(d, b, f.Elemente.First(e => e.Id == wahl[0])) : f.Menue.FirstOrDefault(m => m.Id == b.AktivTeil) is { } mp ? PaMenueSicht(d, b, mp) : PaFensterSicht(d, b, f);
        return SkSpalten("184,12,*,12,312", GeldKarte(links), GeldKarte(mitte), GeldKarte(rechts));
    }

    Control PaElementSicht(ProgramDocument d, PaBuch b, PaElement e)
    {
        void T(string n, Action<PaElement> f) => PaTun(d, n, x => f(PaE(x))); Control Z(string n, string label, int wert, int min, int max, Action<PaElement, int> f) => PaFeld(n, label, SkT(wert), t => { var v = PaZahl(t, min, max); T(label, x => f(x, v)); }, 56);
        var i = Desktopbuch.F(b).Elemente.IndexOf(e); var r = BgS(H(Desktopbuch.Art(e).Name)); if (e.Art is not ("bild" or "rahmen" or "liste" or "auswahl")) r.Children.Add(PaFeld("pa-e-text", e.Art is "feld" or "textfeld" ? "Inhalt am Anfang" : "Text", e.Text, t => T("Text", x => x.Text = t), 240)); if (e.Art != "rahmen") r.Children.Add(PaFeld("pa-e-name", "Beschriftung für Bildschirmleser", e.Name, t => T("Beschriftung", x => x.Name = t.Trim()), 240));
        if (e.Art is "feld" or "textfeld") r.Children.Add(PaFeld("pa-e-hinweis", "Hinweis im leeren Feld", e.Hinweis, t => T("Hinweis", x => x.Hinweis = t.Trim()), 240)); if (e.Art is "auswahl" or "liste") r.Children.Add(EwText(d, "pa-e-eintraege", "Einträge, einer je Zeile", string.Join("\n", e.Eintraege), (o, t) => o["fenster"]![PaBuchVon(d).Fenster.FindIndex(x => x.Id == Desktopbuch.F(b).Id)]!["elemente"]![i]!["eintraege"] = new System.Text.Json.Nodes.JsonArray([.. t.Split('\n').Where(z => z.Trim().Length > 0).Take(200).Select(z => (System.Text.Json.Nodes.JsonNode?)(z.Length > 200 ? z[..200] : z).Trim())]), 80, 20_000));
        if (e.Art == "knopf") r.Children.Add(PaFeld("pa-e-taste", "Taste, zum Beispiel Strg+S", e.Taste, t => T("Taste", x => x.Taste = t.Trim()), 150)); r.Children.Add(BgR(Z("pa-e-x", "Links", e.X, 0, 1920, (x, v) => x.X = v), Z("pa-e-y", "Oben", e.Y, 0, 1200, (x, v) => x.Y = v), Z("pa-e-b", "Breite", e.B, 8, 1920, (x, v) => x.B = v), Z("pa-e-h", "Höhe", e.H, 8, 1200, (x, v) => x.H = v)));
        var anker = BgR(); foreach (var (c, n) in new[] { ('l', "links"), ('r', "rechts"), ('o', "oben"), ('u', "unten") }) anker.Children.Add(SkHaken("pa-e-anker-" + c, n, e.Anker.Contains(c), an => ProgramRun(DesktopappKey, () => T("Anker", x => x.Anker = string.Concat("lrou".Where(k => k == c ? an : x.Anker.Contains(k))))))); r.Children.Add(GeldBeschriftet("Hält Abstand zum Rand", anker));
        if (e.Art is not ("bild" or "rahmen")) { var z = BgR(Z("pa-e-schrift", "Schrift", e.Schrift, 12, 72, (x, v) => x.Schrift = v)); if (e.Art == "text") z.Children.Add(PaFeld("pa-e-farbe", "Farbe wie #B91C1C", e.Farbe, t => T("Farbe", x => x.Farbe = t.Trim()), 110)); r.Children.Add(z); if (e.Art is "knopf" or "text") r.Children.Add(SkHaken("pa-e-stark", e.Art == "knopf" ? "Hauptknopf in Farbe" : "Fett", e.Stark, an => ProgramRun(DesktopappKey, () => T("Hervorheben", x => x.Stark = an)))); }
        if (e.Art is "feld" or "textfeld" or "haken" or "auswahl" or "liste") r.Children.Add(SkHaken("pa-e-merken", "Wert bis zum nächsten Start merken", e.Merken, an => ProgramRun(DesktopappKey, () => T("Merken", x => x.Merken = an))));
        r.Children.Add(BgR(PaFeld("pa-e-tab", "Tab-Reihenfolge", SkT(i + 1), t => { var n = PaZahl(t, 1, Desktopbuch.F(b).Elemente.Count); PaTun(d, "Tab-Reihenfolge", x => { var l = Desktopbuch.F(x).Elemente; var v = PaE(x); l.Remove(v); l.Insert(n - 1, v); }); }, 80), GeldKnopf("pa-e-weg", "Entfernen", () => ProgramRun(DesktopappKey, () => PaWeg(d))))); r.Children.Add(P($"In Regeln heißt es {{{e.Id}}}.")); foreach (var p in Desktopbuch.Pruefen(b).Where(p => p.Teil == e.Id).Take(3)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return r;
    }
    Control PaFensterSicht(ProgramDocument d, PaBuch b, PaFenster f)
    {
        void T(string n, Action<PaFenster> g) => PaTun(d, n, x => g(Desktopbuch.F(x))); Control Z(string n, string label, int wert, int min, int max, Action<PaFenster, int> g) => PaFeld(n, label, SkT(wert), t => { var v = PaZahl(t, min, max); T(label, x => g(x, v)); }, 90);
        var r = BgS(H("Fenster"), PaFeld("pa-f-titel", "Titel", f.Titel, t => T("Titel", x => x.Titel = t.Trim()), 240), BgR(Z("pa-f-b", "Breite", f.B, 200, 1920, (x, v) => x.B = v), Z("pa-f-h", "Höhe", f.H, 120, 1200, (x, v) => x.H = v)), BgR(Z("pa-f-minb", "Kleinste Breite", f.MinB, 100, 1920, (x, v) => x.MinB = v), Z("pa-f-minh", "Kleinste Höhe", f.MinH, 60, 1200, (x, v) => x.MinH = v)), H("Menü"));
        if (f.Menue.Count > 0) r.Children.Add(SkListe(DesktopappKey, "pa-menues", "Menüpunkte", [.. f.Menue.Select(m => (m.Id, m.Text, m.Gruppe + (m.Taste.Length > 0 ? ", " + m.Taste : "")))], "", id => PaTun(d, "Menüpunkt gewählt", x => x.AktivTeil = id), 240)); r.Children.Add(BgR(GeldKnopf("pa-b-menue", "Menüpunkt dazu", () => ProgramRun(DesktopappKey, () => PaMenueNeu(d))), GeldKnopf("pa-b-fenster", "Fenster dazu", () => ProgramRun(DesktopappKey, () => PaFensterNeu(d))))); foreach (var p in Desktopbuch.Pruefen(b).Where(p => p.Fenster == f.Id && p.Teil.Length == 0).Take(3)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return r;
    }
    Control PaMenueSicht(ProgramDocument d, PaBuch b, PaMenue m)
    {
        void T(string n, Action<PaMenue> f) => PaTun(d, n, x => f(PaM(x))); var r = BgS(H("Menüpunkt"), PaFeld("pa-m-gruppe", "Menü, zum Beispiel Datei", m.Gruppe, t => T("Menü", x => x.Gruppe = t.Trim()), 240), PaFeld("pa-m-text", "Text", m.Text, t => T("Text", x => x.Text = t.Trim()), 240), PaFeld("pa-m-taste", "Taste, zum Beispiel Strg+S", m.Taste, t => T("Taste", x => x.Taste = t.Trim()), 150), BgR(GeldKnopf("pa-m-weg", "Entfernen", () => ProgramRun(DesktopappKey, () => PaWeg(d))), GeldKnopf("pa-m-zurueck", "Zum Fenster", () => ProgramRun(DesktopappKey, () => PaWaehle(d, ""))))); foreach (var p in Desktopbuch.Pruefen(b).Where(p => p.Teil == m.Id).Take(3)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return r;
    }

    // ---------------- Verhalten ----------------

    Control PaRegelSicht(ProgramDocument d, PaBuch b)
    {
        var x = b.Regeln.FirstOrDefault(r => r.Id == b.AktivFall); var aus = Desktopbuch.Ausloeser(b); var l = BgS(H("Regeln")); if (b.Regeln.Count == 0) l.Children.Add(P("Noch keine. Eine Regel sagt, was beim Klicken passiert.", null, Schrift.Text)); else l.Children.Add(SkListe(DesktopappKey, "pa-regeln", "Regeln", [.. b.Regeln.Select(r => (r.Id, aus.FirstOrDefault(a => a.Id == r.Element).Name ?? "Auslöser fehlt", string.Join(", ", r.Dann.Select(s => Desktopbuch.Tat(s.Tat).Name))))], x?.Id ?? "", id => PaTun(d, "Regel gewählt", y => y.AktivFall = id), 440));
        l.Children.Add(BgR(GeldKnopf("pa-b-regel", "Regel dazu", () => ProgramRun(DesktopappKey, () => PaRegelNeu(d))))); if (x is null) return SkSpalten("290,12,*", GeldKarte(l), GeldKarte(P("Wähl links eine Regel oder leg eine an.", null, Schrift.Text)));
        void T(string n, Action<PaRegel> f) => PaTun(d, n, y => f(PaR(y))); static IReadOnlyList<(string, string)> Mit(IEnumerable<(string Id, string Name)> z, string wert) { var m = z.ToList(); if (m.All(v => v.Id != wert)) m.Insert(0, (wert, "Bitte wählen …")); return m; }
        var a = aus.FirstOrDefault(v => v.Id == x.Element); var r = BgS(H("Wenn"), BgR(SkWahl(DesktopappKey, "pa-r-element", "Womit?", Mit(aus.Select(v => (v.Id, v.Name)), x.Element), x.Element, t => T("Auslöser", y => { y.Element = t; var e = aus.First(v => v.Id == t).Ereignisse; if (!e.Contains(y.Ereignis)) y.Ereignis = e[0]; }), 260), SkWahl(DesktopappKey, "pa-r-ereignis", "Was passiert?", Mit(Desktopbuch.Ereignisse.Where(v => a.Ereignisse?.Contains(v.Id) == true), x.Ereignis), x.Ereignis, t => T("Ereignis", y => y.Ereignis = t), 200)));
        var und = BgR(SkWahl(DesktopappKey, "pa-r-bedingung", "Nur wenn", [.. Desktopbuch.Bedingungen.Select(v => (v.Id, v.Id.Length == 0 ? "immer" : "ein Wert " + v.Name))], x.Bedingung, t => T("Bedingung", y => { y.Bedingung = t; if (t.Length > 0 && y.Links.Length == 0) y.Links = "{" + (Desktopbuch.Alle(b).FirstOrDefault(e => e.Art is "feld" or "textfeld" or "liste" or "auswahl")?.Id ?? y.Element) + "}"; }), 220)); if (x.Bedingung.Length > 0) { und.Children.Add(PaFeld("pa-r-links", "Welcher Wert?", x.Links, t => T("Bedingung", y => y.Links = t), 170)); if (x.Bedingung is not ("leer" or "gefuellt" or "zahl")) und.Children.Add(PaFeld("pa-r-rechts", "Verglichen mit", x.Rechts, t => T("Bedingung", y => y.Rechts = t), 170)); } r.Children.Add(und); r.Children.Add(H("Dann"));
        for (var i = 0; i < x.Dann.Count; i++)
        {
            var n = i; var s = x.Dann[i]; var t0 = Desktopbuch.Tat(s.Tat); var ziele = t0.Ziele == "fenster" ? b.Fenster.Select(f => (f.Id, f.Titel)) : Desktopbuch.Alle(b).Where(e => Desktopbuch.ZielOk(b, t0, e.Id)).Select(e => (e.Id, Desktopbuch.Titel(e)));
            var z = BgR(SkWahl(DesktopappKey, $"pa-s{n}-tat", $"Schritt {n + 1}", [.. Desktopbuch.Taten.Select(v => (v.Id, v.Name))], s.Tat, t => T("Schritt", y => { var v = y.Dann[n]; v.Tat = t; if (!Desktopbuch.ZielOk(b, Desktopbuch.Tat(t), v.Ziel) || Desktopbuch.Tat(t).Ziele.Length == 0) v.Ziel = Desktopbuch.Tat(t).Ziele is { Length: > 0 } ? (Desktopbuch.Tat(t).Ziele == "fenster" ? b.Fenster[^1].Id : Desktopbuch.Alle(b).FirstOrDefault(e => Desktopbuch.ZielOk(b, Desktopbuch.Tat(t), e.Id))?.Id ?? "") : ""; if (t == "code") v.Wert = Desktopbuch.MethodenIn(b.Code).FirstOrDefault() ?? ""; }), 240));
            if (t0.Ziele.Length > 0) z.Children.Add(SkWahl(DesktopappKey, $"pa-s{n}-ziel", "Wo?", Mit(ziele, s.Ziel), s.Ziel, t => T("Ziel", y => y.Dann[n].Ziel = t), 230)); if (t0.Wert.Length > 0) z.Children.Add(PaFeld($"pa-s{n}-wert", t0.Wert, s.Wert, t => T("Wert", y => y.Dann[n].Wert = t), 240)); var weg = GeldKnopf($"pa-s{n}-weg", "Weg", () => ProgramRun(DesktopappKey, () => T("Schritt entfernt", y => y.Dann.RemoveAt(n)))); AutomationProperties.SetName(weg, $"Schritt {n + 1} entfernen"); weg.VerticalAlignment = VerticalAlignment.Bottom; z.Children.Add(weg); r.Children.Add(z);
        }
        if (x.Dann.Count < 10) r.Children.Add(BgR(GeldKnopf("pa-b-schritt", "Schritt dazu", () => ProgramRun(DesktopappKey, () => T("Schritt dazu", y => y.Dann.Add(new() { Wert = "Fertig" })))), GeldKnopf("pa-b-regel-weg", "Regel entfernen", () => ProgramRun(DesktopappKey, () => PaTun(d, "Regel entfernt", y => { y.Regeln.Remove(PaR(y)); y.AktivFall = ""; }))))); else r.Children.Add(BgR(GeldKnopf("pa-b-regel-weg", "Regel entfernen", () => ProgramRun(DesktopappKey, () => PaTun(d, "Regel entfernt", y => { y.Regeln.Remove(PaR(y)); y.AktivFall = ""; })))));
        r.Children.Add(P("Werte zum Einsetzen: " + string.Join(", ", Desktopbuch.Alle(b).Where(e => e.Art is not ("rahmen" or "knopf")).Take(10).Select(e => "{" + e.Id + "}").Append("{datum}").Append("{uhrzeit}")))); foreach (var p in Desktopbuch.Pruefen(b).Where(p => p.Ansicht == "regeln" && p.Teil == x.Id).Take(4)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return SkSpalten("290,12,*", GeldKarte(l), GeldKarte(r));
    }

    // ---------------- Vorschau ----------------

    Control PaVorschauSicht(ProgramDocument d, PaBuch b)
    {
        var stempel = PaStempel(b); if (!_paSchau.TryGetValue(d.Id, out var s) || s.Fuer != stempel) { _paSchau[d.Id] = s = new PaSchau { Fuer = stempel, Lauf = PaLauf(b, true), Fenster = b.Fenster[0].Id }; s.Lauf.Melde(s.Fenster, "start"); } var platz = new ContentControl { Name = "pa-schau" }; var text = new TextBlock { Name = "pa-schau-meldung", TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text };
        void Zeigen()
        {
            var f = b.Fenster.First(x => x.Id == s.Fenster); var g = s.Lauf.Fenster[f.Id].Ganz; switch (g.Parent) { case ContentControl c: c.Content = null; break; case Border r: r.Child = null; break; } var (w, h) = s.Groesse switch { "klein" => (f.MinB, f.MinH), "gross" => (Math.Min(1920, f.B * 3 / 2), Math.Min(1200, f.H * 3 / 2)), _ => (f.B, f.H) }; var mantel = new ContentControl { Content = g, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Focusable = false }; s.Lauf.Tasten(mantel, f.Id); platz.Content = PaRahmen(b, f.Titel, mantel, w, f.Menue.Count > 0 ? h + 32 : h); text.Text = s.Meldung;
        }
        s.Lauf.Vorschau = (was, t) => { if (was == "meldung") s.Meldung = t; else if (was == "fenster") { s.Fenster = t; s.Meldung = ""; s.Lauf.Melde(t, "start"); } else if (s.Fenster == t) { s.Fenster = b.Fenster[0].Id; s.Meldung = t == b.Fenster[0].Id ? "Hier würde sich das Programm schließen." : ""; } if (was == "meldung") text.Text = t; else Zeigen(); }; Zeigen();
        var oben = BgR(SkWahl(DesktopappKey, "pa-schau-groesse", "Fenstergröße", [("entwurf", "Wie gezeichnet"), ("klein", "So klein wie erlaubt"), ("gross", "Anderthalbmal so groß")], s.Groesse, t => s.Groesse = t, 210), GeldKnopf("pa-b-neustart", "Von vorn", () => ProgramRun(DesktopappKey, () => _paSchau.Remove(d.Id))), GeldKnopf("pa-b-starten", "Bauen und starten", () => ProgramRun(DesktopappKey, () => _ = PaStarten(d)))); return GeldKarte(BgS(oben, platz, text, P("Die Vorschau merkt sich nichts auf dem PC. Dateien und eigener Code gehen erst im gestarteten Programm.")));
    }

    // ---------------- Code, Prüfen, Programm ----------------

    Control PaCodeSicht(ProgramDocument d, PaBuch b)
    {
        // Eigener Code ist immer lesbar, auch bevor jemand einem fremden Programm vertraut
        var f = Desktopbuch.Pruefen(b).FirstOrDefault(x => x.Fehler); var l = f is null ? DesktopCode.Dateien(b) : []; if (f is not null && Desktopbuch.EigenerCode(b)) l[DesktopCode.Eigenes] = b.Code; var links = BgS(H("Dateien")); if (l.Count > 0) links.Children.Add(SkListe(DesktopappKey, "pa-dateien", "Dateien", [.. l.Select(x => (x.Key, x.Key, $"{x.Value.Count(c => c == '\n')} Zeilen"))], l.ContainsKey(b.AktivDatei) ? b.AktivDatei : "", id => PaTun(d, "Datei gewählt", x => x.AktivDatei = id), 420)); if (!Desktopbuch.EigenerCode(b)) links.Children.Add(BgR(GeldKnopf("pa-b-code", "Eigenen Code anlegen", () => ProgramRun(DesktopappKey, () => PaCodeNeu(d)))));
        var r = BgS(); if (f is not null) r.Children.Add(HausZeile("Noch nicht fertig: " + f.Text, K4Warn, "pa-unfertig")); var an = l.ContainsKey(b.AktivDatei) ? b.AktivDatei : l.ContainsKey(DesktopCode.Eigenes) ? DesktopCode.Eigenes : l.Keys.FirstOrDefault(x => x.StartsWith("Fenster_", StringComparison.Ordinal)) ?? ""; if (an.Length > 0) r.Children.Add(H(an));
        if (an == DesktopCode.Eigenes) { r.Children.Add(EwText(d, "pa-eigen", "Eigener C#-Code", b.Code, (o, t) => o["code"] = t, 320, 100_000, code: true)); r.Children.Add(P("Eigener Code darf auf dem PC alles, was du auch darfst. Claude kann dein Programm hier bauen und starten. Einem Programm von einem anderen PC vertraust nur du selbst.")); } else if (an.Length > 0) r.Children.Add(EwLesen("pa-quelle", "Inhalt von " + an, l[an], 300, 560)); return SkSpalten("230,12,*", GeldKarte(links), GeldKarte(r));
    }

    Control PaPruefSicht(ProgramDocument d, PaBuch b)
    {
        var l = Desktopbuch.Pruefen(b); var n = l.Count(x => x.Fehler); var a = BgS(H("Bedienung und Regeln"), HausZeile(n == 0 ? "Kontrast, Beschriftung, Tasten und Regeln passen." : n == 1 ? "Eine Sache fehlt noch." : $"{n} Dinge fehlen noch.", n == 0 ? K4Good : K4Bad, "pa-ergebnis", true)); if (l.Count > 0) a.Children.Add(SkListe(DesktopappKey, "pa-befunde", "Befunde", [.. l.Take(100).Select((x, i) => (SkT(i), x.Text, x.Fehler ? "muss behoben werden" : "Hinweis"))], "", id => PaSpringe(d, l[int.Parse(id, CultureInfo.InvariantCulture)]), 420));
        var r = BgS(H("Bauen")); if (DesktopBau.Fehlt() is { } w) r.Children.Add(HausZeile(w, K4Warn, "pa-werkzeug")); if (PaErgebnis(d, b) is not { } p) r.Children.Add(P("Trendo baut aus dem Entwurf ein Windows-Programm und öffnet es. Beim ersten Mal lädt .NET die Fensterbausteine (Avalonia, kostenlos).", null, Schrift.Text));
        else { r.Children.Add(HausZeile(p.Ok ? "Gebaut ohne Fehler" : p.Meldung.Split('\n')[0], p.Ok ? K4Good : K4Bad, "pa-bau", true)); if (p.Fehler.Count > 0) r.Children.Add(SkListe(DesktopappKey, "pa-baufehler", "Fehler im Code", [.. p.Fehler.Select((x, i) => (SkT(i), x.Text, $"{x.Datei}, Zeile {x.Zeile}"))], "", id => PaStelle(d, p.Fehler[int.Parse(id, CultureInfo.InvariantCulture)]), 300)); else if (p.Meldung.Contains('\n')) r.Children.Add(EwLesen("pa-baumeldung", "Meldung von .NET", p.Meldung, 80, 260)); }
        r.Children.Add(BgR(GeldKnopf("pa-b-starten", "Bauen und starten", () => ProgramRun(DesktopappKey, () => _ = PaStarten(d))), GeldKnopf("pa-b-bauen", "Nur bauen", () => ProgramRun(DesktopappKey, () => _ = PaStarten(d, true))))); return SkSpalten("*,12,*", GeldKarte(a), GeldKarte(r));
    }
    /// <summary>Springt zur Datei und markiert die Zeile, die der Compiler meldet.</summary>
    void PaStelle(ProgramDocument d, PaFehler f)
    {
        PaTun(d, "Fehlerstelle gezeigt", b => (b.Ansicht, b.AktivDatei) = ("code", f.Datei)); UiThread.Post(() => { if (CurrentView != DesktopappKey || this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(x => x.Name is "pa-eigen" or "pa-quelle") is not { } t) return; var text = t.Text ?? ""; var von = 0; for (var i = 1; i < f.Zeile && text.IndexOf('\n', von) is var n and >= 0; i++) von = n + 1; var bis = text.IndexOf('\n', von); t.Focus(); t.CaretIndex = von; (t.SelectionStart, t.SelectionEnd) = (von, bis < 0 ? text.Length : bis); });
    }

    Control PaProgrammSicht(ProgramDocument d, PaBuch b)
    {
        void T(string l, Action<PaBuch> f) => PaTun(d, l, f); var a = BgS(H("Angaben"), BgR(PaFeld("pa-name", "Name", b.Name, t => T("Name", x => { var alt = Trendo.Core.Entwickeln.EwText.Kennung(x.Name); x.Name = t.Trim(); if (x.Kennung.Length == 0 || x.Kennung == alt && !PaKennungFest(d)) x.Kennung = Trendo.Core.Entwickeln.EwText.Kennung(x.Name); }), 240), PaFeld("pa-version", "Version", b.Version, t => T("Version", x => x.Version = t.Trim()), 80), PaFeld("pa-autor", "Von wem?", b.Autor, t => T("Autor", x => x.Autor = t.Trim()), 200)), PaFeld("pa-kennung", "Kennung: So heißt die EXE", b.Kennung, t => { if (PaKennungFest(d) && t.Trim() != PaBuchVon(d).Kennung) _paKennung[d.Id] = t.Trim(); else { _paKennung.Remove(d.Id); T("Kennung", x => x.Kennung = t.Trim()); } }, 280), P(PaKennungFest(d) ? "Die Kennung bleibt, auch wenn du den Namen änderst. So findet das Programm seine gemerkten Werte wieder." : "Ab dem ersten Bauen oder Exportieren bleibt die Kennung, auch wenn du den Namen änderst."));
        if (_paKennung.TryGetValue(d.Id, out var neu)) a.Children.Add(GeldKarte(BgS(H($"Kennung in „{neu}“ ändern?"), HausZeile("Das Programm legt dann einen neuen Datenordner an. Was bisher gemerkt wurde, zeigt es nicht mehr an. Die alten Daten bleiben auf dem PC.", K4Warn), BgR(GeldKnopf("pa-kennung-ja", "Ja, ändern", () => ProgramRun(DesktopappKey, () => { if (NurPersonSperre(DesktopappKey, "Kennung ändern")) return; _paKennung.Remove(d.Id); T("Kennung", x => x.Kennung = neu); })), GeldKnopf("pa-kennung-nein", "Nein", () => ProgramRun(DesktopappKey, () => _paKennung.Remove(d.Id))))), "pa-kennung-frage"));
        var r = BgS(H("Aussehen"), BgR(SkWahl(DesktopappKey, "pa-thema", "Hell oder dunkel", Desktopbuch.Themen, b.Thema, t => T("Aussehen", x => x.Thema = t), 170), PaFeld("pa-akzent", "Farbe der Hauptknöpfe", b.Akzent, t => T("Farbe", x => x.Akzent = t.Trim()), 110)), new Border { Background = new ImmutableSolidColorBrush(Color.Parse(b.Akzent)), CornerRadius = new CornerRadius(4), Padding = new Thickness(14, 7), HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = "So sieht ein Hauptknopf aus", Foreground = new ImmutableSolidColorBrush(Color.Parse(Desktopbuch.AkzentSchrift(b.Akzent))) } }, H("Weitergeben"), P("„Fertiges Programm (EXE)“ unter „Datei“ läuft ohne weitere Installation. Es ist nicht signiert, darum warnt Windows beim ersten Start. Ein Setup mit Startmenü-Eintrag baust du in „Installer bauen“.", null, Schrift.Text)); return SkSpalten("3*,12,2*", GeldKarte(a), GeldKarte(r));
    }
}
