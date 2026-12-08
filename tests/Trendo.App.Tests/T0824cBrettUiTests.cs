using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Brett;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0824c „Brettspiele entwerfen“ vom Klick bis zur Datei.</summary>
[Collection("Claude")]
public class T0824cBrett_Ui
{
    const string BG = MainWindow.BrettKey;
    static BrettBuch B(ProgramDocument d) => MainWindow.BgBuch(d);
    static void Zeige(MainWindow w, ProgramDocument d, string a) { w.BgZeige(d, a); w.Show(BG); Settle(); Assert.Null(w.TryFind<Control>("bg-fehler")); }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 Menüleiste: Knopfleiste aus → Plan, Karten, Regelheft, Partie, Schachtel und alle Ansichten über das Menü; der goldene Hauptschritt wandert mit")]
    public void Menue_alles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(BG); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(BG)!;
            Menue(w, BG, "bg-strecke"); var n = B(d).Plan.Felder.Count; Assert.InRange(n, 20, 40); Menue(w, BG, "bg-feld-weg"); Assert.Equal(n - 1, B(d).Plan.Felder.Count); Menue(w, BG, "bg-feld"); Assert.Equal(n, B(d).Plan.Felder.Count);
            Menue(w, BG, "bg-karten"); Menue(w, BG, "bg-plaettchen"); Menue(w, BG, "bg-marker"); Assert.Equal(["rechteck", "hex", "rund"], B(d).Serien.Select(s => s.Form)); Menue(w, BG, "bg-karte"); Assert.Equal(2, B(d).Serien[^1].Karten.Count); Menue(w, BG, "bg-karte-weg"); Menue(w, BG, "bg-schachtel-serie"); Menue(w, BG, "bg-serie-weg"); Assert.Equal(2, B(d).Serien.Count);
            foreach (var _ in Brettspiel.Kapitel.Where(k => k.Pflicht)) Menue(w, BG, "bg-kapitel"); Assert.All(Brettspiel.Kapitel.Where(k => k.Pflicht), k => Assert.Contains(B(d).Regelheft, r => r.Art == k.Id)); Menue(w, BG, "bg-material"); Assert.Contains("Karten", B(d).Regelheft.First(k => k.Art == "material").Text);
            Menue(w, BG, "bg-partie-start"); Menue(w, BG, "bg-wurf"); Assert.Single(B(d).Partie.Zuege); Menue(w, BG, "bg-zurueck"); Assert.Empty(B(d).Partie.Zuege);
            foreach (var a in Brettspiel.Ansichten) { Menue(w, BG, "bg-v-" + a.Id); Assert.Equal(a.Id, B(d).Ansicht); Assert.Null(w.TryFind<Control>("bg-fehler")); } Menue(w, BG, "bg-leeren"); Assert.Empty(B(d).Plan.Felder);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 Plan: erster Schritt, Klick setzt ein Feld, Ziehen verschiebt es, Umschalt und Klick verbindet, Pfeile wandern, Enter setzt, Entf entfernt; Rastergröße bei belegtem Plan ändert nichts")]
    public void Spielplan()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, BG); Tap(w, "prog-first-step"); Assert.InRange(B(d).Plan.Felder.Count, 20, 40); BueroAusbau_Ui.Cmd(w, "prog-cmd-bg-leeren"); Assert.Empty(B(d).Plan.Felder);
            BrettCanvas C() => w.Find<BrettCanvas>("bg-plan"); Point P(int i) { var z = C().Zellen[i]; return C().TranslatePoint(C().Stelle(z.X, z.Y), w)!.Value; } void K(int i, RawInputModifiers m = RawInputModifiers.None) { w.MouseDown(P(i), MouseButton.Left, m); w.MouseUp(P(i), MouseButton.Left, m); Settle(); }
            C().BringIntoView(); Settle(); K(0); var f = Assert.Single(B(d).Plan.Felder); Assert.Equal(C().Zellen[0], (f.X, f.Y)); K(2); Assert.Equal(2, B(d).Plan.Felder.Count); var wege = B(d).Plan.Wege.Count; K(0, RawInputModifiers.Shift); Assert.NotEqual(wege, B(d).Plan.Wege.Count);
            w.MouseDown(P(2), MouseButton.Left); w.MouseMove(P(4)); w.MouseUp(P(4), MouseButton.Left); Settle(); Assert.Equal(2, B(d).Plan.Felder.Count); Assert.Contains(B(d).Plan.Felder, x => (x.X, x.Y) == C().Zellen[4]); Assert.DoesNotContain(B(d).Plan.Felder, x => (x.X, x.Y) == C().Zellen[2]);
            Assert.True(C().IsFocused); Taste(w, Key.Right, PhysicalKey.ArrowRight); Taste(w, Key.Enter, PhysicalKey.Enter); Assert.Contains(B(d).Plan.Felder, x => (x.X, x.Y) == C().Zellen[5]); Assert.True(C().IsFocused); Taste(w, Key.Delete, PhysicalKey.Delete); Assert.Equal(2, B(d).Plan.Felder.Count);
            var vor = d.Data.ToJsonString(); Tippe(w, "bg-p-mass", "12"); Assert.Equal(vor, d.Data.ToJsonString()); Assert.Contains("leeren Plan", w.ProgramMessage(BG)); Tippe(w, "bg-p-b", "breit"); Assert.Equal(vor, d.Data.ToJsonString());
            K(0); Tippe(w, "bg-f-text", "Quelle"); w.Find<ComboBox>("bg-f-wirkung").SelectedIndex = Array.FindIndex(Brettspiel.Wirkungen, x => x.Id == "vor"); Settle(); Tippe(w, "bg-f-wert", "3"); var q = B(d).Plan.Felder.Single(x => x.Text == "Quelle"); Assert.Equal(("vor", 3), (q.Wirkung, q.Wert));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 Karten und Regeltext: Tabelle wird eine neue Serie, SVG ein Symbol, kaputte Dateien ändern nichts; getippter Regeltext überlebt Ansichtswechsel und ist ein Rückgängig-Schritt")]
    public async Task Karten_und_regeln()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, BG, "beispiel"); Zeige(w, d, "karten"); var n = B(d).Serien.Count; var alt = Brettspiel.Json(B(d))["Serien"]?.ToJsonString() ?? B(d).Serien[0].Name; var csv = Path.Combine(root, "Wetter.csv"); File.WriteAllText(csv, "Anzahl;Titel;Text;Symbol\r\n2;Regen;Geh 1 zurück;tropfen\r\n3;Sonne;Geh 2 vor;sonne\r\n", new UTF8Encoding(true));
            w.PickOverride = _ => Task.FromResult<string[]?>([csv]); BueroAusbau_Ui.Cmd(w, "prog-cmd-bg-csv"); await Until(() => B(d).Serien.Count == n + 1, what: () => w.ProgramMessage(BG)); var s = B(d).Serien[^1]; Assert.Equal((2, 5), (s.Karten.Count, s.Karten.Sum(k => k.Anzahl))); Assert.Equal("Regen", Brettspiel.Wert(s, s.Karten[0], "Titel"));
            var svg = Path.Combine(root, "Blatt.svg"); File.WriteAllText(svg, "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 10 10\"><path d=\"M0 0H10V10H0Z\"/></svg>"); w.PickOverride = _ => Task.FromResult<string[]?>([svg]); BueroAusbau_Ui.Cmd(w, "prog-cmd-bg-symbol"); await Until(() => B(d).Symbole.Any(y => y.Name == "Blatt" || y.Name.StartsWith("Blatt", StringComparison.Ordinal)), what: () => w.ProgramMessage(BG));
            var vor = d.Data.ToJsonString(); File.WriteAllText(svg, "<svg><!DOCTYPE"); w.PickOverride = _ => Task.FromResult<string[]?>([svg]); w.Show(BG); BueroAusbau_Ui.Cmd(w, "prog-cmd-bg-symbol"); await Until(() => !w.ProgramMessage(BG).StartsWith("Symbol „", StringComparison.Ordinal), what: () => w.ProgramMessage(BG)); Assert.Equal(vor, d.Data.ToJsonString());
            w.Show(BG); Settle(); Tippe(w, "bg-w-0", "Nebel"); Assert.Equal("Nebel", BrettPartie.Titel(Brettspiel.Serie(B(d))!, 0)); var l = w.Find<ListBox>("bg-kartenliste"); ((ListBoxItem)l.SelectedItem!).Focus(NavigationMethod.Tab); Settle(); Taste(w, Key.Down, PhysicalKey.ArrowDown); Assert.Equal(1, B(d).AktivKarte); Tap(w, "bg-e-neu-text"); Tippe(w, "bg-e-x", "7,5"); Assert.Equal(7.5, Brettspiel.Serie(B(d))!.Elemente[^1].X);

            Zeige(w, d, "regeln"); var h = d.History.Count; var davor = B(d).Regelheft[0].Text; var t = w.Find<TextBox>("bg-k-text"); t.Focus(); Settle(); t.Text = "Wer"; t.Text = "Wer zuerst"; t.Text = "Wer zuerst am Ziel ist, gewinnt."; Settle(); Assert.Equal(h + 1, d.History.Count); Zeige(w, d, "plan"); Zeige(w, d, "regeln"); Assert.Equal("Wer zuerst am Ziel ist, gewinnt.", w.Find<TextBox>("bg-k-text").Text);
            while (B(d).Regelheft[0].Text != davor && d.History.Count > h - 1 && d.History.Count > 0) Tap(w, "prog-undo"); Assert.Equal(davor, B(d).Regelheft[0].Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 Spielen: Partie für drei Personen mit Protokoll und Zurücknehmen, Hand bleibt verdeckt; Chancen zeigen 58,3 % für 2W6 ab 7; Simulation zeigt Streubereich und verschwindet nach Regeländerung")]
    public async Task Spielen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, BG, "beispiel"); Zeige(w, d, "partie"); Tippe(w, "bg-g-namen", "Erika, Max, Ole"); Tap(w, "bg-g-neu"); Assert.Equal(3, B(d).Partie.Spieler.Count); Assert.Contains("Erika ist dran", w.Find<TextBlock>("bg-g-dran").Text);
            Tap(w, "bg-g-ziehen"); Assert.Null(w.TryFind<ComboBox>("bg-g-legen")); w.Find<CheckBox>("bg-g-hand").IsChecked = true; Settle(); Assert.NotNull(w.TryFind<ComboBox>("bg-g-legen")); Tap(w, "bg-g-wurf"); Assert.Null(w.TryFind<ComboBox>("bg-g-legen")); var st = BrettPartie.Stand(B(d)); Assert.True(st.Nr[0] > 0); Assert.Equal(st.Protokoll.Count, w.Find<ListBox>("bg-protokoll").ItemCount);
            var z = B(d).Partie.Zuege.Count; Tap(w, "bg-g-zurueck"); Assert.Equal(z - 1, B(d).Partie.Zuege.Count); Assert.Equal(0, BrettPartie.Stand(B(d)).Dran); Tap(w, "bg-g-wurf"); Assert.Equal(st.Nr, BrettPartie.Stand(B(d)).Nr);
            for (var i = 0; i < 400 && !BrettPartie.Stand(B(d)).Vorbei; i++) w.BgZug(d, "wurf"); w.Show(BG); Settle(); Assert.True(BrettPartie.Stand(B(d)).Vorbei); Assert.Null(w.TryFind<Button>("bg-g-wurf"));

            Zeige(w, d, "chancen"); Tippe(w, "bg-q-wuerfel", "2W6"); Tippe(w, "bg-q-min", "7"); Assert.Contains("58,3 %", w.Find<TextBlock>("bg-q-ergebnis").Text); Tippe(w, "bg-q-gesamt", "40"); Tippe(w, "bg-q-treffer", "4"); Tippe(w, "bg-q-ziehen", "5"); Tippe(w, "bg-q-gut", "1"); Assert.Contains("42,7 %", w.Find<TextBlock>("bg-q-stapel").Text); var vor = d.Data.ToJsonString(); Tippe(w, "bg-q-wuerfel", "zwei"); Assert.Equal(vor, d.Data.ToJsonString());
            Zeige(w, d, "simulation"); Tap(w, "bg-b-los"); await Until(() => w.BgErgebnis(d) is not null, 60000, () => w.ProgramMessage(BG)); Settle(); var e = w.BgErgebnis(d)!; Assert.All(e.Plaetze, p => Assert.True(p.Von < p.Anteil && p.Anteil < p.Bis)); Assert.Contains("zwischen", w.Find<TextBlock>("bg-platz-0").Text); Assert.Contains("Streuung", w.Find<TextBlock>("bg-dauer").Text); Tippe(w, "bg-b-wuerfel", "1W4"); Assert.Null(w.BgErgebnis(d)); Assert.Null(w.TryFind<Control>("bg-dauer"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 Dateien: alle Exporte vom Klick bis zur Datei, PNG hat 300 dpi, kein Benutzerpfad in den Dateien; leeres Regelheft wird abgelehnt; die KI gibt nichts an den 3D-Druck")]
    public async Task Dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, BG, "beispiel"); var ordner = Environment.GetEnvironmentVariable("TRENDO_T0824C_DATEIEN"); var alle = new List<string>();
            foreach (var n in new[] { "bogen", "alles", "plan-blaetter", "regelheft", "plan", "schachtel", "schachtel-blaetter", "karte-png", "plan-png", "csv", "stl", "3mf" })
            {
                var f = await Exportiere(w, BG, n); alle.Add(f); var k = File.ReadAllBytes(f); if (Path.GetExtension(f) == ".pdf") Assert.Equal("%PDF"u8.ToArray(), k[..4]); Assert.DoesNotContain(root, Encoding.Latin1.GetString(k)); Assert.DoesNotContain(Environment.UserName, Encoding.Latin1.GetString(k), StringComparison.OrdinalIgnoreCase); if (ordner is { Length: > 0 }) { Directory.CreateDirectory(ordner); File.Copy(f, Path.Combine(ordner, n + Path.GetExtension(f)), true); }
            }
            Assert.Equal(alle.Count, alle.Distinct(StringComparer.OrdinalIgnoreCase).Count()); Assert.All(alle, f => Assert.True(File.Exists(f), f)); var png = File.ReadAllBytes(alle[7]); int Px(int o) => System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(o)); var s = Brettspiel.Serie(B(d))!; Assert.InRange(Px(16), s.B / 25.4 * 300 - 2, s.B / 25.4 * 300 + 2); Assert.InRange(Px(20), s.H / 25.4 * 300 - 2, s.H / 25.4 * 300 + 2);
            Assert.True(new FileInfo(alle[10]).Length > 10_000); MainWindow.AssistQuiet++; try { Assert.Throws<InvalidOperationException>(() => w.BgDrucken3d(d)); } finally { MainWindow.AssistQuiet--; }
            var leer = w.ProgramNew(BG, "leer"); w.Show(BG); Settle(); Tap(w, "prog-export-regelheft"); await Until(() => w.ProgramMessage(BG).Contains("noch leer"), what: () => w.ProgramMessage(BG)); Assert.Empty(B(leer).Regelheft);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0824c STUDIO-BOARDGAME-01 KI „karten.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Notiz geht nicht an die KI; auch mit JSON-Liste")]
    [InlineData("Regen: Geh 1 zurück|Sonne: Geh 2 vor|Wind: Setz aus")] [InlineData("Regen: Geh 1 zurück|Sonne: Geh 2 vor|Wind: Setz aus|Regen: Geh 1 zurück|Sonne: Geh 2 vor|Wind: Setz aus")] [InlineData("Regen: Geh 1 zurück\nSonne: Geh 2 vor\nWind: Setz aus")] [InlineData("[\"Regen: Geh 1 zurück\", \"Sonne: Geh 2 vor\", \"Wind: Setz aus\"]")]
    public async Task Ki(string karten)
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            await KiLauf(w, BG, Plan("karten.anlegen", new() { ["name"] = "Wetter", ["karten"] = karten, ["symbol"] = "stern", ["anzahl"] = "2" }), "Mach drei Wetterkarten für mein Wegspiel, jede zweimal", j => { var b = Brettspiel.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, Brettspiel.Json(b)); },
                d => { var s = B(d).Serien.Single(x => x.Name == "Wetter"); Assert.Equal((3, 6), (s.Karten.Count, s.Karten.Sum(k => k.Anzahl))); Assert.Equal("Geh 2 vor", s.Karten[1].Werte[1]); });
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c Vorschläge beider Studios haben mindestens 8 Wörter und gehen damit an die KI statt in Rückfragen")]
    public void Vorschlaege()
    {
        var (w, _, _) = Ui.Open();
        try { foreach (var key in new[] { BG, MainWindow.KlangKey }) { Open(w, key, "beispiel"); for (var i = 0; i < 3; i++) { var t = (string)w.Find<Button>("auftrag-chip-" + i).Content!; Assert.True(t.Split(' ').Length >= Trendo.Core.Programs.AssistChain.KiFirstWords, t); } } }
        finally { w.Close(); }
    }

    [Fact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 KI-Antwort mit ausgeschriebenen Feldnamen (Echtlauf qwen3:14b) wird zu 2 Karten statt 10, die Wirkung steht auch im Text; unbekannte Wirkung entfällt")]
    public void Ki_feldnamen()
    {
        const string roh = "Titel: Wetterumschwung|Text: Ein Sturm wirbelt Sand. |Symbol: wind|Wirkung: vor|Wert: 3|Titel: Wildtier|Text: Ein Bär steht im Weg. |Symbol: baer|Wirkung: aussetzen|Wert: 1"; MainWindow.BgKiKarte[] soll = [new("Wetterumschwung", "Ein Sturm wirbelt Sand. Zieh 3 Felder vor.", "wind", "vor", 3), new("Wildtier", "Ein Bär steht im Weg. Setz 1 Runde aus.", "baer", "aussetzen", 1)];
        Assert.Equal(soll, MainWindow.BgKartenAus(roh)); Assert.Equal(soll, MainWindow.BgKartenAus("[{\"titel\":\"Wetterumschwung\",\"text\":\"Ein Sturm wirbelt Sand.\",\"symbol\":\"wind\",\"wirkung\":\"vor\",\"wert\":3},{\"text\":\"Ein Bär steht im Weg.\",\"titel\":\"Wildtier\",\"symbol\":\"baer\",\"wirkung\":\"aussetzen\",\"wert\":\"1\"}]"));
        Assert.Equal([new("Regen", "Nass.")], MainWindow.BgKartenAus("Titel: Regen, Text: Nass., Wirkung: explodieren, Wert: 9")); Assert.Empty(MainWindow.BgKartenAus("||"));
    }

    [Fact(DisplayName = "T-0824c STUDIO-BOARDGAME-01 KiCheck: nur neue Serien; Änderungen und Löschen abgelehnt; Notiz und Namen der Mitspielenden fehlen in der KI-Sicht")]
    public void Ki_check()
    {
        static BrettBuch N() { var b = Brettspiel.BeispielBuch(); b.Notiz = "privat"; b.Partie.Spieler = ["Erika Muster", "Max Beispiel"]; return b; }
        var a = Brettspiel.Json(N()); BrettBuch M(Action<BrettBuch> f) { var b = Brettspiel.Lesen(a); f(b); return b; }
        Assert.Null(MainWindow.BgKiCheck(a, Brettspiel.Json(M(b => Brettspiel.NeueSerie(b, "karte", "Neu"))))); foreach (var f in new Action<BrettBuch>[] { b => b.Serien[0].Karten[0].Anzahl++, b => b.Serien.RemoveAt(b.Serien.Count - 1), b => b.Plan.Farbe = "#FFFFFF", b => b.Notiz = "", b => b.Regelheft.RemoveAt(0) }) Assert.NotNull(MainWindow.BgKiCheck(a, Brettspiel.Json(M(f))));
        var s = MainWindow.BgKiSicht(a).ToJsonString(); Assert.DoesNotContain("privat", s); Assert.DoesNotContain("Erika", s);
    }

    [AvaloniaFact(DisplayName = "T-0824c (STUDIO-BOARDGAME-01) ECHT: lokale KI (Ollama) schreibt Karten (nur mit TRENDO_T0824C_ECHT)")]
    public Task Real_local_ki() => Echt(BG, "Brettspiele entwerfen", "echtlauf-lokale-ki-brett.md", "Mach sechs Ereigniskarten für ein Wanderspiel, jede zweimal.", d => { var s = B(d).Serien[^1]; Assert.Equal((6, 12), (s.Karten.Count, s.Karten.Sum(k => k.Anzahl))); Assert.All(s.Karten, k => { Assert.DoesNotContain(k.Werte[0], s.Spalten); Assert.True(k.Werte[1].Length > 5); }); return $"Serie „{s.Name}“, {s.Karten.Count} Karten, {s.Karten.Sum(k => k.Anzahl)} Stück: {string.Join(" / ", s.Karten.Select(k => k.Werte[0] + " = " + k.Werte[1]))}"; });
}
