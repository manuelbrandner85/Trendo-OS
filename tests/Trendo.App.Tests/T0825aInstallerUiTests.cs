using System.IO.Compression;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using SkiaSharp;
using Trendo.App;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Setup;
using Trendo.Core.Programs;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0825a „Installer bauen“ vom Klick bis zum echten Setup. Installiert wird nichts.</summary>
[Collection("Claude")]
public class T0825aInstaller_Ui
{
    const string IB = MainWindow.InstallerKey;
    static IbBuch B(ProgramDocument d) => MainWindow.IbBuchVon(d);
    static void Zeige(MainWindow w, ProgramDocument d, string a) { w.IbZeige(d, a); w.Show(IB); Settle(); Assert.Null(w.TryFind<Control>("ib-fehler")); }
    static async Task<string> Programm(string root) { if (!OperatingSystem.IsWindows()) Assert.Skip("Nur unter Windows."); var o = Directory.CreateDirectory(Path.Combine(root, "Mein Programm")).FullName; await SetupBau.Beispiel(o, null, TestContext.Current.CancellationToken); return o; }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 Menüleiste: Knopfleiste aus → Ordner, Symbol, Dateien, Prüfen und alle Ansichten über das Menü; der goldene Hauptschritt ist der nächste Schritt; keine Ansicht ist überladen", Timeout = 300_000)]
    public async Task Menue_alles()
    {
        var (w, _, root) = Ui.Open(knopfleiste: false);
        try
        {
            var o = await Programm(root); w.Width = 1600; w.Height = 1100; w.Show(IB); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(IB)!; string Haupt() => MainWindow.Programs[IB].MainStep!(d)!; Assert.Equal("ib-ordner", Haupt());
            foreach (var a in Setupbuch.Ansichten) { Menue(w, IB, "ib-v-" + a.Id); Assert.Equal(a.Id, B(d).Ansicht); Assert.Null(w.TryFind<Control>("ib-fehler")); T0825aHilfe.Ruhig(w, "ib-work"); }
            MainWindow.FolderPickOverride = _ => o; Menue(w, IB, "ib-ordner"); await T0825aHilfe.Fertig(w, IB); await Until(() => B(d).Ordner == o, 20_000, () => w.ProgramMessage(IB)); Assert.Equal(("Zettel", "1.2.0", "Erika Muster", "Zettel.exe", "ErikaMuster.Zettel"), (B(d).Name, B(d).Version, B(d).Herausgeber, B(d).Haupt, B(d).Kennung)); Assert.Equal("ib-pruefen", Haupt());
            Menue(w, IB, "ib-pruefen"); await T0825aHilfe.Fertig(w, IB); Assert.Contains("Du kannst das Setup bauen", w.ProgramMessage(IB)); Assert.Equal("ib-bauen", Haupt()); File.WriteAllText(Path.Combine(o, "neu.log"), "x"); Menue(w, IB, "ib-einlesen"); await T0825aHilfe.Fertig(w, IB); Assert.Equal("ib-pruefen", Haupt());
            w.Show(IB); Menue(w, IB, "ib-v-dateien"); var l = w.Find<ListBox>("ib-dateien"); l.SelectedIndex = 0; Settle(); Assert.Equal("neu.log", B(d).AktivDatei); Menue(w, IB, "ib-weglassen"); Assert.Contains("neu.log", B(d).Ohne); Menue(w, IB, "ib-weglassen"); Assert.DoesNotContain("neu.log", B(d).Ohne);
            foreach (var a in Setupbuch.Ansichten) { Menue(w, IB, "ib-v-" + a.Id); Assert.Null(w.TryFind<Control>("ib-fehler")); T0825aHilfe.Ruhig(w, "ib-work"); }
        }
        finally { MainWindow.FolderPickOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 Angaben per Klick: Kennung folgt dem Namen, bis man sie selbst setzt; PNG wird ein Symbol in sieben Größen; Getipptes überlebt den Ansichtswechsel; ein Befund springt zur Datei; Laufwerk und Benutzerordner sind kein Programmordner", Timeout = 300_000)]
    public async Task Angaben()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var o = await Programm(root); var d = Open(w, IB); foreach (var x in new[] { Path.GetPathRoot(o)!, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile) }) Assert.ThrowsAny<ArgumentException>(() => w.IbOrdner(d, x)); Assert.Equal("", B(d).Ordner);
            w.IbOrdner(d, o); await T0825aHilfe.Fertig(w, IB); w.Show(IB); Settle(); Tippe(w, "ib-name", "Merk Zettel"); Assert.Equal("ErikaMuster.MerkZettel", B(d).Kennung); Tippe(w, "ib-kennung", "Muster.Zettel"); Tippe(w, "ib-name", "Zettel"); Assert.Equal("Muster.Zettel", B(d).Kennung); Tippe(w, "ib-version", "1.2"); Assert.Equal("ib-pruefen", MainWindow.Programs[IB].MainStep!(d)); Tap(w, "prog-cmd-ib-bauen"); Assert.Contains("drei Zahlen", w.ProgramMessage(IB)); Assert.False(w.DdLaeuft(IB)); Tippe(w, "ib-version", "1.2.0");
            var png = Path.Combine(root, "s.png"); using (var b = new SKBitmap(200, 120)) { b.Erase(SKColors.Goldenrod); using var i = SKImage.FromBitmap(b); using var e = i.Encode(SKEncodedImageFormat.Png, 100); File.WriteAllBytes(png, e.ToArray()); } w.IbSymbol(d, png); w.Show(IB); Settle(); Assert.Equal(7, Convert.FromBase64String(B(d).Symbol)[4]); Assert.NotNull(w.TryFind<Image>("ib-bild")); File.WriteAllText(png, "kein Bild"); Assert.Throws<InvalidDataException>(() => w.IbSymbol(d, png));
            Zeige(w, d, "installation"); var h = d.History.Count; var t = w.Find<TextBox>("ib-lizenz"); t.Text = "Frei"; t.Text = "Frei für „alle“\nohne Gewähr"; Settle(); Assert.Equal(h + 1, d.History.Count); w.Find<CheckBox>("ib-desktop").IsChecked = true; Settle(); Assert.True(B(d).Desktop);
            File.WriteAllText(Path.Combine(o, "geheim.pfx"), "x"); File.WriteAllText(Path.Combine(o, "konfig.ini"), "password=" + new string('q', 12)); Zeige(w, d, "pruefung"); Assert.Equal("Frei für „alle“\nohne Gewähr", B(d).Lizenz); Tap(w, "ib-b-pruefen"); await T0825aHilfe.Fertig(w, IB); Assert.Contains("2 Dinge", w.ProgramMessage(IB)); w.Show(IB); Settle();
            var l = w.Find<ListBox>("ib-befunde"); l.SelectedIndex = 0; Settle(); Assert.Equal(("dateien", "geheim.pfx"), (B(d).Ansicht, B(d).AktivDatei)); Tap(w, "ib-b-weglassen"); Assert.Contains("geheim.pfx", B(d).Ohne); await Assert.ThrowsAsync<InvalidOperationException>(() => MainWindow.Programs[IB].Exports.First(e => e.Name == "portabel").WriteAsync!(d, Path.Combine(root, "x.zip"))); Assert.False(File.Exists(Path.Combine(root, "x.zip")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 ECHT: Beispiel nehmen, prüfen, Setup bauen, alle Exporte nacheinander, jede Datei bleibt, kein Benutzerpfad; Verlassen springt nicht zurück; nach einer Änderung gilt das Setup nicht mehr als fertig; Abbrechen endet", Timeout = 600_000)]
    public async Task Echt_gebaut()
    {
        if (SetupBau.Fehlt() is { } f) Assert.Skip(f); var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, IB, "beispiel"); Tap(w, "ib-b-beispiel"); await T0825aHilfe.Fertig(w, IB); Assert.Equal("Zettel.exe", B(d).Haupt); Zeige(w, d, "bauen"); Tap(w, "ib-b-bauen"); w.Show("home"); Settle(); var wo = w.CurrentView; await T0825aHilfe.Fertig(w, IB); Assert.Equal(wo, w.CurrentView); Assert.Contains("fertig und geprüft", w.ProgramMessage(IB)); Zeige(w, d, "bauen"); Assert.NotNull(w.TryFind<TextBlock>("ib-fertig"));
            var r = await T0825aHilfe.Alle(w, IB, root, "setup", "portabel", "inno", "update", "summen"); Assert.Equal((byte)'M', File.ReadAllBytes(r["setup"])[0]); Assert.Contains(Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(r["setup"]))), File.ReadAllText(r["summen"])); Assert.Contains(T0825aHilfe.Inhalt(r["inno"]), x => x.Name.EndsWith("/setup.iss", StringComparison.Ordinal)); Assert.Contains(T0825aHilfe.Inhalt(r["update"]), x => x.Name.EndsWith("releases.win.json", StringComparison.Ordinal));
            Zeige(w, d, "programm"); Tippe(w, "ib-version", "1.3.0"); Zeige(w, d, "bauen"); Assert.Null(w.TryFind<TextBlock>("ib-fertig")); Tap(w, "ib-b-bauen"); Tap(w, "ib-abbrechen"); await T0825aHilfe.Fertig(w, IB, 60_000); Assert.Contains("Abgebrochen", w.ProgramMessage(IB)); Assert.False(w.DdLaeuft(IB));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 Fremdes Setup: Öffnen liest den genannten Ordner nicht, Prüfen, Bauen und Exporte sind gesperrt, Claude kann weder vertrauen noch den Ordner setzen", Timeout = 300_000)]
    public async Task Fremd()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var o = await Programm(root); var b = new IbBuch { Ordner = o, Beschreibung = "Von jemand anderem" }; Setupbuch.Erkennen(b); var f = Path.Combine(root, "fremd.tdoc"); new ProgramDocument(MainWindow.InstallerStudio, "Fremd", Setupbuch.Json(b)).Save(f); Open(w, IB); var d = w.ProgramOpen(IB, f);
            foreach (var a in Setupbuch.Ansichten) { Zeige(w, d, a.Id); Assert.NotNull(w.TryFind<TextBlock>("ib-fremd")); Assert.Null(w.TryFind<ListBox>("ib-dateien")); } foreach (var c in new[] { "ib-pruefen", "ib-bauen", "ib-einlesen", "ib-beispiel" }) { BueroAusbau_Ui.Cmd(w, "prog-cmd-" + c); Assert.Contains("kommt nicht von diesem PC", w.ProgramMessage(IB)); Assert.False(w.DdLaeuft(IB)); }
            foreach (var e in MainWindow.Programs[IB].Exports) { var z = Path.Combine(root, "x-" + e.Name + e.Extension); await Assert.ThrowsAsync<InvalidOperationException>(() => e.WriteAsync!(d, z)); Assert.False(File.Exists(z)); }
            var m = await PlatteE2E.Bridge(w, IB, Path.Combine(root, "c")); foreach (var (t, a) in new (string, JsonObject)[] { ("befehl", new() { ["name"] = "ib-vertrauen" }), ("klicken", new() { ["ziel"] = "ib-b-vertrauen" }), ("befehl", new() { ["name"] = "ib-ordner" }), ("dokument_setzen", new() { ["pfad"] = "ordner", ["wert"] = root }) }) { var r = await PlatteE2E.Rufe(w, m, t, a, true); Assert.True(r.Failed, t + a.ToJsonString() + r.Text); } Assert.False(w.EwVertraut(d)); Assert.Equal(o, B(d).Ordner);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 Claude baut: Beispiel nehmen, Angaben ändern, prüfen, bauen, speichern, exportieren ohne Karte; sieht nur den Ordnernamen; Ordner, Symbol und Lizenz bleiben bei der Person", Timeout = 600_000)]
    public async Task Claude()
    {
        if (SetupBau.Fehlt() is { } f) Assert.Skip(f); var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, IB); var m = await PlatteE2E.Bridge(w, IB, Path.Combine(root, "c")); async Task<string> Ok(string t, JsonObject a) { var x = await T0825aHilfe.Ok(w, m, t, a); Assert.DoesNotContain(root, x, StringComparison.OrdinalIgnoreCase); return x; }
            await Ok("befehl", new() { ["name"] = "ib-beispiel" }); await T0825aHilfe.Fertig(w, IB); Assert.Equal("Zettel.exe", B(d).Haupt); await Ok("dokument_setzen", new() { ["pfad"] = "version", ["wert"] = "1.4.0" }); await Ok("dokument_setzen", new() { ["pfad"] = "neuerungen", ["wert"] = "- Startet schneller" }); Assert.Contains("beispiel-zettel", await Ok("dokument_lesen", []));
            await Ok("befehl", new() { ["name"] = "ib-pruefen" }); await T0825aHilfe.Fertig(w, IB); await Ok("befehl", new() { ["name"] = "ib-bauen" }); await T0825aHilfe.Fertig(w, IB); Assert.Contains("fertig und geprüft", w.ProgramMessage(IB)); await Ok("speichern", []); Assert.Equal("1.4.0", B(ProgramDocument.Load(d.Path!, d.Studio)).Version); await Ok("exportieren", new() { ["format"] = "portabel", ["datei"] = "von-claude" }); Assert.Single(Directory.GetFiles(root, "von-claude*", SearchOption.AllDirectories));
            foreach (var (p, x) in new[] { ("ordner", root), ("symbol", ""), ("lizenz", "Alles meins"), ("haupt", "../../x.exe") }) { var r = await PlatteE2E.Rufe(w, m, "dokument_setzen", new() { ["pfad"] = p, ["wert"] = x }, true); if (p != "haupt") Assert.True(r.Failed, p + r.Text); } Assert.Equal("", B(d).Lizenz); if (B(d).Haupt.Contains("..")) Assert.Contains(Setupbuch.Pruefen(B(d), Setupbuch.Einlesen(B(d))), x => x.Fehler);
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a STUDIO-INSTALLER-01 KI „neuerungen.schreiben“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; ältere Neuerungen bleiben; alles andere ist gesperrt; die KI sieht weder Pfad noch Symbol")]
    public async Task Ki()
    {
        var a = Setupbuch.Json(new IbBuch { Name = "Zettel", Neuerungen = "alt", Ordner = @"C:\Geheimer Ort\Zettel", Symbol = Convert.ToBase64String([0, 0, 1, 0, 1, 0, .. new byte[30]]) }); JsonObject M(Action<IbBuch> f) { var b = Setupbuch.Lesen(a); f(b); return Setupbuch.Json(b); } Assert.Null(MainWindow.IbKiCheck(a, M(b => b.Neuerungen = "neu\nalt"))); foreach (var f in new Action<IbBuch>[] { b => b.Neuerungen = "neu", b => b.Version = "9.0.0", b => b.Lizenz = "x", b => b.Ohne.Clear(), b => b.Alle = true }) Assert.NotNull(MainWindow.IbKiCheck(a, M(f)));
        var s = MainWindow.IbKiSicht(a).ToJsonString(); Assert.DoesNotContain("Geheimer Ort", s); Assert.Contains("vorhanden", s); Assert.Equal(["A b", "C d"], MainWindow.IbPunkte("- A b|* C d|A b|")); Assert.Throws<InvalidOperationException>(() => MainWindow.IbPunkte(" | "));
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try { await KiLauf(w, IB, Plan("neuerungen.schreiben", new() { ["punkte"] = "Das Programm startet schneller|Es gibt dunkle Farben" }), "Schreib die Neuerungen: startet schneller und es gibt dunkle Farben", _ => { }, d => { Assert.Equal("## Version 1.2.0\n\n- Das Programm startet schneller\n- Es gibt dunkle Farben\n- Das Fenster merkt sich deinen Text\n", B(d).Neuerungen); }, "beispiel", false); T0825aHilfe.Vorschlaege(w, IB, "beispiel"); }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0825a (STUDIO-INSTALLER-01) ECHT: lokale KI (Ollama) schreibt Neuerungen (nur mit TRENDO_T0825A_ECHT)")]
    public Task Real_local_ki() => Echt(IB, "Installer bauen", "echtlauf-lokale-ki-installer.md", "Schreib die Neuerungen: Das Programm startet schneller und es gibt jetzt dunkle Farben", d => { var n = B(d).Neuerungen; Assert.Contains("schneller", n); Assert.Contains("dunkl", n); Assert.Contains("merkt sich deinen Text", n); return "Neuerungen: " + n.ReplaceLineEndings(" / "); }, "beispiel", T0825aHilfe.Schalter, "T-0825a");
}
