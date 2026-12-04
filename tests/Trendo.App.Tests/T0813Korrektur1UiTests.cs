using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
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

/// <summary>T-0813 Korrekturrunde 1 (Gegenprüfung): S1 Exporte schreiben nicht nur „Titel + Endung“, S2 Plan-Weg prüft vor jedem Klick neu,
/// M2 Editor-Speichern nach Claudes Änderung. Echter Claude-Weg (Brücke bzw. Plan im Claude-Bereich, echte Karte), echte Dateien im Testordner.</summary>
[Collection("Claude")]
public class T0813Korrektur1_Ui
{
    const string GK = "spiele-programm";

    static async Task<ProgramDocument> Programm(MainWindow w, string key, string vorlage)
    {
        w.Show(key); var d = w.ProgramNew(key, vorlage); w.Show(key); Settle(); await Task.Yield();
        return d;
    }

    [AvaloniaFact(DisplayName = "T-0813 K1 S1 Rezepte „Kochbuch“: schreibt „Titel – Kochbuch.pdf“ – liegt diese Datei schon da, fragt Claude (Nein → byte-gleich, Ja → neu geschrieben)")]
    public async Task Kochbuch_export_overwrite_asks()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var d = await Programm(w, MainWindow.RzKey, "beispiel");
            var m = await PlatteE2E.Bridge(w, MainWindow.RzKey, Path.Combine(root, "bruecke"));
            var neu = await PlatteE2E.Klick(w, m, "prog-export-kochbuch", ja: false); // noch nicht da: neue Datei, keine Rückfrage
            Assert.False(neu.Failed, neu.Text); Assert.Empty(neu.Karten);
            var file = Assert.Single(Directory.GetFiles(root, "* – Kochbuch.pdf", SearchOption.AllDirectories));
            File.WriteAllText(file, "MEINE ÄNDERUNGEN AM KOCHBUCH");
            var nein = await PlatteE2E.Nein(w, m, "prog-export-kochbuch", Path.GetFileName(file), Path.GetDirectoryName(file)!);
            Assert.Contains("überschrieben", nein.Karte);
            await PlatteE2E.Ja(w, m, "prog-export-kochbuch", Path.GetFileName(file));
            Assert.NotEqual("MEINE ÄNDERUNGEN AM KOCHBUCH", File.ReadAllText(file));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K1 S1 Grundriss „3D (OBJ)“: schreibt .obj UND .mtl – ist nur die .mtl schon da, fragt Claude und nennt sie (Nein → byte-gleich, Ja → neu)")]
    public async Task Obj_mtl_export_overwrite_asks()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var d = await Programm(w, "architektur", "wohnung");
            var m = await PlatteE2E.Bridge(w, "architektur", Path.Combine(root, "bruecke"));
            var erst = await PlatteE2E.Klick(w, m, "prog-export-obj", ja: false); // noch nichts da: .obj und .mtl neu, keine Rückfrage
            Assert.False(erst.Failed, erst.Text); Assert.Empty(erst.Karten);
            var obj = Assert.Single(Directory.GetFiles(root, "*.obj", SearchOption.AllDirectories)); var mtl = Path.ChangeExtension(obj, ".mtl");
            Assert.True(File.Exists(mtl));
            File.Delete(obj); File.WriteAllText(mtl, "MEINE MATERIALIEN"); // nur die Materialdatei liegt da (z. B. von der Person angepasst)
            var nein = await PlatteE2E.Nein(w, m, "prog-export-obj", Path.GetFileName(mtl), Path.GetDirectoryName(mtl)!);
            Assert.Contains("überschrieben", nein.Karte); Assert.False(File.Exists(obj));
            await PlatteE2E.Ja(w, m, "prog-export-obj", Path.GetFileName(mtl));
            Assert.NotEqual("MEINE MATERIALIEN", File.ReadAllText(mtl)); Assert.True(File.Exists(obj));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K1 S1 Werkzeug „exportieren“ mit Einkaufsliste: „Liste – Einkaufsliste.txt“ ist schon da – sie bleibt byte-gleich, Claude bekommt einen freien Namen")]
    public async Task Mcp_export_liste_never_overwrites()
    {
        var (w, _, root) = Ui.Open();
        var folder = Path.Combine(root, "projekt"); Directory.CreateDirectory(folder);
        try
        {
            w.Show(MainWindow.RzKey); Settle();
            var m = w.ClaudeBridgeForTest(folder, MainWindow.RzKey, "chat-1");
            var open = await PlatteE2E.Rufe(w, m, "programm_oeffnen", new JsonObject { ["programm"] = MainWindow.RzKey, ["vorlage"] = "beispiel", ["neu"] = true }, false);
            Assert.False(open.Failed, open.Text);
            var mine = Path.Combine(folder, "Liste – Einkaufsliste.txt"); File.WriteAllText(mine, "MEINE LISTE");
            var r = await PlatteE2E.Rufe(w, m, "exportieren", new JsonObject { ["format"] = "liste-txt", ["datei"] = "Liste.txt" }, false);
            Assert.False(r.Failed, r.Text);
            Assert.Equal("MEINE LISTE", File.ReadAllText(mine));
            Assert.True(File.Exists(Path.Combine(folder, "Liste (2) – Einkaufsliste.txt")), "freier Name fehlt: " + string.Join(", ", Directory.GetFiles(folder).Select(Path.GetFileName)));
        }
        finally { w.Close(); }
    }

    static async Task Pumpe(MainWindow w, Task t, bool ja, List<string> karten)
    {
        var seen = new HashSet<TextBlock>();
        for (var i = 0; i < 4000 && !t.IsCompleted; i++)
        {
            Settle(); await Task.Delay(2);
            var card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(c => c.Name == "claude-consent-text" && !seen.Contains(c));
            if (card is null) continue;
            seen.Add(card); karten.Add(card.Text ?? "");
            card.GetLogicalAncestors().OfType<Control>().First(c => c.Name == "claude-consent").GetLogicalDescendants().OfType<Button>().First(b => b.Name == (ja ? "claude-consent-yes" : "claude-consent-no")).Press();
        }
        Assert.True(t.IsCompleted, "Lauf endete nicht");
        await t; Settle();
    }

    [AvaloniaFact(DisplayName = "T-0813 K1 S2 Plan-Weg: Schritt 1 setzt den alten Titel, Schritt 2 exportiert – direkt vor dem Klick wird neu geprüft: die bearbeitete Exportdatei wird nur nach „Ja, machen“ überschrieben")]
    public async Task Plan_rechecks_export_before_click()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        string alt = "";
        MainWindow.ClaudeRunOverride = (_, _, line, _) =>
        {
            var text = $"Ich exportiere die Spielbeschreibung.\n[[trendo:feld | prog-title | {alt}]]\n[[trendo:klick | prog-export-bible]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        try
        {
            var d = await Programm(w, GK, "retro-plattform");
            alt = d.Title;
            var before = Directory.GetFiles(root, "*.md", SearchOption.AllDirectories).ToHashSet();
            var b = w.Find<Button>("prog-export-bible"); b.BringIntoView(); Settle(); RealClick(w, w.Find<Button>("prog-export-bible")); Settle(); // eigener Export der Person
            var file = Assert.Single(Directory.GetFiles(root, "*.md", SearchOption.AllDirectories).Where(f => !before.Contains(f)));
            File.WriteAllText(file, "MEINE BEARBEITETE SPIELBESCHREIBUNG");
            d.Title = "Mein neues Spiel"; w.Show(GK); Settle(); // die Person hat ihr Dokument umbenannt – beim Planen gibt es „Mein neues Spiel.md“ noch nicht
            Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(file)!, "Mein neues Spiel.md")));
            w.ClaudeNoClicks = true;
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf(GK)); w.Show(GK); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show(GK); Settle();
            foreach (var ja in new[] { false, true })
            {
                // die Person benennt ihr Dokument (wieder) um – über das Titelfeld wie mit der Hand
                var tt = w.Find<TextBox>("prog-title"); tt.Focus(); tt.Text = "Mein neues Spiel"; w.Find<Button>("prog-export-bible").Focus(); Settle(); w.Show(GK); Settle();
                Assert.Equal("Mein neues Spiel", w.ProgramActive(GK)!.Title);
                var karten = new List<string>();
                await Pumpe(w, w.ClaudeChatSend("Exportiere die Spielbeschreibung"), ja, karten);
                if (w.ClaudePlanPending()) await Pumpe(w, w.ClaudeRunPlan(), ja, karten); // Plan mit Knopf: „Ausführen“
                Assert.True(karten.Count(k => k.Contains("überschrieben", StringComparison.Ordinal)) == 1, $"Karten [{string.Join(" / ", karten)}], Titel „{w.ProgramActive(GK)?.Title}“");
                var karte = karten.Single(k => k.Contains("überschrieben", StringComparison.Ordinal));
                Assert.Contains(Path.GetFileName(file), karte); Assert.StartsWith("⚠ Claude möchte", karte);
                if (!ja) Assert.Equal("MEINE BEARBEITETE SPIELBESCHREIBUNG", File.ReadAllText(file));
                else Assert.NotEqual("MEINE BEARBEITETE SPIELBESCHREIBUNG", File.ReadAllText(file));
                Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Control>(), c => c.Name == "claude-consent");
            }
        }
        finally { w.ClaudeNoClicks = false; MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }

    static async Task Run(Task t) { while (!t.IsCompleted) { Settle(); await Task.Delay(5); } await t; }

    [AvaloniaFact(DisplayName = "T-0813 K1 M2 Editor: Claude ändert den Text und drückt „Speichern“ – Karte nennt die Datei (Nein → byte-gleich, Ja → gespeichert); ohne Änderung durch Claude keine Rückfrage")]
    public async Task Editor_save_after_claude_edit_asks()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var notiz = Path.Combine(user, "notiz.txt"); File.WriteAllText(notiz, "ORIGINAL");
            w.EditorOpen(notiz); w.Show("editor"); Settle();
            var m = await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke"));
            var f = await PlatteE2E.Feld(w, m, "ed-text", "VON CLAUDE GEÄNDERT");
            Assert.False(f.Failed, f.Text);
            foreach (var knopf in new[] { "ed-save", "ed-saveas" })
            {
                var nein = await PlatteE2E.Nein(w, m, knopf, "notiz.txt", user);
                Assert.Contains("ersetzt", nein.Karte); Assert.Contains("Claude geändert", nein.Karte);
            }
            Assert.Equal("ORIGINAL", File.ReadAllText(notiz));
            await PlatteE2E.Ja(w, m, "ed-save", "notiz.txt");
            Assert.Equal("VON CLAUDE GEÄNDERT", File.ReadAllText(notiz));
            // danach: nur die Person ändert – Claudes „Speichern“ speichert ihre eigene offene Datei ohne Rückfrage (Ausnahme wie bisher)
            w.Find<TextBox>("ed-text").Text = "VON DER PERSON"; Settle();
            var eigen = await PlatteE2E.Klick(w, m, "ed-save", ja: false);
            Assert.False(eigen.Failed, eigen.Text); Assert.Empty(eigen.Karten);
            Assert.Equal("VON DER PERSON", File.ReadAllText(notiz));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 Korrektur 1 (M1): Knöpfe, die aus eingetipptem Text einen Dateinamen bilden (Typst-Brief, DIN-Brief, SRT-Kopie), ersetzen keine frühere Datei – freier Name „…-2“")]
    public async Task Typed_name_buttons_never_overwrite()
    {
        var exe = Path.Combine(Path.GetTempPath(), "trendo-t0813-typst-" + Guid.NewGuid().ToString("N") + ".exe"); File.WriteAllText(exe, "x");
        MainWindow.ToolExeOverride["typst"] = exe;
        MainWindow.ToolRunOverride = (_, a, _) => { File.WriteAllText(a[4], "%PDF-1.7 NEU"); return new Cli.Result(0, "", ""); };
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        try
        {
            // Typst-Brief über den Claude-Weg: zweimal derselbe Titel – der erste Brief bleibt
            w.Show("doku-schreiben"); Settle();
            var m = await PlatteE2E.Bridge(w, "doku-schreiben", Path.Combine(root, "bruecke"));
            w.Find<TextBox>("typst-title").Text = "Angebot Garten"; Settle(); // Titel tippt die Person (die Karte baut nach Claudes Feld neu auf)
            var erst = await PlatteE2E.Klick(w, m, "typst-run", ja: false); Assert.False(erst.Failed, erst.Text);
            var dir = (string)typeof(MainWindow).GetProperty("DokuOut", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(w)!; var pdf = Path.Combine(dir, "Angebot-Garten.pdf"); var typ = Path.Combine(dir, "Angebot-Garten.typ");
            Assert.True(File.Exists(pdf), w.TypstMessage);
            File.WriteAllText(pdf, "ALTER BRIEF"); File.WriteAllText(typ, "ALTE QUELLE");
            w.Find<TextBox>("typst-title").Text = "Angebot Garten"; Settle(); // nach dem Setzen baut die Karte neu auf (Felder leer) – Titel erneut tippen
            var zweit = await PlatteE2E.Klick(w, m, "typst-run", ja: false); Assert.False(zweit.Failed, zweit.Text);
            Assert.Equal("ALTER BRIEF", File.ReadAllText(pdf)); Assert.Equal("ALTE QUELLE", File.ReadAllText(typ));
            Assert.True(File.Exists(Path.Combine(dir, "Angebot-Garten-2.pdf")), w.TypstMessage);
            PlatteE2E.End();

            // DIN-Brief (gleiche Methode wie der Knopf din-run): gleicher Betreff zweimal
            Assert.NotNull(w.TypstDinLetter("Erika Muster\nMusterweg 1\n12345 Musterstadt", "Max Beispiel GmbH\n54321 Beispielort", "Termin", "Text", false));
            var din = Path.Combine(dir, "brief-Termin.pdf"); File.WriteAllText(din, "ALTER DIN-BRIEF");
            Assert.NotNull(w.TypstDinLetter("Erika Muster\nMusterweg 1\n12345 Musterstadt", "Max Beispiel GmbH\n54321 Beispielort", "Termin", "Text", false));
            Assert.Equal("ALTER DIN-BRIEF", File.ReadAllText(din)); Assert.True(File.Exists(Path.Combine(dir, "brief-Termin-2.pdf")));

            // SRT-Kopie (Knopf bc-srt, Seitenleiste des Sendeablaufs): eine frühere „.versetzt.srt“ neben der eingetippten Datei bleibt
            var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
            var srt = Path.Combine(user, "folge.srt"); File.WriteAllText(srt, "1\n00:00:01,000 --> 00:00:02,000\nHallo\n");
            var alt = Path.Combine(user, "folge.versetzt.srt"); File.WriteAllText(alt, "ALTE KOPIE");
            w.Show("sendung"); Settle();
            w.Find<TextBox>("bc-srt-path").Text = srt; w.Find<Button>("bc-srt").Press(); Settle();
            Assert.Equal("ALTE KOPIE", File.ReadAllText(alt));
            Assert.Contains("00:00:01,000", File.ReadAllText(Path.Combine(user, "folge.versetzt-2.srt")));
        }
        finally { PlatteE2E.End(); w.Close(); MainWindow.ToolExeOverride.Clear(); MainWindow.ToolRunOverride = null; File.Delete(exe); }
    }
}
