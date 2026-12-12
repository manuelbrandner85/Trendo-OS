using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using AvaloniaEdit;
using Trendo.App;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0810 Korrektur 3 (Prüfrunde 3): Rettung geänderter, ersetzter Dateien liegt sofort als eigene Datei auf der Platte (CreateNew, freier Name)
/// und überschreibt nie eine fremde Datei – Code-Editor und Code mit KI. Echte Dateien, Headless-Fenster; ersetzt: Dauer (Bremse vor jedem Eintrag).</summary>
[Collection("Claude")]
public class T0810Korrektur3_Ui
{
    static void Settle() { for (var i = 0; i < 6; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } }
    /// <summary>T-0826g: Die Konfliktfrage entsteht nach einer Hintergrund-Prüfung (Task.Run); unter Volllast dauert das länger als Settle(). Wartet höchstens 30 s.</summary>
    static void WaitAsk(MainWindow w, string prefix, string ask) { for (var i = 0; i < 3000 && w.CodeTreeAsk(prefix) != ask; i++) { Thread.Sleep(10); Settle(); } Assert.Equal(ask, w.CodeTreeAsk(prefix)); }
    static Point Center(MainWindow w, Control c) => c.TranslatePoint(new Point(Math.Min(c.Bounds.Width / 2, 40), c.Bounds.Height / 2), w) ?? throw new InvalidOperationException("nicht sichtbar: " + c.Name);
    static T? Find<T>(MainWindow w, string name) where T : Control => w.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name && c.IsEffectivelyVisible);
    static Button Node(MainWindow w, string prefix, string rel) =>
        w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");
    static DataTransfer Inner(params string[] paths) { var dt = new DataTransfer(); dt.Add(DataTransferItem.CreateText(MainWindow.CodeTreeDragText(paths))); return dt; }
    static void DropOn(MainWindow w, Control target, IDataTransfer dt)
    {
        target.BringIntoView(); Settle(); w.UpdateLayout(); Settle();
        var p = Center(w, target);
        foreach (var t in new[] { RawDragEventType.DragEnter, RawDragEventType.DragOver, RawDragEventType.Drop }) { w.DragDrop(p, t, dt, DragDropEffects.Copy | DragDropEffects.Move, RawInputModifiers.None); Settle(); }
    }
    static void WaitIdle(MainWindow w, string prefix) { for (var i = 0; i < 2000 && w.CodeTreeBusy(prefix); i++) { Thread.Sleep(10); Settle(); } Assert.False(w.CodeTreeBusy(prefix)); Settle(); }
    static string Project(string root, string name = "projekt")
    {
        var proj = Path.Combine(root, name);
        foreach (var d in new[] { "x", "y", "z" }) Directory.CreateDirectory(Path.Combine(proj, d));
        File.WriteAllText(Path.Combine(proj, "x", "a.txt"), "ALT"); File.WriteAllText(Path.Combine(proj, "y", "a.txt"), "NEU"); File.WriteAllText(Path.Combine(proj, "z", "a.txt"), "DRITT");
        return proj;
    }
    /// <summary>x/a.txt ist offen und wird geändert, während „y/a.txt“ es ersetzt (Ablegen auf „x“, „Ersetzen“, gebremst); <paramref name="during"/> läuft, solange der Auftrag wartet.</summary>
    static void ReplaceWhileEditing(MainWindow w, string prefix, string proj, Action edit, Action? during = null)
    {
        using var gate = new SemaphoreSlim(0);
        w.CodeTreeProgressDelay = TimeSpan.Zero;
        w.CodeTreeCopyPace = _ => gate.Wait(TimeSpan.FromSeconds(20));
        try
        {
            Node(w, prefix, "y").Press(); Settle();
            DropOn(w, Node(w, prefix, "x"), Inner(Path.Combine(proj, "y", "a.txt")));
            WaitAsk(w, prefix, "konflikt");
            Find<Button>(w, prefix + "-tree-conflict-replace")!.Press(); Settle();
            Assert.True(w.CodeTreeBusy(prefix));
            edit();
            during?.Invoke();
            gate.Release(100); WaitIdle(w, prefix);
        }
        finally { w.CodeTreeCopyPace = null; gate.Release(100); }
        Assert.Equal("NEU", File.ReadAllText(Path.Combine(proj, "x", "a.txt")));
    }

    [AvaloniaFact(DisplayName = "T-0810 K3 S: Rettung liegt sofort als „a (2).txt“ auf der Platte; danach „Beide behalten“ nimmt „a (3).txt“, Speichern überschreibt nichts Fremdes")]
    public void Rescue_on_disk_then_keep_both()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeOpenFile(Path.Combine(proj, "x", "a.txt")); w.Show("code"); Settle();
            ReplaceWhileEditing(w, "ce", proj, () => { w.CodeEditorForTests!.Document.Text = "von Hand"; Settle(); });
            var rescue = Path.Combine(proj, "x", "a (2).txt");
            Assert.True(File.Exists(rescue), "Rettung nicht auf der Platte: " + w.CodeOutput);
            Assert.Equal("von Hand", File.ReadAllText(rescue));
            Assert.Equal(rescue, w.CodeActiveFile);
            // drittes „a.txt“ ablegen, „Beide behalten“: der freie Name ist jetzt „a (3).txt“
            w.Show("code"); Settle();
            Node(w, "ce", "z").Press(); Settle();
            DropOn(w, Node(w, "ce", "x"), Inner(Path.Combine(proj, "z", "a.txt")));
            WaitAsk(w, "ce", "konflikt");
            Find<Button>(w, "ce-tree-conflict-both")!.Press(); Settle();
            Assert.Equal("DRITT", File.ReadAllText(Path.Combine(proj, "x", "a (3).txt")));
            // weiter schreiben und speichern: nur die eigene Rettung wird geschrieben
            w.CodeOpenFile(rescue); w.Show("code"); Settle();
            w.CodeEditorForTests!.Document.Text = "von Hand 2"; Settle();
            w.CodeSave();
            Assert.Equal("von Hand 2", File.ReadAllText(rescue));
            Assert.Equal("DRITT", File.ReadAllText(Path.Combine(proj, "x", "a (3).txt")));
            Assert.Equal("NEU", File.ReadAllText(Path.Combine(proj, "x", "a.txt")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K3 S: Name schon belegt – Rettung nimmt den nächsten freien; von außen geänderte Rettung wird beim Speichern nicht überschrieben")]
    public void Rescue_name_taken_and_no_foreign_overwrite()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            w.CodeOpenFolder(proj); w.Show("code"); Settle();
            w.CodeOpenFile(Path.Combine(proj, "x", "a.txt")); w.Show("code"); Settle();
            ReplaceWhileEditing(w, "ce", proj, () => { w.CodeEditorForTests!.Document.Text = "von Hand"; Settle(); },
                during: () => File.WriteAllText(Path.Combine(proj, "x", "a (2).txt"), "FREMD")); // anderes Programm legt den Namen an
            Assert.Equal("FREMD", File.ReadAllText(Path.Combine(proj, "x", "a (2).txt")));
            var rescue = Path.Combine(proj, "x", "a (3).txt");
            Assert.Equal("von Hand", File.ReadAllText(rescue));
            // von außen ersetzt (anderer Inhalt, andere Größe) – Speichern im Reiter überschreibt es nicht
            File.WriteAllText(rescue, "AUSSEN, viel länger als vorher");
            w.CodeOpenFile(rescue); w.Show("code"); Settle();
            w.CodeEditorForTests!.Document.Text = "noch mehr"; Settle();
            w.CodeSave();
            Assert.Contains("überschreibt es nicht", w.CodeOutput);
            Assert.Equal("AUSSEN, viel länger als vorher", File.ReadAllText(rescue));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0810 K3 H: Code mit KI – Rettung entsteht unter freiem Namen (belegter Name übersprungen), nichts überschrieben")]
    public void Rescue_code_ai()
    {
        var (w, _, root) = Ui.Open();
        var proj = Project(root);
        try
        {
            const string key = "code-ki-programm";
            var d = w.ProgramNew(key); w.CodeAiOpenFolder(d, proj); w.Show(key); Settle();
            w.CodeAiOpenFile(d, Path.Combine(proj, "x", "a.txt")); w.Show(key); Settle();
            ReplaceWhileEditing(w, "ca", proj, () =>
            {
                var ed = w.GetLogicalDescendants().OfType<TextEditor>().First(e => e.Name == "ca-editor");
                ed.Document.Text = "KI von Hand"; Settle();
            }, during: () => File.WriteAllText(Path.Combine(proj, "x", "a (2).txt"), "FREMD"));
            Assert.Equal("FREMD", File.ReadAllText(Path.Combine(proj, "x", "a (2).txt")));
            Assert.Equal("KI von Hand", File.ReadAllText(Path.Combine(proj, "x", "a (3).txt")));
            Assert.Contains("„a (3).txt“ gesichert", w.ProgramMessage(key));
        }
        finally { w.Close(); }
    }
}
