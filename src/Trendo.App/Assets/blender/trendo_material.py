# Trendo OS – fotoreale Ansicht eines Materials (T-0824b). Aufruf: blender -b --factory-startup --python-expr <geprüft> -- szene.json
# Szene: karten {farbe, normal, rauheit, metall, hoehe, ao}, cm (Kachel), relief (mm), form (wand, boden, kugel, platte, modell), modell, modellCm,
# w, h, samples, out (PNG) und/oder blend (.blend mit gepackten Karten). Maße in Metern, Cycles, echte Verschiebung aus der Höhenkarte. Eigene Arbeit, keine fremden Assets.
import bpy, bmesh, sys, os, json, math, random
import numpy as np
from mathutils import Vector, Matrix, noise

def fail(msg):
    print('TRENDO_FEHLER', msg); sys.stdout.flush(); sys.exit(2)
def step(v):
    print('TRENDO_FORTSCHRITT', round(v, 3)); sys.stdout.flush()
try:
    S = json.load(open(sys.argv[sys.argv.index('--') + 1], encoding='utf-8'))
except Exception as e:
    fail(f'Szene nicht lesbar: {e}')

bpy.ops.wm.read_homefile(use_empty=True)
sc = bpy.context.scene; col = sc.collection
sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0; sc.render.engine = 'CYCLES'
K = S['cm'] / 100.0; RELIEF = S.get('relief', 0) / 1000.0; FORM = S.get('form', 'wand'); STOFF = S.get('stoff', False)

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

# ---------------------------------------------------------------- Das Material aus den Karten
def image(role, color):
    im = bpy.data.images.load(S['karten'][role], check_existing=False); im.name = role
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    return im

def kartenmaterial(box=False, relief=True):
    m = bpy.data.materials.new(S.get('name', 'Material')); m.use_nodes = True; nt = m.node_tree; N = nt.nodes; L = nt.links
    b = next(n for n in N if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in N if n.type == 'OUTPUT_MATERIAL')
    tc = N.new('ShaderNodeTexCoord'); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / K,) * 3 if box else (1, 1, 1)
    L.new(tc.outputs['Object' if box else 'UV'], mp.inputs['Vector'])
    def tex(role, color):
        t = N.new('ShaderNodeTexImage'); t.image = image(role, color); t.interpolation = 'Cubic' if role == 'hoehe' else 'Linear'
        if box: t.projection = 'BOX'; t.projection_blend = 0.2
        L.new(mp.outputs['Vector'], t.inputs['Vector']); return t
    L.new(tex('farbe', True).outputs['Color'], b.inputs['Base Color'])
    L.new(tex('rauheit', False).outputs['Color'], b.inputs['Roughness']); L.new(tex('metall', False).outputs['Color'], b.inputs['Metallic'])
    if box or not relief:   # Normalenkarte braucht UV; bei Projektion von drei Seiten kommt das Feinrelief aus der Höhe
        if box:
            bu = N.new('ShaderNodeBump'); bu.inputs['Distance'].default_value = max(1e-5, RELIEF); L.new(tex('hoehe', False).outputs['Color'], bu.inputs['Height']); L.new(bu.outputs['Normal'], b.inputs['Normal'])
        else:
            nm = N.new('ShaderNodeNormalMap'); L.new(tex('normal', False).outputs['Color'], nm.inputs['Color']); L.new(nm.outputs['Normal'], b.inputs['Normal'])
    else:
        di = N.new('ShaderNodeDisplacement'); di.inputs['Scale'].default_value = RELIEF; di.inputs['Midlevel'].default_value = 1.0
        L.new(tex('hoehe', False).outputs['Color'], di.inputs['Height']); L.new(di.outputs['Displacement'], out.inputs['Displacement'])
        m.displacement_method = 'BOTH'
    if STOFF: b.inputs['Sheen Weight'].default_value = 0.25; b.inputs['Sheen Roughness'].default_value = 0.4
    return m

def simple(name, rgb, rough, noise=0.0, scale=8.0, bump=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = (*rgb, 1); b.inputs['Roughness'].default_value = rough
    if noise > 0 or bump > 0:
        tc = nt.nodes.new('ShaderNodeTexCoord'); nz = nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = scale; nz.inputs['Detail'].default_value = 12; nz.inputs['Roughness'].default_value = 0.65
        nt.links.new(tc.outputs['Object'], nz.inputs['Vector'])
        r = nt.nodes.new('ShaderNodeMapRange'); r.inputs['From Min'].default_value = 0.3; r.inputs['From Max'].default_value = 0.7; r.inputs['To Min'].default_value = 1 - noise; r.inputs['To Max'].default_value = 1 + noise
        h = nt.nodes.new('ShaderNodeHueSaturation'); h.inputs['Color'].default_value = (*rgb, 1); nt.links.new(nz.outputs['Fac'], r.inputs['Value']); nt.links.new(r.outputs['Result'], h.inputs['Value']); nt.links.new(h.outputs['Color'], b.inputs['Base Color'])
        rr = nt.nodes.new('ShaderNodeMapRange'); rr.inputs['To Min'].default_value = max(0.05, rough - 0.12); rr.inputs['To Max'].default_value = min(1, rough + 0.1); nt.links.new(nz.outputs['Fac'], rr.inputs['Value']); nt.links.new(rr.outputs['Result'], b.inputs['Roughness'])
        if bump > 0:
            n2 = nt.nodes.new('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = scale * 40; n2.inputs['Detail'].default_value = 8; nt.links.new(tc.outputs['Object'], n2.inputs['Vector'])
            bu = nt.nodes.new('ShaderNodeBump'); bu.inputs['Distance'].default_value = bump; nt.links.new(n2.outputs['Fac'], bu.inputs['Height']); nt.links.new(bu.outputs['Normal'], b.inputs['Normal'])
    return m

def objekt(name, me, mat):
    o = bpy.data.objects.new(name, me); col.objects.link(o)
    if mat: me.materials.append(mat)
    return o

def grid(name, w, h, dichte, mat, shift=(0.0, 0.0)):
    """Fläche w × h in der XY-Ebene, fein geteilt, UV in Kacheln."""
    nx = max(2, int(w / dichte)); ny = max(2, int(h / dichte))
    while nx * ny > 3_200_000: nx = int(nx * 0.9); ny = int(ny * 0.9)
    u, v = np.meshgrid(np.linspace(0, 1, nx + 1, dtype=np.float32), np.linspace(0, 1, ny + 1, dtype=np.float32)); u = u.ravel(); v = v.ravel()
    i = (np.arange(ny)[:, None] * (nx + 1) + np.arange(nx)[None, :]).ravel(); ecken = np.stack((i, i + 1, i + nx + 2, i + nx + 1), 1).ravel().astype(np.int32)
    me = bpy.data.meshes.new(name); me.vertices.add(len(u)); me.vertices.foreach_set('co', np.stack(((u - .5) * w, (v - .5) * h, np.zeros_like(u)), 1).ravel())
    me.loops.add(len(ecken)); me.loops.foreach_set('vertex_index', ecken); me.polygons.add(nx * ny); me.polygons.foreach_set('loop_start', np.arange(0, len(ecken), 4, dtype=np.int32))
    uv = me.uv_layers.new(name='UV'); uv.data.foreach_set('uv', np.stack((u[ecken] * w / K + shift[0], v[ecken] * h / K + shift[1]), 1).ravel()); me.update(calc_edges=True); me.shade_smooth()
    return objekt(name, me, mat)

def box(name, size, loc, mat, bevel=0.003):
    """Quader mit runden Kanten."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = [c * s for c, s in zip(v.co, size)]
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(size) * .4), segments=3, profile=.5, affect='EDGES', clamp_overlap=True)
    me = bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); o = objekt(name, me, mat); o.location = loc; return o

def camera(loc, target, mm, f=8.0, focus=None):
    c = bpy.data.cameras.new('Kamera'); o = bpy.data.objects.new('Kamera', c); col.objects.link(o); c.sensor_width = 36; c.lens = mm; o.location = loc
    d = Vector(target) - Vector(loc); o.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler(); c.clip_start = 0.005
    c.dof.use_dof = True; c.dof.aperture_fstop = f; c.dof.focus_distance = focus or d.length; sc.camera = o; return o

def himmel(hoehe, azimut, staerke=0.35):
    """Physikalischer Himmel mit Sonne (Scheibe 0,545°)."""
    w = bpy.data.worlds.new('Himmel'); sc.world = w; w.use_nodes = True; nt = w.node_tree; bg = next(n for n in nt.nodes if n.type == 'BACKGROUND'); sky = nt.nodes.new('ShaderNodeTexSky')
    for t in ('MULTIPLE_SCATTERING', 'NISHITA'):
        try: sky.sky_type = t; break
        except TypeError: pass
    sky.sun_elevation = math.radians(hoehe); sky.sun_rotation = math.radians(azimut); sky.sun_disc = True; sky.sun_size = math.radians(0.545)
    nt.links.new(sky.outputs['Color'], bg.inputs['Color']); bg.inputs['Strength'].default_value = staerke

def flaechenlicht(name, loc, target, w, h, watt, rgb):
    l = bpy.data.lights.new(name, 'AREA'); l.shape = 'RECTANGLE'; l.size = w; l.size_y = h; l.energy = watt; l.color = rgb; o = bpy.data.objects.new(name, l); col.objects.link(o); o.location = loc
    o.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler(); return o

# ---------------------------------------------------------------- Formen
step(0.05); key = 0.18
if FORM == 'wand':
    # Außenwand im Streiflicht, Gehwegplatten davor. Kamera in Augenhöhe, 35 mm.
    m = kartenmaterial(); w = grid('Wand', 6.2, 3.1, 0.0026, m, (0.13, 0.0)); w.rotation_euler = (math.radians(90), 0, 0); w.location = (0.6, 0, 1.55 - 0.02)
    weg = simple('Gehwegplatte Beton', (0.30, 0.29, 0.27), 0.86, 0.22, 3.0, 0.0012)
    rnd = random.Random(7)
    for i in range(-8, 12):
        for j in range(0, 8):
            o = box('Platte', (0.494, 0.494, 0.05), (i * 0.5 + (0.25 if j % 2 else 0), -0.36 - j * 0.5, -0.025 + rnd.uniform(-0.0015, 0.0015)), weg, 0.004); o.rotation_euler = (rnd.uniform(-.002, .002), rnd.uniform(-.002, .002), rnd.uniform(-.003, .003))
    sand = simple('Fugensand', (0.17, 0.155, 0.13), 0.95, 0.35, 30, 0.003)
    box('Sandbett', (40, 24, 0.1), (0, -8, -0.062), sand)
    # Kies in der Traufkante zwischen Wand und Platten
    kies = [simple(f'Kies {i}', c, 0.75, 0.15, 40, 0.0004) for i, c in enumerate(((0.33, 0.31, 0.28), (0.22, 0.21, 0.20), (0.42, 0.39, 0.34), (0.28, 0.23, 0.18)))]
    vor = []
    for mt in kies:
        for q in range(3):
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=3, radius=1); sd = rnd.random() * 90
            for v in bm.verts: v.co *= 1 + 0.32 * noise.noise(v.co * 0.9 + Vector((sd, 0, 0))) + 0.1 * noise.noise(v.co * 2.3 + Vector((0, sd, 0)))
            me = bpy.data.meshes.new('Kies'); bm.to_mesh(me); bm.free(); me.shade_smooth(); me.materials.append(mt); vor.append(me)
    for i in range(5200):
        r = rnd.uniform(0.004, 0.0105); o = bpy.data.objects.new('Kies', rnd.choice(vor)); col.objects.link(o); o.scale = (r, r * rnd.uniform(.7, 1), r * rnd.uniform(.5, .8)); o.location = (rnd.uniform(-2.6, 3.8), rnd.uniform(-0.112, -0.004), -0.012 + rnd.random() ** 2 * 0.014); o.rotation_euler = (rnd.uniform(-.5, .5), rnd.uniform(-.5, .5), rnd.random() * 6.3)
    himmel(38, 118); camera((-1.15, -3.0, 1.35), (0.25, 0, 1.35), 32, 8).data.shift_y = -0.085
elif FORM == 'boden':
    # Zimmerecke: Boden aus dem Material, verputzte Wand mit Sockelleiste, Licht durch ein Fenster links
    m = kartenmaterial(); b = grid('Boden', 4.6, 4.2, 0.0026, m, (0.21, 0.17)); b.location = (0.3, -2.1, 0)
    putz = simple('Wandfarbe', (0.74, 0.73, 0.70), 0.9, 0.03, 2, 0.0005); leiste = simple('Sockelleiste', (0.78, 0.77, 0.75), 0.35, 0.03, 5)
    box('Wand hinten', (4.6, 0.2, 2.6), (0.3, 0.1, 1.3), putz); box('Leiste', (4.6, 0.016, 0.08), (0.3, -0.008, 0.041), leiste, 0.004); box('Wand rechts', (0.2, 4.6, 2.6), (2.7, -2.1, 1.3), putz); box('Decke', (5.4, 5.0, 0.2), (0.3, -2.1, 2.7), putz)
    for n, s, p in (('a', (0.3, 1.1, 2.6), (-2.15, -0.35, 1.3)), ('b', (0.3, 1.5, 2.6), (-2.15, -3.35, 1.3)), ('c', (0.3, 1.7, 0.35), (-2.15, -1.75, 2.425))): box('Fensterwand ' + n, s, p, putz)
    for y in (-0.93, -1.75, -2.57): box('Rahmen', (0.07, 0.07, 2.25), (-2.1, y, 1.125), leiste)
    for z in (0.035, 2.21): box('Riegel', (0.07, 1.7, 0.07), (-2.1, -1.75, z), leiste)
    himmel(34, 285); key = 0.22; camera((0.15, -3.1, 1.25), (0.45, -0.75, 0.12), 32, 5.6)
else:
    # Muster im Fotostudio: Hohlkehle, großes Fensterlicht links, schwacher Aufheller rechts
    if FORM == 'modell':
        f = S.get('modell'); e = os.path.splitext(f)[1].lower()
        try:
            if e in ('.glb', '.gltf'): bpy.ops.import_scene.gltf(filepath=f)
            elif e == '.obj': bpy.ops.wm.obj_import(filepath=f)
            elif e == '.stl': bpy.ops.wm.stl_import(filepath=f)
            else: fail('Dieses Modellformat kann Blender hier nicht lesen.')
        except RuntimeError as ex: fail(f'Modell nicht lesbar: {ex}')
        ms = [o for o in sc.objects if o.type == 'MESH']
        if not ms: fail('Im Modell ist keine Fläche.')
        bpy.context.view_layer.update(); bm = bmesh.new(); dg = bpy.context.evaluated_depsgraph_get()
        for x in ms:
            t = bpy.data.meshes.new_from_object(x.evaluated_get(dg)); t.transform(x.matrix_world); bm.from_mesh(t); bpy.data.meshes.remove(t)
        for x in list(sc.objects): bpy.data.objects.remove(x)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); lo = [min(v.co[i] for v in bm.verts) for i in range(3)]; hi = [max(v.co[i] for v in bm.verts) for i in range(3)]; R = S.get('modellCm', 30) / 100; f = R / max(1e-9, max(h - l for l, h in zip(lo, hi)))
        for v in bm.verts: v.co = ((v.co[0] - (lo[0] + hi[0]) / 2) * f, (v.co[1] - (lo[1] + hi[1]) / 2) * f, (v.co[2] - lo[2]) * f)
        for e in bm.edges: e.smooth = not e.is_manifold or e.calc_face_angle(0) < math.radians(40)
        for p in bm.faces: p.smooth = True; p.material_index = 0
        me = bpy.data.meshes.new('Modell'); bm.to_mesh(me); bm.free(); me.materials.clear(); o = objekt('Modell', me, kartenmaterial(box=True)); hoch = (hi[2] - lo[2]) * f; o.rotation_euler = (0, 0, math.radians(30))
    elif FORM == 'platte':
        R = K; m = kartenmaterial(); p = grid('Muster', K * 0.98, K * 0.98, K / 1500, m, (0.01, 0.01)); dicke = max(0.004, K * 0.03)
        neig = math.radians(62); p.rotation_euler = (neig, 0, 0); hoch = math.sin(neig) * K; mitte = Vector((0, math.cos(neig) * K / 2 - K * .2, math.sin(neig) * K * .4925 + math.cos(neig) * (dicke + RELIEF))); p.location = mitte
        kern = simple('Trägerplatte', (0.42, 0.34, 0.25), 0.8, 0.1, 60, 0.0002); t = box('Träger', (K * 0.985, K * 0.985, dicke), mitte - Vector((0, -math.sin(neig), math.cos(neig))) * (dicke / 2 + RELIEF), kern, dicke * .12); t.rotation_euler = (neig, 0, 0)
        st = box('Stütze', (K * .5, K * .03, hoch * .8), (0, mitte.y + K * .33, hoch * .4), kern, dicke * .1); st.rotation_euler = (math.radians(-14), 0, 0)
    else:
        R = 2 * K / math.pi; m = kartenmaterial(); g = grid('Kugel', 2 * K, K, K / (1250 if S.get('out') else 300), m); r = R / 2; hoch = R
        n = len(g.data.vertices); a = np.empty(n * 3, dtype=np.float32); g.data.vertices.foreach_get('co', a); lon = a[0::3] / K * math.pi; lat = a[1::3] / K * math.pi
        a2 = np.empty_like(a); a2[0::3] = r * np.cos(lat) * np.sin(lon); a2[1::3] = -r * np.cos(lat) * np.cos(lon); a2[2::3] = r * np.sin(lat); g.data.vertices.foreach_set('co', a2); g.data.update(); g.location = (0, 0, r - RELIEF * .5); g.rotation_euler = (math.radians(-7), 0, math.radians(-18))
    q = max(R, 0.02); papier = simple('Hintergrundpapier', (0.36, 0.35, 0.335), 0.85, 0.02, 3 / q, 0.0001)
    me = bpy.data.meshes.new('Hohlkehle'); bm = bmesh.new(); prof = [(-9, 0), (3, 0)] + [(3 + 2 * math.sin(t), 2 - 2 * math.cos(t)) for t in [i * math.pi / 64 for i in range(1, 33)]] + [(5, 12)]
    reihen = [[bm.verts.new((x * q, y * q, z * q)) for y, z in prof] for x in (-12, 12)]
    for i in range(len(prof) - 1): bm.faces.new((reihen[0][i], reihen[1][i], reihen[1][i + 1], reihen[0][i + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.shade_smooth(); hk = bpy.data.objects.new('Hohlkehle', me); col.objects.link(hk); me.materials.append(papier)
    w = bpy.data.worlds.new('Raum'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs['Color'].default_value = (0.9, 0.95, 1, 1); bg.inputs['Strength'].default_value = 0.12
    ziel = (0, 0, hoch * .5); flaechenlicht('Fenster', (-2.6 * q, -1.5 * q, 2.6 * q), ziel, 2.2 * q, 2.6 * q, 100 * q * q, (1, 0.97, 0.93)); flaechenlicht('Aufheller', (3.4 * q, -1.2 * q, 1.4 * q), ziel, 2 * q, 2 * q, 14 * q * q, (0.9, 0.95, 1)); flaechenlicht('Kante', (1.6 * q, 2.4 * q, 2.6 * q), ziel, 1.2 * q, .5 * q, 26 * q * q, (1, 1, 1))
    camera((0.35 * q, -4.6 * q, hoch * .5 + 1.15 * q), (0, 0, hoch * .47), 85, 11); key = 0.16
step(0.2)

if S.get('blend'):
    for im in bpy.data.images:
        if im.source == 'FILE': im.pack(); im.filepath = '//' + im.name + '.png'
    sc.render.filepath = '//'; bpy.ops.wm.save_as_mainfile(filepath=S['blend'], compress=False, copy=True)
    if not S.get('out'): print('TRENDO_OK'); sys.stdout.flush(); sys.exit(0)

# ---------------------------------------------------------------- Rechnen
cy = sc.cycles; cy.use_adaptive_sampling = True; cy.adaptive_threshold = 0.008; cy.max_bounces = 10; cy.diffuse_bounces = 5; cy.sample_clamp_indirect = 8; cy.caustics_reflective = False; cy.caustics_refractive = False; cy.use_denoising = True
try: cy.denoiser = 'OPENIMAGEDENOISE'
except TypeError: pass
for k, v in (('view_transform', 'AgX'), ('look', 'AgX - Base Contrast')):
    try: setattr(sc.view_settings, k, v)
    except TypeError: pass
sc.render.resolution_x = int(S.get('w', 1600)); sc.render.resolution_y = int(S.get('h', 1000)); sc.render.use_stamp = False
for a in ('date', 'time', 'frame', 'camera', 'scene', 'filename', 'render_time', 'memory', 'hostname'):
    if hasattr(sc.render, 'use_stamp_' + a): setattr(sc.render, 'use_stamp_' + a, False)   # keine Pfade oder Rechnernamen im PNG
try:
    p = os.path.join(bpy.app.tempdir, 'mess.exr'); sc.render.resolution_percentage = 15; cy.samples = 32; sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.filepath = p; bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(p); px = im.pixels[:]; bpy.data.images.remove(im); l = sorted(.2126 * px[i] + .7152 * px[i + 1] + .0722 * px[i + 2] for i in range(0, len(px), 4)); l = l[int(len(l) * .02):int(len(l) * .98)]
    g = math.exp(sum(math.log(max(1e-6, v)) for v in l) / len(l)); sc.view_settings.exposure = max(-12, min(12, math.log2(key / g)))
except Exception as e: print('TRENDO_HINWEIS Belichtung:', e)
step(0.42); sc.render.resolution_percentage = 100; cy.samples = int(S.get('samples', 256)); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.render.image_settings.color_depth = '8'; sc.render.filepath = S['out']
print('TRENDO_PHASE final', DEV); sys.stdout.flush(); bpy.ops.render.render(write_still=True)
if not os.path.exists(S['out']): fail('Kein Bild geschrieben.')
print('TRENDO_OK'); sys.stdout.flush()
