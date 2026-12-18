#!/usr/bin/env python3
"""T-0831: Abschluss der GitHub-Tests – sammelt die Ergebnisse aller Test-Jobs, prüft sie streng und schreibt eine deutsche Übersicht.

Aufruf:
  python tools/ci_zusammenfassung.py <ergebnisordner> <klassen-alle.txt> <gruppen> [<übersicht.md>]

<ergebnisordner> enthält je Test-Job einen Unterordner (so, wie actions/download-artifact sie anlegt):
  ergebnis-kern/   kern.trx, exit.txt, liste-zahl.txt (Zahl der Tests laut „dotnet test --list-tests“)
  ergebnis-api/    api.trx, exit.txt, liste-zahl.txt
  ergebnis-paket/  paket.log (python -m unittest -v), exit.txt
  ergebnis-gruppe-<k>/  lauf-*/gruppe-<k>.trx, gruppe-<k>.txt, exit.txt  (tools/volltest.sh --gruppe k)
exit.txt: eine Zahl – der Exitcode des Testlaufs (bei App-Gruppen der von tools/volltest.sh, der Zwangsbeendigungen nach T-0818 prüft).

ROT (Exitcode 1), wenn:
  - ein Teil fehlt oder sein Exitcode ≠ 0 ist,
  - ein Test rot ist (alles außer Passed/NotExecuted),
  - ein Teil keinen einzigen Test ausgeführt hat,
  - eine App-Testklasse aus klassen-alle.txt in keiner TRX vorkommt (Klassenverlust),
  - Kern/API weniger Ergebnisse liefern, als die Testliste nennt,
  - ein Test ohne Grund übersprungen wurde.
Übersprungene Tests werden mit Grund aufgelistet; Gründe, die ein fehlendes Programm oder fehlende Daten nennen, stehen zusätzlich in
„Braucht den PC“. Die Übersicht enthält nur Testnamen, Zahlen und Skip-Gründe aus dem Quelltext – keine Testausgaben.
"""
import collections
import glob
import io
import os
import re
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
GRUEN = ("Passed", "NotExecuted")
# Echtläufe, die man ausdrücklich anfordert (Umgebungsvariable mit Belegordner) – laufen auch auf dem PC nur auf Anforderung
AUF_ANFORDERUNG = re.compile(r"Echtlauf|nur mit TRENDO_|setzen\b|=1 setzen|TRENDO_[A-Z0-9_]+=", re.I)
# Gründe, die ein fehlendes Programm, Gerät oder fehlende Prüfdaten auf dieser Maschine nennen
BRAUCHT_PC = re.compile(r"Braucht den PC|fehlt|nicht gefunden|nicht installiert|nicht vorhanden|nicht gesetzt|BLOCKIERT|braucht|läuft nicht|"
                        r"keine? .*(Daten|Referenz|Verbindung)|Netzwerkadresse|nur unter Windows", re.I)


def kurz(k):
    return k.split(".")[-1]


def lies(pfad):
    return io.open(pfad, encoding="utf-8-sig", errors="replace").read() if os.path.exists(pfad) else ""


def exitcode(ordner):
    t = lies(os.path.join(ordner, "exit.txt")).strip()
    return int(t) if re.fullmatch(r"-?\d+", t) else None


def trx_lesen(pfad):
    root = ET.parse(pfad).getroot()
    klasse = {}
    for ut in root.iterfind(".//t:UnitTest", NS):
        tm = ut.find("t:TestMethod", NS)
        klasse[ut.get("id")] = tm.get("className") if tm is not None else "?"
    z = collections.Counter()
    rot, skip = [], []
    for r in root.iterfind(".//t:UnitTestResult", NS):
        o = r.get("outcome") or "?"
        z[o] += 1
        name = r.get("testName") or "?"
        if o == "NotExecuted":
            grund = ""
            for pfad_text in ("t:Output/t:ErrorInfo/t:Message", "t:Output/t:StdOut", "t:Output/t:TextMessages/t:Message"):
                e = r.find(pfad_text, NS)
                inhalt = (e.text if e is not None else None) or ""  # fehlender Text -> leerer Grund -> „ohne Grund“ = rot
                if inhalt.strip():
                    grund = inhalt.strip().splitlines()[0].strip()
                    break
            skip.append((name, grund))
        elif o not in GRUEN:
            rot.append(f"{name} ({o})")
    lauf = None
    s = root.find("t:ResultSummary", NS)
    if s is not None:
        lauf = s.get("outcome")
    return z, rot, skip, set(klasse.values()), lauf


def paket_lesen(log):
    """python -m unittest -v: Zähler, rote Tests, übersprungene Tests mit Grund."""
    z = collections.Counter()
    rot, skip = [], []
    for zeile in log.splitlines():
        m = re.match(r"^(\S+) \(([^)]+)\)(?:\s.*)? \.\.\. (ok|FAIL|ERROR|skipped (.*)|expected failure|unexpected success)$", zeile)
        if not m:
            continue
        name = m.group(2) if m.group(2).endswith("." + m.group(1)) else f"{m.group(2)}.{m.group(1)}"  # ab Python 3.11 steht der volle Name in Klammern
        if m.group(3) == "ok":
            z["Passed"] += 1
        elif m.group(3).startswith("skipped"):
            z["NotExecuted"] += 1
            skip.append((name, (m.group(4) or "").strip().strip("'\"")))
        elif m.group(3) == "expected failure":
            z["Passed"] += 1
        else:
            z["Failed"] += 1
            rot.append(f"{name} ({m.group(3)})")
    ran = re.search(r"^Ran (\d+) tests?", log, re.M)
    gesamt = int(ran.group(1)) if ran else 0
    ende_ok = re.search(r"^OK\b", log, re.M) is not None
    return z, rot, skip, gesamt, ende_ok


def einordnen(grund):
    if not grund:
        return "ohne Grund"
    if AUF_ANFORDERUNG.search(grund):
        return "auf Anforderung"
    if BRAUCHT_PC.search(grund):
        return "braucht den PC"
    return "sonstiger Grund"


def md(t):
    return t.replace("|", "\\|").replace("\n", " ")


def main(ordner, klassen_datei, gruppen, ausgabe=None):
    gruppen = int(gruppen)
    teile = ["kern", "api", "paket"] + [f"gruppe-{k}" for k in range(1, gruppen + 1)]
    rot_gruende = []
    zeilen = []
    alle_skips = []
    gesamt = collections.Counter()
    app_klassen = set()
    for teil in teile:
        d = os.path.join(ordner, "ergebnis-" + teil)
        if not os.path.isdir(d):
            rot_gruende.append(f"{teil}: kein Ergebnis (Job abgebrochen oder nicht gelaufen)")
            zeilen.append((teil, "–", "–", "–", "fehlt"))
            continue
        code = exitcode(d)
        if teil == "paket":
            z, rote, skip, ran, ende_ok = paket_lesen(lies(os.path.join(d, "paket.log")))
            if ran == 0:
                rot_gruende.append("paket: kein Test ausgeführt")
            if ran != sum(z.values()):
                rot_gruende.append(f"paket: {ran} Tests gelaufen, aber {sum(z.values())} Ergebniszeilen gelesen")
            if not ende_ok:
                rot_gruende.append("paket: unittest endete nicht mit OK")
        else:
            muster = os.path.join(d, "**", f"{teil}.trx")
            trx = sorted(glob.glob(muster, recursive=True))
            if len(trx) != 1:
                rot_gruende.append(f"{teil}: {len(trx)} TRX-Dateien statt genau einer")
                zeilen.append((teil, "–", "–", "–", f"Exitcode {code}"))
                continue
            z, rote, skip, klassen, lauf = trx_lesen(trx[0])
            if lauf not in (None, "Completed", "Passed", "Warning"):
                rot_gruende.append(f"{teil}: Lauf-Ergebnis {lauf}")
            if sum(v for k, v in z.items() if k != "NotExecuted") == 0:
                rot_gruende.append(f"{teil}: kein Test ausgeführt")
            if teil.startswith("gruppe-"):
                app_klassen |= klassen
                listen = glob.glob(os.path.join(d, "**", f"{teil}.txt"), recursive=True)
                if not listen or not lies(listen[0]).strip():
                    rot_gruende.append(f"{teil}: Gruppenliste fehlt oder ist leer")
            else:
                liste = lies(os.path.join(d, "liste-zahl.txt")).strip()
                if not liste.isdigit() or int(liste) == 0:
                    rot_gruende.append(f"{teil}: Testliste fehlt")
                elif sum(z.values()) < int(liste):
                    rot_gruende.append(f"{teil}: Testliste nennt {liste} Tests, Ergebnisse gibt es nur für {sum(z.values())}")
        if code != 0:
            rot_gruende.append(f"{teil}: Exitcode {code}")
        rot_gruende += [f"{teil}: {r}" for r in rote]
        gesamt.update(z)
        fehler = sum(v for k, v in z.items() if k not in GRUEN)
        alle_skips += [(teil, n, g) for n, g in skip]
        zeilen.append((teil, str(z["Passed"]), str(fehler), str(z["NotExecuted"]), "grün" if code == 0 and fehler == 0 else f"ROT (Exitcode {code})"))

    # Klassenverlust: jede App-Testklasse muss in einer TRX stehen
    soll_klassen = [z.strip() for z in io.open(klassen_datei, encoding="utf-8-sig") if z.strip()] if os.path.exists(klassen_datei) else []
    if not soll_klassen:
        rot_gruende.append("Klassenliste der App-Tests fehlt")
    kurz_ist = {kurz(k) for k in app_klassen}
    fehlt = sorted(k for k in soll_klassen if k not in app_klassen and not ("." not in k and k in kurz_ist))
    if fehlt:
        rot_gruende.append(f"Klassenverlust: {len(fehlt)} von {len(soll_klassen)} App-Testklassen ohne Ergebnis: " + ", ".join(fehlt[:20]))

    arten = collections.defaultdict(list)
    for teil, n, g in alle_skips:
        arten[einordnen(g)].append((teil, n, g))
    for teil, n, _ in arten["ohne Grund"]:
        rot_gruende.append(f"{teil}: übersprungen ohne Grund: {n}")

    fehler = sum(v for k, v in gesamt.items() if k not in GRUEN)
    text = ["# Testergebnis " + ("ROT" if rot_gruende else "GRÜN"), "",
            f"**Gesamt:** bestanden {gesamt['Passed']}, rot {fehler}, übersprungen {gesamt['NotExecuted']} · "
            f"App-Testklassen {len(soll_klassen) - len(fehlt)} von {len(soll_klassen)} mit Ergebnis", "",
            "| Teil | bestanden | rot | übersprungen | Ergebnis |", "|---|---:|---:|---:|---|"]
    text += [f"| {a} | {b} | {c} | {d} | {e} |" for a, b, c, d, e in zeilen]
    if rot_gruende:
        text += ["", "## Warum rot", ""] + [f"- {md(r)}" for r in rot_gruende[:200]]
        if len(rot_gruende) > 200:
            text.append(f"- … und {len(rot_gruende) - 200} weitere")
    text += ["", f"## Braucht den PC ({len(arten['braucht den PC'])})", "",
             "Diese Tests brauchen ein Programm, ein Gerät oder Prüfdaten, die es auf dem GitHub-Rechner nicht gibt. "
             "Sie sind hier nicht geprüft und laufen nur auf einem PC, auf dem das Programm installiert ist.", ""]
    text += [f"- `{md(n)}` ({t}) – {md(g)}" for t, n, g in sorted(arten["braucht den PC"])] or ["- keine"]
    text += ["", f"## Echtläufe nur auf Anforderung ({len(arten['auf Anforderung'])})", "",
             "Laufen auch auf dem PC nur, wenn man sie ausdrücklich einschaltet (Umgebungsvariable).", ""]
    text += [f"- `{md(n)}` ({t}) – {md(g)}" for t, n, g in sorted(arten["auf Anforderung"])] or ["- keine"]
    if arten["sonstiger Grund"]:
        text += ["", f"## Übersprungen aus anderem Grund ({len(arten['sonstiger Grund'])})", ""]
        text += [f"- `{md(n)}` ({t}) – {md(g)}" for t, n, g in sorted(arten["sonstiger Grund"])]
    if arten["ohne Grund"]:
        text += ["", f"## Übersprungen ohne Grund – ROT ({len(arten['ohne Grund'])})", ""]
        text += [f"- `{md(n)}` ({t})" for t, n, _ in sorted(arten["ohne Grund"])]
    ausgabe_text = "\n".join(text) + "\n"
    sys.stdout.write(ausgabe_text)
    if ausgabe:
        with io.open(ausgabe, "a", encoding="utf-8", newline="\n") as f:
            f.write(ausgabe_text)
    return 1 if rot_gruende else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) not in (4, 5):
        sys.exit(__doc__)
    sys.exit(main(*sys.argv[1:]))
