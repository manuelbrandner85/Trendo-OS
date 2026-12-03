using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>T-0810: Dateibaum Stufe 2 (Code-Editor, „Code mit KI“) – Mehrfachauswahl wie in VS Code / JetBrains (eigene Umsetzung):
/// Strg+Klick schaltet um (Mac-Stil: ⌘-Klick), Umschalt+Klick wählt den Bereich, Strg+A alles Sichtbare, Markierung in Dunkel-Gold. Kopieren und
/// Verschieben laufen im Hintergrund; dauert es länger als <see cref="CodeTreeProgressDelay"/>, erscheint über dem Baum ein Fortschritt mit „Abbrechen“.
/// Für Claude: „Mehrere markieren …“ (Einträge benennen) – Markieren selbst ändert nichts auf der Platte.</summary>
public partial class MainWindow
{
    /// <summary>Laufende Kopie/Verschiebung eines Baums: Abbrechen, Fortschritt, Zeitmessung für die Schwelle, Anzeige sichtbar?</summary>
    sealed class CtJob(bool copy, Action<string>? pace)
    {
        public readonly CancellationTokenSource Cts = new();
        public readonly TransferProgress Progress = new() { BeforeFile = pace };
        public readonly System.Diagnostics.Stopwatch Watch = System.Diagnostics.Stopwatch.StartNew();
        public bool Copy = copy, Shown, Measured, CancelAsked;
        public int Total; // oberste Einträge des Auftrags
        public string Root = ""; public IReadOnlyList<string> Sources = []; public string? TargetDir; // Korrektur 1: Projekt und Quellen des Auftrags (H1 Wechsel, H3 Speichern)
        public Task? Running; public bool Abandoned; // Korrektur 1 (H1): laufender Hintergrund-Teil; beim Projektwechsel/Schließen aufgegeben
        public DispatcherTimer? Timer;
    }

    /// <summary>Schwelle, ab der der Fortschritt sichtbar wird (kein Flackern bei kleinen Aktionen). Bis dahin wartet der Baum kurz auf das Ergebnis.</summary>
    public TimeSpan CodeTreeProgressDelay { get; set; } = TimeSpan.FromSeconds(0.5);

    /// <summary>Für Tests: wird im Hintergrund vor jeder kopierten Datei aufgerufen (z. B. um das Kopieren zu bremsen). Kopiert wird trotzdem echt.</summary>
    public Action<string>? CodeTreeCopyPace { get; set; }

    readonly Dictionary<string, Control> _ctContainer = [];
    readonly Dictionary<string, CodeTreeHost> _ctHost = [];
    readonly Dictionary<string, ContextMenu> _ctMenu = [];
    /// <summary>Korrektur 3: Hinweis auf eine Rettung („deine Änderungen sind als … gesichert“) – wird an die Abschlussmeldung des Auftrags angehängt.</summary>
    readonly Dictionary<string, string> _ctRescueNote = [];

    /// <summary>Für Tests (Korrektur 1, H4): was der Baum <paramref name="prefix"/> nach einem Ziehen meldet – wie nach dem echten Ziehen mit diesem Ergebnis.</summary>
    public void CodeTreeAfterDrag(string prefix, IReadOnlyList<string> paths, DragDropEffects result) { if (_ctHost.TryGetValue(prefix, out var h)) CtDragOutResult(h, paths, result); }
    /// <summary>Für Tests: neues Ziehen beginnt (wie beim Start mit der Maus).</summary>
    public void CodeTreeDragBegins() => _ctDropSeen = false;
    readonly Dictionary<string, (TextBlock Text, TextBlock Current, ProgressBar Bar)> _ctProgress = [];
    readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, CtLook> _ctLook = new();
    sealed record CtLook(IBrush? Back, IBrush? Border, Thickness Thick);

    static readonly IBrush CtSelBack = Brush.Parse("#3A2F12");

    // ───────────── Auswahl ─────────────

    /// <summary>Für Tests und Claude: alle markierten Einträge (bei Einzelauswahl das gewählte Element).</summary>
    public IReadOnlyList<string> CodeTreeSelection(string prefix)
    {
        var s = CtState(prefix);
        return s.Multi.Count > 0 ? [.. s.Multi] : s.Sel is { } x ? [x] : [];
    }

    /// <summary>Für Tests: läuft gerade eine Kopie/Verschiebung im Hintergrund (Fortschritt sichtbar)?</summary>
    public bool CodeTreeBusy(string prefix) => CtState(prefix).Busy;
    /// <summary>Für Tests: Text der Fortschrittsanzeige (leer = keine).</summary>
    public string CodeTreeProgressText(string prefix) => CtState(prefix) is { Busy: true, Job: { } j } ? CtProgressLine(j) : "";

    static string CtProgressLine(CtJob j) => j.CancelAsked ? "Wird abgebrochen …" : j.Progress.Line(j.Copy);

    /// <summary>Was die Aktionen betreffen: die Auswahl ohne Projektordner, Eltern + Kind nur einmal (nur der Ordner).</summary>
    IReadOnlyList<string> CtSelected(CodeTreeHost h) =>
        CodeTreeOps.TopLevel(CodeTreeSelection(h.Prefix).Where(p => !SamePath(p, h.Root) && CtUnder(p, h.Root) && (File.Exists(p) || Directory.Exists(p))));

    /// <summary>Strg (Mac-Stil auch ⌘) zum Umschalten.</summary>
    bool CtToggleMod(KeyModifiers m) => m.HasFlag(KeyModifiers.Control) || _style == "mac" && m.HasFlag(KeyModifiers.Meta);

    /// <summary>Sichtbare Knoten des Baums in Reihenfolge (für den Bereich mit Umschalt und Strg+A).</summary>
    List<string> CtShown(string prefix) => _ctContainer.TryGetValue(prefix, out var c)
        ? [.. c.GetLogicalDescendants().OfType<Button>().Select(b => b.Tag).OfType<CtNode>().Select(n => n.Path)] : [];

    /// <summary>Klick auf einen Knoten mit Strg/Umschalt: Auswahl ändern statt öffnen bzw. aufklappen. Rückgabe true = so behandelt (der Aufrufer zeichnet neu).
    /// Ohne Zusatztaste false – dann gilt die gewohnte Einzelbedienung (wählen, Datei öffnen, Ordner auf-/zuklappen).</summary>
    internal bool CodeTreeClick(string prefix, string path)
    {
        var s = CtState(prefix);
        var m = s.ClickMods; s.ClickMods = KeyModifiers.None;
        return CodeTreeClick(prefix, path, m);
    }

    /// <summary>Für Tests: Klick auf einen Knoten mit Zusatztasten auswerten (wie ein echter Strg-/Umschalt-Klick).</summary>
    public bool CodeTreeClick(string prefix, string path, KeyModifiers m)
    {
        var s = CtState(prefix);
        path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)); // gleiche Schreibweise wie die Knoten (sonst fällt es beim Neuzeichnen heraus)
        var toggle = CtToggleMod(m); var range = m.HasFlag(KeyModifiers.Shift);
        if (!toggle && !range) return false;
        // bisher gewählt = zuletzt angeklickt (Anker); der Tastatur-Fokus (Sel) springt schon beim Drücken auf den neuen Knoten
        if (s.Multi.Count == 0 && (s.Anchor ?? s.Sel) is { } cur && (File.Exists(cur) || Directory.Exists(cur)) && CtShown(prefix).Any(x => SamePath(x, cur))) s.Multi.Add(cur);
        if (range)
        {
            var shown = CtShown(prefix);
            var a = s.Anchor ?? s.Sel;
            var i0 = a is null ? -1 : shown.FindIndex(x => SamePath(x, a)); var i1 = shown.FindIndex(x => SamePath(x, path));
            if (i0 < 0 || i1 < 0) { i0 = i1; }
            if (!toggle) s.Multi.Clear();
            if (i1 >= 0) for (var i = Math.Min(i0, i1); i <= Math.Max(i0, i1); i++) if (!s.Multi.Any(x => SamePath(x, shown[i]))) s.Multi.Add(shown[i]);
            s.Sel = path; // der Anker bleibt (wie im Explorer)
        }
        else
        {
            var k = s.Multi.FindIndex(x => SamePath(x, path));
            if (k >= 0) { s.Multi.RemoveAt(k); s.Sel = s.Multi.LastOrDefault(); }
            else { s.Multi.Add(path); s.Sel = path; }
            s.Anchor = path;
        }
        s.Focus = path; // T-0811: Fokusrahmen auf dem zuletzt angeklickten Eintrag
        CtRefreshLook(prefix);
        return true;
    }

    /// <summary>Strg+A (Mac ⌘A) im Baum: alle sichtbaren Einträge markieren (ohne den Projektordner).</summary>
    public void CodeTreeSelectAll(string prefix)
    {
        var s = CtState(prefix); var shown = CtShown(prefix);
        s.Multi.Clear(); s.Multi.AddRange(shown);
        s.Sel = shown.FirstOrDefault(); s.Anchor = s.Sel;
        s.Msg = $"{shown.Count} Einträge markiert.";
        CtRefreshLook(prefix);
    }

    /// <summary>Markierung neu zeichnen (ohne den Baum neu aufzubauen – ein offenes Rechtsklick-Menü bleibt offen): Dunkel-Gold für markierte Einträge.</summary>
    void CtRefreshLook(string prefix)
    {
        if (_ctMenu.TryGetValue(prefix, out var menu)) CmdMenuRefresh(menu); // Korrektur 2 (H7): „Löschen (3)“ usw. sofort frei – auch für Claude
        if (!_ctContainer.TryGetValue(prefix, out var c)) return;
        var s = CtState(prefix);
        foreach (var b in c.GetLogicalDescendants().OfType<Button>())
        {
            if (b.Tag is not CtNode n) continue;
            if (!_ctLook.TryGetValue(b, out var look)) _ctLook.Add(b, look = new CtLook(b.Background, b.BorderBrush, b.BorderThickness));
            var on = s.Multi.Count > 0 && s.Multi.Any(x => SamePath(x, n.Path));
            b.Background = on ? CtSelBack : look.Back;
            b.BorderBrush = on ? CtGoldBrush : look.Border;
            b.BorderThickness = on ? new Thickness(1) : look.Thick;
            b.Classes.Set("ct-markiert", on);
            CtDecorate(prefix, s, b, n.Path, on, look.Back); // T-0811: Fokusrahmen, Einzelauswahl, Bildschirmleser
        }
        CtCountRefresh(prefix, c); // T-0811: Statuszeile „5 markiert“, Anzahl für Bildschirmleser
    }

    /// <summary>Einträge nach Namen markieren („Mehrere markieren …“, für Tastatur und Claude): Pfade im Projekt, getrennt durch Komma, Strichpunkt oder neue Zeile,
    /// z. B. „main.py, src/hilfe.py“. Ordner darüber klappen auf. Ändert nichts auf der Platte.</summary>
    void CtSelectByNames(CodeTreeHost h, string input)
    {
        var s = CtState(h.Prefix);
        var parts = input.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) throw new CodeTreeOps.Problem("Es ist kein Eintrag genannt.", "Namen eingeben, getrennt durch Komma, z. B. „main.py, src/hilfe.py“.");
        var found = new List<string>();
        foreach (var raw in parts)
        {
            var rel = raw.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar).Trim(Path.DirectorySeparatorChar);
            if (Path.IsPathRooted(rel)) throw new CodeTreeOps.Problem($"„{raw}“ ist ein ganzer Pfad.", "Namen im Projekt angeben, z. B. „src/hilfe.py“.");
            var full = CodeTreeOps.Inside(h.Root, Path.Combine(h.Root, rel), allowLinkItself: true);
            if (SamePath(full, h.Root)) throw new CodeTreeOps.Problem("Den Projektordner selbst kann man nicht markieren.", "die Dateien und Ordner darin nennen.");
            if (!File.Exists(full) && !Directory.Exists(full)) throw new CodeTreeOps.Problem($"„{raw}“ gibt es im Projekt nicht.", "den Namen so eingeben, wie er im Baum steht – mit Ordner davor, z. B. „src/hilfe.py“.");
            if (!found.Any(x => SamePath(x, full))) found.Add(full);
        }
        s.Multi.Clear(); s.Multi.AddRange(found); s.Sel = found[^1]; s.Anchor = found[0];
        foreach (var f in found)
            for (var d = Path.GetDirectoryName(f); d is not null && CodeTreeOps.UnderOrSame(h.Root, d) && !SamePath(d, h.Root); d = Path.GetDirectoryName(d)) h.Expand?.Invoke(d);
        s.Msg = found.Count == 1 ? $"„{Path.GetFileName(found[0])}“ markiert." : $"{found.Count} Einträge markiert.";
    }

    /// <summary>Korrektur 1 (M1): Zustimmungstext für Baum-Knöpfe mit der tatsächlichen Menge – „3 Einträge im Projekt löschen („a.txt“, …)“ statt „eine Datei“;
    /// bei „Für alle übernehmen“ nennt „Ersetzen“/„Beide behalten“ alle betroffenen gleichnamigen Einträge. null = der feste Text der Liste genügt.</summary>
    internal string? CodeTreeConsentText(string? name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        var m = System.Text.RegularExpressions.Regex.Match(name, @"^(?:menu-)?(\w+)-tree-(delete|move|copy-to|name-ok|conflict-replace|conflict-both|nuke-yes)$");
        if (!m.Success || !_ctState.TryGetValue(m.Groups[1].Value, out var s)) return null;
        switch (m.Groups[2].Value)
        {
            case "delete":
            {
                var sel = CodeTreeOps.TopLevel(s.Multi.Count > 0 ? s.Multi : s.Sel is { } x ? [x] : []);
                return sel.Count > 1 ? $"{sel.Count} Einträge im Projekt löschen ({CtNames(sel)})" : null;
            }
            case "nuke-yes": // Korrektur 2 (M1-Rest): genau die Liste der angezeigten Endgültig-Frage, deutlich „endgültig“
                return s.Ask == "endgueltig" && s.NukeSet is { Count: > 0 } ns
                    ? $"{(ns.Count == 1 ? CtNames(ns) : $"{ns.Count} Einträge")} im Projekt endgültig löschen{(ns.Count > 1 ? $" ({CtNames(ns)})" : "")} – ohne Papierkorb, das lässt sich nicht rückgängig machen"
                    : null;
            case "move" or "copy-to": return null; // öffnet nur die Rückfrage – die Wirkung bestätigt „…-tree-name-ok“
            case "name-ok":
                return s.Ask is "verschieben" or "kopieren" && s.AskMany is { Count: > 1 } am
                    ? $"{am.Count} Einträge im Projekt {(s.Ask == "kopieren" ? "kopieren" : "verschieben")} ({CtNames(am)}) nach „{(string.IsNullOrWhiteSpace(s.Draft) ? "oberste Ebene" : s.Draft.Trim())}“" : null;
            default:
            {
                if (s.Ask != "konflikt" || s.QueueDir is not { } dir) return null;
                var replace = m.Groups[2].Value == "conflict-replace";
                var hits = s.Queue.Where(q => File.Exists(Path.Combine(dir, Path.GetFileName(Path.TrimEndingDirectorySeparator(q)))) || Directory.Exists(Path.Combine(dir, Path.GetFileName(Path.TrimEndingDirectorySeparator(q))))).ToList();
                if (!s.ClashAll || hits.Count <= 1) return null;
                return replace ? $"mit „Für alle übernehmen“ {hits.Count} gleichnamige Einträge im Projekt ersetzen ({CtNames(hits)}) – die alten kommen in den Papierkorb"
                    : $"mit „Für alle übernehmen“ {hits.Count} Einträge im Projekt unter neuem Namen ablegen ({CtNames(hits)}, beide behalten)";
            }
        }
    }

    // ───────────── Fortschritt und Abbrechen ─────────────

    /// <summary>Läuft gerade etwas im Hintergrund? Dann keine zweite Baum-Aktion – mit Hinweis, was zu tun ist.</summary>
    bool CtBusyRefuse(CodeTreeHost h)
    {
        var s = CtState(h.Prefix);
        if (!s.Busy) return false;
        s.Msg = $"Gerade wird noch {(s.Job?.Copy == true ? "kopiert" : "verschoben")}. Was tun: warten, bis es fertig ist – oder „Abbrechen“ drücken."; s.Bad = true;
        h.Message?.Invoke(s.Msg); h.Rerender();
        return true;
    }

    /// <summary>Auf ein Ergebnis aus dem Hintergrund warten: bis zur Schwelle kurz direkt (kleine Aktionen ohne Fortschrittsfenster), danach mit
    /// sichtbarem Fortschritt und „Abbrechen“, ohne die Oberfläche anzuhalten.</summary>
    async Task<T> CtAwait<T>(CodeTreeHost h, CtJob job, Task<T> t)
    {
        if (!job.Shown)
        {
            var left = CodeTreeProgressDelay - job.Watch.Elapsed;
            job.Running = t;
            if (left > TimeSpan.Zero) try { t.Wait(left); } catch (AggregateException) { }
            if (!t.IsCompleted) CtShowProgress(h, job);
        }
        job.Running = t;
        return await t;
    }

    bool _ctDropSeen; // Korrektur 1 (H4): beim letzten Ziehen wurde in einem Trendo-Baum abgelegt (gleich welcher)

    /// <summary>Korrektur 1 (H1): laufende Aufträge eines Baums (oder aller) beim Projektwechsel bzw. Schließen abbrechen – Rückbau im Hintergrund abwarten
    /// (höchstens 15 s), schon Erledigtes als Rückgängig-Schritt im alten Projekt merken, eine Meldung, die das alte Projekt beim Namen nennt.</summary>
    internal void CtAbandonJobs(string? prefix, string why)
    {
        foreach (var (p, s) in _ctState.ToList())
        {
            if (prefix is not null && p != prefix || s.Job is not { } j) continue;
            j.Abandoned = true;
            try { j.Cts.Cancel(); } catch (ObjectDisposedException) { }
            try { j.Running?.Wait(TimeSpan.FromSeconds(15)); } catch (AggregateException) { }
            var done = s.QueueDone; s.QueueDone = []; var rest = s.Queue.Count; s.Queue.Clear();
            if (done.Count > 0 && j.Root.Length > 0) CtUndoOf(j.Root).RecordTransfer(done, j.Root);
            if (s.Ask == "konflikt") { s.Ask = null; s.AskPath = null; }
            CtJobEnd(p);
            var proj = Path.GetFileName(Path.TrimEndingDirectorySeparator(j.Root));
            s.Msg = $"Das {(j.Copy ? "Kopieren" : "Verschieben")} im Projekt „{proj}“ wurde abgebrochen, weil {why}. "
                + (j.Copy ? "Die halbe Kopie wurde entfernt. " : "") + (done.Count > 0 ? $"Schon erledigt: {done.Count} – im Projekt „{proj}“ mit Strg+Z zurücknehmen. " : "")
                + (rest > 0 ? $"{rest} {(rest == 1 ? "Eintrag blieb" : "Einträge blieben")} unverändert." : "");
            s.Bad = false;
            try { _core.Audit.Append(CurrentPrincipal.Name, "code.tree.abbruch", s.Msg); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
        }
    }

    /// <summary>Korrektur 1 (H3): Wird diese Datei gerade im Hintergrund verschoben oder kopiert? Dann nicht speichern (sonst entstünde sie am alten Platz neu
    /// bzw. die Kopie wäre halb alt, halb neu). Rückgabe: Satz mit „Was tun“ oder null.</summary>
    internal string? CtBusyWith(string path)
    {
        foreach (var s in _ctState.Values)
            if (s is { Busy: true, Job: { } j } && (j.Sources.Any(x => CodeTreeOps.UnderOrSame(x, path))
                || j.TargetDir is { } td && j.Sources.Any(x => CodeTreeOps.UnderOrSame(Path.Combine(td, Path.GetFileName(Path.TrimEndingDirectorySeparator(x))), path)))) // Korrektur 2 (H9): auch das Ziel (Ersetzen)
                return $"„{Path.GetFileName(path)}“ wird gerade {(j.Copy ? "kopiert" : "verschoben")} – Speichern geht erst danach. Was tun: warten, bis der Fortschritt fertig ist (oder „Abbrechen“), dann speichern.";
        return null;
    }

    void CtShowProgress(CodeTreeHost h, CtJob job)
    {
        var s = CtState(h.Prefix);
        job.Shown = true; s.Busy = true;
        h.Rerender();
        job.Timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(150), DispatcherPriority.Background, (_, _) => CtProgressTick(h.Prefix));
        job.Timer.Start();
        CtProgressTick(h.Prefix);
    }

    void CtProgressTick(string prefix)
    {
        var s = CtState(prefix);
        if (s.Job is not { } j || !s.Busy) return;
        if (!_ctProgress.TryGetValue(prefix, out var ui)) return;
        ui.Text.Text = CtProgressLine(j);
        ui.Current.Text = j.Progress.Current is { } c ? "Gerade: " + Path.GetFileName(c) : "";
        ui.Bar.Value = Math.Round(j.Progress.Fraction * 100, 1);
    }

    /// <summary>Auftrag beendet (fertig, abgebrochen, Fehler): Fortschritt ausblenden, Zeitgeber anhalten.</summary>
    void CtJobEnd(string prefix)
    {
        var s = CtState(prefix);
        if (s.Job is { } j)
        {
            j.Timer?.Stop();
            // Korrektur 2 (H1): erst freigeben, wenn der Hintergrund-Teil fertig ist – er fragt das Abbrechen noch ab
            if (j.Running is { IsCompleted: false } run) run.ContinueWith(_ => j.Cts.Dispose(), TaskScheduler.Default); else j.Cts.Dispose();
        }
        s.Job = null; s.Busy = false; s.ClashForAll = null; s.ClashAll = false;
    }

    /// <summary>„Abbrechen“ beim Fortschritt: Kopieren hört nach dem aktuellen Stück auf (die halbe Kopie wird entfernt), Verschieben nach dem aktuellen Eintrag.</summary>
    void CtCancelJob(CodeTreeHost h)
    {
        var s = CtState(h.Prefix);
        if (s.Job is not { } j || j.CancelAsked) return;
        j.CancelAsked = true;
        try { j.Cts.Cancel(); } catch (ObjectDisposedException) { }
        CtProgressTick(h.Prefix);
    }

    /// <summary>Fortschritt über dem Baum: Zeile (Einträge, Bytes), aktuelle Datei, Balken (Dunkel-Gold) und „Abbrechen“.</summary>
    void CodeTreeProgressPanel(CodeTreeHost h, StackPanel sp)
    {
        var s = CtState(h.Prefix); var p = h.Prefix;
        if (!s.Busy || s.Job is not { } j) { _ctProgress.Remove(p); return; }
        var text = new TextBlock { Name = p + "-tree-progress-text", Text = CtProgressLine(j), Foreground = CtGoldBrush, FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
        var cur = new TextBlock { Name = p + "-tree-progress-file", Text = j.Progress.Current is { } c ? "Gerade: " + Path.GetFileName(c) : "", Foreground = Muted, FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis };
        var bar = new ProgressBar { Name = p + "-tree-progress-bar", Minimum = 0, Maximum = 100, Value = Math.Round(j.Progress.Fraction * 100, 1), Height = 6, MinHeight = 6, Foreground = CtGoldBrush, Background = Brush.Parse("#2A2410") };
        var cancel = new Button { Name = p + "-tree-progress-cancel", Content = j.CancelAsked ? "Wird abgebrochen …" : "Abbrechen", FontSize = 12, Padding = new Thickness(10, 3), IsEnabled = !j.CancelAsked };
        ToolTip.SetTip(cancel, j.Copy ? "Hört auf zu kopieren. Was halb kopiert ist, wird entfernt; schon fertig Kopiertes bleibt (Strg+Z nimmt es zurück)."
            : "Hört nach dem aktuellen Eintrag auf. Schon Verschobenes bleibt verschoben (Strg+Z nimmt es zurück), der Rest bleibt am alten Platz.");
        cancel.Click += (_, _) => CtCancelJob(h);
        _ctProgress[p] = (text, cur, bar);
        sp.Children.Add(new Border
        {
            Name = p + "-tree-progress", BorderBrush = CtGoldBrush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 6), Background = Brush.Parse("#1A1608"),
            Child = new StackPanel { Spacing = 4, Children = { text, cur, bar, new StackPanel { Orientation = Orientation.Horizontal, Children = { cancel } } } },
        });
    }

    // ───────────── Ziehen nach außen ─────────────

    /// <summary>„Preferred DropEffect“ (Windows): Kopieren als Vorgabe – der Explorer kopiert dann beim Ablegen, statt zu verschieben.</summary>
    internal static readonly DataFormat<byte[]> CtPreferredEffect = DataFormat.CreateBytesPlatformFormat("Preferred DropEffect");

    /// <summary>Für Tests: Inhalt des zuletzt begonnenen Ziehens (Text für den Baum, Dateien für andere Programme, Vorgabe „Kopieren“).</summary>
    public IDataTransfer? CodeTreeDragData { get; private set; }

    /// <summary>Datei bzw. Ordner als Speicher-Element für andere Programme (Explorer, Desktop). Erst über das System, sonst über Avalonias eigene Datei-Klassen.</summary>
    IStorageItem? CtStorageItem(string path)
    {
        try
        {
            if (StorageProvider is not null && StorageItemFromPath(path) is { } item) return item; // Helfer in MainWindow.KidPicker.cs (Wächter T-0764 M)
        }
        catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException) { }
        try
        {
            var dir = Directory.Exists(path);
            var t = typeof(IStorageFile).Assembly.GetType(dir ? "Avalonia.Platform.Storage.FileIO.BclStorageFolder" : "Avalonia.Platform.Storage.FileIO.BclStorageFile");
            if (t is null) return null;
            object arg = dir ? new DirectoryInfo(path) : new FileInfo(path);
            return Activator.CreateInstance(t, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance, null, [arg], null) as IStorageItem;
        }
        catch (Exception e) when (e is MissingMethodException or System.Reflection.TargetInvocationException or TypeLoadException or ArgumentException) { return null; }
    }

    /// <summary>Nach dem Ziehen: Wurde nicht im Baum abgelegt, sondern in einem anderen Programm, sagt der Baum ehrlich, was dort passiert ist.
    /// Trendo selbst löscht dabei nie die Quelle; hat das andere Programm trotzdem verschoben (z. B. Explorer mit Umschalt-Taste), steht das in der Meldung.</summary>
    void CtDragOutResult(CodeTreeHost h, IReadOnlyList<string> paths, DragDropEffects result)
    {
        var s = CtState(h.Prefix);
        if (_ctDropSeen || result == DragDropEffects.None) return; // Korrektur 1 (H4): in einem Trendo-Baum abgelegt – kein „anderes Programm“
        var what = paths.Count == 1 ? $"„{Path.GetFileName(paths[0])}“" : $"{paths.Count} Einträge";
        var gone = paths.Count(p => !File.Exists(p) && !Directory.Exists(p));
        if (result.HasFlag(DragDropEffects.Move) && gone > 0)
        { s.Msg = $"Das andere Programm hat {what} verschoben, nicht kopiert – Trendo hat nichts gelöscht. Was tun: dort Strg+Z drücken, wenn das nicht gewollt war."; s.Bad = true; }
        else { s.Msg = $"{what} in ein anderes Programm kopiert – das Original bleibt im Projekt."; s.Bad = false; }
        h.Message?.Invoke(s.Msg); h.Rerender();
    }

    /// <summary>Inhalt beim Ziehen aus dem Baum: Kennung für den Baum selbst (verschieben/kopieren im Projekt), dazu die Dateien für andere Programme
    /// (dort = kopieren; Trendo löscht dabei nie die Quelle) und die Vorgabe „Kopieren“ für den Windows-Explorer.</summary>
    DataTransfer CtDragData(IReadOnlyList<string> paths)
    {
        var dt = new DataTransfer();
        dt.Add(DataTransferItem.CreateText(CodeTreeDragText([.. paths])));
        foreach (var p in paths) if (CtStorageItem(p) is { } it) dt.Add(DataTransferItem.CreateFile(it));
        dt.Add(DataTransferItem.Create(CtPreferredEffect, new byte[] { 1, 0, 0, 0 })); // DROPEFFECT_COPY
        return dt;
    }
}
