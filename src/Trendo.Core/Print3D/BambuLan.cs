using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Print3D;

/// <summary>N24: Bambu-Lab-Drucker im Heimnetz (LAN-Modus). Status und Befehle über MQTT (TLS, Port 8883, Benutzer „bblp“, Zugangscode vom
/// Druckerbildschirm), Dateien über FTPS (Port 990), Kamerabild (A1/P1: Port 6000; X1: RTSPS über FFmpeg). Keine Cloud, kein Konto.
/// Das Zertifikat des Druckers ist selbst ausgestellt: Trendo merkt sich beim ersten Verbinden seinen Fingerabdruck und lehnt später andere ab.</summary>
public sealed record BambuPrinter(string Name, string Ip, string Serial)
{
    public string SecretKey => $"bambu-zugang-{Serial}";
    /// <summary>T-0819: Druckermodell („A1“, „P1S“, „X1 Carbon“ …) – für Druckvorlagen und Plattengröße. Leer = unbekannt.</summary>
    public string Model { get; init; } = "";
    /// <summary>T-0819: Meldete der Drucker bei der Suche „Nur LAN“? null = unbekannt (von Hand eingetragen).</summary>
    public bool? LanOnly { get; init; }
    /// <summary>T-0819 Sicherheit: Adresse wurde automatisch gewechselt (das gemerkte Zertifikat antwortete dort), nicht von der Person bestätigt.
    /// Dann gehen keine Zugangsdaten über Wege ohne Zertifikatsprüfung (Kamera über FFmpeg) an diese Adresse.</summary>
    public bool IpAuto { get; init; }
    /// <summary>Adresse vor dem Wechsel aus der Netzsuche (automatisch oder per Rückfrage) – zum Zurücknehmen.</summary>
    public string? PreviousIp { get; init; }
    /// <summary>T-0819 Sicherheit: Adresse stammt aus der Netzsuche (per Rückfrage übernommen), nicht von Hand unter „Profi“ gespeichert.
    /// Solange gilt: kein „Zertifikat zurücksetzen“ (sonst könnte ein fremdes Gerät unter dieser Adresse neu angepinnt werden).</summary>
    public bool IpFromDiscovery { get; init; }
    /// <summary>T-0819 Sicherheit: Adresse, an der sich der Drucker zuletzt mit dem gemerkten Fingerabdruck gemeldet hat (TLS-Verbindung oder -Probe).
    /// Wege ohne Zertifikatsprüfung (Kamera über FFmpeg) bekommen den Zugangscode nur, wenn das die aktuelle Adresse ist.</summary>
    public string? CertVerifiedAtIp { get; init; }
}

/// <summary>Druckerzustand aus den Statusmeldungen (Felder wie in der Bambu-Firmware).</summary>
public sealed record BambuStatus
{
    public string State { get; init; } = "";          // IDLE, PREPARE, RUNNING, PAUSE, FINISH, FAILED
    public int Percent { get; init; }
    public int RemainingMin { get; init; }
    public int Layer { get; init; }
    public int TotalLayers { get; init; }
    public double Nozzle { get; init; }
    public double NozzleTarget { get; init; }
    public double Bed { get; init; }
    public double BedTarget { get; init; }
    public string File { get; init; } = "";
    public int ErrorCode { get; init; }
    /// <summary>T-0819: Arbeitsschritt-Nummer des Druckers („stg_cur“, −1 = keiner). Die Bedeutung der Nummern ist nicht offen dokumentiert –
    /// Trendo wertet nur aus, ob sie sich ändert (z. B. „der Drucker hat mit der Kalibrierung begonnen“).</summary>
    public int Stage { get; init; } = -1;

    public string StateText => State switch
    {
        "IDLE" => "Bereit", "PREPARE" => "Bereitet vor", "RUNNING" => "Druckt", "PAUSE" => "Pausiert", "FINISH" => "Fertig", "FAILED" => "Fehlgeschlagen", "SLICING" => "Bereitet Datei vor",
        "" => "Unbekannt", _ => State,
    };

    /// <summary>Teilmeldungen ergänzen den bisherigen Stand (der Drucker schickt oft nur geänderte Felder).</summary>
    public BambuStatus Merge(string json)
    {
        JsonNode? root;
        try { root = JsonNode.Parse(json); } catch (JsonException) { return this; }
        if (root?["print"] is not JsonObject p) return this;
        int I(string k, int d) => p[k] is JsonValue v && (v.TryGetValue<int>(out var i) || (v.TryGetValue<double>(out var dd) && (i = (int)dd) == i) || (v.TryGetValue<string>(out var s) && int.TryParse(s, out i))) ? i : d;
        double D(string k, double d) => p[k] is JsonValue v && (v.TryGetValue<double>(out var x) || (v.TryGetValue<string>(out var s) && double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x))) ? x : d;
        string S(string k, string d) => p[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : d;
        return this with
        {
            State = S("gcode_state", State), Percent = I("mc_percent", Percent), RemainingMin = I("mc_remaining_time", RemainingMin),
            Layer = I("layer_num", Layer), TotalLayers = I("total_layer_num", TotalLayers),
            Nozzle = D("nozzle_temper", Nozzle), NozzleTarget = D("nozzle_target_temper", NozzleTarget), Bed = D("bed_temper", Bed), BedTarget = D("bed_target_temper", BedTarget),
            File = S("subtask_name", S("gcode_file", File)), ErrorCode = I("print_error", ErrorCode), Stage = I("stg_cur", Stage),
        };
    }
}

/// <summary>Kleinster MQTT-3.1.1-Teil, den Trendo braucht: Verbinden, Abonnieren, Senden, Empfangen, Ping.</summary>
public static class Mqtt
{
    static void Len(List<byte> b, int n) { do { var d = (byte)(n % 128); n /= 128; if (n > 0) d |= 128; b.Add(d); } while (n > 0); }
    static void Str(List<byte> b, string s) { var x = Encoding.UTF8.GetBytes(s); b.Add((byte)(x.Length >> 8)); b.Add((byte)x.Length); b.AddRange(x); }
    static byte[] Packet(byte head, List<byte> body) { var b = new List<byte> { head }; Len(b, body.Count); b.AddRange(body); return [.. b]; }

    public static byte[] Connect(string clientId, string user, string password, int keepAlive = 30)
    {
        var v = new List<byte>(); Str(v, "MQTT"); v.Add(4); v.Add(0b1100_0010); v.Add((byte)(keepAlive >> 8)); v.Add((byte)keepAlive);
        Str(v, clientId); Str(v, user); Str(v, password);
        return Packet(0x10, v);
    }

    public static byte[] Subscribe(ushort id, string topic) { var v = new List<byte> { (byte)(id >> 8), (byte)id }; Str(v, topic); v.Add(0); return Packet(0x82, v); }
    public static byte[] Publish(string topic, string payload) { var v = new List<byte>(); Str(v, topic); v.AddRange(Encoding.UTF8.GetBytes(payload)); return Packet(0x30, v); }
    public static byte[] Ping() => [0xC0, 0x00];
    public static byte[] Disconnect() => [0xE0, 0x00];

    /// <summary>Größtes Paket, das Trendo annimmt (1 MB).</summary>
    public const int MaxPacket = 1024 * 1024;

    /// <summary>Ein Paket lesen: Art und Inhalt.</summary>
    public static async Task<(byte Type, byte[] Body)?> ReadAsync(Stream s, CancellationToken ct)
    {
        var h = new byte[1];
        if (await s.ReadAsync(h, ct) == 0) return null;
        int len = 0, mul = 1;
        for (var i = 0; i < 4; i++)
        {
            var b = new byte[1]; if (await s.ReadAsync(b, ct) == 0) return null;
            len += (b[0] & 127) * mul; mul *= 128; if ((b[0] & 128) == 0) break;
        }
        // T-0819: Statusmeldungen sind wenige KB groß – ein riesiges Längenfeld würde sonst bis zu 256 MB Speicher anfordern
        if (len > MaxPacket) throw new IOException($"Der Drucker hat ein zu großes Paket geschickt ({len / 1024} KB) – Verbindung wird beendet.");
        var body = new byte[len]; var got = 0;
        while (got < len) { var n = await s.ReadAsync(body.AsMemory(got, len - got), ct); if (n == 0) return null; got += n; }
        return ((byte)(h[0] >> 4), body);
    }

    /// <summary>Inhalt einer PUBLISH-Nachricht (QoS 0): Thema und Text.</summary>
    public static (string Topic, string Payload) ParsePublish(byte[] body, byte flags = 0)
    {
        var tl = (body[0] << 8) | body[1]; var topic = Encoding.UTF8.GetString(body, 2, tl);
        var start = 2 + tl + (((flags >> 1) & 3) > 0 ? 2 : 0);
        return (topic, Encoding.UTF8.GetString(body, start, body.Length - start));
    }
}

/// <summary>Verbindung zu einem Drucker. Der Stream kommt von außen (TLS zum Drucker aus der App oder in Tests eine lokale Verbindung) – der Kern selbst öffnet kein Netz (QA-019).</summary>
public sealed class BambuClient(BambuPrinter printer, string accessCode) : IAsyncDisposable
{
    Stream? _s; CancellationTokenSource? _cts; Task? _loop; readonly SemaphoreSlim _send = new(1, 1);
    public BambuStatus Status { get; private set; } = new();
    /// <summary>Weitere Werte: WLAN, Tempo, Licht, Lüfter, AMS, Fehlermeldungen.</summary>
    public BambuDetails Details { get; private set; } = new();
    public event Action<BambuStatus>? Changed;
    /// <summary>Druck fertig oder fehlgeschlagen (für die Meldung „Druck fertig“).</summary>
    public event Action<BambuStatus, bool>? Finished;
    /// <summary>T-0819: Verbindung unerwartet verloren (Lesefehler, Drucker schweigt). Nicht bei eigenem Trennen.</summary>
    public event Action<string>? Lost;
    public bool Connected => _s is not null && !_lost;
    volatile bool _lost, _closing;
    DateTime _lastPacket = DateTime.UtcNow;
    /// <summary>T-0819: Schweigt der Drucker so lange (auch auf Ping), gilt die Verbindung als verloren.</summary>
    public TimeSpan SilenceLimit { get; init; } = TimeSpan.FromSeconds(60);
    int _seq, _feeds;
    /// <summary>T-0819: Wie viele Statusmeldungen bisher verarbeitet wurden (für „hat der Drucker nach dem Befehl etwas gemeldet?“).</summary>
    public int FeedCount => Volatile.Read(ref _feeds);

    public string ReportTopic => $"device/{printer.Serial}/report";
    public string RequestTopic => $"device/{printer.Serial}/request";

    public async Task ConnectAsync(Stream stream, CancellationToken ct = default)
    {
        _s = stream;
        await Send(Mqtt.Connect("trendo-" + Guid.NewGuid().ToString("N")[..8], "bblp", accessCode), ct);
        var ack = await Mqtt.ReadAsync(_s, ct);
        if (ack is not { Type: 2 } a || a.Body.Length < 2 || a.Body[1] != 0)
            throw new InvalidOperationException(ack is { Type: 2 } bad && bad.Body.Length >= 2 && bad.Body[1] is 4 or 5 ? "Der Zugangscode stimmt nicht (am Drucker unter Einstellungen → Netzwerk nachsehen)." : "Der Drucker hat die Verbindung abgelehnt.");
        await Send(Mqtt.Subscribe(1, ReportTopic), ct);
        await RequestAll(ct);
        // T-0819: Die Leseschleife hängt nicht am Zeitlimit des Verbindens – sie endet nur durch Trennen oder Verbindungsverlust
        _cts = new CancellationTokenSource(); _lastPacket = DateTime.UtcNow;
        _loop = Task.Run(() => Loop(_cts.Token), CancellationToken.None);
    }

    async Task Loop(CancellationToken ct)
    {
        var lastPing = DateTime.UtcNow; var why = "Der Drucker hat die Verbindung beendet.";
        try
        {
            while (!ct.IsCancellationRequested && _s is not null)
            {
                var readTask = Mqtt.ReadAsync(_s, ct);
                while (!readTask.IsCompleted)
                {
                    await Task.WhenAny(readTask, Task.Delay(1000, ct));
                    if (DateTime.UtcNow - lastPing > TimeSpan.FromSeconds(20)) { await Send(Mqtt.Ping(), ct); lastPing = DateTime.UtcNow; }
                    if (!readTask.IsCompleted && DateTime.UtcNow - _lastPacket > SilenceLimit) { why = "Der Drucker antwortet nicht mehr (WLAN weg oder ausgeschaltet)."; throw new IOException(why); }
                }
                var p = await readTask; if (p is null) break;
                _lastPacket = DateTime.UtcNow;
                if (p.Value.Type == 3)
                {
                    // ein kaputtes Paket verwerfen, statt die Leseschleife zu beenden
                    try { var (topic, payload) = Mqtt.ParsePublish(p.Value.Body); if (topic == ReportTopic) Feed(payload); }
                    catch (Exception e) when (e is System.Text.Json.JsonException or ArgumentException or IndexOutOfRangeException or FormatException or InvalidOperationException) { }
                }
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException) { if (e is IOException io && io.Message.Length > 0) why = io.Message; }
        // T-0819: jeder andere Fehler beendet die Schleife ebenfalls mit „Lost“ (vorher blieb sonst „verbunden“ stehen); nur Speichermangel geht weiter nach oben
        catch (Exception e) when (e is not OutOfMemoryException) { why = "Verbindung unterbrochen: " + e.Message; }
        // T-0819: unerwartetes Ende melden (vorher blieb „verbunden“ stehen)
        if (!_closing && !ct.IsCancellationRequested) { _lost = true; try { Lost?.Invoke(why); } catch (Exception e) when (e is not OutOfMemoryException) { } }
    }

    /// <summary>T-0819: Warten, bis der Drucker einen Befehl sichtbar übernommen hat (Status nach dem Befehl erfüllt <paramref name="done"/>).
    /// false = keine Reaktion in der Zeit – meist ist der Entwicklermodus aus.</summary>
    /// <param name="sinceFeed">T-0819: Nur Statusmeldungen zählen, die nach diesem Stand von <see cref="FeedCount"/> kamen (vor dem Senden merken).
    /// Ohne Angabe: ab jetzt. Der alte Zustand allein ist nie ein Treffer – sonst hieß es „wirkt“, obwohl der Drucker nichts getan hat.</param>
    public async Task<bool> WaitForAsync(Func<BambuStatus, BambuDetails, bool> done, TimeSpan limit, CancellationToken ct = default, int? sinceFeed = null)
    {
        var since = sinceFeed ?? FeedCount;
        if (FeedCount > since && done(Status, Details)) return true;
        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        void On(BambuStatus _) { if (FeedCount > since && done(Status, Details)) tcs.TrySetResult(true); }
        Changed += On;
        try
        {
            try { await RequestAll(ct); } catch (Exception e) when (e is IOException or ObjectDisposedException or InvalidOperationException) { return false; }
            return await tcs.Task.WaitAsync(limit, ct).ConfigureAwait(false);
        }
        catch (TimeoutException) { return false; }
        finally { Changed -= On; }
    }

    /// <summary>Eine Statusmeldung verarbeiten (öffentlich für Tests).</summary>
    public void Feed(string payload)
    {
        Interlocked.Increment(ref _feeds);
        var before = Status; Status = Status.Merge(payload); Details = Details.Merge(payload);
        if (BambuCommands.JustFinished(before, Status)) Finished?.Invoke(Status, true);
        else if (BambuCommands.JustFailed(before, Status)) Finished?.Invoke(Status, false);
        Changed?.Invoke(Status);
    }

    /// <summary>Steuerung (nur im Entwicklermodus wirksam): Licht, Tempo, Düse, Bett, Lüfter.</summary>
    public Task Light(bool on, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCommands.Light(on, Seq())), ct);
    public Task Speed(int level, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCommands.Speed(level, Seq())), ct);
    public Task Nozzle(int c, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCommands.Nozzle(c, Seq())), ct);
    public Task Bed(int c, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCommands.Bed(c, Seq())), ct);
    public Task Fan(int percent, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCommands.Fan(percent, Seq())), ct);
    /// <summary>T-0819: Kalibrierung am Drucker starten (Bitmaske siehe <see cref="BambuCalibration"/>). Der Drucker bewegt sich – nur nach Bestätigung.</summary>
    public Task Calibrate(int option, CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, BambuCalibration.Command(option, Seq())), ct);

    async Task Send(byte[] data, CancellationToken ct)
    {
        if (_s is not { } s || _lost) throw new IOException("Keine Verbindung zum Drucker.");
        await _send.WaitAsync(ct);
        try { await s.WriteAsync(data, ct); await s.FlushAsync(ct); } finally { _send.Release(); }
    }

    string Seq() => Interlocked.Increment(ref _seq).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public Task RequestAll(CancellationToken ct = default) => Send(Mqtt.Publish(RequestTopic, $"{{\"pushing\":{{\"sequence_id\":\"{Seq()}\",\"command\":\"pushall\"}}}}"), ct);

    /// <summary>Druckbefehle: pause, resume, stop.</summary>
    public Task Command(string cmd, CancellationToken ct = default) =>
        cmd is "pause" or "resume" or "stop" ? Send(Mqtt.Publish(RequestTopic, $"{{\"print\":{{\"sequence_id\":\"{Seq()}\",\"command\":\"{cmd}\",\"param\":\"\"}}}}"), ct) : throw new ArgumentException("Unbekannter Befehl.", nameof(cmd));

    /// <summary>Druckauftrag für eine schon hochgeladene, in Bambu Studio vorbereitete Datei (.gcode.3mf) starten.
    /// Nur nach ausdrücklicher Bestätigung in der Oberfläche aufrufen – der Drucker heizt auf und bewegt sich.</summary>
    public Task StartPrint(string remoteFile, int plate = 1, bool useAms = false, CancellationToken ct = default, bool timelapse = false, IReadOnlyList<int>? amsMapping = null, PrintStartChecks? checks = null) => Send(Mqtt.Publish(RequestTopic, StartPayload(remoteFile, plate, useAms, Seq(), timelapse, amsMapping, checks)), ct);

    /// <param name="amsMapping">T-0819: je Filament der Druckdatei das AMS-Fach (0–15; Einheit × 4 + Fach). Ohne Angabe bei <paramref name="useAms"/> nimmt der Drucker Fach 1.</param>
    /// <param name="checks">T-0819: Prüfungen vor dem Druck (Bett vermessen, Fluss, Vibration) – Felder wie im Druckauftrag von Bambu Studio.</param>
    public static string StartPayload(string remoteFile, int plate, bool useAms, string seq, bool timelapse = false, IReadOnlyList<int>? amsMapping = null, PrintStartChecks? checks = null)
    {
        var ck = checks ?? new PrintStartChecks();
        var name = Path.GetFileName(remoteFile);
        var o = new JsonObject
        {
            ["print"] = new JsonObject
            {
                ["sequence_id"] = seq, ["command"] = "project_file", ["param"] = $"Metadata/plate_{plate}.gcode", ["project_id"] = "0", ["profile_id"] = "0", ["task_id"] = "0", ["subtask_id"] = "0",
                ["subtask_name"] = name.Replace(".gcode.3mf", "", StringComparison.OrdinalIgnoreCase).Replace(".3mf", "", StringComparison.OrdinalIgnoreCase),
                ["url"] = $"file:///sdcard/{name}", ["timelapse"] = timelapse, ["bed_type"] = "auto", ["bed_levelling"] = ck.BedLevelling, ["flow_cali"] = ck.FlowCalibration, ["vibration_cali"] = ck.VibrationCalibration, ["layer_inspect"] = false, ["use_ams"] = useAms,
            },
        };
        if (useAms) ((JsonObject)o["print"]!)["ams_mapping"] = new JsonArray([.. (amsMapping is { Count: > 0 } m ? m : [0]).Select(i => (JsonNode)JsonValue.Create(i))]);
        return o.ToJsonString();
    }

    /// <summary>T-0819: Welches AMS-Fach für das Filament der Druckdatei? Erst das aktive Fach mit passender Sorte, dann ein beliebiges passendes, dann das aktive.
    /// Rückgabe: Index 0–15 oder null, wenn kein Fach belegt ist.</summary>
    public static int? PickTray(IReadOnlyList<BambuTray> trays, string materialType)
    {
        bool Fits(BambuTray t) => t.Type.StartsWith(materialType, StringComparison.OrdinalIgnoreCase);
        var t = trays.FirstOrDefault(t => t.Active && Fits(t)) ?? trays.FirstOrDefault(Fits) ?? trays.FirstOrDefault(t => t.Active && t.Type.Length > 0) ?? trays.FirstOrDefault(t => t.Type.Length > 0);
        return t is null ? null : (t.Ams - 1) * 4 + t.Slot - 1;
    }

    public async ValueTask DisposeAsync()
    {
        _closing = true;
        try { if (_s is not null) await Send(Mqtt.Disconnect(), CancellationToken.None); } catch (Exception e) when (e is IOException or ObjectDisposedException) { }
        _cts?.Cancel();
        if (_loop is not null) try { await _loop; } catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException or InvalidOperationException) { }
        _s?.Dispose(); _s = null;
    }
}

/// <summary>T-0819: Prüfungen, die der Drucker vor dem Druck selbst macht (Felder „bed_levelling“, „flow_cali“, „vibration_cali“ im Druckauftrag).</summary>
public sealed record PrintStartChecks(bool BedLevelling = true, bool FlowCalibration = false, bool VibrationCalibration = false);

/// <summary>Kamerabild der Drucker A1 und P1 (JPEG über TLS, Port 6000): Anmeldepaket. Die Verbindung baut die App auf (QA-019: kein Netz im Kern).</summary>
public static class BambuCamera
{
    public static byte[] AuthPacket(string accessCode)
    {
        var b = new byte[80];
        BitConverter.GetBytes(0x40).CopyTo(b, 0); BitConverter.GetBytes(0x3000).CopyTo(b, 4);
        Encoding.ASCII.GetBytes("bblp").CopyTo(b, 16);
        var code = Encoding.ASCII.GetBytes(accessCode); Array.Copy(code, 0, b, 48, Math.Min(32, code.Length));
        return b;
    }

    /// <summary>X1-Drucker: Kamerabild über RTSPS mit FFmpeg (ein Einzelbild).</summary>
    public static IReadOnlyList<string> RtspArgs(string host, string accessCode, string outFile) =>
        ["-y", "-rtsp_transport", "tcp", "-i", $"rtsps://bblp:{accessCode}@{host}:322/streaming/live/1", "-frames:v", "1", outFile];
}
