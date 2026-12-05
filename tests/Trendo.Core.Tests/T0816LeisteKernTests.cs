using Trendo.Core.Shell;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0816 (Design-Etappe A): Fenster bleiben über der Leiste, Schrift auf Gold ist lesbar (WCAG 2.2 AA, gemessen).</summary>
public class T0816LeisteKern
{
    [Fact(DisplayName = "T-0816 D1: neue Fenster reichen nie unter die Leiste (Y + H ≤ Fläche), auch das zehnte nicht")]
    public void Fenster_bleiben_ueber_der_Leiste()
    {
        var m = new WindowManager { AreaW = 1000, AreaH = 600 };
        for (var i = 0; i < 10; i++) m.Open("w" + i, "p", "Fenster " + i);
        foreach (var w in m.Stack)
        {
            var (_, y, _, h) = m.Rect(w);
            Assert.True(y >= 0 && y + h <= m.AreaH + 0.01, $"{w.Title}: Y {y} + H {h} = {y + h} > {m.AreaH}");
        }
        // Fläche wird kleiner (Leiste wächst, Größe 130 %): nicht verschobene Fenster bleiben darüber
        m.Resize(800, 420);
        foreach (var w in m.Stack) Assert.True(w.Y + w.H <= 420.01, $"{w.Title} nach dem Verkleinern: {w.Y + w.H}");
    }

    [Fact(DisplayName = "T-0816 D1: selbst verschobene Fenster behalten ihre Lage – nur die Titelleiste muss erreichbar bleiben, die Höhe passt immer in die Fläche")]
    public void Verschobene_Fenster_bleiben_wo_sie_sind()
    {
        var m = new WindowManager { AreaW = 1000, AreaH = 600 };
        var w = m.Open("a", "a", "A").Window;
        m.Move("a", 0, 200);
        Assert.True(w.Moved);
        Assert.True(w.Y > 0 && w.Y <= 600 - WindowManager.TitleBar);
        Assert.True(w.H <= m.AreaH);
    }

    [Fact(DisplayName = "T-0816 (Gegenprüfung S9): ein verschobenes Fenster behält genau seine Lage – auch wenn es unten über die Fläche ragt und nach einem Resize")]
    public void Verschoben_bleibt_auch_nach_Resize()
    {
        var m = new WindowManager { AreaW = 1000, AreaH = 600 };
        var w = m.Open("a", "a", "A").Window;
        m.Move("a", 30, 200);
        var (x, y) = (w.X, w.Y);
        Assert.True(y + w.H > m.AreaH, "Vorbedingung: das Fenster ragt unten über die Fläche");
        m.Resize(1000, 600);
        Assert.Equal((x, y), (w.X, w.Y));
        m.Resize(1200, 700);
        Assert.Equal((x, y), (w.X, w.Y));
    }

    [Theory(DisplayName = "T-0816 D2: Schrift auf Gold und den anderen Akzenten erreicht mindestens 4,5 : 1")]
    [InlineData("#B38B22")] [InlineData("#C9A227")] [InlineData("#FFD400")] [InlineData("#B8901C")]
    [InlineData("#2F86F6")] [InlineData("#22C3A6")] [InlineData("#8B5CF6")] [InlineData("#F472B6")] [InlineData("#F59E0B")] [InlineData("#22C55E")]
    public void Schrift_auf_Akzent_ist_lesbar(string accent)
    {
        var fg = A11y.TextOn(accent);
        Assert.True(A11y.Contrast(fg, accent) >= 4.5, $"{fg} auf {accent}: {A11y.Contrast(fg, accent):0.00} : 1");
    }

    [Fact(DisplayName = "T-0816 D2: auf Gold steht dunkle Schrift (weiß läge bei nur etwa 2,4 bis 3,1 : 1)")]
    public void Auf_Gold_dunkel()
    {
        Assert.Equal(A11y.OnAccentDark, A11y.TextOn("#B38B22"));
        Assert.True(A11y.Contrast("#FFFFFF", "#B38B22") < 4.5); // Beleg für den alten Zustand
    }

    [Fact(DisplayName = "T-0816 D4: ruhiger Standard-Hintergrund „Graphit“ mit Gold; die bisherigen Hintergründe bleiben wählbar und werden nicht still zurückgesetzt")]
    public void Ruhiger_Standard_Hintergrund()
    {
        var s = new UserSettings();
        Assert.Equal("graphit", s.Wallpaper);
        Assert.Equal("graphit", s.CurrentWallpaper(DateTime.Now));
        Assert.Equal("#C9A227", UserSettings.AccentFor("graphit"));
        foreach (var old in new[] { "gold-orbit", "orbit", "abendrot", "bergsee-nacht", "polarlicht", "wellen", "morgen" })
        {
            s.Wallpaper = old;
            Assert.Equal(old, s.CurrentWallpaper(DateTime.Now)); // „Gold-Orbit“ fiel bisher jede Minute auf „Orbit“ zurück
        }
    }
}
