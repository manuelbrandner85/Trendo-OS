using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia.Headless.XUnit;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Xunit;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Korrekturrunde 1 (S1) / 2 (M-a, M-b): datengetriebener Wächter über ALLE registrierten Exporte – die vorhergesagten Zieldateien
/// (<see cref="ProgramExport.Targets"/>) sind genau die Dateien, die der Export ändert. Wirkung heißt: neu angelegt, geändert ODER gelöscht – im Zielordner
/// und außerhalb (Testwurzel = Trendo-Datenordner). Ausnahmen nur für Trendos eigene Ablage-/Zwischenordner (<see cref="Eigene"/>, je mit Grund).
/// Beim zweiten Lauf liegen die Ziele schon da und daneben „Köder“ mit naheliegenden Namen (Titel.typ, Titel.json, …): wird ein Köder geändert oder gelöscht,
/// ist der Wächter rot (Zwischendateien neben dem Ziel überschreiben/löschen sonst still Dateien der Person).
/// Grenze: er sieht nur die Testwurzel (Datenordner + Zielordner), nicht %TEMP% und nicht den Rest der Platte.</summary>
[Collection("Claude")]
public class T0813ExportZiele_Ui
{
    /// <summary>T-0814 (Rest c aus T-0813): Pfade ohne Groß-/Kleinschreibung nur, wo das Dateisystem sie gleich behandelt (Windows, macOS-Standard);
    /// unter Linux zählen „Ziel.pdf“ und „ziel.pdf“ als zwei Dateien – sonst übersähe der Wächter dort eine Wirkung.</summary>
    internal static readonly bool PfadOhneGross = OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();
    internal static readonly StringComparer Pfad = PfadOhneGross ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
    internal static readonly StringComparison PfadVgl = PfadOhneGross ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Stand eines Ordners: Datei → SHA-256.</summary>
    static Dictionary<string, string> Stand(string dir) => Directory.Exists(dir)
        ? Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).ToDictionary(f => f, f => { using var s = File.OpenRead(f); return Convert.ToHexString(SHA256.HashData(s)); }, Pfad)
        : new(Pfad);

    /// <summary>Alles, was sich zwischen zwei Ständen geändert hat: neu, geändert oder gelöscht.</summary>
    internal static HashSet<string> Wirkung(Dictionary<string, string> vor, Dictionary<string, string> nach) =>
        new(nach.Where(kv => !vor.TryGetValue(kv.Key, out var h) || h != kv.Value).Select(kv => kv.Key).Concat(vor.Keys.Where(k => !nach.ContainsKey(k))), Pfad);

    /// <summary>Trendos eigene Ablage-/Zwischenordner im Datenordner (relativ zur Testwurzel), die ein Export nebenbei ändern darf – je mit Grund.</summary>
    internal static readonly Dictionary<string, string> Eigene = new(Pfad)
    {
        ["audit"] = "Protokoll „Was ist passiert“: Exporte mit Wirkung tragen sich dort ein (nur anhängen)",
        [Path.Combine("cache", "moebel")] = "Trendos Zwischenspeicher für Möbelmodelle (Grundriss-3D), wird von Trendo angelegt und gelesen",
        [Path.Combine("Projekte", "PDF-Werkstatt", "Ergebnisse")] = "die PDF-Werkstatt legt jedes Ergebnis zuerst mit freiem Namen („… (2)“) in ihren eigenen Ergebnisordner und kopiert es dann ins Ziel – nie überschreibend",
    };

    /// <summary>Köder: naheliegende Nachbarnamen des Ziels, die eine Person dort haben könnte (Zwischendateien, Begleitdateien, Sicherungen).</summary>
    internal static IEnumerable<string> Koeder(string file)
    {
        string[] ext = [".typ", ".json", ".plan.json", ".info.json", ".srt", ".vtt", ".mtl", ".tmp", ".txt", ".bak", ".md", ".csv", ".html", ".png", ".pdf", ".wav", ".zip"];
        foreach (var e in ext) { yield return Path.ChangeExtension(file, e); yield return file + e; }
    }

    /// <summary>T-0825d: steht der Zwischenordner des Exports im Inhalt (Text in UTF-8 oder UTF-16, auch in ZIP-Dateien)?</summary>
    static bool NenntZwischenordner(byte[] b, int tiefe)
    {
        if (b.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(ExportAblage.Vorsilbe)) >= 0 || b.AsSpan().IndexOf(System.Text.Encoding.Unicode.GetBytes(ExportAblage.Vorsilbe)) >= 0) return true;
        if (tiefe > 2 || b.Length < 4 || b[0] != 'P' || b[1] != 'K' || b[2] != 3) return false;
        using var z = new System.IO.Compression.ZipArchive(new MemoryStream(b));
        return z.Entries.Any(e => { using var s = e.Open(); using var m = new MemoryStream(); s.CopyTo(m); return NenntZwischenordner(m.ToArray(), tiefe + 1); });
    }

    internal static string Png(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+M8AAQUBAScY42YAAAAASUVORK5CYII="));
        return path;
    }

    static string Pdf(string path, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using var d = new PdfSharp.Pdf.PdfDocument(); var p = d.AddPage();
        using (var g = PdfSharp.Drawing.XGraphics.FromPdfPage(p)) g.DrawString(text, new PdfSharp.Drawing.XFont("Arial", 12), PdfSharp.Drawing.XBrushes.Black, 50, 50);
        d.Save(path); return path;
    }

    /// <summary>Vorbereitung für Exporte, die einen Zustand außerhalb der Vorlage brauchen (Bild, Video, Gäste, Übungen, Modell, PDFs) – im Testordner.</summary>
    static Dictionary<string, Action<MainWindow, ProgramDocument, string>> Vorbereitung() => new()
    {
        ["bild-ki-programm/png"] = BildKi, ["bild-ki-programm/zip"] = BildKi,
        ["video-ki-programm/mp4"] = (_, d, root) =>
        {
            var v = Path.Combine(root, "ki-videos", "test-video.mp4"); Directory.CreateDirectory(Path.GetDirectoryName(v)!);
            File.WriteAllText(v, "MP4"); File.WriteAllText(v + ".json", "{\"herkunft\":\"test\"}");
            d.Data["videos"] = new JsonArray((JsonNode)v);
        },
        ["karten-programm/serie"] = (w, d, _) => w.CardAddGuests(d, "Erika Muster\nMax Beispiel"), ["karten-programm/umschlaege"] = (w, d, _) => w.CardAddGuests(d, "Erika Muster\nMax Beispiel"), // T-0829a
        ["nachhilfe-programm/csv"] = (_, d, _) => d.Data["eigene"] = new JsonArray(new JsonObject { ["thema"] = "Mathe", ["frage"] = "2 + 2?", ["antworten"] = new JsonArray((JsonNode)"4"), ["art"] = "text" }),
        ["pdf-werkstatt-programm/pdf"] = PdfWerkstatt, ["pdf-werkstatt-programm/vergleich"] = PdfWerkstatt,
        ["pod-programm/png"] = (w, d, _) => w.PodAdd(d, "rect"),
        ["modelle-vergleichen-programm/rang-csv"] = (_, d, _) => d.Data["rounds"] = JsonNode.Parse("""[{"q":"F?","revealed":true,"answers":[{"source":"A · a","text":"eins","sec":1,"ok":true},{"source":"B · b","text":"zwei","sec":1,"ok":true}],"order":[0,1],"stars":[0,0],"vote":0}]"""),
        ["ki-trainieren-programm/pred"] = (_, d, _) => d.Data["batch"] = "text;kategorie;sicherheit\nRechnung über 20 Euro;Geld;0,9",
        ["ki-trainieren-programm/json"] = (_, d, _) => d.Data["model"] = TextClassifier.Train([new("Rechnung über 20 Euro", "Geld"), new("Treffen am Montag", "Termin")]).ToJson(),
        // T-0820i: Produktfotos exportieren den verarbeiteten Stapel – ohne Foto im Stapel gibt es nichts zu speichern
        ["produktfoto-programm/png"] = Produktfoto, ["produktfoto-programm/jpg"] = Produktfoto,
        // T-0820k (W5): ohne Berater- und Mandantennummer gibt es keinen DATEV-Stapel – eingetragen wie von der Person rechts unter „DATEV“
        ["spesen-programm/datev"] = (w, d, _) => { w.SpEinstellung(d, "berater", "1001"); w.SpEinstellung(d, "mandant", "1"); },
        // T-0821i: Die Vorschau des Abgleichs gibt es erst nach „Vergleichen“ – zwei Ordner im Testordner, Vergleich im Hintergrund abwarten (ändert nichts auf der Platte)
        ["abgleich-programm/vorschau"] = (w, d, root) =>
        {
            var l = Path.Combine(root, "abgleich-links-" + Guid.NewGuid().ToString("N")[..6]); var r = Path.Combine(root, "abgleich-rechts-" + Guid.NewGuid().ToString("N")[..6]);
            Directory.CreateDirectory(l); Directory.CreateDirectory(r); File.WriteAllText(Path.Combine(l, "nur links.txt"), "links");
            var korb = MainWindow.PapierkorbOverride; // der Vergleich braucht im Testmodus einen Papierkorb-Ersatz (nur für den Plan, gelöscht wird nichts)
            MainWindow.PapierkorbOverride = new Trendo.Core.Sys.Sichern.OrdnerPapierkorb(Path.Combine(root, "abgleich-korb"));
            try
            {
                w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r); w.FsVergleichen(d);
                var bis = Stopwatch.StartNew();
                while (!(w.FsLauf is { IsCompleted: true } && w.FsPlan(d) is not null) && bis.ElapsedMilliseconds < 30000) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
            }
            finally { MainWindow.PapierkorbOverride = korb; }
            Assert.NotNull(w.FsPlan(d));
        },
        // T-0821b: „Scan als PDF“ braucht mindestens eine Seite – ein Bild als Seite übernehmen wie mit „Bild als Seite …“ (Kopie in den Ordner „Scans“)
        ["druckscan-programm/pdf"] = (w, d, root) =>
        {
            var f = Path.Combine(root, "fotos", Guid.NewGuid().ToString("N")[..8] + " Seite.png"); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
            File.WriteAllBytes(f, Trendo.Core.Kreativ.PngCodec.Encode(Trendo.Core.Office.DocScan.TestPhoto(600, 450, [(130, 45), (465, 75), (505, 410), (85, 380)])));
            w.DsBilderHinzu(d, [f]);
        },
        // T-0825a: Der Wächter legt Dokumente ohne ProgramNew an, sie gelten als fremd. Freigabe wie von der Person mit „Projekt vertrauen“
        ["addon-programm/paket"] = Vertrauen, ["addon-programm/vsix"] = Vertrauen, ["addon-programm/quelle"] = Vertrauen, ["addon-programm/liesmich"] = Vertrauen, ["desktopapp-programm/projekt"] = Vertrauen, ["desktopapp-programm/liesmich"] = Vertrauen,
    };

    static void Vertrauen(MainWindow w, ProgramDocument d, string root) => MainWindow.Programs.Values.Single(p => p.Studio == d.Studio).Ribbon.SelectMany(g => g.Cmds).Single(c => c.Label == "Projekt vertrauen").Run(d);

    /// <summary>Ein echtes Produktfoto (einfarbiger Hintergrund, rotes Produkt) im Testordner in den Stapel legen.</summary>
    static void Produktfoto(MainWindow w, ProgramDocument d, string root)
    {
        var f = Path.Combine(root, "fotos", Guid.NewGuid().ToString("N")[..8] + " Tasse.png"); Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        using (var bmp = new SkiaSharp.SKBitmap(240, 160))
        {
            using (var cv = new SkiaSharp.SKCanvas(bmp))
            {
                cv.Clear(new SkiaSharp.SKColor(236, 235, 230));
                using var p = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(176, 38, 46), IsAntialias = true };
                cv.DrawRect(90, 40, 60, 90, p);
            }
            using var img = SkiaSharp.SKImage.FromBitmap(bmp); using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
            File.WriteAllBytes(f, data.ToArray());
        }
        Assert.Equal(1, w.PhotoAdd(d, [f]));
    }

    internal static void BildKi(MainWindow w, ProgramDocument d, string root)
    {
        var dir = Guid.NewGuid().ToString("N"); d.Data["dir"] = dir;
        var png = Png(Path.Combine(root, "ki-bilder", dir, "bild-1.png")); File.WriteAllText(png + ".json", "{\"herkunft\":\"test\"}");
        d.Data["images"] = new JsonArray((JsonNode)png);
    }

    static void PdfWerkstatt(MainWindow w, ProgramDocument d, string root)
    {
        var a = Pdf(Path.Combine(root, "quellen", Guid.NewGuid().ToString("N")[..8] + "-a.pdf"), "Seite A");
        var b = Pdf(Path.Combine(root, "quellen", Guid.NewGuid().ToString("N")[..8] + "-b.pdf"), "Seite B");
        w.PwAddFiles(d, [a, b]);
    }

    /// <summary>Von Hand durchgesehen, weil der Export im Test nicht laufen kann (echtes Werkzeug oder Zustand aus einem anderen Ablauf) – je ein Satz.</summary>
    internal static readonly Dictionary<string, string> VonHand = new()
    {
        ["bilder-erkennen-programm/md"] = "Bericht aus geöffnetem Bild bzw. geprüftem Ordner (Zustand des Fensters, nicht des Dokuments); schreibt nur die Zieldatei.",
        ["bilder-erkennen-programm/csv"] = "wie md – nur die Zieldatei.",
        ["code-ki-programm/patch"] = "braucht einen geöffneten Projektordner; schreibt nur die Patch-Datei.",
        ["ki-trainieren-programm/md"] = "braucht eine Auswertung mit Prüfanteil (Trainingslauf); schreibt nur die Zieldatei.",
        ["podcast-programm/rss"] = "braucht eine Aufnahme auf diesem Rechner; schreibt nur den Feed, die Aufnahme bleibt, wo sie ist.",
        ["ton/mp3"] = "echtes FFmpeg (Prozess); die WAV-Zwischendatei liegt in Trendos eigenem Ton-Zwischenordner, FFmpeg schreibt nur das Ziel.",
        ["ton/flac"] = "wie mp3.",
        ["ton/ogg"] = "wie mp3.",
        ["datensicherung-programm/inhalt"] = "braucht einen geöffneten Stand (Sicherung erst laufen lassen, dann öffnen – Zustand des Fensters, nicht des Dokuments); schreibt nur die Zieldatei (RzAtomic), der Stand wird nur gelesen. Mit echten Dateien geprüft in T0821cSichern_Ui.Sicherung_click_to_files (T-0821c).",
        ["material-programm/bild"] = "braucht ein zuvor gerechnetes Blender-Bild (Zustand des Fensters); schreibt nur die Zieldatei (RzAtomic). Mit Ersatz geprüft in T0824bDreiD_Ui (T-0824b).",
        ["figuren-programm/bild"] = "wie material-programm/bild (T-0824b).",
        ["rundgang-programm/bild"] = "wie material-programm/bild (T-0824b).", ["rundgang-programm/video"] = "Video entsteht vorher über „Vorschau-Video“ oder Blender, Export kopiert es (T-0824b, Rundgang_video).",
        ["kommandozeile-programm/fertig"] = "baut mit dem echten .NET SDK oder Rust; schreibt nur die Zieldatei (RzAtomic). Mit echtem Bau geprüft in T0825aKonsole_Ui.Dateien (T-0825a). Läuft automatisch, zweimal und auch mit Claude: T0825iEntwickeln_Ui.Zweimal.",
        ["spielserver-programm/liste"] = "braucht einen laufenden Server; schreibt nur die Zieldatei. Läuft automatisch mit echtem Server, zweimal, nur für die Person: T0825iEntwickeln_Ui.Zweimal.",
        ["spielserver-programm/bericht"] = "braucht einen Lasttest; schreibt nur die Zieldatei. Läuft automatisch mit echtem Server, zweimal und auch mit Claude: T0825iEntwickeln_Ui.Zweimal.",
        ["desktopapp-programm/programm"] = "baut mit dem echten .NET SDK; schreibt nur die Zieldatei (RzAtomic). Mit echtem Bau geprüft in T0825aDesktop_Ui (T-0825a). Läuft automatisch, zweimal und auch mit Claude: T0825iEntwickeln_Ui.Zweimal.",
        ["installer-programm/setup"] = "braucht einen Programmordner und das echte Setup-Werkzeug; schreibt nur die Zieldatei (RzAtomic). Mit echtem Bau geprüft in T0825aInstaller_Ui (T-0825a). Läuft automatisch, zweimal und auch mit Claude: T0825iEntwickeln_Ui.Zweimal.",
        ["installer-programm/portabel"] = "wie installer-programm/setup.", ["installer-programm/inno"] = "wie installer-programm/setup.", ["installer-programm/update"] = "wie installer-programm/setup.", ["installer-programm/summen"] = "wie installer-programm/setup.",
        ["ereignisse-programm/evtx"] = "nur von den Protokollen dieses PCs (Ereignis-Schnittstelle von Windows) – im Wächter ohne Ersatz nicht ausführbar; schreibt nur die Zieldatei (RzAtomic). Mit Ersatz geprüft in T0821aAufraeumen_Ui.Ereignisse_klick_bis_datei (T-0821a).",
    };

    [AvaloniaFact(DisplayName = "T-0813 K1/K2 Wächter: für JEDEN registrierten Export ist das, was er ändert (neu, geändert, gelöscht – auch außerhalb des Zielordners), genau vorhergesagt (Targets); Köder neben dem Ziel bleiben unberührt")]
    public void Every_export_writes_exactly_its_targets()
    {
        var (w, _, root) = Ui.Open();
        var log = new List<string>(); var fehler = new List<string>(); var geprueft = 0; var nummern = new List<string>(); var nichtAusfuehrbar = new List<string>();
        var exe = Path.Combine(Path.GetTempPath(), "trendo-ui-typst-" + Guid.NewGuid().ToString("N") + ".exe"); File.WriteAllText(exe, "x");
        MainWindow.ToolExeOverride["typst"] = exe;
        MainWindow.ToolRunOverride = (_, a, _) => { File.WriteAllText(a[4], "%PDF-1.7 typst-ersatz"); return new Cli.Result(0, "", ""); }; // Args: compile --root R ein aus
        MainWindow.IfcRunOverride = (mode, input, output) => { File.WriteAllText(output, mode == "info" ? "{\"schema\":\"IFC4\",\"anzahl\":{\"IfcWall\":4}}" : "ISO-10303-21;"); return new Cli.Result(0, "", ""); };
        w.ExportOverride = (_, f) => { File.WriteAllText(f, "MP4 ersatz"); return f; };
        w.DdBlenderErsatz = (s, _, _) => { foreach (var k in new[] { "blend", "out" }) if (s[k] is { } z) File.WriteAllText(z.GetValue<string>(), "BLENDER ersatz"); return Task.CompletedTask; }; // T-0824b
        var vorbereitung = Vorbereitung(); var vorbereitet = new List<string>();
        try
        {
            foreach (var spec in MainWindow.Programs.Values.OrderBy(s => s.Key, StringComparer.Ordinal))
            {
                var vorlagen = spec.Templates.OrderBy(t => t.Id == "leer" ? 1 : 0).ToList();
                foreach (var x in spec.Exports)
                {
                    var id = $"{spec.Key}/{x.Name}";
                    string? ok = null; string letzterFehler = "";
                    foreach (var t in vorlagen.Count > 0 ? vorlagen : [null])
                    {
                        var d = new ProgramDocument(spec.Studio, t is null || t.Id == "leer" ? "Unbenannt" : t.Name, t?.Create() ?? []);
                        var dir = Path.Combine(root, "export-waechter", spec.Key, x.Name + "-" + (t?.Id ?? "ohne")); Directory.CreateDirectory(dir);
                        var file = Path.Combine(dir, DevStudio.SafeName(d.Title) + x.Extension);
                        if (vorbereitung.TryGetValue(id, out var prep)) { prep(w, d, root); vorbereitet.Add(id); }
                        var vorher = Stand(root);
                        var sw = Stopwatch.StartNew();
                        try { x.Write(d, file); }
                        catch (Exception e) when (e is not OutOfMemoryException) { letzterFehler += (letzterFehler.Length > 0 ? " | " : "") + $"{t?.Id}: {e.GetType().Name}: {e.Message}"; Directory.Delete(dir, true); continue; }
                        var ziele = x.TargetsFor(d, file).Select(Path.GetFullPath).ToHashSet(Pfad);
                        string Rel(IEnumerable<string> l) => string.Join(", ", l.Select(p => Path.GetRelativePath(dir, p)).OrderBy(p => p, StringComparer.Ordinal));
                        bool Eigen(string p) => Path.GetRelativePath(root, p) is var r && Eigene.Keys.Any(k => r.StartsWith(k + Path.DirectorySeparatorChar, PfadVgl));
                        var wirkung = Wirkung(vorher, Stand(root));
                        var drinnen = wirkung.Where(g => g.StartsWith(dir + Path.DirectorySeparatorChar, PfadVgl)).ToHashSet(Pfad);
                        var draussen = wirkung.Where(g => !drinnen.Contains(g) && !Eigen(g)).ToList();
                        if (!drinnen.SetEquals(ziele)) fehler.Add($"{id} ({t?.Id}): vorhergesagt [{Rel(ziele)}], geändert/gelöscht [{Rel(drinnen)}]");
                        if (draussen.Count > 0) fehler.Add($"{id} ({t?.Id}): außerhalb des Zielordners geändert/gelöscht [{string.Join(", ", draussen.Select(a => Path.GetRelativePath(root, a)))}]");
                        // zweites Mal: Ziele liegen schon da, daneben Köder mit naheliegenden Namen – nur die Ziele dürfen sich ändern
                        foreach (var z in ziele.Where(File.Exists)) File.WriteAllText(z, "VORHER");
                        foreach (var k in Koeder(file).Where(k => !ziele.Contains(Path.GetFullPath(k)) && !File.Exists(k))) File.WriteAllText(k, "KÖDER DER PERSON");
                        var vor2 = Stand(root);
                        try { x.Write(d, file); } catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{id}: zweites Mal fehlgeschlagen – {e.Message}"); }
                        var zweit = Wirkung(vor2, Stand(root)).Where(p => !ziele.Contains(p) && !Eigen(p)).ToList();
                        if (zweit.Count > 0) fehler.Add($"{id}: beim zweiten Mal (Ziele und Köder vorhanden) nicht vorhergesagt geändert/gelöscht [{string.Join(", ", zweit.Select(a => Path.GetRelativePath(root, a)))}]");
                        // T-0825d: dritter Lauf wie der Export-Knopf. Nichts Vorhandenes ändert sich, die Vorschau nennt genau die neuen Dateien, der Zwischenordner hinterlässt keine Spur
                        var vor3 = Stand(root); IReadOnlyList<string> Ziele3(string f) => x.TargetsFor(d, f);
                        try
                        {
                            var plan = ExportAblage.Vorschau(file, Ziele3).Select(Path.GetFullPath).ToHashSet(Pfad); var e3 = ExportAblage.Lauf(file, Ziele3, f => x.Write(d, f)); var nach3 = Stand(root);
                            var neu = Wirkung(vor3, nach3).Where(p => !Eigen(p)).ToHashSet(Pfad);
                            if (neu.Where(vor3.ContainsKey).ToList() is { Count: > 0 } alt) fehler.Add($"{id}: Export ersetzt Vorhandenes [{Rel(alt)}]");
                            if (!neu.SetEquals(plan)) fehler.Add($"{id}: angekündigt [{Rel(plan)}], geschrieben [{Rel(neu)}]");
                            if (e3.Datei is null || !neu.Contains(Path.GetFullPath(e3.Datei))) fehler.Add($"{id}: Meldung nennt „{e3.Datei}“ ({e3.Text}), geschrieben [{Rel(neu)}]");
                            if (Directory.GetDirectories(dir, ExportAblage.Vorsilbe + "*").Length > 0) fehler.Add($"{id}: Zwischenordner liegt noch da");
                            foreach (var n in Wirkung(vor3, nach3).Where(File.Exists)) if (NenntZwischenordner(File.ReadAllBytes(n), 0)) fehler.Add($"{id}: „{Path.GetFileName(n)}“ nennt den Zwischenordner");
                            if (d.Data.ToJsonString().Contains(ExportAblage.Vorsilbe, StringComparison.Ordinal)) fehler.Add($"{id}: Dokument merkt sich den Zwischenordner");
                            nummern.Add($"{id}: {Rel(neu)}");
                        }
                        catch (Exception e) when (e is not OutOfMemoryException) { fehler.Add($"{id}: über die Ablage fehlgeschlagen – {e.Message}"); }
                        ok = $"{id} ({t?.Id}, {sw.ElapsedMilliseconds} ms): {Rel(ziele)}";
                        Directory.Delete(dir, true);
                        break;
                    }
                    if (ok is not null) { geprueft++; log.Add(ok); }
                    else nichtAusfuehrbar.Add($"{id}: {letzterFehler}" + (VonHand.TryGetValue(id, out var h) ? " – von Hand: " + h : " – NICHT DURCHGESEHEN"));
                }
            }
        }
        finally
        {
            MainWindow.ToolExeOverride.Clear(); MainWindow.ToolRunOverride = null; MainWindow.IfcRunOverride = null; w.ExportOverride = null; File.Delete(exe);
            w.Close(); try { Directory.Delete(root, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        }
        var bericht = $"geprüft {geprueft} (mit Vorbereitung im Testordner: {string.Join(", ", vorbereitet.Distinct())}; mit Werkzeug-Ersatz: typst, IFC, FFmpeg-Videoexport), nicht ausführbar {nichtAusfuehrbar.Count}:\n"
            + string.Join("\n", nichtAusfuehrbar) + "\n\n" + string.Join("\n", log) + "\n\nNamen, wenn der Wunschname belegt ist (T-0825d):\n" + string.Join("\n", nummern);
        if (Environment.GetEnvironmentVariable("TRENDO_T0813_EXPORTE") is { Length: > 0 } ziel) File.WriteAllText(ziel, bericht.Replace("\r\n", "\n"));
        Assert.True(fehler.Count == 0, string.Join("\n", fehler) + "\n\n" + bericht);
        Assert.True(geprueft >= 170, "zu wenige Exporte ausführbar – Wächter sagt sonst nichts: " + bericht);
        var offen = nichtAusfuehrbar.Where(n => n.EndsWith("NICHT DURCHGESEHEN", StringComparison.Ordinal)).ToList();
        Assert.True(offen.Count == 0, "nicht ausführbar und nicht von Hand durchgesehen: " + string.Join("; ", offen));
        Assert.All(VonHand.Keys, k => Assert.Contains(nichtAusfuehrbar, n => n.StartsWith(k + ":", StringComparison.Ordinal))); // läuft er inzwischen, Eintrag streichen
    }
}
