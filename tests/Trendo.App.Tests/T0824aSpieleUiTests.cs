using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Pixel;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0824a „Spiele zum Bauen“: vom Klick bis zur Datei. Ohne Ton, ohne fremde Programme. Echtlauf der lokalen KI nur mit TRENDO_T0824A_ECHT=&lt;Ordner&gt;.</summary>
[Collection("Claude")]
public partial class T0824aSpiele_Ui
{
    const string PK = MainWindow.PixelKey;

    sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Texte = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Texte.AddRange(messages.Select(m => m.Content)); return Task.FromResult(reply(messages[^1].Content)); }
    }

    static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    static async Task Until(Func<bool> ok, int ms = 10000, string? was = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), was ?? "Bedingung nicht erreicht"); }
    static async Task Fertig(MainWindow w, int ms = 10000) { await Until(() => w.GtLetzterLauf.IsCompleted, ms); Settle(); }
    static void Tap(MainWindow w, string name) { var b = w.Find<Button>(name); b.BringIntoView(); Settle(); RealClick(w, b); Settle(); }
    static void Haken(MainWindow w, string name) { var b = w.Find<CheckBox>(name); b.IsChecked = !b.IsChecked; Settle(); }
    static void Waehle(MainWindow w, string name, string text) { var c = w.Find<ComboBox>(name); var i = c.Items.Cast<object>().ToList().FindIndex(x => ((x as ContentControl)?.Content ?? x)?.ToString() == text); Assert.True(i >= 0, name + ": „" + text + "“ fehlt"); c.SelectedIndex = i; Settle(); }
    static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
    static void Taste(MainWindow w, Key k, int n = 1) { for (var i = 0; i < n; i++) { w.KeyPress(k, RawInputModifiers.None, PhysicalKey.None, null); w.KeyRelease(k, RawInputModifiers.None, PhysicalKey.None, null); Settle(); } }
    static void Zurueck(MainWindow w) { w.KeyPress(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null); w.KeyRelease(Key.Z, RawInputModifiers.Control, PhysicalKey.Z, null); Settle(); }
    static void Zieh(MainWindow w, Control c, Point a, Point b, MouseButton m = MouseButton.Left)
    {
        c.BringIntoView(new Rect(a, new Size(1, 1))); Settle(); var p = c.TranslatePoint(a, w)!.Value; var q = c.TranslatePoint(b, w)!.Value;
        w.MouseDown(p, m); for (var i = 1; i <= 4; i++) w.MouseMove(p + (q - p) * (i / 4.0)); w.MouseUp(q, m); Settle();
    }

    static ProgramDocument Open(MainWindow w, string key, string tpl = "leer", int level = UserLevel.Erweitert)
    {
        w.Width = 1600; w.Height = 1300; w.ProgramSetLevel(level); w.Show(key); Settle(); if (w.Windows.Active is { Maximized: false } gross) { w.Windows.ToggleMaximize(gross.Id); w.Show(key); Settle(); } // Programmfenster groß wie im Alltag
        if (w.ProgramActive(key) is null) RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); else { w.ProgramNew(key, tpl); w.Show(key); }
        Settle(); return w.ProgramActive(key)!;
    }

    static string Exportiere(MainWindow w, string key, string name)
    {
        RealClick(w, w.Find<Button>("prog-export-" + name)); Settle(); var m = w.ProgramMessage(key);
        Assert.True(m.StartsWith("Exportiert:", StringComparison.Ordinal), name + ": " + m); var f = m["Exportiert: ".Length..].Trim(); Assert.True(File.Exists(f) && new FileInfo(f).Length > 20, f); return f;
    }

    static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000)
    {
        var audits = w.Core.Audit.ReadAll().Count;
        bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key, StringComparison.Ordinal));
        bool Da() => NoPlan() || w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !Da(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Da(), $"Phase {w.AssistLast?.Phase}: {w.AssistLast?.Message}"); Assert.False(NoPlan(), "kein Plan: " + w.AssistLastKiAnswer);
        return w.AssistLast!.Value.Phase;
    }

    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.False(w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "prog-ribbon") is { IsEffectivelyVisible: true }, "Knopfleiste ist sichtbar");
        Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine Menüleiste");
        var e = ((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => Flat(t.Items)).FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"„{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true, e.Label); e.Run!(); Settle();
    }
    static byte[] Png(int w, int h, Func<int, int, (byte, byte, byte, byte)> f)
    { var p = new Pixmap(w, h); for (var i = 0; i < w * h; i++) (p.Px[i * 4], p.Px[i * 4 + 1], p.Px[i * 4 + 2], p.Px[i * 4 + 3]) = f(i % w, i / w); return PngCodec.Encode(p); }
    static readonly System.Reflection.FieldInfo KiFeld = typeof(MainWindow).GetField("_kiActing", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;

    // ===================================================================== Pixel-Spiele

    [AvaloniaFact(DisplayName = "T-0824a Pixel-Spiele: Knopfleiste aus → Regel, Bild, Level, Kachel, Figur, Ansichten und Spielen über das Menü")]
    public void Pixel_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.ProgramSetLevel(UserLevel.Erweitert); w.Width = 1600; w.Height = 1100; w.Show(PK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(PK)!; var s = MainWindow.PgSpiel(d);
            Menue(w, PK, "pg-regel"); Assert.Equal(s.Regeln.Count + 1, MainWindow.PgSpiel(d).Regeln.Count); Menue(w, PK, "pg-regel-weg");
            Menue(w, PK, "pg-bild"); Menue(w, PK, "pg-bild-gross"); Menue(w, PK, "pg-kopie"); Menue(w, PK, "pg-spiegeln"); Menue(w, PK, "pg-kippen"); Menue(w, PK, "pg-drehen"); Menue(w, PK, "pg-bild-weg"); Assert.Equal(s.Bilder.Count + 2, MainWindow.PgSpiel(d).Bilder.Count);
            Menue(w, PK, "pg-level"); Menue(w, PK, "pg-level-kopie"); Menue(w, PK, "pg-level-weg"); Menue(w, PK, "pg-kachel"); Menue(w, PK, "pg-kachel-weg"); Menue(w, PK, "pg-figur"); Menue(w, PK, "pg-figur-weg");
            var n = MainWindow.PgSpiel(d); Assert.Equal((s.Level.Count + 1, s.Kacheln.Count, s.Arten.Count, s.Regeln.Count), (n.Level.Count, n.Kacheln.Count, n.Arten.Count, n.Regeln.Count)); Assert.Null(n.Problem());
            for (var i = 0; i < 4; i++) { Menue(w, PK, "pg-v-" + i); Assert.Equal(i, w.PgS(d).Modus); }
            Menue(w, PK, "pg-stop"); Assert.Contains("keine Prüfung", w.ProgramMessage(PK)); Menue(w, PK, "pg-spielen"); Assert.NotNull(w.TryFind<PixelSpielFlaeche>("pg-spiel"));
            foreach (var b in new[] { "pg-png", "pg-tiled", "pg-pruefen" }) Assert.Contains(((IEnumerable<MenuTop>)w.ActiveMenuBar()!.Tag!).SelectMany(t => Flat(t.Items)), c => c.Id == "prog-cmd-" + b);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Zeichnen: Maus und Tastatur malen, Spiegel, Ebene, Einzelbild, Füllen, Aufnehmen, Farbe; jeder Strich ist ein Rückgängig-Schritt")]
    public void Pixel_zeichnen()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PK); Tap(w, "prog-cmd-pg-bild"); PixelBild B() => MainWindow.PgSpiel(d).BildOf(w.PgS(d).BildId)!; PixelBildFlaeche F() => w.Find<PixelBildFlaeche>("pg-flaeche");
            var leer = d.Data.ToJsonString(); var hist = d.History.Count; Zieh(w, F(), F().Mitte(2, 3), F().Mitte(6, 3)); Assert.Equal("..00000.........", B().Bilder[0][0].Substring(48, 16)); Assert.Equal(hist + 1, d.History.Count);
            F().Focus(); Zurueck(w); Assert.Equal(leer, d.Data.ToJsonString());
            // rechte Maustaste radiert
            Zieh(w, F(), F().Mitte(2, 3), F().Mitte(6, 3)); Zieh(w, F(), F().Mitte(4, 3), F().Mitte(4, 3), MouseButton.Right); Assert.Equal("..00.00.........", B().Bilder[0][0].Substring(48, 16));
            // Tastatur: Zeiger steht auf (4,3) → zwei nach unten, malen, eins nach rechts, malen, radieren
            F().Focus(); Settle(); Taste(w, Key.Down, 2); Taste(w, Key.Enter); Assert.True(F().IsFocused, "Fokus nach dem Malen weg"); Taste(w, Key.Right); Taste(w, Key.Enter); Assert.Equal("....00..........", B().Bilder[0][0].Substring(80, 16));
            Taste(w, Key.Delete); Assert.Equal("....0...........", B().Bilder[0][0].Substring(80, 16));
            Haken(w, "pg-spx"); Zieh(w, F(), F().Mitte(0, 8), F().Mitte(0, 8)); Assert.Equal("0..............0", B().Bilder[0][0].Substring(128, 16)); Haken(w, "pg-spx");
            Tap(w, "pg-eb-neu"); Zieh(w, F(), F().Mitte(1, 8), F().Mitte(1, 8)); Assert.Equal((2, '.', '0'), (B().Ebenen.Count, B().Bilder[0][0][129], B().Bilder[0][1][129])); Tap(w, "pg-eb-aus"); Assert.Equal('.', B().Zusammen(0)[129]); Tap(w, "pg-eb-weg"); Assert.Single(B().Ebenen);
            Tap(w, "pg-film-neu"); Assert.Equal((2, 1), (B().Bilder.Count, w.PgS(d).Bild)); Zieh(w, F(), F().Mitte(15, 15), F().Mitte(15, 15)); Assert.NotEqual(B().Bilder[0][0], B().Bilder[1][0]);
            Tap(w, "pg-film-vor"); Assert.Equal('0', B().Bilder[0][0][^1]); Tippe(w, "pg-b-fps", "12"); Assert.Equal(12, B().Fps);
            w.PgS(d).Farbe = '2'; Tap(w, "prog-cmd-pg-w-fuellen"); Zieh(w, F(), F().Mitte(10, 1), F().Mitte(10, 1)); Assert.Equal('2', B().Bilder[0][0][0]);
            Tap(w, "prog-cmd-pg-w-pipette"); Zieh(w, F(), F().Mitte(15, 15), F().Mitte(15, 15)); Assert.Equal('0', w.PgS(d).Farbe);
            Tippe(w, "pg-hex", "#12ab34"); Assert.Equal("#12ab34", MainWindow.PgSpiel(d).Farben[0]); var vor = d.Data.ToJsonString(); Tippe(w, "pg-hex", "kaputt"); Assert.Equal(vor, d.Data.ToJsonString()); Assert.NotEqual("", w.ProgramMessage(PK));
            Tippe(w, "pg-b-name", "Fuchs"); Assert.Equal("Fuchs", B().Name); Assert.Null(MainWindow.PgSpiel(d).Problem());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Karte, Figuren, Regeln: Kacheln malen, Figur und Start setzen, Größe ändern, Figur und Regel einstellen – und das Spiel verhält sich danach so")]
    public void Pixel_karte_figuren_regeln()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PK); PixelSpiel S() => MainWindow.PgSpiel(d); Tap(w, "pg-mode-1"); PixelKarteFlaeche F() => w.Find<PixelKarteFlaeche>("pg-karte"); var z = S().Kacheln[0].Z[0];
            Zieh(w, F(), F().Mitte(3, 2), F().Mitte(6, 2)); Assert.Equal(new(z, 4), S().Level[0].Boden[2].Substring(3, 4)); Zieh(w, F(), F().Mitte(4, 2), F().Mitte(4, 2), MouseButton.Right); Assert.Equal('.', S().Level[0].Boden[2][4]);
            Waehle(w, "pg-schicht", "Hinten"); Zieh(w, F(), F().Mitte(1, 1), F().Mitte(1, 1)); Assert.Equal((z, '.'), (S().Level[0].Hinten[1][1], S().Level[0].Boden[1][1])); Waehle(w, "pg-schicht", "Vorn"); Haken(w, "pg-kollision"); Assert.Contains(w.GetLogicalTexts(), t => t.StartsWith("Blau versperrt", StringComparison.Ordinal));
            // neue Figur „Kugel“ rechts vom Start; Entf nimmt sie weg, Eingabe setzt sie wieder
            Tap(w, "prog-cmd-pg-figur"); Tippe(w, "pg-a-name", "Kugel"); var art = S().Arten.Single(a => a.Name == "Kugel").Id; w.PgS(d).Setze = art; Tap(w, "pg-mode-1"); var l = S().Level[0]; bool Da() => S().Level[0].Objekte.Any(o => o.Art == art && o.X == l.StartX + 2 && o.Y == l.StartY);
            Zieh(w, F(), F().Mitte(l.StartX + 2, l.StartY), F().Mitte(l.StartX + 2, l.StartY)); Assert.True(Da()); Taste(w, Key.Delete); Assert.False(Da()); Taste(w, Key.Enter); Assert.True(Da());
            // Regel: Kugel berühren gibt 25 Punkte und lässt sie verschwinden
            Tap(w, "prog-cmd-pg-regel"); Waehle(w, "pg-r-art", "Kugel"); Tippe(w, "pg-r-tn-0", "25"); Tap(w, "pg-r-dazu"); Waehle(w, "pg-r-was-1", PixelSpiel.Taten.First(t => t.Id == "weg").Name); Assert.Contains("25 Punkte", S().RegelText(S().Regeln[^1]));
            var lauf = new PixelLauf(PixelBau.Daten(S())); for (var i = 0; i < 60; i++) lauf.Schritt(2); Assert.Equal(25, lauf.Punkte);
            Tippe(w, "pg-r-tn-0", "viel"); Assert.Contains("ganze Zahl", w.ProgramMessage(PK)); Assert.Equal(25, S().Regeln[^1].Dann[0].N);
            w.PgS(d).Setze = "start"; Tap(w, "pg-mode-1"); Zieh(w, F(), F().Mitte(5, 4), F().Mitte(5, 4)); Assert.Equal((5, 4), (S().Level[0].StartX, S().Level[0].StartY));
            var boden = S().Level[0].Boden[^1]; Tippe(w, "pg-l-h", $"{l.H + 3}"); Assert.Equal((l.H + 3, boden, 7), (S().Level[0].H, S().Level[0].Boden[^1], S().Level[0].StartY)); Tippe(w, "pg-l-w", "5"); Assert.Equal(l.W, S().Level[0].W);
            w.PgS(d).ArtId = art; Tap(w, "pg-mode-2"); Waehle(w, "pg-a-verhalten", PixelSpiel.Verhalten.First(v => v.Id == "laeuft").Name); Assert.Equal("laeuft", S().ArtOf(art)!.Verhalten);
            Tap(w, "prog-cmd-pg-figur-weg"); Assert.Contains("dazu 1 Regel", w.ProgramMessage(PK)); Assert.Null(S().ArtOf(art)); Tap(w, "prog-cmd-pg-figur-weg"); Assert.Contains("Spielfigur bleibt", w.ProgramMessage(PK)); Assert.Null(S().Problem());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Spielen: Pfeiltaste und Controller-Ersatz bewegen die Figur, P hält an, Meldungen setzen das Spiel nicht zurück, Band bis zum Ziel, Esc zurück zur Karte")]
    public async Task Pixel_spielen()
    {
        var (w, _, _) = Ui.Open(); var pad = 0; w.PgController = () => pad;
        try
        {
            var d = Open(w, PK); Tap(w, "prog-cmd-pg-spielen"); PixelSpielFlaeche F() => w.Find<PixelSpielFlaeche>("pg-spiel"); await Until(() => F().IsFocused);
            F().Anhalten(); // die eigene Uhr steht, der Test zählt die Schritte selbst
            int X() => F().Lauf.X; var x = X(); w.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null); Settle(); F().Schritte(20); Assert.True(X() > x); w.KeyRelease(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null); F().Schritte(30); x = X(); pad = 1; F().Schritte(10); Assert.True(X() < x); pad = 0;
            var f = F(); var t = f.Lauf.T; Assert.True(t >= 60); w.Show(PK); Settle(); Assert.Same(f, F()); Assert.Equal(t, F().Lauf.T); Assert.True(F().Angehalten); await Until(() => F().IsFocused); Taste(w, Key.P); Assert.False(F().Angehalten);
            var e = PixelBot.Suche(PixelBau.Daten(MainWindow.PgSpiel(d)), maxMs: 60_000); Assert.True(e.Geschafft); F().BandAb(e.Band); F().Anhalten(); F().Schritte(e.Band.Length + 10); Assert.Equal(1, F().Lauf.Modus);
            F().Focus(); Settle(); Taste(w, Key.Enter); Assert.Equal(0, F().Lauf.Modus); Taste(w, Key.Escape); Assert.Equal(1, w.PgS(d).Modus); Assert.NotNull(w.TryFind<PixelKarteFlaeche>("pg-karte"));
            // geändertes Spiel → neue Spielfläche
            w.PgSpielen(d); w.Show(PK); Settle(); var alt = F(); w.PgAendern(d, "Test", s => s.Spieler.Leben = 5); w.Show(PK); Settle(); Assert.NotSame(alt, F()); Assert.Equal(5, F().Lauf.Leben);
            Assert.Equal(0, PixelController.Aus(0, 9000, -11000)); Assert.Equal(2 | 4 | 16, PixelController.Aus(0x1000, 20000, 20000)); Assert.Equal(1 | 8 | 32, PixelController.Aus(0x2000 | 4 | 2, 0, 0)); // ein driftender Stick zählt nicht
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a „Ist es schaffbar?“: findet den Weg und spielt ihn vor; ohne Ziel sagt Trendo ehrlich, was das heißt; abbrechen geht")]
    public async Task Pixel_schaffbar()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PK); Tap(w, "prog-cmd-pg-pruefen"); await Fertig(w, 90_000); Assert.StartsWith("Das Spiel ist schaffbar", w.ProgramMessage(PK)); w.PgS(d).Modus = 4; w.Show(PK); Settle(); Tap(w, "pg-weg");
            var f = w.Find<PixelSpielFlaeche>("pg-spiel"); Assert.NotNull(f.Band); f.Anhalten(); f.Schritte(f.Band!.Length + 5); Assert.Equal(1, f.Lauf.Modus);
            w.PgAendern(d, "Ziel weg", s => s.Level[0].Objekte.Clear()); w.Show(PK); Settle(); Assert.Null(w.TryFind<Button>("pg-weg"));
            Tap(w, "prog-cmd-pg-pruefen"); Tap(w, "prog-cmd-pg-stop"); await Fertig(w, 90_000); Assert.True(w.ProgramMessage(PK) == "Prüfung abgebrochen." || w.ProgramMessage(PK).Contains("Das heißt nicht"), w.ProgramMessage(PK)); Tap(w, "prog-cmd-pg-stop"); Assert.Contains("keine Prüfung", w.ProgramMessage(PK));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Einlesen: PNG und Tiled kommen dazu statt zu ersetzen, Herkunft ist Pflicht, Kaputtes ändert nichts; während die KI bedient, geht es nicht")]
    public void Pixel_einlesen()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, PK); var s = MainWindow.PgSpiel(d); var vorher = d.Data.ToJsonString(); var ordner = Path.Combine(root, "quelle"); Directory.CreateDirectory(ordner); string Datei(string n, byte[] b) { var f = Path.Combine(ordner, n); File.WriteAllBytes(f, b); return f; }
            var png = Datei("held.png", Png(32, 16, (x, y) => x < 16 ? ((byte)200, (byte)30, (byte)30, (byte)255) : ((byte)30, (byte)200, (byte)30, (byte)255)));
            KiFeld.SetValue(w, 1); w.PgEinlesen(d, png); Assert.Null(w.PgS(d).Einlesen); KiFeld.SetValue(w, 0);
            w.PgEinlesen(d, png); w.Show(PK); Settle(); Assert.Equal(vorher, d.Data.ToJsonString()); Tap(w, "pg-ein-ja"); Assert.Contains("woher", w.ProgramMessage(PK)); Assert.Equal(vorher, d.Data.ToJsonString());
            w.Find<TextBox>("pg-ein-herkunft").Text = "selbst gezeichnet"; Settle(); KiFeld.SetValue(w, 1); w.PgEinlesenFertig(d); Assert.Equal(vorher, d.Data.ToJsonString()); KiFeld.SetValue(w, 0);
            Tap(w, "pg-ein-ja"); var n = MainWindow.PgSpiel(d); Assert.Equal(s.Bilder.Count + 1, n.Bilder.Count); Assert.Equal((2, 16, "selbst gezeichnet"), (n.Bilder[^1].Bilder.Count, n.Bilder[^1].W, n.Bilder[^1].Herkunft)); Assert.Equal(s.Bilder[0].Bilder[0][0], n.Bilder[0].Bilder[0][0]);
            var tmx = Datei("wiese.tmx", Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><map orientation=\"orthogonal\" width=\"20\" height=\"12\" tilewidth=\"16\" tileheight=\"16\"><tileset firstgid=\"1\" name=\"s\" tilewidth=\"16\" tileheight=\"16\" tilecount=\"2\" columns=\"2\"><image source=\"held.png\" width=\"32\" height=\"16\"/></tileset><layer name=\"Boden\" width=\"20\" height=\"12\"><data encoding=\"csv\">" + string.Join(",", Enumerable.Range(0, 240).Select(i => i >= 220 ? 1 : 0)) + "</data></layer></map>"));
            w.PgEinlesen(d, tmx); w.Show(PK); Settle(); w.Find<TextBox>("pg-ein-herkunft").Text = "selbst gezeichnet"; Settle(); Tap(w, "pg-ein-ja"); Assert.True(s.Level.Count + 1 == MainWindow.PgSpiel(d).Level.Count, w.ProgramMessage(PK)); Assert.Equal(1, w.PgS(d).Modus);
            var stand = d.Data.ToJsonString();
            foreach (var (name, b) in new[] { ("x.png", "kein bild"u8.ToArray()), ("x.tmx", "<map"u8.ToArray()), ("x.exe", new byte[10]) })
            {
                var f = Datei(name, b); var ex = Record.Exception(() => { w.PgEinlesen(d, f); if (w.PgS(d).Einlesen is { } e) { w.PgS(d).Einlesen = e with { Herkunft = "x" }; w.PgEinlesenFertig(d); } });
                Assert.True(ex is InvalidDataException or ArgumentException or InvalidOperationException, name + ": " + ex); Assert.Equal(stand, d.Data.ToJsonString()); w.PgS(d).Einlesen = null;
            }
        }
        finally { KiFeld.SetValue(w, 0); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Exporte: HTML, Godot-ZIP, Bilderbogen mit JSON")]
    public void Pixel_exporte()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, PK, "abenteuer"); var html = Exportiere(w, PK, "html"); Assert.Contains("<canvas", File.ReadAllText(html)); using (var z = ZipFile.OpenRead(Exportiere(w, PK, "godot"))) { Assert.NotNull(z.GetEntry("project.godot")); Assert.NotNull(z.GetEntry("LIZENZEN.txt")); }
            var bogen = Exportiere(w, PK, "bogen"); Assert.Equal(256, PngCodec.Decode(File.ReadAllBytes(bogen)).W); var j = JsonNode.Parse(File.ReadAllText(Path.ChangeExtension(bogen, ".json")))!; Assert.Equal(Path.GetFileName(bogen), (string?)j["meta"]!["image"]); Assert.Equal(MainWindow.PgSpiel(d).Bilder.Sum(b => b.Bilder.Count), j["frames"]!.AsArray().Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a KI: Regel erst als Vorschau, „Ja, behalten“ = ein Rückgängig-Schritt; KI sieht keine Bildpunkte und darf sonst nichts ändern; Claude kann nichts einlesen")]
    public async Task Pixel_ki()
    {
        var (w, _, root) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; w.InstalledModelsOverride = () => [new InstalledModel("ersatz", 1)];
        try
        {
            var d = Open(w, PK, "huepfen"); var s = MainWindow.PgSpiel(d); var fig = s.Arten.First(a => a.Verhalten == "steht").Name; var ki = new FixedKi(_ => Plan("regel.anlegen", new JsonObject { ["wenn"] = "beruehrt", ["figur"] = fig, ["dann"] = "punkte", ["folge_zahl"] = "50" }));
            w.KiBackendsOverride = () => [ki]; var vorher = d.Data.ToJsonString(); var hist = d.History.Count;
            Assert.Equal("vorschau", await Ask(w, PK, $"Füge eine Regel hinzu: Wenn der Spieler {fig} berührt, gibt es 50 Punkte")); Assert.Equal(vorher, d.Data.ToJsonString());
            Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message); Assert.Equal(hist + 1, d.History.Count); Assert.Equal(50, MainWindow.PgSpiel(d).Regeln[^1].Dann[0].N);
            Assert.NotEmpty(ki.Texte); Assert.DoesNotContain(ki.Texte, t => t.Contains(s.Bilder[0].Bilder[0][0])); Tap(w, "assist-undo"); Assert.Equal(vorher, w.ProgramActive(PK)!.Data.ToJsonString());
            var q = MainWindow.PgSpiel(d); q.Level[0].Objekte.Clear(); Assert.NotNull(MainWindow.PgKiCheck(d.Data, q.Json())); q = MainWindow.PgSpiel(d); q.Regeln.RemoveAt(0); Assert.NotNull(MainWindow.PgKiCheck(d.Data, q.Json()));
            var m = await PlatteE2E.Bridge(w, PK, Path.Combine(root, "claude-pg")); foreach (var k in new[] { "prog-cmd-pg-png", "prog-cmd-pg-tiled" }) { var r = await PlatteE2E.Klick(w, m, k, ja: true); Assert.True(r.Failed, k + ": " + r.Text); }
        }
        finally { PlatteE2E.End(); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Pixel-Spiele: „In Godot spielen“ schreibt das Projekt und startet das gefundene Godot; fehlendes Godot, Startfehler, KI und Kinderprofil mit klarer Antwort")]
    public void Godot_start()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Erweitert); w.Show(PK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-huepfen")); Settle(); var d = w.ProgramActive(PK)!; Menue(w, PK, "pg-godot"); Assert.Contains("nicht eingerichtet", w.ProgramMessage(PK));
            var starts = new List<string>(); w.LibGodotOverride = "godot-ersatz.exe"; w.LibStartOverride = (_, a) => { starts.Add(a[1]); return true; }; Menue(w, PK, "pg-godot"); var dir = Assert.Single(starts); foreach (var f in new[] { "project.godot", "spiel.gd" }) Assert.True(File.Exists(Path.Combine(dir, f)), f); Assert.Contains("eigenen Godot-Fenster", w.ProgramMessage(PK));
            KiFeld.SetValue(w, 1); w.PgGodot(d); KiFeld.SetValue(w, 0); Assert.Equal(2, starts.Count); /* T-0824k: Claude darf starten */ w.LibStartOverride = (_, _) => false; Menue(w, PK, "pg-godot"); Assert.Contains("nicht starten", w.ProgramMessage(PK));
        }
        finally { KiFeld.SetValue(w, 0); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824a Pixel-Spiele: Im Kinderprofil startet kein Godot, spielen im Studio geht")]
    public void Godot_kind()
    {
        using var t = TempDir.Create("trendo-ui-"); var root = t.Path; new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { LibGodotOverride = "godot-ersatz.exe", LibStartOverride = (_, _) => throw new InvalidOperationException("gestartet") };
        w.Show(); Settle();
        try { var d = w.ProgramNew(PK, "huepfen"); Assert.Equal(MainWindow.NurErwachseneEngine, Assert.Throws<InvalidOperationException>(() => w.PgGodot(d)).Message); w.PgSpielen(d); Assert.Equal(4, w.PgS(d).Modus); }
        finally { w.Close(); }
    }

    // ===================================================================== Echtlauf

    [AvaloniaFact(DisplayName = "T-0824a ECHT: lokale KI (Ollama) – nur mit TRENDO_T0824A_ECHT")]
    public async Task Real_local_ki()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0824A_ECHT") is not { Length: > 0 } ordner) { Assert.Skip("Echtlauf nur mit TRENDO_T0824A_ECHT=<Ordner> (braucht Ollama mit Modell)."); return; }
        Directory.CreateDirectory(ordner); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) => log.AppendLine(s);
        async Task Lauf(string key, string titel, ProgramDocument d, string prompt, Action pruefe)
        {
            L(""); L("## " + titel); var vorher = d.Data.ToJsonString(); var hist = d.History.Count; var sw = System.Diagnostics.Stopwatch.StartNew();
            var ph = await Ask(w, key, prompt, 900_000); L($"- Auftrag: {prompt}"); L($"- Phase nach {sw.Elapsed.TotalSeconds:F0} s: {ph} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`");
            Assert.Equal("vorschau", ph); Assert.Equal(vorher, d.Data.ToJsonString()); Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000);
            L($"- Nach „Ja, behalten“: {w.AssistLast!.Value.Phase} – {w.ProgramMessage(key)}"); Assert.True(w.AssistLast.Value.Phase == "fertig", w.AssistLast.Value.Message); Assert.Equal(hist + 1, d.History.Count); pruefe();
            Tap(w, "assist-undo"); var zurueck = vorher == w.ProgramActive(key)!.Data.ToJsonString(); L($"- Rückgängig: Dokument wie vorher = {zurueck}"); Assert.True(zurueck);
        }
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            L("# T-0824a ECHT: Spiele zum Bauen mit lokaler KI"); L($"Datum: {DateTimeOffset.Now:yyyy-MM-dd HH:mm zzz}"); L($"Ollama 127.0.0.1:11434 · Modell {w.KiModelChoice.Model}. Bedienung über die Oberfläche, Fenster headless. Claude nicht beteiligt.");
            var d = Open(w, PK, "huepfen"); var fig = MainWindow.PgSpiel(d).Arten.First(a => a.Verhalten == "steht").Name;
            await Lauf(PK, "Pixel-Spiele: regel.anlegen", d, $"Füge eine Regel hinzu: Wenn der Spieler „{fig}“ berührt, bekommt er 50 Punkte.", () => { var s = MainWindow.PgSpiel(d); var r = s.Regeln[^1]; L("- Ergebnis: " + s.RegelText(r)); Assert.Equal(("beruehrt", "punkte", 50), (r.Wenn, r.Dann[0].Was, r.Dann[0].N)); });
            var mo = Open(w, MK, "beispiel"); await Lauf(MK, "Mods für eigene Spiele: mod.wert", mo, "Gib der Spielfigur im gewählten Mod bitte 5 Leben.", () => { var m = MainWindow.MoWerk(mo).Mods[0]; var e = m.Eintraege.First(x => x.Ziel == "leben"); L($"- Ergebnis: {e.Name} im Mod „{m.Name}“ = {e.Inhalt["wert"]}"); Assert.Equal(5, e.Inhalt["wert"]!.GetValue<int>()); });
        }
        catch (Exception ex) { L("- FEHLER: " + ex.Message.ReplaceLineEndings(" ")); throw; }
        finally { File.WriteAllText(Path.Combine(ordner, "echtlauf-lokale-ki.md"), log.ToString()); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.Close(); }
    }
}
