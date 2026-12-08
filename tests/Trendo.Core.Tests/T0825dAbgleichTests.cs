using System.Text;
using Trendo.Core.Sys.Sichern;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0825d Punkt 2: „Dateien synchronisieren“ erkennt verschobene Dateien. Alles nur in eigenen Temp-Ordnern („t0825d-ab-…“), Papierkorb ist ein Ordner-Ersatz.
/// Jede Datenverlust-Gefahr hat einen Test; am Ende müssen immer alle Inhalte noch irgendwo liegen.</summary>
public sealed class T0825dAbgleichTests : IDisposable
{
    readonly string _root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0825d-ab-" + Guid.NewGuid().ToString("N")[..8])).FullName;
    readonly OrdnerPapierkorb _korb; readonly string _l, _r;
    static readonly Principal Erw = Principal.LocalOwner;
    static readonly DateTimeOffset Jetzt = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    static readonly DateTime T0 = new(2026, 11, 1, 10, 0, 0, DateTimeKind.Utc);
    AbgleichStand? _stand;

    public T0825dAbgleichTests() { _korb = new(Path.Combine(_root, "korb")); _l = Directory.CreateDirectory(Path.Combine(_root, "Links")).FullName; _r = Directory.CreateDirectory(Path.Combine(_root, "Rechts")).FullName; }
    public void Dispose()
    {
        foreach (var f in Directory.EnumerateFiles(_root, "*", SearchOption.AllDirectories)) File.SetAttributes(f, FileAttributes.Normal);
        Directory.Delete(_root, true);
    }

    static void Schreibe(string w, string rel, string text, DateTime? t = null) { var f = Path.Combine(w, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, text, new UTF8Encoding(false)); File.SetLastWriteTimeUtc(f, t ?? T0); }
    void Beide(string rel, string text) { Schreibe(_l, rel, text); Schreibe(_r, rel, text); }
    static void Zieh(string w, string von, string nach) { Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(w, nach))!); File.Move(Path.Combine(w, von), Path.Combine(w, nach)); }
    static string[] Dateien(string w) => [.. Directory.EnumerateFiles(w, "*", SearchOption.AllDirectories).Where(f => !f.Contains(Abgleich.Versionsordner)).Select(f => Path.GetRelativePath(w, f) + "=" + File.ReadAllText(f)).Order(StringComparer.Ordinal)];
    AbgleichPaar Paar(AbgleichArt art) => new() { Id = "p1", Name = "Testpaar", Links = _l, Rechts = _r, Art = art };
    AbgleichPlan Plan(AbgleichPaar p) => Abgleich.Vergleichen(p, p.Art == AbgleichArt.Zweiseitig ? _stand : null, _korb, Jetzt);
    AbgleichErgebnis Lauf(AbgleichPaar p, AbgleichPlan? plan = null)
    {
        plan ??= Plan(p); var e = Abgleich.Ausfuehren(Erw, plan, _korb, null);
        if (p.Art == AbgleichArt.Zweiseitig) _stand = Abgleich.StandNachLauf(p, plan, e, _stand);
        return e;
    }

    [Fact(DisplayName = "T-0825d 2 Spiegeln: verschobene und umbenannte Datei wird rechts nur verschoben (nichts im Papierkorb, nichts kopiert); Vorschau nennt „von … nach …“; leerer alter Ordner ist weg; danach sind beide Seiten gleich")]
    public void Spiegeln_verschiebt()
    {
        Beide(@"Alt\Urlaub Ä.jpg", "bild"); Beide("Brief.txt", "brief eins"); Zieh(_l, @"Alt\Urlaub Ä.jpg", @"Fotos\2026\Urlaub Ä.jpg"); Directory.Delete(Path.Combine(_l, "Alt")); Zieh(_l, "Brief.txt", "Brief an Jürgen.txt");
        File.SetLastWriteTimeUtc(Path.Combine(_l, "Brief an Jürgen.txt"), T0.AddDays(2)); File.SetAttributes(Path.Combine(_r, "Brief.txt"), FileAttributes.ReadOnly); // andere Zeit, Schreibschutz
        var p = Paar(AbgleichArt.Spiegeln); var plan = Plan(p); var z = plan.Zeilen.Single(x => x.Pfad == @"Fotos\2026\Urlaub Ä.jpg");
        Assert.Equal((AbgleichKategorie.Verschoben, AbgleichAktion.VerschiebenRechts, @"Alt\Urlaub Ä.jpg"), (z.Kategorie, z.Aktion, z.Von));
        Assert.Contains(@"verschoben von „Alt\Urlaub Ä.jpg“ nach „Fotos\2026\Urlaub Ä.jpg“", z.Grund); Assert.Contains("2 nur verschieben", Abgleich.Zusammenfassung(plan)); Assert.Contains("\"Alt\\Urlaub Ä.jpg\"\r\n", Abgleich.PlanCsv(plan));
        var e = Lauf(p, plan); Assert.Equal((0, 0, 2, 0L), (e.Fehler, e.Kopiert, e.Verschoben.Count, e.Bytes)); Assert.Empty(_korb.Weggeworfen);
        Assert.Equal(Dateien(_l), Dateien(_r)); Assert.False(Directory.Exists(Path.Combine(_r, "Alt"))); Assert.True(File.GetAttributes(Path.Combine(_r, "Brief an Jürgen.txt")).HasFlag(FileAttributes.ReadOnly));
        Assert.Contains("verschoben von", string.Join(" ", e.Meldungen)); Assert.Equal("Beide Seiten sind gleich – nichts zu tun.", Abgleich.Zusammenfassung(Plan(p)));
    }

    [Theory(DisplayName = "T-0825d 2 Zweiseitig: verschoben auf einer Seite → die andere zieht nach, in beide Richtungen; nächster Lauf hat nichts zu tun"), InlineData(true), InlineData(false)]
    public void Zweiseitig_verschiebt(bool links)
    {
        Beide("a.txt", "inhalt a"); Beide("b.txt", "b"); var p = Paar(AbgleichArt.Zweiseitig); Lauf(p);
        Zieh(links ? _l : _r, "a.txt", @"Ordner\a neu.txt"); var e = Lauf(p);
        Assert.Equal((1, 0, 0), (e.Verschoben.Count, e.Kopiert, e.Geloescht)); Assert.Empty(_korb.Weggeworfen); Assert.Equal([@"Ordner\a neu.txt=inhalt a", "b.txt=b"], Dateien(_l)); Assert.Equal(Dateien(_l), Dateien(_r));
        Assert.DoesNotContain("a.txt", _stand!.Dateien.Keys); Assert.Empty(Plan(p).Arbeit);
    }

    [Fact(DisplayName = "T-0825d 2 Mehrdeutig: zwei gleiche Dateien, leere Dateien, gleiche Größe mit anderem Inhalt und gesperrte Dateien laufen wie bisher (kopieren und in den Papierkorb)")]
    public void Mehrdeutig_wie_bisher()
    {
        Beide("k1.txt", "kopie"); Beide("k2.txt", "kopie"); Beide("leer.txt", ""); Beide("x.txt", "1234567"); Beide("g.txt", "gesperrt, eindeutig");
        Zieh(_l, "k1.txt", "n1.txt"); Zieh(_l, "k2.txt", "n2.txt"); Zieh(_l, "leer.txt", "leer2.txt"); File.Delete(Path.Combine(_l, "x.txt")); Schreibe(_l, "y.txt", "7654321"); Zieh(_l, "g.txt", "g2.txt");
        var p = Paar(AbgleichArt.Spiegeln); AbgleichPlan plan;
        using (new FileStream(Path.Combine(_r, "g.txt"), FileMode.Open, FileAccess.Read, FileShare.None)) plan = Plan(p);
        Assert.Equal(0, plan.Zahl(AbgleichKategorie.Verschoben)); Assert.Contains(plan.Hinweise, h => h.Contains("g.txt"));
        Lauf(p, plan); Assert.Equal(5, _korb.Weggeworfen.Count); Assert.Equal(Dateien(_l), Dateien(_r));
        p.VerschiebenErkennen = false; Zieh(_l, "y.txt", "y2.txt"); Assert.Equal(0, Plan(p).Zahl(AbgleichKategorie.Verschoben)); // abschaltbar
    }

    [Fact(DisplayName = "T-0825d 2 Konflikt: auf beiden Seiten verschieden verschoben → beide Orte bleiben, kein Inhalt geht verloren, nichts im Papierkorb")]
    public void Beidseitig_verschoben()
    {
        Beide("a.txt", "wichtig"); var p = Paar(AbgleichArt.Zweiseitig); Lauf(p); Zieh(_l, "a.txt", "links.txt"); Zieh(_r, "a.txt", "rechts.txt");
        Lauf(p); Assert.Equal(["links.txt=wichtig", "rechts.txt=wichtig"], Dateien(_l)); Assert.Equal(Dateien(_l), Dateien(_r)); Assert.Empty(_korb.Weggeworfen);
    }

    [Fact(DisplayName = "T-0825d 2 Konflikt: links verschoben, rechts gleichzeitig geändert → die geänderte Fassung bleibt liegen und wird als Konflikt gezeigt; verschoben UND geändert zählt nicht als Verschieben")]
    public void Verschoben_und_geaendert()
    {
        Beide("a.txt", "fassung 1"); Beide("b.txt", "bbb 1"); var p = Paar(AbgleichArt.Zweiseitig); Lauf(p);
        Zieh(_l, "a.txt", "neu.txt"); Schreibe(_r, "a.txt", "fassung 2", T0.AddDays(1)); Zieh(_l, "b.txt", "b2.txt"); Schreibe(_l, "b2.txt", "bbb 2", T0.AddDays(1));
        var plan = Plan(p); Assert.Equal(AbgleichKategorie.Konflikt, plan.Zeilen.Single(z => z.Pfad == "a.txt").Kategorie); Assert.Equal(0, plan.Zahl(AbgleichKategorie.Verschoben));
        Lauf(p, plan); Assert.Equal("fassung 2", File.ReadAllText(Path.Combine(_r, "a.txt"))); Assert.Equal("fassung 1", File.ReadAllText(Path.Combine(_r, "neu.txt")));
        Assert.Equal(AbgleichKategorie.Konflikt, Plan(p).Zeilen.Single(z => z.Pfad == "a.txt").Kategorie); // bleibt offen, wird nicht still entschieden
    }

    [Theory(DisplayName = "T-0825d 2 Seit der Vorschau verändert: Ziel belegt, alte Datei geändert, Vorlage geändert, Ordner am Ziel → übersprungen oder Fehler, nichts überschrieben; beide Orte bleiben für den nächsten Lauf offen")]
    [InlineData("ziel"), InlineData("alt"), InlineData("vorlage"), InlineData("ordner")]
    public void Seit_vorschau_veraendert(string fall)
    {
        Beide("a.txt", "inhalt"); var p = Paar(AbgleichArt.Zweiseitig); Lauf(p); Zieh(_l, "a.txt", "n.txt"); var plan = Plan(p); Assert.Equal(1, plan.Zahl(AbgleichKategorie.Verschoben));
        switch (fall)
        {
            case "ziel": Schreibe(_r, "n.txt", "fremd"); break;
            case "alt": Schreibe(_r, "a.txt", "rechts neu", T0.AddDays(1)); break;
            case "vorlage": Schreibe(_l, "n.txt", "links neu", T0.AddDays(1)); break;
            default: Directory.CreateDirectory(Path.Combine(_r, "n.txt")); break;
        }
        var vorher = Dateien(_r); var e = Lauf(p, plan); Assert.Empty(e.Verschoben); Assert.Equal(1, e.Uebersprungen + e.Fehler); Assert.Equal(vorher, Dateien(_r)); Assert.Empty(_korb.Weggeworfen);
        Assert.Superset(new HashSet<string> { "a.txt", "n.txt" }, e.Offen.ToHashSet()); Assert.Contains("a.txt", _stand!.Dateien.Keys); Assert.DoesNotContain("n.txt", _stand.Dateien.Keys);
    }

    [Fact(DisplayName = "T-0825d 2 „Aktualisieren“ und der erste zweiseitige Lauf entfernen nichts – also auch kein Verschieben; „nach rechts kopieren“ statt verschieben lässt den alten Ort stehen; aus einer Datei wird ein Ordner gleichen Namens")]
    public void Ohne_loeschen_kein_verschieben()
    {
        Beide("a.txt", "inhalt"); Zieh(_l, "a.txt", "n.txt");
        foreach (var art in new[] { AbgleichArt.Aktualisieren, AbgleichArt.Zweiseitig }) Assert.Equal(0, Plan(Paar(art)).Zahl(AbgleichKategorie.Verschoben));
        var p = Paar(AbgleichArt.Spiegeln); var plan = Plan(p); var z = plan.Zeilen.Single(x => x.Von.Length > 0); Assert.Equal([AbgleichAktion.VerschiebenRechts, AbgleichAktion.NachRechts, AbgleichAktion.Nichts], Abgleich.Wahl(z));
        z.Aktion = AbgleichAktion.NachRechts; Lauf(p, plan); Assert.Equal(["a.txt=inhalt", "n.txt=inhalt"], Dateien(_r));
        File.Delete(Path.Combine(_r, "a.txt")); Beide("notiz", "wird ordner"); Zieh(_l, "notiz", "tmp1"); Zieh(_l, "tmp1", @"notiz\notiz"); Assert.Equal(0, Plan(p).Zahl(AbgleichKategorie.Verschoben));
    }

    [Fact(DisplayName = "T-0825d 2 Zurücknehmen: bringt Verschobenes an den alten Ort (mit alter Zeit); geänderte Dateien und belegte Orte bleiben unberührt; nur Erwachsene; manipulierte Liste und andere Ordner wirken nicht")]
    public void Zuruecknehmen()
    {
        foreach (var n in new[] { "a", "b", "c" }) { Beide($@"Alt\{n}.txt", "inhalt " + n); Zieh(_l, $@"Alt\{n}.txt", $@"Neu\{n}.txt"); }
        Directory.Delete(Path.Combine(_l, "Alt")); File.SetLastWriteTimeUtc(Path.Combine(_l, @"Neu\a.txt"), T0.AddDays(3));
        var p = Paar(AbgleichArt.Spiegeln); var plan = Plan(p); var e = Lauf(p, plan); Assert.Equal(3, e.Verschoben.Count);
        var datei = Path.Combine(_root, "um.json"); Abgleich.UmzuegeSpeichern(datei, Abgleich.Umzuege(plan, e, Jetzt)); var u = Abgleich.UmzuegeLaden(datei, p)!;
        Assert.Throws<UnauthorizedAccessException>(() => Abgleich.VerschiebenZuruecknehmen(Principal.ChildProfile, p, u, null));
        Schreibe(_r, @"Neu\b.txt", "seitdem geändert", T0.AddDays(5)); Schreibe(_r, @"Alt\c.txt", "belegt"); u.Liste.Add(new(true, @"..\..\weg.txt", @"Neu\b.txt", 1, T0, T0));
        var (zurueck, meld) = Abgleich.VerschiebenZuruecknehmen(Erw, p, u, null); Assert.Equal((1, 3), (zurueck, meld.Count));
        Assert.Equal([@"Alt\a.txt=inhalt a", @"Alt\c.txt=belegt", @"Neu\b.txt=seitdem geändert", @"Neu\c.txt=inhalt c"], Dateien(_r)); Assert.Equal(T0, File.GetLastWriteTimeUtc(Path.Combine(_r, @"Alt\a.txt")));
        p.Rechts = _korb.Ordner; Assert.Null(Abgleich.UmzuegeLaden(datei, p));
    }
}
