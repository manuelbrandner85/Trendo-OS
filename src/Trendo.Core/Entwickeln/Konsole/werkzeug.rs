//! Laufzeit: liest den Aufruf, prüft alle Angaben, zeigt Hilfe und startet den Befehl.
#![allow(dead_code)]

use std::collections::{HashMap, HashSet};
use std::io::{Error, ErrorKind, Write};
use std::path::PathBuf;

/// Beendet das Programm. 1 = Fehler bei der Arbeit, 2 = falsch aufgerufen.
#[derive(Debug)]
pub struct Ende {
    pub code: i32,
    pub text: String,
}

pub type Ergebnis<T> = Result<T, Ende>;

fn ende<T>(code: i32, text: String) -> Ergebnis<T> {
    Err(Ende { code, text })
}

/// Eine Angabe: argument, option, schalter oder zaehler.
#[derive(Clone, Default)]
pub struct Teil {
    pub art: String,
    pub name: String,
    pub kurz: String,
    pub typ: String,
    pub hilfe: String,
    pub pflicht: bool,
    pub mehrfach: bool,
    pub vorgabe: String,
    pub umgebung: String,
    pub werte: Vec<String>,
    pub min: Option<f64>,
    pub max: Option<f64>,
}

impl Teil {
    pub fn neu(art: &str, name: &str, kurz: &str, typ: &str, hilfe: &str) -> Self {
        Teil {
            art: art.into(),
            name: name.into(),
            kurz: kurz.into(),
            typ: typ.into(),
            hilfe: hilfe.into(),
            ..Default::default()
        }
    }

    fn wo(&self) -> String {
        if self.art == "argument" {
            format!("<{}>", self.name)
        } else {
            format!("--{}", self.name)
        }
    }

    fn ohne_wert(&self) -> bool {
        self.art == "schalter" || self.art == "zaehler"
    }
}

pub type Tun = fn(&mut Lauf) -> Ergebnis<()>;

pub struct Befehl {
    pub name: String,
    pub hilfe: String,
    pub tun: Option<Tun>,
    pub teile: Vec<Teil>,
    pub unter: Vec<Befehl>,
}

impl Befehl {
    pub fn neu(name: &str, hilfe: &str, tun: Option<Tun>) -> Self {
        Befehl {
            name: name.into(),
            hilfe: hilfe.into(),
            tun,
            teile: Vec::new(),
            unter: Vec::new(),
        }
    }

    fn stellen(&self) -> Vec<&Teil> {
        self.teile.iter().filter(|t| t.art == "argument").collect()
    }
}

// Zahlen und Text so, dass alle Sprachen dasselbe ausgeben:
// höchstens sechs Nachkommastellen, kaufmännisch gerundet.

fn ohne_vorzeichen(t: &str) -> &str {
    t.strip_prefix(['+', '-']).unwrap_or(t)
}

fn ziffern(t: &str, von: usize, bis: usize) -> bool {
    (von..=bis).contains(&t.len()) && t.bytes().all(|c| c.is_ascii_digit())
}

/// Tausend oder eins? „1.000“ und „12.500“ können beides heißen, „0.125“ und „1.5“ nicht.
fn unklar(t: &str) -> bool {
    match ohne_vorzeichen(t).split_once('.') {
        Some((a, b)) => ziffern(a, 1, 3) && !a.starts_with('0') && ziffern(b, 3, 3),
        None => false,
    }
}

fn frage(t: &str) -> String {
    let (a, b) = (t.replace('.', ""), t.replace('.', ","));
    format!("„{t}“ ist nicht eindeutig. Schreib {a} oder {b}.")
}

/// Liest 1234,5 und 1234.5, dazu 1.234,50 und 1.234.567 mit Tausenderpunkten.
pub fn lies_zahl(t: &str) -> Option<f64> {
    let s: Vec<&str> = ohne_vorzeichen(t).split(',').collect();
    let g: Vec<&str> = s[0].split('.').collect();
    let gruppen = s.len() <= 2
        && g.len() > 3 - s.len()
        && ziffern(g[0], 1, 3)
        && !g[0].starts_with('0')
        && g[1..].iter().all(|x| ziffern(x, 3, 3));
    let t = if gruppen {
        t.replace('.', "")
    } else {
        t.into()
    };
    let t = t.replace(',', ".");
    let k = ohne_vorzeichen(&t);
    let punkte = k.chars().filter(|c| *c == '.').count();
    if !k.chars().any(|c| c.is_ascii_digit())
        || k.len() > 30
        || k.chars().any(|c| !c.is_ascii_digit() && c != '.')
        || punkte > 1
        || k.split('.').next().unwrap_or("").len() > 15
    {
        return None;
    }
    t.parse().ok()
}

/// 31.12.2026 oder 2026-12-31 als vergleichbare Zahl.
fn datum(t: &str) -> Option<u32> {
    let mut s: Vec<&str> = t.split('.').collect();
    if s.len() != 3 {
        s = t.split('-').rev().collect();
        if s.len() != 3 || s[0].len() != 2 || s[1].len() != 2 {
            return None;
        }
    }
    if !ziffern(s[0], 1, 2) || !ziffern(s[1], 1, 2) || !ziffern(s[2], 4, 4) {
        return None;
    }
    let tag: u32 = s[0].parse().ok()?;
    let monat: u32 = s[1].parse().ok()?;
    let jahr: u32 = s[2].parse().ok()?;
    let reste = (jahr % 4, jahr % 100, jahr % 400);
    let schalt = matches!(reste, (_, _, 0) | (0, 1.., _));
    let tage = match monat {
        2 if schalt => 29,
        2 => 28,
        4 | 6 | 9 | 11 => 30,
        1..=12 => 31,
        _ => 0,
    };
    (1..=tage)
        .contains(&tag)
        .then_some(jahr * 10000 + monat * 100 + tag)
}

pub fn form(x: f64) -> Ergebnis<String> {
    let a = x.abs();
    if a.is_nan() || a >= 1e15 {
        return ende(1, "Fehler: Die Zahl ist zu groß.".into());
    }
    let t = if a < 9e9 {
        let s = (a * 1e6 + 0.5).floor() as i64;
        let mut t = (s / 1000000).to_string();
        if s % 1000000 != 0 {
            let r = format!("{:06}", s % 1000000);
            t = format!("{t}.{}", r.trim_end_matches('0'));
        }
        t
    } else {
        ((a + 0.5).floor() as i64).to_string()
    };
    Ok(if x < 0.0 && t != "0" {
        format!("-{t}")
    } else {
        t
    })
}

pub fn teile(a: f64, b: f64) -> Ergebnis<f64> {
    if b == 0.0 {
        return ende(1, "Fehler: Durch null geteilt.".into());
    }
    Ok(a / b)
}

pub fn rest(a: f64, b: f64) -> Ergebnis<f64> {
    Ok(a - b * teile(a, b)?.floor())
}

pub fn wurzel(a: f64) -> Ergebnis<f64> {
    if a.is_nan() || a < 0.0 {
        return ende(1, "Fehler: Wurzel aus einer negativen Zahl.".into());
    }
    Ok(a.sqrt())
}

pub fn boden(x: f64) -> f64 {
    x.floor()
}

pub fn betrag(x: f64) -> f64 {
    x.abs()
}

pub fn rund(x: f64, stellen: f64) -> f64 {
    let mut p = 1.0;
    for i in 0..6 {
        if f64::from(i) < stellen {
            p *= 10.0;
        }
    }
    let mut y = x.abs() * p;
    if y < 1e12 {
        y *= 1.000000000000001; // 1.005 * 100 ist am Rechner etwas weniger als 100.5
    }
    let r = (y + 0.5).floor() / p;
    if x < 0.0 {
        -r
    } else {
        r
    }
}

fn klein(t: &str) -> String {
    t.chars()
        .map(|c| match c {
            '×' => c,
            'A'..='Z' | 'À'..='Þ' => char::from_u32(c as u32 + 32).unwrap_or(c),
            _ => c,
        })
        .collect()
}

/// Zum Sortieren wie im Wörterbuch: ä wie a, ß wie ss, é wie e.
fn grund(t: &str) -> String {
    let form = "ss a a a a a a ae c e e e e i i i i d n o o o o o ÷ o u u u u y th y";
    let form: Vec<&str> = form.split(' ').collect();
    let mut s = String::new();
    for c in klein(t).chars() {
        match c {
            'ß'..='ÿ' => s += form[c as usize - 0xDF],
            _ => s.push(c),
        }
    }
    s
}

// Textdateien: UTF-8 oder, wenn das nicht passt, Windows-1252.
// Beim Überschreiben bleiben Kodierung, BOM und Zeilenenden der alten Datei.

const OBEN: &str = "€\u{81}‚ƒ„…†‡ˆ‰Š‹Œ\u{8d}Ž\u{8f}\u{90}‘’“”•–—˜™š›œ\u{9d}žŸ";
const BOM: &[u8] = b"\xef\xbb\xbf";

#[derive(PartialEq)]
enum Art {
    Utf8,
    Bom,
    Ansi,
}

fn lies_text(b: &[u8], p: &str) -> Ergebnis<(Art, String)> {
    if b.starts_with(b"\xff\xfe") || b.starts_with(b"\xfe\xff") {
        let s = "Fehler: Die Datei ist in UTF-16 gespeichert. Speichere sie als UTF-8";
        return ende(1, format!("{s}: {p}"));
    }
    let (art, r) = match b.strip_prefix(BOM) {
        Some(r) => (Art::Bom, r),
        None => (Art::Utf8, b),
    };
    if let Ok(t) = std::str::from_utf8(r) {
        return Ok((art, t.into()));
    }
    let oben: Vec<char> = OBEN.chars().collect();
    let zeichen = b.iter().map(|x| match x {
        0x80..=0x9f => oben[usize::from(*x) - 0x80],
        _ => char::from(*x),
    });
    Ok((Art::Ansi, zeichen.collect()))
}

fn schreib_text(alt: &[u8], zeilen: &[String], p: &str) -> Ergebnis<Vec<u8>> {
    let (art, text) = lies_text(alt, p)?;
    let crlf = text.matches("\r\n").count() * 2 > text.matches('\n').count();
    let zu = if crlf { "\r\n" } else { "\n" };
    let neu: String = zeilen.iter().map(|z| format!("{z}{zu}")).collect();
    if art != Art::Ansi {
        let vorn = if art == Art::Bom { BOM } else { b"" };
        return Ok([vorn, neu.as_bytes()].concat());
    }
    let mut b = Vec::new();
    for c in neu.chars() {
        match (OBEN.chars().position(|o| o == c), c as u32) {
            (Some(i), _) => b.push(0x80 + i as u8),
            (None, n @ (0..=0x7f | 0xa0..=0xff)) => b.push(n as u8),
            _ => {
                let s = "Fehler: Die Datei ist in Windows-1252 gespeichert";
                let s = format!("{s}, „{c}“ passt nicht hinein. Speichere sie als UTF-8: {p}");
                return ende(1, s);
            }
        }
    }
    Ok(b)
}

/// Der ähnlichste Name mit höchstens zwei Tippfehlern, sonst leer.
fn vorschlag(wort: &str, namen: &[&str]) -> String {
    let (mut best, mut abstand) = (String::new(), 3);
    for name in namen {
        let n: Vec<char> = name.chars().collect();
        let mut z: Vec<usize> = (0..=n.len()).collect();
        for (i, w) in wort.chars().enumerate() {
            let mut ecke = z[0];
            z[0] = i + 1;
            for j in 1..=n.len() {
                let neu = (z[j].min(z[j - 1]) + 1).min(ecke + usize::from(w != n[j - 1]));
                ecke = z[j];
                z[j] = neu;
            }
        }
        if z[n.len()] < abstand && z[n.len()] < n.len() {
            abstand = z[n.len()];
            best = name.to_string();
        }
    }
    best
}

fn schreib(ziel: &mut dyn Write, text: &str) {
    // Eine geschlossene Ausgabe (zum Beispiel hinter "head") ist kein Fehler.
    let _ = ziel.write_all(text.as_bytes());
}

#[cfg(windows)]
fn verknuepfung(m: &std::fs::Metadata) -> bool {
    std::os::windows::fs::MetadataExt::file_attributes(m) & 0x400 != 0
}

#[cfg(not(windows))]
fn verknuepfung(m: &std::fs::Metadata) -> bool {
    m.file_type().is_symlink()
}

/// Prüft einen Dateinamen vor jedem Zugriff. Ist die Umgebungsvariable WERKZEUG_NUR_ORDNER gesetzt,
/// sieht das Programm nur Dateien in diesem Ordner: keine Verknüpfungen, kein "..", keine vollen Pfade.
fn ort(p: &str) -> std::io::Result<PathBuf> {
    if p.trim_matches(' ').is_empty() || p.chars().any(char::is_control) {
        return Err(Error::from(ErrorKind::InvalidInput));
    }
    let mut ziel = match std::env::var_os("WERKZEUG_NUR_ORDNER") {
        Some(o) if !o.is_empty() => PathBuf::from(o),
        _ => return Ok(p.into()),
    };
    for t in p.split(['/', '\\']).filter(|t| *t != ".") {
        let n = t.split('.').next().unwrap_or("");
        let n = n.trim_end_matches(' ').to_lowercase();
        let nummer = n.strip_prefix("com").or(n.strip_prefix("lpt"));
        let nummer = nummer.is_some_and(|r| {
            r.chars().count() == 1 && r.chars().all(|c| "0123456789¹²³".contains(c))
        });
        let fest = ["con", "prn", "aux", "nul", "conin$", "conout$", "clock$"];
        if t.is_empty()
            || t.contains(':')
            || t.ends_with(['.', ' '])
            || nummer
            || fest.contains(&n.as_str())
        {
            return Err(Error::from(ErrorKind::PermissionDenied));
        }
        ziel.push(t);
        match std::fs::symlink_metadata(&ziel) {
            Ok(m) if verknuepfung(&m) => return Err(Error::from(ErrorKind::PermissionDenied)),
            Err(e) if e.kind() != ErrorKind::NotFound => return Err(e),
            _ => {}
        }
    }
    Ok(ziel)
}

/// Was ein Befehl tut: Werte lesen, Listen bearbeiten, Text ausgeben. Vorlagen setzen {name} ein.
pub struct Lauf<'a> {
    aus: &'a mut dyn Write,
    fehler: &'a mut dyn Write,
    werte: HashMap<String, Vec<String>>,
    /// Selbst geschriebene Zahlen wie 1.125. Der Punkt ist dort sicher ein Komma.
    eigene: HashSet<String>,
}

impl Lauf<'_> {
    fn liste(&mut self, name: &str) -> &mut Vec<String> {
        self.werte.entry(name.into()).or_default()
    }

    fn verbunden(&self, name: &str) -> String {
        self.werte.get(name).map_or(String::new(), |l| l.join(", "))
    }

    pub fn text(&self, vorlage: &str) -> String {
        let (mut s, mut r) = (String::new(), vorlage);
        while let Some(c) = r.chars().next() {
            let nach = &r[c.len_utf8()..];
            if (c == '{' || c == '}') && nach.starts_with(c) {
                s.push(c);
                r = &nach[1..];
                continue;
            }
            match nach.find('}') {
                Some(zu) if c == '{' => {
                    s += &self.verbunden(&nach[..zu]);
                    r = &nach[zu + 1..];
                }
                _ => {
                    s.push(c);
                    r = nach;
                }
            }
        }
        s
    }

    pub fn drucke(&mut self, vorlage: &str) {
        let t = self.text(vorlage) + "\n";
        schreib(self.aus, &t);
    }

    pub fn melde(&mut self, vorlage: &str) {
        let t = self.text(vorlage) + "\n";
        schreib(self.fehler, &t);
    }

    pub fn beende(&mut self, code: i32, vorlage: &str) -> Ergebnis<()> {
        let t = self.text(vorlage);
        if code == 0 && !t.is_empty() {
            schreib(self.aus, &(t + "\n"));
            return ende(0, String::new());
        }
        ende(code, t)
    }

    pub fn zahl(&self, name: &str) -> Ergebnis<f64> {
        self.als_zahl(&self.verbunden(name))
    }

    fn als_zahl(&self, t: &str) -> Ergebnis<f64> {
        if unklar(t) && !self.eigene.contains(t) {
            return ende(1, format!("Fehler: {}", frage(t)));
        }
        lies_zahl(t).map_or_else(|| ende(1, format!("Fehler: „{t}“ ist keine Zahl.")), Ok)
    }

    pub fn anzahl(&self, name: &str) -> f64 {
        self.werte.get(name).map_or(0.0, |l| l.len() as f64)
    }

    pub fn laenge(&self, name: &str) -> f64 {
        let l = self.werte.get(name);
        l.map_or(0, |l| l.iter().map(|z| z.chars().count()).sum::<usize>()) as f64
    }

    pub fn setze(&mut self, ziel: &str, vorlage: &str) {
        let t = self.text(vorlage);
        self.werte.insert(ziel.into(), vec![t]);
    }

    pub fn rechne(&mut self, ziel: &str, wert: f64) -> Ergebnis<()> {
        let t = form(wert)?;
        self.eigene.insert(t.clone());
        self.werte.insert(ziel.into(), vec![t]);
        Ok(())
    }

    pub fn lies(&mut self, ziel: &str, datei: &str, fehlt_ok: bool) -> Ergebnis<()> {
        let p = self.text(datei);
        let b = match ort(&p).and_then(std::fs::read) {
            Ok(b) => b,
            Err(e) if e.kind() == ErrorKind::NotFound => {
                if !fehlt_ok {
                    return ende(1, format!("Fehler: Die Datei gibt es nicht: {p}"));
                }
                Vec::new()
            }
            Err(_) => return ende(1, format!("Fehler: Die Datei lässt sich nicht lesen: {p}")),
        };
        let (_, t) = lies_text(&b, &p)?;
        let t = t.as_str();
        let mut l = Vec::new();
        if !t.is_empty() {
            for z in t.strip_suffix('\n').unwrap_or(t).split('\n') {
                l.push(z.strip_suffix('\r').unwrap_or(z).to_string());
            }
        }
        self.werte.insert(ziel.into(), l);
        Ok(())
    }

    /// Schreibt erst eine Zwischendatei, damit bei einem Fehler die alte Datei heil bleibt.
    pub fn schreibe(&mut self, quelle: &str, datei: &str) -> Ergebnis<()> {
        let p = self.text(datei);
        let alt = ort(&p).and_then(|ziel| match ziel.is_file() {
            true => std::fs::read(ziel),
            false => Ok(Vec::new()),
        });
        let inhalt = match &alt {
            Ok(b) => schreib_text(b, self.liste(quelle), &p)?,
            Err(_) => Vec::new(),
        };
        let geschrieben = alt.and_then(|_| {
            let (ziel, neu) = (ort(&p)?, ort(&format!("{p}.neu"))?);
            std::fs::write(&neu, inhalt)?;
            std::fs::rename(&neu, ziel)
        });
        match geschrieben {
            Ok(()) => Ok(()),
            Err(_) => ende(
                1,
                format!("Fehler: Die Datei lässt sich nicht schreiben: {p}"),
            ),
        }
    }

    pub fn haenge(&mut self, ziel: &str, vorlage: &str) {
        let t = self.text(vorlage);
        self.liste(ziel).push(t);
    }

    pub fn entferne(&mut self, ziel: &str, nr: f64) -> Ergebnis<()> {
        let l = self.liste(ziel);
        let n = l.len();
        if !(nr >= 1.0 && nr <= n as f64) || nr != nr.floor() {
            let nr = form(nr)?;
            return ende(
                1,
                format!("Fehler: Eintrag {nr} gibt es nicht. Vorhanden: {n}"),
            );
        }
        l.remove(nr as usize - 1);
        Ok(())
    }

    pub fn filtere(&mut self, ziel: &str, vorlage: &str, ohne: bool) {
        let t = klein(&self.text(vorlage));
        self.liste(ziel).retain(|z| klein(z).contains(&t) != ohne);
    }

    pub fn ersetze(&mut self, ziel: &str, von: &str, nach: &str) {
        let (a, b) = (self.text(von), self.text(nach));
        if !a.is_empty() {
            for z in self.liste(ziel) {
                *z = z.replace(&a, &b);
            }
        }
    }

    pub fn sortiere(&mut self, ziel: &str, rueckwaerts: bool) {
        let l = self.liste(ziel);
        l.sort_by_cached_key(|z| (grund(z), klein(z), z.clone()));
        if rueckwaerts {
            l.reverse();
        }
    }

    pub fn kuerze(&mut self, ziel: &str, anzahl: f64) {
        self.liste(ziel).truncate(anzahl.max(0.0) as usize);
    }

    pub fn worte(&mut self, ziel: &str, quelle: &str) {
        let mut l = Vec::new();
        for z in self.liste(quelle) {
            l.extend(
                z.split([' ', '\t'])
                    .filter(|w| !w.is_empty())
                    .map(String::from),
            );
        }
        self.werte.insert(ziel.into(), l);
    }

    pub fn jede(&mut self, quelle: &str, vorlage: &str) {
        for (i, z) in self.liste(quelle).clone().into_iter().enumerate() {
            self.werte.insert("nr".into(), vec![(i + 1).to_string()]);
            self.werte.insert("zeile".into(), vec![z]);
            self.drucke(vorlage);
        }
    }

    pub fn ist(&self, name: &str, wie: &str, vorlage: &str) -> Ergebnis<bool> {
        let (l, r) = (self.verbunden(name), self.text(vorlage));
        Ok(match wie {
            "leer" => l.is_empty(),
            "da" => !l.is_empty(),
            "gleich" => l == r,
            "ungleich" => l != r,
            "enthaelt" => klein(&l).contains(&klein(&r)),
            _ => {
                let (a, b) = match (datum(&l), datum(&r)) {
                    (Some(a), Some(b)) => (f64::from(a), f64::from(b)),
                    _ => (self.als_zahl(&l)?, self.als_zahl(&r)?),
                };
                if wie == "groesser" {
                    a > b
                } else {
                    a < b
                }
            }
        })
    }
}

fn ist_option(a: &str) -> bool {
    a.len() > 1 && a.starts_with('-') && lies_zahl(a).is_none()
}

fn weg(kette: &[&Befehl]) -> String {
    let n: Vec<&str> = kette.iter().map(|b| b.name.as_str()).collect();
    n.join(" ")
}

fn falsch<T>(kette: &[&Befehl], text: String) -> Ergebnis<T> {
    ende(2, format!("Fehler: {text}\nHilfe: {} --help", weg(kette)))
}

fn meinst(wort: &str, namen: &[&str], vor: &str) -> String {
    let v = vorschlag(wort, namen);
    if v.is_empty() {
        v
    } else {
        format!(" Meintest du „{vor}{v}“?")
    }
}

fn optionen<'a>(kette: &[&'a Befehl]) -> Vec<&'a Teil> {
    let alle = kette.iter().flat_map(|b| b.teile.iter());
    alle.filter(|t| t.art != "argument").collect()
}

fn bereich(t: &Teil) -> Ergebnis<String> {
    Ok(match (t.min, t.max) {
        (Some(a), Some(b)) => format!("{} bis {}", form(a)?, form(b)?),
        (Some(a), None) => format!("mindestens {}", form(a)?),
        (None, Some(b)) => format!("höchstens {}", form(b)?),
        _ => String::new(),
    })
}

fn erklaerung(t: &Teil) -> Ergebnis<String> {
    let mut z = Vec::new();
    if t.typ == "wahl" {
        z.push(t.werte.join(", "));
    }
    if t.min.is_some() || t.max.is_some() {
        z.push(bereich(t)?);
    }
    if !t.vorgabe.is_empty() {
        z.push(format!("Vorgabe: {}", t.vorgabe));
    }
    if !t.umgebung.is_empty() {
        z.push(format!("Umgebungsvariable: {}", t.umgebung));
    }
    if t.pflicht && t.art == "option" {
        z.push("Pflicht".into());
    }
    if t.mehrfach && t.art == "option" {
        z.push("mehrfach möglich".into());
    }
    if z.is_empty() {
        return Ok(t.hilfe.clone());
    }
    let s = format!("{} ({})", t.hilfe, z.join("; "));
    Ok(s.trim_start_matches(' ').into())
}

fn tabelle(s: &mut String, titel: &str, zeilen: &[(String, String)]) {
    if zeilen.is_empty() {
        return;
    }
    let w = zeilen.iter().map(|z| z.0.len()).max().unwrap_or(0);
    *s += &format!("\n{titel}:\n");
    for (l, r) in zeilen {
        let z = format!("  {l:w$}  {r}");
        *s += z.trim_end_matches(' ');
        s.push('\n');
    }
}

fn hilfe(kette: &[&Befehl]) -> Ergebnis<String> {
    let b = kette[kette.len() - 1];
    let mut s = String::new();
    if !b.hilfe.is_empty() {
        s += &format!("{}\n\n", b.hilfe);
    }
    s += &format!("Aufruf: {}", weg(kette));
    if !b.unter.is_empty() {
        s += " <befehl>";
    }
    s += " [Optionen]";
    let mut angaben = Vec::new();
    for t in b.stellen() {
        let n = format!("<{}>{}", t.name, if t.mehrfach { " ..." } else { "" });
        s += &if t.pflicht {
            format!(" {n}")
        } else {
            format!(" [{n}]")
        };
        angaben.push((t.name.clone(), erklaerung(t)?));
    }
    s.push('\n');
    let unter: Vec<_> = b
        .unter
        .iter()
        .map(|u| (u.name.clone(), u.hilfe.clone()))
        .collect();
    tabelle(&mut s, "Befehle", &unter);
    tabelle(&mut s, "Angaben", &angaben);
    let opt = optionen(kette);
    let mut zeilen = Vec::new();
    for t in &opt {
        let mut l = if t.kurz.is_empty() {
            "    ".into()
        } else {
            format!("-{}, ", t.kurz)
        };
        l += &format!("--{}", t.name);
        if t.art == "option" && t.typ != "geheim" {
            l += &format!(" <{}>", t.typ);
        }
        zeilen.push((l, erklaerung(t)?));
    }
    for (kurz, name, text) in [
        ("h", "help", "Zeigt diese Hilfe"),
        ("V", "version", "Zeigt die Version"),
    ] {
        if opt.iter().all(|t| t.name != name) {
            let l = if opt.iter().any(|t| t.kurz == kurz) {
                format!("    --{name}")
            } else {
                format!("-{kurz}, --{name}")
            };
            zeilen.push((l, text.into()));
        }
    }
    tabelle(&mut s, "Optionen", &zeilen);
    Ok(s)
}

fn pruefe(kette: &[&Befehl], t: &Teil, wert: &str) -> Ergebnis<String> {
    let wo = t.wo();
    match t.typ.as_str() {
        "ganz" | "zahl" => {
            let art = if t.typ == "ganz" { "ganze " } else { "" };
            if unklar(wert) {
                return falsch(kette, format!("{wo}: {}", frage(wert)));
            }
            let z = match lies_zahl(wert) {
                Some(z) if t.typ == "zahl" || z == z.floor() => z,
                _ => return falsch(kette, format!("{wo}: „{wert}“ ist keine {art}Zahl.")),
            };
            if t.min.is_some_and(|m| z < m) || t.max.is_some_and(|m| z > m) {
                return falsch(kette, format!("{wo}: erlaubt ist {}.", bereich(t)?));
            }
            form(z)
        }
        "wahl" if !t.werte.iter().any(|w| w == wert) => {
            let alle = t.werte.join(", ");
            falsch(kette, format!("{wo}: „{wert}“ geht nicht. Erlaubt: {alle}"))
        }
        "datei" if !ort(wert).is_ok_and(|p| p.is_file()) => {
            falsch(kette, format!("{wo}: Die Datei gibt es nicht: {wert}"))
        }
        "ordner" if !ort(wert).is_ok_and(|p| p.is_dir()) => {
            falsch(kette, format!("{wo}: Den Ordner gibt es nicht: {wert}"))
        }
        _ => Ok(wert.into()),
    }
}

type Gegeben = HashMap<String, Vec<String>>;

/// Merkt sich eine Option. Ohne Wert im selben Wort gilt das nächste Wort.
fn merke(
    kette: &[&Befehl],
    gegeben: &mut Gegeben,
    t: &Teil,
    wert: Option<&str>,
    args: &[String],
    i: &mut usize,
) -> Ergebnis<()> {
    let l = gegeben.entry(t.name.clone()).or_default();
    let wo = t.wo();
    if t.ohne_wert() {
        if wert.is_some() {
            return falsch(kette, format!("{wo} nimmt keinen Wert an."));
        }
        l.push("ja".into());
        return Ok(());
    }
    if t.typ == "geheim" {
        let u = &t.umgebung;
        let s = format!("{wo} steht nie im Aufruf. Setz dafür die Umgebungsvariable {u}.");
        return falsch(kette, s);
    }
    let w = match wert {
        Some(w) => w.to_string(),
        None => match args.get(*i + 1) {
            Some(w) if !ist_option(w) => {
                *i += 1;
                w.clone()
            }
            _ => return falsch(kette, format!("{wo} braucht einen Wert.")),
        },
    };
    if !t.mehrfach {
        l.clear();
    }
    l.push(w);
    Ok(())
}

pub struct Programm {
    pub version: String,
    pub wurzel: Befehl,
}

impl Programm {
    pub fn start(&self, args: &[String], aus: &mut dyn Write, fehler: &mut dyn Write) -> i32 {
        match self.fuehre(args, aus, fehler) {
            Ok(()) => 0,
            Err(e) => {
                if !e.text.is_empty() {
                    schreib(fehler, &(e.text + "\n"));
                }
                e.code
            }
        }
    }

    fn fuehre(&self, args: &[String], aus: &mut dyn Write, fehler: &mut dyn Write) -> Ergebnis<()> {
        let mut kette = vec![&self.wurzel];
        let mut gegeben = Gegeben::new();
        let mut lose: Vec<String> = Vec::new();
        let (mut nur_text, mut i) = (false, 0);
        let version = format!("{} {}\n", self.wurzel.name, self.version);
        while i < args.len() {
            let a = args[i].clone();
            let b = kette[kette.len() - 1];
            let opt = optionen(&kette);
            if !nur_text && a == "--" {
                nur_text = true;
            } else if !nur_text && a.starts_with("--") {
                let (name, wert) = match a[2..].split_once('=') {
                    Some((n, w)) => (n, Some(w)),
                    None => (&a[2..], None),
                };
                match opt.iter().find(|t| t.name == name) {
                    Some(t) => merke(&kette, &mut gegeben, t, wert, args, &mut i)?,
                    None if name == "help" => {
                        schreib(aus, &hilfe(&kette)?);
                        return Ok(());
                    }
                    None if name == "version" => {
                        schreib(aus, &version);
                        return Ok(());
                    }
                    None => {
                        let namen: Vec<&str> = opt.iter().map(|t| t.name.as_str()).collect();
                        let m = meinst(name, &namen, "--");
                        return falsch(&kette, format!("Unbekannte Option „--{name}“.{m}"));
                    }
                }
            } else if !nur_text && ist_option(&a) {
                for (k, c) in a.char_indices().skip(1) {
                    let t = match opt.iter().find(|t| t.kurz == c.to_string()) {
                        Some(t) => t,
                        None if c == 'h' => {
                            schreib(aus, &hilfe(&kette)?);
                            return Ok(());
                        }
                        None if c == 'V' => {
                            schreib(aus, &version);
                            return Ok(());
                        }
                        None => return falsch(&kette, format!("Unbekannte Option in „{a}“.")),
                    };
                    if t.ohne_wert() {
                        merke(&kette, &mut gegeben, t, None, args, &mut i)?;
                        continue;
                    }
                    let r = &a[k + 1..];
                    let wert = (!r.is_empty()).then(|| r.strip_prefix('=').unwrap_or(r));
                    merke(&kette, &mut gegeben, t, wert, args, &mut i)?;
                    break;
                }
            } else if !b.unter.is_empty() {
                if let Some(u) = b.unter.iter().find(|u| u.name == a) {
                    kette.push(u);
                } else if a == "hilfe" || a == "help" {
                    for n in &args[i + 1..] {
                        let b = kette[kette.len() - 1];
                        kette.extend(b.unter.iter().find(|u| &u.name == n));
                    }
                    schreib(aus, &hilfe(&kette)?);
                    return Ok(());
                } else {
                    let namen: Vec<&str> = b.unter.iter().map(|u| u.name.as_str()).collect();
                    let m = meinst(&a, &namen, "");
                    return falsch(&kette, format!("Unbekannter Befehl „{a}“.{m}"));
                }
            } else {
                lose.push(a);
            }
            i += 1;
        }
        let b = kette[kette.len() - 1];
        if !b.unter.is_empty() {
            return ende(2, hilfe(&kette)?.trim_end_matches('\n').into());
        }

        let stellen = b.stellen();
        for (n, w) in lose.into_iter().enumerate() {
            let t = match stellen.get(n).or(stellen.last().filter(|t| t.mehrfach)) {
                Some(t) => t,
                None => return falsch(&kette, format!("Zu viel angegeben: „{w}“.")),
            };
            gegeben.entry(t.name.clone()).or_default().push(w);
        }

        let (mut werte, mut eigene) = (HashMap::new(), HashSet::new());
        for t in kette.iter().flat_map(|b| b.teile.iter()) {
            let mut da = gegeben.remove(&t.name).unwrap_or_default();
            if t.art == "zaehler" {
                da = vec![da.len().to_string()];
            } else if t.art == "schalter" {
                da.truncate(1);
            } else {
                if da.is_empty() && !t.umgebung.is_empty() {
                    da.extend(std::env::var(&t.umgebung).ok().filter(|u| !u.is_empty()));
                }
                if da.is_empty() && !t.vorgabe.is_empty() {
                    da.push(t.vorgabe.clone());
                }
                if da.is_empty() && t.pflicht {
                    let s = if t.typ == "geheim" {
                        format!("Die Umgebungsvariable {} fehlt.", t.umgebung)
                    } else {
                        format!("Es fehlt: {}", t.wo())
                    };
                    return falsch(&kette, s);
                }
                for w in &mut da {
                    *w = pruefe(&kette, t, w)?;
                }
                if t.typ == "ganz" || t.typ == "zahl" {
                    eigene.extend(da.iter().cloned());
                }
            }
            werte.insert(t.name.clone(), da);
        }
        match b.tun {
            Some(tun) => tun(&mut Lauf {
                aus,
                fehler,
                werte,
                eigene,
            }),
            None => Ok(()),
        }
    }
}
