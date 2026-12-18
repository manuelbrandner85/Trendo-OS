using System.Reflection.PortableExecutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Entwickeln.Setup;

/// <summary>T-0825a STUDIO-INSTALLER-01: alles, was ein Setup braucht. Der Programmordner selbst bleibt, wo er ist; Trendo liest ihn nur.</summary>
public sealed class IbBuch
{
    public int V { get; set; } = 1;
    public string Name { get; set; } = "";
    public string Version { get; set; } = "1.0.0";
    public string Herausgeber { get; set; } = "";
    public string Beschreibung { get; set; } = "";
    /// <summary>Bleibt über alle Versionen gleich, sonst erkennt Windows das Programm beim Aktualisieren nicht wieder.</summary>
    public string Kennung { get; set; } = "";
    public string Ordner { get; set; } = "";
    public string Haupt { get; set; } = "";
    /// <summary>Was nicht ins Setup kommt: Dateien und Ordner (Pfad ab dem Programmordner) oder Endungen wie *.log.</summary>
    public List<string> Ohne { get; set; } = ["*.pdb"];
    public bool Startmenue { get; set; } = true;
    public bool Desktop { get; set; }
    /// <summary>Nur für Inno Setup: für alle Benutzer (mit Administrator) statt nur für die angemeldete Person.</summary>
    public bool Alle { get; set; }
    public string Lizenz { get; set; } = "";
    public string Neuerungen { get; set; } = "";
    /// <summary>ICO-Datei als Base64.</summary>
    public string Symbol { get; set; } = "";
    public string Ansicht { get; set; } = "programm";
    public string AktivDatei { get; set; } = "";
}

public sealed record IbDatei(string Rel, long Groesse, DateTime Zeit, bool Dabei);
public sealed record IbExe(string Bauart, bool Fenster, bool DotNet, bool Signiert, string Version, string Produkt, string Firma);
public sealed record IbInventar(List<IbDatei> Dateien, List<string> Links, IbExe? Exe, bool Velopack, string Stand, bool ExeVelopack = false)
{
    public IEnumerable<IbDatei> Dabei => Dateien.Where(d => d.Dabei);
    public long Groesse => Dabei.Sum(d => d.Groesse);
}
/// <summary>Ein Punkt der Prüfung. Fehler sperren das Bauen. Ist <see cref="Datei"/> gesetzt, geht es um diese Datei.</summary>
public sealed record IbBefund(bool Fehler, string Text, string Ansicht, string Datei = "");

public static partial class Setupbuch
{
    public static readonly (string Id, string Name)[] Ansichten = [("programm", "Programm"), ("dateien", "Dateien"), ("installation", "Installation"), ("pruefung", "Prüfung"), ("bauen", "Setup")];
    public const long MaxGroesse = 1L << 30; public const int MaxDateien = 20_000;

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9]{0,40}(\.[A-Za-z0-9]{1,40}){0,3}\z")] private static partial Regex Kennungen();
    [GeneratedRegex(@"-----BEGIN [A-Z ]*PRIVATE KEY-----|\b(sk-[A-Za-z0-9_-]{20,}|ghp_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}|xox[abp]-[A-Za-z0-9-]{20,}|AKIA[0-9A-Z]{16}|AIza[0-9A-Za-z_-]{35})\b|(?i:\b(?:passwor[dt]|kennwort|pwd|api[_-]?key|client[_-]?secret|access[_-]?token)[""']?\s*[:=]\s*[""']?(?![""'\s,;}<{$%]|null\b|true\b|false\b|changeme\b)[^\s""',;]{6,})")] private static partial Regex Geheim();
    static readonly HashSet<string> TextEndung = [".txt", ".md", ".json", ".xml", ".config", ".ini", ".cfg", ".conf", ".env", ".yaml", ".yml", ".toml", ".properties", ".ps1", ".bat", ".cmd", ".sh", ".py", ".js", ".log", ".sql", ".pem"];
    static readonly HashSet<string> Schluessel = [".pfx", ".p12", ".snk", ".key", ".ppk", ".kdbx", ".jks", ".keystore"];

    public static JsonObject Json(IbBuch b) => BizJson.To(b);
    public static IbBuch Lesen(JsonObject d) { var b = BizJson.FromStreng<IbBuch>(d); if (b.V > 1) throw new InvalidDataException("Dieses Setup wurde mit einer neueren Fassung von Trendo gespeichert. Aktualisiere Trendo."); if (Struktur(b) is { } p) throw new InvalidDataException(p); return b; }
    public static string? Struktur(IbBuch b)
    {
        static bool Kurz(string? t, int max) => t is not null && t.Length <= max && !t.Any(char.IsControl);
        if (!Kurz(b.Name, 60) || !Kurz(b.Version, 40) || !Kurz(b.Herausgeber, 80) || !Kurz(b.Beschreibung, 300) || !Kurz(b.Kennung, 120) || !Kurz(b.Ordner, 300) || !Kurz(b.Haupt, 200) || !Kurz(b.AktivDatei, 300) || Ansichten.All(a => a.Id != b.Ansicht)) return "Die Angaben zum Setup sind ungültig oder zu lang.";
        if (b.Lizenz is not { Length: <= 200_000 } || b.Neuerungen is not { Length: <= 20_000 }) return "Lizenztext oder Neuerungen sind zu lang.";
        if (b.Ohne is not { Count: <= 500 } || b.Ohne.Any(o => !Kurz(o, 300) || o.Length == 0)) return "Die Liste der weggelassenen Dateien ist ungültig.";
        if (b.Symbol is not { Length: <= 1_500_000 } || b.Symbol.Length > 0 && !IcoOk(b.Symbol)) return "Das Symbol ist keine gültige ICO-Datei."; return null;
    }
    /// <summary>T-0825k P2: Auch die Maße in den Bildern selbst zählen. Ein kleines Bild mit riesigen Maßen würde beim Anzeigen den Speicher füllen.</summary>
    static bool IcoOk(string b64)
    {
        var b = new byte[b64.Length]; if (!Convert.TryFromBase64String(b64, b, out var n) || n <= 22 || b[0] != 0 || b[1] != 0 || b[2] != 1 || b[3] != 0 || b[4] is 0 or >= 30) return false;
        for (var i = 0; i < b[4]; i++)
        {
            var e = 6 + i * 16; if (e + 16 > n) return false; long ab = BitConverter.ToUInt32(b, e + 12); if (ab + 24 > n) return false; var p = (int)ab; var png = b[p] == 0x89 && b[p + 1] == 'P';
            var (w, h) = png ? (System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(p + 16)), System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(p + 20))) : (BitConverter.ToInt32(b, p + 4), BitConverter.ToInt32(b, p + 8)); if (w is < 0 or > 1024 || h is < 0 or > 2048) return false;
        }
        return true;
    }
    static readonly char[] Verboten = ['<', '>', ':', '"', '/', '\\', '|', '?', '*', '{', '}'];
    public static string KennungAus(IbBuch b) { static string T(string t) => string.Concat(EwText.Kennung(t, '-', "x").Split('-').Select(w => char.ToUpperInvariant(w[0]) + w[1..])); var n = b.Name.Length == 0 ? "" : T(b.Name); return b.Herausgeber.Length > 0 && n.Length > 0 ? T(b.Herausgeber) + "." + n : n; }

    // ---------------- Programmordner lesen ----------------

    static bool Weg(string rel, List<string> ohne) => ohne.Any(o => o.StartsWith("*.", StringComparison.Ordinal) ? rel.EndsWith(o[1..], StringComparison.OrdinalIgnoreCase) : rel.Equals(o.TrimEnd('/'), StringComparison.OrdinalIgnoreCase) || rel.StartsWith(o.TrimEnd('/') + "/", StringComparison.OrdinalIgnoreCase));
    public static IbInventar Einlesen(IbBuch b, CancellationToken ct = default)
    {
        if (!Directory.Exists(b.Ordner)) throw new DirectoryNotFoundException("Den Programmordner gibt es nicht mehr. Wähl ihn neu."); var l = new List<IbDatei>(); var links = new List<string>(); var offen = new Stack<string>([b.Ordner]);
        while (offen.TryPop(out var o)) foreach (var e in new DirectoryInfo(o).EnumerateFileSystemInfos("*", new EnumerationOptions { AttributesToSkip = 0, IgnoreInaccessible = false }))
        {
            ct.ThrowIfCancellationRequested(); var rel = Path.GetRelativePath(b.Ordner, e.FullName).Replace('\\', '/'); if (e.Attributes.HasFlag(FileAttributes.ReparsePoint)) { links.Add(rel); continue; } if (e is DirectoryInfo) { if (rel is not (".git" or ".vs")) offen.Push(e.FullName); continue; }
            var f = (FileInfo)e; l.Add(new(rel, f.Length, f.LastWriteTimeUtc, !Weg(rel, b.Ohne))); if (l.Count > MaxDateien) throw new InvalidDataException($"In diesem Ordner liegen mehr als {MaxDateien:N0} Dateien. Das ist kein fertiger Programmordner.");
        }
        l = [.. l.OrderBy(x => x.Rel, StringComparer.OrdinalIgnoreCase)]; IbExe? exe = null; var velo = false;
        if (l.Any(x => x.Rel.Equals(b.Haupt, StringComparison.OrdinalIgnoreCase))) { var p = Path.Combine(b.Ordner, b.Haupt); exe = Exe(p); if (new FileInfo(p).Length < 200_000_000) velo = File.ReadAllBytes(p).AsSpan().IndexOf("VelopackApp"u8) >= 0; }
        return Auswahl(new(l, links, exe, velo, "", velo), b.Ohne);
    }
    /// <summary>T-0825k B14: Wendet „Weglassen“ auf eine schon gelesene Liste an, ohne den Ordner noch einmal zu lesen.</summary>
    public static IbInventar Auswahl(IbInventar i, List<string> ohne)
    {
        var l = i.Dateien.Select(x => x with { Dabei = !Weg(x.Rel, ohne) }).ToList(); return i with { Dateien = l, Velopack = i.ExeVelopack || l.Any(x => x.Dabei && Path.GetFileName(x.Rel).Equals("Velopack.dll", StringComparison.OrdinalIgnoreCase)), Stand = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", l.Select(x => $"{x.Rel}|{x.Groesse}|{x.Zeit.Ticks}|{x.Dabei}"))))) };
    }
    /// <summary>Was steht in der EXE? Gelesen, nicht gestartet.</summary>
    public static IbExe? Exe(string datei)
    {
        try
        {
            using var s = File.OpenRead(datei); using var r = new PEReader(s); var h = r.PEHeaders; if (h.PEHeader is null) return null; var v = System.Diagnostics.FileVersionInfo.GetVersionInfo(datei); static string T(string? t) => t is null ? "" : new string([.. t.Trim().Where(c => !char.IsControl(c))]) is { Length: > 60 } l ? l[..60] : new string([.. t.Trim().Where(c => !char.IsControl(c))]);
            return new(h.CoffHeader.Machine switch { Machine.Amd64 => "x64", Machine.Arm64 => "arm64", Machine.I386 => r.HasMetadata && !h.CorHeader!.Flags.HasFlag(CorFlags.Requires32Bit) ? "x64" : "x86", _ => "unbekannt" }, h.PEHeader.Subsystem == Subsystem.WindowsGui, r.HasMetadata, h.PEHeader.CertificateTableDirectory.Size > 0, T(v.FileVersion), T(v.ProductName), T(v.CompanyName));
        }
        catch (Exception e) when (e is BadImageFormatException or IOException or UnauthorizedAccessException) { return null; }
    }
    /// <summary>Füllt leere Angaben aus der EXE: Hauptprogramm, Name, Version, Herausgeber.</summary>
    public static void Erkennen(IbBuch b, CancellationToken ct = default)
    {
        var l = Einlesen(b, ct).Dateien; static bool Hilfs(string n) => n is "createdump.exe" or "update.exe" or "setup.exe" || n.StartsWith("unins", StringComparison.Ordinal) || n.Contains("crash", StringComparison.Ordinal);
        if (l.All(x => !x.Rel.Equals(b.Haupt, StringComparison.OrdinalIgnoreCase))) b.Haupt = l.Where(x => x.Rel.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).OrderBy(x => x.Rel.Count(c => c == '/')).ThenBy(x => Hilfs(Path.GetFileName(x.Rel).ToLowerInvariant())).ThenByDescending(x => Exe(Path.Combine(b.Ordner, x.Rel))?.Fenster == true).ThenByDescending(x => x.Groesse).FirstOrDefault()?.Rel ?? "";
        if (b.Haupt.Length == 0) return; var e = Exe(Path.Combine(b.Ordner, b.Haupt)); static string Ohne(string t) => string.Concat(t.Where(c => !Verboten.Contains(c))).Trim();
        if (b.Name.Length == 0) b.Name = Ohne(e?.Produkt is { Length: > 0 } p ? p : Path.GetFileNameWithoutExtension(b.Haupt)); if (b.Herausgeber.Length == 0 && e?.Firma is { Length: > 0 } f && f != e.Produkt) b.Herausgeber = Ohne(f); if (b.Version == "1.0.0" && e is not null && Drei(e.Version) is { } v && v != "0.0.0") b.Version = v; if (b.Kennung.Length == 0) b.Kennung = KennungAus(b);
    }
    static string? Drei(string v) { var m = Regex.Match(v, @"^(\d+)\.(\d+)(?:\.(\d+))?"); if (!m.Success) return null; var t = $"{int.Parse(m.Groups[1].Value[..Math.Min(5, m.Groups[1].Length)])}.{int.Parse(m.Groups[2].Value[..Math.Min(5, m.Groups[2].Length)])}.{(m.Groups[3].Success ? int.Parse(m.Groups[3].Value[..Math.Min(5, m.Groups[3].Length)]) : 0)}"; return EwText.Version(t) ? t : null; }

    // ---------------- Prüfen ----------------

    public static string AnzeigeName(IbBuch b) => b.Name.Replace("&", "und", StringComparison.Ordinal);
    /// <summary>Schnelle Prüfung der Angaben und der Dateiliste.</summary>
    public static List<IbBefund> Pruefen(IbBuch b, IbInventar? inv)
    {
        var r = new List<IbBefund>(); void F(string t, string a, string d = "") => r.Add(new(true, t, a, d)); void H(string t, string a, string d = "") => r.Add(new(false, t, a, d));
        if (b.Ordner.Length == 0) { F("Wähl den Ordner mit deinem fertigen Programm.", "programm"); return r; } if (inv is null) { F("Der Programmordner ist nicht lesbar. Wähl ihn neu.", "programm"); return r; }
        if (b.Name.Trim().Length == 0) F("Der Name des Programms fehlt.", "programm"); else if (b.Name.IndexOfAny(Verboten) >= 0 || b.Name.EndsWith('.') || EwText.Geraetename(b.Name)) F("Im Namen gehen < > : \" / \\ | ? * { } nicht.", "programm"); else if (b.Name.Contains('&')) H($"Im Setup heißt das Programm „{AnzeigeName(b)}“. Das Werkzeug vpk kommt mit & nicht zurecht.", "programm");
        if (!EwText.Version(b.Version)) F("Die Version braucht drei Zahlen, zum Beispiel 1.0.0.", "programm"); if (!Kennungen().IsMatch(b.Kennung)) F("Die Kennung besteht aus Buchstaben, Ziffern und Punkten, zum Beispiel ErikaMuster.Notizen.", "programm"); if (b.Herausgeber.Trim().Length == 0) F("Der Herausgeber fehlt. Windows zeigt ihn in der Liste der installierten Programme.", "programm"); else if (b.Herausgeber.IndexOfAny(['{', '}', '<', '>', '&', '"']) >= 0) F("Im Herausgeber gehen { } < > & \" nicht.", "programm");
        if (inv.Exe is null) F(b.Haupt.Length == 0 ? "Im Ordner liegt keine EXE. Wähl den Ordner mit dem fertig gebauten Programm." : $"„{b.Haupt}“ ist kein Windows-Programm oder fehlt.", "programm"); else if (inv.Dateien.First(d => d.Rel.Equals(b.Haupt, StringComparison.OrdinalIgnoreCase)).Dabei == false) F($"Das Hauptprogramm „{b.Haupt}“ ist weggelassen.", "dateien", b.Haupt); else if (inv.Exe.Bauart == "unbekannt") F("Diese Bauart der EXE kennt Trendo nicht.", "programm");
        if (inv.Groesse > MaxGroesse) F("Das Programm ist größer als 1 GB. Lass Dateien weg, die niemand braucht.", "dateien"); else if (inv.Groesse > 300 << 20) H($"Das Programm ist {inv.Groesse >> 20} MB groß. Das Herunterladen dauert entsprechend.", "dateien");
        foreach (var l in inv.Links.Take(20)) H($"„{l}“ ist eine Verknüpfung und kommt nicht mit.", "dateien");
        foreach (var d in inv.Dabei) { var n = Path.GetFileName(d.Rel).ToLowerInvariant(); if (Schluessel.Contains(Path.GetExtension(n)) || n is ".env" or "id_rsa" or "id_ed25519" or ".npmrc" or ".git-credentials" || n.StartsWith(".env.", StringComparison.Ordinal)) F($"„{d.Rel}“ ist eine Datei für Schlüssel oder Zugangsdaten. Lass sie weg.", "dateien", d.Rel); else if (Path.GetExtension(n) is ".log" or ".tmp" or ".bak" or ".user" or ".suo" or ".dmp") H($"„{d.Rel}“ braucht beim Nutzer niemand.", "dateien", d.Rel); else if (n is "vcruntime140d.dll" or "ucrtbased.dll") F($"„{d.Rel}“ gehört zu einem Debug-Bau und darf nicht weitergegeben werden. Bau dein Programm als Release.", "dateien", d.Rel); if (Reserviert(d.Rel)) F($"„{d.Rel}“ heißt wie eine Datei, die das Setup selbst anlegt.", "dateien", d.Rel); }
        if (inv.Exe is { } e)
        {
            Fehlende(b, inv, r); if (Drei(e.Version) is { } v && EwText.Version(b.Version) && v != b.Version) H($"Die EXE sagt Version {v}, das Setup {b.Version}.", "programm"); if (!inv.Velopack) H("Automatische Updates gehen nur mit Velopack im Programm. Ohne bekommt man eine neue Version, indem man das neue Setup startet.", "installation"); H("Das schnelle Setup ersetzt beim Aktualisieren den ganzen Programmordner. Speichert dein Programm Daten neben der EXE, sind sie danach weg. Nimm dafür %AppData%.", "installation");
        }
        if (b.Symbol.Length == 0) H("Das Programm hat noch kein eigenes Symbol.", "programm"); if (b.Lizenz.Trim().Length == 0) H("Es fehlt ein Lizenztext. Er sagt, was andere mit deinem Programm tun dürfen.", "installation");
        H("Das Setup ist nicht signiert. Windows warnt beim ersten Start vor einem unbekannten Herausgeber (SmartScreen). Dagegen hilft nur ein eigenes Zertifikat zum Signieren.", "bauen"); return r;
    }
    static bool Reserviert(string rel) => rel.ToLowerInvariant() is "sq.version" or "squirrel.exe" || rel.EndsWith(SetupBau.StarterEnde, StringComparison.OrdinalIgnoreCase) || rel.EndsWith("_ExecutionStub.exe", StringComparison.OrdinalIgnoreCase);
    /// <summary>.NET-Programme nennen in *.deps.json jede Datei, die sie brauchen.</summary>
    static void Fehlende(IbBuch b, IbInventar inv, List<IbBefund> r)
    {
        var stamm = b.Haupt[..^Path.GetExtension(b.Haupt).Length]; var ordner = b.Haupt.Contains('/') ? b.Haupt[..(b.Haupt.LastIndexOf('/') + 1)] : ""; var da = inv.Dabei.Select(d => d.Rel).ToHashSet(StringComparer.OrdinalIgnoreCase); JsonObject? J(string ende) { var f = Path.Combine(b.Ordner, stamm + ende); if (!File.Exists(f) || new FileInfo(f).Length > 20_000_000) return null; try { return JsonNode.Parse(File.ReadAllText(f), null, new JsonDocumentOptions { MaxDepth = 32, CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject; } catch (Exception e) when (e is JsonException or IOException) { r.Add(new(true, $"„{stamm + ende}“ ist beschädigt.", "dateien", stamm + ende)); return null; } }
        if (J(".runtimeconfig.json") is { } k)
        {
            if (!da.Contains(stamm + ".dll")) r.Add(new(true, $"„{stamm}.dll“ fehlt. Ohne diese Datei startet das Programm nicht.", "dateien", stamm + ".dll"));
            var o = k["runtimeOptions"] as JsonObject; var f = (o?["framework"] as JsonObject)?["name"]?.ToString() is { } n ? $"{(n.Contains("Desktop") ? ".NET Desktop" : ".NET")} {(o["framework"] as JsonObject)?["version"]}" : o?["frameworks"] is JsonArray { Count: > 0 } ? ".NET" : null; if (f is not null) r.Add(new(false, $"Das Programm braucht {f} auf dem PC des Nutzers. Veröffentliche es eigenständig (self-contained), dann läuft es überall.", "programm"));
        }
        else if (inv.Dateien.Any(d => d.Rel.Equals(stamm + ".dll", StringComparison.OrdinalIgnoreCase)) && inv.Dateien.Any(d => d.Rel.Equals(stamm + ".deps.json", StringComparison.OrdinalIgnoreCase)) && !File.Exists(Path.Combine(b.Ordner, stamm + ".runtimeconfig.json"))) r.Add(new(true, $"„{stamm}.runtimeconfig.json“ fehlt. Ohne diese Datei startet das Programm nicht.", "dateien"));
        if (J(".deps.json") is not { } j || j["targets"] is not JsonObject ziele) return; var fehlt = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (_, ziel) in ziele) if (ziel is JsonObject zo) foreach (var (_, paket) in zo) foreach (var art in new[] { "runtime", "native" }) if ((paket as JsonObject)?[art] is JsonObject dateien) foreach (var (p, _) in dateien) { var n = Path.GetFileName(p); if (n != "_._" && !da.Contains(ordner + n) && !da.Contains(ordner + p)) fehlt.Add(n); }
        foreach (var n in fehlt.Take(15)) r.Add(new(true, $"„{n}“ fehlt, das Programm braucht diese Datei.", "dateien", ordner + n)); if (fehlt.Count > 15) r.Add(new(true, $"Dazu fehlen {fehlt.Count - 15} weitere Dateien. Veröffentliche das Programm neu.", "dateien"));
    }

    /// <summary>Gründliche Prüfung: liest jede Datei und sucht Zugangsdaten und den Namen der angemeldeten Person. Der Fund selbst wird nie gezeigt.</summary>
    public static List<IbBefund> Durchsuchen(IbBuch b, IbInventar inv, CancellationToken ct, string? benutzer = null)
    {
        var r = new List<IbBefund>(); var wer = benutzer ?? Environment.UserName;
        foreach (var d in inv.Dabei)
        {
            ct.ThrowIfCancellationRequested(); if (d.Groesse is 0 or > 300_000_000) continue; var t = File.ReadAllBytes(Path.Combine(b.Ordner, d.Rel)); if (d.Groesse < 2_000_000 && TextEndung.Contains(Path.GetExtension(d.Rel).ToLowerInvariant())) { var s = t is [0xFF, 0xFE, ..] ? Encoding.Unicode.GetString(t) : Encoding.UTF8.GetString(t); if (Geheim().IsMatch(s)) r.Add(new(true, $"In „{d.Rel}“ stehen Zugangsdaten. Nimm sie heraus oder lass die Datei weg.", "dateien", d.Rel)); }
            if (wer.Length > 1 && Nutzerpfad(t, wer)) r.Add(new(false, $"In „{d.Rel}“ steht dein Benutzerordner. Wer das Programm hat, kann deinen Windows-Namen lesen.", "dateien", d.Rel)); if (r.Count >= 100) break;
        }
        return r;
    }
    public static bool Nutzerpfad(ReadOnlySpan<byte> t, string wer)
    {
        foreach (var e in new[] { Encoding.UTF8, Encoding.Unicode }) foreach (var teil in new[] { "sers\\", "sers/", "SERS\\", "sers\\\\" })
        {
            var m = e.GetBytes(teil); var n = e.GetByteCount(wer); var rest = t; int i; while ((i = rest.IndexOf(m)) >= 0) { rest = rest[(i + m.Length)..]; if (rest.Length < n) break; if (!e.GetString(rest[..n]).Equals(wer, StringComparison.OrdinalIgnoreCase)) continue; var ende = rest[n..]; if (ende.Length == 0 || !char.IsAsciiLetterOrDigit((char)ende[0])) return true; }
        }
        return false;
    }
}
