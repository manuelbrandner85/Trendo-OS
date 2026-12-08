// Anbindung an den Spiele-Server für Browserspiele und Pixel-Spiele. Ohne Fremdcode.
// const server = new SpielServer("http://127.0.0.1:8095");
// await server.anmelden("Erika Muster"); await server.start("punkte"); … await server.melden(120);
class SpielServer {
  constructor(adresse) { this.adresse = String(adresse).replace(/\/+$/, ""); this.merker = "spielserver:" + this.adresse; this.ich = null; this.lauf = null; this.nummern = {}; try { this.ich = JSON.parse(localStorage.getItem(this.merker)); } catch { this.ich = null; } }
  async ruf(art, weg, daten) {
    const kopf = {}; if (daten !== undefined) kopf["Content-Type"] = "application/json"; if (this.ich) { kopf["X-Spieler"] = this.ich.id; kopf.Authorization = "Bearer " + this.ich.schluessel; }
    let antwort; try { antwort = await fetch(this.adresse + weg, { method: art, headers: kopf, body: daten === undefined ? undefined : JSON.stringify(daten), signal: AbortSignal.timeout(8000) }); } catch { throw new Error("Der Spiele-Server ist nicht erreichbar."); }
    const text = await antwort.text(); let inhalt = null; try { inhalt = text ? JSON.parse(text) : null; } catch { throw new Error("Die Antwort des Servers ist unlesbar."); }
    if (!antwort.ok) { const f = new Error(inhalt && inhalt.fehler || "Fehler " + antwort.status); f.status = antwort.status; if (f.status === 401) this.merken(null); throw f; } return inhalt;
  }
  merken(ich) { this.ich = ich; try { if (ich) localStorage.setItem(this.merker, JSON.stringify(ich)); else localStorage.removeItem(this.merker); } catch { /* ohne Speicher gilt die Anmeldung bis zum Schließen */ } }
  async anmelden(name) { if (!this.ich) this.merken(await this.ruf("POST", "/api/spieler", { name })); return this.ich; }
  async umbenennen(name) { const r = await this.ruf("PUT", "/api/spieler", { name }); this.merken({ ...this.ich, name: r.name }); }
  /** Vor jedem Spielbeginn aufrufen. Der Server merkt sich so die Startzeit. */
  async start(liste) { this.lauf = null; this.lauf = (await this.ruf("POST", "/api/lauf", { liste })).lauf; }
  /** Am Spielende: liefert { rang, punkte, neu }. Jeder Lauf zählt einmal. */
  async melden(punkte) { if (!this.lauf) throw new Error("Ruf zuerst start() auf."); const lauf = this.lauf; this.lauf = null; return this.ruf("POST", "/api/punkte", { lauf, punkte }); }
  /** zeit: "tag", "woche" oder "immer"; umMich zeigt die Plätze rund um dich. */
  bestenliste(liste, zeit = "immer", anzahl = 10, umMich = false) { return this.ruf("GET", `/api/listen/${encodeURIComponent(liste)}?zeit=${zeit}&anzahl=${anzahl}${umMich && this.ich ? "&um=" + this.ich.id : ""}`); }
  async laden(platz = "1") { try { const s = await this.ruf("GET", "/api/stand/" + platz); this.nummern[platz] = s.nr; return JSON.parse(s.daten); } catch (f) { if (f.status === 404) { this.nummern[platz] = 0; return null; } throw f; } }
  /** Lade vor dem ersten Sichern. Gibt es einen neueren Stand, meldet der Server einen Fehler. */
  async sichern(daten, platz = "1") { this.nummern[platz] = (await this.ruf("PUT", "/api/stand/" + platz, { daten: JSON.stringify(daten), nr: this.nummern[platz] || 0 })).nr; }
  meineDaten() { return this.ruf("GET", "/api/spieler"); }
  async loeschen() { await this.ruf("DELETE", "/api/spieler"); this.merken(null); }
  async raumOeffnen() { return (await this.ruf("POST", "/api/raum")).raum; }
  /** beiNachricht bekommt { typ: "willkommen" | "dazu" | "weg" | "von", … }. Zurück kommt { senden(daten, an), verlassen() }. */
  raumBetreten(code, beiNachricht, beiEnde) {
    return new Promise((gut, schlecht) => {
      const ws = new WebSocket(this.adresse.replace(/^http/, "ws") + "/api/raum/" + encodeURIComponent(code)); let drin = false;
      ws.onopen = () => ws.send(JSON.stringify({ id: this.ich && this.ich.id, schluessel: this.ich && this.ich.schluessel }));
      ws.onmessage = e => { const m = JSON.parse(e.data); beiNachricht(m); if (m.typ === "willkommen") { drin = true; gut({ senden: (daten, an) => ws.send(JSON.stringify({ daten, an })), verlassen: () => ws.close() }); } };
      ws.onclose = e => { if (drin) { if (beiEnde) beiEnde(e.reason); } else schlecht(new Error(e.reason || "Der Raum ist nicht erreichbar.")); };
    });
  }
}
if (typeof module !== "undefined") module.exports = SpielServer;
