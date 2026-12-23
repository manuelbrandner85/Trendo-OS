using System.Globalization;
using System.Xml.Linq;
using Trendo.Core;
using Trendo.Core.Business;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0836: Regeln, an denen das amtliche Prüfwerkzeug der KoSIT (Validator 1.6.3, XRechnung 3.0.2, Stand 2026-08-31) frühere Dateien abgelehnt hat. Das Werkzeug selbst läuft hier nicht mit.</summary>
public class T0836KositTests
{
    static readonly XNamespace Ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100", Rsm = "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100";
    const string Iban = "DE02 1203 0000 0000 2020 51";
    static readonly DateOnly Tag = new(2026, 12, 1);
    static ERechnungPartei S(string ust = "DE123456789", string nr = "", string tel = "0123 456789") => ERechnung.Parse("Erika Muster\nMusterweg 1\n12345 Musterstadt", ust, nr, "rechnung@example.org", tel);
    static readonly ERechnungPartei K = ERechnung.Parse("Max Beispiel GmbH\nHauptstraße 5\n54321 Beispielort", email: "einkauf@example.com");
    static XDocument Lang(ERechnungPartei s, bool x, bool klein, params ERechnungZeile[] z) => XDocument.Load(new MemoryStream(ERechnung.WriteDetailed("RE-1", Tag, null, s, K, Iban, "K-1", z, klein, xrechnung: x)));
    static readonly ERechnungZeile Eine = new("Beratung", 3, "Std", 80, 240, 19);
    static Invoice Kurz(decimal satz = 19, decimal preis = 59.50m) => new("2026-017", Tag, "Erika Muster", "Max Beispiel GmbH", [new("Stuhl", 2, preis)], satz, false);

    [Fact(DisplayName = "T-0836 KoSIT BR-DE-6 und PEPPOL-R001: XRechnung trägt Telefonnummer und Geschäftsprozess, auf beiden Wegen; ZUGFeRD behält sein eigenes Profil ohne Geschäftsprozess")]
    public void Telefon_und_Prozess()
    {
        foreach (var x in new[] { Lang(S(), true, false, Eine), XDocument.Load(new MemoryStream(ERechnung.Write(Kurz(), S(), K, Iban, "K-1"))) })
        {
            Assert.Equal("0123 456789", x.Descendants(Ram + "TelephoneUniversalCommunication").Single().Element(Ram + "CompleteNumber")!.Value);
            Assert.Equal(ERechnung.Geschaeftsprozess, x.Descendants(Ram + "BusinessProcessSpecifiedDocumentContextParameter").Single().Element(Ram + "ID")!.Value);
        }
        Assert.Empty(Lang(S(), false, false, Eine).Descendants(Ram + "BusinessProcessSpecifiedDocumentContextParameter"));
    }

    [Theory(DisplayName = "T-0836 KoSIT BR-DE-6/27: ohne brauchbare Telefonnummer sagt Trendo es vor dem Schreiben; ZUGFeRD geht weiter ohne")]
    [InlineData("")] [InlineData("12")] [InlineData("keine")]
    public void Telefon_fehlt(string tel)
    {
        Assert.Contains(ERechnung.Check(Kurz(), S(tel: tel), K, Iban, "K-1"), e => e.Contains("Telefonnummer"));
        Assert.Contains("Telefonnummer", Assert.Single(ERechnung.CheckDetailed("RE-1", S(tel: tel), K, Iban, "K-1", [Eine], false, "", true)));
        Assert.Empty(ERechnung.CheckDetailed("RE-1", S(tel: tel), K, Iban, "K-1", [Eine], false, "", false)); Assert.NotNull(Lang(S(tel: ""), false, false, Eine));
    }

    [Theory(DisplayName = "T-0836 KoSIT BR-CO-26: nur Steuernummer → sie steht zusätzlich als Verkäufer-Kennung; mit USt-IdNr. nicht nötig")]
    [InlineData(true)] [InlineData(false)]
    public void Kennung(bool x)
    {
        string? Id(ERechnungPartei s) => Lang(s, x, false, Eine).Descendants(Ram + "SellerTradeParty").Single().Element(Ram + "ID")?.Value;
        Assert.Equal("12/345/67890", Id(S("", "12/345/67890"))); Assert.Null(Id(S())); Assert.Null(Id(S(nr: "12/345/67890")));
    }

    [Theory(DisplayName = "T-0836 KoSIT BR-27: negativer Preis steht als negative Menge in der Datei, Zeilensumme und Rechnungssumme bleiben gleich")]
    [InlineData(true)] [InlineData(false)]
    public void Negativer_Preis(bool x)
    {
        var d = Lang(S(), x, false, new("Stuhl", 3, "Stück", 50, 150, 19), new("Nachlass", 1, "pauschal", -20, -20, 19), new("Nachlass mit Rabatt", 2, "Stück", -10, -18, 19, 10));
        decimal D(XElement e) => decimal.Parse(e.Value, CultureInfo.InvariantCulture); Assert.All(d.Descendants(Ram + "NetPriceProductTradePrice"), p => Assert.True(D(p.Element(Ram + "ChargeAmount")!) >= 0));
        var r = ERechnung.ReadDetailed(System.Text.Encoding.UTF8.GetBytes(d.ToString()));
        Assert.Equal([(3m, 50m, 150m), (-1m, 20m, -20m), (-2m, 10m, -18m)], r.Lines.Select(l => (l.Menge, l.NettoEinzel, l.NettoGesamt))); Assert.Equal((112m, 21.28m, 133.28m), (r.Net, r.Vat, r.Gross));
    }

    [Fact(DisplayName = "T-0836 KoSIT Schema: der kurze Weg schreibt den Lieferabschnitt; 0 % ohne Grund und zu genaue Preise werden vorher gemeldet")]
    public void Kurzer_Weg()
    {
        var x = XDocument.Load(new MemoryStream(ERechnung.Write(Kurz(), S(), K, Iban, "K-1"))); Assert.Single(x.Descendants(Ram + "ApplicableHeaderTradeDelivery"));
        Assert.Contains(ERechnung.Check(Kurz(satz: 0), S(), K, Iban, "K-1"), e => e.Contains("Befreiungsgrund")); Assert.Contains(ERechnung.Check(Kurz(preis: 1.23456m), S(), K, Iban, "K-1"), e => e.Contains("Nachkommastellen"));
    }

    [Fact(DisplayName = "T-0836 KoSIT: die Telefonnummer aus „Meine Firma“ kommt in der XRechnung an, ohne sie nennt Trendo sie als fehlend")]
    public void Aus_Meine_Firma()
    {
        var b = Rechnungen.Beispiel(Tag); var v = b.Vorgaenge[0]; v.Nummer = "RE-2026-001"; Assert.Contains(b.Firma.Telefon, ERechnung.Utf8(Rechnungen.XRechnung(b, v)));
        b.Firma.Telefon = ""; Assert.Contains("Telefonnummer", Assert.Single(Rechnungen.ERechnungFehlend(b, v, true))); Assert.Empty(Rechnungen.ERechnungFehlend(b, v, false));
    }
}
