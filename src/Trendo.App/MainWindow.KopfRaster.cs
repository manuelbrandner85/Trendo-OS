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
    /// T-0829e4: Mit zwei oder drei Dokumenten gehen zuerst die Reiter in eine eigene Zeile (wie HeadTabsFit), erst danach wird gekürzt – eine Stelle entscheidet beides.
    /// T-0829e5: Stehen Hauptschritt und Stufe schon unten, kommen die Reiter wieder nach oben, wenn dort Platz ist. Mit Knopfleiste steht die Menüleiste in der Zeile; passt daneben nicht einmal mehr
    /// „Datei …“, bekommt sie eine eigene Zeile darüber.</summary>
    static void HeadEng(KopfRaster zeile, Control? reiter = null, Menu? menu = null)
    {
        if (menu is not null) { zeile.RowDefinitions.Insert(0, new RowDefinition(GridLength.Auto)); foreach (var c in zeile.Children) Grid.SetRow(c, Grid.GetRow(c) + 1); } // Reihe 0 bleibt frei für die Menüleiste
        var haupt = menu is null ? 0 : 1;
        const double Kurz = 110, SchrittKurz = 140; // schmaler sagen Name und Hauptschritt nichts mehr
        Control? In(int spalte) => zeile.Children.FirstOrDefault(c => Grid.GetRow(c) == haupt && Grid.GetColumn(c) == spalte);
        var titel = In(2) as TextBox; var tat = In(5); var stufe = In(6); if (titel is null || tat is null || stufe is null) return;
        var schritt = (tat as Panel)?.Children.OfType<Button>().FirstOrDefault(b => b.Name == "prog-next"); if (schritt is not null) TextBlock.SetTextTrimming(schritt, TextTrimming.CharacterEllipsis);
        var tipp = schritt is null ? null : ToolTip.GetTip(schritt); double titelMin = titel.MinWidth, titelMax = titel.MaxWidth, titelVoll = 0, schrittVoll = 0; bool titelKurz = false, schrittKurz = false; double alle = 0, menuMin = 0;
        void MenuPlatz(double frei) { if (menu is not null) menu.MaxWidth = Grid.GetRow(menu) < haupt ? double.PositiveInfinity : menuMin + Math.Max(0, frei); } // sonst drückt die noch ungekürzte Leiste die Zeile auseinander, und lange Reiter brechen erst nach dem Zeichnen um
        var zusatz = zeile.RowDefinitions.Count; zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); // leer 0 px hoch
        if (reiter is not null) zeile.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        static double Breit(Control c) { if (!c.IsVisible) return 0; c.Measure(Size.Infinity); return c.DesiredSize.Width; }
        void Titel(double? b) { titelKurz = b is not null; titel.MinWidth = b is { } m ? Math.Min(titelMin, m) : titelMin; titel.MaxWidth = b ?? titelMax; }
        void Schritt(double? b) { if (schritt is null) return; schrittKurz = b is not null; schritt.MaxWidth = b ?? double.PositiveInfinity; ToolTip.SetTip(schritt, b is null ? tipp : $"{schritt.Content}: {tipp}"); }
        void Platz(Control c, int reihe, double breite)
        {
            Grid.SetRow(c, reihe); Grid.SetColumn(c, reihe > haupt ? 0 : c == tat ? 5 : 6); Grid.SetColumnSpan(c, reihe > haupt ? zeile.ColumnDefinitions.Count : 1);
            c.Margin = reihe > haupt ? new Thickness(2, 6, 0, 0) : default; c.MaxWidth = reihe > haupt ? Math.Max(0, breite) : double.PositiveInfinity;
        }
        zeile.VorMessen = w =>
        {
            if (double.IsInfinity(w) || w <= 0) return;
            var t = Breit(titel); if (titelKurz) t = titelVoll; else titelVoll = t; var s = schritt is null ? 0 : Breit(schritt); if (schrittKurz) s = schrittVoll; else schrittVoll = s;
            var rand = titel.Margin.Left + titel.Margin.Right; var stand = schritt is null ? Breit(tat) - (Grid.GetRow(tat) > haupt ? 2 : 0) : ((Panel)tat).Children.Where(c => c != schritt).Sum(Breit) + 10; var st = Breit(stufe) - (Grid.GetRow(stufe) > haupt ? 2 : 0);
            var fest = zeile.Children.Where(c => c != titel && c != tat && c != stufe && c != reiter && c != menu && Grid.GetRow(c) == haupt && Grid.GetColumn(c) != 4).Sum(Breit) + zeile.ColumnSpacing * (zeile.ColumnDefinitions.Count - 1);
            double tk = Math.Max(0, t - rand - Math.Min(titelMin, Kurz)), sk = Math.Max(0, s - SchrittKurz);
            if (menu is not null)
            {
                var punkte = menu.Items.OfType<MenuItem>().ToList(); var min = punkte.Count == 0 ? 0 : Breit(punkte[0]) + (punkte.Count > 1 ? 40 : 0); // so viel braucht MenuBarFit mindestens
                alle = Math.Max(alle, punkte.Sum(Breit)); // beim ersten Messen sind noch alle Menüs da
                var rest = fest + t + stand + s + st - w; bool oben;
                if (rest + min <= tk + sk) oben = false; // alles in eine Zeile, notfalls mit gekürztem Namen
                else if (rest <= tk + sk) oben = true; // zwei Zeilen: Menüs oben, der Rest darunter
                else { min = Math.Max(min, alle / 3); oben = fest + min + t > w; } // Knöpfe müssen ohnehin nach unten: hat mindestens ein Drittel der Menüs neben dem Namen Platz, bleibt es bei zwei Zeilen
                if (!oben) fest += min; menuMin = min;
                Grid.SetRow(menu, oben ? 0 : haupt); Grid.SetColumnSpan(menu, oben ? zeile.ColumnDefinitions.Count : 1); menu.HorizontalAlignment = oben ? HorizontalAlignment.Left : HorizontalAlignment.Stretch; menu.Margin = oben ? new Thickness(0, 0, 0, 2) : default;
            }
            var r = reiter is null ? 0 : Breit(reiter);
            void Reiter(bool eigen)
            {
                if (reiter is null) return; if (!eigen) fest += r;
                Grid.SetRow(reiter, eigen ? zusatz + 2 : haupt); Grid.SetColumn(reiter, eigen ? 0 : 3); Grid.SetColumnSpan(reiter, eigen ? zeile.ColumnDefinitions.Count : 1); reiter.Margin = eigen ? new Thickness(0, 6, 0, 0) : default;
            }
            Reiter(fest + r + t + stand + s + st - w > 0.5);
            var fehlt = fest + t + stand + s + st - w;
            if (fehlt > tk + sk) // zwei oder drei Zeilen
            {
                if (reiter is not null && fest + r + t <= w) Reiter(false); // Hauptschritt und Stufe stehen unten: oben ist wieder Platz
                var oben = fest + t - w; MenuPlatz(-oben); Titel(oben > 0.5 ? Math.Max(Kurz, t - rand - oben) : null); Schritt(s > w - 2 ? Math.Max(SchrittKurz, w - 2) : null);
                Platz(tat, zusatz, w - 2); Platz(stufe, stand + s + st + 14 <= w ? zusatz : zusatz + 1, w - 2); stufe.HorizontalAlignment = Grid.GetRow(stufe) == zusatz ? HorizontalAlignment.Right : HorizontalAlignment.Left; tat.HorizontalAlignment = HorizontalAlignment.Left; return;
            }
            MenuPlatz(-fehlt); Titel(fehlt > 0.5 ? t - rand - Math.Min(tk, fehlt) : null); Schritt(fehlt - tk > 0.5 ? s - (fehlt - tk) : null);
            Platz(tat, haupt, 0); Platz(stufe, haupt, 0); tat.HorizontalAlignment = stufe.HorizontalAlignment = HorizontalAlignment.Stretch;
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
