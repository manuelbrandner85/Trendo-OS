#!/usr/bin/env python3
"""T-0817: App-Tests in N Gruppen teilen (nach gemessener Dauer), TRX-Ergebnisse zusammenfassen und gegen Soll-Listen abgleichen.

Befehle:
  teilen <klassenliste> <zeiten.tsv> <seriell.txt> <testordner> <n> <ausgabeordner>
      Liest alle Testklassen (eine je Zeile, z. B. aus `Trendo.App.Tests.exe -list classes`; auch Klassen ohne Namensraum),
      bildet Einheiten (Klassen derselben xUnit-[Collection] bleiben zusammen; alle Klassen aus seriell.txt bilden EINE Einheit,
      weil sie feste Namen in %TEMP%, feste Ports oder die Prozessliste teilen) und verteilt sie nach Dauer gleichmäßig auf n Gruppen
      (längste zuerst in die jeweils leichteste Gruppe). Unbekannte Klassen bekommen den Median. Schreibt gruppe-<i>.txt und plan.txt.
      Harte Prüfung: Summe der Klassen aller Gruppen == Zahl der Klassen in der Liste, sonst Exitcode 1.
      T-0831: <seriell.txt> = „eigener-rechner“ – jede Gruppe läuft auf einem eigenen Rechner (GitHub-Runner, eigener Prozess). Dann gibt es
      keine seriell-Einheit, und Klassen einer xUnit-Sammlung dürfen auf mehrere Gruppen verteilt werden: innerhalb jedes Prozesses laufen
      sie weiter nacheinander (gleiche [Collection]), zwei Prozesse teilen sich keinen PC. Nie für Gruppen auf demselben PC verwenden.
  zusammenfassen <ausgabeordner> [zeiten-neu.tsv]
      Liest alle *.trx im Ordner, schreibt zusammenfassung.txt und optional neue Klassenzeiten. Steht im Ordner eine soll.txt
      (je Zeile ein Teil: kern, api, paket, gruppe-1 …), muss es je Teil eine <teil>.exit geben und – außer bei „paket“ – eine <teil>.trx.
      Exitcode 1 bei rotem Test (alles außer Passed/NotExecuted), fehlendem Teil, TRX ohne ausgeführten Test oder ganz ohne TRX.
  abgleich <soll-klassen.txt> <pflicht-klassen.txt> <ordner> [<ordner> …]
      Vergleicht die Soll-Klassen (voll qualifiziert) mit den className-Einträgen aller TRX unter den Ordnern (rekursiv).
      Fehlt eine Pflicht-Klasse (z. B. ein Wächter): Exitcode 1. Fehlt eine andere Soll-Klasse: nur Hinweis (Hilfsklasse ohne Tests?).
  fatal <gruppe.txt> <gruppe.trx> <gruppe.log> <exitcode>
      T-0818: Gruppe endete mit Exitcode ≠ 0. Exit 0 (grün mit WARNUNG) nur, wenn das Protokoll „[FATAL ERROR] Foreground threads were
      left running“ enthält UND die TRX jede Klasse der Gruppe mit Ergebnis, mindestens einen ausgeführten und keinen roten Test hat.
      Druckt immer eine Zeile (WARNUNG …), sonst Exitcode 1.
"""
import collections
import glob
import io
import os
import re
import statistics
import sys
import xml.etree.ElementTree as ET

NS = {"t": "http://microsoft.com/schemas/VisualStudio/TeamTest/2010"}
# eine Klassenzeile von `-list classes`: Bezeichner, optional mit Punkten (Namensraum) oder + (verschachtelt)
KLASSENZEILE = re.compile(r"^[A-Za-z_][\w.+`]*$")
GRUEN = ("Passed", "NotExecuted")


def kurz(k):
    return k.split(".")[-1]


def sekunden(d):
    h, m, s = d.split(":")
    return int(h) * 3600 + int(m) * 60 + float(s)


def zeiten_lesen(pfad):
    t = {}
    if pfad and os.path.exists(pfad):
        for zeile in io.open(pfad, encoding="utf-8"):
            zeile = zeile.strip()
            if not zeile or zeile.startswith("#"):
                continue
            teile = zeile.split("\t")
            t[kurz(teile[0])] = float(teile[1])
    return t


def klassen_lesen(liste):
    return [z.strip() for z in io.open(liste, encoding="utf-8-sig") if KLASSENZEILE.match(z.strip())]


def sammlungen(testordner):
    """Klassenname -> Name der xUnit-Collection (aus [Collection("…")] / [Collection(nameof(…))] im Quelltext, alle Unterordner).
    Grenze: Collection-Namen aus Konstanten ([Collection(Namen.X)]) werden nicht erkannt – solche Klassen werden einzeln verteilt."""
    zu = {}
    muster = re.compile(r'\[Collection\(\s*(?:"([^"]+)"|nameof\(\s*([\w.]+)\s*\))\s*\)\]\s*(?:\[[^\]]*\]\s*)*'
                        r'(?:public|internal)\s+(?:sealed\s+|partial\s+|static\s+|abstract\s+)*class\s+(\w+)')
    for f in glob.glob(os.path.join(testordner, "**", "*.cs"), recursive=True):
        teile = os.path.normpath(f).split(os.sep)
        if "bin" in teile or "obj" in teile:
            continue
        s = io.open(f, encoding="utf-8-sig").read()
        for m in muster.finditer(s):
            zu[m.group(3)] = m.group(1) or kurz(m.group(2))
    return zu


def teilen(liste, zeitdatei, seriell_datei, testordner, n, aus):
    n = int(n)
    klassen = klassen_lesen(liste)
    if not klassen:
        sys.exit("keine Testklassen gefunden")
    zeiten = zeiten_lesen(zeitdatei)
    median = statistics.median(zeiten.values()) if zeiten else 1.0
    seriell = set()
    eigener_rechner = seriell_datei == "eigener-rechner"
    if not eigener_rechner and os.path.exists(seriell_datei):
        for z in io.open(seriell_datei, encoding="utf-8"):
            z = z.split("#")[0].strip()
            if z:
                seriell.add(z)
    samml = {} if eigener_rechner else sammlungen(testordner)
    # Gehört eine serielle Klasse zu einer Collection, kommt die ganze Collection in die serielle Einheit: so laufen ihre
    # Klassen weiter nacheinander (wie vor der Aufteilung) und nie gleichzeitig in zwei Prozessen.
    seriell_samml = {samml[k] for k in seriell if k in samml}
    einheiten = collections.OrderedDict()
    for k in klassen:
        if kurz(k) in seriell or samml.get(kurz(k)) in seriell_samml:
            schluessel = "seriell"
        elif kurz(k) in samml:
            schluessel = "sammlung:" + samml[kurz(k)]
        else:
            schluessel = "klasse:" + k
        einheiten.setdefault(schluessel, []).append(k)
    n = max(1, min(n, len(einheiten)))  # nie leere Gruppen (die liefen ohne -class mit allen Tests)
    gewicht = {e: sum(zeiten.get(kurz(k), median) for k in ks) for e, ks in einheiten.items()}
    gruppen = [[] for _ in range(n)]
    last = [0.0] * n
    for e in sorted(einheiten, key=lambda e: -gewicht[e]):
        i = min(range(n), key=lambda j: last[j])
        gruppen[i].extend(einheiten[e])
        last[i] += gewicht[e]
    verteilt = sum(len(g) for g in gruppen)
    if verteilt != len(klassen) or len(set(k for g in gruppen for k in g)) != len(set(klassen)):
        sys.exit(f"ROT: {len(klassen)} Klassen gelesen, aber {verteilt} verteilt")
    os.makedirs(aus, exist_ok=True)
    with io.open(os.path.join(aus, "plan.txt"), "w", encoding="utf-8", newline="\n") as p:
        p.write(f"{len(klassen)} Klassen in {n} Gruppen; Zeiten aus {zeitdatei} (unbekannt: Median {median:.1f} s)\n")
        for i, g in enumerate(gruppen, 1):
            with io.open(os.path.join(aus, f"gruppe-{i}.txt"), "w", encoding="utf-8", newline="\n") as f:
                f.write("\n".join(g) + "\n")
            extra = " (mit seriell-Einheit)" if any(kurz(k) in seriell for k in g) else ""
            p.write(f"Gruppe {i}: {len(g)} Klassen, geschätzt {last[i - 1]:.0f} s{extra}\n")
    print(io.open(os.path.join(aus, "plan.txt"), encoding="utf-8").read(), end="")


def trx_lesen(pfad):
    """-> (Zähler je Ergebnis, [(klasse, sekunden)], [rote Tests], Wanduhr-Text, Lauf-Ergebnis, {className})"""
    root = ET.parse(pfad).getroot()
    tests = {ut.get("id"): ut.find("t:TestMethod", NS).get("className") for ut in root.iterfind(".//t:UnitTest", NS)}
    z = collections.Counter()
    zeiten = []
    rot = []
    for r in root.iterfind(".//t:UnitTestResult", NS):
        ergebnis = r.get("outcome")
        z[ergebnis] += 1
        if r.get("duration"):
            zeiten.append((tests.get(r.get("testId"), "?"), sekunden(r.get("duration"))))
        if ergebnis not in GRUEN:  # Failed, Error, Timeout, Aborted, Inconclusive … zählen rot
            rot.append(f"{r.get('testName')} ({ergebnis})")
    wand = ""
    t = root.find("t:Times", NS)
    if t is not None and t.get("start") and t.get("finish"):
        from datetime import datetime
        a = datetime.fromisoformat(re.sub(r"(\.\d{6})\d+", r"\1", t.get("start")))
        b = datetime.fromisoformat(re.sub(r"(\.\d{6})\d+", r"\1", t.get("finish")))
        wand = f", Wanduhr {(b - a).total_seconds():.0f} s"
    summe = root.find("t:ResultSummary", NS)
    return z, zeiten, rot, wand, (summe.get("outcome") if summe is not None else None), set(tests.values())


def zusammenfassen(aus, neu=None):
    zeilen, rot, leer, fehlend = [], [], [], []
    gesamt = collections.Counter()
    klassenzeit = collections.Counter()
    trx = sorted(glob.glob(os.path.join(aus, "*.trx")))
    soll_datei = os.path.join(aus, "soll.txt")
    if os.path.exists(soll_datei):
        soll = [z.strip() for z in io.open(soll_datei, encoding="utf-8") if z.strip()]
    else:
        soll = [os.path.basename(g)[:-4] for g in sorted(glob.glob(os.path.join(aus, "gruppe-*.txt")))]
    for teil in soll:
        if not os.path.exists(os.path.join(aus, teil + ".exit")):
            fehlend.append(teil + ".exit")
        if teil != "paket" and not os.path.exists(os.path.join(aus, teil + ".trx")):
            fehlend.append(teil + ".trx")
    for pfad in trx:
        name = os.path.basename(pfad)
        z, zeiten, rote, wand, lauf, _ = trx_lesen(pfad)
        for k, s in zeiten:
            klassenzeit[k] += s
        rot += [f"{name}: {r}" for r in rote]
        if sum(v for k, v in z.items() if k != "NotExecuted") == 0:  # nur übersprungen = kein Test lief
            leer.append(name)
        if lauf not in (None, "Completed", "Passed", "Warning"):
            rot.append(f"{name}: Lauf-Ergebnis {lauf}")
        gesamt.update(z)
        fehler = sum(v for k, v in z.items() if k not in GRUEN)
        zeilen.append(f"{name}: bestanden {z['Passed']}, Fehler {fehler}, übersprungen {z['NotExecuted']}{wand}")
    fehler = sum(v for k, v in gesamt.items() if k not in GRUEN)
    text = [f"GESAMT: bestanden {gesamt['Passed']}, Fehler {fehler}, übersprungen {gesamt['NotExecuted']} ({len(trx)} TRX)"] + zeilen
    if fehlend:
        text.append("Fehlende Ergebnisse (abgestürzt oder nicht gestartet?): " + ", ".join(fehlend))
    if leer:
        text.append("Ohne einen einzigen ausgeführten Test (Filter falsch?): " + ", ".join(leer))
    if rot:
        text.append("Rote Tests:")
        text += ["  " + r for r in rot]
    with io.open(os.path.join(aus, "zusammenfassung.txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(text) + "\n")
    print("\n".join(text))
    if neu:
        with io.open(neu, "w", encoding="utf-8", newline="\n") as f:
            f.write("# Klasse\tSekunden (Summe der Einzelzeiten, aus " + os.path.basename(os.path.abspath(aus)) + ")\n")
            for k, s in sorted(klassenzeit.items(), key=lambda x: -x[1]):
                f.write(f"{kurz(k)}\t{s:.1f}\n")
    return 1 if rot or fehlend or leer or not trx else 0


def abgleich(soll_datei, pflicht_datei, *ordner):
    soll = {z.strip() for z in io.open(soll_datei, encoding="utf-8") if z.strip()}
    pflicht = {z.strip() for z in io.open(pflicht_datei, encoding="utf-8") if z.strip()} if os.path.exists(pflicht_datei) else set()
    soll |= pflicht
    gesehen = set()
    for o in ordner:
        for pfad in glob.glob(os.path.join(o, "**", "*.trx"), recursive=True):
            gesehen |= trx_lesen(pfad)[5]
    gesehen_kurz = {kurz(k) for k in gesehen}
    # Klassen ohne Namensraum stehen in den Listen ohne Punkt
    fehlt = sorted(k for k in soll if k not in gesehen and not ("." not in k and k in gesehen_kurz))
    pflicht_fehlt = [k for k in fehlt if k in pflicht]
    for k in fehlt:
        print(("ROT – Pflicht-Klasse ohne Ergebnis: " if k in pflicht else "Hinweis – ohne Ergebnis (Hilfsklasse?): ") + k)
    print(f"Abgleich: {len(soll) - len(fehlt)} von {len(soll)} Soll-Klassen mit Ergebnis, {len(pflicht_fehlt)} Pflicht-Klassen fehlen")
    return 1 if pflicht_fehlt else 0


FATAL_VORDERGRUND = "[FATAL ERROR] Foreground threads were left running"


def fatal_pruefen(gruppe_txt, trx, log, code):
    """T-0818: xUnit wartet nach dem Lauf 10 s auf Vordergrund-Threads und beendet den Prozess sonst mit
    „[FATAL ERROR] Foreground threads were left running“ (Exitcode ≠ 0). Auf main 0.9.133 steht „Waiting 10 seconds …“ ebenso;
    ob danach FATAL kommt, hängt an der Last. Grün nur, wenn ALLES stimmt – sonst rot. Druckt immer eine Zeile."""
    name = os.path.basename(trx)[:-4]
    text = io.open(log, encoding="utf-8", errors="replace").read() if os.path.exists(log) else ""
    if FATAL_VORDERGRUND not in text:
        print(f"{name}: Exitcode {code}")
        return 1
    if not os.path.exists(trx):
        print(f"WARNUNG {name}: Vordergrund-Threads, Prozess zwangsbeendet (Exitcode {code}) – keine TRX: ROT")
        return 1
    z, _, rote, _, lauf, klassen = trx_lesen(trx)
    soll = {k.strip() for k in io.open(gruppe_txt, encoding="utf-8") if k.strip()}
    kurzk = {kurz(k) for k in klassen}
    fehlt = sorted(k for k in soll if k not in klassen and not ("." not in k and k in kurzk))
    gelaufen = sum(v for k, v in z.items() if k != "NotExecuted")
    gruende = []
    if not soll:
        gruende.append("Gruppenliste leer")
    if fehlt:
        gruende.append(f"{len(fehlt)} Klassen ohne Ergebnis ({', '.join(kurz(k) for k in fehlt[:5])})")
    if rote:
        gruende.append(f"{len(rote)} rote Tests")
    if gelaufen == 0:
        gruende.append("kein Test ausgeführt")
    if lauf not in (None, "Completed", "Passed", "Warning"):
        gruende.append(f"Lauf-Ergebnis {lauf}")
    if gruende:
        print(f"WARNUNG {name}: Vordergrund-Threads, Prozess zwangsbeendet (Exitcode {code}) – ROT: " + "; ".join(gruende))
        return 1
    print(f"WARNUNG {name}: Vordergrund-Threads liefen nach dem Lauf weiter, xUnit hat den Prozess zwangsbeendet (Exitcode {code}). "
          f"TRX vollständig ({len(soll)} Klassen, {gelaufen} Tests ausgeführt, 0 Fehler) – zählt grün.")
    return 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) >= 8 and sys.argv[1] == "teilen":
        teilen(*sys.argv[2:8])
    elif len(sys.argv) >= 3 and sys.argv[1] == "zusammenfassen":
        sys.exit(zusammenfassen(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None))
    elif len(sys.argv) >= 5 and sys.argv[1] == "abgleich":
        sys.exit(abgleich(*sys.argv[2:]))
    elif len(sys.argv) == 6 and sys.argv[1] == "fatal":
        sys.exit(fatal_pruefen(*sys.argv[2:6]))
    else:
        sys.exit(__doc__)
