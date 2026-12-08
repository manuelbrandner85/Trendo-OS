using System.Text.Json.Nodes;
using Fensterlauf;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Desktop;
using Trendo.Core.PromptAction;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0825a STUDIO-DESKTOPAPP-01: Kern. Gebaut wird wirklich mit dem .NET SDK; sichtbare Fenster gehen nur mit TRENDO_T0825A_ECHT auf.</summary>
public class T0825a_Desktop(ITestOutputHelper log)
{
    static readonly string[] Alle = ["notizen", "liste", "rechner", "bilder"];
    static string Tmp() => Directory.CreateTempSubdirectory("trendo-pa-").FullName;
    void Weg(string o) { try { Directory.Delete(o, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { log.WriteLine("Rest: " + e.Message); } }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Laufzeit: Rechnen mit Punkt vor Strich, Klammern, Prozent und klaren Fehlern; Anker; Platzhalter nur einmal; Bedingungen")]
    public void Laufzeit()
    {
        foreach (var (f, e) in new[] { ("3+4×2", "11"), ("(3+4)*2", "14"), ("0,1+0.2", "0,3"), ("200*50%", "100"), ("-3−-5", "2"), ("10÷4", "2,5"), ("1/3*3", "1") }) Assert.Equal(e, Kern.Rechne(f)); foreach (var (f, t) in new[] { ("1/0", "Durch 0"), ("3+", "vollständig"), ("(3", "Klammer"), ("3 4", "lesbar"), ("", "vollständig"), (string.Join("*", Enumerable.Repeat("99999999", 9)), "zu groß"), (new string('(', 300), "verschachtelt"), (new string('1', 501), "zu lang") }) Assert.Contains(t, Assert.Throws<FormatException>(() => Kern.Rechne(f)).Message);
        Assert.Equal((10, 10, 150, 20), Kern.Lage(10, 10, 100, 20, "lro", 50, 30)); Assert.Equal((60, 40, 100, 20), Kern.Lage(10, 10, 100, 20, "ru", 50, 30)); Assert.Equal((35, 25, 100, 20), Kern.Lage(10, 10, 100, 20, "", 50, 30)); Assert.Equal((10, 10, 100, 50), Kern.Lage(10, 10, 100, 20, "lou", 50, 30));
        Assert.Equal("{b} x {nix} 2", Kern.Fuellen("{a} x {nix} {l.anzahl}", n => n == "a" ? "{b}" : n == "b" ? "falsch" : n == "l.anzahl" ? "2" : null)); foreach (var (l, a, r, s) in new[] { ("10", "groesser", "9", true), ("a", "groesser", "9", false), ("1,0", "gleich", "1", true), ("Ja", "gleich", "ja", true), (" ", "leer", "", true), ("Apfel", "enthaelt", "pf", true), ("x", "ungleich", "y", true), ("3,5", "zahl", "", true), ("x", "zahl", "", false) }) Assert.Equal(s, Kern.Gilt(l, a, r));
    }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Prüfung: Vorlagen sind sauber; fehlende Beschriftung, Kontrast, zu klein, abgeschnitten, doppelte und störende Tasten, tote Verweise und fehlende Methoden werden gefunden; kaputte Dateien werden abgelehnt")]
    public void Regeln()
    {
        foreach (var v in Alle) { var b = DesktopVorlagen.Vorlage(v); Assert.Null(Desktopbuch.Struktur(b)); Assert.Empty(Desktopbuch.Pruefen(b)); Assert.Equal(Desktopbuch.Json(b).ToJsonString(), Desktopbuch.Json(Desktopbuch.Lesen(Desktopbuch.Json(b))).ToJsonString()); } Assert.Contains(Desktopbuch.Pruefen(DesktopVorlagen.Vorlage("")), x => x.Text.Contains("noch nichts"));
        static PaElement E(PaBuch b, string id) => Desktopbuch.Alle(b).First(e => e.Id == id); static void Taste(PaBuch b, string id, string t) => E(b, id).Taste = t;
        foreach (var (f, t) in new (Action<PaBuch>, string)[] { (b => E(b, "suche").Name = "", "Beschriftung"), (b => E(b, "dazu").Text = "", "Text fehlt"), (b => E(b, "t_neu").Farbe = "#DDDDDD", "hellem"), (b => E(b, "t_neu").Farbe = "#1D1D1D", "dunklem"), (b => E(b, "weg").H = 20, "zu klein"), (b => E(b, "dazu").X = 500, "ragt"), (b => E(b, "dazu").Anker = "lu", "abgeschnitten"), (b => Taste(b, "dazu", "Strg+Entf"), "doppelt"), (b => Taste(b, "dazu", "7"), "stört"), (b => Taste(b, "dazu", "Strg+C"), "gehört"), (b => Taste(b, "dazu", "Strg+Käse"), "Schreib die Taste"), (b => b.Regeln[0].Dann[0].Ziel = "weg", "passendes Ziel"), (b => b.Regeln[0].Element = "gibtsnicht", "Auslöser"), (b => b.Regeln[0].Dann.Add(new() { Tat = "code", Wert = "Boese();//" }), "eigenen Code"), (b => b.Kennung = "a b", "Kennung"), (b => b.Kennung = "con", "Kennung"), (b => b.Version = "1", "drei Zahlen"), (b => b.Fenster[0].MinB = 900, "größer als") }) { var b = DesktopVorlagen.Vorlage("liste"); f(b); Assert.Contains(Desktopbuch.Pruefen(b), x => x.Fehler && x.Text.Contains(t, StringComparison.Ordinal)); Assert.Throws<InvalidOperationException>(() => DesktopCode.Dateien(b)); }
        foreach (var (f, t) in new (Action<PaBuch>, string)[] { (b => b.Regeln.RemoveAll(r => r.Element == "sortieren"), "tut noch nichts"), (b => b.Regeln[0].Dann[0].Wert = "{nix}", "bleibt als Text"), (b => E(b, "aendern").X = 100, "liegt über"), (b => b.Fenster[0].Elemente.Reverse(), "kreuz und quer"), (b => { E(b, "eintrag").Name = "Passwort"; E(b, "eintrag").Merken = true; }, "Passwörter"), (b => b.Fenster.Add(new() { Id = "zwei", Titel = "Zwei" }), "nirgends geöffnet") }) { var b = DesktopVorlagen.Vorlage("liste"); f(b); Assert.Contains(Desktopbuch.Pruefen(b), x => !x.Fehler && x.Text.Contains(t, StringComparison.Ordinal)); }
        foreach (var f in new Action<JsonObject>[] { o => o["v"] = 2, o => o["akzent"] = "rot", o => o["fenster"] = new JsonArray(), o => o["fenster"]![0]!["id"] = "a;b", o => o["fenster"]![0]!["elemente"]![0]!["id"] = "suche", o => o["fenster"]![0]!["elemente"]![0]!["id"] = "datum", o => o["fenster"]![0]!["elemente"]![0]!["art"] = "skript", o => o["fenster"]![0]!["elemente"]![0]!["b"] = 99999, o => o["regeln"]![0]!["dann"]![0]!["tat"] = "shell", o => o["name"] = "a\nb", o => o["code"] = new string('x', 100_001), o => o["fenster"]![0]!["elemente"]![0] = null }) { var o = Desktopbuch.Json(DesktopVorlagen.Vorlage("liste")); f(o); Assert.Throws<InvalidDataException>(() => Desktopbuch.Lesen(o)); }
    }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Bearbeiten: Einrasten an Kanten und Raster, Ausrichten, Verteilen, Tab-Reihenfolge; Entfernen nimmt Regeln und Schritte mit; neue Elemente passen ins Fenster")]
    public void Bearbeiten()
    {
        Assert.Equal((100, 100), Desktopbuch.Einrasten(103, 50, [(100, 180)], 600)); Assert.Equal((130, 180), Desktopbuch.Einrasten(128, 50, [(100, 180)], 600)); Assert.Equal((16, 16), Desktopbuch.Einrasten(14, 50, [], 600)); Assert.Equal((304, (int?)null), Desktopbuch.Einrasten(302, 50, [(100, 180)], 600));
        var b = DesktopVorlagen.Vorlage(""); for (var i = 0; i < 20; i++) Desktopbuch.Dazu(b, i % 2 == 0 ? "text" : "feld", "Feld " + i); Assert.DoesNotContain(Desktopbuch.Pruefen(b), x => x.Fehler); Assert.Equal(20, b.Fenster[0].Elemente.Select(e => e.Id).Distinct().Count());
        b = DesktopVorlagen.Vorlage("liste"); var l = b.Fenster[0].Elemente; PaElement E(string id) => l.First(e => e.Id == id); string[] k = ["aendern", "weg", "sortieren"]; E("weg").Y = 380; E("sortieren").X = 400; Desktopbuch.Ausrichten(b, k, "oben"); Desktopbuch.Ausrichten(b, k, "waagerecht"); Assert.Equal((392, 208), (E("weg").Y, E("weg").X)); Assert.Throws<InvalidOperationException>(() => Desktopbuch.Ausrichten(b, ["weg"], "links")); l.Reverse(); b.Fenster[0].Elemente = Desktopbuch.TabVonSelbst(b.Fenster[0]); Assert.Equal(["t_suche", "suche", "liste", "t_neu", "eintrag", "dazu", "aendern", "weg", "sortieren", "anzahl"], b.Fenster[0].Elemente.Select(e => e.Id));
        Desktopbuch.Weg(b, ["liste"]); Assert.DoesNotContain(b.Regeln, r => r.Element == "liste" || r.Dann.Any(s => s.Ziel == "liste")); var n = DesktopVorlagen.Vorlage("notizen"); Desktopbuch.FensterWeg(n, "ueber"); Assert.DoesNotContain(n.Regeln, r => r.Dann.Any(s => s.Ziel == "ueber")); Assert.Throws<InvalidOperationException>(() => Desktopbuch.FensterWeg(n, "haupt"));
    }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Bau: boshafte Namen und Texte bleiben Text und führen beim Bauen nichts aus; eigener Code läuft beim Bauen nicht; ein Fehler darin meldet Datei und Zeile")]
    public async Task Bau()
    {
        if (DesktopBau.Fehlt() is { } w) { Ueberspringen.Weil(w); return; } var o = Tmp(); try
        {
            var marke = Path.Combine(o, "boese.txt"); var b = DesktopVorlagen.Vorlage("notizen"); b.Name = "x$([System.IO.File]::WriteAllText('b','1'))"; b.Autor = "$([System.IO.File]::WriteAllText('b','1'))@(Compile)%(a);</Company>"; b.Fenster[0].Titel = "\"); System.Environment.Exit(7); (\"{0}${x}😀"; b.Fenster[0].Elemente[1].Text = "A\"\\\n\u2028</script>{{{notiz}}}"; b.Regeln[0].Dann.Add(new() { Tat = "meldung", Wert = "\"+1+\"\\" }); Assert.Null(Desktopbuch.Struktur(b));
            b.Code = DesktopCode.Muster + "static class Frueh { [System.Runtime.CompilerServices.ModuleInitializer] internal static void Los() => File.WriteAllText(" + EwText.CSharp(marke) + ", \"1\"); }\n"; b.Regeln[0].Dann.Add(new() { Tat = "code", Wert = "Begruessen" }); var r = await DesktopBau.Bauen(b, Path.Combine(o, "a"), false, default); Assert.True(r.Ok, r.Meldung + string.Join("\n", r.Fehler)); Assert.True(File.Exists(r.Exe)); var i = System.Diagnostics.FileVersionInfo.GetVersionInfo(r.Exe); Assert.Equal((b.Autor, b.Name), (i.CompanyName, i.ProductName)); Assert.False(File.Exists(marke)); Assert.Empty(Directory.GetFiles(o, "b", SearchOption.AllDirectories));
            b.Code = DesktopCode.Muster.Replace("_ = p.Meldung", "_ = p.GibtEsNicht"); r = await DesktopBau.Bauen(b, Path.Combine(o, "c"), false, default); Assert.False(r.Ok); Assert.Contains(r.Fehler, f => f is { Datei: DesktopCode.Eigenes, Zeile: 11 } && f.Text.Contains("GibtEsNicht"));
        }
        finally { Weg(o); }
    }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 ECHT: jede Vorlage als fertige EXE in einem Stück, öffnet sichtbar alle Fenster und beendet den Selbsttest gut (nur mit TRENDO_T0825A_ECHT)")]
    public async Task Echt()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0825A_ECHT") is not { Length: > 0 }) { Ueberspringen.Weil("Sichtbare Fenster nur mit TRENDO_T0825A_ECHT."); return; } if (DesktopBau.Fehlt() is { } w) { Ueberspringen.Weil(w); return; }
        foreach (var v in Alle) { var o = Tmp(); try { var r = await DesktopBau.Bauen(DesktopVorlagen.Vorlage(v), Path.Combine(o, "a"), true, default); Assert.True(r.Ok, r.Meldung); var x = await DesktopBau.Starten(r.Exe, Path.Combine(o, "d"), default, true, p => log.WriteLine("PID " + p)); log.WriteLine($"{v}: {new FileInfo(r.Exe).Length / 1_000_000} MB, {x.Alles}"); Assert.True(x.Ok && x.Aus.Contains("Selbsttest gut"), x.Alles); } finally { Weg(o); } }
    }

    [Fact(DisplayName = "T-0825a STUDIO-DESKTOPAPP-01 Adapter: Name und Felder ergeben den C#-Code eines Fensters, zu lange Namen werden abgelehnt")]
    public void Adapter()
    {
        var text = ""; T0824cAdapter.Lauf("STUDIO-DESKTOPAPP-01", "name: Kundenkarte\nfelder: Vorname, Nachname", "kundenkarte.cs", s => text = s); Assert.Contains("p.Neu(\"haupt\", \"Kundenkarte\"", text); Assert.Contains("\"Nachname\"", text); var a = new DesktopappAdapter(); Assert.NotEmpty(a.Validate(new Dictionary<string, string> { ["name"] = new string('a', 61) })); Assert.Empty(a.Validate(new Dictionary<string, string> { ["name"] = "Gut", ["felder"] = "Ort" }));
    }
}
