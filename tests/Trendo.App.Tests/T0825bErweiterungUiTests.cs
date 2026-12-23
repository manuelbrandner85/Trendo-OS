using System.IO.Compression;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Entwickeln.Browser;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825b „Browser-Erweiterungen“ vom Klick bis zur Datei. Die Echtläufe laden die Erweiterung wirklich in Edge und Chrome: unsichtbar, leeres Profil, nur 127.0.0.1.</summary>
[Collection("Claude")]
public class T0825bErweiterung_Ui
{
    const string EW = MainWindow.ErwKey;
    static ErwPlan P(ProgramDocument d) => MainWindow.ErwPlanVon(d);
    static string Text(MainWindow w) => string.Join("\n", w.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Inlines is { Count: > 0 } i ? string.Concat(i.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text)) : t.Text));

    [AvaloniaFact(DisplayName = "T-0825b Erweiterung: Knopfleiste aus, jeder Befehl geht über die Menüleiste")]
    public async Task Menue_reicht()
    {
        var (w, _, root) = Ui.Open(knopfleiste: false);
        try
        {
            var laeufe = 0; w.ErwBrowserSuche = () => [("edge", "Edge", "msedge.exe")]; w.ErwBrowserLauf = (_, _, _, s, _) => { laeufe++; return Task.FromResult(new WebsitePreview.ErweiterungLauf([.. s.Select(_ => "ok")], [])); }; var d = T0825bHilfe.Auf(w, EW, "woerter"); void M(string b) => Menue(w, EW, "ew-" + b);
            foreach (var a in ErwPlan.Arten) { var n = P(d).Teile.Count; M("b-" + a.Id); Assert.Equal((n + 1, a.Id), (P(d).Teile.Count, P(d).Teile[^1].Art)); } M("hoch"); Assert.Equal("lesbar", P(d).Teile[^2].Art); M("weg"); Assert.DoesNotContain(P(d).Teile, t => t.Art == "lesbar"); for (var i = 0; i < 4; i++) { M("v-" + i); Assert.Equal(i, w.ErwS(d).Modus); }
            M("fertig"); Assert.Equal(4, w.ErwS(d).Modus); M("stop"); Assert.Contains("läuft nichts", w.ProgramMessage(EW)); M("test"); await T0825aHilfe.Fertig(w, EW); Assert.Equal(1, laeufe); M("zeigen"); await T0825aHilfe.Fertig(w, EW); Assert.Equal(2, laeufe); /* der Lauf schreibt im Hintergrund: ein zweiter Klick davor wird zu Recht abgewiesen */ M("ordner"); var m1 = w.ProgramMessage(EW); M("ordner"); var m2 = w.ProgramMessage(EW); var o = Directory.GetDirectories(root, "* – Ordner*", SearchOption.AllDirectories); Assert.True(o.Length == 2, $"{o.Length} Ordner: {string.Join(", ", o.Select(x => Path.GetRelativePath(root, x)))} | nach dem 1.: {m1} | nach dem 2.: {m2} | läuft noch: {w.DdLaeuft(EW)}"); /* T-0833b: Meldungen in die Fehlermeldung */ Assert.All(o, x => Assert.Equal(["chrome", "edge", "firefox"], Directory.GetDirectories(x).Select(Path.GetFileName).Order())); Assert.DoesNotContain(":\\", w.ProgramMessage(EW));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Erweiterung bauen: Baustein einstellen, Testseite ändert sich, Fenster, Rechte-Ampel mit Warnung, Code live mit Prüfung, ungültige Eingabe ändert nichts")]
    public void Bauen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, EW, "leer"); T0825bHilfe.Waehle(w, "ew-neu", "Text ersetzen"); Assert.Contains("Für die Eintopf", Text(w)); Tippe(w, "ew-t-suche", "Möhren"); Tippe(w, "ew-t-ersatz", "Karotten"); Assert.Contains("drei Karotten", Text(w)); T0825bHilfe.Waehle(w, "ew-stand", "Ohne die Erweiterung"); Assert.Contains("drei Möhren", Text(w));
            T0825bHilfe.Waehle(w, "ew-neu", "Bereich ausblenden"); Assert.DoesNotContain("Melde dich jetzt an", Text(w.Find<StackPanel>("ew-seite"))); var vor = d.Data.ToJsonString(); Tippe(w, "ew-t-suche", "a{}"); Assert.Contains("geht nicht als Auswahl", w.ProgramMessage(EW)); Assert.Equal(vor, d.Data.ToJsonString());
            Tap(w, "ew-mode-1"); T0825bHilfe.Haken(w, "ew-f-notiz"); T0825bHilfe.Haken(w, "ew-f-leiste"); Assert.True(P(d) is { Notiz: true, Leiste: true }); Assert.Contains("Notiz zu dieser Seite", Text(w)); Tippe(w, "ew-kuerzel", "Alt+Shift+K"); Assert.Equal("Alt+Shift+K", P(d).Kuerzel);
            Tap(w, "ew-mode-2"); T0825bHilfe.Waehle(w, "ew-wo", "Von selbst auf allen Seiten"); Assert.Contains("Online-Banking", Text(w)); Assert.Contains("Rot", Text(w)); T0825bHilfe.Waehle(w, "ew-wo", "Von selbst auf bestimmten Seiten"); Tippe(w, "ew-seiten", "https://Beispiel.de/x"); Assert.Equal(["beispiel.de"], P(d).Seiten);
            Tap(w, "ew-mode-3"); var h = d.History.Count; var js = w.Find<TextBox>("ew-js"); js.Text = "const a = 1;"; js.Text = "const a = document.cookie;"; Settle(); Assert.Equal((h + 1, "const a = document.cookie;"), (d.History.Count, P(d).Js)); Assert.Contains("liest Anmeldungen", Text(w)); w.Show(EW); Settle(); Assert.Contains("vorher gibt Trendo", Text(w)); Assert.True(d.Undo()); Assert.Equal("", P(d).Js); w.Show(EW); Settle();
            Assert.Contains("\"manifest_version\": 3", w.Find<TextBox>("ew-datei-text").Text); Tap(w, "ew-mode-4"); Tippe(w, "ew-a-name", "Mein Helfer"); Assert.Equal("Mein Helfer", P(d).Name); Assert.Null(P(d).Problem());
        }
        finally { w.Close(); }
    }
    static string Text(Control c) => string.Join("\n", c.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Inlines is { Count: > 0 } i ? string.Concat(i.OfType<Avalonia.Controls.Documents.Run>().Select(r => r.Text)) : t.Text));

    [AvaloniaFact(DisplayName = "T-0825b Erweiterung exportieren: alle vier Arten nacheinander, jede mit eigenem Namen, Firefox anders als Chrome")]
    public async Task Exporte()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            T0825bHilfe.Auf(w, EW, "notizen"); var f = new Dictionary<string, string>(); foreach (var e in new[] { "chrome", "edge", "firefox", "liste" }) f[e] = await Exportiere(w, EW, e); Assert.Equal(4, f.Values.Distinct(StringComparer.OrdinalIgnoreCase).Count()); Assert.All(f.Values, x => Assert.True(new FileInfo(x).Length > 200, x));
            string M(string n) { using var z = ZipFile.OpenRead(f[n]); Assert.DoesNotContain(z.Entries, x => x.FullName.Contains("..")); using var r = new StreamReader(z.GetEntry("manifest.json")!.Open()); return r.ReadToEnd(); } Assert.Contains("sidebar_action", M("firefox")); Assert.Contains("side_panel", M("chrome")); Assert.DoesNotContain("127.0.0.1", M("edge")); Assert.Contains("Entpackte Erweiterung laden", File.ReadAllText(f["liste"]));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0825b ECHT im Browser: Erweiterung lädt, Testseite wie in der Vorschau, Fenster öffnen sich")]
    [InlineData("edge", "woerter")]
    [InlineData("chrome", "woerter")]
    [InlineData("edge", "ruhe")]
    [InlineData("chrome", "notizen")]
    [InlineData("edge", "notizen")]
    [InlineData("chrome", "code")]
    public async Task Echt_geprueft(string browser, string vorlage)
    {
        if (WebsitePreview.ErweiterungsBrowser().All(b => b.Id != browser)) Assert.Skip(browser + " ist auf diesem PC nicht da."); var (w, _, _) = Ui.Open();
        try { var d = T0825bHilfe.Auf(w, EW, vorlage); w.ErwS(d).Browser = browser; w.ErwStart(d, "test"); await T0825bHilfe.Fertig(w, 100000); Assert.True(w.ErwS(d).Geprueft?.StartsWith("Geprüft in") == true, w.ErwS(d).Geprueft + " | " + w.ProgramMessage(EW)); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b ECHT im Browser: Pausieren stellt die Seite wieder her, neue Inhalte werden bearbeitet, keine Endlosschleife, Eingaben bleiben, Rechtsklick-Menü angelegt, Merkliste, Skriptfehler wird gemeldet")]
    public async Task Echt_verhalten()
    {
        var b = WebsitePreview.ErweiterungsBrowser().FirstOrDefault(); if (b.Pfad is null) Assert.Skip("Kein Edge oder Chrome."); using var t = TempDir.Create("trendo-web-"); var p = ErwVorlagen.Neu("woerter", "k"); p.Merken = p.Kontext = true; p.Teile.Add(new() { Id = "b3", Art = "ersetzen", Suche = "a", Ersatz = "aa", Ganz = false }); p.Teile.Add(new() { Id = "b4", Art = "ersetzen", Suche = "$&.*", Ersatz = "[$&]", Ganz = false, Gross = false }); p.Test += "\nPreis $&.* hier";
        void Ab(string o, ErwPlan q) { foreach (var (n, x) in ErwExport.Dateien(q, "chrome", true)) { var f = Path.Combine(o, n); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, x); } } var e = Path.Combine(t.Path, "e"); var s = Path.Combine(t.Path, "s"); Ab(e, p); Directory.CreateDirectory(s); File.WriteAllText(Path.Combine(s, "index.html"), ErwTest.Html(p));
        const string fertig = "location.protocol==='chrome-extension:'&&document.body?.dataset.fertig==='1'"; var ct = TestContext.Current.CancellationToken;
        var r = await WebsitePreview.ErweiterungAsync(b.Pfad, e, s, false, [
            ("/index.html", MainWindow.ErwWarte(MainWindow.ErwSoll(p))), ("", "(async()=>{const p=document.createElement('p');p.textContent='Neuer Newsletter';document.body.append(p);await new Promise(r=>setTimeout(r,1200));return p.textContent+'|'+document.querySelector('input').value})()"),
            ("popup.html", $"(async()=>{{if(!({fertig}))return '';await new Promise(r=>setTimeout(r,500));const m=await new Promise(r=>chrome.contextMenus.update('merken',{{title:'x'}},()=>r(chrome.runtime.lastError?'fehlt':'da')));await Speicher.merken('https://example.com/#a','<b>Titel');await new Promise(r=>setTimeout(r,200));await chrome.storage.local.set({{pause:true}});return m+'|'+document.querySelector('#seiten a').textContent}})()"),
            ("/index.html", $"location.protocol==='http:'&&performance.now()>1500?{MainWindow.ErwLesen}:''"),
        ], ct);
        Assert.Empty(r.Fehler); Assert.Equal(MainWindow.ErwSoll(p), r.Werte[0]); Assert.Equal("Neuer Rundbrief|Newsletter", r.Werte[1]); Assert.Equal("da|<b>Titel", r.Werte[2]); Assert.Equal(MainWindow.ErwSoll(p, false), r.Werte[3]);
        var k = ErwVorlagen.Neu("leer", "k"); k.Js = "document.documentElement.dataset.eigenerLief = '1'; gibtEsNicht();"; var e2 = Path.Combine(t.Path, "e2"); Ab(e2, k); r = await WebsitePreview.ErweiterungAsync(b.Pfad, e2, s, false, [("/index.html", "document.documentElement.dataset.eigenerLief==='1'&&performance.now()>1000?'da':''")], ct);
        // T-0833b (Wackler: Fehlerliste leer): statt nur 1 s Seitenzeit abzuwarten, wartet der Schritt, bis der eigene Code der Erweiterung wirklich gelaufen ist –
        // er setzt vor dem Fehler eine Markierung am Dokument (das teilt die Seite mit dem Inhaltsskript). Obergrenze wie bisher 8 s je Schritt; die Prüfung bleibt gleich.
        Assert.True(r.Werte is ["da"], $"eigener Code lief nicht (Werte: {string.Join(" | ", r.Werte)}; Meldungen: {string.Join(" | ", r.Fehler)})");
        Assert.True(r.Fehler.Count == 1 && r.Fehler[0].Contains("gibtEsNicht"), $"{r.Fehler.Count} Meldungen: {string.Join(" | ", r.Fehler)}");
    }

    [AvaloniaFact(DisplayName = "T-0825b Erweiterung von der Platte ist fremd: Claude startet sie nicht, die Person wird gefragt; gestartet wird nur der bestätigte Stand; Abbrechen und Schließen beenden den Browser")]
    public async Task Fremdes_projekt()
    {
        var (a, _, root) = Ui.Open(); var datei = Path.Combine(root, "fremd.tdoc"); try { T0825bHilfe.Auf(a, EW, "code").Save(datei); } finally { a.Close(); }
        var (w, _, ziel) = Ui.Open();
        try
        {
            w.Width = 1600; w.Height = 1100; var d = w.ProgramOpen(EW, datei); w.Show(EW); Settle(); if (w.Windows.Active is { Maximized: false } g) { w.Windows.ToggleMaximize(g.Id); w.Show(EW); Settle(); } var js = new List<string>(); var ende = 0; var warten = false; w.ErwBrowserSuche = () => [("edge", "Edge", "msedge.exe")]; w.ErwBrowserLauf = async (_, o, _, s, ct) => { js.Add(File.ReadAllText(Path.Combine(o, "eigener.js"))); if (warten) try { await Task.Delay(-1, ct); } finally { ende++; } return new([.. s.Select(_ => "ok")], []); };
            var m = await PlatteE2E.Bridge(w, EW, Path.Combine(ziel, "c")); foreach (var b in new[] { "ew-test", "ew-b-lesbar", "ew-test", "ew-zeigen" }) await PlatteE2E.Rufe(w, m, "befehl", new() { ["name"] = b }, true); await T0825bHilfe.Fertig(w); Assert.Empty(js); Assert.Null(w.ErwS(d).Frage); PlatteE2E.End();
            w.ErwStart(d, "zeigen"); w.Show(EW); Settle(); Assert.Contains("kam aus einer Datei", Text(w)); w.ErwCode(d, false, "const neu = 1;", true); w.ErwFrage(d, true); Assert.Empty(js); Assert.Contains("geändert", w.ProgramMessage(EW)); w.ErwFrage(d, true); await T0825bHilfe.Fertig(w); Assert.Contains("const neu", Assert.Single(js));
            warten = true; w.ErwStart(d, "zeigen"); w.Show(EW); Settle(); await Until(() => js.Count == 2); Tap(w, "ew-mode-1"); Tap(w, "ew-abbrechen"); await T0825bHilfe.Fertig(w); Assert.Equal((1, 1), (ende, w.ErwS(d).Modus)); w.ErwStart(d, "zeigen"); await Until(() => js.Count == 3); w.Close(); await Until(() => ende == 2);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b Claude baut eine Erweiterung über die Brücke: anlegen, ändern, speichern, exportieren, rückgängig; alle Seiten, Kennung und auffälliger Code sind gesperrt, Ausprobieren geht im eigenen Projekt")]
    public async Task Claude_baut()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = T0825bHilfe.Auf(w, EW, "woerter"); var vorher = d.Data.ToJsonString(); var m = await PlatteE2E.Bridge(w, EW, Path.Combine(root, "c")); async Task Ok(string tool, JsonObject a) { var r = await PlatteE2E.Rufe(w, m, tool, a, false); Assert.False(r.Failed, tool + ": " + r.Text); Assert.Equal("", r.Karte); Assert.DoesNotContain(root, r.Text); }
            foreach (var (pfad, wert) in new (string, JsonNode)[] { ("kennung", "x"), ("wo", "alle"), ("js", "fetch('https://x.de')"), ("js", "addEventListener('keydown', f)"), ("css", "a{background:url(x)}"), ("teile/0/art", "spion"), ("seiten", new JsonArray("*")) }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = pfad, ["wert"] = wert }, true); Assert.True(r.Failed, pfad + ": " + r.Text); Assert.Equal(vorher, d.Data.ToJsonString()); }
            var lauf = 0; w.ErwBrowserSuche = () => [("edge", "Edge", "msedge.exe")]; w.ErwBrowserLauf = (_, _, _, s, _) => { lauf++; return Task.FromResult(new WebsitePreview.ErweiterungLauf([.. s.Select(_ => "ok")], [])); }; await Ok("befehl", new() { ["name"] = "ew-zeigen" }); await T0825bHilfe.Fertig(w); Assert.Equal(1, lauf); lauf = 0;
            await Ok("befehl", new() { ["name"] = "ew-b-hervorheben" }); await Ok("dokument_setzen", new() { ["pfad"] = "teile/2/suche", ["wert"] = "Zwiebel" }); await Ok("dokument_setzen", new() { ["pfad"] = "js", ["wert"] = "document.title = 'Von Claude';" }); Assert.Equal(("Zwiebel", "document.title = 'Von Claude';"), (P(d).Teile[2].Suche, P(d).Js)); await Ok("befehl", new() { ["name"] = "ew-test" }); await T0825bHilfe.Fertig(w); Assert.Equal(1, lauf);
            await Ok("speichern", []); Assert.Equal(d.Data.ToJsonString(), ProgramDocument.Load(d.Path!, d.Studio).Data.ToJsonString()); await Ok("exportieren", new() { ["format"] = "firefox", ["datei"] = "von-claude" }); Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories)); for (var k = 0; k < 10 && d.Data.ToJsonString() != vorher; k++) Assert.True(d.Undo()); Assert.Equal(vorher, d.Data.ToJsonString());
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825b ECHT lokale KI Browser-Erweiterungen")]
    public Task Echt_ki() => T0825bHilfe.Echt(EW, "woerter", "Browser-Erweiterungen", "echtlauf-lokale-ki-erweiterung.md", "Ersetze auf der Seite „Möhren“ durch „Karotten“.", d => { var t = P(d).Teile[^1]; Assert.Equal(("ersetzen", "Möhren", "Karotten"), (t.Art, t.Suche, t.Ersatz)); return t.Satz; });
}
