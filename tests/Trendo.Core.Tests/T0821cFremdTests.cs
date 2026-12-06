using System.Security.Cryptography;
using System.Text;
using Microsoft.VisualBasic.FileIO;
using Trendo.Core;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821c Fremdformat-Wege: Ein ZIP-Stand von „Sicherung &amp; Wiederherstellen“ (STUDIO-BACKUP-01) wird mit Programmen gelesen, die schon auf dem PC sind –
/// tar.exe (bsdtar, in Windows enthalten) und 7-Zip – und jede entpackte Datei wird gegen die SHA-256 der Inhaltsliste geprüft. Die CSV-Ausgaben von
/// „Dateien synchronisieren“ (STUDIO-FILESYNC-01) liest ein fremder, strenger CSV-Parser (TextFieldParser aus .NET). Fehlt ein Programm, meldet der Test
/// „übersprungen“. Alles in eigenen Temp-Ordnern „t0821c-fremd-…“, die der Test löscht. Rohlog mit SHA-256: Ordner aus <c>TRENDO_BELEG_DIR</c>.</summary>
public sealed class T0821c_Fremd : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821c-fremd-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_root, "*", System.IO.SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();
    static string Need(string? path, string was) { if (path is null) Ueberspringen.Weil("BLOCKIERT – fehlt auf diesem PC: " + was); return path; }

    /// <summary>Rohlog je Fall; Benutzerordner und Rechnername unkenntlich.</summary>
    sealed class Log(string name) : IDisposable
    {
        readonly StringBuilder _sb = new StringBuilder().Append($"# T-0821c Fremdformat {name} – {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}\n");
        readonly string? _dir = Environment.GetEnvironmentVariable("TRENDO_BELEG_DIR") is { Length: > 0 } d ? Directory.CreateDirectory(d).FullName : null;
        public static string Clean(string s)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\', '/');
            var user = Path.GetFileName(home);
            foreach (var form in new[] { home, home.Replace('\\', '/') }) s = s.Replace(form, form[..^user.Length] + "<user>", StringComparison.OrdinalIgnoreCase);
            return s.Replace(Environment.MachineName, "<pc>", StringComparison.OrdinalIgnoreCase);
        }
        public void Line(string s) => _sb.Append(Clean(s)).Append('\n');
        public Cli.Result Run(string exe, IReadOnlyList<string> args)
        {
            Line($"$ {Path.GetFileName(exe)} {string.Join(' ', args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))}");
            var r = Cli.Run(exe, args, null, 120000, null, Encoding.UTF8);
            Line($"Exit {r.Exit}"); if (r.Out.Trim().Length > 0) Line(r.Out.Trim()); if (r.Err.Trim().Length > 0) Line("[stderr] " + r.Err.Trim());
            return r;
        }
        public void Dispose() { if (_dir is not null) File.WriteAllText(Path.Combine(_dir, name + ".log"), _sb.ToString(), new UTF8Encoding(false)); }
    }

    SicherStand ZipStand(Log log)
    {
        var q = Directory.CreateDirectory(Path.Combine(_root, "Quelle Fotos")).FullName; var z = Directory.CreateDirectory(Path.Combine(_root, "Ziel USB")).FullName;
        void Schreibe(string rel, string text) { var f = Path.Combine(q, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text, new UTF8Encoding(false)); File.SetLastWriteTimeUtc(f, T0); }
        Schreibe(Path.Combine("Urlaub", "Strand äöü.txt"), "Sand und Meer");
        Schreibe("Liste.csv", "a;b\n1;2");
        Schreibe(Path.Combine("Größere Datei", "Zahlen.txt"), string.Join("\n", Enumerable.Range(0, 20000)));
        var a = new SicherAuftrag { Id = "s1", Name = "Fotos", Quellen = [q], Ziel = z, Format = SicherFormat.Zip };
        var e = Sicherung.Sichern(Principal.LocalOwner, a, null, Jetzt, null);
        Assert.True(e.Vollstaendig); Assert.Equal(3, e.Dateien);
        log.Line($"Stand {e.Stand.Name}: {e.Dateien} Dateien, {new FileInfo(e.Stand.Pfad).Length} Bytes, SHA-256 {Sha(e.Stand.Pfad)}");
        return e.Stand;
    }

    /// <summary>Jede Datei der Inhaltsliste muss im entpackten Ordner mit derselben SHA-256 liegen, dazu die Inhaltsliste selbst.</summary>
    static void GleichWieInhaltsliste(SicherStand st, string aus, Log log)
    {
        SicherManifest m; using (var l = new Sicherung.Leser(st, null)) m = l.Manifest;
        Assert.True(File.Exists(Path.Combine(aus, Sicherung.ManifestName)), "manifest.json fehlt nach dem Entpacken");
        foreach (var d in m.Dateien)
        {
            var f = Path.Combine(aus, "daten", d.Q.ToString(System.Globalization.CultureInfo.InvariantCulture), d.Pfad.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(f), "fehlt nach dem Entpacken: " + d.Pfad);
            Assert.Equal(d.Sha256, Sha(f));
            log.Line($"ok {d.Pfad}: SHA-256 {d.Sha256} wie in der Inhaltsliste");
        }
    }

    [Fact(DisplayName = "T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit tar.exe (Windows) gelistet und entpackt – Umlaute erhalten, jede Datei hat die SHA-256 der Inhaltsliste")]
    public void Zip_mit_tar()
    {
        var tar = Need(Cli.Find(Path.Combine(Environment.SystemDirectory, "tar.exe")), "tar.exe (Windows)");
        using var log = new Log("zip-tar");
        var st = ZipStand(log);
        var liste = log.Run(tar, ["-tf", st.Pfad]);
        Assert.Equal(0, liste.Exit);
        Assert.Contains("daten/1/Liste.csv", liste.Out); // die Konsolenausgabe von tar ist nicht UTF-8 – die Umlaute prüft das Entpacken unten (Dateiname im Dateisystem)
        Assert.Equal(4, liste.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Count(z => !z.EndsWith('/')));
        var aus = Directory.CreateDirectory(Path.Combine(_root, "aus-tar")).FullName;
        Assert.Equal(0, log.Run(tar, ["-xf", st.Pfad, "-C", aus]).Exit);
        GleichWieInhaltsliste(st, aus, log);
    }

    [Fact(DisplayName = "T-0821c STUDIO-BACKUP-01 Fremdformat: ZIP-Stand mit 7-Zip geprüft („7z t“ ohne Fehler) und entpackt – jede Datei hat die SHA-256 der Inhaltsliste")]
    public void Zip_mit_7zip()
    {
        var sieben = Need(new[] { Cli.Find("7z"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "7-Zip", "7z.exe") }.FirstOrDefault(p => p is not null && File.Exists(p)), "7-Zip");
        using var log = new Log("zip-7zip");
        var st = ZipStand(log);
        var t = log.Run(sieben, ["t", st.Pfad]);
        Assert.Equal(0, t.Exit); Assert.Contains("Everything is Ok", t.Out);
        var aus = Directory.CreateDirectory(Path.Combine(_root, "aus-7z")).FullName;
        Assert.Equal(0, log.Run(sieben, ["x", st.Pfad, "-o" + aus, "-y"]).Exit);
        GleichWieInhaltsliste(st, aus, log);
    }

    static List<string[]> Csv(string text)
    {
        using var p = new TextFieldParser(new StringReader(text.TrimStart('﻿'))) { TextFieldType = FieldType.Delimited, HasFieldsEnclosedInQuotes = true };
        p.SetDelimiters(";");
        var rows = new List<string[]>();
        while (!p.EndOfData) rows.Add(p.ReadFields() ?? []);
        return rows;
    }

    [Fact(DisplayName = "T-0821c STUDIO-FILESYNC-01 Fremdformat: Vorschau und Protokoll als CSV – ein fremder strenger Parser (TextFieldParser) liest gleich viele Spalten je Zeile, Semikolon und Anführungszeichen im Namen bleiben erhalten, Formeln entschärft")]
    public void Csv_mit_fremdem_parser()
    {
        using var log = new Log("csv-parser");
        var l = Directory.CreateDirectory(Path.Combine(_root, "Links")).FullName; var r = Directory.CreateDirectory(Path.Combine(_root, "Rechts")).FullName;
        File.WriteAllText(Path.Combine(l, "Rechnung; Mai, Jürgen.txt"), "neu");
        File.WriteAllText(Path.Combine(l, "=SUMME(A1).txt"), "formel");
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var p = new AbgleichPaar { Id = "p1", Name = "Test; \"Paar\"", Links = l, Rechts = r, Art = AbgleichArt.Spiegeln };
        var plan = Abgleich.Vergleichen(p, null, korb, Jetzt);
        var csv = Abgleich.PlanCsv(plan);
        log.Line("Vorschau-CSV:"); log.Line(csv);
        var rows = Csv(csv);
        Assert.True(rows.Count >= 3, "Kopf und zwei Zeilen erwartet");
        Assert.All(rows, z => Assert.Equal(rows[0].Length, z.Length));
        Assert.Contains(rows, z => z.Any(c => c.Contains("Rechnung; Mai, Jürgen.txt", StringComparison.Ordinal)));
        Assert.DoesNotContain(rows.SelectMany(z => z), c => c.StartsWith('='));
        var e = Abgleich.Ausfuehren(Principal.LocalOwner, plan, korb, null);
        var b = new AbgleichBuch(); b.Paare.Add(p); Abgleich.Protokollieren(b, Abgleich.Eintrag(p, e, Jetzt));
        var prot = Abgleich.ProtokollCsv(b);
        log.Line("Protokoll-CSV:"); log.Line(prot);
        var pr = Csv(prot);
        Assert.Equal(2, pr.Count); Assert.Equal(pr[0].Length, pr[1].Length);
        Assert.Contains(pr[1], c => c == "Test; \"Paar\"");
        Assert.Equal("2026-12-06T12:00:00Z", pr[1][0]); // Zeit in UTC …
        Assert.Matches(@"^06\.12\.2026 \d\d:00 \(UTC[+−]\d\d:\d\d\)$", pr[1][1]); // … und in Ortszeit mit Abstand zu UTC
    }
}
