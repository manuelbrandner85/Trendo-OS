"""Laufzeit: liest den Aufruf, prüft alle Angaben, zeigt Hilfe und startet den Befehl."""

import math
import os
import stat

GERAETE = ("con", "prn", "aux", "nul", "conin$", "conout$", "clock$")


class Ende(Exception):
    """Beendet das Programm. 1 = Fehler bei der Arbeit, 2 = falsch aufgerufen."""

    def __init__(self, code, text):
        super().__init__(text)
        self.code = code
        self.text = text


class Teil:
    """Eine Angabe: argument, option, schalter oder zaehler."""

    def __init__(self, art, name, kurz, typ, hilfe, pflicht=False, mehrfach=False,
                 vorgabe="", umgebung="", werte=(), min=None, max=None):
        self.art, self.name, self.kurz, self.typ, self.hilfe = art, name, kurz, typ, hilfe
        self.pflicht, self.mehrfach, self.vorgabe, self.umgebung = pflicht, mehrfach, vorgabe, umgebung
        self.werte, self.min, self.max = list(werte), min, max

    @property
    def wo(self):
        return f"<{self.name}>" if self.art == "argument" else f"--{self.name}"


class Befehl:
    def __init__(self, name, hilfe, tun=None, teile=(), unter=()):
        self.name, self.hilfe, self.tun = name, hilfe, tun
        self.teile, self.unter = list(teile), list(unter)


# Zahlen und Text so, dass alle Sprachen dasselbe ausgeben:
# höchstens sechs Nachkommastellen, kaufmännisch gerundet.

def ohne_vorzeichen(t):
    return t[1:] if t[:1] in ("+", "-") else t


def ziffern(t, von, bis):
    return von <= len(t) <= bis and all(c in "0123456789" for c in t)


def unklar(t):
    """Tausend oder eins? „1.000“ und „12.500“ können beides heißen, „0.125“ und „1.5“ nicht."""
    g = ohne_vorzeichen(t).split(".")
    return len(g) == 2 and ziffern(g[0], 1, 3) and g[0][0] != "0" and ziffern(g[1], 3, 3)


def frage(t):
    return f"„{t}“ ist nicht eindeutig. Schreib {t.replace('.', '')} oder {t.replace('.', ',')}."


def lies_zahl(t):
    """Liest 1234,5 und 1234.5, dazu 1.234,50 und 1.234.567 mit Tausenderpunkten."""
    s = ohne_vorzeichen(t).split(",")
    g = s[0].split(".")
    if (len(s) <= 2 and len(g) > (1 if len(s) == 2 else 2) and ziffern(g[0], 1, 3) and g[0][0] != "0"
            and all(ziffern(x, 3, 3) for x in g[1:])):
        t = t.replace(".", "")
    t = t.replace(",", ".")
    k = ohne_vorzeichen(t)
    if not any(c in "0123456789" for c in k) or len(k) > 30 or any(c not in "0123456789." for c in k):
        return None
    if k.count(".") > 1 or len(k.split(".")[0]) > 15:
        return None
    return float(t)


def datum(t):
    """31.12.2026 oder 2026-12-31 als vergleichbare Zahl."""
    s = t.split(".")
    if len(s) != 3:
        s = t.split("-")[::-1]
        if len(s) != 3 or len(s[0]) != 2 or len(s[1]) != 2:
            return None
    if not (ziffern(s[0], 1, 2) and ziffern(s[1], 1, 2) and ziffern(s[2], 4, 4)):
        return None
    tag, monat, jahr = int(s[0]), int(s[1]), int(s[2])
    schalt = jahr % 4 == 0 and (jahr % 100 != 0 or jahr % 400 == 0)
    tage = (29 if schalt else 28) if monat == 2 else 30 if monat in (4, 6, 9, 11) else 31
    return jahr * 10000 + monat * 100 + tag if 1 <= monat <= 12 and 1 <= tag <= tage else None


def form(x):
    a = abs(x)
    if not a < 1e15:
        raise Ende(1, "Fehler: Die Zahl ist zu groß.")
    if a < 9e9:
        s = math.floor(a * 1e6 + 0.5)
        t = str(s // 1000000)
        if s % 1000000:
            t += "." + f"{s % 1000000:06d}".rstrip("0")
    else:
        t = str(math.floor(a + 0.5))
    return "-" + t if x < 0 and t != "0" else t


def teile(a, b):
    if b == 0:
        raise Ende(1, "Fehler: Durch null geteilt.")
    return a / b


def rest(a, b):
    return a - b * boden(teile(a, b))


def wurzel(a):
    if not a >= 0:
        raise Ende(1, "Fehler: Wurzel aus einer negativen Zahl.")
    return math.sqrt(a)


def boden(x):
    return float(math.floor(x)) if math.isfinite(x) else x


def rund(x, stellen):
    p = 1.0
    i = 0
    while i < stellen and i < 6:
        p *= 10
        i += 1
    y = abs(x) * p
    if y < 1e12:
        y *= 1.000000000000001  # 1.005 * 100 ist am Rechner etwas weniger als 100.5
    r = boden(y + 0.5) / p
    return -r if x < 0 else r


def klein(t):
    return "".join(chr(ord(c) + 32) if "A" <= c <= "Z" or ("À" <= c <= "Þ" and c != "×") else c for c in t)


GRUNDFORM = "ss a a a a a a ae c e e e e i i i i d n o o o o o ÷ o u u u u y th y".split(" ")


def grund(t):
    """Zum Sortieren wie im Wörterbuch: ä wie a, ß wie ss, é wie e."""
    return "".join(GRUNDFORM[ord(c) - 0xDF] if "ß" <= c <= "ÿ" else c for c in klein(t))


# Textdateien: UTF-8 oder, wenn das nicht passt, Windows-1252.
# Beim Überschreiben bleiben Kodierung, BOM und Zeilenenden der alten Datei.

OBEN = "€\x81‚ƒ„…†‡ˆ‰Š‹Œ\x8dŽ\x8f\x90‘’“”•–—˜™š›œ\x9džŸ"


def lies_text(b):
    """Art (utf8, bom, ansi oder utf16) und Text. UTF-16 wird nicht gelesen."""
    if b[:2] in (b"\xff\xfe", b"\xfe\xff"):
        return "utf16", ""
    bom = b[:3] == b"\xef\xbb\xbf"
    try:
        return ("bom", b[3:].decode("utf-8")) if bom else ("utf8", b.decode("utf-8"))
    except UnicodeDecodeError:
        return "ansi", "".join(OBEN[x - 0x80] if 0x80 <= x < 0xA0 else chr(x) for x in b)


def utf16(p):
    return Ende(1, f"Fehler: Die Datei ist in UTF-16 gespeichert. Speichere sie als UTF-8: {p}")


def schreib_text(alt, zeilen, p):
    art, text = lies_text(alt)
    if art == "utf16":
        raise utf16(p)
    ende = "\r\n" if text.count("\r\n") * 2 > text.count("\n") else "\n"
    neu = "".join(z + ende for z in zeilen)
    if art != "ansi":
        return (b"\xef\xbb\xbf" if art == "bom" else b"") + neu.encode("utf-8", "replace")
    b = bytearray()
    for c in neu:
        oben = OBEN.find(c)
        if oben < 0 and (0x80 <= ord(c) < 0xA0 or ord(c) > 0xFF):
            raise Ende(1, f"Fehler: Die Datei ist in Windows-1252 gespeichert, „{c}“ passt nicht hinein. "
                          f"Speichere sie als UTF-8: {p}")
        b.append(ord(c) if oben < 0 else 0x80 + oben)
    return bytes(b)


def vorschlag(wort, namen):
    """Der ähnlichste Name mit höchstens zwei Tippfehlern, sonst leer."""
    best, abstand = "", 3
    for n in namen:
        z = list(range(len(n) + 1))
        for i, w in enumerate(wort, 1):
            ecke, z[0] = z[0], i
            for j, c in enumerate(n, 1):
                neu = min(z[j] + 1, z[j - 1] + 1, ecke + (w != c))
                ecke, z[j] = z[j], neu
        if z[-1] < abstand and z[-1] < len(n):
            best, abstand = n, z[-1]
    return best


def ort(p):
    """Prüft einen Dateinamen vor jedem Zugriff. Ist die Umgebungsvariable WERKZEUG_NUR_ORDNER gesetzt,
    sieht das Programm nur Dateien in diesem Ordner: keine Verknüpfungen, kein "..", keine vollen Pfade."""
    if not p.strip(" ") or any(c < " " or "\x7f" <= c <= "\x9f" for c in p):
        raise ValueError("leer")
    ordner = os.environ.get("WERKZEUG_NUR_ORDNER")
    if not ordner:
        return p
    ziel = ordner
    for t in p.replace("\\", "/").split("/"):
        if t == ".":
            continue
        n = t.split(".")[0].rstrip(" ").lower()
        geraet = n in GERAETE or (len(n) == 4 and n[:3] in ("com", "lpt") and n[3] in "0123456789¹²³")
        if not t or ":" in t or t[-1] in ". " or geraet:
            raise PermissionError(p)
        ziel = os.path.join(ziel, t)
        try:
            s = os.lstat(ziel)
        except FileNotFoundError:
            continue  # gibt es noch nicht
        if stat.S_ISLNK(s.st_mode) or getattr(s, "st_file_attributes", 0) & 0x400:
            raise PermissionError(p)
    return ziel


def gibt_es(p, art):
    try:
        return art(ort(p))
    except (OSError, ValueError):
        return False


class Lauf:
    """Was ein Befehl tut: Werte lesen, Listen bearbeiten, Text ausgeben. Vorlagen setzen {name} ein."""

    def __init__(self, aus, fehler):
        self.aus, self.fehler, self.werte = aus, fehler, {}
        self.eigene = set()  # selbst geschriebene Zahlen wie 1.125: Der Punkt ist dort sicher ein Komma

    def liste(self, name):
        return self.werte.setdefault(name, [])

    def text(self, vorlage):
        s, i = [], 0
        while i < len(vorlage):
            c = vorlage[i]
            if c in "{}" and vorlage[i + 1:i + 2] == c:
                s.append(c)
                i += 2
                continue
            zu = vorlage.find("}", i) if c == "{" else -1
            if zu < 0:
                s.append(c)
                i += 1
                continue
            s.append(", ".join(self.liste(vorlage[i + 1:zu])))
            i = zu + 1
        return "".join(s)

    @staticmethod
    def schreib(ziel, text):
        ziel.write((text + "\n").encode("utf-8", "replace"))

    def drucke(self, vorlage):
        self.schreib(self.aus, self.text(vorlage))

    def melde(self, vorlage):
        self.schreib(self.fehler, self.text(vorlage))

    def beende(self, code, vorlage):
        t = self.text(vorlage)
        if code == 0 and t:
            self.schreib(self.aus, t)
            t = ""
        raise Ende(code, t)

    def zahl(self, name):
        return self.als_zahl(", ".join(self.liste(name)))

    def als_zahl(self, t):
        if unklar(t) and t not in self.eigene:
            raise Ende(1, f"Fehler: {frage(t)}")
        z = lies_zahl(t)
        if z is None:
            raise Ende(1, f"Fehler: „{t}“ ist keine Zahl.")
        return z

    def anzahl(self, name):
        return float(len(self.liste(name)))

    def laenge(self, name):
        return float(sum(len(z) for z in self.liste(name)))

    def setze(self, ziel, vorlage):
        self.werte[ziel] = [self.text(vorlage)]

    def rechne(self, ziel, wert):
        t = form(wert)
        self.eigene.add(t)
        self.werte[ziel] = [t]

    def lies(self, ziel, datei, fehlt_ok):
        p = self.text(datei)
        try:
            with open(ort(p), "rb") as f:
                art, t = lies_text(f.read())
        except FileNotFoundError:
            if not fehlt_ok:
                raise Ende(1, f"Fehler: Die Datei gibt es nicht: {p}") from None
            art, t = "utf8", ""
        except (OSError, ValueError):
            raise Ende(1, f"Fehler: Die Datei lässt sich nicht lesen: {p}") from None
        if art == "utf16":
            raise utf16(p)
        if not t:
            self.werte[ziel] = []
            return
        if t.endswith("\n"):
            t = t[:-1]
        self.werte[ziel] = [z[:-1] if z.endswith("\r") else z for z in t.split("\n")]

    def schreibe(self, quelle, datei):
        """Schreibt erst eine Zwischendatei, damit bei einem Fehler die alte Datei heil bleibt."""
        p = self.text(datei)
        try:
            ziel, neu = ort(p), ort(p + ".neu")
            alt = b""
            if os.path.isfile(ziel):
                with open(ziel, "rb") as f:
                    alt = f.read()
            inhalt = schreib_text(alt, self.liste(quelle), p)
            with open(neu, "wb") as f:
                f.write(inhalt)
            os.replace(neu, ziel)
        except (OSError, ValueError):
            raise Ende(1, f"Fehler: Die Datei lässt sich nicht schreiben: {p}") from None

    def haenge(self, ziel, vorlage):
        t = self.text(vorlage)
        self.liste(ziel).append(t)

    def entferne(self, ziel, nr):
        li = self.liste(ziel)
        if not 1 <= nr <= len(li) or nr != math.floor(nr):
            raise Ende(1, f"Fehler: Eintrag {form(nr)} gibt es nicht. Vorhanden: {len(li)}")
        del li[int(nr) - 1]

    def filtere(self, ziel, vorlage, ohne):
        t = klein(self.text(vorlage))
        self.werte[ziel] = [z for z in self.liste(ziel) if (t in klein(z)) != ohne]

    def ersetze(self, ziel, von, nach):
        a, b = self.text(von), self.text(nach)
        if a:
            self.werte[ziel] = [z.replace(a, b) for z in self.liste(ziel)]

    def sortiere(self, ziel, rueckwaerts):
        neu = sorted(self.liste(ziel), key=lambda z: (grund(z), klein(z), z))
        self.werte[ziel] = neu[::-1] if rueckwaerts else neu

    def kuerze(self, ziel, anzahl):
        li = self.liste(ziel)
        del li[int(min(max(boden(anzahl), 0), len(li))):]

    def worte(self, ziel, quelle):
        self.werte[ziel] = [w for z in self.liste(quelle) for w in z.replace("\t", " ").split(" ") if w]

    def jede(self, quelle, vorlage):
        for i, z in enumerate(list(self.liste(quelle)), 1):
            self.werte["nr"], self.werte["zeile"] = [str(i)], [z]
            self.drucke(vorlage)

    def ist(self, name, wie, vorlage):
        links = ", ".join(self.liste(name))
        if wie == "leer":
            return not links
        if wie == "da":
            return bool(links)
        rechts = self.text(vorlage)
        if wie == "gleich":
            return links == rechts
        if wie == "ungleich":
            return links != rechts
        if wie == "enthaelt":
            return klein(rechts) in klein(links)
        a, b = datum(links), datum(rechts)
        if a is None or b is None:
            a, b = self.als_zahl(links), self.als_zahl(rechts)
        return a > b if wie == "groesser" else a < b


def ist_option(a):
    return len(a) > 1 and a[0] == "-" and lies_zahl(a) is None


def weg(kette):
    return " ".join(b.name for b in kette)


def falsch(kette, text):
    return Ende(2, f"Fehler: {text}\nHilfe: {weg(kette)} --help")


def meinst(wort, namen, vor):
    v = vorschlag(wort, namen)
    return f" Meintest du „{vor}{v}“?" if v else ""


def bereich(t):
    if t.min is not None and t.max is not None:
        return f"{form(t.min)} bis {form(t.max)}"
    if t.min is not None:
        return f"mindestens {form(t.min)}"
    return f"höchstens {form(t.max)}" if t.max is not None else ""


def erklaerung(t):
    z = []
    if t.typ == "wahl":
        z.append(", ".join(t.werte))
    if bereich(t):
        z.append(bereich(t))
    if t.vorgabe:
        z.append("Vorgabe: " + t.vorgabe)
    if t.umgebung:
        z.append("Umgebungsvariable: " + t.umgebung)
    if t.pflicht and t.art == "option":
        z.append("Pflicht")
    if t.mehrfach and t.art == "option":
        z.append("mehrfach möglich")
    return f"{t.hilfe} ({'; '.join(z)})".lstrip(" ") if z else t.hilfe


def tabelle(titel, zeilen):
    if not zeilen:
        return ""
    w = max(len(links) for links, _ in zeilen)
    return f"\n{titel}:\n" + "".join(f"  {links.ljust(w)}  {rechts}".rstrip(" ") + "\n" for links, rechts in zeilen)


def hilfe(kette):
    b = kette[-1]
    s = b.hilfe + "\n\n" if b.hilfe else ""
    s += "Aufruf: " + weg(kette) + (" <befehl>" if b.unter else "") + " [Optionen]"
    stellen = [t for t in b.teile if t.art == "argument"]
    for t in stellen:
        n = f"<{t.name}>" + (" ..." if t.mehrfach else "")
        s += " " + (n if t.pflicht else f"[{n}]")
    s += "\n" + tabelle("Befehle", [(u.name, u.hilfe) for u in b.unter])
    s += tabelle("Angaben", [(t.name, erklaerung(t)) for t in stellen])
    opt = [t for x in kette for t in x.teile if t.art != "argument"]
    zeilen = []
    for t in opt:
        wert = f" <{t.typ}>" if t.art == "option" and t.typ != "geheim" else ""
        zeilen.append(((f"-{t.kurz}, " if t.kurz else "    ") + f"--{t.name}{wert}", erklaerung(t)))
    for kurz, name, text in (("h", "help", "Zeigt diese Hilfe"), ("V", "version", "Zeigt die Version")):
        if all(t.name != name for t in opt):
            zeilen.append((("    " if any(t.kurz == kurz for t in opt) else f"-{kurz}, ") + "--" + name, text))
    return s + tabelle("Optionen", zeilen)


def pruefe(kette, t, wert):
    if t.typ in ("ganz", "zahl"):
        if unklar(wert):
            raise falsch(kette, f"{t.wo}: {frage(wert)}")
        z = lies_zahl(wert)
        if z is None or (t.typ == "ganz" and z != math.floor(z)):
            raise falsch(kette, f"{t.wo}: „{wert}“ ist keine {'ganze ' if t.typ == 'ganz' else ''}Zahl.")
        if (t.min is not None and z < t.min) or (t.max is not None and z > t.max):
            raise falsch(kette, f"{t.wo}: erlaubt ist {bereich(t)}.")
        return form(z)
    if t.typ == "wahl" and wert not in t.werte:
        raise falsch(kette, f"{t.wo}: „{wert}“ geht nicht. Erlaubt: {', '.join(t.werte)}")
    if t.typ == "datei" and not gibt_es(wert, os.path.isfile):
        raise falsch(kette, f"{t.wo}: Die Datei gibt es nicht: {wert}")
    if t.typ == "ordner" and not gibt_es(wert, os.path.isdir):
        raise falsch(kette, f"{t.wo}: Den Ordner gibt es nicht: {wert}")
    return wert


class Programm:
    def __init__(self, version, wurzel):
        self.version, self.wurzel = version, wurzel

    def start(self, args, aus, fehler):
        try:
            self.fuehre(args, aus, fehler)
            return 0
        except Ende as e:
            if e.text:
                fehler.write((e.text + "\n").encode("utf-8", "replace"))
            return e.code

    def fuehre(self, args, aus, fehler):
        kette, gegeben, lose, nur_text, i = [self.wurzel], {}, [], False, 0

        def merke(t, wert):
            nonlocal i
            li = gegeben.setdefault(t.name, [])
            if t.art in ("schalter", "zaehler"):
                if wert is not None:
                    raise falsch(kette, f"{t.wo} nimmt keinen Wert an.")
                li.append("ja")
                return
            if t.typ == "geheim":
                raise falsch(kette, f"{t.wo} steht nie im Aufruf. Setz dafür die Umgebungsvariable {t.umgebung}.")
            if wert is None:
                if i + 1 >= len(args) or ist_option(args[i + 1]):
                    raise falsch(kette, f"{t.wo} braucht einen Wert.")
                i += 1
                wert = args[i]
            if not t.mehrfach:
                li.clear()
            li.append(wert)

        def zeige(text):
            aus.write(text.encode("utf-8", "replace"))

        while i < len(args):
            a = args[i]
            opt = [t for b in kette for t in b.teile if t.art != "argument"]
            if not nur_text and a == "--":
                nur_text = True
            elif not nur_text and a.startswith("--"):
                name, gleich, wert = a[2:].partition("=")
                t = next((x for x in opt if x.name == name), None)
                if t is None and name == "help":
                    return zeige(hilfe(kette))
                if t is None and name == "version":
                    return zeige(f"{self.wurzel.name} {self.version}\n")
                if t is None:
                    raise falsch(kette, f"Unbekannte Option „--{name}“.{meinst(name, [x.name for x in opt], '--')}")
                merke(t, wert if gleich else None)
            elif not nur_text and ist_option(a):
                for k in range(1, len(a)):
                    t = next((x for x in opt if x.kurz == a[k]), None)
                    if t is None and a[k] == "h":
                        return zeige(hilfe(kette))
                    if t is None and a[k] == "V":
                        return zeige(f"{self.wurzel.name} {self.version}\n")
                    if t is None:
                        raise falsch(kette, f"Unbekannte Option in „{a}“.")
                    if t.art in ("schalter", "zaehler"):
                        merke(t, None)
                        continue
                    r = a[k + 1:]
                    merke(t, None if not r else r[1:] if r[0] == "=" else r)
                    break
            elif kette[-1].unter:
                u = next((b for b in kette[-1].unter if b.name == a), None)
                if u:
                    kette.append(u)
                elif a in ("hilfe", "help"):
                    for n in args[i + 1:]:
                        kette += [b for b in kette[-1].unter if b.name == n][:1]
                    return zeige(hilfe(kette))
                else:
                    raise falsch(kette, f"Unbekannter Befehl „{a}“.{meinst(a, [b.name for b in kette[-1].unter], '')}")
            else:
                lose.append(a)
            i += 1
        if kette[-1].unter:
            raise Ende(2, hilfe(kette).rstrip("\n"))

        stellen = [t for t in kette[-1].teile if t.art == "argument"]
        for n, w in enumerate(lose):
            if n >= len(stellen) and not (stellen and stellen[-1].mehrfach):
                raise falsch(kette, f"Zu viel angegeben: „{w}“.")
            gegeben.setdefault(stellen[min(n, len(stellen) - 1)].name, []).append(w)

        lauf = Lauf(aus, fehler)
        for t in [t for b in kette for t in b.teile]:
            da = gegeben.get(t.name, [])
            if t.art == "zaehler":
                lauf.werte[t.name] = [str(len(da))]
                continue
            if t.art == "schalter":
                lauf.werte[t.name] = ["ja"] if da else []
                continue
            if not da and t.umgebung and os.environ.get(t.umgebung):
                da = [os.environ[t.umgebung]]
            if not da and t.vorgabe:
                da = [t.vorgabe]
            if not da and t.pflicht:
                raise falsch(kette, f"Die Umgebungsvariable {t.umgebung} fehlt." if t.typ == "geheim" else f"Es fehlt: {t.wo}")
            lauf.werte[t.name] = [pruefe(kette, t, w) for w in da]
            if t.typ in ("ganz", "zahl"):
                lauf.eigene.update(lauf.werte[t.name])
        if kette[-1].tun:
            kette[-1].tun(lauf)
