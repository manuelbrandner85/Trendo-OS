// Oberfläche der Web-App. Baut die Seiten aus plan.js, ohne weitere Bibliotheken.
"use strict";
(() => {
  const plan = globalThis.PLAN, tv = plan.geraet === "tv", wurzel = document.getElementById("app"), status = document.getElementById("meldung"), merk = "trendo-app:" + plan.paket;
  const jetzt = () => Math.floor(Date.now() / 1000);
  const lauf = new AppLauf(plan, k => { const d = new Date(), z = AppLauf.zwei; return k === "heute" ? z(d.getDate()) + "." + z(d.getMonth() + 1) + "." + d.getFullYear() : z(d.getHours()) + ":" + z(d.getMinutes()); });
  let gezeigt = "", auffrischen = [], stand = -1, bild = 0, bildSeit = 0, bildPause = false, wach = null, stumm = false, aus = 0;
  try { stand = lauf.laden(localStorage.getItem(merk) ?? ""); } catch { melden("Dieser Browser merkt sich keine Daten."); }
  if (stand < 0) stand = jetzt();

  function melden(text) { status.textContent = text; status.hidden = false; clearTimeout(aus); aus = setTimeout(() => { status.hidden = true; status.textContent = ""; }, 6000); }
  const neu = (tag, klasse, text) => { const e = document.createElement(tag); if (klasse) e.className = klasse; if (text !== undefined) e.textContent = text; return e; };
  const text = (e, t) => { auffrischen.push(() => { const x = lauf.fuelle(t.text); if (e.textContent !== x) e.textContent = x; }); return e; };

  function teil(t) {
    switch (t.art) {
      case "titel": return text(neu("h1"), t);
      case "text": return text(neu("p"), t);
      case "gross": return text(neu("p", "gross"), t);
      case "knopf": { const b = text(neu("button", t.haupt ? "haupt" : ""), t); b.type = "button"; b.onclick = () => { lauf.tippen(t.id); nachher(); }; return b; }
      case "eingabe": case "zahlfeld": {
        const l = neu("label"), f = neu("input"); l.append(text(neu("span"), t), f); f.type = "text"; f.autocomplete = "off"; f.maxLength = t.art === "zahlfeld" ? 13 : 500; if (t.art === "zahlfeld") f.inputMode = "decimal";
        f.oninput = () => { lauf.eingabe(t.ziel, f.value); nachher(); }; auffrischen.push(() => { const w = lauf.werte.get(t.ziel); if (f.value !== w) f.value = w; }); return l;
      }
      case "schalter": { const l = neu("label", "schalter"), f = neu("input"); f.type = "checkbox"; f.setAttribute("role", "switch"); l.append(f, text(neu("span"), t)); f.onchange = () => { lauf.eingabe(t.ziel, f.checked ? "ja" : "nein"); nachher(); }; auffrischen.push(() => { f.checked = lauf.werte.get(t.ziel) === "ja"; }); return l; }
      case "fortschritt": { const l = neu("label"), b = neu("progress"); b.max = t.zahl; l.append(text(neu("span"), t), b); auffrischen.push(() => { b.value = Math.min(t.zahl, Math.max(0, Number((AppLauf.zahl(lauf.werte.get(t.ziel)) ?? 0n) / 100n))); }); return l; }
      case "bild": { const b = neu("img"), q = plan.bilder.find(x => x.id === t.ziel); b.src = q.datei; b.alt = t.text; return b; }
      case "diashow": {
        const k = neu("button", "dia"), b = neu("img"); k.type = "button"; k.append(b); k.onclick = () => { bildPause = !bildPause; bildSeit = jetzt(); melden(bildPause ? "Diashow angehalten" : "Diashow läuft"); };
        auffrischen.push(() => { const q = plan.bilder[bild % plan.bilder.length]; if (b.getAttribute("src") !== q.datei) { b.src = q.datei; b.alt = q.name; } }); return k;
      }
      default: return liste(t);
    }
  }
  function liste(t) {
    const k = neu("div"), waehlbar = plan.regeln.some(r => r.wenn === "zeile" && r.ziel === t.id); let alt = null;
    auffrischen.push(() => {
      const z = lauf.listen.get(t.ziel), jetztBild = JSON.stringify(z); if (jetztBild === alt) return; alt = jetztBild;
      const fokus = [...k.querySelectorAll(".zeile")].indexOf(document.activeElement); k.replaceChildren(); if (z.length === 0 && t.text) { k.append(neu("p", "", lauf.fuelle(t.text))); return; }
      const ul = neu("ul"); k.append(ul);
      z.forEach((x, i) => {
        const li = neu("li"), e = neu(waehlbar ? "button" : "div", "zeile" + (x.h ? " fertig" : "")); if (waehlbar) { e.type = "button"; e.onclick = () => { lauf.zeileTippen(t.id, i); nachher(); }; } else if (tv) e.tabIndex = 0;
        e.append(neu("span", "eins", (x.h ? "✓ " : "") + x.f[0])); const rest = x.f.slice(1).filter(f => f && !f.startsWith("https://")).join(" · "); if (rest) e.append(neu("span", "zwei", rest)); li.append(e); ul.append(li);
      });
      if (fokus >= 0) k.querySelectorAll(".zeile")[Math.min(fokus, z.length - 1)].focus();
    });
    return k;
  }

  function seite() {
    const s = plan.seiten.find(x => x.id === lauf.seite), erste = gezeigt === ""; gezeigt = s.id; auffrischen = []; bildSeit = jetzt(); document.title = s.name === plan.name ? plan.name : s.name + " – " + plan.name; wurzel.replaceChildren();
    wurzel.className = s.teile.length === 1 && s.teile[0].art === "diashow" ? "voll" : ""; const allein = t => ["liste", "bild", "diashow", "titel"].includes(t.art); let r = null, vorn = null;
    for (const t of s.teile) { if (!(t.neben && r && !allein(t) && !allein(vorn))) { r = neu("div", "reihe"); vorn = t; wurzel.append(r); } r.append(teil(t)); }
    auffrischen.forEach(f => f()); scrollTo(0, 0); if (tv) wege()[0]?.[0].focus(); else if (!erste) wurzel.focus(); bildschirmAn(s.wach);
  }
  async function bildschirmAn(an) { try { if (wach) { await wach.release(); wach = null; } if (an && navigator.wakeLock && document.visibilityState === "visible") wach = await navigator.wakeLock.request("screen"); } catch (e) { console.info("Bildschirm bleibt nicht von selbst an: " + e.name); } }

  function nachher() {
    if (gezeigt !== lauf.seite) seite(); else auffrischen.forEach(f => f());
    for (const w of lauf.wirkung.splice(0)) {
      if (w.startsWith("meldung:")) melden(w.slice(8)); else if (w === "vibrieren") navigator.vibrate?.(300); else if (w.startsWith("oeffnen:")) open(w.slice(8), "_blank", "noopener,noreferrer"); else melden("Zum Beenden schließ das Fenster.");
    }
    const tiefe = lauf.weg.length, da = history.state?.t ?? 0; if (tiefe > da) history.pushState({ t: tiefe }, ""); else if (tiefe < da) { stumm = true; history.go(tiefe - da); }
    try { localStorage.setItem(merk, lauf.sichern(stand)); } catch (e) { console.info("Merken geht hier nicht: " + e.name); }
  }
  addEventListener("popstate", e => { if (stumm) { stumm = false; return; } const t = e.state?.t ?? 0; if (lauf.weg.length > t) { while (lauf.weg.length > t) lauf.zurueck(); nachher(); } });

  // Steuerkreuz: links und rechts in der Zeile, hoch und runter zur nächsten Zeile an dieselbe Stelle.
  function wege() { const r = []; for (const d of wurzel.querySelectorAll(".reihe")) { const z = [...d.querySelectorAll(".zeile")].filter(e => e.tabIndex >= 0); if (z.length) r.push(...z.map(e => [e])); else { const l = [...d.querySelectorAll("button,input")]; if (l.length) r.push(l); } } return r; }
  if (tv) addEventListener("keydown", e => {
    if (["Escape", "GoBack", "BrowserBack"].includes(e.key) || e.keyCode === 461 || e.keyCode === 10009 || (e.key === "Backspace" && e.target.type !== "text")) { if (lauf.weg.length) { e.preventDefault(); lauf.zurueck(); nachher(); } return; }
    const d = { ArrowUp: -1, ArrowDown: 1, ArrowLeft: 0, ArrowRight: 0 }[e.key]; if (d === undefined || (d === 0 && e.target.type === "text" && e.target.value)) return;
    e.preventDefault(); const r = wege(), z = r.findIndex(l => l.includes(document.activeElement)); if (z < 0) { r[0]?.[0].focus(); return; } const s = r[z].indexOf(document.activeElement);
    if (d === 0) r[z][Math.min(r[z].length - 1, Math.max(0, s + (e.key === "ArrowRight" ? 1 : -1)))].focus(); else if (r[z + d]) r[z + d][Math.min(s, r[z + d].length - 1)].focus(); else scrollBy({ top: d * 200 });
  });

  setInterval(() => {
    const n = jetzt(); if (lauf.timer && n > stand) { lauf.takt(n - stand); stand = n; nachher(); } if (!lauf.timer) stand = n;
    const dia = plan.seiten.find(x => x.id === lauf.seite).teile.find(t => t.art === "diashow"); if (dia && !bildPause && n - bildSeit >= dia.zahl) { bild = (bild + 1) % plan.bilder.length; bildSeit = n; auffrischen.forEach(f => f()); }
  }, 250);
  addEventListener("visibilitychange", () => { if (document.visibilityState === "visible") bildschirmAn(plan.seiten.find(x => x.id === lauf.seite).wach); });
  history.replaceState({ t: 0 }, ""); lauf.starten(); nachher(); globalThis.lauf = lauf;
  if ("serviceWorker" in navigator && location.protocol.startsWith("http")) navigator.serviceWorker.register("sw.js").catch(e => console.info("Ohne Offline-Speicher: " + e.name));
})();
