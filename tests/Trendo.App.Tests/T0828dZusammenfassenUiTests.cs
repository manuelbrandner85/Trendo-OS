using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.App;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0828d: „Texte zusammenfassen“ (STUDIO-SUMMARY-01) über den echten Eingabeweg – Länge mit Rückgängig, Reihenfolge der Kernsätze, Stichwörter,
/// Statuszeile mit Wörtern und Lesezeit, Leerzustand, Export als Markdown und Text, Datei öffnen (auch falsches Format und leere Datei), Ablegen einer falschen Datei,
/// Live-Aktualisierung beim Tippen. Ersetzt ist nur die Dateiauswahl des Systems (<see cref="MainWindow.PickOverride"/> liefert echte Dateien).
/// Funktionskatalog: docs/spec/kataloge/STUDIO-SUMMARY-01_KATALOG.md (ZF-01 bis ZF-07).</summary>
public class T0828d_Zusammenfassen_Ui
{
    const string K = "zusammenfassen-programm";

    /// <summary>Dieselbe Meldung wie in der Vorlage „Beispiel: Zeitungsmeldung“ – neun Sätze.</summary>
    static readonly string[] Beispiel =
    [
        "Der Gemeinderat hat am Montag den neuen Radweg beschlossen.", "Er verbindet den Bahnhof mit dem Schulzentrum und ist vier Kilometer lang.",
        "Die Kosten liegen bei 1,2 Millionen Euro, das Land übernimmt die Hälfte.", "Bauen will die Gemeinde ab dem Frühjahr.",
        "Während der Bauzeit wird die Hauptstraße abschnittsweise gesperrt.", "Anwohner können ihre Fragen bei einer Bürgerversammlung im März stellen.",
        "Der Radweg soll vor allem Schülern einen sicheren Weg ermöglichen.", "Bisher fahren viele Kinder auf der stark befahrenen Hauptstraße.",
        "Die Fertigstellung ist für den Herbst geplant.",
    ];

    static string Tmp() { var d = Path.Combine(Path.GetTempPath(), "trendo-t0828d-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(d); return d; }

    static Trendo.Core.Programs.ProgramDocument Start(MainWindow w, string tpl)
    {
        w.Width = 1600; w.Height = 1200; w.Show(K); Settle();
        RealClick(w, w.Find<Button>("prog-tpl-" + tpl)); Settle();
        return w.ProgramActive(K)!;
    }

    static StackPanel Result(MainWindow w) { Settle(); return w.GetVisualDescendants().OfType<StackPanel>().First(s => s.Name == "sum-result"); }

    /// <summary>Kernsätze rechts, wie sie auf dem Bildschirm stehen (Aufzählungszeichen weggelassen).</summary>
    static List<string> Bullets(MainWindow w) =>
        Result(w).Children.OfType<Grid>().Select(g => g.Children.OfType<TextBlock>().Single(t => t.Text != "•").Text!).ToList();

    /// <summary>Stichwort-Chips unter den Kernsätzen.</summary>
    static List<string> Chips(MainWindow w) =>
        Result(w).Children.OfType<WrapPanel>().SelectMany(p => p.Children.OfType<Border>()).Select(b => ((TextBlock)b.Child!).Text!).ToList();

    static string Status(MainWindow w) { Settle(); return w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "prog-status-text").Text ?? ""; }

    static void Pick(MainWindow w, string file) => w.PickOverride = _ => Task.FromResult<string[]?>([file]);

    static string ExportVia(MainWindow w, string name)
    {
        BueroAusbau_Ui.Cmd(w, "prog-export-" + name);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        while (!w.ProgramMessage(K).Contains("Exportiert: ") && sw.ElapsedMilliseconds < 15000) { Thread.Sleep(20); Settle(); }
        return BueroAusbau_Ui.Exported(w, K);
    }

    /// <summary>Text eintippen wie auf der Tastatur und mit Fokuswechsel übernehmen.</summary>
    static void Type(MainWindow w, string text)
    {
        var box = w.Find<TextBox>("sum-text"); box.Focus(); box.Text = text;
        w.Find<TextBox>("sum-title").Focus(); Settle();
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Länge kurz/mittel/lang zeigt 3/5/8 Kernsätze; jede Umschaltung ist ein Rückgängig-Schritt")]
    public void Length_switch_with_undo()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Start(w, "beispiel");
            Assert.Equal(5, Bullets(w).Count);
            BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-lang"); Assert.Equal(8, Bullets(w).Count); Assert.Equal("lang", d.Text("length"));
            BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-kurz"); Assert.Equal(3, Bullets(w).Count);
            BueroAusbau_Ui.Cmd(w, "prog-undo"); Assert.Equal("lang", d.Text("length")); Assert.Equal(8, Bullets(w).Count);
            BueroAusbau_Ui.Cmd(w, "prog-undo"); Assert.Equal("mittel", d.Text("length")); Assert.Equal(5, Bullets(w).Count);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Kernsätze sind wörtliche Sätze des Textes in Originalreihenfolge; der erste Satz (Thema) ist dabei")]
    public void Sentences_keep_original_order()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Start(w, "beispiel"); BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-lang");
            var shown = Bullets(w);
            Assert.Equal(8, shown.Count);
            var idx = shown.Select(s => Array.IndexOf(Beispiel, s)).ToList();
            Assert.DoesNotContain(-1, idx); // nichts umformuliert oder erfunden
            Assert.Equal(idx.Order(), idx); // Reihenfolge des Originals
            Assert.Equal(Beispiel[0], shown[0]);
            Assert.Equal(8, idx.Distinct().Count()); // kein Satz doppelt
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Stichwörter nennen das häufigste Fachwort, keine Füllwörter, höchstens acht")]
    public void Keywords_without_stopwords()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Start(w, "leer");
            Type(w, "Die Imkerin prüft die Bienen im Frühling. Die Bienen sammeln Nektar und Pollen. Im Sommer schwärmen die Bienen manchmal. " +
                    "Die Imkerin fängt den Schwarm ein. Danach bekommen die Bienen eine neue Beute. Honig gibt es im Spätsommer.");
            var chips = Chips(w);
            Assert.InRange(chips.Count, 1, 8);
            Assert.Equal("bienen", chips[0]); // viermal im Text – das häufigste Wort steht vorn
            Assert.Contains("imkerin", chips);
            foreach (var stop in new[] { "die", "und", "den", "eine", "es", "im" }) Assert.DoesNotContain(stop, chips);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Statuszeile und Ergebnis zeigen Wortzahl und Lesezeit (200 Wörter je Minute, aufgerundet)")]
    public void Status_words_and_reading_time()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Start(w, "leer");
            // 90 Sätze mit je fünf gezählten Wörtern (ab drei Buchstaben) = 450 Wörter → 2,25 min → 3 min
            Type(w, string.Join(" ", Enumerable.Repeat("Katzen jagen viele Mäuse draußen.", 90)));
            Assert.Equal("450 Wörter · etwa 3 min Lesezeit · 5 Kernsätze", Status(w));
            Assert.Contains(Result(w).Children.OfType<TextBlock>(), t => t.Text == "450 Wörter · etwa 3 Minuten Lesezeit");
            Type(w, "Kurzer Satz hier.");
            Assert.StartsWith("3 Wörter · etwa 1 min Lesezeit · ", Status(w)); // nie 0 Minuten
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: leerer Text zeigt den Hinweis statt Kernsätzen; Tippen ersetzt ihn sofort, Rückgängig holt ihn zurück")]
    public void Empty_state_and_live_typing()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Start(w, "leer");
            Assert.Empty(Bullets(w));
            Assert.Contains(Result(w).Children.OfType<TextBlock>(), t => t.Text?.StartsWith("Noch kein Text") == true);
            Assert.StartsWith("0 Wörter", Status(w));
            // Live: schon während des Tippens (vor dem Übernehmen) stehen rechts die Kernsätze
            var box = w.Find<TextBox>("sum-text"); box.Focus();
            box.Text = "Morgen ist Markt. Der Markt beginnt um acht Uhr. Es gibt frisches Gemüse.";
            Assert.Equal(3, Result(w).Children.OfType<Grid>().Count());
            Assert.DoesNotContain(Result(w).Children.OfType<TextBlock>(), t => t.Text?.StartsWith("Noch kein Text") == true);
            w.Find<TextBox>("sum-title").Focus(); Settle();
            Assert.Equal("Morgen ist Markt. Der Markt beginnt um acht Uhr. Es gibt frisches Gemüse.", d.Text("text"));
            BueroAusbau_Ui.Cmd(w, "prog-undo");
            Assert.Equal("", d.Text("text"));
            Assert.Empty(Bullets(w));
            Assert.Contains(Result(w).Children.OfType<TextBlock>(), t => t.Text?.StartsWith("Noch kein Text") == true);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Export .md mit Überschrift (sonst „Zusammenfassung“), Kernsätzen, Stichwörtern und Wortzahl; .txt nur die Kernsätze")]
    public void Export_markdown_and_text()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            Start(w, "beispiel");
            var shown = Bullets(w);
            var md = File.ReadAllText(ExportVia(w, "md")).Replace("\r\n", "\n");
            Assert.StartsWith("# Neuer Radweg\n", md);
            Assert.Equal(shown, md.Split('\n').Where(l => l.StartsWith("- ")).Select(l => l[2..]).ToList());
            var chips = Chips(w);
            Assert.Contains("radweg", chips);
            Assert.Contains("**Stichwörter:** " + string.Join(", ", chips) + "\n", md); // dieselben Stichwörter wie auf dem Bildschirm
            Assert.Matches(new Regex(@"_Original: \d+ Wörter, etwa 1 Minuten Lesezeit\._"), md);
            var txt = File.ReadAllText(ExportVia(w, "txt")).Replace("\r\n", "\n");
            Assert.Equal(shown, txt.Split('\n').ToList()); // genau die Kernsätze, eine Zeile je Satz, sonst nichts
            // ohne Überschrift heißt die Datei „Zusammenfassung“
            var title = w.Find<TextBox>("sum-title"); title.Focus(); title.Text = ""; w.Find<TextBox>("sum-text").Focus(); Settle();
            Assert.Equal("", w.ProgramActive(K)!.Text("title"));
            Assert.StartsWith("# Zusammenfassung\n", File.ReadAllText(ExportVia(w, "md")).Replace("\r\n", "\n"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: Markdown-Datei öffnen ersetzt den Text in einem Rückgängig-Schritt, Überschrift bleibt; falsches Format und leere Datei werden gemeldet, Text bleibt")]
    public void Open_markdown_wrong_format_and_undo()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var dir = Tmp();
            var d = Start(w, "beispiel");
            var md = Path.Combine(dir, "Protokoll.md");
            File.WriteAllText(md, "# Protokoll\n\nDer Verein trifft sich am Freitag. Die Kasse ist ausgeglichen. Neue Mitglieder sind willkommen.");
            Pick(w, md); BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-open");
            Assert.Contains("Der Verein trifft sich am Freitag.", d.Text("text"));
            Assert.Equal("Neuer Radweg", d.Text("title")); // vorhandene Überschrift wird nicht überschrieben
            Assert.Matches(@"„Protokoll\.md“ eingelesen: \d+ Wörter → \d+ Kernsätze", w.ProgramMessage(K));
            Assert.Contains(Bullets(w), s => s.Contains("Kasse ist ausgeglichen"));
            Assert.Equal("# Protokoll\n\nDer Verein trifft sich am Freitag. Die Kasse ist ausgeglichen. Neue Mitglieder sind willkommen.", File.ReadAllText(md)); // Datei unverändert
            BueroAusbau_Ui.Cmd(w, "prog-undo");
            Assert.StartsWith("Der Gemeinderat hat am Montag", d.Text("text"));
            // falsches Format: verständliche Meldung, Text bleibt
            var rtf = Path.Combine(dir, "Brief.rtf"); File.WriteAllText(rtf, @"{\rtf1 Hallo}");
            Pick(w, rtf); BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-open");
            Assert.Contains(".rtf lässt sich hier nicht öffnen", w.ProgramMessage(K));
            Assert.StartsWith("Der Gemeinderat hat am Montag", d.Text("text"));
            // leere Textdatei: ehrlich gemeldet statt still leeren Text zu übernehmen
            var leer = Path.Combine(dir, "Leer.txt"); File.WriteAllText(leer, "  \n ");
            Pick(w, leer); BueroAusbau_Ui.Cmd(w, "prog-cmd-sum-open");
            Assert.Contains("enthält keinen Text", w.ProgramMessage(K));
            Assert.StartsWith("Der Gemeinderat hat am Montag", d.Text("text"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828d Zusammenfassen: eine Bilddatei auf das Textfeld ziehen wird abgelehnt (passende Formate genannt), der Text bleibt")]
    public void Drop_wrong_file_is_rejected()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var dir = Tmp();
            var d = Start(w, "beispiel");
            var png = Path.Combine(dir, "Foto.png"); File.WriteAllBytes(png, [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
            BueroAusbau_Ui.Drop(w, "sum-text", png); Settle();
            Assert.Contains("Das passt hier nicht", w.ProgramMessage(K));
            Assert.Contains("PDF", w.ProgramMessage(K));
            Assert.StartsWith("Der Gemeinderat hat am Montag", d.Text("text"));
            Assert.Equal(5, Bullets(w).Count);
        }
        finally { w.Close(); }
    }
}
