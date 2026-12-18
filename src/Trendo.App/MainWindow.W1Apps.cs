using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Welle 1: Apps-Bereich mit einer Unterebene – Programme (SYS-11), Werkzeuge & Medien (SYS-02), Ressourcen (X-09).</summary>
public partial class MainWindow
{
    public static readonly (string Key, string Label)[] AppsTabs =
        [("apps", "Programme"), ("werkzeuge", "Werkzeuge"), ("medien", "Medien"), ("office", "Dokumente"), ("downloads", "Downloads & Links"), ("ressourcen", "Speicher & Leistung")];

    private Control AppsNav()
    {
        var row = new WrapPanel();
        foreach (var (k, l) in AppsTabs.Where(t => _showMap.ContainsKey(t.Key) && OwnTab(t.Key)))
        {
            var b = new Button { Name = "apps-tab-" + k, Content = l, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(10), Foreground = Text, Background = CurrentView == k ? Accent : Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(CurrentView == k ? 0 : 1) };
            b.Click += (_, _) => Show(k); row.Children.Add(b);
        }
        return TabsOrNothing(row);
    }

    private Control AppsPage(string title, Control body) => Page(title, new StackPanel { Spacing = 8, Children = { AppsNav(), body } });

    private void Launch(string target) => LaunchAs(target);
    /// <summary>T-0830: Verweis aus einem Dokument oder einer Liste: nur als Webseite öffnen. Ein Dateipfad darin könnte ein Programm starten oder Windows an einem fremden Rechner anmelden.</summary>
    internal bool LaunchWeb(string? url)
    {
        if (Uri.TryCreate((url ?? "").Trim(), UriKind.Absolute, out var u) && u.Scheme is "https" or "http") return LaunchAs(u.AbsoluteUri);
        Toast("Dieser Verweis ist keine Webadresse. Trendo öffnet ihn deshalb nicht."); return false;
    }

    /// <summary>T-0764 (2. Prüfrunde N-C): Starten als angemeldete Person – der Kern prüft Rolle und Ziel. Abgelehnt: Hinweis, kein Absturz, false.</summary>
    internal bool LaunchAs(string target)
    {
        // T-0764 (4. Prüfrunde M3): Ordner öffnet ein Kinderprofil in Trendos eigenem Dateimanager, nie im Windows-Explorer
        if (!CanManageSoftware && !string.IsNullOrWhiteSpace(target) && target.IndexOfAny(Path.GetInvalidPathChars()) < 0 && Directory.Exists(target))
        { _core.Audit.Append(CurrentPrincipal.Name, "ordner.trendo-dateien", Path.GetFileName(Path.TrimEndingDirectorySeparator(target))); FilesGo(target); return true; }
        // T-0764 (7. Prüfrunde): Dateien öffnet ein Kinderprofil nur in Trendos eigenen Betrachtern – nie über Windows (Standardprogramm). Programme
        // (.exe, Installer, Skripte) gehen weiter an den Kern, der sie mit seiner eigenen Meldung ablehnt.
        if (!CanManageSoftware && ChildFileTarget(target) is { } file)
        {
            if (File.Exists(file) && OpenInOwnViewer(file)) return true;
            return RefuseChildFile(file);
        }
        return LaunchTry(() => _core.Integrations.LaunchDirect(CurrentPrincipal, target, _core.Audit), target);
    }

    /// <summary>T-0764 (7. Prüfrunde): lokale Datei (Pfad oder file:-Adresse), die kein Programm ist – sonst null.</summary>
    static string? ChildFileTarget(string target)
    {
        var t = (target ?? "").Trim().Trim('"');
        if (t.Length == 0 || t.IndexOfAny(Path.GetInvalidPathChars()) >= 0) return null;
        if (t.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) { if (!Uri.TryCreate(t, UriKind.Absolute, out var u) || !u.IsFile) return null; t = u.LocalPath; }
        else if (System.Text.RegularExpressions.Regex.IsMatch(t, @"^[A-Za-z][A-Za-z0-9+.\-]+:") || t.Contains("://", StringComparison.Ordinal)) return null; // Adresse
        if (!Path.IsPathFullyQualified(t)) return null;
        if (Path.GetExtension(t).Equals(".exe", StringComparison.OrdinalIgnoreCase) || Trendo.Core.Sys.Software.NeedsSoftwareRight(t)) return null; // Programme: Kern entscheidet
        return t;
    }

    /// <summary>T-0764 (7. Prüfrunde): Hinweis „Diese Datei kann nur ein Erwachsener öffnen.“ mit Protokoll „rbac.denied“.</summary>
    bool RefuseChildFile(string file)
    {
        _core.Audit.Append(CurrentPrincipal.Name, "rbac.denied", "User fehlt ManageSoftware: datei " + Path.GetFileName(file) + " (kein eigener Betrachter)");
        LastLaunchRefused = Rbac.NurErwachseneDatei; Toast(Rbac.NurErwachseneDatei);
        return false;
    }

    /// <summary>T-0764 (7. Prüfrunde): Datei in Trendos eigenem Betrachter bzw. eigener Werkstatt öffnen – PDF, Text/Markdown, Tabelle, Präsentation,
    /// Bild, Musik, Video, 3D-Modell. Gibt es keinen eigenen Betrachter, false (der Aufrufer zeigt im Kinderprofil den Hinweis). Nie über Windows.</summary>
    internal bool OpenInOwnViewer(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        string? page;
        try
        {
            switch (ext)
            {
                case ".pdf": OpenPdf(path); page = "pdf"; break;
                case ".docx" or ".odt" or ".txt" or ".md" or ".rtf": TextOpen(path); page = "text"; break;
                case ".xlsx" or ".ods" or ".csv": SheetOpen(path); page = "tabelle"; break;
                case ".pptx" or ".odp": DeckOpen(path); page = "praesentation"; break;
                case ".glb" or ".gltf" or ".obj" or ".stl": XrFile = path; page = "xr"; break;
                default:
                    switch (Trendo.Core.Sys.MediaLibrary.KindOf(path))
                    {
                        case "Bild": PhotoOpenForPreview(path); _mediaTab = "fotos"; page = "medien"; break;
                        case "Video": MediaPick(path); page = "kreativ-medien"; break;
                        case "Musik":
                            try { var a = SideAudio(); a.SetVolume(80); a.Load(path); SidePlaying = path; Toast("Spielt in Trendo: " + Path.GetFileName(path)); page = null; }
                            catch (AudioBlockedException) { return false; }
                            break;
                        default: return false;
                    }
                    break;
            }
        }
        catch (Exception e) when (e is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or FormatException or InvalidOperationException)
        { Toast("Öffnen ging nicht: " + Trendo.Core.FriendlyError.Say(e)); return true; } // eigener Betrachter zuständig – nichts geht an Windows
        _core.Audit.Append(CurrentPrincipal.Name, "datei.trendo-betrachter", Path.GetFileName(path));
        if (page is not null) Show(page);
        return true;
    }

    /// <summary>T-0764 (4. Prüfrunde H): Programme, Skripte und Befehle ausführen (Code-Werkstatt, Terminal, n8n, Claude Code, Hochladen) – nur
    /// Erwachsene. Kinderprofil: Protokoll „rbac.denied“, Hinweis, false.</summary>
    internal bool DarfAusfuehren(string what, out string why)
    {
        why = "";
        try { Rbac.DemandSoftware(CurrentPrincipal, "code " + what, _core.Audit, NurErwachseneAusfuehren); return true; }
        catch (UnauthorizedAccessException e) { why = e.Message; Toast(e.Message); return false; }
    }
    /// <summary>T-0764 (7. Prüfrunde): Drucken geht über SumatraPDF bzw. das Windows-Standardprogramm.</summary>
    public const string NurErwachseneDrucken = "Drucken über Windows geht nur im Erwachsenen-Profil. Das PDF ist in Trendo geöffnet.";
    public const string NurErwachseneAusfuehren = "Programme, Skripte und Befehle ausführen darf nur ein Erwachsenen-Profil. Schreiben und Speichern geht weiter.";
    /// <summary>T-0764 (6. Prüfrunde B): wie <see cref="DarfAusfuehren"/>, aber ohne Hinweisfenster – für zentrale Prüfungen, die auch aus einem
    /// Hintergrund-Thread laufen (Engine-, Unreal-, Bibliotheks- und Claude-Aufrufe). Protokolliert „rbac.denied“.</summary>
    internal bool DarfAusfuehrenStill(string what, out string why)
    {
        why = "";
        try { Rbac.DemandSoftware(CurrentPrincipal, "code " + what, _core.Audit, NurErwachseneAusfuehren); return true; }
        catch (UnauthorizedAccessException e) { why = e.Message; return false; }
    }
    /// <summary>T-0764 (6. Prüfrunde B): Hinweis im Spiele-Studio – Kinder spielen und prüfen in Trendos eigener Vorschau, ohne Engine.</summary>
    public const string NurErwachseneEngine = "Godot, Unity und Unreal (bauen, prüfen, spielen, Paket) startet nur ein Erwachsenen-Profil. Dein Spiel läuft in Trendos eigener Vorschau.";
    internal bool LaunchAs(string exe, string arg, bool userExe = false) => LaunchTry(() => _core.Integrations.LaunchDirect(CurrentPrincipal, exe, _core.Audit, arg, userExe), exe);
    /// <param name="internalCall">T-0764 (P3-2): fester Aufruf aus Trendos Code (Programm und Parameter legt der Code fest).</param>
    internal bool LaunchArgsAs(string exe, IReadOnlyList<string> args, bool internalCall = true) => LaunchTry(() => _core.Integrations.LaunchArgs(CurrentPrincipal, exe, _core.Audit, args, internalCall), exe);
    /// <summary>Letzte abgelehnte Startmeldung (Tests, Anzeige).</summary>
    public string LastLaunchRefused { get; private set; } = "";
    static bool Under(string path, string dir)
    {
        try
        {
            var d = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir)) + Path.DirectorySeparatorChar;
            return Path.GetFullPath(path).StartsWith(d, StringComparison.OrdinalIgnoreCase) && !Path.GetFullPath(path).Contains(Path.DirectorySeparatorChar + ".entfernt" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return false; }
    }

    /// <summary>T-0764 (5. Prüfrunde M2): Start eines Trendo-Programms im Kinderprofil – die Prüfung aller Dateien des Programmordners läuft im
    /// Hintergrund (Task.Run) mit Hinweis „wird geprüft“; Ergebnis fail-closed. Tests warten darauf.</summary>
    public Task ChildLaunchTask { get; private set; } = Task.CompletedTask;

    bool LaunchTry(Action a, string? program)
    {
        if (!CanManageSoftware && program is { } p && p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(p)
            && (Under(p, _deps.ToolsRoot) || Under(p, Path.Combine(_core.DataRoot, "werkzeuge"))))
        {
            Toast("Programm wird geprüft …");
            ChildLaunchTask = Task.Run(() =>
            {
                try { a(); }
                catch (UnauthorizedAccessException e) { _ui.Post(() => { LastLaunchRefused = e.Message; Toast(e.Message); }); }
            });
            return true;
        }
        return LaunchTry(a);
    }

    bool LaunchTry(Action a)
    {
        try { a(); return true; }
        catch (UnauthorizedAccessException e) { LastLaunchRefused = e.Message; Toast(e.Message); return false; }
    }

    private Control FileRow(FileInfo f, int i, string prefix, string? player = null)
    {
        var open = new Button { Name = $"{prefix}-open-{i}", Content = "Öffnen", FontSize = 11, Padding = new Thickness(10, 2) };
        open.Click += (_, _) => { if (player is not null) Play(f.FullName); else Launch(f.FullName); }; // T-0764 (9. Prüfrunde): mpv nur über MediaLibrary.Player (MpvSafe), Kinder: eigener Betrachter
        var folder = new Button { Name = $"{prefix}-folder-{i}", Content = "Ordner", FontSize = 11, Padding = new Thickness(10, 2) };
        folder.Click += (_, _) => Launch(f.DirectoryName ?? "");
        return new Border { Background = TileBg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = {
            new StackPanel { Children = { new TextBlock { Text = f.Name, Foreground = Text, FontSize = 12.5, TextTrimming = TextTrimming.CharacterEllipsis },
                P($"{FileShelf.Kind(f.Name)} · {ResourceMonitor.Size(f.Length)} · {f.LastWriteTime:dd.MM.yyyy HH:mm}", null, 10.5) } },
            Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = { open, folder } }, 1) } } };
    }

    private string? ToolPath(string id) => DependencyCatalog.All.FirstOrDefault(c => c.Id == id) is { } c ? IntegratedChecked(id) ?? _deps.ResolvePath(c) : null;

    /// <summary>T-0764 (P3-4): gespeicherter Programmpfad (tools.json) – im Kinderprofil nur, wenn er an einem festen Installationsort liegt oder
    /// ein von Trendo eingerichtetes, unverändertes Programm ist (die Datei lässt sich sonst auf ein beliebiges Programm umbiegen).</summary>
    string? IntegratedChecked(string id) => _deps.Integrated(id) is { } p && (CanManageSoftware || ToolStartAllowed(p)) ? p : null;

    /// <summary>T-0764 (P3-4): gemeinsame Prüfung für Programme, die Trendo direkt startet (Process.Start) – Erwachsene immer; Kinderprofil nur
    /// feste Installationsorte oder geprüfte Trendo-Programme, nie Installer.</summary>
    internal bool ToolStartAllowed(string exe) => CanManageSoftware
        || !Trendo.Core.Sys.Software.IsInstallerLike(exe) && (Trendo.Core.Sys.ProgramTrust.InFixedLocation(exe) || _core.Integrations.TrustedProgramPath?.Invoke(Path.GetFullPath(exe)) == true);

    // ---------- SYS-11: Programme – was da ist, startet mit einem Klick; was fehlt, ist einen Klick entfernt ----------
    private Control AppsView()
    {
        var sp = new StackPanel { Spacing = 5, Children = { P("Gefundene Programme starten direkt. Fehlt etwas, richtet Trendo es aus dem Vollpaket ein oder installiert es nach deiner Zustimmung.") } };
        var i = 0;
        foreach (var c in DependencyCatalog.All.Where(c => c.Mode is DeliveryMode.AutoUser or DeliveryMode.AutoElevated or DeliveryMode.Guided or DeliveryMode.Included))
        {
            var path = ToolPath(c.Id);
            var exe = path is not null && (path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || File.Exists(path) && !Directory.Exists(path)) ? path : null;
            var have = _deps.IsInstalled(c);
            var b = new Button { Name = "app-" + c.Id, FontSize = 11, Padding = new Thickness(10, 2), Content = exe is not null ? "Starten" : have ? "Vorhanden" : "Installieren …", IsEnabled = exe is not null || !have };
            b.Click += (_, _) => { if (exe is not null) Launch(exe); else Show("components"); };
            sp.Children.Add(new Border { Background = TileBg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = {
                new StackPanel { Children = { new TextBlock { Text = c.Name, Foreground = Text, FontSize = 12.5 }, P((have ? "✓ vorhanden · " : "fehlt · ") + c.Purpose, have ? null : SchriftFarbe("#FACC15"), 10.5) } },
                Pos(b, 1) } } });
            i++;
        }
        sp.Children.Add(Nav2("Zusatzprogramme verwalten", "components"));
        return AppsPage("Apps", sp);
    }

    // ---------- SYS-02: Werkzeuge ----------
    private DispatcherTimer? _timer; private TimeSpan _timerLeft;
    private readonly TextBlock _timerText = new() { Name = "timer-text", FontSize = 26, FontWeight = FontWeight.SemiBold };

    readonly List<string> _calcHist = [];

    /// <summary>Kleine Helfer als echte Mini-Programme (Clean-Room nach Windows-Kurznotizen, -Rechner und -Uhr): Haftnotizen als Karten,
    /// Rechner mit Tastenfeld und Verlauf, Kurzzeitwecker mit großer Anzeige.</summary>
    private Control ToolsView()
    {
        var notes = new NoteStore(_core.DataRoot);
        Border Panel(string title, string icon, Control body) => new() { Background = TileBg, BorderBrush = EdgeLit, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), BoxShadow = CardShadow, Padding = new Thickness(14),
            Child = new DockPanel { Children = { Dk(new TextBlock { Text = icon + "  " + title, Foreground = Text, FontSize = 16, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 0, 0, 10) }, Avalonia.Controls.Dock.Top), body } } };

        // Haftnotizen
        var input = new TextBox { Name = "note-input", PlaceholderText = "Neue Notiz …", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 54 };
        var add = new Button { Name = "note-add", Content = "＋ Notiz", Background = Accent };
        add.Click += (_, _) => { if (!string.IsNullOrWhiteSpace(input.Text)) { notes.Add(input.Text); _core.Audit.Append(Principal.LocalOwner.Name, "tool.note", "neu"); Show("werkzeuge"); } else Toast("Bitte zuerst etwas schreiben."); };
        var nb = new Button { Name = "note-notebook", Content = "Zum Notizbuch →" }; nb.Click += (_, _) => Show("notizbuch");
        var board = new WrapPanel { Name = "note-board" };
        string[] colors = ["#3DFACC15", "#3D60A5FA", "#3DF472B6", "#3D4ADE80", "#3DC084FC"];
        var n = 0;
        foreach (var note in notes.All().Take(30))
        {
            var del = new Button { Name = "note-del-" + n, Content = "✕", FontSize = 11, Padding = new Thickness(6, 0), Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Right };
            ToolTip.SetTip(del, "Notiz löschen");
            var id = note.Id; del.Click += (_, _) => { notes.Delete(id); Show("werkzeuge"); };
            board.Children.Add(new Border { Width = 190, MinHeight = 120, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 8),
                Background = Brush.Parse(colors[n % colors.Length]), BorderBrush = Edge, BorderThickness = new Thickness(1),
                Child = new DockPanel { Children = { Dk(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { new TextBlock { Text = note.Changed.ToString("dd.MM. HH:mm", De), Foreground = Muted, FontSize = 10.5, VerticalAlignment = VerticalAlignment.Center }, Pos(del, 1) } }, Avalonia.Controls.Dock.Top),
                    new TextBlock { Text = note.Text, Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap, MaxHeight = 160, TextTrimming = TextTrimming.CharacterEllipsis } } } });
            n++;
        }
        if (n == 0) board.Children.Add(P("Noch keine Notizen – oben schreiben, „＋ Notiz“.", Muted, 12));
        var notesPanel = Panel("Haftnotizen", "🗒", new DockPanel { Children = { Dk(new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 10), Children = { input, new WrapPanel { Children = { add, new Border { Width = 6 }, nb } } } }, Avalonia.Controls.Dock.Top),
            new ScrollViewer { Content = board } } });

        // Rechner mit Tastenfeld
        var calc = new TextBox { Name = "calc-input", PlaceholderText = "Rechnung, z. B. 19 % × 250", FontSize = 18, HorizontalContentAlignment = HorizontalAlignment.Right };
        var result = new TextBlock { Name = "calc-result", Foreground = Text, FontSize = 30, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Right, Text = _calcHist.Count > 0 ? _calcHist[0].Split('=').Last().Trim() is var last ? "= " + last : "" : "" };
        var hist = new StackPanel { Name = "calc-history", Spacing = 2 };
        void History() { hist.Children.Clear(); foreach (var h in _calcHist.Take(6)) hist.Children.Add(new TextBlock { Text = h, Foreground = Muted, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Right }); }
        void Run()
        {
            try { var v = Calc.Format(Calc.Eval(calc.Text ?? "")); result.Text = "= " + v; _calcHist.Insert(0, $"{calc.Text} = {v}"); if (_calcHist.Count > 20) _calcHist.RemoveAt(20); History(); }
            catch (Exception ex) { result.Text = ex is DivideByZeroException ? ex.Message : "Das kann ich nicht ausrechnen."; }
        }
        History();
        calc.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Run(); };
        var keys = new Grid { Name = "calc-keys", ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto") };
        string[][] layout = [["C", "⌫", "%", "÷"], ["7", "8", "9", "×"], ["4", "5", "6", "−"], ["1", "2", "3", "+"], ["(", "0", ",", "="]];
        for (var r = 0; r < layout.Length; r++)
            for (var c = 0; c < 4; c++)
            {
                var k = layout[r][c];
                var op = k is "÷" or "×" or "−" or "+" or "=" or "%";
                var b = new Button { Name = k == "=" ? "calc-run" : "calc-k-" + (k switch { "÷" => "div", "×" => "mul", "−" => "minus", "+" => "plus", "%" => "pct", "⌫" => "back", "(" => "paren", "," => "comma", _ => k }), Content = k, FontSize = 17,
                    HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Height = 46, Margin = new Thickness(3), CornerRadius = new CornerRadius(10),
                    Background = k == "=" ? Accent : op ? Brush.Parse("#26D4A84B") : Brush.Parse("#14FFFFFF"), Foreground = k == "=" ? OnAccent : Text };
                var kk = k;
                b.Click += (_, _) =>
                {
                    var t = calc.Text ?? "";
                    switch (kk)
                    {
                        case "=": Run(); return;
                        case "C": calc.Text = ""; result.Text = ""; return;
                        case "⌫": calc.Text = t.Length > 0 ? t[..^1] : ""; return;
                        case "(": calc.Text = t + (t.Count(ch => ch == '(') > t.Count(ch => ch == ')') ? ")" : "("); return;
                        default: calc.Text = t + (kk is "÷" or "×" or "−" or "+" ? $" {kk} " : kk); return;
                    }
                };
                Grid.SetRow(b, r); Grid.SetColumn(b, c); keys.Children.Add(b);
            }
        var calcPanel = Panel("Rechner", "🧮", new StackPanel { Spacing = 6, Children = { hist, calc, result, keys } });

        // Kurzzeitwecker mit großer Anzeige
        _timerText.Foreground = Text; _timerText.FontSize = 44; _timerText.HorizontalAlignment = HorizontalAlignment.Center; _timerText.VerticalAlignment = VerticalAlignment.Center;
        _timerText.Text = _timer?.IsEnabled == true ? _timerLeft.ToString(@"mm\:ss") : "00:00";
        Detach(_timerText);
        var dial = new Border { Width = 190, Height = 190, CornerRadius = new CornerRadius(95), BorderBrush = Accent, BorderThickness = new Thickness(6), HorizontalAlignment = HorizontalAlignment.Center,
            Background = Brush.Parse("#100F1520"), Child = _timerText };
        var presets = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var min in new[] { 1, 5, 10, 25 })
        {
            var b = new Button { Name = $"timer-{min}", Content = $"{min} Min.", Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(12) };
            b.Click += (_, _) => StartTimer(TimeSpan.FromMinutes(min));
            presets.Children.Add(b);
        }
        var stop = new Button { Name = "timer-stop", Content = "Stopp", Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(12) }; stop.Click += (_, _) => { _timer?.Stop(); _timerText.Text = "00:00"; };
        presets.Children.Add(stop);
        var timerPanel = Panel("Kurzzeitwecker", "⏱", new StackPanel { Spacing = 14, Children = { dial, presets, P("Läuft weiter, auch wenn du die Seite wechselst – am Ende meldet sich Trendo.", Muted, 11.5) } });

        var desk = new Grid { Name = "tools-desk", [WorkSurface.KindProperty] = "Helfer-Arbeitsfläche (Haftnotizen, Rechner mit Tastenfeld, Wecker)", ColumnDefinitions = new ColumnDefinitions("*,14,340,14,300"), Children = { notesPanel, Pos(calcPanel, 2), Pos(timerPanel, 4) } };
        return AppsPage("Werkzeuge", desk);
    }

    public void StartTimer(TimeSpan t)
    {
        _timer?.Stop(); _timerLeft = t; _timerText.Text = t.ToString(@"mm\:ss");
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) =>
        {
            _timerLeft -= TimeSpan.FromSeconds(1);
            _timerText.Text = _timerLeft.ToString(@"mm\:ss");
            if (_timerLeft > TimeSpan.Zero) return;
            _timer!.Stop(); _timerText.Text = "Zeit ist um!";
            _core.Audit.Append(Principal.LocalOwner.Name, "tool.timer", $"{t.TotalMinutes:0} Min. abgelaufen");
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
        };
        _timer.Start();
    }

    // ---------- SYS-02: Medien ----------
    private Control MediaView()
    {
        var sp = new StackPanel { Spacing = 8, Children = { MediaTabs() } };
        // T-0828e: Diese Seite zeigte ihre Meldungen („2 Kopien im Papierkorb“, „Hier gibt es keinen Papierkorb“) nie an. Einmal zeigen, der nächste Handgriff räumt sie weg.
        if (_w45For == "medien" && _w45Msg.Length > 0) { sp.Children.Add(ResultCard(_w45Msg)); _w45For = _w45Msg = ""; }
        sp.Children.Add(_mediaTab == "fotos" ? PhotoView() : MusicView());
        return AppsPage("Medien", sp);
    }

    private string ProjectsRoot => ProjectsBase(UserSettings.DefaultProjectsFolder()); // T-0764 (14. Prüfrunde, M)
    /// <summary>Projektordner, der gerade gilt (Anzeige, Tests) – für Kinder nur in der Freigabe.</summary>
    public string ProjectsFolderInUse => ProjectsRoot;

    // ---------- X-09: Speicher & Leistung ----------
    // ResourcesView: siehe MainWindow.TaskManager.cs (Task-Manager, Runde 7)
}
