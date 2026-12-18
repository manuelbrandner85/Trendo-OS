using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Cad;
using Trendo.Core.Print3D;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0819: 3D-Druck-Studio ohne Flackern. Statusmeldungen, Kamerabilder und Hinweise ändern nur die betroffenen Steuerelemente – die Seite wird dafür
/// nicht neu gebaut (vorher bei jeder Meldung: 3D-Ansicht zurückgesetzt, Eingaben weg, Listen zugeklappt). Dazu: Neuverbinden nach Abbruch, Zertifikat zurücksetzen,
/// „Verbindung prüfen“, Einrichtungsassistent, Stufen Einfach/Profi, Zahlen vor dem Druck, Ampel „druckbar?“, Druckverlauf, Wartung, Windows-Meldung.</summary>
public partial class MainWindow
{
    /// <summary>Wie oft die 3D-Druck-Seite komplett gebaut wurde (Messgröße für „kein Neuaufbau bei Statusmeldungen“).</summary>
    public int PrintPageBuilds { get; private set; }
    PrintPrefs? _prPrefsCache;
    /// <summary>Einstellungen des Studios (dauerhaft in 3d-druck/einstellungen.json).</summary>
    public PrintPrefs PrintPrefs { get => _prPrefsCache ??= PrintPrefs.Load(PrintDir); private set { _prPrefsCache = value; _prPrefsDirty = false; _prPrefsTimer?.Stop(); SavePrintPrefs(value); } }

    // T-0819: Eingaben beim Tippen (Spulenpreis) entprellt speichern – nicht bei jedem Tastendruck; beim Schließen wird Offenes sofort gespeichert
    bool _prPrefsDirty; DispatcherTimer? _prPrefsTimer;
    /// <summary>Wie oft die Einstellungen in die Datei geschrieben wurden (Messgröße für „entprellt“).</summary>
    public int PrintPrefsSaves { get; private set; }
    /// <summary>Wartezeit nach der letzten Eingabe, bevor gespeichert wird.</summary>
    public TimeSpan PrintPrefsDelay { get; set; } = TimeSpan.FromMilliseconds(700);

    void SavePrintPrefs(PrintPrefs p)
    {
        try { p.Save(PrintDir); PrintPrefsSaves++; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { PrintSay("Einstellungen nicht gespeichert: " + FriendlyError.Say(e)); }
    }

    void SetPrintPrefsSoon(PrintPrefs p)
    {
        _prPrefsCache = p; _prPrefsDirty = true;
        _prPrefsTimer ??= new DispatcherTimer(PrintPrefsDelay, DispatcherPriority.Background, (_, _) => FlushPrintPrefs());
        _prPrefsTimer.Interval = PrintPrefsDelay;
        _prPrefsTimer.Stop(); _prPrefsTimer.Start();
    }

    /// <summary>Noch nicht gespeicherte Eingaben jetzt speichern (Zeitablauf, Seitenwechsel, Schließen).</summary>
    public void FlushPrintPrefs()
    {
        _prPrefsTimer?.Stop();
        if (_prPrefsDirty && _prPrefsCache is { } p) { _prPrefsDirty = false; SavePrintPrefs(p); }
    }

    /// <summary>T-0819 (H1): Seite neu aufbauen, wenn sie gerade zu sehen ist – und den Tastaturfokus über den Namen des Steuerelements wiederherstellen.
    /// Statusmeldungen nutzen weiter <see cref="PrintLive"/> (ohne Neuaufbau).</summary>
    void PrintRefresh()
    {
        if (CurrentView != "3d-druck") return;
        var focused = FocusManager?.GetFocusedElement() as Control;
        var name = focused?.Name;
        Show("3d-druck");
        if (name is { Length: > 0 }) FocusByName(name);
    }

    // Live-Steuerelemente der aktuell gebauten Seite (werden beim Bau neu gesetzt)
    TextBlock? _prMsgBlock, _prStateBlock, _prInfoBlock, _prLinkBlock;
    ProgressBar? _prBar;
    Button? _prPauseBtn, _prLightBtn;
    ComboBox? _prSpeedBox;
    ContentControl? _prDetailsHost, _prCamHost;
    string _prDetailsSig = "";
    readonly Dictionary<string, TextBlock> _prFleetState = [];
    bool _prSyncing, _prLivePending;

    /// <summary>Hinweis im Studio zeigen, ohne die Seite neu zu bauen.</summary>
    void PrintSay(string msg)
    {
        _prMsg = msg;
        if (_prMsgBlock is { } b) { b.Text = msg; b.IsVisible = msg.Length > 0; }
    }

    /// <summary>Statusmeldung des Druckers: höchstens einmal je UI-Durchlauf die Werte nachziehen.</summary>
    void PrintLiveSoon()
    {
        if (_prLivePending) return;
        _prLivePending = true;
        _ui.Post(() => { _prLivePending = false; PrintLive(); });
    }

    /// <summary>Werte der Seite aus dem aktuellen Druckerzustand setzen – ohne Neuaufbau.</summary>
    public void PrintLive()
    {
        if (CurrentView != "3d-druck") return;
        foreach (var (serial, tb) in _prFleetState) tb.Text = "  " + FleetStateText(serial);
        if (_prLinkBlock is { } lb) { lb.Text = LinkText(); lb.Foreground = _bambu is { Connected: true } ? Brush.Parse("#2FBF71") : Brush.Parse("#F5A524"); }
        if (_bambu is not { } c) return;
        var st = c.Status;
        if (_prStateBlock is { } s) s.Text = $"{st.StateText}{(st.File.Length > 0 ? $" · {st.File}" : "")}";
        if (_prBar is { } bar) bar.Value = st.Percent;
        if (_prInfoBlock is { } info) info.Text = StatusLine(st);
        if (_prPauseBtn is { } pb) pb.Content = st.State == "PAUSE" ? "Weiter" : "Pause";
        var d = c.Details;
        if (_prLightBtn is { } light) light.Content = d.LightOn == true ? "Licht aus" : "Licht an";
        if (_prSpeedBox is { IsDropDownOpen: false } sb && d.SpeedLevel is >= 1 and <= 4 && sb.SelectedIndex != d.SpeedLevel - 1)
        {
            _prSyncing = true; try { sb.SelectedIndex = d.SpeedLevel - 1; } finally { _prSyncing = false; } // vom Drucker gesetzt: kein Befehl zurück
        }
        // Filamente und Meldungen nur neu zeichnen, wenn sich daran etwas geändert hat
        var sig = DetailsSig(c);
        if (_prDetailsHost is { } host && sig != _prDetailsSig) { _prDetailsSig = sig; host.Content = PrinterDetailsView(c); }
    }

    static string StatusLine(BambuStatus st) =>
        $"{st.Percent} % · noch {st.RemainingMin / 60} h {st.RemainingMin % 60} min · Schicht {st.Layer}/{st.TotalLayers} · Düse {st.Nozzle:0}/{st.NozzleTarget:0} °C · Bett {st.Bed:0}/{st.BedTarget:0} °C";

    static string DetailsSig(BambuClient c) =>
        string.Join("|", c.Details.Trays.Select(t => $"{t.Ams}{t.Slot}{t.Type}{t.ColorHex}{t.RemainPercent}{t.Active}")) + "#" + string.Join(",", c.Details.Hms.Select(h => h.Id)) + "#" + c.Status.ErrorCode;

    string FleetStateText(string serial)
    {
        var cl = _fleet.GetValueOrDefault(serial);
        var st = cl?.Status;
        return cl is null ? "nicht verbunden" : !cl.Connected ? "getrennt" : st!.State == "RUNNING" ? $"druckt {st.Percent} % · noch {st.RemainingMin} min" : st!.StateText;
    }

    string LinkText()
    {
        if (_bambu is { Connected: true }) return "● Verbunden" + (_prDevOk.TryGetValue(Printer?.Serial ?? "", out var ok) ? ok ? " · Steuerung wirkt" : " · Steuerung ohne Wirkung (Entwicklermodus aus?)" : "");
        if (_prReconnecting) return "● Getrennt – verbinde neu …";
        if (_prRetrying) return $"● Getrennt – versuche weiter (alle {PrinterRetryEvery.TotalSeconds:0} s)";
        return _bambu is not null ? "● Getrennt" : "○ Nicht verbunden";
    }

    // ───────────── Neu verbinden nach Abbruch ─────────────
    bool _prReconnecting, _prUserDisconnect;
    Func<Task<Stream>>? _prOpenStream;
    /// <summary>Wartezeiten zwischen den Versuchen, nach einem Abbruch neu zu verbinden (für Tests kürzbar).</summary>
    public TimeSpan[] PrinterReconnectDelays { get; set; } = [TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(15)];
    public bool PrinterReconnecting => _prReconnecting;

    void OnPrinterLost(BambuClient c, BambuPrinter p, string why)
    {
        if (!ReferenceEquals(_bambu, c) || _prUserDisconnect) return;
        PrintSay($"Verbindung zu „{p.Name}“ verloren: {why}");
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.getrennt", p.Name);
        _ = Reconnect(c, p);
    }

    async Task Reconnect(BambuClient lost, BambuPrinter p)
    {
        if (_prReconnecting) return;
        _prReconnecting = true; PrintLive();
        try
        {
            foreach (var (wait, i) in PrinterReconnectDelays.Select((w, i) => (w, i)))
            {
                await Task.Delay(wait);
                if (_prUserDisconnect || !ReferenceEquals(_bambu, lost) || Printer?.Serial != p.Serial) return;
                if (await ConnectPrinter(_prOpenStream, quiet: true)) { PrintSay($"Wieder verbunden mit „{p.Name}“ (Versuch {i + 1})."); return; }
            }
            PrintSay($"„{p.Name}“ bleibt getrennt. Trendo versucht es im Hintergrund alle {PrinterRetryEvery.TotalSeconds:0} Sekunden weiter. Ist der Drucker an und im WLAN? „Verbindung prüfen“ zeigt, woran es liegt.");
        }
        finally { _prReconnecting = false; PrintLive(); }
        _ = RetryInBackground(lost, p);
    }

    /// <summary>T-0819 (M4): Nach den schnellen Versuchen weiter probieren, solange niemand bewusst getrennt hat und kein anderer Drucker gewählt ist.</summary>
    public TimeSpan PrinterRetryEvery { get; set; } = TimeSpan.FromSeconds(30);
    bool _prRetrying;
    public bool PrinterRetrying => _prRetrying;

    async Task RetryInBackground(BambuClient lost, BambuPrinter p)
    {
        if (_prRetrying) return;
        _prRetrying = true; PrintLive();
        try
        {
            while (!_closingWindow3d && !_prUserDisconnect && ReferenceEquals(_bambu, lost) && Printer?.Serial == p.Serial)
            {
                await Task.Delay(PrinterRetryEvery);
                if (_closingWindow3d || _prUserDisconnect || !ReferenceEquals(_bambu, lost) || Printer?.Serial != p.Serial) return;
                if (await ConnectPrinter(_prOpenStream, quiet: true)) { PrintSay($"Wieder verbunden mit „{p.Name}“."); return; }
            }
        }
        finally { _prRetrying = false; PrintLive(); }
    }

    // ───────────── Zertifikat ─────────────
    bool _prCertProblem;
    /// <summary>Für Tests: Zertifikat-Problem wie nach „Verbindung prüfen“ setzen (dort wird die Adresse nicht zurückgenommen).</summary>
    internal bool PrinterCertProblem { get => _prCertProblem; set => _prCertProblem = value; }
    bool _prCertAsk;
    /// <summary>T-0819 Sicherheit: Datei mit dem gemerkten Fingerabdruck. Die Seriennummer wird streng geprüft, und der Pfad muss im 3D-Druck-Ordner bleiben –
    /// sonst Abbruch mit Meldung (die Seriennummer kann aus der Netzsuche stammen).</summary>
    string CertFile(string serial) => BambuSerial.FileIn(PrintDir, "zertifikat-", serial, ".txt");

    /// <summary>T-0819 Sicherheit: „Zertifikat zurücksetzen“ nie für eine Adresse aus der Netzsuche – sonst ließe sich ein fremdes Gerät dort per „erstes Zertifikat merken“ anpinnen.</summary>
    static bool CertResetAllowed(BambuPrinter? p) => p is { IpAuto: false, IpFromDiscovery: false };

    /// <summary>Gemerkten Fingerabdruck vergessen – beim nächsten Verbinden merkt Trendo sich das neue Zertifikat (z. B. nach einem Firmware-Update).</summary>
    public void ResetPrinterCertificate()
    {
        _prCertAsk = false;
        if (Printer is not { } p) return;
        if (!CertResetAllowed(p)) { PrintSay("Die Adresse dieses Druckers stammt aus der Netzsuche. Zertifikat zurücksetzen geht erst, wenn du die Adresse am Druckerbildschirm abgelesen und unter „Profi“ von Hand gespeichert hast."); return; }
        try { if (File.Exists(CertFile(p.Serial))) File.Delete(CertFile(p.Serial)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException) { PrintSay("Zurücksetzen ging nicht: " + FriendlyError.Say(e)); return; }
        _prCertProblem = false;
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.zertifikat.zurueck", p.Name);
        PrintSay("Zertifikat zurückgesetzt. Beim nächsten „Verbinden“ merkt sich Trendo das aktuelle Zertifikat des Druckers.");
    }

    // ───────────── Verbindung prüfen ─────────────
    List<BambuDiag.Step>? _prDiag; bool _prDiagRunning;
    public IReadOnlyList<BambuDiag.Step>? PrinterDiagnosis => _prDiag;

    public async Task RunPrinterDiagnosis()
    {
        if (Printer is not { } p) { PrintSay("Erst einen Drucker eintragen oder finden."); return; }
        if (_opt.Isolated) { PrintSay("In diesem Modus ist das Heimnetz gesperrt – Prüfen geht nicht."); return; }
        if (_prDiagRunning) return;
        _prDiagRunning = true; _prDiag = null; PrintSay("Prüfe die Verbindung Schritt für Schritt …"); PrintRefresh();
        try
        {
            _prDiag = await BambuDiag.RunAsync(p, _core.Secrets.Get(p.SecretKey), BambuNetPro.OwnIps(), () => Thumb(p), t => RememberThumb(p, t), CancellationToken.None);
            var bad = _prDiag.FirstOrDefault(s => s.Ok == false);
            _prCertProblem = _prDiag.Any(s => s.Ok == false && s.Detail.Contains("Zertifikat", StringComparison.Ordinal));
            PrintSay(bad is null ? "Alles geprüft – die Verbindung zum Drucker klappt." : $"Hängt bei: {bad.Title}. {bad.Detail}");
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.pruefen", $"{p.Name}: " + string.Join(" ", _prDiag.Select(s => s.Id + "=" + (s.Ok switch { true => "ok", false => "fehler", _ => "-" }))));
        }
        catch (Exception ex) when (ex is not OutOfMemoryException) { PrintSay("Prüfen brach ab: " + FriendlyError.Say(ex)); }
        finally { _prDiagRunning = false; PrintRefresh(); }
    }

    Control? PrinterDiagCard()
    {
        if (_prDiag is not { } steps && !_prDiagRunning) return null;
        var sp = new StackPanel { Name = "print-diag", Spacing = 4, Children = { H("Verbindung prüfen", 13) } };
        if (_prDiagRunning) sp.Children.Add(P("Läuft …", Muted, 12));
        foreach (var s in _prDiag ?? [])
        {
            var mark = s.Ok switch { true => "✓", false => "✕", _ => "–" };
            var col = s.Ok switch { true => Brush.Parse("#2FBF71"), false => Brush.Parse("#F87171"), _ => Muted };
            var row = new StackPanel { Name = "print-diag-" + s.Id, Spacing = 1, Children = { new TextBlock { Text = $"{mark} {s.Title}", Foreground = col, FontSize = 12.5, FontWeight = FontWeight.SemiBold }, P(s.Detail, Muted, 11.5) } };
            AutomationProperties.SetName(row, $"{s.Title}: {(s.Ok switch { true => "klappt", false => "klappt nicht", _ => "übersprungen" })}. {s.Detail}");
            sp.Children.Add(row);
        }
        return new Border { CornerRadius = new CornerRadius(8), Background = Brush.Parse("#141E2E"), Padding = new Thickness(10), Child = sp };
    }

    Control CertResetCard()
    {
        // T-0819 (L2): erst fragen, dann zurücksetzen
        var row = new WrapPanel();
        if (!_prCertAsk)
        {
            var ask = new Button { Name = "print-cert-ask", Content = "Zertifikat zurücksetzen …" };
            ask.Click += (_, _) => { _prCertAsk = true; PrintRefresh(); FocusByName("print-cert-no"); };
            row.Children.Add(ask);
        }
        else
        {
            var reset = new Button { Name = "print-cert-reset", Content = "Ja, zurücksetzen", Background = Brush.Parse("#B45309"), Foreground = Brushes.White };
            reset.Click += (_, _) => { ResetPrinterCertificate(); PrintRefresh(); FocusByName("print-connect"); };
            var no = new Button { Name = "print-cert-no", Content = "Nein, lieber nicht", Margin = new Thickness(6, 0, 0, 0) };
            no.Click += (_, _) => { _prCertAsk = false; PrintRefresh(); FocusByName("print-cert-ask"); };
            row.Children.Add(new TextBlock { Text = "Hast du am Drucker die Firmware erneuert?", Foreground = Text, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            row.Children.Add(reset); row.Children.Add(no);
        }
        return new Border { Name = "print-cert-card", CornerRadius = new CornerRadius(8), Background = Brush.Parse("#33F59E0B"), Padding = new Thickness(10), Child = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = "Der Drucker meldet sich anders als beim ersten Mal", Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            P("Trendo merkt sich beim ersten Verbinden das Sicherheitszertifikat des Druckers. Nach einem Firmware-Update bekommt der Drucker ein neues – dann hier zurücksetzen. Hast du nichts am Drucker geändert, lieber nicht zurücksetzen: Dann könnte sich ein anderes Gerät im Netz als dein Drucker ausgeben.", Muted, 12),
            row } } };
    }

    /// <summary>Fokus auf ein Steuerelement der 3D-Druck-Seite setzen (nach einem Neuaufbau).</summary>
    /// <returns>false, wenn es das Element nicht gibt oder es gerade gesperrt ist (dann kann es keinen Fokus bekommen).</returns>
    bool FocusByName(string name)
    {
        if (ActivePageRoot is not { } root || Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Control>().FirstOrDefault(c => c.Name == name && c.Focusable && c.IsEffectivelyEnabled) is not { } c) return false;
        // frisch gebaute Seite: Inhalte in ContentControls hängen erst nach dem nächsten Layout im Fenster – vorher nimmt Avalonia keinen Fokus an
        if (!Avalonia.VisualTree.VisualExtensions.IsAttachedToVisualTree(c)) UpdateLayout();
        return c.Focus(NavigationMethod.Tab);
    }

    // ───────────── Einstellungen und Stufen ─────────────
    /// <summary>Stufe „Einfach“ (fünf Regler und „Drucken“) oder „Profi“ (alles).</summary>
    public bool PrintPro { get => PrintPrefs.Pro; set { FlushPrintPrefs(); PrintPrefs = PrintPrefs with { Pro = value }; } }

    /// <summary>Druckermodell für Vorlagen und Platte: gespeichertes Modell des Druckers, sonst Auswahl im Studio, sonst A1.</summary>
    public string PrintModel => Printer is { Model.Length: > 0 } p ? p.Model : PrintPrefs.Model is { Length: > 0 } m ? m : "A1";

    public static readonly string[] PrinterModels = ["A1 mini", "A1", "P1P", "P1S", "P2S", "X1", "X1 Carbon", "X1E", "H2D"];

    /// <summary>Druckplatte des gewählten Modells – aus den Vorlagen des Slicers, sonst aus der Tabelle.</summary>
    public PrintPrep.Plate PrintPlateSize
    {
        get
        {
            if (_prPlateFor == PrintModel && _prPlate is { } cached) return cached;
            var plate = SlicerExe() is { } exe && BambuProfiles.Root(exe.Exe) is { } root && BambuProfiles.Plate(root, PrintModel) is { } fromSlicer ? fromSlicer : PrintPrep.PlateFor(PrintModel);
            _prPlateFor = PrintModel; _prPlate = plate; return plate;
        }
    }
    PrintPrep.Plate? _prPlate; string? _prPlateFor;

    public void SetPrintModel(string model)
    {
        if (!PrinterModels.Contains(model)) throw new ArgumentException("Unbekanntes Druckermodell.");
        FlushPrintPrefs(); PrintPrefs = PrintPrefs with { Model = model };
        if (Printer is { } p && p.Model != model) { Printer = p with { Model = model }; AtomicFile.WriteAllText(Path.Combine(PrintDir, "drucker.json"), System.Text.Json.JsonSerializer.Serialize(Printer)); BambuFleet.Upsert(PrintDir, Printer); }
        _prPlate = null;
        if (_prSingle is { } single) PrintSet(single, _prOrient); // Platte und Maßprüfung neu
        PrintSay($"Drucker: {model} · Druckfläche {PrintPlateSize.W:0} × {PrintPlateSize.D:0} × {PrintPlateSize.H:0} mm.");
    }

    public void SetPrintQuality(PrintQuality q)
    {
        FlushPrintPrefs(); PrintPrefs = PrintPrefs with { Quality = q };
        var (layer, walls, infill) = PrintPrefs.Estimate(q);
        PrintSetSettings(PrintSettings with { Layer = layer, Walls = walls, Infill = infill });
    }

    public void SetPrintSupports(bool on) { FlushPrintPrefs(); PrintPrefs = PrintPrefs with { Supports = on }; PrintUnprepare(); PrintSay(on ? "Stützen an – Bambu Studio setzt sie beim Vorbereiten automatisch." : "Stützen aus."); }

    public void SetSpoolPrice(double euroPerKg)
    {
        if (euroPerKg is < 1 or > 500) throw new ArgumentException("Spulenpreis bitte zwischen 1 und 500 € je kg.");
        // T-0821i: Beim Aufbau der Seite meldet das Feld den gespeicherten Preis als Eingabe – ohne echte Änderung nichts merken und nichts (verzögert) schreiben.
        // Vorher entstand 3d-druck/einstellungen.json bis zu 0,7 s nach dem bloßen Ansehen (Ursache für den roten T0814-Wächter unter Last).
        if (PrintPrefs.EuroPerKg.Equals(euroPerKg)) return;
        SetPrintPrefsSoon(PrintPrefs with { EuroPerKg = euroPerKg }); // T-0819: beim Tippen entprellt speichern
    }

    // ───────────── Zahlen vor dem Druck ─────────────
    SliceInfo? _prSliceInfo; string? _prSliceInfoFile;
    TextBlock? _prNumTime, _prNumGrams, _prNumEuro, _prNumHint;
    /// <summary>Genaue Werte aus der vorbereiteten Datei (Bambu Studio), null wenn noch nicht vorbereitet.</summary>
    public SliceInfo? PrintSliceInfo { get { RefreshSliceInfo(); return _prSliceInfo; } }

    void RefreshSliceInfo()
    {
        if (PrintFile is not { } f || !f.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) { _prSliceInfo = null; _prSliceInfoFile = null; return; }
        if (_prSliceInfoFile == f) return;
        _prSliceInfoFile = f;
        try { _prSliceInfo = SliceInfo.Read(f); } catch (Exception e) when (e is InvalidDataException or IOException or System.Xml.XmlException or UnauthorizedAccessException) { _prSliceInfo = null; }
    }

    (string Time, string Grams, string Euro, string Hint) Numbers()
    {
        var price = PrintPrefs.EuroPerKg;
        if (PrintSliceInfo is { Seconds: > 0 } i) return (i.DurationText, $"{i.Grams:0.#} g", $"{i.Euro(price):0.00} €", "Genau gerechnet von Bambu Studio für dieses Druckermodell.");
        if (PrintEstimate is { } e)
        {
            var euro = Geld.Runden(e.Grams / 1000 * price);
            return ($"ca. {(int)e.Time.TotalHours} h {e.Time.Minutes:00} min", $"ca. {e.Grams:0.#} g", $"ca. {euro:0.00} €", "Schätzung – genau nach „Für den Drucker vorbereiten“.");
        }
        return ("–", "–", "–", "Erscheint, sobald ein Modell auf der Platte liegt.");
    }

    void RefreshNumbers()
    {
        var (t, g, e, h) = Numbers();
        if (_prNumTime is { } a) a.Text = t; if (_prNumGrams is { } b) b.Text = g; if (_prNumEuro is { } c) c.Text = e; if (_prNumHint is { } d) d.Text = h;
    }

    Control NumbersCard()
    {
        var (t, g, e, h) = Numbers();
        TextBlock Big(string name, string v) => new() { Name = name, Text = v, Foreground = Text, FontSize = 20, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
        Control Tile(string label, TextBlock v) { var sp = new StackPanel { Spacing = 0, Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 11.5 }, v } }; AutomationProperties.SetName(sp, label); return new Border { Padding = new Thickness(10, 6), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#141E2E"), Margin = new Thickness(0, 0, 6, 6), MinWidth = 88, Child = sp }; }
        _prNumTime = Big("print-num-time", t); _prNumGrams = Big("print-num-grams", g); _prNumEuro = Big("print-num-euro", e);
        _prNumHint = new TextBlock { Name = "print-num-hint", Text = h, Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap };
        var price = new TextBox { Name = "print-spool-price", Text = PrintPrefs.EuroPerKg.ToString("0.##", System.Globalization.CultureInfo.CurrentCulture), Width = 70 };
        AutomationProperties.SetName(price, "Spulenpreis in Euro je Kilogramm");
        price.TextChanged += (_, _) =>
        {
            if (double.TryParse((price.Text ?? "").Replace('.', ','), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.GetCultureInfo("de-DE"), out var v) && v is >= 1 and <= 500) { SetSpoolPrice(v); RefreshNumbers(); }
        };
        return new StackPanel { Name = "print-numbers", Spacing = 4, Children = {
            H("Vor dem Druck", 14),
            new WrapPanel { Children = { Tile("Dauer", _prNumTime), Tile("Filament", _prNumGrams), Tile("Kosten", _prNumEuro) } },
            _prNumHint,
            new WrapPanel { Children = { new TextBlock { Text = "Spulenpreis", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, price, new TextBlock { Text = " € je kg", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } } } };
    }

    // ───────────── Ampel „druckbar?“ ─────────────
    /// <summary>Grün = druckbar, Gelb = geht mit Stützen oder anderer Lage, Rot = passt nicht auf die Platte. Null ohne Modell.</summary>
    public (string Color, string Text)? PrintTraffic
    {
        get
        {
            if (_prReport is not { } r) return null;
            var plate = PrintPlateSize;
            if (!r.Fits) return ("rot", $"Passt nicht auf die Platte des {PrintModel} ({plate.W:0} × {plate.D:0} × {plate.H:0} mm).");
            if (r.OverhangCm2 > 0.5 && !PrintPrefs.Supports) return ("gelb", $"{r.OverhangCm2:0.#} cm² hängen frei in der Luft – mit Stützen oder anders aufgestellt druckbar.");
            return ("gruen", r.OverhangCm2 > 0.5 ? "Druckbar – mit Stützen." : "Druckbar.");
        }
    }

    /// <summary>Ein-Klick-Lösung: so weit verkleinern, dass das Modell mit Rand auf die Platte passt.</summary>
    public void PrintFitToPlate()
    {
        if (_prReport is not { } r || _prSingle is null) return;
        var plate = PrintPlateSize;
        var k = Math.Min(Math.Min((plate.W - 10) / Math.Max(1, r.SizeX), (plate.D - 10) / Math.Max(1, r.SizeY)), (plate.H - 2) / Math.Max(1, r.SizeZ));
        if (k >= 1) return;
        PrintScale(Math.Floor(_prScale * k));
    }

    Control? TrafficCard()
    {
        if (PrintTraffic is not { } t) return null;
        var (bg, fg, label) = t.Color switch { "rot" => ("#33F87171", "#F87171", "Nicht druckbar"), "gelb" => ("#33F5A524", "#F5A524", "Druckbar mit Hilfe"), _ => ("#332FBF71", "#2FBF71", "Druckbar") };
        var sp = new StackPanel { Spacing = 6, Children = {
            new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new Border { Width = 14, Height = 14, CornerRadius = new CornerRadius(7), Background = Brush.Parse(fg), VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Name = "print-ampel-label", Text = label, Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold } } },
            new TextBlock { Name = "print-ampel-text", Text = t.Text, Foreground = Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap } } };
        var fixes = new WrapPanel();
        Button Fix(string name, string text, Action a) { var b = new Button { Name = name, Content = text, Margin = new Thickness(0, 0, 6, 6), Background = Accent, Foreground = OnAccent }; b.Click += (_, _) => { a(); PrintRefresh(); if (FocusManager?.GetFocusedElement() is not Control { Name.Length: > 0 }) FocusByName("print-go"); }; return b; }
        if (t.Color == "rot") fixes.Children.Add(Fix("print-fix-fit", "Passend verkleinern", PrintFitToPlate));
        if (t.Color == "gelb") { fixes.Children.Add(Fix("print-fix-supports", "Stützen einschalten", () => SetPrintSupports(true))); fixes.Children.Add(Fix("print-fix-orient", "Besser aufstellen", PrintAutoOrient)); }
        if (fixes.Children.Count > 0) sp.Children.Add(fixes);
        var card = new Border { Name = "print-ampel", Background = Brush.Parse(bg), CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = sp };
        AutomationProperties.SetName(card, $"Druckbar? {label}. {t.Text}");
        return card;
    }

    // ───────────── Einfach: fünf Regler ─────────────
    Control SimpleSettingsCard()
    {
        var pr = PrintPrefs;
        var quality = new ComboBox { Name = "print-quality", ItemsSource = Enum.GetValues<PrintQuality>().Select(PrintPrefs.Label).ToList(), SelectedIndex = (int)pr.Quality, MinWidth = 260, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(quality, "Qualität");
        quality.SelectionChanged += (_, _) => { if (quality.SelectedIndex >= 0 && (PrintQuality)quality.SelectedIndex != PrintPrefs.Quality) { SetPrintQuality((PrintQuality)quality.SelectedIndex); } };
        var mat = new ComboBox { Name = "print-simple-material", ItemsSource = Slicer.Materials.Select(x => x.Name).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(Slicer.Materials, x => x.Id == PrintSettings.Material)), MinWidth = 160 };
        AutomationProperties.SetName(mat, "Material");
        mat.SelectionChanged += (_, _) => { var id = Slicer.Materials[Math.Max(0, mat.SelectedIndex)].Id; if (id != PrintSettings.Material) { FlushPrintPrefs(); PrintPrefs = PrintPrefs with { Material = id }; PrintSetSettings(PrintSettings with { Material = id }); } };
        var sup = new CheckBox { Name = "print-supports", Content = "Stützen (für Teile, die in der Luft hängen)", IsChecked = pr.Supports };
        sup.IsCheckedChanged += (_, _) => { if ((sup.IsChecked == true) != PrintPrefs.Supports) { SetPrintSupports(sup.IsChecked == true); PrintRefresh(); } };
        var size = new Slider { Name = "print-size", Minimum = 10, Maximum = 300, Value = _prScale, Width = 180, TickFrequency = 5, IsSnapToTickEnabled = true };
        AutomationProperties.SetName(size, "Größe in Prozent");
        var sizeLabel = new TextBlock { Name = "print-size-label", Text = $"Größe {_prScale:0} %", Foreground = Text, FontSize = 12, Width = 90, VerticalAlignment = VerticalAlignment.Center };
        // T-0819 (H1): Tastatur und Maus entprellt – erst wenn der Wert kurz ruht, wird neu gerechnet (nicht bei jedem Pfeiltasten-Schritt)
        size.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) { sizeLabel.Text = $"Größe {size.Value:0} %"; PrintScaleSoon(size.Value); } };
        size.PointerCaptureLost += (_, _) => PrintScaleNow();
        var copies = new NumericUpDown { Name = "print-simple-copies", Minimum = 1, Maximum = 100, Value = _prCopies, Increment = 1, FormatString = "0", Width = 120 };
        AutomationProperties.SetName(copies, "Anzahl Kopien");
        copies.ValueChanged += (_, _) => { if (copies.Value is { } v && (int)v != _prCopies) { try { PrintCopies((int)v); } catch (ArgumentException ex) { PrintSay(ex.Message); } } };
        Control Row(string label, Control c) => new DockPanel { Children = { Dk(new TextBlock { Text = label, Foreground = Muted, FontSize = 12, Width = 70, VerticalAlignment = VerticalAlignment.Center }, Avalonia.Controls.Dock.Left), c } };
        return new StackPanel { Name = "print-simple", Spacing = 8, Children = {
            H("Druck einstellen", 14),
            Row("Qualität", quality), Row("Material", mat), sup,
            new WrapPanel { Children = { sizeLabel, size } },
            Row("Kopien", copies) } };
    }

    DispatcherTimer? _prScaleTimer; double _prScalePending = double.NaN;
    /// <summary>Wartezeit des Größen-Reglers, bevor neu gerechnet wird.</summary>
    public TimeSpan PrintScaleDelay { get; set; } = TimeSpan.FromMilliseconds(450);
    void PrintScaleSoon(double v)
    {
        if (Math.Abs(v - _prScale) <= 0.1) { _prScaleTimer?.Stop(); _prScalePending = double.NaN; return; }
        _prScalePending = v;
        _prScaleTimer ??= new DispatcherTimer(PrintScaleDelay, DispatcherPriority.Background, (_, _) => PrintScaleNow());
        _prScaleTimer.Interval = PrintScaleDelay; _prScaleTimer.Stop(); _prScaleTimer.Start();
    }
    /// <summary>Offene Größenänderung des Reglers sofort anwenden.</summary>
    public void PrintScaleNow()
    {
        _prScaleTimer?.Stop();
        if (double.IsNaN(_prScalePending)) return;
        var v = _prScalePending; _prScalePending = double.NaN;
        if (Math.Abs(v - _prScale) > 0.1) PrintScale(v);
    }

    // ───────────── Drucken mit einem Knopf ─────────────
    /// <summary>„Drucken“: vorbereiten (falls nötig), dann Bestätigung mit Zahlen – oder ohne Verbindung die Übergabe an Bambu Connect anbieten.</summary>
    public async Task PrintGo()
    {
        if (PrintFile is null) { PrintSay("Erst ein Modell wählen: oben „Datei wählen …“ oder „Modell suchen“."); return; }
        if (!PrintFile.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) { await PrepareForPrint(); if (PrintFile is null || !PrintFile.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) return; }
        if (_bambu is not { Connected: true }) { _prOfferConnect = true; PrintSay("Druckfertig. Zum Drucken den Drucker verbinden (links „Verbinden“) – oder die Datei an Bambu Connect übergeben."); PrintRefresh(); return; }
        AskPrint(); PrintRefresh(); FocusByName("print-confirm-yes");
    }
    bool _prOfferConnect;

    /// <summary>Übergabe an Bambu Connect (offizielles Programm von Bambu Lab für Drucker im Cloud-Modus) – Trendo öffnet nur den Link, sonst nichts.</summary>
    public string BambuConnectLink(string file) => $"bambu-connect://import-file?path={Uri.EscapeDataString(file)}&name={Uri.EscapeDataString(Path.GetFileName(file).Replace(".gcode.3mf", "", StringComparison.OrdinalIgnoreCase))}&version=1.0.0";

    // ───────────── Druckverlauf, Wartung ─────────────
    public IReadOnlyList<PrintJob> PrintJobs => PrintHistory.Load(PrintDir);

    void HistoryStart(BambuPrinter p, string file)
    {
        RefreshSliceInfo();
        var i = _prSliceInfo;
        try { PrintHistory.Add(PrintDir, new(Guid.NewGuid().ToString("N")[..8], DateTimeOffset.Now, p.Serial, p.Name, Path.GetFileName(file), i?.Seconds ?? 0, i?.Grams ?? 0, i?.Euro(PrintPrefs.EuroPerKg) ?? 0, "gestartet")); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { PrintSay("Druck läuft – nur der Eintrag im Druckverlauf ging nicht: " + FriendlyError.Say(e)); } // der Druck ist schon gestartet
    }

    Control HistoryCard()
    {
        var jobs = PrintJobs;
        var sp = new StackPanel { Name = "print-history", Spacing = 4, Children = { H("Druckverlauf", 14) } };
        if (jobs.Count == 0) sp.Children.Add(P("Noch keine Drucke aus Trendo.", Muted, 12));
        foreach (var j in jobs.TakeLast(8).Reverse())
            sp.Children.Add(P($"{j.Start.LocalDateTime:dd.MM. HH:mm} · {j.PrinterName} · {j.File} · {j.ResultText}" + (j.Grams > 0 ? $" · {j.Grams:0.#} g · {j.Euro:0.00} €" : ""), Text, 12));
        if (jobs.Count > 0) sp.Children.Add(P($"Gesamt: {jobs.Count} Drucke · {jobs.Sum(j => j.Grams) / 1000:0.##} kg Filament · {jobs.Sum(j => j.Euro):0.00} €", Muted, 12));
        if (Printer is { } p)
        {
            var hours = PrintHistory.Hours(jobs, p.Serial);
            var due = PrintMaintenance.Due(PrintDir, p.Serial, hours);
            sp.Children.Add(H("Wartung", 13));
            sp.Children.Add(P($"„{p.Name}“: {hours:0.#} Druckstunden aus Trendo.", Muted, 12));
            if (due.Count == 0) sp.Children.Add(P("✓ Nichts fällig.", SchriftFarbe("#2FBF71"), 12));
            foreach (var (t, since) in due)
            {
                var tt = t; var ok = new Button { Name = "print-maint-" + t.Id, Content = "Erledigt", Padding = new Thickness(8, 2) };
                ok.Click += (_, _) => { PrintMaintenance.Done(PrintDir, p.Serial, tt.Id, hours); _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.wartung", $"{p.Name}: {tt.Title}"); PrintRefresh(); };
                sp.Children.Add(new DockPanel { Children = { Dk(ok, Avalonia.Controls.Dock.Right), new StackPanel { Children = { P($"⚠ {t.Title} (seit {since:0} h)", SchriftFarbe("#F5A524"), 12), P(t.How, Muted, 11.5) } } } });
            }
        }
        return sp;
    }

    // ───────────── Windows-Meldung ─────────────
    /// <summary>Für Tests: statt der echten Windows-Meldung (Titel, Text, Warnung).</summary>
    public Action<string, string, bool>? OsNotifyOverride { get; set; }

    void OsNotify(string title, string text, bool warning)
    {
        if (OsNotifyOverride is { } fake) { fake(title, text, warning); return; }
        if (_opt.Isolated) return;
        var hwnd = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        WinNotify.Show(hwnd, title, text, warning);
    }

    // ───────────── Einrichtungsassistent ─────────────
    int _prWizStep = -1; bool _prWizDevOk;
    public int PrintWizardStep => _prWizStep;
    public void PrintWizard(int step) { _prWizStep = step; PrintRefresh(); }

    Control? WizardCard()
    {
        if (_prWizStep < 0) return null;
        var titles = new[] { "Drucker finden", "Zugangscode eintippen", "Entwicklermodus", "Verbindung testen" };
        var sp = new StackPanel { Name = "print-wizard", Spacing = 8 };
        var dots = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        AutomationProperties.SetName(dots, $"Schritt {_prWizStep + 1} von {titles.Length}: {titles[_prWizStep]}"); // T-0819 (L6): für Bildschirmleser nummeriert
        for (var i = 0; i < titles.Length; i++)
            dots.Children.Add(new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = i == _prWizStep ? Accent : i < _prWizStep ? Brush.Parse("#2FBF71") : Brush.Parse("#2A3444"),
                Child = new TextBlock { Text = (i + 1).ToString(), Foreground = i == _prWizStep ? OnAccent : Text, FontSize = 12, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } });
        sp.Children.Add(new DockPanel { Children = { Dk(dots, Avalonia.Controls.Dock.Right), new TextBlock { Name = "print-wizard-title", Text = $"Einrichten · Schritt {_prWizStep + 1} von {titles.Length}: {titles[_prWizStep]}", Foreground = Text, FontSize = 14, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center } } });
        // „Bild“ des Druckerbildschirms: wohin am Drucker tippen
        Control Screen(string path, string hint) => new Border { CornerRadius = new CornerRadius(10), Background = Brush.Parse("#0A0F18"), BorderBrush = Brush.Parse("#3A4558"), BorderThickness = new Thickness(6), Padding = new Thickness(12, 10),
            Child = new StackPanel { Spacing = 4, Children = { new TextBlock { Text = "Druckerbildschirm", Foreground = Brush.Parse("#A3B1C6"), FontSize = 10.5 }, new TextBlock { Text = path, Foreground = Brush.Parse("#E2E8F0"), FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }, new TextBlock { Text = hint, Foreground = SchriftFarbe("#94A3B8"), FontSize = 11.5, TextWrapping = TextWrapping.Wrap } } } };
        Button Nav(string name, string text, Action a, bool primary = false) { var b = new Button { Name = name, Content = text, Margin = new Thickness(0, 0, 6, 0) }; if (primary) { b.Background = Accent; b.Foreground = OnAccent; } b.Click += (_, _) => a(); return b; }
        switch (_prWizStep)
        {
            case 0:
                sp.Children.Add(Screen("Einstellungen ▸ WLAN", "Der Drucker muss im selben WLAN sein wie dieser PC (2,4 GHz)."));
                sp.Children.Add(P("Trendo hört ein paar Sekunden ins Heimnetz. Gefundene Drucker erscheinen darunter – „Übernehmen“ trägt Name, IP und Seriennummer ein.", Muted, 12));
                sp.Children.Add(PrinterFindCard());
                break;
            case 1:
                sp.Children.Add(Screen("Einstellungen ▸ Netzwerk ▸ Nur LAN", "Dort steht der 8-stellige Zugangscode (Access Code)."));
                var code = new TextBox { Name = "print-wizard-code", PasswordChar = '•', PlaceholderText = "Zugangscode (8 Zeichen)", Width = 200 };
                AutomationProperties.SetName(code, "Zugangscode des Druckers");
                var save = Nav("print-wizard-code-save", "Speichern", () =>
                {
                    if (Printer is not { } p) { PrintSay("Erst im Schritt 1 einen Drucker übernehmen."); return; }
                    if ((code.Text ?? "").Trim().Length < 6) { PrintSay("Der Zugangscode hat 8 Zeichen."); return; }
                    _core.Secrets.Set(p.SecretKey, code.Text!.Trim()); _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.zugangscode", p.Name);
                    PrintWizard(2);
                }, true);
                sp.Children.Add(new WrapPanel { Children = { code, new Border { Width = 6 }, save } });
                sp.Children.Add(P("Der Code wird verschlüsselt in Windows gespeichert, nie in einer Datei.", Muted, 11.5));
                break;
            case 2:
                sp.Children.Add(Screen("Einstellungen ▸ Netzwerk ▸ Entwicklermodus", "Schalter „Entwicklermodus“ (Developer Mode) einschalten."));
                sp.Children.Add(new Border { Name = "print-wizard-warn", Background = Brush.Parse("#33F87171"), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Child = new StackPanel { Spacing = 4, Children = {
                    new TextBlock { Text = "Wichtig: Danach geht die App „Bambu Handy“ nicht mehr", Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
                    P("Im Entwicklermodus spricht der Drucker nur noch mit Programmen im Heimnetz. Bambu Handy und der Fernzugriff von unterwegs funktionieren dann nicht. Bambu Lab gibt für diesen Modus keine Hilfe. Ohne ihn kann Trendo den Drucker nur beobachten, aber nicht starten oder steuern. Ausschalten geht jederzeit an derselben Stelle.", Text, 12) } } });
                var okBox = new CheckBox { Name = "print-wizard-dev-ok", Content = "Verstanden, Entwicklermodus ist an", IsChecked = _prWizDevOk };
                okBox.IsCheckedChanged += (_, _) => _prWizDevOk = okBox.IsChecked == true;
                sp.Children.Add(okBox);
                sp.Children.Add(P("Lieber ohne? Dann „Überspringen“ – drucken geht weiterhin über die Übergabe an Bambu Connect.", Muted, 11.5));
                break;
            case 3:
                sp.Children.Add(P("Trendo prüft jetzt Schritt für Schritt: Netz, Erreichbarkeit, Anmeldung, Zustand, Dateiübertragung, Kamera. Nichts davon heizt oder bewegt den Drucker.", Muted, 12));
                sp.Children.Add(Nav("print-wizard-test", _prDiagRunning ? "Prüfe …" : "Verbindung testen", () => _ = RunPrinterDiagnosis(), true));
                if (PrinterDiagCard() is { } diag) sp.Children.Add(diag);
                break;
        }
        var nav = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
        if (_prWizStep > 0) nav.Children.Add(Nav("print-wizard-back", "Zurück", () => PrintWizard(_prWizStep - 1)));
        if (_prWizStep is 0 or 2)
        {
            var next = Nav("print-wizard-next", _prWizStep == 2 ? (_prWizDevOk ? "Weiter" : "Überspringen") : "Weiter", () => PrintWizard(_prWizStep + 1), _prWizStep == 2 ? _prWizDevOk : Printer is not null);
            if (_prWizStep == 0) { next.IsEnabled = Printer is not null; if (Printer is null) ToolTip.SetTip(next, "Erst einen Drucker übernehmen"); }
            nav.Children.Add(next);
        }
        nav.Children.Add(Nav("print-wizard-close", _prWizStep == 3 ? "Fertig" : "Schließen", () => { _prWizStep = -1; PrintPrefs = PrintPrefs with { WizardDone = true }; PrintRefresh(); }));
        sp.Children.Add(nav);
        return new Border { CornerRadius = new CornerRadius(10), Background = Brush.Parse("#1A3D8BFF"), Padding = new Thickness(12), Child = sp };
    }

    // ───────────── Slicer finden ─────────────
    /// <summary>Für Tests: Pfad eines echten Slicers (Bambu Studio oder OrcaSlicer), statt in „Programme von GitHub“ zu suchen.</summary>
    public string? SlicerExeOverride { get; set; }

    /// <summary>Installierter Slicer: zuerst Bambu Studio, sonst OrcaSlicer (gleiche Befehlszeile und Vorlagen).</summary>
    (string Exe, string Name)? SlicerExe()
    {
        if (SlicerExeOverride is { } o) return File.Exists(o) ? (o, Path.GetFileNameWithoutExtension(o).Contains("orca", StringComparison.OrdinalIgnoreCase) ? "OrcaSlicer" : "Bambu Studio") : null;
        if (BambuStudioExe() is { } b) return (b, "Bambu Studio");
        if (OrcaSlicerExe() is { } orca) return (orca, "OrcaSlicer");
        return null;
    }

    string? OrcaSlicerExe()
    {
        foreach (var repo in new[] { "SoftFever/OrcaSlicer", "OrcaSlicer/OrcaSlicer" })
            if (GitHubApps.List(_deps.ToolsRoot).FirstOrDefault(e => e.Repo.Equals(repo, StringComparison.OrdinalIgnoreCase)) is { } gh
                && Path.Combine(_deps.ToolsRoot, gh.Id, gh.Exe.Replace('/', Path.DirectorySeparatorChar)) is var exe && File.Exists(exe)) return exe;
        foreach (var p in new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs") })
            if (Path.Combine(p, "OrcaSlicer", "orca-slicer.exe") is var f && File.Exists(f)) return f;
        return null;
    }

    string? HmsDir => BambuHmsText.Dir(SlicerExe()?.Exe);
}
