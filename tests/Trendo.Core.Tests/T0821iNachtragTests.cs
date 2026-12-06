using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Trendo.Core.Business;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821i Nachtrag (Sicherheitsprüfung von 06428c6a5, Befunde 1 und 2): Kennungen aus Programmdokumenten führen nie aus einem Ordner heraus.
/// Die Prüfungen nutzen nur Schnittstellen, die es vor der Korrektur schon gab – vorher rot: die Kennung „..\..\…“ blieb beim Laden erhalten
/// und <see cref="Sicherung.AuftragsOrdner"/> lieferte einen Ordner außerhalb des Ziels.</summary>
public class T0821iNachtrag
{
    static readonly Regex Erzeugt = new(@"^[A-Za-z0-9_-]{1,64}\z");
    static readonly string[] Boese = [@"..\..\..\ausbruch", "../../ausbruch", @"C:\Windows\x", @"\\server\freigabe\x", "a/b", "gut\n", new string('a', 65), ""];

    [Fact(DisplayName = "T-0821i Nachtrag 1: Ordnerpaar mit Kennung „..\\..\\…“ – beim Laden ersetzt durch eine gültige, feste Kennung; „Aktiv“ zeigt weiter auf dasselbe Paar")]
    public void Abgleich_kennung_beim_laden()
    {
        foreach (var id in Boese)
        {
            var b = new AbgleichBuch(); var p = Abgleich.NeuesPaar(b, "Paar"); p.Id = id; b.Aktiv = id;
            var geladen = Abgleich.Lesen(Abgleich.Json(b));
            var neu = Assert.Single(geladen.Paare).Id;
            Assert.Matches(Erzeugt, neu);
            Assert.Equal(neu, Abgleich.Lesen(Abgleich.Json(b)).Paare[0].Id); // fest, nicht bei jedem Laden anders
            if (id.Length > 0) Assert.Same(geladen.Paare[0], Abgleich.Aktives(geladen));
        }
        // gültige Kennungen bleiben unverändert
        var g = new AbgleichBuch(); var q = Abgleich.NeuesPaar(g, "Gut"); g.Aktiv = q.Id;
        Assert.Equal(q.Id, Abgleich.Lesen(Abgleich.Json(g)).Paare[0].Id);
    }

    [Fact(DisplayName = "T-0821i Nachtrag 2: Sicherungsauftrag mit Kennung „..\\..\\…“ – Ordner nie außerhalb des Ziels, „Prüfen“ meldet es, Laden ersetzt die Kennung")]
    public void Sicherung_kennung_bleibt_im_ziel()
    {
        var ziel = Path.Combine(Path.GetTempPath(), "trendo-t0821i-nachtrag-" + Guid.NewGuid().ToString("N")[..6], "Ziel");
        Directory.CreateDirectory(ziel);
        try
        {
            var b = new SicherBuch(); var a = Sicherung.NeuerAuftrag(b, "Dokumente"); a.Ziel = ziel;
            var gut = Sicherung.AuftragsOrdner(a);
            Assert.StartsWith(Path.GetFullPath(ziel) + Path.DirectorySeparatorChar, gut, StringComparison.OrdinalIgnoreCase);
            foreach (var id in Boese)
            {
                a.Id = id;
                string? ordner = null;
                try { ordner = Sicherung.AuftragsOrdner(a); } catch (InvalidOperationException) { }
                if (ordner is not null) Assert.StartsWith(Path.GetFullPath(ziel) + Path.DirectorySeparatorChar, Path.GetFullPath(ordner), StringComparison.OrdinalIgnoreCase);
                Assert.True(ordner is null, $"Kennung {id.Replace("\n", "\\n")}: Ordner „{ordner}“ statt Ablehnung");
                Assert.Contains(Sicherung.Pruefen(a), e => e.Contains("Kennung", StringComparison.Ordinal));
                b.Aktiv = id;
                var geladen = Sicherung.Lesen(Sicherung.Json(b));
                Assert.Matches(Erzeugt, geladen.Auftraege[0].Id);
                Assert.StartsWith(Path.GetFullPath(ziel) + Path.DirectorySeparatorChar, Sicherung.AuftragsOrdner(geladen.Auftraege[0]), StringComparison.OrdinalIgnoreCase);
            }
            Assert.Empty(Directory.GetDirectories(Path.GetDirectoryName(ziel)!).Where(x => !x.EndsWith("Ziel", StringComparison.Ordinal))); // nichts daneben angelegt
        }
        finally { try { Directory.Delete(Path.GetDirectoryName(ziel)!, true); } catch (IOException) { } }
    }

    [Fact(DisplayName = "T-0821i Nachtrag 2 (weitere Kennungen): Verbindung ohne verwertbaren Namen – der Dateiname der .rdp enthält nie ein Pfadzeichen aus der Kennung; Laden ersetzt sie")]
    public void Fernzugriff_kennung_im_dateinamen()
    {
        foreach (var id in Boese.Where(x => x.Length > 0))
        {
            var p = new FzProfil { Id = id, Name = "…", Art = "rdp" };
            var alias = Fernzugriff.Alias(p);
            Assert.DoesNotContain("..", alias, StringComparison.Ordinal);
            Assert.True(alias.IndexOfAny(['\\', '/', ':', '\n']) < 0, "Pfadzeichen im Namen: " + alias);
            var b = new FzBuch(); b.Profile.Add(p);
            Assert.Matches(Erzeugt, Fernzugriff.Lesen(GeraeteJson.To(b)).Profile[0].Id);
        }
    }
}
