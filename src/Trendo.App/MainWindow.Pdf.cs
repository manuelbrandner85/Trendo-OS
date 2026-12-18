using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Trendo.Core;
using Trendo.Core.Sys;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0223 Trendo PDF (Stufe 1, P1–P6): eigenes PDF-Programm statt SumatraPDF/qpdf. Ansehen, Suchen, Lesezeichen, Markieren, Notizen,
/// Zusammenfügen, Seiten auswählen, Teilen, Drehen, Passwort, Formulare. Die geöffnete Datei wird nie überschrieben: Anmerkungen landen in
/// „Name (Trendo).pdf“, alle Werkzeuge schreiben neue Dateien daneben.</summary>
public partial class MainWindow
{
    public string? PdfPath { get; private set; }
    public int PdfPage { get; private set; }
    public int PdfPages { get; private set; }
    private string? _pdfPassword, _pdfZoom = "seite", _pdfMode;
    private double _pdfPercent = 100;
    private int _pdfRot; private bool _pdfDouble; private string _pdfMsg = "", _pdfQuery = "";
    private List<PdfView.Hit> _pdfHits = [];
    private IReadOnlyList<(double W, double H)> _pdfSizes = [];
    private bool _pdfLocked;

    private void InitPdf()
    {
        _showMap["pdf"] = PdfPageView;
        PageModules["pdf"] = "SYS-10"; // Dokumente
        ExtraPages.Add(("Trendo PDF", "pdf", ["pdf", "zusammenfügen", "teilen", "passwort", "formular", "markieren", "lesezeichen"]));
    }

    private void PdfSay(string m) { _pdfMsg = m; }

    /// <summary>T-0714 (B6 E2): Formularwerte der offenen PDF – vorher nur im Speicher bis „Ausgefüllt speichern“. Jetzt Rückgängig/Wiederholen (100 Schritte),
    /// Notsicherung im Takt der Hülle (<c>programme/sicherung/LINK-PDFFORM-*.tdoc</c>, atomar, für das Fenster gesperrt) und Wiederherstellen-Karte, die die PDF wieder öffnet.
    /// Stand: { "id": voller Pfad der PDF, "feld:&lt;Name&gt;": Wert (Ankreuzfeld „ja“/„nein“) }.</summary>
    public LinkSlot PdfFormLink
    {
        get
        {
            LinkSlot? me = null;
            me = Slot("pdf-form", "LINK-PDFFORM", "pdf-form", "pdf", "pdf-form", "Ein ausgefülltes PDF-Formular", "ausgefüllte PDF-Formulare",
                () => me?.Live?.DeepClone(),
                st =>
                {
                    me!.Live = st as System.Text.Json.Nodes.JsonObject;
                    if (me.Live?["id"]?.GetValue<string>() is { } id && File.Exists(id) && (PdfPath is null || !Trendo.Core.Programs.ProgramDocument.SameFile(PdfPath, id))) OpenPdf(id);
                },
                () => me?.Live is { } o && o.Any(kv => kv.Key != "id"),
                () => me?.Live?["id"]?.GetValue<string>() is { } id ? "Formular " + Path.GetFileName(id) : "PDF-Formular");
            return me;
        }
    }

    (string Pfad, string Satz)? _pdfAlt;
    /// <summary>T-0829e5: Eine Notsicherung aus der Zeit der kurzen Feldnamen auf volle Namen bringen. Was nicht eindeutig passt, steht mit Wert über dem Formular; das Feld behält den Wert der Datei.</summary>
    void PdfAlteNamen(string pfad, List<string> namen, LinkField[] felder)
    {
        if (PdfFormLink.Live is not { } live || live["id"]?.GetValue<string>() != pfad) return; const string V = "feld:";
        var roh = live.Where(kv => kv.Key.StartsWith(V, StringComparison.Ordinal) && kv.Value is not null).ToDictionary(kv => kv.Key[V.Length..], kv => kv.Value!.GetValue<string>(), StringComparer.Ordinal);
        if (roh.Keys.All(namen.Contains) && felder.All(f => roh.ContainsKey(f.Key[V.Length..]))) return; // jetziger Stand: jedes Feld mit vollem Namen
        var offen = PdfFormular.NichtZugeordnet(namen, roh, true, felder.ToDictionary(f => f.Key[V.Length..], f => f.Read(), StringComparer.Ordinal)); var voll = PdfFormular.Zuordnen(namen, roh); var neu = new System.Text.Json.Nodes.JsonObject { ["id"] = pfad };
        foreach (var f in felder) neu[f.Key] = voll.TryGetValue(f.Key[V.Length..], out var w) ? w : f.Read();
        PdfFormLink.Live = neu; _pdfAlt = offen.Count == 0 ? null : (pfad, "Aus der Sicherung bitte prüfen: " + string.Join(" ", offen.Select(a => a.Satz(a.Wert))));
    }

    /// <summary>PDF öffnen (auch per Test). Mit Passwortschutz erscheint zuerst die Passwortabfrage.</summary>
    /// <summary>Zuletzt geöffnete PDFs (für die Startseite) – nur Pfade, im eigenen Datenordner.</summary>
    public List<string> PdfRecent() => [.. PdfRecentRoh().Where(p => PfadLokal(p) && File.Exists(p))];
    /// <summary>T-0829e: zuletzt geöffnete PDFs auf Netzlaufwerken – nur die Namen, ohne sie anzusprechen; geöffnet werden sie erst auf Klick.</summary>
    public List<string> PdfRecentNetz() => [.. PdfRecentRoh().Where(p => PfadImNetz(p))];
    List<string> PdfRecentRoh()
    {
        try { var f = Path.Combine(_core.DataRoot, "pdf-zuletzt.json"); return File.Exists(f) ? [.. (System.Text.Json.JsonSerializer.Deserialize<List<string?>>(File.ReadAllText(f)) ?? []).OfType<string>()] : []; }
        catch (System.Text.Json.JsonException) { return []; }
    }
    void PdfRemember(string path)
    {
        var l = PdfRecentRoh(); l.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase)); l.Insert(0, path);
        try { File.WriteAllText(Path.Combine(_core.DataRoot, "pdf-zuletzt.json"), System.Text.Json.JsonSerializer.Serialize(l.Take(12))); } catch (IOException) { }
    }

    public void OpenPdf(string path, string? password = null)
    {
        PdfTools.Info info;
        try { info = PdfTools.Read(path, password); } // T-0832: erst prüfen – eine beschädigte oder präparierte Datei wird gemeldet und nie zur offenen PDF
        catch (PdfNichtLesbarException e) { PdfPath = null; PdfPages = 0; _pdfSizes = []; _pdfLocked = false; PdfSay(e.Message); return; }
        PdfRemember(path);
        PdfPath = path; _pdfPassword = password; PdfPage = 0; _pdfHits = []; _pdfQuery = ""; _pdfMode = null;
        _pdfLocked = info.NeedsPassword;
        if (_pdfLocked) { PdfPages = 0; _pdfSizes = []; PdfSay(password is null ? "Diese PDF ist mit einem Passwort geschützt." : "Das Passwort stimmt nicht."); }
        else
        {
            try { _pdfSizes = PdfView.Sizes(path, password); PdfPages = _pdfSizes.Count; _pdfWartet = false; }
            catch (PdfBesetztException e) { PdfPages = 0; _pdfSizes = []; _pdfWartet = true; PdfNachzeichnen(); PdfSay($"{Path.GetFileName(path)}: {e.Message}"); return; } // kommt das Ergebnis noch, öffnet PdfNachgereicht die Datei
            catch (PDFtoImage.Exceptions.PdfException) { PdfPath = null; PdfPages = 0; _pdfSizes = []; PdfSay($"„{Path.GetFileName(path)}“ ist keine lesbare PDF-Datei."); return; }
            PdfSay($"{Path.GetFileName(path)} · {PdfPages} {(PdfPages == 1 ? "Seite" : "Seiten")}{(info.Encrypted ? " · geschützt" : "")}");
        }
        _core.Audit.Append(Principal.LocalOwner.Name, "pdf.open", Path.GetFileName(path));
    }

    bool _pdfWartet; string? _pdfNach; bool _pdfHoert;
    /// <summary>T-0829e2 (W2): Auf dieser Seite fehlt noch etwas, das PDFium im Hintergrund liest – neu zeichnen, sobald es da ist.</summary>
    void PdfNachzeichnen()
    {
        _pdfNach = _pdfWartet ? "pdf" : CurrentView; if (_pdfHoert) return; _pdfHoert = true;
        PdfView.Nachgereicht += PdfNachgereicht; Closed += (_, _) => PdfView.Nachgereicht -= PdfNachgereicht;
    }
    void PdfNachgereicht() => _ui.Post(() =>
    {
        if (_ddZu || _pdfNach is not { } seite) return; _pdfNach = null;
        if (_pdfWartet && PdfPath is { } p) { _pdfWartet = false; OpenPdf(p, _pdfPassword); }
        if (CurrentView == seite) Show(seite);
    });

    public void PdfGo(int page) { if (PdfPages == 0) return; PdfPage = Math.Clamp(page, 0, PdfPages - 1); }

    private async Task<string[]?> PickPdf(string field, bool multiple)
    {
        var req = new PickRequest(field, false, multiple, ["pdf"]);
        if (PickOverride is { } fake) return await fake(req);
        var got = await PickOpenFiles(new FilePickerOpenOptions { Title = "PDF wählen", AllowMultiple = multiple,
            FileTypeFilter = [new FilePickerFileType("PDF") { Patterns = ["*.pdf"] }] });
        return got.Select(f => f.TryGetLocalPath()).OfType<string>().ToArray();
    }

    /// <summary>Freier Dateiname neben der Vorlage: „Name-zusatz.pdf“, bei Bedarf „Name-zusatz (2).pdf“.</summary>
    /// <summary>Neuer Name neben <paramref name="input"/>. T-0829e6: im Kinderprofil derselbe Zielschutz wie überall (nur freigegebene Orte, keine ausführbare Endung).</summary>
    private string Beside(string input, string suffix, string ext = ".pdf")
    {
        var dir = Path.GetDirectoryName(Path.GetFullPath(input))!; var stem = Path.GetFileNameWithoutExtension(input);
        var f = Path.Combine(dir, stem + suffix + ext);
        for (var i = 2; File.Exists(f) || Directory.Exists(f); i++) f = Path.Combine(dir, $"{stem}{suffix} ({i}){ext}");
        return ext.Length == 0 ? UserDirFixedNames(f) : UserFile(f);
    }

    /// <summary>Arbeitskopie für Anmerkungen: Original bleibt unverändert.</summary>
    private string WorkingCopy()
    {
        var p = PdfPath!;
        return Path.GetFileNameWithoutExtension(p).EndsWith("(Trendo)", StringComparison.Ordinal) ? UserFile(p) : Beside(p, " (Trendo)");
    }

    private void ApplyEdit(Action<string, string> edit, string done)
    {
        var tmp = Path.Combine(Path.GetTempPath(), $"trendo-pdf-{Guid.NewGuid():N}.pdf");
        try
        {
            var target = WorkingCopy(); // T-0829e6: im Kinderprofil geprüft – eine Absage wird gemeldet
            edit(PdfPath!, tmp);
            File.Copy(tmp, target, true);
            var page = PdfPage; OpenPdf(target, _pdfPassword); PdfGo(page);
            PdfSay($"{done} – gespeichert in {Path.GetFileName(target)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { PdfSay("Nicht gespeichert: " + Trendo.Core.FriendlyError.Say(ex)); }
        finally { try { File.Delete(tmp); } catch (IOException) { } }
    }

    /// <summary>T-0829e2 (B3): was beim Neuzusammenstellen nicht mitkam – und dass Anlagen trotz fehlender Seiten noch drinstecken.</summary>
    string PdfNachsatz(List<string> verlust, bool seitenFehlen = false, string? datei = null)
    {
        string? anlagen = null; if (seitenFehlen) try { anlagen = PdfBestand.Lesen(datei ?? PdfPath!, datei is null ? _pdfPassword : null).AnlagenHinweis(new(true, false)); } catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException or PdfSharp.Pdf.IO.PdfReaderException) { }
        return PwVerlustSatz("Nicht übernommen", verlust, anlagen is null ? [] : [anlagen]) is { Length: > 0 } s ? " " + s : "";
    }
    private void PdfTool(Func<string> run)
    {
        try { PdfSay(run()); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or PdfSharp.Pdf.IO.PdfReaderException) { PdfSay("Hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex)); }
        Show("pdf");
    }

    private int Dpi()
    {
        if (_pdfSizes.Count == 0) return 96;
        var (w, h) = _pdfSizes[PdfPage]; if (_pdfRot % 180 != 0) (w, h) = (h, w);
        var pages = _pdfDouble && PdfPage + 1 < PdfPages ? 2 : 1;
        var dpi = _pdfZoom switch { "seite" => 72 * Math.Min(600 / h, 860.0 / pages / w), "breite" => 72 * 860.0 / pages / w, _ => 72 * _pdfPercent / 100 };
        return (int)Math.Clamp(dpi, 20, 400);
    }

    /// <summary>Eigene dunkle Fläche: das Fensterglas lässt sonst den Desktop durchscheinen, Text und Werkzeuge wären schwer lesbar.</summary>
    private Control PdfPageView() => new Border { Name = "pdf-page-root", Background = PageSurface, CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Child = PdfShell() };

    private Control PdfShell()
    {
        var g = new Grid { RowDefinitions = new RowDefinitions("Auto,*") };
        g.Children.Add(PageHead("Trendo PDF"));
        var body = PdfPageBody(); Grid.SetRow(body, 1); g.Children.Add(body);
        return g;
    }

    private Control PdfPageBody()
    {
        var root = new Grid { ColumnDefinitions = new ColumnDefinitions("230,*"), RowDefinitions = new RowDefinitions("Auto,Auto,*") };
        Button B(string name, string label, Action go, string? tip = null, bool on = true)
        {
            var b = new Button { Name = name, Content = label, Margin = new Thickness(0, 0, 5, 5), Padding = new Thickness(10, 4), IsEnabled = on };
            if (tip is not null) ToolTip.SetTip(b, tip);
            b.Click += (_, _) => { go(); Show("pdf"); };
            return b;
        }
        // Kopf: Öffnen und Neu
        var head = new WrapPanel { Name = "pdf-head" }; // T-0822b: Knopfleiste der PDF-Seite
        var open = new Button { Name = "pdf-open", Content = "PDF öffnen …", Background = Accent, Margin = new Thickness(0, 0, 5, 5), Padding = new Thickness(12, 4) };
        open.Click += async (_, _) =>
        {
            if (await PickPdf("pdf-open", false) is [var f, ..])
                try { OpenPdf(f); }
                catch (Exception e) when (e is InvalidOperationException or InvalidDataException or IOException or UnauthorizedAccessException) // Klick-Audit 01.11.2026: keine PDF → Hinweis statt Absturz
                { PdfPath = null; PdfPages = 0; _pdfSizes = []; PdfSay($"„{Path.GetFileName(f)}“ ist keine lesbare PDF-Datei."); }
            Show("pdf");
        };
        head.Children.Add(open);
        head.Children.Add(B("pdf-new", "Neue leere PDF", () =>
        {
            var dir = Path.Combine(ProjectsRoot, "Dokumente"); Directory.CreateDirectory(dir);
            var f = Beside(Path.Combine(dir, $"{DateTime.Now:yyyy-MM-dd}-neu.pdf"), "");
            PdfTools.NewBlank(f); OpenPdf(f);
        }));
        head.Children.Add(new TextBlock { Name = "pdf-msg", Text = _pdfMsg, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 5), TextWrapping = TextWrapping.Wrap, MaxWidth = 760 });
        if (LinkRecoveryCard(PdfLink) is { } recCard) head.Children.Add(recCard); // T-0711: nicht gespeicherte Seitenfolge aus einer früheren Sitzung
        if (LinkRecoveryCard(PdfFormLink) is { } formCard) head.Children.Add(formCard); // T-0714: nicht gespeicherte Formularwerte aus einer früheren Sitzung
        Grid.SetColumnSpan(head, 2); root.Children.Add(head);

        if (PdfPath is null || !File.Exists(PdfPath))
        {
            var start = PdfStartView();
            Grid.SetRow(start, 1); Grid.SetRowSpan(start, 2); Grid.SetColumnSpan(start, 2); root.Children.Add(start);
            return root;
        }
        if (_pdfWartet)
        {
            var warten = P(_pdfMsg, null, 13); warten.Name = "pdf-wartet"; warten.Margin = new Thickness(0, 12, 0, 0); warten.HorizontalAlignment = HorizontalAlignment.Left; warten.VerticalAlignment = VerticalAlignment.Top;
            Grid.SetRow(warten, 2); Grid.SetColumnSpan(warten, 2); root.Children.Add(warten); return root;
        }
        if (_pdfLocked)
        {
            var pw = new TextBox { Name = "pdf-unlock-pw", PasswordChar = '•', Width = 220, PlaceholderText = "Passwort" };
            var go = new Button { Name = "pdf-unlock", Content = "Öffnen", Background = Accent, Margin = new Thickness(8, 0, 0, 0) };
            go.Click += (_, _) => { OpenPdf(PdfPath!, pw.Text); Show("pdf"); };
            var lockRow = new StackPanel { Orientation = Orientation.Horizontal, Children = { pw, go } };
            Grid.SetRow(lockRow, 1); Grid.SetColumnSpan(lockRow, 2); root.Children.Add(lockRow);
            return root;
        }

        // Leiste: Blättern, Zoom, Ansicht (P1)
        var bar = new WrapPanel();
        bar.Children.Add(B("pdf-first", "⏮", () => PdfGo(0), "Erste Seite"));
        bar.Children.Add(B("pdf-prev", "◀", () => PdfGo(PdfPage - (_pdfDouble ? 2 : 1)), "Vorherige Seite"));
        var pageBox = new TextBox { Name = "pdf-page", [WorkSurface.KindProperty] = "PDF-Seite", Text = (PdfPage + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), Width = 56, Margin = new Thickness(0, 0, 4, 5) };
        pageBox.KeyDown += (_, e) => { if (e.Key == Key.Enter && int.TryParse(pageBox.Text, out var n)) { PdfGo(n - 1); Show("pdf"); } };
        bar.Children.Add(pageBox);
        bar.Children.Add(new TextBlock { Name = "pdf-pages-label", Text = $"von {PdfPages}", Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 5) });
        bar.Children.Add(B("pdf-next", "▶", () => PdfGo(PdfPage + (_pdfDouble ? 2 : 1)), "Nächste Seite"));
        bar.Children.Add(B("pdf-last", "⏭", () => PdfGo(PdfPages - 1), "Letzte Seite"));
        bar.Children.Add(B("pdf-fit-page", "Ganze Seite", () => _pdfZoom = "seite"));
        bar.Children.Add(B("pdf-fit-width", "Breite", () => _pdfZoom = "breite"));
        bar.Children.Add(B("pdf-100", "100 %", () => { _pdfZoom = "prozent"; _pdfPercent = 100; }));
        bar.Children.Add(B("pdf-zoom-out", "−", () => { _pdfZoom = "prozent"; _pdfPercent = Math.Max(25, (_pdfZoom == "prozent" ? _pdfPercent : 100) - 25); }, "Verkleinern"));
        bar.Children.Add(B("pdf-zoom-in", "+", () => { _pdfZoom = "prozent"; _pdfPercent = Math.Min(400, _pdfPercent + 25); }, "Vergrößern"));
        bar.Children.Add(B("pdf-double", _pdfDouble ? "Einzelseite" : "Doppelseite", () => _pdfDouble = !_pdfDouble));
        bar.Children.Add(B("pdf-rotate-view", "Ansicht drehen ⟳", () => _pdfRot = (_pdfRot + 90) % 360));
        bar.Children.Add(B("pdf-fullscreen", WindowState == WindowState.FullScreen ? "Vollbild aus" : "Vollbild", () => WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen));
        var org = B("pdf-organize-start", _pdfOrg is null ? "Seiten ordnen" : "Ordnen beenden", () => { if (_pdfOrg is null) PdfOrgStart(); else PdfOrgCancel(); }); if (_pdfOrg is not null) org.Background = Accent;
        if (_pdfOrg is not null) bar.Children.Clear(); // beim Ordnen zählen nur die Ordnen-Werkzeuge
        bar.Children.Insert(0, org);
        Grid.SetRow(bar, 1); Grid.SetColumnSpan(bar, 2); root.Children.Add(bar);
        if (_pdfOrg is not null) { var ov = PdfOrganizeView(); Grid.SetRow(ov, 2); Grid.SetColumnSpan(ov, 2); root.Children.Add(ov); return root; }

        // Seitenleiste: Suche, Lesezeichen, Markieren, Werkzeuge, Formular
        var side = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 10, 0) };
        var search = new TextBox { Name = "pdf-search", Text = _pdfQuery, PlaceholderText = "Im PDF suchen …" };
        search.KeyDown += (_, e) =>
        {
            if (e.Key != Key.Enter) return;
            _pdfQuery = search.Text ?? "";
            try { _pdfHits = PdfView.Search(PdfPath!, _pdfQuery, _pdfPassword); } catch (InvalidOperationException ex) { _pdfHits = []; PdfSay("Suche: " + ex.Message); Show("pdf"); return; }
            PdfSay(_pdfHits.Count == 0 ? $"„{_pdfQuery}“ nicht gefunden." : $"„{_pdfQuery}“: {_pdfHits.Count} Treffer");
            if (_pdfHits.Count > 0) PdfGo(_pdfHits[0].Page);
            Show("pdf");
        };
        side.Children.Add(search);
        var hits = new StackPanel { Spacing = 2 };
        for (var i = 0; i < Math.Min(_pdfHits.Count, 40); i++)
        {
            var h = _pdfHits[i];
            hits.Children.Add(B("pdf-hit-" + i, $"S. {h.Page + 1}: {h.Snippet}", () => PdfGo(h.Page)));
        }
        if (_pdfHits.Count > 0) side.Children.Add(new ScrollViewer { MaxHeight = 160, Content = hits });
        List<PdfView.Bookmark> marks; try { marks = PdfView.Bookmarks(PdfPath!, _pdfPassword); } catch (InvalidOperationException ex) { marks = []; if (ex is PdfBesetztException) PdfNachzeichnen(); }
        if (marks.Count > 0)
        {
            var bm = new StackPanel { Spacing = 1 };
            for (var i = 0; i < Math.Min(marks.Count, 200); i++)
            {
                var m = marks[i];
                var b = B("pdf-bm-" + i, m.Title, () => { if (m.Page >= 0) PdfGo(m.Page); }); b.Margin = new Thickness(m.Level * 12, 0, 0, 2); b.Background = Brushes.Transparent;
                bm.Children.Add(b);
            }
            side.Children.Add(new Expander { Header = $"Lesezeichen ({marks.Count})", IsExpanded = true, Content = new ScrollViewer { MaxHeight = 180, Content = bm } });
        }
        side.Children.Add(B("pdf-copy-text", "Text der Seite kopieren", () =>
        {
            string t; try { t = PdfView.Text(PdfPath!, PdfPage, _pdfPassword); } catch (InvalidOperationException ex) { PdfSay(ex.Message); return; }
            if (Clipboard is { } cb) _ = cb.SetTextAsync(t);
            PdfSay(t.Length == 0 ? "Diese Seite hat keinen Text (vielleicht ein Scan – dann hilft „Texterkennung“ darunter)." : $"{t.Length} Zeichen kopiert.");
        }));

        // P5 Markieren und Notizen
        var noteText = new TextBox { Name = "pdf-note-text", PlaceholderText = "Text für Notiz", AcceptsReturn = true, Height = 54, TextWrapping = TextWrapping.Wrap };
        var markRow = new WrapPanel();
        foreach (var (mode, label) in new[] { ("Highlight", "Markieren"), ("Underline", "Unterstreichen"), ("StrikeOut", "Durchstreichen"), ("Note", "Notiz setzen") })
        {
            var on = _pdfMode == mode;
            var b = B("pdf-mark-" + mode.ToLowerInvariant(), label, () => _pdfMode = on ? null : mode);
            if (on) b.Background = Accent;
            markRow.Children.Add(b);
        }
        side.Children.Add(new Expander { Header = "Markieren & Notizen", IsExpanded = _pdfMode is not null, Content = new StackPanel { Spacing = 4, Children = {
            markRow, noteText, P(_pdfMode is null ? "Art wählen, dann auf der Seite ziehen (Notiz: klicken). Gespeichert wird in einer Kopie." : _pdfRot != 0 ? "Zum Markieren die Ansicht wieder gerade drehen." : "Jetzt auf der Seite ziehen bzw. klicken.", null, 11) } } });

        side.Children.Add(PdfSignBox()); side.Children.Add(PdfOcrBox()); // F3: Unterschreiben, Texterkennung

        // P3/P4 Werkzeuge
        var tools = new StackPanel { Spacing = 4 };
        var merge = new Button { Name = "pdf-merge", Content = "Mit weiteren PDFs zusammenfügen …", Margin = new Thickness(0, 0, 0, 4) };
        merge.Click += async (_, _) =>
        {
            if (await PickPdf("pdf-merge", true) is not { Length: > 0 } more) return;
            PdfTool(() => { var v = new List<string>(); var o = Beside(PdfPath!, "-zusammen"); var n = PdfTools.Merge([PdfPath!, .. more], o, _core.Audit, v); return $"Zusammengefügt: {Path.GetFileName(o)} ({n} Seiten).{PdfNachsatz(v)}"; });
        };
        tools.Children.Add(merge);
        var spec = new TextBox { Name = "pdf-select-spec", PlaceholderText = "Seiten, z. B. 1-3,5,8-z", Width = 150 };
        var selGo = new Button { Name = "pdf-select-go", Content = "Als neue PDF" };
        selGo.Click += (_, _) => PdfTool(() => { var v = new List<string>(); var o = Beside(PdfPath!, "-seiten"); var n = PdfTools.SelectPages(PdfPath!, spec.Text ?? "", o, _core.Audit, v); return $"{n} Seiten gespeichert: {Path.GetFileName(o)}.{PdfNachsatz(v, n < _pdfSizes.Count)}"; });
        tools.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { spec, selGo } });
        var every = new TextBox { Name = "pdf-split-n", Text = "1", Width = 50 };
        var split = new Button { Name = "pdf-split-go", Content = "Teilen (Seiten je Datei)" };
        split.Click += (_, _) => PdfTool(() => { var v = new List<string>(); var dir = Beside(PdfPath!, "-teile", ""); var n = int.TryParse(every.Text, out var x) ? x : 1; var files = PdfTools.Split(PdfPath!, dir, n, _core.Audit, verlust: v); return $"{files.Count} Dateien im Ordner {Path.GetFileName(dir)}.{PdfNachsatz(v, files.Count > 1)}"; });
        tools.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { every, split } });
        var rotSpec = new TextBox { Name = "pdf-rot-spec", PlaceholderText = "Seiten (leer = alle)", Width = 120 };
        var rotRow = new WrapPanel { Children = { rotSpec } };
        foreach (var deg in new[] { 90, 180, 270 })
        {
            var b = new Button { Name = "pdf-rot-" + deg, Content = deg + "°", Margin = new Thickness(4, 0, 0, 0) };
            b.Click += (_, _) => PdfTool(() => { var o = Beside(PdfPath!, "-gedreht"); PdfTools.Rotate(PdfPath!, o, deg, string.IsNullOrWhiteSpace(rotSpec.Text) ? null : rotSpec.Text, _core.Audit); return $"Gedreht gespeichert: {Path.GetFileName(o)}"; });
            rotRow.Children.Add(b);
        }
        tools.Children.Add(rotRow);
        var pwNew = new TextBox { Name = "pdf-pw-new", PasswordChar = '•', PlaceholderText = "Neues Passwort", Width = 150 };
        var enc = new Button { Name = "pdf-encrypt", Content = "Schützen" };
        enc.Click += (_, _) => PdfTool(() => { var o = Beside(PdfPath!, "-geschuetzt"); PdfTools.Encrypt(PdfPath!, o, pwNew.Text ?? "", null, _pdfPassword, _core.Audit); return $"Mit Passwort gespeichert: {Path.GetFileName(o)}"; });
        tools.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { pwNew, enc } });
        if (PdfTools.Read(PdfPath!, _pdfPassword).Encrypted)
        {
            var dec = new Button { Name = "pdf-decrypt", Content = "Passwortschutz entfernen" };
            dec.Click += (_, _) => PdfTool(() => { var o = Beside(PdfPath!, "-offen"); PdfTools.Decrypt(PdfPath!, o, _pdfPassword ?? "", _core.Audit); return $"Ohne Passwort gespeichert: {Path.GetFileName(o)}"; });
            tools.Children.Add(dec);
        }
        var info = PdfTools.Read(PdfPath!, _pdfPassword);
        tools.Children.Add(new TextBlock { Name = "pdf-info", Text = $"{info.Pages} Seiten · {(info.Encrypted ? "mit Passwort geschützt" : "nicht geschützt")}{(info.Title is { } t ? " · " + t : "")}", Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap });
        side.Children.Add(new Expander { Header = "Werkzeuge", IsExpanded = false, Content = tools });

        // P6 Formular
        List<PdfTools.Field> fields;
        try { fields = PdfTools.Fields(PdfPath!); } catch (Exception ex) when (ex is InvalidOperationException or PdfSharp.Pdf.IO.PdfReaderException) { fields = []; }
        if (fields.Count > 0)
        {
            var form = new StackPanel { Spacing = 3 };
            var inputs = new Dictionary<string, Func<string>>();
            var linked = new List<LinkField>(); // T-0714: Formularwerte hängen an Rückgängig und Notsicherung der Hülle
            foreach (var f in fields.Take(80))
            {
                if (f.Kind == "Ankreuzfeld")
                {
                    var cb = new CheckBox { Name = "pdf-field-" + f.Name, Content = f.Name, IsChecked = f.Value == "ja", Foreground = Text };
                    inputs[f.Name] = () => cb.IsChecked == true ? "ja" : "nein"; form.Children.Add(cb); linked.Add(LinkField.Of("feld:" + f.Name, cb));
                }
                else
                {
                    var tb = new TextBox { Name = "pdf-field-" + f.Name, Text = f.Value, PlaceholderText = f.Name };
                    inputs[f.Name] = () => tb.Text ?? ""; form.Children.Add(new TextBlock { Text = f.Name, Foreground = Muted, FontSize = 11 }); form.Children.Add(tb); linked.Add(LinkField.Of("feld:" + f.Name, tb));
                }
            }
            var fill = new Button { Name = "pdf-fill-go", Content = "Ausgefüllt speichern", Background = Accent };
            fill.Click += (_, _) => PdfTool(() =>
            {
                var o = Beside(PdfPath!, "-ausgefuellt");
                var missing = PdfTools.Fill(PdfPath!, o, inputs.ToDictionary(k => k.Key, k => k.Value()), _core.Audit);
                _pdfAlt = null; LinkClose(PdfFormLink); // T-0714: ausgefüllt gespeichert – Entwurf und Notsicherung weg
                OpenPdf(o);
                return $"Formular gespeichert: {Path.GetFileName(o)}" + (missing.Count > 0 ? $" ({missing.Count} Felder unbekannt)" : "");
            });
            form.Children.Add(fill);
            PdfAlteNamen(Path.GetFullPath(PdfPath!), [.. fields.Select(f => f.Name)], [.. linked]);
            LinkFormFields(PdfFormLink, Path.GetFullPath(PdfPath!), [.. linked]);
            if (_pdfAlt is { } alt && alt.Pfad == Path.GetFullPath(PdfPath!)) form.Children.Insert(0, new TextBlock { Name = "pdf-form-hinweis", Text = alt.Satz, Foreground = BueroWarn, FontSize = 12, TextWrapping = TextWrapping.Wrap });
            form.Children.Insert(0, LinkUndoRow(PdfFormLink));
            side.Children.Add(new Expander { Header = $"Formular ({fields.Count} Felder)", IsExpanded = true, Content = form });
        }
        var sideScroll = new ScrollViewer { Content = side, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetRow(sideScroll, 2); root.Children.Add(sideScroll);

        // Seite(n) zeichnen
        var dpi = Dpi();
        var pagesRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, HorizontalAlignment = HorizontalAlignment.Center };
        for (var k = 0; k < (_pdfDouble ? 2 : 1) && PdfPage + k < PdfPages; k++)
        {
            var index = PdfPage + k;
            Avalonia.Media.Imaging.Bitmap bmp; int pw, ph;
            try { bmp = PdfView.Render(PdfPath!, index, dpi, _pdfRot, _pdfPassword, out pw, out ph); }
            catch (PdfBesetztException ex) { PdfNachzeichnen(); pagesRow.Children.Add(P(ex.Message, Text).Also(t => { t.Name = "pdf-seite-wartet"; t.MaxWidth = 520; })); continue; }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or DllNotFoundException or PDFtoImage.Exceptions.PdfException) { pagesRow.Children.Add(P("Seite lässt sich nicht zeichnen: " + Trendo.Core.FriendlyError.Say(ex), Text)); continue; }
            var img = new Image { Name = "pdf-image-" + k, Source = bmp, Width = pw, Height = ph, Stretch = Stretch.Fill }; // 1 Bildpunkt = 1 Einheit, passt zur Umrechnung in PDF-Punkte
            var canvas = new Canvas { Width = pw, Height = ph, Background = Brushes.Transparent, Cursor = _pdfMode is null ? Cursor.Default : new Cursor(StandardCursorType.Cross) };
            var rect = new Rectangle { Stroke = Accent, StrokeThickness = 1.5, Fill = Brush.Parse("#33C9A227"), IsVisible = false };
            canvas.Children.Add(rect);
            Point? start = null;
            canvas.PointerPressed += (_, e) => { if (_pdfMode is null || _pdfRot != 0) return; start = e.GetPosition(canvas); Canvas.SetLeft(rect, start.Value.X); Canvas.SetTop(rect, start.Value.Y); rect.Width = rect.Height = 0; rect.IsVisible = _pdfMode != "Note"; };
            canvas.PointerMoved += (_, e) =>
            {
                if (start is not { } s0 || _pdfMode == "Note") return;
                var p = e.GetPosition(canvas);
                Canvas.SetLeft(rect, Math.Min(s0.X, p.X)); Canvas.SetTop(rect, Math.Min(s0.Y, p.Y)); rect.Width = Math.Abs(p.X - s0.X); rect.Height = Math.Abs(p.Y - s0.Y);
            };
            canvas.PointerReleased += (_, e) =>
            {
                if (start is not { } s0) return; start = null;
                var p = e.GetPosition(canvas);
                PdfMarkAt(index, s0, p, dpi, noteText.Text ?? "");
                Show("pdf");
            };
            pagesRow.Children.Add(new Border { BoxShadow = BoxShadows.Parse("0 4 18 0 #66000000"), Child = new Grid { Children = { img, canvas } } });
        }
        var view = new ScrollViewer { Name = "pdf-view", Content = pagesRow, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        var viewGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { PdfThumbStrip(), Pos(view, 1) } };
        Grid.SetRow(viewGrid, 2); Grid.SetColumn(viewGrid, 1); root.Children.Add(viewGrid);
        return root;
    }

    /// <summary>Bildpunkte der gezeichneten Seite in PDF-Punkte umrechnen und Anmerkung setzen (auch für Tests).</summary>
    public void PdfMarkAt(int pageIndex, Point a, Point b, int dpi, string note)
    {
        if (_pdfMode is null || PdfPath is null) return;
        var k = 72.0 / dpi; var hPt = _pdfSizes[pageIndex].H;
        if (_pdfMode == "Sign") { PdfSignAt(pageIndex, b.X * k, b.Y * k); return; } // F3: Unterschrift an die Klickstelle
        var x = Math.Min(a.X, b.X) * k; var w = Math.Abs(a.X - b.X) * k;
        var yTop = Math.Min(a.Y, b.Y) * k; var h = Math.Abs(a.Y - b.Y) * k;
        var y = hPt - yTop - h;
        if (_pdfMode == "Note")
        {
            if (string.IsNullOrWhiteSpace(note)) { PdfSay("Bitte zuerst den Text für die Notiz eingeben."); return; }
            ApplyEdit((i, o) => PdfTools.AddNote(i, o, pageIndex, a.X * k, hPt - a.Y * k, note, _core.Audit), "Notiz gesetzt");
            return;
        }
        if (w < 2 || h < 2) { PdfSay("Bitte über den Text ziehen."); return; }
        var kind = Enum.Parse<PdfTools.Mark>(_pdfMode);
        ApplyEdit((i, o) => PdfTools.AddMark(i, o, pageIndex, kind, x, y, w, h, string.IsNullOrWhiteSpace(note) ? null : note, _core.Audit), kind switch { PdfTools.Mark.Highlight => "Markiert", PdfTools.Mark.Underline => "Unterstrichen", _ => "Durchgestrichen" });
    }

    /// <summary>Für Tests: Markier-Art wählen wie über die Knöpfe.</summary>
    public void PdfSetMode(string? mode) => _pdfMode = mode;
}
