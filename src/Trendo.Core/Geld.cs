namespace Trendo.Core;

/// <summary>T-0829c6: Geldbeträge kaufmännisch auf Cent runden (halbe Cent vom Nullpunkt weg). <c>Math.Round(x, 2)</c> rundet halbe Cent zur geraden Ziffer: 1,50 € × 19 % ergab 0,28 € statt 0,29 €.</summary>
public static class Geld
{
    public static decimal Runden(decimal betrag) => Math.Round(betrag, 2, MidpointRounding.AwayFromZero);

    /// <summary>Gleitkomma erst auf 15 gültige Stellen als Dezimalzahl lesen: 1,005 liegt binär knapp darunter und wurde sonst zu 1,00.</summary>
    public static double Runden(double betrag) => Math.Abs(betrag) < 1e12 ? (double)Runden((decimal)betrag) : Math.Round(betrag, 2, MidpointRounding.AwayFromZero);
}
