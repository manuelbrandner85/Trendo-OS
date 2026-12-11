using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Shell;
using Trendo.Core.Sys;

namespace Trendo.Core.Sys.Aufraeumen;

// ===================== T-0821a „Speicher aufräumen“ (STUDIO-DISKCLEAN-01, Etappe 0.9.139 „System“) =====================
// Clean-Room nach der Arbeitsweise von WinDirStat, TreeSize und WizTree (Belegung als Baum und Kacheln, größte Dateien, Duplikate per Größe und Hash)
// und der Windows-Speicheroptimierung (Temp-Dateien, Download-Altlasten, Papierkorb). Kein fremder Code.
// Lesen ist frei. Geändert wird nur nach Plan → Vorschau → „Ja“: jede Datei wandert in den Papierkorb (nie endgültig, ohne Papierkorb passiert nichts)
// und lässt sich zurückholen. Systemordner, Programmordner, Laufwerkswurzeln und Trendos eigene Ordner sind gesperrt. Nur ein Erwachsenen-Profil ändert etwas.
// Abgrenzung: Die Platzkarte im Task-Manager („Leistung anzeigen“ → Speicher) bleibt die schnelle Ansicht; dieses Studio ist der Aufräum-Arbeitsplatz
// mit Plan, Bericht und Rückweg. Doppelte Fotos sortiert weiter „Fotos verwalten“.

public sealed class SpeicherEinstellungen
{
    /// <summary>Ab dieser Größe gilt eine Datei als „groß“ (MB).</summary>
    public int GrossMb { get; set; } = 100;
    /// <summary>So lange unverändert gilt eine Datei als „alt“ (Tage); sie muss mindestens <see cref="AltMinMb"/> groß sein.</summary>
    public int AltTage { get; set; } = 730;
    public int AltMinMb { get; set; } = 10;
    /// <summary>Downloads, die so lange liegen und Installations- oder Archivdateien sind, gelten als Altlast (Tage).</summary>
    public int DownloadTage { get; set; } = 90;
    /// <summary>Temporäre Dateien, die so lange nicht mehr geändert wurden (Tage).</summary>
    public int TempTage { get; set; } = 7;
    /// <summary>Duplikate erst ab dieser Größe (KB) – kleine Dateien lohnen den Aufwand nicht.</summary>
    public int DoppeltMinKb { get; set; } = 100;
}

public sealed class SpeicherKnoten
{
    public string Pfad { get; set; } = "";
    public string Eltern { get; set; } = "";
    public string Name { get; set; } = "";
    public long Bytes { get; set; }
    public int Dateien { get; set; }
    public bool Ordner { get; set; }
}

public sealed class SpeicherDatei
{
    public string Pfad { get; set; } = "";
    public long Bytes { get; set; }
    /// <summary>Letzte Änderung, ISO 8601 mit Zeitzone.</summary>
    public string Geaendert { get; set; } = "";
    public bool Ordner { get; set; }
}

public sealed class DoppelGruppe
{
    public long Bytes { get; set; }
    public string Hash { get; set; } = "";
    public List<string> Dateien { get; set; } = [];
}

public sealed class AufraeumKategorie
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Hinweis { get; set; } = "";
    public long Bytes { get; set; }
    public int Anzahl { get; set; }
    /// <summary>Nur anzeigen (Papierkorb): Trendo leert ihn nicht – das macht die Person im Papierkorb selbst.</summary>
    public bool NurAnzeigen { get; set; }
    public List<SpeicherDatei> Eintraege { get; set; } = [];
}

public sealed class PlanEintrag
{
    public string Id { get; set; } = "";
    public string Pfad { get; set; } = "";
    public long Bytes { get; set; }
    /// <summary>Stand beim Planen (Änderungszeit, ISO mit Zeitzone) – ändert sich die Datei bis zum „Ja“, wird sie übersprungen.</summary>
    public string Stand { get; set; } = "";
    public string Grund { get; set; } = "";
    /// <summary>geplant · papierkorb · zurueck · uebersprungen · fehler</summary>
    public string Status { get; set; } = "geplant";
    /// <summary>Lage im Papierkorb (für „Zurückholen“).</summary>
    public string Ort { get; set; } = "";
    public string Zeit { get; set; } = "";
    public string Meldung { get; set; } = "";
    public bool Ordner { get; set; }
}

public sealed class SpeicherBuch
{
    public int Version { get; set; } = 1;
    public string Ordner { get; set; } = "";
    public string Gescannt { get; set; } = "";
    public long Gesamt { get; set; }
    public int Dateien { get; set; }
    public int Unlesbar { get; set; }
    public List<SpeicherKnoten> Baum { get; set; } = [];
    public List<SpeicherDatei> Gross { get; set; } = [];
    public List<SpeicherDatei> Alt { get; set; } = [];
    public List<DoppelGruppe> Doppelt { get; set; } = [];
    public List<AufraeumKategorie> Kategorien { get; set; } = [];
    public List<PlanEintrag> Plan { get; set; } = [];
    public SpeicherEinstellungen Einstellungen { get; set; } = new();
    public List<string> Protokoll { get; set; } = [];
}

/// <summary>Papierkorb-Stand (nur lesen).</summary>
public sealed record PapierkorbStand(long Bytes, long Anzahl);

/// <summary>Systemschicht „Orte“: was Trendo lesen darf und was gesperrt ist. Echt: <see cref="Windows"/>; Tests bauen eigene Orte in einem Testordner.</summary>
public sealed record SpeicherOrte(string? Temp, string? Downloads, IReadOnlyList<string> Gesperrt, Func<PapierkorbStand?> Papierkorb, IReadOnlyList<string> Laufwerke)
{
    /// <summary>Die echten Orte dieses PCs (nur gelesen). <paramref name="trendoOrdner"/>: Trendos eigene Ordner, die nie aufgeräumt werden.</summary>
    public static SpeicherOrte Windows(IEnumerable<string> trendoOrdner, Func<PapierkorbStand?> papierkorb)
    {
        string F(Environment.SpecialFolder f) => Environment.GetFolderPath(f);
        var local = F(Environment.SpecialFolder.LocalApplicationData);
        var gesperrt = new List<string> { F(Environment.SpecialFolder.Windows), F(Environment.SpecialFolder.ProgramFiles), F(Environment.SpecialFolder.ProgramFilesX86),
            F(Environment.SpecialFolder.CommonApplicationData), F(Environment.SpecialFolder.System), F(Environment.SpecialFolder.SystemX86) };
        if (local.Length > 0) { gesperrt.Add(Path.Combine(local, "Programs")); gesperrt.Add(Path.Combine(local, "Microsoft")); }
        gesperrt.AddRange(trendoOrdner);
        var home = F(Environment.SpecialFolder.UserProfile);
        var laufwerke = new List<string>();
        foreach (var d in DriveInfo.GetDrives())
        {
            try { if (d.IsReady && d.DriveType is DriveType.Fixed or DriveType.Removable) laufwerke.Add(d.RootDirectory.FullName); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Laufwerk nicht bereit – wird nicht angeboten */ }
        }
        return new(Path.GetTempPath(), home.Length > 0 ? Path.Combine(home, "Downloads") : null, [.. gesperrt.Where(g => g.Length > 0)], papierkorb, laufwerke);
    }
}

public sealed record ScanFortschritt(int Dateien, string Text);
public sealed record AusfuehrErgebnis(int Verschoben, long Bytes, int Uebersprungen, int Fehler, IReadOnlyList<string> Meldungen);

public static class Speicher
{
    public static JsonObject Neu() => BizJson.To(new SpeicherBuch());
    public static SpeicherBuch Lesen(JsonObject d) => BizJson.From<SpeicherBuch>(d);
    public static JsonObject Json(SpeicherBuch b) => BizJson.To(b);

    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Größe in Alltagsform („1,4 GB“).</summary>
    public static string Groesse(long b)
    {
        string[] e = ["Bytes", "KB", "MB", "GB", "TB"]; double v = b; var i = 0;
        while (v >= 1024 && i < e.Length - 1) { v /= 1024; i++; }
        return i == 0 ? $"{b.ToString("N0", De)} Bytes" : v.ToString(v < 10 ? "0.0" : "0", De) + " " + e[i];
    }

    static readonly string[] AltlastEndungen = [".exe", ".msi", ".msix", ".msixbundle", ".appx", ".zip", ".7z", ".rar", ".iso", ".img", ".tmp", ".crdownload", ".part", ".partial"];
    static readonly string[] Abgebrochen = [".crdownload", ".part", ".partial"];

    // ---------------- Sperren ----------------

    /// <summary>Wie <see cref="Unter"/>, aber ohne Ausnahme bei Pfaden, die sich nicht auflösen lassen (dann zählt nur der genaue Vergleich).</summary>
    static bool SicherUnter(string pfad, string ordner)
    {
        try { return Unter(pfad, ordner); }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return pfad.Equals(ordner, StringComparison.OrdinalIgnoreCase); }
    }

    static bool Unter(string pfad, string ordner)
    {
        var o = Path.TrimEndingDirectorySeparator(Path.GetFullPath(ordner));
        var p = Path.TrimEndingDirectorySeparator(Path.GetFullPath(pfad));
        return p.Equals(o, StringComparison.OrdinalIgnoreCase) || p.StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Warum dieser Pfad nicht aufgeräumt werden darf – oder null. Gesperrt: Netz-, Geräte- und unvollständige Pfade (<see cref="SichererPfad"/>),
    /// Laufwerkswurzeln, System- und Programmordner, Trendos eigene Ordner, Papierkorb- und Systemverwaltungsordner, Dateien mit Systemmerkmal,
    /// Verknüpfungen auf Ordner (Junctions) und der Benutzerordner selbst.
    /// T-0821a (Sicherheitsprüfung): gesperrt ist auch jeder Ordner, in dem ein geschützter Ordner oder der Benutzerordner liegt (sonst ginge „C:\Users“ oder der
    /// Elternordner von „Programme“), und der Weg wird über Verknüpfungen (Junction/Symlink) hinweg aufgelöst – geprüft wird auch der echte Ort.</summary>
    public static string? Gesperrt(string pfad, SpeicherOrte orte) => Gesperrt(pfad, orte, aufgeloest: false);

    static string? Gesperrt(string pfad, SpeicherOrte orte, bool aufgeloest)
    {
        if (SichererPfad.Grund(pfad, null, out var voll) is { } g) return g;
        var wurzel = Path.GetPathRoot(voll) ?? "";
        if (Path.TrimEndingDirectorySeparator(voll).Equals(Path.TrimEndingDirectorySeparator(wurzel), StringComparison.OrdinalIgnoreCase)) return "Ein ganzes Laufwerk räumt Trendo nicht auf.";
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (home.Length > 0 && Path.TrimEndingDirectorySeparator(voll).Equals(Path.TrimEndingDirectorySeparator(home), StringComparison.OrdinalIgnoreCase)) return "Den ganzen Benutzerordner räumt Trendo nicht auf.";
        if (home.Length > 0 && Unter(home, voll)) return "Darin liegt der Benutzerordner – so weit oben räumt Trendo nicht auf.";
        foreach (var o in orte.Gesperrt)
        {
            if (Unter(voll, o)) return $"Liegt in einem geschützten Ordner ({Path.GetFileName(Path.TrimEndingDirectorySeparator(o))}) – System- und Programmordner räumt Trendo nicht auf.";
            if (Unter(o, voll)) return $"Darin liegt einer der geschützten Ordner ({Path.GetFileName(Path.TrimEndingDirectorySeparator(o))}) – so weit oben räumt Trendo nicht auf.";
        }
        foreach (var teil in voll.Split(Path.DirectorySeparatorChar))
            if (teil.Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase) || teil.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) || teil.Equals("$WINDOWS.~BT", StringComparison.OrdinalIgnoreCase))
                return "Das ist ein Verwaltungsordner von Windows.";
        try
        {
            if (File.Exists(voll) || Directory.Exists(voll))
            {
                var a = File.GetAttributes(voll);
                if (a.HasFlag(FileAttributes.System)) return "Die Datei ist als Systemdatei markiert.";
                if (a.HasFlag(FileAttributes.ReparsePoint)) return "Das ist eine Verknüpfung auf einen anderen Ort (Junction/Symlink) – Trendo folgt ihr nicht.";
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "Die Datei lässt sich nicht lesen: " + e.Message; }
        // Liegt ein Ordner auf dem Weg als Verknüpfung woanders? Dann gilt die Sperrliste auch für den echten Ort.
        if (aufgeloest) return null;
        if (EchterOrt(voll) is not { } echt) return "Ein Ordner auf dem Weg ist eine Verknüpfung, deren Ziel sich nicht bestimmen lässt – Trendo folgt ihr nicht.";
        if (!echt.Equals(voll, StringComparison.OrdinalIgnoreCase) && Gesperrt(echt, orte, aufgeloest: true) is { } g2) return "Über eine Verknüpfung (Junction/Symlink): " + g2;
        return null;
    }

    /// <summary>T-0821a Befund 10: der echte Endpfad vom System (GetFinalPathNameByHandle auf dem tiefsten vorhandenen Elternordner, über
    /// <see cref="DataLocation.FinalPath"/>) – löst Junctions, Symlinks, Ketten daraus und Kurznamen so auf, wie Windows selbst sie öffnet.
    /// Das Element selbst wird nicht geöffnet (sein Merkmal ReparsePoint prüft <see cref="Gesperrt(string, SpeicherOrte)"/>). null, wenn das System
    /// den Weg nicht auflösen kann – dann wird abgelehnt.</summary>
    static string? EchterOrt(string voll)
    {
        var eltern = Path.GetDirectoryName(voll);
        if (eltern is null) return voll;
        try { return DataLocation.FinalPath(eltern) is { } fin ? Path.Combine(fin, Path.GetFileName(voll)) : null; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
    }

    // ---------------- Einlesen ----------------

    /// <summary>Ordner einlesen (Hintergrund, abbrechbar, folgt keinen Verknüpfungen): Baum der Belegung, große und alte Dateien, Duplikate.
    /// Nicht lesbare Ordner werden gezählt, nicht still übergangen. Liefert den Baum zusätzlich als <see cref="DiskMap.Node"/> für die Kachelansicht.</summary>
    public static DiskMap.Node Einlesen(SpeicherBuch b, string ordner, DateTimeOffset jetzt, IProgress<ScanFortschritt>? fortschritt = null, CancellationToken ct = default)
    {
        if (SichererPfad.Grund(ordner, null, out var voll) is { } g) throw new ArgumentException(g);
        if (!Directory.Exists(voll)) throw new DirectoryNotFoundException($"Den Ordner „{voll}“ gibt es nicht.");
        var e = b.Einstellungen;
        var dateien = new List<(string Pfad, long Bytes, DateTimeOffset Zeit)>();
        var unlesbar = 0;
        var top = new DiskMap.Node(voll, Path.GetFileName(Path.TrimEndingDirectorySeparator(voll)) is { Length: > 0 } n ? n : voll, true);
        void Walk(DiskMap.Node node, int tiefe)
        {
            ct.ThrowIfCancellationRequested();
            List<FileSystemInfo> items;
            try { items = new DirectoryInfo(node.Path).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = false, AttributesToSkip = FileAttributes.ReparsePoint | FileAttributes.Offline }).ToList(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException) { unlesbar++; return; }
            foreach (var i in items)
            {
                if (i is FileInfo f)
                {
                    long len; DateTimeOffset t;
                    try { len = f.Length; t = new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { unlesbar++; continue; }
                    node.Bytes += len; node.Files++;
                    if (tiefe < 8) node.Children.Add(new DiskMap.Node(f.FullName, f.Name, false) { Bytes = len, Files = 1, Parent = node });
                    dateien.Add((f.FullName, len, t));
                    if (dateien.Count % 2000 == 0) fortschritt?.Report(new(dateien.Count, $"{dateien.Count:N0} Dateien gelesen …"));
                }
                else if (i is DirectoryInfo d)
                {
                    var c = new DiskMap.Node(d.FullName, d.Name, true) { Parent = node };
                    Walk(c, tiefe + 1);
                    node.Bytes += c.Bytes; node.Files += c.Files;
                    if (tiefe < 8) node.Children.Add(c);
                }
            }
            node.Children.Sort((x, y) => y.Bytes.CompareTo(x.Bytes));
        }
        Walk(top, 0);
        b.Ordner = voll; b.Gescannt = SysZeit.Iso(jetzt); b.Gesamt = top.Bytes; b.Dateien = top.Files; b.Unlesbar = unlesbar;
        // Baum für das Dokument: drei Ebenen, je Ordner die 40 größten Einträge
        b.Baum = [];
        void Flach(DiskMap.Node n, int tiefe)
        {
            if (tiefe > 3) return;
            foreach (var c in n.Children.Take(40))
            {
                b.Baum.Add(new SpeicherKnoten { Pfad = c.Path, Eltern = n.Path, Name = c.Name, Bytes = c.Bytes, Dateien = c.Files, Ordner = c.IsDir });
                if (c.IsDir) Flach(c, tiefe + 1);
            }
        }
        Flach(top, 1);
        long grossAb = e.GrossMb * 1024L * 1024L, altMin = e.AltMinMb * 1024L * 1024L;
        var altVor = jetzt.AddDays(-e.AltTage);
        b.Gross = [.. dateien.Where(x => x.Bytes >= grossAb).OrderByDescending(x => x.Bytes).Take(200).Select(x => new SpeicherDatei { Pfad = x.Pfad, Bytes = x.Bytes, Geaendert = SysZeit.Iso(x.Zeit) })];
        b.Alt = [.. dateien.Where(x => x.Bytes >= altMin && x.Zeit < altVor).OrderByDescending(x => x.Bytes).Take(200).Select(x => new SpeicherDatei { Pfad = x.Pfad, Bytes = x.Bytes, Geaendert = SysZeit.Iso(x.Zeit) })];
        fortschritt?.Report(new(dateien.Count, "Suche doppelte Dateien …"));
        b.Doppelt = Duplikate(dateien.Select(x => (x.Pfad, x.Bytes)), e.DoppeltMinKb * 1024L, ct);
        b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | Eingelesen: {voll} – {Groesse(b.Gesamt)} in {b.Dateien:N0} Dateien" + (unlesbar > 0 ? $", {unlesbar} nicht lesbar" : ""));
        fortschritt?.Report(new(dateien.Count, "Fertig."));
        return top;
    }

    /// <summary>Doppelte Dateien: erst nach Größe gruppieren, dann die ersten 64 KB vergleichen, dann SHA-256 über die ganze Datei.
    /// Nicht lesbare Dateien fallen heraus (kein Raten).</summary>
    public static List<DoppelGruppe> Duplikate(IEnumerable<(string Pfad, long Bytes)> dateien, long minBytes, CancellationToken ct = default)
    {
        var res = new List<DoppelGruppe>();
        foreach (var gr in dateien.Where(d => d.Bytes >= Math.Max(1, minBytes)).GroupBy(d => d.Bytes).Where(g => g.Count() > 1))
        {
            ct.ThrowIfCancellationRequested();
            var anfang = new Dictionary<string, List<string>>();
            foreach (var (pfad, _) in gr) if (Hash(pfad, 64 * 1024) is { } h) (anfang.TryGetValue(h, out var l) ? l : anfang[h] = []).Add(pfad);
            foreach (var kandidaten in anfang.Values.Where(l => l.Count > 1))
            {
                var voll = new Dictionary<string, List<string>>();
                foreach (var pfad in kandidaten) { ct.ThrowIfCancellationRequested(); if (Hash(pfad, long.MaxValue) is { } h) (voll.TryGetValue(h, out var l) ? l : voll[h] = []).Add(pfad); }
                foreach (var (h, l) in voll.Where(x => x.Value.Count > 1))
                    res.Add(new DoppelGruppe { Bytes = gr.Key, Hash = h, Dateien = [.. l.Order(StringComparer.OrdinalIgnoreCase)] });
            }
        }
        return [.. res.OrderByDescending(g => g.Bytes * (g.Dateien.Count - 1)).Take(300)];
    }

    /// <summary>SHA-256 der ersten <paramref name="max"/> Bytes (bzw. der ganzen Datei); null, wenn die Datei nicht lesbar ist.</summary>
    public static string? Hash(string pfad, long max)
    {
        try
        {
            using var s = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16, FileOptions.SequentialScan);
            if (max >= s.Length) return Convert.ToHexStringLower(SHA256.HashData(s));
            var buf = new byte[max]; var n = s.ReadAtLeast(buf, buf.Length, throwOnEndOfStream: false);
            return Convert.ToHexStringLower(SHA256.HashData(buf.AsSpan(0, n)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Sichere Aufräum-Kategorien lesen: Temp des Nutzers (älter als <see cref="SpeicherEinstellungen.TempTage"/>, ohne Trendos eigene laufende Ordner),
    /// Download-Altlasten (Installations-, Archiv- und abgebrochene Downloads) und den Papierkorb (nur Anzeige).</summary>
    public static void KategorienLesen(SpeicherBuch b, SpeicherOrte orte, DateTimeOffset jetzt)
    {
        var e = b.Einstellungen; var list = new List<AufraeumKategorie>();
        AufraeumKategorie Aus(string id, string name, string hinweis, string? ordner, Func<FileSystemInfo, DateTimeOffset, bool> passt)
        {
            var k = new AufraeumKategorie { Id = id, Name = name, Hinweis = hinweis };
            if (ordner is null || !Directory.Exists(ordner)) { k.Hinweis = "Ordner nicht gefunden – nichts zu tun."; return k; }
            IEnumerable<FileSystemInfo> items;
            try { items = new DirectoryInfo(ordner).EnumerateFileSystemInfos("*", new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }).ToList(); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { k.Hinweis = "Ordner nicht lesbar: " + ex.Message; return k; }
            foreach (var i in items)
            {
                if (Gesperrt(i.FullName, orte) is not null) continue;
                var (bytes, neueste) = GroesseUndZeit(i);
                if (!passt(i, neueste)) continue;
                k.Eintraege.Add(new SpeicherDatei { Pfad = i.FullName, Bytes = bytes, Geaendert = SysZeit.Iso(neueste), Ordner = i is DirectoryInfo });
                k.Bytes += bytes; k.Anzahl++;
            }
            k.Eintraege = [.. k.Eintraege.OrderByDescending(x => x.Bytes).Take(500)];
            return k;
        }
        var tempVor = jetzt.AddDays(-e.TempTage);
        list.Add(Aus("temp", "Temporäre Dateien", $"Älter als {e.TempTage} Tage. Was ein Programm gerade nutzt, lässt Windows nicht verschieben – das wird übersprungen.", orte.Temp,
            (i, t) => t < tempVor && !i.Name.StartsWith("trendo", StringComparison.OrdinalIgnoreCase) && !i.Name.Equals("claude", StringComparison.OrdinalIgnoreCase)));
        var dlVor = jetzt.AddDays(-e.DownloadTage);
        list.Add(Aus("downloads", "Download-Altlasten", $"Installations- und Archivdateien älter als {e.DownloadTage} Tage, abgebrochene Downloads älter als einen Tag. Fotos und Dokumente bleiben.", orte.Downloads,
            (i, t) => i is FileInfo && (Abgebrochen.Contains(i.Extension.ToLowerInvariant()) ? t < jetzt.AddDays(-1) : AltlastEndungen.Contains(i.Extension.ToLowerInvariant()) && t < dlVor)));
        var pk = new AufraeumKategorie { Id = "papierkorb", Name = "Papierkorb", NurAnzeigen = true };
        try
        {
            if (orte.Papierkorb() is { } s) { pk.Bytes = s.Bytes; pk.Anzahl = (int)Math.Min(int.MaxValue, s.Anzahl); pk.Hinweis = "Nur Anzeige: Trendo leert den Papierkorb nicht. Leeren kannst du ihn selbst (Rechtsklick auf den Papierkorb)."; }
            else pk.Hinweis = "Der Stand des Papierkorbs ließ sich nicht lesen.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { pk.Hinweis = "Der Stand des Papierkorbs ließ sich nicht lesen: " + ex.Message; }
        list.Add(pk);
        b.Kategorien = list;
        b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | Kategorien gelesen: " + string.Join(", ", list.Select(k => $"{k.Name} {Groesse(k.Bytes)}")));
    }

    static (long Bytes, DateTimeOffset Neueste) GroesseUndZeit(FileSystemInfo i)
    {
        try
        {
            if (i is FileInfo f) return (f.Length, new DateTimeOffset(f.LastWriteTimeUtc, TimeSpan.Zero));
            long sum = 0; var neu = new DateTimeOffset(i.LastWriteTimeUtc, TimeSpan.Zero);
            foreach (var x in new DirectoryInfo(i.FullName).EnumerateFiles("*", new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint }))
            { sum += x.Length; var t = new DateTimeOffset(x.LastWriteTimeUtc, TimeSpan.Zero); if (t > neu) neu = t; }
            return (sum, neu);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return (0, DateTimeOffset.MaxValue); } // unlesbar → gilt als neu, wird nicht vorgeschlagen
    }

    // ---------------- Plan ----------------

    /// <summary>Eintrag in den Aufräum-Plan. Gesperrte, fehlende oder doppelte Einträge werden mit verständlichem Satz abgelehnt. Ändert nichts auf der Platte.</summary>
    public static PlanEintrag Planen(SpeicherBuch b, string pfad, string grund, SpeicherOrte orte)
    {
        if (Gesperrt(pfad, orte) is { } g) throw new ArgumentException($"„{Path.GetFileName(pfad)}“: {g}");
        var voll = Path.GetFullPath(pfad);
        var istOrdner = Directory.Exists(voll);
        if (!istOrdner && !File.Exists(voll)) throw new FileNotFoundException($"„{Path.GetFileName(voll)}“ gibt es nicht (mehr).");
        if (b.Plan.Any(p => p.Status == "geplant" && p.Pfad.Equals(voll, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException($"„{Path.GetFileName(voll)}“ steht schon im Plan.");
        if (b.Plan.Any(p => p.Status == "geplant" && (Unter(voll, p.Pfad) || Unter(p.Pfad, voll)))) throw new ArgumentException($"„{Path.GetFileName(voll)}“ liegt in einem Ordner, der schon im Plan steht (oder umgekehrt).");
        var (bytes, zeit) = GroesseUndZeit(istOrdner ? new DirectoryInfo(voll) : new FileInfo(voll));
        var x = new PlanEintrag { Id = BizJson.NewId("pl"), Pfad = voll, Bytes = bytes, Stand = SysZeit.Iso(zeit), Grund = grund.Length > 200 ? grund[..200] : grund, Ordner = istOrdner };
        b.Plan.Add(x);
        return x;
    }

    public static long Geplant(SpeicherBuch b) => b.Plan.Where(p => p.Status == "geplant").Sum(p => p.Bytes);

    /// <summary>Vorschau des Plans als genaue Liste (für die Ja-Karte): jede Datei mit Größe und Grund, dazu die Summe.</summary>
    public static IReadOnlyList<string> Vorschau(SpeicherBuch b) =>
        [.. b.Plan.Where(p => p.Status == "geplant").Select(p => $"{p.Pfad} – {Groesse(p.Bytes)} ({p.Grund})")];

    /// <summary>Plan ausführen – nur mit <paramref name="ja"/> (die Person hat die Vorschau bestätigt) und nur in einem Erwachsenen-Profil.
    /// Jede Datei wandert in den Papierkorb (<see cref="FileBrowser.Trash"/>); hat das Laufwerk keinen Papierkorb, wird nichts gelöscht.
    /// Vor dem Verschieben wird erneut geprüft: gesperrt, verschwunden oder seit dem Plan geändert → übersprungen. Zurückholen: <see cref="Zurueckholen"/>.</summary>
    public static AusfuehrErgebnis Ausfuehren(SpeicherBuch b, FileBrowser fb, Action<string>? windowsPapierkorb, SpeicherOrte orte, Principal by, DateTimeOffset jetzt, bool ja, AuditLog? audit = null)
    {
        if (!ja) throw new InvalidOperationException("Aufräumen geht erst nach deinem „Ja“ in der Vorschau. Es wurde nichts geändert.");
        SystemRechte.Pruefen(by, "speicher.aufraeumen", audit);
        int ok = 0, skip = 0, err = 0; long bytes = 0; var msg = new List<string>();
        foreach (var p in b.Plan.Where(x => x.Status == "geplant").ToList())
        {
            p.Zeit = SysZeit.Iso(jetzt);
            string? Grund()
            {
                if (Gesperrt(p.Pfad, orte) is { } g) return g;
                if (!File.Exists(p.Pfad) && !Directory.Exists(p.Pfad)) return "gibt es nicht mehr";
                var (nb, nz) = GroesseUndZeit(p.Ordner ? new DirectoryInfo(p.Pfad) : new FileInfo(p.Pfad));
                if (nb != p.Bytes || SysZeit.Iso(nz) != p.Stand) return "wurde seit dem Plan geändert – bitte neu einlesen";
                return null;
            }
            if (Grund() is { } warum) { p.Status = "uebersprungen"; p.Meldung = warum; skip++; msg.Add($"{Path.GetFileName(p.Pfad)}: {warum}"); continue; }
            try
            {
                var ort = fb.Trash(p.Pfad, windowsPapierkorb);
                p.Status = "papierkorb"; p.Ort = ort ?? ""; p.Meldung = ort is null ? "im Papierkorb nicht wiedergefunden – bitte dort nachsehen" : "im Papierkorb";
                ok++; bytes += p.Bytes;
            }
            catch (NoRecycleBinException e) { p.Status = "uebersprungen"; p.Meldung = e.Reason + " – nichts gelöscht"; skip++; msg.Add($"{Path.GetFileName(p.Pfad)}: {p.Meldung}"); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException)
            { p.Status = "fehler"; p.Meldung = e.Message; err++; msg.Add($"{Path.GetFileName(p.Pfad)}: {e.Message}"); }
        }
        b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | Aufgeräumt: {ok} in den Papierkorb ({Groesse(bytes)}), {skip} übersprungen, {err} Fehler");
        audit?.Append(by.Name, "speicher.aufraeumen", $"{ok} Papierkorb, {skip} übersprungen, {err} Fehler, {bytes} Bytes");
        return new(ok, bytes, skip, err, msg);
    }

    /// <summary>Ein aufgeräumtes Element aus dem Papierkorb an seinen alten Platz zurücklegen (überschreibt nie).</summary>
    public static void Zurueckholen(SpeicherBuch b, string id, FileBrowser fb, SpeicherOrte orte, Principal by, DateTimeOffset jetzt, AuditLog? audit = null)
    {
        SystemRechte.Pruefen(by, "speicher.zurueckholen", audit);
        var p = b.Plan.FirstOrDefault(x => x.Id == id) ?? throw new ArgumentException("Diesen Eintrag gibt es nicht.");
        if (p.Status != "papierkorb" || p.Ort.Length == 0) throw new InvalidOperationException($"„{Path.GetFileName(p.Pfad)}“ liegt nicht (mehr) im Papierkorb – zurückholen geht nicht.");
        // T-0821a (Sicherheitsprüfung): Lage und Ziel stehen im Dokument und können verändert sein – nur aus dem Papierkorb, nur an einen erlaubten Ort,
        // und (Windows/Linux) nur an den Ort, den der Papierkorb selbst vermerkt hat
        // T-0821a Befund 9: den Ort genau einmal normalisieren und diesen Wert für Ortsprüfung, Vermerk und Verschieben nutzen
        var name = Path.GetFileName(p.Pfad);
        if (NormalerOrt(p.Ort) is not { } ort) throw new InvalidOperationException($"„{name}“: Die gemerkte Lage ist kein vollständiger Pfad – Trendo holt so nichts zurück. Es wurde nichts verschoben.");
        if (!fb.IsTrashLocation(ort)) throw new InvalidOperationException($"„{name}“: Die gemerkte Lage liegt nicht im Papierkorb – Trendo holt nur aus dem Papierkorb zurück. Es wurde nichts verschoben.");
        var testKorb = fb.Root is not null;
        if (!testKorb && OperatingSystem.IsWindows() && WindowsPapierkorbLage(ort, EigeneSid()) is { } w) throw new InvalidOperationException($"„{name}“: {w}");
        if (Gesperrt(p.Pfad, orte) is { } g) throw new InvalidOperationException($"„{name}“ zurücklegen geht nicht: {g} Es wurde nichts verschoben.");
        if (PapierkorbVermerk(ort, p.Pfad, ohneVermerkErlaubt: testKorb || OperatingSystem.IsMacOS()) is { } v) throw new InvalidOperationException($"„{name}“: {v}");
        fb.Restore(ort, p.Pfad);
        p.Status = "zurueck"; p.Meldung = "zurückgeholt"; p.Zeit = SysZeit.Iso(jetzt);
        b.Protokoll.Add($"{SysZeit.Iso(jetzt)} | Zurückgeholt: {p.Pfad}");
        audit?.Append(by.Name, "speicher.zurueckholen", Path.GetFileName(p.Pfad));
    }

    /// <summary>T-0821a Befund 9: vollständiger, normalisierter Pfad ohne <c>\\?\</c>-Vorsatz und ohne abschließenden Trenner – oder null.</summary>
    static string? NormalerOrt(string ort)
    {
        try
        {
            var o = FileBrowser.StripLongPrefix(ort.Trim());
            if (o.Length == 0 || !Path.IsPathFullyQualified(o)) return null;
            return Path.TrimEndingDirectorySeparator(Path.GetFullPath(o));
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return null; }
    }

    static string EigeneSid()
    {
        if (!OperatingSystem.IsWindows()) return "";
        try { return System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value ?? ""; }
        catch (System.Security.SecurityException) { return ""; }
    }

    /// <summary>T-0821a Befund 9: Unter Windows holt Trendo nur aus dem eigenen Papierkorb zurück – genau <c>&lt;Laufwerk&gt;:\$Recycle.Bin\&lt;eigene SID&gt;\$R…</c>
    /// (ein Element direkt darin: kein Inneres eines Ordners, keine fremde SID, kein Netzlaufwerk, keine Mac-/Linux-Ordner). null = passt, sonst der Grund.</summary>
    public static string? WindowsPapierkorbLage(string ort, string sid)
    {
        const string Nein = "Die gemerkte Lage ist nicht dein Windows-Papierkorb – Trendo legt nur Elemente aus deinem eigenen Papierkorb zurück. Zurücklegen geht im Papierkorb von Windows. Es wurde nichts verschoben.";
        if (sid.Length == 0 || NormalerOrt(ort) is not { } o) return Nein;
        var teile = o.Split('\\');
        if (teile.Length != 4) return Nein;
        if (teile[0].Length != 2 || !char.IsAsciiLetter(teile[0][0]) || teile[0][1] != ':') return Nein;
        if (!teile[1].Equals("$Recycle.Bin", StringComparison.OrdinalIgnoreCase)) return Nein;
        if (!teile[2].Equals(sid, StringComparison.OrdinalIgnoreCase)) return Nein;
        if (teile[3].Length < 3 || !teile[3].StartsWith("$R", StringComparison.OrdinalIgnoreCase)) return Nein;
        return null;
    }

    /// <summary>T-0821a (Sicherheitsprüfung): Passt das Ziel zum Vermerk des Papierkorbs? Windows: <c>$I…</c> neben <c>$R…</c>; freedesktop: <c>info/*.trashinfo</c>.
    /// null = passt, sonst der Grund. Ohne Vermerk geht es nur mit <paramref name="ohneVermerkErlaubt"/> (ausdrücklicher Test-Papierkorb, Mac-Papierkorb ohne Vermerk).
    /// Lange Pfade (<c>\\?\</c>) und Groß/klein zählen nicht.</summary>
    public static string? PapierkorbVermerk(string ort, string pfad, bool ohneVermerkErlaubt = false)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(ort)); var dir = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(ort));
        if (dir is null || name.Length == 0) return "Den Vermerk des Papierkorbs gibt es zu dieser Lage nicht.";
        TrashItem? t;
        try
        {
            if (name.StartsWith("$R", StringComparison.OrdinalIgnoreCase)) { var i = Path.Combine(dir, "$I" + name[2..]); t = File.Exists(i) ? Trash.ParseWindowsInfo(i) : null; }
            else if (Path.GetFileName(dir) == "files" && Path.GetDirectoryName(dir) is { } tr) { var i = Path.Combine(tr, "info", name + ".trashinfo"); t = File.Exists(i) ? Trash.ParseTrashInfo(i) : null; }
            else if (ohneVermerkErlaubt) return null;
            else t = null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { t = null; }
        if (t is null) return "Zu diesem Element fehlt der Vermerk des Papierkorbs (alter Ort) – Trendo legt es nicht zurück. Zurücklegen geht im Papierkorb von Windows.";
        static string N(string x)
        {
            try { return Path.TrimEndingDirectorySeparator(Path.GetFullPath(FileBrowser.StripLongPrefix(x))); }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return x; }
        }
        return N(t.OriginalPath).Equals(N(pfad), StringComparison.OrdinalIgnoreCase) ? null
            : "Laut Papierkorb gehört dieses Element an einen anderen Ort als im Dokument – Trendo legt es nicht dorthin. Es wurde nichts verschoben.";
    }

    // ---------------- Bericht ----------------

    /// <summary>Bericht als CSV (Semikolon, UTF-8). Jeder Freitext – auch Pfade und Zeiten – läuft durch <see cref="ExportZelle"/>.</summary>
    public static string Csv(SpeicherBuch b)
    {
        static string C(string? s) => ExportZelle.Csv(s);
        var sb = new StringBuilder("Bereich;Pfad;Größe (Bytes);Größe;Geändert;Grund/Hinweis;Status\r\n");
        void Z(string bereich, string pfad, long bytes, string zeit, string grund, string status) =>
            sb.Append(string.Join(';', C(bereich), C(pfad), bytes.ToString(CultureInfo.InvariantCulture), C(Groesse(bytes)), C(zeit), C(grund), C(status))).Append("\r\n");
        foreach (var x in b.Baum.Where(k => k.Eltern.Equals(b.Ordner, StringComparison.OrdinalIgnoreCase))) Z("Belegung", x.Pfad, x.Bytes, "", x.Ordner ? $"Ordner, {x.Dateien} Dateien" : "Datei", "");
        foreach (var x in b.Gross) Z("Große Datei", x.Pfad, x.Bytes, SysZeit.TextOf(x.Geaendert), "", "");
        foreach (var x in b.Alt) Z("Alte Datei", x.Pfad, x.Bytes, SysZeit.TextOf(x.Geaendert), "", "");
        foreach (var g in b.Doppelt) foreach (var f in g.Dateien) Z("Duplikat", f, g.Bytes, "", "SHA-256 " + g.Hash[..16], "");
        foreach (var k in b.Kategorien) Z("Kategorie", k.Name, k.Bytes, "", k.Hinweis, k.NurAnzeigen ? "nur Anzeige" : $"{k.Anzahl} Einträge");
        foreach (var p in b.Plan) Z("Plan", p.Pfad, p.Bytes, SysZeit.TextOf(p.Zeit), p.Grund, StatusText(p.Status) + (p.Meldung.Length > 0 ? " – " + p.Meldung : ""));
        return sb.ToString();
    }

    public static string StatusText(string s) => s switch { "geplant" => "geplant", "papierkorb" => "im Papierkorb", "zurueck" => "zurückgeholt", "uebersprungen" => "übersprungen", "fehler" => "Fehler", _ => s };

    /// <summary>Bericht als PDF (Belegung, größte Dateien, Duplikate, Kategorien, Plan mit Status).</summary>
    public static void Pdf(SpeicherBuch b, string ziel)
    {
        using var pdf = new BizPdf("Speicher aufräumen – Bericht", "") /* T-0826a: Trendo ist nicht der Autor */ { Footer = "Trendo OS · Speicher aufräumen · erstellt " + SysZeit.Text(DateTimeOffset.Now) };
        pdf.Write("Speicher aufräumen – Bericht", 16, true);
        pdf.Write($"Ordner: {b.Ordner}", 9); pdf.Write($"Eingelesen: {SysZeit.TextOf(b.Gescannt)} · {Groesse(b.Gesamt)} in {b.Dateien:N0} Dateien" + (b.Unlesbar > 0 ? $" · {b.Unlesbar} nicht lesbar" : ""), 9);
        pdf.Y += 3;
        static string Kurz(string p) => p.Length > 70 ? "…" + p[^69..] : p;
        void Tabelle(string titel, string[] kopf, double[] breiten, string ausr, IEnumerable<string[]> zeilen)
        {
            var z = zeilen.ToList(); if (z.Count == 0) return;
            pdf.Need(20); pdf.Write(titel, 11, true); pdf.Table(kopf, breiten, ausr, z, 8); pdf.Y += 3;
        }
        Tabelle("Belegung (oberste Ebene)", ["Ordner/Datei", "Größe", "Dateien"], [120, 25, 25], "lrr",
            b.Baum.Where(k => k.Eltern.Equals(b.Ordner, StringComparison.OrdinalIgnoreCase)).Take(25).Select(k => new[] { k.Name, Groesse(k.Bytes), k.Dateien.ToString("N0", De) }));
        Tabelle("Größte Dateien", ["Datei", "Größe", "Geändert"], [110, 25, 35], "lrl", b.Gross.Take(25).Select(x => new[] { Kurz(x.Pfad), Groesse(x.Bytes), SysZeit.TextOf(x.Geaendert) }));
        Tabelle("Doppelte Dateien", ["Dateien", "Größe je Datei", "Kopien"], [120, 25, 25], "lrr", b.Doppelt.Take(20).Select(g => new[] { string.Join("\n", g.Dateien.Take(3).Select(Kurz)), Groesse(g.Bytes), g.Dateien.Count.ToString(De) }));
        Tabelle("Aufräum-Kategorien", ["Kategorie", "Größe", "Hinweis"], [40, 25, 105], "lrl", b.Kategorien.Select(k => new[] { k.Name, Groesse(k.Bytes), k.Hinweis }));
        Tabelle("Plan und Ergebnis", ["Element", "Größe", "Status"], [110, 25, 35], "lrl", b.Plan.Select(p => new[] { Kurz(p.Pfad), Groesse(p.Bytes), StatusText(p.Status) }));
        pdf.Need(12); pdf.Write("Alles Aufgeräumte liegt im Papierkorb und lässt sich zurückholen. Systemordner und Programmordner hat Trendo nicht angefasst.", 8, false, BizPdf.Grey);
        pdf.Save(ziel);
    }

    // ---------------- Kachelansicht aus dem Dokument ----------------

    /// <summary>Den gespeicherten Baum wieder als <see cref="DiskMap.Node"/> (für die Kachelansicht nach dem Öffnen eines gespeicherten Berichts).</summary>
    public static DiskMap.Node? Knoten(SpeicherBuch b)
    {
        if (b.Ordner.Length == 0) return null;
        var top = new DiskMap.Node(b.Ordner, Path.GetFileName(Path.TrimEndingDirectorySeparator(b.Ordner)) is { Length: > 0 } n ? n : b.Ordner, true) { Bytes = b.Gesamt, Files = b.Dateien };
        var map = new Dictionary<string, DiskMap.Node>(StringComparer.OrdinalIgnoreCase) { [b.Ordner] = top };
        foreach (var k in b.Baum)
        {
            if (!map.TryGetValue(k.Eltern, out var p)) continue;
            var c = new DiskMap.Node(k.Pfad, k.Name, k.Ordner) { Bytes = k.Bytes, Files = k.Dateien, Parent = p };
            p.Children.Add(c); if (k.Ordner) map[k.Pfad] = c;
        }
        return top;
    }

    // ---------------- KI-Prüfung ----------------

    /// <summary>T-0821k W3: Pfad aus einer KI-Antwort einem Eintrag der gefundenen Listen zuordnen. Die KI sieht die Pfade geschwärzt (<see cref="KiSicht"/>) und nennt sie
    /// so zurück; Trendo sucht den echten Eintrag, dessen geschwärzte Form genau passt. Wörtliche echte Pfade gelten auch. Passt nichts oder mehr als ein
    /// Eintrag: null – dann lehnt <see cref="KiPruefen"/> ab, statt zu raten.</summary>
    public static string? KiPfad(SpeicherBuch b, string kiPfad)
    {
        var alle = b.Gross.Concat(b.Alt).Select(x => x.Pfad).Concat(b.Doppelt.SelectMany(g => g.Dateien)).Concat(b.Kategorien.Where(k => !k.NurAnzeigen).SelectMany(k => k.Eintraege.Select(e => e.Pfad)))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (alle.FirstOrDefault(x => x.Equals(kiPfad, StringComparison.OrdinalIgnoreCase)) is { } genau) return genau;
        var passend = alle.Where(x => KiSchwaerzen.Text(x).Equals(kiPfad, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return passend.Count == 1 ? passend[0] : null;
    }

    /// <summary>T-0821k W3: Was die KI vom Speicher-Bericht sieht: nur die gefundenen Listen (gekürzt), nicht den ganzen Baum – und jeder Pfad geschwärzt
    /// (<see cref="KiSchwaerzen"/>: Benutzerordner → „&lt;benutzer&gt;“). Die KI nennt Pfade in dieser Form zurück; <see cref="KiPfad"/> ordnet sie zu.</summary>
    public static SpeicherBuch KiSicht(SpeicherBuch b)
    {
        var v = BizJson.Clone(b);
        v.Baum = []; v.Protokoll = []; v.Gross = [.. v.Gross.Take(25)]; v.Alt = [.. v.Alt.Take(25)]; v.Doppelt = [.. v.Doppelt.Take(15)];
        foreach (var k in v.Kategorien) k.Eintraege = [.. k.Eintraege.Take(25)];
        v.Ordner = KiSchwaerzen.Text(v.Ordner);
        foreach (var x in v.Gross.Concat(v.Alt).Concat(v.Kategorien.SelectMany(k => k.Eintraege))) x.Pfad = KiSchwaerzen.Text(x.Pfad);
        foreach (var g in v.Doppelt) g.Dateien = [.. g.Dateien.Select(KiSchwaerzen.Text)];
        foreach (var k in v.Kategorien) k.Hinweis = KiSchwaerzen.Text(k.Hinweis);
        foreach (var p in v.Plan) { p.Pfad = KiSchwaerzen.Text(p.Pfad); p.Ort = KiSchwaerzen.Text(p.Ort); p.Meldung = KiSchwaerzen.Text(p.Meldung); p.Grund = KiSchwaerzen.Text(p.Grund); }
        return v;
    }

    /// <summary>Darf die KI das so ändern? Sie darf nur neue Plan-Einträge mit Status „geplant“ anlegen – und nur für Dateien, die in den gefundenen Listen stehen
    /// (große, alte, doppelte Dateien, Kategorien). Ausführen, Löschen, Einstellungen und Listen bleiben bei der Person.</summary>
    public static string? KiPruefen(SpeicherBuch vorher, SpeicherBuch nachher)
    {
        var bekannt = new HashSet<string>(vorher.Gross.Concat(vorher.Alt).Select(x => x.Pfad).Concat(vorher.Doppelt.SelectMany(g => g.Dateien))
            .Concat(vorher.Kategorien.Where(k => !k.NurAnzeigen).SelectMany(k => k.Eintraege.Select(e => e.Pfad))), StringComparer.OrdinalIgnoreCase);
        var alt = vorher.Plan.Select(p => p.Id).ToHashSet();
        foreach (var p in nachher.Plan.Where(p => !alt.Contains(p.Id)))
        {
            if (p.Status != "geplant") return "Die KI darf nur vorschlagen (Status „geplant“) – aufräumen tust du selbst mit „Ja“.";
            if (!bekannt.Contains(p.Pfad)) return $"„{Path.GetFileName(p.Pfad)}“ steht in keiner der gefundenen Listen – die KI darf nur Gefundenes vorschlagen.";
        }
        // T-0821k K5: je Duplikatgruppe bleibt mindestens eine Kopie – die KI darf nie alle Dateien einer Gruppe vormerken (auch nicht zusammen mit dem Plan der Person)
        // T-0821k2: auch Dateien UNTER einem vorgemerkten Ordner zählen – sonst ginge der Schutz mit dem Elternordner aller Kopien vorbei
        var weg = nachher.Plan.Where(p => p.Status is "geplant" or "papierkorb").Select(p => p.Pfad).ToList();
        var neuVonKi = nachher.Plan.Where(p => !alt.Contains(p.Id)).Select(p => p.Pfad).ToList();
        static bool Erfasst(string datei, List<string> plan) => plan.Any(p => SicherUnter(datei, p));
        foreach (var g in vorher.Doppelt)
            if (g.Dateien.Count > 0 && g.Dateien.All(x => Erfasst(x, weg)) && g.Dateien.Any(x => Erfasst(x, neuVonKi)))
                return $"Von „{Path.GetFileName(g.Dateien[0])}“ muss mindestens eine Kopie bleiben – die KI darf nicht alle {g.Dateien.Count} gleichen Dateien vormerken.";
        var a = BizJson.Clone(vorher); var c = BizJson.Clone(nachher);
        c.Plan = [.. c.Plan.Where(p => alt.Contains(p.Id))]; c.Protokoll = a.Protokoll;
        return Json(a).ToJsonString() == Json(c).ToJsonString() ? null : "Die KI darf in „Speicher aufräumen“ nur Einträge für den Plan vorschlagen – Listen, Einstellungen und Ergebnisse bleiben bei dir.";
    }
}

/// <summary>Größe des Windows-Papierkorbs aller Laufwerke – nur lesen (SHQueryRecycleBinW). Trendo leert den Papierkorb nie.</summary>
[System.Runtime.Versioning.SupportedOSPlatform("windows")]
public static class WindowsPapierkorb
{
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)] // x64: shellapi.h packt mit 8 – cbSize = 24
    struct ShQueryRbInfo { public int Size; public long Bytes; public long Items; }
    [System.Runtime.InteropServices.DllImport("shell32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, EntryPoint = "SHQueryRecycleBinW")]
    static extern int SHQueryRecycleBin(string? rootPath, ref ShQueryRbInfo info);

    /// <summary>Stand des Papierkorbs oder null, wenn Windows ihn nicht nennt (der Grund steht im Trace).</summary>
    public static PapierkorbStand? Stand()
    {
        var i = new ShQueryRbInfo { Size = System.Runtime.InteropServices.Marshal.SizeOf<ShQueryRbInfo>() };
        var rc = SHQueryRecycleBin(null, ref i);
        if (rc != 0) { System.Diagnostics.Trace.WriteLine($"T-0821a: Papierkorb-Größe nicht lesbar (0x{rc:X})"); return null; }
        return new PapierkorbStand(i.Bytes, i.Items);
    }
}
