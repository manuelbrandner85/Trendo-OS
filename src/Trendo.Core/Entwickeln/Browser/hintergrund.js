// Rechtsklick-Menü, Tastenkürzel und Symbol. Merkt sich nichts in Variablen, weil der Browser dieses Skript jederzeit beendet.
if (typeof importScripts === 'function') importScripts('plan.js', 'speicher.js');

chrome.runtime.onInstalled.addListener(async () => {
  if (!PLAN.kontext) return;
  await chrome.contextMenus.removeAll();
  const neu = (id, title, contexts) => chrome.contextMenus.create({ id, title, contexts });
  if (PLAN.merken) neu('merken', 'Seite merken', ['page']);
  if (PLAN.notiz) neu('notiz', 'Auswahl als Notiz sichern', ['selection']);
  if (PLAN.schalter) neu('umschalten', PLAN.wo === 'klick' ? 'Auf dieser Seite anwenden' : 'Bausteine aus oder an', ['page']);
});

async function zeige(text, farbe, tabId) {
  await chrome.action.setBadgeBackgroundColor({ color: farbe });
  await chrome.action.setBadgeText({ text, tabId });
  setTimeout(() => chrome.action.setBadgeText({ text: '', tabId }).catch(() => {}), 2000); // nach dem Schließen der Seite gibt es nichts mehr zu löschen
}

async function tu(was, tab, auswahl) {
  try {
    if (was === 'merken') await Speicher.merken(tab.url, tab.title);
    if (was === 'notiz') await Speicher.anhaengen(tab.url, tab.title, auswahl);
    if (was === 'umschalten') {
      if (PLAN.wo === 'klick') await Speicher.anwenden(tab.id);
      else { const { pause = false } = await chrome.storage.local.get('pause'); await chrome.storage.local.set({ pause: !pause }); await zeige(pause ? 'an' : 'aus', '#1d5c45', tab.id); return; }
    }
    await zeige('ok', '#1d5c45', tab.id);
  } catch (e) {
    console.warn(e.message);
    await zeige('!', '#a3271f', tab.id);
  }
}

if (PLAN.kontext) chrome.contextMenus.onClicked.addListener((info, tab) => { if (tab) tu(info.menuItemId, tab, info.selectionText ?? ''); });
if (PLAN.kuerzel && PLAN.schalter) chrome.commands.onCommand.addListener((befehl, tab) => { if (befehl === 'umschalten' && tab) tu('umschalten', tab, ''); });

// Ohne kleines Fenster öffnet das Symbol die Seitenleiste oder wendet die Bausteine an.
if (!PLAN.popup) chrome.action.onClicked.addListener((tab) => {
  if (PLAN.leiste) { Speicher.leiste(tab); return; }
  if (PLAN.schalter) tu('umschalten', tab, '');
});
