using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core.Haus;

namespace Trendo.App;

/// <summary>T-0823a (Etappe 0.9.140 „Technik“): gemeinsame Bausteine der Seiten Heimautomation, Heizung &amp; Energie und Netzwerk planen.</summary>
public partial class MainWindow
{
    /// <summary>Beschriftete Auswahl; meldet nur echte Änderungen.</summary>
    Control HausWahl(string key, string name, string label, IReadOnlyList<string> werte, int index, Action<int> setzen, double breite = 180)
    {
        var c = new ComboBox { Name = name, ItemsSource = werte, SelectedIndex = index, Width = breite };
        AutomationProperties.SetName(c, label);
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && c.SelectedIndex != index) { var i = c.SelectedIndex; ProgramRun(key, () => setzen(i)); } };
        return GeldBeschriftet(label, c);
    }

    Control HausFeld(string key, string name, string label, string wert, Action<string> setzen, double breite = 90) => GeldBeschriftet(label, GeldFeld(key, name, wert, label, setzen, breite));

    CheckBox HausHaken(string key, string name, string text, bool wert, Action<bool> setzen)
    {
        var c = new CheckBox { Name = name, IsChecked = wert, Content = text, Margin = new Thickness(0, 0, Raster.A16, 0), VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(c, text);
        c.IsCheckedChanged += (_, _) => { var v = c.IsChecked == true; if (v != wert) ProgramRun(key, () => setzen(v)); };
        return c;
    }

    /// <summary>Knopf in einer Zeile mit Feldern: unten bündig mit den Eingaben.</summary>
    static Control HausZeilenKnopf(string name, string label, Action click, string? tip = null) => new Border { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, Raster.A8), Child = GeldKnopf(name, label, click, tip) };

    static TextBlock HausText(string text, IBrush? farbe = null, double groesse = Schrift.Text, bool fett = false, string? name = null) => new()
    { Name = name, Text = text, Foreground = farbe ?? Text, FontSize = groesse, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap };

    /// <summary>Schlichte Tabelle: Kopf leise, Zahlen rechts, eine Linie je Zeile. <paramref name="spalten"/> wie „2*,*,*“.</summary>
    static Control HausTabelle(string name, string spalten, string rechts, string[] kopf, IEnumerable<string[]> zeilen)
    {
        var sp = new StackPanel { Name = name };
        void Zeile(string[] z, bool k)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions(spalten) };
            for (var i = 0; i < z.Length; i++) { var t = HausText(z[i], k ? Muted : Text, k ? Schrift.Hilfe : Schrift.Text); t.TextAlignment = rechts[i] == 'r' ? TextAlignment.Right : TextAlignment.Left; t.Margin = new Thickness(0, 0, Raster.A12, 0); Grid.SetColumn(t, i); g.Children.Add(t); }
            sp.Children.Add(new Border { BorderBrush = GeldLinie, BorderThickness = new Thickness(0, 0, 0, 1), Padding = new Thickness(0, 5), Child = g });
        }
        Zeile(kopf, true); foreach (var z in zeilen) Zeile(z, false);
        return sp;
    }

    static Control HausQuellen(string name, IEnumerable<FachQuelle> quellen)
    {
        var sp = new StackPanel { Name = name, Spacing = Raster.A8 };
        foreach (var q in quellen) sp.Children.Add(new StackPanel { Spacing = 1, Children = { HausText($"{q.Was}: {q.Wert}"), HausText($"{q.Quelle} ({q.Stand})", Muted, Schrift.Hilfe) } });
        return sp;
    }

    static ScrollViewer HausRollen(Control c) => new() { Content = c, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };

    /// <summary>Meldung nach einem Import: Anzahl und höchstens drei Hinweise.</summary>
    static string HausImportText(string was, List<string> hinweise) => was + (hinweise.Count == 0 ? "" : " " + string.Join(" ", hinweise.Take(3)) + (hinweise.Count > 3 ? $" Und {hinweise.Count - 3} weitere Hinweise." : ""));
}
