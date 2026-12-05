#!/usr/bin/env python3
"""T-0817: Welche Testklassen betrifft eine Änderung? Aufruf: gezielt.py <basis-commit> <ausgabeordner>

Abbildung Quelldatei -> Testklassen (Namenskonventionen + Suche nach Typ- und Mitgliedsnamen):
  * geänderte Testdatei: alle Testklassen darin
  * geänderte C#-Datei unter src/: in ihr erklärte Typen (class/record/struct/interface/enum; nicht die Sammeltypen
    MainWindow/App/Program) und – bei Teildateien wie MainWindow.Cad.cs – ihre öffentlichen Mitglieder (ab 6 Zeichen) sowie der
    Namensteil der Datei („Cad“); jede Testdatei, die einen dieser Namen als ganzes Wort enthält, zählt mit allen Testklassen
  * Hilfsdateien der Tests (.cs ohne eigene Tests) wie Quellcode; alle anderen Dateien (axaml, json, yaml, Testdaten, Skripte …):
    Testdateien, die den Dateinamen oder seinen Stamm nennen
  * Projekt-/Bau-Dateien (*.csproj, *.props, *.targets, *.sln, global.json), gelöschte/umbenannte Dateien (alter Pfad,
    --no-renames) und JEDE Datei, der keine Testklasse zugeordnet werden kann: Hinweis „Volltest empfohlen“ (gezielt.sh: Exit 3)
  * *.md: wie jede andere Datei per Dateiname gesucht; ohne Treffer unter docs/, tasks/, reports/ nur Notiz, sonst Hinweis
  * immer dazu (gezielt.sh): die Python-Pakettests tests/claude_handoff (wenige Sekunden; sie lesen u. a. alle src/Trendo.App/*.cs) und die Wächter T0777*, NoFixedUser*, RechteKern*, T0813SchreibWaechter, T0813ZustimmungAbdeckung, T0814Vorfrage_Ui, T0815Einzelaktionen
Schreibt <ausgabeordner>/kern.txt, api.txt, app.txt (voll qualifizierte Klassennamen), waechter.txt (Pflicht-Klassen)
und grund.txt (warum welche Klasse, HINWEIS-/NOTIZ-Zeilen).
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
            teile = os.path.normpath(wurzel).split(os.sep)
            if "bin" in teile or "obj" in teile:  # Pfadsegmente, nicht Teilzeichenkette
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
    geaendert = sorted({x.strip() for x in git("diff", "--name-only", "--no-renames", basis) + git("ls-files", "--others", "--exclude-standard") if x.strip()})
    tests = testdateien()
    wahl = {p: {} for p in PROJEKTE}  # projekt -> {fqn: grund}
    hinweise = []
    notizen = []

    def nimm(proj, pfad, grund):
        ns, klassen, _ = tests[proj][pfad]
        for k in klassen:
            wahl[proj].setdefault(f"{ns}.{k}" if ns else k, grund)
        return len(klassen)

    for f in geaendert:
        if not os.path.exists(f):  # gelöscht oder umbenannt (alter Pfad; --no-renames)
            hinweise.append(f"{f}: gelöscht/umbenannt – betroffene Tests nicht sicher bestimmbar, Volltest empfohlen")
            continue
        if BAU.search(f):
            hinweise.append(f"{f}: Bau-/Projektdatei geändert – Volltest empfohlen (tools/volltest.sh)")
            continue
        if f.startswith("tests/claude_handoff/"):
            continue  # die Python-Pakettests laufen in gezielt.sh immer
        treffer = 0
        for proj in PROJEKTE:
            if f in tests[proj] and tests[proj][f][1]:
                treffer += nimm(proj, f, f"Testdatei geändert: {f}")
        if treffer:
            continue
        # alles andere (Quellcode, Hilfsdatei der Tests, Daten, Skripte, Konfiguration): über Namen in den Testdateien suchen
        namen = set()
        stamm = os.path.splitext(os.path.basename(f))[0]
        if f.endswith(".cs"):
            t = lesen(f)
            namen |= {n for n in TYP.findall(t) if n not in SAMMELTYPEN}
            if "." in stamm:  # Teildatei, z. B. MainWindow.Cad.cs
                teil = stamm.split(".", 1)[1]
                if len(teil) >= 3:
                    namen.add(teil)
                namen |= set(MITGLIED.findall(t))
            teil = os.path.basename(f).split(".")[1] if os.path.basename(f).count(".") >= 2 else ""
            if len(teil) >= 3:  # Namenskonvention: MainWindow.Sys03.cs <-> Sys03UiTests.cs
                for proj in PROJEKTE:
                    for pfad in tests[proj]:
                        if os.path.basename(pfad).lower().startswith(teil.lower()):
                            treffer += nimm(proj, pfad, f"{f} → Dateiname {os.path.basename(pfad)}")
        else:
            namen |= {os.path.basename(f), stamm}
        namen = {n for n in namen if len(n) >= 3 and n not in SAMMELTYPEN}
        if namen:
            muster = re.compile(r"(?<![\w-])(" + "|".join(re.escape(n) for n in sorted(namen, key=len, reverse=True)) + r")(?![\w-])")
            for proj in PROJEKTE:
                for pfad, (_, _, text) in tests[proj].items():
                    m = muster.search(text)
                    if m:
                        treffer += nimm(proj, pfad, f"{f} → „{m.group(1)}“ in {os.path.basename(pfad)}")
        if treffer == 0 and f.endswith(".md") and f.split("/")[0] in ("docs", "tasks", "reports"):
            # reine Doku ohne Test, der sie liest (Dateiname wurde oben gesucht, z. B. THIRD_PARTY.md → StudioImagesTests)
            notizen.append(f"{f}: Doku – keine Testdatei nennt sie")
        elif treffer == 0:
            hinweise.append(f"{f}: keine Testklasse zugeordnet – Volltest empfohlen (oder Test ergänzen)")

    waechter = set()
    for proj in PROJEKTE:
        for pfad, (ns, klassen, _) in tests[proj].items():
            for k in klassen:
                if WAECHTER.match(k):
                    fqn = f"{ns}.{k}" if ns else k
                    wahl[proj][fqn] = "Wächter (immer)"
                    waechter.add(fqn)
    if not waechter:
        sys.exit("ROT: keine einzige Wächterklasse gefunden – Muster oder Testordner falsch")

    os.makedirs(aus, exist_ok=True)
    with io.open(os.path.join(aus, "grund.txt"), "w", encoding="utf-8", newline="\n") as g:
        g.write(f"Basis {basis}: {len(geaendert)} geänderte Dateien\n")
        for f in geaendert:
            g.write(f"  {f}\n")
        for h in hinweise:
            g.write(f"HINWEIS: {h}\n")
        for h in notizen:
            g.write(f"NOTIZ: {h}\n")
        for proj in PROJEKTE:
            with io.open(os.path.join(aus, f"{proj}.txt"), "w", encoding="utf-8", newline="\n") as d:
                for fqn in sorted(wahl[proj]):
                    d.write(fqn + "\n")
                    g.write(f"{proj}\t{fqn}\t{wahl[proj][fqn]}\n")
    with io.open(os.path.join(aus, "waechter.txt"), "w", encoding="utf-8", newline="\n") as d:
        d.write("".join(k + "\n" for k in sorted(waechter)))
    print(f"{len(geaendert)} geänderte Dateien → Kern {len(wahl['kern'])}, API {len(wahl['api'])}, App {len(wahl['app'])} Testklassen")
    for h in hinweise:
        print("HINWEIS:", h)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    main(sys.argv[1], sys.argv[2])
