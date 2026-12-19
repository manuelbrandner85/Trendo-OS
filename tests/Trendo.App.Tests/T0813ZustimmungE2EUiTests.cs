using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Punkt 3: Zustimmung Ende-zu-Ende je Bereich über den echten Claude-Weg (MCP-Brücke → Zustimmungskarte im Claude-Bereich → Antwort der Person
/// auf der Karte). „Nein“ → Dateien byte-gleich (<see cref="PlatteE2E.Snap"/>, SHA-256) und Karte weg; „Ja“ → genau die angekündigte Änderung; die Karte
/// nennt Wirkung und Ziel in Alltagswörtern. Welche Bereiche so geprüft sind, steht in der Tabelle des Kern-Wächters <c>T0813ZustimmungAbdeckung</c>.
/// Ersetzt bleibt Claude selbst (Brücke direkt im Test) und – wo genannt – der Windows-Papierkorb (Ersatz verschiebt die Datei echt in einen Testordner).</summary>
[Collection("Claude")]
public class T0813ZustimmungE2E_Ui
{
    static Action<string> Papierkorb(string root, List<string> log)
    {
        var bin = Path.Combine(root, "test-papierkorb"); Directory.CreateDirectory(bin);
        return p =>
        {
            log.Add(p); var to = Path.Combine(bin, Path.GetFileName(Path.TrimEndingDirectorySeparator(p)));
            // T-0833: kurz auf die Freigabe warten, höchstens 10 s. Die Ursache des Wacklers „Lied löschen“ war ein offener Zugriff im Produkt
            // (MP3-Leser bei kaputter Datei, T-0833b behoben, T0833bMp3SperreTests) – das Warten deckt nur noch fremde kurze Zugriffe ab.
            var bis = DateTime.UtcNow.AddSeconds(10);
            while (true)
            {
                try { if (Directory.Exists(p)) Directory.Move(p, to); else File.Move(p, to, overwrite: true); return; }
                catch (IOException) when (DateTime.UtcNow < bis && (File.Exists(p) || Directory.Exists(p))) { Thread.Sleep(50); }
            }
        };
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Sicherung: „Ja, zurückholen“ einer Einzeldatei – Nein: heutige Fassung byte-gleich; Ja: Fassung aus der Sicherung; Karte nennt die Datei")]
    public async Task Sicherung_backup_one()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var file = Path.Combine(root, "notiz.txt"); File.WriteAllText(file, "erste Fassung");
            w.Show("sicherung"); Settle();
            RealClick(w, V<Button>(w, "btn-backup-now")); Settle();
            File.WriteAllText(file, "heute geändert");
            w.Show("sicherung"); Settle();
            RealClick(w, V<Button>(w, "backup-file-0")); Settle();
            var m = await PlatteE2E.Bridge(w, "sicherung", Path.Combine(root, "bruecke"));
            Assert.False((await PlatteE2E.Klick(w, m, "backup-one", ja: false)).Failed); // öffnet nur die Rückfrage der Seite
            var nein = await PlatteE2E.Nein(w, m, "backup-one-yes", "aus der Sicherung zurückholen", file);
            Assert.Contains("notiz.txt", nein.Karte);
            Assert.Equal("heute geändert", File.ReadAllText(file));
            w.Show("sicherung"); Settle();
            await PlatteE2E.Ja(w, m, "backup-one-yes", "notiz.txt");
            Assert.Equal("erste Fassung", File.ReadAllText(file));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Speicherplatz: „In den Papierkorb“ eines Ordners – Nein: Ordner byte-gleich; Ja: genau dieser Ordner im Papierkorb; Karte nennt den Pfad (Windows-Papierkorb ersetzt)")]
    public async Task Speicherplatz_disk_trash()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            var dir = Path.Combine(root, "platte"); Directory.CreateDirectory(Path.Combine(dir, "Fotos")); Directory.CreateDirectory(Path.Combine(dir, "Alt"));
            File.WriteAllBytes(Path.Combine(dir, "Fotos", "bild.jpg"), new byte[40_000]); File.WriteAllBytes(Path.Combine(dir, "Alt", "backup.zip"), new byte[30_000]);
            var log = new List<string>(); w.TrashOverride = Papierkorb(root, log);
            await w.DiskScanAsync(dir); w.Show("ressourcen"); Settle();
            w.DiskSelect(w.DiskAt!.Children.First(c => c.Name == "Alt")); Settle();
            var m = await PlatteE2E.Bridge(w, "ressourcen", Path.Combine(root, "bruecke"));
            var vor = await PlatteE2E.Klick(w, m, "disk-trash", ja: false); // T-0814 (Rest b): öffnet nur die Rückfrage der Seite – keine eigene Karte (früher zwei Rückfragen)
            Assert.False(vor.Failed); Assert.Empty(vor.Karten);
            var nein = await PlatteE2E.Nein(w, m, "disk-trash-yes", "in den Papierkorb legen", dir);
            Assert.Contains(Path.Combine(dir, "Alt"), nein.Karte);
            Assert.Empty(log);
            await PlatteE2E.Ja(w, m, "disk-trash-yes", "Alt");
            Assert.Equal([Path.Combine(dir, "Alt")], log); Assert.False(Directory.Exists(Path.Combine(dir, "Alt"))); Assert.True(File.Exists(Path.Combine(dir, "Fotos", "bild.jpg")));
        }
        finally { PlatteE2E.End(); w.TrashOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Fotoalbum: Foto in den Papierkorb – Nein: alle Fotos byte-gleich; Ja: genau das geöffnete Foto weg; Karte nennt den Dateinamen (Windows-Papierkorb ersetzt)")]
    public async Task Fotoalbum_photo_trash()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            var dir = Path.Combine(root, "Fotos"); Directory.CreateDirectory(dir);
            foreach (var (n, c) in new[] { ("rot.png", SkiaSharp.SKColors.IndianRed), ("blau.png", SkiaSharp.SKColors.SteelBlue) })
            {
                using var bmp = new SkiaSharp.SKBitmap(64, 48); using (var cv = new SkiaSharp.SKCanvas(bmp)) cv.Clear(c);
                using var fs = File.Create(Path.Combine(dir, n)); bmp.Encode(fs, SkiaSharp.SKEncodedImageFormat.Png, 90);
            }
            var log = new List<string>(); w.TrashOverride = Papierkorb(root, log);
            w.PhotoFoldersOverride = [dir];
            w.Show("medien"); Settle();
            for (var i = 0; i < 200 && w.PhotosLoaded.Count == 0; i++) { Thread.Sleep(15); Settle(); }
            w.PhotoOpenForPreview(w.PhotosLoaded[0].Path); w.Show("medien"); Settle();
            var open = w.PhotoOpen!;
            var m = await PlatteE2E.Bridge(w, "medien", Path.Combine(root, "bruecke"));
            var vor = await PlatteE2E.Klick(w, m, "photo-trash", ja: false); // T-0814 (Rest b): öffnet nur die Rückfrage der Seite – keine eigene Karte (früher zwei Rückfragen)
            Assert.False(vor.Failed); Assert.Empty(vor.Karten);
            var nein = await PlatteE2E.Nein(w, m, "photo-trash-yes", "ein Foto in den Papierkorb legen", dir);
            Assert.Contains(Path.GetFileName(open), nein.Karte);
            await PlatteE2E.Ja(w, m, "photo-trash-yes", Path.GetFileName(open));
            Assert.Equal([open], log); Assert.False(File.Exists(open)); Assert.Single(Directory.GetFiles(dir));
        }
        finally { PlatteE2E.End(); w.TrashOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Briefe: „Papierkorb leeren“ – Nein: Brief-Papierkorb byte-gleich; Ja: alles darin in den Windows-Papierkorb (ersetzt)")]
    public async Task Briefe_trash_empty()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var log = new List<string>(); var move = Papierkorb(root, log);
        MainWindow.LetterRecycleOverride = p => move(p);
        try
        {
            w.Show("akten"); Settle();
            w.Find<TextBox>("case-title").Text = "Widerspruch Bescheid"; w.Find<Button>("case-create").Press(); Settle();
            w.Show("akten"); Settle();
            w.Find<Button>("case-del-0").Press(); Settle();
            w.Show("akten"); Settle();
            var trash = w.ProjectsRootForTests;
            var m = await PlatteE2E.Bridge(w, "akten", Path.Combine(root, "bruecke"));
            await PlatteE2E.Nein(w, m, "trash-empty", "den Brief-Papierkorb leeren", trash);
            Assert.Empty(log);
            w.Show("akten"); Settle();
            await PlatteE2E.Ja(w, m, "trash-empty", "den Brief-Papierkorb leeren");
            Assert.NotEmpty(log); Assert.All(log, p => Assert.False(File.Exists(p) || Directory.Exists(p)));
        }
        finally { PlatteE2E.End(); MainWindow.LetterRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Wissen: Seite in den Papierkorb – Nein: Wissensdateien byte-gleich; Ja: Seite weg; Karte nennt den Titel")]
    public async Task Wissen_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("ki-wissen"); Settle();
            w.Find<TextBox>("wissen-title").Text = "Haushalt"; w.Find<TextBox>("wissen-text").Text = "Müll am Dienstag"; w.Find<Button>("wissen-add").Press(); Settle();
            w.Show("ki-wissen"); Settle();
            Assert.NotNull(w.Wissen.ByTitle("Haushalt"));
            var store = Path.Combine(root, "wissen");
            var m = await PlatteE2E.Bridge(w, "ki-wissen", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "wissen-del", "Wissensseite in den Papierkorb legen", Directory.Exists(store) ? store : root);
            Assert.Contains("Haushalt", nein.Karte);
            // „wissen-del“ fragt auf der Seite selbst erst nach (zweimal drücken) – jeder Druck von Claude braucht die Zustimmung
            for (var i = 0; i < 2 && w.Wissen.ByTitle("Haushalt") is not null; i++) { w.Show("ki-wissen"); Settle(); await PlatteE2E.Ja(w, m, "wissen-del", "Haushalt"); }
            Assert.Null(w.Wissen.ByTitle("Haushalt"));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Notizbuch: Seite löschen – Nein: Notizbuch-Dateien byte-gleich; Ja: genau diese Seite weg; Karte nennt Seite und Abschnitt")]
    public async Task Notizbuch_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("notizbuch"); Settle();
            w.Find<TextBox>("nb-new-sec").Text = "Haushalt"; w.Find<Button>("nb-add-sec").Press(); Settle();
            w.Find<TextBox>("nb-new-page").Text = "Einkauf"; w.Find<Button>("nb-add-page").Press(); Settle();
            w.Find<TextBox>("nb-text").Text = "Milch, Brot"; // wie getippt – das Notizbuch speichert nach einer kurzen Pause selbst
            for (var i = 0; i < 10; i++) { Settle(); await Task.Delay(100); }
            Assert.Equal("Milch, Brot", w.Notizbuch.Read("Haushalt", "Einkauf"));
            w.Show("notizbuch"); Settle();
            var m = await PlatteE2E.Bridge(w, "notizbuch", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "nb-del", "eine Notizbuchseite löschen", w.Notizbuch.Root);
            Assert.Contains("Einkauf", nein.Karte); Assert.Contains("Haushalt", nein.Karte);
            Assert.Equal("Milch, Brot", w.Notizbuch.Read("Haushalt", "Einkauf"));
            w.Show("notizbuch"); Settle();
            await PlatteE2E.Ja(w, m, "nb-del", "Einkauf");
            for (var i = 0; i < 5; i++) { Settle(); await Task.Delay(150); } // auch nach dem Speichern-Zeitgeber und Fokuswechseln
            Assert.Single(Directory.GetFiles(Path.Combine(w.Notizbuch.Root, ".papierkorb")));
            Assert.Empty(w.Notizbuch.Pages("Haushalt"));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Trendo Musik: Lied löschen – Nein: Liedbibliothek und Audiodatei byte-gleich; Ja: Lied weg, Datei im Papierkorb (ersetzt); Karte nennt den Titel")]
    public async Task Musik_delete()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var log = new List<string>(); var move = Papierkorb(root, log);
        MainWindow.SongRecycleOverride = p => move(p);
        try
        {
            var f = Path.Combine(root, "lieder", "sommer.mp3"); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, "ID3-Sommer"u8.ToArray());
            var song = new SongLibrary(root).Add(new MusicSong { Title = "Sommer", Style = "pop", Lyrics = "x", Seconds = 30, File = f });
            w.MusicStudioSelect(song.Id); w.MusicStudioProMode(true); w.Show("musik-studio"); for (var i = 0; i < 8; i++) { Settle(); await Task.Delay(10); }
            var m = await PlatteE2E.Bridge(w, "musik-studio", Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "ms-delete", "ein Lied in den Papierkorb legen", Path.GetDirectoryName(f)!);
            Assert.Contains("Sommer", nein.Karte); Assert.NotNull(w.Songs.Get(song.Id));
            await PlatteE2E.Ja(w, m, "ms-delete", "Sommer");
            Assert.Null(w.Songs.Get(song.Id)); Assert.Equal([f], log); Assert.False(File.Exists(f));
        }
        finally { PlatteE2E.End(); MainWindow.SongRecycleOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Netz prüfen: „In Quarantäne“ – Nein: Datei byte-gleich am Ort; Ja: weggesperrt (nicht mehr am Ort); Karte nennt die Datei")]
    public async Task Quarantaene_add()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(root, "downloads"); Directory.CreateDirectory(dir);
            var f = Path.Combine(dir, "rechnung.pdf.exe"); File.WriteAllText(f, "MZ verdächtig");
            w.Show("netz-pruefen"); Settle();
            w.Find<TextBox>("q-file").Text = f; // die Person wählt die Datei (Pfadfelder sind für Claude schreibgeschützt)
            var m = await PlatteE2E.Bridge(w, "netz-pruefen", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("q-file").Text = f;
            var nein = await PlatteE2E.Nein(w, m, "q-add", "in die Quarantäne verschieben", dir);
            Assert.Contains("rechnung.pdf.exe", nein.Karte);
            await PlatteE2E.Ja(w, m, "q-add", "rechnung.pdf.exe");
            Assert.False(File.Exists(f));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Downloads aufräumen: „Sortieren“ – Nein: Ordner byte-gleich; Ja: Dateien in Unterordnern; Karte nennt den Ordner")]
    public async Task Downloads_sortieren()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var dir = Path.Combine(w.Files.Home, "Downloads-Test"); Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "brief.pdf"), "%PDF"); File.WriteAllBytes(Path.Combine(dir, "foto.jpg"), [0xFF, 0xD8, 1]);
            w.Show("netz-laden"); Settle();
            var m = await PlatteE2E.Bridge(w, "netz-laden", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("dlsort-folder").Text = dir; // die Person wählt den Ordner
            var nein = await PlatteE2E.Nein(w, m, "dlsort-apply", "Downloads in Ordner einsortieren", dir);
            Assert.Contains("Downloads-Test", nein.Karte);
            await PlatteE2E.Ja(w, m, "dlsort-apply", "Downloads-Test");
            Assert.False(File.Exists(Path.Combine(dir, "brief.pdf"))); Assert.Equal(2, Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 E2E Programmpflege: „Ja, zurücksetzen“ (alle Einstellungen) – Nein: Einstellungsdatei byte-gleich, keine Sicherung; Ja: zurückgesetzt mit Sicherung")]
    public async Task Einstellungen_reset()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var file = UserSettings.PathIn(root); var bak = Path.Combine(root, "sicherungen");
            w.Show("prog-pflege"); Settle();
            if (!File.Exists(file)) UserSettings.Load(root).Save(root);
            var m = await PlatteE2E.Bridge(w, "prog-pflege", Path.Combine(root, "bruecke"));
            var vor = await PlatteE2E.Klick(w, m, "reset-ask", ja: true); // T-0814 (Rest b): öffnet nur die Rückfrage der Seite – keine eigene Karte (früher zwei Rückfragen); „prog-pflege“ ist eine private Seite, deren einmalige Lesezustimmung bleibt
            Assert.False(vor.Failed); Assert.DoesNotContain(vor.Karten, k => k.Contains("zurücksetz", StringComparison.OrdinalIgnoreCase)); Assert.All(vor.Karten, k => Assert.Contains("mit privaten Inhalten öffnen und lesen", k));
            var alt = File.ReadAllBytes(file);
            await PlatteE2E.Nein(w, m, "reset-yes", "alle Einstellungen zurücksetzen", file, bak);
            Assert.Equal(alt, File.ReadAllBytes(file));
            w.Show("prog-pflege"); Settle();
            if (w.TryFind<Button>("reset-yes") is null) Assert.False((await PlatteE2E.Klick(w, m, "reset-ask", ja: true)).Failed);
            await PlatteE2E.Ja(w, m, "reset-yes", "alle Einstellungen zurücksetzen");
            Assert.Equal(alt, File.ReadAllBytes(Assert.Single(Directory.GetFiles(bak, "settings-*.json")))); // genau die alte Fassung ist gesichert
            Assert.False(File.Exists(file) && File.ReadAllBytes(file).SequenceEqual(alt), "Einstellungen nicht zurückgesetzt");
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 Kinderprofil: Claude darf Plattenknöpfe nicht bedienen – keine Karte, sofort „Nicht bestätigt“, Dateien byte-gleich")]
    public async Task Kinderprofil_keine_Plattenwirkung()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root);
        new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var core = new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false);
        var w = new MainWindow(core, new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")); w.Width = 1600; w.Height = 1000;
        w.Show(); Settle();
        try
        {
            Assert.False(w.CanApprove);
            w.Show("notizbuch"); Settle();
            w.Find<TextBox>("nb-new-sec").Text = "Schule"; w.Find<Button>("nb-add-sec").Press(); Settle();
            w.Find<TextBox>("nb-new-page").Text = "Hausaufgaben"; w.Find<Button>("nb-add-page").Press(); Settle();
            w.Notizbuch.Write("Schule", "Hausaufgaben", "Mathe S. 12"); w.Show("notizbuch"); Settle();
            var m = w.ClaudeBridgeForTest(Path.Combine(root, "bruecke"), "notizbuch");
            var vorher = PlatteE2E.Snap(w.Notizbuch.Root);
            var a = await PlatteE2E.Klick(w, m, "nb-del", ja: true);
            Assert.True(a.Failed, a.Text); Assert.Empty(a.Karten);
            Assert.Equal(vorher, PlatteE2E.Snap(w.Notizbuch.Root));
        }
        finally { w.Close(); try { Directory.Delete(root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } } // Korrektur 1: Testordner aufräumen
    }
}
