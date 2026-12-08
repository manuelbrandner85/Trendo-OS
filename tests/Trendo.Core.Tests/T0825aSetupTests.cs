using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Setup;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825a STUDIO-INSTALLER-01: echtes Setup bauen und öffnen. Installiert wird nichts.</summary>
public class T0825a_Setup : IDisposable
{
    readonly string _root = Directory.CreateTempSubdirectory("trendo-t0825a-").FullName;
    public void Dispose() { try { Directory.Delete(_root, true); } catch (IOException) { /* Windows hält eine Datei kurz fest */ } catch (UnauthorizedAccessException) { /* dito */ } }
    string Neu(string n) => Directory.CreateDirectory(Path.Combine(_root, n + "-" + Guid.NewGuid().ToString("N")[..6])).FullName;
    static readonly CancellationToken Ct = CancellationToken.None;

    async Task<IbBuch> Zettel() { var o = Neu("Zettel ä"); await SetupBau.Beispiel(o, null, Ct); Directory.CreateDirectory(Path.Combine(o, "Bilder und Töne")); File.WriteAllText(Path.Combine(o, "Bilder und Töne", "a+b %20 #1.txt"), "x"); File.WriteAllText(Path.Combine(o, "Zettel.pdb"), "weg"); var b = new IbBuch { Ordner = o, Lizenz = "Frei für alle – \"ohne\" {Gewähr}" }; Setupbuch.Erkennen(b); return b; }
    static List<string> F(IbBuch b) => [.. Setupbuch.Pruefen(b, Setupbuch.Einlesen(b)).Where(x => x.Fehler).Select(x => x.Text)];
    static bool Windows() { if (OperatingSystem.IsWindows()) return true; Ueberspringen.Weil("Nur unter Windows."); return false; }

    [Fact(DisplayName = "T-0825a Installer ECHT: vpk baut ein Setup; jede Datei im Paket gleicht dem Original, genau dieses Paket steckt im Setup, weggelassene Dateien fehlen, kein Benutzerpfad; das Paket läuft entpackt")]
    public async Task Echt()
    {
        if (SetupBau.Fehlt() is { } f) { Ueberspringen.Weil(f); return; }
        var b = await Zettel(); Assert.Equal(("Zettel.exe", "Zettel", "1.2.0", "Erika Muster", "ErikaMuster.Zettel"), (b.Haupt, b.Name, b.Version, b.Herausgeber, b.Kennung)); Assert.Empty(F(b)); b.Name = "Zettel & Söhne"; b.Neuerungen = "- Erste Fassung"; b.Desktop = true;
        var aus = Neu("bau"); var r = await SetupBau.Bauen(b, aus, Ct); Assert.True(new FileInfo(r.Setup).Length > new FileInfo(r.Paket).Length); Assert.Contains("5 Dateien im Setup, alle stimmen", r.Kontrolle); Assert.Equal(2, r.Summen.Count);
        using (var z = ZipFile.OpenRead(r.Paket)) { Assert.DoesNotContain(z.Entries, e => e.Name.EndsWith(".pdb", StringComparison.Ordinal)); using var s = new StreamReader(z.Entries.Single(e => e.Name.EndsWith(".nuspec", StringComparison.Ordinal)).Open()); var t = s.ReadToEnd(); Assert.Contains("<title>Zettel und Söhne</title>", t); Assert.Contains("<authors>Erika Muster</authors>", t); Assert.Contains("Desktop", t); Assert.Contains("StartMenuRoot", t); Assert.Contains("Erste Fassung", t); }
        foreach (var x in r.Update.Append(r.Setup)) Assert.False(Setupbuch.Nutzerpfad(File.ReadAllBytes(x), Environment.UserName), Path.GetFileName(x)); var lauf = Neu("lauf"); ZipFile.ExtractToDirectory(r.Paket, lauf); var app = Path.Combine(lauf, "lib", "app"); Assert.Equal(b.Lizenz, File.ReadAllText(Path.Combine(app, "LIZENZ.txt")));
        // das Programm aus dem Paket antwortet; der Starter geht bei Setup-Aufrufen sofort wieder zu
        Assert.Equal(12, (await EwProzess.Lauf(Path.Combine(app, "Zettel.exe"), ["--version"], app, TimeSpan.FromSeconds(30), Ct)).Exit); foreach (var h in new[] { "--veloapp-install", "--veloapp-updated", "--veloapp-uninstall" }) { var l = await EwProzess.Lauf(Path.Combine(app, "Zettel-Start.exe"), [h, "1.2.0"], app, TimeSpan.FromSeconds(30), Ct); Assert.True(l.Ok && l.Dauer < TimeSpan.FromSeconds(20), h); }
        // ein Name mit @ am Anfang ist für vpk keine Antwortdatei, sondern Text
        b.Herausgeber = "@Muster"; b.Desktop = b.Startmenue = false; r = await SetupBau.Bauen(b, aus, Ct); using (var z = ZipFile.OpenRead(r.Paket)) { using var s = new StreamReader(z.Entries.Single(e => e.Name.EndsWith(".nuspec", StringComparison.Ordinal)).Open()); Assert.DoesNotContain("StartMenuRoot", s.ReadToEnd()); }
    }

    [Fact(DisplayName = "T-0825a Installer: Der Starter reicht Angaben unverändert weiter (Anführungszeichen, Leerzeichen, Backslash, Umlaute) und gibt den Exitcode zurück")]
    public async Task Starter()
    {
        if (!Windows()) return; var o = Neu("s"); Directory.CreateDirectory(Path.Combine(o, "bin")); await SetupBau.Uebersetzen("using System; static class P { static int Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false); foreach (var x in a) Console.Write(\"[\" + x + \"]\"); return 7; } }", Path.Combine(o, "bin", "p.exe"), false, null, Ct);
        var b = new IbBuch { Name = "Prü\"f\\er\nx", Herausgeber = "Erika", Version = "1.0.0", Haupt = "bin/p.exe" }; await SetupBau.Starter(b, false, Path.Combine(o, "x-Start.exe"), null, Ct); string[] a = ["a b", "", "c\"d", "e\\", "f g\\", "\\\\h\\\"i", "ü", "%PATH%", "&del"]; var r = await EwProzess.Lauf(Path.Combine(o, "x-Start.exe"), a, o, TimeSpan.FromSeconds(30), Ct); Assert.Equal((7, string.Concat(a.Select(x => $"[{x}]"))), (r.Exit, r.Aus));
    }

    [Fact(DisplayName = "T-0825a Installer Prüfung: Schlüsseldateien, Zugangsdaten, Benutzerpfad, fehlende Dateien, Debug-Bau, falsche Namen und Versionen werden gefunden; weggelassen ist wieder gut")]
    public async Task Pruefung()
    {
        if (!Windows()) return; var b = await Zettel(); string P(string n) => Path.Combine(b.Ordner, n); File.WriteAllText(P(".env"), "X=1"); Assert.Contains(F(b), t => t.Contains(".env")); b.Ohne.Add(".env"); File.WriteAllText(P("cert.PFX"), "x"); Assert.Contains(F(b), t => t.Contains("cert.PFX")); b.Ohne.Add("*.pfx"); Assert.Empty(F(b));
        List<IbBefund> D() => Setupbuch.Durchsuchen(b, Setupbuch.Einlesen(b), Ct, "erikam"); Assert.Empty(D()); var geheim = "Zz9" + new string('q', 12); foreach (var t in new[] { $"{{\"Password\": \"{geheim}\"}}", $"api_key = {geheim}", "AKIA" + new string('A', 16), "-----BEGIN RSA " + "PRIVATE KEY-----" }) { File.WriteAllText(P("konfig.json"), t); var x = Assert.Single(D()); Assert.True(x.Fehler); Assert.DoesNotContain(geheim, x.Text); Assert.Throws<InvalidOperationException>(() => SetupBau.Portabel(b, Ct)); } foreach (var t in new[] { "{\"Password\": \"\"}", "password: ${GEHEIM}", "\"token\": null", "Das Passwort: siehe Brief" }) { File.WriteAllText(P("konfig.json"), t); Assert.Empty(D()); }
        foreach (var (e, t) in new[] { (Encoding.UTF8, @"C:\Users\ErikaM\src"), (Encoding.Unicode, @"c:\users\erikam\x"), (Encoding.UTF8, "/Users/erikam/x"), (Encoding.UTF8, @"""C:\\Users\\erikam\\x""") }) { File.WriteAllBytes(P("daten.bin"), [1, 2, 3, .. e.GetBytes(t), 0]); Assert.Contains("Benutzerordner", Assert.Single(D()).Text); } File.WriteAllText(P("daten.bin"), @"C:\Users\erikamaria\x"); Assert.Empty(D());
        File.WriteAllText(P("vcruntime140d.dll"), "x"); Assert.Contains(F(b), t => t.Contains("Debug")); File.Delete(P("vcruntime140d.dll"));
        File.WriteAllText(P("Zettel.runtimeconfig.json"), "{\"runtimeOptions\":{\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"10.0.0\"}}}"); File.WriteAllText(P("Zettel.deps.json"), "{\"targets\":{\"t\":{\"a/1\":{\"runtime\":{\"lib/net10.0/Fehlt.dll\":{}}}}}}"); var l = F(b); Assert.Contains(l, t => t.Contains("Zettel.dll")); Assert.Contains(l, t => t.Contains("Fehlt.dll")); Assert.Contains(Setupbuch.Pruefen(b, Setupbuch.Einlesen(b)), x => !x.Fehler && x.Text.Contains(".NET 10.0.0")); File.WriteAllText(P("Zettel.deps.json"), "{kaputt"); Assert.Contains(F(b), t => t.Contains("beschädigt")); File.Delete(P("Zettel.deps.json")); File.Delete(P("Zettel.runtimeconfig.json")); Assert.Empty(F(b));
        foreach (var a in new Action<IbBuch>[] { x => x.Version = "1.0", x => x.Version = "1.0.0.0", x => x.Name = "a{b", x => x.Name = "CON", x => x.Name = "", x => x.Kennung = "a b", x => x.Herausgeber = "", x => x.Haupt = "Hilfe.txt", x => x.Haupt = "../x.exe", x => x.Ohne.Add("Zettel.exe") }) { var y = Setupbuch.Lesen(Setupbuch.Json(b)); a(y); Assert.NotEmpty(F(y)); } b.Ordner += "-weg"; Assert.Throws<DirectoryNotFoundException>(() => Setupbuch.Einlesen(b));
    }

    [Fact(DisplayName = "T-0825a Installer Ausgaben: portables ZIP mit stimmenden Prüfsummen; Inno-Skript ohne Administrator, mit maskierten Namen, gleicher AppId je Kennung; kaputte und neuere Dokumente werden abgewiesen")]
    public async Task Ausgaben()
    {
        if (!Windows()) return; var b = await Zettel(); using (var z = new ZipArchive(new MemoryStream(SetupBau.Portabel(b, Ct)))) { string T(string n) { using var s = new StreamReader(z.GetEntry("zettel-1.2.0/" + n)!.Open()); return s.ReadToEnd(); } var summen = T("SHA256SUMS").Trim().Split('\n'); Assert.Equal(z.Entries.Count - 1, summen.Length); foreach (var s in summen) { using var q = z.GetEntry("zettel-1.2.0/" + s[66..])!.Open(); Assert.Equal(s[..64], Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(q))); } Assert.Contains(z.Entries, e => e.Name == "a+b %20 #1.txt"); Assert.Contains("{Gewähr}", T("LIZENZ.txt")); }
        using (var z = new ZipArchive(new MemoryStream(SetupBau.InnoProjekt(b, Ct)))) foreach (var n in new[] { "setup.iss", "lizenz.txt", "LIESMICH.txt", "programm/Zettel.exe" }) Assert.NotNull(z.GetEntry("zettel-1.2.0-inno/" + n));
        b.Haupt = "Ze{ttel.exe"; b.Beschreibung = "Sagt \"Hallo\" {app}"; b.Desktop = true; var i = SetupBau.Inno(b, "x64"); Assert.Contains("PrivilegesRequired=lowest", i); Assert.Contains("AppComments=Sagt \"Hallo\" {{app}", i); Assert.Contains("Filename: \"{app}\\Ze{{ttel.exe\"", i); Assert.Matches(@"(?m)^AppId=\{\{[0-9A-F-]{36}\}$", i); Assert.Contains("{autodesktop}", i); b.Version = "1.3.0"; static string Id(string t) => t.Split('\n').First(z => z.StartsWith("AppId", StringComparison.Ordinal)); Assert.Equal(Id(i), Id(SetupBau.Inno(b, "x64"))); b.Kennung = "Anders"; Assert.NotEqual(Id(i), Id(SetupBau.Inno(b, "x64"))); b.Alle = true; Assert.Contains("PrivilegesRequired=admin", SetupBau.Inno(b, "x64")); b.Haupt = "{#Exec('x')}.exe"; Assert.Throws<InvalidOperationException>(() => SetupBau.Inno(b, "x64"));
        var hundert = new IbBuch { Name = "100 %, gut", Version = "1.0.0", Haupt = "a.exe", Kennung = "A.B", Herausgeber = "Erika", Beschreibung = "Endet mit \\" }; var qi = SetupBau.Inno(hundert, "x64"); Assert.Contains("{cm:LaunchProgram,100 %25%2c gut}", qi); Assert.DoesNotMatch(@"(?m)\s\$", qi); // „ \“ am Zeilenende hängt bei Inno die nächste Zeile an
        foreach (var t in new[] { "{\"v\":2}", "{\"name\":null}", "{\"name\":\"a\\nb\"}", "{\"ansicht\":\"x\"}", "{\"ohne\":[\"\"]}", "{\"symbol\":\"abc\"}", "{\"lizenz\":\"" + new string('a', 200_001) + "\"}" }) Assert.ThrowsAny<Exception>(() => Setupbuch.Lesen(JsonNode.Parse(t)!.AsObject())); Assert.Equal(Setupbuch.Json(b).ToJsonString(), Setupbuch.Json(Setupbuch.Lesen(Setupbuch.Json(b))).ToJsonString());
    }

    [Fact(DisplayName = "T-0825a STUDIO-INSTALLER-01 Auftrag: aus vier Angaben wird ein Inno-Setup-Skript; Pfade, Klammern und falsche Versionen werden abgelehnt")]
    public void Adapter()
    {
        var text = ""; T0824cAdapter.Lauf("STUDIO-INSTALLER-01", "name: Notizen\nversion: 1.0.0\nexe: notizen.exe\nherausgeber: Erika Muster", "notizen.iss", s => text = s); Assert.Contains("AppPublisher=Erika Muster", text); Assert.Contains("[Files]", text);
        var a = new Trendo.Core.PromptAction.SetupAdapter(); foreach (var (k, v) in new[] { ("version", "1"), ("exe", "..\\x.exe"), ("exe", "x.bat"), ("name", "{#x}"), ("herausgeber", "a\"b") }) Assert.NotEmpty(a.Validate(new Dictionary<string, string> { [k] = v }));
    }
}
