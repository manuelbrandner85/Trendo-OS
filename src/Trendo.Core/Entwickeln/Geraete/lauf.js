// Regeln der App. Dieselbe Logik läuft im Trendo-Studio und in der Android-App (Lauf.kt).
"use strict";
class AppLauf {
  constructor(plan, uhr) {
    this.p = plan; this.uhr = uhr; this.weg = []; this.zeile = null; this.liste = null; this.werte = new Map(); this.listen = new Map(); this.timer = false; this.wirkung = []; this.ab = 0; this.arbeit = 0; this.auf = false;
    for (const w of plan.werte) this.werte.set(w.id, w.start);
    for (const l of plan.listen) this.listen.set(l.id, l.start.map(f => ({ f: [...f], h: false })));
    this.seite = plan.seiten[0].id;
  }
  // Je Bedienung bleiben höchstens die letzten zehn Wirkungen, es öffnet sich höchstens eine Adresse, und die Rechenarbeit ist begrenzt.
  beginn() { this.ab = this.wirkung.length; this.arbeit = 0; this.auf = false; }
  wirke(w) { if (w.startsWith("oeffnen:")) { if (this.auf) return; this.auf = true; } if (this.wirkung.length - this.ab >= 10) this.wirkung.splice(this.wirkung.findIndex((x, i) => i >= this.ab && !x.startsWith("oeffnen:")), 1); this.wirkung.push(w); }
  starten() { this.beginn(); this.ereignis("start", "", -1); this.ereignis("seite", this.seite, -1); }
  tippen(teil) { this.beginn(); this.ereignis("tippen", teil, -1); }
  zeileTippen(teil, nr) { this.beginn(); this.ereignis("zeile", teil, nr); }
  eingabe(wert, text) { this.beginn(); if (this.setze(wert, text)) this.ereignis("aendert", wert, -1); }
  zurueck() { this.beginn(); if (this.heim()) this.ereignis("seite", this.seite, -1); }
  takt(sekunden) { this.beginn(); for (let i = 0; i < Math.min(sekunden, 86400) && this.timer; i++) this.ereignis("takt", "", -1); }

  static zahl(t) {
    const m = /^(-?)([0-9]{1,9})(?:[.,]([0-9]{1,2}))?$/.exec(t.replace(/^ +| +$/g, "")); if (!m) return null;
    const n = BigInt(m[2]) * 100n + BigInt(m[3] ? m[3].padEnd(2, "0") : 0); return m[1] ? -n : n;
  }
  static zwei(n) { return String(n).padStart(2, "0"); }
  static zahlText(n) { const a = n < 0n ? -n : n, k = a % 100n; return (n < 0n ? "-" : "") + a / 100n + (k === 0n ? "" : k % 10n === 0n ? "," + k / 10n : "," + AppLauf.zwei(k)); }
  static geld(n) { const a = n < 0n ? -n : n; return (n < 0n ? "-" : "") + a / 100n + "," + AppLauf.zwei(a % 100n); }
  static zeit(n) { let s = n / 100n; if (s < 0n) s = 0n; const h = s / 3600n; return (h > 0n ? h + ":" + AppLauf.zwei(s / 60n % 60n) : "" + s / 60n) + ":" + AppLauf.zwei(s % 60n); }
  static runde(a, b) { const neg = (a < 0n) !== (b < 0n); if (a < 0n) a = -a; if (b < 0n) b = -b; const q = (2n * a + b) / (2n * b); return neg ? -q : q; }
  static adresseGut(t) { return t.length <= 500 && /^https:\/\/[A-Za-z0-9.-]+(:[0-9]{1,5})?([/?#][!#-&(-;=?-\[\]_a-z~]*)?$/.test(t); }
  static kurz(t) { if (t.length <= 500) return t; t = t.slice(0, 500); const c = t.charCodeAt(499); return c >= 0xd800 && c <= 0xdbff ? t.slice(0, 499) : t; }

  wert(key) {
    this.arbeit++;
    if (key === "heute" || key === "uhrzeit") return this.uhr(key);
    const i = key.indexOf("."), vorn = i < 0 ? key : key.slice(0, i), hinten = i < 0 ? "" : key.slice(i + 1);
    if (vorn === "zeile") return /^[1-4]$/.test(hinten) ? (this.zeile && this.zeile.f[hinten - 1]) ?? "" : null;
    if (this.werte.has(vorn)) {
      const w = this.werte.get(vorn); if (hinten === "") return w; if (hinten !== "zeit" && hinten !== "geld") return null;
      const n = AppLauf.zahl(w); return n === null ? w : hinten === "zeit" ? AppLauf.zeit(n) : AppLauf.geld(n);
    }
    const l = this.listen.get(vorn); if (!l) return null; this.arbeit += l.length;
    if (hinten === "anzahl") return "" + l.length;
    if (hinten === "offen") return "" + l.filter(x => !x.h).length;
    if (!/^summe[1-4]$/.test(hinten)) return null;
    let summe = 0n; for (const x of l) { const n = AppLauf.zahl(x.f[hinten[5] - 1] ?? ""); if (n !== null) summe += n; } return AppLauf.geld(summe);
  }
  fuelle(text) { return text.replace(/\{([a-z][a-z0-9_]*(?:\.[a-z0-9]+)?)\}/g, (ganz, key) => this.wert(key) ?? ganz); }
  falls(r) {
    if (r.fallsWert === "") return true;
    const a = this.wert(r.fallsWert) ?? ""; if (r.fallsOp === "leer") return a === ""; if (r.fallsOp === "nichtleer") return a !== "";
    const b = this.fuelle(r.fallsZu), x = AppLauf.zahl(a), y = AppLauf.zahl(b), beide = x !== null && y !== null;
    switch (r.fallsOp) {
      case "gleich": return beide ? x === y : a === b;
      case "ungleich": return beide ? x !== y : a !== b;
      case "groesser": return beide && x > y;
      case "kleiner": return beide && x < y;
      case "mindestens": return beide && x >= y;
      default: return beide && x <= y;
    }
  }

  setze(id, text) { text = AppLauf.kurz(text); if (this.werte.get(id) === text) return false; this.werte.set(id, text); return true; }
  halt(meldung) { this.wirke("meldung:" + meldung); return false; }
  heim() { if (this.weg.length === 0) { this.wirke("ende"); return false; } this.seite = this.weg.pop(); return true; }
  verloren() { if (this.zeile && !this.liste.includes(this.zeile)) this.zeile = null; }
  spalten(anzahl, text) { const t = text.split("|"); return Array.from({ length: anzahl }, (_, i) => i < t.length ? AppLauf.kurz(this.fuelle(t[i]).replace(/^ +| +$/g, "")) : ""); }
  teil(id) { for (const s of this.p.seiten) for (const t of s.teile) if (t.id === id) return t; return null; }

  ereignis(wenn, ziel, nr) {
    if (wenn === "zeile") { const l = this.listen.get(this.teil(ziel).ziel); if (nr < 0 || nr >= l.length) return; this.liste = l; this.zeile = l[nr]; }
    const offen = [[wenn, ziel]]; let schritte = 0;
    while (offen.length > 0) {
      if (++schritte > 50) { this.kreis(wenn); return; }
      const [w, z] = offen.shift();
      for (const r of this.p.regeln.filter(r => r.wenn === w && r.ziel === z && this.falls(r))) for (const t of r.dann) { if (++this.arbeit > 2000000) { this.kreis(wenn); return; } if (!this.tue(t, offen)) return; }
    }
  }
  kreis(wenn) { if (wenn === "takt") this.timer = false; this.halt("Die Regeln drehen sich im Kreis."); }
  tue(t, offen) {
    const keineZahl = "Bitte eine Zahl eintragen, zum Beispiel 12,50.", leer = "Bitte zuerst ausfüllen.";
    switch (t.was) {
      case "setze": {
        let w = this.fuelle(t.text); const art = this.p.werte.find(x => x.id === t.ziel).art;
        if (art === "zahl") { const n = AppLauf.zahl(w); if (n === null) return this.halt(keineZahl); w = AppLauf.zahlText(n); } else if (art === "janein") w = w === "ja" ? "ja" : "nein";
        if (this.setze(t.ziel, w)) offen.push(["aendert", t.ziel]); return true;
      }
      case "plus": case "minus": case "mal": case "geteilt": {
        const a = AppLauf.zahl(this.werte.get(t.ziel)), b = AppLauf.zahl(this.fuelle(t.text)); if (a === null || b === null) return this.halt(keineZahl);
        if (t.was === "geteilt" && b === 0n) return this.halt("Durch null teilen geht nicht.");
        const n = t.was === "plus" ? a + b : t.was === "minus" ? a - b : t.was === "mal" ? AppLauf.runde(a * b, 100n) : AppLauf.runde(a * 100n, b);
        if (n > 99999999999n || n < -99999999999n) return this.halt("Die Zahl ist zu groß.");
        if (this.setze(t.ziel, AppLauf.zahlText(n))) offen.push(["aendert", t.ziel]); return true;
      }
      case "umschalten": this.setze(t.ziel, this.werte.get(t.ziel) === "ja" ? "nein" : "ja"); offen.push(["aendert", t.ziel]); return true;
      case "liste_dazu": {
        const l = this.listen.get(t.ziel), f = this.spalten(this.p.listen.find(x => x.id === t.ziel).felder.length, t.text);
        if (f[0] === "") return this.halt(leer); if (l.length >= 500) return this.halt("Die Liste ist voll."); l.push({ f, h: false }); return true;
      }
      case "liste_leeren": this.listen.get(t.ziel).length = 0; this.verloren(); return true;
      case "liste_erledigte": { const l = this.listen.get(t.ziel), b = l.filter(x => !x.h); l.length = 0; l.push(...b); this.verloren(); return true; }
      case "zeile_haken": case "zeile_weg": case "zeile_aendern": {
        if (!this.zeile) return this.halt("Bitte zuerst eine Zeile wählen.");
        if (t.was === "zeile_haken") this.zeile.h = !this.zeile.h;
        else if (t.was === "zeile_weg") { this.liste.splice(this.liste.indexOf(this.zeile), 1); this.verloren(); }
        else { const f = this.spalten(this.zeile.f.length, t.text); if (f[0] === "") return this.halt(leer); this.zeile.f = f; }
        return true;
      }
      case "seite": if (t.ziel === this.seite) return true; this.weg.push(this.seite); if (this.weg.length > 20) this.weg.shift(); this.seite = t.ziel; offen.push(["seite", this.seite]); return true;
      case "zurueck": if (this.heim()) offen.push(["seite", this.seite]); return true;
      case "meldung": this.wirke("meldung:" + AppLauf.kurz(this.fuelle(t.text))); return true;
      case "timer_start": this.timer = true; return true;
      case "timer_stop": this.timer = false; return true;
      case "vibrieren": this.wirke("vibrieren"); return true;
      default: { const u = this.fuelle(t.text); if (!AppLauf.adresseGut(u)) return this.halt("Diese Adresse lässt sich nicht öffnen. Sie muss mit https:// anfangen."); this.wirke("oeffnen:" + u); return true; }
    }
  }

  static mask(s) { return s.replace(/\\/g, "\\\\").replace(/\n/g, "\\n").replace(/\r/g, "\\r").replace(/\t/g, "\\t"); }
  static frei(s) { return s.replace(/\\([^])/g, (_, c) => c === "n" ? "\n" : c === "r" ? "\r" : c === "t" ? "\t" : c); }
  sichern(stand) {
    let b = ""; for (const w of this.p.werte) if (w.merken) b += "w\t" + w.id + "\t" + AppLauf.mask(this.werte.get(w.id)) + "\n";
    for (const l of this.p.listen) if (l.merken) { b += "l\t" + l.id + "\n"; for (const z of this.listen.get(l.id)) b += "z\t" + l.id + "\t" + (z.h ? "1" : "0") + z.f.map(f => "\t" + AppLauf.mask(f)).join("") + "\n"; }
    return this.timer ? b + "t\t" + stand + "\n" : b;
  }
  laden(text) {
    let stand = -1; const wert = id => this.p.werte.find(w => w.id === id && w.merken), liste = id => this.p.listen.find(l => l.id === id && l.merken);
    for (const zeile of text.split("\n")) {
      const t = zeile.split("\t"); if (t.length < 2) continue;
      if (t[0] === "w" && t.length === 3 && wert(t[1])) this.werte.set(t[1], AppLauf.kurz(AppLauf.frei(t[2])));
      else if (t[0] === "l" && liste(t[1])) this.listen.get(t[1]).length = 0;
      else if (t[0] === "z" && liste(t[1]) && t.length === 3 + liste(t[1]).felder.length && this.listen.get(t[1]).length < 500) this.listen.get(t[1]).push({ h: t[2] === "1", f: t.slice(3).map(f => AppLauf.kurz(AppLauf.frei(f))) });
      else if (t[0] === "t" && /^[0-9]{1,12}$/.test(t[1])) { this.timer = true; stand = Number(t[1]); }
    }
    return stand;
  }
}
globalThis.AppLauf = AppLauf;
