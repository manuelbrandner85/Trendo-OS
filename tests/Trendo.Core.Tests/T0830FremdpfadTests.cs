using System.IO.Pipes;
using System.Text.Json.Nodes;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830: Pfade aus Dokumenten, die auf einen anderen Rechner zeigen, fasst Trendo nicht an – auch nicht, um nach der Datei zu fragen.
/// Nachweis über eine Pipe auf diesem PC, nie über ein Netz.</summary>
public class T0830_Fremdpfad
{
    sealed class Falle : IDisposable
    {
        readonly NamedPipeServerStream _p; readonly string _n; public string Pfad { get; }
        public Falle(string endung) { var n = _n = "trendo-t0830-" + Guid.NewGuid().ToString("N") + endung; _p = new(n, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous); _ = _p.WaitForConnectionAsync(); Pfad = @"\\.\pipe\" + n; }
        public bool Zu { get { using var c = new NamedPipeClientStream(".", _n, PipeDirection.InOut); try { c.Connect(0); return false; } catch (TimeoutException) { return true; } } }
        public void Dispose() => _p.Dispose();
    }

    [Theory(DisplayName = "T-0830 Fremdpfad: Schreibweisen eines Pfads auf einen anderen Rechner werden erkannt")]
    [InlineData(@"\\rechner\bilder\a.png", true)] [InlineData("//rechner/bilder/a.png", true)] [InlineData(@"\/rechner/bilder\a.png", true)] [InlineData(@"\\rechner", true)]
    [InlineData(@"\\?\UNC\rechner\bilder\a.png", true)] [InlineData(@"\\.\pipe\x", true)] [InlineData(@"\??\UNC\rechner\x", true)] [InlineData("file://rechner/bilder/a.png", true)] [InlineData("  \"\\\\rechner\\bilder\\a.png\"", true)] [InlineData(@"\\\rechner\bilder", true)]
    [InlineData(@"C:\Bilder\a.png", false)] [InlineData("file:///C:/Bilder/a.png", false)] [InlineData("https://beispiel.de/a.png", false)] [InlineData("// Kommentar im Text", false)] [InlineData("Text mit \\\\rechner\\x mittendrin", false)] [InlineData("", false)] [InlineData(@"\(x^2\)", false)] [InlineData("//Zeile 1\nZeile 2", false)]
    public void Form(string text, bool fremd) => Assert.Equal(fremd, Fremdpfad.IstFremd(text));

    [Fact(DisplayName = "T-0830 Fremdpfad: nach dem Laden gesperrt, beim Speichern unverändert in der Datei; Ändern, Projektdaten, Rückgängig und Notsicherung bleiben sicher")]
    public void Dokument()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0830-"); using var falle = new Falle(".png");
        try
        {
            var f = Path.Combine(dir.FullName, "x.tdoc"); var lokal = Path.Combine(dir.FullName, "a.png");
            File.WriteAllText(f, new JsonObject { ["format"] = "tdoc", ["version"] = 1, ["studio"] = "S", ["title"] = "T", ["data"] = new JsonObject { ["image"] = falle.Pfad, ["liste"] = new JsonArray(falle.Pfad, new JsonObject { ["file"] = falle.Pfad }, lokal), ["text"] = "// bleibt" } }.ToJsonString());
            var d = ProgramDocument.Load(f); Assert.Equal(3, d.Gesperrt.Count); Assert.False(d.Dirty); Assert.Equal(lokal, (string?)d.List("liste")[2]); Assert.Equal("// bleibt", d.Text("text"));
            Assert.False(File.Exists(d.Text("image"))); Assert.StartsWith(Fremdpfad.Marke, d.Text("image")); // ein Programm, das gar nicht prüft
            Assert.False(Fremdpfad.Da(d.Text("image"))); Assert.Contains("anderen Rechner", Fremdpfad.Grund(d.Text("image")));
            d.Edit("x", o => o["neu"] = falle.Pfad); Assert.StartsWith(Fremdpfad.Marke, d.Text("neu")); d.Undo(); d.Redo(); Assert.StartsWith(Fremdpfad.Marke, d.Text("neu"));
            var sicherung = d.Autosave(dir.FullName)!; Assert.DoesNotContain(Fremdpfad.Marke, File.ReadAllText(sicherung)); Assert.StartsWith(Fremdpfad.Marke, ProgramDocument.Restore(sicherung).Text("image"));
            d.Save(); var roh = JsonNode.Parse(File.ReadAllText(f))!["data"]!; Assert.Equal(falle.Pfad, (string?)roh["image"]); Assert.Equal(falle.Pfad, (string?)roh["neu"]); Assert.Equal(falle.Pfad, (string?)roh["liste"]![1]!["file"]);
            d.ReplaceData($$"""{"image":"{{falle.Pfad.Replace("\\", "\\\\")}}"}"""); Assert.StartsWith(Fremdpfad.Marke, d.Text("image")); Assert.False(falle.Zu);
        }
        finally { dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0830 Fremdpfad: Töne und Bilder im Dokument (Base64), die zufällig mit // anfangen, sind kein Pfad; ein echter Pfad im selben Feld schon")]
    public void Rohdaten()
    {
        var ton = Convert.ToBase64String([0xFF, 0xFF, 0x7A, .. Enumerable.Range(0, 300).Select(i => (byte)i)]); Assert.StartsWith("//", ton); Assert.True(Fremdpfad.IstFremd(ton));
        var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => o["klang"] = new JsonObject { ["daten"] = new JsonArray(ton), ["png"] = ton }); Assert.Empty(d.Gesperrt); Assert.Equal(ton, (string?)d.Data["klang"]!["daten"]![0]);
        d.Edit("x", o => o["klang"]!["daten"]![0] = "//rechner/bilder/a.wav"); Assert.Single(d.Gesperrt);
    }

    [Fact(DisplayName = "T-0830 Fremdpfad: selbst gewählte Netzorte gehen weiter, je Rechner und Freigabe, auch nach einem Neustart")]
    public void Vertrauen()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0830-"); var ort = "trendo-t0830-" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            var merk = Path.Combine(dir.FullName, "netzorte.txt"); Fremdpfad.Laden(merk); var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => { o["a"] = $@"\\{ort}\bilder\a.png"; o["b"] = $@"\\{ort}\anderes\b.png"; }); Assert.Equal(2, d.Gesperrt.Count);
            Fremdpfad.Vertrauen($"//{ort.ToUpperInvariant()}/Bilder/unter/c.png"); d.PfadePruefen(); Assert.Equal($@"\\{ort}\bilder\a.png", d.Text("a")); Assert.StartsWith(Fremdpfad.Marke, d.Text("b"));
            Fremdpfad.Vertrauen(@"\\.\pipe\x"); Fremdpfad.Vertrauen(@"C:\x"); Assert.Single(File.ReadAllLines(merk)); // Geräte lassen sich nicht freigeben
            Fremdpfad.Laden(Path.Combine(dir.FullName, "leer.txt")); Assert.NotNull(Fremdpfad.Grund($@"\\{ort}\bilder\a.png")); Fremdpfad.Laden(merk); Assert.Null(Fremdpfad.Grund($@"\\{ort}\bilder\a.png"));
            Assert.NotNull(Fremdpfad.Grund($@"\\{ort}\bilder\..\..\fremd\x")); // „..“ verlässt die Freigabe nicht unbemerkt
        }
        finally { Fremdpfad.Laden(""); dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0830 Brief: PDF und DOCX fassen Foto und Unterschrift auf einem anderen Rechner nicht an")]
    public void Brief()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0830-"); using var foto = new Falle(".png"); using var sig = new Falle(".png");
        try
        {
            var d = new LetterDraft { Subject = "Betreff", Body = "Text", Salutation = "Guten Tag,", SenderName = "Muster", Recipient = "Muster", Photo = foto.Pfad, SignatureFile = sig.Pfad }; d.Header = "band";
            d.Photo = foto.Pfad; LetterPdf.Write(d, Path.Combine(dir.FullName, "b.pdf")); Letters.WriteDocx(d, Path.Combine(dir.FullName, "b.docx")); Assert.False(foto.Zu); Assert.False(sig.Zu); Assert.Equal(foto.Pfad, d.Photo);
        }
        finally { dir.Delete(true); }
    }

    [Theory(DisplayName = "T-0830 Pfadprüfung: jede Schreibweise für Netz, Gerät und Datenstrom wird überall gleich abgewiesen, ohne die Datei anzufassen")]
    [InlineData(@"\\server\x\a.png")] [InlineData("//server/x/a.png")] [InlineData(@"/\server\x\a.png")] [InlineData(@"\/server/x/a.png")] [InlineData(@"\\?\UNC\server\x\a.png")] [InlineData(@"//?/UNC/server/x/a.png")]
    [InlineData(@"\\.\pipe\a.png")] [InlineData(@"\\.\UNC\server\x\a.png")] [InlineData(@"\\.\C:\a.png")] [InlineData(@"\??\UNC\server\x\a.png")] [InlineData(@"\??\C:\a.png")] [InlineData(@"/??/UNC/server/x/a.png")] [InlineData(@"\??/UNC/server/a.png")]
    [InlineData("file:///C:/a.png")] [InlineData("file://server/x/a.png")] [InlineData(@"file:\\server\x\a.png")] [InlineData(@"\\?\GLOBALROOT\Device\Mup\server\x\a.png")] [InlineData(@"\??\GLOBALROOT\Device\Mup\server\x\a.png")] [InlineData(@"\\?\Volume{00000000-0000-0000-0000-000000000000}\a.png")] [InlineData(@"\Device\Mup\server\x\a.png")]
    [InlineData(@"C:\CON.png")] [InlineData(@"C:\x\nul")] [InlineData(@"C:\x\COM1.png")] [InlineData(@"C:\x\LPT9 .png")] [InlineData(@"C:\x\AUX.tar.png")] [InlineData(@"C:\x\COM¹.png")] [InlineData(@"C:\a.png:strom")] [InlineData(@"C:\a.txt::$DATA")] [InlineData(@"C:\a.txt:b.png")] [InlineData("CON")]
    [InlineData(@"\a.png")] [InlineData("C:a.png")] [InlineData("a.png")] [InlineData(@"\\?\C:\a.png")] [InlineData("")] [InlineData("  ")] [InlineData(null)]
    public void Schreibweisen_abgewiesen(string? pfad)
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("unter Linux sind das gewöhnliche Dateinamen"); return; }
        Assert.False(KreativSafe.LocalPath(pfad)); Assert.False(KreativSafe.LocalFile(pfad)); Assert.False(KreativSafe.LocalDir(pfad));
        Assert.NotNull(SichererPfad.Grund(pfad, null, out _)); Assert.Null(SichererPfad.LokalesBild(pfad)); Assert.NotNull(Dokumentdatei.Grund(pfad, null, out _)); Assert.Null(Dokumentdatei.VorhandenesBild(pfad));
    }

    [Fact(DisplayName = "T-0830 Pfadprüfung: gewöhnliche Pfade gehen überall weiter – Laufwerk, USB-Stick, Umlaute, Leerzeichen, Schrägstriche, sehr lange Pfade; KreativSafe zusätzlich mit Netzlaufwerk und „..“ wie bisher")]
    public void Schreibweisen_erlaubt()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Laufwerks- und Netzpfade gibt es nur unter Windows"); return; } var dir = Directory.CreateTempSubdirectory("trendo-t0830-");
        try
        {
            var lang = Path.Combine(dir.FullName, string.Join('\\', Enumerable.Range(0, 12).Select(i => "Ordner mit Ümlauten " + i)), "Größe ß.png"); Assert.True(lang.Length > 260);
            foreach (var p in new[] { Path.Combine(dir.FullName, "a.png"), Path.Combine(dir.FullName, "Öl & Maß (1)", "Foto 2.PNG"), Path.Combine(dir.FullName, "a.png").Replace('\\', '/'), Path.Combine(dir.FullName, "Konto", "CONTI.png"), lang })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(p)!); File.WriteAllBytes(p, [1]);
                Assert.True(KreativSafe.LocalPath(p), p); Assert.True(KreativSafe.LocalFile(p), p); Assert.True(KreativSafe.LocalDir(Path.GetDirectoryName(p)), p); Assert.Null(SichererPfad.Grund(p, SichererPfad.BildEndungen, out _)); Assert.NotNull(Dokumentdatei.VorhandenesBild(p));
            }
            Assert.True(KreativSafe.LocalPath(@"D:\Bilder\a.png")); Assert.True(KreativSafe.LocalPath(@"z:\")); Assert.True(KreativSafe.LocalPath(dir.FullName + @"\x\..\a.png"));
            Assert.False(Fremdpfad.IstFremd(@"\\?\C:\Sehr\lang\a.png")); Assert.True(Fremdpfad.IstFremd(@"\\?\GLOBALROOT\Device\Mup\server\x"));
        }
        finally { dir.Delete(true); }
    }

    [Fact(DisplayName = "T-0830 Importe: glTF-Textur und Senderliste mit einem Pfad auf einen anderen Rechner lösen keinen Zugriff aus")]
    public void Importe()
    {
        var dir = Directory.CreateTempSubdirectory("trendo-t0830-"); using var tex = new Falle(".png"); using var film = new Falle(".mp4");
        try
        {
            var f = Path.Combine(dir.FullName, "m.gltf"); File.WriteAllText(f, new JsonObject { ["asset"] = new JsonObject { ["version"] = "2.0" }, ["images"] = new JsonArray(new JsonObject { ["uri"] = tex.Pfad }) }.ToJsonString());
            try { Trendo.Core.XrPlus.Detail(f); } catch (Exception e) when (e is InvalidDataException or InvalidOperationException or KeyNotFoundException) { }
            Assert.False(MpvSafe.TargetAllowed(film.Pfad, ausListe: true)); Assert.False(tex.Zu); Assert.False(film.Zu);
        }
        finally { dir.Delete(true); }
    }
}
