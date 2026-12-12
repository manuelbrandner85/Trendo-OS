using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Trendo.Core.Shell;

namespace Trendo.App;

/// <summary>T-0828c: Fläche der Desktop-Symbole. Echter Desktop und Vorschau im Editor benutzen dieselbe Klasse und damit dieselbe Anordnung
/// (<see cref="DesktopRules.Arrange"/>). Mit den Standardwerten steht jedes Symbol genau dort, wo es vorher im WrapPanel stand.</summary>
public sealed class DeskIconPanel : Panel
{
    public static readonly AttachedProperty<string?> IconIdProperty = AvaloniaProperty.RegisterAttached<DeskIconPanel, Control, string?>("IconId");
    public static readonly AttachedProperty<bool> LargeProperty = AvaloniaProperty.RegisterAttached<DeskIconPanel, Control, bool>("Large");
    /// <summary>Systemsymbol („Dieser PC“, „Papierkorb“): steht immer zuerst und lässt sich nicht bewegen.</summary>
    public static readonly AttachedProperty<bool> FixedProperty = AvaloniaProperty.RegisterAttached<DeskIconPanel, Control, bool>("Fixed");

    public double CellW { get; init; } = 158;
    public double CellH { get; init; } = 92;
    /// <summary>Spalten füllen sich von oben nach unten (Windows, Mac, GNOME) statt Zeilen von links nach rechts (Trendo).</summary>
    public bool Vertical { get; init; }
    /// <summary>Spalte 0 steht rechts (Mac).</summary>
    public bool FromRight { get; init; }
    /// <summary>Höchstens so viele Symbole je Spalte (nur senkrecht).</summary>
    public int Lines { get; init; } = 7;
    public bool Auto { get; init; } = true;
    public bool Snap { get; init; } = true;
    public IReadOnlyDictionary<string, double[]>? Places { get; init; }

    /// <summary>Plätze nach dem letzten Messen.</summary>
    public IReadOnlyDictionary<string, DesktopCell> Cells { get; private set; } = new Dictionary<string, DesktopCell>();
    public int Cols { get; private set; } = 1;

    static string IdOf(Control c) => c.GetValue(IconIdProperty) ?? c.Name ?? "";

    protected override Size MeasureOverride(Size available)
    {
        Cols = double.IsFinite(available.Width) ? Math.Max(1, (int)Math.Floor((available.Width + 0.5) / CellW)) : Math.Max(1, Children.Count * 2);
        Cells = DesktopRules.Arrange([.. Children.Where(c => c.IsVisible).Select(c => new DesktopItem(IdOf(c), c.GetValue(LargeProperty), c.GetValue(FixedProperty)))], Places, Cols, Lines, Vertical, Auto, Snap);
        double w = 0, h = 0;
        foreach (var c in Children)
        {
            if (!Cells.TryGetValue(IdOf(c), out var cell)) { c.Measure(default); continue; }
            c.Measure(new Size(cell.Span * CellW, cell.Span * CellH));
            w = Math.Max(w, (cell.Col + cell.Span) * CellW); h = Math.Max(h, (cell.Row + cell.Span) * CellH);
        }
        return new Size(double.IsFinite(available.Width) ? Math.Min(w, available.Width) : w, h);
    }

    protected override Size ArrangeOverride(Size final)
    {
        foreach (var c in Children) c.Arrange(Cells.TryGetValue(IdOf(c), out var cell) ? RectOf(cell, final.Width) : default);
        return final;
    }

    /// <summary>Rechteck eines Platzes in dieser Fläche.</summary>
    public Rect RectOf(DesktopCell c) => RectOf(c, Bounds.Width);
    Rect RectOf(DesktopCell c, double width) => new(FromRight ? width - (c.Col + c.Span) * CellW : c.Col * CellW, c.Row * CellH, c.Span * CellW, c.Span * CellH);
    /// <summary>Punkt in dieser Fläche → Spalte und Zeile (mit Nachkommastellen; Spalten zählen auf dem Mac von rechts).</summary>
    public (double Col, double Row) CellAt(Point p) => ((FromRight ? Bounds.Width - p.X : p.X) / CellW, p.Y / CellH);
}

/// <summary>T-0828c: ein Symbol in der Vorschau des Editors – sieht aus wie auf dem Desktop, lässt sich aber auswählen statt öffnen.</summary>
public sealed class DeskEditIcon : ContentControl
{
    readonly Border _mark = new() { IsHitTestVisible = false, CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(3) };
    public string Id { get; }
    public IBrush Gold { get; init; } = Brushes.Gold;
    bool _selected;
    public bool IsSelected { get => _selected; set { _selected = value; Look(); } }

    public DeskEditIcon(string id, string title, Control face)
    {
        Id = id; Focusable = true; Background = Brushes.Transparent;
        Content = new Panel { Background = Brushes.Transparent, Children = { face, _mark } };
        HorizontalContentAlignment = Avalonia.Layout.HorizontalAlignment.Stretch; VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Stretch;
        AutomationProperties.SetName(this, title); AutomationProperties.SetControlTypeOverride(this, AutomationControlType.ListItem);
        Look();
    }

    protected override Type StyleKeyOverride => typeof(ContentControl);
    protected override AutomationPeer OnCreateAutomationPeer() => new IconPeer(this);
    sealed class IconPeer(ContentControl owner) : ContentControlAutomationPeer(owner);

    void Look()
    {
        _mark.BorderBrush = _selected ? Gold : IsFocused ? Brushes.White : Brushes.Transparent;
        _mark.Background = _selected ? new SolidColorBrush(Colors.White, 0.10) : Brushes.Transparent;
        AutomationProperties.SetItemStatus(this, _selected ? "ausgewählt" : "");
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == InputElement.IsFocusedProperty) Look();
    }
}

/// <summary>T-0828c: Spiegelbild eines festen Teils der Trendo-Oberfläche (Hintergrund, Leiste, Spalten) für die Vorschau – zeigt das echte Element, nicht nachgezeichnet.</summary>
public sealed class ShellMirror : Control
{
    readonly Visual _source;
    public ShellMirror(Visual source, Size size)
    {
        _source = source; Width = size.Width; Height = size.Height; IsHitTestVisible = false; ClipToBounds = true;
        HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left; VerticalAlignment = Avalonia.Layout.VerticalAlignment.Top;
    }

    public override void Render(DrawingContext context)
    {
        var all = new RelativeRect(0, 0, Width, Height, RelativeUnit.Absolute);
        context.FillRectangle(new VisualBrush { Visual = _source, Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, SourceRect = all, DestinationRect = all }, new Rect(0, 0, Width, Height));
    }
}
