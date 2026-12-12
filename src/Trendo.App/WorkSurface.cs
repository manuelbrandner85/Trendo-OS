using Avalonia;
using Avalonia.Controls;

namespace Trendo.App;

/// <summary>T-0828a: Eine eigene Zeichen- oder Arbeitsfläche meldet sich selbst – die Klasse kennt ihre Art am besten.
/// Wird z. B. von <see cref="PaintCanvas"/> oder <see cref="TextPageView"/> umgesetzt; der Programmkatalog liest die Art aus,
/// statt eine feste Klassenliste zu pflegen.</summary>
public interface IWorkSurface
{
    /// <summary>Art der Arbeitsfläche in Alltagswörtern, z. B. „Malfläche mit Pinseln und Ebenen (wie Krita)“.</summary>
    string WorkSurfaceKind { get; }
}

/// <summary>T-0828a: Selbstmeldung der Arbeitsfläche für zusammengesetzte Flächen (Grid, StackPanel …), die keine eigene Klasse haben.
/// Das Programm setzt <see cref="KindProperty"/> an seiner Hauptfläche – am besten an dem Behälter, der immer da ist, auch wenn noch keine Daten
/// darin stehen. Nur echte Flächen melden sich, nie Formulare oder reine Listen.</summary>
public static class WorkSurface
{
    /// <summary>Art der Arbeitsfläche; <c>null</c> heißt: meldet sich nicht.</summary>
    public static readonly AttachedProperty<string?> KindProperty = AvaloniaProperty.RegisterAttached<Control, string?>("Kind", typeof(WorkSurface));

    public static string? GetKind(Control c) => c.GetValue(KindProperty);

    public static void SetKind(Control c, string? kind) => c.SetValue(KindProperty, kind);

    /// <summary>Fläche markieren und zurückgeben (für Ausdrücke wie <c>return WorkSurface.Mark(grid, "…")</c>).</summary>
    public static T Mark<T>(T c, string kind) where T : Control
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kind);
        c.SetValue(KindProperty, kind);
        return c;
    }

    /// <summary>Gemeldete Art eines Bedienelements: die angehängte Eigenschaft geht vor (sie ist genauer, z. B. „Druckplatte“ statt „3D-Ansicht“),
    /// sonst die Art der Klasse. <c>null</c>, wenn sich das Element nicht meldet.</summary>
    public static string? KindOf(Control c) => c.GetValue(KindProperty) is { Length: > 0 } k ? k : c is IWorkSurface s && s.WorkSurfaceKind is { Length: > 0 } sk ? sk : null;
}
