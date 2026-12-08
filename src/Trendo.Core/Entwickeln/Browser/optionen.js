// Einstellungen: Bausteine einzeln abschalten, gespeicherte Daten löschen.
const $ = (id) => document.getElementById(id);
async function zeige() {
  const { aus = [], seiten = [], notizen = {} } = await chrome.storage.local.get(['aus', 'seiten', 'notizen']);
  for (const t of PLAN.teile) $('t-' + t.id).checked = !aus.includes(t.id);
  $('daten').textContent = `Gemerkte Seiten: ${seiten.length}. Notizen: ${Object.keys(notizen).length}. Alles liegt nur in diesem Browser.`;
}
$('teile').hidden = !PLAN.teile.length;
for (const t of PLAN.teile) {
  const l = document.createElement('label'), i = document.createElement('input');
  l.className = 'schalter'; i.type = 'checkbox'; i.id = 't-' + t.id; l.append(i, ' ' + t.satz); $('teile').append(l);
  i.addEventListener('change', () => chrome.storage.local.set({ aus: PLAN.teile.filter((x) => !$('t-' + x.id).checked).map((x) => x.id) }));
}
let sicher = false;
$('weg').addEventListener('click', async () => {
  if (!sicher) { sicher = true; $('weg').textContent = 'Wirklich löschen? Noch einmal klicken'; return; }
  await chrome.storage.local.remove(['seiten', 'notizen']); sicher = false; $('weg').textContent = 'Gemerkte Seiten und Notizen löschen'; $('meldung').textContent = 'Gelöscht.';
});
chrome.storage.onChanged.addListener(zeige);
zeige().then(() => { document.body.dataset.fertig = '1'; });
