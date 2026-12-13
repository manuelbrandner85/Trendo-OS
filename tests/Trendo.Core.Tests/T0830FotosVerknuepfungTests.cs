using System.Text;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830 (5 bis 7): Brief mit Schrift von rechts nach links, Fotos samt Seitendateien, Verknüpfungen. Der echte Papierkorb und das Netz werden nie benutzt.</summary>
public class T0830FotosVerknuepfungTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0830-kern-" + Guid.NewGuid().ToString("N")[..10]); readonly AuditLog _audit;
    public T0830FotosVerknuepfungTests() { Directory.CreateDirectory(_dir); _audit = new AuditLog(Path.Combine(_dir, "daten", "audit.jsonl")); }
    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_dir, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_dir, true); GC.SuppressFinalize(this);
    }
    string P(params string[] rel) => Path.Combine([_dir, .. rel]);
    string Datei(string inhalt, params string[] rel) { var f = P(rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, inhalt); return f; }
    string Foto(params string[] rel) { var f = Datei("", rel); File.WriteAllBytes(f, [0xFF, 0xD8, .. Encoding.UTF8.GetBytes(string.Join("/", rel)), 0xFF, 0xD9]); File.SetLastWriteTime(f, new DateTime(2025, 7, 14)); return f; }

    // ---------- 5 ----------

    [Theory(DisplayName = "T-0830 (5) Brief: Arabisch und Hebräisch im PDF gesperrt, mit Grund und ohne Datei; die Word-Datei geht; gewöhnlicher Text geht weiter")]
    [InlineData("مرحبا", "")]
    [InlineData("", "שלום עולם")]
    public void Brief_von_rechts(string text, string empfaenger)
    {
        var d = new LetterDraft { Subject = "Betreff", Body = "Hallo " + text, Recipient = "Muster\n" + empfaenger, SenderName = "Muster" }; var pdf = P("b.pdf");
        Assert.Contains("von rechts nach links", Assert.Throws<InvalidOperationException>(() => LetterPdf.Write(d, pdf)).Message); Assert.False(File.Exists(pdf));
        Letters.WriteDocx(d, P("b.docx")); Assert.True(File.Exists(P("b.docx")));
        d.Body = "Hallo 日本 😀"; d.Recipient = "Muster"; LetterPdf.Write(d, pdf); Assert.True(File.Exists(pdf));
    }
}
