using System.IO.Compression;
using System.Text;
using Avalonia.Controls;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using AvaloniaEdit;
using Trendo.App;
using Trendo.Core.Entwickeln.Doku;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825c „Dokumentation schreiben“ vom Klick bis zur Datei.</summary>
[Collection("Claude")]
public class T0825cDoku_Ui
{
    const string K = MainWindow.DokuKey;
    static DkBuch B(ProgramDocument d) => MainWindow.DkLies(d);

    [AvaloniaFact(DisplayName = "T-0825c Doku: Über die Menüleiste Seiten anlegen, ordnen, Bausteine einfügen und prüfen; falsche Dateinamen ändern nichts")]
    public void Bauen()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var d = Open(w, K); w.Show(K); Settle(); Menue(w, K, "dk-neu"); Tippe(w, "dk-titel", "Start"); Menue(w, K, "dk-unter"); Tippe(w, "dk-titel", "Einrichten"); Tippe(w, "dk-datei", "../boese.md"); Assert.Contains("Dateiname", w.ProgramMessage(K)); Assert.Equal(("Einrichten", "s1", "seite-2.md"), (B(d).Seiten[1].Titel, B(d).Seiten[1].Unter, B(d).Seiten[1].Datei)); Tippe(w, "dk-datei", "einrichten.md");
            foreach (var c in new[] { "dk-kopf", "dk-hinweis", "dk-achtung", "dk-tabelle", "dk-code", "dk-link" }) Menue(w, K, c); var t = B(d).Seiten[1].Text; foreach (var x in new[] { "## Überschrift", "!!! note\n    ", "!!! warning", "|---|---|", "```js", "[Start](index.md)" }) Assert.Contains(x, t); Menue(w, K, "dk-pruefen"); Assert.Contains("Funde", w.ProgramMessage(K)); Assert.Equal("pruefung", B(d).Ansicht); Tap(w, "dk-zeigen-0"); Assert.Equal("schreiben", B(d).Ansicht);
            Menue(w, K, "dk-neu"); Menue(w, K, "dk-ein"); Assert.Equal("s1", B(d).Seiten[2].Unter == "s2" ? "s1" : B(d).Seiten[2].Unter); Menue(w, K, "dk-aus"); Menue(w, K, "dk-hoch"); Menue(w, K, "dk-runter"); Menue(w, K, "dk-weg"); Assert.Equal(2, B(d).Seiten.Count); Menue(w, K, "dk-frieren"); Assert.Equal("1.1", B(d).Version); foreach (var a in DokuPlan.Ansichten) Menue(w, K, "dk-v-" + a.Id); for (var i = 0; i < 60 && d.Undo(); i++) { } Assert.Empty(B(d).Seiten); w.Show(K); Settle();
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Doku: Getipptes bleibt beim Seitenwechsel, beim Wechsel des Dokuments, beim Sichern und im Export; Rückgängig erscheint im Editor")]
    public async Task Editor()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); TextEditor E() => w.Find<TextEditor>("dk-editor"); E().Document.Insert(0, "EINS\r\n\r\n"); d = w.ProgramActive(K)!; Tap(w, "prog-cmd-dk-neu"); Assert.StartsWith("EINS\n\n# Überblick", B(d).Seiten[0].Text); E().Document.Text = "ZWEI"; var e = Open(w, K, "beispiel"); Assert.Equal("ZWEI", B(d).Seiten[4].Text); Assert.StartsWith("# Überblick", B(e).Seiten[0].Text); E().Document.Text = "# DREI\n\nInhalt"; w.ProgramAutosaveAll(); Assert.Equal("# DREI\n\nInhalt", B(e).Seiten[0].Text);
            e.Undo(); w.Show(K); Settle(); Assert.StartsWith("# Überblick", E().Document.Text); E().Document.Text = "# VIER\n\nInhalt"; using var z = ZipFile.OpenRead(await Exportiere(w, K, "web")); using var r = new StreamReader(z.GetEntry("index.html")!.Open()); Assert.Contains("VIER", r.ReadToEnd());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Doku: Ein Klick auf den Verweis in der Vorschau öffnet die Seite, ein Klick daneben nicht")]
    public void Verweis()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); w.Find<TextEditor>("dk-editor").Document.Text = "# Los\n\nLies zuerst [die Einrichtung](einrichtung.md) und dann weiter."; w.ProgramAutosaveAll(); w.Show(K); Settle(); var ziel = B(d).Seiten.First(s => s.Datei == "einrichtung.md").Id; var vorher = B(d).Aktiv; Assert.NotEqual(ziel, vorher);
            void Klick(int zeichen) { var t = w.GetVisualDescendants().OfType<TextBlock>().First(x => x.Inlines is { Count: > 1 } && x.Inlines.Text!.StartsWith("Lies zuerst")); t.BringIntoView(); Settle(); var p = t.TranslatePoint(t.TextLayout.HitTestTextPosition(zeichen).Center, w)!.Value; w.MouseDown(p, MouseButton.Left); w.MouseUp(p, MouseButton.Left); Settle(); }
            Klick(3); Assert.Equal(vorher, B(d).Aktiv); Klick(20); Assert.Equal(ziel, B(d).Aktiv);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Doku: Gerüst, Ordner und Bild einlesen; Einlesen ersetzt kein Dokument, kaputte Dateien ändern nichts; alle Exporte entstehen")]
    public async Task Einlesen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, K, "beispiel"); var o = Path.Combine(root, "projekt"); Directory.CreateDirectory(Path.Combine(o, "docs")); File.WriteAllText(Path.Combine(o, "a.py"), "def hallo():\n    \"\"\"Grüßt.\"\"\"\n"); File.WriteAllText(Path.Combine(o, "docs", "index.md"), "# Fremd\n\n<script>alert(1)</script>"); await w.DkProjekt(d, o); Assert.Contains("1 Dateien mit 1", w.ProgramMessage(K)); Assert.Contains("Grüßt.", B(d).Seiten[^1].Text); var vor = d.Data.ToJsonString(); await w.DkEinlesen(d, o); Assert.Equal(vor, d.Data.ToJsonString()); var neu = w.ProgramActive(K)!; Assert.NotSame(d, neu); Assert.Equal("Fremd", B(neu).Seiten.Single().Titel); w.Show(K); Settle(); await w.DkEinlesen(neu, Path.Combine(root, "gibt-es-nicht")); Assert.Single(B(neu).Seiten);
            var f = Path.Combine(root, "Mein Bild.png"); File.WriteAllBytes(f, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==")); w.DkBild(neu, f); Assert.Contains("![mein bild](../bilder/mein-bild.png)", B(neu).Seiten[0].Text); File.WriteAllText(f, "<svg onload=alert(1)></svg>            "); Assert.ThrowsAny<Exception>(() => w.DkBild(neu, f)); Assert.Single(B(neu).Bilder); w.Show(K); Settle();
            var r = await T0825cHilfe.Alle(w, K, "web", "pdf", "github", "mkdocs", "bericht"); Assert.StartsWith("%PDF", File.ReadAllText(r["pdf"], Encoding.Latin1)); using var z = ZipFile.OpenRead(r["web"]); Assert.Contains(z.Entries, e => e.FullName == "bilder/mein-bild.png"); using var m = ZipFile.OpenRead(r["mkdocs"]); Assert.Contains(m.Entries, e => e.FullName == "mkdocs.yml"); Assert.Contains("Prüfbericht", File.ReadAllText(r["bericht"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c Doku: Claude legt über die echte Brücke eine Seite an, ändert Text, speichert und exportiert")]
    public Task Claude_baut() => T0825cHilfe.ClaudeBaut(K, "beispiel", "dk-neu", "seiten", "seiten/0/text", "web", f => { using var z = ZipFile.OpenRead(f); using var r = new StreamReader(z.GetEntry("index.html")!.Open()); Assert.Contains("von-claude", r.ReadToEnd()); });

    [AvaloniaFact(DisplayName = "T-0825c Doku Gegenprobe: Notiz, Freigabe, Bilder, eingefrorene Versionen und Einlesen bleiben für Claude gesperrt")]
    public Task Claude_grenzen() => T0825cHilfe.ClaudeGrenzen(K, "beispiel", [("notiz", "\"x\""), ("freigabe", "true"), ("bilder", "[{\"datei\":\"bilder/x.png\",\"daten\":\"iVBORw0KGgoAAAANSUhEUgAA\"}]"), ("versionen/0/seiten/0/text", "\"x\""), ("versionen", "[]"), ("seiten/0/datei", "\"../x.md\"")], ["dk-projekt", "dk-ordner", "dk-bild"]);

    [AvaloniaFact(DisplayName = "T-0825c Doku: Claude sieht eingelesene Seiten erst nach Freigabe und ändert sie vorher nicht; Bilder sieht Claude nie")]
    public void Sicht()
    {
        var b = DokuPlan.Beispiel(); b.Notiz = "GEHEIM"; DokuPlan.Neu(b, "Akte", "", "GEHEIM", null, true); b.Bilder = [new() { Datei = "bilder/x.png", Daten = "iVBORw0KGgoAAAANSUhEUgAA" }]; var j = DokuPlan.Json(b); var s = MainWindow.DkKiSicht(j); Assert.DoesNotContain("GEHEIM", s.ToJsonString()); Assert.DoesNotContain("iVBOR", s.ToJsonString()); Assert.NotNull(s["sicht"]); Assert.Null(MainWindow.DkKiSicht(DokuPlan.Json(DokuPlan.Beispiel()))["sicht"]);
        b.Seiten[^1].Text = "neu"; Assert.NotNull(MainWindow.DkClaudeCheck(j, DokuPlan.Json(b))); b.Seiten[^1].Fremd = false; Assert.NotNull(MainWindow.DkClaudeCheck(j, DokuPlan.Json(b))); j["freigabe"] = true; b.Freigabe = true; Assert.Null(MainWindow.DkClaudeCheck(j, DokuPlan.Json(b))); j["notiz"] = ""; Assert.Contains("GEHEIM", MainWindow.DkKiSicht(j).ToJsonString());
    }

    [AvaloniaFact(DisplayName = "T-0825c Doku: Die lokale KI legt eine Seite erst nach Ja an, Vorhandenes bleibt, Notizen gehen nicht an die KI")]
    public async Task Ki()
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, K, Plan("seite.anlegen", new() { ["titel"] = "Sicherung", ["text"] = "So sicherst du deine Notizen.", ["abschnitte"] = "Einzeln; Alle zusammen" }), "Leg bitte eine Seite an, wie man die Notizen sichert", x => x["notiz"] = "GEHEIM-77", d => { Assert.Equal(5, B(d).Seiten.Count); Assert.Contains("## Alle zusammen", B(d).Seiten[4].Text); }); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825c ECHT: lokale KI in „Dokumentation schreiben“")]
    public Task Echt_ki() => T0825cHilfe.Echt(K, "Dokumentation schreiben", "ki-doku.md", "Leg bitte eine Seite an, wie man alle Notizen in der App sichert", d => { var s = B(d).Seiten; Assert.Equal(5, s.Count); Assert.Contains("\n## ", s[4].Text); return $"Neue Seite: {s[4].Titel}\n\n```\n{s[4].Text}\n```"; });
}
