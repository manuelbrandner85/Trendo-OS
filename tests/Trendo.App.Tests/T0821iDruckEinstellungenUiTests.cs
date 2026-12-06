using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.App;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821i (offener Punkt aus T-0821c, „T0814 unter Last rot“): Ursache war, dass schon das Anzeigen der 3D-Druck-Seite den unveränderten
/// Spulenpreis als Eingabe meldete – das entprellte Speichern schrieb <c>3d-druck/einstellungen.json</c> dann bis zu 0,7 s später, unter Last mitten
/// in den Klick einer anderen Seite. Jetzt schreibt nur eine echte Änderung; das Speichern beim Tippen bleibt entprellt.</summary>
public class T0821iDruckEinstellungen_Ui
{
    static void Warten(int ms) { var bis = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < bis) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); } Settle(); }

    [AvaloniaFact(DisplayName = "T-0821i 3D-Druck: Seite nur ansehen schreibt keine Einstellungen (auch nicht verzögert); eine echte Änderung des Spulenpreises wird entprellt gespeichert")]
    public void Ansehen_schreibt_nichts()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        w.PrintPrefsDelay = TimeSpan.FromMilliseconds(40);
        var datei = Path.Combine(root, "3d-druck", "einstellungen.json");
        try
        {
            for (var i = 0; i < 3; i++) { w.Show("3d-druck"); Settle(); Warten(150); w.Show("start"); Settle(); Warten(150); }
            Assert.False(File.Exists(datei), "Nur Ansehen hat 3d-druck/einstellungen.json geschrieben");
            Assert.Equal(0, w.PrintPrefsSaves);

            // Gegenprobe: eine echte Eingabe wird gespeichert – nach der Wartezeit, nicht bei jedem Tastendruck
            w.Show("3d-druck"); Settle();
            var preis = w.Find<TextBox>("print-spool-price");
            preis.Text = "3"; preis.Text = "31"; Settle();
            Assert.Equal(0, w.PrintPrefsSaves);
            Warten(300);
            Assert.Equal(1, w.PrintPrefsSaves);
            Assert.True(File.Exists(datei));
            Assert.Equal(31, w.PrintPrefs.EuroPerKg);
        }
        finally { w.Close(); }
    }
}
