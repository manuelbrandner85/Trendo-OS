namespace Trendo.Core;

/// <summary>T-0811: Dateibaum Stufe 3 – reine Auswahllogik für den Dateibaum im Code-Editor und in „Code mit KI“ (eigene Umsetzung nach dem Vorbild
/// VS Code / JetBrains / Windows-Explorer): Bereich vom Anker, Umschalten, Treffer eines Auswahlrahmens, Fokus-Bewegung (Pfeile, Bild auf/ab, Pos1/Ende),
/// Pfeil rechts/links (auf-/zuklappen, Eltern-Ordner), Bereich nach Namen („a.txt bis src/hilfe.py“), Mitscrollen am Rand, Statuszeile.
/// Ändert nie etwas auf der Platte – Löschen, Verschieben usw. laufen weiter über <see cref="CodeTreeOps"/> und den Zustimmungsweg.</summary>
public static class CodeTreeAuswahl
{
    /// <summary>Eine sichtbare Zeile des Baums mit Ober- und Unterkante (in den Koordinaten des Baum-Inhalts).</summary>
    public readonly record struct Row(string Path, double Top, double Bottom);

    /// <summary>Eine sichtbare Zeile mit Tiefe (0 = oberste Ebene), Ordner? und zugeklappt? – für Pfeil rechts/links.</summary>
    public sealed record KeyRow(string Path, int Depth, bool IsDir, bool Collapsed);

    static StringComparison Cmp => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
    static string Norm(string p) => System.IO.Path.TrimEndingDirectorySeparator(p);
    /// <summary>Gleicher Eintrag (Groß-/Kleinschreibung wie im Dateisystem, Trennzeichen am Ende egal).</summary>
    public static bool Same(string a, string b) => string.Equals(Norm(a), Norm(b), Cmp);
    static int IndexOf(IReadOnlyList<string> list, string? path)
    {
        if (path is null) return -1;
        for (var i = 0; i < list.Count; i++) if (Same(list[i], path)) return i;
        return -1;
    }

    /// <summary>Sichtbare Einträge in Baum-Reihenfolge (wie <see cref="CodeProject.Tree"/>): Inhalt zugeklappter Ordner fehlt.</summary>
    public static IReadOnlyList<string> VisibleOrder(string root, Func<string, bool> isCollapsed, int max = 4000) =>
        [.. CodeProject.Tree(root, new CollapsedSet(isCollapsed), max).Select(e => e.Path)];

    /// <summary>Zeilen mit Tiefe und Ordner-Zustand zu den sichtbaren Einträgen.</summary>
    public static IReadOnlyList<KeyRow> KeyRows(string root, IReadOnlyList<string> shown, Func<string, bool> isCollapsed, Func<string, bool>? isDir = null)
    {
        var r = Norm(System.IO.Path.GetFullPath(root));
        return [.. shown.Select(p =>
        {
            var rel = System.IO.Path.GetRelativePath(r, p);
            var depth = rel.Count(c => c == System.IO.Path.DirectorySeparatorChar || c == System.IO.Path.AltDirectorySeparatorChar);
            var dir = isDir?.Invoke(p) ?? Directory.Exists(p); // T-0811 K1 (M3): Angabe des Baums statt Plattenzugriff
            return new KeyRow(p, depth, dir, dir && isCollapsed(p));
        })];
    }

    /// <summary>Bereich vom Anker bis <paramref name="to"/> in Baum-Reihenfolge (beide eingeschlossen). Unbekannter Anker = nur <paramref name="to"/>;
    /// unbekanntes Ziel = leer.</summary>
    public static IReadOnlyList<string> Range(IReadOnlyList<string> shown, string? anchor, string to)
    {
        var i1 = IndexOf(shown, to);
        if (i1 < 0) return [];
        var i0 = IndexOf(shown, anchor);
        if (i0 < 0) i0 = i1;
        var list = new List<string>();
        for (var i = Math.Min(i0, i1); i <= Math.Max(i0, i1); i++) list.Add(shown[i]);
        return list;
    }

    /// <summary>T-0812 (Punkt 2): Strg+Umschalt+Pfeil/Pos1/Ende/Bild – Bereich vom Anker bis <paramref name="to"/> zur Grundauswahl <paramref name="basis"/>
    /// dazunehmen (Windows-Explorer / VS Code). Die Grundauswahl bleibt vorne in ihrer Reihenfolge, der Bereich kommt in Baum-Reihenfolge dahinter, nichts doppelt.
    /// Wird der Bereich kleiner, fällt nur weg, was nicht zur Grundauswahl gehört. Unbekannter Anker = nur das Ziel; unbekanntes Ziel = Grundauswahl unverändert.</summary>
    public static List<string> RangeAdd(IReadOnlyList<string> shown, IReadOnlyList<string> basis, string? anchor, string to)
    {
        var list = basis.ToList();
        foreach (var x in Range(shown, anchor, to)) if (IndexOf(list, x) < 0) list.Add(x);
        return list;
    }

    /// <summary>T-0812 (Punkt 3): Ergebnis von „Bereich markieren …“ über die gezeichneten Einträge – <paramref name="Range"/> (leer, wenn ein Ende dahinter liegt),
    /// Zahl aller sichtbaren Einträge und das erste Ende jenseits der Grenze (null = beide Enden gezeichnet).</summary>
    public readonly record struct Bereich(IReadOnlyList<string> Range, int Total, string? Beyond);

    /// <summary>T-0812 (Punkt 3): Bereich von <paramref name="from"/> bis <paramref name="to"/>, aber nur aus den ersten <paramref name="max"/> sichtbaren Einträgen
    /// (so viele zeichnet der Baum). Liegt ein Ende dahinter, wird nichts markiert und das Ende genannt – nie still gekürzt, denn Löschen und Verschieben wirken
    /// auf die Auswahl, und die darf nichts enthalten, was man nicht sieht.</summary>
    public static Bereich RangeShown(IReadOnlyList<string> visible, int max, string from, string to)
    {
        var shown = visible.Take(Math.Max(0, max)).ToList();
        foreach (var x in new[] { from, to })
            if (IndexOf(shown, x) < 0) return new Bereich([], visible.Count, x);
        return new Bereich(Range(shown, from, to), visible.Count, null);
    }

    /// <summary>T-0812 (Punkt 3): die Grenze in Alltagswörtern – „Der Baum zeigt nur die ersten 800 von 837 sichtbaren Einträgen“; <paramref name="capped"/> = die
    /// Zählung hat selbst aufgehört (dann „von über …“). Leer, wenn alles gezeichnet ist.</summary>
    public static string LimitText(int max, int total, bool capped) =>
        total <= max ? "" : $"Der Baum zeigt nur die ersten {max} von {(capped ? "über " + (total - 1) : total.ToString(System.Globalization.CultureInfo.InvariantCulture))} sichtbaren Einträgen";

    /// <summary>T-0812 (Punkt 1): Liegt ein Druck bei <paramref name="x"/> (in der Zeile) im freien Bereich rechts neben dem Namen? Der Name endet bei
    /// <paramref name="nameRight"/>; ein Abstand <paramref name="gap"/> direkt dahinter zählt noch zum Namen (Klick/Ziehen), der rechte Rand der Zeile nicht mehr.</summary>
    public static bool BesideName(double x, double nameRight, double rowWidth, double gap = 8) =>
        !double.IsNaN(x) && !double.IsNaN(nameRight) && x > nameRight + gap && x < rowWidth;

    /// <summary>Eintrag umschalten: markiert → weg, sonst dazu (hinten angehängt). Die Reihenfolge der übrigen bleibt.</summary>
    public static List<string> Toggle(IReadOnlyList<string> selection, string path)
    {
        var list = selection.ToList();
        var k = list.FindIndex(x => Same(x, path));
        if (k >= 0) list.RemoveAt(k); else list.Add(path);
        return list;
    }

    /// <summary>Alle Zeilen, die ein Rahmen von <paramref name="y0"/> bis <paramref name="y1"/> berührt (Richtung egal). Eine Kante allein zählt nicht –
    /// der Rahmen muss in die Zeile hineinreichen. Zugeklappte Ordner haben keine Zeilen für ihren Inhalt, also wird er nie getroffen.</summary>
    public static IReadOnlyList<string> BandHits(IReadOnlyList<Row> rows, double y0, double y1)
    {
        var lo = Math.Min(y0, y1); var hi = Math.Max(y0, y1);
        return [.. rows.Where(r => r.Top < hi && r.Bottom > lo).Select(r => r.Path)];
    }

    /// <summary>Ergebnis des Rahmens: ohne Strg nur die Treffer; mit Strg (Mac ⌘) wird zur bestehenden Auswahl umgeschaltet – schon markierte Treffer fallen weg,
    /// neue kommen dazu (wie im Windows-Explorer).</summary>
    public static List<string> BandApply(IReadOnlyList<string> basis, IReadOnlyList<string> hits, bool toggle)
    {
        if (!toggle) return [.. hits];
        var list = basis.Where(b => !hits.Any(h => Same(h, b))).ToList();
        foreach (var h in hits) if (!basis.Any(b => Same(b, h)) && !list.Any(x => Same(x, h))) list.Add(h);
        return list;
    }

    /// <summary>Fokus um <paramref name="delta"/> Zeilen bewegen (über Ordnergrenzen, an den Enden bleibt er stehen). <see cref="int.MinValue"/> = Pos1,
    /// <see cref="int.MaxValue"/> = Ende. Ohne Fokus: vorwärts der erste, rückwärts der letzte Eintrag. null = Baum leer.</summary>
    public static string? Step(IReadOnlyList<string> shown, string? focus, int delta)
    {
        if (shown.Count == 0) return null;
        var i = IndexOf(shown, focus);
        if (i < 0) return delta >= 0 ? shown[0] : shown[^1];
        var j = (long)i + delta;
        return shown[(int)Math.Clamp(j, 0, shown.Count - 1)];
    }

    /// <summary>Zeilen je „Bild auf/ab“: sichtbare Zeilen weniger eine (eine bleibt zur Orientierung), mindestens 1.</summary>
    public static int PageSize(double viewportHeight, double rowHeight)
    {
        if (!(viewportHeight > 0) || !(rowHeight > 0)) return 1;
        return Math.Max(1, (int)Math.Floor(viewportHeight / rowHeight) - 1);
    }

    /// <summary>Pfeil rechts/links: rechts klappt einen zugeklappten Ordner auf, auf einem offenen springt er zum ersten Eintrag darin; links klappt einen
    /// offenen Ordner zu, sonst springt er zum Eltern-Ordner. Rückgabe: neuer Fokus, aufzuklappender bzw. zuzuklappender Ordner (je null = nichts).</summary>
    public static (string? Focus, string? Expand, string? Collapse) Horizontal(IReadOnlyList<KeyRow> rows, string? focus, bool right)
    {
        var i = -1;
        for (var k = 0; k < rows.Count; k++) if (focus is not null && Same(rows[k].Path, focus)) { i = k; break; }
        if (i < 0) return (null, null, null);
        var r = rows[i];
        if (right)
        {
            if (!r.IsDir) return (null, null, null);
            if (r.Collapsed) return (null, r.Path, null);
            return i + 1 < rows.Count && rows[i + 1].Depth > r.Depth ? (rows[i + 1].Path, null, null) : (null, null, null);
        }
        if (r.IsDir && !r.Collapsed) return (null, null, r.Path);
        for (var k = i - 1; k >= 0; k--) if (rows[k].Depth < r.Depth) return (rows[k].Path, null, null);
        return (null, null, null);
    }

    /// <summary>Bereich nach Namen: „a.txt bis src/hilfe.py“, „von a.txt bis b.txt“, „a.txt – b.txt“, „a.txt..b.txt“. null = kein Bereich erkennbar.</summary>
    public static (string From, string To)? ParseRange(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var t = input.Trim();
        if (t.StartsWith("von ", StringComparison.OrdinalIgnoreCase)) t = t[4..].Trim();
        // Korrektur 1 (H3): „ bis “ hat ausdrücklich Vorrang – Namen mit „ - “, „–“ oder „..“ bleiben dann ganz; die anderen Zeichen nur ohne „bis“
        var kb = t.IndexOf(" bis ", StringComparison.OrdinalIgnoreCase);
        if (kb >= 0) { var a0 = t[..kb].Trim(); var b0 = t[(kb + 5)..].Trim(); return a0.Length > 0 && b0.Length > 0 ? (a0, b0) : null; }
        foreach (var sep in new[] { " – ", " — ", " - ", "..", "…" })
        {
            var k = t.IndexOf(sep, StringComparison.OrdinalIgnoreCase);
            if (k < 0) continue;
            var a = t[..k].Trim(); var b = t[(k + sep.Length)..].Trim();
            return a.Length > 0 && b.Length > 0 ? (a, b) : null;
        }
        return null;
    }

    /// <summary>Mitscrollen beim Aufziehen: Abstand (Bildpunkte je Schritt) für eine Zeigerhöhe <paramref name="y"/> in einer Ansicht der Höhe
    /// <paramref name="viewportHeight"/>. Am oberen Rand negativ, am unteren positiv, in der Mitte 0; je weiter hinaus, desto schneller (gedeckelt).</summary>
    public static double AutoScroll(double y, double viewportHeight, double edge = 24, double max = 60)
    {
        if (y < edge) return -Math.Min(max, 6 + (edge - y) / 2);
        if (y > viewportHeight - edge) return Math.Min(max, 6 + (y - (viewportHeight - edge)) / 2);
        return 0;
    }

    /// <summary>Statuszeile in Alltagswörtern: „5 markiert“ (leer bei 0).</summary>
    public static string CountText(int n) => n <= 0 ? "" : $"{n} markiert";

    /// <summary>Hülle, damit <see cref="CodeProject.Tree"/> eine Frage „zugeklappt?“ nutzen kann (es fragt nur <c>Contains</c>).</summary>
    sealed class CollapsedSet(Func<string, bool> isCollapsed) : ISet<string>
    {
        public bool Contains(string item) => isCollapsed(item);
        public int Count => 0; public bool IsReadOnly => true;
        public bool Add(string item) => throw new NotSupportedException();
        void ICollection<string>.Add(string item) => throw new NotSupportedException();
        public void Clear() => throw new NotSupportedException();
        public void CopyTo(string[] array, int arrayIndex) { }
        public bool Remove(string item) => throw new NotSupportedException();
        public IEnumerator<string> GetEnumerator() => Enumerable.Empty<string>().GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
        public void ExceptWith(IEnumerable<string> other) => throw new NotSupportedException();
        public void IntersectWith(IEnumerable<string> other) => throw new NotSupportedException();
        public bool IsProperSubsetOf(IEnumerable<string> other) => throw new NotSupportedException();
        public bool IsProperSupersetOf(IEnumerable<string> other) => throw new NotSupportedException();
        public bool IsSubsetOf(IEnumerable<string> other) => throw new NotSupportedException();
        public bool IsSupersetOf(IEnumerable<string> other) => throw new NotSupportedException();
        public bool Overlaps(IEnumerable<string> other) => throw new NotSupportedException();
        public bool SetEquals(IEnumerable<string> other) => throw new NotSupportedException();
        public void SymmetricExceptWith(IEnumerable<string> other) => throw new NotSupportedException();
        public void UnionWith(IEnumerable<string> other) => throw new NotSupportedException();
    }
}
