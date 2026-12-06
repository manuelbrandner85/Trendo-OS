using Trendo.Core.Business.Produktfoto;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820i (Sichtprüfung der Hauptsitzung): Im Ergebnis steht das Produkt samt Schatten vollständig im Bild und nie bündig am Rand –
/// für jede Shop-Vorgabe, auch für hohe schmale und flache breite Motive und bei der höchsten einstellbaren Füllung.</summary>
public class T0820iProduktfotoRand
{
    const double RandMin = 0.03; // Mindestabstand je Kante (Anteil der Bildseite)

    /// <summary>Foto 300 × 300 auf Grau mit einem Motiv (Rechteck bzw. Vase) und der passenden Maske.</summary>
    static (Rgba Foto, byte[] Maske) Motiv(string form)
    {
        const int n = 300;
        var foto = Rgba.Fill(n, n, 230, 229, 224); var m = new byte[n * n];
        bool Drin(int x, int y) => form switch
        {
            "hoch" => x >= 140 && x < 160 && y >= 20 && y < 280,           // 1 : 13, z. B. Flasche
            "breit" => x >= 10 && x < 290 && y >= 140 && y < 165,          // 11 : 1, z. B. Lineal
            _ => (x >= 130 && x < 170 && y >= 30 && y < 120) || Math.Pow((x - 150) / 60.0, 2) + Math.Pow((y - 190) / 80.0, 2) <= 1, // Vase mit Hals
        };
        for (var y = 0; y < n; y++)
            for (var x = 0; x < n; x++)
                if (Drin(x, y)) { var o = (y * n + x) * 4; foto.Px[o] = 38; foto.Px[o + 1] = 78; foto.Px[o + 2] = 140; m[y * n + x] = 255; }
        return (foto, m);
    }

    /// <summary>Rahmen aller Pixel, die sichtbar (≥ 8 Stufen) vom Hintergrund abweichen – Motiv und Schatten.</summary>
    static (int X, int Y, int W, int H) Sichtbar(Rgba b, (byte R, byte G, byte B, byte A) hg)
    {
        int x0 = b.W, y0 = b.H, x1 = -1, y1 = -1;
        for (var y = 0; y < b.H; y++)
            for (var x = 0; x < b.W; x++)
            {
                var (r, g, bl, a) = b.At(x, y);
                if (Math.Max(Math.Max(Math.Abs(r - hg.R), Math.Abs(g - hg.G)), Math.Max(Math.Abs(bl - hg.B), Math.Abs(a - hg.A))) < 8) continue;
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
            }
        Assert.True(x1 >= 0, "kein Motiv im Ergebnis");
        return (x0, y0, x1 - x0 + 1, y1 - y0 + 1);
    }

    static void PruefeRand(FotoEinstellung e, string form)
    {
        var (foto, m) = Motiv(form);
        var bild = Produktfoto.Zusammensetzen(foto, m, e);
        var v = Produktfoto.Wirksam(e);
        var box = Sichtbar(bild, Produktfoto.HintergrundFarbe(e, v));
        double mx = bild.W * RandMin - 1, my = bild.H * RandMin - 1;
        var wo = $"{v.Id} {bild.W}×{bild.H}, {form}, Schatten {e.Schatten}, Füllung {(e.Fuellung == 0 ? "Vorgabe" : e.Fuellung + " %")}: sichtbar {box}";
        Assert.True(box.X >= mx, "links zu knapp – " + wo);
        Assert.True(box.Y >= my, "oben zu knapp – " + wo);
        Assert.True(bild.W - (box.X + box.W) >= mx, "rechts zu knapp – " + wo);
        Assert.True(bild.H - (box.Y + box.H) >= my, "unten zu knapp – " + wo);
    }

    public static TheoryData<string, string, string, int> Faelle()
    {
        var d = new TheoryData<string, string, string, int>();
        foreach (var vg in new[] { "amazon", "ebay", "etsy", "shopify" })
            foreach (var form in new[] { "hoch", "breit", "vase" })
            {
                d.Add(vg, form, "boden", 0);   // Füllung der Vorgabe
                d.Add(vg, form, "weich", 98);  // höchste Füllung, die die Oberfläche früher annahm
            }
        return d;
    }

    [Theory(DisplayName = "T-0820i Produktfoto: Motiv und Schatten halten zu jeder Kante mindestens 3 % Abstand (alle Shop-Vorgaben, hohe/breite Motive)")]
    [MemberData(nameof(Faelle))]
    public void Nie_buendig_am_rand(string vorgabe, string form, string schatten, int fuellung) =>
        PruefeRand(new FotoEinstellung { Vorgabe = vorgabe, Schatten = schatten, Fuellung = fuellung }, form);

    [Theory(DisplayName = "T-0820i Produktfoto: eigene Vorgabe quer und hoch – nie bündig, auch bei 98 % und jedem Schatten")]
    [InlineData(800, 400)]
    [InlineData(400, 800)]
    public void Eigene_vorgabe_nie_buendig(int w, int h)
    {
        foreach (var form in new[] { "hoch", "breit", "vase" })
            foreach (var schatten in new[] { "kein", "weich", "boden" })
                foreach (var f in new[] { 0, 98 })
                    PruefeRand(new FotoEinstellung { Vorgabe = "eigen", EigenBreite = w, EigenHoehe = h, Schatten = schatten, Fuellung = f, SchattenStaerke = 100 }, form);
    }

    [Fact(DisplayName = "T-0820i Produktfoto: Füllung der Vorgabe bleibt (Amazon 85 %), das Motiv steht mittig")]
    public void Fuellung_der_vorgabe_bleibt()
    {
        var (foto, m) = Motiv("vase");
        var bild = Produktfoto.Zusammensetzen(foto, m, new FotoEinstellung { Vorgabe = "amazon", Schatten = "kein" });
        var box = Sichtbar(bild, (255, 255, 255, 255));
        Assert.InRange(box.H / 2000.0, 0.84, 0.86);
        Assert.InRange(box.Y - (2000 - box.Y - box.H), -3, 3); // oben und unten gleich viel Rand
        Assert.DoesNotContain(Produktfoto.Pruefen(bild, Produktfoto.VorgabeOf("amazon")), b => b.Fehler);
    }
}
