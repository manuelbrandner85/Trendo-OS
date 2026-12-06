using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821k2 Nachrunde – Oberfläche: Aktions-Knopf im Abgleich mit vollständigem Wort (ohne Restzeichen), Spalte „Warum“ ganz lesbar,
/// sichtbare Beschriftungen „Passwort“ und „Passwort wiederholen“ (WCAG 2.2 AA, Label in Name). Eigene Ordner %TEMP%\t0821k2-ui-*.</summary>
[Collection("Claude")]
public class T0821k2Nachrunde_Ui
{
    static async Task Until(Func<bool> ok, int ms = 20000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static string Daten() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821k2-ui-" + Guid.NewGuid().ToString("N")[..10])).FullName;

    [Fact(DisplayName = "T-0821k2 (4): Wort am Symbol-Knopf endet vor „ · “ – „nichts tun · Klick wechselt: …“ wird zu „nichts tun“")]
    public void Wort_endet_vor_mittelpunkt()
    {
        Assert.Equal("nichts tun", SimpleWords.Short("nichts tun · Klick wechselt: nach rechts kopieren / nichts tun"));
        Assert.Equal("nach rechts kopieren", SimpleWords.Short("nach rechts kopieren · Klick wechselt: nach rechts kopieren / links entfernen / nichts tun"));
    }

    [AvaloniaFact(DisplayName = "T-0821k2 (4): Abgleich in „Einfach“ – Aktions-Knopf zeigt „nichts tun“ ohne Restzeichen, die Spalte „Warum“ bricht um statt abzuschneiden")]
    public async Task Abgleich_knopf_und_warum()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb"));
        try
        {
            var l = Directory.CreateDirectory(Path.Combine(dir, "Links")).FullName; var r = Directory.CreateDirectory(Path.Combine(dir, "Rechts")).FullName;
            Directory.CreateDirectory(Path.Combine(r, "Belege")); File.WriteAllText(Path.Combine(r, "Belege", "Quittung.pdf"), "y"); Directory.CreateDirectory(Path.Combine(l, "Belege"));
            MainWindow.AbgleichLeserOverride = (wurzel, f, h, ct) =>
            {
                var e = Abgleich.EinlesenMitFehlern(wurzel, f, h, ct);
                if (string.Equals(wurzel, l, StringComparison.OrdinalIgnoreCase)) { e.Unlesbar.Add("Belege"); h.Add("Ordner nicht lesbar, übersprungen: Belege (Test)"); }
                return e;
            };
            MainWindow.LaufwerksFormatOverride = _ => "NTFS";
            w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Einfach);
            var d = w.ProgramNew(MainWindow.AbgleichKey, "leer"); w.Show(MainWindow.AbgleichKey); Settle();
            w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r);
            w.FsVergleichen(d); await Until(() => w.FsPlan(d) is not null, what: w.ProgramMessage(MainWindow.AbgleichKey));
            w.Show(MainWindow.AbgleichKey); Settle();
            var zeile = w.FsPlan(d)!.Zeilen.First(z => z.Pfad.StartsWith("Belege", StringComparison.OrdinalIgnoreCase) && !z.Ordner);
            Assert.Equal(AbgleichAktion.Nichts, zeile.Aktion);
            var tab = w.Find<Grid>("fs-tabelle");
            var knopf = tab.Children.OfType<Button>().First(b => b.Name!.StartsWith("fs-z-", StringComparison.Ordinal) && Avalonia.Automation.AutomationProperties.GetName(b)!.StartsWith(zeile.Pfad, StringComparison.Ordinal));
            var wort = SimpleWords.Label(knopf);
            Assert.Contains("nichts tun", wort);
            Assert.DoesNotContain("·", wort);
            var grund = tab.Children.OfType<TextBlock>().First(t => Grid.GetColumn(t) == 6 && t.Text == zeile.Grund);
            Assert.Equal(TextWrapping.Wrap, grund.TextWrapping);
            Assert.Equal(TextTrimming.None, grund.TextTrimming);
        }
        finally { MainWindow.AbgleichLeserOverride = null; MainWindow.LaufwerksFormatOverride = null; MainWindow.PapierkorbOverride = null; w.ProgramSetLevel(UserLevel.Erweitert); w.Close(); Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "T-0821k2 (5): Datensicherung – sichtbare Beschriftungen „Passwort“ und „Passwort wiederholen“ an den Feldern; der Name des Feldes enthält die Beschriftung")]
    public void Passwort_beschriftungen()
    {
        var (w, _, _) = Ui.Open(); var dir = Daten();
        try
        {
            w.Width = 1600; w.Height = 1400; w.ProgramSetLevel(UserLevel.Profi);
            var d = w.ProgramNew(MainWindow.SicherungKey, "leer");
            w.SbQuelleDazu(d, Directory.CreateDirectory(Path.Combine(dir, "Q")).FullName); w.SbSetzeZiel(d, Directory.CreateDirectory(Path.Combine(dir, "Z")).FullName);
            w.SbFeld(d, "verschluesselt", "1");
            w.Show(MainWindow.SicherungKey); Settle();
            foreach (var (feld, text) in new[] { ("sb-pw", "Passwort"), ("sb-pw2", "Passwort wiederholen") })
            {
                var box = w.Find<TextBox>(feld);
                var label = w.ActivePageRoot!.GetLogicalDescendants().OfType<Label>().SingleOrDefault(x => ReferenceEquals(x.Target, box));
                Assert.NotNull(label);
                Assert.Equal(text, label!.Content as string);
                Assert.True(label.IsEffectivelyVisible, feld + ": Beschriftung nicht sichtbar");
                Assert.StartsWith(text, Avalonia.Automation.AutomationProperties.GetName(box), StringComparison.Ordinal); // Label in Name
            }
        }
        finally { w.Close(); Directory.Delete(dir, true); }
    }
}
