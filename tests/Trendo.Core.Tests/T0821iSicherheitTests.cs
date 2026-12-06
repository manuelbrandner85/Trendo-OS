using Trendo.Core.Sys.Aufraeumen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821i: Nachprüfung der Schwärzung (Sicherheitsprüfung von T-0821a, Befund 3). Lieber zu viel schwärzen als zu wenig:
/// <c>Authorization</c> verliert den ganzen Wert bis zum Zeilenende, Adressen mit Zugangsdaten bis zum letzten „@“ – auch mit leerem Namen.</summary>
public class T0821iSicherheit
{
    [Theory(DisplayName = "T-0821i Sicherheit 3: Authorization – für jedes Schema der ganze Wert, auch mit Kommas, Anführungszeichen, . + / und AWS4-Feldern")]
    [InlineData("Authorization: Digest username=\"erika\", realm=\"x\", nonce=\"n1\", response=\"6629fae49393a05397450978507c4ef1\", opaque=\"o9\"", new[] { "erika", "6629fae49393a05397450978507c4ef1", "o9" })]
    [InlineData("Authorization: AWS4-HMAC-SHA256 Credential=AKIDEXAMPLE/20261206/eu-central-1/s3/aws4_request, SignedHeaders=host;x-amz-date, Signature=fe5f80f77d5fa3beca038a248ff027d0445342fe2855ddc963176630326f1024", new[] { "AKIDEXAMPLE", "fe5f80f77d5fa3beca038a248ff027d0445342fe2855ddc963176630326f1024", "SignedHeaders=host" })]
    [InlineData("Authorization: Token abc.def+ghi/jkl=", new[] { "abc.def+ghi/jkl", "def+ghi" })]
    [InlineData("Authorization: SSWS 00a.b+c/d_e-f.g+h/i", new[] { "00a.b+c/d_e-f.g+h/i", "c/d_e" })]
    [InlineData("Proxy-Authorization: Negotiate YIIGhgYGKwYBBQUCoIIGejCCBnag, mechListMIC=\"x9y8\"", new[] { "YIIGhgYGKwYBBQUCoIIGejCCBnag", "x9y8" })]
    [InlineData("\"Authorization\": \"Bearer a.b+c/d=\", \"weiter\": 1", new[] { "a.b+c/d" })]
    [InlineData("headers['Authorization'] = 'ApiKey k1.k2/k3+k4'", new[] { "k1.k2/k3+k4", "k2/k3" })]
    public void Authorization_ganzer_wert(string eingabe, string[] geheim)
    {
        var t = KiSchwaerzen.Text(eingabe);
        foreach (var g in geheim) Assert.DoesNotContain(g, t, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(KiSchwaerzen.Ersatz, t);
        Assert.Contains("Authorization", t, StringComparison.Ordinal); // der Sinn (welche Kopfzeile) bleibt lesbar
    }

    [Theory(DisplayName = "T-0821i Sicherheit 3: Zugangsdaten in Adressen – leerer Name, Passwort mit @ und /, gierig bis zum letzten @")]
    [InlineData("Verbunden mit redis://:pw@localhost:6379/0", new[] { "pw@", ":pw" }, "localhost:6379")]
    [InlineData("Abruf https://u:p@ss/w@host/x fehlgeschlagen", new[] { "p@ss", "ss/w", "u:p" }, "host/x")]
    [InlineData("amqp://:geheim@ss@rabbit.local/vh", new[] { "geheim", "ss@" }, "rabbit.local/vh")]
    [InlineData("ftp://:@server.example", new[] { "://:@" }, "server.example")]
    [InlineData("https://name:pass%40wort@example.org/pfad", new[] { "pass%40wort", "name:" }, "example.org/pfad")]
    public void Adressen_mit_zugangsdaten(string eingabe, string[] geheim, string bleibt)
    {
        var t = KiSchwaerzen.Text(eingabe);
        foreach (var g in geheim) Assert.DoesNotContain(g, t, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(KiSchwaerzen.Ersatz + "@", t);
        Assert.Contains(bleibt, t, StringComparison.Ordinal); // Rechner und Pfad bleiben lesbar
    }

    [Fact(DisplayName = "T-0821i Sicherheit 3: Gegenprobe – Adressen ohne Zugangsdaten und Text ohne Authorization bleiben unverändert")]
    public void Gegenprobe_ohne_geheimnis()
    {
        const string s = "Abruf https://example.org/pfad?x=1 in 120 ms, Autor: Kernel-Power, Basic Einstellungen";
        Assert.Equal(s, KiSchwaerzen.Text(s));
    }
}
