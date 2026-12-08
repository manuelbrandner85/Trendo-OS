// Chatbot ohne Server und ohne Fremdcode. Er sendet nichts. Einbinden: script-Element mit src="chatbot.js" und defer.
(() => {
  "use strict";
  const D = "__DATEN__", SEITE = "__SEITE__";
  const falten = t => t.normalize("NFC").toLowerCase().replace(/ä/g, "ae").replace(/ö/g, "oe").replace(/ü/g, "ue").replace(/ß/g, "ss").normalize("NFD").replace(/[̀-ͯ]/g, "").trim();
  const stamm = w => { if (w.length > 4 && !/^[0-9]/.test(w)) for (const e of ["ern", "em", "en", "er", "es", "e", "n", "s"]) if (w.endsWith(e) && w.length - e.length >= 3) return w.slice(0, -e.length); return w; };
  const einFehler = (a, b) => { if (a.length > b.length) [a, b] = [b, a]; if (b.length - a.length > 1) return false; let i = 0; while (i < a.length && a[i] === b[i]) i++; return a.length === b.length ? a.slice(i + 1) === b.slice(i + 1) || i + 1 < a.length && a[i] === b[i + 1] && a[i + 1] === b[i] && a.slice(i + 2) === b.slice(i + 2) : a.slice(i) === b.slice(i + 1); };
  const passt = (a, b) => { const n = Math.min(a.length, b.length); return a === b || n >= 5 && !/^[0-9]/.test(a) && (a.startsWith(b) || b.startsWith(a) || n >= 6 && einFehler(a, b)); };
  const zahl = t => /^[+-]?[0-9]{1,12}([.,][0-9]{1,6})?$/.test(t.trim()) ? Number(t.trim().replace(",", ".")) : null;
  const runden = x => Math.floor(x * 1e6 + 0.5);

  class Gespraech {
    constructor(d) { this.d = d; this.s = new Map(d.schritte.map(s => [s.id, s])); this.stopp = new Set(d.stopp); this.mensch = d.schritte.find(s => s.art === "mensch"); }
    start() { this.werte = new Map(); this.ende = false; this.offen = []; this.aus = []; this.weiter(this.d.start); return this.aus; }
    ein(t) { return t.replace(/\{([a-zäöüß][a-zäöüß0-9_]{0,29})\}/g, (_, n) => this.werte.get(n) || ""); }
    knoepfe(s) { return s.art === "auswahl" ? s.wege.map(w => w.text) : s.art === "wissen" && s.nach ? [this.d.fertig] : []; }
    sagt(art, text, quelle = "", knoepfe = []) { this.aus.push({ art, text, quelle, knoepfe }); }
    weiter(id) {
      for (let n = 0; n < 60; n++) {
        const s = this.s.get(id);
        if (!s) { this.ende = true; return; }
        if (s.art === "nachricht") { this.sagt("bot", this.ein(s.text)); id = s.nach; }
        else if (s.art === "setzen") { this.werte.set(s.variable, this.ein(s.text)); id = s.nach; }
        else if (s.art === "bedingung") { const w = s.wege.find(x => this.stimmt(x)); id = w ? w.ziel : s.nach; }
        else if (s.art === "mensch" || s.art === "ende") { this.sagt(s.art === "mensch" ? "mensch" : "bot", this.ein(s.text)); this.ende = true; return; }
        else { this.bei = id; this.sagt("bot", this.ein(s.text), "", this.knoepfe(s)); return; }
      }
      this.sagt("fehler", "Der Ablauf dreht sich im Kreis. Bitte beginn neu."); this.ende = true;
    }
    stimmt(w) {
      const v = this.werte.get(w.variable) || "", a = falten(v), z = falten(w.wert), p = zahl(v), q = zahl(w.wert), beide = p !== null && q !== null, gleich = beide ? p === q : a === z;
      switch (w.vergleich) { case "gleich": return gleich; case "ungleich": return !gleich; case "enthaelt": return z.length > 0 && a.includes(z); case "groesser": return beide && p > q; case "kleiner": return beide && p < q; default: return a.length === 0; }
    }
    falsch(art, t) {
      if (art === "zahl" && zahl(t) === null) return "Bitte schreib eine Zahl.";
      if (art === "email" && !/^[^\s@]{1,64}@[^\s@]{1,180}\.[^\s@]{2,20}$/.test(t)) return "Das ist keine E-Mail-Adresse.";
      if (art === "datum") { const m = /^([0-9]{1,2})\.([0-9]{1,2})\.([0-9]{4})$/.exec(t) || [], [d, o, j] = [+m[1], +m[2], +m[3]], feb = j % 4 === 0 && j % 100 !== 0 || j % 400 === 0 ? 29 : 28; if (!(j >= 1 && d >= 1 && d <= [31, feb, 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][o - 1])) return "Bitte schreib das Datum so: 24.12.2026"; }
      return null;
    }
    wahl(s, f) { const g = s.wege.find(w => falten(w.text) === f); if (g) return g; if (/^[0-9]{1,2}$/.test(f) && +f >= 1 && +f <= s.wege.length) return s.wege[+f - 1]; if (f.length < 3) return null; const l = s.wege.filter(w => falten(w.text).includes(f)); return l.length === 1 ? l[0] : null; }
    suchen(frage) {
      const l = this.d.wissen, f = [...new Set((falten(frage).match(/[a-z0-9]+/g) || []).map(stamm).filter(w => !this.stopp.has(w)))].slice(0, 40); if (!f.length || !l.length) return null;
      const tr = f.map(w => l.map(s => s.w.some(x => passt(w, x)))), g = tr.map(t => { const n = t.filter(x => x).length; return Math.log(1 + (l.length - n + 0.5) / (n + 0.5)); }), summe = g.reduce((a, b) => a + b, 0); let best = null;
      l.forEach((s, i) => { let a = 0, k = 0; f.forEach((w, j) => { if (tr[j][i]) { a += g[j]; if (s.k.some(x => passt(w, x))) k++; } }); a = runden(a / summe); if (a > 0 && (!best || a > best.a || a === best.a && k > best.k)) best = { s, a, k }; });
      return best && best.a >= runden(this.d.schwelle) ? best.s : null;
    }
    willMensch(f, frei) { const u = this.d.wunsch, l = (f.match(/[a-z0-9]+/g) || []).filter(x => !u.fuell.includes(x)), w = l.filter(x => !u.tun.includes(x)), tun = l.length - w.length; return w.length === 1 && tun <= 1 && (u.wer.includes(w[0]) && (tun === 1 || !frei) || u.werTun.includes(w[0]) && tun === 1); }
    sag(eingabe) {
      this.aus = []; const t = eingabe.trim().slice(0, 500), s = this.s.get(this.bei); if (this.ende || !t || !s) return this.aus; const f = falten(t);
      if (this.mensch && f === falten(this.d.mensch)) { this.weiter(this.mensch.id); return this.aus; }
      if (this.mensch && (s.art !== "auswahl" || !this.wahl(s, f)) && this.willMensch(f, s.art === "frage" && !["zahl", "email", "datum"].includes(s.eingabe))) { this.weiter(this.mensch.id); return this.aus; }
      if (s.art === "frage") { const nein = this.falsch(s.eingabe, t); if (nein) { this.sagt("fehler", nein, "", this.mensch ? [this.d.mensch] : []); return this.aus; } if (s.variable) this.werte.set(s.variable, t); this.weiter(s.nach); return this.aus; }
      const w = s.art === "auswahl" ? this.wahl(s, f) : null; if (w) { if (s.variable) this.werte.set(s.variable, w.text); this.weiter(w.ziel || s.nach); return this.aus; }
      if (s.art === "wissen" && s.nach && ["fertig", "zurueck", "nein", "nein danke", "danke"].includes(f)) { this.weiter(s.nach); return this.aus; }
      const r = this.suchen(t); if (r) this.sagt("wissen", r.t, r.q, this.knoepfe(s)); else { this.offen.push(t); this.sagt("nichts", this.d.nichts, "", this.mensch ? [...this.knoepfe(s), this.d.mensch] : this.knoepfe(s)); }
      return this.aus;
    }
  }
  if (typeof document === "undefined") { module.exports = { Gespraech, D }; return; }

  // ---------- Oberfläche ----------
  const el = (tag, attr = {}, ...kinder) => { const e = document.createElement(tag); for (const [k, v] of Object.entries(attr)) if (typeof v === "string") e.setAttribute(k, v); else e[k] = v; e.append(...kinder); return e; };
  const rgb = [1, 3, 5].map(i => parseInt(D.farbe.slice(i, i + 2), 16) / 255).map(c => c <= .04045 ? c / 12.92 : ((c + .055) / 1.055) ** 2.4), hell = .2126 * rgb[0] + .7152 * rgb[1] + .0722 * rgb[2], schrift = (hell + .05) / .05 >= 1.05 / (hell + .05) ? "#000000" : "#ffffff";
  const STIL = `:host{all:initial;font:16px/1.5 system-ui,sans-serif;--g:#fff;--t:#1c1d20;--r:#70747c;--b:#f0f0ee;--l:#555960;color:var(--t)}
@media (prefers-color-scheme:dark){:host{--g:#17181c;--t:#f2f0ea;--r:#858a94;--b:#25272d;--l:#b8bcc4}}
*{box-sizing:border-box}[hidden]{display:none!important}.fenster,.auf{font:16px/1.5 system-ui,sans-serif;color-scheme:light dark}
button,input,a{min-height:44px;border-radius:9px;font:inherit}
.haupt{background:${D.farbe};color:${schrift};border:1px solid var(--r);font-weight:600;padding:8px 16px;cursor:pointer}
.auf{position:fixed;right:20px;bottom:20px;z-index:2147483000;min-height:52px;max-width:calc(100vw - 40px);padding:12px 22px;border-radius:26px;box-shadow:0 4px 18px #0005}
.fenster{display:flex;flex-direction:column;background:var(--g);color:var(--t);overflow:hidden}
.klein{position:fixed;right:12px;bottom:12px;z-index:2147483001;width:min(390px,calc(100vw - 24px));height:min(600px,calc(100dvh - 24px));border:1px solid var(--r);border-radius:14px;box-shadow:0 8px 34px #0006}
.gross{height:100dvh;max-width:760px;margin:0 auto}
header{display:flex;flex-wrap:wrap;gap:8px;align-items:center;padding:12px 16px;border-bottom:1px solid var(--r)}h1,h2{font-size:18px;margin:0;flex:1 1 120px;overflow-wrap:anywhere}
.log{flex:1;min-height:0;overflow-y:auto;padding:14px 16px;display:flex;flex-direction:column;gap:10px}.log>*{flex-shrink:0}.info{margin:0;font-size:14px;color:var(--l)}
.von{max-width:86%;padding:9px 13px;border-radius:12px;white-space:pre-wrap;overflow-wrap:anywhere;background:var(--b);align-self:flex-start}.ich{align-self:flex-end;background:${D.farbe};color:${schrift}}
.quelle{display:block;margin-top:6px;font-size:14px;color:var(--l)}.wahl{display:flex;flex-wrap:wrap;gap:8px}
.knopf{display:inline-flex;align-items:center;padding:8px 14px;border:1px solid var(--r);background:var(--g);color:var(--t);cursor:pointer;text-decoration:none;text-align:left;overflow-wrap:anywhere}
form{display:grid;grid-template-columns:1fr auto;gap:4px 8px;padding:10px 16px 14px;border-top:1px solid var(--r)}label{grid-column:1/-1;font-size:14px;color:var(--l)}input{min-width:0;padding:8px 12px;border:1px solid var(--r);background:var(--g);color:var(--t)}
:focus-visible{outline:3px solid #3b82f6;outline-offset:2px}.log:focus-visible{outline-offset:-3px}.nur{position:absolute;width:1px;height:1px;overflow:hidden;clip-path:inset(50%)}`;
  const blatt = t => { const s = new CSSStyleSheet(); s.replaceSync(t); return s; };
  const speicher = "chatbot-offen:" + D.name, gemerkt = () => { try { return new Map(JSON.parse(localStorage.getItem(speicher) || "[]")); } catch { return new Map(); } };

  const bauen = () => {
    const wirt = el("div"), w = wirt.attachShadow({ mode: "open" }); w.adoptedStyleSheets = [blatt(STIL)];
    if (SEITE) document.adoptedStyleSheets = [blatt("html{color-scheme:light dark}body{margin:0;background:#fff}@media (prefers-color-scheme:dark){body{background:#17181c}}")];
    const g = new Gespraech(D), verlauf = [], log = el("div", { class: "log", role: "log", "aria-label": "Gespräch", tabindex: "0" }), feld = el("input", { id: "f", autocomplete: "off", maxlength: "500" });
    const form = el("form", {}, el("label", { for: "f" }, "Deine Nachricht"), feld, el("button", { class: "haupt", type: "submit" }, "Senden")), neu = el("button", { class: "knopf", type: "button" }, "Neu beginnen"), zu = el("button", { class: "knopf", type: "button", hidden: SEITE }, "Schließen");
    const fenster = el(SEITE ? "main" : "section", { class: "fenster " + (SEITE ? "gross" : "klein"), "aria-label": D.name, hidden: !SEITE }, el("header", {}, el(SEITE ? "h1" : "h2", {}, D.name), neu, zu), log, form), auf = el("button", { class: "haupt auf", type: "button", hidden: SEITE }, D.name);
    if (!SEITE) fenster.setAttribute("role", "dialog");
    w.append(auf, fenster); document.body.append(wirt);
    const kontakt = () => {
      const k = D.kontakt, z = el("div", { class: "wahl" }); if (!k) return z;
      if (k.mail) { const a = el("a", { class: "knopf", href: "mailto:" + k.mail }, "E-Mail mit diesem Gespräch schreiben"); a.addEventListener("click", () => { a.href = `mailto:${k.mail}?subject=${encodeURIComponent("Frage über den Chatbot")}&body=${encodeURIComponent([...verlauf.join("\r\n")].slice(-1200).join(""))}`; }); z.append(a); }
      if (k.telefon) z.append(el("a", { class: "knopf", href: "tel:" + k.telefon.replace(/[^+0-9]/g, "") }, "Anrufen: " + k.telefon));
      if (k.web) z.append(el("a", { class: "knopf", href: k.web, target: "_blank", rel: "noopener noreferrer" }, "Webseite öffnen"));
      return z;
    };
    const zeigen = aus => {
      log.querySelectorAll(".alt").forEach(x => x.remove());
      for (const a of aus) { const e = el("div", { class: "von" }, el("span", { class: "nur" }, "Chatbot: "), a.text); if (a.quelle) e.append(el("span", { class: "quelle" }, "Quelle: " + a.quelle)); log.append(e); verlauf.push("Chatbot: " + a.text); if (a.art === "mensch") { if (D.kontakt && D.kontakt.name) e.append(el("span", { class: "quelle" }, "Ansprechperson: " + D.kontakt.name)); log.append(kontakt()); } }
      const l = aus[aus.length - 1];
      if (l && l.knoepfe.length) log.append(el("div", { class: "wahl alt" }, ...l.knoepfe.map(t => { const b = el("button", { class: "knopf", type: "button" }, t); b.addEventListener("click", () => { sag(t); (g.ende ? neu : feld).focus(); }); return b; })));
      form.hidden = g.ende; if (g.ende) log.append(el("p", { class: "info" }, "Das Gespräch ist zu Ende.")); log.scrollTop = log.scrollHeight;
    };
    const merken = t => { if (!D.merken) return; const m = gemerkt(); if (m.size < 500 || m.has(t)) m.set(t, (m.get(t) || 0) + 1); try { localStorage.setItem(speicher, JSON.stringify([...m])); } catch { /* Browser ohne Speicher: keine Auswertung */ } };
    const sag = t => { if (!t.trim() || g.ende) return; log.append(el("div", { class: "von ich" }, el("span", { class: "nur" }, "Du: "), t)); verlauf.push("Ich: " + t); const n = g.offen.length; zeigen(g.sag(t)); if (g.offen.length > n) merken(t.trim()); };
    const los = () => { log.replaceChildren(el("p", { class: "info" }, D.offenlegung + (D.hinweis ? " " + D.hinweis : "") + (D.merken ? " Fragen ohne Antwort merkt sich nur dieser Browser." : ""))); verlauf.length = 0; zeigen(g.start()); };
    form.addEventListener("submit", e => { e.preventDefault(); const t = feld.value; feld.value = ""; sag(t); if (g.ende) neu.focus(); });
    neu.addEventListener("click", () => { los(); feld.focus(); });
    const schalten = an => { fenster.hidden = !an; auf.hidden = an; (an ? (g.ende ? neu : feld) : auf).focus(); };
    auf.addEventListener("click", () => schalten(true)); zu.addEventListener("click", () => schalten(false)); fenster.addEventListener("keydown", e => { if (e.key === "Escape" && !SEITE) schalten(false); });
    los();
    if (SEITE && D.merken && location.hash === "#auswertung") { const m = gemerkt(); log.prepend(el("a", { class: "knopf", download: "offene-fragen.json", href: "data:application/json;charset=utf-8," + encodeURIComponent(JSON.stringify({ offen: [...m].map(([frage, zahl]) => ({ frage, zahl })) })) }, "Offene Fragen sichern: " + m.size)); log.scrollTop = 0; }
  };
  if (document.body) bauen(); else addEventListener("DOMContentLoaded", bauen);
})();
