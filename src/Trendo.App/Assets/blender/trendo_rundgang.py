# Trendo OS – Foto und Kamerafahrt im Architektur-Rundgang (T-0824b). Aufruf: blender -b --factory-startup --python-expr <geprüft> -- szene.json
# Szene: haus (GLB aus RundgangAusgabe, Meter), items (Möbel für trendo_moebel), sonne {hoehe, richtung}, nord, lampen, kameras, w, h, samples und out (PNG) oder ordner (Bildfolge bild00000.jpg).
# Wände, Türen, Fenster und Böden sind dieselben wie in der Ansicht. Hier kommen Oberflächen, Himmel, Sonne, Garten und Cycles dazu. Eigene Arbeit, keine fremden Dateien.
import bpy, sys, os, json, math
import numpy as np
from mathutils import Vector
import trendo_moebel as tm

def fail(msg):
    print('TRENDO_FEHLER', msg); sys.stdout.flush(); sys.exit(2)
def step(v):
    print('TRENDO_FORTSCHRITT', round(v, 4)); sys.stdout.flush()
try:
    S = json.load(open(sys.argv[sys.argv.index('--') + 1], encoding='utf-8'))
except Exception as e:
    fail(f'Szene nicht lesbar: {e}')
bpy.ops.wm.read_homefile(use_empty=True)
sc = bpy.context.scene; col = sc.collection
sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0; sc.render.engine = 'CYCLES'

def device():
    pr = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA', 'HIP', 'METAL', 'ONEAPI'):
        try:
            pr.compute_device_type = t; pr.get_devices()
            if any(d.type == t for d in pr.devices):
                for d in pr.devices: d.use = d.type == t
                sc.cycles.device = 'GPU'; return t
        except Exception: pass
    sc.cycles.device = 'CPU'; return 'CPU'
DEV = device()

# ---------------------------------------------------------------- Oberflächen
def neu(name):
    m = bpy.data.materials.new(name); m.use_nodes = True; return m, m.node_tree, tm._bsdf(m)
def kante(nt, b, radius, hoehe=None, staerke=0.1, weite=0.0006):
    """Weiche Kante im Licht (echte Kanten sind nie scharf), dazu auf Wunsch feine Struktur."""
    bv = nt.nodes.new('ShaderNodeBevel'); bv.samples = 4; bv.inputs['Radius'].default_value = radius; n = bv.outputs['Normal']
    if hoehe:
        bu = nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = staerke; bu.inputs['Distance'].default_value = weite; nt.links.new(hoehe, bu.inputs['Height']); nt.links.new(n, bu.inputs['Normal']); n = bu.outputs['Normal']
    nt.links.new(n, b.inputs['Normal'])
def rausch(nt, skala, detail=4):
    tc = nt.nodes.new('ShaderNodeTexCoord'); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = skala; n.inputs['Detail'].default_value = detail; nt.links.new(tc.outputs['Object'], n.inputs['Vector']); return n.outputs['Fac']
def bereich(nt, wert, a, b):
    r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = .3; r.inputs['From Max'].default_value = .7; r.inputs['To Min'].default_value = a; r.inputs['To Max'].default_value = b; nt.links.new(wert, r.inputs['Value']); return r.outputs['Result']
def wandfarbe(name, rgb):
    """Dispersionsfarbe auf Putz: matt, leicht wolkig (Rollspuren), feine Körnung."""
    m, nt, b = neu(name); h = nt.nodes.new('ShaderNodeHueSaturation'); h.inputs['Color'].default_value = (*rgb, 1); nt.links.new(bereich(nt, rausch(nt, 1.7, 6), .965, 1.03), h.inputs['Value']); nt.links.new(h.outputs['Color'], b.inputs['Base Color'])
    tm._set(b, **{'Specular IOR Level': .3}); nt.links.new(bereich(nt, rausch(nt, 6), .84, .95), b.inputs['Roughness']); kante(nt, b, .003, rausch(nt, 260, 5), .22, .0007); return m
def lack(name, rgb, rau=.32, metall=0.0):
    m, nt, b = neu(name); tm._set(b, **{'Base Color': (*rgb, 1), 'Metallic': metall}); nt.links.new(bereich(nt, rausch(nt, 14, 6), rau - .05, rau + .07), b.inputs['Roughness']); kante(nt, b, .002, rausch(nt, 90, 2), .06, .0004); return m
def glas():
    """Floatglas: spiegelt, lässt Sonne und Himmelslicht als Schattenstrahl durch (sonst bleibt der Raum dunkel)."""
    m, nt, b = neu('glas'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); tr = nt.nodes.new('ShaderNodeBsdfTransparent'); tr.inputs['Color'].default_value = (.9, .935, .92, 1); gl = nt.nodes.new('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value = 0
    fr = nt.nodes.new('ShaderNodeFresnel'); fr.inputs['IOR'].default_value = 1.52; dop = nt.nodes.new('ShaderNodeMath'); dop.operation = 'MULTIPLY'; dop.inputs[1].default_value = 1.8; nt.links.new(fr.outputs['Fac'], dop.inputs[0]); lp = nt.nodes.new('ShaderNodeLightPath'); nur = nt.nodes.new('ShaderNodeMath'); nur.operation = 'MULTIPLY'; nur.use_clamp = True
    kam = nt.nodes.new('ShaderNodeMath'); kam.operation = 'MAXIMUM'; nt.links.new(lp.outputs['Is Camera Ray'], kam.inputs[0]); nt.links.new(lp.outputs['Is Glossy Ray'], kam.inputs[1]); nt.links.new(dop.outputs[0], nur.inputs[0]); nt.links.new(kam.outputs[0], nur.inputs[1]); mx = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(nur.outputs[0], mx.inputs['Fac']); nt.links.new(tr.outputs[0], mx.inputs[1]); nt.links.new(gl.outputs[0], mx.inputs[2]); nt.links.new(mx.outputs[0], out.inputs['Surface']); return m
def gardine():
    """Dünner Leinenstoff: streut Licht nach innen, lässt einen Teil ungestört durch, sichtbare Fäden."""
    m, nt, b = neu('gardine'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'); df = nt.nodes.new('ShaderNodeBsdfDiffuse'); df.inputs['Color'].default_value = (.80, .77, .71, 1); tl = nt.nodes.new('ShaderNodeBsdfTranslucent'); tl.inputs['Color'].default_value = (.82, .79, .72, 1); a = nt.nodes.new('ShaderNodeMixShader'); a.inputs['Fac'].default_value = .55; nt.links.new(df.outputs[0], a.inputs[1]); nt.links.new(tl.outputs[0], a.inputs[2])
    tr = nt.nodes.new('ShaderNodeBsdfTransparent'); tc = nt.nodes.new('ShaderNodeTexCoord'); mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (260, 260, 3); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 1; nt.links.new(tc.outputs['Object'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], n.inputs['Vector']); x = nt.nodes.new('ShaderNodeMixShader'); nt.links.new(bereich(nt, n.outputs['Fac'], .66, .9), x.inputs['Fac']); nt.links.new(tr.outputs[0], x.inputs[1]); nt.links.new(a.outputs[0], x.inputs[2]); nt.links.new(x.outputs[0], out.inputs['Surface']); return m
def leuchte(an):
    m, nt, b = neu('leuchte:an' if an else 'leuchte:aus'); tm._set(b, **{'Base Color': (.82, .81, .78, 1), 'Roughness': .35})
    if an: tm._set(b, **{'Emission Color': (1, .72, .42, 1), 'Emission Strength': 22.0})
    return m
def tapete():
    m, nt, b = neu('wand:tapete'); tc = nt.nodes.new('ShaderNodeTexCoord'); wv = nt.nodes.new('ShaderNodeTexWave'); wv.bands_direction = 'X'; wv.inputs['Scale'].default_value = 2; r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .45; r.color_ramp.elements[1].position = .55; r.color_ramp.elements[0].color = (.56, .52, .43, 1); r.color_ramp.elements[1].color = (.63, .59, .50, 1)
    nt.links.new(tc.outputs['UV'], wv.inputs['Vector']); nt.links.new(wv.outputs['Fac'], r.inputs['Fac']); nt.links.new(r.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .75; kante(nt, b, .003, rausch(nt, 700, 5), .15, .0003); return m
def linear(hexa):
    v = [int(hexa[i:i + 2], 16) / 255 for i in (1, 3, 5)]; return tuple(x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4 for x in v)
def stoff(n):
    if n.startswith('farbe:'): return wandfarbe(n, linear(n[6:]))
    return {'decke': lambda: wandfarbe(n, (.83, .83, .81)), 'leibung': lambda: wandfarbe(n, (.79, .785, .76)), 'fassade': lambda: wandfarbe(n, (.64, .61, .54)), 'dach': lambda: wandfarbe(n, (.2, .19, .18)), 'glas': glas, 'gardine': gardine, 'wand:tapete': tapete, 'leuchte:an': lambda: leuchte(True), 'leuchte:aus': lambda: leuchte(False),
            'leuchte:rand': lambda: lack(n, (.8, .79, .77), .4), 'rahmen': lambda: lack(n, (.80, .80, .78), .3), 'leiste': lambda: lack(n, (.79, .79, .77), .35), 'tuer': lambda: lack(n, (.78, .775, .75), .34), 'bank': lambda: lack(n, (.52, .51, .48), .28), 'schwelle': lambda: lack(n, (.3, .27, .24), .5), 'griff': lambda: lack(n, (.62, .61, .6), .3, 1.0), 'stab': lambda: lack(n, (.5, .49, .48), .35, 1.0)}.get(n, lambda: None)()

vor = set(bpy.data.objects); fenster = [w for m in bpy.data.window_managers for w in m.windows]
try:
    with bpy.context.temp_override(**({'window': fenster[0]} if fenster else {})): bpy.ops.import_scene.gltf(filepath=S['haus'])
except RuntimeError as e: fail(f'Haus nicht lesbar: {e}')
haus = [o for o in bpy.data.objects if o not in vor and o.type == 'MESH']; step(.05)
if not haus: fail('Das Haus ist leer.')
fertig = {}
for o in haus:
    for s in o.material_slots:
        n = s.material.name.split('.')[0] if s.material else ''
        if n not in fertig: fertig[n] = tm.wood('Handlauf', (.30, .18, .08), (.40, .25, .12), .4, .1) if n == 'holz' else stoff(n)
        if fertig[n]: s.material = fertig[n]
        if n == 'gardine': o.visible_glossy = False   # sonst steht ein zweiter Vorhang als Spiegelbild im Garten
        elif n.startswith('boden:') and s.material:   # Belag mit Karten aus „Materialien & Texturen“, dazu Laufspuren in der Rauheit
            nt = s.material.node_tree; b = tm._bsdf(s.material); l = b.inputs['Roughness'].links
            if l and not nt.get('trendo'):
                q = l[0].from_socket; a = nt.nodes.new('ShaderNodeMath'); a.operation = 'MULTIPLY'; a.use_clamp = True; nt.links.new(q, a.inputs[0]); nt.links.new(bereich(nt, rausch(nt, 2.3, 7), .86, 1.12), a.inputs[1]); nt.links.new(a.outputs[0], b.inputs['Roughness']); nt['trendo'] = 1

# ---------------------------------------------------------------- Möbel
tm.QUALITY = 'render'; mats = tm.M(); liste = S.get('items', [])
for i, it in enumerate(liste):
    try:
        root = tm.build(it['type'], it['w'], it['d'], it['h'], mats); root.location = (it['x'], it['y'], it['z']); root.rotation_euler = (0, 0, math.radians(it['rot']))
        if it.get('mirror'): root.scale = (-root.scale[0], root.scale[1], root.scale[2])
    except Exception as e: print('TRENDO_HINWEIS Möbel übersprungen:', it.get('type'), e)
    step(.05 + .12 * (i + 1) / len(liste))

def maserung(m, achse):
    """Holz mit Faser längs zum Bauteil, jedes Brett mit eigenem Ausschnitt."""
    q = m.copy(); nt = q.node_tree; mp = next(n for n in nt.nodes if n.type == 'MAPPING'); wv = next(n for n in nt.nodes if n.type == 'TEX_WAVE'); nz = next(n for n in nt.nodes if n.type == 'TEX_NOISE'); s = [26.0, 26.0, 26.0]; s[achse] = 1.1; mp.inputs['Scale'].default_value = s; nz.inputs['Scale'].default_value = 9
    oi = nt.nodes.new('ShaderNodeObjectInfo'); v = nt.nodes.new('ShaderNodeVectorMath'); v.operation = 'SCALE'; v.inputs[0].default_value = (37, 53, 71); nt.links.new(oi.outputs['Random'], v.inputs['Scale']); nt.links.new(v.outputs['Vector'], mp.inputs['Location'])
    f = nt.nodes.new('ShaderNodeTexNoise'); f.inputs['Scale'].default_value = 1.3; f.inputs['Detail'].default_value = 7; f.inputs['Distortion'].default_value = .5; nt.links.new(mp.outputs['Vector'], f.inputs['Vector'])
    for l in list(wv.outputs['Fac'].links): nt.links.new(bereich(nt, f.outputs['Fac'], 0, 1), l.to_socket)
    return q
def gewebe(m):
    """Möbelstoff: Garn in zwei Richtungen und weiche Falten, sonst wirkt Polster wie Kunststoff."""
    nt = m.node_tree; b = tm._bsdf(m); b.inputs['Sheen Weight'].default_value = .25; b.inputs['Specular IOR Level'].default_value = .2; alt = b.inputs['Normal'].links[0].from_node; alt.inputs['Strength'].default_value = .5; alt.inputs['Distance'].default_value = .0008; alt.inputs['Height'].links[0].from_node.inputs['Scale'].default_value = 420
    f = nt.nodes.new('ShaderNodeBump'); f.inputs['Strength'].default_value = .35; f.inputs['Distance'].default_value = .012; nt.links.new(rausch(nt, 5.5, 3), f.inputs['Height']); nt.links.new(f.outputs['Normal'], alt.inputs['Normal'])
    h = next(n for n in nt.nodes if n.type == 'HUE_SAT'); g = nt.nodes.new('ShaderNodeHueSaturation'); nt.links.new(h.outputs['Color'], g.inputs['Color']); nt.links.new(bereich(nt, rausch(nt, 330, 2), .62, 1.38), g.inputs['Value']); nt.links.new(g.outputs['Color'], b.inputs['Base Color'])
def buecher():
    m, nt, b = neu('Buchleinen'); oi = nt.nodes.new('ShaderNodeObjectInfo'); r = nt.nodes.new('ShaderNodeValToRGB'); e = r.color_ramp; e.interpolation = 'CONSTANT'; F = [(.42, .39, .33), (.11, .13, .15), (.55, .52, .46), (.17, .07, .05), (.30, .28, .25), (.09, .12, .10), (.62, .60, .56), (.24, .17, .10), (.13, .17, .22)]
    for i, f in enumerate(F):
        x = e.elements[i] if i < 2 else e.elements.new(i / len(F)); x.position = i / len(F); x.color = (*f, 1)
    nt.links.new(oi.outputs['Random'], r.inputs['Fac']); nt.links.new(r.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .62; kante(nt, b, .0015, rausch(nt, 900, 2), .2, .0003); return m
bpy.context.view_layer.update(); holz = {k: {} for k in (mats['eiche'], mats['eiche_stab'], mats['buche'], mats['nuss'])}; buch = None
for k in ('stoff_grau', 'stoff_blau', 'stoff_beige', 'decke', 'teppich'): gewebe(mats[k])
for o in bpy.data.objects:
    if o.type != 'MESH' or o in haus or not o.material_slots: continue
    m = o.material_slots[0].material
    if m in holz:
        a = max(range(3), key=lambda i: o.dimensions[i]); holz[m].setdefault(a, None); holz[m][a] = holz[m][a] or maserung(m, a); o.material_slots[0].link = 'OBJECT'; o.material_slots[0].material = holz[m][a]
    elif m and m.name.startswith('Buch') and m.name[4:5].isdigit(): buch = buch or buecher(); o.material_slots[0].material = buch

def kissen(o, dicke):
    """Gefülltes Kissen: in der Mitte dick, zu den Nähten hin flach, Ecken leicht eingezogen."""
    e = [i for i in range(3) if i != dicke]; g = [max(abs(v.co[i]) for v in o.data.vertices) for i in range(3)]
    for m in list(o.modifiers):
        if m.type == 'BEVEL': o.modifiers.remove(m)
    for v in o.data.vertices:
        a, b = (abs(v.co[i]) / g[i] for i in e); f = max(0, (1 - a ** 2.6) * (1 - b ** 2.6)) ** .5; v.co[dicke] = math.copysign(g[dicke] * (.07 + 1.12 * f), v.co[dicke])
        v.co[e[0]] *= 1 - .05 * (1 - b * b) * a; v.co[e[1]] *= 1 - .05 * (1 - a * a) * b
for o in list(bpy.data.objects):
    if o.type == 'MESH' and o not in haus and o.name.startswith(('Zierkissen', 'Kissen')): kissen(o, 1 if o.name.startswith('Zier') else 2)

# ---------------------------------------------------------------- Garten: Rasen mit Halmen nah am Haus, Hecke
bpy.context.view_layer.update(); ecken = np.array([o.matrix_world @ Vector(c) for o in haus for c in o.bound_box]); lo, hi = ecken.min(0), ecken.max(0); zu = S.get('gelaende', 0.0); rng = np.random.default_rng(824)
def flaechen(name, v, mat):
    me = bpy.data.meshes.new(name); n = len(v) // 4; me.vertices.add(len(v)); me.vertices.foreach_set('co', v.astype(np.float32).ravel()); me.loops.add(n * 4); me.loops.foreach_set('vertex_index', np.arange(n * 4)); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(n) * 4); me.update(calc_edges=True); me.materials.append(mat); o = bpy.data.objects.new(name, me); col.objects.link(o); return o
def blatt(name, a, b, rau=.5):
    m, nt, p = neu(name); g = nt.nodes.new('ShaderNodeNewGeometry'); r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*a, 1); r.color_ramp.elements[1].color = (*b, 1); nt.links.new(g.outputs['Random Per Island'], r.inputs['Fac']); nt.links.new(r.outputs['Color'], p.inputs['Base Color']); tm._set(p, **{'Roughness': rau, 'Specular IOR Level': .3}); return m
erde, nt, b = neu('Rasen'); r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (.028, .042, .012, 1); r.color_ramp.elements[1].color = (.075, .098, .028, 1); nt.links.new(bereich(nt, rausch(nt, 1.1, 12), 0, 1), r.inputs['Fac']); nt.links.new(r.outputs['Color'], b.inputs['Base Color']); tm._set(b, **{'Roughness': 1.0, 'Specular IOR Level': .1})
flaechen('Rasen', np.array([(lo[0] - 80, lo[1] - 80, zu), (hi[0] + 80, lo[1] - 80, zu), (hi[0] + 80, hi[1] + 80, zu), (lo[0] - 80, hi[1] + 80, zu)]), erde)
n = 420000; p = np.column_stack([rng.uniform(lo[0] - 9, hi[0] + 9, n), rng.uniform(lo[1] - 9, hi[1] + 9, n)]); p = p[(p[:, 0] < lo[0] - .05) | (p[:, 0] > hi[0] + .05) | (p[:, 1] < lo[1] - .05) | (p[:, 1] > hi[1] + .05)]; n = len(p); w = rng.uniform(0, 2 * math.pi, n); br = rng.uniform(.002, .0045, n); h = rng.uniform(.03, .075, n); ne = rng.normal(0, .02, (n, 2)); q = np.column_stack([np.cos(w) * br, np.sin(w) * br]); z = np.full(n, zu)
flaechen('Halme', np.stack([np.column_stack([p - q, z]), np.column_stack([p + q, z]), np.column_stack([p + q * .25 + ne, z + h]), np.column_stack([p - q * .25 + ne, z + h])], 1).reshape(-1, 3), blatt('Halm', (.035, .07, .014), (.12, .16, .045)))
for it in liste:   # Teppichflor
    if it['type'] != 'teppich': continue
    n = int(min(260000, 90000 * it['w'] * it['d'])); a = math.radians(it['rot']); R = np.array([[math.cos(a), math.sin(a)], [-math.sin(a), math.cos(a)]]); p = np.column_stack([rng.uniform(-.5, .5, n) * (it['w'] - .01), rng.uniform(-.5, .5, n) * (it['d'] - .01)]) @ R + [it['x'], it['y']]; w = rng.uniform(0, 2 * math.pi, n); q = np.column_stack([np.cos(w), np.sin(w)]) * .0016; ne = rng.normal(0, .009, (n, 2)); z = np.full(n, it['z'] + .009); h = rng.uniform(.008, .014, n)
    flaechen('Flor', np.stack([np.column_stack([p - q, z]), np.column_stack([p + q, z]), np.column_stack([p + q * .7 + ne, z + h]), np.column_stack([p - q * .7 + ne, z + h])], 1).reshape(-1, 3), blatt('Wolle', (.36, .335, .29), (.60, .565, .50), .95))
A = [(lo[0] - 9, lo[1] - 9), (hi[0] + 9, lo[1] - 9), (hi[0] + 9, hi[1] + 9), (lo[0] - 9, hi[1] + 9)]; teile = []
for i in range(4):
    a, c = np.array(A[i]), np.array(A[(i + 1) % 4]); L = np.linalg.norm(c - a); u = (c - a) / L; v = np.array([-u[1], u[0]]); n = int(L * 5200); t = rng.uniform(0, L, n); s = rng.choice([-1, 1], n) * .34 + rng.normal(0, .05, n); z = rng.uniform(0, 1.85, n) + .07 * np.sin(t * 3.1) + .05 * np.sin(t * 7.7 + 1); k = rng.random(n) < .2; s[k] = rng.uniform(-.34, .34, k.sum()); z[k] = 1.85 + rng.normal(0, .05, k.sum()); m = np.column_stack([a + np.outer(t, u) + np.outer(s + .06 * np.sin(t * 2.3 + z * 4), v), zu + z]); x = rng.normal(size=(n, 3)); x /= np.linalg.norm(x, axis=1)[:, None]; y = np.cross(x, rng.normal(size=(n, 3))); y /= np.linalg.norm(y, axis=1)[:, None]; g = rng.uniform(.016, .032, n)[:, None]
    teile.append(np.stack([m - x * g, m - y * g * .5, m + x * g, m + y * g * .5], 1).reshape(-1, 3))
    tm.box('Heckenkern', *((a + c) / 2), zu, L if abs(u[0]) > .5 else .5, L if abs(u[1]) > .5 else .5, 1.8, tm.solid('Heckenkern', (.012, .016, .008), 1.0), bevel=0)
flaechen('Hecke', np.concatenate(teile), blatt('Heckenblatt', (.018, .04, .010), (.06, .10, .025), .4)); step(.2)

# ---------------------------------------------------------------- Himmel, Sonne, Lampen
hoch = float(S['sonne']['hoehe']); EL = math.radians(max(.3, hoch)); az = math.radians(90 - S['sonne']['richtung'] - S.get('nord', 0)); faktor = 1.0 if hoch >= .3 else 10 ** (3.4 * max(-8.0, hoch - .3) / 8)
wo = bpy.data.worlds.new('Himmel'); wo.use_nodes = True; sc.world = wo; nt = wo.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); sky = nt.nodes.new('ShaderNodeTexSky')
try: sky.sky_type = 'MULTIPLE_SCATTERING'
except TypeError: sky.sky_type = 'NISHITA'
sky.sun_elevation = EL; sky.sun_rotation = (math.pi / 2 - az) % (2 * math.pi); sky.altitude = 200; sky.sun_disc = False; bg.inputs['Strength'].default_value = faktor; nt.links.new(sky.outputs['Color'], bg.inputs['Color'])
def lesen(szene, pfad):
    szene.render.image_settings.file_format = 'OPEN_EXR'; szene.render.filepath = pfad; bpy.ops.render.render(write_still=True, scene=szene.name); im = bpy.data.images.load(pfad, check_existing=False); px = np.array(im.pixels[:]).reshape(-1, 4)[:, :3]; bpy.data.images.remove(im); return px
def sonnenstaerke():
    """Sonnenscheibe des Himmels auf weißer Fläche messen, daraus Stärke und Farbe der Sonnenlampe."""
    t = bpy.data.scenes.new('Messung'); t.render.engine = 'CYCLES'; t.cycles.device = sc.cycles.device; t.cycles.samples = 64; t.cycles.use_denoising = False; t.render.resolution_x = t.render.resolution_y = 16; m, _, b = neu('weiss'); tm._set(b, **{'Base Color': (1, 1, 1, 1), 'Roughness': 1.0, 'Specular IOR Level': 0.0}); me = bpy.data.meshes.new('m'); me.from_pydata([(-50, -50, 0), (50, -50, 0), (50, 50, 0), (-50, 50, 0)], [], [(0, 1, 2, 3)]); me.materials.append(m); t.collection.objects.link(bpy.data.objects.new('m', me))
    c = bpy.data.cameras.new('m'); c.type = 'ORTHO'; c.ortho_scale = 1; k = bpy.data.objects.new('mk', c); k.location = (0, 0, 5); t.collection.objects.link(k); t.camera = k; w = bpy.data.worlds.new('m'); w.use_nodes = True; t.world = w; s = w.node_tree.nodes.new('ShaderNodeTexSky'); s.sky_type = sky.sky_type; s.sun_elevation = EL; s.altitude = 200; w.node_tree.links.new(s.outputs['Color'], next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND').inputs['Color'])
    p = os.path.join(bpy.app.tempdir, 'sonne.exr'); s.sun_disc = True; a = lesen(t, p).mean(0); s.sun_disc = False; d = np.maximum(a - lesen(t, p).mean(0), 0) * math.pi / math.sin(EL); bpy.data.scenes.remove(t); return d
if hoch > -.5:
    l = bpy.data.lights.new('Sonne', 'SUN'); l.angle = math.radians(.53); d = sonnenstaerke(); l.energy = max(1e-3, float(d.max())); l.color = [float(x) for x in d / max(1e-6, d.max())]; o = bpy.data.objects.new('Sonne', l); col.objects.link(o); o.rotation_euler = Vector((math.cos(EL) * math.cos(az), math.cos(EL) * math.sin(az), math.sin(EL))).to_track_quat('Z', 'Y').to_euler()
for q in S.get('lampen', []):
    l = bpy.data.lights.new('Deckenleuchte', 'AREA'); l.shape = 'DISK'; l.size = .32; l.energy = 36 * math.sqrt(max(4, q['flaeche']) / 12); l.color = (1, .72, .42); l.spread = math.pi; o = bpy.data.objects.new('Deckenleuchte', l); o.location = (q['x'], q['y'], q['z'] - .085); o.visible_camera = False; col.objects.link(o)
    l = bpy.data.lights.new('Deckenschein', 'POINT'); l.shadow_soft_size = .1; l.energy = 4; l.color = (1, .72, .42); o = bpy.data.objects.new('Deckenschein', l); o.location = (q['x'], q['y'], q['z'] - .22); o.visible_camera = False; col.objects.link(o)
step(.24)

# ---------------------------------------------------------------- Kamera, Belichtung, Rechnen
c = bpy.data.cameras.new('Kamera'); k = bpy.data.objects.new('Kamera', c); col.objects.link(k); sc.camera = k; c.sensor_fit = 'VERTICAL'; c.sensor_height = 24; c.lens = 12 / math.tan(S.get('winkel', 1.0) / 2); c.clip_start = .03; c.clip_end = 400; K = S['kameras']
def stelle(q):
    """Wie ein Architekturobjektiv: Kamera waagerecht, die Neigung kommt aus der Verschiebung. So bleiben Wände senkrecht."""
    d = Vector([q[i + 3] - q[i] for i in range(3)]); eben = math.hypot(d.x, d.y); flach = eben > abs(d.z) * 3; c.shift_y = d.z / eben * c.lens / 24 if flach else 0
    k.location = q[:3]; k.rotation_euler = (Vector((d.x, d.y, 0)) if flach else d).to_track_quat('-Z', 'Y').to_euler()
cy = sc.cycles; cy.use_adaptive_sampling = True; cy.adaptive_threshold = .008 if S.get('out') else .03; cy.max_bounces = 14; cy.diffuse_bounces = 8; cy.glossy_bounces = 6; cy.transmission_bounces = 8; cy.transparent_max_bounces = 16; cy.caustics_reflective = False; cy.caustics_refractive = False; cy.sample_clamp_indirect = 10; cy.blur_glossy = .5; cy.use_denoising = True; sc.render.use_persistent_data = True
try: cy.denoiser = 'OPENIMAGEDENOISE'; cy.denoising_use_gpu = True
except (TypeError, AttributeError): pass
for a, v in (('view_transform', 'AgX'), ('look', 'AgX - Medium High Contrast')):
    try: setattr(sc.view_settings, a, v)
    except TypeError: pass
sc.render.use_stamp = False
for a in ('date', 'time', 'frame', 'camera', 'scene', 'filename', 'render_time', 'memory', 'hostname'):
    if hasattr(sc.render, 'use_stamp_' + a): setattr(sc.render, 'use_stamp_' + a, False)   # keine Pfade oder Rechnernamen im PNG
W, H = int(S.get('w', 1920)), int(S.get('h', 1080)); sc.render.resolution_x = W; sc.render.resolution_y = H
stich = []
def weissabgleich(px):
    """Wie der Automatikmodus einer Kamera: gleicht den Farbstich knapp zur Hälfte aus, warmes Licht bleibt warm."""
    m = px[(px.max(1) < np.quantile(px.max(1), .88))].mean(0); m = m / max(1e-9, m @ np.array([.2126, .7152, .0722])); return np.clip(m, .4, 2.2) ** .42
def belichtung():
    """Wie eine Kamera: kleine Probe, mittlere Helligkeit ohne die hellsten Stellen (Fenster) auf Mittelgrau."""
    sc.render.resolution_percentage = max(5, int(24000 / W)); cy.samples = 48; roh = lesen(sc, os.path.join(bpy.app.tempdir, 'mess.exr')); stich.append(weissabgleich(roh)); px = np.sort(roh @ np.array([.2126, .7152, .0722])); px = px[int(len(px) * .03):int(len(px) * .88)]
    return max(-14, min(14, math.log2((.25 if hoch > 0 else .19) / math.exp(np.log(np.maximum(px, 1e-7)).mean()))))
def abgleich(m):
    v = sc.view_settings
    if not hasattr(v, 'curve_mapping'): return
    v.use_curve_mapping = True; v.curve_mapping.white_level = [float(x) for x in m / m.max()]; v.curve_mapping.update()
def rechnen(pfad):
    sc.render.resolution_percentage = 100; cy.samples = int(S.get('samples', 512)); sc.render.image_settings.file_format = 'JPEG' if pfad.endswith('.jpg') else 'PNG'; sc.render.image_settings.quality = 96; sc.render.image_settings.color_mode = 'RGB'; sc.render.image_settings.color_depth = '8'; sc.render.filepath = pfad; bpy.ops.render.render(write_still=True)
    if not os.path.exists(pfad): fail('Blender hat kein Bild geschrieben.')
if S.get('out'):
    stelle(K[0]); e = belichtung(); abgleich(stich[0]); sc.view_settings.exposure = e - math.log2(float(stich[0].max())); step(.35); print('TRENDO_PHASE final'); sys.stdout.flush(); rechnen(S['out'])
else:
    st = list(range(0, len(K), max(1, int(S.get('messen', 24))))); st += [len(K) - 1] if st[-1] != len(K) - 1 else []; ev = []
    for i, f in enumerate(st): stelle(K[f]); ev.append(belichtung()); step(.24 + .06 * (i + 1) / len(st))
    ev = [sum(ev[max(0, i - 1):i + 2]) / len(ev[max(0, i - 1):i + 2]) for i in range(len(ev))]
    m = np.mean(stich, 0); abgleich(m)
    for i, q in enumerate(K): stelle(q); cy.seed = i; sc.view_settings.exposure = float(np.interp(i, st, ev)) - math.log2(float(m.max())); rechnen(os.path.join(S['ordner'], f'bild{i:05d}.jpg')); step(.3 + .7 * (i + 1) / len(K))
print('TRENDO_GERAET', DEV); print('TRENDO_OK'); sys.stdout.flush()
