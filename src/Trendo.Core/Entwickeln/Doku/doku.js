// Suche und Bedienung der Dokumentation. Läuft ohne Server und lädt nichts nach.
(() => {
  "use strict";
  const ort = document.body.dataset.ort || "", feld = document.getElementById("suche"), liste = document.getElementById("treffer"), stand = document.getElementById("stand"), menue = document.querySelector(".menue");
  if (matchMedia("(max-width:760px)").matches) menue.open = false;
  const falten = t => t.toLowerCase().replace(/ä/g, "ae").replace(/ö/g, "oe").replace(/ü/g, "ue").replace(/ß/g, "ss");
  const seiten = (window.DOKU || []).map(s => ({ ...s, ft: falten(s.t), fk: falten(s.k), fx: falten(s.x) }));
  const ausschnitt = (text, worte) => {
    const klein = text.toLowerCase(), i = Math.max(0, Math.min(...worte.map(w => klein.indexOf(w)).filter(n => n >= 0), text.length)), a = i >= text.length ? 0 : Math.max(0, i - 50), teil = (a ? "…" : "") + text.slice(a, a + 150) + (a + 150 < text.length ? "…" : ""), s = document.createElement("span");
    let rest = teil; while (rest) { const k = rest.toLowerCase(); let best = -1, n = 0; for (const w of worte) { const p = k.indexOf(w); if (p >= 0 && (best < 0 || p < best)) { best = p; n = w.length; } } if (best < 0) { s.append(rest); break; } s.append(rest.slice(0, best)); const m = document.createElement("mark"); m.textContent = rest.slice(best, best + n); s.append(m); rest = rest.slice(best + n); }
    return s;
  };
  const punkte = (s, w) => (s.ft.includes(w) ? 20 : 0) + (s.fk.includes(w) ? 8 : 0) + (s.fx.includes(w) ? 1 + Math.min(4, s.fx.split(w).length - 1) : 0); // „einrichten“ findet auch „Einrichtung“
  const suchen = () => {
    const roh = feld.value.toLowerCase().split(/\s+/).filter(Boolean).slice(0, 8), worte = roh.map(falten); liste.replaceChildren(); stand.textContent = ""; if (!worte.length) return;
    const l = seiten.map(s => ({ s, p: worte.reduce((p, w) => { const n = punkte(s, w) || (w.length > 6 ? punkte(s, w.slice(0, -2)) / 2 : 0); return p < 0 || !n ? -1 : p + n; }, 0) })).filter(x => x.p > 0).sort((a, b) => b.p - a.p).slice(0, 12);
    stand.textContent = l.length === 1 ? "1 Treffer" : l.length + " Treffer";
    if (!l.length) { const e = document.createElement("li"), p = document.createElement("p"); p.textContent = "Nichts gefunden."; e.append(p); liste.append(e); }
    for (const { s } of l) { const e = document.createElement("li"), a = document.createElement("a"); a.href = ort + s.u; a.append(s.t, ausschnitt(s.x.startsWith(s.t) ? s.x.slice(s.t.length).trim() : s.x, roh)); e.append(a); liste.append(e); }
  };
  feld.closest(".suche").hidden = false; feld.addEventListener("input", suchen);
  const links = () => [...liste.querySelectorAll("a")];
  feld.closest(".suche").addEventListener("keydown", e => {
    const l = links(), i = l.indexOf(document.activeElement);
    if (e.key === "Escape") { feld.value = ""; suchen(); feld.focus(); } else if (e.key === "ArrowDown" && l.length) { e.preventDefault(); l[Math.min(l.length - 1, i + 1)].focus(); } else if (e.key === "ArrowUp" && i >= 0) { e.preventDefault(); (i ? l[i - 1] : feld).focus(); } else if (e.key === "Enter" && e.target === feld && l.length) { e.preventDefault(); l[0].click(); }
  });
  document.addEventListener("click", e => { if (!e.target.closest(".suche")) liste.replaceChildren(); });
  if (navigator.clipboard) for (const p of document.querySelectorAll("pre")) { const d = document.createElement("div"), b = document.createElement("button"); d.className = "kopier"; b.type = "button"; b.textContent = "Kopieren"; b.addEventListener("click", async () => { try { await navigator.clipboard.writeText(p.innerText); b.textContent = "Kopiert"; } catch { b.textContent = "Ging nicht"; } setTimeout(() => { b.textContent = "Kopieren"; }, 1500); }); p.replaceWith(d); d.append(p, b); }
})();
