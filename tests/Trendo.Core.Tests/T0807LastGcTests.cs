using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0807 (Wackler 2): <c>T0747_Fix5FuenftePruefung.Many_circles_fast</c> lief im Katalog 0.9.124 162 s (Grenze 120 s × 1,20; Fremdlast 53 %,
/// GC-Pausen 53 s), allein 23–26 s mit 2–3 s Pausen. Zwei Ursachen: (1) der Prüfling allokierte selbst übermäßig (48 GB für 50 001 Kreise – im Programm
/// auf 29 GB gesenkt, gleicher G-Code), (2) Pausen der Speicherbereinigung für Speicher paralleler Tests im selben Prozess. (2) wird jetzt fair
/// eingerechnet: nur Pausen ÜBER dem allein gemessenen eigenen Anteil, insgesamt höchstens Grenze × MaxFaktor (4).</summary>
public class T0807LastGc(ITestOutputHelper log)
{
    static Lastmessung.Messung M(long ms, double faktor, double gc, double? eigen) => new(ms, faktor, 70, 70, 0.5, gc, 0, 0, eigen);

    [Fact(DisplayName = "T-0807: Katalogfall 162 s mit 53 s GC-Pausen – mit eigenem Anteil 15 % zählen 28,7 s als fremd (grün); ohne Angabe wie bisher (rot)")]
    public void Katalogfall()
    {
        var mit = M(162_000, 1.20, 53_000, 0.15); var ohne = M(162_000, 1.20, 53_000, null);
        log.WriteLine($"mit: {mit} → Grenze {mit.Grenze(120_000):0}; ohne: {ohne} → Grenze {ohne.Grenze(120_000):0}");
        Assert.Equal(53_000 - 0.15 * 162_000, mit.FremdGcMs, 6);
        Assert.Equal(120_000 * 1.20 + 28_700, mit.Grenze(120_000), 6);
        Assert.True(mit.Ms < mit.Grenze(120_000));
        Assert.Equal(0, ohne.FremdGcMs);
        Assert.Equal(120_000 * 1.20, ohne.Grenze(120_000), 6); // unverändert gegenüber T-0804
        Assert.False(ohne.Ms < ohne.Grenze(120_000));
    }

    [Fact(DisplayName = "T-0807: Rückschritt bleibt rot – mehr Rechenzeit ohne fremde GC-Pausen wird nie gutgeschrieben; eigene Pausen bis zum Anteil zählen voll")]
    public void Rueckschritt_bleibt_rot()
    {
        // dreifache Rechenzeit, Pausen genau im eigenen Anteil: keine Gutschrift
        var r = M(3 * 25_000, 1.0, 0.15 * 75_000, 0.15);
        Assert.Equal(0, r.FremdGcMs, 6);
        Assert.False(r.Ms < r.Grenze(30_000), $"Rückschritt verdeckt: {r}");
        // Gutschrift nur in Höhe der fremden Pausen: Dauer ohne diese Pausen über der Grenze bleibt rot
        var g = M(200_000, 1.0, 60_000, 0.15);
        Assert.True(g.Ms - g.FremdGcMs >= 120_000);
        Assert.False(g.Ms < g.Grenze(120_000), $"{g}");
    }

    [Fact(DisplayName = "T-0807: höchstens Grenze × MaxFaktor (4) – auch bei riesigen GC-Pausen")]
    public void Begrenzt()
    {
        var m = M(1_000_000, 3.5, 900_000, 0.15);
        Assert.Equal(120_000 * Lastmessung.MaxFaktor, m.Grenze(120_000), 6);
        Assert.Equal(4, Lastmessung.MaxFaktor);
    }
}
