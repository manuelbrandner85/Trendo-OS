using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Office;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0228 Stufe C: Trendo Tabelle – eigenes Tabellenprogramm (wie Excel/Calc) mit Startseite (G1), Menüband (G2),
/// Seitenleiste „Zelle &amp; Funktionen“ (G4) und Statusleiste mit Summe/Mittelwert/Anzahl (G5). Dateien: XLSX, ODS, CSV.</summary>
public partial class MainWindow
{
    public SheetDoc SheetDocument { get; private set; } = new();
    public string? SheetPath { get; private set; }
    public bool SheetDirty { get; private set; }
    public int SheetIndex { get; private set; }
    public Sheet ActiveSheet => SheetDocument.Sheets[Math.Clamp(SheetIndex, 0, SheetDocument.Sheets.Count - 1)];
    public SheetGridView? SheetGrid { get; private set; }
    /// <summary>G1: Startseite zeigen, solange noch keine Mappe offen ist.</summary>
    public bool SheetStartVisible { get; private set; } = true;
    private SheetCalc _shCalc = new(new SheetDoc());
    private readonly List<SheetDoc> _shUndo = [], _shRedo = [];
    private string _shMsg = "", _shRibbon = "start", _shFnQuery = "";
    private (int Row, int Col) _shActive, _shAnchor; private int _shTop, _shLeft;
    private List<(int Row, int Col, Cell Cell)>? _shClip; private (int Row, int Col) _shClipOrigin;
    private bool _shLandscape; private readonly List<SheetChartView> _shCharts = [];
    private Button? _shListBtn; private Border? _shPrompt; private (string Name, string Label, string Initial, Action<string> Ok)? _shPending;
    private TextBox? _shFormula, _shEditor; private TextBlock? _shName, _shStats; private Canvas? _shOverlay;

    private void InitTabelle()
    {
        _showMap["tabelle"] = SheetPageView;
        PageModules["tabelle"] = "SYS-10";
        ExtraPages.Add(("Trendo Tabelle", "tabelle", ["tabelle", "excel", "calc", "xlsx", "ods", "csv", "rechnen", "haushaltsbuch", "summe", "formel"]));
    }

    // ---------- Öffentliche Wege (auch für Tests und die KI) ----------
    public void SheetNew(string template = "leer")
    {
        SheetDocument = SheetTemplates.Create(template); SheetPath = null; SheetDirty = false; SheetIndex = 0; ResetSheetState(); ImportGuardClear("tabelle");
        _shMsg = template == "leer" ? "Neue Mappe." : $"Vorlage „{SheetTemplates.Builtin.First(t => t.Id == template).Name}“ – Werte einfach überschreiben, die Formeln rechnen mit.";
    }

    public void SheetOpen(string path)
    {
        SheetDocument = SheetFiles.Open(path); SheetIndex = 0; ResetSheetState(); _shAusCsv = CsvSpalten.AlsText(ActiveSheet).Count > 0;
        SheetPath = Path.GetExtension(path).ToLowerInvariant() is ".xlsx" or ".ods" ? path : null; SheetDirty = false;
        _shMsg = $"Geöffnet: {Path.GetFileName(path)}"; RememberSheetRecent(path);
        ImportGuardSet("tabelle", path, SheetDocument.Import); // T-0682
        _core.Audit.Append(Principal.LocalOwner.Name, "tabelle.open", Path.GetFileName(path));
    }

    /// <summary>Speichert die Mappe. Liefert false, wenn das Speichern aufgehalten wurde, weil es eine fremde Datei mit nicht übernommenen Inhalten überschriebe (T-0682).</summary>
    public bool SheetSaveAs(string path)
    {
        UserFile(path); // T-0764 (12. Prüfrunde): Ort/Name bestimmt der Nutzer – Kinder nur Freigabe, keine ausführbare Endung
        if (ImportGuardStops("tabelle", path)) { _shMsg = ImportStopMessage("tabelle"); return false; }
        if (path.EndsWith(".csv", StringComparison.OrdinalIgnoreCase)) SheetFiles.WriteCsv(SheetDocument, ActiveSheet, path);
        else { SheetFiles.Save(SheetDocument, path); if (!path.EndsWith(".ods", StringComparison.OrdinalIgnoreCase)) { SheetPath = path; SheetDirty = false; OfficeSaved("tabelle"); ImportGuardClear("tabelle"); } }
        RememberSheetRecent(path); _shMsg = $"Gespeichert: {Path.GetFileName(path)}";
        _core.Audit.Append(Principal.LocalOwner.Name, "tabelle.save", Path.GetFileName(path));
        return true;
    }

    public void SheetShowStart() => SheetStartVisible = true;

    /// <summary>E1: Fenster fixieren – Zeilen oberhalb/Spalten links der aktiven Zelle bleiben stehen.</summary>
    public void SheetToggleFreeze()
    {
        SheetSnapshot();
        if (SheetGrid is { } g) g.ToggleFreeze();
        else if (ActiveSheet.FreezeRows > 0 || ActiveSheet.FreezeCols > 0) ActiveSheet.FreezeRows = ActiveSheet.FreezeCols = 0;
        else { ActiveSheet.FreezeRows = Math.Max(1, _shActive.Row); ActiveSheet.FreezeCols = _shActive.Col; }
        SheetDirty = true;
        _shMsg = ActiveSheet.FreezeRows + ActiveSheet.FreezeCols > 0 ? $"Fixiert: {ActiveSheet.FreezeRows} Zeile(n), {ActiveSheet.FreezeCols} Spalte(n)." : "Fixierung aufgehoben.";
    }

    /// <summary>Zelle setzen wie durch Eintippen (mit Rückgängig).</summary>
    public void SheetSetCell(string a1, string raw) { var (r, c) = Addr.Parse(a1); if (!CanWrite(r, c, raw)) return; SheetSnapshot(); WriteCell(r, c, raw); SheetChanged(); }

    /// <summary>Bereich markieren, z. B. „B2“ oder „A1:C4“.</summary>
    public void SheetSelect(string range)
    {
        var (t, l, b, r) = range.Contains(':') ? Addr.Range(range) : (Addr.Parse(range).Row, Addr.Parse(range).Col, Addr.Parse(range).Row, Addr.Parse(range).Col);
        _shAnchor = (t, l); _shActive = (b, r);
        if (SheetGrid is { } g) g.SelectRange(t, l, b, r);
        RefreshSheetChrome();
    }

    public string SheetDisplay(string a1) { var (r, c) = Addr.Parse(a1); return _shCalc.Display(ActiveSheet, r, c); }

    /// <summary>G5: Summe, Mittelwert und Anzahl der markierten Zahlen.</summary>
    public (double Sum, double? Average, int Count, int Numbers) SheetSelectionStats()
    {
        var (t, l, b, r) = Sel();
        double sum = 0; int count = 0, nums = 0;
        foreach (var kv in ActiveSheet.Cells)
        {
            var (row, col) = kv.Key;
            if (row < t || row > b || col < l || col > r || kv.Value.Raw.Length == 0 || ActiveSheet.HiddenRows.Contains(row)) continue;
            count++;
            var v = _shCalc.Value(ActiveSheet, row, col);
            if (v.IsNumber) { sum += v.Number; nums++; }
        }
        return (sum, nums > 0 ? sum / nums : null, count, nums);
    }

    internal int SheetUndoCount => _shUndo.Count;
    public void SheetUndo() { if (_shUndo.Count == 0) return; _shRedo.Add(SheetDocument); SheetDocument = _shUndo[^1]; _shUndo.RemoveAt(_shUndo.Count - 1); AfterDocSwap(); }
    public void SheetRedo() { if (_shRedo.Count == 0) return; _shUndo.Add(SheetDocument); SheetDocument = _shRedo[^1]; _shRedo.RemoveAt(_shRedo.Count - 1); AfterDocSwap(); }

    /// <summary>Σ: Summe unter/neben die Zahlen setzen (wie AutoSumme).</summary>
    public void SheetAutoSum()
    {
        var (t, l, b, r) = Sel(); var s = ActiveSheet;
        SheetSnapshot();
        if (t == b && l == r)
        {
            // Zahlen direkt darüber suchen, sonst links davon
            var top = t - 1; while (top >= 0 && _shCalc.Value(s, top, l).IsNumber) top--;
            if (top < t - 1) WriteCell(t, l, $"=SUMME({Addr.Name(top + 1, l)}:{Addr.Name(t - 1, l)})");
            else
            {
                var left = l - 1; while (left >= 0 && _shCalc.Value(s, t, left).IsNumber) left--;
                WriteCell(t, l, left < l - 1 ? $"=SUMME({Addr.Name(t, left + 1)}:{Addr.Name(t, l - 1)})" : "=SUMME()");
            }
        }
        else for (var c = l; c <= r; c++) WriteCell(b + 1, c, $"=SUMME({Addr.Name(t, c)}:{Addr.Name(b, c)})");
        SheetChanged();
    }

    public void SheetSort(bool ascending)
    {
        var (t, l, b, r) = Region(); var by = _shActive.Col;
        SheetSnapshot(); ActiveSheet.SortRows(t, b, l, r, by, ascending, SheetDocument); SheetChanged();
        _shMsg = $"Sortiert nach Spalte {Addr.Col(by)} ({(ascending ? "A–Z" : "Z–A")}).";
    }

    /// <summary>Filter: nur Zeilen zeigen, deren Wert in dieser Spalte der aktiven Zelle gleicht.</summary>
    public void SheetFilterLikeActive()
    {
        var (t, _, b, _) = Region(); var key = _shCalc.Display(ActiveSheet, _shActive.Row, _shActive.Col); var target = _shCalc.Value(ActiveSheet, _shActive.Row, _shActive.Col);
        var hidden = ActiveSheet.Filter(t - 1, b, _shActive.Col, v => v.Kind == target.Kind && (v.Kind == CellValue.K.Text ? v.Text == target.Text : v.Number == target.Number), SheetDocument);
        _shMsg = $"Filter „{key}“: {hidden} Zeile(n) ausgeblendet."; SheetDirty = true;
    }

    public void SheetFill(bool down = true)
    {
        var (t, l, b, r) = Sel(); var s = ActiveSheet;
        if (down ? t == b : l == r) { _shMsg = "Zum Ausfüllen erst die Startwerte und die leeren Zellen darunter markieren."; return; }
        SheetSnapshot();
        for (var k = down ? l : t; k <= (down ? r : b); k++)
        {
            var seed = new List<string>(); var seedCells = new List<(int, int)>();
            for (var i = down ? t : l; i <= (down ? b : r); i++) { var (rr, cc) = down ? (i, k) : (k, i); var raw = s.Raw(rr, cc); if (raw.Length == 0) break; seed.Add(raw); seedCells.Add((rr, cc)); }
            if (seed.Count == 0) continue;
            var total = (down ? b - t : r - l) + 1 - seed.Count;
            if (seed.Any(x => x.StartsWith('=')))
            {
                var (sr, sc) = seedCells[^1];
                for (var n = 1; n <= total; n++)
                {
                    var (rr, cc) = down ? (sr + n, sc) : (sr, sc + n);
                    WriteCell(rr, cc, Formula.ShiftRefs(seed[^1], s.Name, 0, down ? n : 0, 0, down ? 0 : n));
                    s.GetOrAdd(rr, cc).Format = s.Get(sr, sc)?.Format ?? NumFmt.Standard;
                }
                continue;
            }
            var alsText = s.Get(seedCells[^1].Item1, seedCells[^1].Item2)?.Format == NumFmt.Text; // T-0829c7: 01067 als Text → 01068 als Text
            var next = SheetSeries.Continue(seed, total);
            for (var n = 0; n < next.Count; n++) { var (rr, cc) = down ? (t + seed.Count + n, k) : (k, l + seed.Count + n); if (alsText) s.GetOrAdd(rr, cc).Format = NumFmt.Text; WriteCell(rr, cc, next[n]); }
        }
        SheetChanged(); _shMsg = "Ausgefüllt.";
    }

    /// <summary>E2: Diagramm aus der Markierung (oder der ganzen Liste) einfügen.</summary>
    public SheetChart SheetInsertChart(ChartKind kind)
    {
        var (t, l, b, r) = Sel();
        if (t == b && l == r) { var reg = Region(); (t, l, b, r) = (Math.Max(0, reg.Top - 1), reg.Left, reg.Bottom, reg.Right); }
        var range = $"{Addr.Name(t, l)}:{Addr.Name(b, r)}";
        var d = ChartData.From(ActiveSheet, _shCalc, range);
        var title = d.Series.Count == 1 && !d.Series[0].Name.StartsWith("Reihe ", StringComparison.Ordinal) ? d.Series[0].Name : kind switch { ChartKind.Kreis => "Anteile", ChartKind.Linie => "Verlauf", _ => "Vergleich" };
        var ch = new SheetChart(kind, range, title);
        SheetSnapshot(); ActiveSheet.Charts.Add(ch); SheetDirty = true;
        _shMsg = $"Diagramm „{title}“ aus {range} eingefügt – es rechnet mit, wenn du Zahlen änderst.";
        return ch;
    }

    /// <summary>E3: als PDF speichern (A4, auf Seitenbreite angepasst, Kopfzeile wiederholt, Diagramme dabei).</summary>
    public int SheetExportPdf(string path) => SheetPdf.Export(SheetDocument, ActiveSheet, UserFile(path), new SheetPdf.Options(Landscape: _shLandscape)); // T-0764 (12. Prüfrunde): Ort/Name bestimmt der Nutzer – Kinder nur Freigabe, keine ausführbare Endung

    public void SheetSetLandscape(bool on) => _shLandscape = on;

    private void SheetPdfClick()
    {
        try
        {
            var f = DefaultSheetName(".pdf"); var n = SheetExportPdf(f);
            _shMsg = $"PDF gespeichert: {Path.GetFileName(f)} ({n} Seite{(n == 1 ? "" : "n")})";
            Toast($"PDF gespeichert: {Path.GetFileName(f)}", ("Öffnen", new Action(() => Launch(f))), ("Ordner öffnen", new Action(() => Launch(Path.GetDirectoryName(f)!))));
            _core.Audit.Append(Principal.LocalOwner.Name, "tabelle.pdf", Path.GetFileName(f));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { _shMsg = "PDF ging nicht: " + Trendo.Core.FriendlyError.Say(ex); }
    }

    private void SheetPrint()
    {
        try
        {
            var f = Path.Combine(Path.GetTempPath(), $"trendo-druck-{DateTime.Now:yyyyMMdd-HHmmss}.pdf");
            SheetExportPdf(f);
            var sumatra = ToolPath("sumatra");
            if (!CanManageSoftware) { OpenPdf(f); Show("pdf"); _shMsg = NurErwachseneDrucken; _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "User fehlt ManageSoftware: drucken " + Path.GetFileName(f)); return; } // T-0764 (7. Prüfrunde): nie über Windows
            if (sumatra is not null && !_opt.Isolated) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(sumatra, $"-print-dialog \"{f}\"") { UseShellExecute = false });
            else Launch(f);
            _shMsg = "Druckansicht geöffnet – dort Drucker wählen.";
            _core.Audit.Append(Principal.LocalOwner.Name, "tabelle.print", Path.GetFileName(f));
        }
        catch (Exception ex) when (ex is IOException or System.ComponentModel.Win32Exception or InvalidOperationException) { _shMsg = "Drucken ging nicht: " + Trendo.Core.FriendlyError.Say(ex); }
    }

    // ---------- E5–E9 ----------
    string SelRange() { var (t, l, b, r) = Sel(); return t == b && l == r ? Addr.Name(t, l) : $"{Addr.Name(t, l)}:{Addr.Name(b, r)}"; }

    /// <summary>E5: Regel für die Markierung hinzufügen (Farbe nach Wert, Farbskala, Datenbalken).</summary>
    public void SheetAddCond(CondKind kind, CondOp op = CondOp.Groesser, double v1 = 0, double v2 = 0, string? text = null)
    {
        SheetSnapshot();
        var fill = kind == CondKind.Datenbalken ? "#FF63A0F0" : op switch { CondOp.Kleiner => "#FFFDE2E2", CondOp.Groesser => "#FFD1FAE5", CondOp.Enthaelt => "#FFFFF3B0", _ => "#FFDCE8FB" };
        ActiveSheet.CondRules.Add(new CondRule(SelRange(), kind, op, v1, v2, fill, text));
        SheetChanged(); _shMsg = $"Regel für {SelRange()} hinzugefügt.";
    }

    public void SheetClearCond()
    {
        SheetSnapshot(); var (t, l, b, r) = Sel();
        var n = ActiveSheet.CondRules.RemoveAll(x => { var (a1, a2, a3, a4) = Addr.Range(x.Range.Contains(':') ? x.Range : x.Range + ":" + x.Range); return a1 <= b && a3 >= t && a2 <= r && a4 >= l; });
        SheetChanged(); _shMsg = $"{n} Regel(n) entfernt.";
    }

    /// <summary>E6: Auswahlliste für die Markierung (Einträge mit „;“ getrennt). Leer = Liste entfernen.</summary>
    public void SheetSetValidation(string items)
    {
        SheetSnapshot(); var range = SelRange();
        ActiveSheet.Validations.RemoveAll(v => v.Range == range);
        var list = items.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (list.Count > 0) ActiveSheet.Validations.Add(new ValidationRule(range, list));
        SheetChanged(); _shMsg = list.Count > 0 ? $"Auswahlliste für {range}: {string.Join(", ", list)}" : "Auswahlliste entfernt.";
    }

    /// <summary>E7: Markierung (oder ganze Liste) als Tabelle formatieren, optional mit Summenzeile.</summary>
    public void SheetFormatAsTable(bool totals)
    {
        var (t, l, b, r) = Sel(); if (t == b) { var reg = Region(); (t, l, b, r) = (Math.Max(0, reg.Top - 1), reg.Left, reg.Bottom, reg.Right); }
        SheetSnapshot(); var tr = SheetExtras.FormatAsTable(ActiveSheet, _shCalc, t, l, b, r, totals);
        if (ActiveSheet.FreezeRows == 0 && t == 0) ActiveSheet.FreezeRows = 1;
        SheetChanged(); _shMsg = tr >= 0 ? $"Als Tabelle formatiert, Summen in Zeile {tr + 1}." : "Als Tabelle formatiert.";
    }

    public int SheetRemoveDuplicates()
    {
        var (t, l, b, r) = Sel(); if (t == b) (t, l, b, r) = Region();
        SheetSnapshot(); var n = SheetExtras.RemoveDuplicates(ActiveSheet, _shCalc, t, l, b, r); SheetChanged();
        _shMsg = n == 0 ? "Keine doppelten Zeilen gefunden." : $"{n} doppelte Zeile(n) entfernt."; return n;
    }

    public void SheetTextToColumns(char sep)
    {
        var (t, l, b, _) = Sel(); if (t == b) { var reg = Region(); (t, b) = (reg.Top, reg.Bottom); }
        SheetSnapshot(); var n = SheetExtras.TextToColumns(ActiveSheet, t, b, l, sep); SheetChanged();
        _shMsg = $"Aufgeteilt auf {n} Spalte(n).";
    }

    /// <summary>E8: Blitzvorschau – Beispiel in die erste Zeile tippen, Trendo füllt den Rest der Spalte (Strg+E).</summary>
    public int SheetFlashFill()
    {
        var reg = Region(); var col = _shActive.Col;
        SheetSnapshot();
        // erst mit der ersten Zeile als Beispiel versuchen, sonst ist sie eine Kopfzeile
        var n = SheetExtras.FlashFill(ActiveSheet, _shCalc, 0, reg.Bottom, col);
        if (n == 0 && reg.Top > 0) n = SheetExtras.FlashFill(ActiveSheet, _shCalc, reg.Top, reg.Bottom, col);
        SheetChanged();
        _shMsg = n > 0 ? $"Blitzvorschau: {n} Zelle(n) ausgefüllt." : "Blitzvorschau: Erst ein Beispiel in diese Spalte tippen (z. B. den Nachnamen aus „Erika Muster“)."; return n;
    }

    /// <summary>E9: Notiz an der aktiven Zelle (leer = entfernen).</summary>
    public void SheetSetNote(string text)
    {
        SheetSnapshot(); var cell = ActiveSheet.GetOrAdd(_shActive.Row, _shActive.Col); cell.Note = text.Trim().Length == 0 ? null : text.Trim();
        ActiveSheet.Compact(); SheetChanged(); _shMsg = cell.Note is null ? "Notiz entfernt." : $"Notiz an {Addr.Name(_shActive.Row, _shActive.Col)}.";
    }

    public void SheetToggleProtect() { SheetSnapshot(); ActiveSheet.Protected = !ActiveSheet.Protected; SheetChanged(); _shMsg = ActiveSheet.Protected ? "Blatt geschützt – nur freigegebene Zellen lassen sich ändern." : "Blattschutz aufgehoben."; }

    public void SheetToggleUnlocked() { var on = !(ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Unlocked ?? false); ForSelection(c => c.Unlocked = on); _shMsg = on ? "Zellen freigegeben (bleiben bei Blattschutz änderbar)." : "Freigabe aufgehoben."; }

    /// <summary>Darf hier geschrieben werden? Blattschutz und Auswahlliste prüfen; sonst Meldung.</summary>
    bool CanWrite(int r, int c, string raw)
    {
        if (ActiveSheet.Protected && !(ActiveSheet.Get(r, c)?.Unlocked ?? false)) { _shMsg = "Diese Zelle ist geschützt. Unter „Überprüfen“ den Blattschutz aufheben."; Toast(_shMsg); RefreshSheetChrome(); return false; }
        var rule = SheetExtras.ValidationFor(ActiveSheet, r, c);
        if (!SheetExtras.Allowed(rule, raw)) { _shMsg = $"Hier passt nur: {string.Join(", ", rule!.Items)}"; Toast(_shMsg); RefreshSheetChrome(); return false; }
        return true;
    }

    /// <summary>Kleines Eingabefeld über dem Raster (für Werte, Listen, Notizen).</summary>
    private void SheetPrompt(string name, string label, string initial, Action<string> ok) { _shPending = (name, label, initial, ok); ShowSheetPrompt(); }

    /// <summary>Offenes Eingabefeld (über das Neuzeichnen der Seite hinweg) ins Raster legen.</summary>
    private void ShowSheetPrompt()
    {
        if (_shOverlay is null || _shPending is not { } pending) return;
        var (name, label, initial, ok) = pending;
        if (_shPrompt is not null) _shOverlay.Children.Remove(_shPrompt);
        var tb = new TextBox { Name = name, Text = initial, Width = 320 };
        var go = new Button { Name = name + "-ok", Content = "OK", Background = Accent, Focusable = false };
        var cancel = new Button { Content = "Abbrechen", Focusable = false };
        Border box = null!;
        void Close() { _shOverlay.Children.Remove(box); _shPrompt = null; _shPending = null; SheetGrid?.Focus(); }
        void Done() { var v = tb.Text ?? ""; Close(); ok(v); Show("tabelle"); }
        go.Click += (_, _) => Done(); cancel.Click += (_, _) => Close();
        tb.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Done(); e.Handled = true; } else if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
        box = new Border { Background = Brushes.White, BorderBrush = Brush.Parse("#FFC9A227"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12), BoxShadow = BoxShadows.Parse("0 6 20 0 #55000000"),
            Child = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = label, Foreground = Brushes.Black, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxWidth = 320 }, tb, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { go, cancel } } } } };
        Canvas.SetLeft(box, 70); Canvas.SetTop(box, 36);
        _shPrompt = box; _shOverlay.Children.Add(box);
        _ui.Post(() => { tb.Focus(); tb.SelectAll(); });
    }

    static double ParseNum(string s) => SheetFormat.TryNumber(s.Trim(), out var d) ? d : 0;

    // ---------- Innenleben ----------
    private void ResetSheetState()
    {
        _shAusCsv = false; _shCsvAus = false; _shUndo.Clear(); _shRedo.Clear(); _shActive = _shAnchor = (0, 0); _shTop = _shLeft = 0; SheetStartVisible = false;
        _shCalc = new SheetCalc(SheetDocument);
    }

    private void AfterDocSwap() { SheetIndex = Math.Min(SheetIndex, SheetDocument.Sheets.Count - 1); _shCalc = new SheetCalc(SheetDocument); SheetDirty = true; if (SheetGrid is { } g) { g.Doc = SheetDocument; g.Sheet = ActiveSheet; g.Calc = _shCalc; g.InvalidateVisual(); } SheetCsvHinweis(); RefreshSheetChrome(); }

    /// <summary>T-0830c: Kommt eine andere Änderung, solange eine Zelle offen ist (Zeile einfügen, sortieren), wird erst die Zelle übernommen – danach stünde an ihrer Stelle womöglich eine andere.</summary>
    private void SheetSnapshot() { if (!_shNimmt && _shEditor is not null) CommitEditor(); _shUndo.Add(SheetDocument.Clone()); if (_shUndo.Count > 100) _shUndo.RemoveAt(0); _shRedo.Clear(); }

    private void SheetChanged() { SheetDirty = true; _shCalc.Invalidate(); SheetGrid?.InvalidateVisual(); foreach (var c in _shCharts) c.InvalidateVisual(); RefreshSheetChrome(); }

    /// <summary>Eingabe deuten (deutsche Zahl, Euro, Prozent, Datum) und das passende Format vorschlagen.</summary>
    private void WriteCell(int r, int c, string raw)
    {
        var s = ActiveSheet;
        if (raw.Length == 0) { if (s.Get(r, c) is { } old) { old.Raw = ""; if (old.IsEmpty) s.Clear(r, c); } return; }
        var cell = s.GetOrAdd(r, c); cell.Raw = raw;
        if (cell.Format == NumFmt.Standard && raw.Trim().IndexOfAny([' ', '\u00A0']) > 0 && SheetFormat.Kennziffer(raw)) cell.Format = NumFmt.Text; // T-0829c8: „+49 0170 …“ ist eine Telefonnummer, keine Zahl
        if (!cell.IsFormula && cell.Format == NumFmt.Standard && SheetCalc.Literal(raw).Suggest is { } f) cell.Format = f;
    }

    private (int Top, int Left, int Bottom, int Right) Sel() =>
        (Math.Min(_shActive.Row, _shAnchor.Row), Math.Min(_shActive.Col, _shAnchor.Col), Math.Max(_shActive.Row, _shAnchor.Row), Math.Max(_shActive.Col, _shAnchor.Col));

    /// <summary>Datenbereich für Sortieren/Filtern: die Markierung, sonst die ganze Liste ohne Kopfzeile.</summary>
    private (int Top, int Left, int Bottom, int Right) Region()
    {
        var sel = Sel(); if (sel.Top != sel.Bottom) return sel;
        var s = ActiveSheet; var headerIsText = Enumerable.Range(0, Math.Max(1, s.MaxCol + 1)).Any(c => _shCalc.Value(s, 0, c).Kind == CellValue.K.Text);
        var bottom = s.MaxRow; var top = headerIsText ? 1 : 0;
        // bis zur ersten leeren Zeile (Summenzeilen darunter bleiben stehen)
        for (var r = top; r <= s.MaxRow; r++) if (Enumerable.Range(0, s.MaxCol + 1).All(c => s.Raw(r, c).Length == 0)) { bottom = r - 1; break; }
        return (top, 0, Math.Max(top, bottom), Math.Max(0, s.MaxCol));
    }

    private void ForSelection(Action<Cell> change) { var (t, l, b, r) = Sel(); SheetSnapshot(); for (var i = t; i <= b; i++) for (var j = l; j <= r; j++) change(ActiveSheet.GetOrAdd(i, j)); ActiveSheet.Compact(); SheetChanged(); }

    private string SheetRecentFile => Path.Combine(_core.DataRoot, "tabelle", "zuletzt.txt");
    private List<string> SheetRecent() => File.Exists(SheetRecentFile) ? File.ReadAllLines(SheetRecentFile).Where(File.Exists).Take(8).ToList() : [];
    private void RememberSheetRecent(string path)
    {
        var list = SheetRecent().Where(p => !p.Equals(path, StringComparison.OrdinalIgnoreCase)).Prepend(Path.GetFullPath(path)).Take(8).ToList();
        Directory.CreateDirectory(Path.GetDirectoryName(SheetRecentFile)!); File.WriteAllLines(SheetRecentFile, list);
    }

    private string DefaultSheetName(string ext)
    {
        var dir = Path.Combine(ProjectsRoot, "Tabellen"); Directory.CreateDirectory(dir);
        var baseName = string.Concat(ActiveSheet.Name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c));
        var f = Path.Combine(dir, baseName + ext);
        for (var i = 2; File.Exists(f); i++) f = Path.Combine(dir, $"{baseName} ({i}){ext}");
        return f;
    }

    private async Task<string?> PickSheet(bool save)
    {
        var req = new PickRequest(save ? "tabelle-save" : "tabelle-open", false, false, [.. SheetFiles.Extensions]);
        if (PickOverride is { } fake) return (await fake(req)) is [var f, ..] ? f : null;
        if (save)
        {
            var file = await PickSaveFile(new FilePickerSaveOptions { Title = "Speichern unter", SuggestedFileName = Path.GetFileName(DefaultSheetName(".xlsx")), DefaultExtension = "xlsx",
                FileTypeChoices = [new FilePickerFileType("Excel-Mappe") { Patterns = ["*.xlsx"] }, new FilePickerFileType("CSV (nur dieses Blatt)") { Patterns = ["*.csv"] }] });
            return file?.TryGetLocalPath();
        }
        var got = await PickOpenFiles(new FilePickerOpenOptions { Title = "Tabelle öffnen", FileTypeFilter = [new FilePickerFileType("Tabellen") { Patterns = ["*.xlsx", "*.ods", "*.csv"] }] });
        return got.Select(f => f.TryGetLocalPath()).OfType<string>().FirstOrDefault();
    }

    private async Task SheetSaveClick(bool asNew)
    {
        var path = !asNew && SheetPath is not null ? SheetPath : await PickSheet(true);
        if (path is null) return;
        try { if (SheetSaveAs(path)) Toast($"Gespeichert: {Path.GetFileName(path)}", ("Ordner öffnen", new Action(() => Launch(Path.GetDirectoryName(path)!)))); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException) { _shMsg = "Speichern ging nicht: " + Trendo.Core.FriendlyError.Say(ex); } // ArgumentException: Format, das Trendo Tabelle nicht schreibt (ODS)
        Show("tabelle");
    }

    private async Task SheetOpenClick()
    {
        var path = await PickSheet(false);
        if (path is null) return;
        try { SheetOpen(path); } catch (Exception ex) when (ex is IOException or InvalidDataException or System.Xml.XmlException) { _shMsg = "Öffnen ging nicht: " + Trendo.Core.FriendlyError.Say(ex); }
        Show("tabelle");
    }

    // ---------- Zwischenablage ----------
    private void SheetCopy(bool cut)
    {
        var (t, l, b, r) = Sel(); var s = ActiveSheet;
        _shClip = []; _shClipOrigin = (t, l);
        var lines = new List<string>();
        for (var i = t; i <= b; i++)
        {
            var row = new List<string>();
            for (var j = l; j <= r; j++) { if (s.Get(i, j) is { } c) _shClip.Add((i - t, j - l, c.Clone())); row.Add(_shCalc.Display(s, i, j)); }
            lines.Add(string.Join('\t', row));
        }
        if (Clipboard is { } cb) _ = cb.SetTextAsync(string.Join("\r\n", lines));
        if (cut) { SheetSnapshot(); for (var i = t; i <= b; i++) for (var j = l; j <= r; j++) s.Clear(i, j); SheetChanged(); }
        _shMsg = cut ? "Ausgeschnitten." : "Kopiert.";
    }

    private async Task SheetPaste()
    {
        var (t, l, _, _) = Sel(); var s = ActiveSheet;
        if (_shClip is { } clip)
        {
            SheetSnapshot();
            foreach (var (dr, dc, cell) in clip)
            {
                var copy = cell.Clone();
                copy.Raw = Formula.ShiftRefs(cell.Raw, s.Name, 0, t - _shClipOrigin.Row, 0, l - _shClipOrigin.Col);
                var target = s.GetOrAdd(t + dr, l + dc); target.Raw = copy.Raw; target.Bold = copy.Bold; target.Fill = copy.Fill; target.Border = copy.Border; target.Format = copy.Format;
            }
            SheetChanged(); _shMsg = "Eingefügt."; return;
        }
        if (Clipboard is not { } cb || await cb.TryGetTextAsync() is not { Length: > 0 } text) return;
        SheetSnapshot();
        var rows = text.Replace("\r\n", "\n").TrimEnd('\n').Split('\n');
        for (var i = 0; i < rows.Length; i++) { var cols = rows[i].Split('\t'); for (var j = 0; j < cols.Length; j++) WriteCell(t + i, l + j, cols[j]); }
        SheetChanged(); _shMsg = "Eingefügt.";
    }

    // ---------- Oberfläche ----------
    private Control SheetPageView() => WithRecovery("tabelle", SheetDirty, SheetMitCsvHinweis(SheetPageCore()));

    /// <summary>Ob die offene Datei eine CSV mit Text-Spalten war, der Platz für den Hinweis und ob er ausgeblendet ist.</summary>
    bool _shAusCsv; ContentControl? _shCsv; bool _shCsvAus;
    /// <summary>T-0829c9: Hinweis über der Tabelle, welche CSV-Spalten Text geworden sind. Bleibt stehen, bis jede Spalte „Als Zahl“ ist oder der Hinweis ausgeblendet wird; Rückgängig bringt ihn zurück.</summary>
    Control SheetMitCsvHinweis(Control page)
    {
        _shCsv = null; if (SheetStartVisible || !_shAusCsv) return page;
        _shCsv = new ContentControl { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Top }; SheetCsvHinweis(); return new DockPanel { Children = { _shCsv, page } };
    }

    void SheetCsvHinweis()
    {
        if (_shCsv is not { } ort) return; var spalten = !_shCsvAus ? CsvSpalten.AlsText(ActiveSheet) : []; if (spalten.Count == 0) { ort.Content = null; return; }
        Button B(string name, string label, string tip, Action go)
        {
            var b = new Button { Name = name, Content = label, Padding = new Thickness(10, 3), Margin = new Thickness(0, 2, 6, 2), Focusable = false }; ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, tip);
            b.Click += (_, _) => { go(); Show("tabelle"); }; return b;
        }
        var knoepfe = new WrapPanel { Children = { new TextBlock { Name = "tabelle-csv-text", Text = CsvSpalten.Meldung(spalten), Foreground = Text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 2, 14, 2) } } };
        foreach (var c in spalten) { var n = Addr.Col(c); knoepfe.Children.Add(B("tabelle-csv-zahl-" + n, spalten.Count == 1 ? "Als Zahl" : $"{n} als Zahl", $"Spalte {n} als Zahl übernehmen: Sie zählt in Summen mit, führende Nullen fallen weg. Rückgängig mit Strg+Z.", () => SheetCsvAlsZahl(c))); }
        if (spalten.Count > 1) knoepfe.Children.Add(B("tabelle-csv-zahl-alle", "Alle als Zahl", "Alle genannten Spalten als Zahl übernehmen. Rückgängig mit Strg+Z.", () => SheetCsvAlsZahl([.. spalten])));
        knoepfe.Children.Add(B("tabelle-csv-aus", "Ausblenden", "Hinweis ausblenden, die Spalten bleiben Text", () => _shCsvAus = true));
        ort.Content = new Border { Name = "tabelle-csv-hinweis", Background = Brush.Parse("#1AF5A524"), BorderBrush = Brush.Parse("#66F5A524"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 0, 4), Child = knoepfe };
    }

    /// <summary>CSV-Spalten wieder als Zahl rechnen lassen – ein Rückgängig-Schritt.</summary>
    public void SheetCsvAlsZahl(params int[] spalten)
    {
        SheetSnapshot(); foreach (var c in spalten) CsvSpalten.AlsZahl(ActiveSheet, c); SheetChanged(); SheetCsvHinweis();
        _shMsg = (spalten.Length == 1 ? $"Spalte {Addr.Col(spalten[0])} zählt" : $"{spalten.Length} Spalten zählen") + " jetzt als Zahl mit.";
    }
    private Control SheetPageCore() => new Border { Name = "tabelle-page-root", Background = PageSurface, CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = SheetStartVisible ? SheetStartPage() : SheetShell() };

    /// <summary>G1: Startseite mit „Neu“, Vorlagen, Zuletzt geöffnet und Öffnen.</summary>
    /// <summary>V-17 (T-0700): einfarbige Symbole auf den Vorlagen-Kacheln (Tabelle, Präsentation) – in Gold, wie die übrigen Startseiten; unbekannte Vorlagen behalten ihr Zeichen.</summary>
    Control TileIcon(string id, string fallback)
    {
        var path = id switch
        {
            "leer" => Mdi.ViewGrid, "haushalt" => Mdi.Home, "rechnung" => Mdi.FileDocument, "stunden" => Mdi.CalendarMonth, "einkauf" => Mdi.Cart,
            "vortrag" => Mdi.Forum, "projekt" => Mdi.ChartLine, "fotoalbum" or "album" => Mdi.Image, _ => null,
        };
        if (path is null) return new TextBlock { Text = fallback, FontSize = 30, Foreground = Accent };
        var ic = Ico(path, 32, Accent); ic.HorizontalAlignment = HorizontalAlignment.Left; ic.Name = "tile-icon-" + id; return ic;
    }

    private Control SheetStartPage()
    {
        var sp = new StackPanel { Spacing = 14 };
        sp.Children.Add(PageHead("Trendo Tabelle"));
        sp.Children.Add(new TextBlock { Text = "Neu", Foreground = Text, FontSize = 16, FontWeight = FontWeight.SemiBold });
        var tiles = new WrapPanel();
        foreach (var t in SheetTemplates.Builtin)
        {
            var id = t.Id;
            var b = new Button { Name = "tabelle-tpl-" + id, Width = 180, Height = 132, Margin = new Thickness(0, 0, 12, 12), Padding = new Thickness(12), CornerRadius = new CornerRadius(12), Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1),
                Content = new StackPanel { Spacing = 6, Children = {
                    TileIcon(id, t.Icon), // V-17 (T-0700): einfarbiges Symbol statt bunter Bildzeichen
                    new TextBlock { Text = t.Name, Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold },
                    new TextBlock { Text = t.Hint, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap } } } };
            b.Click += (_, _) => { SheetNew(id); Show("tabelle"); };
            tiles.Children.Add(b);
        }
        sp.Children.Add(tiles);
        var open = new Button { Name = "tabelle-open", Content = "Datei öffnen … (Excel, LibreOffice, CSV)", Padding = new Thickness(14, 8) };
        open.Click += (_, _) => _ = SheetOpenClick();
        sp.Children.Add(open);
        var recent = SheetRecent();
        sp.Children.Add(new TextBlock { Text = "Zuletzt geöffnet", Foreground = Text, FontSize = 16, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) });
        if (recent.Count == 0) sp.Children.Add(new TextBlock { Text = "Noch nichts – deine Tabellen erscheinen hier, sobald du sie speicherst oder öffnest.", Foreground = Muted, FontSize = 13 });
        var i = 0;
        foreach (var f in recent)
        {
            var path = f;
            var b = new Button { Name = $"tabelle-recent-{i++}", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 6),
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
                    new TextBlock { Text = "▦", FontSize = 18, Foreground = Brush.Parse("#34D399") },
                    new StackPanel { Children = { new TextBlock { Text = Path.GetFileName(path), Foreground = Text, FontSize = 13 }, new TextBlock { Text = $"{Path.GetDirectoryName(path)} · {File.GetLastWriteTime(path):dd.MM.yyyy HH:mm}", Foreground = Muted, FontSize = 12 } } } } } };
            b.Click += (_, _) => { try { SheetOpen(path); } catch (Exception ex) when (ex is IOException or InvalidDataException or System.Xml.XmlException) { _shMsg = "Öffnen ging nicht: " + Trendo.Core.FriendlyError.Say(ex); } Show("tabelle"); };
            sp.Children.Add(b);
        }
        return new ScrollViewer { Content = sp };
    }

    private Control SheetShell()
    {
        var g = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*,Auto,Auto"), ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        var head = PageHead("Trendo Tabelle"); Grid.SetColumnSpan(head, 2); g.Children.Add(head);
        var ribbon = SheetRibbon(); ribbon.Name = "tabelle-ribbon"; Grid.SetRow(ribbon, 1); Grid.SetColumnSpan(ribbon, 2); g.Children.Add(ribbon);
        var fbar = SheetFormulaBar(); Grid.SetRow(fbar, 2); Grid.SetColumnSpan(fbar, 2); g.Children.Add(fbar);
        var area = SheetArea(); Grid.SetRow(area, 3); g.Children.Add(area);
        var side = SheetSidePanel(); Grid.SetRow(side, 3); Grid.SetColumn(side, 1); g.Children.Add(side);
        var tabs = SheetTabs(); Grid.SetRow(tabs, 4); Grid.SetColumnSpan(tabs, 2); g.Children.Add(tabs);
        _shStats = new TextBlock { Name = "tabelle-status", Foreground = Muted, FontSize = 12, Margin = new Thickness(4, 6, 0, 0), TextWrapping = TextWrapping.Wrap };
        Grid.SetRow(_shStats, 5); Grid.SetColumnSpan(_shStats, 2); g.Children.Add(_shStats);
        RefreshSheetChrome();
        return g;
    }

    /// <summary>Knopf im Menüband (nimmt dem Raster den Fokus nicht weg).</summary>
    private Button SB(string name, string icon, string label, Action go, string tip, bool on = false, string page = "tabelle")
    {
        var b = new Button { Name = name, Focusable = false, Margin = new Thickness(0, 0, 4, 0), Padding = new Thickness(8, 4), MinWidth = 54, HorizontalContentAlignment = HorizontalAlignment.Center };
        // T-0816c (D3): einfarbiges Linien-Symbol in der Schriftfarbe statt farbigem Emoji (unbekannte Zeichen bleiben Text)
        b.Content = new StackPanel { Spacing = 1, Children = { GlyphIcons.Symbol(icon, 17, owner: b), new TextBlock { Text = label, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center } } };
        if (on) b.Background = Accent;
        ToolTip.SetTip(b, tip); Avalonia.Automation.AutomationProperties.SetName(b, label);
        b.Click += (_, _) => { go(); Show(page); };
        return b;
    }

    /// <summary>T-0700/V-17: Ausrichtungs-Knopf mit Ausrichtungs-Symbol statt Dreieck (das nach „Abspielen“ aussieht).</summary>
    private Button SBAlign(string name, string kind, string label, Action go, string tip, bool on)
    {
        var b = SB(name, "", label, go, tip, on);
        if (b.Content is StackPanel sp && sp.Children.Count > 0) sp.Children[0] = new Border { Height = 22, HorizontalAlignment = HorizontalAlignment.Center, Child = GlyphIcons.AlignIcon(kind, b, 16) };
        return b;
    }

    private static Control RibbonGroup(string title, params Control[] items)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var i in items) row.Children.Add(i);
        return new Border { Classes = { RibbonGroupClass }, Tag = title, BorderBrush = Brush.Parse("#33FFFFFF"), BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(6, 0, 8, 0), Margin = new Thickness(0, 0, 6, 4),
            Child = new StackPanel { Spacing = 2, Children = { row, new TextBlock { Text = title, FontSize = 12, Opacity = 0.7, HorizontalAlignment = HorizontalAlignment.Center } } } };
    }

    /// <summary>G2: Menüband mit Reitern Start · Einfügen · Daten · Ansicht und Gruppen.</summary>
    private Control SheetRibbon()
    {
        var tabRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(0, 4, 0, 4) };
        // V-14 (T-0709): Speichern · Rückgängig · Wiederholen · Als PDF links oben wie in Trendo Text; „Speichern“ ist die eine goldene Fläche, „Datei“ bleibt das Menü für alles Weitere
        tabRow.Children.Add(DocActions(
            DocBtn("tabelle-save", "Speichern", () => _ = SheetSaveClick(false), "Speichern (Strg+S)", "tabelle", gold: true),
            DocBtn("tabelle-undo", "↶", SheetUndo, "Rückgängig (Strg+Z)", "tabelle"),
            DocBtn("tabelle-redo", "↷", SheetRedo, "Wiederholen (Strg+Y)", "tabelle"),
            DocBtn("tabelle-export", "Als PDF", SheetPdfClick, "Als PDF speichern – auf Seitenbreite angepasst, mit Diagrammen (weitere Formate unter „Datei“)", "tabelle")));
        var file = new Button { Name = "tabelle-file", Content = "Datei", Focusable = false, Padding = new Thickness(10, 4) };
        var fm = new ContextMenu();
        MenuItem Mi(string name, string header, Action a) { var m = new MenuItem { Name = name, Header = header }; m.Click += (_, _) => a(); return m; }
        fm.Items.Add(Mi("tabelle-m-start", "Startseite (Neu, Vorlagen, Zuletzt)", () => { SheetShowStart(); Show("tabelle"); }));
        fm.Items.Add(Mi("tabelle-m-open", "Öffnen …", () => _ = SheetOpenClick()));
        fm.Items.Add(Mi("tabelle-m-save", "Speichern  (Strg+S)", () => _ = SheetSaveClick(false)));
        fm.Items.Add(Mi("tabelle-m-saveas", "Speichern unter … (XLSX, CSV)", () => _ = SheetSaveClick(true)));
        fm.Items.Add(Mi("tabelle-m-pdf", "Als PDF speichern", () => { SheetPdfClick(); Show("tabelle"); }));
        fm.Items.Add(Mi("tabelle-m-print", "Drucken …", () => { SheetPrint(); Show("tabelle"); }));
        file.ContextMenu = fm; file.Click += (_, _) => fm.Open(file);
        tabRow.Children.Add(file);
        foreach (var (id, label) in SheetRibbonTabIds)
        {
            var key = id;
            var b = new Button { Name = "tabelle-rib-" + id, Content = label, Focusable = false, Padding = new Thickness(12, 4), Background = _shRibbon == id ? Brush.Parse("#33C9A227") : Brushes.Transparent, FontWeight = _shRibbon == id ? FontWeight.SemiBold : FontWeight.Normal };
            b.Click += (_, _) => { _shRibbon = key; Show("tabelle"); };
            tabRow.Children.Add(b);
        }
        var cur = ActiveSheet.Get(_shActive.Row, _shActive.Col);
        var groups = new WrapPanel();
        switch (_shRibbon)
        {
            case "einfuegen":
                groups.Children.Add(RibbonGroup("Zeilen & Spalten",
                    SB("tabelle-row-ins", "⤓", "Zeile", () => { SheetSnapshot(); ActiveSheet.InsertRows(Sel().Top, Sel().Bottom - Sel().Top + 1); SheetChanged(); }, "Zeile(n) oberhalb einfügen"),
                    SB("tabelle-col-ins", "⇥", "Spalte", () => { SheetSnapshot(); ActiveSheet.InsertCols(Sel().Left, Sel().Right - Sel().Left + 1); SheetChanged(); }, "Spalte(n) links einfügen"),
                    SB("tabelle-row-del", "✕", "Zeile weg", () => { SheetSnapshot(); ActiveSheet.DeleteRows(Sel().Top, Sel().Bottom - Sel().Top + 1); SheetChanged(); }, "Markierte Zeile(n) löschen"),
                    SB("tabelle-col-del", "✕", "Spalte weg", () => { SheetSnapshot(); ActiveSheet.DeleteCols(Sel().Left, Sel().Right - Sel().Left + 1); SheetChanged(); }, "Markierte Spalte(n) löschen")));
                groups.Children.Add(RibbonGroup("Diagramm",
                    SB("tabelle-chart-balken", "▮▮", "Säulen", () => SheetInsertChart(ChartKind.Balken), "Säulendiagramm aus der Markierung"),
                    SB("tabelle-chart-linie", "📈", "Linie", () => SheetInsertChart(ChartKind.Linie), "Liniendiagramm (Verlauf)"),
                    SB("tabelle-chart-kreis", "◔", "Kreis", () => SheetInsertChart(ChartKind.Kreis), "Kreisdiagramm (Anteile)")));
                groups.Children.Add(RibbonGroup("Formeln",
                    SB("tabelle-sum2", "Σ", "Summe", SheetAutoSum, "Summe der Zahlen darüber"),
                    SB("tabelle-today", "📅", "Heute", () => SheetSetCell(Addr.Name(_shActive.Row, _shActive.Col), DateTime.Today.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)), "Heutiges Datum eintragen")));
                break;
            case "daten":
                groups.Children.Add(RibbonGroup("Sortieren & Filtern",
                    SB("tabelle-sort-az", "↑", "A–Z", () => SheetSort(true), "Liste nach der aktiven Spalte aufsteigend sortieren"),
                    SB("tabelle-sort-za", "↓", "Z–A", () => SheetSort(false), "Absteigend sortieren"),
                    SB("tabelle-filter", "⏷", "Filter", SheetFilterLikeActive, "Nur Zeilen mit dem Wert der aktiven Zelle zeigen"),
                    SB("tabelle-filter-off", "⊘", "Alle zeigen", () => { ActiveSheet.ClearFilter(); _shMsg = "Filter aufgehoben."; }, "Filter aufheben", ActiveSheet.HiddenRows.Count > 0),
                    SB("tabelle-autofilter", "▾", "Autofilter", SheetToggleAutoFilter, "Je Spalte eine Werteliste zum An- und Abhaken (rechte Leiste) – erneut = aus", ActiveSheet.AutoFilter is not null)));
                groups.Children.Add(RibbonGroup("Auswerten",
                    SB("tabelle-pivot", "⊞", "Pivot", () => _shSide = _shSide == "pivot" ? "" : "pivot", "Pivot-Tabelle: Liste nach Feldern zusammenfassen (Summe, Anzahl, Mittelwert) – auf einem neuen Blatt", _shSide == "pivot")));
                groups.Children.Add(RibbonGroup("Datentools",
                    SB("tabelle-validation", "☰", "Auswahlliste", () => SheetPrompt("tabelle-prompt", $"Auswahlliste für {SelRange()} – Einträge mit ; trennen (leer = entfernen):", string.Join("; ", SheetExtras.ValidationFor(ActiveSheet, _shActive.Row, _shActive.Col)?.Items ?? []), SheetSetValidation), "Nur bestimmte Einträge erlauben, mit Auswahl-Pfeil in der Zelle"),
                    SB("tabelle-dupes", "⧉", "Duplikate", () => SheetRemoveDuplicates(), "Doppelte Zeilen entfernen"),
                    SB("tabelle-split", "⫼", "Text teilen", () => SheetPrompt("tabelle-prompt", "Text in Spalten – Trennzeichen (z. B. ; , oder Leerzeichen):", ";", s => SheetTextToColumns(s.Length == 0 ? ' ' : s[0])), "Zelleninhalt am Trennzeichen auf mehrere Spalten verteilen"),
                    SB("tabelle-flash", "⚡", "Blitzvorschau", () => SheetFlashFill(), "Beispiel in die erste Zeile tippen – Trendo füllt den Rest (Strg+E)")));
                groups.Children.Add(RibbonGroup("Ausfüllen",
                    SB("tabelle-fill-down", "⬇", "Nach unten", () => SheetFill(true), "Reihe nach unten fortsetzen (1, 2, 3 … · Mo, Di … · Januar, Februar …)"),
                    SB("tabelle-fill-right", "➡", "Nach rechts", () => SheetFill(false), "Reihe nach rechts fortsetzen")));
                break;
            case "pruefen":
                var note = ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Note;
                groups.Children.Add(RibbonGroup("Notizen",
                    SB("tabelle-note", "🗒", note is null ? "Notiz" : "Notiz ändern", () => SheetPrompt("tabelle-prompt", $"Notiz zu {Addr.Name(_shActive.Row, _shActive.Col)} (leer = entfernen):", note ?? "", SheetSetNote), "Notiz an die Zelle heften – rote Ecke zeigt sie an")));
                groups.Children.Add(RibbonGroup("Schützen",
                    SB("tabelle-protect", "🔒", ActiveSheet.Protected ? "Schutz aus" : "Blatt schützen", SheetToggleProtect, "Blatt schützen: nur freigegebene Zellen bleiben änderbar", ActiveSheet.Protected),
                    SB("tabelle-unlock", "🔓", "Zelle freigeben", SheetToggleUnlocked, "Markierte Zellen bleiben trotz Blattschutz änderbar (z. B. Eingabefelder)", ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Unlocked == true)));
                break;
            case "ansicht":
                groups.Children.Add(RibbonGroup("Ansicht",
                    SB("tabelle-focus", "⛶", "Vollbild", ToggleFocusMode, "Vollbild/Fokusmodus (F11)"),
                    SB("tabelle-freeze", "❄", "Fixieren", SheetToggleFreeze, "Zeilen oberhalb und Spalten links der aktiven Zelle beim Blättern stehen lassen (erneut = aufheben)", ActiveSheet.FreezeRows > 0 || ActiveSheet.FreezeCols > 0),
                    SB("tabelle-gotoA1", "⌂", "Zu A1", () => { _shActive = _shAnchor = (0, 0); _shTop = _shLeft = 0; }, "Zum Anfang (Strg+Pos1)")));
                groups.Children.Add(RibbonGroup("Drucken",
                    SB("tabelle-landscape", "▭", "Querformat", () => _shLandscape = !_shLandscape, "Seite quer statt hoch (für breite Tabellen)", _shLandscape),
                    SB("tabelle-pdf", "📄", "Als PDF", SheetPdfClick, "Als PDF speichern – auf Seitenbreite angepasst, mit Diagrammen"),
                    SB("tabelle-print", "🖨", "Drucken", SheetPrint, "Drucken (Strg+P)")));
                break;
            default:
                groups.Children.Add(RibbonGroup("Zwischenablage",
                    SB("tabelle-paste", "📋", "Einfügen", () => _ = SheetPaste(), "Einfügen (Strg+V)"),
                    SB("tabelle-copy", "⧉", "Kopieren", () => SheetCopy(false), "Kopieren (Strg+C)"),
                    SB("tabelle-cut", "✂", "Ausschneiden", () => SheetCopy(true), "Ausschneiden (Strg+X)")));
                groups.Children.Add(RibbonGroup("Schrift",
                    SB("tabelle-bold", "𝐅", "Fett", () => { var on = !(cur?.Bold ?? false); ForSelection(c => c.Bold = on); }, "Fett (Strg+B)", cur?.Bold == true),
                    SB("tabelle-italic", "𝐾", "Kursiv", SheetToggleItalic, "Kursiv (Strg+I)", cur?.Italic == true),
                    SB("tabelle-underline", "U̲", "Unterstr.", SheetToggleUnderline, "Unterstrichen (Strg+U)", cur?.Underline is not null),
                    FontColorPicker(),
                    SB("tabelle-border", "▢", "Rahmen", () => { var on = !(cur?.Border ?? false) && cur?.Borders is null; ForSelection(c => { c.Border = on; c.Borders = null; }); }, "Dünner Rahmen um die Zellen (erneut = ohne Rahmen)", cur?.Border == true || cur?.Borders is not null),
                    FillPicker()));
                // T-0701: Ausrichtung, Umbruch und verbundene Zellen
                var merged = ActiveSheet.MergeAt(_shActive.Row, _shActive.Col) is not null;
                groups.Children.Add(RibbonGroup("Ausrichtung",
                    SBAlign("tabelle-align-left", "links", "Links", () => SheetSetAlign("left"), "Linksbündig", cur?.HAlign == "left"),
                    SBAlign("tabelle-align-center", "mitte", "Mitte", () => SheetSetAlign("center"), "Zentriert", cur?.HAlign == "center"),
                    SBAlign("tabelle-align-right", "rechts", "Rechts", () => SheetSetAlign("right"), "Rechtsbündig", cur?.HAlign == "right"),
                    SB("tabelle-wrap", "↵", "Umbruch", SheetToggleWrap, "Text in der Zelle umbrechen (mehrere Zeilen)", cur?.Wrap == true),
                    SB("tabelle-merge", "⊞", merged ? "Verbund lösen" : "Verbinden", SheetToggleMerge, "Markierte Zellen zu einer verbinden – erneut = Verbund aufheben", merged)));
                var fmt = new ComboBox { Name = "tabelle-format", Width = 130, Focusable = false, ItemsSource = Enum.GetNames<NumFmt>(), SelectedItem = (cur?.Format ?? NumFmt.Standard).ToString() };
                fmt.SelectionChanged += (_, _) => { if (fmt.SelectedItem is string s && Enum.TryParse<NumFmt>(s, out var f) && f != (ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Format ?? NumFmt.Standard)) { ForSelection(c => { c.Format = f; c.NumCode = null; }); Show("tabelle"); } };
                ToolTip.SetTip(fmt, "Zahlenformat: Euro, Prozent, Datum …");
                groups.Children.Add(RibbonGroup("Zahl", new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { fmt } },
                    SB("tabelle-euro", "€", "Euro", () => ForSelection(c => { c.Format = NumFmt.Euro; c.NumCode = null; }), "Als Euro-Betrag"),
                    SB("tabelle-pct", "%", "Prozent", () => ForSelection(c => { c.Format = NumFmt.Prozent; c.NumCode = null; }), "Als Prozent"),
                    SB("tabelle-numcode", "#", "Eigenes", () => SheetPrompt("tabelle-prompt", "Eigenes Zahlenformat wie in Excel, z. B. 0,000 \"kg\" oder TT.MM.JJJJ (leer = Trendos Format):", SwapSep(cur?.NumCode ?? ""), SheetSetNumCodeDe), "Eigenes Zahlenformat (Formatcode) – bleibt beim Speichern als XLSX erhalten", cur?.NumCode is not null)));
                groups.Children.Add(RibbonGroup("Formatvorlagen", CondPicker(),
                    SB("tabelle-astable", "▤", "Als Tabelle", () => SheetFormatAsTable(true), "Kopfzeile, Streifen, Rahmen und Summenzeile")));
                groups.Children.Add(RibbonGroup("Bearbeiten",
                    SB("tabelle-sum", "Σ", "Summe", SheetAutoSum, "Summe der Zahlen darüber (wie AutoSumme)"),
                    SB("tabelle-sort", "↑", "Sortieren", () => SheetSort(true), "Liste nach der aktiven Spalte sortieren")));
                break;
        }
        return new StackPanel { Children = { tabRow, groups } };
    }

    /// <summary>E5: Menü „Bedingte Formatierung“.</summary>
    private Control CondPicker()
    {
        var b = SB("tabelle-cond", "◧", "Bedingt", () => { }, "Bedingte Formatierung: Zellen nach Wert färben, Farbskala, Datenbalken");
        var menu = new ContextMenu();
        void Add(string name, string header, Action a) { var mi = new MenuItem { Name = name, Header = header }; mi.Click += (_, _) => a(); menu.Items.Add(mi); }
        Add("tabelle-cond-gt", "Größer als …", () => SheetPrompt("tabelle-prompt", "Zellen grün färben, wenn der Wert größer ist als:", "100", v => SheetAddCond(CondKind.Regel, CondOp.Groesser, ParseNum(v))));
        Add("tabelle-cond-lt", "Kleiner als …", () => SheetPrompt("tabelle-prompt", "Zellen rot färben, wenn der Wert kleiner ist als:", "0", v => SheetAddCond(CondKind.Regel, CondOp.Kleiner, ParseNum(v))));
        Add("tabelle-cond-between", "Zwischen …", () => SheetPrompt("tabelle-prompt", "Zellen blau färben zwischen (z. B. 10; 50):", "10; 50", v => { var p = v.Split(';'); SheetAddCond(CondKind.Regel, CondOp.Zwischen, ParseNum(p[0]), p.Length > 1 ? ParseNum(p[1]) : 0); }));
        Add("tabelle-cond-text", "Text enthält …", () => SheetPrompt("tabelle-prompt", "Zellen gelb färben, wenn der Text enthält:", "", v => SheetAddCond(CondKind.Regel, CondOp.Enthaelt, text: v)));
        Add("tabelle-cond-scale", "Farbskala Rot – Gelb – Grün", () => { SheetAddCond(CondKind.Farbskala); Show("tabelle"); });
        Add("tabelle-cond-bar", "Datenbalken", () => { SheetAddCond(CondKind.Datenbalken); Show("tabelle"); });
        Add("tabelle-cond-clear", "Regeln der Markierung löschen", () => { SheetClearCond(); Show("tabelle"); });
        b.ContextMenu = menu; b.Click += (_, _) => menu.Open(b);
        return b;
    }

    /// <summary>T-0701: Schriftfarbe der markierten Zellen.</summary>
    private Control FontColorPicker()
    {
        var b = SB("tabelle-fontcolor", "A", "Schriftfarbe", () => { }, "Farbe der Schrift");
        var menu = new ContextMenu();
        foreach (var (name, hex) in new[] { ("Automatisch", (string?)null), ("Rot", "#C00000"), ("Dunkelgrün", "#00703C"), ("Dunkelblau", "#1F3864"), ("Orange", "#C55A11"), ("Grau", "#595959") })
        {
            var h = hex; var mi = new MenuItem { Name = "tabelle-fontcolor-" + name.ToLowerInvariant(), Header = name };
            mi.Click += (_, _) => { ForSelection(c => c.FontColor = h); Show("tabelle"); };
            menu.Items.Add(mi);
        }
        b.ContextMenu = menu; b.Click += (_, _) => menu.Open(b);
        return b;
    }

    // ---------- T-0701: Zellaussehen und verbundene Zellen ----------
    public void SheetToggleItalic() { var on = !(ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Italic ?? false); ForSelection(c => c.Italic = on); }
    public void SheetToggleUnderline() { var on = ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Underline is null; ForSelection(c => c.Underline = on ? "single" : null); }
    public void SheetToggleWrap() { var on = !(ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Wrap ?? false); ForSelection(c => c.Wrap = on); }
    /// <summary>Waagerechte Ausrichtung; dieselbe noch einmal = wieder Standard (Zahlen rechts, Text links).</summary>
    public void SheetSetAlign(string? align) { var same = ActiveSheet.Get(_shActive.Row, _shActive.Col)?.HAlign == align; ForSelection(c => c.HAlign = same ? null : align); }

    /// <summary>Markierung verbinden – liegt die aktive Zelle schon in einem Verbund, wird er aufgehoben.</summary>
    public void SheetToggleMerge()
    {
        var (t, l, b, r) = Sel(); var s = ActiveSheet;
        if (s.MergeAt(_shActive.Row, _shActive.Col) is not null || s.Merges.Any(m => m.Overlaps(new MergeRange(t, l, b, r))) && t == b && l == r)
        {
            SheetSnapshot(); var n = s.Unmerge(t, l, b, r); SheetChanged(); _shMsg = n > 0 ? "Verbund aufgehoben." : "Hier ist nichts verbunden.";
            return;
        }
        if (t == b && l == r) { _shMsg = "Erst mehrere Zellen markieren, dann verbinden."; return; }
        var lost = Enumerable.Range(t, b - t + 1).SelectMany(i => Enumerable.Range(l, r - l + 1).Select(j => (i, j))).Count(p => p != (t, l) && s.Raw(p.i, p.j).Length > 0);
        SheetSnapshot(); s.Merge(t, l, b, r); _shActive = _shAnchor = (t, l); SheetChanged();
        _shMsg = lost > 0 ? $"Verbunden – {lost} weitere Inhalte wurden geleert (wie in Excel). Strg+Z holt sie zurück." : $"Zellen {Addr.Name(t, l)}:{Addr.Name(b, r)} verbunden.";
    }

    /// <summary>Eigenes Zahlenformat so setzen, wie Excel es ablegt („0.000\" kg\"“); leer = wieder Trendos Format.</summary>
    public void SheetSetNumCode(string code) { code = code.Trim(); ForSelection(c => c.NumCode = code.Length == 0 ? null : code); _shMsg = code.Length == 0 ? "Eigenes Zahlenformat entfernt." : $"Zahlenformat „{SwapSep(code)}“."; }
    /// <summary>Wie <see cref="SheetSetNumCode"/>, aber in deutscher Schreibweise eingegeben (Komma = Dezimalzeichen, Punkt = Tausender).</summary>
    void SheetSetNumCodeDe(string code) => SheetSetNumCode(SwapSep(code));

    /// <summary>Komma und Punkt außerhalb von Anführungszeichen tauschen (deutsche ↔ gespeicherte Schreibweise eines Formatcodes).</summary>
    static string SwapSep(string code)
    {
        if (SheetNumberFormat.IsDate(code)) return code; // Datum/Uhrzeit: „.“ und „:“ sind Trennzeichen und bleiben
        var sb = new System.Text.StringBuilder(); var quote = false;
        for (var i = 0; i < code.Length; i++)
        {
            var ch = code[i];
            if (ch == '"') quote = !quote;
            if (!quote && ch == '\\' && i + 1 < code.Length) { sb.Append(ch).Append(code[++i]); continue; }
            sb.Append(quote ? ch : ch == ',' ? '.' : ch == '.' ? ',' : ch);
        }
        return sb.ToString();
    }

    private Control FillPicker()
    {
        var b = SB("tabelle-fill", "🎨", "Füllfarbe", () => { }, "Hintergrundfarbe der Zellen");
        var menu = new ContextMenu();
        foreach (var (name, hex) in new[] { ("Keine", (string?)null), ("Gelb", "#FFFFF3B0"), ("Grün", "#FFD1FAE5"), ("Blau", "#FFDCE8FB"), ("Rot", "#FFFDE2E2"), ("Grau", "#FFE5E7EB") })
        {
            var h = hex; var mi = new MenuItem { Name = "tabelle-fill-" + name.ToLowerInvariant(), Header = name };
            mi.Click += (_, _) => { ForSelection(c => c.Fill = h); Show("tabelle"); };
            menu.Items.Add(mi);
        }
        b.ContextMenu = menu; b.Click += (_, _) => menu.Open(b);
        return b;
    }

    private Control SheetFormulaBar()
    {
        _shName = new TextBlock { Name = "tabelle-namebox", Width = 84, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Foreground = Text, Margin = new Thickness(6, 0) };
        _shFormula = new TextBox { Name = "tabelle-formula", FontSize = 13, PlaceholderText = "Inhalt oder Formel, z. B. =SUMME(B2:B8)", MinHeight = 30 };
        _shFormula.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { if (CanWrite(_shActive.Row, _shActive.Col, _shFormula.Text ?? "")) { SheetSnapshot(); WriteCell(_shActive.Row, _shActive.Col, _shFormula.Text ?? ""); SheetChanged(); } SheetGrid?.Focus(); e.Handled = true; }
            else if (e.Key == Key.Escape) { RefreshSheetChrome(); SheetGrid?.Focus(); e.Handled = true; }
        };
        var fx = new TextBlock { Text = "fx", FontStyle = FontStyle.Italic, FontSize = 14, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 8, 0) };
        var d = new DockPanel { Margin = new Thickness(0, 2, 0, 6) };
        DockPanel.SetDock(fx, Avalonia.Controls.Dock.Left);
        d.Children.Add(new Border { Child = _shName, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 0, 6, 0), [DockPanel.DockProperty] = Avalonia.Controls.Dock.Left });
        d.Children.Add(fx); d.Children.Add(_shFormula);
        return d;
    }

    private Control SheetArea()
    {
        var grid = new SheetGridView { Name = "tabelle-grid", Doc = SheetDocument, Sheet = ActiveSheet, Calc = _shCalc, Dark = false };
        grid.Restore(_shActive, _shAnchor, _shTop, _shLeft);
        SheetGrid = grid;
        _shOverlay = new Canvas { IsHitTestVisible = true };
        grid.SelectionChanged += () => { _shActive = grid.Active; _shAnchor = grid.Anchor; _shTop = grid.TopRow; _shLeft = grid.LeftCol; CloseEditor(true); RefreshSheetChrome(); };
        grid.EditRequested += OpenEditor;
        grid.Changed += () => SheetDirty = true;
        // T-0701: Rechtsklick auf Zellen – die häufigsten Befehle für die Markierung
        var cm = new ContextMenu { Name = "tabelle-kontext" };
        MenuItem Cmi(string name, string header, Action a) { var m = new MenuItem { Name = name, Header = header }; m.Click += (_, _) => { a(); Show("tabelle"); }; return m; }
        cm.Items.Add(Cmi("tabelle-k-cut", "Ausschneiden  (Strg+X)", () => SheetCopy(true)));
        cm.Items.Add(Cmi("tabelle-k-copy", "Kopieren  (Strg+C)", () => SheetCopy(false)));
        cm.Items.Add(Cmi("tabelle-k-paste", "Einfügen  (Strg+V)", () => _ = SheetPaste()));
        cm.Items.Add(new Separator());
        cm.Items.Add(Cmi("tabelle-k-merge", "Zellen verbinden / Verbund aufheben", SheetToggleMerge));
        cm.Items.Add(Cmi("tabelle-k-wrap", "Zeilenumbruch an/aus", SheetToggleWrap));
        cm.Items.Add(Cmi("tabelle-k-numcode", "Eigenes Zahlenformat …", () => SheetPrompt("tabelle-prompt", "Eigenes Zahlenformat wie in Excel, z. B. 0,000 \"kg\" oder TT.MM.JJJJ (leer = Trendos Format):", SwapSep(ActiveSheet.Get(_shActive.Row, _shActive.Col)?.NumCode ?? ""), SheetSetNumCodeDe)));
        cm.Items.Add(new Separator());
        cm.Items.Add(Cmi("tabelle-k-row-ins", "Zeile oberhalb einfügen", () => { SheetSnapshot(); ActiveSheet.InsertRows(Sel().Top, Sel().Bottom - Sel().Top + 1); SheetChanged(); }));
        cm.Items.Add(Cmi("tabelle-k-row-del", "Zeile löschen", () => { SheetSnapshot(); ActiveSheet.DeleteRows(Sel().Top, Sel().Bottom - Sel().Top + 1); SheetChanged(); }));
        cm.Items.Add(Cmi("tabelle-k-col-ins", "Spalte links einfügen", () => { SheetSnapshot(); ActiveSheet.InsertCols(Sel().Left, Sel().Right - Sel().Left + 1); SheetChanged(); }));
        cm.Items.Add(Cmi("tabelle-k-col-del", "Spalte löschen", () => { SheetSnapshot(); ActiveSheet.DeleteCols(Sel().Left, Sel().Right - Sel().Left + 1); SheetChanged(); }));
        cm.Items.Add(new Separator());
        cm.Items.Add(Cmi("tabelle-k-note", "Notiz …", () => SheetPrompt("tabelle-prompt", $"Notiz zu {Addr.Name(_shActive.Row, _shActive.Col)} (leer = entfernen):", ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Note ?? "", SheetSetNote)));
        cm.Items.Add(Cmi("tabelle-k-clear", "Inhalt löschen  (Entf)", () => { if (CanWrite(_shActive.Row, _shActive.Col, "")) ForSelection(c => c.Raw = ""); }));
        grid.ContextMenu = cm;
        grid.Command += e =>
        {
            var ctrl = Tasten.Strg(e.KeyModifiers); e.Handled = true;
            switch (e.Key)
            {
                case Key.Delete or Key.Back: if (CanWrite(_shActive.Row, _shActive.Col, "")) ForSelection(c => c.Raw = ""); break;
                case Key.E when ctrl: SheetFlashFill(); Show("tabelle"); break;
                case Key.C when ctrl: SheetCopy(false); break;
                case Key.X when ctrl: SheetCopy(true); break;
                case Key.V when ctrl: _ = SheetPaste(); break;
                case Key.Z when ctrl: SheetUndo(); break;
                case Key.Y when ctrl: SheetRedo(); break;
                case Key.B when ctrl: var on = !(ActiveSheet.Get(_shActive.Row, _shActive.Col)?.Bold ?? false); ForSelection(c => c.Bold = on); break;
                case Key.I when ctrl: SheetToggleItalic(); Show("tabelle"); break;
                case Key.U when ctrl: SheetToggleUnderline(); Show("tabelle"); break;
                case Key.S when ctrl: _ = SheetSaveClick(false); break;
                case Key.A when ctrl: grid.SelectRange(0, 0, Math.Max(0, ActiveSheet.MaxRow), Math.Max(0, ActiveSheet.MaxCol)); break;
                case Key.D when ctrl: SheetFill(true); break;
                case Key.P when ctrl: SheetPrint(); break;
                default: e.Handled = false; break;
            }
        };
        _ui.Post(() => grid.Focus());
        var charts = new StackPanel { Name = "tabelle-charts", Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 30, 14, 0) };
        _shCharts.Clear();
        for (var i = 0; i < ActiveSheet.Charts.Count; i++)
        {
            var ch = ActiveSheet.Charts[i]; var idx = i;
            var view = new SheetChartView(ch, () => ChartData.From(ActiveSheet, _shCalc, ch.Range)) { Name = $"tabelle-chart-{i}", Width = 400, Height = 250 };
            _shCharts.Add(view);
            var del = new Button { Name = $"tabelle-chart-del-{i}", Content = "✕", Focusable = false, Padding = new Thickness(6, 0), Background = Brushes.Transparent, Foreground = Brush.Parse("#5B6B82"), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            ToolTip.SetTip(del, "Diagramm entfernen");
            del.Click += (_, _) => { SheetSnapshot(); ActiveSheet.Charts.RemoveAt(idx); SheetDirty = true; Show("tabelle"); };
            charts.Children.Add(new Border { Background = Brushes.White, CornerRadius = new CornerRadius(8), BorderBrush = Brush.Parse("#FFD8DEE8"), BorderThickness = new Thickness(1), BoxShadow = BoxShadows.Parse("0 4 16 0 #40000000"), ClipToBounds = true,
                Child = new Panel { Children = { view, del } } });
        }
        _shListBtn = new Button { Name = "tabelle-list", Content = "▾", Focusable = false, Padding = new Thickness(4, 0), MinHeight = 0, Height = SheetGridView.RowH - 2, Background = Brush.Parse("#FFE5E7EB"), Foreground = Brushes.Black, IsVisible = false };
        _shListBtn.Click += (_, _) =>
        {
            if (SheetExtras.ValidationFor(ActiveSheet, _shActive.Row, _shActive.Col) is not { } rule) return;
            var menu = new ContextMenu();
            foreach (var item in rule.Items) { var v = item; var mi = new MenuItem { Header = v }; mi.Click += (_, _) => { SheetSetCell(Addr.Name(_shActive.Row, _shActive.Col), v); Show("tabelle"); }; menu.Items.Add(mi); }
            _shListBtn.ContextMenu = menu; menu.Open(_shListBtn);
        };
        _shOverlay.Children.Add(_shListBtn);
        ShowSheetPrompt();
        var host = new Panel { Children = { grid, charts, _shOverlay } };
        return new Border { Child = host, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), ClipToBounds = true }; // T-0829c10: keine Mindesthöhe – ist sie größer als die Zeile, ragt das Gitter über Formelleiste und Blattreiter
    }

    private void OpenEditor(string? first)
    {
        if (SheetGrid is not { } g || _shOverlay is null || g.CellRect(_shActive.Row, _shActive.Col) is not { } rect) return;
        CloseEditor(true);
        var (row, col) = _shActive; var (blatt, alt) = (ActiveSheet, ActiveSheet.Raw(row, col)); _shEditZiel = (blatt.Name, row, col); // T-0830c: Das Feld gehört zu dieser Zelle, auch wenn inzwischen eine andere gewählt ist
        var tb = new TextBox { Name = "tabelle-editor", Text = first ?? alt, MinWidth = rect.Width, Height = rect.Height, MinHeight = 0, Padding = new Thickness(3, 2), FontSize = 13,
            Background = Brushes.White, Foreground = Brushes.Black, BorderBrush = Brush.Parse("#C9A227"), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(0) };
        Canvas.SetLeft(tb, rect.X); Canvas.SetTop(tb, rect.Y);
        tb.KeyDown += (_, e) =>
        {
            var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            if (e.Key is Key.Enter or Key.Tab) { CommitEditor(); g.Select(e.Key == Key.Enter ? (shift ? row - 1 : row + 1) : row, e.Key == Key.Tab ? (shift ? col - 1 : col + 1) : col); g.Focus(); e.Handled = true; }
            else if (e.Key == Key.Escape) { OffeneEingaben.Zurueck(tb); CloseEditor(false); g.Focus(); e.Handled = true; }
            else if (e.Key == Key.S && e.KeyModifiers == KeyModifiers.Control) { CommitEditor(); g.Focus(); e.Handled = true; _ = SheetSaveClick(false); } // T-0830: wirkte in der offenen Zelle bisher nicht
        };
        tb.TextChanged += (_, _) => { if (_shFormula is { } f) f.Text = tb.Text; };
        tb.LostFocus += (_, _) => { if (_shEditor == tb) CommitEditor(); };
        OffeneEingaben.Anmelden(tb, zu => { if (_shEditor != tb) return; if (zu) CommitEditor(); else CellTake(tb.Text ?? ""); }, darin: true); // T-0830
        OffeneEingaben.Ursprung(tb, alt); _shEditor = tb; _shOverlay.Children.Add(tb);
        _ui.Post(() => { tb.Focus(); tb.CaretIndex = tb.Text?.Length ?? 0; });
    }

    private void CommitEditor()
    {
        if (_shEditor is not { } tb) return;
        _shEditor = null; _shOverlay?.Children.Remove(tb);
        OffeneEingaben.Schreiben(tb, () => CellTake(tb.Text ?? ""), this);
    }

    (string Blatt, int Row, int Col) _shEditZiel; bool _shNimmt;
    void CellTake(string text)
    {
        var (name, row, col) = _shEditZiel; var da = SheetIndex; var ziel = SheetDocument.Sheets.FindIndex(s => s.Name == name); if (ziel < 0 || _shNimmt) return;
        _shNimmt = true; SheetIndex = ziel; // WriteCell und CanWrite arbeiten auf dem aktiven Blatt
        try { if (text == ActiveSheet.Raw(row, col) || !CanWrite(row, col, text)) return; SheetSnapshot(); WriteCell(row, col, text); }
        finally { SheetIndex = da; _shNimmt = false; }
        SheetChanged();
    }

    private void CloseEditor(bool commit) { if (_shEditor is null) return; if (commit) CommitEditor(); else { _shOverlay?.Children.Remove(_shEditor); _shEditor = null; RefreshSheetChrome(); } }

    /// <summary>Für Tests: Bearbeiten öffnen, Text tippen und mit Enter bestätigen.</summary>
    public void SheetType(string text) { OpenEditor(text); if (_shEditor is { } tb) { tb.Text = text; CommitEditor(); SheetGrid?.Select(_shActive.Row + 1, _shActive.Col); } }

    /// <summary>G4: Seitenleiste – die gewählte Zelle verständlich erklärt, dazu „Funktion einfügen“.</summary>
    private Control SheetSidePanel()
    {
        var sp = new StackPanel { Name = "tabelle-side", Width = 250, Spacing = 6, Margin = new Thickness(10, 0, 0, 0) };
        if (SheetF3Side() is { } f3) sp.Children.Add(f3); // F3: Pivot und Autofilter oben in der rechten Leiste
        var (r, c) = _shActive; var cell = ActiveSheet.Get(r, c); var v = _shCalc.Value(ActiveSheet, r, c);
        sp.Children.Add(new TextBlock { Text = $"Zelle {Addr.Name(r, c)}", Foreground = Text, FontSize = 15, FontWeight = FontWeight.SemiBold });
        var what = cell is null || cell.Raw.Length == 0 ? "Leer – einfach lostippen." :
            cell.IsFormula ? (v.IsError ? $"Formel mit Fehler {v.Text}: {SheetErrorHelp(v.Text)}" : $"Formel, Ergebnis: {SheetFormat.Display(v, cell)}") :
            v.IsNumber ? (cell.NumCode is { } nc ? $"Zahl, eigenes Format „{SwapSep(nc)}“" : $"Zahl ({cell.Format})") : v.Kind == CellValue.K.Bool ? "Wahrheitswert" : "Text";
        sp.Children.Add(new TextBlock { Name = "tabelle-side-what", Text = what, Foreground = v.IsError ? SchriftFarbe("#F87171") : Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap });
        if (cell?.Note is { } noteText) sp.Children.Add(new Border { Name = "tabelle-side-note", Background = Brush.Parse("#FFFFF7D6"), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 6), Child = new TextBlock { Text = "" + noteText, Foreground = Brushes.Black, FontSize = 12.5, TextWrapping = TextWrapping.Wrap } });
        if (SheetExtras.ValidationFor(ActiveSheet, r, c) is { } vrule) sp.Children.Add(new TextBlock { Text = "Erlaubt: " + string.Join(", ", vrule.Items), Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        if (ActiveSheet.Protected) sp.Children.Add(new TextBlock { Text = cell?.Unlocked == true ? "Freigegeben – änderbar trotz Blattschutz." : "Blatt geschützt.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new TextBlock { Text = "Funktion einfügen", Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 8, 0, 0) });
        var q = new TextBox { Name = "tabelle-fn-search", Text = _shFnQuery, PlaceholderText = "z. B. summe, wenn, datum" };
        var list = new StackPanel { Name = "tabelle-fn-list", Spacing = 2 };
        void Fill()
        {
            list.Children.Clear();
            var query = (q.Text ?? "").Trim().ToUpperInvariant(); _shFnQuery = q.Text ?? "";
            var names = Formula.GermanNames.Where(n => query.Length == 0 ? Popular.Contains(n) : n.Contains(query, StringComparison.Ordinal)).Take(10);
            foreach (var n in names)
            {
                var name = n;
                var b = new Button { Name = "tabelle-fn-" + name, Content = name, Focusable = false, HorizontalAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8, 3) };
                ToolTip.SetTip(b, FnHint(name));
                b.Click += (_, _) =>
                {
                    var (sr, sc) = _shActive;
                    var arg = sr > 0 && _shCalc.Value(ActiveSheet, sr - 1, sc).IsNumber ? $"{Addr.Name(FirstNumberAbove(sr, sc), sc)}:{Addr.Name(sr - 1, sc)}" : "";
                    SheetSnapshot(); WriteCell(sr, sc, $"={name}({arg})"); SheetChanged(); OpenEditor(null);
                };
                list.Children.Add(b);
            }
        }
        q.TextChanged += (_, _) => Fill(); Fill();
        sp.Children.Add(q); sp.Children.Add(list);
        sp.Children.Add(new TextBlock { Text = "So geht's: Zelle anklicken, tippen, Enter. Formeln beginnen mit „=“, z. B. =B2*C2. Strg+Q findet jeden Befehl.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) });
        return new ScrollViewer { Content = sp };
    }

    int FirstNumberAbove(int r, int c) { var top = r - 1; while (top > 0 && _shCalc.Value(ActiveSheet, top - 1, c).IsNumber) top--; return top; }

    static readonly HashSet<string> Popular = ["SUMME", "MITTELWERT", "ANZAHL", "MIN", "MAX", "WENN", "RUNDEN", "SVERWEIS", "SUMMEWENN", "HEUTE"];

    static string FnHint(string n) => n switch
    {
        "SUMME" => "Addiert Zahlen: =SUMME(B2:B8)", "MITTELWERT" => "Durchschnitt: =MITTELWERT(B2:B8)", "ANZAHL" => "Zählt Zahlen im Bereich",
        "MIN" => "Kleinster Wert", "MAX" => "Größter Wert", "WENN" => "=WENN(B2>100;\"teuer\";\"ok\")", "RUNDEN" => "=RUNDEN(B2;2) rundet auf 2 Stellen",
        "SVERWEIS" => "Sucht in der ersten Spalte und gibt einen Wert daneben zurück", "SUMMEWENN" => "Summe nur, wenn eine Bedingung passt", "HEUTE" => "Heutiges Datum",
        _ => "Funktion " + n,
    };

    static string SheetErrorHelp(string code) => code switch
    {
        "#DIV/0!" => "Hier wird durch 0 oder eine leere Zelle geteilt.",
        "#NAME?" => "Unbekannter Funktionsname – Schreibweise prüfen.",
        "#WERT!" => "Ein Text steht dort, wo eine Zahl gebraucht wird.",
        "#BEZUG!" => "Die Formel zeigt auf eine gelöschte Zelle.",
        "#ZIRKEL!" => "Die Formel braucht ihr eigenes Ergebnis (Zirkelbezug).",
        "#NV" => "Der gesuchte Wert wurde nicht gefunden.",
        _ => "Formel prüfen.",
    };

    private Control SheetTabs()
    {
        var row = new StackPanel { Name = "tabelle-sheets", Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(0, 6, 0, 0) };
        for (var i = 0; i < SheetDocument.Sheets.Count; i++)
        {
            var idx = i; var sh = SheetDocument.Sheets[i];
            var b = new Button { Name = $"tabelle-sheet-{i}", Content = sh.Name, Focusable = false, Padding = new Thickness(12, 4), CornerRadius = new CornerRadius(0, 0, 6, 6),
                Background = idx == SheetIndex ? Brushes.White : Brush.Parse("#22FFFFFF"), Foreground = idx == SheetIndex ? Brush.Parse("#0F7B3F") : Text, FontWeight = idx == SheetIndex ? FontWeight.SemiBold : FontWeight.Normal };
            b.Click += (_, _) => { CloseEditor(true); SheetIndex = idx; _shActive = _shAnchor = (0, 0); _shTop = _shLeft = 0; Show("tabelle"); };
            var menu = new ContextMenu();
            var ren = new MenuItem { Header = "Umbenennen …" }; ren.Click += (_, _) => RenameSheetPrompt(sh);
            var del = new MenuItem { Header = "Blatt löschen", IsEnabled = SheetDocument.Sheets.Count > 1 }; del.Click += (_, _) => { SheetSnapshot(); SheetDocument.RemoveSheet(sh); SheetIndex = Math.Max(0, SheetIndex - 1); AfterDocSwap(); Show("tabelle"); };
            menu.Items.Add(ren); menu.Items.Add(del); b.ContextMenu = menu;
            row.Children.Add(b);
        }
        var add = new Button { Name = "tabelle-sheet-add", Content = "+", Focusable = false, Padding = new Thickness(10, 4) };
        ToolTip.SetTip(add, "Neues Blatt");
        add.Click += (_, _) => { SheetSnapshot(); SheetDocument.AddSheet(); SheetIndex = SheetDocument.Sheets.Count - 1; _shActive = _shAnchor = (0, 0); _shTop = _shLeft = 0; SheetDirty = true; Show("tabelle"); };
        row.Children.Add(add);
        return new ScrollViewer { Content = row, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    }

    private void RenameSheetPrompt(Sheet sh)
    {
        var tb = new TextBox { Name = "tabelle-rename", Text = sh.Name, Width = 200 };
        tb.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            try { SheetSnapshot(); SheetDocument.RenameSheet(sh, tb.Text ?? sh.Name); SheetDirty = true; }
            catch (ArgumentException ex) { _shMsg = ex.Message; }
            Show("tabelle");
        };
        if (_shOverlay is { } o) { Canvas.SetLeft(tb, 60); Canvas.SetTop(tb, 40); o.Children.Add(tb); _ui.Post(() => { tb.Focus(); tb.SelectAll(); }); }
    }

    public void SheetRename(int index, string name) { SheetSnapshot(); SheetDocument.RenameSheet(SheetDocument.Sheets[index], name); SheetDirty = true; }

    /// <summary>Formelleiste, Namensfeld und Statusleiste (G5) auf den neuesten Stand bringen, ohne die Seite neu zu bauen.</summary>
    private void RefreshSheetChrome()
    {
        var (r, c) = _shActive; var (t, l, b, rr) = Sel();
        if (_shName is { } n) n.Text = t == b && l == rr ? Addr.Name(r, c) : $"{Addr.Name(t, l)}:{Addr.Name(b, rr)}";
        if (_shFormula is { } f && _shEditor is null) f.Text = ActiveSheet.Raw(r, c);
        if (_shListBtn is { } lb)
        {
            var rect = SheetExtras.ValidationFor(ActiveSheet, r, c) is not null ? SheetGrid?.CellRect(r, c) : null;
            lb.IsVisible = rect is not null;
            if (rect is { } rc) { Canvas.SetLeft(lb, rc.Right + 1); Canvas.SetTop(lb, rc.Y + 1); }
        }
        if (_shStats is { } s)
        {
            var st = SheetSelectionStats();
            var parts = new List<string> { SheetPath is null ? "Noch nicht gespeichert" : Path.GetFileName(SheetPath) + (SheetDirty ? " · geändert" : " · gespeichert") };
            if (st.Numbers > 1 || (t != b || l != rr)) { var nf = ActiveSheet.Get(r, c)?.Format is NumFmt.Euro or NumFmt.Prozent ? ActiveSheet.Get(r, c)!.Format : NumFmt.Zahl;
                parts.Add($"Summe: {SheetFormat.Display(CellValue.Num(st.Sum), nf)}"); if (st.Average is { } a) parts.Add($"Mittelwert: {SheetFormat.Display(CellValue.Num(a), nf)}"); parts.Add($"Anzahl: {st.Count}"); }
            if (ActiveSheet.HiddenRows.Count > 0) parts.Add($"{ActiveSheet.HiddenRows.Count} Zeile(n) gefiltert");
            if (_shMsg.Length > 0) parts.Add(_shMsg);
            s.Text = string.Join(" · ", parts);
        }
    }
}
