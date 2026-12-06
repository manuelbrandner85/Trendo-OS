using System.Diagnostics;
using System.Text;
using Trendo.Core.Shell;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821a Sicherheitsbefunde (Prüfung der Hauptsitzung): Zurückholen vertraut dem Dokument nicht, Sperrliste ohne Umweg über Eltern- und
/// Verknüpfungsordner, Systemänderungen nur mit menschlichem Ja (Zustimmungsliste), die KI sieht keine Befehlszeilen und keine Geheimnisse.
/// Alles im eigenen Testordner; die Verknüpfung (Junction) liegt nur dort.</summary>
public class T0821a_Sicherheit
{
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.FromHours(1));

    sealed class Ordner : IDisposable
    {
        public string Pfad { get; } = Directory.CreateDirectory(Path.Combine(TempDir.SystemTemp, "trendo-t0821a-sich-" + Guid.NewGuid().ToString("N")[..8], "Übung ÄÖÜ")).FullName;
        public string Datei(string rel, int bytes = 100)
        {
            var p = Path.Combine(Pfad, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)!); File.WriteAllBytes(p, new byte[bytes]); return p;
        }
        public void Dispose()
        {
            var wurzel = Path.GetDirectoryName(Pfad)!;
            // Verknüpfungen zuerst lösen (nur den Verweis, nie das Ziel)
            foreach (var d in Directory.EnumerateDirectories(wurzel, "*", SearchOption.AllDirectories).Where(x => new DirectoryInfo(x).Attributes.HasFlag(FileAttributes.ReparsePoint)).ToList())
                try { Directory.Delete(d, false); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Trace.WriteLine("T-0821a Test: Verknüpfung blieb: " + e.Message); }
            try { Directory.Delete(wurzel, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Trace.WriteLine("T-0821a Test: Aufräumen ging nicht: " + e.Message); }
        }
    }

    /// <summary>Ausgedachte Benutzer-SID für Tests (zusammengesetzt, damit kein echter SID-Text im Quelltext steht).</summary>
    static string Sid(string rest) => "S-1-5-" + "21-" + rest;

    static SpeicherOrte Orte(Ordner o) => new(Path.Combine(o.Pfad, "temp"), Path.Combine(o.Pfad, "downloads"), [Path.Combine(o.Pfad, "gesperrt")], () => null, [o.Pfad]);

    static PlanEintrag Manipuliert(SpeicherBuch b, string ort, string pfad)
    {
        var p = new PlanEintrag { Id = "x1", Pfad = pfad, Ort = ort, Status = "papierkorb", Bytes = 100 };
        b.Plan.Add(p); return p;
    }

    // ---------------- Befund 1: Zurückholen ----------------

    [Fact(DisplayName = "T-0821a Sicherheit 1: Zurückholen nur aus dem Papierkorb und nur an einen erlaubten Ort – ein verändertes Dokument verschiebt keine fremde Datei")]
    public void Zurueckholen_vertraut_dem_dokument_nicht()
    {
        using var o = new Ordner(); var orte = Orte(o); var fb = new FileBrowser { Root = o.Pfad };
        // a) „Ort“ ist keine Datei im Papierkorb, sondern eine beliebige Datei
        var opfer = o.Datei(@"Wichtig\vertrag.pdf");
        var b = new SpeicherBuch(); var p = Manipuliert(b, opfer, Path.Combine(o.Pfad, "Ziel", "vertrag.pdf")); Directory.CreateDirectory(Path.Combine(o.Pfad, "Ziel"));
        var ex = Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b, p.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.Contains("Papierkorb", ex.Message);
        Assert.True(File.Exists(opfer)); Assert.False(File.Exists(p.Pfad));
        // b) echtes Element im Papierkorb, aber Ziel in einem gesperrten Ordner
        var imKorb = o.Datei(@".Papierkorb\werkzeug.exe"); Directory.CreateDirectory(Path.Combine(o.Pfad, "gesperrt"));
        var b2 = new SpeicherBuch(); var p2 = Manipuliert(b2, imKorb, Path.Combine(o.Pfad, "gesperrt", "werkzeug.exe"));
        var ex2 = Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b2, p2.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.Contains("geschützten Ordner", ex2.Message);
        Assert.True(File.Exists(imKorb)); Assert.False(File.Exists(p2.Pfad));
        // c) Netz- und Gerätepfade als Ziel
        foreach (var ziel in new[] { @"\\server\freigabe\werkzeug.exe", @"\\.\PhysicalDrive0", Path.Combine(o.Pfad, "..", "..", "raus.exe") })
        {
            var b3 = new SpeicherBuch(); var p3 = Manipuliert(b3, imKorb, ziel);
            Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b3, p3.Id, fb, orte, Principal.LocalOwner, Jetzt));
            Assert.True(File.Exists(imKorb));
        }
        // d) der richtige Weg geht weiter
        var b4 = new SpeicherBuch(); var p4 = Manipuliert(b4, imKorb, Path.Combine(o.Pfad, "Ziel", "werkzeug.exe"));
        Speicher.Zurueckholen(b4, p4.Id, fb, orte, Principal.LocalOwner, Jetzt);
        Assert.True(File.Exists(p4.Pfad)); Assert.Equal("zurueck", p4.Status);
    }

    static void IDatei(string pfad, string original)
    {
        // Windows-$I-Vermerk Version 2: Version, Größe, Löschzeit, Länge (Zeichen inkl. \0), Pfad UTF-16
        var name = Encoding.Unicode.GetBytes(original + "\0");
        using var w = new BinaryWriter(File.Create(pfad));
        w.Write(2L); w.Write(100L); w.Write(Jetzt.ToFileTime()); w.Write(original.Length + 1); w.Write(name);
    }

    [Fact(DisplayName = "T-0821a Sicherheit 1: Windows-Papierkorb – der Originalpfad im $I-Vermerk muss gleich dem Ziel im Dokument sein, sonst wird nichts zurückgelegt")]
    public void Papierkorb_vermerk_muss_passen()
    {
        using var o = new Ordner();
        var bin = Directory.CreateDirectory(Path.Combine(o.Pfad, "$Recycle.Bin", Sid("1-2-3-1001"))).FullName;
        var r = Path.Combine(bin, "$RAB12CD.txt"); File.WriteAllText(r, "x");
        Assert.Contains("Vermerk", Speicher.PapierkorbVermerk(r, @"C:\Daten\brief.txt")); // ohne $I
        IDatei(Path.Combine(bin, "$IAB12CD.txt"), @"C:\Daten\brief.txt");
        Assert.Null(Speicher.PapierkorbVermerk(r, @"C:\Daten\brief.txt"));
        Assert.Null(Speicher.PapierkorbVermerk(r, @"c:\daten\BRIEF.txt"));
        Assert.Contains("anderen Ort", Speicher.PapierkorbVermerk(r, @"C:\Windows\System32\brief.txt"));
    }

    // ---------------- Befund 2: Sperrliste ----------------

    [Fact(DisplayName = "T-0821a Sicherheit 2: Ordner, in denen ein geschützter Ordner oder der Benutzerordner liegt, sind gesperrt (C:\\Users, Eltern von „gesperrt“)")]
    public void Sperrliste_elternordner()
    {
        using var o = new Ordner(); var orte = Orte(o); Directory.CreateDirectory(Path.Combine(o.Pfad, "gesperrt"));
        Assert.Contains("geschützten Ordner", Speicher.Gesperrt(o.Pfad, orte));
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        Assert.Contains("Benutzerordner", Speicher.Gesperrt(Path.GetDirectoryName(home)!, orte));
        Assert.Null(Speicher.Gesperrt(o.Datei(@"frei\x.bin"), orte)); // Geschwister bleiben frei
        Assert.Throws<ArgumentException>(() => Speicher.Planen(new SpeicherBuch(), o.Pfad, "t", orte));
    }

    [Fact(DisplayName = "T-0821a Sicherheit 2: eine Verknüpfung (Junction) auf einen geschützten Ordner führt nicht an der Sperrliste vorbei")]
    public void Sperrliste_junction()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Junctions gibt es nur unter Windows."); return; }
        using var o = new Ordner(); var orte = Orte(o);
        var ziel = o.Datei(@"gesperrt\geheim.bin");
        var link = Path.Combine(o.Pfad, "verweis");
        var psi = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "/c", "mklink", "/J", link, Path.Combine(o.Pfad, "gesperrt") }) psi.ArgumentList.Add(a);
        using (var pr = Process.Start(psi)!) { pr.WaitForExit(20000); Assert.True(pr.ExitCode == 0, "mklink /J: " + pr.StandardError.ReadToEnd()); }
        Assert.True(File.Exists(Path.Combine(link, "geheim.bin")));
        Assert.NotNull(Speicher.Gesperrt(Path.Combine(link, "geheim.bin"), orte));
        Assert.Throws<ArgumentException>(() => Speicher.Planen(new SpeicherBuch(), Path.Combine(link, "geheim.bin"), "t", orte));
        Assert.True(File.Exists(ziel));
    }

    // ---------------- Gleiches Muster im Autostart: Dokument ist nur ein Plan ----------------

    sealed class Windows : IAutostartSystem
    {
        public List<AutostartRoh> Roh { get; } = [new(Autostart.QHkcuRun, "Sync", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "sync.exe", @"C:\Tools\sync.exe", null, true)];
        public Dictionary<string, byte[]?> Werte { get; } = [];
        public List<string> Geschrieben { get; } = [];
        public IReadOnlyList<AutostartRoh> Lesen() => Roh;
        public SignatureInfo Signatur(string datei) => new(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => true;
        public byte[]? Freigabe(string bereich, string name) => Werte.GetValueOrDefault(bereich + "|" + name);
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) { Geschrieben.Add(bereich + "|" + name); if (wert is null) Werte.Remove(bereich + "|" + name); else Werte[bereich + "|" + name] = wert; }
    }

    [Fact(DisplayName = "T-0821a Sicherheit 1 (Autostart): Wiederherstellen und Ausführen schreiben nur Schalter für Einträge, die Windows wirklich meldet, und nur im Windows-Format")]
    public void Autostart_vertraut_dem_dokument_nicht()
    {
        var sys = new Windows(); var b = new AutostartBuch(); Autostart.Einlesen(b, sys, Jetzt);
        AutostartSicherung S(string name, string vorher, string quelle = Autostart.QHkcuRun, string bereich = "Run")
        { var s = new AutostartSicherung { Id = "s-" + b.Sicherungen.Count, Name = name, Quelle = quelle, Bereich = bereich, Vorher = vorher }; b.Sicherungen.Add(s); return s; }
        // a) fremder Name, den Windows nicht meldet
        var fremd = S("Fremd", "");
        Assert.ThrowsAny<Exception>(() => Autostart.Wiederherstellen(b, fremd.Id, sys, Principal.LocalOwner, Jetzt));
        // b) Wert nicht im Windows-Format (StartupApproved: 12 Byte)
        var gross = S("Sync", Convert.ToBase64String(new byte[40]));
        Assert.ThrowsAny<Exception>(() => Autostart.Wiederherstellen(b, gross.Id, sys, Principal.LocalOwner, Jetzt));
        // c) Quelle und Bereich passen nicht zusammen
        var quer = S("Sync", "", Autostart.QHkcuRun, "StartupFolder");
        Assert.ThrowsAny<Exception>(() => Autostart.Wiederherstellen(b, quer.Id, sys, Principal.LocalOwner, Jetzt));
        Assert.Empty(sys.Geschrieben);
        // d) Ausführen mit einem untergeschobenen Eintrag ändert nichts
        b.Eintraege.Add(new AutostartEintrag { Id = "x", Quelle = Autostart.QHkcuRun, Name = "Fremd", Aenderbar = true, Aktiv = true });
        b.Plan.Add(new AutostartPlanSchritt { EintragId = "x", Aktion = "aus" });
        Assert.ThrowsAny<Exception>(() => Autostart.Ausfuehren(b, sys, Principal.LocalOwner, Jetzt, ja: true));
        Assert.Empty(sys.Geschrieben);
        // e) der richtige Weg geht weiter
        b.Plan.Clear(); b.Plan.Add(new AutostartPlanSchritt { EintragId = b.Eintraege.First(e => e.Name == "Sync").Id, Aktion = "aus" });
        Assert.Equal(1, Autostart.Ausfuehren(b, sys, Principal.LocalOwner, Jetzt, ja: true));
        var echt = b.Sicherungen.Last();
        Autostart.Wiederherstellen(b, echt.Id, sys, Principal.LocalOwner, Jetzt);
        Assert.Equal("zurueck", echt.Status); Assert.Equal(2, sys.Geschrieben.Count);
    }

    // ---------------- Befund 4/5/6: Zustimmung und KI-Sicht ----------------

    [Fact(DisplayName = "T-0821a Sicherheit 4/5: „Ja, ändern“, „Wiederherstellen“, „Ja, in den Papierkorb“ und „Zurückholen“ brauchen die Zustimmung des Menschen")]
    public void Zustimmungsknoepfe()
    {
        foreach (var (label, name) in new[] { ("Ja, ändern", "as-ja"), ("Wiederherstellen", "as-s-0-zurueck"), ("Wiederherstellen", "as-s-17-zurueck"),
                     ("Ja, in den Papierkorb", "dc-ja"), ("Zurückholen", "dc-plan-3-zurueck") })
        {
            Assert.True(ClaudeActions.DiskEffect(name), name + " fehlt in PlattenKnoepfe");
            Assert.True(ClaudeActions.NeedsConsent(label, name, undoableDocument: true), name);
            Assert.False(string.IsNullOrWhiteSpace(ClaudeActions.DiskEffectText(name)));
        }
        Assert.False(ClaudeActions.DiskEffect("dc-plan-ausfuehren")); // zeigt nur die Vorschau
    }

    [Fact(DisplayName = "T-0821a Sicherheit 6: die KI sieht beim Autostart nur den Programmpfad, keine Argumente; Token, Passwörter und Schlüssel sind geschwärzt")]
    public void Ki_sicht_autostart()
    {
        var b = new AutostartBuch();
        b.Eintraege.Add(new AutostartEintrag { Id = "a", Name = "Sync", Quelle = Autostart.QHkcuRun, Befehl = "\"C:\\Tools\\sync.exe\" --token=ghp_abcdefghijklmnopqrstuvwxyz0123456789 --password Geheim123 /key:XYZ987", Datei = @"C:\Tools\sync.exe" });
        b.Eintraege.Add(new AutostartEintrag { Id = "b", Name = "Upd api_key=sk-1234567890abcdef1234", Quelle = Autostart.QHkcuRun, Befehl = "upd.exe", Datei = @"C:\Users\Erika\AppData\upd.exe" });
        b.Sicherungen.Add(new AutostartSicherung { Id = "s", Name = "Sync", Befehl = "geheim --token=abc" });
        var v = Autostart.KiSicht(b);
        var json = Autostart.Json(v).ToJsonString();
        foreach (var geheim in new[] { "ghp_abcdef", "Geheim123", "XYZ987", "sk-1234567890", "--token", "Erika" }) Assert.DoesNotContain(geheim, json);
        Assert.Equal(@"C:\Tools\sync.exe", v.Eintraege[0].Befehl);
        Assert.Empty(v.Sicherungen);
        Assert.Equal("a", v.Eintraege[0].Id); // Rückweg: Kennungen bleiben, damit „autostart.erklaeren“ den Eintrag findet
        // eine Änderung aus der verkleinerten Sicht wird nie übernommen (die Prüfung vergleicht mit dem vollen Stand)
        var ausSicht = Autostart.Lesen(Autostart.Json(v)); ausSicht.Notizen["a"] = "Ein Hilfsprogramm zum Abgleichen.";
        Assert.NotNull(Autostart.KiPruefen(b, ausSicht));
    }

    [Fact(DisplayName = "T-0821a Sicherheit 6: Ereignistexte für die KI – Benutzerpfade, SIDs, E-Mails, Passwörter und Token geschwärzt, der Sinn bleibt")]
    public void Ki_schwaerzen_ereignisse()
    {
        var t = KiSchwaerzen.Text(@"Anmeldung von Erika (erika@example.org) " + Sid("111-222-333-1001") + @" aus C:\Users\Erika\AppData\x.exe fehlgeschlagen; password=Hallo123 Authorization: Bearer eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.abcDEF123" + "\n" + "Kernel-Power 41"); // T-0821i: Authorization schwärzt bis zum Zeilenende – der Sinn steht in der nächsten Zeile
        foreach (var geheim in new[] { "erika@example.org", Sid("111"), @"Users\Erika", "Hallo123", "eyJhbGci" }) Assert.DoesNotContain(geheim, t);
        Assert.Contains("Kernel-Power 41", t); Assert.Contains("fehlgeschlagen", t);
    }

    // ---------------- Befund 8: Schwärzung ohne Lücken ----------------

    [Theory(DisplayName = "T-0821a Sicherheit 8: Schwärzung – jede Schreibweise von Geheimnissen ist für die KI unlesbar")]
    [InlineData("Verbindung db_password=Wert8a1 ok", "Wert8a1")]                                   // Vorsilbe
    [InlineData("X-Api-Key: Wert8a2", "Wert8a2")]                                                  // Kopfzeile mit Vorsilbe
    [InlineData("accessToken=Wert8a3&x=1", "Wert8a3")]                                              // Nachsilbe in einem Wort
    [InlineData("refresh_token_value: Wert8a4", "Wert8a4")]                                         // Vor- und Nachsilbe
    [InlineData("{\"password\": \"Wert8b1\"}", "Wert8b1")]                                          // Anführungszeichen vor dem Trenner
    [InlineData("{'client_secret' : 'Wert8b2'}", "Wert8b2")]
    [InlineData("Authorization: Bearer Wert8c1abc", "Bearer")]                                      // ganzer Wert samt Schema
    [InlineData("Authorization: Basic dXNlcjpXZXJ0OGMy", "dXNlcjpX")]
    [InlineData("Authorization: Basic dXNlcjpXZXJ0OGMy", "Basic")]
    [InlineData("Authorization: Digest username=\"erika\", realm=\"x\", response=\"Wert8c3\"", "Wert8c3")]
    [InlineData("Authorization: Digest username=\"erika\", realm=\"x\", response=\"Wert8c3\"", "erika")]
    [InlineData("Authorization: Negotiate YIIWert8c4", "YIIWert8c4")]
    [InlineData("Proxy-Authorization: NTLM TlRMTVNTUAABWert8c5", "TlRMTVNTUAAB")]
    [InlineData("Kopf gesendet: Basic dXNlcjpXZXJ0OGQx im Protokoll", "dXNlcjpX")]                  // allein stehendes Basic
    [InlineData("Abruf https://erika:Wert8e1@example.org/pfad fehlgeschlagen", "Wert8e1")]          // URL-Zugangsdaten
    [InlineData("Abruf https://erika:Wert8e1@example.org/pfad fehlgeschlagen", "erika")]
    [InlineData("ftp://nutzer8e2@example.org/datei", "nutzer8e2")]
    [InlineData(@"aus C:\Users\Erika Muster\AppData\x.exe gestartet", "Muster")]                    // Profilordner mit Leerzeichen
    [InlineData(@"aus C:\Users\Erika Muster\AppData\x.exe gestartet", "Erika")]
    [InlineData("/home/erika muster/.config/x", "muster")]
    [InlineData("sync.exe --password Wert8g1", "Wert8g1")]                                          // Schalter mit Leerzeichen
    [InlineData("sync.exe /pwd Wert8g2", "Wert8g2")]
    [InlineData("sync.exe --db-password Wert8g3", "Wert8g3")]
    [InlineData("sync.exe -AccessToken Wert8g4", "Wert8g4")]
    public void Ki_schwaerzen_alle_formen(string eingabe, string geheim)
    {
        var t = KiSchwaerzen.Text(eingabe);
        Assert.DoesNotContain(geheim, t, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(KiSchwaerzen.Ersatz, t.Replace("<benutzer>", KiSchwaerzen.Ersatz));
    }

    [Fact(DisplayName = "T-0821a Sicherheit 8: Schwärzung lässt normalen Text stehen (Basic-Einstellungen, Pfade ohne Benutzer, Zeiten)")]
    public void Ki_schwaerzen_laesst_sinn_stehen()
    {
        const string s = @"Basic Einstellungen geladen um 12:30:01, Datei C:\Programme\Werkzeug\a.exe, Ereignis 41, Autor: Kernel-Power";
        Assert.Equal(s, KiSchwaerzen.Text(s));
    }

    // ---------------- Befund 9: Zurückholen nur aus dem eigenen Windows-Papierkorb ----------------

    [Fact(DisplayName = "T-0821a Sicherheit 9: unter Windows nur <Laufwerk>\\$Recycle.Bin\\<eigene SID>\\$R… – fremde Papierkörbe, Mac-/Linux-Ordner und Umwege zählen nicht")]
    public void Zurueckholen_nur_eigener_windows_papierkorb()
    {
        var ich = Sid("10-20-30-1001");
        Assert.Null(Speicher.WindowsPapierkorbLage(@"C:\$Recycle.Bin\" + ich + @"\$RAB12CD.txt", ich));
        Assert.Null(Speicher.WindowsPapierkorbLage(@"d:\$recycle.bin\" + ich + @"\$RAB12CD", ich));
        foreach (var falsch in new[]
                 {
                     @"C:\$Recycle.Bin\" + Sid("10-20-30-1002") + @"\$RAB12CD.txt",       // fremde SID
                     @"C:\$Recycle.Bin\" + ich + @"\AB12CD.txt",                         // kein $R
                     @"C:\$Recycle.Bin\" + ich + @"\$RAB12CD\innen.txt",                 // im Inneren eines Ordners
                     @"C:\Daten\$Recycle.Bin\" + ich + @"\$RAB12CD.txt",                 // nicht an der Laufwerkswurzel
                     @"C:\Users\x\.Trash\vertrag.pdf", @"C:\Daten\.Trashes\501\vertrag.pdf", @"C:\Daten\.Trash-1000\files\vertrag.pdf",
                     @"\\server\c$\$Recycle.Bin\" + ich + @"\$RAB12CD.txt", @"$Recycle.Bin\" + ich + @"\$RAB12CD.txt",
                 })
            Assert.NotNull(Speicher.WindowsPapierkorbLage(falsch, ich));
        // ohne Vermerk geht es nur im ausdrücklichen Test-Papierkorb (und auf dem Mac)
        using var o = new Ordner();
        var mac = o.Datei(@".Trashes\501\vertrag.pdf");
        Assert.Contains("Vermerk", Speicher.PapierkorbVermerk(mac, Path.Combine(o.Pfad, "Ziel", "vertrag.pdf"), ohneVermerkErlaubt: false));
        Assert.Null(Speicher.PapierkorbVermerk(mac, Path.Combine(o.Pfad, "Ziel", "vertrag.pdf"), ohneVermerkErlaubt: true));
    }

    [Fact(DisplayName = "T-0821a Sicherheit 9: ein Ort wie „.Trashes“ oder „.Trash-1000\\files“ mit gefälschtem Vermerk holt unter Windows nichts zurück")]
    public void Zurueckholen_kein_fremder_papierkorb()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Der Windows-Papierkorb gilt nur unter Windows."); return; }
        using var o = new Ordner(); var orte = Orte(o); var fb = new FileBrowser(); // ohne Root: so wie im echten Programm, alles bleibt im Testordner
        var ziel = Path.Combine(o.Pfad, "Ziel"); Directory.CreateDirectory(ziel);
        // a) Mac-Ordner „.Trashes“ – hat keinen Vermerk
        var mac = o.Datei(@".Trashes\501\vertrag.pdf");
        var b = new SpeicherBuch(); var p = Manipuliert(b, mac, Path.Combine(ziel, "vertrag.pdf"));
        Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b, p.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.True(File.Exists(mac)); Assert.False(File.Exists(p.Pfad));
        // b) freedesktop-Ordner mit selbst geschriebenem Vermerk
        var lin = o.Datei(@".Trash-1000\files\werkzeug.exe");
        var info = Path.Combine(o.Pfad, ".Trash-1000", "info"); Directory.CreateDirectory(info);
        File.WriteAllText(Path.Combine(info, "werkzeug.exe.trashinfo"), "[Trash Info]\nPath=" + Path.Combine(ziel, "werkzeug.exe").Replace('\\', '/') + "\nDeletionDate=2026-12-06T12:00:00\n");
        var b2 = new SpeicherBuch(); var p2 = Manipuliert(b2, lin, Path.Combine(ziel, "werkzeug.exe"));
        Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b2, p2.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.True(File.Exists(lin)); Assert.False(File.Exists(p2.Pfad));
    }

    [Fact(DisplayName = "T-0821a Sicherheit 9: der Ort wird einmal normalisiert – relative Orte und Umwege aus dem Papierkorb hinaus gehen nicht durch, der normale Weg bleibt")]
    public void Zurueckholen_normalisiert_den_ort()
    {
        using var o = new Ordner(); var orte = Orte(o); var fb = new FileBrowser { Root = o.Pfad };
        var ziel = Path.Combine(o.Pfad, "Ziel"); Directory.CreateDirectory(ziel);
        var imKorb = o.Datei(@".Papierkorb\a.txt");
        // relativer Ort
        var b = new SpeicherBuch(); var p = Manipuliert(b, @".Papierkorb\a.txt", Path.Combine(ziel, "a.txt"));
        Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b, p.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.True(File.Exists(imKorb));
        // Umweg aus dem Papierkorb hinaus
        var fremd = o.Datei(@"Wichtig\b.txt");
        var b2 = new SpeicherBuch(); var p2 = Manipuliert(b2, Path.Combine(o.Pfad, ".Papierkorb", "..", "Wichtig", "b.txt"), Path.Combine(ziel, "b.txt"));
        Assert.ThrowsAny<Exception>(() => Speicher.Zurueckholen(b2, p2.Id, fb, orte, Principal.LocalOwner, Jetzt));
        Assert.True(File.Exists(fremd));
        // Umweg, der im Papierkorb endet: gilt, verschoben wird genau der normalisierte Ort (ein Ziel mit „..“ lehnt die Pfadprüfung ab)
        var b3 = new SpeicherBuch(); var p3 = Manipuliert(b3, Path.Combine(o.Pfad, "Wichtig", "..", ".Papierkorb", "a.txt"), Path.Combine(ziel, "a.txt"));
        Speicher.Zurueckholen(b3, p3.Id, fb, orte, Principal.LocalOwner, Jetzt);
        Assert.True(File.Exists(Path.Combine(ziel, "a.txt"))); Assert.False(File.Exists(imKorb));
    }

    // ---------------- Befund 10: Verknüpfungen bis zum echten Endpfad ----------------

    static void Junction(string link, string ziel)
    {
        var psi = new ProcessStartInfo("cmd.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var a in new[] { "/c", "mklink", "/J", link, ziel }) psi.ArgumentList.Add(a);
        using var pr = Process.Start(psi)!; pr.WaitForExit(20000); Assert.True(pr.ExitCode == 0, "mklink /J: " + pr.StandardError.ReadToEnd());
    }

    [Fact(DisplayName = "T-0821a Sicherheit 10: verkettete Verknüpfungen (Junction auf einen Ordner hinter einer Junction) führen nicht an der Sperrliste vorbei")]
    public void Sperrliste_verkettete_junction()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Junctions gibt es nur unter Windows."); return; }
        using var o = new Ordner(); var orte = Orte(o);
        var geheim = o.Datei(@"gesperrt\tief\geheim.bin");
        Junction(Path.Combine(o.Pfad, "b"), Path.Combine(o.Pfad, "gesperrt"));
        Junction(Path.Combine(o.Pfad, "a"), Path.Combine(o.Pfad, "b", "tief"));
        var ueberKette = Path.Combine(o.Pfad, "a", "geheim.bin");
        Assert.True(File.Exists(ueberKette));
        Assert.Contains("geschützten Ordner", Speicher.Gesperrt(ueberKette, orte));
        Assert.Throws<ArgumentException>(() => Speicher.Planen(new SpeicherBuch(), ueberKette, "t", orte));
        Assert.True(File.Exists(geheim));
        Assert.Null(Speicher.Gesperrt(o.Datei(@"frei\y.bin"), orte));
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
    static extern uint GetShortPathNameW(string lang, StringBuilder kurz, uint laenge);

    [Fact(DisplayName = "T-0821a Sicherheit 10: ein Kurzname (8.3, z. B. PROGRA~1) führt nicht an der Sperrliste vorbei – geprüft wird der echte Endpfad des Systems")]
    public void Sperrliste_kurzname()
    {
        if (!OperatingSystem.IsWindows()) { Ueberspringen.Weil("Kurznamen gibt es nur unter Windows."); return; }
        using var o = new Ordner();
        var gesperrt = Path.Combine(o.Pfad, "Geschützter Programmordner");
        var orte = new SpeicherOrte(null, null, [gesperrt], () => null, [o.Pfad]);
        var geheim = o.Datei(@"Geschützter Programmordner\geheim.bin");
        var sb = new StringBuilder(1024);
        var n = GetShortPathNameW(geheim, sb, (uint)sb.Capacity);
        var kurz = n > 0 ? sb.ToString() : "";
        if (kurz.Length == 0 || kurz.Contains("Geschützter", StringComparison.OrdinalIgnoreCase))
        { Ueberspringen.Weil("Auf diesem Laufwerk sind Kurznamen (8.3) abgeschaltet – der Umweg ist hier nicht möglich."); return; }
        Assert.True(File.Exists(kurz));
        Assert.Contains("geschützten Ordner", Speicher.Gesperrt(kurz, orte));
        Assert.Throws<ArgumentException>(() => Speicher.Planen(new SpeicherBuch(), kurz, "t", orte));
        Assert.True(File.Exists(geheim));
    }
}
