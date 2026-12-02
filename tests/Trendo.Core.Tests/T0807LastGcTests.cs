using System.Diagnostics;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0807 (Wackler 2, Korrekturrunde): Die erste Fassung schrieb GC-Pausen über 15 % der Dauer als „fremd“ gut. Die Gegenprüfung zeigte:
/// <c>GC.GetTotalPauseDuration()</c> ist prozessweit – auch Pausen, die der Prüfling SELBST verursacht, wurden gutgeschrieben, ein Allokations-Rückschritt
/// blieb grün (Basis 521 ms, Grenze 2500 ms; mit 34–36 Mio. zusätzlichen langlebigen Objekten 2571–3274 ms bei 48–58 % GC-Anteil, Grenze mit Gutschrift
/// 3495–3613 ms). Eigene und fremde Pausen lassen sich im selben Prozess nicht trennen. Darum jetzt: keine GC-Gutschrift; die Zeittests der Fräsbahnen laufen
/// in der nicht parallelen Sammlung „T0747 Zeitmessung“ (dort laufen keine anderen Tests im Prozess, deren Speicher Pausen verursachen könnte), und ein
/// eigener Allokationstest begrenzt den Speicherumsatz des Prüflings.</summary>
[Collection("T0747 Zeitmessung")]
public class T0807LastGc(ITestOutputHelper log)
{
    static long Rechnen(int n) { ulong x = 88172645463325252UL; for (var i = 0; i < n; i++) { x ^= x << 13; x ^= x >> 7; x ^= x << 17; } return (long)(x & 1); }

    /// <summary>Gleiche Rechenarbeit – optional mit zusätzlichen langlebigen Objekten (der Rückschritt der Gegenprüfung).</summary>
    static void Arbeit(int zusaetzlicheObjekte)
    {
        var halten = new List<object>(zusaetzlicheObjekte);
        var sink = 0L;
        for (var k = 0; k < 20; k++)
        {
            sink += Rechnen(10_000_000);
            for (var i = 0; i < zusaetzlicheObjekte / 20; i++) halten.Add(new byte[8]);
        }
        GC.KeepAlive(halten); GC.KeepAlive(sink);
    }

    [Fact(DisplayName = "T-0807 Gegenprüfung: Prüfling legt zusätzlich 35 Mio. langlebige Objekte an – der GC-lastige Rückschritt bleibt rot")]
    public void Pruefer_reproduktion_bleibt_rot()
    {
        var ruhig = Lastmessung.Best(3, () => Arbeit(0), parallel: false);
        var sw = Stopwatch.StartNew();
        var m = Lastmessung.Measure(() => Arbeit(35_000_000), parallel: false);
        var anteil = m.Ms > 0 ? m.GcPauseMs / m.Ms : 0;
        // Lage wie in der Gegenprüfung (2571–3274 ms gegen 2500 ms): der Rückschritt liegt ÜBER der Grenze, aber um weniger als die Pausen über 15 %,
        // die die erste Fassung gutgeschrieben hätte – genau dann verdeckte sie ihn. Grenze = Dauer − halbe frühere Gutschrift (mindestens 2 × ruhig).
        var frueher = Math.Max(0, m.GcPauseMs - 0.15 * m.Ms);
        var limit = (long)Math.Max(2 * ruhig.Ms, m.Ms - Math.Max(1, frueher / 2));
        log.WriteLine($"ruhig {ruhig}; Rückschritt {m}; GC-Anteil {anteil:P0}; Grenze {limit} ms × {m.Faktor:0.00} = {m.Grenze(limit):0} ms; gesamt {sw.ElapsedMilliseconds} ms");
        GC.Collect(); // die 35 Mio. Objekte nicht in die nächsten Zeittests mitnehmen
        Assert.True(anteil > 0.15, $"Nachstellung ohne Aussage: GC-Anteil nur {anteil:P0} – der Fall „eigene Pausen über 15 %“ trat nicht ein");
        Assert.True(m.Ms > 2 * ruhig.Ms, $"Nachstellung ohne Aussage: Rückschritt {m.Ms} ms nicht deutlich über ruhig {ruhig.Ms} ms");
        Assert.True(m.Ms >= m.Grenze(limit), $"Allokations-Rückschritt verdeckt: {m} – Grenze {m.Grenze(limit):0} ms");
    }

    [Fact(DisplayName = "T-0807: Speicherumsatz der Fräsbahnen für 50 001 Kreise höchstens 35 GB und GC-Pausen höchstens 30 % (allein gemessen; nicht parallel)")]
    public void Fraesbahnen_speicherumsatz_begrenzt()
    {
        // Gleiche Zeichnung wie T0747_Fix5FuenftePruefung.Many_circles_fast (50 000 Kreise r = 3 im 10-mm-Raster + ein Doppel)
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        string Kreis(double x, double y) => $"0\nCIRCLE\n8\n0\n10\n{x.ToString(inv)}\n20\n{y.ToString(inv)}\n30\n0\n40\n3\n";
        var sb = new System.Text.StringBuilder("0\nSECTION\n2\nHEADER\n9\n$INSUNITS\n70\n4\n0\nENDSEC\n0\nSECTION\n2\nENTITIES\n");
        for (var i = 0; i < 50_000; i++) sb.Append(Kreis(i % 250 * 10, i / 250 * 10));
        sb.Append(Kreis(0, 0)).Append("0\nENDSEC\n0\nEOF\n");
        var cs = CncCam.Contours(Trendo.Core.Cad.CadDxf.Parse(sb.ToString()).Drawing);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var a0 = GC.GetTotalAllocatedBytes(true); var p0 = GC.GetTotalPauseDuration(); var sw = Stopwatch.StartNew();
        var r = CncCam.Generate(cs, new CamSettings { ToolD = 1, Depth = 1, StepDown = 1 });
        var ms = sw.ElapsedMilliseconds; var bytes = GC.GetTotalAllocatedBytes(true) - a0; var pause = (GC.GetTotalPauseDuration() - p0).TotalMilliseconds;
        log.WriteLine($"50 001 Kreise: {r.Paths.Count} Bahnen in {ms} ms, allokiert {bytes / 1048576.0:0} MB, GC-Pausen {pause:0} ms ({pause / Math.Max(1, ms):P0})");
        Assert.Equal(50_000, r.Paths.Count);
        // Gemessen T-0807: vorher 48 261 MB, nach dem Allokations-Fix 29 246–29 336 MB; 35 GB lässt ~20 % Spielraum (Laufzeit-Schwankungen von .NET),
        // fängt aber einen Rückschritt auf das alte Maß sicher ab.
        Assert.True(bytes <= 35L * 1024 * 1024 * 1024, $"Speicherumsatz {bytes / 1048576.0:0} MB über 35 GB (gemessen 29,3 GB)");
        // Allein 9–12 % GC-Anteil gemessen; die Gegenprüfung (zusätzliche langlebige Objekte) lag bei 48–58 %.
        Assert.True(pause <= 0.30 * ms, $"GC-Pausen {pause:0} ms = {pause / Math.Max(1, ms):P0} der Dauer (allein gemessen 9–12 %)");
    }

    [Fact(DisplayName = "T-0807 Gegenprüfung: eigene GC-Pausen über 15 % (z. B. 58 %) verlängern die Grenze nicht – nur der gemessene Lastfaktor zählt")]
    public void Eigene_gc_pausen_ohne_gutschrift()
    {
        var m = new Lastmessung.Messung(3274, 1.0, 70, 70, 0, 0.58 * 3274, 4_000_000_000, 3);
        Assert.Equal(2500, m.Grenze(2500), 6);
        Assert.False(m.Ms < m.Grenze(2500), $"{m}");
        var f = new Lastmessung.Messung(162_000, 1.20, 70, 70, 0.53, 53_000);
        Assert.Equal(144_000, f.Grenze(120_000), 6); // auch hohe Pausen werden nicht gutgeschrieben
    }
}
