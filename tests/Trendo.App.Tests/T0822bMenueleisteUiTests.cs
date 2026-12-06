using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0822b (Wunsch 06.12.2026 „mache alles so, dass oben nur die Leisten sind wie bei Windows“): dieselbe Regel wie T-0822 für die Programme
/// außerhalb der Programm-Hülle (Text, Tabelle, Präsentation, CAD, Brief, Geld, 3D, Code, Editor, PDF, E-Mail und die angeschlossenen Programme).
/// Die Knopfreihe unter der Menüleiste ist standardmäßig unsichtbar (nur „Speichern“ bleibt), jeder ihrer Befehle steht in der Menüleiste der Titelleiste,
/// die Menüeinträge wirken wirklich, „Ansicht ▸ Knopfleiste anzeigen“ holt sie zurück. Mac und GNOME (dort ohne Menüleiste auf diesen Seiten) behalten sie.
/// Der Test hat eigene Namenslisten und eine eigene Beschriftungslogik – er hängt nicht an den Helfern, die er prüft.</summary>
public class T0822bMenueleiste_Ui(ITestOutputHelper log)
{
    static void Settle() { for (var i = 0; i < 6; i++) Dispatcher.UIThread.RunJobs(); }

    /// <summary>Seiten und ihre Knopfleisten-Teile (Namen; „^“ = das Panel um das benannte Element).</summary>
    public static readonly (string Key, string[] Band)[] Seiten =
    [
        ("text", ["text-ribbon-tabs", "text-new", "text-open", "text-pdf", "text-print", "text-undo", "text-redo", "text-find", "text-assist", "text-spell"]),
        ("tabelle", ["tabelle-ribbon"]),
        ("praesentation", ["praesentation-ribbon"]),
        ("cad", ["cad-ribbon"]),
        ("brief", ["letter-actions", "doc-actions"]),
        ("finanzen", ["geld-undo", "geld-redo"]),
        ("3d", ["^3d-open-file"]),
        ("code", ["ce-toolbar"]),
        ("editor", ["ed-bar"]),
        ("pdf", ["pdf-head"]),
        ("posteingang", ["inbox-bar"]),
    ];

    /// <summary>Angeschlossene Programme (ProgramLink): ihre Knöpfe Rückgängig/Wiederholen stehen in „Bearbeiten“ und sind ohne Knopfleiste unsichtbar.</summary>
    public static readonly string[] Angeschlossen = ["post", "kreativ-medien", "sendung", "musik-studio", "pdf", "editor"];

    static void Prepare(MainWindow w, string key)
    {
        w.Show(key); Settle();
        if (key == "tabelle") w.SheetNew("haushalt");
        if (key == "praesentation") w.DeckNew("vortrag");
        if (key == "posteingang" && w.MailAccountCfg is null) w.SetMailAccount("erika.muster@example.org", "Erika Muster", null); // ohne Passwort, offline: nur die Leiste des Posteingangs
        w.Show(key); Settle(); w.UpdateLayout(); Settle();
    }

    static Menu TitleMenu(MainWindow w) => w.GetVisualDescendants().OfType<Menu>().FirstOrDefault(m => m.Name == "prog-menubar" && m.IsEffectivelyVisible)
        ?? throw new Xunit.Sdk.XunitException("keine sichtbare Menüleiste auf " + w.CurrentView);

    static List<MenuTop> Model(MainWindow w) => TitleMenu(w).Tag is IEnumerable<MenuTop> m ? [.. m] : throw new Xunit.Sdk.XunitException("Menüleiste ohne Modell");

    static IEnumerable<MenuCmd> Flat(IEnumerable<MenuCmd> l) => l.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c]).Where(c => !c.IsSeparator);

    /// <summary>Die benannten Knopfleisten-Teile; ein fehlender Teil ist ein Fehler (nicht still übergangen), die übrigen Seiten werden trotzdem geprüft.</summary>
    static List<Control> Parts(MainWindow w, string[] names, List<string> fails)
    {
        var all = AllControls(w.ActivePageRoot!).ToList();
        var parts = new List<Control>();
        foreach (var n in names)
        {
            var c = all.FirstOrDefault(x => x.Name == n.TrimStart('^'));
            if (c is null) { fails.Add($"{w.CurrentView}: Knopfleisten-Teil „{n}“ fehlt"); continue; }
            parts.Add(n.StartsWith('^') ? (Control)c.Parent! : c);
        }
        return parts;
    }

    /// <summary>Alle Bedienelemente einer Seite, auch in Kontextmenüs und Klappfeldern.</summary>
    static IEnumerable<Control> AllControls(Control root)
    {
        var stack = new Stack<ILogical>(); stack.Push(root);
        while (stack.Count > 0)
        {
            var l = stack.Pop();
            if (l is Control c) yield return c;
            foreach (var ch in l.LogicalChildren) stack.Push(ch);
        }
    }

    static bool Keep(Control c) => c.Classes.Contains("knopfleiste-bleibt") || c.Name == "ed-save";

    /// <summary>Vom Programm selbst gezeigt (nicht von der Stufe ausgeblendet) – unsichtbar nur wegen der ausgeschalteten Knopfleiste zählt als „gezeigt“.</summary>
    static bool Meant(Control c, Control root)
    {
        for (var x = c; x is not null && !ReferenceEquals(x, root.Parent); x = x.Parent as Control)
            if (!x.IsVisible && !x.Classes.Contains(MainWindow.BandOffClass)) return false;
        return true;
    }

    static string Norm(string s) => s.Replace("…", "").Replace("...", "").Replace("▾", "").Replace("▴", "").Replace('\n', ' ').Trim().TrimStart('↶', '↷', '＋', '+', '▶', '✓', '⤓', ' ').Trim();

    static IEnumerable<string> Labels(Control b)
    {
        if (b is ContentControl { Content: string s }) yield return Norm(s);
        if (b is ContentControl { Content: Control cc }) foreach (var t in cc.GetLogicalDescendants().OfType<TextBlock>().Prepend(cc as TextBlock).OfType<TextBlock>()) if (t.Text is { Length: > 0 } x) yield return Norm(x);
        if (ToolTip.GetTip(b) is string tip) { yield return Norm(tip); var cut = tip.IndexOf(" (", StringComparison.Ordinal); if (cut > 0) yield return Norm(tip[..cut]); var dash = tip.IndexOf(" – ", StringComparison.Ordinal); if (dash > 0) yield return Norm(tip[..dash]); }
    }

    /// <summary>Steht der Befehl des Elements in der Menüleiste? Über seine Id (Name), seine Beschriftung oder – bei „Datei“-Knöpfen – über alle Einträge seines Klappmenüs.</summary>
    static bool Covered(Control c, HashSet<string> ids, HashSet<string> labels, HashSet<string> tops)
    {
        if (c.Name is { Length: > 0 } n && (ids.Contains(n) || ids.Contains(n + "-feld"))) return true;
        if (Labels(c).Any(l => l.Length > 0 && (labels.Contains(l) || tops.Contains(l)))) return true;
        var items = c.ContextMenu?.Items.OfType<MenuItem>() ?? ((c as Button)?.Flyout as MenuFlyout)?.Items.OfType<MenuItem>();
        return items is not null && items.All(mi => mi.Name is { } m && ids.Contains(m));
    }

    [AvaloniaFact(DisplayName = "T-0822b: Programme ohne Hülle – Knopfleiste standardmäßig unsichtbar (nur Speichern bleibt), jeder ihrer Befehle steht in der Menüleiste, Einfach und Profi")]
    public void Band_off_and_commands_in_menu_for_all_pages()
    {
        var (w, _, _) = Ui.Open(offline: true, knopfleiste: false);
        var fails = new List<string>();
        try
        {
            Assert.False(w.ProgramBand);
            foreach (var level in new[] { UserLevel.Einfach, UserLevel.Profi })
            {
                w.ProgramSetLevel(level);
                foreach (var (key, names) in Seiten)
                {
                    Prepare(w, key);
                    var model = Model(w);
                    var flat = model.SelectMany(t => Flat(t.Items)).ToList();
                    var ids = flat.Select(c => c.Id.StartsWith("x-") ? c.Id[2..] : c.Id).ToHashSet();
                    var labels = flat.Select(c => Norm(c.Label)).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    var tops = model.Select(t => t.Title).ToHashSet(StringComparer.OrdinalIgnoreCase);
                    if (!flat.Any(c => c.Id == "view-band")) fails.Add($"{key}/{level}: „Ansicht ▸ Knopfleiste anzeigen“ fehlt");
                    if (flat.Any(c => c.Run is null && c.Sub is null)) fails.Add($"{key}/{level}: Menüeintrag ohne Wirkung: " + string.Join(", ", flat.Where(c => c.Run is null && c.Sub is null).Select(c => c.Id)));
                    var checkedCount = 0;
                    foreach (var part in Parts(w, names, fails))
                    {
                        foreach (var c in part.GetLogicalDescendants().OfType<Control>().Prepend(part).Where(c => c is Button or ToggleButton or ComboBox or TextBox))
                        {
                            if (!Meant(c, part)) continue;
                            if (Keep(c)) { if (!c.IsEffectivelyVisible) fails.Add($"{key}/{level}: „Speichern“ ({c.Name}) muss sichtbar bleiben"); continue; }
                            if (c.IsEffectivelyVisible) fails.Add($"{key}/{level}: {c.Name ?? c.GetType().Name} der Knopfleiste ist sichtbar");
                            // Reiter „Start“ in Text = die Formatleiste (wie in WordPad); sie bleibt sichtbar statt ein Menü zu werden
                            if (c.Name == "text-rib-start") { checkedCount++; if (!AllControls(w.ActivePageRoot!).Any(x => x.Name == "text-toolbar" && x.IsEffectivelyVisible)) fails.Add($"{key}/{level}: ohne Knopfleiste fehlt die Formatleiste"); continue; }
                            if (c is TextBox && c.Parent is Panel p && p.Children.OfType<Button>().Any()) { checkedCount++; if (!ids.Contains((c.Name ?? "") + "-feld") && !Covered(c, ids, labels, tops)) fails.Add($"{key}/{level}: Eingabefeld {c.Name} nicht im Menü"); continue; }
                            if (c is TextBox) continue; // reine Anzeige ohne Befehl daneben
                            checkedCount++;
                            if (!Covered(c, ids, labels, tops)) fails.Add($"{key}/{level}: {c.Name ?? string.Join("/", Labels(c))} fehlt in der Menüleiste");
                        }
                    }
                    if (checkedCount == 0) fails.Add($"{key}/{level}: keine Befehle in der Knopfleiste gefunden – Teile falsch?");
                    log.WriteLine($"{key}/{level}: {checkedCount} Befehle geprüft, {flat.Count} Menüeinträge");
                }
                // Reiter der Office-Menübänder: jeder Reiter ist ein Menü
                foreach (var (key, tabs) in new[] { ("text", new[] { "Einfügen", "Entwurf", "Layout", "Referenzen", "Sendungen", "Überprüfen" }), ("tabelle", ["Start", "Einfügen", "Daten", "Überprüfen"]), ("praesentation", ["Start", "Einfügen", "Entwurf", "Übergänge", "Animationen", "Vorführen"]) })
                {
                    Prepare(w, key);
                    var tops = Model(w).Select(t => t.Title).ToList();
                    foreach (var t in tabs) if (!tops.Contains(t)) fails.Add($"{key}/{level}: Reiter „{t}“ ist kein Menü (Menüs: {string.Join(", ", tops)})");
                }
                foreach (var key in Angeschlossen)
                {
                    Prepare(w, key);
                    var ids = Model(w).SelectMany(t => Flat(t.Items)).Select(c => c.Id).ToHashSet();
                    foreach (var b in AllControls(w.ActivePageRoot!).OfType<Button>().Where(b => b.Name is { } n && (n.EndsWith("-undo") || n.EndsWith("-redo")) && ids.Contains(n)))
                        if (b.IsEffectivelyVisible) fails.Add($"{key}/{level}: {b.Name} steht schon unter „Bearbeiten“ und ist trotzdem als Knopf sichtbar");
                }
            }
        }
        finally { w.Close(); }
        Assert.True(fails.Count == 0, string.Join("\n", fails));
    }

    [AvaloniaFact(DisplayName = "T-0822b: Menüeinträge aus der Knopfleiste wirken – Tabelle „Einfügen ▸ Zeile“, Editor „Format ▸ Zeilenumbruch“, Code „Neue Datei …“ im Klappfeld, Brief „Exportieren …“; Umschalter holt die Leiste zurück; Mac/GNOME behalten sie")]
    public void Menu_entries_work_toggle_and_os_styles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        MainWindow? other = null;
        try
        {
            MenuCmd Cmd(string id) => Model(w).SelectMany(t => Flat(t.Items)).FirstOrDefault(c => c.Id == id) ?? throw new Xunit.Sdk.XunitException($"{w.CurrentView}: Menüeintrag {id} fehlt");

            // Tabelle: der Reiter „Einfügen“ ist nicht offen – sein Befehl „Zeile“ wirkt trotzdem aus dem Menü
            Prepare(w, "tabelle");
            w.SheetSetCell("A1", "oben"); w.SheetSelect("A1"); w.Show("tabelle"); Settle();
            Assert.True(Cmd("tabelle-row-ins").CanRun);
            Cmd("tabelle-row-ins").Run!(); Settle();
            Assert.Equal("", w.ActiveSheet.Raw(0, 0)); Assert.Equal("oben", w.ActiveSheet.Raw(1, 0));
            // Rückgängig aus dem Menü nimmt es zurück
            Cmd("tabelle-undo").Run!(); Settle();
            Assert.Equal("oben", w.ActiveSheet.Raw(0, 0));

            // Editor: Zeilenumbruch ist ein Schalter mit Häkchen
            Prepare(w, "editor");
            var wrap = Cmd("ed-wrap");
            Assert.NotNull(wrap.Checked);
            var before = wrap.Checked!();
            wrap.Run!(); Settle(); w.Show("editor"); Settle();
            Assert.Equal(!before, Cmd("ed-wrap").Checked!());
            Assert.Equal(!before, AllControls(w.ActivePageRoot!).OfType<CheckBox>().Single(c => c.Name == "ed-wrap").IsChecked);

            // Editor: „Datei ▸ Datei wählen …“ ersetzt Pfadfeld + „Öffnen“ der ausgeblendeten Leiste (Umlaut im Pfad)
            var level0 = w.ProgramLevel;
            var dir = Directory.CreateTempSubdirectory("t0822b-");
            try
            {
                MainWindow.PickRequest? asked = null;
                // Einfach liest über Fill (V-07) ein, Professionell über den Folgeknopf „Öffnen“ – beide Wege, je eine eigene Datei
                foreach (var level in new[] { UserLevel.Einfach, UserLevel.Profi })
                {
                    var file = Path.Combine(dir.FullName, $"Übersicht für Jürgen ({level}).txt");
                    var content = $"Grüße aus der Menüleiste – {level}";
                    File.WriteAllText(file, content);
                    w.PickOverride = r => { asked = r; return Task.FromResult<string[]?>([file]); };
                    w.ProgramSetLevel(level);
                    Prepare(w, "editor");
                    asked = null;
                    var pick = Cmd("ed-path-pick");
                    Assert.Equal("Datei wählen …", pick.Label);
                    pick.Run!(); Settle(); w.Show("editor"); Settle();
                    Assert.Equal("ed-path", asked?.Field);
                    var text = AllControls(w.ActivePageRoot!).OfType<TextBox>().Single(t => t.Name == "ed-text");
                    Assert.True(content == text.Text, $"{level}: Datei nicht geöffnet, Editor zeigt „{text.Text}“");
                }
            }
            finally { w.PickOverride = null; w.ProgramSetLevel(level0); dir.Delete(true); }

            // Code: Eingabefeld „Name“ + „＋ Datei“ öffnen sich im Klappfeld unter der Menüleiste
            Prepare(w, "code");
            var box = AllControls(w.ActivePageRoot!).OfType<TextBox>().Single(t => t.Name == "ce-new-name");
            Assert.False(box.IsEffectivelyVisible);
            Cmd("ce-new-name-feld").Run!(); Settle();
            var presenter = box.GetLogicalAncestors().OfType<FlyoutPresenter>().FirstOrDefault();
            Assert.True(presenter is not null, "das Eingabefeld muss im Klappfeld unter der Menüleiste stehen");
            Assert.True(box.IsVisible);
            Assert.Contains(box.Parent!.GetLogicalChildren().OfType<Button>(), b => b.Name == "ce-new"); // „＋ Datei“ steht daneben

            // Brief: Exportieren steht im Menü und ist bedienbar
            Prepare(w, "brief");
            Assert.True(Cmd("letter-export").CanRun);
            Assert.False(AllControls(w.ActivePageRoot!).Single(c => c.Name == "letter-export").IsEffectivelyVisible);
            Assert.True(AllControls(w.ActivePageRoot!).Single(c => c.Name == "letter-save").IsEffectivelyVisible);

            // Umschalter auf einer Seite ohne Hülle: wirkt sofort und wird gemerkt
            Prepare(w, "text");
            Assert.False(AllControls(w.ActivePageRoot!).Single(c => c.Name == "text-ribbon-tabs").IsEffectivelyVisible);
            Cmd("view-band").Run!(); Settle();
            Assert.True(w.ProgramBand);
            Assert.True(AllControls(w.ActivePageRoot!).Single(c => c.Name == "text-ribbon-tabs").IsEffectivelyVisible);
            Assert.True(AllControls(w.ActivePageRoot!).Single(c => c.Name == "text-new").IsEffectivelyVisible);
            Cmd("view-band").Run!(); Settle();
            Assert.False(w.ProgramBand);
            Assert.False(AllControls(w.ActivePageRoot!).Single(c => c.Name == "text-ribbon-tabs").IsEffectivelyVisible);

            // Mac und GNOME: diese Seiten haben dort keine Menüleiste – die Knopfleiste bleibt, sonst ginge der Weg zu den Befehlen verloren
            foreach (var style in new[] { "mac", "linux" })
            {
                w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle();
                other = w.ReopenedAs ?? w; w = other; Settle();
                Assert.False(w.ProgramBand);
                w.Show("brief"); Settle();
                Assert.True(AllControls(w.ActivePageRoot!).Single(c => c.Name == "letter-export").IsEffectivelyVisible, $"{style}: Exportieren muss ohne Menüleiste als Knopf bleiben");
            }
        }
        finally { w.Close(); }
    }
}
