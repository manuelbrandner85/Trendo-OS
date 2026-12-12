using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0826e: Regeln der Programmkopie (<see cref="ProgrammKopie"/>, <see cref="T0776_LoKopie"/>) – genau nachgestellt über den Testhaken
/// „vor jeder Datei“: Sperrdateien nie, verschwundene Dateien und Ordner übersprungen, alles andere vollständig; ein vorübergehender Fehlschlag
/// erlaubt einen neuen Versuch, ein echter sperrt die Folgefälle.</summary>
public class T0826e_Kopie
{
    static string Tmp() { var d = Path.Combine(Path.GetTempPath(), "trendo-t0826e-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(d); return d; }

    /// <summary>Kleine Ersatz-Installation mit Umlaut im Pfad; liefert soffice.exe und alle festen Dateien.</summary>
    static (string Inst, string Fake, List<string> Fixed) Install(string dir)
    {
        var inst = Path.Combine(dir, "Programme Ä ü", "libreoffice"); var program = Path.Combine(inst, "program");
        foreach (var d in new[] { Path.Combine(program, "opencl"), Path.Combine(inst, "share", "registry"), Path.Combine(inst, "share", "leer") }) Directory.CreateDirectory(d);
        var fake = Path.Combine(program, "soffice.exe"); File.WriteAllText(fake, "x");
        var fix = new List<string> { fake };
        foreach (var (rel, text) in new[] { ("program/opencl/cl-test.ods", "ods"), ("program/sofficerc", "[Bootstrap]"), ("share/registry/main.xcd", "<xcd/>"), ("share/registry/größe.txt", "ü") })
        { var f = Path.Combine(inst, rel); File.WriteAllText(f, text); fix.Add(f); }
        return (inst, fake, fix);
    }

    static void SameFiles(string inst, string copy, IEnumerable<string> fix)
    {
        foreach (var f in fix)
        {
            var to = Path.Combine(copy, Path.GetRelativePath(inst, f));
            Assert.True(File.Exists(to), "fehlt in der Kopie: " + Path.GetRelativePath(inst, f));
            Assert.Equal(File.ReadAllBytes(f), File.ReadAllBytes(to));
        }
    }

    [Fact(DisplayName = "T-0826e Kopie: Datei verschwindet zwischen Aufzählen und Kopieren – übersprungen und genannt; Sperrdatei .~lock.*# nie kopiert; leerer Ordner und Umlaute bleiben; feste Dateien gleich")]
    public void Vanishing_file_and_lock_skipped()
    {
        var dir = Tmp();
        var fx = new T0776_LoKopie();
        try
        {
            var (inst, fake, fix) = Install(dir);
            var weg = Path.Combine(inst, "program", "opencl", "zwischen.tmp"); File.WriteAllText(weg, "kurz");
            var lk = Path.Combine(inst, "program", "opencl", ".~lock.cl-test.ods#"); File.WriteAllText(lk, "sperre");
            var seen = new List<string>();
            var exe = fx.Exe(fake, f => { seen.Add(Path.GetFileName(f)); if (f == weg) File.Delete(f); }); // fremdes LibreOffice löscht genau jetzt
            Assert.DoesNotContain(".~lock.cl-test.ods#", seen);                     // Sperrdatei wird gar nicht erst angefasst
            Assert.Contains("zwischen.tmp", seen);
            SameFiles(inst, fx.CopyDir!, fix);
            Assert.False(File.Exists(Path.Combine(fx.CopyDir!, "program", "opencl", "zwischen.tmp")));
            Assert.False(File.Exists(Path.Combine(fx.CopyDir!, "program", "opencl", ".~lock.cl-test.ods#")));
            Assert.True(Directory.Exists(Path.Combine(fx.CopyDir!, "share", "leer")));
            Assert.Contains("verschwunden und übersprungen: " + Path.Combine("program", "opencl", "zwischen.tmp"), fx.Note);
            Assert.Contains("Sperrdateien nicht mitkopiert: " + Path.Combine("program", "opencl", ".~lock.cl-test.ods#"), fx.Note);
            Assert.Equal(1, fx.CopyAttempts);
            Assert.True(File.Exists(lk)); // Original unangetastet
        }
        finally { fx.Dispose(); Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0826e Kopie: Unterordner verschwindet während des Kopierens – übersprungen, der Rest vollständig")]
    public void Vanishing_folder_skipped()
    {
        var dir = Tmp();
        try
        {
            var (inst, _, fix) = Install(dir);
            var tmpDir = Path.Combine(inst, "program", "opencl", "cache"); Directory.CreateDirectory(Path.Combine(tmpDir, "tief"));
            File.WriteAllText(Path.Combine(tmpDir, "a.bin"), "a"); File.WriteAllText(Path.Combine(tmpDir, "tief", "b.bin"), "b");
            var ziel = Path.Combine(dir, "kopie");
            var r = ProgrammKopie.Kopiere(inst, ziel, f => { if (Directory.Exists(tmpDir) && Path.GetFileName(Path.GetDirectoryName(f)) == "cache") Directory.Delete(tmpDir, true); });
            SameFiles(inst, ziel, fix);
            Assert.Equal(fix.Count, r.Dateien);
            Assert.Contains(Path.Combine("program", "opencl", "cache", "a.bin"), r.Verschwunden);
            Assert.DoesNotContain(r.Verschwunden, v => !v.StartsWith(Path.Combine("program", "opencl", "cache"), StringComparison.Ordinal));
            Assert.False(File.Exists(Path.Combine(ziel, "program", "opencl", "cache", "tief", "b.bin")));
        }
        finally { Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0826e Kopie: Datei noch da, aber gesperrt – kein „verschwunden“, sondern Fehler; Teilkopie weg; der nächste Fall kopiert neu und gelingt")]
    public void Locked_file_fails_then_retry()
    {
        var dir = Tmp();
        var fx = new T0776_LoKopie();
        try
        {
            var (inst, fake, fix) = Install(dir);
            var held = Path.Combine(inst, "share", "registry", "main.xcd");
            string? firstRoot = null;
            using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None)) // ein anderer Prozess hält die Datei exklusiv
            {
                var ex = Assert.Throws<IOException>(() => fx.Exe(fake, f => firstRoot ??= f));
                Assert.Equal(unchecked((int)0x80070020), ex.HResult);
            }
            Assert.Equal(1, fx.CopyAttempts);
            Assert.Null(fx.CopyDir);
            var firstCopy = fx.LastCopyRoot!;
            Assert.False(Directory.Exists(firstCopy), "Teilkopie des ersten Versuchs liegt noch da: " + firstCopy);
            var exe = fx.Exe(fake); // vorübergehend: neuer Versuch erlaubt
            Assert.Equal(2, fx.CopyAttempts);
            SameFiles(inst, fx.CopyDir!, fix);
            Assert.Contains("Versuch 2", fx.Note);
            Assert.NotEqual(firstCopy, fx.LastCopyRoot);
            Assert.NotNull(firstRoot);
        }
        finally { fx.Dispose(); Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0826e Kopie: bleibt die Datei gesperrt, ist nach drei Versuchen Schluss – danach sperrt der echte Fehler alle Folgefälle mit seiner Meldung")]
    public void Locked_file_three_attempts_then_blocked()
    {
        var dir = Tmp();
        var fx = new T0776_LoKopie();
        try
        {
            var (_, fake, _) = Install(dir);
            var held = Path.Combine(Path.GetDirectoryName(fake)!, "sofficerc");
            using (new FileStream(held, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                for (var i = 1; i <= T0776_LoKopie.MaxCopyAttempts; i++) { Assert.Throws<IOException>(() => fx.Exe(fake)); Assert.Equal(i, fx.CopyAttempts); }
            }
            var blocked = Assert.Throws<InvalidOperationException>(() => fx.Exe(fake)); // Datei ist jetzt frei – trotzdem kein vierter Versuch
            Assert.Contains("endgültig gescheitert (3 Versuch(e))", blocked.Message);
            Assert.IsType<IOException>(blocked.InnerException);
            Assert.Equal(T0776_LoKopie.MaxCopyAttempts, fx.CopyAttempts);
        }
        finally { fx.Dispose(); Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0826e Kopie: echter Fehler (Installationsordner fehlt) sperrt sofort alle Folgefälle – die Meldung nennt die Ursache, kein zweiter Versuch")]
    public void Missing_source_blocks_at_once()
    {
        var dir = Tmp();
        var fx = new T0776_LoKopie();
        try
        {
            var fake = Path.Combine(dir, "gibt-es-nicht", "libreoffice", "program", "soffice.exe");
            Assert.Throws<DirectoryNotFoundException>(() => fx.Exe(fake));
            var e2 = Assert.Throws<InvalidOperationException>(() => fx.Exe(fake));
            Assert.Contains("endgültig gescheitert (1 Versuch(e))", e2.Message);
            Assert.Contains("gibt-es-nicht", e2.Message);
            Assert.Equal(1, fx.CopyAttempts);
        }
        finally { fx.Dispose(); Directory.Delete(dir, true); }
    }

    [Fact(DisplayName = "T-0826e Kopie: Sperrdatei-Erkennung nur für .~lock.<Name># – ähnliche Namen werden kopiert")]
    public void Lock_name_rule()
    {
        Assert.True(ProgrammKopie.IstSperrdatei(".~lock.cl-test.ods#"));
        Assert.True(ProgrammKopie.IstSperrdatei(".~lock.Brief Ä.docx#"));
        foreach (var n in new[] { ".~lock.cl-test.ods", "~lock.x#", "lock.x#", "a.~lock.x#", ".~LOCK.x#", "cl-test.ods" }) Assert.False(ProgrammKopie.IstSperrdatei(n), n);
    }
}
