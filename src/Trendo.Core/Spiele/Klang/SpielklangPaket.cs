using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core.Business;
using Trendo.Core.Media;
using Trendo.Core.Sys;

namespace Trendo.Core.Spiele.Klang;

/// <summary>Ausgabe für Spiele: WAV (Schleifenpunkte im „smpl“-Block), auf Wunsch OGG, dazu der Plan <c>spielklang.json</c> und die Lizenzliste. Schema: docs/programme/spielklang-programm/SCHEMA.md.
/// Der Leser prüft fremde Pakete mit festen Grenzen.</summary>
public static class SpielklangPaket
{
    public const string Format = "trendo-spielklang"; public const int Version = 1;
    public const int MaxEintraege = 1000; public const long MaxGesamt = 500_000_000, MaxPlan = 4_000_000;
    static readonly JsonSerializerOptions Schoen = new() { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>WAV mit 16 Bit; bei Schleifen mit „smpl“-Block (Vorwärtsschleife über die ganze Datei).</summary>
    public static byte[] Wav(AudioBuf a, bool schleife)
    {
        var ms = new MemoryStream(); using var w = new BinaryWriter(ms); var len = a.Length * a.Channels * 2; w.Write("RIFF"u8); w.Write(36 + len + (schleife ? 68 : 0)); w.Write("WAVEfmt "u8); w.Write(16); w.Write((short)1); w.Write((short)a.Channels); w.Write(a.Rate); w.Write(a.Rate * a.Channels * 2); w.Write((short)(a.Channels * 2)); w.Write((short)16);
        if (schleife) { w.Write("smpl"u8); w.Write(60); w.Write(0); w.Write(0); w.Write((int)(1_000_000_000L / a.Rate)); w.Write(60); w.Write(0); w.Write(0); w.Write(0); w.Write(1); w.Write(0); w.Write(0); w.Write(0); w.Write(0); w.Write(a.Length - 1); w.Write(0); w.Write(0); }
        w.Write("data"u8); w.Write(len); for (var i = 0; i < a.Length; i++) for (var c = 0; c < a.Channels; c++) w.Write((short)Math.Round(Math.Clamp(a.Data[c][i], -1f, 1f) * 32767)); w.Flush(); return ms.ToArray();
    }

    /// <summary>Dateiname nur aus a–z, 0–9 und Unterstrich; gleiche Namen bekommen eine Zahl.</summary>
    public static string Dateiname(string name, HashSet<string> da)
    {
        var s = new StringBuilder(); foreach (var c in name.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss")) s.Append(char.IsAsciiLetterOrDigit(c) ? c : '_');
        var t = s.ToString().Trim('_'); while (t.Contains("__")) t = t.Replace("__", "_"); if (t.Length == 0) t = "klang"; if (t.Length > 40) t = t[..40].Trim('_'); var f = t; for (var i = 2; !da.Add(f); i++) f = $"{t}_{i}"; return f;
    }

    /// <summary>Alle Dateien des Pakets. <paramref name="ogg"/> wandelt WAV in OGG; null = nur WAV. <paramref name="ziel"/>: "", godot oder unreal.</summary>
    public static Dictionary<string, byte[]> Dateien(KlangBuch b, string name, string ziel = "", Func<byte[], int, byte[]>? ogg = null, long maxGesamt = MaxGesamt)
    {
        if (b.Klaenge.Count == 0 && b.Musik.Abschnitte.Count == 0) throw new InvalidOperationException("Es gibt noch keinen Klang zum Exportieren.");
        if (b.Klaenge.FirstOrDefault(k => SpielKlang.LizenzFehlt(k) is not null) is { } ohne) throw new InvalidOperationException($"„{ohne.Name}“: {SpielKlang.LizenzFehlt(ohne)}. Trag das unter „Lizenzen“ ein, dann geht der Export.");
        var f = new Dictionary<string, byte[]>(StringComparer.Ordinal); var m0 = b.Musik; var da = new HashSet<string>(); var kennung = new Dictionary<string, string>(); var summe = 0L;
        void Platz(long mehr) { if ((summe += mehr) > maxGesamt) throw new InvalidOperationException($"Das Klangpaket wird größer als {maxGesamt / 1_000_000} MB. Kürze lange Aufnahmen oder teile das Projekt auf."); } // vor dem Umrechnen, nicht erst beim Nachprüfen der fertigen Datei
        foreach (var a in m0.Abschnitte) Platz((long)a.Takte * KlangNoten.SamplesJeTakt(m0) * 4 * m0.Spuren.Count(s => a.Noten.Any(q => q.Spur == s.Id)));
        JsonObject Datei(string ordner, string n, AudioBuf a, bool schleife)
        {
            if (ordner == "klang") Platz(44L + 2L * a.Length * a.Channels); var w = Wav(a, schleife); var o = new JsonObject { ["wav"] = $"{ordner}/{n}.wav" }; f[$"{ordner}/{n}.wav"] = w; if (ogg is not null) { var g = ogg(w, schleife ? a.Length : 0); Platz(g.Length); f[$"{ordner}/{n}.ogg"] = g; o["ogg"] = $"{ordner}/{n}.ogg"; } return o;
        }
        static double Z(double v) => Math.Round(v, 3);
        var klaenge = new JsonArray();
        foreach (var k in b.Klaenge)
        {
            var a = KlangErzeuger.Rechnen(k); var n = kennung[k.Id] = Dateiname(k.Name, da); var o = Datei("klang", n, a, k.Schleife);
            klaenge.Add(new JsonObject { ["id"] = n, ["name"] = k.Name, ["dateien"] = o, ["samples"] = a.Length, ["kanaele"] = a.Channels, ["schleife"] = k.Schleife ? new JsonObject { ["start"] = 0, ["laenge"] = a.Length } : null, ["lizenz"] = SpielKlang.LizenzText(k), ["urheber"] = k.Art == "datei" ? k.Urheber : "", ["quelle"] = k.Art == "datei" ? k.Quelle : "" });
        }
        var eda = new HashSet<string>();
        var ereignisse = new JsonArray([.. b.Ereignisse.Select(e => new JsonObject { ["id"] = Dateiname(e.Name, eda), ["name"] = e.Name, ["gruppe"] = e.Gruppe, ["varianten"] = new JsonArray([.. e.Varianten.Select(v => new JsonObject { ["klang"] = kennung[v.Klang], ["gewicht"] = v.Gewicht })]),
            ["ton_von"] = Z(e.TonVon), ["ton_bis"] = Z(e.TonBis), ["laut_von"] = Z(e.LautVon), ["laut_bis"] = Z(e.LautBis), ["wichtigkeit"] = e.Prioritaet, ["hoechstens"] = e.Hoechstens, ["wenn_voll"] = e.WennVoll, ["abstand"] = Z(e.Abstand), ["nicht_zweimal"] = e.NichtZweimal })]);
        var m = b.Musik; var sda = new HashSet<string>(); var spur = m.Spuren.ToDictionary(s => s.Id, s => Dateiname(s.Name, sda)); var ada = new HashSet<string>(); var ab = new JsonArray();
        foreach (var a in m.Abschnitte)
        {
            var an = Dateiname(a.Name, ada); var d = new JsonObject(); foreach (var s in m.Spuren.Where(s => a.Noten.Any(q => q.Spur == s.Id))) d[spur[s.Id]] = Datei("musik", $"{an}__{spur[s.Id]}", KlangNoten.Schleife(m, a, s), true);
            ab.Add(new JsonObject { ["id"] = an, ["name"] = a.Name, ["ab_lage"] = a.AbLage, ["takte"] = a.Takte, ["samples"] = a.Takte * KlangNoten.SamplesJeTakt(m), ["spuren"] = d });
        }
        var plan = new JsonObject
        {
            ["format"] = Format, ["version"] = Version, ["name"] = name, ["abtastrate"] = SpielKlang.Rate, ["klaenge"] = klaenge, ["ereignisse"] = ereignisse,
            ["musik"] = new JsonObject { ["tempo"] = m.Bpm, ["schlaege"] = m.Schlaege, ["samples_je_takt"] = KlangNoten.SamplesJeTakt(m), ["wechsel"] = m.Wechsel, ["spuren"] = new JsonArray([.. m.Spuren.Select(s => new JsonObject { ["id"] = spur[s.Id], ["name"] = s.Name, ["ab_lage"] = s.AbLage, ["pegel_db"] = Z(s.PegelDb) })]), ["abschnitte"] = ab },
            ["gruppen"] = new JsonArray([.. b.Gruppen.Select(g => new JsonObject { ["id"] = g.Id, ["pegel_db"] = Z(g.PegelDb), ["stumm"] = g.Stumm })]),
            ["absenken"] = new JsonObject { ["db"] = Z(b.AbsenkenDb), ["an_ms"] = Z(b.AbsenkenAn), ["ab_ms"] = Z(b.AbsenkenAb) }, ["stimmen"] = b.Stimmen,
        };
        f["spielklang.json"] = Encoding.UTF8.GetBytes(plan.ToJsonString(Schoen)); f["lizenzen.csv"] = [0xEF, 0xBB, 0xBF, .. Encoding.UTF8.GetBytes(SpielKlang.LizenzCsv(b))];
        if (ziel == "godot") { f["spielklang.gd"] = Encoding.UTF8.GetBytes(GodotSkript); f["lizenzen.csv.import"] = "[remap]\nimporter=\"keep\"\n"u8.ToArray(); /* sonst hält Godot die Liste für eine Übersetzung */ f["LIESMICH.txt"] = Encoding.UTF8.GetBytes(GodotText); }
        if (ziel == "unreal") { f["spielklang_import.py"] = Encoding.UTF8.GetBytes(UnrealSkript); f["LIESMICH.txt"] = Encoding.UTF8.GetBytes(UnrealText); }
        return f;
    }

    public static void Zip(IReadOnlyDictionary<string, byte[]> dateien, string ziel)
    {
        using var z = ZipFile.Open(ziel, ZipArchiveMode.Create); foreach (var (n, b) in dateien) { var e = z.CreateEntry(n, CompressionLevel.Optimal); e.LastWriteTime = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero); using var s = e.Open(); s.Write(b); }
    }

    public sealed record Inhalt(JsonObject Plan, IReadOnlyDictionary<string, byte[]> Dateien);

    /// <summary>Paket lesen und vollständig prüfen: Größe, Anzahl, Pfade, Verweise und jede WAV-Datei. Fremde Pakete gelten als unsicher.</summary>
    public static Inhalt Lesen(string zip) { using var s = File.OpenRead(zip); return Lesen(s); }
    /// <summary>Wie oben, mit engeren Grenzen für Programme, die wenig brauchen.</summary>
    public static Inhalt Lesen(Stream zip, int maxEintraege = MaxEintraege, long maxGesamt = MaxGesamt)
    {
        InvalidOperationException F(string s, Exception? e = null) => new("Dieses Klangpaket ist nicht lesbar: " + s, e);
        try
        {
            using var z = new ZipArchive(zip, ZipArchiveMode.Read); if (z.Entries.Count > maxEintraege) throw F($"mehr als {maxEintraege} Dateien."); var d = new Dictionary<string, byte[]>(StringComparer.Ordinal); long summe = 0;
            foreach (var e in z.Entries)
            {
                var n = e.FullName; if (n.EndsWith('/')) continue; if (n.Length > 200 || n.Contains('\\') || n.Contains(':') || n.StartsWith('/') || n.Split('/').Any(t => t is "" or "." or "..")) throw F("unerlaubter Dateiname.");
                // nicht der angegebenen Größe vertrauen: beim Auspacken zählen
                using var s = e.Open(); var ms = new MemoryStream(); var buf = new byte[81920]; int got; var grenze = n == "spielklang.json" ? MaxPlan : maxGesamt - summe; while ((got = s.Read(buf)) > 0) { if (ms.Length + got > grenze) throw F("zu groß."); ms.Write(buf, 0, got); }
                summe += ms.Length; if (!d.TryAdd(n, ms.ToArray())) throw F("doppelter Dateiname.");
            }
            if (!d.TryGetValue("spielklang.json", out var pj)) throw F("spielklang.json fehlt."); var plan = JsonNode.Parse(pj, null, new JsonDocumentOptions { MaxDepth = 16 }) as JsonObject ?? throw F("falscher Aufbau.");
            if ((string?)plan["format"] != Format) throw F("anderes Format."); if ((int?)plan["version"] != Version) throw F("andere Version.");
            var laenge = new Dictionary<string, int>(); // jede Datei nur einmal lesen, auch wenn tausend Einträge auf sie zeigen
            void Wav(JsonNode? o, int samples) { var p = (string?)o?["wav"] ?? throw F("Dateiangabe fehlt."); if (!d.TryGetValue(p, out var w)) throw F($"„{p}“ fehlt."); if (!laenge.TryGetValue(p, out var n)) laenge[p] = n = AudioFile.WavKopf(w).Werte; if (n != samples) throw F($"„{p}“ hat {n} statt {samples} Samples."); }
            var ids = new HashSet<string>(); foreach (var k in plan["klaenge"]!.AsArray()) { if (!ids.Add((string)k!["id"]!)) throw F("doppelte Kennung."); Wav(k["dateien"], (int)k["samples"]!); }
            foreach (var e in plan["ereignisse"]!.AsArray()) foreach (var v in e!["varianten"]!.AsArray()) if (!ids.Contains((string)v!["klang"]!)) throw F("ein Ereignis verweist auf einen fehlenden Klang.");
            foreach (var a in plan["musik"]!["abschnitte"]!.AsArray()) foreach (var s in a!["spuren"]!.AsObject()) Wav(s.Value, (int)a["samples"]!);
            return new(plan, d);
        }
        catch (Exception e) when (e is InvalidDataException or JsonException or NullReferenceException or FormatException or IndexOutOfRangeException or ArgumentException or OverflowException || e is InvalidOperationException && !e.Message.StartsWith("Dieses", StringComparison.Ordinal)) { throw F("beschädigt.", e); }
    }

    /// <summary>OGG Vorbis über FFmpeg. Schleifen tragen LOOPSTART und LOOPLENGTH in Samples; sonst stehen keine Angaben in der Datei.</summary>
    public static byte[] OggAus(string ffmpeg, byte[] wav, int schleife)
    {
        var d = Directory.CreateTempSubdirectory("trendo-klang-"); try
        {
            string e = Path.Combine(d.FullName, "e.wav"), a = Path.Combine(d.FullName, "a.ogg"); File.WriteAllBytes(e, wav); List<string> arg = ["-hide_banner", "-loglevel", "error", "-y", "-i", e, "-map_metadata", "-1", "-fflags", "+bitexact", "-flags:a", "+bitexact", "-c:a", "libvorbis", "-q:a", "5"];
            if (schleife > 0) arg.AddRange(["-metadata", "LOOPSTART=0", "-metadata", "LOOPLENGTH=" + schleife.ToString(CultureInfo.InvariantCulture)]); arg.Add(a); var r = Cli.Run(ffmpeg, [.. arg], d.FullName, 120000);
            return File.Exists(a) && new FileInfo(a).Length > 100 ? File.ReadAllBytes(a) : throw new InvalidOperationException("FFmpeg konnte keine OGG-Datei schreiben.");
        }
        finally { try { d.Delete(true); } catch (IOException) { /* Virenprüfer hält die Datei kurz fest; Windows räumt Temp auf */ } }
    }

    // ---------------- Engines ----------------

    const string GodotText = "Spielklang für Godot 4\r\n\r\n1. Den ganzen Ordner nach res://spielklang/ kopieren.\r\n2. Projekt, Projekteinstellungen, Globals: spielklang.gd als Autoload „Spielklang“ eintragen.\r\n3. Im Spiel: Spielklang.start(\"sprung\"), Spielklang.stopp(\"wind\"), Spielklang.lage = 60\r\n\r\nDer Musikwechsel wird je Bild geprüft und trifft den Takt deshalb auf etwa ein Bild genau.\r\nDie Lizenzen stehen in lizenzen.csv. Bitte im Abspann nennen, wo es verlangt ist.\r\n";
    const string GodotSkript = """
        extends Node
        ## Spielt ein Klangpaket aus Trendo („Spiel-Sound & Musik“). Autoload-Name: Spielklang

        const ORDNER := "res://spielklang/"
        var lage := 0
        var _plan: Dictionary = {}
        var _klang := {}
        var _ereignis := {}
        var _stimmen: Array[Dictionary] = []
        var _zuletzt := {}
        var _wann := {}
        var _musik: Array[AudioStreamPlayer] = []
        var _abschnitt: Dictionary = {}
        var _takt := -1
        var _pos := 0.0
        var _duck := 0.0
        var _summe := 0.0
        var _sprache_stumm := false

        func _ready() -> void:
        	var text := FileAccess.get_file_as_string(ORDNER + "spielklang.json")
        	_plan = JSON.parse_string(text)
        	# Gesamtpegel zu jeder Gruppe rechnen; der Master-Bus gehört deinem Spiel
        	var stumm := false
        	for g in _plan.gruppen:
        		if g.id == "summe":
        			_summe = g.pegel_db
        			stumm = g.stumm
        		elif g.id == "sprache":
        			_sprache_stumm = g.stumm
        	for g in _plan.gruppen:
        		if g.id == "summe":
        			continue
        		if AudioServer.get_bus_index(g.id) < 0:
        			AudioServer.add_bus()
        			AudioServer.set_bus_name(AudioServer.bus_count - 1, g.id)
        		var bus := AudioServer.get_bus_index(g.id)
        		AudioServer.set_bus_volume_db(bus, g.pegel_db + _summe)
        		AudioServer.set_bus_mute(bus, g.stumm or stumm)
        	for k in _plan.klaenge:
        		_klang[k.id] = _lade(k.dateien.wav, int(k.samples) if k.schleife != null else 0)
        	for e in _plan.ereignisse:
        		_ereignis[e.id] = e

        func _lade(pfad: String, schleife: int) -> AudioStream:
        	var s: AudioStream = load(ORDNER + pfad)
        	if schleife > 0 and s is AudioStreamWAV:
        		s.loop_mode = AudioStreamWAV.LOOP_FORWARD
        		s.loop_begin = 0
        		s.loop_end = schleife
        	return s

        func start(id: String) -> void:
        	if not _ereignis.has(id):
        		push_warning("Spielklang: unbekanntes Ereignis " + id)
        		return
        	var e: Dictionary = _ereignis[id]
        	var jetzt := Time.get_ticks_msec() / 1000.0
        	if e.varianten.is_empty() or (_wann.has(id) and jetzt - _wann[id] < e.abstand):
        		return
        	var eigene := _stimmen.filter(func(s): return s.id == id)
        	if eigene.size() >= int(e.hoechstens):
        		if e.wenn_voll == "keiner":
        			return
        		var weg: Dictionary = eigene[0]
        		if e.wenn_voll == "leisester":
        			for s in eigene:
        				if s.player.volume_db < weg.player.volume_db:
        					weg = s
        		_beende(weg)
        	elif _stimmen.size() >= int(_plan.stimmen):
        		var schwach: Dictionary = _stimmen[0]
        		for s in _stimmen:
        			if s.wichtigkeit < schwach.wichtigkeit:
        				schwach = s
        		if schwach.wichtigkeit > e.wichtigkeit:
        			return
        		_beende(schwach)
        	var wahl: Array = e.varianten
        	if e.nicht_zweimal and wahl.size() > 1:
        		wahl = wahl.filter(func(v): return v.klang != _zuletzt.get(id, ""))
        		if wahl.is_empty():
        			wahl = e.varianten
        	var summe := 0
        	for v in wahl:
        		summe += int(v.gewicht)
        	var los := randi() % summe
        	var klang: String = wahl[0].klang
        	for v in wahl:
        		if los < int(v.gewicht):
        			klang = v.klang
        			break
        		los -= int(v.gewicht)
        	_zuletzt[id] = klang
        	_wann[id] = jetzt
        	var p := AudioStreamPlayer.new()
        	p.stream = _klang[klang]
        	p.bus = e.gruppe
        	p.pitch_scale = pow(2.0, randf_range(e.ton_von, e.ton_bis) / 12.0)
        	p.volume_db = randf_range(e.laut_von, e.laut_bis)
        	add_child(p)
        	var stimme := {"id": id, "player": p, "wichtigkeit": e.wichtigkeit, "gruppe": e.gruppe}
        	_stimmen.append(stimme)
        	p.finished.connect(func(): _beende(stimme))
        	p.play()

        func stopp(id: String) -> void:
        	for s in _stimmen.filter(func(x): return x.id == id):
        		_beende(s)

        func _beende(s: Dictionary) -> void:
        	_stimmen.erase(s)
        	s.player.queue_free()

        func _process(delta: float) -> void:
        	_musik_weiter()
        	var spricht := not _sprache_stumm and _stimmen.any(func(s): return s.gruppe == "sprache")
        	var ziel: float = _plan.absenken.db if spricht else 0.0
        	var zeit: float = (_plan.absenken.an_ms if spricht else _plan.absenken.ab_ms) / 1000.0
        	_duck = lerpf(_duck, ziel, 1.0 - exp(-3.0 * delta / zeit))
        	for g in _plan.gruppen:
        		if g.id == "musik":
        			AudioServer.set_bus_volume_db(AudioServer.get_bus_index("musik"), g.pegel_db + _summe + _duck)

        func _musik_weiter() -> void:
        	var m: Dictionary = _plan.musik
        	if m.abschnitte.is_empty():
        		return
        	if _abschnitt.is_empty():
        		_starte_abschnitt(_passend())
        		return
        	if _musik.is_empty():
        		# stiller Abschnitt ohne Spuren: sofort weiter, sobald ein anderer passt
        		if _passend().id != _abschnitt.id:
        			_starte_abschnitt(_passend())
        		return
        	var pos := _musik[0].get_playback_position()
        	var einheit: float = m.samples_je_takt / float(_plan.abtastrate)
        	if m.wechsel == "schlag":
        		einheit /= m.schlaege
        	elif m.wechsel == "ende":
        		einheit *= _abschnitt.takte
        	var takt := int(pos / einheit)
        	# zurückgesprungene Position = Schleife beginnt neu, auch das ist eine Grenze
        	if takt == _takt and pos >= _pos:
        		_pos = pos
        		return
        	_takt = takt
        	_pos = pos
        	var neu := _passend()
        	if neu.id != _abschnitt.id:
        		_starte_abschnitt(neu)
        	else:
        		_spuren()

        func _passend() -> Dictionary:
        	# höchste erreichte Schwelle, sonst der Abschnitt mit der kleinsten
        	var beste: Dictionary = {}
        	var kleinste: Dictionary = _plan.musik.abschnitte[0]
        	for a in _plan.musik.abschnitte:
        		if a.ab_lage < kleinste.ab_lage:
        			kleinste = a
        		if a.ab_lage <= lage and (beste.is_empty() or a.ab_lage > beste.ab_lage):
        			beste = a
        	return beste if not beste.is_empty() else kleinste

        func _starte_abschnitt(a: Dictionary) -> void:
        	for p in _musik:
        		p.queue_free()
        	_musik.clear()
        	_abschnitt = a
        	_takt = 0
        	_pos = 0.0
        	for spur in a.spuren:
        		var p := AudioStreamPlayer.new()
        		p.stream = _lade(a.spuren[spur].wav, int(a.samples))
        		p.bus = "musik"
        		p.set_meta("spur", spur)
        		add_child(p)
        		_musik.append(p)
        	_spuren()
        	for p in _musik:
        		p.play()

        func _spuren() -> void:
        	for p in _musik:
        		for s in _plan.musik.spuren:
        			if s.id == p.get_meta("spur"):
        				p.volume_db = s.pegel_db if lage >= s.ab_lage else -80.0

        """;
    const string UnrealText = "Spielklang für Unreal Engine 5\r\n\r\n1. Plugin „Python Editor Script Plugin“ einschalten.\r\n2. Paket entpacken.\r\n3. Im Editor: Werkzeuge, Python-Skript ausführen, spielklang_import.py wählen.\r\n\r\nDas Skript legt alle Klänge unter /Game/Spielklang an und schaltet bei Schleifen „Looping“ ein. Ereignisse, Gruppen und Musikwechsel stehen in spielklang.json und werden im Spiel, zum Beispiel mit MetaSounds und Quartz, aufgebaut.\r\nDie Lizenzen stehen in lizenzen.csv.\r\n";
    const string UnrealSkript = """
        # Importiert ein Klangpaket aus Trendo in Unreal Engine 5 (Editor, Python Editor Script Plugin)
        import json
        import os
        import unreal

        ORDNER = os.path.dirname(os.path.abspath(__file__))
        ZIEL = "/Game/Spielklang"


        def importiere(datei, unterordner, schleife):
            auftrag = unreal.AssetImportTask()
            auftrag.filename = os.path.join(ORDNER, datei.replace("/", os.sep))
            auftrag.destination_path = ZIEL + "/" + unterordner
            auftrag.automated = True
            auftrag.replace_existing = True
            auftrag.save = True
            unreal.AssetToolsHelpers.get_asset_tools().import_asset_tasks([auftrag])
            for pfad in auftrag.imported_object_paths:
                klang = unreal.EditorAssetLibrary.load_asset(pfad)
                if klang and schleife:
                    klang.set_editor_property("looping", True)
                    unreal.EditorAssetLibrary.save_loaded_asset(klang)
            return len(auftrag.imported_object_paths)


        with open(os.path.join(ORDNER, "spielklang.json"), encoding="utf-8") as f:
            plan = json.load(f)
        anzahl = 0
        for k in plan["klaenge"]:
            anzahl += importiere(k["dateien"]["wav"], "Klang", k["schleife"] is not None)
        for a in plan["musik"]["abschnitte"]:
            for spur in a["spuren"].values():
                anzahl += importiere(spur["wav"], "Musik", True)
        unreal.log("Spielklang: {} Klaenge importiert".format(anzahl))

        """;
}
