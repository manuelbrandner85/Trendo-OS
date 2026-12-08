// Gemeinsame Helfer. Alles liegt in diesem Browser (storage.local), nichts geht ins Internet.
globalThis.Speicher = {
  gut: (url) => /^https?:\/\//i.test(url ?? ''),
  adresse(url) {
    if (!this.gut(url)) throw new Error('Diese Seite lässt sich nicht merken. Es gehen nur normale Internetseiten.');
    const u = new URL(url); u.hash = ''; return u.href;
  },
  async merken(url, titel) {
    const a = this.adresse(url), { seiten = [] } = await chrome.storage.local.get('seiten');
    await chrome.storage.local.set({ seiten: [{ url: a, titel: (titel || a).slice(0, 200) }, ...seiten.filter((s) => s.url !== a)].slice(0, 500) });
  },
  async vergessen(url) { const { seiten = [] } = await chrome.storage.local.get('seiten'); await chrome.storage.local.set({ seiten: seiten.filter((s) => s.url !== url) }); },
  async notiz(url) { const { notizen = {} } = await chrome.storage.local.get('notizen'); return notizen[this.adresse(url)]?.text ?? ''; },
  async notieren(url, titel, text) {
    const a = this.adresse(url), { notizen = {} } = await chrome.storage.local.get('notizen');
    if (text.trim()) notizen[a] = { titel: (titel || a).slice(0, 200), text: text.slice(0, 20000) }; else delete notizen[a];
    await chrome.storage.local.set({ notizen });
  },
  async anhaengen(url, titel, text) { const da = await this.notiz(url); await this.notieren(url, titel, (da ? da + '\n' : '') + text); },
  async anwenden(tabId) {
    if (PLAN.css) await chrome.scripting.insertCSS({ target: { tabId }, files: ['eigener.css'] });
    await chrome.scripting.executeScript({ target: { tabId }, files: PLAN.inhalt });
  },
  // Öffnet die Seitenleiste. Muss direkt im Klick laufen, deshalb steht davor kein await.
  leiste(tab) {
    const auf = globalThis.browser?.sidebarAction ? browser.sidebarAction.open() : chrome.sidePanel.open({ windowId: tab.windowId });
    return Promise.all([auf, chrome.storage.session.set({ seite: { url: tab.url ?? '', titel: tab.title ?? '' } })]);
  },
};
