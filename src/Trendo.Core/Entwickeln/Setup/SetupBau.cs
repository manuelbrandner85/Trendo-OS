using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace Trendo.Core.Entwickeln.Setup;

/// <summary>Das fertige Setup in einem Arbeitsordner. Nichts davon ist installiert.</summary>
public sealed record IbFertig(string Stand, string Setup, string Paket, string[] Update, string Kontrolle, List<(string Name, long Groesse, string Sha)> Summen);

/// <summary>T-0825a STUDIO-INSTALLER-01: baut Setup (vpk), portables ZIP und Inno-Setup-Projekt. Das Programm der Person wird dabei nie gestartet.</summary>
public static class SetupBau
{
    public const string StarterEnde = "-Start.exe";
    public static string? Fehlt() => !OperatingSystem.IsWindows() ? "Ein Windows-Setup baut Trendo nur unter Windows. Das portable ZIP und das Inno-Setup-Projekt gehen trotzdem." : Cli.Find("vpk") is null ? "Für das Setup fehlt das kostenlose Werkzeug vpk. Gib in der Eingabeaufforderung „dotnet tool install -g vpk“ ein und starte Trendo neu. Portables ZIP und Inno-Setup-Projekt gehen ohne." : null;
    static string? Csc => new[] { "Framework64", "Framework" }.Select(f => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Microsoft.NET", f, "v4.0.30319", "csc.exe")).FirstOrDefault(File.Exists);

    /// <summary>Wirft mit dem ersten Grund, warum nicht gebaut wird. Liest dafür auch alle Dateien.</summary>
    public static void Bereit(IbBuch b, IbInventar inv, CancellationToken ct) { if (Setupbuch.Pruefen(b, inv).Concat(Setupbuch.Durchsuchen(b, inv, ct)).FirstOrDefault(x => x.Fehler) is { } f) throw new InvalidOperationException(f.Text); }

    // ---------------- Starter ----------------

    /// <summary>Velopack ruft das Hauptprogramm beim Installieren, Aktualisieren und Entfernen kurz mit „--veloapp-…“ auf. Programme ohne Velopack würden dabei einfach aufgehen. Der Starter fängt das ab und startet sonst das Programm.</summary>
    static string StarterCode(IbBuch b, bool fenster) => $$"""
        using System;
        using System.ComponentModel;
        using System.Diagnostics;
        using System.IO;
        using System.Reflection;
        using System.Text;

        [assembly: AssemblyTitle({{EwText.CSharp(b.Name)}})]
        [assembly: AssemblyProduct({{EwText.CSharp(b.Name)}})]
        [assembly: AssemblyCompany({{EwText.CSharp(b.Herausgeber)}})]
        [assembly: AssemblyVersion({{EwText.CSharp(b.Version + ".0")}})]

        static class Starter
        {
            static string Maske(string a)
            {
                if (a.Length > 0 && a.IndexOfAny(new[] { ' ', '\t', '\n', '\v', '"' }) < 0) return a;
                var s = new StringBuilder("\""); var strich = 0;
                foreach (var c in a) { if (c == '\\') { strich++; continue; } s.Append('\\', c == '"' ? strich * 2 + 1 : strich).Append(c); strich = 0; }
                return s.Append('\\', strich * 2).Append('"').ToString();
            }

            [STAThread]
            static int Main(string[] args)
            {
                if (args.Length > 0 && args[0].StartsWith("--veloapp-", StringComparison.Ordinal)) return 0;
                var alle = new StringBuilder(); foreach (var a in args) alle.Append(alle.Length > 0 ? " " : "").Append(Maske(a));
                var p = new ProcessStartInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, {{EwText.CSharp(b.Haupt.Replace('/', '\\'))}}), alle.ToString()) { UseShellExecute = false };
                try { return Los(p); }
                catch (Win32Exception e)
                {
                    if (e.NativeErrorCode == 740) { p.UseShellExecute = true; try { return Los(p); } catch (Win32Exception) { return 1; } }
                    {{(fenster ? "System.Windows.Forms.MessageBox.Show(\"Das Programm ließ sich nicht starten: \" + e.Message);" : "Console.Error.WriteLine(\"Das Programm ließ sich nicht starten: \" + e.Message);")}}
                    return 1;
                }
            }

            static int Los(ProcessStartInfo p)
            {
                using (var x = Process.Start(p)) { {{(fenster ? "return 0;" : "x.WaitForExit(); return x.ExitCode;")}} }
            }
        }
        """;
    public static async Task Uebersetzen(string code, string ziel, bool fenster, string? symbol, CancellationToken ct)
    {
        var csc = Csc ?? throw new InvalidOperationException("In diesem Windows fehlt das .NET Framework 4. Ohne es baut Trendo kein Setup für Programme ohne Velopack. Nimm das portable ZIP."); var o = Path.GetDirectoryName(ziel)!; var q = ziel + ".cs"; await File.WriteAllTextAsync(q, code, new UTF8Encoding(true), ct).ConfigureAwait(false);
        try
        {
            var a = new List<string> { "/noconfig", "/nologo", "/utf8output", "/codepage:65001", "/optimize+", "/debug-", "/platform:anycpu", "/r:System.dll", "/target:" + (fenster ? "winexe" : "exe"), "/out:" + ziel }; if (fenster) a.AddRange(["/r:System.Windows.Forms.dll", "/r:System.Drawing.dll"]); if (symbol is not null) a.Add("/win32icon:" + symbol); a.Add(q);
            var r = await EwProzess.Lauf(csc, a, o, TimeSpan.FromMinutes(2), ct).ConfigureAwait(false); if (!r.Ok) throw new InvalidOperationException("Der Starter ließ sich nicht bauen: " + (r.Alles.Length > 600 ? r.Alles[..600] : r.Alles));
        }
        finally { File.Delete(q); }
    }
    public static Task Starter(IbBuch b, bool fenster, string ziel, string? symbol, CancellationToken ct) => Uebersetzen(StarterCode(b, fenster), ziel, fenster, symbol, ct);

    // ---------------- Setup ----------------

    static List<(string Rel, string Von)> Plan(IbBuch b, IbInventar inv) => [.. inv.Dabei.Select(d => (d.Rel, Path.Combine(b.Ordner, d.Rel.Replace('/', Path.DirectorySeparatorChar))))];
    static string Sha(string f) { using var s = File.OpenRead(f); return Convert.ToHexStringLower(SHA256.HashData(s)); }
    static async Task<string?> SymbolDatei(IbBuch b, string ordner, CancellationToken ct) { if (b.Symbol.Length == 0) return null; var f = Path.Combine(ordner, "symbol.ico"); await File.WriteAllBytesAsync(f, Convert.FromBase64String(b.Symbol), ct).ConfigureAwait(false); return f; }
    static bool HatLizenz(IbBuch b, IbInventar inv) => b.Lizenz.Trim().Length > 0 && inv.Dabei.All(d => !d.Rel.Equals("LIZENZ.txt", StringComparison.OrdinalIgnoreCase));

    /// <summary>Kopiert die ausgewählten Dateien in den Arbeitsordner, baut mit vpk und vergleicht danach jede Datei im Paket mit dem Original.</summary>
    public static async Task<IbFertig> Bauen(IbBuch b, string ordner, CancellationToken ct)
    {
        if (Fehlt() is { } f) throw new InvalidOperationException(f); var inv = Setupbuch.Einlesen(b); Bereit(b, inv, ct); if (Directory.Exists(ordner)) Directory.Delete(ordner, true); var rein = Directory.CreateDirectory(Path.Combine(ordner, "rein")).FullName; var aus = Path.Combine(ordner, "aus"); var symbol = await SymbolDatei(b, ordner, ct).ConfigureAwait(false); var soll = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (rel, von) in Plan(b, inv)) { ct.ThrowIfCancellationRequested(); var z = Path.Combine(rein, rel.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(z)!); File.Copy(von, z); File.SetAttributes(z, FileAttributes.Normal); soll[rel] = Sha(z); }
        if (Setupbuch.Einlesen(b).Stand != inv.Stand) throw new InvalidOperationException("Im Programmordner hat sich während des Bauens etwas geändert. Bau das Setup noch einmal."); // geprüft ist nur der alte Stand
        if (HatLizenz(b, inv)) { var l = Path.Combine(rein, "LIZENZ.txt"); await File.WriteAllTextAsync(l, b.Lizenz.ReplaceLineEndings("\r\n"), new UTF8Encoding(true), ct).ConfigureAwait(false); soll["LIZENZ.txt"] = Sha(l); }
        var direkt = inv.Velopack && !b.Haupt.Contains('/'); var haupt = b.Haupt; if (!direkt) { haupt = b.Kennung.Split('.')[^1] + StarterEnde; var s = Path.Combine(rein, haupt); await Starter(b, inv.Exe!.Fenster, s, symbol, ct).ConfigureAwait(false); soll[haupt] = Sha(s); }
        var a = new List<string> { "pack", "--legacyConsole", "--skip-updates", "--packId", b.Kennung, "--packVersion", b.Version, "--packDir", rein, "--mainExe=" + haupt, "--packTitle=" + Setupbuch.AnzeigeName(b), "--packAuthors=" + b.Herausgeber, /* mit „=“: Ein einzelnes „@datei“ würde vpk als Datei mit weiteren Befehlen lesen */ "--outputDir", aus, "--runtime", "win-" + inv.Exe!.Bauart, "--exclude", "^$", "--delta", "None", "--shortcuts", string.Join(",", new[] { b.Startmenue ? "StartMenuRoot" : "", b.Desktop ? "Desktop" : "" }.Where(x => x.Length > 0)) is { Length: > 0 } w ? w : "None" };
        if (symbol is not null) a.AddRange(["--icon", symbol]); if (!direkt) a.Add("--skipVeloAppCheck"); if (b.Neuerungen.Trim().Length > 0) { var n = Path.Combine(ordner, "neuerungen.md"); await File.WriteAllTextAsync(n, b.Neuerungen, new UTF8Encoding(false), ct).ConfigureAwait(false); a.AddRange(["--releaseNotes", n]); }
        var r = await EwProzess.Lauf(Cli.Find("vpk")!, a, ordner, TimeSpan.FromMinutes(15), ct).ConfigureAwait(false); if (r.ZeitUm) throw new InvalidOperationException("vpk hat zu lange gebraucht."); var dateien = Directory.Exists(aus) ? Directory.GetFiles(aus) : []; string D(string ende) => dateien.SingleOrDefault(x => x.EndsWith(ende, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException(r.Alles.Contains("verify VelopackApp", StringComparison.Ordinal) ? "Velopack liegt bei, wird im Programm aber nicht aufgerufen. Ruf am Anfang von Main „VelopackApp.Build().Run()“ auf." : "vpk meldet einen Fehler: " + (r.Alles.Split('\n').FirstOrDefault(z => z.Contains("FTL") || z.Contains("ERR")) ?? r.Alles[..Math.Min(400, r.Alles.Length)]).Trim());
        if (!r.Ok) D("//"); var setup = D("-Setup.exe"); var paket = D("-full.nupkg"); Kontrolle(paket, setup, soll); Directory.Delete(rein, true);
        return new(inv.Stand, setup, paket, [.. dateien.Where(x => Path.GetFileName(x) is "RELEASES" || x.EndsWith(".json", StringComparison.Ordinal) || x == paket)], $"{(soll.Count == 1 ? "1 Datei" : soll.Count + " Dateien")} im Setup, alle stimmen mit dem Original überein.{(direkt ? "" : " Ein kleiner Starter ist dabei, weil das Programm Velopack nicht kennt.")}", [.. new[] { setup, paket }.Select(x => (Path.GetFileName(x), new FileInfo(x).Length, Sha(x)))]);
    }
    /// <summary>Jede Datei im Paket ist gleich dem Original, nichts fehlt, nichts Fremdes ist dabei, und genau dieses Paket steckt im Setup.</summary>
    static void Kontrolle(string paket, string setup, Dictionary<string, string> soll)
    {
        var da = new HashSet<string>(StringComparer.OrdinalIgnoreCase); using (var z = ZipFile.OpenRead(paket)) foreach (var e in z.Entries.Where(e => e.FullName.StartsWith("lib/app/", StringComparison.Ordinal) && e.Name.Length > 0))
        {
            var n = Uri.UnescapeDataString(e.FullName["lib/app/".Length..]); var roh = e.FullName["lib/app/".Length..]; if (soll.ContainsKey(roh)) n = roh; if (!soll.TryGetValue(n, out var s)) { if (n is "Squirrel.exe" or "sq.version" || n.EndsWith("_ExecutionStub.exe", StringComparison.Ordinal)) continue; throw new InvalidOperationException($"Im Paket liegt eine unerwartete Datei: {n}"); }
            using var q = e.Open(); if (Convert.ToHexStringLower(SHA256.HashData(q)) != s) throw new InvalidOperationException($"„{n}“ ist im Paket anders als im Programmordner."); da.Add(n);
        }
        if (soll.Keys.FirstOrDefault(k => !da.Contains(k)) is { } f) throw new InvalidOperationException($"„{f}“ fehlt im Paket.");
        using var ps = File.OpenRead(paket); using var ss = File.OpenRead(setup); if (!Enthaelt(ss, ps)) throw new InvalidOperationException("Im Setup steckt nicht das gebaute Paket.");
    }
    static bool Enthaelt(FileStream gross, FileStream klein)
    {
        var kopf = new byte[(int)Math.Min(512, klein.Length)]; klein.ReadExactly(kopf); var soll = Convert.ToHexString(SHA256.HashData(Anfang(klein))); var b = new byte[4 << 20]; long basis = 0; var rest = 0; int n;
        while ((n = gross.Read(b, rest, b.Length - rest)) > 0)
        {
            var voll = rest + n; var ab = 0; int i; while ((i = b.AsSpan(ab, voll - ab).IndexOf(kopf)) >= 0) { var wo = basis + ab + i; if (wo + klein.Length <= gross.Length) { var merk = gross.Position; gross.Position = wo; using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var t = new byte[1 << 20]; var offen = klein.Length; while (offen > 0) { var m = gross.Read(t, 0, (int)Math.Min(t.Length, offen)); if (m == 0) break; h.AppendData(t, 0, m); offen -= m; } if (Convert.ToHexString(h.GetHashAndReset()) == soll) return true; gross.Position = merk; } ab += i + 1; }
            rest = Math.Min(kopf.Length - 1, voll); Buffer.BlockCopy(b, voll - rest, b, 0, rest); basis += voll - rest;
        }
        return false;
    }
    static FileStream Anfang(FileStream s) { s.Position = 0; return s; }

    // ---------------- Andere Ausgaben ----------------

    static byte[] T(string t, bool bom = true) => [.. bom ? Encoding.UTF8.Preamble : default, .. Encoding.UTF8.GetBytes(t.ReplaceLineEndings("\r\n"))];
    static byte[] Packen(string wurzel, IEnumerable<(string Name, Func<byte[]> Inhalt)> l, CancellationToken ct, bool summen)
    {
        using var m = new MemoryStream(); var s = new StringBuilder(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true))
        {
            void Rein(string n, byte[] b) { var e = z.CreateEntry(wurzel + "/" + n, CompressionLevel.Optimal); e.LastWriteTime = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); using var q = e.Open(); q.Write(b); }
            foreach (var (n, f) in l) { ct.ThrowIfCancellationRequested(); var b = f(); Rein(n, b); s.Append(Convert.ToHexStringLower(SHA256.HashData(b))).Append(" *").Append(n).Append('\n'); } if (summen) Rein("SHA256SUMS", Encoding.UTF8.GetBytes(s.ToString()));
        }
        return m.ToArray();
    }
    static string Ordnername(IbBuch b) => $"{EwText.Kennung(b.Name)}-{b.Version}";
    static IEnumerable<(string, Func<byte[]>)> Dateien(IbBuch b, IbInventar inv, string vor = "") => Plan(b, inv).Select(p => (vor + p.Rel, (Func<byte[]>)(() => File.ReadAllBytes(p.Von))));
    /// <summary>Entpacken und starten, ohne Installation. Mit Prüfsummen jeder Datei.</summary>
    public static byte[] Portabel(IbBuch b, CancellationToken ct) { var inv = Setupbuch.Einlesen(b); Bereit(b, inv, ct); return Packen(Ordnername(b), HatLizenz(b, inv) ? Dateien(b, inv).Append(("LIZENZ.txt", () => T(b.Lizenz))) : Dateien(b, inv), ct, true); }
    /// <summary>Was auf einen Webserver kommt, damit Programme mit Velopack sich selbst aktualisieren.</summary>
    public static byte[] Updates(IbBuch b, IbFertig f, CancellationToken ct) => Packen(Ordnername(b) + "-update", f.Update.Select(x => (Path.GetFileName(x), (Func<byte[]>)(() => File.ReadAllBytes(x)))), ct, true);
    public static byte[] InnoProjekt(IbBuch b, CancellationToken ct)
    {
        var inv = Setupbuch.Einlesen(b); Bereit(b, inv, ct); var l = new List<(string, Func<byte[]>)> { ("setup.iss", () => T(Inno(b, inv.Exe!.Bauart))), ("LIESMICH.txt", () => T("So entsteht das Setup:\n1. Inno Setup von jrsoftware.org installieren (kostenlos).\n2. setup.iss öffnen und „Kompilieren“ wählen.\nDas fertige Setup liegt danach im Ordner „fertig“.\n")) };
        if (b.Lizenz.Trim().Length > 0) l.Add(("lizenz.txt", () => T(b.Lizenz))); if (b.Symbol.Length > 0) l.Add(("symbol.ico", () => Convert.FromBase64String(b.Symbol))); return Packen(Ordnername(b) + "-inno", l.Concat(Dateien(b, inv, "programm/")), ct, false);
    }
    /// <summary>Text für Inno Setup: „{“ leitet dort Konstanten ein, „{#“ sogar Befehle beim Kompilieren.</summary>
    static string I(string t, bool zitat = false) { t = EwText.Heil(new string([.. t.Where(c => !char.IsControl(c))])); if (t.Contains("{#", StringComparison.Ordinal)) throw new InvalidOperationException("Die Zeichenfolge {# geht in Namen und Dateinamen nicht."); t = t.Replace("{", "{{").TrimEnd(' ', '\\'); /* „ \“ am Zeilenende verbindet in Inno Setup zwei Zeilen */ return zitat ? t.Replace("\"", "\"\"") : t; }
    static string Guid2(string kennung) { var h = SHA256.HashData(Encoding.UTF8.GetBytes("trendo-inno:" + kennung.ToLowerInvariant()))[..16]; h[7] = (byte)(h[7] & 0x0F | 0x80); h[8] = (byte)(h[8] & 0x3F | 0x80); return new Guid(h).ToString("D").ToUpperInvariant(); }
    public static string Inno(IbBuch b, string bauart)
    {
        var s = new StringBuilder(); void Z(string t) => s.Append(t).Append('\n'); var exe = I(b.Haupt.Replace('/', '\\'), true);
        Z("; Erzeugt mit Trendo. Die AppId muss in jeder Version gleich bleiben."); Z("[Setup]"); Z($"AppId={{{{{Guid2(b.Kennung)}}}"); Z($"AppName={I(b.Name)}"); Z($"AppVersion={b.Version}"); Z($"AppPublisher={I(b.Herausgeber)}"); if (b.Beschreibung.Length > 0) Z($"AppComments={I(b.Beschreibung)}"); Z($"DefaultDirName={{autopf}}\\{I(b.Name)}"); Z($"DefaultGroupName={I(b.Name)}"); Z("DisableProgramGroupPage=yes");
        Z(b.Alle ? "PrivilegesRequired=admin" : "PrivilegesRequired=lowest"); if (bauart != "x86") { var t = bauart == "arm64" ? "arm64" : "x64compatible"; Z($"ArchitecturesAllowed={t}"); Z($"ArchitecturesInstallIn64BitMode={t}"); } if (b.Lizenz.Trim().Length > 0) Z("LicenseFile=lizenz.txt"); if (b.Symbol.Length > 0) Z("SetupIconFile=symbol.ico"); Z($"UninstallDisplayIcon={{app}}\\{I(b.Haupt.Replace('/', '\\'))}"); Z("WizardStyle=modern"); Z("Compression=lzma2"); Z("SolidCompression=yes"); Z("OutputDir=fertig"); Z($"OutputBaseFilename={EwText.Kennung(b.Name)}-{b.Version}-setup");
        Z(""); Z("[Languages]"); Z("Name: \"de\"; MessagesFile: \"compiler:Languages\\German.isl\""); if (b.Desktop) { Z(""); Z("[Tasks]"); Z("Name: \"desktop\"; Description: \"{cm:CreateDesktopIcon}\""); }
        Z(""); Z("[Files]"); Z("Source: \"programm\\*\"; DestDir: \"{app}\"; Flags: ignoreversion recursesubdirs createallsubdirs"); if (b.Startmenue || b.Desktop) { Z(""); Z("[Icons]"); if (b.Startmenue) Z($"Name: \"{{autoprograms}}\\{I(b.Name, true)}\"; Filename: \"{{app}}\\{exe}\""); if (b.Desktop) Z($"Name: \"{{autodesktop}}\\{I(b.Name, true)}\"; Filename: \"{{app}}\\{exe}\"; Tasks: desktop"); }
        Z(""); Z("[Run]"); Z($"Filename: \"{{app}}\\{exe}\"; Description: \"{{cm:LaunchProgram,{I(b.Name, true).Replace("%", "%25").Replace(",", "%2c")}}}\"; Flags: nowait postinstall skipifsilent"); return s.ToString();
    }

    // ---------------- Beispiel ----------------

    /// <summary>Kleines Notizzettel-Programm mit Fenster, das sich sein Geschriebenes merkt. Damit lässt sich das Studio ohne eigenes Programm ausprobieren.</summary>
    public static async Task Beispiel(string ordner, string? symbol, CancellationToken ct)
    {
        Directory.CreateDirectory(ordner); await Uebersetzen("""
            using System;
            using System.Drawing;
            using System.IO;
            using System.Reflection;
            using System.Windows.Forms;

            [assembly: AssemblyTitle("Zettel")]
            [assembly: AssemblyProduct("Zettel")]
            [assembly: AssemblyCompany("Erika Muster")]
            [assembly: AssemblyVersion("1.2.0.0")]

            static class Zettel
            {
                [STAThread]
                static int Main(string[] args)
                {
                    if (args.Length > 0 && args[0] == "--version") return 12;
                    Application.EnableVisualStyles();
                    var datei = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zettel", "zettel.txt");
                    var text = new TextBox { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 12), AccessibleName = "Notiz", Text = File.Exists(datei) ? File.ReadAllText(datei) : "" };
                    var f = new Form { Text = "Zettel", Width = 420, Height = 360, StartPosition = FormStartPosition.CenterScreen };
                    f.Controls.Add(text);
                    f.FormClosing += (s, e) =>
                    {
                        try { Directory.CreateDirectory(Path.GetDirectoryName(datei)); File.WriteAllText(datei, text.Text); }
                        catch (Exception x) { if (!(x is IOException || x is UnauthorizedAccessException)) throw; e.Cancel = MessageBox.Show("Die Notiz ließ sich nicht speichern: " + x.Message + "\nTrotzdem schließen?", "Zettel", MessageBoxButtons.YesNo) == DialogResult.No; }
                    };
                    Application.Run(f);
                    return 0;
                }
            }
            """, Path.Combine(ordner, "Zettel.exe"), true, symbol, ct).ConfigureAwait(false); await File.WriteAllTextAsync(Path.Combine(ordner, "Hilfe.txt"), "Zettel merkt sich, was du schreibst.\r\n", ct).ConfigureAwait(false);
    }
}
