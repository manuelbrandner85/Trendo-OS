namespace Trendo.Core.Spiele.Pixel;

/// <summary>Das laufende Spiel: feste Schritte (60 je Sekunde), nur ganze Zahlen, eigener Zufall. Gleiche Eingaben ergeben immer denselben Verlauf.
/// Der Ablauf ist Zeile für Zeile auch in spiel.js und spiel.gd umgesetzt (<see cref="PixelExport"/>); Vergleichsläufe prüfen <see cref="Summe"/> je Schritt.</summary>
public sealed class PixelLauf
{
    public const int Links = 1, Rechts = 2, Hoch = 4, Runter = 8, A = 16, B = 32;
    const int MaxObj = 400;
    public sealed class Obj { public int A, X, Y, VX, VY, L, T, R, An, Weg, Ber, Von, HX, HY; public Obj Kopie() => (Obj)MemberwiseClone(); }

    public readonly PixelDaten D;
    public int Modus, Lv, T, X, Y, VX, VY, Blick, RX, RY, Coy, Buf, Halt, Inv, Leben, Punkte, SX, SY, KX, KY, Scroll, TextNr, TextT, Alt, Zufall, Pause, Klang, Weiter, Fall;
    public int[] Sam; public int[] Einmal; int[] _hat;
    public List<Obj> O = [];
    readonly bool[] _sprung, _trifft; readonly bool _fest; bool _stoss;
    PixelDaten.Level L;

    public PixelLauf(PixelDaten d)
    {
        D = d; Leben = d.Spieler[7]; Zufall = 4711; TextNr = -1;
        Sam = new int[d.Arten.Length]; _hat = new int[d.Arten.Length]; Einmal = new int[d.Regeln.Length];
        _sprung = new bool[d.Arten.Length]; _trifft = new bool[d.Arten.Length];
        _fest = d.Arten.Any(a => a[4] == 1);
        foreach (var r in d.Regeln) { if (r[0] == 2) _sprung[r[1]] = true; if (r[0] == 3) _trifft[r[1]] = true; }
        L = d.Levels[0]; Lade(0);
    }
    PixelLauf(PixelLauf q)
    {
        D = q.D; L = q.L; _fest = q._fest; _sprung = q._sprung; _trifft = q._trifft;
        (Modus, Lv, T, X, Y, VX, VY, Blick, RX, RY, Coy, Buf, Halt, Inv, Leben, Punkte) = (q.Modus, q.Lv, q.T, q.X, q.Y, q.VX, q.VY, q.Blick, q.RX, q.RY, q.Coy, q.Buf, q.Halt, q.Inv, q.Leben, q.Punkte);
        (SX, SY, KX, KY, Scroll, TextNr, TextT, Alt, Zufall, Pause, Klang, Weiter, Fall) = (q.SX, q.SY, q.KX, q.KY, q.Scroll, q.TextNr, q.TextT, q.Alt, q.Zufall, q.Pause, q.Klang, q.Weiter, q.Fall);
        Sam = [.. q.Sam]; Einmal = [.. q.Einmal]; _hat = q._hat; O = [.. q.O.Select(o => o.Kopie())];
    }
    public PixelLauf Kopie() => new(this);
    public PixelDaten.Level Level => L;

    public void Lade(int nr)
    {
        Lv = nr; L = D.Levels[nr]; T = 0; Weiter = 0; VX = VY = 0; Coy = Buf = Halt = Pause = Fall = 0; Inv = 0; Blick = 1; RX = 1; RY = 0; TextT = 0; TextNr = -1;
        Sam = new int[Sam.Length]; _hat = new int[_hat.Length];
        for (var i = 0; i < Einmal.Length; i++) if (D.Regeln[i][0] != 4) Einmal[i] = 0;
        O = [];
        foreach (var o in L.Objekte)
        {
            var a = D.Arten[o[0]]; _hat[o[0]] = 1;
            Neu(o[0], (o[1] * 16 + 8 - a[11] / 2) * 256, ((o[2] + 1) * 16 - a[12]) * 256, 0, 0, 0, 0);
        }
        X = (L.SX * 16 + 8 - D.Spieler[14] / 2) * 256; Y = ((L.SY + 1) * 16 - D.Spieler[15]) * 256; SX = X; SY = Y;
        Scroll = (L.H * 16 - PixelDaten.Hoehe) * 256;
        Kamera();
    }
    void Neu(int art, int x, int y, int vx, int vy, int von, int an)
    {
        if (O.Count >= MaxObj) return;
        O.Add(new Obj { A = art, X = x, Y = y, VX = vx, VY = vy, L = D.Arten[art][3], R = -1, An = an, Von = von, HX = x, HY = y });
    }
    void Kamera()
    {
        if (D.Ansicht == 2) { KX = 0; KY = Scroll >> 8; return; }
        KX = Math.Max(0, Math.Min((X >> 8) + 8 - 160, L.W * 16 - 320));
        KY = Math.Max(0, Math.Min((Y >> 8) + 8 - 96, L.H * 16 - 180));
    }
    int Wuerfel(int n) { Zufall = unchecked(Zufall * 1103515245 + 12345) & 0x7fffffff; return (Zufall >> 16) % n; }
    static bool Ueber(int ax, int ay, int aw, int ah, int bx, int by, int bw, int bh) => ax < bx + bw && bx < ax + aw && ay < by + bh && by < ay + ah;

    /// <summary>Passt die Trefferfläche (in Bildpunkten) an diese Stelle?</summary>
    bool Frei(int x0, int y0, int w, int h, bool runter)
    {
        int x1 = x0 + w - 1, y1 = y0 + h - 1;
        if (x0 < 0 || x1 >= L.W * 16) return false;
        if (D.Ansicht == 1 && (y0 < 0 || y1 >= L.H * 16)) return false;
        for (var ty = y0 >> 4; ty <= y1 >> 4; ty++)
        {
            if (ty < 0 || ty >= L.H) continue;
            for (var tx = x0 >> 4; tx <= x1 >> 4; tx++)
            {
                var k = D.Kacheln[L.Boden[ty * L.W + tx]][1];
                if (k == 1) return false;
                if (k == 2 && D.Ansicht == 0 && runter && y1 == ty * 16) return false;
            }
        }
        if (_fest) foreach (var o in O)
        {
            var a = D.Arten[o.A];
            if (a[4] == 1 && o.Weg == 0 && Ueber(x0, y0, w, h, (o.X >> 8) + a[7], (o.Y >> 8) + a[8], a[9], a[10])) return false;
        }
        return true;
    }
    /// <summary>Bewegt Punkt für Punkt, hält vor Hindernissen an (<see cref="_stoss"/>).</summary>
    int GehX(int x, int y, int d, int hx, int hy, int w, int h)
    {
        int z = x + d, p = x >> 8, q = z >> 8; _stoss = false;
        while (p != q)
        {
            var n = q > p ? p + 1 : p - 1;
            if (!Frei(n + hx, (y >> 8) + hy, w, h, false)) { _stoss = true; return p * 256; }
            p = n;
        }
        return z;
    }
    int GehY(int x, int y, int d, int hx, int hy, int w, int h)
    {
        int z = y + d, p = y >> 8, q = z >> 8; _stoss = false;
        while (p != q)
        {
            var n = q > p ? p + 1 : p - 1;
            if (!Frei((x >> 8) + hx, n + hy, w, h, q > p)) { _stoss = true; return p * 256; }
            p = n;
        }
        return z;
    }

    /// <summary>Ein Schritt (1/60 Sekunde) mit den gedrückten Tasten.</summary>
    public void Schritt(int e)
    {
        if (Modus != 0) return;
        Klang = 0; T++;
        var neu = e & ~Alt; Alt = e;
        if (Inv > 0) { Inv--; if (Inv == 0) foreach (var o in O) o.Ber = 0; }
        if (TextT > 0) TextT--;
        if (Pause > 0) Pause--;
        if (T == 1) Ereignis(0, -1, null);
        Figur(e, neu);
        var n = O.Count;
        for (var i = 0; i < n; i++) Bewege(O[i]);
        n = O.Count;
        for (var i = 0; i < n; i++) if (O[i].Weg == 0) Kontakt(O[i]);
        if ((neu & B) != 0) Ereignis(8, -1, null);
        for (var i = 0; i < D.Regeln.Length; i++)
        {
            var r = D.Regeln[i];
            if (r[0] == 7) { if (T % (r[2] * 60) == 0) Regel(i, null); }
            else if (Einmal[i] == 0)
            {
                if (r[0] == 4 && Punkte >= r[2] || r[0] == 6 && T >= r[2] * 60 || r[0] == 5 && _hat[r[1]] == 1 && Zahl(r[1]) == 0)
                    if (Und(r)) { Einmal[i] = 1; Regel(i, null); }
            }
        }
        O.RemoveAll(o => o.Weg != 0);
        Kamera();
        if (Leben <= 0 && Modus == 0 && !Geschafft) { Leben = 0; Modus = 2; }
        if (Modus == 0 && Weiter == 1) { if (Lv + 1 < D.Levels.Length) Lade(Lv + 1); else Modus = 1; }
        if (Modus == 1) Klang |= 32;
        if (Modus == 2) Klang |= 64;
    }
    /// <summary>Das letzte Level ist in diesem Schritt geschafft. Wie nach „Spiel gewonnen“ macht danach nichts mehr „verloren“ daraus.</summary>
    bool Geschafft => Weiter == 1 && Lv + 1 >= D.Levels.Length;
    public int Zahl(int art) { var n = 0; foreach (var o in O) if (o.A == art && o.Weg == 0) n++; return n; }

    void Figur(int e, int neu)
    {
        var s = D.Spieler; int dx = ((e & 2) != 0 ? 1 : 0) - ((e & 1) != 0 ? 1 : 0), dy = ((e & 8) != 0 ? 1 : 0) - ((e & 4) != 0 ? 1 : 0);
        if (dx != 0) Blick = dx;
        if (D.Ansicht == 0)
        {
            var ziel = dx * s[3];
            if (VX < ziel) VX = Math.Min(VX + s[5], ziel); else if (VX > ziel) VX = Math.Max(VX - s[5], ziel);
            var boden = VY >= 0 && !Frei((X >> 8) + s[10], (Y >> 8) + 1 + s[11], s[12], s[13], true);
            if (boden) Coy = 6; else if (Coy > 0) Coy--;
            if ((neu & 20) != 0) Buf = 6; else if (Buf > 0) Buf--;
            if (Buf > 0 && Coy > 0) { VY = -s[6]; Buf = 0; Coy = 0; Halt = 1; Klang |= 1; }
            var g = PixelBau.Schwere; if (VY < 0 && Halt == 1 && (e & 20) == 0) g *= 3;
            VY = Math.Min(VY + g, 1280); Fall = VY;
            X = GehX(X, Y, VX, s[10], s[11], s[12], s[13]); if (_stoss) VX = 0;
            Y = GehY(X, Y, VY, s[10], s[11], s[12], s[13]); if (_stoss) VY = 0;
            if (Y >> 8 > L.H * 16 + 8) { Leben--; Klang |= 4; Zurueck(); }
        }
        else
        {
            var t = dx != 0 && dy != 0 ? s[4] : s[3]; VX = dx * t; VY = dy * t;
            if (dx != 0) { RX = dx; RY = 0; } else if (dy != 0) { RX = 0; RY = dy; }
            if (D.Ansicht == 1)
            {
                X = GehX(X, Y, VX, s[10], s[11], s[12], s[13]);
                Y = GehY(X, Y, VY, s[10], s[11], s[12], s[13]);
            }
            else
            {
                var alt = Scroll; Scroll = Math.Max(0, Scroll - 128); KY = Scroll >> 8; Y -= alt - Scroll;
                X = Math.Max(0, Math.Min(X + VX, (320 - s[14]) * 256));
                Y = Math.Max((KY + 14) * 256, Math.Min(Y + VY, (KY + 180 - s[15]) * 256));
                RX = 0; RY = -1;
            }
        }
        if (s[8] >= 0 && Pause == 0 && (e & (D.Ansicht == 0 ? 32 : 48)) != 0)
        {
            var a = D.Arten[s[8]]; Pause = s[9]; Klang |= 8;
            int rx = D.Ansicht == 0 ? Blick : RX, ry = D.Ansicht == 0 ? 0 : RY;
            Neu(s[8], X + (s[14] - a[11]) / 2 * 256 + rx * 1536, Y + (s[15] - a[12]) / 2 * 256 + ry * 1536, rx * a[2], ry * a[2], 1, 1);
        }
        // Gefährliche Kacheln (im Weltraum auch feste)
        int gx0 = (X >> 8) + s[10] + 1, gy0 = (Y >> 8) + s[11] + 1, gx1 = gx0 + s[12] - 3, gy1 = gy0 + s[13] - 2;
        for (var ty = gy0 >> 4; ty <= gy1 >> 4; ty++)
            for (var tx = gx0 >> 4; tx <= gx1 >> 4; tx++)
            {
                if (ty < 0 || ty >= L.H || tx < 0 || tx >= L.W) continue;
                var k = D.Kacheln[L.Boden[ty * L.W + tx]][1];
                if (k == 3 || k == 1 && D.Ansicht == 2) Treffer(1);
            }
    }
    void Treffer(int n) { if (Inv > 0) return; Leben -= n; Inv = 90; Klang |= 4; }
    void Zurueck()
    {
        VX = VY = 0; Inv = 90;
        if (D.Ansicht == 2) { X = (160 - D.Spieler[14] / 2) * 256; Y = (KY + 140) * 256; }
        else { X = SX; Y = SY; }
    }

    void Bewege(Obj o)
    {
        var a = D.Arten[o.A]; int px = o.X >> 8, py = o.Y >> 8, v = a[1], t = a[2];
        if (o.An == 0)
        {
            if (px + a[11] > KX - 32 && px < KX + 352 && py + a[12] > KY - (D.Ansicht == 2 ? 0 : 32) && py < KY + 212) o.An = 1; else return;
        }
        o.T++;
        if (v == 1)
        {
            o.X = GehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]); if (_stoss) o.R = -o.R;
            if (D.Ansicht == 0)
            {
                o.VY = Math.Min(o.VY + PixelBau.Schwere, 1280);
                o.Y = GehY(o.X, o.Y, o.VY, a[7], a[8], a[9], a[10]);
                if (_stoss)
                {
                    o.VY = 0; var vorn = (o.X >> 8) + a[7] + (o.R > 0 ? a[9] : -1);
                    if (vorn >= 0 && vorn < L.W * 16 && Frei(vorn, (o.Y >> 8) + a[8] + a[10], 1, 1, true)) o.R = -o.R;
                }
            }
        }
        else if (v == 2)
        {
            o.X = GehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]);
            if (_stoss || (o.X - o.HX) * o.R > 48 * 256) o.R = -o.R;
        }
        else if (v == 3) { o.Y += o.R * t; if ((o.Y - o.HY) * o.R > 32 * 256) o.R = -o.R; }
        else if (v == 4)
        {
            int dx = (X - o.X) >> 8, dy = (Y - o.Y) >> 8;
            if (Math.Abs(dx) + Math.Abs(dy) < 120)
            {
                if (Math.Abs(dx) > 1) { o.R = dx > 0 ? 1 : -1; o.X = GehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]); }
                if (Math.Abs(dy) > 1) o.Y = GehY(o.X, o.Y, dy > 0 ? t : -t, a[7], a[8], a[9], a[10]);
            }
        }
        else if (v == 5) o.Y += t;
        else if (v == 6) { o.Y += t; o.X += ((o.T + 20) / 40 % 2 == 0 ? 1 : -1) * t; }
        else if (v == 7)
        {
            var z = (KY + 20) * 256; o.Y = o.Y < z ? Math.Min(o.Y + 256, z) : z;
            o.X += o.R * t; if ((o.X >> 8) < 8) o.R = 1; if ((o.X >> 8) + a[11] > 312) o.R = -1;
        }
        else if (v == 8)
        {
            int sx = px, sy = py; o.X += o.VX; o.Y += o.VY; px = o.X >> 8; py = o.Y >> 8;
            if (px + a[11] < KX - 8 || px > KX + 328 || py + a[12] < KY - 8 || py > KY + 188) o.Weg = 1;
            else if (D.Ansicht != 2)
            {
                int hx = sx, hy = sy;
                while (true)
                {
                    var w = Wand(o, hx, hy, sx, sy);
                    if (w == 1) { o.Weg = 1; break; }
                    if (w == 2) { o.X = hx * 256; o.Y = hy * 256; break; }
                    if (hx == px && hy == py) break;
                    hx += Math.Sign(px - hx); hy += Math.Sign(py - hy);
                }
            }
        }
        if (D.Ansicht == 2 && (o.Y >> 8) > KY + 190 || (o.Y >> 8) > L.H * 16 + 40) o.Weg = 1;
        if (a[5] >= 0 && o.Weg == 0 && o.T % a[6] == 0)
        {
            var s = D.Arten[a[5]]; int dx = X - o.X, dy = Y - o.Y, rx = 0, ry = 0;
            if (D.Ansicht == 2) ry = 1;
            else if (D.Ansicht == 0 || Math.Abs(dx) >= Math.Abs(dy)) rx = dx >= 0 ? 1 : -1;
            else ry = dy >= 0 ? 1 : -1;
            Neu(a[5], o.X + (a[11] - s[11]) / 2 * 256, o.Y + (a[12] - s[12]) / 2 * 256, rx * s[2], ry * s[2], 2, 1);
        }
    }

    /// <summary>Trifft ein Schuss an dieser Stelle mit seiner Fläche etwas Festes? 1 = er endet dort, 2 = festes Ziel mit Trefferregel (zählt in <see cref="Kontakt"/>), 0 = frei.
    /// Schüsse von Figuren beginnen in der Figur: Was sie am Anfang des Schritts schon berühren, hält sie nicht auf.</summary>
    int Wand(Obj o, int x, int y, int sx, int sy)
    {
        var a = D.Arten[o.A]; int x0 = x + a[7], y0 = y + a[8], x1 = x0 + a[9] - 1, y1 = y0 + a[10] - 1;
        for (var ty = y0 >> 4; ty <= y1 >> 4; ty++)
            for (var tx = x0 >> 4; tx <= x1 >> 4; tx++)
                if (tx >= 0 && tx < L.W && ty >= 0 && ty < L.H && D.Kacheln[L.Boden[ty * L.W + tx]][1] == 1) return 1;
        if (_fest) foreach (var z in O)
        {
            var b = D.Arten[z.A]; if (b[4] != 1 || b[1] == 8 || z.Weg != 0) continue;
            int zx = (z.X >> 8) + b[7], zy = (z.Y >> 8) + b[8];
            if (!Ueber(x0, y0, a[9], a[10], zx, zy, b[9], b[10])) continue;
            if (o.Von == 1) return _trifft[z.A] && z.Von == 0 && z.An != 0 ? 2 : 1;
            if (!Ueber(sx + a[7], sy + a[8], a[9], a[10], zx, zy, b[9], b[10])) return 1;
        }
        return 0;
    }

    void Kontakt(Obj o)
    {
        var a = D.Arten[o.A]; var s = D.Spieler;
        int ox = (o.X >> 8) + a[7], oy = (o.Y >> 8) + a[8];
        if (o.Von == 1)
        {
            var n = O.Count;
            for (var i = 0; i < n; i++)
            {
                var z = O[i]; var b = D.Arten[z.A];
                if (z.Weg != 0 || z.Von != 0 || z.An == 0 || !_trifft[z.A] || b[1] == 8) continue;
                if (Ueber(ox, oy, a[9], a[10], (z.X >> 8) + b[7], (z.Y >> 8) + b[8], b[9], b[10])) { o.Weg = 1; Ereignis(3, z.A, z); return; }
            }
            return;
        }
        if (o.An == 0) return;
        var f = a[4]; int px = (X >> 8) + s[10], py = (Y >> 8) + s[11];
        if (!Ueber(px, py, s[12], s[13], ox - f, oy - f, a[9] + 2 * f, a[10] + 2 * f)) { o.Ber = 0; return; }
        if (o.Ber != 0) return;
        o.Ber = 1;
        if (_sprung[o.A] && Fall > 200 && py + s[13] - oy <= 9) Ereignis(2, o.A, o); else Ereignis(1, o.A, o);
    }

    bool Und(int[] r) => r[3] < 0 || Sam[r[3]] >= r[4];
    void Ereignis(int code, int art, Obj? o)
    {
        for (var i = 0; i < D.Regeln.Length; i++) if (D.Regeln[i][0] == code && D.Regeln[i][1] == art) Regel(i, o);
    }
    void Regel(int i, Obj? o)
    {
        var r = D.Regeln[i]; if (!Und(r)) return;
        for (var k = 5; k < r.Length; k += 4)
        {
            int n = r[k + 1], art = r[k + 2];
            switch (r[k])
            {
                case 0: if (o != null) o.Weg = 1; break;
                case 1: if (o != null && o.Weg == 0) { o.Weg = 1; Sam[o.A]++; Klang |= 2; } break;
                case 2: Punkte += n; break;
                case 3: Leben = Math.Min(9, Leben + n); Klang |= n > 0 ? 2 : 4; break;
                case 4: Treffer(n); break;
                case 5: Zurueck(); break;
                case 6: SX = X; SY = Y; Klang |= 2; break;
                case 7: VY = -n; Halt = 0; Klang |= 1; break;
                case 8:
                    if (o != null && o.Weg == 0) { o.L -= n; if (o.L <= 0) { o.Weg = 1; Klang |= 16; Ereignis(9, o.A, null); } }
                    break;
                case 9: foreach (var z in O) if (z.A == art) z.Weg = 1; break;
                case 10:
                    if (o != null) Neu(art, o.X + (D.Arten[o.A][11] - D.Arten[art][11]) / 2 * 256, o.Y + (D.Arten[o.A][12] - D.Arten[art][12]) * 256, 0, 0, 0, 1);
                    else Neu(art, (KX + 8 + Wuerfel(288)) * 256, (KY - D.Arten[art][12] + 4) * 256, 0, 0, 0, 1);
                    break;
                case 11: TextNr = r[k + 3]; TextT = 210; break;
                case 12: Weiter = 1; break;
                case 13: if (Modus == 0) Modus = 1; break;
                case 14: if (Modus == 0 && !Geschafft) Modus = 2; break;
                case 15: Sam[art] = Math.Max(0, Sam[art] - n); break;
            }
            if (Modus != 0) return;
        }
    }

    /// <summary>Prüfsumme des ganzen Spielstands – gleich in Studio, HTML und Godot.</summary>
    public uint Summe()
    {
        unchecked
        {
            uint h = 17;
            void M(int v) => h = h * 31 + (uint)v;
            M(Modus); M(Lv); M(T); M(X); M(Y); M(VX); M(VY); M(Leben); M(Punkte); M(Inv); M(KX); M(KY); M(Zufall); M(TextNr); M(TextT); M(Klang);
            foreach (var s in Sam) M(s);
            foreach (var o in O) { M(o.A); M(o.X); M(o.Y); M(o.L); M(o.T); M(o.R); }
            return h;
        }
    }

    // ---- Malen: Bild aus Farbnummern, 320 × 180 ----
    public void Male(byte[] f)
    {
        Array.Fill(f, (byte)L.Himmel);
        Karte(f, L.Hinten); Karte(f, L.Boden);
        foreach (var o in O)
        {
            var a = D.Arten[o.A];
            Bild(f, a[0], o.T, (o.X >> 8) - KX, (o.Y >> 8) - KY, (o.VX != 0 ? o.VX < 0 : a[1] is 1 or 2 or 4 && o.R < 0));
        }
        var s = D.Spieler;
        if ((Inv & 4) == 0)
        {
            var b = s[0];
            if (D.Ansicht == 0 && Coy < 6 && s[2] >= 0) b = s[2]; else if ((VX != 0 || VY != 0 && D.Ansicht != 0) && s[1] >= 0) b = s[1];
            Bild(f, b, T, (X >> 8) - KX, (Y >> 8) - KY, Blick < 0 && D.Ansicht != 2);
        }
        for (var i = 0; i < Leben; i++) Glyphe(f, PixelSchrift.Herz, 4 + i * 8, 4, D.FHerz);
        Zahlen(f, Punkte, 314, 4);
        var x = 84;
        foreach (var a in D.Anzeige) { Bild(f, D.Arten[a][0], 0, x, 0, false); Glyphe(f, PixelSchrift.Mal, x + 17, 4, D.FText); Zahlen(f, Sam[a], x + 24 + Stellen(Sam[a]) * 6 - 1, 4); x += 44; }
        if (Modus != 0) { Text(f, Modus == 1 ? D.TSieg : D.TAus, 76); Text(f, D.TNochmal, 92); }
        else if (TextT > 0 && TextNr >= 0) Text(f, TextNr, 152);
    }
    void Karte(byte[] f, int[] k)
    {
        for (var ty = KY >> 4; ty <= (KY + 179) >> 4; ty++)
            for (var tx = KX >> 4; tx <= (KX + 319) >> 4; tx++)
                if (tx < L.W && ty < L.H && D.Kacheln[k[ty * L.W + tx]][0] is var b and >= 0) Bild(f, b, T, tx * 16 - KX, ty * 16 - KY, false);
    }
    void Bild(byte[] f, int nr, int t, int x, int y, bool spiegel)
    {
        var b = D.Bilder[nr]; var px = b.Px[t * b.Fps / 60 % b.Px.Length];
        for (var j = 0; j < b.H; j++)
        {
            if (y + j < 0 || y + j >= 180) continue;
            for (var i = 0; i < b.W; i++)
            {
                if (x + i < 0 || x + i >= 320) continue;
                var c = px[j * b.W + (spiegel ? b.W - 1 - i : i)];
                if (c != '.') f[(y + j) * 320 + x + i] = (byte)PixelSpiel.Zeichen.IndexOf(c);
            }
        }
    }
    static void Punkt(byte[] f, int x, int y, int c) { if (x >= 0 && x < 320 && y >= 0 && y < 180) f[y * 320 + x] = (byte)c; }
    void Glyphe(byte[] f, int z, int x, int y, int farbe)
    {
        var g = PixelSchrift.Zeilen[z];
        for (var pass = 0; pass < 2; pass++)
            for (var j = 0; j < 7; j++)
                for (var i = 0; i < 5; i++)
                    if ((g[j] >> (4 - i) & 1) != 0)
                    {
                        if (pass == 1) Punkt(f, x + i, y + j, farbe);
                        else for (var q = -1; q < 2; q++) for (var p = -1; p < 2; p++) Punkt(f, x + i + p, y + j + q, D.FSchatten);
                    }
    }
    static int Stellen(int n) { var s = 1; while (n >= 10) { n /= 10; s++; } return s; }
    /// <summary>Zahl, rechtsbündig an x.</summary>
    void Zahlen(byte[] f, int n, int x, int y) { do { x -= 6; Glyphe(f, 1 + n % 10, x, y, D.FText); n /= 10; } while (n > 0); }
    void Text(byte[] f, int nr, int y)
    {
        var t = D.Texte[nr]; var von = 0;
        while (von < t.Length)
        {
            var bis = von; while (bis < t.Length && t[bis] >= 0) bis++;
            var x = 160 - (bis - von) * 3;
            for (var i = von; i < bis; i++) Glyphe(f, t[i], x + (i - von) * 6, y, D.FText);
            von = bis + 1; y += 10;
        }
    }
}
