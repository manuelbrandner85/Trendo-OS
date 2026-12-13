using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using Trendo.Core.Buero;

namespace Trendo.App;

/// <summary>T-0829a: eine gesetzte A4-Seite (<see cref="SatzSeite"/>) als Arbeitsfläche. Gezeichnet werden genau die Teile, aus denen auch das PDF entsteht;
/// jede Angabe ist anklickbar und wird an Ort und Stelle zum Eingabefeld. Tab springt zur nächsten Angabe, Esc oder ein Klick daneben übernimmt.</summary>
public sealed class SatzBlatt : Canvas
{
    /// <summary>Einheiten je Millimeter – die Anzeigegröße regelt der Rahmen darum.</summary>
    public const double M = 4;
    readonly SatzSeite _s;
    readonly Func<string, (string Name, bool Mehrzeilig, string Wert)?>? _lies;
    public int Nr { get; }
    public SatzSeite Seite => _s;
    /// <summary>Eine Angabe wurde angeklickt (vor dem Bearbeiten). <c>true</c> = erledigt, kein Eingabefeld (Foto, Sprachstufe).</summary>
    public Func<string, Control, bool>? Angeklickt { get; init; }
    /// <summary>T-0829a2: Getipptes ins Dokument schreiben – nach einer Sekunde Pause, vor dem Sichern und beim Schließen. Die Seite wird dabei nicht neu gesetzt, das Feld kann offen bleiben.</summary>
    public Action<string, string>? Schreiben { get; init; }
    /// <summary>Feld geschlossen, der Wert ist schon geschrieben; die Zahl sagt, wohin es weitergeht: 0 = fertig (Fokus ist schon woanders), 2 = fertig per Taste, 1 = nächste, −1 = vorige Angabe.</summary>
    public Action<string, int>? Geschlossen { get; init; }
    /// <summary>Offene Eingaben übernehmen, bevor ein Klick auf dem Blatt wirkt (auch ein Feld auf einer anderen Seite oder links).</summary>
    public Action? VorDemKlick { get; init; }
    /// <summary>Diese Angabe öffnen (nach dem Übernehmen einer anderen).</summary>
    public Action<string>? Oeffnen { get; init; }
    public TextBox? Offen { get; private set; }
    Action? _schreibe;
    readonly Dictionary<string, Button> _stellen = [];
    static readonly Dictionary<string, (DateTime Zeit, Bitmap? Bild)> Bilder = [];

    public SatzBlatt(SatzSeite s, int nr, Func<string, (string Name, bool Mehrzeilig, string Wert)?>? lies)
    {
        _s = s; Nr = nr; _lies = lies; Name = "cv-blatt-" + nr; Width = 210 * M; Height = 297 * M; Background = Brushes.White; ClipToBounds = true;
        Children.Add(new Druckbild(s) { Width = Width, Height = Height, IsHitTestVisible = false });
        // T-0829a2: ein Foto, das Trendo nicht öffnet, hinterlässt keine stumme Lücke
        foreach (var t in s.Teile.Where(t => t.Art == "bild")) if (Dokumentdatei.BildGrund(t.Datei) is { } grund)
        {
            var h = Bildhinweis("cv-bild-hinweis", "Foto nicht geöffnet", grund, t.W * M, t.H * M); SetLeft(h, t.X * M); SetTop(h, t.Y * M); Children.Add(h);
        }
        if (lies is null) return; // nur ansehen (Vorlagen-Vorschau)
        // ein Klick auf eine andere Angabe oder das leere Blatt übernimmt zuerst; die Seite wird dabei neu gesetzt, deshalb öffnet das Programm die neue Stelle
        AddHandler(PointerPressedEvent, (_, e) =>
        {
            if (Offen is { } t && e.Source is Visual v && (v == t || t.IsVisualAncestorOf(v))) return;
            var ziel = (e.Source as Visual)?.FindAncestorOfType<Button>(true); var feld = _stellen.FirstOrDefault(k => k.Value == ziel).Key;
            VorDemKlick?.Invoke(); if (this.IsAttachedToVisualTree()) return; // nichts geändert: der Klick läuft ganz normal weiter
            e.Handled = true; if (feld is not null) Oeffnen?.Invoke(feld);
        }, RoutingStrategies.Tunnel);
        // Angaben sind unsichtbare Knöpfe: beim Überfahren und mit der Tastatur zeigt ein goldener Rahmen die Stelle
        Styles.Add(new Style(x => x.OfType<Button>().Class("stelle").Template().OfType<ContentPresenter>()) { Setters = { new Setter(ContentPresenter.BackgroundProperty, Brushes.Transparent), new Setter(ContentPresenter.BorderBrushProperty, Brushes.Transparent) } });
        foreach (var z in new[] { ":pointerover", ":focus" })
            Styles.Add(new Style(x => x.OfType<Button>().Class("stelle").Class(z).Template().OfType<ContentPresenter>()) { Setters = { new Setter(ContentPresenter.BackgroundProperty, Brush.Parse("#26C9A227")), new Setter(ContentPresenter.BorderBrushProperty, Brush.Parse("#B8901C")) } });
        foreach (var f in s.Felder().OrderBy(f => Math.Round(f.X / 60)).ThenBy(f => f.Y).ThenBy(f => f.X))
        {
            if (lies(f.Feld) is not { } info && f.Feld != "person.foto") continue;
            var name = f.Feld == "person.foto" ? "Foto wechseln" : lies(f.Feld)!.Value.Name; var leer = f.Text.Length == 0 && f.Feld != "person.foto";
            var b = new Button { Name = "cv-f-" + f.Feld.Replace('.', '-'), Width = Math.Max(f.W, 4) * M + 8, Height = f.H * M + 2, MinHeight = 0, Padding = new Thickness(4, 0), BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(3), Cursor = new Cursor(f.Feld.Contains("foto") || f.Feld.EndsWith("stufe", StringComparison.Ordinal) ? StandardCursorType.Hand : StandardCursorType.Ibeam),
                VerticalContentAlignment = VerticalAlignment.Center, HorizontalContentAlignment = HorizontalAlignment.Left,
                Content = leer ? new TextBlock { Text = name.Split(',', '(')[0].Trim() + " …", FontSize = f.Erstes.Pt * 0.3528 * M * 0.9, FontStyle = FontStyle.Italic, Foreground = Brush.Parse(f.Erstes.Farbe == "#FFFFFF" ? "#FFFFFF" : "#6B7280") } : null };
            b.Classes.Add("stelle"); AutomationProperties.SetName(b, name + (leer ? " (leer)" : ": " + f.Text)); ToolTip.SetTip(b, name);
            SetLeft(b, f.X * M - 4); SetTop(b, f.Y * M - 1); var ff = f;
            b.Click += (_, _) => { if (Angeklickt?.Invoke(ff.Feld, b) != true) Bearbeite(ff.Feld); };
            _stellen.TryAdd(f.Feld, b); Children.Add(b);
        }
    }

    /// <summary>Felder dieser Seite in Leserichtung (für Tab).</summary>
    public IReadOnlyList<string> Felder => [.. _s.Felder().OrderBy(f => f.Y).ThenBy(f => f.X).Select(f => f.Feld).Where(f => f is not "person.foto" && !f.EndsWith(".stufe", StringComparison.Ordinal))];
    public Button? Stelle(string feld) => _stellen.GetValueOrDefault(feld);

    /// <summary>Kasten an der Stelle eines Bildes, das Trendo nicht öffnet (<see cref="Dokumentdatei"/>): kurzer Satz im Kasten, der ganze Grund im Hinweistext und für Vorleseprogramme.</summary>
    internal static Border Bildhinweis(string name, string kurz, string grund, double breite, double hoehe)
    {
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = {
            new TextBlock { Text = kurz, FontWeight = FontWeight.SemiBold, FontSize = 15, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Foreground = Brush.Parse("#7A3E00") },
            new TextBlock { Text = grund, FontSize = 13, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Foreground = Brush.Parse("#7A3E00") } } };
        t.Width = 220;
        var b = new Border { Name = name, Width = breite, Height = hoehe, Background = Brush.Parse("#FFF4E5"), BorderBrush = Brush.Parse("#B45309"), BorderThickness = new Thickness(1.5), Padding = new Thickness(6), IsHitTestVisible = false,
            Child = new Viewbox { Child = t, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.Both } };
        AutomationProperties.SetName(b, kurz + ". " + grund); return b;
    }

    /// <summary>Hilfetext auf einer noch leeren Seite – steht nur auf dem Bildschirm, nie im PDF.</summary>
    public void Hinweis(string text)
    {
        var t = new TextBlock { Name = "cv-blatt-hinweis", Text = text, Width = 120 * M, FontSize = 18, LineHeight = 28, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#6B7280"), IsHitTestVisible = false };
        SetLeft(t, 45 * M); SetTop(t, 75 * M); Children.Add(t);
    }

    public bool Bearbeite(string feld)
    {
        if (_lies?.Invoke(feld) is not { } info || _s.Felder().FirstOrDefault(f => f.Feld == feld) is not { } f) return false;
        if (Offen is { } alt) Fertig(alt);
        var e = f.Erstes; var rand = Math.Min(Math.Max(e.Rand, f.X + f.W), 206);
        var breit = info.Mehrzeilig ? rand - f.X : Math.Clamp(f.W + 12, Math.Min(45, rand - f.X), Math.Max(rand - f.X, 30)); var fs = Math.Max(e.Pt * 0.3528 * M, 11);
        var t = new TextBox { Name = "cv-inline", Text = info.Wert, AcceptsReturn = info.Mehrzeilig, TextWrapping = TextWrapping.Wrap, Width = breit * M + 10, MinHeight = f.H * M + 8, MaxHeight = Math.Max(f.H, 120) * M, FontFamily = new FontFamily(e.Schrift), FontSize = fs,
            FontWeight = e.Fett ? FontWeight.Bold : FontWeight.Normal, Padding = new Thickness(4, 2), BorderThickness = new Thickness(2), BorderBrush = Brush.Parse("#B8901C"), Background = Brushes.White, Foreground = Brush.Parse("#222222"), CaretBrush = Brush.Parse("#222222"), CornerRadius = new CornerRadius(3), Tag = feld };
        // T-0829a2: eine einzelne Zeile bekommt ein Feld in Zeilenhöhe, das über der nächsten Zeile endet – sonst verdeckte der offene Name die Berufsbezeichnung. Längeres läuft im Feld weiter.
        var oben = f.Y * M - 4;
        if (!info.Mehrzeilig && f.H < e.H * 1.5)
        {
            var links = f.X - 1.5; var naechste = _s.Teile.Where(p => p.Art == "text" && p.Text.Length > 0 && p.Y > f.Y + f.H / 2 && p.X < links + t.Width / M && p.X + p.W > links).Select(p => p.Y).DefaultIfEmpty(297).Min();
            var ft = new FormattedText("Äg", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(t.FontFamily, FontStyle.Normal, t.FontWeight), fs, Brushes.Black);
            t.TextWrapping = TextWrapping.NoWrap; t.BorderThickness = new Thickness(1.5); t.Padding = new Thickness(4, 0); t.VerticalContentAlignment = VerticalAlignment.Center; t.MinHeight = 0; t.Height = Math.Ceiling(Math.Max(ft.Height, fs * 1.2)) + 3;
            oben = Math.Min(e.Basis * M - ft.Baseline - (t.Height - ft.Height) / 2, naechste * M - t.Height); // dieselbe Grundlinie wie auf der Seite
        }
        // das weiße Blatt bleibt in jedem Farbschema weiß – auch das Feld beim Überfahren und mit Fokus
        foreach (var k in new[] { "TextControlBackgroundPointerOver", "TextControlBackgroundFocused", "TextControlBackground" }) t.Resources[k] = Brushes.White;
        foreach (var k in new[] { "TextControlForegroundPointerOver", "TextControlForegroundFocused", "TextControlForeground" }) t.Resources[k] = Brush.Parse("#222222");
        foreach (var k in new[] { "TextControlBorderBrushPointerOver", "TextControlBorderBrushFocused" }) t.Resources[k] = Brush.Parse("#B8901C");
        AutomationProperties.SetName(t, info.Name); ToolTip.SetTip(t, info.Name + (info.Mehrzeilig ? " – Esc übernimmt" : " – Eingabe übernimmt, Tab geht zur nächsten Angabe"));
        SetLeft(t, Math.Min(f.X * M - 6, 210 * M - t.Width - 2)); SetTop(t, oben); t.ZIndex = 10;
        t.AddHandler(KeyDownEvent, (_, a) =>
        {
            if (a.Key == Key.Tab) { a.Handled = true; Fertig(t, a.KeyModifiers.HasFlag(KeyModifiers.Shift) ? -1 : 1); }
            else if (a.Key == Key.Escape || a.Key == Key.Enter && (!info.Mehrzeilig || a.KeyModifiers.HasFlag(KeyModifiers.Control))) { a.Handled = true; Fertig(t, 2); }
        }, RoutingStrategies.Tunnel);
        t.LostFocus += (_, _) => { if (!OffeneEingaben.FokusImMenue(t)) Fertig(t); };
        t.DetachedFromVisualTree += (_, _) => Fertig(t);
        var uhr = new Avalonia.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; var stand = t.Text ?? "";
        _schreibe = () => { uhr.Stop(); if ((t.Text ?? "") is var jetzt && jetzt != stand) { stand = jetzt; Schreiben?.Invoke(feld, jetzt); } };
        uhr.Tick += (_, _) => _schreibe?.Invoke(); t.TextChanged += (_, _) => { uhr.Stop(); if (Offen == t) uhr.Start(); };
        OffeneEingaben.Anmelden(t, zu => { if (zu) Fertig(t); else _schreibe?.Invoke(); });
        Offen = t; Children.Add(t); t.Focus(); t.CaretIndex = t.Text?.Length ?? 0; if (!info.Mehrzeilig) t.SelectAll();
        return true;
    }

    void Fertig(TextBox t) => Fertig(t, 0);
    void Fertig(TextBox t, int weiter)
    {
        if (Offen != t) return;
        Offen = null; var feld = (string)t.Tag!; var schreibe = _schreibe; _schreibe = null; Children.Remove(t);
        schreibe?.Invoke(); Geschlossen?.Invoke(feld, weiter);
    }

    /// <summary>Das Gedruckte unter den anklickbaren Stellen (eigenes Element, weil ein Panel sein Zeichnen nicht überschreiben lässt).</summary>
    sealed class Druckbild(SatzSeite s) : Control { public override void Render(DrawingContext g) => Zeichne(g, s); }

    static void Zeichne(DrawingContext g, SatzSeite s)
    {
        foreach (var t in s.Teile)
            switch (t.Art)
            {
                case "text" when t.Text.Length > 0:
                {
                    var ft = new FormattedText(t.Text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(new FontFamily(t.Schrift), t.Kursiv ? FontStyle.Italic : FontStyle.Normal, t.Fett ? FontWeight.Bold : FontWeight.Normal), t.Pt * 0.3527778 * M, Farbe(t));
                    ft.SetFontFeatures(OhneKerning); // das PDF setzt ohne Unterschneidung – sonst liefen lange Zeilen auseinander
                    g.DrawText(ft, new Point(t.X * M, t.Basis * M - ft.Baseline));
                    break;
                }
                case "flaeche": g.FillRectangle(Farbe(t), new Rect(t.X * M, t.Y * M, t.W * M, t.H * M)); break;
                case "linie": g.DrawLine(new Pen(Farbe(t), t.Dicke * M), new Point(t.X * M, t.Y * M), new Point((t.X + t.W) * M, (t.Y + t.H) * M)); break;
                case "bild" when Bild(t.Datei) is { } b:
                {
                    var r = new Rect(t.X * M, t.Y * M, t.W * M, t.H * M); var k = Math.Max(r.Width / b.Size.Width, r.Height / b.Size.Height); var q = new Size(r.Width / k, r.Height / k);
                    g.DrawImage(b, new Rect(new Point((b.Size.Width - q.Width) / 2, (b.Size.Height - q.Height) / 2), q), r);
                    break;
                }
            }
    }
    static readonly FontFeatureCollection OhneKerning = [FontFeature.Parse("-kern"), FontFeature.Parse("-liga")];
    static SolidColorBrush Farbe(SatzTeil t) => new(Color.Parse(t.Farbe), t.Deckung);

    static Bitmap? Bild(string pfad)
    {
        if (Dokumentdatei.Bild(pfad) is not { } datei) return null;
        try
        {
            var zeit = File.GetLastWriteTimeUtc(datei);
            if (Bilder.TryGetValue(datei, out var c) && c.Zeit == zeit) return c.Bild;
            if (Bilder.Count > 20) Bilder.Clear();
            using var fs = File.OpenRead(datei); return (Bilder[datei] = (zeit, Bitmap.DecodeToWidth(fs, 800))).Bild;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { return null; }
    }
}

