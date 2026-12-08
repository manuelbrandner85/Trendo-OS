using System.Text.Json;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Korrekturrunde 4 (S1): Editor „Speichern unter“ auf eine ANDERE, vorhandene Datei. In „Professionell“ wählt die Person die Datei
/// über „Datei wählen …“, die Zuletzt-Liste oder Ziehen – sie wird dabei nicht geöffnet, der Pfad steht nur im Feld. Drückt Claude dann „Speichern unter“,
/// muss die Karte kommen und die Datei nennen – auch ohne Änderung durch Claude. Eigene offene Datei (auch anders geschrieben) bleibt ohne Karte.
/// Echter Claude-Weg (Brücke bzw. Plan im Claude-Bereich), echte Dateien im Testordner.</summary>
[Collection("Claude")]
public class T0813Korrektur4_Ui
{
    sealed record Lage(MainWindow W, TrendoMcp M, string User, string Notiz, string Andere);

    static async Task<Lage> Oeffne(bool bruecke = true)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        w.ProgramSetLevel(UserLevel.Profi); Settle();
        var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
        var notiz = Path.Combine(user, "notiz.txt"); File.WriteAllText(notiz, "NOTIZ DER PERSON");
        var andere = Path.Combine(user, "andere.txt"); File.WriteAllText(andere, "ANDERE DATEI DER PERSON");
        w.EditorOpen(notiz); w.Show("editor"); Settle();
        var m = bruecke ? await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke")) : null!;
        return new(w, m, user, notiz, andere);
    }

    static async Task Pumpe(Func<bool> fertig) { for (var i = 0; i < 500 && !fertig(); i++) { Settle(); await Task.Delay(2); } Settle(); }

    /// <summary>Die Person wählt „andere.txt“ über „Datei wählen …“ (Dateiauswahl ersetzt) – in Profi wird sie nicht geöffnet.</summary>
    static async Task Waehle(Lage l, string datei)
    {
        l.W.PickOverride = _ => Task.FromResult<string[]?>([datei]);
        var b = l.W.Find<Button>("ed-path-pick"); b.BringIntoView(); Settle(); RealClick(l.W, l.W.Find<Button>("ed-path-pick"));
        await Pumpe(() => l.W.Find<TextBox>("ed-path").Text == datei);
        l.W.PickOverride = null;
        Assert.Equal(datei, l.W.Find<TextBox>("ed-path").Text);
        Assert.Equal(l.Notiz, l.W.EdDocs.Single().Path); // nicht geöffnet – im Editor steht weiter notiz.txt
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): Person wählt die vorhandene „andere.txt“, Claude drückt „Speichern unter“ – Karte nennt sie, „Nein“ byte-gleich, „Ja“ überschreibt")]
    public async Task Saveas_foreign_existing_asks()
    {
        var l = await Oeffne();
        try
        {
            await Waehle(l, l.Andere);
            var nein = await PlatteE2E.Nein(l.W, l.M, "ed-saveas", "andere.txt", l.User);
            Assert.Contains("wird ersetzt", nein.Karte);
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
            await PlatteE2E.Ja(l.W, l.M, "ed-saveas", "andere.txt");
            Assert.Equal("NOTIZ DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): Claude änderte den Text, die Person nahm es ganz zurück, wählte dann „andere.txt“ – „Speichern unter“ fragt trotzdem")]
    public async Task Saveas_foreign_after_full_undo_asks()
    {
        var l = await Oeffne();
        try
        {
            Assert.False((await PlatteE2E.Feld(l.W, l.M, "ed-text", "VON CLAUDE")).Failed);
            l.W.Find<TextBox>("ed-text").Text = "NOTIZ DER PERSON"; Settle(); // die Person nimmt Claudes Änderung ganz zurück
            await Waehle(l, l.Andere);
            await PlatteE2E.Nein(l.W, l.M, "ed-saveas", "andere.txt", l.User);
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): „andere.txt“ aus der Zuletzt-Liste gewählt – Claudes „Speichern unter“ fragt und nennt sie")]
    public async Task Saveas_from_recent_asks()
    {
        var l = await Oeffne();
        try
        {
            await Waehle(l, l.Andere); // landet in der Zuletzt-Liste
            l.W.Find<TextBox>("ed-path").Text = ""; Settle();
            var recent = l.W.Find<Button>("ed-path-recent"); recent.BringIntoView(); Settle(); RealClick(l.W, l.W.Find<Button>("ed-path-recent"));
            MenuItem? item = null;
            await Pumpe(() => (item = FindeEintrag(l.W, "andere.txt")) is not null);
            Assert.NotNull(item);
            item!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); Settle();
            Assert.Equal(l.Andere, l.W.Find<TextBox>("ed-path").Text);
            Assert.Equal(l.Notiz, l.W.EdDocs.Single().Path);
            await PlatteE2E.Nein(l.W, l.M, "ed-saveas", "andere.txt", l.User);
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    static MenuItem? FindeEintrag(MainWindow w, string name)
    {
        IEnumerable<MenuItem> Alle() =>
            w.GetLogicalDescendants().OfType<MenuItem>()
                .Concat(w.GetVisualDescendants().OfType<MenuItem>())
                .Concat((TopLevel.GetTopLevel(w) is { } tl ? Avalonia.Controls.Primitives.OverlayLayer.GetOverlayLayer(tl)?.GetVisualDescendants().OfType<MenuItem>() : null) ?? [])
                .Concat(w.GetLogicalDescendants().OfType<Avalonia.Controls.Primitives.Popup>().SelectMany(p => p.Child?.GetLogicalDescendants().OfType<MenuItem>() ?? []));
        return Alle().FirstOrDefault(m => m.Name == "recent-item" && (m.Header as string ?? "").StartsWith(name, StringComparison.Ordinal));
    }

    [AvaloniaTheory(DisplayName = "T-0813 K4 S1 Editor (Profi): die eigene offene Datei, nur anders geschrieben (Groß/klein, „..\\“) – „Speichern unter“ ohne Karte")]
    [InlineData("gross")]
    [InlineData("punkte")]
    public async Task Saveas_own_file_other_spelling_no_card(string art)
    {
        var l = await Oeffne();
        try
        {
            var dir = Path.GetDirectoryName(l.Notiz)!;
            var anders = art == "gross" ? Path.Combine(dir.ToUpperInvariant(), "NOTIZ.TXT") : Path.Combine(dir, "..", Path.GetFileName(dir), "notiz.txt");
            Assert.NotEqual(l.Notiz, anders);
            l.W.Find<TextBox>("ed-path").Text = anders; Settle(); // wie Ziehen auf das Feld
            var r = await PlatteE2E.Klick(l.W, l.M, "ed-saveas", ja: false);
            Assert.False(r.Failed, r.Text); Assert.Empty(r.Karten);
            Assert.Equal("NOTIZ DER PERSON", File.ReadAllText(l.Notiz));
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): „Speichern unter“ auf einen neuen, nicht vorhandenen Pfad – ohne Karte, Datei entsteht")]
    public async Task Saveas_new_path_no_card()
    {
        var l = await Oeffne();
        try
        {
            var neu = Path.Combine(l.User, "neu.txt");
            l.W.Find<TextBox>("ed-path").Text = neu; Settle();
            var r = await PlatteE2E.Klick(l.W, l.M, "ed-saveas", ja: false);
            Assert.False(r.Failed, r.Text); Assert.Empty(r.Karten);
            Assert.Equal("NOTIZ DER PERSON", File.ReadAllText(neu));
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): Claude trägt keinen Pfad in „ed-path“ ein – auch nicht, wenn das Feld beschreibbar geblieben ist; die Seite bietet es Claude nicht als Feld an")]
    public async Task Claude_never_types_path()
    {
        var l = await Oeffne();
        try
        {
            var vorher = l.W.Find<TextBox>("ed-path").Text;
            var r = await PlatteE2E.Feld(l.W, l.M, "ed-path", l.Andere);
            Assert.True(r.Failed, r.Text + " | Feld=" + l.W.Find<TextBox>("ed-path").Text);
            Assert.Equal(vorher, l.W.Find<TextBox>("ed-path").Text);
            // wie ein Pfadfeld, das nicht in eine Zeile mit Auswahlknopf gesetzt werden konnte (Wrap gescheitert) und darum beschreibbar blieb
            l.W.Find<TextBox>("ed-path").IsReadOnly = false; Settle();
            var r2 = await PlatteE2E.Feld(l.W, l.M, "ed-path", l.Andere);
            Assert.True(r2.Failed, r2.Text);
            Assert.Equal(vorher, l.W.Find<TextBox>("ed-path").Text);
            Assert.DoesNotContain(l.W.ClaudeReadPage("editor")!.Fields, f => f.Name == "ed-path");
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K4 S1 Editor (Profi): neue, unbenannte Datei – Person wählt die vorhandene „andere.txt“, Claude drückt „Speichern“ – Karte, „Nein“ byte-gleich")]
    public async Task Save_unnamed_to_foreign_asks()
    {
        var l = await Oeffne();
        try
        {
            RealClick(l.W, l.W.Find<Button>("ed-new")); Settle();
            Assert.Null(l.W.EdDocs[^1].Path);
            await Waehle2(l, l.Andere);
            var nein = await PlatteE2E.Nein(l.W, l.M, "ed-save", "andere.txt", l.User);
            Assert.Contains("wird ersetzt", nein.Karte);
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
        }
        finally { PlatteE2E.End(); l.W.Close(); }
    }

    static async Task Waehle2(Lage l, string datei)
    {
        l.W.PickOverride = _ => Task.FromResult<string[]?>([datei]);
        var b = l.W.Find<Button>("ed-path-pick"); b.BringIntoView(); Settle(); RealClick(l.W, l.W.Find<Button>("ed-path-pick"));
        await Pumpe(() => l.W.Find<TextBox>("ed-path").Text == datei);
        l.W.PickOverride = null;
        Assert.Equal(datei, l.W.Find<TextBox>("ed-path").Text);
    }

    static async Task Run(Task t) { while (!t.IsCompleted) { Settle(); await Task.Delay(5); } await t; }

    [InlineData(false), InlineData(true)] // T-0825d: true = das Ziel ändert sich, während die Karte offen ist (vorher über den Export-Knopf geprüft, der nichts mehr ersetzt)
    [AvaloniaTheory(DisplayName = "T-0813 K4 S1 Editor (Profi), Plan-Weg: die Plan-Karte nennt „andere.txt wird ersetzt“; ändert die Person danach das Ziel auf eine andere vorhandene Datei, kommt vor dem Klick die Karte – „Nein“ lässt beide byte-gleich")]
    public async Task Plan_saveas_foreign_asks(bool waehrend)
    {
        var l = await Oeffne(bruecke: false);
        var w = l.W;
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        MainWindow.ClaudeStepDelay = 0;
        MainWindow.ClaudeRunOverride = (_, _, line, _) =>
        {
            var text = "Ich speichere unter dem gewählten Namen.\n[[trendo:klick | ed-saveas]]";
            static string J(object o) => JsonSerializer.Serialize(o);
            line(J(new { type = "system", subtype = "init", session_id = "s1", model = "claude" }));
            line(J(new { type = "assistant", message = new { content = new object[] { new { type = "text", text } } } }));
            line(J(new { type = "result", subtype = "success", is_error = false, result = text, session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        };
        var dritte = Path.Combine(l.User, "dritte.txt"); File.WriteAllText(dritte, "DRITTE DATEI");
        try
        {
            w.ClaudeNoClicks = true;
            await Run(w.ClaudeCheck(true));
            w.ClaudeDockToggle(w.ClaudeStudioOf("editor")); w.Show("editor"); Settle();
            if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
            w.Show("editor"); Settle();
            await Waehle(l, l.Andere); // erst nach dem Öffnen des Claude-Bereichs (Neuaufbau der Seite setzt das Feld auf die offene Datei zurück)
            var karten = new List<string>();
            async Task Antworten(Task t)
            {
                var seen = new HashSet<TextBlock>();
                for (var i = 0; i < 4000 && !t.IsCompleted; i++)
                {
                    Settle(); await Task.Delay(2);
                    var card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(c => c.Name == "claude-consent-text" && !seen.Contains(c));
                    if (card is null) continue;
                    seen.Add(card); karten.Add(card.Text ?? "");
                    var ja = waehrend && karten.Count == 1; if (ja) { w.Find<TextBox>("ed-path").Text = l.Andere; Settle(); } // dieses „Ja“ galt „dritte.txt“, nicht „andere.txt“
                    card.GetLogicalAncestors().OfType<Control>().First(c => c.Name == "claude-consent").GetLogicalDescendants().OfType<Button>().First(x => x.Name == (ja ? "claude-consent-yes" : "claude-consent-no")).Press();
                }
                Assert.True(t.IsCompleted, "Lauf endete nicht"); await t; Settle();
            }
            await Antworten(w.ClaudeChatSend("Speichere unter dem gewählten Namen"));
            Assert.True(w.ClaudePlanPending(), $"Plan sollte auf „Ausführen“ warten – Karten [{string.Join(" / ", karten)}]");
            var schritt = w.GetLogicalDescendants().OfType<TextBlock>().First(t => t.Name == "claude-plan-step-0").Text ?? "";
            Assert.Contains("andere.txt", schritt); Assert.Contains("ersetzt", schritt);
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
            // die Person wählt nach dem Planen eine andere vorhandene Datei – die Plan-Karte deckt das nicht
            l.W.Find<TextBox>("ed-path").Text = dritte; Settle();
            await Antworten(w.ClaudeRunPlan());
            Assert.True(karten.Count(k => k.Contains("dritte.txt", StringComparison.Ordinal) && k.Contains("ersetzt", StringComparison.Ordinal)) == 1, $"Karten [{string.Join(" / ", karten)}]");
            Assert.Equal("ANDERE DATEI DER PERSON", File.ReadAllText(l.Andere));
            Assert.Equal("DRITTE DATEI", File.ReadAllText(dritte));
        }
        finally { w.ClaudeNoClicks = false; MainWindow.ClaudeStepDelay = 350; MainWindow.ClaudeStatusOverride = null; MainWindow.ClaudeRunOverride = null; w.Close(); }
    }
}
