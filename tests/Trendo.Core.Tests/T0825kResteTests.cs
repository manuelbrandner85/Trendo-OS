using System.Text;
using Trendo.Core.Entwickeln.Chatbot;
using Trendo.Core.Entwickeln.Setup;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825k Abschnitt B: Abgleich bei geänderter Groß- und Kleinschreibung, Installer, Chatbot, Godot-Absturz.</summary>
public sealed class T0825kResteTests : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0825k-r-" + Guid.NewGuid().ToString("N")[..8])).FullName; readonly string _l, _r; readonly OrdnerPapierkorb _korb; AbgleichStand? _stand;
    public T0825kResteTests() { _l = Directory.CreateDirectory(Path.Combine(_root, "Links")).FullName; _r = Directory.CreateDirectory(Path.Combine(_root, "Rechts")).FullName; _korb = new(Path.Combine(_root, "korb")); }
    public void Dispose() => Directory.Delete(_root, true);
    static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    void Beide(string rel, string text) { foreach (var w in new[] { _l, _r }) { var f = Path.Combine(w, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text, new UTF8Encoding(false)); File.SetLastWriteTimeUtc(f, T0); } }
    static void Um(string w, string von, string nach, bool ordner = false) { var m = Path.Combine(w, "zwischen"); if (ordner) { Directory.Move(Path.Combine(w, von), m); Directory.Move(m, Path.Combine(w, nach)); } else { File.Move(Path.Combine(w, von), m); File.Move(m, Path.Combine(w, nach)); } }
    static string[] Namen(string w) => [.. Directory.EnumerateFileSystemEntries(w, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(w, f)).Where(f => !f.Contains(Abgleich.Versionsordner)).Order(StringComparer.Ordinal)];
    AbgleichPaar Paar(AbgleichArt art) => new() { Id = "p1", Name = "Testpaar", Links = _l, Rechts = _r, Art = art };
    AbgleichPlan Plan(AbgleichPaar p) => Abgleich.Vergleichen(p, p.Art == AbgleichArt.Zweiseitig ? _stand : null, _korb, new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero));
    AbgleichErgebnis Lauf(AbgleichPaar p) { var plan = Plan(p); var e = Abgleich.Ausfuehren(Principal.LocalOwner, plan, _korb, null); if (p.Art == AbgleichArt.Zweiseitig) _stand = Abgleich.StandNachLauf(p, plan, e, _stand); return e; }

    [Fact(DisplayName = "T-0825k B12 Spiegeln: nur groß oder klein anders geschriebene Dateien und Ordner heißen danach rechts wie links, nichts kommt in den Papierkorb; Zurücknehmen bringt den alten Namen")]
    public void Spiegeln_name()
    {
        Beide("brief.txt", "eins"); Beide(@"fotos\a.jpg", "bild"); Um(_l, "brief.txt", "Brief.TXT"); Um(_l, "fotos", "Fotos", true); var p = Paar(AbgleichArt.Spiegeln); Assert.Contains("2 nur umbenennen", Abgleich.Zusammenfassung(Plan(p)));
        var alt = Namen(_r); var e = Lauf(p); Assert.Equal((0, 0, 0, 2), (e.Fehler, e.Kopiert, e.Geloescht, e.Verschoben.Count)); Assert.Equal(Namen(_l), Namen(_r)); Assert.Empty(_korb.Weggeworfen); Assert.Empty(Plan(p).Arbeit);
        var (n, meld) = Abgleich.VerschiebenZuruecknehmen(Principal.LocalOwner, p, new() { Links = _l, Rechts = _r, Liste = [.. e.Verschoben] }, null); Assert.Equal(2, n); Assert.Empty(meld); Assert.Equal(alt, Namen(_r));
    }

    [Theory(DisplayName = "T-0825k B12 Zweiseitig: Wer umbenannt hat, gibt den Namen weiter, in beide Richtungen"), InlineData(true), InlineData(false)]
    public void Zweiseitig_name(bool links)
    {
        Beide("brief.txt", "eins"); Beide(@"fotos\a.jpg", "bild"); var p = Paar(AbgleichArt.Zweiseitig); Lauf(p); var w = links ? _l : _r; Um(w, "brief.txt", "Brief.txt"); Um(w, "fotos", "FOTOS", true); var e = Lauf(p);
        Assert.Equal((0, 2), (e.Fehler, e.Verschoben.Count)); Assert.Equal(["Brief.txt", "FOTOS", @"FOTOS\a.jpg"], Namen(_l)); Assert.Equal(Namen(_l), Namen(_r)); Assert.Empty(Plan(p).Arbeit);
    }

    [Fact(DisplayName = "T-0825k B12: Ist nicht klar, wer umbenannt hat (erster Lauf, älterer Stand), oder heißt die Art „Aktualisieren“, bleibt alles, wie es ist")]
    public void Unklar_name()
    {
        Beide("brief.txt", "eins"); Um(_r, "brief.txt", "BRIEF.txt"); Assert.Empty(Plan(Paar(AbgleichArt.Aktualisieren)).Arbeit); var p = Paar(AbgleichArt.Zweiseitig); Assert.Empty(Plan(p).Arbeit); Lauf(p); Assert.Empty(Plan(p).Arbeit);
        _stand!.NameAnders = null; Um(_l, "brief.txt", "Brief.txt"); Assert.Empty(Plan(p).Arbeit); Assert.Equal(["BRIEF.txt"], Namen(_r));
    }

    [Fact(DisplayName = "T-0825k P2: Ein Symbol mit riesigen Maßen im Inneren ist ungültig, ein normales bleibt")]
    public void Ico()
    {
        static string Bild(int w, int h) { var b = new byte[22 + 60]; b[2] = 1; b[4] = 1; b[6] = b[7] = 32; BitConverter.GetBytes(60).CopyTo(b, 14); BitConverter.GetBytes(22).CopyTo(b, 18); BitConverter.GetBytes(40).CopyTo(b, 22); BitConverter.GetBytes(w).CopyTo(b, 26); BitConverter.GetBytes(h).CopyTo(b, 30); return Convert.ToBase64String(b); }
        string Nach(string s) => Setupbuch.Lesen(Setupbuch.Json(new IbBuch { Symbol = s })).Symbol; Assert.Equal(Bild(32, 64), Nach(Bild(32, 64))); Assert.Throws<InvalidDataException>(() => Nach(Bild(60_000, 120_000)));
    }

    [Fact(DisplayName = "T-0825k B9: Die Prüfung sagt, dass ein Update Daten neben der EXE entfernt")]
    public void Update_daten()
    {
        File.WriteAllText(Path.Combine(_l, "Zettel.exe"), "x"); var b = new IbBuch { Ordner = _l, Haupt = "Zettel.exe", Name = "Zettel" };
        Assert.Contains(Setupbuch.Pruefen(b, Setupbuch.Einlesen(b) with { Exe = new("x64", true, true, true, "", "", "") }), x => !x.Fehler && x.Text.Contains("neben der EXE") && x.Text.Contains("%AppData%"));
    }

    [Fact(DisplayName = "T-0825k B13: Nach falscher Eingabe steht der Weg zum Menschen dabei; getippte Wünsche führen hin, Namen und Verneinungen nicht")]
    public void Mensch()
    {
        var b = ChatbotPlan.Beispiel(); b.Schritte.First(s => s.Id == "s4").Eingabe = "zahl"; (string Art, IReadOnlyList<string> K, bool Ende) Rede(params string[] l) { var g = new ChatbotGespraech(b); g.Start(); List<CbAus> a = []; foreach (var x in l) a = g.Sag(x); return (a[^1].Art, a[^1].Knoepfe, g.Ende); }
        var f = Rede("Reparatur", "Erika", "x"); Assert.Equal("fehler", f.Art); Assert.Equal([ChatbotPlan.Mensch], f.K);
        foreach (var l in new string[][] { ["1", "Mitarbeiter"], ["1", "Mensch"], ["1", "mit jemandem sprechen"], ["1", "Ich möchte bitte mit einem echten Menschen reden!"], ["Reparatur", "Kann ich mit einem Mitarbeiter sprechen?"], ["Reparatur", "Erika", "Mitarbeiterin"] }) Assert.True(Rede(l).Art == "mensch", string.Join("/", l));
        foreach (var l in new string[][] { ["1", "Ich will nicht mit einem Menschen sprechen"], ["1", "Mitarbeiter werden"], ["Reparatur", "Mensch"], ["Reparatur", "Erika", "eine Person"] }) Assert.False(Rede(l).Ende, string.Join("/", l));
        foreach (var s in b.Schritte.Where(s => s.Art == "mensch")) s.Art = "ende"; Assert.Empty(Rede("Reparatur", "Erika", "x").K); Assert.Equal("fehler", Rede("Reparatur", "Erika", "Mitarbeiter").Art);
    }

    [Theory(DisplayName = "T-0825k B16: Nur ein Absturz von Godot zählt als Absturz, nie ein Fehler im Projekt, ein Zeitablauf oder ein fehlendes Recht")]
    [InlineData(-1073741819, "", true)]
    [InlineData(139, "", true)]
    [InlineData(1, "CrashHandlerException: Program crashed", true)]
    [InlineData(0, "", false)]
    [InlineData(1, "ERROR: x", false)]
    [InlineData(-1, "Testmodus", false)]
    [InlineData(-4, "", false)]
    [InlineData(-1073741819, "SCRIPT ERROR: Parse Error: x", false)]
    [InlineData(-1073741819, "TRENDO-FEHLER kein Ziel", false)]
    public void Godot(int exit, string aus, bool absturz) => Assert.Equal(absturz, EngineTargets.GodotAbgestuerzt(exit, aus));
}
