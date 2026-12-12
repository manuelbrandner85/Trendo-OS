using Trendo.Core.Shell;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0806 (N2): Dateioperationen des Dateibaums – mit echten Dateien in einem Temp-Ordner. Nur innerhalb des Projekts,
/// verständliche Fehler mit „Was tun“, Löschen nie still endgültig.</summary>
public class T0806CodeTreeOpsTests
{
    static string NewRoot() { var r = Path.Combine(Path.GetTempPath(), "trendo-t0806-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(r); return r; }

    [Fact(DisplayName = "T-0806 N2: Neue Datei, Neuer Ordner, Umbenennen (auch nur Groß-/Kleinschreibung) im Projekt – echte Dateien")]
    public void Anlegen_und_umbenennen()
    {
        var root = NewRoot();
        try
        {
            var src = CodeTreeOps.NewFolder(root, root, "src");
            Assert.True(Directory.Exists(src));
            var f = CodeTreeOps.NewFile(root, src, "hallo.py");
            Assert.Equal(Path.Combine(root, "src", "hallo.py"), f); Assert.True(File.Exists(f)); Assert.Equal(0, new FileInfo(f).Length);
            // Datei gewählt: „Neue Datei“ legt im selben Ordner an
            var g = CodeTreeOps.NewFile(root, f, "zwei.py"); Assert.Equal(Path.Combine(root, "src", "zwei.py"), g);
            File.WriteAllText(f, "print(1)");
            var r = CodeTreeOps.Rename(root, f, "Hallo.py");
            Assert.Equal("Hallo.py", Path.GetFileName(Directory.GetFiles(src, "hallo.py", new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive }).Single()));
            Assert.Equal("print(1)", File.ReadAllText(r));
            var d = CodeTreeOps.Rename(root, src, "quelle"); Assert.True(Directory.Exists(d)); Assert.False(Directory.Exists(src));
            Assert.True(File.Exists(Path.Combine(d, "Hallo.py")));
            Assert.Equal("quelle/Hallo.py", CodeTreeOps.CopyPath(root, Path.Combine(d, "Hallo.py"), relative: true));
            Assert.Equal(Path.Combine(d, "Hallo.py"), CodeTreeOps.CopyPath(root, Path.Combine(d, "Hallo.py"), relative: false));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0806 N2: Ungültige Namen und Kollisionen – verständlicher Satz mit „Was tun“, nichts wird angelegt oder überschrieben")]
    public void Ungueltig_und_kollision()
    {
        var root = NewRoot();
        try
        {
            File.WriteAllText(Path.Combine(root, "a.txt"), "bleibt");
            foreach (var bad in new[] { "", "  ", "a:b.txt", "x?.py", "con", "NUL.txt", "lpt1.log", "punkt.", "leer ", "..", "unter/ordner.py", "a\\b" })
            {
                var e = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, root, bad));
                Assert.Contains("Was tun:", e.Message); Assert.False(string.IsNullOrWhiteSpace(e.WhatToDo));
            }
            var k = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, root, "a.txt"));
            Assert.Contains("gibt es", k.Sentence); Assert.Contains("a (2).txt", k.WhatToDo);
            Assert.Equal("bleibt", File.ReadAllText(Path.Combine(root, "a.txt")));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFolder(root, root, "a.txt"));
            File.WriteAllText(Path.Combine(root, "b.txt"), "b");
            var rk = Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Rename(root, Path.Combine(root, "b.txt"), "a.txt"));
            Assert.Contains("Was tun:", rk.Message);
            Assert.Equal("b", File.ReadAllText(Path.Combine(root, "b.txt"))); Assert.Equal("bleibt", File.ReadAllText(Path.Combine(root, "a.txt")));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Rename(root, root, "neu")); // Projektordner selbst: nein
            Assert.Null(CodeTreeOps.NameProblem("hallo welt.py")); Assert.Null(CodeTreeOps.NameProblem(".gitignore")); Assert.Null(CodeTreeOps.NameProblem("Übung 1.md"));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0806 N2: Kein Ausbruch aus dem Projekt – „..“, absolute Pfade und eine Junction/Verknüpfung auf einen anderen Ort werden abgewiesen")]
    public void Kein_Ausbruch()
    {
        var root = NewRoot(); var outside = NewRoot();
        try
        {
            File.WriteAllText(Path.Combine(outside, "fremd.txt"), "fremd");
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, Path.Combine(root, ".."), "x.txt"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, outside, "x.txt"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFolder(root, Path.Combine(root, "..", Path.GetFileName(outside)), "y"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Rename(root, Path.Combine(outside, "fremd.txt"), "weg.txt"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Delete(root, Path.Combine(outside, "fremd.txt"), new FileBrowser { Root = root }, null));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Delete(root, root, new FileBrowser { Root = root }, null));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.CopyPath(root, Path.Combine(root, "..", "x"), true));
            // ähnlich beginnender Nachbarordner („…-abc“ neben „…-ab“) zählt nicht als innen
            var nachbar = root + "x"; Directory.CreateDirectory(nachbar);
            try { Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, nachbar, "x.txt")); } finally { Directory.Delete(nachbar, true); }
            // Junction (Windows, ohne Adminrechte) bzw. symbolische Verknüpfung: hinein anlegen/umbenennen/löschen geht nicht
            var link = Path.Combine(root, "verknuepft");
            if (OperatingSystem.IsWindows())
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{outside}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true })!;
                p.WaitForExit(15000);
            }
            else Directory.CreateSymbolicLink(link, outside);
            Assert.True(Directory.Exists(link), "Verknüpfung nicht angelegt");
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFile(root, link, "eingeschleust.txt"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.NewFolder(root, link, "neu"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Rename(root, Path.Combine(link, "fremd.txt"), "weg.txt"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Delete(root, Path.Combine(link, "fremd.txt"), new FileBrowser { Root = root }, null));
            Assert.False(File.Exists(Path.Combine(outside, "eingeschleust.txt"))); Assert.False(Directory.Exists(Path.Combine(outside, "neu")));
            Assert.Equal("fremd", File.ReadAllText(Path.Combine(outside, "fremd.txt")));
            Directory.Delete(link); // nur die Verknüpfung
        }
        finally { Directory.Delete(root, true); Directory.Delete(outside, true); }
    }

    [Fact(DisplayName = "T-0806 N2: Löschen geht in den Papierkorb (Testordner); ohne Papierkorb wird nichts gelöscht, endgültig nur nach ausdrücklichem Ja")]
    public void Loeschen_nie_still_endgueltig()
    {
        var root = NewRoot();
        try
        {
            var proj = Path.Combine(root, "projekt"); Directory.CreateDirectory(proj);
            var f = Path.Combine(proj, "weg.py"); File.WriteAllText(f, "x");
            var fb = new FileBrowser { Root = root };
            var t = CodeTreeOps.Delete(proj, f, fb, null);
            Assert.False(File.Exists(f)); Assert.True(fb.IsTrashLocation(t), "nicht im Papierkorb: " + t); Assert.Equal("x", File.ReadAllText(t!));
            // kein Papierkorb (Netz-/Wechsellaufwerk): nichts passiert, eigene Ausnahme
            var g = Path.Combine(proj, "bleibt.py"); File.WriteAllText(g, "y");
            var noBin = new FileBrowser { Root = root, RecycleBinCheck = _ => false };
            Assert.Throws<NoRecycleBinException>(() => CodeTreeOps.Delete(proj, g, noBin, null));
            Assert.True(File.Exists(g));
            Assert.Null(CodeTreeOps.Delete(proj, g, noBin, null, permanentOk: true)); // nach „Ja, endgültig löschen“
            Assert.False(File.Exists(g));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0806 N2 echt: Löschen aus dem Dateibaum legt die Datei in den echten Windows-Papierkorb (keine Nachbildung)")]
    public void Echter_Papierkorb()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("nur unter Windows prüfbar (Windows-Papierkorb)");
        var root = NewRoot();
        try
        {
            if (FileBrowser.WindowsTrashProblem(root) is { } why) Ueberspringen.Weil("BLOCKIERT – Temp-Laufwerk ohne nutzbaren Papierkorb: " + why);
            var f = Path.Combine(root, "trendo-t0806-baum.txt"); File.WriteAllText(f, "Inhalt bleibt");
            var t = CodeTreeOps.Delete(root, f, new FileBrowser(), FileBrowser.SystemRecycle);
            Assert.False(File.Exists(f));
            Assert.NotNull(t); Assert.True(File.Exists(t), "Im Papierkorb nicht gefunden: " + t); Assert.StartsWith("$R", Path.GetFileName(t));
            Assert.Equal("Inhalt bleibt", File.ReadAllText(t!));
            // eigene Testdatei wieder aus dem Papierkorb entfernen
            // T-0826f: Den frischen Vermerk $I hält ein anderer Prozess unter Last kurz offen – Aufräumen fasst bis zu 5 s nach (Volllast-Lauf: „wird verwendet“)
            var info = Path.Combine(Path.GetDirectoryName(t)!, "$I" + Path.GetFileName(t)[2..]);
            foreach (var x in new[] { t!, info })
                for (var sw = System.Diagnostics.Stopwatch.StartNew(); ; Thread.Sleep(50))
                    try { if (File.Exists(x)) File.Delete(x); break; } catch (IOException) when (sw.ElapsedMilliseconds < 5000) { }
        }
        finally { Directory.Delete(root, true); }
    }

    // ---------- Gegenprüfung (Korrekturrunde) ----------

    [Fact(DisplayName = "T-0806 Gegenprüfung M1: Dateibaum-Aktionen auf der Platte (Löschen, Umbenennen, Anlegen bestätigen, endgültig löschen) brauchen für Claude immer Zustimmung – in jedem Stil, auch im Dokumentprogramm")]
    public void M1_Dateioperation_immer_mit_Zustimmung()
    {
        foreach (var p in new[] { "ca", "ce" })
            foreach (var (name, label) in new[] { ("tree-delete", "Löschen"), ("tree-delete", "In den Papierkorb legen"), ("tree-delete", "In den Papierkorb verschieben"), ("tree-rename", "Umbenennen …"), ("tree-name-ok", "Anlegen"), ("tree-name-ok", "Umbenennen"), ("tree-nuke-yes", "Ja, endgültig löschen") })
            {
                Assert.True(ClaudeActions.NeedsConsent(label, p + "-" + name, undoableDocument: true), $"{p}-{name} „{label}“ fragt nicht");
                Assert.True(ClaudeActions.Risky(label, p + "-" + name), $"{p}-{name} „{label}“ nicht als Wirkung markiert");
            }
        Assert.False(ClaudeActions.NeedsConsent("Pfad kopieren", "ca-tree-copy-path", true));
        Assert.False(ClaudeActions.NeedsConsent("Neue Datei …", "ca-tree-new-file", true)); // öffnet nur die Rückfrage; angelegt wird mit „Anlegen“ (fragt)
    }

    [Fact(DisplayName = "T-0806 Gegenprüfung H1: Projekt direkt auf einer Laufwerkswurzel (z. B. Laufwerk D) – Dateien darin gelten als innen")]
    public void H1_Laufwerkswurzel()
    {
        var root = NewRoot();
        try
        {
            var drive = Path.GetPathRoot(root)!;
            var f = Path.Combine(root, "a.txt"); File.WriteAllText(f, "x");
            Assert.Equal(f, CodeTreeOps.Inside(drive, f));
            Assert.Equal(Path.Combine(root, "b.txt"), CodeTreeOps.NewFile(drive, root, "b.txt"));
            Assert.Equal(drive, CodeTreeOps.TargetDir(drive, null));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Delete(drive, drive, new FileBrowser { Root = root }, null)); // die Wurzel selbst nie
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0806 Gegenprüfung H2/H3: COM¹/LPT³, CONIN$/CONOUT$, „nul .txt“ und verdeckte Datenströme („a.txt:strom“) werden abgewiesen")]
    public void H2_H3_Namen_und_Datenstrom()
    {
        foreach (var bad in new[] { "COM¹", "com².txt", "LPT³.log", "lpt¹", "CONIN$", "conout$.txt", "nul .txt", "con .py", "aux..txt" })
            Assert.NotNull(CodeTreeOps.NameProblem(bad));
        Assert.Null(CodeTreeOps.NameProblem("console.txt")); Assert.Null(CodeTreeOps.NameProblem("com10.txt")); Assert.Null(CodeTreeOps.NameProblem("nul-datei.txt"));
        var root = NewRoot();
        try
        {
            File.WriteAllText(Path.Combine(root, "a.txt"), "x");
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Inside(root, "a.txt:strom"));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Inside(root, Path.Combine(root, "a.txt:strom")));
            Assert.Throws<CodeTreeOps.Problem>(() => CodeTreeOps.Delete(root, "a.txt:strom", new FileBrowser { Root = root }, null));
            Assert.Equal("x", File.ReadAllText(Path.Combine(root, "a.txt")));
        }
        finally { Directory.Delete(root, true); }
    }
}
