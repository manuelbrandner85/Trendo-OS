// Kleines Fenster am Symbol und Seitenleiste.
const $ = (id) => document.getElementById(id);
const leiste = document.body.dataset.art === 'leiste';
let seite = null;
const sage = (t) => { $('meldung').textContent = t; };
const mit = (f) => async () => { try { await f(); } catch (e) { sage(e.message); } };

async function liste() {
  const { seiten = [], pause = false } = await chrome.storage.local.get(['seiten', 'pause']);
  $('an').checked = !pause;
  $('leer').hidden = seiten.length > 0;
  $('seiten').replaceChildren(...seiten.filter((s) => Speicher.gut(s.url)).map((s) => {
    const li = document.createElement('li'), a = document.createElement('a'), b = document.createElement('button');
    a.href = s.url; a.target = '_blank'; a.rel = 'noreferrer'; a.textContent = s.titel;
    b.type = 'button'; b.textContent = 'Löschen'; b.setAttribute('aria-label', s.titel + ' löschen'); b.addEventListener('click', mit(() => Speicher.vergessen(s.url)));
    li.append(a, b); return li;
  }));
}

async function aktuell() {
  if (leiste) seite = (await chrome.storage.session.get('seite')).seite ?? null;
  else { const [t] = await chrome.tabs.query({ active: true, currentWindow: true }); seite = t ? { id: t.id, windowId: t.windowId, url: t.url, title: t.title, titel: t.title } : null; }
  const gut = Speicher.gut(seite?.url);
  $('titel').textContent = gut ? seite.titel || seite.url : leiste ? 'Klick auf einer Seite auf das Symbol, dann gehört die Notiz zu ihr.' : 'Diese Seite gehört zum Browser.';
  $('merken').disabled = $('notiz').disabled = !gut;
  $('notiz').value = gut && PLAN.notiz ? await Speicher.notiz(seite.url) : '';
}

$('teil-an').hidden = !PLAN.teile.length || PLAN.wo === 'klick';
$('anwenden').hidden = leiste || !PLAN.schalter || PLAN.wo !== 'klick';
$('teil-notiz').hidden = !PLAN.notiz;
$('merken').hidden = $('teil-seiten').hidden = !PLAN.merken;
$('zur-leiste').hidden = leiste || !PLAN.leiste;
$('optionen').hidden = !PLAN.optionen;
$('an').addEventListener('change', () => chrome.storage.local.set({ pause: !$('an').checked }));
$('anwenden').addEventListener('click', mit(async () => { await Speicher.anwenden(seite.id); sage('Angewendet.'); }));
$('merken').addEventListener('click', mit(async () => { await Speicher.merken(seite.url, seite.titel); sage('Gemerkt.'); }));
$('notiz').addEventListener('input', mit(async () => { await Speicher.notieren(seite.url, seite.titel, $('notiz').value); sage('Notiz gesichert.'); }));
$('zur-leiste').addEventListener('click', () => Speicher.leiste(seite).then(() => window.close(), (e) => sage(e.message)));
$('optionen').addEventListener('click', () => chrome.runtime.openOptionsPage());
chrome.storage.onChanged.addListener((was, wo) => { if (wo === 'session' && was.seite && leiste) aktuell(); if (was.seiten || was.pause) liste(); });
Promise.all([aktuell(), liste()]).then(() => { document.body.dataset.fertig = '1'; }, (e) => sage(e.message));
