using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829e: Arbeitsfläche „Verträge“ wie in einem Vertragsmanager – links die Verträge mit Ampel, in der Mitte Zeitstrahl oder Kalender und die Kosten je Monat,
/// rechts der gewählte Vertrag. Ist das Fenster schmal, wechseln sich die Bereiche über Reiter ab.</summary>
public partial class MainWindow
{
    static readonly string[] ConDocExt = [".pdf", ".png", ".jpg", ".jpeg"];
    const int ConZeilenMax = 150;
    Border? _conKpiHost, _conListeHost, _conMitteHost, _conStand, _conFakten; ProgramDocument? _conDoc;

    static IBrush ConAmpel(string a) => a switch { "rot" => ThemeIsLight ? BueroRot : ConRotHell, "gelb" => BueroWarn, "gruen" => BueroGut, _ => Muted };
    static readonly IBrush ConRotHell = Brush.Parse("#FF8F8F"); // auf jeder dunklen Karte mindestens 4,5 : 1
    static string ConAmpelWort(string a) => a switch { "rot" => "jetzt kündigen", "gelb" => "bald kümmern", "gruen" => "noch Zeit", _ => "erledigt" };
    static string ConEuro(decimal d) => d.ToString("#,##0.00", ConDe) + " €";
    static Border ConKarte(Control child, string? name = null) => new() { Name = name, Padding = new Thickness(12, 10), CornerRadius = new CornerRadius(10), Background = GroupBg, BorderBrush = PaneEdge, BorderThickness = new Thickness(1), Child = child };

    /// <summary>Kleiner umschaltbarer Reiter.</summary>
    Button ConReiter(string name, string text, bool an, Action tun)
    {
        var b = new Button { Name = name, Content = text, Padding = new Thickness(12, 5), CornerRadius = new CornerRadius(8), FontSize = 12.5, FontWeight = an ? FontWeight.SemiBold : FontWeight.Normal, Foreground = Text,
            Background = an ? Brush.Parse("#33C9A227") : Brushes.Transparent, BorderBrush = an ? Accent : PaneEdge, BorderThickness = new Thickness(1) };
        AutomationProperties.SetName(b, text + (an ? " (gewählt)" : "")); b.Click += (_, _) => ProgramRun(ConKey, tun); return b;
    }

    Control ConWorkspace(ProgramDocument d)
    {
        _conDoc = d;
        _conKpiHost = new Border { Child = ConKennzahlen(d), Margin = new Thickness(0, 0, 0, 8) }; _conListeHost = new Border { Child = ConListe(d) }; _conMitteHost = new Border { Child = ConMitte(d) };
        var mitte = new ScrollViewer { Name = "con-mitte", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 12, 4), Child = _conMitteHost } };
        var detail = new ScrollViewer { Name = "con-detail", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 14, 6), Child = ConDetail(d) } };
        CvScrollMerken(mitte, "con-mitte"); CvScrollMerken(detail, "con-detail-" + d.Id + d.Text("sel"));
        var links = ConLinks(d); var rechts = ConKarte(detail, "con-detail-card"); rechts.Padding = new Thickness(12, 10, 0, 6);

        // schmales Fenster: die Bereiche wechseln sich ab
        var ansicht = d.Text("ansicht", "uebersicht"); if (ansicht is not ("liste" or "uebersicht" or "vertrag")) ansicht = "uebersicht";
        var reiter = new StackPanel { Name = "con-ansicht", Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 0, 0, 8) };
        var rListe = ConReiter("con-ansicht-liste", "Verträge", ansicht == "liste", () => d.Data["ansicht"] = "liste");
        reiter.Children.Add(rListe); reiter.Children.Add(ConReiter("con-ansicht-uebersicht", "Übersicht", ansicht == "uebersicht", () => d.Data["ansicht"] = "uebersicht")); reiter.Children.Add(ConReiter("con-ansicht-vertrag", "Vertrag", ansicht == "vertrag", () => d.Data["ansicht"] = "vertrag"));
        var body = new Grid { Children = { links, mitte, rechts } }; var stufe = -1;
        void Anordnen(double w)
        {
            var neu = w >= 1040 ? 2 : w >= 660 ? 1 : 0; if (neu == stufe) return; stufe = neu;
            reiter.IsVisible = neu < 2; rListe.IsVisible = neu == 0;
            var zeig = neu == 1 && ansicht == "liste" ? "uebersicht" : ansicht;
            links.IsVisible = neu > 0 || zeig == "liste"; mitte.IsVisible = neu == 2 || zeig == "uebersicht"; rechts.IsVisible = neu == 2 || zeig == "vertrag";
            body.ColumnDefinitions = new ColumnDefinitions(neu switch { 2 => "300,12,*,4,340", 1 => "272,12,*", _ => "*" });
            Grid.SetColumn(mitte, neu > 0 ? 2 : 0); Grid.SetColumn(rechts, neu switch { 2 => 4, 1 => 2, _ => 0 });
        }
        body.SizeChanged += (_, e) => Anordnen(e.NewSize.Width); Anordnen(1200);
        DockPanel.SetDock(_conKpiHost, Avalonia.Controls.Dock.Top); DockPanel.SetDock(reiter, Avalonia.Controls.Dock.Top);
        var root = new DockPanel { Name = "con-work", Background = Brushes.Transparent, Children = { _conKpiHost, reiter, body } };
        if (ConBriefFrage(d) is { } frage) { DockPanel.SetDock(frage, Avalonia.Controls.Dock.Top); root.Children.Insert(0, frage); }
        // T-0705: auf die freie Fläche gezogen hängt das Dokument am gewählten Vertrag (ohne Vertrag: neuer Vertrag mit dem Dokument)
        BueroFileDrop(root, ConKey, BueroExt(ConDocExt), "PDFs oder Fotos (PNG, JPG)", (dd, files) => { if (ConSelected(dd) is null) ConAdd(dd); PfadErlauben(files); foreach (var f in files) ConAttach(dd, f); });
        return WorkSurface.Mark(root, "Vertragsmanager mit Fristenzeitstrahl, Kalender und Kosten (wie Finanzguru)");
    }

    /// <summary>Nach einer Änderung im Vertrag alles andere nachziehen – das Eingabefeld behält den Cursor; nur für das sichtbare Dokument.</summary>
    void ConZeigen(ProgramDocument d, string id)
    {
        ProgramGeaendert(ConKey, d); if (_conDoc != d || ProgramActive(ConKey) != d) return;
        if (ConSelected(d) is { } v && v.Id == id && _conStand?.Child is TextBlock tb)
        { var s = Vertraege.Stand(v, ConNow); tb.Text = s.Text; _conStand.BorderBrush = ConAmpel(s.Ampel); if (_conFakten is { } f) f.Child = ConFakten(v, s); }
        NachKlick(() =>
        {
            if (_conDoc != d || ProgramActive(ConKey) != d || CurrentView != ConKey) return;
            if (_conKpiHost is { } k) k.Child = ConKennzahlen(d); if (_conListeHost is { } l) l.Child = ConListe(d); if (_conMitteHost is { } m) m.Child = ConMitte(d);
        });
    }

    static void ConWaehlen(ProgramDocument d, string id, bool zeigen = true) { d.Data["sel"] = id; if (zeigen) d.Data["ansicht"] = "vertrag"; }

    // ───────────── oben: Kennzahlen ─────────────
    Control ConKennzahlen(ProgramDocument d)
    {
        var o = ConOf(d); var k = Vertraege.Kosten(o.Vertraege, ConNow); var st = o.Vertraege.Select(v => Vertraege.Stand(v, ConNow).Ampel).ToList(); int red = st.Count(x => x == "rot"), yellow = st.Count(x => x == "gelb");
        static Border Tile(string name, string big, string small, IBrush? fg = null) => ConKarte(new StackPanel { Children = {
            new TextBlock { Text = big, Foreground = fg ?? Text, FontSize = 18, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis }, new TextBlock { Text = small, Foreground = Muted, FontSize = 11.5, TextTrimming = TextTrimming.CharacterEllipsis } } }, name).Also(b => b.Padding = new Thickness(12, 6));
        return new Grid { Name = "con-kpi", ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*,8,*"), Children = {
            Tile("con-kpi-month", ConEuro(k.Monat), "im Monat"),
            Pos(Tile("con-kpi-year", ConEuro(k.Jahr), "im Jahr"), 2),
            Pos(Tile("con-kpi-red", red.ToString(CultureInfo.InvariantCulture), "jetzt kündigen (≤ 14 Tage)", red > 0 ? ConAmpel("rot") : null), 4),
            Pos(Tile("con-kpi-yellow", yellow.ToString(CultureInfo.InvariantCulture), "bald kümmern (≤ 60 Tage)", yellow > 0 ? ConAmpel("gelb") : null), 6) } };
    }

    // ───────────── links: Verträge ─────────────
    Control ConLinks(ProgramDocument d)
    {
        var o = ConOf(d); var filter = ConFilter(d);
        var suche = new TextBox { Name = "con-suche", Text = ConSuche(d), PlaceholderText = "Suchen: Name, Nummer, Dokument …", FontSize = 12.5 }; AutomationProperties.SetName(suche, "Verträge durchsuchen");
        suche.TextChanged += (_, _) => { if ((suche.Text ?? "") == ConSuche(d)) return; _conSuche.AddOrUpdate(d, suche.Text ?? ""); if (_conDoc == d && _conListeHost is { } h) h.Child = ConListe(d); };
        var cats = new List<(string, string)> { ("", "Alle Kategorien") }; cats.AddRange(o.Vertraege.Select(v => v.Kategorie).Distinct().OrderBy(x => x).Select(x => (x, x)));
        var wahl = BueroCombo(ConKey, "con-filter", cats, filter, v => d.Data["filter"] = v, 100); wahl.HorizontalAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(wahl, "Nach Kategorie filtern");
        var kopf = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 8, 8), Children = { suche, wahl } };
        var sv = new ScrollViewer { Name = "con-list-scroll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 12, 0), Child = _conListeHost } }; CvScrollMerken(sv, "con-liste");
        DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top);
        return ConKarte(new DockPanel { Children = { kopf, sv } }, "con-list-card").Also(b => b.Padding = new Thickness(10, 10, 2, 6));
    }

    /// <summary>T-0834: Suchtext der Vertragsliste je offenem Dokument – Ansichtszustand, kein Dokumentinhalt. Früher stand er in den Daten, ohne das
    /// Dokument zu ändern: Strg+S speicherte ihn, Autosichern nicht (Fund T-0830 (3)). Ältere Dateien mit „suche“ liefern den Anfangswert.</summary>
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ProgramDocument, string> _conSuche = new();
    static string ConSuche(ProgramDocument d) => _conSuche.TryGetValue(d, out var s) ? s : d.Text("suche");
    /// <summary>Gewählte Kategorie; gibt es sie im Ordner nicht (mehr), gelten alle – sonst bliebe die Liste leer.</summary>
    static string ConFilter(ProgramDocument d) { var f = d.Text("filter"); if (f.Length > 0 && ConOf(d).Vertraege.All(v => v.Kategorie != f)) d.Data["filter"] = f = ""; return f; }
    static List<(Vertrag V, VertragsStand S)> ConGefiltert(ProgramDocument d)
    {
        var f = ConFilter(d); var q = ConSuche(d);
        return [.. ConOf(d).Vertraege.Where(v => (f.Length == 0 || v.Kategorie == f) && Vertraege.Passt(v, q)).Select(v => (V: v, S: Vertraege.Stand(v, ConNow)))
            .OrderBy(x => x.S.Ampel switch { "rot" => 0, "gelb" => 1, "gruen" => 2, _ => 3 }).ThenBy(x => x.S.KuendigenBis ?? DateTime.MaxValue)];
    }

    Control ConListe(ProgramDocument d)
    {
        var alle = ConGefiltert(d); var sel = ConSelected(d)?.Id; var list = new StackPanel { Name = "con-list", Spacing = 5 };
        if (ConOf(d).Vertraege.Count == 0) list.Children.Add(P("Noch keine Verträge. „Ersten Vertrag eintragen“ – z. B. Handy, Strom, Versicherung, Streaming.", Muted, 12));
        else if (alle.Count == 0) list.Children.Add(P("Kein Vertrag passt zu Suche und Kategorie.", Muted, 12));
        var mehr = d.Text("alle") == "1"; var i = 0;
        foreach (var (v, s) in mehr ? alle : alle.Take(ConZeilenMax)) list.Children.Add(ConZeile(d, v, s, i++, v.Id == sel));
        list.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Up or Key.Down)) return; var b = list.Children.OfType<Button>().ToList(); var at = b.FindIndex(x => x.IsFocused); if (at < 0) return;
            e.Handled = true; b[Math.Clamp(at + (e.Key == Key.Down ? 1 : -1), 0, b.Count - 1)].Focus(NavigationMethod.Directional);
        };
        var sp = new StackPanel { Spacing = 8, Children = { list } };
        if (!mehr && alle.Count > ConZeilenMax) sp.Children.Add(KrBtn("con-mehr", $"Weitere {alle.Count - ConZeilenMax} zeigen", () => d.Data["alle"] = "1", key: ConKey));
        return sp;
    }

    static string ConKurz(VertragsStand s) => s.KuendigenBis is { } b ? $"Kündigung muss bis {Vertraege.Text(b)} beim Anbieter sein ({(s.TageBis == 0 ? "heute" : s.TageBis == 1 ? "morgen" : $"in {s.TageBis} Tagen")})" : s.Text;
    static string ConKappen(string t, int n = 120) => t.Length > n ? t[..n] + "…" : t;

    Button ConZeile(ProgramDocument d, Vertrag v, VertragsStand s, int n, bool an)
    {
        var id = v.Id;
        static TextBlock Z(string t, IBrush f, double size, FontWeight w = FontWeight.Normal) => new() { Text = t, Foreground = f, FontSize = size, FontWeight = w, TextTrimming = TextTrimming.CharacterEllipsis };
        var row = new Button
        {
            Name = "con-row-" + n, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7), CornerRadius = new CornerRadius(8),
            Background = an ? Brush.Parse("#33C9A227") : Brushes.Transparent, BorderBrush = an ? Accent : PaneEdge, BorderThickness = new Thickness(1),
            Content = new Grid { ColumnDefinitions = new ColumnDefinitions("12,8,*"), Children = {
                new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(6), Background = ConAmpel(s.Ampel), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 4, 0, 0) },
                Pos(new StackPanel { Spacing = 1, Children = {
                    new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,Auto"), Children = { Z(ConKappen(v.Name), Text, 13, FontWeight.SemiBold), Pos(Z(v.Intervall == "einmalig" ? "einmalig" : ConEuro(Vertraege.ProMonat(v)), Text, 11.5), 2) } },
                    Z(ConKappen(v.Anbieter.Length > 0 ? $"{v.Anbieter} · {v.Kategorie}" : v.Kategorie), Muted, 11),
                    Z(ConKappen(ConKurz(s)), s.Ampel is "rot" or "gelb" ? ConAmpel(s.Ampel) : Muted, 11.5).Also(t => t.Name = $"con-row-{n}-text") } }, 2) } },
        };
        AutomationProperties.SetName(row, $"{ConKappen(v.Name)}, {ConAmpelWort(s.Ampel)}, {ConKappen(ConKurz(s))}" + (an ? " (gewählt)" : "")); ToolTip.SetTip(row, ConKappen(s.Text, 300));
        row.Click += (_, _) => ProgramRun(ConKey, () => ConWaehlen(d, id));
        // T-0705: Rechtsklick am Vertrag; Vertrag, Rechnung oder Foto direkt auf die Zeile ziehen = an diesen Vertrag hängen
        var cancelled = Vertraege.Datum(v.GekuendigtZum) is not null;
        row.ContextMenu = BueroMenu(ConKey, "con-row-menu-" + n, () => d.Data["sel"] = id,
            ("con-ctx-letter", "Kündigung schreiben", () => ConToLetter(d), !cancelled),
            ("con-ctx-letter-pdf", "Kündigung als PDF", () => ConLetterPdfNow(d), true),
            ("con-ctx-done", "Als gekündigt markieren", () => ConMarkCancelled(d), !cancelled),
            ("-", "", () => { }, true),
            ("con-ctx-doc", "Dokument anhängen …", () => _ = ConPickDocument(d), true),
            ("con-ctx-del", "Löschen", () => ConDelete(d), true));
        BueroFileDrop(row, ConKey, BueroExt(ConDocExt), "PDFs oder Fotos (PNG, JPG)", (dd, files) => { ConWaehlen(dd, id, false); PfadErlauben(files); foreach (var f in files) ConAttach(dd, f); });
        return row;
    }

    // ───────────── Mitte: Zeitstrahl oder Kalender, Kosten ─────────────
    static DateTime ConMonat(ProgramDocument d) => DateTime.TryParseExact(d.Text("kal"), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var m) && m.Year is >= 1901 and <= 2199 ? m : new DateTime(ConNow.Year, ConNow.Month, 1);

    Control ConMitte(ProgramDocument d)
    {
        var kal = d.Text("zeit") == "kalender"; var kopf = new WrapPanel { ItemSpacing = 20, LineSpacing = 6, Margin = new Thickness(0, 0, 0, 8), Children = { new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { // bricht um, wenn Schrift oder Fenster es verlangen
            ConReiter("con-zeit-strahl", "Zeitstrahl", !kal, () => d.Data["zeit"] = "strahl"), ConReiter("con-zeit-kalender", "Kalender", kal, () => d.Data["zeit"] = "kalender") } } } };
        var sp = new StackPanel { Spacing = 10 }; var zeit = new StackPanel { Children = { kopf } };
        if (kal)
        {
            var m = ConMonat(d); void Geh(DateTime z) => d.Data["kal"] = z.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            kopf.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = {
                ConBlatt("con-kal-prev", "‹", "Monat davor", () => Geh(m.AddMonths(-1))), new TextBlock { Name = "con-kal-titel", Text = m.ToString("MMMM yyyy", ConDe), Foreground = Text, FontWeight = FontWeight.SemiBold, MinWidth = 116, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                ConBlatt("con-kal-next", "›", "Monat danach", () => Geh(m.AddMonths(1))), ConBlatt("con-kal-heute", "Heute", "Zum heutigen Monat", () => Geh(ConNow)) } });
            zeit.Children.Add(ConKalender(d, m));
        }
        else zeit.Children.Add(ConStrahl(d));
        sp.Children.Add(ConKarte(zeit, "con-zeit-card")); sp.Children.Add(ConKarte(ConKosten(d), "con-costs-card"));
        return sp;
    }

    Button ConBlatt(string name, string text, string tip, Action tun)
    { var b = KrBtn(name, text, tun, key: ConKey); b.Padding = new Thickness(9, 3); ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); return b; }

    Control ConStrahl(ProgramDocument d)
    {
        const int Max = 60; var liste = ConGefiltert(d).Where(x => Vertraege.Laeuft(x.V, ConNow)).ToList();
        var st = new VertragsZeitstrahl
        {
            Name = "con-strahl", Von = new DateTime(ConNow.Year, ConNow.Month, 1).AddMonths(-1), Monate = 14, Heute = ConNow, Auswahl = ConSelected(d)?.Id ?? "", Farbe = ConAmpel, Schrift = Text, Leise = Muted, Linie = PaneEdge, Akzent = Accent, Gewaehlt = id => ProgramRun(ConKey, () => ConWaehlen(d, id, false)),
            Zeilen = [.. liste.Take(Max).Select(x => new VertragsZeitstrahl.Zeile(x.V.Id, x.V.Name, Vertraege.Zeitraum(x.V, ConNow), x.S.Ende, x.S.KuendigenBis, x.V.GekuendigtZum.Length == 0 && !Vertraege.EndetVonSelbst(x.V), x.S.Ampel, ConKappen(x.S.Text, 300)))],
        };
        AutomationProperties.SetName(st, liste.Count == 0 ? "Zeitstrahl, keine laufenden Verträge" : $"Zeitstrahl mit {liste.Count} Verträgen, Pfeiltasten wählen. " + string.Join("; ", liste.Take(10).Select(x => $"{ConKappen(x.V.Name, 60)}: {ConKappen(ConKurz(x.S))}")));
        var sp = new StackPanel { Spacing = 6, Children = { st } };
        if (liste.Count == 0) sp.Children.Add(P("Sobald ein Vertrag eingetragen ist, siehst du hier, wie lange er läuft und bis wann du kündigen musst.", Muted, 12));
        else sp.Children.Add(P("Raute = letzter Kündigungstag · Strich = Vertragsende · gestrichelte Linie = heute" + (liste.Count > Max ? $" · gezeigt werden die {Max} dringendsten von {liste.Count}" : ""), Muted, 11));
        return sp;
    }

    Control ConKalender(ProgramDocument d, DateTime m)
    {
        var tage = Vertraege.Kalender(ConGefiltert(d).Select(x => x.V), ConNow, m.Year, m.Month).ToLookup(e => e.Tag.Day);
        var erster = ((int)m.DayOfWeek + 6) % 7; var zahl = DateTime.DaysInMonth(m.Year, m.Month); var wochen = (erster + zahl + 6) / 7;
        var g = new Grid { Name = "con-kalender", ColumnDefinitions = new ColumnDefinitions("*,*,*,*,*,*,*"), RowDefinitions = new RowDefinitions("Auto," + string.Join(",", Enumerable.Repeat("Auto", wochen))) };
        string[] wt = ["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"]; for (var i = 0; i < 7; i++) g.Children.Add(Pos(new TextBlock { Text = wt[i], Foreground = Muted, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 4) }, i));
        static string Was(Vertraege.Ereignis e) => e.Art switch { "kuendigen" => "kündigen: ", "ende" => "endet: ", _ => ConEuro(e.Betrag) + " " } + ConKappen(e.Name, 60);
        for (var t = 1; t <= zahl; t++)
        {
            var tag = new DateTime(m.Year, m.Month, t); var heute = tag == ConNow; var ev = tage[t].ToList();
            var zelle = new StackPanel { Spacing = 2, Children = { new TextBlock { Text = t.ToString(ConDe), FontSize = 11, Foreground = heute ? Text : Muted, FontWeight = heute ? FontWeight.Bold : FontWeight.Normal } } };
            for (var i = 0; i < Math.Min(ev.Count, 3); i++)
            {
                var e = ev[i]; var geld = e.Art == "zahlung"; var f = geld ? Text : ConAmpel(e.Ampel);
                var b = new Button { Name = $"con-kal-{t}-{i}", Padding = new Thickness(4, 1), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, CornerRadius = new CornerRadius(4), BorderBrush = f, BorderThickness = new Thickness(geld ? 0 : 1), Background = Brushes.Transparent,
                    Content = new TextBlock { Text = Was(e), FontSize = 10.5, Foreground = f, TextTrimming = TextTrimming.CharacterEllipsis } };
                ToolTip.SetTip(b, Was(e)); AutomationProperties.SetName(b, $"{Vertraege.Text(tag)}: {Was(e)}"); b.Click += (_, _) => ProgramRun(ConKey, () => ConWaehlen(d, e.VertragId, false)); zelle.Children.Add(b);
            }
            if (ev.Count > 3) zelle.Children.Add(new TextBlock { Text = $"+ {ev.Count - 3} weitere", FontSize = 10.5, Foreground = Muted }.Also(x => ToolTip.SetTip(x, string.Join("\n", ev.Skip(3).Take(20).Select(Was)))));
            var c = new Border { MinHeight = 50, Margin = new Thickness(1), Padding = new Thickness(4, 2), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(heute ? 1.5 : 1), BorderBrush = heute ? Accent : PaneEdge, Child = zelle };
            Grid.SetColumn(c, (erster + t - 1) % 7); Grid.SetRow(c, 1 + (erster + t - 1) / 7); g.Children.Add(c);
        }
        return g;
    }

    Control ConKosten(ProgramDocument d)
    {
        var o = ConOf(d); var k = Vertraege.Kosten(o.Vertraege, ConNow); var jahr = int.TryParse(d.Text("kjahr"), out var j) && j is >= 1900 and <= 2200 ? j : ConNow.Year;
        var monate = Vertraege.KostenJahr(o.Vertraege, jahr); var wahl = int.TryParse(d.Text("kmonat"), out var km) && km is >= 1 and <= 12 ? km : ConNow.Month; var max = monate.Max(x => x.Betrag);
        var kopf = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { H("Kosten", 14), Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = {
            ConBlatt("con-jahr-prev", "‹", "Jahr davor", () => d.Data["kjahr"] = (jahr - 1).ToString(CultureInfo.InvariantCulture)), new TextBlock { Name = "con-jahr", Text = jahr.ToString(CultureInfo.InvariantCulture), Foreground = Text, FontWeight = FontWeight.SemiBold, MinWidth = 44, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
            ConBlatt("con-jahr-next", "›", "Jahr danach", () => d.Data["kjahr"] = (jahr + 1).ToString(CultureInfo.InvariantCulture)) } }, 1) } };
        var balken = new Grid { Name = "con-monate", Height = 132, ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", 12))) };
        foreach (var m in monate)
        {
            var an = m.Monat == wahl; var name = new DateTime(jahr, m.Monat, 1).ToString("MMMM", ConDe);
            var b = new Button { Name = "con-monat-" + m.Monat, Padding = new Thickness(1, 2), Margin = new Thickness(1, 0), CornerRadius = new CornerRadius(5), HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch,
                Background = an ? Brush.Parse("#22C9A227") : Brushes.Transparent, BorderBrush = an ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1),
                Content = new DockPanel { Children = {
                    new TextBlock { Text = name[..3], FontSize = 10.5, Foreground = an ? Text : Muted, HorizontalAlignment = HorizontalAlignment.Center }.Also(t => DockPanel.SetDock(t, Avalonia.Controls.Dock.Bottom)),
                    new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Children = { new TextBlock { Text = m.Betrag > 0 ? m.Betrag.ToString("#,##0", ConDe) : "", FontSize = 10.5, Foreground = Text, HorizontalAlignment = HorizontalAlignment.Center },
                        new Border { Height = max > 0 ? Math.Max(m.Betrag > 0 ? 3 : 1, (double)(m.Betrag / max) * 84) : 1, Margin = new Thickness(5, 1, 5, 2), CornerRadius = new CornerRadius(3, 3, 0, 0), Background = m.Betrag > 0 ? Accent : PaneEdge } } } } } };
            AutomationProperties.SetName(b, $"{name} {jahr}: {ConEuro(m.Betrag)}" + (an ? " (gewählt)" : "")); ToolTip.SetTip(b, $"{name}: {ConEuro(m.Betrag)}");
            b.Click += (_, _) => ProgramRun(ConKey, () => d.Data["kmonat"] = m.Monat.ToString(CultureInfo.InvariantCulture)); balken.Children.Add(Pos(b, m.Monat - 1));
        }
        var w = monate[wahl - 1]; var mName = new DateTime(jahr, wahl, 1).ToString("MMMM yyyy", ConDe);
        var sp = new StackPanel { Spacing = 8, Children = { kopf, balken,
            new TextBlock { Name = "con-monat-text", Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = w.Posten.Count == 0 ? $"{mName}: nichts fällig." : $"{mName}: {ConEuro(w.Betrag)} – " + string.Join(", ", w.Posten.Take(6).Select(p => $"{ConKappen(p.Name, 40)} {ConEuro(p.Betrag)}")) + (w.Posten.Count > 6 ? $" und {w.Posten.Count - 6} weitere" : "") },
            new TextBlock { Name = "con-jahr-text", Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, Text = $"{jahr} zusammen {ConEuro(monate.Sum(x => x.Betrag))} – gerechnet aus Beginn und Zahlweise. Den genauen Abbuchungstag nennt die Rechnung." } } };
        if (k.Kategorien.Count > 0)
        {
            var bars = new StackPanel { Name = "con-costs", Spacing = 6, Margin = new Thickness(0, 6, 0, 0), Children = { H("Nach Kategorie", 13) } }; var top = k.Kategorien.Max(c => c.Jahr);
            foreach (var (cat, mo, y, cnt) in k.Kategorien.Take(30))
            {
                var teil = top > 0 ? Math.Clamp((double)(y / top), 0.01, 1) : 0.01;
                bars.Children.Add(new StackPanel { Spacing = 2, Children = {
                    new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,Auto"), Children = { new TextBlock { Text = $"{ConKappen(cat, 40)} ({cnt})", Foreground = Text, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis },
                        Pos(new TextBlock { Text = $"{ConEuro(mo)} im Monat · {ConEuro(y)} im Jahr", Foreground = Muted, FontSize = 11.5 }, 2) } },
                    new Grid { Height = 7, ColumnDefinitions = [new ColumnDefinition(teil, GridUnitType.Star), new ColumnDefinition(1 - teil, GridUnitType.Star)], Children = { new Border { CornerRadius = new CornerRadius(3), Background = Accent } } } } });
            }
            if (k.Gespart > 0) bars.Children.Add(P($"Durch Kündigungen gespart: {ConEuro(k.Gespart)} im Jahr", BueroGut, 12));
            sp.Children.Add(bars);
        }
        return sp;
    }

    // ───────────── rechts: der gewählte Vertrag ─────────────
    static Control ConFakten(Vertrag v, VertragsStand s)
    {
        static StackPanel F(string label, string wert, string name) => new() { Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 11 }, new TextBlock { Name = name, Text = wert, Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis } } };
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*"), RowDefinitions = new RowDefinitions("Auto,6,Auto") };
        void Add(Control c, int col, int row) { Grid.SetColumn(c, col); Grid.SetRow(c, row); g.Children.Add(c); }
        Add(F("Kündigung beim Anbieter bis", s.KuendigenBis is { } b ? Vertraege.Text(b) : "–", "con-fakt-bis"), 0, 0); Add(F(v.GekuendigtZum.Length > 0 ? "Gekündigt zum" : "Nächstes Ende", s.Ende is { } e ? Vertraege.Text(e) : "–", "con-fakt-ende"), 2, 0);
        Add(F("Im Monat", ConEuro(Vertraege.ProMonat(v)), "con-fakt-monat"), 0, 2); Add(F("Im Jahr", ConEuro(Vertraege.ProJahr(v)), "con-fakt-jahr"), 2, 2);
        if (Vertraege.Verpasst(v, ConNow) is not { } p) return g;
        return new StackPanel { Spacing = 8, Children = { g, new TextBlock { Name = "con-verpasst", Foreground = BueroWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = $"Die Frist für das Ende am {Vertraege.Text(p.Ende)} ist seit dem {Vertraege.Text(p.Bis)} verstrichen. Der Vertrag verlängert sich bis {Vertraege.Text(p.NeuesEnde)}." } } };
    }

    Control ConDetail(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "con-props", Spacing = 7 }; _conStand = null; _conFakten = null;
        var v = ConSelected(d);
        if (v is null) { sp.Children.Add(H("Vertrag", 14)); sp.Children.Add(P("Hier stehen Fristen, Kosten, Dokumente und das Kündigungsschreiben, sobald ein Vertrag eingetragen ist. PDFs oder Fotos kannst du auch einfach hierher ziehen.", Muted, 12)); return sp; }
        var id = v.Id; var s = Vertraege.Stand(v, ConNow);
        void Set(string label, Action<Vertrag> a)
        {
            if (ConOf(d).Vertraege.All(x => x.Id != id)) return;
            ConChange(d, label, o => { if (o.Vertraege.FirstOrDefault(x => x.Id == id) is { } x) a(x); }); ConZeigen(d, id);
        }
        // Was sich nicht verstehen lässt, wird nicht gespeichert: Meldung wie in allen Programmen, der Text bleibt zum Verbessern stehen (T-0830d).
        TextBox F(string key, string label, string value, Func<string, Action<Vertrag>?> set, string falsch = "", bool multi = false, string hint = "")
        {
            var t = BueroBox("con-f-" + key, value, hint.Length > 0 ? hint : label, x => { Set(label, set(x) ?? throw new ArgumentException($"{label}: {falsch}")); }, multi);
            AutomationProperties.SetName(t, label); return t;
        }
        TextBox Zahl(string key, string label, int wert, Action<Vertrag, int> set) => F(key, label, wert.ToString(CultureInfo.InvariantCulture),
            t => int.TryParse(t.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n <= 600 ? x => set(x, n) : null, "Bitte eine ganze Zahl von 0 bis 600. Es gilt weiter der vorige Wert.");
        ComboBox Wahl(string name, string label, IEnumerable<(string, string)> items, string wert, Action<string> set) => BueroCombo(ConKey, name, items, wert, set, 80).Also(c => { AutomationProperties.SetName(c, label); c.HorizontalAlignment = HorizontalAlignment.Stretch; });
        static Grid Zwei(Control l, Control r) => new() { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Children = { l, Pos(r, 2) } };

        sp.Children.Add(_conStand = new Border { Name = "con-stand", Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(6), Background = Brush.Parse(C("#22000000", "#0A000000")), BorderBrush = ConAmpel(s.Ampel), BorderThickness = new Thickness(4, 0, 0, 0),
            Child = new TextBlock { Name = "con-stand-text", Text = s.Text, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap } });
        sp.Children.Add(_conFakten = new Border { Name = "con-fakten", Child = ConFakten(v, s) });
        if (v.GekuendigtZum.Length > 0) sp.Children.Add(Zwei(BueroLabeled("Gekündigt zum", F("gekuendigt", "Gekündigt zum", Vertraege.Datum(v.GekuendigtZum) is { } gz ? Vertraege.Text(gz) : v.GekuendigtZum, t => Vertraege.Datum(t) is { } x ? y => y.GekuendigtZum = Vertraege.Iso(x) : null, "Bitte ein Datum wie 31.12.2026. Es gilt weiter das vorige.")),
            KrBtn("con-undone", "Doch nicht gekündigt", () => Set("Nicht gekündigt", x => x.GekuendigtZum = ""), key: ConKey).Also(b => b.VerticalAlignment = VerticalAlignment.Bottom)));
        else sp.Children.Add(new WrapPanel { Children = {
            KrBtn("con-letter-btn", "Kündigung schreiben", () => ConToLetter(d), true, ConKey).Also(b => b.Margin = new Thickness(0, 0, 6, 4)),
            KrBtn("con-done-btn", "Als gekündigt markieren", () => ConMarkCancelled(d), key: ConKey) } });

        sp.Children.Add(H("Vertrag", 13));
        sp.Children.Add(BueroLabeled("Name", F("name", "Name", v.Name, t => x => x.Name = t, hint: "z. B. Handyvertrag")));
        sp.Children.Add(BueroLabeled("Anbieter", F("anbieter", "Anbieter", v.Anbieter, t => x => x.Anbieter = t, hint: "Firma")));
        sp.Children.Add(BueroLabeled("Kategorie", Wahl("con-f-kategorie", "Kategorie", (Vertraege.Kategorien.Contains(v.Kategorie) ? Vertraege.Kategorien : [v.Kategorie, .. Vertraege.Kategorien]).Select(c => (c, c)), v.Kategorie, t => Set("Kategorie", x => x.Kategorie = t))));

        sp.Children.Add(H("Vertragsdauer und Kündigungsfrist", 13));
        sp.Children.Add(Zwei(BueroLabeled("Beginn", F("beginn", "Beginn", Vertraege.Datum(v.Beginn) is { } b0 ? Vertraege.Text(b0) : v.Beginn, t => Vertraege.Datum(t) is { } dd ? x => x.Beginn = Vertraege.Iso(dd) : null, "Bitte ein Datum wie 15.03.2025. Es gilt weiter das vorige.", hint: "z. B. 15.03.2025")),
            BueroLabeled("Mindestdauer (Monate)", Zahl("laufzeit", "Mindestdauer in Monaten", v.LaufzeitMonate, (x, n) => x.LaufzeitMonate = n))));
        sp.Children.Add(Zwei(BueroLabeled("Kündigungsfrist", Zahl("frist", "Kündigungsfrist", v.FristWert, (x, n) => x.FristWert = n)), Wahl("con-f-einheit", "Einheit der Kündigungsfrist", Vertraege.Einheiten, v.FristEinheit, t => Set("Fristeinheit", x => x.FristEinheit = t)).Also(c => c.VerticalAlignment = VerticalAlignment.Bottom)));
        sp.Children.Add(BueroLabeled("Kündigung möglich", Wahl("con-f-zum", "Kündigung möglich", Vertraege.Termine.Where(t => v.LaufzeitMonate > 0 || t.Id != "laufzeitende"), Vertraege.Termin(v), t => Set("Kündigung möglich", x => { x.KuendigungZum = t; if (t != "laufzeitende") x.ZumMonatsende = t == "monatsende"; }))));
        sp.Children.Add(BueroLabeled("Verlängert sich jeweils um (Monate)", Zahl("verl", "Verlängert sich um Monate", v.VerlaengerungMonate, (x, n) => x.VerlaengerungMonate = n)));
        sp.Children.Add(P("Mindestdauer 0 = unbefristet. Verlängerung 0 = endet von selbst; sie zählt nur bei Kündigung zum Ende der Mindestdauer.", Muted, 11));

        sp.Children.Add(H("Kosten", 13));
        sp.Children.Add(Zwei(BueroLabeled("Betrag in Euro", F("kosten", "Betrag in Euro", v.Kosten.ToString("0.00", ConDe), t => Vertraege.Betrag(t) is { } c ? x => x.Kosten = c : null, "Bitte einen Betrag wie 29,99. Es gilt weiter der vorige.", hint: "0,00")),
            BueroLabeled("Zahlweise", Wahl("con-f-intervall", "Zahlweise", Vertraege.Intervalle.Select(x => (x.Id, x.Name)), v.Intervall, t => Set("Zahlweise", x => x.Intervall = t)))));

        sp.Children.Add(H("Dokumente", 13));
        var ordner = Path.GetFullPath(Path.Combine(WorkFolder("Verträge"), "Dokumente")) + Path.DirectorySeparatorChar; var di = 0;
        foreach (var f in v.Dokumente.Take(50))
        {
            var ff = f; var n = di++; var frei = PfadFrei(f); var da = frei && File.Exists(f); var drin = f.StartsWith(ordner, StringComparison.OrdinalIgnoreCase);
            var knoepfe = new WrapPanel { Children = { KrBtn($"con-doc-{n}-open", "Öffnen", () => { PfadPruefen(ff); if (!File.Exists(ff)) throw new FileNotFoundException("Die Datei gibt es nicht mehr.", ff); if (!ConDocExt.Contains(Path.GetExtension(ff), StringComparer.OrdinalIgnoreCase)) throw new InvalidOperationException("Trendo öffnet hier nur PDFs und Fotos. Diese Datei bitte selbst im Explorer öffnen, wenn du ihr vertraust."); Launch(ff); }, key: ConKey) } };
            if (!frei && PfadImNetz(ff)) knoepfe.Children.Add(KrBtn($"con-doc-{n}-frei", "Zugriff erlauben", () => PfadFreigeben(ConKey, ff), key: ConKey).Also(b => ToolTip.SetTip(b, PfadGrund(ff))));
            if (da && !drin) knoepfe.Children.Add(KrBtn($"con-doc-{n}-copy", "In den Ordner kopieren", () => _ = ConDocKopieren(d, id, ff), key: ConKey).Also(b => ToolTip.SetTip(b, "Legt eine Kopie in deinen Verträge-Ordner. Das Original bleibt, wo es ist.")));
            knoepfe.Children.Add(KrBtn($"con-doc-{n}-del", "Entfernen", () => Set("Dokument entfernt", x => x.Dokumente.Remove(ff)), key: ConKey).Also(b => ToolTip.SetTip(b, "Nimmt das Dokument aus dem Vertrag. Die Datei selbst bleibt.")));
            foreach (var b in knoepfe.Children.OfType<Button>()) { b.Padding = new Thickness(8, 3); b.FontSize = 11.5; b.Margin = new Thickness(0, 2, 4, 0); }
            sp.Children.Add(new StackPanel { Children = { new TextBlock { Text = (da ? "" : frei ? "Fehlt: " : PfadImNetz(ff) ? "Im Netz, nicht geöffnet: " : "Kein Zugriff: ") + ConKappen(Path.GetFileName(f)), Foreground = da ? Text : BueroWarn, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis }.Also(t => ToolTip.SetTip(t, ff)), knoepfe } });
        }
        if (v.Dokumente.Count > 50) sp.Children.Add(P($"und {v.Dokumente.Count - 50} weitere Dokumente", Muted, 11));
        sp.Children.Add(KrBtn("con-doc-add", "Dokument anhängen …", () => _ = ConPickDocument(d), key: ConKey));

        sp.Children.Add(H("Für die Kündigung", 13));
        sp.Children.Add(BueroLabeled("Kunden- oder Vertragsnummer", F("nr", "Kunden- oder Vertragsnummer", v.Kundennummer, t => x => x.Kundennummer = t, hint: "steht auf jeder Rechnung")));
        sp.Children.Add(BueroLabeled("Anschrift des Anbieters", F("anschrift", "Anschrift des Anbieters", v.Anschrift, t => x => x.Anschrift = t, multi: true, hint: "Straße\nPLZ Ort")));
        sp.Children.Add(KrBtn("con-letter-pdf-btn", "Kündigung als PDF", () => ConLetterPdfNow(d), key: ConKey));
        sp.Children.Add(new Expander { Name = "con-sonder", Header = "Früher raus? Das kannst du prüfen", FontSize = 12, HorizontalAlignment = HorizontalAlignment.Stretch,
            Content = new StackPanel { Name = "con-sonder-liste", Spacing = 5 }.Also(x => { foreach (var t in Vertraege.Sonderkuendigung(v)) x.Children.Add(P("• " + t, Text, 12)); }) });
        sp.Children.Add(BueroLabeled("Notiz", F("notiz", "Notiz", v.Notiz, t => x => x.Notiz = t, multi: true, hint: "z. B. Kündigung per Einschreiben geschickt am …")));
        sp.Children.Add(BueroLabeled("Kalender-Erinnerung für alle Verträge: Tage vor dem letzten Kündigungstag", BueroBox("con-lead", ConOf(d).VorlaufTage.ToString(CultureInfo.InvariantCulture), "Tage vorher", t =>
        {
            if (!int.TryParse(t.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) || n > 365) throw new ArgumentException("Erinnerung: Bitte eine ganze Zahl von 0 bis 365. Es gilt weiter der vorige Wert.");
            ConChange(d, "Vorlauf", o => o.VorlaufTage = n); ProgramGeaendert(ConKey, d);
        }, false, 70).Also(t => { t.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetName(t, "Erinnerung Tage vorher"); })));
        sp.Children.Add(P("Trendo kündigt und versendet nichts. Keine Rechtsberatung – maßgeblich ist dein Vertrag.", Muted, 11));
        return sp;
    }
}
