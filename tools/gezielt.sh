#!/usr/bin/env bash
# T-0817: Nur die Tests, die eine Änderung betrifft – statt Volltest zwischendurch.
#
#   tools/gezielt.sh <basis-commit> [-o ORDNER] [--ohne-bau] [--nur-liste] [-n GRUPPEN]
#
# Ermittelt aus `git diff --name-only <basis-commit>` (plus neue, noch nicht eingecheckte Dateien) die betroffenen Testklassen
# (Regeln: tools/gezielt.py, Beschreibung docs/testen/gezielt-und-volltest.md), nimmt immer die Wächter dazu
# (T0777, NoFixedUser, RechteKern, T0813/T0814/T0815) und führt sie aus: Kern und API mit `dotnet test --filter`,
# App-Klassen über tools/volltest.sh in parallelen Gruppen. Ergebnis und Begründung je Klasse: <ORDNER>/grund.txt, zusammenfassung.txt.
set -u
cd "$(dirname "$0")/.."
[ $# -ge 1 ] || { sed -n '2,10p' "$0"; exit 2; }
BASIS="$1"; shift
OUT=""; BAU=1; NURLISTE=0; N=3
while [ $# -gt 0 ]; do
  case "$1" in
    -o) OUT="$2"; shift 2;;
    -n) N="$2"; shift 2;;
    --ohne-bau) BAU=0; shift;;
    --nur-liste) NURLISTE=1; shift;;
    *) echo "Unbekannte Angabe: $1" >&2; exit 2;;
  esac
done
git rev-parse --verify -q "$BASIS^{commit}" > /dev/null || { echo "Basis-Commit unbekannt: $BASIS"; exit 2; }
[ -n "$OUT" ] || OUT="${TEMP:-/tmp}/trendo-gezielt-$(date +%Y%m%d-%H%M%S)"
mkdir -p "$OUT"
rm -rf "$OUT"/*.trx "$OUT/app" "$OUT"/abgleich.txt "$OUT"/soll-klassen.txt  # alte Ergebnisse dürfen nicht als neue zählen
win() { if command -v cygpath >/dev/null 2>&1; then cygpath -w "$1"; else echo "$1"; fi; }

python tools/gezielt.py "$BASIS" "$OUT" || exit 1
if [ "$NURLISTE" = 1 ]; then cat "$OUT/grund.txt"; exit 0; fi

if [ "$BAU" = 1 ]; then
  echo "Bau …"
  dotnet build Trendo.sln -c Release > "$OUT/build.log" 2>&1 || { echo "Bau fehlgeschlagen – siehe $OUT/build.log"; exit 1; }
fi

ROT=0
filter() { tr -d '\r' < "$1" | awk '{printf "%sFullyQualifiedName~%s.", (NR>1?"|":""), $0}'; }
for p in kern:tests/Trendo.Core.Tests api:tests/Trendo.Api.Tests; do
  name=${p%%:*}; proj=${p#*:}
  [ -s "$OUT/$name.txt" ] || continue
  echo "$name: $(wc -l < "$OUT/$name.txt") Testklassen …"
  dotnet test "$proj" -c Release --no-build --no-restore --filter "$(filter "$OUT/$name.txt")" \
    --results-directory "$(win "$OUT")" --logger "trx;LogFileName=$name.trx" > "$OUT/$name.log" 2>&1 || { echo "$name: ROT (siehe $OUT/$name.log)"; ROT=1; }
  [ -f "$OUT/$name.trx" ] || { echo "$name: ROT – keine $name.trx geschrieben"; ROT=1; }
  tail -n 3 "$OUT/$name.log" | sed 's/^/  /'
done
# Kern/API-TRX prüfen: ein Filter, der auf keinen Test passt, endet bei dotnet test mit Exit 0 – hier zählt das als rot
if ls "$OUT"/*.trx > /dev/null 2>&1; then python tools/testgruppen.py zusammenfassen "$OUT" > "$OUT/kern-api-zusammenfassung.txt" || { echo "Kern/API: ROT"; sed 's/^/  /' "$OUT/kern-api-zusammenfassung.txt"; ROT=1; }; fi

# Python-Pakettests (wenige Sekunden) immer mit
python -m unittest discover -s tests/claude_handoff > "$OUT/paket.log" 2>&1 && grep -q '^Ran [1-9]' "$OUT/paket.log" || { echo "Paket: ROT (siehe $OUT/paket.log)"; ROT=1; }

if [ -s "$OUT/app.txt" ]; then
  EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests.exe
  [ -f "$EXE" ] || EXE=tests/Trendo.App.Tests/bin/Release/net10.0/Trendo.App.Tests
  # nur Klassen mit Tests (Hilfsklassen in Testdateien fallen hier heraus)
  "$EXE" -list classes 2> "$OUT/app-liste.err" | tr -d '\r' > "$OUT/app-liste.txt"
  [ "${PIPESTATUS[0]}" = 0 ] || { echo "App: Klassenliste fehlgeschlagen (siehe $OUT/app-liste.err)"; exit 1; }
  # alle Klassenzeilen (auch ohne Namensraum, z. B. WebsitePreviewTests), voll qualifiziert vergleichen
  grep -E '^[A-Za-z_][A-Za-z0-9_.+`]*$' "$OUT/app-liste.txt" | sort > "$OUT/app-vorhanden.txt"
  tr -d '\r' < "$OUT/app.txt" | sort > "$OUT/app-gewuenscht.txt"
  comm -23 "$OUT/app-gewuenscht.txt" "$OUT/app-vorhanden.txt" > "$OUT/app-ohne-tests.txt"
  [ -s "$OUT/app-ohne-tests.txt" ] && echo "App: $(wc -l < "$OUT/app-ohne-tests.txt") Klassen ohne eigene Tests übersprungen (Liste: $OUT/app-ohne-tests.txt; Wächter darunter prüft der Abgleich unten)"
  KL=$(comm -12 "$OUT/app-gewuenscht.txt" "$OUT/app-vorhanden.txt" | sed 's/^Trendo\.App\.Tests\.//' | tr '\n' ' ')
  if [ -z "${KL// /}" ]; then
    echo "App: keine ausführbaren Testklassen – App-Teil übersprungen"; ROT=1
  else
    echo "App: $(echo $KL | wc -w) Testklassen in $N Gruppen …"
    tools/volltest.sh --ohne-bau --nur-app -n "$N" -o "$OUT/app" --klassen "$KL" > "$OUT/app.log" 2>&1 || ROT=1
    tail -n 12 "$OUT/app.log" | sed 's/^/  /'
    grep '^WARNUNG' "$OUT/app.log" | sed 's/^/  /'  # T-0818: Vordergrund-Thread-Warnungen immer zeigen, auch wenn sie nicht in den letzten Zeilen stehen
  fi
fi
# Abgleich über alle Teile: jede Wächterklasse (Kern, API, App) muss in einer TRX mit Ergebnis stehen, sonst ROT
cat "$OUT/kern.txt" "$OUT/api.txt" "$OUT/app.txt" > "$OUT/soll-klassen.txt"
python tools/testgruppen.py abgleich "$OUT/soll-klassen.txt" "$OUT/waechter.txt" "$OUT" > "$OUT/abgleich.txt" || ROT=1
grep -E '^(ROT|Abgleich)' "$OUT/abgleich.txt" | sed 's/^/  /'
if [ "$ROT" != 0 ]; then echo "GEZIELT: ROT ($OUT)"
elif grep -q '^HINWEIS:.*Volltest empfohlen' "$OUT/grund.txt"; then echo "GEZIELT: GRÜN, aber eingeschränkt – Volltest empfohlen (siehe $OUT/grund.txt)"; exit 3
else echo "GEZIELT: GRÜN ($OUT)"; fi
exit "$ROT"
