using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;

namespace Trendo.App;

/// <summary>T-0828b: rechte Spalte der Fotobibliothek – Sterne, Farbmarken, Schlagwörter, Alben, Aufnahmedaten und Aktionen der Auswahl.
/// Geschrieben wird nur in die Seitendatei neben dem Foto; jede Änderung lässt sich zurücknehmen.</summary>
public partial class MainWindow
{
    static List<PhotoItem> FvAuswahl(FotoStand s) => s.Sel.Count == 0 ? [] : (s.Items ?? []).Where(p => s.Sel.Contains(p.Path)).ToList();

    /// <summary>Sterne der Auswahl (Menü „Bewerten“; −1 = abgelehnt).</summary>
    public void FotosSterne(int n) { if (_fvSicht is { Raster: not null } v) FvSterne(v, n); }

    void FvSterne(FotoSicht v, int n) => FvMarkieren(v, n switch { -1 => "Abgelehnt", 0 => "Ohne Sterne", 1 => "1 Stern", _ => $"{n} Sterne" }, m => m with { Rating = n });

    /// <summary>Farbmarke der Auswahl; dieselbe Farbe noch einmal nimmt sie wieder weg.</summary>
    void FvFarbe(FotoSicht v, string id)
    {
        var off = id.Length == 0 || FvAuswahl(v.S) is { Count: > 0 } l && l.All(p => p.Mark.Label == id);
        FvMarkieren(v, off ? "Farbe entfernt" : "Farbe " + PhotoXmp.Labels.First(x => x.Id == id).Name, m => m with { Label = off ? "" : id });
    }

    /// <summary>Angaben der Auswahl ändern: sofort zeigen, im Hintergrund speichern. Danach gilt, was wirklich in der Seitendatei steht.</summary>
    void FvMarkieren(FotoSicht v, string label, Func<PhotoMark, PhotoMark> change)
    {
        var s = v.S; var sel = FvAuswahl(s); if (sel.Count == 0) { s.Note = "Wähle erst ein Foto aus."; FvNoteZeigen(); return; }
        var step = new FotoSchritt(label, sel.Select(p => p.Path).ToList()); s.Undo.Add(step); if (s.Undo.Count > FvSchritteMax) s.Undo.RemoveAt(0);
        foreach (var p in sel) if (p.MarkProblem.Length == 0) p.Mark = change(p.Mark);
        _ = FvSchreiben(s, step, sel, undo: false, (p, attempts) => { var x = PhotoXmp.Change(p.Path, change, attempts); if (x.Changed) step.Done.Add(x); });
        v.Raster?.Repaint(); FvInfo(v); FvNoteZeigen();
    }
    const int FvSchritteMax = 100;

    void FvRueckgaengig(FotoSicht v)
    {
        var s = v.S; if (s.Undo.Count == 0) return; var step = s.Undo[^1]; s.Undo.RemoveAt(s.Undo.Count - 1);
        var want = step.Photos.ToHashSet(StringComparer.OrdinalIgnoreCase); var l = (s.Items ?? []).Where(p => want.Contains(p.Path)).ToList();
        if (l.Count == 0) { s.Note = "Diese Fotos sind nicht mehr in der Bibliothek."; FvNoteZeigen(); return; }
        Dictionary<string, PhotoXmp.Step>? by = null; // die Liste ist erst vollständig, wenn der Auftrag davor fertig ist – deshalb im Hintergrund nachschlagen
        _ = FvSchreiben(s, step, l, undo: true, (p, attempts) => { by ??= step.Done.ToDictionary(x => x.Image, StringComparer.OrdinalIgnoreCase); if (by.TryGetValue(p.Path, out var x)) { PhotoXmp.Undo(x, attempts); step.Done.Remove(x); } });
        FvNoteZeigen();
    }

    /// <summary>T-0828e: Seitendateien immer im Hintergrund schreiben, Aufträge nacheinander in der Reihenfolge der Eingabe. Eine gesperrte Datei hält kurz auf
    /// (wenige Versuche, nach drei Fehlschlägen nur noch einer) und friert die Seite nie ein.</summary>
    async Task FvSchreiben(FotoStand s, FotoSchritt step, List<PhotoItem> photos, bool undo, Action<PhotoItem, int> write)
    {
        var by = CurrentPrincipal; var audit = _core.Audit; var errors = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); var now = new List<PhotoItem>(); var ok = 0; var shown = s.Items;
        s.Writes++; foreach (var p in photos) { s.Open4[p.Path] = s.Open4.GetValueOrDefault(p.Path) + 1; s.Marked.Add(p.Path); }
        if (photos.Count > 25) s.Note = $"{photos.Count:N0} Fotos werden gespeichert …";
        void Work()
        {
            var row = 0;
            foreach (var p in photos)
            {
                try
                {
                    ChildWrite.Demand(by, PhotoXmp.SidecarPath(p.Path), audit, checkName: false); // Kinderprofil: nur in freigegebenen Ordnern
                    write(p, row >= 3 ? 1 : 4); ok++; row = 0;
                }
                catch (Exception e) { row++; errors[p.Path] = (e is UnauthorizedAccessException ? $"„{p.Name}“: In diesem Ordner darf Trendo nicht schreiben." : e is IOException or InvalidDataException ? e.Message : $"„{p.Name}“: {FriendlyError.Say(e)}"); }
                var real = new PhotoItem { Path = p.Path, Taken = p.Taken }; PhotoLibrary.ReloadMark(real); now.Add(real);
            }
        }
        var task = _fvDisk = _fvDisk.ContinueWith(_ => Work(), CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
        await task;
        s.Writes--; var fresh = ReferenceEquals(shown, s.Items) ? null : (s.Items ?? []).ToDictionary(p => p.Path, StringComparer.OrdinalIgnoreCase); var dirty = undo;
        foreach (var (p, real) in photos.Zip(now))
        {
            if (--s.Open4[p.Path] > 0) continue; // ein jüngerer Auftrag für dieses Foto läuft noch
            s.Open4.Remove(p.Path);
            foreach (var t in fresh?.GetValueOrDefault(p.Path) is { } f && !ReferenceEquals(f, p) ? new[] { p, f } : [p])
            { if (!t.Mark.Same(real.Mark) || t.MarkProblem != real.MarkProblem) dirty = true; t.Mark = real.Mark; t.MarkProblem = real.MarkProblem; }
        }
        if (undo && step.Done.Count > 0 && errors.Count > 0) s.Undo.Add(step); // was nicht ging, lässt sich noch einmal versuchen
        else if (!undo && step.Done.Count == 0) s.Undo.Remove(step); // es hat sich nichts geändert
        foreach (var p in photos) if (errors.TryGetValue(p.Path, out var x)) s.Failed[p.Path] = x; else s.Failed.Remove(p.Path);
        s.Note = (undo ? "Zurückgenommen: " : "") + step.Label + (photos.Count > 1 ? $" · {photos.Count:N0} Fotos" : "");
        if (s.Failed.Count > 0)
        {
            s.Note = (s.Failed.Count > 1 ? $"{s.Failed.Count:N0} Fotos nicht gespeichert. " : "Nicht gespeichert. ") + string.Join(" ", s.Failed.Values.Distinct().Take(2));
            if (s.Writes == 0) s.Failed.Clear(); // eine spätere gelungene Änderung verdeckt den Fehler nicht, solange noch gespeichert wird
        }
        if (ok > 0) audit.Append(Principal.LocalOwner.Name, undo ? "fotos.angaben.zurueck" : "fotos.angaben", $"{ok} Fotos: {step.Label}");
        if (_fvSicht is not { } v || v.S != s) return; // Seite inzwischen gewechselt: gespeichert ist trotzdem
        if (dirty) { v.Raster?.Repaint(); FvInfo(v); }
        FvNoteZeigen();
    }

    void FvInfo(FotoSicht v)
    {
        if (v.Info is not { } host) return;
        var s = v.S; var sel = FvAuswahl(s); var sp = new StackPanel { Spacing = 8 }; host.Child = sp;
        TextBlock Head(string t) { var h = new TextBlock { Text = t, Foreground = Muted, FontSize = 11.5, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) }; AutomationProperties.SetHeadingLevel(h, 3); return h; }
        if (sel.Count == 0)
        {
            sp.Children.Add(Head("Infos")); sp.Children.Add(P("Wähle ein Foto, um Aufnahmedaten zu sehen und es zu bewerten.", Muted, 12.5));
            sp.Children.Add(Head("Tasten"));
            foreach (var (k, t) in new[] { ("1 bis 5", "Sterne, 0 nimmt sie weg"), ("6 bis 9", "Farbmarke"), ("X", "Ablehnen"), ("Enter", "Foto groß"), ("Pfeile", "Nächstes Foto"), ("Strg, Umschalt", "Mehrere wählen") })
                sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("96,*"), Children = { new TextBlock { Text = k, Foreground = Text, FontSize = 12 }, Pos(new TextBlock { Text = t, Foreground = Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap }, 1) } });
            return;
        }
        var one = sel.Count == 1 ? sel[0] : null;
        sp.Children.Add(new TextBlock { Name = "fv-info-name", Text = one?.Name ?? $"{sel.Count:N0} Fotos ausgewählt", Foreground = Text, FontSize = 14.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        FvInfoBewertung(v, sp, sel, one);
        sp.Children.Add(Head("Schlagwörter")); FvInfoSchlagwoerter(v, sp, sel);
        sp.Children.Add(Head("Alben")); FvInfoAlben(v, sp, sel);
        sp.Children.Add(Head(one is null ? "Auswahl" : "Aufnahme")); sp.Children.Add(FvInfoDaten(sel, one));
        sp.Children.Add(FvInfoAktionen(v, sel, one));
    }

    void FvInfoBewertung(FotoSicht v, StackPanel sp, List<PhotoItem> sel, PhotoItem? one)
    {
        int? rating = sel.All(p => p.Mark.Rating == sel[0].Mark.Rating) ? sel[0].Mark.Rating : null;
        var stars = new StackPanel { Name = "fv-stars", Orientation = Orientation.Horizontal, Spacing = 2 };
        for (var i = 1; i <= 5; i++)
        {
            var n = i; var on = rating >= i; var b = SimpleWords.Keep(SimpleWords.Named(Act("fv-star-" + i, on ? "★" : "☆", () => FvSterne(v, rating == n ? 0 : n)), i == 1 ? "1 Stern" : $"{i} Sterne"));
            b.FontSize = 19; b.Padding = new Thickness(4, 0); b.Margin = default; b.BorderThickness = default; b.Foreground = on ? Brush.Parse(C("#F2C94C", "#7A5B00")) : Muted; AutomationProperties.SetItemStatus(b, on ? "gesetzt" : ""); stars.Children.Add(b);
        }
        var rej = Act("fv-reject", rating == -1 ? "Abgelehnt" : "Ablehnen", () => FvSterne(v, rating == -1 ? 0 : -1)); rej.Margin = new Thickness(8, 0, 0, 0); rej.Padding = new Thickness(8, 3); rej.VerticalAlignment = VerticalAlignment.Center;
        if (rating == -1) QuietGold(rej); ToolTip.SetTip(rej, "Als abgelehnt markieren (X). Das Foto bleibt erhalten."); stars.Children.Add(rej);
        sp.Children.Add(stars);
        if (rating is null) sp.Children.Add(P("Verschiedene Sterne", Muted, 11.5));
        var mark = sel.All(p => p.Mark.Label == sel[0].Mark.Label) ? sel[0].Mark.Label : null; var dots = new StackPanel { Name = "fv-labels", Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var l in PhotoXmp.Labels)
        {
            var on = mark == l.Id; var b = SimpleWords.Keep(SimpleWords.Named(Act("fv-label-" + l.Id, "", () => FvFarbe(v, l.Id)), "Farbmarke " + l.Name + (on ? " (gesetzt)" : "")));
            b.Width = b.Height = 26; b.Padding = default; b.Margin = default; b.CornerRadius = new CornerRadius(13); b.BorderBrush = on ? Text : Edge; b.BorderThickness = new Thickness(on ? 2.5 : 1);
            b.HorizontalContentAlignment = HorizontalAlignment.Center; b.VerticalContentAlignment = VerticalAlignment.Center; b.Content = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = Brush.Parse(l.Hex) }; dots.Children.Add(b);
        }
        sp.Children.Add(dots);
        if (mark is { Length: > 0 } && PhotoXmp.Labels.All(l => l.Id != mark)) sp.Children.Add(P($"Farbmarke eines anderen Programms: {mark}", Muted, 11.5));
        if (one is { MarkProblem.Length: > 0 }) sp.Children.Add(new TextBlock { Name = "fv-mark-problem", Text = one.MarkProblem, Foreground = Brush.Parse(C("#F5A524", "#8A4B00")), FontSize = 12, TextWrapping = TextWrapping.Wrap });
    }

    void FvInfoSchlagwoerter(FotoSicht v, StackPanel sp, List<PhotoItem> sel)
    {
        var words = sel.SelectMany(p => p.Mark.Keywords).GroupBy(k => k, StringComparer.CurrentCultureIgnoreCase).OrderBy(g => g.Key, StringComparer.CurrentCultureIgnoreCase).ToList();
        var chips = new WrapPanel { Name = "fv-keywords", ItemSpacing = 5, LineSpacing = 5 }; var i = 0;
        foreach (var g in words.Take(40))
        {
            var word = g.Key;
            chips.Children.Add(Chip("fv-kw-" + i++, word + (g.Count() < sel.Count ? $" ({g.Count()})" : ""), $"Schlagwort „{word}“ entfernen",
                () => FvMarkieren(v, $"Schlagwort „{word}“ entfernt", m => m with { Keywords = m.Keywords.Where(k => !k.Equals(word, StringComparison.CurrentCultureIgnoreCase)).ToList() })));
        }
        if (words.Count > 0) sp.Children.Add(chips);
        if (words.Count > 40) sp.Children.Add(P($"… und {words.Count - 40} weitere", Muted, 11.5));
        var known = (v.S.Items ?? []).SelectMany(p => p.Mark.Keywords).Distinct(StringComparer.CurrentCultureIgnoreCase).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        sp.Children.Add(Adder("fv-kw", "Schlagwort hinzufügen", "Schlagwort, Enter", known, text =>
        {
            var news = text.Split([',', ';']).Select(PhotoXmp.CleanKeyword).OfType<string>().ToList(); if (news.Count == 0) return;
            FvMarkieren(v, "Schlagwort " + string.Join(", ", news.Select(n => $"„{n}“")), m => m with { Keywords = [.. m.Keywords, .. news.Where(n => !m.Keywords.Contains(n, StringComparer.CurrentCultureIgnoreCase))] });
            _ui.Post(() => FvFind<AutoCompleteBox>(v.Info, "fv-kw-add")?.Focus()); // mehrere hintereinander eintippen
        }));
    }

    /// <summary>Dieselben Alben wie in „Medien“ – ein Album gibt es nur einmal.</summary>
    void FvInfoAlben(FotoSicht v, StackPanel sp, List<PhotoItem> sel)
    {
        var s = v.S; var paths = sel.Select(p => p.Path).ToList(); var names = Albums.Albums().Select(a => a.Name).ToList(); var chips = new WrapPanel { Name = "fv-albums", ItemSpacing = 5, LineSpacing = 5 }; var i = 0;
        foreach (var name in names.Where(a => Albums.In(a).ToHashSet(StringComparer.OrdinalIgnoreCase).Overlaps(paths)))
            chips.Children.Add(Chip("fv-album-out-" + i++, name, $"Aus dem Album „{name}“ nehmen", () => { Albums.Remove(name, paths); s.Note = $"Aus „{name}“ genommen."; Show(PhotosKey); }));
        if (chips.Children.Count > 0) sp.Children.Add(chips);
        sp.Children.Add(Adder("fv-album", "In ein Album aufnehmen", "Album, vorhanden oder neu", names, text =>
        {
            if (PhotoXmp.CleanKeyword(text) is not { } name) return;
            name = names.FirstOrDefault(n => n.Equals(name, StringComparison.CurrentCultureIgnoreCase)) ?? name;
            var n = Albums.Add(name, paths); s.Note = n == 0 ? $"Schon im Album „{name}“." : $"{n} {(n == 1 ? "Foto" : "Fotos")} im Album „{name}“."; s.Open.Add("kopf:alben"); Show(PhotosKey);
        }));
    }

    Button Chip(string name, string label, string word, Action go)
    {
        var b = SimpleWords.Named(Act(name, label + "  ×", go), word); b.Margin = default; b.Padding = new Thickness(8, 3); b.CornerRadius = new CornerRadius(10); return b;
    }

    /// <summary>Eingabefeld mit Vorschlägen und „Dazu“ (Felder „name-add“ und „name-ok“).</summary>
    Control Adder(string name, string word, string hint, List<string> known, Action<string> go)
    {
        var box = new AutoCompleteBox { Name = name + "-add", PlaceholderText = hint, FontSize = 12, FilterMode = AutoCompleteFilterMode.ContainsOrdinal, MinimumPrefixLength = 1, ItemsSource = known }; AutomationProperties.SetName(box, word);
        box.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; go(box.Text ?? ""); } };
        var ok = SimpleWords.Named(Act(name + "-ok", "Dazu", () => go(box.Text ?? "")), word); ok.Margin = new Thickness(4, 0, 0, 0);
        return new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { box, Pos(ok, 1) } };
    }

    Control FvInfoDaten(List<PhotoItem> sel, PhotoItem? one)
    {
        var facts = new StackPanel { Name = "fv-facts", Spacing = 3 };
        TextBlock Fact(string k, string t)
        {
            var val = new TextBlock { Text = t, Foreground = Text, FontSize = 12, TextWrapping = TextWrapping.Wrap };
            facts.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("78,*"), Children = { new TextBlock { Text = k, Foreground = Muted, FontSize = 12 }, Pos(val, 1) } }); return val;
        }
        if (one is null)
        {
            Fact("Zeitraum", $"{sel.Min(p => p.Taken):dd.MM.yyyy} bis {sel.Max(p => p.Taken):dd.MM.yyyy}"); Fact("Größe", DiskMapView.Size(sel.Sum(p => p.Bytes)));
            return facts;
        }
        Fact(one.FromExif ? "Aufnahme" : "Dateidatum", one.Taken.ToString("ddd, dd.MM.yyyy HH:mm", De));
        if (one.Camera.Length > 0) Fact("Kamera", one.Camera);
        if (one.Lens.Length > 0) Fact("Objektiv", one.Lens);
        var exp = string.Join(" · ", new[] { one.Exposure, one.FNumber, one.Iso is { } iso ? "ISO " + iso : "", one.Focal }.Where(x => x.Length > 0)); if (exp.Length > 0) Fact("Belichtung", exp);
        var dim = Fact("Größe", DiskMapView.Size(one.Bytes));
        if (!one.CloudOnly) _fvMassArbeit.Start(() => { if (FotoBilder.Size(one.Path) is { } wh) _ui.Post(() => dim.Text = $"{wh.W} × {wh.H} · {DiskMapView.Size(one.Bytes)}"); });
        if (one.HasPlace) Fact("Ort", $"{Math.Abs(one.Lat!.Value).ToString("0.00000", De)}° {(one.Lat < 0 ? "Süd" : "Nord")}, {Math.Abs(one.Lon!.Value).ToString("0.00000", De)}° {(one.Lon < 0 ? "West" : "Ost")}");
        Fact("Ordner", one.Folder);
        return facts;
    }

    Control FvInfoAktionen(FotoSicht v, List<PhotoItem> sel, PhotoItem? one)
    {
        var s = v.S; var acts = new StackPanel { Spacing = 5, Margin = new Thickness(0, 6, 0, 0) };
        Button A(string name, string label, Action go) { var b = Act(name, label, go); b.Margin = default; b.HorizontalAlignment = HorizontalAlignment.Stretch; acts.Children.Add(b); return b; }
        if (one is not null)
        {
            if (s.Lupe is null) A("fv-open", "Groß ansehen", () => FvLupe(v, one));
            A("fv-edit", "In Bildbearbeitung öffnen", () => PhotosEdit(one.Path)); A("fv-show-folder", "Im Ordner zeigen", () => Launch(one.Folder));
            if (one.HasPlace) A("fv-near", "Fotos im Umkreis von 2 km", () => FvUmkreis(s, one.Lat!.Value, one.Lon!.Value, 2));
        }
        if (!s.AskTrash) { PlatteVorfrage(A("fv-trash", "In den Papierkorb …", () => FvPapierkorbFragen(v))); return acts; }
        var yes = PlatteZiel(Act("fv-trash-yes", "Ja, in den Papierkorb", () => { _ = FvPapierkorb(v); }, true), () => $"{FvAuswahl(s).Count} Foto(s), z. B. {string.Join(", ", FvAuswahl(s).Take(3).Select(p => $"„{p.Path}“"))}");
        acts.Children.Add(new Border { Name = "fv-trash-ask", Background = Brush.Parse("#33F59E0B"), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Child = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = sel.Count == 1 ? "Dieses Foto mit seinen Angaben in den Papierkorb legen?" : $"{sel.Count:N0} Fotos mit ihren Angaben in den Papierkorb legen?", Foreground = Text, FontSize = 12.5, TextWrapping = TextWrapping.Wrap },
            new WrapPanel { ItemSpacing = 6, LineSpacing = 6, Children = { yes, Act("fv-trash-no", "Nein", () => { s.AskTrash = false; FvInfo(v); }) } } } } });
        return acts;
    }

    void FvPapierkorbFragen(FotoSicht v) { v.S.AskTrash = true; v.S.Right = true; FvRaender(v); FvInfo(v); _ui.Post(() => FvFind<Border>(v.Info, "fv-trash-ask")?.BringIntoView()); }

    async Task FvPapierkorb(FotoSicht v)
    {
        var s = v.S; if (!s.AskTrash) return; s.AskTrash = false; var gone = new List<string>(); string? why = null; var sel = FvAuswahl(s); // ein zweiter Klick beim Warten zählt nicht
        if (!_fvDisk.IsCompleted) { s.Note = "Einen Moment, die letzte Änderung wird noch gespeichert."; FvNoteZeigen(); await _fvDisk; } // sonst entstünde die Seitendatei neu, wenn das Foto schon weg ist
        void Weg(string f) { if (TrashOverride is { } fake) fake(f); else RecycleBin.Move(f); }
        foreach (var p in sel)
            try
            {
                ChildWrite.Demand(CurrentPrincipal, p.Path, _core.Audit, checkName: false);
                var side = PhotoXmp.Belonging(p.Path); Weg(p.Path); gone.Add(p.Path);
                foreach (var x in side) Weg(x);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or PlatformNotSupportedException) { why = gone.Contains(p.Path) ? $"„{p.Name}“ liegt im Papierkorb, seine Angaben daneben ließen sich nicht mitnehmen: {e.Message}" : $"„{p.Name}“ bleibt, wo es ist. {e.Message}"; }
        var set = gone.ToHashSet(StringComparer.OrdinalIgnoreCase); 
        try { Albums.Forget(gone); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { why ??= "In den Alben stehen die Fotos noch: " + FriendlyError.Say(e); }
        s.Items?.RemoveAll(p => set.Contains(p.Path));
        s.Sel.Clear(); s.Current = s.Lupe = null; s.AskTrash = false;
        foreach (var g in s.Groups ?? []) g.RemoveAll(p => set.Contains(p.Path));
        s.Groups?.RemoveAll(g => g.Count < 2);
        if (gone.Count > 0) _core.Audit.Append(Principal.LocalOwner.Name, "photo.trash", $"{gone.Count} Fotos");
        s.Note = why is not null ? (gone.Count > 0 ? $"{gone.Count} von {sel.Count} im Papierkorb. " : "") + why : $"{gone.Count} {(gone.Count == 1 ? "Foto liegt im Papierkorb und lässt" : "Fotos liegen im Papierkorb und lassen")} sich dort wiederherstellen."; Show(PhotosKey);
    }

    /// <summary>Rechtsklick im Raster: groß ansehen, Sterne, Farbe, Favoriten, bearbeiten, Ordner, Papierkorb.</summary>
    ContextMenu FvMenue(FotoSicht v)
    {
        var m = new ContextMenu { Name = "fv-menu" };
        MenuItem I(string name, string header, Action go, string? key = null) { var i = new MenuItem { Name = name, Header = header }; if (key is not null) i.InputGesture = KeyGesture.Parse(key); i.Click += (_, _) => go(); return i; }
        void One(Action<PhotoItem> go) { if (v.Raster?.Current is { } p) go(p); }
        m.Items.Add(I("fv-m-open", "Groß ansehen", () => One(p => FvLupe(v, p)), "Enter"));
        var stars = new MenuItem { Name = "fv-m-stars", Header = "Sterne" };
        for (var i = 5; i >= 0; i--) { var n = i; stars.Items.Add(I("fv-m-star-" + i, i == 0 ? "Keine" : new string('★', i), () => FvSterne(v, n))); }
        stars.Items.Add(I("fv-m-reject", "Ablehnen", () => FvSterne(v, -1))); m.Items.Add(stars);
        var colors = new MenuItem { Name = "fv-m-colors", Header = "Farbmarke" };
        foreach (var l in PhotoXmp.Labels) colors.Items.Add(I("fv-m-color-" + l.Id, l.Name, () => FvMarkieren(v, "Farbe " + l.Name, x => x with { Label = l.Id })));
        colors.Items.Add(I("fv-m-color-none", "Keine", () => FvFarbe(v, ""))); m.Items.Add(colors);
        m.Items.Add(new Separator());
        m.Items.Add(I("fv-m-fav", "Zu den Favoriten", () => { var n = Albums.Add(Trendo.Core.Sys.PhotoAlbum.Favorites, FvAuswahl(v.S).Select(p => p.Path)); v.S.Note = $"{n} neu bei den Favoriten."; Show(PhotosKey); }));
        m.Items.Add(I("fv-m-edit", "In Bildbearbeitung öffnen", () => One(p => PhotosEdit(p.Path)))); m.Items.Add(I("fv-m-folder", "Im Ordner zeigen", () => One(p => Launch(p.Folder))));
        m.Items.Add(new Separator());
        m.Items.Add(I("fv-m-trash", "In den Papierkorb …", () => FvPapierkorbFragen(v), "Delete"));
        return m;
    }
}
