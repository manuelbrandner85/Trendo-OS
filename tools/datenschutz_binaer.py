#!/usr/bin/env python3
"""T-0821k: Datenschutz-Prüfung für Binär- und Textbelege eines Diffs.

Aufruf (meist über tools/datenschutz-binaer.sh):
    python tools/datenschutz_binaer.py [--bereich origin/main...HEAD] [--dateien PFAD ...] [--protokoll DATEI]

Was geprüft wird:
  * jede geänderte oder neue Datei im Diff-Bereich (Inhalt aus dem rechten Commit des Bereichs) oder die angegebenen Dateien;
  * Text direkt (UTF-8, Latin-1, UTF-16LE);
  * PDF: alle Ströme entpackt (FlateDecode per zlib) und – wenn vorhanden – zusätzlich `qpdf --qdf --object-streams=disable`;
  * ZIP (auch docx/xlsx/odt/…): Einträge in einen eigenen Ordner entpackt (nur sichere Namen) und jeder Eintrag rekursiv geprüft;
  * PNG: tEXt, zTXt, iTXt und eXIf-Blöcke (entpackt, falls komprimiert);
  * JPEG: APP-Segmente (EXIF, XMP) und Kommentare;
  * GZIP: entpackt.

Gesucht wird ohne Groß-/Kleinschreibung nach: Benutzername (letztes Segment von %USERPROFILE% bzw. $HOME, als eigenes Wort),
`Users\\<name>` in allen Schreibweisen (\\, /, \\\\, %5C), dem Rechnernamen (%COMPUTERNAME%), Machine-Id und Login-Id (Schreibweise ohne Bindestrich).
Die Namen stehen nie in diesem Skript; sie kommen zur Laufzeit aus der Umgebung. Treffer werden im Protokoll geschwärzt (<treffer>).

Ergebnis: Exit 0 = keine Treffer, Exit 1 = Treffer, Exit 2 = Bedienfehler oder nicht prüfbare Datei.
"""
from __future__ import annotations

import argparse
import gzip
import io
import os
import re
import shutil
import subprocess
import sys
import tempfile
import zipfile
import zlib

PNG_SIG = b"\x89PNG\r\n\x1a\n"


def muster() -> tuple[re.Pattern[bytes], list[str]]:
    home = os.environ.get("USERPROFILE") or os.environ.get("HOME") or ""
    user = os.path.basename(home.rstrip("\\/"))
    pc = os.environ.get("COMPUTERNAME") or ""
    teile: list[bytes] = [rb"machine" + rb"id", rb"login" + rb"id"]  # zusammengesetzt, damit das Skript sich nicht selbst meldet
    namen: list[str] = []
    if len(user) >= 3:
        u = re.escape(user.encode("utf-8"))
        teile.append(rb"(?<![a-z0-9])" + u + rb"(?![a-z0-9])")
        teile.append(rb"users(?:\\{1,4}|/|%5c|%2f)" + u)
        namen.append("Benutzername")
    if len(pc) >= 3:
        teile.append(re.escape(pc.encode("utf-8")))
        namen.append("Rechnername")
    return re.compile(b"|".join(teile), re.IGNORECASE), namen


def utf16(b: bytes) -> bytes:
    """UTF-16LE-Text (z. B. in EXIF/XMP oder Windows-Logs) auf ASCII-Bytes abbilden."""
    if len(b) < 4 or b.count(b"\x00") < len(b) // 4:
        return b""
    try:
        return b[: len(b) - (len(b) % 2)].decode("utf-16-le", errors="ignore").encode("utf-8", errors="ignore")
    except Exception:  # pragma: no cover - decode mit ignore wirft praktisch nie
        return b""


class Pruefer:
    def __init__(self, protokoll: list[str]):
        self.rx, self.namen = muster()
        self.protokoll = protokoll
        self.treffer = 0
        self.fehler = 0
        self.qpdf = finde_qpdf()
        self.arbeit = tempfile.mkdtemp(prefix="trendo-datenschutz-binaer-")
        self.zaehler = {"pdf": 0, "zip": 0, "png": 0, "jpg": 0, "gz": 0, "text": 0}

    def schreibe(self, s: str) -> None:
        self.protokoll.append(s)
        print(s)

    def scan(self, name: str, ebene: str, daten: bytes) -> None:
        for form, b in (("roh", daten), ("utf16", utf16(daten))):
            if not b:
                continue
            for m in self.rx.finditer(b):
                self.treffer += 1
                a, e = max(0, m.start() - 40), min(len(b), m.end() + 40)
                ctx = (b[a:m.start()] + b"<treffer>" + b[m.end():e]).decode("utf-8", errors="replace")
                ctx = self.rx.sub(b"<treffer>", ctx.encode("utf-8")).decode("utf-8", errors="replace")
                ctx = re.sub(r"[\x00-\x1f]", " ", ctx)
                self.schreibe(f"TREFFER {name} [{ebene}/{form}] … {ctx} …")

    def pruefe(self, name: str, daten: bytes, tiefe: int = 0) -> None:
        if tiefe > 4:
            self.schreibe(f"FEHLER {name}: zu tief verschachtelt – nicht geprüft")
            self.fehler += 1
            return
        self.scan(name, "datei", daten)
        if daten.startswith(b"%PDF"):
            self.zaehler["pdf"] += 1
            self.pdf(name, daten)
        elif daten.startswith(b"PK\x03\x04") or daten.startswith(b"PK\x05\x06"):
            self.zaehler["zip"] += 1
            self.zip(name, daten, tiefe)
        elif daten.startswith(PNG_SIG):
            self.zaehler["png"] += 1
            self.png(name, daten)
        elif daten.startswith(b"\xff\xd8\xff"):
            self.zaehler["jpg"] += 1
            self.jpg(name, daten)
        elif daten.startswith(b"\x1f\x8b"):
            self.zaehler["gz"] += 1
            try:
                self.pruefe(name + "!gunzip", gzip.decompress(daten), tiefe + 1)
            except (OSError, EOFError, zlib.error) as ex:
                self.schreibe(f"FEHLER {name}: GZIP nicht lesbar ({ex})")
                self.fehler += 1
        else:
            self.zaehler["text"] += 1

    # --- PDF -------------------------------------------------------------
    def pdf(self, name: str, daten: bytes) -> None:
        stroeme = 0
        for m in re.finditer(rb"stream\r?\n", daten):
            ende = daten.find(b"endstream", m.end())
            if ende < 0:
                continue
            roh = daten[m.end():ende]
            try:
                d = zlib.decompressobj()
                inhalt = d.decompress(roh)
            except zlib.error:
                continue
            stroeme += 1
            self.scan(name, f"pdf-strom@{m.end()}", inhalt)
        self.schreibe(f"  PDF {name}: {stroeme} Ströme entpackt (zlib)")
        if self.qpdf:
            ein = os.path.join(self.arbeit, "ein.pdf")
            aus = os.path.join(self.arbeit, "qdf.pdf")
            with open(ein, "wb") as f:
                f.write(daten)
            r = subprocess.run([self.qpdf, "--qdf", "--object-streams=disable", ein, aus], capture_output=True)
            # qpdf: 0 = ok, 3 = Warnungen (Ergebnis trotzdem geschrieben)
            if r.returncode in (0, 3) and os.path.exists(aus):
                with open(aus, "rb") as f:
                    self.scan(name, "qpdf-qdf", f.read())
                self.schreibe(f"  PDF {name}: qpdf --qdf Exit {r.returncode}, entpackte Fassung durchsucht")
            else:
                self.schreibe(f"FEHLER {name}: qpdf --qdf Exit {r.returncode}")
                self.fehler += 1
        else:
            self.schreibe(f"  PDF {name}: qpdf nicht gefunden – nur zlib-Entpackung")

    # --- ZIP -------------------------------------------------------------
    def zip(self, name: str, daten: bytes, tiefe: int) -> None:
        ziel = tempfile.mkdtemp(prefix="zip-", dir=self.arbeit)
        try:
            with zipfile.ZipFile(io.BytesIO(daten)) as z:
                for info in z.infolist():
                    self.scan(name, "zip-eintragsname", info.filename.encode("utf-8"))
                    if info.is_dir():
                        continue
                    sicher = re.sub(r"[^A-Za-z0-9._-]", "_", info.filename)[-120:] or "eintrag"
                    pfad = os.path.join(ziel, f"{len(os.listdir(ziel)):04d}-{sicher}")
                    with z.open(info) as quelle, open(pfad, "wb") as f:
                        shutil.copyfileobj(quelle, f)
                    with open(pfad, "rb") as f:
                        self.pruefe(f"{name}!{info.filename}", f.read(), tiefe + 1)
            self.schreibe(f"  ZIP {name}: entpackt nach eigenem Ordner und geprüft")
        except (zipfile.BadZipFile, RuntimeError, NotImplementedError) as ex:
            self.schreibe(f"FEHLER {name}: ZIP nicht lesbar ({ex})")
            self.fehler += 1

    # --- PNG -------------------------------------------------------------
    def png(self, name: str, daten: bytes) -> None:
        pos, bloecke = 8, []
        while pos + 8 <= len(daten):
            laenge = int.from_bytes(daten[pos:pos + 4], "big")
            art = daten[pos + 4:pos + 8]
            inhalt = daten[pos + 8:pos + 8 + laenge]
            pos += 12 + laenge
            if art in (b"tEXt", b"zTXt", b"iTXt", b"eXIf"):
                bloecke.append(art.decode())
                text = inhalt
                try:
                    if art == b"zTXt":
                        k = inhalt.index(b"\x00")
                        text = inhalt[:k] + b" " + zlib.decompress(inhalt[k + 2:])
                    elif art == b"iTXt":
                        k = inhalt.index(b"\x00")
                        komprimiert = inhalt[k + 1] == 1
                        rest = inhalt[k + 3:]
                        sprache_ende = rest.index(b"\x00")
                        rest = rest[sprache_ende + 1:]
                        tk_ende = rest.index(b"\x00")
                        wert = rest[tk_ende + 1:]
                        text = inhalt[:k] + b" " + rest[:tk_ende] + b" " + (zlib.decompress(wert) if komprimiert else wert)
                except (ValueError, IndexError, zlib.error) as ex:
                    self.schreibe(f"FEHLER {name}: PNG-Block {art.decode()} nicht lesbar ({ex})")
                    self.fehler += 1
                self.scan(name, f"png-{art.decode()}", text)
            if art == b"IEND":
                break
        self.schreibe(f"  PNG {name}: Textblöcke {', '.join(bloecke) if bloecke else 'keine'}")

    # --- JPEG ------------------------------------------------------------
    def jpg(self, name: str, daten: bytes) -> None:
        pos, segs = 2, []
        while pos + 4 <= len(daten) and daten[pos] == 0xFF:
            marke = daten[pos + 1]
            if marke in (0xD9, 0xDA):  # Ende oder Bilddaten
                break
            laenge = int.from_bytes(daten[pos + 2:pos + 4], "big")
            inhalt = daten[pos + 4:pos + 2 + laenge]
            if 0xE0 <= marke <= 0xEF or marke == 0xFE:
                segs.append(f"{marke:02X}")
                self.scan(name, f"jpg-{marke:02X}", inhalt)
            pos += 2 + laenge
        self.schreibe(f"  JPG {name}: Metadaten-Segmente {', '.join(segs) if segs else 'keine'}")


def finde_qpdf() -> str | None:
    for k in (os.environ.get("QPDF"), shutil.which("qpdf"),
              os.path.join(os.environ.get("LOCALAPPDATA", ""), "TrendoWerkzeuge", "qpdf", "bin", "qpdf.exe")):
        if k and os.path.isfile(k):
            return k
    return None


def git(*args: str) -> bytes:
    return subprocess.run(["git", *args], capture_output=True, check=True).stdout


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--bereich", default=None, help="Diff-Bereich, z. B. origin/main...HEAD")
    ap.add_argument("--dateien", nargs="*", default=None, help="einzelne Dateien im Arbeitsordner prüfen")
    ap.add_argument("--protokoll", default=None, help="Protokoll (geschwärzt) zusätzlich in diese Datei schreiben")
    a = ap.parse_args()
    protokoll: list[str] = []
    p = Pruefer(protokoll)
    if not p.namen:
        print("FEHLER: Benutzer- und Rechnername nicht ermittelbar (USERPROFILE/HOME, COMPUTERNAME)")
        return 2
    try:
        if a.dateien:
            p.schreibe(f"# Datenschutz-Binärprüfung: {len(a.dateien)} Datei(en) im Arbeitsordner")
            for d in a.dateien:
                with open(d, "rb") as f:
                    p.pruefe(d.replace("\\", "/"), f.read())
        else:
            bereich = a.bereich or "origin/main...HEAD"
            rechts = bereich.split("...")[-1].split("..")[-1] or "HEAD"
            namen = git("diff", "--name-only", "--diff-filter=AMRC", "-z", bereich).split(b"\x00")
            namen = [n.decode("utf-8") for n in namen if n]
            p.schreibe(f"# Datenschutz-Binärprüfung: Diff {bereich}, {len(namen)} Datei(en), Inhalt aus {rechts}")
            for n in namen:
                p.pruefe(n, git("cat-file", "blob", f"{rechts}:{n}"))
        z = p.zaehler
        p.schreibe(f"Geprüft: {z['pdf']} PDF, {z['zip']} ZIP, {z['png']} PNG, {z['jpg']} JPG, {z['gz']} GZIP, {z['text']} Text/sonstige; "
                   f"Muster: {', '.join(p.namen)}, Users-Pfad (\\, /, %5C), Machine-Id, Login-Id; qpdf: {'ja' if p.qpdf else 'nein'}")
        p.schreibe(f"ERGEBNIS: {p.treffer} Treffer, {p.fehler} nicht prüfbar")
    finally:
        shutil.rmtree(p.arbeit, ignore_errors=True)
        if a.protokoll:
            with open(a.protokoll, "w", encoding="utf-8", newline="\n") as f:
                f.write("\n".join(protokoll) + "\n")
    if p.fehler:
        return 2
    return 1 if p.treffer else 0


if __name__ == "__main__":
    sys.exit(main())
