using System.Text;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Sys.Aufraeumen;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821k2 Nachrunde: kein Klartext in Zwischendateien verschlüsselter Sicherungen (1), Fernzugriff-KI-Sicht ohne Protokoll und mit
/// Muster-Schwärzung (2), Duplikat-Schutz auch bei vorgemerkten Ordnern (3), Satzbau der Abgleich-Zusammenfassung (4). Die Testzugänge der Sicherung gelten nur im eigenen Ablauf (AsyncLocal). Alles in %TEMP%\t0821k2-kern-*.</summary>
public sealed class T0821k2_Nachrunde : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821k2-kern-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    static readonly Principal Erw = Principal.LocalOwner;
    const string Marke = "GEHEIMER-KLARTEXT-4711";

    public void Dispose()
    {
        Sicherung.ZwischenGrenzeTest = null; Sicherung.ZwischenOrdnerTest = null; Sicherung.ZwischenBeobachterTest = null;
        Directory.Delete(_root, true);
    }

    string Dir(string name) => Directory.CreateDirectory(Path.Combine(_root, name)).FullName;

    /// <summary>Liest eine (noch offene) Zwischendatei und sucht den Klartext – als UTF-8 und in jeder 64-KB-Hälfte, damit auch Blockgrenzen zählen.</summary>
    static bool HatKlartext(string datei)
    {
        using var f = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var ms = new MemoryStream(); f.CopyTo(ms);
        return ms.ToArray().AsSpan().IndexOf(Encoding.UTF8.GetBytes(Marke)) >= 0;
    }

    [Fact(DisplayName = "T-0821k2 (1): Verschlüsselte ZIP-Sicherung einer großen Datei – die Zwischendatei enthält keinen Klartext, auch nicht beim Öffnen des Stands; danach ist sie weg, der Stand ist gut")]
    public void Verschluesselt_kein_klartext_in_zwischendatei()
    {
        var q = Dir("q"); var z = Dir("z"); var zw = Dir("zw");
        var inhalt = string.Concat(Enumerable.Repeat(Marke + " Kontonummer und Steuerdaten. ", 4000)); // rund 200 KB
        File.WriteAllText(Path.Combine(q, "Steuer.txt"), inhalt, new UTF8Encoding(false));
        Sicherung.ZwischenGrenzeTest = 1024; Sicherung.ZwischenOrdnerTest = zw;
        var gesehen = new List<(string Datei, bool Klartext)>();
        Sicherung.ZwischenBeobachterTest = d => gesehen.Add((Path.GetFileName(d), HatKlartext(d)));
        var a = new SicherAuftrag { Id = "v", Name = "Tresor", Quellen = [q], Ziel = z, Format = SicherFormat.Zip, Verschluesselt = true };
        var e = Sicherung.Sichern(Erw, a, "Pferd-Batterie-Heftklammer 9", DateTimeOffset.UtcNow, null, wiederholungen: 1000);
        Assert.Equal(1, e.Dateien);
        var (datei, klar) = Assert.Single(gesehen); // die große Datei ging über die Zwischendatei
        Assert.StartsWith("trendo-sicherung-", datei, StringComparison.Ordinal);
        Assert.False(klar, "Zwischendatei beim Sichern enthält Klartext");
        using (var l = new Sicherung.Leser(e.Stand, "Pferd-Batterie-Heftklammer 9"))
        {
            var offen = Directory.GetFiles(zw);
            Assert.NotEmpty(offen); // die entschlüsselte ZIP liegt geschützt im eigenen Ordner
            Assert.All(offen, f => Assert.False(HatKlartext(f), "Zwischendatei beim Öffnen enthält Klartext: " + Path.GetFileName(f)));
            Assert.Contains(l.Manifest.Dateien, x => x.Pfad == "Steuer.txt");
        }
        Assert.Empty(Directory.GetFiles(zw)); // DeleteOnClose
        Assert.True(Sicherung.Pruefen(e.Stand, "Pferd-Batterie-Heftklammer 9").Gut);
    }

    [Fact(DisplayName = "T-0821k2 (1): Unverschlüsselt liegt die Zwischendatei im eigenen Unterordner; verwaiste eigene Zwischendateien älter als 1 Tag räumt Trendo weg, fremde und frische bleiben")]
    public void Verwaiste_zwischendateien_aufraeumen()
    {
        Assert.Equal(Path.Combine(Path.GetTempPath(), "trendo-sicherung"), Sicherung.ZwischenOrdner);
        var zw = Dir("zw"); Sicherung.ZwischenOrdnerTest = zw;
        var jetzt = DateTimeOffset.UtcNow;
        string Lege(string name, double stunden) { var f = Path.Combine(zw, name); File.WriteAllText(f, "x"); File.SetLastWriteTimeUtc(f, jetzt.UtcDateTime.AddHours(-stunden)); return f; }
        var alt = Lege("trendo-sicherung-1a2b3c4d.tmp", 30); var frisch = Lege("trendo-sicherung-5e6f7a8b.tmp", 2);
        var fremd = Lege("fremd-programm.tmp", 48); var aehnlich = Lege("trendo-sicherung-notiz.txt", 48);
        Assert.Equal(1, Sicherung.ZwischendateienAufraeumen(jetzt));
        Assert.False(File.Exists(alt)); Assert.True(File.Exists(frisch)); Assert.True(File.Exists(fremd)); Assert.True(File.Exists(aehnlich));
        Sicherung.ZwischenOrdnerTest = Path.Combine(_root, "gibt-es-nicht");
        Assert.Equal(0, Sicherung.ZwischendateienAufraeumen(jetzt)); // kein Ordner, kein Fehler
    }

    [Fact(DisplayName = "T-0821k2 (2): Fernzugriff-KI-Sicht – Protokoll leer (auch Einträge gelöschter Profile), Erreichbar nur ja/nein/unbekannt, IPv4/IPv6/Rechnernamen/host:port in Freitexten geschwärzt")]
    public void Fernzugriff_sicht_ohne_protokoll_und_muster()
    {
        var b = new FzBuch();
        b.Profile.Add(new FzProfil { Id = "a", Name = "NAS", Art = "ssh", Host = "nas.familie-beispiel.example", Port = 22, Benutzer = "erika", Erreichbar = "ja",
            Notiz = "Früher über altserver.firma.example:8022, Ausweich 10.0.0.7 und fe80::1c2b:3aff:fe4d:5e6f" });
        b.Profile.Add(new FzProfil { Id = "b", Name = "Büro 192.168.178.9", Art = "rdp", Host = "buero", Erreichbar = "antwortet in 12 ms (10.0.0.8)", Notiz = "Wartung um 10:30:00 Uhr" });
        b.Protokoll.Add(new GeraeteEintrag { Zeit = "2026-12-01T10:00:00Z", Text = "Verbindung „Alt-Server“ (gelöscht.firma.example:22, 10.0.0.99) gestartet" });
        var v = Fernzugriff.KiSicht(b);
        Assert.Empty(v.Protokoll);
        Assert.All(v.Profile, p => Assert.Contains(p.Erreichbar, new[] { "ja", "nein", "unbekannt" }));
        Assert.Equal("ja", v.Profile[0].Erreichbar); Assert.Equal("unbekannt", v.Profile[1].Erreichbar);
        var json = Fernzugriff.Json(v).ToJsonString();
        foreach (var weg in new[] { "altserver.firma.example", "8022", "10.0.0.7", "fe80::1c2b", "192.168.178.9", "10.0.0.8", "gelöscht.firma", "10.0.0.99" })
            Assert.DoesNotContain(weg, json, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Profil 1", v.Profile[0].Name); Assert.Equal("<notiz: 23 Zeichen>", v.Profile[1].Notiz); // T-0821k4: keine Freitexte mehr in der Sicht; Uhrzeiten prüft T0821k3_Nachrunde.Bleibt
    }

    [Fact(DisplayName = "T-0821k2 (3): Speicher – merkt die KI den Ordner vor, in dem alle Kopien einer Duplikatgruppe liegen, wird das abgelehnt; ein Ordner mit nur einer Kopie geht")]
    public void Duplikat_schutz_auch_fuer_ordner()
    {
        var a = @"D:\Fotos\Urlaub\IMG_1.jpg"; var c = @"D:\Fotos\Kopie\IMG_1.jpg";
        // Ordner stehen in einer Kategorie (z. B. Download-Altlasten) – die KI darf sie also grundsätzlich vorschlagen
        var vorher = new SpeicherBuch { Doppelt = [new DoppelGruppe { Bytes = 100, Hash = "h", Dateien = [a, c] }],
            Kategorien = [new AufraeumKategorie { Id = "test", Eintraege = [new SpeicherDatei { Pfad = @"D:\Fotos", Ordner = true, Bytes = 200 }, new SpeicherDatei { Pfad = @"D:\Fotos\Kopie", Ordner = true, Bytes = 100 }] }] };
        var ordner = BizJson.Clone(vorher); ordner.Plan = [new PlanEintrag { Id = "1", Pfad = @"D:\Fotos", Bytes = 200 }];
        Assert.Contains("mindestens eine", Speicher.KiPruefen(vorher, ordner));
        var teil = BizJson.Clone(vorher); teil.Plan = [new PlanEintrag { Id = "2", Pfad = @"D:\Fotos\Kopie", Bytes = 100 }];
        Assert.Null(Speicher.KiPruefen(vorher, teil));
        // Person hat eine Kopie geplant, KI merkt den Ordner der anderen vor → zusammen alle → abgelehnt
        var person = BizJson.Clone(vorher); person.Plan = [new PlanEintrag { Id = "p", Pfad = a, Bytes = 100 }];
        var dazu = BizJson.Clone(person); dazu.Plan.Add(new PlanEintrag { Id = "3", Pfad = @"D:\Fotos\Kopie", Bytes = 100 });
        Assert.Contains("mindestens eine", Speicher.KiPruefen(person, dazu));
    }

    [Fact(DisplayName = "T-0821k2 (4): Abgleich-Zusammenfassung – „davon 1 ersetzt eine vorhandene Datei“, bei mehreren „ersetzen“")]
    public void Zusammenfassung_einzahl()
    {
        var l = Dir("l"); var r = Dir("r");
        File.WriteAllText(Path.Combine(r, "a.txt"), "alt"); File.SetLastWriteTimeUtc(Path.Combine(r, "a.txt"), new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        File.WriteAllText(Path.Combine(l, "a.txt"), "neuer"); File.SetLastWriteTimeUtc(Path.Combine(l, "a.txt"), new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        var b = new AbgleichBuch(); var p = Abgleich.NeuesPaar(b, "P"); p.Links = l; p.Rechts = r;
        var korb = new OrdnerPapierkorb(Dir("korb"));
        var s1 = Abgleich.Zusammenfassung(Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow));
        Assert.Contains("davon 1 ersetzt eine vorhandene Datei", s1);
        File.WriteAllText(Path.Combine(r, "b.txt"), "alt"); File.SetLastWriteTimeUtc(Path.Combine(r, "b.txt"), new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
        File.WriteAllText(Path.Combine(l, "b.txt"), "neuer"); File.SetLastWriteTimeUtc(Path.Combine(l, "b.txt"), new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc));
        Assert.Contains("davon 2 ersetzen vorhandene Dateien", Abgleich.Zusammenfassung(Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow)));
    }
}
