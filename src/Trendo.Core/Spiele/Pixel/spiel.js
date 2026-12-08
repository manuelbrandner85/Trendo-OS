"use strict";
// Trendo Pixel-Spiel: derselbe Ablauf wie PixelLauf.cs und spiel.gd (ganze Zahlen, 60 Schritte je Sekunde).
const G = 48;
const teil = (a, b) => Math.trunc(a / b);
const ueber = (ax, ay, aw, ah, bx, by, bw, bh) => ax < bx + bw && bx < ax + aw && ay < by + bh && by < ay + ah;

class Lauf {
  constructor(d) {
    this.D = d; this.Modus = 0; this.Leben = d.spieler[7]; this.Punkte = 0; this.Zufall = 4711; this.Alt = 0; this.Klang = 0;
    this.Einmal = d.regeln.map(() => 0); this.sprung = d.arten.map(() => false); this.trifft = d.arten.map(() => false);
    for (const r of d.regeln) { if (r[0] === 2) this.sprung[r[1]] = true; if (r[0] === 3) this.trifft[r[1]] = true; }
    this.lade(0);
  }
  lade(nr) {
    const D = this.D, L = this.L = D.level[nr], s = D.spieler;
    this.Lv = nr; this.T = 0; this.Weiter = 0; this.VX = this.VY = 0; this.Coy = this.Buf = this.Halt = this.Pause = this.Fall = 0; this.Inv = 0; this.Blick = 1; this.RX = 1; this.RY = 0; this.TextT = 0; this.TextNr = -1;
    this.Sam = D.arten.map(() => 0); this.hat = D.arten.map(() => 0);
    for (let i = 0; i < this.Einmal.length; i++) if (D.regeln[i][0] !== 4) this.Einmal[i] = 0;
    this.O = [];
    for (const o of L.obj) { const a = D.arten[o[0]]; this.hat[o[0]] = 1; this.neu(o[0], (o[1] * 16 + 8 - teil(a[11], 2)) * 256, ((o[2] + 1) * 16 - a[12]) * 256, 0, 0, 0, 0); }
    this.X = (L.sx * 16 + 8 - teil(s[14], 2)) * 256; this.Y = ((L.sy + 1) * 16 - s[15]) * 256; this.SX = this.X; this.SY = this.Y;
    this.Scroll = (L.h * 16 - 180) * 256; this.kamera();
  }
  neu(art, x, y, vx, vy, von, an) {
    if (this.O.length >= 400) return;
    this.O.push({ A: art, X: x, Y: y, VX: vx, VY: vy, L: this.D.arten[art][3], T: 0, R: -1, An: an, Weg: 0, Ber: 0, Von: von, HX: x, HY: y });
  }
  kamera() {
    if (this.D.ansicht === 2) { this.KX = 0; this.KY = this.Scroll >> 8; return; }
    this.KX = Math.max(0, Math.min((this.X >> 8) + 8 - 160, this.L.w * 16 - 320));
    this.KY = Math.max(0, Math.min((this.Y >> 8) + 8 - 96, this.L.h * 16 - 180));
  }
  wuerfel(n) { this.Zufall = (Math.imul(this.Zufall, 1103515245) + 12345) & 0x7fffffff; return (this.Zufall >> 16) % n; }
  frei(x0, y0, w, h, runter) {
    const L = this.L, D = this.D, x1 = x0 + w - 1, y1 = y0 + h - 1;
    if (x0 < 0 || x1 >= L.w * 16) return false;
    if (D.ansicht === 1 && (y0 < 0 || y1 >= L.h * 16)) return false;
    for (let ty = y0 >> 4; ty <= y1 >> 4; ty++) {
      if (ty < 0 || ty >= L.h) continue;
      for (let tx = x0 >> 4; tx <= x1 >> 4; tx++) {
        const k = D.kacheln[L.boden[ty * L.w + tx]][1];
        if (k === 1) return false;
        if (k === 2 && D.ansicht === 0 && runter && y1 === ty * 16) return false;
      }
    }
    for (const o of this.O) {
      const a = D.arten[o.A];
      if (a[4] === 1 && o.Weg === 0 && ueber(x0, y0, w, h, (o.X >> 8) + a[7], (o.Y >> 8) + a[8], a[9], a[10])) return false;
    }
    return true;
  }
  gehX(x, y, d, hx, hy, w, h) {
    const z = x + d, q = z >> 8; let p = x >> 8; this.stoss = false;
    while (p !== q) { const n = q > p ? p + 1 : p - 1; if (!this.frei(n + hx, (y >> 8) + hy, w, h, false)) { this.stoss = true; return p * 256; } p = n; }
    return z;
  }
  gehY(x, y, d, hx, hy, w, h) {
    const z = y + d, q = z >> 8; let p = y >> 8; this.stoss = false;
    while (p !== q) { const n = q > p ? p + 1 : p - 1; if (!this.frei((x >> 8) + hx, n + hy, w, h, q > p)) { this.stoss = true; return p * 256; } p = n; }
    return z;
  }
  schritt(e) {
    if (this.Modus !== 0) return;
    const D = this.D; this.Klang = 0; this.T++;
    const neu = e & ~this.Alt; this.Alt = e;
    if (this.Inv > 0) { this.Inv--; if (this.Inv === 0) for (const o of this.O) o.Ber = 0; }
    if (this.TextT > 0) this.TextT--;
    if (this.Pause > 0) this.Pause--;
    if (this.T === 1) this.ereignis(0, -1, null);
    this.figur(e, neu);
    let n = this.O.length; for (let i = 0; i < n; i++) this.bewege(this.O[i]);
    n = this.O.length; for (let i = 0; i < n; i++) if (this.O[i].Weg === 0) this.kontakt(this.O[i]);
    if (neu & 32) this.ereignis(8, -1, null);
    for (let i = 0; i < D.regeln.length; i++) {
      const r = D.regeln[i];
      if (r[0] === 7) { if (this.T % (r[2] * 60) === 0) this.regel(i, null); }
      else if (this.Einmal[i] === 0) {
        if (r[0] === 4 && this.Punkte >= r[2] || r[0] === 6 && this.T >= r[2] * 60 || r[0] === 5 && this.hat[r[1]] === 1 && this.zahl(r[1]) === 0)
          if (this.und(r)) { this.Einmal[i] = 1; this.regel(i, null); }
      }
    }
    this.O = this.O.filter(o => o.Weg === 0);
    this.kamera();
    if (this.Leben <= 0 && this.Modus === 0 && !this.geschafft()) { this.Leben = 0; this.Modus = 2; }
    if (this.Modus === 0 && this.Weiter === 1) { if (this.Lv + 1 < D.level.length) this.lade(this.Lv + 1); else this.Modus = 1; }
    if (this.Modus === 1) this.Klang |= 32;
    if (this.Modus === 2) this.Klang |= 64;
  }
  zahl(art) { let n = 0; for (const o of this.O) if (o.A === art && o.Weg === 0) n++; return n; }
  figur(e, neu) {
    const D = this.D, L = this.L, s = D.spieler, dx = (e & 2 ? 1 : 0) - (e & 1 ? 1 : 0), dy = (e & 8 ? 1 : 0) - (e & 4 ? 1 : 0);
    if (dx !== 0) this.Blick = dx;
    if (D.ansicht === 0) {
      const ziel = dx * s[3];
      if (this.VX < ziel) this.VX = Math.min(this.VX + s[5], ziel); else if (this.VX > ziel) this.VX = Math.max(this.VX - s[5], ziel);
      const boden = this.VY >= 0 && !this.frei((this.X >> 8) + s[10], (this.Y >> 8) + 1 + s[11], s[12], s[13], true);
      if (boden) this.Coy = 6; else if (this.Coy > 0) this.Coy--;
      if (neu & 20) this.Buf = 6; else if (this.Buf > 0) this.Buf--;
      if (this.Buf > 0 && this.Coy > 0) { this.VY = -s[6]; this.Buf = 0; this.Coy = 0; this.Halt = 1; this.Klang |= 1; }
      let g = G; if (this.VY < 0 && this.Halt === 1 && (e & 20) === 0) g *= 3;
      this.VY = Math.min(this.VY + g, 1280); this.Fall = this.VY;
      this.X = this.gehX(this.X, this.Y, this.VX, s[10], s[11], s[12], s[13]); if (this.stoss) this.VX = 0;
      this.Y = this.gehY(this.X, this.Y, this.VY, s[10], s[11], s[12], s[13]); if (this.stoss) this.VY = 0;
      if (this.Y >> 8 > L.h * 16 + 8) { this.Leben--; this.Klang |= 4; this.zurueck(); }
    } else {
      const t = dx !== 0 && dy !== 0 ? s[4] : s[3]; this.VX = dx * t; this.VY = dy * t;
      if (dx !== 0) { this.RX = dx; this.RY = 0; } else if (dy !== 0) { this.RX = 0; this.RY = dy; }
      if (D.ansicht === 1) {
        this.X = this.gehX(this.X, this.Y, this.VX, s[10], s[11], s[12], s[13]);
        this.Y = this.gehY(this.X, this.Y, this.VY, s[10], s[11], s[12], s[13]);
      } else {
        const alt = this.Scroll; this.Scroll = Math.max(0, this.Scroll - 128); this.KY = this.Scroll >> 8; this.Y -= alt - this.Scroll;
        this.X = Math.max(0, Math.min(this.X + this.VX, (320 - s[14]) * 256));
        this.Y = Math.max((this.KY + 14) * 256, Math.min(this.Y + this.VY, (this.KY + 180 - s[15]) * 256));
        this.RX = 0; this.RY = -1;
      }
    }
    if (s[8] >= 0 && this.Pause === 0 && (e & (D.ansicht === 0 ? 32 : 48)) !== 0) {
      const a = D.arten[s[8]]; this.Pause = s[9]; this.Klang |= 8;
      const rx = D.ansicht === 0 ? this.Blick : this.RX, ry = D.ansicht === 0 ? 0 : this.RY;
      this.neu(s[8], this.X + teil(s[14] - a[11], 2) * 256 + rx * 1536, this.Y + teil(s[15] - a[12], 2) * 256 + ry * 1536, rx * a[2], ry * a[2], 1, 1);
    }
    const gx0 = (this.X >> 8) + s[10] + 1, gy0 = (this.Y >> 8) + s[11] + 1, gx1 = gx0 + s[12] - 3, gy1 = gy0 + s[13] - 2;
    for (let ty = gy0 >> 4; ty <= gy1 >> 4; ty++)
      for (let tx = gx0 >> 4; tx <= gx1 >> 4; tx++) {
        if (ty < 0 || ty >= L.h || tx < 0 || tx >= L.w) continue;
        const k = D.kacheln[L.boden[ty * L.w + tx]][1];
        if (k === 3 || k === 1 && D.ansicht === 2) this.treffer(1);
      }
  }
  treffer(n) { if (this.Inv > 0) return; this.Leben -= n; this.Inv = 90; this.Klang |= 4; }
  zurueck() {
    this.VX = this.VY = 0; this.Inv = 90;
    if (this.D.ansicht === 2) { this.X = (160 - teil(this.D.spieler[14], 2)) * 256; this.Y = (this.KY + 140) * 256; }
    else { this.X = this.SX; this.Y = this.SY; }
  }
  bewege(o) {
    const D = this.D, L = this.L, a = D.arten[o.A], v = a[1], t = a[2]; let px = o.X >> 8, py = o.Y >> 8;
    if (o.An === 0) {
      if (px + a[11] > this.KX - 32 && px < this.KX + 352 && py + a[12] > this.KY - (D.ansicht === 2 ? 0 : 32) && py < this.KY + 212) o.An = 1; else return;
    }
    o.T++;
    if (v === 1) {
      o.X = this.gehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]); if (this.stoss) o.R = -o.R;
      if (D.ansicht === 0) {
        o.VY = Math.min(o.VY + G, 1280);
        o.Y = this.gehY(o.X, o.Y, o.VY, a[7], a[8], a[9], a[10]);
        if (this.stoss) {
          o.VY = 0; const vorn = (o.X >> 8) + a[7] + (o.R > 0 ? a[9] : -1);
          if (vorn >= 0 && vorn < L.w * 16 && this.frei(vorn, (o.Y >> 8) + a[8] + a[10], 1, 1, true)) o.R = -o.R;
        }
      }
    } else if (v === 2) {
      o.X = this.gehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]);
      if (this.stoss || (o.X - o.HX) * o.R > 12288) o.R = -o.R;
    } else if (v === 3) { o.Y += o.R * t; if ((o.Y - o.HY) * o.R > 8192) o.R = -o.R; }
    else if (v === 4) {
      const dx = (this.X - o.X) >> 8, dy = (this.Y - o.Y) >> 8;
      if (Math.abs(dx) + Math.abs(dy) < 120) {
        if (Math.abs(dx) > 1) { o.R = dx > 0 ? 1 : -1; o.X = this.gehX(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10]); }
        if (Math.abs(dy) > 1) o.Y = this.gehY(o.X, o.Y, dy > 0 ? t : -t, a[7], a[8], a[9], a[10]);
      }
    } else if (v === 5) o.Y += t;
    else if (v === 6) { o.Y += t; o.X += (teil(o.T + 20, 40) % 2 === 0 ? 1 : -1) * t; }
    else if (v === 7) {
      const z = (this.KY + 20) * 256; o.Y = o.Y < z ? Math.min(o.Y + 256, z) : z;
      o.X += o.R * t; if ((o.X >> 8) < 8) o.R = 1; if ((o.X >> 8) + a[11] > 312) o.R = -1;
    } else if (v === 8) {
      const sx = px, sy = py; o.X += o.VX; o.Y += o.VY; px = o.X >> 8; py = o.Y >> 8;
      if (px + a[11] < this.KX - 8 || px > this.KX + 328 || py + a[12] < this.KY - 8 || py > this.KY + 188) o.Weg = 1;
      else if (D.ansicht !== 2) {
        let hx = sx, hy = sy;
        while (true) {
          const w = this.wand(o, hx, hy, sx, sy);
          if (w === 1) { o.Weg = 1; break; }
          if (w === 2) { o.X = hx * 256; o.Y = hy * 256; break; }
          if (hx === px && hy === py) break;
          hx += Math.sign(px - hx); hy += Math.sign(py - hy);
        }
      }
    }
    if (D.ansicht === 2 && (o.Y >> 8) > this.KY + 190 || (o.Y >> 8) > L.h * 16 + 40) o.Weg = 1;
    if (a[5] >= 0 && o.Weg === 0 && o.T % a[6] === 0) {
      const s = D.arten[a[5]], dx = this.X - o.X, dy = this.Y - o.Y; let rx = 0, ry = 0;
      if (D.ansicht === 2) ry = 1;
      else if (D.ansicht === 0 || Math.abs(dx) >= Math.abs(dy)) rx = dx >= 0 ? 1 : -1;
      else ry = dy >= 0 ? 1 : -1;
      this.neu(a[5], o.X + teil(a[11] - s[11], 2) * 256, o.Y + teil(a[12] - s[12], 2) * 256, rx * s[2], ry * s[2], 2, 1);
    }
  }
  wand(o, x, y, sx, sy) {
    const D = this.D, L = this.L, a = D.arten[o.A], x0 = x + a[7], y0 = y + a[8], x1 = x0 + a[9] - 1, y1 = y0 + a[10] - 1;
    for (let ty = y0 >> 4; ty <= y1 >> 4; ty++)
      for (let tx = x0 >> 4; tx <= x1 >> 4; tx++)
        if (tx >= 0 && tx < L.w && ty >= 0 && ty < L.h && D.kacheln[L.boden[ty * L.w + tx]][1] === 1) return 1;
    for (const z of this.O) {
      const b = D.arten[z.A]; if (b[4] !== 1 || b[1] === 8 || z.Weg !== 0) continue;
      const zx = (z.X >> 8) + b[7], zy = (z.Y >> 8) + b[8];
      if (!ueber(x0, y0, a[9], a[10], zx, zy, b[9], b[10])) continue;
      if (o.Von === 1) return this.trifft[z.A] && z.Von === 0 && z.An !== 0 ? 2 : 1;
      if (!ueber(sx + a[7], sy + a[8], a[9], a[10], zx, zy, b[9], b[10])) return 1;
    }
    return 0;
  }
  geschafft() { return this.Weiter === 1 && this.Lv + 1 >= this.D.level.length; }
  kontakt(o) {
    const D = this.D, a = D.arten[o.A], s = D.spieler, ox = (o.X >> 8) + a[7], oy = (o.Y >> 8) + a[8];
    if (o.Von === 1) {
      const n = this.O.length;
      for (let i = 0; i < n; i++) {
        const z = this.O[i], b = D.arten[z.A];
        if (z.Weg !== 0 || z.Von !== 0 || z.An === 0 || !this.trifft[z.A] || b[1] === 8) continue;
        if (ueber(ox, oy, a[9], a[10], (z.X >> 8) + b[7], (z.Y >> 8) + b[8], b[9], b[10])) { o.Weg = 1; this.ereignis(3, z.A, z); return; }
      }
      return;
    }
    if (o.An === 0) return;
    const f = a[4], px = (this.X >> 8) + s[10], py = (this.Y >> 8) + s[11];
    if (!ueber(px, py, s[12], s[13], ox - f, oy - f, a[9] + 2 * f, a[10] + 2 * f)) { o.Ber = 0; return; }
    if (o.Ber !== 0) return;
    o.Ber = 1;
    if (this.sprung[o.A] && this.Fall > 200 && py + s[13] - oy <= 9) this.ereignis(2, o.A, o); else this.ereignis(1, o.A, o);
  }
  und(r) { return r[3] < 0 || this.Sam[r[3]] >= r[4]; }
  ereignis(code, art, o) { const R = this.D.regeln; for (let i = 0; i < R.length; i++) if (R[i][0] === code && R[i][1] === art) this.regel(i, o); }
  regel(i, o) {
    const D = this.D, r = D.regeln[i]; if (!this.und(r)) return;
    for (let k = 5; k < r.length; k += 4) {
      const n = r[k + 1], art = r[k + 2];
      switch (r[k]) {
        case 0: if (o) o.Weg = 1; break;
        case 1: if (o && o.Weg === 0) { o.Weg = 1; this.Sam[o.A]++; this.Klang |= 2; } break;
        case 2: this.Punkte += n; break;
        case 3: this.Leben = Math.min(9, this.Leben + n); this.Klang |= n > 0 ? 2 : 4; break;
        case 4: this.treffer(n); break;
        case 5: this.zurueck(); break;
        case 6: this.SX = this.X; this.SY = this.Y; this.Klang |= 2; break;
        case 7: this.VY = -n; this.Halt = 0; this.Klang |= 1; break;
        case 8: if (o && o.Weg === 0) { o.L -= n; if (o.L <= 0) { o.Weg = 1; this.Klang |= 16; this.ereignis(9, o.A, null); } } break;
        case 9: for (const z of this.O) if (z.A === art) z.Weg = 1; break;
        case 10:
          if (o) this.neu(art, o.X + teil(D.arten[o.A][11] - D.arten[art][11], 2) * 256, o.Y + (D.arten[o.A][12] - D.arten[art][12]) * 256, 0, 0, 0, 1);
          else this.neu(art, (this.KX + 8 + this.wuerfel(288)) * 256, (this.KY - D.arten[art][12] + 4) * 256, 0, 0, 0, 1);
          break;
        case 11: this.TextNr = r[k + 3]; this.TextT = 210; break;
        case 12: this.Weiter = 1; break;
        case 13: if (this.Modus === 0) this.Modus = 1; break;
        case 14: if (this.Modus === 0 && !this.geschafft()) this.Modus = 2; break;
        case 15: this.Sam[art] = Math.max(0, this.Sam[art] - n); break;
      }
      if (this.Modus !== 0) return;
    }
  }
  summe() {
    let h = 17; const m = v => { h = (Math.imul(h, 31) + v) >>> 0; };
    for (const v of [this.Modus, this.Lv, this.T, this.X, this.Y, this.VX, this.VY, this.Leben, this.Punkte, this.Inv, this.KX, this.KY, this.Zufall, this.TextNr, this.TextT, this.Klang]) m(v);
    for (const s of this.Sam) m(s);
    for (const o of this.O) { m(o.A); m(o.X); m(o.Y); m(o.L); m(o.T); m(o.R); }
    return h;
  }
  // ---- Malen: Bild aus Farbnummern, 320 × 180 ----
  male(f) {
    const D = this.D, L = this.L, s = D.spieler;
    if (!D.px) D.px = D.bilder.map(b => b.px.map(t => Uint8Array.from(t, c => D.zeichen.indexOf(c))));
    f.fill(L.himmel); this.karte(f, L.hinten); this.karte(f, L.boden);
    for (const o of this.O) { const a = D.arten[o.A]; this.bild(f, a[0], o.T, (o.X >> 8) - this.KX, (o.Y >> 8) - this.KY, o.VX !== 0 ? o.VX < 0 : (a[1] === 1 || a[1] === 2 || a[1] === 4) && o.R < 0); }
    if ((this.Inv & 4) === 0) {
      let b = s[0];
      if (D.ansicht === 0 && this.Coy < 6 && s[2] >= 0) b = s[2]; else if ((this.VX !== 0 || this.VY !== 0 && D.ansicht !== 0) && s[1] >= 0) b = s[1];
      this.bild(f, b, this.T, (this.X >> 8) - this.KX, (this.Y >> 8) - this.KY, this.Blick < 0 && D.ansicht !== 2);
    }
    for (let i = 0; i < this.Leben; i++) this.glyphe(f, 55, 4 + i * 8, 4, D.fh);
    this.zahlen(f, this.Punkte, 314, 4);
    let x = 84;
    for (const a of D.anzeige) { this.bild(f, D.arten[a][0], 0, x, 0, false); this.glyphe(f, 56, x + 17, 4, D.ft); this.zahlen(f, this.Sam[a], x + 24 + String(this.Sam[a]).length * 6 - 1, 4); x += 44; }
    if (this.Modus !== 0) { this.text(f, this.Modus === 1 ? D.sieg : D.aus, 76); this.text(f, D.nochmal, 92); }
    else if (this.TextT > 0 && this.TextNr >= 0) this.text(f, this.TextNr, 152);
  }
  karte(f, k) {
    const L = this.L;
    for (let ty = this.KY >> 4; ty <= (this.KY + 179) >> 4; ty++)
      for (let tx = this.KX >> 4; tx <= (this.KX + 319) >> 4; tx++)
        if (tx < L.w && ty < L.h) { const b = this.D.kacheln[k[ty * L.w + tx]][0]; if (b >= 0) this.bild(f, b, this.T, tx * 16 - this.KX, ty * 16 - this.KY, false); }
  }
  bild(f, nr, t, x, y, spiegel) {
    const b = this.D.bilder[nr], px = this.D.px[nr][teil(t * b.fps, 60) % b.px.length];
    for (let j = 0; j < b.h; j++) {
      if (y + j < 0 || y + j >= 180) continue;
      for (let i = 0; i < b.w; i++) {
        if (x + i < 0 || x + i >= 320) continue;
        const c = px[j * b.w + (spiegel ? b.w - 1 - i : i)]; if (c) f[(y + j) * 320 + x + i] = c;
      }
    }
  }
  punkt(f, x, y, c) { if (x >= 0 && x < 320 && y >= 0 && y < 180) f[y * 320 + x] = c; }
  glyphe(f, z, x, y, farbe) {
    const g = this.D.schrift[z];
    for (let p = 0; p < 2; p++) for (let j = 0; j < 7; j++) for (let i = 0; i < 5; i++) if (g[j] >> (4 - i) & 1) {
      if (p === 1) this.punkt(f, x + i, y + j, farbe);
      else for (let q = -1; q < 2; q++) for (let r = -1; r < 2; r++) this.punkt(f, x + i + r, y + j + q, this.D.fs);
    }
  }
  zahlen(f, n, x, y) { do { x -= 6; this.glyphe(f, 1 + n % 10, x, y, this.D.ft); n = teil(n, 10); } while (n > 0); }
  text(f, nr, y) {
    const t = this.D.texte[nr]; let von = 0;
    while (von < t.length) {
      let bis = von; while (bis < t.length && t[bis] >= 0) bis++;
      const x = 160 - (bis - von) * 3; for (let i = von; i < bis; i++) this.glyphe(f, t[i], x + (i - von) * 6, y, this.D.ft);
      von = bis + 1; y += 10;
    }
  }
}

// ---- Seite: Bild, Tasten, Controller, Töne ----
function start(d, td) {
  const c = document.getElementById("spiel"), g = c.getContext("2d"), bild = g.createImageData(320, 180), puffer = new Uint8Array(57600);
  const farben = [[0, 0, 0], ...d.farben.map(f => [1, 3, 5].map(i => parseInt(f.slice(i, i + 2), 16)))];
  const tasten = { ArrowLeft: 1, KeyA: 1, ArrowRight: 2, KeyD: 2, ArrowUp: 4, KeyW: 4, ArrowDown: 8, KeyS: 8, Space: 16, KeyK: 16, KeyX: 32, KeyL: 32, ControlLeft: 32 };
  const gedrueckt = new Set(); let finger = 0, s = new Lauf(d), ton = null, an = false, pause = false, vor = 0, rest = 0, nochmal = false, pad0 = 0;
  const knopf = document.getElementById("start"), tonKnopf = document.getElementById("ton");
  // Ton hört nur zu: Er liest s.Klang nach jedem Schritt und ändert am Ablauf nichts.
  let stumm = td.aus, klaenge = [], naechste = [];
  const tonAn = () => {
    ton = new AudioContext();
    klaenge = td.klang.map(v => v.map(t => { const r = atob(t), b = ton.createBuffer(1, r.length / 2, td.rate), f = b.getChannelData(0); for (let i = 0; i < f.length; i++) { const x = r.charCodeAt(i * 2) | r.charCodeAt(i * 2 + 1) << 8; f[i] = (x > 32767 ? x - 65536 : x) / 32768; } return b; }));
    naechste = klaenge.map(() => 0);
  };
  const schalter = () => { tonKnopf.textContent = stumm ? "Ton an" : "Ton aus"; };
  tonKnopf.onclick = () => { stumm = !stumm; schalter(); if (an && !pause) c.focus(); }; schalter();
  const klang = k => {
    if (!ton || stumm) return;
    klaenge.forEach((v, i) => { if (k >> i & 1 && v.length) { const q = ton.createBufferSource(); q.buffer = v[naechste[i]++ % v.length]; q.connect(ton.destination); q.start(); } });
  };
  const los = () => { an = true; pause = false; knopf.hidden = true; if (!ton && window.AudioContext) tonAn(); c.focus(); };
  const halt = () => { pause = true; knopf.textContent = "Weiter"; knopf.hidden = false; knopf.focus(); };
  knopf.onclick = los; document.getElementById("pause").onclick = () => { if (an && !pause) halt(); };
  addEventListener("keydown", e => {
    if (e.code === "Enter" || e.code === "NumpadEnter") { if (!an || pause) los(); else if (s.Modus !== 0) nochmal = true; e.preventDefault(); return; }
    if (e.code === "Escape" && an) { halt(); return; }
    if (e.code === "KeyM" && !e.repeat) { tonKnopf.click(); return; }
    if (tasten[e.code] && an && !pause) { gedrueckt.add(e.code); e.preventDefault(); }
  });
  addEventListener("keyup", e => gedrueckt.delete(e.code));
  addEventListener("blur", () => gedrueckt.clear());
  for (const b of document.querySelectorAll("[data-t]")) {
    const t = +b.dataset.t;
    b.onpointerdown = e => { finger |= t; b.setPointerCapture(e.pointerId); if (s.Modus !== 0 && t === 16) nochmal = true; e.preventDefault(); };
    b.onpointerup = b.onpointercancel = () => { finger &= ~t; };
  }
  const pad = () => {
    let e = 0;
    for (const p of navigator.getGamepads ? navigator.getGamepads() : []) if (p) {
      const k = i => p.buttons[i] && p.buttons[i].pressed;
      if (p.axes[0] < -0.4 || k(14)) e |= 1; if (p.axes[0] > 0.4 || k(15)) e |= 2; if (p.axes[1] < -0.5 || k(12)) e |= 4; if (p.axes[1] > 0.5 || k(13)) e |= 8;
      if (k(0)) e |= 16; if (k(1) || k(2)) e |= 32; if (k(9)) e |= 64;
    }
    return e;
  };
  const malen = () => { s.male(puffer); for (let i = 0; i < 57600; i++) { const f = farben[puffer[i]]; bild.data[i * 4] = f[0]; bild.data[i * 4 + 1] = f[1]; bild.data[i * 4 + 2] = f[2]; bild.data[i * 4 + 3] = 255; } g.putImageData(bild, 0, 0); };
  const lauf = jetzt => {
    requestAnimationFrame(lauf);
    const p = pad(), neu = p & ~pad0; pad0 = p;
    if ((!an || pause) && neu & 80) los();
    else if (an && !pause && s.Modus !== 0 && neu & 80) nochmal = true;
    rest = Math.min(rest + jetzt - vor, 100); vor = jetzt;
    if (nochmal) { s = new Lauf(d); nochmal = false; }
    if (an && !pause) { let e = (finger | p) & 63; for (const t of gedrueckt) e |= tasten[t]; while (rest >= 1000 / 60) { rest -= 1000 / 60; const m = s.Modus, lv = s.Lv; s.schritt(e); if (m === 0) klang(s.Klang | (s.Lv !== lv ? 128 : 0)); } } else rest = 0;
    malen();
  };
  // Für Vergleichsläufe: Band abspielen und das letzte Bild liefern.
  window.trendoBand = band => { pause = true; an = true; s = new Lauf(d); const h = []; for (const e of band) { s.schritt(e); h.push(s.summe()); } malen(); return { summen: h, bild: Array.from(puffer) }; };
  requestAnimationFrame(lauf);
}
if (typeof module !== "undefined") module.exports = { Lauf }; else start(JSON.parse(document.getElementById("daten").textContent), JSON.parse(document.getElementById("tondaten").textContent));
