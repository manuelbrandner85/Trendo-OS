using System.Net.Http.Json;
using System.Text.Json;
using Trendo.Core;

namespace Trendo.App;

public static class LocalOnly
{
    /// <summary>Wirft, wenn die Adresse nicht auf diesem Gerät liegt (CORE-02: keine Cloud-Exfiltration).</summary>
    public static Uri Require(string url)
    {
        var u = new Uri(url);
        if (!(u.IsLoopback || u.Host is "localhost" or "127.0.0.1" or "[::1]"))
            throw new InvalidOperationException($"Nur Quellen auf diesem Gerät erlaubt, nicht {u.Host}.");
        return u;
    }
}

/// <summary>T-0829b: Quelle, die sagen kann, welche Modelle im Grafikspeicher liegen, und sie wieder herausnimmt.</summary>
public interface IModelMemoryBackend
{
    Task<IReadOnlyList<(string Name, long Bytes)>> LoadedAsync(CancellationToken ct = default);
    /// <summary>Größe der Modelldatei in Byte (0 = unbekannt).</summary>
    Task<long> SizeAsync(string model, CancellationToken ct = default);
    Task UnloadAsync(string model, CancellationToken ct = default);
}

public sealed class OllamaBackend(string baseUrl = "http://127.0.0.1:11434", HttpMessageHandler? handler = null) : IStreamingKiBackend, IModelMemoryBackend
{
    private readonly HttpClient _http = new(handler ?? new HttpClientHandler()) { BaseAddress = LocalOnly.Require(baseUrl), Timeout = TimeSpan.FromMinutes(30) };
    public string Name => "Ollama";
    public string BaseUrl => baseUrl;

    public async Task<bool> IsUpAsync(CancellationToken ct = default)
    {
        try { using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(1200); using var r = await _http.GetAsync("/api/version", cts.Token); return r.IsSuccessStatusCode; }
        catch { return false; }
    }

    public async Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(2000);
            var doc = await _http.GetFromJsonAsync<JsonElement>("/api/tags", cts.Token);
            return doc.GetProperty("models").EnumerateArray().Select(m => m.GetProperty("name").GetString() ?? "").Where(n => n != "").ToList();
        }
        catch { return []; }
    }

    /// <summary>T-0712: vorhandene Modelle mit Größe von GET /api/tags. Null, wenn Ollama nicht läuft oder nicht antwortet.</summary>
    public async Task<IReadOnlyList<InstalledModel>?> InstalledAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(2000);
            using var r = await _http.GetAsync("/api/tags", cts.Token);
            return r.IsSuccessStatusCode ? KiModel.ParseTags(await r.Content.ReadAsStringAsync(cts.Token)) : null;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or OperationCanceledException) { return null; }
    }

    /// <summary>T-0829b: Modelle, die gerade im Speicher liegen (GET /api/ps). Leer, wenn Ollama nicht antwortet.</summary>
    public async Task<IReadOnlyList<(string Name, long Bytes)>> LoadedAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(2000);
            var doc = await _http.GetFromJsonAsync<JsonElement>("/api/ps", cts.Token);
            return doc.GetProperty("models").EnumerateArray().Select(m => (m.GetProperty("name").GetString() ?? "", m.TryGetProperty("size", out var s) && s.TryGetInt64(out var n) ? n : 0L)).ToList();
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or KeyNotFoundException or InvalidOperationException || (e is OperationCanceledException && !ct.IsCancellationRequested)) { return []; }
    }

    /// <summary>T-0829b: Modell sofort aus dem Speicher nehmen (keep_alive 0) – die Dateien auf der Platte bleiben.</summary>
    public async Task UnloadAsync(string model, CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(10_000);
            using var r = await _http.PostAsJsonAsync("/api/generate", new { model, keep_alive = 0 }, cts.Token);
        }
        catch (Exception e) when (e is HttpRequestException || (e is OperationCanceledException && !ct.IsCancellationRequested)) { } // Ollama entlädt sonst von selbst nach Ablauf der Haltezeit
    }

    async Task<long> IModelMemoryBackend.SizeAsync(string model, CancellationToken ct) => (await InstalledAsync(ct))?.FirstOrDefault(m => m.Tag == model)?.Bytes ?? 0;

    /// <summary>Modell aus Ollama entfernen (DELETE /api/delete) – gibt den Speicherplatz frei.</summary>
    public async Task<bool> DeleteAsync(string model, CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Delete, "/api/delete") { Content = JsonContent.Create(new { model }) };
            using var r = await _http.SendAsync(req, ct); return r.IsSuccessStatusCode;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { return false; }
    }

    /// <summary>X-05: freies Modell über Ollama laden (wartet bis fertig).</summary>
    public async Task<bool> PullAsync(string model, CancellationToken ct = default)
    {
        try { using var r = await _http.PostAsJsonAsync("/api/pull", new { model, stream = false }, ct); return r.IsSuccessStatusCode; }
        catch { return false; }
    }

    /// <summary>T-0703: Laden mit Fortschritt (NDJSON von /api/pull). Ollama prüft jede Schicht selbst gegen ihre SHA-256 („verifying sha256 digest“);
    /// <paramref name="progress"/> bekommt Zustand und Prozent. Erfolg nur bei „success“ am Ende.</summary>
    public async Task<(bool Ok, string Last)> PullStreamAsync(string model, Action<OllamaPullStep> progress, CancellationToken ct = default)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, "/api/pull") { Content = JsonContent.Create(new { model, stream = true }) };
            using var r = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!r.IsSuccessStatusCode) return (false, $"HTTP {(int)r.StatusCode}");
            using var rd = new StreamReader(await r.Content.ReadAsStreamAsync(ct));
            var last = "";
            while (await rd.ReadLineAsync(ct) is { } line)
            {
                if (line.Length == 0) continue;
                using var doc = JsonDocument.Parse(line);
                var e = doc.RootElement;
                if (e.TryGetProperty("error", out var err)) return (false, err.GetString() ?? "Fehler");
                var st = e.TryGetProperty("status", out var s) ? s.GetString() ?? "" : "";
                long total = e.TryGetProperty("total", out var t) && t.ValueKind == JsonValueKind.Number ? t.GetInt64() : 0;
                long done = e.TryGetProperty("completed", out var c) && c.ValueKind == JsonValueKind.Number ? c.GetInt64() : 0;
                var digest = e.TryGetProperty("digest", out var d) ? d.GetString() : null;
                last = st;
                progress(new(st, digest, done, total));
            }
            return (last == "success", last);
        }
        catch (Exception e) when (e is HttpRequestException or IOException or JsonException) { return (false, e.Message); }
    }

    public async Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default)
    {
        var body = new { model, stream = false, keep_alive = KiBackendsShared.OllamaKeepAlive, options = KiBackendsShared.OllamaOptions(messages), messages = KiBackendsShared.OllamaMessages(messages) };
        using var r = await _http.PostAsJsonAsync("/api/chat", body, ct);
        r.EnsureSuccessStatusCode();
        var doc = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        return doc.GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";
    }

    /// <summary>Antwort Stück für Stück (NDJSON von /api/chat mit stream=true) – für die Fortschrittsanzeige.</summary>
    public async Task<string> ChatStreamAsync(string model, IReadOnlyList<KiMessage> messages, Action<string> onDelta, CancellationToken ct = default)
    {
        var body = new { model, stream = true, keep_alive = KiBackendsShared.OllamaKeepAlive, options = KiBackendsShared.OllamaOptions(messages), messages = KiBackendsShared.OllamaMessages(messages) };
        using var req = new HttpRequestMessage(HttpMethod.Post, "/api/chat") { Content = JsonContent.Create(body) };
        using var r = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        r.EnsureSuccessStatusCode();
        return await KiStream.ReadNdjson(await r.Content.ReadAsStreamAsync(ct), onDelta, ct);
    }
}

/// <summary>Gestreamte Antworten lesen: Ollama (NDJSON) und OpenAI-Format (Server-Sent Events).</summary>
public static class KiStream
{
    public static async Task<string> ReadNdjson(Stream s, Action<string> onDelta, CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder(); using var rd = new StreamReader(s);
        while (await rd.ReadLineAsync(ct) is { } line)
        {
            if (line.Length == 0) continue;
            using var doc = JsonDocument.Parse(line);
            if (doc.RootElement.TryGetProperty("error", out var err)) throw new InvalidOperationException(err.GetString());
            if (doc.RootElement.TryGetProperty("message", out var m) && m.TryGetProperty("content", out var c) && c.GetString() is { Length: > 0 } t) { sb.Append(t); onDelta(t); }
            // T-0703: Denkmodelle (z. B. qwen3) liefern zuerst „thinking“ – ein Lebenszeichen ohne Text, damit die Zeitgrenze fürs Ausweichen nicht greift
            else if (m.ValueKind == JsonValueKind.Object && m.TryGetProperty("thinking", out var th) && th.GetString() is { Length: > 0 }) onDelta("");
            if (doc.RootElement.TryGetProperty("done", out var done) && done.GetBoolean()) break;
        }
        return sb.ToString().Trim();
    }

    public static async Task<string> ReadSse(Stream s, Action<string> onDelta, CancellationToken ct)
    {
        var sb = new System.Text.StringBuilder(); using var rd = new StreamReader(s);
        while (await rd.ReadLineAsync(ct) is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal)) continue;
            var data = line[5..].Trim(); if (data == "[DONE]") break;
            using var doc = JsonDocument.Parse(data);
            if (doc.RootElement.TryGetProperty("choices", out var ch) && ch.GetArrayLength() > 0 && ch[0].TryGetProperty("delta", out var d) && d.TryGetProperty("content", out var c) && c.GetString() is { Length: > 0 } t) { sb.Append(t); onDelta(t); }
        }
        return sb.ToString().Trim();
    }
}

/// <summary>LM Studio, llama.cpp-Server, Jan, KoboldCpp … sprechen das OpenAI-Format unter /v1 – hier nur lokal.</summary>
public sealed class OpenAiCompatBackend(string name, string baseUrl, HttpMessageHandler? handler = null) : IStreamingKiBackend
{
    private readonly HttpClient _http = new(handler ?? new HttpClientHandler()) { BaseAddress = LocalOnly.Require(baseUrl), Timeout = TimeSpan.FromSeconds(180) };
    public string Name => name;
    public string BaseUrl => baseUrl;
    public async Task<bool> IsUpAsync(CancellationToken ct = default) => (await ModelsAsync(ct)).Count > 0;

    public async Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(1200);
            var doc = await _http.GetFromJsonAsync<JsonElement>("/v1/models", cts.Token);
            return doc.GetProperty("data").EnumerateArray().Select(m => m.GetProperty("id").GetString() ?? "").Where(n => n != "").ToList();
        }
        catch { return []; }
    }

    public async Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default)
    {
        var body = KiBackendsShared.OpenAiBody(model, false, messages);
        using var r = await _http.PostAsJsonAsync("/v1/chat/completions", body, ct);
        r.EnsureSuccessStatusCode();
        var doc = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        return doc.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";
    }

    /// <summary>Antwort Stück für Stück (Server-Sent Events) – für die Fortschrittsanzeige.</summary>
    public async Task<string> ChatStreamAsync(string model, IReadOnlyList<KiMessage> messages, Action<string> onDelta, CancellationToken ct = default)
    {
        var body = KiBackendsShared.OpenAiBody(model, true, messages);
        using var req = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions") { Content = JsonContent.Create(body) };
        using var r = await _http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct);
        r.EnsureSuccessStatusCode();
        return await KiStream.ReadSse(await r.Content.ReadAsStreamAsync(ct), onDelta, ct);
    }
}


/// <summary>KI-Dienst mit API-Schlüssel (OpenAI-Format). Bewusste Ausnahme von <see cref="LocalOnly"/>: nur HTTPS, nur genau die Adresse
/// aus <see cref="KiCatalog.Cloud"/>, nur wenn der Besitzer den Dienst eingeschaltet und einen Schlüssel gespeichert hat. Der Text verlässt dann den PC.</summary>
public sealed class CloudKiBackend : IKiFailoverBackend
{
    private readonly HttpClient _http;
    private readonly KiCloudService _svc;
    private readonly string _prefix;

    public CloudKiBackend(KiCloudService svc, string key, HttpMessageHandler? handler = null)
    {
        var u = new Uri(svc.BaseUrl.TrimEnd('/') + "/");
        if (u.Scheme != Uri.UriSchemeHttps || u.Port != 443 || KiCatalog.Cloud.All(c => c.Host != u.Host) || u.AbsolutePath.StartsWith("//", StringComparison.Ordinal))
            throw new InvalidOperationException($"Nur die bekannten KI-Dienste über HTTPS, nicht {u.Host}.");
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Schlüssel fehlt.");
        _svc = svc; _prefix = u.AbsolutePath;
        _http = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(u.GetLeftPart(UriPartial.Authority)), Timeout = TimeSpan.FromSeconds(120) };
        _http.MaxResponseContentBufferSize = 8 * 1024 * 1024;
        _http.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", key);
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("TrendoOS/1.0");
    }

    private static readonly Dictionary<(string, string), CloudKiBackend> Cache = [];
    /// <summary>Eine Verbindung je Dienst und Schlüssel (nicht bei jeder Frage neu).</summary>
    public static CloudKiBackend For(KiCloudService svc, string key) { lock (Cache) return Cache.TryGetValue((svc.Id, key), out var b) ? b : Cache[(svc.Id, key)] = new CloudKiBackend(svc, key); }

    public string Name => _svc.Name;
    public string BaseUrl => _svc.BaseUrl;
    /// <summary>Nur bei OpenRouter: Dort liefert <see cref="ModelsAsync"/> ausschließlich kostenlose Modelle. Bezahlte Dienste wechseln nie von selbst das Modell.</summary>
    public bool CanSwitchModel => _svc.Id == "openrouter";
    public async Task<bool> IsUpAsync(CancellationToken ct = default) => (await ModelsAsync(ct)).Count > 0;

    /// <summary>Prüft einen Schlüssel über dieselben Grenzen (HTTPS, fester Anbieter, keine Weiterleitung): gültig, wenn der Dienst Modelle liefert.</summary>
    /// <summary>Vom Nutzer gewähltes Modell je Dienst (z. B. OpenRouter-Textmodell aus „Kostenlose Internet-KIs“).</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> Preferred = new();

    /// <summary>C3: Frage mit Datei (Bild, Audio, Video) an ein Modell, das sie versteht. Die Datei geht dabei ins Internet.</summary>
    public async Task<string> AskWithFileAsync(string model, string question, string file, CancellationToken ct = default)
    {
        var bytes = await File.ReadAllBytesAsync(file, ct);
        if (bytes.Length > 20 * 1024 * 1024) throw new InvalidOperationException("Die Datei ist zu groß (höchstens 20 MB).");
        var ext = Path.GetExtension(file).TrimStart('.').ToLowerInvariant();
        var b64 = Convert.ToBase64String(bytes);
        object part = ext switch
        {
            "png" or "jpg" or "jpeg" or "webp" or "gif" => new { type = "image_url", image_url = new { url = $"data:image/{(ext == "jpg" ? "jpeg" : ext)};base64,{b64}" } },
            "wav" or "mp3" or "ogg" or "flac" or "m4a" => new { type = "input_audio", input_audio = new { data = b64, format = ext } },
            "mp4" or "webm" or "mov" => new { type = "video_url", video_url = new { url = $"data:video/{(ext == "mov" ? "quicktime" : ext)};base64,{b64}" } },
            _ => throw new InvalidOperationException("Dieses Dateiformat versteht die KI nicht (Bild, Audio oder Video wählen)."),
        };
        var body = new { model, stream = false, messages = new object[] { new { role = "user", content = new object[] { new { type = "text", text = question }, part } } } };
        using var r = await _http.PostAsJsonAsync(_prefix + "chat/completions", body, ct);
        r.EnsureSuccessStatusCode();
        var doc = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        return doc.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";
    }

    public static async Task<bool> ValidateAsync(KiCloudService svc, string key) { try { return (await new CloudKiBackend(svc, key).ModelsAsync()).Count > 0; } catch (ArgumentException) { return false; } }

    /// <summary>Modelle des Dienstes; das bevorzugte steht vorn (bei OpenRouter das erste kostenlose „:free“).
    /// Kostenpflichtige Dienste nur mit ihrem festen, günstigen Modell – fehlt es, wird nicht ausgewichen.</summary>
    public async Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default)
    {
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(8000);
            var doc = await _http.GetFromJsonAsync<JsonElement>(_prefix + "models", cts.Token);
            var ids = doc.GetProperty("data").EnumerateArray().Select(m => m.GetProperty("id").GetString() ?? "").Where(n => n != "").ToList();
            // OpenRouter: ausschließlich kostenlose Modelle – nie versehentlich ein kostenpflichtiges
            if (_svc.Id == "openrouter") ids = ids.Where(i => i.EndsWith(":free", StringComparison.Ordinal)).ToList();
            if (Preferred.TryGetValue(_svc.Id, out var pref) && ids.Contains(pref)) return [pref, .. ids.Where(i => i != pref)];
            var pick = _svc.DefaultModel.StartsWith(':') ? ids.FirstOrDefault(i => i.EndsWith(_svc.DefaultModel, StringComparison.Ordinal))
                : ids.FirstOrDefault(i => i == _svc.DefaultModel || i == "models/" + _svc.DefaultModel);
            if (pick is null) return _svc.FreeTier ? ids : [];
            return [pick, .. ids.Where(i => i != pick)];
        }
        catch { return []; }
    }

    public async Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default)
    {
        var body = new { model, stream = false, messages = messages.Select(m => new { role = m.Role, content = m.Content }).ToArray() };
        using var r = await _http.PostAsJsonAsync(_prefix + "chat/completions", body, ct);
        if (_svc.Id == "openrouter" && r.StatusCode is System.Net.HttpStatusCode.TooManyRequests or System.Net.HttpStatusCode.ServiceUnavailable or System.Net.HttpStatusCode.BadGateway or System.Net.HttpStatusCode.NotFound)
        {
            var detail = await r.Content.ReadAsStringAsync(ct);
            var limit = r.StatusCode == System.Net.HttpStatusCode.TooManyRequests && (detail.Contains("free-models-per", StringComparison.OrdinalIgnoreCase)
                || (r.Headers.TryGetValues("X-RateLimit-Remaining", out var left) && left.FirstOrDefault() == "0"));
            throw new KiModelBusyException(limit ? "Grenze für kostenlose Anfragen erreicht" : $"Modell gerade nicht verfügbar ({(int)r.StatusCode})", limit);
        }
        r.EnsureSuccessStatusCode();
        var doc = await r.Content.ReadFromJsonAsync<JsonElement>(ct);
        return doc.GetProperty("choices")[0].GetProperty("message").GetProperty("content").GetString()?.Trim() ?? "";
    }
}

/// <summary>Grafikspeicher-Regel (04.11.2026): die Text-KI hält ihr Modell nur kurz nach der letzten Frage im Speicher (Ollama-Vorgabe wären 5 Minuten).</summary>
public static class KiBackendsShared
{
    public const string OllamaKeepAlive = "2m";

    /// <summary>Kontextfenster für Ollama. Ohne Angabe nutzt Ollama nur 4096 Token; lange Anweisungen (z. B. Webdesign-Aktionen, etwa 2500 Token)
    /// lassen dann kaum Platz für die Antwort, sie bricht mitten im JSON ab. Zwei feste Stufen, damit das Modell nicht bei jeder Anfrage neu lädt;
    /// geschätzt mit drei Zeichen je Token und 4096 Token Platz für Antwort und Überlegung.</summary>
    public static int OllamaContext(IEnumerable<KiMessage> messages) => messages.Sum(m => m.Content.Length + (m.Images?.Count ?? 0) * 4500) / 3 + 4096 <= 8192 ? 8192 : 16384; // T-0734: ein Bild belegt grob 1500 Token

    /// <summary>T-0829b: Temperatur und Antwortlänge für die laufende Frage (KI-Modelle vergleichen). Gilt nur im Ablauf, der es setzt – alle anderen Fragen bleiben bei den Vorgaben des Modells.</summary>
    public sealed record Tuning(double? Temperature, int? MaxTokens);
    static readonly AsyncLocal<Tuning?> CurrentTuning = new();
    public static Tuning? Tune { get => CurrentTuning.Value; set => CurrentTuning.Value = value; }

    public static Dictionary<string, object> OllamaOptions(IReadOnlyList<KiMessage> messages)
    {
        var o = new Dictionary<string, object> { ["num_ctx"] = OllamaContext(messages) };
        if (Tune?.Temperature is { } t) o["temperature"] = t;
        if (Tune?.MaxTokens is { } n) o["num_predict"] = n;
        return o;
    }

    public static Dictionary<string, object> OpenAiBody(string model, bool stream, IReadOnlyList<KiMessage> messages)
    {
        var o = new Dictionary<string, object> { ["model"] = model, ["stream"] = stream, ["messages"] = OpenAiMessages(messages) };
        if (Tune?.Temperature is { } t) o["temperature"] = t;
        if (Tune?.MaxTokens is { } n) o["max_tokens"] = n;
        return o;
    }

    /// <summary>T-0734: Nachrichten im Ollama-Format; Bilder als „images“ (Base64) an der Nachricht.</summary>
    public static object[] OllamaMessages(IEnumerable<KiMessage> messages) => [.. messages.Select(m => m.Images is { Count: > 0 } img
        ? (object)new { role = m.Role, content = m.Content, images = img }
        : new { role = m.Role, content = m.Content })];

    /// <summary>T-0734: Nachrichten im OpenAI-Format; Bilder als „image_url“ mit data-Adresse (nur lokale Server, siehe <see cref="LocalOnly"/>).</summary>
    public static object[] OpenAiMessages(IEnumerable<KiMessage> messages) => [.. messages.Select(m => m.Images is { Count: > 0 } img
        ? (object)new { role = m.Role, content = new object[] { new { type = "text", text = m.Content } }.Concat(img.Select(b => (object)new { type = "image_url", image_url = new { url = $"data:{ImageMime(b)};base64,{b}" } })).ToArray() }
        : new { role = m.Role, content = m.Content })];

    /// <summary>Gegenprüfung T-0734: Bildtyp aus den ersten Bytes der Base64-Daten (Anhänge sind vorher auf PNG oder JPG gebracht, siehe <see cref="KiAttachments.Load"/>).</summary>
    public static string ImageMime(string base64)
    {
        var head = base64.Length > 24 ? base64[..24] : base64;
        head = head[..(head.Length / 4 * 4)];
        try { return KiAttachments.ImageMime(Convert.FromBase64String(head)) ?? "image/png"; }
        catch (FormatException) { return "image/png"; }
    }
}

/// <summary>Ein Schritt beim Laden eines Ollama-Modells: Zustand („pulling …“, „verifying sha256 digest“, „success“), Schicht und Bytes.</summary>
public sealed record OllamaPullStep(string Status, string? Digest, long Completed, long Total)
{
    public int Percent => Total > 0 ? (int)Math.Clamp(Completed * 100 / Total, 0, 100) : 0;
}
