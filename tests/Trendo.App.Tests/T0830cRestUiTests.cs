using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0830c: unterbrochenes Umbenennen beim Start, fehlendes Kontaktfoto, beschädigte Notsicherung, Punktwolke, Lesbarkeit im hellen Design, „null“ in Textfeldern.</summary>
public class T0830cRest_Ui
{
    [AvaloniaFact(DisplayName = "T-0830c (1) Absturz mitten im Umbenennen: beim nächsten Start bekommen die Fotos ihre alten Namen wieder, mit einer Meldung")]
    public async Task Start_raeumt_auf()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); var fotos = Path.Combine(root, "fotos"); Directory.CreateDirectory(fotos); var merk = Path.Combine(root, "werkzeuge", "rueckgaengig"); Directory.CreateDirectory(merk);
        string[] namen = ["a.jpg", "a.xmp", "b.jpg"]; var dateien = namen.Select((n, i) => new { Alt = Path.Combine(fotos, n), Zwischen = Path.Combine(fotos, n + ".trendo-0000000" + i), Neu = Path.Combine(fotos, "Urlaub_" + n) }).ToList();
        File.WriteAllText(dateien[0].Zwischen, "a"); File.WriteAllText(dateien[1].Zwischen, "ax"); File.WriteAllText(dateien[2].Alt, "b");
        File.WriteAllText(Path.Combine(merk, "test.umbenennung"), JsonSerializer.Serialize(new { Zurueck = false, Merkdatei = Path.Combine(merk, "umbenennen-test.json"), Dateien = dateien }) + "\n");
        var w = ProgramCrash_Ui_Fenster(root);
        try
        {
            await T0829dHilfe.Bis(() => File.Exists(dateien[0].Alt) && File.Exists(dateien[1].Alt) && w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text is { } s && s.StartsWith("Das Umbenennen war unterbrochen.", StringComparison.Ordinal)), "alte Namen und Meldung");
            Assert.Equal(namen.Order(), Directory.GetFiles(fotos).Select(f => Path.GetFileName(f)!).Order()); Assert.Equal("ax", File.ReadAllText(dateien[1].Alt)); Assert.Empty(Directory.GetFiles(merk, "*.umbenennung"));
        }
        finally { w.Close(); }
    }
    static MainWindow ProgramCrash_Ui_Fenster(string root)
    {
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1000 }; w.Show(); Settle(); return w;
    }

    [AvaloniaFact(DisplayName = "T-0830c (7) Adressbuch: liegt das Foto auf einem Netzlaufwerk oder fehlt es, steht das auf der Karte und in der Meldung nach der Ausgabe; mit heilem Foto steht nichts da")]
    public void Kontaktfoto()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100; Directory.CreateDirectory(root);
        try
        {
            var gut = T0829dHilfe.Foto(root, "gut.png", 40, 40);
            w.Mail.UpdateContact(new Contact("n1", "Ada Netz", "ada@example.de") { Photo = @"\\trendo-test.invalid\bilder\ada.png" }); w.Mail.UpdateContact(new Contact("n2", "Bodo Weg", "bodo@example.de") { Photo = Path.Combine(root, "weg.png") }); w.Mail.UpdateContact(new Contact("n3", "Carla Gut", "carla@example.de") { Photo = gut });
            w.Show("kontakte"); Settle();
            foreach (var (name, hinweis) in new[] { ("Ada Netz", "ada.png"), ("Bodo Weg", "weg.png"), ("Carla Gut", "") })
            {
                var zeile = w.Find<StackPanel>("ab-list").Children.OfType<Button>().First(b => b.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == name)); zeile.BringIntoView(); Settle(); RealClick(w, zeile); Settle(); Assert.Equal(name, w.Find<TextBlock>("ab-card-name").Text);
                var h = w.TryFind<TextBlock>("ab-foto-hinweis"); if (hinweis.Length == 0) Assert.Null(h); else { Assert.Contains(hinweis, h!.Text); Assert.Contains("Drucken", h.Text); }
                T0829dHilfe.Klick(w, "ab-vcard"); Assert.Equal(hinweis.Length > 0, w.GetLogicalTexts().Any(t => t.Contains($"Das Foto von „{name}“ fehlt darin")));
            }
            T0829dHilfe.Klick(w, "ab-vcf-export"); Assert.Contains(w.GetLogicalTexts(), t => t.Contains("Bei 2 Kontakten fehlt das Foto darin"));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830c Beschädigte Sicherung: Wiederherstellen meldet es, das heile Dokument bleibt und die Sicherung auch")]
    [InlineData("angebot")] [InlineData("ohne Datei")] [InlineData("Datei kaputt")] [InlineData("ältere Fassung")]
    public void Sicherung_kaputt(string art)
    {
        const string key = "quiz-programm"; const string kaputt = """{"quiz":{"titel":"X","fragen":[{"typ":"auswahl","text":"A","punkte":"zwei"}]}}""";
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000;
        try
        {
            var studio = MainWindow.Programs[key].Studio; var datei = Path.Combine(root, "gut.tdoc"); var schlecht = Path.Combine(root, "schlecht.tdoc"); new ProgramDocument(studio, "Schlecht", (JsonObject)JsonNode.Parse(kaputt)!).Save(schlecht); var bytes = File.ReadAllBytes(schlecht);
            var d0 = w.ProgramNew(key, "leer"); w.QuizChange(d0, "Titel", q => q.Titel = "Heil"); d0.Save(datei); w.ProgramClose(key, 0); string liegt;
            if (art == "angebot")
            {
                liegt = ProgramDocument.RecoveryFile(datei); File.Copy(schlecht, ProgramDocument.AutosaveFile(datei)); File.SetLastWriteTimeUtc(ProgramDocument.AutosaveFile(datei), DateTime.UtcNow.AddMinutes(1));
                var d = w.ProgramOpen(key, datei); w.Show(key); Settle(); var vorher = d.Data.ToJsonString(); var schritte = d.History.Count; T0829dHilfe.Klick(w, "prog-recover-yes");
                Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Equal(schritte, d.History.Count); Assert.Equal("Heil", MainWindow.QuizOf(d).Titel); Assert.NotNull(w.TryFind<Button>("prog-recover-no"));
            }
            else if (art == "ältere Fassung")
            {
                var d = w.ProgramOpen(key, datei); var v = Path.Combine(root, "v.tdoc"); File.Copy(schlecht, v); liegt = v; var vorher = d.Data.ToJsonString(); Assert.Throws<InvalidOperationException>(() => w.GesichertLesen(key, v)); Assert.Equal(vorher, d.Data.ToJsonString());
                w.ProgramRun(key, () => w.GesichertLesen(key, v));
            }
            else if (art == "Datei kaputt")
            {
                liegt = ProgramDocument.AutosaveFile(datei); File.WriteAllText(datei, "{\"format\":\"tdoc\",\"da"); File.Copy(schlecht, liegt); File.SetLastWriteTimeUtc(liegt, DateTime.UtcNow.AddMinutes(1));
                Assert.ThrowsAny<Exception>(() => w.ProgramOpen(key, datei)); w.Show(key); Settle(); var n = w.ProgramDocs(key).Count; w.ProgramRun(key, () => w.ProgramRescue(key, 0)); Assert.Equal(n, w.ProgramDocs(key).Count); if (!File.Exists(liegt)) liegt = ProgramDocument.RecoveryFile(datei);
            }
            else
            {
                var ordner = Path.GetDirectoryName(new ProgramDocument(studio, "x", []).BackupFile(w.ProgBackup))!; Directory.CreateDirectory(ordner); liegt = new ProgramDocument(studio, "Schlecht", []).BackupFile(w.ProgBackup); File.Copy(schlecht, liegt);
                w.Show(key); Settle(); T0829dHilfe.Klick(w, "prog-restore-0"); Assert.Empty(w.ProgramDocs(key));
            }
            Assert.Contains("beschädigt", w.ProgramMessage(key)); Assert.Contains("bleibt liegen", w.ProgramMessage(key)); Assert.Equal(bytes, File.ReadAllBytes(liegt));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0830c Punktwolke: 120.000 Punkte zeichnen und drehen in wenigen Sekunden; eine andere oder gewachsene Wolke bekommt ihre eigenen Maße")]
    public void Punktwolke()
    {
        static PointCloud Wolke(int n, double groesse) { var r = new Random(1); var pc = new PointCloud(); for (var i = 0; i < n; i++) pc.Points.Add(new(r.NextDouble() * groesse, r.NextDouble() * groesse, r.NextDouble() * groesse)); return pc; }
        var v = new PointCloudView { Cloud = Wolke(120_000, 1), Width = 800, Height = 600 }; var w = new Window { Content = v, Width = 800, Height = 600 };
        try
        {
            var s = Stopwatch.StartNew(); w.Show(); Settle(); w.CaptureRenderedFrame(); v.Yaw += 5; v.InvalidateVisual(); Settle(); w.CaptureRenderedFrame(); Assert.True(s.Elapsed.TotalSeconds < 20, $"{s.Elapsed.TotalSeconds:0.0} s"); // vorher über zehn Minuten
            var klein = v.Project(new(1, 1, 1)); v.Cloud = Wolke(1000, 10); var gross = v.Project(new(10, 10, 10)); Assert.Equal(klein.X, gross.X, 10.0); Assert.Equal(klein.Y, gross.Y, 10.0);
            var vorher = v.Project(new(10, 10, 10)); v.Cloud!.Points.Add(new(100, 100, 100)); Assert.NotEqual(vorher.X, v.Project(new(10, 10, 10)).X);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0830c Helles Design: Rezepte, Spesen, Garten, Flyer und die Karten der Kreativ-Studios haben überall mindestens 4,5 : 1")]
    [InlineData("mac")] [InlineData("windows")] [InlineData("trendo")]
    public void Lesbar(string stil)
    {
        var (w, root) = T0829dHilfe.Fenster(stil, "hell", 1600, 1000, UserLevel.Profi); var l = new List<string>();
        try
        {
            foreach (var key in new[] { "rezepte-programm", "spesen-programm", "garten-programm", "flyer-programm", "quellen-programm", "zusammenfassen-programm", "bilder-erkennen-programm", "agenten-bauen-programm", "mathe-helfer-programm", "naturwissenschaft-programm" })
            {
                var spec = MainWindow.Programs[key]; w.ProgramNew(key, (spec.Templates.FirstOrDefault(t => t.Id == "beispiel") ?? spec.Templates.FirstOrDefault(t => t.Id != "leer") ?? spec.Templates[0]).Id); w.Show(key); Settle();
                l.AddRange(T0829dHilfe.Kontraste(w.ActivePageRoot ?? (Control)w).Distinct().Select(x => key + ": " + x));
                if (key == "rezepte-programm") for (var i = 0; i < 6 && w.TryFind<Button>("rz-mode-" + i) is { } b; i++) { RealClick(w, b); Settle(); l.AddRange(T0829dHilfe.Kontraste(w.ActivePageRoot ?? (Control)w).Distinct().Select(x => $"{key} Ansicht {i}: {x}")); }
            }
            Assert.True(l.Count == 0, string.Join("\n", l.Distinct()));
        }
        finally { T0829dHilfe.Zu(w, root, stil, "hell"); }
    }
}
