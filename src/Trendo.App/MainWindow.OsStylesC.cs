using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>T-0816c (D12, freigegeben 04.12.2026): Bedienstile näher am Original – Windows-Taskleiste mit Aufgabenansicht, Chevron für
/// ausgeblendete Symbole und der schmalen Fläche „Desktop anzeigen“ ganz rechts.</summary>
public partial class MainWindow
{
    /// <summary>Fenster, die „Desktop anzeigen“ zuletzt minimiert hat (in Stapelreihenfolge, das vorderste zuletzt).</summary>
    List<string>? _desktopPeek;

    /// <summary>Wie Windows (Win+D bzw. die Fläche ganz rechts): der erste Klick minimiert alle offenen Fenster, der zweite holt genau diese
    /// zurück – solange inzwischen kein Fenster wieder geöffnet wurde. Sonst minimiert der Klick erneut.</summary>
    public void ShowDesktopToggle()
    {
        var visible = Windows.TaskOrder.Where(w => !w.Minimized).ToList();
        if (visible.Count == 0 && _desktopPeek is { Count: > 0 } back)
        {
            foreach (var id in back) if (Windows.Get(id) is not null) Windows.Activate(id);
            _desktopPeek = null;
        }
        else
        {
            var active = Windows.Active?.Id;
            // Fenster, die schon beim letzten Mal weggelegt wurden und noch minimiert sind, bleiben in der Liste (zuerst, also hinten)
            var keep = (_desktopPeek ?? []).Where(id => Windows.Get(id) is { Minimized: true }).ToList();
            _desktopPeek = [.. keep, .. visible.Where(w => w.Id != active).Select(w => w.Id)];
            if (active is not null) _desktopPeek.Add(active);
            foreach (var w in visible) Windows.Minimize(w.Id);
        }
        AfterWindowChange();
    }

    /// <summary>Ist gerade der Desktop „angezeigt“ (alle Fenster durch „Desktop anzeigen“ minimiert)? Für Tests und Bildschirmleser.</summary>
    public bool DesktopShown => _desktopPeek is { Count: > 0 } && Windows.TaskOrder.All(w => w.Minimized);

    /// <summary>Aufgabenansicht (Windows): alle offenen Fenster zum Wechseln, auch minimierte. Ohne Fenster ein ruhiger Hinweis.</summary>
    Flyout TaskViewFlyout(IBrush fg)
    {
        var list = new StackPanel { Name = "os-taskview-list", Spacing = Raster.A4, MinWidth = 280 };
        var fly = new Flyout { Content = list, Placement = Avalonia.Controls.PlacementMode.Top };
        fly.Opening += (_, _) =>
        {
            list.Children.Clear();
            list.Children.Add(new TextBlock { Text = "Aufgabenansicht", FontWeight = FontWeight.SemiBold, FontSize = Schrift.Zwischentitel, Foreground = Text, Margin = new Thickness(4, 0, 0, 4) });
            foreach (var w in Windows.TaskOrder)
            {
                var id = w.Id;
                var b = new Button { Name = "os-taskview-" + id, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 6),
                    Background = Brushes.Transparent, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
                    Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
                        IconFor(_windowStudio.TryGetValue(id, out var sid) ? sid : ModuleOf(w.Page), 20) ?? Ico(Mdi.Apps, 20, Text),
                        new TextBlock { Text = w.Title + (w.Minimized ? " (minimiert)" : ""), Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center } } } };
                Avalonia.Automation.AutomationProperties.SetName(b, w.Title);
                b.Click += (_, _) => { fly.Hide(); Windows.Activate(id); AfterWindowChange(); };
                list.Children.Add(b);
            }
            if (Windows.TaskOrder.Count == 0)
                list.Children.Add(new TextBlock { Name = "os-taskview-empty", Text = "Keine offenen Fenster", Foreground = Muted, FontSize = Schrift.Text, Margin = new Thickness(4) });
        };
        return fly;
    }

    /// <summary>Chevron im Infobereich (Windows): ausgeblendete Symbole – hier liegen die Online-Dienste, die früher ein eigenes Leistensymbol hatten.</summary>
    MenuFlyout TrayMoreFlyout()
    {
        var fly = new MenuFlyout { Placement = Avalonia.Controls.PlacementMode.Top };
        var cloud = new MenuItem { Name = "os-cloud", Header = "Online-Dienste", Icon = Ico(Mdi.CloudOutline, 16, Text) };
        cloud.Click += (_, _) => Show("keys");
        var devices = new MenuItem { Name = "os-tray-devices", Header = "Geräte", Icon = Ico(Mdi.Monitor, 16, Text) };
        devices.Click += (_, _) => Show("geraete");
        fly.Items.Add(cloud); fly.Items.Add(devices);
        return fly;
    }

    /// <summary>Schmale Fläche „Desktop anzeigen“ ganz rechts in der Windows-Taskleiste (mit feiner Trennlinie wie im Original).
    /// 12 px breit am Bildschirmrand, 8 px Abstand zum Nachbarn: Ein 24-px-Kreis um die Mitte berührt kein anderes Ziel (WCAG 2.5.8, Ausnahme Abstand);
    /// breiter verdrängt bei 130 % die laufenden Fenster aus der Taskleiste. Win+D bleibt der Tastaturweg.</summary>
    Button ShowDesktopSliver()
    {
        var b = new Button { Name = "os-show-desktop", Width = 12, Height = 48, Padding = new Thickness(0), Margin = new Thickness(Raster.A8, 0, 0, 0), CornerRadius = new CornerRadius(0),
            Background = Brushes.Transparent, BorderThickness = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Left, VerticalContentAlignment = VerticalAlignment.Center,
            Content = new Border { Width = 1, Height = 18, Background = Brush.Parse(OsLight ? "#33000000" : "#40FFFFFF") } };
        ToolTip.SetTip(b, "Desktop anzeigen (Win+D)"); Avalonia.Automation.AutomationProperties.SetName(b, "Desktop anzeigen");
        SimpleWords.Keep(b);
        b.Click += (_, _) => ShowDesktopToggle();
        return b;
    }
}
