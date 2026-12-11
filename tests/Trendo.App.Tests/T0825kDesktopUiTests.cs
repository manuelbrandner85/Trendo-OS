using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Fensterlauf;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Desktop;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825k: Korrekturen an „Desktop-Programme“. Die Laufzeit der fertigen Programme läuft hier ohne Bildschirm mit echten Dateien.</summary>
[Collection("Claude")]
public class T0825kDesktop_Ui
{
    const string PA = MainWindow.DesktopappKey;
    static string Tmp() => Directory.CreateTempSubdirectory("trendo-pa-k-").FullName;
    static Programmlauf Lauf(string o, string art = "feld")
    {
        var p = new Programmlauf("Probe", "#1D4ED8", "#FFFFFF", o); var f = p.Neu("haupt", "Probe", 400, 300, 200, 100); f.Dazu(art, "feld", "", 10, 10, 200, 100, merken: true); f.Dazu("liste", "liste", "", 10, 120, 200, 100, eintraege: ["Brot", "Milch"], merken: true); f.Dazu("feld", "suche", "", 10, 230, 200, 30); f.Fertig(); return p;
    }
    static Control C(Window w, string n) => w.GetLogicalDescendants().OfType<Control>().First(c => c.Name == n);
    static string Texte(Window w) => string.Concat(w.OwnedWindows.SelectMany(x => x.GetLogicalDescendants().OfType<TextBlock>()).Select(x => x.Text));

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programm: daten.json ist beim Start gesperrt → verständliche Meldung, und beim Schließen bleiben die Daten heil")]
    public void Gesperrt()
    {
        var o = Tmp(); try
        {
            var datei = Path.Combine(o, "daten.json"); const string heil = "{\"feld\":\"wichtig\",\"liste\":[\"a\",\"b\"]}"; File.WriteAllText(datei, heil); var p = Lauf(o); string? m;
            using (new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.None)) { try { m = p.Laden(); } catch (IOException e) { m = e.Message; } }
            var w = p.Fensterbau("haupt"); w.Show(); Settle(); ((TextBox)C(w, "feld")).Text = "neu"; Settle(); w.Close(); Settle(); Assert.Equal(heil, File.ReadAllText(datei)); Assert.Contains("nicht gespeichert", m);
            var q = Lauf(o); Assert.Null(q.Laden()); Assert.Equal("wichtig", q.Wert("feld"));
        }
        finally { Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programm zweimal offen: das unveränderte Fenster überschreibt nichts; ändert es etwas, bleiben beide Stände erhalten")]
    public void Zweimal()
    {
        var o = Tmp(); try
        {
            var datei = Path.Combine(o, "daten.json"); File.WriteAllText(datei, "{\"feld\":\"alt\",\"liste\":[]}"); var (p, q, r) = (Lauf(o), Lauf(o), Lauf(o)); foreach (var x in new[] { p, q, r }) Assert.Null(x.Laden()); var (a, b, c) = (p.Fensterbau("haupt"), q.Fensterbau("haupt"), r.Fensterbau("haupt")); foreach (var x in new[] { a, b, c }) x.Show(); Settle();
            ((TextBox)C(a, "feld")).Text = "erstes"; Settle(); a.Close(); Settle(); b.Close(); Settle(); Assert.Equal("erstes", JsonNode.Parse(File.ReadAllText(datei))!["feld"]!.ToString());
            ((TextBox)C(c, "feld")).Text = "drittes"; Settle(); _ = r.MerkenJetzt(); Settle(); Assert.Contains("anderes Fenster", Texte(c)); Assert.Equal("erstes", JsonNode.Parse(File.ReadAllText(datei))!["feld"]!.ToString()); Assert.Equal("drittes", JsonNode.Parse(File.ReadAllText(Assert.Single(Directory.GetFiles(o, "daten-zweites-fenster-*"))))!["feld"]!.ToString()); foreach (var x in c.OwnedWindows.ToList()) x.Close(); c.Close(); Settle();
        }
        finally { Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825m Desktop-Programm: Liegt schon eine Datei „daten-zweites-fenster“ derselben Sekunde da, bekommen die Eingaben einen freien Namen und nichts wird ersetzt")]
    public void Zweimal_gleiche_Sekunde()
    {
        var o = Tmp(); try
        {
            var datei = Path.Combine(o, "daten.json"); File.WriteAllText(datei, "{\"feld\":\"alt\",\"liste\":[]}"); var (p, r) = (Lauf(o), Lauf(o)); Assert.Null(p.Laden()); Assert.Null(r.Laden()); var (a, c) = (p.Fensterbau("haupt"), r.Fensterbau("haupt")); a.Show(); c.Show(); Settle();
            ((TextBox)C(a, "feld")).Text = "erstes"; Settle(); a.Close(); Settle();
            var jetzt = DateTime.Now; var fremd = Enumerable.Range(0, 6).Select(i => Path.Combine(o, $"daten-zweites-fenster-{jetzt.AddSeconds(i):yyyyMMdd-HHmmss}.json")).ToList(); foreach (var f in fremd) File.WriteAllText(f, "fremd");
            ((TextBox)C(c, "feld")).Text = "drittes"; Settle(); _ = r.MerkenJetzt(); Settle(); Assert.Contains("anderes Fenster", Texte(c));
            foreach (var f in fremd) Assert.Equal("fremd", File.ReadAllText(f)); var neu = Assert.Single(Directory.GetFiles(o, "daten-zweites-fenster-*").Except(fremd)); Assert.EndsWith("-2.json", neu); Assert.Equal("drittes", JsonNode.Parse(File.ReadAllText(neu))!["feld"]!.ToString());
            foreach (var x in c.OwnedWindows.ToList()) x.Close(); c.Close(); Settle();
        }
        finally { Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programm: alte Textdatei (Windows-1252) öffnen und speichern behält Umlaute, Kodierung und Zeilenenden")]
    public async Task Umlaute()
    {
        var o = Tmp(); try
        {
            var alt = CodePagesEncodingProvider.Instance.GetEncoding(1252)!; var datei = Path.Combine(o, "alt.txt"); File.WriteAllBytes(datei, alt.GetBytes("Grüße\r\nSüß")); var p = Lauf(o, "textfeld"); p.TextWahl = _ => Task.FromResult<Stream?>(File.OpenRead(datei)); p.Ablage = (_, _) => Task.FromResult<Stream?>(new FileStream(datei, FileMode.Open)); var w = p.Fensterbau("haupt"); w.Show(); Settle();
            Assert.True(await p.Tun("oeffnen", "feld")); Assert.Equal("Grüße\r\nSüß", p.Wert("feld")); await p.Tun("anhaengen", "feld", "\nneu ä"); Assert.True(await p.Tun("sichern", "feld", "x")); Assert.Equal(alt.GetBytes("Grüße\r\nSüß\r\nneu ä"), File.ReadAllBytes(datei)); w.Close(); Settle();
        }
        finally { Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programm: Nach Dazu, Ändern und Entfernen bleibt die Suche wirksam; leert eine Regel das Suchfeld, ist wieder alles da")]
    public async Task Suche()
    {
        var o = Tmp(); try
        {
            var p = Lauf(o); var w = p.Fensterbau("haupt"); w.Show(); Settle(); var l = (ListBox)C(w, "liste"); string[] Da() => [.. l.Items.Select(x => x!.ToString()!)]; ((TextBox)C(w, "suche")).Text = "ro"; await p.Tun("suchen", "liste", "{suche}"); await p.Tun("dazu", "liste", "Rosine"); await p.Tun("dazu", "liste", "Käse"); Assert.Equal(["Brot", "Rosine"], Da()); l.SelectedIndex = 0; await p.Tun("aendern", "liste", "Brötchen rot"); Assert.Equal(["Brötchen rot", "Rosine"], Da()); l.SelectedIndex = 0; await p.Tun("entfernen", "liste"); Assert.Equal(["Rosine"], Da()); await p.Tun("leeren", "suche"); Assert.Equal(["Milch", "Rosine", "Käse"], Da()); w.Close(); Settle();
        }
        finally { Directory.Delete(o, true); }
    }

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programm: Fenster, die sich beim Aufgehen abwechselnd schließen und öffnen, hören von selbst auf")]
    public void Kette()
    {
        var p = new Programmlauf("Probe", "#1D4ED8", "#FFFFFF", null); foreach (var id in new[] { "a", "b" }) { p.Neu(id, id, 300, 200, 100, 100).Fertig(); var andere = id == "a" ? "b" : "a"; p.Wenn(id, "start", () => true, async () => { await p.Tun("schliessen", id); await p.Tun("fenster", andere); }); }
        var n = 0; foreach (var id in new[] { "a", "b" }) p.Wenn(id, "start", () => { if (++n > 200) throw new InvalidOperationException("hört nicht auf"); return false; }, () => Task.CompletedTask); p.Oeffnen("a"); Settle(); Assert.InRange(n, 1, 100);
    }

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Programme: Nach dem ersten Bau bleibt die Kennung beim Umbenennen; eine Änderung fragt, Claude ändert sie nicht", Timeout = 300_000)]
    public async Task Kennung()
    {
        if (DesktopBau.Fehlt() is { } fehlt) { Assert.Skip(fehlt); return; } var (w, _, root) = Ui.Open(); try
        {
            w.PaStartErsatz = (_, _, _) => Task.FromResult(new EwProzess.Ergebnis(0, "", "", false, false, TimeSpan.Zero)); var d = Open(w, PA, "liste"); string K() => MainWindow.PaBuchVon(d).Kennung; w.PaZeige(d, "programm"); w.Show(PA); Settle(); Tippe(w, "pa-name", "Einkauf"); Assert.Equal("einkauf", K());
            Tap(w, "prog-cmd-pa-bauen"); await T0825aHilfe.Fertig(w, PA); w.PaZeige(d, "programm"); w.Show(PA); Settle(); Tippe(w, "pa-name", "Vorrat"); Assert.Equal("einkauf", K()); Tippe(w, "pa-kennung", "vorrat"); Assert.Equal("einkauf", K()); Tap(w, "pa-kennung-nein"); Assert.Equal("einkauf", K()); Tippe(w, "pa-kennung", "vorrat");
            var m = await PlatteE2E.Bridge(w, PA, Path.Combine(root, "c")); foreach (var (t, a) in new (string, JsonObject)[] { ("dokument_setzen", new() { ["pfad"] = "kennung", ["wert"] = "boese" }), ("klicken", new() { ["ziel"] = "pa-kennung-ja" }) }) { var r = await PlatteE2E.Rufe(w, m, t, a, true); Assert.True(r.Failed, t + r.Text); Assert.Equal("einkauf", K()); }
            PlatteE2E.End(); w.Show(PA); Settle(); Tap(w, "pa-kennung-ja"); Assert.Equal("vorrat", K());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }
}

/// <summary>Eigene Klasse: Ohne die Korrektur beendet der Stapelüberlauf den ganzen Testlauf.</summary>
[Collection("Claude")]
public class T0825kKreis_Ui
{
    const string PA = MainWindow.DesktopappKey;

    [AvaloniaFact(DisplayName = "T-0825k Desktop-Vorschau: zwei Fenster öffnen sich gegenseitig → Meldung statt Absturz; die Prüfung nennt den Kreis", Timeout = 120_000)]
    public void Vorschaukreis()
    {
        var (w, _, _) = Ui.Open(); try
        {
            var d = Open(w, PA, "notizen"); d.Edit("x", x => { foreach (var (id, von, nach) in new[] { ("x1", "ueber", "haupt"), ("x2", "haupt", "ueber") }) x["regeln"]!.AsArray().Add(new JsonObject { ["id"] = id, ["element"] = von, ["ereignis"] = "start", ["links"] = "", ["bedingung"] = "", ["rechts"] = "", ["dann"] = new JsonArray(new JsonObject { ["tat"] = "fenster", ["ziel"] = nach, ["wert"] = "" }) }); });
            w.PaZeige(d, "vorschau"); w.Show(PA); Settle(); var s = w.Find<ContentControl>("pa-schau"); s.GetVisualDescendants().OfType<MenuItem>().First(); d.Edit("y", x => x["name"] = "Neu"); w.Show(PA); Settle(); var m = w.Find<ContentControl>("pa-schau").GetLogicalDescendants().OfType<MenuItem>().FirstOrDefault(x => x.Name == "m_ueber"); m?.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent)); Settle(); Assert.Contains("gegenseitig", w.Find<TextBlock>("pa-schau-meldung").Text); Assert.Contains(Desktopbuch.Pruefen(MainWindow.PaBuchVon(d)), x => x.Fehler && x.Text.Contains("gegenseitig"));
        }
        finally { w.Close(); }
    }
}
