extends Node2D
# Trendo Pixel-Spiel: derselbe Ablauf wie PixelLauf.cs und spiel.js (ganze Zahlen, 60 Schritte je Sekunde).
# Tasten: Pfeile oder WASD, Leertaste = A, X = B, M = Ton aus und an, Enter = noch einmal. Controller: linker Stick oder Steuerkreuz, A und B.
# Vergleichslauf: godot --path . -- --band=band.txt --aus=ergebnis.txt --bild=bild.png

const G := 48

class Obj:
	var A := 0; var X := 0; var Y := 0; var VX := 0; var VY := 0; var L := 0; var T := 0; var R := -1
	var An := 0; var Weg := 0; var Ber := 0; var Von := 0; var HX := 0; var HY := 0

var D: Dictionary
var Lev: Dictionary
var Modus := 0; var Lv := 0; var T := 0; var X := 0; var Y := 0; var VX := 0; var VY := 0; var Blick := 1; var RX := 1; var RY := 0
var Coy := 0; var Buf := 0; var Halt := 0; var Inv := 0; var Leben := 0; var Punkte := 0; var SX := 0; var SY := 0; var KX := 0; var KY := 0
var Scroll := 0; var TextNr := -1; var TextT := 0; var Alt := 0; var Zufall := 4711; var Pause := 0; var Klang := 0; var Weiter := 0; var Fall := 0
var Sam: Array = []; var Einmal: Array = []; var hat: Array = []; var sprung: Array = []; var trifft: Array = []
var O: Array = []
var stoss := false
var arten: Array; var regeln: Array; var kacheln: Array; var sp: Array; var ansicht := 0
var tex: Array = []      # je Bild: [normal je Einzelbild], [gespiegelt je Einzelbild]
var farben: Array = []
var enter_alt := false
var stumm := false; var m_alt := false
var klaenge: Array = []  # je Ereignis die Varianten
var naechste: Array = []

# JSON kennt nur Kommazahlen: alles in ganze Zahlen umwandeln.
func ganz(v: Variant) -> Variant:
	if v is float: return int(v)
	if v is Array:
		for i in v.size(): v[i] = ganz(v[i])
	elif v is Dictionary:
		for k in v: v[k] = ganz(v[k])
	return v

func sch(a: int, b: int) -> int: # nach unten abgerundet teilen (wie >> in den anderen Fassungen)
	return floori(float(a) / float(b))

func _ready() -> void:
	D = ganz(JSON.parse_string(FileAccess.get_file_as_string("res://daten.json")))
	arten = D.arten; regeln = D.regeln; kacheln = D.kacheln; sp = D.spieler; ansicht = D.ansicht
	farben = [Color(0, 0, 0, 0)]
	for f in D.farben: farben.append(Color(f))
	for b in D.bilder:
		var n := []; var m := []
		for t: String in b.px:
			var im := Image.create(b.w, b.h, false, Image.FORMAT_RGBA8)
			for i in t.length():
				if t[i] != ".": im.set_pixel(i % int(b.w), i / int(b.w), farben[String(D.zeichen).find(t[i])])
			n.append(ImageTexture.create_from_image(im))
			var fl: Image = im.duplicate(); fl.flip_x(); m.append(ImageTexture.create_from_image(fl))
		tex.append([n, m])
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	ton_laden()
	neues_spiel()
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--band="): vergleich.call_deferred(a.substr(7)); set_physics_process(false); return

func neues_spiel() -> void:
	Modus = 0; Leben = sp[7]; Punkte = 0; Zufall = 4711; Alt = 0; Klang = 0
	Einmal = []; Einmal.resize(regeln.size()); Einmal.fill(0)
	sprung = []; sprung.resize(arten.size()); sprung.fill(false); trifft = sprung.duplicate()
	for r in regeln:
		if r[0] == 2: sprung[r[1]] = true
		if r[0] == 3: trifft[r[1]] = true
	lade(0)

func lade(nr: int) -> void:
	Lv = nr; Lev = D.level[nr]; T = 0; Weiter = 0; VX = 0; VY = 0; Coy = 0; Buf = 0; Halt = 0; Pause = 0; Fall = 0; Inv = 0; Blick = 1; RX = 1; RY = 0; TextT = 0; TextNr = -1
	Sam = []; Sam.resize(arten.size()); Sam.fill(0); hat = Sam.duplicate()
	for i in Einmal.size():
		if regeln[i][0] != 4: Einmal[i] = 0
	O = []
	for o in Lev.obj:
		var a: Array = arten[o[0]]; hat[o[0]] = 1
		neu(o[0], (o[1] * 16 + 8 - a[11] / 2) * 256, ((o[2] + 1) * 16 - a[12]) * 256, 0, 0, 0, 0)
	X = (Lev.sx * 16 + 8 - sp[14] / 2) * 256; Y = ((Lev.sy + 1) * 16 - sp[15]) * 256; SX = X; SY = Y
	Scroll = (Lev.h * 16 - 180) * 256
	kamera()

func neu(art: int, x: int, y: int, vx: int, vy: int, von: int, an: int) -> void:
	if O.size() >= 400: return
	var o := Obj.new(); o.A = art; o.X = x; o.Y = y; o.VX = vx; o.VY = vy; o.L = arten[art][3]; o.An = an; o.Von = von; o.HX = x; o.HY = y
	O.append(o)

func kamera() -> void:
	if ansicht == 2:
		KX = 0; KY = sch(Scroll, 256); return
	KX = maxi(0, mini(sch(X, 256) + 8 - 160, Lev.w * 16 - 320))
	KY = maxi(0, mini(sch(Y, 256) + 8 - 96, Lev.h * 16 - 180))

func wuerfel(n: int) -> int:
	Zufall = (Zufall * 1103515245 + 12345) & 0x7fffffff
	return (Zufall >> 16) % n

func ueber(ax: int, ay: int, aw: int, ah: int, bx: int, by: int, bw: int, bh: int) -> bool:
	return ax < bx + bw and bx < ax + aw and ay < by + bh and by < ay + ah

func frei(x0: int, y0: int, w: int, h: int, runter: bool) -> bool:
	var x1 := x0 + w - 1; var y1 := y0 + h - 1; var lw: int = Lev.w; var lh: int = Lev.h
	if x0 < 0 or x1 >= lw * 16: return false
	if ansicht == 1 and (y0 < 0 or y1 >= lh * 16): return false
	for ty in range(sch(y0, 16), sch(y1, 16) + 1):
		if ty < 0 or ty >= lh: continue
		for tx in range(x0 / 16, x1 / 16 + 1):
			var k: int = kacheln[Lev.boden[ty * lw + tx]][1]
			if k == 1: return false
			if k == 2 and ansicht == 0 and runter and y1 == ty * 16: return false
	for o: Obj in O:
		var a: Array = arten[o.A]
		if a[4] == 1 and o.Weg == 0 and ueber(x0, y0, w, h, sch(o.X, 256) + a[7], sch(o.Y, 256) + a[8], a[9], a[10]): return false
	return true

func geh_x(x: int, y: int, d: int, hx: int, hy: int, w: int, h: int) -> int:
	var z := x + d; var p := sch(x, 256); var q := sch(z, 256); stoss = false
	while p != q:
		var n := p + 1 if q > p else p - 1
		if not frei(n + hx, sch(y, 256) + hy, w, h, false):
			stoss = true; return p * 256
		p = n
	return z

func geh_y(x: int, y: int, d: int, hx: int, hy: int, w: int, h: int) -> int:
	var z := y + d; var p := sch(y, 256); var q := sch(z, 256); stoss = false
	while p != q:
		var n := p + 1 if q > p else p - 1
		if not frei(sch(x, 256) + hx, n + hy, w, h, q > p):
			stoss = true; return p * 256
		p = n
	return z

func schritt(e: int) -> void:
	if Modus != 0: return
	Klang = 0; T += 1
	var neue := e & ~Alt; Alt = e
	if Inv > 0:
		Inv -= 1
		if Inv == 0:
			for o: Obj in O: o.Ber = 0
	if TextT > 0: TextT -= 1
	if Pause > 0: Pause -= 1
	if T == 1: ereignis(0, -1, null)
	figur(e, neue)
	for i in O.size(): bewege(O[i])
	for i in O.size():
		if O[i].Weg == 0: kontakt(O[i])
	if neue & 32: ereignis(8, -1, null)
	for i in regeln.size():
		var r: Array = regeln[i]
		if r[0] == 7:
			if T % (int(r[2]) * 60) == 0: regel(i, null)
		elif Einmal[i] == 0:
			if (r[0] == 4 and Punkte >= r[2]) or (r[0] == 6 and T >= r[2] * 60) or (r[0] == 5 and hat[r[1]] == 1 and zahl(r[1]) == 0):
				if und(r):
					Einmal[i] = 1; regel(i, null)
	O = O.filter(func(o: Obj) -> bool: return o.Weg == 0)
	kamera()
	if Leben <= 0 and Modus == 0 and not geschafft():
		Leben = 0; Modus = 2
	if Modus == 0 and Weiter == 1:
		if Lv + 1 < D.level.size(): lade(Lv + 1)
		else: Modus = 1
	if Modus == 1: Klang |= 32
	if Modus == 2: Klang |= 64

func zahl(art: int) -> int:
	var n := 0
	for o: Obj in O:
		if o.A == art and o.Weg == 0: n += 1
	return n

func figur(e: int, neue: int) -> void:
	var s := sp; var dx := (1 if e & 2 else 0) - (1 if e & 1 else 0); var dy := (1 if e & 8 else 0) - (1 if e & 4 else 0)
	if dx != 0: Blick = dx
	if ansicht == 0:
		var ziel: int = dx * s[3]
		if VX < ziel: VX = mini(VX + s[5], ziel)
		elif VX > ziel: VX = maxi(VX - s[5], ziel)
		var boden := VY >= 0 and not frei(sch(X, 256) + s[10], sch(Y, 256) + 1 + s[11], s[12], s[13], true)
		if boden: Coy = 6
		elif Coy > 0: Coy -= 1
		if neue & 20: Buf = 6
		elif Buf > 0: Buf -= 1
		if Buf > 0 and Coy > 0:
			VY = -s[6]; Buf = 0; Coy = 0; Halt = 1; Klang |= 1
		var g := G
		if VY < 0 and Halt == 1 and (e & 20) == 0: g *= 3
		VY = mini(VY + g, 1280); Fall = VY
		X = geh_x(X, Y, VX, s[10], s[11], s[12], s[13])
		if stoss: VX = 0
		Y = geh_y(X, Y, VY, s[10], s[11], s[12], s[13])
		if stoss: VY = 0
		if sch(Y, 256) > Lev.h * 16 + 8:
			Leben -= 1; Klang |= 4; zurueck()
	else:
		var t: int = s[4] if dx != 0 and dy != 0 else s[3]
		VX = dx * t; VY = dy * t
		if dx != 0:
			RX = dx; RY = 0
		elif dy != 0:
			RX = 0; RY = dy
		if ansicht == 1:
			X = geh_x(X, Y, VX, s[10], s[11], s[12], s[13])
			Y = geh_y(X, Y, VY, s[10], s[11], s[12], s[13])
		else:
			var alt := Scroll; Scroll = maxi(0, Scroll - 128); KY = sch(Scroll, 256); Y -= alt - Scroll
			X = maxi(0, mini(X + VX, (320 - s[14]) * 256))
			Y = maxi((KY + 14) * 256, mini(Y + VY, (KY + 180 - s[15]) * 256))
			RX = 0; RY = -1
	if s[8] >= 0 and Pause == 0 and (e & (32 if ansicht == 0 else 48)) != 0:
		var a: Array = arten[s[8]]; Pause = s[9]; Klang |= 8
		var rx := Blick if ansicht == 0 else RX; var ry := 0 if ansicht == 0 else RY
		neu(s[8], X + int((s[14] - a[11]) / 2) * 256 + rx * 1536, Y + int((s[15] - a[12]) / 2) * 256 + ry * 1536, rx * a[2], ry * a[2], 1, 1)
	var gx0: int = sch(X, 256) + s[10] + 1; var gy0: int = sch(Y, 256) + s[11] + 1; var gx1: int = gx0 + s[12] - 3; var gy1: int = gy0 + s[13] - 2
	for ty in range(sch(gy0, 16), sch(gy1, 16) + 1):
		for tx in range(sch(gx0, 16), sch(gx1, 16) + 1):
			if ty < 0 or ty >= Lev.h or tx < 0 or tx >= Lev.w: continue
			var k: int = kacheln[Lev.boden[ty * Lev.w + tx]][1]
			if k == 3 or (k == 1 and ansicht == 2): treffer(1)

func treffer(n: int) -> void:
	if Inv > 0: return
	Leben -= n; Inv = 90; Klang |= 4

func zurueck() -> void:
	VX = 0; VY = 0; Inv = 90
	if ansicht == 2:
		X = (160 - sp[14] / 2) * 256; Y = (KY + 140) * 256
	else:
		X = SX; Y = SY

func bewege(o: Obj) -> void:
	var a: Array = arten[o.A]; var px := sch(o.X, 256); var py := sch(o.Y, 256); var v: int = a[1]; var t: int = a[2]
	if o.An == 0:
		if px + a[11] > KX - 32 and px < KX + 352 and py + a[12] > KY - (0 if ansicht == 2 else 32) and py < KY + 212: o.An = 1
		else: return
	o.T += 1
	if v == 1:
		o.X = geh_x(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10])
		if stoss: o.R = -o.R
		if ansicht == 0:
			o.VY = mini(o.VY + G, 1280)
			o.Y = geh_y(o.X, o.Y, o.VY, a[7], a[8], a[9], a[10])
			if stoss:
				o.VY = 0
				var vorn: int = sch(o.X, 256) + a[7] + (a[9] if o.R > 0 else -1)
				if vorn >= 0 and vorn < Lev.w * 16 and frei(vorn, sch(o.Y, 256) + a[8] + a[10], 1, 1, true): o.R = -o.R
	elif v == 2:
		o.X = geh_x(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10])
		if stoss or (o.X - o.HX) * o.R > 12288: o.R = -o.R
	elif v == 3:
		o.Y += o.R * t
		if (o.Y - o.HY) * o.R > 8192: o.R = -o.R
	elif v == 4:
		var dx := sch(X - o.X, 256); var dy := sch(Y - o.Y, 256)
		if absi(dx) + absi(dy) < 120:
			if absi(dx) > 1:
				o.R = 1 if dx > 0 else -1
				o.X = geh_x(o.X, o.Y, o.R * t, a[7], a[8], a[9], a[10])
			if absi(dy) > 1: o.Y = geh_y(o.X, o.Y, t if dy > 0 else -t, a[7], a[8], a[9], a[10])
	elif v == 5: o.Y += t
	elif v == 6:
		o.Y += t; o.X += (1 if (o.T + 20) / 40 % 2 == 0 else -1) * t
	elif v == 7:
		var z := (KY + 20) * 256
		o.Y = mini(o.Y + 256, z) if o.Y < z else z
		o.X += o.R * t
		if sch(o.X, 256) < 8: o.R = 1
		if sch(o.X, 256) + a[11] > 312: o.R = -1
	elif v == 8:
		var sx := px; var sy := py
		o.X += o.VX; o.Y += o.VY; px = sch(o.X, 256); py = sch(o.Y, 256)
		if px + a[11] < KX - 8 or px > KX + 328 or py + a[12] < KY - 8 or py > KY + 188: o.Weg = 1
		elif ansicht != 2:
			var hx := sx; var hy := sy
			while true:
				var w := wand(o, hx, hy, sx, sy)
				if w == 1:
					o.Weg = 1; break
				if w == 2:
					o.X = hx * 256; o.Y = hy * 256; break
				if hx == px and hy == py: break
				hx += signi(px - hx); hy += signi(py - hy)
	if (ansicht == 2 and sch(o.Y, 256) > KY + 190) or sch(o.Y, 256) > Lev.h * 16 + 40: o.Weg = 1
	if a[5] >= 0 and o.Weg == 0 and o.T % int(a[6]) == 0:
		var s: Array = arten[a[5]]; var dx := X - o.X; var dy := Y - o.Y; var rx := 0; var ry := 0
		if ansicht == 2: ry = 1
		elif ansicht == 0 or absi(dx) >= absi(dy): rx = 1 if dx >= 0 else -1
		else: ry = 1 if dy >= 0 else -1
		neu(a[5], o.X + int((a[11] - s[11]) / 2) * 256, o.Y + int((a[12] - s[12]) / 2) * 256, rx * s[2], ry * s[2], 2, 1)

func wand(o: Obj, x: int, y: int, sx: int, sy: int) -> int:
	var a: Array = arten[o.A]; var x0: int = x + a[7]; var y0: int = y + a[8]; var x1: int = x0 + a[9] - 1; var y1: int = y0 + a[10] - 1
	for ty in range(sch(y0, 16), sch(y1, 16) + 1):
		for tx in range(sch(x0, 16), sch(x1, 16) + 1):
			if tx >= 0 and tx < Lev.w and ty >= 0 and ty < Lev.h and kacheln[Lev.boden[ty * Lev.w + tx]][1] == 1: return 1
	for z: Obj in O:
		var b: Array = arten[z.A]
		if b[4] != 1 or b[1] == 8 or z.Weg != 0: continue
		var zx: int = sch(z.X, 256) + b[7]; var zy: int = sch(z.Y, 256) + b[8]
		if not ueber(x0, y0, a[9], a[10], zx, zy, b[9], b[10]): continue
		if o.Von == 1: return 2 if trifft[z.A] and z.Von == 0 and z.An != 0 else 1
		if not ueber(sx + a[7], sy + a[8], a[9], a[10], zx, zy, b[9], b[10]): return 1
	return 0

func geschafft() -> bool:
	return Weiter == 1 and Lv + 1 >= D.level.size()

func kontakt(o: Obj) -> void:
	var a: Array = arten[o.A]; var ox: int = sch(o.X, 256) + a[7]; var oy: int = sch(o.Y, 256) + a[8]
	if o.Von == 1:
		for i in O.size():
			var z: Obj = O[i]; var b: Array = arten[z.A]
			if z.Weg != 0 or z.Von != 0 or z.An == 0 or not trifft[z.A] or b[1] == 8: continue
			if ueber(ox, oy, a[9], a[10], sch(z.X, 256) + b[7], sch(z.Y, 256) + b[8], b[9], b[10]):
				o.Weg = 1; ereignis(3, z.A, z); return
		return
	if o.An == 0: return
	var f: int = a[4]; var px: int = sch(X, 256) + sp[10]; var py: int = sch(Y, 256) + sp[11]
	if not ueber(px, py, sp[12], sp[13], ox - f, oy - f, a[9] + 2 * f, a[10] + 2 * f):
		o.Ber = 0; return
	if o.Ber != 0: return
	o.Ber = 1
	if sprung[o.A] and Fall > 200 and py + sp[13] - oy <= 9: ereignis(2, o.A, o)
	else: ereignis(1, o.A, o)

func und(r: Array) -> bool:
	return r[3] < 0 or Sam[r[3]] >= r[4]

func ereignis(code: int, art: int, o: Obj) -> void:
	for i in regeln.size():
		if regeln[i][0] == code and regeln[i][1] == art: regel(i, o)

func regel(i: int, o: Obj) -> void:
	var r: Array = regeln[i]
	if not und(r): return
	for k in range(5, r.size(), 4):
		var n: int = r[k + 1]; var art: int = r[k + 2]
		match int(r[k]):
			0:
				if o: o.Weg = 1
			1:
				if o and o.Weg == 0:
					o.Weg = 1; Sam[o.A] += 1; Klang |= 2
			2: Punkte += n
			3:
				Leben = mini(9, Leben + n); Klang |= 2 if n > 0 else 4
			4: treffer(n)
			5: zurueck()
			6:
				SX = X; SY = Y; Klang |= 2
			7:
				VY = -n; Halt = 0; Klang |= 1
			8:
				if o and o.Weg == 0:
					o.L -= n
					if o.L <= 0:
						o.Weg = 1; Klang |= 16; ereignis(9, o.A, null)
			9:
				for z: Obj in O:
					if z.A == art: z.Weg = 1
			10:
				if o: neu(art, o.X + int((arten[o.A][11] - arten[art][11]) / 2) * 256, o.Y + (arten[o.A][12] - arten[art][12]) * 256, 0, 0, 0, 1)
				else: neu(art, (KX + 8 + wuerfel(288)) * 256, (KY - arten[art][12] + 4) * 256, 0, 0, 0, 1)
			11:
				TextNr = r[k + 3]; TextT = 210
			12: Weiter = 1
			13:
				if Modus == 0: Modus = 1
			14:
				if Modus == 0 and not geschafft(): Modus = 2
			15: Sam[art] = maxi(0, Sam[art] - n)
		if Modus != 0: return

func summe() -> int:
	var h := 17
	for v: int in [Modus, Lv, T, X, Y, VX, VY, Leben, Punkte, Inv, KX, KY, Zufall, TextNr, TextT, Klang]: h = (h * 31 + v) & 0xffffffff
	for s: int in Sam: h = (h * 31 + s) & 0xffffffff
	for o: Obj in O:
		for v: int in [o.A, o.X, o.Y, o.L, o.T, o.R]: h = (h * 31 + v) & 0xffffffff
	return h

# ---- Tasten und Bild ----
func tasten() -> int:
	var e := 0
	var k := func(a: Key) -> bool: return Input.is_physical_key_pressed(a)
	var j := func(b: JoyButton) -> bool: return Input.is_joy_button_pressed(0, b)
	var ax := Input.get_joy_axis(0, JOY_AXIS_LEFT_X); var ay := Input.get_joy_axis(0, JOY_AXIS_LEFT_Y)
	if k.call(KEY_LEFT) or k.call(KEY_A) or ax < -0.4 or j.call(JOY_BUTTON_DPAD_LEFT): e |= 1
	if k.call(KEY_RIGHT) or k.call(KEY_D) or ax > 0.4 or j.call(JOY_BUTTON_DPAD_RIGHT): e |= 2
	if k.call(KEY_UP) or k.call(KEY_W) or ay < -0.5 or j.call(JOY_BUTTON_DPAD_UP): e |= 4
	if k.call(KEY_DOWN) or k.call(KEY_S) or ay > 0.5 or j.call(JOY_BUTTON_DPAD_DOWN): e |= 8
	if k.call(KEY_SPACE) or k.call(KEY_K) or j.call(JOY_BUTTON_A): e |= 16
	if k.call(KEY_X) or k.call(KEY_L) or j.call(JOY_BUTTON_B) or j.call(JOY_BUTTON_X): e |= 32
	return e

func _physics_process(_d: float) -> void:
	var enter := Input.is_physical_key_pressed(KEY_ENTER) or Input.is_joy_button_pressed(0, JOY_BUTTON_START)
	if enter and not enter_alt and Modus != 0: neues_spiel()
	enter_alt = enter
	var m := Input.is_physical_key_pressed(KEY_M)
	if m and not m_alt: stumm = not stumm
	m_alt = m
	var modus := Modus; var lv := Lv
	schritt(tasten())
	if modus == 0: klang(Klang | (128 if Lv != lv else 0))
	queue_redraw()

# ---- Ton: hört nur zu und ändert am Ablauf nichts ----
func ton_laden() -> void:
	var t: Dictionary = JSON.parse_string(FileAccess.get_file_as_string("res://ton.json"))
	stumm = t.aus
	for v: Array in t.klang:
		var l := []
		for b: String in v:
			var w := AudioStreamWAV.new()
			w.format = AudioStreamWAV.FORMAT_16_BITS; w.mix_rate = int(t.rate); w.data = Marshalls.base64_to_raw(b)
			l.append(w)
		klaenge.append(l); naechste.append(0)

func klang(k: int) -> void:
	if stumm: return
	for i in klaenge.size():
		if (k >> i) & 1 and klaenge[i].size() > 0:
			var p := AudioStreamPlayer.new()
			p.stream = klaenge[i][naechste[i] % klaenge[i].size()]; naechste[i] += 1
			add_child(p); p.finished.connect(p.queue_free); p.play()

func _draw() -> void:
	draw_rect(Rect2(0, 0, 320, 180), farben[Lev.himmel])
	karte(Lev.hinten); karte(Lev.boden)
	for o: Obj in O:
		var a: Array = arten[o.A]
		bild(a[0], o.T, sch(o.X, 256) - KX, sch(o.Y, 256) - KY, o.VX < 0 if o.VX != 0 else (a[1] in [1, 2, 4] and o.R < 0))
	if (Inv & 4) == 0:
		var b: int = sp[0]
		if ansicht == 0 and Coy < 6 and sp[2] >= 0: b = sp[2]
		elif (VX != 0 or (VY != 0 and ansicht != 0)) and sp[1] >= 0: b = sp[1]
		bild(b, T, sch(X, 256) - KX, sch(Y, 256) - KY, Blick < 0 and ansicht != 2)
	for i in Leben: glyphe(55, 4 + i * 8, 4, D.fh)
	zahlen(Punkte, 314, 4)
	var x := 84
	for a: int in D.anzeige:
		bild(arten[a][0], 0, x, 0, false); glyphe(56, x + 17, 4, D.ft); zahlen(Sam[a], x + 24 + str(Sam[a]).length() * 6 - 1, 4); x += 44
	if Modus != 0:
		text(D.sieg if Modus == 1 else D.aus, 76); text(D.nochmal, 92)
	elif TextT > 0 and TextNr >= 0: text(TextNr, 152)

func karte(k: Array) -> void:
	var lw: int = Lev.w
	for ty in range(KY / 16, (KY + 179) / 16 + 1):
		for tx in range(KX / 16, (KX + 319) / 16 + 1):
			if tx < lw and ty < Lev.h:
				var b: int = kacheln[k[ty * lw + tx]][0]
				if b >= 0: bild(b, T, tx * 16 - KX, ty * 16 - KY, false)

func bild(nr: int, t: int, x: int, y: int, spiegel: bool) -> void:
	var b: Dictionary = D.bilder[nr]
	draw_texture(tex[nr][1 if spiegel else 0][t * int(b.fps) / 60 % b.px.size()], Vector2(x, y))

func glyphe(z: int, x: int, y: int, farbe: int) -> void:
	var g: Array = D.schrift[z]
	for p in 2:
		for j in 7:
			for i in 5:
				if (int(g[j]) >> (4 - i)) & 1:
					if p == 1: draw_rect(Rect2(x + i, y + j, 1, 1), farben[farbe])
					else: draw_rect(Rect2(x + i - 1, y + j - 1, 3, 3), farben[D.fs])

func zahlen(n: int, x: int, y: int) -> void:
	while true:
		x -= 6; glyphe(1 + n % 10, x, y, D.ft); n /= 10
		if n <= 0: return

func text(nr: int, y: int) -> void:
	var t: Array = D.texte[nr]; var von := 0
	while von < t.size():
		var bis := von
		while bis < t.size() and t[bis] >= 0: bis += 1
		for i in range(von, bis): glyphe(t[i], 160 - (bis - von) * 3 + (i - von) * 6, y, D.ft)
		von = bis + 1; y += 10

# Spielt ein Band ab, schreibt je Schritt die Prüfsumme und auf Wunsch das letzte Bild.
func vergleich(band: String) -> void:
	var aus := ""; var foto := ""
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--aus="): aus = a.substr(6)
		if a.begins_with("--bild="): foto = a.substr(7)
	var f := FileAccess.open(aus, FileAccess.WRITE)
	for e in FileAccess.get_file_as_string(band).split(",", false):
		schritt(int(e)); f.store_line(str(summe()))
	f.close()
	queue_redraw()
	await RenderingServer.frame_post_draw
	await RenderingServer.frame_post_draw
	if foto != "": get_viewport().get_texture().get_image().save_png(foto)
	get_tree().quit()
