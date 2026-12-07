using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using MQTTnet;
using Trendo.Core.Haus;
using Trendo.Core.Sys.Geraete;

namespace Trendo.App;

/// <summary>T-0823a: Verbindung der Heimautomation. Lesen und Schalten laufen nur auf Klick der Person; Zugang kommt je Aufruf aus dem Speicher.</summary>
public interface IHeimNetz
{
    Task<List<HsZustand>> LesenAsync(HsZiel ziel, string geheim, IReadOnlyList<HsGeraet> geraete, CancellationToken ct);
    Task<SysErgebnis> SchaltenAsync(HsZiel ziel, string geheim, HsGeraet geraet, HsBaustein was, CancellationToken ct);
}

/// <summary>Home Assistant über die offizielle REST-Schnittstelle, MQTT über MQTTnet. Liegt in der App, damit der Kern ohne Netz-Bibliothek bleibt (QA-019).
/// Keine Weiterleitungen (der Zugang ginge sonst an fremde Adressen), kein Proxy, 10 s Grenze, Antwort höchstens 8 MB.</summary>
public sealed class HeimNetz : IHeimNetz
{
    const int MaxBytes = 8_000_000;
    static readonly HttpClient Http = new(new SocketsHttpHandler { AllowAutoRedirect = false, UseCookies = false, UseProxy = false }) { Timeout = TimeSpan.FromSeconds(10), MaxResponseContentBufferSize = MaxBytes };

    static async Task<string> Ruf(HsZiel z, string token, HttpMethod m, string pfad, JsonObject? daten, CancellationToken ct)
    {
        if (token.Length == 0) throw new InvalidOperationException("Der Zugangsschlüssel fehlt. Home Assistant: Profil, Sicherheit, „Langlebige Zugriffstoken“.");
        if (token.Any(c => c is < '!' or > '~')) throw new InvalidOperationException("Der Zugangsschlüssel enthält ungültige Zeichen.");
        using var r = new HttpRequestMessage(m, new Uri(z.Adresse, pfad)); r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (daten is not null) r.Content = new StringContent(daten.ToJsonString(), Encoding.UTF8, "application/json");
        try
        {
            using var a = await Http.SendAsync(r, ct);
            return a.StatusCode switch
            {
                HttpStatusCode.OK or HttpStatusCode.Created => await a.Content.ReadAsStringAsync(ct),
                HttpStatusCode.Unauthorized => throw new InvalidOperationException("Home Assistant lehnt den Zugangsschlüssel ab."),
                HttpStatusCode.BadRequest or HttpStatusCode.NotFound => throw new InvalidOperationException("Home Assistant kennt diesen Befehl oder dieses Gerät nicht."),
                >= HttpStatusCode.Moved and < HttpStatusCode.BadRequest => throw new InvalidOperationException("Die Adresse leitet weiter. Bitte die endgültige Adresse eintragen."),
                var c => throw new InvalidOperationException($"Home Assistant meldet Fehler {(int)c}."),
            };
        }
        catch (HttpRequestException e) { throw new InvalidOperationException($"{z.Adresse.Host} ist nicht erreichbar. Läuft Home Assistant, stimmt die Adresse?", e); }
        catch (TaskCanceledException e) when (!ct.IsCancellationRequested) { throw new InvalidOperationException($"{z.Adresse.Host} antwortet nicht innerhalb von 10 Sekunden.", e); }
    }

    public async Task<List<HsZustand>> LesenAsync(HsZiel ziel, string geheim, IReadOnlyList<HsGeraet> geraete, CancellationToken ct)
    {
        if (ziel.Art == "mqtt") return await MqttLesen(ziel, geheim, geraete, ct);
        var text = await Ruf(ziel, geheim, HttpMethod.Get, "/api/states", null, ct); var l = new List<HsZustand>();
        try
        {
            using var d = JsonDocument.Parse(text);
            static string S(JsonElement e, string n) => e.ValueKind == JsonValueKind.Object && e.TryGetProperty(n, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
            foreach (var e in d.RootElement.EnumerateArray()) { var a = e.TryGetProperty("attributes", out var x) ? x : default; l.Add(new(S(e, "entity_id"), S(e, "state"), S(a, "friendly_name"), S(a, "unit_of_measurement"))); }
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { throw new InvalidOperationException("Die Antwort kommt nicht von Home Assistant. Bitte die Adresse prüfen.", e); }
        return l;
    }

    public async Task<SysErgebnis> SchaltenAsync(HsZiel ziel, string geheim, HsGeraet geraet, HsBaustein was, CancellationToken ct)
    {
        if (ziel.Art == "mqtt") return await MqttSenden(ziel, geheim, geraet, was, ct);
        var (dienst, feld, wert) = Heimautomation.Dienst(was); var daten = new JsonObject { ["entity_id"] = geraet.Entity }; if (feld is not null) daten[feld] = wert;
        await Ruf(ziel, geheim, HttpMethod.Post, "/api/services/" + dienst.Replace('.', '/'), daten, ct);
        return new(true, $"Befehl an „{geraet.Name}“ gesendet.");
    }

    // ---------------- MQTT ----------------

    static async Task<T> Mqtt<T>(HsZiel z, string passwort, Func<IMqttClient, MqttClientFactory, CancellationToken, Task<T>> tu, CancellationToken ct)
    {
        var f = new MqttClientFactory(); using var c = f.CreateMqttClient(); using var zeit = CancellationTokenSource.CreateLinkedTokenSource(ct); zeit.CancelAfter(TimeSpan.FromSeconds(10));
        var o = new MqttClientOptionsBuilder().WithTcpServer(z.Adresse.Host.Trim('[', ']'), z.Adresse.Port).WithClientId("trendo-" + Guid.NewGuid().ToString("N")[..10]).WithCleanSession();
        if (z.Adresse.Scheme == "mqtts") o = o.WithTlsOptions(t => t.UseTls()); if (z.Benutzer.Length > 0) o = o.WithCredentials(z.Benutzer, passwort);
        try
        {
            var a = await c.ConnectAsync(o.Build(), zeit.Token); if (a.ResultCode != MqttClientConnectResultCode.Success) throw new InvalidOperationException("Der MQTT-Server lehnt die Anmeldung ab.");
            var r = await tu(c, f, zeit.Token); await c.DisconnectAsync(new MqttClientDisconnectOptionsBuilder().Build(), zeit.Token); return r;
        }
        catch (MQTTnet.Exceptions.MqttCommunicationException e) { throw new InvalidOperationException($"Der MQTT-Server {z.Adresse.Host} ist nicht erreichbar.", e); }
        catch (OperationCanceledException e) when (!ct.IsCancellationRequested) { throw new InvalidOperationException($"Der MQTT-Server {z.Adresse.Host} antwortet nicht innerhalb von 10 Sekunden.", e); }
    }

    /// <summary>Gemerkte Werte (retained) der eingetragenen Themen; wartet höchstens 3 s.</summary>
    static Task<List<HsZustand>> MqttLesen(HsZiel z, string passwort, IReadOnlyList<HsGeraet> geraete, CancellationToken ct)
    {
        var g = geraete.Where(x => x.ThemaLesen.Length > 0).ToList(); if (g.Count == 0) throw new InvalidOperationException("Trag zuerst bei einem Gerät das Thema zum Lesen ein.");
        return Mqtt(z, passwort, async (c, f, t) =>
        {
            var werte = new System.Collections.Concurrent.ConcurrentDictionary<string, string>(); var themen = g.Select(x => x.ThemaLesen).Distinct().ToList(); var alle = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            c.ApplicationMessageReceivedAsync += e => { var p = e.ApplicationMessage.ConvertPayloadToString() ?? ""; if (p.Length <= 1000) werte[e.ApplicationMessage.Topic] = p; if (themen.All(werte.ContainsKey)) alle.TrySetResult(); return Task.CompletedTask; };
            var s = f.CreateSubscribeOptionsBuilder(); foreach (var x in themen) s = s.WithTopicFilter(x);
            await c.SubscribeAsync(s.Build(), t); await Task.WhenAny(alle.Task, Task.Delay(3000, t));
            return g.Where(x => werte.ContainsKey(x.ThemaLesen)).Select(x => new HsZustand(x.Entity, Heimautomation.NormZustand(werte[x.ThemaLesen]), "", "")).ToList();
        }, ct);
    }

    static Task<SysErgebnis> MqttSenden(HsZiel z, string passwort, HsGeraet g, HsBaustein was, CancellationToken ct)
    {
        if (g.ThemaSchalten.Length == 0) throw new InvalidOperationException($"Bei „{g.Name}“ fehlt das Thema zum Schalten.");
        var text = was.Art == "wert" ? was.Ueber!.Value.ToString(CultureInfo.InvariantCulture) : (g.Bereich, was.Wert) switch { ("cover", "ein") => "OPEN", ("cover", _) => "CLOSE", ("lock", "ein") => "UNLOCK", ("lock", _) => "LOCK", (_, "ein") => "ON", _ => "OFF" };
        return Mqtt(z, passwort, async (c, _, t) => { var r = await c.PublishAsync(new MqttApplicationMessageBuilder().WithTopic(g.ThemaSchalten).WithPayload(text).WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce).Build(), t); return new SysErgebnis(r.IsSuccess, r.IsSuccess ? $"{text} an „{g.Name}“ gesendet." : "Der MQTT-Server hat den Befehl nicht angenommen."); }, ct);
    }
}
