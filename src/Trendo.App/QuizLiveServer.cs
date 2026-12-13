using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829d (QZ-15): kleiner Server für das Live-Spiel. Lauscht nur auf der gewählten Adresse im eigenen Heimnetz (oder 127.0.0.1), kennt genau eine Seite und drei Anfragen
/// (beitreten, zustand, antwort), liefert keine Dateien und speichert nichts. Ablauf und Regeln: <see cref="QuizLive"/>.</summary>
public sealed class QuizLiveServer : IDisposable
{
    const int MaxBody = 16_384;
    readonly TcpListener _l; readonly CancellationTokenSource _cts = new(); readonly SemaphoreSlim _gleichzeitig = new(80); readonly byte[] _seite;
    public QuizLive Spiel { get; }
    public IPAddress Adresse { get; }
    public int Port => ((IPEndPoint)_l.LocalEndpoint).Port;
    readonly int _port;
    public string Url => $"http://{Adresse}:{_port}/";

    public QuizLiveServer(QuizLive spiel, IPAddress adresse)
    {
        if (!FolderShare.IsPrivateLan(adresse) && !IPAddress.IsLoopback(adresse)) throw new InvalidOperationException("Das Live-Spiel geht nur im eigenen Heimnetz.");
        Spiel = spiel; Adresse = adresse; _seite = Encoding.UTF8.GetBytes(QuizLive.Seite(spiel.Quiz.Titel));
        _l = new TcpListener(adresse, 0); _l.Start(); _port = Port; _ = Task.Run(LoopAsync);
    }

    async Task LoopAsync()
    {
        while (!_cts.IsCancellationRequested)
        {
            TcpClient c;
            try { await _gleichzeitig.WaitAsync(_cts.Token); c = await _l.AcceptTcpClientAsync(_cts.Token); }
            catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException or SocketException or InvalidOperationException) { return; }
            _ = Task.Run(async () => { try { await AnswerAsync(c); } finally { _gleichzeitig.Release(); } });
        }
    }

    async Task AnswerAsync(TcpClient c)
    {
        using (c)
        {
            try
            {
                using var frist = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token); frist.CancelAfter(TimeSpan.FromSeconds(8));
                var st = c.GetStream(); var buf = new byte[8192 + MaxBody]; var n = 0; var kopfEnde = -1;
                while (kopfEnde < 0 && n < 8192) { var r = await st.ReadAsync(buf.AsMemory(n, 8192 - n), frist.Token); if (r == 0) return; n += r; kopfEnde = buf.AsSpan(0, n).IndexOf("\r\n\r\n"u8); }
                if (kopfEnde < 0) { await Send(st, "431 Request Header Fields Too Large", Fehler("Anfrage zu groß."), frist.Token); return; }
                var zeilen = Encoding.ASCII.GetString(buf, 0, kopfEnde).Split("\r\n"); var erste = zeilen[0].Split(' ');
                string? Kopf(string name) { var h = zeilen.Skip(1).Where(z => z.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)).ToList(); return h.Count == 1 ? h[0][(name.Length + 1)..].Trim() : null; }
                // Nur unter der eigenen Adresse antworten: eine fremde Webseite kann den Server sonst über einen eigenen Namen ansprechen
                if (Kopf("Host") is not { } host || host != $"{Adresse}:{_port}") { await Send(st, "421 Misdirected Request", Fehler("Falsche Adresse."), frist.Token); return; }
                if (erste is ["GET", "/", ..]) { await Send(st, "200 OK", _seite, frist.Token, "text/html; charset=utf-8"); return; }
                if (erste.Length < 2 || erste[0] != "POST") { await Send(st, "404 Not Found", Fehler("Nicht gefunden."), frist.Token); return; }
                if (Kopf("Content-Type")?.StartsWith("application/json", StringComparison.OrdinalIgnoreCase) != true || !int.TryParse(Kopf("Content-Length"), out var len) || len is < 0 or > MaxBody) { await Send(st, "400 Bad Request", Fehler("Anfrage nicht lesbar."), frist.Token); return; }
                var ab = kopfEnde + 4; while (n - ab < len) { var r = await st.ReadAsync(buf.AsMemory(n, ab + len - n), frist.Token); if (r == 0) return; n += r; }
                string status; JsonObject antwort;
                try
                {
                    var o = JsonNode.Parse(buf.AsSpan(ab, len)) as JsonObject ?? throw new JsonException(); string T(string k) => o[k]?.GetValueKind() == JsonValueKind.String ? o[k]!.GetValue<string>() : "";
                    status = "200 OK";
                    switch (erste[1])
                    {
                        case "/beitreten": antwort = new() { ["schluessel"] = Spiel.Beitreten(T("code"), T("name"), ((IPEndPoint)c.Client.RemoteEndPoint!).Address.ToString()) }; break;
                        case "/zustand": antwort = Spiel.Zustand(T("schluessel")); break;
                        case "/antwort": Spiel.Antworten(T("schluessel"), o); antwort = new() { ["ok"] = true }; break;
                        default: status = "404 Not Found"; antwort = new() { ["fehler"] = "Nicht gefunden." }; break;
                    }
                }
                catch (KeyNotFoundException e) { status = "404 Not Found"; antwort = new() { ["fehler"] = e.Message }; }
                catch (InvalidOperationException e) { status = "409 Conflict"; antwort = new() { ["fehler"] = e.Message }; }
                catch (Exception e) when (e is JsonException or FormatException or ArgumentException) { status = "400 Bad Request"; antwort = new() { ["fehler"] = "Anfrage nicht lesbar." }; }
                await Send(st, status, Encoding.UTF8.GetBytes(antwort.ToJsonString()), frist.Token);
            }
            catch (Exception e) when (e is IOException or OperationCanceledException or SocketException or ObjectDisposedException) { } // Gerät weg oder zu langsam – das Spiel läuft weiter
        }
    }

    static byte[] Fehler(string t) => Encoding.UTF8.GetBytes(new JsonObject { ["fehler"] = t }.ToJsonString());
    static async Task Send(NetworkStream s, string status, byte[] body, CancellationToken ct, string type = "application/json; charset=utf-8")
    {
        var h = $"HTTP/1.1 {status}\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nX-Frame-Options: DENY\r\nReferrer-Policy: no-referrer\r\n"
              + "Content-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; script-src 'unsafe-inline'; img-src data:; connect-src 'self'; base-uri 'none'; form-action 'none'\r\nConnection: close\r\n\r\n";
        await s.WriteAsync(Encoding.ASCII.GetBytes(h), ct); await s.WriteAsync(body, ct);
    }

    bool _weg;
    public void Dispose() { if (_weg) return; _weg = true; _cts.Cancel(); try { _l.Stop(); } catch (SocketException) { } }
}
