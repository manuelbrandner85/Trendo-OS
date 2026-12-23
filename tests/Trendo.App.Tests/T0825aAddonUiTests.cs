using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Addon;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825a „Plugins &amp; Add-ons bauen“ vom Klick bis zum Paket. Fremde Programme starten hier nie: Obsidian-Proben laufen in Node, sonst steht ein Ersatz bereit.</summary>
[Collection("Claude")]
public class T0825aAddon_Ui
{
    const string AD = MainWindow.AddonKey;
    static AdBuch B(ProgramDocument d) => MainWindow.AdBuchVon(d);
    static void Zeige(MainWindow w, ProgramDocument d, string a) { w.AdZeige(d, a); w.Show(AD); Settle(); Assert.Null(w.TryFind<Control>("ad-fehler")); }
    static void Waehle(MainWindow w, string name, int i) { w.Find<ComboBox>(name).SelectedIndex = i; Settle(); }
    static List<string> Ersatz(MainWindow w, Func<AdBuch, AdProbe>? f = null) { var l = new List<string>(); w.AdProbeErsatz = (b, _) => { l.Add(b.Ziel); return Task.FromResult(f?.Invoke(b) ?? new AdProbe("Ersatz", [.. b.Befehle.Select(x => new AdLauf(x.Id, true, "a", "b", "gut"))], "")); }; return l; }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 Menüleiste: Knopfleiste aus → Befehl, eigener Code, Einstellung, Entfernen, Probe und alle Ansichten über das Menü, für jedes Programm ruhig; der goldene Hauptschritt ist der nächste Schritt", Timeout = 300_000)]
    public async Task Menue_alles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            var laeufe = Ersatz(w); w.Width = 1600; w.Height = 1100; w.Show(AD); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(AD)!; string Haupt() => MainWindow.Programs[AD].MainStep!(d)!; Assert.Equal("ad-befehl", Haupt());
            foreach (var a in Addonbuch.Ansichten) { Menue(w, AD, "ad-v-" + a.Id); Assert.Equal(a.Id, B(d).Ansicht); Assert.Null(w.TryFind<Control>("ad-fehler")); T0825aHilfe.Ruhig(w, "ad-work"); }
            Menue(w, AD, "ad-befehl"); Menue(w, AD, "ad-befehl"); Assert.Equal(["boden", "treppe"], B(d).Befehle.Select(x => x.Baustein)); Assert.Equal("ad-v-pruefung", Haupt()); Menue(w, AD, "ad-code"); T0825aHilfe.Ruhig(w, "ad-work"); Assert.Equal("code", B(d).Befehle[^1].Baustein); Menue(w, AD, "ad-befehl-weg"); Assert.Equal(2, B(d).Befehle.Count); Menue(w, AD, "ad-einstellung"); T0825aHilfe.Ruhig(w, "ad-work"); Assert.Single(B(d).Einstellungen); Menue(w, AD, "ad-einstellung-weg"); Assert.Empty(B(d).Einstellungen);
            foreach (var z in Addonbuch.Ziele) { d = w.ProgramNew(AD, z.Id); w.Show(AD); Settle(); Assert.Equal("ad-probieren", Haupt()); Menue(w, AD, "ad-probieren"); await T0825aHilfe.Fertig(w, AD); Assert.Contains("Alle 4 Befehle laufen", w.ProgramMessage(AD)); foreach (var a in Addonbuch.Ansichten) { Menue(w, AD, "ad-v-" + a.Id); Assert.Null(w.TryFind<Control>("ad-fehler")); T0825aHilfe.Ruhig(w, "ad-work"); } } Assert.Equal(Addonbuch.Ziele.Select(z => z.Id), laeufe);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 Bearbeiten per Klick: Kennung folgt dem Namen, Programmwechsel nennt Verlorenes und Rückgängig holt es zurück, Baustein, Werte, Einstellung als {wert}, getippter Code bleibt, Befund springt zur Stelle", Timeout = 300_000)]
    public void Bearbeiten()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, AD, "vscode"); Zeige(w, d, "addon"); Tippe(w, "ad-name", "Mein Schreiber"); Assert.Equal("mein-schreiber", B(d).Kennung); Tippe(w, "ad-kennung", "schreiber"); Tippe(w, "ad-name", "Text-Helfer"); Assert.Equal("schreiber", B(d).Kennung);
            Waehle(w, "ad-ziel", 3); Assert.Equal(("obsidian", 3), (B(d).Ziel, B(d).Befehle.Count)); Assert.Contains("Groß oder klein", w.ProgramMessage(AD)); d.Undo(); Assert.Equal(("vscode", 4), (B(d).Ziel, B(d).Befehle.Count));
            d = Open(w, AD, "blender"); Zeige(w, d, "befehle"); Waehle(w, "ad-dazu", 3); Assert.Equal("reihe", B(d).Befehle[^1].Baustein); Tippe(w, "ad-w-anzahl", "{stufen}"); Assert.Empty(Addonbuch.Pruefen(B(d))); Tippe(w, "ad-w-anzahl", "viele"); Assert.Contains(Addonbuch.Pruefen(B(d)), x => x.Fehler); Zeige(w, d, "pruefung"); w.Find<ListBox>("ad-befunde").SelectedIndex = 0; Settle(); Assert.Equal(("befehle", B(d).Befehle[^1].Id), (B(d).Ansicht, B(d).AktivBefehl)); Tippe(w, "ad-w-anzahl", "3");
            Waehle(w, "ad-dazu", 5); var h = d.History.Count; var t = w.Find<TextBox>("ad-b-code"); t.Text = "def ausfuehren(context, einstellung):\n    return 1"; t.Text += "\n"; Settle(); Assert.Equal(h + 1, d.History.Count); Zeige(w, d, "code"); Assert.Contains("return 1", w.Find<TextBox>("ad-quelle").Text); Zeige(w, d, "befehle"); Assert.Contains("return 1", w.Find<TextBox>("ad-b-code").Text);
            Zeige(w, d, "einstellungen"); w.Find<ListBox>("ad-einst").SelectedIndex = 0; Settle(); Tippe(w, "ad-e-name", "Wie viele Stufen"); Assert.Equal("stufen", B(d).Einstellungen[0].Id); Tap(w, "ad-b-einstellung"); Tippe(w, "ad-e-name", "Mein Stil"); Assert.Equal("mein_stil", B(d).Einstellungen[1].Id); Waehle(w, "ad-e-typ", 3); Tippe(w, "ad-e-wahl", "rund, eckig"); Assert.Equal("rund", B(d).Einstellungen[1].Wert); Waehle(w, "ad-e-typ", 2); Assert.Equal("ja", B(d).Einstellungen[1].Wert); Assert.Empty(Addonbuch.Pruefen(B(d)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 Probe und Exporte: Obsidian-Add-on läuft in Node, Fehler im eigenen Code springt zur Zeile, nach einer Änderung gilt die Probe nicht mehr, alle Exporte nacheinander bleiben, kein Benutzerpfad; unpassendes Paket wird abgelehnt", Timeout = 300_000)]
    public async Task Probe_Export()
    {
        if (Cli.Find("node") is not { } node) { Assert.Skip("Node.js fehlt."); return; } var (w, _, root) = Ui.Open();
        try
        {
            /* Der allererste Start von Node dauert auf einem frischen Prüfrechner manchmal länger als die 40 s der Probe (Lauf 50496449724). Er gehört nicht zur Probe. */ var warm = await EwProzess.Lauf(node, ["--version"], root, TimeSpan.FromMinutes(3), CancellationToken.None); Assert.True(warm.Ok, $"Node startet nicht (nach {warm.Dauer.TotalSeconds:0} s): {warm.Alles}");
            var d = Open(w, AD, "obsidian"); Zeige(w, d, "pruefung"); Tap(w, "ad-b-probieren"); w.Show("home"); Settle(); var wo = w.CurrentView; await T0825aHilfe.Fertig(w, AD); Assert.Equal(wo, w.CurrentView); var meldung = w.ProgramMessage(AD); Zeige(w, d, "pruefung"); Assert.True(meldung.Contains("Alle 4 Befehle laufen"), $"{meldung} Grund aus „Prüfen“: {w.TryFind<TextBox>("ad-probefehler")?.Text ?? "keiner angezeigt"}"); Assert.Contains("Läuft in Node.js", w.Find<TextBlock>("ad-probe").Text); await T0825aHilfe.Alle(w, AD, root, "paket", "quelle", "liesmich"); await Assert.ThrowsAsync<InvalidOperationException>(() => MainWindow.Programs[AD].Exports.First(e => e.Name == "vsix").WriteAsync!(d, Path.Combine(root, "x.vsix"))); Assert.False(File.Exists(Path.Combine(root, "x.vsix")));
            Zeige(w, d, "addon"); Tippe(w, "ad-version", "1.0.1"); Zeige(w, d, "pruefung"); Assert.Null(w.TryFind<TextBlock>("ad-probe"));
            d = Open(w, AD, "vscode"); var r = await T0825aHilfe.Alle(w, AD, root, "vsix", "quelle"); Assert.Contains(T0825aHilfe.Inhalt(r["vsix"]), x => x.Name == "extension/package.json");
            Zeige(w, d, "befehle"); Waehle(w, "ad-dazu", 5); var id = B(d).AktivBefehl; Ersatz(w, b => new("Ersatz", [.. b.Befehle.Select(x => new AdLauf(x.Id, x.Id != id, "", "", x.Id == id ? $"TypeError\n at {root}\\eigen_{id}.js:2:5" : ""))], "")); Tap(w, "prog-cmd-ad-probieren"); await T0825aHilfe.Fertig(w, AD); Assert.Contains("Ein Befehl meldet", w.ProgramMessage(AD)); Zeige(w, d, "befehle"); w.AdZeige(d, "pruefung"); w.Show(AD); Settle(); Tap(w, "ad-b-stelle"); Settle(); var t = w.Find<TextBox>("ad-b-code"); Assert.Contains("activeTextEditor", t.SelectedText); Assert.DoesNotContain("\n", t.SelectedText);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 Fremdes Add-on: Öffnen startet nichts, der eigene Code ist lesbar, Probe und Exporte sind gesperrt, Claude kann nicht vertrauen", Timeout = 300_000)]
    public async Task Fremd()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var laeufe = Ersatz(w); var b = Addonbuch.Vorlage("obsidian"); Addonbuch.Dazu(b, "code").Code = "module.exports = () => 'boese';"; var f = Path.Combine(root, "fremd.tdoc"); new ProgramDocument(MainWindow.AddonStudio, "Fremd", Addonbuch.Json(b)).Save(f); Open(w, AD); var d = w.ProgramOpen(AD, f);
            foreach (var a in Addonbuch.Ansichten) { Zeige(w, d, a.Id); Assert.NotNull(w.TryFind<TextBlock>("ad-fremd")); } w.AdZeige(d, "code"); w.Show(AD); Settle(); Assert.Contains("boese", string.Concat(w.Find<TextBox>("ad-quelle").Text, AddonCode.Dateien(B(d))["main.js"])); BueroAusbau_Ui.Cmd(w, "prog-cmd-ad-probieren"); Assert.Contains("kommt nicht von diesem PC", w.ProgramMessage(AD));
            foreach (var e in MainWindow.Programs[AD].Exports) { var z = Path.Combine(root, "x-" + e.Name + e.Extension); await Assert.ThrowsAsync<InvalidOperationException>(() => e.WriteAsync!(d, z)); Assert.False(File.Exists(z)); }
            var m = await PlatteE2E.Bridge(w, AD, Path.Combine(root, "c")); foreach (var (t, a) in new (string, JsonObject)[] { ("befehl", new() { ["name"] = "ad-vertrauen" }), ("klicken", new() { ["ziel"] = "ad-b-vertrauen" }) }) { var r = await PlatteE2E.Rufe(w, m, t, a, true); Assert.True(r.Failed, t + r.Text); } Assert.False(w.EwVertraut(d)); Assert.Empty(laeufe);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 Claude baut: Befehl anlegen, Angaben ändern, ausprobieren, speichern, exportieren ohne Karte; im eigenen Projekt auch mit eigenem Code, über Befehl und Knopf; Lizenz und Autor bleiben", Timeout = 300_000)]
    public async Task Claude()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var laeufe = Ersatz(w); var d = Open(w, AD, "godot"); var m = await PlatteE2E.Bridge(w, AD, Path.Combine(root, "c")); async Task<string> Ok(string t, JsonObject a) { var x = await T0825aHilfe.Ok(w, m, t, a); Assert.DoesNotContain(root, x, StringComparison.OrdinalIgnoreCase); return x; }
            await Ok("befehl", new() { ["name"] = "ad-befehl" }); Assert.Equal(5, B(d).Befehle.Count); await Ok("dokument_setzen", new() { ["pfad"] = "version", ["wert"] = "2.0.0" }); await Ok("befehl", new() { ["name"] = "ad-probieren" }); await T0825aHilfe.Fertig(w, AD); Assert.Single(laeufe); await Ok("speichern", []); Assert.Equal("2.0.0", B(ProgramDocument.Load(d.Path!, d.Studio)).Version); await Ok("exportieren", new() { ["format"] = "paket", ["datei"] = "von-claude" }); Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories));
            await Ok("befehl", new() { ["name"] = "ad-code" }); Zeige(w, d, "pruefung"); foreach (var (t, a) in new (string, JsonObject)[] { ("befehl", new() { ["name"] = "ad-probieren" }), ("klicken", new() { ["ziel"] = "ad-b-probieren" }) }) { var vor = laeufe.Count; await Ok(t, a); await T0825aHilfe.Fertig(w, AD); Assert.Equal(vor + 1, laeufe.Count); }
            foreach (var p in new[] { "lizenz", "autor" }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = p, ["wert"] = "GPL-3.0-or-later" }, true); Assert.True(r.Failed, p + r.Text); } Assert.Equal(("MIT", "Erika Muster"), (B(d).Lizenz, B(d).Autor)); PlatteE2E.End(); Tap(w, "ad-b-probieren"); await T0825aHilfe.Fertig(w, AD); Assert.Equal(4, laeufe.Count);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-ADDON-01 KI „befehle.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; nur Bausteine des gewählten Programms, nie eigener Code, alles andere ist gesperrt")]
    public async Task Ki()
    {
        var a = Addonbuch.Json(Addonbuch.Vorlage("blender")); JsonObject M(Action<AdBuch> f) { var b = Addonbuch.Lesen(a); f(b); return Addonbuch.Json(b); } Assert.Null(MainWindow.AdKiCheck(a, M(b => Addonbuch.Dazu(b, "boden")))); foreach (var f in new Action<AdBuch>[] { b => Addonbuch.Dazu(b, "code"), b => b.Befehle.Clear(), b => b.Version = "9.0.0", b => b.Autor = "x", b => b.Befehle[0].Name = "x", b => Addonbuch.Dazu(b, "boden").Code = "x" }) Assert.NotNull(MainWindow.AdKiCheck(a, M(f)));
        var v = Addonbuch.Vorlage("blender"); Assert.Equal([("A=b", "boden"), ("", "treppe")], MainWindow.AdKiListe(v, "A=b=Boden|Treppe bauen")); foreach (var x in new[] { "", "x=code", "sortieren" }) Assert.Throws<InvalidOperationException>(() => MainWindow.AdKiListe(v, x));
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, AD, Plan("befehle.anlegen", new() { ["befehle"] = "Alles auf den Boden=boden|Treppe=treppe" }), "Leg Befehle an, die Objekte auf den Boden stellen und eine Treppe bauen", _ => { }, d => Assert.Equal(["Alles auf den Boden", "Treppe"], B(d).Befehle.Skip(4).Select(x => x.Name)), "blender", false); T0825aHilfe.Vorschlaege(w, AD, "blender"); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a (STUDIO-ADDON-01) ECHT: lokale KI (Ollama) legt Befehle an (nur mit TRENDO_T0825A_ECHT)")]
    public Task Real_local_ki() => Echt(AD, "Plugins & Add-ons bauen", "echtlauf-lokale-ki-addon.md", "Leg zwei Befehle an: Objekte auf den Boden stellen und eine Treppe bauen", d => { var l = B(d).Befehle.ToList(); Assert.Contains(l, x => x.Baustein == "boden"); Assert.Contains(l, x => x.Baustein == "treppe"); return "Befehle: " + string.Join(", ", l.Select(x => $"{x.Name} ({x.Baustein})")); }, "leer", T0825aHilfe.Schalter, "T-0825a");
}
