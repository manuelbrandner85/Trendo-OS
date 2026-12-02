using Trendo.Core.Shell;

namespace Trendo.Core;

/// <summary>T-0806 (N2): Dateioperationen für den Dateibaum im Code-Editor und in „Code mit KI“ – Neue Datei, Neuer Ordner, Umbenennen,
/// Löschen (nur in den Papierkorb), Pfad kopieren. Alles nur innerhalb des geöffneten Projektordners: kein Ausbruch per „..“, absolutem Pfad
/// oder Verknüpfung (Junction, symbolische Verknüpfung). Fehler sind verständliche Sätze mit „Was tun“.</summary>
public static partial class CodeTreeOps
{
    /// <summary>Fehler einer Baum-Aktion: Satz für die Person und was sie tun kann.</summary>
    public sealed class Problem(string sentence, string whatToDo) : InvalidOperationException(sentence + " Was tun: " + whatToDo)
    {
        public string Sentence { get; } = sentence;
        public string WhatToDo { get; } = whatToDo;
    }

    static readonly char[] Bad = ['\\', '/', ':', '*', '?', '"', '<', '>', '|'];
    static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "COM0", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT0", "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
        "COM¹", "COM²", "COM³", "LPT¹", "LPT²", "LPT³", "CONIN$", "CONOUT$", // Gegenprüfung H2: hochgestellte Ziffern und Konsolen-Geräte
    };

    /// <summary>Ist der Name als Datei- oder Ordnername gültig (auf allen drei Systemen)? Null = ja, sonst das Problem mit „Was tun“.</summary>
    public static Problem? NameProblem(string? name)
    {
        var n = name ?? "";
        if (n.Trim().Length == 0) return new("Der Name ist leer.", "einen Namen eingeben, z. B. „hallo.py“.");
        if (n is "." or ".." || n.Trim() is "." or "..") return new($"„{n}“ ist kein erlaubter Name.", "einen richtigen Namen eingeben, z. B. „neu.txt“.");
        if (n.IndexOfAny(['\\', '/']) >= 0) return new("Ein Name darf keinen Schrägstrich enthalten.", "nur den Namen eingeben – Unterordner legst du mit „Neuer Ordner“ an.");
        if (n.IndexOfAny(Bad) >= 0 || n.Any(c => c < 32)) return new("Der Name enthält ein Zeichen, das Windows nicht erlaubt: \\ / : * ? \" < > |", "diese Zeichen weglassen oder durch „-“ ersetzen.");
        if (n != n.TrimEnd() || n.EndsWith('.')) return new("Ein Name darf nicht mit einem Punkt oder Leerzeichen enden.", "den Punkt bzw. das Leerzeichen am Ende entfernen.");
        if (n != n.TrimStart()) return new("Ein Name darf nicht mit einem Leerzeichen beginnen.", "das Leerzeichen am Anfang entfernen.");
        var stem = n.Split('.')[0].TrimEnd(' ', '.'); // Gegenprüfung H2: „nul .txt“ – Windows schneidet Leerzeichen und Punkte am Ende des Stamms ab
        if (Reserved.Contains(stem)) return new($"„{stem}“ ist unter Windows ein reservierter Name (Gerät).", "einen anderen Namen wählen, z. B. „" + stem.ToLowerInvariant() + "-datei" + System.IO.Path.GetExtension(n) + "“.");
        if (n.Length > 255) return new("Der Name ist zu lang (höchstens 255 Zeichen).", "einen kürzeren Namen wählen.");
        return null;
    }

    /// <summary>Volle Lage eines Elements im Projekt – nur, wenn es wirklich im Projektordner liegt und der Weg dorthin über keine Verknüpfung
    /// (Junction, symbolische Verknüpfung) führt. Das Element selbst darf eine Verknüpfung sein, wenn <paramref name="allowLinkItself"/> gilt.</summary>
    public static string Inside(string root, string path, bool allowLinkItself = false)
    {
        var r = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(root));
        var rp = r.EndsWith(System.IO.Path.DirectorySeparatorChar) ? r : r + System.IO.Path.DirectorySeparatorChar; // Gegenprüfung H1: Laufwerkswurzel „D:\“ behält ihren Trenner
        var full = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(System.IO.Path.IsPathRooted(path) ? path : System.IO.Path.Combine(r, path)));
        var cmp = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        if (!string.Equals(full, r, cmp) && !full.StartsWith(rp, cmp))
            throw new Problem("Das liegt außerhalb des geöffneten Projekts.", "nur Dateien und Ordner im Projektordner bearbeiten – andere Orte im Programm „Dateien“.");
        // Jeder Ordner zwischen Projekt und Ziel: keine Verknüpfung (sonst landet man woanders, z. B. über eine Junction auf C:\Windows)
        var rel = System.IO.Path.GetRelativePath(r, full);
        if (rel == ".") return full;
        // Gegenprüfung H3: „a.txt:strom“ (verdeckter Datenstrom unter Windows) ist keine Datei im Baum
        if (rel.Contains(':')) throw new Problem("Ein Name darf keinen Doppelpunkt enthalten.", "den Doppelpunkt weglassen oder durch „-“ ersetzen.");
        var parts = rel.Split(System.IO.Path.DirectorySeparatorChar);
        var cur = r;
        for (var i = 0; i < parts.Length; i++)
        {
            cur = System.IO.Path.Combine(cur, parts[i]);
            var last = i == parts.Length - 1;
            if (last && allowLinkItself) break;
            FileSystemInfo fi = Directory.Exists(cur) ? new DirectoryInfo(cur) : new FileInfo(cur);
            if (fi.Exists && (fi.Attributes.HasFlag(FileAttributes.ReparsePoint) || fi.LinkTarget is not null))
                throw new Problem($"„{fi.Name}“ ist eine Verknüpfung auf einen anderen Ort – dort ändert der Dateibaum nichts.", "die Dateien am eigentlichen Ort bearbeiten, z. B. im Programm „Dateien“.");
        }
        return full;
    }

    /// <summary>Ordner, in dem „Neue Datei“/„Neuer Ordner“ anlegt: der gewählte Ordner, beim Klick auf eine Datei deren Ordner, sonst das Projekt.</summary>
    public static string TargetDir(string root, string? selected)
    {
        if (selected is null) return Inside(root, root);
        var full = Inside(root, selected);
        return Directory.Exists(full) ? full : Inside(root, System.IO.Path.GetDirectoryName(full)!);
    }

    static Problem Exists(string name, string dir, string root) =>
        new($"„{name}“ gibt es in „{DirLabel(dir, root)}“ schon.", $"einen anderen Namen wählen, z. B. „{Suggest(dir, name)}“.");

    static string DirLabel(string dir, string root) => System.IO.Path.GetRelativePath(root, dir) is "." ? System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(root)) : System.IO.Path.GetRelativePath(root, dir);

    /// <summary>Freier Name im Ordner: „name (2).ext“, „name (3).ext“ …</summary>
    public static string Suggest(string dir, string name)
    {
        var stem = System.IO.Path.GetFileNameWithoutExtension(name); var ext = System.IO.Path.GetExtension(name);
        for (var i = 2; ; i++) { var n = $"{stem} ({i}){ext}"; if (!File.Exists(System.IO.Path.Combine(dir, n)) && !Directory.Exists(System.IO.Path.Combine(dir, n))) return n; }
    }

    static bool Taken(string p) => File.Exists(p) || Directory.Exists(p);

    /// <summary>Neue, leere Datei im Ordner <paramref name="dir"/> (im Projekt). Rückgabe: volle Lage.</summary>
    public static string NewFile(string root, string dir, string name)
    {
        if (NameProblem(name) is { } p) throw p;
        var d = TargetDir(root, dir);
        var full = Inside(root, System.IO.Path.Combine(d, name));
        if (Taken(full)) throw Exists(name, d, root);
        using (new FileStream(full, FileMode.CreateNew, FileAccess.Write)) { } // CreateNew: nie eine vorhandene Datei überschreiben
        return full;
    }

    /// <summary>Neuer Ordner im Ordner <paramref name="dir"/> (im Projekt). Rückgabe: volle Lage.</summary>
    public static string NewFolder(string root, string dir, string name)
    {
        if (NameProblem(name) is { } p) throw p;
        var d = TargetDir(root, dir);
        var full = Inside(root, System.IO.Path.Combine(d, name));
        if (Taken(full)) throw Exists(name, d, root);
        Directory.CreateDirectory(full);
        return full;
    }

    /// <summary>Umbenennen im selben Ordner. Nur Groß-/Kleinschreibung ändern geht auch (unter Windows über einen Zwischennamen).</summary>
    public static string Rename(string root, string path, string newName)
    {
        var src = Inside(root, path, allowLinkItself: true);
        if (string.Equals(src, Inside(root, root), StringComparison.OrdinalIgnoreCase)) throw new Problem("Den Projektordner selbst benennt der Dateibaum nicht um.", "den Ordner im Programm „Dateien“ umbenennen und danach neu öffnen.");
        if (!Taken(src)) throw new Problem($"„{System.IO.Path.GetFileName(src)}“ gibt es nicht mehr.", "den Dateibaum neu laden – vielleicht wurde es schon verschoben.");
        if (NameProblem(newName) is { } p) throw p;
        var dir = System.IO.Path.GetDirectoryName(src)!;
        var dst = Inside(root, System.IO.Path.Combine(dir, newName));
        if (string.Equals(src, dst, StringComparison.Ordinal)) return src;
        var caseOnly = string.Equals(src, dst, StringComparison.OrdinalIgnoreCase);
        if (!caseOnly && Taken(dst)) throw Exists(newName, dir, root);
        var isDir = Directory.Exists(src);
        if (caseOnly)
        {
            var tmp = System.IO.Path.Combine(dir, ".trendo-umbenennen-" + Guid.NewGuid().ToString("N")[..8]);
            if (isDir) { Directory.Move(src, tmp); Directory.Move(tmp, dst); } else { File.Move(src, tmp); File.Move(tmp, dst); }
        }
        else if (isDir) Directory.Move(src, dst);
        else File.Move(src, dst);
        return dst;
    }

    /// <summary>In den Papierkorb legen – nie still endgültig. Gibt es keinen Papierkorb, wirft <see cref="NoRecycleBinException"/> und es ist nichts gelöscht;
    /// endgültig löschen geht nur mit <paramref name="permanentOk"/> (nach ausdrücklichem „Ja“ der Person). Rückgabe: Lage im Papierkorb (null = endgültig weg).</summary>
    public static string? Delete(string root, string path, FileBrowser files, Action<string>? windowsRecycle, bool permanentOk = false)
    {
        var full = Inside(root, path, allowLinkItself: true);
        if (string.Equals(full, Inside(root, root), StringComparison.OrdinalIgnoreCase)) throw new Problem("Den ganzen Projektordner löscht der Dateibaum nicht.", "einzelne Dateien oder Unterordner wählen – oder den Ordner im Programm „Dateien“ löschen.");
        if (!Taken(full)) throw new Problem($"„{System.IO.Path.GetFileName(full)}“ gibt es nicht mehr.", "den Dateibaum neu laden.");
        if (permanentOk && !files.HasTrash(full)) { files.DeletePermanently(full); return null; }
        return files.Trash(full, windowsRecycle);
    }

    /// <summary>Pfad für die Zwischenablage: voll oder relativ zum Projekt (mit „/“ wie in VS Code).</summary>
    public static string CopyPath(string root, string path, bool relative)
    {
        var full = Inside(root, path, allowLinkItself: true);
        return relative ? System.IO.Path.GetRelativePath(Inside(root, root), full).Replace('\\', '/') : full;
    }
}
