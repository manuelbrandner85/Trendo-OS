using Trendo.Core.Sys.Geraete;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0821k3: Lücken im Muster-Schwärzen der Fernzugriff-KI-Sicht – Adressen am Satzende, benutzer@rechner,
/// IPv4 in IPv6. Uhrzeiten und Versionsnummern bleiben stehen.</summary>
public sealed class T0821k3_Nachrunde
{
    [Theory(DisplayName = "T-0821k3: Adresse oder Rechnername am Satzende („.“, „…“, „...“) wird geschwärzt")]
    [InlineData("Verbunden mit 10.0.0.5.", "Verbunden mit <adresse>.")]
    [InlineData("Verbunden mit 10.0.0.5…", "Verbunden mit <adresse>…")]
    [InlineData("Verbunden mit 10.0.0.5...", "Verbunden mit <adresse>...")]
    [InlineData("Verbunden mit 10.0.0.5:3389.", "Verbunden mit <adresse>.")]
    [InlineData("Ziel war server.firma.de.", "Ziel war <rechner>.")]
    [InlineData("Ziel war server.firma.de…", "Ziel war <rechner>…")]
    [InlineData("Ziel war server.firma.de...", "Ziel war <rechner>...")]
    [InlineData("Ziel war nas.büro-müller.de:22.", "Ziel war <rechner>.")]
    [InlineData("Ziel war fe80::1.", "Ziel war <adresse>.")]
    [InlineData("Ziel war fe80::1...", "Ziel war <adresse>...")]
    [InlineData("Ziel war 2001:db8::5…", "Ziel war <adresse>…")]
    [InlineData("Ziel war ::ffff:192.168.1.7.", "Ziel war <adresse>.")]
    [InlineData("...10.0.0.5 antwortet", "...<adresse> antwortet")]
    [InlineData("...server.firma.de antwortet", "...<rechner> antwortet")]
    public void Satzende(string ein, string aus) => Assert.Equal(aus, Fernzugriff.Muster(ein));

    [Theory(DisplayName = "T-0821k3: benutzer@rechner wird als Ganzes geschwärzt – mit Rechnernamen, IPv4, [IPv6] und Port")]
    [InlineData("ssh benutzer@rechner.firma.de", "ssh <benutzer>@<rechner>")]
    [InlineData("ssh benutzer@rechner.firma.de.", "ssh <benutzer>@<rechner>.")]
    [InlineData("ssh admin@nas", "ssh <benutzer>@<rechner>")]
    [InlineData("ssh admin@nas:2222, dann weiter", "ssh <benutzer>@<rechner>, dann weiter")]
    [InlineData("ssh user@1.2.3.4", "ssh <benutzer>@<adresse>")]
    [InlineData("ssh user@1.2.3.4.", "ssh <benutzer>@<adresse>.")]
    [InlineData("ssh user@[fe80::1]:22", "ssh <benutzer>@<adresse>")]
    [InlineData("ssh user@[2001:db8::7]", "ssh <benutzer>@<adresse>")]
    [InlineData("ssh jörg.müller@büro.local…", "ssh <benutzer>@<rechner>…")]
    public void Benutzer_at_rechner(string ein, string aus) => Assert.Equal(aus, Fernzugriff.Muster(ein));

    [Theory(DisplayName = "T-0821k3: Uhrzeiten, Versionsnummern und normale Sätze bleiben unverändert")]
    [InlineData("Wartung um 10:30:00 Uhr.")]
    [InlineData("Wartung um 10:30.")]
    [InlineData("Version 1.2.3.")]
    [InlineData("Version 1.2.3...")]
    [InlineData("Version 1.2.3 ist da")]
    [InlineData("Ende. Neuer Satz.")]
    [InlineData("Das war's... Morgen weiter.")]
    public void Bleibt(string text) => Assert.Equal(text, Fernzugriff.Muster(text));
}
