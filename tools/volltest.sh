#!/usr/bin/env bash
# T-0817: Volltest mit App-Tests in N parallelen Gruppen (getrennte Prozesse), Kern-, API- und Paket-Tests daneben.
#
#   tools/volltest.sh [-n GRUPPEN] [-o ORDNER] [-t THREADS] [--ohne-bau] [--nur-app] [--klassen "KlasseA KlasseB …"] [--zeiten DATEI]
#
#   -n          Zahl der App-Gruppen (Standard 5; sinnvoll 4–6)
#   -o          Ergebnisordner (Standard: $TEMP/trendo-volltest-<Zeit>); alle TRX und Protokolle landen dort
#   -t          höchstens so viele parallele Testsammlungen je App-Gruppe (Standard 4)
#   --ohne-bau  nicht bauen (vorhandener Release-Stand wird geprüft)
#   --nur-app   nur App-Tests (z. B. für einen Probelauf)
#   --klassen   nur diese App-Testklassen (Kurznamen) verteilen – Probelauf auf einer Teilmenge
#   --zeiten    Klassenzeiten für die Verteilung (Standard tools/testzeiten-app.tsv)
#
# Ergebnis: <ORDNER>/zusammenfassung.txt (eine Zusammenfassung über alle Gruppen), <ORDNER>/*.trx, cpu.txt (Auslastung alle 5 s),
# testzeiten-app.tsv (neu gemessene Klassenzeiten; nach einem grünen Volltest nach tools/ übernehmen, dann verteilt der nächste Lauf genauer).
# Exitcode 0 nur, wenn alles grün ist; 1, wenn irgendeine Gruppe rot ist oder keine TRX geschrieben hat.
set -u
cd "$(dirname "$0")/.."
N=5; OUT=""; THREADS=4; BAU=1; NURAPP=0; KLASSEN=""; ZEITEN="tools/testzeiten-app.tsv"
while [ $# -gt 0 ]; do
  case "$1" in
    -n) N="$2"; shift 2;;
    -o) OUT="$2"; shift 2;;
    -t) THREADS="$2"; shift 2;;
    --ohne-bau) BAU=0; shift;;
    --nur-app) NURAPP=1; shift;;
    --klassen) KLASSEN="$2"; shift 2;;
    --zeiten) ZEITEN="$2"; shift 2;;
    *) echo "Unbekannte Angabe: $1" >&2; exit 2;;
  esac
done
[ -n "$OUT" ] || OUT="${TEMP:-/tmp}/trendo-volltest-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$OUT"
# alte Ergebnisse im selben Ordner dürfen nicht als neue zählen
rm -f "$OUT"/gruppe-*.txt "$OUT"/*.trx "$OUT"/*.exit "$OUT"/klassen*.txt "$OUT"/plan.txt "$OUT"/zusammenfassung.txt
win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }
START=$(date +%s)

if [ "$BAU" = 1 ]; then
  echo "Bau (einmal, mit Wiederherstellen der Pakete) …"
  dotnet build Trendo.sln -c Release > "$OUT/build.log" 2>&1 || { echo "Bau fehlgeschlagen – siehe $OUT/build.log"; exit 1; }
fi
EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests.exe
[ -x "$EXE" ] || EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests
[ -f "$EXE" ] || { echo "App-Tests nicht gebaut: $EXE fehlt"; exit 1; }

# Auslastung messen (eigener Prozess, wird am Ende per PID beendet)
CPU_PID=""
if command -v powershell >/dev/null 2>&1; then
  powershell -NoProfile -Command "while (\$true) { \$c = (Get-CimInstance Win32_PerfFormattedData_PerfOS_Processor -Filter \"Name='_Total'\").PercentProcessorTime; \$m = Get-CimInstance Win32_OperatingSystem; \"{0:HH:mm:ss} CPU {1,3} % RAM frei {2:0.0} GB\" -f (Get-Date), \$c, (\$m.FreePhysicalMemory/1MB) | Out-File -Append -Encoding utf8 '$(win "$OUT/cpu.txt")'; Start-Sleep 5 }" > /dev/null 2>&1 &
  CPU_PID=$!
fi
aufraeumen() { [ -n "$CPU_PID" ] && kill "$CPU_PID" 2>/dev/null; }
trap aufraeumen EXIT

PIDS=()
if [ "$NURAPP" = 0 ]; then
  ( dotnet test tests/Trendo.Core.Tests -c Release --no-build --no-restore --results-directory "$(win "$OUT")" --logger "trx;LogFileName=kern.trx" > "$OUT/kern.log" 2>&1; echo $? > "$OUT/kern.exit" ) &
  PIDS+=($!)
  ( dotnet test tests/Trendo.Api.Tests -c Release --no-build --no-restore --results-directory "$(win "$OUT")" --logger "trx;LogFileName=api.trx" > "$OUT/api.log" 2>&1; echo $? > "$OUT/api.exit" ) &
  PIDS+=($!)
  ( python -m unittest discover -s tests/claude_handoff > "$OUT/paket.log" 2>&1; c=$?; grep -q '^Ran [1-9]' "$OUT/paket.log" || c=5; echo $c > "$OUT/paket.exit" ) &
  PIDS+=($!)
fi

# App-Tests: Klassen holen, nach Dauer verteilen, je Gruppe ein Prozess
"$EXE" -list classes 2> "$OUT/klassen-liste.err" | tr -d '\r' > "$OUT/klassen-liste.txt"
[ "${PIPESTATUS[0]}" = 0 ] || { echo "Klassenliste fehlgeschlagen (siehe $OUT/klassen-liste.err)"; exit 1; }
grep '^Trendo\.' "$OUT/klassen-liste.txt" > "$OUT/klassen-alle.txt"
if [ -n "$KLASSEN" ]; then
  : > "$OUT/klassen.txt"
  for k in $KLASSEN; do grep -x "Trendo.App.Tests.$k" "$OUT/klassen-alle.txt" >> "$OUT/klassen.txt" || { echo "Testklasse unbekannt: $k"; exit 2; }; done
else
  cp "$OUT/klassen-alle.txt" "$OUT/klassen.txt"
fi
python tools/testgruppen.py teilen "$OUT/klassen.txt" "$ZEITEN" tools/testgruppen-seriell.txt tests/Trendo.App.Tests "$N" "$OUT" || exit 1
for g in "$OUT"/gruppe-*.txt; do
  name=$(basename "$g" .txt)
  ARGS=()
  while read -r k; do k=${k%$'\r'}; [ -n "$k" ] && ARGS+=(-class "$k"); done < "$g"
  [ ${#ARGS[@]} -gt 0 ] || { echo "$name: leer, übersprungen"; rm -f "$g"; continue; }  # ohne -class liefe sonst die ganze Suite
  ( s=$(date +%s); "$EXE" "${ARGS[@]}" -maxThreads "$THREADS" -noColor -trx "$(win "$OUT/$name.trx")" > "$OUT/$name.log" 2>&1
    echo "$? $(( $(date +%s) - s ))" > "$OUT/$name.exit" ) &
  PIDS+=($!)
done
echo "Läuft: $(ls "$OUT"/gruppe-*.txt | wc -l) App-Gruppen$([ "$NURAPP" = 0 ] && echo ", Kern, API, Paket") – Ergebnisse in $OUT"
for p in "${PIDS[@]}"; do wait "$p"; done

echo
python tools/testgruppen.py zusammenfassen "$OUT" "$OUT/testzeiten-app.tsv"
ROT=$?
for e in "$OUT"/*.exit; do
  code=$(cut -d' ' -f1 < "$e")
  [ "$code" = 0 ] || { echo "$(basename "$e" .exit): Exitcode $code"; ROT=1; }
done
for e in "$OUT"/gruppe-*.exit; do echo "$(basename "$e" .exit): Wanduhr $(cut -d' ' -f2 < "$e") s"; done | tee -a "$OUT/zusammenfassung.txt"
echo "Gesamt-Wanduhr: $(( $(date +%s) - START )) s" | tee -a "$OUT/zusammenfassung.txt"
[ -f "$OUT/cpu.txt" ] && echo "Auslastung: $(grep -o 'CPU *[0-9]*' "$OUT/cpu.txt" | awk '{s+=$2; if ($2>m) m=$2; n++} END {if (n) printf "Mittel %.0f %%, Spitze %d %% (%d Messungen)", s/n, m, n}')" | tee -a "$OUT/zusammenfassung.txt"
[ "$ROT" = 0 ] && echo "ERGEBNIS: GRÜN" || echo "ERGEBNIS: ROT"
exit "$ROT"
