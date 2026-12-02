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

    // ---------- Gegenprüfung (Korrekturrunde) ----------

    static void Junction(string link, string target)
    {
        if (OperatingSystem.IsWindows())
        {
            var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{target}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
            p.WaitForExit(15000);
        }
        else Directory.CreateSymbolicLink(link, target);
        if (!Directory.Exists(link)) Ueberspringen.Weil("BLOCKIERT – Verknüpfung (Junction) ließ sich nicht anlegen");
    }
    static Action<string> KeinExe => p => { if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) throw new UnauthorizedAccessException("Ausführbare Dateien sind im Kinderprofil nicht erlaubt."); };

    [Fact(DisplayName = "T-0809 Gegenprüfung S1: „Ersetzen“ mit Kinderprofil-Sperre im Ordner – geprüft wird VOR dem Papierkorb: das Alte bleibt an seinem Platz, nichts liegt im Papierkorb")]
    public void S1_Pruefen_vor_dem_Papierkorb()
    {
        using var l = new Lage();
        var alt = Path.Combine(l.Src, "pak"); Directory.CreateDirectory(alt); File.WriteAllText(Path.Combine(alt, "alt.txt"), "alt");
        var ext = Path.Combine(l.Base, "explorer", "pak"); Directory.CreateDirectory(ext);
        File.WriteAllText(Path.Combine(ext, "1.txt"), "eins"); File.WriteAllText(Path.Combine(ext, "boese.exe"), "MZ");
        Assert.Throws<UnauthorizedAccessException>(() => CodeTreeOps.Transfer(l.Proj, ext, l.Src, true, CodeTreeOps.Clash.Replace, l.Files, null, KeinExe));
        Assert.Equal("alt", File.ReadAllText(Path.Combine(alt, "alt.txt")));
        Assert.False(File.Exists(Path.Combine(alt, "1.txt")));
        Assert.True(!Directory.Exists(l.Trash) || !Directory.EnumerateFileSystemEntries(l.Trash).Any(), "Das Alte darf nicht im Papierkorb liegen");
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung S1: gesperrte Quelldatei beim Kopieren – keine Teilkopie bleibt im Projekt; beim Ersetzen liegt das Alte danach wieder an seinem Platz")]
    public void S1_Fehler_beim_Kopieren_rueckbauen()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Sperre einer Datei (FileShare.None) nur unter Windows verlässlich");
        using var l = new Lage();
        var ext = Path.Combine(l.Base, "explorer", "pak"); Directory.CreateDirectory(ext);
        File.WriteAllText(Path.Combine(ext, "1.txt"), "eins"); File.WriteAllText(Path.Combine(ext, "2.txt"), "zwei");
        using (new FileStream(Path.Combine(ext, "2.txt"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.ThrowsAny<IOException>(() => CodeTreeOps.Transfer(l.Proj, ext, l.Src, true, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.False(Directory.Exists(Path.Combine(l.Src, "pak")), "Teilkopie „pak“ blieb im Projekt");
            // mit Ersetzen: das Alte kommt zurück, keine Mischung aus Alt und Teilkopie
            var alt = Path.Combine(l.Src, "pak"); Directory.CreateDirectory(alt); File.WriteAllText(Path.Combine(alt, "alt.txt"), "alt");
            var p = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, ext, l.Src, true, CodeTreeOps.Clash.Replace, l.Files, null));
            Assert.Contains("wieder an seinem Platz", p.Sentence); Assert.NotEmpty(p.WhatToDo);
            Assert.Equal("alt", File.ReadAllText(Path.Combine(alt, "alt.txt"))); Assert.False(File.Exists(Path.Combine(alt, "1.txt")));
        }
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung S3: Junction im kopierten Ordner wird nicht verfolgt – übersprungen und gemeldet; das Ziel der Junction bleibt unberührt und wird nicht mitkopiert; Verschieben nimmt sie als Verknüpfung mit")]
    public void S3_Junction_im_Ordner_nicht_verfolgen()
    {
        using var l = new Lage();
        var aussen = Path.Combine(l.Base, "draussen"); Directory.CreateDirectory(aussen); File.WriteAllText(Path.Combine(aussen, "geheim.txt"), "geheim");
        var pak = Path.Combine(l.Src, "pak"); Directory.CreateDirectory(pak); File.WriteAllText(Path.Combine(pak, "1.txt"), "eins");
        Junction(Path.Combine(pak, "link"), aussen);
        try
        {
            var c = Done(CodeTreeOps.Transfer(l.Proj, pak, l.Proj, copy: true, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.True(File.Exists(Path.Combine(c.To, "1.txt")));
            Assert.False(Directory.Exists(Path.Combine(c.To, "link")), "Junction wurde verfolgt und ihr Inhalt mitkopiert");
            Assert.Equal(1, c.SkippedLinks);
            // Kinderprofil-Prüfung prüft genau die kopierte Menge – nicht den Inhalt hinter der Junction
            File.WriteAllText(Path.Combine(aussen, "boese.exe"), "MZ");
            var c2 = Done(CodeTreeOps.Transfer(l.Proj, pak, l.Proj, copy: true, CodeTreeOps.Clash.KeepBoth, l.Files, null, KeinExe));
            Assert.False(File.Exists(Path.Combine(c2.To, "link", "boese.exe")));
            // Verschieben: die Junction wandert als Verknüpfung mit, ihr Ziel bleibt
            var m = Done(CodeTreeOps.Transfer(l.Proj, pak, Path.Combine(l.Src, "tools"), copy: false, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.True(new DirectoryInfo(Path.Combine(m.To, "link")).Attributes.HasFlag(FileAttributes.ReparsePoint));
            Assert.Equal("geheim", File.ReadAllText(Path.Combine(aussen, "geheim.txt")));
            Directory.Delete(Path.Combine(m.To, "link"));
        }
        finally { var j = Path.Combine(pak, "link"); if (Directory.Exists(j)) Directory.Delete(j); }
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung S3: Junction auf einen übergeordneten Ordner (Schleife) – der Plan bleibt endlich, Kopieren endet sicher (Zeitgrenze 30 s) ohne Endloskopie")]
    public void S3_Schleife_bricht_sicher_ab()
    {
        using var l = new Lage();
        var pak = Path.Combine(l.Src, "pak"); Directory.CreateDirectory(pak); File.WriteAllText(Path.Combine(pak, "1.txt"), "eins");
        Junction(Path.Combine(pak, "schleife"), l.Src); // zeigt auf den Ordner darüber
        try
        {
            var plan = CodeTreeOps.PlanTree(pak, max: 1000); // zuerst der Plan: endlich, sonst bricht der Test hier ab (höchstens 1000 Einträge)
            Assert.Contains("schleife", plan.Links); Assert.Single(plan.Items);
            var t = Task.Run(() => CodeTreeOps.Transfer(l.Proj, pak, l.Proj, true, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.True(t.Wait(TimeSpan.FromSeconds(30)), "Kopieren endet nicht – Schleife verfolgt");
            var c = Done(t.Result);
            Assert.Equal(["1.txt"], Directory.GetFileSystemEntries(c.To).Select(Path.GetFileName));
        }
        finally { var j = Path.Combine(pak, "schleife"); if (Directory.Exists(j)) Directory.Delete(j); }
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung S3: „nicht in sich selbst“ mit echten Pfaden – über eine Junction außerhalb auf das Projekt gesehen, wird der eigene Ordner nicht in seinen Unterordner kopiert")]
    public void S3_Selbst_mit_echtem_Pfad()
    {
        using var l = new Lage();
        var alias = Path.Combine(l.Base, "alias"); Junction(alias, l.Proj);
        try
        {
            var srcUeberAlias = Path.Combine(alias, "src");
            Assert.NotNull(CodeTreeOps.DropProblem(l.Proj, srcUeberAlias, Path.Combine(l.Src, "tools"))); // Pfadtext sagt „außen“, echter Pfad „derselbe Ordner“
            Assert.Equal(CodeTreeOps.RealPath(l.Src), CodeTreeOps.RealPath(srcUeberAlias), StringComparer.OrdinalIgnoreCase);
            var p = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, srcUeberAlias, Path.Combine(l.Src, "tools"), true, CodeTreeOps.Clash.Ask, l.Files, null));
            Assert.Contains("in sich selbst", p.Sentence);
            Assert.False(Directory.Exists(Path.Combine(l.Src, "tools", "src")));
        }
        finally { if (Directory.Exists(alias)) Directory.Delete(alias); }
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung H1: „A.txt“ ersetzt „a.txt“ – Rückgängig holt die alte Datei unter ihrem echten Namen „a.txt“ zurück")]
    public void H1_Name_beim_Zurueckholen()
    {
        using var l = new Lage();
        File.WriteAllText(Path.Combine(l.Src, "a.txt"), "alt");
        var ext = Path.Combine(l.Base, "explorer"); Directory.CreateDirectory(ext); File.WriteAllText(Path.Combine(ext, "A.txt"), "neu");
        var u = new CodeTreeUndo(l.Files);
        var m = Done(CodeTreeOps.Transfer(l.Proj, Path.Combine(ext, "A.txt"), l.Src, true, CodeTreeOps.Clash.Replace, l.Files, null)); u.RecordTransfer([m], l.Proj);
        Assert.True(u.Undo().Done);
        var names = Directory.GetFiles(l.Src).Select(Path.GetFileName).ToList();
        Assert.Contains("a.txt", names); Assert.DoesNotContain("A.txt", names);
        Assert.Equal("alt", File.ReadAllText(Path.Combine(l.Src, "a.txt")));
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung H4: Wiederholen einer Ordner-Kopie von außen prüft das Kinderprofil erneut – liegt inzwischen eine .exe darin, wird nichts kopiert")]
    public void H4_Wiederholen_prueft_Kinderprofil()
    {
        using var l = new Lage();
        var ext = Path.Combine(l.Base, "explorer", "pak"); Directory.CreateDirectory(ext); File.WriteAllText(Path.Combine(ext, "ok.txt"), "ok");
        var u = new CodeTreeUndo(l.Files) { WriteGuard = KeinExe };
        var m = Done(CodeTreeOps.Transfer(l.Proj, ext, l.Proj, true, CodeTreeOps.Clash.Ask, l.Files, null, KeinExe)); u.RecordTransfer([m], l.Proj);
        Assert.True(u.Undo().Done); Assert.False(Directory.Exists(m.To));
        File.WriteAllText(Path.Combine(ext, "boese.exe"), "MZ");
        var r = u.Redo();
        Assert.False(r.Done); Assert.Contains("nicht erlaubt", r.Message); Assert.False(Directory.Exists(m.To));
    }

    [Fact(DisplayName = "T-0809 Gegenprüfung H2: die Ausnahme des Wächters für „undo“/„redo“ gilt nur im Dateibaum-Menü (Kontextmenues.cs, mit „*-tree-…“ in der Liste) – anderswo bleibt der Wächter rot")]
    public void H2_Waechter_Ausnahme_eng()
    {
        Assert.False(T0808PlattenWaechter.Ausnahmen.ContainsKey("undo")); Assert.False(T0808PlattenWaechter.Ausnahmen.ContainsKey("redo"));
        Assert.True(T0808PlattenWaechter.BaumEintrag(new("undo", "MainWindow.Kontextmenues.cs:205", "CtUndoRedo")));
        Assert.True(T0808PlattenWaechter.BaumEintrag(new("redo", "MainWindow.Kontextmenues.cs:206", "CtUndoRedo")));
        Assert.False(T0808PlattenWaechter.BaumEintrag(new("undo", "MainWindow.Tabelle.cs:10", "SheetUndo")), "„undo“ außerhalb des Dateibaums darf nicht als gekennzeichnet gelten");
        Assert.False(T0808PlattenWaechter.BaumEintrag(new("open", "MainWindow.Kontextmenues.cs:210", "x")), "ein Baum-Eintrag ohne Listeneintrag bleibt ungekennzeichnet");
    }

    // ---------- Korrekturrunde 2 ----------

    static void KeineZwischenreste(string dir) =>
        Assert.Empty(Directory.EnumerateFileSystemEntries(dir, ".trendo-kopie-*", SearchOption.AllDirectories));

    [Fact(DisplayName = "T-0809 Korrekturrunde 2 S1 (P6): Datei entsteht am Ziel, während Trendo kopiert (nach der Prüfung) – Trendo löscht sie nicht, meldet es und lässt nichts Eigenes liegen")]
    public void K2_P6_fremde_Datei_bleibt()
    {
        using var l = new Lage();
        var ext = Path.Combine(l.Base, "explorer"); Directory.CreateDirectory(ext); File.WriteAllText(Path.Combine(ext, "x.txt"), "neu");
        var dst = Path.Combine(l.Src, "x.txt");
        void Wettlauf(string p) { if (string.Equals(p, dst, StringComparison.OrdinalIgnoreCase) && !File.Exists(dst)) File.WriteAllText(dst, "fremd"); }
        var ex = Assert.ThrowsAny<Exception>(() => CodeTreeOps.Transfer(l.Proj, Path.Combine(ext, "x.txt"), l.Src, true, CodeTreeOps.Clash.Ask, l.Files, null, Wettlauf));
        Assert.True(File.Exists(dst), "Die Datei der Person wurde gelöscht: " + ex.Message);
        Assert.Equal("fremd", File.ReadAllText(dst));
        Assert.IsType<CodeTreeOps.Problem>(ex); Assert.Contains("nichts", ((CodeTreeOps.Problem)ex).Sentence);
        KeineZwischenreste(l.Src);
    }

    [Fact(DisplayName = "T-0809 Korrekturrunde 2 S1 (P7): Ordner entsteht am Ziel, während Trendo kopiert – Trendo übernimmt ihn nicht, löscht nichts darin, entfernt nur die eigene Zwischenkopie")]
    public void K2_P7_fremder_Ordner_bleibt()
    {
        using var l = new Lage();
        var ext = Path.Combine(l.Base, "explorer", "pak"); Directory.CreateDirectory(ext);
        File.WriteAllText(Path.Combine(ext, "1.txt"), "neu"); File.WriteAllText(Path.Combine(ext, "2.txt"), "neu2");
        var dst = Path.Combine(l.Src, "pak");
        void Wettlauf(string p)
        {
            if (string.Equals(p, dst, StringComparison.OrdinalIgnoreCase) && !Directory.Exists(dst))
            { Directory.CreateDirectory(dst); File.WriteAllText(Path.Combine(dst, "1.txt"), "person"); File.WriteAllText(Path.Combine(dst, "eigen.txt"), "nur von der Person"); }
        }
        Assert.ThrowsAny<Exception>(() => CodeTreeOps.Transfer(l.Proj, ext, l.Src, true, CodeTreeOps.Clash.Ask, l.Files, null, Wettlauf));
        Assert.True(Directory.Exists(dst), "Der Ordner der Person wurde gelöscht");
        Assert.Equal("person", File.ReadAllText(Path.Combine(dst, "1.txt")));
        Assert.Equal("nur von der Person", File.ReadAllText(Path.Combine(dst, "eigen.txt")));
        Assert.False(File.Exists(Path.Combine(dst, "2.txt")), "Trendo hat in den fremden Ordner hineinkopiert");
        KeineZwischenreste(l.Src);
    }

    [Fact(DisplayName = "T-0809 Korrekturrunde 2 H1: Verschieben eines großen Ordners im Projekt (ohne Kinderprofil) zählt nichts auf und wird nicht abgelehnt – Kopieren mit derselben Grenze schon")]
    public void K2_H1_Verschieben_ohne_Aufzaehlen()
    {
        using var l = new Lage();
        var big = Path.Combine(l.Proj, "node_modules_gross"); Directory.CreateDirectory(big);
        for (var i = 0; i < 6; i++) File.WriteAllText(Path.Combine(big, $"m{i}.js"), "x");
        var m = Done(CodeTreeOps.Transfer(l.Proj, big, l.Src, copy: false, CodeTreeOps.Clash.Ask, l.Files, null, writeGuard: null, planMax: 3));
        Assert.Equal(6, Directory.GetFiles(m.To).Length);
        Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Transfer(l.Proj, m.To, l.Proj, copy: true, CodeTreeOps.Clash.Ask, l.Files, null, writeGuard: null, planMax: 3));
    }
}
