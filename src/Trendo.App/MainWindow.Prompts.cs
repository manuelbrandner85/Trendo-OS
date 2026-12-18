using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>CORE-12: Vorlagen für gute KI-Aufträge – ausfüllen, prüfen, senden, Versionen, Masterprompt-Baukasten.</summary>
public partial class MainWindow
{
    private PromptLibrary? _prompts;
    public PromptLibrary Prompts => _prompts ??= new PromptLibrary(_core.DataRoot, _core.Audit);
    private string? _promptSel; private bool _promptEdit; private string _promptMsg = "";
    public string LastPromptOutput { get; private set; } = "";
    private readonly Dictionary<string, string> _promptVals = new();

    private void InitCore12()
    {
        _showMap["ki-vorlagen"] = PromptsView; KiTabs.Add(("ki-vorlagen", "Vorlagen"));
        StudioPages["CORE-12"] = "ki-vorlagen";
        ExtraPages.Add(("KI-Vorlagen", "ki-vorlagen", ["prompt", "vorlage", "masterprompt", "auftrag"]));
    }

    private Control PromptsView()
    {
        var sp = new StackPanel { Spacing = 6, Children = { P("Fertige Vorlagen für gute KI-Aufträge. Lücken ausfüllen, prüfen, an die KI schicken.") } };
        var row = new WrapPanel();
        foreach (var t in Prompts.All())
        {
            // K7 (07.11.2026): Vorlagen als Karten mit Farbe je Kategorie und Vorschau des Textes
            var col = PromptCategoryColor(t.Category); var on = _promptSel == t.Id;
            var preview = System.Text.RegularExpressions.Regex.Replace(t.Text, @"\s+", " ").Trim();
            var b = new Button { Name = "prompt-" + t.Id, Width = 236, Height = 104, Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(0), CornerRadius = new CornerRadius(14),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, BorderThickness = new Thickness(on ? 2 : 1), BorderBrush = on ? Accent : EdgeLit, Background = TileBg,
                Content = new DockPanel { Children = {
                    Dk(new Border { Width = 5, CornerRadius = new CornerRadius(14, 0, 0, 14), Background = Brush.Parse(col) }, Avalonia.Controls.Dock.Left),
                    new StackPanel { Margin = new Thickness(12, 10), Spacing = 4, Children = {
                        new TextBlock { Text = t.Category.ToUpperInvariant(), Foreground = SchriftFarbe(col), FontSize = 10, FontWeight = FontWeight.Bold, LetterSpacing = 0.5 },
                        new TextBlock { Text = t.Name, Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                        new TextBlock { Text = preview.Length > 90 ? preview[..90] + " …" : preview, Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, TextTrimming = TextTrimming.CharacterEllipsis } } } } } };
            Hover(b);
            ToolTip.SetTip(b, t.Category);
            b.Click += (_, _) => { _promptSel = t.Id; _promptEdit = false; _promptVals.Clear(); _promptMsg = ""; Show("ki-vorlagen"); };
            row.Children.Add(b);
        }
        var nb = new Button { Name = "prompt-new", Content = "+ Neue Vorlage", Margin = new Thickness(0, 0, 6, 6) };
        nb.Click += (_, _) => { _promptSel = null; _promptEdit = true; Show("ki-vorlagen"); };
        var mb = new Button { Name = "prompt-master", Content = "Masterprompt bauen", Margin = new Thickness(0, 0, 6, 6) };
        mb.Click += (_, _) => { _promptSel = "#master"; Show("ki-vorlagen"); };
        // T-0740: Vorlagen als Datei – einlesen (.md/.txt/.json, auch per Ziehen auf die Seite) und alle als Sammlung speichern
        var ib = new Button { Name = "prompt-import", Content = "Aus Datei …", Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(ib, "Vorlage aus einer Datei übernehmen (.md mit Kopfzeilen, .txt oder .json) – oder die Datei hierher ziehen");
        ib.Click += (_, _) => _ = PromptPickImport();
        var eb = new Button { Name = "prompt-export-all", Content = "Alle speichern …", Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(eb, "Alle Vorlagen als eine Datei (.json) – zum Weitergeben oder Sichern");
        eb.Click += (_, _) => _ = PromptPickExport(null, true);
        row.Children.Add(nb); row.Children.Add(mb); row.Children.Add(ib); row.Children.Add(eb);
        sp.Children.Add(row);
        if (PromptImportPending is { } pending) sp.Children.Add(PromptImportCard(pending));
        var t0 = _promptSel is null ? null : Prompts.Get(_promptSel);
        if (_promptSel == "#master") sp.Children.Add(MasterBuilder());
        else if (_promptEdit) sp.Children.Add(PromptEditor(t0));
        else if (t0 is not null) sp.Children.Add(PromptFill(t0));
        sp.Children.Add(new TextBlock { Name = "prompt-msg", Text = _promptMsg, Foreground = Text, TextWrapping = TextWrapping.Wrap });
        if (LastPromptOutput != "" && t0 is not null && !_promptEdit)
            sp.Children.Add(WCard(new SelectableTextBlock { Name = "prompt-answer", Text = LastPromptOutput, Foreground = Text, TextWrapping = TextWrapping.Wrap }));
        if (LinkRecoveryCard(PromptLink) is { } pcard) sp.Children.Insert(1, pcard); // T-0711
        PromptDropTarget(sp); // T-0740
        return KiPage("Vorlagen", sp);
    }

    /// <summary>K7: feste Farbe je Kategorie (gleiche Kategorie = gleiche Farbe).</summary>
    static string PromptCategoryColor(string category)
    {
        string[] palette = ["#E8B64C", "#5AA9FF", "#4ADE80", "#F472B6", "#A78BFA", "#2DD4BF", "#FB923C"];
        var h = 0; foreach (var c in category.ToLowerInvariant()) h = unchecked(h * 31 + c);
        return palette[(h & 0x7fffffff) % palette.Length];
    }

    private Control Hints(string text)
    {
        var sp = new StackPanel { Name = "prompt-hints", Spacing = 2 };
        foreach (var h in PromptLibrary.Check(text))
            sp.Children.Add(P((h.Level == "ok" ? "✓ " : h.Level == "warn" ? "⚠ " : "") + h.Text, h.Level == "warn" ? SchriftFarbe("#FACC15") : null, 11));
        return sp;
    }

    private Control PromptFill(PromptTemplate t)
    {
        var sp = new StackPanel { Spacing = 6, Children = { H($"{t.Name} (Version {t.Version})", 14) } };
        var boxes = new List<(string, TextBox)>();
        void Grab() { foreach (var (n, b) in boxes) _promptVals[n] = b.Text ?? ""; }
        foreach (var (name, def) in PromptLibrary.Variables(t.Text))
        {
            var box = new TextBox { Name = "pvar-" + name, PlaceholderText = def is null ? name : $"{name} (Standard: {def})", Text = _promptVals.GetValueOrDefault(name, ""), AcceptsReturn = name is "Text" or "Nachricht", TextWrapping = TextWrapping.Wrap };
            boxes.Add((name, box));
            sp.Children.Add(box);
        }
        var send = new Button { Name = "prompt-send", Content = "An die KI senden", Background = Accent };
        send.Click += async (_, _) =>
        {
            Grab(); var (text, missing) = PromptLibrary.Fill(t.Text, _promptVals);
            if (missing.Count > 0) { _promptMsg = "Bitte noch ausfüllen: " + string.Join(", ", missing); Show("ki-vorlagen"); return; }
            send.IsEnabled = false;
            using var kiLabel = Trendo.Core.KiActivityHub.Label("KI-Anweisung testen"); var a = await Intel.AskAsync(new KiRequest(text, PreferredModel: KiModelName, UseKnowledge: false));
            LastPromptOutput = a.Ok ? a.Text : ""; _promptMsg = a.Ok ? $"Antwort von {a.Model}" : a.Text; Show("ki-vorlagen");
        };
        var copy = new Button { Name = "prompt-copy", Content = "Text kopieren" };
        copy.Click += async (_, _) => { Grab(); var (text, _) = PromptLibrary.Fill(t.Text, _promptVals); if (Clipboard is { } cb) await cb.SetTextAsync(text); _promptMsg = "Kopiert."; Show("ki-vorlagen"); };
        var edit = new Button { Name = "prompt-edit", Content = "Bearbeiten" };
        edit.Click += (_, _) => { _promptEdit = true; Show("ki-vorlagen"); };
        var save = new Button { Name = "prompt-export", Content = "Als Datei …" }; // T-0740
        ToolTip.SetTip(save, "Diese Vorlage als Markdown mit Kopfzeilen (.md) oder als .json speichern");
        save.Click += (_, _) => _ = PromptPickExport(t, false);
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { send, copy, edit, save } });
        sp.Children.Add(P(t.Text, null, 11));
        return new StackPanel { Spacing = 8, Children = { WCard(sp), PromptTestCard(t, Grab) } };
    }

    private Control PromptEditor(PromptTemplate? t)
    {
        var name = new TextBox { Name = "pedit-name", PlaceholderText = "Name", Text = t?.Name ?? "" };
        var cat = new TextBox { Name = "pedit-cat", PlaceholderText = "Bereich, z. B. Briefe", Text = t?.Category ?? "" };
        // T-0740: echter Texteditor (AvaloniaEdit) statt Formularfeld – Rückgängig im Feld, Lücken „{{…}}“ golden hervorgehoben, Rechtsklick-Menü
        var text = PromptTextEditor(t?.Text ?? "");
        var empty = new TextBlock { Text = IsSimple ? "Auftrag an die KI. Lücken mit „Lücke einfügen“ setzen." : "Auftrag an die KI. Lücken so schreiben: {{Thema}} oder {{Anzahl|3}}", Foreground = Muted, FontSize = 14,
            Margin = new Thickness(13, 9), IsHitTestVisible = false, TextWrapping = TextWrapping.Wrap };
        var hints = new ContentControl { Content = Hints(text.Text ?? "") };
        text.TextChanged += (_, _) => { hints.Content = Hints(text.Text ?? ""); empty.IsVisible = text.Document.TextLength == 0; };
        text.ContextMenu = PromptEditorMenu(text);
        var pl = PromptLink; LinkFormFields(pl, t?.Id ?? "neu", [LinkField.Of("name", name), LinkField.Of("cat", cat),
            new LinkField("text", () => text.Text ?? "", v => { if (text.Text != v) text.Document.Text = v; }, h => text.TextChanged += (_, _) => h())]); // T-0711: Entwurf, Rückgängig, Notsicherung
        hints.Content = Hints(text.Text ?? ""); empty.IsVisible = text.Document.TextLength == 0;
        var save = new Button { Name = "pedit-save", Content = "Speichern", Background = Accent };
        save.Click += (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(text.Text) || string.IsNullOrWhiteSpace(name.Text)) { _promptMsg = "Name und Text fehlen noch."; Show("ki-vorlagen"); return; }
            var s = Prompts.Save(t?.Id, name.Text, cat.Text ?? "", text.Text); LinkClose(pl); _promptSel = s.Id; _promptEdit = false; _promptMsg = $"Gespeichert als Version {s.Version}."; Show("ki-vorlagen");
        };
        // V-12 (T-0700): Lücke per Knopf statt „{{…}}“ tippen
        var marks = PromptMarksBar(text, "pedit", (Trendo.Core.Text.WriteMarks.Kind.Placeholder, "Lücke einfügen", "Markiertes wird zur Lücke, die beim Benutzen ausgefüllt wird (ohne Markierung: „Thema“ zum Überschreiben)"));
        var sp = new StackPanel { Spacing = 6, Children = { LinkUndoRow(pl), name, cat, marks, new Panel { Children = { text, empty } }, hints, save } };
        var stop = new Button { Name = "pedit-cancel", Content = "Abbrechen" }; // T-0711: bewusst verwerfen (sonst bleibt der Entwurf als Sicherung)
        stop.Click += (_, _) => { LinkClose(pl); _promptEdit = false; Show("ki-vorlagen"); };
        sp.Children.Add(stop);
        if (t is not null)
        {
            if (!t.BuiltIn) { var del = new Button { Name = "pedit-delete", Content = "Löschen" }; del.Click += (_, _) => { Prompts.Delete(t.Id); _promptSel = null; _promptEdit = false; Show("ki-vorlagen"); }; sp.Children.Add(del); }
            if (t.Versions.Count > 1)
            {
                sp.Children.Add(H("Frühere Versionen", 13));
                foreach (var v in t.Versions.AsEnumerable().Reverse().Skip(1).Take(5))
                {
                    var r = new Button { Name = $"pedit-restore-{v.Version}", Content = $"Version {v.Version} vom {v.At:dd.MM. HH:mm} zurückholen", Padding = new Thickness(8, 2) };
                    r.Click += (_, _) => { var s = Prompts.Restore(t.Id, v.Version); _promptMsg = $"Version {v.Version} ist jetzt wieder aktuell (als Version {s.Version})."; Show("ki-vorlagen"); };
                    sp.Children.Add(r);
                }
            }
        }
        return WCard(sp);
    }

    private Control MasterBuilder()
    {
        TextBox F(string n, string ph, bool multi = false) => new() { Name = "master-" + n, PlaceholderText = ph, AcceptsReturn = multi, TextWrapping = TextWrapping.Wrap, MinHeight = multi ? 54 : 0 };
        var role = F("role", "Rolle, z. B. „ein erfahrener Steuerberater“"); var goal = F("goal", "Ziel: Was soll am Ende herauskommen?", true);
        var ctx = F("context", "Hintergrund: Was muss die KI wissen?", true); var fmt = F("format", "Form: z. B. „Tabelle mit 3 Spalten“");
        var rules = F("rules", "Regeln, eine pro Zeile", true);
        var outp = new SelectableTextBlock { Name = "master-out", Foreground = Text, TextWrapping = TextWrapping.Wrap };
        var hints = new ContentControl();
        var build = new Button { Name = "master-build", Content = "Zusammensetzen", Background = Accent };
        build.Click += (_, _) => { outp.Text = PromptLibrary.Master(role.Text ?? "", goal.Text ?? "", ctx.Text ?? "", fmt.Text ?? "", rules.Text ?? ""); hints.Content = Hints(outp.Text); };
        var save = new Button { Name = "master-save", Content = "Als Vorlage speichern" };
        save.Click += (_, _) => { if (string.IsNullOrEmpty(outp.Text)) return; var s = Prompts.Save(null, "Masterprompt " + DateTime.Now.ToString("dd.MM. HH:mm"), "Masterprompts", outp.Text); _promptSel = s.Id; _promptMsg = "Als Vorlage gespeichert."; Show("ki-vorlagen"); };
        return WCard(new StackPanel { Spacing = 6, Children = { role, goal, ctx, fmt, rules, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { build, save } }, outp, hints } });
    }
}
