using System.Text;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829f (STUDIO-CITE-01): „Recherche mit Quellen“ als Arbeitsfläche – links Sammlungen und Schlagwörter, in der Mitte die sortierbare, durchsuchbare Quellenliste
/// (oder Literaturverzeichnis und alle Zitate), rechts Angaben, Zitate, Notizen und Anhänge der gewählten Quelle.</summary>
public partial class MainWindow
{
    private void InitCite() => RegisterProgram(FachTabs, new ProgramSpec(CiteKey, "STUDIO-CITE-01", "Recherche mit Quellen")
    {
        Sentence = "Quellen sammeln, Zitate mit Seite festhalten und sauber zitieren – APA 7, Harvard oder DIN ISO 690, als Literaturverzeichnis oder BibTeX.",
        Folder = "Quellen",
        FillHeight = true, // T-0829f: drei Spalten in voller Höhe
        MainStep = _ => ProgramBand ? "cite-add-buch" : "", // ohne Knopfleiste ist „Neue Quelle“ über der Liste die goldene Aktion
        SimplePrefer = ["cite-import"], // die Kopfzeile bietet neben „Neue Quelle“ das Einlesen an
        Menus = CiMenus,
        KiLocked = ["drafts"], KiCheck = CiKiCheck, DataCheck = CiRichten,
        Templates =
        [
            new("leer", "Leere Quellenliste", "Quellen anlegen oder einlesen", () => CiteDoc()),
            new("beispiel", "Beispiel: Hausarbeit Garten", "Buch, Artikel und Webseite mit Zitat", CiteSample),
        ],
        Ribbon =
        [
            ("Quelle", [
                new ProgramCmd("cite-add-buch", "Buch", d => CiteAdd(d, "buch")),
                new ProgramCmd("cite-add-artikel", "Artikel", d => CiteAdd(d, "artikel")),
                new ProgramCmd("cite-add-webseite", "Webseite", d => CiteAdd(d, "webseite")),
                new ProgramCmd("cite-add-beitrag", "Buchbeitrag", d => CiteAdd(d, "beitrag"), Tip: "Kapitel in einem Sammelband"),
                new ProgramCmd("cite-research", "Aus der Recherche übernehmen", d => CiteFromResearch(d), Tip: "Gelesene Seiten und Markierungen aus „Sicher recherchieren“."),
                new ProgramCmd("cite-import", "BibTeX/RIS einlesen …", d => _ = CiPickImport(d)) { NurPerson = true },
                new ProgramCmd("cite-doi", "Aus DOI ergänzen", d => { var s = CiteSources(d).FirstOrDefault(x => x.Id == CiS(d).Sel); if (s is null || !CiteKit.ValidDoi(s.Doi)) throw new InvalidOperationException("Trag bei der gewählten Quelle eine DOI ein – oder oben bei „Quelle aus DOI“."); _ = CiteFromDoiAsync(d, s.Doi); }, Tip: "Füllt die gewählte Quelle aus ihrer DOI (Crossref, öffentlich).") { NurPerson = true },
            ]),
            ("Stil", CiteKit.Styles.Select(s => new ProgramCmd("cite-style-" + s.Id, s.Label, d => d.Set("style", s.Id, "Stil " + s.Label))).ToList()),
            ("Prüfen", [
                new ProgramCmd("cite-dups", "Doppelte suchen", d => { var n = CiteKit.Duplicates(CiteSources(d)).Count; var v = CiS(d); if (n > 0) { v.Filter = "doppelt"; v.Suche = ""; v.Tags.Clear(); v.Ansicht = "liste"; var gleich = CiGefiltert(d, CiteSources(d)); if (gleich.All(s => s.Id != v.Sel)) v.Sel = gleich.FirstOrDefault()?.Id; } DokMeldung(CiteKey, d, n == 0 ? "✓ Keine doppelten Quellen." : $"⚠ {n}× doppelt. Die Liste zeigt nur diese Quellen."); }),
                new ProgramCmd("cite-claude", "Mit Claude prüfen", d => CiClaude(d), Tip: "Belegt die Quelle die Aussage? Claude mit deinem Zugang.") { NurPerson = true },
                new ProgramCmd("cite-read", "Im Recherche-Studio lesen", CiLesen, Tip: "Öffnet die Adresse im Lesemodus von „Sicher recherchieren“.") { NurPerson = true },
            ]),
        ],
        Exports =
        [
            new("md", "Literaturverzeichnis (.md)", ".md", (d, f) => { File.WriteAllText(f, CiteKit.Markdown(CiteKit.Distinct(CiNeed(d)), CiteQuotes(d), CiStyle(d))); return f; }),
            new("bib", "BibTeX (.bib)", ".bib", (d, f) => CiWriteText(f, CiteKit.BibTex(CiNeed(d)))),
            new("txt", "Nur Text (.txt)", ".txt", (d, f) => { File.WriteAllText(f, string.Join("\n\n", CiteKit.Bibliography(CiteKit.Distinct(CiNeed(d)), CiStyle(d)).Select(CiteKit.Plain)) + "\n"); return f; }),
            new("ris", "RIS für Zotero, Citavi, EndNote (.ris)", ".ris", (d, f) => CiWriteText(f, CiteKit.Ris(CiNeed(d)))),
            new("csl", "CSL-JSON für Zotero und Pandoc (.json)", ".json", (d, f) => CiWriteText(f, CiteKit.CslJson(CiNeed(d)))),
        ],
        Workspace = CiteWorkspace,
        Status = d => { var s = CiteSources(d); var style = CiStyle(d); var miss = s.Count(x => CiteKit.Missing(x, style).Count > 0); var z = CiteQuotes(d).Count; return $"{(s.Count == 1 ? "1 Quelle" : s.Count + " Quellen")} · {(z == 1 ? "1 Zitat" : z + " Zitate")} · {CiteKit.Styles.First(x => x.Id == style).Label}" + (miss > 0 ? $" · ⚠ {miss} unvollständig" : ""); },
        Help = "„Neue Quelle“ legt ein Buch, einen Buchbeitrag, einen Artikel oder eine Webseite an; rechts trägst du die Angaben ein und sammelst Zitate mit Seite, Notizen und Dateien. Links ordnest du nach Sammlungen und Schlagwörtern und findest, was unvollständig, doppelt oder ungeprüft ist. Ein Klick auf einen Spaltenkopf sortiert. Der Stil gilt für alle Quellen. Artikel und Bücher füllst du aus ihrer DOI (Crossref), Webseiten übernimmst du aus „Sicher recherchieren“. Woher Angaben stammen, steht an der Quelle; Angaben von der KI gelten als ungeprüft, bis du sie bestätigst. Einlesen aus BibTeX und RIS, Export als Literaturverzeichnis, BibTeX, RIS oder CSL-JSON für LaTeX, Zotero, Citavi und Pandoc.",
    }, "quellen", "zitieren", "literaturverzeichnis", "bibliografie", "apa", "harvard", "din iso 690", "bibtex", "zotero", "hausarbeit", "quellenangabe", "fußnote");

    IEnumerable<MenuTop> CiMenus(ProgramDocument d)
    {
        var v = CiS(d); bool Da() => CiteSources(d).Any(s => s.Id == v.Sel); void Ansicht(string a) { v.Ansicht = a; Show(CiteKey); }
        return
        [
            new("Gewählte Quelle",
            [
                new("cite-key-copy", "Literaturangabe kopieren", () => CiKopiere(d, false), "", Da), new("cite-key-intext", "Beleg für den Text kopieren", () => CiKopiere(d, true), "", Da), MenuCmd.Separator,
                new("cite-key-merge", "Mit Doppelten zusammenführen", () => ProgramRun(CiteKey, () => CiteMergeStart(d, v.Sel!)), "", () => Da() && CiteKit.Duplicates(CiteSources(d)).Any(g => g.Any(s => s.Id == v.Sel))),
                new("cite-key-file", "Datei anhängen …", () => _ = CiPickAnhang(d, v.Sel!), "", Da), new("cite-key-remove", "Quelle entfernen", () => ProgramRun(CiteKey, () => CiteRemove(d, v.Sel!)), "", Da),
            ]),
            new("Zeigen",
            [
                new("cite-key-list", "Quellen", () => Ansicht("liste"), Checked: () => v.Ansicht == "liste"), new("cite-key-bib", "Literaturverzeichnis", () => Ansicht("verzeichnis"), Checked: () => v.Ansicht == "verzeichnis"),
                new("cite-key-quotes", "Alle Zitate", () => Ansicht("zitate"), Checked: () => v.Ansicht == "zitate"),
            ]),
        ];
    }

    void CiKopiere(ProgramDocument d, bool beleg)
    {
        var dist = CiteKit.Distinct(CiteSources(d)); if (dist.FirstOrDefault(s => s.Id == CiS(d).Sel) is not { } s) return; var style = CiStyle(d);
        ResearchCopy(beleg ? CiteKit.InText(s, style) : CiteKit.Plain(CiteKit.Format(s, style))); DokMeldung(CiteKey, d, beleg ? "✓ Beleg kopiert." : "✓ Literaturangabe kopiert."); SeiteNeu(CiteKey);
    }

    /// <summary>Markdown mit *kursiv* als Text mit kursiven Stellen.</summary>
    static SelectableTextBlock CiRich(string md, string? name = null)
    {
        var t = new SelectableTextBlock { Name = name, TextWrapping = TextWrapping.Wrap, Foreground = Text, FontSize = Schrift.Text }; CiRichSetzen(t, md); return t;
    }
    static void CiRichSetzen(SelectableTextBlock t, string md)
    {
        t.Tag = CiteKit.Plain(md); var ic = new InlineCollection(); foreach (var (text, kursiv) in CiteKit.Spans(md)) ic.Add(new Run(text) { FontStyle = kursiv ? FontStyle.Italic : FontStyle.Normal }); t.Inlines = ic;
    }

    // ---------------- Liste ----------------

    sealed record CiZeile(string Id, string Person, string Titel, string Jahr, string Art, string Hinweis, int Zitate, int Dateien);

    static string CiPersonen(CiteKit.Source s)
    {
        var l = CiteKit.Lead(s); static string N(CiteKit.Person p) => p.Last; if (l.Count > 1 && CiteKit.IsMore(l[^1])) l = [l[0], l[^1], l[^1]]; // „u. a.“ ist keine Person
        return l.Count switch { 0 => "", 1 => N(l[0]), 2 => $"{N(l[0])}, {N(l[1])}", _ => $"{N(l[0])} u. a." } + (l.Count > 0 && s.Authors.Trim().Length == 0 && s.Kind != "beitrag" ? " (Hrsg.)" : "");
    }

    /// <summary>Was Suche, Sammlung, Schlagwörter und Prüf-Filter übrig lassen, in der gewählten Reihenfolge.</summary>
    static List<CiteKit.Source> CiGefiltert(ProgramDocument d, List<CiteKit.Source> all)
    {
        var v = CiS(d); IEnumerable<CiteKit.Source> l = all;
        if (v.Filter.StartsWith("s:", StringComparison.Ordinal)) l = l.Where(s => CiteKit.Has(s.Collections, v.Filter[2..]));
        else if (v.Filter == "ohne") l = l.Where(s => CiteKit.Lines(s.Collections).Count == 0);
        else if (v.Filter == "luecken") { var st = CiStyle(d); l = l.Where(s => CiteKit.Missing(s, st).Count > 0); }
        else if (v.Filter == "ki") l = l.Where(CiteKit.FromKi);
        else if (v.Filter == "doppelt") { var g = CiteKit.Duplicates(all); var ids = g.SelectMany(x => x).Select(s => s.Id).ToHashSet(); l = l.Where(s => ids.Contains(s.Id)); }
        if (v.Tags.Count > 0) l = l.Where(s => v.Tags.All(t => CiteKit.Has(s.Tags, t)));
        return CiteKit.Sort(CiteKit.Search(l, v.Suche), v.Sort, v.Ab);
    }

    List<CiZeile> CiZeilen(ProgramDocument d, List<CiteKit.Source> all)
    {
        var style = CiStyle(d); var zitate = CiteQuotes(d).GroupBy(q => q.SourceId).ToDictionary(g => g.Key, g => g.Count()); var dup = new Dictionary<string, string>();
        foreach (var g in CiteKit.Duplicates(all)) foreach (var s in g) dup[s.Id] = string.Join("; ", g.Where(x => x.Id != s.Id).Take(3).Select(x => x.Title.Length > 0 ? KreativSafe.Cut(x.Title, 80) : "ohne Titel"));
        return [.. CiGefiltert(d, all).Select(s =>
        {
            var h = new List<string>(); if (CiteKit.FromKi(s)) h.Add("⚠ Von der KI, ungeprüft"); if (dup.TryGetValue(s.Id, out var o)) h.Add("⚠ Doppelt mit: " + o); if (CiteKit.Missing(s, style) is { Count: > 0 } m) h.Add("⚠ Fehlt: " + string.Join(", ", m));
            return new CiZeile(s.Id, CiPersonen(s), s.Title.Trim().Length > 0 ? KreativSafe.Cut(s.Title.ReplaceLineEndings(" ").Trim(), 300) : "Ohne Titel", KreativSafe.Cut(s.Year, 12), CiteKit.Kinds.First(k => k.Id == s.Kind).Label, string.Join("\n", h), zitate.GetValueOrDefault(s.Id), CiteKit.Lines(s.Files).Count);
        })];
    }

    const string CiSpalten = "5*,8*,62,88";

    Control CiteWorkspace(ProgramDocument d)
    {
        if (!KiActing) CiRichten(d); // auch aus der automatischen Sicherung; bei einem KI-Schritt lehnt CiKiCheck doppelte Kennungen ab
        var v = CiS(d); var all = CiteSources(d); if (v.Sel is null || all.All(s => s.Id != v.Sel)) v.Sel = CiGefiltert(d, all).FirstOrDefault()?.Id ?? CiteKit.Sorted(all).FirstOrDefault()?.Id;
        if (v.Filter.StartsWith("s:", StringComparison.Ordinal) && !CiSammlungen(d, all).Contains(v.Filter[2..], StringComparer.CurrentCultureIgnoreCase)) v.Filter = "alle"; // z. B. nach Rückgängig
        v.Tags.RemoveWhere(t => all.All(s => !CiteKit.Has(s.Tags, t)));

        var linksOben = new Border(); var rechtsRahmen = T29Pane(new Panel(), "cite-edit"); var zeilen = new AvaloniaList<CiZeile>(); ListBox? liste = null; var still = false; var geplant = false;
        void Links() => linksOben.Child = CiFilterSpalte(d);
        void Rechts() => rechtsRahmen.Child = CiRechts(d, Aendern);
        var anzahl = T29Text("cite-count", ""); anzahl.VerticalAlignment = VerticalAlignment.Center;
        var leer = T29Text("cite-none", "Nichts gefunden. Ändere die Suche oder wähle links „Alle Quellen“.", null, Schrift.Text); leer.Margin = new Thickness(Raster.A12); leer.HorizontalAlignment = HorizontalAlignment.Center; leer.VerticalAlignment = VerticalAlignment.Top;
        void Liste()
        {
            var alle = CiteSources(d); var neu = CiZeilen(d, alle); still = true;
            try
            {
                // gleiche Reihenfolge: nur geänderte Zeilen tauschen – Rollposition und Tastaturfokus bleiben
                if (neu.Count == zeilen.Count && neu.Zip(zeilen).All(p => p.First.Id == p.Second.Id)) { for (var i = 0; i < neu.Count; i++) if (neu[i] != zeilen[i]) zeilen[i] = neu[i]; }
                else { zeilen.Clear(); zeilen.AddRange(neu); }
                if (liste is not null) { var at = neu.FindIndex(z => z.Id == v.Sel); liste.SelectedIndex = at; if (at >= 0) liste.ScrollIntoView(at); }
            }
            finally { still = false; }
            anzahl.Text = neu.Count == alle.Count ? (alle.Count == 1 ? "1 Quelle" : $"{alle.Count} Quellen") : $"{neu.Count} von {alle.Count} Quellen"; leer.IsVisible = neu.Count == 0 && alle.Count > 0;
        }
        // Änderung in einem Feld: Liste und Zähler ziehen nach, die Felder bleiben stehen
        void Aendern()
        {
            ProgramGeaendert(CiteKey, d); if (geplant) return; geplant = true;
            UiThread.Post(() => { geplant = false; if (!linksOben.IsAttachedToVisualTree() || ProgramActive(CiteKey) != d) return; Liste(); Links(); });
        }

        Control mitteInhalt = v.Ansicht switch { "verzeichnis" => CiVerzeichnis(d), "zitate" => CiAlleZitate(d), _ => Tabelle() };
        Control Tabelle()
        {
            liste = T29List(new ListBox { Name = "cite-list", ItemsSource = zeilen, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) }); AutomationProperties.SetName(liste, "Quellen");
            liste.ItemTemplate = new FuncDataTemplate<CiZeile>((z, _) => z is null ? new Panel() : CiZeileBild(z));
            liste.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<ListBoxItem>(x)) { Setters = { new Avalonia.Styling.Setter(PaddingProperty, new Thickness(8, 5)) } });
            liste.SelectionChanged += (_, _) => { if (still || liste.SelectedItem is not CiZeile z || z.Id == v.Sel) return; EingabenFuersSichern(); v.Sel = z.Id; var frage = _wechselFrage.ContainsKey(CiteKey); if (EingabeHaeltWechsel(CiteKey, nachKlick: true)) return; if (frage) SeiteNeu(CiteKey); else Rechts(); }; // T-0829f3: eine beantwortete Frage verschwindet
            liste.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key == Key.Delete && v.Sel is { } id && CiteSources(d).Any(s => s.Id == id)) { e.Handled = true; _ciFokus = "cite-list"; ProgramRun(CiteKey, () => CiteRemove(d, id)); } }, RoutingStrategies.Tunnel);
            var kopf = new Grid { ColumnDefinitions = new ColumnDefinitions(CiSpalten), Margin = new Thickness(9, 0, 9, 4) }; var c = 0;
            foreach (var (id, label) in CiteKit.SortKeys)
            {
                var k = id; var on = v.Sort == id; var b = new Button { Name = "cite-sort-" + id, Content = new TextBlock { Text = label + (on ? v.Ab ? "  ↓" : "  ↑" : ""), FontSize = Schrift.Hilfe, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, Foreground = on ? Text : T29Muted, TextTrimming = TextTrimming.CharacterEllipsis }, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0, 0, 8, 0), Height = Raster.KnopfKlein, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center };
                AutomationProperties.SetName(b, $"Nach {label} sortieren" + (on ? v.Ab ? ", absteigend" : ", aufsteigend" : "")); ToolTip.SetTip(b, "Nach " + label + " sortieren");
                b.Click += (_, _) => { if (v.Sort == k) v.Ab = !v.Ab; else { v.Sort = k; v.Ab = false; } _ciFokus = "cite-sort-" + k; Show(CiteKey); };
                Grid.SetColumn(b, c++); kopf.Children.Add(b);
            }
            DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top); var strich = new Border { Height = 1, Background = Edge }; DockPanel.SetDock(strich, Avalonia.Controls.Dock.Top);
            return new DockPanel { Children = { kopf, strich, new Panel { Children = { liste, leer } } } };
        }

        Liste(); Links(); Rechts();
        var mitte = CiMitte(d, all, mitteInhalt, anzahl, Liste);
        var links = T29Pane(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new StackPanel { Spacing = Raster.A12, Margin = new Thickness(0, 0, Raster.A12, 0), Children = { linksOben, CiSammlungFeld(d) } } }, "cite-side");
        var grid = new Grid { Name = "cite-work", Children = { links, mitte, rechtsRahmen } }; var outer = new ScrollViewer { Name = "cite-scroll", Content = grid, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        bool? schmal = null;
        void Arrange(Size s)
        {
            var n = s.Width < 940; if (n) mitte.Height = Math.Clamp(s.Height - 24, 320, 560); if (schmal == n) return; schmal = n;
            outer.VerticalScrollBarVisibility = n ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            grid.ColumnDefinitions = new ColumnDefinitions(n ? "*" : "204,8,*,8,368"); grid.RowDefinitions = new RowDefinitions(n ? "Auto,8,Auto,8,Auto" : "*"); grid.Margin = new Thickness(0, 0, n ? 12 : 0, 0);
            if (!n) mitte.Height = double.NaN;
            void At(Control x, int col, int row) { Grid.SetColumn(x, n ? 0 : col); Grid.SetRow(x, n ? row : 0); }
            At(mitte, 2, 0); At(rechtsRahmen, 4, 2); At(links, 0, 4);
        }
        Arrange(new(1200, 700)); outer.SizeChanged += (_, e) => Arrange(e.NewSize);
        T29Refocus(outer, CiteKey, d, () => { var f = _ciFokus; _ciFokus = null; return f; });
        return WorkSurface.Mark(outer, "Sammlungen und Schlagwörter, sortierbare Quellenliste, Angaben mit Zitaten, Notizen und Anhängen (wie Zotero)");
    }

    static Control CiZeileBild(CiZeile z)
    {
        static TextBlock T(string s, bool blass = false) => new() { Text = s, Foreground = blass ? T29Muted : Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 8, 0) };
        var zeile = new Grid { ColumnDefinitions = new ColumnDefinitions(CiSpalten), Children = { T(z.Person.Length > 0 ? z.Person : "Ohne Person", z.Person.Length == 0), Pos(T(z.Titel, z.Titel == "Ohne Titel"), 1), Pos(T(z.Jahr), 2), Pos(T(z.Art, true), 3) } };
        var sp = new StackPanel { Spacing = 2, Background = Brushes.Transparent, Children = { zeile } };
        var mehr = string.Join(" · ", new[] { z.Zitate == 0 ? "" : z.Zitate == 1 ? "1 Zitat" : z.Zitate + " Zitate", z.Dateien == 0 ? "" : z.Dateien == 1 ? "1 Datei" : z.Dateien + " Dateien" }.Where(x => x.Length > 0));
        if (mehr.Length > 0) sp.Children.Add(T29Text(null, mehr)); foreach (var h in z.Hinweis.Split('\n')) if (h.Length > 0) sp.Children.Add(new TextBlock { Text = h, Foreground = T29Warn, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis });
        ToolTip.SetTip(sp, z.Titel); return sp;
    }

    Border CiMitte(ProgramDocument d, List<CiteKit.Source> all, Control inhalt, TextBlock anzahl, Action liste)
    {
        var v = CiS(d); var kopf = new StackPanel { Spacing = Raster.A8, Margin = new Thickness(0, 0, 0, Raster.A8) }; DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top);
        if (v.Gerichtet.Length > 0) kopf.Children.Add(CiHinweis("cite-gerichtet", "⚠ " + v.Gerichtet, T29Btn("cite-gerichtet-ok", "Verstanden", () => { v.Gerichtet = ""; Show(CiteKey); })));
        var neu = T29Btn("cite-new", "Neue Quelle", () => { }, "Buch, Buchbeitrag, Artikel oder Webseite anlegen"); neu.Classes.Add("accent"); neu.Classes.Add("haupt"); neu.FontWeight = FontWeight.SemiBold;
        MenuItem M(string n, string t, Action a) { var m = new MenuItem { Name = n, Header = t }; m.Click += (_, _) => a(); return m; }
        var menu = new MenuFlyout(); foreach (var (id, label) in new[] { ("buch", "Buch"), ("beitrag", "Buchbeitrag (Kapitel in einem Sammelband)"), ("artikel", "Artikel in einer Zeitschrift"), ("webseite", "Webseite") }) { var k = id; menu.Items.Add(M("cite-new-" + id, label, () => ProgramRun(CiteKey, () => CiteAdd(d, k)))); }
        menu.Items.Add(new Separator()); menu.Items.Add(M("cite-new-file", "Aus Datei einlesen (BibTeX, RIS) …", () => _ = CiPickImport(d))); menu.Items.Add(M("cite-new-research", "Aus „Sicher recherchieren“ übernehmen", () => ProgramRun(CiteKey, () => CiteFromResearch(d)))); neu.Flyout = menu;

        var laeuft = v.Abruf is not null; var doi = new TextBox { Name = "cite-p-doi", Text = v.Doi, PlaceholderText = "Quelle aus DOI, z. B. 10.1038/nature14539", FontSize = Schrift.Text, IsEnabled = !laeuft }; AutomationProperties.SetName(doi, "Quelle aus DOI"); ToolTip.SetTip(doi, "Holt Autor, Titel, Jahr und Zeitschrift bei Crossref (öffentlich, ohne Konto)");
        var holen = T29Btn("cite-doi-get", "Angaben holen", () => _ = CiteFromDoiAsync(d, doi.Text ?? ""), _core.Offline ? "Offline-Modus: kein Abruf" : "Fragt Crossref im Internet nach dieser DOI"); holen.IsEnabled = !_core.Offline; holen.IsVisible = !laeuft;
        doi.TextChanged += (_, _) => v.Doi = doi.Text ?? ""; doi.KeyDown += (_, e) => { if (e.Key == Key.Enter && holen.IsEnabled && v.Abruf is null) { e.Handled = true; _ = CiteFromDoiAsync(d, doi.Text ?? ""); } };
        var stopp = T29Btn("cite-doi-cancel", "Abbrechen", () => v.Abruf?.Cancel(), "Der Abruf bei Crossref läuft"); stopp.IsVisible = laeuft;
        kopf.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = Raster.A8, Children = { neu, Pos(doi, 1), Pos(new Panel { Children = { holen, stopp } }, 2) } });

        var suche = new TextBox { Name = "cite-search", Text = v.Suche, PlaceholderText = "Suchen in Angaben, Notizen und Schlagwörtern", FontSize = Schrift.Text }; AutomationProperties.SetName(suche, "Quellen durchsuchen");
        suche.TextChanged += (_, _) => { if (v.Suche == (suche.Text ?? "")) return; v.Suche = suche.Text ?? ""; if (v.Ansicht == "liste") liste(); else { _ciFokus = null; SeiteNeu(CiteKey); } };
        suche.KeyDown += (_, e) => { if (e.Key == Key.Escape && suche.Text?.Length > 0) { suche.Text = ""; e.Handled = true; } };
        var stil = BueroCombo(CiteKey, "cite-style", CiteKit.Styles, CiStyle(d), s => d.Set("style", s, "Stil")); stil.FontSize = Schrift.Text; AutomationProperties.SetName(stil, "Zitierstil"); ToolTip.SetTip(stil, "Zitierstil für alle Quellen");
        kopf.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Raster.A8, Children = { suche, Pos(stil, 1) } });
        var sicht = new WrapPanel(); foreach (var (id, label) in new[] { ("liste", "Quellen"), ("verzeichnis", "Literaturverzeichnis"), ("zitate", "Alle Zitate") }) { var k = id; var b = ArenaToggle("cite-view-" + id, label, v.Ansicht == id, label, () => { v.Ansicht = k; Show(CiteKey); }); b.Margin = new Thickness(0, 0, 6, 0); sicht.Children.Add(b); }
        kopf.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Raster.A8, Children = { sicht, Pos(anzahl, 1) } });

        if (all.Count == 0)
        {
            var t = T29Text("cite-empty", "Noch keine Quellen. Leg eine an, hol dir die Angaben über eine DOI oder lies eine Datei aus Zotero oder Citavi ein.", null, Schrift.Text); t.TextAlignment = TextAlignment.Center;
            inhalt = new StackPanel { Spacing = Raster.A12, MaxWidth = 420, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = { t, new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, Children = { CiRand(T29Btn("cite-empty-file", "Datei einlesen …", () => _ = CiPickImport(d))), CiRand(T29Btn("cite-empty-research", "Aus der Recherche übernehmen", () => ProgramRun(CiteKey, () => CiteFromResearch(d)))) } } } };
        }
        return T29Pane(new DockPanel { Margin = new Thickness(0, 0, Raster.A8, 0), Children = { kopf, inhalt } }, "cite-middle");
    }

    static Button CiRand(Button b) { b.Margin = new Thickness(0, 0, 6, 6); return b; }

    /// <summary>Literaturverzeichnis der gezeigten Quellen – virtualisiert, damit auch Tausende Einträge sofort da sind.</summary>
    Control CiVerzeichnis(ProgramDocument d)
    {
        var all = CiteSources(d); var style = CiStyle(d); var ids = CiGefiltert(d, all).Select(s => s.Id).ToHashSet(); var lines = CiteKit.Bibliography(CiteKit.Distinct(all).Where(s => ids.Contains(s.Id)), style);
        var copy = T29Btn("cite-bib-copy", "Verzeichnis kopieren", () => { ResearchCopy(string.Join("\n\n", lines.Select(CiteKit.Plain))); DokMeldung(CiteKey, d, "✓ Literaturverzeichnis kopiert."); SeiteNeu(CiteKey); }, "Die gezeigten Quellen als Text"); copy.IsEnabled = lines.Count > 0; copy.HorizontalAlignment = HorizontalAlignment.Left; copy.Margin = new Thickness(0, Raster.A8, 0, 0); DockPanel.SetDock(copy, Avalonia.Controls.Dock.Bottom);
        var l = T29List(new ListBox { Name = "cite-bibliography", ItemsSource = lines, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), ItemTemplate = new FuncDataTemplate<string>((md, _) => CiRich(md ?? "")) }); AutomationProperties.SetName(l, "Literaturverzeichnis");
        return new DockPanel { Children = { copy, l } };
    }

    sealed record CiZitatZeile(CiteKit.Quote Q, string Text, string Note);
    Control CiAlleZitate(ProgramDocument d)
    {
        var all = CiteSources(d); var style = CiStyle(d); var shown = CiGefiltert(d, all).Select((s, i) => (s.Id, i)).GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.First().i); var dist = CiteKit.Distinct(all).GroupBy(s => s.Id).ToDictionary(g => g.Key, g => g.First());
        var rows = CiteQuotes(d).Where(q => shown.ContainsKey(q.SourceId)).OrderBy(q => shown[q.SourceId]).Select(q => new CiZitatZeile(q, CiteKit.QuoteLine(q, dist[q.SourceId], style), q.Note)).ToList();
        if (rows.Count == 0) { var t = T29Text("cite-quotes-none", "Hier stehen alle Zitate der gezeigten Quellen. Du sammelst sie rechts bei einer Quelle unter „Zitate“.", null, Schrift.Text); t.VerticalAlignment = VerticalAlignment.Top; return t; }
        var l = T29List(new ListBox { Name = "cite-quotes", ItemsSource = rows, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) }); AutomationProperties.SetName(l, "Alle Zitate");
        l.ItemTemplate = new FuncDataTemplate<CiZitatZeile>((r, _) => r is null ? new Panel() : new StackPanel { Spacing = 2, Background = Brushes.Transparent, Children = { new TextBlock { Text = r.Text, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }, T29Text(null, r.Note) } });
        l.SelectionChanged += (_, _) => { if (l.SelectedItem is CiZitatZeile z) { var v = CiS(d); EingabenFuersSichern(); v.Sel = z.Q.SourceId; v.Tab = "zitate"; SeiteNeu(CiteKey); } };
        return l;
    }

    // ---------------- links ----------------

    Control CiFilterSpalte(ProgramDocument d)
    {
        var v = CiS(d); var all = CiteSources(d); var style = CiStyle(d); var sp = new StackPanel { Name = "cite-filters", Spacing = 2 };
        Button Zeile(string id, string filter, string label, int n, IBrush? farbe = null)
        {
            var on = v.Filter == filter; var zahl = T29Text(null, n.ToString("N0", De), on ? Text : null); zahl.TextWrapping = TextWrapping.NoWrap; zahl.VerticalAlignment = VerticalAlignment.Center;
            var b = new Button { Name = id, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, Height = Raster.KnopfKlein, Padding = new Thickness(8, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = on ? T29Inner : Brushes.Transparent, BorderBrush = on ? PickedRim() : Brushes.Transparent, BorderThickness = new Thickness(1),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6, Children = { new TextBlock { Text = label, Foreground = farbe ?? Text, FontSize = Schrift.Text, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }, Pos(zahl, 1) } } };
            AutomationProperties.SetName(b, $"{label}, {n}" + (on ? ", gewählt" : "")); ToolTip.SetTip(b, label);
            b.Click += (_, _) => { v.Filter = filter; _ciFokus = id; Show(CiteKey); }; sp.Children.Add(b); return b;
        }
        void Kopf(string t) { var k = T29Text(null, t, null, Schrift.Hilfe, true); k.Margin = new Thickness(8, sp.Children.Count == 0 ? 0 : 12, 0, 4); sp.Children.Add(k); }
        Kopf("Sammlungen"); Zeile("cite-col-all", "alle", "Alle Quellen", all.Count); var cols = CiSammlungen(d, all); for (var i = 0; i < cols.Count; i++) { var c = cols[i]; Zeile("cite-col-" + i, "s:" + c, c, all.Count(s => CiteKit.Has(s.Collections, c))); }
        if (cols.Count > 0 && all.Count(s => CiteKit.Lines(s.Collections).Count == 0) is var ohne and > 0) Zeile("cite-col-none", "ohne", "Ohne Sammlung", ohne);
        var luecken = all.Count(s => CiteKit.Missing(s, style).Count > 0); var doppelt = CiteKit.Duplicates(all).Sum(g => g.Count); var ki = all.Count(CiteKit.FromKi);
        if (luecken + doppelt + ki > 0 || v.Filter is "luecken" or "doppelt" or "ki")
        {
            Kopf("Zu prüfen"); if (luecken > 0 || v.Filter == "luecken") Zeile("cite-check-missing", "luecken", "Unvollständig", luecken); if (doppelt > 0 || v.Filter == "doppelt") Zeile("cite-check-dups", "doppelt", "Doppelt", doppelt); if (ki > 0 || v.Filter == "ki") Zeile("cite-check-ki", "ki", "Von der KI", ki);
        }
        var tags = all.SelectMany(s => CiteKit.Lines(s.Tags)).GroupBy(t => t, StringComparer.CurrentCultureIgnoreCase).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Create(De, true)).ToList();
        if (tags.Count > 0)
        {
            Kopf("Schlagwörter"); var wrap = new WrapPanel { Name = "cite-tags", Margin = new Thickness(4, 0, 0, 0) }; var n = 0;
            foreach (var g in tags.OrderByDescending(g => v.Tags.Contains(g.Key)).Take(60))
            {
                var t = g.Key; var on = v.Tags.Contains(t); var b = ArenaToggle("cite-tag-" + n++, KreativSafe.Cut(t, 40), on, $"{t} ({g.Count()})", () => { if (!v.Tags.Remove(t)) v.Tags.Add(t); Show(CiteKey); }); b.Height = Raster.KnopfKlein; b.Padding = new Thickness(8, 0); b.Margin = new Thickness(0, 0, 4, 4); b.MaxWidth = 170; AutomationProperties.SetName(b, $"Schlagwort {t}, {g.Count()}"); wrap.Children.Add(b);
            }
            sp.Children.Add(wrap); if (tags.Count > 60) sp.Children.Add(T29Text(null, $"{tags.Count - 60} seltenere findest du über die Suche."));
        }
        return sp;
    }

    /// <summary>Kurzes Eingabefeld, dessen Text mit Eingabetaste, beim Verlassen und vor dem Speichern übernommen wird. Esc verwirft.</summary>
    TextBox CiKurz(ProgramDocument d, string? quelle, string name, string label, string hint, string start, Action<string> nimm)
    {
        var t = new TextBox { Name = name, Text = start, PlaceholderText = hint, FontSize = Schrift.Text }; AutomationProperties.SetName(t, label); var fertig = start; OffeneEingaben.Ursprung(t, start);
        // T-0829f2: Lehnt Trendo den Text ab, gilt er nicht als übernommen und bleibt im Feld
        void Nimm(bool neu) { var x = (t.Text ?? "").Trim(); if (x == fertig || x.Length == 0) return; var vorher = fertig; fertig = x; try { nimm(x); } catch { fertig = vorher; throw; } if (neu) SeiteNeu(CiteKey); }
        // T-0830d: auch zurücknehmen, was das Autosichern davon schon angelegt oder umbenannt hat
        void Verwerfen() { if (!OffeneEingaben.Zurueck(t)) { t.Text = start; return; } t.Text = fertig = OffeneEingaben.Ursprung(t); if (name == "cite-col-rename") CiS(d).Filter = "s:" + fertig; SeiteNeu(CiteKey); }
        t.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _ciFokus = name; EingabeVerlassen(t, () => Nimm(true)); } else if (e.Key == Key.Escape) { e.Handled = true; Verwerfen(); } };
        t.LostFocus += (_, _) => { if (t.IsAttachedToVisualTree() && !OffeneEingaben.FokusImMenue(t)) EingabeVerlassen(t, () => Nimm(true)); };
        OffeneEingaben.Anmelden(t, _ => Nimm(false), () => t.Text = start); var fokus = false; t.GotFocus += (_, _) => fokus = true; t.LostFocus += (_, _) => fokus = false;
        // T-0829f3: Nimmt das Neuzeichnen das Feld weg, gilt der Text trotzdem; passt er nicht, steht er danach wieder da
        t.DetachedFromVisualTree += (_, _) => { if ((t.Text ?? "").Trim() is { Length: > 0 } x && x != fertig) EingabeAbloesen(t, d.Id, fokus, () => DokNimm(CiteKey, () => { Nimm(false); SeiteNeu(CiteKey); })); };
        CiPruefen(t, d, quelle, x => { if (x.Trim() is { Length: > 0 } y && y != start) CiPasst(y, CiMaxName, name == "cite-tag-new" ? "Schlagwort" : "Sammlung"); }, () => start, name == "cite-col-rename");
        return t;
    }

    Control CiSammlungFeld(ProgramDocument d)
    {
        var v = CiS(d); var sp = new StackPanel { Spacing = Raster.A8 };
        if (v.Filter.StartsWith("s:", StringComparison.Ordinal))
        {
            var alt = v.Filter[2..]; sp.Children.Add(ImgFeld("Gewählte Sammlung", CiKurz(d, null, "cite-col-rename", "Sammlung umbenennen", "Name", alt, n => CiteCollectionRename(d, alt, n))));
            sp.Children.Add(CiLinks(T29Btn("cite-col-remove", "Sammlung auflösen", () => ProgramRun(CiteKey, () => CiteCollectionRename(d, alt, null)), "Die Quellen bleiben erhalten")));
        }
        sp.Children.Add(CiKurz(d, null, "cite-col-new", "Neue Sammlung", "Neue Sammlung", "", n => { OffeneEingaben.VonVorn(); CiteCollectionAdd(d, n); })); // T-0830d: sonst bliebe nach dem Autosichern auch die halb getippte Sammlung
        return sp;
    }
    static Button CiLinks(Button b) { b.HorizontalAlignment = HorizontalAlignment.Left; return b; }

    // ---------------- rechts ----------------

    Control CiRechts(ProgramDocument d, Action geaendert)
    {
        var v = CiS(d); var all = CiteSources(d); var sel = all.FirstOrDefault(s => s.Id == v.Sel);
        if (sel is null) return T29Text("cite-noselection", all.Count == 0 ? "Hier trägst du die Angaben ein, sobald es eine Quelle gibt." : "Wähle eine Quelle aus der Liste.", null, Schrift.Text);
        var id = sel.Id; var style = CiStyle(d); var kopf = new StackPanel { Spacing = Raster.A8, Margin = new Thickness(0, 0, Raster.A8, Raster.A8) }; DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top);
        // so steht die Quelle im Verzeichnis
        var preview = CiRich("", "cite-preview"); var warn = T29Text("cite-missing", "");
        void Vorschau()
        {
            var alle = CiteSources(d); var cur = alle.FirstOrDefault(x => x.Id == id); if (cur is null) return;
            var ganz = CiteKit.Format(CiteKit.Distinct(alle).First(x => x.Id == id), style); CiRichSetzen(preview, ganz.Length > 20_000 ? KreativSafe.Cut(ganz, 20_000) + " … (gekürzte Vorschau, kopiert wird alles)" : ganz);
            var m = CiteKit.Missing(cur, style);
            warn.Text = m.Count > 0 ? "⚠ Fehlt für diesen Stil: " + string.Join(", ", m) : "✓ Vollständig für diesen Stil."; warn.Foreground = m.Count > 0 ? T29Warn : T29Good;
        }
        Vorschau();
        kopf.Children.Add(new Border { Padding = new Thickness(Raster.A12, Raster.A8), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = T29Inner, Child = new StackPanel { Spacing = 6, Children = { new ScrollViewer { MaxHeight = 120, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = preview }, warn, new WrapPanel { Children = { CiRand(T29Btn("cite-copy", "Angabe kopieren", () => { EingabenFuersSichern(); CiKopiere(d, false); }, "So steht sie im Literaturverzeichnis")), CiRand(T29Btn("cite-copy-intext", "Beleg kopieren", () => { EingabenFuersSichern(); CiKopiere(d, true); }, CiteKit.InText(CiteKit.Distinct(all).First(x => x.Id == id), style))) } } } } });
        if (CiteKit.FromKi(sel)) kopf.Children.Add(CiHinweis("cite-ki", "⚠ Diese Angaben stammen von der KI und sind ungeprüft. Vergleich sie mit der echten Quelle.", T29Btn("cite-ki-ok", "Habe ich geprüft", () => ProgramRun(CiteKey, () => CiteKiChecked(d, id)))));
        if (v.Eins?.Id != id && CiteKit.Duplicates(all).FirstOrDefault(g => g.Any(s => s.Id == id)) is { } dup) kopf.Children.Add(CiHinweis("cite-dup", $"⚠ {dup.Count}-mal vorhanden.", T29Btn("cite-merge", "Zusammenführen", () => ProgramRun(CiteKey, () => CiteMergeStart(d, id)), "Unterscheiden sich die Angaben, wählst du zuerst, welche gelten. Zitate, Notizen, Anhänge und Schlagwörter kommen zusammen.")));
        if (v.Eins is { } eins) { if (eins.Id == id && CiGleiche(d, id) is { Count: > 0 } g && CiteKit.Differences(g) is { Count: > 0 } ab) return new DockPanel { Children = { kopf, CiEins(d, id, g.Count, ab, eins.Wahl) } }; v.Eins = null; }
        if (sel.Origin.Length > 0) { var o = T29Text("cite-origin", "Herkunft: " + sel.Origin); o.MaxLines = 3; o.TextTrimming = TextTrimming.CharacterEllipsis; ToolTip.SetTip(o, sel.Origin); kopf.Children.Add(o); }
        var mine = CiteQuotes(d).Where(q => q.SourceId == id).ToList(); var dateien = CiteKit.Lines(sel.Files);
        var reiter = new WrapPanel(); foreach (var (t, label) in new[] { ("angaben", "Angaben"), ("zitate", mine.Count > 0 ? $"Zitate ({mine.Count})" : "Zitate"), ("notizen", "Notizen"), ("anhaenge", dateien.Count > 0 ? $"Anhänge ({dateien.Count})" : "Anhänge") })
        { var k = t; var b = ArenaToggle("cite-tab-" + t, label, v.Tab == t, label, () => { EingabenFuersSichern(); v.Tab = k; Show(CiteKey); }); b.Padding = new Thickness(9, 0); b.Margin = new Thickness(0, 0, 4, 4); reiter.Children.Add(b); }
        kopf.Children.Add(reiter);

        void Feldaenderung() { Vorschau(); geaendert(); }
        var sp = new StackPanel { Name = "cite-tab", Spacing = Raster.A8, Margin = new Thickness(0, 0, Raster.A12, 0) };
        switch (v.Tab) { case "zitate": CiZitate(d, sel, mine, sp); break; case "notizen": CiNotizen(d, sel, sp, Feldaenderung); break; case "anhaenge": CiAnhaenge(d, sel, dateien, sp); break; default: CiAngaben(d, sel, sp, Feldaenderung); break; }
        return new DockPanel { Children = { kopf, new ScrollViewer { Content = sp, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } };
    }

    /// <summary>T-0829f2: Doppelte mit verschiedenen Angaben – die Person wählt je Angabe, was gilt. Der Vorschlag steht oben; nichts geht verloren.</summary>
    Control CiEins(ProgramDocument d, string id, int wieViele, List<(string Key, string Label, List<string> Values)> ab, Dictionary<string, string> wahl)
    {
        var sp = new StackPanel { Name = "cite-merge-choice", Spacing = Raster.A12, Margin = new Thickness(0, 0, Raster.A12, 0) };
        sp.Children.Add(T29Text(null, $"Was gilt für die {wieViele} Einträge?", Text, Schrift.Zwischentitel, true)); sp.Children.Add(T29Text(null, "Was du nicht wählst, schreibt Trendo in die Notizen. Zitate, Notizen, Anhänge, Schlagwörter und Sammlungen kommen zusammen."));
        foreach (var (key, label, werte) in ab)
        {
            if (!wahl.TryGetValue(key, out var w) || !werte.Contains(w)) wahl[key] = werte[0]; var feld = new StackPanel { Spacing = 0 }; var i = 0;
            foreach (var wert in werte)
            {
                var zeigen = key == "kind" ? CiteKit.Kinds.FirstOrDefault(k => k.Id == wert).Label ?? wert : key == "accessed" && CiteKit.Date(wert) is { } dt ? dt.ToString("dd.MM.yyyy", De) : wert;
                if (zeigen.Length > 600) zeigen = KreativSafe.Cut(zeigen, 600) + $" … ({wert.Length.ToString("N0", De)} Zeichen)"; // nur die Anzeige; übernommen wird der ganze Wert
                var r = new RadioButton { Name = $"cite-m-{key}-{i++}", GroupName = "cite-m-" + key, IsChecked = wahl[key] == wert, MinHeight = 28, Content = new TextBlock { Text = zeigen, TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text, Foreground = Text } };
                AutomationProperties.SetName(r, label + ": " + zeigen); r.IsCheckedChanged += (_, _) => { if (r.IsChecked != true || wahl[key] == wert) return; if (NurPersonSperre(CiteKey, "Was gilt beim Zusammenführen")) UiThread.Post(() => SeiteNeu(CiteKey)); else wahl[key] = wert; }; feld.Children.Add(r); // T-0829f3: Claude entscheidet das nicht für die Person
            }
            sp.Children.Add(ImgFeld(label, feld));
        }
        var tun = T29Btn("cite-merge-do", "Zusammenführen", () => ProgramRun(CiteKey, () => CiteMerge(d, id, new Dictionary<string, string>(wahl)))); var zurueck = T29Btn("cite-merge-cancel", "Getrennt lassen", () => { CiS(d).Eins = null; _ciFokus = "cite-merge"; DokMeldung(CiteKey, d, "Es wurde nichts geändert."); Show(CiteKey); });
        var fuss = new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { CiRand(tun), CiRand(zurueck) } }; DockPanel.SetDock(fuss, Avalonia.Controls.Dock.Bottom);
        return new DockPanel { Children = { fuss, new ScrollViewer { Content = sp, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } };
    }

    static Border CiHinweis(string name, string text, Button tun)
    {
        tun.VerticalAlignment = VerticalAlignment.Center; var t = T29Text(null, text, T29Warn); t.VerticalAlignment = VerticalAlignment.Center;
        return new Border { Name = name, BorderBrush = T29Warn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A8, 6), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Raster.A8, Children = { t, Pos(tun, 1) } } };
    }

    /// <summary>Feld der Quelle: schreibt beim Tippen mit (1 s Pause, Verlassen, vor jedem Befehl) und rührt die Seite nicht an.</summary>
    TextBox CiFeld(ProgramDocument d, string id, string key, string name, string label, string hint, string wert, Action danach, bool multi = false)
    {
        long schritt = 0; var t = BueroBox(name, wert, hint, w => DokNimm(CiteKey, () => { if (CiteSources(d).All(s => s.Id != id)) return; schritt = CiSetze(d, id, key, w, schritt); danach(); }), multi);
        CiteKit.Source Jetzt() => CiteSources(d).First(s => s.Id == id); CiPruefen(t, d, id, x => CiGrenze(Jetzt(), key, x), () => Js(CiJson(Jetzt())[key]));
        t.FontSize = Schrift.Text; AutomationProperties.SetName(t, label); ToolTip.SetTip(t, hint.Length > 0 ? hint : label); if (!multi) OnEnter(t, () => EingabenFuersSichern()); return t;
    }

    void CiAngaben(ProgramDocument d, CiteKit.Source sel, StackPanel sp, Action danach)
    {
        var art = BueroCombo(CiteKey, "cite-kind", CiteKit.Kinds, sel.Kind, k => CiteSet(d, sel.Id, "kind", k)); art.FontSize = Schrift.Text; art.HorizontalAlignment = HorizontalAlignment.Stretch; AutomationProperties.SetName(art, "Art der Quelle"); sp.Children.Add(ImgFeld("Art", art));
        var o = CiJson(sel); var kurz = new[] { "year", "volume", "issue", "pages", "edition", "place", "accessed" }; Grid? paar = null;
        foreach (var (key, label, hint, _) in CiFields.Where(f => f.Kinds.Contains(sel.Kind)))
        {
            var shown = Js(o[key]); if (key == "accessed" && CiteKit.Date(shown) is { } dt) shown = dt.ToString("dd.MM.yyyy", De);
            var feld = ImgFeld(label, CiFeld(d, sel.Id, key, "cite-f-" + key, label, hint, shown, danach));
            if (!kurz.Contains(key)) { paar = null; sp.Children.Add(feld); } // kurze Angaben stehen zu zweit nebeneinander
            else if (paar is null) sp.Children.Add(paar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = Raster.A8, Children = { feld } });
            else { paar.Children.Add(Pos(feld, 1)); paar = null; }
        }
        var tun = new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0) }; sp.Children.Add(tun);
        if (sel.Url.Trim().Length > 0 || CiteKit.ValidDoi(sel.Doi)) tun.Children.Add(CiRand(T29Btn("cite-open", "Im Lesemodus öffnen", () => ProgramRun(CiteKey, () => CiLesen(d)), "Öffnet die Adresse in „Sicher recherchieren“ (Internet)")));
        if (CiteKit.ValidDoi(sel.Doi)) { var b = CiRand(T29Btn("cite-doi-fill", "Aus DOI ergänzen", () => { EingabenFuersSichern(); _ = CiteFromDoiAsync(d, CiteSources(d).FirstOrDefault(s => s.Id == sel.Id)?.Doi ?? ""); }, "Holt die Angaben bei Crossref (Internet)")); b.IsEnabled = !_core.Offline && CiS(d).Abruf is null; tun.Children.Add(b); }
        tun.Children.Add(CiRand(T29Btn("cite-remove", "Quelle entfernen", () => ProgramRun(CiteKey, () => CiteRemove(d, sel.Id)), "Entf in der Liste. Strg+Z holt sie zurück.")));
        sp.Children.Add(T29Text("cite-hint", "APA 7 nach den deutschen Regeln (DGPs), Harvard nach „Cite Them Right“, DIN ISO 690 in einer verbreiteten Form. Prüfe die Vorgaben deiner Hochschule oder Redaktion. Einrichtungen als Autor in geschweiften Klammern: {Statistisches Amt}."));
    }

    void CiZitate(ProgramDocument d, CiteKit.Source sel, List<CiteKit.Quote> mine, StackPanel sp)
    {
        var id = sel.Id; var style = CiStyle(d); var dist = CiteKit.Distinct(CiteSources(d)).First(s => s.Id == id);
        for (var i = 0; i < mine.Count; i++)
        {
            var q = mine[i]; var x = T29IconBtn("cite-q-del-" + i, "Zitat entfernen", T29Cross, () => ProgramRun(CiteKey, () => CiSaveQuotes(d, CiteQuotes(d).Where(z => z.Id != q.Id), "Zitat entfernt")), 9); x.VerticalAlignment = VerticalAlignment.Top;
            var c = T29Btn("cite-q-copy-" + i, "Kopieren", () => { ResearchCopy(CiteKit.QuoteLine(q, dist, style)); DokMeldung(CiteKey, d, "✓ Zitat mit Beleg kopiert."); SeiteNeu(CiteKey); }, "Zitat mit Beleg kopieren"); c.Height = Raster.KnopfKlein; c.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetName(c, "Zitat mit Beleg kopieren");
            var text = new StackPanel { Spacing = 4, Children = { new SelectableTextBlock { Name = "cite-q-" + i, Text = CiteKit.QuoteLine(q, dist, style), Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap } } };
            if (q.Page.Length == 0) text.Children.Add(T29Text(null, "⚠ ohne Seitenangabe", T29Warn)); if (q.Note.Length > 0) text.Children.Add(T29Text(null, q.Note, CiteKit.KiMarke(q.Note) ? T29Warn : null)); text.Children.Add(c);
            sp.Children.Add(new Border { Background = T29Inner, CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8, Raster.A4, Raster.A8), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 4, Children = { text, Pos(x, 1) } } });
        }
        TextBox E(string feld, string name, string label, string hint, bool multi = false) { long s = 0; var t = BueroBox(name, CiEntwurf(d, id, feld), hint, w => DokNimm(CiteKey, () => { if (CiteSources(d).All(y => y.Id != id)) return; s = CiEntwurfSetzen(d, id, feld, w, s); ProgramGeaendert(CiteKey, d); }), multi); CiPruefen(t, d, id, x => CiEntwurfGrenze(d, id, feld, x), () => CiEntwurf(d, id, feld)); t.FontSize = Schrift.Text; AutomationProperties.SetName(t, label); return t; }
        var qt = E("text", "cite-q-text", "Zitat", "Wörtliches Zitat", true); var qp = E("page", "cite-q-page", "Seite", "Seite"); var qn = E("note", "cite-q-note", "Notiz zum Zitat", "Notiz (freiwillig)");
        sp.Children.Add(ImgFeld("Neues Zitat", qt)); sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("80,*"), ColumnSpacing = Raster.A8, Children = { qp, Pos(qn, 1) } });
        sp.Children.Add(CiLinks(T29Btn("cite-q-add", "Zitat hinzufügen", () => { _ciFokus = "cite-q-text"; ProgramRun(CiteKey, () => CiteAddQuote(d, id, qt.Text ?? "", qp.Text ?? "", qn.Text ?? "")); })));
        sp.Children.Add(T29Line());
        var claim = DokFeld(CiteKey, d, "claim", "cite-p-claim", "Aussage prüfen", "z. B. „Mulchen spart im Sommer Gießwasser.“", true); claim.MinHeight = 64; sp.Children.Add(ImgFeld("Aussage prüfen: Was soll die Quelle belegen?", claim));
        sp.Children.Add(CiLinks(T29Btn("cite-claude-now", "Mit Claude prüfen", () => ProgramRun(CiteKey, () => CiClaude(d)), "Claude sagt mit deinem Zugang, ob Quelle und Zitate die Aussage belegen")));
    }

    void CiNotizen(ProgramDocument d, CiteKit.Source sel, StackPanel sp, Action danach)
    {
        var id = sel.Id; var n = CiFeld(d, id, "notes", "cite-notes", "Notizen", "Eigene Gedanken zur Quelle", sel.Notes, danach, true); n.MinHeight = 140; sp.Children.Add(ImgFeld("Notizen", n));
        var tags = new WrapPanel(); var i = 0;
        foreach (var t in CiteKit.Lines(sel.Tags))
        {
            var x = T29IconBtn("cite-tag-del-" + i++, $"Schlagwort {t} entfernen", T29Cross, () => ProgramRun(CiteKey, () => CiteTag(d, id, t, false)), 8); x.Width = x.Height = 22; x.MinHeight = 0;
            tags.Children.Add(new Border { Background = T29Inner, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(8, 1, 2, 1), Margin = new Thickness(0, 0, 4, 4), Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { new TextBlock { Text = t, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 220, TextTrimming = TextTrimming.CharacterEllipsis }, x } } });
        }
        sp.Children.Add(ImgFeld("Schlagwörter", new StackPanel { Spacing = 4, Children = { tags, CiKurz(d, id, "cite-tag-new", "Neues Schlagwort", "Schlagwort, dann Eingabetaste", "", t => CiteTag(d, id, t, true)) } }));
        var cols = CiSammlungen(d, CiteSources(d)); var box = new StackPanel { Name = "cite-in", Spacing = 0 }; i = 0;
        foreach (var c in cols)
        {
            var cb = new CheckBox { Name = "cite-in-" + i++, Content = new TextBlock { Text = c, TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text, Foreground = Text }, IsChecked = CiteKit.Has(sel.Collections, c), MinHeight = 28 }; AutomationProperties.SetName(cb, "In Sammlung " + c);
            cb.IsCheckedChanged += (_, _) => { EingabenFuersSichern(); CiteInCollection(d, id, c, cb.IsChecked == true); danach(); }; box.Children.Add(cb);
        }
        sp.Children.Add(ImgFeld("Sammlungen", cols.Count == 0 ? T29Text(null, "Noch keine. Links unter „Neue Sammlung“ legst du eine an.") : box));
    }

    void CiAnhaenge(ProgramDocument d, CiteKit.Source sel, List<string> dateien, StackPanel sp)
    {
        var id = sel.Id; if (dateien.Count == 0) sp.Children.Add(T29Text("cite-files-none", "Häng PDFs, Texte oder Bilder an diese Quelle. Trendo merkt sich nur, wo die Datei liegt, und kopiert sie nicht."));
        for (var i = 0; i < Math.Min(dateien.Count, 100); i++)
        {
            var f = dateien[i]; var problem = CiAnhangProblem(f); var x = T29IconBtn("cite-file-del-" + i, $"{Path.GetFileName(f)} nicht mehr anhängen", T29Cross, () => ProgramRun(CiteKey, () => CiteDetach(d, id, f)), 9); ToolTip.SetTip(x, "Nicht mehr anhängen. Die Datei bleibt.");
            var name = new TextBlock { Text = Path.GetFileName(f) is { Length: > 0 } n ? n : KreativSafe.Cut(f, 80), Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis }; ToolTip.SetTip(name, f);
            var text = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { name } }; if (problem is not null) text.Children.Add(T29Text("cite-file-problem-" + i, "⚠ " + problem, T29Warn));
            var auf = T29Btn("cite-file-open-" + i, "Öffnen", () => { try { EingabenFuersSichern(); CiteOpenFile(f); } catch (InvalidOperationException e) { DokMeldung(CiteKey, d, e.Message); SeiteNeu(CiteKey); } }, f); auf.IsEnabled = problem is null; auf.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(auf, Path.GetFileName(f) + " öffnen");
            sp.Children.Add(new Border { Background = T29Inner, CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, 6, Raster.A4, 6), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = 6, Children = { text, Pos(auf, 1), Pos(x, 2) } } });
        }
        if (dateien.Count > 100) sp.Children.Add(T29Text("cite-files-more", $"… und {(dateien.Count - 100).ToString("N0", De)} weitere. Nimm oben welche weg, um sie zu sehen."));
        sp.Children.Add(CiLinks(T29Btn("cite-file-add", "Datei anhängen …", () => _ = CiPickAnhang(d, id))));
    }
}
