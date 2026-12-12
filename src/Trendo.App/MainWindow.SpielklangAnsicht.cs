using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Trendo.Core.Business;
using Trendo.Core.Media;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Klang;

namespace Trendo.App;

/// <summary>T-0824c: Ansichten von „Spiel-Sound &amp; Musik“ und gemeinsame Bausteine (Regler, Auswahl, Liste) der Spiele-Studios dieses Pakets.</summary>
public partial class MainWindow
{
    // ---------------- Bausteine ----------------

    static double SkZahl(string t, string was) => double.TryParse(t.Trim().Replace('−', '-').Replace(',', '.').TrimEnd('%', ' '), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : throw new ArgumentException($"{was}: bitte eine Zahl eintragen.");
    static int SkGanz(string t, string was) { var v = SkZahl(t, was); return v == Math.Floor(v) && Math.Abs(v) < 1e6 ? (int)v : throw new ArgumentException($"{was}: bitte eine ganze Zahl eintragen."); }
    static string SkT(int v) => v.ToString(CultureInfo.InvariantCulture);
    static Grid SkSpalten(string def, params Control[] c) { var g = new Grid { ColumnDefinitions = new ColumnDefinitions(def) }; for (var i = 0; i < c.Length; i++) { Grid.SetColumn(c[i], i * 2); g.Children.Add(c[i]); } return g; }
    Control SkFeld(string n, string label, string wert, Action<string> set, double w = 80) => GeldBeschriftet(label, GeldFeld(KlangKey, n, wert, label, set, w));

    Control SkWahl(string key, string name, string label, IReadOnlyList<(string Id, string Name)> liste, string wert, Action<string> set, double w = 170)
    {
        var c = new ComboBox { Name = name, ItemsSource = liste.Select(x => x.Name).ToList(), SelectedIndex = liste.ToList().FindIndex(x => x.Id == wert), MinWidth = w, PlaceholderText = "Auswählen" }; AutomationProperties.SetName(c, label);
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && liste[c.SelectedIndex].Id != wert) ProgramRun(key, () => set(liste[c.SelectedIndex].Id)); }; return GeldBeschriftet(label, c);
    }

    static CheckBox SkHaken(string name, string label, bool an, Action<bool> set)
    {
        var c = new CheckBox { Name = name, Content = label, IsChecked = an, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A16, 0) }; c.IsCheckedChanged += (_, _) => set(c.IsChecked == true); return c;
    }

    /// <summary>Regler mit sichtbarem Wert. Übernommen wird beim Loslassen oder nach der Taste, damit ein Zug ein Rückgängig-Schritt ist.</summary>
    Control SkRegler(string name, string label, double min, double max, double schritt, double wert, string einheit, Action<double> set, Action<double>? live = null, double breite = 220)
    {
        string T(double v) => $"{label}: {HausText(Math.Round(v, 2)).Replace("-", "−")}{einheit}"; double R(double v) => Math.Round(Math.Clamp(min + Math.Round((v - min) / schritt) * schritt, min, max), 3);
        var t = new TextBlock { Text = T(wert), Foreground = Muted, FontSize = Schrift.Hilfe }; var s = new Slider { Name = name, Minimum = min, Maximum = max, Value = wert, SmallChange = schritt, LargeChange = schritt * 5, Width = breite, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, -6, 0, -4) }; AutomationProperties.SetName(s, label);
        var fertig = false; s.ValueChanged += (_, e) => { t.Text = T(R(e.NewValue)); live?.Invoke(R(e.NewValue)); };
        void Los(bool fokus) { var v = R(s.Value); if (fertig || Math.Abs(v - wert) < 1e-6) return; fertig = true; ProgramRun(KlangKey, () => set(v)); if (fokus) HausFokus(name); }
        s.AddHandler(PointerReleasedEvent, (_, _) => Los(true), RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true); s.AddHandler(KeyUpEvent, (_, _) => Los(true), RoutingStrategies.Bubble, true); s.LostFocus += (_, _) => Los(false);
        return new StackPanel { Margin = new Thickness(0, 0, Raster.A16, Raster.A8), Children = { t, s } };
    }

    /// <summary>T-0825k: Gewählte Zeile mit goldenem Rand auf ruhiger Fläche. Auf der Goldfläche kam die zweite Zeile nur auf 4,05:1.</summary>
    static void SkGewaehlt(ListBox l)
    {
        foreach (var r in new[] { "SystemControlHighlightListAccentLowBrush", "SystemControlHighlightListAccentMediumBrush", "SystemControlHighlightListAccentHighBrush" }) l.Resources[r] = Brush.Parse(C("#14FFFFFF", "#12000000"));
        l.Styles.Add(new Style(x => x.OfType<ListBoxItem>()) { Setters = { new Setter(ListBoxItem.BorderThicknessProperty, new Thickness(3, 0, 0, 0)), new Setter(ListBoxItem.BorderBrushProperty, Brushes.Transparent) } });
        l.Styles.Add(new Style(x => x.OfType<ListBoxItem>().Class(":selected")) { Setters = { new Setter(ListBoxItem.BorderBrushProperty, Accent) } });
        l.Styles.Add(new Style(x => x.OfType<ListBoxItem>().Descendant().OfType<TextBlock>().Class("info")) { Setters = { new Setter(TextBlock.ForegroundProperty, Muted) } });
        l.Styles.Add(new Style(x => x.OfType<ListBoxItem>().Class(":selected").Descendant().OfType<TextBlock>().Class("info")) { Setters = { new Setter(TextBlock.ForegroundProperty, Text) } });
    }

    /// <summary>Echte Liste: Pfeile wandern, die Auswahl gilt sofort.</summary>
    Control SkListe(string key, string name, string label, IReadOnlyList<(string Id, string Text, string Info)> z, string aktiv, Action<string> waehle, double hoehe = 520)
    {
        var l = new ListBox { Name = name, MaxHeight = hoehe, Background = Brushes.Transparent, Padding = new Thickness(0) }; AutomationProperties.SetName(l, label); SkGewaehlt(l);
        foreach (var (id, text, info) in z) { var i = new ListBoxItem { Tag = id, Padding = new Thickness(8, 5), Content = new StackPanel { Children = { HausZeile(text), P(info).Also(p => { p.ClearValue(TextBlock.ForegroundProperty); p.Classes.Add("info"); }) } } }; AutomationProperties.SetName(i, $"{text}, {info}"); l.Items.Add(i); if (id == aktiv) l.SelectedItem = i; }
        l.SelectionChanged += (_, _) =>
        {
            if (l.SelectedItem is not ListBoxItem { Tag: string id } || id == aktiv) return; var fokus = l.IsKeyboardFocusWithin; ProgramRun(key, () => waehle(id));
            if (fokus) UiThread.Post(() => { if (this.GetVisualDescendants().OfType<ListBox>().FirstOrDefault(x => x.Name == name) is { SelectedItem: ListBoxItem n }) n.Focus(); });
        };
        return l;
    }

    // ---------------- Arbeitsfläche ----------------

    Control SkWorkspace(ProgramDocument d)
    {
        var b = SkBuch(d); var root = new StackPanel { Name = "sk-work", [WorkSurface.KindProperty] = "Klang-Erzeuger, Ereignisse, Musikraster nach Spiellage und Mischpult (wie FMOD Studio)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(KlangKey, "sk", SkAnsichten, b.Ansicht, a => SkZeige(d, a)));
        if (DdFortschritt(KlangKey, "sk") is { } fort) root.Children.Add(fort); if (_skAufnahme is { } rec) root.Children.Add(GeldKarte(new StackPanel { Spacing = 6, Children = { (_skRecText = HausZeile(SkAufnahmeText(rec), K4Warn, "sk-rec", true)), GeldKnopf("sk-rec-ende", "Aufnahme beenden", () => ProgramRun(KlangKey, () => SkAufnehmen(d))) } }));
        try { root.Children.Add(b.Ansicht switch { "ereignisse" => SkEreignisse(d, b), "musik" => SkMusik(d, b), "mischpult" => SkMischpult(d, b), "probelauf" => SkProbelauf(d, b), "lizenzen" => SkLizenzen(d, b), _ => SkKlaenge(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "sk-fehler")); }
        BueroFileDrop(root, KlangKey, f => KlangErzeuger.AufnahmeEndungen.Contains(Path.GetExtension(f).ToLowerInvariant()), "Klänge (WAV, MP3, OGG, FLAC)", (doc, files) => _ = SkEinlesen(doc, files)); return root;
    }

    static string SkMess(KlangDef k)
    {
        try { var (l, s, kurz) = KlangErzeuger.Messen(KlangErzeuger.Rechnen(k)); return $"{SkDb(l)} LUFS{(kurz ? " (kurzer Klang, Momentanwert)" : "")}, Spitze {SkDb(s)} dBTP"; } catch (InvalidOperationException e) { return e.Message; }
    }

    Control SkKlaenge(ProgramDocument d, KlangBuch b)
    {
        if (SpielKlang.AktiverKlang(b) is not { } k) return P("Noch kein Klang. Erzeug einen oder zieh eine Tondatei hierher.", null, Schrift.Text);
        var li = new StackPanel { Spacing = 6, Children = { H("Klänge"), SkListe(KlangKey, "sk-liste", "Klänge", [.. b.Klaenge.Select(x => (x.Id, x.Name, (x.Art == "datei" ? "Aufnahme" : KlangErzeuger.Art(x.Art).Name) + (x.Schleife ? ", Schleife" : "")))], k.Id, id => SkTun(d, "Klang gewählt", x => x.AktivKlang = id)) } };
        var art = k.Art == "datei" ? null : KlangErzeuger.Art(k.Art); var kopf = new WrapPanel { Children = { SkFeld("sk-name", "Name", k.Name, t => SkKlang(d, "Name", x => x.Name = HausName(t)), 220) } }; var sp = new StackPanel { Spacing = Raster.A8, Children = { kopf } };
        if (art is not null)
        {
            kopf.Children.Add(SkWahl(KlangKey, "sk-art", "Art", [.. KlangErzeuger.Arten.Select(a => (a.Id, a.Name))], k.Art, v => SkKlang(d, "Art", x => { var a = KlangErzeuger.Art(v); (x.Art, x.Sorte, x.Laenge, x.Schleife) = (v, a.Sorten.Length > 0 ? a.Sorten[0].Id : "", a.Standard, a.Schleife); })));
            if (art.Sorten.Length > 0) kopf.Children.Add(SkWahl(KlangKey, "sk-sorte", "Sorte", art.Sorten, k.Sorte, v => SkKlang(d, "Sorte", x => x.Sorte = v), 130));
        }
        try { var w = new KlangWelle { Name = "sk-welle", Ton = KlangErzeuger.Rechnen(k), Height = 150 }; AutomationProperties.SetName(w, "Wellenform von " + k.Name); sp.Children.Add(w); sp.Children.Add(HausZeile(SkMess(k), Muted, "sk-mess")); }
        catch (InvalidOperationException e) { sp.Children.Add(HausZeile(e.Message, K4Bad, "sk-klang-fehler")); }
        var kn = new WrapPanel { Children = { GeldKnopf("sk-k-hoeren", "Anhören", () => ProgramRun(KlangKey, () => SkAnhoeren(d)), "F5") } }; sp.Children.Add(kn);
        if (art is not null)
        {
            kn.Children.Add(GeldKnopf("sk-k-wuerfeln", "Neu würfeln", () => ProgramRun(KlangKey, () => SkKlang(d, "Neu gewürfelt", x => x.Saat = x.Saat is < 0 or >= 99999 ? 1 : x.Saat + 1)), "Nächste Saat. Strg+Z holt den alten Klang zurück"));
            kn.Children.Add(GeldKnopf("sk-k-varianten", "4 Varianten", () => ProgramRun(KlangKey, () => SkVarianten(d))));
        }
        var r = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) }; sp.Children.Add(r); r.Children.Add(SkRegler("sk-r-ton", "Tonhöhe", -24, 24, 0.5, k.Ton, " Halbtöne", v => SkKlang(d, "Tonhöhe", x => x.Ton = v)));
        if (art is not null) r.Children.Add(SkRegler("sk-r-laenge", "Länge", art.Min, art.Max, art.Max > 5 ? 0.25 : 0.01, k.Laenge, " s", v => SkKlang(d, "Länge", x => x.Laenge = v)));
        r.Children.Add(SkRegler("sk-r-hell", "Dunkel bis hell", 0, 100, 1, k.Hell, "", v => SkKlang(d, "Helligkeit", x => x.Hell = v))); r.Children.Add(SkRegler("sk-r-hart", "Weich bis hart", 0, 100, 1, k.Hart, "", v => SkKlang(d, "Härte", x => x.Hart = v)));
        r.Children.Add(SkRegler("sk-r-hall", "Hall", 0, 100, 1, k.Hall, " %", v => SkKlang(d, "Hall", x => x.Hall = v))); r.Children.Add(SkRegler("sk-r-pegel", "Lautstärke", -60, 24, 0.5, k.PegelDb, " dB", v => SkKlang(d, "Lautstärke", x => x.PegelDb = v)));
        var f = new WrapPanel(); sp.Children.Add(f); if (art is null || art.Schleife) f.Children.Add(SkHaken("sk-schleife", "Als Schleife, ohne hörbare Naht", k.Schleife, v => ProgramRun(KlangKey, () => SkKlang(d, "Schleife", x => x.Schleife = v))));
        if (art is not null) f.Children.Add(SkFeld("sk-saat", "Saat", SkT(k.Saat), t => SkKlang(d, "Saat", x => x.Saat = SkGanz(t, "Saat")), 90));
        else
        {
            f.Children.Add(SkFeld("sk-von", "Von (s)", HausText(k.Von), t => SkKlang(d, "Ausschnitt", x => x.Von = SkZahl(t, "Von")))); f.Children.Add(SkFeld("sk-bis", "Bis (s), 0 = Ende", HausText(k.Bis), t => SkKlang(d, "Ausschnitt", x => x.Bis = SkZahl(t, "Bis")), 110));
            if (k.Schleife) f.Children.Add(SkFeld("sk-naht", "Überblendung (ms)", HausText(k.Naht), t => SkKlang(d, "Naht", x => x.Naht = SkZahl(t, "Überblendung")), 120));
        }
        return SkSpalten("250,12,*", GeldKarte(li), GeldKarte(sp, "sk-klang"));
    }

    Control SkEreignisse(ProgramDocument d, KlangBuch b)
    {
        if (SpielKlang.AktivesEreignis(b) is not { } e) return P("Noch kein Ereignis. Wähl einen Klang und leg ein Ereignis an.", null, Schrift.Text);
        var li = new StackPanel { Spacing = 6, Children = { H("Ereignisse"), SkListe(KlangKey, "sk-e-liste", "Ereignisse", [.. b.Ereignisse.Select(x => (x.Id, x.Name, $"{SpielKlang.GruppenName(x.Gruppe)}, {(x.Varianten.Count == 1 ? "1 Klang" : x.Varianten.Count + " Klänge")}"))], e.Id, id => SkTun(d, "Ereignis gewählt", x => x.AktivEreignis = id)) } };
        Control F(string n, string l, double v, Action<KlangEreignis, double> set, double w = 80) => SkFeld("sk-e-" + n, l, HausText(v).Replace("-", "−"), t => SkEreignis(d, l, x => set(x, SkZahl(t, l))), w); Control G(string n, string l, int v, Action<KlangEreignis, int> set, double w) => SkFeld("sk-e-" + n, l, SkT(v), t => SkEreignis(d, l, x => set(x, SkGanz(t, l))), w);
        var sp = new StackPanel { Spacing = Raster.A8, Children = { new WrapPanel { Children = { SkFeld("sk-e-name", "Name im Spiel", e.Name, t => SkEreignis(d, "Name", x => x.Name = HausName(t)), 220), SkWahl(KlangKey, "sk-e-gruppe", "Gruppe", [.. SpielKlang.Gruppen.Where(g => g.Id is not ("musik" or "summe"))], e.Gruppe, v => SkEreignis(d, "Gruppe", x => x.Gruppe = v), 140) } }, H("Klänge zur Auswahl"), P("Ein höheres Gewicht wählt den Klang öfter.") } };
        if (e.Varianten.Count == 0) sp.Children.Add(HausZeile("Noch kein Klang zugeordnet. Das Ereignis bleibt still.", K4Warn)); var summe = Math.Max(1, e.Varianten.Sum(v => v.Gewicht)); var zeilen = new StackPanel { Spacing = 4 }; sp.Children.Add(zeilen);
        for (var i = 0; i < e.Varianten.Count; i++)
        {
            var q = i; var v = e.Varianten[i]; var kn = SpielKlang.Klang(b, v.Klang)!.Name; var weg = GeldKnopf("sk-v-weg-" + i, "Herausnehmen", () => ProgramRun(KlangKey, () => SkEreignis(d, "Klang gelöst", x => x.Varianten.RemoveAt(q)))); AutomationProperties.SetName(weg, kn + " herausnehmen");
            var name = HausZeile(kn); name.VerticalAlignment = VerticalAlignment.Center; var pr = P($"{HausText(Math.Round(100.0 * v.Gewicht / summe))} % Anteil"); pr.VerticalAlignment = VerticalAlignment.Center; var gew = GeldFeld(KlangKey, "sk-v-g-" + i, SkT(v.Gewicht), "Gewicht", t => SkEreignis(d, "Gewicht", x => x.Varianten[q].Gewicht = SkGanz(t, "Gewicht")), 60);
            zeilen.Children.Add(SkSpalten("200,8,64,8,96,8,Auto", name, gew, pr, weg));
        }
        var frei = b.Klaenge.Where(k => e.Varianten.All(v => v.Klang != k.Id)).Select(k => (k.Id, k.Name)).ToList(); if (frei.Count > 0 && e.Varianten.Count < 32) sp.Children.Add(SkWahl(KlangKey, "sk-v-dazu", "Klang hinzufügen", frei, "", v => SkEreignis(d, "Klang zugeordnet", x => x.Varianten.Add(new() { Klang = v })), 220));
        sp.Children.Add(H("Zufall bei jedem Auslösen")); sp.Children.Add(new WrapPanel { Children = { F("tonvon", "Tonhöhe von (Halbtöne)", e.TonVon, (x, v) => x.TonVon = v, 150), F("tonbis", "Tonhöhe bis", e.TonBis, (x, v) => x.TonBis = v, 90), F("lautvon", "Lautstärke von (dB)", e.LautVon, (x, v) => x.LautVon = v, 130), F("lautbis", "Lautstärke bis", e.LautBis, (x, v) => x.LautBis = v, 100) } });
        sp.Children.Add(SkHaken("sk-e-nicht", "Nie zweimal derselbe Klang hintereinander", e.NichtZweimal, v => ProgramRun(KlangKey, () => SkEreignis(d, "Wiederholung", x => x.NichtZweimal = v))));
        sp.Children.Add(H("Wenn es eng wird")); sp.Children.Add(new WrapPanel { Children = { G("prio", "Wichtigkeit (1 bis 5)", e.Prioritaet, (x, v) => x.Prioritaet = v, 130), G("max", "Gleichzeitig höchstens", e.Hoechstens, (x, v) => x.Hoechstens = v, 140), SkWahl(KlangKey, "sk-e-voll", "Wenn voll", SpielKlang.Voll, e.WennVoll, v => SkEreignis(d, "Wenn voll", x => x.WennVoll = v)), F("abstand", "Mindestabstand (s)", e.Abstand, (x, v) => x.Abstand = v, 120) } });
        sp.Children.Add(P("Sind alle Stimmen belegt, beendet Trendo zuerst das Unwichtigste.")); return SkSpalten("250,12,*", GeldKarte(li), GeldKarte(sp, "sk-ereignis-karte"));
    }

    static string SkWegText(int n) => n == 1 ? "1 Note lag hinter dem neuen Ende und ist weg. Strg+Z holt sie zurück." : $"{n} Noten lagen hinter dem neuen Ende und sind weg. Strg+Z holt sie zurück.";

    Control SkMusik(ProgramDocument d, KlangBuch b)
    {
        var m = b.Musik; var a = SpielKlang.AktiverAbschnitt(b); var s = SpielKlang.AktiveSpur(b); if (a is null || s is null) return P("Noch keine Musik. Leg einen Abschnitt an, zum Beispiel „Ruhig“, und später einen zweiten für den Kampf.", null, Schrift.Text);
        void Kuerzen(string was, Action<KlangBuch> f) { var n = SkAendern(d, was, x => { f(x); if (x.Musik.Schlaege is < 2 or > 7) throw new ArgumentException("Schläge je Takt bitte 2 bis 7."); if (x.Musik.Abschnitte.Any(y => y.Takte is < 1 or > 8)) throw new ArgumentException("Takte bitte 1 bis 8."); return SpielKlang.Kuerzen(x); }); if (n > 0) _progMsg[KlangKey] = SkWegText(n); }
        var sp = new StackPanel { Spacing = Raster.A8 };
        sp.Children.Add(HausTabs(KlangKey, "sk-a", m.Abschnitte.Select((x, i) => (SkT(i), $"{x.Name} ab {x.AbLage}")), SkT(m.Abschnitte.IndexOf(a)), i => SkTun(d, "Abschnitt gewählt", x => x.AktivAbschnitt = x.Musik.Abschnitte[int.Parse(i, CultureInfo.InvariantCulture)].Id)));
        sp.Children.Add(new WrapPanel { Children = { SkFeld("sk-a-name", "Abschnitt", a.Name, t => SkAbschnitt(d, "Name", x => x.Name = HausName(t)), 160), SkFeld("sk-a-lage", "ab Lage (0 bis 100)", SkT(a.AbLage), t => SkAbschnitt(d, "Lage", x => x.AbLage = SkGanz(t, "Lage")), 130), SkFeld("sk-a-takte", "Takte (1 bis 8)", SkT(a.Takte), t => Kuerzen("Takte", x => SkDa(SpielKlang.AktiverAbschnitt(x)).Takte = SkGanz(t, "Takte")), 100), SkFeld("sk-m-bpm", "Tempo (Schläge je Minute)", SkT(m.Bpm), t => SkTun(d, "Tempo", x => x.Musik.Bpm = SkGanz(t, "Tempo")), 160), SkFeld("sk-m-schlaege", "Schläge je Takt", SkT(m.Schlaege), t => Kuerzen("Schläge", x => x.Musik.Schlaege = SkGanz(t, "Schläge")), 100), SkWahl(KlangKey, "sk-m-wechsel", "Neue Lage gilt", SpielKlang.Wechsel, m.Wechsel, v => SkTun(d, "Wechsel", x => x.Musik.Wechsel = v), 190) } });
        var karte = new StackPanel { Spacing = Raster.A8 }; karte.Children.Add(HausTabs(KlangKey, "sk-s", m.Spuren.Select((x, i) => (SkT(i), $"{x.Name} ab {x.AbLage}")), SkT(m.Spuren.IndexOf(s)), i => SkTun(d, "Spur gewählt", x => x.AktivSpur = x.Musik.Spuren[int.Parse(i, CultureInfo.InvariantCulture)].Id)));
        var sz = s.Instrument == "schlagzeug"; var eigene = a.Noten.Where(n => n.Spur == s.Id).ToList(); var ok = a.Id + s.Id; var ab = _skOktave.TryGetValue(ok, out var o) ? o : eigene.Count == 0 ? s.Instrument == "bass" ? 24 : 60 : Math.Clamp(eigene.Min(n => n.Ton) / 12 * 12, 12, 84);
        (int Ton, string Name)[] zeilen = sz ? KlangNoten.Trommeln : [.. Enumerable.Range(0, 25).Select(i => ab + 24 - i).Select(t => (t, PianoRoll.NoteName(t)))]; var mk = _skMarke.GetValueOrDefault(d.Id, (0, 0, 2)); var jt = m.Schlaege * 4;
        var c = new NotenCanvas { Name = "sk-raster", Zeilen = zeilen, Spalten = a.Takte * jt, JeTakt = jt, ZeilenHoehe = sz ? 30 : 16, Laenge = sz ? 1 : mk.Item3, Marke = (Math.Min(mk.Item1, zeilen.Length - 1), Math.Min(mk.Item2, a.Takte * jt - 1)), Noten = [.. eigene.Select(n => (n.Ton, n.Start, n.Laenge, n.Staerke))] };
        AutomationProperties.SetName(c, $"Notenraster {a.Name}, {s.Name}"); c.MarkeNeu = (p, l) => _skMarke[d.Id] = (p.Zeile, p.Spalte, sz ? mk.Item3 : l); c.Umschalten = (ton, start, l) => { if (!sz) _skOktave[ok] = ab; ProgramRun(KlangKey, () => SkAbschnitt(d, "Note", x => SpielKlang.Umschalten(x, s.Id, ton, start, l))); HausFokus("sk-raster"); }; karte.Children.Add(c);
        if (!sz)
        {
            var un = eigene.Count(n => n.Ton < ab || n.Ton > ab + 24); karte.Children.Add(new WrapPanel { Children = { GeldKnopf("sk-hoeher", "Höhere Töne", () => ProgramRun(KlangKey, () => _skOktave[ok] = Math.Min(84, ab + 12))), GeldKnopf("sk-tiefer", "Tiefere Töne", () => ProgramRun(KlangKey, () => _skOktave[ok] = Math.Max(12, ab - 12))) } });
            if (un > 0) karte.Children.Add(P(un == 1 ? "1 Note liegt außerhalb dieses Ausschnitts." : $"{un} Noten liegen außerhalb dieses Ausschnitts.", K4Warn));
        }
        karte.Children.Add(new WrapPanel { Margin = new Thickness(0, 6, 0, 0), Children = {
            SkFeld("sk-s-name", "Spur", s.Name, t => SkSpur(d, "Name", x => x.Name = HausName(t)), 150), SkWahl(KlangKey, "sk-s-inst", "Instrument", KlangNoten.Instrumente, s.Instrument, v => SkSpur(d, "Instrument", x => x.Instrument = v), 150), SkFeld("sk-s-lage", "ab Lage", SkT(s.AbLage), t => SkSpur(d, "Lage", x => x.AbLage = SkGanz(t, "Lage"))),
            SkRegler("sk-s-pegel", "Lautstärke", -40, 6, 0.5, s.PegelDb, " dB", v => SkSpur(d, "Lautstärke", x => x.PegelDb = v), breite: 160), SkRegler("sk-s-seite", "Links bis rechts", -100, 100, 5, s.Seite, "", v => SkSpur(d, "Seite", x => x.Seite = (int)v), breite: 160) } });
        sp.Children.Add(GeldKarte(karte, "sk-musik-karte")); return sp;
    }

    Control SkMischpult(ProgramDocument d, KlangBuch b)
    {
        var g = new StackPanel { Children = { H("Gruppen") } };
        foreach (var (id, name) in SpielKlang.Gruppen)
        {
            var x = SpielKlang.Gruppe(b, id); var st = SkHaken("sk-stumm-" + id, "Stumm", x.Stumm, v => ProgramRun(KlangKey, () => SkTun(d, "Stumm", y => SpielKlang.Gruppe(y, id).Stumm = v))); AutomationProperties.SetName(st, name + " stumm");
            g.Children.Add(SkSpalten("260,8,Auto", SkRegler("sk-g-" + id, name, -60, 12, 0.5, x.PegelDb, " dB", v => SkTun(d, "Mischpult", y => SpielKlang.Gruppe(y, id).PegelDb = v), breite: 244), st));
        }
        var an = GeldKnopf("sk-k-angleichen", "Alle Klänge angleichen", () => ProgramRun(KlangKey, () => SkAngleichen(d))); an.HorizontalAlignment = HorizontalAlignment.Left; an.Margin = new Thickness(0, 8, 0, 0);
        var r = new StackPanel { Children = {
            H("Musik bei Sprache absenken"), SkRegler("sk-d-db", "Absenken um", -40, 0, 1, b.AbsenkenDb, " dB", v => SkTun(d, "Absenken", x => x.AbsenkenDb = v)),
            new WrapPanel { Children = { SkFeld("sk-d-an", "Runter in (ms)", HausText(b.AbsenkenAn), t => SkTun(d, "Absenken", x => x.AbsenkenAn = SkZahl(t, "Zeit")), 110), SkFeld("sk-d-ab", "Zurück in (ms)", HausText(b.AbsenkenAb), t => SkTun(d, "Absenken", x => x.AbsenkenAb = SkZahl(t, "Zeit")), 110), SkFeld("sk-stimmen", "Stimmen insgesamt", SkT(b.Stimmen), t => SkTun(d, "Stimmen", x => x.Stimmen = SkGanz(t, "Stimmen")), 120) } },
            H("Lautheit"), SkWahl(KlangKey, "sk-ziel", "Ziel", [.. SpielKlang.Ziele.Select(z => (z.Lufs.ToString(CultureInfo.InvariantCulture), z.Name))], b.ZielLufs.ToString(CultureInfo.InvariantCulture), v => SkTun(d, "Ziel", x => x.ZielLufs = double.Parse(v, CultureInfo.InvariantCulture)), 260),
            P("Gemessen nach EBU R128. Die Werte für Spiele sind Richtwerte, es gilt die Vorgabe deiner Plattform. Angleichen setzt die Lautstärke jedes Klangs."), an } };
        var sp = new StackPanel { Spacing = Raster.A12, Children = { SkSpalten("*,12,*", GeldKarte(g), GeldKarte(r)) } };
        if (b.Klaenge.Count > 0) sp.Children.Add(GeldKarte(new ScrollViewer { MaxHeight = 320, Content = ReTabelle("2*,3*,1*", ["Klang", "Gemessen", "Lautstärke"], [.. b.Klaenge.Select(k => new[] { k.Name, SkMess(k), HausText(k.PegelDb).Replace("-", "−") + " dB" })], "sk-lautheit") }));
        sp.Children.Add(H("Quellen")); foreach (var q in SpielKlang.Quellen) sp.Children.Add(P($"{q.Was}: {q.Wert}. {q.Quelle}, {q.Stand}.")); return sp;
    }

    Control SkProbelauf(ProgramDocument d, KlangBuch b)
    {
        var m = _skMotorDok == d.Id ? _skMotor : null; var live = GeldKnopf("sk-live", _skMotor is null ? "Probelauf starten" : "Probelauf beenden", () => _ = SkLive(d)); live.HorizontalAlignment = HorizontalAlignment.Left;
        var l = new StackPanel { Spacing = Raster.A8, Children = { H("Live ausprobieren"), live, SkRegler("sk-lage", "Spiellage", 0, 100, 1, m?.Lage ?? _skLage.GetValueOrDefault(d.Id), "", v => _skLage[d.Id] = (int)v, v => { if (_skMotorDok == d.Id && _skMotor is { } x) x.Lage = (int)v; }, 320) } };
        var kn = new WrapPanel(); foreach (var (e, i) in b.Ereignisse.Take(12).Select((e, i) => (e, i))) { var k = GeldKnopf("sk-los-" + i, e.Name, () => ProgramRun(KlangKey, () => SkLos(b, e))); k.Margin = new Thickness(0, 0, 6, 6); kn.Children.Add(k); }
        l.Children.Add(kn); if (b.Ereignisse.Count > 12) l.Children.Add(P($"Die ersten 12 von {b.Ereignisse.Count} Ereignissen. Alle anderen löst du über den Ablauf aus.")); _skLiveText = HausZeile(m is null ? "Der Ton läuft über die Lautsprecher dieses PCs. Schleifen schaltet der zweite Klick wieder aus." : SkLiveText(m), Muted, "sk-live-text"); l.Children.Add(_skLiveText);

        var pl = b.Ablauf.OrderBy(p => p.Zeit).ToList(); string T(KlangPunkt p) => p.Art == "lage" ? $"Lage auf {p.Lage}" : $"{b.Ereignisse.First(e => e.Id == p.Ereignis).Name} {(p.Art == "start" ? "auslösen" : "stoppen")}";
        var lb = new ListBox { Name = "sk-ablauf", MaxHeight = 220, Background = Brushes.Transparent }; AutomationProperties.SetName(lb, "Ablauf"); foreach (var p in pl) lb.Items.Add(new ListBoxItem { Content = $"{HausText(p.Zeit)} s  {T(p)}", Padding = new Thickness(8, 3), FontSize = Schrift.Text });
        var was = new ComboBox { Name = "sk-p-was", MinWidth = 190, ItemsSource = (List<string>)["Lage setzen", .. b.Ereignisse.Select(e => e.Name + " auslösen"), .. b.Ereignisse.Select(e => e.Name + " stoppen")], SelectedIndex = 0 }; AutomationProperties.SetName(was, "Was passiert");
        var zeit = new TextBox { Name = "sk-p-zeit", Width = 70, Text = "0" }; AutomationProperties.SetName(zeit, "Zeit in Sekunden"); var lage = new TextBox { Name = "sk-p-lage", Width = 70, Text = "50" }; AutomationProperties.SetName(lage, "Lage");
        KlangPunkt Neu(KlangBuch x) { var i = was.SelectedIndex; var n = x.Ereignisse.Count; var z = SkZahl(zeit.Text ?? "", "Zeit"); return i <= 0 ? new() { Zeit = z, Art = "lage", Lage = SkGanz(lage.Text ?? "", "Lage") } : new() { Zeit = z, Art = i <= n ? "start" : "stopp", Ereignis = x.Ereignisse[(i - 1) % n].Id }; }
        var re = GeldKnopf("sk-k-rechnen", "Durchrechnen", () => _ = SkRechnen(d)); re.HorizontalAlignment = HorizontalAlignment.Left;
        var r = new StackPanel { Spacing = 6, Children = {
            H("Ablauf zum Durchrechnen"), new WrapPanel { Children = { SkFeld("sk-dauer", "Dauer (s)", HausText(b.Dauer), t => SkTun(d, "Dauer", x => x.Dauer = SkZahl(t, "Dauer"))), SkFeld("sk-p-saat", "Saat", SkT(b.Saat), t => SkTun(d, "Saat", x => x.Saat = SkGanz(t, "Saat"))) } }, lb,
            new WrapPanel { Children = { GeldBeschriftet("Zeit (s)", zeit), GeldBeschriftet("Was passiert", was), GeldBeschriftet("Lage", lage) } },
            new WrapPanel { Children = { GeldKnopf("sk-p-dazu", "Schritt hinzufügen", () => ProgramRun(KlangKey, () => SkTun(d, "Schritt", x => x.Ablauf.Add(Neu(x))))), GeldKnopf("sk-p-weg", "Gewählten entfernen", () => ProgramRun(KlangKey, () => { var i = lb.SelectedIndex; if (i < 0) throw new InvalidOperationException("Wähl zuerst einen Schritt in der Liste."); SkTun(d, "Schritt entfernt", x => x.Ablauf.Remove(x.Ablauf.OrderBy(p => p.Zeit).ElementAt(i))); })) } }, re } };
        var sp = new StackPanel { Spacing = Raster.A12, Children = { SkSpalten("*,12,*", GeldKarte(l, "sk-live-karte"), GeldKarte(r)) } };
        if (_skErgebnis.GetValueOrDefault(d.Id) is { } erg)
        {
            var w = new KlangWelle { Name = "sk-ergebnis", Ton = erg.Ton, Height = 120 }; AutomationProperties.SetName(w, "Wellenform des Probelaufs"); var lo = new ListBox { Name = "sk-protokoll", MaxHeight = 260, Background = Brushes.Transparent }; AutomationProperties.SetName(lo, "Protokoll");
            foreach (var p in erg.Protokoll) lo.Items.Add(new ListBoxItem { Content = $"{p.Zeit.ToString("0.000", CultureInfo.GetCultureInfo("de-DE"))} s  {p.Text}", Padding = new Thickness(8, 2), FontSize = Schrift.Text });
            sp.Children.Add(GeldKarte(new StackPanel { Spacing = 6, Children = { H("Ergebnis"), w, HausZeile($"{SkDb(erg.Lufs)} LUFS, Spitze {SkDb(erg.Spitze)} dBTP. " + (erg.Begrenzt < -0.1 ? $"Der Begrenzer hat bis zu {HausText(Math.Round(-erg.Begrenzt, 1))} dB weggenommen. Mach die lauteste Gruppe leiser." : "Der Begrenzer musste nicht eingreifen."), erg.Begrenzt < -3 ? K4Warn : null, "sk-e-mess"), lo } }));
        }
        return sp;
    }

    Control SkLizenzen(ProgramDocument d, KlangBuch b)
    {
        var auf = b.Klaenge.Where(k => k.Art == "datei").ToList(); var er = b.Klaenge.Count - auf.Count; var sp = new StackPanel { Spacing = Raster.A12, Children = { HausZeile((er == 1 ? "1 Klang ist" : $"{er} Klänge sind") + " selbst erzeugt und frei verwendbar.") } };
        if (auf.Count == 0) { sp.Children.Add(P("Keine Aufnahmen. Eingelesene Dateien bekommen hier ihre Lizenz.", null, Schrift.Text)); return sp; }
        if (auf.Count > 30) { sp.Children.Add(P($"Angezeigt sind 30 von {auf.Count} Aufnahmen, unvollständige zuerst.", K4Warn)); auf = [.. auf.OrderBy(k => SpielKlang.LizenzFehlt(k) is null).Take(30)]; }
        foreach (var (k, i) in auf.Select((k, i) => (k, i)))
        {
            void S(string was, Action<KlangDef> f) => SkTun(d, was, x => f(SkDa(SpielKlang.Klang(x, k.Id)))); var fehlt = SpielKlang.LizenzFehlt(k);
            var f = new WrapPanel { Children = {
                SkWahl(KlangKey, "sk-l-art-" + i, "Lizenz", [.. SpielKlang.Lizenzen.Select(l => (l.Id, l.Name))], k.Lizenz, v => S("Lizenz", x => x.Lizenz = v), 260), SkFeld("sk-l-wer-" + i, "Urheber", k.Urheber, t => S("Urheber", x => x.Urheber = t.Trim()), 180), SkFeld("sk-l-wo-" + i, "Quelle oder Nachweis", k.Quelle, t => S("Quelle", x => x.Quelle = t.Trim()), 260),
                SkFeld("sk-l-wann-" + i, "Abruf am", k.Abruf, t => S("Abruf", x => x.Abruf = t.Trim().Length == 0 ? "" : BizJson.Text(GeldDatum(t, "Abruf"))), 110) } };
            sp.Children.Add(GeldKarte(new StackPanel { Spacing = 6, Children = { HausZeile(k.Name, null, null, true), f, HausZeile(fehlt is null ? "Vollständig." : fehlt + ". So kommt der Klang in keinen Export.", fehlt is null ? K4Good : K4Warn, "sk-l-stand-" + i) } }));
        }
        return sp;
    }
}
