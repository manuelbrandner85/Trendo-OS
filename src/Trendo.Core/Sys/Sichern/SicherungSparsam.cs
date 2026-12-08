using System.Globalization;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;

namespace Trendo.Core.Sys.Sichern;

// ===================== T-0825d „Nur Geändertes neu speichern“ =====================
// Jeder Stand ist für sich vollständig. Was sich nicht geändert hat, bekommt im neuen Stand einen zweiten Namen für dieselben Daten (NTFS: feste Verknüpfung,
// wie bei rsync --link-dest). Windows gibt die Daten erst frei, wenn der letzte Stand weg ist, der sie nennt – Löschen eines alten Stands schadet keinem neueren.
//   Format Ordner: verknüpft wird jede Datei einzeln; der Stand sieht aus wie jeder andere Ordner-Stand.
//   Format ZIP:    der Stand ist ein Ordner „stand-….teile“ aus ZIP-Teilen (auf Wunsch jeder verschlüsselt) und „inhalt.zip“; verknüpft werden ganze Teile.
// Kann das Ziel keine festen Verknüpfungen (FAT, exFAT, manche Netzlaufwerke), entsteht ein vollständiger Stand, und das steht im Ergebnis.
//
// Wann gilt eine Datei ohne Lesen als unverändert? Nur wenn Größe, Änderungszeit, der Änderungsvermerk von NTFS (ChangeTime) und die Dateinummer gleich sind.
// Programme setzen die Änderungszeit manchmal zurück, den Vermerk schreibt Windows trotzdem neu. Ohne NTFS/ReFS, kurz vor dem Lesen geändert oder
// mit „alles prüfen“ liest Trendo die Datei ganz und vergleicht die SHA-256. Wiederverwendete Daten liest Trendo spätestens nach 30 Tagen neu.

/// <summary>Ein ZIP-Teil eines Stands „.teile“: Name ohne Endung, Summe der Dateigrößen darin, Länge und SHA-256 der Teildatei, zuletzt ganz geprüft (UTC).</summary>
public sealed class SicherTeil { public string Name { get; set; } = ""; public long Bytes { get; set; } public long Laenge { get; set; } public string Sha256 { get; set; } = ""; public string Geprueft { get; set; } = ""; }

public static partial class Sicherung
{
    /// <summary>Ein Teil nimmt höchstens so viele Dateibytes auf (eine größere Datei bekommt einen eigenen Teil).</summary>
    public const long TeilMax = 1L << 30;
    /// <summary>Teile unter dieser Größe sind „klein“; werden es mehr als <see cref="TeileKleinMax"/>, packt Trendo sie neu zusammen.</summary>
    const long TeilKlein = 64L << 20;
    public const int TeileKleinMax = 20;
    /// <summary>Wiederverwendete Daten werden spätestens nach so vielen Tagen wieder ganz gelesen und geprüft.</summary>
    public const int PruefTage = 30;
    public const string InhaltName = "inhalt.zip";
    const string LiesmichText = "Sicherung von Trendo OS\r\n\r\nDieser Ordner ist ein vollständiger Stand. Am einfachsten geht das Zurückspielen in Trendo: „Sicherung & Wiederherstellen“, „Stand öffnen“, dann inhalt.zip in diesem Ordner wählen.\r\n\r\n"
        + "Ohne Trendo: Die Teile (teil-….zip) der Reihe nach in denselben Ordner entpacken und Vorhandenes ersetzen lassen. Danach kann es dort zusätzlich ältere, inzwischen gelöschte Dateien geben; was wirklich zum Stand gehört, steht in manifest.json in inhalt.zip. Verschlüsselte Teile (.tsich) öffnet nur Trendo mit dem Passwort.\r\n\r\n"
        + "Bitte nichts in diesem Ordner ändern: Mehrere Stände teilen sich dieselben Teile. Einen ganzen Stand zu löschen ist in Ordnung.\r\n";

    [GeneratedRegex(@"^teil-\d{8}-\d{6}Z-\d{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex TeilName();

    static readonly AsyncLocal<Func<string, string, bool>?> _linkTest = new(); static readonly AsyncLocal<TimeSpan?> _ruheTest = new();
    /// <summary>Nur Tests: feste Verknüpfung ersetzen (neu, vorhanden → gelungen?), z. B. ein Laufwerk ohne Verknüpfungen nachbilden.</summary>
    public static Func<string, string, bool>? VerknuepfenTest { get => _linkTest.Value; set => _linkTest.Value = value; }
    /// <summary>Nur Tests: Wartezeit nach der letzten Änderung, bis Trendo dem Änderungsvermerk traut (sonst 2 Sekunden).</summary>
    public static TimeSpan? RuheTest { get => _ruheTest.Value; set => _ruheTest.Value = value; }

    static bool Verknuepfen(string neu, string vorhanden) => VerknuepfenTest is { } t ? t(neu, vorhanden) : OperatingSystem.IsWindows() && CreateHardLinkW(Lang(neu), Lang(vorhanden), 0);
    static string Lang(string p) { p = Path.GetFullPath(p); return p.Length < 240 || p.StartsWith(@"\\", StringComparison.Ordinal) ? p : @"\\?\" + p; }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] static extern bool CreateHardLinkW(string neu, string vorhanden, nint sicherheit);
    [StructLayout(LayoutKind.Sequential)] struct BasisInfo { public long Erstellt, Zugriff, Geschrieben, Vermerk; public uint Attribute; }
    [StructLayout(LayoutKind.Sequential, Pack = 4)] struct HandleInfo { public uint Attribute; public long Erstellt, Zugriff, Geschrieben; public uint Laufwerk, GroesseHoch, GroesseTief, Links, NummerHoch, NummerTief; }
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] static extern bool GetFileInformationByHandleEx(SafeFileHandle h, int klasse, out BasisInfo info, uint groesse);
    [DllImport("kernel32.dll", SetLastError = true)][return: MarshalAs(UnmanagedType.Bool)] static extern bool GetFileInformationByHandle(SafeFileHandle h, out HandleInfo info);

    /// <summary>Kennung einer Datei (Größe, Änderungszeit, NTFS-Änderungsvermerk, Laufwerk und Dateinummer) oder "" – dann muss Trendo die Datei lesen.</summary>
    static string Kennung(string datei)
    {
        if (!OperatingSystem.IsWindows()) return "";
        using var h = File.OpenHandle(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        if (!GetFileInformationByHandleEx(h, 0, out var b, (uint)Marshal.SizeOf<BasisInfo>()) || !GetFileInformationByHandle(h, out var i) || b.Vermerk <= 0) return "";
        if (DateTime.UtcNow - DateTime.FromFileTimeUtc(Math.Max(b.Vermerk, b.Geschrieben)) < (RuheTest ?? TimeSpan.FromSeconds(2))) return ""; // gerade erst geändert: eine zweite Änderung könnte denselben Vermerk tragen
        return string.Create(CultureInfo.InvariantCulture, $"{((long)i.GroesseHoch << 32) | i.GroesseTief}-{b.Geschrieben:x}-{b.Vermerk:x}-{i.Laufwerk:x8}-{i.NummerHoch:x8}{i.NummerTief:x8}");
    }

    /// <summary>Muss der ganze Lauf enden statt nur diese Datei auszulassen? Ziel voll oder weg, Quelle weg. Gibt den Satz für die Person – oder null.</summary>
    static string? Abbruchgrund(Exception e, string zielOrdner, string? quelle)
    {
        if ((e.HResult & 0xFFFF) is 112 or 39) return "Das Ziel ist voll. Es wurde kein neuer Stand angelegt, frühere Stände bleiben unverändert.";
        if (!Directory.Exists(zielOrdner)) return "Das Ziel ist nicht mehr erreichbar (Laufwerk abgezogen?). Es wurde kein neuer Stand angelegt.";
        if (quelle is not null && !Directory.Exists(quelle)) return $"Der Ordner „{quelle}“ ist nicht mehr erreichbar (Laufwerk abgezogen?). Es wurde kein neuer Stand angelegt, frühere Stände bleiben unverändert.";
        return null;
    }

    /// <summary>Schreibt durch, zählt und bildet die SHA-256 – ohne Springen, damit die Prüfsumme genau zu den Bytes auf der Platte passt.</summary>
    sealed class Mitleser(Stream ziel) : Stream
    {
        readonly IncrementalHash _h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        long _n;
        public string Summe() => Convert.ToHexString(_h.GetHashAndReset()).ToLowerInvariant();
        public override bool CanRead => false; public override bool CanSeek => false; public override bool CanWrite => true;
        public override long Length => _n; public override long Position { get => _n; set => throw new NotSupportedException(); }
        public override void Flush() => ziel.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
        public override void Write(ReadOnlySpan<byte> b) { ziel.Write(b); _h.AppendData(b); _n += b.Length; }
        protected override void Dispose(bool disposing) { if (disposing) _h.Dispose(); base.Dispose(disposing); }
    }

    static (string Hash, long Laenge) HashDatei(string datei) { using var s = Oeffnen(datei); return Hash(s); }

    /// <summary>Ein ZIP-Teil in Arbeit.</summary>
    sealed class TeilSchreiber : IDisposable
    {
        readonly FileStream _f; readonly Mitleser _m; readonly Stream _hinein; readonly string _datei;
        public ZipArchive Zip { get; } public string Name { get; } public long Bytes;
        public TeilSchreiber(string ordner, string name, string? passwort, int wdh)
        {
            Name = name; _datei = Path.Combine(ordner, name + ".zip" + (passwort is null ? "" : Tresor.Endung));
            _f = new FileStream(_datei, FileMode.CreateNew, FileAccess.Write); _m = new Mitleser(_f);
            _hinein = passwort is null ? _m : new Tresor.Schreiber(_m, passwort, wdh, offenLassen: true);
            Zip = new ZipArchive(_hinein, ZipArchiveMode.Create, leaveOpen: true, entryNameEncoding: Encoding.UTF8);
        }
        /// <summary>Abschließen, auf die Platte bringen, zurücklesen: was dort steht, muss genau das Geschriebene sein.</summary>
        public SicherTeil Fertig(DateTimeOffset jetzt)
        {
            Zip.Dispose(); if (!ReferenceEquals(_hinein, _m)) _hinein.Dispose();
            _f.Flush(true); var laenge = _f.Length; var summe = _m.Summe(); _f.Dispose();
            if (HashDatei(_datei) != (summe, laenge)) throw new IOException($"Prüfung nach dem Sichern: „{Path.GetFileName(_datei)}“ steht anders auf dem Ziel als geschrieben (Laufwerk defekt?). Es wurde kein neuer Stand angelegt.");
            return new SicherTeil { Name = Name, Bytes = Bytes, Laenge = laenge, Sha256 = summe, Geprueft = Zeit.Iso(jetzt) };
        }
        /// <summary>Nur die Datei freigeben (Abbruch) – der halbe Teil wird mit dem Zwischenstand gelöscht.</summary>
        public void Dispose() { _f.Dispose(); _m.Dispose(); }
    }

    static string TeilDatei(string ordner, string name) => File.Exists(Path.Combine(ordner, name + ".zip" + Tresor.Endung)) ? Path.Combine(ordner, name + ".zip" + Tresor.Endung) : Path.Combine(ordner, name + ".zip");

    static SicherErgebnis SichernSparsam(Principal wer, SicherAuftrag a, string? passwort, DateTimeOffset jetzt, AuditLog? audit, Action<int, int, string>? fortschritt, CancellationToken ct, int wdh, bool voll)
    {
        var (dateien, einlesen) = Sammeln(a, ct);
        var dir = Directory.CreateDirectory(AuftragsOrdner(a)).FullName;
        var inTeilen = a.Format == SicherFormat.Zip; var art = inTeilen ? StandArt.Teile : StandArt.Ordner; if (!a.Verschluesselt) passwort = null;
        var name = StandStempel(jetzt); var fertig = Path.Combine(dir, name + (inTeilen ? ".teile" : "")); var tmp = fertig + ".partial";
        if (Directory.Exists(fertig) || Directory.Exists(tmp)) throw new IOException("In dieser Sekunde ist schon ein Stand entstanden. Bitte gleich noch einmal versuchen.");
        var hinweise = new List<string>();
        if (Directory.EnumerateFileSystemEntries(dir, "stand-*.partial").Count() is > 0 and var reste) hinweise.Add($"{reste} abgebrochene Sicherung(en) („.partial“) liegen noch im Ziel. Sie zählen nicht als Stand und können gelöscht werden.");

        // Grundlage: der neueste lesbare Stand gleicher Art
        SicherManifest? basis = null; var basisOrdner = "";
        foreach (var s in StaendeIn(dir).Where(x => x.Art == art && x.Verschluesselt == (passwort is not null)).Take(5))
            try { using var l = new Leser(s, passwort); basis = l.Manifest; basisOrdner = s.Pfad; break; }
            catch (CryptographicException) { hinweise.Add($"„{s.Name}“ ließ sich mit diesem Passwort nicht öffnen (anderes Passwort oder beschädigt) und dient nicht als Grundlage."); }
            catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException) { hinweise.Add($"„{s.Name}“ ist nicht lesbar und dient nicht als Grundlage: {e.Message}"); }

        var m = new SicherManifest { Auftrag = a.Name, Erstellt = Zeit.Iso(jetzt) };
        for (var i = 0; i < a.Quellen.Count; i++) { SicherPfade.OrdnerProblem(a.Quellen[i], false, out var q); m.Quellen.Add(new SicherQuelle { Nr = i + 1, Pfad = q, Name = Path.GetFileName(q.TrimEnd('\\')) is { Length: > 0 } n ? n : "Laufwerk" }); }
        m.NichtGesichert.AddRange(einlesen.Where(x => x.StartsWith("Ordner nicht lesbar", StringComparison.Ordinal)));
        long neuBytes = 0; TeilSchreiber? teil = null; var teile = new List<SicherTeil>();
        Directory.CreateDirectory(tmp);
        try
        {
            if (basis is not null)
            {
                var probe = Path.Combine(tmp, "probe");
                var vorlage = inTeilen ? TeilDatei(basisOrdner, Path.GetFileNameWithoutExtension(InhaltName)) : Path.Combine(basisOrdner, ManifestName);
                if (Verknuepfen(probe, vorlage)) File.Delete(probe);
                else { basis = null; hinweise.Add("Dieses Ziel kann unveränderte Dateien nicht mehrfach nutzen (kein NTFS-Laufwerk). Der Stand ist deshalb vollständig neu geschrieben und braucht den vollen Platz."); }
            }
            var quelleAlt = new Dictionary<int, string>(); foreach (var q in basis?.Quellen ?? []) quelleAlt.TryAdd(q.Nr, q.Pfad);
            var altPfad = new Dictionary<string, SicherDatei>(StringComparer.OrdinalIgnoreCase); var altHash = new Dictionary<string, SicherDatei>(); var altGroesse = new HashSet<long>(); var altZeit = new Dictionary<(long, string), SicherDatei>(); // altZeit: umbenannte Dateien für die Schätzung unten
            foreach (var d in basis?.Dateien ?? []) { altPfad[quelleAlt[d.Q] + "|" + d.Pfad] = d; altHash.TryAdd(d.Sha256, d); altGroesse.Add(d.Groesse); altZeit.TryAdd((d.Groesse, d.Geaendert), d); }
            var altTeil = new Dictionary<string, SicherTeil>(); foreach (var t in basis?.Teile ?? []) altTeil.TryAdd(t.Name, t);
            var vermerk = m.Quellen.ToDictionary(q => q.Nr, q => Abgleich.LaufwerksFormat(q.Pfad) is "NTFS" or "ReFS"); // nur dort ist der Änderungsvermerk verlässlich

            // Vorlauf ohne Lesen: was ist sicher unverändert, wie viel wird geschrieben, welche Teile lohnen sich noch
            var bekannt = new string[dateien.Count]; var genutzt = new Dictionary<string, long>(); long noetig = 0;
            for (var i = 0; i < dateien.Count; i++)
            {
                ct.ThrowIfCancellationRequested(); var (qn, quelle, rel, info) = dateien[i]; bekannt[i] = "";
                try { bekannt[i] = vermerk[qn] ? Kennung(info.FullName) : ""; }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine($"Sicherung: ohne Kennung, wird gelesen – {e.Message}"); }
                var stempel = (info.Length, Zeit.Iso(info.LastWriteTimeUtc)); var d = altPfad.GetValueOrDefault(quelle + "|" + rel.Replace('\\', '/'));
                if (d is null || (d.Groesse, d.Geaendert) != stempel) d = altZeit.GetValueOrDefault(stempel);
                if (d is not null) { if (d.Teil is { } t) genutzt[t] = genutzt.GetValueOrDefault(t) + d.Groesse; }
                else noetig += info.Length;
            }
            var umpacken = altTeil.Values.Where(t => genutzt.GetValueOrDefault(t.Name) * 2 < t.Bytes).Select(t => t.Name).ToHashSet(); // mehr als die Hälfte ist veraltet
            if (altTeil.Values.Where(t => t.Bytes < TeilKlein && !umpacken.Contains(t.Name)).ToList() is { Count: >= TeileKleinMax } klein) umpacken.UnionWith(klein.Select(t => t.Name));
            noetig += umpacken.Sum(n => genutzt.GetValueOrDefault(n)); var frei = FreierPlatz(dir);
            if (noetig > frei) throw new IOException($"Auf dem Ziel ist zu wenig Platz: gebraucht etwa {Zeit.Groesse(noetig)}, frei {Zeit.Groesse(frei)}. Es wurde nichts gesichert.");

            bool Faellig(string? geprueft) => voll || Zeit.Lesen(geprueft) is not { } t || jetzt - t >= TimeSpan.FromDays(PruefTage) || t > jetzt;
            var teilOk = new Dictionary<string, bool>();
            bool TeilNutzen(string n)
            {
                if (teilOk.TryGetValue(n, out var ok)) return ok;
                if (umpacken.Contains(n) || !altTeil.TryGetValue(n, out var t)) return teilOk[n] = false;
                var von = TeilDatei(basisOrdner, n); var faellig = Faellig(t.Geprueft);
                try { ok = File.Exists(von) && new FileInfo(von).Length == t.Laenge && (!faellig || HashDatei(von) == (t.Sha256, t.Laenge)); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { ok = false; System.Diagnostics.Trace.WriteLine("Sicherung: Teil nicht lesbar – " + e.Message); }
                if (!ok) hinweise.Add($"„{Path.GetFileName(von)}“ im Stand „{Path.GetFileName(basisOrdner)}“ fehlt oder ist beschädigt. Die Dateien daraus sind neu gesichert; ältere Stände mit diesem Teil bitte prüfen.");
                else if (ok = Verknuepfen(Path.Combine(tmp, Path.GetFileName(von)), von)) teile.Add(new SicherTeil { Name = n, Bytes = t.Bytes, Laenge = t.Laenge, Sha256 = t.Sha256, Geprueft = faellig ? Zeit.Iso(jetzt) : t.Geprueft });
                return teilOk[n] = ok;
            }
            string Ziel(int q, string rel) { if (!Directory.Exists(tmp)) throw new IOException("Der Zwischenstand auf dem Ziel ist weg."); var z = Path.Combine(tmp, DatenOrdner, q.ToString(CultureInfo.InvariantCulture), rel); Directory.CreateDirectory(Path.GetDirectoryName(z)!); return z; }
            SicherDatei? Wiederverwenden(SicherDatei alt, int q, string rel, string geaendert, string kennung)
            {
                var neu = new SicherDatei { Q = q, Pfad = rel.Replace('\\', '/'), Groesse = alt.Groesse, Geaendert = geaendert, Sha256 = alt.Sha256, Kennung = kennung.Length > 0 ? kennung : null };
                if (inTeilen) { if (alt.Teil is null || !TeilNutzen(alt.Teil)) return null; neu.Teil = alt.Teil; neu.Eintrag = alt.Eintrag; return neu; }
                if (alt.Geaendert != geaendert) return null; // dieselben Daten tragen dieselbe Änderungszeit – sie hier zu ändern, änderte sie auch im alten Stand
                var von = SicherPfade.Unter(Path.Combine(basisOrdner, DatenOrdner, alt.Q.ToString(CultureInfo.InvariantCulture)), alt.Pfad); var faellig = Faellig(alt.Geprueft);
                try
                {
                    if (von is null || !File.Exists(von) || File.GetAttributes(von).HasFlag(FileAttributes.ReparsePoint) || new FileInfo(von).Length != alt.Groesse || faellig && HashDatei(von).Hash != alt.Sha256)
                    { hinweise.Add($"„{alt.Pfad}“ im Stand „{Path.GetFileName(basisOrdner)}“ fehlt oder ist beschädigt und ist jetzt neu gesichert; ältere Stände bitte prüfen."); return null; }
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { hinweise.Add($"„{alt.Pfad}“ im Stand „{Path.GetFileName(basisOrdner)}“ ist nicht lesbar und ist jetzt neu gesichert: {e.Message}"); return null; }
                if (!Verknuepfen(Ziel(q, rel), von)) return null; // z. B. mehr als 1 023 Stände mit derselben Datei
                neu.Geprueft = faellig ? Zeit.Iso(jetzt) : alt.Geprueft; return neu;
            }

            for (var i = 0; i < dateien.Count; i++)
            {
                ct.ThrowIfCancellationRequested(); var (q, quelle, rel, info) = dateien[i]; fortschritt?.Invoke(i + 1, dateien.Count, rel);
                var vorher = bekannt[i]; var geaendert = Zeit.Iso(info.LastWriteTimeUtc);
                // 1. Kennung gleich: unverändert, ohne zu lesen
                if (!voll && vorher.Length > 0 && altPfad.GetValueOrDefault(quelle + "|" + rel.Replace('\\', '/')) is { } alt && alt.Kennung == vorher && Wiederverwenden(alt, q, rel, geaendert, vorher) is { } w1) { m.Dateien.Add(w1); continue; }
                string? ziel = null;
                try
                {
                    // 2. lesen: gleicher Inhalt liegt schon im letzten Stand (auch unter anderem Namen)
                    if (altGroesse.Contains(info.Length))
                    {
                        var (hash, laenge) = HashDatei(info.FullName);
                        if (altHash.GetValueOrDefault(hash) is { } gleich && gleich.Groesse == laenge && KennungNoch(info.FullName, vorher) is var k && Wiederverwenden(gleich, q, rel, geaendert, k) is { } w2) { m.Dateien.Add(w2); continue; }
                    }
                    // 3. neu schreiben
                    SicherDatei sd;
                    if (!inTeilen)
                    {
                        ziel = Ziel(q, rel); if (File.Exists(ziel)) File.Delete(ziel);
                        using (var von = Oeffnen(info.FullName))
                        using (var nach = new FileStream(ziel, FileMode.CreateNew, FileAccess.Write)) sd = Kopieren(von, nach, q, rel, info);
                        File.SetLastWriteTimeUtc(ziel, info.LastWriteTimeUtc);
                        if (HashDatei(ziel) != (sd.Sha256, sd.Groesse)) throw new InvalidDataException($"Prüfung nach dem Sichern: „{rel}“ steht anders auf dem Ziel als gelesen (Laufwerk defekt?). Es wurde kein neuer Stand angelegt.");
                        sd.Geprueft = Zeit.Iso(jetzt);
                    }
                    else
                    {
                        Stream puffer; (puffer, sd) = Zwischenspeichern(info, q, rel);
                        using (puffer)
                            try
                            {
                                if (teil is not null && teil.Bytes + sd.Groesse > (TeilMaxTest ?? TeilMax)) { teile.Add(teil.Fertig(jetzt)); teil = null; }
                                teil ??= new TeilSchreiber(tmp, "teil-" + name["stand-".Length..] + "-" + (teile.Count + 1).ToString("0000", CultureInfo.InvariantCulture), passwort, wdh);
                                sd.Teil = teil.Name; sd.Eintrag = EintragName(q, rel);
                                var entry = teil.Zip.CreateEntry(sd.Eintrag, CompressionLevel.Optimal);
                                entry.LastWriteTime = info.LastWriteTimeUtc < new DateTime(1980, 1, 2) ? new DateTimeOffset(1980, 1, 2, 0, 0, 0, TimeSpan.Zero) : new DateTimeOffset(info.LastWriteTimeUtc);
                                using var nach = entry.Open(); puffer.Position = 0; puffer.CopyTo(nach, 1 << 16); teil.Bytes += sd.Groesse;
                            }
                            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new InvalidDataException(Abbruchgrund(e, tmp, null) ?? "Schreiben auf das Ziel ging nicht: " + e.Message + " Es wurde kein neuer Stand angelegt.", e); }
                    }
                    sd.Kennung = KennungNoch(info.FullName, vorher) is { Length: > 0 } kn ? kn : null;
                    m.Dateien.Add(sd); neuBytes += sd.Groesse;
                }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException)
                {
                    if (Abbruchgrund(e, tmp, quelle) is { } grund) throw new IOException(grund, e);
                    m.NichtGesichert.Add($"{rel}: {e.Message}"); if (ziel is not null) TeilWeg(ziel);
                }
            }
            if (teil is not null) { teile.Add(teil.Fertig(jetzt)); teil = null; }
            m.Vollstaendig = m.NichtGesichert.Count == 0;
            if (inTeilen)
            {
                m.Teile = teile;
                using (var inhalt = new TeilSchreiber(tmp, Path.GetFileNameWithoutExtension(InhaltName), passwort, wdh))
                {
                    using (var mf = new StreamWriter(inhalt.Zip.CreateEntry(ManifestName, CompressionLevel.Optimal).Open(), new UTF8Encoding(false))) mf.Write(ManifestText(m));
                    inhalt.Fertig(jetzt);
                }
                File.WriteAllText(Path.Combine(tmp, "LIESMICH.txt"), LiesmichText, new UTF8Encoding(true));
            }
            else
                using (var f = new FileStream(Path.Combine(tmp, ManifestName), FileMode.CreateNew, FileAccess.Write)) { f.Write(new UTF8Encoding(false).GetBytes(ManifestText(m))); f.Flush(true); }
            // letzte Prüfung vor dem echten Namen: jede Datei bzw. jeder Teil der Inhaltsliste ist da und hat die richtige Länge
            foreach (var t in teile) if (new FileInfo(TeilDatei(tmp, t.Name)) is not { Exists: true } f || f.Length != t.Laenge) throw new IOException($"Prüfung nach dem Sichern: „{t.Name}“ fehlt auf dem Ziel. Es wurde kein neuer Stand angelegt.");
            if (!inTeilen) foreach (var d in m.Dateien) if (new FileInfo(Path.Combine(tmp, DatenOrdner, d.Q.ToString(CultureInfo.InvariantCulture), d.Pfad.Replace('/', '\\'))) is not { Exists: true } f || f.Length != d.Groesse) throw new IOException($"Prüfung nach dem Sichern: „{d.Pfad}“ fehlt auf dem Ziel. Es wurde kein neuer Stand angelegt.");
            Directory.Move(tmp, fertig);
        }
        catch (Exception e) when (e is OperationCanceledException or IOException or UnauthorizedAccessException or CryptographicException or InvalidDataException)
        {
            teil?.Dispose(); var grund = e is IOException or UnauthorizedAccessException ? Abbruchgrund(e, dir, null) : null;
            Aufraeumen(tmp, audit, wer); // löscht nur die Namen im Zwischenstand – gemeinsam genutzte Daten gehören weiter den alten Ständen
            if (grund is not null && grund != e.Message) throw new IOException(grund, e);
            throw;
        }
        var stand = StaendeIn(dir).First(s => string.Equals(s.Pfad, fertig, StringComparison.OrdinalIgnoreCase));
        audit?.Append(wer.Name, "sicherung.lauf", $"{a.Name}: {m.Dateien.Count} Dateien, davon {Zeit.Groesse(neuBytes)} neu geschrieben, {m.NichtGesichert.Count} nicht gesichert → {stand.Name}");
        return new SicherErgebnis(stand, m.Dateien.Count, m.Dateien.Sum(d => d.Groesse), m.NichtGesichert) { NeuBytes = neuBytes, Hinweise = hinweise };
    }

    static readonly AsyncLocal<long?> _teilMaxTest = new();
    /// <summary>Nur Tests: kleinere Teile.</summary>
    public static long? TeilMaxTest { get => _teilMaxTest.Value; set => _teilMaxTest.Value = value; }

    /// <summary>Kennung nach dem Lesen: nur wenn sie noch dieselbe ist wie davor, passt sie sicher zum gelesenen Inhalt.</summary>
    static string KennungNoch(string datei, string vorher) => vorher.Length > 0 && Kennung(datei) == vorher ? vorher : "";
}
