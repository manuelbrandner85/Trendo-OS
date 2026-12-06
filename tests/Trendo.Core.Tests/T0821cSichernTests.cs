using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using Trendo.Core;
using Trendo.Core.PromptAction;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821c „Daten sichern“ (Etappe 0.9.139 System): Kern von „Dateien synchronisieren“ (STUDIO-FILESYNC-01) und „Sicherung &amp; Wiederherstellen“
/// (STUDIO-BACKUP-01). Alles nur in eigenen Temp-Ordnern („t0821c-…“), die der Test wieder löscht; der Papierkorb ist ein Ersatz (<see cref="OrdnerPapierkorb"/>) –
/// der echte Papierkorb, echte Laufwerke und Systemorte werden nie berührt.</summary>
public sealed class T0821c_Sichern : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821c-kern-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    readonly AuditLog _audit;
    static readonly Principal Erw = Principal.LocalOwner, Kind = Principal.ChildProfile;
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);

    public T0821c_Sichern() { _audit = new AuditLog(Path.Combine(_root, "audit.jsonl")); }
    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    string Dir(string name) => Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
    static void Schreibe(string datei, string text, DateTime? zeit = null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(datei)!); File.WriteAllText(datei, text, new UTF8Encoding(false));
        if (zeit is { } t) File.SetLastWriteTimeUtc(datei, t);
    }
    static string Hash(string f) => Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(f)));
    static Dictionary<string, string> Baum(string d) => Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories)
        .Where(f => !f.Contains(Abgleich.Versionsordner)).ToDictionary(f => Path.GetRelativePath(d, f), Hash, StringComparer.OrdinalIgnoreCase);
    static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    AbgleichPaar Paar(string l, string r, AbgleichArt art) => new() { Id = "p1", Name = "Testpaar", Links = l, Rechts = r, Art = art };

    // ===================================================================== Dateien synchronisieren

    [Fact(DisplayName = "T-0821c FILESYNC Spiegeln: neu, geändert, nur rechts → Vorschau ändert nichts; nach Ja ist rechts gleich links, Altes liegt im (Ersatz-)Papierkorb; Umlaute und Pfade über 260 Zeichen")]
    public void Spiegeln_ende_zu_ende()
    {
        var l = Dir("Links Ä"); var r = Dir("Rechts Ü");
        var lang = string.Join("\\", Enumerable.Range(0, 6).Select(i => "Ordner mit langem Namen Nummer " + i + " äöüß"));
        Schreibe(Path.Combine(l, "Brief an Jürgen.txt"), "neu");
        Schreibe(Path.Combine(l, "Bericht.txt"), "Fassung 2", T0.AddHours(2)); Schreibe(Path.Combine(r, "Bericht.txt"), "Fassung 1", T0);
        Schreibe(Path.Combine(l, "gleich.txt"), "x", T0); Schreibe(Path.Combine(r, "gleich.txt"), "x", T0);
        Schreibe(Path.Combine(r, "alt", "weg.txt"), "nur rechts");
        Schreibe(Path.Combine(l, lang, "tief.txt"), "lang");
        Assert.True(Path.Combine(r, lang, "tief.txt").Length > 260);
        Schreibe(Path.Combine(l, "Thumbs.db"), "system"); // Standard-Ausschluss
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var p = Paar(l, r, AbgleichArt.Spiegeln);
        var vorherR = Baum(r);
        var plan = Abgleich.Vergleichen(p, null, korb, Jetzt);
        Assert.Equal(vorherR, Baum(r)); // Vergleichen ändert nichts
        Assert.Equal(AbgleichKategorie.NurLinks, plan.Zeilen.Single(z => z.Pfad == "Brief an Jürgen.txt").Kategorie);
        Assert.Equal(AbgleichKategorie.LinksNeuer, plan.Zeilen.Single(z => z.Pfad == "Bericht.txt").Kategorie);
        Assert.Equal(AbgleichAktion.LoeschenRechts, plan.Zeilen.Single(z => z.Pfad == Path.Combine("alt", "weg.txt")).Aktion);
        Assert.Equal(AbgleichKategorie.Gleich, plan.Zeilen.Single(z => z.Pfad == "gleich.txt").Kategorie);
        Assert.DoesNotContain(plan.Zeilen, z => z.Pfad.EndsWith("Thumbs.db"));
        Assert.Contains("entfernen (in den Papierkorb)", Abgleich.Zusammenfassung(plan));
        var e = Abgleich.Ausfuehren(Erw, plan, korb, _audit);
        Assert.Equal(0, e.Fehler);
        var lb = Baum(l); lb.Remove("Thumbs.db");
        Assert.Equal(lb.OrderBy(x => x.Key), Baum(r).OrderBy(x => x.Key));
        Assert.False(Directory.Exists(Path.Combine(r, "alt"))); // leerer Ordner weggeräumt
        Assert.Equal(2, korb.Weggeworfen.Count); // überschriebene Fassung 1 und weg.txt – nichts endgültig gelöscht
        Assert.Contains(Directory.EnumerateFiles(korb.Ordner), f => File.ReadAllText(f) == "Fassung 1");
        Assert.Equal(T0.AddHours(2), File.GetLastWriteTimeUtc(Path.Combine(r, "Bericht.txt"))); // Zeitstempel bleibt
        Assert.Empty(Directory.EnumerateFiles(r, "*.tmp", SearchOption.AllDirectories)); // keine Zwischendatei
        // zweiter Vergleich: alles gleich
        Assert.Equal("Beide Seiten sind gleich – nichts zu tun.", Abgleich.Zusammenfassung(Abgleich.Vergleichen(p, null, korb, Jetzt)));
    }

    [Fact(DisplayName = "T-0821c FILESYNC Aktualisieren: rechts Neueres wird nicht überschrieben (Konflikt), rechts wird nichts gelöscht")]
    public void Aktualisieren_loescht_nicht()
    {
        var l = Dir("aL"); var r = Dir("aR");
        Schreibe(Path.Combine(l, "a.txt"), "links alt", T0); Schreibe(Path.Combine(r, "a.txt"), "rechts neu!", T0.AddDays(1));
        Schreibe(Path.Combine(r, "nur-rechts.txt"), "bleibt"); Schreibe(Path.Combine(l, "neu.txt"), "kopieren");
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var plan = Abgleich.Vergleichen(Paar(l, r, AbgleichArt.Aktualisieren), null, korb, Jetzt);
        Assert.Equal(AbgleichKategorie.Konflikt, plan.Zeilen.Single(z => z.Pfad == "a.txt").Kategorie);
        Assert.Equal(AbgleichAktion.Nichts, plan.Zeilen.Single(z => z.Pfad == "nur-rechts.txt").Aktion);
        Abgleich.Ausfuehren(Erw, plan, korb, _audit);
        Assert.Equal("rechts neu!", File.ReadAllText(Path.Combine(r, "a.txt")));
        Assert.True(File.Exists(Path.Combine(r, "nur-rechts.txt"))); Assert.True(File.Exists(Path.Combine(r, "neu.txt")));
        Assert.Empty(korb.Weggeworfen);
    }

    [Fact(DisplayName = "T-0821c FILESYNC Zweiseitig: erster Lauf ohne Löschen; danach erkennt der gemerkte Stand Löschen, Änderungen je Seite und Konflikte")]
    public void Zweiseitig_mit_stand()
    {
        var l = Dir("zL"); var r = Dir("zR");
        Schreibe(Path.Combine(l, "nur-links.txt"), "L"); Schreibe(Path.Combine(r, "nur-rechts.txt"), "R");
        Schreibe(Path.Combine(l, "beide.txt"), "eins", T0); Schreibe(Path.Combine(r, "beide.txt"), "zwei", T0.AddHours(3));
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var p = Paar(l, r, AbgleichArt.Zweiseitig);
        var plan = Abgleich.Vergleichen(p, null, korb, Jetzt);
        Assert.Equal(AbgleichAktion.NachRechts, plan.Zeilen.Single(z => z.Pfad == "nur-links.txt").Aktion);
        Assert.Equal(AbgleichAktion.NachLinks, plan.Zeilen.Single(z => z.Pfad == "nur-rechts.txt").Aktion);
        var k = plan.Zeilen.Single(z => z.Pfad == "beide.txt");
        Assert.Equal(AbgleichKategorie.Konflikt, k.Kategorie); Assert.Equal(AbgleichAktion.Nichts, k.Aktion);
        k.Aktion = AbgleichAktion.NachLinks; // Person entscheidet: rechts gewinnt
        Assert.Contains(AbgleichAktion.NachLinks, Abgleich.Wahl(k));
        Abgleich.Ausfuehren(Erw, plan, korb, _audit);
        Assert.Equal("zwei", File.ReadAllText(Path.Combine(l, "beide.txt")));
        var standDatei = Path.Combine(_root, "stand", "p1.json");
        Abgleich.StandSpeichern(standDatei, Abgleich.NeuerStand(p));
        var stand = Abgleich.StandLaden(standDatei, p)!;
        Assert.Equal(3, stand.Dateien.Count);
        // jetzt: rechts gelöscht, links geändert, auf beiden Seiten geändert
        File.Delete(Path.Combine(r, "nur-links.txt"));
        Schreibe(Path.Combine(l, "nur-rechts.txt"), "R geändert links", T0.AddDays(2));
        Schreibe(Path.Combine(l, "beide.txt"), "links neu", T0.AddDays(3)); Schreibe(Path.Combine(r, "beide.txt"), "rechts auch neu", T0.AddDays(3).AddMinutes(5));
        var plan2 = Abgleich.Vergleichen(p, stand, korb, Jetzt);
        Assert.Equal(AbgleichAktion.LoeschenLinks, plan2.Zeilen.Single(z => z.Pfad == "nur-links.txt").Aktion);
        Assert.Equal(AbgleichAktion.NachRechts, plan2.Zeilen.Single(z => z.Pfad == "nur-rechts.txt").Aktion);
        Assert.Equal(AbgleichKategorie.Konflikt, plan2.Zeilen.Single(z => z.Pfad == "beide.txt").Kategorie);
        Abgleich.Ausfuehren(Erw, plan2, korb, _audit);
        Assert.False(File.Exists(Path.Combine(l, "nur-links.txt")));
        Assert.Equal("R geändert links", File.ReadAllText(Path.Combine(r, "nur-rechts.txt")));
        Assert.Equal("rechts auch neu", File.ReadAllText(Path.Combine(r, "beide.txt"))); // Konflikt unberührt
        Assert.Equal("links neu", File.ReadAllText(Path.Combine(l, "beide.txt")));
        // gemerkter Stand für andere Ordner gilt nicht; kaputter Stand meldet sich laut
        Assert.Null(Abgleich.StandLaden(standDatei, Paar(l, Dir("anders"), AbgleichArt.Zweiseitig)));
        File.WriteAllText(standDatei, "{ kaputt");
        Assert.Throws<InvalidDataException>(() => Abgleich.StandLaden(standDatei, p));
    }

    [Fact(DisplayName = "T-0821c FILESYNC Rechte-Kern: Kinderprofil darf vergleichen, aber nicht abgleichen – nichts geändert, Protokoll „rbac.denied“")]
    public void Kind_gleicht_nicht_ab()
    {
        var l = Dir("kL"); var r = Dir("kR");
        Schreibe(Path.Combine(l, "a.txt"), "neu"); Schreibe(Path.Combine(r, "b.txt"), "weg?");
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var plan = Abgleich.Vergleichen(Paar(l, r, AbgleichArt.Spiegeln), null, korb, Jetzt);
        var vorher = Baum(r);
        var ex = Assert.Throws<UnauthorizedAccessException>(() => Abgleich.Ausfuehren(Kind, plan, korb, _audit));
        Assert.Equal(Abgleich.NurErwachsene, ex.Message);
        Assert.Equal(vorher, Baum(r)); Assert.Empty(korb.Weggeworfen);
        Assert.Contains(_audit.ReadAll(), a => a.Action == "rbac.denied" && a.Detail.Contains("Abgleich ausführen"));
    }

    [Fact(DisplayName = "T-0821c FILESYNC: seit der Vorschau geänderte Datei wird übersprungen; ohne Papierkorb kommt Altes in den Versionsordner mit Zeitzone im Namen")]
    public void Geaendert_und_versionsordner()
    {
        var l = Dir("vL"); var r = Dir("vR");
        Schreibe(Path.Combine(l, "a.txt"), "neu A", T0.AddHours(5)); Schreibe(Path.Combine(r, "a.txt"), "alt A", T0);
        Schreibe(Path.Combine(l, "b.txt"), "neu B", T0.AddHours(5)); Schreibe(Path.Combine(r, "b.txt"), "alt B", T0);
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"), _ => true); // nachgebildeter USB-Stick ohne Papierkorb
        var plan = Abgleich.Vergleichen(Paar(l, r, AbgleichArt.Spiegeln), null, korb, Jetzt);
        Assert.Contains(plan.Hinweise, h => h.Contains("Versionsordner"));
        Schreibe(Path.Combine(r, "b.txt"), "inzwischen von Hand geändert", T0.AddHours(9));
        var e = Abgleich.Ausfuehren(Erw, plan, korb, _audit);
        Assert.Equal(1, e.Kopiert); Assert.Equal(1, e.Uebersprungen);
        Assert.Equal("inzwischen von Hand geändert", File.ReadAllText(Path.Combine(r, "b.txt")));
        var alt = Assert.Single(Directory.EnumerateFiles(Path.Combine(r, Abgleich.Versionsordner), "a.txt", SearchOption.AllDirectories));
        Assert.Equal("alt A", File.ReadAllText(alt));
        Assert.Matches(@"\d{4}-\d{2}-\d{2} \d{6} [+-]\d{4}$", Path.GetDirectoryName(alt)!); // Zeitpunkt mit Abstand zu UTC
    }

    [Fact(DisplayName = "T-0821c FILESYNC Pfade und Filter: Netz, Gerät, „..“, Windows-Ordner, ineinander liegende Ordner abgelehnt; Muster ohne Laufwerk und „..“")]
    public void Pfade_und_filter()
    {
        var l = Dir("pL");
        foreach (var bad in new[] { @"\\server\freigabe", "//server/x", @"\\?\C:\x", @"C:\a\..\b", "relativ\\pfad", "C:\\x:strom", @"C:\NUL" })
            Assert.NotEmpty(Abgleich.Pruefen(Paar(l, bad, AbgleichArt.Spiegeln)));
        Assert.Contains(Abgleich.Pruefen(Paar(l, Environment.GetFolderPath(Environment.SpecialFolder.Windows), AbgleichArt.Spiegeln)), x => x.Contains("schreibt Trendo nicht"));
        Assert.Contains(Abgleich.Pruefen(Paar(l, Path.Combine(l, "innen"), AbgleichArt.Spiegeln)), x => x.Contains("liegt im anderen") || x.Contains("gibt es nicht"));
        Directory.CreateDirectory(Path.Combine(l, "innen"));
        Assert.Contains(Abgleich.Pruefen(Paar(l, Path.Combine(l, "innen"), AbgleichArt.Spiegeln)), x => x.Contains("liegt im anderen"));
        Assert.Contains(Abgleich.Pruefen(Paar(l, Path.GetPathRoot(l)!, AbgleichArt.Spiegeln)), x => x.Contains("ganzes Laufwerk"));
        foreach (var m in new[] { "C:\\x", "..\\geheim", "*", "\\\\server\\x", "a|b", "" }) Assert.NotNull(DateiFilter.MusterProblem(m));
        var f = new DateiFilter(["*.tmp", "Cache\\", "Fotos\\Roh\\", "~$*"]);
        Assert.False(f.DateiDabei("a.TMP")); Assert.True(f.DateiDabei("a.txt")); Assert.False(f.DateiDabei("~$Brief.docx"));
        Assert.True(f.OrdnerAus("Projekt\\cache")); Assert.True(f.OrdnerAus("Fotos\\Roh")); Assert.False(f.OrdnerAus("Andere\\Fotos\\Roh"));
        var nur = new DateiFilter([], ["*.jpg"]); Assert.True(nur.DateiDabei("x\\y.JPG")); Assert.False(nur.DateiDabei("y.png"));
    }

    [Fact(DisplayName = "T-0821c FILESYNC: Verknüpfung (Junction) im Ordner wird nicht verfolgt und gemeldet – nie in fremde Ordner hinein")]
    public void Junction_nicht_verfolgt()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Junctions gibt es nur unter Windows.");
        var l = Dir("jL"); var r = Dir("jR"); var draussen = Dir("draussen");
        Schreibe(Path.Combine(draussen, "fremd.txt"), "nicht mitnehmen");
        var link = Path.Combine(l, "link");
        var p = Process.Start(new ProcessStartInfo("cmd.exe", ["/c", "mklink", "/J", link, draussen]) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
        p.WaitForExit(10000);
        if (!Directory.Exists(link)) Ueberspringen.Weil("Junction ließ sich im Temp-Ordner nicht anlegen.");
        var plan = Abgleich.Vergleichen(Paar(l, r, AbgleichArt.Spiegeln), null, new OrdnerPapierkorb(Path.Combine(_root, "korb")), Jetzt);
        Assert.DoesNotContain(plan.Zeilen, z => z.Pfad.Contains("fremd.txt"));
        Assert.Contains(plan.Hinweise, h => h.Contains("Verknüpfung nicht verfolgt"));
        Directory.Delete(link); // nur der Link
        Assert.True(File.Exists(Path.Combine(draussen, "fremd.txt")));
    }

    [Fact(DisplayName = "T-0821c FILESYNC Export und Profile: CSV entschärft Formeln, Zeit mit Zone; fremde Profile werden geprüft (Pfad, Muster), gute übernommen")]
    public void Csv_und_profile()
    {
        var l = Dir("cL"); var r = Dir("cR");
        Schreibe(Path.Combine(l, "=HYPERLINK(1).txt"), "x");
        var plan = Abgleich.Vergleichen(Paar(l, r, AbgleichArt.Spiegeln), null, new OrdnerPapierkorb(Path.Combine(_root, "korb")), Jetzt);
        var csv = Abgleich.PlanCsv(plan);
        Assert.Contains("\"'=HYPERLINK(1).txt\"", csv);
        var b = new AbgleichBuch(); var p = Abgleich.NeuesPaar(b, "=cmd|' /C calc'!A0"); p.Links = l; p.Rechts = r;
        Abgleich.Protokollieren(b, Abgleich.Eintrag(p, new AbgleichErgebnis(1, 0, 0, 0, 5, ["@SUMME(A1)"], false), Jetzt));
        var pc = Abgleich.ProtokollCsv(b);
        Assert.Contains("\"'=cmd|", pc); Assert.Contains("2026-12-06T12:00:00Z", pc); Assert.Contains("(UTC+", pc);
        var json = Abgleich.ProfileJson(b);
        var bad = json.Replace(r.Replace("\\", "\\\\"), "\\\\\\\\server\\\\x");
        var (neu, ab) = Abgleich.ProfileEinlesen(bad);
        Assert.Empty(neu); Assert.Single(ab);
        var (neu2, ab2) = Abgleich.ProfileEinlesen(json);
        Assert.Single(neu2); Assert.Empty(ab2); Assert.NotEqual(p.Id, neu2[0].Id); Assert.Equal("", neu2[0].LetzterLauf);
        Assert.Throws<InvalidDataException>(() => Abgleich.ProfileEinlesen("{\"format\":\"anders\"}"));
    }

    [Fact(DisplayName = "T-0821c Zeit: Zeitumstellung – 1 Stunde Unterschied (FAT) gilt auf Wunsch als gleich; Anzeige mit Abstand zu UTC im Sommer und Winter")]
    public void Zeit_und_zeitumstellung()
    {
        Assert.True(Abgleich.ZeitGleich(T0, T0.AddHours(1), true)); Assert.False(Abgleich.ZeitGleich(T0, T0.AddHours(1), false));
        Assert.True(Abgleich.ZeitGleich(T0, T0.AddSeconds(2), false)); Assert.False(Abgleich.ZeitGleich(T0, T0.AddSeconds(3), false));
        var alt = Zeit.Zone;
        try
        {
            Zeit.Zone = () => TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "W. Europe Standard Time" : "Europe/Berlin");
            Assert.Equal("06.12.2026 13:00 (UTC+01:00)", Zeit.Text(Jetzt));
            Assert.Equal("01.07.2026 14:00 (UTC+02:00)", Zeit.Text(new DateTimeOffset(2026, 7, 1, 12, 0, 0, TimeSpan.Zero)));
            // doppelte Stunde am 25.10.2026: 00:30 UTC und 01:30 UTC sind beide „02:30“ Ortszeit – mit Abstand unterscheidbar
            Assert.NotEqual(Zeit.Text(new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero)), Zeit.Text(new DateTimeOffset(2026, 10, 25, 1, 30, 0, TimeSpan.Zero)));
            Assert.Equal(new DateOnly(2026, 10, 25), Zeit.Tag(new DateTimeOffset(2026, 10, 24, 23, 30, 0, TimeSpan.Zero)));
        }
        finally { Zeit.Zone = alt; }
        Assert.Equal(Jetzt, Zeit.Lesen(Zeit.Iso(Jetzt)));
    }

    [Fact(DisplayName = "T-0821c FILESYNC Erinnerung: nur in Trendo, fällig nach N Tagen seit dem letzten Lauf")]
    public void Erinnerung()
    {
        var p = new AbgleichPaar { ErinnernTage = 7 };
        Assert.True(Abgleich.Faellig(p, Jetzt));
        p.LetzterLauf = Zeit.Iso(Jetzt.AddDays(-3)); Assert.False(Abgleich.Faellig(p, Jetzt));
        p.LetzterLauf = Zeit.Iso(Jetzt.AddDays(-7)); Assert.True(Abgleich.Faellig(p, Jetzt));
        p.ErinnernTage = 0; Assert.False(Abgleich.Faellig(p, Jetzt));
    }

    // ===================================================================== Sicherung & Wiederherstellen

    SicherAuftrag Auftrag(SicherFormat f, bool verschl = false)
    {
        var q = Dir("Quelle Fotos"); var z = Dir("Ziel USB");
        Schreibe(Path.Combine(q, "Urlaub", "Strand äöü.txt"), "Sand und Meer", T0);
        Schreibe(Path.Combine(q, "Liste.csv"), "a;b\n1;2", T0.AddDays(1));
        Schreibe(Path.Combine(q, "~$sperrdatei.docx"), "Office-Rest");
        return new SicherAuftrag { Id = "s1", Name = "Fotos", Quellen = [q], Ziel = z, Format = f, Verschluesselt = verschl };
    }

    [Theory(DisplayName = "T-0821c BACKUP Ordner und ZIP: Stand mit Inhaltsliste (SHA-256), Prüfen findet veränderte und fehlende Dateien")]
    [InlineData(SicherFormat.Ordner)]
    [InlineData(SicherFormat.Zip)]
    public void Sichern_und_pruefen(SicherFormat f)
    {
        var a = Auftrag(f);
        var e = Sicherung.Sichern(Erw, a, null, Jetzt, _audit);
        Assert.Equal(2, e.Dateien); Assert.True(e.Vollstaendig);
        Assert.Equal("stand-20261206-120000Z" + (f == SicherFormat.Zip ? ".zip" : ""), e.Stand.Name);
        var st = Assert.Single(Sicherung.Staende(a));
        var gut = Sicherung.Pruefen(st, null);
        Assert.True(gut.Gut, gut.Satz); Assert.Equal(2, gut.Ok);
        using (var l = new Sicherung.Leser(st, null))
        {
            var d = l.Manifest.Dateien.Single(x => x.Pfad == "Urlaub/Strand äöü.txt");
            Assert.Equal(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("Sand und Meer"))).ToLowerInvariant(), d.Sha256);
            Assert.Equal("2026-11-01T10:00:00Z", d.Geaendert);
        }
        // beschädigen
        if (f == SicherFormat.Ordner)
        {
            File.AppendAllText(Path.Combine(st.Pfad, "daten", "1", "Liste.csv"), "x");
            File.Delete(Path.Combine(st.Pfad, "daten", "1", "Urlaub", "Strand äöü.txt"));
        }
        else
        {
            using var z = ZipFile.Open(st.Pfad, ZipArchiveMode.Update);
            z.GetEntry("daten/1/Urlaub/Strand äöü.txt")!.Delete();
            var x = z.GetEntry("daten/1/Liste.csv")!; x.Delete(); using (var w = new StreamWriter(z.CreateEntry("daten/1/Liste.csv").Open())) w.Write("verändert");
        }
        var b = Sicherung.Pruefen(st, null);
        Assert.False(b.Gut); Assert.Single(b.Fehlend); Assert.Single(b.Veraendert);
    }

    [Fact(DisplayName = "T-0821c BACKUP verschlüsselt (AES-256-GCM): Passwort nie gespeichert, falsches Passwort und veränderte Datei werden erkannt, richtiges Passwort prüft grün")]
    public void Verschluesselt()
    {
        var a = Auftrag(SicherFormat.Zip, true);
        var zw = Sicherung.ZwischenOrdnerTest = Path.Combine(Path.GetDirectoryName(a.Ziel)!, "zwischen"); // T-0821k2: eigener Ordner der Zwischendateien (nur in diesem Ablauf)
        Assert.Throws<InvalidOperationException>(() => Sicherung.Sichern(Erw, a, "kurz", Jetzt, _audit));
        var e = Sicherung.Sichern(Erw, a, "Richtiges Passwort 123", Jetzt, _audit, wiederholungen: 1000);
        Assert.EndsWith(".zip.tsich", e.Stand.Name); Assert.Equal(StandArt.Tresor, e.Stand.Art);
        var roh = File.ReadAllBytes(e.Stand.Pfad);
        Assert.DoesNotContain("Strand", Encoding.UTF8.GetString(roh)); Assert.DoesNotContain("manifest", Encoding.UTF8.GetString(roh)); // nichts im Klartext
        Assert.DoesNotContain("Richtiges Passwort", Sicherung.Json(new SicherBuch { Auftraege = [a] }).ToJsonString());
        Assert.True(Sicherung.Pruefen(e.Stand, "Richtiges Passwort 123").Gut);
        var ex = Assert.Throws<CryptographicException>(() => Sicherung.Pruefen(e.Stand, "Falsches Passwort 123"));
        Assert.Equal(Tresor.FalschOderVeraendert, ex.Message);
        roh[roh.Length / 2] ^= 0x01; File.WriteAllBytes(e.Stand.Pfad, roh);
        Assert.Throws<CryptographicException>(() => Sicherung.Pruefen(e.Stand, "Richtiges Passwort 123"));
        Assert.True(Directory.Exists(zw)); Assert.Empty(Directory.EnumerateFiles(zw)); // Zwischendatei der Entschlüsselung war da und ist weg (T-0821k2: im eigenen Ordner)
    }

    [Theory(DisplayName = "T-0821c Tresor: Blockgrenzen (0, 1 MiB, 1 MiB + 1, 3 MiB) – hin und zurück gleich; abgeschnittene oder vertauschte Blöcke fallen auf")]
    [InlineData(0)]
    [InlineData(Tresor.Block)]
    [InlineData(Tresor.Block + 1)]
    [InlineData(3 * Tresor.Block)]
    public void Tresor_bloecke(int n)
    {
        var klar = RandomNumberGenerator.GetBytes(n);
        using var v = new MemoryStream();
        Tresor.Verschluesseln(new MemoryStream(klar), v, "Passwort mit Länge", 1000);
        var g = v.ToArray();
        using var zurueck = new MemoryStream();
        Tresor.Entschluesseln(new MemoryStream(g), zurueck, "Passwort mit Länge");
        Assert.Equal(klar, zurueck.ToArray());
        if (n > Tresor.Block)
        {
            var blockLaenge = 4 + Tresor.Block + 16;
            var gekuerzt = g[..(44 + blockLaenge)]; // nur der erste volle Block – das Ende fehlt
            Assert.Throws<CryptographicException>(() => Tresor.Entschluesseln(new MemoryStream(gekuerzt), new MemoryStream(), "Passwort mit Länge"));
        }
        Assert.Throws<CryptographicException>(() => Tresor.Entschluesseln(new MemoryStream(g), new MemoryStream(), "anderes Passwort!"));
    }

    [Fact(DisplayName = "T-0821c BACKUP Zurückspielen: anderer Ordner legt an; vorhandene Dateien standardmäßig übersprungen; „Ersetzen“ legt die heutige Fassung in den (Ersatz-)Papierkorb; Original nur für Quellen des Auftrags")]
    public void Zurueckspielen()
    {
        var a = Auftrag(SicherFormat.Zip);
        var st = Sicherung.Sichern(Erw, a, null, Jetzt, _audit).Stand;
        var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb"));
        var wohin = Dir("Wiederhergestellt");
        using (var l = new Sicherung.Leser(st, null))
        {
            var plan = Sicherung.Planen(l, null, wohin, a.Quellen);
            Assert.All(plan.Zeilen, z => Assert.Equal(RueckAktion.Anlegen, z.Aktion));
            var e = Sicherung.Zurueckspielen(Erw, l, plan, korb, Jetzt, _audit);
            Assert.Equal(2, e.Angelegt);
            Assert.Equal("Sand und Meer", File.ReadAllText(Path.Combine(wohin, "Quelle Fotos", "Urlaub", "Strand äöü.txt")));
            Assert.Equal(T0, File.GetLastWriteTimeUtc(Path.Combine(wohin, "Quelle Fotos", "Urlaub", "Strand äöü.txt")));
        }
        // Original: heute geändert → Standard „überspringen“, nichts überschrieben
        var orig = Path.Combine(a.Quellen[0], "Liste.csv");
        File.WriteAllText(orig, "heute geändert");
        using (var l = new Sicherung.Leser(st, null))
        {
            var plan = Sicherung.Planen(l, l.Manifest.Dateien.Where(d => d.Pfad == "Liste.csv"), null, a.Quellen);
            var z = Assert.Single(plan.Zeilen); Assert.True(z.Vorhanden); Assert.Equal(RueckAktion.Ueberspringen, z.Aktion);
            Sicherung.Zurueckspielen(Erw, l, plan, korb, Jetzt, _audit);
            Assert.Equal("heute geändert", File.ReadAllText(orig));
            z.Aktion = RueckAktion.Ersetzen; // ausdrücklich gewählt
            var e = Sicherung.Zurueckspielen(Erw, l, plan, korb, Jetzt, _audit);
            Assert.Equal(1, e.Ersetzt);
            Assert.Equal("a;b\n1;2", File.ReadAllText(orig));
            Assert.Contains(Directory.EnumerateFiles(korb.Ordner), f => File.ReadAllText(f) == "heute geändert");
            // Originalort gehört nicht zum Auftrag → abgelehnt
            Assert.Throws<InvalidOperationException>(() => Sicherung.Planen(l, null, null, [Dir("fremder Auftrag")]));
        }
    }

    [Fact(DisplayName = "T-0821c BACKUP fremde Inhaltsliste: „..“, Laufwerk, Datenstrom, Gerätename werden nie zurückgespielt; ZIP-Eintrag außerhalb der Liste wird ignoriert")]
    public void Fremde_inhaltsliste()
    {
        var a = Auftrag(SicherFormat.Zip);
        var st = Sicherung.Sichern(Erw, a, null, Jetzt, _audit).Stand;
        using (var z = ZipFile.Open(st.Pfad, ZipArchiveMode.Update))
        {
            var m = z.GetEntry("manifest.json")!; string text; using (var r = new StreamReader(m.Open())) text = r.ReadToEnd(); m.Delete();
            var mm = System.Text.Json.JsonSerializer.Deserialize<SicherManifest>(text, new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase })!;
            foreach (var bad in new[] { "../../böse.txt", "C:/Windows/x.txt", "a/b:strom", "CON.txt", "ordner/NUL", "x/ /y" })
                mm.Dateien.Add(new SicherDatei { Q = 1, Pfad = bad, Groesse = 1, Sha256 = new string('a', 64) });
            using (var w = new StreamWriter(z.CreateEntry("manifest.json").Open())) w.Write(Sicherung.ManifestText(mm));
            using (var w = new StreamWriter(z.CreateEntry("../../ausserhalb.txt").Open())) w.Write("böse");
        }
        using var l = new Sicherung.Leser(st, null);
        Assert.Equal(6, l.Ungueltig.Count); Assert.Equal(2, l.Manifest.Dateien.Count);
        var wohin = Dir("rueck");
        var plan = Sicherung.Planen(l, null, wohin, a.Quellen);
        Sicherung.Zurueckspielen(Erw, l, plan, new OrdnerPapierkorb(Path.Combine(_root, "korb")), Jetzt, _audit);
        Assert.Equal(2, Directory.EnumerateFiles(wohin, "*", SearchOption.AllDirectories).Count());
        Assert.False(File.Exists(Path.Combine(_root, "böse.txt"))); Assert.False(File.Exists(Path.Combine(_root, "ausserhalb.txt")));
        Assert.Equal(6, Sicherung.Pruefen(st, null).Ungueltig.Count);
    }

    [Fact(DisplayName = "T-0821c BACKUP Rechte-Kern: Kinderprofil darf nicht sichern, zurückspielen oder aufräumen – nichts geschrieben, „rbac.denied“; Prüfen darf es")]
    public void Kind_sichert_nicht()
    {
        var a = Auftrag(SicherFormat.Ordner);
        Assert.Equal(Sicherung.NurErwachsene, Assert.Throws<UnauthorizedAccessException>(() => Sicherung.Sichern(Kind, a, null, Jetzt, _audit)).Message);
        Assert.Empty(Directory.EnumerateFileSystemEntries(a.Ziel));
        var st = Sicherung.Sichern(Erw, a, null, Jetzt, _audit).Stand;
        Assert.True(Sicherung.Pruefen(st, null).Gut); // lesen darf jedes Profil
        var wohin = Dir("kindziel");
        using (var l = new Sicherung.Leser(st, null))
        {
            var plan = Sicherung.Planen(l, null, wohin, a.Quellen);
            Assert.Throws<UnauthorizedAccessException>(() => Sicherung.Zurueckspielen(Kind, l, plan, new OrdnerPapierkorb(Path.Combine(_root, "korb")), Jetzt, _audit));
        }
        Assert.Empty(Directory.EnumerateFileSystemEntries(wohin));
        Assert.Throws<UnauthorizedAccessException>(() => Sicherung.Aufraeumen(Kind, a, [st], new OrdnerPapierkorb(Path.Combine(_root, "korb")), true, _audit));
        Assert.True(Directory.Exists(st.Pfad));
        Assert.True(_audit.ReadAll().Count(x => x.Action == "rbac.denied") >= 3);
    }

    [Fact(DisplayName = "T-0821c BACKUP: belegte Datei steht in „nicht gesichert“ (Stand unvollständig); Ziel in der Quelle abgelehnt; zu wenig Platz bricht vor dem Schreiben ab")]
    public void Belegt_ziel_platz()
    {
        var a = Auftrag(SicherFormat.Zip);
        var gesperrt = Path.Combine(a.Quellen[0], "offen.xlsx"); File.WriteAllText(gesperrt, "in Excel offen");
        using (new FileStream(gesperrt, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var e = Sicherung.Sichern(Erw, a, null, Jetzt, _audit);
            Assert.False(e.Vollstaendig); Assert.Contains(e.NichtGesichert, x => x.StartsWith("offen.xlsx"));
        }
        var b = new SicherAuftrag { Name = "x", Quellen = [a.Quellen[0]], Ziel = Path.Combine(a.Quellen[0], "Sicherung") };
        Assert.Contains(Sicherung.Pruefen(b), x => x.Contains("ineinander"));
        var alt = Sicherung.FreierPlatz;
        try
        {
            Sicherung.FreierPlatz = _ => 3;
            var ex = Assert.Throws<IOException>(() => Sicherung.Sichern(Erw, a, null, Jetzt.AddHours(1), _audit));
            Assert.Contains("zu wenig Platz", ex.Message);
        }
        finally { Sicherung.FreierPlatz = alt; }
        Assert.Single(Sicherung.Staende(a)); // nur der erste Stand
        Assert.Empty(Directory.EnumerateFileSystemEntries(Sicherung.AuftragsOrdner(a), "*.partial"));
    }

    [Fact(DisplayName = "T-0821c BACKUP Aufbewahrung: letzte N, je Tag und je Monat (Ortszeit, über die Zeitumstellung); neuester bleibt; ohne Papierkorb nur mit ausdrücklichem Ja endgültig")]
    public void Aufbewahrung()
    {
        var a = Auftrag(SicherFormat.Ordner); a.BehaltenLetzte = 2; a.BehaltenTage = 2; a.BehaltenMonate = 2;
        var alt = Zeit.Zone;
        try
        {
            Zeit.Zone = () => TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "W. Europe Standard Time" : "Europe/Berlin");
            var zeiten = new[] { new DateTimeOffset(2026, 8, 30, 10, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 9, 30, 10, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 24, 22, 30, 0, TimeSpan.Zero), // = 25.10. 00:30 Ortszeit
                new DateTimeOffset(2026, 10, 25, 0, 30, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 25, 1, 30, 0, TimeSpan.Zero), new DateTimeOffset(2026, 10, 26, 9, 0, 0, TimeSpan.Zero) };
            foreach (var t in zeiten) Sicherung.Sichern(Erw, a, null, t, _audit);
            var st = Sicherung.Staende(a);
            Assert.Equal(6, st.Count);
            var weg = Sicherung.Aussortieren(a, st);
            // behalten: letzte 2 (26.10., 25.10. 01:30Z), Tage: 26.10. und 25.10. (neuester), Monate: Oktober (26.10.) und September → weg: 25.10. 00:30Z, 24.10. 22:30Z (=25.10. Ortszeit), August
            Assert.Equal(3, weg.Count);
            Assert.Contains(weg, s => s.Zeit == zeiten[0]); Assert.Contains(weg, s => s.Zeit == zeiten[2]); Assert.Contains(weg, s => s.Zeit == zeiten[3]);
            var ohne = new OrdnerPapierkorb(Path.Combine(_root, "korb"), _ => true);
            var (n, meld) = Sicherung.Aufraeumen(Erw, a, weg, ohne, false, _audit);
            Assert.Equal(0, n); Assert.Equal(3, meld.Count); Assert.Equal(6, Sicherung.Staende(a).Count); // ohne Bestätigung bleibt alles
            var korb = new OrdnerPapierkorb(Path.Combine(_root, "korb2"));
            (n, _) = Sicherung.Aufraeumen(Erw, a, weg, korb, false, _audit);
            Assert.Equal(3, n); Assert.Equal(3, Sicherung.Staende(a).Count); Assert.Equal(3, korb.Weggeworfen.Count);
            Assert.Throws<InvalidOperationException>(() => Sicherung.Aufraeumen(Erw, a, Sicherung.Staende(a), korb, true, _audit)); // nie alle
            // ein Stand eines anderen Auftrags wird nie angerührt
            var fremd = new SicherStand(Path.Combine(a.Ziel, "anderer", "stand-20260101-000000Z"), StandArt.Ordner, zeiten[0], 0);
            var (n2, m2) = Sicherung.Aufraeumen(Erw, a, [fremd], korb, true, _audit);
            Assert.Equal(0, n2); Assert.Contains("gehört nicht", m2[0]);
        }
        finally { Zeit.Zone = alt; }
    }

    [Fact(DisplayName = "T-0821c BACKUP: Stand aus einem fremden Ort öffnen (Ordner oder ZIP) – nur mit gültigem Namen, unfertige „.partial“ zählen nie; Inhalt als CSV entschärft")]
    public void Stand_oeffnen_und_csv()
    {
        var a = Auftrag(SicherFormat.Zip);
        var st = Sicherung.Sichern(Erw, a, null, Jetzt, _audit).Stand;
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(st.Pfad)!, "stand-20261207-000000Z.zip.partial"), "halb");
        Assert.Single(Sicherung.Staende(a));
        Assert.NotNull(Sicherung.StandAus(st.Pfad));
        Assert.Null(Sicherung.StandAus(Path.Combine(Path.GetDirectoryName(st.Pfad)!, "stand-20261207-000000Z.zip.partial")));
        Assert.Null(Sicherung.StandAus(@"\\server\x\stand-20261206-120000Z.zip"));
        using var l = new Sicherung.Leser(st, null);
        l.Manifest.Dateien[0].Pfad = "=WEBSERVICE(\"x\")";
        Assert.Contains("\"'=WEBSERVICE", Sicherung.InhaltCsv(l.Manifest));
    }

    // ---------------- Aufträge außerhalb der Studios (Prompt-Adapter) ----------------

    /// <summary>Echter Lauf über StudioWorkflow in einem frischen Kern (eigener Ordner %TEMP%\t0821c-…), Artefakt muss geprüft (Verified) im Projekt liegen.</summary>
    static void AdapterLauf(string studio, string prompt, string artefakt, Action<string> check)
    {
        var all = PromptActions.CreateDefault();
        var root = Directory.CreateTempSubdirectory("t0821c-adapter-").FullName;
        try
        {
            var core = new TrendoCore(Path.Combine(root, "daten"), new InMemorySecretStore(), offline: true);
            var project = core.Projects.Create("probe", "Probe").Id;
            var wf = new StudioWorkflow(core, all);
            var ctx = new StudioExecutionContext(project, Principal.LocalOwner, CancellationToken.None, ResourceBudget.Default);
            var req = new StudioPromptRequest("t0821c-1", project, studio, prompt, [], "de", null, PrivacyMode.Local, new Provenance("test", null, null));
            var done = wf.Los(project, wf.Start(req, ctx).RunId, ctx);
            Assert.True(done.Status == RunStatus.Verified, done.Status + ": " + string.Join(" | ", done.Errors.Concat(done.Warnings).Concat(done.QaResults.Select(q => q.Detail))));
            var file = core.Projects.ResolveInProject(project, done.Artifacts.Single(a => a.RelativePath.EndsWith(artefakt, StringComparison.Ordinal)).RelativePath);
            check(File.ReadAllText(file, Encoding.UTF8));
        }
        finally { Directory.Delete(root, true); }
    }

    [Fact(DisplayName = "T-0821c STUDIO-FILESYNC-01 Adapter: Abgleich-Profil (JSON) außerhalb des Studios – ohne Ordner, prüft Art und Muster, lässt sich im Studio wieder einlesen; gleicht nichts ab")]
    public void Adapter_profil()
    {
        var all = PromptActions.CreateDefault();
        var ad = all.Single(a => a.StudioId == "STUDIO-FILESYNC-01");
        Assert.False(ad.CanPerformSideEffect); Assert.Equal(SideEffectClass.None, ad.Effect);
        Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level("STUDIO-FILESYNC-01", all));
        Assert.Equal(2, ad.Missing(new Dictionary<string, string>()).Count);
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["name"] = "x", ["art"] = "irgendwie" }));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["name"] = "x", ["art"] = "spiegeln", ["ausschliessen"] = @"C:\Windows\*" }));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["name"] = "x", ["art"] = "spiegeln", ["ausschliessen"] = @"..\geheim\" }));
        AdapterLauf("STUDIO-FILESYNC-01", "name: Fotos auf USB-Stick\nart: zweiseitig\nablage: versionsordner\nausschliessen: *.log, node_modules\\", "abgleich-profil.json", json =>
        {
            var (neu, ab) = Abgleich.ProfileEinlesen(json);
            Assert.Empty(ab); var p = Assert.Single(neu);
            Assert.Equal(("Fotos auf USB-Stick", AbgleichArt.Zweiseitig, AbgleichAblage.Versionsordner, "", ""), (p.Name, p.Art, p.Ablage, p.Links, p.Rechts));
            Assert.Contains("*.log", p.Ausschliessen); Assert.Contains("node_modules\\", p.Ausschliessen); Assert.Contains("Thumbs.db", p.Ausschliessen);
        });
    }

    [Fact(DisplayName = "T-0821c STUDIO-BACKUP-01 Adapter: Aufbewahrung durchrechnen – ein Jahr mit derselben Regel wie das Studio (letzte N, je Tag, je Monat), der neueste Stand bleibt; sichert nichts")]
    public void Adapter_aufbewahrung()
    {
        var all = PromptActions.CreateDefault();
        var ad = all.Single(a => a.StudioId == "STUDIO-BACKUP-01");
        Assert.False(ad.CanPerformSideEffect); Assert.Equal(SideEffectClass.None, ad.Effect);
        Assert.Equal(CapabilityLevel.Partial, CapabilityCatalog.Level("STUDIO-BACKUP-01", all));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["rhythmus"] = "0", ["letzte"] = "5" }));
        Assert.NotEmpty(ad.Validate(new Dictionary<string, string> { ["rhythmus"] = "7", ["letzte"] = "0" }));
        // Rechnung selbst: wöchentlich, 4 letzte, 0 Tage, 12 Monate → die 4 neuesten + je Monat der neueste der letzten 12 Monate
        var a = new SicherAuftrag { BehaltenLetzte = 4, BehaltenTage = 0, BehaltenMonate = 12 };
        var bleiben = SicherungAufbewahrungAdapter.Simulieren(a, 7, new DateTimeOffset(2026, 1, 5, 12, 0, 0, TimeSpan.Zero));
        var monate = bleiben.Select(s => Zeit.Tag(s.Zeit).ToString("yyyy-MM")).Distinct().Count();
        Assert.Equal(12, monate); Assert.InRange(bleiben.Count, 12, 16);
        Assert.Equal(bleiben.Max(s => s.Zeit), bleiben[0].Zeit);
        AdapterLauf("STUDIO-BACKUP-01", "rhythmus: 1\nletzte: 3\ntage: 7\nmonate: 0", "aufbewahrung.md", md =>
        {
            Assert.Contains("Sicherung alle 1 Tag(e)", md);
            Assert.Contains("Nach einem Jahr liegen **7 Stände**", md); // täglich: die letzten 7 Tage (die 3 letzten sind darin enthalten)
            Assert.Contains("Gesichert wurde nichts", md);
        });
    }

    [Fact(DisplayName = "T-0821c Protokoll nach einem Claude-Schritt: nur von Trendo geschriebene Zeilen dürfen vorne dazukommen; alte bleiben gleich, nur die ältesten fallen bei vollem Protokoll weg")]
    public void Protokoll_nur_von_trendo()
    {
        string[] alt = ["b", "a"]; var eigene = new HashSet<string> { "c", "d" };
        Assert.Equal(0, Protokollzeilen.NeuVonTrendo(alt, ["b", "a"], null, 5));
        Assert.Equal(1, Protokollzeilen.NeuVonTrendo(alt, ["c", "b", "a"], eigene, 5));
        Assert.Equal(2, Protokollzeilen.NeuVonTrendo(alt, ["d", "c", "b", "a"], eigene, 5));
        Assert.Null(Protokollzeilen.NeuVonTrendo(alt, ["x", "b", "a"], eigene, 5)); // erfundene Zeile
        Assert.Null(Protokollzeilen.NeuVonTrendo(alt, ["c", "b", "a"], null, 5)); // ohne Trendo-Lauf keine neue Zeile
        Assert.Null(Protokollzeilen.NeuVonTrendo(alt, ["b"], eigene, 5)); // Zeile gelöscht, obwohl Platz war
        Assert.Null(Protokollzeilen.NeuVonTrendo(alt, ["a", "b"], eigene, 5)); // umsortiert
        Assert.Null(Protokollzeilen.NeuVonTrendo(alt, ["c", "x", "a"], eigene, 5)); // alte Zeile geändert
        Assert.Equal(1, Protokollzeilen.NeuVonTrendo(alt, ["c", "b"], eigene, 2)); // voll: die älteste fällt weg
    }
}
