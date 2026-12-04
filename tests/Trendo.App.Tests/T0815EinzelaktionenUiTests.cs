using System.IO.Compression;
using System.Text;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0815 Punkt 1: die 30 Aktionen, die nach T-0814 als OFFEN in der Bestandstabelle standen, einzeln Ende-zu-Ende über den echten Claude-Weg
/// (<see cref="PlatteE2E"/>: MCP-Brücke → Zustimmungskarte im Claude-Bereich → „Nein“/„Ja, machen“ der Person). „Nein“ → Dateien byte-gleich (SHA-256) und Karte weg;
/// „Ja“ → genau die angekündigte Änderung; die Karte nennt, was betroffen ist (Datei, Ordner, Schritt, Eintrag) – nicht nur die allgemeine Wirkung.
/// Ersetzt sind nur Claude selbst (Brücke direkt im Test) und – wo genannt – Dinge außerhalb des Testordners (Papierkorb des Systems, Laufwerk ohne Papierkorb).
/// Elemente, die Claude gar nicht erreicht (Rechtsklick-Menüs ohne Freigabe für Claude), werden als „nicht erreichbar“ nachgewiesen: keine Karte, nichts geändert.</summary>
[Collection("Claude")]
public class T0815Einzelaktionen_Ui
{
    static async Task Until(Func<bool> ok, int seconds = 10)
    {
        for (var i = 0; i < seconds * 50 && !ok(); i++) { Settle(); await Task.Delay(20); }
        Settle();
    }

    static MainWindow Switch(MainWindow w, string style) { w.Show("settings"); Settle(); w.Find<Button>("style-" + style).Press(); Settle(); var n = w.ReopenedAs ?? w; Settle(); return n; }

    /// <summary>Für Claude nicht erreichbar: die Brücke findet das Element nicht – keine Karte, Platte byte-gleich.</summary>
    /// <summary>Der Klick steht im Test selbst (<c>PlatteE2E.Klick(w, m, "…", ja: true)</c>), damit der Kern-Wächter die Kennung im Testrumpf findet.</summary>
    static void NichtErreichbar(string vorher, PlatteE2E.Antwort a, params string[] wurzeln)
    {
        Assert.True(a.Failed, $"lief – {a.Text}");
        Assert.Contains("Dieses Element gibt es auf der Seite nicht", a.Text);
        Assert.Equal("", a.Karte);
        Assert.Equal(vorher, PlatteE2E.Snap(wurzeln));
    }

    // ---------- Dateien ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Dateien (Windows): Rückgängig und Wiederholen – Karte nennt den Schritt und alle betroffenen Dateien; Nein: byte-gleich; Ja: genau dieser Schritt")]
    public async Task Dateien_undo_redo()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "windows"); w.Width = 1600; w.Height = 1000;
            w.Show("dateien"); Settle();
            var home = w.Files.Home; var docs = w.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
            var src = Path.Combine(home, "Rechnungen"); Directory.CreateDirectory(src);
            var a = Path.Combine(src, "Rechnung-Mai.txt"); var b = Path.Combine(src, "Rechnung-Juni.txt"); File.WriteAllText(a, "12,50"); File.WriteAllText(b, "8,20");
            // die Person verschiebt beide Rechnungen in „Dokumente“
            w.FilesGo(src); Settle(); w.FilesSelectAll(); Assert.Equal(2, w.FilesSelection.Count); w.FilesCopy(true); w.FilesGo(docs); Settle(); w.FilesPaste(); Settle();
            Assert.True(File.Exists(Path.Combine(docs, "Rechnung-Mai.txt")));
            var m = await PlatteE2E.Bridge(w, "dateien", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "fb-undo", "die letzte Dateiaktion zurücknehmen", home);
            Assert.Contains("betrifft: Rückgängig: Verschieben von 2 Elementen", nein.Karte); Assert.Contains("„Rechnung-Mai.txt“", nein.Karte); Assert.Contains("„Rechnung-Juni.txt“", nein.Karte);
            Assert.Contains($"– zurück nach „{src}“", nein.Karte); // K1 (L4): wohin die Dateien wandern
            w.Show("dateien"); Settle();
            await PlatteE2E.Ja(w, m, "fb-undo", "„Rechnung-Juni.txt“");
            Assert.True(File.Exists(a)); Assert.True(File.Exists(b)); Assert.False(File.Exists(Path.Combine(docs, "Rechnung-Mai.txt")));
            w.Show("dateien"); Settle();
            var nein2 = await PlatteE2E.Nein(w, m, "fb-redo", "die letzte Dateiaktion wiederholen", home);
            Assert.Contains("betrifft: Wiederholen: Verschieben von 2 Elementen", nein2.Karte); Assert.Contains("„Rechnung-Mai.txt“", nein2.Karte);
            Assert.Contains($"– wieder nach „{docs}“", nein2.Karte); // K1 (L4)
            w.Show("dateien"); Settle();
            await PlatteE2E.Ja(w, m, "fb-redo", "„Rechnung-Mai.txt“");
            Assert.False(File.Exists(a)); Assert.True(File.Exists(Path.Combine(docs, "Rechnung-Juni.txt")));
        }
        finally { PlatteE2E.End(); try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Dateien (Mac-Menü „⋯“): Rückgängig, Wiederholen und „bis hier (2 Schritte)“ – Karte nennt Schritte und Dateien; Nein: byte-gleich; Ja: genau diese Schritte")]
    public async Task Dateien_mac_menu_history()
    {
        var (w0, _, root) = Ui.Open(); var w = w0;
        try
        {
            w = Switch(w, "mac"); w.Width = 1600; w.Height = 1000;
            w.Show("dateien"); Settle();
            var home = w.Files.Home; var docs = w.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
            var a = Path.Combine(home, "Brief.txt"); var b = Path.Combine(home, "Liste.txt"); File.WriteAllText(a, "Hallo"); File.WriteAllText(b, "Milch");
            // zwei einzelne Schritte der Person: Brief und Liste je nach „Dokumente“
            foreach (var f in new[] { a, b }) { w.FilesGo(home); Settle(); w.FilesSelected = f; w.FilesCopy(true); w.FilesGo(docs); Settle(); w.FilesPaste(); Settle(); }
            Assert.Equal(2, w.FilesHistory.UndoList.Count);
            var m = await PlatteE2E.Bridge(w, "dateien", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "fb-mi-history-1", "mehrere Dateiaktionen zurücknehmen", home);
            Assert.Contains("die letzten 2 Dateiaktionen zurücknehmen (Verschieben von „Liste.txt“; Verschieben von „Brief.txt“)", nein.Karte);
            w.Show("dateien"); Settle();
            var nein2 = await PlatteE2E.Nein(w, m, "fb-mi-undo", "die letzte Dateiaktion zurücknehmen", home);
            Assert.Contains("betrifft: Rückgängig: Verschieben von „Liste.txt“", nein2.Karte);
            w.Show("dateien"); Settle();
            await PlatteE2E.Ja(w, m, "fb-mi-history-1", "„Brief.txt“");
            Assert.True(File.Exists(a)); Assert.True(File.Exists(b));
            w.Show("dateien"); Settle();
            var nein3 = await PlatteE2E.Nein(w, m, "fb-mi-redo", "die letzte Dateiaktion wiederholen", home);
            Assert.Contains("betrifft: Wiederholen: Verschieben von „Brief.txt“", nein3.Karte);
            w.Show("dateien"); Settle();
            await PlatteE2E.Ja(w, m, "fb-mi-redo", "„Brief.txt“");
            Assert.False(File.Exists(a)); Assert.True(File.Exists(b)); Assert.True(File.Exists(Path.Combine(docs, "Brief.txt")));
            w.Show("dateien"); Settle();
            await PlatteE2E.Ja(w, m, "fb-mi-undo", "„Brief.txt“");
            Assert.True(File.Exists(a));
        }
        finally { PlatteE2E.End(); try { w = Switch(w, "trendo"); } catch (InvalidOperationException) { } w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Dateien: „endgültig löschen?“ (Laufwerk ohne Papierkorb, nachgebildet) – Karte nennt die Datei und „ohne Papierkorb“; Nein: byte-gleich; Ja: genau diese Datei weg")]
    public async Task Dateien_nuke_yes()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("dateien"); Settle();
            var docs = w.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
            var f = Path.Combine(docs, "Vertrag.txt"); var g = Path.Combine(docs, "Bleibt.txt"); File.WriteAllText(f, "wichtig"); File.WriteAllText(g, "bleibt");
            w.FilesGo(docs); Settle();
            w.Files.RecycleBinCheck = _ => false; // ERSETZT: Laufwerk ohne Papierkorb (wie ein Netzlaufwerk)
            var m = await PlatteE2E.Bridge(w, "dateien", Path.Combine(root, "bruecke"));
            w.FilesSelected = f; w.FilesTrash(); Settle(); // die Person drückt „Löschen“ – Trendo fragt „endgültig löschen?“
            Assert.NotNull(w.FilesNukeAsk);
            var nein = await PlatteE2E.Nein(w, m, "fb-nuke-yes", "die Dateien endgültig löschen", docs);
            Assert.Contains($"betrifft: „Vertrag.txt“ im Ordner „{docs}“ – ohne Papierkorb, nicht rückgängig zu machen", nein.Karte);
            Assert.DoesNotContain("Bleibt.txt", nein.Karte);
            await PlatteE2E.Ja(w, m, "fb-nuke-yes", "„Vertrag.txt“");
            Assert.False(File.Exists(f)); Assert.True(File.Exists(g));
        }
        finally { PlatteE2E.End(); w.Files.RecycleBinCheck = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 Dateien: Rechtsklick „Einfügen“ (Fläche) und „Löschen“ am Eintrag sind für Claude nicht erreichbar – keine Karte, nichts geändert; der Knopf daneben (fb-paste) fragt mit Ziel")]
    public async Task Dateien_context_menus_not_reachable()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("dateien"); Settle();
            var home = w.Files.Home; var docs = w.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
            var f = Path.Combine(home, "Foto-Liste.txt"); File.WriteAllText(f, "x");
            w.FilesGo(home); Settle(); w.FilesSelected = f; w.FilesCopy(true); w.FilesGo(docs); Settle();
            var m = await PlatteE2E.Bridge(w, "dateien", Path.Combine(root, "bruecke"));
            Assert.Contains(w.GetLogicalDescendants().OfType<Control>(), c => c.ContextMenu?.Name == "fb-area-menu"); // das Menü gibt es – nur nicht für Claude
            NichtErreichbar(PlatteE2E.Snap(home), await PlatteE2E.Klick(w, m, "fb-area-paste", ja: true), home);
            NichtErreichbar(PlatteE2E.Snap(home), await PlatteE2E.Klick(w, m, "fb-item-trash", ja: true), home);
            // Gegenprobe: derselbe Vorgang über den Knopf fragt und nennt, was wohin geht
            var nein = await PlatteE2E.Nein(w, m, "fb-paste", "die Dateien hierher verschieben oder kopieren", home);
            Assert.Contains($"betrifft: „Foto-Liste.txt“ im Ordner „{home}“ verschieben nach „{docs}“", nein.Karte);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Alltag › Dateien, Downloads, Quarantäne ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Alltag › Dateien: „Rückgängig“ nach dem Umbenennen – Karte nennt Ordner und welche Datei wieder wie heißt; Nein: byte-gleich; Ja: alte Namen zurück")]
    public async Task Alltag_ren_undo()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(w.Files.Home, "urlaub"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "a.jpg"), "a"); File.WriteAllText(Path.Combine(dir, "b.jpg"), "b");
            w.Show("alltag-dateien"); Settle();
            w.Find<TextBox>("ren-folder").Text = dir; w.Find<TextBox>("ren-pattern").Text = "Urlaub_{n:000}";
            w.Find<Button>("ren-apply").Press(); Settle(); // die Person benennt um
            Assert.True(File.Exists(Path.Combine(dir, "Urlaub_001.jpg")));
            var m = await PlatteE2E.Bridge(w, "alltag-dateien", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "ren-undo", "das letzte Umbenennen bzw. Ordnen zurücknehmen", dir);
            Assert.Contains($"betrifft: 2 Datei(en) im Ordner „{dir}“, z. B. „Urlaub_001.jpg“ wird wieder „a.jpg“", nein.Karte);
            w.Show("alltag-dateien"); Settle();
            await PlatteE2E.Ja(w, m, "ren-undo", "„Urlaub_002.jpg“ wird wieder „b.jpg“");
            Assert.True(File.Exists(Path.Combine(dir, "a.jpg"))); Assert.False(File.Exists(Path.Combine(dir, "Urlaub_001.jpg")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Alltag › Dateien: Fotos „Ordnen“ – Karte nennt Ordner und wohin die Fotos wandern; Nein: byte-gleich; Ja: genau diese Fotos im Datumsordner")]
    public async Task Alltag_photo_apply()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(w.Files.Home, "handyfotos"); Directory.CreateDirectory(dir);
            foreach (var n in new[] { "strand.jpg", "berg.jpg" }) { var p = Path.Combine(dir, n); File.WriteAllBytes(p, [1, 2, 3]); File.SetLastWriteTime(p, new DateTime(2025, 3, 10, 12, 0, 0)); }
            File.WriteAllText(Path.Combine(dir, "notiz.txt"), "bleibt");
            var m = await PlatteE2E.Bridge(w, "alltag-dateien", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("photo-folder").Text = dir; // die Person wählt den Ordner
            var nein = await PlatteE2E.Nein(w, m, "photo-apply", "die Fotos in Datumsordner verschieben", dir);
            Assert.Contains($"betrifft: 2 Foto(s) im Ordner „{dir}“ wandern in Datumsordner, z. B. „berg.jpg“ nach „{Path.Combine("2025", "2025-03")}“", nein.Karte);
            w.Find<TextBox>("photo-folder").Text = dir;
            await PlatteE2E.Ja(w, m, "photo-apply", "„strand.jpg“");
            Assert.True(File.Exists(Path.Combine(dir, "2025", "2025-03", "strand.jpg"))); Assert.False(File.Exists(Path.Combine(dir, "strand.jpg")));
            Assert.True(File.Exists(Path.Combine(dir, "notiz.txt")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Alltag › Dateien: ZIP „Ersetzen“ bei vorhandener Datei – Karte nennt die Datei, die ersetzt wird; Nein: byte-gleich (alte ZIP bleibt); Ja: neue ZIP")]
    public async Task Alltag_zip_replace()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var src = Path.Combine(w.Files.Home, "steuer"); Directory.CreateDirectory(src); File.WriteAllText(Path.Combine(src, "beleg.txt"), "alt");
            var zip = src + ".zip";
            var m = await PlatteE2E.Bridge(w, "alltag-dateien", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("zip-src").Text = src; w.Find<Button>("zip-pack").Press(); Settle(); // die Person packt
            Assert.True(File.Exists(zip));
            File.WriteAllText(Path.Combine(src, "beleg.txt"), "neu");
            w.Find<TextBox>("zip-src").Text = src; w.Find<Button>("zip-pack").Press(); Settle(); // noch einmal: Trendo fragt, was passieren soll
            Assert.NotNull(w.TryFind<Button>("zip-conflict-replace"));
            var nein = await PlatteE2E.Nein(w, m, "zip-conflict-replace", "vorhandene Dateien beim Entpacken bzw. Packen ersetzen", w.Files.Home);
            Assert.Contains($"betrifft: die vorhandene Datei „steuer.zip“ im Ordner „{w.Files.Home}“ – sie wird ersetzt", nein.Karte);
            await PlatteE2E.Ja(w, m, "zip-conflict-replace", "„steuer.zip“");
            using var z = ZipFile.OpenRead(zip);
            using var r = new StreamReader(z.Entries.First(e => e.Name == "beleg.txt").Open());
            Assert.Equal("neu", r.ReadToEnd());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Downloads aufräumen: „Rückgängig“ – Karte nennt die eingeräumten Dateien, die zurückgehen; Nein: byte-gleich; Ja: zurück")]
    public async Task Downloads_dlsort_undo()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(w.Files.Home, "Downloads-Test"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "brief.pdf"), "%PDF"); File.WriteAllBytes(Path.Combine(dir, "foto.jpg"), [0xFF, 0xD8, 1]);
            w.Show("netz-laden"); Settle();
            w.Find<TextBox>("dlsort-folder").Text = dir; w.Find<Button>("dlsort-apply").Press(); Settle(); // die Person sortiert
            Assert.False(File.Exists(Path.Combine(dir, "brief.pdf")));
            var m = await PlatteE2E.Bridge(w, "netz-laden", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "dlsort-undo", "das Einsortieren der Downloads zurücknehmen", dir);
            Assert.Contains($"betrifft: 2 Datei(en) im Ordner „{dir}“", nein.Karte); Assert.Contains("wird wieder „brief.pdf“", nein.Karte);
            w.Show("netz-laden"); Settle();
            await PlatteE2E.Ja(w, m, "dlsort-undo", "wird wieder „foto.jpg“");
            Assert.True(File.Exists(Path.Combine(dir, "brief.pdf"))); Assert.True(File.Exists(Path.Combine(dir, "foto.jpg")));
            // K1 (L3): der frühere Befund (gemeinsame Rückgängig-Datei mit Alltag › Dateien) ist behoben – Nachweis in Downloads_undo_nimmt_kein_umbenennen_zurueck
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Netz prüfen: „Zurücklegen“ aus der Quarantäne – Karte nennt Datei, Ursprungsordner und Datum; Nein: Quarantäne und Ordner byte-gleich; Ja: Datei wieder am Ort")]
    public async Task Quarantaene_restore()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(root, "downloads"); Directory.CreateDirectory(dir);
            var f = Path.Combine(dir, "rechnung.pdf.exe"); File.WriteAllText(f, "MZ verdächtig");
            w.Show("netz-pruefen"); Settle();
            w.Find<TextBox>("q-file").Text = f; w.Find<Button>("q-add").Press(); Settle(); // die Person sperrt weg
            Assert.False(File.Exists(f));
            var m = await PlatteE2E.Bridge(w, "netz-pruefen", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "q-restore-0", "eine Datei aus der Quarantäne zurücklegen", dir, Web.QDir(w.Core.DataRoot));
            Assert.Contains($"betrifft: „rechnung.pdf.exe“ zurück in den Ordner „{dir}“ (in der Quarantäne seit {DateTime.Now:dd.MM.yyyy})", nein.Karte);
            w.Show("netz-pruefen"); Settle();
            await PlatteE2E.Ja(w, m, "q-restore-0", "„rechnung.pdf.exe“");
            Assert.Equal("MZ verdächtig", File.ReadAllText(f));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    static MainWindow OpenOn(string root)
    {
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher());
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 };
        w.Show(); Settle();
        return w;
    }

    static Button Node(MainWindow w, string prefix, string rel) =>
        w.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith(prefix + "-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel)
        ?? throw new InvalidOperationException($"Knoten „{rel}“ fehlt");

    // ---------- Dateibaum (Code mit KI) ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Dateibaum (Code mit KI): „Beide behalten“ und „Ja, endgültig löschen“ beim Rückgängig – Karte nennt Eintrag, Ordner und neuen Namen bzw. die Datei; Nein: Projekt byte-gleich; Ja: genau das")]
    public async Task Dateibaum_conflict_both_and_undo_nuke()
    {
        const string K = "code-ki-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var proj = Path.Combine(root, "projekt"); Directory.CreateDirectory(Path.Combine(proj, "src"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n"); File.WriteAllText(Path.Combine(proj, "src", "main.py"), "ALT\n");
        try
        {
            var d = w.ProgramNew(K); w.CodeAiOpenFolder(d, proj); w.Show(K); Settle();
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke"));
            // Claude kopiert „main.py“ nach „src“ – dort gibt es die Datei schon
            Assert.False((await PlatteE2E.Klick(w, m, Node(w, "ca", "main.py").Name!, ja: true)).Failed);
            Assert.False((await PlatteE2E.Klick(w, m, "ca-tree-copy-to", ja: true)).Failed);
            Assert.False((await PlatteE2E.Feld(w, m, "ca-tree-name", "src")).Failed);
            await PlatteE2E.Klick(w, m, "ca-tree-name-ok", ja: true);
            Assert.Equal("konflikt", w.CodeTreeAsk("ca"));
            var nein = await PlatteE2E.Nein(w, m, "ca-tree-conflict-both", "eine Datei im Projekt unter neuem Namen ablegen (beide behalten)", proj);
            Assert.Contains("betrifft: „main.py“ im Ordner „src“ – das Neue heißt „main (2).py“, das Vorhandene bleibt", nein.Karte);
            await PlatteE2E.Ja(w, m, "ca-tree-conflict-both", "„main (2).py“");
            Assert.Equal("print('Hallo')\n", File.ReadAllText(Path.Combine(proj, "src", "main (2).py"))); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
            // Rückgängig auf einem Laufwerk ohne Papierkorb (nachgebildet): Trendo fragt „endgültig löschen?“
            w.CodeTreeFiles.RecycleBinCheck = _ => false;
            await PlatteE2E.Klick(w, m, "ca-tree-undo", ja: true);
            Assert.Equal("undo-endgueltig", w.CodeTreeAsk("ca"));
            var nein2 = await PlatteE2E.Nein(w, m, "ca-tree-undo-nuke-yes", "eine Datei im Projekt endgültig löschen", proj);
            Assert.Contains($"betrifft: „{Path.Combine("src", "main (2).py")}“ im Projekt „projekt“ – ohne Papierkorb", nein2.Karte);
            Assert.DoesNotContain($"„{Path.Combine("src", "main.py")}“", nein2.Karte);
            await PlatteE2E.Ja(w, m, "ca-tree-undo-nuke-yes", "main (2).py");
            Assert.False(File.Exists(Path.Combine(proj, "src", "main (2).py"))); Assert.Equal("ALT\n", File.ReadAllText(Path.Combine(proj, "src", "main.py")));
        }
        finally { PlatteE2E.End(); w.CodeTreeFiles.RecycleBinCheck = null; w.Close(); }
    }

    // ---------- Fotos ----------

    static void Png(string file, SkiaSharp.SKColor c, DateTime when)
    {
        using var bmp = new SkiaSharp.SKBitmap(64, 48); using (var cv = new SkiaSharp.SKCanvas(bmp)) cv.Clear(c);
        using (var fs = File.Create(file)) bmp.Encode(fs, SkiaSharp.SKEncodedImageFormat.Png, 90);
        File.SetLastWriteTime(file, when);
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Fotoalbum: doppelte Fotos „Ja, verschieben“ – Karte nennt Anzahl und Pfad der Kopie; Nein: Fotos byte-gleich, nichts im Papierkorb; Ja: nur die Kopie")]
    public async Task Fotoalbum_dups_yes()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        var dir = Path.Combine(root, "Fotos"); Directory.CreateDirectory(Path.Combine(dir, "Kopien"));
        Png(Path.Combine(dir, "rot.png"), SkiaSharp.SKColors.IndianRed, new DateTime(2026, 10, 20)); Png(Path.Combine(dir, "blau.png"), SkiaSharp.SKColors.SteelBlue, new DateTime(2026, 10, 2));
        var kopie = Path.Combine(dir, "Kopien", "rot.png"); File.Copy(Path.Combine(dir, "rot.png"), kopie); File.SetLastWriteTime(kopie, new DateTime(2026, 9, 1));
        var trashed = new List<string>(); w.TrashOverride = trashed.Add; // ERSETZT: der Windows-Papierkorb (Liste statt Verschieben)
        w.PhotoFoldersOverride = [dir];
        try
        {
            w.Show("medien"); Settle();
            for (var i = 0; i < 200 && w.PhotosLoaded.Count == 0; i++) { Thread.Sleep(15); Settle(); }
            Assert.Equal(3, w.PhotosLoaded.Count);
            w.Find<Button>("photo-nav-dups").Press(); Settle(); w.Find<Button>("photo-dups-find").Press(); Settle();
            var m = await PlatteE2E.Bridge(w, "medien", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(dir);
            var erst = await PlatteE2E.Klick(w, m, "photo-dups-trash", ja: false); // „… Kopien in den Papierkorb …“ öffnet nur die Rückfrage – ohne Karte
            Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten); Assert.Empty(trashed); Assert.Equal(vorher, PlatteE2E.Snap(dir));
            var nein = await PlatteE2E.Nein(w, m, "photo-dups-yes", "doppelte Fotos in den Papierkorb legen", dir);
            Assert.Contains($"betrifft: 1 Kopie(n), z. B. „{kopie}“", nein.Karte); Assert.Empty(trashed);
            w.Show("medien"); Settle();
            await PlatteE2E.Ja(w, m, "photo-dups-yes", "Kopien");
            Assert.Single(trashed);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Fotos ordnen: „Rückgängig“ – Karte nennt, wie viele Kopien wo entfernt werden und dass die Originale bleiben; Nein: Ziel und Quelle byte-gleich; Ja: Kopien weg, Originale da")]
    public async Task Fotos_ordnen_undo()
    {
        const string K = "fotos-verwalten-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var src = Path.Combine(root, "quelle"); var dst = Path.Combine(root, "ziel"); Directory.CreateDirectory(src);
        for (var i = 0; i < 3; i++) { var f = Path.Combine(src, $"p{i}.jpg"); File.WriteAllBytes(f, [(byte)i, 1, 2]); File.SetLastWriteTime(f, new DateTime(2026, 1, 5)); }
        MainWindow.FolderPickOverride = title => title.Contains("aus") ? src : dst;
        try
        {
            w.Show(K); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
            w.Find<Button>("photos-source").Press(); await Until(() => w.ProgramActive(K)!.Text("source") == src);
            w.Find<Button>("photos-target").Press(); await Until(() => w.ProgramActive(K)!.Text("target") == dst);
            var t = w.PhotosScan(w.ProgramActive(K)!); await Until(() => t.IsCompleted); w.Show(K); Settle();
            w.Find<Button>("photos-apply").Press(); Settle(); w.Find<Button>("photos-apply-yes").Press(); Settle(); // die Person sortiert ein (Kopien)
            await Until(() => Directory.Exists(dst) && Directory.EnumerateFiles(dst, "*.jpg", SearchOption.AllDirectories).Count() == 3);
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "photos-undo", "das Einsortieren der Fotos zurücknehmen", src, dst);
            Assert.Contains("betrifft: 3 Kopie(n) im Ziel (z. B. „p0.jpg“", nein.Karte); Assert.Contains($"im Ordner „{dst}", nein.Karte); Assert.Contains("die Originale bleiben", nein.Karte);
            w.Show(K); Settle();
            await PlatteE2E.Ja(w, m, "photos-undo", "die Originale bleiben");
            await Until(() => !Directory.EnumerateFiles(dst, "*.jpg", SearchOption.AllDirectories).Any());
            Assert.Empty(Directory.EnumerateFiles(dst, "*.jpg", SearchOption.AllDirectories)); Assert.Equal(3, Directory.GetFiles(src, "*.jpg").Length);
        }
        finally { PlatteE2E.End(); MainWindow.FolderPickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 Erster Klick ohne eigene Karte (Fotoalbum): „… Kopien in den Papierkorb …“ öffnet nur die Rückfrage der Seite – keine Karte, nichts geändert; die Karte kommt erst bei „Ja, verschieben“")]
    public async Task Erster_Klick_Fotoalbum_dups()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        var dir = Path.Combine(root, "Fotos"); Directory.CreateDirectory(Path.Combine(dir, "Kopien"));
        Png(Path.Combine(dir, "rot.png"), SkiaSharp.SKColors.IndianRed, new DateTime(2026, 10, 20));
        File.Copy(Path.Combine(dir, "rot.png"), Path.Combine(dir, "Kopien", "rot.png"));
        var trashed = new List<string>(); w.TrashOverride = trashed.Add;
        w.PhotoFoldersOverride = [dir];
        try
        {
            w.Show("medien"); Settle();
            for (var i = 0; i < 200 && w.PhotosLoaded.Count == 0; i++) { Thread.Sleep(15); Settle(); }
            w.Find<Button>("photo-nav-dups").Press(); Settle(); w.Find<Button>("photo-dups-find").Press(); Settle();
            var m = await PlatteE2E.Bridge(w, "medien", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(dir);
            var a = await PlatteE2E.Klick(w, m, "photo-dups-trash", ja: false);
            Assert.False(a.Failed, a.Text); Assert.Equal("", a.Karte); Assert.Empty(trashed); Assert.Equal(vorher, PlatteE2E.Snap(dir));
            Assert.NotNull(w.TryFind<Button>("photo-dups-yes")); // die Rückfrage der Seite steht
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 Erster Klick ohne eigene Karte (Programmpflege): „Endgültig löschen …“ öffnet nur die Rückfrage der Seite – keine Karte, nichts geändert; die Karte kommt erst bei „Ja, endgültig löschen“")]
    public async Task Erster_Klick_Programmpflege_purge()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var werkzeuge = Path.Combine(root, "werkzeuge"); var notiz = Path.Combine(werkzeuge, "notiz"); Directory.CreateDirectory(notiz); File.WriteAllText(Path.Combine(notiz, "notiz.exe"), "MZ-Programm");
        try
        {
            w.Show("prog-pflege"); Settle();
            w.Find<Button>("trendo-prog-open-Portable-notiz").Press(); Settle();
            w.Find<Button>("prog-detail-remove").Press(); Settle(); w.Find<Button>("prog-detail-remove-yes").Press(); Settle(); // die Person entfernt das Programm
            var m = await PlatteE2E.Bridge(w, "prog-pflege", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(werkzeuge);
            var b = await PlatteE2E.Klick(w, m, "trendo-prog-purge-0", ja: false); // eine Karte darf hier nur die einmalige Seiten-Freigabe sein
            Assert.False(b.Failed, b.Text); Assert.Equal("", b.Karte); Assert.Equal(vorher, PlatteE2E.Snap(werkzeuge));
            Assert.NotNull(w.TryFind<Button>("trendo-prog-purge-yes-0"));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Notizbuch ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Notizbuch: Seite umbenennen – Karte nennt Seite, Abschnitt und neuen Namen; Nein: Notizbuch byte-gleich; Ja: genau diese Seite heißt neu, Inhalt gleich")]
    public async Task Notizbuch_rename()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("notizbuch"); Settle();
            w.Find<TextBox>("nb-new-sec").Text = "Haushalt"; w.Find<Button>("nb-add-sec").Press(); Settle();
            w.Find<TextBox>("nb-new-page").Text = "Einkauf"; w.Find<Button>("nb-add-page").Press(); Settle();
            w.Find<TextBox>("nb-text").Text = "Milch, Brot";
            for (var i = 0; i < 10; i++) { Settle(); await Task.Delay(100); }
            Assert.Equal("Milch, Brot", w.Notizbuch.Read("Haushalt", "Einkauf"));
            var m = await PlatteE2E.Bridge(w, "notizbuch", Path.Combine(root, "bruecke"));
            Assert.False((await PlatteE2E.Feld(w, m, "nb-title", "Wocheneinkauf")).Failed);
            var nein = await PlatteE2E.Nein(w, m, "nb-rename", "eine Notizbuchseite umbenennen", w.Notizbuch.Root);
            Assert.Contains("betrifft: Seite „Einkauf“ im Abschnitt „Haushalt“ – neuer Name „Wocheneinkauf“", nein.Karte);
            Assert.Equal(["Einkauf"], w.Notizbuch.Pages("Haushalt"));
            await PlatteE2E.Ja(w, m, "nb-rename", "„Wocheneinkauf“");
            for (var i = 0; i < 5; i++) { Settle(); await Task.Delay(100); }
            Assert.Equal(["Wocheneinkauf"], w.Notizbuch.Pages("Haushalt")); Assert.Equal("Milch, Brot", w.Notizbuch.Read("Haushalt", "Wocheneinkauf"));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Programme (Wiederherstellen) ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Programme (Wiederherstellen): „Verwerfen“ der Tabellen-Sicherung nach Neustart – Karte nennt Dokument, Zeit und Datei; Nein: Sicherung byte-gleich; Ja: nur diese Sicherung weg")]
    public async Task Office_discard()
    {
        var (w, _, root) = Ui.Open();
        MainWindow? w2 = null;
        try
        {
            w.SheetNew(); w.SheetSetCell("A1", "4711");
            w.ProgramAutosaveAll(); // Takt der Hülle
            var sich = Path.Combine(root, "programme", "sicherung");
            var file = Assert.Single(Directory.GetFiles(sich, "LINK-TABELLE-*.tdoc"));
            w.Close();
            w2 = OpenOn(root); w2.Show("tabelle"); Settle();
            Assert.NotNull(w2.TryFind<Button>("office-discard-tabelle-0"));
            var m = await PlatteE2E.Bridge(w2, "tabelle", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w2, m, "office-discard-tabelle-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich);
            Assert.Contains("betrifft: die Sicherung von „", nein.Karte); Assert.Contains($"Datei „{file}“", nein.Karte);
            w2.Show("tabelle"); Settle();
            await PlatteE2E.Ja(w2, m, "office-discard-tabelle-0", Path.GetFileName(file));
            Assert.False(File.Exists(file)); Assert.Empty(w2.OfficeRecoveries("tabelle"));
        }
        finally { PlatteE2E.End(); w2?.Close(); }
    }

    // ---------- Programmpflege ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Programmpflege: entferntes Programm „Wiederherstellen“ und „Ja, endgültig löschen“ der Sicherung – Karte nennt Programm, Datum, Größe und Ordner; Nein: Werkzeugordner byte-gleich; Ja: genau das")]
    public async Task Programmpflege_restore_and_purge()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var werkzeuge = Path.Combine(root, "werkzeuge");
        var dir = Path.Combine(werkzeuge, "notiz"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "notiz.exe"), "MZ-Programm");
        void Entfernen()
        {
            w.Show("prog-pflege"); Settle();
            w.Find<Button>("trendo-prog-open-Portable-notiz").Press(); Settle();
            w.Find<Button>("prog-detail-remove").Press(); Settle(); w.Find<Button>("prog-detail-remove-yes").Press(); Settle();
            Assert.False(Directory.Exists(dir));
            w.Show("prog-pflege"); Settle();
        }
        try
        {
            Entfernen(); // die Person entfernt das Programm – es landet in der Sicherung
            var m = await PlatteE2E.Bridge(w, "prog-pflege", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "trendo-prog-restore-0", "ein Programm aus der Sicherung zurückholen", werkzeuge);
            Assert.Contains("betrifft: „notiz“ (entfernt am ", nein.Karte); Assert.Contains("zurück an seinen Platz", nein.Karte);
            w.Show("prog-pflege"); Settle();
            await PlatteE2E.Ja(w, m, "trendo-prog-restore-0", "„notiz“");
            Assert.Equal("MZ-Programm", File.ReadAllText(Path.Combine(dir, "notiz.exe")));
            Entfernen();
            var vorher = PlatteE2E.Snap(werkzeuge);
            var erst = await PlatteE2E.Klick(w, m, "trendo-prog-purge-0", ja: false); // „Endgültig löschen …“ öffnet nur die Rückfrage – ohne Karte
            Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten); Assert.Equal(vorher, PlatteE2E.Snap(werkzeuge));
            var nein2 = await PlatteE2E.Nein(w, m, "trendo-prog-purge-yes-0", "die Daten eines Programms endgültig löschen", werkzeuge);
            Assert.Contains("betrifft: die Sicherung von „notiz“ (", nein2.Karte); Assert.Contains("– ohne Papierkorb", nein2.Karte);
            w.Show("prog-pflege"); Settle();
            await PlatteE2E.Ja(w, m, "trendo-prog-purge-yes-0", "„notiz“");
            Assert.Null(w.TryFind<Button>("trendo-prog-restore-0")); Assert.False(Directory.Exists(dir));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Programmpflege: „Ungenutzte Grundprogramme entfernen“ – Karte nennt den Ordner; Nein: Laufzeitordner byte-gleich; Ja: genau dieser Ordner weg")]
    public async Task Laufzeiten_clean()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var rt = SourceApps.Runtimes.First(r => r.Id == "uv");
        var lz = Path.Combine(root, "werkzeuge", "laufzeiten"); var uv = Path.Combine(lz, $"{rt.Id}-{rt.Version}"); Directory.CreateDirectory(uv); File.WriteAllText(Path.Combine(uv, "uv.exe"), "MZ");
        var fremd = Path.Combine(lz, "eigenes"); Directory.CreateDirectory(fremd); File.WriteAllText(Path.Combine(fremd, "x.txt"), "bleibt");
        try
        {
            w.Show("components"); Settle();
            var m = await PlatteE2E.Bridge(w, "components", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "btn-src-runtimes-clean", "nicht mehr gebrauchte Laufzeiten löschen", lz);
            Assert.Contains($"betrifft: den Ordner „{uv}“ – kein Programm nutzt sie noch", nein.Karte);
            w.Show("components"); Settle();
            await PlatteE2E.Ja(w, m, "btn-src-runtimes-clean", uv);
            Assert.False(Directory.Exists(uv)); Assert.True(File.Exists(Path.Combine(fremd, "x.txt")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Sicherung ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Sicherung: „Ja, wiederherstellen“ – Karte nennt die Sicherung (Datum, Datei) und was ersetzt wird; Nein: heutige Datei byte-gleich; Ja: Stand der Sicherung")]
    public async Task Sicherung_restore()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var notiz = Path.Combine(root, "notiz.txt");
        try
        {
            File.WriteAllText(notiz, "v1");
            w.Show("sicherung"); Settle();
            w.Find<Button>("btn-backup-now").Press(); Settle(); // die Person sichert
            File.WriteAllText(notiz, "v2");
            w.Find<Button>("backup-restore-0").Press(); Settle(); // und öffnet die Rückfrage
            var m = await PlatteE2E.Bridge(w, "sicherung", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "backup-restore-yes-0", "eine Sicherung zurückspielen", notiz);
            Assert.Contains("betrifft: die Sicherung vom ", nein.Karte); Assert.Contains(".zip“): Ersetzt ", nein.Karte); Assert.Contains("Der aktuelle Stand wird vorher gesichert.", nein.Karte);
            Assert.Equal("v2", File.ReadAllText(notiz));
            w.Show("sicherung"); Settle();
            await PlatteE2E.Ja(w, m, "backup-restore-yes-0", "Ersetzt ");
            Assert.Equal("v1", File.ReadAllText(notiz));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Stimmen ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Stimmen (Cover-Werkstatt): „Meine Stimme löschen“ – Karte nennt Anzahl der Aufnahmen und den Ordner; Nein: Stimmenordner byte-gleich; Ja: Aufnahmen und gelernte Stimme weg")]
    public async Task Eigene_stimme_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("musik-studio"); Settle();
            w.MicRecordOverride = sec => { var f = Path.Combine(root, Guid.NewGuid().ToString("N") + ".wav"); File.WriteAllBytes(f, [1]); return Task.FromResult<string?>(f); }; // ERSETZT: das Mikrofon
            w.OwnConsent = true;
            for (var i = 0; i < 3; i++) Assert.True(await w.MsOwnVoiceRecord());
            var own = Path.Combine(w.Core.DataRoot, "stimme-eigen"); Assert.True(Directory.Exists(own));
            w.Show("musik-studio"); Settle();
            w.Find<Expander>("cw-box").IsExpanded = true; Settle(); // die Person klappt die Cover-Werkstatt auf
            var m = await PlatteE2E.Bridge(w, "musik-studio", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "ov-delete", "deine aufgenommene Stimme löschen", own);
            Assert.Contains($"betrifft: deine 3 Aufnahme(n) und die gelernte Stimme im Ordner „{own}“", nein.Karte);
            Assert.Equal(3, w.OwnTakeCount);
            await PlatteE2E.Ja(w, m, "ov-delete", "3 Aufnahme(n)");
            Assert.Equal(0, w.OwnTakeCount); Assert.False(Directory.Exists(own));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Trendo Musik ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Trendo Musik: „⋯“ › Löschen eines Lieds – Karte nennt Titel und Datei; Nein: Bibliothek byte-gleich; Ja: Lied weg; Rechtsklick-Menü der Liste ist für Claude nicht erreichbar")]
    public async Task Musik_menu_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var log = new List<string>();
        MainWindow.SongRecycleOverride = p => { log.Add(p); File.Delete(p); }; // ERSETZT: der Windows-Papierkorb
        try
        {
            var f = Path.Combine(root, "lieder", "herbst.mp3"); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, "ID3-Herbst"u8.ToArray());
            var song = new SongLibrary(root).Add(new MusicSong { Title = "Herbst", Style = "pop", Lyrics = "x", Seconds = 30, File = f });
            w.MusicStudioProMode(true); w.Show("musik-studio"); for (var i = 0; i < 8; i++) { Settle(); await Task.Delay(10); }
            var m = await PlatteE2E.Bridge(w, "musik-studio", Path.Combine(root, "bruecke"));
            NichtErreichbar(PlatteE2E.Snap(Path.GetDirectoryName(f)!), await PlatteE2E.Klick(w, m, "ms-ctx-0-delete", ja: true), Path.GetDirectoryName(f)!);
            var nein = await PlatteE2E.Nein(w, m, "ms-menu-0-delete", "ein Lied in den Papierkorb legen", Path.GetDirectoryName(f)!);
            Assert.Contains($"betrifft: das Lied „Herbst“, Datei „{f}“", nein.Karte); Assert.NotNull(w.Songs.Get(song.Id));
            await PlatteE2E.Ja(w, m, "ms-menu-0-delete", "„Herbst“");
            Assert.Null(w.Songs.Get(song.Id)); Assert.Equal([f], log);
        }
        finally { PlatteE2E.End(); MainWindow.SongRecycleOverride = null; w.Close(); }
    }

    // ---------- Webdesign ----------

    const string WebStart = """{"root":{"props":{"title":"Start","description":"Kurz"}},"content":[{"type":"Text","props":{"id":"t","text":"Willkommen","align":"left"}}],"zones":{}}""";

    [AvaloniaFact(DisplayName = "T-0815 E2E Webdesign: KI-Übersetzungsvorschlag „Verwerfen“ – Karte nennt Seite, Sprache und Ordner; Nein: Projekt byte-gleich; Ja: nur der Vorschlag weg, die Seite bleibt")]
    public async Task Webdesign_uebersetzung_weg()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir;
            w.WebDesignAddLanguage("en"); Settle();
            Assert.Null(WebDesignI18n.SaveProposal(dir, WebDesignSite.Index, "en", new Dictionary<string, string> { ["t"] = "Welcome" })); // wie der KI-Vorschlag
            w.Show("dev"); Settle();
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "web-uebersetzung-weg-0-0", "einen Übersetzungsvorschlag löschen", dir);
            Assert.Contains("betrifft: den KI-Vorschlag (1 Text(e)) für die Seite „", nein.Karte); Assert.Contains("(en) im Ordner „", nein.Karte); Assert.Contains("die Seite selbst bleibt", nein.Karte);
            Assert.NotNull(WebDesignI18n.Proposal(dir, WebDesignSite.Index, "en"));
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-uebersetzung-weg-0-0", "(en)");
            Assert.Null(WebDesignI18n.Proposal(dir, WebDesignSite.Index, "en"));
            Assert.Contains("en", WebDesignSite.Load(dir).Sprachen);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Webdesign: Mod „Entfernen“ – Karte nennt Mod, Version und Ordner; Nein: Projekt byte-gleich; Ja: genau dieser Mod-Ordner weg")]
    public async Task Webdesign_mod_weg()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir;
            var mod = Path.Combine(root, "mod-quelle"); Directory.CreateDirectory(Path.Combine(mod, "skills"));
            File.WriteAllText(Path.Combine(mod, WebDesignMods.ManifestName), """{"id":"baeckerei.bausteine","name":"Bäckerei-Bausteine","version":"1.0.0","beschreibung":"Vorlagen und Abläufe für Bäckereien.","lizenz":"MIT","autor":"Beispiel","rechte":["skills"]}""");
            File.WriteAllText(Path.Combine(mod, "skills", "brot.md"), "Brotsorten werden mit Mehltyp angegeben.");
            w.WebDesignModCheck(mod); w.WebDesignModInstall(true); Settle(); // die Person prüft und installiert
            Assert.True(Directory.Exists(Path.Combine(dir, "mods", "baeckerei.bausteine")), w.WebDesignModNote);
            w.Show("dev"); Settle();
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "web-mod-weg-0", "eine Mod aus der Website entfernen", dir);
            Assert.Contains("betrifft: die Mod „Bäckerei-Bausteine“ 1.0.0 (Ordner „mods/baeckerei.bausteine“ im Projekt)", nein.Karte);
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-mod-weg-0", "„Bäckerei-Bausteine“");
            Assert.False(Directory.Exists(Path.Combine(dir, "mods", "baeckerei.bausteine")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 E2E Webdesign: Supabase „Trennen“ (nur die Anbindungsdatei im Projekt, kein Netz) – Karte nennt Adresse und Datei; Nein: Projekt byte-gleich; Ja: Anbindung weg")]
    public async Task Webdesign_supabase_trennen()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.WebDesignMessage("{\"art\":\"speichern\",\"daten\":" + WebStart + "}"); Settle();
            var dir = w.WebDesignDir;
            w.WebDesignSupabaseSave("https://meinprojekt.supabase.co", "sb_publishable_abcdefghijklmnopqrstuvwxyz123456"); // öffentlicher Schlüssel, Beispielwert
            Assert.NotNull(WebDesignData.Load(dir));
            w.Show("dev"); Settle();
            var m = await PlatteE2E.Bridge(w, "dev", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "web-supabase-trennen", "die Datenbank-Anbindung aus der Website entfernen", dir);
            Assert.Contains($"betrifft: die Anbindung an „https://meinprojekt.supabase.co“ (Datei „{WebDesignData.FileName}“ im Projekt) – die Daten in deinem Supabase-Projekt selbst bleiben unberührt", nein.Karte);
            w.Show("dev"); Settle();
            await PlatteE2E.Ja(w, m, "web-supabase-trennen", "meinprojekt.supabase.co");
            Assert.Null(WebDesignData.Load(dir));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    // ---------- Spiele (freies Portieren) ----------

    [AvaloniaFact(DisplayName = "T-0815 E2E Spiele: „Ja, entfernen“ alter Trendo-Dateien in PS2Recomp – Karte nennt Ordner und Datei; Nein: PS2Recomp-Ordner byte-gleich; Ja: nur Trendos eigene Datei weg")]
    public async Task Spiele_fp_clean()
    {
        const string K = "konsole-programm";
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1500;
        w.Show(K); Settle(); RealClick(w, w.Find<Button>("prog-tpl-neu")); Settle();
        var d = w.ProgramActive(K)!;
        var lic = Path.Combine(root, "LICENSE"); File.WriteAllText(lic, "MIT License\n\nPermission is hereby granted, free of charge, to any person obtaining a copy\nof this software and associated documentation files (the \"Software\"), to deal\nin the Software without restriction, including without limitation the rights\nto use, copy, modify, merge, publish, distribute, sublicense, and/or sell\ncopies of the Software ...\n");
        var elf = Path.Combine(root, "cubes_demo.elf"); var b = new byte[64]; b[0] = 0x7F; b[1] = (byte)'E'; b[2] = (byte)'L'; b[3] = (byte)'F'; b[4] = 1; b[5] = 1; b[18] = 8; File.WriteAllBytes(elf, b);
        var recomp = Path.Combine(root, "ps2recomp"); Directory.CreateDirectory(Path.Combine(recomp, "ps2xRuntime")); File.WriteAllText(Path.Combine(recomp, "CMakeLists.txt"), "project(x)");
        w.PickOverride = r => Task.FromResult<string[]?>(r.Field == "fp-license" ? [lic] : [elf]);
        MainWindow.FolderPickOverride = _ => recomp;
        // ERSETZT: Compiler und PS2Recomp (der Lauf legt die Dateien so ab wie die echten Programme)
        w.FreePortProbeOverride = new(n => n == "cmake" ? "cmake.exe" : null, () => "cl.exe", 4096);
        w.FreePortRunnerOverride = (exe, args, cwd, onLine, ct, timeout) =>
        {
            var a = args.ToList();
            if (exe == "cmake.exe" && a[0] == "--build") { var rel = Path.Combine(a[1], "Release"); Directory.CreateDirectory(rel); File.WriteAllText(Path.Combine(rel, a.Contains("--target") ? "ps2EntryRunner.exe" : "ps2recomp.exe"), "MZ"); }
            if (Path.GetFileName(exe) == "ps2recomp.exe") { var outDir = Path.Combine(cwd, "ausgabe"); File.WriteAllText(Path.Combine(outDir, "game.cpp"), "//"); File.WriteAllText(Path.Combine(outDir, "game.h"), "//"); }
            return Task.FromResult(new Trendo.Core.Cli.Result(0, "", ""));
        };
        try
        {
            Tap(w, "con-step-frei");
            Tap(w, "fp-title-eigen"); await Until(() => d.Text("fp_title") == "eigen");
            Tap(w, "fp-pick-license"); await Until(() => d.Text("fp_license") == lic);
            Tap(w, "fp-pick-elf"); await Until(() => d.Text("fp_elf") == elf);
            Tap(w, "fp-pick-recomp"); await Until(() => d.Text("fp_recomp") == recomp);
            w.Show(K); Settle();
            w.Find<CheckBox>("fp-rights").IsChecked = true; await Until(() => d.Text("fp_rights") == Trendo.Core.ConsolePort.FreePort.Sha256(elf)); Settle();
            Tap(w, "fp-start");
            await Until(() => w.FreePortLast is not null && !w.FreePortBusy, 30);
            Assert.Equal("fertig", w.FreePortLast!.Status);
            var rt = Path.Combine(recomp, "ps2xRuntime");
            var own = Path.Combine(rt, "src", "runner", "game.cpp"); Assert.True(File.Exists(own));
            var foreign = Path.Combine(rt, "src", "runner", "main.cpp"); File.WriteAllText(foreign, "// PS2Recomp");
            w.Show(K); Settle();
            Tap(w, "fp-clean"); // die Person öffnet die Rückfrage
            var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "fp-clean-yes", "alte Spiel-Fassungen löschen", recomp);
            Assert.Contains($"im PS2Recomp-Ordner „{rt}“, z. B. „", nein.Karte); Assert.Contains("game.cpp“ – Dateien von PS2Recomp selbst bleiben", nein.Karte);
            await PlatteE2E.Ja(w, m, "fp-clean-yes", "game.cpp");
            Assert.False(File.Exists(own)); Assert.True(File.Exists(foreign));
        }
        finally { PlatteE2E.End(); MainWindow.FolderPickOverride = null; w.Close(); }
    }

    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, w.Find<Button>(name)); Settle(); }

    // ---------- Korrekturrunde K1 ----------

    static T Get<T>(MainWindow w, string name) where T : Control { Settle(); return w.GetVisualDescendants().OfType<T>().Last(c => c.Name == name && c.IsEffectivelyVisible && c.Bounds.Width > 0); }
    static void Type(MainWindow w, string name, string text) { var tb = Get<TextBox>(w, name); tb.BringIntoView(); Settle(); RealClick(w, Get<TextBox>(w, name)); tb = Get<TextBox>(w, name); tb.Focus(); tb.CaretIndex = tb.Text?.Length ?? 0; Settle(); foreach (var ch in text) { w.KeyTextInput(ch.ToString()); Settle(); } }
    static string Sicherung(string root, string studio) => Assert.Single(Directory.GetFiles(Path.Combine(root, "programme", "sicherung"), studio + "-*.tdoc"));

    /// <summary>Neues Fenster auf demselben Datenordner wie nach einem Neustart (Stufe „Erweitert“ wie in T-0711).</summary>
    static MainWindow Neustart(string root)
    {
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, Isolated: true), new Probe("browser"));
        w.ProgramSetLevel(UserLevel.Erweitert); w.FreigabeConfirm = _ => Task.FromResult(true); w.Width = 1600; w.Height = 1100; w.Show(); Settle(); return w;
    }

    [AvaloniaFact(DisplayName = "T-0815 K1 E2E Verwerfen im Brief-Assistenten („letter-discard-…“): Karte nennt den Brief und die Sicherungsdatei; Nein: Sicherung byte-gleich; Ja: genau diese Datei weg")]
    public async Task Verwerfen_brief()
    {
        MainWindow.LinkTypingDelay = TimeSpan.FromMilliseconds(300);
        var (w, _, root) = Ui.Open(); MainWindow? w2 = null;
        try
        {
            w.Show("brief"); Settle(); Tap(w, "letter-wiz-tab-3");
            Type(w, "letter-subject", "Widerspruch"); Type(w, "letter-body", "Gegen den Bescheid lege ich Widerspruch ein.");
            w.ProgramAutosaveAll();
            var sich = Path.Combine(root, "programme", "sicherung"); var file = Sicherung(root, "STUDIO-LETTER-01");
            w.Close();
            w2 = OpenOn(root); w2.Show("brief"); Settle(); Assert.True(Get<Button>(w2, "letter-discard-0").IsVisible);
            var m = await PlatteE2E.Bridge(w2, "brief", Path.Combine(root, "bruecke"));
            Assert.False(w2.GetLogicalDescendants().OfType<ScrollViewer>().First(s => s.Name == "letter-form-scroll").IsVisible); // neben dem Claude-Bereich ist die Seite schmal und zeigt die Vorschau …
            Assert.False((await PlatteE2E.Klick(w2, m, "letter-preview-toggle", ja: true)).Failed); // … Claude schaltet erst auf „Schreiben“ (keine Plattenwirkung, keine Karte)
            var nein = await PlatteE2E.Nein(w2, m, "letter-discard-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich);
            Assert.Contains("betrifft: die Sicherung des Briefs „Widerspruch“", nein.Karte); Assert.Contains($"Datei „{file}“", nein.Karte);
            w2.Show("brief"); Settle();
            await PlatteE2E.Ja(w2, m, "letter-discard-0", Path.GetFileName(file));
            Assert.False(File.Exists(file)); Assert.Null(w2.TryFind<Border>("letter-recovery"));
        }
        finally { PlatteE2E.End(); MainWindow.LinkTypingDelay = TimeSpan.FromSeconds(1); if (w.IsVisible) w.Close(); w2?.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 K1 E2E Verwerfen in der Programm-Hülle nach einem Absturz („prog-discard-…“): Karte nennt Dokument und Sicherungsdatei; Nein: byte-gleich; Ja: genau diese Datei weg")]
    public async Task Verwerfen_programm()
    {
        const string K = "mode-programm";
        var (w, _, root) = Ui.Open(); MainWindow? w2 = null;
        try
        {
            w.Show(K); Settle(); w.Find<Button>("prog-tpl-rock").Press(); Settle(); w.Find<Button>("prog-cmd-piece-add").Press(); Settle();
            w.ProgramAutosaveAll();
            var sich = Path.Combine(root, "programme", "sicherung"); var file = Assert.Single(Directory.GetFiles(sich, "*.tdoc"));
            w.ProgLocks.Abandon(); // Absturz: Sperren bleiben liegen, nichts gespeichert
            w2 = OpenOn(root); w2.Show(K); Settle();
            var m = await PlatteE2E.Bridge(w2, K, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w2, m, "prog-discard-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich);
            Assert.Contains("betrifft: die Sicherung von „", nein.Karte); Assert.Contains($"Datei „{file}“", nein.Karte);
            w2.Show(K); Settle();
            await PlatteE2E.Ja(w2, m, "prog-discard-0", Path.GetFileName(file));
            Assert.False(File.Exists(file));
        }
        finally { PlatteE2E.End(); w2?.Close(); }
    }

    const string WebPlan = """{"aktionen":[{"aktion":"seite_anlegen","titel":"Café Muster","beschreibung":"Guter Kaffee"},{"aktion":"baustein_einfuegen","typ":"Text","id":"t1","props":{"text":"Unsere Bohnen"}}]}""";

    [AvaloniaFact(DisplayName = "T-0815 K1 E2E Verwerfen im Web Design Studio („wd-discard-…“): Karte nennt den Entwurf und die Sicherungsdatei; Nein: byte-gleich; Ja: genau diese Datei weg, die Seite bleibt")]
    public async Task Verwerfen_webdesign()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; MainWindow? w2 = null;
        try
        {
            MainWindow.WebDesignKiOverride = (_, _) => Task.FromResult(WebPlan);
            w.Show("dev"); Settle();
            await w.WebDesignAiRun("Seite"); Settle(); w.WebDesignAccept(); Settle();
            var pageFile = Path.Combine(w.WebDesignDir, WebDesign.PageFile); var before = File.ReadAllText(pageFile);
            w.WebDesignMessage("{\"art\":\"entwurf\",\"daten\":" + before.Replace("Unsere Bohnen", "Frisch gemahlen") + "}"); Settle(); // ungespeicherte Änderung im Editor
            w.ProgramAutosaveAll();
            var sich = Path.Combine(root, "programme", "sicherung"); var file = Sicherung(root, "LINK-WEBDESIGN");
            w.Close();
            w2 = Neustart(root); w2.Show("dev"); Settle();
            var m = await PlatteE2E.Bridge(w2, "dev", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w2, m, "wd-discard-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich, pageFile);
            Assert.Contains("betrifft: die Sicherung von „", nein.Karte); Assert.Contains($"Datei „{file}“", nein.Karte);
            w2.Show("dev"); Settle();
            await PlatteE2E.Ja(w2, m, "wd-discard-0", Path.GetFileName(file));
            Assert.False(File.Exists(file)); Assert.Equal(before, File.ReadAllText(pageFile));
        }
        finally { PlatteE2E.End(); MainWindow.WebDesignKiOverride = null; if (w.IsVisible) w.Close(); w2?.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 K1 E2E Verwerfen der angeschlossenen Programme (LinkSlot „ed-discard-…“, Editor; alle LinkSlots teilen denselben Kartenbau) und von Office-Text („office-discard-text-…“): Karte nennt Titel und Datei; Nein: byte-gleich; Ja: genau diese Datei weg")]
    public async Task Verwerfen_editor_und_text()
    {
        MainWindow.LinkTypingDelay = TimeSpan.FromMilliseconds(300);
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; MainWindow? w2 = null;
        try
        {
            w.Show("editor"); Settle(); Type(w, "ed-text", "Milch und Brot");
            w.TextNew(); w.TextDocument.Blocks[0] = new Trendo.Core.Office.Para("Ungespeicherter Entwurf"); w.TextSelect(0, 0, 14); w.Show("text"); Settle(); w.TextToggle(Trendo.Core.Office.Fmt.Bold);
            w.ProgramAutosaveAll();
            var sich = Path.Combine(root, "programme", "sicherung"); var ed = Sicherung(root, "LINK-EDITOR"); var text = Sicherung(root, "LINK-TEXT");
            w.Close();
            w2 = Neustart(root); w2.Show("editor"); Settle();
            var m = await PlatteE2E.Bridge(w2, "editor", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w2, m, "ed-discard-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich);
            Assert.Contains("betrifft: die Sicherung von „", nein.Karte); Assert.Contains($"Datei „{ed}“", nein.Karte);
            w2.Show("editor"); Settle();
            await PlatteE2E.Ja(w2, m, "ed-discard-0", Path.GetFileName(ed));
            Assert.False(File.Exists(ed)); Assert.True(File.Exists(text));
            PlatteE2E.End();
            w2.Show("text"); Settle();
            var m2 = await PlatteE2E.Bridge(w2, "text", Path.Combine(root, "bruecke2"));
            var nein2 = await PlatteE2E.Nein(w2, m2, "office-discard-text-0", "eine ungespeicherte Fassung verwerfen (löschen)", sich);
            Assert.Contains("betrifft: die Sicherung von „", nein2.Karte); Assert.Contains($"Datei „{text}“", nein2.Karte);
            w2.Show("text"); Settle();
            await PlatteE2E.Ja(w2, m2, "office-discard-text-0", Path.GetFileName(text));
            Assert.False(File.Exists(text));
        }
        finally { PlatteE2E.End(); MainWindow.LinkTypingDelay = TimeSpan.FromSeconds(1); if (w.IsVisible) w.Close(); w2?.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 K1 (L3): „Rückgängig“ in Downloads aufräumen nimmt nur das Einsortieren zurück – nie ein Umbenennen aus Alltag › Dateien; das Umbenennen bleibt mit seinem eigenen Rückgängig zurücknehmbar")]
    public async Task Downloads_undo_nimmt_kein_umbenennen_zurueck()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dl = Path.Combine(w.Files.Home, "Downloads-Test"); Directory.CreateDirectory(dl);
            File.WriteAllText(Path.Combine(dl, "brief.pdf"), "%PDF"); File.WriteAllBytes(Path.Combine(dl, "foto.jpg"), [0xFF, 0xD8, 1]);
            var ur = Path.Combine(w.Files.Home, "urlaub"); Directory.CreateDirectory(ur); File.WriteAllText(Path.Combine(ur, "a.jpg"), "a");
            w.Show("netz-laden"); Settle();
            w.Find<TextBox>("dlsort-folder").Text = dl; w.Find<Button>("dlsort-apply").Press(); Settle(); // die Person sortiert die Downloads …
            w.Show("alltag-dateien"); Settle();
            w.Find<TextBox>("ren-folder").Text = ur; w.Find<TextBox>("ren-pattern").Text = "Urlaub_{n:000}"; w.Find<Button>("ren-apply").Press(); Settle(); // … und benennt danach Fotos um
            Assert.True(File.Exists(Path.Combine(ur, "Urlaub_001.jpg"))); Assert.False(File.Exists(Path.Combine(dl, "brief.pdf")));
            w.Show("netz-laden"); Settle();
            var m = await PlatteE2E.Bridge(w, "netz-laden", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "dlsort-undo", "das Einsortieren der Downloads zurücknehmen", ur, dl);
            Assert.Contains($"betrifft: 2 Datei(en) im Ordner „{dl}“", nein.Karte); Assert.DoesNotContain("Urlaub_001.jpg", nein.Karte);
            w.Show("netz-laden"); Settle();
            await PlatteE2E.Ja(w, m, "dlsort-undo", "wird wieder „brief.pdf“");
            Assert.True(File.Exists(Path.Combine(dl, "brief.pdf"))); Assert.True(File.Exists(Path.Combine(dl, "foto.jpg")));
            Assert.True(File.Exists(Path.Combine(ur, "Urlaub_001.jpg"))); Assert.False(File.Exists(Path.Combine(ur, "a.jpg"))); // das Umbenennen bleibt
            // das eigene „Rückgängig“ von Alltag › Dateien gibt es noch und nimmt genau das Umbenennen zurück
            w.Show("alltag-dateien"); Settle();
            await PlatteE2E.Ja(w, m, "ren-undo", "„Urlaub_001.jpg“ wird wieder „a.jpg“");
            Assert.True(File.Exists(Path.Combine(ur, "a.jpg"))); Assert.True(File.Exists(Path.Combine(dl, "brief.pdf")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0815 K1 (L4) E2E „Ersetzen“ beim Entpacken: Karte nennt die vorhandenen Dateien relativ zum Zielordner (Trenner wie im System) und den Ordner genau einmal; Nein: byte-gleich; Ja: genau diese Dateien ersetzt")]
    public async Task Alltag_zip_unpack_replace()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var home = w.Files.Home; var zip = Path.Combine(home, "steuer.zip"); var dest = Path.Combine(home, "steuer");
            using (var z = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                using (var s = new StreamWriter(z.CreateEntry("beleg.txt").Open())) s.Write("aus dem Archiv");
                using (var s = new StreamWriter(z.CreateEntry("belege/mai.txt").Open())) s.Write("Mai aus dem Archiv");
            }
            Directory.CreateDirectory(Path.Combine(dest, "belege"));
            File.WriteAllText(Path.Combine(dest, "beleg.txt"), "vorhanden"); File.WriteAllText(Path.Combine(dest, "belege", "mai.txt"), "Mai vorhanden");
            var m = await PlatteE2E.Bridge(w, "alltag-dateien", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("zip-file").Text = zip; w.Find<Button>("zip-unpack").Press(); Settle(); // die Person entpackt – Trendo fragt, was passieren soll
            Assert.NotNull(w.TryFind<Button>("zip-conflict-replace"));
            var nein = await PlatteE2E.Nein(w, m, "zip-conflict-replace", "vorhandene Dateien beim Entpacken bzw. Packen ersetzen", home);
            Assert.Contains($"betrifft: 2 vorhandene Dateien „beleg.txt“, „{Path.Combine("belege", "mai.txt")}“ im Ordner „{dest}“ – sie werden ersetzt", nein.Karte);
            Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(nein.Karte, System.Text.RegularExpressions.Regex.Escape(dest)).Count); // Ordner genau einmal
            await PlatteE2E.Ja(w, m, "zip-conflict-replace", "„beleg.txt“");
            Assert.Equal("aus dem Archiv", File.ReadAllText(Path.Combine(dest, "beleg.txt"))); Assert.Equal("Mai aus dem Archiv", File.ReadAllText(Path.Combine(dest, "belege", "mai.txt")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }
}
