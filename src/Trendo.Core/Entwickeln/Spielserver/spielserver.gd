## Anbindung an den Spiele-Server für Godot 4. Als Autoload „SpielServer“ eintragen.
## await SpielServer.anmelden("Erika Muster"); await SpielServer.start("punkte"); … var e = await SpielServer.melden(120)
## Jede Antwort ist ein Dictionary. Bei einem Fehler steht der Grund in antwort.fehler.
extends Node

signal raum_nachricht(nachricht: Dictionary)
signal raum_ende(grund: String)

@export var adresse: String = "__ADRESSE__"
const MERKER: String = "user://spielserver.json"

var ich: Dictionary = {}
var _lauf: String = ""
var _nummern: Dictionary = {}
var _ws: WebSocketPeer
var _hallo: bool = false


func _ready() -> void:
	if FileAccess.file_exists(MERKER):
		var alles: Variant = JSON.parse_string(FileAccess.get_file_as_string(MERKER))
		if alles is Dictionary and alles.get(adresse) is Dictionary:
			ich = alles[adresse]


func _merken() -> void:
	var alles: Variant = JSON.parse_string(FileAccess.get_file_as_string(MERKER)) if FileAccess.file_exists(MERKER) else {}
	if not alles is Dictionary:
		alles = {}
	alles[adresse] = ich
	var datei: FileAccess = FileAccess.open(MERKER, FileAccess.WRITE)
	if datei:
		datei.store_string(JSON.stringify(alles))


func _ruf(art: HTTPClient.Method, weg: String, daten: Variant = null) -> Dictionary:
	var http: HTTPRequest = HTTPRequest.new()
	http.timeout = 8.0
	add_child(http)
	var kopf: PackedStringArray = ["Content-Type: application/json"]
	if not ich.is_empty():
		kopf.append("X-Spieler: " + str(ich.id))
		kopf.append("Authorization: Bearer " + str(ich.schluessel))
	var fehler: Error = http.request(adresse + weg, kopf, art, "" if daten == null else JSON.stringify(daten))
	if fehler != OK:
		http.queue_free()
		return {"fehler": "Die Anfrage ließ sich nicht senden.", "status": 0}
	var r: Array = await http.request_completed
	http.queue_free()
	if r[0] != HTTPRequest.RESULT_SUCCESS:
		return {"fehler": "Der Spiele-Server ist nicht erreichbar.", "status": 0}
	var text: String = (r[3] as PackedByteArray).get_string_from_utf8()
	var inhalt: Variant = {} if text.is_empty() else JSON.parse_string(text)
	if inhalt is Array:
		return {"plaetze": inhalt}
	if not inhalt is Dictionary:
		return {"fehler": "Die Antwort des Servers ist unlesbar.", "status": r[1]}
	if r[1] >= 400:
		inhalt["status"] = r[1]
		if r[1] == 401:
			ich = {}
			_merken()
	return inhalt


func anmelden(spielername: String) -> Dictionary:
	if ich.is_empty():
		var r: Dictionary = await _ruf(HTTPClient.METHOD_POST, "/api/spieler", {"name": spielername})
		if r.has("fehler"):
			return r
		ich = r
		_merken()
	return ich


## Vor jedem Spielbeginn aufrufen. Der Server merkt sich so die Startzeit.
func start(liste: String) -> Dictionary:
	var r: Dictionary = await _ruf(HTTPClient.METHOD_POST, "/api/lauf", {"liste": liste})
	_lauf = str(r.get("lauf", ""))
	return r


## Am Spielende: liefert rang, punkte und neu. Jeder Lauf zählt einmal.
func melden(punkte: int) -> Dictionary:
	var lauf: String = _lauf
	_lauf = ""
	return await _ruf(HTTPClient.METHOD_POST, "/api/punkte", {"lauf": lauf, "punkte": punkte})


## zeit: "tag", "woche" oder "immer". Die Plätze stehen in antwort.plaetze.
func bestenliste(liste: String, zeit: String = "immer", anzahl: int = 10) -> Dictionary:
	return await _ruf(HTTPClient.METHOD_GET, "/api/listen/%s?zeit=%s&anzahl=%d" % [liste.uri_encode(), zeit, anzahl])


## Der Stand steht als Text in antwort.daten.
func laden(platz: String = "1") -> Dictionary:
	var r: Dictionary = await _ruf(HTTPClient.METHOD_GET, "/api/stand/" + platz)
	_nummern[platz] = int(r.get("nr", 0))
	return r


func sichern(daten: String, platz: String = "1") -> Dictionary:
	var r: Dictionary = await _ruf(HTTPClient.METHOD_PUT, "/api/stand/" + platz, {"daten": daten, "nr": _nummern.get(platz, 0)})
	if r.has("nr"):
		_nummern[platz] = int(r.nr)
	return r


func meine_daten() -> Dictionary:
	return await _ruf(HTTPClient.METHOD_GET, "/api/spieler")


func loeschen() -> Dictionary:
	var r: Dictionary = await _ruf(HTTPClient.METHOD_DELETE, "/api/spieler")
	if not r.has("fehler"):
		ich = {}
		_merken()
	return r


func raum_oeffnen() -> Dictionary:
	return await _ruf(HTTPClient.METHOD_POST, "/api/raum", {})


## Nachrichten kommen über das Signal raum_nachricht, zuerst mit typ "willkommen".
func raum_betreten(code: String) -> void:
	_ws = WebSocketPeer.new()
	_hallo = false
	if _ws.connect_to_url(adresse.replace("http", "ws") + "/api/raum/" + code.uri_encode()) != OK:
		_ws = null
		raum_ende.emit("Der Raum ist nicht erreichbar.")


func raum_senden(daten: Variant, an: String = "") -> void:
	if _ws and _ws.get_ready_state() == WebSocketPeer.STATE_OPEN:
		_ws.send_text(JSON.stringify({"daten": daten} if an.is_empty() else {"daten": daten, "an": an}))


func raum_verlassen() -> void:
	if _ws:
		_ws.close()


func _process(_delta: float) -> void:
	if _ws == null:
		return
	_ws.poll()
	var stand: WebSocketPeer.State = _ws.get_ready_state()
	if stand == WebSocketPeer.STATE_OPEN:
		if not _hallo:
			_hallo = true
			_ws.send_text(JSON.stringify({"id": ich.get("id"), "schluessel": ich.get("schluessel")}))
		while _ws and _ws.get_available_packet_count() > 0:
			var m: Variant = JSON.parse_string(_ws.get_packet().get_string_from_utf8())
			if m is Dictionary:
				raum_nachricht.emit(m)
	elif stand == WebSocketPeer.STATE_CLOSED:
		var grund: String = _ws.get_close_reason()
		_ws = null
		raum_ende.emit(grund)
