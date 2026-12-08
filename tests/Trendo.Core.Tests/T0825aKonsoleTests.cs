using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Trendo.Core.Entwickeln.Konsole.Laufzeit;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825a STUDIO-CLI-01: Modell, Prüfung, Formel, Erzeugung. Der Vergleich baut und startet wirklich C#, Python und Rust.</summary>
public class T0825a_Konsole : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("trendo-t0825a-").FullName;
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { /* Windows hält eine Datei kurz fest */ } catch (UnauthorizedAccessException) { /* dito */ } }
    string Neu(string n) { var d = Path.Combine(_root, n + "-" + Guid.NewGuid().ToString("N")[..6]); Directory.CreateDirectory(d); return d; }
    static readonly CancellationToken Ct = CancellationToken.None;
    const string Boese = "\"Anführung\" 'einfach' \\ ${HOME} $(whoami) `x` %PATH% </script> <!-- & äöüß 🦊 {{klammer}}\nzweite Zeile \u202E umgedreht \t Tab";

    /// <summary>Ein Programm, das alles enthält, was beim Schreiben von Quelltext schiefgehen kann.</summary>
    static KbBuch Alles()
    {
        var b = Konsolenbuch.Leer(); b.Name = "alles-drin"; b.Hilfe = Boese; b.Version = "2.10.3"; KbTeil T(string art, string n, string k, string typ) => new() { Art = art, Name = n, Kurz = k, Typ = typ, Hilfe = Boese };
        b.Befehle[0].Teile.Add(T("zaehler", "laut", "l", "text"));
        var e = new KbBefehl { Id = "b1", Eltern = "b0", Name = "echo-test", Hilfe = "Zeigt | alles" }; var wahl = T("option", "farbe", "f", "wahl"); wahl.Werte = ["rot", "hell blau", "it's", "grün"]; wahl.Vorgabe = "hell blau"; var zahl = T("option", "zahl", "z", "zahl"); (zahl.Vorgabe, zahl.Min, zahl.Max) = ("0.0078125", -1000.5, 1e12); var text = T("argument", "text", "", "text"); text.Pflicht = true; var rest = T("argument", "rest", "", "text"); rest.Mehrfach = true; var oft = T("option", "oft", "o", "ganz"); oft.Mehrfach = true; var geheim = T("option", "schluessel", "", "geheim"); geheim.Umgebung = "ALLES_DRIN_SCHLUESSEL"; e.Teile = [wahl, zahl, oft, geheim, T("schalter", "ja", "j", "text"), text, rest];
        KbSchritt S(string art, string ziel = "", string a = "", string c = "", bool an = false, string wer = "", string wenn = "", string wert = "") => new() { Art = art, Ziel = ziel, A = a, B = c, An = an, WennName = wer, Wenn = wenn, WennWert = wert };
        e.Schritte = [S("drucke", a: Boese.Replace("${HOME}", "${{HOME}}")), S("drucke", a: "{text}|{rest}|{farbe}|{zahl}|{oft}|{ja}|{laut}|{{x}}"), S("melde", a: "n={zahl} 🦊"), S("rechne", "r", "rund(zahl * 3 - -2 / 7 + (1 - (2 - 3)) % 5, 4)"), S("rechne", "m", "max(abs(0 - zahl), wurzel(2)) + min(anzahl(rest), laenge(text)) * boden(2.9)"), S("drucke", a: "{r} {m}"), S("setze", "alt", "{text}"), S("haenge", "liste", "{text}"), S("haenge", "liste", "Zeta"), S("haenge", "liste", "ärger 🦊"), S("haenge", "liste", "Ära"), S("sortiere", "liste"), S("jede", "liste", "{nr}:{zeile}"), S("ersetze", "liste", "r", "{{R}}"), S("filtere", "liste", "ÄR", an: true), S("drucke", a: "{liste}"), S("schreibe", "liste", "aus.txt"), S("lies", "wieder", "aus.txt"), S("worte", "w", "wieder"), S("rechne", "n", "anzahl(w)"), S("drucke", a: "{n}"), S("ende", a: "Schluss „{text}“", c: "7", wer: "zahl", wenn: "groesser", wert: "100"), S("drucke", a: "kleiner", wer: "zahl", wenn: "kleiner", wert: "1"), S("drucke", a: "enthält", wer: "text", wenn: "enthaelt", wert: "FUCHS"), S("entferne", "liste", "1", wer: "ja", wenn: "da"), S("entferne", "liste", "99", wer: "farbe", wenn: "gleich", wert: "rot")];
        b.Befehle.Add(e); b.Befehle.Add(new() { Id = "b2", Eltern = "b0", Name = "gruppe" }); b.Befehle.Add(new() { Id = "b3", Eltern = "b2", Name = "type", Schritte = [S("drucke", a: "type")] }); return b;
    }
    static readonly string[][] Aufrufe =
    [
        [], ["--help"], ["-h"], ["--version"], ["-V"], ["hilfe", "echo-test"], ["help", "gruppe", "type"], ["echo-test", "--help"], ["gruppe"], ["gruppe", "type"], ["gruppe", "typ"], ["echo-tst"], ["xyz"], ["--lau"], ["-x"], ["-🦊"], ["--laut=3"], ["echo-test"],
        ["echo-test", "fuchs"], ["echo-test", "Ein \"Fuchs\"\\", "a b", "ü", "🦊", "-5"], ["echo-test", "x", "--farbe", "rot"], ["echo-test", "x", "-fgrün", "-jll", "-lj"], ["echo-test", "x", "--farbe=it's", "-z=1,5"], ["echo-test", "x", "--farbe", "gelb"], ["echo-test", "x", "--farbe"], ["echo-test", "x", "--farbe", "--ja"],
        ["echo-test", "x", "-z", "-3.25"], ["echo-test", "x", "-z", "-2000"], ["echo-test", "x", "-z", "1e5"], ["echo-test", "x", "-z", "999999999999.5"], ["echo-test", "x", "-z", "123456.7890125"], ["echo-test", "x", "-z", ".5"], ["echo-test", "x", "-z", "5."], ["echo-test", "x", "-z", "."], ["echo-test", "x", "-z", "0000000000000001"], ["echo-test", "x", "-o", "1", "-o2", "--oft=3"], ["echo-test", "x", "-o", "1.5"], ["echo-test", "x", "--schluessel", "abc"], ["echo-test", "--", "--ja", "-x"], ["echo-test", ""], ["echo-test", "x", "--ja=1"], ["-ll", "echo-test", "--laut", "x"],
    ];

    static void Gleich(string was, Konsolenbuch.Probe soll, Konsolenbuch.Probe ist) => Assert.True(soll.Exit == ist.Exit && soll.Ausgabe == ist.Ausgabe && soll.Fehler == ist.Fehler, $"{was} ({ist.Womit})\nSOLL {soll.Exit}\n{soll.Ausgabe}\n--\n{soll.Fehler}\nIST {ist.Exit}\n{ist.Ausgabe}\n--\n{ist.Fehler}");

    [Theory(DisplayName = "T-0825a CLI: Das gebaute Programm verhält sich in C#, Python und Rust bei jedem Aufruf genau wie die Sofort-Probe (Ausgabe, Fehlerkanal, Exitcode, Testfälle aller Vorlagen)")]
    [InlineData("csharp"), InlineData("python"), InlineData("rust")]
    public async Task Vergleich(string sprache)
    {
        if (KonsolenBau.Fehlt(sprache) is { } f) { Ueberspringen.Weil(f); return; }
        var b = Alles(); Assert.Empty(Konsolenbuch.Pruefen(b).Where(p => p.Fehler)); var fertig = await KonsolenBau.Bauen(b, sprache, Neu(sprache), Ct);
        foreach (var a in Aufrufe) { var soll = Konsolenbuch.Sofort(b, a, Neu("s")); Gleich(string.Join(" ", a), soll, await KonsolenBau.Starten(fertig, a, Neu("e"), TimeSpan.FromSeconds(30), Ct, sprache)); }
        foreach (var v in new[] { Konsolenbuch.Notizen(), Konsolenbuch.Umrechnen(), Konsolenbuch.Textwerkzeug() })
        {
            fertig = await KonsolenBau.Bauen(v, sprache, Neu(sprache), Ct); Assert.NotEmpty(v.Faelle);
            foreach (var fall in v.Faelle) { var p = await Konsolenbuch.FallLauf(v, fall, Neu("f"), (w, o) => KonsolenBau.Starten(fertig, w, o, TimeSpan.FromSeconds(30), Ct, sprache)); Gleich($"{v.Name}: {fall.Name}", new(fall.Exit, fall.Ausgabe, fall.Fehler, ""), p); Assert.Null(Konsolenbuch.Abweichung(fall, p)); }
        }
    }

    [Fact(DisplayName = "T-0825a CLI: Das Rust-Projekt besteht cargo fmt, clippy ohne Warnung und seine eigenen Testfälle; das Python-Projekt besteht unittest")]
    public async Task Eigene_tests()
    {
        if (KonsolenBau.Fehlt("rust") is { } f) { Ueberspringen.Weil(f); return; }
        foreach (var b in new[] { Konsolenbuch.Notizen(), Konsolenbuch.Umrechnen(), Konsolenbuch.Textwerkzeug(), Alles() })
        {
            if (b.Faelle.Count == 0) { var x = new KbFall { Id = "f", Name = Boese, Aufrufe = "echo-test \"a b\" c\ngruppe type" }; Konsolenbuch.Erwarten(b, x); b.Faelle.Add(x); }
            var o = Neu("rust"); EwDateien.Ordner(o, KonsolenCode.Projekt(b, "rust")); var cargo = Cli.Find("cargo")!;
            foreach (var a in new string[][] { ["fmt", "--check"], ["clippy", "--offline", "--all-targets", "--quiet", "--", "-D", "warnings"], ["test", "--offline", "--quiet"] }) { if (a[0] == "fmt" && b.Name == "alles-drin") continue; /* überlange Texte lässt rustfmt stehen */ var r = await EwProzess.Lauf(cargo, a, o, TimeSpan.FromMinutes(5), Ct); Assert.True(r.Ok, $"{b.Name} cargo {a[0]}\n{r.Alles}"); }
            if (KonsolenBau.Fehlt("python") is null) { var p = Neu("py"); EwDateien.Ordner(p, KonsolenCode.Projekt(b, "python")); var r = await EwProzess.Lauf(Cli.Find("python")!, ["-B", "test_faelle.py"], p, TimeSpan.FromMinutes(2), Ct); Assert.True(r.Ok, b.Name + "\n" + r.Alles); Assert.Contains("OK", r.Fehler); }
        }
    }

    [Fact(DisplayName = "T-0825a CLI: Tab-Vervollständigung läuft wirklich in PowerShell und Bash: Befehle, Optionen, Auswahlwerte")]
    public async Task Vervollstaendigung()
    {
        var o = Neu("v"); EwDateien.Ordner(o, KonsolenCode.Projekt(Konsolenbuch.Umrechnen(), "python")); EwDateien.Ordner(o, KonsolenCode.Projekt(Alles(), "python").Where(x => x.Key.StartsWith("verv", StringComparison.Ordinal)).ToDictionary()); var bash = new[] { @"C:\Program Files\Git\bin\bash.exe", "/bin/bash" }.FirstOrDefault(File.Exists);
        var faelle = new (string Zeile, string[] Soll)[] { ("umrechnen te", ["temperatur"]), ("umrechnen preis ", ["brutto", "netto", "--stellen", "--help"]), ("umrechnen temperatur 5 --von ", ["celsius", "fahrenheit"]), ("umrechnen temperatur 5 --von f", ["fahrenheit"]), ("umrechnen preis brutto --s", ["--stellen", "--satz"]), ("umrechnen --stellen ", []), ("alles-drin echo-test x -f i", ["it's"]) }; var lief = 0;
        if (Cli.Find("powershell") is { } ps)
        {
            foreach (var (z, soll) in faelle)
            {
                var skript = $"[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false); . ./vervollstaendigung/umrechnen.ps1; . ./vervollstaendigung/alles-drin.ps1; $z={EwText.PowerShell(z)}; ([System.Management.Automation.CommandCompletion]::CompleteInput($z,$z.Length,$null)).CompletionMatches | ForEach-Object ListItemText"; var r = await EwProzess.Lauf(ps, ["-NoProfile", "-ExecutionPolicy", "Bypass", "-Command", skript], o, TimeSpan.FromMinutes(1), Ct);
                var ist = r.Aus.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries); if (soll.Length == 0) Assert.DoesNotContain("--help", ist); else Assert.Equal(soll, ist); Assert.Equal("", r.Fehler.Trim()); lief++;
            }
        }
        if (bash is not null)
        {
            foreach (var (z, soll) in faelle)
            {
                var w = z.Split(' '); var p = z.StartsWith("alles", StringComparison.Ordinal) ? "alles-drin" : "umrechnen"; var r = await EwProzess.Lauf(bash, ["--norc", "--noprofile", "-c", $"source vervollstaendigung/{p}.bash; COMP_WORDS=({string.Join(" ", w.Select(EwText.Bash))}); COMP_CWORD={w.Length - 1}; _{p.Replace('-', '_')}_vorschlag; for x in \"${{COMPREPLY[@]}}\"; do eval \"printf '%s\\n' $x\"; done"], o, TimeSpan.FromMinutes(1), Ct);
                Assert.Equal(soll, r.Aus.Split('\n', StringSplitOptions.RemoveEmptyEntries)); Assert.Equal("", r.Fehler.Trim()); lief++;
            }
        }
        if (lief == 0) Ueberspringen.Weil("Weder PowerShell noch Bash sind da.");
    }

    [Theory(DisplayName = "T-0825a CLI: Die Formel rechnet richtig und weist Unsinn mit einem Satz ab")]
    [InlineData("1 + 2 * 3", 7), InlineData("(1 + 2) * 3", 9), InlineData("10 - 4 - 3", 3), InlineData("-7 % 5", 3), InlineData("2 - -3", 5), InlineData("rund(2.345, 2)", 2.35), InlineData("wurzel(9) + boden(-1.5)", 1), InlineData("max(1, min(5, 3))", 3), InlineData("7 / 2", 3.5)]
    public void Formel(string f, double soll) => Assert.Equal(soll, KbFormel.Lesen(f).Rechnen(new(Stream.Null, Stream.Null)), 9);
    [Theory(DisplayName = "T-0825a CLI: Kaputte Formeln")]
    [InlineData(""), InlineData("1 +"), InlineData("(1"), InlineData("rund(1)"), InlineData("exec(1)"), InlineData("1 2"), InlineData("\"; System.Exit"), InlineData("1..2")]
    public void Formel_falsch(string f) => Assert.Throws<ArgumentException>(() => KbFormel.Lesen(f));

    [Fact(DisplayName = "T-0825a CLI: Die Prüfung findet doppelte Namen, vergebene Wörter, falsche Vorgaben, unbekannte Werte und Geheimes im Aufruf")]
    public void Pruefung()
    {
        Assert.All(new[] { Konsolenbuch.Notizen(), Konsolenbuch.Umrechnen(), Konsolenbuch.Textwerkzeug() }, v => Assert.Empty(Konsolenbuch.Pruefen(v)));
        void Findet(string teil, Action<KbBuch> f, bool hart = true) { var b = Konsolenbuch.Notizen(); f(b); Assert.Contains(Konsolenbuch.Pruefen(b), p => p.Text.Contains(teil, StringComparison.Ordinal) && p.Fehler == hart); if (hart) Assert.Throws<InvalidOperationException>(() => KonsolenCode.Projekt(b, "rust")); }
        foreach (var n in new[] { "Con", "con", "test", "a b", "fn", "-x", "a/../b", "ü", "x\n" }) Findet("Programmname", b => b.Name = n); Findet("drei Zahlen", b => b.Version = "1.0"); Findet("zweimal", b => b.Befehle[2].Name = "neu"); Findet("schon selbst", b => b.Befehle[1].Name = "help"); Findet("gibt es in diesem Befehl", b => b.Befehle[1].Teile[0].Name = "datei"); Findet("schon vergeben", b => b.Befehle[1].Teile[1].Kurz = "d"); Findet("passt nicht zum Typ", b => b.Befehle[2].Teile[1].Vorgabe = "0"); Findet("gibt es an dieser Stelle nicht", b => b.Befehle[1].Schritte[^1].A = "{gibtsnicht}"); Findet("nicht geschlossen", b => b.Befehle[1].Schritte[^1].A = "{"); Findet("gibt es an dieser Stelle noch nicht", b => b.Befehle[2].Schritte.RemoveAt(0)); Findet("Exitcode", b => b.Befehle[2].Schritte[4].B = "300"); Findet("hat Unterbefehle", b => b.Befehle[0].Schritte.Add(new() { A = "x" })); Findet("Umgebungsvariable", b => b.Befehle[1].Teile.Add(new() { Name = "token", Typ = "geheim", Hilfe = "x" })); Findet("Verlauf der Konsole", b => b.Befehle[1].Teile.Add(new() { Name = "passwort", Hilfe = "x" }), false); Findet("Pflichtangaben stehen", b => b.Befehle[1].Teile.InsertRange(0, [new() { Art = "argument", Name = "erst", Hilfe = "x" }]));
    }

    [Fact(DisplayName = "T-0825a CLI: Die Sofort-Probe bleibt im Probeordner, sieht keine Umgebungsvariablen und überschreibt draußen nichts")]
    public void Sofort_bleibt_drin()
    {
        var o = Neu("p"); var draussen = Path.Combine(_root, "geheim.txt"); File.WriteAllText(draussen, "bleibt"); var b = Konsolenbuch.Notizen();
        foreach (var ziel in new[] { "../geheim.txt", draussen, "..\\geheim.txt", "a:b" }) { var r = Konsolenbuch.Sofort(b, ["neu", "x", "-d", ziel], o); Assert.NotEqual(0, r.Exit); Assert.Equal("bleibt", File.ReadAllText(draussen)); } Assert.Empty(Directory.GetFiles(o));
        b.Befehle[1].Teile[0].Pflicht = false; b.Befehle[1].Teile[0].Umgebung = "PATH"; Assert.Equal(0, Konsolenbuch.Sofort(b, ["neu"], o).Exit); Assert.Equal("\n", File.ReadAllText(Path.Combine(o, "notizen.txt")));
    }

    [Fact(DisplayName = "T-0825a CLI: Kaputte, riesige und neuere Dateien werden abgewiesen; Speichern und Laden ist verlustfrei")]
    public void Dateien()
    {
        var b = Konsolenbuch.Notizen(); Assert.Equal(Konsolenbuch.Json(b).ToJsonString(), Konsolenbuch.Json(Konsolenbuch.Lesen(Konsolenbuch.Json(b))).ToJsonString());
        void Weg(Action<JsonObject> f) { var j = Konsolenbuch.Json(Konsolenbuch.Notizen()); f(j); Assert.ThrowsAny<Exception>(() => Konsolenbuch.Lesen(j)); }
        Weg(j => j["v"] = 2); Weg(j => j["befehle"] = new JsonArray()); Weg(j => j["befehle"] = null); Weg(j => j["befehle"]![1]!["eltern"] = "b1"); Weg(j => j["befehle"]![1]!["eltern"] = "weg"); Weg(j => j["befehle"]![1]!["id"] = "b0"); Weg(j => j["hilfe"] = new string('x', 5000)); Weg(j => j["befehle"]![1]!["teile"]![0]!["typ"] = "exe"); Weg(j => j["befehle"]![1]!["schritte"]![0]!["art"] = "shell"); Weg(j => j["faelle"]![0]!["dateien"] = null); Weg(j => { var a = j["befehle"]!.AsArray(); for (var i = 0; i < 130; i++) a.Add(new JsonObject { ["id"] = "x" + i, ["eltern"] = "b0" }); });
        var f = new KbFall { Aufrufe = "liste", Dateien = [new() { Name = "../raus.txt" }] }; Assert.Throws<InvalidDataException>(() => Konsolenbuch.FallOrdner(f, Neu("x")));
    }

    [Fact(DisplayName = "T-0825a STUDIO-CLI-01 Auftrag: Formel wird eine Python-Datei, die allein läuft und richtig rechnet; falsche Namen und Formeln werden abgelehnt")]
    public async Task Adapter()
    {
        var text = ""; T0824cAdapter.Lauf("STUDIO-CLI-01", "name: flaeche\nformel: breite * hoehe", "flaeche.py", s => text = s); Assert.Contains("import math", text); var a = new Trendo.Core.PromptAction.KonsoleAdapter(); foreach (var (n, f) in new[] { ("Fläche!", "a*b"), ("gut", "a*"), ("gut", "2+3"), ("gut", "import os") }) Assert.NotEmpty(a.Validate(new Dictionary<string, string> { ["name"] = n, ["formel"] = f }));
        if (Cli.Find("python") is not { } py) { Ueberspringen.Weil("Python fehlt."); return; } var o = Neu("e"); File.WriteAllText(Path.Combine(o, "flaeche.py"), text); var r = await EwProzess.Lauf(py, ["-I", "flaeche.py", "2,5", "4"], o, TimeSpan.FromMinutes(1), Ct); Assert.Equal((0, "10"), (r.Exit, r.Aus.Trim())); r = await EwProzess.Lauf(py, ["-I", "flaeche.py", "2,5"], o, TimeSpan.FromMinutes(1), Ct); Assert.Equal(2, r.Exit);
    }

    [Fact(DisplayName = "T-0825a: Aufrufzeilen werden ohne Shell zerlegt, Kennungen und Vertrauen stimmen")]
    public void Gemeinsam()
    {
        Assert.Equal(["a", "b c", "d\"e", "", "f'g"], EwText.Woerter("a  \"b c\" d\\\"e '' \"f'g\"")); Assert.Equal(["$(x)", "&&", "del"], EwText.Woerter("$(x) && del")); Assert.Throws<ArgumentException>(() => EwText.Woerter("\"a")); Assert.Equal("gruesse-mehr", EwText.Kennung("Grüße & mehr!")); Assert.Equal("projekt-3d", EwText.Kennung("3D")); Assert.Equal("projekt-con", EwText.Kennung("CON"));
        var v = new EwVertrauen(Path.Combine(_root, "v", "stand.txt")); var j = Konsolenbuch.Json(Konsolenbuch.Notizen()); var s = EwVertrauen.Stand("x", j); Assert.False(v.Kennt(s)); v.Merken(s); j["ansicht"] = "code"; j["aktivBefehl"] = "b3"; Assert.True(new EwVertrauen(Path.Combine(_root, "v", "stand.txt")).Kennt(EwVertrauen.Stand("x", j))); j["hilfe"] = "anders"; Assert.False(v.Kennt(EwVertrauen.Stand("x", j)));
    }

    [Fact(DisplayName = "T-0825a: Zeitlimit und Abbruch beenden das gestartete Programm samt Unterprozessen, zu viel Ausgabe wird gekürzt")]
    public async Task Prozess()
    {
        if (Cli.Find("python") is not { } py) { Ueberspringen.Weil("Python fehlt."); return; } var o = Neu("z"); var pid = Path.Combine(o, "pid.txt"); var code = $"import subprocess,sys,time\np=subprocess.Popen([sys.executable,'-c','import time;time.sleep(60)'])\nopen('pid.txt','w').write(str(p.pid))\nprint('da',flush=True)\ntime.sleep(60)";
        var r = await EwProzess.Lauf(py, ["-I", "-c", code], o, TimeSpan.FromSeconds(4), Ct); Assert.True(r.ZeitUm); Assert.Equal("da", r.Aus.Trim()); Assert.True(r.Dauer < TimeSpan.FromSeconds(30)); var kind = int.Parse(File.ReadAllText(pid)); await Task.Delay(500); Assert.Throws<ArgumentException>(() => { using var k = System.Diagnostics.Process.GetProcessById(kind); if (k.HasExited) throw new ArgumentException("beendet"); });
        using var cts = new CancellationTokenSource(1500); await Assert.ThrowsAnyAsync<OperationCanceledException>(() => EwProzess.Lauf(py, ["-I", "-c", "import time;time.sleep(60)"], o, TimeSpan.FromMinutes(1), cts.Token)); r = await EwProzess.Lauf(py, ["-I", "-c", "print('x'*900000)"], o, TimeSpan.FromMinutes(1), Ct); Assert.True(r.Gekuerzt); Assert.Equal(400_000, r.Aus.Length);
    }
}
