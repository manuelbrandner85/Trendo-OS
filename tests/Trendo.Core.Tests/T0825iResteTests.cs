using System.Diagnostics;
using Trendo.Core.Entwickeln.Doku;
using Trendo.Core.Entwickeln.Konsole;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825i: Grenzen der Sofort-Probe und Zeichen, die im PDF fehlen.</summary>
public class T0825i_Reste
{
    static void InOrdner(Action<string> f) { var o = Directory.CreateTempSubdirectory("trendo-t0825i-"); try { f(o.FullName); } finally { o.Delete(true); } }
    static KbBuch Buch(params KbSchritt[] s) { var b = Konsolenbuch.Leer(); b.Name = "fremd"; b.Befehle[0].Schritte = [.. s]; return b; }
    static KbSchritt S(string art, string ziel = "", string a = "", string b = "") => new() { Art = art, Ziel = ziel, A = a, B = b };

    [Fact(DisplayName = "T-0825i CLI: Ein fremdes Dokument, das Text immer weiter verdoppelt oder aufbläht, stoppt früh und verständlich statt den Speicher zu füllen")]
    public void Verdoppeln() => InOrdner(o =>
    {
        var doppelt = Buch([S("setze", "x", "0123456789"), .. Enumerable.Repeat(0, 30).Select(_ => S("setze", "x", "{x}{x}")), S("drucke", a: "{x}")]);
        var ersetzt = Buch([S("setze", "x", "aaaaaaaaaa"), .. Enumerable.Repeat(0, 10).Select(_ => S("ersetze", "x", "a", new string('a', 200))), S("drucke", a: "{x}")]);
        foreach (var b in new[] { doppelt, ersetzt })
        {
            var vor = GC.GetAllocatedBytesForCurrentThread(); var p = Konsolenbuch.Sofort(b, [], o); var mb = (GC.GetAllocatedBytesForCurrentThread() - vor) >> 20;
            Assert.True(p.ZuViel); Assert.Equal((1, ""), (p.Exit, p.Ausgabe)); Assert.Contains("zu viel Text", p.Fehler); Assert.True(mb < 400, $"{mb} MB");
        }
        Assert.Contains("zu viel Text", Assert.Throws<InvalidOperationException>(() => Konsolenbuch.Erwarten(doppelt, new KbFall { Name = "f", Aufrufe = "fremd" })).Message);
    });

    [Fact(DisplayName = "T-0825i CLI: Große Dateien werden gar nicht erst eingelesen, viele Aufrufe teilen sich eine Grenze, gewöhnliche Mengen gehen weiter")]
    public void Menge() => InOrdner(o =>
    {
        var lies = Buch(S("lies", "x", "gross.txt"), S("sortiere", "x"), S("drucke", a: "fertig")); var f = Path.Combine(o, "gross.txt"); using (var s = File.Create(f)) s.SetLength(300_000_000); var vor = GC.GetAllocatedBytesForCurrentThread(); Assert.True(Konsolenbuch.Sofort(lies, [], o).ZuViel); Assert.True(GC.GetAllocatedBytesForCurrentThread() - vor < 5_000_000);
        File.WriteAllText(f, string.Concat(Enumerable.Range(0, 10_000).Select(i => $"Zeile {i}\n"))); var gut = Konsolenbuch.Sofort(lies, [], o); Assert.Equal((0, "fertig\n", false), (gut.Exit, gut.Ausgabe, gut.ZuViel));
        var fall = new KbFall { Name = "viele", Aufrufe = string.Concat(Enumerable.Repeat("fremd\n", 20_000)) }; var v = new Konsolenbuch.Vorrat(); var n = 0; var uhr = Stopwatch.StartNew(); var p = Konsolenbuch.FallLauf(Buch(S("drucke", a: "x")), fall, o, (a, w) => { n++; return Task.FromResult(Konsolenbuch.Sofort(Buch(S("drucke", a: "x")), a, w, v)); }).GetAwaiter().GetResult();
        Assert.True(p.ZuViel); Assert.InRange(n, 1000, 2100); Assert.Equal("Zu viel Text für die Sofort-Probe", Konsolenbuch.Abweichung(fall, p)); Assert.True(uhr.Elapsed < TimeSpan.FromSeconds(20), uhr.Elapsed.ToString());
    });

    [Fact(DisplayName = "T-0825i Doku: Die Prüfung nennt genau die Zeichen, die im PDF fehlen; Umlaute, Anführungszeichen und Rahmen im Code gehören nicht dazu")]
    public void Pdf_zeichen()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Die Schriften Arial und Consolas gibt es so nur unter Windows.");
        var b = DokuPlan.Beispiel(); Assert.Empty(DokuExport.OhneZeichen(b)); b.Seiten[0].Text = "# Größe „gut“ – 5 €…\n\nÄpfel ❤️ und 🍐, noch eine 🍐. Griechisch αβγ, Kyrillisch Привет.\n\n```\n├── src\n└── 漢\n```\n\n| ✅ | b |\n|---|---|\n| 1 | 2 |\n";
        Assert.Equal(["❤", "🍐", "漢", "✅"], DokuExport.OhneZeichen(b)); Assert.Contains(DokuPlan.Pruefen(b), f => !f.Schwer && f.Text == "Im PDF fehlen diese Zeichen: ❤ 🍐 漢 ✅. Auf der Webseite sind sie da."); Assert.StartsWith("%PDF", System.Text.Encoding.Latin1.GetString(DokuExport.Pdf(b), 0, 4));
    }
}
