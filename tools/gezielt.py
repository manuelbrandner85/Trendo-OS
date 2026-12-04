#!/usr/bin/env python3
"""T-0817: Welche Testklassen betrifft eine Änderung? Aufruf: gezielt.py <basis-commit> <ausgabeordner>

Abbildung Quelldatei -> Testklassen (Namenskonventionen + Suche nach Typ- und Mitgliedsnamen):
  * geänderte Testdatei: alle Testklassen darin
  * geänderte C#-Datei unter src/: in ihr erklärte Typen (class/record/struct/interface/enum; nicht die Sammeltypen
    MainWindow/App/Program) und – bei Teildateien wie MainWindow.Cad.cs – ihre öffentlichen Mitglieder (ab 6 Zeichen) sowie der
    Namensteil der Datei („Cad“); jede Testdatei, die einen dieser Namen als ganzes Wort enthält, zählt mit allen Testklassen
  * andere Dateien unter src/ (axaml, json, Vorlagen …): Testdateien, die den Dateinamen nennen
  * Projekt-/Bau-Dateien (*.csproj, *.props, *.targets, *.sln, global.json): nur Hinweis „Volltest empfohlen“
  * gelöschte Dateien und Testdaten (nicht .cs) unter tests/: nur Hinweis (nicht sicher abbildbar)
  * immer dazu (gezielt.sh): die Python-Pakettests tests/claude_handoff (wenige Sekunden; sie lesen u. a. alle src/Trendo.App/*.cs) und die Wächter T0777*, NoFixedUser*, RechteKern*, T0813SchreibWaechter, T0813ZustimmungAbdeckung, T0814Vorfrage_Ui, T0815Einzelaktionen
Schreibt <ausgabeordner>/kern.txt, api.txt, app.txt (voll qualifizierte Klassennamen) und grund.txt (warum welche Klasse).
"""
import io
import os
import re
import subprocess
import sys

PROJEKTE = {"kern": "tests/Trendo.Core.Tests", "api": "tests/Trendo.Api.Tests", "app": "tests/Trendo.App.Tests"}
WAECHTER = re.compile(r"^(T0777\w*|NoFixedUser\w*|RechteKern\w*|T0813SchreibWaechter|T0813ZustimmungAbdeckung|T0814Vorfrage_Ui|T0815Einzelaktionen)$")
SAMMELTYPEN = {"MainWindow", "App", "Program", "Extensions", "Helpers"}
BAU = re.compile(r"(\.csproj|\.props|\.targets|\.sln|global\.json|nuget\.config)$", re.I)
KLASSE = re.compile(r"^\s*(?:\[[^\]]*\]\s*)*public\s+(?:sealed\s+|static\s+|partial\s+|abstract\s+)*class\s+(\w+)", re.M)
TYP = re.compile(r"\b(?:class|record|struct|interface|enum)\s+([A-Z]\w+)")
MITGLIED = re.compile(r"^\s*(?:public|internal)\s+(?:static\s+|async\s+|override\s+|virtual\s+|readonly\s+|sealed\s+|new\s+)*[\w<>\[\],.?() ]+?\s+([A-Z]\w{5,})\s*(?:\(|\{|=>|=|;)", re.M)
NAMENSRAUM = re.compile(r"^\s*namespace\s+([\w.]+)", re.M)


def lesen(p):
    try:
        return io.open(p, encoding="utf-8-sig").read()
    except (OSError, UnicodeDecodeError):
        return ""


def testdateien():
    """projekt -> {pfad: (namensraum, [testklassen], text)}"""
    erg = {}
    for proj, ordner in PROJEKTE.items():
        erg[proj] = {}
        for wurzel, _, dateien in os.walk(ordner):
            if os.sep + "bin" in wurzel or os.sep + "obj" in wurzel or "/bin" in wurzel or "/obj" in wurzel:
                continue
            for d in dateien:
                if d.endswith(".cs"):
                    p = os.path.join(wurzel, d).replace("\\", "/")
                    t = lesen(p)
                    ns = NAMENSRAUM.search(t)
                    # auch eigene Attribute wie [PyFact], [WinFact], [BlenderFact], [AvaloniaTheory]
                    klassen = [k for k in KLASSE.findall(t) if re.search(r"\[\w*(Fact|Theory)\b", t)]
                    erg[proj][p] = (ns.group(1) if ns else "", klassen, t)
    return erg


def main(basis, aus):
    def git(*a):
        # check=True: ein fehlgeschlagenes git darf nicht still zu „nichts geändert“ werden; quotepath=off: Umlaute im Pfad bleiben lesbar
        r = subprocess.run(["git", "-c", "core.quotepath=off", *a], capture_output=True, text=True, encoding="utf-8")
        if r.returncode != 0:
            sys.exit(f"git {' '.join(a)} fehlgeschlagen: {r.stderr.strip()}")
        return r.stdout.split("\n")
    geaendert = sorted({x.strip() for x in git("diff", "--name-only", basis) + git("ls-files", "--others", "--exclude-standard") if x.strip()})
    tests = testdateien()
    wahl = {p: {} for p in PROJEKTE}  # projekt -> {fqn: grund}
    hinweise = []

    def nimm(proj, pfad, grund):
        ns, klassen, _ = tests[proj][pfad]
        for k in klassen:
            wahl[proj].setdefault(f"{ns}.{k}" if ns else k, grund)

    for f in geaendert:
        if not os.path.exists(f):
            hinweise.append(f"{f}: gelöscht – betroffene Tests nicht sicher bestimmbar, Volltest empfohlen")
            continue
        if f.startswith("tests/") and not f.endswith(".cs") and "/claude_handoff/" not in f:
            hinweise.append(f"{f}: Testdaten/Nicht-C#-Datei unter tests/ – nicht abgebildet, betroffene Tests von Hand wählen oder Volltest")
        if BAU.search(f):
            hinweise.append(f"{f}: Bau-/Projektdatei geändert – Volltest empfohlen (tools/volltest.sh)")
            continue
        treffer = False
        for proj in PROJEKTE:
            if f in tests[proj] and tests[proj][f][1]:
                nimm(proj, f, f"Testdatei geändert: {f}")
                treffer = True
        # Hilfsdatei der Tests (ohne eigene Testklassen, z. B. ButtonProbe.cs) wird wie Quellcode behandelt: wer ihre Typen nutzt, läuft
        hilfe = not treffer and f.startswith("tests/") and f.endswith(".cs")
        if treffer or not (f.startswith("src/") or hilfe) or not os.path.exists(f):
            continue
        namen = set()
        if f.endswith(".cs"):
            t = lesen(f)
            namen |= {n for n in TYP.findall(t) if n not in SAMMELTYPEN}
            stamm = os.path.basename(f)[:-3]
            if "." in stamm:  # Teildatei, z. B. MainWindow.Cad.cs
                teil = stamm.split(".", 1)[1]
                if len(teil) >= 3:
                    namen.add(teil)
                namen |= set(MITGLIED.findall(t))
        else:
            namen.add(os.path.splitext(os.path.basename(f))[0])
        namen = {n for n in namen if len(n) >= 3 and n not in SAMMELTYPEN}
        teil = os.path.basename(f).split(".")[1] if f.endswith(".cs") and os.path.basename(f).count(".") >= 2 else ""
        if len(teil) >= 3:  # Namenskonvention: MainWindow.Sys03.cs ↔ Sys03UiTests.cs
            for proj in PROJEKTE:
                for pfad in tests[proj]:
                    if os.path.basename(pfad).lower().startswith(teil.lower()):
                        nimm(proj, pfad, f"{f} → Dateiname {os.path.basename(pfad)}")
        if not namen:
            continue
        muster = re.compile(r"\b(" + "|".join(re.escape(n) for n in sorted(namen)) + r")\b")
        gefunden = 0
        for proj in PROJEKTE:
            for pfad, (_, _, text) in tests[proj].items():
                m = muster.search(text)
                if m:
                    nimm(proj, pfad, f"{f} → „{m.group(1)}“ in {os.path.basename(pfad)}")
                    gefunden += 1
        if gefunden == 0:
            hinweise.append(f"{f}: keine Testdatei nennt einen ihrer Namen – prüfen, ob ein Test fehlt")

    for proj in PROJEKTE:
        for pfad, (ns, klassen, _) in tests[proj].items():
            for k in klassen:
                if WAECHTER.match(k):
                    wahl[proj].setdefault(f"{ns}.{k}" if ns else k, "Wächter (immer)")

    os.makedirs(aus, exist_ok=True)
    with io.open(os.path.join(aus, "grund.txt"), "w", encoding="utf-8") as g:
        g.write(f"Basis {basis}: {len(geaendert)} geänderte Dateien\n")
        for f in geaendert:
            g.write(f"  {f}\n")
        for h in hinweise:
            g.write(f"HINWEIS: {h}\n")
        for proj in PROJEKTE:
            with io.open(os.path.join(aus, f"{proj}.txt"), "w", encoding="utf-8") as d:
                for fqn in sorted(wahl[proj]):
                    d.write(fqn + "\n")
                    g.write(f"{proj}\t{fqn}\t{wahl[proj][fqn]}\n")
    print(f"{len(geaendert)} geänderte Dateien → Kern {len(wahl['kern'])}, API {len(wahl['api'])}, App {len(wahl['app'])} Testklassen")
    for h in hinweise:
        print("HINWEIS:", h)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
