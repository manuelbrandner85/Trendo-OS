#!/usr/bin/env bash
# T-0817: Volltest mit App-Tests in N parallelen Gruppen (getrennte Prozesse), Kern-, API- und Paket-Tests daneben.
#
#   tools/volltest.sh [-n GRUPPEN] [-o ORDNER] [-t THREADS] [--zeitlimit MINUTEN] [--ohne-bau] [--nur-app] [--klassen "A B …"] [--zeiten DATEI] [--gruppe K [--eigener-rechner]]
#
#   -n           Zahl der App-Gruppen (Standard 5; sinnvoll 4–6)
#   -o           Ergebnisordner (Standard: $TEMP/trendo-volltest-<Zeit>); jeder Lauf schreibt in einen eigenen Unterordner lauf-<ID>
#   -t           höchstens so viele parallele Testsammlungen je App-Gruppe (Standard 4)
#   --zeitlimit  Zeitlimit je Prozess in Minuten (Standard 90); danach wird der Prozessbaum beendet und der Teil zählt rot (Code 124)
#   --ohne-bau   nicht bauen (vorhandener Release-Stand wird geprüft)
#   --nur-app    nur App-Tests (z. B. für einen Probelauf)
#   --klassen    nur diese App-Testklassen (Kurznamen) verteilen – Probelauf auf einer Teilmenge
#   --zeiten     Klassenzeiten für die Verteilung (Standard tools/testzeiten-app.tsv)
#   --gruppe K   T-0831: nur App-Gruppe K von N ausführen (für GitHub Actions: je Gruppe ein Runner). Verteilt wird wie immer
#                über ALLE Klassen (gleiche Gruppen wie im Volltest, alle gruppe-*.txt werden geschrieben); gilt als --nur-app.
#   --eigener-rechner  T-0831: jede Gruppe läuft auf einem EIGENEN Rechner (GitHub-Runner). Dann teilen sich die Klassen aus
#                tools/testgruppen-seriell.txt keinen PC mehr und müssen nicht in eine Gruppe; Klassen einer xUnit-Sammlung dürfen
#                auf mehrere Gruppen verteilt werden (in jedem Prozess laufen sie weiter nacheinander).
#                Nie verwenden, wenn mehrere Gruppen auf DEMSELBEN PC laufen.
#
# Ergebnis im Laufordner: zusammenfassung.txt (eine für alles), *.trx, *.log, *.exit („code sekunden“), soll.txt (alle Teile, die
# ein Ergebnis liefern müssen), cpu.txt (Auslastung alle 5 s), testzeiten-app.tsv (neu gemessene Klassenzeiten; nach einem grünen
# Volltest nach tools/ übernehmen). Die letzte Zeile nennt den Laufordner („LAUFORDNER: …“).
# Exitcode 0 nur, wenn alles grün ist; 1 bei rotem Test, fehlendem Ergebnis, Zeitlimit, Klassenverlust oder Abbruch.
set -u
cd "$(dirname "$0")/.."
N=5; OUT=""; THREADS=4; BAU=1; NURAPP=0; KLASSEN=""; ZEITEN="tools/testzeiten-app.tsv"; LIMIT_MIN=90; GRUPPE=""; SERIELL=tools/testgruppen-seriell.txt
while [ $# -gt 0 ]; do
  case "$1" in
    -n) N="$2"; shift 2;;
    -o) OUT="$2"; shift 2;;
    -t) THREADS="$2"; shift 2;;
    --zeitlimit) LIMIT_MIN="$2"; shift 2;;
    --ohne-bau) BAU=0; shift;;
    --nur-app) NURAPP=1; shift;;
    --klassen) KLASSEN="$2"; shift 2;;
    --zeiten) ZEITEN="$2"; shift 2;;
    --gruppe) GRUPPE="$2"; NURAPP=1; shift 2;;
    --eigener-rechner) SERIELL=""; shift;;
    *) echo "Unbekannte Angabe: $1" >&2; exit 2;;
  esac
done
if [ -n "$GRUPPE" ]; then
  case "$GRUPPE" in ""|*[!0-9]*) echo "--gruppe braucht eine Zahl" >&2; exit 2;; esac
  [ "$GRUPPE" -ge 1 ] && [ "$GRUPPE" -le "$N" ] || { echo "--gruppe $GRUPPE liegt nicht zwischen 1 und $N" >&2; exit 2; }
fi
[ -n "$SERIELL" ] || [ -n "$GRUPPE" ] || { echo "--eigener-rechner nur zusammen mit --gruppe" >&2; exit 2; }
[ -n "$OUT" ] || OUT="${TEMP:-/tmp}/trendo-volltest-$(date +%Y%m%d-%H%M%S)"
# eigener Unterordner je Lauf: ein alter, noch laufender Prozess kann nicht in die Ergebnisse dieses Laufs schreiben
LAUF_ID="$(date +%Y%m%d-%H%M%S)-$$"
RUN="$OUT/lauf-$LAUF_ID"
mkdir -p "$RUN"
win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }
START=$(date +%s)
LIMIT_S=$(( LIMIT_MIN * 60 ))

if [ "$BAU" = 1 ]; then
  echo "Bau (einmal, mit Wiederherstellen der Pakete) …"
  dotnet build Trendo.sln -c Release > "$RUN/build.log" 2>&1 || { echo "Bau fehlgeschlagen – siehe $RUN/build.log"; exit 1; }
fi
EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests.exe
[ -x "$EXE" ] || EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests
[ -f "$EXE" ] || { echo "App-Tests nicht gebaut: $EXE fehlt"; exit 1; }

# Prozess mit Zeitlimit: mit_limit <name> <logdatei> <befehl …>; schreibt <name>.exit („code sekunden“) und <name>.winpid
mit_limit() {
  local name=$1 log=$2; shift 2
  local s; s=$(date +%s)
  "$@" > "$log" 2>&1 &
  local p=$!
  cat "/proc/$p/winpid" > "$RUN/$name.winpid" 2>/dev/null
  while kill -0 "$p" 2>/dev/null; do
    if [ $(( $(date +%s) - s )) -ge "$LIMIT_S" ]; then
      [ -s "$RUN/$name.winpid" ] && taskkill //T //F //PID "$(cat "$RUN/$name.winpid")" > /dev/null 2>&1
      kill "$p" 2>/dev/null; wait "$p" 2>/dev/null
      echo "ZEITLIMIT: nach $LIMIT_MIN min beendet" >> "$log"
      echo "124 $(( $(date +%s) - s ))" > "$RUN/$name.exit"; return
    fi
    sleep 2
  done
  wait "$p"; local code=$?
  echo "$code $(( $(date +%s) - s ))" > "$RUN/$name.exit"
}

# Auslastung messen (eigener Prozess)
CPU_PID=""
if command -v powershell >/dev/null 2>&1; then
  powershell -NoProfile -Command "while (\$true) { \$c = (Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter \"Name='_Total'\").PercentProcessorTime; \$m = Get-CimInstance Win32_OperatingSystem; \"{0:HH:mm:ss} CPU {1,3} % RAM frei {2:0.0} GB\" -f (Get-Date), \$c, (\$m.FreePhysicalMemory/1MB) | Out-File -Append -Encoding utf8 '$(win "$RUN/cpu.txt")'; Start-Sleep 5 }" > /dev/null 2>&1 &
  CPU_PID=$!
fi
PIDS=(); NAMEN=()
# Abbruch oder Ende: Messung beenden; Teile, die noch laufen, samt Kindprozessen beenden (nur eigene, über die gemerkte PID)
aufraeumen() {
  [ -n "$CPU_PID" ] && kill "$CPU_PID" 2>/dev/null
  local i
  for i in "${!PIDS[@]}"; do
    if kill -0 "${PIDS[$i]}" 2>/dev/null; then
      local wp="$RUN/${NAMEN[$i]}.winpid"
      [ -s "$wp" ] && taskkill //T //F //PID "$(cat "$wp")" > /dev/null 2>&1
      kill "${PIDS[$i]}" 2>/dev/null
    fi
  done
}
trap aufraeumen EXIT
trap 'echo "Abgebrochen"; exit 130' INT TERM

: > "$RUN/soll.txt"
starte() { local name=$1; shift; echo "$name" >> "$RUN/soll.txt"; mit_limit "$name" "$RUN/$name.log" "$@" & PIDS+=($!); NAMEN+=("$name"); }
if [ "$NURAPP" = 0 ]; then
  starte kern dotnet test tests/Trendo.Core.Tests -c Release --no-build --no-restore --results-directory "$(win "$RUN")" --logger "trx;LogFileName=kern.trx"
  starte api dotnet test tests/Trendo.Api.Tests -c Release --no-build --no-restore --results-directory "$(win "$RUN")" --logger "trx;LogFileName=api.trx"
  starte paket python -m unittest discover -s tests/claude_handoff
fi

# App-Tests: Klassen holen (alle Zeilen außer Kopf/Leerzeilen – auch Klassen ohne Namensraum), verteilen, je Gruppe ein Prozess
"$EXE" -list classes 2> "$RUN/klassen-liste.err" | tr -d '\r' > "$RUN/klassen-liste.txt"
[ "${PIPESTATUS[0]}" = 0 ] || { echo "Klassenliste fehlgeschlagen (siehe $RUN/klassen-liste.err)"; exit 1; }
grep -E '^[A-Za-z_][A-Za-z0-9_.+`]*$' "$RUN/klassen-liste.txt" > "$RUN/klassen-alle.txt"
if [ -n "$KLASSEN" ]; then
  : > "$RUN/klassen.txt"
  for k in $KLASSEN; do
    awk -v k="$k" '{ n = split($0, t, "."); if ($0 == k || t[n] == k) { print; f = 1 } } END { exit !f }' "$RUN/klassen-alle.txt" >> "$RUN/klassen.txt" \
      || { echo "Testklasse unbekannt: $k"; exit 2; }
  done
else
  cp "$RUN/klassen-alle.txt" "$RUN/klassen.txt"
fi
python tools/testgruppen.py teilen "$RUN/klassen.txt" "$ZEITEN" "${SERIELL:-eigener-rechner}" tests/Trendo.App.Tests "$N" "$RUN" || exit 1
# harter Abgleich: jede gewählte Klasse steckt in genau einer Gruppe
SOLL_KL=$(sort -u "$RUN/klassen.txt" | wc -l); IST_KL=$(cat "$RUN"/gruppe-*.txt | grep -c .)
[ "$SOLL_KL" = "$IST_KL" ] || { echo "ROT: $SOLL_KL Klassen gewählt, aber $IST_KL in den Gruppen"; exit 1; }
if [ -n "$GRUPPE" ]; then
  # die Verteilung kann weniger Gruppen ergeben, als verlangt (nie leere Gruppen) – dann fehlt die Datei: rot, nie still grün
  [ -f "$RUN/gruppe-$GRUPPE.txt" ] || { echo "ROT: Gruppe $GRUPPE gibt es in der Verteilung nicht (siehe $RUN/plan.txt)"; exit 1; }
  GRUPPEN=("$RUN/gruppe-$GRUPPE.txt")
else
  GRUPPEN=("$RUN"/gruppe-*.txt)
fi
for g in "${GRUPPEN[@]}"; do
  name=$(basename "$g" .txt)
  ARGS=()
  while read -r k; do k=${k%$'\r'}; [ -n "$k" ] && ARGS+=(-class "$k"); done < "$g"
  [ ${#ARGS[@]} -gt 0 ] || { echo "ROT: $name ist leer"; exit 1; }  # ohne -class liefe sonst die ganze Suite
  starte "$name" "$EXE" "${ARGS[@]}" -maxThreads "$THREADS" -noColor -trx "$(win "$RUN/$name.trx")"
done
echo "Läuft: ${#GRUPPEN[@]} App-Gruppe(n) ($(cat "${GRUPPEN[@]}" | grep -c .) von $IST_KL Klassen)$([ "$NURAPP" = 0 ] && echo ", Kern, API, Paket") – Zeitlimit je Prozess $LIMIT_MIN min – Ergebnisse in $RUN"
for p in "${PIDS[@]}"; do wait "$p"; done
# Pakettests: 0 gefundene Tests zählen rot (ältere Python-Versionen enden dann mit 0)
if [ -f "$RUN/paket.exit" ] && ! grep -q '^Ran [1-9]' "$RUN/paket.log"; then echo "5 $(cut -d' ' -f2 < "$RUN/paket.exit")" > "$RUN/paket.exit"; fi

echo
python tools/testgruppen.py zusammenfassen "$RUN" "$RUN/testzeiten-app.tsv"
ROT=$?
for e in "$RUN"/*.exit; do
  [ -f "$e" ] || continue
  code=$(cut -d' ' -f1 < "$e")
  teil=$(basename "$e" .exit)
  case "$code" in
    0) ;;
    124) echo "$teil: Zeitlimit überschritten"; ROT=1;;
    *)
      # T-0818: App-Gruppe, die xUnit wegen weiterlaufender Vordergrund-Threads zwangsbeendet hat – grün nur bei vollständiger,
      # fehlerfreier TRX; die WARNUNG steht immer in der Ausgabe und in zusammenfassung.txt, nie still verschluckt
      if [[ "$teil" == gruppe-* ]]; then
        python tools/testgruppen.py fatal "$RUN/$teil.txt" "$RUN/$teil.trx" "$RUN/$teil.log" "$code" | tee -a "$RUN/zusammenfassung.txt"
        [ "${PIPESTATUS[0]}" = 0 ] || ROT=1
      else
        echo "$teil: Exitcode $code"; ROT=1
      fi;;
  esac
done
for e in "$RUN"/gruppe-*.exit; do [ -f "$e" ] && echo "$(basename "$e" .exit): Wanduhr $(cut -d' ' -f2 < "$e") s"; done | tee -a "$RUN/zusammenfassung.txt"
echo "Gesamt-Wanduhr: $(( $(date +%s) - START )) s" | tee -a "$RUN/zusammenfassung.txt"
[ -f "$RUN/cpu.txt" ] && echo "Auslastung: $(grep -o 'CPU *[0-9]*' "$RUN/cpu.txt" | awk '{s+=$2; if ($2>m) m=$2; n++} END {if (n) printf "Mittel %.0f %%, Spitze %d %% (%d Messungen)", s/n, m, n}')" | tee -a "$RUN/zusammenfassung.txt"
[ "$ROT" = 0 ] && echo "ERGEBNIS: GRÜN" || echo "ERGEBNIS: ROT"
echo "LAUFORDNER: $RUN"
exit "$ROT"
