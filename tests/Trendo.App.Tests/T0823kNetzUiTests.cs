using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Haus;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0823k Netzwerk planen in der Oberfläche: lesbare Gesamtansicht (19) und Router im Netzrechner (24).</summary>
[Collection("Claude")]
public class T0823kNetz_Ui
{
    const string NP = MainWindow.NetzplanKey;

    [AvaloniaTheory(DisplayName = "T-0823k 19: Beispielplan in der Gesamtansicht – ganz zu sehen, Namen ab 12 px, Adressen ab 11 px auf dem Bildschirm")]
    [InlineData(1600, 1000, false)]
    [InlineData(1600, 1000, true)]
    [InlineData(1100, 700, false)]
    public void Gesamtansicht_lesbar(int breite, int hoehe, bool profi)
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); w.Width = breite; w.Height = hoehe;
        try
        {
            w.ProgramSetLevel(profi ? UserLevel.Profi : UserLevel.Einfach); w.Show(NP); var d = w.ProgramNew(NP, "beispiel"); w.Show(NP); Settle(); if (w.GetVisualDescendants().OfType<Button>().FirstOrDefault(x => x.Name == "win-max-" + NP) is { IsEffectivelyVisible: true } gross && breite < 1600) { RealClick(w, gross); Settle(); }
            var c = w.Find<NetzplanCanvas>("np-plan"); var b = MainWindow.NpBuchVon(d); var z = c.Jetzt.Zoom * c.TransformToVisual(w)!.Value.M11; var t = Netzplan.Szene(b).Prims.OfType<TimelineKit.PText>().ToList();
            Assert.True(t.Where(x => x.Bold && x.Text != "PoE").Min(x => x.Size) * z >= 12, $"Namen {t.Where(x => x.Bold && x.Text != "PoE").Min(x => x.Size) * z:0.0} px"); Assert.True(t.Where(x => x.Text.StartsWith("192.")).Min(x => x.Size) * z >= 11);
            Assert.All(b.Geraete, g => { var (l, r) = (c.AufSchirm(g.X, g.Y), c.AufSchirm(g.X + Netzplan.B, g.Y + Netzplan.H)); Assert.True(l.X >= 0 && l.Y >= 0 && r.X <= c.Bounds.Width + 1 && r.Y <= c.Bounds.Height + 1, $"{g.Name}: {r} in {c.Bounds.Size}, Faktor {z / c.Jetzt.Zoom:0.00}"); });
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 19: Breiter alter Plan startet lesbar mit Hinweis, „Alles zeigen“ zeigt alles; Vorleser nennt das gewählte Gerät; Ports erst beim Vergrößern")]
    public void Breiter_plan()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1100; w.Height = 700;
        try
        {
            w.Show(NP); var d = w.ProgramNew(NP, "beispiel"); var b = MainWindow.NpBuchVon(d); for (var i = 2; i < 9; i++) (b.Geraete[i].X, b.Geraete[i].Y) = (40 + (i - 2) * 156, 400); b.Geraete[8].X = 1800; d.Edit("Test", x => { foreach (var (k, v) in Netzplan.Json(b).ToList()) x[k] = v?.DeepClone(); });
            w.NpKlick(d, b.Geraete[2].Id); w.Show(NP); Settle(); var c = w.Find<NetzplanCanvas>("np-plan"); Assert.True(c.ZuGross); Assert.True(w.Find<Border>("np-groesse-hinweis").IsVisible); Assert.True(c.Pixel(Netzplan.NameGroesse) >= 12); Assert.False(c.ZeigtPorts); Assert.Contains("WLAN Erdgeschoss", AutomationProperties.GetName(c));
            c.Einpassen(); Settle(); Assert.False(w.Find<Border>("np-groesse-hinweis").IsVisible); Assert.True(c.AufSchirm(1800 + Netzplan.B, 0).X <= c.Bounds.Width + 1); for (var i = 0; i < 12; i++) c.Zoom(1.2); Assert.True(c.ZeigtPorts);
        }
        finally { w.Close(); }
    }

    [AvaloniaTheory(DisplayName = "T-0823k 19: Stark verkleinert gezeichnet (Fenster-Animation) – der Plan stürzt nicht ab und bleibt lesbar")]
    [InlineData(1.0)]
    [InlineData(0.5)]
    [InlineData(0.2)]
    public void Verkleinert_kein_absturz(double faktor)
    {
        var b = new NpBuch(); b.Geraete.Add(new() { Id = "g1", Name = "Router", X = 40, Y = 40 }); var c = new NetzplanCanvas(b) { Width = 800, Height = 600 };
        var f = new Window { Width = 900, Height = 700, Content = new Border { Child = c, RenderTransform = new Avalonia.Media.ScaleTransform(faktor, faktor) } }; f.Show();
        try { Settle(); Assert.Equal(faktor, c.TransformToVisual(f)!.Value.M11, 3); Assert.True(c.Pixel(Netzplan.NameGroesse) >= 11.99, $"{c.Pixel(Netzplan.NameGroesse):0.0} px"); c.Zoom(1.2); c.Einpassen(); Settle(); }
        finally { f.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0823k 24: Netzrechner zählt den Router mit – 254 Geräte brauchen ein /23, die Spalte „mit Router“ zeigt 255")]
    public void Rechner_mit_router()
    {
        var (w, _, _) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            w.Show(NP); w.ProgramNew(NP, "beispiel"); w.Show(NP); Settle(); void Tippe(string n, string v) { var x = w.Find<TextBox>(n); x.Focus(); x.Text = v; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
            RealClick(w, w.Find<Button>("prog-cmd-np-v-2")); Settle(); Tippe("np-r-netz", "10.0.0.0/22"); Tippe("np-r-bedarf", "Halle 254"); var t = w.GetLogicalTexts().ToList(); Assert.Contains("mit Router", t); Assert.Contains("255", t); Assert.Contains("10.0.0.0/23", t);
            Tippe("np-r-bedarf", "Halle 253"); t = [.. w.GetLogicalTexts()]; Assert.Contains("10.0.0.0/24", t);
        }
        finally { w.Close(); }
    }
}
