using System.Globalization;
using System.Text.RegularExpressions;
using Trendo.Core.Business;

namespace Trendo.Core.Sys.Sichern;

// ===================== T-0821c „Daten sichern“ (Etappe 0.9.139 System): gemeinsame Bausteine für
// STUDIO-FILESYNC-01 „Dateien synchronisieren“ und STUDIO-BACKUP-01 „Sicherung & Wiederherstellen“ =====================

/// <summary>Systemschicht „Papierkorb“: Die Studios löschen nie endgültig. Was beim Abgleich wegfällt oder überschrieben wird und was die Aufbewahrung
/// aussortiert, wandert über diese Schnittstelle in den Papierkorb von Windows. Tests setzen einen Ersatz ein (<see cref="OrdnerPapierkorb"/>),
/// damit nie der echte Papierkorb berührt wird.</summary>
public interface IPapierkorb
{
    /// <summary>Warum ein Element hier NICHT in den Papierkorb ginge (z. B. USB-Stick ohne Papierkorb, „Dateien sofort löschen“) – oder null, wenn es geht.</summary>
    string? Problem(string pfad);
    /// <summary>Element in den Papierkorb legen. Wirft, wenn das nicht geht – es wird dann nichts gelöscht.</summary>
    void Wegwerfen(string pfad);
}

/// <summary>Test- und Ersatz-Papierkorb: verschiebt in einen eigenen Ordner (rückholbar), nie in den Papierkorb von Windows.
/// <paramref name="ohneKorb"/>: Pfade, für die es „keinen Papierkorb“ geben soll (z. B. ein nachgebildeter USB-Stick).</summary>
public sealed class OrdnerPapierkorb(string ordner, Func<string, bool>? ohneKorb = null) : IPapierkorb
{
    public string Ordner { get; } = Directory.CreateDirectory(ordner).FullName;
    public List<string> Weggeworfen { get; } = [];
    public string? Problem(string pfad) => ohneKorb?.Invoke(pfad) == true ? "auf diesem Laufwerk gibt es keinen Papierkorb" : null;
    public void Wegwerfen(string pfad)
    {
        if (Problem(pfad) is { } p) throw new IOException($"„{Path.GetFileName(pfad)}“ kann nicht in den Papierkorb: {p}. Es wurde nichts gelöscht.");
        var ziel = Path.Combine(Ordner, Guid.NewGuid().ToString("N")[..8] + "-" + Path.GetFileName(pfad.TrimEnd('\\', '/')));
        if (Directory.Exists(pfad)) Directory.Move(pfad, ziel); else File.Move(pfad, ziel);
        Weggeworfen.Add(Path.GetFullPath(pfad));
    }
}

/// <summary>Ausschluss- und Einschlussmuster wie in Profi-Abgleichprogrammen: „*.tmp“, „~$*“, „Thumbs.db“, „node_modules\“ (Ordner, mit Schrägstrich am Ende),
/// „Fotos\Roh\“ (Ordner relativ zur Wurzel). Groß/klein egal. Ein Muster ist nur ein Name oder ein relativer Pfad – nie ein Laufwerk, „..“ oder ein Netzpfad.</summary>
public sealed class DateiFilter
{
    readonly List<(Regex Rx, bool NurOrdner, bool MitPfad)> _aus = [];
    readonly List<(Regex Rx, bool NurOrdner, bool MitPfad)> _ein = [];

    public DateiFilter(IEnumerable<string>? ausschliessen, IEnumerable<string>? nurDiese = null)
    {
        foreach (var m in ausschliessen ?? []) if (Muster(m) is { } x) _aus.Add(x);
        foreach (var m in nurDiese ?? []) if (Muster(m) is { } x) _ein.Add(x);
    }

    /// <summary>Höchstens so viele Muster je Liste.</summary>
    public const int MaxMuster = 40;

    /// <summary>Warum ein Muster ungültig ist – oder null. Gilt für Eingaben der Person, fremde Profile und KI-Vorschläge.</summary>
    public static string? MusterProblem(string? muster)
    {
        var m = (muster ?? "").Trim();
        if (m.Length == 0) return "Das Muster ist leer.";
        if (m.Length > 80) return $"„{m[..20]}…“ ist zu lang (höchstens 80 Zeichen).";
        if (m.Any(char.IsControl)) return "Das Muster enthält Steuerzeichen.";
        if (m.Contains(':') || m.StartsWith('\\') || m.StartsWith('/')) return $"„{m}“ ist ein Pfad mit Laufwerk oder Wurzel – erlaubt sind nur Namen wie „*.tmp“ oder Ordner wie „Cache\\“.";
        if (m.Replace('/', '\\').Split('\\').Any(t => t is ".." or ".")) return $"„{m}“ enthält „..“ – das ist als Muster nicht erlaubt.";
        if (m.IndexOfAny(['<', '>', '"', '|']) >= 0) return $"„{m}“ enthält Zeichen, die in Dateinamen nicht vorkommen.";
        if (m.Trim('*', '?', '\\', '/', '.').Length == 0) return $"„{m}“ würde alles treffen – bitte genauer angeben.";
        return null;
    }

    static (Regex, bool, bool)? Muster(string? roh)
    {
        if (MusterProblem(roh) is not null) return null;
        var m = roh!.Trim().Replace('/', '\\');
        var nurOrdner = m.EndsWith('\\'); m = m.TrimEnd('\\');
        var mitPfad = m.Contains('\\');
        var rx = "^" + Regex.Escape(m).Replace(@"\*", "[^\\\\]*").Replace(@"\?", "[^\\\\]") + "$";
        return (new Regex(rx, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), nurOrdner, mitPfad);
    }

    static bool Trifft(List<(Regex Rx, bool NurOrdner, bool MitPfad)> liste, string relativ, bool istOrdner)
    {
        var name = relativ[(relativ.LastIndexOf('\\') + 1)..];
        foreach (var (rx, nurOrdner, mitPfad) in liste)
        {
            if (nurOrdner && !istOrdner) continue;
            if (rx.IsMatch(mitPfad ? relativ : name)) return true;
        }
        return false;
    }

    /// <summary>Wird ein Ordner (relativer Pfad mit „\“) übersprungen? Dann auch alles darin.</summary>
    public bool OrdnerAus(string relativ) => Trifft(_aus, relativ, true);

    /// <summary>Gehört eine Datei (relativer Pfad mit „\“) dazu? Ausschluss gewinnt; gibt es Einschlussmuster, muss eines passen.</summary>
    public bool DateiDabei(string relativ) => !Trifft(_aus, relativ, false) && (_ein.Count == 0 || Trifft(_ein, relativ, false));
}

/// <summary>Regeln für Ordner, die ein Abgleich oder eine Sicherung beschreiben darf, und für relative Pfade aus fremden Daten (Sicherungsverzeichnis, Profil).</summary>
public static class SicherPfade
{
    static readonly string[] Geraetenamen = ["CON", "PRN", "AUX", "NUL", "CONIN$", "CONOUT$", "CLOCK$"];

    /// <summary>Ordner, die Trendo hier nie beschreibt oder leert: Windows, Programme, ProgramData, Laufwerkswurzeln, das Benutzerprofil selbst
    /// (Unterordner wie Dokumente gehen) und Trendos eigener Datenordner. Austauschbar nur für Tests.</summary>
    public static Func<IReadOnlyList<string>> Gesperrt { get; set; } = () =>
    [
        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrendoOS"),
    ];

    static string Norm(string p) => Path.GetFullPath(p).TrimEnd('\\', '/');

    /// <summary>Liegt <paramref name="kind"/> in <paramref name="eltern"/> (oder ist es)?</summary>
    public static bool Innerhalb(string kind, string eltern)
    {
        var k = Norm(kind) + "\\"; var e = Norm(eltern) + "\\";
        return k.StartsWith(e, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Warum ein Ordner als Quelle oder Ziel nicht geht – oder null. Prüft zuerst wie <see cref="SichererPfad"/> (kein Netz, kein Gerät, kein „..“),
    /// dann gesperrte Systemorte. <paramref name="schreiben"/>: Trendo schreibt oder löscht dort (Ziel); Lesen aus Programmordnern bleibt erlaubt.</summary>
    public static string? OrdnerProblem(string? pfad, bool schreiben, out string voll)
    {
        if (SichererPfad.Grund(pfad, null, out voll) is { } g) return g;
        var v = Norm(voll);
        if (Path.GetPathRoot(voll) is { } wurzel && string.Equals(v, wurzel.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase) && schreiben)
            return $"„{voll}“ ist ein ganzes Laufwerk. Bitte einen Ordner darauf wählen, z. B. „{wurzel}Sicherung“.";
        if (schreiben)
        {
            foreach (var s in Gesperrt().Where(x => x.Length > 0))
            {
                if (Innerhalb(v, s)) return $"In „{s}“ schreibt Trendo nicht – das ist ein Ordner von Windows, von Programmen oder von Trendo selbst.";
                // T-0821c (Lehre Paket a): die Sperre wirkt in beide Richtungen – ein Ordner, der einen gesperrten Ordner enthält, ist selbst gesperrt
                if (Innerhalb(s, v)) return $"„{v}“ enthält „{s}“ – dort schreibt Trendo nicht. Bitte einen Ordner wählen, der keine Ordner von Windows, Programmen oder Trendo enthält.";
            }
            var profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (profil.Length > 0 && Innerhalb(profil, v)) // das Profil selbst oder ein Ordner darüber (z. B. der Ordner aller Benutzer)
                return "Das ganze Benutzerprofil (oder ein Ordner, der es enthält) als Ziel geht nicht – bitte einen Ordner darin wählen (z. B. Dokumente).";
        }
        voll = v;
        return null;
    }

    /// <summary>Ein relativer Pfad aus fremden Daten (Verzeichnis einer Sicherung, Abgleichstand): nur Namen mit „\“ oder „/“ getrennt, kein Laufwerk,
    /// keine Wurzel, kein „..“, keine Datenströme, keine Gerätenamen, keine Steuerzeichen, kein Punkt/Leerzeichen am Ende eines Teils.
    /// Gibt den Pfad mit „\“ zurück – oder null.</summary>
    public static string? Relativ(string? pfad)
    {
        var p = (pfad ?? "").Replace('/', '\\');
        if (p.Length == 0 || p.Length > 2000 || p.StartsWith('\\') || p.Contains(':') || p.Any(char.IsControl)) return null;
        if (p.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || p.IndexOfAny(['*', '?', '<', '>', '"', '|']) >= 0) return null;
        var teile = p.Split('\\');
        foreach (var t in teile)
        {
            if (t.Length == 0 || t is "." or ".." || t.EndsWith(' ') || t.EndsWith('.')) return null;
            var stamm = (t.Contains('.') ? t[..t.IndexOf('.')] : t).ToUpperInvariant();
            if (Geraetenamen.Contains(stamm) || stamm.Length == 4 && (stamm.StartsWith("COM", StringComparison.Ordinal) || stamm.StartsWith("LPT", StringComparison.Ordinal)) && char.IsAsciiDigit(stamm[3])) return null;
        }
        return string.Join('\\', teile);
    }

    /// <summary>T-0821c (Lehre Paket a): erster vorhandene Ordner von <paramref name="pfad"/> (falls selbst ein Ordner) aufwärts bis einschließlich <paramref name="wurzel"/>,
    /// der eine Verknüpfung (Junction, symbolischer Link) ist – oder null. Liegt der Pfad nicht in der Wurzel, kommt der Pfad selbst zurück (also nie „in Ordnung“).
    /// Schützt davor, dass ein seit der Vorschau eingeschobener Verknüpfungsordner Schreiben oder Löschen nach außerhalb lenkt.</summary>
    public static string? VerknuepfungAufDemWeg(string wurzel, string pfad)
    {
        var w = Norm(wurzel); var p = Path.GetFullPath(pfad);
        if (!Innerhalb(p, w)) return p;
        for (var d = Directory.Exists(p) ? p : Path.GetDirectoryName(p); d is not null && Innerhalb(d, w); d = Path.GetDirectoryName(d))
            if (Directory.Exists(d) && File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint)) return d;
        return null;
    }

    /// <summary>Ziel unterhalb einer Wurzel aus einem relativen Pfad fremder Herkunft – oder null, wenn der Pfad unzulässig ist oder hinausführt.</summary>
    public static string? Unter(string wurzel, string? relativ)
    {
        if (Relativ(relativ) is not { } r) return null;
        var w = Norm(wurzel);
        var ziel = Path.GetFullPath(Path.Combine(w, r));
        return Innerhalb(ziel, w) && !string.Equals(Norm(ziel), w, StringComparison.OrdinalIgnoreCase) ? ziel : null;
    }
}

/// <summary>Zeitangaben mit Zeitzone (Etappe System, Regel „Zeit“): gespeichert wird immer UTC mit „Z“, angezeigt in der Zeitzone des PCs mit Abstand zu UTC.
/// So bleibt die Reihenfolge auch über die Zeitumstellung richtig (in der Oktober-Nacht gibt es 02:30 Uhr zweimal).</summary>
public static class Zeit
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    /// <summary>Zeitzone der Anzeige; Tests setzen eine feste Zone.</summary>
    public static Func<TimeZoneInfo> Zone { get; set; } = () => TimeZoneInfo.Local;

    public static string Iso(DateTimeOffset t) => t.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
    public static DateTimeOffset? Lesen(string? s) =>
        DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var t) ? t : null;

    /// <summary>„06.12.2026 14:05 (UTC+01:00)“ – Ortszeit des PCs mit Abstand zu UTC.</summary>
    public static string Text(DateTimeOffset t)
    {
        var lokal = TimeZoneInfo.ConvertTime(t, Zone());
        var o = lokal.Offset; var vz = o < TimeSpan.Zero ? "−" : "+";
        return lokal.ToString("dd.MM.yyyy HH:mm", De) + $" (UTC{vz}{Math.Abs(o.Hours):00}:{Math.Abs(o.Minutes):00})";
    }

    /// <summary>Kurzform für Tabellen: „06.12.2026 14:05“ in Ortszeit.</summary>
    public static string Kurz(DateTimeOffset t) => TimeZoneInfo.ConvertTime(t, Zone()).ToString("dd.MM.yyyy HH:mm", De);

    /// <summary>Lokaler Kalendertag in der Anzeige-Zeitzone (für „je Tag/Monat behalten“).</summary>
    public static DateOnly Tag(DateTimeOffset t) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t, Zone()).DateTime);

    public static string Groesse(long b) => b switch
    {
        < 1024 => b.ToString(De) + " Byte",
        < 1024 * 1024 => (b / 1024d).ToString("0.#", De) + " KB",
        < 1024L * 1024 * 1024 => (b / 1024d / 1024).ToString("0.#", De) + " MB",
        _ => (b / 1024d / 1024 / 1024).ToString("0.##", De) + " GB",
    };
}

/// <summary>Prüfung des Protokolls nach einem Claude-Schritt: Das Protokoll schreibt nur Trendo selbst. Bestätigte Aktionen (z. B. „Ja, synchronisieren“ über die
/// Platte) legen neue Zeilen vorne an; nur Zeilen, die Trendo im selben Programm geschrieben hat (<c>eigene</c>, nur im Arbeitsspeicher), dürfen dazukommen.
/// Alte Zeilen bleiben unverändert in derselben Reihenfolge – am Ende dürfen nur die ältesten über der Höchstzahl wegfallen.</summary>
public static class Protokollzeilen
{
    /// <summary>Anzahl der neu von Trendo geschriebenen Zeilen – oder null, wenn etwas anderes am Protokoll geändert wurde.</summary>
    public static int? NeuVonTrendo(IReadOnlyList<string> vorher, IReadOnlyList<string> nachher, IReadOnlySet<string>? eigene, int max)
    {
        for (var neu = 0; neu <= nachher.Count; neu++)
        {
            if (neu > 0 && eigene?.Contains(nachher[neu - 1]) != true) return null; // vorne steht eine Zeile, die Trendo nicht geschrieben hat
            var alt = nachher.Count - neu;
            if (alt > vorher.Count || alt < vorher.Count && nachher.Count < max) continue; // weggefallen sind nur die ältesten, und nur wenn das Protokoll voll ist
            var gleich = true;
            for (var i = 0; i < alt && gleich; i++) gleich = nachher[neu + i] == vorher[i];
            if (gleich) return neu;
        }
        return null;
    }
}
