using System.Text;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;
using static Trendo.Core.Tests.T0813ZustimmungAbdeckung;

namespace Trendo.Core.Tests;

/// <summary>T-0815: die 30 Aktionen, die nach T-0814 OFFEN waren, haben jetzt je einen Ende-zu-Ende-Test (App: <c>T0815Einzelaktionen_Ui</c>).
/// Hier: der Wächter „keine Aktion bleibt OFFEN“ samt Mutationsprüfung, das engere Muster der Zustimmungs- und Vorfrage-Liste (<c>*</c> nur Kennungen)
/// samt Mutationstest und der Bestand <c>reports/T-0815/bestand.md</c> (mit <c>TRENDO_T0815_BESTAND=&lt;Datei&gt;</c>).</summary>
public class T0815Einzelaktionen(ITestOutputHelper log)
{
    /// <summary>Zeilen, die weder einen Ende-zu-Ende-Test nennen noch einen Status mit Grund (AUSNAHME/PERSON/NICHT ERREICHBAR) haben – „OFFEN“ zählt nie als erledigt.
    /// K1 (L1): „NICHT ERREICHBAR“ zählt für eine Aktion der Liste bzw. des Dateibaums nur mit ausführbarem Beleg – Namen „claude-…“, die die Brücke
    /// (<c>BridgeControlGuard</c>) immer ablehnt (Quelle geprüft in <see cref="Keine_Aktion_offen"/>); sonst braucht die Zeile einen Test, der „nicht erreichbar“ zeigt.</summary>
    internal static List<string> Offene(IEnumerable<Zeile> tabelle) =>
        [.. tabelle.Where(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal) || !IstTest(z.E2E) && !z.E2E.Contains(':') || z.E2E.Trim().Length == 0
            || z.Weg is "Liste" or "Dateibaum-Muster" && z.E2E.StartsWith("NICHT ERREICHBAR", StringComparison.Ordinal) && !GesperrterName(z.Muster)).Select(z => z.Muster)];

    /// <summary>K1 (L1): Namen, die die Brücke grundsätzlich ablehnt („Rechte von Claude ändert nur der Nutzer selbst“).</summary>
    internal static bool GesperrterName(string muster) => muster.StartsWith("claude-", StringComparison.Ordinal);

    static string RepoWurzel() { var d = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(d, "Trendo.sln"))) d = Path.GetDirectoryName(d)!; return d; }

    [Fact(DisplayName = "T-0815 Wächter: keine Aktion mit Plattenwirkung steht mehr als OFFEN in der Tabelle – jede hat einen Ende-zu-Ende-Test oder einen Status mit Grund")]
    public void Keine_Aktion_offen()
    {
        var offen = Offene(Tabelle);
        Assert.True(offen.Count == 0, "OFFEN bzw. ohne Grund: " + string.Join(", ", offen));
        Assert.Equal(123, Tabelle.Length); // T-0834: +3 (wc-seite-abmelden, prog-cmd-wc-abmelden, wc-abmelden), T-0833: +2 (img-delete, img-key-delete, T-0829f), T-0828b: +1 (fv-trash-yes), T-0825d: +1 (fs-um-yes), T-0823a: +1 (hs-plan-ja), T-0823b: +1 (mc-plan-ja), T-0821a: +4 (as-ja, as-s-*-zurueck, dc-ja, dc-plan-*-zurueck), T-0821b: +6 Systemknöpfe (bt-/ds-/fz-plan-ja, drei Importe), T-0821c: +4 (fs-run-yes, prog-cmd-sb-jetzt, sb-rueck-yes, sb-weg-yes), alle mit E2E-Test
        // jede Zeile „Liste“/„Dateibaum“ ist eine Aktion, die Claude auslösen kann – sie braucht einen echten Test (Status nur für Zustand/Werkzeug/Hinweis)
        var ohneTest = Tabelle.Where(z => z.Weg is "Liste" or "Dateibaum-Muster" && !IstTest(z.E2E) && !z.E2E.StartsWith("NICHT ERREICHBAR", StringComparison.Ordinal)).Select(z => z.Muster).ToList();
        Assert.True(ohneTest.Count == 0, "Liste/Dateibaum ohne Ende-zu-Ende-Test: " + string.Join(", ", ohneTest));
        // K1 (L1): der Beleg für „NICHT ERREICHBAR“ ist ausführbar – die Brücke lehnt „claude-…“ im Wächter jedes Klicks ab (Quelle), und jede so markierte Zeile hat einen solchen Namen
        var bruecke = File.ReadAllText(Path.Combine(RepoWurzel(), "src", "Trendo.App", "MainWindow.ClaudeBridge.cs"));
        // T-0825i: Seit T-0824m ist der Wächter synchron und lehnt über „Nein“ ab. Geprüft wird weiter: Die Ablehnung kommt als Allererstes, „Nein“ ist eine echte Absage, und „klicken“ ruft den Wächter vor dem Druck auf.
        var quelle = bruecke.Replace("\r\n", "\n");
        Assert.Matches(@"BridgeFrage BridgeControlGuard\([^)]*\)\s*\{\s*static BridgeFrage Nein\(string text\) => new\(McpResult\.Fail\(text\)\);\s*var name = c\.Name \?\? """";\s*if \(name\.StartsWith\(""claude-"", StringComparison\.Ordinal\)[^\n;]*\) return Nein\(", quelle);
        Assert.Matches(@"case ""feld_setzen"" or ""auswaehlen"" or ""klicken"" when [^\n]*\n[^\n]*\n\s*return BridgeControlGuard\(run, c, ", quelle);
        Assert.Matches(@"T\(""klicken"",[^\n]*\n\s*\{\n[^\n]*\n\s*if \(BridgeBestaetigt\(BridgeVorfrage\(run, ""klicken"", a\)\) is \{ \} refused\) return refused;", quelle);
        Assert.Matches(@"McpResult\? BridgeBestaetigt\(BridgeFrage f\) => f\.Nein \?\? ", quelle);
        Assert.All(Tabelle.Where(z => z.Weg is "Liste" or "Dateibaum-Muster" && z.E2E.StartsWith("NICHT ERREICHBAR", StringComparison.Ordinal)), z => Assert.True(GesperrterName(z.Muster), z.Muster));
    }

    [Fact(DisplayName = "T-0815 Wächter-Mutation: eine Zeile auf OFFEN oder Status ohne Grund gesetzt wird rot; ein Test, der die Kennung nur erwähnt, selbst drückt oder über eine Hilfsmethode ruft, zählt nicht")]
    public void Waechter_Mutation()
    {
        // Mutation 1: eine erledigte Zeile wieder OFFEN
        var m1 = Tabelle.Select(z => z.Muster == "fb-undo" ? z with { E2E = "OFFEN: zurückgedreht" } : z).ToList();
        Assert.Equal(["fb-undo"], Offene(m1));
        // Mutation 2: Status ohne Grund
        var m2 = Tabelle.Select(z => z.Muster == "ov-delete" ? z with { E2E = "AUSNAHME" } : z).ToList();
        Assert.Equal(["ov-delete"], Offene(m2));
        // Mutation 3: leerer Nachweis
        Assert.Equal(["nb-rename"], Offene(Tabelle.Select(z => z.Muster == "nb-rename" ? z with { E2E = " " } : z)));
        // Mutation 4 (K1, L1): „NICHT ERREICHBAR“ ohne ausführbaren Beleg – der Wächter selbst wird rot, nicht erst die Bestandszahlen
        Assert.Equal(["ov-delete"], Offene(Tabelle.Select(z => z.Muster == "ov-delete" ? z with { E2E = "NICHT ERREICHBAR: ohne Beleg" } : z)));
        Assert.Empty(Offene(Tabelle.Where(z => z.Muster == "claude-chat-del-yes"))); // Gegenprobe: gesperrter Name „claude-…“ bleibt erlaubt

        // Bedient: nur ein echter Aufruf über den Claude-Weg mit genau dieser Kennung zählt
        var undo = Tabelle.First(z => z.Muster == "fb-undo"); var q = Tabelle.First(z => z.Muster == "q-restore-*"); var area = Tabelle.First(z => z.Muster == "fb-area-paste");
        Assert.True(Bedient("""var a = await PlatteE2E.Nein(w, m, "fb-undo", "die letzte Dateiaktion zurücknehmen", home);""", undo));
        Assert.False(Bedient("""// fb-undo wird hier geprüft""" + "\n" + """Assert.Contains("fb-undo", karte);""", undo)); // nur erwähnt
        Assert.False(Bedient("""w.Find<Button>("fb-undo").Press(); Settle();""", undo)); // die Person drückt, nicht Claude
        Assert.False(Bedient("""var t = () => w.Find<Button>("fb-undo").Press(); t();""", undo)); // Lambda-Umgehung (Lehre T-0814): eigener Klick bleibt eigener Klick
        Assert.False(Bedient("""await PlatteE2E.Nein(w, m, "fb-undo-alt", "x", home);""", undo)); // andere Kennung
        Assert.True(Bedient("""await PlatteE2E.Ja(w, m, "q-restore-0", "x");""", q));
        Assert.False(Bedient("""await PlatteE2E.Ja(w, m, "q-restore-0.bak", "x");""", q)); // Platzhalter nur Kennung
        Assert.False(Bedient("""await NichtErreichbar(w, m, "fb-area-paste", home);""", area)); // Hilfsmethode mit Kennung: der Klick steht nicht im Test – deshalb rufen die Tests PlatteE2E.Klick selbst
        Assert.True(Bedient("""NichtErreichbar(PlatteE2E.Snap(home), await PlatteE2E.Klick(w, m, "fb-area-paste", ja: true), home);""", area));
    }

    /// <summary>Wie <c>ClaudeActions.Muster</c> bis T-0814 übersetzte: <c>*</c> → jedes Zeichen außer Leerraum.</summary>
    static bool AltesMuster(string muster, string name) =>
        Regex.IsMatch(name, "^" + Regex.Escape(muster).Replace(@"\*", @"[^\s]+", StringComparison.Ordinal) + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [Fact(DisplayName = "T-0815 Muster enger (Mutationstest): fremde Namen wie „tv-src-remove-1.ok“, „web-cms-loeschen-0/x“, Umlaut oder Kelvin-Zeichen passten vorher und durften die Karte sparen – jetzt passen sie nicht und fragen; echte Kennungen passen weiter")]
    public void Muster_nur_Kennungen()
    {
        var fremd = new (string Muster, string Name)[]
        {
            ("tv-src-remove-*", "tv-src-remove-1.ok"),
            ("web-cms-loeschen-*", "web-cms-loeschen-0/x"),
            ("web-seite-loeschen-*", "web-seite-loeschen-ü"),
            ("tv-src-remove-*", "tv-src-remove-K"), // Kelvin-Zeichen: wird ohne (?-i:…) zu „k“ gefaltet
            ("web-sprache-weg-*", "web-sprache-weg-0:1"),
        };
        foreach (var (muster, name) in fremd)
        {
            Assert.True(AltesMuster(muster, name), $"Voraussetzung: „{name}“ passte zur alten Regel");
            Assert.False(ClaudeActions.PasstMuster(muster, name), $"„{name}“ passt noch zu „{muster}“");
            // Laufzeitschutz: die Vorfrage-Markierung wird für den fremden Namen nicht anerkannt → die Brücke fragt mit Karte
            Assert.False(ClaudeActions.VorfrageErlaubt(name, zweiKlick: true), name);
        }
        // Plattenliste: ein fremder Name bekommt nicht mehr die Plattenwirkung eines echten Knopfs (Kennzeichen „.bak“, Pfadtrenner)
        Assert.True(AltesMuster("fb-mi-history-*", "fb-mi-history-1.bak"));
        Assert.False(ClaudeActions.PasstMuster("fb-mi-history-*", "fb-mi-history-1.bak"));
        Assert.False(ClaudeActions.PasstMuster("q-restore-*", "q-restore-0\\..\\x"));
        // Gegenprobe: echte Kennungen (Nummer, Kennung mit Bindestrich, Präfix) passen weiter – Liste und Vorfrage
        foreach (var (muster, name) in new[] { ("tv-src-remove-*", "tv-src-remove-0"), ("vb-del-*", "vb-del-stimme-erika"), ("*-tree-undo", "ce-tree-undo"), ("*-discard-*", "office-discard-tabelle-0"),
                     ("web-uebersetzung-weg-*", "web-uebersetzung-weg-0-0"), ("ms-menu-*-delete", "ms-menu-12-delete"), ("*-tree-undo-nuke-yes", "ca-tree-undo-nuke-yes"), ("fb-mi-history-*", "fb-mi-history-9") })
            Assert.True(ClaudeActions.PasstMuster(muster, name), $"{name} ~ {muster}");
        foreach (var n in new[] { "office-discard-tabelle-0", "web-uebersetzung-weg-0-0", "fb-mi-history-3", "ca-tree-conflict-both", "trendo-prog-purge-yes-0", "ms-menu-0-delete" })
            Assert.True(ClaudeActions.DiskEffect(n), n);
        Assert.True(ClaudeActions.VorfrageErlaubt("tv-src-remove-0", zweiKlick: true));
        // neue Vorfrage-Knöpfe (T-0815) – und der wirkende Knopf daneben bleibt immer mit Karte, obwohl er zum Muster passt
        Assert.True(ClaudeActions.VorfrageErlaubt("photo-dups-trash", zweiKlick: false));
        Assert.True(ClaudeActions.VorfrageErlaubt("trendo-prog-purge-0", zweiKlick: false));
        Assert.True(ClaudeActions.PasstMuster("trendo-prog-purge-*", "trendo-prog-purge-yes-0")); // Muster allein würde den wirkenden Knopf treffen …
        Assert.False(ClaudeActions.VorfrageErlaubt("trendo-prog-purge-yes-0", zweiKlick: false)); // … die Plattenregel verhindert es
        Assert.False(ClaudeActions.VorfrageErlaubt("photo-dups-yes", zweiKlick: false));
        Assert.False(ClaudeActions.VorfrageErlaubt("", zweiKlick: false));
    }

    [Fact(DisplayName = "T-0815 Bestand: Aktionen mit Ende-zu-Ende-Test vorher (bis T-0814) und jetzt; die Tabelle als Markdown (reports/T-0815/bestand.md)")]
    public void Bestand_T0815()
    {
        var vorher = Tabelle.Count(z => IstTest(z.E2E) && !Spaeter(z.E2E, "T0815"));
        var jetzt = Tabelle.Count(z => IstTest(z.E2E));
        var neu = Tabelle.Where(z => IstTest(z.E2E) && Spaeter(z.E2E, "T0815")).ToList();
        var unerreichbar = neu.Where(z => z.Art.Contains("für Claude nicht erreichbar", StringComparison.Ordinal)).Select(z => z.Muster).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# T-0815 Bestand: Aktionen mit Plattenwirkung, die Claude auslösen kann");
        sb.AppendLine();
        sb.AppendLine("Erzeugt aus `tests/Trendo.Core.Tests/T0813ZustimmungAbdeckungTests.cs` (Tabelle `T0813ZustimmungAbdeckung.Tabelle`) durch `T0815Einzelaktionen.Bestand_T0815`. Wächter: `T0815Einzelaktionen.Keine_Aktion_offen` (keine Zeile OFFEN), `T0813ZustimmungAbdeckung.E2E_Tests_existieren_und_bedienen_das_Element` (der genannte Test drückt genau diese Kennung über den Claude-Weg).");
        sb.AppendLine();
        sb.AppendLine($"- Aktionen gesamt: **{Tabelle.Length}**");
        sb.AppendLine($"- mit Ende-zu-Ende-Test vorher (bis T-0814): **{vorher}**");
        sb.AppendLine($"- mit Ende-zu-Ende-Test jetzt: **{jetzt}** – neu in T-0815: {neu.Count} ({string.Join(", ", neu.Select(z => z.Muster))})");
        sb.AppendLine($"- davon für Claude gar nicht erreichbar (Test weist nach: keine Karte, nichts geändert): {string.Join(", ", unerreichbar)}");
        sb.AppendLine($"- OFFEN: **{Tabelle.Count(z => z.E2E.StartsWith("OFFEN", StringComparison.Ordinal))}**; sonst mit Status und Grund: {Tabelle.Count(z => !IstTest(z.E2E))} ({string.Join(", ", Tabelle.Where(z => !IstTest(z.E2E)).Select(z => z.Muster))})");
        sb.AppendLine();
        sb.AppendLine("| Bereich | Aktion (Name) | Plattenwirkung | Weg | Zustimmung | E2E-Test | seit |");
        sb.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var z in Tabelle.OrderBy(z => z.Bereich, StringComparer.Ordinal))
            sb.AppendLine($"| {z.Bereich} | `{z.Muster}` | {z.Art} | {z.Weg} | {Zust(z)} | {(IstTest(z.E2E) ? "ja: `" + z.E2E + "`" : z.E2E)} | {(IstTest(z.E2E) ? Spaeter(z.E2E, "T0815") ? "T-0815" : "bis T-0814" : "–")} |");
        log.WriteLine(sb.ToString());
        if (Environment.GetEnvironmentVariable("TRENDO_T0815_BESTAND") is { Length: > 0 } ziel) File.WriteAllText(ziel, sb.ToString().Replace("\r\n", "\n"));
        Assert.Equal(65, vorher);
        Assert.Equal(53, neu.Count); // + 3 aus T-0834, + 2 aus T-0829f/T-0833, + 1 aus T-0828b, + 1 aus T-0825d, + 1 aus T-0823a, 30 aus T-0815 + 4 aus T-0821a + 6 aus T-0821b + 4 aus T-0821c + 1 aus T-0823b (Spaeter zählt alle Pakete ab T-0815)
        Assert.Equal(118, jetzt); // T-0834: +3 (Wondercraft-Abmelden mit E2E-Test), T-0833: +2 (img-delete, img-key-delete mit E2E-Test)
    }

    // ---------- Korrekturrunde K1 ----------

    /// <summary>K1 (L2): Wo Verwerfen-Knöpfe „…-discard-…“ entstehen (Datei der App → Kennungen, die ein Ende-zu-Ende-Test je Art mit Nein und Ja drückt).
    /// Alle angeschlossenen Programme (LinkSlot) bauen ihre Karte an derselben Stelle – dort steht der Editor stellvertretend.</summary>
    internal static readonly Dictionary<string, string[]> VerwerfenArten = new(StringComparer.Ordinal)
    {
        ["MainWindow.LinkSlots.cs"] = ["ed-discard-"],
        ["MainWindow.OfficeRecovery.cs"] = ["office-discard-tabelle-", "office-discard-text-"],
        ["MainWindow.ProgramLinks.cs"] = ["letter-discard-"],
        ["MainWindow.ProgramShell.cs"] = ["prog-discard-"],
        ["MainWindow.WebDesignLink.cs"] = ["wd-discard-"],
    };

    static readonly Regex VerwerfenErzeuger = new(@"""discard""|-discard-\{");

    /// <summary>K1 (L2): Lücken – eine Datei erzeugt Verwerfen-Knöpfe, ist aber nicht zugeordnet, oder eine Art wird in den Tests nicht mit Nein und Ja über den Claude-Weg gedrückt.</summary>
    internal static List<string> VerwerfenLuecken(IEnumerable<(string Datei, string Text)> app, string tests)
    {
        var l = new List<string>();
        var erzeuger = app.Where(f => VerwerfenErzeuger.IsMatch(f.Text)).Select(f => f.Datei).ToHashSet(StringComparer.Ordinal);
        foreach (var d in erzeuger.Where(d => !VerwerfenArten.ContainsKey(d))) l.Add(d + ": erzeugt Verwerfen-Knöpfe, aber keine Art ist zugeordnet");
        foreach (var (d, ids) in VerwerfenArten)
        {
            if (!erzeuger.Contains(d)) l.Add(d + ": erzeugt keine Verwerfen-Knöpfe mehr (Zuordnung prüfen)");
            foreach (var id in ids)
                foreach (var schritt in new[] { "Nein", "Ja" })
                    if (!Regex.IsMatch(tests, schritt + @"\(w2?, m2?, """ + Regex.Escape(id) + @"\d+""")) l.Add($"{id}…: kein {schritt} über den Claude-Weg");
        }
        return l;
    }

    static string AppTests() => File.ReadAllText(Path.Combine(RepoWurzel(), "tests", "Trendo.App.Tests", "T0815EinzelaktionenUiTests.cs"));
    static List<(string, string)> AppQuellen() => [.. Directory.GetFiles(Path.Combine(RepoWurzel(), "src", "Trendo.App"), "*.cs").Select(f => (Path.GetFileName(f), File.ReadAllText(f)))];

    [Fact(DisplayName = "T-0815 K1 Wächter: jede Art von „Verwerfen“ (Brief, Programm-Hülle, Web Design, angeschlossene Programme, Office) hat einen eigenen Ende-zu-Ende-Test mit Nein und Ja – datengetrieben aus dem App-Quelltext, mit Mutationsprüfung")]
    public void Verwerfen_je_Art_belegt()
    {
        var app = AppQuellen(); var tests = AppTests();
        var luecken = VerwerfenLuecken(app, tests);
        Assert.True(luecken.Count == 0, string.Join("\n", luecken));
        // Mutation: ein Test fehlt → rot; eine neue Stelle mit Verwerfen-Knöpfen → rot
        Assert.Contains(VerwerfenLuecken(app, tests.Replace("\"letter-discard-0\"", "\"letter-restore-0\"", StringComparison.Ordinal)), x => x.StartsWith("letter-discard-", StringComparison.Ordinal));
        Assert.Contains(VerwerfenLuecken([.. app, ("MainWindow.Neu.cs", "var b = new Button { Name = $\"neu-discard-{k}\" };")], tests), x => x.StartsWith("MainWindow.Neu.cs", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "T-0815 K1 (L4): Karte „Fotos ordnen“ liest nur die Beispiele – Anzahl und Datumsordner wie im vollen Plan, aber ohne jedes Foto zu öffnen (gemessen)")]
    public void Fotos_ordnen_Karte_ohne_vollen_Plan()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0815-fotos-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        try
        {
            for (var i = 0; i < 1500; i++) { var f = Path.Combine(dir, $"bild{i:0000}.jpg"); File.WriteAllBytes(f, [0xFF, 0xD8, 0xFF, 0xD9]); File.SetLastWriteTime(f, new DateTime(2024, 1 + i % 12, 5)); }
            var sw = System.Diagnostics.Stopwatch.StartNew(); var plan = Trendo.Core.Sys.PhotoSorter.Plan(dir); var tPlan = sw.Elapsed;
            sw.Restart(); var fotos = Trendo.Core.Sys.PhotoSorter.Fotos(dir); var ziele = fotos.Take(3).Select(f => Trendo.Core.Sys.PhotoSorter.Zielordner(dir, f)).ToList(); var tKarte = sw.Elapsed;
            Assert.Equal(plan.Count, fotos.Count);
            Assert.Equal(plan.Take(3).Select(m => m.From), fotos.Take(3));
            Assert.Equal(plan.Take(3).Select(m => Path.GetDirectoryName(m.To)), ziele);
            log.WriteLine($"1500 Fotos: voller Plan {tPlan.TotalMilliseconds:0} ms, Karte {tKarte.TotalMilliseconds:0} ms");
            Assert.True(tKarte < tPlan, $"Karte {tKarte.TotalMilliseconds} ms, Plan {tPlan.TotalMilliseconds} ms");
        }
        finally { Directory.Delete(dir, true); }
    }
}
