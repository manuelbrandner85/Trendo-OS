using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.PromptAction;
using Xunit;

namespace Trendo.App.Tests;

public class PromptBarTests
{
    [AvaloniaFact(DisplayName = "Briefseite zeigt die Auftragsleiste und meldet ehrlich, wenn nichts eingebaut ist")]
    public void Brief_leiste_ohne_erfundenes_Ergebnis()
    {
        var (w, _, _) = Ui.Open();
        w.Show("brief");
        Dispatcher.UIThread.RunJobs();
        var box = w.Find<TextBox>("auftrag-prompt");
        Assert.StartsWith("Schreib hier", box.PlaceholderText);
        Assert.Contains("entscheidest dann", box.PlaceholderText);
        Assert.Equal("Noch nicht gestartet", w.Find<TextBlock>("auftrag-status").Text);
        Assert.Equal("Noch keine Vorschau.", w.Find<TextBlock>("auftrag-vorschau").Text);
        Assert.False(w.Find<Button>("auftrag-los").IsVisible);
        Assert.Contains("teilweise", w.Find<TextBlock>("auftrag-faehigkeit").Text);
        w.Find<Button>("auftrag-modus").Press();
        Assert.Equal("Einfach", w.Find<Button>("auftrag-modus").Content);
        Assert.Contains("Profi", w.Find<TextBlock>("auftrag-profi").Text);
        box.Text = "Schreibe einen Brief an das Amt.";
        w.Find<Button>("auftrag-pruefen").Press();
        for (var i = 0; i < 30; i++) Dispatcher.UIThread.RunJobs();
        Assert.Equal("Rückfrage", w.Find<TextBlock>("auftrag-status").Text);
        Assert.Contains("Projekt", w.Find<TextBlock>("auftrag-detail").Text);
        w.Close();
    }

    [AvaloniaFact(DisplayName = "Briefseite zeigt den echten Brieftext in der Vorschau")]
    public void Brief_vorschau_zeigt_den_text()
    {
        var (w, _, _) = Ui.Open();
        w.Core.Projects.Create("briefprobe", "Briefprobe");
        w.AutoRunPlans = false; // prüft den Zwischenstand „Plan steht“ (sonst läuft der Plan gleich durch)
        w.WindowState = WindowState.Normal;
        w.Width = 1280;
        w.Height = 800;
        w.Show("brief");
        Dispatcher.UIThread.RunJobs();
        w.Find<TextBox>("auftrag-prompt").Text = """
            Absender: Anna Beispiel
            Strasse: Beispielweg 1
            Ort: 10115 Berlin
            Empfaenger: Amt für Beispiel
            Musterstraße 2
            10115 Berlin
            Betreff: Auskunft zu den Unterlagen
            Text: bitte senden sie mir die unterlagen zu.
            Datum: 2026-10-22
            """;
        w.Find<Button>("auftrag-pruefen").Press();
        Wait(w, () => w.Find<TextBlock>("auftrag-status").Text == "Plan steht");
        Assert.Contains("nichts geschrieben", w.Find<TextBlock>("auftrag-vorschau").Text);
        w.Find<Button>("auftrag-los").Press();
        Wait(w, () => w.Find<TextBlock>("auftrag-status").Text == "QA bestanden");
        Assert.Contains("Auskunft zu den Unterlagen", w.Find<TextBlock>("auftrag-vorschau").Text);
        var docx = Directory.GetFiles(w.Core.Projects.ProjectFilesRoot("briefprobe"), "*.docx", SearchOption.AllDirectories).Single();
        Assert.Contains("bitte senden sie mir die unterlagen zu.", Letters.ReadDocxText(docx));
        w.Close();
    }

    [AvaloniaFact(DisplayName = "Baukasten übernimmt die neue Seite ins Formular")]
    public void Baukasten_formular_zeigt_die_neue_seite()
    {
        var (w, _, _) = Ui.Open();
        w.Core.Projects.Create("seitenprobe", "Seitenprobe");
        w.WindowState = WindowState.Normal;
        w.Width = 1280;
        w.Height = 800;
        w.Show("baukasten");
        Dispatcher.UIThread.RunJobs();
        w.Find<TextBox>("auftrag-prompt").Text = "Titel: Hofseite\nText: Willkommen im Hof";
        w.Find<Button>("auftrag-pruefen").Press();
        Wait(w, () => w.Find<TextBlock>("auftrag-status").Text == "Plan steht");
        w.Find<Button>("auftrag-los").Press();
        Wait(w, () => w.Find<TextBlock>("auftrag-status").Text == "QA bestanden");
        Assert.Equal("QA bestanden", w.Find<TextBlock>("auftrag-status").Text);
        Assert.Equal("Hofseite", w.Find<TextBox>("builder-title").Text);
        var json = File.ReadAllText(w.Core.Projects.ResolveInProject("seitenprobe", "baukasten/seite.json"));
        Assert.Contains("Hofseite", json);
        w.Close();
    }

    static void Wait(MainWindow w, Func<bool> done)
    {
        for (var i = 0; i < 100 && !done(); i++)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(30);
        }
    }

    [AvaloniaFact(DisplayName = "Startbildschirm bekommt keine Auftragsleiste")]
    public void Start_ohne_Leiste()
    {
        var (w, _, _) = Ui.Open();
        w.Show("start");
        Dispatcher.UIThread.RunJobs();
        Assert.Null(w.TryFind<TextBox>("auftrag-prompt"));
        w.Close();
    }

    [AvaloniaFact(DisplayName = "3D-Seite zeigt die Auftragsleiste, ohne die 3D-Arbeitsfläche zu verkleinern")]
    public void Drei_d_leiste_bleibt_in_der_seite()
    {
        var (w, _, _) = Ui.Open();
        w.WindowState = WindowState.Normal;
        w.Width = 1366;
        w.Height = 768;
        w.Show("3d");
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(w.TryFind<TextBox>("auftrag-prompt"));
        w.Find<Button>("3d-add").Press();
        var vp = w.Find<CadView>("3d-viewport");
        Assert.True(vp.Bounds.Height >= 150, $"3D-Arbeitsfläche nur {vp.Bounds.Height} px hoch");
        w.Close();
    }

    [Fact(DisplayName = "Abdeckung und StudioCatalog nennen dieselben Kennungen, Titel und Bereiche")]
    public void Katalog_und_Abdeckung_stimmen()
    {
        Assert.Equal(StudioCatalog.ById.Count - StudioCatalog.Deleted.Count, CapabilityCatalog.Ids.Count); // T-0720: gelöschte Studios haben keinen Katalogeintrag mehr
        foreach (var (id, info) in StudioCatalog.ById.Where(kv => !StudioCatalog.Deleted.Contains(kv.Key)))
        {
            var profile = CapabilityCatalog.Find(id);
            Assert.NotNull(profile);
            Assert.Equal(info.Name, profile.Title);
            Assert.Equal(info.Area, profile.Area);
        }
        Assert.Equal(136, StudioCatalog.ById.Count); // + KI-Podcast (Wondercraft) (T-0834), + Pixel-Spiele, Mods (T-824a), + Materialien, Figuren, Rundgang (T-824b), + Spiel-Sound, Brettspiele (T-824c), + Heimautomation, Heizung & Energie, Netzwerk planen (T-823a), + Mikrocontroller, Werkstatt & Holzbau (T-823b), + Garten planen, Renovieren & Material (T-823c), + Dateien synchronisieren, Sicherung & Wiederherstellen (T-821c), + Bluetooth, Drucker & Scanner, Fernzugriff (T-821b), + Speicher aufräumen, Autostart aufräumen, Systemprotokolle (T-821a), + Social Media planen, Produktfotos für Shops, Terminbuchung (T-820c), + Flyer & Visitenkarten, Verkaufsseiten, Newsletter gestalten (T-820b), + Mahnungen, Belege & Spesen, Preise kalkulieren (T-820a), + Stammbaum (T-788), + Rezepte & Ernährung (T-787), + acht Studios Wissen & Lernen (T-779–T-782, 26.11.2026; T-784), + sieben Studios Arbeiten & Büro (15.11.2026), + Künstlerstudio (15.11.2026), + TV & Live (27.10.2026), + Trendo Musik (3.11.2026), + Filme machen und Print on Demand (8.11.2026), + vier + vier Studios Kreativ & KI (11.11.2026), + Teil 3 und 4 (14.11.2026)
    }
}
