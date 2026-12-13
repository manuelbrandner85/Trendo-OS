using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>T-0829f3: Ein farbiger Knopf mit fest heller Schrift im Inhalt. Die Vorlage legt unter der Maus ihre eigene Fläche dahinter, im hellen Design hellgrau:
/// weiße Schrift darauf ist nicht zu lesen. Hier behält der Knopf seine Farbe und wird unter der Maus und gedrückt etwas dunkler,
/// mit dunkler Schrift (auf Gold) etwas heller.</summary>
static class KnopfFarbe
{
    public static Button BehaeltFarbe(this Button b)
    {
        Setzen(b); b.PropertyChanged += (_, e) => { if (e.Property == TemplatedControl.BackgroundProperty) Setzen(b); };
        return b;
    }

    static void Setzen(Button b)
    {
        if (b.Background is not { } f) return;
        var hell = b.IsSet(TemplatedControl.ForegroundProperty) && b.Foreground is ISolidColorBrush s && f is ISolidColorBrush { Color.A: 255 } g && Helligkeit(s.Color) < 100 && Helligkeit(g.Color) > 110; // dunkle Schrift auf hellerer Farbe
        b.Resources["ButtonBackgroundPointerOver"] = Misch(f, 0.12, hell); b.Resources["ButtonBackgroundPressed"] = Misch(f, 0.24, hell);
        if (b.IsSet(TemplatedControl.ForegroundProperty)) b.Resources["ButtonForegroundPointerOver"] = b.Resources["ButtonForegroundPressed"] = b.Foreground;
    }

    static double Helligkeit(Color c) => c.R * 0.299 + c.G * 0.587 + c.B * 0.114;

    /// <summary>Deckende Farben mit Schwarz oder Weiß mischen; durchscheinendes Schwarz wird dichter. Verläufe und andere durchscheinende Farben bleiben, wie sie sind.</summary>
    static IBrush Misch(IBrush f, double wie, bool hell)
    {
        if (f is not ISolidColorBrush { Color: var c }) return f;
        byte M(byte x) => (byte)(x + ((hell ? 255 : 0) - x) * wie);
        if (c.A == 255) return new SolidColorBrush(Color.FromRgb(M(c.R), M(c.G), M(c.B)));
        return !hell && (c.A == 0 || c is { R: 0, G: 0, B: 0 }) ? new SolidColorBrush(Color.FromArgb((byte)Math.Min(255, c.A + 255 * wie), 0, 0, 0)) : f;
    }
}
