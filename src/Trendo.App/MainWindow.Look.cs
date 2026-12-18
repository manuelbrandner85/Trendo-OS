using Avalonia;
using Avalonia.Animation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.VisualTree;
using Avalonia.Media.Immutable;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Welle 0b: Designs, Akzentfarbe, Hintergründe, Animationen, Hilfe, Desktop anpassen.</summary>
public sealed partial class MainWindow
{
    private readonly Image _wallImg = new() { Name = "wallpaper" };
    private readonly Image _blurImg = new();
    private string _wallName = "graphit";
    private bool _reopening;
    private readonly StackPanel _hintHost = new() { Name = "hint-host" };

    public static readonly (string Id, string Label)[] AccentChoices =
        [("#C9A227", "Gold"), ("#2F86F6", "Blau"), ("#22C3A6", "Türkis"), ("#8B5CF6", "Violett"), ("#F472B6", "Pink"), ("#F59E0B", "Bernstein"), ("#22C55E", "Grün")];

    public static readonly (string Id, string Label)[] WidgetChoices =
        [("widget-weiter", "Weitermachen"), ("widget-projekte", "Aktuelle Projekte"), ("widget-ki", "Welche KI hilft"), ("widget-system", "Geräte und Messwerte"), ("widget-agenten", "KI-Helfer bei der Arbeit"), ("widget-studiomanager", "Studios auf dem Desktop"), ("widget-github", "Freie Programme"),
         ("widget-eco", "Erdkugel mit Überblick (Dein Trendo)"), ("desk-actions", "Schnellaktionen über dem Desktop")];

    /// <summary>E12 (T-0616): Diese Teile des Desktops blendet „Einfach“ aus; „Startbildschirm anpassen“ holt sie zurück (gemerkt in ShownTiles).</summary>
    public static readonly HashSet<string> SimpleHiddenTiles = ["widget-ki", "widget-system", "widget-agenten", "widget-studiomanager", "widget-github", "widget-eco", "desk-actions"];

    /// <summary>Ist dieser Teil des Desktops sichtbar? Ausgeblendet von der Person (HiddenTiles) oder von „Einfach“ (außer selbst wieder eingeblendet).</summary>
    public bool TileShown(string id) => !_settings.HiddenTiles.Contains(id) && !(IsSimple && SimpleHiddenTiles.Contains(id) && !_settings.ShownTiles.Contains(id));

    void SetTileShown(string id, bool on)
    {
        if (on) { _settings.HiddenTiles.Remove(id); if (SimpleHiddenTiles.Contains(id) && !_settings.ShownTiles.Contains(id)) _settings.ShownTiles.Add(id); }
        else { if (!_settings.HiddenTiles.Contains(id)) _settings.HiddenTiles.Add(id); _settings.ShownTiles.Remove(id); }
    }

    private static string _theme = "dunkel"; internal static bool ThemeIsLight => _theme == "hell"; // T-0816b2 (H1): Grund hinter ruhigem Gold
    /// <summary>Bedienstil: trendo, windows, mac, linux (Fensterknöpfe, Ecken, Titel).</summary>
    private static string _style = "trendo";
    public static string StyleNow => _style;
    /// <summary>T-0700: aktuelle Akzentfarbe (für Tests: in jedem Bedienstil Gold).</summary>
    internal static Color AccentColorNow => Accent is ISolidColorBrush a ? a.Color : default;
    private string _settingsSection = "aussehen";
    private bool _settingsOrderOpen;
    /// <summary>T-0816c: Stelle der Einstellungsseite, die nach einem Neuaufbau wiederhergestellt wird (z. B. nach „Symbole: Foto“).</summary>
    private double? _settingsKeepY;
    /// <summary>Nur für den direkten Neuaufbau: die nächste Instanz öffnet denselben Abschnitt. Sonst immer „Aussehen“.</summary>
    private static string? _reopenSection;
    /// <summary>Farbe je Design: im hellen Design die helle Variante.</summary>
    private static string C(string dark, string light) => _theme == "hell" ? light : dark;
    static ImmutableSolidColorBrush Fest(string hex) => new(Color.Parse(hex));
    static readonly IBrush WarnDunkel = Fest("#F5A524"), WarnHell = Fest("#8A4B00"), GutDunkel = Fest("#4ADE80"), GutHell = Fest("#166534"), FehlerDunkel = Fest("#F87171"), FehlerHell = Fest("#B42318");
    /// <summary>T-0830c: Schrift für Warnung, Erfolg und Fehler – auf hellen Flächen die dunkle Fassung, überall mindestens 4,5 : 1.</summary>
    internal static IBrush TextWarn => ThemeIsLight ? WarnHell : WarnDunkel;
    internal static IBrush TextGut => ThemeIsLight ? GutHell : GutDunkel;
    internal static IBrush TextFehler => ThemeIsLight ? FehlerHell : FehlerDunkel;

    /// <summary>Leise Schrift für Teile, die keine Seiten des Hauptfensters sind.</summary>
    internal static IBrush TextLeise => Muted;
    /// <summary>T-0830c: Schrift in Gold. Auf dunklen Flächen das gewohnte Gold, auf hellen ein dunkles.</summary>
    internal static IBrush TextAkzent => ThemeIsLight ? AkzentHell : Accent;
    static readonly IBrush AkzentHell = Fest("#7A5A00");
    /// <summary>T-0830c: Signal- und Hinweisfarben für Schrift. Die Werte im Quelltext sind für dunkle Flächen gewählt; im hellen Design gilt die dunkle Fassung derselben Bedeutung (mindestens 4,5 : 1).
    /// Nicht für Flächen, die in jedem Design dunkel bleiben (Anmeldung, Einrichtung im Vollbild).</summary>
    internal static IBrush SchriftFarbe(string hex)
    {
        if (!ThemeIsLight) return Brush.Parse(hex);
        return (hex.Length == 9 ? hex[3..] : hex.TrimStart('#')).ToUpperInvariant() switch
        {
            "4ADE80" or "2FBF71" or "3DDC84" or "86EFAC" or "22B35E" or "22C55E" => GutHell,
            "FACC15" or "F5A524" or "F97316" or "F8B26A" or "F5B83D" or "FDBA74" or "FED7AA" or "FDE68A" or "FCD34D" or "F5C451" or "FBBF24" or "FFD28A" or "E8B04B" => WarnHell,
            "F87171" or "FCA5A5" or "F0644B" or "F06A6A" or "FF8A8A" or "EF4444" => FehlerHell,
            "D4A84B" or "E8C26A" or "F1C870" or "F6D98C" or "F2D27A" => AkzentHell,
            "7FD3FF" or "93C5FD" or "60A5FA" or "5BA8FF" => BlauHell,
            "94A3B8" or "93A4C3" or "9DB0CF" or "8FA3BF" or "9CA3AF" => GrauHell,
            _ => Brush.Parse(hex),
        };
    }
    static readonly IBrush BlauHell = Fest("#1D4ED8"), GrauHell = Fest("#475467");

    /// <summary>V-17 (T-0700): eine Flächenfarbe für alle Programmseiten mit eigenem Rahmen (Text, Tabelle, Präsentation, PDF, CAD, 3D-Druck) – neutral grau, nie blau.</summary>
    internal static IBrush PageSurface => Brush.Parse(C("#F21A1A1A", "#F7F4F7FC"));
    /// <summary>V-17 (T-0700): Schrift auf einer gewählten (goldenen) Kachel – dunkel, damit sie lesbar bleibt (vorher Gold auf Gold).</summary>
    internal static readonly IBrush OnGold = Brush.Parse("#FF1B1B1B"); // T-0788: unveränderlich – darf in jedem Thread entstehen (ClaudeRunProcess löst den statischen Aufbau von MainWindow auch außerhalb der Oberfläche aus)
    /// <summary>T-0816 (D2): Schrift auf der Akzentfläche (Gold-Knöpfe, gewählte Einträge). Gemessen statt geraten: dunkel, solange das mindestens 4,5 : 1 ergibt
    /// (Gold #B38B22: 5,6 : 1 statt 3,1 : 1 mit Weiß), sonst die stärkere Farbe – gilt auch für die anderen wählbaren Akzente.</summary>
    internal static IBrush OnAccent => Accent is ISolidColorBrush { Color: var c } ? Trendo.Core.Sys.A11y.TextOn($"#{c.R:X2}{c.G:X2}{c.B:X2}") switch
    {
        Trendo.Core.Sys.A11y.OnAccentDark => OnGold,
        "#000000" => OnBlack,
        _ => OnWhite,
    } : OnGold;
    static readonly IBrush OnBlack = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Colors.Black);
    static readonly IBrush OnWhite = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Colors.White);
    internal static readonly IBrush OnGoldMuted = Brush.Parse("#C21B1B1B"); // T-0788: unveränderlich – darf in jedem Thread entstehen (ClaudeRunProcess löst den statischen Aufbau von MainWindow auch außerhalb der Oberfläche aus)

    /// <summary>Für Tests: statt Windows zu fragen, ob es hell eingestellt ist.</summary>
    public static Func<bool>? SystemLightOverride { get; set; }
    /// <summary>Ist Windows (bzw. das System) auf hell gestellt? Liest nur, ändert nichts.</summary>
    static bool SystemIsLight()
    {
        if (SystemLightOverride is { } o) return o();
        try { return Application.Current?.PlatformSettings?.GetColorValues().ThemeVariant == Avalonia.Platform.PlatformThemeVariant.Light; }
        catch (Exception e) when (e is InvalidOperationException or NotSupportedException) { return false; }
    }
    /// <summary>Wirksames Design: „system“ wird zu hell oder dunkel – wie Windows gerade eingestellt ist.</summary>
    public static string EffectiveTheme(string theme) => theme == "system" ? (SystemIsLight() ? "hell" : "dunkel") : theme;

    private static void ApplyTheme(UserSettings s)
    {
        _theme = EffectiveTheme(s.Theme);
        _style = UserSettings.Styles.Contains(s.Style) ? s.Style : "trendo";
        switch (_theme)
        {
            case "hell":
                Glass = Brush.Parse("#D9F4F7FC"); GlassStrong = Brush.Parse("#FFFFFFFF") /* T-0816b2 (M1): deckend */; TileBg = Brush.Parse("#CCFFFFFF");
                Edge = Brush.Parse("#33335C99"); Muted = Brush.Parse("#41526E"); Text = Brush.Parse("#0F1B2E"); break;
            case "kontrast":
                Glass = Brush.Parse("#FF000000"); GlassStrong = Brush.Parse("#FF000000"); TileBg = Brush.Parse("#FF000000");
                Edge = Brush.Parse("#FFFFFF00"); Muted = Brush.Parse("#FFFFFFFF"); Text = Brush.Parse("#FFFFFFFF"); break;
            default:
                // Vorgabe 13.11.2026 „nicht KI-generiert“: ruhige, fast deckende Flächen in neutralem Grau, feine neutrale Kanten statt Goldglanz
                Glass = Brush.Parse("#EB1E1F22"); GlassStrong = Brush.Parse("#FF1A1B1E") /* T-0816b2 (M1): deckend */; TileBg = Brush.Parse("#FF26272B");
                Edge = Brush.Parse("#2EFFFFFF"); Muted = Brush.Parse("#A3A6AD"); Text = Brush.Parse("#ECEDEF"); break;
        }
        var acc = AccentChoices.Any(a => a.Id == s.EffectiveAccent(DateTime.Now)) ? s.EffectiveAccent(DateTime.Now) : "#C9A227";
        // Gold als einziger Akzent, flach statt Metallverlauf; etwas dunkler, damit weiße Schrift darauf lesbar bleibt
        Accent = _theme == "kontrast" ? Brush.Parse("#FFD400") : acc == "#C9A227" ? Brush.Parse("#B38B22") : Brush.Parse(acc);
        // Vorgabe 13.11.2026: keine Verläufe, keine Lichtkanten, keine Kartenschatten – Tiefe nur über Flächenstufen und Ränder
        EdgeLit = Edge; CardShadow = default;
        if (_theme == "kontrast") return;
        if (_theme == "hell") TileBg = Brush.Parse("#FFFFFFFF");
        if (_style != "trendo") ApplyOsPalette(s); // Farben wie im Original-System
    }

    private static IBrush EdgeLit = new ImmutableSolidColorBrush(Color.Parse("#33D4A84B"));
    /// <summary>Realistisches Gold: heller Glanz oben links, sattes Gold in der Mitte, dunkles Bronze unten – dunkel genug für weiße Schrift.</summary>
    internal static LinearGradientBrush Gold() => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse("#D9B24C"), 0), new GradientStop(Color.Parse("#B8892C"), 0.35), new GradientStop(Color.Parse("#9C7419"), 0.7), new GradientStop(Color.Parse("#7A5A12"), 1) },
    };
    private static BoxShadows CardShadow = BoxShadows.Parse("0 10 26 -10 #99000614");
    private static LinearGradientBrush Vertical(string top, string bottom) => new()
    {
        StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse(top), 0), new GradientStop(Color.Parse(bottom), 1) },
    };

    private static Bitmap? LoadWallpaper(string name)
    {
        foreach (var uri in new[] { $"avares://TrendoOS/Assets/wallpapers/{name}.jpg", $"avares://TrendoOS/Assets/wallpapers/{name}.png", "avares://TrendoOS/Assets/wallpaper.jpg" })
            try { using var st = AssetLoader.Open(new Uri(uri)); return new Bitmap(st); } catch { }
        return null;
    }

    private void InitLook(Grid root, AppOptions opt)
    {
        CalmLook.HookSurfaceChanges(); // T-0816 (Gegenprüfung B2): Auswahl- und Akzentwechsel ohne Seitenwechsel
        _showMap["settings"] = SettingsView;
        if (EffectiveTheme(_settings.Theme) == "hell") RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Light;
        // „Wie Windows“: stellt Windows auf hell oder dunkel um, zieht Trendo mit
        if (Application.Current?.PlatformSettings is { } ps)
            ps.ColorValuesChanged += (_, _) => _ui.Post(DesignNachziehen);
        // Hintergrund nach Tageszeit: jede Minute prüfen
        var t = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        t.Tick += (_, _) =>
        {
            var w = _settings.CurrentWallpaper(DateTime.Now);
            if (w == _wallName) return;
            SetWallpaper(w);
            if (_settings.AccentFromWallpaper && CurrentView == "settings" && !_pruefFelder.Any(p => PruefSatz(p) is not null)) Reopen("settings");
        };
        OwnTimer(t);
        if (!Motionless)
        {
            // P3 (13.11.2026): Seitenwechsel nur kurz einblenden, kein Gleiten
            _center.Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(120) }];
            // Ruhiger Startbildschirm: Logo blendet sanft aus
            if (opt.ScreenshotPath is null && !_reopening)
            {
                var splash = new Border { Name = "splash", Background = Brush.Parse("#050B18"), IsHitTestVisible = false,
                    Child = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Spacing = 14, Children = {
                        new TextBlock { Text = "Trendo OS", FontSize = Schrift.Startseite, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#EEF3FB"), HorizontalAlignment = HorizontalAlignment.Center },
                        new TextBlock { Text = "Einen Moment …", FontSize = Schrift.Text, Foreground = Brush.Parse("#9DB0CF"), HorizontalAlignment = HorizontalAlignment.Center } } },
                    Transitions = [new DoubleTransition { Property = OpacityProperty, Duration = TimeSpan.FromMilliseconds(700) }] };
                Grid.SetRowSpan(splash, 2); root.Children.Add(splash);
                Later(() => splash.Opacity = 0, TimeSpan.FromMilliseconds(600));
                Later(() => root.Children.Remove(splash), TimeSpan.FromMilliseconds(1500));
            }
        }
    }

    /// <summary>P4: Dichte „Kompakt“ als Stilklasse am Fenster (Stile in App.axaml).</summary>
    bool _calmShell;
    public void ApplyDensity() { Classes.Set("kompakt", _settings.Density == "kompakt"); Density.Apply(this, _settings.Density == "kompakt"); }

    // T-0816b2 (N8): Seiten, die Teile selbst neu aufbauen (Stapelliste, Clipliste, Ergebnisse …), bekommen die eine Knopfhöhe je Zeile auch danach.
    // Nach einem Layoutdurchgang wird höchstens alle 250 ms geprüft, ob neue Knöpfe oder Zeilen dazugekommen sind; nur dann wird erneut angeglichen.
    Control? _rasterRoot; int _rasterSig; bool _rasterPending; long _rasterLast;
    void WatchRaster(Control root)
    {
        _rasterSig = RasterSig(root);
        if (ReferenceEquals(_rasterRoot, root)) return;
        if (_rasterRoot is not null) _rasterRoot.LayoutUpdated -= OnRasterLayout;
        _rasterRoot = root; root.LayoutUpdated += OnRasterLayout;
    }
    void OnRasterLayout(object? sender, EventArgs e)
    {
        if (_rasterPending || _rasterRoot is not { } r) return;
        var wait = Math.Max(0, 250 - (Environment.TickCount64 - _rasterLast));
        _rasterPending = true;
        void Run()
        {
            _rasterPending = false; _rasterLast = Environment.TickCount64;
            if (!ReferenceEquals(r, _rasterRoot) || !ReferenceEquals(r, ActivePageRoot)) return;
            var sig = RasterSig(r); if (sig == _rasterSig) return;
            Raster.ZeilenAngleichen(r, _settings.Density == "kompakt", hoehen: _style == "trendo"); _rasterSig = sig;
        }
        if (wait == 0) _ui.Post(Run, DispatcherPriority.Background);
        else DispatcherTimer.RunOnce(Run, TimeSpan.FromMilliseconds(wait), DispatcherPriority.Background);
    }
    /// <summary>Fingerabdruck der Knöpfe und Zeilen einer Seite (Anzahl und Zugehörigkeit), billig genug für jeden Layoutdurchgang.</summary>
    static int RasterSig(Control root)
    {
        var h = new HashCode();
        foreach (var c in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
            if (c is Button or Avalonia.Controls.Panel) h.Add(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(c));
        return h.ToHashCode();
    }

    /// <summary>Wird nach jedem Seitenwechsel aufgerufen: sanftes Einblenden und Hinweis beim ersten Öffnen.</summary>
    private void AfterShow(string key)
    {
        if (!Motionless) { _center.Opacity = 0; _ui.Post(() => _center.Opacity = 1, DispatcherPriority.Background); }
        ApplyDensity();
        // D1 (13.11.2026): restliche Verläufe und Leuchten beruhigen – einmal das ganze Fenster, danach nur die neue Seite
        _ui.Post(() => { if (!_calmShell) { _calmShell = true; CalmLook.Apply(this); } else if (ActivePageRoot is { } pr) CalmLook.Apply(pr); if (_settings.Density == "kompakt") Density.Apply(this, true); }, DispatcherPriority.Loaded);
        ShowHelp(key, force: false);
        EnhancePathFields(ActivePageRoot, key);
        if (ActivePageRoot is { } pt) SimpleWords.PlainTexts(pt); // V-11 (T-0700): Fachwörter in „Einfach“ – nach der Dateiauswahl, damit deren Dateityp-Filter aus dem Fachwort stammt
        HeadExtrasToKiRow(); // T-0816b2 (N3): „Mehr“/„?“ ohne Titel in die KI-Zeile statt eigener fast leerer Zeile
        PromptGoLook(); // T-0700: „Los“ golden nur, wenn die Seite selbst keine goldene Hauptaktion zeigt
        if (ActivePageRoot is { } sv) SimplifyView(key, sv); // V2 + V8 (T-0663): lange Listen und Beschreibungen in „Einfach“ kürzen
        if (ActivePageRoot is { } c0) { ApplyAccessibility(c0); Raster.ZeilenAngleichen(c0, _settings.Density == "kompakt", hoehen: _style == "trendo"); WatchRaster(c0); } // T-0816b (D8): eine Knopfhöhe je Zeile; T-0816b2 (N8): nur im Trendo-Stil – Windows/Mac/GNOME behalten ihre Original-Höhen
        ApplyAccessibility(_hintHost);
        ApplyShellAccessibility();
    }

    /// <summary>Hover-Glow für Kacheln und Dock (aus bei „Bewegung reduzieren“).</summary>
    private void Hover(Control c)
    {
        if (Motionless) return;
        c.RenderTransformOrigin = RelativePoint.Center;
        c.Transitions = [new TransformOperationsTransition { Property = RenderTransformProperty, Duration = TimeSpan.FromMilliseconds(140) }];
        c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("scale(1)");
        c.PointerEntered += (_, _) => c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("scale(1.05)");
        c.PointerExited += (_, _) => c.RenderTransform = Avalonia.Media.Transformation.TransformOperations.Parse("scale(1)");
    }

    // ---------- Hilfe: einfache Erklärungen ----------
    public static readonly IReadOnlyDictionary<string, string> HelpTexts = new Dictionary<string, string>
    {
        ["studios"] = "Hier findest du alle Studios. Jedes Studio ist ein Arbeitsplatz für eine Aufgabe – zum Beispiel Briefe schreiben oder Videos schneiden. Was noch nicht fertig ist, steht als „Noch nicht verfügbar“ da.",
        ["projects"] = "Ein Projekt ist ein Ordner für eine Sache, an der du arbeitest. Lege ein Projekt an, und Trendo hält alles dazu beisammen.",
        ["approvals"] = "Manche Aktionen brauchen deine Erlaubnis, zum Beispiel ein Programm installieren. Hier siehst du, was auf deine Entscheidung wartet.",
        ["system"] = "Hier siehst du, ob alles in Ordnung ist: Systemcheck, Sicherungen und was Trendo zuletzt gemacht hat.",
        ["ki"] = "Die Trendo KI läuft direkt auf deinem PC. Nichts geht ins Internet. Ein größeres Modell schreibt besser, braucht aber mehr Speicher.",
        ["settings"] = "Stell Trendo so ein, wie es dir gefällt: Aussehen, Farbe, Hintergrund und was auf dem Startbildschirm zu sehen ist.",
        ["components"] = "Zusatzprogramme, die Trendo für einige Studios braucht. Trendo installiert sie nach deiner Zustimmung – ohne Admin, wo das geht.",
        ["systemcheck"] = "Grün heißt: funktioniert. Rot heißt: fehlt oder kaputt – ein Klick auf „Reparieren“ behebt das meistens.",
        ["sicherung"] = "Trendo sichert deine Daten regelmäßig. Ging etwas schief, holst du hier einen früheren Stand zurück.",
        ["apps"] = "Alle Programme an einem Ort. Was da ist, startet mit einem Klick. Oben wechselst du zu Werkzeugen, Medien, Dokumenten, Briefen und Downloads.",
        ["werkzeuge"] = "Kleine Helfer für jeden Tag: Notizen, ein Rechner und ein Kurzzeitwecker. Alles bleibt auf deinem PC.",
        ["medien"] = "Deine Musik und Videos aus den Ordnern Musik, Videos und deinem Projektordner – neueste zuerst.",
        ["ressourcen"] = "Hier siehst du, was gerade Arbeitsspeicher belegt. Die KI kannst du mit einem Klick aus dem Speicher nehmen.",
        ["office"] = "Deine Dokumente an einem Ort: neue Briefe aus DIN-Vorlagen, zuletzt bearbeitete Dateien öffnen und als PDF speichern.",
        ["brief"] = "Schreib einen Brief in vier Schritten: Art wählen, Absender und Empfänger, Text, prüfen. Trendo speichert ihn als Word-Datei im Ordner Briefe – und auf Wunsch als PDF.",
        ["alltag-dateien"] = "Dateien umbenennen, Doppelte finden, Speicherplatz ansehen, ZIP packen und Fotos nach Datum ordnen. Der Papierkorb zeigt, was gelöscht wurde.",
        ["alltag-bilder"] = "Bilder drehen oder verkleinern, ein Bildschirmfoto machen und Stellen schwärzen. Die Mediathek spielt Musik und Videos von diesem PC.",
        ["alltag-zeit"] = "Uhr, Wetter, Fokuszeit, Stoppuhr, Erinnerungen und Termine. Das Wetter wird nur geladen, wenn du auf „Wetter laden“ klickst.",
        ["alltag-helfer"] = "Text merken, Einheiten und Geld umrechnen, Farben ablesen. Den Geldkurs trägst du selbst ein – Trendo holt ihn nicht aus dem Internet.",
        ["doku-pdf"] = "PDFs zusammenfügen, Seiten herausholen, Text lesen, Formulare ausfüllen und eine Druckvorschau ansehen. Gedruckt wird erst nach einer zweiten Bestätigung.",
        ["kreativ-medien"] = "Wähle eine Video- oder Audiodatei und was daraus werden soll. Das Original bleibt liegen, das Ergebnis landet im Medienordner.",
        ["netz-laden"] = "Dateien herunterladen, den Download-Ordner sortieren und eine Webseite zum Lesen speichern. Ohne Adresse wird nichts geladen.",
        ["produktion"] = "Ein Ablauf verbindet mehrere Studios. Du siehst zuerst den Plan und gibst ihn frei, bevor Trendo etwas ausführt.",
        ["ki-bibliothek"] = "Kostenlose KI nach Arten: Chat, Bilder, Videos, Sprache, Vorlesen und mehr. Laden mit einem Klick, ausprobieren direkt hier.",
        ["ki-quellen"] = "Trendo sucht kostenlose KI auf diesem PC. Die Reihenfolge bestimmst du. Ein Modell wird nur geladen, wenn du zustimmst.",
        ["downloads"] = "Link einfügen und herunterladen – Trendo zeigt die Prüfsumme (SHA-256) und vergleicht sie mit deiner Angabe. Links sammelst du unten; Webseiten öffnen sich in deinem Standard-Browser.",
        ["akten"] = "Eine Akte hält alles zu einer Sache zusammen: Fakten, Ablauf, Anlagen, Fristen, Quellen und Eingangspost. Lege für jede Angelegenheit eine an.",
        ["akte"] = "Trag hier ein, was belegt ist, was du nur vermutest und was offen ist. Trendo fragt nach, statt etwas zu erfinden. Fristen gelten erst, wenn du sie mit Quelle bestätigst.",
        ["ausgabe"] = "Prüfen, Ton wählen, als Word/ODT/PDF ausgeben und freigeben. Trendo verschickt nie selbst – du sendest, und trägst danach den Nachweis ein.",
        ["briefkoepfe"] = "Deine Absender: privat und Firma getrennt. In jeder Akte wählst du bewusst, welcher Briefkopf gilt.",
        ["suche"] = "Die Suche findet Seiten, Studios, Projekte und Dateien in deinem Projektordner. Mit Strg+Umschalt+F springst du jederzeit ins Suchfeld, Strg+K öffnet die Befehlsleiste mit allen Befehlen.",
        ["fortschritt"] = "So weit ist Trendo OS gebaut. Die Angaben kommen direkt aus der Projektliste – nichts ist geschönt.",
        ["keys"] = "Für einige Online-Dienste brauchst du einen Zugangsschlüssel. Er wird sicher in Windows gespeichert, nicht in einer Datei.",
        ["3d"] = "Baue ein Objekt aus Würfel, Kugel und den anderen Formen. Stell Größe, Lage und Farbe ein, runde Kanten ab oder bohre ein Loch. Die Vorschau siehst du hier, von mehreren Seiten. Speichern legt eine Datei in den 3D-Ordner. Blender öffnet genau dieses Objekt und wird nur installiert, wenn du zustimmst.",
        ["dev"] = "Beschreibe eine Webseite, wähle auf Wunsch Stil und Technik, und Trendo legt einen Ordner mit HTML, CSS und JavaScript an. Die Vorschau zeigt Handy und Desktop. Veröffentlichen geht nur nach deiner Bestätigung und lädt nichts hoch.",
    };

    private void ShowHelp(string key, bool force)
    {
        _hintHost.Children.Clear();
        // Seiten ohne eigenen Hilfetext: beim „?“ trotzdem helfen – aus Studio-Katalog und Programm (G0-Befund: 15 Seiten ohne Wirkung)
        if (!HelpTexts.TryGetValue(key, out var text)) { if (!force || FallbackHelp(key) is not { } fb) return; text = fb; }
        if (!force && _settings.SeenHints.Contains(key)) return;
        var ok = new Button { Name = "hint-ok", Content = "Ausblenden", FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center };
        ok.Click += (_, _) => { if (!_settings.SeenHints.Contains(key)) { _settings.SeenHints.Add(key); SaveSettings(); } _hintHost.Children.Clear(); };
        // D1 (13.11.2026): Hinweis als ruhige Infozeile – neutrale Fläche, schmaler Akzentstrich links, Linien-Symbol statt Glühbirne
        _hintHost.Children.Add(new Border { Name = "hint", Background = Brush.Parse(C("#FF232428", "#FFF4F5F7")), BorderBrush = Accent, BorderThickness = new Thickness(3, 0, 0, 0), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 8),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = {
                new Border { Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Child = Ico(Mdi.HelpCircle, 15, Muted) },
                Pos(new TextBlock { Text = _settings.EasyLanguage ? Trendo.Core.Sys.A11y.Easy(text) : text, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center }, 1), Pos(ok, 2) } } });
    }

    /// <summary>Hilfetext für Seiten ohne eigenen: was das Studio kann, plus die Wege zu Befehlen und Claude.</summary>
    string? FallbackHelp(string key)
    {
        var what = Programs.TryGetValue(key, out var spec) ? (spec.Help.Length > 0 ? spec.Help : spec.Sentence)
            : ModuleOf(key) is { } m && StudioCatalog.For(m) is { } info ? info.Sentence : null;
        return (what is { Length: > 0 } ? what + " " : "") + "Tipp: Strg+K öffnet die Befehlsleiste (alle Befehle dieser Seite), „Claude“ hilft dir hier direkt – auch per Rechtsklick auf ein Element.";
    }

    private void SaveSettings() { try { _settings.Save(_core.DataRoot); } catch (Exception ex) { _core.Audit.Append("app", "settings.save_failed", ex.GetType().Name); } }

    /// <summary>Baut das Fenster mit neuen Einstellungen neu auf (Design, Farbe, Anordnung).</summary>
    /// <summary>Für Tests: das neue Hauptfenster nach „Einstellungen übernehmen“.</summary>
    public MainWindow? ReopenedAs { get; private set; }

    private void Reopen(string page)
    {
        SaveSettings(); _ = EingabenLauf(false, true); ProgramAutosaveAll(); // T-0829f5: gesichert, bevor das neue Fenster die Sicherungen liest
        _reopenSection = _settingsSection;
        var w = new MainWindow(_core, _opt with { Page = page, FirstRun = false, ScreenshotPath = null, AutoExitSeconds = 0 }, _probe) { WindowState = WindowState, Width = Width, Height = Height };
        w._reopening = true;
        // Offene Fenster bleiben: gleiche Seiten, Lage, Größe und Reihenfolge (aktiv bleibt das, auf dem man war)
        var snap = Windows.Snapshot(); var active = Windows.Active?.Page;
        w.Windows.AreaW = Windows.AreaW; w.Windows.AreaH = Windows.AreaH;
        if (snap.Windows.Count > 0) w.RestoreWindows(snap, active ?? page);
        ReopenedAs = w;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.MainWindow = w;
        w.Show(); _reopening = true; Close();
    }

    // ---------- Einstellungen ----------
    private Control SettingsView()
    {
        // T-0816c (D11, freigegeben 04.12.2026): alle Abschnitte untereinander auf einer scrollbaren Seite (wie Windows 11), oben Sprungmarken.
        // Früher war immer nur ein Abschnitt sichtbar – Einstellungen „verschwanden“ hinter der inneren Liste.
        var sections = new StackPanel { Name = "settings-sections", Spacing = Raster.A24 };
        Control Section(string id, string title, Control body) => new StackPanel { Name = "settings-section-" + id, Spacing = Raster.A8, Children = {
            SectionHead(id, title), body } };

        var styles = new WrapPanel { Name = "settings-styles" };
        foreach (var (id, label, hint) in new[] { ("trendo", "Trendo", "Trendo-Desktop mit Gold, Seitenspalten und Dock"), ("windows", "Wie Windows 11", "Taskleiste unten mittig, Startmenü, Widgets"), ("mac", "Wie macOS", "Menüleiste oben, Dock, Launchpad, Spotlight"), ("linux", "Wie Linux (GNOME)", "Leiste oben, Aktivitäten-Übersicht, Dash") })
        {
            var on = _settings.Style == id;
            var b = new Button { Name = "style-" + id, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(10),
                Content = new StackPanel { Children = { new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, Foreground = Text }, new TextBlock { Text = hint, FontSize = Schrift.Hilfe, Foreground = Muted } } } };
            Picked(b, on, label);
            var sid = id; b.Click += (_, _) => Umbau("settings", () => { _settings.Style = sid; SaveSettings(); ApplyTheme(_settings); _core.Audit.Append(Principal.LocalOwner.Name, "look.style", sid); _settingsSection = "aussehen"; }, sid);
            styles.Children.Add(b);
        }
        var themes = new WrapPanel();
        foreach (var (id, label) in new[] { ("dunkel", "Dunkel Premium"), ("hell", "Hell"), ("system", "Wie Windows (hell/dunkel)"), ("kontrast", "Hoher Kontrast") })
        {
            var on = _settings.Theme == id;
            var b = new Button { Name = "theme-" + id, Content = label, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(10) };
            Picked(b, on, label);
            b.Click += (_, _) => Umbau("settings", () => { _settings.Theme = id; _settingsSection = "aussehen"; }, id);
            themes.Children.Add(b);
        }
        // T-0816c (D3, freigegeben 04.12.2026): Symbole in Leiste und Desktop-Kacheln – „Schlicht“ (Standard) oder die bisherigen Foto-Symbole.
        // Die Wahl wird gespeichert und wirkt sofort, ohne Neustart.
        var symbols = new WrapPanel { Name = "settings-symbols" };
        // T-0816c2 (M1, Entscheidung 06.12.2026): Windows, Mac und GNOME behalten ihre gewohnten Farbsymbole – dort ist der Umschalter sichtbar
        // gesperrt (mit Grund im Hinweis und im Namen für Bildschirmleser), statt wirkungslos anklickbar zu sein.
        const string symbolsWhy = "gilt für den Trendo-Stil – Windows, Mac und GNOME zeigen ihre gewohnten Symbole";
        foreach (var (id, label, hint) in new[] { ("schlicht", "Schlicht", "Einfarbige Linien-Symbole auf ruhiger Kachel, Gold nur für Aktiv"), ("foto", "Foto", "Die bisherigen farbigen Foto-Symbole") })
        {
            var on = FotoSymbole == (id == "foto") && !OsStyle; // in Windows/Mac/GNOME wirkt keine der beiden – dort ist nichts „gewählt“
            var b = new Button { Name = "symbols-" + id, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(10),
                Content = new StackPanel { Children = { new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, Foreground = Text }, new TextBlock { Text = hint, FontSize = Schrift.Hilfe, Foreground = Muted } } } };
            Picked(b, on, "Symbole: " + label);
            ToolTip.SetTip(b, hint);
            if (OsStyle)
            {
                b.IsEnabled = false;
                ToolTip.SetShowOnDisabled(b, true);
                ToolTip.SetTip(b, hint + " – " + symbolsWhy + ".");
                Avalonia.Automation.AutomationProperties.SetName(b, Avalonia.Automation.AutomationProperties.GetName(b) + ", gesperrt: " + symbolsWhy);
                // ruhig statt grauem Fluent-Kasten: blasse Schrift, Rand bleibt, rechts ein Schloss als Zeichen für „gesperrt“
                foreach (var rk in new[] { "ButtonBackgroundDisabled", "ButtonBorderBrushDisabled" }) b.Resources[rk] = rk.Contains("Border", StringComparison.Ordinal) ? Edge : Brushes.Transparent;
                var lockMark = GlyphIcons.Symbol("🔒", 13, Muted); lockMark.Name = "symbols-lock-" + id; lockMark.Margin = new Thickness(Raster.A8, 0, 0, 0); lockMark.VerticalAlignment = VerticalAlignment.Center;
                var inner = b.Content as Control ?? new TextBlock { Text = label, Foreground = Text }; b.Content = null; inner.Opacity = 0.6;
                DockPanel.SetDock(lockMark, Avalonia.Controls.Dock.Right);
                b.Content = new DockPanel { Children = { lockMark, inner } };
            }
            var sid = id; b.Click += (_, _) => { _settingsSection = "aussehen"; _settingsKeepY = b.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault()?.Offset.Y; SetSymbolStyle(sid); Show("settings"); };
            symbols.Children.Add(b);
        }
        sections.Children.Add(Section("aussehen", "Aussehen", new StackPanel { Spacing = 6, Children = { themes,
            H("Symbole", 13), P("Symbole in der Leiste und auf dem Startbildschirm – " + symbolsWhy + ".", null, 11.5), symbols,
            H("Bedienstil", 13), P("Ganze Oberfläche wie gewohnt: Desktop, Leisten, Startmenü, Fenster und Farben wie Windows 11, macOS oder Linux (GNOME) – alle Trendo-Funktionen bleiben erreichbar. Statt fremder Logos steht das Trendo-Logo.", null, 11.5), styles } }));

        var colors = new WrapPanel();
        foreach (var (id, label) in AccentChoices)
        {
            var b = new Button { Name = "accent-" + label.ToLowerInvariant(), Width = 34, Height = 34, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(17), Background = Brush.Parse(id),
                Foreground = Brush.Parse(Trendo.Core.Sys.A11y.TextOn(id)), // D2: Fokus- und Hover-Schrift der Farbfläche passend gemessen (kein Inhalt, aber Vorlage)
                BorderBrush = Brushes.White, BorderThickness = new Thickness(!_settings.AccentFromWallpaper && _settings.Accent == id ? 3 : 0) };
            ToolTip.SetTip(b, label); Avalonia.Automation.AutomationProperties.SetName(b, "Akzentfarbe " + label);
            b.Click += (_, _) => Umbau("settings", () => { _settingsSection = "farbe"; _settings.Accent = id; _settings.AccentFromWallpaper = false; }, id);
            colors.Children.Add(b);
        }
        var auto = new CheckBox { Name = "accent-auto", Content = "Farbe passend zum Hintergrund wählen", IsChecked = _settings.AccentFromWallpaper, Foreground = Text };
        auto.IsCheckedChanged += (_, _) => { var an = auto.IsChecked == true; Umbau("settings", () => { _settingsSection = "farbe"; _settings.AccentFromWallpaper = an; }); };
        sections.Children.Add(Section("farbe", "Akzentfarbe", new StackPanel { Spacing = 6, Children = { colors, auto } }));

        var walls = new WrapPanel();
        foreach (var (id, label) in new[] { ("graphit", "Graphit (ruhig)"), ("gold-orbit", "Gold-Orbit"), ("orbit", "Orbit"), ("abendrot", "Abendrot"), ("bergsee-nacht", "Bergsee"), ("polarlicht", "Polarlicht"), ("wellen", "Wellen"), ("morgen", "Morgen") })
        {
            var on = !_settings.WallpaperByTime && _settings.Wallpaper == id;
            var b = new Button { Name = "wall-" + id, Margin = new Thickness(0, 0, 10, 10), Padding = new Thickness(3), BorderBrush = on ? Accent : Brushes.Transparent, BorderThickness = new Thickness(2), Background = Brushes.Transparent, CornerRadius = new CornerRadius(8),
                Content = new StackPanel { Spacing = 4, Children = { new Image { Source = LoadWallpaper(id), Width = 150, Height = 84, Stretch = Stretch.UniformToFill }, new TextBlock { Text = label, Foreground = Text, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Center } } } };
            b.Click += (_, _) => { void Setzen() { _settingsSection = "hintergrund"; _settings.Wallpaper = id; _settings.WallpaperByTime = false; SaveSettings(); SetWallpaper(id); } if (_settings.AccentFromWallpaper) Umbau("settings", Setzen, id); else { Setzen(); Show("settings"); } };
            walls.Children.Add(b);
        }
        var byTime = new CheckBox { Name = "wall-bytime", Content = "Hintergrund nach Tageszeit wechseln (Morgen · Wellen · Bergsee · Polarlicht)", IsChecked = _settings.WallpaperByTime, Foreground = Text };
        byTime.IsCheckedChanged += (_, _) => { _settings.WallpaperByTime = byTime.IsChecked == true; SaveSettings(); var w = _settings.CurrentWallpaper(DateTime.Now); SetWallpaper(w); };
        sections.Children.Add(Section("hintergrund", "Hintergrund", new StackPanel { Spacing = 6, Children = { walls, byTime } }));

        var motion = new CheckBox { Name = "reduce-motion", Content = "Bewegung reduzieren (keine Animationen)", IsChecked = _settings.ReduceMotion, Foreground = Text };
        motion.IsCheckedChanged += (_, _) => { var an = motion.IsChecked == true; Umbau("settings", () => { _settingsSection = "bedienung"; _settings.ReduceMotion = an; }); };
        var power = new WrapPanel();
        foreach (var (id, label) in new[] { ("auto", "Automatisch"), ("hoch", "Volle Effekte"), ("sparsam", "Sparsam (Raspberry Pi)") })
        {
            var on = _settings.PowerProfile == id;
            var b = new Button { Name = "power-" + id, Content = label, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(10) };
            Picked(b, on, label);
            b.Click += (_, _) => Umbau("settings", () => { _settingsSection = "bedienung"; _settings.PowerProfile = id; }, id);
            power.Children.Add(b);
        }
        var upd = new CheckBox { Name = "auto-update", Content = $"Updates automatisch laden ({_updateInfo})", IsChecked = _settings.AutoUpdate, Foreground = Text, IsEnabled = !_roleChild }; // T-0764 (14.): Updates stellt ein Erwachsener ein
        upd.IsCheckedChanged += (_, _) => { if (_roleChild) return; _settings.AutoUpdate = upd.IsChecked == true; SaveSettings(); };
        var sizes = new WrapPanel();
        foreach (var (v, label) in new[] { (1.0, "Normal"), (1.15, "Groß"), (1.3, "Sehr groß") })
        {
            var on = Math.Abs(_settings.UiScale - v) < 0.01;
            var b = new Button { Name = "size-" + (int)(v * 100), Content = label, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 8), CornerRadius = new CornerRadius(10) };
            Picked(b, on, label);
            b.Click += (_, _) => { _settingsSection = "bedienung"; _settings.UiScale = v; SaveSettings(); Rescale?.Invoke(); Show("settings"); };
            sizes.Children.Add(b);
        }
        var density = new WrapPanel();
        foreach (var (id, label) in new[] { ("normal", "Normal"), ("kompakt", "Kompakt") })
        {
            var on = (_settings.Density ?? "normal") == id;
            var b = new Button { Name = "density-" + id, Content = label, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 6) };
            Picked(b, on, label);
            b.Click += (_, _) => { _settingsSection = "bedienung"; _settings.Density = id; SaveSettings(); ApplyDensity(); Show("settings"); };
            density.Children.Add(b);
        }
        sections.Children.Add(Section("bedienung", "Bedienung", new StackPanel { Spacing = 4, Children = { motion, upd, P("Anzeigegröße (Schrift und Bedienelemente):", Text), sizes,
            P("Dichte (Abstände in Knöpfen und Feldern):", Text), density,
            P(LowPower ? "Leistung: sparsam – ohne Unschärfe, Schatten und Animationen." : "Leistung (Sparsam: ohne Unschärfe, Schatten und Animationen):", Text), power,
            P("Tastatur: Strg+K Befehlsleiste (alle Befehle, auch Claude) · Strg+Umschalt+F Suche · F1 Hilfe zur Seite · Strg+1 bis 5 Hauptbereiche · Tab/Enter bedienen alles ohne Maus", null, 11) } }));

        var desk = new StackPanel { Spacing = 4 };
        foreach (var (id, label) in WidgetChoices)
        {
            var cb = new CheckBox { Name = "show-" + id, Content = label, IsChecked = TileShown(id), Foreground = Text };
            if (IsSimple && SimpleHiddenTiles.Contains(id)) ToolTip.SetTip(cb, "In der Bedienstufe „Einfach“ anfangs ausgeblendet – hier wieder einblenden");
            cb.IsCheckedChanged += (_, _) => { SetTileShown(id, cb.IsChecked == true); SaveSettings(); };
            desk.Children.Add(cb);
        }
        // T-0816c (D11): Seit alle Abschnitte auf einer Seite stehen, liegen die langen Reihenfolge-Listen in einem aufklappbaren Bereich –
        // sonst wiederholt die Seite viele Programmnamen (u. a. „Einstellungen“). Der Zustand bleibt nach einer Änderung offen.
        var order = new StackPanel { Spacing = 4 };
        order.Children.Add(P("Reihenfolge der Studio-Kacheln:", Text));
        order.Children.Add(OrderList("tile", FeaturedStudios.Select(f => (f.Id, StudioCatalog.NameOf(f.Id, f.Title))).ToList(), _settings.TileOrder, l => _settings.TileOrder = l));
        order.Children.Add(P("Reihenfolge im Dock:", Text));
        order.Children.Add(OrderList("dock", DockIds, _settings.DockOrder, l => _settings.DockOrder = l));
        // ruhiger Aufklapp-Knopf statt Expander (dessen Fluent-Kopf ist eine dunkle Fläche, die nicht zur Seite passt)
        const string orderLabel = "Reihenfolge von Kacheln und Dock ändern";
        var orderToggle = new Button { Name = "settings-order", HorizontalAlignment = HorizontalAlignment.Left, Background = Brushes.Transparent, BorderBrush = Edge,
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A4 + 2), Margin = new Thickness(0, Raster.A8, 0, 0) };
        void OrderState()
        {
            order.IsVisible = _settingsOrderOpen;
            orderToggle.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = {
                new TextBlock { Text = orderLabel, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center },
                Ico(_settingsOrderOpen ? Mdi.ChevronUp : Mdi.ChevronDown, 14, Muted) } };
            Avalonia.Automation.AutomationProperties.SetName(orderToggle, orderLabel + (_settingsOrderOpen ? " (aufgeklappt)" : " (zugeklappt)"));
        }
        OrderState();
        orderToggle.Click += (_, _) => { _settingsOrderOpen = !_settingsOrderOpen; OrderState(); };
        desk.Children.Add(orderToggle);
        desk.Children.Add(order);
        var apply = new Button { Name = "btn-apply-desktop", Content = "Startbildschirm übernehmen", Background = Accent, Foreground = OnAccent, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 6) };
        apply.Click += (_, _) => Umbau("start");
        desk.Children.Add(apply);
        sections.Children.Add(Section("start", "Startbildschirm anpassen", desk));

        sections.Children.Add(Section("mehr", "Weiteres", new WrapPanel { Children = { Nav2("Zusatzprogramme", "components"), Nav2("Online-Dienste", "keys"), Nav2("Ersteinrichtung", "einrichtung"), Nav2("Systemcheck", "systemcheck") } }));
        sections.Children.Add(new TextBlock { Text = $"Version {CrashLog.AppVersion()} · Trendo-Logo: eigener Entwurf · Hintergründe: KI-erstellt für Trendo OS", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });

        if (PinHinweisKarte() is { } pinHint) sections.Children.Insert(0, pinHint); // T-0713: über jedem Bereich sichtbar
        // T-0816c (D11): Sprungmarken statt innerer Liste – ein Klick bringt den Abschnitt in Sicht, alles bleibt auf derselben Seite.
        // Die Namen settings-nav-<abschnitt> bleiben (Tastatur, Claude, Tests); die linke Spalte der Einstellungen bleibt unverändert.
        var nav = new WrapPanel { Name = "settings-jump" };
        void NavItem(string id, string label, string icon)
        {
            var b = new Button { Name = "settings-nav-" + id, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 5), CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { Ico(icon, 14, Text), new TextBlock { Text = label, Foreground = Text, VerticalAlignment = VerticalAlignment.Center } } } };
            Picked(b, false, label); // Sprungmarken sind keine Auswahl – kein Goldrand
            ToolTip.SetTip(b, "Zu „" + label + "“ springen");
            b.Click += (_, _) => JumpToSettingsSection(id);
            nav.Children.Add(b);
        }
        NavItem("aussehen", "Aussehen", Mdi.Palette);
        NavItem("farbe", "Farbe", Mdi.StarFourPoints);
        NavItem("hintergrund", "Hintergrund", Mdi.Image);
        NavItem("bedienung", "Bedienung", Mdi.Tune);
        NavItem("start", "Startbildschirm", Mdi.Monitor);
        NavItem("mehr", "Weiteres", Mdi.Cog);
        // T-0816c2 (K2): die Sprungmarken stehen fest über dem Bildlaufbereich – sie bleiben beim Lesen jedes Abschnitts erreichbar
        var page = new StackPanel { Name = "settings-page", Spacing = Raster.A12, Children = { sections } };
        // nach dem Neuaufbau (z. B. nach einem Klick in „Bedienung“) wieder an derselben Stelle stehen
        if (_settingsKeepY is { } keepY) { _settingsKeepY = null; _settingsJumpFocus = false; _ui.Post(() => KeepSettingsOffset(keepY), DispatcherPriority.Loaded); }
        else if (_settingsSection != "aussehen" || _settingsJumpFocus) { var target = _settingsSection; _ui.Post(() => { BringSettingsSection(target); _ui.Post(() => { BringSettingsSection(target); _settingsJumpFocus = false; }, DispatcherPriority.Background); }, DispatcherPriority.Loaded); } // zweiter Durchgang nach Dichte/Größe (Layout ändert sich nachträglich)
        else _settingsJumpFocus = false;
        return Page("Einstellungen", page, top: nav);
    }

    /// <summary>T-0816c2 (K2): Abschnittsüberschrift – Ziel der Sprungmarke. Nach einem Sprung liegt der Tastaturfokus hier (mit sichtbarem Rahmen),
    /// der Bildschirmleser nennt den Abschnitt; mit Tab geht es von hier in den Abschnitt weiter. Beim normalen Tabben wird sie übersprungen.</summary>
    TextBlock SectionHead(string id, string title)
    {
        var t = new TextBlock { Name = "settings-head-" + id, Text = title, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, Foreground = Text,
            Focusable = true, IsTabStop = false, HorizontalAlignment = HorizontalAlignment.Left,
            FocusAdorner = new Avalonia.Controls.Templates.FuncTemplate<Control>(() => new Border { BorderBrush = PickedRim(), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(Raster.EckeKlein), Margin = new Thickness(-4, -2) }) };
        Avalonia.Automation.AutomationProperties.SetName(t, "Abschnitt " + title);
        Avalonia.Automation.AutomationProperties.SetHeadingLevel(t, 2);
        return t;
    }

    /// <summary>T-0816c (D11): springt auf der Einstellungsseite zum Abschnitt <paramref name="id"/> (aussehen, farbe, hintergrund, bedienung, start, mehr).</summary>
    public void JumpToSettingsSection(string id)
    {
        _settingsSection = id; _settingsJumpFocus = true;
        if (CurrentView != "settings") { Show("settings"); return; }
        if (BringSettingsSection(id)) _settingsJumpFocus = false;
    }

    /// <summary>T-0816c2 (K2): nach einem Sprung den Fokus auf die Abschnittsüberschrift legen (nur bei Sprung, nicht nach jedem Neuaufbau).</summary>
    private bool _settingsJumpFocus;

    /// <returns>false, wenn die Seite dafür neu aufgebaut wird (Stufe „Einfach“ öffnet „Mehr anzeigen“) – dann folgt der Sprung nach dem Aufbau.</returns>
    bool BringSettingsSection(string id)
    {
        if (ActivePageRoot?.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "settings-section-" + id) is not { } sec) return true;
        // „Einfach“ blendet hintere Abschnitte hinter „Mehr anzeigen“ aus – Sprungmarke und Suche öffnen sie dann von selbst
        if (!sec.IsVisible && !_pageMoreOpen.Contains("settings")) { _pageMoreOpen.Add("settings"); Show("settings"); return false; }
        var scroll = sec.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();
        // Abschnitt oben an den sichtbaren Bereich setzen (BringIntoView allein scrollt nur so weit, bis er unten gerade sichtbar ist)
        if (scroll is not null && sec.TranslatePoint(new Point(0, 0), scroll.Content as Visual ?? scroll) is { } at)
            scroll.Offset = new Vector(scroll.Offset.X, Math.Max(0, Math.Min(at.Y - Raster.A8, scroll.Extent.Height - scroll.Viewport.Height)));
        else sec.BringIntoView();
        if (_settingsJumpFocus && sec.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "settings-head-" + id) is { } head)
            head.Focus(Avalonia.Input.NavigationMethod.Tab);
        return true;
    }

    void KeepSettingsOffset(double y)
    {
        if (ActivePageRoot?.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "settings-sections") is not { } secs) return;
        if (secs.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault() is not { } scroll) return;
        scroll.UpdateLayout();
        scroll.Offset = new Vector(scroll.Offset.X, Math.Max(0, Math.Min(y, scroll.Extent.Height - scroll.Viewport.Height)));
    }

    /// <summary>T-0816c (D11, freigegeben 04.12.2026): gewählte Karte mit goldenem Rand (2 px) statt Goldfläche – die Schrift bleibt in der
    /// normalen Textfarbe (Kontrast wie überall auf der Seite, mindestens 4,5 : 1). Bildschirmleser hören „gewählt“.</summary>
    void Picked(Button b, bool on, string label)
    {
        b.Background = Brushes.Transparent; b.Foreground = Text;
        b.BorderBrush = on ? PickedRim() : Edge; b.BorderThickness = new Thickness(on ? 2 : 1);
        if (label.Length > 0) Avalonia.Automation.AutomationProperties.SetName(b, on ? label + " (gewählt)" : label);
        if (on) b.Classes.Add("picked"); else b.Classes.Remove("picked");
        if (on) AddPickedCheck(b);
    }

    /// <summary>T-0816c2 (M2, WCAG 1.4.1): die gewählte Karte ist nicht nur an der Farbe erkennbar – rechts steht ein Häkchen auf einer runden
    /// Fläche in der Randfarbe (wie Windows 11). Fläche gegen Karte mindestens 3 : 1 (siehe <see cref="PickedRim"/>), Häkchen in gemessener Gegenfarbe.</summary>
    void AddPickedCheck(Button b)
    {
        if (b.Content is DockPanel { Name: "picked-row" }) return;
        var rim = PickedRim();
        var rimHex = rim is ISolidColorBrush { Color: var rc } ? $"#{rc.R:X2}{rc.G:X2}{rc.B:X2}" : "#C9A227";
        var mark = GlyphIcons.Symbol("✓", 11, new ImmutableSolidColorBrush(Color.Parse(Trendo.Core.Sys.A11y.TextOn(rimHex))));
        var check = new Border { Name = "picked-check", Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = rim, Child = mark,
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A8, 0, 0, 0) };
        Avalonia.Automation.AutomationProperties.SetAccessibilityView(check, Avalonia.Automation.AccessibilityView.Raw); // „gewählt“ steht schon im Namen des Knopfs
        var inner = b.Content switch
        {
            Control c => c,
            string s => new TextBlock { Text = s, Foreground = Text, VerticalAlignment = VerticalAlignment.Center },
            _ => null,
        };
        b.Content = null;
        DockPanel.SetDock(check, Avalonia.Controls.Dock.Right);
        var row = new DockPanel { Name = "picked-row", Children = { check } };
        if (inner is not null) row.Children.Add(inner);
        b.Content = row;
    }

    /// <summary>Randfarbe der gewählten Karte: die Akzentfarbe, im hellen Modus so weit abgedunkelt, dass sie auf hellen Flächen (bis Weiß)
    /// mindestens 3 : 1 erreicht (WCAG 1.4.11) – z. B. Gold #B8901C auf #F9F9F9 nur 2,8 : 1.</summary>
    IBrush PickedRim()
    {
        if (!ThemeIsLight || Accent is not ISolidColorBrush { Color: var c }) return Accent;
        static string Hex(Color x) => $"#{x.R:X2}{x.G:X2}{x.B:X2}";
        for (var i = 0; i < 16 && Trendo.Core.Sys.A11y.Contrast(Hex(c), "#FFFFFF") < 3.2; i++)
            c = Color.FromRgb((byte)(c.R * 0.9), (byte)(c.G * 0.9), (byte)(c.B * 0.9));
        return new ImmutableSolidColorBrush(c);
    }

    private static readonly List<(string Id, string Label)> DockIds =
        [("start", "Start"), ("files", "Dateien"), ("browser", "Downloads & Links"), ("mail", "E-Mail"), ("ki", "Trendo KI"), ("media", "Medien"), ("settings", "Einstellungen"),
         ("blender", "Blender"), ("unreal", "Unreal"), ("components", "Hinzufügen"), ("code", "Web & App"), ("office", "Office"), ("security", "Sicherheit")];

    private Control OrderList(string prefix, List<(string Id, string Label)> items, List<string> order, Action<List<string>> set)
    {
        var cur = UserSettings.Ordered(items, x => x.Id, order).Select(x => x.Id).ToList();
        var wrap = new WrapPanel();
        foreach (var id in cur)
        {
            var label = items.First(x => x.Id == id).Label;
            Button Arrow(string t, int d) { var b = new Button { Name = $"{prefix}-{id}-{(d < 0 ? "vor" : "zurueck")}", Content = t, Padding = new Thickness(5, 0), FontSize = Schrift.Hilfe }; b.Click += (_, _) => { set(UserSettings.Move(cur, id, d)); SaveSettings(); _settingsOrderOpen = true; _settingsSection = "start"; Show("settings"); }; return SimpleWords.Named(b, d < 0 ? "Nach vorn" : "Nach hinten"); }
            wrap.Children.Add(new Border { Background = Brush.Parse("#22FFFFFF"), CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 3), Margin = new Thickness(0, 0, 6, 6),
                Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { Arrow("◀", -1), new TextBlock { Text = label, Foreground = Text, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center }, Arrow("▶", 1) } } });
        }
        return wrap;
    }
}
