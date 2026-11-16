using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Trendo.App;

/// <summary>V-14 (T-0700, freigegeben 16.11.2026): Speichern, Rückgängig, Wiederholen und Exportieren stehen in jedem Programm am selben Platz –
/// links oben, am Anfang der ersten Werkzeugzeile, in dieser Reihenfolge (wie das Menüband der Programm-Hülle: „Speichern“, „Rückgängig“ …).
/// KI („KI ▾“) steht in jedem Programm rechts oben in der KI-Leiste, Hilfe („?“) rechts im Seitenkopf. Programme außerhalb der Hülle (Text, Geld, Briefe …)
/// geben ihre vorhandenen Knöpfe hier hinein – Namen, Klick und Hinweise bleiben, nur der Platz ist überall gleich.</summary>
public partial class MainWindow
{
    /// <summary>Name der gemeinsamen Gruppe (für Tests und Claude).</summary>
    public const string DocActionsName = "doc-actions";

    /// <summary>Gemeinsamer Baustein: Gruppe aus vorhandenen Knöpfen in fester Reihenfolge Speichern · Rückgängig · Wiederholen · Exportieren (fehlende werden übersprungen).</summary>
    public static StackPanel DocActions(Control? save, Control? undo, Control? redo, Control? export = null)
    {
        var sp = new StackPanel { Name = DocActionsName, Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 4) };
        foreach (var c in new[] { save, undo, redo, export })
        {
            if (c is null) continue;
            if (c.Parent is Panel p) p.Children.Remove(c);
            c.Margin = new Thickness(0);
            sp.Children.Add(c);
        }
        return sp;
    }
}
