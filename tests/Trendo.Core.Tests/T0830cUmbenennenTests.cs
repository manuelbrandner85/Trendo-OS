using Trendo.Core.Buero;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0830c: Umbenennen, Ordnen und Zurücksetzen gehen ganz oder gar nicht, auch bei gesperrten Dateien und nach einem Absturz mittendrin.</summary>
public sealed class T0830cUmbenennenTests : IDisposable
{
    readonly string _dir = Path.Combine(Path.GetTempPath(), "trendo-t0830c-" + Guid.NewGuid().ToString("N")[..10]); readonly AuditLog _audit;
    public T0830cUmbenennenTests() { Directory.CreateDirectory(_dir); _audit = new AuditLog(Path.Combine(_dir, "daten", "audit.jsonl")); }
    public void Dispose() { Umbenennung.VorSchritt = null; Directory.Delete(_dir, true); }
    string P(params string[] rel) => Path.Combine([_dir, .. rel]);
    void Datei(params string[] rel) { var f = P(rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, string.Join("/", rel)); }
    /// <summary>Was liegt wo? Der Inhalt jeder Datei ist ihr erster Name.</summary>
    string Bild(string ordner) => string.Join("\n", Directory.GetFiles(P(ordner), "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(P(ordner), f) + " = " + File.ReadAllText(f)).Order(StringComparer.Ordinal));
    static FileStream Sperre(string f) => File.Open(f, FileMode.Open, FileAccess.Read, FileShare.Read);
    static IOException Scheitert(Action a) { var e = Assert.Throws<IOException>(a); Assert.True(FriendlyError.IsOwnMessage(e.Message), e.Message); Assert.Equal(e.Message, FriendlyError.Say(e)); return e; }

    [Theory(DisplayName = "T-0830c (1) Gesperrtes Foto oder gesperrte .xmp: nichts ist umbenannt, deutsche Meldung, kein Zwischenname bleibt; nach dem Freigeben geht es. Ebenso beim Rückgängigmachen")]
    [InlineData("a.jpg")]
    [InlineData("b.jpg.xmp")]
    [InlineData("c.xmp")]
    public void Gesperrt(string gesperrt)
    {
        foreach (var f in new[] { "a.jpg", "a.jpg.xmp", "b.jpg", "b.jpg.xmp", "c.jpg", "c.xmp" }) Datei("f", f);
        var vorher = Bild("f"); List<Move> Plan() => Renamer.Plan(Directory.GetFiles(P("f"), "*.jpg"), "Urlaub_{name}");
        using (Sperre(P("f", gesperrt))) Assert.Contains(gesperrt, Scheitert(() => Renamer.Apply(Principal.LocalOwner, _audit, Plan(), P("undo"))).Message);
        Assert.Equal(vorher, Bild("f")); Assert.Empty(Directory.GetFiles(P("undo")));
        var undo = Renamer.Apply(Principal.LocalOwner, _audit, Plan(), P("undo")); var nachher = Bild("f"); Assert.Contains("Urlaub_" + gesperrt, nachher);
        using (Sperre(P("f", "Urlaub_" + gesperrt))) Assert.Contains("zurückgesetzt", Scheitert(() => Renamer.Undo(Principal.LocalOwner, _audit, undo)).Message);
        Assert.Equal(nachher, Bild("f")); Assert.Equal([undo], Directory.GetFiles(P("undo")));
        Renamer.Undo(Principal.LocalOwner, _audit, undo); Assert.Equal(vorher, Bild("f")); Assert.Empty(Directory.GetFiles(P("undo")));
    }

    [Fact(DisplayName = "T-0830c (1) Downloads sortieren: ist eine Datei offen oder lässt sich ein Zielordner nicht anlegen, bleibt alles liegen, auch neue leere Ordner verschwinden")]
    public void Downloads()
    {
        foreach (var f in new[] { "brief.pdf", "bild.png", "bild.png.xmp", "setup.exe", "lied.mp3" }) Datei("dl", f);
        var vorher = Bild("dl"); var plan = Web.SortPlan(P("dl"));
        foreach (var m in plan)
        {
            using (Sperre(m.From)) Scheitert(() => Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo")));
            Assert.Equal(vorher, Bild("dl")); Assert.Empty(Directory.GetDirectories(P("dl")));
            var ordner = Path.GetDirectoryName(m.To)!; File.WriteAllText(ordner, "im Weg"); // eine Datei heißt schon wie der Ordner
            Scheitert(() => Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo"))); File.Delete(ordner);
            Assert.Equal(vorher, Bild("dl")); Assert.Empty(Directory.GetDirectories(P("dl"))); Assert.Empty(Directory.GetFiles(P("undo")));
        }
        var undo = Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo")); Assert.Empty(Directory.GetFiles(P("dl"))); Renamer.Undo(Principal.LocalOwner, _audit, undo); Assert.Equal(vorher, Bild("dl"));
    }

    sealed class Absturz : Exception;

    [Fact(DisplayName = "T-0830c (1) Absturz vor jedem einzelnen Schritt, vorwärts und rückwärts, auch mit Tausch: beim nächsten Start liegt alles wieder am alten Platz")]
    public void Absturz_mittendrin()
    {
        foreach (var f in new[] { "x.jpg", "x.jpg.xmp", "y.jpg", "y.jpg.xmp", "z.jpg", "z.xmp" }) Datei("f", f);
        List<Move> plan = [new(P("f", "x.jpg"), P("f", "y.jpg")), new(P("f", "y.jpg"), P("f", "x.jpg")), new(P("f", "z.jpg"), P("f", "neu", "Z.jpg"))]; var vorher = Bild("f"); int schritte;
        for (schritte = 0; ; schritte++)
        {
            var n = schritte; Umbenennung.VorSchritt = (_, _) => { if (n-- == 0) throw new Absturz(); };
            string? undo = null; try { undo = Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo")); } catch (Absturz) { }
            Umbenennung.VorSchritt = null; if (undo is not null) break;
            Assert.Equal(Math.Min(schritte, 6), Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo"))); // in der zweiten Hälfte sind alle sechs unterwegs
            Assert.Equal(vorher, Bild("f")); Assert.Empty(Directory.GetFiles(P("undo")));
        }
        Assert.Equal(12, schritte); var nachher = Bild("f"); Assert.Contains("x.jpg = f/y.jpg", nachher); var merk = Directory.GetFiles(P("undo")).Single();
        for (schritte = 0; ; schritte++)
        {
            var n = schritte; Umbenennung.VorSchritt = (_, _) => { if (n-- == 0) throw new Absturz(); };
            var fertig = false; try { Renamer.Undo(Principal.LocalOwner, _audit, merk); fertig = true; } catch (Absturz) { }
            Umbenennung.VorSchritt = null; if (fertig) break;
            Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo")); Assert.Equal(nachher, Bild("f")); Assert.Equal([merk], Directory.GetFiles(P("undo")));
        }
        Assert.Equal(12, schritte); Assert.Equal(vorher, Bild("f")); Assert.Empty(Directory.GetFiles(P("undo")));
    }

    [Fact(DisplayName = "T-0830c (1) Während ein zweites Fenster noch umbenennt, räumt niemand dazwischen; ein abgeschnittenes Protokoll stört nicht; bleibt beim Zurückrollen eine Datei gesperrt, kommt sie beim nächsten Mal zurück")]
    public void Laeuft_noch_und_rest()
    {
        Datei("f", "a.jpg"); Datei("f", "b.jpg"); var vorher = Bild("f"); List<Move> plan = Renamer.Plan(Directory.GetFiles(P("f")), "n_{name}");
        FileStream? sperre = null; var n = 0;
        Umbenennung.VorSchritt = (von, _) =>
        {
            if (++n == 2) Assert.Equal(0, Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo")));
            if (n == 4) { sperre = Sperre(P("f", "n_a.jpg")); throw new IOException("The disk failed."); } // die erste ist schon am Ziel und wird dort sofort geöffnet
        };
        var e = Scheitert(() => Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo"))); Umbenennung.VorSchritt = null;
        Assert.Contains("n_a.jpg", e.Message); Assert.Contains("nächsten Start", e.Message); Assert.Equal("b.jpg = f/b.jpg\nn_a.jpg = f/a.jpg", Bild("f"));
        sperre!.Dispose(); File.WriteAllText(P("undo", "halb.umbenennung"), "{\"Zurueck\":fal"); Assert.Equal(1, Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo"))); Assert.Equal(vorher, Bild("f")); Assert.Empty(Directory.GetFiles(P("undo")));
    }

    [Theory(DisplayName = "T-0830d Namenskette a→b→c→d: bleibt beim Zurückrollen eine Datei gesperrt oder stürzt Trendo dabei ab, behält auch nach mehrmaligem Aufräumen jede Datei ihren Namen")]
    [InlineData("b.jpg")] [InlineData("c.jpg")] [InlineData("d.jpg")]
    public void Kette_mit_Rest(string gesperrt)
    {
        foreach (var abbruch in Enumerable.Range(0, 9))
        {
            var o = gesperrt[0] + "k" + abbruch; foreach (var f in new[] { "a.jpg", "b.jpg", "c.jpg" }) Datei(o, f); var vorher = Bild(o); FileStream? sperre = null; var n = 0;
            List<Move> plan = [new(P(o, "a.jpg"), P(o, "b.jpg")), new(P(o, "b.jpg"), P(o, "c.jpg")), new(P(o, "c.jpg"), P(o, "d.jpg")), new(P(o, "a.jpg"), P(o, "b.jpg"))]; plan.RemoveAt(3); Datei(o, "e.jpg"); plan.Add(new(P(o, "e.jpg"), P(o, "f.jpg"))); vorher = Bild(o);
            Umbenennung.VorSchritt = (_, _) => { if (++n == 8) { sperre = Sperre(P(o, gesperrt)); throw new IOException("The disk failed."); } }; // drei sind am Ziel
            Scheitert(() => Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo", o)));
            for (var i = 0; i < 2; i++) { Umbenennung.VorSchritt = null; Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo", o)); } // noch gesperrt: es darf nichts verrutschen
            sperre!.Dispose(); var rest = abbruch; Umbenennung.VorSchritt = (_, _) => { if (rest-- == 0) throw new Absturz(); };
            try { Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo", o)); } catch (Absturz) { }
            Umbenennung.VorSchritt = null; Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo", o)); Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo", o));
            Assert.Equal(vorher, Bild(o)); Assert.Empty(Directory.GetFiles(P("undo", o)));
        }
    }

    [Fact(DisplayName = "T-0830c (1) Zufall: 120 Pläne (umbenennen, tauschen, in Ordner) mit zufälligen Sperren und Abstürzen vorwärts und rückwärts; nie geht etwas verloren, nie bleibt ein Zwischenname")]
    public void Zufall()
    {
        var r = new Random(830);
        for (var lauf = 0; lauf < 120; lauf++)
        {
            var o = "z" + lauf; var namen = Enumerable.Range(0, r.Next(2, 7)).Select(i => $"b{i}.jpg").ToList();
            foreach (var f in namen) { Datei(o, f); if (r.Next(2) == 0) Datei(o, f + ".xmp"); if (r.Next(3) == 0) Datei(o, Path.ChangeExtension(f, ".xmp")); }
            var ziele = r.Next(2) == 0 ? namen.OrderBy(_ => r.Next()).ToList() : namen.Select((f, i) => r.Next(2) == 0 ? $"neu{i}.jpg" : Path.Combine("o" + r.Next(2), f)).ToList();
            List<Move> plan = [.. namen.Select((f, i) => new Move(P(o, f), P(o, ziele[i])))]; if (plan.All(m => m.From == m.To)) continue;
            var vorher = Bild(o); string? undo = null;
            Stoeren(() => undo = Renamer.Apply(Principal.LocalOwner, _audit, plan, P("undo", o)), () => vorher); var nachher = Bild(o); Assert.DoesNotContain(".trendo-", nachher);
            Assert.Equal(vorher.Split('\n').Select(z => z.Split(" = ")[1]).Order(), nachher.Split('\n').Select(z => z.Split(" = ")[1]).Order());
            Stoeren(() => Renamer.Undo(Principal.LocalOwner, _audit, undo!), () => nachher); Assert.Equal(vorher, Bild(o)); Assert.Empty(Directory.GetFiles(P("undo", o)));

            void Stoeren(Action tun, Func<string> soll)
            {
                for (var versuch = 0; versuch < 3; versuch++)
                {
                    var alle = Directory.GetFiles(P(o), "*", SearchOption.AllDirectories); var opfer = alle[r.Next(alle.Length)]; var n = r.Next(1, 2 * alle.Length + 1);
                    if (r.Next(2) == 0) Umbenennung.VorSchritt = (_, _) => { if (--n == 0) throw new Absturz(); };
                    try { using (versuch == 1 ? null : Sperre(opfer)) tun(); Umbenennung.VorSchritt = null; return; } // dieses Opfer gehörte nicht zum Plan
                    catch (Exception e) when (e is IOException or Absturz) { Umbenennung.VorSchritt = null; Renamer.Aufraeumen(Principal.LocalOwner, _audit, P("undo", o)); Assert.Equal(soll(), Bild(o)); }
                }
                tun();
            }
        }
    }
}
