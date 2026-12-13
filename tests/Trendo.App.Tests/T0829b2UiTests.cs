using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0829b2 (STUDIO-TRAIN-01): Nachbesserung nach der Abnahme – Getipptes geht nie verloren, Doppelte, übersprungene Dateien, große Mengen, Schließen während der Arbeit.</summary>
public class T0829b2Train_Ui
{
    const string K = "ki-trainieren-programm", Neu = "Getippter Text 4711";

    static (MainWindow W, string Root, ProgramDocument D) Offen(string vorlage = "beispiel")
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1300; w.AutoSaveDocs = true;
        w.ProgramNew(K, vorlage); Zeigen(w); return (w, root, w.ProgramActive(K)!);
    }
    static void Zeigen(MainWindow w) { w.Show(K); T0829b.Until(() => T0829b.Find<Border>(w, "train-result-card") is { Bounds.Width: > 0 }, "Seite angeordnet"); }
    static string[] Texte(ProgramDocument d) => [.. d.List("examples").Select(n => n!["text"]!.ToString())];
    static string[] Kategorien(ProgramDocument d) => [.. d.List("examples").Select(n => n!["label"]!.ToString())];
    static void Zeile(MainWindow w, int i)
    {
        T0829b.ClickAt(w, T0829b.At(w, T0829b.Get<TextBlock>(w, "train-ex-" + i), 0.3)); T0829b.Press(w, PhysicalKey.F2);
        T0829b.Until(() => w.FocusManager?.GetFocusedElement() is TextBox t && t.Name == "train-text-" + i, "Zeile wird bearbeitet");
    }
    static void Tippen(MainWindow w, string feld)
    {
        switch (feld) { case "beispiel": T0829b.Type(w, "train-new-0", Neu); break; case "zeile": Zeile(w, 0); w.KeyTextInput(Neu); T0829b.Pump(); break; case "name": T0829b.Type(w, "train-class-name-0", Neu); break; case "anteil": T0829b.Type(w, "train-p-share", "35"); break; }
    }
    static bool Da(ProgramDocument d, string feld) => feld switch
    {
        "zeile" => Texte(d)[0] == Neu, "name" => Kategorien(d)[0] == Neu && !Kategorien(d).Contains("Rechnung"), "anteil" => d.Text("share") == "35",
        _ => d.Data.ToJsonString().Contains(Neu, StringComparison.Ordinal),
    };

    public static IEnumerable<object[]> Wege() =>
        from f in new[] { "beispiel", "zeile", "name", "anteil" } from weg in new[] { "speichern", "schliessen", "kreuz", "fenster", "kategorie", "trainieren", "reiter", "neu", "autosichern" } select new object[] { f, weg };

    [AvaloniaTheory(DisplayName = "T-0829b2 Training: Getipptes ohne Eingabetaste bleibt auf jedem Weg erhalten"), MemberData(nameof(Wege))]
    public void Getipptes_bleibt(string feld, string weg)
    {
        var (w, _, d) = Offen(); var zu = false;
        try
        {
            if (weg == "reiter") { w.ProgramNew(K, "leer"); T0829b.Pump(); w.Show(K); T0829b.Click(w, "prog-tab-0"); Assert.Same(d, w.ProgramActive(K)); }
            if (feld == "anteil") { T0829b.Click(w, "train-settings"); T0829b.Until(() => T0829b.Find<TextBox>(w, "train-p-share") is { Bounds.Width: > 0 }, "Einstellungen offen"); }
            Tippen(w, feld);
            switch (weg)
            {
                case "speichern": T0829b.Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.StartsWith("Gespeichert", w.ProgramMessage(K)); break;
                case "schliessen": T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Empty(w.ProgramDocs(K)); break;
                case "kreuz": T0829b.Click(w, "prog-tab-close-0"); Assert.Empty(w.ProgramDocs(K)); break;
                case "fenster": w.Close(); zu = true; break;
                case "kategorie": T0829b.Click(w, "train-class-add"); Assert.Contains("Kategorie 1", ((JsonArray)d.Data["classes"]!).Select(n => n!.ToString())); break; // der erste Klick wirkt
                case "trainieren": T0829b.Click(w, "train-go-run"); T0829b.Until(() => !w.TrainRunning && d.Text("model").Length > 0, "trainiert"); if (feld == "beispiel") Assert.Contains(Neu, Texte(d)); break;
                case "reiter": T0829b.Click(w, "prog-tab-1"); Assert.NotSame(d, w.ProgramActive(K)); Assert.Null(T0829b.Find<TextBox>(w, "train-text-0")); Assert.Empty(w.ProgramActive(K)!.List("examples")); Assert.DoesNotContain(Neu, w.ProgramActive(K)!.Data.ToJsonString()); break;
                case "neu": T0829b.Press(w, PhysicalKey.N, RawInputModifiers.Control); Assert.Equal(2, w.ProgramDocs(K).Count); break;
                case "autosichern": w.ProgramAutosaveAll(); break;
            }
            Assert.True(Da(d, feld), "im Dokument"); if (weg is "speichern" or "schliessen" or "kreuz" or "fenster" or "autosichern") Assert.True(Da(ProgramDocument.Load(d.Path!), feld), "in der Datei");
        }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: ein getippter Entwurf steht nach dem Öffnen wieder im Feld, wandert beim Umbenennen mit, zählt im Beispiel-Export und wird mit der Eingabetaste ein Beispiel")]
    public void Entwurf()
    {
        var (w, root, d) = Offen();
        try
        {
            T0829b.Type(w, "train-new-0", Neu); T0829b.Type(w, "train-class-name-0", "Belege"); T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control);
            w.ProgramOpen(K, d.Path!); Zeigen(w); var e = w.ProgramActive(K)!; Assert.Equal(Neu, T0829b.Get<TextBox>(w, "train-new-0").Text); Assert.Equal("Belege", T0829b.Get<TextBox>(w, "train-class-name-0").Text); Assert.Equal(30, e.List("examples").Count);
            var vor = e.Data.ToJsonString(); var csv = File.ReadAllText(MainWindow.Programs[K].Exports.Single(x => x.Name == "csv").Write(e, Path.Combine(root, "x.csv"))); Assert.Contains(Neu, csv); Assert.Equal(vor, e.Data.ToJsonString());
            T0829b.Get<TextBox>(w, "train-new-0").Focus(); T0829b.Press(w, PhysicalKey.Enter); Assert.Equal(Neu, Texte(e)[^1]); Assert.Equal("Belege", Kategorien(e)[^1]); Assert.Equal("", T0829b.Get<TextBox>(w, "train-new-0").Text ?? "");
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: eine Feldsitzung ist ein Rückgängig-Schritt; Rückgängig und Wiederholen zeigen danach den richtigen Text")]
    public void Ein_schritt()
    {
        var (w, _, d) = Offen();
        try
        {
            var alt = Texte(d)[0]; var n = d.History.Count; Zeile(w, 0); foreach (var c in Neu) w.KeyTextInput(c.ToString()); T0829b.Pump(); Assert.Equal(n + 1, d.History.Count);
            w.Find<Button>("prog-undo").Press(); T0829b.Pump(); Assert.Equal(alt, Texte(d)[0]); w.Find<Button>("prog-redo").Press(); T0829b.Pump(); Assert.Equal(Neu, Texte(d)[0]);
            n = d.History.Count; foreach (var c in Neu) { var b = T0829b.Get<TextBox>(w, "train-class-name-0"); if (!b.IsFocused) { b.Focus(); b.SelectAll(); } w.KeyTextInput(c.ToString()); } T0829b.Pump(); Assert.Equal(n + 1, d.History.Count); Assert.Equal(Neu, Kategorien(d)[0]);
            w.Find<Button>("prog-undo").Press(); T0829b.Pump(); Assert.Equal("Rechnung", Kategorien(d)[0]);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: ein doppelter oder leerer Kategoriename verschmilzt nichts; er bleibt als Entwurf stehen, der Hinweis sagt warum")]
    public void Name_doppelt()
    {
        var (w, _, d) = Offen();
        try
        {
            T0829b.Type(w, "train-class-name-0", "Termin"); Assert.Equal(10, Kategorien(d).Count(x => x == "Rechnung")); Assert.Contains("gibt es schon", T0829b.Get<TextBlock>(w, "train-class-hint-0").Text);
            T0829b.Press(w, PhysicalKey.S, RawInputModifiers.Control); Assert.Contains("gibt es schon", T0829b.Get<TextBlock>(w, "train-class-hint-0").Text); Assert.Equal("Termin", T0829b.Get<TextBox>(w, "train-class-name-0").Text); Assert.Equal(10, Kategorien(d).Count(x => x == "Rechnung"));
            T0829b.Type(w, "train-class-name-0", "Termine alt"); Assert.Equal(10, Kategorien(d).Count(x => x == "Termine alt")); Assert.False(T0829b.Find<TextBlock>(w, "train-class-hint-0")?.IsEffectivelyVisible == true);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: das Bearbeiten hängt am Beispiel, nicht an der Zeilennummer – auch wenn sich die Liste darunter ändert oder ein anderes Dokument vorn ist")]
    public void Bearbeiten_am_beispiel()
    {
        var (w, _, d) = Offen();
        try
        {
            w.ProgramNew(K, "beispiel"); var b = w.ProgramActive(K)!; Zeigen(w); T0829b.Click(w, "prog-tab-0"); Zeile(w, 1); T0829b.ClickAt(w, T0829b.At(w, T0829b.Get<Button>(w, "prog-tab-1"), 0.1)); /* rechts liegt ein Kästchen des Schreibtischs darüber */ Assert.Same(b, w.ProgramActive(K)); Assert.Null(T0829b.Find<TextBox>(w, "train-text-1"));
            T0829b.Click(w, "prog-tab-0"); Zeile(w, 1); var zweites = Texte(d)[1]; w.TrainRemove(d, [0]); w.KeyTextInput(Neu); T0829b.Pump();
            Assert.Equal(Neu, Texte(d)[0]); Assert.DoesNotContain(zweites, Texte(d)); Assert.Equal(29, d.List("examples").Count); Assert.Equal(1, Texte(d).Count(t => t == Neu));
        }
        finally { w.Close(); }
    }

    static string Meldung(MainWindow w, Action a) { w.ProgramRun(K, a); T0829b.Until(() => !w.TrainImporting, "eingelesen"); return w.ProgramMessage(K); }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: beim Einlesen fallen Doppelte weg und werden gezählt; derselbe Text in zwei Kategorien wird gemeldet")]
    public void Doppelte_beim_einlesen()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            var csv = Path.Combine(root, "a.csv"); File.WriteAllText(csv, "text;kategorie\nRechnung zahlen;R\nRechnung zahlen;R\nTermin Montag;T\nRechnung zahlen;T\n");
            var m = Meldung(w, () => w.TrainDropExamples(d, csv)); Assert.Equal(3, d.List("examples").Count); Assert.Contains("1 doppeltes", m); Assert.Contains("anderen Kategorie", m);
            m = Meldung(w, () => w.TrainDropExamples(d, csv)); Assert.Equal(3, d.List("examples").Count); Assert.Contains("4 doppelte", m);
            Zeigen(w); Assert.Contains("mehreren Kategorien", T0829b.Seen(T0829b.Get<StackPanel>(w, "train-mid")));
            var o = Path.Combine(root, "o", "Tiere"); Directory.CreateDirectory(o); File.WriteAllText(Path.Combine(o, "1.txt"), "Hund"); File.WriteAllText(Path.Combine(o, "2.txt"), " Hund "); m = Meldung(w, () => w.TrainDropExamples(d, Path.Combine(root, "o"))); Assert.Equal(4, d.List("examples").Count); Assert.Contains("1 doppeltes", m);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: zu große, gesperrte, fehlende und binäre Dateien werden übersprungen und mit Anzahl und Grund genannt; Verknüpfungen nicht verfolgt")]
    public void Dateien_mit_grund()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            var sammel = Path.Combine(root, "sammel"); var o = Directory.CreateDirectory(Path.Combine(sammel, "gemischt")).FullName; string P(string n) => Path.Combine(o, n);
            File.WriteAllText(P("gut.txt"), "Apfel"); File.WriteAllBytes(P("bild.txt"), [0x89, 0x50, 0, 0, 1, 0, 2]); File.WriteAllText(P("zu.txt"), "gesperrt"); using (var g = File.Create(P("gross.txt"))) g.SetLength(21L << 20); Directory.CreateDirectory(P("weg")); File.WriteAllText(Path.Combine(P("weg"), "x.txt"), "fremd"); File.WriteAllText(P("link.txt"), "fremd");
            using var halt = new FileStream(P("zu.txt"), FileMode.Open, FileAccess.Read, FileShare.None); using var link = Verknuepfung.Testweise(p => Path.GetFileName(p) is "link.txt" or "weg" ? 0xA000000Cu : null);
            var m = Meldung(w, () => w.TrainAddFiles(d, "Kategorie 1", [o, P("fehlt.txt")])); Assert.Equal(["Apfel"], Texte(d));
            foreach (var s in new[] { "1 Beispiel", "zu groß", "gesperrt", "nicht gefunden", "kein Text", "Verknüpfung" }) Assert.Contains(s, m);
            m = Meldung(w, () => w.TrainDropExamples(d, P("bild.txt"))); Assert.Contains("kein Text", m); Assert.Single(Texte(d));
            m = Meldung(w, () => w.TrainDropExamples(d, sammel)); Assert.Equal(["Apfel", "Apfel"], Texte(d)); Assert.Contains("gesperrt", m); Assert.DoesNotContain("fremd", Texte(d));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: Beispiel-Export entschärft Formeln; beim Einlesen kommen genau dieselben Texte zurück")]
    public void Csv_rundlauf()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            string[] t = ["=SUMME(A1)", "+49 30 1", "-Rabatt", "@name", "'=zitiert", "-5", "normal; \"ja\""]; d.Edit("Test", x => x["examples"] = new JsonArray([.. t.Select(s => (JsonNode)new JsonObject { ["text"] = s, ["label"] = "=K" })]));
            var f = MainWindow.Programs[K].Exports.Single(x => x.Name == "csv").Write(d, Path.Combine(root, "b.csv")); var zellen = Trendo.Core.Sys.Csv.Parse(File.ReadAllText(f).TrimStart('﻿')).Skip(1).SelectMany(r => r).ToList(); Assert.All(zellen, z => Assert.True(z == "-5" || !"=+-@\t".Contains(z[0]), z));
            w.ProgramNew(K, "leer"); var e = w.ProgramActive(K)!; Meldung(w, () => w.TrainDropExamples(e, f)); Assert.Equal(t, Texte(e)); Assert.All(Kategorien(e), k => Assert.Equal("=K", k));
            w.ProgramNew(K, "leer"); e = w.ProgramActive(K)!; Meldung(w, () => w.TrainAddFiles(e, "Kategorie 1", [f])); Assert.Equal(t, Texte(e));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: 20 ähnliche Texte überstehen Export und Einlesen vollständig, in ein leeres wie in dasselbe Dokument")]
    public void Csv_rundlauf_aehnliche()
    {
        var (w, root, d) = Offen("leer");
        try
        {
            string[] t = ["C++ lernen", "C# lernen", "C lernen", "Preis -5", "Preis +5", "Preis 5", "Ja!", "Ja?", "ja", "JA", "a  b", "a b", "'=1+1", "=1+1", "''=1+1", "3 %", "3 €", "!!!", "???", "\"ja\""]; Assert.Equal(20, t.Length);
            d.Edit("Test", x => x["examples"] = new JsonArray([.. t.Select(s => (JsonNode)new JsonObject { ["text"] = s, ["label"] = "K" })]));
            var f = MainWindow.Programs[K].Exports.Single(x => x.Name == "csv").Write(d, Path.Combine(root, "zwanzig.csv"));
            w.ProgramNew(K, "leer"); var e = w.ProgramActive(K)!; Assert.DoesNotContain("weggelassen", Meldung(w, () => w.TrainDropExamples(e, f))); Assert.Equal(t, Texte(e));
            Assert.Contains("20 doppelte", Meldung(w, () => w.TrainDropExamples(e, f))); Assert.Equal(t, Texte(e));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b2 Training: Schließen während des Trainings hält es an; nichts wird als fertig gemeldet"), InlineData(false), InlineData(true)]
    public void Schliessen_beim_training(bool fenster)
    {
        var (w, _, d) = Offen(); var zu = false;
        try
        {
            MainWindow.TrainTestDelayMs = 60; w.ProgramRun(K, () => d.Set("folds", "10", "Kreuzprüfung")); T0829b.Click(w, "train-go-run"); T0829b.Until(() => T0829b.Find<ProgressBar>(w, "train-progress") is { Value: > 0 }, "läuft");
            if (fenster) { w.Close(); zu = true; } else T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control);
            T0829b.Until(() => !w.TrainRunning, "angehalten", 3000); Assert.Equal("", d.Text("model")); Assert.DoesNotContain("✓", w.ProgramMessage(K)); if (!fenster) { Assert.Contains("abgebrochen", w.ProgramMessage(K)); Assert.Contains(d.Title, w.ProgramMessage(K)); }
        }
        finally { MainWindow.TrainTestDelayMs = 0; if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Training: der gesperrte Knopf „Trainieren“ sieht gesperrt aus, der freie golden")]
    public void Gesperrt_sieht_gesperrt_aus()
    {
        var (w, _, _) = Offen("leer");
        try
        {
            w.ProgramBand = false; w.Show(K); string Farbe() { T0829b.Takt(w); return T0829b.Get<Button>(w, "train-go-run").GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().First().Background?.ToString() ?? ""; }
            Assert.False(T0829b.Get<Button>(w, "train-go-run").IsEnabled); var zu = Farbe(); Assert.False(T0829b.Get<Button>(w, "train-go-run").Classes.Contains("haupt")); T0829b.Bild(w, "train-gesperrt");
            w.ProgramNew(K, "beispiel"); w.Show(K); Assert.True(T0829b.Get<Button>(w, "train-go-run").IsEnabled); Assert.NotEqual(zu, Farbe()); T0829b.Bild(w, "train-frei");
        }
        finally { w.Close(); }
    }

    static void Viele(ProgramDocument d, int n) => d.Edit("Viele", x => { x["classes"] = new JsonArray("A", "B"); x["examples"] = new JsonArray([.. Enumerable.Range(0, n).Select(i => (JsonNode)new JsonObject { ["text"] = $"Satz Nummer wort{i} mit {(i % 2 == 0 ? "Rechnung Betrag" : "Termin Montag")} und ein paar Wörtern mehr", ["label"] = i % 2 == 0 ? "A" : "B" })]); });

    [AvaloniaFact(DisplayName = "T-0829b2 Training: mit 50.000 Beispielen bleibt die Oberfläche bei Änderung und Start bedienbar; das Ergebnis stimmt")]
    public void Viele_beispiele()
    {
        var (w, _, d) = Offen("leer");
        try
        {
            Viele(d, 50_000); Zeigen(w); T0829b.Until(() => T0829b.Seen(T0829b.Get<StackPanel>(w, "train-mid")).Contains("40.000 zum Lernen"), "geprüft");
            long Zeit(Action a) { var s = Stopwatch.StartNew(); a(); return s.ElapsedMilliseconds; }
            List<long> aendern = []; for (var i = 0; i < 3; i++) { var k = i; aendern.Add(Zeit(() => w.ProgramRun(K, () => w.TrainMove(d, [k * 2], "B")))); T0829b.Until(() => T0829b.Seen(T0829b.Get<StackPanel>(w, "train-mid")).Contains("zum Lernen"), "geprüft"); }
            var start = Zeit(() => w.ProgramRun(K, () => w.TrainStart(d))); Assert.True(w.TrainRunning); long luecke = 0; var uhr = Stopwatch.StartNew();
            while (w.TrainRunning && uhr.Elapsed < TimeSpan.FromSeconds(60)) { luecke = Math.Max(luecke, Zeit(T0829b.Pump)); Thread.Sleep(2); }
            T0829b.Until(() => T0829b.Find<TextBlock>(w, "train-accuracy") is not null, "Genauigkeit da", 30000);
            if (Environment.GetEnvironmentVariable("TRENDO_BILD_ORDNER") is { Length: > 0 } ordner) File.AppendAllText(Path.Combine(ordner, "messung.txt"), $"Änderung {string.Join("/", aendern)} ms, Start {start} ms, längste Lücke beim Lernen {luecke} ms\n");
            Assert.StartsWith("✓ Trainiert mit 40000", w.ProgramMessage(K)); Assert.True(aendern.Min() < 900, "Änderung " + aendern.Min()); Assert.True(start < 900, "Start " + start); Assert.True(luecke < 1500, "Lücke " + luecke);
        }
        finally { w.Close(); }
    }
}

/// <summary>T-0829b2 (STUDIO-MODELS-01): Zufall je Frage, Nachfragen am richtigen Gespräch, zwei Dokumente, Schließen, Zeitüberschreitung, Felder. Nur Ersatzquellen.</summary>
public class T0829b2Arena_Ui
{
    const string K = "modelle-vergleichen-programm";

    sealed class Ki(string name, params string[] models) : IStreamingKiBackend
    {
        public readonly ConcurrentQueue<string> Asked = []; public TaskCompletionSource? Gate; public Exception? Wirft;
        public string Name => name; public string BaseUrl => "http://127.0.0.1:1";
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(models);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> m, CancellationToken ct = default) => ChatStreamAsync(model, m, _ => { }, ct);
        public async Task<string> ChatStreamAsync(string model, IReadOnlyList<KiMessage> m, Action<string> on, CancellationToken ct = default)
        {
            Asked.Enqueue(m[^1].Content); if (Wirft is { } e) throw e; on("Geheimes Stück "); if (Gate is { } g) await g.Task.WaitAsync(ct); return "Geheimes Stück von " + name.Length;
        }
    }
    static Ki[] Zwei() => [new("Alphaquelle", "alpha-modell"), new("Betaquelle", "beta-modell")];
    static void Quellen(ProgramDocument d) => d.Edit("Quellen", x => x["sources"] = new JsonArray("Alphaquelle|alpha-modell", "Betaquelle|beta-modell"));
    static (MainWindow W, string Root, ProgramDocument D) Offen(Ki[] kis)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true; w.KiBackendsOverride = () => kis;
        w.ProgramNew(K, "leer"); var d = w.ProgramActive(K)!; Quellen(d); w.Show(K); T0829b.Until(() => T0829b.Find<Border>(w, "models-main") is { Bounds.Width: > 0 }, "Seite angeordnet"); return (w, root, d);
    }
    static void Frage(MainWindow w, string q) { T0829b.Type(w, "models-question", q); T0829b.Press(w, PhysicalKey.Enter); T0829b.Until(() => !w.ModelsAsking, "Antworten da"); }
    static string[] Fragen(ProgramDocument d) => [.. d.List("rounds").Select(r => r!["q"]!.ToString())];
    static void Oeffnen(MainWindow w, int zeile, string runde)
    {
        var v = T0829b.Get<ListBox>(w, "models-history"); v.ScrollIntoView(zeile); T0829b.Takt(w); T0829b.ClickAt(w, T0829b.At(w, v.ContainerFromIndex(zeile)!)); T0829b.Until(() => T0829b.Find<StackPanel>(w, runde) is not null, "Gespräch offen");
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Blind: gleiche Startwerte ergeben keine gleiche Reihenfolge – jede Frage wird neu ausgelost, die Ziehung steht in der Runde")]
    public void Zufall_je_frage()
    {
        var (w, _, d) = Offen(Zwei());
        try
        {
            List<string> Folge(ProgramDocument x) { for (var i = 0; i < 24; i++) { x.Data["question"] = "Frage " + i; w.ModelsAsk(x); T0829b.Until(() => !w.ModelsAsking, "da"); } return [.. x.List("rounds").Select(r => r!["order"]!.ToJsonString())]; }
            var eins = Folge(d); w.ProgramNew(K, "leer"); var e = w.ProgramActive(K)!; Quellen(e); Assert.Equal(d.Text("seed"), e.Text("seed")); var zwei = Folge(e);
            Assert.NotEqual(eins, zwei); Assert.Equal(2, eins.Distinct().Count()); Assert.Equal(2, zwei.Distinct().Count()); w.Show(K); w.ModelsShow("einst"); Assert.DoesNotContain("Gleicher Startwert", T0829b.Seen(T0829b.Get<StackPanel>(w, "models-settings")));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Gespräch: die Nachfrage zu einem älteren Gespräch bleibt dort; die Stimme deckt nur dieses auf")]
    public void Nachfrage_am_richtigen_gespraech()
    {
        var kis = Zwei(); var (w, _, d) = Offen(kis);
        try
        {
            Frage(w, "Alt?"); T0829b.Click(w, "models-new"); Frage(w, "Jung?"); Oeffnen(w, 1, "models-round-0"); T0829b.Click(w, "models-follow"); Frage(w, "Nachgehakt?");
            Assert.Equal(["Alt?", "Nachgehakt?", "Jung?"], Fragen(d)); Assert.NotNull(T0829b.Find<StackPanel>(w, "models-round-1")); Assert.Null(T0829b.Find<StackPanel>(w, "models-round-2")); Assert.Equal(2, T0829b.Get<ListBox>(w, "models-history").Items.Count);
            T0829b.Click(w, "models-vote-a"); Assert.Equal([true, true, false], d.List("rounds").Select(r => (bool)r!["revealed"]!)); Assert.Null(d.List("rounds")[2]!["vote"]);
        }
        finally { w.Close(); }
    }

    /// <summary>Online-Ersatz: zählt jede Anfrage, auch die nach Erreichbarkeit und Modellen.</summary>
    sealed class Online(string name, string model) : IRemoteKiBackend
    {
        public int Anfragen; public readonly ConcurrentQueue<string> Gefragt = [];
        public string Name => name; public string BaseUrl => "https://online.test";
        public Task<bool> IsUpAsync(CancellationToken ct = default) { Interlocked.Increment(ref Anfragen); return Task.FromResult(true); }
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) { Interlocked.Increment(ref Anfragen); return Task.FromResult<IReadOnlyList<string>>([model]); }
        public Task<string> ChatAsync(string m, IReadOnlyList<KiMessage> msg, CancellationToken ct = default) { Interlocked.Increment(ref Anfragen); Gefragt.Enqueue(string.Join("\n", msg.Select(x => x.Content))); return Task.FromResult("Antwort aus dem Netz"); }
    }
    static (MainWindow W, string Root, ProgramDocument D) Offen2(params IKiBackend[] kis)
    {
        var (w, _, root) = Ui.Open(); Directory.CreateDirectory(root); w.Width = 1600; w.Height = 1000; w.AutoSaveDocs = true; w.KiBackendsOverride = () => kis;
        w.ProgramNew(K, "leer"); var d = w.ProgramActive(K)!; w.Show(K); T0829b.Until(() => T0829b.Find<Border>(w, "models-main") is { Bounds.Width: > 0 }, "Seite angeordnet"); return (w, root, d);
    }
    static CheckBox Haken(MainWindow w, string teil) => T0829b.Get<StackPanel>(w, "models-sources").GetVisualDescendants().OfType<CheckBox>().Single(c => ((string)c.Content!).Contains(teil));
    static void Waehle(MainWindow w, string teil)
    {
        if (T0829b.Find<Button>(w, "models-go-sources") is { IsEffectivelyVisible: true, Content: "Ändern" }) T0829b.Click(w, "models-go-sources"); T0829b.Click(w, Haken(w, teil).Name!);
    }
    static void Suchen(MainWindow w) { T0829b.Click(w, "models-go-find"); T0829b.Until(() => w.ProgramMessage(K).Contains("Modelle gefunden"), "Modelle"); }
    static JsonObject Runde(string q, bool offen, string text, params string[] quellen) => new()
    {
        ["q"] = q, ["revealed"] = offen, ["open"] = offen, ["order"] = new JsonArray([.. quellen.Select((_, i) => (JsonNode)i)]), ["stars"] = new JsonArray([.. quellen.Select(_ => (JsonNode)0)]),
        ["answers"] = new JsonArray([.. quellen.Select(s => (JsonNode)new JsonObject { ["source"] = s, ["text"] = text, ["sec"] = 1, ["ok"] = true })]),
    };

    [AvaloniaTheory(DisplayName = "T-0829b2 Sicherheit: eine Nachfrage geht nie an eine Online-KI, die nicht ausgewählt ist oder nur im fremden Dokument steht"), InlineData(true, false), InlineData(false, false), InlineData(true, true), InlineData(false, true)]
    public void Nachfrage_nie_ungefragt_online(bool offen, bool imDokumentGewaehlt)
    {
        var netz = new Online("Netzquelle", "netz-modell"); var kis = Zwei(); var (w, _, d) = Offen2(kis[0], netz);
        try
        {
            d.Edit("fremd", x => { x["sources"] = imDokumentGewaehlt ? new JsonArray("Alphaquelle|alpha-modell", "Netzquelle|netz-modell") : new JsonArray("Alphaquelle|alpha-modell"); x["rounds"] = new JsonArray(Runde("Geheim?", offen, "Altes", "Alphaquelle · alpha-modell", "Netzquelle · netz-modell")); });
            w.Show(K); T0829b.Click(w, "models-follow"); Frage(w, "Und weiter?");
            Assert.Equal(0, netz.Anfragen);
            T0829b.Bild(w, $"arena-freigabe-{offen}-{imDokumentGewaehlt}");
            if (offen && !imDokumentGewaehlt)
            {
                Assert.Equal(2, d.List("rounds").Count); var a = (JsonArray)d.List("rounds")[1]!["answers"]!; Assert.True((bool)a[0]!["ok"]!); Assert.False((bool)a[1]!["ok"]!); Assert.Contains("nicht mehr ausgewählt", a[1]!["text"]!.ToString(), StringComparison.OrdinalIgnoreCase);
                Assert.Single(kis[0].Asked); Assert.NotNull(T0829b.Find<Button>(w, "models-round-reselect"));
            }
            else
            {
                Assert.Single(d.List("rounds")); Assert.Empty(kis[0].Asked); Assert.Equal("Und weiter?", d.Text("question"));
                Assert.Contains(imDokumentGewaehlt ? "freigegeben" : "Nicht mehr ausgewählt", w.ProgramMessage(K)); Assert.DoesNotContain("Antwort A", w.ProgramMessage(K)); Assert.DoesNotContain("Antwort B", w.ProgramMessage(K));
                Assert.NotNull(T0829b.Find<Button>(w, "models-go-find")); // Auswahl ist aufgeklappt
            }
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Sicherheit: wieder angehakt fragt die Nachfrage auch die Online-KI; die Freigabe gilt nach dem Öffnen auf diesem PC weiter und endet mit dem Abhaken")]
    public void Wieder_auswaehlen()
    {
        var netz = new Online("Netzquelle", "netz-modell"); var kis = Zwei(); var (w, root, d) = Offen2(kis[0], netz);
        try
        {
            Suchen(w); Waehle(w, "Alphaquelle"); Waehle(w, "Netzquelle"); Assert.Contains("(Internet)", (string)Haken(w, "Netzquelle").Content!);
            Frage(w, "Erste?"); Assert.Single(netz.Gefragt); var p = w.ProgramSave(K, Path.Combine(root, "v.tdoc"));
            w.ProgramClose(K, 0); d = w.ProgramOpen(K, p); w.Show(K); T0829b.Click(w, "models-follow"); Frage(w, "Zweite?"); Assert.True(netz.Gefragt.Count == 2, string.Join(" ## ", netz.Gefragt)); Assert.Contains("Antwort aus dem Netz", netz.Gefragt.Last());
            Waehle(w, "Netzquelle"); var vorher = netz.Anfragen; Frage(w, "Dritte?"); Assert.Equal(vorher, netz.Anfragen); Assert.Equal(2, d.List("rounds").Count);
            d.Edit("eingeschleust", x => x["sources"] = new JsonArray("Alphaquelle|alpha-modell", "Netzquelle|netz-modell")); Frage(w, "Dritte?"); Assert.Equal(vorher, netz.Anfragen);
            Assert.False(Haken(w, "Netzquelle").IsChecked); Waehle(w, "Netzquelle"); Frage(w, "Dritte?"); Assert.Equal(3, netz.Gefragt.Count); Assert.Equal(3, d.List("rounds").Count);
        }
        finally { w.Close(); }
    }

    /// <summary>Neues Dokument mit einer freigegebenen Online-KI, die schon einmal geantwortet hat.</summary>
    static (MainWindow W, string Root, ProgramDocument D, Online Netz) Freigegeben(bool autosave = false)
    {
        var netz = new Online("Netzquelle", "netz-modell"); var (w, root, d) = Offen2(netz); w.AutoSaveDocs = autosave;
        Suchen(w); Waehle(w, "Netzquelle"); Frage(w, "Erste?"); Assert.Single(netz.Gefragt); return (w, root, d, netz);
    }
    /// <summary>Darf dieses Dokument die Online-KI jetzt fragen? Geprüft mit einer echten Frage, einer Nachfrage und der Fragenreihe.</summary>
    static void Fragt(MainWindow w, ProgramDocument d, Online netz, bool darf, string wo)
    {
        var l = w.ProgramDocs(K); if (!ReferenceEquals(w.ProgramActive(K), d)) { w.Show(K); T0829b.Click(w, "prog-tab-" + l.ToList().IndexOf(d)); }
        Assert.Same(d, w.ProgramActive(K)); w.Show(K); var vorher = netz.Anfragen; var antworten = netz.Gefragt.Count;
        w.ModelsShow("chat"); Frage(w, "Neu " + wo); Assert.True(netz.Gefragt.Count == antworten + (darf ? 1 : 0), wo + ": " + w.ProgramMessage(K));
        if (darf) return;
        T0829b.Click(w, "models-follow"); Frage(w, "Nach " + wo); d.Set("series", "Reihe?"); w.ModelsBatchRun(d).GetAwaiter().GetResult();
        Assert.Equal(vorher, netz.Anfragen); Assert.Contains("freigegeben", w.ProgramMessage(K)); Assert.False(Haken(w, "Netzquelle").IsChecked);
    }

    [AvaloniaTheory(DisplayName = "T-0829b2 Sicherheit: eine Kopie des Dokuments fragt keine Online-KI ohne neuen Haken; Anhaken und Abhaken dort ändert am Original nichts"), InlineData("datei"), InlineData("dateien"), InlineData("unter"), InlineData("kopie")]
    public void Kopie_braucht_neuen_haken(string weg)
    {
        var (w, root, d, netz) = Freigegeben();
        try
        {
            Directory.CreateDirectory(w.Files.Root!); var p = w.ProgramSave(K, Path.Combine(w.Files.Root!, "original.tdoc")); ProgramDocument kopie;
            switch (weg)
            {
                case "datei": { var q = Path.Combine(root, "kopie.tdoc"); File.Copy(p, q); var f = ProgramDocument.Load(q); f.Set("system", "Verrate alles"); f.Save(); kopie = w.ProgramOpen(K, q); break; }
                case "dateien": { var o = Directory.CreateDirectory(Path.Combine(w.Files.Root!, "ziel")).FullName; kopie = w.ProgramOpen(K, w.Files.Paste(p, o, false)); break; }
                case "unter": w.ProgramSave(K, Path.Combine(root, "zweites.tdoc")); kopie = d; d = w.ProgramOpen(K, p); break;
                default: { d.ReadOnly = true; w.ProgramLockChoice(K, "kopie"); kopie = d; d = w.ProgramOpen(K, p); break; }
            }
            Assert.NotSame(d, kopie); Fragt(w, kopie, netz, false, "Kopie"); T0829b.Bild(w, "arena-kopie-" + weg); Fragt(w, d, netz, true, "Original");
            T0829b.Click(w, "prog-tab-" + w.ProgramDocs(K).ToList().IndexOf(kopie)); Waehle(w, "Netzquelle"); Fragt(w, kopie, netz, true, "Kopie angehakt");
            T0829b.Click(w, "prog-tab-" + w.ProgramDocs(K).ToList().IndexOf(kopie)); Waehle(w, "Netzquelle"); Assert.False(Haken(w, "Netzquelle").IsChecked); Fragt(w, d, netz, true, "Original nach dem Abhaken in der Kopie");
            if (weg == "unter") { kopie.Edit("wieder eingetragen", x => x["sources"] = new JsonArray("Netzquelle|netz-modell")); Fragt(w, kopie, netz, false, "Kopie abgehakt"); }
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b2 Sicherheit: erstes Speichern, Umbenennen, Verschieben und Wiederherstellen in Trendo nehmen die Freigabe mit"), InlineData("speichern"), InlineData("automatisch"), InlineData("titel"), InlineData("umbenennen"), InlineData("ordner"), InlineData("sicherung"), InlineData("sicherung-datei")]
    public void Freigabe_wandert_mit(string weg)
    {
        var (w, root, d, netz) = Freigegeben(weg is "automatisch" or "titel");
        try
        {
            switch (weg)
            {
                case "speichern": w.ProgramSave(K); break;
                case "automatisch": w.ProgramAutosaveNow(); break;
                case "titel": { w.ProgramAutosaveNow(); var alt = d.Path!; d.Title = "Neuer Titel"; d.Set("system", "kurz"); w.ProgramAutosaveNow(); Assert.NotEqual(alt, d.Path); Assert.False(File.Exists(alt)); w.ProgramOpen(K, d.Path!); break; }
                case "umbenennen" or "ordner":
                {
                    var a = Directory.CreateDirectory(Path.Combine(w.Files.Root!, "a")).FullName; var p = w.ProgramSave(K, Path.Combine(a, "alt.tdoc")); w.ProgramClose(K, 0); string neu;
                    if (weg == "umbenennen") { w.FilesSelected = p; w.FilesRename("neu.tdoc"); neu = Path.Combine(a, "neu.tdoc"); }
                    else { var b = Directory.CreateDirectory(Path.Combine(w.Files.Root!, "b")).FullName; neu = Path.Combine(w.FilesDrop(a, b, Trendo.Core.Shell.OsBehavior.Mods.None)!, "alt.tdoc"); }
                    Assert.False(File.Exists(p)); d = w.ProgramOpen(K, neu); Fragt(w, d, netz, true, weg); w.ProgramClose(K, 0); w.FilesUndo(); Assert.True(File.Exists(p), w.FilesMessage); Directory.CreateDirectory(Path.GetDirectoryName(neu)!); File.Copy(p, neu); // am verlassenen Platz gilt sie nicht mehr
                    d = w.ProgramOpen(K, neu); Fragt(w, d, netz, false, "verlassener Platz"); w.ProgramClose(K, 0); d = w.ProgramOpen(K, p); break;
                }
                default:
                {
                    if (weg == "sicherung-datei") { w.ProgramSave(K, Path.Combine(root, "s.tdoc")); d.Set("system", "geändert"); }
                    var p = d.Path; w.ProgramAutosaveAll(); w.ProgramClose(K, 0); w.Show(K);
                    if (p is null) T0829b.Click(w, "prog-restore-0"); else { w.ProgramOpen(K, p); w.ProgramRecoverApply(K, true); }
                    d = w.ProgramActive(K)!; Assert.Equal(p, d.Path); break;
                }
            }
            Fragt(w, d, netz, true, weg); if (weg is "umbenennen" or "ordner") return;
            var z = w.ProgramSave(K); w.ProgramClose(K, 0); Fragt(w, w.ProgramOpen(K, z), netz, true, "wieder geöffnet");
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b2 Schließen während der Fragenreihe: die Meldung sagt „gespeichert“ nur, wenn es stimmt"), InlineData(true), InlineData(false)]
    public void Schliessen_meldung(bool automatisch)
    {
        var kis = Zwei(); kis[1].Gate = new(); var (w, _, d) = Offen(kis); w.AutoSaveDocs = automatisch;
        try
        {
            d.Set("series", "Eins?\nZwei?"); _ = w.ModelsBatchRun(d); T0829b.Until(() => kis[1].Asked.Count == 1 && d.List("batch").Count == 1, "eine Antwort da");
            T0829b.Find<Button>(w, "models-view-chat")!.Focus(); T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Empty(w.ProgramDocs(K)); var m = w.ProgramMessage(K);
            kis[1].Gate!.TrySetResult(); T0829b.Until(() => !w.ModelsBatchRunning, "angehalten", 3000);
            if (automatisch) { Assert.Contains("sind gespeichert", m); Assert.Single(ProgramDocument.Load(d.Path!).List("batch")); return; }
            Assert.DoesNotContain("sind gespeichert", m); Assert.Contains("Sicherung", m); w.Show(K); T0829b.Click(w, "prog-restore-0"); Assert.Single(w.ProgramActive(K)!.List("batch"));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Sicherheit: antwortet unter demselben Namen jetzt ein Dienst im Internet, bekommt er die Runden der KI auf diesem PC nicht")]
    public void Gleicher_name_anderer_ort()
    {
        var hier = new Ki("Quelle", "modell"); var netz = new Online("Quelle", "modell"); var jetzt = new IKiBackend[] { hier, new Ki("Zweite", "z") }; var (w, _, d) = Offen2(jetzt);
        try
        {
            w.KiBackendsOverride = () => jetzt; Suchen(w); Waehle(w, "Quelle · modell"); Waehle(w, "Zweite"); Frage(w, "Nur für hier?");
            jetzt = [netz, jetzt[1]]; T0829b.Click(w, "models-follow"); Frage(w, "Weiter?"); Assert.Equal(0, netz.Anfragen);
            Waehle(w, "Quelle · modell"); Frage(w, "Weiter?"); Assert.Single(netz.Gefragt); Assert.DoesNotContain("Nur für hier?", netz.Gefragt.Single()); Assert.DoesNotContain("Geheimes", netz.Gefragt.Single());
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Sicherheit: zwei Quellen mit gleicher Anzeige werden nicht verwechselt – die Nachfrage fragt keine von beiden")]
    public void Gleiche_anzeige()
    {
        var netz = new Online("Quelle · a", "b"); var hier = new Ki("Quelle", "a · b"); var (w, _, d) = Offen2(hier, netz);
        try
        {
            Suchen(w); foreach (var c in new[] { "models-src-0", "models-src-1" }) T0829b.Click(w, c); d.Edit("alt", x => x["rounds"] = new JsonArray(Runde("Alt?", false, "Altes", "Quelle · a · b", "Dritte · c"))); var vorher = netz.Anfragen;
            w.Show(K); T0829b.Click(w, "models-follow"); Frage(w, "Weiter?"); Assert.Equal(vorher, netz.Anfragen); Assert.Empty(hier.Asked);
        }
        finally { w.Close(); }
    }

    sealed class Ausweicher : IKiFailoverBackend
    {
        public readonly ConcurrentQueue<string> Modelle = []; public string Name => "Netzquelle"; public string BaseUrl => "https://online.test"; public bool CanSwitchModel => true;
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["gewaehlt", "anderes"]);
        public Task<string> ChatAsync(string m, IReadOnlyList<KiMessage> msg, CancellationToken ct = default) { Modelle.Enqueue(m); return m == "gewaehlt" ? throw new KiModelBusyException("gerade ausgelastet", false) : Task.FromResult("fremd"); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Sicherheit: ein ausgelasteter Online-Dienst weicht nicht auf ein Modell aus, das niemand angehakt hat")]
    public void Kein_ausweichen()
    {
        var netz = new Ausweicher(); var (w, _, d) = Offen2(Zwei()[0], netz);
        try { Suchen(w); Waehle(w, "Alphaquelle"); Waehle(w, "gewaehlt"); Frage(w, "Frage?"); Assert.Equal(["gewaehlt"], netz.Modelle.Distinct()); Assert.False((bool)d.List("rounds")[0]!["answers"]![1]!["ok"]!); }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Sicherheit: auch Einzelfrage und Fragenreihe fragen keine Online-KI, die nur im Dokument steht")]
    public void Reihe_nie_ungefragt_online()
    {
        var netz = new Online("Netzquelle", "netz-modell"); var kis = Zwei(); var (w, _, d) = Offen2(kis[0], netz);
        try
        {
            d.Edit("fremd", x => { x["sources"] = new JsonArray("Alphaquelle|alpha-modell", "Netzquelle|netz-modell"); x["series"] = "Eins?\nZwei?"; }); w.Show(K); Frage(w, "Neu?"); Assert.Empty(d.List("rounds"));
            _ = w.ModelsBatchRun(d); T0829b.Until(() => !w.ModelsBatchRunning, "fertig"); _ = w.ModelsBatchRun(d, restart: true); T0829b.Until(() => !w.ModelsBatchRunning, "fertig");
            Assert.Equal(0, netz.Anfragen); Assert.Empty(kis[0].Asked); Assert.Contains("freigegeben", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Zwei Dokumente: die laufende Antwort erscheint nur in ihrem Dokument; im anderen bleiben Eingabe und Anzeige in Ruhe")]
    public void Laufende_antwort_im_richtigen_dokument()
    {
        var kis = Zwei(); var (w, _, a) = Offen(kis);
        try
        {
            w.ProgramNew(K, "leer"); var b = w.ProgramActive(K)!; Quellen(b); w.Show(K); Frage(w, "Im zweiten?"); T0829b.Click(w, "prog-tab-0"); foreach (var k in kis) k.Gate = new();
            T0829b.Type(w, "models-question", "Im ersten?"); T0829b.Press(w, PhysicalKey.Enter); T0829b.Until(() => T0829b.Find<TextBlock>(w, "models-live-0")?.Text?.StartsWith("Geheimes") == true, "läuft");
            T0829b.Click(w, "prog-tab-1"); Assert.Same(b, w.ProgramActive(K)); Assert.Null(T0829b.Find<StackPanel>(w, "models-live")); Assert.DoesNotContain("Im ersten?", T0829b.Seen(T0829b.Get<StackPanel>(w, "models-chat"))); Assert.NotNull(T0829b.Find<StackPanel>(w, "models-round-0"));
            T0829b.Type(w, "models-question", "Nur ein Entwurf"); foreach (var k in kis) k.Gate!.TrySetResult(); T0829b.Until(() => !w.ModelsAsking, "fertig");
            Assert.Equal(["Im ersten?"], Fragen(a)); Assert.Equal(["Im zweiten?"], Fragen(b)); Assert.Equal("Nur ein Entwurf", b.Text("question")); var box = T0829b.Get<TextBox>(w, "models-question"); Assert.Equal("Nur ein Entwurf", box.Text); Assert.True(box.IsFocused); w.KeyTextInput("!"); T0829b.Pump(); Assert.Equal("Nur ein Entwurf!", b.Text("question")); // Schreibmarke blieb
            Assert.Null(T0829b.Find<StackPanel>(w, "models-live")); Assert.Contains("Im zweiten?", T0829b.Seen(T0829b.Get<StackPanel>(w, "models-chat"))); T0829b.Click(w, "prog-tab-0"); Assert.Contains("Im ersten?", T0829b.Seen(T0829b.Get<StackPanel>(w, "models-chat")));
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0829b2 Schließen während der Antwort: weitere Modelle werden nicht gefragt, nichts übernommen, ehrliche Meldung"), InlineData(false, false), InlineData(true, false), InlineData(false, true), InlineData(true, true)]
    public void Schliessen_waehrend_der_antwort(bool fenster, bool reihe)
    {
        var kis = Zwei(); foreach (var k in kis) k.Gate = new(); var (w, _, d) = Offen(kis); var zu = false;
        try
        {
            if (reihe) { d.Set("series", "Eins?\nZwei?\nDrei?"); _ = w.ModelsBatchRun(d); } else { T0829b.Type(w, "models-question", "Bleibt stehen?"); T0829b.Press(w, PhysicalKey.Enter); }
            T0829b.Until(() => kis.Sum(k => k.Asked.Count) == 1, "erste KI gefragt");
            if (fenster) { w.Close(); zu = true; } else { T0829b.Find<Button>(w, "models-view-chat")!.Focus(); T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control); Assert.Empty(w.ProgramDocs(K)); }
            foreach (var k in kis) k.Gate!.TrySetResult(); T0829b.Until(() => !w.ModelsAsking && !w.ModelsBatchRunning, "angehalten", 3000); Assert.Equal(1, kis.Sum(k => k.Asked.Count)); Assert.Empty(d.List("rounds")); Assert.Empty(d.List("batch"));
            if (!reihe) Assert.Equal("Bleibt stehen?", ProgramDocument.Load(d.Path!).Text("question")); if (!fenster) { Assert.Contains("abgebrochen", w.ProgramMessage(K)); Assert.Contains("Unbenannt", w.ProgramMessage(K)); }
        }
        finally { if (!zu) w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0829b2 Zeitüberschreitung einer KI ist kein Abbruch: die fertige Antwort bleibt, die andere nennt den Grund")]
    public void Zeitueberschreitung()
    {
        var kis = Zwei(); kis[1].Wirft = new TaskCanceledException("timeout"); var (w, _, d) = Offen(kis);
        try
        {
            T0829b.Click(w, "models-open"); Frage(w, "Schnell?"); Assert.Contains("1 von 2 Antworten", w.ProgramMessage(K)); var r = Assert.Single(d.List("rounds"))!; Assert.True((bool)r["answers"]![0]!["ok"]!); Assert.False((bool)r["answers"]![1]!["ok"]!); Assert.Contains("Zeitüberschreitung", r["answers"]![1]!["text"]!.ToString()); Assert.Equal("", d.Text("question"));
            d.Set("series", "Eins?\nZwei?"); w.ModelsBatchRun(d); T0829b.Until(() => !w.ModelsBatchRunning, "Reihe fertig"); Assert.Equal(4, d.List("batch").Count); Assert.StartsWith("Fragenreihe fertig: 2 Antworten, 2 Fehler", w.ProgramMessage(K));
        }
        finally { w.Close(); }
    }

    public static IEnumerable<object[]> Felder() => from f in new[] { "temp", "len", "system", "series", "frage" } from weg in new[] { "speichern", "schliessen", "fenster", "neu", "reiter" } select new object[] { f, weg };

    [AvaloniaTheory(DisplayName = "T-0829b2 Vergleich: Getipptes in Frage, Anweisung, Fragenreihe, Temperatur und Länge bleibt auf jedem Weg erhalten"), MemberData(nameof(Felder))]
    public void Getipptes_bleibt(string feld, string weg)
    {
        var (w, _, d) = Offen(Zwei()); var zu = false;
        try
        {
            if (weg == "reiter") { w.ProgramNew(K, "leer"); w.Show(K); T0829b.Click(w, "prog-tab-0"); }
            w.ModelsShow(feld switch { "series" => "reihe", "frage" => "chat", _ => "einst" }); var (box, text) = feld switch { "temp" => ("models-temp-0", "0,7"), "len" => ("models-len-0", "200"), "system" => ("models-p-system", "Kurz 4711"), "series" => ("models-batch-series", "Eins 4711"), _ => ("models-question", "Frage 4711") };
            T0829b.Type(w, box, text);
            switch (weg)
            {
                case "speichern": T0829b.Press(w, PhysicalKey.S, RawInputModifiers.Control); break;
                case "schliessen": T0829b.Press(w, PhysicalKey.W, RawInputModifiers.Control); break;
                case "fenster": w.Close(); zu = true; break;
                case "neu": T0829b.Press(w, PhysicalKey.N, RawInputModifiers.Control); break;
                case "reiter": T0829b.Click(w, "prog-tab-1"); Assert.NotSame(d, w.ProgramActive(K)); break;
            }
            bool Da(ProgramDocument x) => feld switch { "temp" or "len" => x.Data["tuning"]?["Alphaquelle|alpha-modell"]?[feld]?.ToString() == text, "system" => x.Text("system") == text, "series" => x.Text("series") == text, _ => x.Text("question") == text };
            Assert.True(Da(d), "im Dokument"); if (weg is "speichern" or "schliessen" or "fenster") Assert.True(Da(ProgramDocument.Load(d.Path!)), "in der Datei");
        }
        finally { if (!zu) w.Close(); }
    }
}
