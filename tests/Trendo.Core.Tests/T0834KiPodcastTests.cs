using System.Text.Json.Nodes;
using Trendo.Core.Kreativ;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0834 „KI-Podcast (Wondercraft)“ (STUDIO-AIPODCAST-01): riskante Logik – welche Adressen im eingebauten Browser bleiben, Reihe und Folgen,
/// Einfügetexte, ehrliche Länge, Download-Erkennung nur nach dem Start, Übernahme mit Kopie und Herkunft. Kein Netzzugriff.</summary>
public class T0834KiPodcastTests
{
    /// <summary>Seite des Programms (Zuordnung der Tests im Programmkatalog).</summary>
    internal const string Programm = "ki-podcast-programm";

    static string Tmp() => Directory.CreateTempSubdirectory("trendo-kipodcast-test-").FullName;

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Browser: Wondercraft und Anmeldeseiten bleiben im Fenster, Downloads auch, alles andere geht in den normalen Browser")]
    public void Adressen()
    {
        Assert.True(WondercraftReihe.Erlaubt(new Uri(WondercraftReihe.Url)));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("https://app.wondercraft.ai/podcast/123")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("https://accounts.google.com/o/oauth2/auth")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("blob:https://www.wondercraft.ai/abc")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("https://cdn.example.net/folge.mp3")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("http://www.wondercraft.ai/")));          // nur https
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://wondercraft.ai.example.com/"))); // nur echte Unteradressen
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://evilwondercraft.ai/")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://www.example.com/werbung")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("file:///C:/Windows/win.ini")));
        Assert.False(WondercraftReihe.Innen(new Uri("https://cdn.example.net/folge.mp3")));
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Reihe: Anzahl 1–30, Themen bleiben, Folge mit MP3 wird nie still entfernt, Zahlen auch als Text")]
    public void Reihe_Anzahl()
    {
        var r = WondercraftReihe.NeueReihe("Balkon", 3, 5);
        WondercraftReihe.Thema(r, 1, "Pflanzen"); WondercraftReihe.Thema(r, 2, "  Gießen  ");
        WondercraftReihe.Anzahl(r, 5);
        var f = WondercraftReihe.Folgen(r);
        Assert.Equal([1, 2, 3, 4, 5], f.Select(x => x.Nr));
        Assert.Equal(["Pflanzen", "Gießen", "", "", ""], f.Select(x => x.Thema));
        Assert.All(f, x => Assert.Equal(5, x.Minuten));
        WondercraftReihe.Anzahl(r, 2);
        Assert.Equal(2, WondercraftReihe.Folgen(r).Count);
        Assert.Throws<ArgumentOutOfRangeException>(() => WondercraftReihe.Anzahl(r, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => WondercraftReihe.Anzahl(r, 31));
        Assert.Throws<ArgumentException>(() => WondercraftReihe.Thema(r, 1, new string('x', WondercraftReihe.MaxThema + 1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => WondercraftReihe.Thema(r, 3, "gibt es nicht"));

        ((JsonObject)r["folgen"]![1]!)["datei"] = "C:/irgendwo/folge.mp3";
        var e = Assert.Throws<InvalidOperationException>(() => WondercraftReihe.Anzahl(r, 1));
        Assert.Contains("Folge 2 hat schon eine MP3", e.Message);
        Assert.Equal(2, WondercraftReihe.Folgen(r).Count);

        var j = JsonNode.Parse("""{"titel":"T","minuten":"7","folgen":[{"thema":"A","minuten":3.6},{"thema":5}],"beobachten":"ja"}""")!.AsObject();
        var g = WondercraftReihe.Folgen(j);
        Assert.Equal((7, 4, 7), (WondercraftReihe.Minuten(j), g[0].Minuten, g[1].Minuten));
        Assert.Equal("", g[1].Thema);            // Zahl statt Text: kein Thema, kein Absturz
        Assert.False(WondercraftReihe.Beobachten(j)); // nur echtes true zählt als Zustimmung
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Einfügetext: Deutsch, Folge n von N, Länge, Bezug auf vorige und nächste Folge, höchstens 1000 Zeichen")]
    public void Einfuegetext()
    {
        var r = WondercraftReihe.NeueReihe("Gärtnern auf dem Balkon", 3, 5);
        WondercraftReihe.Thema(r, 1, "Pflanzen für zwei Quadratmeter");
        WondercraftReihe.Thema(r, 2, "Gießen und Dünger");
        WondercraftReihe.Thema(r, 3, "Ernte");
        var t1 = WondercraftReihe.Text(r, 1); var t2 = WondercraftReihe.Text(r, 2); var t3 = WondercraftReihe.Text(r, 3);
        Assert.StartsWith("Deutschsprachiger Podcast, Folge 1 von 3 der Reihe „Gärtnern auf dem Balkon“. Thema: Pflanzen für zwei Quadratmeter.", t1);
        Assert.Contains("Sprache: Deutsch. Länge: etwa 5 Minuten.", t1);
        Assert.Contains("Stellt die Reihe am Anfang", t1);
        Assert.Contains("nächste Folge „Gießen und Dünger“", t1);
        Assert.Contains("vorige Folge „Pflanzen für zwei Quadratmeter“", t2);
        Assert.Contains("nächste Folge „Ernte“", t2);
        Assert.Contains("Zusammenfassung der ganzen Reihe", t3);
        Assert.DoesNotContain("nächste Folge", t3);

        var allein = WondercraftReihe.NeueReihe("", 1, 1); WondercraftReihe.Thema(allein, 1, "Tee");
        Assert.Equal("Deutschsprachiger Podcast. Thema: Tee. Sprache: Deutsch. Länge: etwa 1 Minute. Zwei Stimmen im lockeren Gespräch, leicht verständlich, mit einem konkreten Beispiel.", WondercraftReihe.Text(allein, 1));

        var lang = WondercraftReihe.NeueReihe(new string('T', 120), 3, 5);
        for (var i = 1; i <= 3; i++) WondercraftReihe.Thema(lang, i, new string((char)('a' + i), 300));
        var tl = WondercraftReihe.Text(lang, 2);
        Assert.True(tl.Length <= WondercraftReihe.MaxText, tl.Length.ToString());
        Assert.Contains(new string('c', 300), tl); // das eigene Thema bleibt vollständig

        var leer = WondercraftReihe.NeueReihe("X", 2, 5);
        Assert.Contains("Gib Folge 1 zuerst ein Thema", Assert.Throws<InvalidOperationException>(() => WondercraftReihe.Text(leer, 1)).Message);
        Assert.Throws<InvalidOperationException>(() => WondercraftReihe.Starten(leer, 1, DateTime.Now));
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Länge ehrlich: über 1 Minute Hinweis auf 1–1,5 Minuten der Gratisseite (Test 1:24)")]
    public void Laenge_ehrlich()
    {
        Assert.Null(WondercraftReihe.LaengeHinweis(1));
        Assert.Contains("1:24", WondercraftReihe.LaengeHinweis(5));
        Assert.Contains("etwa 1 bis 1,5 Minuten", WondercraftReihe.LaengeHinweis(15));
        Assert.Equal(7, WondercraftReihe.Checkliste.Length);
        Assert.Contains(WondercraftReihe.Checkliste, s => s.Contains("„German“"));
        Assert.Contains(WondercraftReihe.Checkliste, s => s.Contains("kostenloses Konto"));
    }

    static string Mp3(string dir, string name, DateTime? zeit = null, int bytes = 1000)
    {
        var p = Path.Combine(dir, name); File.WriteAllBytes(p, new byte[bytes]);
        if (zeit is { } z) { File.SetCreationTime(p, z); File.SetLastWriteTime(p, z); }
        return p;
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Download-Ordner: nur MP3 nach dem Start einer Folge, keine halben Downloads, Abgelehnte nicht wieder")]
    public void Kandidaten()
    {
        var dl = Tmp();
        try
        {
            var r = WondercraftReihe.NeueReihe("Balkon", 2, 5);
            WondercraftReihe.Thema(r, 1, "Pflanzen"); WondercraftReihe.Thema(r, 2, "Gießen");
            Assert.Null(WondercraftReihe.OffenSeit(r));
            var start = DateTime.Now.AddMinutes(-10);
            WondercraftReihe.Starten(r, 1, start);
            Assert.Equal(1, WondercraftReihe.Aktiv(r));
            var seit = WondercraftReihe.OffenSeit(r)!.Value;
            Assert.InRange((seit.ToLocalTime() - start).Duration().TotalSeconds, 0, 1);

            Mp3(dl, "alt.mp3", start.AddHours(-1));              // vor dem Start
            Mp3(dl, "halb.mp3.crdownload", DateTime.Now);       // lädt noch
            Mp3(dl, "leer.mp3", DateTime.Now, 0);               // Größe 0
            File.WriteAllBytes(Path.Combine(dl, "bild.png"), [1]);
            var neu = Mp3(dl, "Wondercraft Folge.mp3", DateTime.Now.AddMinutes(-1));
            var neuer = Mp3(dl, "zweite.mp3", DateTime.Now);
            Assert.Equal([neuer, neu], WondercraftReihe.Kandidaten(dl, seit, r));
            WondercraftReihe.Ignorieren(r, neuer);
            Assert.Equal([neu], WondercraftReihe.Kandidaten(dl, seit, r));
            Assert.Empty(WondercraftReihe.Kandidaten(Path.Combine(dl, "fehlt"), seit, r));
        }
        finally { Directory.Delete(dl, true); }
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Übernahme: Kopie mit Folgenname (Umlaute, -2 bei Gleichnamigen), Original bleibt, Herkunft, keine zweite MP3 je Folge")]
    public void Uebernahme()
    {
        var dl = Tmp(); var ziel = Path.Combine(Tmp(), "Podcast", "Gärtnern – Reihe");
        try
        {
            var r = WondercraftReihe.NeueReihe("Gärtnern", 2, 5);
            WondercraftReihe.Thema(r, 1, "Größe: Töpfe/Kästen?"); WondercraftReihe.Thema(r, 2, "Gießen");
            WondercraftReihe.Starten(r, 1, DateTime.Now.AddMinutes(-5));
            var q = Mp3(dl, "download.mp3", DateTime.Now, 2048);
            Directory.CreateDirectory(ziel); File.WriteAllBytes(Path.Combine(ziel, "Folge 01 – Größe  Töpfe Kästen.mp3"), [9]);
            var p = WondercraftReihe.Uebernehmen(r, 1, q, ziel);
            Assert.Equal("Folge 01 – Größe  Töpfe Kästen-2.mp3", Path.GetFileName(p));
            Assert.Equal(2048, new FileInfo(p).Length);
            Assert.True(File.Exists(q)); // Original bleibt im Download-Ordner
            var f = WondercraftReihe.Folgen(r)[0];
            Assert.Equal(p, f.Datei);
            Assert.Equal(WondercraftReihe.Herkunft, ((JsonObject)r["folgen"]![0]!)["herkunft"]!.GetValue<string>());
            Assert.Equal(0, WondercraftReihe.Aktiv(r));
            Assert.Empty(WondercraftReihe.Kandidaten(dl, DateTime.Now.AddHours(-1), r)); // als gesehen gemerkt
            Assert.Null(WondercraftReihe.OffenSeit(r));
            Assert.Contains("schon eine MP3", Assert.Throws<InvalidOperationException>(() => WondercraftReihe.Uebernehmen(r, 1, q, ziel)).Message);
            Assert.Throws<FileNotFoundException>(() => WondercraftReihe.Uebernehmen(r, 2, Path.Combine(dl, "weg.mp3"), ziel));
            File.WriteAllBytes(Path.Combine(dl, "x.wav"), [1]);
            Assert.Throws<InvalidOperationException>(() => WondercraftReihe.Uebernehmen(r, 2, Path.Combine(dl, "x.wav"), ziel));

            var b = WondercraftReihe.Beschreibung(r, 1);
            Assert.Contains("Herkunft: erzeugt mit Wondercraft (wondercraft.ai)", b);
            Assert.Contains("Bedingungen von Wondercraft", b);
            WondercraftReihe.Loesen(r, 1);
            Assert.Equal("", WondercraftReihe.Folgen(r)[0].Datei);
            Assert.True(File.Exists(p)); // Lösen löscht nichts
        }
        finally { Directory.Delete(dl, true); Directory.Delete(Path.GetDirectoryName(Path.GetDirectoryName(ziel)!)!, true); }
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Checkliste: abhaken und zurücknehmen, ungültiger Schritt abgelehnt")]
    public void Checkliste()
    {
        var r = WondercraftReihe.NeueReihe("X", 1, 1);
        WondercraftReihe.Abhaken(r, 1, 2, true);
        Assert.Equal([false, false, true, false, false, false, false], WondercraftReihe.Folgen(r)[0].Erledigt);
        WondercraftReihe.Abhaken(r, 1, 2, false);
        Assert.All(WondercraftReihe.Folgen(r)[0].Erledigt, Assert.False);
        Assert.Throws<ArgumentOutOfRangeException>(() => WondercraftReihe.Abhaken(r, 1, 7, true));
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Adapter: Reihe aus Themen, Einfügetexte und Checkliste als Datei, Seite bedient nur die Person")]
    public void Adapter_einfuegetexte() => T0824cAdapter.Lauf("STUDIO-AIPODCAST-01", "titel: Balkon\nthemen: Pflanzen; Gießen; Ernte", "einfuegetexte.txt", t =>
    {
        Assert.StartsWith("Balkon", t);
        Assert.Contains("Folge 2: Gießen", t);
        Assert.Contains("Folge 2 von 3 der Reihe „Balkon“", t);
        Assert.Contains("Sprache „German“ wählen", t);
        Assert.Contains("1:24", t);
    });
}
