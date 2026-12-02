using System.Net;
using System.Net.Sockets;
using System.Text;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0807 (Wackler 4): <c>W4_X06_Ui.Live</c> scheiterte bei HTTP 403 (GitHub-Bremse ohne Anmeldung). Jetzt unterscheidet
/// <see cref="MainWindow.OssSearchHttp"/> die echte Bremse (429; 403 mit <c>x-ratelimit-remaining: 0</c>, <c>Retry-After</c> oder „rate limit“) von
/// anderen Antworten und nennt die Wartezeit. Geprüft mit einem echten HTTP-Server auf 127.0.0.1 (eigener TCP-Server, die Anfrage geht über
/// HttpClient wirklich über das Netz-Protokoll; nur das Ziel ist umgeleitet). Der Live-Test überspringt nur bei <see cref="GitHubBremseException"/>.</summary>
public class T0807GitHubBremse
{
    /// <summary>Minimaler HTTP/1.1-Server: beantwortet jede Anfrage mit der vorgegebenen Antwort und merkt sich die Anfragezeile.</summary>
    sealed class LokalerServer : IDisposable
    {
        readonly TcpListener _l = new(IPAddress.Loopback, 0);
        readonly CancellationTokenSource _cts = new();
        public string? Anfrage;
        public int Port => ((IPEndPoint)_l.LocalEndpoint).Port;
        public LokalerServer(int status, string grund, string body, params (string Name, string Wert)[] kopf)
        {
            _l.Start();
            _ = Task.Run(async () =>
            {
                while (!_cts.IsCancellationRequested)
                {
                    using var c = await _l.AcceptTcpClientAsync(_cts.Token);
                    var s = c.GetStream(); var buf = new byte[8192]; var sb = new StringBuilder();
                    while (!sb.ToString().Contains("\r\n\r\n")) { var n = await s.ReadAsync(buf, _cts.Token); if (n == 0) break; sb.Append(Encoding.ASCII.GetString(buf, 0, n)); }
                    Anfrage = sb.ToString().Split("\r\n")[0];
                    var b = Encoding.UTF8.GetBytes(body);
                    var head = $"HTTP/1.1 {status} {grund}\r\nContent-Type: application/json; charset=utf-8\r\nContent-Length: {b.Length}\r\nConnection: close\r\n"
                        + string.Concat(kopf.Select(k => $"{k.Name}: {k.Wert}\r\n")) + "\r\n";
                    await s.WriteAsync(Encoding.ASCII.GetBytes(head), _cts.Token); await s.WriteAsync(b, _cts.Token);
                }
            });
        }
        /// <summary>HttpClient, dessen Anfragen (an api.github.com) zu diesem Server gehen – Pfad und Abfrage bleiben.</summary>
        public HttpClient Client() => new(new Umleitung(Port) { InnerHandler = new HttpClientHandler() }) { Timeout = TimeSpan.FromSeconds(10) };
        public void Dispose() { _cts.Cancel(); _l.Stop(); }
    }

    sealed class Umleitung(int port) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage r, CancellationToken ct)
        {
            r.RequestUri = new UriBuilder(r.RequestUri!) { Scheme = "http", Host = "127.0.0.1", Port = port }.Uri;
            return base.SendAsync(r, ct);
        }
    }

    static async Task<Exception?> Suche(LokalerServer s)
    {
        using var http = s.Client();
        try { await MainWindow.OssSearchHttp(http, "avalonia", ct: TestContext.Current.CancellationToken); return null; }
        catch (Exception e) { return e; }
    }

    [Fact(DisplayName = "T-0807 X-06: 403 mit x-ratelimit-remaining 0 → Bremse mit Wartezeit aus x-ratelimit-reset (lokaler Server)")]
    public async Task Rest_null_mit_reset()
    {
        var reset = DateTimeOffset.UtcNow.AddMinutes(7).AddSeconds(30).ToUnixTimeSeconds();
        using var s = new LokalerServer(403, "Forbidden", """{"message":"API rate limit exceeded for 127.0.0.1."}""", ("x-ratelimit-limit", "60"), ("x-ratelimit-remaining", "0"), ("x-ratelimit-reset", reset.ToString()));
        var e = Assert.IsType<GitHubBremseException>(await Suche(s));
        Assert.StartsWith("GET /search/repositories?", s.Anfrage);
        Assert.InRange(e.Warten!.Value.TotalMinutes, 6.5, 8);
        Assert.Contains("in 8 Minuten", e.Message); Assert.Contains("bremst", e.Message);
        Assert.Contains("Versuch es in 8 Minuten", FriendlyError.Say(e)); // so steht es in der Oberfläche
    }

    [Fact(DisplayName = "T-0807 X-06: 429 mit Retry-After 120 → Bremse, „in 2 Minuten“ (lokaler Server)")]
    public async Task Status_429_retry_after()
    {
        using var s = new LokalerServer(429, "Too Many Requests", """{"message":"You have exceeded a secondary rate limit."}""", ("Retry-After", "120"));
        var e = Assert.IsType<GitHubBremseException>(await Suche(s));
        Assert.Equal(TimeSpan.FromSeconds(120), e.Warten);
        Assert.Contains("in 2 Minuten", e.Message);
    }

    [Fact(DisplayName = "T-0807 X-06: 403 mit „secondary rate limit“ ohne Kopfzeilen → Bremse ohne Zeitangabe (lokaler Server)")]
    public async Task Sekundaere_bremse_ohne_zeit()
    {
        using var s = new LokalerServer(403, "Forbidden", """{"message":"You have exceeded a secondary rate limit. Please wait a few minutes before you try again."}""");
        var e = Assert.IsType<GitHubBremseException>(await Suche(s));
        Assert.Null(e.Warten); Assert.Contains("in ein paar Minuten", e.Message);
    }

    [Fact(DisplayName = "T-0807 X-06: anderes 403 (ohne Bremsen-Hinweis) ist KEINE Bremse – der Live-Test bliebe rot (lokaler Server)")]
    public async Task Anderes_403_keine_bremse()
    {
        using var s = new LokalerServer(403, "Forbidden", """{"message":"Repository access blocked"}""", ("x-ratelimit-remaining", "57"));
        var e = await Suche(s);
        Assert.IsType<InvalidOperationException>(e); Assert.IsNotType<GitHubBremseException>(e);
        Assert.Contains("HTTP 403", e!.Message);
    }

    [Fact(DisplayName = "T-0807 X-06: kaputte Antwort (200, kein JSON) ist KEINE Bremse – Fehler bleibt (lokaler Server)")]
    public async Task Kaputte_antwort_bleibt_fehler()
    {
        using var s = new LokalerServer(200, "OK", "<html>kaputt</html>");
        var e = await Suche(s);
        Assert.NotNull(e); Assert.IsNotType<GitHubBremseException>(e);
    }

    [Fact(DisplayName = "T-0807 X-06: gültige Antwort (lokaler Server) liefert die Treffer wie bisher")]
    public async Task Gueltige_antwort()
    {
        using var s = new LokalerServer(200, "OK", """{"total_count":1,"items":[{"full_name":"a/b","description":"x","html_url":"https://github.com/a/b","clone_url":"https://github.com/a/b.git","stargazers_count":5,"license":{"spdx_id":"MIT"},"language":"C#","pushed_at":"2026-11-01T10:00:00Z"}]}""");
        using var http = s.Client();
        var hits = await MainWindow.OssSearchHttp(http, "avalonia", ct: TestContext.Current.CancellationToken);
        var h = Assert.Single(hits); Assert.Equal("a/b", h.FullName); Assert.Equal("MIT", h.LicenseId);
    }

    [Fact(DisplayName = "T-0807 X-06: Wartezeit aus Retry-After als Datum und aus vergangenem Reset (0), Meldung „in einer Minute“")]
    public void Wartezeit_regeln()
    {
        var jetzt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        Assert.Equal(TimeSpan.FromMinutes(3), GitHubBremse.Wartezeit(n => n == "retry-after" ? "Wed, 02 Dec 2026 10:03:00 GMT" : null, jetzt));
        Assert.Equal(TimeSpan.Zero, GitHubBremse.Wartezeit(n => n == "x-ratelimit-reset" ? jetzt.AddSeconds(-5).ToUnixTimeSeconds().ToString() : null, jetzt));
        Assert.Contains("in einer Minute", GitHubBremse.Meldung(TimeSpan.FromSeconds(20)));
        Assert.False(GitHubBremse.Ist(500, _ => null, "rate limit")); Assert.False(GitHubBremse.Ist(404, _ => "0", null));
    }

    [Fact(DisplayName = "T-0807 Gegenprüfung S2: unsinnige Wartezeiten – riesige Zahlen werden auf 24 h geklemmt, „1.5“ ist keine Angabe, Datum nur im HTTP-Format (RFC 1123)")]
    public void Wartezeit_grenzfaelle()
    {
        var jetzt = new DateTimeOffset(2026, 12, 2, 10, 0, 0, TimeSpan.Zero);
        Func<string, string?> K(string name, string wert) => n => n == name ? wert : null;
        Assert.Equal(TimeSpan.FromHours(24), GitHubBremse.Wartezeit(K("retry-after", "99999999999999"), jetzt));
        Assert.Equal(TimeSpan.FromHours(24), GitHubBremse.Wartezeit(K("x-ratelimit-reset", "99999999999999"), jetzt));
        Assert.Equal(TimeSpan.FromHours(24), GitHubBremse.Wartezeit(K("x-ratelimit-reset", "900000000000"), jetzt));
        Assert.Equal(TimeSpan.FromHours(24), GitHubBremse.Wartezeit(K("retry-after", "99999999999999999999999"), jetzt)); // zu groß für long
        Assert.Null(GitHubBremse.Wartezeit(K("retry-after", "1.5"), jetzt));
        Assert.Null(GitHubBremse.Wartezeit(K("retry-after", "-5"), jetzt));
        Assert.Null(GitHubBremse.Wartezeit(K("retry-after", "2026-12-02 10:05"), jetzt)); // kein HTTP-Datum
        Assert.Equal(TimeSpan.FromMinutes(5), GitHubBremse.Wartezeit(K("retry-after", "Wed, 02 Dec 2026 10:05:00 GMT"), jetzt));
        Assert.Equal(TimeSpan.Zero, GitHubBremse.Wartezeit(K("retry-after", "0"), jetzt));
        Assert.Contains("in 1440 Minuten", GitHubBremse.Meldung(GitHubBremse.Wartezeit(K("x-ratelimit-reset", "900000000000"), jetzt)));
        Assert.DoesNotContain("2147483647", GitHubBremse.Meldung(TimeSpan.MaxValue));
    }
}
