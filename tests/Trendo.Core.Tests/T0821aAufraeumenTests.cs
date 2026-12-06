using System.Text;
using PdfSharp.Pdf.IO;
using Trendo.Core.Business;
using Trendo.Core.PromptAction;
using Trendo.Core.Shell;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821a (Etappe 0.9.139 „System“): Fachkerne „Speicher aufräumen“, „Autostart aufräumen“ und „Systemprotokolle“.
/// Kein Test berührt das echte System: Dateien nur in einem eigenen Testordner (Papierkorb = Ordner „.Papierkorb“ darin), Autostart und Protokolle über Ersatz-Schichten.
/// Der einzige Lauf gegen das echte System liest nur und läuft nur mit TRENDO_T0821A_SYSTEM=1.</summary>
public class T0821a_Aufraeumen
{
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.FromHours(1));

    sealed class Ordner : IDisposable
    {
        public string Pfad { get; } = Directory.CreateDirectory(Path.Combine(TempDir.SystemTemp, "trendo-t0821a-kern-" + Guid.NewGuid().ToString("N")[..8], "Übung ÄÖÜ")).FullName;
        public string Datei(string rel, int bytes, DateTimeOffset? zeit = null, byte fuell = 1)
        {
            var p = Path.Combine(Pfad, rel); Directory.CreateDirectory(Path.GetDirectoryName(p)!);
            var data = new byte[bytes]; Array.Fill(data, fuell); File.WriteAllBytes(p, data);
            if (zeit is { } z) File.SetLastWriteTimeUtc(p, z.UtcDateTime);
            return p;
        }
        public void Dispose() { try { Directory.Delete(Path.GetDirectoryName(Pfad)!, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine("T-0821a Test: Aufräumen ging nicht: " + e.Message); } }
    }

    static SpeicherOrte Orte(Ordner o) => new(Path.Combine(o.Pfad, "temp"), Path.Combine(o.Pfad, "downloads"), [Path.Combine(o.Pfad, "gesperrt")], () => new PapierkorbStand(1234, 2), [o.Pfad]);
    static AuditLog Audit(Ordner o) => new(Path.Combine(Path.GetDirectoryName(o.Pfad)!, "audit.jsonl"));

    // ======================= Speicher aufräumen =======================

    [Fact(DisplayName = "T-0821a Speicher: gesperrt sind Laufwerkswurzel, geschützte Ordner, Papierkorb-Ordner, Netzpfade und unvollständige Pfade – normale Dateien nicht")]
    public void Speicher_sperren()
    {
        using var o = new Ordner(); var orte = Orte(o);
        var ok = o.Datei("ok.bin", 10);
        Assert.Null(Speicher.Gesperrt(ok, orte));
        Assert.Contains("Laufwerk", Speicher.Gesperrt(Path.GetPathRoot(o.Pfad)!, orte));
        Assert.Contains("geschützten Ordner", Speicher.Gesperrt(o.Datei(@"gesperrt\x.bin", 10), orte));
        Assert.Contains("Verwaltungsordner", Speicher.Gesperrt(@"C:\$Recycle.Bin\S-1-5-18\x", orte));
        Assert.NotNull(Speicher.Gesperrt(@"\\server\freigabe\x.bin", orte));
        Assert.NotNull(Speicher.Gesperrt(@"relativ\x.bin", orte));
        Assert.Contains("Benutzerordner", Speicher.Gesperrt(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), orte));
        var ex = Assert.Throws<ArgumentException>(() => Speicher.Planen(new SpeicherBuch(), Path.Combine(o.Pfad, "gesperrt", "x.bin"), "t", orte));
        Assert.Contains("geschützten Ordner", ex.Message);
    }

    [Fact(DisplayName = "T-0821a Speicher: Einlesen findet große, alte und doppelte Dateien (Größe → 64 KB → SHA-256), Baum und Kacheln; Speichern und Laden über JSON")]
    public void Speicher_einlesen_und_laden()
    {
        using var o = new Ordner();
        var gross = o.Datei(@"Filme\gross.mkv", 3 * 1024 * 1024);
        var alt = o.Datei(@"Alt\alt.iso", 2 * 1024 * 1024, Jetzt.AddDays(-1000), 2);
        var d1 = o.Datei(@"A\doppelt.bin", 200 * 1024, null, 7); var d2 = o.Datei(@"B\Kopie von doppelt.bin", 200 * 1024, null, 7);
        o.Datei(@"C\gleich-gross-anders.bin", 200 * 1024, null, 8); // gleiche Größe, anderer Inhalt → kein Duplikat
        var b = new SpeicherBuch { Einstellungen = { GrossMb = 2, AltTage = 365, AltMinMb = 1, DoppeltMinKb = 100 } };
        var top = Speicher.Einlesen(b, o.Pfad, Jetzt);
        Assert.Equal(5, b.Dateien);
        Assert.Equal(3 * 1024 * 1024 + 2 * 1024 * 1024 + 3 * 200 * 1024, b.Gesamt);
        Assert.Equal([gross, alt], b.Gross.Select(x => x.Pfad));
        Assert.Equal([alt], b.Alt.Select(x => x.Pfad));
        var g = Assert.Single(b.Doppelt); Assert.Equal(2, g.Dateien.Count); Assert.Contains(d1, g.Dateien); Assert.Contains(d2, g.Dateien); Assert.Equal(64, g.Hash.Length);
        Assert.Equal("Filme", top.Children[0].Name); // größter Ordner zuerst
        var json = Speicher.Json(b).ToJsonString(); var zurueck = Speicher.Lesen(System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject());
        Assert.Equal(b.Gesamt, zurueck.Gesamt); Assert.Equal(b.Doppelt[0].Hash, zurueck.Doppelt[0].Hash);
        var k = Speicher.Knoten(zurueck)!; Assert.Equal(b.Gesamt, k.Bytes); Assert.Contains(k.Children, c => c.Name == "Filme" && c.Children.Any(x => x.Name == "gross.mkv"));
    }

    [Fact(DisplayName = "T-0821a Speicher: Plan → ohne Ja nichts, Kinderprofil nichts (rbac.denied), mit Ja in den Test-Papierkorb, Geändertes übersprungen, Zurückholen legt an den alten Platz")]
    public void Speicher_plan_ja_papierkorb_zurueck()
    {
        using var o = new Ordner(); var orte = Orte(o); var audit = Audit(o);
        var a = o.Datei(@"downloads\setup.exe", 5000); var c = o.Datei(@"downloads\geaendert.zip", 4000);
        var fb = new FileBrowser { Root = o.Pfad };
        var b = new SpeicherBuch();
        Speicher.Planen(b, a, "Installationsdatei", orte); Speicher.Planen(b, c, "Archiv", orte);
        Assert.Throws<ArgumentException>(() => Speicher.Planen(b, a, "doppelt", orte));
        Assert.Equal(9000, Speicher.Geplant(b));
        Assert.Throws<InvalidOperationException>(() => Speicher.Ausfuehren(b, fb, null, orte, Principal.LocalOwner, Jetzt, ja: false, audit));
        var kind = Assert.Throws<UnauthorizedAccessException>(() => Speicher.Ausfuehren(b, fb, null, orte, Principal.ChildProfile, Jetzt, ja: true, audit));
        Assert.Equal(SystemRechte.NurErwachseneSystem, kind.Message);
        Assert.True(File.Exists(a)); Assert.Contains("rbac.denied", File.ReadAllText(audit.FilePath));
        File.AppendAllText(c, "x"); // seit dem Plan geändert
        var r = Speicher.Ausfuehren(b, fb, null, orte, Principal.LocalOwner, Jetzt, ja: true, audit);
        Assert.Equal((1, 5000L, 1, 0), (r.Verschoben, r.Bytes, r.Uebersprungen, r.Fehler));
        Assert.False(File.Exists(a)); Assert.True(File.Exists(c));
        var pa = b.Plan.Single(p => p.Pfad == a); Assert.Equal("papierkorb", pa.Status); Assert.StartsWith(fb.TestTrash, pa.Ort); Assert.True(File.Exists(pa.Ort));
        Assert.Equal("uebersprungen", b.Plan.Single(p => p.Pfad == c).Status);
        Assert.Throws<UnauthorizedAccessException>(() => Speicher.Zurueckholen(b, pa.Id, fb, orte, Principal.ChildProfile, Jetzt, audit));
        Speicher.Zurueckholen(b, pa.Id, fb, orte, Principal.LocalOwner, Jetzt, audit);
        Assert.True(File.Exists(a)); Assert.Equal("zurueck", pa.Status);
        Assert.Throws<InvalidOperationException>(() => Speicher.Zurueckholen(b, pa.Id, fb, orte, Principal.LocalOwner, Jetzt, audit));
    }

    [Fact(DisplayName = "T-0821a Speicher: Laufwerk ohne Papierkorb → nichts gelöscht, übersprungen mit Grund")]
    public void Speicher_ohne_papierkorb_nichts_loeschen()
    {
        using var o = new Ordner(); var orte = Orte(o);
        var a = o.Datei("x.bin", 100);
        var fb = new FileBrowser { Root = o.Pfad, RecycleBinCheck = _ => false };
        var b = new SpeicherBuch(); Speicher.Planen(b, a, "t", orte);
        var r = Speicher.Ausfuehren(b, fb, null, orte, Principal.LocalOwner, Jetzt, ja: true);
        Assert.Equal((0, 1), (r.Verschoben, r.Uebersprungen)); Assert.True(File.Exists(a));
        Assert.Contains("nichts gelöscht", b.Plan[0].Meldung);
    }

    [Fact(DisplayName = "T-0821a Speicher: sichere Kategorien – Temp älter als 7 Tage ohne trendo*/claude, Download-Altlasten nach Endung und Alter, Papierkorb nur Anzeige")]
    public void Speicher_kategorien()
    {
        using var o = new Ordner(); var orte = Orte(o);
        var tAlt = o.Datei(@"temp\alt.tmp", 100, Jetzt.AddDays(-10)); o.Datei(@"temp\neu.tmp", 100, Jetzt.AddDays(-1));
        o.Datei(@"temp\trendo-fremd\x.tmp", 100, Jetzt.AddDays(-30)); Directory.SetLastWriteTimeUtc(Path.Combine(o.Pfad, "temp", "trendo-fremd"), Jetzt.AddDays(-30).UtcDateTime);
        o.Datei(@"temp\claude\y.tmp", 100, Jetzt.AddDays(-30));
        var dAlt = o.Datei(@"downloads\setup.msi", 100, Jetzt.AddDays(-200)); o.Datei(@"downloads\foto.jpg", 100, Jetzt.AddDays(-400)); var teil = o.Datei(@"downloads\halb.crdownload", 100, Jetzt.AddDays(-2));
        var b = new SpeicherBuch(); Speicher.KategorienLesen(b, orte, Jetzt);
        Assert.Equal([tAlt], b.Kategorien.Single(k => k.Id == "temp").Eintraege.Select(e => e.Pfad));
        Assert.Equal(new[] { dAlt, teil }.Order(), b.Kategorien.Single(k => k.Id == "downloads").Eintraege.Select(e => e.Pfad).Order());
        var pk = b.Kategorien.Single(k => k.Id == "papierkorb"); Assert.True(pk.NurAnzeigen); Assert.Equal(1234, pk.Bytes); Assert.Empty(pk.Eintraege);
    }

    [Fact(DisplayName = "T-0821a Speicher: Bericht CSV entschärft Formeln (auch in Pfaden), PDF ist lesbar")]
    public void Speicher_bericht()
    {
        using var o = new Ordner(); var orte = Orte(o);
        var boese = o.Datei("=HYPERLINK(1).bin", 100);
        var b = new SpeicherBuch(); Speicher.Einlesen(b, o.Pfad, Jetzt); Speicher.Planen(b, boese, "=1+1", orte);
        var csv = Speicher.Csv(b);
        Assert.DoesNotContain(";\"=", csv); Assert.Contains("'=1+1", csv);
        var pdf = Path.Combine(Path.GetDirectoryName(o.Pfad)!, "bericht.pdf"); Speicher.Pdf(b, pdf);
        using var d = PdfReader.Open(pdf, PdfDocumentOpenMode.Import); Assert.True(d.PageCount >= 1);
    }

    [Fact(DisplayName = "T-0821a Speicher: KI darf nur Gefundenes als „geplant“ vormerken – fremde Pfade, Ausführen und Listenänderungen werden abgelehnt")]
    public void Speicher_ki_pruefen()
    {
        var vorher = new SpeicherBuch { Gross = [new() { Pfad = @"C:\A\gross.bin", Bytes = 9 }] };
        var gut = BizJson.Clone(vorher); gut.Plan.Add(new PlanEintrag { Id = "pl1", Pfad = @"C:\A\gross.bin", Status = "geplant" });
        Assert.Null(Speicher.KiPruefen(vorher, gut));
        var fremd = BizJson.Clone(vorher); fremd.Plan.Add(new PlanEintrag { Id = "pl2", Pfad = @"C:\Windows\x.dll", Status = "geplant" });
        Assert.NotNull(Speicher.KiPruefen(vorher, fremd));
        var ausgefuehrt = BizJson.Clone(vorher); ausgefuehrt.Plan.Add(new PlanEintrag { Id = "pl3", Pfad = @"C:\A\gross.bin", Status = "papierkorb" });
        Assert.NotNull(Speicher.KiPruefen(vorher, ausgefuehrt));
        var liste = BizJson.Clone(vorher); liste.Einstellungen.GrossMb = 1;
        Assert.NotNull(Speicher.KiPruefen(vorher, liste));
    }

    [Fact(DisplayName = "T-0821a Speicher: Adapter „Prüfliste“ (speicher.pruefliste) – echter Lauf über die Studio-Kette, CSV mit erlaubt und gesperrt")]
    public void Speicher_adapter()
    {
        using var o = new Ordner(); var ok = o.Datei("weg.zip", 10);
        SpeicherPruefAdapter.OrteOverride = () => Orte(o);
        try
        {
            T0821aAdapterLauf.Run("STUDIO-DISKCLEAN-01", $"pfade: {ok}; {Path.GetPathRoot(o.Pfad)}", "pruefliste.csv", csv =>
            {
                Assert.Contains("darf in den Papierkorb", csv); Assert.Contains("Laufwerk", csv);
            });
        }
        finally { SpeicherPruefAdapter.OrteOverride = null; }
    }

    // ======================= Autostart aufräumen =======================

    /// <summary>Ersatz der Systemschicht: Einträge, Dateien, Signaturen und StartupApproved-Werte im Speicher.</summary>
    sealed class FakeAutostart : IAutostartSystem
    {
        public List<AutostartRoh> Roh { get; } = [];
        public HashSet<string> Dateien { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, SignatureInfo> Sig { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, byte[]?> Werte { get; } = [];
        public int Schreibzugriffe { get; private set; }
        public bool Verweigern { get; set; }
        public IReadOnlyList<AutostartRoh> Lesen() => Roh;
        public SignatureInfo Signatur(string datei) => Sig.TryGetValue(datei, out var s) ? s : new SignatureInfo(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => Dateien.Contains(datei);
        public byte[]? Freigabe(string bereich, string name) => Werte.GetValueOrDefault(bereich + "|" + name);
        public void FreigabeSetzen(string bereich, string name, byte[]? wert)
        {
            Schreibzugriffe++;
            if (bereich is not ("Run" or "StartupFolder")) throw new InvalidOperationException("Fake: fremder Bereich " + bereich);
            if (Verweigern) return; // Windows übernimmt nicht
            if (wert is null) Werte.Remove(bereich + "|" + name); else Werte[bereich + "|" + name] = wert;
        }
    }

    static FakeAutostart Beispiel()
    {
        var f = new FakeAutostart();
        f.Roh.Add(new(Autostart.QHkcuRun, "Chat", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "\"C:\\Programme\\Chat\\chat.exe\" /min", @"C:\Programme\Chat\chat.exe", null, true));
        f.Roh.Add(new(Autostart.QStartordner, "Notizen.lnk", @"C:\Users\Beispiel\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\Notizen.lnk", @"C:\Tools\notizen.exe", @"C:\Tools\notizen.exe", null, true));
        f.Roh.Add(new(Autostart.QHklmRun, "Weg", @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Alt\weg.exe", @"C:\Alt\weg.exe", null, true));
        f.Roh.Add(new(Autostart.QDienst, "Druckdienst", @"HKLM\SYSTEM\CurrentControlSet\Services\Druckdienst", @"C:\Windows\System32\spoolsv.exe", @"C:\Windows\System32\spoolsv.exe", null, true));
        f.Dateien.UnionWith([@"C:\Programme\Chat\chat.exe", @"C:\Tools\notizen.exe", @"C:\Windows\System32\spoolsv.exe"]);
        f.Sig[@"C:\Programme\Chat\chat.exe"] = new(SigState.Gueltig, "Beispiel Software GmbH", "");
        f.Sig[@"C:\Windows\System32\spoolsv.exe"] = new(SigState.Gueltig, "Microsoft Windows", "", ViaCatalog: true);
        return f;
    }

    [Fact(DisplayName = "T-0821a Autostart: Einlesen bewertet bekannt / unbekannt / Datei fehlt, fehlende zuerst; nur HKCU-Run und eigener Autostart-Ordner sind änderbar")]
    public void Autostart_einlesen()
    {
        var f = Beispiel(); var b = new AutostartBuch();
        Autostart.Einlesen(b, f, Jetzt);
        Assert.Equal(4, b.Eintraege.Count);
        Assert.Equal("Weg", b.Eintraege[0].Name); Assert.Equal("fehlt", b.Eintraege[0].Bewertung);
        var chat = b.Eintraege.Single(e => e.Name == "Chat"); Assert.Equal(("bekannt", "Beispiel Software GmbH", true), (chat.Bewertung, chat.Herausgeber, chat.Aenderbar));
        var notiz = b.Eintraege.Single(e => e.Name == "Notizen.lnk"); Assert.Equal(("unbekannt", "nicht signiert", true), (notiz.Bewertung, notiz.Signatur, notiz.Aenderbar));
        var dienst = b.Eintraege.Single(e => e.Name == "Druckdienst"); Assert.False(dienst.Aenderbar); Assert.True(dienst.Microsoft); Assert.Contains("(Windows-Katalog)", dienst.Signatur);
        Assert.Equal(Autostart.IdVon(Autostart.QHkcuRun, "chat"), chat.Id); // Kennung unabhängig von Groß-/Kleinschreibung
        var ex = Assert.Throws<InvalidOperationException>(() => Autostart.Planen(b, b.Eintraege.Single(e => e.Name == "Weg").Id, aus: true));
        Assert.Contains("Administratorrechten", ex.Message);
        Assert.Throws<InvalidOperationException>(() => Autostart.Planen(b, dienst.Id, aus: true));
        Assert.Equal(0, f.Schreibzugriffe);
    }

    [Fact(DisplayName = "T-0821a Autostart: Ausschalten nur mit Ja und als Erwachsener – erst Sicherung (Dokument und JSON-Datei), dann setzen, nachlesen; Wiederherstellen stellt den alten Wert her")]
    public void Autostart_aus_sicherung_wiederherstellen()
    {
        var f = Beispiel(); var b = new AutostartBuch(); Autostart.Einlesen(b, f, Jetzt);
        var chat = b.Eintraege.Single(e => e.Name == "Chat"); var notiz = b.Eintraege.Single(e => e.Name == "Notizen.lnk");
        f.Werte["StartupFolder|Notizen.lnk"] = Autostart.AnWert();
        Autostart.Planen(b, chat.Id, aus: true); Autostart.Planen(b, notiz.Id, aus: true);
        Assert.Equal(2, Autostart.Vorschau(b).Count);
        Assert.Throws<InvalidOperationException>(() => Autostart.Ausfuehren(b, f, Principal.LocalOwner, Jetzt, ja: false));
        Assert.Throws<UnauthorizedAccessException>(() => Autostart.Ausfuehren(b, f, Principal.ChildProfile, Jetzt, ja: true));
        Assert.Equal(0, f.Schreibzugriffe);
        using var o = new Ordner(); var sicher = Path.Combine(o.Pfad, "Sicherungen");
        Assert.Equal(2, Autostart.Ausfuehren(b, f, Principal.LocalOwner, Jetzt, ja: true, sicher));
        Assert.True(Autostart.IstAus(f.Werte["Run|Chat"])); Assert.True(Autostart.IstAus(f.Werte["StartupFolder|Notizen.lnk"]));
        Assert.Equal(12, f.Werte["Run|Chat"]!.Length); Assert.Equal(3, f.Werte["Run|Chat"]![0]);
        Assert.False(chat.Aktiv); Assert.Empty(b.Plan);
        Assert.Equal(2, Directory.GetFiles(sicher, "autostart-*.json").Length);
        var sChat = b.Sicherungen.Single(s => s.Name == "Chat"); Assert.Equal("", sChat.Vorher); // vorher kein Wert
        var sNotiz = b.Sicherungen.Single(s => s.Name == "Notizen.lnk"); Assert.Equal(Convert.ToBase64String(Autostart.AnWert()), sNotiz.Vorher);
        // erneutes Einlesen erkennt den Zustand aus StartupApproved
        Autostart.Einlesen(b, f, Jetzt); Assert.False(b.Eintraege.Single(e => e.Name == "Chat").Aktiv);
        Assert.Throws<UnauthorizedAccessException>(() => Autostart.Wiederherstellen(b, sChat.Id, f, Principal.ChildProfile, Jetzt));
        Autostart.Wiederherstellen(b, sChat.Id, f, Principal.LocalOwner, Jetzt);
        Autostart.Wiederherstellen(b, sNotiz.Id, f, Principal.LocalOwner, Jetzt);
        Assert.False(f.Werte.ContainsKey("Run|Chat")); Assert.Equal(Autostart.AnWert(), f.Werte["StartupFolder|Notizen.lnk"]);
        Assert.True(b.Eintraege.Single(e => e.Name == "Chat").Aktiv);
        Assert.Throws<InvalidOperationException>(() => Autostart.Wiederherstellen(b, sChat.Id, f, Principal.LocalOwner, Jetzt));
    }

    [Fact(DisplayName = "T-0821a Autostart: übernimmt Windows die Änderung nicht, gibt es einen klaren Fehler – die Sicherung bleibt")]
    public void Autostart_nicht_uebernommen()
    {
        var f = Beispiel(); f.Verweigern = true; var b = new AutostartBuch(); Autostart.Einlesen(b, f, Jetzt);
        Autostart.Planen(b, b.Eintraege.Single(e => e.Name == "Chat").Id, aus: true);
        var ex = Assert.Throws<IOException>(() => Autostart.Ausfuehren(b, f, Principal.LocalOwner, Jetzt, ja: true));
        Assert.Contains("nicht übernommen", ex.Message); Assert.Single(b.Sicherungen);
    }

    [Fact(DisplayName = "T-0821a Autostart: CSV entschärft Formeln; Vergleich mit eigener CSV und mit Autoruns-Spalten (Entry, Launch String) – neu, weg, geändert")]
    public void Autostart_csv_und_vergleich()
    {
        var f = Beispiel(); f.Roh.Add(new(Autostart.QHkcuRun, "=cmd|' /C calc'!A0", @"HKCU\…\Run", "@evil", null, null, true));
        var b = new AutostartBuch(); Autostart.Einlesen(b, f, Jetzt);
        var csv = Autostart.Csv(b);
        Assert.Contains("\"'=cmd|", csv); Assert.Contains("\"'@evil\"", csv);
        // eigener Stand: Rundweg ergibt keinen Unterschied
        Assert.Equal(5, Autostart.VergleichEinlesen(b, csv, "eigen.csv"));
        var v0 = Autostart.Vergleichen(b); Assert.Empty(v0.Neu); Assert.Empty(v0.Weg); Assert.Empty(v0.Geaendert);
        // Autoruns-artige CSV (Komma): Chat mit anderem Befehl, ein weggefallener Eintrag
        var ar = "Time,Entry Location,Entry,Enabled,Category,Profile,Description,Company,Image Path,Version,Launch String\r\n"
               + "x,HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run,Chat,enabled,Logon,Beispiel,,,c:\\programme\\chat\\chat.exe,,\"C:\\Programme\\Chat\\chat.exe\" /alt\r\n"
               + "x,HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run,Altlast,enabled,Logon,Beispiel,,,c:\\alt.exe,,c:\\alt.exe\r\n";
        Assert.Equal(2, Autostart.VergleichEinlesen(b, ar, "autoruns.csv"));
        var v = Autostart.Vergleichen(b);
        Assert.Equal(["c:\\alt.exe"], v.Weg); Assert.Equal(4, v.Neu.Count); // „Entry Location“ von Autoruns wird der Trendo-Quelle zugeordnet
        Assert.Equal("Chat", Assert.Single(v.Geaendert).Name); // Launch String (mit /alt) zählt, nicht Image Path
        Assert.Equal((Autostart.QHklm32Run, Autostart.QStartordnerAlle, Autostart.QDienst, Autostart.QHkcuRunOnce),
            (Autostart.QuelleAusOrt(@"HKLM\SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run"), Autostart.QuelleAusOrt(@"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Startup"),
             Autostart.QuelleAusOrt(@"HKLM\System\CurrentControlSet\Services"), Autostart.QuelleAusOrt(@"HKCU\Software\Microsoft\Windows\CurrentVersion\RunOnce")));
        Assert.Throws<InvalidDataException>(() => Autostart.VergleichEinlesen(b, "a;b\r\n1;2", "kaputt.csv"));
    }

    [Fact(DisplayName = "T-0821a Autostart: KI darf nur Notizen schreiben – ohne Befehle und Links, nur zu vorhandenen Einträgen")]
    public void Autostart_ki()
    {
        var f = Beispiel(); var vorher = new AutostartBuch(); Autostart.Einlesen(vorher, f, Jetzt); var id = vorher.Eintraege[0].Id;
        var gut = BizJson.Clone(vorher); gut.Notizen[id] = "Das ist ein Chatprogramm. Es muss nicht mit Windows starten; du kannst es später selbst öffnen.";
        Assert.Null(Autostart.KiPruefen(vorher, gut));
        var befehl = BizJson.Clone(vorher); befehl.Notizen[id] = "Gib einfach reg delete HKCU\\Software\\Run /v Chat ein, dann ist es weg.";
        Assert.Contains("Befehle", Autostart.KiPruefen(vorher, befehl));
        var link = BizJson.Clone(vorher); link.Notizen[id] = "Mehr dazu steht unter https://example.org/hilfe im Netz.";
        Assert.Contains("Links", Autostart.KiPruefen(vorher, link));
        var schalten = BizJson.Clone(vorher); schalten.Eintraege[0].Aktiv = false;
        Assert.NotNull(Autostart.KiPruefen(vorher, schalten));
    }

    [Fact(DisplayName = "T-0821a Autostart: Adapter „autostart.einschaetzen“ – Datei aus dem Befehl, Startort und Windows-Weg")]
    public void Autostart_adapter() =>
        T0821aAdapterLauf.Run("STUDIO-AUTOSTART-01", "befehl: \"C:\\Programme\\Beispiel\\start.exe\" /minimiert\nort: HKLM\\Software\\Microsoft\\Windows\\CurrentVersion\\Run\nname: Beispiel", "einschaetzung.txt", t =>
        {
            Assert.Contains(@"C:\Programme\Beispiel\start.exe", t); Assert.Contains("alle Benutzer", t); Assert.Contains("Trendo darf ausschalten: nein", t);
        });

    // ======================= Systemprotokolle =======================

    sealed class FakeEreignisse : IEreignisQuelle
    {
        public Dictionary<string, List<Ereignis>> Protokolle { get; } = [];
        public List<string> Gelesen { get; } = [];
        public IReadOnlyList<Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max)
        {
            Gelesen.Add(protokoll);
            if (!Protokolle.TryGetValue(protokoll, out var l)) throw new UnauthorizedAccessException("Zugriff verweigert (Fake)");
            return [.. l.Where(e => SysZeit.Lesen(e.Zeit) >= seit).Take(max)];
        }
        public IReadOnlyList<Ereignis> AusDatei(string evtx, int max) => throw new InvalidOperationException("Fake liest keine EVTX");
        public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel) { File.WriteAllText(ziel, "evtx"); return null; }
    }

    static Ereignis E(string p, int tage, int ebene, string quelle, int id, string text = "", long nr = 0) =>
        new() { Protokoll = p, Zeit = SysZeit.Iso(Jetzt.AddDays(-tage)), Ebene = ebene, Quelle = quelle, Id = id, Text = text, Datensatz = nr == 0 ? Random.Shared.NextInt64(1, long.MaxValue) : nr };

    [Fact(DisplayName = "T-0821a Ereignisse: Gruppen „was ist passiert“ – Bluescreen vor unerwartet aus vor Absturz; Filter nach Ebene, Protokoll, Quelle, ID, Zeit und Text")]
    public void Ereignisse_gruppen_und_filter()
    {
        var q = new FakeEreignisse();
        q.Protokolle["System"] = [E("System", 1, 1, "Microsoft-Windows-Kernel-Power", 41), E("System", 2, 2, "Microsoft-Windows-WER-SystemErrorReporting", 1001, "BugCheck 0x0000009f"),
            E("System", 3, 2, "Service Control Manager", 7000), E("System", 30, 2, "disk", 7)];
        q.Protokolle["Application"] = [E("Application", 1, 2, "Application Error", 1000, "Fehlerhafte Anwendung: spiel.exe"), E("Application", 2, 4, "MsiInstaller", 11707)];
        q.Protokolle["Setup"] = [E("Setup", 4, 2, "Microsoft-Windows-Servicing", 3)];
        var b = new EreignisBuch(); Ereignisse.Einlesen(b, q, Jetzt);
        Assert.Equal(6, b.Eintraege.Count); // disk vor 30 Tagen liegt außerhalb von 14 Tagen
        Assert.Equal("Dieser PC", b.Herkunft);
        var g = Ereignisse.Gruppen(Ereignisse.Gefiltert(b));
        Assert.Equal(["bluescreen", "aus", "absturz", "dienst", "update"], g.Select(x => x.Id));
        b.Filter.Ebenen = [1, 2, 3, 4]; Assert.Equal(6, Ereignisse.Gefiltert(b).Count);
        b.Filter.Protokolle = ["Application"]; Assert.Equal(2, Ereignisse.Gefiltert(b).Count);
        b.Filter.Protokolle = []; b.Filter.Quelle = "kernel"; Assert.Single(Ereignisse.Gefiltert(b));
        b.Filter.Quelle = ""; b.Filter.Ids = "41, 1000"; Assert.Equal(2, Ereignisse.Gefiltert(b).Count);
        b.Filter.Ids = "41x"; Assert.Throws<ArgumentException>(() => Ereignisse.Gefiltert(b));
        b.Filter.Ids = ""; b.Filter.Von = SysZeit.Iso(Jetzt.AddDays(-2.5)); Assert.Equal(4, Ereignisse.Gefiltert(b).Count);
        b.Filter.Von = ""; b.Filter.Text = "spiel.exe"; Assert.Single(Ereignisse.Gefiltert(b));
        var json = Ereignisse.Json(b).ToJsonString(); Assert.Equal(6, Ereignisse.Lesen(System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject()).Eintraege.Count);
    }

    [Fact(DisplayName = "T-0821a Ereignisse: ein nicht lesbares Protokoll wird gemeldet, nicht still übergangen; alle nicht lesbar → Fehler")]
    public void Ereignisse_nicht_lesbar()
    {
        var q = new FakeEreignisse(); q.Protokolle["System"] = [E("System", 1, 2, "x", 1)];
        var b = new EreignisBuch(); Ereignisse.Einlesen(b, q, Jetzt);
        Assert.Single(b.Eintraege); Assert.Contains("nicht lesbar", b.Protokoll[^1]); Assert.Contains("Installation (Setup)", b.Protokoll[^1]);
        Assert.Throws<InvalidOperationException>(() => Ereignisse.Einlesen(new EreignisBuch(), new FakeEreignisse(), Jetzt));
    }

    [Fact(DisplayName = "T-0821a Ereignisse: CSV-Rundweg mit Zeitzone und entschärften Formeln; CSV der Ereignisanzeige (deutsch, Beschreibung in Spalte 6); Zeitumstellung: doppelte Stunde = frühere, fehlende Stunde verschoben")]
    public void Ereignisse_csv_und_zeit()
    {
        var a = new List<Ereignis> { E("System", 1, 2, "=HYPERLINK(\"x\")", 41, "+Text mit Formel", 7) };
        var csv = Ereignisse.Csv(a);
        Assert.Contains("\"'=HYPERLINK", csv); Assert.Contains("\"'+Text", csv);
        var zurueck = Ereignisse.CsvLesen(csv);
        Assert.Equal(("=HYPERLINK(\"x\")", 41, "+Text mit Formel", a[0].Zeit), (zurueck[0].Quelle, zurueck[0].Id, zurueck[0].Text, zurueck[0].Zeit));
        var ea = "Ebene,Datum und Uhrzeit,Quelle,Ereignis-ID,Aufgabenkategorie\r\nFehler,25.10.2026 02:30:00,Application Error,1000,(100),\"Name der fehlerhaften Anwendung: spiel.exe\"\r\n";
        var l = Ereignisse.CsvLesen(ea, "Application");
        Assert.Equal(("Application", 2, "Application Error", 1000), (l[0].Protokoll, l[0].Ebene, l[0].Quelle, l[0].Id));
        Assert.Contains("spiel.exe", l[0].Text);
        var berlin = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "W. Europe Standard Time" : "Europe/Berlin");
        Assert.Equal(TimeSpan.FromHours(2), Ereignisse.ZeitAus("25.10.2026 02:30:00", berlin)!.Value.Offset); // doppelte Stunde → Sommerzeit (die frühere)
        Assert.Equal(new DateTimeOffset(2026, 3, 29, 3, 30, 0, TimeSpan.FromHours(2)), Ereignisse.ZeitAus("29.03.2026 02:30:00", berlin)); // gibt es nicht → 03:30 Sommerzeit
        Assert.Equal(TimeSpan.FromHours(1), Ereignisse.ZeitAus("2026-10-25T02:30:00+01:00")!.Value.Offset);
        Assert.Throws<InvalidDataException>(() => Ereignisse.CsvLesen("a;b\r\n1;2"));
        Assert.Throws<InvalidDataException>(() => Ereignisse.CsvLesen("Zeit;Quelle;Ereignis-ID\r\n01.12.2026 10:00:00;x;keine Zahl"));
    }

    [Fact(DisplayName = "T-0821a Ereignisse: Datei einlesen nur .evtx/.csv mit geprüftem Pfad; Herkunft zeigt die Datei")]
    public void Ereignisse_datei()
    {
        using var o = new Ordner();
        var p = Path.Combine(o.Pfad, "gespeichert.csv"); File.WriteAllText(p, Ereignisse.Csv([E("System", 1, 1, "Microsoft-Windows-Kernel-Power", 41, "", 3)]), new UTF8Encoding(true));
        var b = new EreignisBuch(); Assert.Equal(1, Ereignisse.DateiEinlesen(b, p, new FakeEreignisse(), Jetzt));
        Assert.Equal("Datei: gespeichert.csv", b.Herkunft);
        Assert.Throws<ArgumentException>(() => Ereignisse.DateiEinlesen(b, Path.Combine(o.Pfad, "x.exe"), new FakeEreignisse(), Jetzt));
        Assert.Throws<ArgumentException>(() => Ereignisse.DateiEinlesen(b, @"\\server\x.evtx", new FakeEreignisse(), Jetzt));
    }

    [Fact(DisplayName = "T-0821a Ereignisse: KI darf nur Erklärungen zu vorhandenen Einträgen schreiben")]
    public void Ereignisse_ki()
    {
        var vorher = new EreignisBuch { Eintraege = [E("System", 1, 1, "Microsoft-Windows-Kernel-Power", 41, "", 5)] };
        var k = vorher.Eintraege[0].Schluessel;
        var gut = BizJson.Clone(vorher); gut.Erklaerungen[k] = "Der PC ging aus, ohne herunterzufahren – zum Beispiel durch einen Stromausfall.";
        Assert.Null(Ereignisse.KiPruefen(vorher, gut));
        var fremd = BizJson.Clone(vorher); fremd.Erklaerungen["gibt|es|nicht|1"] = "Der PC ging aus, ohne herunterzufahren – zum Beispiel durch einen Stromausfall.";
        Assert.NotNull(Ereignisse.KiPruefen(vorher, fremd));
        var filter = BizJson.Clone(vorher); filter.Eintraege.Clear();
        Assert.NotNull(Ereignisse.KiPruefen(vorher, filter));
    }

    [Fact(DisplayName = "T-0821a Ereignisse: Adapter „ereignis.erklaeren“ – Kernel-Power 41 als „unerwartet ausgeschaltet“")]
    public void Ereignisse_adapter() =>
        T0821aAdapterLauf.Run("STUDIO-EVENTLOG-01", "quelle: Microsoft-Windows-Kernel-Power\nid: 41\nebene: kritisch", "erklaerung.txt", t => Assert.Contains("Unerwartet ausgeschaltet", t));

    // ======================= Rechte =======================

    [Fact(DisplayName = "T-0821a Rechte-Kern: Erwachsene dürfen das System ändern, das Kinderprofil nicht (Protokoll rbac.denied)")]
    public void RechteKern_system()
    {
        using var o = new Ordner(); var audit = Audit(o);
        Assert.True(SystemRechte.Darf(Principal.LocalOwner)); Assert.False(SystemRechte.Darf(Principal.ChildProfile));
        SystemRechte.Pruefen(Principal.LocalOwner, "x", audit);
        Assert.Throws<UnauthorizedAccessException>(() => SystemRechte.Pruefen(Principal.ChildProfile, "speicher.aufraeumen", audit));
        Assert.Contains("rbac.denied", File.ReadAllText(audit.FilePath));
    }

    // ======================= Echtläufe (nur lesen, nur mit Schalter) =======================

    [Fact(DisplayName = "T-0821a Echt (nur lesen): Autostarts und System-Protokoll dieses PCs lesen, EVTX-Kopie in einen Testordner und wieder einlesen – nur mit TRENDO_T0821A_SYSTEM=1")]
    public void Echt_nur_lesen()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0821A_SYSTEM") != "1") Ueberspringen.Weil("TRENDO_T0821A_SYSTEM=1 nicht gesetzt (Lesen am echten System nur auf Wunsch)");
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("nur unter Windows");
        var a = new AutostartBuch(); Autostart.Einlesen(a, new WindowsAutostart(), DateTimeOffset.Now);
        Assert.NotEmpty(a.Eintraege);
        var b = new EreignisBuch { Tage = 3 }; var q = new WindowsEreignisse(); Ereignisse.Einlesen(b, q, DateTimeOffset.Now, ["System"]);
        Assert.NotEmpty(b.Eintraege);
        using var o = new Ordner(); var ziel = Path.Combine(o.Pfad, "kopie.evtx");
        Assert.Equal(WindowsEreignisse.OhneTexte, q.ExportEvtx("System", DateTimeOffset.Now.AddDays(-1), ziel));
        Assert.True(new FileInfo(ziel).Length > 0); Assert.Empty(Directory.GetDirectories(o.Pfad)); // kein LocaleMetaData-Ordner neben der Kopie
        var c = new EreignisBuch(); Assert.True(Ereignisse.DateiEinlesen(c, ziel, q, DateTimeOffset.Now) > 0);
        var bericht = Environment.GetEnvironmentVariable("TRENDO_T0821A_BERICHT");
        if (bericht is { Length: > 0 })
            File.WriteAllText(bericht, $"Autostarts gelesen: {a.Eintraege.Count} (fehlt {a.Eintraege.Count(e => e.Bewertung == "fehlt")}, unbekannt {a.Eintraege.Count(e => e.Bewertung == "unbekannt")}, änderbar {a.Eintraege.Count(e => e.Aenderbar)})\n"
                + $"System-Protokoll 3 Tage: {b.Eintraege.Count} Einträge, Gruppen: {string.Join(", ", Ereignisse.Gruppen(b.Eintraege).Select(g => $"{g.Id} {g.Eintraege.Count}"))}\n"
                + $"EVTX-Kopie (1 Tag): {new FileInfo(ziel).Length} Bytes, wieder eingelesen: {c.Eintraege.Count} Einträge, Herkunft „{c.Herkunft}“\n");
    }
}

static class T0821aAdapterLauf
{
    /// <summary>Wie T0820c: echter Lauf über StudioWorkflow in einem frischen Kern, Artefakt muss geprüft (Verified) im Projekt liegen.</summary>
    public static void Run(string studio, string prompt, string artefakt, Action<string> check)
    {
        var all = PromptActions.CreateDefault();
        var root = Directory.CreateTempSubdirectory("trendo-t0821a-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true);
            var project = core.Projects.Create("probe", "Probe").Id;
            var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var req = new StudioPromptRequest("t0821a-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null));
            var done = wf.Los(project, wf.Start(req, ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            var file = core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath);
            check(File.ReadAllText(file, Encoding.UTF8));
        }
        finally { try { Directory.Delete(root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { System.Diagnostics.Trace.WriteLine("T-0821a: Testordner blieb: " + e.Message); } }
    }
}
