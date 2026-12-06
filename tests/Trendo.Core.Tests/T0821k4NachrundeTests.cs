using Trendo.Core.Sys.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821k4: Die Fernzugriff-KI-Sicht enthält keine Freitexte mehr (Name, Gruppe, Notiz). Das Muster-Schwärzen bleibt als zweite Sicherung
/// und erkennt auch bereits eingesetzte Platzhalter, IPv6 mit „.port“ und Unterstriche im Rechnernamen.</summary>
public sealed class T0821k4_Nachrunde
{
    static FzBuch Buch(string text) => new()
    {
        Profile = [new FzProfil { Id = "a", Name = text, Gruppe = text, Notiz = text, Art = "ssh", Host = "nas.familie.example", Port = 22, Benutzer = "erika" }],
        EigenerPc = new FzEigenerPc { Edition = text },
    };

    [Theory(DisplayName = "T-0821k4: KI-Sicht – Name, Gruppe und Notiz kommen nicht vor; bekannter Host mit fremdem Benutzer und umgekehrt sind auch im verbleibenden Textfeld ganz geschwärzt")]
    [InlineData("fremd@nas.familie.example", "fremd", "<benutzer>@<rechner-1>")]
    [InlineData("erika@geheimserver", "geheimserver", "<benutzer>@<rechner>")]
    [InlineData("erika@geheim_server.lan", "geheim", "<benutzer>@<rechner>")]
    [InlineData("Ersatz 10.0.0.7", "10.0.0.7", "Ersatz <adresse>")]
    public void Sicht_ohne_freitext(string text, string geheim, string edition)
    {
        var v = Fernzugriff.KiSicht(Buch(text));
        var p = Assert.Single(v.Profile);
        Assert.Equal(edition, v.EigenerPc!.Edition);
        Assert.Equal("Profil 1", p.Name); Assert.Equal("Gruppe 1", p.Gruppe); Assert.Equal($"<notiz: {text.Length} Zeichen>", p.Notiz);
        Assert.Equal(("ssh", 22), (p.Art, p.Port));
        Assert.DoesNotContain(geheim, Fernzugriff.Json(v).ToJsonString(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(geheim, Fernzugriff.Csv(v), StringComparison.OrdinalIgnoreCase); // der Export, den Claude aus der Sicht schreiben darf
    }

    [Fact(DisplayName = "T-0821k4: KI-Sicht – gleiche Gruppe, gleiche Nummer; leere Gruppe und Notiz bleiben leer; Textwerte in Art, Ton und Zeiten kommen nicht durch, echte Zeiten bleiben")]
    public void Sicht_felder()
    {
        var b = new FzBuch { EigenerPc = new FzEigenerPc { Zeit = "geheim", Edition = "Professional" } };
        b.Profile.Add(new FzProfil { Id = "a", Name = "x", Gruppe = "Arbeit", Geprueft = "2026-12-01T10:00:00Z", Ton = "dort" });
        b.Profile.Add(new FzProfil { Id = "b", Name = "y", Gruppe = "", Geprueft = "geheim", Ton = "geheim", Art = "geheim" });
        b.Profile.Add(new FzProfil { Id = "c", Name = "z", Gruppe = "Privat" });
        b.Profile.Add(new FzProfil { Id = "d", Name = "z", Gruppe = "Arbeit" });
        var v = Fernzugriff.KiSicht(b);
        Assert.Equal(["Profil 1", "Profil 2", "Profil 3", "Profil 4"], v.Profile.Select(p => p.Name));
        Assert.Equal(["Gruppe 1", "", "Gruppe 2", "Gruppe 1"], v.Profile.Select(p => p.Gruppe));
        Assert.All(v.Profile, p => Assert.Equal("", p.Notiz));
        Assert.Equal("2026-12-01T10:00:00Z", v.Profile[0].Geprueft); Assert.Equal("dort", v.Profile[0].Ton);
        Assert.Equal("Professional", v.EigenerPc!.Edition);
        Assert.DoesNotContain("geheim", Fernzugriff.Json(v).ToJsonString());
        Assert.Equal("Arbeit", b.Profile[0].Gruppe); // das Original bleibt unverändert
    }

    [Theory(DisplayName = "T-0821k4: Muster – IPv6 und IPv4 mit „.port“, Unterstrich im Rechnernamen, Platzhalter als Benutzer oder Rechner, Domäne mit Benutzer")]
    [InlineData("Ziel fe80::1.22", "Ziel <adresse>")]
    [InlineData("Ziel fe80::1.22.", "Ziel <adresse>.")]
    [InlineData("Ziel 2001:db8::5.443", "Ziel <adresse>")]
    [InlineData("Ziel 2001:db8:1:2:3:4:5:6:443", "Ziel <adresse>")]
    [InlineData("Ziel 10.0.0.5.22", "Ziel <adresse>")]
    [InlineData("ssh user@host_name.lan", "ssh <benutzer>@<rechner>")]
    [InlineData("Ziel host_name.lan", "Ziel <rechner>")]
    [InlineData("Ziel host_name:8022", "Ziel <rechner>")]
    [InlineData("fremd@<rechner-1>", "<benutzer>@<rechner-1>")]
    [InlineData("fremd@<rechner-1>2.lan", "<benutzer>@<rechner>")]
    [InlineData("<benutzer>@geheim", "<benutzer>@<rechner>")]
    [InlineData("<benutzer>.alt@<rechner-1>.", "<benutzer>@<rechner-1>.")]
    [InlineData(@"FIRMA\erika@nas", "<benutzer>@<rechner>")]
    [InlineData("erika@firma.example@nas", "<benutzer>@<rechner>")]
    public void Muster(string ein, string aus) => Assert.Equal(aus, Fernzugriff.Muster(ein));
}
