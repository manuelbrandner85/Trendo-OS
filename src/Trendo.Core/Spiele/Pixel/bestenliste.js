// Bestenliste vom Spiele-Server. Sie hört dem Spiel nur zu und ändert am Ablauf nichts.
{
  const $ = id => document.getElementById(id), LISTE = $("best").dataset.liste, sag = t => { $("best-text").textContent = t; };
  const server = typeof SpielServer === "undefined" || location.protocol === "file:" ? null : new SpielServer(location.origin);
  $("best").addEventListener("keydown", e => { e.stopPropagation(); if (e.key === "Enter" && e.target === $("best-name")) { e.preventDefault(); $("start").click(); } });
  const kopf = () => { const ich = server && server.ich; $("best-name").disabled = !!ich; if (ich) $("best-name").value = ich.name; };
  const zeigen = async () => {
    const l = await server.bestenliste(LISTE);
    $("best-liste").replaceChildren(...l.map(p => { const r = document.createElement("tr"); if (server.ich && p.spieler === server.ich.id) r.className = "ich"; for (const t of [p.rang, p.name, p.punkte]) { const z = document.createElement("td"); z.textContent = t; r.append(z); } return r; }));
  };
  // Anmelden, Beginn und Ende laufen der Reihe nach. Das Spiel wartet nie darauf.
  let kette = Promise.resolve(), zaehlt = false;
  const dann = f => { kette = kette.then(f).catch(x => { zaehlt = false; kopf(); sag(x.message + " Das Spiel geht trotzdem weiter."); }); };
  const beginnt = () => dann(async () => {
    zaehlt = false; const name = $("best-name").value.trim(); if (!server.ich && !name) { sag("Ohne Namen zählt dieser Lauf nicht."); return; }
    await server.anmelden(name); kopf(); await server.start(LISTE); zaehlt = true; sag("Dieser Lauf zählt.");
  });
  const endet = punkte => dann(async () => { if (!zaehlt) return; zaehlt = false; const e = await server.melden(punkte); sag(`${punkte} Punkte. Dein bester Platz: ${e.rang}.`); await zeigen(); });
  if (!server) { $("best-name").disabled = true; sag("Die Bestenliste geht nur über den Spiele-Server. Das Spiel läuft auch so."); }
  else {
    const schritt = Lauf.prototype.schritt; let lauf = null, fertig = false;
    Lauf.prototype.schritt = function (e) { if (this !== lauf) { lauf = this; fertig = false; beginnt(); } const r = schritt.call(this, e); if (!fertig && this.Modus !== 0) { fertig = true; endet(this.Punkte); } return r; };
    kopf(); sag("Trag deinen Namen ein, dann zählt dein Lauf."); if (server.ich) sag("Dein nächster Lauf zählt."); dann(zeigen);
  }
}
