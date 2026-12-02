using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0809: Ziehen und Ablegen sowie Rückgängig/Wiederholen im Dateibaum – mit echten Dateien in einem Temp-Ordner.
/// Papierkorb: Testordner „.Papierkorb“ (FileBrowser.Root) bzw. im letzten Test der echte Windows-Papierkorb.</summary>
public class T0809CodeTreeZiehen
{
    sealed class Lage : IDisposable
    {
        public readonly string Base = Path.Combine(Path.GetTempPath(), "trendo-t0809-" + Guid.NewGuid().ToString("N")[..8]);
        public string Proj => Path.Combine(Base, "projekt");
        public string Src => Path.Combine(Proj, "src");
        public string Main => Path.Combine(Proj, "main.py");
        public readonly FileBrowser Files;
        public Lage()
        {
            Directory.CreateDirectory(Path.Combine(Src, "tools"));
            File.WriteAllText(Main, "print('Hallo')\n");
            File.WriteAllText(Path.Combine(Src, "hilfe.py"), "x = 1\n");
            Files = new FileBrowser { Root = Base };
        }
        public string Trash => Path.Combine(Base, ".Papierkorb");
        public void Dispose() { try { Directory.Delete(Base, true); } catch (IOException) { } }
    }

    static CodeTreeOps.Moved Done(CodeTreeOps.Outcome o) => o.Done ?? throw new InvalidOperationException("nicht erledigt: " + (o.Clash ?? o.Note));

    [Fact(DisplayName = "T-0809 Punkt 1: Verschieben auf einen Ordner, Kopieren (Strg), Kopie in denselben Ordner heißt „name (2)“; liegt schon dort = nichts zu tun")]
    public void Verschieben_und_kopieren()
    {
        using var l = new Lage();
        var m = Done(CodeTreeOps.Transfer(l.Proj, l.Main, l.Src, copy: false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.Equal(Path.Combine(l.Src, "main.py"), m.To); Assert.False(File.Exists(l.Main)); Assert.Equal("print('Hallo')\n", File.ReadAllText(m.To));
        // Ordner verschieben samt Inhalt
        var t = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "tools"), l.Proj, false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.True(Directory.Exists(Path.Combine(l.Proj, "tools"))); Assert.False(Directory.Exists(Path.Combine(l.Src, "tools"))); _ = t;
        // Kopieren: Original bleibt
        var c = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "hilfe.py"), Path.Combine(l.Proj, "tools"), copy: true, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.True(File.Exists(Path.Combine(l.Src, "hilfe.py"))); Assert.True(File.Exists(c.To)); Assert.True(c.Copy);
        // Kopie in denselben Ordner: wie im Explorer gleich unter neuem Namen
        var c2 = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "hilfe.py"), l.Src, copy: true, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.Equal(Path.Combine(l.Src, "hilfe (2).py"), c2.To);
        // Verschieben in den eigenen Ordner: nichts zu tun
        var n = CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "hilfe.py"), l.Src, false, CodeTreeOps.Clash.Ask, l.Files, null);
        Assert.Null(n.Done); Assert.Contains("liegt schon", n.Note);
    }

    [Fact(DisplayName = "T-0809 Punkt 1: Kollision – nie still überschreiben: Fragen ändert nichts, „Beide behalten“ = „name (2)“, „Ersetzen“ legt das Alte in den Papierkorb")]
    public void Kollision()
    {
        using var l = new Lage();
        File.WriteAllText(Path.Combine(l.Src, "main.py"), "ALT\n");
        var ask = CodeTreeOps.Transfer(l.Proj, l.Main, l.Src, false, CodeTreeOps.Clash.Ask, l.Files, null);
        Assert.Null(ask.Done); Assert.Equal(Path.Combine(l.Src, "main.py"), ask.Clash);
        Assert.True(File.Exists(l.Main)); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(l.Src, "main.py")));
        var both = Done(CodeTreeOps.Transfer(l.Proj, l.Main, l.Src, true, CodeTreeOps.Clash.KeepBoth, l.Files, null));
        Assert.Equal(Path.Combine(l.Src, "main (2).py"), both.To); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(l.Src, "main.py")));
        var rep = Done(CodeTreeOps.Transfer(l.Proj, l.Main, l.Src, false, CodeTreeOps.Clash.Replace, l.Files, null));
        Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(l.Src, "main.py"))); Assert.False(File.Exists(l.Main));
        Assert.Equal(Path.Combine(l.Src, "main.py"), rep.Replaced); Assert.NotNull(rep.ReplacedTrash);
        Assert.StartsWith(l.Trash, rep.ReplacedTrash); Assert.Equal("ALT\n", File.ReadAllText(rep.ReplacedTrash!));
        // ohne Papierkorb: Ersetzen ändert nichts und sagt „Beide behalten“
        File.WriteAllText(l.Main, "NEU\n");
        l.Files.RecycleBinCheck = _ => false;
        var p = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, l.Main, l.Src, false, CodeTreeOps.Clash.Replace, l.Files, null));
        Assert.Contains("Beide behalten", p.WhatToDo);
        Assert.True(File.Exists(l.Main)); Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(l.Src, "main.py")));
    }

    [Fact(DisplayName = "T-0809 Punkt 1: Kein Ausbruch – Ziel außerhalb, Ziel über eine echte Junction, Ordner in sich selbst/eigenen Unterordner, Projekt selbst: verständlich abgewiesen, nichts geändert")]
    public void Kein_Ausbruch()
    {
        using var l = new Lage();
        var outside = Path.Combine(l.Base, "draussen"); Directory.CreateDirectory(outside);
        Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, l.Main, outside, false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, l.Main, Path.Combine(l.Proj, "..", "draussen"), false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.True(File.Exists(l.Main)); Assert.Empty(Directory.GetFileSystemEntries(outside));
        // Ordner in sich selbst bzw. in einen eigenen Unterordner
        var self = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, l.Src, Path.Combine(l.Src, "tools"), false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.Contains("in sich selbst", self.Sentence); Assert.NotEmpty(self.WhatToDo);
        Assert.NotNull(CodeTreeOps.DropProblem(l.Proj, l.Src, l.Src));
        Assert.Null(CodeTreeOps.DropProblem(l.Proj, l.Main, l.Src));
        Assert.NotNull(CodeTreeOps.DropProblem(l.Proj, l.Proj, l.Src));
        Assert.True(Directory.Exists(Path.Combine(l.Src, "tools")));
        // echte Junction im Projekt auf einen Ordner außerhalb: Ablegen darauf wird abgewiesen
        var link = Path.Combine(l.Proj, "verknuepft");
        if (OperatingSystem.IsWindows())
        {
            var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            p.WaitForExit(15000);
        }
        else Directory.CreateSymbolicLink(link, outside);
        if (!Directory.Exists(link)) Ueberspringen.Weil("BLOCKIERT – Verknüpfung (Junction) ließ sich nicht anlegen");
        try
        {
            var j = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, l.Main, link, false, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.Contains("Verknüpfung", j.Sentence);
            Assert.True(File.Exists(l.Main)); Assert.Empty(Directory.GetFileSystemEntries(outside));
        }
        finally { Directory.Delete(link); }
    }

    [Fact(DisplayName = "T-0809 Punkt 2: Ablegen von außen = kopieren (auch ohne Strg), Original bleibt; Kollision wie innen; Ordner von außen samt Inhalt")]
    public void Von_aussen_kopieren()
    {
        using var l = new Lage();
        var ext = Path.Combine(l.Base, "explorer"); Directory.CreateDirectory(Path.Combine(ext, "bilder"));
        var f = Path.Combine(ext, "notiz.txt"); File.WriteAllText(f, "von außen");
        File.WriteAllText(Path.Combine(ext, "bilder", "a.png"), "png");
        var c = Done(CodeTreeOps.Transfer(l.Proj, f, l.Src, copy: false, CodeTreeOps.Clash.Ask, l.Files, null)); // „verschieben“ verlangt – von außen trotzdem kopieren
        Assert.True(c.Copy); Assert.True(File.Exists(f)); Assert.Equal("von außen", File.ReadAllText(Path.Combine(l.Src, "notiz.txt")));
        var again = CodeTreeOps.Transfer(l.Proj, f, l.Src, false, CodeTreeOps.Clash.Ask, l.Files, null);
        Assert.Equal(Path.Combine(l.Src, "notiz.txt"), again.Clash);
        var d = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(ext, "bilder"), l.Proj, false, CodeTreeOps.Clash.Ask, l.Files, null));
        Assert.True(File.Exists(Path.Combine(d.To, "a.png"))); Assert.True(Directory.Exists(Path.Combine(ext, "bilder")));
        // Kinderprofil-Prüfung (writeGuard) läuft für jedes Ziel – verbietet sie, entsteht nichts
        File.WriteAllText(Path.Combine(ext, "boese.exe"), "MZ");
        Assert.Throws<UnauthorizedAccessException>(() => CodeTreeOps.Transfer(l.Proj, Path.Combine(ext, "boese.exe"), l.Proj, false, CodeTreeOps.Clash.Ask, l.Files, null,
            p => { if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("Ausführbare Dateien sind im Kinderprofil nicht erlaubt."); }));
        Assert.False(File.Exists(Path.Combine(l.Proj, "boese.exe")));
    }

    [Fact(DisplayName = "T-0809 Punkt 3: Rückgängig/Wiederholen – Neue Datei, Neuer Ordner, Umbenennen, Verschieben, Kopieren, Ersetzen, Löschen (aus dem Papierkorb zurück) mit echten Dateien")]
    public void Rueckgaengig_und_wiederholen()
    {
        using var l = new Lage();
        var u = new CodeTreeUndo(l.Files);
        // Neue Datei / Neuer Ordner
        var nf = CodeTreeOps.NewFile(l.Proj, l.Proj, "neu.py"); u.RecordNew(nf, folder: false);
        var nd = CodeTreeOps.NewFolder(l.Proj, l.Proj, "leer"); u.RecordNew(nd, folder: true);
        Assert.Equal("Neuer Ordner „leer“", u.UndoLabel);
        Assert.True(u.Undo().Done); Assert.False(Directory.Exists(nd));
        Assert.True(u.Undo().Done); Assert.False(File.Exists(nf));
        Assert.Equal("Neue Datei „neu.py“", u.RedoLabel);
        Assert.True(u.Redo().Done); Assert.True(File.Exists(nf));
        // Umbenennen
        var r = CodeTreeOps.Rename(l.Proj, l.Main, "start.py"); u.RecordRename(l.Main, r);
        Assert.Equal("Umbenennen von „main.py“ in „start.py“", u.UndoLabel);
        var res = u.Undo(); Assert.True(res.Done, res.Message); Assert.True(File.Exists(l.Main)); Assert.False(File.Exists(r));
        Assert.Contains((r, (string?)l.Main), res.Moves);
        Assert.True(u.Redo().Done); Assert.True(File.Exists(r));
        // Verschieben mit Ersetzen: Rückgängig holt auch das Ersetzte aus dem Papierkorb zurück
        File.WriteAllText(Path.Combine(l.Src, "start.py"), "ALT\n");
        var mv = Done(CodeTreeOps.Transfer(l.Proj, r, l.Src, false, CodeTreeOps.Clash.Replace, l.Files, null)); u.RecordTransfer([mv], l.Proj);
        Assert.Equal("Verschieben von „start.py“ nach „src“", u.UndoLabel);
        Assert.True(u.Undo().Done);
        Assert.Equal("print('Hallo')\n", File.ReadAllText(r)); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(l.Src, "start.py")));
        Assert.True(u.Redo().Done);
        Assert.False(File.Exists(r)); Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(l.Src, "start.py")));
        Assert.True(Directory.EnumerateFiles(l.Trash).Any(f => File.ReadAllText(f) == "ALT\n"), "Ersetztes liegt wieder im Papierkorb");
        // Kopieren: Rückgängig legt die Kopie in den Papierkorb
        var cp = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "hilfe.py"), l.Proj, true, CodeTreeOps.Clash.Ask, l.Files, null)); u.RecordTransfer([cp], l.Proj);
        Assert.True(u.Undo().Done); Assert.False(File.Exists(cp.To)); Assert.True(File.Exists(Path.Combine(l.Src, "hilfe.py")));
        // Löschen: zurück aus dem Papierkorb
        var bin = CodeTreeOps.Delete(l.Proj, Path.Combine(l.Src, "hilfe.py"), l.Files, null); u.RecordDelete(Path.Combine(l.Src, "hilfe.py"), bin);
        Assert.Equal("Löschen von „hilfe.py“", u.UndoLabel);
        Assert.True(u.Undo().Done); Assert.Equal("x = 1\n", File.ReadAllText(Path.Combine(l.Src, "hilfe.py")));
        Assert.True(u.Redo().Done); Assert.False(File.Exists(Path.Combine(l.Src, "hilfe.py")));
        Assert.True(u.Undo().Done); Assert.True(File.Exists(Path.Combine(l.Src, "hilfe.py")));
    }

    [Fact(DisplayName = "T-0809 Punkt 3: Außerhalb geändert – Rückgängig nicht blind: verständliche Meldung, nichts geändert; endgültig Gelöschtes ehrlich „geht nicht“; ohne Papierkorb erst fragen")]
    public void Aussen_geaendert_und_ehrlich()
    {
        using var l = new Lage();
        var u = new CodeTreeUndo(l.Files);
        var r = CodeTreeOps.Rename(l.Proj, l.Main, "start.py"); u.RecordRename(l.Main, r);
        File.WriteAllText(r, "von außen geändert und länger\n"); File.SetLastWriteTimeUtc(r, DateTime.UtcNow.AddMinutes(1));
        var res = u.Undo();
        Assert.False(res.Done); Assert.Contains("inzwischen verändert", res.Message); Assert.Contains("nichts geändert", res.Message);
        Assert.True(File.Exists(r)); Assert.False(File.Exists(l.Main)); Assert.False(u.CanUndo);
        // Neue Datei, in die inzwischen geschrieben wurde: nicht entfernen
        var nf = CodeTreeOps.NewFile(l.Proj, l.Proj, "neu.py"); u.RecordNew(nf, false);
        File.WriteAllText(nf, "inhalt"); Assert.False(u.Undo().Done); Assert.True(File.Exists(nf));
        // Am alten Platz liegt wieder etwas: Trendo überschreibt nichts
        var mv = Done(CodeTreeOps.Transfer(l.Proj, nf, l.Src, false, CodeTreeOps.Clash.Ask, l.Files, null)); u.RecordTransfer([mv], l.Proj);
        File.WriteAllText(nf, "neue Datei am alten Platz");
        var res2 = u.Undo(); Assert.False(res2.Done); Assert.Contains("überschreibt nichts", res2.Message);
        Assert.Equal("neue Datei am alten Platz", File.ReadAllText(nf)); Assert.True(File.Exists(mv.To));
        // endgültig gelöscht (kein Papierkorb): Rückgängig sagt ehrlich, dass es nicht geht
        u.RecordDelete(Path.Combine(l.Src, "weg.py"), null);
        var res3 = u.Undo(); Assert.False(res3.Done); Assert.Contains("endgültig gelöscht", res3.Message); Assert.Contains("geht nicht", res3.Message);
        // Kopie rückgängig ohne Papierkorb: erst fragen (nichts geändert, Schritt bleibt), mit „Ja“ endgültig
        var cp = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(l.Src, "hilfe.py"), l.Proj, true, CodeTreeOps.Clash.Ask, l.Files, null)); u.RecordTransfer([cp], l.Proj);
        l.Files.RecycleBinCheck = _ => false;
        var ask = u.Undo(); Assert.False(ask.Done); Assert.True(ask.NeedsPermanent); Assert.True(File.Exists(cp.To)); Assert.True(u.CanUndo);
        var yes = u.Undo(permanentOk: true); Assert.True(yes.Done, yes.Message); Assert.False(File.Exists(cp.To)); Assert.True(File.Exists(Path.Combine(l.Src, "hilfe.py")));
    }

    [Fact(DisplayName = "T-0809 Punkt 3: Verlauf sinnvoll begrenzt (höchstens 50 Schritte), neue Aktion leert „Wiederholen“")]
    public void Verlauf_begrenzt()
    {
        using var l = new Lage();
        var u = new CodeTreeUndo(l.Files);
        for (var i = 0; i < 60; i++) u.RecordNew(CodeTreeOps.NewFile(l.Proj, l.Proj, $"d{i}.txt"), false);
        Assert.Equal(50, u.Count); Assert.Equal("Neue Datei „d59.txt“", u.UndoLabel);
        Assert.True(u.Undo().Done); Assert.True(u.CanRedo);
        u.RecordNew(CodeTreeOps.NewFolder(l.Proj, l.Proj, "x"), true); Assert.False(u.CanRedo);
    }

    [Fact(DisplayName = "T-0809 Punkt 4: Rückgängig/Wiederholen und Kollisionsknöpfe im Dateibaum brauchen für Claude immer Zustimmung (zentrale Liste); Abbrechen und Verschieben-Rückfrage nicht")]
    public void Claude_Zustimmung()
    {
        foreach (var p in new[] { "ca", "ce" })
            foreach (var name in new[] { "tree-undo", "tree-redo", "tree-undo-nuke-yes", "tree-conflict-replace", "tree-conflict-both", "tree-name-ok" })
                foreach (var label in new[] { "", "Rückgängig", "Widerrufen", "OK" })
                {
                    Assert.True(ClaudeActions.NeedsConsent(label, p + "-" + name, undoableDocument: true), $"{p}-{name} „{label}“ fragt nicht");
                    Assert.True(ClaudeActions.DiskEffect(p + "-" + name), p + "-" + name);
                }
        Assert.False(ClaudeActions.DiskEffect("ca-tree-conflict-cancel"));
        Assert.False(ClaudeActions.DiskEffect("ca-tree-move")); // öffnet nur die Rückfrage; „Verschieben“ bestätigen (tree-name-ok) fragt
        Assert.Contains("verschieben", ClaudeActions.DiskEffectText("ce-tree-name-ok"));
        Assert.Contains("zurücknehmen", ClaudeActions.DiskEffectText("ce-tree-undo"));
    }

    [Fact(DisplayName = "T-0809 Punkt 3: echter Windows-Papierkorb – Löschen und Ersetzen im Baum, Rückgängig holt beides aus dem Papierkorb zurück")]
    public void Echter_Papierkorb_zurueckholen()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("nur unter Windows prüfbar (Windows-Papierkorb)");
        var root = Path.Combine(Path.GetTempPath(), "trendo-t0809-echt-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(Path.Combine(root, "src"));
        var fb = new FileBrowser(); var u = new CodeTreeUndo(fb, FileBrowser.SystemRecycle);
        try
        {
            if (FileBrowser.WindowsTrashProblem(root) is { } why) Ueberspringen.Weil("BLOCKIERT – Temp-Laufwerk ohne nutzbaren Papierkorb: " + why);
            var f = Path.Combine(root, "trendo-t0809-baum.txt"); File.WriteAllText(f, "Inhalt bleibt");
            var bin = CodeTreeOps.Delete(root, f, fb, FileBrowser.SystemRecycle); u.RecordDelete(f, bin);
            Assert.False(File.Exists(f)); Assert.NotNull(bin); Assert.StartsWith("$R", Path.GetFileName(bin));
            var r = u.Undo(); Assert.True(r.Done, r.Message);
            Assert.Equal("Inhalt bleibt", File.ReadAllText(f)); Assert.False(File.Exists(bin));
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(bin)!, "$I" + Path.GetFileName(bin!)[2..])), "Vermerk $I bleibt nicht liegen");
            // Ersetzen: das Alte geht in den echten Papierkorb, Rückgängig holt es zurück
            var alt = Path.Combine(root, "src", "trendo-t0809-baum.txt"); File.WriteAllText(alt, "ALT");
            var mv = CodeTreeOps.Transfer(root, f, Path.Combine(root, "src"), false, CodeTreeOps.Clash.Replace, fb, FileBrowser.SystemRecycle).Done!;
            u.RecordTransfer([mv], root);
            Assert.StartsWith("$R", Path.GetFileName(mv.ReplacedTrash));
            var r2 = u.Undo(); Assert.True(r2.Done, r2.Message);
            Assert.Equal("ALT", File.ReadAllText(alt)); Assert.Equal("Inhalt bleibt", File.ReadAllText(f));
        }
        finally { try { Directory.Delete(root, true); } catch (IOException) { } }
    }
}
