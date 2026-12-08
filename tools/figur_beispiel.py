# T-0824b: baut Assets/figuren/figur-alltag.glb aus CC0-Daten von MakeHuman (Quelle, Commit und Abruf: THIRD_PARTY.md).
# Aufruf: python -I tools/figur_beispiel.py <Datenordner> <Ziel.glb>
# Eine bekleidete Person, 1,78 m, in Metern, Y oben, Blick nach +Z, Sohlen auf 0, 53 Gelenke mit den Namen des Unreal-Mannequins.
import io, json, os, struct, sys
import numpy as np
from PIL import Image, ImageFilter

D, ZIEL = sys.argv[1], sys.argv[2]
S = os.path.join(D, 's')
HOEHE = 1.78


def obj(p):
    v, vt, f, g = [], [], [], ''
    for z in open(p, encoding='utf-8'):
        t = z.split()
        if not t: continue
        if t[0] == 'v': v.append([float(x) for x in t[1:4]])
        elif t[0] == 'vt': vt.append([float(x) for x in t[1:3]])
        elif t[0] == 'g': g = t[1] if len(t) > 1 else ''
        elif t[0] == 'f':
            e = [tuple(int(x) - 1 if x else 0 for x in (k.split('/') + ['', ''])[:2]) for k in t[1:]]
            f.append((g, e))
    return np.array(v), np.array(vt), f


V, VT, F = obj(os.path.join(D, 'base.obj'))
for t in ('caucasian-male-young.target', 'universal-male-young-averagemuscle-averageweight.target'):
    for z in open(os.path.join(D, t), encoding='utf-8'):
        p = z.split()
        if len(p) == 4 and p[0][0] != '#': V[int(p[0])] += [float(x) for x in p[1:]]

# --- Skelett: 163 Knochen auf 53 zusammenfassen ---
sk = json.load(open(os.path.join(D, 'default.mhskel'), encoding='utf-8'))
wt = json.load(open(os.path.join(D, 'default_weights.mhw'), encoding='utf-8'))['weights']


def gelenk(n): return V[sk['joints'][n]].mean(axis=0)
def kopf(b): return gelenk(sk['bones'][b]['head'])


J = [('root', None, None), ('pelvis', 'root', 'root'), ('spine_01', 'pelvis', 'spine05'), ('spine_02', 'spine_01', 'spine03'), ('spine_03', 'spine_02', 'spine02'), ('neck_01', 'spine_03', 'neck01'), ('head', 'neck_01', 'head')]
for s, m in (('l', 'L'), ('r', 'R')):
    J += [(f'clavicle_{s}', 'spine_03', f'clavicle.{m}'), (f'upperarm_{s}', f'clavicle_{s}', f'upperarm01.{m}'), (f'lowerarm_{s}', f'upperarm_{s}', f'lowerarm01.{m}'), (f'hand_{s}', f'lowerarm_{s}', f'wrist.{m}')]
    for i, n in enumerate(('thumb', 'index', 'middle', 'ring', 'pinky'), 1):
        for k in (1, 2, 3): J.append((f'{n}_0{k}_{s}', f'hand_{s}' if k == 1 else f'{n}_0{k-1}_{s}', f'finger{i}-{k}.{m}'))
    J += [(f'thigh_{s}', 'pelvis', f'upperleg01.{m}'), (f'calf_{s}', f'thigh_{s}', f'lowerleg01.{m}'), (f'foot_{s}', f'calf_{s}', f'foot.{m}'), (f'ball_{s}', f'foot_{s}', [f'toe{i}-1.{m}' for i in range(1, 6)])]
IDX = {n: i for i, (n, _, _) in enumerate(J)}


def ziel(b):
    s = b[-1].lower() if b[-2:] in ('.L', '.R') else ''
    n = b[:-2] if s else b
    if n in ('root', 'pelvis'): return [('pelvis', 1)]
    if n in ('spine05', 'spine04'): return [('spine_01', 1)]
    if n == 'spine03': return [('spine_02', 1)]
    if n in ('spine02', 'spine01', 'breast'): return [('spine_03', 1)]
    if n.startswith('neck'): return [('neck_01', 1)]
    if n == 'clavicle': return [('clavicle_' + s, 1)]
    if n == 'shoulder01': return [('clavicle_' + s, .5), ('upperarm_' + s, .5)]
    for a, z in (('upperarm', 'upperarm_'), ('lowerarm', 'lowerarm_'), ('wrist', 'hand_'), ('metacarpal', 'hand_'), ('upperleg', 'thigh_'), ('lowerleg', 'calf_'), ('foot', 'foot_'), ('toe', 'ball_')):
        if n.startswith(a): return [(z + s, 1)]
    if n.startswith('finger'): return [(('thumb', 'index', 'middle', 'ring', 'pinky')[int(n[6]) - 1] + '_0' + n[8] + '_' + s, 1)]
    return [('head', 1)]


W = np.zeros((len(V), len(J)))
for b, l in wt.items():
    for z, a in ziel(b):
        for i, w in l: W[int(i), IDX[z]] += w * a

# --- Kleidung, Haar und Augen an den Körper anpassen (Format mhclo) ---


def clo(p):
    sc, zeilen, weg, ab = {}, [], set(), None
    for z in open(p, encoding='utf-8'):
        t = z.split()
        if not t or t[0][0] == '#': continue
        if t[0] in ('x_scale', 'y_scale', 'z_scale'):
            a = 'xyz'.index(t[0][0]); sc[a] = abs(V[int(t[1])][a] - V[int(t[2])][a]) / float(t[3]); continue
        if t[0] == 'verts': ab = 'v'; continue
        if t[0] == 'delete_verts': ab = 'd'; continue
        if not (t[0][0].isdigit()): ab = None; continue
        if ab == 'v': zeilen.append(t)
        elif ab == 'd':
            i, von = 0, None
            while i < len(t):
                if t[i] == '-': weg.update(range(von, int(t[i + 1]) + 1)); i += 2
                else: von = int(t[i]); weg.add(von); i += 1
    P, G = [], []
    s = np.array([sc.get(i, 1) for i in range(3)])
    for t in zeilen:
        if len(t) == 1: P.append(V[int(t[0])]); G.append(W[int(t[0])]); continue
        i = [int(x) for x in t[:3]]; w = np.array([float(x) for x in t[3:6]]); d = np.array([float(x) for x in t[6:9]]) if len(t) >= 9 else np.zeros(3)
        P.append(w @ V[i] + d * s); G.append(np.clip(w, 0, None) @ W[i])
    return np.array(P), np.array(G), weg


TEILE, WEG = [], set()
def teil(name, ordner, datei, mat, nur_kopf=False):
    P, G, weg = clo(os.path.join(S, ordner, datei + '.mhclo')); _, vt, f = obj(os.path.join(S, ordner, datei + '.obj')); WEG.update(weg)
    if nur_kopf: G = np.zeros_like(G); G[:, IDX['head']] = 1
    TEILE.append((name, P, G, vt, [e for _, e in f], mat))


teil('Kleidung', 'clothes/male_casualsuit04', 'male_casualsuit04', 'kleidung')
teil('Schuhe', 'clothes/shoes01', 'shoes01', 'schuhe')
teil('Haare', 'hair/short02', 'short02', 'haare', True)
teil('Brauen', 'eyebrows/eyebrow001', 'eyebrow001', 'brauen', True)
teil('Wimpern', 'eyelashes/eyelashes01', 'eyelashes01', 'wimpern', True)
teil('Augen', 'eyes/high-poly', 'high-poly', 'augen', True)
TEILE.insert(0, ('Haut', V, W, VT, [e for g, e in F if g == 'body' and not any(i in WEG for i, _ in e)], 'haut'))

unten = min(P[[i for e in f for i, _ in e]][:, 1].min() for _, P, _, _, f, _ in TEILE); oben = max(P[[i for e in f for i, _ in e]][:, 1].max() for n, P, _, _, f, _ in TEILE if n == 'Haut')
M = HOEHE / (oben - unten); V0 = np.array([0, unten, 0])
print('Höhe vorher (dm)', round(oben - unten, 3), 'Maßstab', round(M, 5))
KOPF = [np.zeros(3) if q is None else ((np.mean([kopf(x) for x in q], axis=0) if isinstance(q, list) else kopf(q)) - V0) * M for _, _, q in J]

# --- Texturen ---


def hemd(b):
    """Ruhiges Hemd: kein Logo, keine orangen Streifen, gedecktes Graublau. Die Hose bleibt."""
    import numpy as np
    k = b.size[0] / 1000; q = lambda *v: tuple(int(x * k) for x in v); fleck = b.crop(q(491, 232, 625, 366)); m = Image.new('L', fleck.size, 0); m.paste(255, q(8, 8, 126, 126))
    b.paste(fleck, q(491, 99), m.filter(ImageFilter.GaussianBlur(4 * k)))
    a = np.asarray(b).astype(np.float32).copy(); h = a[:int(400 * k)]; o = np.asarray(Image.fromarray(((h[..., 0] > h[..., 2] + 12) * 255).astype('uint8')).filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(1.5)), dtype=np.float32)[..., None] / 255
    h = h * (1 - o) + np.array([30, 52, 92], np.float32) * o; g = h.mean(-1, keepdims=True); h = (g + (h - g) * 0.38) * np.array([.86, .9, .95], np.float32); a[:int(400 * k)] = h
    return Image.fromarray(np.clip(a, 0, 255).astype('uint8'))

def bild(p, kante, art='JPEG', q=86):
    b = Image.open(os.path.join(S, p)); b = b.convert('RGB' if art == 'JPEG' else 'RGBA')
    if p.endswith('casualsuit04_diffuse.png'): b = hemd(b)
    if max(b.size) > kante: b.thumbnail((kante, kante), Image.LANCZOS)
    o = io.BytesIO()
    if art == 'JPEG': b.save(o, 'JPEG', quality=q, optimize=True)
    else: b.quantize(256, Image.Quantize.FASTOCTREE).save(o, 'PNG', optimize=True)
    return ('image/jpeg' if art == 'JPEG' else 'image/png'), o.getvalue()


BILDER = [bild('skins/young_caucasian_male2/young_lightskinned_male_diffuse2.png', 1536), bild('clothes/male_casualsuit04/male_casualsuit04_diffuse.png', 1536), bild('clothes/male_casualsuit04/male_casualsuit04_normal.png', 1024),
          bild('clothes/shoes01/shoes01_diffuse.png', 768), bild('clothes/shoes01/shoes01_normal.png', 512), bild('hair/short02/short02_diffuse.png', 1024, 'PNG'), bild('eyebrows/eyebrow001/eyebrow001.png', 256, 'PNG'), bild('eyelashes/eyelashes01/eyelashes01.png', 256, 'PNG'), bild('eyes/materials/brown_eye.png', 512, 'PNG')]


def mat(n, t, rau, normal=None, alpha=None):
    m = {'name': n, 'pbrMetallicRoughness': {'baseColorTexture': {'index': t}, 'metallicFactor': 0, 'roughnessFactor': rau}}
    if normal is not None: m['normalTexture'] = {'index': normal}
    if alpha: m.update(alphaMode='MASK', alphaCutoff=alpha, doubleSided=True)
    return m


MAT = [mat('haut', 0, .52), mat('kleidung', 1, .88, 2), mat('schuhe', 3, .6, 4), mat('haare', 5, .55, None, .4), mat('brauen', 6, .7, None, .3), mat('wimpern', 7, .7, None, .3), mat('augen', 8, .12, None, .5)]
MAT[1]['doubleSided'] = True
MIX = {m['name']: i for i, m in enumerate(MAT)}

# --- GLB schreiben ---
BIN, BV, AC = bytearray(), [], []


def ablegen(b, target=None):
    while len(BIN) % 4: BIN.append(0)
    v = {'buffer': 0, 'byteOffset': len(BIN), 'byteLength': len(b)}
    if target: v['target'] = target
    BIN.extend(b); BV.append(v); return len(BV) - 1


def acc(a, ct, ty, target=None, grenzen=False):
    x = {'bufferView': ablegen(a.tobytes(), target), 'componentType': ct, 'count': len(a), 'type': ty}
    if grenzen: x['min'] = [float(v) for v in a.min(axis=0)]; x['max'] = [float(v) for v in a.max(axis=0)]
    AC.append(x); return len(AC) - 1


prims = []
for name, P, G, vt, faces, m in TEILE:
    n = np.zeros_like(P); tri = []
    for e in faces:
        for k in range(1, len(e) - 1): tri.append((e[0], e[k], e[k + 1]))
    I = np.array([[a[0] for a in t] for t in tri]); k = np.cross(P[I[:, 1]] - P[I[:, 0]], P[I[:, 2]] - P[I[:, 0]])
    for c in range(3): np.add.at(n, I[:, c], k)
    n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    ecken, ix = {}, []
    for t in tri:
        for a in t: ix.append(ecken.setdefault(a, len(ecken)))
    vi = np.array([a[0] for a in ecken]); ti = np.array([a[1] for a in ecken])
    uv = vt[ti].copy(); uv[:, 1] = 1 - uv[:, 1]
    g = G[vi]; o = np.argsort(-g, axis=1)[:, :4]; w = np.take_along_axis(g, o, axis=1); su = w.sum(axis=1, keepdims=True)
    assert (su > 0).all(), name + ': Punkt ohne Gewicht'
    w = w / su; o = np.where(w > 0, o, 0)
    att = {'POSITION': acc(((P[vi] - V0) * M).astype('<f4'), 5126, 'VEC3', 34962, True), 'NORMAL': acc(n[vi].astype('<f4'), 5126, 'VEC3', 34962), 'TEXCOORD_0': acc(uv.astype('<f4'), 5126, 'VEC2', 34962),
           'JOINTS_0': acc(o.astype('u1'), 5121, 'VEC4', 34962), 'WEIGHTS_0': acc(w.astype('<f4'), 5126, 'VEC4', 34962)}
    prims.append({'attributes': att, 'indices': acc(np.array(ix, '<u2'), 5123, 'SCALAR', 34963), 'material': MIX[m]})
    print(name, len(vi), 'Punkte', len(tri), 'Dreiecke')
inv = np.zeros((len(J), 16), '<f4')
for i, p in enumerate(KOPF): inv[i] = [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, -p[0], -p[1], -p[2], 1]
nodes = []
for i, (n, e, _) in enumerate(J):
    k = {'name': n, 'translation': [round(float(x), 6) for x in (KOPF[i] - (KOPF[IDX[e]] if e else 0))]}
    c = [IDX[a] for a, b, _ in J if b == n]
    if c: k['children'] = c
    nodes.append(k)
nodes.append({'name': 'Figur', 'mesh': 0, 'skin': 0})
ib = acc(inv, 5126, 'MAT4')
imgs = [{'mimeType': m, 'bufferView': ablegen(b)} for m, b in BILDER]
while len(BIN) % 4: BIN.append(0)
g = {'asset': {'version': '2.0', 'generator': 'Trendo tools/figur_beispiel.py', 'copyright': 'CC0 1.0 - MakeHuman (base mesh, skeleton, weights, clothes, hair, skin)'}, 'scene': 0, 'scenes': [{'nodes': [0, len(J)]}], 'nodes': nodes,
     'meshes': [{'name': 'Figur', 'primitives': prims}], 'skins': [{'name': 'Skelett', 'joints': list(range(len(J))), 'skeleton': 0, 'inverseBindMatrices': ib}], 'materials': MAT, 'textures': [{'source': i, 'sampler': 0} for i in range(len(imgs))],
     'samplers': [{'magFilter': 9729, 'minFilter': 9987, 'wrapS': 10497, 'wrapT': 10497}], 'images': imgs, 'accessors': AC, 'bufferViews': BV, 'buffers': [{'byteLength': len(BIN)}]}
js = json.dumps(g, separators=(',', ':')).encode(); js += b' ' * (-len(js) % 4)
os.makedirs(os.path.dirname(os.path.abspath(ZIEL)), exist_ok=True)
open(ZIEL, 'wb').write(struct.pack('<III', 0x46546C67, 2, 28 + len(js) + len(BIN)) + struct.pack('<II', len(js), 0x4E4F534A) + js + struct.pack('<II', len(BIN), 0x004E4942) + bytes(BIN))
print(os.path.getsize(ZIEL), 'Bytes; Bilder', [len(b) for _, b in BILDER])
for n in ('pelvis', 'neck_01', 'head', 'upperarm_l', 'lowerarm_l', 'hand_l', 'thigh_l', 'calf_l', 'foot_l', 'ball_l'): print(n, np.round(KOPF[IDX[n]], 3))
