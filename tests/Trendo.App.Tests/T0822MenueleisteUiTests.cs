using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0822 (Wunsch 06.12.2026: „oben die Leiste, wo Datei usw. ist, reicht – die Knöpfe untendrunter sind zu viel … wie bei Windows“):
/// In der Programm-Hülle ist die Knopfleiste (Menüband mit Gruppen-Knöpfen) standardmäßig aus. Sie bleibt im Baum, ist aber unsichtbar;
/// jeder ihrer Befehle steht in der Menüleiste. „Ansicht ▸ Knopfleiste anzeigen“ holt sie zurück und wird gemerkt.
/// Der Hauptschritt steht ohne Knopfleiste als ein Knopf in der Kopfzeile („prog-next“), „… fehlt – Jetzt einrichten“ als Hinweiszeile über der Arbeitsfläche.</summary>
public class T0822Menueleiste_Ui(ITestOutputHelper log)
{
    static void Settle() { for (var i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs(); }

    /// <summary>Vier typische Programme aus dem Auftrag (Lebenslauf/Anschreiben, Künstlerstudio, Belege &amp; Spesen, Terminbuchung) plus Bild und Videoschnitt.</summary>
    public static readonly string[] Typisch = ["bewerbung-programm", "kuenstler-programm", "spesen-programm", "terminbuchung-programm", "bild", "schnitt"];

    static T? InPage<T>(MainWindow w, string name) where T : Control => w.ActivePageRoot!.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);
    static bool Shown(MainWindow w, string name) => w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().Any(c => c.Name == name && c.IsEffectivelyVisible);

    static ProgramDocument OpenDoc(MainWindow w, string key)
    {
        foreach (var old in w.Windows.Stack.Reverse().Skip(3).ToList()) w.CloseWindow(old.Id);
        while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0);
        w.Show(key);
        var d = w.ProgramNew(key, MainWindow.Programs[key].Templates.FirstOrDefault()?.Id);
        w.Show(key);
        if (w.Windows.Active is { Maximized: false } win) { w.Windows.ToggleMaximize(win.Id); w.Show(key); }
        Settle(); w.UpdateLayout(); Settle();
        return d;
    }

    /// <summary>Die Knopfleiste der offenen Seite (Trendo-Stil: „prog-ribbon“, im DAW-Aussehen in „prog-ribbon-strip“).</summary>
    static Control Band(MainWindow w) => InPage<Control>(w, "prog-ribbon") ?? throw new Xunit.Sdk.XunitException("keine Knopfleiste im Baum auf " + w.CurrentView);

    static bool InBandOff(Control c) => c.GetSelfAndLogicalAncestors().OfType<Control>().Any(a => a.Classes.Contains(MainWindow.BandOffClass));

    /// <summary>Alle Knöpfe der Knopfleiste – auch die unter „Mehr“ (Einfach); Inhalte anderer Klappfelder (Speichern unter, Versionen, Verlauf) öffnet der Menüeintrag selbst.</summary>
    static List<Button> BandButtons(Control band)
    {
        var l = new List<Button>();
        void Walk(Control root)
        {
            foreach (var b in root.GetLogicalDescendants().OfType<Button>().ToList())
            {
                if (b.Name == "prog-more") { if (b.Flyout is Flyout { Content: Control c }) Walk(c); continue; }
                l.Add(b);
            }
        }
        Walk(band);
        return l;
    }

    /// <summary>Knopf der Knopfleiste → Eintrag der Menüleiste mit derselben Wirkung (gleiche Kennung, wo der Handler derselbe ist).</summary>
    static string MenuIdOf(string button) => button switch
    {
        "prog-saveas-open" => "prog-saveas", // Klappfeld „Speichern unter …“ → derselbe Dateiauswahl-Weg
        "prog-stufe-erweitert" => "view-level-erweitert",
        "prog-stufe-profi" => "view-level-profi",
        _ when button.StartsWith("page-freeki-", StringComparison.Ordinal) => "help-" + button,
        _ => button,
    };

    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static List<MenuCmd> MenuEntries(MainWindow w) => w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? [.. m.SelectMany(t => Flat(t.Items)).Where(c => !c.IsSeparator)] : [];

    static double WorkspaceTop(MainWindow w) => InPage<Border>(w, "prog-workspace")!.TranslatePoint(new Point(0, 0), w)!.Value.Y;

    [AvaloniaFact(DisplayName = "T-0822: Menüband standardmäßig unsichtbar, alle Befehle in der Menüleiste, Umschalter wirkt und wird gemerkt")]
    public void Band_off_by_default_menu_has_all_toggle_remembered()
    {
        Assert.False(new UserSettings().Knopfleiste); // Standard der Einstellungen: aus
        var (w, _, root) = Ui.Open(knopfleiste: false); w.Width = 1600; w.Height = 1000;
        MainWindow? w2 = null;
        try
        {
            Assert.False(w.ProgramBand);
            Assert.False(UserSettings.Load(root).Knopfleiste);
            foreach (var level in new[] { UserLevel.Einfach, UserLevel.Erweitert, UserLevel.Profi })
            {
                w.ProgramSetLevel(level);
                foreach (var key in Typisch)
                {
                    OpenDoc(w, key);
                    var band = Band(w);
                    Assert.True(InBandOff(band), $"{key}/{UserLevel.Id(level)}: Knopfleiste nicht als ausgeschaltet gekennzeichnet");
                    Assert.False(band.IsEffectivelyVisible, $"{key}/{UserLevel.Id(level)}: Knopfleiste ist sichtbar");
                    Assert.Empty(band.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible)); // kein sichtbarer Knopf aus der Leiste
                    Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, $"{key}: keine sichtbare Menüleiste");
                    // alle Befehle der Knopfleiste stehen in der Menüleiste
                    var ids = MenuEntries(w).Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
                    var missing = BandButtons(band).Select(b => b.Name ?? "(ohne Namen)").Where(n => !ids.Contains(MenuIdOf(n))).ToList();
                    Assert.True(missing.Count == 0, $"{key}/{UserLevel.Id(level)}: nicht in der Menüleiste: {string.Join(", ", missing)}");
                    // ein sichtbarer Hinweis, wie man anfängt: erster Schritt, Hauptschritt in der Kopfzeile oder „Jetzt einrichten“
                    Assert.True(Shown(w, "prog-first-step") || Shown(w, "prog-next") || Shown(w, "prog-blocker-setup"), $"{key}/{UserLevel.Id(level)}: kein sichtbarer erster Schritt");
                    var off = WorkspaceTop(w);
                    // Vergleich: dieselbe Seite mit Knopfleiste – die Arbeitsfläche beginnt ohne sie weiter oben
                    w.ProgramBand = true; Settle(); w.UpdateLayout(); Settle();
                    Assert.True(Band(w).IsEffectivelyVisible, $"{key}: Knopfleiste lässt sich nicht einschalten");
                    Assert.False(Shown(w, "prog-next")); // mit Knopfleiste steht der Hauptschritt dort
                    var on = WorkspaceTop(w);
                    log.WriteLine($"{key}/{UserLevel.Id(level)}: Arbeitsfläche beginnt bei {off:0} px statt {on:0} px");
                    Assert.True(off < on, $"{key}/{UserLevel.Id(level)}: Arbeitsfläche ohne Knopfleiste bei {off:0}, mit {on:0}");
                    w.ProgramBand = false; Settle();
                    w.ProgramClose(key, 0);
                }
            }

            // Umschalter in der Menüleiste: Ansicht ▸ Knopfleiste anzeigen – wirkt sofort und wird gemerkt
            w.ProgramSetLevel(UserLevel.Erweitert);
            OpenDoc(w, "bild");
            var view = MenuEntries(w).Single(c => c.Id == "view-band");
            Assert.Equal("Knopfleiste anzeigen", view.Label);
            Assert.False(view.Checked!());
            var item = w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().Single(m => m.Name == "menu-view-band");
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle(); w.UpdateLayout(); Settle();
            Assert.True(w.ProgramBand);
            Assert.True(Band(w).IsEffectivelyVisible);
            Assert.False(InBandOff(Band(w)));
            Assert.True(UserSettings.Load(root).Knopfleiste, "Einstellung nicht gespeichert");
            Assert.True(MenuEntries(w).Single(c => c.Id == "view-band").Checked!());
            // neues Fenster mit denselben Einstellungen: Knopfleiste bleibt an
            w2 = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser"));
            w2.Show(); Settle();
            Assert.True(w2.ProgramBand);
            w2.Close(); w2 = null;
            // wieder aus – auch das wird gemerkt
            w.Show("bild"); Settle();
            w.ActiveMenuBar()!.GetLogicalDescendants().OfType<MenuItem>().Single(m => m.Name == "menu-view-band").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.False(w.ProgramBand);
            Assert.False(UserSettings.Load(root).Knopfleiste);
            Assert.False(Band(w).IsEffectivelyVisible);
        }
        finally { w2?.Close(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0822: über alle Hüllen-Programme und alle drei Stufen – jeder Knopf der (unsichtbaren) Knopfleiste steht in der Menüleiste, jeder Menüeintrag hat eine Wirkung, je Ansicht höchstens ein sichtbarer goldener Knopf")]
    public void Every_band_command_is_in_the_menu_for_all_programs()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); w.Width = 1600; w.Height = 1000;
        var bad = new List<string>(); int views = 0, cmds = 0;
        try
        {
            foreach (var level in new[] { UserLevel.Einfach, UserLevel.Erweitert, UserLevel.Profi })
            {
                w.ProgramSetLevel(level);
                foreach (var key in MainWindow.Programs.Keys.OrderBy(k => k, StringComparer.Ordinal).ToList())
                {
                    var spec = MainWindow.Programs[key];
                    OpenDoc(w, key); views++;
                    var where = $"{key}/{UserLevel.Id(level)}";
                    var band = Band(w);
                    if (band.IsEffectivelyVisible) bad.Add(where + ": Knopfleiste sichtbar");
                    var entries = MenuEntries(w);
                    var ids = entries.Select(c => c.Id).ToHashSet(StringComparer.Ordinal);
                    foreach (var b in BandButtons(band))
                    {
                        cmds++;
                        if (b.Name is null) bad.Add(where + ": Knopf ohne Namen in der Knopfleiste");
                        else if (!ids.Contains(MenuIdOf(b.Name))) bad.Add($"{where}: {b.Name} nicht in der Menüleiste");
                    }
                    // Befehle und Exporte des Programms (Ribbon, Exports) in jeder Stufe – „Einfach“ zeigt in den Menüs alles aus „Erweitert“
                    foreach (var c in spec.Ribbon.Where(g => UserLevel.Shows(Math.Max(level, UserLevel.Erweitert), spec.GroupLevels.GetValueOrDefault(g.Group))).SelectMany(g => g.Cmds)
                                 .Where(c => UserLevel.Shows(Math.Max(level, UserLevel.Erweitert), spec.LevelOf(c))))
                        if (!ids.Contains("prog-cmd-" + c.Name)) bad.Add($"{where}: Befehl {c.Name} fehlt im Menü");
                    foreach (var x in spec.Exports) if (!ids.Contains("prog-export-" + x.Name)) bad.Add($"{where}: Export {x.Name} fehlt im Menü");
                    if (level == UserLevel.Profi && !(ids.Contains("prog-history") && ids.Contains("prog-data"))) bad.Add(where + ": Verlauf/Projektdaten fehlen im Menü");
                    if (spec.Blocker?.Invoke(w.ProgramActive(key)!) is not null && !ids.Contains("prog-blocker-setup")) bad.Add(where + ": „Jetzt einrichten“ fehlt im Menü");
                    if (!ids.Contains("view-band")) bad.Add(where + ": „Knopfleiste anzeigen“ fehlt");
                    // jeder Eintrag wirkt: Blätter haben einen Handler; ohne Handler nur die ausgegrauten Platzhalter „Noch nichts gespeichert“/„Noch keine“
                    foreach (var e in entries.Where(e => e.Sub is null && e.Run is null && !e.Id.EndsWith("-none", StringComparison.Ordinal))) bad.Add($"{where}: Menüeintrag {e.Id} ohne Wirkung");
                    // sichtbar golden: höchstens einer in der Programmseite (die KI-Zeile „auftrag-…“ hat ihre eigene Regel, wie in DesignPaket4)
                    var gold = w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && MainWindow.IsGold(b) && !(b.Name ?? "").StartsWith("auftrag-", StringComparison.Ordinal)).Select(b => b.Name).ToList();
                    if (gold.Count > 1) bad.Add($"{where}: mehrere goldene Knöpfe: {string.Join(", ", gold)}");
                    // ein sichtbarer Hinweis, wie man anfängt
                    if (!(Shown(w, "prog-first-step") || Shown(w, "prog-next") || Shown(w, "prog-blocker-setup")) && (spec.Ribbon.Count > 0 || spec.Exports.Count > 0))
                        bad.Add(where + ": kein sichtbarer erster Schritt");
                    w.ProgramClose(key, 0);
                }
            }
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); }
        log.WriteLine($"{views} Ansichten, {cmds} Knöpfe der Knopfleiste mit der Menüleiste abgeglichen");
        Assert.True(views >= 3 * 30, $"nur {views} Ansichten");
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }

    [AvaloniaFact(DisplayName = "T-0822: ohne Knopfleiste – Hauptschritt in der Kopfzeile löst denselben Befehl aus wie der Menüeintrag, „Jetzt einrichten“ steht als Hinweiszeile und im Menü, Verlauf und Projektdaten öffnen aus dem Menü, Claude darf die Befehle weiter bedienen")]
    public void Main_step_blocker_flyouts_and_claude_without_band()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); w.Width = 1600; w.Height = 1000;
        try
        {
            // Hauptschritt: in jeder Stufe derselbe Befehl wie der Menüeintrag
            foreach (var level in new[] { UserLevel.Einfach, UserLevel.Profi })
            {
                w.ProgramSetLevel(level);
                var key = "spesen-programm"; var spec = MainWindow.Programs[key];
                OpenDoc(w, key);
                var main = spec.Ribbon.SelectMany(g => g.Cmds).First(c => c.Primary);
                var next = InPage<Button>(w, "prog-next")!;
                Assert.True(next.IsEffectivelyVisible);
                Assert.Equal(PlainWords.For(level, MainWindow.RibbonKey(main.Label).Label), next.Content as string);
                // golden, außer der leere Anfang hat einen eigenen ersten Schritt
                Assert.True(MainWindow.IsGold(next) || Shown(w, "prog-first-step"));
                Assert.Contains(MenuEntries(w), c => c.Id == "prog-cmd-" + main.Name);
                StartMenu_Ui.RealClick(w, next); // echter Mausklick an der Bildschirmstelle
                Assert.Equal(key, w.CurrentView);
                w.ProgramClose(key, 0);
            }

            // Blocker: Bild-KI ist im abgeschotteten Test nicht eingerichtet → Hinweiszeile über der Arbeitsfläche + Menüeintrag
            foreach (var level in new[] { UserLevel.Einfach, UserLevel.Erweitert })
            {
                w.ProgramSetLevel(level);
                OpenDoc(w, "bild-ki-programm");
                Assert.NotNull(MainWindow.Programs["bild-ki-programm"].Blocker?.Invoke(w.ProgramActive("bild-ki-programm")!));
                var setup = InPage<Button>(w, "prog-blocker-setup")!;
                Assert.True(setup.IsEffectivelyVisible, "„Jetzt einrichten“ nicht sichtbar");
                Assert.False(InBandOff(setup));
                Assert.True(MainWindow.IsGold(setup) || Shown(w, "prog-first-step")); // golden ist „Jetzt einrichten“, außer der erste Schritt des leeren Dokuments
                var ws = InPage<Border>(w, "prog-workspace")!;
                Assert.True(setup.TranslatePoint(new Point(0, 0), w)!.Value.Y < ws.TranslatePoint(new Point(0, 0), w)!.Value.Y, "Hinweis steht nicht über der Arbeitsfläche");
                var entry = MenuEntries(w).Single(c => c.Id == "prog-blocker-setup");
                Assert.True(entry.CanRun);
                entry.Run!(); Settle();
                Assert.Equal("ki-bibliothek", w.CurrentView); // derselbe Weg wie der Knopf
                w.Show("bild-ki-programm"); Settle();
                w.ProgramClose("bild-ki-programm", 0);
            }

            // Profi: Verlauf und Projektdaten (Klappfelder) öffnen aus dem Menü, obwohl ihre Knöpfe unsichtbar sind
            w.ProgramSetLevel(UserLevel.Profi);
            var d = OpenDoc(w, "spesen-programm");
            d.Edit("T-0822 Probe", x => x["t0822"] = 1); w.Show("spesen-programm"); Settle();
            foreach (var id in new[] { "prog-history", "prog-data" })
            {
                var btn = InPage<Button>(w, id)!;
                Assert.False(btn.IsEffectivelyVisible);
                var e = MenuEntries(w).Single(c => c.Id == id);
                Assert.True(e.CanRun, id + " im Menü gesperrt");
                e.Run!(); Settle();
                Assert.True(btn.Flyout!.IsOpen, id + ": Klappfeld nicht geöffnet");
                btn.Flyout.Hide(); Settle();
            }
            // Claude (Seite lesen/bedienen) behandelt Befehle der ausgeschalteten Knopfleiste als bedienbar – sie stehen ja in der Menüleiste
            var cmd = InPage<Button>(w, "prog-undo")!;
            Assert.False(cmd.IsEffectivelyVisible);
            Assert.True(MainWindow.ClaudeBedienbar(cmd));
            w.ProgramClose("spesen-programm", 0);
        }
        finally { w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0822: Bedienstile ohne Knopfleiste – Windows: Menüleiste, keine Knopfzeile; Mac: Befehle in der globalen Menüleiste, keine Werkzeugzeile; GNOME: Kopfleiste mit ☰, keine Werkzeugzeile – Menüeinträge lösen dieselben Befehle aus")]
    public void Os_styles_without_band()
    {
        var (w0, _, _) = Ui.Open(knopfleiste: false); MainWindow? w = null;
        static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }
        static bool Visible(MainWindow w, string name) => w.GetVisualDescendants().OfType<Control>().Any(c => c.Name == name && c.IsEffectivelyVisible);
        static bool InTree(MainWindow w, string name) => w.GetLogicalDescendants().OfType<Control>().Any(c => c.Name == name);
        try
        {
            w = Switch(w0, "windows"); w.Width = 1600; w.Height = 1000;
            Assert.False(w.ProgramBand);
            w.Show("bild"); Settle(); w.ProgramNew("bild"); w.Show("bild"); Settle();
            Assert.True(Visible(w, "prog-menubar"));
            Assert.True(InTree(w, "prog-ribbon")); Assert.False(Visible(w, "prog-ribbon")); Assert.False(Visible(w, "prog-cmd-img-zoom-fit"));
            w.ImgZoom = 0; w.GetLogicalDescendants().OfType<MenuItem>().First(m => m.Name == "menu-prog-cmd-img-zoom-100").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.Equal(1, w.ImgZoom);
            // Professionell: „Verlauf …“ öffnet aus der Menüleiste, obwohl sein Knopf in der ausgeschalteten Knopfleiste nicht im Bild hängt
            w.ProgramSetLevel(UserLevel.Profi); w.Show("bild"); Settle(); w.UpdateLayout(); Settle();
            var hist = w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "prog-history");
            var histEntry = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> wm } ? wm.SelectMany(t => Flat(t.Items)).Single(c => c.Id == "prog-history") : throw new Xunit.Sdk.XunitException("keine Menüleiste");
            Assert.True(histEntry.CanRun, "„Verlauf …“ im Windows-Stil gesperrt");
            histEntry.Run!(); Settle();
            Assert.True(hist.Flyout!.IsOpen); hist.Flyout.Hide(); Settle();
            w.ProgramSetLevel(UserLevel.Erweitert);
            // Mac: Menüs oben in der Menüleiste des Systems, keine Werkzeugzeile im Fenster
            w = Switch(w, "mac"); w.Show("bild"); Settle(); w.ProgramNew("bild"); w.Show("bild"); Settle(); Settle();
            Assert.True(InTree(w, "prog-toolbar")); Assert.False(Visible(w, "prog-toolbar"));
            Assert.True(Visible(w, "os-menu-prog-Ablage"));
            w.ImgZoom = 0; Assert.True(w.OsRunMenu("bild", "prog-cmd-img-zoom-100")); Settle(); Assert.Equal(1, w.ImgZoom);
            // GNOME: Kopfleiste mit Neu, Speichern und ☰; Werkzeugzeile darunter aus, ☰ enthält die Befehle
            w = Switch(w, "linux"); w.Show("bild"); Settle(); w.ProgramNew("bild"); w.Show("bild"); Settle();
            Assert.True(Visible(w, "prog-headerbar")); Assert.True(Visible(w, "prog-mainmenu"));
            Assert.False(Visible(w, "prog-cmd-img-zoom-fit"));
            var menu = (MenuFlyout)w.Find<Button>("prog-mainmenu").Flyout!;
            var zoom = menu.Items.OfType<MenuItem>().SelectMany(m => m.Items.OfType<MenuItem>()).First(m => m.Name == "menu-prog-cmd-img-zoom-100");
            w.ImgZoom = 0; zoom.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle(); Assert.Equal(1, w.ImgZoom);
        }
        finally
        {
            var t = w ?? w0;
            try { var back = Switch(t, "trendo"); back.Close(); } catch (InvalidOperationException) { }
        }
    }
}
