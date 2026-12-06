"""T-0820b Fremdprüfung: PDF mit qpdf, pypdf, pdftotext; .eml mit Python email. Schreibt fremdpruefung.md in den Belegordner."""
import hashlib, json, os, subprocess, sys, email
from email import policy

beleg = sys.argv[1]
qpdf = sys.argv[2]
out = []
ok = True

def sha(p):
    return hashlib.sha256(open(p, 'rb').read()).hexdigest()

def check(cond, text):
    global ok
    out.append(("- OK: " if cond else "- FEHLER: ") + text)
    ok = ok and cond

pdf = os.path.join(beleg, 'visitenkarte-druck.pdf')
eml = os.path.join(beleg, 'newsletter.eml')
out.append('# T-0820b Fremdprüfung')
out.append('')
out.append(f'- visitenkarte-druck.pdf SHA-256 {sha(pdf)}')
out.append(f'- newsletter.eml SHA-256 {sha(eml)}')
out.append('')
out.append('## qpdf --check')
r = subprocess.run([qpdf, '--check', pdf], capture_output=True, text=True)
out.append('```'); out.append((r.stdout + r.stderr).strip()); out.append('```')
both = r.stdout + r.stderr
check(r.returncode == 0 or (r.returncode == 3 and 'operation succeeded with warnings' in both and 'ERROR' not in both.upper().replace('ERRORS', '')),
      f'qpdf --check Rückgabe {r.returncode} (3 = Erfolg mit Warnungen; die Warnungen betreffen die Flate-Ströme von PDFsharp, wie in T-0779 belegt)')

out.append('## qpdf --json (Seitenboxen)')
r = subprocess.run([qpdf, '--json', '--json-key=pages', '--json-key=qpdf', pdf], capture_output=True, text=True)
j = json.loads(r.stdout)
objs = j['qpdf'][1]
boxes = []
for pg in j['pages']:
    val = objs['obj:' + pg['object']]['value']
    boxes.append({b: val.get(b) for b in ('/MediaBox', '/BleedBox', '/TrimBox')})
for b in boxes:
    out.append(f'- {b}')
check(len(boxes) == 2, f'{len(boxes)} Seiten mit Boxen')

out.append('## pypdf')
from pypdf import PdfReader
rd = PdfReader(pdf)
mm = lambda pt: round(float(pt) * 25.4 / 72, 2)
for i, p in enumerate(rd.pages):
    t, bl, m = p.trimbox, p.bleedbox, p.mediabox
    tw, th = mm(t.width), mm(t.height)
    bw, bh = mm(bl.width), mm(bl.height)
    out.append(f'- Seite {i+1}: TrimBox {tw}×{th} mm, BleedBox {bw}×{bh} mm, MediaBox {mm(m.width)}×{mm(m.height)} mm')
    check(abs(tw - 85) < 0.05 and abs(th - 55) < 0.05, f'Seite {i+1} TrimBox = 85×55 mm')
    check(abs(bw - 91) < 0.05 and abs(bh - 61) < 0.05, f'Seite {i+1} BleedBox = 91×61 mm (3 mm Beschnitt)')
    check(m.width > bl.width and m.height > bl.height, f'Seite {i+1} MediaBox größer als BleedBox (Platz für Schnittmarken)')

out.append('## pdftotext')
r = subprocess.run(['pdftotext', '-enc', 'UTF-8', '-layout', pdf, '-'], capture_output=True, text=True, encoding='utf-8')
txt = r.stdout.strip()
out.append('```'); out.append(txt[:800]); out.append('```')
check(r.returncode == 0 and len(txt) > 10, 'pdftotext liest Text aus dem PDF')

out.append('## Python email (policy.default)')
msg = email.message_from_bytes(open(eml, 'rb').read(), policy=policy.default)
out.append(f'- Content-Type: {msg.get_content_type()}')
out.append(f'- Subject: {msg["Subject"]}')
out.append(f'- From: {msg["From"]}')
out.append(f'- List-Unsubscribe: {msg["List-Unsubscribe"]}')
parts = [p.get_content_type() for p in msg.walk()]
out.append(f'- Teile: {parts}')
check(msg.get_content_type() == 'multipart/alternative', 'Wurzel multipart/alternative')
check('text/plain' in parts and 'text/html' in parts and 'multipart/related' in parts, 'Text, HTML und related-Teil vorhanden')
check(any(p.startswith('image/') for p in parts), 'Bild als eigener Teil')
html = msg.get_body(preferencelist=('html',)).get_content()
plain = msg.get_body(preferencelist=('plain',)).get_content()
check('role="presentation"' in html and 'width="600"' in html, 'HTML mit Tabellen und 600 px')
check('abbestellen' in plain.lower() and 'abbestellen' in html.lower(), 'Abmeldelink in Text und HTML')
cids = [p['Content-ID'] for p in msg.walk() if p['Content-ID']]
check(all(('cid:' + c.strip('<>')) in html for c in cids) and len(cids) > 0, f'Content-ID im HTML referenziert ({len(cids)})')
check(msg['List-Unsubscribe'] is not None, 'List-Unsubscribe-Kopfzeile gesetzt')

out.append('')
out.append('Ergebnis: ' + ('alle Prüfungen bestanden' if ok else 'NICHT bestanden'))
open(os.path.join(beleg, 'fremdpruefung.md'), 'w', encoding='utf-8', newline='\n').write('\n'.join(out) + '\n')
print('\n'.join(out))
sys.exit(0 if ok else 1)
