using Trendo.Core.Shell;

namespace Trendo.Core;

/// <summary>T-0809: Ziehen und Ablegen im Dateibaum (Code-Editor, „Code mit KI“) – Verschieben, Kopieren, Ablegen von außen.
/// Nur innerhalb des geöffneten Projekts (Ausbruch- und Verknüpfungsschutz aus T-0806), nie still überschreiben: Gibt es den Namen am Ziel schon,
/// entscheidet die Person (Ersetzen – das Alte kommt in den Papierkorb –, Beide behalten „name (2)“, Abbrechen).</summary>
public static partial class CodeTreeOps
{
    /// <summary>Was bei einem Namen passieren soll, den es am Ziel schon gibt.</summary>
    public enum Clash { Ask, Replace, KeepBoth }

    /// <summary>Erledigtes Verschieben oder Kopieren. <see cref="Replaced"/>: dort lag vorher etwas Gleichnamiges, es liegt jetzt in
    /// <see cref="ReplacedTrash"/> (Papierkorb; null = nicht im Papierkorb gefunden).</summary>
    public sealed record Moved(string From, string To, bool Copy, string? Replaced = null, string? ReplacedTrash = null, int SkippedLinks = 0);

    /// <summary>Ergebnis eines Ablegens: erledigt (<see cref="Done"/>), Namenskollision (<see cref="Clash"/> = Lage am Ziel, nichts geändert)
    /// oder nichts zu tun (liegt schon dort, <see cref="Note"/>).</summary>
    public sealed record Outcome(Moved? Done, string? Clash, string? Note);

    static StringComparison PathCmp => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Liegt <paramref name="path"/> im Ordner <paramref name="dir"/> oder ist er es selbst? Nur Pfadvergleich, ohne Dateisystem.</summary>
    public static bool UnderOrSame(string dir, string path)
    {
        var d = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(dir));
        var p = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path));
        if (string.Equals(d, p, PathCmp)) return true;
        return p.StartsWith(d.EndsWith(System.IO.Path.DirectorySeparatorChar) ? d : d + System.IO.Path.DirectorySeparatorChar, PathCmp);
    }

    /// <summary>Warum <paramref name="src"/> nicht in <paramref name="targetDir"/> abgelegt werden kann – oder null. Für die Markierung beim Ziehen
    /// (rot statt gold) und als Hinweis: ein Ordner nicht in sich selbst oder einen eigenen Unterordner; das Projekt selbst nicht.
    /// Gegenprüfung S3: verglichen werden auch die echten Pfade (Junction, symbolische Verknüpfung, SUBST-Laufwerk, \\?\- und UNC-Schreibweise).</summary>
    public static Problem? DropProblem(string root, string src, string targetDir)
    {
        var name = System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(src));
        if (SameOrUnderReal(src, root) && SameOrUnderReal(root, src))
            return new Problem("Den Projektordner selbst kann man im Dateibaum nicht verschieben.", "einzelne Dateien oder Unterordner ziehen.");
        if (Directory.Exists(src) && SameOrUnderReal(src, targetDir))
            return new Problem($"„{name}“ kann nicht in sich selbst oder in einen eigenen Unterordner abgelegt werden.", "einen anderen Zielordner wählen – zum Beispiel den Ordner darüber.");
        return null;
    }

    /// <summary>Liegt <paramref name="path"/> in <paramref name="dir"/> (oder ist es) – nach Pfadtext oder nach echtem Pfad?</summary>
    static bool SameOrUnderReal(string dir, string path) => UnderOrSame(dir, path) || UnderOrSame(RealPath(dir), RealPath(path));

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true, EntryPoint = "CreateFileW")]
    static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr sec, uint disposition, uint flags, IntPtr template);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true, EntryPoint = "GetFinalPathNameByHandleW")]
    static extern uint GetFinalPathNameByHandleW(Microsoft.Win32.SafeHandles.SafeFileHandle h, char[] buf, uint len, uint flags);

    /// <summary>Gegenprüfung S3: echter Pfad eines vorhandenen Elements – Verknüpfungen auf dem Weg aufgelöst. Windows: GetFinalPathNameByHandle
    /// (löst auch SUBST-Laufwerke auf; „\\?\“ und „\\?\UNC\“ werden abgeschnitten). Sonst: jede Verknüpfung auf dem Weg einzeln aufgelöst.
    /// Gibt es das Element nicht, gilt der echte Pfad des nächsten vorhandenen Ordners darüber plus der Rest.</summary>
    public static string RealPath(string path)
    {
        Interlocked.Increment(ref _realPathCalls);
        var full = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(path));
        try
        {
            if (!File.Exists(full) && !Directory.Exists(full))
                return System.IO.Path.GetDirectoryName(full) is { } parent && parent != full ? System.IO.Path.Combine(RealPath(parent), System.IO.Path.GetFileName(full)) : full;
            if (OperatingSystem.IsWindows())
            {
                const uint Share = 7, OpenExisting = 3, BackupSemantics = 0x02000000;
                using var h = CreateFileW(full, 0, Share, IntPtr.Zero, OpenExisting, BackupSemantics, IntPtr.Zero);
                if (h.IsInvalid) return full;
                var buf = new char[32768];
                var n = GetFinalPathNameByHandleW(h, buf, (uint)buf.Length, 0);
                if (n == 0 || n >= buf.Length) return full;
                var r = new string(buf, 0, (int)n);
                if (r.StartsWith(@"\\?\UNC\", StringComparison.OrdinalIgnoreCase)) r = @"\\" + r[8..];
                else if (r.StartsWith(@"\\?\", StringComparison.Ordinal)) r = r[4..];
                return System.IO.Path.TrimEndingDirectorySeparator(r);
            }
            var cur = System.IO.Path.GetPathRoot(full)!;
            foreach (var part in full[cur.Length..].Split(System.IO.Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
            {
                cur = System.IO.Path.Combine(cur, part);
                for (var i = 0; i < 40; i++)
                {
                    FileSystemInfo fi = Directory.Exists(cur) ? new DirectoryInfo(cur) : new FileInfo(cur);
                    if (fi.LinkTarget is not { } t) break;
                    cur = System.IO.Path.GetFullPath(t, System.IO.Path.GetDirectoryName(cur)!);
                }
            }
            return System.IO.Path.TrimEndingDirectorySeparator(cur);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return full; }
    }

    static int _realPathCalls;
    /// <summary>Für Tests (Korrekturrunde 2 H2): wie oft <see cref="RealPath"/> das Dateisystem gefragt hat.</summary>
    public static int RealPathCalls => Volatile.Read(ref _realPathCalls);

    static bool IsLink(FileSystemInfo fi) => fi.Attributes.HasFlag(FileAttributes.ReparsePoint) || fi.LinkTarget is not null;

    /// <summary>Gegenprüfung S3: Inhalt eines Ordners, genau so, wie er kopiert bzw. verschoben wird – Verknüpfungen (Junction, symbolische
    /// Verknüpfung) werden NICHT betreten, sondern einzeln aufgelistet; so gibt es keine Schleifen. Höchstens <paramref name="max"/> Einträge.</summary>
    public sealed record TreePlan(IReadOnlyList<(string Rel, bool IsDir)> Items, IReadOnlyList<string> Links);

    public static TreePlan PlanTree(string dir, int max = PlanMaxDefault)
    {
        var items = new List<(string, bool)>(); var links = new List<string>();
        var todo = new Stack<string>(); todo.Push(dir);
        var opt = new EnumerationOptions { RecurseSubdirectories = false, AttributesToSkip = 0, IgnoreInaccessible = false };
        while (todo.Count > 0)
        {
            var d = todo.Pop();
            foreach (var fi in new DirectoryInfo(d).EnumerateFileSystemInfos("*", opt))
            {
                var rel = System.IO.Path.GetRelativePath(dir, fi.FullName);
                if (IsLink(fi)) { links.Add(rel); continue; }
                var isDir = fi is DirectoryInfo;
                items.Add((rel, isDir));
                if (items.Count > max) throw new Problem($"„{System.IO.Path.GetFileName(dir)}“ enthält mehr als {max:N0} Einträge – das ist zu viel für den Dateibaum.", "so große Ordner im Programm „Dateien“ kopieren.");
                if (isDir) todo.Push(fi.FullName);
            }
        }
        return new TreePlan(items, links);
    }

    /// <summary>Freier Zwischenname neben dem Ziel („.trendo-kopie-…“) – gehört ganz dieser Kopie.</summary>
    static string TempNext(string dst)
    {
        var dir = System.IO.Path.GetDirectoryName(dst)!;
        for (var i = 0; i <= 20; i++)
        {
            var t = System.IO.Path.Combine(dir, ".trendo-kopie-" + Guid.NewGuid().ToString("N")[..10]);
            if (!Taken(t)) return t;
        }
        // Nie einen belegten Zwischennamen zurückgeben: der Rückbau würde ihn sonst löschen (Gegenprüfung Runde 3, H1).
        throw new System.IO.IOException("Trendo hat keinen freien Zwischennamen für die Kopie gefunden – nichts wurde kopiert.");
    }

    /// <summary>Ordner nach Plan kopieren (ohne Verknüpfungen, nie überschreiben). Korrekturrunde 2 (S1-neu): kopiert wird unter einem eigenen
    /// Zwischennamen, erst am Ende wird umbenannt – gibt es das Ziel inzwischen (z. B. von einem anderen Programm angelegt), schlägt das Umbenennen fehl,
    /// und der Rückbau entfernt NUR den eigenen Zwischenordner. Ein Ordner der Person wird nie übernommen und nie gelöscht.</summary>
    internal static void CopyPlanned(string src, string dst, TreePlan plan, TransferProgress? progress = null, CancellationToken ct = default)
    {
        var tmp = TempNext(dst);
        try
        {
            Directory.CreateDirectory(tmp);
            foreach (var (rel, _) in plan.Items.Where(x => x.IsDir).OrderBy(x => x.Rel.Length))
            {
                ct.ThrowIfCancellationRequested();
                Directory.CreateDirectory(System.IO.Path.Combine(tmp, rel)); progress?.ItemDone();
            }
            foreach (var (rel, _) in plan.Items.Where(x => !x.IsDir)) CopyOne(System.IO.Path.Combine(src, rel), System.IO.Path.Combine(tmp, rel), progress, ct);
            ct.ThrowIfCancellationRequested();
            if (Taken(dst)) throw new IOException($"„{System.IO.Path.GetFileName(dst)}“ gibt es inzwischen am Ziel – Trendo überschreibt nichts.");
            Directory.Move(tmp, dst); // schlägt fehl, wenn das Ziel inzwischen existiert – nie übernehmen
            progress?.ItemDone(); // der Ordner selbst
        }
        catch
        {
            DeleteOwn(tmp); // nur der eigene Zwischenordner – auch beim Abbrechen (T-0810): keine halbe Kopie
            throw;
        }
    }

    /// <summary>Datei kopieren, nie überschreiben: erst unter eigenem Zwischennamen, dann ohne Überschreiben umbenennen. Bei einem Fehler wird nur die
    /// eigene Zwischendatei entfernt – nie eine Datei, die inzwischen unter dem Zielnamen liegt.</summary>
    internal static void CopyFileSafe(string src, string dst, TransferProgress? progress = null, CancellationToken ct = default)
    {
        var tmp = TempNext(dst);
        try
        {
            CopyOne(src, tmp, progress, ct);
            ct.ThrowIfCancellationRequested();
            File.Move(tmp, dst, overwrite: false);
        }
        catch
        {
            DeleteOwn(tmp);
            throw;
        }
    }

    /// <summary>T-0810: Ab dieser Größe wird eine Datei in Stücken kopiert – mit Fortschritt in Bytes und Abbrechen mitten in der Datei.
    /// Kleinere Dateien kopiert das System in einem Zug (<see cref="File.Copy(string, string, bool)"/>, wie bisher).</summary>
    internal const long ChunkFrom = 4L << 20;

    /// <summary>Eine Datei kopieren (Ziel darf es nicht geben). T-0810: Fortschritt (aktuelle Datei, Bytes) und Abbrechen; Änderungszeit und Merkmale
    /// wie beim System-Kopieren. Bei Abbruch oder Fehler bleibt die halbe Zieldatei liegen – der Aufrufer entfernt seinen eigenen Zwischennamen.</summary>
    static void CopyOne(string from, string to, TransferProgress? progress, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (progress is not null) { progress.Current = from; progress.BeforeFile?.Invoke(from); }
        ct.ThrowIfCancellationRequested();
        var info = new FileInfo(from);
        if (info.Length < ChunkFrom) { File.Copy(from, to, overwrite: false); progress?.AddBytes(info.Length); }
        else if (OperatingSystem.IsWindows()) CopyBigWindows(from, to, info.Length, progress, ct); // Korrektur 1 (H5): wie File.Copy (Datenströme, z. B. „aus dem Internet“-Vermerk)
        else
        {
            var buf = new byte[1 << 20];
            using (var i = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, FileOptions.SequentialScan))
            using (var o = new FileStream(to, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1 << 16))
            {
                int n;
                while ((n = i.Read(buf, 0, buf.Length)) > 0)
                {
                    ct.ThrowIfCancellationRequested();
                    o.Write(buf, 0, n); progress?.AddBytes(n);
                }
            }
            File.SetLastWriteTimeUtc(to, info.LastWriteTimeUtc);
            File.SetAttributes(to, info.Attributes & ~(FileAttributes.Compressed | FileAttributes.Encrypted | FileAttributes.SparseFile | FileAttributes.ReparsePoint));
        }
        progress?.ItemDone();
    }

    delegate uint CopyProgressRoutine(long total, long done, long streamSize, long streamDone, uint stream, uint reason, IntPtr src, IntPtr dst, IntPtr data);
    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true, EntryPoint = "CopyFileExW")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    static extern bool CopyFileExW(string src, string dst, CopyProgressRoutine progress, IntPtr data, ref int cancel, uint flags);

    /// <summary>Korrektur 1 (H5): große Datei unter Windows mit dem System-Kopieren (CopyFileEx – dasselbe wie <see cref="File.Copy(string, string, bool)"/>:
    /// Merkmale, Zeiten, weitere Datenströme wie der „aus dem Internet“-Vermerk), aber mit Fortschritt in Bytes und Abbrechen mitten in der Datei.
    /// Ziel darf es nicht geben (COPY_FILE_FAIL_IF_EXISTS); bei Abbruch löscht das System die halbe Zieldatei selbst.</summary>
    static void CopyBigWindows(string from, string to, long length, TransferProgress? progress, CancellationToken ct)
    {
        long added = 0;
        CopyProgressRoutine cb = (_, done, _, _, _, _, _, _, _) =>
        {
            var d = Math.Min(done, length) - added;
            if (d > 0) { progress?.AddBytes(d); added += d; }
            return ct.IsCancellationRequested ? 1u /* PROGRESS_CANCEL */ : 0u; // PROGRESS_CONTINUE
        };
        var cancel = 0;
        var ok = CopyFileExW(from, to, cb, IntPtr.Zero, ref cancel, 0x1 /* COPY_FILE_FAIL_IF_EXISTS */);
        var err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
        GC.KeepAlive(cb);
        if (!ok)
        {
            if (err == 1235 /* ERROR_REQUEST_ABORTED */ || ct.IsCancellationRequested) throw new OperationCanceledException(ct);
            throw new IOException($"Kopieren von „{System.IO.Path.GetFileName(from)}“ ging nicht ({new System.ComponentModel.Win32Exception(err).Message}).", err == 32 ? unchecked((int)0x80070020) : err);
        }
        if (length - added > 0) progress?.AddBytes(length - added);
    }

    /// <summary>Eigene Zwischendatei bzw. eigenen Zwischenordner („.trendo-kopie-…“) entfernen – auch mit schreibgeschützten Dateien darin. Nur für Namen,
    /// die <see cref="TempNext"/> frei gefunden hat; nie für einen Zielnamen der Person.</summary>
    static void DeleteOwn(string tmp)
    {
        try
        {
            if (File.Exists(tmp)) { File.SetAttributes(tmp, FileAttributes.Normal); File.Delete(tmp); return; }
            if (!Directory.Exists(tmp)) return;
            var opt = new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = true };
            foreach (var f in Directory.EnumerateFiles(tmp, "*", opt)) try { if (File.GetAttributes(f).HasFlag(FileAttributes.ReadOnly)) File.SetAttributes(f, FileAttributes.Normal); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            Directory.Delete(tmp, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Gegenprüfung S1: Ablegen ging nach dem Ersetzen schief und das Alte ließ sich nicht zurückholen – es liegt im Papierkorb
    /// (<see cref="TrashLocation"/>); die Oberfläche merkt das als Rückgängig-Schritt und sagt es ehrlich.</summary>
    public sealed class TransferFailed(string sentence, string whatToDo, string replaced, string? trashLocation, Exception inner) : IOException(sentence + " Was tun: " + whatToDo, inner)
    {
        public string Sentence { get; } = sentence;
        public string WhatToDo { get; } = whatToDo;
        public string Replaced { get; } = replaced;
        public string? TrashLocation { get; } = trashLocation;
    }

    /// <summary>Datei oder Ordner in den Projektordner <paramref name="targetDir"/> verschieben (<paramref name="copy"/> = false) oder kopieren.
    /// Quellen außerhalb des Projekts (Explorer, Programm „Dateien“) werden immer kopiert, nie verschoben. Bei gleichem Namen am Ziel:
    /// <see cref="Clash.Ask"/> ändert nichts und meldet die Kollision; <see cref="Clash.KeepBoth"/> legt „name (2)“ an; <see cref="Clash.Replace"/>
    /// legt das Vorhandene in den Papierkorb (gibt es keinen, wird nichts geändert – nie still endgültig). <paramref name="writeGuard"/> prüft jedes
    /// Ziel vorher (Kinderprofil: keine ausführbaren Endungen) und wirft, wenn es nicht erlaubt ist.
    /// Gegenprüfung S1: alle Prüfungen laufen, bevor etwas in den Papierkorb kommt; geht danach etwas schief, wird die Teilkopie entfernt und das
    /// Ersetzte zurückgeholt (geht das nicht: <see cref="TransferFailed"/>). S3: Verknüpfungen in Ordnern werden nicht verfolgt, sondern übersprungen
    /// (<see cref="Moved.SkippedLinks"/>); verschoben werden sie als Verknüpfung.</summary>
    public static Outcome Transfer(string root, string src, string targetDir, bool copy, Clash clash, FileBrowser files, Action<string>? windowsRecycle, Action<string>? writeGuard = null, int planMax = PlanMaxDefault,
        TransferProgress? progress = null, CancellationToken ct = default)
    {
        var (dir, s, srcInfo, name) = Prepare(root, src, targetDir, ref copy);
        if (!copy && string.Equals(System.IO.Path.GetDirectoryName(s), System.IO.Path.TrimEndingDirectorySeparator(dir), PathCmp))
            return new Outcome(null, null, $"„{name}“ liegt schon in „{DirLabel(dir, root)}“.");
        var dst = Inside(root, System.IO.Path.Combine(dir, name), allowLinkItself: true);
        var replace = false;
        if (copy && string.Equals(dst, s, PathCmp)) dst = System.IO.Path.Combine(dir, Suggest(dir, name)); // Kopie in denselben Ordner: wie im Explorer gleich „name (2)“
        else if (Taken(dst))
        {
            switch (clash)
            {
                case Clash.Ask: return new Outcome(null, dst, null);
                case Clash.KeepBoth: dst = System.IO.Path.Combine(dir, Suggest(dir, name)); break;
                default:
                    if (SameOrUnderReal(dst, s)) throw new Problem($"„{name}“ im Ziel enthält das, was du ziehst – Ersetzen würde es mitlöschen.", "„Beide behalten“ wählen oder einen anderen Zielordner nehmen.");
                    if (files.TrashProblem(dst) is not null) throw new Problem($"Ersetzen ginge hier nur endgültig – auf diesem Laufwerk gibt es keinen Papierkorb für das alte „{name}“.", "„Beide behalten“ wählen – oder das alte vorher selbst sichern und löschen.");
                    replace = true;
                    break;
            }
        }
        // ── Gegenprüfung S1/S3: ALLE Prüfungen vor der ersten Änderung – genau die Menge, die kopiert bzw. verschoben wird ──
        // Korrekturrunde 2 (H1): aufgezählt wird nur, wenn kopiert wird oder die Kinderprofil-Prüfung läuft – Verschieben (z. B. node_modules) ist ein Umbenennen
        var plan = Directory.Exists(s) && !IsLink(srcInfo) && (copy || writeGuard is not null) ? PlanTree(s, planMax) : null;
        writeGuard?.Invoke(dst);
        if (writeGuard is not null && plan is not null)
            foreach (var (rel, _) in plan.Items.Concat(copy ? [] : plan.Links.Select(l => (l, false)))) writeGuard(System.IO.Path.Combine(dst, rel));
        // Ab hier wird geändert – T-0810: wer vorher abbricht, ändert nichts
        ct.ThrowIfCancellationRequested();
        string? replaced = null, replacedTrash = null;
        if (replace)
        {
            replaced = ActualName(dst);
            try { replacedTrash = files.Trash(replaced, windowsRecycle); }
            catch (NoRecycleBinException) { throw new Problem($"Ersetzen ginge hier nur endgültig – auf diesem Laufwerk gibt es keinen Papierkorb für das alte „{name}“.", "„Beide behalten“ wählen – oder das alte vorher selbst sichern und löschen."); }
        }
        try
        {
            if (progress is not null) progress.Current = s;
            if (copy) { if (plan is not null) CopyPlanned(s, dst, plan, progress, ct); else CopyFileSafe(s, dst, progress, ct); }
            else
            {
                progress?.BeforeFile?.Invoke(s); ct.ThrowIfCancellationRequested(); // T-0810: Abbrechen wirkt vor jedem Eintrag
                FileBrowser.MoveAny(s, dst); progress?.ItemDone(); // Verschieben im Projekt = Umbenennen, ein Schritt
            }
        }
        catch (OperationCanceledException e) when (replaced is not null)
        {
            // T-0810: Abbrechen nach dem Ersetzen – die halbe Kopie ist schon entfernt, das Ersetzte kommt an seinen Platz zurück
            if (replacedTrash is not null && Taken(replacedTrash) && !Taken(replaced))
                try { files.Restore(replacedTrash, replaced); throw; } catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException) { }
            throw new TransferFailed($"Abgebrochen – das ersetzte „{System.IO.Path.GetFileName(replaced)}“ ließ sich nicht an seinen Platz zurücklegen.",
                replacedTrash is not null ? "Strg+Z holt es aus dem Papierkorb zurück – oder dort selbst „Wiederherstellen“ wählen." : "im Papierkorb nachsehen; dort war es nicht zu finden.", replaced, replacedTrash, e);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (replaced is null && Taken(dst)) // Korrekturrunde 2: das Ziel ist inzwischen entstanden (anderes Programm) – nichts davon angefasst
                throw new Problem($"„{System.IO.Path.GetFileName(dst)}“ gibt es inzwischen in „{DirLabel(dir, root)}“ – Trendo hat nichts überschrieben und nichts davon gelöscht.", "noch einmal ablegen; dann fragt Trendo, ob ersetzen oder beide behalten.");
            if (replaced is null) throw;
            var back = replacedTrash is not null && Taken(replacedTrash) && !Taken(replaced);
            var restored = false;
            if (back) try { files.Restore(replacedTrash!, replaced); restored = true; } catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException) { }
            if (restored) throw new Problem($"Ablegen ging nicht ({e.Message}). Das ersetzte „{System.IO.Path.GetFileName(replaced)}“ liegt wieder an seinem Platz, eine Teilkopie gibt es nicht.", "prüfen, ob eine Datei gerade in einem anderen Programm offen ist, und es noch einmal versuchen.");
            throw new TransferFailed($"Ablegen von „{name}“ ging nicht ({e.Message}), und das ersetzte „{System.IO.Path.GetFileName(replaced)}“ ließ sich nicht an seinen Platz zurücklegen.",
                replacedTrash is not null ? "Strg+Z holt es aus dem Papierkorb zurück – oder dort selbst „Wiederherstellen“ wählen." : "im Papierkorb nachsehen; dort war es nicht zu finden.", replaced, replacedTrash, e);
        }
        return new Outcome(new Moved(s, dst, copy, replaced, replacedTrash, plan is not null && copy ? plan.Links.Count : 0), null, null);
    }

    /// <summary>Gegenprüfung H1: tatsächlicher Name auf der Platte (Groß-/Kleinschreibung), z. B. „a.txt“, wenn „A.txt“ gesucht wurde.</summary>
    static string ActualName(string path)
    {
        try
        {
            var d = System.IO.Path.GetDirectoryName(path)!;
            return new DirectoryInfo(d).EnumerateFileSystemInfos(System.IO.Path.GetFileName(path)).FirstOrDefault()?.FullName is { } real
                && string.Equals(real, path, StringComparison.OrdinalIgnoreCase) ? real : path;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return path; }
    }
    /// <summary>Zielordner aus einer Eingabe wie „src/tools“ (relativ zum Projekt; leer, „.“ oder „/“ = Projekt). Muss ein vorhandener Ordner im Projekt sein.</summary>
    public static string FolderFromInput(string root, string? input)
    {
        var t = (input ?? "").Trim().Replace('/', System.IO.Path.DirectorySeparatorChar).Replace('\\', System.IO.Path.DirectorySeparatorChar).Trim(System.IO.Path.DirectorySeparatorChar);
        if (System.IO.Path.IsPathRooted(t)) throw new Problem("Bitte den Ordner im Projekt angeben, nicht einen ganzen Pfad.", "z. B. „src“ oder „src/tools“ eingeben – leer lassen für den Projektordner.");
        var full = Inside(root, t is "" or "." ? root : System.IO.Path.Combine(root, t));
        if (!Directory.Exists(full)) throw new Problem($"Den Ordner „{t}“ gibt es im Projekt nicht.", "einen vorhandenen Ordner angeben, z. B. „src“ – oder vorher mit „Neuer Ordner …“ anlegen.");
        return full;
    }

    internal static string DirName(string dir, string root) => DirLabel(dir, root).Replace('\\', '/');
}

/// <summary>T-0809: Rückgängig und Wiederholen für den Dateibaum – Neue Datei, Neuer Ordner, Umbenennen, Verschieben, Kopieren (auch Ablegen von außen,
/// auch mit „Ersetzen“) und Löschen (aus dem Papierkorb zurückholen). Verlauf je Projekt, höchstens <see cref="Max"/> Schritte, nur für die laufende Sitzung
/// (wie im Explorer). Grundsätze wie <see cref="FileUndo"/>: nie überschreiben, nie still endgültig löschen; vor jedem Schritt prüfen, ob die Dateien noch so
/// sind wie nach der Aktion (Größe, Änderungszeit, Anzahl) – wurde etwas außerhalb geändert, passiert nichts und das Ergebnis sagt es verständlich.
/// Müsste ein Schritt endgültig löschen (kein Papierkorb), passiert erst nichts: <see cref="Result.NeedsPermanent"/>, die Oberfläche fragt.</summary>
public sealed class CodeTreeUndo(FileBrowser files, Action<string>? windowsRecycle = null)
{
    public enum Kind { NeueDatei, NeuerOrdner, Umbenennen, Verschieben, Kopieren, Loeschen }

    /// <summary>Ein Element eines Schritts. <see cref="From"/> vorher, <see cref="To"/> nachher (Löschen: Lage im Papierkorb, null = endgültig weg;
    /// Neue Datei/Neuer Ordner: From = To). <see cref="After"/>: Fingerabdruck nach der Aktion. <see cref="ReplacedTrash"/>: ersetztes Element im Papierkorb.</summary>
    public sealed class Item(string from, string? to)
    {
        public string From { get; internal set; } = from;
        public string? To { get; internal set; } = to;
        public FileUndo.Stamp? After { get; internal set; }
        /// <summary>Lage des ersetzten Elements mit seinem echten Namen (Gegenprüfung H1: „a.txt“ bleibt „a.txt“, auch wenn „A.txt“ es ersetzt hat).</summary>
        public string? ReplacedPath { get; internal set; }
        public bool Replaced => ReplacedPath is not null;
        public string? ReplacedTrash { get; internal set; }
        public FileUndo.Stamp? ReplacedStamp { get; internal set; }
    }

    public sealed record Entry(Kind Kind, IReadOnlyList<Item> Items, string Label);

    /// <summary>Ergebnis: erledigt, Satz für die Meldung, ob erst endgültiges Löschen erlaubt werden muss (dann ist nichts geändert und der Schritt
    /// bleibt in der Liste), und Lageänderungen (alt → neu, neu = null: weg) für offene Reiter.</summary>
    public sealed record Result(bool Done, string Message, bool NeedsPermanent, IReadOnlyList<(string Old, string? New)> Moves);

    readonly List<Entry> _undo = [], _redo = [];
    public int Max { get; init; } = 50;
    /// <summary>Prüfung vor jedem Schreiben beim Wiederholen (Kinderprofil, wie beim ersten Mal); wirft, wenn es nicht erlaubt ist.</summary>
    public Action<string>? WriteGuard { get; set; }
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    /// <summary>Beschriftung des nächsten Rückgängig- bzw. Wiederholen-Schritts (null = keiner).</summary>
    public string? UndoLabel => _undo.Count > 0 ? _undo[^1].Label : null;
    public string? RedoLabel => _redo.Count > 0 ? _redo[^1].Label : null;
    public int Count => _undo.Count;

    static string N(string p) => Path.GetFileName(Path.TrimEndingDirectorySeparator(p));
    static bool Exists(string? p) => p is not null && (File.Exists(p) || Directory.Exists(p));
    static bool SameName(string a, string b) => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

    // ───────────── Merken ─────────────

    void Push(Entry e) { _undo.Add(e); if (_undo.Count > Max) _undo.RemoveAt(0); _redo.Clear(); }

    public void RecordNew(string path, bool folder) =>
        Push(new Entry(folder ? Kind.NeuerOrdner : Kind.NeueDatei, [new Item(path, path) { After = FileUndo.Take(path) }], folder ? $"Neuer Ordner „{N(path)}“" : $"Neue Datei „{N(path)}“"));

    public void RecordRename(string from, string to) =>
        Push(new Entry(Kind.Umbenennen, [new Item(from, to) { After = FileUndo.Take(to) }], $"Umbenennen von „{N(from)}“ in „{N(to)}“"));

    /// <summary>Löschen merken: <paramref name="trash"/> = Lage im Papierkorb (null = endgültig gelöscht – nicht zurückholbar).</summary>
    public void RecordDelete(string from, string? trash) =>
        Push(new Entry(Kind.Loeschen, [new Item(from, trash is not null && Exists(trash) ? trash : null) { After = trash is not null ? FileUndo.Take(trash) : null }], $"Löschen von „{N(from)}“"));

    /// <summary>T-0810: Löschen mehrerer Einträge als EIN Schritt („Löschen von 3 Einträgen“) – Rückgängig holt alle aus dem Papierkorb zurück.</summary>
    public void RecordDeleteMany(IReadOnlyList<(string From, string? Trash)> items)
    {
        if (items.Count == 0) return;
        if (items.Count == 1) { RecordDelete(items[0].From, items[0].Trash); return; }
        Push(new Entry(Kind.Loeschen, [.. items.Select(i => new Item(i.From, i.Trash is not null && Exists(i.Trash) ? i.Trash : null) { After = i.Trash is not null ? FileUndo.Take(i.Trash) : null })],
            $"Löschen von {items.Count} Einträgen"));
    }

    /// <summary>Ein Ablegen (Verschieben oder Kopieren, auch mehrere Elemente) als ein Schritt.</summary>
    public void RecordTransfer(IReadOnlyList<CodeTreeOps.Moved> done, string root)
    {
        if (done.Count == 0) return;
        var copy = done[0].Copy;
        var items = done.Select(m => new Item(m.From, m.To)
        {
            After = FileUndo.Take(m.To), ReplacedPath = m.Replaced, ReplacedTrash = m.ReplacedTrash is not null && Exists(m.ReplacedTrash) ? m.ReplacedTrash : null,
            ReplacedStamp = m.ReplacedTrash is not null ? FileUndo.Take(m.ReplacedTrash) : null,
        }).ToList();
        var where = CodeTreeOps.DirName(Path.GetDirectoryName(done[^1].To)!, root);
        var what = items.Count == 1 ? $"„{N(items[0].From)}“" : $"{items.Count} Elementen";
        Push(new Entry(copy ? Kind.Kopieren : Kind.Verschieben, items, $"{(copy ? "Kopieren" : "Verschieben")} von {what} nach „{where}“"));
    }

    /// <summary>Pfade, die der nächste Schritt verschiebt oder entfernt (für „ungespeicherte Änderungen“ in offenen Reitern).</summary>
    public IReadOnlyList<string> Affected(bool redo)
    {
        var l = redo ? _redo : _undo;
        if (l.Count == 0) return [];
        var e = l[^1];
        return redo
            ? [.. e.Items.SelectMany(i => e.Kind is Kind.Umbenennen or Kind.Verschieben or Kind.Loeschen ? new[] { i.From } : []).Concat(e.Items.Where(i => i.ReplacedPath is not null).Select(i => i.ReplacedPath!))]
            : [.. e.Items.Where(i => e.Kind != Kind.Loeschen && i.To is not null).Select(i => i.To!)];
    }

    // ───────────── Rückgängig ─────────────

    /// <summary>Letzten Schritt zurücknehmen. <paramref name="permanentOk"/>: endgültig löschen ist erlaubt (nach „Ja“ der Person), wenn es keinen Papierkorb gibt.</summary>
    public Result Undo(bool permanentOk = false)
    {
        if (_undo.Count == 0) return new(false, "Es gibt nichts rückgängig zu machen.", false, []);
        var e = _undo[^1];
        foreach (var i in e.Items)
            if (UndoProblem(e.Kind, i) is { } why) { _undo.RemoveAt(_undo.Count - 1); return new(false, $"„{e.Label}“ lässt sich nicht rückgängig machen: {why} Es wurde nichts geändert; der Schritt ist aus der Liste genommen.", false, []); }
        if (!permanentOk && e.Items.FirstOrDefault(i => e.Kind == Kind.Kopieren && TrashProblemOf(i.To!) is not null) is { } np)
            return new(false, $"Rückgängig würde die Kopie „{N(np.To!)}“ endgültig löschen – {files.TrashProblem(np.To!)}.", true, []);
        _undo.RemoveAt(_undo.Count - 1);
        var moves = new List<(string, string?)>(); var done = 0;
        try
        {
            foreach (var i in Enumerable.Reverse(e.Items)) { DoUndo(e.Kind, i, permanentOk, moves); done++; }
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new(false, $"„{e.Label}“ nur teilweise rückgängig ({done} von {e.Items.Count}): {x.Message} Der Schritt ist aus der Liste genommen.", false, moves);
        }
        _redo.Add(e);
        var lost = e.Items.Any(i => i.Replaced && i.ReplacedTrash is null) ? " Das ersetzte Element war nicht im Papierkorb und ließ sich nicht zurückholen." : "";
        return new(true, $"Rückgängig: {e.Label}.{lost}", false, moves);
    }

    string? TrashProblemOf(string p) => files.TrashProblem(p);

    string? UndoProblem(Kind k, Item i)
    {
        try { if (k != Kind.Kopieren) files.Guard(i.From); if (i.To is { } t) files.Guard(t); } catch (UnauthorizedAccessException x) { return x.Message; } // Kopieren liest die Quelle nur (sie kann außerhalb liegen)
        switch (k)
        {
            case Kind.NeueDatei:
                if (!File.Exists(i.To)) return $"„{N(i.To!)}“ gibt es nicht mehr.";
                if (FileUndo.Take(i.To!) != i.After) return $"„{N(i.To!)}“ wurde inzwischen verändert – Trendo entfernt die Datei nicht. Leg sie selbst in den Papierkorb, wenn du sie nicht brauchst.";
                return null;
            case Kind.NeuerOrdner:
                if (!Directory.Exists(i.To)) return $"Den Ordner „{N(i.To!)}“ gibt es nicht mehr.";
                if (Directory.EnumerateFileSystemEntries(i.To!).Any()) return $"Der Ordner „{N(i.To!)}“ ist nicht mehr leer – Trendo entfernt ihn nicht.";
                return null;
            case Kind.Umbenennen or Kind.Verschieben or Kind.Kopieren:
                if (!Exists(i.To)) return $"„{N(i.To!)}“ gibt es dort nicht mehr (verschoben, umbenannt oder gelöscht).";
                if (FileUndo.Take(i.To!) != i.After) return $"„{N(i.To!)}“ wurde inzwischen verändert.";
                if (k != Kind.Kopieren)
                {
                    if (Exists(i.From) && !SameName(i.From, i.To!)) return $"Am alten Platz liegt inzwischen wieder „{N(i.From)}“ – Trendo überschreibt nichts.";
                    if (Path.GetDirectoryName(i.From) is not { } pd || !Directory.Exists(pd)) return $"Den Ordner „{Path.GetDirectoryName(i.From)}“ gibt es nicht mehr.";
                }
                if (i.ReplacedTrash is { } rt && (!Exists(rt) || FileUndo.Take(rt) != i.ReplacedStamp)) return $"Das ersetzte „{N(i.ReplacedPath ?? i.To!)}“ ist nicht mehr im Papierkorb (Papierkorb geleert oder schon zurückgeholt).";
                return null;
            case Kind.Loeschen:
                if (i.To is null) return $"„{N(i.From)}“ wurde endgültig gelöscht (es gab keinen Papierkorb) – zurückholen geht nicht.";
                if (!Exists(i.To)) return $"„{N(i.From)}“ ist nicht mehr im Papierkorb (Papierkorb geleert oder schon zurückgeholt).";
                if (FileUndo.Take(i.To) != i.After) return $"„{N(i.From)}“ im Papierkorb ist nicht mehr dasselbe Element.";
                if (Exists(i.From)) return $"Am alten Platz liegt inzwischen wieder „{N(i.From)}“ – Trendo überschreibt nichts.";
                if (Path.GetDirectoryName(i.From) is not { } p || !Directory.Exists(p)) return $"Den Ordner „{Path.GetDirectoryName(i.From)}“ gibt es nicht mehr.";
                return null;
        }
        return "Unbekannte Aktion.";
    }

    static void MoveCaseAware(string from, string to)
    {
        if (!SameName(from, to)) { FileBrowser.MoveAny(from, to); return; }
        var tmp = Path.Combine(Path.GetDirectoryName(from)!, ".trendo-umbenennen-" + Guid.NewGuid().ToString("N")[..8]);
        FileBrowser.MoveAny(from, tmp); FileBrowser.MoveAny(tmp, to);
    }

    void Remove(string p, bool permanentOk)
    {
        if (files.TrashProblem(p) is not null && permanentOk) { files.DeletePermanently(p); return; }
        files.Trash(p, windowsRecycle);
    }

    void DoUndo(Kind k, Item i, bool permanentOk, List<(string, string?)> moves)
    {
        switch (k)
        {
            case Kind.NeueDatei:
                // unverändert seit dem Anlegen (geprüft): leer → entfernen verliert nichts; sonst in den Papierkorb
                if (i.After is { Bytes: 0 }) File.Delete(i.To!); else Remove(i.To!, permanentOk);
                moves.Add((i.To!, null)); break;
            case Kind.NeuerOrdner: Directory.Delete(i.To!, false); moves.Add((i.To!, null)); break; // nur leer (geprüft)
            case Kind.Umbenennen or Kind.Verschieben:
                MoveCaseAware(i.To!, i.From); moves.Add((i.To!, i.From));
                if (i.ReplacedTrash is { } rt) files.Restore(rt, i.ReplacedPath ?? i.To!);
                break;
            case Kind.Kopieren:
                Remove(i.To!, permanentOk); moves.Add((i.To!, null)); // die Kopie kommt in den Papierkorb
                if (i.ReplacedTrash is { } rt2) files.Restore(rt2, i.ReplacedPath ?? i.To!);
                break;
            case Kind.Loeschen: files.Restore(i.To!, i.From); break;
        }
    }

    // ───────────── Wiederholen ─────────────

    public Result Redo(bool permanentOk = false)
    {
        if (_redo.Count == 0) return new(false, "Es gibt nichts zu wiederholen.", false, []);
        var e = _redo[^1];
        foreach (var i in e.Items)
            if (RedoProblem(e.Kind, i) is { } why) { _redo.RemoveAt(_redo.Count - 1); return new(false, $"„{e.Label}“ lässt sich nicht wiederholen: {why} Es wurde nichts geändert; der Schritt ist aus der Liste genommen.", false, []); }
        // Wiederholen legt wieder in den Papierkorb (Löschen, ersetztes Element) – ohne Papierkorb erst fragen
        if (!permanentOk && e.Items.Select(i => e.Kind == Kind.Loeschen ? i.From : i.ReplacedPath).OfType<string>().FirstOrDefault(p => files.TrashProblem(p) is not null) is { } np)
            return new(false, $"Wiederholen würde „{N(np)}“ endgültig löschen – {files.TrashProblem(np)}.", true, []);
        _redo.RemoveAt(_redo.Count - 1);
        var moves = new List<(string, string?)>(); var done = 0;
        try
        {
            foreach (var i in e.Items) { DoRedo(e.Kind, i, permanentOk, moves); done++; }
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new(false, $"„{e.Label}“ nur teilweise wiederholt ({done} von {e.Items.Count}): {x.Message} Der Schritt ist aus der Liste genommen.", false, moves);
        }
        _undo.Add(e);
        return new(true, $"Wiederholt: {e.Label}.", false, moves);
    }

    string? RedoProblem(Kind k, Item i)
    {
        try { if (k != Kind.Kopieren) files.Guard(i.From); if (i.To is { } t) files.Guard(t); } catch (UnauthorizedAccessException x) { return x.Message; } // Kopieren liest die Quelle nur (sie kann außerhalb liegen)
        string? Parent(string p) => Path.GetDirectoryName(p) is { } d && Directory.Exists(d) ? null : $"Den Ordner „{Path.GetDirectoryName(p)}“ gibt es nicht mehr.";
        switch (k)
        {
            case Kind.NeueDatei or Kind.NeuerOrdner:
                if (Exists(i.To)) return $"„{N(i.To!)}“ gibt es dort schon.";
                return Parent(i.To!);
            case Kind.Umbenennen or Kind.Verschieben or Kind.Kopieren:
                if (!Exists(i.From)) return $"„{N(i.From)}“ gibt es nicht mehr.";
                if (k != Kind.Kopieren && FileUndo.Take(i.From) != i.After) return $"„{N(i.From)}“ wurde inzwischen verändert.";
                if (k == Kind.Kopieren && WriteGuard is { } wg) // Gegenprüfung H4: die Kinderprofil-Prüfung gilt auch beim Wiederholen – für den heutigen Inhalt
                {
                    try
                    {
                        wg(i.To!);
                        if (Directory.Exists(i.From)) foreach (var (rel, _) in CodeTreeOps.PlanTree(i.From).Items) wg(Path.Combine(i.To!, rel));
                    }
                    catch (Exception x) when (x is UnauthorizedAccessException or CodeTreeOps.Problem) { return x is CodeTreeOps.Problem pr ? pr.Sentence : x.Message; }
                }
                if (i.Replaced)
                {
                    if (!Exists(i.ReplacedPath) || FileUndo.Take(i.ReplacedPath!) != i.ReplacedStamp) return $"Am Ziel liegt nicht mehr das zurückgeholte „{N(i.ReplacedPath!)}“ – Trendo ersetzt nichts Unbekanntes.";
                }
                else if (Exists(i.To) && !SameName(i.From, i.To!)) return $"Am Ziel liegt inzwischen „{N(i.To!)}“ – Trendo überschreibt nichts.";
                return Parent(i.To!);
            case Kind.Loeschen:
                if (!Exists(i.From)) return $"„{N(i.From)}“ gibt es nicht mehr.";
                if (i.After is not null && FileUndo.Take(i.From) != i.After) return $"„{N(i.From)}“ wurde inzwischen verändert – Trendo löscht es nicht noch einmal.";
                return null;
        }
        return "Unbekannte Aktion.";
    }

    string? Trash(string p, bool permanentOk)
    {
        if (files.TrashProblem(p) is not null && permanentOk) { files.DeletePermanently(p); return null; }
        var r = files.Trash(p, windowsRecycle);
        return files.IsTrashLocation(r) && Exists(r) ? Path.GetFullPath(r!) : null;
    }

    void DoRedo(Kind k, Item i, bool permanentOk, List<(string, string?)> moves)
    {
        switch (k)
        {
            case Kind.NeueDatei: using (new FileStream(i.To!, FileMode.CreateNew, FileAccess.Write)) { } i.After = FileUndo.Take(i.To!); break;
            case Kind.NeuerOrdner: Directory.CreateDirectory(i.To!); i.After = FileUndo.Take(i.To!); break;
            case Kind.Umbenennen or Kind.Verschieben or Kind.Kopieren:
                if (i.ReplacedPath is { } rp) { moves.Add((rp, null)); i.ReplacedTrash = Trash(rp, permanentOk); i.ReplacedStamp = i.ReplacedTrash is null ? null : FileUndo.Take(i.ReplacedTrash); }
                if (k == Kind.Kopieren) { if (Directory.Exists(i.From)) CodeTreeOps.CopyPlanned(i.From, i.To!, CodeTreeOps.PlanTree(i.From)); else CodeTreeOps.CopyFileSafe(i.From, i.To!); } // S3: ohne Verknüpfungen
                else { MoveCaseAware(i.From, i.To!); moves.Add((i.From, i.To)); }
                i.After = FileUndo.Take(i.To!); break;
            case Kind.Loeschen:
                moves.Add((i.From, null));
                i.To = Trash(i.From, permanentOk); i.After = i.To is null ? null : FileUndo.Take(i.To); break;
        }
    }
}
