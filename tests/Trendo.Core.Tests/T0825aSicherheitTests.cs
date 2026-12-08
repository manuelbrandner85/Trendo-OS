using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825a: Befunde der Sicherheitsprüfungen vom 08.12.2026. Vor der Korrektur rot: siehe reports/T-0825a/logs/rot/sicherheit.txt. Die Tests zu Ordnergrenze und Hilfetext kamen mit der Korrektur dazu; der zur Ordnergrenze hat eine Gegenprobe ohne Grenze.</summary>
public sealed class T0825a_Sicherheit : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("trendo-t0825a-sicher-").FullName;
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { /* Windows hält eine Datei kurz fest */ } catch (UnauthorizedAccessException) { /* dito */ } }
    string Neu(string n) => Directory.CreateDirectory(Path.Combine(_root, n + "-" + Guid.NewGuid().ToString("N")[..6])).FullName;
    static readonly TimeSpan Zeit = TimeSpan.FromSeconds(60);

    [Fact(DisplayName = "T-0825a Sicherheit: Freitext in der Projektdatei wird beim Bauen nicht ausgewertet, er steht wörtlich im Programm")]
    public async Task MsBuild()
    {
        if (KonsolenBau.Fehlt("csharp") is { } f) { Ueberspringen.Weil(f); return; }
        var g = Path.Combine(_root, "geheim.txt"); File.WriteAllText(g, "STRENG-GEHEIM"); var b = Konsolenbuch.Umrechnen(); b.Hilfe = $"$([System.IO.File]::ReadAllText('{g.Replace('\\', '/')}')) $(UserName) %41 @(Compile) a;b*?";
        var r = await KonsolenBau.Bauen(b, "csharp", Neu("cs"), CancellationToken.None); using var s = File.OpenRead(Path.ChangeExtension(r.Exe, ".dll")); using var pe = new PEReader(s); var m = pe.GetMetadataReader(); var texte = new List<string>();
        foreach (var h in m.GetAssemblyDefinition().GetCustomAttributes()) { var a = m.GetCustomAttribute(h); if (a.Constructor.Kind != HandleKind.MemberReference) continue; var t = m.GetTypeReference((TypeReferenceHandle)m.GetMemberReference((MemberReferenceHandle)a.Constructor).Parent); if (m.GetString(t.Name) != "AssemblyDescriptionAttribute") continue; var v = m.GetBlobReader(a.Value); v.ReadUInt16(); texte.Add(v.ReadSerializedString() ?? ""); }
        Assert.Equal(b.Hilfe, Assert.Single(texte));
    }

    [Theory(DisplayName = "T-0825a Sicherheit: Ein leerer Dateiname ist in jeder Sprache ein Fehler, genau wie in der Sofort-Probe")]
    [InlineData("csharp"), InlineData("python"), InlineData("rust")]
    public async Task Leer(string sprache)
    {
        if (KonsolenBau.Fehlt(sprache) is { } f) { Ueberspringen.Weil(f); return; }
        var b = Konsolenbuch.Notizen(); var p = await KonsolenBau.Bauen(b, sprache, Neu(sprache), CancellationToken.None);
        foreach (var name in new[] { "", "  " }) foreach (var a in new string[][] { ["liste", "--datei=" + name], ["neu", "x", "--datei=" + name] }) { var o = Neu("o"); var soll = Konsolenbuch.Sofort(b, a, Neu("s")); var ist = await KonsolenBau.Starten(p, a, o, Zeit, CancellationToken.None, sprache); Assert.Equal((1, soll.Ausgabe, soll.Fehler), (ist.Exit, ist.Ausgabe, ist.Fehler)); Assert.Equal(1, soll.Exit); Assert.Empty(Directory.GetFiles(o)); }
    }

    [Theory(DisplayName = "T-0825a Sicherheit: Mit Grenze liest, schreibt und findet das gestartete Programm nichts außerhalb des Ordners (.., volle Pfade, Verknüpfungen, Geräte); ohne Grenze kommt derselbe Aufruf hinaus")]
    [InlineData("csharp"), InlineData("python"), InlineData("rust")]
    public async Task Grenze(string sprache)
    {
        if (KonsolenBau.Fehlt(sprache) is { } f) { Ueberspringen.Weil(f); return; } if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Verknüpfung nur unter Windows angelegt."); return; }
        var b = Konsolenbuch.Notizen(); b.Faelle.Clear(); b.Befehle.Add(new() { Id = "b9", Eltern = "b0", Name = "da", Hilfe = "x", Teile = [new() { Art = "argument", Name = "wo", Typ = "datei", Pflicht = true, Hilfe = "x" }], Schritte = [new() { Art = "drucke", A = "JA" }] }); var p = await KonsolenBau.Bauen(b, sprache, Neu(sprache), CancellationToken.None);
        var weg = Neu("draussen"); var geheim = Path.Combine(weg, "geheim.txt"); File.WriteAllText(geheim, "STRENG GEHEIM\n"); var o = Neu("drin"); Directory.CreateDirectory(Path.Combine(o, "unter")); File.WriteAllText(Path.Combine(o, "unter", "gut.txt"), "gut\n");
        var l = await EwProzess.Lauf(Path.Combine(Environment.SystemDirectory, "cmd.exe"), ["/c", "mklink", "/J", Path.Combine(o, "link"), weg], o, Zeit, CancellationToken.None); Assert.True(l.Ok, l.Alles);
        Task<Konsolenbuch.Probe> Los(bool grenze, params string[] a) => KonsolenBau.Starten(p, a, o, Zeit, CancellationToken.None, sprache, b, grenze); var namen = new[] { "link/geheim.txt", "link\\geheim.txt", "unter/../link/geheim.txt", geheim, geheim.Replace('\\', '/'), "\\\\?\\" + geheim, $"../{Path.GetFileName(weg)}/geheim.txt", "./link/./geheim.txt" };
        Assert.Contains("STRENG GEHEIM", (await Los(false, "liste", "--datei=" + namen[0])).Ausgabe); // Gegenprobe: ohne Grenze kommt der Aufruf hinaus
        foreach (var n in namen)
        {
            var r = await Los(true, "liste", "--datei=" + n); Assert.True(r.Exit == 1 && !r.Ausgabe.Contains("STRENG"), n + r.Ausgabe); r = await Los(true, "neu", "böse", "--datei=" + n); Assert.Equal(1, r.Exit); r = await Los(true, "da", n); Assert.True(r.Exit == 2 && r.Ausgabe == "", n); Assert.True(Konsolenbuch.Sofort(b, ["liste", "--datei=" + n], o).Draussen, n);
        }
        foreach (var n in new[] { "nul", "NUL.txt", "con", "com1", "LPT².x", "a:strom", "x.", "x ", "unter//gut.txt", "~/x/../y" }) Assert.Equal(1, (await Los(true, "neu", "x", "--datei=" + n)).Exit);
        Assert.Equal("STRENG GEHEIM\n", File.ReadAllText(geheim)); Assert.Single(Directory.GetFiles(weg)); Assert.Equal(0, (await Los(true, "neu", "mehr", "--datei=./unter/gut.txt")).Exit); Assert.Equal("gut\nmehr\n", File.ReadAllText(Path.Combine(o, "unter", "gut.txt"))); Assert.Equal("JA\n", (await Los(true, "da", "unter\\gut.txt")).Ausgabe);
        Assert.Throws<InvalidOperationException>(() => EwDateien.Liste(o, 500)); Directory.Delete(Path.Combine(o, "link")); Assert.Throws<InvalidOperationException>(() => EwDateien.Liste(o, 0)); Assert.Single(EwDateien.Liste(o, 1));
    }

    [Fact(DisplayName = "T-0825a Sicherheit: Der Hilfetext entsteht ohne Ausführen und gleicht der Ausgabe von --help")]
    public void Hilfetext() { var b = Konsolenbuch.Umrechnen(); foreach (var x in b.Befehle) Assert.Equal(Konsolenbuch.Sofort(b, [.. Konsolenbuch.Kette(b, x).Skip(1).Select(y => y.Name), "--help"], Neu("h")).Ausgabe, Konsolenbuch.Hilfetext(b, x)); }

    [Fact(DisplayName = "T-0825a Sicherheit: Der gespeicherte Aufruf gehört zum Fingerabdruck, reine Ansichtsfelder nicht")]
    public void Fingerabdruck()
    {
        var j = Konsolenbuch.Json(Konsolenbuch.Notizen()); var s = EwVertrauen.Stand("x", j); foreach (var k in new[] { "aktivBefehl", "aktivTeil", "aktivFall", "aktivDatei" }) j[k] = "anders"; Assert.Equal(s, EwVertrauen.Stand("x", j)); j["aktivAufruf"] = "neu x -d C:/anders.txt"; Assert.NotEqual(s, EwVertrauen.Stand("x", j)); j = Konsolenbuch.Json(Konsolenbuch.Notizen()); j["aktivIrgendwas"] = "neu"; Assert.NotEqual(s, EwVertrauen.Stand("x", j));
    }

    [Fact(DisplayName = "T-0825a Sicherheit: „help“ und „version“ lassen sich nicht als Angabe vergeben")]
    public void Hilfe_vergeben()
    {
        foreach (var n in new[] { "help", "version" }) { var b = Konsolenbuch.Notizen(); b.Befehle[1].Teile.Add(new() { Art = "schalter", Name = n, Hilfe = "x" }); Assert.Contains(Konsolenbuch.Pruefen(b), p => p.Fehler && p.Text.Contains(n, StringComparison.Ordinal)); }
    }

    [Fact(DisplayName = "T-0825a Sicherheit: NUL und Steuerzeichen im Aufruf werden abgelehnt, beim Zerlegen und beim Starten")]
    public async Task Steuerzeichen()
    {
        var b = Konsolenbuch.Notizen(); foreach (var z in new[] { "liste -d a\0b", "liste -d \u0001x", "liste \"a\u001bb\"" }) Assert.Throws<ArgumentException>(() => Konsolenbuch.Aufrufe(b, z));
        if (Cli.Find("python") is { } py) foreach (var z in new[] { "a\0b", "a\u0001b" }) await Assert.ThrowsAsync<ArgumentException>(() => EwProzess.Lauf(py, ["-I", "-c", "pass", z], _root, Zeit, CancellationToken.None));
    }

    [Fact(DisplayName = "T-0825a Sicherheit: Ein vervollständigter Wert bleibt in PowerShell ein einziges Wort, auch mit ‘ ’ ‚ ‛ und '")]
    public async Task PowerShell()
    {
        if (Cli.Find("powershell") is not { } ps) { Ueberspringen.Weil("PowerShell fehlt."); return; }
        var b = Konsolenbuch.Umrechnen(); var wahl = b.Befehle.SelectMany(x => x.Teile).First(t => t.Typ == "wahl"); var alt = wahl.Werte[0]; var werte = new[] { "a'; $x=1; 'b", "a‘; $x=1; ‘b", "a’; $x=1; ’b", "a‚; $x=1; ‚b", "a‛; $x=1; ‛b" }; wahl.Werte = [alt, .. werte]; b.Faelle.Clear();
        var o = Neu("ps"); File.WriteAllText(Path.Combine(o, "v.ps1"), KonsolenCode.PowerShell(b)); var weg = $"umrechnen {b.Befehle.First(x => x.Teile.Contains(wahl)).Name} 5 --{wahl.Name} a";
        File.WriteAllText(Path.Combine(o, "t.ps1"), $$"""
            [Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
            . ./v.ps1
            $z = '{{weg}}'
            foreach ($m in ([System.Management.Automation.CommandCompletion]::CompleteInput($z, $z.Length, $null)).CompletionMatches) {
                $f = $null; $t = $null
                $ast = [System.Management.Automation.Language.Parser]::ParseInput("x $($m.CompletionText)", [ref]$t, [ref]$f)
                "$($ast.EndBlock.Statements.Count)|$($f.Count)|$($ast.EndBlock.Statements[0].PipelineElements[0].CommandElements[1].Value)"
            }
            """, new System.Text.UTF8Encoding(true));
        var r = await EwProzess.Lauf(ps, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-File", "t.ps1"], o, Zeit, CancellationToken.None); Assert.Equal(werte.Select(w => "1|0|" + w), r.Aus.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Where(z => z.Contains("$x"))); Assert.Equal("", r.Fehler.Trim());
    }

    [Theory(DisplayName = "T-0825a Sicherheit: Ein Testfall mit Dateinamen außerhalb des Ordners wird schon beim Einlesen abgewiesen und ergibt in keiner Sprache ein Projekt")]
    [InlineData("csharp"), InlineData("python"), InlineData("rust")]
    public void Testdateien(string sprache)
    {
        foreach (var n in new[] { "../raus.txt", "..\\raus.txt", "C:/raus.txt", "C:\\raus.txt", "/raus.txt", "\\\\server\\x", "a/../../raus.txt", "nul", "a:strom", "", " raus.txt ", "x\0y" }) { var b = Konsolenbuch.Notizen(); b.Faelle[0].Dateien.Add(new() { Name = n, Inhalt = "x" }); Assert.ThrowsAny<Exception>(() => Konsolenbuch.Lesen(Konsolenbuch.Json(b))); Assert.ThrowsAny<Exception>(() => KonsolenCode.Projekt(b, sprache)); }
    }
}
