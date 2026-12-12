using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Trendo.Core.Business;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0820a: Fremdformat-Wege der drei Geld-Studios mit Programmen, die schon auf dem PC sind – nichts ersetzt.
/// LibreOffice Calc (aus der eigenen Kopie wie T-0776) öffnet Trendos Kalkulation (XLSX mit Formeln) und rechnet selbst nach, liest Mahnliste und Belegliste (CSV);
/// qpdf prüft die drei PDF-Ausgaben (Struktur), der DATEV-Buchungsstapel wird streng zerlegt (Kopf, Spalten, Beträge, Windows-1252).
/// Fehlt ein Programm, meldet der Test „übersprungen“ (BLOCKIERT). Rohlog mit SHA-256: Ordner aus <c>TRENDO_BELEG_DIR</c> (abgelegt unter <c>reports/T-0820a/fremd/</c>).</summary>
public class T0820a_Fremd(T0776_LoKopie loKopie, ITestOutputHelper output) : IClassFixture<T0776_LoKopie>
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    static readonly DateOnly Heute = new(2026, 11, 20);

    static string Need(string? path, string was) { if (path is null) Ueberspringen.Weil("BLOCKIERT – fehlt auf diesem PC: " + was); return path; }

    static string Work(string name)
    {
        var d = Path.Combine(TempDir.SystemTemp, "trendo-t0820a-fremd", name + "-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(d); return d;
    }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();

    /// <summary>Rohlog je Fall; Benutzerordner und Rechnername unkenntlich.</summary>
    sealed class Log(string name) : IDisposable
    {
        readonly StringBuilder _sb = new StringBuilder().Append($"# T-0820a Fremdformat {name} – {DateTime.Now:yyyy-MM-dd HH:mm:ss zzz}\n");
        readonly string _dir = Directory.CreateDirectory(Path.Combine(Environment.GetEnvironmentVariable("TRENDO_BELEG_DIR") is { Length: > 0 } d ? d : Path.Combine(TempDir.SystemTemp, "trendo-t0820a-beleg"), name)).FullName;
        public static string Clean(string s)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\', '/');
            var user = Path.GetFileName(home);
            foreach (var form in new[] { home, home.Replace('\\', '/'), Uri.EscapeDataString(home) }) s = s.Replace(form, form[..^user.Length] + "<user>", StringComparison.OrdinalIgnoreCase);
            return s.Replace(Environment.MachineName, "<pc>", StringComparison.OrdinalIgnoreCase);
        }
        public void Line(string s) => _sb.Append(Clean(s)).Append('\n');
        public string Keep(string file, string? as_ = null)
        {
            var to = Path.Combine(_dir, as_ ?? Path.GetFileName(file)); File.Copy(file, to, true);
            Line($"Datei {Path.GetFileName(to)}: {new FileInfo(to).Length} Bytes, SHA-256 {Sha(to)}"); return to;
        }
        public Cli.Result Run(string label, string exe, IReadOnlyList<string> args)
        {
            Line($"$ {label}"); Line($"  {Path.GetFileName(exe)} {string.Join(' ', args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))}");
            var r = Cli.Run(exe, args, null, 120000, null, Encoding.UTF8);
            Line($"Exit {r.Exit}"); if (r.Out.Trim().Length > 0) Line(r.Out.Trim()); if (r.Err.Trim().Length > 0) Line("[stderr] " + r.Err.Trim());
            return r;
        }
        public void Dispose() => File.WriteAllText(Path.Combine(_dir, Path.GetFileName(_dir) + ".log"), _sb.ToString(), new UTF8Encoding(false));
    }

    /// <summary>LibreOffice ohne Fenster mit eigenem Profil, gestartet nur aus der Kopie; alle Blätter als CSV (Semikolon, UTF-8, je Blatt eine Datei).</summary>
    List<string> LoCsv(Log b, string lo, string work, string file)
    {
        var outDir = Path.Combine(work, "lo-aus-" + Path.GetExtension(file).TrimStart('.')); Directory.CreateDirectory(outDir);
        var args = new List<string> { "-env:UserInstallation=" + new Uri(Path.Combine(work, "lo-profil")).AbsoluteUri, "--headless", "--norestore", "--nolockcheck" };
        if (Path.GetExtension(file) == ".csv") args.Add("--infilter=CSV:59,34,76,1");
        args.AddRange(["--convert-to", "csv:Text - txt - csv (StarCalc):59,34,76,1,,1031,false,true,false,false,false,-1", "--outdir", outDir, file]);
        b.Line($"$ LibreOffice öffnet {Path.GetFileName(file)} und schreibt jedes Blatt als CSV");
        b.Line($"  {Path.GetFileName(lo)} {string.Join(' ', args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))}");
        var run = loKopie.Run(lo, args); var r = run.Result;
        b.Line($"Exit {r.Exit}"); if (r.Out.Trim().Length > 0) b.Line(r.Out.Trim()); if (r.Err.Trim().Length > 0) b.Line("[stderr] " + r.Err.Trim());
        b.Line($"  eigene Prozesse ({run.Own.Count}): {string.Join("; ", run.Own)}");
        Assert.True(r.Ok, $"LibreOffice Exit {r.Exit}: {r.Err}");
        Assert.True(run.OwnOutside.Count == 0, "Ein eigener LibreOffice-Prozess lief nicht aus der Kopie: " + string.Join("; ", run.OwnOutside));
        var (status, bericht) = loKopie.EndCase(); b.Line($"Original: {status}. {bericht}"); output.WriteLine($"Original: {status}. {bericht}");
        return [.. Directory.GetFiles(outDir, "*.csv").OrderBy(f => f, StringComparer.Ordinal)];
    }

    static string[][] Rows(string csv) => [.. File.ReadAllLines(csv, Encoding.UTF8).Select(l => l.Split(';').Select(c => c.Trim('"')).ToArray())];

    [Fact(DisplayName = "T-0820a echt: Preise – Trendos Kalkulation (XLSX mit Formeln) öffnet in LibreOffice Calc; Calc rechnet Selbstkosten, Listenpreis und Gewinnschwelle je Variante selbst nach")]
    public void Kalkulation_xlsx_in_LibreOffice()
    {
        var lo = loKopie.Exe(Need(NeedsFactAttribute.Tool("libreoffice"), "LibreOffice (soffice)")); loKopie.BeginCase();
        var work = Work("preise");
        using var b = new Log("libreoffice-kalkulation-xlsx");
        b.Line(loKopie.Note); // T-0826e: wie T-0776 – Kopie mit Dateizahl, übersprungenen Sperrdateien und verschwundenen Dateien im Beleg
        var buch = Kalkulation.Lesen(Kalkulation.Beispiel());
        var x = Path.Combine(work, "Kalkulation Holztisch.xlsx"); Kalkulation.Xlsx(buch, x); b.Keep(x, "trendo-kalkulation.xlsx");
        var sheets = LoCsv(b, lo, work, x);
        foreach (var s in sheets) b.Keep(s, "libreoffice-" + Path.GetFileName(s));
        Assert.Equal(buch.Varianten.Count + 1, sheets.Count); // je Variante ein Blatt, dazu „Vergleich“
        for (var i = 0; i < buch.Varianten.Count; i++)
        {
            var v = buch.Varianten[i]; var e = Kalkulation.Vorwaerts(v);
            var rows = Rows(sheets.Single(f => Path.GetFileNameWithoutExtension(f).EndsWith("-" + v.Name, StringComparison.Ordinal) || Path.GetFileNameWithoutExtension(f).EndsWith(v.Name, StringComparison.Ordinal)));
            decimal Wert(int zeile) => decimal.Parse(rows[zeile][2].Replace("€", "").Replace(" ", "").Trim(), NumberStyles.Number, De);
            b.Line($"Calc „{v.Name}“: {rows[14][0]} {rows[14][2]}, {rows[21][0]} {rows[21][2]}, {rows[23][0]} {rows[23][2]}, {rows[27][0]} {rows[27][2]}");
            Assert.DoesNotContain(rows, r => r.Any(c => c.StartsWith("#NAME", StringComparison.Ordinal) || c.StartsWith("Fehler:", StringComparison.Ordinal) || c.StartsWith("Err:", StringComparison.Ordinal))); // keine Formelfehler, auch nicht in Beschriftungen
            Assert.Equal("= Selbstkosten", rows[14][0]);
            Assert.Equal(e.Selbstkosten, Math.Round(Wert(14), 2));
            Assert.Equal(e.ListeNetto, Math.Round(Wert(21), 2));
            Assert.Equal(e.Brutto, Math.Round(Wert(23), 2));
            Assert.Equal(Kalkulation.Gewinnschwelle(v).Menge!.Value, Math.Round(Wert(27), 0));
        }
        b.Line("ERGEBNIS: BESTANDEN");
    }

    [Fact(DisplayName = "T-0820a echt: Mahnliste und Belegliste (CSV) öffnen in LibreOffice Calc – Spalten, Umlaute und Beträge kommen an")]
    public void Listen_csv_in_LibreOffice()
    {
        var lo = loKopie.Exe(Need(NeedsFactAttribute.Tool("libreoffice"), "LibreOffice (soffice)")); loKopie.BeginCase();
        var work = Work("listen");
        using var b = new Log("libreoffice-listen-csv");
        b.Line(loKopie.Note); // T-0826e: wie T-0776 – Kopie mit Dateizahl, übersprungenen Sperrdateien und verschwundenen Dateien im Beleg
        var mb = Mahnwesen.Lesen(Mahnwesen.Beispiel(Heute)); Mahnwesen.Mahnlauf(mb, Heute);
        var m = Path.Combine(work, "Mahnliste.csv"); File.WriteAllText(m, Mahnwesen.ListeCsv(mb, Heute), new UTF8Encoding(true)); b.Keep(m, "trendo-mahnliste.csv");
        var mr = Rows(Assert.Single(LoCsv(b, lo, work, m)));
        b.Line("Calc Mahnliste Kopf: " + string.Join(" | ", mr[0]));
        Assert.Equal(mb.Faelle.Count + 1, mr.Length);
        Assert.Contains(mr, r => r.Contains("Muster & Partner")); Assert.Contains(mr, r => r.Contains("Max Mustermann"));
        Assert.Contains(mr, r => r.Any(c => c.Contains("Zahlungserinnerung") || c.Contains("Mahnung")));
        loKopie.BeginCase();
        var sb = Spesen.Lesen(Spesen.Beispiel(Heute));
        var s = Path.Combine(work, "Belegliste.csv"); File.WriteAllText(s, Spesen.Csv(sb), new UTF8Encoding(true)); b.Keep(s, "trendo-belegliste.csv");
        var work2 = Path.Combine(work, "zwei"); Directory.CreateDirectory(work2);
        var sr = Rows(Assert.Single(LoCsv(b, lo, work2, s)));
        b.Line("Calc Belegliste Kopf: " + string.Join(" | ", sr[0]));
        Assert.Contains(sr, r => r.Contains("Hotel am Markt")); Assert.Contains(sr, r => r.Any(c => c.Contains("Übernachtung")));
        b.Line("ERGEBNIS: BESTANDEN");
    }

    [Fact(DisplayName = "T-0820a echt: Mahnschreiben, Spesenabrechnung und Kalkulation als PDF – qpdf prüft die Struktur ohne Fehler")]
    public void Pdf_qpdf()
    {
        var qpdf = Need(NeedsFactAttribute.Tool("qpdf"), "qpdf");
        var work = Work("pdf");
        using var b = new Log("qpdf-pdf");
        var mb = Mahnwesen.Lesen(Mahnwesen.Beispiel(Heute)); var lauf = Mahnwesen.Mahnlauf(mb, Heute);
        var m = Path.Combine(work, "mahnung.pdf"); Mahnwesen.Pdf(mb, lauf[0].Fall, lauf[0].Eintrag, m);
        var s = Path.Combine(work, "spesen.pdf"); Spesen.Pdf(Spesen.Lesen(Spesen.Beispiel(Heute)), s);
        var k = Path.Combine(work, "kalkulation.pdf"); Kalkulation.Pdf(Kalkulation.Lesen(Kalkulation.Beispiel()), k);
        foreach (var f in new[] { m, s, k })
        {
            b.Keep(f);
            var r = b.Run("qpdf prüft " + Path.GetFileName(f), qpdf, ["--check", f]);
            // wie BueroEchtlauf: Exit 3 ist nur mit der bekannten PDFsharp-Warnung zu Flate-Strömen erlaubt („input stream is complete but output may still be valid“)
            var warnings = (r.Out + "\n" + r.Err).Split('\n').Where(l => l.Contains("WARNING", StringComparison.Ordinal)).ToList();
            var onlyFlate = r.Exit == 3 && warnings.Count > 0 && warnings.All(l => l.Contains("input stream is complete but output may still be valid", StringComparison.Ordinal));
            if (onlyFlate) b.Line($"qpdf: gültig, {warnings.Count} Warnung(en) „Flate-Strom ohne Abschluss“ (PDFsharp) – keine Fehler.");
            Assert.True(r.Exit == 0 || onlyFlate, $"qpdf {Path.GetFileName(f)}: Exit {r.Exit} {r.Out} {r.Err}");
        }
        b.Line("ERGEBNIS: BESTANDEN");
    }

    [Fact(DisplayName = "T-0820a: DATEV-Buchungsstapel der Spesen streng zerlegt – EXTF-Kopf 700/21, gleiche Spaltenzahl je Zeile, Beträge ohne Vorzeichen mit S/H, Summe stimmt, Windows-1252")]
    public void Datev_streng()
    {
        var work = Work("datev");
        using var b = new Log("datev-zerlegt");
        var sb = Spesen.Lesen(Spesen.Beispiel(Heute));
        var bu = Spesen.Buchungen(sb);
        var f = Datev.Schreiben(bu, 2026, new DatevKonten(), work); b.Keep(f);
        var bytes = File.ReadAllBytes(f);
        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, "DATEV erwartet kein UTF-8-BOM");
        var text = Encoding.Latin1.GetString(bytes);
        var lines = text.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        static List<string> Split(string line)
        {
            var res = new List<string>(); var sbf = new StringBuilder(); var q = false;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (q) { if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sbf.Append('"'); i++; } else if (c == '"') q = false; else sbf.Append(c); }
                else if (c == '"') q = true; else if (c == ';') { res.Add(sbf.ToString()); sbf.Clear(); } else sbf.Append(c);
            }
            res.Add(sbf.ToString()); return res;
        }
        var kopf = Split(lines[0]);
        b.Line("Kopf: " + string.Join(" | ", kopf.Take(12)));
        Assert.Equal(["EXTF", "700", "21", "Buchungsstapel"], kopf.Take(4));
        var spalten = Split(lines[1]);
        Assert.Equal(Datev.Spalten.Length, spalten.Count); Assert.Equal("Umsatz (ohne Soll/Haben-Kz)", spalten[0]);
        var daten = lines.Skip(2).Select(Split).ToList();
        Assert.Equal(bu.Count, daten.Count);
        decimal summe = 0;
        foreach (var z in daten)
        {
            Assert.Equal(spalten.Count, z.Count);
            Assert.Matches(@"^\d+,\d{2}$", z[0]); Assert.Contains(z[1], new[] { "S", "H" });
            Assert.Matches(@"^\d{4}$", z[9]); // Belegdatum TTMM
            summe += decimal.Parse(z[0], De);
        }
        b.Line($"{daten.Count} Buchungen, Summe {summe.ToString("N2", De)} €");
        Assert.Equal(bu.Sum(e => Math.Abs(e.Amount)), summe);
        Assert.Contains(daten, z => z[13].Contains("Übernachtung") || z[13].Contains("Hotel")); // Buchungstext mit Umlaut in Windows-1252
        b.Line("ERGEBNIS: BESTANDEN");
    }
}
