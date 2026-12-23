// Gemeinsamer Weg der Prüfskripte zur offenen Chrome-Seite. Chrome wird mit --remote-debugging-port=0 gestartet, sucht sich selbst einen freien Port
// und schreibt ihn in die Datei DevToolsActivePort im Profil. Ein geratener Port kann belegt oder von Windows gesperrt sein: Chrome läuft dann weiter,
// ist auf 127.0.0.1 aber nie erreichbar (GitHub-Lauf 51452130486).
import { readFileSync } from "node:fs";
import { join } from "node:path";

/** Wartet höchstens eine Minute auf die erste Seite. Sagt klar, wenn Chrome vorher endet oder nicht antwortet. */
export async function chromeSeite(browser, profile) {
  let fehler; browser.once("error", (e) => { fehler = e; });
  const ende = Date.now() + 60000; let stand = "Chrome hat noch keinen Port gemeldet";
  while (Date.now() < ende) {
    if (fehler) throw new Error("Chrome startet nicht: " + fehler.message);
    if (browser.exitCode !== null) throw new Error("Chrome hat sich beim Start beendet, Exitcode " + browser.exitCode);
    try {
      const port = Number(readFileSync(join(profile, "DevToolsActivePort"), "utf8").split("\n")[0]);
      if (port > 0) {
        stand = `Chrome antwortet auf Port ${port} nicht`;
        const seite = (await (await fetch(`http://127.0.0.1:${port}/json/list`)).json()).find((t) => t.type === "page");
        if (seite) return seite;
        stand = `Chrome zeigt auf Port ${port} keine Seite`;
      }
    } catch { /* Chrome startet noch */ }
    await new Promise((r) => setTimeout(r, 150));
  }
  throw new Error(stand + " (60 s gewartet)");
}
