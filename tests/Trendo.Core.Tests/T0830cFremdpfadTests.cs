using System.Text.Json.Nodes;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830c (4, 5): Jede Schreibweise eines Netzpfads wird erkannt, gewöhnlicher Text mit „//“ bleibt Text.</summary>
public class T0830cFremdpfadTests
{
    public static TheoryData<string> Netz()
    {
        var l = new TheoryData<string>();
        foreach (var v in new[] { @"\\", "//", @"\/", @"/\", @"\\/", @"\/\", @"/\\", "///", @"\\\", @"//\", @"/\/", @"\//", "////", @"\\\\" })
            foreach (var t in new[] { "/", @"\" }) foreach (var (a, b) in new[] { ("", ""), ("\"", "\""), ("'", "'"), (" \"", "\" "), ("\" ", " \""), ("file:", ""), ("\"file:", "\""), ("“", "”") })
                l.Add($"{a}{v}server{t}share{t}a.png{b}");
        foreach (var s in new[] { @"\\server\share", "///server/share", "//server/share", @"\\server", @"\\server\", "//10.0.0.5/c$/a.png", @"\\server@SSL@8080\dav\a.png", @"\\[fe80::1]\x\a.png", "//?/UNC/server/share/a.png", @"\/?\UNC\server\share", @"//./pipe/x", @"\\.\pipe\x", @"\??\UNC\server\x", "\"\\\\server\\share\\a b.png\"", @"\\server\\share\a.png", "//größe/bilder/ä.png" }) l.Add(s);
        return l;
    }
    [Theory(DisplayName = "T-0830c (4) Netzpfad in jeder Schreibweise, auch mit drei Strichen, gemischt, in Anführungszeichen: gilt als fremd und wird nicht angefasst"), MemberData(nameof(Netz))]
    public void Erkannt(string pfad)
    {
        Assert.True(Fremdpfad.IstFremd(pfad)); Assert.NotNull(Fremdpfad.Grund(pfad)); Assert.False(Fremdpfad.Da(pfad));
        var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => { o["bild"] = pfad; o["irgendwas"] = new JsonArray(pfad); }); Assert.Equal(2, d.Gesperrt.Count); Assert.StartsWith(Fremdpfad.Marke, d.Text("bild")); Assert.Equal(pfad, Fremdpfad.Ohne(d.Text("bild")));
    }

    [Theory(DisplayName = "T-0830c (5) Gewöhnlicher Text mit „//“ bekommt keinen Hinweis, in Textfeldern auch nicht, wenn er wie eine Netzadresse aussieht")]
    [InlineData("//TODO Einkaufen")] [InlineData("//---")] [InlineData("//cdn.beispiel.de/a.js")] [InlineData("//TODO Brot/Milch holen")] [InlineData("//Idee: rot/blau")] [InlineData("////////")] [InlineData("//=====//=====")] [InlineData("// Kommentar")] [InlineData(@"\\\\")] [InlineData("//TODO")] [InlineData("///")]
    [InlineData("//Nord/Süd")] [InlineData(@"\\nas\fotos")] [InlineData("//cdn.beispiel.de/lib/3.1/a.css")]
    public void Text_bleibt(string text)
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0830c-" + Guid.NewGuid().ToString("N") + ".tdoc"); string[] felder = ["text", "titel", "title", "notiz", "notizen", "beschreibung", "code", "inhalt", "aufgabe", "hinweisText", "thema"];
        try
        {
            var d = new ProgramDocument("S", "T", new JsonObject()); foreach (var n in felder) d.Data[n] = text; d.Data["liste"] = new JsonArray(new JsonObject { ["text"] = text }); d.Data["zeilen"] = new JsonArray(text, text); d.Save(f);
            d = ProgramDocument.Load(f); Assert.Empty(d.Gesperrt); Assert.All(felder, n => Assert.Equal(text, d.Text(n))); d.Edit("x", o => o["text"] = text + "!"); Assert.Empty(d.Gesperrt);
        }
        finally { File.Delete(f); }
    }

    [Theory(DisplayName = "T-0830c (5) Kein Netzpfad: diese Texte bleiben auch in einem unbekannten Feld unbehelligt")]
    [InlineData("//TODO Einkaufen")] [InlineData("//---")] [InlineData("//TODO")] [InlineData("//TODO Brot/Milch holen")] [InlineData("////////")] [InlineData("//=====//=====")]
    public void Ueberall_Text(string text) { Assert.False(Fremdpfad.IstFremd(text)); var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => o["irgendwas"] = text); Assert.Empty(d.Gesperrt); }

    [Fact(DisplayName = "T-0830c (4) Auch in einem Textfeld bleibt der vollständige Pfad einer Datei auf einem anderen Rechner gesperrt, ebenso ein Gerätepfad")]
    public void Textfeld_mit_Datei()
    {
        foreach (var p in new[] { @"\\server\share\a.png", "//server/share/b/a.wav", "///server/share/a.tdoc", @"\\.\pipe\x", @"\\?\UNC\server\x\a.png" }) { var d = new ProgramDocument("S", "T", new JsonObject()); d.Edit("x", o => o["text"] = p); Assert.Single(d.Gesperrt); }
    }

    [Fact(DisplayName = "T-0830c (4) Auch eine maskierte Schreibweise in der Datei wird beim Laden erkannt")]
    public void Maskiert()
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0830c-" + Guid.NewGuid().ToString("N") + ".tdoc");
        try
        {
            foreach (var roh in new[] { @"\/\/server\/share\/a.png", @"\u002f\u002Fserver/share/a.png", @"\u005c\\server\\share\\a.png", @"\u0066ile://server/share/a.png", @" \""\\\\server\\share\\a.png\""", @"\u0022//server/share/a.png", @"\t\n//server/share/a.png", "“//server/share/a.png", @"gesperrt: //server/share/a.png", @"\\??\\UNC\\server\\x", @"/\\server/x/a.png", @"\\/server/x/a.png" })
            {
                File.WriteAllText(f, """{"format":"tdoc","version":1,"studio":"S","title":"T","data":{"a":[{"bild":"ROH"}],"x":"https://beispiel.de//a"}}""".Replace("ROH", roh)); var d = ProgramDocument.Load(f);
                Assert.True(d.Gesperrt.Count == 1, roh); d.Edit("x", o => o["n"] = 1); d.Undo(); Assert.Single(d.Gesperrt);
            }
        }
        finally { File.Delete(f); }
    }

    [Fact(DisplayName = "T-0830c (4) Vertrauen gilt für denselben Ort in jeder Schreibweise")]
    public void Ort() { foreach (var p in new[] { @"\\Server\Share\a", "///server/share/a", @"\/\server\share\a", "\"//server/share\"", @"\\?\UNC\server\share\a" }) Assert.Equal(@"\\server\share", Fremdpfad.Ort(p)); foreach (var p in new[] { @"\\.\pipe\x", @"\??\UNC\a\b", @"\\server\a\..\b", "//TODO", @"C:\a\b" }) Assert.Equal("", Fremdpfad.Ort(p)); }
}
