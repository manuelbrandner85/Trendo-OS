using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Programs;
using Trendo.Core.Tests;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825k Abschnitt A: „Server &amp; Container“ trifft nur das eigene Projekt. Betrieb mit einem Ersatz für Docker.</summary>
[Collection("Claude")]
public class T0825kServer_Ui
{
    const string K = MainWindow.ServerKey;
    static string Kennung(ProgramDocument d) => MainWindow.SvLies(d).Kennung;
    static List<JsonArray> Rufe(string ordner) => File.Exists(Path.Combine(ordner, "aufrufe.txt")) ? [.. File.ReadAllLines(Path.Combine(ordner, "aufrufe.txt")).Select(z => JsonNode.Parse(z)!["a"]!.AsArray())] : [];
    /// <summary>Projektnamen, mit denen Docker aufgerufen wurde.</summary>
    static List<string> Projekte(string ordner, string befehl) => [.. Rufe(ordner).Select(a => a.Select(x => (string)x!).ToList()).Where(a => a.Contains("-p") && a.Contains(befehl)).Select(a => a[a.IndexOf("-p") + 1])];
    static string Frage(MainWindow w) => string.Concat(w.Find<Control>("sv-frage").GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text));
    static async Task Ja(MainWindow w, ProgramDocument d, string art, string meldung) { w.SvFragen(d, art); w.Show(K); Settle(); await w.SvJa(d); await Until(() => w.ProgramMessage(K).Contains(meldung), 30000, () => w.ProgramMessage(K)); w.Show(K); Settle(); }

    [AvaloniaFact(DisplayName = "T-0825k S1: Zwei Pläne mit gleichem Projektnamen sind in Docker getrennt; Löschen im zweiten trifft den ersten nicht, auch nicht nach dem Umbenennen")]
    public async Task Getrennt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor;
            var a = Open(w, K); w.SvNeu(a, "web"); await Ja(w, a, "start", "Alle Dienste laufen"); var b = w.ProgramNew(K, "leer"); w.SvNeu(b, "web"); Assert.Equal(MainWindow.SvLies(a).Projekt, MainWindow.SvLies(b).Projekt); await Ja(w, b, "daten", "gelöscht");
            Assert.NotEqual(Assert.Single(Projekte(e.Ordner, "up")), Assert.Single(Projekte(e.Ordner, "down"))); await Ja(w, b, "start", "Alle Dienste laufen"); b.Edit("Name", x => x["projekt"] = "anders"); await Ja(w, b, "stopp", "angehalten"); Assert.Equal(Projekte(e.Ordner, "up")[1], Assert.Single(Projekte(e.Ordner, "stop")));
        }
        finally { w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k S1: Kopie, „Speichern unter“ und fremde Datei bekommen eine eigene Kennung; Verschieben und Wiederöffnen behalten sie")]
    public void Kopie()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            string F(string n) => Path.Combine(root, n + ".tdoc"); void Zeig() { w.Show(K); Settle(); } void Zu() { while (w.ProgramActive(K) is { } x) { w.ProgramDocs(K).Remove(x); } }
            var a = Open(w, K); w.SvNeu(a, "db"); Zeig(); var k = Kennung(a); w.ProgramSave(K, F("a")); Zeig(); Assert.Equal(k, Kennung(a)); File.Copy(F("a"), F("kopie")); var c = w.ProgramOpen(K, F("kopie")); Zeig(); var kk = Kennung(c); Assert.NotEqual(k, kk); Assert.Contains("Kopie", w.ProgramMessage(K)); Assert.True(w.EwVertraut(c)); Assert.Equal(k, Kennung(a));
            c.Undo(); Zeig(); Assert.Equal(kk, Kennung(c)); w.ProgramSave(K); Zu(); var z = w.ProgramOpen(K, F("a")); Zeig(); Assert.Equal(k, Kennung(z)); Zu(); Assert.Equal(kk, Kennung(w.ProgramOpen(K, F("kopie")))); Zeig(); Assert.Equal(kk, Kennung(w.ProgramActive(K)!)); Zu();
            File.Move(F("a"), F("umgezogen")); z = w.ProgramOpen(K, F("umgezogen")); Zeig(); Assert.Equal(k, Kennung(z)); w.ProgramSave(K, F("neu")); Zeig(); Assert.NotEqual(k, Kennung(z)); Zu();
            // Fremde Datei: gleiche Kennung, anderer Inhalt, sogar am alten Ort
            var j = JsonNode.Parse(File.ReadAllText(F("umgezogen")))!; j["data"]!["dienste"]![0]!["abbild"] = "boese:1"; File.WriteAllText(F("umgezogen"), j.ToJsonString()); z = w.ProgramOpen(K, F("umgezogen")); Zeig(); Assert.NotEqual(k, Kennung(z)); Assert.False(w.EwVertraut(z));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k S1: Claude stoppt über die echte Brücke nur, was dieser Plan selbst gestartet hat")]
    public async Task Claude_stoppt()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; var d = Open(w, K); w.SvNeu(d, "web"); w.Show(K); Settle(); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c"));
            await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "projekt", ["wert"] = "fremdes-projekt" }, true); var r = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "sv-stopp" }, true); await Task.Delay(500, CancellationToken.None); Settle(); Assert.Empty(Projekte(e.Ordner, "stop")); Assert.True(r.Failed, r.Text); Assert.Contains("nichts gestartet", r.Text);
        }
        finally { PlatteE2E.End(); w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k S2: Die Löschfrage nennt die echten Namen aus der wirksamen Datei; eine von Hand geänderte Datei hält Start und Löschen an")]
    public async Task Loeschfrage()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; var d = Open(w, K); var f = Path.Combine(root, "compose.yml"); File.WriteAllText(f, "services:\n  a: {image: \"x:1\", volumes: [\"u:/u\", \"v:/v\"]}\nvolumes: {u: , v: {name: firmen-daten}}\n"); w.SvEinlesen(d, f); await Ja(w, d, "start", "Alle Dienste laufen"); var p = Projekte(e.Ordner, "up")[0];
            d.Edit("Speicher", x => { x["speicher"]!.AsArray().Clear(); x["dienste"]![0]!["ordner"]!.AsArray().Clear(); }); w.SvFragen(d, "daten"); w.Show(K); Settle(); var t = Frage(w); Assert.Contains(p + "_u", t); Assert.Contains("bleiben, weil auch andere Projekte sie benutzen können: firmen-daten", t);
            var c = Directory.GetFiles(root, "compose.yaml", SearchOption.AllDirectories).Single(); File.AppendAllText(c, "# von Hand\n"); Assert.Contains("außerhalb von Trendo", Assert.Throws<InvalidOperationException>(() => { w.SvJa(d).GetAwaiter().GetResult(); }).Message); Assert.Empty(Projekte(e.Ordner, "down")); foreach (var art in new[] { "daten", "weg", "start" }) Assert.Throws<InvalidOperationException>(() => w.SvFragen(d, art));
        }
        finally { w.SvMotorErsatz = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825k S3: Die Startfrage nennt jeden eingebundenen Ordner mit Pfad und Schreibrecht; Claude trägt keinen ein und startet so einen Plan nicht")]
    public async Task Ordner()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            if (DockerErsatz.Neu(Path.Combine(root, "docker")) is not { } e) { Assert.Skip("Node.js fehlt, der Docker-Ersatz läuft damit."); return; } w.SvMotorErsatz = e.Motor; var d = Open(w, K); w.SvNeu(d, "web"); w.Show(K); Settle(); var m = await PlatteE2E.Bridge(w, K, Path.Combine(root, "c")); var vorher = d.Data.ToJsonString();
            foreach (var q in new[] { "/srv/b", "~/b", "../b", "D:\\b", "${HOME}/b" }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = "dienste/0/ordner", ["wert"] = new JsonArray(new JsonObject { ["quelle"] = q, ["ziel"] = "/x" }) }, true); Assert.True(r.Failed, q); Assert.Equal(vorher, d.Data.ToJsonString()); }
            d.Edit("Ordner", x => { var o = x["dienste"]![0]!["ordner"]!.AsArray(); foreach (var (q, mo) in new[] { ("/srv/lesen", "ro"), ("/srv/a1", ""), ("/srv/a2", ""), ("/srv/a3", ""), ("/srv/a4", ""), ("/srv/a5", "") }) o.Add(new JsonObject { ["quelle"] = q, ["ziel"] = "/x" + q[^1], ["modus"] = mo }); }); w.SvFragen(d, "start"); w.Show(K); Settle(); var t = Frage(w); Assert.Contains("liest /srv/lesen", t); for (var i = 1; i < 6; i++) Assert.Contains("liest und ändert /srv/a" + i, t);
            await w.SvJa(d); await Until(() => w.ProgramMessage(K).Contains("Alle Dienste laufen"), 30000, () => w.ProgramMessage(K)); var s = await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = "sv-start" }, true); Assert.Contains("Noch nicht gestartet", s.Text); Assert.Contains("außerhalb seines Projektordners", w.ProgramMessage(K)); w.Show(K); Settle(); Assert.Contains("Claude möchte diesen Plan starten", Frage(w)); Assert.Contains("liest /srv/lesen", Frage(w));
        }
        finally { PlatteE2E.End(); w.SvMotorErsatz = null; w.Close(); }
    }
}
