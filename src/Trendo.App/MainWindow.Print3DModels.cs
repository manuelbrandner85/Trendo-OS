using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.Cad;
using Path = System.IO.Path;
using AssetHit = Trendo.Core.Bibliothek.AssetHit;

namespace Trendo.App;

/// <summary>T-0819 Punkte 8–10 und 12: Modelle direkt im 3D-Druck-Studio finden und auf die Platte legen.
/// Mit offener Schnittstelle: Smithsonian, NASA, Thingiverse (eigener Schlüssel), Sketchfab (eigener Schlüssel, „provided by Sketchfab“).
/// Ohne offene Schnittstelle (Printables, MakerWorld, Cults3D, MyMiniFactory, Thangs): eingebauter Browser, du lädst selbst herunter,
/// Trendo übernimmt die neue Datei aus dem Download-Ordner – mit Lizenz als Pflichtauswahl. Kein Abgreifen der Seiten, keine fremde Schnittstelle.</summary>
public partial class MainWindow
{
    bool _prSearchOpen;
    string _prSearchSource = FreeModels.Smithsonian;
    string _prSearchQuery = "";
    List<AssetHit> _prHits = [];
    bool _prModelSearching;
    StackPanel? _prHitsHost;
    TextBlock? _prSearchMsgBlock;

    // eingebauter Browser
    static readonly string[] PrintBrowserSites = ["Printables", "MakerWorld", "Cults3D", "MyMiniFactory", "Thangs"];
    static readonly string[] PrintModelExts = [".stl", ".3mf", ".obj", ".step", ".stp", ".glb", ".gltf", ".zip"];
    /// <summary>Lizenzen zur Auswahl beim Übernehmen. Keine ist vorausgewählt – wer nicht weiß, welche gilt, wählt „unbekannt – nur privat“.</summary>
    public static readonly string[] PrintLicenses =
        ["CC0 / gemeinfrei", "CC BY (Namensnennung)", "CC BY-SA (Namensnennung, gleiche Lizenz)", "CC BY-NC (nicht kommerziell)", "CC BY-NC-SA (nicht kommerziell, gleiche Lizenz)", "Standardlizenz der Seite – nur privat", "unbekannt – nur privat"];
    string? _prBrowserSite;
    DateTime _prBrowserSince = DateTime.Now;
    NativeWebView? _prWeb;
    DispatcherTimer? _prPickupTimer;
    /// <summary>Neue Dateien aus dem Download-Ordner, die noch auf ihre Lizenzangabe warten.</summary>
    public List<string> PrintPickupFiles { get; } = [];
    StackPanel? _prPickupHost;

    static readonly string[] PrintSearchSources = [FreeModels.Smithsonian, FreeModels.Nasa, FreeModels.Thingiverse, FreeModels.Sketchfab];

    void SearchSay(string msg) { if (_prSearchMsgBlock is { } b) { b.Text = msg; b.IsVisible = msg.Length > 0; } }

    /// <summary>Suchen (für Knopf und Tests). Ergebnisse erscheinen in der Liste, ohne dass die Seite neu gebaut wird.</summary>
    public async Task PrintSearch(string source, string query)
    {
        _prSearchSource = source; _prSearchQuery = query ?? "";
        if (_prModelSearching) return;
        if (_prSearchQuery.Trim().Length == 0) { SearchSay("Bitte ein Suchwort eingeben, zum Beispiel „Vase“ oder „Rakete“."); return; }
        _prModelSearching = true; SearchSay($"Suche bei {source} …");
        try
        {
            _prHits = await BibFree.Search(source, _prSearchQuery, BibKey(source));
            SearchSay(_prHits.Count == 0 ? $"{source} hat zu „{_prSearchQuery}“ nichts gefunden. Anderes Wort oder andere Quelle probieren." : $"{_prHits.Count} Treffer bei {source}.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or HttpRequestException or IOException or TaskCanceledException or System.Text.Json.JsonException)
        {
            _prHits = [];
            SearchSay(ex is InvalidOperationException ? ex.Message : $"Suche bei {source} ging nicht: " + FriendlyError.Say(ex));
        }
        finally { _prModelSearching = false; }
        FillHits();
    }

    void FillHits()
    {
        if (_prHitsHost is not { } host) return;
        host.Children.Clear();
        for (var i = 0; i < _prHits.Count && i < 24; i++)
        {
            var hit = _prHits[i];
            var take = new Button { Name = $"print-hit-take-{i}", Content = "Auf die Platte", Padding = new Thickness(10, 3) };
            AutomationProperties.SetName(take, $"{hit.Name} laden und auf die Druckplatte legen");
            take.Click += (_, _) => _ = PrintTakeHit(hit);
            var credit = $"{(hit.Author.Length > 0 ? "von " + hit.Author + " · " : "")}Lizenz: {(hit.License.Length > 0 ? hit.License : "unbekannt")}"
                + (FreeModels.Commercial(hit.License) ? "" : " · nur privat") + (hit.Source == FreeModels.Sketchfab ? " · provided by Sketchfab" : "");
            var text = new StackPanel { Spacing = 0, Children = { new TextBlock { Text = hit.Name, Foreground = Text, FontSize = 13, TextTrimming = TextTrimming.CharacterEllipsis }, P(credit, null, 11.5) } };
            var row = new DockPanel { Name = $"print-hit-{i}", Margin = new Thickness(0, 2), Children = { Dk(take, Avalonia.Controls.Dock.Right), text } };
            AutomationProperties.SetName(row, hit.Name);
            host.Children.Add(row);
        }
    }

    /// <summary>Treffer laden (nur auf Klick), Lizenz daneben ablegen und auf die Druckplatte legen.</summary>
    public async Task PrintTakeHit(AssetHit hit)
    {
        SearchSay($"Lade „{hit.Name}“ …");
        try
        {
            var item = await BibFree.Download(Bib, hit, BibKey(hit.Source));
            PrintTakeFile(item.File, hit.Name);
        }
        catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or HttpRequestException or IOException or TaskCanceledException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            SearchSay(ex is InvalidOperationException or InvalidDataException ? ex.Message : "Laden ging nicht: " + FriendlyError.Say(ex));
        }
    }

    /// <summary>Datei aus Bibliothek oder Download auf die Platte legen. glTF/GLB (Sketchfab) wandelt Trendo in STL (Millimeter) um, weil der Drucker-Vorbereiter es nicht liest.</summary>
    void PrintTakeFile(string file, string name)
    {
        if (Directory.Exists(file)) { SearchSay($"In „{name}“ steckt kein druckbares Modell (STL, 3MF, OBJ, STEP, glTF). Die Dateien liegen in der 3D-Bibliothek."); return; }
        var ext = Path.GetExtension(file).ToLowerInvariant();
        if (ext is ".glb" or ".gltf")
        {
            try
            {
                var stl = Path.ChangeExtension(file, ".stl");
                PrintPrep.WriteStlMm(PrintPrep.Load(file), stl);
                file = stl;
            }
            catch (Exception ex) when (ex is InvalidOperationException or InvalidDataException or IOException or System.Text.Json.JsonException or FormatException)
            {
                SearchSay("Das glTF-Modell ließ sich nicht umwandeln: " + FriendlyError.Say(ex)); return;
            }
        }
        else if (ext is not (".stl" or ".3mf" or ".obj" or ".step" or ".stp")) { SearchSay($"„{Path.GetFileName(file)}“ ist kein Druckmodell. Es liegt in der 3D-Bibliothek."); return; }
        _prSearchOpen = false;
        Open3dPrint(file);
        PrintSay($"„{name}“ liegt auf der Platte. Die Ampel zeigt, ob es passt – Lizenz und Urheber stehen in der 3D-Bibliothek.");
    }

    /// <summary>Modellsuche als Karte. null, wenn sie zu ist.</summary>
    Control? ModelSearchCard()
    {
        _prHitsHost = null; _prSearchMsgBlock = null; _prPickupHost = null;
        if (!_prSearchOpen) return null;
        var sp = new StackPanel { Name = "print-search", Spacing = 8 };
        var close = new Button { Name = "print-search-close", Content = "Schließen", Padding = new Thickness(10, 3) }; close.Click += (_, _) => { _prSearchOpen = false; PrintBrowserClose(); PrintRefresh(); };
        sp.Children.Add(new DockPanel { Children = { Dk(close, Avalonia.Controls.Dock.Right), H("Modell suchen", 14) } });

        // 1) Quellen mit offener Schnittstelle
        var src = new ComboBox { Name = "print-search-source", ItemsSource = PrintSearchSources, SelectedItem = _prSearchSource, MinWidth = 150 };
        AutomationProperties.SetName(src, "Quelle");
        var q = new TextBox { Name = "print-search-query", Text = _prSearchQuery, PlaceholderText = "Suchwort, z. B. Vase", MinWidth = 220 };
        AutomationProperties.SetName(q, "Suchwort");
        var go = new Button { Name = "print-search-go", Content = "Suchen", Background = Accent, Foreground = OnAccent };
        go.Click += (_, _) => _ = PrintSearch(src.SelectedItem as string ?? FreeModels.Smithsonian, q.Text ?? "");
        q.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; _ = PrintSearch(src.SelectedItem as string ?? FreeModels.Smithsonian, q.Text ?? ""); } };
        var keyHost = new StackPanel { Spacing = 4 };
        void FillKey()
        {
            keyHost.Children.Clear();
            var s = FreeModels.Sources.FirstOrDefault(x => x.Name == (src.SelectedItem as string));
            if (s is null) return;
            keyHost.Children.Add(P(s.Hint, null, 12));
            if (s.KeyName is null || BibKey(s.Name) is not null) return;
            // Schlüsselfeld bleibt leer: Trendo hat keinen eigenen Schlüssel, du trägst deinen ein (geschützt gespeichert)
            var key = new TextBox { Name = "print-search-key", PlaceholderText = $"Dein {s.Name}-Schlüssel", MinWidth = 260, PasswordChar = '•' };
            AutomationProperties.SetName(key, $"Eigener Schlüssel für {s.Name}");
            var save = new Button { Name = "print-search-key-save", Content = "Schlüssel speichern" };
            save.Click += (_, _) => { if (string.IsNullOrWhiteSpace(key.Text)) { SearchSay("Bitte den Schlüssel einfügen."); return; } BibSetKey(s.Name, key.Text); SearchSay($"Schlüssel für {s.Name} gespeichert."); FillKey(); };
            var help = new Button { Name = "print-search-key-help", Content = "So bekommst du ihn" };
            help.Click += (_, _) => { if (s.KeyHelpUrl is { } u && !_opt.Isolated) Launch(u); SearchSay($"Kostenlos auf {s.KeyHelpUrl}: anmelden, eine App bzw. einen Schlüssel anlegen, hier einfügen."); };
            keyHost.Children.Add(new WrapPanel { Children = { key, new Border { Width = 6 }, save, new Border { Width = 6 }, help } });
        }
        src.SelectionChanged += (_, _) => FillKey();
        FillKey();
        sp.Children.Add(new WrapPanel { Children = { src, new Border { Width = 6 }, q, new Border { Width = 6 }, go } });
        sp.Children.Add(keyHost);
        _prSearchMsgBlock = new TextBlock { Name = "print-search-msg", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, IsVisible = false };
        sp.Children.Add(_prSearchMsgBlock);
        _prHitsHost = new StackPanel { Name = "print-search-hits", Spacing = 2 };
        sp.Children.Add(new ScrollViewer { MaxHeight = 320, Content = _prHitsHost });
        FillHits();

        // 2) Seiten ohne offene Schnittstelle: eingebauter Browser
        sp.Children.Add(H("Weitere Seiten im eingebauten Browser", 13));
        sp.Children.Add(P("Du lädst dort selbst herunter (bei manchen Seiten mit deinem eigenen Konto). Trendo übernimmt die neue Datei aus deinem Download-Ordner und fragt nach der Lizenz.", null, 12));
        var sites = new WrapPanel();
        foreach (var name in PrintBrowserSites)
        {
            var b = new Button { Name = "print-site-" + name.ToLowerInvariant(), Content = name, Margin = new Thickness(0, 0, 6, 6) };
            AutomationProperties.SetName(b, $"{name} im eingebauten Browser öffnen");
            b.Click += (_, _) => PrintBrowserOpen(name, q.Text ?? "");
            sites.Children.Add(b);
        }
        sp.Children.Add(sites);
        if (_prBrowserSite is { } open)
        {
            var stop = new Button { Name = "print-browser-close", Content = "Browser schließen" }; stop.Click += (_, _) => { PrintBrowserClose(); PrintRefresh(); };
            var scan = new Button { Name = "print-browser-scan", Content = "Download jetzt übernehmen" }; scan.Click += (_, _) => PrintPickupScan();
            sp.Children.Add(new DockPanel { Children = { Dk(new WrapPanel { Children = { scan, new Border { Width = 6 }, stop } }, Avalonia.Controls.Dock.Right), new TextBlock { Text = open, Foreground = Text, FontSize = 13, VerticalAlignment = VerticalAlignment.Center } } });
            Control view = _opt.Isolated ? new TextBlock { Name = "print-browser", Text = $"Testmodus: {open} wird nicht geladen.", Foreground = Muted, Margin = new Thickness(8) } : PrintWeb();
            sp.Children.Add(view);
        }
        _prPickupHost = new StackPanel { Name = "print-pickup", Spacing = 6 };
        sp.Children.Add(_prPickupHost);
        FillPickup();
        sp.Children.Add(P("Prusa (Printables) bietet keinen Zugang für fremde Programme mit deinem Konto – deshalb läuft Printables ebenfalls über den eingebauten Browser.", null, 11.5));
        return sp;
    }

    NativeWebView PrintWeb()
    {
        if (_prWeb is { } w0) { (w0.Parent as Panel)?.Children.Remove(w0); return w0; }
        var profile = Path.Combine(PrintDir, "browser-profil");
        var web = new NativeWebView { Name = "print-browser", Height = 560 };
        AutomationProperties.SetName(web, "Eingebauter Browser für Modellseiten"); // T-0819 (L6)
        // eigenes Profil: Anmeldungen bleiben in Trendo, Trendo liest keine Anmeldedaten
        web.EnvironmentRequested += (_, e) => { if (e is WindowsWebView2EnvironmentRequestedEventArgs a) { Directory.CreateDirectory(profile); a.UserDataFolder = profile; } };
        web.NavigationStarted += (_, e) => { if (e.Request is { } u && u.Scheme != "https" && u.Scheme != "blob" && u.Scheme != "about") e.Cancel = true; };
        web.NewWindowRequested += (_, e) => { if (e.Request is { } u && u.Scheme == "https") { e.Handled = true; web.Navigate(u); } else e.Handled = true; };
        return _prWeb = web;
    }

    /// <summary>Seite im eingebauten Browser öffnen und den Download-Ordner beobachten.</summary>
    public void PrintBrowserOpen(string site, string query)
    {
        var s = DownloadPickup.Sites.FirstOrDefault(x => x.Name == site);
        if (s is null) return;
        _prBrowserSite = site; _prBrowserSince = DateTime.Now.AddSeconds(-5);
        var url = query.Trim().Length > 0 ? DownloadPickup.SearchUrl(s, query) : new Uri(s.Url).GetLeftPart(UriPartial.Authority);
        if (!_opt.Isolated) PrintWeb().Navigate(new Uri(url));
        _prPickupTimer ??= new DispatcherTimer(TimeSpan.FromSeconds(2), DispatcherPriority.Background, (_, _) => PrintPickupScan());
        _prPickupTimer.Start();
        PrintRefresh();
    }

    /// <summary>Läuft der eingebaute Browser oder der Download-Beobachter noch?</summary>
    public bool PrintBrowserActive => _prBrowserSite is not null || _prWeb is not null || _prPickupTimer is { IsEnabled: true };

    /// <summary>T-0819: Browser ordentlich schließen – Laden stoppen, aus der Seite nehmen (ohne Umhänge-Klammer gibt Avalonia das native WebView2 dann frei),
    /// Verweis lösen und den Download-Beobachter beenden. Läuft auch beim Schließen des Fensters.</summary>
    public void PrintBrowserClose()
    {
        _prBrowserSite = null;
        if (_prPickupTimer is { } t) { t.Stop(); _prPickupTimer = null; }
        if (_prWeb is not { } w) return;
        _prWeb = null;
        try { w.Stop(); } catch (Exception e) when (e is InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException) { } // noch nichts geladen
        switch (w.Parent) { case Panel pn: pn.Children.Remove(w); break; case ContentControl cc: cc.Content = null; break; case Decorator d: d.Child = null; break; }
    }

    /// <summary>Neue Dateien im Download-Ordner (seit dem Öffnen des Browsers) zur Übernahme anbieten. Ändert nur die Übernahme-Liste.</summary>
    public void PrintPickupScan()
    {
        var added = false;
        foreach (var f in DownloadPickup.NewFiles(BibDownloads, _prBrowserSince, PrintModelExts))
            if (!PrintPickupFiles.Contains(f, StringComparer.OrdinalIgnoreCase)) { PrintPickupFiles.Add(f); added = true; }
        if (added) FillPickup();
    }

    void FillPickup()
    {
        if (_prPickupHost is not { } host) return;
        host.Children.Clear();
        for (var i = 0; i < PrintPickupFiles.Count; i++)
        {
            var file = PrintPickupFiles[i];
            var lic = new ComboBox { Name = $"print-pickup-license-{i}", ItemsSource = PrintLicenses, PlaceholderText = "Lizenz wählen (Pflicht)", MinWidth = 260 };
            AutomationProperties.SetName(lic, $"Lizenz für {Path.GetFileName(file)}");
            var author = new TextBox { Name = $"print-pickup-author-{i}", PlaceholderText = "Urheber (von der Seite)", MinWidth = 180 };
            AutomationProperties.SetName(author, "Urheber");
            var take = new Button { Name = $"print-pickup-take-{i}", Content = "Übernehmen", IsEnabled = false, Background = Accent, Foreground = OnAccent };
            lic.SelectionChanged += (_, _) => take.IsEnabled = lic.SelectedIndex >= 0;
            var drop = new Button { Name = $"print-pickup-drop-{i}", Content = "Nicht übernehmen" };
            drop.Click += (_, _) => { PrintPickupFiles.Remove(file); FillPickup(); };
            take.Click += (_, _) => PrintPickupTake(file, lic.SelectedItem as string ?? "", author.Text ?? "");
            host.Children.Add(new Border
            {
                Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(8), Background = Brush.Parse("#141E2E"),
                Child = new StackPanel { Spacing = 4, Children = { new TextBlock { Text = "Neu im Download-Ordner: " + Path.GetFileName(file), Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                    new WrapPanel { Children = { lic, new Border { Width = 6 }, author, new Border { Width = 6 }, take, new Border { Width = 6 }, drop } } } },
            });
        }
    }

    /// <summary>Datei mit Lizenz übernehmen: in die 3D-Bibliothek (Lizenz und Urheber daneben), dann auf die Platte. Ohne Lizenzauswahl geht es nicht.</summary>
    public void PrintPickupTake(string file, string license, string author)
    {
        if (!PrintLicenses.Contains(license)) { SearchSay("Bitte zuerst die Lizenz wählen – im Zweifel „unbekannt – nur privat“."); return; }
        try
        {
            var site = _prBrowserSite ?? "Download";
            var item = BibFree.Pickup(Bib, file, site, license, author.Trim(), DownloadPickup.Sites.FirstOrDefault(s => s.Name == site)?.Url ?? "");
            PrintPickupFiles.Remove(file);
            FillPickup();
            PrintTakeFile(item.File, item.Name);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
        {
            SearchSay("Übernehmen ging nicht: " + FriendlyError.Say(ex));
        }
    }

    /// <summary>Punkt 12: Zeitraffer-Bibliothek – die geholten Videos, neueste zuerst.</summary>
    Control? TimelapseListCard()
    {
        var dir = Path.Combine(PrintDir, "Zeitraffer");
        var files = Directory.Exists(dir)
            ? new DirectoryInfo(dir).EnumerateFiles().Where(f => f.Extension.ToLowerInvariant() is ".mp4" or ".avi" or ".mov").OrderByDescending(f => f.LastWriteTime).Take(10).ToList()
            : [];
        if (files.Count == 0) return null;
        var sp = new StackPanel { Name = "print-timelapses", Spacing = 2, Children = { H("Zeitraffer", 13) } };
        for (var i = 0; i < files.Count; i++)
        {
            var f = files[i];
            var open = new Button { Name = $"print-timelapse-open-{i}", Content = "Abspielen", Padding = new Thickness(8, 2) };
            AutomationProperties.SetName(open, $"Zeitraffer {f.Name} abspielen");
            open.Click += (_, _) => { if (_opt.Isolated) PrintSay("Testmodus: " + f.Name); else Launch(f.FullName); };
            sp.Children.Add(new DockPanel { Children = { Dk(open, Avalonia.Controls.Dock.Right), new TextBlock { Text = $"{f.LastWriteTime:dd.MM.yyyy HH:mm} · {f.Length / 1048576.0:0.#} MB", Foreground = Text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } });
        }
        var folder = new Button { Name = "print-timelapse-folder", Content = "Ordner öffnen" };
        folder.Click += (_, _) => { if (_opt.Isolated) PrintSay("Testmodus: " + dir); else Launch(dir); };
        sp.Children.Add(folder);
        return sp;
    }
}
