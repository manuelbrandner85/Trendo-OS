using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0829dHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0829d: „Quiz erstellen“ als Editor mit Fragenleiste, Bühne und Einstellungen – echte Maus- und Tasteneingaben.</summary>
[Collection("Claude")]
public class T0829dQuiz_Ui
{
    const string Q = MainWindow.QuizKey;
    static ProgramDocument Beispiel(MainWindow w) { w.Show(Q); var d = w.ProgramNew(Q, "beispiel"); w.Show(Q); Settle(); return d; }
    static ProgramDocument Leer(MainWindow w) { w.Show(Q); var d = w.ProgramNew(Q, "leer"); w.Show(Q); Settle(); return d; }
    static void Einlesen(MainWindow w, ProgramDocument d, string text) { var f = Path.Combine(w.Core.DataRoot, "fragen-" + Guid.NewGuid().ToString("N") + ".txt"); File.WriteAllText(f, text); w.QuizImportFile(d, f); w.QuizChange(d, "Nicht mischen", q => q.FragenMischen = false); }
    static string Frage(ProgramDocument d, int i) => MainWindow.QuizOf(d).Fragen[i].Text;
    static string Datei(ProgramDocument d) => File.ReadAllText(d.Path!);
    /// <summary>Steht der Text wirklich in der Datei? Geöffnet wird sie als eigenes Dokument, nicht aus dem Speicher.</summary>
    static string AusDatei(string pfad, int i) => MainWindow.QuizOf(ProgramDocument.Load(pfad)).Fragen[i].Text;

    [AvaloniaFact(DisplayName = "T-0829d Quiz: Aufbau – Fragenleiste links, Bühne in der Mitte, Einstellungen rechts; Arbeitsfläche gemeldet, auch leer; genau ein goldener Knopf")]
    public void Aufbau()
    {
        var (w, root) = Fenster();
        try
        {
            Leer(w); Assert.NotNull(Wenn<Control>(w, "quiz-buehne")); Assert.NotNull(Wenn<Control>(w, "quiz-neu"));
            var d = Beispiel(w); var n = MainWindow.QuizOf(d).Fragen.Count;
            for (var i = 0; i < n; i++) Assert.NotNull(w.Find<Border>($"quiz-q-{i}"));
            double X(string name) => V<Control>(w, name).TranslatePoint(new Point(0, 0), w)!.Value.X;
            Assert.True(X("quiz-leiste") < X("quiz-buehne") && X("quiz-buehne") < X("quiz-q-0-typ"));
            Assert.Equal(1, w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Count(b => b.IsEffectivelyVisible && b.Bounds.Width > 0 && MainWindow.IsGold(b)));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: direkt in die Frage und in die Antwort tippen – Dokument und Miniatur laufen mit, eine Schreibsitzung ist ein Rückgängig-Schritt")]
    public void Tippen_auf_der_Buehne()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Beispiel(w); var alt = Frage(d, 0);
            Tippe(w, "quiz-q-0-text", "Wie heißt der längste Fluss?"); Assert.Equal("Wie heißt der längste Fluss?", Frage(d, 0));
            Assert.Contains(w.Find<Border>("quiz-q-0").GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "Wie heißt der längste Fluss?");
            Assert.True(V<TextBox>(w, "quiz-q-0-text").IsFocused);
            Tippe(w, "quiz-q-0-a-0", "Donau"); Assert.Equal("Donau", MainWindow.QuizOf(d).Fragen[0].Antworten[0].Text);
            Taste(w, Key.Z, RawInputModifiers.Control); Assert.NotEqual("Donau", MainWindow.QuizOf(d).Fragen[0].Antworten[0].Text); Assert.Equal("Wie heißt der längste Fluss?", Frage(d, 0));
            Taste(w, Key.Z, RawInputModifiers.Control); Assert.Equal(alt, Frage(d, 0)); Assert.Equal(alt, V<TextBox>(w, "quiz-q-0-text").Text);
            Taste(w, Key.Y, RawInputModifiers.Control); Assert.Equal("Wie heißt der längste Fluss?", Frage(d, 0));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829d Quiz: Text im offenen Feld geht nicht verloren")]
    [InlineData("strg+s"), InlineData("menue"), InlineData("auto"), InlineData("export"), InlineData("dokument"), InlineData("schliessen"), InlineData("fenster")]
    public void Text_bleibt(string weg)
    {
        var (w, root) = Fenster(); var zu = false;
        try
        {
            var d = Beispiel(w); if (weg != "menue") w.ProgramSave(Q); w.Show(Q); Settle();
            if (weg is "auto" or "schliessen" or "fenster") w.AutoSaveDocs = true;
            var pfad = d.Path; const string neu = "Was steht wirklich in der Datei?"; Tippe(w, "quiz-q-0-text", neu); Assert.True(V<TextBox>(w, "quiz-q-0-text").IsFocused);
            switch (weg)
            {
                case "strg+s": Taste(w, Key.S, RawInputModifiers.Control); break;
                case "menue": Menue(w, "prog-save"); pfad = d.Path; break;
                case "auto": Assert.True(w.ProgramAutosaveNow() > 0); break;
                case "export": Menue(w, "export", "quiz-text"); break;
                case "dokument": w.ProgramNew(Q, "leer"); w.Show(Q); Settle(); Assert.Equal(neu, Frage(d, 0)); Klick(w, "prog-tab-0"); Assert.Equal(neu, V<TextBox>(w, "quiz-q-0-text").Text); w.ProgramSave(Q); break;
                case "schliessen": Taste(w, Key.W, RawInputModifiers.Control); Assert.DoesNotContain(d, w.ProgramDocs(Q)); break;
                case "fenster": w.Close(); zu = true; Settle(); break;
            }
            if (weg == "export") { var f = BueroAusbau_Ui.Exported(w, Q); Assert.Contains(neu, File.ReadAllText(f)); return; }
            Assert.Equal(neu, AusDatei(pfad!, 0));
            if (weg is "strg+s" or "menue") Assert.False(d.Dirty);
        }
        finally { if (!zu) Zu(w, root); }
    }
    /// <summary>Eintrag der Menüleiste auslösen (dieselbe Aktion wie der Klick).</summary>
    static void Menue(MainWindow w, params string[] namen)
    {
        IEnumerable<MenuCmd> Flach(IEnumerable<MenuCmd> l) => l.SelectMany(c => c.Sub is { Count: > 0 } k ? Flach(k).Prepend(c) : [c]);
        var alle = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? m.SelectMany(t => Flach(t.Items)).ToList() : [];
        var ziel = alle.FirstOrDefault(c => c.Id == namen[^1]) ?? alle.FirstOrDefault(c => namen.Length > 1 && c.Id.Contains("text", StringComparison.Ordinal) && c.Id.Contains("export", StringComparison.Ordinal));
        Assert.True(ziel is not null, "nicht im Menü: " + string.Join(", ", alle.Select(c => c.Id))); ziel!.Run!(); Settle();
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: „nicht gespeichert“ erscheint beim ersten Zeichen, und der erste Klick nach dem Schreiben wirkt")]
    public void Erster_Klick_wirkt()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Beispiel(w); w.ProgramSave(Q); w.Show(Q); Settle(); var vorher = w.Find<TextBlock>("prog-dirty").Text; Assert.False(d.Dirty);
            Tippe(w, "quiz-q-0-text", "Neu"); Assert.True(d.Dirty); Assert.NotEqual(vorher, w.Find<TextBlock>("prog-dirty").Text);
            var k = MainWindow.QuizOf(d).Fragen[0].Antworten.FindIndex(a => !a.Richtig); RealClick(w, V<Control>(w, $"quiz-q-0-a-{k}-ok")); Settle(); // genau ein Klick
            Assert.True(MainWindow.QuizOf(d).Fragen[0].Antworten[k].Richtig); Assert.Equal("Neu", Frage(d, 0));
            Tippe(w, "quiz-q-0-a-0", "Elf"); RealClick(w, V<Control>(w, "quiz-q-1")); Settle(); Assert.Equal(1, MainWindow.QuizSel(d)); Assert.Equal("Elf", MainWindow.QuizOf(d).Fragen[0].Antworten[0].Text);
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: zwei offene Quiz – jedes Feld schreibt nur in sein eigenes Dokument")]
    public void Zwei_Dokumente()
    {
        var (w, root) = Fenster();
        try
        {
            var a = Beispiel(w); var b = Beispiel(w); var altA = Frage(a, 0); Assert.Same(b, w.ProgramActive(Q));
            var feldB = V<TextBox>(w, "quiz-q-0-text"); Tippe(w, "quiz-q-0-text", "Nur in B"); Assert.Equal(altA, Frage(a, 0));
            Klick(w, "prog-tab-0"); Assert.Same(a, w.ProgramActive(Q)); Assert.Equal(altA, V<TextBox>(w, "quiz-q-0-text").Text);
            Tippe(w, "quiz-q-0-text", "Nur in A"); Assert.Equal("Nur in B", Frage(b, 0)); Assert.Equal("Nur in A", Frage(a, 0));
            feldB.Text = "spät"; Settle(); Assert.Equal("Nur in A", Frage(a, 0)); // ein altes Feld trifft nie das andere Dokument
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: Fragen mit der Maus ziehen, mit Alt+Pfeil schieben, kopieren, mit Entf löschen – alles umkehrbar")]
    public void Leiste_sortieren()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Beispiel(w); string[] Folge() => [.. MainWindow.QuizOf(d).Fragen.Select(f => f.Id)]; var start = Folge();
            var von = V<Control>(w, "quiz-q-0"); var nach = V<Control>(w, "quiz-q-2"); var p = von.TranslatePoint(new Point(30, 12), w)!.Value; var z = nach.TranslatePoint(new Point(30, nach.Bounds.Height - 4), w)!.Value;
            w.MouseDown(p, MouseButton.Left); Settle(); for (var i = 1; i <= 8; i++) { w.MouseMove(p + (z - p) * (i / 8.0)); Settle(); }
            Assert.True(w.Find<Border>("quiz-zieh-linie").IsVisible); Bild(w, "quiz-ziehen"); w.MouseUp(z, MouseButton.Left); Settle();
            Assert.Equal([start[1], start[2], start[0], .. start[3..]], Folge()); Assert.Equal(2, MainWindow.QuizSel(d));
            Taste(w, Key.Z, RawInputModifiers.Control); Assert.Equal(start, Folge());
            Klick(w, "quiz-q-0"); V<Control>(w, "quiz-q-0").Focus(); Taste(w, Key.Down, RawInputModifiers.Alt); Assert.Equal([start[1], start[0], .. start[2..]], Folge()); Assert.True(V<Control>(w, "quiz-q-1").IsFocused);
            Taste(w, Key.Up, RawInputModifiers.Alt); Assert.Equal(start, Folge());
            Klick(w, "quiz-q-0-dup"); Assert.Equal(start.Length + 1, Folge().Length); Assert.Equal(Frage(d, 0), Frage(d, 1)); Assert.NotEqual(Folge()[0], Folge()[1]);
            V<Control>(w, $"quiz-q-{MainWindow.QuizSel(d)}").Focus(); Taste(w, Key.Delete); Assert.Equal(start, Folge());
            Klick(w, "quiz-q-1"); Taste(w, Key.PageDown); Assert.Equal(2, MainWindow.QuizSel(d));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: alle acht Fragearten einfügen – jede ist auf der Bühne bearbeitbar; Zeit und Punkte rechts")]
    public void Alle_Arten()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Leer(w);
            foreach (var (id, _, _) in QuizKit.Typen)
            {
                Klick(w, "quiz-neu"); var b = ((Control)((Flyout)w.Find<Button>("quiz-neu").Flyout!).Content!).GetVisualDescendants().OfType<Button>().First(x => x.Name == $"quiz-add-{id}-end"); b.Press(); Settle();
                var i = MainWindow.QuizSel(d); Assert.Equal(id, MainWindow.QuizOf(d).Fragen[i].Typ); Assert.True(V<TextBox>(w, $"quiz-q-{i}-text").IsFocused, id + ": Cursor steht nicht im Fragetext");
                Bild(w, "quiz-art-" + id);
            }
            Assert.Equal(QuizKit.Typen.Count(), MainWindow.QuizOf(d).Fragen.Count);
            var s = MainWindow.QuizOf(d).Fragen.FindIndex(f => f.Typ == "schieber"); Klick(w, $"quiz-q-{s}"); Tippe(w, $"quiz-q-{s}-s-bis", "200"); Tippe(w, $"quiz-q-{s}-s-ziel", "150"); var r = MainWindow.QuizOf(d).Fragen[s].Schieber!; Assert.Equal((200d, 150d), (r.Bis, r.Ziel));
            Tippe(w, $"quiz-q-{s}-pts", "3"); Assert.Equal(3, MainWindow.QuizOf(d).Fragen[s].Punkte); Tippe(w, $"quiz-q-{s}-pts", "viel"); Assert.Equal(3, MainWindow.QuizOf(d).Fragen[s].Punkte);
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: jede Antwort hat eine eigene Form UND Farbe; weiße Schrift darauf mindestens 4,5:1")]
    public void Form_und_Farbe()
    {
        var f = Enumerable.Range(0, 10).Select(QuizFormen.Zu).ToList();
        Assert.Equal(10, f.Select(x => x.Pfad).Distinct().Count()); Assert.Equal(10, f.Select(x => x.Name).Distinct().Count());
        Assert.All(f, x => Assert.True(Trendo.Core.Sys.A11y.Contrast("#FFFFFF", x.Farbe) >= 4.5, x.Name));
        Assert.Equal(4, f.Take(4).Select(x => x.Farbe).Distinct().Count());
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: Bild auf die Frage ziehen – verkleinert im Quiz, übersteht Speichern und Öffnen; kaputte, riesige und falsche Dateien werden mit Meldung abgelehnt")]
    public async Task Bilder()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Beispiel(w); var foto = Foto(root, "berg.png", 2400, 1500); BueroAusbau_Ui.Drop(w, "quiz-buehne", foto);
            await Bis(() => MainWindow.QuizOf(d).Fragen[0].Bild is not null, "Bild eingefügt"); Assert.NotNull(Wenn<Image>(w, "quiz-q-0-bild-ansicht")); Bild(w, "quiz-bild");
            var daten = MainWindow.QuizOf(d).BildDaten(MainWindow.QuizOf(d).Fragen[0].Bild)!; Assert.True(daten.Length <= QuizBild.MaxZeichen); Assert.DoesNotContain("berg.png", d.Data.ToJsonString());
            var pfad = w.ProgramSave(Q); Assert.Equal(daten, MainWindow.QuizOf(ProgramDocument.Load(pfad)).BildDaten(MainWindow.QuizOf(ProgramDocument.Load(pfad)).Fragen[0].Bild));

            var stand = d.Data.ToJsonString(); var kaputt = Path.Combine(root, "kaputt.png"); File.WriteAllBytes(kaputt, [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);
            await w.QuizBildSetzen(d, kaputt); Settle(); Assert.Contains("kein lesbares Bild", w.ProgramMessage(Q));
            // Kopf eines PNG mit 60 000 × 60 000 Punkten: muss am Kopf erkannt werden, bevor irgendetwas entpackt wird
            var bombe = Path.Combine(root, "riesig.png"); File.WriteAllBytes(bombe, PngKopf(60000, 60000)); var uhr = System.Diagnostics.Stopwatch.StartNew();
            await w.QuizBildSetzen(d, bombe); Settle(); Assert.True(uhr.ElapsedMilliseconds < 5000); Assert.NotEqual("", w.ProgramMessage(Q)); Assert.Equal(stand, d.Data.ToJsonString());
            await w.QuizBildSetzen(d, Path.Combine(root, "fehlt.png")); Settle(); Assert.Equal(stand, d.Data.ToJsonString());
            // beschädigtes Bild in einer alten Datei: Hinweis statt Absturz
            d.Edit("kaputt", x => { var b = x["quiz"]!["bilder"]!.AsObject(); var k = b.First().Key; b[k] = "data:image/jpeg;base64,AAAA"; }); w.Show(Q); Settle(); Assert.NotNull(Wenn<Control>(w, "quiz-q-0-bild-kaputt"));
            Klick(w, "quiz-q-0-bild-weg"); Assert.Null(MainWindow.QuizOf(d).Fragen[0].Bild); Assert.NotNull(Wenn<Button>(w, "quiz-q-0-bild"));
        }
        finally { Zu(w, root); }
    }
    static byte[] PngKopf(int b, int h)
    {
        static byte[] Be(uint v) => [(byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v];
        static uint Crc(byte[] d) { var c = 0xFFFFFFFFu; foreach (var x in d) { c ^= x; for (var i = 0; i < 8; i++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1; } return c ^ 0xFFFFFFFFu; }
        static byte[] Teil(string t, byte[] d) { byte[] k = [.. Encoding.ASCII.GetBytes(t), .. d]; return [.. Be((uint)d.Length), .. k, .. Be(Crc(k))]; }
        return [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, .. Teil("IHDR", [.. Be((uint)b), .. Be((uint)h), 8, 6, 0, 0, 0]), .. Teil("IDAT", [0x78, 0x9C, 3, 0, 0, 0, 0, 1]), .. Teil("IEND", [])];
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: sehr lange Wörter und 120 Fragen – die Seite bleibt bedienbar und nichts läuft aus der Fläche")]
    public void Lange_Texte()
    {
        var (w, root) = Fenster(breite: 1280, hoehe: 800);
        try
        {
            var d = Beispiel(w); var wurm = new string('W', 3000); V<TextBox>(w, "quiz-q-0-text").Text = wurm; V<TextBox>(w, "quiz-q-0-a-0").Text = new string('M', 900); w.Show(Q); Settle();
            var b = V<Control>(w, "quiz-buehne"); Assert.True(V<Control>(w, "quiz-q-0-a-0-flaeche").TranslatePoint(new Point(V<Control>(w, "quiz-q-0-a-0-flaeche").Bounds.Width, 0), b)!.Value.X <= b.Bounds.Width); Bild(w, "quiz-lange-woerter");
            w.QuizChange(d, "Viele", q => { for (var i = 0; i < 115; i++) q.Fragen.Add(new QuizFrage { Typ = "wahrfalsch", Text = "Aussage " + i, Antworten = QuizKit.WahrFalsch(true) }); });
            var uhr = System.Diagnostics.Stopwatch.StartNew(); w.Show(Q); Settle(); Assert.True(uhr.ElapsedMilliseconds < 6000, $"Aufbau mit 120 Fragen: {uhr.ElapsedMilliseconds} ms");
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: Einlesen endet bei 500 Fragen mit Hinweis; ein verändertes Quiz mit 600 Fragen, 80 Antworten und kaputtem Bild öffnet sich und sagt, was nicht passt")]
    public void Grenzen()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Leer(w); MainWindow.QuizOf(d).Fragen.Clear(); w.QuizChange(d, "leer", q => q.Fragen.Clear());
            Einlesen(w, d, string.Concat(Enumerable.Range(0, 520).Select(i => $"? Frage {i}\n+ ja\n- nein\n\n")));
            Assert.Equal(500, MainWindow.QuizOf(d).Fragen.Count); w.Show(Q); Settle(); Assert.Contains(w.GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("höchstens 500 Fragen") == true);
            w.QuizChange(d, "verändert", q =>
            {
                for (var i = 0; i < 100; i++) q.Fragen.Add(new QuizFrage { Typ = "auswahl", Text = "Mehr " + i, Antworten = [new() { Text = "a", Richtig = true }, new() { Text = "b" }] });
                for (var i = 2; i < 80; i++) q.Fragen[0].Antworten.Add(new() { Text = "Antwort " + i });
                q.Bilder = new() { ["b1"] = "data:image/png;base64,AAAAAAAAAAAAAAAAAAAAAAAAA" }; q.Fragen[0].Bild = "b1"; // Länge passt nicht zu Base64
            });
            d.Data["sel"] = 0; w.Show(Q); Settle();
            Assert.NotNull(Wenn<Control>(w, "quiz-q-0-text")); Assert.Contains("100", w.Find<TextBlock>("quiz-leiste-rest").Text);
            Assert.Contains(QuizKit.Pruefen(MainWindow.QuizOf(d)), b => b.Fehler && b.Text.StartsWith("Zu viele Antworten"));
            QuizPdf.Write(MainWindow.QuizOf(d), Path.Combine(root, "q.pdf"));
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: Spielen aus demselben Dokument – Reihenfolge, Schieberegler und Umfrage mit echten Klicks, Auswertung ohne Punkte für die Umfrage")]
    public void Spielen_neue_Arten()
    {
        var (w, root) = Fenster();
        try
        {
            var d = Leer(w); Einlesen(w, d, "R: Sortiere von klein nach groß\n- Maus\n- Hund\n- Elefant\n\nS: Wie viele Tage hat eine Woche?\n0 bis 10 = 7\n\nU: Welches Eis magst du?\n- Vanille\n- Schoko"); w.Show(Q); Settle();
            Assert.Equal(["reihenfolge", "schieber", "umfrage"], MainWindow.QuizOf(d).Fragen.Select(f => f.Typ));
            Taste(w, Key.F5); var ziel = new[] { "Maus", "Hund", "Elefant" };
            for (var s = 0; s < 6; s++) { var ist = Enumerable.Range(0, 3).Select(i => V<TextBlock>(w, $"quiz-play-eintrag-{i}").Text!).ToArray(); var f = Enumerable.Range(0, 2).FirstOrDefault(i => Array.IndexOf(ziel, ist[i]) > Array.IndexOf(ziel, ist[i + 1]), -1); if (f < 0) break; Klick(w, $"quiz-play-ab-{f}"); }
            Bild(w, "quiz-spiel-reihenfolge"); Klick(w, "quiz-play-check"); Assert.Equal("Richtig! +1 Punkt", V<TextBlock>(w, "quiz-play-feedback").Text); Klick(w, "quiz-play-next");
            V<Slider>(w, "quiz-play-regler").Value = 7; Settle(); Assert.Equal("7", V<TextBlock>(w, "quiz-play-wert").Text); Bild(w, "quiz-spiel-schieber"); Klick(w, "quiz-play-check"); Assert.Equal("Richtig! +1 Punkt", V<TextBlock>(w, "quiz-play-feedback").Text); Klick(w, "quiz-play-next");
            Klick(w, "quiz-play-opt-1"); Klick(w, "quiz-play-check"); Assert.StartsWith("Danke", V<TextBlock>(w, "quiz-play-feedback").Text); Klick(w, "quiz-play-next");
            Assert.Contains("100", V<TextBlock>(w, "quiz-play-pct").Text); Assert.Contains(V<Control>(w, "quiz-play-table").GetVisualDescendants().OfType<TextBlock>(), t => t.Text?.Contains("Schoko") == true); Bild(w, "quiz-auswertung");
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: zusammen spielen – Freigabe, Adresse nur 127.0.0.1, zwei Geräte über echtes HTTP, Auflösung, Bestenliste; Beenden schließt den Zugang")]
    public async Task Zusammen_spielen()
    {
        var (w, root) = Fenster(); using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        try
        {
            var d = Leer(w); Einlesen(w, d, "? Welche Farbe hat Gras?\n+ Grün\n- Blau\n\nU: Pause?\n- Ja\n- Nein"); w.Show(Q); Settle();
            w.FreigabeConfirm = _ => Task.FromResult(false); await w.QuizLiveStarten(d); Settle(); Assert.Null(w.QuizLiveJetzt);
            MainWindow.Wirkung? gefragt = null; w.FreigabeConfirm = x => { gefragt = x; return Task.FromResult(true); }; await w.QuizLiveStarten(d); Settle(); var s = w.QuizLiveJetzt!; Assert.NotNull(gefragt); Assert.True(IPAddress.IsLoopback(s.Adresse));
            Assert.Equal(s.Url, V<SelectableTextBlock>(w, "quiz-live-adresse").Text); Assert.False(V<Button>(w, "quiz-live-los").IsEnabled); Bild(w, "quiz-live-warten");
            async Task<JsonObject> Post(string p, JsonObject o) { var t = http.PostAsync(s.Url + p, new StringContent(o.ToJsonString(), Encoding.UTF8, "application/json")); await Bis(() => t.IsCompleted, "Antwort auf " + p); return JsonNode.Parse(await (await t).Content.ReadAsStringAsync())!.AsObject(); }
            string[] k = new string[2]; for (var i = 0; i < 2; i++) k[i] = (await Post("beitreten", new() { ["code"] = s.Spiel.Code, ["name"] = i == 0 ? "Erika" : "Jonas" }))["schluessel"]!.GetValue<string>();
            w.QuizLivePruefen(); Settle(); Assert.Contains("2 Personen", V<TextBlock>(w, "quiz-live-anzahl").Text); Klick(w, "quiz-live-los"); Assert.Contains("Gras", V<TextBlock>(w, "quiz-live-frage").Text); Bild(w, "quiz-live-frage");
            var gruen = s.Spiel.AntwortFolge.ToList().FindIndex(i => s.Spiel.Aktuell.Antworten[i].Richtig);
            for (var i = 0; i < 2; i++) await Post("antwort", new() { ["schluessel"] = k[i], ["frage"] = 0, ["wahl"] = new JsonArray(i == 0 ? gruen : 1 - gruen) });
            w.QuizLivePruefen(); Settle(); Assert.Contains("1", V<TextBlock>(w, "quiz-live-zahl-" + gruen).Text); Assert.Contains("✓", V<TextBlock>(w, "quiz-live-zahl-" + gruen).Text); Assert.Equal("Erika", s.Spiel.Bestenliste()[0].Name); Bild(w, "quiz-live-aufloesung");
            Klick(w, "quiz-live-weiter"); Klick(w, "quiz-live-aufloesen"); Klick(w, "quiz-live-weiter"); Assert.NotNull(Wenn<Control>(w, "quiz-live-liste")); Bild(w, "quiz-live-ende");
            var url = s.Url; Klick(w, "quiz-live-ende"); Assert.Null(w.QuizLiveJetzt); Assert.NotNull(Wenn<Control>(w, "quiz-buehne")); await Assert.ThrowsAnyAsync<HttpRequestException>(() => http.GetAsync(url));
            // Dokument schließen beendet das Spiel ebenso
            await w.QuizLiveStarten(d); Settle(); Assert.NotNull(w.QuizLiveJetzt); w.ProgramClose(Q, w.ProgramDocs(Q).IndexOf(d)); w.QuizLivePruefen(); Assert.Null(w.QuizLiveJetzt);
        }
        finally { Zu(w, root); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: im Kinderprofil öffnet „Zusammen spielen“ kein Netz, allein spielen geht")]
    public async Task Kinderprofil()
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { Child = true, Name = "Kind" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher()), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1400, Height = 900 };
        try
        {
            w.Show(); w.ProgramSetLevel(UserLevel.Erweitert); var d = Beispiel(w); var t = w.QuizLiveStarten(d); await Bis(() => t.IsCompleted, "Antwort der Freigabe"); Assert.Null(w.QuizLiveJetzt);
            w.Show(Q); Settle(); Taste(w, Key.F5); Assert.NotNull(Wenn<Control>(w, "quiz-play-check"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829d Quiz: In „Einfach“ stehen Art, Zeit und Punkte auf der Bühne; jedes Bedienelement hat einen Namen")]
    public void Einfach_und_Namen()
    {
        var (w, root) = Fenster(stufe: UserLevel.Einfach);
        try
        {
            Beispiel(w); Assert.NotNull(Wenn<Control>(w, "quiz-kurzleiste")); Assert.NotNull(Wenn<ComboBox>(w, "quiz-q-0-typ")); Bild(w, "quiz-einfach");
            w.ProgramSetLevel(UserLevel.Erweitert, Q); Settle(); Assert.Null(Wenn<Control>(w, "quiz-kurzleiste"));
            for (var i = 0; i < 5; i++) { Klick(w, $"quiz-q-{i}"); var ohne = OhneNamen(w.Find<Control>("prog-workspace")); Assert.True(ohne.Count == 0, string.Join(", ", ohne)); }
        }
        finally { Zu(w, root); }
    }

    [AvaloniaTheory(DisplayName = "T-0829d Quiz: Text auf Leiste, Bühne, Einstellungen und im Spiel hat mindestens 4,5:1")]
    [InlineData("trendo", "dunkel", 1600, 1000), InlineData("trendo", "hell", 1600, 1000), InlineData("windows", "dunkel", 1280, 800), InlineData("windows", "hell", 1280, 800), InlineData("mac", "hell", 1600, 1000), InlineData("linux", "dunkel", 1600, 1000)]
    public void Kontrast(string stil, string design, int b, int h)
    {
        var (w, root) = Fenster(stil, design, b, h);
        try
        {
            var schlecht = new List<string>(); void Pruefe(string was) { Bild(w, $"quiz-{stil}-{design}-{b}-{was}"); foreach (var n in new[] { "prog-workspace", "prog-properties" }) if (Wenn<Control>(w, n) is { } c) schlecht.AddRange(Kontraste(c).Select(x => was + ": " + x)); }
            Leer(w); Pruefe("leer"); var d = Beispiel(w); for (var i = 0; i < 5; i++) { Klick(w, $"quiz-q-{i}"); Pruefe("frage" + i); }
            w.QuizStartPlay(d); w.Show(Q); Settle(); Pruefe("spiel"); Assert.True(schlecht.Count == 0, string.Join("\n", schlecht.Distinct()));
        }
        finally { Zu(w, root, stil, design); }
    }
}
