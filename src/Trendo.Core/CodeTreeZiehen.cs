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
    public sealed record Moved(string From, string To, bool Copy, string? Replaced = null, string? ReplacedTrash = null);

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
    /// (rot statt gold) und als Hinweis: ein Ordner nicht in sich selbst oder einen eigenen Unterordner; das Projekt selbst nicht.</summary>
    public static Problem? DropProblem(string root, string src, string targetDir)
    {
        var name = System.IO.Path.GetFileName(System.IO.Path.TrimEndingDirectorySeparator(src));
        if (UnderOrSame(root, src) && string.Equals(System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(src)), System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(root)), PathCmp))
            return new Problem("Den Projektordner selbst kann man im Dateibaum nicht verschieben.", "einzelne Dateien oder Unterordner ziehen.");
        if (Directory.Exists(src) && UnderOrSame(src, targetDir))
            return new Problem($"„{name}“ kann nicht in sich selbst oder in einen eigenen Unterordner abgelegt werden.", "einen anderen Zielordner wählen – zum Beispiel den Ordner darüber.");
        return null;
    }

    /// <summary>Datei oder Ordner in den Projektordner <paramref name="targetDir"/> verschieben (<paramref name="copy"/> = false) oder kopieren.
    /// Quellen außerhalb des Projekts (Explorer, Programm „Dateien“) werden immer kopiert, nie verschoben. Bei gleichem Namen am Ziel:
    /// <see cref="Clash.Ask"/> ändert nichts und meldet die Kollision; <see cref="Clash.KeepBoth"/> legt „name (2)“ an; <see cref="Clash.Replace"/>
    /// legt das Vorhandene in den Papierkorb (gibt es keinen, wird nichts geändert – nie still endgültig). <paramref name="writeGuard"/> prüft jedes
    /// Ziel vorher (Kinderprofil: keine ausführbaren Endungen) und wirft, wenn es nicht erlaubt ist.</summary>
    public static Outcome Transfer(string root, string src, string targetDir, bool copy, Clash clash, FileBrowser files, Action<string>? windowsRecycle, Action<string>? writeGuard = null)
    {
        var dir = Inside(root, targetDir);
        if (!Directory.Exists(dir)) throw new Problem($"Den Ordner „{DirLabel(dir, root)}“ gibt es im Projekt nicht.", "einen vorhandenen Ordner wählen – oder vorher mit „Neuer Ordner …“ anlegen.");
        var inProject = UnderOrSame(root, src);
        string s;
        if (inProject) s = Inside(root, src, allowLinkItself: true);
        else
        {
            s = System.IO.Path.TrimEndingDirectorySeparator(System.IO.Path.GetFullPath(src));
            copy = true; // von außen immer kopieren – das Original bleibt, wo es ist
            if (Taken(s) && File.GetAttributes(s).HasFlag(FileAttributes.ReparsePoint))
                throw new Problem($"„{System.IO.Path.GetFileName(s)}“ ist eine Verknüpfung auf einen anderen Ort.", "die Dateien am eigentlichen Ort ziehen.");
        }
        if (!Taken(s)) throw new Problem($"„{System.IO.Path.GetFileName(s)}“ gibt es nicht mehr.", "den Dateibaum neu laden – vielleicht wurde es schon verschoben.");
        if (DropProblem(root, s, dir) is { } dp) throw dp;
        var name = System.IO.Path.GetFileName(s);
        if (NameProblem(name) is { } np) throw np;
        if (!copy && string.Equals(System.IO.Path.GetDirectoryName(s), System.IO.Path.TrimEndingDirectorySeparator(dir), PathCmp))
            return new Outcome(null, null, $"„{name}“ liegt schon in „{DirLabel(dir, root)}“.");
        var dst = Inside(root, System.IO.Path.Combine(dir, name), allowLinkItself: true);
        string? replaced = null, replacedTrash = null;
        if (copy && string.Equals(dst, s, PathCmp)) dst = System.IO.Path.Combine(dir, Suggest(dir, name)); // Kopie in denselben Ordner: wie im Explorer gleich „name (2)“
        else if (Taken(dst))
        {
            switch (clash)
            {
                case Clash.Ask: return new Outcome(null, dst, null);
                case Clash.KeepBoth: dst = System.IO.Path.Combine(dir, Suggest(dir, name)); break;
                default:
                    if (UnderOrSame(dst, s)) throw new Problem($"„{name}“ im Ziel enthält das, was du ziehst – Ersetzen würde es mitlöschen.", "„Beide behalten“ wählen oder einen anderen Zielordner nehmen.");
                    writeGuard?.Invoke(dst);
                    try { replacedTrash = files.Trash(dst, windowsRecycle); }
                    catch (NoRecycleBinException) { throw new Problem($"Ersetzen ginge hier nur endgültig – auf diesem Laufwerk gibt es keinen Papierkorb für das alte „{name}“.", "„Beide behalten“ wählen – oder das alte vorher selbst sichern und löschen."); }
                    replaced = dst;
                    break;
            }
        }
        writeGuard?.Invoke(dst);
        if (writeGuard is not null && Directory.Exists(s))
            foreach (var f in Directory.EnumerateFileSystemEntries(s, "*", new EnumerationOptions { RecurseSubdirectories = true, AttributesToSkip = 0, IgnoreInaccessible = false }))
                writeGuard(System.IO.Path.Combine(dst, System.IO.Path.GetRelativePath(s, f)));
        if (copy) { if (Directory.Exists(s)) FileBrowser.CopyDir(s, dst); else File.Copy(s, dst, overwrite: false); }
        else FileBrowser.MoveAny(s, dst);
        return new Outcome(new Moved(s, dst, copy, replaced, replacedTrash), null, null);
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
        public bool Replaced { get; internal set; }
        public string? ReplacedTrash { get; internal set; }
        public FileUndo.Stamp? ReplacedStamp { get; internal set; }
    }

    public sealed record Entry(Kind Kind, IReadOnlyList<Item> Items, string Label);

    /// <summary>Ergebnis: erledigt, Satz für die Meldung, ob erst endgültiges Löschen erlaubt werden muss (dann ist nichts geändert und der Schritt
    /// bleibt in der Liste), und Lageänderungen (alt → neu, neu = null: weg) für offene Reiter.</summary>
    public sealed record Result(bool Done, string Message, bool NeedsPermanent, IReadOnlyList<(string Old, string? New)> Moves);

    readonly List<Entry> _undo = [], _redo = [];
    public int Max { get; init; } = 50;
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

    /// <summary>Ein Ablegen (Verschieben oder Kopieren, auch mehrere Elemente) als ein Schritt.</summary>
    public void RecordTransfer(IReadOnlyList<CodeTreeOps.Moved> done, string root)
    {
        if (done.Count == 0) return;
        var copy = done[0].Copy;
        var items = done.Select(m => new Item(m.From, m.To)
        {
            After = FileUndo.Take(m.To), Replaced = m.Replaced is not null, ReplacedTrash = m.ReplacedTrash is not null && Exists(m.ReplacedTrash) ? m.ReplacedTrash : null,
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
            ? [.. e.Items.SelectMany(i => e.Kind is Kind.Umbenennen or Kind.Verschieben or Kind.Loeschen ? new[] { i.From } : []).Concat(e.Items.Where(i => i.Replaced && i.To is not null).Select(i => i.To!))]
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
                if (i.ReplacedTrash is { } rt && (!Exists(rt) || FileUndo.Take(rt) != i.ReplacedStamp)) return $"Das ersetzte „{N(i.To!)}“ ist nicht mehr im Papierkorb (Papierkorb geleert oder schon zurückgeholt).";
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
                if (i.ReplacedTrash is { } rt) files.Restore(rt, i.To!);
                break;
            case Kind.Kopieren:
                Remove(i.To!, permanentOk); moves.Add((i.To!, null)); // die Kopie kommt in den Papierkorb
                if (i.ReplacedTrash is { } rt2) files.Restore(rt2, i.To!);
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
        if (!permanentOk && e.Items.Select(i => e.Kind == Kind.Loeschen ? i.From : i.Replaced ? i.To : null).OfType<string>().FirstOrDefault(p => files.TrashProblem(p) is not null) is { } np)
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
                if (i.Replaced)
                {
                    if (!Exists(i.To) || FileUndo.Take(i.To!) != i.ReplacedStamp) return $"Am Ziel liegt nicht mehr das zurückgeholte „{N(i.To!)}“ – Trendo ersetzt nichts Unbekanntes.";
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
                if (i.Replaced) { moves.Add((i.To!, null)); i.ReplacedTrash = Trash(i.To!, permanentOk); i.ReplacedStamp = i.ReplacedTrash is null ? null : FileUndo.Take(i.ReplacedTrash); }
                if (k == Kind.Kopieren) { if (Directory.Exists(i.From)) FileBrowser.CopyDir(i.From, i.To!); else File.Copy(i.From, i.To!, overwrite: false); }
                else { MoveCaseAware(i.From, i.To!); moves.Add((i.From, i.To)); }
                i.After = FileUndo.Take(i.To!); break;
            case Kind.Loeschen:
                moves.Add((i.From, null));
                i.To = Trash(i.From, permanentOk); i.After = i.To is null ? null : FileUndo.Take(i.To); break;
        }
    }
}
