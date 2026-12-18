using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Threading;
using Trendo.Core;
using Trendo.Core.Sys;

namespace Trendo.App;

/// <summary>SYS-02 Alltag (freigegebener Katalog, 21.10.2026): Dateien, Bilder & Medien, Zeit, kleine Helfer.</summary>
public partial class MainWindow
{
    public static readonly List<(string Key, string Label, string Module)> AlltagTabs = [];
    private string? _lastUndo, _lastShot;
    private List<TrashItem> _trash = [];
    /// <summary>T-0814 Tests: Papierkorb-Ordner umleiten (Windows-$Recycle.Bin, freedesktop-Trash) – der echte Papierkorb bleibt unberührt.</summary>
    public Func<(string? Windows, string? Linux)>? TrashBinsOverride { get; set; }
    /// <summary>T-0814 Tests: die angezeigten Einträge, die „Ja, endgültig leeren“ löschen würde.</summary>
    public IReadOnlyList<TrashItem> TrashShown => _trash;
    private bool _trashAsk;
    private DateTime? _swStart; private TimeSpan _swAcc;
    private string _weather = "";
    private DispatcherTimer? _remTimer;
    public ClipHistory Clips => new(_core.DataRoot);
    public ErinnerungStore Erinnerungen => new(_core.DataRoot);
    public new FocusMode Focus => new(_core.DataRoot);
    public Trendo.Core.Sys.Calendar Cal => new(_core.DataRoot);

    private void InitSys02()
    {
        RegisterTab(AlltagTabs, "alltag-start", "Übersicht", "SYS-02", AlltagStartView, "werkzeugkasten", "kleine helfer", "alltag", "übersicht");
        RegisterTab(AlltagTabs, "alltag-dateien", "Dateien", "SYS-02", AlltagFilesView, "umbenennen", "doppelte dateien", "duplikate", "speicherplatz", "zip", "entpacken", "archiv", "fotos ordnen", "papierkorb");
        RegisterTab(AlltagTabs, "alltag-bilder", "Bilder & Medien", "SYS-02", AlltagMediaView, "bild", "drehen", "verkleinern", "screenshot", "bildschirmfoto", "schwärzen", "bildschirmaufnahme", "audio", "mediathek");
        RegisterTab(AlltagTabs, "alltag-zeit", "Zeit & Kalender", "SYS-02", AlltagTimeView, "kalender", "termin", "ics", "erinnerung", "stoppuhr", "fokus", "nicht stören", "wetter", "uhr");
        RegisterTab(AlltagTabs, "alltag-helfer", "Kleine Helfer", "SYS-02", AlltagHelperView, "zwischenablage", "einheiten", "umrechnen", "farbe", "hex", "rgb", "warnung");
        InitHelfer();
        _remTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _remTimer.Tick += (_, _) => { CheckReminders(DateTime.Now); if ((DateTime.Now - _calLastCheck).TotalSeconds >= 30) CheckCalendarReminders(DateTime.Now); };
        _remTimer.Start();
    }

    /// <summary>Fällige Erinnerungen melden – im Fokusmodus leise (nur Eintrag, kein Hervorholen des Fensters).</summary>
    public List<Erinnerung> CheckReminders(DateTime now)
    {
        var due = Erinnerungen.TakeDue(now);
        if (due.Count == 0) return due;
        _core.Audit.Append("app", "reminder.due", string.Join(", ", due.Select(d => d.Text)));
        _w45Msg = "Erinnerung: " + string.Join(" · ", due.Select(d => d.Text));
        if (A11y.MayInterrupt(_settings.NotifyStyle, Focus.Until(now) is not null)) { if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); }
        return due;
    }

    private Control AlltagPage(string title, Control body) => W45Page(title, AlltagTabs, "alltag", body);
    private TextBox Field(string name, string hint, double w = 340, string? text = null) => new() { Name = name, PlaceholderText = hint, Width = w, Text = text };
    /// <summary>T-0830f: „1.085“ liest Trendo wie überall als 1085 – das steht dann sichtbar dabei, nie still.</summary>
    private static string ZahlLesart(string t, string was) => Finance.TausenderPunkt(t) ? $" ({was} „{t}“ gelesen als {Finance.ParseAmount(t):0}; für Nachkommastellen ein Komma: {t.Replace('.', ',')})" : "";
    private static string Clean(TextBox t) => t.Text?.Trim().Trim('"') ?? "";
    /// <summary>T-0209: Pflichtfeld – bei leerem Feld eine klare Meldung statt Absturz oder Stille.</summary>
    private static string Need(TextBox t, string what) => Clean(t) is { Length: > 0 } v ? v : throw new ArgumentException($"Bitte zuerst {what} eintragen.");
    private static Control Section(string title, string help, params Control[] body)
    {
        var sp = new StackPanel { Spacing = 5, Children = { H(title, 14), P(help, null, 11) } };
        foreach (var b in body) sp.Children.Add(b);
        return sp;
    }
    /// <summary>T-0815: Was „Rückgängig“ in Alltag › Dateien (<c>_lastUndo</c>) bzw. Downloads aufräumen (<c>_lastDlUndo</c>, K1 L3: eigener Speicher) zurücknimmt –
    /// die Dateien, die wirklich zurückgehen (Ordner und Beispiele), nicht nur „das letzte Umbenennen“.</summary>
    static string? RueckgaengigZiel(string? undoFile)
    {
        if (undoFile is not { } f || !File.Exists(f)) return null;
        var moves = Renamer.Pending(f);
        if (moves.Count == 0) return null;
        var dir = Path.GetDirectoryName(moves[0].From) ?? "";
        string Rel(string p) { var r = Path.GetRelativePath(dir, p); return r.StartsWith("..", StringComparison.Ordinal) ? p : r; }
        var bsp = string.Join(", ", moves.Take(3).Select(m => $"„{Rel(m.To)}“ wird wieder „{Rel(m.From)}“"));
        return $"{moves.Count} Datei(en) im Ordner „{dir}“, z. B. {bsp}{(moves.Count > 3 ? " …" : "")}";
    }

    /// <summary>T-0815: „Ordnen“ der Fotos – Ordner aus dem Feld und, wenn lesbar, wie viele Fotos wohin wandern.
    /// K1 (L4): läuft im UI-Takt, während die Karte entsteht – darum kein voller Plan (der liest jedes Foto). Gezählt werden nur die Namen;
    /// das Aufnahmedatum wird nur für die (höchstens) drei Beispiele gelesen. Der Zielordner der Beispiele ist derselbe wie im Plan (<see cref="PhotoSorter.Zielordner"/>).</summary>
    string? FotoOrdnenZiel(string? feld)
    {
        var dir = (feld ?? "").Trim().Trim('"');
        if (dir.Length == 0) return null;
        try
        {
            var fotos = PhotoSorter.Fotos(dir);
            if (fotos.Count == 0) return $"die Fotos im Ordner „{dir}“";
            return $"{fotos.Count} Foto(s) im Ordner „{dir}“ wandern in Datumsordner, z. B. {string.Join(", ", fotos.Take(3).Select(f => $"„{Path.GetFileName(f)}“ nach „{Path.GetRelativePath(dir, PhotoSorter.Zielordner(dir, f))}“"))}{(fotos.Count > 3 ? " …" : "")}";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return $"die Fotos im Ordner „{dir}“"; }
    }

    /// <summary>T-0815: „Ersetzen“ beim Entpacken bzw. Packen – welche vorhandenen Dateien überschrieben werden.
    /// K1 (L4): Namen relativ zum Ordner (nie voller Pfad und „im Ordner“ doppelt), Trenner wie im System; beim Entpacken sammelt der Kern höchstens 50 – dann „mindestens“.</summary>
    static string ZipErsetztZiel(ArchiveConflictException ex, string? dir)
    {
        string Rel(string n)
        {
            var p = n.Replace('/', Path.DirectorySeparatorChar);
            if (dir is { Length: > 0 } && Path.IsPathRooted(p)) { var r = Path.GetRelativePath(dir, p); if (!r.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(r)) p = r; }
            return p;
        }
        var names = ex.Names.Select(n => $"„{Rel(n)}“").ToList(); // Packen: Name der ZIP; Entpacken: Pfade im Zielordner
        var anzahl = names.Count >= Archives.KonfliktGrenze ? $"mindestens {names.Count}" : names.Count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return $"{(names.Count == 1 ? "die vorhandene Datei " : $"{anzahl} vorhandene Dateien ")}{string.Join(", ", names.Take(5))}{(names.Count > 5 ? $" und {names.Count - 5} weitere" : "")}{(dir is { Length: > 0 } ? $" im Ordner „{dir}“" : "")} – {(names.Count == 1 ? "sie wird" : "sie werden")} ersetzt";
    }

    private WrapPanel Line(params Control[] c) { var w = new WrapPanel(); foreach (var x in c) { x.Margin = new Avalonia.Thickness(0, 0, 6, 6); x.VerticalAlignment = VerticalAlignment.Center; w.Children.Add(x); } return w; }

    private string? _zipSrc, _zipFile;

    private void Try(string view, Action a)
    {
        try { a(); }
        catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or InvalidDataException or FormatException or OverflowException) { Say(ex is FormatException or OverflowException ? "Das ist keine gültige Zahl. Bitte z. B. 12,50 eingeben." : RememberError(ex, () => Try(view, a)), view); } // E7: Alltagssatz und „Was tun?“
    }

    // ---------- Dateien ----------
    private Control AlltagFilesView()
    {
        var sp = new StackPanel { Spacing = 10 };
        const string V = "alltag-dateien";

        var rd = Field("ren-folder", "Ordner mit den Dateien"); var rp = Field("ren-pattern", "Muster, z. B. Urlaub_{n:000}", 220, "{name}"); var rf = Field("ren-find", "Suchen (optional)", 140); var rr = Field("ren-replace", "Ersetzen durch", 140);
        var prev = new StackPanel { Name = "ren-preview" };
        List<Move> Plan() { var p = Renamer.Plan(Directory.GetFiles(UserDirFixedNames(Clean(rd))), rp.Text ?? "{name}", rf.Text ?? "", rr.Text ?? ""); UserMoves(p); return p; } // T-0764 (13. Prüfrunde): Ordner/Datei frei getippt – Kinder nur Freigabe, keine neue ausführbare Endung (schon in der Vorschau)
        sp.Children.Add(Card(Section("Viele Dateien umbenennen", "Erst Vorschau ansehen, dann umbenennen. Mit „Rückgängig“ kommt alles zurück. Platzhalter: {name}, {n}, {n:000}, {datum}.",
            Line(rd, rp), Line(rf, rr,
                Act("ren-preview-btn", "Vorschau", () => Try(V, () => { prev.Children.Clear(); foreach (var m in Plan().Take(30)) prev.Children.Add(P($"{Path.GetFileName(m.From)} → {Path.GetFileName(m.To)}", Text, 11)); })),
                Act("ren-apply", "Umbenennen", () => Try(V, () => { Need(rd, "den Ordner mit den Dateien"); var p = Plan(); if (p.Count == 0) { Say("Nichts umzubenennen – im Ordner passt keine Datei zum Muster.", V); return; } _lastUndo = Renamer.Apply(CurrentPrincipal, _core.Audit, p, Path.Combine(_core.DataRoot, "werkzeuge", "rueckgaengig")); _core.Audit.Append("app", "files.rename", $"{p.Count} Dateien"); Say($"{p.Count} Dateien umbenannt.", V); }), true),
                PlatteZiel(Act("ren-undo", "Rückgängig", () => Try(V, () => { if (_lastUndo is null) throw new InvalidOperationException("Es gibt nichts rückgängig zu machen."); Renamer.Undo(CurrentPrincipal, _core.Audit, _lastUndo); _lastUndo = null; Say("Zurückgesetzt.", V); })), () => RueckgaengigZiel(_lastUndo))), prev))); // T-0815: nennt, was wirklich zurückgeht

        var dd = Field("dup-folder", "Ordner durchsuchen"); var dupOut = new StackPanel { Name = "dup-result" };
        sp.Children.Add(Card(Section("Doppelte Dateien finden", "Vergleicht den Inhalt (nicht nur den Namen). Trendo löscht nichts – du entscheidest selbst.",
            Line(dd, Act("dup-run", "Suchen", () => Try(V, () =>
            {
                dupOut.Children.Clear(); var g = FileAnalysis.Duplicates(Clean(dd));
                dupOut.Children.Add(P(g.Count == 0 ? "Keine doppelten Dateien gefunden." : $"{g.Count} Gruppen mit gleichem Inhalt:", Text));
                foreach (var grp in g.Take(20)) dupOut.Children.Add(P($"{ResourceMonitor.Size(new FileInfo(grp[0]).Length)}: " + string.Join("  ·  ", grp.Select(Path.GetFileName)), null, 11));
            }))), dupOut)));

        var sd = Field("du-folder", "Ordner, z. B. C:\\Users\\Name"); var duOut = new StackPanel { Name = "du-result" };
        sp.Children.Add(Card(Section("Speicherplatz", "Zeigt, welche Ordner und Dateien am meisten Platz brauchen.",
            Line(sd, Act("du-run", "Anzeigen", () => Try(V, () =>
            {
                duOut.Children.Clear(); var (total, top) = FileAnalysis.Analyze(Need(sd, "einen Ordner für den Speicherplatz"));
                duOut.Children.Add(P($"Zusammen {ResourceMonitor.Size(total)}" + (top.Count == 0 ? " – der Ordner ist leer." : ""), Text));
                foreach (var u in top) duOut.Children.Add(P($"{(u.IsFolder ? "📁" : "📄")} {Path.GetFileName(u.Path)} – {ResourceMonitor.Size(u.Bytes)}", null, 11));
            }))), duOut)));

        // Gewählte Pfade bleiben nach einer Meldung stehen (die Seite wird dabei neu aufgebaut)
        var zs = Field("zip-src", "Ordner oder Datei zum Packen", text: _zipSrc); var zu = Field("zip-file", "ZIP-Datei zum Entpacken", text: _zipFile);
        zs.TextChanged += (_, _) => _zipSrc = zs.Text; zu.TextChanged += (_, _) => _zipFile = zu.Text;
        var zipAsk = new StackPanel { Name = "zip-conflict", Spacing = 6 };
        string? zipOrdner = null; // T-0815: Ordner, in dem „Ersetzen“ Dateien überschreibt (für die Zustimmungskarte)
        // T-0243: Gibt es Dateien schon, fragt Trendo, statt still zu überschreiben
        void ZipAsk(ArchiveConflictException ex, Func<ArchiveConflict, string> run)
        {
            zipAsk.Children.Clear();
            zipAsk.Children.Add(P("⚠ " + ex.Message + (ex.Names.Count > 1 ? " " + string.Join(", ", ex.Names.Take(5).Select(Path.GetFileName)) + (ex.Names.Count > 5 ? " …" : "") : "") + " Was soll passieren?", Text, 12.5));
            var row = new WrapPanel();
            foreach (var (mode, id, label) in new[] { (ArchiveConflict.KeepBoth, "keep", "Beide behalten"), (ArchiveConflict.Skip, "skip", "Vorhandene behalten"), (ArchiveConflict.Overwrite, "replace", "Ersetzen") })
            {
                var m = mode;
                var zb = Act("zip-conflict-" + id, label, () => Try(V, () => { zipAsk.Children.Clear(); Say(run(m), V); }), m == ArchiveConflict.KeepBoth);
                if (m == ArchiveConflict.Overwrite) PlatteZiel(zb, ZipErsetztZiel(ex, zipOrdner)); // T-0815: welche vorhandenen Dateien ersetzt werden
                row.Children.Add(Sp(zb));
            }
            row.Children.Add(Sp(Act("zip-conflict-cancel", "Abbrechen", () => { zipAsk.Children.Clear(); Say("Abgebrochen – nichts verändert.", V); })));
            zipAsk.Children.Add(row);
        }
        string DoPack(ArchiveConflict mode) { _zipSrc = zs.Text; var s = Clean(zs).TrimEnd('/', '\\'); zipOrdner = Path.GetDirectoryName(s); var z = Archives.Pack([s], UserFile(s + ".zip"), mode); return "Gepackt: " + Path.GetFileName(z); }
        string DoUnpack(ArchiveConflict mode)
        {
            _zipFile = zu.Text;
            var z = Clean(zu); var d = Path.Combine(Path.GetDirectoryName(z)!, Path.GetFileNameWithoutExtension(z)); zipOrdner = d;
            var n = Archives.UnpackAs(CurrentPrincipal, z, d, _core.Audit, mode); // T-0764 (7. Prüfrunde): Kinder nur ZIP ohne ausführbaren Inhalt
            _core.Audit.Append(Principal.LocalOwner.Name, "zip.unpack", $"{Path.GetFileName(z)} {mode} {n}");
            return $"{n} Dateien entpackt nach {Path.GetFileName(d)}.";
        }
        sp.Children.Add(Card(Section("ZIP packen und entpacken", "Gepackt wird neben das Original. Unsichere Archive (die Dateien außerhalb des Zielordners ablegen wollen) werden abgelehnt.",
            Line(zs, Act("zip-pack", "Packen", () => Try(V, () => { try { zipAsk.Children.Clear(); Say(DoPack(ArchiveConflict.Ask), V); } catch (ArchiveConflictException ex) { ZipAsk(ex, DoPack); } }))),
            Line(zu, Act("zip-unpack", "Entpacken", () => Try(V, () => { try { zipAsk.Children.Clear(); Say(DoUnpack(ArchiveConflict.Ask), V); } catch (ArchiveConflictException ex) { ZipAsk(ex, DoUnpack); } }))), zipAsk)));

        var pf = Field("photo-folder", "Ordner mit Fotos"); var pOut = new StackPanel { Name = "photo-preview" };
        sp.Children.Add(Card(Section("Fotos nach Datum ordnen", "Sortiert nach Aufnahmedatum in Ordner wie 2026/2026-10. Erst Probelauf, dann ausführen – rückgängig machbar.",
            Line(pf, Act("photo-sim", "Probelauf", () => Try(V, () => { pOut.Children.Clear(); var p = PhotoSorter.Plan(UserDirFixedNames(Need(pf, "den Ordner mit den Fotos (Probelauf)"))); UserMoves(p); pOut.Children.Add(P($"{p.Count} Fotos würden verschoben:", Text)); foreach (var m in p.Take(20)) pOut.Children.Add(P($"{Path.GetFileName(m.From)} → {Path.GetRelativePath(Clean(pf), m.To)}", null, 11)); })),
                PlatteZiel(Act("photo-apply", "Ordnen", () => Try(V, () => { var p = PhotoSorter.Plan(UserDirFixedNames(Need(pf, "den Ordner mit den Fotos"))); if (p.Count == 0) { Say("Keine Fotos zum Ordnen gefunden.", V); return; } var ohne = Renamer.OhneAngaben(p); _lastUndo = Renamer.Apply(CurrentPrincipal, _core.Audit, p, Path.Combine(_core.DataRoot, "werkzeuge", "rueckgaengig")); Say($"{p.Count} Fotos einsortiert. „Rückgängig“ oben setzt es zurück." + (ohne > 0 ? $" Bei {ohne} {(ohne == 1 ? "Foto blieb" : "Fotos blieb")} die Bewertungsdatei (.xmp) liegen: Ein anderes Foto braucht sie noch, am Ziel liegt schon eine, oder sie ist nur eine Verknüpfung." : ""), V); }), true), () => FotoOrdnenZiel(pf.Text))), pOut))); // T-0815: Ordner und Beispiele

        var trash = new StackPanel { Spacing = 3, Name = "trash-list" };
        if (_trash.Count > 0) trash.Children.Add(P($"{_trash.Count} Einträge, zusammen {ResourceMonitor.Size(_trash.Sum(t => t.Bytes))}", Text));
        foreach (var t in _trash.Take(15)) trash.Children.Add(P($"{Path.GetFileName(t.OriginalPath)} – {ResourceMonitor.Size(t.Bytes)} – gelöscht {t.Deleted:dd.MM.yyyy}", null, 11));
        var empty = _trashAsk
            ? Line(P("Wirklich endgültig löschen? Das lässt sich nicht rückgängig machen.", Text), PlatteZiel(Act("trash-yes", "Ja, endgültig leeren", () => Try(V, () => { var n = Trash.Empty(_trash, true, _core.Audit); _trash = []; _trashAsk = false; Say($"{n} Einträge gelöscht.", V); }), true), $"{_trash.Count} Einträge ({ResourceMonitor.Size(_trash.Sum(t => t.Bytes))}), z. B. {string.Join(", ", _trash.Take(3).Select(t => $"„{Path.GetFileName(t.OriginalPath)}“"))}") /* T-0814 */, Act("trash-no", "Abbrechen", () => { _trashAsk = false; Show(V); }))
            : Line(Act("trash-show", "Papierkorb anzeigen", () => Try(V, () => { var (winBin, linuxBin) = TrashBinsOverride?.Invoke() ?? (WindowsBin(), LinuxTrash()); _trash = Trash.List(winBin, linuxBin); Say(_trash.Count == 0 ? $"Der Papierkorb ist leer ({DateTime.Now:HH:mm:ss})." : $"Papierkorb gelesen: {_trash.Count} Einträge.", V); })), PlatteVorfrage(Act("alltag-trash-empty", "Papierkorb leeren …", () => { if (_trash.Count > 0) { _trashAsk = true; Show(V); } else Say("Nichts zu leeren – der Papierkorb ist leer oder wurde noch nicht angezeigt.", V); })) /* T-0814: öffnet nur die Rückfrage */);
        sp.Children.Add(Card(Section("Papierkorb", "Zeigt, was im Papierkorb liegt. Geleert wird nur nach deiner Bestätigung.", trash, empty)));
        return AlltagPage("Dateien", sp);
    }

    private static string? WindowsBin()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try { var sid = System.Security.Principal.WindowsIdentity.GetCurrent().User?.Value; var d = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory)!, "$Recycle.Bin", sid ?? ""); return Directory.Exists(d) ? d : null; }
        catch (Exception) { return null; }
    }
    private static string? LinuxTrash() => OperatingSystem.IsWindows() ? null : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share", "Trash");

    // ---------- Bilder & Medien ----------
    private Control AlltagMediaView()
    {
        var sp = new StackPanel { Spacing = 10 };
        const string V = "alltag-bilder";
        var ffmpeg = ToolPath("ffmpeg") ?? Cli.Find("ffmpeg");

        var lib = new StackPanel { Name = "lib-list", Spacing = 2 };
        sp.Children.Add(Card(Section("Mediathek", "Musik, Videos und Bilder aus deinen Ordnern (bis 2000 Dateien). Musik spielt Trendo selbst ab (MP3 und WAV eingebaut, weitere Formate mit mpv). Videos und übrige Musik öffnen im Player mpv oder VLC, sonst im Windows-Programm.",
            Line(Act("lib-scan", "Ordner durchsuchen", () =>
            {
                lib.Children.Clear();
                var sw = System.Diagnostics.Stopwatch.StartNew();
                var items = MediaLibrary.Index([UserFolder(Environment.SpecialFolder.MyMusic), UserFolder(Environment.SpecialFolder.MyVideos), UserFolder(Environment.SpecialFolder.MyPictures), ProjectsRoot]);
                lib.Children.Add(P($"{items.Count} Dateien gefunden ({items.Count(i => i.Kind == "Musik")} Musik, {items.Count(i => i.Kind == "Video")} Videos, {items.Count(i => i.Kind == "Bild")} Bilder) in {sw.Elapsed.TotalSeconds:0.0} s.", Text));
                var i = 0;
                foreach (var m in items.Where(x => x.Kind != "Bild").OrderByDescending(x => x.Changed).Take(25)) { var f = m.Path; lib.Children.Add(Act($"lib-play-{i++}", $"{Path.GetFileName(f)}", () => LibraryPlay(f))); }
            }), Act("lib-stop", "Musik anhalten", () => { _side?.Stop(); SidePlaying = null; Say("Musik angehalten.", V); })), lib)));

        var img = Field("img-file", "Bilddatei (PNG, JPG …)");
        var size = Field("img-size", "längste Seite in Pixeln", 160, "1600");
        sp.Children.Add(Card(Section("Bild drehen oder verkleinern", "Es entsteht immer eine Kopie neben dem Original – das Original bleibt unverändert.",
            Line(img, Act("img-rotate", "Nach rechts drehen", () => Try(V, () => Say("Gespeichert: " + Path.GetFileName(ImageTools.Rotate(UserBeside(Clean(img)), 90)), V))),
                Act("img-left", "Nach links drehen", () => Try(V, () => Say("Gespeichert: " + Path.GetFileName(ImageTools.Rotate(UserBeside(Need(img, "ein Bild (zum Drehen)")), 270)), V)))),
            Line(size, Act("img-resize", "Verkleinern", () => Try(V, () => Say("Gespeichert: " + Path.GetFileName(ImageTools.Resize(UserBeside(Need(img, "ein Bild (zum Verkleinern)")), int.TryParse(size.Text, out var s) && s > 0 ? s : throw new ArgumentException("Bitte die neue Breite in Pixeln eintragen, z. B. 1200."))), V)))))));

        var shotAreas = Field("shot-areas", "Schwärzen: x,y,Breite,Höhe; weitere mit ; trennen", 360);
        var shotFile = Field("shot-file", "oder vorhandenes Bild zum Schwärzen", 340, _lastShot);
        sp.Children.Add(Card(Section("Bildschirmfoto und Schwärzen", ScreenGrab.Available
                ? "Bereich mit der Maus aufziehen, ganzen Bildschirm oder das Trendo-Fenster aufnehmen – ohne Zusatzprogramm. Schwärzen übermalt die Stellen dauerhaft in einer Kopie."
                : "Nimmt das Trendo-Fenster oder den ganzen Bildschirm auf (Bildschirm braucht unter Linux ffmpeg). Schwärzen übermalt die Stellen dauerhaft in einer Kopie.",
            Line(Act("shot-area", "Bereich wählen", () => { _ = ShotAsync(V, pick: true); }),
                Act("shot-window", "Trendo-Fenster aufnehmen", () => Try(V, () => { var p = ShotPath(); SaveScreenshot(p); _lastShot = p; Say("Gespeichert: " + p, V); })),
                Act("shot-screen", "Ganzen Bildschirm aufnehmen", () =>
                {
                    if (ScreenGrab.Available || ScreenGrabOverride is not null) { _ = ShotAsync(V, pick: false); return; } // T-0731: Windows ohne ffmpeg
                    Try(V, () =>
                    {
                        if (ffmpeg is null) throw new InvalidOperationException("BLOCKIERT: Dafür fehlt ffmpeg. Unter „Zusatzprogramme“ kostenlos installieren.");
                        var p = ShotPath(); var a = FfmpegJobs.RecordArgs(OperatingSystem.IsWindows(), p, 1); a.RemoveRange(a.IndexOf("-t"), a.Count - a.IndexOf("-t")); a.AddRange(["-frames:v", "1", p]);
                        var r = Cli.Run(ffmpeg, a, timeoutMs: 20000); if (!r.Ok || !File.Exists(p)) throw new InvalidOperationException("Aufnahme hat nicht geklappt.");
                        _lastShot = p; Say("Gespeichert: " + p, V);
                    });
                })),
            Line(shotFile, shotAreas, Act("shot-redact", "Schwärzen", () => Try(V, () =>
            {
                var areas = (shotAreas.Text ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(s => s.Split(',').Select(x => int.Parse(x.Trim())).ToArray()).Where(a => a.Length == 4).Select(a => (a[0], a[1], a[2], a[3])).ToList();
                if (areas.Count == 0) throw new ArgumentException("Bitte mindestens einen Bereich angeben, z. B. 10,10,200,40.");
                Say("Geschwärzte Kopie: " + Path.GetFileName(ImageTools.Redact(UserBeside(Clean(shotFile)), areas)), V);
            }))))));

        var recSec = Field("rec-seconds", "Sekunden", 90, "30"); var recAudio = Field("rec-audio", "Tongerät (leer = ohne Ton)", 220);
        sp.Children.Add(Card(Section("Bildschirm aufnehmen", ffmpeg is null ? "Dafür fehlt ffmpeg. Unter „Zusatzprogramme“ kostenlos installieren." : "Nimmt den ganzen Bildschirm als MP4 auf und legt die Datei in den Projektordner.",
            Line(recSec, recAudio, Act("rec-start", "Aufnahme starten", () => Try(V, () =>
            {
                if (ffmpeg is null) throw new InvalidOperationException("Dafür fehlt ffmpeg.");
                var o = Path.Combine(WorkFolder("aufnahmen"), $"aufnahme-{DateTime.Now:yyyyMMdd-HHmmss}.mp4");
                var a = FfmpegJobs.RecordArgs(OperatingSystem.IsWindows(), o, int.TryParse(recSec.Text, out var s) ? s : 0, recAudio.Text);
                _ = Task.Run(() => { var r = Cli.Run(ffmpeg, a, timeoutMs: (s + 30) * 1000); _ui.Post(() => Say(r.Ok && File.Exists(o) ? "Aufnahme gespeichert: " + o : "Aufnahme hat nicht geklappt.", V)); });
                Say($"Aufnahme läuft {s} Sekunden …", V);
            }), true)))));

        var au = Field("audio-file", "Audiodatei"); var fmt = new ComboBox { Name = "audio-format", ItemsSource = FfmpegJobs.AudioFormats.Select(f => f.ToUpperInvariant()).ToList(), SelectedIndex = 0 };
        sp.Children.Add(Card(Section("Audio umwandeln", "MP3, OGG oder WAV. Die neue Datei liegt neben dem Original, ihre Prüfsumme steht im Protokoll.",
            Line(au, fmt, Act("audio-run", "Umwandeln", () => Try(V, () =>
            {
                if (ffmpeg is null) throw new InvalidOperationException("Dafür fehlt ffmpeg.");
                var (ok, msg, sha) = FfmpegJobs.ConvertAudio(ffmpeg, UserBeside(Clean(au)), FfmpegJobs.AudioFormats[Math.Max(0, fmt.SelectedIndex)], _core.Audit);
                Say(ok ? $"Fertig: {msg} (Prüfsumme {sha![..12]}…)" : msg, V);
            }))))));
        return AlltagPage("Bilder & Medien", sp);
    }

    /// <summary>Für Tests: statt des echten Desktops dieses Bild „aufnehmen“ (die Auswahl mit der Maus bleibt echt).</summary>
    public Func<ScreenGrab.Shot>? ScreenGrabOverride { get; set; }
    /// <summary>Wartezeit, bis Trendo sich vor der Aufnahme weggeklappt hat (Tests: 0).</summary>
    public int ShotHideDelayMs { get; set; } = 450;
    /// <summary>Offene Bereichsauswahl (für Tests).</summary>
    public ScreenAreaPicker? ScreenPickerOpen { get; private set; }
    /// <summary>Zuletzt gespeichertes Bildschirmfoto.</summary>
    public string? LastScreenshot => _lastShot;

    /// <summary>T-0731: Bildschirmfoto ohne ffmpeg – Trendo klappt sich weg, nimmt den Desktop auf (mit fremden Fenstern),
    /// lässt bei <paramref name="pick"/> einen Bereich mit der Maus aufziehen und speichert die PNG in „bildschirmfotos“.</summary>
    public async Task<string?> ShotAsync(string view, bool pick)
    {
        var prev = WindowState; ScreenGrab.Shot shot;
        try
        {
            if (ShotHideDelayMs > 0) { WindowState = WindowState.Minimized; await Task.Delay(ShotHideDelayMs); }
            // Sammelstand 0.9.104: im abgeschotteten Testmodus nie den echten Bildschirm aufnehmen – ein neutrales Testbild statt privater Fenster
            shot = (ScreenGrabOverride ?? (_opt.Isolated ? TestDesktop : ScreenGrab.Desktop))();
        }
        catch (Exception x) when (x is InvalidOperationException or ArgumentException)
        { WindowState = prev; Say("BLOCKIERT: " + x.Message, view); return null; }
        PixelRect? area = null;
        if (pick)
        {
            Say("Bereich mit der Maus aufziehen – Esc bricht ab.", view); // sichtbar im Hauptfenster, solange die Auswahl offen ist
            var picker = new ScreenAreaPicker(ScreenGrab.ToBitmap(shot), new PixelSize(shot.Width, shot.Height), new PixelPoint(shot.Left, shot.Top));
            ScreenPickerOpen = picker; picker.Show(); picker.Activate();
            area = await picker.Result; ScreenPickerOpen = null;
            if (area is null) { WindowState = prev; Activate(); Say("Abgebrochen – kein Bildschirmfoto gespeichert.", view); return null; }
        }
        WindowState = prev; Activate();
        try
        {
            var p = ScreenGrab.SavePng(shot, ShotPath(), area); _lastShot = p;
            _core.Audit.Append("app", "app.screenshot", $"{Path.GetFileName(p)} ({(area is { } r ? $"{r.Width}×{r.Height}" : $"{shot.Width}×{shot.Height}")})");
            Say("Gespeichert: " + p, view); return p;
        }
        catch (Exception x) when (x is IOException or UnauthorizedAccessException or ArgumentException) { Say("Speichern ging nicht: " + x.Message, view); return null; }
    }

    /// <summary>Neutrales Testbild (640 × 400, grau) für den abgeschotteten Testmodus.</summary>
    static ScreenGrab.Shot TestDesktop()
    {
        const int w = 640, h = 400; var px = new byte[w * h * 4];
        for (var i = 0; i < px.Length; i += 4) { px[i] = 0x40; px[i + 1] = 0x40; px[i + 2] = 0x40; px[i + 3] = 0xFF; }
        return new ScreenGrab.Shot(px, w, h, 0, 0);
    }

    private string ShotPath() => Path.Combine(WorkFolder("bildschirmfotos"), $"bildschirmfoto-{DateTime.Now:yyyyMMdd-HHmmssfff}.png");

    /// <summary>Für Tests: Ersatz für den kleinen Abspieler der Mediathek-Karte und des Weckers.</summary>
    public Func<IAudioOut>? SideAudioOverride { get; set; }
    /// <summary>Lautstärke des Wecktons in Prozent; ohne Angabe 100 – im abgeschotteten Testmodus 0, damit Testläufe nicht laut klingeln (der Weg bleibt echt).</summary>
    public int? AlarmVolume { get; set; }
    /// <summary>Was der kleine Abspieler gerade spielt (Mediathek oder Weckton) – null, wenn nichts.</summary>
    public string? SidePlaying { get; private set; }
    /// <summary>Weg des kleinen Abspielers: „eingebaut“ (ohne Zusatzprogramm), „mpv“ oder null.</summary>
    public string? SideAudioRoute => (_side as AutoAudio)?.Route;
    IAudioOut? _side;

    /// <summary>Kleiner Abspieler neben dem Musik-Player (T-0731 Gegenprüfung): MP3/WAV ohne Zusatzprogramm über <see cref="AutoAudio"/>,
    /// eigene Instanz, damit Mediathek-Klick und Wecker die Warteschlange des Musik-Players nicht verändern.</summary>
    IAudioOut SideAudio()
    {
        if (_side is not null) return _side;
        _side = SideAudioOverride?.Invoke() ?? new AutoAudio(() => MpvExe);
        _side.Ended += () => _ui.Post(() => SidePlaying = null);
        if (_side is IAudioFailure f) f.Failed += m => _ui.Post(() => { SidePlaying = null; Toast("⚠ " + m); });
        Closed += (_, _) => _side?.Dispose();
        return _side;
    }

    /// <summary>Mediathek-Klick (öffentlich für Tests): Musik spielt Trendo selbst (eingebaut bzw. mpv); was der eingebaute Weg nicht kann
    /// (Videos, Musikformate ohne mpv) öffnet wie bisher im Player mpv oder VLC, sonst im Windows-Programm – ehrlich als fremdes Programm.</summary>
    public void LibraryPlay(string file)
    {
        const string V = "alltag-bilder";
        if (MediaLibrary.KindOf(file) == "Musik")
            try
            {
                var a = SideAudio(); a.SetVolume(80); a.Load(file); SidePlaying = file;
                _core.Audit.Append("app", "media.play", Path.GetFileName(file));
                Say($"Spielt in Trendo: {Path.GetFileName(file)}", V); return;
            }
            catch (AudioBlockedException) { /* Format kann Trendo nicht selbst – wie bisher im fremden Player öffnen */ }
        if (!CanManageSoftware) { if (!OpenInOwnViewer(file)) { RefuseChildFile(file); Say(Rbac.NurErwachseneDatei, V); } return; } // T-0764 (7. Prüfrunde): nie über Windows
        var by = Play(file);
        Say(by is null ? $"Öffnet im Windows-Programm: {Path.GetFileName(file)}" : $"Öffnet im Player {by}: {Path.GetFileName(file)}", V);
    }

    /// <summary>Im fremden Player öffnen: mpv, sonst VLC, sonst das Windows-Programm (null). Liefert den Namen des Players.</summary>
    private string? Play(string file)
    {
        if (!CanManageSoftware || !Trendo.Core.MpvSafe.TargetAllowed(file)) { Launch(file); return null; } // Kinder: Trendos eigener Betrachter
        var shots = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Trendo"); // 10. Prüfrunde: Bildschirmfotos dorthin
        var p = MediaLibrary.Player(file, ToolPath("mpv"), Cli.Find("vlc"), shots);
        if (p is { } x) { if (x.Args.Any(a => a.StartsWith("--screenshot-directory=", StringComparison.Ordinal))) Directory.CreateDirectory(shots); var work = Trendo.Core.MpvSafe.WorkDir(); Trendo.Core.MpvSafe.HoldUntilExit(x.Args, System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(x.Exe, x.Args) { UseShellExecute = false, WorkingDirectory = work }), work); /* MpvSafe.WorkDir() */ /* 8./9. Prüfrunde: alle Argumente (MpvSafe), Tastendatei gesperrt bis Ende */ _core.Audit.Append("app", "media.play", Path.GetFileName(file)); return Path.GetFileNameWithoutExtension(x.Exe); }
        Launch(file); return null;
    }

    // ---------- Zeit & Kalender ----------
    private Control AlltagTimeView()
    {
        var sp = new StackPanel { Spacing = 10 };
        const string V = "alltag-zeit";
        var now = DateTime.Now;

        var wx = new TextBlock { Name = "weather", Text = _weather.Length > 0 ? _weather : "Wetter: nicht geladen", Foreground = Muted, FontSize = 11 };
        var lat = Field("wx-lat", "Breite, z. B. 52,52", 110, "52,52"); var lon = Field("wx-lon", "Länge, z. B. 13,40", 110, "13,40");
        sp.Children.Add(Card(Section("Uhr und Wetter", "Wetter ist freiwillig und kommt nur nach Klick aus dem Internet (Open-Meteo, kostenlos, ohne Konto). Ohne Internet funktioniert alles andere weiter.",
            P(now.ToString("dddd, dd. MMMM yyyy · HH:mm", De), Text, 14), Line(lat, lon, Act("wx-load", "Wetter laden", () => _ = LoadWeather(lat.Text, lon.Text)), wx))));

        var fu = Focus.Until(now);
        sp.Children.Add(Card(Section("Fokus", "Während des Fokus holt sich Trendo nicht nach vorn – Erinnerungen werden nur still notiert. Nach Ablauf ist alles automatisch wieder normal.",
            fu is { } u ? Line(P($"Fokus läuft bis {u:HH:mm} Uhr.", Text), Act("focus-stop", "Beenden", () => { Focus.Stop(); Show(V); }))
                        : Line(Act("focus-25", "25 Minuten", () => { Focus.Start(TimeSpan.FromMinutes(25), DateTime.Now); Show(V); }, true), Act("focus-60", "1 Stunde", () => { Focus.Start(TimeSpan.FromHours(1), DateTime.Now); Show(V); })))));

        var swText = new TextBlock { Name = "sw-time", Foreground = Text, FontSize = 18, Text = SwNow().ToString(@"hh\:mm\:ss\.f") };
        sp.Children.Add(Card(Section("Stoppuhr", "Misst die Zeit, auch wenn du die Seite wechselst.", Line(swText,
            Act("sw-start", _swStart is null ? "Start" : "Pause", () => { if (_swStart is null) _swStart = DateTime.Now; else { _swAcc += DateTime.Now - _swStart.Value; _swStart = null; } Show(V); }, true),
            Act("sw-reset", "Zurücksetzen", () => { _swStart = null; _swAcc = TimeSpan.Zero; Show(V); })))));

        var rd = Field("rem-when", "Wann? TT.MM.JJJJ HH:MM oder Minuten", 230); var rt = Field("rem-text", "Woran erinnern?", 260);
        var rl = new StackPanel { Spacing = 2 };
        var ri = 0;
        foreach (var r in Erinnerungen.All().Where(r => !r.Done)) { var id = r.Id; rl.Children.Add(Row(P($"{r.At:dd.MM. HH:mm} – {r.Text}", Text, 11.5), Act($"rem-del-{ri++}", "Löschen", () => { Erinnerungen.Delete(id); Show(V); }))); }
        sp.Children.Add(Card(Section("Erinnerungen", "Trendo meldet sich zur eingestellten Zeit (auf die Sekunde, solange Trendo läuft).",
            Line(rd, rt, Act("rem-add", "Erinnern", () => Try(V, () =>
            {
                var w = Clean(rd);
                DateTime at = int.TryParse(w, out var min) ? DateTime.Now.AddMinutes(min) : DateTime.TryParseExact(w, "dd.MM.yyyy HH:mm", De, System.Globalization.DateTimeStyles.None, out var d) ? d : throw new ArgumentException("Zeit bitte als Minuten (z. B. 15) oder TT.MM.JJJJ HH:MM.");
                if (string.IsNullOrWhiteSpace(rt.Text)) throw new ArgumentException("Bitte schreib dazu, woran erinnert werden soll.");
                Erinnerungen.Add(at, rt.Text); Say($"Erinnerung um {at:HH:mm} Uhr gespeichert.", V);
            }), true)), rl)));

        var cd = Field("cal-date", "TT.MM.JJJJ HH:MM", 150); var cl = Field("cal-len", "Dauer (Min.)", 100, "60"); var ct = Field("cal-title", "Termin", 220); var co = Field("cal-place", "Ort (optional)", 160);
        var cf = Field("cal-file", "ICS-Datei zum Einlesen", 300);
        var list = new StackPanel { Spacing = 2 }; var ci = 0;
        foreach (var e in Cal.All().Where(e => e.End >= DateTime.Today).Take(20)) { var uid = e.Uid; list.Children.Add(Row(P($"{e.Start:ddd dd.MM. HH:mm} – {e.Title}{(e.Location.Length > 0 ? " (" + e.Location + ")" : "")}", Text, 11.5), Act($"cal-del-{ci++}", "Löschen", () => { Cal.Delete(uid); Show(V); }))); }
        if (ci == 0) list.Children.Add(P("Keine anstehenden Termine."));
        sp.Children.Add(Card(Section("Kalender", "Deine Termine bleiben auf diesem Rechner. Als ICS-Datei kannst du sie mit Outlook, Google oder dem Handy austauschen.",
            Line(cd, cl, ct, co, Act("cal-add", "Eintragen", () => Try(V, () =>
            {
                if (!DateTime.TryParseExact(Clean(cd), "dd.MM.yyyy HH:mm", De, System.Globalization.DateTimeStyles.None, out var s)) throw new ArgumentException("Datum bitte als TT.MM.JJJJ HH:MM.");
                if (string.IsNullOrWhiteSpace(ct.Text)) throw new ArgumentException("Bitte einen Titel eintragen.");
                Cal.Add(new(Guid.NewGuid().ToString("N"), s, s.AddMinutes(int.TryParse(cl.Text, out var m) ? m : 60), ct.Text.Trim(), co.Text?.Trim() ?? "")); Show(V);
            }), true)),
            Line(cf, Act("cal-import", "Einlesen", () => Try(V, () => Say($"{Cal.ImportFile(Clean(cf))} Termine eingelesen.", V))),
                Act("cal-export", "Als ICS speichern", () => Try(V, () => { var f = ExportFrei(Path.Combine(WorkFolder("kalender"), "termine.ics")); Cal.ExportFile(f); Say("Gespeichert: " + f, V); }))), list)));
        return AlltagPage("Zeit & Kalender", sp);
    }

    private TimeSpan SwNow() => _swAcc + (_swStart is { } s ? DateTime.Now - s : TimeSpan.Zero);

    private async Task LoadWeather(string? lat, string? lon)
    {
        if (_core.Offline) { _weather = "Offline-Modus: Wetter wird nicht geladen."; Show("alltag-zeit"); return; }
        if (!double.TryParse(lat, System.Globalization.NumberStyles.Float, De, out var la) || !double.TryParse(lon, System.Globalization.NumberStyles.Float, De, out var lo)) { _weather = "Bitte Breite und Länge als Zahl eingeben."; Show("alltag-zeit"); return; }
        _weather = "Wetter wird geladen …"; Show("alltag-zeit");
        try { using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) }; _weather = "Wetter: " + (Weather.Parse(await http.GetStringAsync(Weather.Url(la, lo))) ?? "keine Daten"); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException) { _weather = "Wetter gerade nicht erreichbar."; }
        Show("alltag-zeit");
    }

    // ---------- Kleine Helfer ----------
    private Control AlltagHelperView()
    {
        var sp = new StackPanel { Spacing = 10 };
        const string V = "alltag-helfer";
        MetricsSnapshot m; lock (_metrics) m = _metrics.Sample();
        long? free = null; try { free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(_core.DataRoot))!).AvailableFreeSpace; } catch (Exception) { }
        var warn = ResourceWarn.Check(m.RamPercent, free);
        sp.Children.Add(Card(Section("Hinweise zum Rechner", "Trendo warnt nur – es schließt oder löscht nichts von selbst.",
            warn.Count == 0 ? P("Alles im grünen Bereich.", Text) : new StackPanel { Name = "res-warn", Children = { P(string.Join("\n", warn), SchriftFarbe("#F97316")) } })));

        var clips = new StackPanel { Spacing = 2 }; var i = 0;
        foreach (var c in Clips.All())
        {
            var idx = i; var text = c;
            clips.Children.Add(Row(P(c.Length > 90 ? c[..90] + " …" : c, Text, 11.5), Line(Act($"clip-copy-{idx}", "Kopieren", async () => { if (Clipboard is { } cb) await cb.SetTextAsync(text); }), Act($"clip-del-{idx}", "Löschen", () => { Clips.Delete(idx); Show(V); }))));
            i++;
        }
        if (i == 0) clips.Children.Add(P("Noch nichts gemerkt."));
        var manual = Field("clip-add-text", "Text, den du dir merken willst", 340);
        sp.Children.Add(Card(Section("Zwischenablage-Verlauf", "Bis zu 50 Texte, nur auf diesem Rechner. Passwörter und Schlüssel werden nie gespeichert.",
            Line(Act("clip-grab", "Aktuelle Zwischenablage merken", async () => { var t = Clipboard is { } cb ? await cb.TryGetTextAsync() : null; Say(t is not null && Clips.Add(t) ? "Gemerkt." : "Nicht gemerkt (leer oder sieht wie ein Passwort aus).", V); }, true),
                manual, Act("clip-add", "Merken", () => Say(string.IsNullOrWhiteSpace(manual.Text) ? "Bitte zuerst einen Text zum Merken eintragen." : Clips.Add(manual.Text) ? $"Gemerkt: „{(manual.Text.Length > 30 ? manual.Text[..30] + "…" : manual.Text)}“." : "Nicht gemerkt – das sieht wie ein Passwort aus.", V)), Act("clip-clear", "Alles löschen", () => { Clips.Clear(); Show(V); })), clips)));

        var uv = Field("unit-value", "Wert", 100, "1"); var units = Units.All.ToList();
        var uf = new ComboBox { Name = "unit-from", ItemsSource = units, SelectedItem = "km" }; var ut = new ComboBox { Name = "unit-to", ItemsSource = units, SelectedItem = "meile" };
        var uo = new TextBlock { Name = "unit-result", Foreground = Text, FontSize = 14 };
        var rate = Field("cur-rate", "Kurs, z. B. 1 € = 1,08 $", 160); var amt = Field("cur-amount", "Betrag", 100);
        sp.Children.Add(Card(Section("Einheiten umrechnen", "Länge, Gewicht, Volumen, Fläche, Tempo, Temperatur, Zeit, Energie, Leistung, Druck, Datenmengen und Winkel. Für Geld trägst du den Kurs selbst ein – Trendo holt keine Kurse aus dem Internet.",
            Line(uv, uf, P("in"), ut, Act("unit-run", "Umrechnen", () => Try(V, () => { var v = (double)Finance.ParseAmount(Clean(uv)); uo.Text = $"= {Calc.Format(Units.Convert(v, (string)uf.SelectedItem!, (string)ut.SelectedItem!))} {ut.SelectedItem}" + ZahlLesart(Clean(uv), "Wert"); })), uo),
            Line(amt, P("×"), rate, Act("cur-run", "Geld umrechnen", () => Try(V, () => uo.Text = "= " + Calc.Format(Units.Currency((double)Finance.ParseAmount(Need(amt, "den Betrag")), (double)Finance.ParseAmount(Need(rate, "den Kurs")))) + ZahlLesart(Need(amt, "den Betrag"), "Betrag") + ZahlLesart(Need(rate, "den Kurs"), "Kurs")))))));

        var hex = Field("color-hex", "#2F86F6", 120); var co = new TextBlock { Name = "color-result", Foreground = Text };
        var pf = Field("color-file", "Bild für die Pipette", 260); var px = Field("color-xy", "x,y", 90);
        void ShowColor((byte R, byte G, byte B) c) { var (h, s, l) = Trendo.Core.Sys.Colors.Hsl(c.R, c.G, c.B); co.Text = $"{Trendo.Core.Sys.Colors.Hex(c.R, c.G, c.B)} · {Trendo.Core.Sys.Colors.Rgb(c.R, c.G, c.B)} · Farbton {h}°, Sättigung {s} %, Helligkeit {l} %"; hex.Text = Trendo.Core.Sys.Colors.Hex(c.R, c.G, c.B); }
        sp.Children.Add(Card(Section("Farben", "Farbcode umrechnen oder mit der Pipette eine Stelle in einem Bild (z. B. Bildschirmfoto) auslesen. Der Wert landet in der Zwischenablage.",
            Line(hex, Act("color-run", "Umrechnen", () => Try(V, () => ShowColor(Trendo.Core.Sys.Colors.ParseHex(hex.Text ?? "")))),
                Act("color-copy", "Kopieren", async () => { var t = hex.Text?.Trim() ?? ""; if (t.Length == 0) { Say("Bitte zuerst einen Farbcode eintragen.", V); return; } if (Clipboard is { } cb) await cb.SetTextAsync(t); Say($"Kopiert: {t}", V); })),
            Line(pf, px, Act("color-pick", "Pipette", () => Try(V, () => { var file = Need(pf, "ein Bild für die Pipette"); var xy = Need(px, "die Stelle als x,y").Split(',').Select(int.Parse).ToArray(); if (xy.Length != 2) throw new ArgumentException("Stelle bitte als x,y."); ShowColor(ImageTools.ColorAt(file, xy[0], xy[1])); }))), co)));
        return AlltagPage("Kleine Helfer", sp);
    }

    private Button Act(string name, string label, Func<Task> click, bool primary = false)
    {
        var b = new Button { Name = name, Content = label, FontSize = 11.5, Padding = new Avalonia.Thickness(10, 3), Background = primary ? Accent : Avalonia.Media.Brushes.Transparent }; // null wäre per Maus nicht anklickbar, Transparent sieht gleich aus
        b.Click += async (_, _) => await click();
        return b;
    }
}
