namespace Trendo.App;

/// <summary>T-0816b (D5, freigegeben 04.12.2026): sechs benannte Schriftstufen statt 25 krummer Größen – dazu die Leistenwörter.
/// Hülle, Einstellungen und die gemeinsamen Seitenhelfer nehmen nur diese Werte; dieselben Werte stehen als Ressourcen
/// „Schrift.Hilfe“ … „Schrift.Startseite“ in <c>App.axaml</c>.</summary>
public static class Schrift
{
    /// <summary>Wörter unter den Symbolen in Leiste und Dock, Zähler-Plaketten, Zeichen in Titelleisten-Knöpfen – die einzige Stufe unter 12.</summary>
    public const double Leiste = 11;
    /// <summary>Hilfetext, Unterzeilen, Zeitangaben.</summary>
    public const double Hilfe = 12;
    /// <summary>Fließtext, Knöpfe, Eingabefelder, Listeneinträge.</summary>
    public const double Text = 13;
    /// <summary>Zwischentitel (Kartenüberschriften, „Angeheftet“).</summary>
    public const double Zwischentitel = 15;
    /// <summary>Abschnittsüberschrift, Uhrzeit, Titel einer Seitenleiste.</summary>
    public const double Abschnitt = 18;
    /// <summary>Seitentitel.</summary>
    public const double Seitentitel = 24;
    /// <summary>Große Zeile der Startseite (Begrüßung, Uhr im Sperrbildschirm).</summary>
    public const double Startseite = 32;

    /// <summary>Alle erlaubten Größen der Skala (ohne die Leistenstufe).</summary>
    public static readonly IReadOnlyList<double> Stufen = [Hilfe, Text, Zwischentitel, Abschnitt, Seitentitel, Startseite];

    /// <summary>Nächste Stufe der Skala für eine frei gewählte Größe (10,5 → 12, 12,5 → 13, 14 → 13, 16 → 15, 22 → 24). Nie kleiner als <see cref="Hilfe"/>.</summary>
    public static double Stufe(double size) => size switch
    {
        <= 12.25 => Hilfe,
        < 14.5 => Text,
        <= 16.5 => Zwischentitel,
        <= 21 => Abschnitt,
        <= 28 => Seitentitel,
        _ => Startseite,
    };
}

/// <summary>T-0816b (D8, freigegeben 04.12.2026): 4/8-Raster – drei Knopfhöhen, drei Ecken, fünf Abstände. Eine Zeile nimmt genau eine Knopfhöhe.</summary>
public static class Raster
{
    /// <summary>Kleiner Knopf (Leisten, Chips, Zeilenaktionen).</summary>
    public const double KnopfKlein = 28;
    /// <summary>Normaler Knopf (Werkzeugzeilen, Formulare, KI-Zeile).</summary>
    public const double Knopf = 32;
    /// <summary>Großer Knopf (Hauptaktion im Leerzustand, Startmenü-Suche).</summary>
    public const double KnopfGross = 40;
    public static readonly IReadOnlyList<double> KnopfHoehen = [KnopfKlein, Knopf, KnopfGross];

    /// <summary>Ecken: Felder und Knöpfe.</summary>
    public const double EckeKlein = 6;
    /// <summary>Ecken: Karten und Listen.</summary>
    public const double Ecke = 10;
    /// <summary>Ecken: Fenster, Menüs, große Flächen.</summary>
    public const double EckeGross = 14;
    public static readonly IReadOnlyList<double> Ecken = [EckeKlein, Ecke, EckeGross];

    public const double A4 = 4, A8 = 8, A12 = 12, A16 = 16, A24 = 24;
    public static readonly IReadOnlyList<double> Abstaende = [A4, A8, A12, A16, A24];

    /// <summary>Nächste Knopfhöhe der Skala (24/26/30 → 28, 34/36 → 32, 38+ → 40).</summary>
    public static double Hoehe(double h) => h < 30 ? KnopfKlein : h < 37 ? Knopf : KnopfGross;

    /// <summary>Höhe, die ein Textknopf ohne feste Höhe einnimmt (Schrift · Zeilenhöhe + Innenabstand + Rand).</summary>
    public static double GeschaetzteHoehe(Avalonia.Controls.Button b)
    {
        if (!double.IsNaN(b.Height)) return b.Height;
        var h = b.FontSize * 1.33 + b.Padding.Top + b.Padding.Bottom + b.BorderThickness.Top + b.BorderThickness.Bottom;
        return Math.Max(h, b.MinHeight);
    }

    /// <summary>Ist <paramref name="b"/> ein reiner Textknopf einer Werkzeugzeile (Wort, ggf. mit kleinem Symbol) – keine Kachel, kein Bild, kein quadratischer Symbolknopf, kein Teil von Leiste oder Fensterrahmen?</summary>
    public static bool IstZeilenKnopf(Avalonia.Controls.Button b)
    {
        if (b.Name is { } n && (n.StartsWith("win-", StringComparison.Ordinal) || n.StartsWith("dock-", StringComparison.Ordinal) || n.StartsWith("task", StringComparison.Ordinal) || n.StartsWith("sm-", StringComparison.Ordinal) || n.StartsWith("tray", StringComparison.Ordinal))) return false;
        if (!double.IsNaN(b.Height) && b.Height > KnopfGross) return false;
        if (b.MinHeight > KnopfGross) return false;
        if (!double.IsNaN(b.Width) && !double.IsNaN(b.Height) && Math.Abs(b.Width - b.Height) < 0.5) return false; // Symbolknopf
        return b.Content switch
        {
            string s => s.Length > 0 && !s.Contains('\n'),
            Avalonia.Controls.TextBlock t => t.TextWrapping == Avalonia.Media.TextWrapping.NoWrap && (t.Text ?? "").Any(char.IsLetterOrDigit),
            Avalonia.Controls.StackPanel { Orientation: Avalonia.Layout.Orientation.Horizontal } sp =>
                sp.Children.OfType<Avalonia.Controls.TextBlock>().Any(t => (t.Text ?? "").Any(char.IsLetter) && t.TextWrapping == Avalonia.Media.TextWrapping.NoWrap)
                && !Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(sp).Any(d => d is Avalonia.Controls.Image or Avalonia.Controls.StackPanel { Orientation: Avalonia.Layout.Orientation.Vertical })
                && sp.Children.All(c => c is Avalonia.Controls.TextBlock || (c.Height is var ch && (double.IsNaN(ch) || ch <= 20))),
            _ => false,
        };
    }

    /// <summary>Auswahlliste oder einzeiliges Eingabefeld ohne feste Höhe über der Skala.</summary>
    public static bool IstZeilenFeld(Avalonia.Controls.Control c) => c switch
    {
        Avalonia.Controls.ComboBox cb => double.IsNaN(cb.Height) || cb.Height <= KnopfGross,
        Avalonia.Controls.TextBox tb => !tb.AcceptsReturn && tb.TextWrapping == Avalonia.Media.TextWrapping.NoWrap && (double.IsNaN(tb.Height) || tb.Height <= KnopfGross),
        _ => false,
    };

    /// <summary>T-0816b (D8): In jeder waagrechten Zeile mit mindestens zwei Textknöpfen bekommen alle dieselbe Höhe der Skala
    /// (die Stufe des höchsten Knopfs, bei „Kompakt“ 28). Senkrecht wird mittig ausgerichtet; Wortlaut, Breite und Funktion bleiben.</summary>
    /// <returns>Anzahl angeglichener Zeilen.</returns>
    public static int ZeilenAngleichen(Avalonia.Controls.Control root, bool kompakt)
    {
        var rows = 0;
        foreach (var panel in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Avalonia.Controls.Panel>().Prepend(root as Avalonia.Controls.Panel).OfType<Avalonia.Controls.Panel>().ToList())
        {
            if (panel is not (Avalonia.Controls.StackPanel { Orientation: Avalonia.Layout.Orientation.Horizontal } or Avalonia.Controls.WrapPanel { Orientation: Avalonia.Layout.Orientation.Horizontal })) continue;
            var btns = panel.Children.OfType<Avalonia.Controls.Button>().Where(b => b.IsVisible && IstZeilenKnopf(b)).ToList();
            // Auswahllisten und einzeilige Felder in derselben Zeile bekommen dieselbe Höhe (z. B. „Herunterladen“ neben „3 gleichzeitig“)
            var felder = panel.Children.OfType<Avalonia.Controls.Control>().Where(c => c.IsVisible && IstZeilenFeld(c)).ToList();
            if (btns.Count == 0 || btns.Count + felder.Count < 2) continue;
            var ziel = kompakt ? KnopfKlein : Hoehe(Math.Max(btns.Max(GeschaetzteHoehe), felder.Count > 0 ? Knopf : 0));
            foreach (var b in btns)
            {
                b.Height = ziel; b.MinHeight = 0;
                b.Padding = new Avalonia.Thickness(b.Padding.Left, 0, b.Padding.Right, 0);
                b.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center;
                if (panel is Avalonia.Controls.StackPanel) b.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            }
            foreach (var f in felder)
            {
                f.Height = ziel; f.MinHeight = 0;
                if (f is Avalonia.Controls.Primitives.TemplatedControl tc) { tc.Padding = new Avalonia.Thickness(tc.Padding.Left, 0, tc.Padding.Right, 0); }
                if (f is Avalonia.Controls.ComboBox cb) cb.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center;
                if (f is Avalonia.Controls.TextBox tb) tb.VerticalContentAlignment = Avalonia.Layout.VerticalAlignment.Center;
                if (panel is Avalonia.Controls.StackPanel) f.VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center;
            }
            rows++;
        }
        return rows;
    }
}
