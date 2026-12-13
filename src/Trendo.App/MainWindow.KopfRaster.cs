using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Trendo.App;

public partial class MainWindow
{
    /// <summary>T-0829e2: Reicht die Breite nicht, wird erst das Namensfeld kürzer, dann die Beschriftung des Hauptschritts (ganz im Tooltip). Reicht auch das nicht, stehen Hauptschritt,
    /// Speicherstand mit „Speichern“, Stufe und „?“ unter dem Namen – vorher ragten sie rechts hinaus.
    /// T-0829e3: entschieden wird beim Messen, nicht danach; sonst sprang die Arbeitsfläche nach dem Zeichnen und schmale Seiten klappten dabei ihre Seitenleisten zu.
    /// T-0829e4: Mit zwei oder drei Dokumenten gehen zuerst die Reiter in eine eigene Zeile (wie HeadTabsFit), erst danach wird gekürzt – eine Stelle entscheidet beides.</summary>
    static void HeadEng(KopfRaster zeile, Control? reiter = null)
    {
        const double Kurz = 110, SchrittKurz = 140; // schmaler sagen Name und Hauptschritt nichts mehr
        Control? In(int spalte) => zeile.Children.FirstOrDefault(c => Grid.GetRow(c) == 0 && Grid.GetColumn(c) == spalte);
        var titel = In(2) as TextBox; var tat = In(5); var stufe = In(6); if (titel is null || tat is null || stufe is null) return;
        var schritt = (tat as Panel)?.Children.OfType<Button>().FirstOrDefault(b => b.Name == "prog-next"); if (schritt is not null) TextBlock.SetTextTrimming(schritt, TextTrimming.CharacterEllipsis);
        var tipp = schritt is null ? null : ToolTip.GetTip(schritt); double titelMin = titel.MinWidth, titelMax = titel.MaxWidth, titelVoll = 0, schrittVoll = 0; bool titelKurz = false, schrittKurz = false;
        var zusatz = zeile.RowDefinitions.Count; zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); // leer 0 px hoch
        if (reiter is not null) zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        static double Breit(Control c) { if (!c.IsVisible) return 0; c.Measure(Size.Infinity); return c.DesiredSize.Width; }
        void Titel(double? b) { titelKurz = b is not null; titel.MinWidth = b is { } m ? Math.Min(titelMin, m) : titelMin; titel.MaxWidth = b ?? titelMax; }
        void Schritt(double? b) { if (schritt is null) return; schrittKurz = b is not null; schritt.MaxWidth = b ?? double.PositiveInfinity; ToolTip.SetTip(schritt, b is null ? tipp : $"{schritt.Content}: {tipp}"); }
        void Platz(Control c, int reihe, double breite)
        {
            Grid.SetRow(c, reihe); Grid.SetColumn(c, reihe > 0 ? 0 : c == tat ? 5 : 6); Grid.SetColumnSpan(c, reihe > 0 ? zeile.ColumnDefinitions.Count : 1);
            c.Margin = reihe > 0 ? new Thickness(2, 6, 0, 0) : default; c.MaxWidth = reihe > 0 ? Math.Max(0, breite) : double.PositiveInfinity;
        }
        zeile.VorMessen = w =>
        {
            if (double.IsInfinity(w) || w <= 0) return;
            var t = Breit(titel); if (titelKurz) t = titelVoll; else titelVoll = t; var s = schritt is null ? 0 : Breit(schritt); if (schrittKurz) s = schrittVoll; else schrittVoll = s;
            var rand = titel.Margin.Left + titel.Margin.Right; var stand = schritt is null ? Breit(tat) - (Grid.GetRow(tat) > 0 ? 2 : 0) : ((Panel)tat).Children.Where(c => c != schritt).Sum(Breit) + 10; var st = Breit(stufe) - (Grid.GetRow(stufe) > 0 ? 2 : 0);
            var fest = zeile.Children.Where(c => c != titel && c != tat && c != stufe && c != reiter && Grid.GetRow(c) == 0 && Grid.GetColumn(c) != 4).Sum(Breit) + zeile.ColumnSpacing * (zeile.ColumnDefinitions.Count - 1);
            if (reiter is not null)
            {
                var r = Breit(reiter); var eigen = fest + r + t + stand + s + st - w > 0.5; if (!eigen) fest += r;
                Grid.SetRow(reiter, eigen ? zusatz + 2 : 0); Grid.SetColumn(reiter, eigen ? 0 : 3); Grid.SetColumnSpan(reiter, eigen ? zeile.ColumnDefinitions.Count : 1); reiter.Margin = eigen ? new Thickness(0, 6, 0, 0) : default;
            }
            var fehlt = fest + t + stand + s + st - w; double tk = Math.Max(0, t - rand - Math.Min(titelMin, Kurz)), sk = Math.Max(0, s - SchrittKurz);
            if (fehlt > tk + sk) // zwei oder drei Zeilen
            {
                var oben = fest + t - w; Titel(oben > 0.5 ? Math.Max(Kurz, t - rand - oben) : null); Schritt(s > w - 2 ? Math.Max(SchrittKurz, w - 2) : null);
                Platz(tat, zusatz, w - 2); Platz(stufe, stand + s + st + 14 <= w ? zusatz : zusatz + 1, w - 2); stufe.HorizontalAlignment = Grid.GetRow(stufe) == zusatz ? HorizontalAlignment.Right : HorizontalAlignment.Left; tat.HorizontalAlignment = HorizontalAlignment.Left; return;
            }
            Titel(fehlt > 0.5 ? t - rand - Math.Min(tk, fehlt) : null); Schritt(fehlt - tk > 0.5 ? s - (fehlt - tk) : null);
            Platz(tat, 0, 0); Platz(stufe, 0, 0); tat.HorizontalAlignment = stufe.HorizontalAlignment = HorizontalAlignment.Stretch;
        };
    }

    /// <summary>T-0829e3: Kopfzeile, die ihre Aufteilung vor dem Messen an die Breite anpasst.</summary>
    sealed class KopfRaster : Grid
    {
        public Action<double>? VorMessen;
        protected override Type StyleKeyOverride => typeof(Grid);
        protected override Size MeasureOverride(Size platz) { VorMessen?.Invoke(platz.Width); return base.MeasureOverride(platz); }
    }
}
