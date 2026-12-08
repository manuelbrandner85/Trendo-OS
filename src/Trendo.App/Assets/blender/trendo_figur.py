# Trendo OS – Figur im Fotostudio und als .blend (T-0824b). Aufruf: blender -b --factory-startup --python-expr <geprüft> -- szene.json
# Szene: figur (GLB mit Skelett), hoehe (m), dreh (Blickwinkel), stuhl (ja/nein, aus trendo_moebel), sitz (m), sitzZ (m), w, h, samples, out (PNG) und/oder blend. Maße in Metern, Cycles.
import bpy, bmesh, sys, os, json, math
from mathutils import Vector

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
sc.unit_settings.system = 'METRIC'; sc.unit_settings.scale_length = 1.0; sc.render.engine = 'CYCLES'; sc.render.fps = 30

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

def laden(f):
    vor = set(bpy.data.objects)
    fenster = [w for m in bpy.data.window_managers for w in m.windows]   # nach read_homefile kennt der Kontext kein Fenster mehr, der glTF-Import braucht eines
    try:
        with bpy.context.temp_override(**({'window': fenster[0]} if fenster else {})): bpy.ops.import_scene.gltf(filepath=f, bone_heuristic='TEMPERANCE', merge_vertices=True)
    except RuntimeError as e: fail(f'Figur nicht lesbar: {e}')
    return [o for o in bpy.data.objects if o not in vor]

neu = laden(S['figur']); step(0.1)
netze = [o for o in neu if o.type == 'MESH' and o.find_armature()]
if netze:
    for o in [o for o in neu if o.type == 'MESH' and not o.find_armature() and not o.parent]: neu.remove(o); bpy.data.objects.remove(o)   # Platzhalterform der Knochen
else: netze = [o for o in neu if o.type == 'MESH']   # Figur ohne Skelett
if not netze: fail('In der Figur ist keine Oberfläche.')
ad = next((o.animation_data for o in neu if o.type == 'ARMATURE' and o.animation_data), None)
if ad and ad.nla_tracks:
    for i, t in enumerate(ad.nla_tracks): t.mute = i > 0
    sc.frame_start = 0; sc.frame_end = max(1, int(max(s.frame_end for t in ad.nla_tracks for s in t.strips)))
sc.frame_set(0)
for m in {s.material for o in netze for s in o.material_slots if s.material}:
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if b and any(w in m.name.lower() for w in ('haut', 'skin', 'koerper', 'körper', 'body')):
        b.inputs['Subsurface Weight'].default_value = 1; b.inputs['Subsurface Radius'].default_value = (1, 0.32, 0.18); b.inputs['Subsurface Scale'].default_value = 0.002; b.inputs['Roughness'].default_value = 0.46
        nt = m.node_tree; n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 900; n.inputs['Detail'].default_value = 4; tc = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['UV'], n.inputs['Vector'])
        bu = nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value = 0.12; bu.inputs['Distance'].default_value = 0.0004; nt.links.new(n.outputs['Fac'], bu.inputs['Height']); nt.links.new(bu.outputs['Normal'], b.inputs['Normal'])
    if b and any(w in m.name.lower() for w in ('haar', 'hair', 'braue', 'brow', 'wimper', 'lash')):
        b.inputs['Roughness'].default_value = 0.8; b.inputs['Specular IOR Level'].default_value = 0.12   # Haarkarten: kein Glanz wie auf Kunststoff
if S.get('out'):
    for o in netze:
        if len(o.data.polygons) < 60000: s = o.modifiers.new('Glatt', 'SUBSURF'); s.levels = 0; s.render_levels = 1
if S.get('stuhl'):
    import trendo_moebel as tm   # lädt Trendo geprüft vorab
    g = S['sitz'] / 0.493; stuhl = tm.build('stuhl', 0.45, 0.5, 0.9); dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in [x for x in stuhl.children_recursive if x.type == 'MESH']:   # Fasen festschreiben, dann unterhalb der Sitzfläche strecken; die Maserung bleibt am Bauteil
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); mw = o.matrix_world.copy(); inv = mw.inverted()
        for v in me.vertices: c = mw @ v.co; c.z = c.z * g if c.z <= 0.5 else c.z - 0.5 + 0.5 * g; v.co = inv @ c
        o.modifiers.clear(); o.data = me
    stuhl.location = (0, -S['sitzZ'], 0)

q = max(0.05, S.get('hoehe', 1.8)) / 1.8
m = bpy.data.materials.new('Hintergrundpapier'); m.use_nodes = True; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (0.33, 0.32, 0.305, 1); b.inputs['Roughness'].default_value = 0.85
d = S.get('dreh', 0.5); blick = Vector((math.sin(d), -math.cos(d), 0)); quer = Vector((math.cos(d), math.sin(d), 0))
me = bpy.data.meshes.new('Hohlkehle'); bm = bmesh.new(); prof = [(-12, 0), (2.2, 0)] + [(2.2 + 1.6 * math.sin(t), 1.6 - 1.6 * math.cos(t)) for t in [i * math.pi / 64 for i in range(1, 33)]] + [(3.8, 9)]
reihen = [[bm.verts.new((quer * x - blick * y) * q + Vector((0, 0, z * q))) for y, z in prof] for x in (-12, 12)]
for i in range(len(prof) - 1): bm.faces.new((reihen[0][i], reihen[1][i], reihen[1][i + 1], reihen[0][i + 1]))
bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free(); me.shade_smooth(); me.materials.append(m); o = bpy.data.objects.new('Hohlkehle', me); col.objects.link(o)
w = bpy.data.worlds.new('Raum'); sc.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs['Color'].default_value = (0.9, 0.95, 1, 1); bg.inputs['Strength'].default_value = 0.1
mitte = Vector((0, 0, 0.0)); fig = [x for x in netze]; dg = bpy.context.evaluated_depsgraph_get(); ecken = [x.evaluated_get(dg).matrix_world @ Vector(c) for x in fig for c in x.evaluated_get(dg).bound_box]
lo = Vector([min(c[i] for c in ecken) for i in range(3)]); hi = Vector([max(c[i] for c in ecken) for i in range(3)]); mitte = (lo + hi) / 2; hoch = max(0.1 * q, hi.z)
def licht(name, seite, vor, z, gr, gz, watt, rgb):
    l = bpy.data.lights.new(name, 'AREA'); l.shape = 'RECTANGLE'; l.size = gr * q; l.size_y = gz * q; l.energy = watt * q * q; l.color = rgb; x = bpy.data.objects.new(name, l); col.objects.link(x); x.location = mitte * 1.0 + (quer * seite + blick * vor) * q; x.location.z = z * q
    x.rotation_euler = (Vector((mitte.x, mitte.y, hoch * .6)) - x.location).to_track_quat('-Z', 'Y').to_euler()
licht('Fenster', -2.3, 1.7, 2.5, 1.5, 2.0, 170, (1, 0.97, 0.93)); licht('Aufheller', 2.8, 1.5, 1.4, 1.8, 2.0, 30, (0.93, 0.96, 1)); licht('Kante', 1.7, -1.6, 2.6, 0.5, 1.4, 60, (1, 1, 1)); licht('Grund', 0, -1.2, 3.6, 3, 0.6, 50, (1, 1, 1))
c = bpy.data.cameras.new('Kamera'); k = bpy.data.objects.new('Kamera', c); col.objects.link(k); c.sensor_fit = 'VERTICAL'; c.sensor_height = 36; c.lens = 70; ziel = Vector((mitte.x, mitte.y, hoch * .5)); breit = max(hoch, (hi - lo).length * .82) * 1.2
k.location = ziel + blick * (breit * c.lens / 36) + Vector((0, 0, 0.12 * q)); k.rotation_euler = (ziel - k.location).to_track_quat('-Z', 'Y').to_euler(); c.dof.use_dof = True; c.dof.aperture_fstop = 8; c.dof.focus_distance = (ziel - k.location).length - 0.1 * q; c.clip_start = 0.01; sc.camera = k
step(0.2)

if S.get('blend'):
    for im in bpy.data.images:
        if im.source == 'FILE':
            if not im.packed_file: im.pack()
            im.filepath = '//' + im.name + '.png'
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
    g = math.exp(sum(math.log(max(1e-6, v)) for v in l) / len(l)); sc.view_settings.exposure = max(-12, min(12, math.log2(0.17 / g)))
except Exception as e: print('TRENDO_HINWEIS Belichtung:', e)
step(0.42); sc.render.resolution_percentage = 100; cy.samples = int(S.get('samples', 256)); sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.render.image_settings.color_depth = '8'; sc.render.filepath = S['out']
print('TRENDO_PHASE final', DEV); sys.stdout.flush(); bpy.ops.render.render(write_still=True)
if not os.path.exists(S['out']): fail('Kein Bild geschrieben.')
print('TRENDO_OK'); sys.stdout.flush()
