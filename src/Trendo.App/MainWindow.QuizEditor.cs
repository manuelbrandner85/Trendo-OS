using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829d: Arbeitsfläche von „Quiz erstellen“ im Aufbau bekannter Quiz-Editoren: links die Fragen als Miniaturen (ziehen, kopieren, löschen), in der Mitte die Frage,
/// wie sie im Spiel aussieht, und direkt darin bearbeitbar, rechts Art, Zeit und Punkte. Jede Antwort hat eine eigene Form UND Farbe (<see cref="QuizFormen"/>).
/// Getipptes steht mit jedem Zeichen im Dokument – Speichern, Export, Rückgängig und Schließen sehen immer den letzten Stand.</summary>
public partial class MainWindow
{
    // ---------- Farben (dunkel und hell lesbar) ----------
    static IBrush QzFlaeche => Brush.Parse(C("#1C1813", "#FFFFFF"));
    static IBrush QzLinie => Brush.Parse(C("#4A3F30", "#C9C2B2"));
    static IBrush QzGold => Brush.Parse(C("#D4AF37", "#7A5C00"));
    static IBrush QzGut => Brush.Parse(C("#4ADE80", "#166534"));
    static IBrush QzWarn => Brush.Parse(C("#F5A524", "#8A4B00"));
    static IBrush QzFehler => Brush.Parse(C("#FC8F8F", "#B42318"));

    /// <summary>Gelesener Stand je Dokument: Anzeige, Statuszeile und Menüs lesen ein Quiz mit Bildern nur einmal je Änderung.</summary>
    static readonly ConditionalWeakTable<ProgramDocument, Tuple<JsonObject, DateTime, Quiz>> QuizLeseStand = [];
    /// <summary>Nur zum Anzeigen – Änderungen immer über <see cref="QuizChange"/>.</summary>
    static Quiz QuizLesen(ProgramDocument d)
    {
        if (QuizLeseStand.TryGetValue(d, out var s) && ReferenceEquals(s.Item1, d.Data) && s.Item2 == d.Changed) return s.Item3;
        var q = QuizOf(d); QuizLeseStand.AddOrUpdate(d, Tuple.Create(d.Data, d.Changed, q)); return q;
    }

    /// <summary>Feld, das nach dem nächsten Aufbau den Cursor bekommt (z. B. eine neue Antwort, oder dasselbe Feld nach Rückgängig).</summary>
    (string Doc, string Name)? _quizFokus;
    readonly Dictionary<string, double> _quizRolle = [];

    // ---------- Felder, die laufend übernehmen ----------

    static JsonObject? QuizKnoten(JsonObject x, int i) => (x["quiz"]?["fragen"] as JsonArray) is { } a && i >= 0 && i < a.Count ? a[i] as JsonObject : null;

    /// <summary>Textfeld, dessen Inhalt mit jedem Zeichen im Dokument steht. Eine Schreibsitzung ist EIN Rückgängig-Schritt; die Seite wird dabei nicht neu gezeichnet.
    /// <paramref name="wie"/> liefert die Änderung zum Text oder <c>null</c>, wenn der Text (noch) nicht passt – dann bleibt der letzte gültige Wert und das Feld ist rot umrandet.
    /// <paramref name="pruefe"/> wirft die Meldung dazu: beim Verlassen des Felds und vor Speichern, Export und Schließen (T-0830b).</summary>
    TextBox QuizFeld(ProgramDocument d, string name, string value, string hint, string label, Func<string, Action<JsonObject>?> wie, Action<string>? live = null, bool multi = false, double width = double.NaN, int max = 4000, Action<string>? pruefe = null)
    {
        var t = new TextBox
        {
            Name = name, Text = value, PlaceholderText = hint, FontSize = 12.5, Width = width, MinHeight = 0, MaxLength = max, IsUndoEnabled = false, // Strg+Z geht an das Programm: ein Verlauf für alles
            AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, VerticalContentAlignment = multi ? VerticalAlignment.Top : VerticalAlignment.Center,
        };
        ToolTip.SetTip(t, hint); AutomationProperties.SetName(t, hint);
        var stand = value; long schritt = -1; var rand = t.BorderBrush; t.AttachedToVisualTree += (_, _) => rand = t.BorderBrush;
        void Uebernehmen()
        {
            var now = t.Text ?? ""; if (now == stand) return;
            if (wie(now) is not { } change) { t.BorderBrush = QzFehler; return; }
            t.BorderBrush = rand; stand = now; var neu = !d.Dirty;
            if (schritt > 0 && d.TopStep == schritt) d.Track(change);
            else { var vorher = d.TopStep; d.Edit(label, change); schritt = d.TopStep != vorher ? d.TopStep : -1; }
            live?.Invoke(now);
            if (AssistQuiet > 0) return;
            if (neu && ActivePageRoot is { } seite) PaintSaveState(seite, QuizKey, d); // „nicht gespeichert“ steht sofort oben, nicht erst nach dem nächsten Klick
            ProgramSaveSoon(); QuizPruefeGleich(d);
        }
        t.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Uebernehmen(); };
        MainWindow? w = null; string? dok = null, gemeldet = null; var fokus = false;
        void Melden() { Uebernehmen(); var now = t.Text ?? ""; if (now != stand) pruefe?.Invoke(now); }
        OffeneEingaben.Anmelden(t, zu => { try { Melden(); } catch { if (zu) gemeldet = t.Text ?? ""; throw; } }, () => t.Text = stand); // Speichern, Export, Schließen … fragen zentral nach
        if (pruefe is not null)
        {
            t.AttachedToVisualTree += (_, _) => { w = TopLevel.GetTopLevel(t) as MainWindow; dok = w?.ProgramActive(w.CurrentView)?.Id; };
            t.GotFocus += (_, _) => fokus = true;
            t.LostFocus += (_, _) => { fokus = false; if (!OffeneEingaben.FokusImMenue(t)) w?.EingabeVerlassen(t, Melden); };
            t.DetachedFromVisualTree += (_, _) => { var now = t.Text ?? ""; if (now != stand && now != gemeldet) w?.EingabeAbloesen(t, dok, fokus, Melden); };
        }
        t.AddHandler(KeyDownEvent, (_, e) => { if (e.KeyModifiers == KeyModifiers.Control && e.Key is Key.Z or Key.Y) _quizFokus = (d.Id, name); }, RoutingStrategies.Tunnel);
        return t;
    }

    DispatcherTimer? _quizPruefTakt; ProgramDocument? _quizPruefDoc;
    /// <summary>Prüfungsliste kurz nach dem letzten Zeichen nachführen – nur diese Liste, der Cursor bleibt im Feld.</summary>
    void QuizPruefeGleich(ProgramDocument d)
    {
        _quizPruefDoc = d;
        if (_quizPruefTakt is null) { _quizPruefTakt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) }; _quizPruefTakt.Tick += (_, _) => QuizPruefeJetzt(); }
        _quizPruefTakt.Stop(); _quizPruefTakt.Start();
    }
    internal void QuizPruefeJetzt()
    {
        _quizPruefTakt?.Stop(); if (_quizPruefDoc is not { } d || CurrentView != QuizKey || !ReferenceEquals(ProgramActive(QuizKey), d) || ActivePageRoot is not { } r) return;
        if (r.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(c => c.Name == "quiz-findings") is { } l) { l.Children.Clear(); foreach (var c in QuizBefundZeilen(d, QuizLesen(d))) l.Children.Add(c); }
    }

    /// <summary>Zahlenfeld: übernimmt nur Zahlen im erlaubten Bereich; alles andere wird gemeldet und bleibt zum Verbessern stehen.</summary>
    TextBox QuizZahl(ProgramDocument d, string name, double value, string hint, string label, double von, double bis, Action<JsonObject, double> set, double width = 70, Action? live = null, bool ganz = false)
    {
        double Lies(string v) => ganz ? FeldGanz(v, label, (int)von, (int)bis) : FeldZahl(v, label, von, bis);
        return QuizFeld(d, name, value.ToString("0.####", CultureInfo.GetCultureInfo("de-DE")), hint, label, v => { double n; try { n = Lies(v); } catch (ArgumentException) { return null; } return x => set(x, n); },
            _ => live?.Invoke(), width: width, max: 16, pruefe: v => Lies(v)).Also(t => t.HorizontalAlignment = HorizontalAlignment.Left);
    }

    static void QuizTextAufFarbe(TextBox t)
    {
        t.Background = Brushes.Transparent; t.Foreground = Brushes.White; t.BorderThickness = new Thickness(1); t.BorderBrush = Brushes.Transparent; t.CaretBrush = Brushes.White;
        foreach (var k in new[] { "TextControlBackground", "TextControlBackgroundPointerOver", "TextControlBackgroundFocused" }) t.Resources[k] = k.EndsWith("Focused", StringComparison.Ordinal) ? Brush.Parse("#40000000") : Brush.Parse("#1F000000");
        foreach (var k in new[] { "TextControlForeground", "TextControlForegroundPointerOver", "TextControlForegroundFocused" }) t.Resources[k] = Brushes.White;
        foreach (var k in new[] { "TextControlPlaceholderForeground", "TextControlPlaceholderForegroundPointerOver", "TextControlPlaceholderForegroundFocused" }) t.Resources[k] = Brush.Parse("#E6FFFFFF");
    }

    static Avalonia.Controls.Shapes.Path QuizForm(int i, double size, IBrush? farbe = null) => new()
    {
        Data = Geometry.Parse(QuizFormen.Zu(i).Pfad), Fill = farbe ?? Brushes.White, Width = size, Height = size, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center,
    };

    // ---------- Bilder ----------

    static readonly Dictionary<(int, int, int), Bitmap?> QuizBildSpeicher = [];
    /// <summary>Bild aus dem Quiz zum Anzeigen. Beschädigte oder übergroße Bilder ergeben <c>null</c> (die Fläche zeigt dann einen Hinweis).</summary>
    static Bitmap? QuizBildAnsicht(Quiz q, string? id, int breite)
    {
        if (q.BildDaten(id) is not { } daten) return null;
        var key = (daten.Length, daten.GetHashCode(), breite);
        if (QuizBildSpeicher.TryGetValue(key, out var b)) return b;
        try
        {
            var bytes = QuizBild.Bytes(daten);
            using (var c = SKCodec.Create(new MemoryStream(bytes))) if (c is null || (long)c.Info.Width * c.Info.Height > 8_000_000) return QuizBildSpeicher[key] = null;
            b = Bitmap.DecodeToWidth(new MemoryStream(bytes), breite);
        }
        catch (Exception e) when (e is InvalidDataException or ArgumentException or InvalidOperationException or NotSupportedException or IOException) { b = null; }
        if (QuizBildSpeicher.Count > 300) QuizBildSpeicher.Clear();
        return QuizBildSpeicher[key] = b;
    }

    /// <summary>Bilddatei verkleinern und als Adresse im Quiz ablegbar machen. Größe und Abmessungen werden vor dem Entpacken geprüft.</summary>
    internal static string QuizBildLesen(string file)
    {
        var info = new FileInfo(file); var name = Path.GetFileName(file);
        if (!info.Exists) throw new FileNotFoundException("Das Bild gibt es nicht mehr.", file);
        if (info.Length > 15 * 1024 * 1024) throw new InvalidDataException($"„{name}“ ist zu groß. Höchstens 15 MB.");
        var bytes = File.ReadAllBytes(file);
        using var codec = SKCodec.Create(new MemoryStream(bytes)) ?? throw new InvalidDataException($"„{name}“ ist kein lesbares Bild.");
        if (codec.Info.Width < 1 || codec.Info.Height < 1 || (long)codec.Info.Width * codec.Info.Height > 50_000_000) throw new InvalidDataException($"„{name}“ hat zu viele Bildpunkte. Verkleinere das Bild vorher (höchstens 50 Millionen).");
        using var roh = new SKBitmap(new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        if (codec.GetPixels(roh.Info, roh.GetPixels()) != SKCodecResult.Success) throw new InvalidDataException($"„{name}“ ist beschädigt.");
        for (var seite = QuizBild.MaxSeite; seite >= 200; seite = seite * 3 / 4)
        {
            var f = Math.Min(1.0, (double)seite / Math.Max(roh.Width, roh.Height)); int w = Math.Max(1, (int)(roh.Width * f)), h = Math.Max(1, (int)(roh.Height * f));
            var quer = codec.EncodedOrigin is SKEncodedOrigin.RightTop or SKEncodedOrigin.LeftBottom or SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightBottom;
            using var ziel = new SKBitmap(new SKImageInfo(quer ? h : w, quer ? w : h, SKColorType.Rgba8888, SKAlphaType.Premul));
            using (var c = new SKCanvas(ziel))
            {
                c.Clear(SKColors.Transparent);
                switch (codec.EncodedOrigin) // Handy-Fotos: Drehung aus der Datei übernehmen
                {
                    case SKEncodedOrigin.RightTop: c.Translate(h, 0); c.RotateDegrees(90); break;
                    case SKEncodedOrigin.BottomRight: c.Translate(w, h); c.RotateDegrees(180); break;
                    case SKEncodedOrigin.LeftBottom: c.Translate(0, w); c.RotateDegrees(270); break;
                    case SKEncodedOrigin.TopRight: c.Translate(w, 0); c.Scale(-1, 1); break;
                    case SKEncodedOrigin.BottomLeft: c.Translate(0, h); c.Scale(1, -1); break;
                    case SKEncodedOrigin.LeftTop: c.RotateDegrees(90); c.Scale(1, -1); break;
                    case SKEncodedOrigin.RightBottom: c.Translate(h, w); c.RotateDegrees(90); c.Scale(-1, 1); break;
                }
                using var img = SKImage.FromBitmap(roh); c.DrawImage(img, new SKRect(0, 0, w, h), new SKSamplingOptions(SKCubicResampler.Mitchell));
            }
            using var fertig = SKImage.FromBitmap(ziel); var deckend = codec.Info.AlphaType == SKAlphaType.Opaque;
            using var daten = fertig.Encode(deckend ? SKEncodedImageFormat.Jpeg : SKEncodedImageFormat.Png, 85);
            var url = $"data:image/{(deckend ? "jpeg" : "png")};base64," + Convert.ToBase64String(daten.AsSpan());
            if (QuizBild.Gueltig(url)) return url;
        }
        throw new InvalidDataException($"„{name}“ lässt sich nicht klein genug speichern. Nimm ein Foto ohne durchsichtige Stellen.");
    }

    /// <summary>Bild in eine Frage (<paramref name="antwort"/> &lt; 0) oder eine Antwort legen. Das Verkleinern läuft im Hintergrund; gemeint ist immer die Frage von eben, auch wenn inzwischen eine andere gewählt ist.</summary>
    internal async Task QuizBildSetzen(ProgramDocument d, string file, int antwort = -1)
    {
        var i = QuizSel(d); if (i < 0) { ProgramRun(QuizKey, () => throw new InvalidOperationException("Leg zuerst eine Frage an, dann kommt das Bild hinein.")); return; }
        var frage = QuizLesen(d).Fragen[i].Id; string? daten = null; Exception? fehler = null;
        try { daten = await Task.Run(() => QuizBildLesen(file)); }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or OutOfMemoryException) { fehler = e; }
        ProgramRun(QuizKey, () =>
        {
            if (fehler is not null) throw fehler is OutOfMemoryException ? new InvalidDataException("Das Bild ist zu groß für den Speicher.") : fehler;
            QuizChange(d, antwort < 0 ? "Bild zur Frage" : "Bild zur Antwort", q =>
            {
                var f = q.Fragen.FirstOrDefault(x => x.Id == frage) ?? throw new InvalidOperationException("Die Frage gibt es nicht mehr.");
                if (antwort >= f.Antworten.Count) throw new InvalidOperationException("Die Antwort gibt es nicht mehr.");
                var id = QuizBild.Ablegen(q, daten!);
                if (antwort < 0) f.Bild = id; else f.Antworten[antwort].Bild = id;
                QuizBild.Aufraeumen(q);
            });
            _progMsg[QuizKey] = antwort < 0 ? "Bild eingefügt. Rechts kannst du beschreiben, was darauf zu sehen ist." : "Bild bei der Antwort eingefügt.";
        });
    }

    async Task QuizBildWaehlen(ProgramDocument d, int antwort = -1)
    {
        if (await PickMediaFile("quiz-bild", "Bild auswählen", ["*.png", "*.jpg", "*.jpeg", "*.webp", "*.bmp", "*.gif"]) is { } f) await QuizBildSetzen(d, f, antwort);
    }

    // ---------- Aufbau ----------

    bool QuizRechtsOffen => !SimpleCollapsed(QuizKey) && !_settings.HiddenPanels.Contains(QuizKey + ":eigenschaften");

    Control QuizWorkspace(ProgramDocument d)
    {
        if (QuizLiveFlaeche(d) is { } live) return WorkSurface.Mark(EinstellungenRechts(live), QuizFlaechenArt);
        if (QuizPlaying(d) is { } play)
        {
            var host = new Border { Name = "quiz-play", Padding = new Thickness(20), CornerRadius = new CornerRadius(10), Background = QzFlaeche, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
            host.Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Border { Padding = new Thickness(0, 0, 12, 0), Child = QuizPlayView(QuizKey, d.Id, play, "quiz-play", () => Show(QuizKey), sp => _progMsg[QuizKey] = sp.NurUmfrage ? "Umfrage beendet." : $"Ergebnis: {sp.Prozent} % ({sp.Punkte:0.##} von {sp.Max:0.##} Punkten) – {(sp.Bestanden ? "bestanden" : "nicht bestanden")}.",
                () => QuizStopPlay(d)) } };
            return WorkSurface.Mark(EinstellungenRechts(host), QuizFlaechenArt);
        }
        var q = QuizLesen(d); var sel = QuizSel(d);
        var grid = new Grid { Name = "quiz-list", ColumnDefinitions = new ColumnDefinitions("204,10,*"), Background = Brushes.Transparent }; // durchgehend Ablagefläche
        var mini = new QuizMiniatur();
        grid.Children.Add(QuizLeiste(d, q, sel, mini));
        grid.Children.Add(Pos(QuizBuehne(d, q, sel, mini), 2));
        var bilder = BueroExt(".png", ".jpg", ".jpeg", ".webp", ".bmp", ".gif"); var fragen = BueroExt(".txt", ".gift", ".md", ".csv");
        BueroFileDrop(grid, QuizKey, f => bilder(f) || fragen(f), "ein Bild, Fragen (GIFT, Fragen-Text, CSV) oder einen Text für die KI (.txt, .md)", (dd, files) =>
        {
            foreach (var f in files.Where(fragen)) QuizImportFile(dd, f);
            if (files.FirstOrDefault(bilder) is { } b) { _progMsg[QuizKey] = "Das Bild wird eingefügt …"; _ = QuizBildSetzen(dd, b); }
        });
        grid.AddHandler(KeyDownEvent, (_, e) => // Bild auf/ab: blättern wie in einem Foliensatz, auch aus einem Textfeld heraus – vor dem Rollbereich, der die Tasten sonst schluckt
        {
            if (e.KeyModifiers != KeyModifiers.None || e.Key is not (Key.PageUp or Key.PageDown) || QuizSel(d) is var s && s < 0) return;
            var z = s + (e.Key == Key.PageUp ? -1 : 1); if (z < 0 || z >= QuizLesen(d).Fragen.Count) return;
            e.Handled = true; QuizWaehlen(d, z);
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        grid.AttachedToVisualTree += (_, _) =>
        {
            if (_quizFokus is not { } z || z.Doc != d.Id) return;
            _quizFokus = null;
            _ui.Post(() =>
            {
                if (TopLevel.GetTopLevel(grid) is not { } top || top.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == z.Name && c.IsEffectivelyVisible) is not { } c) return;
                c.Focus(); c.BringIntoView(); if (c is TextBox t) { t.CaretIndex = t.Text?.Length ?? 0; if (z.Name.Contains("-a-") || z.Name.Contains("-p-")) t.SelectAll(); }
            }, DispatcherPriority.Input);
        };
        return WorkSurface.Mark(EinstellungenRechts(grid), QuizFlaechenArt);
    }

    /// <summary>Im dunklen Trendo-Stil stellt die Programmhülle die Einstellungen nach links (Anordnung der Musikprogramme). Hier gehören sie nach rechts:
    /// links steht die Leiste des Programms. Getauscht werden nur die Spalten der Hülle, sobald die Fläche darin sitzt.</summary>
    static T EinstellungenRechts<T>(T flaeche) where T : Control
    {
        flaeche.AttachedToVisualTree += (_, _) =>
        {
            for (Control? c = flaeche; c is not null; c = c.GetVisualParent() as Control)
            {
                if (c.GetVisualParent() is not Grid g || g.Children.FirstOrDefault(x => x.Name == "prog-properties") is not { } rechts) continue;
                if (Grid.GetColumn(rechts) != 0 || g.ColumnDefinitions.Count != 3) return;
                (g.ColumnDefinitions[0].Width, g.ColumnDefinitions[2].Width) = (g.ColumnDefinitions[2].Width, g.ColumnDefinitions[0].Width);
                Grid.SetColumn(c, 0); Grid.SetColumn(rechts, 2); return;
            }
        };
        return flaeche;
    }
    const string QuizFlaechenArt = "Quiz-Bühne mit Fragenleiste (wie in einem Quiz-Editor)";

    void QuizWaehlen(ProgramDocument d, int i) { d.Data["sel"] = i; _quizFokus = (d.Id, $"quiz-q-{i}"); Show(QuizKey); }

    /// <summary>Verweise in die Miniatur der gewählten Frage – so läuft sie beim Tippen mit, ohne die Seite neu zu zeichnen.</summary>
    sealed class QuizMiniatur { public TextBlock? Text; public readonly Dictionary<int, TextBlock> Antworten = []; }

    // ---------- links: Fragen als Miniaturen ----------

    Control QuizLeiste(ProgramDocument d, Quiz q, int sel, QuizMiniatur mini)
    {
        var list = new StackPanel { Name = "quiz-leiste", Spacing = 8, Margin = new Thickness(2, 2, 12, 8) };
        var fehler = QuizKit.Pruefen(q).Where(f => f.Fehler).GroupBy(f => f.Feld).ToDictionary(g => g.Key, g => string.Join("\n", g.Select(x => x.Text)));
        for (var i = 0; i < Math.Min(q.Fragen.Count, QuizKit.MaxFragen); i++) list.Children.Add(QuizMini(d, q, i, i == sel, fehler.GetValueOrDefault($"Frage {i + 1}"), mini));
        if (q.Fragen.Count > QuizKit.MaxFragen) list.Children.Add(new TextBlock { Name = "quiz-leiste-rest", Text = $"Weitere {q.Fragen.Count - QuizKit.MaxFragen} Fragen sind hier nicht zu sehen. Teile das Quiz auf.", TextWrapping = TextWrapping.Wrap, Foreground = QzWarn, FontSize = 12 });
        if (q.Fragen.Count == 0) list.Children.Add(P("Hier erscheinen deine Fragen. Du kannst sie ziehen, kopieren und löschen.", Muted, 12));
        var linie = new Border { Name = "quiz-zieh-linie", Height = 3, Background = QzGold, CornerRadius = new CornerRadius(2), IsVisible = false, VerticalAlignment = VerticalAlignment.Top, IsHitTestVisible = false, Margin = new Thickness(2, 0, 12, 0) };
        var roll = new ScrollViewer { Name = "quiz-leiste-roll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new Panel { Children = { list, linie } } };
        roll.Offset = new Vector(0, _quizRolle.GetValueOrDefault(d.Id));
        roll.ScrollChanged += (_, _) => { if (roll.IsAttachedToVisualTree()) _quizRolle[d.Id] = roll.Offset.Y; };
        new QuizZiehen(list, linie, roll, (von, nach) => ProgramRun(QuizKey, () => QuizSchieben(d, von, nach)), i => { if (i != QuizSel(d)) QuizWaehlen(d, i); });
        roll.AttachedToVisualTree += (_, _) => _ui.Post(() => { if (sel >= 0 && sel < list.Children.Count) list.Children[sel].BringIntoView(); }, DispatcherPriority.Background);

        var kopf = new TextBlock { Name = "quiz-head", Text = q.Fragen.Count == 1 ? "1 Frage" : $"{q.Fragen.Count} Fragen", Foreground = Muted, FontSize = 12, Margin = new Thickness(4, 0, 0, 6) };
        ToolTip.SetTip(kopf, $"{q.MaxPunkte:0.##} Punkte, {(q.Sekunden > 0 ? $"{q.Sekunden} s je Frage" : "ohne Zeitlimit")}, bestanden ab {q.Bestehen} %");
        var neu = new Button { Name = "quiz-neu", Content = "＋ Frage einfügen", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(2, 8, 12, 0), Padding = new Thickness(10, 8), Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
        var arten = new StackPanel { Name = "quiz-add-row", Spacing = 2, Width = 250 };
        var fl = new Flyout { Content = arten, Placement = PlacementMode.TopEdgeAlignedLeft };
        foreach (var (id, name, hint) in QuizKit.Typen)
        {
            var b = new Button { Name = "quiz-add-" + id + "-end", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 6), Background = Brushes.Transparent, BorderThickness = new Thickness(0),
                Content = new StackPanel { Children = { new TextBlock { Text = name, Foreground = Text, FontSize = 13 }, new TextBlock { Text = hint, Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap } } } };
            AutomationProperties.SetName(b, name + " einfügen");
            b.Click += (_, _) => { fl.Hide(); ProgramRun(QuizKey, () => { QuizAdd(d, id); _quizFokus = (d.Id, $"quiz-q-{QuizSel(d)}-text"); }); };
            arten.Children.Add(b);
        }
        neu.Flyout = fl;
        var dock = new DockPanel();
        dock.Children.Add(kopf.Also(c => DockPanel.SetDock(c, Avalonia.Controls.Dock.Top)));
        dock.Children.Add(neu.Also(c => DockPanel.SetDock(c, Avalonia.Controls.Dock.Bottom)));
        dock.Children.Add(roll);
        return dock;
    }

    Control QuizMini(ProgramDocument d, Quiz q, int i, bool on, string? fehler, QuizMiniatur mini)
    {
        var f = q.Fragen[i]; var n = $"quiz-q-{i}";
        var kopf = new DockPanel { Margin = new Thickness(1, 0, 0, 4) };
        if (fehler is not null)
        {
            var w = new TextBlock { Name = n + "-fehler", Text = "!", FontSize = 13, FontWeight = FontWeight.Bold, Foreground = QzFehler, Margin = new Thickness(6, 0, 2, 0) };
            ToolTip.SetTip(w, fehler); AutomationProperties.SetName(w, "Fehlt noch: " + fehler); DockPanel.SetDock(w, Avalonia.Controls.Dock.Right); kopf.Children.Add(w);
        }
        kopf.Children.Add(new TextBlock { Text = $"{i + 1}  {QuizKit.TypName(f.Typ)}", FontSize = 11.5, Foreground = on ? Text : Muted, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis });
        var bild = new StackPanel { Spacing = 4 };
        var titel = new TextBlock { Text = QuizMiniText(f), FontSize = 10, Foreground = Text, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis, MinHeight = 26 };
        if (on) mini.Text = titel;
        bild.Children.Add(titel);
        if (f.Bild is not null) bild.Children.Add(QuizBildAnsicht(q, f.Bild, 160) is { } bm ? new Image { Source = bm, Height = 34, Stretch = Stretch.Uniform } : new TextBlock { Text = "Bild fehlt", FontSize = 9.5, Foreground = QzFehler, HorizontalAlignment = HorizontalAlignment.Center });
        if (f.Typ is "zuordnen") foreach (var p in f.Paare.Take(2)) bild.Children.Add(new Border { Height = 10, CornerRadius = new CornerRadius(3), BorderBrush = QzLinie, BorderThickness = new Thickness(1) });
        else if (f.Typ is "schieber") bild.Children.Add(new Border { Height = 4, Margin = new Thickness(10, 8), CornerRadius = new CornerRadius(2), Background = QzGold });
        else if (f.Typ != "luecke")
        {
            var tiles = new UniformGrid { Columns = f.Typ == "reihenfolge" ? 1 : 2 };
            for (var k = 0; k < Math.Min(f.Antworten.Count, f.Typ == "reihenfolge" ? 3 : 4); k++)
            {
                var txt = new TextBlock { Text = QuizKit.AntwortName(f, k), FontSize = 8.5, Foreground = Brushes.White, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
                if (on) mini.Antworten[k] = txt;
                tiles.Children.Add(new Border { Margin = new Thickness(1), Height = 14, Padding = new Thickness(3, 0), CornerRadius = new CornerRadius(3), Background = Brush.Parse(QuizFormen.Zu(k).Farbe),
                    Child = new DockPanel { Children = { QuizForm(k, 7).Also(x => x.Margin = new Thickness(0, 0, 3, 0)), txt } } });
            }
            bild.Children.Add(tiles);
        }
        var inhalt = new StackPanel { Children = { kopf, new Border { Padding = new Thickness(7, 6), MinHeight = 64, CornerRadius = new CornerRadius(6), Background = Brush.Parse(C("#141110", "#F6F3EC")), Child = bild } } };
        if (on)
        {
            var werk = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 5, 0, 0), Children = {
                QuizKnopf(n + "-up", "↑", "Nach oben", () => QuizMove(d, -1), i > 0), QuizKnopf(n + "-down", "↓", "Nach unten", () => QuizMove(d, 1), i < q.Fragen.Count - 1),
                QuizKnopf(n + "-dup", "⧉", "Kopieren", () => QuizDuplicate(d)), QuizKnopf(n + "-del", "✕", "Frage löschen", () => QuizDelete(d, i)) } };
            inhalt.Children.Add(werk);
        }
        var karte = new Border { Name = n, Padding = new Thickness(8, 6), CornerRadius = new CornerRadius(9), Child = inhalt, Focusable = true, Background = on ? Brush.Parse(C("#2A2318", "#F3E9C9")) : Brushes.Transparent,
            BorderBrush = on ? QzGold : QzLinie, BorderThickness = new Thickness(on ? 2 : 1), ContextMenu = QuizMenu(d, i, q.Fragen.Count), Cursor = new Cursor(StandardCursorType.Hand) };
        AutomationProperties.SetName(karte, $"Frage {i + 1}, {QuizKit.TypName(f.Typ)}: {QuizMiniText(f)}");
        karte.GotFocus += (_, _) => karte.BorderBrush = Text; karte.LostFocus += (_, _) => karte.BorderBrush = on ? QzGold : QzLinie;
        karte.KeyDown += (_, e) =>
        {
            if (!ReferenceEquals(e.Source, karte)) return;
            var anz = QuizLesen(d).Fragen.Count; var s = QuizSel(d);
            void Fokus(Action a) { e.Handled = true; ProgramRun(QuizKey, () => { a(); _quizFokus = (d.Id, $"quiz-q-{Math.Max(0, QuizSel(d))}"); }); }
            switch (e.Key)
            {
                case Key.Up when e.KeyModifiers is KeyModifiers.Alt or KeyModifiers.Control: Fokus(() => { d.Data["sel"] = i; QuizMove(d, -1); }); break;
                case Key.Down when e.KeyModifiers is KeyModifiers.Alt or KeyModifiers.Control: Fokus(() => { d.Data["sel"] = i; QuizMove(d, 1); }); break;
                case Key.Up when i > 0: e.Handled = true; QuizWaehlen(d, i - 1); break;
                case Key.Down when i < anz - 1: e.Handled = true; QuizWaehlen(d, i + 1); break;
                case Key.Delete: Fokus(() => QuizDelete(d, i)); break;
                case Key.Enter or Key.Space: e.Handled = true; d.Data["sel"] = i; _quizFokus = (d.Id, n + "-text"); Show(QuizKey); break;
            }
        };
        return karte;
    }
    static string QuizMiniText(QuizFrage f) => (f.Typ == "luecke" ? QuizKit.LueckenText(f.Text, "___") : f.Text) is { Length: > 0 } t ? t.Length > 120 ? t[..120] + "…" : t : "Frage fehlt";

    Button QuizKnopf(string name, string zeichen, string tip, Action go, bool an = true)
    {
        var b = new Button { Name = name, Content = zeichen, Width = 30, Height = 28, Padding = new Thickness(0), Margin = new Thickness(2, 0, 0, 0), FontSize = 13, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1), IsEnabled = an };
        ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, tip); b.Click += (_, _) => ProgramRun(QuizKey, go); return b;
    }

    /// <summary>Frage an eine andere Stelle ziehen. <paramref name="nach"/> ist die Lücke, in die sie fällt (0 = ganz oben).</summary>
    public void QuizSchieben(ProgramDocument d, int von, int nach)
    {
        var n = QuizLesen(d).Fragen.Count; if (von < 0 || von >= n) return;
        var ziel = Math.Clamp(nach > von ? nach - 1 : nach, 0, n - 1); d.Data["sel"] = ziel; if (ziel == von) return;
        QuizChange(d, "Frage verschoben", q => { var f = q.Fragen[von]; q.Fragen.RemoveAt(von); q.Fragen.Insert(ziel, f); });
        d.Data["sel"] = ziel; _progMsg[QuizKey] = $"Frage {von + 1} steht jetzt an Stelle {ziel + 1}.";
    }

    /// <summary>Kleines Sortieren per Ziehen für die Fragenleiste: ab 4 Punkten Bewegung wird gezogen, eine goldene Linie zeigt die Stelle, Esc bricht ab. Ohne Bewegung ist es ein Klick.</summary>
    sealed class QuizZiehen
    {
        public QuizZiehen(StackPanel list, Border linie, ScrollViewer roll, Action<int, int> fertig, Action<int> klick)
        {
            var von = -1; var ziel = -1; var zieht = false; Point start = default;
            int Treffer(object? s) { for (var v = s as Visual; v is not null && !ReferenceEquals(v, list); v = v.GetVisualParent()) { if (v is Button or TextBox) return -1; if (v is Control c && list.Children.IndexOf(c) is var i and >= 0 && c.Name is not null) return i; } return -1; }
            void Ende() { zieht = false; von = -1; linie.IsVisible = false; foreach (var c in list.Children) c.Opacity = 1; }
            list.AddHandler(PointerPressedEvent, (_, e) => { if (!e.GetCurrentPoint(list).Properties.IsLeftButtonPressed) return; von = Treffer(e.Source); ziel = von; start = e.GetPosition(list); if (von >= 0) { list.Children[von].Focus(); e.Pointer.Capture(list); } }, RoutingStrategies.Bubble, true);
            list.PointerMoved += (_, e) =>
            {
                if (von < 0) return; var p = e.GetPosition(list);
                if (!zieht && Math.Abs(p.Y - start.Y) < 4) return;
                zieht = true; list.Children[von].Opacity = 0.5; ziel = list.Children.Count;
                for (var i = 0; i < list.Children.Count; i++) if (p.Y < list.Children[i].Bounds.Center.Y) { ziel = i; break; }
                linie.IsVisible = true; linie.Margin = new Thickness(2, list.Margin.Top + (ziel < list.Children.Count ? list.Children[ziel].Bounds.Top - 5 : list.Children[^1].Bounds.Bottom + 2), 12, 0);
                var y = e.GetPosition(roll).Y; if (y < 24) roll.Offset = roll.Offset.WithY(Math.Max(0, roll.Offset.Y - 14)); else if (y > roll.Bounds.Height - 24) roll.Offset = roll.Offset.WithY(roll.Offset.Y + 14);
            };
            list.PointerReleased += (_, e) =>
            {
                if (von < 0) return; var (v, z, gezogen) = (von, ziel, zieht); e.Pointer.Capture(null); Ende();
                if (gezogen) fertig(v, z); else klick(v);
            };
            list.PointerCaptureLost += (_, _) => Ende();
            list.AddHandler(KeyDownEvent, (_, e) => { if (zieht && e.Key == Key.Escape) { e.Handled = true; Ende(); } }, RoutingStrategies.Tunnel);
        }
    }

    // ---------- Mitte: die Frage wie im Spiel ----------

    Control QuizBuehne(ProgramDocument d, Quiz q, int sel, QuizMiniatur mini)
    {
        var rahmen = new Border { Name = "quiz-buehne", CornerRadius = new CornerRadius(10), Background = QzFlaeche, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
        if (sel < 0)
        {
            rahmen.Child = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Spacing = 8, MaxWidth = 460, Margin = new Thickness(24), Children = {
                H("Noch keine Frage", 18).Also(h => h.HorizontalAlignment = HorizontalAlignment.Center), P("Hier steht später deine Frage so, wie sie im Spiel aussieht. Du schreibst direkt hinein.", Muted, 13).Also(p => p.TextAlignment = TextAlignment.Center) } };
            return rahmen;
        }
        var f = q.Fragen[sel]; var n = $"quiz-q-{sel}"; var i = sel;
        void Set(string label, Action<QuizFrage> a) => QuizChange(d, label, x => { if (i < x.Fragen.Count) a(x.Fragen[i]); });
        Action<JsonObject> Feld(string key, JsonNode? v) => x => { if (QuizKnoten(x, i) is { } o) o[key] = v?.DeepClone(); };
        var sp = new StackPanel { Spacing = 14, Margin = new Thickness(24, 18), MaxWidth = 1040 };
        if (!QuizRechtsOffen)
            sp.Children.Add(new WrapPanel { Name = "quiz-kurzleiste", HorizontalAlignment = HorizontalAlignment.Center, Children = {
                BueroLabeled("Art der Frage", QuizTypWahl(d, f, i)).Also(c => c.Margin = new Thickness(0, 0, 12, 0)), BueroLabeled("Zeit", QuizZeitWahl(d, q, f, i)).Also(c => c.Margin = new Thickness(0, 0, 12, 0)), f.Typ == "umfrage" ? new Panel() : BueroLabeled("Punkte", QuizPunkteFeld(d, f, i)) } });

        // Frage
        var gaps = f.Typ == "luecke" ? new TextBlock { Name = n + "-gaps", FontSize = 12.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center } : null;
        void Luecken(string t)
        {
            if (gaps is null) return; var g = QuizKit.Luecken(t);
            gaps.Text = g.Count == 0 ? "Noch keine Lücke. Markiere ein Wort und klick auf „Wort zur Lücke machen“." : $"Im Spiel: {QuizKit.LueckenText(t)}   Gesucht: {string.Join(", ", g.Select(x => string.Join(" oder ", x)))}";
            gaps.Foreground = g.Count == 0 ? QzWarn : Muted;
        }
        static double Groesse(string t) => t.Length < 70 ? 26 : t.Length < 160 ? 20 : 15;
        TextBox text = null!;
        text = QuizFeld(d, n + "-text", f.Text, f.Typ == "luecke" ? "Satz schreiben, das gesuchte Wort in [eckige Klammern]" : "Frage hier eintippen", "Fragetext", v => Feld("text", v),
            v => { if (mini.Text is { } m) m.Text = QuizMiniText(new QuizFrage { Typ = f.Typ, Text = v }); text.FontSize = Groesse(v); Luecken(v); }, true); text.AcceptsReturn = f.Typ == "luecke";
        text.FontSize = Groesse(f.Text); text.FontWeight = FontWeight.SemiBold; text.TextAlignment = TextAlignment.Center; text.Foreground = Text; text.Padding = new Thickness(14, 10); text.MinHeight = 60; text.MaxHeight = 260; text.VerticalContentAlignment = VerticalAlignment.Center;
        text.Background = Brush.Parse(C("#14100C", "#F6F3EC"));
        sp.Children.Add(text);
        if (gaps is not null)
        {
            Luecken(f.Text);
            var zu = WkBtn(n + "-luecke", "Wort zur Lücke machen", QuizKey, () =>
            {
                var t = text.Text ?? ""; int a = Math.Min(text.SelectionStart, text.SelectionEnd), b = Math.Max(text.SelectionStart, text.SelectionEnd);
                while (a < b && char.IsWhiteSpace(t[a])) a++; while (b > a && char.IsWhiteSpace(t[b - 1])) b--;
                if (a == b) throw new InvalidOperationException("Markiere zuerst das Wort, das gesucht werden soll.");
                if (t[a..b].IndexOfAny(['[', ']']) >= 0) throw new InvalidOperationException("Hier ist schon eine Lücke.");
                text.Text = t[..a] + "[" + t[a..b] + "]" + t[b..];
            }, "Das markierte Wort muss im Spiel eingetippt werden");
            zu.HorizontalAlignment = HorizontalAlignment.Center; zu.Foreground = Text; zu.Focusable = false; // die Markierung im Text bleibt beim Klick stehen
            sp.Children.Add(new StackPanel { Spacing = 6, Children = { zu, gaps } });
        }

        // Bild
        if (f.Bild is null)
        {
            var dazu = new Button { Name = n + "-bild", Content = "Bild einfügen oder hierher ziehen", HorizontalAlignment = HorizontalAlignment.Center, Padding = new Thickness(18, 9), Background = Brushes.Transparent, Foreground = Muted, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
            dazu.Click += (_, _) => _ = QuizBildWaehlen(d); sp.Children.Add(dazu);
        }
        else
        {
            var bm = QuizBildAnsicht(q, f.Bild, 900);
            Control zeigt = bm is null ? new Border { Name = n + "-bild-kaputt", Padding = new Thickness(20), BorderBrush = QzFehler, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Child = P("Dieses Bild ist beschädigt. Füge es neu ein.", QzFehler, 13) }
                : new Image { Name = n + "-bild-ansicht", Source = bm, MaxHeight = 260, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
            AutomationProperties.SetName(zeigt, f.BildText is { Length: > 0 } bt ? bt : "Bild zur Frage");
            sp.Children.Add(new StackPanel { Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center, Children = { zeigt, new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = {
                QuizWort(n + "-bild-neu", "Bild ersetzen", () => _ = QuizBildWaehlen(d)), QuizWort(n + "-bild-weg", "Bild entfernen", () => ProgramRun(QuizKey, () => QuizChange(d, "Bild entfernt", x => { x.Fragen[i].Bild = null; x.Fragen[i].BildText = null; QuizBild.Aufraeumen(x); }))) } } } });
        }

        // Antworten
        switch (f.Typ)
        {
            case "auswahl" or "mehrfach" or "umfrage" or "reihenfolge": sp.Children.Add(QuizAntworten(d, q, f, i, mini)); break;
            case "wahrfalsch":
            {
                var wahr = f.Antworten.FirstOrDefault(a => a.Text == "Wahr")?.Richtig ?? true;
                var row = new UniformGrid { Columns = 2 };
                foreach (var (id, label, val, k) in new[] { ("wahr", "Wahr", true, 0), ("falsch", "Falsch", false, 1) })
                {
                    var ok = wahr == val;
                    var b = new Button { Name = $"{n}-{id}", Margin = new Thickness(5), Padding = new Thickness(16, 20), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Background = Brush.Parse(QuizFormen.Zu(k).Farbe), Foreground = Brushes.White, BorderBrush = ok ? Text : Brushes.Transparent, BorderThickness = new Thickness(2),
                        Content = new DockPanel { Children = { QuizForm(k, 22).Also(x => x.Margin = new Thickness(0, 0, 12, 0)), QuizHaken(ok).Also(x => DockPanel.SetDock(x, Avalonia.Controls.Dock.Right)), new TextBlock { Text = label, FontSize = 18, FontWeight = FontWeight.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center } } } };
                    AutomationProperties.SetName(b, label + (ok ? ", richtige Antwort" : ", als richtig markieren")); ToolTip.SetTip(b, ok ? "Das ist die richtige Antwort" : "Als richtig markieren");
                    b.Click += (_, _) => ProgramRun(QuizKey, () => Set("Wahr/Falsch", x => x.Antworten = QuizKit.WahrFalsch(val))); row.Children.Add(b);
                }
                sp.Children.Add(row); break;
            }
            case "zuordnen":
            {
                var list = new StackPanel { Spacing = 8 };
                for (var k = 0; k < Math.Min(f.Paare.Count, QuizKit.MaxAntworten); k++)
                {
                    var kk = k; var pr = f.Paare[k];
                    Action<JsonObject> Paar(string key, string v) => x => { if (QuizKnoten(x, i)?["paare"] is JsonArray a && kk < a.Count) a[kk]![key] = v; };
                    Border Seite(TextBox t) { QuizTextAufFarbe(t); t.FontSize = 16; t.Padding = new Thickness(8, 8); return new Border { Background = Brush.Parse(QuizFormen.Zu(kk).Farbe), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 6), Child = new DockPanel { Children = { QuizForm(kk, 18).Also(x => x.Margin = new Thickness(4, 0, 6, 0)), t } } }; }
                    list.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,34,*,Auto"), Children = {
                        Seite(QuizFeld(d, $"{n}-p-{k}-l", pr.Links, "Begriff", "Begriff", v => Paar("links", v), max: 400)),
                        Pos(new TextBlock { Text = "→", FontSize = 18, Foreground = QzGold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }, 1),
                        Pos(Seite(QuizFeld(d, $"{n}-p-{k}-r", pr.Rechts, "Gehört dazu", "Zuordnung", v => Paar("rechts", v), max: 400)), 2),
                        Pos(QuizKnopf($"{n}-p-{k}-del", "✕", "Paar löschen", () => Set("Paar gelöscht", x => { if (x.Paare.Count > 2) x.Paare.RemoveAt(kk); else throw new InvalidOperationException("Es braucht mindestens zwei Paare."); })).Also(x => x.VerticalAlignment = VerticalAlignment.Center), 3) } });
                }
                list.Children.Add(QuizWort(n + "-p-add", "＋ Paar", () => ProgramRun(QuizKey, () => { Set("Paar", x => { if (x.Paare.Count >= 12) throw new InvalidOperationException("Höchstens 12 Paare je Frage."); x.Paare.Add(new QuizPaar { Links = "Begriff", Rechts = $"Bedeutung {x.Paare.Count + 1}" }); }); _quizFokus = (d.Id, $"{n}-p-{f.Paare.Count}-l"); })));
                sp.Children.Add(list); break;
            }
            case "schieber": sp.Children.Add(QuizSchieberFeld(d, f, i)); break;
        }
        sp.Children.Add(BueroLabeled("Erklärung, die nach der Antwort erscheint (freiwillig)", QuizFeld(d, n + "-erkl", f.Erklaerung, "Warum ist das richtig?", "Erklärung", v => Feld("erklaerung", v), multi: true).Also(t => t.MinHeight = 44)));
        if (q.Fragen.Count > 0 && d.Text("quelle").Length > 0 && !QuizRechtsOffen)
            sp.Children.Add(new TextBlock { Name = "quiz-source-note", Text = $"Text für die KI ist geladen ({d.Text("quelle").Length} Zeichen). Schreib zum Beispiel „Mach 5 Fragen aus dem Text“ in die Auftragszeile.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        rahmen.Child = new ScrollViewer { Name = "quiz-buehne-roll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp };
        return rahmen;
    }

    Button QuizWort(string name, string label, Action go)
    {
        var b = new Button { Name = name, Content = label, Padding = new Thickness(12, 6), Margin = new Thickness(0, 0, 6, 0), FontSize = 12.5, Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
        b.Click += (_, _) => go(); return b;
    }

    /// <summary>Haken im Kreis: gefüllt = richtige Antwort. Form und Füllung unterscheiden, nicht nur die Farbe.</summary>
    static Border QuizHaken(bool ok) => new()
    {
        Width = 30, Height = 30, CornerRadius = new CornerRadius(15), BorderBrush = Brushes.White, BorderThickness = new Thickness(2), Background = ok ? Brushes.White : Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center,
        Child = ok ? new TextBlock { Text = "✓", FontSize = 17, FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#14532D"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } : null,
    };

    /// <summary>Antwortflächen: Form und Farbe wie im Spiel, Text direkt darin, Haken markiert die richtige. „Reihenfolge“ steht untereinander in der richtigen Folge.</summary>
    Control QuizAntworten(ProgramDocument d, Quiz q, QuizFrage f, int i, QuizMiniatur mini)
    {
        var n = $"quiz-q-{i}"; var folge = f.Typ == "reihenfolge"; var wahl = f.Typ is "auswahl" or "mehrfach";
        void Set(string label, Action<QuizFrage> a) => QuizChange(d, label, x => { if (i < x.Fragen.Count) a(x.Fragen[i]); });
        var grid = new UniformGrid { Name = n + "-antworten", Columns = folge ? 1 : 2 };
        for (var k = 0; k < Math.Min(f.Antworten.Count, QuizKit.MaxAntworten); k++)
        {
            var kk = k; var a = f.Antworten[k];
            var t = QuizFeld(d, $"{n}-a-{k}", a.Text, $"Antwort {k + 1}", "Antwort", v => x => { if (QuizKnoten(x, i)?["antworten"] is JsonArray ar && kk < ar.Count) ar[kk]!["text"] = v; }, v => { if (mini.Antworten.GetValueOrDefault(kk) is { } m) m.Text = v; }, true, max: 1000);
            QuizTextAufFarbe(t); t.AcceptsReturn = false; t.FontSize = 16; t.FontWeight = FontWeight.SemiBold; t.Padding = new Thickness(8, 8); t.VerticalContentAlignment = VerticalAlignment.Center; t.VerticalAlignment = VerticalAlignment.Center; t.MaxHeight = 150;
            var zeile = new DockPanel();
            zeile.Children.Add(folge ? new TextBlock { Text = $"{k + 1}", Width = 24, FontSize = 18, FontWeight = FontWeight.Bold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center }
                : QuizForm(k, 22).Also(x => x.Margin = new Thickness(4, 0, 8, 0)));
            Button Auf(string name, string zeichen, string tip, Action go, bool an = true)
            {
                var b = new Button { Name = name, Content = zeichen, Width = 28, Height = 28, Padding = new Thickness(0), FontSize = 13, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Background = Brushes.Transparent, Foreground = Brushes.White, BorderThickness = new Thickness(0), IsEnabled = an, VerticalAlignment = VerticalAlignment.Center };
                foreach (var r in new[] { "ButtonForegroundPointerOver", "ButtonForegroundPressed" }) b.Resources[r] = Brushes.White;
                ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, $"{tip}, Antwort {kk + 1}"); b.Click += (_, _) => go(); DockPanel.SetDock(b, Avalonia.Controls.Dock.Right); return b;
            }
            if (wahl)
            {
                var ok = new Button { Name = $"{n}-a-{k}-ok", Content = QuizHaken(a.Richtig), Padding = new Thickness(3), Background = Brushes.Transparent, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Center };
                ToolTip.SetTip(ok, a.Richtig ? "Richtige Antwort" : "Als richtig markieren"); AutomationProperties.SetName(ok, $"Antwort {k + 1}: " + (a.Richtig ? "richtig" : "als richtig markieren"));
                ok.SetValue(SimpleWords.KeepProperty, true); // der Haken spricht für sich, der Hinweis steht darunter
                ok.Click += (_, _) => ProgramRun(QuizKey, () => { Set("Richtige Antwort", x => { if (x.Typ == "auswahl") for (var j = 0; j < x.Antworten.Count; j++) x.Antworten[j].Richtig = j == kk; else x.Antworten[kk].Richtig = !x.Antworten[kk].Richtig; }); _quizFokus = (d.Id, $"{n}-a-{kk}-ok"); });
                DockPanel.SetDock(ok, Avalonia.Controls.Dock.Right); zeile.Children.Add(ok);
            }
            zeile.Children.Add(Auf($"{n}-a-{k}-del", "✕", "Löschen", () => ProgramRun(QuizKey, () => Set("Antwort gelöscht", x => { if (x.Antworten.Count > 2) x.Antworten.RemoveAt(kk); else throw new InvalidOperationException("Es braucht mindestens zwei Antworten."); }))));
            if (folge)
            {
                void Tausch(int j) => ProgramRun(QuizKey, () => { Set("Reihenfolge geändert", x => (x.Antworten[kk], x.Antworten[j]) = (x.Antworten[j], x.Antworten[kk])); _quizFokus = (d.Id, $"{n}-a-{j}-{(j < kk ? "auf" : "ab")}"); });
                zeile.Children.Add(Auf($"{n}-a-{k}-ab", "↓", "Weiter nach unten", () => Tausch(kk + 1), k < f.Antworten.Count - 1)); zeile.Children.Add(Auf($"{n}-a-{k}-auf", "↑", "Weiter nach oben", () => Tausch(kk - 1), k > 0));
            }
            else if (a.Bild is null) zeile.Children.Add(Auf($"{n}-a-{k}-bild", "▣", "Bild einfügen", () => _ = QuizBildWaehlen(d, kk)));
            zeile.Children.Add(t);
            Control inhalt = zeile;
            if (a.Bild is not null)
            {
                Control b = QuizBildAnsicht(q, a.Bild, 500) is { } bm ? new Image { Name = $"{n}-a-{k}-bild-ansicht", Source = bm, Height = 110, Stretch = Stretch.Uniform } : P("Bild beschädigt – bitte neu einfügen.", Brushes.White, 12);
                var weg = Auf($"{n}-a-{k}-bild-weg", "✕", "Bild entfernen", () => ProgramRun(QuizKey, () => QuizChange(d, "Bild entfernt", x => { x.Fragen[i].Antworten[kk].Bild = null; QuizBild.Aufraeumen(x); }))); weg.HorizontalAlignment = HorizontalAlignment.Right; weg.VerticalAlignment = VerticalAlignment.Top; weg.Background = Brush.Parse("#B0000000");
                inhalt = new StackPanel { Spacing = 6, Children = { new Panel { Children = { b, weg } }, zeile } };
            }
            grid.Children.Add(new Border { Name = $"{n}-a-{k}-flaeche", Margin = new Thickness(5), Padding = new Thickness(10, 10), MinHeight = folge ? 52 : 78, CornerRadius = new CornerRadius(8), Background = Brush.Parse(QuizFormen.Zu(k).Farbe), Child = inhalt });
        }
        var unten = new WrapPanel { Margin = new Thickness(5, 0) };
        unten.Children.Add(QuizWort(n + "-a-add", folge ? "＋ Eintrag" : "＋ Antwort", () => ProgramRun(QuizKey, () => { Set("Antwort", x => { if (x.Antworten.Count >= 10) throw new InvalidOperationException("Höchstens 10 Antworten je Frage."); x.Antworten.Add(new QuizAntwort { Text = "Neue Antwort" }); }); _quizFokus = (d.Id, $"{n}-a-{f.Antworten.Count}"); })));
        unten.Children.Add(new TextBlock { Text = f.Typ switch { "reihenfolge" => "So ist es richtig. Im Spiel wird gemischt.", "umfrage" => "Eine Umfrage hat keine richtige Antwort und keine Punkte.", "mehrfach" => "Hake alle richtigen Antworten ab.", _ => "Hake die richtige Antwort ab." }, Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0) });
        return new StackPanel { Spacing = 8, Children = { grid, unten } };
    }

    /// <summary>Schieberegler wie im Spiel: Der Regler stellt die richtige Zahl ein, die Felder darunter Bereich, Schritt, Spielraum und Einheit.</summary>
    Control QuizSchieberFeld(ProgramDocument d, QuizFrage f, int i)
    {
        var n = $"quiz-q-{i}"; var s = f.Schieber ?? new();
        static JsonObject Knoten(JsonObject x, int i) { var o = QuizKnoten(x, i) ?? []; if (o["schieber"] is not JsonObject sr) o["schieber"] = sr = System.Text.Json.JsonSerializer.SerializeToNode(new QuizSchieber(), new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase })!.AsObject(); return sr; }
        var gross = new TextBlock { Name = n + "-s-wert", FontSize = 34, FontWeight = FontWeight.SemiBold, Foreground = QzGold, HorizontalAlignment = HorizontalAlignment.Center };
        var links = new TextBlock { Foreground = Muted, FontSize = 12 }; var rechts = new TextBlock { Foreground = Muted, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Right };
        var regler = new Slider { Name = n + "-s-regler" }; AutomationProperties.SetName(regler, "Richtige Zahl"); var still = false;
        var warn = new TextBlock { Name = n + "-s-warn", Foreground = QzWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center };
        TextBox ziel = null!;
        void Zeigen()
        {
            var fr = QuizOf(d).Fragen.ElementAtOrDefault(i); if (fr?.Schieber is not { } x) return; still = true;
            if (x.Bis > x.Von) { regler.Minimum = x.Von; regler.Maximum = x.Bis; regler.Value = Math.Clamp(x.Ziel, x.Von, x.Bis); }
            if (x.Schritt > 0) { regler.TickFrequency = x.Schritt; regler.IsSnapToTickEnabled = true; regler.SmallChange = x.Schritt; regler.LargeChange = x.Schritt * 10; }
            gross.Text = QuizKit.ZahlText(x.Ziel, x.Einheit); links.Text = QuizKit.ZahlText(x.Von, x.Einheit); rechts.Text = QuizKit.ZahlText(x.Bis, x.Einheit);
            warn.Text = QuizKit.Pruefen(new Quiz { Fragen = [fr] }).FirstOrDefault(z => z.Fehler && z.Feld.StartsWith("Frage", StringComparison.Ordinal) && !z.Text.StartsWith("Der Fragetext", StringComparison.Ordinal))?.Text ?? ""; warn.IsVisible = warn.Text.Length > 0; still = false;
        }
        TextBox Z(string id, string key, double v, string hint, double von = -1e9) => QuizZahl(d, $"{n}-s-{id}", v, hint, hint, von, 1e9, (x, z) => Knoten(x, i)[key] = z, 92, Zeigen);
        ziel = Z("ziel", "ziel", s.Ziel, "Richtige Zahl");
        regler.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty && !still) ziel.Text = Math.Round(regler.Value, 6).ToString("0.####", CultureInfo.GetCultureInfo("de-DE")); };
        var felder = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (l, c) in new (string, Control)[] { ("Richtige Zahl", ziel), ("Anfang", Z("von", "von", s.Von, "Anfang")), ("Ende", Z("bis", "bis", s.Bis, "Ende")), ("Schritt", Z("schritt", "schritt", s.Schritt, "Schritt", 1e-4)), ("Spielraum ±", Z("tol", "toleranz", s.Toleranz, "Spielraum", 0)),
            ("Einheit", QuizFeld(d, n + "-s-einheit", s.Einheit, "z. B. km", "Einheit", v => x => Knoten(x, i)["einheit"] = v, _ => Zeigen(), width: 92, max: 12)) })
            felder.Children.Add(BueroLabeled(l, c).Also(x => x.Margin = new Thickness(0, 0, 10, 8)));
        Zeigen(); if (f.Schieber is null) { gross.Text = QuizKit.ZahlText(s.Ziel, s.Einheit); }
        return new StackPanel { Spacing = 8, MaxWidth = 720, HorizontalAlignment = HorizontalAlignment.Stretch, Children = { gross, regler, new Panel { Children = { links, rechts } }, warn, felder } };
    }

    // ---------- rechts: Einstellungen ----------

    ComboBox QuizTypWahl(ProgramDocument d, QuizFrage f, int i) => BueroCombo(QuizKey, $"quiz-q-{i}-typ", QuizKit.Typen.Select(t => (t.Id, t.Name)), f.Typ, v => QuizSetType(d, i, v), 170).Also(c => AutomationProperties.SetName(c, "Art der Frage"));

    static string QuizDauer(int s) => s >= 60 && s % 60 == 0 ? (s == 60 ? "1 Minute" : $"{s / 60} Minuten") : $"{s} Sekunden";
    static IEnumerable<(string, string)> QuizZeiten(int jetzt, string null_) => new[] { 0, 5, 10, 20, 30, 45, 60, 90, 120, 240 }.Append(jetzt).Distinct().Order().Select(s => (s.ToString(CultureInfo.InvariantCulture), s == 0 ? null_ : QuizDauer(s)));

    ComboBox QuizZeitWahl(ProgramDocument d, Quiz q, QuizFrage f, int i) => BueroCombo(QuizKey, $"quiz-q-{i}-zeit", QuizZeiten(f.Sekunden, q.Sekunden > 0 ? $"Wie das Quiz ({QuizDauer(q.Sekunden)})" : "Wie das Quiz (ohne Limit)"), f.Sekunden.ToString(CultureInfo.InvariantCulture),
        v => QuizChange(d, "Zeit der Frage", x => x.Fragen[i].Sekunden = int.Parse(v, CultureInfo.InvariantCulture)), 190).Also(c => AutomationProperties.SetName(c, "Zeit für diese Frage"));

    TextBox QuizPunkteFeld(ProgramDocument d, QuizFrage f, int i) => QuizZahl(d, $"quiz-q-{i}-pts", f.Punkte, "Punkte (bis 1000)", "Punkte", 0.01, 1000, (x, v) => { if (QuizKnoten(x, i) is { } o) o["punkte"] = v; });

    Control QuizProperties(ProgramDocument d)
    {
        var q = QuizLesen(d);
        var sp = new StackPanel { Name = "quiz-props", Spacing = 7 };
        void Set(string label, Action<Quiz> a) => QuizChange(d, label, a);
        static Action<JsonObject> Feld(string key, JsonNode v) => x => { if (x["quiz"] is JsonObject o) o[key] = v.DeepClone(); };
        if (QuizPlaying(d) is not null || (_qlServer is not null && _qlDoc == d.Id)) sp.Children.Add(P("Das Spiel läuft. Die einzelnen Fragen bearbeitest du wieder, wenn du es beendest.", Muted, 12));
        else if (QuizSel(d) is var s and >= 0)
        {
            var f = q.Fragen[s];
            sp.Children.Add(H($"Frage {s + 1}", 13));
            sp.Children.Add(BueroLabeled("Art der Frage", QuizTypWahl(d, f, s)));
            sp.Children.Add(BueroLabeled("Zeit für diese Frage", QuizZeitWahl(d, q, f, s)));
            sp.Children.Add(BueroLabeled("Genau in Sekunden (0 = wie das Quiz)", QuizZahl(d, "quiz-q-time", f.Sekunden, "0 bis 3600", "Zeit der Frage", 0, 3600, (x, v) => { if (QuizKnoten(x, s) is { } o) o["sekunden"] = (int)v; }, ganz: true)));
            if (f.Typ != "umfrage") sp.Children.Add(BueroLabeled("Punkte", QuizPunkteFeld(d, f, s)));
            if (f.Bild is not null) sp.Children.Add(BueroLabeled("Was ist auf dem Bild? (wird vorgelesen)", QuizFeld(d, $"quiz-q-{s}-bildtext", f.BildText ?? "", "Kurze Beschreibung des Bildes", "Bildbeschreibung", v => x => { if (QuizKnoten(x, s) is { } o) { if (v.Length == 0) o.Remove("bildText"); else o["bildText"] = v; } }, max: 300)));
        }
        sp.Children.Add(H("Ganzes Quiz", 13));
        sp.Children.Add(BueroLabeled("Titel", QuizFeld(d, "quiz-title", q.Titel, "Name des Quiz", "Titel", v => Feld("titel", v), max: 200)));
        sp.Children.Add(BueroLabeled("Beschreibung", QuizFeld(d, "quiz-desc", q.Beschreibung, "Worum geht es? (steht auf der Startseite)", "Beschreibung", v => Feld("beschreibung", v), multi: true).Also(t => t.MinHeight = 56)));
        sp.Children.Add(BueroLabeled("Zeit je Frage", BueroCombo(QuizKey, "quiz-time", QuizZeiten(q.Sekunden, "Ohne Zeitlimit"), q.Sekunden.ToString(CultureInfo.InvariantCulture), v => Set("Zeit je Frage", x => x.Sekunden = int.Parse(v, CultureInfo.InvariantCulture)), 190)));
        sp.Children.Add(BueroLabeled("Bestanden ab (%)", QuizZahl(d, "quiz-pass", q.Bestehen, "0 bis 100", "Bestanden ab", 0, 100, (x, v) => { if (x["quiz"] is JsonObject o) o["bestehen"] = (int)v; }, ganz: true)));
        CheckBox Check(string name, string label, bool value, Action<Quiz, bool> set)
        {
            var c = new CheckBox { Name = name, Content = label, IsChecked = value, Foreground = Text, FontSize = 12 };
            c.IsCheckedChanged += (_, _) => { if ((c.IsChecked == true) != value) ProgramRun(QuizKey, () => Set(label, x => set(x, c.IsChecked == true))); };
            return c;
        }
        sp.Children.Add(Check("quiz-shuffle", "Fragen mischen", q.FragenMischen, (x, v) => x.FragenMischen = v));
        sp.Children.Add(Check("quiz-shuffle-a", "Antworten mischen", q.AntwortenMischen, (x, v) => x.AntwortenMischen = v));
        sp.Children.Add(Check("quiz-bonus", "Tempo-Bonus (schnell = mehr Punkte)", q.TempoBonus, (x, v) => x.TempoBonus = v));
        sp.Children.Add(H("Prüfung", 13));
        sp.Children.Add(QuizBefunde(d, q));
        sp.Children.Add(H("Text für die KI", 13));
        sp.Children.Add(QuizFeld(d, "quiz-source-text", d.Text("quelle"), "Text hier einfügen und dann „Mach 5 Fragen aus dem Text“ in die Auftragszeile schreiben (höchstens 6000 Zeichen)", "Text für die KI", v => x => x["quelle"] = v.Replace("\r", "").Trim(), multi: true, max: 6000).Also(t => { t.MinHeight = 64; t.MaxHeight = 180; }));
        if (d.Text("quelle").Length > 0) sp.Children.Add(new TextBlock { Name = "quiz-source-note", Text = $"{d.Text("quelle").Length} von 6000 Zeichen", Foreground = Muted, FontSize = 11 });
        var decks = Learn.Decks;
        if (decks.Count > 0)
        {
            sp.Children.Add(H("Karteikarten", 13));
            sp.Children.Add(BueroLabeled("Stapel für „Aus Karteikarten“", BueroCombo(QuizKey, "quiz-deck", decks.Select(x => (x, x)), d.Text("stapel", decks[0]), v => d.Data["stapel"] = v, 180)));
        }
        return sp;
    }

    /// <summary>Prüfungsliste; ein Klick springt zur Frage.</summary>
    Control QuizBefunde(ProgramDocument d, Quiz q)
    {
        var sp = new StackPanel { Name = "quiz-findings", Spacing = 3 }; sp.Children.AddRange(QuizBefundZeilen(d, q)); return sp;
    }
    IEnumerable<Control> QuizBefundZeilen(ProgramDocument d, Quiz q)
    {
        var l = QuizKit.Pruefen(q);
        if (l.Count == 0) yield return new TextBlock { Text = "✓ Bereit zum Spielen und Weitergeben.", Foreground = QzGut, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        foreach (var f in l.OrderByDescending(f => f.Fehler).Take(60))
        {
            var t = new TextBlock { Text = (f.Fehler ? "✗ " : "• ") + f.Feld + ": " + f.Text, Foreground = f.Fehler ? QzFehler : QzWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap };
            if (f.Feld.StartsWith("Frage ", StringComparison.Ordinal) && int.TryParse(f.Feld[6..], out var nr))
            {
                var b = new Button { Content = t, Padding = new Thickness(2, 1), Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Left }; ToolTip.SetTip(b, "Zur Frage springen");
                b.Click += (_, _) => QuizWaehlen(d, nr - 1); yield return b;
            }
            else yield return t;
        }
    }
}
