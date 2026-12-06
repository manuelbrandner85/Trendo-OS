using System.Diagnostics;
using System.Text;
using Trendo.Core;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821c Messung (Grundlage der Rust-Entscheidung): 2 000 Dateien à 50 KB (rund 100 MB) – Vergleich nach Zeit/Größe und nach Inhalt (SHA-256),
/// Abgleich (Spiegeln), Sicherung als ZIP und als Ordner, Prüfen. Nur mit <c>TRENDO_T0821C_LEISTUNG=&lt;Ordner für das Rohprotokoll&gt;</c>, sonst übersprungen.
/// Alles in einem eigenen Temp-Ordner „t0821c-leistung-…“, der danach gelöscht wird.</summary>
public sealed class T0821c_Leistung
{
    [Fact(DisplayName = "T-0821c Messung: 2 000 Dateien (100 MB) vergleichen, abgleichen, sichern (ZIP/Ordner) und prüfen – Zeiten ins Rohprotokoll (nur mit TRENDO_T0821C_LEISTUNG)")]
    public void Messen()
    {
        if (Environment.GetEnvironmentVariable("TRENDO_T0821C_LEISTUNG") is not { Length: > 0 } beleg) { Ueberspringen.Weil("Messung nur mit TRENDO_T0821C_LEISTUNG=<Belegordner>."); return; }
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821c-leistung-" + Guid.NewGuid().ToString("N")[..8])).FullName;
        var log = new StringBuilder($"# T-0821c Messung – {DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss zzz}\n\n{Environment.ProcessorCount} logische Prozessoren, .NET {Environment.Version}, Release-Build.\n\n| Schritt | Zeit |\n|---|---|\n");
        void Zeit(string was, Action a) { var sw = Stopwatch.StartNew(); a(); sw.Stop(); log.Append($"| {was} | {sw.Elapsed.TotalMilliseconds:F0} ms |\n"); }
        try
        {
            var l = Path.Combine(root, "links"); var r = Path.Combine(root, "rechts"); var rnd = new Random(20261206); var buf = new byte[50 * 1024];
            Zeit("2 000 Dateien à 50 KB schreiben (Vorbereitung)", () =>
            {
                for (var i = 0; i < 2000; i++)
                {
                    var f = Path.Combine(l, "Ordner " + (i % 40), $"Datei {i} äöü.bin"); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
                    rnd.NextBytes(buf); File.WriteAllBytes(f, buf);
                }
            });
            var korb = new OrdnerPapierkorb(Path.Combine(root, "korb"));
            var p = new AbgleichPaar { Id = "p1", Name = "Messung", Links = l, Rechts = r, Art = AbgleichArt.Spiegeln };
            Directory.CreateDirectory(r);
            AbgleichPlan? plan = null;
            Zeit("Vergleich nach Zeit und Größe (rechts leer)", () => plan = Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow));
            Zeit("Abgleich Spiegeln (2 000 Dateien kopieren)", () => Assert.Equal(2000, Abgleich.Ausfuehren(Principal.LocalOwner, plan!, korb, null).Kopiert));
            Zeit("Vergleich nach Zeit und Größe (alles gleich)", () => plan = Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow));
            p.NachInhalt = true;
            Zeit("Vergleich nach Inhalt, Zeit und Größe gleich (kein Hash nötig)", () => plan = Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow));
            // Rechts einen Tag später stempeln: jetzt muss jede Datei beidseitig gehasht werden (2 × 100 MB gelesen); Inhalt gleich → keine Aktion.
            foreach (var f in Directory.EnumerateFiles(r, "*", SearchOption.AllDirectories)) File.SetLastWriteTimeUtc(f, File.GetLastWriteTimeUtc(f).AddDays(1));
            Zeit("Vergleich nach Inhalt, Zeit verschieden (SHA-256 beider Seiten, 200 MB gelesen)", () => plan = Abgleich.Vergleichen(p, null, korb, DateTimeOffset.UtcNow));
            Assert.Empty(plan!.Arbeit);
            foreach (var (fmt, name) in new[] { (SicherFormat.Zip, "ZIP"), (SicherFormat.Ordner, "Ordner") })
            {
                var a = new SicherAuftrag { Id = "s-" + name, Name = "Messung " + name, Quellen = [l], Ziel = Directory.CreateDirectory(Path.Combine(root, "ziel-" + name)).FullName, Format = fmt };
                SicherErgebnis? e = null;
                Zeit($"Sicherung als {name} (mit SHA-256 je Datei)", () => e = Sicherung.Sichern(Principal.LocalOwner, a, null, DateTimeOffset.UtcNow, null));
                Assert.Equal(2000, e!.Dateien);
                Zeit($"Stand ({name}) prüfen", () => Assert.True(Sicherung.Pruefen(e.Stand, null).Gut));
            }
            var av = new SicherAuftrag { Id = "s-v", Name = "Messung verschlüsselt", Quellen = [l], Ziel = Directory.CreateDirectory(Path.Combine(root, "ziel-v")).FullName, Format = SicherFormat.Zip, Verschluesselt = true };
            SicherErgebnis? ev = null;
            Zeit("Sicherung als ZIP, verschlüsselt (AES-256-GCM)", () => ev = Sicherung.Sichern(Principal.LocalOwner, av, "Messung-Passwort-2026", DateTimeOffset.UtcNow, null));
            Zeit("verschlüsselten Stand prüfen", () => Assert.True(Sicherung.Pruefen(ev!.Stand, "Messung-Passwort-2026").Gut));
        }
        finally
        {
            Directory.CreateDirectory(beleg);
            File.WriteAllText(Path.Combine(beleg, "messung.md"), log.ToString(), new UTF8Encoding(false));
            foreach (var f in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(root, true);
        }
    }
}
