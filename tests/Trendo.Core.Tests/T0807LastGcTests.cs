using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0807 (Wackler 2, Korrekturrunden): Die erste Fassung schrieb GC-Pausen über 15 % der Dauer als „fremd“ gut. Die Gegenprüfung zeigte:
/// <c>GC.GetTotalPauseDuration()</c> ist prozessweit – auch Pausen, die der Prüfling SELBST verursacht, wurden gutgeschrieben, ein Allokations-Rückschritt
/// blieb grün (Basis 521 ms, Grenze 2500 ms; mit 34–36 Mio. zusätzlichen langlebigen Objekten 2571–3274 ms bei 48–58 % GC-Anteil, Grenze mit Gutschrift
/// 3495–3613 ms). Eigene und fremde Pausen lassen sich im selben Prozess nicht trennen. Darum: keine GC-Gutschrift; der Fräs-Zeittest läuft in der nicht
/// parallelen Sammlung „T0747 Zeitmessung“ und begrenzt im selben Lauf den Speicherumsatz des Prüflings (T0747_Fix5FuenftePruefung.Many_circles_fast).
/// Korrekturrunde 2: Die Live-Nachstellung des Rückschritts ist gestrichen (ihre Grenze kam aus der Messung selbst und wackelte unter Fremdlast); dieselbe
/// Aussage belegt dieser Test mit den Zahlen der Gegenprüfung deterministisch.</summary>
public class T0807LastGc
{
    [Fact(DisplayName = "T-0807 Gegenprüfung: eigene GC-Pausen über 15 % (z. B. 58 %) verlängern die Grenze nicht – nur der gemessene Lastfaktor zählt")]
    public void Eigene_gc_pausen_ohne_gutschrift()
    {
        // Zahlen der Gegenprüfung: Rückschritt 3274 ms mit 58 % GC-Pausen gegen 2500 ms – die erste Fassung hätte 3613 ms erlaubt (verdeckt)
        var m = new Lastmessung.Messung(3274, 1.0, 70, 70, 0, 0.58 * 3274, 4_000_000_000, 3);
        Assert.Equal(2500, m.Grenze(2500), 6);
        Assert.False(m.Ms < m.Grenze(2500), $"{m}");
        // und der untere Rand der Gegenprüfung: 2571 ms mit 48 % Pausen
        var u = new Lastmessung.Messung(2571, 1.0, 70, 70, 0, 0.48 * 2571, 3_000_000_000, 2);
        Assert.False(u.Ms < u.Grenze(2500), $"{u}");
        // Pausen ändern die Grenze nie, nur der Lastfaktor (Katalogfall 0.9.124)
        var f = new Lastmessung.Messung(162_000, 1.20, 70, 70, 0.53, 53_000);
        Assert.Equal(144_000, f.Grenze(120_000), 6);
        Assert.Equal(f.Grenze(120_000), (f with { GcPauseMs = 0 }).Grenze(120_000), 6);
    }
}
