using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830 (3): In jedem Programm bleibt Getipptes erhalten, auch wenn das Feld nicht verlassen wurde. Der Test sucht die Felder selbst: Was beim Verlassen eines Feldes im Dokument ankommt,
/// muss auf jedem anderen Weg (Speichern, Autosichern, Notsicherung, Rückgängig und Wiederholen, Schließen) genauso ankommen. Neue Programme sind ohne weiteres Zutun dabei.</summary>
public class T0830Textverlust_Ui(ITestOutputHelper log)
{
    const int Teile = 8, FelderJeProgramm = 10, FelderJeSeite = 6;
    static readonly string[] Wege = ["speichern", "autosichern", "schliessen", "rueckgaengig", "reiter", "notsicherung"];

    static List<string> Felder(MainWindow w, int max) => [.. (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().Where(t => t is { Name.Length: > 0, IsReadOnly: false, IsEffectivelyEnabled: true, IsEffectivelyVisible: true, PasswordChar: '\0' } && t.Bounds.Width > 0
        && !Huelle.Any(h => t.Name!.StartsWith(h, StringComparison.Ordinal))).GroupBy(t => t.Name!).Where(g => g.Count() == 1).Select(g => g.Key).Take(max)];
    /// <summary>Felder der Oberfläche um das Programm herum (Suche, Startmenü, KI-Leiste) und Pfadfelder gehören nicht zum Dokument.</summary>
    static readonly string[] Huelle = ["start-", "task", "search", "ki-", "dock-", "prog-ki", "claude-", "auftrag-", "desk-"];

    static string Neu(TextBox t, int i) => double.TryParse((t.Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? (v is >= 1 and < 9 ? ((int)v + 1).ToString(CultureInfo.InvariantCulture) : v is >= 9 and < 1e6 ? ((int)v - 1).ToString(CultureInfo.InvariantCulture) : "1") : "Getippt 0830" + i;
    static TextBox? Tippen(MainWindow w, string name, Func<TextBox, string> text)
    {
        if ((w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == name) is not { IsEffectivelyEnabled: true } t) return null;
        t.BringIntoView(); Settle(); t.Focus(); Settle(); if (!t.IsFocused) return null; t.SelectAll(); w.KeyTextInput(text(t)); Settle(); return t;
    }
    static void Taste(MainWindow w, PhysicalKey k) { w.KeyPressQwerty(k, RawInputModifiers.Control); w.KeyReleaseQwerty(k, RawInputModifiers.Control); Settle(); }
    static string Stand(JsonNode? n) => n?.ToJsonString() ?? "";
    /// <summary>Die Stelle, an der sich zwei Stände unterscheiden.</summary>
    static string Anders(string a, string b)
    {
        if (a == b) return "unverändert"; var v = 0; while (v < a.Length && v < b.Length && a[v] == b[v]) v++; var n = 0; while (n < a.Length - v && n < b.Length - v && a[^(n + 1)] == b[^(n + 1)]) n++;
        var ab = Math.Max(0, v - 25); string K(string s) { var t = s[ab..(s.Length - n)]; return t.Length > 160 ? t[..160] + "…" : t; } return $"„{K(a)}“ → „{K(b)}“";
    }

    [AvaloniaTheory(DisplayName = "T-0830 (3) Alle Programme der Hülle: was beim Verlassen eines Feldes übernommen wird, geht auch ohne Verlassen auf keinem Weg verloren")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void Programme(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(UserLevel.Profi); w.AutoSaveDocs = true; var verloren = new List<string>(); var geprueft = 0;
        try
        {
            foreach (var (key, spec) in MainWindow.Programs.OrderBy(p => p.Key, StringComparer.Ordinal).Where((_, i) => i % Teile == teil).ToList())
            {
                var vorlage = (spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates.FirstOrDefault())?.Id; if (vorlage is null) continue;
                var ordner = Path.Combine(root, "t0830", key); Directory.CreateDirectory(ordner); var nr = 0;
                ProgramDocument? Frisch(string? daten)
                {
                    while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); ProgramDocument d;
                    try { d = w.ProgramNew(key, vorlage); } catch (Exception e) when (e is InvalidOperationException or IOException) { return null; }
                    if (daten is not null) d.ReplaceData(daten); d.Save(Path.Combine(ordner, $"d{nr++}.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); return d;
                }
                if (Frisch(null) is not { } erst) continue;
                var basis = Stand(erst.Data); var felder = Felder(w, FelderJeProgramm); var i = teil;
                foreach (var f in felder)
                {
                    var wo = $"{key} · {f}";
                    try
                    {
                        if (Frisch(basis) is not { } a || Tippen(w, f, t => Neu(t, i)) is not { } feld) continue;
                        var getippt = feld.Text ?? ""; w.FocusManager?.Focus(null); Settle(); var soll = Stand(a.Data); if (soll == basis || w.ProgramError(key) is not null) continue; // kein Datenfeld (Suche, Filter), oder das Programm lehnt diese Eingabe mit Meldung ab
                        bool Da(JsonNode? n) { var s = Stand(n); return s != basis && (!soll.Contains(getippt, StringComparison.Ordinal) || getippt.Length < 4 || s.Contains(getippt, StringComparison.Ordinal)); }
                        var weg = Wege[i++ % Wege.Length]; var d = Frisch(basis)!; var pfad = d.Path!; if (Tippen(w, f, _ => getippt) is null) continue; geprueft++;
                        JsonNode? Datei() => JsonNode.Parse(File.ReadAllText(pfad))!["data"];
                        switch (weg)
                        {
                            case "speichern": Taste(w, PhysicalKey.S); if (!Da(Datei())) verloren.Add($"{wo}: Strg+S (Meldung: {w.ProgramMessage(key)}; Datei {Anders(basis, Stand(Datei()))}; offen {Anders(basis, Stand(d.Data))}; erwartet {Anders(basis, soll)})"); break;
                            case "autosichern": w.ProgramAutosaveAll(); if (!Da(Datei())) verloren.Add($"{wo}: Autosichern"); break;
                            case "schliessen": Taste(w, PhysicalKey.W); if (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); if (!Da(Datei())) verloren.Add($"{wo}: Strg+W (Meldung: {w.ProgramMessage(key)}; Datei: {Stand(Datei()).Length}, vorher {basis.Length}, erwartet {Anders(basis, soll)})"); break;
                            case "rueckgaengig":
                                w.Find<Button>("prog-undo").Press(); Settle(); if (Da(d.Data) && Stand(d.Data) == soll) verloren.Add($"{wo}: Rückgängig nimmt das Getippte nicht zurück");
                                w.Find<Button>("prog-redo").Press(); Settle(); if (!Da(d.Data)) verloren.Add($"{wo}: Rückgängig und Wiederholen"); break;
                            case "reiter": w.ProgramNew(key, vorlage); Settle(); if (!Da(d.Data)) verloren.Add($"{wo}: Dokumentwechsel"); break;
                            case "notsicherung": w.AutoSaveDocs = false; try { w.ProgramAutosaveAll(); } finally { w.AutoSaveDocs = true; } if (!Da(d.Data)) verloren.Add($"{wo}: Notsicherung"); break;
                        }
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { verloren.Add($"{wo}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                }
                while (w.ProgramDocs(key).Count > 0) w.ProgramClose(key, 0); foreach (var alt in w.Windows.Stack.ToList()) w.CloseWindow(alt.Id);
            }
        }
        finally { w.AutoSaveDocs = true; w.Close(); }
        log.WriteLine($"{geprueft} Felder geprüft"); foreach (var v in verloren) log.WriteLine(v);
        Assert.True(geprueft > 5, $"nur {geprueft} Felder geprüft"); Assert.True(verloren.Count == 0, $"{verloren.Count} von {geprueft}:\n" + string.Join("\n", verloren));
    }

    [AvaloniaTheory(DisplayName = "T-0830 (4) Alle Programme der Hülle: Text in einem Zahlenfeld springt nicht still zurück – Strg+S meldet ihn, speichert nicht, lässt ihn stehen und setzt den Cursor in dieses Feld")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void Ungueltig(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(UserLevel.Profi); w.AutoSaveDocs = false; var still = new List<string>(); var geprueft = 0;
        try
        {
            foreach (var (key, spec) in MainWindow.Programs.OrderBy(p => p.Key, StringComparer.Ordinal).Where((_, i) => i % Teile == teil).ToList())
            {
                var vorlage = (spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates.FirstOrDefault())?.Id; if (vorlage is null) continue;
                var ordner = Path.Combine(root, "t0830u", key); Directory.CreateDirectory(ordner); var nr = 0;
                ProgramDocument? Frisch(string? daten)
                {
                    while (w.ProgramDocs(key).Count > 0) { var n = w.ProgramDocs(key).Count; w.ProgramClose(key, 0); if (w.ProgramDocs(key).Count == n) w.ProgramClose(key, 0); } ProgramDocument d; // abgelehnte Eingabe: erst die zweite Aufforderung schließt
                    try { d = w.ProgramNew(key, vorlage); } catch (Exception e) when (e is InvalidOperationException or IOException) { return null; }
                    if (daten is not null) d.ReplaceData(daten); d.Save(Path.Combine(ordner, $"d{nr++}.tdoc")); w.Show(key); Settle(); w.CaptureRenderedFrame(); return d;
                }
                if (Frisch(null) is not { } erst) continue; var basis = Stand(erst.Data);
                foreach (var f in (w.ActivePageRoot ?? w).GetVisualDescendants().OfType<TextBox>().Where(t => t.Name is { Length: > 0 } && double.TryParse((t.Text ?? "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out _)).Select(t => t.Name!).Where(n => !n.StartsWith("PART_", StringComparison.Ordinal)).Intersect(Felder(w, 60)).Take(FelderJeProgramm).ToList())
                {
                    var wo = $"{key} · {f}";
                    try
                    {
                        if (Frisch(basis) is not { } a || Tippen(w, f, t => Neu(t, 0)) is null) continue; w.FocusManager?.Focus(null); Settle(); if (Stand(a.Data) == basis) continue; // kein Datenfeld
                        var d = Frisch(basis)!; if (Tippen(w, f, _ => "quatsch") is null) continue; geprueft++;
                        Taste(w, PhysicalKey.S); if (Stand(d.Data).Contains("quatsch", StringComparison.Ordinal)) continue; // das Feld nimmt auch Text
                        if (w.ProgramError(key) is null) still.Add($"{wo}: keine Meldung, sondern „{w.ProgramMessage(key)}“");
                        else if (w.FocusManager?.GetFocusedElement() is not TextBox t || t.Name != f || t.Text != "quatsch") still.Add($"{wo}: Cursor oder Text weg (jetzt {(w.FocusManager?.GetFocusedElement() as Control)?.Name ?? "nirgends"})");
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { still.Add($"{wo}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                }
                for (var n = 0; n < 4 && w.ProgramDocs(key).Count > 0; n++) w.ProgramClose(key, 0); foreach (var alt in w.Windows.Stack.ToList()) w.CloseWindow(alt.Id);
            }
        }
        finally { w.Close(); }
        log.WriteLine($"{geprueft} Zahlenfelder geprüft"); foreach (var v in still) log.WriteLine(v);
        Assert.True(still.Count == 0, $"{still.Count} von {geprueft}:\n" + string.Join("\n", still));
    }

    /// <summary>Steht der Text in irgendeiner Datei, die Trendo in diesem Datenordner geschrieben hat?</summary>
    static bool Gesichert(string root, string text) => Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Any(f =>
    {
        try { return new FileInfo(f).Length is > 0 and < 5_000_000 && File.ReadAllText(f).Contains(text, StringComparison.Ordinal); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
    });

    [AvaloniaTheory(DisplayName = "T-0830 (3) Alle Seiten außerhalb der Hülle: was nach dem Verlassen eines Feldes in einer Datei steht, steht auch nach Strg+S ohne Verlassen und nach dem Schließen darin")]
    [InlineData(0)] [InlineData(1)] [InlineData(2)] [InlineData(3)] [InlineData(4)] [InlineData(5)] [InlineData(6)] [InlineData(7)]
    public void Seiten(int teil)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1200; w.ProgramSetLevel(UserLevel.Profi); w.AutoSaveDocs = true; var verloren = new List<string>(); var geprueft = 0; var ohne = new List<string>(); var n = 0;
        try
        {
            foreach (var key in w.PageKeys.Where(k => !MainWindow.Programs.ContainsKey(k)).OrderBy(k => k, StringComparer.Ordinal).Where((_, i) => i % Teile == teil).ToList())
            {
                foreach (var alt in w.Windows.Stack.ToList()) w.CloseWindow(alt.Id);
                try { w.Show(key); Settle(); w.CaptureRenderedFrame(); } catch (Exception e) when (e is not OutOfMemoryException) { verloren.Add($"{key}: {e.GetType().Name}"); continue; }
                foreach (var f in Felder(w, FelderJeSeite))
                {
                    var wo = $"{key} · {f}"; string T(string was) => $"Getippt{was}{teil}x{n++}";
                    try
                    {
                        var a = T("A"); if (Tippen(w, f, _ => a) is null) continue; w.FocusManager?.Focus(null); Settle(); Taste(w, PhysicalKey.S); var taste = Gesichert(root, a); if (!taste) { w.ProgramAutosaveAll(); if (!Gesichert(root, a)) { ohne.Add(wo); continue; } }
                        if (w.CurrentView != key) { w.Show(key); Settle(); } var b = T("B"); if (Tippen(w, f, _ => b) is null) continue; geprueft++; if (taste) Taste(w, PhysicalKey.S); else w.ProgramAutosaveAll(); if (!Gesichert(root, b)) verloren.Add($"{wo}: {(taste ? "Strg+S" : "Notsicherung")}");
                        if (w.CurrentView != key) { w.Show(key); Settle(); } var c = T("C"); if (Tippen(w, f, _ => c) is null) continue;
                        foreach (var alt in w.Windows.Stack.ToList()) w.CloseWindow(alt.Id); Settle(); w.Show(key); Settle();
                        if (Felder(w, 50).Contains(f)) { var danach = w.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == f).Text ?? ""; if (!danach.Contains(c, StringComparison.Ordinal) && !Gesichert(root, c)) verloren.Add($"{wo}: Fenster schließen"); }
                    }
                    catch (Exception e) when (e is not OutOfMemoryException) { verloren.Add($"{wo}: {e.GetType().Name} {e.Message.Split('\n')[0]}"); }
                }
            }
        }
        finally { w.Close(); }
        log.WriteLine($"{geprueft} Felder geprüft; nicht dauerhaft (Suche, Filter, KI-Eingabe): {string.Join(", ", ohne)}"); foreach (var v in verloren) log.WriteLine(v);
        Assert.True(verloren.Count == 0, $"{verloren.Count} von {geprueft}:\n" + string.Join("\n", verloren));
    }
}
