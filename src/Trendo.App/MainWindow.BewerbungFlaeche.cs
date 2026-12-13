using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829a: „Bewerbung“ als Seite zum Bearbeiten – in der Mitte die gesetzten A4-Blätter (<see cref="SatzBlatt"/>, derselbe Satz wie das PDF), links die Abschnitte
/// (ziehen, ausblenden, hinzufügen, Einzelangaben), rechts Vorlage, Farbe, Schrift und Abstände. Anschreiben und Mappe zeigen ebenso ihre echten Seiten.</summary>
public partial class MainWindow
{
    static readonly (string Id, string Name)[] CvViews = [("lebenslauf", "Lebenslauf"), ("anschreiben", "Anschreiben"), ("mappe", "Mappe"), ("uebersicht", "Übersicht")];
    static readonly (string Titel, string Text)[] CvFreieAbschnitte =
    [
        ("Projekte", "- Projekt, deine Aufgabe, Ergebnis"), ("Weiterbildung", "- Kurs, Anbieter, Jahr"), ("Zertifikate", "- Zertifikat, Aussteller, Jahr"), ("Ehrenamt", "- Aufgabe, Verein, seit wann"),
        ("Auszeichnungen", "- Auszeichnung, Anlass, Jahr"), ("Referenzen", "- Name, Funktion, Firma"), ("Eigener Abschnitt", "Text"),
    ];
    Border? _cvLinksHost, _cvFindingsHost; Viewbox? _cvBox; TextBlock? _cvInfo;
    List<SatzBlatt> _cvBlaetter = [];
    readonly List<(TextBlock T, Func<BewerbungsAkte, string> Text)> _cvZeilen = [];
    readonly Dictionary<string, double> _cvOffset = [];
    const string CvAllGood = "Alles drin: Kontakt, Daten, keine Lücken.";
    /// <summary>Tests: die gesetzten Seiten der Arbeitsfläche.</summary>
    public IReadOnlyList<SatzBlatt> CvBlaetter => _cvBlaetter;

    static string CvView(ProgramDocument d) => d.Text("view", "lebenslauf");
    static string CvTeil(ProgramDocument d, BewerbungsAkte a) =>
        d.Text("teil", "") is { Length: > 0 } t && (t == "person" || CvTeile.Alle(a.Cv).Any(x => x.Id == t)) ? t : a.Cv.Stationen.Count > 0 && a.Cv.Person.Name.Length > 0 ? "beruf" : "person";

    Control CvWorkspace(ProgramDocument d)
    {
        var view = CvView(d); var a = CvOf(d);
        var tabs = new WrapPanel { Name = "cv-tabs", Margin = new Thickness(0, 0, 0, 6) };
        foreach (var (id, name) in CvViews)
        {
            var on = id == view;
            var b = new Button { Name = "cv-tab-" + id, Content = name, Padding = new Thickness(14, 6), Margin = new Thickness(0, 0, 4, 0), CornerRadius = new CornerRadius(8), FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal,
                Background = on ? Brush.Parse("#33C9A227") : Brushes.Transparent, BorderBrush = on ? Accent : PaneEdge, BorderThickness = new Thickness(1), Foreground = Text };
            AutomationProperties.SetName(b, name + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => { d.Data["view"] = id; Show(CvKey); };
            tabs.Children.Add(b);
        }
        Control inhalt;
        if (view == "uebersicht") { _cvBox = null; _cvBlaetter = []; inhalt = new ScrollViewer { Name = "cv-list-scroll", Content = CvListView(d, a) }; }
        else
        {
            _cvLinksHost = new Border { Child = CvLinks(d, a) };
            var links = new ScrollViewer { Name = "cv-links", Width = 296, Padding = new Thickness(0, 0, 12, 8), Content = _cvLinksHost, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            CvScrollMerken(links, "links-" + view);
            inhalt = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,10,*"), Children = { links, Pos(CvMitte(d, a), 2) } };
        }
        DockPanel.SetDock(tabs, Avalonia.Controls.Dock.Top);
        var root = new DockPanel { Name = "cv-work", Margin = new Thickness(2, 0, 2, 2), Background = Brushes.Transparent, Children = { tabs, inhalt } };
        if (_cvBriefFrage == d) { var frage = BriefFrage(CvKey, "cv", "das Anschreiben", () => CvToLetter(d, true), () => _cvBriefFrage = null); DockPanel.SetDock(frage, Avalonia.Controls.Dock.Top); root.Children.Insert(0, frage); }
        // T-0705: Zeugnisse und Zertifikate (PDF, Bild) auf die Arbeitsfläche ziehen = Anlage der Mappe; im Lebenslauf ein Foto = Bewerbungsfoto
        BueroFileDrop(root, CvKey, BueroExt([.. Mappe.AnlageEndungen, ".json"]), "Anlagen als PDF, PNG oder JPG, Lebenslauf als JSON Resume", (dd, files) =>
        {
            if (files is [var j] && j.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) { CvImport(dd, j); return; }
            if (CvView(dd) == "lebenslauf" && files is [var one] && !one.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            { _ = CvFotoEinfuegen(dd, one); return; }
            var anlagen = files.Where(f => !f.EndsWith(".json", StringComparison.OrdinalIgnoreCase)).ToList();
            _ = BilderEinfuegen(CvKey, dd, anlagen, BildEinsatz.Seite, g =>
            {
                foreach (var f in g) CvAddAttachment(dd, f);
                _progMsg[CvKey] = $"{g.Count} Anlage(n) zur Mappe hinzugefügt – „Mappe als PDF“ fügt sie hinten an.";
            });
        });
        return WorkSurface.Mark(root, "Lebenslauf-Seite zum Bearbeiten (wie Reactive Resume)");
    }

    /// <summary>Rollstellung über das Neuzeichnen hinweg behalten.</summary>
    void CvScrollMerken(ScrollViewer sv, string key)
    {
        var ziel = _cvOffset.GetValueOrDefault(key); var gesetzt = ziel < 1;
        void Setzen(object? s, EventArgs e)
        {
            if (gesetzt) { sv.LayoutUpdated -= Setzen; return; }
            if (sv.Extent.Height <= 0) return;
            gesetzt = true; sv.Offset = new Vector(0, Math.Min(ziel, Math.Max(0, sv.Extent.Height - sv.Viewport.Height)));
        }
        sv.LayoutUpdated += Setzen;
        sv.ScrollChanged += (_, _) => { if (gesetzt) _cvOffset[key] = sv.Offset.Y; };
    }

    /// <summary>Nach einer Änderung nur Seiten, Prüfung und Listentitel neu – das Eingabefeld links behält den Cursor.</summary>
    void CvTouch(ProgramDocument d, string label, Action<BewerbungsAkte> change)
    {
        CvChange(d, label, change); CvZeigen(d);
    }

    /// <summary>Seiten, Prüfung und Listentitel nach dem Dokument – nur für das sichtbare (T-0829a2: ein Feld des geschlossenen Dokuments darf nie darüber zeichnen).</summary>
    void CvZeigen(ProgramDocument d)
    {
        ProgramGeaendert(CvKey, d); if (ProgramActive(CvKey) != d) return;
        var a = CvOf(d);
        if (_cvBox is { } box) box.Child = CvSeiten(d, a);
        if (_cvFindingsHost is { } fh) fh.Child = CvPruefung(a);
        foreach (var (t, f) in _cvZeilen) t.Text = f(a);
    }

    // ───────────── Mitte: die echten Seiten ─────────────
    Border CvMitte(ProgramDocument d, BewerbungsAkte a)
    {
        var zoom = d.Text("zoom", "breite"); var prozent = zoom.EndsWith('%') && int.TryParse(zoom.TrimEnd('%'), out var pz) ? pz : 0;
        _cvInfo = new TextBlock { Name = "cv-preview-pages", Foreground = Muted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var box = _cvBox = new Viewbox { Name = "cv-seiten", Stretch = Stretch.Uniform, Margin = new Thickness(20, 16, 20, 24), VerticalAlignment = VerticalAlignment.Top };
        box.Child = CvSeiten(d, a);
        var sv = new ScrollViewer { Name = "cv-seiten-scroll", Content = box, HorizontalScrollBarVisibility = prozent > 0 ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled };
        if (zoom == "seite") sv.SizeChanged += (_, e) => box.MaxWidth = Math.Max(160, (e.NewSize.Height - 40) * 210 / 297);
        else if (prozent > 0) box.Width = 794 * prozent / 100.0;
        else box.MaxWidth = 940;
        CvScrollMerken(sv, CvView(d));
        var groesse = BueroCombo(CvKey, "cv-zoom", [("breite", "Seitenbreite"), ("seite", "Ganze Seite"), ("100%", "100 %"), ("150%", "150 %")], zoom, v => d.Data["zoom"] = v, 128);
        AutomationProperties.SetName(groesse, "Anzeigegröße der Seite");
        var leiste = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,Auto,8,Auto"), Margin = new Thickness(0, 0, 0, 6), Children = { _cvInfo, Pos(groesse, 4) } };
        if (SimpleCollapsed(CvKey)) leiste.Children.Add(Pos(KrBtn("cv-design", "Vorlage und Farbe", () => ProgramShowProperties(CvKey), key: CvKey), 2)); // „Einfach“ zeigt die Gestaltung erst auf Wunsch
        DockPanel.SetDock(leiste, Avalonia.Controls.Dock.Top);
        return new Border { Child = new DockPanel { Children = { leiste, new Border { Name = "cv-stage", Background = Brush.Parse(ThemeIsLight ? "#DFE1E6" : "#101113"), CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = sv } } } };
    }

    StackPanel CvSeiten(ProgramDocument d, BewerbungsAkte a)
    {
        var view = CvView(d); var teile = new List<(string Name, Satz S)>();
        if (view == "mappe" && a.Deckblatt) teile.Add(("Deckblatt", CvSatz.Deckblatt(a.Cv, a.Stelle, Mappe.Inhalt(a))));
        if (view is "mappe" or "anschreiben") teile.Add(("Anschreiben", CvSatz.Brief(a, CvNow.Date)));
        if (view is "mappe" or "lebenslauf") teile.Add(("Lebenslauf", CvSatz.Lebenslauf(a.Cv)));
        var sp = new StackPanel { Name = view switch { "anschreiben" => "cv-letter-preview", "mappe" => "cv-mappe-preview", _ => "cv-preview" }, Spacing = 26 };
        _cvBlaetter = []; var nr = 0;
        foreach (var (name, s) in teile)
            for (var i = 0; i < s.Seiten.Count; i++)
            {
                var b = new SatzBlatt(s.Seiten[i], ++nr, f => CvFeld.Lies(CvOf(d), f)) { Angeklickt = (f, c) => CvAngeklickt(d, f, c), Schreiben = (f, v) => CvSchreiben(d, f, v), Geschlossen = (f, w) => CvGeschlossen(d, f, w), VorDemKlick = () => EingabenUebernehmen(true), Oeffnen = f => { CvOeffnen(d, f); } };
                AutomationProperties.SetName(b, $"{name}, Seite {i + 1} von {s.Seiten.Count}");
                if (view == "lebenslauf" && a.Cv.Person.Titel.Length == 0 && CvTeile.Sichtbar(a.Cv).All(x => CvTeile.IstFrei(x.Id)))
                    b.Hinweis("Hier entsteht dein Lebenslauf.\nOben anklicken und deinen Namen schreiben, den Rest links eintragen – er erscheint sofort auf der Seite.\nDieser Hinweis wird nicht gedruckt.");
                _cvBlaetter.Add(b); sp.Children.Add(new Border { BoxShadow = BoxShadows.Parse("0 3 14 0 #59000000"), Child = b });
            }
        static string N(int n) => n == 1 ? "1 Seite" : n + " Seiten";
        var layout = CvPdf.Layouts.FirstOrDefault(l => l.Id == a.Cv.Layout).Name ?? "Klassisch";
        var worte = view == "anschreiben" ? CvLetterDraftOf(a).Body.Split([' ', '\n'], StringSplitOptions.RemoveEmptyEntries).Length : 0;
        if (_cvInfo is { } info) info.Text = view switch
        {
            "anschreiben" => $"Anschreiben · {N(nr)} · {worte} Wörter (gut: 150–300)" + (a.Anschreiben.Trim().Length == 0 ? " · Entwurf aus deinen Angaben" : ""),
            "mappe" => $"Mappe · {N(nr)}" + (a.Anlagen.Count > 0 ? $" und {a.Anlagen.Count} Anlage(n)" : ""),
            _ => $"{layout} · {N(nr)} · Text anklicken zum Bearbeiten",
        };
        return sp;
    }

    bool CvAngeklickt(ProgramDocument d, string feld, Control stelle)
    {
        if (feld == "person.foto") { _ = CvPickPhoto(d); return true; }
        // links den passenden Abschnitt zeigen, ohne die Seiten neu aufzubauen
        if (CvView(d) == "lebenslauf" && CvFeld.Abschnitt(feld) is { Length: > 0 } teil)
        {
            var eintrag = feld.Split('.') is ["st" or "ed", var id, ..] ? id : d.Text("eintrag", "");
            if (d.Text("teil", "") != teil || d.Text("eintrag", "") != eintrag) { d.Data["teil"] = teil; d.Data["eintrag"] = eintrag; if (_cvLinksHost is { } l) l.Child = CvLinks(d, CvOf(d)); }
        }
        if (!feld.EndsWith(".stufe", StringComparison.Ordinal)) return false;
        var m = new MenuFlyout();
        foreach (var s in CvCheck.Stufen)
        { var mi = new MenuItem { Header = s == "Muttersprache" ? s : $"{s} – {CvCheck.StufeText(s)}" }; mi.Click += (_, _) => ProgramRun(CvKey, () => CvChange(d, "Sprachstufe", x => CvFeld.Setz(x, feld, s))); m.Items.Add(mi); }
        m.ShowAt(stelle);
        return true;
    }

    long _cvSchritt; bool _cvNeu;
    /// <summary>Wert aus dem offenen Feld ins Dokument – alle Zwischenstände einer Eingabe sind ein Rückgängig-Schritt; die Seite setzt sich erst beim Schließen neu.</summary>
    void CvSchreiben(ProgramDocument d, string feld, string wert)
    {
        if (CvFeld.Lies(CvOf(d), feld) is not { } alt || alt.Wert == wert) return;
        _cvSchritt = CvChangeWeiter(d, alt.Name.Split(',', '(')[0].Trim(), x => CvFeld.Setz(x, feld, wert), _cvSchritt); _cvNeu = true; ProgramGeaendert(CvKey, d);
    }

    readonly List<(TextBox T, string Feld)> _cvFelder = [];
    void CvGeschlossen(ProgramDocument d, string feld, int weiter)
    {
        var neu = _cvNeu; _cvNeu = false; _cvSchritt = 0; if (ProgramActive(CvKey) != d) return;
        var alle = _cvBlaetter.SelectMany(b => b.Felder).Distinct().ToList(); var i = alle.IndexOf(feld);
        if (neu)
        {
            CvZeigen(d); var a = CvOf(d);
            foreach (var (t, f) in _cvFelder) if (CvFeld.Lies(a, f) is { } w && w.Wert != t.Text) BueroSetzen(t, w.Wert); // gleich richtig, auch wenn der Klick gerade in eines dieser Felder geht
            if (!_zeigerUnten && CvView(d) == "lebenslauf" && _cvLinksHost is { } l) l.Child = CvLinks(d, a);
        }
        if (weiter is 1 or -1) { for (i += weiter; i >= 0 && i < alle.Count; i += weiter) if (CvOeffnen(d, alle[i])) return; }
        if (weiter != 0) _cvBlaetter.Select(b => b.Stelle(feld)).FirstOrDefault(b => b is not null)?.Focus();
    }

    bool CvOeffnen(ProgramDocument d, string feld)
    {
        foreach (var b in _cvBlaetter)
            if (b.Stelle(feld) is { } st) { if (CvAngeklickt(d, feld, st)) return true; if (b.Bearbeite(feld)) { b.Offen?.BringIntoView(); return true; } }
        return false;
    }

    // ───────────── Links: Abschnitte, Angaben, Stelle, Mappe ─────────────
    Control CvLinks(ProgramDocument d, BewerbungsAkte a) { _cvZeilen.Clear(); _cvFelder.Clear(); return CvView(d) switch { "anschreiben" => CvLetterView(d, a), "mappe" => CvMappeView(d, a), _ => CvAbschnitte(d, a) }; }

    const string CvAuge = "M12,5C7,5 3,8 1.5,12C3,16 7,19 12,19C17,19 21,16 22.5,12C21,8 17,5 12,5ZM12,8A4,4 0 1,1 12,16A4,4 0 1,1 12,8Z", CvKreuz = "M5,6.4L6.4,5L12,10.6L17.6,5L19,6.4L13.4,12L19,17.6L17.6,19L12,13.4L6.4,19L5,17.6L10.6,12Z";

    Button CvSymbol(string name, string icon, string tip, Action tun, bool an = true)
    {
        var b = new Button { Name = name, Content = new PathIcon { Data = Geometry.Parse(icon), Width = 13, Height = 13, Foreground = an ? Text : Muted, Opacity = an ? 1 : 0.55 }, Padding = new Thickness(6), Background = Brushes.Transparent, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); b.Click += (_, _) => ProgramRun(CvKey, tun); return SimpleWords.Keep(b);
    }

    Button CvZeile(string name, Func<BewerbungsAkte, string> titel, BewerbungsAkte a, bool gedimmt, Action tun)
    {
        var t = new TextBlock { Text = titel(a), FontSize = 12.5, Foreground = gedimmt ? Muted : Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }; _cvZeilen.Add((t, titel));
        var b = new Button { Name = name, Content = t, Padding = new Thickness(6, 6), Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        AutomationProperties.SetName(b, titel(a) + " bearbeiten"); b.Click += (_, _) => ProgramRun(CvKey, tun); return b;
    }

    static string CvTitel(BewerbungsAkte a, string id)
    {
        if (CvTeile.Alle(a.Cv).FirstOrDefault(y => y.Id == id) is not { } z) return "";
        var n = id switch { "beruf" => a.Cv.Stationen.Count, "ausbildung" => a.Cv.Ausbildung.Count, "kenntnisse" => a.Cv.Kenntnisse.Count, "sprachen" => a.Cv.Sprachen.Count, "interessen" => a.Cv.Interessen.Count, _ => 0 };
        return CvTeile.Titel(a.Cv, z) + (n > 0 ? $" ({n})" : CvTeile.Leer(a.Cv, z) ? " – leer" : "");
    }

    Control CvAbschnitte(ProgramDocument d, BewerbungsAkte a)
    {
        var teil = CvTeil(d, a); var sp = new StackPanel { Name = "cv-editor", Spacing = 8 };
        var person = CvZeile("cv-abs-person", _ => "Persönliche Daten", a, false, () => d.Data["teil"] = "person"); person.Margin = new Thickness(22, 0, 0, 0);
        sp.Children.Add(new Border { CornerRadius = new CornerRadius(6), Background = teil == "person" ? Brush.Parse("#33C9A227") : Brushes.Transparent, Child = person });
        var liste = new SortierListe("cv-abs") { Verschoben = (von, nach) => ProgramRun(CvKey, () => CvChange(d, "Abschnitt verschoben", x => CvTeile.Verschieben(x.Cv, von, nach))) };
        foreach (var ab in CvTeile.Alle(a.Cv))
        {
            var id = ab.Id; var titel = CvTeile.Titel(a.Cv, ab);
            var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, Children = { CvSymbol($"cv-abs-{id}-auge", CvAuge, titel + (ab.Aus ? " einblenden" : " ausblenden"), () => CvChange(d, ab.Aus ? "Abschnitt eingeblendet" : "Abschnitt ausgeblendet", x => CvTeile.Aendern(x.Cv, id, y => y.Aus = !y.Aus)), !ab.Aus) } };
            if (CvTeile.IstFrei(id)) knoepfe.Children.Add(CvSymbol($"cv-abs-{id}-del", CvKreuz, titel + " löschen", () => CvChange(d, "Abschnitt gelöscht", x => CvTeile.Loeschen(x.Cv, id))));
            liste.Zeile(titel, new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { CvZeile("cv-abs-" + id, x => CvTitel(x, id), a, ab.Aus, () => d.Data["teil"] = id), Pos(knoepfe, 1) } }, teil == id);
        }
        sp.Children.Add(liste);
        var m = new MenuFlyout();
        foreach (var (t, text) in CvFreieAbschnitte) { var mi = new MenuItem { Header = t }; mi.Click += (_, _) => ProgramRun(CvKey, () => CvNeuerAbschnitt(d, t, text)); m.Items.Add(mi); }
        sp.Children.Add(new Button { Name = "cv-abs-neu", Content = "＋ Abschnitt", Padding = new Thickness(12, 6), HorizontalAlignment = HorizontalAlignment.Left, Flyout = m });
        sp.Children.Add(new Border { Height = 1, Background = PaneEdge, Margin = new Thickness(0, 4) });
        sp.Children.Add(CvAngaben(d, a, teil));
        return sp;
    }

    public void CvNeuerAbschnitt(ProgramDocument d, string titel, string text)
    {
        var id = ""; CvChange(d, "Abschnitt hinzugefügt", x => id = CvTeile.Neu(x.Cv, titel, text)); d.Data["teil"] = id; d.Data["view"] = "lebenslauf";
        _progMsg[CvKey] = $"Abschnitt „{titel}“ angelegt – auf der Seite anklicken und schreiben, links am Griff verschieben.";
    }

    static Grid CvZwei(Control l, Control r) => new() { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Children = { l, Pos(r, 2) } };

    /// <summary>Alle Angaben des gewählten Abschnitts – auch die, die auf der Seite noch fehlen und deshalb dort nicht anklickbar sind.</summary>
    Control CvAngaben(ProgramDocument d, BewerbungsAkte a, string teil)
    {
        var sp = new StackPanel { Name = "cv-angaben", Spacing = 7 }; var cv = a.Cv;
        Control Feld(string name, string feld, string label, string hint, bool multi = false)
        {
            var t = BueroBox(name, CvFeld.Lies(a, feld)?.Wert ?? "", hint, v => CvTouch(d, label, x => CvFeld.Setz(x, feld, v)), multi); AutomationProperties.SetName(t, label); _cvFelder.Add((t, feld));
            return BueroLabeled(label, t);
        }
        if (teil != "person") sp.Children.Add(Feld("cv-abs-titel", "abschnitt." + teil, "Überschrift auf der Seite", "Überschrift"));
        switch (teil)
        {
            case "person":
            {
                var p = cv.Person;
                sp.Children.Add(Feld("cv-p-name", "person.name", "Name", "Vor- und Nachname"));
                sp.Children.Add(Feld("cv-p-titel", "person.titel", "Berufsbezeichnung", "z. B. Kauffrau für Büromanagement"));
                sp.Children.Add(Feld("cv-p-email", "person.email", "E-Mail", "name@beispiel.de"));
                sp.Children.Add(Feld("cv-p-telefon", "person.telefon", "Telefon", "0171 2345678"));
                sp.Children.Add(Feld("cv-p-strasse", "person.strasse", "Straße", "Musterweg 12"));
                sp.Children.Add(Feld("cv-p-ort", "person.ort", "PLZ und Ort", "12345 Musterstadt"));
                sp.Children.Add(Feld("cv-p-web", "person.web", "Webseite oder Profil (freiwillig)", "z. B. Profil-Link"));
                sp.Children.Add(Feld("cv-p-geb", "person.geb", "Geburtsdatum (freiwillig)", "TT.MM.JJJJ"));
                sp.Children.Add(Feld("cv-sign", "unterschrift", "Ort, Datum unter dem Lebenslauf (freiwillig)", "z. B. Musterstadt, 15.11.2026"));
                var foto = new WrapPanel { Children = { KrBtn("cv-photo-add", p.Foto.Length > 0 ? "Foto wechseln …" : "Foto hinzufügen …", () => _ = CvPickPhoto(d), key: CvKey).Also(b => b.Margin = new Thickness(0, 0, 6, 0)) } };
                if (p.Foto.Length > 0) foto.Children.Add(KrBtn("cv-photo-del", "Entfernen", () => CvChange(d, "Foto entfernt", x => x.Cv.Person.Foto = ""), key: CvKey));
                sp.Children.Add(foto);
                var fotoGrund = Dokumentdatei.Grund(p.Foto, Trendo.Core.Business.SichererPfad.BildEndungen, out var fotoPfad); var fotoDa = fotoGrund is null && File.Exists(fotoPfad);
                if (p.Foto.Length > 0) sp.Children.Add(P((fotoDa ? "Foto: " : fotoGrund is null ? "Foto fehlt auf diesem Gerät: " : "Foto wird nicht geöffnet: ") + Path.GetFileName(p.Foto) + (fotoGrund is null ? "" : ". " + fotoGrund), fotoDa ? Muted : BueroWarn, 11));
                break;
            }
            case "profil": sp.Children.Add(Feld("cv-p-profil", "person.profil", "Zwei bis vier Sätze", "Wer bist du, was kannst du, was suchst du?", true)); break;
            case "beruf":
            {
                var st = CvTeile.Stationen(cv); var wahl = Math.Max(0, st.FindIndex(x => x.Id == d.Text("eintrag", "")));
                var oben = new WrapPanel { Children = { KrBtn("cv-station-add", "＋ Station", () => CvNeueStation(d), key: CvKey).Also(b => b.Margin = new Thickness(0, 0, 6, 4)) } };
                if (cv.StationenVonHand) oben.Children.Add(KrBtn("cv-st-datum", "Neueste zuerst", () => CvChange(d, "Nach Datum sortiert", x => x.Cv.StationenVonHand = false), key: CvKey));
                sp.Children.Add(oben);
                if (st.Count == 0) { sp.Children.Add(P("Noch keine Station. Auch Praktika, Nebenjobs und Ehrenamt zählen.", Muted, 12)); break; }
                var l = new SortierListe("cv-st") { Verschoben = (v, n) => ProgramRun(CvKey, () => CvChange(d, "Station verschoben", x => CvTeile.StationVerschieben(x.Cv, v, n))) };
                for (var i = 0; i < st.Count; i++)
                {
                    var id = st[i].Id; var name = st[i].Titel.Trim().Length > 0 ? st[i].Titel.Trim() : "Station ohne Titel";
                    l.Zeile(name, new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { CvZeile($"cv-st-{i}", x => x.Cv.Stationen.FirstOrDefault(y => y.Id == id)?.Titel.Trim() is { Length: > 0 } t ? t : "Station ohne Titel", a, false, () => d.Data["eintrag"] = id),
                        Pos(CvSymbol($"cv-st-{i}-del", CvKreuz, name + " löschen", () => CvChange(d, "Station gelöscht", x => x.Cv.Stationen.RemoveAll(y => y.Id == id))), 1) } }, i == wahl);
                }
                sp.Children.Add(l); var s = st[wahl]; var f = "st." + s.Id + "."; var nn = $"cv-st-{wahl}-"; var sid = s.Id;
                sp.Children.Add(Feld(nn + "titel", f + "titel", "Bezeichnung", "z. B. Verkäuferin"));
                sp.Children.Add(CvZwei(Feld(nn + "firma", f + "firma", "Firma", "Firma"), Feld(nn + "ort", f + "ort", "Ort", "Ort")));
                sp.Children.Add(CvZwei(Feld(nn + "von", f + "von", "Von", "MM.JJJJ"), Feld(nn + "bis", f + "bis", "Bis (leer = heute)", "MM.JJJJ")));
                sp.Children.Add(BueroLabeled("Art", BueroCombo(CvKey, nn + "art", [("beruf", "Beruf"), ("praktikum", "Praktikum"), ("ehrenamt", "Ehrenamt"), ("sonstiges", "Sonstiges")], s.Art, v => CvChange(d, "Art", x => { if (x.Cv.Stationen.FirstOrDefault(y => y.Id == sid) is { } y) y.Art = v; }))));
                sp.Children.Add(Feld(nn + "text", f + "text", "Aufgaben und Erfolge – eine je Zeile", "Was hast du gemacht, was hast du erreicht?", true));
                break;
            }
            case "ausbildung":
            {
                var ed = CvTeile.Ausbildung(cv); var wahl = Math.Max(0, ed.FindIndex(x => x.Id == d.Text("eintrag", "")));
                var oben = new WrapPanel { Children = { KrBtn("cv-edu-add", "＋ Ausbildung", () => CvNeueAusbildung(d), key: CvKey).Also(b => b.Margin = new Thickness(0, 0, 6, 4)) } };
                if (cv.AusbildungVonHand) oben.Children.Add(KrBtn("cv-ed-datum", "Neueste zuerst", () => CvChange(d, "Nach Datum sortiert", x => x.Cv.AusbildungVonHand = false), key: CvKey));
                sp.Children.Add(oben);
                if (ed.Count == 0) { sp.Children.Add(P("Noch keine Ausbildung. Schule, Lehre, Studium und Kurse gehören hierher.", Muted, 12)); break; }
                var l = new SortierListe("cv-ed") { Verschoben = (v, n) => ProgramRun(CvKey, () => CvChange(d, "Ausbildung verschoben", x => CvTeile.AusbildungVerschieben(x.Cv, v, n))) };
                for (var i = 0; i < ed.Count; i++)
                {
                    var id = ed[i].Id; var name = ed[i].Abschluss.Trim().Length > 0 ? ed[i].Abschluss.Trim() : "Ausbildung ohne Abschluss";
                    l.Zeile(name, new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { CvZeile($"cv-ed-{i}", x => x.Cv.Ausbildung.FirstOrDefault(y => y.Id == id)?.Abschluss.Trim() is { Length: > 0 } t ? t : "Ausbildung ohne Abschluss", a, false, () => d.Data["eintrag"] = id),
                        Pos(CvSymbol($"cv-ed-{i}-del", CvKreuz, name + " löschen", () => CvChange(d, "Ausbildung gelöscht", x => x.Cv.Ausbildung.RemoveAll(y => y.Id == id))), 1) } }, i == wahl);
                }
                sp.Children.Add(l); var f = "ed." + ed[wahl].Id + "."; var nn = $"cv-ed-{wahl}-";
                sp.Children.Add(Feld(nn + "abschluss", f + "abschluss", "Abschluss", "z. B. Mittlere Reife"));
                sp.Children.Add(Feld(nn + "einrichtung", f + "einrichtung", "Einrichtung", "Schule, Hochschule, Betrieb"));
                sp.Children.Add(CvZwei(Feld(nn + "ort", f + "ort", "Ort", "Ort"), Feld(nn + "note", f + "note", "Note", "z. B. 2,1")));
                sp.Children.Add(CvZwei(Feld(nn + "von", f + "von", "Von", "MM.JJJJ"), Feld(nn + "bis", f + "bis", "Bis (leer = heute)", "MM.JJJJ")));
                sp.Children.Add(Feld(nn + "text", f + "text", "Schwerpunkte – einer je Zeile", "freiwillig", true));
                break;
            }
            case "kenntnisse": sp.Children.Add(Feld("cv-skills", "kenntnisse", "Durch Komma getrennt", "z. B. Excel, DATEV, Führerschein Klasse B", true)); break;
            case "interessen": sp.Children.Add(Feld("cv-hobbies", "interessen", "Durch Komma getrennt", "z. B. Laufen, Kochen", true)); break;
            case "sprachen":
                for (var k = 0; k < cv.Sprachen.Count; k++)
                {
                    var kk = k; var l = cv.Sprachen[k];
                    sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,6,140,Auto"), Children = { BueroBox($"cv-lang-{k}-name", l.Name, "Sprache", v => CvTouch(d, "Sprache", x => CvFeld.Setz(x, $"lang.{kk}.name", v))),
                        Pos(BueroCombo(CvKey, $"cv-lang-{k}-level", CvCheck.Stufen.Select(s => (s, s == "Muttersprache" ? s : $"{s} – {CvCheck.StufeText(s)}")), l.Stufe, v => CvChange(d, "Sprachstufe", x => CvFeld.Setz(x, $"lang.{kk}.stufe", v)), 140), 2),
                        Pos(CvSymbol($"cv-lang-{k}-del", CvKreuz, (l.Name.Length > 0 ? l.Name : "Sprache") + " löschen", () => CvChange(d, "Sprache gelöscht", x => { if (kk < x.Cv.Sprachen.Count) x.Cv.Sprachen.RemoveAt(kk); })), 3) } });
                }
                sp.Children.Add(KrBtn("cv-lang-add", "＋ Sprache", () => CvNeueSprache(d), key: CvKey));
                break;
            default: sp.Children.Add(Feld("cv-abs-text", "frei." + teil, "Text – ein Absatz je Zeile, „-“ am Anfang macht einen Punkt", "Text", true)); break;
        }
        return sp;
    }

    void CvNeueStation(ProgramDocument d) { var id = NewId("s"); CvChange(d, "Station", a => a.Cv.Stationen.Insert(0, new CvStation { Id = id })); d.Data["view"] = "lebenslauf"; d.Data["teil"] = "beruf"; d.Data["eintrag"] = id; }
    void CvNeueAusbildung(ProgramDocument d) { var id = NewId("a"); CvChange(d, "Ausbildung", a => a.Cv.Ausbildung.Insert(0, new CvAusbildung { Id = id })); d.Data["view"] = "lebenslauf"; d.Data["teil"] = "ausbildung"; d.Data["eintrag"] = id; }
    void CvNeueSprache(ProgramDocument d) { CvChange(d, "Sprache", x => x.Cv.Sprachen.Add(new CvSprache { Name = "", Stufe = "B1" })); d.Data["view"] = "lebenslauf"; d.Data["teil"] = "sprachen"; }

    async Task CvPickImport(ProgramDocument d)
    {
        var f = await PickMediaFile("cv-import", "Lebenslauf im Format JSON Resume", ["*.json"]);
        if (f is not null) ProgramRun(CvKey, () => CvImport(d, f));
    }

    public void CvImport(ProgramDocument d, string file)
    {
        if (new FileInfo(file).Length > 5_000_000) throw new InvalidDataException("Die Datei ist zu groß für einen Lebenslauf (über 5 MB).");
        var neu = JsonResume.Lesen(File.ReadAllText(file));
        CvChange(d, "Lebenslauf eingelesen", a =>
        {
            var alt = a.Cv; a.Cv = neu; // Gestaltung und Foto bleiben, die Angaben kommen aus der Datei
            (neu.Layout, neu.Akzent, neu.SchriftWahl, neu.Groesse, neu.Abstand, neu.Sprache, neu.Person.Foto) = (alt.Layout, alt.Akzent, alt.SchriftWahl, alt.Groesse, alt.Abstand, alt.Sprache, alt.Person.Foto);
        });
        d.Data["view"] = "lebenslauf"; d.Data["teil"] = "person";
        _progMsg[CvKey] = $"Eingelesen: {neu.Stationen.Count} Stationen, {neu.Ausbildung.Count} Ausbildungen, {neu.Kenntnisse.Count} Kenntnisse. Bitte prüfen – Strg+Z holt den alten Lebenslauf zurück.";
    }

    Control CvLetterView(ProgramDocument d, BewerbungsAkte a)
    {
        var s = a.Stelle;
        Control F(string key, string label, string hint, string value, Action<CvStelle, string> set, bool multi = false)
        {
            var t = BueroBox("cv-job-" + key, value, hint, v => CvTouch(d, label, x => set(x.Stelle, v)), multi); AutomationProperties.SetName(t, label); if (key == "anzeige") t.MaxHeight = 150;
            return BueroLabeled(label, t);
        }
        var sp = new StackPanel { Name = "cv-letter", Spacing = 7, Children = { H("Die Stelle", 14),
            F("firma", "Firma", "Firma", s.Firma, (x, v) => x.Firma = v), F("position", "Stelle", "Bezeichnung der Stelle", s.Position, (x, v) => x.Position = v),
            F("kontakt", "Ansprechperson", "z. B. Frau Beispiel", s.Ansprechpartner, (x, v) => x.Ansprechpartner = v), F("anschrift", "Anschrift der Firma", "Straße\nPLZ Ort", s.Anschrift, (x, v) => x.Anschrift = v, true),
            F("eintritt", "Eintritt möglich ab", "z. B. 01.02.2027", s.Eintritt, (x, v) => x.Eintritt = v), F("anzeige", "Stellenanzeige (einfügen)", "Text der Anzeige – für den Abgleich der Stichwörter", s.Anzeige, (x, v) => x.Anzeige = v, true),
            H("Anschreiben", 14),
            new WrapPanel { Children = { KrBtn("cv-draft", "Entwurf schreiben", () => CvLetterDraft(d), key: CvKey).Also(b => b.Margin = new Thickness(0, 0, 6, 4)),
                new Button { Name = "cv-ai", Content = _cvAiBusy ? "KI schreibt …" : "Mit KI schreiben", IsEnabled = !_cvAiBusy, Padding = new Thickness(12, 6) }.Also(b => b.Click += (_, _) => _ = CvLetterAi(d)) } },
            P("Den Brief direkt auf der Seite anklicken und schreiben. Er ist nach DIN 5008 gesetzt: Absender aus dem Lebenslauf, Empfänger aus der Stelle, Gruß automatisch.", Muted, 11),
        } };
        if (s.Anzeige.Trim().Length > 0)
        {
            var (found, missing) = CvText.Abgleich(s.Anzeige, a.Cv);
            var chips = new WrapPanel { Name = "cv-keywords" };
            foreach (var w in found) chips.Children.Add(CvChip("✓ " + w, true));
            foreach (var w in missing) chips.Children.Add(CvChip("+ " + w, false));
            sp.Children.Add(H("Stichwörter aus der Anzeige", 14)); sp.Children.Add(chips);
            sp.Children.Add(P("Haken: steht schon im Lebenslauf. Plus: fehlt noch – nur aufnehmen, was wirklich stimmt. Bewerbungsportale suchen oft nach genau diesen Wörtern.", Muted, 11));
        }
        return sp;
    }

    static Border CvChip(string text, bool gut) => ThemeIsLight ? BueroChip(text, Brush.Parse(gut ? "#D5EFE0" : "#F6E6C4"), Brush.Parse(gut ? "#14532D" : "#6B4300")) : BueroChip(text, Brush.Parse(gut ? "#1F4D35" : "#4D3A1F"), Brush.Parse("#F2F2F2"));

    Control CvMappeView(ProgramDocument d, BewerbungsAkte a)
    {
        var sp = new StackPanel { Name = "cv-mappe", Spacing = 8 };
        sp.Children.Add(H("Bewerbungsmappe", 14));
        sp.Children.Add(P("Deckblatt, Anschreiben, Lebenslauf und Anlagen in einer PDF – so wollen es die meisten Firmen.", Muted, 12));
        var cover = new CheckBox { Name = "cv-cover", Content = "Mit Deckblatt", IsChecked = a.Deckblatt, Foreground = Text, FontSize = 12.5 };
        cover.IsCheckedChanged += (_, _) => { if ((cover.IsChecked == true) != a.Deckblatt) ProgramRun(CvKey, () => CvChange(d, "Deckblatt", x => x.Deckblatt = cover.IsChecked == true)); };
        sp.Children.Add(cover);
        sp.Children.Add(H("Anlagen", 13));
        var box = new StackPanel { Name = "cv-attachments", Spacing = 4 };
        var list = new SortierListe("cv-att") { Verschoben = (v, n) => ProgramRun(CvKey, () => CvChange(d, "Anlage verschoben", x => { var f = x.Anlagen[v]; x.Anlagen.RemoveAt(v); x.Anlagen.Insert(n, f); })) };
        for (var k = 0; k < a.Anlagen.Count; k++)
        {
            var f = a.Anlagen[k]; var grund = Dokumentdatei.Grund(f, Mappe.AnlageEndungen, out var pfad); var da = grund is null && File.Exists(pfad); var name = Path.GetFileName(f);
            list.Zeile(name, new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { new TextBlock { Text = (da ? "" : grund is null ? "fehlt: " : "wird nicht geöffnet: ") + name, [ToolTip.TipProperty] = grund, Foreground = da ? Text : BueroWarn, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0), TextTrimming = TextTrimming.CharacterEllipsis },
                Pos(CvSymbol($"cv-att-{k}-del", CvKreuz, name + " entfernen", () => CvChange(d, "Anlage entfernt", x => x.Anlagen.Remove(f))), 1) } });
        }
        box.Children.Add(a.Anlagen.Count == 0 ? P("Noch keine Anlagen. Zeugnisse und Zertifikate als PDF oder Foto hinzufügen oder hierher ziehen.", Muted, 12) : list);
        sp.Children.Add(box);
        sp.Children.Add(KrBtn("cv-attach-add", "Anlage hinzufügen …", () => _ = CvPickAttachment(d), key: CvKey));
        sp.Children.Add(KrBtn("cv-mappe-go", "Mappe als PDF erstellen", () => CvMappeNow(d), true, CvKey));
        return sp;
    }

    // ───────────── Rechts: Gestaltung, Prüfung, Fristen ─────────────
    static readonly (string Hex, string Name)[] CvAccents = [("#1F5FA8", "Blau"), ("#0F766E", "Petrol"), ("#7C3AED", "Violett"), ("#B45309", "Bernstein"), ("#BE123C", "Rot"), ("#334155", "Schiefer"), ("#14532D", "Tannengrün"), ("#1A1A1A", "Schwarz")];

    static Control CvPruefung(BewerbungsAkte a) => BueroFindings("cv-findings", CvCheck.Run(a.Cv, CvNow), CvAllGood);

    Control CvProperties(ProgramDocument d)
    {
        var a = CvOf(d); var cv = a.Cv; var sp = new StackPanel { Name = "cv-props", Spacing = 8 };
        sp.Children.Add(H("Vorlage", 13));
        var karten = new WrapPanel { Name = "cv-layout" };
        foreach (var (id, name, hint) in CvPdf.Layouts)
        {
            var lid = id; var on = id == (CvPdf.Layouts.Any(l => l.Id == cv.Layout) ? cv.Layout : "klassisch"); var probe = a.Copy().Cv; probe.Layout = id; probe.Person.Foto = "";
            var b = new Button { Name = "cv-layout-" + id, Padding = new Thickness(4), Margin = new Thickness(0, 0, 6, 4), Background = on ? Brush.Parse("#33C9A227") : Brushes.Transparent, BorderBrush = on ? Accent : PaneEdge, BorderThickness = new Thickness(on ? 2 : 1), CornerRadius = new CornerRadius(8),
                Content = new StackPanel { Spacing = 4, Children = { new Viewbox { Width = 70, IsHitTestVisible = false, Child = new SatzBlatt(CvSatz.Lebenslauf(probe).Seiten[0], 0, null) }, new TextBlock { Text = name, FontSize = 11, Foreground = Text, HorizontalAlignment = HorizontalAlignment.Center } } } };
            AutomationProperties.SetName(b, "Vorlage " + name + (on ? " (gewählt)" : "")); ToolTip.SetTip(b, hint);
            b.Click += (_, _) => ProgramRun(CvKey, () => { if (cv.Layout != lid) CvChange(d, "Vorlage", x => x.Cv.Layout = lid); });
            karten.Children.Add(b);
        }
        sp.Children.Add(karten);
        var sw = new WrapPanel();
        for (var i = 0; i < CvAccents.Length; i++)
        {
            var (c, n) = CvAccents[i]; var on = cv.Akzent.Equals(c, StringComparison.OrdinalIgnoreCase);
            var b = new Button { Name = "cv-accent-" + i, Width = 26, Height = 26, Margin = new Thickness(0, 0, 5, 5), CornerRadius = new CornerRadius(5), Background = Brush.Parse(c), BorderBrush = on ? Accent : Brush.Parse("#66888888"), BorderThickness = new Thickness(on ? 3 : 1) };
            ToolTip.SetTip(b, "Farbe " + n); AutomationProperties.SetName(b, "Farbe " + n + (on ? " (gewählt)" : ""));
            b.Click += (_, _) => ProgramRun(CvKey, () => CvChange(d, "Farbe", x => x.Cv.Akzent = c));
            sw.Children.Add(b);
        }
        sp.Children.Add(BueroLabeled("Farbe", sw));
        var eigen = BueroBox("cv-accent-eigen", cv.Akzent, "#RRGGBB", v => { if (KartenKit.IsHex(v.Trim())) CvTouch(d, "Farbe", x => x.Cv.Akzent = v.Trim().ToUpperInvariant()); else ProgramRun(CvKey, () => throw new FormatException("Farbe bitte als #RRGGBB angeben, z. B. #1F5FA8.")); }, width: 110);
        eigen.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetName(eigen, "Eigene Farbe"); sp.Children.Add(BueroLabeled("Eigene Farbe", eigen));
        sp.Children.Add(BueroLabeled("Schrift", BueroCombo(CvKey, "cv-font", CvSatz.Schriften.Select(f => (f, f)), cv.Schrift.Length > 0 ? cv.Schrift : "Arial", v => CvChange(d, "Schrift", x => x.Cv.Schrift = v), 200)));
        static string Z(double v) => v.ToString("0.##", CultureInfo.InvariantCulture);
        static double W(string v) => double.Parse(v, CultureInfo.InvariantCulture);
        sp.Children.Add(CvZwei(BueroLabeled("Schriftgröße", BueroCombo(CvKey, "cv-size", [("-1", "Klein"), ("0", "Normal"), ("1", "Groß"), ("2", "Sehr groß")], Z(cv.Groesse), v => CvChange(d, "Schriftgröße", x => x.Cv.Groesse = W(v)), 100)),
            BueroLabeled("Abstände", BueroCombo(CvKey, "cv-spacing", [("0.85", "Eng"), ("0", "Normal"), ("1.2", "Weit")], Z(cv.Abstand), v => CvChange(d, "Abstände", x => x.Cv.Abstand = W(v)), 100))));
        sp.Children.Add(BueroLabeled("Sprache der Überschriften", BueroCombo(CvKey, "cv-kopfsprache", [("de", "Deutsch"), ("en", "Englisch")], cv.Sprache ?? "de", v => CvChange(d, "Sprache", x => x.Cv.Sprache = v == "en" ? "en" : null), 200)));
        if (CvTeile.Englisch(cv)) sp.Children.Add(P("Überschriften, Sprachstufen und Datumsangaben stehen auf Englisch. Deine eigenen Texte übersetzt du selbst.", Muted, 11));

        sp.Children.Add(H("Prüfung", 13));
        sp.Children.Add(_cvFindingsHost = new Border { Child = CvPruefung(a) });

        sp.Children.Add(H("Fristen", 13));
        var due = BewerbungsListe.Faellig(a.Bewerbungen, CvNow);
        if (due.Count == 0) sp.Children.Add(P("Keine Frist in den nächsten 7 Tagen.", Muted, 11));
        foreach (var (e, days) in due) sp.Children.Add(P($"{e.Firma}: {(days < 0 ? "überfällig" : days == 0 ? "heute" : $"in {days} Tagen")}", days <= 0 ? BueroRot : BueroWarn, 11.5));
        sp.Children.Add(P("Trendo versendet keine Bewerbung – du schickst die Mappe selbst ab (E-Mail oder Portal).", Muted, 10.5));
        return sp;
    }
}
