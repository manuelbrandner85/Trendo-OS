using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Wunsch 27.10.2026 (S1–S5): WhatsApp, Telegram, TikTok, Instagram und Facebook als Apps in Trendo.
/// Installieren legt die App an (Startmenü, Desktop), Öffnen startet die offizielle Webversion im eigenen App-Fenster,
/// Entfernen löscht auch den eigenen Anmeldespeicher. Telegram gibt es zusätzlich als offizielles Windows-Programm.</summary>
public partial class MainWindow
{
    /// <summary>Für Tests: App-Fenster starten (Browser, Argumente) statt echtem Browser.</summary>
    public Action<string, IReadOnlyList<string>>? WebAppLaunchOverride { get; set; }
    /// <summary>Für Tests: gefundene Browser vorgeben.</summary>
    public Func<IReadOnlyList<BrowserInfo>>? BrowsersOverride { get; set; }
    /// <summary>Für Tests: Telegram-Installer ausführen statt echtem Start.</summary>
    public Func<string, Task>? TelegramInstallerOverride { get; set; }
    string _webAppMsg = "";

    public bool WebAppInstalled(string id) => WebApps.IsInstalled(_core.DataRoot, id);

    public void InstallWebApp(string id)
    {
        try { WebApps.Install(_core.DataRoot, id, _core.Audit, CurrentPrincipal); } // T-0764: Rolle im Kern
        catch (UnauthorizedAccessException e) { _hubMsg = e.Message; return; }
        SetOnDesktop("app:" + id, true);
        _hubMsg = $"{WebApps.Get(id)!.Name} ist installiert – in der Leiste, im Startmenü und auf dem Desktop.";
        RefreshDockWebApps(); // holt auch das Original-Symbol
    }

    public void RemoveWebApp(string id)
    {
        try { WebApps.Uninstall(_core.DataRoot, id, _core.Audit, CurrentPrincipal); } // T-0764
        catch (UnauthorizedAccessException e) { _hubMsg = e.Message; return; }
        SetOnDesktop("app:" + id, false);
        _hubMsg = $"{WebApps.Get(id)?.Name ?? id} wurde entfernt (auch die Anmeldung).";
        RefreshDockWebApps();
    }

    /// <summary>App im eigenen Fenster öffnen. Nicht installiert → „Hinzufügen“ öffnen. Liefert eine Meldung bei Problemen.</summary>
    public bool OpenWebApp(string id)
    {
        if (WebApps.Get(id) is not { } app) return false;
        if (!WebAppInstalled(id)) { OpenAddHub("apps", app.Name); return false; }
        _webAppMsg = "";
        if (_core.Offline) { _webAppMsg = "Trendo ist offline – die App braucht Internet."; _hubMsg = _webAppMsg; return false; }
        var browser = WebApps.Browser(BrowsersOverride?.Invoke() ?? Browsers.Find());
        if (browser is null) { _hubMsg = _webAppMsg = "Für App-Fenster braucht es Microsoft Edge, Google Chrome oder Brave."; return false; }
        var args = WebApps.LaunchArgs(_core.DataRoot, app);
        _core.Audit.Append(Principal.LocalOwner.Name, "app.open", id);
        if (WebAppLaunchOverride is { } o) { o(browser.Path, args); return true; }
        try
        {
            var psi = new ProcessStartInfo(browser.Path) { UseShellExecute = false };
            foreach (var a in args) psi.ArgumentList.Add(a);
            Process.Start(psi);
            return true;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { _hubMsg = _webAppMsg = $"{app.Name} ließ sich nicht öffnen: {e.Message}"; return false; }
    }

    /// <summary>Symbol einer App: Original-Symbol des Dienstes, wenn schon geholt (siehe <see cref="FetchWebAppIcon"/>), sonst Farbverlauf mit Zeichen.</summary>
    Control WebAppFace(WebApp a, double size) => WebAppIcons.Cached(_core.DataRoot, a.Id) is { } f && TryBitmap(f) is { } bmp
        ? new Image { Source = bmp, Stretch = Stretch.UniformToFill }
        : WebAppGlyph(a, size);
    static Avalonia.Media.Imaging.Bitmap? TryBitmap(string f) { try { return new Avalonia.Media.Imaging.Bitmap(f); } catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or NotSupportedException) { return null; } }
    Control WebAppGlyph(WebApp a, double size) => new Border
    {
        Background = new LinearGradientBrush { StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops = { new GradientStop(Color.Parse(a.C1), 0), new GradientStop(Color.Parse(a.C2), 1) } },
        Child = new TextBlock { Text = a.Emoji, FontSize = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
    };

    IEnumerable<AddItem> WebAppItems()
    {
        foreach (var a in WebApps.Catalog)
        {
            var id = a.Id;
            yield return new("app:" + id, "apps", a.Name, $"App · {a.What}{(a.Hint is null ? "" : " · " + a.Hint)}", WebAppInstalled(id),
                () => { InstallWebApp(id); return Task.CompletedTask; },
                () => { OpenWebApp(id); return Task.CompletedTask; },
                () => { RemoveWebApp(id); return Task.CompletedTask; }, null, "Offizielle Webversion");
        }
        var tg = WebApps.TelegramExe();
        yield return new("telegram-desktop", "apps", "Telegram (Windows-Programm)", "Offizielles Programm von telegram.org – installiert ohne Admin ins Benutzerprofil",
            File.Exists(tg), () => TelegramInstallAsync(karte: true),
            () => { if (File.Exists(tg)) Launch(tg); return Task.CompletedTask; }, null, () => TelegramInstallAsync(karte: false), "GPL-3.0");
    }

    /// <param name="karte">B4 (T-0706): true = Aufruf aus „Ja, installieren“ der Rückfrage im Hub; false (Aktualisieren) = eigene Rückfrage.</param>
    async Task TelegramInstallAsync(bool karte)
    {
        if (_core.Offline) { _hubMsg = "Trendo ist offline – zum Laden braucht es Internet."; return; }
        if (_depBusy) return;
        var w = new Wirkung("app.install", "telegram-desktop", "Telegram installieren?", $"Programm: Telegram (Windows-Programm, GPL-3.0)\nWoher: {WebApps.TelegramSetupUrl}\n\nTrendo lädt das offizielle Setup und startet es. Telegram installiert sich ohne Admin ins Benutzerprofil.", "Installieren");
        var approvalId = karte ? FreigabeAusRueckfrage(w) : await FreigabeAsync(w);
        if (approvalId is null) { _hubMsg = "Telegram: nicht freigegeben – es wurde nichts geladen."; return; }
        _depBusy = true; string? file = null;
        _core.Audit.Append(Principal.LocalOwner.Name, "app.telegram.install.start", WebApps.TelegramSetupUrl);
        BeginSetupOverlay("Telegram wird eingerichtet");
        try
        {
            // B4: Laden und Starten des Setups nur im Freigabe-Tor mit genau dieser Freigabe
            file = await _core.Approvals.Execute(approvalId, "app.install", "telegram-desktop", async () =>
            {
                SetupOverlayProgress(0, 3, "Offizielles Telegram-Setup wird geladen …");
                var (f, _) = await KiDownload(WebApps.TelegramSetupUrl, "telegram-setup.exe", 0, 1, 3);
                SetupOverlayProgress(2, 3, "Installation läuft – bitte im Telegram-Setup auf „Weiter“ klicken …");
                if (TelegramInstallerOverride is { } run) await run(f);
                else
                {
                    using var p = Process.Start(new ProcessStartInfo(f) { UseShellExecute = true });
                    if (p is not null) await p.WaitForExitAsync(SetupToken);
                }
                return f;
            });
            var ok = File.Exists(WebApps.TelegramExe());
            _core.Audit.Append(Principal.LocalOwner.Name, ok ? "app.telegram.install.ok" : "app.telegram.install.failed", "");
            _hubMsg = ok ? "Telegram ist installiert." : "Telegram wurde nicht fertig installiert (abgebrochen?). Einfach noch einmal versuchen.";
            FinishSetupOverlay(ok ? "Telegram ist installiert" : "Telegram ist noch nicht installiert", _hubMsg, ok ? [] : [_hubMsg]);
        }
        catch (OperationCanceledException) when (SetupCancelRequested) { _hubMsg = "Abgebrochen."; }
        catch (Exception ex) when (ex is ApprovalException or HttpRequestException or InvalidOperationException or IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            _hubMsg = "Telegram ließ sich nicht einrichten: " + Trendo.Core.FriendlyError.Say(ex);
            FinishSetupOverlay("Einrichten nicht möglich", _hubMsg, [ex.Message]);
        }
        finally { _depBusy = false; if (file is not null) TryDelete(file); }
    }

    /// <summary>Startmenü: installierte Apps mit Öffnen und Desktop-Schalter, dazu „Apps hinzufügen“.</summary>
    Control StartMenuApps()
    {
        // T-0816b (D7): Kopf wie die anderen Abschnitte, „Hinzufügen“ rechts daneben; „Auf den Desktop“ erst beim Überfahren und im Kontextmenü
        var add = new Button { Name = "sm-apps-add", Content = "Apps hinzufügen", Height = Raster.KnopfKlein, Padding = new Thickness(Raster.A12, 0), VerticalContentAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(add, "WhatsApp, Telegram, TikTok, Instagram oder Facebook als App in Trendo hinzufügen");
        add.Click += (_, _) => { CloseStartMenu(); OpenAddHub("apps"); };
        var sp = new StackPanel { Spacing = Raster.A4, Name = "sm-apps" };
        sp.Children.Add(SmHead("Apps", add));
        var wrap = new WrapPanel();
        foreach (var a in WebApps.Catalog.Where(a => WebAppInstalled(a.Id)))
        {
            var id = a.Id; var name = a.Name;
            var open = new Button { Name = "sm-app-" + id, Padding = new Thickness(Raster.A4, Raster.A8), VerticalAlignment = VerticalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Top, Background = Brushes.Transparent, CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new StackPanel { Width = 96, Spacing = Raster.A8, Children = {
                    new Border { Width = Raster.KnopfGross, Height = Raster.KnopfGross, CornerRadius = new CornerRadius(Raster.Ecke), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center, Child = WebAppFace(a, 22) },
                    new TextBlock { Text = a.Name, Foreground = Text, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap } } } };
            Avalonia.Automation.AutomationProperties.SetName(open, a.Name);
            open.Click += (_, _) => { CloseStartMenu(); OpenWebApp(id); };
            var onDesk = OnDesktop("app:" + id);
            var desk = new Button { Name = "sm-app-desk-" + id, Width = 24, Height = 24, Padding = new Thickness(0), CornerRadius = new CornerRadius(12), Background = Brush.Parse(C("#33FFFFFF", "#22000000")), BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 2, 2, 0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Content = Ico(Mdi.Monitor, 12, Text) };
            var deskLabel = onDesk ? "Vom Desktop nehmen" : "Auf den Desktop legen";
            Avalonia.Automation.AutomationProperties.SetName(desk, name + " " + deskLabel.ToLowerInvariant()); ToolTip.SetTip(desk, deskLabel);
            desk.Click += (_, _) => { SetOnDesktop("app:" + id, !OnDesktop("app:" + id)); FillStartMenu(); };
            var ctxDesk = new MenuItem { Name = "sm-app-ctx-desk-" + id, Header = deskLabel, Icon = Ico(Mdi.Monitor, 16, Text) };
            ctxDesk.Click += (_, _) => { SetOnDesktop("app:" + id, !OnDesktop("app:" + id)); FillStartMenu(); };
            var ctxOpen = new MenuItem { Name = "sm-app-ctx-open-" + id, Header = "Öffnen", Icon = Ico(Mdi.OpenInNew, 16, Text) };
            ctxOpen.Click += (_, _) => { CloseStartMenu(); OpenWebApp(id); };
            open.ContextMenu = new ContextMenu { Items = { ctxOpen, ctxDesk } };
            var tile = new Grid { Name = "sm-app-tile-" + id, Background = Brushes.Transparent, Margin = new Thickness(Raster.A4), Children = { open, desk } };
            HoverReveal(tile, desk);
            wrap.Children.Add(tile);
        }
        if (wrap.Children.Count > 0) sp.Children.Add(wrap);
        else sp.Children.Add(P("WhatsApp, Telegram, TikTok, Instagram und Facebook als Apps in Trendo – mit einem Klick hinzufügen.", Muted, Schrift.Hilfe));
        return sp;
    }
}
