using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>T-0809: Dateibaum im Code-Editor und in „Code mit KI“ – Ziehen und Ablegen (auf einen Ordner ziehen = verschieben, mit Strg = kopieren;
/// Dateien aus dem Explorer ablegen = kopieren), Namenskollision mit „Ersetzen / Beide behalten / Abbrechen“, Rückgängig und Wiederholen für alle
/// Baum-Aktionen (Strg+Z / Strg+Y, Kontextmenü „Rückgängig: …“). Profi-Vorbild: Dateibaum in VS Code / JetBrains (eigene Umsetzung).
/// Die Plattenarbeit macht der Kern (<see cref="CodeTreeOps.Transfer"/>, <see cref="CodeTreeUndo"/>), hier nur Bedienung und Anzeige.</summary>
public partial class MainWindow
{
    /// <summary>Kennung beim Ziehen innerhalb eines Dateibaums (Text: Präfix + Pfade, je Zeile einer).</summary>
    internal const string CtDragPrefix = "trendo-codebaum:";

    readonly Dictionary<string, CodeTreeUndo> _ctUndo = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string, TextBlock> _ctHint = [];
    readonly Dictionary<string, (Control C, IBrush? Border, Thickness Thick, IBrush? Back)> _ctMark = [];

    /// <summary>Verlauf je Projekt (Code-Editor und „Code mit KI“ teilen ihn, wenn sie dasselbe Projekt offen haben); nur für die laufende Sitzung.</summary>
    CodeTreeUndo CtUndoOf(string root) =>
        _ctUndo.TryGetValue(Path.TrimEndingDirectorySeparator(Path.GetFullPath(root)), out var u) ? u
        : _ctUndo[Path.TrimEndingDirectorySeparator(Path.GetFullPath(root))] = new CodeTreeUndo(CtFiles, OperatingSystem.IsWindows() ? FileBrowser.SystemRecycle : null) { WriteGuard = p => UserFile(p) }; // H4: Kinderprofil auch beim Wiederholen

    /// <summary>Gegenprüfung S2: Eine offene Kollisionsfrage (halb erledigtes Ablegen) wird vor jeder anderen Baum-Aktion wie „Abbrechen“ abgeschlossen –
    /// das schon Erledigte kommt als eigener Schritt in den Verlauf, bevor Rückgängig, eine neue Aktion oder ein neues Ablegen läuft.</summary>
    void CtQueueClose(CodeTreeHost h)
    {
        var s = CtState(h.Prefix);
        if (s.Ask != "konflikt" && s.Queue.Count == 0 && s.QueueDone.Count == 0) return;
        var rest = s.Queue.Count; s.Queue.Clear();
        if (s.Ask == "konflikt") { s.Ask = null; s.AskPath = null; }
        var sel = s.Sel; // Korrekturrunde 2 (M1): danach folgt eine Aktion auf die Auswahl der Person – das Abschließen ändert sie nicht
        CtQueueFinish(h, rest > 0 ? [$"Die offene Frage wurde abgebrochen – {rest} Element(e) wurden nicht abgelegt."] : []);
        CtJobEnd(h.Prefix); // T-0810
        s.Sel = sel;
    }

    /// <summary>Kinderprofil-Prüfung für Baum-Aktionen – nur, wenn sie greifen kann (Profil ohne „Programme verwalten“); für Erwachsene null, dann wird
    /// beim Verschieben nichts aufgezählt (Korrekturrunde 2 H1).</summary>
    Action<string>? CtWriteGuard => Rbac.Has(CurrentPrincipal, Permission.ManageSoftware) ? null : p => UserFile(p);

    /// <summary>Für Tests und Claude: nächster Rückgängig- bzw. Wiederholen-Schritt eines Projekts (null = keiner).</summary>
    public string? CodeTreeUndoLabel(string root, bool redo = false) => redo ? CtUndoOf(root).RedoLabel : CtUndoOf(root).UndoLabel;

    /// <summary>Für Tests: Inhalt, den der Baum beim Ziehen mitgibt (wie beim echten Ziehen mit der Maus).</summary>
    public static string CodeTreeDragText(params string[] paths) => CtDragPrefix + string.Join('\n', paths);

    /// <summary>Für Tests: was gerade beim Ziehen markiert ist (Zielordner) und ob es erlaubt ist; null = nichts markiert.</summary>
    public (string Name, bool Ok)? CodeTreeDropMark(string prefix) => _ctMark.TryGetValue(prefix, out var m) ? (m.C.Name ?? "", !ReferenceEquals(CtMarkBrush(m.C), CtBadBrush)) : null;
    /// <summary>Für Tests: Hinweis beim Ziehen (leer = keiner).</summary>
    public string CodeTreeDropHintText(string prefix) => _ctHint.TryGetValue(prefix, out var t) && t.IsVisible ? t.Text ?? "" : "";

    /// <summary>Strg+Z = Rückgängig, Strg+Y bzw. Strg+Umschalt+Z = Wiederholen; Mac ⌘Z / ⇧⌘Z. null = keine dieser Tasten.</summary>
    bool? CtUndoKey(Key key, KeyModifiers m)
    {
        var cmd = m & ~KeyModifiers.Shift;
        if (cmd is not (KeyModifiers.Control or KeyModifiers.Meta) || cmd == KeyModifiers.Meta && _style != "mac") return null;
        if (key == Key.Z) return m.HasFlag(KeyModifiers.Shift);
        if (key == Key.Y && !m.HasFlag(KeyModifiers.Shift)) return true;
        return null;
    }

    /// <summary>Rückgängig bzw. Wiederholen im Dateibaum. Ungespeicherte Änderungen in betroffenen Dateien halten an; müsste endgültig gelöscht werden
    /// (kein Papierkorb), fragt Trendo erst („Ja, endgültig löschen“).</summary>
    void CtUndoRedo(CodeTreeHost h, bool redo, bool permanentOk = false)
    {
        var s = CtState(h.Prefix); var u = CtUndoOf(h.Root);
        if (CtBusyRefuse(h)) return; // T-0810: erst den laufenden Auftrag abwarten oder abbrechen
        CtQueueClose(h); // S2: erst das halb erledigte Ablegen als Schritt festhalten
        CtRun(h, () =>
        {
            s.Ask = null; s.AskPath = null; s.Bad = false; s.Msg = "";
            foreach (var p in u.Affected(redo))
                if (h.Unsaved(p) is { } why) throw new CodeTreeOps.Problem(why, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann " + (redo ? "wiederholen." : "rückgängig machen."));
            var r = redo ? u.Redo(permanentOk) : u.Undo(permanentOk);
            if (r.NeedsPermanent)
            {
                s.Ask = "undo-endgueltig"; s.PermanentRedo = redo; s.Bad = true;
                s.Msg = r.Message + " Was tun: „Ja, endgültig löschen“ – oder abbrechen; dann bleibt alles, wie es ist.";
                return;
            }
            foreach (var (o, n) in r.Moves) h.Moved(o, n);
            s.Msg = r.Done || r.Message.Contains("Was tun", StringComparison.Ordinal) ? r.Message : r.Message + " Was tun: im Dateibaum nachsehen und bei Bedarf von Hand ordnen.";
            s.Bad = !r.Done;
            if (r.Done) _core.Audit.Append(CurrentPrincipal.Name, redo ? "code.tree.redo" : "code.tree.undo", r.Message);
            if (s.Sel is { } sel && !File.Exists(sel) && !Directory.Exists(sel)) s.Sel = null;
        });
    }

    // ───────────── Verschieben, Kopieren, Ablegen ─────────────

    /// <summary>Elemente in den Projektordner <paramref name="dir"/> verschieben bzw. kopieren (Ziehen, Ablegen von außen, „Verschieben nach …“).
    /// Alles zusammen ist ein Rückgängig-Schritt; bei einer Namenskollision hält die Warteschlange an und fragt.
    /// T-0810: Eltern + Kind nur einmal (nur der Ordner); erst werden alle Einträge geprüft – geht einer nicht, ändert sich nichts. Kopieren und Verschieben
    /// laufen im Hintergrund; dauert es länger als die Schwelle, erscheint der Fortschritt mit „Abbrechen“.</summary>
    void CtTransfer(CodeTreeHost h, IReadOnlyList<string> sources, string dir, bool copy)
    {
        var s = CtState(h.Prefix);
        if (CtBusyRefuse(h)) return;
        CtQueueClose(h); // S2: eine noch offene Warteschlange vorher abschließen
        var items = CodeTreeOps.TopLevel(sources);
        var ok = false;
        CtRun(h, () => { s.Ask = null; s.AskPath = null; s.Bad = false; s.Msg = ""; CodeTreeOps.TransferPrecheck(h.Root, items, dir, copy); ok = true; }, rerender: false);
        if (!ok) { h.Rerender(); return; }
        s.Queue = [.. items]; s.QueueDir = dir; s.QueueCopy = copy; s.QueueDone = [];
        s.Job = new CtJob(copy || items.Any(x => !CodeTreeOps.UnderOrSame(h.Root, x)), CodeTreeCopyPace) { Total = items.Count, Root = h.Root, Sources = [.. items], TargetDir = dir };
        CtQueueRun(h, CodeTreeOps.Clash.Ask);
    }

    void CtQueueRun(CodeTreeHost h, CodeTreeOps.Clash clash) => _ = CtQueueGuard(h, clash);

    /// <summary>Korrektur 1 (H2): der Auftrag läuft ohne Aufrufer, der auf ihn wartet – eine Ausnahme, die die Fehlerbehandlung selbst noch wirft
    /// (z. B. beim Neuzeichnen), wird hier abgefangen, als Meldung gezeigt und protokolliert statt still verloren.</summary>
    async Task CtQueueGuard(CodeTreeHost h, CodeTreeOps.Clash clash)
    {
        var s = CtState(h.Prefix); var job = s.Job;
        try { await CtQueueRunAsync(h, clash); }
        catch (Exception e)
        {
            try { _core.Audit.Append(CurrentPrincipal.Name, "code.tree.fehler", e.GetType().Name + ": " + e.Message); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { }
            CodeTreeLastError = e;
            if (job is { Abandoned: true }) return;
            if (ReferenceEquals(s.Job, job)) CtJobEnd(h.Prefix);
            s.Msg = $"Beim Abschließen ist etwas schiefgegangen ({e.Message}). Was tun: im Dateibaum nachsehen, was schon erledigt ist – Strg+Z nimmt Erledigtes zurück."; s.Bad = true;
            try { h.Message?.Invoke(s.Msg); h.Rerender(); } catch (Exception x) when (x is InvalidOperationException or NullReferenceException or ArgumentException) { }
        }
    }

    /// <summary>Für Tests: letzte Ausnahme, die ein Auftrag im Hintergrund nach seiner Fehlerbehandlung noch geworfen hat (Korrektur 1, H2).</summary>
    public Exception? CodeTreeLastError { get; private set; }

    /// <summary>Für Tests: Fehler beim Abschließen eines Auftrags erzwingen (prüft, dass er als Meldung ankommt statt still verloren zu gehen).</summary>
    public Action? CodeTreeFinishProbe { get; set; }

    /// <summary>Warteschlange abarbeiten – jeder Eintrag im Hintergrund (<see cref="CodeTreeOps.Transfer"/> mit Fortschritt und Abbrechen), Auswertung hier im
    /// Bedienfaden. Kleine Aktionen sind vor der Schwelle fertig und laufen wie bisher ohne Fortschrittsfenster durch.
    /// Abbrechen: Kopieren entfernt die halbe Kopie des aktuellen Eintrags (eigener Zwischenname), Verschieben hört nach dem aktuellen Eintrag auf; schon
    /// Erledigtes bleibt und ist EIN Rückgängig-Schritt – die Meldung sagt, wie viel schon erledigt ist. Begründung: Verschieben im Projekt ist je Eintrag ein
    /// Umbenennen (nie halb); ein automatisches Zurückschieben könnte selbst scheitern und wäre schwerer zu verstehen als „2 von 5 verschoben – Strg+Z nimmt sie zurück“.</summary>
    async Task CtQueueRunAsync(CodeTreeHost h, CodeTreeOps.Clash clash)
    {
        var s = CtState(h.Prefix); var notes = new List<string>();
        var job = s.Job ??= new CtJob(s.QueueCopy, CodeTreeCopyPace) { Total = s.Queue.Count };
        job.Watch.Restart(); job.Shown = false; // nach einer Rückfrage wieder mit Schwelle
        s.Ask = null; s.AskPath = null; s.Bad = false; s.Msg = ""; s.Work = null;
        var total = job.Total; var failed = (string?)null;
        try
        {
            if (!job.Measured) // Umfang für die Anzeige (Einträge, Bytes) – im Hintergrund, abbrechbar
            {
                job.Measured = true;
                var list = s.Queue.ToList(); var copy = job.Copy; var ct = job.Cts.Token;
                var (n, b) = await CtAwait(h, job, Task.Run(() => CodeTreeOps.Measure(list, copy, ct)));
                if (job.Abandoned) return; // Korrektur 1 (H1): Projekt gewechselt bzw. Trendo geschlossen – nichts mehr am Baum ändern
                job.Progress.SetTotals(n, b);
            }
            while (s.Queue.Count > 0 && s.QueueDir is { } dir)
            {
                var src = s.Queue[0]; s.Work = src; failed = src;
                var inside = CodeTreeOps.UnderOrSame(h.Root, src);
                if (!s.QueueCopy && inside && h.Unsaved(src) is { } why) throw new CodeTreeOps.Problem(why, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann verschieben.");
                var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(src));
                if (clash == CodeTreeOps.Clash.Replace && h.Unsaved(Path.Combine(dir, name)) is { } why2) throw new CodeTreeOps.Problem(why2, "erst speichern (Strg+S) oder die Änderungen verwerfen, dann ersetzen.");
                CodeTreeOps.Outcome r;
                try
                {
                    var root = h.Root; var copy = s.QueueCopy; var cl = clash; var files = CtFiles; var guard = CtWriteGuard; var ct = job.Cts.Token; var pr = job.Progress;
                    Action<string>? recycle = OperatingSystem.IsWindows() ? FileBrowser.SystemRecycle : null;
                    r = await CtAwait(h, job, Task.Run(() => CodeTreeOps.Transfer(root, src, dir, copy, cl, files, recycle, guard, progress: pr, ct: ct)));
                }
                catch (Exception) when (job.Abandoned) { return; } // Korrektur 1 (H1): Rückbau ist im Kern geschehen; Meldung macht CtAbandonJobs

                catch (CodeTreeOps.TransferFailed tf)
                {
                    // S1: das Ersetzte liegt noch im Papierkorb – als Rückgängig-Schritt festhalten, damit Strg+Z es zurückholt
                    s.Queue.Clear(); CtQueueFinish(h, notes);
                    if (tf.TrashLocation is not null) CtUndoOf(h.Root).RecordDelete(tf.Replaced, tf.TrashLocation);
                    h.Moved(tf.Replaced, null);
                    throw new CodeTreeOps.Problem(tf.Sentence, tf.WhatToDo);
                }
                if (job.Abandoned) // Korrektur 1 (H1): fertig geworden, während das Projekt gewechselt wurde – als eigener Schritt im alten Projekt merken
                {
                    if (r.Done is { } late) CtUndoOf(job.Root).RecordTransfer([late], job.Root);
                    return;
                }
                if (r.Clash is { } c)
                {
                    s.Ask = "konflikt"; s.AskPath = c;
                    s.Msg = $"„{name}“ gibt es in „{CtDirLabel(h, dir)}“ schon. Was soll passieren?";
                    s.Busy = false; job.Timer?.Stop(); // warten auf die Antwort der Person – kein Fortschritt
                    if (s.Msg.Length > 0) h.Message?.Invoke(s.Msg);
                    h.Rerender();
                    return;
                }
                s.Queue.RemoveAt(0); clash = s.ClashForAll ?? CodeTreeOps.Clash.Ask; failed = null; // T-0810: „Für alle übernehmen“
                if (r.Note is { } n) notes.Add(n);
                if (r.Done is { SkippedLinks: > 0 } sk) notes.Add($"In „{Path.GetFileName(sk.To)}“ {(sk.SkippedLinks == 1 ? "wurde eine Verknüpfung" : $"wurden {sk.SkippedLinks} Verknüpfungen")} nicht mitkopiert (Trendo folgt keinen Verknüpfungen).");
                if (r.Done is { } m)
                {
                    s.QueueDone.Add(m);
                    if (m.Replaced is { } rp) h.Moved(rp, null);
                    if (!m.Copy) h.Moved(m.From, m.To);
                    _core.Audit.Append(CurrentPrincipal.Name, m.Copy ? "code.tree.copy" : "code.tree.move", (inside ? Path.GetRelativePath(h.Root, m.From) : "(von außen) " + Path.GetFileName(m.From)) + " → " + Path.GetRelativePath(h.Root, m.To) + (m.Replaced is not null ? " (ersetzt, Altes im Papierkorb)" : ""));
                }
            }
            CtQueueFinish(h, notes);
            if (s.Multi.Count > 0) s.Multi.Clear(); // nach dem Ablegen ist das Abgelegte gewählt (wie bisher)
        }
        catch (OperationCanceledException)
        {
            if (job.Abandoned) return;
            var rest = s.Queue.Count; s.Queue.Clear();
            var done = s.QueueDone.Count; var copied = job.Copy;
            CtQueueFinish(h, notes);
            s.Msg = done == 0
                ? $"Abgebrochen – es wurde nichts {(copied ? "kopiert" : "verschoben")}{(copied ? "; die halbe Kopie wurde entfernt" : "")}."
                : $"Abgebrochen. Schon erledigt: {done} von {total} {(copied ? "kopiert" : "verschoben")} – Strg+Z nimmt {(done == 1 ? "es" : "sie")} zurück. {(copied ? "Die halbe Kopie wurde entfernt; " : "")}{rest} {(rest == 1 ? "Eintrag blieb" : "Einträge blieben")} unverändert.";
            s.Bad = false;
        }
        catch (Exception e) when (!job.Abandoned)
        {
            s.Queue.Clear();
            var done = s.QueueDone.Count;
            CtQueueFinish(h, notes); // Erledigtes bleibt ein Rückgängig-Schritt
            var doneMsg = s.Msg; s.Msg = "";
            if (!CtExplain(s, e)) { s.Msg = $"Das ging nicht ({e.Message}). Was tun: im Dateibaum nachsehen und es noch einmal versuchen."; s.Bad = true; } // nie still – der Auftrag läuft im Hintergrund
            if (done > 0) s.Msg = $"{(failed is not null ? $"Bei „{Path.GetFileName(Path.TrimEndingDirectorySeparator(failed))}“ ging es nicht weiter: " : "")}{s.Msg} Schon erledigt: {doneMsg}";
        }
        if (ReferenceEquals(s.Job, job)) CtJobEnd(h.Prefix);
        CodeTreeFinishProbe?.Invoke(); // nur Tests: Fehler nach der Fehlerbehandlung (H2)
        if (_ctRescueNote.Remove(h.Prefix, out var rescued)) s.Msg = (s.Msg + " " + rescued).Trim(); // Korrektur 3: Rettung nicht überdecken
        if (s.Msg.Length > 0) h.Message?.Invoke(s.Msg);
        h.Rerender();
    }

    string CtDirLabel(CodeTreeHost h, string dir) => Path.GetRelativePath(h.Root, dir) is "." ? Path.GetFileName(Path.TrimEndingDirectorySeparator(h.Root)) : Path.GetRelativePath(h.Root, dir).Replace('\\', '/');

    void CtQueueFinish(CodeTreeHost h, List<string> notes)
    {
        var s = CtState(h.Prefix);
        var done = s.QueueDone; s.QueueDone = [];
        if (done.Count > 0)
        {
            CtUndoOf(h.Root).RecordTransfer(done, h.Root);
            s.Sel = done[^1].To;
            // Zielordner (und alle darüber) aufklappen, damit das Ergebnis im Baum zu sehen ist – wie in VS Code
            for (var d = Path.GetDirectoryName(done[^1].To); d is not null && CodeTreeOps.UnderOrSame(h.Root, d) && !SamePath(d, h.Root); d = Path.GetDirectoryName(d)) h.Expand?.Invoke(d);
            var where = CtDirLabel(h, Path.GetDirectoryName(done[^1].To)!);
            var what = done.Count == 1 ? $"„{Path.GetFileName(done[0].To)}“" : $"{done.Count} Elemente";
            s.Msg = CodeTreeDoneMessage(done, where);
        }
        if (notes.Count > 0) s.Msg = (s.Msg + " " + string.Join(" ", notes)).Trim();
    }

    /// <summary>Meldung nach dem Ablegen. Gegenprüfung H4: „liegt im Papierkorb“ nur, wenn das Ersetzte dort wirklich liegt.</summary>
    public static string CodeTreeDoneMessage(IReadOnlyList<CodeTreeOps.Moved> done, string where)
    {
        var what = done.Count == 1 ? $"„{Path.GetFileName(done[0].To)}“" : $"{done.Count} Elemente";
        var rep = done.Where(d => d.Replaced is not null).ToList();
        var inBin = rep.Count(d => d.ReplacedTrash is { } t && (File.Exists(t) || Directory.Exists(t)));
        var note = rep.Count == 0 ? "" : inBin == rep.Count ? " Das Ersetzte liegt im Papierkorb."
            : " Achtung: Das Ersetzte war nicht im Papierkorb zu finden – zurückholen geht dafür nicht.";
        return $"{what} {(done[0].Copy ? "kopiert" : "verschoben")} nach „{where}“.{note} Rückgängig: Strg+Z.";
    }

    /// <summary>Weitere Rückfragen über dem Baum: Namenskollision (Ersetzen / Beide behalten / Abbrechen) und Rückgängig ohne Papierkorb.</summary>
    void CodeTreeAskMore(CodeTreeHost h, StackPanel sp)
    {
        var s = CtState(h.Prefix); var p = h.Prefix;
        Button B(string name, string text, Action a, string? tip = null)
        {
            var b = new Button { Name = name, Content = text, FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 6, 0) };
            if (tip is not null) ToolTip.SetTip(b, tip);
            b.Click += (_, _) => a();
            return b;
        }
        if (s.Ask == "konflikt" && s.AskPath is { } c && s.QueueDir is { } dir)
        {
            var both = CodeTreeOps.Suggest(dir, Path.GetFileName(c));
            var row = new WrapPanel { Orientation = Orientation.Horizontal, Children = {
                B(p + "-tree-conflict-replace", "Ersetzen", () => { s.ClashForAll = s.ClashAll ? CodeTreeOps.Clash.Replace : null; CtQueueRun(h, CodeTreeOps.Clash.Replace); }, "Das Vorhandene kommt in den Papierkorb, das Neue nimmt seinen Platz ein. Rückgängig holt es zurück."),
                B(p + "-tree-conflict-both", "Beide behalten", () => { s.ClashForAll = s.ClashAll ? CodeTreeOps.Clash.KeepBoth : null; CtQueueRun(h, CodeTreeOps.Clash.KeepBoth); }, $"Das Neue heißt „{both}“."),
                B(p + "-tree-conflict-cancel", "Abbrechen", () =>
                {
                    var n = s.Queue.Count; s.Queue.Clear(); s.Ask = null; s.AskPath = null;
                    var notes = new List<string> { n > 1 ? $"Abgebrochen – „{Path.GetFileName(c)}“ und {n - 1} weitere wurden nicht abgelegt." : $"Abgebrochen – „{Path.GetFileName(c)}“ wurde nicht abgelegt." };
                    s.Msg = ""; CtQueueFinish(h, notes); CtJobEnd(h.Prefix); s.Bad = false; h.Rerender();
                }) } };
            // T-0815: ein einzelner gleichnamiger Eintrag – die Karte nennt ihn, den Ordner und den neuen Namen (bei „Für alle“ nennt CodeTreeConsentText die Menge)
            string? Einzeln(string was) => s.ClashAll && s.Queue.Count > 1 ? null : $"„{Path.GetFileName(Path.TrimEndingDirectorySeparator(c))}“ im Ordner „{Path.GetRelativePath(h.Root, dir) switch { "." => "oberste Ebene", var r => r }}“ – {was}";
            foreach (var x in row.Children.OfType<Button>())
                if (x.Name == p + "-tree-conflict-both") PlatteZiel(x, () => Einzeln($"das Neue heißt „{both}“, das Vorhandene bleibt"));
                else if (x.Name == p + "-tree-conflict-replace") PlatteZiel(x, () => Einzeln("das Vorhandene kommt in den Papierkorb"));
            sp.Children.Add(row);
            if (s.Queue.Count > 1)
            {
                sp.Children.Add(new TextBlock { Text = $"Danach noch {s.Queue.Count - 1} weitere.", Foreground = Muted, FontSize = 11 });
                // T-0810: dieselbe Antwort für alle weiteren gleichnamigen Einträge dieses Ablegens
                var all = new CheckBox { Name = p + "-tree-conflict-all", Content = "Für alle übernehmen", IsChecked = s.ClashAll, FontSize = 12 };
                ToolTip.SetTip(all, "Gilt für alle weiteren Einträge, die es am Ziel schon gibt – „Ersetzen“ legt jedes Alte in den Papierkorb, „Beide behalten“ gibt jedem Neuen einen eigenen Namen.");
                all.IsCheckedChanged += (_, _) => s.ClashAll = all.IsChecked == true;
                sp.Children.Add(all);
            }
        }
        else if (s.Ask == "undo-endgueltig")
        {
            var yes = B(p + "-tree-undo-nuke-yes", "Ja, endgültig löschen", () => CtUndoRedo(h, s.PermanentRedo, permanentOk: true));
            PlatteZiel(yes, () => CtUndoNukeZiel(h, s.PermanentRedo)); // T-0815: welche Einträge endgültig weg wären
            yes.Background = Brush.Parse("#7F1D1D"); yes.Foreground = Brushes.White;
            var no = B(p + "-tree-undo-nuke-no", "Abbrechen", () => { s.Ask = null; s.AskPath = null; s.Msg = "Abgebrochen – es wurde nichts geändert."; s.Bad = false; h.Rerender(); });
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { yes, no } });
        }
    }

    /// <summary>T-0815: „Ja, endgültig löschen“ beim Rückgängig/Wiederholen – die Einträge, die betroffen sind (relativ zum Projekt).</summary>
    string? CtUndoNukeZiel(CodeTreeHost h, bool redo)
    {
        var l = CtUndoOf(h.Root).Affected(redo).Select(x => $"„{Path.GetRelativePath(h.Root, x)}“").Distinct().ToList();
        return l.Count == 0 ? null : $"{string.Join(", ", l.Take(5))}{(l.Count > 5 ? $" und {l.Count - 5} weitere" : "")} im Projekt „{Path.GetFileName(Path.TrimEndingDirectorySeparator(h.Root))}“ – ohne Papierkorb";
    }

    /// <summary>Hinweis beim Ziehen (z. B. „kann nicht in sich selbst abgelegt werden“) – erscheint ohne Neuzeichnen.</summary>
    Control CodeTreeDropHint(CodeTreeHost h)
    {
        var t = new TextBlock { Name = h.Prefix + "-tree-drop-hint", IsVisible = false, Foreground = SchriftFarbe("#FCA5A5"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
        _ctHint[h.Prefix] = t;
        return t;
    }

    static readonly IBrush CtGoldBrush = Brush.Parse("#F5B83D"), CtBadBrush = Brush.Parse("#FCA5A5"), CtDropBack = Brush.Parse("#2A2410");

    static IBrush? CtMarkBrush(Control c) => c switch { TemplatedControl t => t.BorderBrush, Border b => b.BorderBrush, _ => null };

    /// <summary>Ablage-Markierung am Zielordner: Dunkel-Gold (erlaubt) bzw. Rot (verboten); die vorige Markierung wird zurückgesetzt.</summary>
    void CtMarkSet(string prefix, Control? c, bool ok)
    {
        if (_ctMark.Remove(prefix, out var old))
        {
            switch (old.C) { case TemplatedControl t: t.BorderBrush = old.Border; t.BorderThickness = old.Thick; t.Background = old.Back; break; case Border b: b.BorderBrush = old.Border; b.BorderThickness = old.Thick; b.Background = old.Back; break; }
        }
        if (c is null) return;
        var brush = ok ? CtGoldBrush : CtBadBrush;
        switch (c)
        {
            case TemplatedControl t: _ctMark[prefix] = (c, t.BorderBrush, t.BorderThickness, t.Background); t.BorderBrush = brush; t.BorderThickness = new Thickness(1.5); if (ok) t.Background = CtDropBack; break;
            case Border b: _ctMark[prefix] = (c, b.BorderBrush, b.BorderThickness, b.Background); b.BorderBrush = brush; b.BorderThickness = new Thickness(1.5); break;
        }
    }

    void CtHintSet(string prefix, string? text)
    {
        if (!_ctHint.TryGetValue(prefix, out var t)) return;
        t.Text = text ?? ""; t.IsVisible = !string.IsNullOrEmpty(text);
    }

    /// <summary>Ziehen und Ablegen am Baum: Knoten ziehen (nach ein paar Bildpunkten Bewegung), Ablegen auf einem Ordner (auf einer Datei = in ihren Ordner,
    /// auf der leeren Fläche = ins Projekt). Ohne Taste verschieben, mit Strg (Mac auch ⌥) kopieren; Dateien von außen (Explorer, Programm „Dateien“) immer kopieren.</summary>
    void CodeTreeDragDrop(CodeTreeHost h, Control container)
    {
        var s = CtState(h.Prefix);
        CtNode? NodeOf(object? src) => (src as Control)?.GetSelfAndLogicalAncestors().OfType<Control>().Select(c => c.Tag).OfType<CtNode>().FirstOrDefault()
            ?? (src as Visual)?.GetSelfAndVisualAncestors().OfType<Control>().Select(c => c.Tag).OfType<CtNode>().FirstOrDefault();
        string TargetOf(object? src) => NodeOf(src) is { } n ? Directory.Exists(n.Path) ? n.Path : Path.GetDirectoryName(n.Path)! : h.Root;
        Control MarkOf(string dir) => SamePath(dir, h.Root) ? container
            : container.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Tag is CtNode n && SamePath(n.Path, dir)) ?? container;
        List<string> Sources(DragEventArgs e)
        {
            if (e.DataTransfer.TryGetText() is { } t)
            {
                if (t.StartsWith(CtDragPrefix, StringComparison.Ordinal)) return [.. t[CtDragPrefix.Length..].Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)];
                if (t.StartsWith(DragPrefix, StringComparison.Ordinal)) return [.. t[DragPrefix.Length..].Split(NL, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)]; // aus dem Programm „Dateien“
            }
            return e.DataTransfer.TryGetFiles()?.Select(x => x.TryGetLocalPath()).OfType<string>().ToList() ?? [];
        }
        // Gegenprüfung H3: die Herkunft entscheidet – nur was aus diesem Baum gezogen wurde, wird verschoben; alles von außen (Explorer, „Dateien“)
        // wird kopiert, auch wenn die Datei im Projekt liegt
        bool Inner(DragEventArgs e) => e.DataTransfer.TryGetText() is { } t && t.StartsWith(CtDragPrefix, StringComparison.Ordinal);
        bool Copy(DragEventArgs e, List<string> src) =>
            !Inner(e) || src.Any(x => !CodeTreeOps.UnderOrSame(h.Root, x)) || e.KeyModifiers.HasFlag(KeyModifiers.Control) || _style == "mac" && (e.KeyModifiers.HasFlag(KeyModifiers.Alt) || e.KeyModifiers.HasFlag(KeyModifiers.Meta));
        // Korrekturrunde 2 (H2): Prüfung je Ziehvorgang zwischenspeichern – DragOver kommt sehr oft, echte Pfade (Netzlaufwerk) können dauern
        var cache = new Dictionary<string, CodeTreeOps.Problem?>(StringComparer.OrdinalIgnoreCase);
        CodeTreeOps.Problem? Problem(List<string> src, string dir)
        {
            var key = dir + "|" + string.Join("|", src);
            if (!cache.TryGetValue(key, out var p)) cache[key] = p = src.Select(x => CodeTreeOps.DropProblem(h.Root, x, dir)).FirstOrDefault(q => q is not null);
            return p;
        }

        DragDrop.SetAllowDrop(container, true);
        container.AddHandler(DragDrop.DragOverEvent, (_, e) =>
        {
            var src = Sources(e);
            if (src.Count == 0) { e.DragEffects = DragDropEffects.None; e.Handled = true; return; }
            var dir = TargetOf(e.Source); var bad = Problem(src, dir);
            CtMarkSet(h.Prefix, MarkOf(dir), bad is null);
            CtHintSet(h.Prefix, bad is null ? null : bad.Sentence + " Was tun: " + bad.WhatToDo);
            e.DragEffects = bad is not null ? DragDropEffects.None : Copy(e, src) ? DragDropEffects.Copy : DragDropEffects.Move; // Zeiger zeigt „+“ beim Kopieren
            e.Handled = true;
        });
        container.AddHandler(DragDrop.DragLeaveEvent, (_, _) => { CtMarkSet(h.Prefix, null, true); CtHintSet(h.Prefix, null); cache.Clear(); });
        container.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            e.Handled = true; _ctDropSeen = true; // T-0810: in einem Trendo-Baum abgelegt (Korrektur 1 H4: auch im anderen Baum, nicht in einem anderen Programm)
            if (CtBusyRefuse(h)) return;
            CtMarkSet(h.Prefix, null, true); CtHintSet(h.Prefix, null); cache.Clear();
            var src = Sources(e);
            if (src.Count == 0) return;
            var dir = TargetOf(e.Source);
            if (Problem(src, dir) is { } bad) { s.Msg = bad.Sentence + " Was tun: " + bad.WhatToDo; s.Bad = true; s.Ask = null; h.Message?.Invoke(s.Msg); h.Rerender(); return; }
            CtTransfer(h, src, dir, Copy(e, src));
        });

        // Ziehen beginnen: linke Taste auf einem Knoten, dann ein paar Bildpunkte bewegen (wie im Programm „Dateien“)
        PointerPressedEventArgs? pressed = null; Point start = default; string? dragPath = null;
        container.AddHandler(PointerPressedEvent, (_, e) =>
        {
            pressed = null;
            s.ClickMods = e.KeyModifiers; // T-0810: Strg/Umschalt für den folgenden Klick (Mehrfachauswahl)
            if (!e.GetCurrentPoint(container).Properties.IsLeftButtonPressed || NodeOf(e.Source) is not { } n || SamePath(n.Path, h.Root)) return;
            if (CtBesideName(h.Prefix, e) is not null) return; // T-0812 (Punkt 1): rechts neben dem Namen beginnt ein Auswahlrahmen, kein Ziehen
            pressed = e; start = e.GetPosition(container); dragPath = n.Path;
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerReleasedEvent, (_, _) => pressed = null, RoutingStrategies.Tunnel, handledEventsToo: true);
        container.AddHandler(PointerMovedEvent, async (_, e) =>
        {
            if (pressed is not { } pe || dragPath is not { } path || Math.Abs(e.GetPosition(container).X - start.X) < 5 && Math.Abs(e.GetPosition(container).Y - start.Y) < 5) return;
            pressed = null; s.ClickMods = KeyModifiers.None;
            CodeTreeDragStarted = (h.Prefix, path);
            // T-0810: gezogen wird die ganze Auswahl, wenn der Knoten dazugehört (Eltern + Kind nur einmal) – sonst nur dieser Knoten
            var paths = s.Multi.Any(m => SamePath(m, path)) ? CtSelected(h) : [path];
            var dt = CtDragData(paths);
            CodeTreeDragData = dt; _ctDropSeen = false;
            DragDropEffects result = DragDropEffects.None;
            try { result = await DragDrop.DoDragDropAsync(pe, dt, DragDropEffects.Copy | DragDropEffects.Move); }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or PlatformNotSupportedException)
            { s.Msg = "Ziehen in andere Programme geht hier nicht (" + ex.Message + "). Was tun: „Pfad kopieren“ und im anderen Programm einfügen."; s.Bad = true; h.Message?.Invoke(s.Msg); h.Rerender(); }
            finally { CtMarkSet(h.Prefix, null, true); CtHintSet(h.Prefix, null); }
            CtDragOutResult(h, paths, result);
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>Für Tests: zuletzt mit der Maus begonnenes Ziehen im Dateibaum (Präfix, Pfad).</summary>
    public (string Prefix, string Path)? CodeTreeDragStarted { get; private set; }
}
