using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Trendo.Core;
using Trendo.Core.Karten;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Sys;

namespace Trendo.App;

/// <summary>T-0828b (STUDIO-PHOTOS-01): Arbeitsfläche „Fotos verwalten“ – Bibliothek mit Ordnerbaum, Alben und Zeitachse links, Vorschau-Raster oder Lupe in der Mitte,
/// Aufnahmedaten und Bewertung rechts (<c>MainWindow.FotoInfos.cs</c>); dazu ähnliche Fotos, Karte und das bisherige Einsortieren als eigener Bereich.
/// Vorbild nur im Bedienkonzept: digiKam, Lightroom Classic (Clean-Room). Sterne, Farbmarken und Schlagwörter stehen in der Seitendatei (<see cref="PhotoXmp"/>), nie im Foto.</summary>
public partial class MainWindow
{
    /// <summary>Zustand der Bibliothek zum offenen Dokument (überlebt das Neuzeichnen der Seite).</summary>
    sealed class FotoStand(string docId, string view)
    {
        public string DocId { get; } = docId;
        public string View = view;
        public List<PhotoItem>? Items; public string Loaded = ""; public bool Loading; public int Progress; public CancellationTokenSource? Cts;
        public readonly HashSet<string> Sel = new(StringComparer.OrdinalIgnoreCase);
        public string? Current, Lupe; public double Offset, Tile = 170;
        public PhotoFilter Filter = new(); public string Scope = "alle", Sort = "neu";
        public List<List<PhotoItem>>? Groups; public int Limit = PhotoPrint.Default; public string? Searching;
        public bool AskTrash; public string Note = "";
        public readonly List<FotoSchritt> Undo = [];
        /// <summary>Offene Schreibaufträge insgesamt und je Foto; erst wenn der letzte eines Fotos fertig ist, gilt, was in der Seitendatei steht.</summary>
        public int Writes; public readonly Dictionary<string, int> Open4 = new(StringComparer.OrdinalIgnoreCase); public readonly Dictionary<string, string> Failed = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>Was beim letzten Einlesen fehlte und warum.</summary>
        public PhotoReport Report = new();
        /// <summary>Seit Beginn des Einlesens geänderte Fotos – das Einlesen kann noch den alten Stand gesehen haben.</summary>
        public readonly HashSet<string> Marked = new(StringComparer.OrdinalIgnoreCase);
        public readonly HashSet<string> Open = new(StringComparer.OrdinalIgnoreCase) { "kopf:ordner", "kopf:alben", "kopf:zeit" };
        public bool OpenSet; public bool? Left, Right; public readonly MapViewState Map = new();
    }

    /// <summary>Ein Schritt für „Rückgängig“. Die Liste füllt der Hintergrund, sobald die Seitendateien geschrieben sind.</summary>
    sealed class FotoSchritt(string label, List<string> photos) { public string Label { get; } = label; public List<string> Photos { get; } = photos; public List<PhotoXmp.Step> Done { get; init; } = []; }

    /// <summary>Bedienelemente der gerade gezeigten Bibliothek – damit Auswahl und Sterne nur das Nötige neu zeichnen.</summary>
    sealed class FotoSicht
    {
        public required ProgramDocument Doc; public required FotoStand S; public required Grid Work;
        public FotoRaster? Raster; public ScrollViewer? Roller; public Border? Info; public TextBlock? Count, Note, LupeText; public Button? UndoBtn, FilterOff;
        public Panel? Empty; public Grid? Center; public WrapPanel? LeftFoot; public Control? LeftPane, RightPane;
        public FotoLupe? Lupe; public Border? LupeBox; public volatile int LupeTicket; public Bitmap? LupeBmp;
    }

    FotoStand? _fv; FotoSicht? _fvSicht; FotoBilder? _fvBilder;
    FotoBilder FvBilder { get { if (_fvBilder is null) { _fvBilder = new(); Closed += (_, _) => { _fv?.Cts?.Cancel(); _fvBilder?.Dispose(); _fvDisk.Wait(TimeSpan.FromSeconds(10)); }; } return _fvBilder; } } // Sterne kurz vor dem Schließen gehen nicht verloren
    /// <summary>T-0828e: Seitendateien werden nacheinander im Hintergrund geschrieben – diese Aufgabe endet mit dem letzten Auftrag und wirft nie.</summary>
    Task _fvDisk = Task.CompletedTask;
    readonly NurLetzte _fvLupeArbeit = new(), _fvMassArbeit = new();
    PhotoLibrary FvLibrary => new(_core.DataRoot);

    // ---------- Einblick für Tests und Messung ----------
    public FotoRaster? FotosRaster => _fvSicht?.Raster;
    public FotoLupe? FotosLupe => _fvSicht is { LupeBox.IsVisible: true } s ? s.Lupe : null;
    public IReadOnlyList<PhotoItem> FotosGeladen => _fv is { Loading: false, Items: { } l } ? l : [];
    public bool FotosBeschaeftigt => _fv is { } s && (s.Loading || s.Searching is not null || s.Writes > 0);
    public bool FotosSchreiben => _fv is { Writes: > 0 };
    /// <summary>Tests: Dekodieren für die Lupe und Fingerabdruck nachbilden (null = echt).</summary>
    public static Func<string, int, Bitmap?>? FotosDecodeOverride { get; set; }
    public static Func<string, PhotoPrint?>? FotosPrintOverride { get; set; }
    public int FotosGruppen => _fv?.Groups?.Count ?? 0;
    public string FotosHinweis => _fv?.Note ?? "";
    public long FotosVorschauBytes => _fvBilder?.CachedBytes ?? 0;

    static readonly (string Id, string Label, string Tip)[] FotoAnsichten =
    [
        ("bibliothek", "Bibliothek", "Alle Fotos deiner Ordner ansehen, bewerten und filtern"), ("aehnlich", "Ähnliche", "Ähnliche und doppelte Fotos nebeneinander"),
        ("karte", "Karte", "Fotos mit Aufnahmeort auf der Karte"), ("einsortieren", "Einsortieren", "Fotos nach Aufnahmedatum in Ordner kopieren oder verschieben – mit Probelauf"),
    ];

    static JsonObject PhotosLibraryDoc() { var o = PhotosDoc(); o["view"] = "bibliothek"; o["folders"] = new JsonArray(); return o; }

    /// <summary>Ordner der Bibliothek. Nur vorhandene lokale Ordner – eine fremde Projektdatei darf keine Netzwerkfreigabe öffnen.</summary>
    static List<string> FvFolders(ProgramDocument d) => d.List("folders").Select(Js).Where(KreativSafe.LocalDir).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Ordner, die in der Bibliothek stehen, aber gerade fehlen (Stick abgezogen, Ordner verschoben). Netzpfade werden nicht angefasst, nur genannt.</summary>
    static List<string> FvFehlen(ProgramDocument d) => d.List("folders").Select(Js).Where(f => f.Length > 0 && !KreativSafe.LocalDir(f)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    static T? FvFind<T>(Control? root, string name) where T : Control => root?.GetLogicalDescendants().OfType<T>().FirstOrDefault(c => c.Name == name);

    FotoStand FvStand(ProgramDocument d)
    {
        if (_fv is { } have && have.DocId == d.Id) return have;
        _fv?.Cts?.Cancel();
        // ältere Dokumente kennen nur das Einsortieren und öffnen weiter dort
        return _fv = new(d.Id, d.Text("view") is { Length: > 0 } v && FotoAnsichten.Any(a => a.Id == v) ? v : "einsortieren");
    }

    /// <summary>Bereich wechseln (Reiter oben, Menü).</summary>
    public void FotosAnsicht(string view)
    {
        if (ProgramActive(PhotosKey) is not { } d) return;
        var s = FvStand(d); s.View = view; s.Lupe = null; s.Offset = 0; s.AskTrash = false;
        FvSichtWeg(merken: false); Show(PhotosKey);
    }

    // ---------- Laden ----------

    public async Task FotosLaden(ProgramDocument d)
    {
        var s = FvStand(d); var folders = FvFolders(d);
        s.Cts?.Cancel(); var cts = s.Cts = new CancellationTokenSource();
        s.Loaded = string.Join("|", folders); s.Groups = null; s.Searching = null; s.Report = new();
        if (folders.Count == 0) { s.Items = []; s.Loading = false; return; }
        s.Loading = true; s.Progress = 0; s.Marked.Clear();
        try
        {
            var lib = FvLibrary;
            var melder = new Melder(n => _ui.Post(() => { s.Progress = n; if (s.Loading && _fvSicht is { } v && v.S == s) FvZahl(v); }));
            var offen = _fvDisk; var report = new PhotoReport(); var before = s.Items;
            var items = await Task.Run(() => { offen.Wait(cts.Token); return lib.Scan(folders, melder, cts.Token, report: report); });
            if (cts.IsCancellationRequested) return;
            if (before is not null && s.Marked.Count > 0) { var by = before.Where(p => s.Marked.Contains(p.Path)).ToDictionary(p => p.Path, StringComparer.OrdinalIgnoreCase); foreach (var p in items) if (by.TryGetValue(p.Path, out var o)) { p.Mark = o.Mark; p.MarkProblem = o.MarkProblem; } } // während des Lesens bewertet
            s.Items = items; s.Report = report;
            if (items.Count == PhotoLibrary.Max) s.Note = $"Es werden höchstens {PhotoLibrary.Max:N0} Fotos gezeigt. Nimm einzelne Unterordner auf, um alle zu sehen.";
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { if (cts.IsCancellationRequested) return; s.Items = []; s.Note = "Die Ordner ließen sich nicht lesen: " + FriendlyError.Say(e); _core.Audit.Append("app", "fotos.einlesen.fehler", e.GetType().Name); } // auch Unerwartetes: sonst bliebe „werden gelesen“ stehen
        finally { if (s.Cts == cts) s.Loading = false; }
        if (_fv == s && CurrentView == PhotosKey) Show(PhotosKey);
    }

    sealed class Melder(Action<int> go) : IProgress<int> { public void Report(int value) => go(value); }

    async Task FvOrdnerHinzufuegen(ProgramDocument d, string? path = null)
    {
        path ??= await PickFolderPath("Ordner mit Fotos"); if (path is null) return;
        ProgramRun(PhotosKey, () =>
        {
            if (!KreativSafe.LocalDir(path)) throw new ArgumentException("Bitte wähle einen Ordner auf diesem PC.");
            var s = FvStand(d); s.View = "bibliothek"; s.Scope = "alle"; s.Offset = 0;
            if (d.List("folders").Select(Js).Contains(path, StringComparer.OrdinalIgnoreCase)) { s.Note = "Dieser Ordner ist schon in der Bibliothek."; return; }
            d.Edit("Ordner hinzugefügt", x => { if (x["folders"] is not JsonArray a) x["folders"] = a = []; a.Add(path); });
        });
    }

    void FvNoteZeigen()
    {
        if (_fvSicht is not { Note: { } n, UndoBtn: { } u } v) return;
        n.Text = v.S.Note; u.IsVisible = v.S.Undo.Count > 0;
        if (v.S.Undo.Count > 0) ToolTip.SetTip(u, "Rückgängig: " + v.S.Undo[^1].Label + " (Strg+Z)");
    }

    // ---------- Aufbau ----------

    Control FotosArbeitsflaeche(ProgramDocument d)
    {
        var s = FvStand(d); FvSichtWeg();
        var work = new Grid { Name = "fv-work", RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 8 };
        WorkSurface.SetKind(work, "Fotobibliothek mit Ordnerbaum, Zeitachse, Vorschau-Raster, Lupe und Bewertung (wie digiKam, Lightroom)");
        var v = _fvSicht = new FotoSicht { Doc = d, S = s, Work = work };
        if (s.View != "einsortieren" && s.Loaded != string.Join("|", FvFolders(d))) _ = FotosLaden(d);
        work.Children.Add(FvKopf(v));
        Control body = s.View switch { "einsortieren" => FvEinsortieren(d), "karte" => FvKarte(v), _ => FvBibliothek(v) };
        Grid.SetRow(body, 1); work.Children.Add(body);
        work.KeyDown += (_, e) => FvTaste(v, e);
        if (v.Raster is not null)
        {
            FvListe(v, s.Offset);
            if (s.Lupe is { } open) { if (v.Raster.Photos.FirstOrDefault(p => p.Path == open) is { } lp) FvLupe(v, lp); else if (!s.Loading) s.Lupe = null; }
        }
        return work;
    }

    /// <summary>Alte Ansicht loslassen: Rollposition merken, das große Bild freigeben.</summary>
    void FvSichtWeg(bool merken = true)
    {
        if (_fvSicht is not { } v) return;
        if (merken && v.Roller is { Bounds.Height: > 0 } r && !v.S.Loading) v.S.Offset = r.Offset.Y;
        v.LupeTicket++; v.Lupe?.Set(null, 0); v.LupeBmp?.Dispose(); v.LupeBmp = null; _fvSicht = null;
    }

    Control FvKopf(FotoSicht v)
    {
        var s = v.S; var d = v.Doc; var tabs = new StackPanel { Name = "fv-views", Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (var (id, label, tip) in FotoAnsichten)
        {
            var on = s.View == id; var b = Act("fv-view-" + id, label, () => FotosAnsicht(id)); b.Margin = default; b.FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal;
            if (on) { QuietGold(b); AutomationProperties.SetItemStatus(b, "gewählt"); }
            ToolTip.SetTip(b, tip); tabs.Children.Add(b);
        }
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, HorizontalAlignment = HorizontalAlignment.Right };
        void R(Button b, string tip) { b.Margin = default; ToolTip.SetTip(b, tip); right.Children.Add(b); }
        if (s.View != "einsortieren" && d.List("folders").Count > 0) // „Ordner hinzufügen …“ steht schon in der Kopfzeile der Hülle
        {
            var reload = Act("fv-reload", "Neu einlesen", () => FvNeuEinlesen(d)); reload.IsEnabled = !s.Loading; R(reload, "Ordner neu lesen (F5)");
            if (s.View != "karte")
            {
                R(SimpleWords.Named(Act("fv-left", "◧", () => { s.Left = !(v.LeftPane?.IsVisible ?? true); FvRaender(v); }), "Ordner und Zeitachse ein- oder ausblenden"), "Ordner und Zeitachse ein- oder ausblenden");
                R(SimpleWords.Named(Act("fv-right", "◨", () => { s.Right = !(v.RightPane?.IsVisible ?? true); FvRaender(v); }), "Infos und Bewertung ein- oder ausblenden"), "Infos und Bewertung ein- oder ausblenden");
            }
        }
        return new Grid { Name = "fv-head", ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8, Children = { tabs, Pos(right, 1) } };
    }

    void FvNeuEinlesen(ProgramDocument d) { var s = FvStand(d); if (s.Loading) return; s.Loaded = "?"; s.Note = ""; _fvBilder?.ForgetFailed(); Show(PhotosKey); }

    /// <summary>T-0828e: sagt, welche Ordner und Fotos fehlen und warum – sonst sieht die Bibliothek vollständig aus, obwohl der Stick nicht steckt.</summary>
    Control? FvFehlt(ProgramDocument d, FotoStand s)
    {
        var missing = FvFehlen(d); var r = s.Loading ? new PhotoReport() : s.Report; if (missing.Count == 0 && r.IsEmpty) return null;
        var lines = new List<string>(); var all = new List<string>();
        static string Namen(IReadOnlyList<string> l, int total) => string.Join(", ", l.Take(3).Select(x => $"„{x}“")) + (total > 3 ? $" und {total - 3} weitere" : "");
        if (missing.Count > 0) { lines.Add($"Nicht erreichbar: {Namen(missing, missing.Count)}. Steck das Laufwerk an und wähle „Neu einlesen“."); all.AddRange(missing); }
        foreach (var g in r.Photos.GroupBy(x => x.Reason).OrderByDescending(g => g.Count()))
            lines.Add($"{g.Count():N0} {(g.Count() == 1 ? "Foto fehlt" : "Fotos fehlen")} hier ({g.Key}): {Namen(g.Select(x => Path.GetFileName(x.Path)).ToList(), g.Count())}");
        foreach (var g in r.Folders.GroupBy(x => x.Reason))
            lines.Add($"{g.Count():N0} {(g.Count() == 1 ? "Ordner fehlt" : "Ordner fehlen")} hier ({g.Key}): {Namen(g.Select(x => x.Path).ToList(), g.Count())}");
        all.AddRange(r.Photos.Select(x => $"{x.Path} ({x.Reason})")); all.AddRange(r.Folders.Select(x => $"{x.Path} ({x.Reason})"));
        var text = new TextBlock { Name = "fv-problems-text", Text = string.Join("\n", lines), Foreground = Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, MaxLines = 6, TextTrimming = TextTrimming.CharacterEllipsis };
        ToolTip.SetTip(text, string.Join("\n", all.Take(25)) + (all.Count > 25 ? $"\n… und {all.Count - 25} weitere" : "")); AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
        var off = new WrapPanel { ItemSpacing = 6, LineSpacing = 4 }; var i = 0;
        foreach (var f in missing.Take(3))
        {
            var b = Act("fv-missing-remove-" + i++, $"„{(Path.GetFileName(Path.TrimEndingDirectorySeparator(f)) is { Length: > 0 } n ? n : f)}“ aus der Bibliothek nehmen", () => ProgramRun(PhotosKey, () => FvOrdnerWeg(d, s, f))); b.Margin = default; b.Padding = new Thickness(8, 3); ToolTip.SetTip(b, f + "\nNur der Eintrag in der Bibliothek verschwindet."); off.Children.Add(b);
        }
        var sp = new StackPanel { Spacing = 5, Children = { text } }; if (off.Children.Count > 0) sp.Children.Add(off);
        return new Border { Name = "fv-problems", Background = Brush.Parse("#33F59E0B"), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6), Margin = new Thickness(0, 0, 0, 6), Child = sp };
    }

    static void FvOrdnerWeg(ProgramDocument d, FotoStand s, string root)
    {
        s.Scope = "alle"; d.Edit("Ordner aus der Bibliothek genommen", x => { if (x["folders"] is JsonArray a) foreach (var n in a.Where(n => Js(n).Equals(root, StringComparison.OrdinalIgnoreCase)).ToList()) a.Remove(n); });
        s.Note = $"„{Path.GetFileName(Path.TrimEndingDirectorySeparator(root))}“ ist nicht mehr in der Bibliothek. Die Fotos sind unverändert da.";
    }

    Control FvBibliothek(FotoSicht v)
    {
        var s = v.S; var d = v.Doc;
        var fehlt = FvFehlt(d, s);
        if (FvFolders(d).Count == 0) return fehlt is null ? FvLeer(d) : new DockPanel { Children = { Dk(fehlt, Avalonia.Controls.Dock.Top), FvLeer(d) } };
        var colors = new FotoFarben(Text, Muted, Brush.Parse(C("#FF222327", "#FFF1F1F3")), Brush.Parse(C("#FF3D341C", "#FFF6E9BF")), Accent, Edge, Brush.Parse(C("#F2C94C", "#7A5B00")));
        var raster = v.Raster = new FotoRaster(FvBilder, colors, s.Sel) { Name = "fv-grid", TileSize = s.Tile };
        raster.Opened += p => FvLupe(v, p);
        raster.SelectionChanged += () => { s.Current = raster.Current?.Path; s.AskTrash = false; FvZahl(v); FvInfo(v); };
        raster.ContextMenu = FvMenue(v);
        var roller = v.Roller = new ScrollViewer { Name = "fv-scroll", Content = raster, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Visible, Padding = new Thickness(0, 0, 14, 0), Focusable = false };
        v.Empty = new Panel { Name = "fv-empty", IsVisible = false };
        var filter = s.View == "aehnlich" ? FvAehnlichLeiste(v) : FvFilterLeiste(v);
        var foot = FvFuss(v);
        v.Center = new Grid { Name = "fv-center", RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 6, Children = { filter, roller, v.Empty, foot } };
        Grid.SetRow(roller, 1); Grid.SetRow(v.Empty, 1); Grid.SetRow(foot, 2);
        FvLupeBauen(v); Grid.SetRowSpan(v.LupeBox!, 2); v.Center.Children.Add(v.LupeBox!); // die Fußzeile mit Meldung und „Rückgängig“ bleibt sichtbar
        var left = v.LeftPane = FvLinks(v);
        v.Info = new Border { Name = "fv-info", Margin = new Thickness(0, 0, 12, 0) };
        var right = v.RightPane = new Border { Name = "fv-right-pane", Width = 280, Margin = new Thickness(10, 0, 0, 0), Padding = new Thickness(10, 0, 0, 0), BorderBrush = Edge, BorderThickness = new Thickness(1, 0, 0, 0),
            Child = new ScrollViewer { Content = v.Info, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } };
        var body = new Grid { Name = "fv-body", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Children = { left, Pos(v.Center, 1), Pos(right, 2) } };
        body.SizeChanged += (_, _) => FvRaender(v); FvRaender(v);
        return fehlt is null ? body : new DockPanel { Children = { Dk(fehlt, Avalonia.Controls.Dock.Top), body } };
    }

    /// <summary>Schmales Fenster: erst die Infos, dann der Baum weichen dem Raster. Was die Person selbst ein- oder ausblendet, gilt.</summary>
    static void FvRaender(FotoSicht v)
    {
        var w = v.Work.Bounds.Width; if (w <= 0) w = 1200;
        if (v.LeftPane is { } l) l.IsVisible = v.S.Left ?? w >= 640;
        if (v.RightPane is { } r) r.IsVisible = v.S.Right ?? w >= 980;
    }

    Control FvLeer(ProgramDocument d)
    {
        var add = Act("fv-first-add", "Ordner wählen …", () => _ = FvOrdnerHinzufuegen(d), true); var pics = Act("fv-first-pictures", "Meinen Ordner „Bilder“ nehmen", () => _ = FvOrdnerHinzufuegen(d, UserFolder(Environment.SpecialFolder.MyPictures)));
        add.FontSize = pics.FontSize = 13.5; add.Padding = pics.Padding = new Thickness(16, 8); add.Margin = pics.Margin = default;
        return new StackPanel { Name = "fv-start", Spacing = 12, MaxWidth = 520, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Children = {
            new TextBlock { Text = "Wo liegen deine Fotos?", Foreground = Text, FontSize = 20, FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center },
            new TextBlock { Text = "Trendo zeigt die Fotos eines Ordners mit allen Unterordnern. Sie bleiben an ihrem Platz und werden nicht verändert. Sterne, Farben und Schlagwörter stehen in einer kleinen Datei daneben.", Foreground = Muted, FontSize = 13, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
            new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center, ItemSpacing = 8, LineSpacing = 8, Children = { add, pics } } } };
    }

    // ---------- Links: Ordner, Alben, Zeitachse ----------

    Control FvLinks(FotoSicht v)
    {
        var s = v.S; var items = s.Items ?? []; var tree = new TreeView { Name = "fv-tree", Background = Brushes.Transparent, SelectionMode = SelectionMode.Single };
        AutomationProperties.SetName(tree, "Ordner, Alben und Zeitachse");
        TreeViewItem Node(string scope, string label, int count, bool head = false)
        {
            var g = new Grid { Background = Brushes.Transparent, ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6, Children = { new TextBlock { Text = label, Foreground = head ? Muted : Text, FontSize = head ? 11.5 : 12.5, FontWeight = head ? FontWeight.SemiBold : FontWeight.Normal, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } } };
            if (!head) g.Children.Add(Pos(new TextBlock { Text = count.ToString("N0", De), Foreground = Text, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 6, 0) }, 1));
            var t = new TreeViewItem { Header = g, Tag = scope, IsExpanded = s.Open.Contains(scope), MinHeight = 26 };
            AutomationProperties.SetName(t, head ? label : $"{label}, {count} Fotos");
            t.PropertyChanged += (_, e) => { if (e.Property == TreeViewItem.IsExpandedProperty) { if (t.IsExpanded) s.Open.Add(scope); else s.Open.Remove(scope); } };
            return t;
        }
        var roots = FvFolders(v.Doc);
        if (!s.OpenSet && items.Count > 0) { s.OpenSet = true; foreach (var r in roots) s.Open.Add("ordner:" + r); s.Open.Add($"zeit:{items.Max(p => p.Taken.Year)}"); }
        tree.Items.Add(Node("alle", "Alle Fotos", items.Count));
        var folders = Node("kopf:ordner", "Ordner", 0, true);
        // Anzahl je Ordner samt Unterordnern
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var g in items.GroupBy(p => p.Folder, StringComparer.OrdinalIgnoreCase))
            for (var f = g.Key; !string.IsNullOrEmpty(f); f = Path.GetDirectoryName(f)) counts[f] = counts.GetValueOrDefault(f) + g.Count();
        var kids = counts.Keys.Where(k => Path.GetDirectoryName(k) is not null).ToLookup(k => Path.GetDirectoryName(k)!, StringComparer.OrdinalIgnoreCase);
        TreeViewItem Folder(string path)
        {
            var key = Path.TrimEndingDirectorySeparator(path);
            var t = Node("ordner:" + path, Path.GetFileName(key) is { Length: > 0 } n ? n : path, counts.GetValueOrDefault(key));
            if (t.Header is Control h) ToolTip.SetTip(h, path);
            foreach (var k in kids[key].Order(StringComparer.CurrentCultureIgnoreCase)) t.Items.Add(Folder(k));
            return t;
        }
        foreach (var r in roots) folders.Items.Add(Folder(r));
        tree.Items.Add(folders);
        var albums = Node("kopf:alben", "Alben", 0, true); var have = items.Select(p => p.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, _) in Albums.Albums()) albums.Items.Add(Node("album:" + name, name, Albums.In(name).Count(have.Contains)));
        tree.Items.Add(albums);
        var time = Node("kopf:zeit", "Zeitachse", 0, true);
        foreach (var (year, count, months) in PhotoLibrary.Timeline(items))
        {
            var y = Node($"zeit:{year}", year.ToString(CultureInfo.InvariantCulture), count);
            foreach (var (m, name, n) in months) y.Items.Add(Node($"zeit:{year}-{m:00}", name, n));
            time.Items.Add(y);
        }
        tree.Items.Add(time);
        static IEnumerable<TreeViewItem> All(IEnumerable<object?> l) => l.OfType<TreeViewItem>().SelectMany(t => All(t.Items).Prepend(t));
        var sel = All(tree.Items).FirstOrDefault(t => (string?)t.Tag == s.Scope);
        if (sel is null) { if (!s.Loading) s.Scope = "alle"; sel = (TreeViewItem)tree.Items[0]!; } // Ordner, Album oder Monat gibt es nicht mehr
        tree.SelectedItem = sel;
        tree.SelectionChanged += (_, _) =>
        {
            if (tree.SelectedItem is not TreeViewItem { Tag: string scope } || scope.StartsWith("kopf:", StringComparison.Ordinal) || scope == s.Scope) return;
            s.Scope = scope; if (s.Lupe is not null) FvLupeZu(v, focus: false); FvListe(v, 0); FvLinksFuss(v);
        };
        v.LeftFoot = new WrapPanel { Name = "fv-left-foot", ItemSpacing = 4, LineSpacing = 4 }; FvLinksFuss(v);
        return new DockPanel { Name = "fv-left-pane", Width = 214, Margin = new Thickness(0, 0, 10, 0), Children = { Dk(v.LeftFoot, Avalonia.Controls.Dock.Bottom), tree } };
    }

    void FvLinksFuss(FotoSicht v)
    {
        var s = v.S; var foot = v.LeftFoot!; foot.Children.Clear();
        if (s.Scope.StartsWith("ordner:", StringComparison.Ordinal) && FvFolders(v.Doc).FirstOrDefault(f => f.Equals(s.Scope[7..], StringComparison.OrdinalIgnoreCase)) is { } root)
        {
            var b = Act("fv-folder-remove", "Aus der Bibliothek nehmen", () => ProgramRun(PhotosKey, () => FvOrdnerWeg(v.Doc, s, root)));
            ToolTip.SetTip(b, "Der Ordner verschwindet nur aus dieser Ansicht. Auf der Platte ändert sich nichts."); foot.Children.Add(b);
        }
        else if (s.Scope.StartsWith("album:", StringComparison.Ordinal) && s.Scope[6..] is var album && album != Trendo.Core.Sys.PhotoAlbum.Favorites)
        {
            var b = Act("fv-album-delete", "Album auflösen", () => { s.Scope = "alle"; Albums.Delete(album); s.Note = $"Album „{album}“ aufgelöst. Die Fotos sind unverändert da."; Show(PhotosKey); });
            ToolTip.SetTip(b, "Löscht nur die Zusammenstellung, kein Foto."); foot.Children.Add(b);
        }
    }

    // ---------- Filter ----------

    Control FvFilterLeiste(FotoSicht v)
    {
        var s = v.S; var items = s.Items ?? [];
        var bar = new WrapPanel { Name = "fv-filter", ItemSpacing = 6, LineSpacing = 6 };
        void Change(Func<PhotoFilter, PhotoFilter> f) { var n = f(s.Filter); if (n == s.Filter) return; s.Filter = n; FvListe(v, 0); }
        var q = new TextBox { Name = "fv-search", Text = s.Filter.Text, PlaceholderText = "Suchen …", Width = 170, FontSize = 12, MinHeight = 30, Padding = new Thickness(8, 5) };
        ToolTip.SetTip(q, "Sucht in Dateiname, Ordner, Schlagwörtern, Kamera, Objektiv und Datum, z. B. „Juli 2025“ (Strg+F)"); AutomationProperties.SetName(q, "Fotos suchen");
        var ticket = 0;
        q.TextChanged += (_, _) =>
        {
            var text = (q.Text ?? "").Trim(); if (text == s.Filter.Text) return;
            s.Filter = s.Filter with { Text = text }; var t = ++ticket; // gleich merken: wird die Seite beim Tippen neu gezeichnet, bleibt der Text
            Later(() => { if (t == ticket && _fvSicht == v) FvListe(v, 0); }, TimeSpan.FromMilliseconds(200));
        };
        q.KeyDown += (_, e) =>
        {
            if (e.Key == Key.Enter) { ticket++; FvListe(v, 0); v.Raster?.FocusCurrent(); e.Handled = true; }
            else if (e.Key == Key.Escape && q.Text?.Length > 0) { q.Text = ""; e.Handled = true; }
        };
        bar.Children.Add(q);
        void Choice(string name, string label, List<(string Id, string Label)> options, string current, Action<string> pick, double width)
        {
            var c = new ComboBox { Name = name, ItemsSource = options.Select(o => o.Label).ToList(), SelectedIndex = Math.Max(0, options.FindIndex(o => o.Id.Equals(current, StringComparison.OrdinalIgnoreCase))), Width = width, FontSize = 12, MinHeight = 30, Padding = new Thickness(8, 4) };
            AutomationProperties.SetName(c, label); ToolTip.SetTip(c, label);
            c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) pick(options[c.SelectedIndex].Id); }; bar.Children.Add(c);
        }
        Choice("fv-f-stars", "Nach Sternen filtern", [("0", "Alle Sterne"), ("1", "ab ★"), ("2", "ab ★★"), ("3", "ab ★★★"), ("4", "ab ★★★★"), ("5", "★★★★★"), ("-2", "Ohne Sterne"), ("-1", "Abgelehnte")],
            s.Filter.Stars.ToString(CultureInfo.InvariantCulture), x => Change(f => f with { Stars = int.Parse(x, CultureInfo.InvariantCulture) }), 122);
        Choice("fv-f-label", "Nach Farbmarke filtern", [("", "Alle Farben"), .. PhotoXmp.Labels.Select(l => (l.Id, l.Name)), ("ohne", "Ohne Farbe")], s.Filter.Label, x => Change(f => f with { Label = x }), 118);
        var words = items.SelectMany(p => p.Mark.Keywords).GroupBy(k => k, StringComparer.CurrentCultureIgnoreCase).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase).Select(g => (g.Key, $"{g.Key} ({g.Count()})")).ToList();
        if (words.Count > 0) Choice("fv-f-keyword", "Nach Schlagwort filtern", [("", "Alle Schlagwörter"), .. words], s.Filter.Keyword, x => Change(f => f with { Keyword = x }), 150);
        else s.Filter = s.Filter with { Keyword = "" }; // das letzte Foto mit diesem Wort hat es verloren
        var cams = items.Where(p => p.Camera.Length > 0).GroupBy(p => p.Camera, StringComparer.OrdinalIgnoreCase).OrderByDescending(g => g.Count()).Select(g => (g.Key, $"{g.Key} ({g.Count()})")).ToList();
        if (cams.Count > 0) Choice("fv-f-camera", "Nach Kamera filtern", [("", "Alle Kameras"), .. cams], s.Filter.Camera, x => Change(f => f with { Camera = x }), 140);
        CalendarDatePicker Day(string name, string hint, DateTime? value, Action<DateTime?> set)
        {
            var c = new CalendarDatePicker { Name = name, PlaceholderText = hint, SelectedDate = value, SelectedDateFormat = CalendarDatePickerFormat.Custom, CustomDateFormatString = "dd.MM.yyyy", Width = 122, FontSize = 12, MinHeight = 30, FirstDayOfWeek = DayOfWeek.Monday };
            AutomationProperties.SetName(c, "Zeitraum " + hint); ToolTip.SetTip(c, "Zeitraum " + hint + " (TT.MM.JJJJ)"); c.SelectedDateChanged += (_, _) => set(c.SelectedDate); return c;
        }
        bar.Children.Add(Day("fv-f-from", "von", s.Filter.From, x => Change(f => f with { From = x }))); bar.Children.Add(Day("fv-f-to", "bis", s.Filter.To, x => Change(f => f with { To = x })));
        if (items.Any(p => p.HasPlace))
        {
            var place = new ToggleButton { Name = "fv-f-place", Content = s.Filter.Near is { } nr ? $"Umkreis {FvKm(nr.Km)}" : "Mit Ort", IsChecked = s.Filter.OnlyPlace || s.Filter.Near is not null, FontSize = 12, MinHeight = 30, Padding = new Thickness(10, 4) };
            ToolTip.SetTip(place, "Nur Fotos mit gespeichertem Aufnahmeort");
            place.IsCheckedChanged += (_, _) => { place.Content = "Mit Ort"; Change(f => f with { OnlyPlace = place.IsChecked == true, Near = null }); }; bar.Children.Add(place);
        }
        v.FilterOff = Act("fv-f-reset", "Filter aus", () => { s.Filter = new(); FvSichtWeg(merken: false); s.Offset = 0; Show(PhotosKey); }); v.FilterOff.Margin = default; ToolTip.SetTip(v.FilterOff, "Alle Filter zurücksetzen");
        bar.Children.Add(v.FilterOff);
        return bar;
    }

    static string FvKm(double km) => km < 1 ? $"{Math.Ceiling(km * 100) * 10:0} m" : $"{km:0.#} km";

    // ---------- Liste ----------

    IEnumerable<PhotoItem> FvBereich(FotoStand s)
    {
        IEnumerable<PhotoItem> l = s.Items ?? [];
        if (s.Scope.StartsWith("ordner:", StringComparison.Ordinal))
        {
            var f = Path.TrimEndingDirectorySeparator(s.Scope[7..]); var below = Path.EndsInDirectorySeparator(f) ? f : f + Path.DirectorySeparatorChar;
            return l.Where(p => p.Path.StartsWith(below, StringComparison.OrdinalIgnoreCase));
        }
        if (s.Scope.StartsWith("album:", StringComparison.Ordinal)) { var a = Albums.In(s.Scope[6..]).ToHashSet(StringComparer.OrdinalIgnoreCase); return l.Where(p => a.Contains(p.Path)); }
        if (s.Scope.StartsWith("zeit:", StringComparison.Ordinal))
        {
            var t = s.Scope[5..].Split('-'); if (!int.TryParse(t[0], out var y)) return l; var m = t.Length > 1 && int.TryParse(t[1], out var mm) ? mm : 0;
            return l.Where(p => p.Taken.Year == y && (m == 0 || p.Taken.Month == m));
        }
        return l;
    }

    void FvListe(FotoSicht v, double? offset)
    {
        if (v.Raster is not { } r) return; var s = v.S;
        List<(string Title, List<PhotoItem> Photos)> sections;
        if (s.View == "aehnlich")
        {
            var there = FvBereich(s).ToHashSet(); // ein gewählter Ordner, ein Album oder Monat grenzt auch die Gruppen ein
            sections = (s.Groups ?? []).Select(g => g.Where(there.Contains).ToList()).Where(g => g.Count > 1).Select((g, i) => ($"Gruppe {i + 1}, Vorschlag zum Behalten zuerst", g)).ToList();
        }
        else sections = PhotoLibrary.Sections(PhotoLibrary.Sort(s.Filter.Apply(FvBereich(s)), s.Sort), s.Sort);
        var visible = sections.SelectMany(x => x.Photos).Select(p => p.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!s.Loading)
        {
            s.Sel.RemoveWhere(p => !visible.Contains(p)); // nichts bleibt gewählt, was man nicht sieht
            if (s.Current is { } cur && !visible.Contains(cur)) s.Current = null;
        }
        r.SetPhotos(sections, s.Current, offset);
        if (v.FilterOff is { } off) off.IsVisible = !s.Filter.IsEmpty;
        FvLeereListe(v); FvZahl(v); FvInfo(v); FvNoteZeigen();
    }

    void FvLeereListe(FotoSicht v)
    {
        var s = v.S; var e = v.Empty!; e.Children.Clear(); e.IsVisible = v.Raster!.Count == 0; if (!e.IsVisible) return;
        var box = new StackPanel { Spacing = 10, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 420 };
        void Satz(string t) => box.Children.Add(new TextBlock { Name = "fv-empty-text", Text = t, Foreground = Muted, FontSize = 13.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center });
        if (s.Loading) { Satz("Fotos werden gelesen …"); box.Children.Add(new ProgressBar { IsIndeterminate = true, Width = 240 }); }
        else if (s.View == "aehnlich") Satz(s.Searching is not null ? "Fotos werden verglichen …" : s.Groups is null ? "Trendo vergleicht, wie die Bilder aussehen. So findet es auch verkleinerte, neu gespeicherte und fast gleiche Aufnahmen." : "Hier gibt es keine ähnlichen Fotos. Stell den Regler weiter auf „locker“ und such noch einmal.");
        else if (!s.Filter.IsEmpty) { Satz("Kein Foto passt zu diesem Filter."); var b = Act("fv-empty-reset", "Alle Filter zurücksetzen", () => { s.Filter = new(); s.Offset = 0; Show(PhotosKey); }); b.HorizontalAlignment = HorizontalAlignment.Center; box.Children.Add(b); }
        else Satz(s.Scope.StartsWith("album:", StringComparison.Ordinal) ? "Dieses Album ist noch leer. Wähle Fotos aus und nimm sie rechts unter „Alben“ auf." : "Hier liegen keine Fotos.");
        e.Children.Add(box);
    }

    static void FvZahl(FotoSicht v)
    {
        if (v.Count is null || v.Raster is null) return; var s = v.S; var all = s.Items?.Count ?? 0;
        v.Count.Text = s.Loading ? $"{s.Progress:N0} Fotos gelesen …"
            : s.Searching ?? (v.Raster.Count == all || s.View == "aehnlich" && s.Groups is null ? $"{all:N0} Fotos" : $"{v.Raster.Count:N0} von {all:N0} Fotos") + (s.Sel.Count > 0 ? $" · {s.Sel.Count:N0} ausgewählt" : "");
    }

    Control FvFuss(FotoSicht v)
    {
        var s = v.S;
        v.Count = new TextBlock { Name = "fv-count", Foreground = Text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        var note = v.Note = new TextBlock { Name = "fv-note", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        AutomationProperties.SetLiveSetting(note, AutomationLiveSetting.Polite); // Screenreader liest neue Meldungen vor
        note.PropertyChanged += (_, e) => { if (e.Property == TextBlock.TextProperty) ToolTip.SetTip(note, note.Text); };
        v.UndoBtn = Act("fv-undo", "Rückgängig", () => FvRueckgaengig(v)); v.UndoBtn.Margin = default; v.UndoBtn.Padding = new Thickness(8, 3); v.UndoBtn.VerticalAlignment = VerticalAlignment.Center;
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        if (s.View == "bibliothek")
        {
            var sort = new ComboBox { Name = "fv-sort", ItemsSource = PhotoLibrary.Sorts.Select(x => x.Label).ToList(), SelectedIndex = PhotoLibrary.Sorts.ToList().FindIndex(x => x.Id == s.Sort), Width = 138, FontSize = 12, MinHeight = 28, Padding = new Thickness(8, 3), VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(sort, "Reihenfolge"); ToolTip.SetTip(sort, "Reihenfolge");
            sort.SelectionChanged += (_, _) => { if (sort.SelectedIndex >= 0) { s.Sort = PhotoLibrary.Sorts[sort.SelectedIndex].Id; FvListe(v, 0); } }; right.Children.Add(sort);
        }
        var size = new Slider { Name = "fv-size", Minimum = 110, Maximum = 420, Value = s.Tile, Width = 120, SmallChange = 20, LargeChange = 60, VerticalAlignment = VerticalAlignment.Center };
        AutomationProperties.SetName(size, "Größe der Vorschaubilder"); ToolTip.SetTip(size, "Größe der Vorschaubilder");
        size.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) { s.Tile = size.Value; v.Raster!.TileSize = size.Value; } };
        right.Children.Add(size);
        return new Grid { Name = "fv-foot", ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), ColumnSpacing = 12, Height = 34, Children = { v.Count, Pos(note, 1), Pos(v.UndoBtn, 2), Pos(right, 3) } };
    }

    // ---------- Lupe ----------

    void FvLupeBauen(FotoSicht v)
    {
        var lupe = v.Lupe = new FotoLupe { Name = "fv-lupe", Hint = Brush.Parse("#FFB8BBC2") };
        v.LupeText = new TextBlock { Name = "fv-lupe-text", Foreground = Text, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
        var zoom = new TextBlock { Name = "fv-lupe-zoom", Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, MinWidth = 44, TextAlignment = TextAlignment.Right };
        lupe.ZoomChanged += () => zoom.Text = lupe.HasImage ? $"{lupe.Zoom * 100:0} %" : "";
        Button B(string name, string label, string word, Action go) { var b = SimpleWords.Keep(SimpleWords.Named(Act(name, label, go), word)); b.Margin = default; b.Padding = new Thickness(9, 5); return b; }
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 10, Children = {
            B("fv-lupe-back", "Zum Raster", "Zurück zum Raster (Esc)", () => FvLupeZu(v)), Pos(v.LupeText, 1),
            Pos(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = {
                zoom, B("fv-lupe-out", "−", "Verkleinern (−)", () => lupe.ZoomBy(0.8)), B("fv-lupe-in", "+", "Vergrößern (+)", () => lupe.ZoomBy(1.25)), B("fv-lupe-fit", "Einpassen", "Ganzes Foto zeigen", lupe.ToFit), B("fv-lupe-100", "100 %", "Originalgröße (Leertaste wechselt)", () => lupe.ZoomTo(1)),
                B("fv-lupe-prev", "◀", "Voriges Foto (Pfeil links)", () => FvBlaettern(v, -1)), B("fv-lupe-next", "▶", "Nächstes Foto (Pfeil rechts)", () => FvBlaettern(v, 1)) } }, 2) } };
        Grid.SetRow(lupe, 1);
        v.LupeBox = new Border { Name = "fv-lupe-box", IsVisible = false, Focusable = true, Background = Brush.Parse(C("#FF1B1B1D", "#FFF7F7F8")), Child = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), RowSpacing = 6, Children = { bar, lupe } } };
    }

    void FvLupe(FotoSicht v, PhotoItem p)
    {
        var s = v.S; if (s.Lupe != p.Path) s.AskTrash = false;
        s.Lupe = s.Current = p.Path; s.Sel.Clear(); s.Sel.Add(p.Path);
        v.Raster!.SetCurrent(p.Path); v.Raster.Repaint(); v.LupeBox!.IsVisible = true;
        var at = 0; while (at < v.Raster.Count && !ReferenceEquals(v.Raster.Photos[at], p)) at++;
        v.LupeText!.Text = $"{p.Name} · {p.Taken:dd.MM.yyyy HH:mm} · {at + 1} von {v.Raster.Count}";
        AutomationProperties.SetName(v.LupeBox, "Foto groß: " + v.LupeText.Text); FvZahl(v); FvInfo(v);
        var ticket = ++v.LupeTicket; var lupe = v.Lupe!; lupe.Set(null, 0, "Foto wird geladen …"); v.LupeBmp?.Dispose(); v.LupeBmp = null;
        var decode = FotosDecodeOverride ?? FotoBilder.Decode;
        _fvLupeArbeit.Start(() => // T-0828e: beim schnellen Blättern höchstens ein Foto zugleich, danach gleich das zuletzt gewählte
        {
            if (ticket != v.LupeTicket) return;
            Bitmap? full = null; (int W, int H)? dim = null; string? why = null;
            void Give(Bitmap? b, bool last) => _ui.Post(() =>
            {
                if (ticket != v.LupeTicket || _fvSicht != v) { b?.Dispose(); return; } // längst weitergeblättert
                if (b is null) { if (last) lupe.Set(null, 0, why ?? "Dieses Foto kann Trendo nicht anzeigen."); return; }
                lupe.Set(b, dim?.W ?? b.PixelSize.Width, keepView: last && v.LupeBmp is not null); v.LupeBmp?.Dispose(); v.LupeBmp = b;
            });
            try
            {
                dim = FotoBilder.Size(p.Path);
                if (dim is { } wh && Math.Max(wh.W, wh.H) > 3000) Give(decode(p.Path, 1200), false); // große Fotos: sofort eine Vorschau
                if (ticket != v.LupeTicket) return; // weitergeblättert: das volle Bild braucht niemand mehr
                full = decode(p.Path, 8192);
            }
            catch (Exception e)
            { why = e is FileNotFoundException or DirectoryNotFoundException ? "Dieses Foto gibt es nicht mehr. „Neu einlesen“ bringt die Bibliothek auf den neuesten Stand." : "Das Foto lässt sich nicht öffnen: " + e.Message; }
            Give(full, true);
        });
        _ui.Post(() => { if (v.LupeBox.IsVisible && TopLevel.GetTopLevel(v.LupeBox) is not null) v.LupeBox.Focus(); });
    }

    void FvLupeZu(FotoSicht v, bool focus = true)
    {
        v.S.Lupe = null; v.LupeBox!.IsVisible = false; v.LupeTicket++; v.Lupe!.Set(null, 0); v.LupeBmp?.Dispose(); v.LupeBmp = null;
        if (focus) _ui.Post(() => v.Raster?.FocusCurrent());
        FvInfo(v);
    }

    void FvBlaettern(FotoSicht v, int step)
    {
        var l = v.Raster!.Photos; if (l.Count == 0) return;
        var i = 0; while (i < l.Count && l[i].Path != v.S.Lupe) i++;
        var n = Math.Clamp(i + step, 0, l.Count - 1); if (n != i) FvLupe(v, l[n]);
    }

    // ---------- Tasten ----------

    void FvTaste(FotoSicht v, KeyEventArgs e)
    {
        if (e.Handled || v.S.View == "einsortieren") return;
        if (e.Key == Key.F5 && e.KeyModifiers == KeyModifiers.None) { FvNeuEinlesen(v.Doc); e.Handled = true; return; }
        if (v.Raster is null) return;
        var ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control); var lupe = v.LupeBox!.IsVisible;
        if (ctrl && e.Key == Key.F && e.KeyModifiers == KeyModifiers.Control) { if (!lupe && FvFind<TextBox>(v.Work, "fv-search") is { } q) { q.Focus(); q.SelectAll(); e.Handled = true; } return; }
        if (TypingIn(e.Source)) return;
        if (ctrl && e.Key == Key.Z && v.S.Undo.Count > 0) { FvRueckgaengig(v); e.Handled = true; return; }
        if (e.KeyModifiers is not (KeyModifiers.None or KeyModifiers.Shift)) return;
        if (e.Source is Button && e.Key is Key.Enter or Key.Space) return; // der Knopf selbst ist gemeint
        e.Handled = true;
        int? star = e.Key switch { >= Key.D0 and <= Key.D5 => e.Key - Key.D0, >= Key.NumPad0 and <= Key.NumPad5 => e.Key - Key.NumPad0, _ => null };
        int? color = e.Key switch { >= Key.D6 and <= Key.D9 => e.Key - Key.D6, >= Key.NumPad6 and <= Key.NumPad9 => e.Key - Key.NumPad6, _ => null };
        if (star is { } n) FvSterne(v, n);
        else if (color is { } c) FvFarbe(v, PhotoXmp.Labels[c].Id);
        else if (e.Key == Key.X) FvSterne(v, -1);
        else if (e.Key == Key.Delete && v.S.Sel.Count > 0) { FvPapierkorbFragen(v); _ui.Post(() => FvFind<Button>(v.Info, "fv-trash-no")?.Focus()); }
        else if (!lupe) e.Handled = false;
        else if (e.Key is Key.Escape or Key.Enter) FvLupeZu(v);
        else if (e.Key is Key.Right or Key.PageDown or Key.Down) FvBlaettern(v, 1);
        else if (e.Key is Key.Left or Key.PageUp or Key.Up) FvBlaettern(v, -1);
        else if (e.Key == Key.Home) FvBlaettern(v, -v.Raster.Count);
        else if (e.Key == Key.End) FvBlaettern(v, v.Raster.Count);
        else if (e.Key is Key.Add or Key.OemPlus) v.Lupe!.ZoomBy(1.25);
        else if (e.Key is Key.Subtract or Key.OemMinus) v.Lupe!.ZoomBy(0.8);
        else if (e.Key is Key.Space or Key.Z) v.Lupe!.Toggle100();
        else e.Handled = false;
    }

    // ---------- Ähnliche Fotos ----------

    Control FvAehnlichLeiste(FotoSicht v)
    {
        var s = v.S; var busy = s.Searching is not null;
        var bar = new WrapPanel { Name = "fv-similar-bar", ItemSpacing = 10, LineSpacing = 6 };
        var go = Act("fv-similar-go", busy ? "Abbrechen" : "Ähnliche suchen", () => { if (s.Searching is not null) s.Cts?.Cancel(); else _ = FotosAehnlicheSuchen(); }, !busy); go.Margin = default; go.IsEnabled = !s.Loading; bar.Children.Add(go);
        var limit = new Slider { Name = "fv-similar-limit", Minimum = PhotoPrint.Strict, Maximum = PhotoPrint.Loose, Value = s.Limit, Width = 130, SmallChange = 2, LargeChange = 4, VerticalAlignment = VerticalAlignment.Center, IsEnabled = !busy };
        AutomationProperties.SetName(limit, "Ähnlichkeit von streng bis locker"); ToolTip.SetTip(limit, "Links nur fast gleiche Fotos, rechts auch entferntere");
        limit.PropertyChanged += (_, e) => { if (e.Property == RangeBase.ValueProperty) s.Limit = (int)Math.Round(limit.Value); };
        TextBlock L(string t) => new() { Text = t, Foreground = Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center };
        bar.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { L("streng"), limit, L("locker") } });
        if (s.Groups is { Count: > 0 })
        {
            var pick = Act("fv-similar-pick", "Alle außer den Vorschlägen auswählen", () =>
            {
                var l = v.Raster!.Photos.ToHashSet(); s.Sel.Clear(); foreach (var g in s.Groups!) foreach (var p in g.Where(l.Contains).Skip(1)) s.Sel.Add(p.Path);
                v.Raster.Repaint(); FvZahl(v); s.Right = true; FvRaender(v); FvInfo(v);
            });
            pick.Margin = default; ToolTip.SetTip(pick, "Wählt nur aus. Was damit geschieht, entscheidest du rechts."); bar.Children.Add(pick);
        }
        return bar;
    }

    /// <summary>Fingerabdrücke berechnen (nur fehlende) und Gruppen bilden – im Hintergrund, abbrechbar.</summary>
    public async Task FotosAehnlicheSuchen()
    {
        if (_fv is not { Loading: false, Searching: null, Items: { } items } s) return;
        var cts = s.Cts = new CancellationTokenSource(); var todo = items.Where(p => p.Print is null && !p.CloudOnly).ToList();
        s.Searching = $"0 von {todo.Count:N0} Fotos verglichen"; Show(PhotosKey);
        var lib = FvLibrary; var limit = s.Limit; var copy = items.ToList(); var print = FotosPrintOverride ?? FotoBilder.Print; var bad = 0;
        try
        {
            s.Groups = await Task.Run(() =>
            {
                var n = 0;
                try
                {
                    Parallel.ForEach(todo, new ParallelOptions { CancellationToken = cts.Token, MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount - 2, 1, 8) }, p =>
                    {
                        try { p.Print = print(p.Path); } catch (Exception e) when (e is not OutOfMemoryException) { } // ein unlesbares Foto darf die Suche nicht beenden
                        if (p.Print is null) Interlocked.Increment(ref bad);
                        if (Interlocked.Increment(ref n) is var k && k % 25 == 0)
                            _ui.Post(() => { if (s.Searching is null) return; s.Searching = $"{k:N0} von {todo.Count:N0} Fotos verglichen"; if (_fvSicht is { } v && v.S == s) FvZahl(v); });
                    });
                }
                finally { if (n > 0) lib.Remember(copy); } // auch nach „Abbrechen“ ist die Arbeit nicht verloren
                return PhotoLibrary.Similar(copy, limit, cts.Token);
            });
            s.Note = s.Groups.Count == 0 ? "Keine ähnlichen Fotos gefunden." : $"{s.Groups.Count:N0} {(s.Groups.Count == 1 ? "Gruppe" : "Gruppen")} mit {s.Groups.Sum(g => g.Count):N0} Fotos.";
            if (bad > 0) s.Note += $" {bad:N0} {(bad == 1 ? "Foto ließ" : "Fotos ließen")} sich nicht vergleichen.";
        }
        catch (OperationCanceledException) { s.Note = "Suche abgebrochen."; }
        catch (Exception e) { s.Note = "Die Suche ging nicht zu Ende: " + FriendlyError.Say(e); _core.Audit.Append("app", "fotos.aehnliche.fehler", e.GetType().Name); }
        finally { s.Searching = null; }
        if (_fv == s && CurrentView == PhotosKey) Show(PhotosKey);
    }

    // ---------- Karte ----------

    Control FvKarte(FotoSicht v)
    {
        var s = v.S; if (FvFolders(v.Doc).Count == 0) return FvLeer(v.Doc);
        TextBlock Satz(string t) => new() { Name = "fv-map-none", Text = t, Foreground = Muted, FontSize = 13.5, MaxWidth = 460, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        if (s.Loading) return Satz("Fotos werden gelesen …");
        var shown = s.Filter.Apply(FvBereich(s)).ToList(); var places = PhotoLibrary.Places(shown);
        if (places.Count == 0) return Satz(shown.Count == 0 ? "Kein Foto passt zu diesem Filter." : $"Keines der {shown.Count:N0} Fotos enthält einen Aufnahmeort. Handys speichern ihn nur, wenn der Standort für die Kamera erlaubt ist.");
        var map = new MapDoc(); var byId = new Dictionary<string, PhotoLibrary.Place>();
        foreach (var p in places) byId[map.AddWaypoint(p.Lat, p.Lon, p.Count == 1 ? "1 Foto" : $"{p.Count:N0} Fotos").Id] = p;
        s.Map.Hint = "Stelle anklicken zeigt ihre Fotos"; s.Map.Selected = null; s.Map.Fitted = false; s.Map.Lat = double.NaN;
        var canvas = new MapCanvas(map, s.Map, Tiles, (_, _) => { }, id => { if (id is not null && byId.TryGetValue(id, out var p)) FvUmkreis(s, p.Lat, p.Lon, p.Km); }) { Name = "fv-map", ReadOnly = true, MinHeight = 200 };
        AutomationProperties.SetName(canvas, $"Karte mit {places.Count} Stellen");
        var list = new StackPanel { Name = "fv-places", Spacing = 4, Width = 214 };
        list.Children.Add(new TextBlock { Text = $"{places.Sum(p => p.Count):N0} Fotos an {places.Count:N0} {(places.Count == 1 ? "Stelle" : "Stellen")}", Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var i = 0;
        foreach (var p in places.Take(60)) // dieselben Stellen als Liste: mit Tastatur und Screenreader erreichbar
        {
            var b = Act("fv-place-" + i++, $"{p.Lat.ToString("0.000", De)} / {p.Lon.ToString("0.000", De)} · {p.Count:N0}", () => FvUmkreis(s, p.Lat, p.Lon, p.Km)); b.Margin = default; b.HorizontalAlignment = HorizontalAlignment.Stretch;
            AutomationProperties.SetName(b, $"{p.Count} Fotos bei {p.Lat.ToString("0.000", De)} Grad Breite, {p.Lon.ToString("0.000", De)} Grad Länge"); list.Children.Add(b);
        }
        var setup = Act("fv-map-setup", "Kartenbild einrichten …", () => Show(MK)); setup.Margin = default;
        var hint = new TextBlock { Text = Tiles.Online ? "Kartenbilder kommen von OpenStreetMap. Der Dienst erfährt dabei den gezeigten Ausschnitt, nie deine Fotos." : "Ohne Kartenbild stehen die Stellen auf einem Gradnetz. Ein Offline-Kartenpaket oder OpenStreetMap richtest du in „Karten & Touren“ ein.", Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
        var foot = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10, Children = { hint, Pos(setup, 1) } };
        var g = new Grid { Name = "fv-map-body", ColumnDefinitions = new ColumnDefinitions("Auto,*"), RowDefinitions = new RowDefinitions("*,Auto"), ColumnSpacing = 10, RowSpacing = 6, Children = { new ScrollViewer { Content = list }, Pos(canvas, 1), foot } };
        Grid.SetRow(foot, 1); Grid.SetColumnSpan(foot, 2); return g;
    }

    /// <summary>Bibliothek auf Fotos im Umkreis einer Stelle eingrenzen.</summary>
    void FvUmkreis(FotoStand s, double lat, double lon, double km) { FvSichtWeg(merken: false); s.View = "bibliothek"; s.Scope = "alle"; s.Lupe = null; s.Offset = 0; s.Filter = new PhotoFilter { Near = (lat, lon, km) }; Show(PhotosKey); }

    // ---------- Einsortieren (bisheriges Programm) ----------

    Control FvEinsortieren(ProgramDocument d)
    {
        var main = (StackPanel)PhotosWorkspace(d);
        if (d.Text("lastLog").Length > 0 && d.Text("target") is { Length: > 0 } target && KreativSafe.LocalDir(target) && !FvFolders(d).Contains(target, StringComparer.OrdinalIgnoreCase))
        { var b = Act("photos-to-library", "Zielordner in der Bibliothek zeigen", () => _ = FvOrdnerHinzufuegen(d, target)); b.HorizontalAlignment = HorizontalAlignment.Left; main.Children.Insert(0, b); }
        return new Grid { Name = "fv-import", ColumnDefinitions = new ColumnDefinitions("*,12,270"), Children = {
            new ScrollViewer { Content = main, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }, Pos(new ScrollViewer { Content = PhotosProperties(d), HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }, 2) } };
    }

    /// <summary>Nach dem Einsortieren oder Zurücknehmen liegen Fotos woanders: Alben zeigen auf den neuen Ort, die Bibliothek liest beim nächsten Öffnen neu.</summary>
    void FvUmgezogen(IEnumerable<(string From, string To)> moved)
    {
        Albums.Move(moved.Where(m => File.Exists(m.To) && !File.Exists(m.From)).DistinctBy(m => m.From, StringComparer.OrdinalIgnoreCase).ToDictionary(m => m.From, m => m.To, StringComparer.OrdinalIgnoreCase));
        if (_fv is { } s) { s.Loaded = "?"; s.Undo.Clear(); }
    }
}
