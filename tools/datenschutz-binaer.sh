#!/usr/bin/env bash
# T-0821k: Datenschutz-Prüfung auch für Binärbelege (PDF-Ströme, ZIP-Inhalte, PNG/JPEG-Metadaten) eines Diffs.
#
#   tools/datenschutz-binaer.sh [BEREICH] [--protokoll DATEI]      # Standard-Bereich: origin/main...HEAD
#   tools/datenschutz-binaer.sh --dateien DATEI... [--protokoll DATEI]
#
# Sucht ohne Groß-/Kleinschreibung nach Benutzername, Users-Pfad (\, /, %5C), Rechnername, Machine-Id und Login-Id (ohne Bindestrich gesucht) –
# in Text, entpackten PDF-Strömen (zlib und qpdf --qdf --object-streams=disable), entpackten ZIP-Einträgen
# und PNG-tEXt/zTXt/iTXt/eXIf- sowie JPEG-APP-Blöcken. Die Namen kommen zur Laufzeit aus der Umgebung, nie aus dem Repo.
# Exit 0 = sauber, 1 = Treffer, 2 = nicht prüfbar/Bedienfehler. Kern: tools/datenschutz_binaer.py.
set -u
export PYTHONIOENCODING=utf-8
cd "$(dirname "$0")/.."
PY=""
for k in python3 python py; do
  if command -v "$k" >/dev/null 2>&1 && "$k" -c 'import sys; sys.exit(0 if sys.version_info >= (3, 9) else 1)' >/dev/null 2>&1; then PY="$k"; break; fi
done
[ -n "$PY" ] || { echo "FEHLER: Python 3.9 oder neuer nicht gefunden" >&2; exit 2; }
if [ $# -ge 1 ] && [ "${1#--}" = "$1" ]; then B="$1"; shift; exec "$PY" -I tools/datenschutz_binaer.py --bereich "$B" "$@"; fi
exec "$PY" -I tools/datenschutz_binaer.py "$@"
