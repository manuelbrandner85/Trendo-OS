using System.IO.Compression;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

public partial class T0824aSpiele_Ui
{
    const string MK = MainWindow.ModsKey;
    static int Leben(MainWindow w, ProgramDocument d) => w.MoS(d).Lauf!.Value.Pixel!.Lauf.Leben;

    [AvaloniaFact(DisplayName = "T-0824a Mods: Knopfleiste aus → anlegen, schalten, ordnen, löschen, Arbeitskopie, übernehmen, Ansichten und Spielen über das Menü")]
    public void Mods_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.ProgramSetLevel(UserLevel.Erweitert); w.Width = 1600; w.Height = 1100; w.Show(MK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-beispiel")); Settle(); var d = w.ProgramActive(MK)!; string Liste() => string.Join(",", MainWindow.MoWerk(d).Mods.Select(m => m.Name + (m.An ? "" : "-")));
            Menue(w, MK, "mo-runter"); Assert.Equal("Nachtwanderung,Leichter Einstieg", Liste()); Menue(w, MK, "mo-hoch"); Menue(w, MK, "mo-schalten"); Assert.Equal("Leichter Einstieg-,Nachtwanderung", Liste()); Menue(w, MK, "mo-schalten"); Menue(w, MK, "mo-ordnen"); Assert.Contains("passt schon", w.ProgramMessage(MK));
            Menue(w, MK, "mo-neu"); Assert.Equal(3, MainWindow.MoWerk(d).Mods.Count); Menue(w, MK, "mo-kopie"); Assert.Single(w.ProgramDocs(PK)); w.Show(MK); Settle(); Menue(w, MK, "mo-holen"); Assert.Contains("nichts anders", w.ProgramMessage(MK)); Menue(w, MK, "mo-weg"); Assert.Equal("Leichter Einstieg,Nachtwanderung", Liste());
            for (var i = 0; i < 3; i++) { Menue(w, MK, "mo-v-" + i); Assert.Equal(i, w.MoS(d).Modus); }
            Menue(w, MK, "mo-spielen"); Assert.Equal(2, Leben(w, d)); Menue(w, MK, "mo-spiel-nehmen"); Assert.Contains("gehört schon zu einem Spiel", w.ProgramMessage(MK)); Assert.Equal(2, MainWindow.MoWerk(d).Mods.Count); foreach (var b in new[] { "mo-paket", "mo-png", "mo-verwerfen", "mo-original" }) Assert.Contains(((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => Flat(t.Items)), c => c.Id == "prog-cmd-" + b);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Mods: eigenes Pixel-Spiel wählen, Wert und Figur ändern, Arbeitskopie umbauen, übernehmen, vergleichen, spielen, exportieren; das Original bleibt bytegleich")]
    public void Mods_ablauf()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var p = Open(w, PK, "huepfen"); var orig = p.Data.ToJsonString(); var d = Open(w, MK); Assert.NotNull(w.TryFind<StackPanel>("mo-spielwahl")); Tap(w, "mo-nehmen"); Assert.Single(MainWindow.MoWerk(d).Mods);
            Waehle(w, "mo-i-art", "Wert"); w.Find<ListBox>("mo-inhalte").SelectedIndex = 0; Settle(); Assert.Equal("wert:leben", w.MoS(d).Schluessel); Tippe(w, "mo-wert", "8"); Assert.Contains("→ 8", string.Join("|", w.Find<StackPanel>("mo-vergleich").Children.OfType<TextBlock>().Select(t => t.Text)));
            Tippe(w, "mo-wert", "99"); Assert.Contains("1 bis 9", w.ProgramMessage(MK)); Assert.Equal(8, PixelSpiel.Aus(MainWindow.MoWerk(d).Anwenden()).Spieler.Leben);
            Waehle(w, "mo-i-art", "Figur"); Tippe(w, "mo-f-tempo", "99"); Assert.Equal(2, MainWindow.MoWerk(d).Mods[0].Eintraege.Count); w.Find<Button>("mo-b-verwerfen").Focus(); Zurueck(w); Assert.Single(MainWindow.MoWerk(d).Mods[0].Eintraege);
            w.MoArbeitskopie(d); Settle(); var k = w.ProgramActive(PK)!; Assert.NotSame(p, k); w.PgRegelNeu(k); w.PgLevelNeu(k); w.PgAendern(k, "Punkt", s => s.Bilder[0].Bilder[0][0] = "0" + s.Bilder[0].Bilder[0][0][1..]); w.Show(MK); Settle(); w.ProgramRun(MK, () => w.MoUebernehmen(d)); Settle();
            Assert.Equal(["bild", "level", "regel", "wert"], MainWindow.MoWerk(d).Mods[0].Eintraege.Select(e => e.Art).Order()); Assert.Contains("4 Inhalte", w.ProgramMessage(MK)); Waehle(w, "mo-i-art", "Level"); Assert.NotNull(w.TryFind<StackPanel>("mo-bilder"));
            w.MoSpielen(d); w.Show(MK); Settle(); Assert.Equal(8, Leben(w, d)); w.Find<PixelSpielFlaeche>("mo-spiel").Schritte(30, 2); Assert.True(w.MoS(d).Lauf!.Value.Pixel!.Lauf.T >= 30);
            var html = File.ReadAllText(Exportiere(w, MK, "html")); Assert.Contains("id=\"daten\"", html); using (var z = ZipFile.OpenRead(Exportiere(w, MK, "zip"))) Assert.Equal(["MODS.txt", "spiel.html"], z.Entries.Select(e => e.FullName).Order()); Assert.EndsWith(".trendomod", Exportiere(w, MK, "paket"));
            Assert.Equal(orig, p.Data.ToJsonString()); w.PgAendern(p, "Umbenannt", s => s.Name = "Neuer Titel"); w.ProgramRun(MK, () => w.MoNeuLaden(d)); Assert.Equal("Neuer Titel", MainWindow.MoWerk(d).Spiel.Name); w.ProgramRun(MK, () => w.MoUebernehmen(d)); Assert.Contains("neue Arbeitskopie", w.ProgramMessage(MK));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Mods: Überschneidung zeigen, Gewinner wählen, ausschalten, Abhängigkeit; Name und Beschreibung bleiben beim Ansichtswechsel")]
    public void Mods_pruefen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel"); int L() => PixelSpiel.Aus(MainWindow.MoWerk(d).Anwenden()).Spieler.Leben; Assert.Equal(2, L()); w.MoS(d).Modus = 2; w.Show(MK); Settle(); Waehle(w, "mo-konflikt-0", "Immer: Leichter Einstieg"); Assert.Equal(6, L()); Zurueck(w); Assert.Equal(2, L());
            w.MoS(d).Modus = 0; w.MoS(d).ModId = ""; w.Show(MK); Settle(); Tippe(w, "mo-name", "Für Erika"); w.Find<TextBox>("mo-text").Focus(); w.Find<TextBox>("mo-text").Text = "Zwei\nZeilen"; w.MoS(d).Modus = 1; w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); Assert.Equal(("Für Erika", "Zwei\nZeilen"), (MainWindow.MoWerk(d).Mods[0].Name, MainWindow.MoWerk(d).Mods[0].Text));
            w.MoS(d).Modus = 0; w.Show(MK); Settle(); Waehle(w, "mo-braucht", "Nachtwanderung"); Assert.Contains("muss vor", Assert.Single(MainWindow.MoWerk(d).Probleme())); w.ProgramRun(MK, () => w.MoSpielen(d)); Assert.Contains("muss vor", w.ProgramMessage(MK)); w.MoS(d).Modus = 2; w.Show(MK); Settle(); Tap(w, "mo-b-ordnen"); Assert.Empty(MainWindow.MoWerk(d).Probleme()); Assert.Equal(6, L());
            w.MoS(d).Modus = 0; w.Show(MK); Settle(); Tippe(w, "mo-version", "eins"); Assert.Contains("drei Zahlen", w.ProgramMessage(MK)); w.Find<ListBox>("mo-mods").SelectedIndex = 0; Settle(); Assert.Equal("beispiel-nacht", w.MoS(d).ModId);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Mods: Paket einlesen nur durch die Person, kommt ausgeschaltet, vorhandener Mod erst nach Ja ersetzt, feindliches Paket ändert nichts, PNG braucht Lizenz")]
    public void Mods_pakete()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, MK, "beispiel"); var f = Exportiere(w, MK, "paket"); w.MoWeg(d); Assert.Single(MainWindow.MoWerk(d).Mods); KiFeld.SetValue(w, 1); try { w.MoEinlesen(d, f); w.MoPng(d, f); w.MoErsetzen(d); } finally { KiFeld.SetValue(w, 0); } Assert.Single(MainWindow.MoWerk(d).Mods);
            w.MoEinlesen(d, f); var m = MainWindow.MoWerk(d).Mods[^1]; Assert.Equal(("Leichter Einstieg", false, true), (m.Name, m.An, m.Fremd)); w.MoEinlesen(d, f); w.Show(MK); Settle(); Assert.NotNull(w.TryFind<StackPanel>("mo-wartet")); Tap(w, "mo-behalten"); Assert.Equal(2, MainWindow.MoWerk(d).Mods.Count); w.MoEinlesen(d, f); w.Show(MK); Settle(); Tap(w, "mo-ersetzen"); Assert.Equal(2, MainWindow.MoWerk(d).Mods.Count);
            var boese = Path.Combine(root, "boese.trendomod"); using (var z = ZipFile.Open(boese, ZipArchiveMode.Create)) { using var s = z.CreateEntry("../start.exe").Open(); s.WriteByte(77); } var vorher = d.Data.ToJsonString(); w.ProgramRun(MK, () => w.MoEinlesen(d, boese)); Assert.Contains("nicht eingelesen", w.ProgramMessage(MK)); Assert.Equal(vorher, d.Data.ToJsonString());
            var b = PixelSpiel.Aus(MainWindow.MoWerk(d).Spiel.Daten).Bilder.First(x => x is { W: 16, H: 16 }); var png = Path.Combine(root, "neu.png"); File.WriteAllBytes(png, Png(16, 16, (x, y) => ((byte)(x * 15), 90, 40, 255))); w.MoS(d).Schluessel = "bild:" + b.Id; w.MoPng(d, png); w.Show(MK); Settle(); Tap(w, "mo-ein-ja"); Assert.Contains("woher", w.ProgramMessage(MK)); w.Find<TextBox>("mo-ein-quelle").Text = "selbst gemacht"; w.Find<TextBox>("mo-ein-lizenz").Text = "CC0"; Tap(w, "mo-ein-ja");
            Assert.Contains(MainWindow.MoWerk(d).Mods.SelectMany(x => x.Eintraege), e => e.Schluessel == "bild:" + b.Id && e.Lizenz == "CC0"); Assert.NotNull(w.TryFind<WrapPanel>("mo-bilder")); Tap(w, "mo-b-verwerfen"); Assert.DoesNotContain(MainWindow.MoWerk(d).Mods.SelectMany(x => x.Eintraege), e => e.Art == "bild");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Mods: Browserspiel aus „Spiele bauen“ wählen, Level in der Arbeitskopie umbauen, mit Mod spielen, ZIP bauen; Original bleibt, Engine-Spiel ehrlich abgelehnt")]
    public void Mods_spiele_bauen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var g = w.ProgramNew("spiele-programm", "retro-plattform"); var orig = g.Data.ToJsonString(); var d = Open(w, MK); Tap(w, "mo-nehmen"); Assert.Equal("spiele", MainWindow.MoWerk(d).Spiel.Art); w.MoWert(d, "lives", "7"); w.MoArbeitskopie(d); Settle(); var k = w.ProgramActive("spiele-programm")!; Assert.NotSame(g, k);
            k.Edit("Münze", x => { var l = x["level"]!.AsArray(); var z = l[2]!.GetValue<string>(); l[2] = z[..4] + "oo" + z[6..]; }); w.Show(MK); Settle(); w.ProgramRun(MK, () => w.MoUebernehmen(d)); Assert.Equal(["level", "wert"], MainWindow.MoWerk(d).Mods[0].Eintraege.Select(e => e.Art).Order()); w.Show(MK); Settle(); Assert.NotNull(w.TryFind<StackPanel>("mo-eintrag"));
            w.MoSpielen(d); w.Show(MK); Settle(); var c = w.Find<PlaytestCanvas>("mo-spiel"); Assert.Equal(7, c.Sim.Lives); c.Tick(right: true); using (var z = ZipFile.OpenRead(Exportiere(w, MK, "zip"))) { Assert.Contains(z.Entries, e => e.Name == "index.html"); Assert.Contains(z.Entries, e => e.Name == "MODS.txt"); }
            Assert.Equal(orig, g.Data.ToJsonString()); w.ProgramNew("spiele-programm", "action3d"); w.ProgramNew(MK, "leer"); w.Show(MK); Settle(); var q = w.MoQuellen(); Assert.Contains("Browserspiele", Assert.Throws<ArgumentException>(() => q[^1].Laden()).Message);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Mods-KI: ändert genau einen Wert im Mod nach „Ja, behalten“, ein Rückgängig-Schritt; Löschen, neue Mods und das Original sind geschützt")]
    public async Task Mods_ki()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            var ki = new FixedKi(_ => Plan("mod.wert", new JsonObject { ["ziel"] = "Leben der Spielfigur", ["zahl"] = "4" })); w.KiBackendsOverride = () => [ki]; var d = Open(w, MK, "beispiel"); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; int L() => MainWindow.MoWerk(d).Mods[0].Eintraege.First(e => e.Ziel == "leben").Inhalt["wert"]!.GetValue<int>();
            Assert.Equal("vorschau", await Ask(w, MK, "Gib der Spielfigur im Mod bitte genau 4 Leben")); Assert.Equal(vorher, d.Data.ToJsonString()); Assert.Contains(ki.Texte, x => x.Contains("Leben der Spielfigur"));
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message); Assert.Equal((4, hist + 1), (L(), d.History.Count)); Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(MK)!.Data.ToJsonString());
            var a = d.Data; string? Nach(Action<ModWerk> t) { var x = ModWerk.Aus(a); t(x); return MainWindow.MoKiCheck(a, x.Json()); }
            Assert.Null(Nach(x => ModBau.Wert(x, x.Mods[1], "tempo", 120))); Assert.NotNull(Nach(x => x.Mods.RemoveAt(0))); Assert.NotNull(Nach(x => x.Mods[0].An = false)); Assert.NotNull(Nach(x => x.Mods[0].Name = "x")); Assert.NotNull(Nach(x => x.Spiel.Name = "x")); Assert.NotNull(Nach(x => x.Vorrang["wert:leben"] = x.Mods[0].Id)); Assert.NotNull(Nach(x => x.Mods[0].Eintraege.RemoveAt(0)));
            Assert.NotNull(Nach(x => { ModBau.Wert(x, x.Mods[0], "leben", 1); ModBau.Wert(x, x.Mods[0], "sprung", 20); })); var art = PixelSpiel.Aus(MainWindow.MoWerk(d).Spiel.Daten).Arten[0].Id; Assert.Null(Nach(x => ModBau.Figur(x, x.Mods[0], art, q => q.Tempo = 11))); Assert.NotNull(Nach(x => ModBau.Figur(x, x.Mods[0], art, q => q.Name = "x")));
            var m = await PlatteE2E.Bridge(w, MK, Path.Combine(root, "claude-mo")); foreach (var k in new[] { "prog-cmd-mo-paket", "prog-cmd-mo-png" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Assert.True(r.Failed, k + ": " + r.Text); }
        }
        finally { PlatteE2E.End(); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }
}
