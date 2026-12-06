using System.Net;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.PromptAction;

namespace Trendo.App;

/// <summary>Auftragsleiste für Verbesserung 42. Liegt über dem bestehenden Seiteninhalt und ändert die Studio-Layouts nicht.</summary>
public partial class MainWindow
{
    /// <summary>Auftragsleiste: ein fertiger Plan ohne offene Freigabe oder Rückfrage wird gleich erledigt (Tests können das abschalten).</summary>
    public bool AutoRunPlans { get; set; } = true;

    private StudioWorkflow? _promptFlow;
    private string? _promptProject;
    private string? _promptRun;
    private WorkflowPhase? _promptPhase;

    private StudioWorkflow PromptFlow => _promptFlow ??= new StudioWorkflow(_core, model: new IntelligencePromptModel(Intel, BackendsAreLocal), services: PromptHostServices());

    private PromptServices PromptHostServices() => new()
    {
        Offline = _core.Offline,
        Ask = (question, system, token) => Intel.AskAsync(new KiRequest(question, system, UseKnowledge: false), token),
        Launch = LaunchCatalog,
        StartShare = StartApprovedShare,
        Runner = _deps.Runner,
        FindAdb = () => MobileBridge.FindAdb(File.Exists, Environment.GetEnvironmentVariable("LOCALAPPDATA"), Environment.GetEnvironmentVariable("PATH")),
        ReadBytes = ReadOnlyWeb.GetAsync,
        Probe = ReadOnlyWeb.ProbeLoopback,
    };

    private string LaunchCatalog(string exe, IReadOnlyList<string> args)
    {
        new ShellProcessLauncher().OpenWithArgs(exe, args);
        return "Gestartet: " + exe;
    }

    private string StartApprovedShare(string folder, TimeSpan duration)
    {
        var addresses = _opt.Isolated ? [] : ShareServer.LanAddresses(); // T-0796: im Testfenster nur 127.0.0.1
        var ip = addresses.Count > 0 ? addresses[0].Ip : IPAddress.Loopback;
        var server = new ShareServer(new FolderShare(folder, duration), ip, _core.Audit);
        // Freigabe läuft im Hintergrund (Task.Run): ActiveShare nur im UI-Thread tauschen, den Timer dort liest es auch
        ShareServer? previous = null;
        void Swap() { previous = ActiveShare; ActiveShare = server; }
        if (_ui.CheckAccess()) Swap(); else _ui.Invoke(Swap);
        if (previous is not null) previous.DisposeAsync().AsTask().Wait(1000);
        return "Geteilt, nur lesen, bis " + server.Share.Expires.ToString("HH:mm") + " Uhr: " + server.Url;
    }

    private bool BackendsAreLocal()
    {
        var list = KiBackendsOverride?.Invoke() ?? DefaultKiBackends();
        // KI-Dienste außerhalb des PCs fragt die Eingabeleiste nie (KiRequest.AllowRemote bleibt aus) – sie zählen hier nicht
        return list.Where(b => b is not IRemoteKiBackend).All(b => IntelligencePromptModel.Loopback(b.BaseUrl));
    }

    private string? NewestProject() => _core.Projects.List().OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id).FirstOrDefault()?.Id;

    /// <summary>Gehört auf diese Seite der Claude-Knopf? Jede Seite eines Studios (öffentlich für Tests); nicht Startbildschirm und Studio-Übersicht (eigene Eingabe).</summary>
    public bool ClaudeBelongs(string key) => key is not ("start" or "studios" or "suche" or "claude-verbinden") && !AssistLocalOnly(key) && ClaudeStudioOf(key) is { } m && StudioCatalog.For(m) is not null; // T-0782 H1b: nie bei KiLocalOnly

    /// <summary>Studio, für das Claude auf dieser Seite arbeitet: das Modul der Seite; die Business-Seiten (BUS-…) gehören zu „Online verkaufen“.</summary>
    public string? ClaudeStudioOf(string key) => ModuleOf(key) is { } m ? (m.StartsWith("BUS-", StringComparison.Ordinal) ? "STUDIO-ONLINE-BUSINESS-01" : m) : null;

    /// <summary>Schlanke Zeile nur mit „✳ Claude“ (rechts oben) – für den Fokusmodus, die Studio-Übersicht und die Suche.</summary>
    Control ClaudeSlimRow(string key, Control view)
    {
        var studio = ClaudeBelongs(key) ? ClaudeStudioOf(key) : null;
        var cc = new Button { Name = "auftrag-claude", Content = Windows.Active?.Id is { } aw && ClaudeDockOpen(aw) ? "Claude ✕" : "Claude", Height = 30 };
        ToolTip.SetTip(cc, studio is null ? "Claude öffnen – allgemein, mit deinem Abo" : $"Claude für „{StudioCatalog.NameOf(studio, studio)}“ öffnen");
        cc.Click += (_, _) => ClaudeDockToggle(studio, null);
        if (studio is not null) ClaudeAcceptDrop(cc, () => studio);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(8, 4, 8, 2) };
        // V4 (T-0663): außerhalb des Fokusmodus nur ein KI-Weg – Claude steht im Menü „KI ▾“ wie auf jeder anderen Seite (3D: samt „Programme hinzufügen“)
        if (KiMenuTop(key))
        {
            // T-0816b3: im 3D-Studio steht „KI ▾“ in der seiteneigenen KI-Zeile neben „Los“ (BuildPromptBar ohne Seite) – keine fast leere Zeile nur für das Menü
            if (key == "3d") { view.HorizontalAlignment = HorizontalAlignment.Stretch; view.VerticalAlignment = VerticalAlignment.Stretch; return view; }
            var items = new List<Control> { cc };
            if (studio is not null) items.AddRange(KiMenuOrder(ClaudeBarExtras(key, studio)));
            if (key == "3d" && studio is not null && StudioTools.Required.ContainsKey(studio)) items.Add(AddHubButton(studio));
            row.Children.Add(KiMenu(items, studio));
            DockPanel.SetDock(row, Avalonia.Controls.Dock.Top);
            view.HorizontalAlignment = HorizontalAlignment.Stretch; view.VerticalAlignment = VerticalAlignment.Stretch;
            return new DockPanel { LastChildFill = true, Children = { row, view } };
        }
        row.Children.Add(cc);
        // T-0620: im Fokusmodus fehlte „Markierung an Claude“ – in Fachprogrammen steht es wieder neben „Claude“
        if (FocusMode && studio is not null && (key is "text" or "tabelle" or "praesentation" || Programs.ContainsKey(key)) && !(Windows.Active?.Id is { } aw2 && ClaudeDockOpen(aw2)))
        {
            var ask = new Button { Name = "auftrag-claude-markierung", Content = "Markierung an Claude", Height = 30 };
            ToolTip.SetTip(ask, "Was du markiert hast, mit Claude besprechen (Strg+Umschalt+A)");
            ask.Click += (_, _) => ClaudeAskSelection(key);
            row.Children.Insert(0, ask);
        }
        DockPanel.SetDock(row, Avalonia.Controls.Dock.Top);
        view.HorizontalAlignment = HorizontalAlignment.Stretch; view.VerticalAlignment = VerticalAlignment.Stretch;
        return new DockPanel { LastChildFill = true, Children = { row, view } };
    }

    /// <summary>V-13 (T-0684): Seiten, die selbst ein KI-Gespräch oder eine geführte Beschreibung sind – dort steht keine zweite Eingabe darüber.</summary>
    public static readonly IReadOnlySet<string> OwnKiInputPages = new HashSet<string> { "ki-fragen", "ki", "dev" };
    /// <summary>Seiten, auf denen die Person die Auftragszeile ausdrücklich eingeblendet hat (bis Trendo beendet wird).</summary>
    readonly HashSet<string> _promptBarOpen = [];

    /// <summary>Hängt die Leiste an. Der Startbildschirm bleibt unverändert, damit der parallele Desktop-Auftrag dort frei bleibt.</summary>
    private Control WithPromptBar(string key, Control view)
    {
        // start und studios haben eine eigene Eingabezeile (T-0218). 3d: die Seite füllt die Höhe; die Leiste sitzt dort im linken Rollbereich.
        // Claude auch hier (Wunsch 02.11.2026): Fokusmodus (statt der KI-Zeile nur ein schlanker Claude-Knopf), Studio-Übersicht und Suche (Claude allgemein)
        // 3d: Claude oben rechts statt nur unten in der schmalen rechten Spalte (dort war der Knopf ohne Scrollen nicht zu sehen)
        if (key == "dateien") return view;
        if (key is "studios" or "suche" or "3d" || FocusMode && key is not "start") return ClaudeSlimRow(key, view);
        if (key is "start" or "studios" or "3d" or "dateien") return view; // Dateimanager wie Explorer/Finder/Dateien: ohne KI-Zeile (KI über Suche und Startmenü)
        var studio = ModuleOf(key);
        if (studio is null) return view;
        if (CapabilityCatalog.Find(studio) is null)
        {
            // keine Auftragsleiste für dieses Modul – Claude gehört trotzdem in jedes Studio (Wunsch 02.11.2026): schlanke Leiste nur mit Claude
            if (!ClaudeBelongs(key) || ClaudeStudioOf(key) is not { } cs) return view;
            var cc = new Button { Name = "auftrag-claude", Content = Windows.Active?.Id is { } aw && ClaudeDockOpen(aw) ? "Claude ✕" : "Claude", Height = 32, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(8, 6, 8, 2) };
            ToolTip.SetTip(cc, $"Claude für „{StudioCatalog.NameOf(cs, cs)}“ öffnen – mit deinem Abo, passend zu diesem Studio");
            cc.Click += (_, _) => ClaudeDockToggle(cs, null);
            ClaudeAcceptDrop(cc, () => cs); // Dateien oder Text auf „✳ Claude“ ziehen
            cc.Margin = new Avalonia.Thickness(0);
            var slim = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(8, 6, 8, 2) };
            slim.Children.Add(KiMenu([cc, .. KiMenuOrder(ClaudeBarExtras(key, cs))], cs)); // E1: ein Knopf „KI ▾“
            DockPanel.SetDock(slim, Avalonia.Controls.Dock.Top);
            view.HorizontalAlignment = HorizontalAlignment.Stretch; view.VerticalAlignment = VerticalAlignment.Stretch;
            return new DockPanel { LastChildFill = true, Children = { slim, view } };
        }
        // V-13 (T-0684, freigegeben 16.11.2026): Auf Seiten mit eigenem KI-Gespräch ist die Seite selbst die Eingabe – oben steht nur „KI ▾“.
        // Die Auftragszeile bleibt einen Klick entfernt („Auftragszeile zeigen“ im Menü), keine Funktion entfällt.
        if (OwnKiInputPages.Contains(key) && !_promptBarOpen.Contains(key))
        {
            var items = new List<Control>();
            if (ClaudeBelongs(key) && ClaudeStudioOf(key) is { } ks)
            {
                var kc = new Button { Name = "auftrag-claude", Content = Windows.Active?.Id is { } kw && ClaudeDockOpen(kw) ? "Claude ✕" : "Claude", Height = 32 };
                ToolTip.SetTip(kc, $"Claude für „{StudioCatalog.NameOf(ks, ks)}“ öffnen – mit deinem Abo, passend zu diesem Studio");
                kc.Click += (_, _) => ClaudeDockToggle(ks, null);
                items.Add(kc); items.AddRange(KiMenuOrder(ClaudeBarExtras(key, ks)));
            }
            var showBar = new Button { Name = "auftrag-zeile-zeigen", Content = "Auftragszeile zeigen", Height = 32 };
            ToolTip.SetTip(showBar, "Die Eingabezeile für Aufträge an dieses Studio über der Seite einblenden");
            showBar.Click += (_, _) => { _promptBarOpen.Add(key); Show(key); };
            items.Add(showBar);
            var only = new StackPanel { Name = "auftrag-nur-ki", Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Avalonia.Thickness(8, 6, 8, 2) };
            only.Children.Add(KiMenu(items, ClaudeBelongs(key) ? ClaudeStudioOf(key) : null));
            DockPanel.SetDock(only, Avalonia.Controls.Dock.Top);
            view.HorizontalAlignment = HorizontalAlignment.Stretch; view.VerticalAlignment = VerticalAlignment.Stretch;
            return new DockPanel { LastChildFill = true, Children = { only, view } };
        }
        var dock = new DockPanel { LastChildFill = true, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch };
        var bar = BuildPromptBar(studio, key);
        DockPanel.SetDock(bar, Avalonia.Controls.Dock.Top);
        dock.Children.Add(bar);
        view.HorizontalAlignment = HorizontalAlignment.Stretch;
        view.VerticalAlignment = VerticalAlignment.Stretch;
        dock.Children.Add(view);
        return dock;
    }

    /// <summary>T-0700 (offener Punkt aus T-0686): „Los“ der KI-Leiste ist golden, solange die Seite keine eigene goldene Hauptaktion zeigt.
    /// Sobald eine sichtbar ist (Hülle: die eine aus <see cref="ProgramOneGold"/>, sonst die goldene Aktion der Seite), wird „Los“ neutral – Enter und Klick bleiben gleich.</summary>
    public void PromptGoLook()
    {
        if (ActivePageRoot is not { } root) return;
        var go = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Button>().FirstOrDefault(b => b.Name == "auftrag-pruefen");
        if (go is null) return;
        // die KI-Leiste ist das oberste Kind der Seite, in dem „Los“ steckt
        var bar = Avalonia.LogicalTree.LogicalExtensions.GetLogicalAncestors(go).OfType<Control>().FirstOrDefault(c => ReferenceEquals(c.Parent, root)) ?? go;
        bool InBar(Button b) => Avalonia.LogicalTree.LogicalExtensions.GetLogicalAncestors(b).Any(a => ReferenceEquals(a, bar)) || b.Name is { } n && n.StartsWith("auftrag-", StringComparison.Ordinal);
        var pageGold = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Button>().Any(b => !ReferenceEquals(b, go) && !InBar(b) && b.IsEffectivelyVisible && IsGold(b));
        if (pageGold) { go.Background = Brushes.Transparent; go.BorderBrush = Edge; go.BorderThickness = new Avalonia.Thickness(1); go.Foreground = Text; go.Classes.Set("ruhig", true); }
        else { go.Background = Accent; go.ClearValue(Button.BorderBrushProperty); go.ClearValue(Button.BorderThicknessProperty); go.Foreground = OnAccent; go.Classes.Set("ruhig", false); }
    }

    /// <summary>E1 (T-0616, freigegeben 14.11.2026): ein Knopf „KI ▾“ neben „Los“ statt einer Reihe von KI-Knöpfen – im Klappmenü Claude, Markierung an Claude,
    /// Weiter mit dem letzten Projekt, kie.ai und Hinzufügen. Die Einträge behalten ihre Namen (Tests, Claude-Brücke) und stehen auch geschlossen im logischen Baum.
    /// Einträge mit eigenem Klappfeld (kie.ai) öffnen es am Knopf „KI ▾“.</summary>
    Control KiMenu(IReadOnlyList<Control> items, string? dropStudio)
    {
        var ki = new Button { Name = "ki-menu", Content = "KI ▾", Height = 32, MinWidth = 88, HorizontalContentAlignment = HorizontalAlignment.Center, Background = Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Avalonia.Thickness(1), Foreground = Text }; // T-0816b2 (N1): gleiche Breite und Form wie „Los“ – im Stil des ruhigen „Los“ (Rahmen, durchsichtig), nie auffälliger als die Hauptaktion
        ToolTip.SetTip(ki, "Claude, kie.ai und weitere KI-Hilfen für dieses Studio – Dateien oder Text hierher ziehen gibt sie Claude");
        AutomationProperties.SetName(ki, "KI-Menü");
        var list = new StackPanel { Name = "ki-menu-list", Spacing = 2, MinWidth = 240 };
        var pop = new Avalonia.Controls.Primitives.Popup { Name = "ki-menu-popup", PlacementTarget = ki, Placement = Avalonia.Controls.PlacementMode.BottomEdgeAlignedRight, IsLightDismissEnabled = true,
            Child = new Border { Background = GlassStrong, BorderBrush = Edge, BorderThickness = new Avalonia.Thickness(1), CornerRadius = new Avalonia.CornerRadius(10), Padding = new Avalonia.Thickness(6), Child = list } };
        foreach (var it in items)
        {
            if (it is Button b)
            {
                b.Height = double.NaN; b.MinHeight = 30; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left;
                b.Background = Brushes.Transparent; b.BorderThickness = new Avalonia.Thickness(0); b.Padding = new Avalonia.Thickness(10, 5);
                if (b.Flyout is { } fl) { b.Flyout = null; b.Click += (_, _) => { pop.IsOpen = false; fl.ShowAt(ki); }; }
                else b.Click += (_, _) => pop.IsOpen = false;
            }
            list.Children.Add(it);
        }
        ki.Click += (_, _) => pop.IsOpen = !pop.IsOpen;
        if (dropStudio is not null) ClaudeAcceptDrop(ki, () => dropStudio); // ziehen auf „KI ▾“ wie früher auf „Claude“
        return new Panel { Name = "ki-menu-host", VerticalAlignment = VerticalAlignment.Center, Children = { ki, pop } };
    }

    /// <summary>V4 (T-0663): In „Einfach“ (ohne Fokusmodus) steht Claude auf Studio-Übersicht, Suche und 3D im Menü „KI ▾“ oben rechts statt als eigener Knopf.</summary>
    bool KiMenuTop(string key) => !FocusMode && ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach && key is "studios" or "suche" or "3d";

    /// <summary>A2: „Programme hinzufügen …“ für Studios, die Programme brauchen (Eintrag im Menü „KI ▾“).</summary>
    Button AddHubButton(string studio)
    {
        var add = new Button { Name = "auftrag-hinzufuegen", Content = "Programme hinzufügen …", Height = 32 };
        ToolTip.SetTip(add, "Programme und KI, die dieses Studio braucht, finden und installieren");
        add.Click += (_, _) => OpenAddHubFor(studio);
        return add;
    }

    /// <summary>Reihenfolge im KI-Menü: Claude-Einträge zuerst, dann kie.ai.</summary>
    static IEnumerable<Control> KiMenuOrder(IEnumerable<Control> extras) => extras.OrderBy(c => c.Name == "auftrag-kie" ? 1 : 0);

    /// <summary>Hinweis in der Auftragszeile mit einem Beispiel, das zum Studio passt.</summary>
    internal static string PromptHint(string studio) => PromptChips.TryGetValue(studio, out var chips) && chips.Length > 0
        ? $"Schreib hier, was entstehen soll, z. B. „{chips[0]}“. Das Ergebnis siehst du zuerst und entscheidest dann."
        : "Schreib hier in normalen Worten, was entstehen soll. Das Ergebnis siehst du zuerst und entscheidest dann.";

    private Control BuildPromptBar(string studio, string? key = null)
    {
        var box = new TextBox
        {
            Name = "auftrag-prompt",
            PlaceholderText = PromptHint(studio),
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 32,
            MaxHeight = 72,
            FontSize = Schrift.Text,
            VerticalAlignment = VerticalAlignment.Center
        };
        AutomationProperties.SetName(box, "Auftrag an dieses Studio");
        // T-0816b3: ohne waagerechtes Rollen – sonst misst die innere Rollfläche den Platzhalter ungekürzt (über 1300 px), die Kürzung an Wortgrenzen greift nie
        // und die eingeklappte waagerechte Rollleiste zeichnet sich als graue Linie durch den Platzhalter. Beim Schreiben bricht das Feld ohnehin um (Grow).
        ScrollViewer.SetHorizontalScrollBarVisibility(box, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled);
        // T-0315: Programm-Assistent – versteht das offene Programm den Auftrag, arbeitet er im Dokument (Plan, Rückfragen, Vorschau); sonst der Studio-Ablauf
        var assistHost = new ContentControl { Name = "assist-host" };
        var assistTarget = AssistTargetFor(key);
        if (assistTarget is not null) box.PlaceholderText = $"Schreib hier, was in „{assistTarget.Title}“ entstehen oder sich ändern soll. Du siehst zuerst den Plan und entscheidest dann.";
        if (ClaudeNoClicks && ClaudeTakesStudioPrompts) box.PlaceholderText = "Schreib hier, was entstehen soll. Claude erledigt alles und zeigt dir das Ergebnis.";
        var liveThumb = new ContentControl { Name = "assist-live" };
        DispatcherTimer? liveTimer = null;
        if (key is not null && _assistTyped.TryGetValue(key, out var typed)) box.Text = typed.Prompt;
        var status = new TextBlock { Name = "auftrag-status", Text = "Noch nicht gestartet", Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 220 };
        AutomationProperties.SetName(status, "Stand des Auftrags");
        var preview = new TextBlock { Name = "auftrag-vorschau", Text = "Noch keine Vorschau.", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, MaxHeight = 36, TextTrimming = TextTrimming.CharacterEllipsis };
        AutomationProperties.SetName(preview, "Vorschau");
        var detail = new TextBlock { Name = "auftrag-detail", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        var pro = new TextBlock { Name = "auftrag-profi", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        var docNote = new TextBlock { Name = "auftrag-nicht-im-dokument", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, IsVisible = false }; // T-0707
        var proOn = false;
        StudioExecutionResult? last = null;
        var ability = P(CapabilityCatalog.UiLine(studio, PromptFlow.Adapters) + " Cloud-KI ist aus.", null, 12);
        ability.Name = "auftrag-faehigkeit";
        ability.TextTrimming = TextTrimming.CharacterEllipsis;
        ability.MaxHeight = 18;

        // Wunsch 01.11.2026: einfach – Wunsch eintippen, „Los“ (oder Enter); Trendo plant und erledigt es, fragt nur bei Bedarf, am Ende „Behalten? Ja / Nein“
        var check = new Button { Name = "auftrag-pruefen", Content = "Los", Height = 32, MinWidth = 88, Background = Accent, Foreground = OnAccent };
        ToolTip.SetTip(check, "Trendo plant und erledigt deinen Wunsch. Rückfragen nur, wenn nötig – am Ende entscheidest du: behalten oder nicht.");
        AutomationProperties.SetName(check, "Auftrag prüfen");
        var cancel = new Button { Name = "auftrag-abbrechen", Content = "Abbrechen", Height = 32, MinWidth = 104 };
        AutomationProperties.SetName(cancel, "Auftrag abbrechen");
        var approve = new Button { Name = "auftrag-freigabe", Content = "Einmal freigeben", Height = 32, MinWidth = 148, IsVisible = false };
        AutomationProperties.SetName(approve, "Diesen einen Vorgang freigeben");
        var answer = new Button { Name = "auftrag-antworten", Content = "Antwort übernehmen", Height = 32, MinWidth = 156, IsVisible = false };
        AutomationProperties.SetName(answer, "Antwort auf die Rückfrage übernehmen");
        var go = new Button { Name = "auftrag-los", Content = "Los", Height = 32, MinWidth = 72, Background = Accent, Foreground = OnAccent, IsVisible = false };
        AutomationProperties.SetName(go, "Plan ausführen");
        var undo = new Button { Name = "auftrag-rueckgaengig", Content = "Rückgängig", Height = 32, MinWidth = 110 };
        AutomationProperties.SetName(undo, "Letzte Fassung zurückholen");
        var mode = new Button { Name = "auftrag-modus", Content = "Profi", Height = 32, MinWidth = 64, Background = Brushes.Transparent, BorderThickness = new Avalonia.Thickness(0), Foreground = Muted, IsVisible = false };
        ToolTip.SetTip(mode, "Alle Einzelheiten des Plans zeigen");
        AutomationProperties.SetName(mode, "Einfach oder Profi");

        void FillPro()
        {
            if (!proOn) { pro.IsVisible = false; return; }
            pro.IsVisible = true;
            if (last is null) { pro.Text = "Profi: noch kein Plan."; return; }
            var lines = new List<string> { "Fassung " + last.Version };
            if (last.RoutingReason.Length > 0) lines.Add(last.RoutingReason);
            lines.AddRange(last.StepEvidence.Select(s => s.Label + ": " + s.Detail));
            lines.AddRange(last.Artifacts.Select(f => f.RelativePath));
            lines.AddRange(last.QaResults.Select(q => (q.Passed ? "Prüfung ok: " : "Prüfung nicht ok: ") + q.Detail));
            if (last.Receipt is not null) lines.Add("Beleg: " + last.Receipt);
            pro.Text = string.Join("\n", lines);
        }

        void ShowResult(StudioExecutionResult result)
        {
            last = result;
            _promptRun = result.RunId;
            _promptPhase = result.Phase;
            status.Text = Trendo.Core.PromptAction.StatusText.For(result);
            preview.Text = string.IsNullOrWhiteSpace(result.Preview) ? "Noch keine Vorschau." : (result.Preview.Length > 500 ? result.Preview[..500] : result.Preview);
            var lines = new List<string>();
            // Vor der Freigabe steht genau da, was freigegeben wird (Aktion und Ziel), nicht nur die Vorschau
            if (result.Status == RunStatus.AwaitingApproval)
                foreach (var req in _core.Approvals.Pending().Where(r => result.Approvals.Contains(r.Id))) lines.Add("Freigabe: " + req.Description);
            lines.AddRange(result.Questions.Select(q => q.Question));
            lines.AddRange(result.Errors);
            lines.AddRange(result.Warnings);
            detail.Text = string.Join("\n", lines.Where(l => l.Length > 0));
            detail.IsVisible = detail.Text is { Length: > 0 };
            approve.IsVisible = result.Status == RunStatus.AwaitingApproval;
            answer.IsVisible = result.Status == RunStatus.AwaitingInput;
            go.IsVisible = result.Phase == WorkflowPhase.Planned;
            FillPro();
            Sync();
            if (result.Artifacts.Count > 0) { MailTakeArtifacts(_promptProject, result); RefreshStudioBody(); } // T-0689: KI-Entwurf „mail.entwurf“ kommt ins offene Schreibfenster
            FilmAdoptResult(result); // T-0693: Drehbuch aus dem KI-Auftrag ins offene Dokument von „Filme machen“
        }

        void RefreshStudioBody()
        {
            if (CurrentView is "start" or "3d" or "") return;
            if (!_showMap.ContainsKey(CurrentView)) return;
            foreach (var frame in _frames.Values)
            {
                if (frame.Body.Content is not DockPanel dock || dock.Children.Count < 2) continue;
                if (dock.Children[0] is not Border { Name: "auftrag-leiste" }) continue;
                var view = _showMap[CurrentView]();
                view.HorizontalAlignment = HorizontalAlignment.Stretch;
                view.VerticalAlignment = VerticalAlignment.Stretch;
                dock.Children.RemoveAt(dock.Children.Count - 1);
                dock.Children.Add(view);
                return;
            }
        }

        StudioExecutionContext Ctx(string project) => new(project, CurrentPrincipal, CancellationToken.None, ResourceBudget.Default);

        check.Click += async (_, _) =>
        {
            // T-0707: eine Weiche für alle Einstiege (AssistRouteFor) – Claude-Bereich, Kette ins offene Dokument oder Studio-Ablauf ins Projekt
            docNote.IsVisible = false;
            var route = AssistRouteFor(key);
            // C1 (08.11.2026): ist Claude verbunden, setzt Claude den Auftrag um (rechts im Claude-Bereich, im Projekt des Studios); sonst plant Trendo selbst
            if ((box.Text ?? "").Trim().Length > 0 && route == AssistRoute.ClaudeBereich)
            {
                var asked = (box.Text ?? "").Trim();
                check.IsEnabled = false;
                try
                {
                    box.Text = "";
                    box.PlaceholderText = "Ändern oder ergänzen – Claude arbeitet im selben Projekt weiter …";
                    if (await ClaudeFromStudioBar(key is not null && ClaudeBelongs(key) ? ClaudeStudioOf(key) : studio, asked, t => status.Text = t)) return;
                    box.Text = asked;
                }
                finally { check.IsEnabled = true; }
            }
            // T-0728 (offen aus T-0723): im Programm „Code mit KI“ ist die Auftragszeile derselbe Weg wie „Mit KI ändern“ – Wunsch ins Dokument,
            // Plan mit Dateiblöcken, Vorschau als Unterschied, Ja/Nein je Änderung, ein Rückgängig-Schritt, Tests (statt der allgemeinen Kette über Dokumentfelder)
            if (route != AssistRoute.Projekt && key == CodeAiKey && ProgramActive(CodeAiKey) is { } codeDoc && (box.Text ?? "").Trim().Length > 0)
            {
                check.IsEnabled = false;
                try
                {
                    var wish = (box.Text ?? "").Trim();
                    if (wish != codeDoc.Text("wish")) codeDoc.Set("wish", wish, "Wunsch an die KI");
                    box.Text = "";
                    await CodeAiKiPropose(codeDoc);
                    return;
                }
                finally { check.IsEnabled = true; }
            }
            if (route != AssistRoute.Projekt && AssistTargetFor(key) is { } at && (box.Text ?? "").Trim().Length > 0)
            {
                check.IsEnabled = false;
                try { liveThumb.Content = null; if (await AssistStart(at, box.Text ?? "", assistHost, Trendo.Core.Programs.AssistEntry.Auftragszeile)) return; }
                finally { check.IsEnabled = true; }
            }
            // T-0707: Programm außerhalb der Programm-Hülle – sagen, dass das Ergebnis nicht ins offene Dokument kommt (statt still nur eine Projektdatei)
            if ((box.Text ?? "").Trim().Length > 0 && AssistNotInDocument(key) is { } outside) { docNote.Text = outside; docNote.IsVisible = true; }
            status.Text = "Plan wird erstellt";
            check.IsEnabled = false;
            try
            {
                var project = NewestProject();
                if (project is null)
                {
                    status.Text = "Rückfrage";
                    detail.Text = "Lege zuerst ein Projekt an.";
                    detail.IsVisible = true;
                    answer.IsVisible = false;
                    approve.IsVisible = false;
                    go.IsVisible = false;
                    return;
                }
                _promptProject = project;
                var ctx = Ctx(project);
                StudioExecutionResult result;
                if (_promptRun is not null && _promptPhase is WorkflowPhase.Planned or WorkflowPhase.Verified or WorkflowPhase.Failed or WorkflowPhase.NeedsApproval or WorkflowPhase.Produced or WorkflowPhase.Qa)
                    result = await Task.Run(() => PromptFlow.Revise(project, _promptRun, box.Text ?? "", ctx));
                else if (_promptRun is not null && _promptPhase is WorkflowPhase.NeedsClarification or WorkflowPhase.RevisionRequested)
                    result = await Task.Run(() => PromptFlow.Answer(project, _promptRun, PromptFields.Read(box.Text), ctx));
                else
                {
                    var id = "ui-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
                    var request = new StudioPromptRequest(id, project, studio, box.Text ?? "", [], "de", null, PrivacyMode.Local, new Provenance("oberflaeche", null, null));
                    result = await Task.Run(() => PromptFlow.Start(request, ctx));
                }
                await _ui.InvokeAsync(() => ShowResult(result));
                if (result.Phase == WorkflowPhase.Planned && AutoRunPlans) await RunLos(); // nichts offen: gleich erledigen
            }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
            finally { check.IsEnabled = true; }
        };
        cancel.Click += (_, _) =>
        {
            if (_promptProject is null || _promptRun is null)
            {
                status.Text = "Nichts zum Abbrechen.";
                detail.Text = "";
                detail.IsVisible = false;
                return;
            }
            try
            {
                var result = PromptFlow.Cancel(_promptProject, _promptRun, CurrentPrincipal, Ctx(_promptProject));
                ShowResult(result);
            }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
        };
        approve.Click += async (_, _) =>
        {
            if (_promptProject is null || _promptRun is null) return;
            approve.IsEnabled = false;
            try
            {
                var result = await Task.Run(() => PromptFlow.Approve(_promptProject, _promptRun, CurrentPrincipal, Ctx(_promptProject)));
                await _ui.InvokeAsync(() => ShowResult(result));
            }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
            finally { approve.IsEnabled = true; }
        };
        answer.Click += (_, _) =>
        {
            if (_promptProject is null || _promptRun is null) return;
            try
            {
                var result = PromptFlow.Answer(_promptProject, _promptRun, PromptFields.Read(box.Text), Ctx(_promptProject));
                ShowResult(result);
            }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
        };

        async Task RunLos()
        {
            if (_promptProject is null || _promptRun is null) { status.Text = "Zuerst den Wunsch eintippen."; return; }
            status.Text = "Wird erledigt …";
            go.IsEnabled = false;
            try
            {
                var result = await Task.Run(() => PromptFlow.Los(_promptProject, _promptRun, Ctx(_promptProject)));
                await _ui.InvokeAsync(() => ShowResult(result));
            }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
            finally { go.IsEnabled = true; }
        }
        go.Click += async (_, _) => await RunLos();
        // Enter schickt ab (Umschalt+Enter = neue Zeile)
        box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None && check.IsEnabled) { e.Handled = true; check.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        undo.Click += (_, _) =>
        {
            if (_promptProject is null || _promptRun is null)
            {
                status.Text = "Nichts zum Rückgängigmachen.";
                return;
            }
            try { ShowResult(PromptFlow.Undo(_promptProject, _promptRun, Ctx(_promptProject))); }
            catch (Exception ex)
            {
                status.Text = "Fehlgeschlagen";
                detail.Text = Trendo.Core.FriendlyError.Say(ex); ToolTip.SetTip(detail, Trendo.Core.FriendlyError.From(ex).Technical); // E7
                detail.IsVisible = true;
            }
        };
        mode.Click += (_, _) =>
        {
            proOn = !proOn;
            mode.Content = proOn ? "Einfach" : "Profi";
            FillPro();
        };

        // Ruhige Leiste (Vorgabe 2026-10-26 „schönere, verständlichere Oberfläche“): eine Zeile mit Eingabe und „Plan erstellen“.
        // Stand, Vorschau, Rückgängig, Abbrechen und Profi erscheinen erst, wenn es etwas dazu gibt. Die Fähigkeiten stehen im Tooltip.
        ability.IsVisible = false;
        ToolTip.SetTip(box, ability.Text);
        void Sync()
        {
            var active = status.Text != "Noch nicht gestartet";
            status.IsVisible = active;
            cancel.IsVisible = (active && last is null) || _promptPhase is WorkflowPhase.Planned or WorkflowPhase.NeedsApproval or WorkflowPhase.NeedsClarification;
            undo.IsVisible = last is not null;
            mode.IsVisible = last is not null;
            preview.IsVisible = preview.Text is { Length: > 0 } pv && pv != "Noch keine Vorschau.";
        }
        status.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) Sync(); };
        if (key is not null && _assistTyped.TryGetValue(key, out var lastLive) && lastLive.Live.Length > 0) preview.Text = lastLive.Live;
        // T-0315 Echtzeit-Vorschau beim Tippen: was der Assistent im offenen Programm tun würde (ohne KI, ohne etwas zu ändern)
        box.TextChanged += (_, _) =>
        {
            if (AssistTargetFor(key) is null) return;
            liveTimer?.Stop();
            liveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(AssistLiveDelayMs) };
            liveTimer.Tick += (_, _) =>
            {
                liveTimer!.Stop();
                if (AssistTargetFor(key) is not { } lt || _assistRuns.TryGetValue(assistHost, out var busy) && busy.Phase is "plan" or "fragen" or "läuft" or "vorschau") return;
                var (text, thumb) = AssistLive(lt, box.Text ?? "");
                preview.Text = text.Length > 0 ? text : "Noch keine Vorschau."; liveThumb.Content = thumb;
                if (key is not null) _assistTyped[key] = (box.Text ?? "", preview.Text);
            };
            liveTimer.Start();
        };
        preview.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) Sync(); };
        Sync();
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 6,
            Children = { check, go, answer, approve, undo, cancel, mode }
        };
        // E1 (T-0616): alle KI-Hilfen in einem Knopf „KI ▾“ neben „Los“
        var menu = new List<Control>();
        // Wunsch 01.11.2026: in jedem Studio – dein echtes Claude Code rechts im Studio-Fenster, im Projektordner, mit dem eingetippten Auftrag
        var cc = new Button { Name = "auftrag-claude", Content = Windows.Active?.Id is { } aw && ClaudeDockOpen(aw) ? "Claude schließen" : "Claude", Height = 32 };
        ToolTip.SetTip(cc, "Claude mit deinem Abo öffnen – wie im Web und in der App, mit eigenem Projekt für dieses Studio");
        cc.Click += (_, _) => ClaudeDockToggle(studio, box.Text);
        // T-0816b3: ohne Seite (3D-Studio) trägt diese Zeile in „Einfach“ das ganze KI-Menü (vorher stand „KI ▾“ allein in einer eigenen Zeile darüber)
        var menuKey = key ?? (KiMenuTop("3d") ? "3d" : null);
        if (menuKey is not null) menu.Add(cc);
        string? drop = null;
        if (menuKey is not null && ClaudeStudioOf(menuKey) is { } ccs) { drop = ccs; ClaudeAcceptDrop(cc, () => ccs); menu.AddRange(KiMenuOrder(ClaudeBarExtras(menuKey, ccs))); }
        // A2: Studios, die Programme brauchen, bekommen „Hinzufügen …“ direkt in ihrer Leiste
        if (StudioTools.Required.ContainsKey(studio)) menu.Add(AddHubButton(studio));
        if (menu.Count > 0) buttons.Children.Add(KiMenu(menu, drop));
        // T-0816b (D6): einzeilige, kompakte KI-Zeile (36 px) – ruhiges Linien-Symbol statt Emoji, einklappbar je Studio (Zustand gemerkt), Vorschläge als Klappliste unter dem Feld
        var spark = new Border { Name = "auftrag-symbol", Width = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(4, 0, 0, 0), Child = Ico(Mdi.StarFourPoints, 14, Muted) };
        ToolTip.SetTip(spark, "Sag der Trendo KI in deinen Worten, was dieses Studio für dich tun soll.");
        box.MaxHeight = Raster.Knopf; box.MinHeight = Raster.Knopf; box.Height = Raster.Knopf; box.TextWrapping = TextWrapping.NoWrap; box.VerticalContentAlignment = VerticalAlignment.Center;
        var collapsed = key is not null && KiBarCollapsed(studio);
        var fold = new Button { Name = "auftrag-einklappen", Width = Raster.KnopfKlein, Height = Raster.KnopfKlein, Padding = new Avalonia.Thickness(0), Background = Brushes.Transparent, BorderThickness = new Avalonia.Thickness(0),
            CornerRadius = new Avalonia.CornerRadius(Raster.EckeKlein), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Content = Ico(collapsed ? Mdi.ChevronDown : Mdi.ChevronUp, 14, Muted), IsVisible = key is not null };
        var foldTip = collapsed ? "Ausklappen – die KI-Zeile wieder zeigen" : "Einklappen – KI-Zeile ausblenden, mehr Platz für die Arbeit"; // kurzes Wort am Knopf (Einfach), voller Name für Bildschirmleser
        ToolTip.SetTip(fold, foldTip); AutomationProperties.SetName(fold, collapsed ? "KI-Zeile zeigen" : "KI-Zeile einklappen");
        fold.Click += (_, _) => { if (key is not null) { KiBarSetCollapsed(studio, !KiBarCollapsed(studio)); Show(key); } };
        // Vorschläge (G3) stehen nicht mehr als zweite Zeile da, sondern klappen unter dem Feld auf, solange es den Fokus hat (Pfeil runter wählt sie mit der Tastatur)
        var chips = (Panel)PromptChipRow(studio, box);
        chips.Margin = new Avalonia.Thickness(0);
        var chipPop = new Avalonia.Controls.Primitives.Popup { Name = "auftrag-chips-popup", PlacementTarget = box, Placement = Avalonia.Controls.PlacementMode.BottomEdgeAlignedLeft, VerticalOffset = 4, IsLightDismissEnabled = false,
            Child = new Border { Background = GlassStrong, BorderBrush = Edge, BorderThickness = new Avalonia.Thickness(1), CornerRadius = new Avalonia.CornerRadius(Raster.Ecke), Padding = new Avalonia.Thickness(Raster.A8, Raster.A8, Raster.A4, Raster.A4), MaxWidth = 720,
                Child = new StackPanel { Spacing = Raster.A4, Children = { new TextBlock { Text = "Vorschläge", Foreground = Muted, FontSize = Schrift.Hilfe }, chips } } } };
        var chipsDismissed = false; // Esc: bis zur nächsten Eingabe zu
        _chipPops.Add(new WeakReference<Avalonia.Controls.Primitives.Popup>(chipPop));
        // T-0816b2 (M5): in der Liste führen Esc und Pfeil hoch (vom ersten Vorschlag) zurück ins Feld
        chips.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            var firstChip = chips.Children.OfType<Button>().FirstOrDefault();
            if (e.Key == Key.Escape || (e.Key == Key.Up && firstChip is not null && firstChip.IsKeyboardFocusWithin)) { if (e.Key == Key.Escape) chipsDismissed = true; box.Focus(NavigationMethod.Tab); if (e.Key == Key.Escape) chipPop.IsOpen = false; e.Handled = true; }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        bool InChips() => chipPop.Child is Control pc && pc.IsKeyboardFocusWithin;
        void SyncChips() => chipPop.IsOpen = !chipsDismissed && chips.IsVisible && chips.Children.Count > 0 && (box.IsFocused || InChips()) && box.IsEffectivelyVisible;
        box.TextChanged += (_, _) => { chipsDismissed = false; SyncChips(); }; // nach Esc öffnet die nächste Eingabe die Liste wieder
        box.GotFocus += (_, _) => SyncChips();
        box.LostFocus += (_, _) => _ui.Post(() => { if (!box.IsFocused && !InChips()) chipsDismissed = false; SyncChips(); }); // Feld verlassen: beim nächsten Betreten wieder Vorschläge
        chips.PropertyChanged += (_, e) => { if (e.Property == Avalonia.Visual.IsVisibleProperty) SyncChips(); };
        foreach (var c in chips.Children.OfType<Button>()) { c.Height = Raster.KnopfKlein; c.Padding = new Avalonia.Thickness(Raster.A12, 0); c.VerticalContentAlignment = VerticalAlignment.Center; c.LostFocus += (_, _) => _ui.Post(SyncChips); }
        box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Down && chipPop.IsOpen && chips.Children.OfType<Button>().FirstOrDefault() is { } first) { first.Focus(NavigationMethod.Tab); e.Handled = true; }
            else if (e.Key == Key.Escape && chipPop.IsOpen) { chipsDismissed = true; chipPop.IsOpen = false; e.Handled = true; }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        var zh = _settings.Density == "kompakt" ? Raster.KnopfKlein : Raster.Knopf; // T-0816b2 (N8): bei „Kompakt“ Feld, Knöpfe und KI-Zeile gleich 28 hoch, wie die übrigen Zeilen
        var row = new Grid { Name = "auftrag-zeile", ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*,Auto,Auto"), ColumnSpacing = Raster.A8, Height = zh };
        // T-0816b2 (M2): im Ruhezustand eine Zeile (32 px); beim Schreiben wächst das Feld bis drei Zeilen, damit mehrzeilige Aufträge (Umschalt+Enter) sichtbar bleiben.
        // Der Platzhalter wird nur an Wortgrenzen gekürzt – nie mitten im Wort.
        box.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.Name(Avalonia.Styling.Selectors.OfType<TextBlock>(Avalonia.Styling.Selectors.Template(Avalonia.Styling.Selectors.OfType<TextBox>(x))), "PART_Placeholder"))
            { Setters = { new Avalonia.Styling.Setter(TextBlock.TextTrimmingProperty, TextTrimming.WordEllipsis), new Avalonia.Styling.Setter(TextBlock.TextWrappingProperty, TextWrapping.NoWrap) } });
        void Grow(bool on)
        {
            var multi = on || (box.Text ?? "").Contains('\n');
            box.TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap;
            box.Height = multi ? double.NaN : zh;
            box.MaxHeight = multi ? zh * 2 + Raster.A8 : zh;
            row.Height = multi ? double.NaN : zh; row.MinHeight = zh;
        }
        box.MinHeight = 0; Grow(false); // Ruhezustand: eine Zeile in Zeilenhöhe
        box.GotFocus += (_, _) => Grow(true);
        box.LostFocus += (_, _) => _ui.Post(() => { if (!box.IsFocused) Grow(false); });
        Grid.SetColumn(fold, 0);
        Grid.SetColumn(spark, 1);
        Grid.SetColumn(box, 2);
        Grid.SetColumn(buttons, 3);
        Grid.SetColumn(status, 4);
        row.Children.Add(fold);
        row.Children.Add(spark);
        row.Children.Add(box);
        row.Children.Add(buttons);
        row.Children.Add(status);
        row.Children.Add(chipPop);
        foreach (var b in buttons.Children.OfType<Button>()) { b.Height = zh; b.MinHeight = 0; b.Padding = new Avalonia.Thickness(b.Padding.Left, 0, b.Padding.Right, 0); b.HorizontalContentAlignment = HorizontalAlignment.Center; b.VerticalContentAlignment = VerticalAlignment.Center; }
        // Mac/GNOME: die KI-Zeile ist zugleich die Titelleiste des Studio-Fensters (Ampel links bzw. Schließen rechts, Titel, ziehbar)
        if (key is not null && _style is "mac" or "linux")
        {
            var newPage = _unifiedPages.Add(key);
            var winTitle = new TextBlock { Name = "head-title", Text = WindowOfPage(key)?.Title ?? PageTitle(key) /* T-0816: Titel = sichtbarer Inhalt („Projekte“), nicht der Modulname */, FontWeight = FontWeight.Bold, FontSize = Schrift.Text, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Avalonia.Thickness(4, 0, 8, 0), MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis };
            var caps = OsHeaderCaps(key);
            // Zurück zur vorigen Seite im Fenster (sonst in der weggefallenen Titelleiste)
            var backWin = WindowOfPage(key);
            // T-0816c (D12): schlichtes Chevron-Symbol ohne graue Fläche (wie Finder/Nautilus), auch in „Einfach“ ohne angehängtes Wort –
            // das Wort steht im Hinweis und für Bildschirmleser
            var hb = new Button { Name = "head-back", FontSize = Schrift.Abschnitt, Width = 30, Height = 30, Padding = new Avalonia.Thickness(0), Background = Brushes.Transparent, BorderThickness = new Avalonia.Thickness(0), CornerRadius = new Avalonia.CornerRadius(6),
                Foreground = Text, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, IsEnabled = backWin?.CanGoBack ?? false, VerticalAlignment = VerticalAlignment.Center };
            var hbIcon = new Avalonia.Controls.Shapes.Path { Name = "head-back-icon", Data = Geometry.Parse(Mdi.ChevronLeft), Stretch = Stretch.Uniform, Width = 18, Height = 18, Fill = Text, Opacity = hb.IsEnabled ? 1 : 0.45 };
            hb.Content = hbIcon;
            hb.PropertyChanged += (_, e) => { if (e.Property == IsEnabledProperty) hbIcon.Opacity = hb.IsEnabled ? 1 : 0.45; };
            foreach (var rk in new[] { "ButtonBackgroundDisabled", "ButtonBorderBrushDisabled" }) hb.Resources[rk] = Brushes.Transparent;
            SimpleWords.Keep(hb); SimpleWords.Named(hb, "Zurück"); hb.Click += (_, _) => { if (WindowOfPage(key) is { } bw) GoBack(bw.Id); };
            // T-0816 (Gegenprüfung, KANN): ohne vorige Seite wie im System nur blass – kein grauer Kasten mit grauer Schrift (Fluent-Vorlage „deaktiviert“)
            hb.Styles.Add(new Avalonia.Styling.Style(x => x.OfType<Button>().Class(":disabled").Template().OfType<Avalonia.Controls.Presenters.ContentPresenter>())
                { Setters = { new Avalonia.Styling.Setter(Avalonia.Controls.Presenters.ContentPresenter.BackgroundProperty, Brushes.Transparent), new Avalonia.Styling.Setter(Avalonia.Controls.Presenters.ContentPresenter.ForegroundProperty, Muted) } });
            caps = _style == "mac" ? new StackPanel { Orientation = Orientation.Horizontal, Children = { caps, hb } } : caps;
            row.ColumnDefinitions = new ColumnDefinitions(_style == "mac" ? "Auto,Auto,Auto,Auto,*,Auto,Auto" : "Auto,Auto,Auto,*,Auto,Auto,Auto");
            if (_style == "mac") { Grid.SetColumn(caps, 0); Grid.SetColumn(winTitle, 1); Grid.SetColumn(fold, 2); Grid.SetColumn(spark, 3); Grid.SetColumn(box, 4); Grid.SetColumn(buttons, 5); Grid.SetColumn(status, 6); }
            else { Grid.SetColumn(winTitle, 0); Grid.SetColumn(fold, 1); Grid.SetColumn(spark, 2); Grid.SetColumn(box, 3); Grid.SetColumn(buttons, 4); Grid.SetColumn(status, 5); Grid.SetColumn(caps, 6); }
            row.Children.Add(caps);
            if (_style == "linux") { var tl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { hb, winTitle } }; Grid.SetColumn(tl, 0); row.Children.Add(tl); }
            else row.Children.Add(winTitle);
            // eingeklappt: nur Titel, Fensterknöpfe und der Knopf zum Ausklappen – die Leiste bleibt die Titelleiste des Fensters
            if (collapsed) { spark.IsVisible = false; box.IsVisible = false; buttons.IsVisible = false; status.IsVisible = false; }
            var head = new Border
            {
                Name = "auftrag-leiste", Tag = studio, Background = Brush.Parse(_style == "mac" ? (_theme == "hell" ? "#FFECECEC" : "#FF2A2A2C") : (_theme == "hell" ? "#FFEBEBED" : "#FF2E2E32")),
                BorderBrush = Edge, BorderThickness = new Avalonia.Thickness(0, 0, 0, 1), Padding = new Avalonia.Thickness(10, 2), Margin = new Avalonia.Thickness(0, 0, 0, Raster.A4),
                Child = KiStack(row, preview, liveThumb, AssistAttached(key, assistHost), docNote, detail, pro)
            };
            if (collapsed) head.Classes.Add("eingeklappt");
            ability.IsVisible = false; // wie im System: keine Zusatzzeile über der Titelleiste (steht im Tooltip)
            ToolTip.SetTip(box, ability.Text);
            preview.IsVisible = false; // Vorschau-Zeile erst, wenn es eine Vorschau gibt – die Leiste bleibt einzeilig wie eine Titelleiste
            preview.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) preview.IsVisible = preview.Text is { Length: > 0 } pt && pt != "Noch keine Vorschau."; };
            OsHeaderDrag(head, key);
            if (newPage) _ui.Post(LayoutWindows); // Titelleiste des Fensters ausblenden
            if (collapsed) WireUnfold(head);
            return head;
        }
        var bar = new Border
        {
            Name = "auftrag-leiste",
            Tag = studio,
            // T-0816b (D6): keine Karte über der Seite – eine flache Zeile ohne Rahmen; die Seite darunter hat ihren eigenen Rand
            Background = Brushes.Transparent,
            BorderThickness = new Avalonia.Thickness(0),
            Padding = new Avalonia.Thickness(Raster.A4, 2),
            Margin = new Avalonia.Thickness(0, 0, 0, Raster.A4),
            IsVisible = !collapsed,
            Child = KiStack(ability, row, preview, liveThumb, AssistAttached(key, assistHost), docNote, detail, pro)
        };
        if (collapsed) bar.Classes.Add("eingeklappt"); // eingeklappt: der Knopf „KI-Zeile“ in der Titelleiste des Fensters holt sie zurück (PresentPage)
        if (collapsed) WireUnfold(bar);
        return bar;

        // T-0816b2 (H2): eine eingeklappte KI-Zeile versteckt nie, was die Person beantworten oder sehen muss. Sobald der Assistent, die Live-Vorschau,
        // ein Hinweis oder ein Auftrag mit Rückfrage, Plan oder Ja/Nein-Freigabe erscheint, klappt sie von selbst auf (und bleibt so gemerkt).
        // Läuft nur etwas im Hintergrund, zeigt der Knopf „KI-Zeile“ in der Titelleiste einen Punkt und den Stand.
        void WireUnfold(Border host)
        {
            var open = false;
            void Unfold()
            {
                if (open || key is null) return;
                open = true;
                KiBarSetCollapsed(studio, false);
                host.Classes.Remove("eingeklappt");
                if (_style is "mac" or "linux") { spark.IsVisible = true; box.IsVisible = true; buttons.IsVisible = true; status.IsVisible = status.Text != "Noch nicht gestartet"; }
                else host.IsVisible = true;
                fold.Content = Ico(Mdi.ChevronUp, 14, Muted);
                ToolTip.SetTip(fold, "Einklappen – KI-Zeile ausblenden, mehr Platz für die Arbeit"); AutomationProperties.SetName(fold, "KI-Zeile einklappen");
                if (WindowOfPage(key) is { } kw && _kiTitleButtons.TryGetValue(kw.Id, out var tbtn)) { tbtn.IsVisible = false; tbtn.Tag = null; }
            }
            void Mark()
            {
                if (open || key is null || WindowOfPage(key) is not { } kw || !_kiTitleButtons.TryGetValue(kw.Id, out var tbtn)) return;
                var busy = status.Text is { Length: > 0 } st && st != "Noch nicht gestartet";
                if (tbtn.Content is StackPanel tsp && tsp.Children.OfType<Avalonia.Controls.Shapes.Ellipse>().FirstOrDefault() is { } dot) dot.IsVisible = busy;
                ToolTip.SetTip(tbtn, busy ? "KI-Zeile wieder zeigen – Stand: " + status.Text : "KI-Zeile wieder zeigen");
            }
            bool NeedsPerson() => _promptPhase is WorkflowPhase.Planned or WorkflowPhase.NeedsApproval or WorkflowPhase.NeedsClarification;
            foreach (var cc in new[] { assistHost, liveThumb })
                cc.PropertyChanged += (_, e) => { if (e.Property == ContentControl.ContentProperty && cc.Content is not null) Unfold(); };
            foreach (var tb in new[] { detail, docNote })
                tb.PropertyChanged += (_, e) => { if (e.Property == Avalonia.Visual.IsVisibleProperty && tb.IsVisible) Unfold(); };
            status.PropertyChanged += (_, e) => { if (e.Property != TextBlock.TextProperty) return; if (NeedsPerson()) Unfold(); else Mark(); };
        }
    }

    /// <summary>T-0816b (D6): Inhalt der KI-Zeile ohne leere Abstände – leere Ablagen (Live-Vorschau, Assistent) nehmen keinen Platz, solange sie nichts zeigen;
    /// Zusatzzeilen (Vorschau, Stand, Profi) bekommen ihren Abstand selbst. So bleibt die Zeile im Ruhezustand genau eine Knopfhöhe hoch.</summary>
    static StackPanel KiStack(params Control[] items)
    {
        var sp = new StackPanel { Spacing = 0 };
        foreach (var c in items)
        {
            if (c is ContentControl cc && c is not Button)
            {
                cc.Margin = new Avalonia.Thickness(0, Raster.A4, 0, 0);
                cc.IsVisible = cc.Content is not null;
                cc.PropertyChanged += (_, e) => { if (e.Property == ContentControl.ContentProperty) cc.IsVisible = cc.Content is not null; };
            }
            else if (c is TextBlock && sp.Children.Count > 0) c.Margin = new Avalonia.Thickness(c.Margin.Left, c.Margin.Top + Raster.A4, c.Margin.Right, c.Margin.Bottom);
            sp.Children.Add(c);
        }
        return sp;
    }

    /// <summary>T-0816b (D6): Ist die KI-Zeile in diesem Studio eingeklappt? (Zustand je Studio in den Einstellungen gemerkt)</summary>
    public bool KiBarCollapsed(string studio) => _settings.KiZeileEingeklappt.Contains(studio, StringComparer.OrdinalIgnoreCase);

    /// <summary>T-0816b (D6): KI-Zeile eines Studios ein- oder ausklappen und merken.</summary>
    public void KiBarSetCollapsed(string studio, bool collapsed)
    {
        _settings.KiZeileEingeklappt = [.. _settings.KiZeileEingeklappt.Where(s => !string.Equals(s, studio, StringComparison.OrdinalIgnoreCase)), .. collapsed ? new[] { studio } : []];
        SaveSettings();
    }

    /// <summary>T-0816b (D6): Knopf „KI-Zeile“ in der Titelleiste eines Fensters zeigen, solange die Seite darin eine eingeklappte KI-Zeile hat (Trendo- und Windows-Stil).</summary>
    void SyncKiTitleButton(string windowId, string key, Control content)
    {
        if (!_kiTitleButtons.TryGetValue(windowId, out var btn)) return;
        var folded = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(content).OfType<Border>().FirstOrDefault(b => b.Name == "auftrag-leiste" && b.Classes.Contains("eingeklappt"));
        btn.IsVisible = folded is not null && _style is not ("mac" or "linux");
        btn.Tag = folded is null ? null : (folded.Tag as string, key);
    }
}
