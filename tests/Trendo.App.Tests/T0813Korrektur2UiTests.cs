using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Korrekturrunde 2 (Gegenprüfung): N1 Zwischendateien neben dem Ziel (Film-PDF), N2 Editor-Kennzeichen über Rückgängig/Wiederholen,
/// M-a Begleitdatei des Bildstudio-Exports, Plan-Weg prüft nach „Ja“ noch einmal. Echter Claude-Weg (Brücke bzw. Plan im Claude-Bereich, echte Karte), echte Dateien im Testordner.</summary>
[Collection("Claude")]
public class T0813Korrektur2_Ui
{
    const string GK = "spiele-programm";

    static async Task<ProgramDocument> Programm(MainWindow w, string key, string vorlage)
    {
        w.Show(key); var d = w.ProgramNew(key, vorlage); w.Show(key); Settle(); await Task.Yield();
        return d;
    }

    [AvaloniaFact(DisplayName = "T-0813 K2 N1 Film „Drehbuch (PDF)“: eine vorhandene „Titel.typ“ der Person neben dem PDF bleibt byte-gleich – beim ersten Export und beim Überschreiben nach „Ja“")]
    public async Task Film_pdf_keeps_persons_typ()
    {
        var exe = Path.Combine(Path.GetTempPath(), "trendo-ui-typst-" + Guid.NewGuid().ToString("N") + ".exe"); File.WriteAllText(exe, "x");
        MainWindow.ToolExeOverride["typst"] = exe;
        MainWindow.ToolRunOverride = (_, a, _) => { File.WriteAllText(a[4], "%PDF-1.7 NEU"); return new Cli.Result(0, "", ""); }; // compile --root R ein aus
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var d = await Programm(w, "film-programm", "kurzfilm");
            var m = await PlatteE2E.Bridge(w, "film-programm", Path.Combine(root, "bruecke"));
            var erst = await PlatteE2E.Klick(w, m, "prog-export-pdf", ja: false); // noch nichts da: neue Datei, keine Rückfrage
            Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten);
            var pdf = Assert.Single(Directory.GetFiles(root, "*.pdf", SearchOption.AllDirectories).Where(f => !f.Contains("bruecke", StringComparison.Ordinal)));
            var typ = Path.ChangeExtension(pdf, ".typ");
            Assert.False(File.Exists(typ)); // keine Zwischendatei neben dem Ziel liegen geblieben
            File.WriteAllText(typ, "MEINE TYPST-QUELLE");
            File.WriteAllText(pdf, "MEIN PDF");
            await PlatteE2E.Ja(w, m, "prog-export-pdf", Path.GetFileName(pdf)); // PDF ist da: Karte, „Ja“ → nur das PDF neu
            Assert.Equal("%PDF-1.7 NEU", File.ReadAllText(pdf));
            Assert.Equal("MEINE TYPST-QUELLE", File.ReadAllText(typ));
            File.Delete(pdf); // nur die .typ der Person liegt da: neuer Export ohne Karte, .typ bleibt
            var dritt = await PlatteE2E.Klick(w, m, "prog-export-pdf", ja: false);
            Assert.False(dritt.Failed, dritt.Text); Assert.Empty(dritt.Karten);
            Assert.Equal("MEINE TYPST-QUELLE", File.ReadAllText(typ)); Assert.True(File.Exists(pdf));
        }
        finally { PlatteE2E.End(); w.Close(); MainWindow.ToolExeOverride.Clear(); MainWindow.ToolRunOverride = null; File.Delete(exe); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K2 M-a Bildstudio „Neuestes Bild (.png)“: schreibt auch „….png.json“ – liegt nur diese Begleitdatei schon da, fragt Claude und nennt sie (Nein → byte-gleich, Ja → neu)")]
    public async Task Bildstudio_png_json_overwrite_asks()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var d = await Programm(w, "bild-ki-programm", "leer");
            T0813ExportZiele_Ui.BildKi(w, d, root); w.Show("bild-ki-programm"); Settle();
            var m = await PlatteE2E.Bridge(w, "bild-ki-programm", Path.Combine(root, "bruecke"));
            var erst = await PlatteE2E.Klick(w, m, "prog-export-png", ja: false);
            Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten);
            var png = Assert.Single(Directory.GetFiles(root, "*.png", SearchOption.AllDirectories).Where(f => !f.Contains("ki-bilder", StringComparison.Ordinal)));
            var json = png + ".json"; Assert.True(File.Exists(json));
            File.Delete(png); File.WriteAllText(json, "MEIN NACHWEIS");
            var nein = await PlatteE2E.Nein(w, m, "prog-export-png", Path.GetFileName(json), Path.GetDirectoryName(json)!);
            Assert.Contains("überschrieben", nein.Karte); Assert.False(File.Exists(png));
            await PlatteE2E.Ja(w, m, "prog-export-png", Path.GetFileName(json));
            Assert.NotEqual("MEIN NACHWEIS", File.ReadAllText(json)); Assert.True(File.Exists(png));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K2 N2 Editor: Claude ändert den Text, klickt „Rückgängig“, „Wiederholen“ und „Speichern“ – die Karte kommt trotzdem (Nein → byte-gleich)")]
    public async Task Editor_undo_redo_keeps_claude_mark()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var notiz = Path.Combine(user, "notiz.txt"); File.WriteAllText(notiz, "ORIGINAL");
            w.EditorOpen(notiz); w.Show("editor"); Settle();
            var m = await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke"));
            Assert.False((await PlatteE2E.Feld(w, m, "ed-text", "VON CLAUDE GEÄNDERT")).Failed);
            foreach (var k in new[] { "ed-undo", "ed-redo" }) { var r = await PlatteE2E.Klick(w, m, k, ja: false); Assert.False(r.Failed, k + ": " + r.Text); }
            Assert.Equal("VON CLAUDE GEÄNDERT", w.Find<TextBox>("ed-text").Text);
            var nein = await PlatteE2E.Nein(w, m, "ed-save", "notiz.txt", user);
            Assert.Contains("Claude geändert", nein.Karte);
            Assert.Equal("ORIGINAL", File.ReadAllText(notiz));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K2 N2 Editor: Claude ändert, die Person macht es ganz rückgängig → Claudes „Speichern“ ohne Karte (schreibt nur den alten Inhalt); nur teilweise zurück → Karte")]
    public async Task Editor_person_undo_then_claude_save()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var notiz = Path.Combine(user, "notiz.txt"); File.WriteAllText(notiz, "ORIGINAL");
            w.EditorOpen(notiz); w.Show("editor"); Settle();
            var m = await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke"));
            Assert.False((await PlatteE2E.Feld(w, m, "ed-text", "VON CLAUDE GEÄNDERT")).Failed);
            w.Find<Button>("ed-undo").Press(); Settle(); w.Show("editor"); Settle(); // die Person nimmt Claudes Änderung ganz zurück
            Assert.Equal("ORIGINAL", w.Find<TextBox>("ed-text").Text);
            var eigen = await PlatteE2E.Klick(w, m, "ed-save", ja: false);
            Assert.False(eigen.Failed, eigen.Text); Assert.Empty(eigen.Karten);
            Assert.Equal("ORIGINAL", File.ReadAllText(notiz));
            // Claude ändert wieder; die Person tippt danach nur etwas dazu (Claudes Text bleibt drin) → Karte
            Assert.False((await PlatteE2E.Feld(w, m, "ed-text", "WIEDER VON CLAUDE")).Failed);
            w.Find<TextBox>("ed-text").Text = "WIEDER VON CLAUDE und von der Person"; Settle();
            var nein = await PlatteE2E.Nein(w, m, "ed-save", "notiz.txt", user);
            Assert.Contains("Claude geändert", nein.Karte);
            Assert.Equal("ORIGINAL", File.ReadAllText(notiz));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    static async Task Run(Task t) { while (!t.IsCompleted) { Settle(); await Task.Delay(5); } await t; }

    [AvaloniaFact(DisplayName = "T-0813 K2 Plan-Weg: ändert sich das Exportziel, während die Karte offen ist (Titel umbenannt), fragt Trendo nach „Ja“ erneut und nennt die neue Datei – „Nein“ lässt beide byte-gleich")]
    public async Task Plan_rechecks_after_yes()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (_, _, line, _) =>
        {
            var text = "Ich exportiere die Spielbeschreibung.\n[[trendo:klick | prog-export-bible]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            var d = await Programm(w, GK, "retro-plattform");
            d.Title = "SpielAlpha"; w.Show(GK); Settle();
            RealClick(w, w.Find<Button>("prog-export-bible")); Settle();
            var a = Assert.Single(Directory.GetFiles(root, "SpielAlpha.md", SearchOption.AllDirectories));
            d.Title = "SpielBeta"; w.Show(GK); Settle();
            RealClick(w, w.Find<Button>("prog-export-bible")); Settle();
            var b = Path.Combine(Path.GetDirectoryName(a)!, "SpielBeta.md"); Assert.True(File.Exists(b));
            File.WriteAllText(a, "MEIN A"); File.WriteAllText(b, "MEIN B");
            d.Title = "SpielAlpha"; w.Show(GK); Settle();
            w.ClaudeNoClicks = true;
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf(GK)); w.Show(GK); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show(GK); Settle();
            var karten = new List<string>();
            void Titel(string t) { var tt = w.Find<TextBox>("prog-title"); tt.Focus(); tt.Text = t; w.Find<Button>("prog-export-bible").Focus(); Settle(); } // wie mit der Hand über das Titelfeld (wie T0813Korrektur1)
            async Task Antworten(Task t)
            {
                var seen = new HashSet<TextBlock>();
                for (var i = 0; i < 4000 && !t.IsCompleted; i++)
                {
                    Settle(); await Task.Delay(2);
                    var card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(c => c.Name == "claude-consent-text" && !seen.Contains(c));
                    if (card is null) continue;
                    seen.Add(card); karten.Add(card.Text ?? "");
                    var ja = karten.Count == 1;
                    if (ja) Titel((card.Text ?? "").Contains("SpielAlpha.md", StringComparison.Ordinal) ? "SpielBeta" : "SpielAlpha"); // während die erste Karte offen ist, benennt die Person das Dokument um – das Ziel ist jetzt die andere Datei
                    card.GetLogicalAncestors().OfType<Control>().First(c => c.Name == "claude-consent").GetLogicalDescendants().OfType<Button>().First(x => x.Name == (ja ? "claude-consent-yes" : "claude-consent-no")).Press();
                }
                Assert.True(t.IsCompleted, "Lauf endete nicht"); await t; Settle();
            }
            await Antworten(w.ClaudeChatSend("SpielAlpha")); // Plan-Karte zeigt „SpielAlpha.md“ (der erste Chat benennt ein Dokument nach der Bitte – deshalb heißt die Bitte wie der Titel)
            if (w.ClaudePlanPending()) { Titel("SpielBeta"); await Antworten(w.ClaudeRunPlan()); } // vor „Ausführen“ über das Titelfeld umbenannt: Karte für „SpielBeta.md“, nicht durch die Plan-Karte gedeckt
            Assert.True(karten.Count == 2, $"Karten [{string.Join(" / ", karten)}]");
            Assert.True(karten[0].Contains("SpielAlpha.md", StringComparison.Ordinal) != karten[1].Contains("SpielAlpha.md", StringComparison.Ordinal), $"Karten [{string.Join(" / ", karten)}]");
            Assert.True(karten.All(k => k.Contains("überschrieben", StringComparison.Ordinal)), $"Karten [{string.Join(" / ", karten)}]");
            Assert.Equal("MEIN A", File.ReadAllText(a)); Assert.Equal("MEIN B", File.ReadAllText(b));
        }
        finally { w.ClaudeNoClicks = false; MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }
}
