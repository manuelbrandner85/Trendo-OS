using System.IO.Compression;
using System.Text;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Sys;
using Trendo.Core.Sys.Aufraeumen;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821k Korrekturrunde Etappe System (Befunde der Gegenprüfung T-0821g): Abgleich-Stand bei offenen Konflikten und Fehlern (W1), Abgleich bei
/// Lesefehlern (W2), geschwärzte KI-Sicht (W3, Kern), wachsende Datei und Lesefehler beim Sichern (K1, K2), Tagesgrenze an der Zeitumstellung (K3),
/// „1 Stunde ignorieren“ nur bei FAT (K4), mindestens eine Kopie je Duplikatgruppe (K5), SSH-Konfiguration und IPv6-Ziel (K6), Hinweis auf neuere
/// Autostart-Sicherung (K7). Alles in eigenen Temp-Ordnern („t0821k-…“), die der Test wieder löscht; Papierkorb und Systemschicht sind Ersatz.</summary>
public sealed class T0821k_Korrektur : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821k-kern-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    static readonly Principal Erw = Principal.LocalOwner;
    static readonly DateTimeOffset Jetzt = new(2026, 12, 6, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);

    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    string Dir(string name) => Directory.CreateDirectory(Path.Combine(_root, name)).FullName;
    static void Schreibe(string datei, string text, DateTime zeit)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(datei)!); File.WriteAllText(datei, text, new UTF8Encoding(false)); File.SetLastWriteTimeUtc(datei, zeit);
    }

    // ======================= W1: Stand nach dem Lauf =======================

    [Fact(DisplayName = "T-0821k W1: Abgleich zweiseitig – ein nicht entschiedener Konflikt behält seinen alten Stand; ändert man danach nur links, meldet der nächste Lauf wieder einen Konflikt statt still zu überschreiben")]
    public void W1_konflikt_bleibt_konflikt()
    {
        var l = Dir("l"); var r = Dir("r"); var korb = new OrdnerPapierkorb(Dir("korb"));
        Schreibe(Path.Combine(l, "Bericht.txt"), "Anfang", T0); Schreibe(Path.Combine(r, "Bericht.txt"), "Anfang", T0);
        Schreibe(Path.Combine(l, "Liste.txt"), "eins", T0); Schreibe(Path.Combine(r, "Liste.txt"), "eins", T0);
        var p = new AbgleichPaar { Id = "p", Name = "Zwei", Links = l, Rechts = r, Art = AbgleichArt.Zweiseitig, Ablage = AbgleichAblage.Versionsordner };
        var plan1 = Abgleich.Vergleichen(p, null, korb, Jetzt);
        var e1 = Abgleich.Ausfuehren(Erw, plan1, korb, null);
        var s1 = Abgleich.StandNachLauf(p, plan1, e1, null);
        var alt = s1.Dateien["Bericht.txt"];

        // beide Seiten ändern „Bericht.txt“ verschieden → Konflikt, die Person entscheidet nicht; „Liste.txt“ nur links → wird übertragen
        Schreibe(Path.Combine(l, "Bericht.txt"), "links Fassung A", T0.AddHours(1)); Schreibe(Path.Combine(r, "Bericht.txt"), "rechts Fassung B", T0.AddHours(2));
        Schreibe(Path.Combine(l, "Liste.txt"), "eins zwei", T0.AddHours(1));
        // neu auf beiden Seiten, verschieden → Konflikt ohne alten Eintrag
        Schreibe(Path.Combine(l, "Neu.txt"), "links neu", T0.AddHours(1)); Schreibe(Path.Combine(r, "Neu.txt"), "rechts neu!", T0.AddHours(1));
        var plan2 = Abgleich.Vergleichen(p, s1, korb, Jetzt);
        Assert.Equal(AbgleichKategorie.Konflikt, plan2.Zeilen.Single(z => z.Pfad == "Bericht.txt").Kategorie);
        Assert.Equal(AbgleichAktion.NachRechts, plan2.Zeilen.Single(z => z.Pfad == "Liste.txt").Aktion);
        var e2 = Abgleich.Ausfuehren(Erw, plan2, korb, null);
        Assert.Equal(1, e2.Kopiert);
        var s2 = Abgleich.StandNachLauf(p, plan2, e2, s1);
        Assert.Equal(alt, s2.Dateien["Bericht.txt"]); // alter Eintrag bleibt
        Assert.False(s2.Dateien.ContainsKey("Neu.txt")); // hatte keinen – bekommt keinen
        Assert.Equal(s2.Dateien["Liste.txt"].L, s2.Dateien["Liste.txt"].R); // Erledigtes ist der neue Stand

        // später nur links ändern → wieder Konflikt, rechts bleibt unberührt
        Schreibe(Path.Combine(l, "Bericht.txt"), "links Fassung C", T0.AddHours(3));
        var plan3 = Abgleich.Vergleichen(p, s2, korb, Jetzt);
        var z3 = plan3.Zeilen.Single(z => z.Pfad == "Bericht.txt");
        Assert.Equal(AbgleichKategorie.Konflikt, z3.Kategorie); Assert.Equal(AbgleichAktion.Nichts, z3.Aktion);
        Abgleich.Ausfuehren(Erw, plan3, korb, null);
        Assert.Equal("rechts Fassung B", File.ReadAllText(Path.Combine(r, "Bericht.txt")));
    }

    [Fact(DisplayName = "T-0821k W1: Abgleich zweiseitig – eine Zeile mit Kopierfehler behält ihren alten Stand-Eintrag; der nächste Lauf schlägt dieselbe Richtung wieder vor")]
    public void W1_kopierfehler_behaelt_stand()
    {
        var l = Dir("l"); var r = Dir("r"); var korb = new OrdnerPapierkorb(Dir("korb"));
        Schreibe(Path.Combine(l, "Kasse.txt"), "alt", T0); Schreibe(Path.Combine(r, "Kasse.txt"), "alt", T0);
        var p = new AbgleichPaar { Id = "p", Name = "Zwei", Links = l, Rechts = r, Art = AbgleichArt.Zweiseitig, Ablage = AbgleichAblage.Versionsordner };
        var plan1 = Abgleich.Vergleichen(p, null, korb, Jetzt);
        var s1 = Abgleich.StandNachLauf(p, plan1, Abgleich.Ausfuehren(Erw, plan1, korb, null), null);
        Schreibe(Path.Combine(l, "Kasse.txt"), "neu links", T0.AddHours(1));
        var plan2 = Abgleich.Vergleichen(p, s1, korb, Jetzt);
        Assert.Equal(AbgleichAktion.NachRechts, plan2.Zeilen.Single().Aktion);
        AbgleichErgebnis e2;
        using (new FileStream(Path.Combine(r, "Kasse.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) // rechts gesperrt: Ablegen/Ersetzen scheitert
            e2 = Abgleich.Ausfuehren(Erw, plan2, korb, null);
        Assert.Equal(1, e2.Fehler);
        Assert.Contains("Kasse.txt", e2.Offen);
        var s2 = Abgleich.StandNachLauf(p, plan2, e2, s1);
        Assert.Equal(s1.Dateien["Kasse.txt"], s2.Dateien["Kasse.txt"]);
        var plan3 = Abgleich.Vergleichen(p, s2, korb, Jetzt);
        Assert.Equal(AbgleichAktion.NachRechts, plan3.Zeilen.Single().Aktion); // links geändert, rechts unverändert – keine falsche Konfliktmeldung
    }

    // ======================= W2: Lesefehler =======================

    /// <summary>Leser, der einen Ordner der linken Seite als „nicht lesbar“ meldet (wie <see cref="Abgleich.EinlesenMitFehlern"/> bei Zugriff verweigert).</summary>
    static Func<string, DateiFilter, List<string>, CancellationToken, AbgleichEinlesung> LinksUnlesbar(string links, string relOrdner) => (wurzel, f, h, ct) =>
    {
        var e = Abgleich.EinlesenMitFehlern(wurzel, f, h, ct);
        if (!string.Equals(wurzel, links, StringComparison.OrdinalIgnoreCase)) return e;
        bool Unter(string rel) => relOrdner.Length == 0 || rel.Equals(relOrdner, StringComparison.OrdinalIgnoreCase) || rel.StartsWith(relOrdner + "\\", StringComparison.OrdinalIgnoreCase);
        foreach (var k in e.Dateien.Keys.Where(Unter).ToList()) e.Dateien.Remove(k);
        e.Ordner.RemoveWhere(o => Unter(o) && !o.Equals(relOrdner, StringComparison.OrdinalIgnoreCase));
        e.Unlesbar.Add(relOrdner);
        h.Add($"Ordner nicht lesbar, übersprungen: {Path.Combine(wurzel, relOrdner)} (Zugriff verweigert – Test)");
        return e;
    };

    [Fact(DisplayName = "T-0821k W2: Spiegeln – unter einem Ordner, der links nicht gelesen werden konnte, schlägt Trendo nichts zum Löschen vor, sondern meldet „nicht lesbar – übersprungen“ (auch wenn die ganze Seite nicht lesbar ist)")]
    public void W2_spiegeln_lesefehler_loescht_nichts()
    {
        var l = Dir("l"); var r = Dir("r"); var korb = new OrdnerPapierkorb(Dir("korb"));
        Schreibe(Path.Combine(l, "Belege", "Jan.txt"), "a", T0); Schreibe(Path.Combine(r, "Belege", "Jan.txt"), "a", T0); Schreibe(Path.Combine(r, "Belege", "Feb.txt"), "b", T0);
        Schreibe(Path.Combine(l, "Brief.txt"), "x", T0);
        var p = new AbgleichPaar { Id = "p", Name = "Spiegel", Links = l, Rechts = r, Art = AbgleichArt.Spiegeln };
        var plan = Abgleich.Vergleichen(p, null, korb, Jetzt, leser: LinksUnlesbar(l, "Belege"));
        var belege = plan.Zeilen.Where(z => z.Pfad.StartsWith("Belege", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.NotEmpty(belege);
        Assert.All(belege, z => Assert.Equal(AbgleichAktion.Nichts, z.Aktion));
        Assert.All(belege, z => Assert.Contains("nicht lesbar – übersprungen", z.Grund));
        Assert.DoesNotContain(plan.Zeilen, z => z.Aktion is AbgleichAktion.LoeschenRechts or AbgleichAktion.LoeschenLinks or AbgleichAktion.OrdnerWegRechts or AbgleichAktion.OrdnerWegLinks);
        Assert.Equal(AbgleichAktion.NachRechts, plan.Zeilen.Single(z => z.Pfad == "Brief.txt").Aktion); // der Rest läuft normal
        Assert.Contains(plan.Hinweise, h => h.Contains("nicht lesbar – übersprungen"));
        var e = Abgleich.Ausfuehren(Erw, plan, korb, null);
        Assert.Equal(0, e.Geloescht); Assert.True(File.Exists(Path.Combine(r, "Belege", "Feb.txt")));

        var ganz = Abgleich.Vergleichen(p, null, korb, Jetzt, leser: LinksUnlesbar(l, ""));
        Assert.DoesNotContain(ganz.Zeilen, z => z.Aktion != AbgleichAktion.Nichts);
    }

    [Fact(DisplayName = "T-0821k W2: Zweiseitig – ein nicht lesbarer Ordner gilt nicht als gelöscht; seine Einträge bleiben im Stand unverändert")]
    public void W2_zweiseitig_lesefehler_stand_bleibt()
    {
        var l = Dir("l"); var r = Dir("r"); var korb = new OrdnerPapierkorb(Dir("korb"));
        Schreibe(Path.Combine(l, "Fotos", "Urlaub.jpg"), "bild", T0); Schreibe(Path.Combine(r, "Fotos", "Urlaub.jpg"), "bild", T0);
        Schreibe(Path.Combine(l, "Notiz.txt"), "n", T0); Schreibe(Path.Combine(r, "Notiz.txt"), "n", T0);
        var p = new AbgleichPaar { Id = "p", Name = "Zwei", Links = l, Rechts = r, Art = AbgleichArt.Zweiseitig };
        var plan1 = Abgleich.Vergleichen(p, null, korb, Jetzt);
        var s1 = Abgleich.StandNachLauf(p, plan1, Abgleich.Ausfuehren(Erw, plan1, korb, null), null);
        var leser = LinksUnlesbar(l, "Fotos");
        var plan2 = Abgleich.Vergleichen(p, s1, korb, Jetzt, leser: leser);
        var foto = plan2.Zeilen.Single(z => z.Pfad == @"Fotos\Urlaub.jpg");
        Assert.Equal(AbgleichKategorie.Konflikt, foto.Kategorie); Assert.Equal(AbgleichAktion.Nichts, foto.Aktion);
        Assert.DoesNotContain(plan2.Zeilen, z => z.Aktion is AbgleichAktion.LoeschenRechts or AbgleichAktion.OrdnerWegRechts);
        var e2 = Abgleich.Ausfuehren(Erw, plan2, korb, null);
        var s2 = Abgleich.StandNachLauf(p, plan2, e2, s1, leser: leser);
        Assert.Equal(s1.Dateien[@"Fotos\Urlaub.jpg"], s2.Dateien[@"Fotos\Urlaub.jpg"]);
        Assert.Contains("Fotos", s2.Ordner);
        Assert.True(File.Exists(Path.Combine(r, "Fotos", "Urlaub.jpg")));
    }

    // ======================= W3: KI-Sicht (Kern) =======================

    // JSON ohne 003C-Maskierung, damit „<benutzer>“ als Text prüfbar ist (die Sicht selbst ist unverändert)
    static readonly System.Text.Json.JsonSerializerOptions Roh = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    static string Profil => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('\\');
    static void KeinBenutzer(string json)
    {
        var user = Path.GetFileName(Profil);
        Assert.DoesNotContain(Profil.Replace("\\", "\\\\"), json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(Profil, json, StringComparison.OrdinalIgnoreCase);
        if (user.Length > 2) Assert.DoesNotMatch(new System.Text.RegularExpressions.Regex($@"(?<![\w]){System.Text.RegularExpressions.Regex.Escape(user)}(?![\w])", System.Text.RegularExpressions.RegexOptions.IgnoreCase), json);
    }

    [Fact(DisplayName = "T-0821k W3: KI-Sicht von Speicher, Abgleich, Sicherung und Fernzugriff enthält keinen echten Benutzerordner, keine Hosts und keine Benutzernamen")]
    public void W3_ki_sicht_geschwaerzt()
    {
        var doc = Path.Combine(Profil, "Documents", "Steuer 2026");
        var sb = new SpeicherBuch { Ordner = Profil, Gross = [new SpeicherDatei { Pfad = Path.Combine(doc, "Scan.pdf"), Bytes = 5 }], Doppelt = [new DoppelGruppe { Bytes = 3, Dateien = [Path.Combine(doc, "a.txt"), Path.Combine(doc, "b.txt")] }],
            Plan = [new PlanEintrag { Id = "x", Pfad = Path.Combine(doc, "alt.zip"), Grund = "alt" }] };
        var sv = Speicher.Json(Speicher.KiSicht(sb)).ToJsonString(Roh);
        KeinBenutzer(sv); Assert.Contains("<benutzer>", sv);

        var ab = new AbgleichBuch(); var pa = Abgleich.NeuesPaar(ab, "Dokumente"); pa.Links = doc; pa.Rechts = @"E:\Sicherung";
        ab.Protokoll.Add(new AbgleichEintrag { Paar = "Dokumente", Meldungen = [Path.Combine(doc, "x.txt") + ": gesperrt"] });
        var av = Abgleich.Json(Abgleich.KiSicht(ab)).ToJsonString(Roh);
        KeinBenutzer(av); Assert.Contains("<benutzer>", av);

        var kb = new SicherBuch(); var ka = Sicherung.NeuerAuftrag(kb, "Fotos"); ka.Quellen = [Path.Combine(Profil, "Pictures")]; ka.Ziel = @"F:\Backup";
        kb.Protokoll.Add(new SicherEintrag { Auftrag = "Fotos", Ergebnis = "Nicht gesichert: " + Path.Combine(Profil, "Pictures", "gesperrt.jpg") });
        var kv = Sicherung.Json(Sicherung.KiSicht(kb)).ToJsonString(Roh);
        KeinBenutzer(kv); Assert.Contains("<benutzer>", kv);

        var fb = new FzBuch();
        fb.Profile.Add(new FzProfil { Id = "a", Name = "NAS", Art = "ssh", Host = "nas.familie-beispiel.example", Port = 22, Benutzer = "erika.beispiel", Schluessel = Path.Combine(Profil, ".ssh", "id_ed25519"), Sprung = "erika.beispiel@bastion.example:22" });
        fb.EigenerPc = new FzEigenerPc { RechnerName = Environment.MachineName, Adressen = ["192.168.178.44"] };
        fb.Protokoll.Add(new GeraeteEintrag { Text = "Verbindung „NAS“ (nas.familie-beispiel.example:22) gestartet" });
        var fv = Fernzugriff.Json(Fernzugriff.KiSicht(fb)).ToJsonString(Roh);
        KeinBenutzer(fv);
        Assert.DoesNotContain("nas.familie-beispiel.example", fv); Assert.DoesNotContain("erika.beispiel", fv); Assert.DoesNotContain("bastion.example", fv);
        Assert.DoesNotContain(Environment.MachineName, fv, StringComparison.OrdinalIgnoreCase); Assert.DoesNotContain("192.168.178.44", fv);
        Assert.Contains("Profil 1", fv); Assert.DoesNotContain("\"NAS\"", fv); // T-0821k4: auch der Name der Verbindung ist Freitext und geht nicht an die KI
    }

    [Fact(DisplayName = "T-0821k W3: Speicher – die KI nennt den geschwärzten Pfad aus ihrer Sicht, Trendo ordnet ihn dem echten Eintrag zu; Unbekanntes bleibt unbekannt")]
    public void W3_speicher_ki_pfad_zuordnen()
    {
        var echt = Path.Combine(Profil, "Downloads", "setup-alt.exe");
        var b = new SpeicherBuch { Gross = [new SpeicherDatei { Pfad = echt, Bytes = 9 }] };
        Assert.Equal(echt, Speicher.KiPfad(b, KiSchwaerzen.Text(echt)));
        Assert.Equal(echt, Speicher.KiPfad(b, echt));
        Assert.Null(Speicher.KiPfad(b, @"C:\Users\<benutzer>\Downloads\gibt-es-nicht.exe"));
    }

    // ======================= K1, K2: Sichern =======================

    [Theory(DisplayName = "T-0821k K1: Eine Datei, die während der Sicherung wächst, gilt bei „Prüfen“ nicht als verändert – Größe und Zeit kommen aus dem gelesenen Inhalt")]
    [InlineData(SicherFormat.Ordner)]
    [InlineData(SicherFormat.Zip)]
    public void K1_wachsende_datei(SicherFormat format)
    {
        var q = Dir("q-" + format); var z = Dir("z-" + format);
        Schreibe(Path.Combine(q, "Protokoll.log"), new string('a', 5000), T0); Schreibe(Path.Combine(q, "fest.txt"), "fest", T0);
        var a = new SicherAuftrag { Id = "s" + (int)format, Name = "Wachsend", Quellen = [q], Ziel = z, Format = format };
        var gewachsen = false;
        var e = Sicherung.Sichern(Erw, a, null, Jetzt, null, (_, _, rel) =>
        {
            if (rel != "Protokoll.log" || gewachsen) return;
            File.AppendAllText(Path.Combine(q, "Protokoll.log"), new string('b', 3000)); gewachsen = true; // wächst zwischen Sammeln und Lesen
        });
        Assert.True(gewachsen);
        var bericht = Sicherung.Pruefen(e.Stand, null);
        Assert.True(bericht.Gut, bericht.Satz + " verändert: " + string.Join(", ", bericht.Veraendert));
        using var leser = new Sicherung.Leser(e.Stand, null);
        Assert.Equal(8000, leser.Manifest.Dateien.Single(d => d.Pfad == "Protokoll.log").Groesse);
    }

    [Fact(DisplayName = "T-0821k K2: ZIP – ein Lesefehler mitten in einer Datei verwirft nur diesen Eintrag (Liste „nicht gesichert“), die Sicherung läuft weiter und der Stand ist prüfbar")]
    public void K2_zip_lesefehler_nur_ein_eintrag()
    {
        if (!OperatingSystem.IsWindows()) Ueberspringen.Weil("Bereichssperre (FileStream.Lock) gibt es so nur unter Windows");
        var q = Dir("q"); var z = Dir("z");
        Schreibe(Path.Combine(q, "a.txt"), "erste Datei", T0);
        File.WriteAllBytes(Path.Combine(q, "gross.bin"), new byte[300_000]); File.SetLastWriteTimeUtc(Path.Combine(q, "gross.bin"), T0);
        Schreibe(Path.Combine(q, "z.txt"), "letzte Datei", T0);
        var a = new SicherAuftrag { Id = "sz", Name = "Zip", Quellen = [q], Ziel = z, Format = SicherFormat.Zip };
        SicherErgebnis e;
        using (var sperre = new FileStream(Path.Combine(q, "gross.bin"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite))
        {
            sperre.Lock(150_000, 10_000); // Lesen klappt bis zur Mitte, dann meldet Windows einen Fehler
            e = Sicherung.Sichern(Erw, a, null, Jetzt, null);
            sperre.Unlock(150_000, 10_000);
        }
        Assert.Contains(e.NichtGesichert, x => x.StartsWith("gross.bin", StringComparison.Ordinal));
        Assert.Equal(2, e.Dateien);
        Assert.True(Sicherung.Pruefen(e.Stand, null).Gut);
        using var zip = ZipFile.OpenRead(e.Stand.Pfad);
        Assert.DoesNotContain(zip.Entries, x => x.FullName.EndsWith("gross.bin", StringComparison.Ordinal)); // kein halber Eintrag
        Assert.Contains(zip.Entries, x => x.FullName.EndsWith("z.txt", StringComparison.Ordinal));
    }

    // ======================= K3: Tagesgrenze =======================

    [Fact(DisplayName = "T-0821k K3: Filter „bis“ am Tag der Zeitumstellung – 25.10.2026 23:59:59 hat +01:00 (Winterzeit), „von“ 00:00 hat +02:00; im März umgekehrt")]
    public void K3_tagesgrenze_zeitumstellung()
    {
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 23, 59, 59, TimeSpan.FromHours(1)), Ereignisse.TagesGrenze(new DateOnly(2026, 10, 25), bis: true, berlin));
        Assert.Equal(TimeSpan.FromHours(1), Ereignisse.TagesGrenze(new DateOnly(2026, 10, 25), bis: true, berlin).Offset);
        Assert.Equal(new DateTimeOffset(2026, 10, 25, 0, 0, 0, TimeSpan.FromHours(2)), Ereignisse.TagesGrenze(new DateOnly(2026, 10, 25), bis: false, berlin));
        Assert.Equal(TimeSpan.FromHours(2), Ereignisse.TagesGrenze(new DateOnly(2026, 3, 29), bis: true, berlin).Offset);
        Assert.Equal(TimeSpan.FromHours(1), Ereignisse.TagesGrenze(new DateOnly(2026, 3, 29), bis: false, berlin).Offset);
    }

    // ======================= K4: Stunde ignorieren =======================

    [Fact(DisplayName = "T-0821k K4: „1 Stunde ignorieren“ ist standardmäßig aus – automatisch an nur, wenn eine Seite FAT oder exFAT ist")]
    public void K4_stunde_nur_bei_fat()
    {
        Assert.False(new AbgleichPaar().StundeIgnorieren);
        var l = Dir("l"); var r = Dir("r");
        var p = new AbgleichPaar { Id = "p", Name = "x", Links = l, Rechts = r };
        Assert.False(Abgleich.FatSeite(p, _ => "NTFS"));
        Assert.True(Abgleich.FatSeite(p, x => x.StartsWith(r, StringComparison.OrdinalIgnoreCase) ? "FAT32" : "NTFS"));
        Assert.True(Abgleich.FatSeite(p, x => x.StartsWith(l, StringComparison.OrdinalIgnoreCase) ? "exFAT" : "NTFS"));
        Assert.False(Abgleich.FatSeite(p, _ => null)); // unbekannt (Netzpfad, nicht bereit) → aus
        Assert.False(Abgleich.FatSeite(new AbgleichPaar(), _ => "FAT32")); // ohne Ordner nichts
    }

    // ======================= K5: Duplikate =======================

    [Fact(DisplayName = "T-0821k K5: Speicher – die KI darf nicht alle Kopien einer Duplikatgruppe vormerken; mindestens eine bleibt")]
    public void K5_eine_kopie_bleibt()
    {
        var a = @"D:\Fotos\IMG_1.jpg"; var b = @"D:\Fotos\Kopie\IMG_1.jpg"; var c = @"D:\Fotos\Alt\IMG_1.jpg";
        var vorher = new SpeicherBuch { Doppelt = [new DoppelGruppe { Bytes = 100, Hash = "h", Dateien = [a, b, c] }] };
        var zwei = BizJson.Clone(vorher); zwei.Plan = [new PlanEintrag { Id = "1", Pfad = b, Bytes = 100 }, new PlanEintrag { Id = "2", Pfad = c, Bytes = 100 }];
        Assert.Null(Speicher.KiPruefen(vorher, zwei));
        var alle = BizJson.Clone(zwei); alle.Plan.Add(new PlanEintrag { Id = "3", Pfad = a, Bytes = 100 });
        Assert.Contains("mindestens eine", Speicher.KiPruefen(vorher, alle));
        // auch wenn eine Kopie schon vorher (von der Person) geplant war
        var vorPlan = BizJson.Clone(vorher); vorPlan.Plan = [new PlanEintrag { Id = "p", Pfad = a, Bytes = 100 }];
        var rest = BizJson.Clone(vorPlan); rest.Plan.Add(new PlanEintrag { Id = "4", Pfad = b, Bytes = 100 }); rest.Plan.Add(new PlanEintrag { Id = "5", Pfad = c, Bytes = 100 });
        Assert.Contains("mindestens eine", Speicher.KiPruefen(vorPlan, rest));
    }

    // ======================= K6: SSH =======================

    [Fact(DisplayName = "T-0821k K6: SSH – Benutzer mit Leerzeichen steht in der Konfiguration in Anführungszeichen und kommt so zurück; IPv6-Ziel ohne Klammern (HostName und Startbefehl)")]
    public void K6_ssh_benutzer_und_ipv6()
    {
        var p = new FzProfil { Id = "a", Name = "Büro PC", Art = "ssh", Host = "buero.example", Port = 22, Benutzer = "Erika Muster" };
        var cfg = Fernzugriff.SshKonfig([p]);
        Assert.Contains("    User \"Erika Muster\"\n", cfg);
        var (l, _) = Fernzugriff.SshLesen(cfg);
        Assert.Equal("Erika Muster", Assert.Single(l).Benutzer);

        var v6 = new FzProfil { Id = "b", Name = "Pi v6", Art = "ssh", Host = "[fe80::1]", Port = 22, Benutzer = "pi" };
        Assert.Contains("    HostName fe80::1\n", Fernzugriff.SshKonfig([v6]));
        var s = Fernzugriff.Startbefehl(v6, @"C:\Windows\System32\OpenSSH\ssh.exe", null);
        Assert.Equal("pi@fe80::1", s.Argumente[^1]);
        Assert.DoesNotContain(s.Argumente, a => a.Contains('['));
        var lo = Fernzugriff.Startbefehl(new FzProfil { Id = "c", Name = "lokal", Art = "ssh", Host = "::1", Port = 22 }, "ssh.exe", null);
        Assert.Equal("::1", lo.Argumente[^1]);
    }

    // ======================= K7: Autostart =======================

    sealed class FakeAutostart : IAutostartSystem
    {
        public List<AutostartRoh> Roh { get; } = [];
        public Dictionary<string, byte[]?> Werte { get; } = [];
        public IReadOnlyList<AutostartRoh> Lesen() => Roh;
        public SignatureInfo Signatur(string datei) => new(SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => true;
        public byte[]? Freigabe(string bereich, string name) => Werte.GetValueOrDefault(bereich + "|" + name);
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) { if (wert is null) Werte.Remove(bereich + "|" + name); else Werte[bereich + "|" + name] = wert; }
    }

    [Fact(DisplayName = "T-0821k K7: Autostart – wer eine ältere Sicherung zurückspielt, obwohl es eine neuere für denselben Eintrag gibt, bekommt einen Hinweis")]
    public void K7_aeltere_sicherung_hinweis()
    {
        var f = new FakeAutostart();
        f.Roh.Add(new(Autostart.QHkcuRun, "Chat", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Programme\Chat\chat.exe", @"C:\Programme\Chat\chat.exe", null, true));
        var b = new AutostartBuch(); Autostart.Einlesen(b, f, Jetzt);
        var id = b.Eintraege.Single().Id;
        Autostart.Planen(b, id, aus: true); Autostart.Ausfuehren(b, f, Erw, Jetzt, ja: true);
        Autostart.Einlesen(b, f, Jetzt.AddHours(1));
        Autostart.Planen(b, b.Eintraege.Single().Id, aus: false); Autostart.Ausfuehren(b, f, Erw, Jetzt.AddHours(1), ja: true);
        var alt = b.Sicherungen.OrderBy(s => s.Zeit, StringComparer.Ordinal).First(); var neu = b.Sicherungen.OrderBy(s => s.Zeit, StringComparer.Ordinal).Last();
        Assert.NotEqual(alt.Id, neu.Id);
        var hinweis = Autostart.Wiederherstellen(b, alt.Id, f, Erw, Jetzt.AddHours(2));
        Assert.NotNull(hinweis); Assert.Contains("neuere Sicherung", hinweis);
        Assert.Null(Autostart.Wiederherstellen(b, neu.Id, f, Erw, Jetzt.AddHours(3)));
    }
}
