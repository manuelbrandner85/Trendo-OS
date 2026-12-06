using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821k4 – Oberfläche: Hauptschritt der drei Aufräum-Studios (Einlesen statt CSV-Export, mit Plan „Plan ausführen …“; für Claude weiter gesperrt)
/// und Studio-Übersicht bei 1600 px (Titel in höchstens zwei Zeilen, Kacheln gleich hoch, KI-Karte ohne Überlappung).</summary>
[Collection("Claude")]
public class T0821k4Nachrunde_Ui
{
    static void Hauptschritt(MainWindow w, string key, string befehl)
    {
        var cmd = MainWindow.Programs[key].Ribbon.SelectMany(g => g.Cmds).Single(c => c.Name == befehl);
        w.ProgramBand = false; w.Show(key); Settle();
        var next = w.Find<Button>("prog-next");
        Assert.Equal(cmd.Label, Avalonia.Automation.AutomationProperties.GetName(next));
        Assert.NotNull(w.ClaudeNurPerson(key, next)); // die Sperre für Claude gilt weiter
    }

    [AvaloniaTheory(DisplayName = "T-0821k4: Speicher, Autostart, Systemprotokolle – im leeren Dokument ist der Hauptschritt das Einlesen, nicht der CSV-Export; golden ist genau der erste Schritt")]
    [InlineData(MainWindow.SpeicherKey, "dc-ordner")]
    [InlineData(MainWindow.AutostartKey, "as-einlesen")]
    [InlineData(MainWindow.EreignisKey, "ev-einlesen")]
    public void Leer_ist_einlesen(string key, string befehl)
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.ProgramNew(key, "leer");
            Hauptschritt(w, key, befehl);
            Assert.Equal("prog-first-step", string.Join(", ", w.ActivePageRoot!.GetLogicalDescendants().OfType<Panel>().First(p => p.Name == "prog-root").GetLogicalDescendants().OfType<Button>().Where(MainWindow.IsGold).Select(b => b.Name)));
        }
        finally { w.ProgramBand = true; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k4: Speicher – mit Ordner ohne Kategorien ist „Sichere Kategorien prüfen“ der goldene Hauptschritt, mit Vorgemerktem „Plan ausführen …“ (nur Frage, kein Verschieben)")]
    public void Speicher_mit_daten()
    {
        var (w, _, _) = Ui.Open(); const string key = MainWindow.SpeicherKey;
        try
        {
            var d = w.ProgramNew(key, "leer");
            void Setze(SpeicherBuch b) => d.Edit("Testdaten", x => { foreach (var (k, v) in Speicher.Json(b)) x[k] = v?.DeepClone(); });
            Setze(new SpeicherBuch { Ordner = @"D:\Testordner" });
            Hauptschritt(w, key, "dc-kategorien"); Assert.True(MainWindow.IsGold(w.Find<Button>("prog-next")));
            Setze(new SpeicherBuch { Ordner = @"D:\Testordner", Plan = [new PlanEintrag { Id = "x", Pfad = @"D:\Testordner\alt.zip", Grund = "alt", Status = "geplant" }] });
            Hauptschritt(w, key, "dc-ausfuehren"); Assert.True(MainWindow.IsGold(w.Find<Button>("prog-next")));
        }
        finally { w.ProgramBand = true; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k4: Übersicht bei 1600 px – Titel brechen in höchstens zwei Zeilen um, alle Kacheln bleiben gleich hoch, in der KI-Karte überdeckt „Öffnen“ den Text nicht")]
    public void Uebersicht_1600()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("studios"); Settle(); Settle();
            var karten = w.ActivePageRoot!.GetLogicalDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("studio-card-", StringComparison.Ordinal) == true).ToList();
            Assert.True(karten.Count > 20);
            foreach (var id in new[] { "STUDIO-FILESYNC-01", "STUDIO-BACKUP-01" })
            {
                var titel = karten.First(k => k.Name == "studio-card-" + id).GetLogicalDescendants().OfType<TextBlock>().First(t => t.Text == StudioCatalog.ById[id].Name);
                Assert.Equal(TextWrapping.Wrap, titel.TextWrapping); Assert.Equal(2, titel.MaxLines);
            }
            // Die Testschrift ist künstlich breit – ob echte Titel ganz passen, zeigt reports/T-0821k/bilder/uebersicht-1600.png; hier zählt: höchstens zwei Zeilen, dann ohne Satz
            Assert.Contains(karten, k => k.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.MaxLines == 2 && t.TextLayout.TextLines.Count == 2));
            Assert.True(karten.Max(k => k.Bounds.Height) - karten.Min(k => k.Bounds.Height) < 1.5, $"Kacheln {karten.Min(k => k.Bounds.Height)} bis {karten.Max(k => k.Bounds.Height)} px hoch");

            var ki = w.Find<Border>("studios-side-ki"); var knopf = w.Find<Button>("studios-ki-open");
            var kopf = (Grid)knopf.Parent!;
            foreach (var t in kopf.GetLogicalDescendants().OfType<TextBlock>().Where(t => !knopf.IsLogicalAncestorOf(t)))
            {
                Assert.Equal(TextTrimming.CharacterEllipsis, t.TextTrimming);
                Assert.True(t.TranslatePoint(new Point(t.TextLayout.Width, 0), ki)!.Value.X <= knopf.TranslatePoint(new Point(0, 0), ki)!.Value.X, $"„{t.Text}“ liegt unter „Öffnen“");
            }
        }
        finally { w.Close(); }
    }
}
