using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Avalonia.Platform;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Business.Produktfoto;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820c STUDIO-PRODUCTPHOTO-01 „Produktfotos für Shops“: Stapel links, vorher/nachher in der Mitte, Shop-Vorgabe und Hintergrund rechts –
/// wie ein Produktfoto-Werkzeug (Vorbilder nur Arbeitsweise: Photoroom, remove.bg, Pixelcut, Claid.ai). Freistellen lokal: ohne KI für einfarbigen
/// Hintergrund, mit KI über U²-Net/IS-Net (Apache-2.0) in Trendos KI-Laufzeit „Objekte“. Kein Foto verlässt den PC; kie.ai bleibt Zusatz im Studio „Bild-KI“.
/// Fachkern: <see cref="Produktfoto"/>, <see cref="Freisteller"/>. Anforderungen: docs/nachbau/produktfotos/anforderungen.md.</summary>
public partial class MainWindow
{
    public const string PhotoKey = "produktfoto-programm";
    const string PhotoStudio = "STUDIO-PRODUCTPHOTO-01";
    const string PhotoScript = "trendo_freisteller.py";
    /// <summary>Tests: KI-Freisteller nachbilden (Argumente: Modell, Art, Bild, Maske) – schreibt die Maske selbst.</summary>
    public static Func<IReadOnlyList<string>, Cli.Result>? PhotoKiOverride { get; set; }
    /// <summary>Tests: wartet auf die laufende Verarbeitung.</summary>
    public Task? PhotoRun { get; private set; }
    bool _photoBusy;
    static readonly KiLibraryModel PhotoKiModel = new("freisteller-u2net", KiKind.BildVerstehen, KiRuntime.Objekte, "Freisteller (U²-Net / IS-Net)", "", 0.2, 4, "Apache-2.0",
        "Motiv vom Hintergrund trennen", "Im Programm „Produktfotos für Shops“.", []);

    static readonly IBrush PhotoFlaeche = new ImmutableSolidColorBrush(Color.Parse("#14FFFFFF"));
    static readonly IBrush PhotoGewaehlt = new ImmutableSolidColorBrush(Color.Parse("#33C9A227"));
    static readonly IBrush PhotoKaro = new ImmutableSolidColorBrush(Color.Parse("#2A3344"));

    public static FotoDaten PhotoOf(ProgramDocument d) => Produktfoto.Lesen(d.Data);
    public T PhotoChange<T>(ProgramDocument d, string label, Func<FotoDaten, T> change)
    {
        var s = PhotoOf(d); var r = change(s);
        d.Edit(label, x => Produktfoto.Schreiben(x, s));
        return r;
    }
    void PhotoChange(ProgramDocument d, string label, Action<FotoDaten> change) => PhotoChange(d, label, s => { change(s); return 0; });
    public static FotoPosten? PhotoSelected(ProgramDocument d) { var s = PhotoOf(d); return s.Bilder.FirstOrDefault(b => b.Id == s.Auswahl) ?? s.Bilder.FirstOrDefault(); }

    /// <summary>T-0820k (W3): Ausgabeordner nur auf diesem PC – kein Netzwerkpfad, kein Netzlaufwerk, kein „..“ (das Dokument kann fremd sein).</summary>
    string PhotoOutDir(FotoDaten s) => s.Ausgabe.Length == 0 ? WorkFolder("Produktfotos")
        : SichererPfad.Grund(s.Ausgabe, null, out var voll) is { } grund ? throw new InvalidOperationException("Der Ausgabeordner geht nicht: " + grund + " Bitte unter „Ergebnis“ einen Ordner auf diesem PC wählen.") : voll;
    /// <summary>Ausgabeordner für die Anzeige – wirft nie.</summary>
    string PhotoOutDirText(FotoDaten s) => s.Ausgabe.Length == 0 ? WorkFolder("Produktfotos") : SichererPfad.LokalerOrdner(s.Ausgabe) ?? "(nicht erlaubt – bitte einen Ordner auf diesem PC wählen)";
    /// <summary>T-0820k (W3): Original oder Ergebnis nur als lokales Bild lesen, zeichnen oder öffnen.</summary>
    static string PhotoBild(string pfad, string was) =>
        SichererPfad.Grund(pfad, SichererPfad.BildEndungen, out var voll) is { } grund ? throw new InvalidOperationException($"{was} öffnet Trendo nicht: {grund}") : voll;
    string PhotoModelPath(FreistellModell m) => Path.Combine(KiStore.PyPaths(KiRuntime.Objekte).Dir, m.Datei);
    /// <summary>Ist die gewählte Methode bereit? „rand“ immer; KI nur mit Laufzeit und geprüftem Modell.</summary>
    bool PhotoReady(string methode) => methode == "rand" || PhotoKiOverride is not null
        || Freisteller.Of(methode) is { } m && KiStore.RuntimeReady(KiRuntime.Objekte) && Freisteller.ModellGeprueft(PhotoModelPath(m), m); // T-0820k (K8): SHA-256, Cache je Dateistempel

    private void InitProduktfotos() => RegisterProgram(FachTabs, new ProgramSpec(PhotoKey, PhotoStudio, "Produktfotos für Shops")
    {
        Sentence = "Produktfotos shopfertig machen: Motiv freistellen, weißer oder eigener Hintergrund, Schatten, Zuschnitt auf die Vorgaben von Amazon, eBay, Etsy oder dem eigenen Shop – für viele Fotos auf einmal, mit Prüfung. Alles auf diesem PC.",
        Folder = "Produktfotos",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Fotos"] = 0, ["Verarbeiten"] = 0, ["Ergebnis"] = 0 },
        Templates =
        [
            new("leer", "Neuer Stapel", "Fotos hinzufügen, Shop wählen, verarbeiten", () => Produktfoto.Neu()),
        ],
        Ribbon =
        [
            ("Fotos", [
                new ProgramCmd("pf-add", "Fotos hinzufügen …", d => _ = PhotoPickFiles(d), Tip: "JPG, PNG, WebP oder BMP – auch mehrere auf einmal oder per Ziehen und Ablegen.") { NoKi = true },
                new ProgramCmd("pf-remove", "Aus dem Stapel nehmen", d => PhotoRemove(d), Level: 1, Tip: "Nur aus der Liste – die Datei bleibt.") { NoKi = true },
            ]),
            ("Verarbeiten", [
                new ProgramCmd("pf-all", "Alle verarbeiten", d => PhotoProcessAll(d), Primary: true, Tip: "Jedes Foto freistellen, auf die Vorgabe setzen, speichern und prüfen.") { NoKi = true },
                new ProgramCmd("pf-one", "Dieses Foto", d => PhotoProcessOne(d), Tip: "Nur das gewählte Foto verarbeiten.") { NoKi = true },
            ]),
            ("Ergebnis", [
                new ProgramCmd("pf-open-dir", "Ausgabeordner öffnen", d => PhotoOpenFolder(d)) { NoKi = true },
                new ProgramCmd("pf-pick-dir", "Ausgabeordner wählen …", d => _ = PhotoPickOutDir(d), Level: 1) { NoKi = true },
            ]),
        ],
        Exports =
        [
            new("png", "Gewähltes Foto als PNG", ".png", (d, f) => PhotoExport(d, f, "png")) { WriteAsync = (d, f) => PhotoExportAsync(d, f, "png") },
            new("jpg", "Gewähltes Foto als JPG", ".jpg", (d, f) => PhotoExport(d, f, "jpg")) { WriteAsync = (d, f) => PhotoExportAsync(d, f, "jpg") },
        ],
        SimpleExports = 2,
        Menus = d =>
        [
            new("Fotos",
            [
                new("pf-key-add", "Fotos hinzufügen …", () => _ = PhotoPickFiles(d), "Strg+Umschalt+O"),
                new("pf-key-all", "Alle verarbeiten", () => ProgramRun(PhotoKey, () => PhotoProcessAll(d)), "F5", () => !_photoBusy && PhotoOf(d).Bilder.Count > 0),
                new("pf-key-one", "Dieses Foto verarbeiten", () => ProgramRun(PhotoKey, () => PhotoProcessOne(d)), "Strg+F5", () => !_photoBusy && PhotoSelected(d) is not null),
            ]),
        ],
        KiActions = [PhotoKiText],
        KiHint = "Mit „bildtext.schreiben“ schreibst du für das GEWÄHLTE Foto eine Bildbeschreibung (Feld „bildtext“, ein sachlicher Satz, 40 bis 125 Zeichen, was zu sehen ist: Produkt, Farbe, Material) "
               + "und im Feld „datei“ einen kurzen Dateinamen (3 bis 6 Wörter). Nutze genau diese Feldnamen. Keine Werbesprüche, keine Preise, kein „Bild von“. Das Bild selbst änderst du nicht.",
        KiLocked = ["bilder", "einstellung", "ausgabe", "auswahl"],
        KiAllowed = [],
        Blocker = d => PhotoReady(PhotoOf(d).Einstellung.Methode) ? null
            : new ProgramBlocker("KI-Freisteller fehlt", "Einrichten", () => _ = PhotoSetup(d), Tip: "KI-Baustein „Objekte“ und das Modell einmalig in den Trendo-Werkzeugordner laden – ohne Einrichten geht „Einfarbiger Hintergrund“ ohne KI."),
        FirstStep = new("Fotos hinzufügen", "Wähle ein oder mehrere Produktfotos – oder zieh sie hierher. Danach den Shop wählen und „Alle verarbeiten“.",
            d => _ = PhotoPickFiles(d), d => PhotoOf(d).Bilder.Count == 0),
        Workspace = PhotoWorkspace, DataCheck = d => PhotoOf(d), // T-0820k (K5)
        ToastLeft = true, // T-0820k (K9): die Benachrichtigung verdeckt das Nachher-Bild nicht
        Properties = PhotoProperties,
        Status = d =>
        {
            var s = PhotoOf(d); var v = Produktfoto.Wirksam(s.Einstellung);
            return $"{s.Bilder.Count} Fotos · {s.Bilder.Count(b => b.Status == "fertig")} fertig · {s.Bilder.Count(b => b.Status == "fehler")} mit Fehler · {v.Name} {v.Breite} × {v.Hoehe} {v.Format.ToUpperInvariant()} · {PhotoMethodName(s.Einstellung.Methode)}" + (_photoBusy ? " · läuft …" : "");
        },
        Help = "Links der Stapel. In der Mitte vorher und nachher für das gewählte Foto. Rechts wählst du den Shop (mit Stand und Quelle der Vorgaben), den Hintergrund, den Schatten und wie freigestellt wird: "
             + "„Einfarbiger Hintergrund“ braucht keine KI (Foto vor heller Wand oder Hohlkehle); „KI schnell“ (U²-Net klein, 4,6 MB) und „KI genau“ (IS-Net, 179 MB) trennen das Motiv auch vor unruhigem Hintergrund. "
             + "Die KI läuft auf dem Prozessor dieses PCs, kein Foto geht ins Internet. „Alle verarbeiten“ speichert jedes Foto im Ausgabeordner und prüft das Ergebnis gegen die Vorgabe (Größe, reinweißer Rand, Füllung, Dateigröße). "
             + "Die Originale bleiben unverändert. Etsy verlangt mindestens ein unbearbeitetes Foto des echten Artikels – lade das Original dort zusätzlich hoch. Die Shop-Regeln ändern sich; Stand steht an jeder Vorgabe.",
    }, "produktfotos", "produktfoto", "freistellen", "hintergrund entfernen", "weißer hintergrund", "amazon bild", "ebay foto", "etsy foto", "shopify bild", "photoroom", "remove.bg", "pixelcut");

    ProgramKiAction PhotoKiText => new(new AssistAction("bildtext.schreiben", "Bildtext schreiben", ["bildtext", "alt-text", "alttext", "bildbeschreibung", "dateiname", "seo", "beschreibung"],
        [new AssistParam("bildtext", "Bildbeschreibung"), new AssistParam("datei", "Dateiname", Required: false)]),
        (d, a) => PhotoChange(d, "KI-Bildtext", s => Produktfoto.BildtextSetzen(s, a.GetValueOrDefault("bildtext") ?? "", a.GetValueOrDefault("datei") ?? "")),
        (_, _) => [])
    { OnApplyNote = "Bildbeschreibung und Dateiname stehen nach „Ja, behalten“ beim Foto; der Dateiname gilt ab der nächsten Verarbeitung. „Rückgängig“ nimmt beides zurück.", MakesFile = false };

    static string PhotoMethodName(string m) => m switch { "ki-schnell" => "KI schnell", "ki-genau" => "KI genau", _ => "Einfarbiger Hintergrund" };

    // ---------- Befehle ----------

    Task PhotoPickFiles(ProgramDocument d) => ProgramPickThen(PhotoKey, "pf-files", "Produktfotos", ["jpg", "jpeg", "png", "webp", "bmp"], true, files => PhotoAdd(d, files));

    public int PhotoAdd(ProgramDocument d, IEnumerable<string> files)
    {
        var n = PhotoChange(d, "Fotos hinzugefügt", s => Produktfoto.Hinzufuegen(s, files));
        _progMsg[PhotoKey] = n == 0 ? "Diese Fotos sind schon im Stapel." : $"{n} Foto{(n == 1 ? "" : "s")} im Stapel – jetzt den Shop wählen und „Alle verarbeiten“.";
        return n;
    }

    void PhotoRemove(ProgramDocument d)
    {
        var p = PhotoSelected(d) ?? throw new InvalidOperationException("Es ist kein Foto gewählt.");
        PhotoChange(d, "Aus dem Stapel", s => { s.Bilder.RemoveAll(b => b.Id == p.Id); s.Auswahl = s.Bilder.FirstOrDefault()?.Id ?? ""; });
        _progMsg[PhotoKey] = $"„{p.Name}“ aus dem Stapel genommen – die Datei bleibt.";
    }

    void PhotoOpenFolder(ProgramDocument d)
    {
        var dir = PhotoOutDir(PhotoOf(d)); Directory.CreateDirectory(dir);
        if (!_opt.Isolated) Launch(dir);
        _progMsg[PhotoKey] = "Ausgabeordner: " + dir;
    }

    async Task PhotoPickOutDir(ProgramDocument d)
    {
        if (await PickFolderPath("Ausgabeordner für Produktfotos") is { } f) ProgramRun(PhotoKey, () => PhotoSetOutDir(d, f));
    }

    /// <summary>Ausgabeordner setzen – nur ein Ordner auf diesem PC (T-0820k, W3).</summary>
    public void PhotoSetOutDir(ProgramDocument d, string f)
    {
        if (SichererPfad.Grund(f, null, out var voll) is { } grund) throw new InvalidOperationException("Dieser Ausgabeordner geht nicht: " + grund);
        PhotoChange(d, "Ausgabeordner", s => s.Ausgabe = voll); _progMsg[PhotoKey] = "Ausgabeordner: " + voll;
    }

    public void PhotoProcessAll(ProgramDocument d) => PhotoStart(d, PhotoOf(d).Bilder.Select(b => b.Id).ToList());
    public void PhotoProcessOne(ProgramDocument d) => PhotoStart(d, [PhotoSelected(d)?.Id ?? throw new InvalidOperationException("Erst ein Foto wählen.")]);

    /// <summary>Verarbeitung im Hintergrund – die Oberfläche bleibt bedienbar; jedes Ergebnis erscheint, sobald es fertig ist.</summary>
    void PhotoStart(ProgramDocument d, List<string> ids)
    {
        if (_photoBusy) { _progMsg[PhotoKey] = "Die Verarbeitung läuft schon."; return; }
        if (ids.Count == 0) throw new InvalidOperationException("Der Stapel ist leer – erst Fotos hinzufügen.");
        var s = PhotoOf(d); var e = s.Einstellung; var dir = PhotoOutDir(s); UserDirFixedNames(dir); // T-0764: Ausgabeordner wählt die Person – Kinder nur in der Freigabe, Namen vergibt Trendo
        if (!PhotoReady(e.Methode)) throw new InvalidOperationException("Der KI-Freisteller ist noch nicht eingerichtet – „Einrichten“ oder „Einfarbiger Hintergrund“ wählen.");
        _photoBusy = true; _progMsg[PhotoKey] = $"{ids.Count} Foto{(ids.Count == 1 ? " wird" : "s werden")} verarbeitet …";
        _core.Audit.Append(CurrentPrincipal.Name, "produktfoto.verarbeiten", $"{ids.Count} fotos methode={e.Methode} vorgabe={e.Vorgabe}");
        PhotoRun = Task.Run(async () =>
        {
            var ok = 0; var bad = 0; var fertig = false;
            try
            {
            foreach (var id in ids)
            {
                var p = s.Bilder.FirstOrDefault(b => b.Id == id); if (p is null) continue;
                string status, msg, result = "";
                try
                {
                    var v = Produktfoto.Wirksam(e);
                    var r = await PhotoProcessAsync(p, e, Path.Combine(dir, Produktfoto.AusgabeName(p, v)), null).ConfigureAwait(false);
                    var fehler = r.Befunde.Where(x => x.Fehler).ToList();
                    status = fehler.Count == 0 ? "fertig" : "fehler"; result = r.Datei;
                    msg = fehler.Count == 0 ? $"Gespeichert, Prüfung bestanden ({r.Ms} ms)." : "Gespeichert, aber: " + string.Join(" ", fehler.Select(x => x.Text));
                }
                catch (Exception ex) when (ex is not OutOfMemoryException) // jeder Fehler bleibt am Foto stehen, der Stapel läuft weiter
                { status = "fehler"; msg = FriendlyError.Say(ex); }
                if (status == "fertig") ok++; else bad++;
                var (st, m, res) = (status, msg, result);
                _ui.Post(() =>
                {
                    d.Track(x => { var cur = Produktfoto.Lesen(x); if (cur.Bilder.FirstOrDefault(b => b.Id == id) is { } c) { c.Status = st; c.Meldung = m; if (res.Length > 0) c.Ergebnis = res; Produktfoto.Schreiben(x, cur); } });
                    if (IsShowing(PhotoKey)) Show(PhotoKey);
                });
            }
            fertig = true;
            }
            finally
            {
                // T-0820k (K6): „läuft …“ endet immer – auch wenn der Lauf unerwartet abbricht; sonst blieben „Alle verarbeiten“ und F5 gesperrt
                var (o, b, f) = (ok, bad, fertig);
                _ui.Post(() =>
                {
                    _photoBusy = false;
                    _progMsg[PhotoKey] = (f ? "Fertig: " : "Abgebrochen: ") + $"{o} von {(f ? o + b : ids.Count)} Fotos gespeichert und geprüft" + (b > 0 ? $", {b} mit Fehler (steht am Foto)." : ".") + $" Ordner: {dir}";
                    _core.Audit.Append(CurrentPrincipal.Name, "produktfoto.fertig", $"ok={o} fehler={b}" + (f ? "" : " abgebrochen"));
                    if (IsShowing(PhotoKey)) Show(PhotoKey); else NotifyFileResult(_progMsg[PhotoKey]);
                });
            }
        });
    }

    bool IsShowing(string key) => CurrentView == key;

    /// <summary>Ein Foto vollständig verarbeiten: laden, Maske (Randfüllung oder KI), auf die Vorgabe setzen, speichern, gespeicherte Datei prüfen.</summary>
    public async Task<(string Datei, IReadOnlyList<FotoBefund> Befunde, long Ms)> PhotoProcessAsync(FotoPosten p, FotoEinstellung e, string outFile, string? formatOverride)
    {
        var sw = Stopwatch.StartNew();
        var v = Produktfoto.Wirksam(e);
        if (formatOverride is { } fo) v = v with { Format = fo };
        var quelle = PhotoBild(p.Quelle, "Dieses Original"); // T-0820k (W3)
        var foto = await Task.Run(() => ProduktfotoSkia.Laden(quelle)).ConfigureAwait(false);
        byte[] maske;
        if (e.Methode == "rand") maske = Produktfoto.MaskeAusRand(foto, Math.Clamp(e.Toleranz, 0, 255));
        else maske = await PhotoKiMaskAsync(foto, e.Methode).ConfigureAwait(false);
        var ergebnis = await Task.Run(() => Produktfoto.Zusammensetzen(foto, maske, e)).ConfigureAwait(false);
        var (bytes, _) = ProduktfotoSkia.Speichern(ergebnis, outFile, v.Format, e.Qualitaet, v.MaxBytes);
        var geprueft = ProduktfotoSkia.Laden(outFile, int.MaxValue);
        var hg = Produktfoto.HintergrundFarbe(e, v);
        if (v.Format == "jpg" && hg.A < 255) hg = (255, 255, 255, 255);
        return (outFile, Produktfoto.Pruefen(geprueft, v, bytes, hg), sw.ElapsedMilliseconds);
    }

    /// <summary>KI-Maske: verkleinertes Foto als PNG in einen eigenen Temp-Ordner, Startskript mit dem Python der Laufzeit „Objekte“, Maske lesen.</summary>
    async Task<byte[]> PhotoKiMaskAsync(Rgba foto, string methode)
    {
        var m = Freisteller.Of(methode) ?? throw new InvalidOperationException("Unbekannte Methode.");
        var work = Path.Combine(Path.GetTempPath(), "trendo-freisteller", Guid.NewGuid().ToString("N")[..10]);
        Directory.CreateDirectory(work);
        try
        {
            var bild = Path.Combine(work, "foto.png"); var maske = Path.Combine(work, "maske.png");
            await File.WriteAllBytesAsync(bild, ProduktfotoSkia.Kodieren(foto, "png")).ConfigureAwait(false);
            // T-0820k (K8): vor jeder Nutzung prüfen – eine ausgetauschte oder beschädigte Modelldatei wird nicht ausgeführt
            if (PhotoKiOverride is null && !Freisteller.ModellGeprueft(PhotoModelPath(m), m))
                throw new InvalidOperationException($"Das Modell „{m.Name}“ stimmt nicht mit der geprüften Fassung überein (SHA-256). Bitte unter „Modell laden“ neu laden.");
            var args = Freisteller.Args(PhotoModelPath(m), m.Art, bild, maske);
            Cli.Result r;
            if (PhotoKiOverride is { } o) r = o(args);
            else
            {
                var p = KiStore.PyPaths(KiRuntime.Objekte);
                if (KiStepOverride is null && !_opt.Isolated) PhotoCopyScript(p.Dir);
                r = await KiStep(p.PythonExe, [Path.Combine(p.Dir, PhotoScript), p.Repo, .. args], p.Dir, KiPyApps.UvEnv(p.UvHome), 600_000).ConfigureAwait(false);
            }
            if (!r.Ok) throw new InvalidOperationException("Der KI-Freisteller ist ausgestiegen: " + (r.Err.Trim().Split('\n').LastOrDefault()?.Trim() is { Length: > 0 } last ? last : "ohne Meldung"));
            var (w, h, _) = Freisteller.Parse(r.Out);
            var (werte, mw, mh) = ProduktfotoSkia.MaskeLaden(maske);
            if (mw != foto.W || mh != foto.H || w != foto.W || h != foto.H) throw new InvalidDataException("Die Maske der KI hat nicht die Größe des Fotos.");
            return Produktfoto.MaskeAusGrau(werte, mw, mh);
        }
        finally { try { Directory.Delete(work, true); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }

    static void PhotoCopyScript(string dir)
    {
        Directory.CreateDirectory(dir);
        using var s = AssetLoader.Open(new Uri("avares://TrendoOS/Assets/ki/" + PhotoScript));
        using var o = File.Create(Path.Combine(dir, PhotoScript));
        s.CopyTo(o);
    }

    /// <summary>Export des gewählten Fotos in die vorgeschlagene Datei (PNG oder JPG) – mit Prüfung. Synchron nur für Claude und die Export-Wächter;
    /// der Knopf nimmt <see cref="PhotoExportAsync"/> (T-0820k, K6: die Oberfläche hält nicht an).</summary>
    string PhotoExport(ProgramDocument d, string file, string format)
    {
        UserFile(file); // T-0764: Ziel wählt die Person
        var (p, e) = PhotoExportPrep(d);
        var r = Task.Run(() => PhotoProcessAsync(p, e, file, format)).GetAwaiter().GetResult();
        Trendo.Core.Programs.ExportAblage.NachAblage(file, z => PhotoExportTrack(d, p, z, r.Befunde));
        return file;
    }

    /// <summary>Export über den Knopf: rechnet im Hintergrund, die Oberfläche bleibt bedienbar; „läuft …“ endet immer (finally).</summary>
    public async Task<string> PhotoExportAsync(ProgramDocument d, string file, string format)
    {
        UserFile(file); // T-0764: Ziel wählt die Person
        var (p, e) = PhotoExportPrep(d);
        if (_photoBusy) throw new InvalidOperationException("Die Verarbeitung läuft schon – bitte warten, bis sie fertig ist.");
        _photoBusy = true; if (IsShowing(PhotoKey)) Show(PhotoKey);
        try
        {
            var r = await Task.Run(() => PhotoProcessAsync(p, e, file, format));
            Trendo.Core.Programs.ExportAblage.NachAblage(file, z => PhotoExportTrack(d, p, z, r.Befunde));
            return file;
        }
        finally { _photoBusy = false; }
    }

    (FotoPosten P, FotoEinstellung E) PhotoExportPrep(ProgramDocument d)
    {
        // Zielprüfung (UserFile) macht der Aufrufer, damit der T-0764-Wächter sie im Rumpf sieht
        var p = PhotoSelected(d) ?? throw new InvalidOperationException("Erst ein Foto in den Stapel legen.");
        var e = PhotoOf(d).Einstellung;
        if (!PhotoReady(e.Methode)) throw new InvalidOperationException("Der KI-Freisteller ist noch nicht eingerichtet – „Einrichten“ oder „Einfarbiger Hintergrund“ wählen.");
        return (p, e);
    }

    void PhotoExportTrack(ProgramDocument d, FotoPosten p, string file, IReadOnlyList<FotoBefund> befunde)
    {
        var fehler = befunde.Where(x => x.Fehler).ToList();
        d.Track(x => { var cur = Produktfoto.Lesen(x); if (cur.Bilder.FirstOrDefault(b => b.Id == p.Id) is { } c) { c.Status = fehler.Count == 0 ? "fertig" : "fehler"; c.Ergebnis = file; c.Meldung = fehler.Count == 0 ? "Exportiert, Prüfung bestanden." : "Exportiert, aber: " + string.Join(" ", fehler.Select(f => f.Text)); Produktfoto.Schreiben(x, cur); } });
    }

    /// <summary>KI-Freisteller einrichten (nach Klick): KI-Laufzeit „Objekte“ mit Freigabe, dann das Modell aus dem offiziellen Release nur mit passender Größe, MD5 und SHA-256.</summary>
    async Task PhotoSetup(ProgramDocument d)
    {
        if (_photoBusy) return;
        var methode = PhotoOf(d).Einstellung.Methode; var m = Freisteller.Of(methode) ?? Freisteller.Modelle[0];
        _photoBusy = true; _progMsg[PhotoKey] = $"KI-Freisteller wird eingerichtet (einmalig, KI-Baustein ca. 120 MB und {m.Name}) …"; Show(PhotoKey);
        try
        {
            if (!KiStore.RuntimeReady(KiRuntime.Objekte)) await KiPyInstall(PhotoKiModel, KiPyApps.For(KiRuntime.Objekte)!);
            var file = PhotoModelPath(m);
            var (ok, msg) = File.Exists(file) && Freisteller.Passt(file, m) ? (true, "Modell ist schon da.")
                : await Freisteller.LadenAsync(new HttpClient { Timeout = TimeSpan.FromMinutes(10) }.GetStreamAsync, Path.GetDirectoryName(file)!, m);
            _core.Audit.Append(CurrentPrincipal.Name, "deps.model", m.Datei + " " + (ok ? "ok" : "verworfen"));
            _progMsg[PhotoKey] = ok && PhotoReady(methode) ? $"KI-Freisteller ist eingerichtet ({m.Name}, {m.Lizenz})." : msg;
        }
        catch (Exception e) when (e is InvalidOperationException or IOException or HttpRequestException or OperationCanceledException or UnauthorizedAccessException)
        { _progMsg[PhotoKey] = "Einrichten ging nicht: " + FriendlyError.Say(e); }
        finally { _photoBusy = false; Show(PhotoKey); }
    }

    // ---------- Oberfläche ----------

    /// <summary>Vorschaubild – T-0820k (W3): nur lokale Bilder, nichts aus dem Netz zeichnen.</summary>
    static Bitmap? PhotoThumb(string file, int width)
    {
        try { if (SichererPfad.LokalesBild(file) is not { } ok || !File.Exists(ok)) return null; using var st = File.OpenRead(ok); return Bitmap.DecodeToWidth(st, width, BitmapInterpolationMode.MediumQuality); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NullReferenceException) { return null; }
    }

    Control PhotoWorkspace(ProgramDocument d)
    {
        var s = PhotoOf(d); var sel = PhotoSelected(d); var v = Produktfoto.Wirksam(s.Einstellung);
        var grid = new Grid { Name = "pf-work", [WorkSurface.KindProperty] = "Foto-Stapel mit Vorher-Nachher-Vergleich", ColumnDefinitions = new ColumnDefinitions("240,12,*"), Margin = new Thickness(Raster.A4, 0, Raster.A8, Raster.A4) };

        // Stapel
        var list = new StackPanel { Name = "pf-list", Spacing = Raster.A4, Children = { H($"Stapel ({s.Bilder.Count})", Schrift.Text) } };
        var i = 0;
        foreach (var p in s.Bilder)
        {
            var id = p.Id; var n = i++;
            var thumb = PhotoThumb(p.Quelle, 96);
            var row = new Button
            {
                Name = "pf-row-" + n, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(Raster.A4),
                Background = sel?.Id == id ? PhotoGewaehlt : PhotoFlaeche, CornerRadius = new CornerRadius(Raster.EckeKlein),
                Content = new Grid { ColumnDefinitions = new ColumnDefinitions("48,8,*"), Children = {
                    new Border { Width = 48, Height = 48, CornerRadius = new CornerRadius(4), ClipToBounds = true, Background = PhotoKaro, Child = thumb is null ? new TextBlock { Text = "fehlt", Foreground = K4Warn, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } : new Image { Source = thumb, Stretch = Stretch.UniformToFill } },
                    Pos(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = {
                        new TextBlock { Text = p.Name, Foreground = Text, FontSize = Schrift.Hilfe, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis },
                        new TextBlock { Name = $"pf-row-{n}-status", Text = p.Status switch { "fertig" => "fertig, geprüft", "fehler" => "Fehler", _ => "offen" }, Foreground = p.Status switch { "fertig" => K4Good, "fehler" => K4Bad, _ => Muted }, FontSize = Schrift.Hilfe } } }, 2) } },
            };
            AutomationProperties.SetName(row, $"{p.Name}, {(p.Status == "fertig" ? "fertig" : p.Status == "fehler" ? "Fehler" : "offen")}");
            row.Click += (_, _) => { d.Data["auswahl"] = id; ProgramShowProperties(PhotoKey); Show(PhotoKey); };
            row.ContextMenu = BueroMenu(PhotoKey, $"pf-row-{n}-menu", () => d.Data["auswahl"] = id,
                ("pf-ctx-one", "Dieses Foto verarbeiten", () => PhotoProcessOne(d), !_photoBusy),
                ("pf-ctx-open", "Ergebnis öffnen", () => { var r = PhotoBild(PhotoSelected(d)!.Ergebnis, "Dieses Ergebnis"); if (!File.Exists(r)) throw new FileNotFoundException("Das Ergebnis gibt es nicht mehr.", r); if (!_opt.Isolated) Launch(r); }, p.Ergebnis.Length > 0),
                ("-", "", () => { }, true),
                ("pf-ctx-remove", "Aus dem Stapel nehmen", () => PhotoRemove(d), true));
            list.Children.Add(row);
        }
        if (s.Bilder.Count == 0) list.Children.Add(P("Noch keine Fotos. Oben „Fotos hinzufügen …“ oder Fotos hierher ziehen.", Muted));
        grid.Children.Add(KrCard(list, "pf-list-card"));

        // vorher / nachher
        var cmp = new StackPanel { Name = "pf-compare", Spacing = Raster.A8 };
        if (sel is null) cmp.Children.Add(P("Hier erscheinen vorher und nachher, sobald ein Foto im Stapel liegt.", Muted));
        else
        {
            Control Bild(string name, string title, string file, string leer)
            {
                var bmp = file.Length > 0 ? PhotoThumb(file, 520) : null;
                var img = bmp is null ? (Control)new TextBlock { Text = leer, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A16) }
                    : new Image { Name = name + "-img", Source = bmp, Stretch = Stretch.Uniform, MaxHeight = 420 };
                if (bmp is not null) AutomationProperties.SetName(img, title + ": " + Path.GetFileName(file));
                return new StackPanel { Spacing = Raster.A4, Children = { new TextBlock { Text = title, Foreground = Muted, FontSize = Schrift.Hilfe }, new Border { Name = name, MinHeight = 260, CornerRadius = new CornerRadius(Raster.EckeKlein), Background = PhotoKaro, Child = img } } };
            }
            cmp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,12,*"), Children = {
                Bild("pf-before", "Vorher (Original, bleibt unverändert)", sel.Quelle, "Original fehlt."),
                Pos(Bild("pf-after", $"Nachher ({v.Name}, {v.Breite} × {v.Hoehe})", sel.Ergebnis.Length > 0 && File.Exists(sel.Ergebnis) ? sel.Ergebnis : "", "Noch nicht verarbeitet – „Dieses Foto“ oder „Alle verarbeiten“."), 2) } });
            if (sel.Meldung.Length > 0) cmp.Children.Add(new TextBlock { Name = "pf-result-msg", Text = sel.Meldung, Foreground = sel.Status == "fertig" ? K4Good : K4Bad, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            if (sel.Ergebnis.Length > 0) cmp.Children.Add(new TextBlock { Text = "Gespeichert: " + sel.Ergebnis, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        }
        grid.Children.Add(Pos(KrCard(cmp, "pf-compare-card"), 2));

        var root = new StackPanel { Spacing = Raster.A12, Children = { grid,
            P("Kein Foto verlässt diesen PC. Die Originale bleiben unverändert; Ergebnisse landen im Ausgabeordner: " + PhotoOutDirText(s), Muted) } };
        BueroFileDrop(root, PhotoKey, BueroExt(Produktfoto.Endungen), "Fotos (JPG, PNG, WebP, BMP)", (dd, files) => PhotoAdd(dd, files));
        return root;
    }

    Control PhotoProperties(ProgramDocument d)
    {
        var s = PhotoOf(d); var e = s.Einstellung; var v = Produktfoto.Wirksam(e); var sel = PhotoSelected(d);
        var sp = new StackPanel { Name = "pf-props", Spacing = Raster.A8 };
        void Set(string label, Action<FotoEinstellung> a) => PhotoChange(d, label, x => a(x.Einstellung));

        sp.Children.Add(H("Shop", Schrift.Text));
        sp.Children.Add(BueroCombo(PhotoKey, "pf-f-vorgabe", Produktfoto.Vorgaben.Select(x => (x.Id, x.Name)), e.Vorgabe, t => Set("Shop", x => x.Vorgabe = t), 220));
        sp.Children.Add(new TextBlock { Name = "pf-vorgabe-text", Text = v.Hinweis, Foreground = Text, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(new TextBlock { Text = $"Quelle: {v.Quelle} · Stand {v.Stand}", Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (v.Id == "eigen")
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*,8,*"), Children = {
                BueroLabeled("Breite (px)", BueroBox("pf-f-w", e.EigenBreite.ToString(CultureInfo.InvariantCulture), "1600", t => ProgramRun(PhotoKey, () => Set("Breite", x => x.EigenBreite = PhotoNum(t, 100, 10000, "Breite"))))),
                Pos(BueroLabeled("Höhe (px)", BueroBox("pf-f-h", e.EigenHoehe.ToString(CultureInfo.InvariantCulture), "1600", t => ProgramRun(PhotoKey, () => Set("Höhe", x => x.EigenHoehe = PhotoNum(t, 100, 10000, "Höhe"))))), 2),
                Pos(BueroLabeled("Format", BueroCombo(PhotoKey, "pf-f-format", [("png", "PNG"), ("jpg", "JPG")], e.EigenFormat, t => Set("Format", x => x.EigenFormat = t), 90)), 4) } });

        sp.Children.Add(H("Hintergrund", Schrift.Text));
        if (v.WeissPflicht) sp.Children.Add(P("Reinweiß ist für diese Vorgabe Pflicht – eigene Farben gelten hier nicht.", K4Warn));
        else
        {
            var hg = e.Hintergrund;
            var preset = hg.Equals("#FFFFFF", StringComparison.OrdinalIgnoreCase) ? "weiss" : hg.Equals("transparent", StringComparison.OrdinalIgnoreCase) ? "transparent" : "eigen";
            sp.Children.Add(BueroCombo(PhotoKey, "pf-f-hg", [("weiss", "Weiß"), ("transparent", "Durchsichtig (nur PNG)"), ("eigen", "Eigene Farbe")], preset,
                t => Set("Hintergrund", x => x.Hintergrund = t switch { "weiss" => "#FFFFFF", "transparent" => "transparent", _ => x.Hintergrund is "#FFFFFF" or "transparent" ? "#F3EEE6" : x.Hintergrund }), 220));
            if (preset == "eigen")
                sp.Children.Add(BueroLabeled("Farbe (#RRGGBB)", BueroBox("pf-f-color", hg, "#F3EEE6", t => ProgramRun(PhotoKey, () =>
                {
                    var c = t.Trim(); _ = Trendo.Core.Sys.Colors.ParseHex(c); // wirft mit Satz bei falscher Farbe
                    Set("Farbe", x => x.Hintergrund = c.StartsWith('#') ? c.ToUpperInvariant() : "#" + c.ToUpperInvariant());
                }))));
        }

        sp.Children.Add(H("Schatten", Schrift.Text));
        sp.Children.Add(BueroCombo(PhotoKey, "pf-f-schatten", [("kein", "Kein Schatten"), ("boden", "Bodenschatten"), ("weich", "Weicher Schlagschatten")], e.Schatten, t => Set("Schatten", x => x.Schatten = t), 220));
        if (e.Schatten != "kein")
            sp.Children.Add(BueroLabeled("Stärke (0–100)", BueroBox("pf-f-staerke", e.SchattenStaerke.ToString(CultureInfo.InvariantCulture), "35", t => ProgramRun(PhotoKey, () => Set("Schattenstärke", x => x.SchattenStaerke = PhotoNum(t, 0, 100, "Stärke"))), false, 80)));
        sp.Children.Add(BueroLabeled($"Motiv füllt (%, leer = {Produktfoto.VorgabeOf(e.Vorgabe).Fuellung * 100:0} % der Vorgabe)", BueroBox("pf-f-fuellung", e.Fuellung == 0 ? "" : e.Fuellung.ToString(CultureInfo.InvariantCulture), "z. B. 85",
            t => ProgramRun(PhotoKey, () => Set("Füllung", x => x.Fuellung = t.Trim().Length == 0 ? 0 : PhotoNum(t, 50, Produktfoto.FuellungMax, "Füllung"))), false, 80)));

        sp.Children.Add(H("Freistellen", Schrift.Text));
        sp.Children.Add(BueroCombo(PhotoKey, "pf-f-methode", [("rand", "Einfarbiger Hintergrund (ohne KI)"), ("ki-schnell", "KI schnell (U²-Net, 4,6 MB)"), ("ki-genau", "KI genau (IS-Net, 179 MB)")], e.Methode, t => Set("Methode", x => x.Methode = t), 260));
        if (e.Methode == "rand")
            sp.Children.Add(BueroLabeled("Toleranz (0–255, größer = mehr Hintergrund weg)", BueroBox("pf-f-tol", e.Toleranz.ToString(CultureInfo.InvariantCulture), "40", t => ProgramRun(PhotoKey, () => Set("Toleranz", x => x.Toleranz = PhotoNum(t, 0, 255, "Toleranz"))), false, 80)));
        else
        {
            var m = Freisteller.Of(e.Methode)!;
            var ready = PhotoReady(e.Methode);
            sp.Children.Add(new TextBlock { Name = "pf-ki-state", Text = ready ? $"Bereit: {m.Name} · {m.Lizenz}" : $"Noch nicht eingerichtet: KI-Baustein und {m.Name} ({m.Lizenz}, aus {m.Herkunft}).", Foreground = ready ? K4Good : K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            if (!ready) sp.Children.Add(KrBtn("pf-setup", "KI-Freisteller einrichten", () => _ = PhotoSetup(d), key: PhotoKey));
            sp.Children.Add(P("Die KI rechnet auf dem Prozessor dieses PCs – kein Foto geht ins Internet.", Muted));
        }

        if (sel is not null)
        {
            var id = sel.Id;
            sp.Children.Add(H("Gewähltes Foto", Schrift.Text));
            sp.Children.Add(BueroLabeled("Bildbeschreibung für den Shop (Alternativtext)", BueroBox("pf-f-alt", sel.AltText, "z. B. Rote Keramiktasse mit Henkel auf weißem Grund", t => PhotoChange(d, "Bildtext", x => { if (x.Bilder.FirstOrDefault(b => b.Id == id) is { } b) b.AltText = t.Trim(); }), true)));
            sp.Children.Add(BueroLabeled("Dateiname (ohne Endung)", BueroBox("pf-f-name", sel.DateiName, sel.Name, t => PhotoChange(d, "Dateiname", x => { if (x.Bilder.FirstOrDefault(b => b.Id == id) is { } b) b.DateiName = Produktfoto.Dateiname(t); }))));
            sp.Children.Add(new TextBlock { Name = "pf-out-name", Text = "Wird gespeichert als: " + Produktfoto.AusgabeName(sel, v), Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(KrBtn("pf-one-btn", "Dieses Foto verarbeiten", () => PhotoProcessOne(d), key: PhotoKey).Also(b => b.IsEnabled = !_photoBusy));
        }
        if (v.Id == "etsy") sp.Children.Add(P("Etsy: Lade zusätzlich das unbearbeitete Original hoch – das verlangt Etsy für mindestens ein Foto.", K4Warn));
        return sp;
    }

    static int PhotoNum(string t, int min, int max, string what) =>
        int.TryParse(t.Trim().TrimEnd('%'), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max ? n : throw new FormatException($"{what}: bitte eine Zahl von {min} bis {max}.");
}
