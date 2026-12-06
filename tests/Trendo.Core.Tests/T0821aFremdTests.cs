using System.Security.Cryptography;
using System.Text;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0821a: Fremdformat-Wege der drei Aufräum-Studios mit Programmen, die schon auf dem PC sind – nichts ersetzt.
/// LibreOffice Calc (aus der eigenen Kopie wie T-0776) liest den Speicher-Bericht, die Autostart-Liste und die Protokoll-Liste (CSV) – Spalten, Umlaute,
/// lange Pfade und entschärfte Formelzeichen kommen an; qpdf prüft den Speicher-Bericht (PDF). Alle Daten sind Testdaten (Testordner, Ersatz-Systeme).
/// Fehlt ein Programm, meldet der Test „übersprungen“ (BLOCKIERT). Rohlog mit SHA-256: Ordner aus <c>TRENDO_BELEG_DIR</c> (abgelegt unter <c>reports/T-0821a/fremd/</c>).</summary>
public class T0821a_Fremd(T0776_LoKopie loKopie, ITestOutputHelper output) : IClassFixture<T0776_LoKopie>
{
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 10, 0, 0, TimeSpan.FromHours(1));

    static string Need(string? path, string was) { if (path is null) Ueberspringen.Weil("BLOCKIERT – fehlt auf diesem PC: " + was); return path; }

    static string Work(string name)
    {
        var d = Path.Combine(TempDir.SystemTemp, "trendo-t0821a-fremd", name + "-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(d); return d;
    }

    static string Sha(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f))).ToLowerInvariant();

    /// <summary>Rohlog je Fall; Benutzerordner und Rechnername unkenntlich.</summary>
    sealed class Log(string name) : IDisposable
    {
        readonly StringBuilder _sb = new StringBuilder().Append($"# T-0821a Fremdformat {name} – {DateTime.Now:yyyy-MM-dd HH:mm:ss zzz}\n");
        readonly string _dir = Directory.CreateDirectory(Path.Combine(Environment.GetEnvironmentVariable("TRENDO_BELEG_DIR") is { Length: > 0 } d ? d : Path.Combine(TempDir.SystemTemp, "trendo-t0821a-beleg"), name)).FullName;
        public static string Clean(string s)
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\', '/');
            var user = Path.GetFileName(home);
            // T-0821k B1: auch die JSON-Schreibweise mit verdoppelten Backslashes (C:\\Users\\…)
            foreach (var form in new[] { home.Replace("\\", "\\\\"), home, home.Replace('\\', '/'), Uri.EscapeDataString(home) }) s = s.Replace(form, form[..^user.Length] + "<user>", StringComparison.OrdinalIgnoreCase);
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
        public void Dispose() => File.WriteAllText(Path.Combine(_dir, Path.GetFileName(_dir) + ".log"), Clean(_sb.ToString()), new UTF8Encoding(false));
    }

    /// <summary>LibreOffice ohne Fenster mit eigenem Profil, gestartet nur aus der Kopie; CSV einlesen (Semikolon, UTF-8) und als CSV wieder schreiben.</summary>
    string _letzte = "";

    string[][] LoCsv(Log b, string lo, string work, string file)
    {
        var outDir = Path.Combine(work, "lo-aus"); Directory.CreateDirectory(outDir);
        var args = new List<string> { "-env:UserInstallation=" + new Uri(Path.Combine(work, "lo-profil")).AbsoluteUri, "--headless", "--norestore", "--nolockcheck",
            "--infilter=CSV:59,34,76,1", "--convert-to", "csv:Text - txt - csv (StarCalc):59,34,76,1,,1031,false,true,false,false,false,-1", "--outdir", outDir, file };
        b.Line($"$ LibreOffice Calc öffnet {Path.GetFileName(file)} und schreibt das Blatt als CSV");
        b.Line($"  {Path.GetFileName(lo)} {string.Join(' ', args.Select(a => a.Contains(' ') ? $"\"{a}\"" : a))}");
        var run = loKopie.Run(lo, args); var r = run.Result;
        b.Line($"Exit {r.Exit}"); if (r.Out.Trim().Length > 0) b.Line(r.Out.Trim()); if (r.Err.Trim().Length > 0) b.Line("[stderr] " + r.Err.Trim());
        b.Line($"  eigene Prozesse ({run.Own.Count}): {string.Join("; ", run.Own)}");
        Assert.True(r.Ok, $"LibreOffice Exit {r.Exit}: {r.Err}");
        Assert.True(run.OwnOutside.Count == 0, "Ein eigener LibreOffice-Prozess lief nicht aus der Kopie: " + string.Join("; ", run.OwnOutside));
        var (status, bericht) = loKopie.EndCase(); b.Line($"Original: {status}. {bericht}"); output.WriteLine($"Original: {status}. {bericht}");
        var csv = Assert.Single(Directory.GetFiles(outDir, "*.csv"));
        _letzte = b.Keep(csv, "libreoffice-" + Path.GetFileName(file));
        // einfache CSV-Zerlegung mit Anführungszeichen (Felder enthalten Semikolons und Zeilenumbrüche nicht – Trendo ersetzt Umbrüche nicht, aber die Testdaten haben keine)
        return [.. File.ReadAllLines(csv, Encoding.UTF8).Select(Zerlege)];
    }

    static string[] Zerlege(string zeile)
    {
        var felder = new List<string>(); var sb = new StringBuilder(); var inQ = false;
        for (var i = 0; i < zeile.Length; i++)
        {
            var c = zeile[i];
            if (inQ) { if (c == '"' && i + 1 < zeile.Length && zeile[i + 1] == '"') { sb.Append('"'); i++; } else if (c == '"') inQ = false; else sb.Append(c); }
            else if (c == '"') inQ = true;
            else if (c == ';') { felder.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        felder.Add(sb.ToString());
        return [.. felder];
    }

    sealed class Ersatz : IAutostartSystem
    {
        public IReadOnlyList<AutostartRoh> Lesen() =>
        [
            new(Autostart.QHkcuRun, "Chat Müller", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "\"C:\\Programme\\Chat Müller\\chat.exe\" /min", @"C:\Programme\Chat Müller\chat.exe", null, true),
            new(Autostart.QHklmRun, "=HYPERLINK(\"x\")", @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Alt\weg.exe", @"C:\Alt\weg.exe", null, true),
        ];
        public SignatureInfo Signatur(string datei) => new(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => datei.Contains("Müller", StringComparison.Ordinal);
        public byte[]? Freigabe(string bereich, string name) => null;
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) => throw new InvalidOperationException("Fremdformat-Test ändert nichts");
    }

    /// <summary>Speicher-Bericht aus einem echten Testordner (große Datei, Duplikate, Umlaute, langer Pfad).</summary>
    static SpeicherBuch SpeicherBeispiel(string work)
    {
        var o = Path.Combine(work, "Übung ÄÖÜ"); var tief = Directory.CreateDirectory(Path.Combine(o, "Unterordner " + new string('y', 150))).FullName;
        File.WriteAllBytes(Path.Combine(o, "Installationsdatei Grafiktreiber Müller.exe"), new byte[3 * 1024 * 1024]);
        var inhalt = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("Rechnung März ", 20000)));
        File.WriteAllBytes(Path.Combine(o, "Rechnung März.pdf"), inhalt); File.WriteAllBytes(Path.Combine(tief, "Rechnung März (1).pdf"), inhalt);
        File.WriteAllBytes(Path.Combine(o, "=SUMME(A1).txt"), new byte[10]); // Formelzeichen im Dateinamen
        var b = new SpeicherBuch(); b.Einstellungen.GrossMb = 1;
        Speicher.Einlesen(b, o, Jetzt);
        return b;
    }

    [Fact(DisplayName = "T-0821a echt: Speicher-Bericht, Autostart-Liste und Protokoll-Liste (CSV) öffnen in LibreOffice Calc – Spalten, Umlaute, lange Pfade kommen an, Formelzeichen bleiben Text")]
    public void Listen_csv_in_LibreOffice()
    {
        var lo = loKopie.Exe(Need(NeedsFactAttribute.Tool("libreoffice"), "LibreOffice (soffice)"));
        var work = Work("listen");
        using var b = new Log("libreoffice-listen-csv");

        loKopie.BeginCase();
        var sb = SpeicherBeispiel(Path.Combine(work, "daten"));
        var s = Path.Combine(work, "Speicher-Bericht.csv"); File.WriteAllText(s, Speicher.Csv(sb), new UTF8Encoding(true)); b.Keep(s, "trendo-speicher-bericht.csv");
        var sr = LoCsv(b, lo, Path.Combine(work, "s"), s);
        b.Line("Calc Speicher-Bericht Kopf: " + string.Join(" | ", sr[0]));
        Assert.Equal("Bereich", sr[0][0]); Assert.Equal(7, sr[0].Length);
        Assert.Contains(sr, r => r[0] == "Große Datei" && r[1].EndsWith("Installationsdatei Grafiktreiber Müller.exe", StringComparison.Ordinal) && r[2] == (3 * 1024 * 1024).ToString());
        Assert.Equal(2, sr.Count(r => r[0] == "Duplikat"));
        Assert.Contains(sr, r => r[0] == "Duplikat" && r[1].Contains(new string('y', 150), StringComparison.Ordinal));
        Assert.All(sr.Skip(1), r => Assert.Equal(7, r.Length));

        loKopie.BeginCase();
        var ab = new AutostartBuch(); Autostart.Einlesen(ab, new Ersatz(), Jetzt);
        var a = Path.Combine(work, "Autostart-Liste.csv"); File.WriteAllText(a, Autostart.Csv(ab), new UTF8Encoding(true)); b.Keep(a, "trendo-autostart.csv");
        var ar = LoCsv(b, lo, Path.Combine(work, "a"), a);
        b.Line("Calc Autostart Kopf: " + string.Join(" | ", ar[0]));
        Assert.Contains(ar, r => r.Contains("Chat Müller"));
        var formel = Assert.Single(ar, r => r.Any(c => c.Contains("HYPERLINK", StringComparison.Ordinal)));
        Assert.Contains(formel, c => c.StartsWith("'=HYPERLINK", StringComparison.Ordinal)); // Trendos Entschärfung bleibt erhalten, Calc rechnet nichts aus
        b.Line("Formelzeile kommt als Text an: " + string.Join(" | ", formel));

        loKopie.BeginCase();
        var ev = new List<Ereignis>
        {
            new() { Protokoll = "System", Zeit = SysZeit.Iso(Jetzt.AddDays(-1)), Ebene = 1, Quelle = "Microsoft-Windows-Kernel-Power", Id = 41, Text = "Das System wurde neu gestartet, ohne dass es zuvor ordnungsgemäß heruntergefahren wurde.", Datensatz = 1 },
            new() { Protokoll = "Application", Zeit = SysZeit.Iso(Jetzt.AddHours(-3)), Ebene = 2, Quelle = "Application Error", Id = 1000, Text = "Name der fehlerhaften Anwendung: spiel.exe; Größe ÄÖÜ", Datensatz = 2 },
        };
        var e = Path.Combine(work, "Protokolle.csv"); File.WriteAllText(e, Ereignisse.Csv(ev), new UTF8Encoding(true)); b.Keep(e, "trendo-protokolle.csv");
        var er = LoCsv(b, lo, Path.Combine(work, "e"), e);
        b.Line("Calc Protokolle Kopf: " + string.Join(" | ", er[0]));
        Assert.Equal(3, er.Length);
        Assert.Contains(er, r => r.Contains("41") && r.Contains("Microsoft-Windows-Kernel-Power"));
        Assert.Contains(er, r => r.Any(c => c.Contains("spiel.exe; Größe ÄÖÜ", StringComparison.Ordinal))); // Semikolon im Text bleibt in einer Zelle
        Assert.Contains(er, r => r.Any(c => c.Contains("+01:00", StringComparison.Ordinal))); // Zeit mit Zeitzone
        // und zurück: Trendo liest die von Calc geschriebene CSV wieder ein
        var zurueck = new EreignisBuch();
        var calcCsv = _letzte; // die von Calc geschriebene Datei (Kopie im Belegordner)
        Assert.Equal(2, Ereignisse.DateiEinlesen(zurueck, calcCsv, new KeineQuelle(), Jetzt));
        Assert.Contains(zurueck.Eintraege, x => x.Id == 1000 && x.Quelle == "Application Error");
        b.Line("Trendo liest die CSV aus Calc wieder ein: 2 Einträge.");
        b.Line("ERGEBNIS: BESTANDEN");
    }

    sealed class KeineQuelle : IEreignisQuelle
    {
        public IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max) => throw new InvalidOperationException("nicht im Test");
        public IReadOnlyList<Ereignis> AusDatei(string evtx, int max) => throw new InvalidOperationException("nicht im Test");
        public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel) => throw new InvalidOperationException("nicht im Test");
    }

    [Fact(DisplayName = "T-0821a echt: Speicher-Bericht als PDF – qpdf prüft die Struktur ohne Fehler")]
    public void Pdf_qpdf()
    {
        var qpdf = Need(NeedsFactAttribute.Tool("qpdf"), "qpdf");
        var work = Work("pdf");
        using var b = new Log("qpdf-pdf");
        // T-0821k B1: Der Bericht wird als Beleg abgelegt – darum vor der Erzeugung die echten Pfade (Benutzerordner, Rechnername) ersetzen.
        // Die PDF-Ströme sind komprimiert; ein Text-Grep sieht dort nichts, also prüft der Test die entpackten Ströme selbst.
        var sb = Anonym(SpeicherBeispiel(Path.Combine(work, "daten")));
        var f = Path.Combine(work, "speicher-bericht.pdf"); Speicher.Pdf(sb, f);
        var nutzer = Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\', '/'));
        var stroeme = PdfStroeme(File.ReadAllBytes(f));
        Assert.NotEmpty(stroeme);
        Assert.DoesNotContain(stroeme, s => s.Contains("Users\\\\" + nutzer, StringComparison.OrdinalIgnoreCase) || s.Contains("Users\\" + nutzer, StringComparison.OrdinalIgnoreCase)
            || s.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase));
        Assert.Contains(stroeme, s => s.Contains("<user>", StringComparison.Ordinal));
        b.Keep(f);
        var r = b.Run("qpdf prüft " + Path.GetFileName(f), qpdf, ["--check", f]);
        var warnings = (r.Out + "\n" + r.Err).Split('\n').Where(l => l.Contains("WARNING", StringComparison.Ordinal)).ToList();
        var onlyFlate = r.Exit == 3 && warnings.Count > 0 && warnings.All(l => l.Contains("input stream is complete but output may still be valid", StringComparison.Ordinal));
        if (onlyFlate) b.Line($"qpdf: gültig, {warnings.Count} Warnung(en) „Flate-Strom ohne Abschluss“ (PDFsharp) – keine Fehler.");
        Assert.True(r.Exit == 0 || onlyFlate, $"qpdf {Path.GetFileName(f)}: Exit {r.Exit} {r.Out} {r.Err}");
        b.Line("ERGEBNIS: BESTANDEN");
    }

    /// <summary>T-0821k B1: Speicher-Bericht mit ersetzten Benutzer- und Rechnernamen (JSON-Rundweg durch <see cref="Log.Clean"/>), damit der Beleg nichts Persönliches enthält.</summary>
    static SpeicherBuch Anonym(SpeicherBuch b) =>
        System.Text.Json.JsonSerializer.Deserialize<SpeicherBuch>(Log.Clean(System.Text.Json.JsonSerializer.Serialize(b))) ?? throw new InvalidOperationException("Rundweg ergab nichts");

    /// <summary>Alle Flate-Ströme eines PDFs entpackt (Latin-1). PDFsharp schreibt Ströme ohne Abschlussprüfsumme – gelesen wird, was der Strom hergibt.</summary>
    static List<string> PdfStroeme(byte[] pdf)
    {
        var text = Encoding.Latin1.GetString(pdf); var liste = new List<string>(); var pos = 0;
        while ((pos = text.IndexOf("stream", pos, StringComparison.Ordinal)) >= 0)
        {
            var start = pos + 6; if (start < text.Length && text[start] == '\r') start++; if (start < text.Length && text[start] == '\n') start++; else { pos = start; continue; }
            var ende = text.IndexOf("endstream", start, StringComparison.Ordinal); if (ende < 0) break;
            pos = ende + 9;
            if (ende - start < 3 || pdf[start] != 0x78) continue; // kein zlib-Kopf
            using var ein = new MemoryStream(pdf, start + 2, ende - start - 2);
            using var z = new System.IO.Compression.DeflateStream(ein, System.IO.Compression.CompressionMode.Decompress);
            using var aus = new MemoryStream(); var puffer = new byte[8192];
            try { int n; while ((n = z.Read(puffer, 0, puffer.Length)) > 0) aus.Write(puffer, 0, n); }
            catch (InvalidDataException) { /* Strom ohne sauberes Ende (PDFsharp): das bis hier Entpackte reicht für die Suche */ }
            liste.Add(Encoding.Latin1.GetString(aus.ToArray()));
        }
        return liste;
    }
}
