using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Tests;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825n: Ein eigenes Server- oder Spiele-Server-Dokument behält seine Kennung, auf welchem Weg es auch gespeichert wurde.
/// Kopie, „Speichern unter“ und fremde Datei bekommen weiter eine neue.</summary>
[Collection("Claude")]
public class T0825nKennung_Ui
{
    static string Kenn(ProgramDocument d) => (string?)d.Data["kennung"] ?? "";
    public static TheoryData<string> Studios => [MainWindow.SpielserverKey, MainWindow.ServerKey];

    static void Mit(string K, Action<MainWindow, Func<string, string>, Action, Action> tun)
    {
        var (w, _, root) = Ui.Open();
        try { tun(w, n => Path.Combine(root, n + ".tdoc"), () => { w.Show(K); Settle(); }, () => { while (w.ProgramActive(K) is { } x) w.ProgramDocs(K).Remove(x); }); }
        finally { w.Close(); }
    }
    /// <summary>Anlegen, zeigen, speichern, zeigen: der Ausgangsstand jedes Tests.</summary>
    static ProgramDocument Anlegen(MainWindow w, string K, Func<string, string> F, Action zeig) { var a = Open(w, K, "beispiel"); zeig(); w.ProgramSave(K, F("a")); zeig(); return a; }

    [AvaloniaTheory(DisplayName = "T-0825n: Ohne Anzeige geändert, gespeichert und wieder geöffnet: die Kennung bleibt"), MemberData(nameof(Studios))]
    public void Ohne_Anzeige(string K) => Mit(K, (w, F, zeig, zu) =>
    {
        var a = Anlegen(w, K, F, zeig); var k = Kenn(a);
        w.Show("start"); Settle(); a.Edit("von außen", x => x["notiz"] = "geändert ohne Anzeige"); w.ProgramSave(K); Settle(); zu();
        var b = w.ProgramOpen(K, F("a")); zeig(); Assert.Equal(k, Kenn(b)); Assert.True(w.EwVertraut(b)); Assert.Equal("geändert ohne Anzeige", (string?)b.Data["notiz"]);
        // zweite Runde: im Studio geändert und sofort gespeichert, ohne neu zu zeichnen
        b.Edit("im Studio", x => x["notiz"] = "zweite Änderung"); w.ProgramSave(K); zu(); var c = w.ProgramOpen(K, F("a")); zeig(); Assert.Equal(k, Kenn(c)); Assert.True(w.EwVertraut(c));
    });

    [AvaloniaTheory(DisplayName = "T-0825n: Ohne Anzeige geändert, gespeichert, dann verschoben: die Kennung bleibt"), MemberData(nameof(Studios))]
    public void Verschoben(string K) => Mit(K, (w, F, zeig, zu) =>
    {
        var a = Anlegen(w, K, F, zeig); var k = Kenn(a);
        w.Show("start"); Settle(); a.Edit("von außen", x => x["notiz"] = "vor dem Umzug"); w.ProgramSave(K); zu();
        File.Move(F("a"), F("umgezogen")); var b = w.ProgramOpen(K, F("umgezogen")); zeig(); Assert.Equal(k, Kenn(b));
    });

    [AvaloniaTheory(DisplayName = "T-0825n: Nach dem Autospeichern einer Änderung ohne Anzeige bleibt die Kennung"), MemberData(nameof(Studios))]
    public void Autospeichern(string K) => Mit(K, (w, F, zeig, zu) =>
    {
        var a = Anlegen(w, K, F, zeig); var k = Kenn(a); var vorher = w.AutoSaveDocs; w.AutoSaveDocs = true;
        try
        {
            w.Show("start"); Settle(); a.Edit("von außen", x => x["notiz"] = "automatisch gespeichert"); Assert.True(w.ProgramAutoSave(K, a)); zu();
            var b = w.ProgramOpen(K, F("a")); zeig(); Assert.Equal("automatisch gespeichert", (string?)b.Data["notiz"]); Assert.Equal(k, Kenn(b)); Assert.True(w.EwVertraut(b));
        }
        finally { w.AutoSaveDocs = vorher; }
    });

    [AvaloniaTheory(DisplayName = "T-0825n: Claude ändert und speichert über die echte Brücke von einer anderen Seite aus: die Kennung bleibt", Timeout = 120_000), MemberData(nameof(Studios))]
    public async Task Bruecke(string K)
    {
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc"); void Zu() { while (w.ProgramActive(K) is { } x) w.ProgramDocs(K).Remove(x); }
            var a = Open(w, K, "beispiel"); w.Show(K); Settle(); w.ProgramSave(K, F("a")); w.Show(K); Settle(); var k = Kenn(a);
            var feld = K == MainWindow.ServerKey ? "projekt" : "name"; var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); w.Show("start"); Settle();
            var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["programm"] = K, ["pfad"] = feld, ["wert"] = "von-claude" }, true); Assert.False(r.Failed, r.Text);
            r = await PlatteE2E.Rufe(w, m, "speichern", new() { ["programm"] = K }, true); Assert.False(r.Failed, r.Text); Settle();
            Assert.Equal("von-claude", (string?)JsonNode.Parse(File.ReadAllText(F("a")))!["data"]![feld]); Zu();
            var b = w.ProgramOpen(K, F("a")); w.Show(K); Settle(); Assert.Equal(k, Kenn(b));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825n Gegenprobe: Kopie, „Speichern unter“ und fremde Datei bekommen weiter eine neue Kennung"), MemberData(nameof(Studios))]
    public void Gegenprobe(string K) => Mit(K, (w, F, zeig, zu) =>
    {
        var a = Anlegen(w, K, F, zeig); var k = Kenn(a);
        w.Show("start"); Settle(); a.Edit("von außen", x => x["notiz"] = "eigen"); w.ProgramSave(K); zu();
        File.Copy(F("a"), F("kopie")); var c = w.ProgramOpen(K, F("kopie")); zeig(); Assert.NotEqual(k, Kenn(c)); zu();
        var b = w.ProgramOpen(K, F("a")); zeig(); Assert.Equal(k, Kenn(b)); w.ProgramSave(K, F("unter")); zeig(); Assert.NotEqual(k, Kenn(b)); zu();
        // fremde Datei: gleiche Kennung, anderer Inhalt, mit dem Merkmal der eigenen Datei
        var j = JsonNode.Parse(File.ReadAllText(F("a")))!; j["data"]!["notiz"] = "von woanders"; File.WriteAllText(F("a"), j.ToJsonString());
        var f = w.ProgramOpen(K, F("a")); zeig(); Assert.NotEqual(k, Kenn(f)); Assert.False(w.EwVertraut(f));
    });

    [AvaloniaFact(DisplayName = "T-0825n: Nach „Speichern unter“ zeigt der Spiele-Server, dass noch der Server des Originals läuft; Spieler löschen trifft nichts davon, Stoppen beendet ihn", Timeout = 120_000)]
    public async Task Alter_Spielserver()
    {
        const string K = MainWindow.SpielserverKey;
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc");
            var a = Open(w, K, "beispiel"); a.Edit("Test", x => { foreach (var l in x["listen"]!.AsArray()) { l!["minSekunden"] = 0; l["jeSekunde"] = 0; } }); w.Show(K); Settle(); w.ProgramSave(K, F("original")); w.Show(K); Settle(); await w.GsStart(a);
            var s = w.GsServer(a)!; var (id, _, _) = s.Buch.Anmelden("Ada"); s.Buch.Melden(id, s.Buch.Lauf(id, "punkte"), 120);
            w.ProgramSave(K, F("unter")); w.Show(K); Settle();
            Assert.True(w.GsAltLaeuft(a)); Assert.Null(w.GsServer(a)); Assert.NotNull(w.Find<Button>("gs-alt-stopp"));
            Assert.ThrowsAny<InvalidOperationException>(() => w.GsDa(a)); Assert.Equal(120, Assert.Single(s.Buch.Plaetze("punkte")).Punkte);
            await Assert.ThrowsAnyAsync<InvalidOperationException>(() => w.GsStart(a));
            w.Find<Button>("gs-alt-stopp").Press(); for (var i = 0; i < 500 && w.GsAltLaeuft(a); i++) { Settle(); await Task.Delay(10); }
            Assert.False(w.GsAltLaeuft(a)); w.Show(K); Settle(); Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Control>(), c => c.Name == "gs-alt");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825n: Nach „Speichern unter“ zeigt Server & Container, dass die Dienste des Originals noch laufen; Daten löschen trifft nichts davon, Stoppen hält genau sie an", Timeout = 120_000)]
    public async Task Alter_Server()
    {
        const string K = MainWindow.ServerKey;
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor;
            List<string> Projekte(string befehl) => [.. (File.Exists(Path.Combine(e.Ordner, "aufrufe.txt")) ? File.ReadAllLines(Path.Combine(e.Ordner, "aufrufe.txt")) : []).Select(z => JsonNode.Parse(z)!["a"]!.AsArray().Select(x => (string)x!).ToList()).Where(a => a.Contains("-p") && a.Contains(befehl)).Select(a => a[a.IndexOf("-p") + 1])];
            async Task Ja(ProgramDocument d, string art, string meldung) { w.SvFragen(d, art); w.Show(K); Settle(); await w.SvJa(d); await Until(() => w.ProgramMessage(K).Contains(meldung), 30000, () => w.ProgramMessage(K)); w.Show(K); Settle(); }
            var a = Open(w, K); w.SvNeu(a, "web"); w.Show(K); Settle(); w.ProgramSave(K, Path.Combine(root, "plan.tdoc")); w.Show(K); Settle(); await Ja(a, "start", "Alle Dienste laufen"); var original = Assert.Single(Projekte("up"));
            w.ProgramSave(K, Path.Combine(root, "unter.tdoc")); w.Show(K); Settle(); Assert.NotNull(w.Find<Button>("sv-alt-stopp"));
            await Ja(a, "daten", "gelöscht"); Assert.DoesNotContain(original, Projekte("down")); Assert.Empty(Projekte("stop"));
            w.Find<Button>("sv-alt-stopp").Press(); await Until(() => w.ProgramMessage(K).Contains("des Originals sind angehalten"), 30000, () => w.ProgramMessage(K));
            Assert.Equal(original, Assert.Single(Projekte("stop"))); w.Show(K); Settle(); Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Control>(), c => c.Name == "sv-alt");
        }
        finally { w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825n: Der Godot-Ordner von Pixel-Spiele hängt an Kennung und Datei, eine Kopie bekommt einen anderen")]
    public void Godot_Ordner()
    {
        const string K = MainWindow.PixelKey;
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc");
            var a = Open(w, K); w.Show(K); Settle(); w.ProgramSave(K, F("spiel")); var o = w.PgGodotOrdner(a); Assert.Equal(o, w.PgGodotOrdner(a));
            File.Copy(F("spiel"), F("kopie")); var c = w.ProgramOpen(K, F("kopie")); w.Show(K); Settle(); Assert.NotEqual(o, w.PgGodotOrdner(c));
            Assert.StartsWith(Path.Combine(root), o, StringComparison.OrdinalIgnoreCase);
        }
        finally { w.Close(); }
    }
}
