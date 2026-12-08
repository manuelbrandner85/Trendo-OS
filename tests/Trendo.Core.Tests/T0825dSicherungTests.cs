using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825d Punkt 3: „Nur Geändertes neu speichern“. Alles nur in eigenen Temp-Ordnern („t0825d-si-…“), Papierkorb ist ein Ordner-Ersatz.
/// Jeder Test prüft am Ende, dass die Stände für sich vollständig zurückspielbar sind.</summary>
public sealed class T0825dSicherungTests : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0825d-si-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    readonly string _q, _z; DateTimeOffset _jetzt = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    static readonly Principal Erw = Principal.LocalOwner; static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    const string Pw = "Test-Passwort-0825d";

    public T0825dSicherungTests()
    {
        _q = Directory.CreateDirectory(Path.Combine(_root, "Quelle Ä")).FullName; _z = Directory.CreateDirectory(Path.Combine(_root, "Ziel")).FullName;
        Sicherung.RuheTest = TimeSpan.Zero;
    }
    public void Dispose()
    {
        Sicherung.RuheTest = null; Sicherung.VerknuepfenTest = null; Sicherung.TeilMaxTest = null;
        foreach (var f in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    void Schreibe(string rel, string text, DateTime? t = null) { var f = Path.Combine(_q, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text, new UTF8Encoding(false)); File.SetLastWriteTimeUtc(f, t ?? T0); }
    SicherAuftrag Auftrag(string art) => new() { Id = "s1", Name = "Test", Quellen = [_q], Ziel = _z, NurGeaendert = true, Format = art == "ordner" ? SicherFormat.Ordner : SicherFormat.Zip, Verschluesselt = art == "tresor" };
    SicherErgebnis Sichern(SicherAuftrag a, bool alles = false, string pw = Pw, CancellationToken ct = default, Action<int, int, string>? f = null) { _jetzt = _jetzt.AddMinutes(1); return Sicherung.Sichern(Erw, a, a.Verschluesselt ? pw : null, _jetzt, null, f, ct, 1000, alles); }
    string[] Quelle() => [.. Directory.EnumerateFiles(_q, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(_q, f) + "=" + File.ReadAllText(f)).Order(StringComparer.Ordinal)];
    /// <summary>Spielt den Stand in einen frischen Ordner zurück und gibt dessen Inhalt.</summary>
    string[] Zurueck(SicherStand s, string pw = Pw)
    {
        var z = Directory.CreateDirectory(Path.Combine(_root, "zurueck-" + Guid.NewGuid().ToString("N")[..6])).FullName;
        using var l = new Sicherung.Leser(s, pw); var r = Sicherung.Zurueckspielen(Erw, l, Sicherung.Planen(l, null, z, []), new OrdnerPapierkorb(Path.Combine(_root, "korb")), _jetzt, null);
        Assert.True(r.Fehler == 0, string.Join(" | ", r.Meldungen)); var w = Path.Combine(z, "Quelle Ä");
        return [.. Directory.EnumerateFiles(w, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(w, f) + "=" + File.ReadAllText(f)).Order(StringComparer.Ordinal)];
    }
    static void Gut(SicherStand s) { var b = Sicherung.Pruefen(s, Pw); Assert.True(b.Gut, b.Satz); }

    [Theory(DisplayName = "T-0825d 3: zweiter Lauf schreibt nur Geändertes; jeder Stand ist für sich vollständig – auch nachdem der ältere endgültig gelöscht ist; Umbenanntes wird nicht neu geschrieben"), InlineData("ordner"), InlineData("zip"), InlineData("tresor")]
    public void Nur_geaendertes(string art)
    {
        Schreibe("a.txt", "inhalt a"); Schreibe(@"Unter\b ü.txt", "inhalt b"); Schreibe("weg.txt", "kommt weg"); Schreibe("leer.txt", ""); Schreibe("groß.txt", new string('g', 99)); var a = Auftrag(art); var alt = Quelle(); var e1 = Sichern(a); Assert.True(e1.NeuBytes > 0 && e1.Vollstaendig);
        var e2 = Sichern(a); Assert.Equal((0L, 5), (e2.NeuBytes, e2.Dateien)); Assert.Empty(e2.Hinweise);
        Schreibe("a.txt", "inhalt a, neu", T0.AddDays(1)); File.Delete(Path.Combine(_q, "weg.txt")); File.Move(Path.Combine(_q, @"Unter\b ü.txt"), Path.Combine(_q, "b2.txt"));
        var e3 = Sichern(a); Assert.Equal("inhalt a, neu".Length, e3.NeuBytes); var neu = Quelle();
        Assert.Equal(alt, Zurueck(e1.Stand)); Assert.Equal(alt, Zurueck(e2.Stand)); Assert.Equal(neu, Zurueck(e3.Stand));
        var (n, _) = Sicherung.Aufraeumen(Erw, a, [e1.Stand, e2.Stand], new OrdnerPapierkorb(Path.Combine(_root, "korb"), _ => true), true, null); Assert.Equal(2, n); // „kein Papierkorb“: wirklich gelöscht
        Gut(e3.Stand); Assert.Equal(neu, Zurueck(e3.Stand)); Assert.Single(Sicherung.Staende(a));
    }

    [Theory(DisplayName = "T-0825d 3: gleich groß, gleiche Änderungszeit, anderer Inhalt → wird erkannt (Änderungsvermerk von Windows); „alles prüfen“ findet es auch ohne Vermerk"), InlineData(false), InlineData(true)]
    public void Gleich_alt_gleich_gross(bool alles)
    {
        Schreibe("a.txt", "eins1"); Schreibe("b.txt", "bleibt"); var a = Auftrag("ordner"); Sichern(a);
        if (alles) // Kennung im Stand fälschen: so, als hätte Windows keinen neuen Vermerk geschrieben
        {
            var s = Sicherung.Staende(a)[0]; Schreibe("a.txt", "zwei2"); Sichern(a); var mNeu = Path.Combine(Sicherung.Staende(a)[0].Pfad, Sicherung.ManifestName); using var l = new Sicherung.Leser(Sicherung.Staende(a)[0], null);
            var k = l.Manifest.Dateien.Single(d => d.Pfad == "a.txt").Kennung!; Assert.NotNull(k); Directory.Delete(Path.GetDirectoryName(mNeu)!, true);
            using (var l1 = new Sicherung.Leser(s, null)) { l1.Manifest.Dateien.Single(d => d.Pfad == "a.txt").Kennung = k; var f = Path.Combine(s.Pfad, Sicherung.ManifestName); File.WriteAllText(f, Sicherung.ManifestText(l1.Manifest)); }
            Assert.Equal(0, Sichern(a).NeuBytes); // ohne Vollprüfung wäre es hier übersehen – genau dafür gibt es sie
        }
        else Schreibe("a.txt", "zwei2");
        var e = Sichern(a, alles); Assert.Equal(5, e.NeuBytes); Assert.Contains("a.txt=zwei2", Zurueck(e.Stand));
    }

    [Theory(DisplayName = "T-0825d 3: beschädigte oder fehlende Daten im letzten Stand → werden erkannt, gemeldet und neu gesichert; der neue Stand ist heil"), InlineData("ordner", true), InlineData("ordner", false), InlineData("zip", true), InlineData("zip", false), InlineData("tresor", true)]
    public void Beschaedigt_heilt(string art, bool kippen)
    {
        Schreibe("a.txt", "inhalt a"); var a = Auftrag(art); var e1 = Sichern(a); var f = Directory.EnumerateFiles(e1.Stand.Pfad, art == "ordner" ? "a.txt" : "teil-*", SearchOption.AllDirectories).Single();
        if (kippen) { var b = File.ReadAllBytes(f); b[art == "zip" ? 46 : b.Length / 2] ^= 1; File.WriteAllBytes(f, b); } else File.Delete(f);
        Assert.False(Sicherung.Pruefen(e1.Stand, Pw).Gut);
        var e2 = Sichern(a, alles: kippen); Assert.Contains(e2.Hinweise, h => h.Contains("beschädigt")); Assert.Equal(8, e2.NeuBytes); Gut(e2.Stand); Assert.Equal(Quelle(), Zurueck(e2.Stand));
    }

    [Fact(DisplayName = "T-0825d 3: nach 30 Tagen prüft Trendo mitgenutzte Daten von selbst ganz – stiller Schaden fällt ohne Zutun auf")]
    public void Nach_30_tagen()
    {
        Schreibe("a.txt", "inhalt a"); var a = Auftrag("zip"); var e1 = Sichern(a); var f = Directory.EnumerateFiles(e1.Stand.Pfad, "teil-*").Single(); var b = File.ReadAllBytes(f); b[^30] ^= 1; File.WriteAllBytes(f, b);
        _jetzt = _jetzt.AddDays(Sicherung.PruefTage); var e2 = Sichern(a); Assert.Contains(e2.Hinweise, h => h.Contains("beschädigt")); Gut(e2.Stand);
    }

    [Theory(DisplayName = "T-0825d 3: Ziel voll, Ziel abgezogen, Quelle abgezogen, abgebrochen → kein halber Stand, Satz sagt warum, der alte Stand bleibt heil"), InlineData("voll"), InlineData("ziel"), InlineData("quelle"), InlineData("abbruch")]
    public void Abbruch(string fall)
    {
        Schreibe("a.txt", "inhalt a"); Schreibe("b.txt", "inhalt b"); var a = Auftrag("ordner"); var e1 = Sichern(a); var alt = Quelle(); Schreibe("b.txt", "inhalt b neu", T0.AddDays(1)); Schreibe("c.txt", "cc");
        using var cts = new CancellationTokenSource(); var weg = Path.Combine(_root, "abgezogen");
        Sicherung.VerknuepfenTest = fall == "voll" ? (n, v) => n.EndsWith("probe", StringComparison.Ordinal) ? Echt(n, v) : throw new IOException("Datenträger voll", unchecked((int)0x80070070)) : null;
        void Schritt(int i, int n, string f) { if (i != 2) return; if (fall == "abbruch") cts.Cancel(); if (fall == "quelle") Directory.Move(_q, weg); if (fall == "ziel") Directory.Move(_z, weg); }
        var x = Assert.ThrowsAny<Exception>(() => Sichern(a, ct: cts.Token, f: Schritt));
        if (fall == "abbruch") Assert.IsAssignableFrom<OperationCanceledException>(x); else Assert.Contains(fall == "voll" ? "Ziel ist voll" : "Laufwerk abgezogen", x.Message);
        if (fall == "quelle") Directory.Move(weg, _q); if (fall == "ziel") { if (Directory.Exists(_z)) Directory.Delete(_z, true); Directory.Move(weg, _z); }
        Sicherung.VerknuepfenTest = null; Assert.Equal(e1.Stand.Pfad, Assert.Single(Sicherung.Staende(a)).Pfad); if (fall != "ziel") Assert.Single(Directory.EnumerateFileSystemEntries(Path.GetDirectoryName(e1.Stand.Pfad)!)); Gut(e1.Stand); Assert.Equal(alt, Zurueck(e1.Stand));
        var e2 = Sichern(a); Assert.Equal(Quelle(), Zurueck(e2.Stand)); if (fall == "ziel") Assert.Contains(e2.Hinweise, h => h.Contains(".partial"));
        static bool Echt(string n, string v) { File.Copy(v, n); return true; }
    }

    [Fact(DisplayName = "T-0825d 3: anderes Passwort → alles neu (nie Teile mit zwei Passwörtern in einem Stand); Laufwerk ohne feste Verknüpfungen → vollständiger Stand mit Hinweis; zu wenig Platz zählt nur, was neu ist")]
    public void Passwort_laufwerk_platz()
    {
        Schreibe("a.txt", "inhalt a"); var a = Auftrag("tresor"); var e1 = Sichern(a); const string Anders = "Ganz-anderes-Passwort"; var e2 = Sichern(a, pw: Anders); Assert.Equal(8, e2.NeuBytes); Assert.Contains(e2.Hinweise, h => h.Contains("Passwort"));
        Assert.Equal(Quelle(), Zurueck(e1.Stand)); Assert.Equal(Quelle(), Zurueck(e2.Stand, Anders)); Assert.True(e1.Stand.Verschluesselt);
        Assert.DoesNotContain(Directory.EnumerateFiles(e1.Stand.Pfad).Where(f => !f.EndsWith(".txt")), f => Encoding.Latin1.GetString(File.ReadAllBytes(f)).Contains("a.txt")); // auch die Namen sind verschlüsselt
        var b = Auftrag("ordner"); b.Id = "s2"; Sichern(b); Sicherung.VerknuepfenTest = (_, _) => false; var e3 = Sichern(b); Assert.Equal(8, e3.NeuBytes); Assert.Contains(e3.Hinweise, h => h.Contains("kein NTFS")); Gut(e3.Stand); Sicherung.VerknuepfenTest = null;
        var frei = Sicherung.FreierPlatz; try { Sicherung.FreierPlatz = _ => 3; Assert.Equal(0, Sichern(b).NeuBytes); Schreibe("gross.txt", "12345"); Assert.Contains("zu wenig Platz", Assert.Throws<IOException>(() => Sichern(b)).Message); } finally { Sicherung.FreierPlatz = frei; }
    }

    [Fact(DisplayName = "T-0825d 3: viele kleine Läufe – veraltete und viele kleine Teile werden neu gepackt (höchstens 21), alle Stände bleiben heil; große Dateien auf mehrere Teile verteilt")]
    public void Teile_bleiben_wenige()
    {
        Sicherung.TeilMaxTest = 20; var a = Auftrag("zip"); for (var i = 0; i < 4; i++) Schreibe($"start{i}.txt", new string((char)('a' + i), 15)); var erste = Sichern(a); Assert.Equal(4, Directory.GetFiles(erste.Stand.Pfad, "teil-*").Length); Sicherung.TeilMaxTest = null;
        for (var i = 0; i < 30; i++) { Schreibe($"neu{i}.txt", "Datei " + i); var e = Sichern(a); Assert.InRange(Directory.GetFiles(e.Stand.Pfad, "teil-*").Length, 1, 21); }
        foreach (var s in Sicherung.Staende(a)) Gut(s); Assert.Equal(Quelle(), Zurueck(Sicherung.Staende(a)[0]));
    }

    [Fact(DisplayName = "T-0825d 3: alte Stände (ZIP und Ordner von vorher) bleiben lesbar; ein alter Ordner-Stand dient als Grundlage; gefälschte Teil-Namen führen nie aus dem Stand heraus; inhalt.zip öffnet den Stand")]
    public void Alte_und_fremde()
    {
        Schreibe("a.txt", "inhalt a"); var a = Auftrag("zip"); a.NurGeaendert = false; var alt = Sichern(a); Assert.EndsWith(".zip", alt.Stand.Name); using (var l = new Sicherung.Leser(alt.Stand, null)) Assert.DoesNotContain("\"teil", Sicherung.ManifestText(l.Manifest));
        var o = Auftrag("ordner"); o.Id = "s2"; o.NurGeaendert = false; Sichern(o); o.NurGeaendert = true; Assert.Equal(0, Sichern(o).NeuBytes);
        a.NurGeaendert = true; var e = Sichern(a); Gut(alt.Stand); Assert.Equal(Quelle(), Zurueck(alt.Stand)); Assert.Equal(2, Sicherung.Staende(a).Count);
        var inhalt = Path.Combine(e.Stand.Pfad, Sicherung.InhaltName); Assert.Equal(e.Stand.Pfad, Sicherung.StandAus(inhalt)!.Pfad);
        File.WriteAllText(Path.Combine(_root, "fremd.zip"), "x"); SicherManifest m; using (var l = new Sicherung.Leser(e.Stand, null)) m = l.Manifest; m.Dateien[0].Teil = @"..\..\..\fremd"; m.Teile![0].Name = @"..\..\..\fremd"; File.Delete(inhalt);
        using (var zip = ZipFile.Open(inhalt, ZipArchiveMode.Create)) using (var w = new StreamWriter(zip.CreateEntry(Sicherung.ManifestName).Open())) w.Write(Sicherung.ManifestText(m));
        using (var l = new Sicherung.Leser(e.Stand, null)) { Assert.Equal(["a.txt"], l.Ungueltig); Assert.Empty(l.Manifest.Dateien); }
        var neu = Sichern(a); Assert.Equal(8, neu.NeuBytes); Gut(neu.Stand);
    }

    [Fact(DisplayName = "T-0825d 3 Messung: 2 000 Dateien (100 MB), zweiter Lauf ohne Änderung – bisher gegen „nur Geändertes“, Zeit und Platz (nur mit TRENDO_T0825D_MESSUNG)")]
    public void Messung()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825D_MESSUNG") is not { Length: > 0 } beleg) { Ueberspringen.Weil("Messung nur mit TRENDO_T0825D_MESSUNG=<Belegordner>."); return; }
        Sicherung.RuheTest = null; var rnd = new Random(825); var buf = new byte[50 * 1024];
        for (var i = 0; i < 2000; i++) { var f = Path.Combine(_q, "Ordner " + i % 40, $"Datei {i} äöü.bin"); Directory.CreateDirectory(Path.GetDirectoryName(f)!); rnd.NextBytes(buf); File.WriteAllBytes(f, buf); }
        Thread.Sleep(2500); var log = new StringBuilder($"# T-0825d Messung Sicherung – {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}\n\n2 000 Dateien à 50 KB Zufallsdaten (nicht packbar), internes Laufwerk, {Environment.ProcessorCount} logische Prozessoren, Release.\nPlatz = belegter Platz des freien Speichers vorher minus nachher.\n\n| Format | Art | 1. Lauf | 2. Lauf ohne Änderung | neuer Platz 2. Lauf | 2. Lauf „alles prüfen“ |\n|---|---|---|---|---|---|\n");
        foreach (var art in new[] { "ordner", "zip", "tresor" })
            foreach (var spar in new[] { false, true })
            {
                var a = Auftrag(art); a.Id = "m" + art + (spar ? "1" : "0"); a.NurGeaendert = spar;
                (long Ms, long Platz) Lauf(bool alles = false) { _jetzt = DateTimeOffset.UtcNow; Thread.Sleep(1100); var frei = new DriveInfo(_z[..3]).AvailableFreeSpace; var sw = Stopwatch.StartNew(); var e = Sicherung.Sichern(Erw, a, a.Verschluesselt ? Pw : null, _jetzt, null, allesPruefen: alles); sw.Stop(); Gut(e.Stand); return (sw.ElapsedMilliseconds, frei - new DriveInfo(_z[..3]).AvailableFreeSpace); }
                var l1 = Lauf(); var l2 = Lauf(); log.Append($"| {art} | {(spar ? "nur Geändertes" : "bisher")} | {l1.Ms} ms | {l2.Ms} ms | {l2.Platz / 1048576.0:0.0} MB | {(spar ? Lauf(true).Ms + " ms" : "–")} |\n");
            }
        Directory.CreateDirectory(beleg); File.WriteAllText(Path.Combine(beleg, "messung-sicherung.md"), log.ToString());
    }
}
