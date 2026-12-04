#!/usr/bin/env python3
"""T-0817: App-Tests in N Gruppen teilen (nach gemessener Dauer) und TRX-Ergebnisse zusammenfassen.

Befehle:
  teilen <klassenliste> <zeiten.tsv> <seriell.txt> <testordner> <n> <ausgabeordner>
      Liest alle Testklassen (eine je Zeile, voll qualifiziert, z. B. aus `Trendo.App.Tests.exe -list classes`),
      bildet Einheiten (Klassen derselben xUnit-[Collection] bleiben zusammen; alle Klassen aus seriell.txt bilden EINE Einheit,
      weil sie feste Namen in %TEMP%, feste Ports oder die Prozessliste teilen) und verteilt sie nach Dauer gleichmäßig auf n Gruppen
      (längste zuerst in die jeweils leichteste Gruppe). Unbekannte Klassen bekommen den Median. Schreibt gruppe-<i>.txt (Klassen) und plan.txt.
  zusammenfassen <ausgabeordner> [zeiten-neu.tsv]
      Liest alle *.trx im Ordner, schreibt zusammenfassung.txt (je Gruppe und gesamt: bestanden, Fehler, übersprungen, Wanduhr, rote Tests)
      und optional neue Klassenzeiten. Exitcode 1, wenn ein Test rot ist oder eine Gruppe keine TRX geschrieben hat.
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
            t[teile[0].split(".")[-1]] = float(teile[1])
    return t


def sammlungen(testordner):
    """Klassenname -> Name der xUnit-Collection (aus [Collection("…")] im Quelltext)."""
    zu = {}
    muster = re.compile(r'\[Collection\((?:"([^"]+)"|nameof\((\w+)\))\)\]\s*(?:\[[^\]]*\]\s*)*public\s+(?:sealed\s+|partial\s+|static\s+)*class\s+(\w+)')
    for f in glob.glob(os.path.join(testordner, "*.cs")):
        s = io.open(f, encoding="utf-8-sig").read()
        for m in muster.finditer(s):
            zu[m.group(3)] = m.group(1) or m.group(2)
    return zu


def teilen(liste, zeitdatei, seriell_datei, testordner, n, aus):
    n = int(n)
    klassen = [z.strip() for z in io.open(liste, encoding="utf-8") if z.strip().startswith("Trendo.")]
    if not klassen:
        sys.exit("keine Testklassen gefunden")
    zeiten = zeiten_lesen(zeitdatei)
    median = statistics.median(zeiten.values()) if zeiten else 1.0
    seriell = set()
    if os.path.exists(seriell_datei):
        for z in io.open(seriell_datei, encoding="utf-8"):
            z = z.split("#")[0].strip()
            if z:
                seriell.add(z)
    samml = sammlungen(testordner)
    einheiten = collections.OrderedDict()
    for k in klassen:
        kurz = k.split(".")[-1]
        if kurz in seriell:
            schluessel = "seriell"
        elif kurz in samml:
            schluessel = "sammlung:" + samml[kurz]
        else:
            schluessel = "klasse:" + kurz
        einheiten.setdefault(schluessel, []).append(k)
    n = max(1, min(n, len(einheiten)))  # nie leere Gruppen (die liefen ohne -class mit allen Tests)
    gewicht = {e: sum(zeiten.get(k.split(".")[-1], median) for k in ks) for e, ks in einheiten.items()}
    gruppen = [[] for _ in range(n)]
    last = [0.0] * n
    for e in sorted(einheiten, key=lambda e: -gewicht[e]):
        i = min(range(n), key=lambda j: last[j])
        gruppen[i].extend(einheiten[e])
        last[i] += gewicht[e]
    os.makedirs(aus, exist_ok=True)
    with io.open(os.path.join(aus, "plan.txt"), "w", encoding="utf-8") as p:
        p.write(f"{len(klassen)} Klassen in {n} Gruppen; Zeiten aus {zeitdatei} (unbekannt: Median {median:.1f} s)\n")
        for i, g in enumerate(gruppen, 1):
            with io.open(os.path.join(aus, f"gruppe-{i}.txt"), "w", encoding="utf-8", newline="\n") as f:
                f.write("\n".join(g) + "\n")
            extra = " (mit seriell-Einheit)" if any(k.split(".")[-1] in seriell for k in g) else ""
            p.write(f"Gruppe {i}: {len(g)} Klassen, geschätzt {last[i - 1]:.0f} s{extra}\n")
    print(io.open(os.path.join(aus, "plan.txt"), encoding="utf-8").read(), end="")


def zusammenfassen(aus, neu=None):
    zeilen = []
    rot = []
    leere = []
    gesamt = collections.Counter()
    klassenzeit = collections.Counter()
    erwartet = sorted(glob.glob(os.path.join(aus, "gruppe-*.txt")))
    trx = sorted(glob.glob(os.path.join(aus, "*.trx")))
    fehlend = [g for g in erwartet if not os.path.exists(g[:-4] + ".trx")]
    for pfad in trx:
        root = ET.parse(pfad).getroot()
        tests = {ut.get("id"): ut.find("t:TestMethod", NS).get("className") for ut in root.iterfind(".//t:UnitTest", NS)}
        z = collections.Counter()
        for r in root.iterfind(".//t:UnitTestResult", NS):
            ergebnis = r.get("outcome")
            z[ergebnis] += 1
            if r.get("duration"):
                klassenzeit[tests.get(r.get("testId"), "?")] += sekunden(r.get("duration"))
            if ergebnis not in ("Passed", "NotExecuted"):  # Failed, Error, Timeout, Aborted, Inconclusive … zählen rot
                rot.append(f"{os.path.basename(pfad)}: {r.get('testName')} ({ergebnis})")
        t = root.find("t:Times", NS)
        wand = ""
        if t is not None and t.get("start") and t.get("finish"):
            from datetime import datetime
            a = datetime.fromisoformat(re.sub(r"(\.\d{6})\d+", r"\1", t.get("start")))
            b = datetime.fromisoformat(re.sub(r"(\.\d{6})\d+", r"\1", t.get("finish")))
            wand = f", Wanduhr {(b - a).total_seconds():.0f} s"
        if sum(v for k, v in z.items() if k != "NotExecuted") == 0:  # nur übersprungen = kein Test lief
            leere.append((pfad, 0))
        summe = root.find("t:ResultSummary", NS)
        if summe is not None and summe.get("outcome") not in (None, "Completed", "Passed", "Warning"):
            rot.append(f"{os.path.basename(pfad)}: Lauf-Ergebnis {summe.get('outcome')}")
        gesamt.update(z)
        zeilen.append(f"{os.path.basename(pfad)}: bestanden {z['Passed']}, Fehler {z['Failed']}, übersprungen {z['NotExecuted']}{wand}")
    kopf = f"GESAMT: bestanden {gesamt['Passed']}, Fehler {sum(v for k, v in gesamt.items() if k not in ('Passed', 'NotExecuted'))}, übersprungen {gesamt['NotExecuted']} ({len(trx)} TRX)"
    text = [kopf] + zeilen
    if fehlend:
        text.append("Gruppen ohne TRX (abgestürzt?): " + ", ".join(os.path.basename(g) for g in fehlend))
    if rot:
        text.append("Rote Tests:")
        text += ["  " + r for r in rot]
    with io.open(os.path.join(aus, "zusammenfassung.txt"), "w", encoding="utf-8") as f:
        f.write("\n".join(text) + "\n")
    print("\n".join(text))
    if neu:
        with io.open(neu, "w", encoding="utf-8") as f:
            f.write("# Klasse\tSekunden (Summe der Einzelzeiten, aus " + os.path.basename(os.path.abspath(aus)) + ")\n")
            for k, s in sorted(klassenzeit.items(), key=lambda x: -x[1]):
                f.write(f"{k.split('.')[-1]}\t{s:.1f}\n")
    leer = [os.path.basename(p) for p, n in leere]
    if leer:
        text_leer = "Ohne einen einzigen ausgeführten Test (Filter falsch?): " + ", ".join(leer)
        print(text_leer)
        with io.open(os.path.join(aus, "zusammenfassung.txt"), "a", encoding="utf-8") as f:
            f.write(text_leer + "\n")
    return 1 if rot or fehlend or leer or not trx else 0


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) >= 8 and sys.argv[1] == "teilen":
        teilen(*sys.argv[2:8])
    elif len(sys.argv) >= 3 and sys.argv[1] == "zusammenfassen":
        sys.exit(zusammenfassen(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None))
    else:
        sys.exit(__doc__)
