using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;
using Shape = Avalonia.Controls.Shapes.Path;

namespace Trendo.App;

/// <summary>T-0829b (STUDIO-TRAIN-01): „Eigene KI trainieren“ als Arbeitsfläche in drei Schritten – links die Kategorien mit ihren Beispielen, in der Mitte das Training
/// mit echtem Fortschritt, rechts Ausprobieren und die Güte auf zurückgehaltenen Beispielen. Gelernt wird mit dem vorhandenen <see cref="TextClassifier"/>.</summary>
public partial class MainWindow
{
    // ---------------- gemeinsame Bausteine der beiden KI-Programme ----------------

    static IBrush T29Warn => Brush.Parse(C("#F5A524", "#8A5200"));
    static IBrush T29Good => Brush.Parse(C("#4ADE80", "#166534"));
    static IBrush T29Bad => Brush.Parse(C("#F87171", "#B42318"));
    /// <summary>Betonter Text: Gold, im hellen Design dunkler (mindestens 4,5 : 1 auf Weiß).</summary>
    static IBrush T29Gold => Brush.Parse(C("#D4A93A", "#7A5A00"));
    /// <summary>Innere Karte auf einer Spalte.</summary>
    static IBrush T29Inner => Brush.Parse(C("#0DFFFFFF", "#F4F6FB"));
    /// <summary>Nebentext, ein Viertel näher am Haupttext: Muted allein bleibt auf den Karten von GNOME dunkel und Mac hell unter 4,5 : 1.</summary>
    static IBrush T29Muted => Muted is ISolidColorBrush { Color: var m } && Text is ISolidColorBrush { Color: var t }
        ? new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.FromRgb((byte)((m.R * 3 + t.R) / 4), (byte)((m.G * 3 + t.G) / 4), (byte)((m.B * 3 + t.B) / 4))) : Muted;
    static IBrush T29Status(string m) => m.StartsWith('✕') ? T29Bad : m.StartsWith('⚠') ? T29Warn : m.StartsWith('✓') ? T29Good : T29Muted;

    /// <summary>Ruhige Fläche einer Spalte.</summary>
    static Border T29Pane(Control child, string name) => new()
    {
        Name = name, Padding = new Thickness(Raster.A16, Raster.A12, Raster.A8, Raster.A12), CornerRadius = new CornerRadius(Raster.Ecke), Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1), Child = child,
    };

    static Button T29Btn(string name, string label, Action click, string? tip = null)
    {
        var b = new Button { Name = name, Content = label, FontSize = Schrift.Text, Height = Raster.Knopf, Padding = new Thickness(Raster.A12, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), VerticalContentAlignment = VerticalAlignment.Center };
        if (tip is not null) ToolTip.SetTip(b, tip);
        AutomationProperties.SetName(b, label);
        b.Click += (_, _) => click();
        return b;
    }

    static Button T29IconBtn(string name, string spoken, string geometry, Action click, double size = 12, double stroke = 1.6)
    {
        var b = new Button { Name = name, Width = Raster.KnopfKlein, Height = Raster.KnopfKlein, Padding = new Thickness(0), CornerRadius = new CornerRadius(Raster.EckeKlein), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            Content = new Shape { Data = Geometry.Parse(geometry), Stroke = T29Muted, StrokeThickness = stroke, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Width = size, Height = geometry == T29Dots ? stroke : size, Stretch = Stretch.Uniform } };
        ToolTip.SetTip(b, spoken); AutomationProperties.SetName(b, spoken);
        b.Click += (_, _) => click();
        return b;
    }
    const string T29Cross = "M1,1 L11,11 M11,1 L1,11", T29Dots = "M1,6 L1.01,6 M6,6 L6.01,6 M11,6 L11,6.01";

    static TextBlock T29Text(string? name, string text, IBrush? fg = null, double size = Schrift.Hilfe, bool bold = false) =>
        new() { Name = name, Text = text, Foreground = fg ?? T29Muted, FontSize = size, TextWrapping = TextWrapping.Wrap, FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };

    static Border T29Line() => new() { Height = 1, Background = Edge, Margin = new Thickness(0, Raster.A8) };
    static Button T29Wide(Button b, bool enabled = true) { b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.IsEnabled = enabled; return b; }

    /// <summary>Nach dem Neuzeichnen wieder in dasselbe Feld – gesucht wird nur in dieser Arbeitsfläche.</summary>
    static void T29Refocus(Control root, Func<string?> take) => root.AttachedToVisualTree += (_, _) => UiThread.Post(() =>
    {
        if (!root.IsAttachedToVisualTree() || take() is not { Length: > 0 } name) return;
        if (root.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == name) is not { } c) return;
        c.Focus(); c.BringIntoView(); if (c is TextBox t) t.SelectAll();
    });

    /// <summary>Listenauswahl als ruhige Fläche mit Rand statt goldener Füllung – so bleibt auch die zweite, blasse Zeile lesbar.</summary>
    ListBox T29List(ListBox lb)
    {
        foreach (var hover in new[] { "", ":pointerover", ":focus" })
        {
            var st = new Avalonia.Styling.Style(x => { var y = Avalonia.Styling.Selectors.Class(Avalonia.Styling.Selectors.OfType<ListBoxItem>(x), ":selected"); if (hover.Length > 0) y = Avalonia.Styling.Selectors.Class(y, hover); return Avalonia.Styling.Selectors.OfType<ContentPresenter>(Avalonia.Styling.Selectors.Template(y)); });
            st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.BackgroundProperty, T29Inner)); st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.BorderBrushProperty, PickedRim())); st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.ForegroundProperty, Text));
            lb.Styles.Add(st);
        }
        lb.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<ListBoxItem>(x)) { Setters = { new Avalonia.Styling.Setter(BorderThicknessProperty, new Thickness(1)), new Avalonia.Styling.Setter(CornerRadiusProperty, new CornerRadius(Raster.EckeKlein)) } });
        return lb;
    }

    /// <summary>Aufklappbereich in den Farben der Karte (statt des schwarzen Kopfs aus dem Grundthema).</summary>
    static Expander T29Expander(Expander x)
    {
        foreach (var k in new[] { "ExpanderHeaderBackground", "ExpanderHeaderBackgroundPointerOver", "ExpanderHeaderBackgroundPressed", "ExpanderContentBackground" }) x.Resources[k] = T29Inner;
        foreach (var k in new[] { "ExpanderHeaderBorderBrush", "ExpanderHeaderBorderBrushPointerOver", "ExpanderHeaderBorderBrushPressed", "ExpanderContentBorderBrush" }) x.Resources[k] = Edge;
        return x;
    }


    /// <summary>Vorhandenen Export eines Programms auslösen – derselbe Weg wie Datei ▸ Exportieren.</summary>
    void ProgramExportByName(string key, ProgramDocument d, string export) => ProgramRun(key, () =>
    {
        var spec = Programs[key]; var x = spec.Exports.First(e => e.Name == export);
        var (datei, text) = ExportSchreiben(x, d, ProgramExportTarget(spec, d, x)); var res = datei ?? text;
        _core.Audit.Append(Principal.LocalOwner.Name, "program.export", $"{spec.Studio} {Path.GetFileName(res)}");
        _progMsg[key] = "Exportiert: " + res; NotifyFileResult(_progMsg[key]);
    });

    // ---------------- Zustand ----------------

    static readonly string[] TrainColors = ["#3987E5", "#199E70", "#C98500", "#D55181", "#9085E9", "#D95926", "#2E9FB0", "#8A8F3C"];
    static IBrush TrainColor(IReadOnlyList<string> classes, string label) { for (var i = 0; i < classes.Count; i++) if (classes[i] == label) return Brush.Parse(TrainColors[i % TrainColors.Length]); return T29Muted; }

    CancellationTokenSource? _tsCts; ClassifierTraining.Step _tsStep; ProgressBar? _tsBar; TextBlock? _tsBarText; ProgramDocument? _tsDoc;
    string? _tsFocus; int _tsEdit = -1; bool _tsSettings, _tsDetails = true;
    /// <summary>Läuft gerade ein Training?</summary>
    public bool TrainRunning => _tsCts is not null;
    /// <summary>Laufendes Training abbrechen (wie der Knopf „Abbrechen“).</summary>
    public void TrainStop() => _tsCts?.Cancel();
    /// <summary>Tests: je gemeldetem Schritt kurz warten, damit „Abbrechen“ sicher mitten im Lauf greift (0 = nicht warten; größer 0 läuft immer im Hintergrund).</summary>
    public static int TrainTestDelayMs { get; set; }
    /// <summary>Ab so vielen Beispielen (mal Durchgänge) läuft das Training im Hintergrund; darunter ist es in Millisekunden fertig.</summary>
    const int TrainBackgroundFrom = 3000;

    static double TrainAlpha(ProgramDocument d) => double.TryParse(d.Text("alpha", "1").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var a) && double.IsFinite(a) ? Math.Clamp(a, 0.01, 10) : 1;
    static int TrainFolds(ProgramDocument d) => int.TryParse(d.Text("folds"), out var k) && k is >= 2 and <= 10 ? k : 0;
    static ClassifierTraining.Settings TrainSettings(ProgramDocument d) => new(TrainShare(d), TrainSeed(d), TrainAlpha(d), !d.Flag("keepFill"), TrainFolds(d));

    static IReadOnlyList<string> TrainClasses(ProgramDocument d, IReadOnlyList<TextClassifier.Example> ex) => TrainingClasses.Names(d.Data["classes"] is JsonArray a ? a.Select(n => KreativSafe.Cut(Js(n), TrainingClasses.MaxName)) : null, ex);
    static void TrainSetClasses(JsonObject x, IEnumerable<string> names) => x["classes"] = new JsonArray(names.Select(n => (JsonNode)n).ToArray());
    static JsonArray TrainArray(JsonObject x) { if (x["examples"] is not JsonArray a) x["examples"] = a = []; return a; }
    static string TrainPct(double v) => (v * 100).ToString("0.#", De) + " %";

    // ---------------- Training ----------------

    static string? TrainBlocked(IReadOnlyList<TextClassifier.Example> ex) => TextClassifier.Warnings(ex).FirstOrDefault(w => w.StartsWith('✕'))?.TrimStart('✕', ' ');

    /// <summary>„Trainieren“: kleine Mengen sofort, große im Hintergrund mit Fortschritt und „Abbrechen“.</summary>
    public void TrainStart(ProgramDocument d)
    {
        if (_tsCts is not null) throw new InvalidOperationException("Es läuft schon ein Training.");
        if (TrainBlocked(TrainExamples(d)) is { } stop) throw new InvalidOperationException(stop);
        if (AssistQuiet > 0 || (TrainTestDelayMs <= 0 && d.List("examples").Count * (1L + TrainFolds(d)) < TrainBackgroundFrom)) TrainRun(d); else _ = TrainBackground(d);
    }

    /// <summary>Sofort trainieren (wartet auf das Ergebnis) – auch der Weg des Assistenten.</summary>
    public TextClassifier.Evaluation? TrainRun(ProgramDocument d)
    {
        var ex = TrainExamples(d);
        if (TrainBlocked(ex) is { } stop) throw new InvalidOperationException(stop);
        var r = ClassifierTraining.Run(ex, TrainSettings(d));
        TrainTake(d, r, TrainHash(d), TextClassifier.Warnings(ex));
        return r.Evaluation;
    }

    void TrainTake(ProgramDocument d, ClassifierTraining.Result r, string hash, IReadOnlyList<string> warnings)
    {
        d.Edit("Trainiert", x =>
        {
            x["model"] = r.Model.ToJson(); x["trained"] = hash; // Fingerabdruck der Beispiele: ändern sie sich, gilt die Prüfung nicht mehr
            if (r.Cross is { Folds.Count: > 0 } c) x["cross"] = new JsonObject { ["hash"] = hash, ["folds"] = new JsonArray(c.Folds.Select(f => (JsonNode)f).ToArray()) }; else x.Remove("cross");
        });
        _core.Audit.Append(Principal.LocalOwner.Name, "ki-training", $"{r.Trained} Beispiele, {r.Model.Labels.Count} Kategorien");
        _progMsg[TrainKey] = r.Evaluation is { } e
            ? $"✓ Trainiert mit {r.Trained} Beispielen, geprüft mit {e.Count}: Genauigkeit {TrainPct(e.Accuracy)}." + (warnings.Count > 0 ? " " + warnings[0] : "")
            : $"✓ Trainiert mit {r.Trained} Beispielen. ⚠ Ohne Prüfanteil gibt es keine Genauigkeit.";
    }

    async Task TrainBackground(ProgramDocument d)
    {
        var ex = TrainExamples(d); var (settings, hash, delay) = (TrainSettings(d), TrainHash(d), TrainTestDelayMs);
        var cts = _tsCts = new CancellationTokenSource(); _tsStep = default; _tsDoc = d;
        _progMsg[TrainKey] = "Training läuft …";
        try
        {
            var r = await Task.Run(() => ClassifierTraining.Run(ex, settings, s =>
            {
                _ui.Post(() => { if (ReferenceEquals(_tsCts, cts)) { _tsStep = s; TrainStepShow(); } });
                if (delay > 0) Thread.Sleep(delay);
            }, cts.Token), cts.Token);
            TrainTake(d, r, hash, TextClassifier.Warnings(ex)); // inzwischen geänderte Beispiele: der Fingerabdruck passt dann nicht mehr, die Seite sagt es
        }
        catch (OperationCanceledException) { _progMsg[TrainKey] = "Training abgebrochen. Das bisherige Modell bleibt, wie es war."; }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException) { _progMsg[TrainKey] = e.Message; }
        finally { _tsCts = null; _tsDoc = null; _tsBar = null; _tsBarText = null; cts.Dispose(); if (CurrentView == TrainKey) Show(TrainKey); }
    }

    void TrainStepShow()
    {
        if (_tsBar is { } b) { b.IsIndeterminate = _tsStep.Total == 0; b.Maximum = Math.Max(1, _tsStep.Total); b.Value = _tsStep.Done; }
        if (_tsBarText is { } t)
            t.Text = _tsStep.Total == 0 ? "Beispiele werden aufgeteilt …" : (_tsStep.Phase switch { ClassifierTraining.Phase.Learn => "Lernt", ClassifierTraining.Phase.Check => "Prüft", _ => "Prüft gründlich" })
                + $": {_tsStep.Done.ToString("N0", De)} von {_tsStep.Total.ToString("N0", De)} Schritten";
    }

    sealed class TrainCache { public string Key = ""; public TextClassifier.Evaluation? Eval; public int Train; public IReadOnlyList<ClassifierTraining.Mistake> Mistakes = []; }
    static readonly ConditionalWeakTable<ProgramDocument, TrainCache> TrainCaches = [];

    /// <summary>Auswertung und Fehlerliste des gespeicherten Modells – nur, wenn Beispiele und Einstellungen seit dem Training gleich sind. Gerechnet wird einmal je Stand, nicht bei jedem Zeichnen.</summary>
    static TrainCache? TrainChecked(ProgramDocument d)
    {
        var hash = d.Text("trained"); if (hash.Length == 0 || d.Text("model") is not { Length: > 0 } json || hash != TrainHash(d)) return null;
        var key = $"{hash}|{json.Length}|{string.GetHashCode(json, StringComparison.Ordinal)}";
        var c = TrainCaches.GetOrCreateValue(d);
        if (c.Key == key) return c;
        if (TrainModel(d) is not { } m) return null;
        var ex = TrainExamples(d); var (tr, te) = TextClassifier.Split(ex, TrainShare(d), TrainSeed(d));
        c.Train = tr.Count; c.Eval = te.Count == 0 ? null : m.Evaluate(te); c.Mistakes = te.Count == 0 ? [] : ClassifierTraining.Mistakes(m, ex, TrainShare(d), TrainSeed(d)); c.Key = key;
        return c;
    }

    static ClassifierTraining.CrossResult? TrainCross(ProgramDocument d) =>
        d.Data["cross"] is JsonObject o && Js(o["hash"]) == d.Text("trained") && o["folds"] is JsonArray { Count: > 0 } f ? new(f.Select(n => Math.Clamp(ProgramDocument.ToNumber(n, 0), 0, 1)).ToList()) : null;

    static string TrainCrossText(ClassifierTraining.CrossResult cv) => $"Kreuzprüfung mit {cv.Folds.Count} Durchgängen: im Schnitt {TrainPct(cv.Average)} (zwischen {TrainPct(cv.Lowest)} und {TrainPct(cv.Highest)}).";

    // ---------------- Kategorien und Beispiele ändern ----------------

    /// <summary>Neue leere Kategorie; der Name ist sofort zum Überschreiben markiert.</summary>
    public string TrainAddClass(ProgramDocument d)
    {
        var have = TrainClasses(d, TrainExamples(d)); var name = TrainingClasses.NextName(have.ToList());
        d.Edit("Kategorie hinzugefügt", x => TrainSetClasses(x, have.Append(name)));
        _tsFocus = "train-class-name-" + have.Count;
        return name;
    }

    /// <summary>Menübefehl „Beispiel hinzufügen“: springt in das Eingabefeld der ersten Kategorie (legt eine an, wenn keine da ist).</summary>
    void TrainNewExample(ProgramDocument d)
    {
        if (TrainClasses(d, TrainExamples(d)).Count == 0) TrainAddClass(d);
        _tsFocus = "train-new-0"; _progMsg[TrainKey] = "Schreib das Beispiel in das Feld der Kategorie und drück die Eingabetaste.";
    }

    public void TrainRenameClass(ProgramDocument d, string from, string to)
    {
        var have = TrainClasses(d, TrainExamples(d)); var name = TrainingClasses.ValidName(to, have, from);
        if (name == from) return;
        d.Edit("Kategorie umbenannt", x =>
        {
            TrainSetClasses(x, have.Select(h => h == from ? name : h));
            foreach (var o in TrainArray(x).OfType<JsonObject>()) if (Js(o["label"]).Trim() == from) o["label"] = name;
        });
    }

    public void TrainDeleteClass(ProgramDocument d, string name)
    {
        var have = TrainClasses(d, TrainExamples(d)); var n = 0;
        d.Edit("Kategorie gelöscht", x =>
        {
            TrainSetClasses(x, have.Where(h => h != name)); var a = TrainArray(x);
            for (var i = a.Count - 1; i >= 0; i--) if (a[i] is JsonObject o && Js(o["label"]).Trim() == name) { a.RemoveAt(i); n++; }
        });
        _progMsg[TrainKey] = $"Kategorie „{name}“ mit {n} {(n == 1 ? "Beispiel" : "Beispielen")} gelöscht. Strg+Z holt sie zurück.";
    }

    /// <summary>Texte als Beispiele einer Kategorie übernehmen; leere und in dieser Kategorie schon vorhandene fallen weg. Rückgabe: wie viele neu sind.</summary>
    public int TrainAddTexts(ProgramDocument d, string label, IReadOnlyList<string> texts, string step = "Beispiele hinzugefügt")
    {
        var ex = TrainExamples(d); var classes = TrainClasses(d, ex);
        var seen = ex.Where(e => e.Label == label).Select(e => e.Text.Trim()).ToHashSet(StringComparer.Ordinal);
        var fresh = texts.Select(t => KreativSafe.Cut(t.Trim(), 5000)).Where(t => t.Length > 0 && seen.Add(t)).ToList();
        if (fresh.Count == 0) return 0;
        d.Edit(step, x =>
        {
            TrainSetClasses(x, classes.Contains(label) ? classes : classes.Append(label));
            var a = TrainArray(x); foreach (var t in fresh) a.Add(new JsonObject { ["text"] = t, ["label"] = label });
        });
        return fresh.Count;
    }

    public void TrainMove(ProgramDocument d, IReadOnlyList<int> rows, string label)
    {
        if (rows.Count == 0) return;
        var classes = TrainClasses(d, TrainExamples(d));
        d.Edit(rows.Count == 1 ? "Beispiel verschoben" : "Beispiele verschoben", x => { TrainSetClasses(x, classes); var a = TrainArray(x); foreach (var i in rows) if (i >= 0 && i < a.Count && a[i] is JsonObject o) o["label"] = label; });
        _progMsg[TrainKey] = $"{(rows.Count == 1 ? "Beispiel" : rows.Count + " Beispiele")} nach „{label}“ verschoben.";
    }

    public void TrainRemove(ProgramDocument d, IReadOnlyList<int> rows)
    {
        if (rows.Count == 0) return;
        var classes = TrainClasses(d, TrainExamples(d));
        d.Edit(rows.Count == 1 ? "Beispiel entfernt" : "Beispiele entfernt", x => { TrainSetClasses(x, classes); var a = TrainArray(x); foreach (var i in rows.Distinct().OrderDescending()) if (i >= 0 && i < a.Count) a.RemoveAt(i); });
    }

    const long TrainFileMax = 20L * 1024 * 1024; const int TrainFilesMax = 5000;

    /// <summary>Dateien oder Ordner als Beispiele einer Kategorie. CSV: je Zeile die erste Spalte. Eine einzelne TXT-Datei: je Zeile ein Beispiel. Ordner oder mehrere Dateien: jede Textdatei ist ein Beispiel.</summary>
    public int TrainAddFiles(ProgramDocument d, string label, IReadOnlyList<string> paths)
    {
        var texts = new List<string>(); var skipped = 0;
        foreach (var p in paths.Take(TrainFilesMax))
        {
            if (!Directory.Exists(p)) { TrainReadInto(texts, p, paths.Count > 1, ref skipped); continue; }
            if (!KreativSafe.LocalDir(p)) throw new ArgumentException("Bitte einen Ordner auf diesem Rechner ablegen.");
            foreach (var f in TrainTextFiles(p)) TrainReadInto(texts, f, true, ref skipped);
        }
        var n = TrainAddTexts(d, label, texts);
        _progMsg[TrainKey] = n == 0 ? "Nichts übernommen: In den Dateien stehen keine neuen Texte. Möglich sind Textdateien (.txt, .md, .eml …) und CSV."
            : $"{n} {(n == 1 ? "Beispiel" : "Beispiele")} für „{label}“ übernommen{(skipped > 0 ? $", {skipped} Dateien übersprungen (kein Text oder zu groß)" : "")}.";
        return n;
    }

    static IEnumerable<string> TrainTextFiles(string dir) => Directory.EnumerateFiles(dir, "*", new EnumerationOptions { IgnoreInaccessible = true })
        .Where(f => ClassifierBatch.TextExtensions.Contains(Path.GetExtension(f).ToLowerInvariant())).Order(StringComparer.OrdinalIgnoreCase).Take(TrainFilesMax);

    static void TrainReadInto(List<string> texts, string file, bool whole, ref int skipped)
    {
        if (!KreativSafe.LocalFile(file, TrainFileMax) || !ClassifierBatch.TextExtensions.Contains(Path.GetExtension(file).ToLowerInvariant())) { skipped++; return; }
        string t; try { t = ClassifierBatch.ReadText(file); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { skipped++; return; }
        if (file.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            var rows = Trendo.Core.Sys.Csv.Parse(t.TrimStart('﻿'), 50_001).Where(r => r.Count > 0).Select(r => r[0].Trim()).ToList();
            texts.AddRange(rows.Count > 1 && rows[0].ToLowerInvariant() is "text" or "satz" or "beispiel" ? rows.Skip(1) : rows);
        }
        else if (whole) texts.Add(t); else texts.AddRange(TrainingClasses.Lines(t));
    }

    /// <summary>Auf die freie Fläche der linken Spalte gelegt: CSV mit Text und Kategorie – oder ein Ordner, dessen Unterordner die Kategorien sind.</summary>
    public void TrainDropExamples(ProgramDocument d, string path)
    {
        if (!Directory.Exists(path)) { TrainImportFile(d, path); return; }
        if (!KreativSafe.LocalDir(path)) throw new ArgumentException("Bitte einen Ordner auf diesem Rechner ablegen.");
        var found = new List<(string Label, string Text)>(); var skipped = 0;
        foreach (var dir in Directory.EnumerateDirectories(path, "*", new EnumerationOptions { IgnoreInaccessible = true }).Order(StringComparer.OrdinalIgnoreCase).Take(100))
        {
            var texts = new List<string>(); foreach (var f in TrainTextFiles(dir)) TrainReadInto(texts, f, true, ref skipped);
            var label = KreativSafe.Cut(Path.GetFileName(dir).Trim(), TrainingClasses.MaxName);
            found.AddRange(texts.Select(t => KreativSafe.Cut(t.Trim(), 5000)).Where(t => t.Length > 0).Select(t => (label, t)));
        }
        if (found.Count == 0) throw new InvalidDataException("In diesem Ordner sind keine Unterordner mit Textdateien. Leg je Kategorie einen Unterordner an oder zieh den Ordner direkt auf eine Kategorie.");
        var classes = TrainClasses(d, TrainExamples(d)); var folders = found.Select(f => f.Label).Distinct().ToList();
        d.Edit("Ordner übernommen", x => { TrainSetClasses(x, classes.Concat(folders).Distinct()); var a = TrainArray(x); foreach (var (l, t) in found) a.Add(new JsonObject { ["text"] = t, ["label"] = l }); });
        _progMsg[TrainKey] = $"{found.Count} Beispiele aus {folders.Count} Unterordnern übernommen{(skipped > 0 ? $", {skipped} Dateien übersprungen" : "")}.";
    }

    async Task TrainPickExamples(ProgramDocument d, string label, bool folder)
    {
        List<string> files;
        if (folder) files = await PickFolderPath($"Ordner mit Beispielen für „{label}“") is { } dir ? [dir] : [];
        else if (PickOverride is { } fake) files = [.. await fake(new PickRequest("train-class-files", true, false, [".txt", ".csv"])) ?? []];
        else files = [.. (await PickOpenFiles(new FilePickerOpenOptions { Title = $"Beispiele für „{label}“", AllowMultiple = true, FileTypeFilter = [new FilePickerFileType("Texte und CSV") { Patterns = ClassifierBatch.TextExtensions.Select(e => "*" + e).ToArray() }] })).Select(f => f.TryGetLocalPath()).OfType<string>()];
        if (files.Count > 0) ProgramRun(TrainKey, () => TrainAddFiles(d, label, files));
    }

    // ---------------- Arbeitsfläche ----------------

    sealed record TrainRow(int Index, string Text);

    Control TrainWorkspace(ProgramDocument d)
    {
        var ex = TrainExamples(d); var classes = TrainClasses(d, ex);
        var left = TrainLeft(d, ex, classes); var mid = TrainMiddle(d, ex); var right = TrainRight(d, classes);
        TrainDropTarget(mid, d); TrainDropTarget(right, d); // T-0740: CSV oder Ordner zum Einordnen
        static Shape Arrow(string name) => new() { Name = name, Data = Geometry.Parse("M0,6 L14,6 M9,1 L14,6 L9,11"), Stroke = T29Muted, StrokeThickness = 2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round, Width = 16, Height = 13, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        Shape a1 = Arrow("train-arrow-1"), a2 = Arrow("train-arrow-2");
        var grid = new Grid { Name = "train-work", Children = { left, a1, mid, a2, right } };
        var outer = new ScrollViewer { Name = "train-scroll", Content = grid, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        bool? narrow = null;
        void Arrange(double w)
        {
            var n = w < 900; if (narrow == n) return; narrow = n;
            outer.VerticalScrollBarVisibility = n ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            grid.ColumnDefinitions = new ColumnDefinitions(n ? "*" : "5*,32,250,32,4*"); grid.RowDefinitions = new RowDefinitions(n ? "Auto,28,Auto,28,Auto" : "*");
            grid.Margin = new Thickness(0, 0, n ? 12 : 0, 0);
            var i = 0; foreach (var c in grid.Children) { Grid.SetColumn(c, n ? 0 : i); Grid.SetRow(c, n ? i : 0); i++; }
            foreach (var a in new[] { a1, a2 }) a.RenderTransform = n ? new RotateTransform(90) : null;
        }
        Arrange(1200);
        outer.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
        T29Refocus(outer, () => { var f = _tsFocus; _tsFocus = null; return f; });
        return WorkSurface.Mark(outer, "Kategorien mit Beispielen, Training mit Fortschritt und Ausprobieren in drei Spalten (wie Teachable Machine)");
    }

    /// <summary>Spalte mit festem Kopf und eigenem Rollbereich.</summary>
    static Border TrainColumn(string card, string head, Control body, Control? right = null)
    {
        var top = new DockPanel { Margin = new Thickness(0, 0, Raster.A8, Raster.A8), MinHeight = Raster.Knopf };
        if (right is not null) { DockPanel.SetDock(right, Avalonia.Controls.Dock.Right); top.Children.Add(right); }
        top.Children.Add(new TextBlock { Text = head, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center });
        DockPanel.SetDock(top, Avalonia.Controls.Dock.Top);
        return T29Pane(new DockPanel { Background = Brushes.Transparent, Children = { top, new ScrollViewer { Content = new Border { Padding = new Thickness(0, 0, Raster.A12, 0), Child = body }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } } }, card);
    }

    Border TrainLeft(ProgramDocument d, List<TextClassifier.Example> ex, IReadOnlyList<string> classes)
    {
        var list = new StackPanel { Name = "train-examples", Spacing = Raster.A12 };
        var cards = new List<(Border Card, string Label)>();
        var byLabel = ex.Select((e, i) => (e, i)).ToLookup(x => x.e.Label, x => new TrainRow(x.i, x.e.Text));
        for (var c = 0; c < classes.Count; c++) { var card = TrainClassCard(d, [.. byLabel[classes[c]]], classes, c); cards.Add((card, classes[c])); list.Children.Add(card); }
        var loose = byLabel[""].Where(r => r.Text.Trim().Length > 0).ToList();
        if (loose.Count > 0)
            list.Children.Add(new Border { Name = "train-loose", BorderBrush = T29Warn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8),
                Child = new StackPanel { Spacing = 4, Children = { T29Text("train-loose-head", $"Ohne Kategorie ({loose.Count}): Zieh sie auf eine Kategorie, damit sie mitlernen.", T29Warn), TrainList(d, "train-list-loose", loose, classes, "") } } });
        if (classes.Count == 0) list.Children.Add(T29Text("train-empty", "Leg zuerst mindestens zwei Kategorien an, zum Beispiel „Rechnung“ und „Termin“. In jede kommen ein paar Beispieltexte.", Text, Schrift.Text));
        list.Children.Add(T29Text("train-drop-hint", "Dateien auf eine Kategorie ziehen macht daraus Beispiele. Auf die freie Fläche passt eine CSV mit Text und Kategorie oder ein Ordner mit je einem Unterordner pro Kategorie."));
        var pane = TrainColumn("train-card", "1  Beispiele sammeln", list, T29Btn("train-class-add", "Kategorie hinzufügen", () => ProgramRun(TrainKey, () => TrainAddClass(d)), "Eine neue, leere Kategorie"));
        // Dateien vom Desktop: auf eine Karte = Beispiele dieser Kategorie, daneben = CSV mit Kategorien oder Ordner mit Unterordnern
        Border? lit = null;
        void Light(Border? b) { if (ReferenceEquals(b, lit)) return; if (lit is not null) lit.BorderBrush = Edge; lit = b; if (b is not null) b.BorderBrush = Accent; }
        (Border Card, string Label)? Hit(Point p) { foreach (var x in cards) if (x.Card.TranslatePoint(default, pane) is { } o && new Rect(o, x.Card.Bounds.Size).Contains(p)) return x; return null; }
        DragDrop.SetAllowDrop(pane, true);
        pane.AddHandler(DragDrop.DragOverEvent, (_, e) => { var ok = e.DataTransfer.Contains(DataFormat.File); e.DragEffects = ok ? DragDropEffects.Copy : DragDropEffects.None; Light(ok ? Hit(e.GetPosition(pane))?.Card : null); e.Handled = true; });
        pane.AddHandler(DragDrop.DragLeaveEvent, (_, _) => Light(null));
        pane.AddHandler(DragDrop.DropEvent, (_, e) =>
        {
            var files = e.DataTransfer.TryGetFiles()?.Select(f => f.TryGetLocalPath()).OfType<string>().ToList() ?? []; var hit = Hit(e.GetPosition(pane)); Light(null);
            if (files.Count == 0) return; e.Handled = true;
            ProgramRun(TrainKey, () => { if (hit is { } h) TrainAddFiles(d, h.Label, files); else TrainDropExamples(d, files[0]); });
        });
        TrainRowDrag(d, pane, Hit, Light);
        return pane;
    }

    /// <summary>Beispiele mit der Maus in eine andere Kategorie ziehen; mehrere markierte wandern zusammen. Esc bricht ab.</summary>
    void TrainRowDrag(ProgramDocument d, Border pane, Func<Point, (Border Card, string Label)?> hit, Action<Border?> light)
    {
        (List<int> Rows, Point From)? press = null; var moving = false;
        void End() { press = null; moving = false; light(null); pane.Cursor = null; }
        pane.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            press = null;
            if (!e.GetCurrentPoint(pane).Properties.IsLeftButtonPressed || e.Source is not Visual v || v.FindAncestorOfType<Button>(true) is not null || v.FindAncestorOfType<TextBox>(true) is not null) return;
            if (v.FindAncestorOfType<ListBoxItem>(true) is not { DataContext: TrainRow row } item || item.FindAncestorOfType<ListBox>() is not { } lb) return;
            // vor der Auswahl der Liste gemerkt: ein Klick auf eine von mehreren markierten Zeilen hebt die Markierung sonst schon auf
            var picked = lb.SelectedItems?.OfType<TrainRow>().Select(r => r.Index).ToList() ?? [];
            press = (picked.Contains(row.Index) ? picked : [row.Index], e.GetPosition(pane));
        }, RoutingStrategies.Tunnel, true);
        pane.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (press is not { } p) return; var at = e.GetPosition(pane);
            if (!moving) { if (Math.Abs(at.X - p.From.X) + Math.Abs(at.Y - p.From.Y) < 8) return; moving = true; e.Pointer.Capture(pane); pane.Cursor = new Cursor(StandardCursorType.DragMove); pane.Focusable = true; pane.Focus(); }
            light(hit(at)?.Card); e.Handled = true;
        }, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true);
        pane.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (press is not { } p) return; var was = moving; var target = hit(e.GetPosition(pane)); End(); if (!was) return;
            e.Pointer.Capture(null); e.Handled = true; if (target is not { } t) return;
            var ex = TrainExamples(d); var rows = p.Rows.Where(i => i < ex.Count && ex[i].Label != t.Label).ToList();
            if (rows.Count > 0) ProgramRun(TrainKey, () => TrainMove(d, rows, t.Label));
        }, RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true);
        pane.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (moving && e.Key == Key.Escape) { End(); e.Handled = true; } }, RoutingStrategies.Tunnel);
        pane.PointerCaptureLost += (_, _) => { if (moving) End(); };
    }

    Border TrainClassCard(ProgramDocument d, List<TrainRow> rows, IReadOnlyList<string> classes, int c)
    {
        var name = classes[c];
        var title = KrField(TrainKey, "train-class-name-" + c, name, "Name der Kategorie", v => TrainRenameClass(d, name, v));
        title.FontWeight = FontWeight.SemiBold; title.Background = Brushes.Transparent; title.BorderBrush = Brushes.Transparent; title.MinHeight = Raster.KnopfKlein; title.Padding = new Thickness(6, 4); title.Foreground = Text;
        AutomationProperties.SetName(title, "Name der Kategorie " + (c + 1));
        ToolTip.SetTip(title, "Zum Umbenennen hineinklicken");
        MenuItem I(string n, string label, Action a) { var m = new MenuItem { Name = n, Header = label }; m.Click += (_, _) => a(); return m; }
        Button more = null!;
        more = T29IconBtn("train-class-more-" + c, $"Mehr zu „{name}“", T29Dots, () => more.ContextMenu!.Open(more), 13, 3);
        more.ContextMenu = new ContextMenu { Placement = PlacementMode.Bottom, Items = {
            I("train-class-files-" + c, "Dateien hinzufügen …", () => _ = TrainPickExamples(d, name, false)),
            I("train-class-folder-" + c, "Ordner hinzufügen …", () => _ = TrainPickExamples(d, name, true)),
            new Separator(),
            I("train-class-del-" + c, "Kategorie löschen", () => ProgramRun(TrainKey, () => TrainDeleteClass(d, name))) } };
        var count = new TextBlock { Name = "train-class-count-" + c, Text = rows.Count == 1 ? "1 Beispiel" : $"{rows.Count.ToString("N0", De)} Beispiele", Foreground = rows.Count < TextClassifier.MinPerClass ? T29Warn : T29Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0) };
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), Children = {
            new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = TrainColor(classes, name), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) },
            Pos(title, 1), Pos(count, 2), Pos(more, 3) } };
        var quick = new TextBox { Name = "train-new-" + c, PlaceholderText = "Beispiel eintippen, dann Eingabetaste", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 90, MinHeight = Raster.Knopf };
        AutomationProperties.SetName(quick, $"Neues Beispiel für „{name}“");
        ToolTip.SetTip(quick, "Mehrere eingefügte Zeilen werden mehrere Beispiele");
        quick.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Enter || e.KeyModifiers != KeyModifiers.None) return; e.Handled = true;
            var lines = TrainingClasses.Lines(quick.Text); if (lines.Count == 0) return;
            _tsFocus = quick.Name;
            ProgramRun(TrainKey, () =>
            {
                var n = TrainAddTexts(d, name, lines, lines.Count == 1 ? "Beispiel hinzugefügt" : "Beispiele hinzugefügt");
                _progMsg[TrainKey] = n == 0 ? $"Das steht schon in „{name}“." : n == 1 ? $"Beispiel in „{name}“ übernommen." : $"{n} Beispiele in „{name}“ übernommen.";
            });
        }, RoutingStrategies.Tunnel);
        var body = new StackPanel { Spacing = Raster.A8, Children = { head } };
        if (rows.Count > 0) body.Children.Add(TrainList(d, "train-list-" + c, rows, classes, name));
        body.Children.Add(quick);
        return new Border { Name = "train-class-" + c, Background = T29Inner, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = body };
    }

    void TrainEditRow(int index) { _tsEdit = index; Show(TrainKey); }

    ListBox TrainList(ProgramDocument d, string name, List<TrainRow> rows, IReadOnlyList<string> classes, string label)
    {
        var lb = T29List(new ListBox { Name = name, ItemsSource = rows, SelectionMode = SelectionMode.Multiple, MaxHeight = 196, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0) });
        AutomationProperties.SetName(lb, label.Length > 0 ? $"Beispiele in „{label}“" : "Beispiele ohne Kategorie");
        void Remove(IEnumerable<TrainRow> rs) { var idx = rs.Select(r => r.Index).ToList(); _tsFocus = name; ProgramRun(TrainKey, () => TrainRemove(d, idx)); }
        lb.ItemTemplate = new FuncDataTemplate<TrainRow>((r, _) =>
        {
            if (r is null) return new Panel();
            if (r.Index == _tsEdit) return TrainRowEditor(d, r, name);
            var del = T29IconBtn("train-del-" + r.Index, "Beispiel entfernen", T29Cross, () => Remove([r]), 8); del.Height = 24; del.Width = 24;
            var t = new TextBlock { Name = "train-ex-" + r.Index, Text = r.Text.ReplaceLineEndings(" "), Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            return new Grid { Background = Brushes.Transparent, ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { t, Pos(del, 1) } };
        });
        lb.Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<ListBoxItem>(x)) { Setters = { new Avalonia.Styling.Setter(PaddingProperty, new Thickness(6, 1)), new Avalonia.Styling.Setter(MinHeightProperty, 26.0) } });
        if (rows.FindIndex(r => r.Index == _tsEdit) is var at and >= 0) lb.AttachedToVisualTree += (_, _) => UiThread.Post(() => { if (lb.IsAttachedToVisualTree()) { lb.BringIntoView(); lb.ScrollIntoView(at); } });
        lb.DoubleTapped += (_, e) => { if (e.Source is Visual v && v.FindAncestorOfType<TextBox>(true) is null && v.FindAncestorOfType<Button>(true) is null && v.FindAncestorOfType<ListBoxItem>(true) is { DataContext: TrainRow r }) TrainEditRow(r.Index); };
        lb.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Source is Visual v && (v.FindAncestorOfType<TextBox>(true) is not null || v.FindAncestorOfType<Button>(true) is not null)) return;
            var sel = lb.SelectedItems?.OfType<TrainRow>().ToList() ?? []; if (sel.Count == 0) return;
            if (e.Key == Key.Delete) { e.Handled = true; Remove(sel); } else if (e.Key is Key.F2 or Key.Enter) { e.Handled = true; TrainEditRow(sel[0].Index); }
        }, RoutingStrategies.Tunnel);
        MenuItem I(string n, string text, Action a, string keys = "") { var m = new MenuItem { Name = n, Header = text, InputGesture = keys.Length > 0 ? KeyGesture.Parse(keys) : null }; m.Click += (_, _) => a(); return m; }
        var menu = new ContextMenu();
        menu.Opening += (_, e) =>
        {
            menu.Items.Clear(); var sel = lb.SelectedItems?.OfType<TrainRow>().ToList() ?? []; if (sel.Count == 0) { e.Cancel = true; return; }
            menu.Items.Add(I("train-row-edit", "Bearbeiten", () => TrainEditRow(sel[0].Index), "F2"));
            var to = new MenuItem { Name = "train-row-move", Header = "Verschieben nach" };
            for (var i = 0; i < classes.Count; i++) if (classes[i] != label) { var c = classes[i]; to.Items.Add(I("train-row-move-" + i, c.Replace("_", "__"), () => ProgramRun(TrainKey, () => TrainMove(d, sel.Select(s => s.Index).ToList(), c)))); }
            to.IsEnabled = to.Items.Count > 0; menu.Items.Add(to);
            menu.Items.Add(I("train-row-del", sel.Count == 1 ? "Entfernen" : $"{sel.Count} Beispiele entfernen", () => Remove(sel), "Delete"));
        };
        lb.ContextMenu = menu;
        return lb;
    }

    /// <summary>Zeile im Bearbeiten: Eingabetaste oder Verlassen übernimmt, Esc verwirft.</summary>
    TextBox TrainRowEditor(ProgramDocument d, TrainRow r, string list)
    {
        var box = new TextBox { Name = "train-text-" + r.Index, Text = r.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 120 }; var done = false;
        AutomationProperties.SetName(box, "Beispiel bearbeiten");
        ToolTip.SetTip(box, "Eingabetaste übernimmt, Esc verwirft");
        void Finish(bool keep)
        {
            if (done || _tsEdit != r.Index) return; done = true; _tsEdit = -1; var now = (box.Text ?? "").Trim();
            if (keep && now.Length > 0 && now != r.Text)
                ProgramRun(TrainKey, () => d.Edit("Beispiel geändert", x => { if (x["examples"] is JsonArray a && r.Index < a.Count && a[r.Index] is JsonObject o) o["text"] = now; }));
            else _ui.Post(() => { if (CurrentView == TrainKey) Show(TrainKey); });
        }
        box.AttachedToVisualTree += (_, _) => UiThread.Post(() => { if (box.IsAttachedToVisualTree() && !box.IsFocused) { box.Focus(); box.SelectAll(); } });
        box.LostFocus += (_, _) => { if (box.IsAttachedToVisualTree()) Finish(true); }; // beim Neuzeichnen verschwindet das Feld – dann gilt der neue Stand
        box.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Escape) { e.Handled = true; _tsFocus = list; Finish(false); }
            else if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None) { e.Handled = true; _tsFocus = list; Finish(true); }
        }, RoutingStrategies.Tunnel);
        return box;
    }

    Border TrainMiddle(ProgramDocument d, List<TextClassifier.Example> ex)
    {
        var used = ex.Where(e => e.Label.Length > 0).ToList(); var running = _tsCts is not null && ReferenceEquals(_tsDoc, d);
        var sp = new StackPanel { Name = "train-mid", Spacing = Raster.A12 };
        var (learn, check) = TextClassifier.Split(used, TrainShare(d), TrainSeed(d)); var groups = used.Select(e => e.Label).Distinct().Count();
        sp.Children.Add(T29Text("train-plan", used.Count == 0 ? "Noch keine Beispiele." : $"{used.Count.ToString("N0", De)} Beispiele in {groups} {(groups == 1 ? "Kategorie" : "Kategorien")}: {learn.Count.ToString("N0", De)} zum Lernen, {check.Count.ToString("N0", De)} bleiben zum Prüfen zurück.", Text, Schrift.Text));
        if (running)
        {
            _tsBar = new ProgressBar { Name = "train-progress", Minimum = 0, Height = 8, MinWidth = 0, Foreground = Accent }; AutomationProperties.SetName(_tsBar, "Fortschritt des Trainings");
            _tsBarText = T29Text("train-progress-text", "", Text); TrainStepShow();
            sp.Children.Add(_tsBar); sp.Children.Add(_tsBarText);
            sp.Children.Add(T29Wide(T29Btn("train-cancel", "Abbrechen", TrainStop, "Das bisherige Modell bleibt dann, wie es war")));
        }
        else
        {
            var run = T29Wide(T29Btn("train-go-run", "Trainieren", () => ProgramRun(TrainKey, () => TrainStart(d)), "Lernt mit einem Teil der Beispiele und prüft mit dem Rest (F5)"), TrainBlocked(ex) is null && !_trBusy && _tsCts is null);
            run.Classes.Add("accent"); run.Classes.Add("haupt"); run.Height = Raster.KnopfGross; run.FontWeight = FontWeight.SemiBold;
            sp.Children.Add(run);
            var model = TrainModel(d); var loaded = d.Text("trained").Length == 0; var fresh = model is not null && !loaded && d.Text("trained") == TrainHash(d);
            sp.Children.Add(T29Text("train-state", model is null ? "Noch nicht trainiert." : fresh ? $"✓ Fertig trainiert. Die KI kennt {model.VocabularySize.ToString("N0", De)} Wörter." : loaded ? "Ein geladenes Modell ist bereit." : "⚠ Beispiele oder Einstellungen sind neuer als das Modell. Bitte neu trainieren.", fresh ? T29Good : model is null || loaded ? T29Muted : T29Warn));
        }
        foreach (var w in TextClassifier.Warnings(ex)) sp.Children.Add(T29Text(null, w.TrimStart('✕', ' '), w.StartsWith('✕') ? T29Muted : T29Status(w)));
        sp.Children.Add(TrainSettingsBox(d));
        sp.Children.Add(new StackPanel { Spacing = Raster.A8, Children = {
            T29Wide(T29Btn("train-save", "Modell speichern", () => ProgramExportByName(TrainKey, d, "json"), "Als Trendo-Modell (.json) – lässt sich hier wieder laden"), d.Text("model").Length > 0 && !running),
            T29Wide(T29Btn("train-load", "Modell laden …", () => _ = TrainLoad(d), "Ein gespeichertes Trendo-Modell (.json) öffnen"), !running) } });
        return TrainColumn("train-mid-card", "2  Trainieren", sp);
    }

    Expander TrainSettingsBox(ProgramDocument d)
    {
        var set = new StackPanel { Spacing = 4 };
        void Field(string label, string tip, Control c) { var l = T29Text(null, label); ToolTip.SetTip(l, tip); ToolTip.SetTip(c, tip); AutomationProperties.SetName(c, label); set.Children.Add(l); c.Margin = new Thickness(0, 0, 0, 6); set.Children.Add(c); }
        TextBox Number(string name, string field, string def, string label, Func<double, string?> bad) => KrField(TrainKey, name, d.Text(field, def), def, v =>
        {
            v = v.Trim().TrimEnd('%', ' ');
            if (!double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) || !double.IsFinite(n)) throw new ArgumentException($"„{v}“ ist keine Zahl.");
            if (bad(n) is { } why) throw new ArgumentException(why);
            d.Set(field, v, label);
        });
        Field("Zum Prüfen zurückhalten (Prozent)", "0 bis 50. Diese Beispiele sieht die KI beim Lernen nicht.", Number("train-p-share", "share", "20", "Prüfanteil", n => n is < 0 or > 50 ? "Der Prüfanteil liegt zwischen 0 und 50 Prozent." : null));
        Field("Startwert der Aufteilung", "Gleicher Startwert = gleiche Prüfbeispiele", Number("train-p-seed", "seed", "42", "Startwert", n => n != Math.Floor(n) || Math.Abs(n) > int.MaxValue ? "Der Startwert ist eine ganze Zahl." : null));
        Field("Vorsicht bei seltenen Wörtern", "Glättung, 0,01 bis 10. Kleiner: einzelne Wörter zählen stärker. Größer: die KI urteilt vorsichtiger.", Number("train-p-alpha", "alpha", "1", "Glättung", n => n is < 0.01 or > 10 ? "Der Wert liegt zwischen 0,01 und 10." : null));
        int[] folds = [0, 3, 5, 10];
        var cv = new ComboBox { Name = "train-p-folds", ItemsSource = folds.Select(f => f == 0 ? "Aus" : $"{f} Durchgänge").ToList(), SelectedIndex = Math.Max(0, Array.IndexOf(folds, TrainFolds(d))), HorizontalAlignment = HorizontalAlignment.Stretch };
        cv.SelectionChanged += (_, _) => { if (cv.SelectedIndex >= 0 && folds[cv.SelectedIndex] != TrainFolds(d)) ProgramRun(TrainKey, () => d.Set("folds", folds[cv.SelectedIndex].ToString(CultureInfo.InvariantCulture), "Kreuzprüfung")); };
        Field("Gründlicher prüfen (Kreuzprüfung)", "Trainiert mehrmals und prüft dabei jedes Beispiel einmal. Das dauert länger, ist bei wenigen Beispielen aber verlässlicher.", cv);
        var fill = new CheckBox { Name = "train-p-fill", Content = new TextBlock { Text = "Füllwörter weglassen (der, und, ist …)", TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Hilfe }, IsChecked = !d.Flag("keepFill") };
        AutomationProperties.SetName(fill, "Füllwörter weglassen");
        fill.IsCheckedChanged += (_, _) => { if ((fill.IsChecked == true) == d.Flag("keepFill")) ProgramRun(TrainKey, () => d.Set("keepFill", fill.IsChecked != true, "Füllwörter")); };
        set.Children.Add(fill);
        set.Children.Add(T29Text(null, "So lernt die KI", Text, bold: true));
        set.Children.Add(T29Text("train-how", "Sie zählt, welche Wörter in welcher Kategorie vorkommen (Naive Bayes). Die Prüfbeispiele sieht sie beim Lernen nicht – so ist die Genauigkeit ehrlich."));
        var exp = T29Expander(new Expander { Name = "train-settings", Header = "Einstellungen", Content = set, IsExpanded = _tsSettings, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = Schrift.Text, MinWidth = 0 });
        exp.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty) _tsSettings = exp.IsExpanded; };
        return exp;
    }

    Border TrainRight(ProgramDocument d, IReadOnlyList<string> classes)
    {
        var right = new StackPanel { Name = "train-result", Spacing = Raster.A8 };
        if (TrainModel(d) is not { } model) right.Children.Add(T29Text("train-result-empty", "Nach dem Training gibst du hier einen neuen Text ein. Balken zeigen, wie sicher sich die KI bei jeder Kategorie ist.", T29Muted, Schrift.Text));
        else
        {
            var result = new StackPanel { Name = "train-probe-result", Spacing = 6 };
            TextBox? probe = null;
            void Predict(string text) => TrainPrediction(d, result, model, classes, text, () => probe?.Text ?? text);
            probe = KrBox(d, "probe", "train-probe", "Neuer Text, z. B. „Bitte zahlen Sie bis Montag“", true, Predict); probe.MinHeight = 64; probe.MaxHeight = 160; AutomationProperties.SetName(probe, "Text zum Ausprobieren");
            right.Children.Add(probe); right.Children.Add(result); Predict(d.Text("probe"));
            right.Children.Add(T29Line()); TrainQuality(d, right);
            var batch = TrainBatchCard(d); batch.ContextMenu = TrainBatchMenu(d); right.Children.Add(T29Line()); right.Children.Add(batch); // T-0740: Modell anwenden
        }
        return TrainColumn("train-result-card", "3  Ausprobieren", right);
    }

    /// <summary>Balken je Kategorie mit der echten Wahrscheinlichkeit des Modells; darunter „Stimmt nicht? Richtig ist …“ (TR-13).</summary>
    void TrainPrediction(ProgramDocument d, StackPanel result, TextClassifier model, IReadOnlyList<string> classes, string text, Func<string> current)
    {
        result.Children.Clear();
        if (text.Trim().Length == 0) { result.Children.Add(T29Text("train-probe-empty", "Die Balken erscheinen beim Tippen.")); return; }
        var p = model.Predict(text);
        result.Children.Add(new TextBlock { Name = "train-probe-label", Text = $"{p.Label} – {(p.Confidence * 100).ToString("0", De)} % sicher", Foreground = Text, FontWeight = FontWeight.SemiBold, FontSize = Schrift.Abschnitt, TextWrapping = TextWrapping.Wrap });
        if (p.KnownWords == 0) result.Children.Add(T29Text("train-probe-guess", "⚠ Kein Wort aus dem Text kam in den Beispielen vor – das ist geraten.", T29Warn));
        var all = p.All.Take(12).ToList();
        for (var i = 0; i < all.Count; i++)
        {
            var (l, pr) = all[i];
            var bar = new ProgressBar { Name = "train-bar-" + i, Minimum = 0, Maximum = 1, Value = pr, Height = 14, MinWidth = 0, CornerRadius = new CornerRadius(4), Foreground = TrainColor(classes, l), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A8, 0) };
            AutomationProperties.SetName(bar, $"{l}: {(pr * 100).ToString("0", De)} Prozent");
            result.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("110,*,48"), Children = {
                new TextBlock { Text = l, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center }, Pos(bar, 1),
                Pos(new TextBlock { Name = "train-bar-text-" + i, Text = (pr * 100).ToString("0", De) + " %", Foreground = Text, FontSize = Schrift.Text, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center }, 2) } });
        }
        var fix = new WrapPanel { Name = "train-fix", Margin = new Thickness(0, 4, 0, 0), Children = { new TextBlock { Text = "Stimmt nicht? Richtig ist", Foreground = T29Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 4) } } };
        for (var i = 0; i < classes.Count && fix.Children.Count <= 8; i++)
        {
            if (classes[i] == p.Label) continue;
            var label = classes[i];
            var b = T29Btn("train-fix-" + i, label, () => ProgramRun(TrainKey, () =>
            {
                var n = TrainAddTexts(d, label, [current()], "Aus Fehler gelernt");
                _progMsg[TrainKey] = n == 0 ? $"Der Text steht schon in „{label}“. Neu trainieren, damit die KI ihn kennt." : $"Als Beispiel in „{label}“ übernommen. Jetzt neu trainieren, damit die KI daraus lernt.";
            }), $"Den Text als Beispiel in „{label}“ übernehmen");
            b.Height = Raster.KnopfKlein; b.FontSize = Schrift.Hilfe; b.Margin = new Thickness(0, 0, 6, 4); fix.Children.Add(b);
        }
        if (fix.Children.Count > 1) result.Children.Add(fix);
    }

    /// <summary>Güte auf den zurückgehaltenen Beispielen – nur, was wirklich gerechnet wurde.</summary>
    void TrainQuality(ProgramDocument d, StackPanel right)
    {
        if (TrainChecked(d) is not { } chk)
        {
            var loaded = d.Text("trained").Length == 0;
            right.Children.Add(T29Text("train-stale", loaded ? "Geladenes Modell – ohne eigene Prüfung." : "⚠ Die Beispiele oder Einstellungen haben sich seit dem Training geändert. „Trainieren“ macht die Prüfung neu.", loaded ? T29Muted : T29Warn, Schrift.Text));
            return;
        }
        if (chk.Eval is not { } e) { right.Children.Add(T29Text("train-nocheck", "Ohne zurückgehaltene Beispiele gibt es keine Genauigkeit. Wähl in den Einstellungen einen Prüfanteil über 0.", T29Muted, Schrift.Text)); return; }
        right.Children.Add(new TextBlock { Name = "train-accuracy", Text = $"Genauigkeit {TrainPct(e.Accuracy)}", Foreground = Text, FontSize = Schrift.Abschnitt, FontWeight = FontWeight.SemiBold });
        right.Children.Add(T29Text("train-accuracy-how", $"{e.Count - chk.Mistakes.Count} von {e.Count} zurückgehaltenen Beispielen richtig erkannt, gelernt aus {chk.Train} anderen." + (e.Count < 20 ? " Bei so wenigen Prüfbeispielen ist das ein grober Wert." : "")));
        if (TrainCross(d) is { } cv) right.Children.Add(T29Text("train-cross", TrainCrossText(cv), Text));
        var det = new StackPanel { Spacing = Raster.A8 };
        var table = new Grid { Name = "train-perclass", ColumnDefinitions = new ColumnDefinitions("*,66,84,44,60") };
        void Cell(int r, int c, string t, IBrush fg, string? tip = null)
        {
            while (table.RowDefinitions.Count <= r) table.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var tb = new TextBlock { Text = t, Foreground = fg, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2), HorizontalAlignment = c == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right };
            if (tip is not null) ToolTip.SetTip(tb, tip); Grid.SetRow(tb, r); Grid.SetColumn(tb, c); table.Children.Add(tb);
        }
        Cell(0, 0, "Kategorie", T29Muted); Cell(0, 1, "Präzision", T29Muted, "Wie oft es stimmt, wenn die KI diese Kategorie nennt"); Cell(0, 2, "Trefferquote", T29Muted, "Wie viele Beispiele dieser Kategorie die KI findet"); Cell(0, 3, "F1", T29Muted, "Präzision und Trefferquote in einer Zahl; 1 ist fehlerfrei"); Cell(0, 4, "Geprüft", T29Muted);
        for (var i = 0; i < e.PerClass.Count; i++)
        {
            var s = e.PerClass[i]; string[] v = [s.Label, (s.Precision * 100).ToString("0", De) + " %", (s.Recall * 100).ToString("0", De) + " %", s.F1.ToString("0.00", De), s.Support.ToString(De)];
            for (var c = 0; c < v.Length; c++) Cell(i + 1, c, v[c], Text);
        }
        det.Children.Add(table);
        if (chk.Mistakes.Count > 0)
        {
            var mis = new StackPanel { Name = "train-mistakes", Spacing = 2, Children = { T29Text(null, $"Falsch erkannt ({chk.Mistakes.Count})", Text, bold: true) } };
            foreach (var m in chk.Mistakes.Take(20))
            {
                var b = new Button { Name = "train-mistake-" + m.Index, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(6, 4), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left,
                    Content = new StackPanel { Children = { new TextBlock { Text = KreativSafe.Cut(m.Text.ReplaceLineEndings(" "), 120), Foreground = Text, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis }, T29Text(null, $"ist {m.Right}, erkannt als {m.Predicted} ({(m.Confidence * 100).ToString("0", De)} %)") } } };
                ToolTip.SetTip(b, "Dieses Beispiel links öffnen"); AutomationProperties.SetName(b, $"Falsch erkannt: {KreativSafe.Cut(m.Text, 60)}");
                b.Click += (_, _) => TrainEditRow(m.Index);
                mis.Children.Add(b);
            }
            det.Children.Add(mis);
        }
        det.Children.Add(T29Text(null, "Verwechslungen: Zeile = richtige Kategorie, Spalte = erkannt als."));
        det.Children.Add(TrainConfusion(e));
        var x = T29Expander(new Expander { Name = "train-details", Header = "Einzelheiten", Content = det, IsExpanded = _tsDetails, HorizontalAlignment = HorizontalAlignment.Stretch, FontSize = Schrift.Text });
        x.PropertyChanged += (_, a) => { if (a.Property == Expander.IsExpandedProperty) _tsDetails = x.IsExpanded; };
        right.Children.Add(x);
    }

    static Grid TrainConfusion(TextClassifier.Evaluation e)
    {
        var labels = e.Labels;
        var g = new Grid { Name = "train-confusion", ColumnDefinitions = new ColumnDefinitions("Auto," + string.Join(",", labels.Select(_ => "*"))) };
        for (var r = 0; r <= labels.Count; r++) g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        for (var c = 0; c < labels.Count; c++) { var tb = new TextBlock { Text = labels[c], Foreground = T29Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(2, 0) }; Grid.SetColumn(tb, c + 1); g.Children.Add(tb); }
        for (var r = 0; r < labels.Count; r++)
        {
            var rl = new TextBlock { Text = labels[r], Foreground = T29Muted, FontSize = Schrift.Hilfe, MaxWidth = 110, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }; Grid.SetRow(rl, r + 1); g.Children.Add(rl);
            for (var c = 0; c < labels.Count; c++)
            {
                var n = e.Confusion[r, c]; // Grün = richtig, Rot = verwechselt; die Zahl steht immer dabei
                var cell = new Border { Margin = new Thickness(2), Padding = new Thickness(4, 5), CornerRadius = new CornerRadius(4), Background = Brush.Parse(n == 0 ? C("#12FFFFFF", "#0D000000") : r == c ? C("#1F5E3A", "#CDEBD8") : C("#7A2E2E", "#F8D3CF")),
                    Child = new TextBlock { Text = n.ToString(De), Foreground = Text, FontSize = Schrift.Text, HorizontalAlignment = HorizontalAlignment.Center } };
                Grid.SetRow(cell, r + 1); Grid.SetColumn(cell, c + 1); g.Children.Add(cell);
            }
        }
        return g;
    }
}
