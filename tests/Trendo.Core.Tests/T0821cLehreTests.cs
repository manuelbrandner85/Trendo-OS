using System.Diagnostics;
using System.Text;
using Trendo.Core;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821c, Lehre aus Paket a (Hinweis der Koordination 06.12.2026): Pfade aus Dokumenten, Inhaltslisten und Plänen nie ungeprüft verwenden –
/// Sperrliste in beide Richtungen, keine Verknüpfung (Junction) auf dem Weg, Zurückspielen nur innerhalb des gewählten Ordners.
/// Alles in eigenen Temp-Ordnern („t0821c-lehre-…“), die der Test wieder löscht; Systemorte werden nur als Pfad geprüft, nie beschrieben.</summary>
public sealed class T0821c_Lehre : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821c-lehre-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    public void Dispose()
    {
        // Verknüpfungen zuerst entfernen (nur den Link, nie das Ziel), dann den eigenen Ordner
        foreach (var d in Directory.EnumerateDirectories(_root, "*", SearchOption.AllDirectories).ToList())
            if (Directory.Exists(d) && File.GetAttributes(d).HasFlag(FileAttributes.ReparsePoint)) Directory.Delete(d);
        foreach (var f in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    string Dir(string name) => Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
    static void Schreibe(string datei, string text) { Directory.CreateDirectory(Path.GetDirectoryName(datei)!); File.WriteAllText(datei, text, new UTF8Encoding(false)); }

    static void Junction(string link, string ziel)
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Junctions gibt es nur unter Windows.");
        using var p = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, ziel]) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
        p.WaitForExit(10000);
        if (!Directory.Exists(link)) Ueberspringen.Weil("Junction ließ sich im Temp-Ordner nicht anlegen.");
    }

    [Fact(DisplayName = "T-0821c Lehre Paket b: Ordner- und Dateinamen mit ’ ‘ „“ und $(...) – Abgleich, Sicherung, Prüfen und Zurückspielen behandeln sie als reine Namen (keine Shell), nichts außerhalb verändert")]
    public void Namen_mit_anfuehrungszeichen_und_ausdruck()
    {
        const string Name = "Mario’s ‘Fotos’ „Neu“ $(Remove-Item -Recurse wache) `$x";
        var wache = Dir("wache"); Schreibe(Path.Combine(wache, "bleibt.txt"), "unberührt");
        var l = Dir(Name + " links"); var r = Dir(Name + " rechts");
        Schreibe(Path.Combine(l, Name, Name + ".txt"), "Inhalt ’$(x)’");
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var plan = Abgleich.Vergleichen(new AbgleichPaar { Id = "p", Name = Name, Links = l, Rechts = r, Art = AbgleichArt.Spiegeln }, null, korb, Jetzt);
        Assert.Equal(1, Abgleich.Ausfuehren(Principal.LocalOwner, plan, korb, null).Kopiert);
        Assert.Equal("Inhalt ’$(x)’", File.ReadAllText(Path.Combine(r, Name, Name + ".txt")));
        var z = Dir(Name + " Ziel");
        foreach (var fmt in new[] { SicherFormat.Zip, SicherFormat.Ordner })
        {
            var a = new SicherAuftrag { Id = "s" + fmt, Name = Name, Quellen = [l], Ziel = z, Format = fmt };
            var e = Sicherung.Sichern(Principal.LocalOwner, a, null, Jetzt.AddMinutes((int)fmt), null);
            Assert.True(Sicherung.Pruefen(e.Stand, null).Gut);
            using var leser = new Sicherung.Leser(e.Stand, null);
            var wohin = Dir(Name + " zurück " + fmt);
            var rp = Sicherung.Planen(leser, null, wohin, a.Quellen);
            Assert.Equal(1, Sicherung.Zurueckspielen(Principal.LocalOwner, leser, rp, korb, Jetzt, null).Angelegt);
            Assert.Single(Directory.EnumerateFiles(wohin, "*.txt", SearchOption.AllDirectories), f => File.ReadAllText(f) == "Inhalt ’$(x)’" && Path.GetFileName(f) == Name + ".txt");
        }
        Assert.Equal("unberührt", File.ReadAllText(Path.Combine(wache, "bleibt.txt")));
    }

    [Fact(DisplayName = "T-0821c Lehre: Sperrliste in beide Richtungen – ein Ordner, der einen gesperrten Ordner oder das Benutzerprofil enthält, ist als Ziel gesperrt; normale Ordner gehen")]
    public void Sperrliste_beide_richtungen()
    {
        var lokal = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); // enthält den Trendo-Datenordner
        Assert.Contains("enthält", SicherPfade.OrdnerProblem(lokal, true, out _));
        var profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.NotNull(SicherPfade.OrdnerProblem(profil, true, out _)); // enthält den Trendo-Datenordner bzw. ist das Profil
        Assert.NotNull(SicherPfade.OrdnerProblem(Path.GetDirectoryName(profil)!, true, out _)); // der Ordner aller Benutzer
        Assert.NotNull(SicherPfade.OrdnerProblem(Path.GetPathRoot(profil)!, true, out _)); // ganzes Laufwerk
        var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        Assert.NotNull(SicherPfade.OrdnerProblem(Path.Combine(win, "Temp"), true, out _)); // in einem gesperrten Ordner
        Assert.Null(SicherPfade.OrdnerProblem(Dir("Sicherung ÄÖÜ"), true, out _));
        Assert.Null(SicherPfade.OrdnerProblem(lokal, false, out _)); // Lesen bleibt erlaubt
    }

    [Fact(DisplayName = "T-0821c Lehre FILESYNC: seit der Vorschau eingeschobene Junction auf der Zielseite – Kopieren wird übersprungen, nichts landet außerhalb, Meldung nennt die Verknüpfung")]
    public void Abgleich_junction_nach_vorschau()
    {
        var l = Dir("L"); var r = Dir("R"); var draussen = Dir("draussen");
        Schreibe(Path.Combine(l, "Ordner", "Brief.txt"), "neu");
        Directory.CreateDirectory(Path.Combine(r, "Ordner"));
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var plan = Abgleich.Vergleichen(new AbgleichPaar { Id = "p", Name = "Lehre", Links = l, Rechts = r, Art = AbgleichArt.Spiegeln }, null, korb, Jetzt);
        Assert.Contains(plan.Arbeit, z => z.Aktion == AbgleichAktion.NachRechts && z.Pfad.EndsWith("Brief.txt", StringComparison.Ordinal));
        Directory.Delete(Path.Combine(r, "Ordner"));
        Junction(Path.Combine(r, "Ordner"), draussen);
        var e = Abgleich.Ausfuehren(Principal.LocalOwner, plan, korb, null);
        Assert.Empty(Directory.EnumerateFileSystemEntries(draussen));
        Assert.Equal(0, e.Kopiert);
        Assert.Contains(e.Meldungen, m => m.Contains("Verknüpfung", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "T-0821c Lehre BACKUP: Zurückspielen – Junction im Zielordner nach dem Planen und eine Zeile mit Ziel außerhalb des gewählten Ordners schreiben nichts")]
    public void Zurueckspielen_nur_im_zielordner()
    {
        var q = Dir("Quelle"); var z = Dir("Ziel"); var draussen = Dir("draussen");
        Schreibe(Path.Combine(q, "Urlaub", "Strand.txt"), "Sand");
        var a = new SicherAuftrag { Id = "s", Name = "Lehre", Quellen = [q], Ziel = z, Format = SicherFormat.Zip };
        var st = Sicherung.Sichern(Principal.LocalOwner, a, null, Jetzt, null).Stand;
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var wohin = Dir("Wiederhergestellt");
        using var leser = new Sicherung.Leser(st, null);
        // 1) Junction nach dem Planen
        var plan = Sicherung.Planen(leser, null, wohin, a.Quellen);
        Junction(Path.Combine(wohin, "Quelle"), draussen);
        var e = Sicherung.Zurueckspielen(Principal.LocalOwner, leser, plan, korb, Jetzt, null);
        Assert.Equal(0, e.Angelegt); Assert.True(e.Fehler > 0);
        Assert.Contains(e.Meldungen, m => m.Contains("Verknüpfung", StringComparison.Ordinal));
        Assert.Empty(Directory.EnumerateFileSystemEntries(draussen));
        // 2) Zeile, deren Ziel aus dem gewählten Ordner hinausführt (z. B. ein manipulierter Plan)
        var d = leser.Manifest.Dateien[0];
        var boese = new RueckPlan(st, [new RueckZeile { Datei = d, Ziel = Path.Combine(draussen, "rein.txt"), Wurzel = Dir("anders"), Aktion = RueckAktion.Anlegen }], "Test");
        var e2 = Sicherung.Zurueckspielen(Principal.LocalOwner, leser, boese, korb, Jetzt, null);
        Assert.Equal(0, e2.Angelegt); Assert.Equal(1, e2.Fehler);
        Assert.False(File.Exists(Path.Combine(draussen, "rein.txt")));
        var ohneWurzel = new RueckPlan(st, [new RueckZeile { Datei = d, Ziel = Path.Combine(wohin, "x.txt"), Aktion = RueckAktion.Anlegen }], "Test");
        Assert.Equal(1, Sicherung.Zurueckspielen(Principal.LocalOwner, leser, ohneWurzel, korb, Jetzt, null).Fehler);
    }
}
