using System.Text;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k: Kodierung, Tausenderpunkt, Datum, Sortieren und Runden sind in der Sofort-Probe, C#, Python und Rust gleich.</summary>
public sealed class T0825kKonsoleTests : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("trendo-t0825k-").FullName;
    public void Dispose() { try { Directory.Delete(_root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* Windows hält eine Datei kurz fest */ } }
    string Neu(string n) { var d = Path.Combine(_root, n + "-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(d); return d; }

    static KbBuch Buch()
    {
        KbTeil A(string n, string typ) => new() { Art = "argument", Name = n, Typ = typ, Pflicht = true }; KbSchritt S(string art, string ziel = "", string a = "", string wer = "", string wenn = "", string wert = "") => new() { Art = art, Ziel = ziel, A = a, WennName = wer, Wenn = wenn, WennWert = wert };
        var b = Konsolenbuch.Leer(); b.Name = "pruefling"; b.Befehle.Add(new() { Id = "b1", Eltern = "b0", Name = "rechne", Teile = [A("x", "zahl")], Schritte = [S("rechne", "r", "rund(x, 2)"), S("rechne", "d", "x / 8"), S("setze", "e", "{d}"), S("rechne", "e", "e * 2"), S("drucke", a: "{x} {r} {d} {e}")] });
        b.Befehle.Add(new() { Id = "b2", Eltern = "b0", Name = "text", Teile = [A("x", "text"), A("y", "text")], Schritte = [S("drucke", a: "kleiner", wer: "x", wenn: "kleiner", wert: "{y}"), S("drucke", a: "groesser", wer: "x", wenn: "groesser", wert: "{y}"), S("rechne", "z", "x + 1", wer: "y", wenn: "gleich", wert: "0"), S("drucke", a: "{z}")] });
        b.Befehle.Add(new() { Id = "b3", Eltern = "b0", Name = "dazu", Teile = [A("zeile-neu", "text")], Schritte = [S("lies", "l", "liste.txt"), S("haenge", "l", "{zeile-neu}"), S("sortiere", "l"), S("drucke", a: "{l}"), S("schreibe", "l", "liste.txt")] }); return b;
    }
    static byte[] L1(string t) => Encoding.Latin1.GetBytes(t);
    static readonly (string[] Wort, byte[]? Datei, string Aus, int Exit, byte[]? Nachher)[] Faelle =
    [
        (["rechne", "1.005"], null, "", 2, null), (["rechne", "1,005"], null, "1.005 1.01 0.125625 0.25125", 0, null), (["rechne", "1.234,50"], null, "1234.5 1234.5 154.3125 308.625", 0, null), (["rechne", "1.234.567"], null, "1234567 1234567 154320.875 308641.75", 0, null), (["rechne", "9"], null, "9 9 1.125 2.25", 0, null), (["rechne", "-2,675"], null, "-2.675 -2.68 -0.334375 -0.66875", 0, null), (["rechne", "0.125"], null, "0.125 0.13 0.015625 0.03125", 0, null), (["rechne", "-12.500"], null, "", 2, null), (["rechne", "89999999,123"], null, "89999999.123 89999999.12 11249999.890375 22499999.78075", 0, null),
        (["text", "1.000", "5"], null, "", 1, null), (["text", "1.234,5", "1000"], null, "groesser\n", 0, null), (["text", "31.12.2025", "1.1.2026"], null, "kleiner\n", 0, null), (["text", "2026-02-28", "27.02.2026"], null, "groesser\n", 0, null), (["text", "30.02.2026", "1.1.2026"], null, "", 1, null), (["text", "3", "0"], null, "groesser\n4", 0, null),
        (["dazu", "Ö"], L1("Zebra\r\nÄpfel\r\nArm\r\n"), "Äpfel, Arm, Ö, Zebra", 0, L1("Äpfel\r\nArm\r\nÖ\r\nZebra\r\n")), (["dazu", "5 €"], L1("ü\n"), "5 €, ü", 0, [(byte)'5', (byte)' ', 0x80, 10, 0xfc, 10]), (["dazu", "Ж"], L1("ü\n"), "ü, Ж", 1, L1("ü\n")), (["dazu", "b"], [0xef, 0xbb, 0xbf, (byte)'a', 13, 10], "a, b", 0, [0xef, 0xbb, 0xbf, (byte)'a', 13, 10, (byte)'b', 13, 10]),
        (["dazu", "x"], [0xff, 0xfe, (byte)'a', 0], "", 1, [0xff, 0xfe, (byte)'a', 0]), (["dazu", "Straße"], Encoding.UTF8.GetBytes("Strasse\nStrast\nétage\nEtat\nz\nüber\nUhu\n"), "étage, Etat, Strasse, Straße, Strast, über, Uhu, z", 0, Encoding.UTF8.GetBytes("étage\nEtat\nStrasse\nStraße\nStrast\nüber\nUhu\nz\n")),
    ];
    static void Pruef(string womit, int i, Konsolenbuch.Probe p, string ordner, Konsolenbuch.Probe? soll)
    {
        var f = Faelle[i]; var n = $"{womit} {string.Join(" ", f.Wort)}: {p.Exit} {p.Ausgabe} {p.Fehler}"; Assert.True(p.Exit == f.Exit, n); if (f.Aus != "" || f.Exit == 0) Assert.True(p.Ausgabe.Trim('\n') == f.Aus.Trim('\n'), n); if (f.Nachher is { } b) Assert.True(b.SequenceEqual(File.ReadAllBytes(Path.Combine(ordner, "liste.txt"))), n); if (soll is not null) Assert.Equal((soll.Ausgabe, soll.Fehler), (p.Ausgabe, p.Fehler));
    }
    string Ordner(int i) { var o = Neu("o"); if (Faelle[i].Datei is { } b) File.WriteAllBytes(Path.Combine(o, "liste.txt"), b); return o; }

    [Fact]
    public void Sofort_Probe()
    {
        var b = Buch(); Assert.Empty(Konsolenbuch.Pruefen(b).Where(p => p.Fehler)); for (var i = 0; i < Faelle.Length; i++) { var o = Ordner(i); Pruef("Sofort", i, Konsolenbuch.Sofort(b, Faelle[i].Wort, o), o, null); }
        Assert.Contains("Schreib 1000 oder 1,000.", Konsolenbuch.Sofort(b, ["text", "1.000", "5"], Neu("m")).Fehler);
    }

    [Theory, InlineData("csharp"), InlineData("python"), InlineData("rust")]
    public async Task Gebaut_wie_Sofort_Probe(string sprache)
    {
        if (KonsolenBau.Fehlt(sprache) is { } f) { Ueberspringen.Weil(f); return; }
        var b = Buch(); var fertig = await KonsolenBau.Bauen(b, sprache, Neu(sprache), CancellationToken.None);
        for (var i = 0; i < Faelle.Length; i++) { var (o, s) = (Ordner(i), Ordner(i)); Pruef(sprache, i, await KonsolenBau.Starten(fertig, Faelle[i].Wort, o, TimeSpan.FromSeconds(30), CancellationToken.None, sprache), o, Konsolenbuch.Sofort(b, Faelle[i].Wort, s)); }
    }
}
