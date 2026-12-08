// Läuft auf den erlaubten Webseiten. Ändert nur, was man sieht. Eingabefelder bleiben unberührt, nichts verlässt den Browser.
(() => {
  if (globalThis.__erweiterung) { globalThis.__erweiterung.start(); return; }
  const tabu = 'script,style,noscript,textarea,input,select,option,[contenteditable]:not([contenteditable="false"])';
  const alt = new Map(); // Textknoten -> [Text der Seite, unser Text]
  let stil = null, waechter = null, teile = [], offen = new Set(), geplant = false;

  const muster = (t) => {
    const s = t.suche.replace(/[.*+?^${}()|[\]\\/]/g, '\\$&');
    return new RegExp(t.ganz ? '(?<![\\p{L}\\p{N}_])' + s + '(?![\\p{L}\\p{N}_])' : s, t.gross ? 'gu' : 'giu');
  };

  function ersetze(knoten) {
    if (!knoten.parentElement || knoten.parentElement.closest(tabu)) return;
    const war = alt.get(knoten);
    if (war && knoten.nodeValue === war[1]) return;
    let neu = knoten.nodeValue;
    for (const t of teile) if (t.art === 'ersetzen') neu = neu.replace(t.re, () => t.ersatz);
    if (neu !== knoten.nodeValue) { alt.set(knoten, [knoten.nodeValue, neu]); knoten.nodeValue = neu; }
    else alt.delete(knoten);
  }

  function texte(wurzel) {
    if (wurzel.nodeType === Node.TEXT_NODE) return [wurzel];
    if (wurzel.nodeType !== Node.ELEMENT_NODE) return [];
    const r = [], lauf = document.createTreeWalker(wurzel, NodeFilter.SHOW_TEXT);
    while (lauf.nextNode()) r.push(lauf.currentNode);
    return r;
  }

  function markiere() {
    const t = teile.filter((x) => x.art === 'hervorheben');
    if (!t.length || !globalThis.Highlight || !CSS.highlights) return;
    const stellen = [];
    for (const k of texte(document.body)) {
      if (!k.parentElement || k.parentElement.closest(tabu)) continue;
      for (const x of t) for (const m of k.nodeValue.matchAll(x.re)) {
        const r = document.createRange();
        r.setStart(k, m.index); r.setEnd(k, m.index + m[0].length);
        if (stellen.push(r) >= 5000) break;
      }
      if (stellen.length >= 5000) break;
    }
    CSS.highlights.set('erweiterung', new Highlight(...stellen));
  }

  // Neue Inhalte in kleinen Portionen bearbeiten, damit die Seite flüssig bleibt.
  function plane() {
    if (geplant) return;
    geplant = true;
    setTimeout(() => {
      geplant = false;
      if (!waechter) return;
      const ende = performance.now() + 12;
      for (const k of offen) { offen.delete(k); if (k.isConnected) ersetze(k); if (performance.now() > ende) break; }
      if (offen.size) plane();
      else markiere();
    }, 30);
  }

  function aus() {
    waechter?.disconnect(); waechter = null; offen.clear();
    stil?.remove(); stil = null;
    for (const [k, [vorher, nachher]] of alt) if (k.nodeValue === nachher) k.nodeValue = vorher;
    alt.clear();
    if (globalThis.Highlight && CSS.highlights) CSS.highlights.delete('erweiterung');
  }

  function an() {
    stil = document.createElement('style');
    (document.head ?? document.documentElement).append(stil);
    const regel = (r) => { try { stil.sheet.insertRule(r, stil.sheet.cssRules.length); } catch { console.warn('Diese Auswahl versteht der Browser nicht: ' + r); } };
    for (const t of teile) {
      if (t.art === 'ausblenden') regel(t.suche + '{display:none!important}');
      if (t.art === 'lesbar') {
        regel('p,li,dd,blockquote{line-height:1.7!important;max-width:75ch}');
        regel('*,*::before,*::after{animation:none!important;transition:none!important;scroll-behavior:auto!important}');
      }
      if (t.art === 'hervorheben') regel('::highlight(erweiterung){background-color:#ffe066;color:#141312}');
    }
    waechter = new MutationObserver((l) => {
      for (const m of l) {
        if (m.type === 'characterData') offen.add(m.target);
        for (const k of m.addedNodes) for (const x of texte(k)) offen.add(x);
      }
      for (const k of alt.keys()) if (!k.isConnected) alt.delete(k);
      plane();
    });
    for (const k of texte(document.body)) offen.add(k);
    waechter.observe(document.body, { childList: true, subtree: true, characterData: true });
    plane();
  }

  async function start() {
    const { pause = false, aus: ab = [] } = await chrome.storage.local.get(['pause', 'aus']);
    aus();
    teile = pause ? [] : PLAN.teile.filter((t) => !ab.includes(t.id)).map((t) => ({ ...t, re: t.suche && t.art !== 'ausblenden' ? muster(t) : null }));
    if (teile.length) an();
  }

  globalThis.__erweiterung = { start };
  chrome.storage.onChanged.addListener((was, wo) => { if (wo === 'local' && (was.pause || was.aus)) start(); });
  start();
})();
