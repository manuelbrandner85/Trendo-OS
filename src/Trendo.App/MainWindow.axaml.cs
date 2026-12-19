using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Trendo.Core;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>Trendo-OS-Desktop nach Designkonzept (docs/design). Zeigt ausschließlich echte Zustände und Messwerte.</summary>
public sealed partial class MainWindow : Window
{
    // Farben: Graphit und Gold (T-0816 D4: Startwerte ohne Blau – ApplyTheme setzt sie je Design)
    private static IBrush Glass = new ImmutableSolidColorBrush(Color.Parse("#B31F1F1F"));
    private static IBrush GlassStrong = new ImmutableSolidColorBrush(Color.Parse("#F51B1B1B"));
    private static IBrush TileBg = new ImmutableSolidColorBrush(Color.Parse("#99303030"));
    private static IBrush Edge = new ImmutableSolidColorBrush(Color.Parse("#2EFFFFFF"));
    private static IBrush Accent = Brush.Parse("#C9A227");
    private static IBrush Muted = new ImmutableSolidColorBrush(Color.Parse("#A3A6AD"));
    private static IBrush Text = new ImmutableSolidColorBrush(Color.Parse("#ECEDEF"));
    private static readonly CultureInfo De = new("de-DE");

    private readonly TrendoCore _core;
    private readonly AppOptions _opt;
    private readonly IToolProbe _probe;
    private readonly DependencyManager _deps;
    private readonly OllamaClient _ollama = new();
    public IProcessRunner Runner { get => _deps.Runner; set => _deps.Runner = value; }
    private readonly TextBlock _kiStatus = new() { Name = "ki-status", Text = "Nicht verbunden", Foreground = SchriftFarbe("#93A4C3"), FontSize = Schrift.Hilfe };
    private readonly Ellipse _kiDot = new() { Width = 8, Height = 8, Fill = Brushes.Gray };
    private readonly TextBox _kiInput = new() { Name = "ki-input", PlaceholderText = "Deine Nachricht an Trendo …", IsEnabled = false, Margin = new Thickness(0, 8, 0, 0) };
    private readonly TextBlock _kiText = new() { Text = "Hallo! Ich bin noch nicht verbunden. Mit „KI einrichten“ installierst du die kostenlose lokale KI – danach kannst du mir Aufgaben geben, Studios öffnen oder Fragen stellen.", Foreground = Brush.Parse(C("#E6EDF7", "#353535")), FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap };
    private readonly Button _kiSetup = new() { Name = "btn-ki-setup", Content = "KI einrichten", Margin = new Thickness(0, 6, 0, 0) };
    private bool _kiConnected; private int _tick;
    private readonly ProgressBar _depProgress = new() { Name = "deps-progress", IsIndeterminate = false, IsVisible = false, Height = 6, Margin = new Thickness(0, 6) };
    private readonly TextBlock _depLog = new() { Name = "deps-log", Foreground = SchriftFarbe("#93A4C3"), FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap };
    private bool _depBusy;
    private readonly SystemMetrics _metrics = new();
    private readonly Grid _center = new();
    private readonly TextBlock _clock = new() { Foreground = Text, FontSize = Schrift.Abschnitt, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _date = new() { Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Right };
    private readonly TextBlock _status = new() { Foreground = Muted, FontSize = Schrift.Hilfe };
    private readonly TextBlock _bellBadge = new() { Foreground = _theme == "hell" ? Brush.Parse("#222222") : Brushes.White, FontSize = Schrift.Leiste, FontWeight = FontWeight.Bold };
    private readonly StackPanel _projectsPanel = new() { Spacing = 6 };
    private readonly TextBox _search = new() { Name = "txt-search", PlaceholderText = "Studios, Dateien und Einstellungen suchen", Height = 36 };
    private readonly TextBlock _weekday = new() { Foreground = Muted, FontSize = Schrift.Text };
    private readonly TextBlock _netDown = new() { Name = "metric-net-down", Foreground = Text, FontSize = Schrift.Text };
    private readonly TextBlock _netUp = new() { Name = "metric-net-up", Foreground = Text, FontSize = Schrift.Text };
    private readonly WrapPanel _pinsPanel = new();
    private Border? _pinCard;
    private bool _kiWired;
    private readonly Dictionary<string, Button> _tabs = new();
    private string _notBuilt = "";
    private IReadOnlyList<StudioEntry> _studios = [];
    public IReadOnlyList<StudioEntry> Studios => _studios;
    private Trendo.Api.LocalApi? _api;
    private Dictionary<string, Func<Control>> _showMap = new();
    private string? _studioFilter;
    private string _studioQuery = "";
    private int _studioRebuild;

    public TrendoCore Core => _core;
    public string CurrentView { get; private set { field = value; SkSeiteWeg(); } } = "";
    public DependencyManager Deps => _deps;

    public MainWindow() : this(new AppOptions(null, null, 0)) { }
    public MainWindow(AppOptions opt)
        : this(new TrendoCore(opt.DataRoot ?? TrendoCore.DefaultDataRoot(), offline: opt.Offline), opt, new DefaultToolProbe()) { }

    public MainWindow(TrendoCore core, AppOptions opt, IToolProbe probe)
    {
        StartupTrace.Mark("window.ctor");
        CalmLook.HookSurfaceChanges(); // T-0816 (Gegenprüfung B2): vor dem Aufbau – auch Knöpfe der ersten Oberfläche bekommen die Akzent-Zustände
        WebViewData.Ensure(core.DataRoot); // T-0784: auch ohne Main (Tests, Bildprüfung) – erste Festlegung im Prozess gilt
        UiThread.Remember(); // T-0771: Hintergrund-Arbeit stellt über diesen Dispatcher zu (siehe UiThread)
        GlyphIcons.Enable(); // D3 (13.11.2026): Zeichen-Knöpfe zeigen Linien-Symbole
        SimpleWords.Enable(); // V3 (T-0663): in „Einfach“ tragen Symbol-Knöpfe ein Wort
        SimpleWords.IsSimple = c => Avalonia.LogicalTree.LogicalExtensions.FindLogicalAncestorOfType<MainWindow>(c) is { } mw && mw.SimpleWordsHere(c);
        FontFamily = UiFont(); // D2: eine Schriftfamilie, einmal ermittelt (eine Liste mit fehlenden Schriften kostet bei jedem Text Zeit)
        _opt = opt; _core = core; _probe = probe;
        // Isolated: nichts außerhalb des Datenordners erkennen (Tests sind unabhängig von installierten Programmen/laufendem Ollama)
        Func<string, bool>? exists = opt.Isolated ? p => Path.GetFullPath(p).StartsWith(Path.GetFullPath(core.DataRoot), StringComparison.OrdinalIgnoreCase) && File.Exists(p) : null;
        _deps = new DependencyManager(core.Audit, new RealProcessRunner(), fileExists: exists) { ConsentFile = Path.Combine(core.DataRoot, "deps-consent.txt"), ToolsFile = Path.Combine(core.DataRoot, "tools.json"), Offline = core.Offline || opt.Isolated }; // Tests laden nie etwas aus dem Internet
        _deps.OllamaUp = opt.Isolated ? () => Task.FromResult(false) : _ollama.IsUpAsync;
        if (opt.Isolated) _deps.ToolsRoot = Path.Combine(core.DataRoot, "werkzeuge"); // Tests richten nie etwas im echten Werkzeugordner ein
        else _deps.LocateVollpaket = VollpaketStart.Find;
        // T-0764 (2. Prüfrunde N-C/N-D): .exe in Trendos eigenen Ordnern (Werkzeuge, Programm, Portable) gelten als vertrauenswürdig – andere startet nur ein Erwachsenen-Profil
        // T-0764 (P3-1): Vertrauen nach Herkunft – Kennungsdatei mit SHA-256 im Programmordner (Werkzeug- und Portable-Ordner) und Trendo selbst; kein reiner Pfadvergleich
        // T-0764 (4. Prüfrunde M1): Vertrauensliste mit HMAC in Trendos Datenbereich („sicherheit“ im Hauptordner – gilt für alle Personen)
        Trendo.Core.Buero.Fremdpfad.Laden(Path.Combine(core.DataRoot, "netzorte.txt")); // T-0830
        var trustDir = Path.Combine(PersonStore.BaseOf(core.DataRoot), "sicherheit");
        Trendo.Core.Sys.ProgramTrust.RegisterStore(_deps.ToolsRoot, trustDir);
        Trendo.Core.Sys.ProgramTrust.RegisterStore(Path.Combine(core.DataRoot, "werkzeuge"), trustDir);
        // T-0764 (5. Prüfrunde M1): keine Übernahme alter Kennungen mehr – ältere Stände richtet ein Erwachsener einmal neu ein
        core.Integrations.TrustedProgramPath = p => string.Equals(p, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)
            || Trendo.Core.Sys.ProgramTrust.Verified(p, [_deps.ToolsRoot, Path.Combine(core.DataRoot, "werkzeuge")]);
        // T-0764 (10. Prüfrunde): Trendos eigene Ordner – das Kinderprofil schreibt dort nie (Dateimanager, Auswahl, Entpacken). Eigene Projekte bleiben frei.
        Trendo.Core.Sys.ProtectedFolders.Protect(PersonStore.BaseOf(core.DataRoot)); Trendo.Core.Sys.ProtectedFolders.Protect(core.DataRoot);
        Trendo.Core.Sys.ProtectedFolders.Protect(_deps.ToolsRoot); Trendo.Core.Sys.ProtectedFolders.Protect(AppContext.BaseDirectory);
        Trendo.Core.Sys.ProtectedFolders.Protect(_deps.VollpaketDir); Trendo.Core.Sys.ProtectedFolders.Protect(Path.GetDirectoryName(Environment.ProcessPath));
        Trendo.Core.Sys.ProtectedFolders.Allow(Path.Combine(core.DataRoot, "projekte"));
        if (_opt.Isolated) Trendo.Core.Sys.ProtectedFolders.Allow(Path.Combine(core.DataRoot, "dateien-test")); // Testordner des Dateimanagers
        // T-0764 (11. Prüfrunde): Freigabeliste für Kinder – bekannte Ordner des Kontos (im Kern) und Trendos eigene Projekte; im Testmodus Test- und Download-Ordner
        if (!_opt.Isolated) Trendo.Core.Sys.ChildWrite.AllowInside(Path.Combine(core.DataRoot, "projekte"));
        else
        {   // 12. Prüfrunde: im Testmodus nur für die Lebensdauer dieses Fensters (kein bleibender globaler Zustand)
            var scopes = new[] { "projekte", "dateien-test", "test-downloads" }.Select(n => Trendo.Core.Sys.ChildWrite.TestScope(Path.Combine(core.DataRoot, n))).ToList();
            Closed += (_, _) => { foreach (var sc in scopes) sc.Dispose(); };
            Trendo.Core.Sys.ProtectedFolders.Allow(Path.Combine(core.DataRoot, "test-downloads"));
        }
        Trendo.Core.MpvSafe.CleanupStale(); // alte mpv-Ordner beendeter Trendo-Läufe
        InitVollpaketOnline(); // ohne Vollpaket: dieselben Pakete vom GitHub-Release
        StartupTrace.Mark("ctor.deps");
        UseSettings(UserSettings.Load(core.DataRoot)); // T-0764 (14. Prüfrunde): Rolle aus der geschützten Quelle
        SimpleWords.AnySimple = ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach; // V3: schneller Ausstieg, wenn „Einfach“ nicht gilt
        if (_settings.LookVersion < 2) { if (_settings.Accent == "#2F86F6") _settings.Accent = "#C9A227"; _settings.LookVersion = 2; } // Dunkel-Gold-Look (02.11.2026): alte Blau-Vorgabe wird Gold
        ApplyTheme(_settings);
        // Felder wurden vor ApplyTheme erzeugt: Schriftfarben nachziehen
        _clock.Foreground = Text; _kiText.Foreground = Brush.Parse(C("#E6EDF7", "#353535")); _kiStatus.Foreground = Muted; _depLog.Foreground = Muted;
        FirstStartDefaults();
        Title = "Trendo OS";
        try { using var ico = Avalonia.Platform.AssetLoader.Open(new Uri("avares://TrendoOS/Assets/logo/trendo.ico")); Icon = new WindowIcon(ico); } catch (Exception) { /* Symbol fehlt: Standard */ }
        Width = 1440; Height = 900; MinWidth = 960; MinHeight = 600;
        Background = Brush.Parse("#121212");

        StartupTrace.Mark("ctor.theme");
        var req = TrendoCore.FindRequirements(AppContext.BaseDirectory);
        _studios = req is null ? [] : StudioCatalog.Friendly(_core.Studios.Load(req, probe));
        StartupTrace.Mark("studios.loaded");

        // T-0224 (Referenzbild 25.10.): Kopfleiste mit KI-Eingabe | linke Spalte 200 · Mitte · rechte Spalte 300, Dock unter der Mitte. Designfläche 1536 × 864, proportional skaliert.
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        root.Children.Add(Wallpaper()); Grid.SetRowSpan(root.Children[^1], 2);
        var ui = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        if (BlurredWallpaper(ui) is { } blur) { root.Children.Add(blur); Grid.SetRowSpan(blur, 2); }
        Grid.SetRowSpan(ui, 2); root.Children.Add(ui);
        StartupTrace.Mark("ctor.wallpaper");
        var topBar = TopBar(); ui.Children.Add(topBar);
        var body = new Grid { Name = "shell", ColumnDefinitions = new ColumnDefinitions("200,*,300"), RowDefinitions = new RowDefinitions("*,Auto"), Margin = new Thickness(8, 4, 8, 4) };
        Grid.SetRow(body, 1); ui.Children.Add(body);
        var left = LeftColumn(); body.Children.Add(left); // T-0816 (D1): Spalten enden über der Leiste, die Leiste bekommt die ganze Breite
        Grid.SetColumn(_center, 1); _center.Margin = new Thickness(12, 0, 12, 0); body.Children.Add(_center);
        var dock = Dock(); Grid.SetColumn(dock, 0); Grid.SetColumnSpan(dock, 3); Grid.SetRow(dock, 1); dock.ZIndex = 5; body.Children.Add(dock);
        var right = RightColumn(); Grid.SetColumn(right, 2); body.Children.Add(right);
        StartupTrace.Mark("ctor.left+dock");
        ApplyOsShell(root, ui, body, topBar, left, right, dock); // Bedienstil wie Windows/Mac/Linux (Trendo bleibt unverändert)
        _deShell = root; _deBars = [topBar, left, right, dock]; // T-0828c: Vorschau im Editor „Desktop-Symbole“
        _shellGrid = body; RefreshDesktopTiles(); // E12: in „Einfach“ bekommt die Mitte den Platz der leeren rechten Spalte
        // Maximiert (Wunsch 02.11.2026): das Studio-Fenster füllt den ganzen Bildschirm – über Kopfleiste, Seitenspalten, Dock und Taskleiste hinweg
        Grid.SetRowSpan(_workArea, 2); _workArea.ZIndex = 30; ui.Children.Add(_workArea);
        _status.IsVisible = false;
        _search.KeyDown += (_, e) => { if (e.Key == Key.Enter) { _query = _search.Text ?? ""; Show("suche"); } };
        WireKi();
        InitSetupOverlay(root);
        InitNewsShow(root);
        InitToasts(root);
        InitTaskCards(root); // G10 (07.11.2026): laufende und wartende KI-Aufträge als Karten
        InitKiProgress(root);
        InitPhoneSurface(root);
        InitCommandPalette(root);
        InitClaudeOperate(); // Claude kennt und bedient jedes Programm, Rechtsklick „✳ Claude fragen“
        if (!opt.Isolated) InitClaudeStages(); // nach der Abo-Pause macht Claude weiter (Etappen)
        if (!opt.Isolated) _ = Task.Run(() => Trendo.Core.Sys.Sichern.Sicherung.ZwischendateienAufraeumen(DateTimeOffset.UtcNow)); // T-0821k2: verwaiste eigene Zwischendateien (älter als 1 Tag) nach einem Absturz
        _ = Task.Run(UmbenennungAufraeumen); // T-0830c: unterbrochenes Umbenennen zurücksetzen
        var scaler = new LayoutTransformControl { Child = root };
        Content = scaler;
        void DoRescale()
        {
            var cs = ClientSize; if (cs.Width <= 0 || cs.Height <= 0) return;
            var k = Math.Clamp(Math.Min(cs.Width / DesignW, cs.Height / DesignH), 0.5, 3.0) * UserSettings.ClampScale(_settings.UiScale);
            scaler.LayoutTransform = Math.Abs(k - 1) < 0.01 ? null : new ScaleTransform(k, k);
            root.Width = cs.Width / k; root.Height = cs.Height / k;
        }
        Rescale = DoRescale;
        PropertyChanged += (_, e) => { if (e.Property == ClientSizeProperty) DoRescale(); };
        DoRescale();

        _showMap = new()
        {
            ["start"] = DesktopView, ["studios"] = StudiosView, ["projects"] = ProjectsView,
            ["approvals"] = ApprovalsView, ["system"] = SystemView, ["apps"] = AppsView, ["ki"] = KiView, ["settings"] = SettingsView, ["components"] = ComponentsView, ["studio-deps"] = StudioDepsView, ["keys"] = KeysView, ["notbuilt"] = NotBuiltView, ["fortschritt"] = ProgressView, ["suche"] = SearchView, ["werkzeuge"] = ToolsView, ["medien"] = MediaView, ["ressourcen"] = ResourcesView, ["office"] = OfficeView, ["brief"] = LetterView, ["akten"] = CasesView, ["akte"] = CaseView, ["ausgabe"] = OutputView, ["briefkoepfe"] = LetterheadsView, ["downloads"] = DownloadsView,
        };
        string[] order = ["start", "studios", "projects", "approvals", "system"];
        for (var i = 0; i < order.Length; i++)
        {
            var key = order[i];
            KeyBindings.Add(new KeyBinding { Gesture = new KeyGesture(Key.D1 + i, KeyModifiers.Control), Command = new RelayCommand(() => Show(key)) });
        }
        StartupTrace.Mark("ctor.layout");
        InitWave1(); InitWave45(); InitWave23(); InitW7(); DedupeRegistries(); ClaudeForgetStoredToken(); StartupTrace.Mark("ctor.initwaves"); _query = opt.Query ?? "";
        InitSetup(opt);
        if (_reopenSection is { } keepSection) { _settingsSection = keepSection; _reopenSection = null; }
        if (Environment.GetEnvironmentVariable("TRENDO_SETTINGS") is { Length: > 0 } settingsSection) _settingsSection = settingsSection;
        if (NeedsSetup(opt)) _wizStep = Math.Clamp(_settings.SetupStep, 0, WizardTitles.Length - 1); // Ersteinrichtung fortsetzen, nicht neu fragen
        if (NeedsSetup(opt) && _settings.SetupStep == 0) EnterSetupFullscreen(); // erster Start: im Vollbild mit Claude und Nutzungsart beginnen
        else if (NeedsSetup(opt)) { _wizFull = true; if (!opt.Isolated) WindowState = WindowState.FullScreen; Show("einrichtung"); } // Einrichtung fortsetzen
        else Show(opt.Page ?? "start");
        StartupTrace.Mark("ctor.show");
        RefreshStatusBar();
        StartupTrace.Mark("ctor.statusbar");

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        timer.Tick += (_, _) => Tick();
        // Uhr sofort; erste Messung (CPU/GPU-Zähler, ~65 ms) erst nach dem ersten Bild
        _clock.Text = DateTime.Now.ToString("HH:mm", De); _weekday.Text = DateTime.Now.ToString("dddd", De); _date.Text = DateLine(DateTime.Now);
        OwnTimer(timer); _ui.Post(Tick, DispatcherPriority.Background); StartupTrace.Mark("ctor.tick");

        if (opt.ApiPort is { } port)
        {
            var reqPath = req;
            _ = Task.Run(async () =>
            {
                try
                {
                    _api = await Trendo.Api.LocalApi.StartAsync(_core, new Trendo.Api.ApiTokens(_core.Secrets), reqPath ?? "", probe, port);
                    _ui.Post(() => { _apiInfo = $" · API: 127.0.0.1:{_api.Port}"; RefreshStatusBar(); });
                }
                catch (Exception ex) { _ui.Post(() => { _apiInfo = $" · API-Fehler: {ex.Message}"; RefreshStatusBar(); }); }
            });
        }
        Opened += OnOpened;
        Closing += (_, _) => { StartupTrace.Mark("window.closing"); StartupTrace.Flush(); foreach (var t in _ownedTimers) t.Stop(); DdAllesZu(); CtAbandonJobs(null, "Trendo geschlossen wurde"); /* T-0810 Korrektur 1 (H1): kein halber Zwischenordner */ if (_reopening) return; _api?.DisposeAsync().AsTask().Wait(2000); _core.Shutdown(); };
        Closed += (_, _) => ReleaseOnClose(); // Fenster nach dem Schließen freigeben (Zeitgeber, statische Ereignisse)
        Program.UiErrorCaught += OnUiErrorCaught; Closed += (_, _) => Program.UiErrorCaught -= OnUiErrorCaught;
        InitLook(root, opt);
        StartupTrace.Mark("window.ready");
    }

    private string _apiInfo = "";
    private readonly List<DispatcherTimer> _ownedTimers = [];
    /// <summary>Timer gehören zum Fenster. Beim Schließen stoppen, sonst bleibt jedes Testfenster samt Hintergrundbild im Speicher.</summary>
    /// <summary>Statische Listen (Suche, KI- und System-Reiter) werden von jedem Fenster befüllt – nach einem Neuaufbau des Fensters stünde alles doppelt da.
    /// Hier bleibt je Schlüssel nur der erste Eintrag (Reihenfolge bleibt).</summary>
    private static void DedupeRegistries()
    {
        static void Keep<T>(List<T> list, Func<T, string> key) { var seen = new HashSet<string>(); list.RemoveAll(x => !seen.Add(key(x))); }
        Keep(ExtraPages, x => x.Key + "|" + x.Title); Keep(KiTabs, x => x.Key); Keep(SysTabs, x => x.Key);
        Keep(KreativTabs, x => x.Item1); Keep(BusinessTabs, x => x.Item1); Keep(FachTabs, x => x.Item1);
        Keep(AlltagTabs, x => x.Key); Keep(NetzTabs, x => x.Key); Keep(DokuTabs, x => x.Key); Keep(ProgTabs, x => x.Key); Keep(BedienTabs, x => x.Key); Keep(QualTabs, x => x.Key);
    }

    private void OwnTimer(DispatcherTimer t) { _ownedTimers.Add(t); t.Start(); }
    private void RefreshStatusBar() =>
        _status.Text = $"Core {_core.Version}{(_core.Offline ? " · OFFLINE" : "")} · Secrets: {_core.Secrets.BackendName} · Audit-Kette: {(_core.Audit.Verify() ? "intakt" : "FEHLER")}{_apiInfo} · Hintergrund: KI-generiert";

    public void Show(string key)
    {
        if (!PhoneTakes(key) && EingabeHaeltWechsel(key)) return; // T-0829f3: Text, der nicht passt, ginge sonst verloren
        var sw = System.Diagnostics.Stopwatch.StartNew();
        if (PhoneTakes(key)) { PresentPhone(key); return; } // vom Handy ausgelöst: auf der Handy-Fläche öffnen, nicht am PC
        if (ZeigenSpaeter(key)) return; // T-0830
        var feld = EingabeVorZeigen(key);
        try { _zeigt++; Zeigen(key, sw); } finally { _zeigt--; }
        EingabeZurueck(feld, false);
    }

    void Zeigen(string key, System.Diagnostics.Stopwatch sw)
    {
        CurrentView = key; PlaceToasts(); // T-0820k (K9)
        double T() { var t = sw.Elapsed.TotalMilliseconds; sw.Restart(); return t; } // Teilzeiten für den Leistungswächter (D1)
        MarkTab(key); MarkSide(key); StartupTrace.Took("page.tabs", T());
        PresentPage(key); StartupTrace.Took("page.present." + key, T());
        NoteRecent(key);
        AfterShow(key); StartupTrace.Took("page.after." + key, T());
        _bellBadge.Text = _core.Approvals.Pending().Count is var n && n > 0 ? n.ToString() : "";
        RefreshProjects(); StartupTrace.Took("page.projects", T());
        StartupTrace.Took("page." + key, StartupTrace.Sum("page.tabs", "page.present." + key, "page.after." + key, "page.projects"));
    }

    private void Tick()
    {
        var now = DateTime.Now;
        _clock.Text = now.ToString("HH:mm", De);
        _weekday.Text = now.ToString("dddd", De);
        _date.Text = DateLine(now);
        if (_tick++ % 5 == 0) { _ = RefreshKi(); RefreshDesk(); }
        // Messung (CPU/GPU-Zähler, Dateisystem, Netzwerk) im Hintergrund, Anzeige danach im UI-Thread (#280)
        if (_sampling) return;
        _sampling = true;
        _ = Task.Run(() =>
        {
            try
            {
                MetricsSnapshot m; (double? UsedGb, double? TotalGb) mem, disk; (double? DownBps, double? UpBps) net;
                lock (_metrics) { m = _metrics.Sample(); mem = _metrics.MemorySize(); disk = _metrics.DiskSize(); net = _metrics.NetworkSpeed(); }
                _ui.Post(() => { _sampling = false; ApplyMetrics(m, mem, disk, net); });
            }
            catch (Exception) { _ui.Post(() => _sampling = false); }
        });
    }

    private bool _sampling;
    private IBrush? _brushHigh, _brushOk;
    private IBrush BrushHigh => _brushHigh ??= new ImmutableSolidColorBrush(Color.Parse(C("#FACC15", "#8A4B00")));
    private IBrush BrushOk => _brushOk ??= new ImmutableSolidColorBrush(Color.Parse(C("#4ADE80", "#166534")));

    private void ApplyMetrics(MetricsSnapshot m, (double? UsedGb, double? TotalGb) mem, (double? UsedGb, double? TotalGb) disk, (double? DownBps, double? UpBps) net)
    {
        _lastCpu = m.CpuPercent; _lastRam = m.RamPercent;
        SetRing("CPU", m.CpuPercent, null);
        SetRing("RAM", m.RamPercent, mem.UsedGb is { } mu && mem.TotalGb is { } mt ? $"{mu:0.0} / {mt:0.0} GB" : null);
        SetRing("SSD", m.DiskPercent, disk.UsedGb is { } du && disk.TotalGb is { } dt ? $"{du:0} / {dt:0} GB" : null);
        SetRing("GPU", m.GpuPercent, m.GpuPercent is null ? "Nicht verfügbar" : m.GpuSource);
        _netDown.Text = net.DownBps is { } down ? "↓ " + Rate(down) : _tick < 2 ? "Messung läuft …" : "Nicht verfügbar";
        _netUp.Text = net.UpBps is { } up ? "↑ " + Rate(up) : _tick < 2 ? "Messung läuft …" : "Nicht verfügbar";
        var vals = new[] { m.CpuPercent, m.RamPercent, m.DiskPercent, m.GpuPercent }.Where(v => v.HasValue).Select(v => v!.Value).ToList();
        var high = vals.Count > 0 && vals.Max() >= 90;
        _sysState.Text = vals.Count == 0 ? "Messung läuft …" : high ? "Hohe Auslastung" : "Alles in Ordnung";
        _sysDot.Fill = _sysState.Foreground = high ? BrushHigh : BrushOk;
        _ecoState.Text = _sysState.Text; _ecoState.Foreground = _sysState.Foreground;
    }

    private static string Rate(double bps) => bps < 1024 ? $"{bps:0} B/s" : bps < 1024 * 1024 ? $"{bps / 1024:0.0} KB/s" : $"{bps / 1024 / 1024:0.0} MB/s";

    /// <summary>Hauptfenster nach vorn holen. Velopack startet den Prozess nach der Installation oft ohne sichtbares Fenster.</summary>
    private bool _revealed;
    public void Reveal()
    {
        var hidden = !IsVisible || WindowState == WindowState.Minimized;
        if (!hidden && _revealed) return;
        var first = !_revealed;
        _revealed = true;
        ShowInTaskbar = true;
        if (!IsVisible) Show();
        if (hidden || first)
        {
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            WindowState = WindowState.Maximized;
            WindowReveal.Force(this);
        }
        Activate();
    }

    /// <summary>T-0830c: Ist Trendo mitten im Umbenennen abgestürzt, liegen Dateien unter Zwischennamen. Beim nächsten Start bekommen sie ihre alten Namen wieder.</summary>
    internal void UmbenennungAufraeumen()
    {
        int n;
        try { n = Trendo.Core.Sys.Renamer.Aufraeumen(CurrentPrincipal, _core.Audit, PhotosUndoDir); }
        catch (Exception e) { _core.Audit.Append("app", "files.rename.zuruecksetzen.fehler", e.Message); return; }
        if (n > 0) _ui.Post(() => Toast(n == 1 ? "Das Umbenennen war unterbrochen. Eine Datei hat ihren alten Namen wieder." : $"Das Umbenennen war unterbrochen. {n} Dateien haben ihre alten Namen wieder."));
    }

    private async void OnOpened(object? s, EventArgs e)
    {
        StartupTrace.Mark("window.opened");
        // D7: sofort schreiben – kommt kein Bild (Fenster verdeckt/minimiert), fehlte die Datei sonst ganz
        StartupTrace.Flush();
        DispatcherTimer.RunOnce(StartupTrace.Flush, TimeSpan.FromSeconds(5));
        Reveal();
        _ui.Post(Reveal, DispatcherPriority.Loaded);
        // erstes gezeichnetes Bild = sichtbarer Start
        RequestAnimationFrame(_ => { StartupTrace.Mark("first.frame"); StartupTrace.Flush(); });
        // KI-Laufzeit im Hintergrund prüfen/starten – blockiert weder Start noch Bildschirmfoto
        if (AppStartup.VelopackFirstRun && !_opt.Isolated) _ = SetupVollpaket(); // T-0222: Programme aus dem Vollpaket gleich nach dem Setup
        else if (!_opt.Isolated && File.Exists(Path.Combine(_deps.ToolsRoot, Vollpaket.PendingMarker))) _ = InstallVollpaketOnline(); // beim letzten Mal ohne Internet: jetzt nachladen
        UpdatesOnStart(); // U1–U6: Fenster nach einem Update zurück, „Was ist neu?“, Startwächter, Suche im Hintergrund
        LockIfNeeded(); // B2/B7: Sperrbildschirm bei PIN/Passwort oder mehreren Personen
        if (!_opt.Isolated && _settings.PhoneAutoStart) _ = PhoneAutoStartAsync(); // verbundene Handys erreichen Trendo gleich nach dem Start
        if (!_opt.Isolated && !_core.Offline) _ = RefreshOpenRouterAsync(); // C1: Liste der kostenlosen Internet-KIs täglich aktuell halten
        var ollama = EnsureOllamaRunning();
        if (!_opt.Isolated && !_core.Offline) _ = AutoModelsAfter(ollama); // freie KI-Modelle ohne Klick nachladen
        if (!_opt.Isolated) _ = ScanKiAfter(ollama); // Befund 27.10.2026: KI-Quellen sofort kennen, sonst bleiben die Lade-Knöpfe grau
        if (_opt.KiAsk is { } q)
        {
            await ollama;
            await RefreshKi();
            if (_kiConnected) await AskKi(q);
        }
        if (_opt.ScreenshotPath is { } path)
        {
            await Task.Delay(2500);
            await _ui.InvokeAsync(() => SaveScreenshot(path));
            _core.Audit.Append("app", "app.screenshot", Path.GetFileName(path));
        }
        if (_opt.AutoExitSeconds > 0) { await Task.Delay(TimeSpan.FromSeconds(_opt.AutoExitSeconds)); Close(); }
    }

    private void SaveScreenshot(string path)
    {
        // Effekte (Schatten/Glow) werden bei DPI-Skalierung im Offscreen-Render falsch zwischengespeichert → logische Auflösung.
        var size = new PixelSize((int)Bounds.Width, (int)Bounds.Height);
        using var bmp = new RenderTargetBitmap(size, new Vector(96, 96));
        bmp.Render(this);
        bmp.Save(path, new PngBitmapEncoderOptions());
    }

    // ======================= Design-Bausteine (nach Konzept) =======================
    /// <summary>Früher ein Farbverlauf; seit der Vorgabe 13.11.2026 („nicht KI-generiert“) eine ruhige, einfarbige Fläche aus der dunkleren Farbe.</summary>
    static FontFamily? _uiFont;
    /// <summary>D2 (13.11.2026): Systemschrift wie in Windows 11 – die erste vorhandene aus Segoe UI Variable, Segoe UI, Inter, Noto Sans.</summary>
    public static FontFamily UiFont()
    {
        if (_uiFont is not null) return _uiFont;
        var have = FontManager.Current.SystemFonts.Select(f => f.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var n in (string[])["Segoe UI Variable Text", "Segoe UI Variable", "Segoe UI", "Inter", "Noto Sans"])
            if (have.Contains(n)) return _uiFont = new FontFamily(n);
        return _uiFont = FontFamily.Default;
    }

    private static IBrush Grad(string a, string b) => new SolidColorBrush(Calm(Color.Parse(b)));
    /// <summary>Echter Verlauf für die Stile Windows/Mac/Linux (sollen wie das Original aussehen); der Ruhe-Durchgang lässt ihn stehen.</summary>
    private static IBrush OsGrad(string a, string b) => CalmLook.Keep(new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
        GradientStops = { new GradientStop(Color.Parse(a), 0), new GradientStop(Color.Parse(b), 1) } });

    /// <summary>Farbe dämpfen: weniger Sättigung, gleiche Richtung – Farben bleiben erkennbar, wirken aber nicht grell.</summary>
    static Color Calm(Color c, double keep = 0.55)
    {
        var grey = (c.R * 0.3 + c.G * 0.59 + c.B * 0.11);
        byte M(byte v) => (byte)Math.Clamp(grey + (v - grey) * keep, 0, 255);
        return Color.FromArgb(c.A, M(c.R), M(c.G), M(c.B));
    }

    /// <summary>Vektor-Icon (Material Design Icons). Leuchten gibt es nicht mehr (Vorgabe 13.11.2026), der Parameter bleibt für bestehende Aufrufe.</summary>
    private static Control Ico(string data, double size, IBrush fill, string? glow = null) =>
        new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(data), Fill = fill, Stretch = Stretch.Uniform, Width = size, Height = size };

    /// <summary>Symbolfeld (Seitenleiste, Schnellzugriff, Projekte, Studios): neutrale Fläche mit Linien-Symbol.
    /// T-0816c (D3): einfarbig (hellgrau bzw. im hellen Modus dunkelgrau) statt in sechs Farben – Farbe gibt es nur für Status. Die Farbwerte
    /// <paramref name="c1"/>/<paramref name="c2"/> bleiben als Parameter für bestehende Aufrufe; eine ausdrücklich übergebene Schrift (<paramref name="fg"/>) gilt weiter.</summary>
    private static Border Chip(string data, string c1, string c2, double size = 26, double icon = 0.58, IBrush? fg = null) => new()
    {
        Width = size, Height = size, CornerRadius = new CornerRadius(Math.Max(4, size * 0.18)), Background = Brush.Parse(_theme == "hell" ? "#FFEDEEF1" : "#FF2C2D31"),
        BorderBrush = Brush.Parse(_theme == "hell" ? "#1A000000" : "#14FFFFFF"), BorderThickness = new Thickness(1),
        Child = Ico(data, size * icon, fg is null || ReferenceEquals(fg, Brushes.White) ? CalmInk : fg),
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
    };

    /// <summary>Kartenkopf „Alle Studios“: Studio-Symbol (zentrale Karte StudioIcons) + Name.</summary>
    private Control CardHead(string id, string name)
    {
        var t = new TextBlock { Text = name, Foreground = Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        if (StudioIcons.For(id) is not { } si) return t;
        var chip = Chip(si.Path, si.C1, si.C2, 38, 0.6); chip.Name = "studio-icon-" + id; chip.Margin = new Thickness(0, 0, 10, 4);
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { chip, t } };
        Grid.SetColumn(t, 1); return g;
    }

    private static Border Panel(Control c, double pad = 12) => new()
    {
        Background = Glass, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(pad), Child = c, Margin = new Thickness(0, 0, 0, 10),
    };
    /// <summary>P2 (13.11.2026), T-0816b (D5): feste Schriftstufen 12 · 13 · 15 · 18 · 24 · 32 aus <see cref="Schrift"/>, Überschriften halbfett statt fett.</summary>
    internal static double Step(double size) => Schrift.Stufe(size);
    private static TextBlock H(string t, double size = Schrift.Zwischentitel) => new() { Text = t, Foreground = Text, FontSize = Step(size), FontWeight = FontWeight.SemiBold };
    /// <remarks>T-0816b (D5): auch Studios, die 10,5 oder 11,5 übergeben, landen auf der Skala.</remarks>
    private static TextBlock P(string t, IBrush? c = null, double size = Schrift.Hilfe) => new() { Text = t, Foreground = c ?? Muted, FontSize = Step(size), TextWrapping = TextWrapping.Wrap, LineHeight = Math.Round(Step(size) * 1.45) };
    private static Button Flat(string name, Control content, string? automation = null)
    {
        var b = new Button { Name = name, Content = content, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(8, 5), IsTabStop = true, CornerRadius = new CornerRadius(8) };
        if (automation is not null) Avalonia.Automation.AutomationProperties.SetName(b, automation);
        return b;
    }
    private static Button SmallOutline(string name, string label)
    {
        var b = new Button { Name = name, Padding = new Thickness(10, 3), FontSize = Schrift.Hilfe, Foreground = Text, Background = Brush.Parse("#33373737"), BorderBrush = Brush.Parse("#664C8DFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6),
            Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { Ico(Mdi.ChevronRight, 10, Accent), new TextBlock { Text = label, FontSize = Schrift.Hilfe, Foreground = Text } } } };
        return b;
    }
    private static TextBlock Glyph(string glyph, double size = 18) => new() { Text = glyph, FontSize = size, HorizontalAlignment = HorizontalAlignment.Center };

    /// <summary>Trendo-Logo C „Gold-Orbit“ (<see cref="TrendoLogo"/>, fotorealistisches Emblem auf Kachel, 64×64).</summary>
    internal static Control Logo(double size, bool glow = false, bool tile = true)
    {
        var box = new Viewbox { Name = "trendo-logo", Width = size, Height = size, Stretch = Stretch.Uniform, Child = TrendoLogo.Build(tile) };
        // Logo bleibt, aber ohne Leuchten (Vorgabe 13.11.2026)
        ToolTip.SetTip(box, "Trendo-Logo");
        return box;
    }

    private Control? BlurredWallpaper(Visual mask)
    {
        // Nur im Stil Trendo: Windows-, Mac- und GNOME-Stil haben keine Glasflächen – sonst lag die verschwommene Kopie als milchiges Viereck über dem Hintergrund (05.11.2026)
        if (_settings.Theme == "kontrast" || LowPower || OsStyle) return null;
        try
        {
            // Glas: Unschärfe wird einmal vorab berechnet (Start/Bildwechsel), nicht mehr live pro Bild.
            var img = _blurImg; img.Stretch = Stretch.UniformToFill; img.HorizontalAlignment = HorizontalAlignment.Center; img.VerticalAlignment = VerticalAlignment.Center;
            img.Source = BlurredWallpaperBitmap(_wallName);
            var brush = new VisualBrush { Visual = mask, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, TileMode = TileMode.None };
            // Quelle/Ziel absolut auf die Fläche der Oberfläche festlegen – sonst verschiebt überstehender Inhalt (Glow) die Maske
            void Fit() { var b = mask.Bounds; if (b.Width > 0) brush.SourceRect = brush.DestinationRect = new RelativeRect(0, 0, b.Width, b.Height, RelativeUnit.Absolute); }
            mask.PropertyChanged += (_, e) => { if (e.Property == BoundsProperty) Fit(); };
            return new Border { Name = "backdrop-blur", ClipToBounds = true, IsHitTestVisible = false, Child = img, OpacityMask = brush };
        }
        catch { return null; }
    }

    private Control Wallpaper()
    {
        var grid = new Grid();
        _wallImg.Source = LoadWallpaper(_wallName = _settings.CurrentWallpaper(DateTime.Now));
        _wallImg.Stretch = Stretch.UniformToFill; _wallImg.HorizontalAlignment = HorizontalAlignment.Center; _wallImg.VerticalAlignment = VerticalAlignment.Center;
        _wallImg.IsVisible = _settings.Theme != "kontrast";
        grid.Children.Add(_wallImg);
        grid.Children.Add(new Border { Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(0, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.Parse("#26000000"), 0), new GradientStop(Color.Parse("#00000000"), 0.35), new GradientStop(Color.Parse("#0D000000"), 0.7), new GradientStop(Color.Parse("#4D000000"), 1) } } }); // T-0816 (D4): neutral abdunkeln (Lesbarkeit), kein Blaustich
        return grid;
    }

    // ---------- Suchbereiche (früher die linke Leiste; die Fläche selbst bleibt leer) ----------
    private static readonly (string Label, string Icon, string C1, string C2, string Filter)[] Categories =
    [
        ("Alle Studios", StudioIcons.Areas["area-all"].Path, StudioIcons.Areas["area-all"].C1, StudioIcons.Areas["area-all"].C2, ""), ("Online Business", StudioIcons.Areas["area-online"].Path, StudioIcons.Areas["area-online"].C1, StudioIcons.Areas["area-online"].C2, "STUDIO-ONLINE"),
        ("3D & Games", StudioIcons.Areas["area-games"].Path, StudioIcons.Areas["area-games"].C1, StudioIcons.Areas["area-games"].C2, "CORE-05|CORE-06"), ("Kreativ & Medien", StudioIcons.Areas["area-kreativ"].Path, StudioIcons.Areas["area-kreativ"].C1, StudioIcons.Areas["area-kreativ"].C2, "CORE-08|SPEC-15"),
        ("Office & Dokumente", StudioIcons.Areas["area-office"].Path, StudioIcons.Areas["area-office"].C1, StudioIcons.Areas["area-office"].C2, "SYS-10"), ("Briefstudio", StudioIcons.Areas["area-brief"].Path, StudioIcons.Areas["area-brief"].C1, StudioIcons.Areas["area-brief"].C2, "STUDIO-LETTER"),
        ("Kommunikation", StudioIcons.Areas["area-komm"].Path, StudioIcons.Areas["area-komm"].C1, StudioIcons.Areas["area-komm"].C2, "SYS-09"), ("Tools & Entwickler", StudioIcons.Areas["area-tools"].Path, StudioIcons.Areas["area-tools"].C1, StudioIcons.Areas["area-tools"].C2, "CORE-07|X-06|X-03"),
        ("System & Sicherheit", StudioIcons.Areas["area-sicher"].Path, StudioIcons.Areas["area-sicher"].C1, StudioIcons.Areas["area-sicher"].C2, "CORE-11|SYS-13|SPEC-12"), ("KI Assistent", StudioIcons.Areas["area-ki"].Path, StudioIcons.Areas["area-ki"].C1, StudioIcons.Areas["area-ki"].C2, "CORE-02|CORE-03|CORE-12"),
    ];

    /// <summary>Frühere Startkacheln: Reihenfolge in den Einstellungen, die Fläche selbst bleibt ruhig.</summary>
    private static readonly (string Id, string Title, string Sub, string Icon, string C1, string C2, string Glow)[] FeaturedStudios =
    [
        ("STUDIO-ONLINE-BUSINESS-01", "Online Business", "Gründen & Verkaufen", Mdi.RocketLaunch, "#7FD3FF", "#3F6BFF", "#3F8BFF"),
        ("STUDIO-LETTER-01", "Briefstudio", "Briefe, Ämter & Recht", Mdi.FileDocumentEdit, "#FFD39A", "#F08A3C", "#F0A050"),
        ("CORE-05", "3D Studio", "Blender & Assets", Mdi.CubeOutline, "#8FB8FF", "#3D5BFF", "#4D6BFF"),
        ("CORE-06", "Game Studio", "Unreal Engine 5", Mdi.Unreal, "#FFFFFF", "#C9D6EA", "#9FB8FF"),
        ("SYS-10", "Office Studio", "Dokumente & Tabellen", Mdi.FileDocumentOutline, "#F2F6FF", "#B8C7E6", "#8FB0FF"),
        ("CORE-02", "KI Studio", "Trendo Assistent", Mdi.Brain, "#8FD8FF", "#2F86F6", "#2F9BFF"),
        ("CORE-08", "Medien Studio", "Video, Audio, Grafik", Mdi.PlayBox, "#FF6FB5", "#7C4DFF", "#C04DFF"),
        ("CORE-07", "Web & App Studio", "Full-Stack Entwicklung", Mdi.CodeTags, "#7FD3FF", "#2F86F6", "#2F9BFF"),
        ("CORE-11", "Security Studio", "Schutz & Privatsphäre", Mdi.ShieldCheck, "#9CF5A8", "#22B35E", "#2FD07A"),
    ];

    private Button Quiet(string name, string label, Action go, string? icon = null)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        if (icon is not null) row.Children.Add(Ico(icon, 16, Muted));
        row.Children.Add(new TextBlock { Text = label, Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center });
        var b = Flat(name, row, label);
        b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left;
        b.Padding = new Thickness(10, 5); b.Click += (_, _) => go();
        return b;
    }

    /// <summary>„Di, 21. Okt. 2026“ wie in der Kopfleiste der Referenz.</summary>
    /// <summary>Sparsames Leistungsprofil (T-0107): selbst gewählt oder automatisch auf ARM (Raspberry Pi).</summary>
    /// <summary>TRENDO_PROFILE=pi bzw. voll (#268) übersteuert die Einstellung, etwa für das Pi-Image.</summary>
    public bool LowPower => Environment.GetEnvironmentVariable("TRENDO_PROFILE")?.Trim().ToLowerInvariant() switch
    {
        "pi" => true,
        "voll" => false,
        _ => _settings.IsLowPower(System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture is System.Runtime.InteropServices.Architecture.Arm64 or System.Runtime.InteropServices.Architecture.Arm),
    };
    /// <summary>Keine Animationen: „Bewegung reduzieren“ oder sparsames Profil.</summary>
    private bool Motionless => _settings.ReduceMotion || LowPower;

    private static string DateLine(DateTime d) => d.ToString("ddd", De).TrimEnd('.') + ", " + d.ToString("d. MMM yyyy", De);

    private void MarkTab(string key)
    {
        foreach (var (k, b) in _tabs)
        {
            var on = k == key;
            b.Background = on ? Brush.Parse(C("#2EFFFFFF", "#14000000")) : Brushes.Transparent;
            b.BorderBrush = Brushes.Transparent; // T-0816 (D4): gewählter Eintrag ruhig hinterlegt, ohne blauen Rand
            b.BorderThickness = new Thickness(on ? 1 : 0);
        }
    }

    private void MarkSide(string key)
    {
        if (_sideStart is null) return;
        _sideStart.Background = key == "start" ? Brush.Parse(C("#2EFFFFFF", "#14000000")) : Brushes.Transparent; // T-0816 (D4): kein Goldverlauf mehr, gleiche ruhige Markierung wie die anderen Einträge
    }

    private static TextBlock Badge(StudioEntry? st)
    {
        var txt = st is null ? "" : StudioRegistry.FriendlyLabel(st.Capability) ?? "";
        var col = st?.Capability switch { Capability.Ready => "#4ADE80", Capability.Blocked => "#FACC15", _ => "#93A4C3" };
        return new TextBlock { Text = txt, IsVisible = txt.Length > 0, Foreground = Brush.Parse(col), FontSize = Schrift.Hilfe, Opacity = 0.9, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 1, 0, 0) };
    }

    // ---------- Schwebende Widgets: Uhr, echte Messwerte, eigene Projekte, selbst angeheftete Studios ----------
    private readonly TextBlock _sysState = new() { Name = "sys-state", Text = "…", Foreground = SchriftFarbe("#4ADE80"), FontSize = Schrift.Hilfe };
    private readonly Ellipse _sysDot = new() { Width = 9, Height = 9, Fill = Brush.Parse("#4ADE80") };

    /// <summary>Nur Studios, die der Besitzer selbst angeheftet hat. Ohne Auswahl bleibt die Fläche leer.</summary>
    private void RefreshPins()
    {
        _pinsPanel.Children.Clear();
        foreach (var id in _settings.PinnedStudios.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var known = StudioCatalog.For(id) is not null || _studios.Any(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));
            if (!known) continue;
            var name = StudioCatalog.NameOf(id, _studios.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase))?.Name ?? id);
            var icon = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(12), Background = Brush.Parse(C("#334A4A4A", "#E6FFFFFF")), HorizontalAlignment = HorizontalAlignment.Center, Child = CalmGlyph(id, 20) };
            // Gegenprüfung B1: ganzer Name, darf umbrechen – nie senkrecht abgeschnitten oder mit „…“ gekürzt
            var label = new TextBlock { Text = name, Foreground = Text, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
            WholeWords(label, 84 - 2 * 2 - 2 * 1); // Kachel 84 − Innenabstand − Rand
            var b = new Button { Name = "desk-pin-" + id, Background = Brushes.Transparent, Padding = new Thickness(2), Margin = new Thickness(2), Width = 84, HorizontalContentAlignment = HorizontalAlignment.Stretch /* volle Kachelbreite für den Namen – zentriert gab Avalonia ihm nur die gerundete Breite der längsten Zeile und trennte „Präsentatione/n“ */, Content = new StackPanel { Spacing = 4, Children = { icon, label } } };
            Avalonia.Automation.AutomationProperties.SetName(b, name);
            var sid = id; var sname = name;
            b.Click += async (_, _) => await ActivateOrOpenStudio(sid, sname);
            _pinsPanel.Children.Add(b);
        }
        if (_pinCard is not null) _pinCard.IsVisible = _pinsFit && _pinsPanel.Children.Count > 0;
        RenderTaskbar(); // T-0816 (D1): Anheften/Lösen zeigt sich sofort in der Leiste
        Rescale?.Invoke();
    }

    // ---------- Dock: nur vorhandene Programme ----------
    private sealed record DockApp(string Id, string Icon, string C1, string C2, string Label, Func<string?> Target, IBrush? Fg = null);

    private bool ProgramInstalled(string id) => id switch
    {
        "files" => true,
        "browser" => Browsers.Find().Count > 0 || new[] { "google-chrome", "google-chrome-stable", "chromium", "chromium-browser", "firefox", "microsoft-edge" }.Any(n => Cli.Find(n) is not null),
        "mail" => new[] { "thunderbird", "evolution" }.Any(n => Cli.Find(n) is not null),
        "blender" or "unreal" => true, // Sichtbarkeit hängt am aufgelösten Pfad
        _ => false,
    };

    private Control Dock()
    {
        string? Tool(string id) { var c = DependencyCatalog.Get(id); return _deps.Integrated(id) ?? _deps.ResolvePath(c); }
        var apps = new List<DockApp>
        {
            new("files", Mdi.Folder, "#FFD54F", "#F9A825", "Dateien", () => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
            new("browser", Mdi.Web, "#4FC3F7", "#1565C0", "Downloads & Links", () => _core.Offline ? null : "https://github.com/manuelbrandner85/Trendo-OS"),
            new("mail", Mdi.Email, "#42A5F5", "#1565C0", "E-Mail", () => _core.Offline ? null : "mailto:"),
            new("ki", Mdi.StarFourPoints, "#5C9DFF", "#283593", "Trendo KI", () => null),
            new("media", Mdi.Image, "#64B5F6", "#1E40AF", "Medien", () => null),
            new("settings", Mdi.Cog, "#90A4AE", "#455A64", "Einstellungen", () => null),
            new("blender", Mdi.Blender, "#FFB74D", "#EF6C00", "Blender", () => Tool("blender")),
            new("unreal", Mdi.Unreal, "#FFFFFF", "#CFD8DC", "Unreal Engine", () => Tool("unreal")),
            new("components", Mdi.Cart, "#4DD0E1", "#00838F", "Hinzufügen – Programme, KI, GitHub", () => null),
            new("code", Mdi.CodeTags, "#64B5F6", "#1565C0", "Webseite bauen", () => null),
            new("office", Mdi.FileDocument, "#ECEFF1", "#B0BEC5", "Texte & Tabellen", () => null, Brush.Parse("#37474F")),
            new("security", Mdi.ShieldCheck, "#66BB6A", "#1B5E20", "Daten schützen", () => null),
        };
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
        _dockApps = [.. UserSettings.Ordered(apps, x => x.Id, _settings.DockOrder).Where(x => !_settings.HiddenTiles.Contains("dock-" + x.Id))];
        foreach (var a in UserSettings.Ordered(apps, x => x.Id, _settings.DockOrder).Where(x => !_settings.HiddenTiles.Contains("dock-" + x.Id)))
        {
            var installed = a.Id switch
            {
                "files" => true,
                "browser" => ProgramInstalled("browser"),
                "mail" => ProgramInstalled("mail"),
                "blender" => a.Target() is not null,
                "unreal" => a.Target() is not null,
                _ => true, // eingebaute Trendo-Bereiche
            };
            // Wunsch 03.11.2026: fotorealistische Symbole; T-0816c (D3): Standard „Schlicht“ (Linien-Symbol auf Graphit), „Foto“ wählbar
            var b = new Button { Name = "dock-" + a.Id, Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), IsVisible = installed, Content = DockFace(a.Id, a.Icon, () => Ico(a.Icon, 30, a.Fg ?? Grad(a.C1, a.C2), a.C2)) };
            ToolTip.SetTip(b, a.Label); Avalonia.Automation.AutomationProperties.SetName(b, a.Label);
            ToolTip.SetPlacement(b, Avalonia.Controls.PlacementMode.Top); ToolTip.SetVerticalOffset(b, -6);
            b.Click += async (_, _) =>
            {
                // Gegenprüfung S3/S4: ist das Fenster dieses Programms offen, wirkt der Knopf wie sein Leisten-Eintrag (nach vorn holen, minimieren, wiederherstellen)
                if (_dockMergedWin.TryGetValue(a.Id, out var mwid) && Windows.Get(mwid) is not null) { TaskbarClick(mwid); return; }
                switch (a.Id)
                {
                    case "ki": Show("ki"); break;
                    case "files" when OsStyle: Show("dateien"); break; // Explorer/Finder/Dateien im Stil des Systems
                    case "browser": Show("downloads"); break;
                    case "media": await OpenStudio("CORE-08", "Videos & Fotos bearbeiten"); break;
                    case "settings": Show("settings"); break;
                    case "components": OpenAddHub(); break; // A1: ein Ort für alles, was man hinzufügen kann
                    case "code": await OpenStudio("CORE-07", "Webseite bauen"); break;
                    case "office": Show("office"); break;
                    case "security": await OpenStudio("CORE-11", "Daten schützen"); break;
                    case "blender": if (a.Target() is { } bl) LaunchAs(bl); break;
                    case "unreal": if (a.Target() is { } ue) LaunchAs(ue); break;
                    default:
                        if (a.Target() is { } t) LaunchAs(t);
                        break;
                }
            };
            if (a.Id is "browser" or "mail" && _core.Offline) { b.IsEnabled = false; ToolTip.SetTip(b, $"{a.Label} – offline deaktiviert"); }
            if (!installed) b.IsEnabled = false;
            // T-0816 (Gegenprüfung S4): ein offenes Fenster dieses Programms steht nicht doppelt in der Leiste – der feste Knopf bekommt den Strich
            var fixedMark = new Border { Name = "dock-" + a.Id + "-mark", Height = 3, Width = 6, CornerRadius = new CornerRadius(1.5), IsVisible = false, IsHitTestVisible = false,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
            var fixedFace = (Control)b.Content!; b.Content = null;
            b.Content = new Grid { Width = 48, Height = 48, Children = { fixedFace, fixedMark } };
            _dockMarks[a.Id] = fixedMark;
            DockWord(b, DockWords.GetValueOrDefault(a.Id, a.Label)); // V-19 (T-0684): Wort unter dem Symbol
            DockLift(b); bar.Children.Add(b); _dockButtons[a.Id] = b;
        }
        RefreshDockWebApps(); // WhatsApp, Telegram … mit Original-Symbol
        var trash = new Button { Name = "dock-trash", Width = 48, Height = 48, Padding = new Thickness(0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), Content = DockFace("trash", Mdi.Delete, () => Ico(Mdi.Delete, 28, Grad("#ECEFF1", "#90A4AE"))) };
        DockWord(trash, "Papierkorb");
        DockLift(trash); _dockButtons["trash"] = trash;
        ToolTip.SetTip(trash, "Papierkorb"); Avalonia.Automation.AutomationProperties.SetName(trash, "Papierkorb");
        ToolTip.SetPlacement(trash, Avalonia.Controls.PlacementMode.Top); ToolTip.SetVerticalOffset(trash, -6);
        trash.Click += (_, _) => LaunchAs(OperatingSystem.IsWindows() ? "shell:RecycleBinFolder" : "trash://");
        trash.IsVisible = CanManageSoftware; // T-0764 (5. Prüfrunde N3): Papierkorb im Windows-Explorer – im Kinderprofil ausgeblendet (gelöschte Dateien zeigt Trendos Dateimanager)
        Border Sep() => new() { Width = 1, Height = 32, VerticalAlignment = VerticalAlignment.Center, Background = Brush.Parse(C("#26FFFFFF", "#1F000000")) };
        var webSep = Sep(); webSep.Bind(IsVisibleProperty, _dockWeb.GetObservable(IsVisibleProperty));
        var taskSep = Sep(); taskSep.Bind(IsVisibleProperty, _taskbar.GetObservable(IsVisibleProperty));
        _dockFixed = bar; _dockMore = DockMoreButton();
        // T-0816 (D1): angeheftete Studios und offene Fenster stehen in der Leiste selbst (keine schwebende zweite Reihe); „Weitere“ nimmt auf, was nicht passt
        var row = new StackPanel { Name = "dock-row", Orientation = Orientation.Horizontal, Spacing = 8, Children = { DockWord(StartButton(), "Start"), Sep(), bar, webSep, _dockWeb, taskSep, _taskbar, _dockMore, Sep(), trash } };
        // S3 (13.11.2026): Leiste als ruhige, fast deckende Fläche – kein Rauchglas-Verlauf, keine Lichtkante, kein Goldrand
        var dockBar = new Border
        {
            Name = "dock-bar", Background = Brush.Parse(C("#F21C1D20", "#F5F7F8FA")), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8, 10, 6), BorderThickness = new Thickness(1),
            BorderBrush = Brush.Parse(C("#2EFFFFFF", "#26000000")),
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 6), Child = row,
            BoxShadow = BoxShadows.Parse("0 6 18 0 #66000000")
        };
        _dockBarBorder = dockBar;
        _taskbar.IsVisible = false;
        // Die Fläche unter der Mitte gibt die Breite vor; die Leiste selbst bleibt mittig und wird nie breiter als diese Fläche
        var host = new Panel { Name = "dock-host", Children = { dockBar } };
        host.SizeChanged += (_, e) => { _dockAvail = e.NewSize.Width; FitDock(); };
        dockBar.AttachedToVisualTree += (_, _) => _ui.Post(FitDock, DispatcherPriority.Loaded);
        return host;
    }

    private static Border ShellCard(Control child) => new()
    {
        Background = Glass, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18),
        Padding = new Thickness(14, 12), Child = child, BoxShadow = BoxShadows.Parse("0 12 32 0 #66000818"),
    };

    private void WireKi()
    {
        if (_kiWired) return;
        _kiWired = true;
        _kiSetup.Click += (_, _) => Show("components");
        _kiInput.KeyDown += async (_, e) => { if (e.Key == Key.Enter && !string.IsNullOrWhiteSpace(_kiInput.Text)) { e.Handled = true; await AskKi(_kiInput.Text!); } };
    }

    private static Control Pos(Control c, int col) { Grid.SetColumn(c, col); return c; }

    private void NotBuilt(string what) { _notBuilt = what; _core.Audit.Append(Principal.LocalOwner.Name, "ui.not_built", what); Show("notbuilt"); }
    private Control NotBuiltView() => Page(_notBuilt, P($"{_notBuilt}: noch nicht gebaut. Diese Funktion ist genehmigt, aber noch nicht implementiert.", Text));


    // ---------- Inhaltsansichten (im Glaspanel) ----------
    /// <summary>Modul einer Studio-Seite: PageModules (RegisterTab), sonst StudioPages. Brief und Dokumente sind die Einstiege aus PageForStudio.</summary>
    private string? StudioIdForPage(string key)
    {
        if (string.Equals(key, "programmkatalog", StringComparison.OrdinalIgnoreCase)) return null; // eigene Systemseite, kein Studio-Kopf
        if (PageModules.TryGetValue(key, out var fromPage)) return fromPage;
        foreach (var (id, page) in StudioPages)
            if (string.Equals(page, key, StringComparison.OrdinalIgnoreCase)) return id;
        if (key is "brief" or "akten" or "akte" or "ausgabe" or "briefkoepfe") return "STUDIO-LETTER-01";
        if (string.Equals(key, "office", StringComparison.OrdinalIgnoreCase)) return "SYS-10";
        return null;
    }

    private string StudioHeading(string fallback)
    {
        if (CurrentView == "studio-deps" && _depStudio.Length > 0)
            return StudioCatalog.NameOf(_depStudio, string.IsNullOrWhiteSpace(_depStudioTitle) ? fallback : _depStudioTitle);
        if (PageOwnName(CurrentView) is { } own) return own; // V-10 (T-0684): Seite mit eigenem Namen heißt im Kopf wie im Fenstertitel
        return StudioIdForPage(CurrentView) is { } id ? StudioCatalog.NameOf(id, fallback) : fallback;
    }

    /// <summary>Seite gehört zu einem konkreten Studio-Arbeitsbereich (nicht zu Einstellungen, Start oder der Übersicht).</summary>
    private bool IsStudioWorkspace(string key) =>
        PageModules.ContainsKey(key)
        || key is "brief" or "akten" or "akte" or "ausgabe" or "briefkoepfe" or "office"
        || StudioPages.Any(kv => string.Equals(kv.Value, key, StringComparison.OrdinalIgnoreCase));

    /// <param name="pageHead">false (T-0686, V-01): ohne Kopfkarte – Programme mit offenem Dokument nennen Namen und Speicherstand in ihrer eigenen schmalen Kopfzeile.</param>
    /// <param name="top">T-0816c2 (K2): fester Bereich über dem Bildlaufbereich (z. B. Sprungmarken der Einstellungen) – der Seitenkopf steht dann mit darüber.</param>
    private Control Page(string title, Control content, Control? dock = null, bool pageHead = true, Control? top = null)
    {
        SimplifyPage(CurrentView, content); // Stufe „Einfach“: Rest hinter „Mehr anzeigen“
        var head = FocusMode || !pageHead ? new Panel() : PageHead(title);
        var sp = new StackPanel { Spacing = 8, Children = { Readable(content) } };
        Detach(_hintHost); sp.Children.Insert(0, _hintHost);
        if (top is null) sp.Children.Insert(0, head);
        Control scroll = new ScrollViewer { Content = sp };
        if (top is not null)
        {
            var fixedTop = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 8), Children = { head, Readable(top) } };
            var withTop = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
            withTop.Children.Add(fixedTop); Grid.SetRow(scroll, 1); withTop.Children.Add(scroll);
            scroll = withTop;
        }
        if (dock is null) return Panel(scroll, 12); // T-0816b (D6): schlanker Rand, mehr Platz für den Inhalt
        Detach(dock); dock.Margin = new Thickness(0, 10, 0, 0);
        var grid = new Grid { RowDefinitions = new RowDefinitions("*,Auto") };
        grid.Children.Add(scroll); Grid.SetRow(dock, 1); grid.Children.Add(dock);
        return Panel(grid, 12);
    }

    /// <summary>Seite ohne äußeres Scrollen: Kopf bleibt stehen, <paramref name="fill"/> füllt die restliche Höhe.</summary>
    private Control FitPage(string title, Control header, Control fill, bool pageHead = true)
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,Auto,Auto,*"), MinHeight = 0, VerticalAlignment = VerticalAlignment.Stretch };
        root.Children.Add(FocusMode || !pageHead ? new Panel() : PageHead(title));
        var hint = Detach(_hintHost); Grid.SetRow(hint, 1); root.Children.Add(hint);
        Grid.SetRow(header, 2); root.Children.Add(Readable(header));
        Readable(fill);
        fill.VerticalAlignment = VerticalAlignment.Stretch; fill.MinHeight = 0;
        Grid.SetRow(fill, 3); root.Children.Add(fill);
        return Panel(root, 12);
    }

    /// <summary>T-0816b (D6): steht <paramref name="title"/> schon in der Titelzeile des Fensters dieser Seite?</summary>
    private bool TitleInFrame(string title)
    {
        if (FocusMode || CurrentView is not { Length: > 0 } key) return false;
        var frame = PresentTitle(key);
        return string.Equals(frame, title, StringComparison.CurrentCultureIgnoreCase) || string.Equals(StudioHeading(frame), title, StringComparison.CurrentCultureIgnoreCase);
    }

    /// <summary>T-0816b2 (N3): Zeigt der Seitenkopf außer „Mehr“ und „?“ nichts (Titel steht schon in der Titelzeile), wandern beide rechts in die KI-Zeile
    /// und die fast leere Kopfzeile entfällt. Ohne KI-Zeile (z. B. Fokusmodus) bleibt der Kopf, wie er ist.</summary>
    /// <returns>true, wenn verlegt wurde.</returns>
    internal bool HeadExtrasToKiRow()
    {
        if (ActivePageRoot is not { } root) return false;
        var all = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Control>().ToList();
        if (all.OfType<StackPanel>().FirstOrDefault(p => p.Name == "page-head-right") is not { Parent: Grid head } right) return false;
        static bool Shows(Control c) => c.IsVisible && c switch
        {
            TextBlock t => !string.IsNullOrWhiteSpace(t.Text),
            Panel p => p.Children.Any(Shows),
            Decorator d => d.Child is Control k && Shows(k),
            _ => true,
        };
        if (head.Children.Any(c => !ReferenceEquals(c, right) && Shows(c))) return false;
        if (all.FirstOrDefault(c => c.Name == "ki-menu-host") is not { Parent: StackPanel { Orientation: Orientation.Horizontal } row } host) return false;
        head.Children.Remove(right);
        right.VerticalAlignment = VerticalAlignment.Center;
        // dieselbe Höhe wie „Los“ und „KI ▾“ in dieser Zeile; „?“ bleibt rund
        var h = row.Children.OfType<Button>().Select(x => x.Height).Concat(host is Panel hp ? hp.Children.OfType<Button>().Select(x => x.Height) : []).FirstOrDefault(x => !double.IsNaN(x), Raster.Knopf);
        foreach (var b in right.Children.OfType<Button>())
        {
            b.VerticalAlignment = VerticalAlignment.Center; b.Height = h; b.MinHeight = 0; b.VerticalContentAlignment = VerticalAlignment.Center;
            if (b.Name == "btn-help") { b.Width = h; b.CornerRadius = new CornerRadius(h / 2); }
            else b.Padding = new Thickness(Raster.A12, 0);
        }
        row.Children.Insert(row.Children.IndexOf(host) + 1, right);
        (head.Parent as Border is { Name: "page-hero" } hero ? (Control)hero : head).IsVisible = false;
        return true;
    }

    private Control PageHead(string title)
    {
        title = StudioHeading(title);
        var help = new Button { Name = "btn-help", Content = "?", Width = 28, Height = 28, Padding = new Thickness(0), CornerRadius = new CornerRadius(14), HorizontalContentAlignment = HorizontalAlignment.Center, FontWeight = FontWeight.Bold, Background = Brush.Parse("#33FFFFFF"), Foreground = Text };
        ToolTip.SetTip(help, "Was kann ich hier tun?"); var key = CurrentView;
        help.Click += (_, _) =>
        {
            if (_hintHost.Children.Count > 0) { _hintHost.Children.Clear(); return; }
            ShowHelp(key, force: true);
        };
        var heading = H(title, 22); heading.Name = "page-title";
        // T-0816b (D6): der Name steht schon in der Titelzeile des Fensters – hier nicht ein zweites Mal. Ausgeblendet steht er nicht im Automationsbaum;
        // Bildschirmleser lesen den Namen aus der Titelzeile des Fensters (T-0816b2, N9). Im logischen Baum bleibt er für Tests.
        if (TitleInFrame(title)) heading.IsVisible = false;
        var titleCol = new StackPanel { Spacing = 2, VerticalAlignment = VerticalAlignment.Center, Children = { heading } };
        var related = RelatedPrograms(key); _relatedPlaced = true; // V-13 (T-0684): „Verwandte Programme“ stehen im Menü „Mehr“ des Seitenkopfs
        if (StudioIdForPage(CurrentView) is { } sid && StudioCatalog.For(sid) is { } info)
        {
            // V-10 (T-0684): Die Titelkarte des Studios (Symbol, Name, Satz) steht nur auf Seiten, die so heißen wie das Studio.
            // Eine Seite mit eigenem Namen (Lizenz, Hardware, Audio bearbeiten …) bekommt einen schlichten Kopf mit ihrem Namen.
            var studioCard = title == info.Name;
            var card = new Grid { ColumnDefinitions = new ColumnDefinitions(studioCard ? "Auto,*,Auto" : "*,Auto"), ColumnSpacing = 14 };
            if (studioCard)
            {
                // Kopfkarte (Vorgabe 2026-10-26 „schönere, verständlichere Oberfläche“): großes Studio-Symbol, Name, ein Satz, was man hier tut
                titleCol.Children.Add(new TextBlock { Name = "page-sentence", Text = info.Sentence, Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
                if (StudioIcons.For(sid) is { } si) card.Children.Add(new Border { VerticalAlignment = VerticalAlignment.Center, Child = Chip(si.Path, si.C1, si.C2, 32, 0.6) }); // T-0816b (D6): kleines Symbol statt großer Kachel
            }
            // Programme zeigen ihren Namen schon in der eigenen Kopfzeile – hier nicht ein zweites Mal (Bildschirmleser lesen ihn dort; im logischen Baum bleibt er für Tests)
            if (!studioCard && Programs.ContainsKey(key)) heading.IsVisible = false;
            card.Children.Add(Pos(titleCol, studioCard ? 1 : 0));
            help.VerticalAlignment = VerticalAlignment.Top;
            // Vorschlag 36: freie KIs rechts oben neben „?“ – ohne den Kopf höher zu machen (sonst rutschen Arbeitsflächen wie die 3D-Ansicht)
            var right = new StackPanel { Name = "page-head-right", Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top };
            if (FreeKiRow(sid) is { } freeKi) right.Children.Add(freeKi);
            if (StudioTeams.For(sid) is { } team)
            {
                // Wunsch 03.11.2026: das Profi-Team des Studios einen Klick entfernt
                var tb = new Button { Name = "page-team", Content = "Team", FontSize = Schrift.Hilfe, Padding = new Thickness(9, 2), CornerRadius = new CornerRadius(10), Background = Brush.Parse("#22FFFFFF"), Foreground = Text, BorderThickness = new Thickness(0), VerticalAlignment = VerticalAlignment.Top };
                ToolTip.SetTip(tb, $"{team.Name}: {string.Join(", ", team.Roles.Select(r => r.Name))} – unter „KI einsetzen“ starten");
                var tsid = sid; tb.Click += (_, _) => AgentsForStudio(tsid);
                right.Children.Add(tb);
            }
            SimplifyHeadExtras(right, related);
            right.Children.Add(help);
            card.Children.Add(Pos(right, studioCard ? 2 : 1));
            if (!studioCard) return card;
            // T-0816b (D6): Kopf ohne Rahmen und Verlauf – keine Karte in der Fensterkarte
            return new Border { Name = "page-hero", Child = card, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0, 0, 0, 4) };
        }
        var plainRight = new StackPanel { Name = "page-head-right", Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Top };
        SimplifyHeadExtras(plainRight, related);
        plainRight.Children.Add(help);
        var head = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { titleCol, Pos(plainRight, 1) } };
        return head;
    }

    private static string StudioFilterId(string? area) => area switch
    {
        null or "" => "alle",
        "Arbeiten & Büro" => "arbeiten",
        "Business & Geld" => "business",
        "Kreativ & Medien" => "kreativ",
        "3D & Spiele" => "spiele",
        "Technik & Fachgebiete" => "technik",
        "Wissen & Lernen" => "wissen",
        "KI & Automatik" => "ki",
        "Entwickeln" => "entwickeln",
        "System & Sicherheit" => "system",
        _ => "weitere",
    };

    private bool StudioHit(StudioEntry s)
    {
        var info = StudioCatalog.For(s.Id);
        var name = info?.Name ?? s.Name;
        var q = _studioQuery.Trim();
        if (StudioCatalog.Removed.Contains(s.Id) || (q.Length == 0 && !StudioCatalog.InOverview(s.Id))) return false; // zusammengelegte Studios nur über die Suche
        if (q.Length > 0 && !name.Contains(q, StringComparison.OrdinalIgnoreCase) && !(info?.Sentence.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false) && !s.Id.Contains(q, StringComparison.OrdinalIgnoreCase))
            return false;
        var f = _studioFilter;
        if (string.IsNullOrWhiteSpace(f)) return true;
        if (string.Equals(info?.Area, f, StringComparison.OrdinalIgnoreCase)) return true;
        return f.Split('|').Any(x => s.Id.StartsWith(x, StringComparison.OrdinalIgnoreCase)) || name.Contains(f, StringComparison.OrdinalIgnoreCase) || s.Name.Contains(f, StringComparison.OrdinalIgnoreCase);
    }

    private Control ApprovalsView()
    {
        var sp = new StackPanel { Spacing = 8 };
        if (HaltBanner() is { } banner) sp.Children.Add(banner);
        var pending = _core.Approvals.Pending();
        if (pending.Count == 0) sp.Children.Add(P("Keine offenen Freigaben."));
        foreach (var r in pending)
        {
            var live = r.Action == LiveBroadcast.Action;
            var yes = new Button { Name = "btn-approve-" + r.Id, Content = live ? "Freigeben, noch nicht senden" : "Freigeben und ausführen", Background = Accent, Foreground = OnAccent };
            var no = new Button { Name = "btn-deny-" + r.Id, Content = "Ablehnen" };
            if (_core.Approvals.Halted) { yes.IsEnabled = false; ToolTip.SetTip(yes, "Not-Stopp ist aktiv"); ToolTip.SetShowOnDisabled(yes, true); }
            else if (!CanApprove) { yes.IsEnabled = false; ToolTip.SetTip(yes, NurErwachsene); ToolTip.SetShowOnDisabled(yes, true); }
            // B4 (T-0706): Hier werden nur die eigenen Integrationen (Ordner, https-Adresse) und Livestreams freigegeben. Alles andere
            // entscheidet die Person in der Rückfrage der Seite, die gefragt hat – deren Ziel ist kein Startziel.
            var own = live || Integrations.Handles(r.Action);
            Control yesCtl = own ? yes : new TextBlock { Name = "approval-elsewhere-" + r.Id, Text = "Wird auf der Seite entschieden, die gefragt hat.", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center };
            yes.Click += (_, _) =>
            {
                if (!FreigabeErteilen(r.Id)) { Show("approvals"); return; }
                if (live) { NoteLiveApproved(r.Id); Show("sendung"); return; }
                try { _core.Integrations.Execute(r); }
                catch (ApprovalException ex) { Toast(ex.Message); }
                Show("approvals");
            };
            no.Click += (_, _) =>
            {
                try { _core.Approvals.Deny(r.Id, CurrentPrincipal); }
                catch (UnauthorizedAccessException) { Toast(NurErwachsene); return; }
                catch (ApprovalException ex) { Toast(ex.Message); Show("approvals"); return; }
                if (live) { NoteLiveDenied(r.Id); Show("sendung"); return; }
                Show("approvals");
            };
            sp.Children.Add(new Border { Background = TileBg, CornerRadius = new CornerRadius(10), Padding = new Thickness(12), Child = new StackPanel { Spacing = 6, Children = {
                new TextBlock { Text = r.Description, Foreground = Text, TextWrapping = TextWrapping.Wrap }, P($"Aktion {r.Action} · Ziel {r.Target} · gültig bis {r.ExpiresAt:HH:mm}"),
                // T-0005 Änderungsvorschau: genau das, was passiert
                r.Preview is { Length: > 0 } pv
                    ? new Border { Name = "approval-preview-" + r.Id, Background = Brush.Parse(C("#661A1A1A", "#F1F5FB")), BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6),
                        Child = new StackPanel { Spacing = 2, Children = { new TextBlock { Text = "Was passiert:", Foreground = Muted, FontSize = Schrift.Hilfe }, new SelectableTextBlock { Text = pv.Length > 2000 ? pv[..2000] + " …" : pv, Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap } } } }
                    : P("Keine Änderungsvorschau für diese Aktion.", null, 11),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { yesCtl, no } } } } });
        }
        return Page("Freigaben", sp);
    }

    // ---------- Fortschritt: Status live aus requirements.yaml, Reihenfolge aus docs/buildplan.json ----------
    private Control ProgressView()
    {
        var sp = new StackPanel { Spacing = 6 };
        var req = TrendoCore.FindRequirements(AppContext.BaseDirectory);
        var plan = req is null ? null : Path.Combine(Path.GetDirectoryName(req)!, "buildplan.json");
        if (plan is null || !File.Exists(plan)) { sp.Children.Add(P("Bauplan nicht gefunden (requirements.yaml / buildplan.json).", Text)); return Page("Fortschritt", sp); }
        var mods = Progress.Load(req!, plan);
        var done = mods.Count(m => m.Done); var subs = mods.SelectMany(m => m.Subs).ToList();
        sp.Children.Add(P($"{done} von {mods.Count} Modulen fertig und getestet · Teilanforderungen (Brief/Business): {subs.Count(x => Progress.GermanStatus(x) == "Fertig & getestet")} von {subs.Count}. Quelle: requirements.yaml (keine geschönten Angaben).", Text));
        // T-0245: „getestet“ nur mit Beleg – getrennt gezählt
        var root = Evidence.RepoRoot(AppContext.BaseDirectory);
        var tested = mods.Select(m => m.Module).Concat(subs).Where(x => StatusRules.Tested(x.Test)).ToList();
        var byState = tested.GroupBy(x => Evidence.Check(x.Evidence, root)).ToDictionary(g => g.Key, g => g.Count());
        int N(EvidenceState s) => byState.GetValueOrDefault(s);
        sp.Children.Add(new TextBlock { Name = "progress-evidence", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap,
            Text = tested.Count == 0 ? "Belege: keine Daten." : $"Belege zu {tested.Count} als getestet gemeldeten Einträgen: {N(EvidenceState.Verified)} geprüft · {N(EvidenceState.Recorded)} erfasst (Datei nicht auf diesem PC) · {N(EvidenceState.PathOnly)} ohne Prüfsumme · {N(EvidenceState.None)} ohne Beleg · {N(EvidenceState.Invalid)} fehlend oder verändert." });
        foreach (var w in mods.GroupBy(m => m.Wave))
        {
            var list = w.ToList();
            sp.Children.Add(H($"{w.Key} · {list[0].WaveName}  ({list.Count(m => m.Done)}/{list.Count})", 15));
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("180,*,150") };
            var r = 0;
            foreach (var m in list)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                var st = Progress.GermanStatus(m.Module);
                var ev = StatusRules.Tested(m.Module.Test) ? Evidence.Check(m.Module.Evidence, root) : (EvidenceState?)null;
                var cells = new Control[] { P(m.Module.Id, null, 11), P(m.Module.Name + (m.Subs.Count > 0 ? $"  ·  {m.Subs.Count} Teilanforderungen" : "") + (ev is { } e ? "  ·  " + Evidence.Label(e) : ""), ev is EvidenceState.Invalid ? SchriftFarbe("#F87171") : Text, 12),
                    new Border { CornerRadius = new CornerRadius(6), Padding = new Thickness(6, 1), Margin = new Thickness(0, 1), HorizontalAlignment = HorizontalAlignment.Left,
                        Background = Brush.Parse(st switch { "Fertig & getestet" => "#3322C55E", "In Arbeit" or "Gebaut, Test offen" => "#33FACC15", _ => "#22FFFFFF" }),
                        Child = P(st, Text, 11) } };
                for (var c = 0; c < 3; c++) { Grid.SetRow(cells[c], r); Grid.SetColumn(cells[c], c); grid.Children.Add(cells[c]); }
                r++;
            }
            // V8 (T-0663): in „Einfach“ je Welle nur die Zeile mit dem Stand, die Module auf Klick
            if (ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach) sp.Children.Add(new Expander { Name = "progress-wave-" + w.Key, Header = "Einzelheiten", Content = grid, HorizontalAlignment = HorizontalAlignment.Stretch });
            else sp.Children.Add(grid);
        }
        return Page("Fortschritt", sp);
    }

    private Control SystemView()
    {
        var sp = new StackPanel { Spacing = 4 };
        // V-18 (T-0684, freigegeben 16.11.2026): Entwicklerseite „Bau-Fortschritt“ und die rohen Protokollzeilen nur in „Professionell“
        var pro = ProgramLevel == Trendo.Core.Programs.UserLevel.Profi;
        var links = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Nav2("Alles prüfen", "qual-check"), Nav2("Schutz & Geräte", "schutz"), Nav2("Systemcheck", "systemcheck"), Nav2("Sicherung", "sicherung"), Nav2("Einrichtung erneut", "einrichtung") } };
        if (pro) links.Children.Insert(4, Nav2("Bau-Fortschritt", "fortschritt")); // T-0763: „Alles prüfen“ steht vorn
        sp.Children.Add(links);
        var crashes = CrashLog.List(_core.DataRoot);
        sp.Children.Add(P($"Trendo OS {CrashLog.AppVersion()} · Updates kommen nur aus geprüften Versionen (main) · nicht code-signiert", Text));
        sp.Children.Add(P(crashes.Count == 0 ? "Absturzprotokolle: keine – alles stabil." : $"Absturzprotokolle: {crashes.Count}, zuletzt {File.GetLastWriteTime(crashes[0]):dd.MM.yyyy HH:mm} (Ordner logs, ohne Benutzernamen)", crashes.Count == 0 ? null : SchriftFarbe("#FACC15")));
        var dataLine = P($"Benutzerdaten: {(pro ? _core.DataRoot : ShortPath(_core.DataRoot))} (bleiben bei Update und Deinstallation erhalten)"); dataLine.Name = "system-data";
        if (!pro) ToolTip.SetTip(dataLine, _core.DataRoot);
        sp.Children.Add(dataLine);
        sp.Children.Add(P(pro ? $"Passwörter und Schlüssel: sicher gespeichert ({_core.Secrets.BackendName})" : "Passwörter und Schlüssel: sicher gespeichert"));
        sp.Children.Add(P($"Protokoll: {_core.Audit.ReadAll().Count} Einträge, {(_core.Audit.Verify() ? "vollständig und unverändert" : "BESCHÄDIGT – bitte prüfen")}"));
        if (pro)
        {
            var raw = new StackPanel { Name = "system-rawlog", Spacing = 4 };
            foreach (var e in _core.Audit.ReadAll().TakeLast(15).Reverse())
                raw.Children.Add(P($"{e.At:HH:mm:ss}  {e.Actor}  {e.Action}  {e.Detail}", null, 11));
            sp.Children.Add(raw);
        }
        else sp.Children.Add(new TextBlock { Name = "system-rawlog-hint", Text = "Die einzelnen Protokollzeilen zeigt die Bedienstufe „Professionell“.", Foreground = Muted, FontSize = Schrift.Hilfe });
        return Page("System & Sicherheit", sp);
    }

    /// <summary>V-18 (T-0684): Ordner kurz zeigen – die letzten zwei Teile des Pfads, der ganze Pfad steht im Hinweis.</summary>
    public static string ShortPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return "";
        var parts = path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length <= 2 ? path : "…" + Path.DirectorySeparatorChar + string.Join(Path.DirectorySeparatorChar, parts[^2..]);
    }

    private static long TotalRam => GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
    /// <summary>T-0703: gesamter Grafikspeicher (NVIDIA, einmal gemessen); 0 = keine messbare Grafikkarte.</summary>
    private static readonly Lazy<double> GpuTotalGb = new(() => SystemMetrics.GpuMemory()?.TotalGb ?? 0);
    /// <summary>Für Tests: Grafikspeicher in GB und vorhandene Modelle ersetzen.</summary>
    public Func<double>? VramOverride { get; set; }
    public Func<IReadOnlyList<InstalledModel>>? InstalledModelsOverride { get; set; }
    private double VramGb => VramOverride?.Invoke() ?? (_opt.Isolated ? 0 : GpuTotalGb.Value);
    /// <summary>T-0712: Ersatz für GET /api/tags in Tests (null = Ollama läuft nicht). Ohne Ersatz fragt nur die echte App (nicht das isolierte Testfenster) das lokale Ollama.</summary>
    public Func<IReadOnlyList<InstalledModel>?>? OllamaTagsOverride { get => _ollamaTagsOverride; set { _ollamaTagsOverride = value; _modelScan = null; } }
    private Func<IReadOnlyList<InstalledModel>?>? _ollamaTagsOverride;
    private KiModel.ModelScan? _modelScan; private DateTime _modelScanAt;
    /// <summary>Woher die Modellliste zuletzt kam (Beleg, Protokoll).</summary>
    internal KiModel.ModelScan? LastModelScan => _modelScan;
    private KiModel.ModelScan ScanModels()
    {
        var api = OllamaTagsOverride;
        if (api is null && !_opt.Isolated)
            api = () => { var t = Task.Run(() => new OllamaBackend().InstalledAsync()); return t.Wait(TimeSpan.FromSeconds(3)) ? t.Result : null; };
        // Isoliert (Tests): nur Trendos eigener Werkzeugordner im Datenordner – nie OLLAMA_MODELS oder ~/.ollama dieses PCs (sonst hängt der Test davon ab, ob hier Modelle liegen)
        return KiModel.Discover(api, _opt.Isolated ? [Path.Combine(_deps.ToolsRoot, "model")] : KiModel.ModelRoots(_deps.ToolsRoot));
    }
    /// <summary>Vorhandene Ollama-Modelle (T-0712): erst das laufende Ollama (/api/tags), sonst die Manifeste an allen bekannten Orten
    /// (<see cref="KiModel.ModelRoots"/>). 30 s zwischengespeichert; „KI prüfen“ (<see cref="RefreshKi"/>) liest im Hintergrund neu.</summary>
    internal IReadOnlyList<InstalledModel> InstalledModels
    {
        get
        {
            if (InstalledModelsOverride is { } o) return o();
            if (_modelScan is not { } c || DateTime.UtcNow - _modelScanAt >= TimeSpan.FromSeconds(30)) { c = _modelScan = ScanModels(); _modelScanAt = DateTime.UtcNow; }
            return c.Models;
        }
    }
    /// <summary>T-0703: Standard für Chat und Agenten – eigene Wahl, sonst das beste vorhandene Modell, das zum PC passt (Regel in <see cref="KiModel"/>).</summary>
    public ModelChoice KiModelChoice => KiModel.Choose(_core.DataRoot, TotalRam, VramGb, InstalledModels);
    private string KiModelName => KiModelChoice.Model;
    /// <summary>Kleinere vorhandene Modelle, auf die die KI ausweicht, wenn das gewählte nicht lädt oder zu lange schweigt.</summary>
    private IReadOnlyList<string> KiFallbacks(string model) => KiModel.Fallbacks(model, InstalledModels);
    private void KiModelFailed(string model, string reason) { try { KiModel.Demote(_core.DataRoot, model, reason, _core.Audit); } catch (IOException) { } }

    /// <summary>Ein Satz für KI-Quellen und KI-Bibliothek: welches Modell gerade Standard ist und warum.</summary>
    private Control KiStandardLine(string name)
    {
        var c = KiModelChoice;
        var t = new TextBlock { Name = name, Text = $"Standard für Chat und Agenten: {c.Model}. {c.Reason}", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap };
        return t;
    }

    private Control KiModelChooser()
    {
        var sp = new StackPanel { Spacing = 6 };
        var choice = KiModelChoice;
        sp.Children.Add(P($"Modell: {choice.Model}. {choice.Reason}", Text));
        // T-0728 (offen aus T-0703): lange Beschriftungen in der schmalen Spalte brechen um, statt abgeschnitten zu werden – Knopf so breit wie die Spalte
        static Button Wide(string name, string text, bool enabled) => new() { Name = name, Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, IsEnabled = enabled,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left };
        var auto = Wide("btn-model-auto", choice.ByUser ? "Automatisch wählen (empfohlen)" : "✓ Automatisch (empfohlen)", choice.ByUser);
        auto.Click += async (_, _) => { KiModel.SelectAuto(_core.DataRoot, _core.Audit); _kiConnected = false; await RefreshKi(); Show("ki"); };
        sp.Children.Add(auto);
        var have = InstalledModels;
        foreach (var im in have.Where(h => KiModel.IsGeneralChat(h.Tag)).OrderByDescending(h => h.Bytes))
        {
            var tag = im.Tag; var on = choice.ByUser && choice.Model == tag;
            var b = Wide("btn-model-use-" + tag.Replace(':', '-'), on ? $"✓ {tag}" : $"{tag} verwenden ({im.Bytes / (1024.0 * 1024 * 1024):0.0} GB)", !on);
            b.Click += async (_, _) => { KiModel.SelectInstalled(_core.DataRoot, tag, InstalledModels, _core.Audit); _kiConnected = false; await RefreshKi(); Show("ki"); };
            sp.Children.Add(b);
        }
        foreach (var (m, id, label) in new[] { (DependencyCatalog.LocalModel, "model", "Qwen2.5 0.5B (klein, schnell)"), (DependencyCatalog.LargeModel, "model-7b", "Qwen2.5 7B (besseres Deutsch, ~4,7 GB)") })
        {
            if (_deps.HasModel(m)) continue; // vorhandene stehen oben in der Liste
            var b = Wide("btn-model-" + id, $"{label} herunterladen (Zustimmung)", !_depBusy);
            b.Click += async (_, _) =>
            {
                if (!_deps.IsInstalled(DependencyCatalog.Get(id)) && await InstallOneMitFreigabe(DependencyCatalog.Get(id), "KI auf diesem PC", refresh: false) is null) return; // B4: eigene Rückfrage
                _kiConnected = false; await RefreshKi();
                Show("ki");
            };
            sp.Children.Add(b);
        }
        return sp;
    }

    private Control KiView()
    {
        WireKi();
        Detach(_kiStatus); Detach(_kiDot); Detach(_kiText); Detach(_kiInput); Detach(_kiSetup);
        _kiDot.Width = 9; _kiDot.Height = 9; _kiStatus.FontSize = Schrift.Hilfe;
        var state = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center, Children = { _kiDot, _kiStatus } };
        _kiInput.Background = Brushes.Transparent; _kiInput.BorderThickness = new Thickness(0); _kiInput.Margin = new Thickness(0);
        _kiInput.VerticalContentAlignment = VerticalAlignment.Center; _kiInput.FontSize = Schrift.Text;
        var send = new Button { Name = "btn-ki-send", Width = 34, Height = 34, Padding = new Thickness(0), Background = Brush.Parse("#33FFFFFF"), CornerRadius = new CornerRadius(8), Content = Ico(Mdi.Send, 15, Text) };
        Avalonia.Automation.AutomationProperties.SetName(send, "Senden");
        send.Click += async (_, _) => { if (_kiInput.IsEnabled && !string.IsNullOrWhiteSpace(_kiInput.Text)) await AskKi(_kiInput.Text!); };
        var inputBox = new Border { Height = 42, CornerRadius = new CornerRadius(12), Background = Brush.Parse(C("#991F1F1F", "#CCFFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1), Padding = new Thickness(8, 0),
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), Children = { _kiInput, Pos(_kiSetup, 1), Pos(send, 2) } } };
        _kiSetup.Margin = new Thickness(0, 0, 4, 0); _kiSetup.VerticalAlignment = VerticalAlignment.Center; _kiSetup.Background = Accent; _kiSetup.Foreground = OnAccent; _kiSetup.Padding = new Thickness(8, 2);
        _kiText.FontSize = Schrift.Text; _kiText.TextWrapping = TextWrapping.Wrap;
        var chat = new Border { Background = TileBg, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(14), MinHeight = 160, Child = new ScrollViewer { Content = _kiText } };
        var note = P(_kiConnected ? $"Die KI läuft auf diesem PC (Modell {KiModelName}). Nichts geht ins Internet, nichts kostet extra." : "Die KI ist noch nicht eingerichtet. Unter „Zusatzprogramme“ installiert Trendo sie kostenlos mit einem Klick.", Text);
        var center = new StackPanel { Spacing = 10, Children = { chat, note, Nav2("Zusatzprogramme öffnen", "components") } };
        var side = new Border { Background = Brush.Parse(C("#55222222", "#CCFFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(12),
            Child = new ScrollViewer { VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Content = new StackPanel { Spacing = 8, Children = { H("Modell und Status", 14), state, KiModelChooser() } } } }; // T-0728: lange Modell-Liste scrollt statt unter die Eingabe zu rutschen
        var cols = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,280"), ColumnSpacing = 12 };
        var navBox = new Border { Width = 200, IsVisible = !InAppShell("ki"), Background = Brush.Parse(C("#55222222", "#CCFFFFFF")), BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(8), Child = KiNav(vertical: true) };
        cols.Children.Add(navBox); Grid.SetColumn(center, 1); cols.Children.Add(center); Grid.SetColumn(side, 2); cols.Children.Add(side);
        return Page("KI", cols, inputBox);
    }

    private Button Nav2(string label, string view) { var b = new Button { Content = label }; b.Click += (_, _) => Show(view); return b; }

    private void FirstStartDefaults()
    {
        var cfg = Path.Combine(_core.DataRoot, "config.json");
        if (!File.Exists(cfg))
        {
            File.WriteAllText(cfg, "{\n  \"language\": \"de-DE\",\n  \"theme\": \"trendo-dark-glass\",\n  \"ki\": { \"runtime\": \"ollama\", \"endpoint\": \"http://127.0.0.1:11434\", \"model\": \"" + DependencyCatalog.LocalModel + "\" }\n}\n");
            _core.Audit.Append("app", "app.first_start", "Standardkonfiguration angelegt");
        }
        try { var t = new Trendo.Api.ApiTokens(_core.Secrets); foreach (var r in new[] { Role.Guest, Role.User, Role.Owner }) t.GetOrCreate(r); }
        catch (Exception ex) { _core.Audit.Append("app", "app.tokens_failed", ex.GetType().Name); }
    }

    /// <summary>Startet den lokalen Ollama-Dienst (nur 127.0.0.1), falls installiert aber nicht aktiv. Startet nichts anderes.</summary>
    private async Task EnsureOllamaRunning()
    {
        if (await _ollama.IsUpAsync()) return;
        var ch = await _deps.CheckAsync(DependencyCatalog.Get("ollama"));
        if (ch.State != ToolState.Working || ch.Path is null) return;
        try
        {
            var psi = new System.Diagnostics.ProcessStartInfo(ch.Path, "serve") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(ch.Path)! };
            Vollpaket.ConfigureOllama(psi, _deps.ToolsRoot);
            System.Diagnostics.Process.Start(psi);
            _core.Audit.Append("app", "ki.runtime_started", "ollama serve (127.0.0.1)");
            for (var i = 0; i < 20 && !await _ollama.IsUpAsync(); i++) await Task.Delay(500);
        }
        catch (Exception ex) { _core.Audit.Append("app", "ki.runtime_failed", ex.GetType().Name); }
        await RefreshKi();
    }

    private async Task RefreshKi()
    {
        if (InstalledModelsOverride is null) { var scan = await Task.Run(ScanModels); _modelScan = scan; _modelScanAt = DateTime.UtcNow; } // T-0712: Modellliste neu, ohne die Oberfläche anzuhalten
        var ok = !_opt.Isolated && await _ollama.HasModelAsync(KiModelName);
        if (ok == _kiConnected && _kiStatus.Text != "…") return;
        _kiConnected = ok;
        _kiStatus.Text = ok ? "Online (lokal)" : "Nicht verbunden";
        _kiDot.Fill = ok ? Brush.Parse("#4ADE80") : Brushes.Gray;
        _kiInput.IsEnabled = ok; _kiSetup.IsVisible = !ok;
        _kiInput.PlaceholderText = "Deine Nachricht an Trendo …";
        if (ok) _kiText.Text = "Hallo! Wie kann ich dir heute helfen? Du kannst mir eine Aufgabe geben, ein Studio öffnen, ein Projekt starten oder eine Frage stellen. (Lokales Modell, läuft auf diesem PC.)";
        if (CurrentView == "ki") Show("ki");
    }

    private bool _kiBusy;
    /// <summary>Für Tests: ersetzt die lokale KI (kein Netz).</summary>
    public Func<string, Task<string>>? KiChatOverride { get; set; }
    public int KiAskCount { get; private set; }

    private async Task AskKi(string q)
    {
        if (_kiBusy) return; // eine Frage nach der anderen – doppelte Auslöser schicken nichts doppelt
        _kiBusy = true; KiAskCount++;
        try { await AskKiCore(q); } finally { _kiBusy = false; }
    }

    private async Task AskKiCore(string q)
    {
        _kiInput.Text = ""; _kiInput.IsEnabled = false; _kiText.Text = $"Du: {q}\n\nTrendo KI denkt …";
        _core.Audit.Append(Principal.LocalOwner.Name, "ki.ask", $"{q.Length} Zeichen");
        using var kiLabel = Trendo.Core.KiActivityHub.Label("Trendo KI"); var a = KiChatOverride is { } o ? await o(q) : await _ollama.ChatAsync(KiModelName, q);
        _kiText.Text = $"Du: {q}\n\nTrendo KI: {a}"; _kiInput.IsEnabled = true;
    }

    // ---------- Komponenten: Zustimmung, Auto-Installation, geführte Installation ----------
    private Control ComponentsView()
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(P("Alles, was im Setup enthalten ist, ist sofort nutzbar. Weitere freie Programme installiert Trendo OS nach einmaliger Zustimmung automatisch pro Benutzer (ohne Admin). Nicht weitergebbare Software kann nur über den offiziellen Herstellerweg installiert werden.", Text));
        var consent = new Button { Name = "btn-deps-consent", Content = _deps.HasConsent ? "Fehlende kostenlose Programme installieren" : "Zustimmen & fehlende kostenlose Programme installieren", IsEnabled = !_depBusy, Background = Accent, Foreground = OnAccent };
        consent.Click += async (_, _) => await InstallAll();
        (_depProgress.Parent as Panel)?.Children.Remove(_depProgress); (_depLog.Parent as Panel)?.Children.Remove(_depLog);
        // Wunsch 04.11.2026: keine Ordnerwahl mehr – die mitgelieferten Programme kommen direkt von GitHub
        var vpGo = new Button { Name = "vollpaket-install", Content = VollpaketMissing ? "Jetzt von GitHub laden und einrichten" : "Fehlende Programme von GitHub nachladen", Background = Accent, Foreground = OnAccent, IsEnabled = !_depBusy };
        var vpMsg = new TextBlock { Name = "vollpaket-msg", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap };
        vpGo.Click += async (_, _) => { vpMsg.Text = "Wird von GitHub geladen …"; var r = await InstallVollpaketOnline(); vpMsg.Text = r is null ? _depLog.Text ?? "" : r.Failed.Count == 0 ? "Alle Programme sind eingerichtet." : $"{r.Failed.Count} Programm(e) nicht eingerichtet – erneut versuchen."; Show("components"); };
        sp.Children.Add(new Border { Name = "vollpaket-card", Background = Brush.Parse(VollpaketMissing ? "#33F59E0B" : C("#22FFFFFF", "#0F000000")), CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 10), Margin = new Thickness(0, 4, 0, 4),
            Child = new StackPanel { Spacing = 6, Children = {
                new TextBlock { Text = VollpaketMissing ? "Die mitgelieferten Programme sind noch nicht geladen" : "Mitgelieferte Programme", Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold },
                P(VollpaketMissing ? "Trendo lädt Blender, LibreOffice, mpv und die übrigen Programme automatisch von GitHub, sobald Internet da ist – oder jetzt per Klick."
                    : "Programme wie LibreOffice, Blender oder mpv kommen automatisch von GitHub, jede Datei mit Prüfsumme geprüft. Fehlen welche, lädt Trendo sie hier nach.", null, 12),
                vpGo, vpMsg } } });
        sp.Children.Add(consent); sp.Children.Add(_depProgress); sp.Children.Add(_depLog);
        // V2 (T-0663): in „Einfach“ jede Gruppe als Klappbereich mit Anzahl; „Fehlende … installieren“ oben erledigt alles auf einmal
        var foldDeps = ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach;
        var outer = sp;
        foreach (var grp in DependencyCatalog.All.GroupBy(c => c.Mode))
        {
            var title = grp.Key switch
            {
                DeliveryMode.Bundled => "Im Setup enthalten", DeliveryMode.Included => "Mitgeliefert mit Trendo OS (Vollpaket, ohne Internet)", DeliveryMode.AutoUser => "Automatisch pro Benutzer (ohne Admin)",
                DeliveryMode.AutoElevated => "Automatisch, Windows fragt nach Admin-Rechten", DeliveryMode.Guided => "Nur offizieller Herstellerweg (geführt)", _ => "Nicht erforderlich",
            };
            if (foldDeps)
            {
                sp = new StackPanel { Spacing = 6 };
                var missing = grp.Count(c => c.Mode is not (DeliveryMode.Bundled or DeliveryMode.NotNeeded) && !_deps.IsInstalled(c));
                outer.Children.Add(new Expander { Name = "deps-group-" + grp.Key.ToString().ToLowerInvariant(), Header = $"{title} – {grp.Count()} Programme{(missing > 0 ? $", {missing} fehlen" : "")}", Content = sp, HorizontalAlignment = HorizontalAlignment.Stretch });
            }
            else sp.Children.Add(H(title, 13));
            foreach (var c in grp)
            {
                var inst = _deps.IsInstalled(c);
                var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 0, 0, 2) };
                row.Children.Add(new StackPanel { Children = {
                    new TextBlock { Text = $"{c.Name}  ·  {c.License}", Foreground = Text, FontWeight = FontWeight.SemiBold },
                    P($"{c.Purpose} – {c.Reason}{(c.ApproxMb > 0 ? $" · ca. {c.ApproxMb} MB" : "")}", null, 11) } });
                Control right;
                if (c.Mode is DeliveryMode.Bundled or DeliveryMode.NotNeeded) right = P(c.Mode == DeliveryMode.Bundled ? "enthalten" : "—", SchriftFarbe("#4ADE80"));
                else if (inst) right = P("erkannt", SchriftFarbe("#4ADE80"));
                else if (c.Mode == DeliveryMode.Guided)
                {
                    var b = new Button { Name = "btn-guide-" + c.Id, Content = "Installieren (offiziell)", IsEnabled = !_core.Offline && c.OfficialUrl is not null };
                    b.Click += (_, _) => { LaunchAs(c.OfficialUrl!); _depLog.Text = $"{c.Name}: offizielle Seite geöffnet. Nach der Installation hier neu prüfen."; };
                    right = b;
                }
                else
                {
                    var b = new Button { Name = "btn-install-" + c.Id, Content = c.Mode switch { DeliveryMode.Included => VollpaketHere || _deps.Offline ? "Aus dem Vollpaket einrichten" : "Installieren (offizielle Quelle)", DeliveryMode.AutoElevated => "Installieren (Admin)", _ => "Installieren" }, IsEnabled = !_depBusy && (c.Mode == DeliveryMode.Included || !_core.Offline) };
                    b.Click += async (_, _) => await InstallOneMitFreigabe(c, c.Purpose); // B4: eigene Rückfrage, Kern mit genau dieser Freigabe
                    right = b;
                }
                Grid.SetColumn(right, 1); row.Children.Add(right); sp.Children.Add(row);
                if (c.Mode == DeliveryMode.Included && IncludedExtras(c, inst) is { } extras) sp.Children.Add(extras);
            }
        }
        sp = outer;
        AddGitHubPrograms(sp);
        AddSourcePrograms(sp);
        var re = new Button { Name = "btn-deps-recheck", Content = "Neu prüfen" }; re.Click += (_, _) => { ReloadStudios(); Show("components"); };
        sp.Children.Add(re);
        return Page("Zusatzprogramme", sp);
    }

    // ---------- Studio-Klick: erkennen → prüfen → einmal fragen → installieren ----------
    private string _depStudio = "", _depStudioTitle = "", _depReturn = "studios";
    private List<ToolCheck> _depChecks = [];
    public Func<string, Task<bool>>? KeyValidatorOverride { get; set; }

    /// <summary>Seite eines Studios: eigener Bereich, erste Registerkarte des Moduls oder null (noch kein Bereich).</summary>
    public string? PageForStudio(string id)
    {
        if (id.StartsWith("STUDIO-LETTER", StringComparison.OrdinalIgnoreCase)) return "brief";
        if (id.Equals("SYS-10", StringComparison.OrdinalIgnoreCase)) return "office";
        if (StudioPages.TryGetValue(id, out var sp) && _showMap.ContainsKey(sp)) return sp;
        var tab = PageModules.FirstOrDefault(kv => string.Equals(kv.Value, id, StringComparison.OrdinalIgnoreCase) && _showMap.ContainsKey(kv.Key) && kv.Key != "dateien").Key; // Dateien ist eine Zusatzseite des Desktops, nie die Studio-Seite
        if (tab is not null) return tab;
        return BasePageModules.FirstOrDefault(kv => string.Equals(kv.Value, id, StringComparison.OrdinalIgnoreCase) && _showMap.ContainsKey(kv.Key)).Key;
    }

    /// <summary>Eigenes Fenster, nicht die Studio-Übersicht und nicht der nackte Startbildschirm.</summary>
    public bool HasStudioWorkspace(string id)
    {
        var page = PageForStudio(id);
        return page is not null && page is not "start" and not "studios";
    }

    /// <summary>Seite, die das Startmenü für dieses Studio öffnet. Ohne Arbeitsbereich: ehrliche Statusseite im eigenen Fenster.</summary>
    public string StudioLaunchPage(string id) => HasStudioWorkspace(id) ? PageForStudio(id)! : EnsureStudioStatus(id);

    private string EnsureStudioStatus(string id)
    {
        var key = "studio-status-" + id;
        if (!_showMap.ContainsKey(key))
        {
            var sid = id;
            _showMap[key] = () => StudioStatusView(sid);
            _windowGroups[key] = key;
        }
        return key;
    }

    private StudioEntry? StudioEntryOf(string id) =>
        _studios.FirstOrDefault(s => string.Equals(s.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>Kurzer ehrlicher Status. Nicht gebaute Studios heißen „Noch nicht verfügbar“.</summary>
    public string StudioStatusLabel(string id) => StudioEntryOf(id) switch
    {
        null => "Noch nicht verfügbar",
        { Capability: Capability.Ready } => "Bereit",
        { Capability: Capability.InProgress } => "In Arbeit",
        { Capability: Capability.Blocked } => "Braucht ein Zusatzprogramm",
        _ => "Noch nicht verfügbar",
    };

    private Control StudioStatusView(string id)
    {
        var info = StudioCatalog.For(id);
        var st = StudioEntryOf(id);
        var name = info?.Name ?? st?.Name ?? id;
        var label = new TextBlock { Name = "studio-status-label", Text = StudioStatusLabel(id), Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold };
        var sentence = new TextBlock { Name = "studio-status-sentence", Text = info?.Sentence ?? "", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
        var reason = new TextBlock { Name = "studio-status-reason", Text = st?.Reason ?? "Für dieses Studio gibt es noch keinen eigenen Arbeitsbereich.", Foreground = Muted, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
        var box = new Border { Background = TileBg, CornerRadius = new CornerRadius(10), Padding = new Thickness(14), Child = new StackPanel { Spacing = 8, Children = {
            label, sentence, reason,
            P("Es öffnet sich hier keine leere Anwendung und nicht die Liste aller Studios.", null, 12) } } };
        ToolTip.SetTip(box, st is null ? name : $"{id} · {st.ImplementationStatus} · {st.ApprovalStatus}");
        return Page(name, box);
    }

    /// <summary>Startmenü und angeheftete Taskleiste: offenes Studio nach vorn holen, sonst öffnen. Kein zweites Fenster, keine verworfene Eingabe.</summary>
    public async Task ActivateOrOpenStudio(string id, string title)
    {
        var page = StudioLaunchPage(id);
        var group = WindowGroupOf(page);
        if (Windows.Get(group) is not null && _frames.ContainsKey(group))
        {
            Windows.Activate(group);
            AfterWindowChange();
            if (Windows.Get(group) is { } open) NoteRecent(open.Page);
            return;
        }
        await OpenStudio(id, title);
    }

    public async Task OpenStudio(string id, string title)
    {
        _core.Audit.Append(Principal.LocalOwner.Name, "studio.open", id);
        if (!HasStudioWorkspace(id)) { Show(EnsureStudioStatus(id)); return; }
        var page = PageForStudio(id)!;
        // 3D lässt sich ohne Blender bauen und ansehen. Blender wird erst beim Öffnen gefragt.
        if (string.Equals(id, "CORE-05", StringComparison.OrdinalIgnoreCase)) { Show(page); return; }
        if (!StudioTools.Required.TryGetValue(id, out var need)) { Show(page); return; }
        _depReturn = page;
        _depStudio = id; _depStudioTitle = title; _depChecks = [];
        _depLog.Text = $"{title}: prüfe benötigte Programme …"; Show("studio-deps");
        foreach (var t in need) _depChecks.Add(await _deps.CheckAsync(DependencyCatalog.Get(t)));
        _core.Audit.Append(Principal.LocalOwner.Name, "deps.check", $"{id}: " + string.Join(", ", _depChecks.Select(c => $"{c.Component.Id}={c.State}")));
        _depLog.Text = _depChecks.All(c => c.Ok) ? $"{title}: alle benötigten Programme gefunden und funktionsfähig." : "";
        if (_depChecks.All(c => c.Ok)) { ReloadStudios(); Show(page); } else Show("studio-deps");
    }

    private Control StudioDepsView()
    {
        var sp = new StackPanel { Spacing = 8 };
        (_depProgress.Parent as Panel)?.Children.Remove(_depProgress); (_depLog.Parent as Panel)?.Children.Remove(_depLog);
        foreach (var c in _depChecks)
        {
            var comp = c.Component;
            var line = c.State switch
            {
                ToolState.Working => $"{comp.Name} – {c.Detail}{(c.Version is { } v ? $" ({v})" : "")}",
                ToolState.Broken => $"{comp.Name} ist installiert, startet aber nicht: {c.Detail}",
                _ => $"{comp.Name} fehlt",
            };
            sp.Children.Add(P(line, Text, 13));
            if (c.Ok) continue;
            var ask = new Border { Background = TileBg, CornerRadius = new CornerRadius(10), Padding = new Thickness(12) };
            var row = new StackPanel { Spacing = 6 };
            row.Children.Add(new TextBlock { Name = "ask-" + comp.Id, Text = comp.Mode == DeliveryMode.Included ? $"{_depStudioTitle} braucht {comp.Name}. {(VollpaketHere || _deps.Offline ? "Es liegt im Trendo-Vollpaket" : "Trendo lädt es aus der offiziellen Quelle")} – jetzt einrichten?" : $"{_depStudioTitle} braucht {comp.Name}. Jetzt installieren?", Foreground = Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            row.Children.Add(P($"Lizenz: {comp.License} · {comp.Reason}{(comp.ApproxMb > 0 ? $" · ca. {comp.ApproxMb} MB" : "")}", null, 11));
            // T-0764: Das „Ja“ für das KI-Modell richtet auch Ollama ein, wenn es fehlt – dann steht das sichtbar auf derselben Rückfrage
            if (comp.Id == "model" && DependencyCatalog.Get("ollama") is var olc && !_deps.IsInstalled(olc))
                row.Children.Add(new TextBlock { Name = "ask-model-ollama", Text = $"Dazu richtet Trendo zuerst {olc.Name} ein (Lizenz {olc.License}{(olc.ApproxMb > 0 ? $", ca. {olc.ApproxMb} MB" : "")}). „Ja“ gilt für beides.", Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            var btns = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            if (comp.Mode == DeliveryMode.Guided)
            {
                var g = new Button { Name = "btn-guide-" + comp.Id, Content = "Offiziellen Installer öffnen", IsEnabled = !_core.Offline };
                g.Click += (_, _) => { LaunchAs(comp.OfficialUrl!); _depLog.Text = $"{comp.Name}: Herstellerseite geöffnet. Nach der Installation das Studio erneut öffnen – der Pfad wird dann automatisch übernommen."; };
                btns.Children.Add(g);
            }
            else
            {
                var y = new Button { Name = "btn-yes-" + comp.Id, Content = comp.Mode switch { DeliveryMode.Included => "Ja, einrichten", DeliveryMode.AutoElevated => "Ja, installieren (Windows fragt nach Admin)", _ => "Ja, installieren" }, Background = Accent, Foreground = OnAccent, IsEnabled = !_depBusy && (comp.Mode == DeliveryMode.Included || !_core.Offline) };
                y.Click += async (_, _) =>
                {
                    // B4 (T-0706): „Ja“ auf diese Rückfrage ist die Freigabe der angemeldeten Person; installiert wird nur über den Kern mit genau dieser Freigabe
                    var wozu = $"für {_depStudioTitle}";
                    if (comp.Id == "model" && !_deps.IsInstalled(DependencyCatalog.Get("ollama")))
                    {
                        var ol = DependencyCatalog.Get("ollama");
                        if (FreigabeAusRueckfrage(InstallWirkung(ol, wozu)) is not { } olId) return;
                        await InstallOne(ol, refresh: false, approvalId: olId);
                    }
                    if (FreigabeAusRueckfrage(InstallWirkung(comp, wozu)) is not { } id) return;
                    await InstallOne(comp, refresh: false, approvalId: id);
                    await OpenStudio(_depStudio, _depStudioTitle);
                };
                btns.Children.Add(y);
            }
            var later = new Button { Name = "btn-later-" + comp.Id, Content = "Später" };
            later.Click += (_, _) => { _core.Audit.Append(Principal.LocalOwner.Name, "deps.declined", comp.Id); var back = _depReturn; _depReturn = "studios"; Show(back); };
            btns.Children.Add(later);
            row.Children.Add(btns); ask.Child = row; sp.Children.Add(ask);
        }
        sp.Children.Add(_depProgress); sp.Children.Add(_depLog);
        return Page(_depStudioTitle, sp);
    }

    // ---------- API-Schlüssel (optional, nie Pflicht) ----------
    private static readonly (string Id, string Name, string KeyUrl, string ValidateUrl, string Note)[] KeyServices =
    [
        ("github", "GitHub (optional)", "https://github.com/settings/tokens", "https://api.github.com/user", "Für Web & App Studio. GitHub bietet zusätzlich ein offizielles Geräte-Login (OAuth Device Flow) – noch nicht eingebaut."),
    ];

    private Control KeysView()
    {
        var sp = new StackPanel { Spacing = 8, Children = { P("Schlüssel werden nur im Windows-Anmeldeinformationsspeicher abgelegt und vor dem Speichern live geprüft. Konten und Schlüssel kann Trendo OS nicht selbst anlegen (Registrierung, Nutzungsbedingungen, 2FA erfordern dich).", Text) } };
        foreach (var k in KeyServices)
        {
            var has = _core.Secrets.Get("TrendoOS:key-" + k.Id) is not null;
            var box = new TextBox { Name = "txt-key-" + k.Id, PasswordChar = '•', PlaceholderText = "Schlüssel hier einfügen", Width = 320 };
            var res = new TextBlock { Name = "key-state-" + k.Id, Text = has ? "gespeichert" : "kein Schlüssel", Foreground = Muted, FontSize = Schrift.Hilfe };
            var get = new Button { Name = "btn-getkey-" + k.Id, Content = "Schlüssel holen", IsEnabled = !_core.Offline };
            get.Click += (_, _) => LaunchAs(k.KeyUrl);
            var save = new Button { Name = "btn-savekey-" + k.Id, Content = "Prüfen & speichern", IsEnabled = !_core.Offline };
            save.Click += async (_, _) =>
            {
                var key = box.Text?.Trim() ?? ""; if (key.Length == 0) return;
                res.Text = "prüfe …";
                var ok = KeyValidatorOverride is { } f ? await f(key) : await ValidateKey(k.ValidateUrl, key);
                if (ok) { _core.Secrets.Set("TrendoOS:key-" + k.Id, key); box.Text = ""; }
                _core.Audit.Append(Principal.LocalOwner.Name, ok ? "key.saved" : "key.invalid", k.Id); // Schlüssel selbst nie im Log
                res.Text = ok ? "gültig und gespeichert" : "ungültig – nicht gespeichert";
            };
            sp.Children.Add(new Border { Background = TileBg, CornerRadius = new CornerRadius(10), Padding = new Thickness(12), Child = new StackPanel { Spacing = 6, Children = {
                new TextBlock { Text = k.Name, Foreground = Text, FontWeight = FontWeight.SemiBold }, P(k.Note, null, 11),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { get, box, save } }, res } } });
        }
        // KI-Dienste mit Schlüssel (Vorgabe 2026-10-25): Anbieterseite öffnen, Schlüssel eintragen, freiwillig als Ersatz-KI einschalten
        sp.Children.Add(H("KI-Dienste mit Schlüssel", 14));
        sp.Children.Add(P("Trendo fragt immer zuerst die kostenlose KI auf diesem PC. Ein eingeschalteter Dienst springt nur ein, wenn sie nicht antwortet – dann verlässt deine Frage den PC und geht an den Anbieter.", null, 11.5));
        var kiSet = KiSourceSettings.Load(_core.DataRoot);
        foreach (var c in KiCatalog.Cloud)
        {
            var has = _core.Secrets.Get(c.SecretName) is not null;
            var on = kiSet.Cloud.Contains(c.Id);
            var box = new TextBox { Name = "txt-ki-" + c.Id, PasswordChar = '•', PlaceholderText = "Schlüssel hier einfügen", Width = 300 };
            var res = new TextBlock { Name = "ki-key-state-" + c.Id, Text = has ? "gespeichert" : "kein Schlüssel", Foreground = Muted, FontSize = Schrift.Hilfe };
            var get = new Button { Name = "btn-ki-getkey-" + c.Id, Content = "Schlüssel holen", IsEnabled = !_core.Offline };
            ToolTip.SetTip(get, "Öffnet die offizielle Seite: " + c.KeyUrl);
            get.Click += (_, _) => LaunchAs(c.KeyUrl);
            var save = new Button { Name = "btn-ki-savekey-" + c.Id, Content = "Prüfen & speichern", IsEnabled = !_core.Offline };
            var use = new CheckBox { Name = "ki-cloud-use-" + c.Id, Content = $"Als Ersatz-KI nutzen (Fragen gehen dann an {c.Name})", IsChecked = on, IsEnabled = has, Foreground = Text };
            var reverting = false;
            use.IsCheckedChanged += async (_, _) =>
            {
                if (reverting) return;
                var cur = KiSourceSettings.Load(_core.DataRoot);
                if (use.IsChecked == true && !cur.Cloud.Contains(c.Id))
                {
                    // B4 (T-0706): Einschalten heißt „Fragen dürfen den PC verlassen“ – eigene Rückfrage, dann nur über den Kern mit genau dieser Freigabe
                    var w = new Wirkung(KiSourceSettings.CloudOnAction, c.Id, $"{c.Name} als Ersatz-KI einschalten?",
                        $"Dienst: {c.Name}\n\nAntwortet die KI auf diesem PC nicht, gehen deine Chat-Fragen an {c.Name} – sie verlassen dann den PC. Ausschalten kannst du das jederzeit hier.", "Einschalten");
                    if (await FreigabeAsync(w) is not { } id) { reverting = true; use.IsChecked = false; reverting = false; return; }
                    try { KiSourceSettings.EnableCloud(_core.DataRoot, _core.Approvals, id, c.Id); }
                    catch (ApprovalException ex) { Toast(ex.Message); reverting = true; use.IsChecked = false; reverting = false; return; }
                    _core.Audit.Append(CurrentPrincipal.Name, "ki.cloud.on", c.Id);
                    return;
                }
                if (use.IsChecked != true && cur.Cloud.Contains(c.Id))
                {
                    KiSourceSettings.Update(_core.DataRoot, s => { if (s.Cloud.Contains(c.Id)) s.ToggleCloud(c.Id); });
                    _core.Audit.Append(CurrentPrincipal.Name, "ki.cloud.off", c.Id);
                }
            };
            save.Click += async (_, _) =>
            {
                var key = box.Text?.Trim() ?? ""; if (key.Length == 0) return;
                res.Text = "prüfe …";
                var ok = KeyValidatorOverride is { } f ? await f(key) : await CloudKiBackend.ValidateAsync(c, key);
                if (ok) { _core.Secrets.Set(c.SecretName, key); box.Text = ""; use.IsEnabled = true; }
                _core.Audit.Append(Principal.LocalOwner.Name, ok ? "key.saved" : "key.invalid", "ki-" + c.Id); // Schlüssel selbst nie im Log
                res.Text = ok ? "gültig und gespeichert" : "ungültig – nicht gespeichert";
            };
            sp.Children.Add(new Border { Name = "ki-cloud-" + c.Id, Background = TileBg, CornerRadius = new CornerRadius(10), Padding = new Thickness(12), Child = new StackPanel { Spacing = 6, Children = {
                new TextBlock { Text = $"{c.Name} · {(c.FreeTier ? "kostenlose Stufe" : "kostenpflichtig")}", Foreground = Text, FontWeight = FontWeight.SemiBold }, P(c.Hint, null, 11),
                new WrapPanel { Children = { get, new Border { Width = 8 }, box, new Border { Width = 8 }, save } }, use, res } } });
        }
        return Page("Dienste & Schlüssel", sp);
    }

    private static async Task<bool> ValidateKey(string url, string key)
    {
        try
        {
            using var h = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) }; // Weiterleitung ist kein Beweis für einen gültigen Schlüssel
            using var rq = new HttpRequestMessage(HttpMethod.Get, url);
            rq.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
            rq.Headers.UserAgent.ParseAdd("TrendoOS/0.4");
            using var r = await h.SendAsync(rq);
            return r.IsSuccessStatusCode;
        }
        catch { return false; }
    }

    /// <summary>T-0222: nach dem Setup alle mitgelieferten Programme ohne Internet einrichten. Ohne Vollpaket passiert nichts.</summary>
    private async Task SetupVollpaket()
    {
        var dir = await Task.Run(VollpaketStart.Find);
        if (dir is null) { await InstallVollpaketOnline(); return; } // kein Offline-Paket neben dem Setup: alles von GitHub (Wunsch 04.11.2026)
        await InstallVollpaket(dir);
    }

    /// <summary>Nach dem Start der KI-Laufzeit die Quellen einmal suchen und offene KI-Seiten auffrischen.</summary>
    private async Task ScanKiAfter(Task ollamaStart)
    {
        try { await ollamaStart; await ScanSourcesAsync(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { _core.Audit.Append("app", "ki.scan_failed", ex.GetType().Name); return; }
        if (CurrentView is "ki-quellen" or "ki-bibliothek") Show(CurrentView);
    }

    /// <summary>Kein Vollpaket gefunden: die Programme-Seite erklärt es und bietet die Ordnerwahl an.</summary>
    public bool VollpaketMissing { get; private set; }

    /// <summary>Vollpaket einrichten – jedes Paket einzeln; am Ende bleibt das Ergebnis stehen, bis der Nutzer weiterklickt.</summary>
    public async Task<Vollpaket.InstallReport?> InstallVollpaket(string dir, Func<string, bool>? only = null)
    {
        _deps.VollpaketDir = dir; _depBusy = true; VollpaketMissing = false;
        var total = Vollpaket.Load(dir)?.Count(e => only is null || only(e.Id)) ?? 0; var step = 0;
        BeginSetupOverlay("Trendo OS richtet deine Programme ein");
        Vollpaket.InstallReport? r = null;
        try
        {
            var ct = SetupToken;
            r = await Task.Run(() => Vollpaket.InstallEach(CurrentPrincipal, dir, _deps.ToolsRoot, _core.Audit, line => _ui.Post(() => { _depLog.Text = line; SetupOverlayProgress(++step, total, line); }), ct, only));
            if (r.Canceled) { _depLog.Text = $"Abgebrochen – {r.Installed + r.Present} von {r.Total} Programmen sind eingerichtet."; return r; }
            var ok = r.Installed + r.Present;
            _depLog.Text = r.Failed.Count == 0 ? $"Alle {r.Total} mitgelieferten Programme sind eingerichtet" : $"{ok} von {r.Total} Programmen eingerichtet, {r.Failed.Count} nicht.";
            FinishSetupOverlay(r.Failed.Count == 0 ? "Alles eingerichtet" : "Fast alles eingerichtet",
                $"{ok} von {r.Total} Programmen sind bereit{(r.Installed > 0 ? $" ({r.Installed} neu eingerichtet)" : "")}.", r.Failed.Select(f => $"{f.Name}: {f.Reason}").ToList());
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            _depLog.Text = "Vollpaket: " + Trendo.Core.FriendlyError.Say(ex);
            FinishSetupOverlay("Einrichtung nicht möglich", "Die mitgelieferten Programme konnten nicht eingerichtet werden.", [ex.Message]);
        }
        finally { _depBusy = false; }
        ReloadStudios();
        // Ollama kommt aus dem Vollpaket: erst jetzt starten, suchen und freie Modelle laden
        if (!_opt.Isolated) { var ol = EnsureOllamaRunning(); _ = ScanKiAfter(ol); if (!_core.Offline) _ = AutoModelsAfter(ol); }
        return r;
    }

    /// <summary>T-0713: „Fehlende kostenlose Programme installieren“ – eine Sammel-Rückfrage (je Eintrag abwählbar), je Komponente eine Freigabe,
    /// Einrichtung nur über das Tor. Bei Abbruch oder Fehler werden die übrigen Freigaben verworfen.</summary>
    private async Task InstallAll()
    {
        var missing = DependencyCatalog.All.Where(c => c.Mode is DeliveryMode.AutoUser or DeliveryMode.Included && !_deps.IsInstalled(c)).ToList();
        var todo = await SammelFreigabeAsync(missing, "Fehlende Programme einrichten?");
        if (missing.Count > 0 && todo.Count == 0) _depLog.Text = "Es wurde nichts eingerichtet.";
        if (todo.Count > 0) BeginSetupOverlay("Programme werden installiert");
        var i = 0;
        try
        {
            for (; i < todo.Count; i++)
            {
                if (SetupCancelRequested || _core.Approvals.Halted) break;
                SetupOverlayProgress(i, todo.Count, $"{todo[i].C.Name} wird installiert …");
                bool ok;
                try { ok = await InstallFreigegebenAsync(todo[i].C, todo[i].Id); }
                catch (ApprovalException ex) { _depLog.Text = ex.Message; ok = false; }
                if (!ok && !_opt.Isolated) { i++; break; } // Testmodus richtet nie etwas ein – dort weiter, damit jede Freigabe eingelöst wird
            }
        }
        finally { SammelVerwerfen(todo.Skip(i).Select(t => t.Id)); EndSetupOverlay(); }
        ReloadStudios(); Show("components");
    }

    /// <summary>Liegt ein Vollpaket (Ordner „Programme“) bereit? Sonst lädt Trendo mitgelieferte Programme aus der offiziellen Quelle.</summary>
    bool VollpaketHere
    {
        get
        {
            if (_deps.VollpaketDir is not null) return true;
            if (DateTime.UtcNow - _vpCheckedAt < TimeSpan.FromMinutes(1)) return false; // Suche (Laufwerke, Downloads) nicht bei jeder Zeile wiederholen
            _vpCheckedAt = DateTime.UtcNow;
            return (_deps.VollpaketDir = _deps.LocateVollpaket?.Invoke()) is not null;
        }
    }
    DateTime _vpCheckedAt;

    /// <param name="approvalId">B4 (T-0706): Freigabe aus einer Rückfrage – der Kern installiert nur mit genau dieser Freigabe und mit der Rolle der angemeldeten Person.
    /// T-0713: Pflicht. Ersteinrichtung, „alle fehlenden installieren“ und „Reparieren“ holen sie über die Sammel-Rückfrage (<see cref="SammelFreigabeAsync"/>).</param>
    private async Task<bool> InstallOne(Component c, string approvalId, bool refresh = true)
    {
        var by = CurrentPrincipal; // B4: Rolle der angemeldeten Person – ein Kinderprofil installiert nie (Kern lehnt ab)
        _depBusy = true; _depProgress.IsVisible = true; _depProgress.IsIndeterminate = true;
        _depLog.Text = $"Installiere {c.Name} …";
        bool ok;
        try
        {
            if (!_deps.HasConsent) _deps.GiveConsent(by);
            void Line(string line) => _ui.Post(() => { if (!string.IsNullOrWhiteSpace(line)) _depLog.Text = $"{c.Name}: {line.Trim()}"; });
            ok = await Task.Run(() => _deps.InstallApprovedAsync(_core.Approvals, approvalId, by, c, Line));
            _depLog.Text = ok ? $"{c.Name}: installiert und erkannt" : $"{c.Name}: hat nicht geklappt – im Systemcheck kannst du es erneut versuchen";
        }
        catch (Exception ex) { ok = false; _depLog.Text = $"{c.Name}: {ex.Message}"; }
        _depBusy = false; _depProgress.IsIndeterminate = false; _depProgress.IsVisible = false;
        if (refresh) { ReloadStudios(); Show("components"); }
        _ = RefreshKi();
        return ok;
    }

    private void ReloadStudios()
    {
        var req = TrendoCore.FindRequirements(AppContext.BaseDirectory);
        if (req is not null) { _studios = StudioCatalog.Friendly(_core.Studios.Load(req, _probe)); }
    }

}

internal sealed class RelayCommand(Action run) : System.Windows.Input.ICommand
{
    public event EventHandler? CanExecuteChanged { add { } remove { } }
    public bool CanExecute(object? p) => true;
    public void Execute(object? p) => run();
}
