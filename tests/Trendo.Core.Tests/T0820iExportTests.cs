using Trendo.Core.Business;
using Trendo.Core.Business.Social;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0820i (Sicherheit querprüfen): Der Export-Helfer <see cref="ExportZelle"/> aus Paket a gilt auch für den Redaktionsplan als CSV
/// (Paket c). Ein Titel, Text, Bildpfad oder eine Notiz, die mit = + - @ beginnt, würde in Calc oder Excel sonst als Formel ausgeführt.</summary>
public class T0820iExport
{
    static SocialDaten Leer() => SocialPlan.Lesen(SocialPlan.Neu(new DateOnly(2027, 3, 1)));

    static List<string> Zeile(string csv, int nr) => SocialPlan.CsvZeilen(csv)[nr];

    [Fact(DisplayName = "T-0820i Social-CSV: Freitext mit Formel-Anfang bekommt ein Apostroph (Titel, Text, Bild, Notiz)")]
    public void Social_csv_entschaerft()
    {
        var s = Leer();
        var b = SocialPlan.Neuer(s, "=HYPERLINK(\"http://example.org\";\"klick\")", new DateOnly(2027, 3, 3));
        b.Text = "+cmd|' /C calc'!A0"; b.Bild = "@SUMME(1+1)"; b.Notiz = "-2+3";
        var r = Zeile(SocialPlan.CsvExport(s), 1);
        Assert.Equal("'=HYPERLINK(\"http://example.org\";\"klick\")", r[4]);
        Assert.Equal("'+cmd|' /C calc'!A0", r[5]);
        Assert.Equal("'@SUMME(1+1)", r[6]);
        Assert.Equal("'-2+3", r[7]);
        Assert.DoesNotContain(r, f => f.Length > 0 && f[0] is '=' or '+' or '@' or '-' && ExportZelle.Gefaehrlich(f));
    }

    [Fact(DisplayName = "T-0820i Social-CSV: harmloser Text bleibt gleich, eigener Export liest sich unverändert wieder ein")]
    public void Social_csv_rundreise_bleibt_gleich()
    {
        var s = Leer();
        var b = SocialPlan.Neuer(s, "=Sommerfest", new DateOnly(2027, 3, 3));
        b.Text = "Wir feiern! #sommer"; b.Notiz = "'Zitat bleibt'";
        var csv = SocialPlan.CsvExport(s);
        Assert.Equal("Wir feiern! #sommer", Zeile(csv, 1)[5]);
        Assert.Equal("'Zitat bleibt'", Zeile(csv, 1)[7]);
        var t = Leer(); var (neu, skip) = SocialPlan.CsvImport(t, csv);
        Assert.Equal(1, neu); Assert.Empty(skip);
        var c = t.Beitraege.Single();
        Assert.Equal("=Sommerfest", c.Titel);
        Assert.Equal("Wir feiern! #sommer", c.Text);
        Assert.Equal("'Zitat bleibt'", c.Notiz);
    }

    [Fact(DisplayName = "T-0820i ExportZelle.Zurueck: nimmt nur das Entschärfungs-Apostroph weg")]
    public void Zurueck_nur_eigenes_apostroph()
    {
        Assert.Equal("=A1", ExportZelle.Zurueck(ExportZelle.Text("=A1")));
        Assert.Equal("'normal", ExportZelle.Zurueck("'normal"));
        Assert.Equal("'-12,00 €", ExportZelle.Zurueck("'-12,00 €"));
        Assert.Equal("", ExportZelle.Zurueck(null));
        Assert.Equal("'", ExportZelle.Zurueck("'"));
    }
}
