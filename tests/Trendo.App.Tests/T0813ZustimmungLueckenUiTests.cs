using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Punkt 2: Lücken – Aktionen mit Plattenwirkung, die Claude über die Brücke ohne Zustimmung ausführen konnte (jede vorher rot).
/// Echter Claude-Weg (MCP-Brücke, Zustimmungskarte im Claude-Bereich, Antwort der Person auf der Karte), echte Dateien im Testordner.</summary>
[Collection("Claude")]
public class T0813Luecken_Ui
{
    [AvaloniaFact(DisplayName = "T-0813 Prüfung Editor (keine Lücke): Pfadfelder sind schreibgeschützt – Claude kann keinen Ort eintippen; „Speichern unter“/„Speichern“ schreiben nur die eigene offene Datei, eine fremde Datei bleibt byte-gleich")]
    public async Task Editor_path_field_not_typable_by_claude()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var wichtig = Path.Combine(user, "wichtig.txt"); File.WriteAllText(wichtig, "MEIN WICHTIGER TEXT");
            var entwurf = Path.Combine(user, "entwurf.txt"); File.WriteAllText(entwurf, "Entwurf");
            w.ProgramSetLevel(UserLevel.Profi); // nur in „Professionell“ ist das Pfadfeld überhaupt sichtbar
            w.EditorOpen(entwurf); w.Show("editor"); Settle();
            var m = await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke"));
            var vorher = PlatteE2E.Snap(wichtig);
            var f = await PlatteE2E.Feld(w, m, "ed-path", wichtig);
            Assert.True(f.Failed, "Claude konnte einen Ort ins Pfadfeld tippen: " + f.Text);
            Assert.True(w.Find<TextBox>("ed-path").IsReadOnly);
            foreach (var knopf in new[] { "ed-saveas", "ed-save" })
            {
                var a = await PlatteE2E.Klick(w, m, knopf, ja: false);
                Assert.False(a.Failed, a.Text); Assert.Empty(a.Karten); // eigene offene Datei: bewusste Ausnahme, keine Rückfrage
            }
            Assert.Equal(vorher, PlatteE2E.Snap(wichtig));
            Assert.Equal("Entwurf", File.ReadAllText(entwurf));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    const string GK = "spiele-programm";

    [AvaloniaFact(DisplayName = "T-0813 L1 Programme „Speichern unter“ (prog-saveas) mit eingetipptem Ort: Karte nennt Ort und Namen; Nein → vorhandene Datei byte-gleich; Ja → Dokument dort gespeichert")]
    public async Task Program_save_as_typed_path_only_with_yes()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var ziel = Path.Combine(user, "Mein Spiel" + ProgramDocument.Extension); File.WriteAllText(ziel, "FREMDE FASSUNG");
            w.Show(GK); w.ProgramNew(GK, "retro-plattform"); w.Show(GK); Settle();
            var m = await PlatteE2E.Bridge(w, GK, Path.Combine(root, "bruecke"));
            Assert.Empty((await PlatteE2E.Feld(w, m, "prog-saveas-path", Path.Combine(user, "Mein Spiel"))).Karten);
            var nein = await PlatteE2E.Nein(w, m, "prog-saveas", "Mein Spiel" + ProgramDocument.Extension, user);
            Assert.True(nein.Karte.Contains("ersetzt", StringComparison.Ordinal), nein.Karte);
            await PlatteE2E.Ja(w, m, "prog-saveas", "Mein Spiel" + ProgramDocument.Extension);
            Assert.NotEqual("FREMDE FASSUNG", File.ReadAllText(ziel));
            Assert.Equal(ziel, w.ProgramActive(GK)!.Path, ignoreCase: true);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 L2 Programme „Exportieren“ (prog-export-*): Liegt die Exportdatei schon da, fragt Claude vor dem Überschreiben (Nein → byte-gleich, Ja → neu geschrieben); eigener Klick wie bisher ohne Rückfrage")]
    public async Task Program_export_overwrite_only_with_yes()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show(GK); w.ProgramNew(GK, "retro-plattform"); w.Show(GK); Settle();
            var before = Directory.GetFiles(root, "*.md", SearchOption.AllDirectories).ToHashSet();
            RealClickName(w, "prog-export-bible"); // eigener Klick: legt die Datei an, keine Karte
            var file = Assert.Single(Directory.GetFiles(root, "*.md", SearchOption.AllDirectories).Where(f => !before.Contains(f)));
            File.WriteAllText(file, "MEINE ÄNDERUNGEN AM EXPORT");
            var m = await PlatteE2E.Bridge(w, GK, Path.Combine(root, "bruecke"));
            var nein = await PlatteE2E.Nein(w, m, "prog-export-bible", Path.GetFileName(file), Path.GetDirectoryName(file)!);
            Assert.True(nein.Karte.Contains("überschrieben", StringComparison.Ordinal), nein.Karte);
            await PlatteE2E.Ja(w, m, "prog-export-bible", Path.GetFileName(file));
            Assert.NotEqual("MEINE ÄNDERUNGEN AM EXPORT", File.ReadAllText(file));
            // gibt es die Datei noch nicht, legt Claude sie ohne Rückfrage neu an (nichts wird ersetzt)
            File.Delete(file);
            var neu = await PlatteE2E.Klick(w, m, "prog-export-bible", ja: false);
            Assert.False(neu.Failed, neu.Text); Assert.Empty(neu.Karten); Assert.True(File.Exists(file));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 L3 MCP „speichern“ eines neuen Dokuments: eine gleichnamige Datei im Projektordner bleibt unverändert – neuer Name „… (2)“")]
    public async Task Mcp_save_never_overwrites()
    {
        var (w, _, root) = Ui.Open();
        var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
        try
        {
            w.Show(GK); Settle();
            var m = w.ClaudeBridgeForTest(folder, GK, "chat-1");
            var open = await PlatteE2E.Rufe(w, m, "programm_oeffnen", new JsonObject { ["programm"] = GK, ["vorlage"] = "retro-plattform", ["neu"] = true }, false);
            Assert.False(open.Failed, open.Text);
            var title = w.ProgramActive(GK)!.Title;
            var same = Path.Combine(folder, string.Concat(title.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim() + ProgramDocument.Extension);
            File.WriteAllText(same, "MEINE DATEI");
            var r = await PlatteE2E.Rufe(w, m, "speichern", [], false);
            Assert.False(r.Failed, r.Text);
            Assert.Equal("MEINE DATEI", File.ReadAllText(same));
            Assert.NotEqual(same, w.ProgramActive(GK)!.Path, StringComparer.OrdinalIgnoreCase);
            Assert.Contains(" (2)" + ProgramDocument.Extension, w.ProgramActive(GK)!.Path);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 L4 Notizbuch: Seite nach „Ja, machen“ gelöscht – sie bleibt gelöscht (ausstehendes Speichern legt sie nicht unter altem Namen neu an)")]
    public async Task Notebook_delete_stays_deleted()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            w.Show("notizbuch"); Settle();
            w.Find<TextBox>("nb-new-sec").Text = "Haushalt"; w.Find<Button>("nb-add-sec").Press(); Settle();
            w.Find<TextBox>("nb-new-page").Text = "Einkauf"; w.Find<Button>("nb-add-page").Press(); Settle();
            w.Find<TextBox>("nb-text").Text = "Milch, Brot";
            for (var i = 0; i < 10; i++) { Settle(); await Task.Delay(100); }
            w.Show("notizbuch"); Settle();
            var m = await PlatteE2E.Bridge(w, "notizbuch", Path.Combine(root, "bruecke"));
            await PlatteE2E.Ja(w, m, "nb-del", "eine Notizbuchseite löschen");
            for (var i = 0; i < 12; i++) { Settle(); await Task.Delay(100); } // länger als der Speichern-Zeitgeber (600 ms)
            Assert.Single(Directory.GetFiles(Path.Combine(w.Notizbuch.Root, ".papierkorb")));
            Assert.True(w.Notizbuch.Pages("Haushalt").Count == 0, "gelöschte Seite ist wieder da: " + string.Join(", ", w.Notizbuch.Pages("Haushalt")));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    static void RealClickName(MainWindow w, string name) { var b = V<Button>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Button>(w, name)); Settle(); }
}
