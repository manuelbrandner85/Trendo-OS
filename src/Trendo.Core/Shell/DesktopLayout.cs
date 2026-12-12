namespace Trendo.Core.Shell;

/// <summary>T-0828c: Ordner auf dem Trendo-Desktop. Er fasst Symbole zusammen; Programme und Dateien bleiben unberührt. Ordner liegen nie in Ordnern.</summary>
public sealed class DesktopFolder
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = DesktopRules.FolderName;
    public List<string> Items { get; set; } = [];
}

/// <summary>T-0828c: Aussehen und Anordnung der Desktop-Symbole. Welche Symbole auf dem Desktop liegen und in welcher Reihenfolge, steht weiter in
/// <see cref="UserSettings.DesktopIcons"/>; hier steht nur, was dazugekommen ist. Die Standardwerte ergeben genau den bisherigen Desktop.</summary>
public sealed class DesktopLook
{
    /// <summary>Automatisch anordnen: Symbole fließen lückenlos in ihrer Reihenfolge (wie bisher). Aus = jedes Symbol bleibt, wo es hingelegt wurde.</summary>
    public bool Auto { get; set; } = true;
    /// <summary>Am Raster ausrichten (wirkt bei <see cref="Auto"/> = aus).</summary>
    public bool Grid { get; set; } = true;
    /// <summary>Beschriftung unter bzw. auf den Symbolen zeigen.</summary>
    public bool Labels { get; set; } = true;
    /// <summary>Symbolgröße gesamt: klein, mittel (wie bisher) oder gross.</summary>
    public string Size { get; set; } = "mittel";
    public List<DesktopFolder> Folders { get; set; } = [];
    /// <summary>Eigene Namen auf dem Desktop (Symbol → Name). Das Programm heißt überall sonst weiter wie immer.</summary>
    public Dictionary<string, string> Names { get; set; } = [];
    /// <summary>Symbole in doppelter Größe (2 × 2 Rasterfelder).</summary>
    public List<string> Large { get; set; } = [];
    /// <summary>Freie Plätze je Bedienstil: Stil → Symbol → [Spalte, Zeile] in Rasterfeldern. Je Stil getrennt, weil Raster und Ecke verschieden sind.</summary>
    public Dictionary<string, Dictionary<string, double[]>> Places { get; set; } = [];

    public static readonly string[] Sizes = ["klein", "mittel", "gross"];
    public double Factor() => Size switch { "klein" => 0.8, "gross" => 1.25, _ => 1 };

    /// <summary>Von Hand geänderte oder beschädigte Einträge in settings.json dürfen den Desktop nie verhindern.</summary>
    internal void Repair()
    {
        Folders = [.. (Folders ?? []).Where(f => f is not null && DesktopRules.IsFolder(f.Id))]; Names ??= []; Large ??= []; Places ??= [];
        foreach (var f in Folders) { f.Items = [.. (f.Items ?? []).Where(i => !string.IsNullOrEmpty(i) && !DesktopRules.IsFolder(i)).Distinct()]; f.Name = DesktopRules.CleanName(f.Name) is { Length: > 0 } n ? n : DesktopRules.FolderName; }
        foreach (var k in Places.Keys.ToList()) if (Places[k] is null) Places.Remove(k);
        if (!Sizes.Contains(Size)) Size = "mittel";
    }
}

/// <summary>Ein Symbol für die Anordnung. <paramref name="Fixed"/>: Systemsymbole („Dieser PC“), die immer zuerst kommen.</summary>
public sealed record DesktopItem(string Id, bool Large = false, bool Fixed = false);
/// <summary>Platz eines Symbols in Rasterfeldern; <paramref name="Span"/> = Felder je Richtung (1 oder 2).</summary>
public readonly record struct DesktopCell(double Col, double Row, int Span);

/// <summary>T-0828c: Regeln des Startbildschirm-Editors – reine Logik ohne Oberfläche. Echter Desktop und Vorschau im Editor rechnen mit derselben Anordnung.</summary>
public static class DesktopRules
{
    public const string FolderName = "Neuer Ordner", FolderPrefix = "ordner:";
    public const int MaxName = 40;
    const double MaxPlace = 200;

    public static bool IsFolder(string? id) => id?.StartsWith(FolderPrefix, StringComparison.Ordinal) == true;
    public static DesktopFolder? Folder(DesktopLook look, string id) => look.Folders.FirstOrDefault(f => f.Id == id);
    /// <summary>Ordner, in dem das Symbol liegt (nur Ordner, die selbst auf dem Desktop sind).</summary>
    public static DesktopFolder? FolderOf(IList<string> icons, DesktopLook look, string id) => look.Folders.FirstOrDefault(f => f.Items.Contains(id) && icons.Contains(f.Id));
    public static bool On(IList<string> icons, DesktopLook look, string id) => icons.Contains(id) || FolderOf(icons, look, id) is not null;

    public static string CleanName(string? name)
    {
        var s = string.Join(' ', (name ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (s.Length <= MaxName) return s;
        var cut = char.IsHighSurrogate(s[MaxName - 1]) ? MaxName - 1 : MaxName; // kein halbes Zeichen
        return s[..cut].TrimEnd();
    }

    /// <summary>Symbol auf den Desktop legen; liegt es schon dort (auch in einem Ordner), kommt es an die neue Stelle.</summary>
    public static void Add(List<string> icons, DesktopLook look, string id, int index = int.MaxValue)
    {
        if (string.IsNullOrWhiteSpace(id)) return;
        foreach (var f in look.Folders) f.Items.Remove(id);
        var at = icons.IndexOf(id);
        if (at >= 0) { icons.RemoveAt(at); if (at < index) index--; }
        icons.Insert(Math.Clamp(index, 0, icons.Count), id);
        Tidy(icons, look);
    }

    /// <summary>Nur vom Desktop nehmen – nie löschen. Bei einem Ordner verschwinden auch seine Symbole vom Desktop.</summary>
    public static void Remove(List<string> icons, DesktopLook look, IEnumerable<string> ids)
    {
        foreach (var id in ids.ToList())
        {
            icons.RemoveAll(i => i == id);
            foreach (var f in look.Folders) f.Items.Remove(id);
        }
        Tidy(icons, look);
    }

    /// <summary>Symbole (in Desktop-Reihenfolge) vor die Stelle <paramref name="index"/> legen; der Index zählt die Liste ohne die bewegten Symbole.</summary>
    public static void Reorder(List<string> icons, IReadOnlyCollection<string> ids, int index)
    {
        var moving = icons.Where(ids.Contains).ToList();
        icons.RemoveAll(moving.Contains);
        icons.InsertRange(Math.Clamp(index, 0, icons.Count), moving);
    }

    /// <summary>Symbole in einen neuen Ordner legen. Er bekommt den Platz des Symbols <paramref name="at"/>; enthaltene Ordner gehen darin auf.</summary>
    public static DesktopFolder? Group(List<string> icons, DesktopLook look, IEnumerable<string> ids, string? at = null, string? name = null)
    {
        var list = ids.Distinct().ToList(); if (list.Count == 0) return null;
        var items = list.SelectMany(i => IsFolder(i) ? Folder(look, i)?.Items ?? [] : [i]).Distinct().ToList();
        if (items.Count == 0) return null;
        at ??= list.FirstOrDefault(icons.Contains);
        var f = new DesktopFolder { Id = FolderPrefix + Guid.NewGuid().ToString("N")[..10], Name = CleanName(name) is { Length: > 0 } n ? n : FreeFolderName(look), Items = items };
        var spot = at is null ? -1 : icons.IndexOf(at);
        if (spot < 0) icons.Add(f.Id); else icons.Insert(spot, f.Id);
        foreach (var p in look.Places.Values) if (at is not null && p.TryGetValue(at, out var c)) p[f.Id] = c;
        foreach (var o in look.Folders) o.Items.RemoveAll(items.Contains);
        icons.RemoveAll(i => items.Contains(i) || list.Contains(i));
        look.Folders.Add(f);
        Tidy(icons, look);
        return f;
    }

    static string FreeFolderName(DesktopLook look)
    {
        if (look.Folders.All(f => f.Name != FolderName)) return FolderName;
        for (var i = 2; ; i++) if (look.Folders.All(f => f.Name != $"{FolderName} {i}")) return $"{FolderName} {i}";
    }

    public static void IntoFolder(List<string> icons, DesktopLook look, IEnumerable<string> ids, string folder)
    {
        if (Folder(look, folder) is not { } f) return;
        foreach (var id in ids.Where(i => !IsFolder(i)).ToList())
        {
            foreach (var o in look.Folders) o.Items.Remove(id);
            icons.Remove(id); f.Items.Add(id);
        }
        Tidy(icons, look);
    }

    /// <summary>Symbol aus dem Ordner direkt auf den Desktop legen (hinter den Ordner). Ein leerer Ordner verschwindet.</summary>
    public static void TakeOut(List<string> icons, DesktopLook look, string folder, string id)
    {
        if (Folder(look, folder) is not { } f || !f.Items.Remove(id)) return;
        var at = icons.IndexOf(folder);
        icons.Insert(at < 0 ? icons.Count : at + 1, id);
        Tidy(icons, look);
    }

    /// <summary>Ordner auflösen: seine Symbole liegen danach an seiner Stelle auf dem Desktop.</summary>
    public static void Dissolve(List<string> icons, DesktopLook look, string folder)
    {
        if (Folder(look, folder) is not { } f) return;
        var at = icons.IndexOf(folder); if (at < 0) at = icons.Count; else icons.RemoveAt(at);
        icons.InsertRange(at, f.Items.Where(i => !icons.Contains(i)).ToList());
        look.Folders.Remove(f);
        Tidy(icons, look);
    }

    /// <summary>Name auf dem Desktop. Leer oder gleich dem Programmnamen = wieder der normale Name.</summary>
    public static void Rename(DesktopLook look, string id, string? name, string original)
    {
        var n = CleanName(name);
        if (Folder(look, id) is { } f) { if (n.Length > 0) f.Name = n; return; }
        if (n.Length == 0 || n == original) look.Names.Remove(id); else look.Names[id] = n;
    }

    /// <summary>Räumt auf: keine Doppelten, keine leeren oder verwaisten Ordner, keine Angaben zu Symbolen, die nicht mehr auf dem Desktop liegen.</summary>
    public static void Tidy(List<string> icons, DesktopLook look)
    {
        var seen = new HashSet<string>();
        icons.RemoveAll(i => string.IsNullOrEmpty(i) || !seen.Add(i));
        look.Folders.RemoveAll(f => f.Items.Count == 0 || !icons.Contains(f.Id));
        icons.RemoveAll(i => IsFolder(i) && Folder(look, i) is null);
        var on = icons.Concat(look.Folders.SelectMany(f => f.Items)).ToHashSet();
        foreach (var k in look.Names.Keys.Where(k => !on.Contains(k)).ToList()) look.Names.Remove(k);
        look.Large.RemoveAll(i => !icons.Contains(i));
        foreach (var p in look.Places.Values) foreach (var k in p.Keys.Where(k => !icons.Contains(k)).ToList()) p.Remove(k);
    }

    // ---------- Anordnung ----------

    /// <summary>Plätze aller Symbole. Waagerecht (Trendo): Zeilen füllen sich von links, beliebig viele Zeilen. Senkrecht (Windows, Mac, GNOME): Spalten mit
    /// höchstens <paramref name="lines"/> Symbolen. Freie Plätze außerhalb der Fläche rücken an den Rand, belegte Rasterfelder weichen auf das nächste freie aus.</summary>
    public static Dictionary<string, DesktopCell> Arrange(IReadOnlyList<DesktopItem> items, IReadOnlyDictionary<string, double[]>? places, int cols, int lines, bool vertical, bool auto, bool grid)
    {
        cols = Math.Max(1, cols); lines = Math.Max(1, lines);
        var res = new Dictionary<string, DesktopCell>(); var used = new HashSet<(int, int)>();
        int Span(DesktopItem i) => i.Large && (vertical ? lines : cols) >= 2 ? 2 : 1;
        bool Free(int c, int r, int s) { for (var x = c; x < c + s; x++) for (var y = r; y < r + s; y++) if (used.Contains((x, y))) return false; return true; }
        void Take(double c, double r, int s) { for (var x = (int)Math.Floor(c + 0.01); x < Math.Ceiling(c + s - 0.01); x++) for (var y = (int)Math.Floor(r + 0.01); y < Math.Ceiling(r + s - 0.01); y++) used.Add((x, y)); }
        void Flow(DesktopItem i)
        {
            var s = Span(i); var across = (vertical ? lines : cols) - s;
            for (var a = 0; ; a++) for (var b = 0; b <= across; b++)
            {
                var (c, r) = vertical ? (a, b) : (b, a);
                if (!Free(c, r, s)) continue;
                Take(c, r, s); res[i.Id] = new(c, r, s); return;
            }
        }
        foreach (var i in items.Where(i => i.Fixed)) Flow(i);
        var rest = items.Where(i => !i.Fixed && !res.ContainsKey(i.Id)).DistinctBy(i => i.Id).ToList();
        if (!auto && places is not null)
            foreach (var i in rest.ToList())
            {
                if (!places.TryGetValue(i.Id, out var p) || p is not { Length: >= 2 } || !double.IsFinite(p[0]) || !double.IsFinite(p[1])) continue;
                var s = Span(i);
                var c = Math.Clamp(p[0], 0, Math.Max(0, cols - s)); var r = Math.Clamp(p[1], 0, vertical ? Math.Max(0, lines - s) : MaxPlace);
                if (grid)
                {
                    int c0 = (int)Math.Round(c), r0 = (int)Math.Round(r);
                    if (Near(c0, r0, s) is not { } free) continue; // Fläche voll: fließt unten hinter die anderen
                    (c, r) = free;
                }
                Take(c, r, s); res[i.Id] = new(c, r, s); rest.Remove(i);
            }
        foreach (var i in rest) Flow(i);
        return res;

        (int, int)? Near(int c0, int r0, int s)
        {
            int maxC = Math.Max(0, cols - s), maxR = vertical ? Math.Max(0, lines - s) : (int)MaxPlace;
            for (var d = 0; d <= Math.Max(maxC, maxR); d++)
            {
                (int, int)? best = null; var dist = int.MaxValue;
                for (var r = Math.Max(0, r0 - d); r <= Math.Min(maxR, r0 + d); r++)
                    for (var c = Math.Max(0, c0 - d); c <= Math.Min(maxC, c0 + d); c++)
                    {
                        var far = Math.Max(Math.Abs(c - c0), Math.Abs(r - r0)); if (far != d) continue;
                        var sq = (c - c0) * (c - c0) + (r - r0) * (r - r0);
                        if (sq < dist && Free(c, r, s)) { best = (c, r); dist = sq; }
                    }
                if (best is not null) return best;
            }
            return null;
        }
    }

    /// <summary>Automatische Anordnung: an welche Stelle der Reihenfolge (ohne die bewegten Symbole) gehört ein Symbol, das bei Spalte/Zeile losgelassen wird?</summary>
    public static int FlowIndex(IReadOnlyList<string> icons, IReadOnlyDictionary<string, DesktopCell> cells, IReadOnlyCollection<string> moving, double col, double row, bool vertical)
    {
        var rest = icons.Where(i => !moving.Contains(i)).ToList(); var index = 0;
        var (line, along) = vertical ? (Math.Floor(col), row) : (Math.Floor(row), col);
        for (var i = 0; i < rest.Count; i++)
        {
            if (!cells.TryGetValue(rest[i], out var c)) continue;
            var (l, a) = vertical ? (c.Col, c.Row) : (c.Row, c.Col);
            if (l + c.Span <= line || l <= line && a + c.Span / 2.0 < along) index = i + 1;
        }
        return index;
    }

    /// <summary>Reihenfolge so, wie die Symbole gerade zu lesen sind – beim Einschalten von „Automatisch anordnen“ springt nichts durcheinander.</summary>
    public static void OrderByPlace(List<string> icons, IReadOnlyDictionary<string, DesktopCell> cells, bool vertical)
    {
        var sorted = icons.Select((id, i) => (id, i)).OrderBy(x => cells.TryGetValue(x.id, out var c) ? Math.Round(vertical ? c.Col : c.Row) : double.MaxValue)
            .ThenBy(x => cells.TryGetValue(x.id, out var c) ? vertical ? c.Row : c.Col : 0).ThenBy(x => x.i).Select(x => x.id).ToList();
        icons.Clear(); icons.AddRange(sorted);
    }
}
