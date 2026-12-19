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

    [Fact(DisplayName = "T-0834 KI-Podcast Sicherheit: MP3-Pfad aus dem Dokument nur als .mp3 im Podcast-Ordner, kein Netz-, Geräte- oder Umweg-Pfad")]
    public void Dateipfad_geprueft()
    {
        var tmp = Tmp();
        try
        {
            var wurzel = Path.Combine(tmp, "Podcast", "Wondercraft"); var reihe = Path.Combine(wurzel, "Garten"); Directory.CreateDirectory(reihe);
            var gut = Path.Combine(reihe, "Folge 01 – Grünes Glück.mp3"); File.WriteAllBytes(gut, [1, 2, 3]);
            Assert.Null(WondercraftReihe.DateiGrund(gut, wurzel, out var voll)); Assert.Equal(gut, voll);
            Assert.Null(WondercraftReihe.DateiGrund(Path.Combine(reihe, "FOLGE.MP3"), wurzel, out _)); // muss nicht existieren, Endung ohne Groß/klein
            var lang = Path.Combine(reihe, new string('ä', 120), new string('ö', 120) + ".mp3");             // lange Pfade und Umlaute bleiben erlaubt
            Assert.Null(WondercraftReihe.DateiGrund(lang, wurzel, out _));

            void Nein(string pfad, string teil)
            {
                var g = WondercraftReihe.DateiGrund(pfad, wurzel, out var v);
                Assert.True(g is not null, pfad); Assert.Contains(teil, g); Assert.Equal("", v);
            }
            Nein(@"\\server\freigabe\Folge.mp3", "Netzwerk");          // UNC: gäbe Windows-Anmeldedaten preis
            Nein("//server/freigabe/Folge.mp3", "Netzwerk");
            Nein(@"\\?\C:\Folge.mp3", "Netzwerk");                     // Gerätepfade
            Nein(@"\\.\C:\Folge.mp3", "Netzwerk");
            Nein(@"\??\UNC\server\x.mp3", "Netzwerk");
            Nein(Path.Combine(reihe, "start.exe"), "keine MP3");       // Programme startet Trendo nie
            Nein(Path.Combine(reihe, "Folge.mp3.lnk"), "keine MP3");
            Nein(Path.Combine(tmp, "anderswo.mp3"), "nicht im Podcast-Ordner");
            Nein(wurzel + "Fremd" + Path.DirectorySeparatorChar + "a.mp3", "nicht im Podcast-Ordner"); // „…\WondercraftFremd\“ ist nicht „…\Wondercraft\“
            Nein(reihe + @"\..\..\..\..\x.mp3", "..");
            Nein("Folge.mp3", "unvollständig");
            Nein(gut + ":strom.mp3", "Doppelpunkt");
            Nein("", "kein Pfad");
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact(DisplayName = "T-0834 KI-Podcast Sicherheit: Verknüpfungen (Junction, Symlink) im Podcast-Ordner werden abgelehnt")]
    public void Dateipfad_ohne_Verknuepfung()
    {
        var tmp = Tmp();
        try
        {
            var wurzel = Path.Combine(tmp, "Wondercraft"); Directory.CreateDirectory(wurzel);
            var draussen = Path.Combine(tmp, "draussen"); Directory.CreateDirectory(draussen); File.WriteAllBytes(Path.Combine(draussen, "x.mp3"), [1]);
            var link = Path.Combine(wurzel, "Reihe");
            if (OperatingSystem.IsWindows())
            {
                // Junction braucht unter Windows keine Sonderrechte (anders als ein Symlink)
                using var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", "mklink", "/J", link, draussen }, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
                p.WaitForExit(10000); Assert.Equal(0, p.ExitCode);
            }
            else Directory.CreateSymbolicLink(link, draussen);
            Assert.True(Directory.Exists(Path.Combine(link)));
            var g = WondercraftReihe.DateiGrund(Path.Combine(link, "x.mp3"), wurzel, out var v);
            Assert.NotNull(g); Assert.Contains("Verknüpfung", g); Assert.Equal("", v);
        }
        finally { foreach (var l in new[] { Path.Combine(tmp, "Wondercraft", "Reihe") }) if (Directory.Exists(l)) Directory.Delete(l); Directory.Delete(tmp, true); }
    }

    [Fact(DisplayName = "T-0834 KI-Podcast Sicherheit: eine MP3 als Datei-Symlink im Podcast-Ordner wird abgelehnt")]
    public void Dateipfad_ohne_Datei_Symlink()
    {
        var tmp = Tmp();
        try
        {
            var wurzel = Path.Combine(tmp, "Wondercraft"); Directory.CreateDirectory(wurzel);
            var draussen = Path.Combine(tmp, "draussen"); Directory.CreateDirectory(draussen); File.WriteAllBytes(Path.Combine(draussen, "x.mp3"), [1]);
            var datei = Path.Combine(wurzel, "y.mp3");
            try { File.CreateSymbolicLink(datei, Path.Combine(draussen, "x.mp3")); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Ueberspringen.Weil("Datei-Symlink braucht Entwicklermodus oder Adminrechte"); }
            var g = WondercraftReihe.DateiGrund(datei, wurzel, out var v);
            Assert.NotNull(g); Assert.Contains("Verknüpfung", g); Assert.Equal("", v);
        }
        finally { Directory.Delete(tmp, true); }
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Browser: Wondercraft und Anmeldeseiten bleiben im Fenster; fremde Tondateien, data:, about: (außer blank) und fremde blob: nicht")]
    public void Adressen()
    {
        Assert.True(WondercraftReihe.Erlaubt(new Uri(WondercraftReihe.Url)));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("https://app.wondercraft.ai/podcast/123")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("https://accounts.google.com/o/oauth2/auth")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("blob:https://www.wondercraft.ai/abc")));
        Assert.True(WondercraftReihe.Erlaubt(new Uri("about:blank")));
        // Sicherheitsprüfung T-0834: nichts davon darf als Seitenaufruf die Erlaubnisliste oder die Kinderprofil-Sperre umgehen
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://cdn.example.net/folge.mp3")));      // Tondatei auf fremdem Rechner
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://cdn.example.net/folge.wav?x=1")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("https://cdn.example.net/folge.m4a")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("data:text/html,<h1>fremd</h1>")));            // data: nie
        Assert.False(WondercraftReihe.Erlaubt(new Uri("data:audio/mpeg;base64,SUQz")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("about:srcdoc")));                             // about: nur blank
        Assert.False(WondercraftReihe.Erlaubt(new Uri("about:config")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("blob:https://www.example.com/abc")));         // blob: nur mit erlaubtem Ursprung
        Assert.False(WondercraftReihe.Erlaubt(new Uri("blob:https://wondercraft.ai.example.com/abc")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("blob:http://www.wondercraft.ai/abc")));
        Assert.False(WondercraftReihe.Erlaubt(new Uri("blob:null/abc")));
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

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Einfügetext: Deutsch, Folge n von N, Länge, Bezug auf vorige und nächste Folge, höchstens 1500 Zeichen")]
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
        Assert.Equal("Deutschsprachiger Podcast. Thema: Tee. Sprache: Deutsch. Länge: etwa 1 Minute. Zwei Stimmen im lockeren Gespräch, leicht verständlich, mit einem konkreten Beispiel.\n\n" + WondercraftKlang.Regie, WondercraftReihe.Text(allein, 1));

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

    // ───────────── B: Stimmqualität ─────────────

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Regie im Einfügetext: lebendig, Gefühle, Lachen, Pausen, keine Vorlese-Stimme; Aussprache nur für Begriffe dieser Folge; höchstens 1500 Zeichen")]
    public void Regie_und_Aussprache_im_Text()
    {
        foreach (var w in new[] { "lebendiges Gespräch", "keine Vorlese-Stimme", "Lachen oder Schmunzeln", "Pausen", "Betonung", "ernst", "freudig", "Hochdeutsch" })
            Assert.Contains(w, WondercraftKlang.Regie);
        var r = WondercraftReihe.NeueReihe("Technik", 2, 5);
        WondercraftReihe.Thema(r, 1, "Wie ein Podcast entsteht");
        WondercraftReihe.Thema(r, 2, "Was die NASA plant");
        Assert.Equal(2, WondercraftKlang.Vorschlagen(r));
        var t1 = WondercraftReihe.Text(r, 1); var t2 = WondercraftReihe.Text(r, 2);
        Assert.Contains(WondercraftKlang.Regie, t1);
        Assert.Contains("Aussprache: „Podcast“ englisch aussprechen.", t1);
        Assert.DoesNotContain("NASA“", t1);
        Assert.Contains("„NASA“ als Wort sprechen", t2);
        // Hinweis von der Person geändert → so im Text; Wort nur als ganzes Wort („Podcaster“ zählt nicht als „Podcast“)
        WondercraftKlang.BegriffSetzen(r, "Podcast", "englisch: Pod-kast");
        Assert.Contains("„Podcast“ englisch: Pod-kast", WondercraftReihe.Text(r, 1));
        WondercraftReihe.Thema(r, 1, "Ein Tag als Podcaster");
        Assert.DoesNotContain("Aussprache", WondercraftReihe.Text(r, 1));
        // sehr lang: Thema und Regie bleiben, Aussprache gekürzt, nie über der Grenze
        var lang = WondercraftReihe.NeueReihe(new string('T', 120), 3, 5);
        WondercraftReihe.Thema(lang, 2, new string('x', 280) + " Meeting Podcast");
        for (var i = 0; i < 30; i++) WondercraftKlang.BegriffSetzen(lang, "Wort" + i, new string('h', 100));
        WondercraftKlang.NotizenSetzen(lang, string.Join(" ", Enumerable.Range(0, 30).Select(i => "Wort" + i)));
        var tl = WondercraftReihe.Text(lang, 2);
        Assert.True(tl.Length <= WondercraftReihe.MaxText, tl.Length.ToString());
        Assert.Contains(new string('x', 280), tl); Assert.Contains(WondercraftKlang.Regie, tl);
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Begriffe erkennen: Abkürzungen, englische Wörter, Fremdwörter; deutsche Wörter auf -ing und Umlaute bleiben unberührt")]
    public void Begriffe_erkennen()
    {
        var b = WondercraftKlang.Erkennen("KI-Podcast über Social Media, Meeting-Tipps, die NASA, Recycling und Coaching. Im Frühling gießen wir den Hering? Nein: Lehrling, Schmetterling, Ring.");
        string? H(string w) => b.FirstOrDefault(x => x.Wort == w)?.Hinweis;
        Assert.Equal("Buchstaben einzeln: K-I", H("KI"));
        Assert.Equal("als Wort sprechen", H("NASA"));
        Assert.Equal("englisch aussprechen", H("Podcast"));
        Assert.Equal("englisch aussprechen", H("Social"));
        Assert.Equal("englisch aussprechen", H("Media"));
        Assert.Equal("englisch aussprechen", H("Meeting"));
        Assert.Equal("englisch aussprechen", H("Recycling"));
        Assert.NotNull(H("Coaching"));
        foreach (var de in new[] { "Frühling", "gießen", "Hering", "Lehrling", "Schmetterling", "Ring", "Tipps", "über", "Nein" }) Assert.Null(H(de));
        Assert.Equal("englisch buchstabieren: A-I", WondercraftKlang.Erkennen("AI")[0].Hinweis);
        Assert.Equal("Fremdwort – Aussprache prüfen", WondercraftKlang.Erkennen("Couture")[0].Hinweis);
        Assert.Empty(WondercraftKlang.Erkennen("Der Garten blüht im Sommer 2026."));
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Begriffsliste: Vorschlag, Hinweis ändern bleibt, Entfernen bleibt entfernt, Notizen zählen, Grenzen mit verständlicher Ablehnung")]
    public void Begriffsliste()
    {
        var r = WondercraftReihe.NeueReihe("Social Media für Vereine", 2, 3);
        WondercraftKlang.NotizenSetzen(r, "Gast: Erika Muster vom TÜV");
        Assert.Equal(3, WondercraftKlang.Vorschlagen(r)); // Social, Media, TÜV
        WondercraftKlang.BegriffSetzen(r, "media", "englisch: Mie-di-a"); // Groß/klein egal, nur Hinweis geändert
        WondercraftKlang.BegriffEntfernen(r, "Social");
        WondercraftKlang.BegriffSetzen(r, "Erika Muster", "Name, Betonung auf E");
        Assert.Equal(0, WondercraftKlang.Vorschlagen(r));
        var l = WondercraftKlang.Begriffe(r);
        Assert.Equal(["Media", "TÜV", "Erika Muster"], l.Select(x => x.Wort));
        Assert.Equal("englisch: Mie-di-a", l[0].Hinweis);
        Assert.Equal("eigener Begriff", l[2].Art);
        // wieder eingetragen gilt der entfernte Begriff wieder
        WondercraftKlang.BegriffSetzen(r, "Social", "englisch");
        Assert.Contains(WondercraftKlang.Begriffe(r), x => x.Wort == "Social");

        Assert.Contains("zuerst ein Wort", Assert.Throws<ArgumentException>(() => WondercraftKlang.BegriffSetzen(r, "  ", "x")).Message);
        Assert.Contains("zu lang", Assert.Throws<ArgumentException>(() => WondercraftKlang.BegriffSetzen(r, new string('w', 61), "x")).Message);
        Assert.Contains("zu lang", Assert.Throws<ArgumentException>(() => WondercraftKlang.BegriffSetzen(r, "Wort", new string('h', 121))).Message);
        Assert.Contains("zu lang", Assert.Throws<ArgumentException>(() => WondercraftKlang.NotizenSetzen(r, new string('n', 1001))).Message);
        for (var i = WondercraftKlang.Begriffe(r).Count; i < WondercraftKlang.MaxBegriffe; i++) WondercraftKlang.BegriffSetzen(r, "W" + i, "");
        Assert.Contains("schon 40", Assert.Throws<InvalidOperationException>(() => WondercraftKlang.BegriffSetzen(r, "Zuviel", "")).Message);
        WondercraftKlang.BegriffSetzen(r, "W10", "geändert"); // Ändern geht auch bei voller Liste
    }

    /// <summary>whisper.cpp-Ausgabe mit -ml 1 -ojf (ein Wort je Abschnitt, Sicherheit je Token).</summary>
    internal static string WhisperJson(params (string Wort, int Von, int Bis, double P)[] w) => new JsonObject
    {
        ["transcription"] = new JsonArray([.. w.Select(x => (JsonNode)new JsonObject
        {
            ["text"] = " " + x.Wort, ["offsets"] = new JsonObject { ["from"] = x.Von, ["to"] = x.Bis },
            ["tokens"] = new JsonArray(new JsonObject { ["text"] = "[_BEG_]", ["p"] = 0.1 }, new JsonObject { ["text"] = " " + x.Wort, ["p"] = x.P }),
        })]),
    }.ToJsonString();

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Aussprache: Whisper-Wörter mit Sicherheit lesen, Begriffe abgleichen (auch über zwei Wörter), Funde mit Zeitmarke")]
    public void Aussprache_Abgleich()
    {
        var json = WhisperJson(("Heute", 0, 400, 0.95), ("reden", 400, 800, 0.9), ("wir", 800, 1000, 0.97), ("über", 1000, 1300, 0.9), ("Social", 1300, 1700, 0.88),
            ("Media", 1700, 2100, 0.85), ("und", 2100, 2300, 0.99), ("die", 2300, 2400, 0.99), ("Nasa,", 62000, 62500, 0.31), ("Quuxblatt", 75000, 75600, 0.2));
        var w = WondercraftKlang.Woerter(json);
        Assert.Equal(10, w.Count);
        Assert.Equal("Social", w[4].Text); Assert.Equal(1.3, w[4].Von, 3); Assert.Equal(0.88, w[4].Sicherheit!.Value, 3);
        var begriffe = new List<WondercraftKlang.Begriff> { new("Social Media", "englisch", "Englisch"), new("NASA", "als Wort sprechen", "Abkürzung"), new("Meeting", "englisch", "Englisch") };
        var f = WondercraftKlang.Abgleich(w, begriffe);
        Assert.DoesNotContain(f, x => x.Wort == "Social Media");
        var nasa = Assert.Single(f, x => x.Wort == "NASA");
        Assert.Equal("1:02", WondercraftKlang.Zeit(nasa.Zeit!.Value)); Assert.Contains("unsicher erkannt (31", nasa.Was); Assert.Contains("als Wort sprechen", nasa.Was);
        var meeting = Assert.Single(f, x => x.Wort == "Meeting"); Assert.Null(meeting.Zeit); Assert.Contains("nicht erkannt", meeting.Was);
        var sonst = Assert.Single(f, x => x.Wort == "Quuxblatt"); Assert.Equal(75.0, sonst.Zeit!.Value, 3);
        Assert.DoesNotContain(f, x => x.Wort == "die"); // kurze Füllwörter nie
        // ohne Token-Sicherheit (-oj): nur „nicht erkannt“
        var ohne = WondercraftKlang.Woerter("""{"transcription":[{"text":" Hallo","offsets":{"from":0,"to":300}},{"text":"[Musik]","offsets":{"from":300,"to":900}}]}""");
        Assert.Single(ohne); Assert.Null(ohne[0].Sicherheit);
        // Ergebnis bleibt an der Folge und wird lesbar angezeigt
        var e = WondercraftKlang.Ergebnis(null, f, null, new DateTime(2026, 12, 19, 10, 0, 0, DateTimeKind.Utc));
        var z = WondercraftKlang.Zeilen(JsonNode.Parse(e.ToJsonString()) as JsonObject);
        Assert.Contains("1:02 · „NASA“: unsicher erkannt (31 %) – anhören, als Wort sprechen", z.Select(x => x.Replace(' ', ' ')));
        Assert.Contains(z, x => x.StartsWith("„Meeting“: nicht erkannt", StringComparison.Ordinal));
        Assert.Equal(["Aussprache: alle Begriffe erkannt, keine unsicheren Wörter."], WondercraftKlang.Zeilen(WondercraftKlang.Ergebnis(null, [], null, DateTime.UtcNow)));
    }

    /// <summary>Sprechähnlicher Ton: Grundton mit Obertönen, wahlweise mit wechselnder Tonhöhe, Lautstärke und Pausen.</summary>
    internal static Trendo.Core.Media.AudioBuf Stimme(bool lebendig, double sekunden = 30, int rate = 16000)
    {
        var n = (int)(sekunden * rate); var x = new float[n]; double phase = 0;
        for (var i = 0; i < n; i++)
        {
            var t = i / (double)rate;
            var f0 = lebendig ? 165 * Math.Pow(2, 4.0 / 12 * Math.Sin(2 * Math.PI * 0.7 * t)) : 150;
            phase += 2 * Math.PI * f0 / rate;
            var amp = lebendig ? 0.25 + 0.2 * Math.Sin(2 * Math.PI * 0.45 * t) : 0.35;
            if (lebendig && t % 2.5 > 2.0) amp = 0; // Pause von 0,5 s alle 2,5 s
            x[i] = (float)(amp * (Math.Sin(phase) + 0.5 * Math.Sin(2 * phase) + 0.25 * Math.Sin(3 * phase)) / 1.75);
        }
        return new Trendo.Core.Media.AudioBuf(rate, [x, x]);
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Klang: gleichförmige Stimme ohne Pausen heißt „monoton“ und „kaum Pausen“, wechselnde Stimme „lebendig“ mit Betonung; Stille wird gemeldet")]
    public void Klang_messen()
    {
        var mono = WondercraftKlang.Messen(Stimme(false));
        Assert.True(mono.TonhoeheHalbtoene < 1.2, mono.TonhoeheHalbtoene.ToString());
        Assert.Contains(mono.Hinweise, h => h.StartsWith("Tonhöhe: wirkt monoton", StringComparison.Ordinal));
        Assert.Contains(mono.Hinweise, h => h.StartsWith("Lautstärke: sehr gleichförmig", StringComparison.Ordinal));
        Assert.Contains(mono.Hinweise, h => h.StartsWith("Pausen: kaum Pausen", StringComparison.Ordinal));

        var lebendig = WondercraftKlang.Messen(Stimme(true));
        Assert.True(lebendig.TonhoeheHalbtoene >= 2.0, lebendig.TonhoeheHalbtoene.ToString());
        Assert.Contains(lebendig.Hinweise, h => h.StartsWith("Tonhöhe: lebendig", StringComparison.Ordinal));
        Assert.Contains(lebendig.Hinweise, h => h.StartsWith("Lautstärke: mit Betonung", StringComparison.Ordinal));
        Assert.InRange(lebendig.PausenProMinute, 20, 28); // 0,5 s Pause alle 2,5 s
        Assert.Equal(30, lebendig.Sekunden, 1);

        var still = WondercraftKlang.Messen(Trendo.Core.Media.AudioBuf.Silence(5, 16000, 1));
        Assert.Equal(["Die Datei ist stumm oder zu kurz für eine Messung."], still.Hinweise);
        // 16-kHz-Mono für Whisper: Länge stimmt, Stereo wird gemittelt
        var m = WondercraftKlang.Mono16k(new Trendo.Core.Media.AudioBuf(44100, [new float[44100], Enumerable.Repeat(0.5f, 44100).ToArray()]));
        Assert.Equal(16000, m.Rate); Assert.Single(m.Data); Assert.Equal(16000, m.Length); Assert.Equal(0.25f, m.Data[0][8000], 3);
    }

    [Fact(DisplayName = "T-0834 KI-Podcast (Wondercraft) – Feintuning nur mit Quelle von wondercraft.ai, ehrlicher Hinweis zum Plan; Bedingungen nur verlinkt")]
    public void Feintuning_belegt()
    {
        Assert.All(WondercraftKlang.Feintuning.Where(f => f.Quelle.Length > 0), f => Assert.StartsWith("https://www.wondercraft.ai/", f.Quelle));
        Assert.Contains(WondercraftKlang.Feintuning, f => f.Schritt.Contains("Highlight a word, add emotion or a laugh", StringComparison.Ordinal));
        Assert.Contains("kostenlosen Plan", WondercraftKlang.FeintuningEhrlich);
        Assert.StartsWith("https://support.wondercraft.ai/", WondercraftReihe.BedingungenUrl);
        Assert.True(WondercraftReihe.Innen(new Uri(WondercraftReihe.BedingungenUrl)));
    }
}
