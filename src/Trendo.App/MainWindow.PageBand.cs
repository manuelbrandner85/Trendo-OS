using Avalonia;
using Avalonia.Platform.Storage;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0822b (Wunsch 06.12.2026 „mache alles so, dass oben nur die Leisten sind wie bei Windows“): Knopfleisten der Programme außerhalb der Programm-Hülle.
/// Dieselbe Regel wie in der Hülle (T-0822): Die Knopfreihe unter der Menüleiste ist standardmäßig aus (<see cref="ProgramBand"/>), bleibt aber im Baum.
/// Jeder ihrer Befehle steht in der Menüleiste der Titelleiste – vorhandene Einträge werden nicht verdoppelt, fehlende entstehen aus den Knöpfen selbst
/// (Klick, Klappmenü, Schalter mit Häkchen, Auswahlliste als Untermenü, Eingabefeld im Klappfeld unter der Menüleiste).
/// „Speichern“ bleibt sichtbar (Klasse <see cref="BandKeepClass"/>) – wie in der Kopfzeile der Hülle. Werkzeugleisten an der Arbeitsfläche
/// (Formatleiste in Text, Einfügen am 3D-Ansichtsfenster, Transport, Suchleiste des Editors, Antworten an der geöffneten Mail) gehören nicht zur Knopfleiste.</summary>
public partial class MainWindow
{
    /// <summary>Bleibt sichtbar, auch wenn die Knopfleiste aus ist (Speichern, „Neue E-Mail“).</summary>
    public const string BandKeepClass = "knopfleiste-bleibt";
    /// <summary>Klasse der Gruppen im Office-Menüband (<see cref="RibbonGroup"/>): Trennlinie im Menü, Titel als Name von Eingabefeldern.</summary>
    public const string RibbonGroupClass = "ribbon-group";

    /// <summary>Knopfleisten-Teile je Seite: Name des Elements (mit „^“ davor: dessen Eltern-Panel) und das Menü, in das seine noch fehlenden Befehle kommen.
    /// Leeres Menü: die Befehle kommen aus den Reiter-Menüs (<see cref="PageBandTabs"/>).</summary>
    static readonly Dictionary<string, (string Name, string Menu)[]> PageBandNames = new()
    {
        ["text"] = [("text-ribbon-tabs", ""), ("text-undo", ProgramMenu.Bearbeiten), ("text-redo", ProgramMenu.Bearbeiten), ("text-new", ProgramMenu.Datei), ("text-open", ProgramMenu.Datei),
            ("text-pdf", ProgramMenu.Datei), ("text-print", ProgramMenu.Datei), ("text-find", ProgramMenu.Bearbeiten), ("text-assist", "Extras"), ("text-spell", "Extras"),
            ("text-more", "Format"), ("text-more-bar", "Format"), ("text-style-gallery", "Format")],
        ["tabelle"] = [("tabelle-ribbon", "")],
        ["praesentation"] = [("praesentation-ribbon", "")],
        ["cad"] = [("cad-ribbon", "Modell")],
        ["brief"] = [(DocActionsName, ProgramMenu.Datei), ("letter-actions", ProgramMenu.Datei)],
        ["finanzen"] = [("geld-undo", ProgramMenu.Bearbeiten), ("geld-redo", ProgramMenu.Bearbeiten)],
        ["3d"] = [("3d-head-row", ProgramMenu.Datei), ("^3d-open-file", ProgramMenu.Datei)],
        ["code"] = [("ce-toolbar", ProgramMenu.Datei)],
        ["editor"] = [("ed-bar", ProgramMenu.Datei)],
        ["pdf"] = [("pdf-head", ProgramMenu.Datei)],
        ["posteingang"] = [("inbox-bar", ProgramMenu.Datei)],
        ["post"] = [("inbox-bar", ProgramMenu.Datei)],
    };

    /// <summary>Einzelne Befehle, die in ein anderes Menü gehören als der Rest ihrer Leiste.</summary>
    static readonly Dictionary<string, string> PageBandMenuOf = new()
    {
        ["ed-wrap"] = "Format", ["ed-font-minus"] = "Format", ["ed-font-plus"] = "Format",
        ["ce-run"] = "Ausführen", ["ce-build"] = "Ausführen", ["ce-test"] = "Ausführen", ["ce-publish"] = "Ausführen", ["ce-stop"] = "Ausführen",
        ["ce-find"] = ProgramMenu.Bearbeiten, ["ce-git"] = ProgramMenu.Ansicht,
    };

    /// <summary>Ist die Knopfleiste dieser Seite gerade aus? Nur dort, wo die Seite eine Menüleiste hat (Trendo- und Windows-Stil) – Mac und GNOME
    /// zeigen auf diesen Seiten keine Menüleiste, dort bliebe sonst kein Weg zu den Befehlen; die Knopfleiste bleibt dann.</summary>
    public bool PageBandOff(string key) => !ProgramBand && !Programs.ContainsKey(key) && !(OsStyle && _style != "windows")
        && (PageBandNames.ContainsKey(key) || _slots.Values.Any(x => x.Page == key));

    /// <summary>Anker für Klappfelder aus dem Menü (die Menüleiste in der Titelleiste).</summary>
    Control? _pageBandAnchor;

    /// <summary>Die Knopfleisten-Teile einer Seite (für Tests und Bilder): benannte Teile und Rückgängig/Wiederholen der angeschlossenen Programme.</summary>
    public static IEnumerable<Control> PageBandControls(string key, Control root) => PageBandParts(key, root, null).Select(p => p.Root);

    static List<(Control Root, string Menu)> PageBandParts(string key, Control root, IEnumerable<string>? linkPrefixes)
    {
        var all = AllControls(root).ToList();
        var l = new List<(Control, string)>();
        foreach (var (name, menu) in PageBandNames.GetValueOrDefault(key) ?? [])
        {
            var parent = name.StartsWith('^');
            var c = all.FirstOrDefault(x => x.Name == name.TrimStart('^'));
            if (parent) c = c?.Parent as Control;
            if (c is not null && !l.Any(x => ReferenceEquals(x.Item1, c))) l.Add((c, menu));
        }
        // T-0711: Rückgängig/Wiederholen der angeschlossenen Programme stehen schon in „Bearbeiten“
        var prefixes = linkPrefixes?.ToList();
        foreach (var b in all.OfType<Button>())
            if (b.Name is { } n && (n.EndsWith("-undo") || n.EndsWith("-redo")) && (prefixes?.Any(p => n == p + "-undo" || n == p + "-redo") ?? b.Classes.Contains(BandOffClass))
                && !l.Any(x => ReferenceEquals(x.Item1, b)))
                l.Add((b, ProgramMenu.Bearbeiten));
        return l;
    }

    /// <summary>Reiter des Office-Menübands, die gerade nicht offen sind, im Hintergrund gebaut – jeder Reiter wird ein Menü.
    /// Die Bauroutinen setzen beim Aufbau keine Felder (nur in ihren Klick-Handlern); der offene Reiter wird danach wiederhergestellt.</summary>
    List<(string Menu, Control Body)> PageBandTabs(string key)
    {
        var l = new List<(string, Control)>();
        switch (key)
        {
            case "text":
                foreach (var (id, label) in TextRibbonTabIds.Where(t => t.Id != "start"))
                {
                    var keep = _txRibbon; _txRibbon = id;
                    try { l.Add((label, TextRibbonBody())); } finally { _txRibbon = keep; }
                }
                break;
            case "tabelle" when !SheetStartVisible:
                foreach (var (id, label) in SheetRibbonTabIds)
                {
                    var keep = _shRibbon; _shRibbon = id;
                    try { l.Add((label, SheetRibbonBody())); } finally { _shRibbon = keep; }
                }
                break;
            case "praesentation" when !DeckStartVisible:
                foreach (var (id, label) in DeckRibbonTabIds)
                {
                    var keep = _dkRibbon; _dkRibbon = id;
                    try { l.Add((label, DeckRibbonBody())); } finally { _dkRibbon = keep; }
                }
                break;
        }
        return l;
    }

    /// <summary>Knopfleiste der Seite ausblenden und ihre Befehle in die Menüs übernehmen.</summary>
    void PageBandApply(string key, Control view, List<MenuTop> menus)
    {
        var have = new HashSet<string>(StringComparer.Ordinal);
        var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in menus.SelectMany(m => ProgramMenu.Flat(m.Items)))
        {
            have.Add(c.Id.StartsWith("x-") ? c.Id[2..] : c.Id); labels.Add(Norm(c.Label));
        }
        var parts = PageBandParts(key, view, _slots.Values.Where(x => x.Page == key).Select(x => x.Prefix));
        foreach (var (root, _) in parts) BandHide(root);
        var add = new Dictionary<string, List<MenuCmd>>();
        void Into(string menu, IEnumerable<MenuCmd> cmds)
        {
            foreach (var c in cmds)
            {
                var target = c.IsSeparator ? menu : PageBandMenuOf.GetValueOrDefault(c.Id, menu);
                if (!add.TryGetValue(target, out var l)) add[target] = l = [];
                l.Add(c);
            }
        }
        foreach (var (root, menu) in parts) if (menu.Length > 0) Into(menu, BandCmds(root, have, labels));
        foreach (var (menu, body) in PageBandTabs(key))
        {
            body.Classes.Add(BandOffClass); // Klappfelder dieser Knöpfe öffnen unter der Menüleiste
            Into(menu, BandCmds(body, have, labels));
        }
        foreach (var (menu, cmds) in add) if (cmds.Any(c => !c.IsSeparator)) menus.Insert(Math.Max(0, menus.FindIndex(m => m.Title == ProgramMenu.Ansicht)), new MenuTop(menu, cmds));
    }

    /// <summary>Reiter der Office-Menübänder (dieselben Listen baut die Reiterzeile).</summary>
    static readonly (string Id, string Label)[] TextRibbonTabIds = [("start", "Start"), ("einfuegen", "Einfügen"), ("entwurf", "Entwurf"), ("layout", "Layout"), ("referenzen", "Referenzen"), ("sendungen", "Sendungen"), ("pruefen", "Überprüfen"), ("ansicht", "Ansicht"), ("ki", "KI")];
    static readonly (string Id, string Label)[] SheetRibbonTabIds = [("start", "Start"), ("einfuegen", "Einfügen"), ("daten", "Daten"), ("pruefen", "Überprüfen"), ("ansicht", "Ansicht")];
    static readonly (string Id, string Label)[] DeckRibbonTabIds = [("start", "Start"), ("einfuegen", "Einfügen"), ("entwurf", "Entwurf"), ("uebergaenge", "Übergänge"), ("animationen", "Animationen"), ("vorfuehren", "Vorführen")];

    /// <summary>Gruppen des offenen Reiters (ohne Reiterzeile) – für die Menüs der übrigen Reiter.</summary>
    Control SheetRibbonBody() { var sp = (StackPanel)SheetRibbon(); var g = sp.Children[^1]; sp.Children.Remove(g); return g; }
    Control DeckRibbonBody() { var sp = (StackPanel)DeckRibbon(); var g = sp.Children[^1]; sp.Children.Remove(g); return g; }

    /// <summary>Bleibt sichtbar: „Speichern“ aus <see cref="DocActions"/> (Klasse) und das Speichern des Editors, der keine DocActions hat.</summary>
    public static bool IsBandKeep(Control c) => c.Classes.Contains(BandKeepClass) || c.Name is "ed-save";

    static string Norm(string label) => label.Replace("…", "").Replace("...", "").Replace("▾", "").Replace("▴", "").Trim();

    /// <summary>Teil der Knopfleiste ausblenden. Enthält er „Speichern“ (<see cref="IsBandKeep"/>), wandert nur dieser Knopf in eine eigene kleine Zeile
    /// an dieselbe Stelle – der Teil selbst ist ganz aus. So bleibt auch aus, was das Programm später in die Leiste setzt (z. B. „Datei wählen …“ an Pfadfeldern).</summary>
    static void BandHide(Control c)
    {
        if (IsBandKeep(c)) return;
        var keep = c.GetLogicalDescendants().OfType<Control>().Where(IsBandKeep).ToList();
        if (keep.Count > 0 && c.Parent is Panel parent)
        {
            // Bleibt neben „Speichern“ ein Eingabefeld (3D in „Einfach“: die KI-Eingabe), füllt es wie vorher die restliche Breite
            var fill = keep.Count > 1 && keep[^1] is not Button;
            Panel row = fill
                ? new DockPanel { LastChildFill = true, HorizontalAlignment = HorizontalAlignment.Stretch }
                : new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Left };
            row.Name = (c.Name ?? "knopfleiste") + "-bleibt"; row.VerticalAlignment = c.VerticalAlignment; row.Margin = c.Margin;
            Grid.SetRow(row, Grid.GetRow(c)); Grid.SetColumn(row, Grid.GetColumn(c)); Grid.SetRowSpan(row, Grid.GetRowSpan(c)); Grid.SetColumnSpan(row, Grid.GetColumnSpan(c));
            DockPanel.SetDock(row, DockPanel.GetDock(c));
            foreach (var k in keep)
            {
                Detach(k);
                if (fill && !ReferenceEquals(k, keep[^1])) { DockPanel.SetDock(k, Avalonia.Controls.Dock.Left); if (k.Margin.Right < 4) k.Margin = new Thickness(k.Margin.Left, k.Margin.Top, 8, k.Margin.Bottom); }
                row.Children.Add(k);
            }
            parent.Children.Insert(parent.Children.IndexOf(c), row);
        }
        BandOff(c);
    }

    /// <summary>Menüeinträge aus allen Bedienelementen eines Knopfleisten-Teils – in der Reihenfolge der Leiste, Gruppen des Menübands durch Trennlinien getrennt.</summary>
    List<MenuCmd> BandCmds(Control root, HashSet<string> have, HashSet<string> labels)
    {
        var l = new List<MenuCmd>();
        void Add(MenuCmd? c)
        {
            if (c is null) return;
            if (have.Contains(c.Id) || labels.Contains(Norm(c.Label))) return;
            have.Add(c.Id); labels.Add(Norm(c.Label)); l.Add(c);
        }
        void Walk(Control c, string group)
        {
            if (!c.IsVisible && !c.Classes.Contains(BandOffClass)) return; // vom Programm selbst ausgeblendet (z. B. Stufe) – auch im Menü nicht
            if (IsBandKeep(c)) return;
            if (c.Classes.Contains(RibbonGroupClass)) { if (l.Count > 0) l.Add(MenuCmd.Separator); group = c.Tag as string ?? group; }
            switch (c)
            {
                case ToggleButton t: Add(ToggleCmd(t, group)); return;
                case Button b: Add(ButtonCmd(b)); return;
                case ComboBox cb: Add(ComboCmd(cb, group)); return;
                case TextBox tb when PathKind(tb) is var kind && kind != Trendo.Core.Shell.PathFields.Kind.None: Add(PickCmd(tb, kind)); Add(InputCmd(c, group)); return;
                case TextBox or NumericUpDown or Slider or AutoCompleteBox or CalendarDatePicker or DatePicker or TimePicker: Add(InputCmd(c, group)); return;
            }
            foreach (var ch in c.GetLogicalChildren().OfType<Control>().ToList()) Walk(ch, group);
        }
        Walk(root, "");
        return l;
    }

    /// <summary>Lesbare Beschriftung eines Knopfs: Text, sonst der längste Text im Inhalt (Symbol + Wort), sonst Tooltip.</summary>
    internal static string BandLabel(Control b)
    {
        var content = (b as ContentControl)?.Content;
        string? text = content switch
        {
            string s => s,
            TextBlock t => t.Text,
            Control cc => cc.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text ?? "").Where(t => t.Any(char.IsLetter)).OrderByDescending(t => t.Length).FirstOrDefault(),
            _ => null,
        };
        if (string.IsNullOrWhiteSpace(text) || !text.Any(char.IsLetterOrDigit))
            text = ToolTip.GetTip(b) as string ?? Avalonia.Automation.AutomationProperties.GetName(b) ?? b.Name ?? "";
        var one = text.Replace('\n', ' ').Trim().TrimStart('↶', '↷', '＋', '+', '▶', '✓', '⤓', ' ').Trim();
        var cut = one.IndexOf(" – ", StringComparison.Ordinal); if (cut > 0 && one.Length > 40) one = one[..cut];
        var shortcut = one.IndexOf(" (", StringComparison.Ordinal); if (shortcut > 0 && one.Length > 40) one = one[..shortcut];
        return one.Length > 60 ? one[..57] + " …" : one;
    }

    /// <summary>Id eines Knopfs ohne Namen: aus seiner Beschriftung (stabil, damit Tests und Claude ihn wiederfinden).</summary>
    internal static string BandId(Control c) => c.Name is { Length: > 0 } n ? n
        : "band-" + new string(BandLabel(c).ToLowerInvariant().Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray()).Trim('-');

    MenuCmd? ButtonCmd(Button b)
    {
        var label = BandLabel(b);
        if (label.Length == 0) return null;
        var items = b.ContextMenu?.Items.Cast<object>() ?? (b.Flyout as MenuFlyout)?.Items.Cast<object>();
        string? tip = ToolTip.GetTip(b) as string;
        if (items is not null)
        {
            var sub = new List<MenuCmd>();
            foreach (var o in items)
            {
                if (o is Separator) { sub.Add(MenuCmd.Separator); continue; }
                if (o is not MenuItem mi || mi.Header is not string h) continue;
                var (lab, keys) = SplitShortcut(h);
                sub.Add(new MenuCmd(mi.Name ?? BandId(b) + "-" + sub.Count, lab, () => mi.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)), keys, () => mi.IsEnabled));
            }
            return new MenuCmd(BandId(b), label, Sub: sub, Tip: tip);
        }
        if (b.Flyout is { } f) return new MenuCmd(BandId(b), label + " …", () => ShowAtBand(b, f), Enabled: () => b.IsEnabled, Tip: tip);
        return new MenuCmd(BandId(b), label, () => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)), Enabled: () => b.IsEnabled, Tip: tip);
    }

    MenuCmd? ToggleCmd(ToggleButton t, string group)
    {
        var label = BandLabel(t);
        if (label.Length == 0) label = group;
        if (label.Length == 0) return null;
        return new MenuCmd(BandId(t), label, () => t.IsChecked = t.IsChecked != true, Enabled: () => t.IsEnabled, Checked: () => t.IsChecked == true, Tip: ToolTip.GetTip(t) as string);
    }

    MenuCmd? ComboCmd(ComboBox cb, string group)
    {
        var label = InputLabel(cb, group);
        if (label.Length == 0) return null;
        var sub = new List<MenuCmd>();
        var i = 0;
        foreach (var o in cb.Items)
        {
            var idx = i++;
            var text = o switch { ComboBoxItem { Content: string s } => s, ComboBoxItem { Content: TextBlock tb } => tb.Text ?? "", null => "", _ => o.ToString() ?? "" };
            if (text.Length == 0) continue;
            sub.Add(new MenuCmd($"{BandId(cb)}-{idx}", text, () => cb.SelectedIndex = idx, Enabled: () => cb.IsEnabled, Checked: () => cb.SelectedIndex == idx));
        }
        return sub.Count == 0 ? null : new MenuCmd(BandId(cb), label, Sub: sub, Tip: ToolTip.GetTip(cb) as string);
    }

    static string InputLabel(Control c, string group)
    {
        var t = (c as TextBox)?.PlaceholderText ?? (c as ComboBox)?.PlaceholderText;
        if (string.IsNullOrWhiteSpace(t)) t = Avalonia.Automation.AutomationProperties.GetName(c);
        if (string.IsNullOrWhiteSpace(t)) t = ToolTip.GetTip(c) as string;
        // Beschriftung links daneben („Maße in der Datei“, „Sendung“)
        if (string.IsNullOrWhiteSpace(t) && c.Parent is Panel p && p.Children.IndexOf(c) is > 0 and var i && p.Children[i - 1] is TextBlock { Text: { Length: > 0 } lab }) t = lab;
        if (string.IsNullOrWhiteSpace(t)) t = group;
        if (string.IsNullOrWhiteSpace(t)) t = c.Name ?? "";
        t = t.Replace('\n', ' ').Trim();
        var cut = t.IndexOf(", z. B.", StringComparison.Ordinal); if (cut > 0) t = t[..cut];
        return t.Length > 50 ? t[..47] + " …" : t;
    }

    /// <summary>Eingabefeld der Knopfleiste: im Menü als „… “-Eintrag, der das Feld (und den Knopf rechts daneben) in einem Klappfeld unter der Menüleiste zeigt.</summary>
    MenuCmd? InputCmd(Control c, string group)
    {
        var label = InputLabel(c, group);
        if (label.Length == 0) return null;
        return new MenuCmd(BandId(c) + "-feld", label + " …", () =>
        {
            var parts = new List<Control> { c };
            if (c.Parent is Panel p && p.Children.IndexOf(c) is var i && i + 1 < p.Children.Count && p.Children[i + 1] is Button next) parts.Add(next);
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(8) };
            foreach (var x in parts) { Detach(x); x.IsVisible = true; row.Children.Add(x); }
            var fly = new Flyout { Content = row, Placement = PlacementMode.BottomEdgeAlignedLeft };
            fly.ShowAt(BandAnchor());
            UiThread.Post(() => c.Focus());
        }, Enabled: () => c.IsEnabled);
    }

    static Trendo.Core.Shell.PathFields.Kind PathKind(TextBox tb) => Trendo.Core.Shell.PathFields.Classify(tb.Name, tb.PlaceholderText);

    /// <summary>Pfadfeld der Knopfleiste: „Datei wählen …“ (bzw. „Ordner wählen …“) öffnet die Auswahl, trägt den Pfad ein und löst den Knopf rechts daneben aus
    /// (im Editor „Öffnen“ – wie Datei ▸ Öffnen in Notepad). Die Knöpfe „Datei wählen …“ setzt das Programm erst nach dem Aufbau an das Feld; im Menü steht dieser Eintrag.</summary>
    MenuCmd PickCmd(TextBox tb, Trendo.Core.Shell.PathFields.Kind kind)
    {
        var folder = kind == Trendo.Core.Shell.PathFields.Kind.Folder;
        var what = InputLabel(tb, "");
        return new MenuCmd((tb.Name ?? "pfad") + "-pick", folder ? "Ordner wählen …" : "Datei wählen …", () => _ = BandPick(tb, folder), Enabled: () => tb.IsEnabled,
            Tip: what.Length > 0 ? what + " – wählen und gleich einlesen" : "Wählen und gleich einlesen");
    }

    /// <summary>Wie ein Klick in das (mit der Knopfleiste ausgeblendete) Pfadfeld: dieselbe Auswahl (<see cref="PickInto"/>, Kinder bekommen Trendos eigene),
    /// danach liest der Folgeknopf („Öffnen“, „Einlesen“ …) die Datei ein. Außerhalb von „Professionell“ macht das <see cref="Fill"/> schon selbst (V-07).</summary>
    async Task BandPick(TextBox tb, bool folder)
    {
        if (_pathFields.TryGetValue(tb, out var info))
        {
            var before = tb.Text;
            await PickInto(tb, folder);
            if (PathTextVisible && tb.Text != before && info.Then is { IsEnabled: true } then) then.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            return;
        }
        // Feld ohne Dateiauswahl-Ausbau: eigene Auswahl, Pfad eintragen, Knopf rechts daneben auslösen
        var req = new PickRequest(tb.Name ?? "", folder, false, Trendo.Core.Shell.PathFields.Extensions(tb.PlaceholderText));
        string[]? got;
        if (PickOverride is { } fake) got = await fake(req);
        else if (folder) got = (await PickFolders(new FolderPickerOpenOptions { Title = "Ordner wählen", AllowMultiple = false })).Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        else got = (await PickOpenFiles(new FilePickerOpenOptions { Title = "Datei wählen", AllowMultiple = false })).Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
        if (got is not { Length: > 0 }) return;
        tb.Text = got[0];
        if (tb.Parent is Panel p && p.Children.Skip(p.Children.IndexOf(tb) + 1).OfType<Button>().FirstOrDefault() is { IsEnabled: true } next) next.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }

    Control BandAnchor() => _pageBandAnchor is { } a && a.IsAttachedToVisualTree() && a.IsEffectivelyVisible ? a : this;

    void ShowAtBand(Button b, FlyoutBase f)
    {
        if (b.IsAttachedToVisualTree() && b.IsEffectivelyVisible) { f.ShowAt(b); return; }
        if (f is PopupFlyoutBase p) p.Placement = PlacementMode.BottomEdgeAlignedLeft;
        f.ShowAt(BandAnchor());
    }

    /// <summary>Bereitet eine Seite für Bilder vor: Tabelle und Präsentation mit einem Beispieldokument statt der Startseite, E-Mail mit einem Beispielkonto (ohne Passwort).</summary>
    public void PageBandPrepare(string key)
    {
        if (key == "tabelle" && SheetStartVisible) SheetNew("haushalt");
        if (key == "praesentation" && DeckStartVisible) DeckNew("vortrag");
        if (key == "posteingang" && MailAccountCfg is null) SetMailAccount("erika.muster@example.org", "Erika Muster", null); // Beispielkonto ohne Passwort – nur für Bilder
    }
}
