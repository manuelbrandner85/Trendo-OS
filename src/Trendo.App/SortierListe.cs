using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>T-0829a: kurze Liste, deren Zeilen sich am Griff ziehen lassen (Abschnitte im Lebenslauf, Ebenen der Karte). Eine goldene Linie zeigt, wohin die Zeile kommt.
/// Mit der Tastatur: Griff anspringen, Pfeil auf/ab verschiebt. Die Liste sortiert nichts selbst – sie meldet alte und neue Stelle über <see cref="Verschoben"/>.</summary>
public sealed class SortierListe : StackPanel
{
    readonly string _p;
    readonly List<Border> _rows = [];
    int _from = -1, _to = -1; double _y0; bool _moved;

    public SortierListe(string name) { Name = name; _p = name; Spacing = 2; }

    /// <summary>Zeile verschoben: von Stelle, an Stelle (beide in der Reihenfolge der Anzeige).</summary>
    public Action<int, int>? Verschoben { get; init; }

    public Border Zeile(string titel, Control inhalt, bool gewaehlt = false)
    {
        var i = _rows.Count;
        var punkte = new Avalonia.Controls.Shapes.Path { Width = 8, Height = 14, Fill = new SolidColorBrush(Color.Parse("#8A8F99")), Data = Geometry.Parse("M0,0H2V2H0ZM5,0H7V2H5ZM0,5H2V7H0ZM5,5H7V7H5ZM0,10H2V12H0ZM5,10H7V12H5Z"), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        // kein Knopf: ein Klick allein tut nichts, nur Ziehen und Pfeiltasten
        var griff = new Border { Name = $"{_p}-griff-{i}", Child = punkte, Width = 22, MinHeight = 28, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.SizeNorthSouth), Focusable = true, IsTabStop = true };
        AutomationProperties.SetName(griff, titel + " verschieben"); AutomationProperties.SetControlTypeOverride(griff, Avalonia.Automation.Peers.AutomationControlType.Thumb); AutomationProperties.SetAccessibilityView(griff, AccessibilityView.Content); ToolTip.SetTip(griff, "Ziehen zum Sortieren – oder Pfeil auf und ab");
        var row = new Border { Name = $"{_p}-zeile-{i}", BorderThickness = new Thickness(0, 2, 0, 2), BorderBrush = Brushes.Transparent, CornerRadius = new CornerRadius(6), Background = gewaehlt ? new SolidColorBrush(Color.Parse("#33C9A227")) : Brushes.Transparent,
            Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { griff, inhalt } } };
        Grid.SetColumn(inhalt, 1);
        griff.AddHandler(PointerPressedEvent, (_, e) => { _from = _to = i; _y0 = e.GetPosition(this).Y; _moved = false; e.Pointer.Capture(griff); griff.Focus(); e.Handled = true; }, RoutingStrategies.Tunnel);
        griff.AddHandler(PointerMovedEvent, (_, e) =>
        {
            if (_from < 0) return;
            var y = e.GetPosition(this).Y;
            if (!_moved && Math.Abs(y - _y0) < 4) return;
            _moved = true; _to = Stelle(y); Linie();
        }, RoutingStrategies.Tunnel);
        griff.AddHandler(PointerReleasedEvent, (_, e) =>
        {
            var (f, t) = (_from, _to); _from = _to = -1; e.Pointer.Capture(null); e.Handled = true; Linie();
            if (_moved && f >= 0 && t != f) Verschoben?.Invoke(f, t);
        }, RoutingStrategies.Tunnel);
        griff.PointerCaptureLost += (_, _) => { _from = _to = -1; Linie(); };
        griff.KeyDown += (_, e) =>
        {
            if (e.Key is not (Key.Up or Key.Down)) return;
            var t = e.Key == Key.Up ? i - 1 : i + 1; e.Handled = true;
            if (t >= 0 && t < _rows.Count) Verschoben?.Invoke(i, t);
        };
        _rows.Add(row); Children.Add(row);
        return row;
    }

    /// <summary>Zielstelle zur Zeigerhöhe: gezählt werden die Mitten der anderen Zeilen, die darüber liegen.</summary>
    int Stelle(double y) => Enumerable.Range(0, _rows.Count).Count(n => n != _from && _rows[n].Bounds.Center.Y < y);

    void Linie()
    {
        for (var n = 0; n < _rows.Count; n++)
        {
            _rows[n].Opacity = _moved && n == _from ? 0.5 : 1;
            var on = _from >= 0 && _moved && _to != _from && n == _to; var oben = _to < _from;
            _rows[n].BorderBrush = on ? new SolidColorBrush(Color.Parse("#C9A227")) : Brushes.Transparent;
            _rows[n].BorderThickness = !on ? new Thickness(0, 2, 0, 2) : oben ? new Thickness(0, 2, 0, 0) : new Thickness(0, 0, 0, 2);
            _rows[n].Padding = !on ? new Thickness(0) : oben ? new Thickness(0, 0, 0, 2) : new Thickness(0, 2, 0, 0);
        }
    }
}
