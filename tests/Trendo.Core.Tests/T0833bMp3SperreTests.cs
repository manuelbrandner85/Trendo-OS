using Trendo.Core.Media;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0833b: Eine kaputte MP3 darf nach dem Lesen nicht gesperrt bleiben. NLayer öffnete die Datei selbst; warf der Konstruktor,
/// blieb der Dateizugriff offen, bis die Speicherbereinigung ihn irgendwann schloss – Löschen und Verschieben scheiterten so lange
/// (Wackler „T-0813 E2E Trendo Musik: Lied löschen“: die Wellenform las die Testdatei, danach ließ sie sich 10 s nicht in den Papierkorb legen).</summary>
public class T0833bMp3SperreTests
{
    static string Kaputt(string name, byte[] inhalt)
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0833b-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        var f = Path.Combine(dir, name); File.WriteAllBytes(f, inhalt); return f;
    }

    static void Verschiebbar(string f)
    {
        var ziel = f + ".weg";
        File.Move(f, ziel); // ohne Warten: ein offener Zugriff ließe das sofort scheitern
        Assert.False(File.Exists(f)); Assert.True(File.Exists(ziel));
        Directory.Delete(Path.GetDirectoryName(f)!, true);
    }

    public static TheoryData<string, byte[]> Faelle => new()
    {
        { "id3-ohne-ton.mp3", "ID3-Sommer"u8.ToArray() },
        { "leer.mp3", [] },
        { "rauschen.mp3", Enumerable.Range(0, 4000).Select(i => (byte)(i * 37 % 251)).ToArray() },
    };

    [Theory(DisplayName = "T-0833b: kaputte MP3 lesen (Wellenform) – danach ist die Datei sofort wieder frei und lässt sich verschieben")]
    [MemberData(nameof(Faelle))]
    public void Lesen_gibt_die_datei_frei(string name, byte[] inhalt)
    {
        var f = Kaputt(name, inhalt);
        try { AudioFile.Read(f); } catch (Exception e) when (e is not OutOfMemoryException) { } // ob ein Fehler kommt, ist hier egal – nur die Sperre zählt
        Verschiebbar(f);
    }

    [Theory(DisplayName = "T-0833b: kaputte MP3 abspielen wollen – danach ist die Datei sofort wieder frei und lässt sich verschieben")]
    [MemberData(nameof(Faelle))]
    public void Abspielen_gibt_die_datei_frei(string name, byte[] inhalt)
    {
        var f = Kaputt(name, inhalt);
        try { PcmSource.Open(f).Dispose(); } catch (Exception e) when (e is not OutOfMemoryException) { }
        Verschiebbar(f);
    }
}
