using System.Reflection;
using System.Text.Json.Nodes;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825m: Kopien eines Spiele-Servers arbeiten nie mit Spielerdaten, Webseiten und Schlüssel des Originals.</summary>
[Collection("Claude")]
public class T0825mKennung_Ui
{
    const string K = MainWindow.SpielserverKey;
    static string Kennung(ProgramDocument d) => MainWindow.GsLies(d).Kennung;
    static string? Schluessel(MainWindow w, ProgramDocument d) => ((TrendoCore)typeof(MainWindow).GetField("_core", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(w)!).Secrets.Get("spielserver-" + Kennung(d));
    static string Basis(string root, ProgramDocument d) => Directory.GetDirectories(root, Kennung(d), SearchOption.AllDirectories).Single(o => Path.GetFileName(Path.GetDirectoryName(o)) == "Spiele-Server");

    [AvaloniaFact(DisplayName = "T-0825m: Kopie, „Speichern unter“ und fremde Datei eines Spiele-Servers bekommen eine eigene Kennung; Verschieben und Wiederöffnen behalten sie")]
    public void Kopie()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc"); void Zeig() { w.Show(K); Settle(); } void Zu() { while (w.ProgramActive(K) is { } x) w.ProgramDocs(K).Remove(x); }
            var a = Open(w, K, "beispiel"); Zeig(); var k = Kennung(a); w.ProgramSave(K, F("a")); Zeig(); Assert.Equal(k, Kennung(a)); File.Copy(F("a"), F("kopie")); var c = w.ProgramOpen(K, F("kopie")); Zeig(); var kk = Kennung(c); Assert.NotEqual(k, kk); Assert.Contains("Kopie", w.ProgramMessage(K)); Assert.True(w.EwVertraut(c)); Assert.Equal(k, Kennung(a));
            w.ProgramSave(K); Zu(); Assert.Equal(k, Kennung(w.ProgramOpen(K, F("a")))); Zeig(); Zu(); Assert.Equal(kk, Kennung(w.ProgramOpen(K, F("kopie")))); Zeig(); Assert.Equal(kk, Kennung(w.ProgramActive(K)!)); Zu();
            File.Move(F("a"), F("umgezogen")); var z = w.ProgramOpen(K, F("umgezogen")); Zeig(); Assert.Equal(k, Kennung(z)); w.ProgramSave(K, F("neu")); Zeig(); Assert.NotEqual(k, Kennung(z)); Zu();
            // Fremde Datei: gleiche Kennung, anderer Inhalt, sogar am alten Ort
            var j = JsonNode.Parse(File.ReadAllText(F("umgezogen")))!; j["data"]!["notiz"] = "von woanders"; File.WriteAllText(F("umgezogen"), j.ToJsonString()); z = w.ProgramOpen(K, F("umgezogen")); Zeig(); Assert.NotEqual(k, Kennung(z)); Assert.False(w.EwVertraut(z));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825m: Eine kopierte Datei startet einen eigenen Spiele-Server mit eigenen Spielerdaten, eigenem www-Ordner, eigener index.html und eigenem Schlüssel; das Original bleibt unberührt", Timeout = 120_000)]
    public async Task Getrennt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc");
            var a = Open(w, K, "beispiel"); a.Edit("Test", x => { foreach (var l in x["listen"]!.AsArray()) { l!["minSekunden"] = 0; l["jeSekunde"] = 0; } }); w.Show(K); Settle(); w.ProgramSave(K, F("original")); w.Show(K); Settle(); await w.GsStart(a); var s = w.GsServer(a)!; var (id, _, _) = s.Buch.Anmelden("Erika Muster"); s.Buch.Melden(id, s.Buch.Lauf(id, "punkte"), 120);
            var ba = Basis(root, a); File.WriteAllText(Path.Combine(ba, "www", "index.html"), "meine Seite"); var schluessel = Schluessel(w, a); Assert.NotNull(schluessel);
            File.Copy(F("original"), F("kopie")); var c = w.ProgramOpen(K, F("kopie")); w.Show(K); Settle(); await w.GsStart(c); var sc = w.GsServer(c)!; Assert.NotSame(s, sc);
            Assert.NotEqual(Kennung(a), Kennung(c)); Assert.Empty(sc.Buch.Plaetze("punkte")); Assert.Equal(120, Assert.Single(s.Buch.Plaetze("punkte")).Punkte);
            var bc = Basis(root, c); Assert.NotEqual(ba, bc); Assert.Equal("meine Seite", File.ReadAllText(Path.Combine(ba, "www", "index.html"))); Assert.NotEqual("meine Seite", File.ReadAllText(Path.Combine(bc, "www", "index.html")));
            Assert.NotNull(Schluessel(w, c)); Assert.NotEqual(schluessel, Schluessel(w, c)); Assert.Equal(schluessel, Schluessel(w, a));
            var (id2, _, _) = sc.Buch.Anmelden("Zoë"); sc.Buch.Melden(id2, sc.Buch.Lauf(id2, "punkte"), 5); Assert.Equal(120, Assert.Single(s.Buch.Plaetze("punkte")).Punkte); Assert.Equal(5, Assert.Single(sc.Buch.Plaetze("punkte")).Punkte);
        }
        finally { w.Close(); }
    }
}
