namespace Trendo.Core.Spiele.Pixel;

// Von Hand gesetzte Pixelbilder der Vorlagen (eigene Zeichnungen). Ein Zeichen = eine Farbe der Palette; bei „true“ wird die linke Hälfte gespiegelt.
public static partial class PixelVorlagen
{
    const string HeldKopf = """
        ....000000......
        ...0GGGGGG00....
        ..0GG1GGGGG10...
        ..0HHHHHHHH110..
        ..00EFFFFFF000..
        ...0EFF0FF0F0...
        ...0EFF0FF0F0...
        ...0EFFFFFFF0...
        """;
    static PixelBild HeldSteht() => B("held", "Held", 16, 16, 2, Px(16, 16, HeldKopf + "\n" + """
        ....0EFFFFF0....
        ...00IIIII00....
        ..0J0IIIIII0....
        ..0F0IIIIIF0....
        ...00777770.....
        ...0770.0770....
        ...0DD0.0DD0....
        ...00000.0000...
        """), Px(16, 16, "................\n" + HeldKopf + "\n" + """
        ...00IIIII00....
        ..0J0IIIIII0....
        ..0F0IIIIIF0....
        ...00777770.....
        ...0770.0770....
        ...0DD0.0DD0....
        ...00000.0000...
        """));
    static PixelBild HeldLauf() => B("held-lauf", "Held läuft", 16, 16, 10, Px(16, 16, HeldKopf + "\n" + """
        ....0EFFFFF0....
        ...00IIIII00....
        ..0F0JIIIII0....
        ...00IIIIIIF0...
        ....0777770.....
        ..007700077000..
        ..0DD0...00DD0..
        ..000.....0000..
        """), Px(16, 16, "................\n" + HeldKopf + "\n" + """
        ....0IIIII0.....
        ...0JJIIII0.....
        ...0FFIIII0.....
        ....077770......
        ....077770......
        ....0DDDD0......
        ....0000000.....
        """), Px(16, 16, HeldKopf + "\n" + """
        ....0EFFFFF0....
        ...00IIIII00....
        ...0IJIIIIIF0...
        ...0F0IIII00....
        ....0777770.....
        ...0770.07700...
        .00DD0...0DD0...
        .0000....0000...
        """), Px(16, 16, "................\n" + HeldKopf + "\n" + """
        ....0IIIII0.....
        ....0IIIJJ0.....
        ....0IIIFF0.....
        ....077770......
        ....077770......
        ....0DDDD0......
        ....0000000.....
        """));
    static PixelBild HeldSprung() => B("held-sprung", "Held springt", 16, 16, 0, Px(16, 16, HeldKopf + "\n" + """
        .0.0EFFFFFF0.0..
        0F00IIIIII00F0..
        .0JJIIIIIIII0...
        ..00IIIIII00....
        ...07777770.....
        ..07700007700...
        ..0DD0...0DD0...
        ..000.....00....
        """));

    static string Muenze(int n) => Px(16, 16, n switch
    {
        0 => """
        .....000
        ...00GGG
        ..0GG11G
        ..0G1GGG
        .0GG1GHH
        .0G1GGHG
        .0G1GGHG
        .0GGGGHG
        .0GGGGHH
        ..0GGGGG
        ..0HGGGG
        ...00HHH
        .....000
        """,
        1 => """
        ......00
        .....0GG
        ....0G1G
        ....0G1G
        ....01GH
        ....01GH
        ....01GH
        ....0GGH
        ....0GGH
        ....0GGG
        ....0HGG
        .....0HH
        ......00
        """,
        _ => """
        ......00
        ......01
        ......0G
        ......0G
        ......0G
        ......0G
        ......0G
        ......0G
        ......0H
        ......0H
        ......0H
        ......0H
        ......00
        """,
    }, true);

    static string Igel(int n) => Px(16, 16, """
        .....0.0.0......
        ...0.0D0D0D0....
        ..0D0DCDCDC00...
        .0DCDCDCDCDCD0..
        .0CDCDCDCDCDC0..
        0DCDCDCDCDFFFF0.
        0CDCDCDCDFF0FFF0
        0DCDCDCDFFFFFF00
        .0CDCDCFFFFFFF0.
        ..0000000000000.
        """ + (n == 1 ? "\n..0E0....0E0....\n..00.....00....." : "\n...0E0..0E0.....\n....00...00....."));
    static string Kaefer(int n) => Px(16, 16, (n == 1 ? "..1111\n.144441\n..14441\n....111" : ".......\n.......\n..11111\n.144441") + "\n" + """
        ....0000
        ...0IIII
        ..0II0II
        .0III0IJ
        .0IIIIIJ
        .00I0IIJ
        ..01100J
        ..010000
        ...00..0
        """, true);
    static readonly string Feder = Px(16, 16, """
        00000000
        0IIIIIII
        0JJJJJJJ
        00000000
        ....0444
        ..044...
        ....0444
        ..044...
        00000000
        03333333
        00000000
        """, true);
    static readonly string HerzBild = Px(16, 16, """
        ...000..
        ..0III00
        .0I1IIII
        .0I1IIII
        .0IIIIII
        .0JIIIII
        ..0JIIII
        ...0JIII
        ....0JII
        .....0JI
        ......0J
        .......0
        """, true);
    static char Laub(int x, int y) => R(x / 2, y / 2, 12) < 50 ? 'A' : R(x, y, 13) < 40 ? '8' : '9';
    static string Laterne(bool hell) => Mal(16, 32, (x, y) =>
    {
        if (x is 7 or 8 && y < 2) return '0';
        if (y > 29 && x is >= 5 and <= 10) return '0';
        if (x is 7 or 8 && y >= 13) return x == 7 ? 'D' : 'T';
        if (y is < 2 or > 12 || x is < 4 or > 11) return '.';
        if (y is 2 or 12 || x is 4 or 11) return '0';
        if (y == 3) return 'H';
        var d = Math.Abs(x - 7.5) + Math.Abs(y - 8) * 0.8;
        return d < (hell ? 2.6 : 1.8) ? '1' : d < (hell ? 4 : 3.2) ? 'G' : 'K';
    });
    static string Fahne(int n) => Mal(16, 32, (x, y) =>
    {
        if (x is 2 or 3) return y == 0 ? 'G' : y > 30 ? '0' : x == 2 ? '4' : '2';
        var v = y - 2 - (int)Math.Round(Math.Sin((x + n * 4) * 0.55) * 1.2);
        return x is > 3 and < 15 && v is >= 0 and <= 10 ? v is 0 or 10 || x == 14 ? '0' : ((x - 4) / 3 + v / 4) % 2 == 0 ? 'G' : 'J' : '.';
    });

    static string Kristall(int n) => Px(16, 16, n == 0 ? """
        .......0
        ......01
        .....01Q
        ....01QQ
        ...01QQQ
        ...0QQQQ
        ...0QQQR
        ...0QQRR
        ...0QRRQ
        ....0RRQ
        .....0RQ
        ......0R
        .......0
        """ : """
        .......0
        ......0Q
        .....0QQ
        ....0QQ1
        ...0QQ11
        ...0QQ1Q
        ...0QQQR
        ...0QQRR
        ...0QRR1
        ....0RRQ
        .....0RQ
        ......0R
        .......0
        """, true);
    static readonly string SchluesselBild = Px(16, 16, """
        ....0000........
        ...0GGGG0.......
        ..0G1..HG0......
        ..0G....G0......
        ..0GG..HG0......
        ...0GGGH0.......
        ....0GH0........
        .....0GH0.......
        ......0GH000....
        .......0GHGG0...
        ........0GH0....
        .........0GGG0..
        ..........000...
        """);
    static readonly string TorBild = Px(16, 16, """
        00000000
        0CCDCCDC
        0CCDCCDC
        0CCDCCDC
        0CCDCCDC
        02222222
        03333333
        0CCDCCGG
        0CCDCG00
        0CCDCGG0
        02222GGG
        03333333
        0CCDCCDC
        0CCDCCDC
        0TTTTTTT
        00000000
        """, true);
    static readonly string SchildBild = Px(16, 16, """
        00000000
        0EEEEEEE
        0E0E00E0
        0EEEEEEE
        0E00E0E0
        0CCCCCCC
        00000000
        ......0C
        ......0C
        .....000
        """, true);
    static readonly string TruheBild = Px(16, 16, """
        ..000000
        .0GCCCCC
        0GCCCCCC
        0GCCCCCC
        0HHHHHHG
        00000001
        0GGGGGG0
        0GCCCCG0
        0GCCCCCG
        0GCCCCCC
        0HDDDDDD
        00000000
        """, true);
    static string Schleim(int n) => Px(16, 16, (n == 1 ? "" : ".....000\n") + """
        ....0QQQ
        ...0Q1QQ
        ..0Q1QQQ
        ..0QQ0QQ
        .0QQQ0QQ
        .0QQQQQQ
        .0RQQQQ0
        .0RRQQQQ
        ..0RRRRR
        ...00000
        """, true);
    static string Geist(int n) => Px(16, 16, """
        .....000
        ...00111
        ..011111
        ..011111
        .0111001
        .0111001
        .0111111
        .0411110
        .0411111
        .0441111
        .0441111
        """ + (n == 1 ? "\n.0440411\n..00.041\n.....00." : "\n.0404411\n..0.0440\n......00"), true);
    static string Funke(int n) => Px(8, 8, n == 0 ? "...GG...\n..G11G..\n.G1111G.\nG111111G\nG111111G\n.G1111G.\n..G11G..\n...GG..." : "........\n...K....\n..KGGK..\n.KG11G..\n..G11GK.\n..KGGK..\n....K...\n........");

    static string Schiff(int n) => Px(16, 16, """
        .......0
        ......01
        ......01
        .....014
        .....01Q
        .....01R
        ..0.0114
        .0I00114
        .0I0I114
        .01I4114
        .0144112
        .0224412
        .0330322
        ..0..030
        """ + (n == 1 ? "\n......KG\n.......K" : "\n......G1\n......KG"), true);
    static string Qualle(int n) => Px(16, 16, """
        .....000
        ...00NNN
        ..0NN1NN
        .0NN1NNN
        .0NNNNNN
        .0NL0NNN
        .0LL0LNN
        .0LLLLLL
        ..000000
        """ + (n == 0 ? "\n..0L.0L.\n..0L0.0L\n...L..0L\n...0..L0" : "\n...L0.L0\n..0L..L0\n..L0.0L.\n..0...0."), true);
    static readonly string JaegerBild = Px(16, 16, """
        0......0
        0I0..00I
        0II00IIJ
        0IIJIIIJ
        0JII0GGI
        0JJI0G1G
        .0JI0GGG
        .0JJI00J
        ..0JIIIJ
        ..00JIJJ
        ...0.0JJ
        ......0J
        .......0
        """, true);
    static string Waechter(int n) => Px(32, 32, """
        ..............00
        ............0033
        ...........03344
        ..........033444
        ....00...0334411
        ...0330.03344111
        ...0343003344000
        ..03344033440III
        ..0334433440IIKK
        ..03344434400KGG
        .033444444400G11
        .033422444400G11
        .03320024440IKGG
        03320KK02440IIKK
        03320KI024440III
        0332200224444000
        0333222244444444
        0333333244332222
        .033333344322222
        .0MLLLM334420000
        .0MLLLM3344403QQ
        ..0MMM03344403QR
        ..0333003344420Q
        ..02220003344422
        """ + (n == 0 ? "\n...0220.03334444\n...0IK0..0333333\n....00....000333\n.............000" : "\n...0220.03334444\n...0KG0..0333333\n...0IK0...000333\n....00.......000"), true);
}
