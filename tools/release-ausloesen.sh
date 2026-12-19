#!/usr/bin/env bash
# T-0831: Release von Trendo OS auf GitHub auslösen (Ablauf .github/workflows/release.yml), auf das Ende warten und danach das neue
# Setup auf den Desktop legen. Der PC baut und testet nichts – das macht GitHub.
#
#   bash tools/release-ausloesen.sh <version> [--max-minuten M] [--ohne-desktop]
#
#   <version>        z. B. 0.9.153 – muss auf main in src/Trendo.App/Trendo.App.csproj stehen, installer/neuerungen/<version>.md muss es geben
#   --max-minuten    höchstens so lange warten (Standard 150); danach Abbruch mit Hinweis (der Lauf auf GitHub läuft weiter)
#   --ohne-desktop   Setup nicht herunterladen und nicht auf den Desktop legen
#
# Zugang: das in Git gespeicherte GitHub-Credential (git credential fill). Es wird nie ausgegeben, nie in eine Datei geschrieben und
# nie als Programmargument übergeben (curl liest den Kopf aus der Standardeingabe). Exitcode 0 nur, wenn das Release fertig ist und die
# Prüfsumme des heruntergeladenen Setups stimmt.
set -euo pipefail
set +x
REPO_NAME="manuelbrandner85/Trendo-OS"
API="https://api.github.com/repos/$REPO_NAME"
VER=""; MAX_MIN=150; DESKTOP=1
while [ $# -gt 0 ]; do
  case "$1" in
    --max-minuten) MAX_MIN="$2"; shift 2;;
    --ohne-desktop) DESKTOP=0; shift;;
    -*) echo "Unbekannte Angabe: $1" >&2; exit 2;;
    *) VER="$1"; shift;;
  esac
done
[[ "$VER" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Aufruf: bash tools/release-ausloesen.sh <version>, z. B. 0.9.153" >&2; exit 2; }
[[ "$MAX_MIN" =~ ^[0-9]+$ ]] || { echo "--max-minuten braucht eine Zahl" >&2; exit 2; }

TOKEN=$(printf 'protocol=https\nhost=github.com\nusername=manuelbrandner85\n\n' | GIT_TERMINAL_PROMPT=0 git credential fill 2>/dev/null | sed -n 's/^password=//p')
[ -n "$TOKEN" ] || { echo "Kein gespeichertes GitHub-Credential für manuelbrandner85 gefunden." >&2; exit 3; }
ARBEIT=$(mktemp -d "${TEMP:-/tmp}/trendo-release-ausloesen-XXXXXX")
trap 'rm -rf "$ARBEIT"; TOKEN=""' EXIT

# api <methode> <url> [daten-datei] – Antwort nach stdout, HTTP-Code in $ARBEIT/code; der Zugang geht über die Standardeingabe an curl
api() {
  local m=$1 url=$2 daten=${3:-}
  local extra=()
  [ -n "$daten" ] && extra=(-H "Content-Type: application/json" --data-binary "@$daten")
  printf 'header = "Authorization: Bearer %s"\n' "$TOKEN" | curl -sS -K - -X "$m" -H "Accept: application/vnd.github+json" \
    -H "X-GitHub-Api-Version: 2022-11-28" -w '\n%{http_code}' "${extra[@]}" "$url" > "$ARBEIT/antwort" || { echo "000" > "$ARBEIT/code"; return 0; }
  tail -n 1 "$ARBEIT/antwort" > "$ARBEIT/code"
  sed '$d' "$ARBEIT/antwort"
}
code() { cat "$ARBEIT/code"; }
# json <ausdruck>: wertet nur die festen Ausdrücke dieses Skripts aus (nie Daten von außen), die Daten kommen als JSON über stdin
json() { python -c "import json,sys; d=json.load(sys.stdin); print(eval(sys.argv[1], {'d': d}))" "$1"; }

api GET "$API/releases/tags/v$VER" > /dev/null
[ "$(code)" = 404 ] || { echo "Release v$VER gibt es schon (oder GitHub nicht erreichbar, HTTP $(code))."; exit 2; }

echo "Löse das Release $VER auf GitHub aus (Tests + Bau + Veröffentlichung von main) …"
START=$(date -u +%Y-%m-%dT%H:%M:%SZ)
printf '{"ref":"main","inputs":{"version":"%s"},"return_run_details":true}' "$VER" > "$ARBEIT/ausloesen.json"
api POST "$API/actions/workflows/release.yml/dispatches" "$ARBEIT/ausloesen.json" > "$ARBEIT/ausgeloest.json"
case "$(code)" in 200|204) ;; *) echo "Auslösen fehlgeschlagen (HTTP $(code)): $(head -c 300 "$ARBEIT/ausgeloest.json")"; exit 4;; esac
RUN_ID=$(json "d.get('workflow_run_id', '')" < "$ARBEIT/ausgeloest.json" 2>/dev/null || true)
if [ -z "$RUN_ID" ]; then
  # ältere API-Antwort ohne Lauf-Nummer: den neuesten von Hand ausgelösten Lauf seit dem Start suchen
  for _ in 1 2 3 4 5 6; do
    sleep 10
    RUN_ID=$(api GET "$API/actions/workflows/release.yml/runs?event=workflow_dispatch&branch=main&created=>=$START&per_page=1" \
      | json "d['workflow_runs'][0]['id'] if d.get('workflow_runs') else ''" 2>/dev/null || true)
    [ -n "$RUN_ID" ] && break
  done
fi
[ -n "$RUN_ID" ] || { echo "Lauf auf GitHub nicht gefunden – bitte unter https://github.com/$REPO_NAME/actions nachsehen."; exit 4; }
LINK="https://github.com/$REPO_NAME/actions/runs/$RUN_ID"
echo "Lauf: $LINK"

ENDE=$(( $(date +%s) + MAX_MIN * 60 ))
while :; do
  api GET "$API/actions/runs/$RUN_ID" > "$ARBEIT/lauf.json"
  if [ "$(code)" = 200 ]; then
    STATUS=$(json "d['status']" < "$ARBEIT/lauf.json"); ERG=$(json "d['conclusion'] or ''" < "$ARBEIT/lauf.json")
    [ "$STATUS" = completed ] && break
    echo "$(date +%H:%M) läuft noch ($STATUS) …"
  else
    echo "$(date +%H:%M) GitHub antwortet nicht (HTTP $(code)), versuche es weiter …"
  fi
  [ "$(date +%s)" -lt "$ENDE" ] || { echo "Nach $MAX_MIN min noch nicht fertig. Der Lauf geht auf GitHub weiter: $LINK"; exit 5; }
  sleep 60
done
if [ "$ERG" != success ]; then
  echo "ERGEBNIS: ROT ($ERG) – nichts veröffentlicht oder unvollständig. Einzelheiten: $LINK"
  exit 1
fi
api GET "$API/releases/tags/v$VER" > "$ARBEIT/release.json"
[ "$(code)" = 200 ] || { echo "Lauf grün, aber Release v$VER nicht gefunden (HTTP $(code)): $LINK"; exit 1; }
SEITE=$(json "d['html_url']" < "$ARBEIT/release.json")
echo "ERGEBNIS: GRÜN – Release veröffentlicht: $SEITE"
[ "$DESKTOP" = 1 ] || exit 0

# Setup laden, Prüfsumme gegen SHA256SUMS.txt, erst als .neu schreiben, dann umbenennen
laden() {  # laden <dateiname> <ziel>
  local url
  url=$(python -c "import json,sys; print(next(a['url'] for a in json.load(open(sys.argv[1]))['assets'] if a['name']==sys.argv[2]))" "$ARBEIT/release.json" "$1")
  printf 'header = "Authorization: Bearer %s"\n' "$TOKEN" | curl -sS -K - --fail -L -H "Accept: application/octet-stream" -o "$2" "$url"
}
laden SHA256SUMS.txt "$ARBEIT/SHA256SUMS.txt"
laden TrendoOS-Setup.exe "$ARBEIT/TrendoOS-Setup.exe"
SOLL=$(tr -d '\r' < "$ARBEIT/SHA256SUMS.txt" | awk '$2 == "TrendoOS-Setup.exe" || $2 == "*TrendoOS-Setup.exe" {print $1}')
# Prüfsumme über stdin: bei Pfaden mit Backslash setzt sha256sum sonst "\" vor den Wert (0.9.153).
IST=$(sha256sum < "$ARBEIT/TrendoOS-Setup.exe" | cut -d' ' -f1)
[ -n "$SOLL" ] && [ "$SOLL" = "$IST" ] || { echo "ROT: Prüfsumme des geladenen Setups stimmt nicht – Desktop bleibt unverändert."; exit 1; }
DESK=$(powershell -NoProfile -Command "[Environment]::GetFolderPath('Desktop')" | tr -d '\r')
[ -n "$DESK" ] && [ -d "$DESK" ] || { echo "Desktop-Ordner nicht gefunden – Setup nicht abgelegt."; exit 1; }
command -v cygpath >/dev/null 2>&1 && DESK=$(cygpath -u "$DESK")
cp "$ARBEIT/TrendoOS-Setup.exe" "$DESK/Trend OS Setup.exe.neu"
[ "$(sha256sum < "$DESK/Trend OS Setup.exe.neu" | cut -d' ' -f1)" = "$SOLL" ] || { rm -f "$DESK/Trend OS Setup.exe.neu"; echo "ROT: Kopie auf dem Desktop beschädigt."; exit 1; }
mv -f "$DESK/Trend OS Setup.exe.neu" "$DESK/Trend OS Setup.exe"
echo "Setup $VER liegt auf dem Desktop: „Trend OS Setup.exe“ (SHA-256 geprüft)."
