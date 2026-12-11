#nullable enable
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;

namespace Fensterlauf;

/// <summary>Fläche eines Fensters. Ordnet die Elemente nach ihren Ankern an, wenn sich die Größe ändert.</summary>
public sealed class Flaeche(Programmlauf lauf, string id, string titel, double b, double h, double minB, double minH) : Panel
{
    readonly Dictionary<Control, (double X, double Y, double B, double H, string Anker)> _platz = [];
    readonly List<(string Id, string Gruppe, string Text, string Taste)> _menue = [];
    public string Id => id;
    public string Titel => titel;
    public (double B, double H, double MinB, double MinH) Groesse => (b, h, minB, minH);
    /// <summary>Menüleiste und Fläche zusammen, so wie sie im Fenster stehen.</summary>
    public DockPanel Ganz { get; } = new() { LastChildFill = true };

    public void Menue(string id, string gruppe, string text, string taste = "")
    {
        _menue.Add((id, gruppe, text, taste));
        lauf.Taste(this, id, taste);
        lauf.MenueText[id] = text;
    }

    /// <summary>Setzt ein Element an seinen Platz. Die Reihenfolge der Aufrufe ist die Reihenfolge der Tabulatortaste.</summary>
    public void Dazu(string art, string id, string text, double x, double y, double b, double h, string anker = "lo", string name = "", string hinweis = "", string taste = "", double schrift = 14, bool stark = false, string farbe = "", string[]? eintraege = null, bool merken = false)
    {
        var c = lauf.Element(art, id, text, hinweis, schrift, stark, farbe, eintraege ?? [], merken);
        AutomationProperties.SetName(c, name.Length > 0 ? name : text.Length > 0 ? text : id);
        if (taste.Length > 0 && art == "knopf") ToolTip.SetTip(c, taste);
        lauf.Taste(this, id, taste);
        _platz[c] = (x, y, b, h, anker);
        Children.Add(c);
    }

    public Flaeche Fertig()
    {
        Name = "flaeche_" + id;
        if (_menue.Count > 0)
        {
            static string Maske(string t) => t.Replace("_", "__", StringComparison.Ordinal);
            var leiste = new Menu { Name = "menue_" + id };
            foreach (var g in _menue.GroupBy(m => m.Gruppe))
            {
                var gruppe = new MenuItem { Header = "_" + Maske(g.Key) };
                foreach (var m in g)
                {
                    var e = new MenuItem { Name = m.Id, Header = Maske(m.Text) };
                    if (Programmlauf.Geste(m.Taste) is { } taste) e.InputGesture = taste;
                    e.Click += (_, _) => lauf.Melde(m.Id, "klick");
                    gruppe.Items.Add(e);
                }
                leiste.Items.Add(gruppe);
            }
            DockPanel.SetDock(leiste, Dock.Top);
            Ganz.Children.Add(leiste);
        }
        Ganz.Children.Add(this);
        return this;
    }

    protected override Size MeasureOverride(Size platz)
    {
        foreach (var c in Children)
        {
            var p = Platz(c, double.IsInfinity(platz.Width) ? b : platz.Width, double.IsInfinity(platz.Height) ? h : platz.Height);
            c.Measure(new Size(p.B, p.H));
        }
        return new Size(double.IsInfinity(platz.Width) ? b : 0, double.IsInfinity(platz.Height) ? h : 0);
    }

    protected override Size ArrangeOverride(Size platz)
    {
        foreach (var c in Children)
        {
            var p = Platz(c, platz.Width, platz.Height);
            c.Arrange(new Rect(p.X, p.Y, p.B, p.H));
        }
        return platz;
    }

    (double X, double Y, double B, double H) Platz(Control c, double breite, double hoehe)
    {
        var p = _platz[c];
        return Kern.Lage(p.X, p.Y, p.B, p.H, p.Anker, breite - b, hoehe - h);
    }
}

/// <summary>Ein Listeneintrag. Zwei gleiche Texte bleiben zwei Einträge.</summary>
public sealed class Zeile(string text)
{
    public override string ToString() => text;
}

/// <summary>Das laufende Programm: Fenster, Elemente, Regeln und gemerkte Werte.</summary>
public sealed class Programmlauf(string name, string akzent, string akzentSchrift, string? ordner)
{
    readonly Dictionary<string, Control> _elemente = [];
    readonly Dictionary<string, List<Zeile>> _listen = [];
    readonly Dictionary<string, (List<string> Dateien, int Nr)> _bilder = [];
    readonly Dictionary<string, List<(Func<bool> Wenn, Func<Task> Dann)>> _regeln = [];
    readonly Dictionary<string, List<(string Id, string Taste)>> _tasten = [];
    readonly Dictionary<string, Window> _offen = [];
    readonly HashSet<string> _merken = [];
    readonly Dictionary<string, (string Vorlage, string Text)> _suche = [];
    readonly Dictionary<string, Textform> _form = [];
    DispatcherTimer? _uhr;
    bool _selbst, _speichernGeht = true, _geaendert, _ungelesen;
    /// <summary>Inhalt von daten.json, wie dieses Programm ihn zuletzt gelesen oder geschrieben hat.</summary>
    string? _stand;
    /// <summary>Fenster, die Regeln seit der letzten Bedienung geöffnet haben.</summary>
    int _kette;
    long _ketteSeit;
    const int MaxKette = 30;

    public string Name => name;
    public bool Merkt => _merken.Count > 0;
    public Dictionary<string, Flaeche> Fenster { get; } = [];
    public Dictionary<string, string> MenueText { get; } = [];
    /// <summary>Gesetzt in einer Vorschau: Meldungen gehen hierhin, es öffnen sich keine Fenster und keine Dateien.</summary>
    public Action<string, string>? Vorschau { get; set; }
    /// <summary>Dateidialoge. Nur das fertige Programm hat welche (Dialoge.cs).</summary>
    public Func<Window, string[], Task<string?>>? BildWahl { get; set; }
    public Func<Window, Task<Stream?>>? TextWahl { get; set; }
    public Func<Window, string, Task<Stream?>>? Ablage { get; set; }

    public Flaeche Neu(string id, string titel, double b, double h, double minB, double minH) => Fenster[id] = new Flaeche(this, id, titel, b, h, minB, minH);

    // ---------------- Elemente ----------------

    internal Control Element(string art, string id, string text, string hinweis, double schrift, bool stark, string farbe, string[] eintraege, bool merken)
    {
        Control c;
        switch (art)
        {
            case "knopf":
                var k = new Button { Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis }, FontSize = schrift, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(6, 2) };
                if (stark) { k.Background = Pinsel(akzent); k.Foreground = Pinsel(akzentSchrift); }
                k.Click += (_, _) => Melde(id, "klick");
                c = k;
                break;
            case "feld" or "textfeld":
                var f = new TextBox { Text = text, PlaceholderText = hinweis, FontSize = schrift, MaxLength = Kern.MaxText, MinHeight = 0, AcceptsReturn = art == "textfeld", TextWrapping = art == "textfeld" ? TextWrapping.Wrap : TextWrapping.NoWrap, VerticalContentAlignment = art == "textfeld" ? VerticalAlignment.Top : VerticalAlignment.Center };
                f.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Geaendert(id, "aendert"); };
                if (art == "feld") f.KeyDown += (_, e) => { if (e.Key == Key.Enter && _regeln.ContainsKey(id + "|eingabe")) { e.Handled = true; Melde(id, "eingabe"); } };
                c = f;
                break;
            case "haken":
                var h = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap }, FontSize = schrift, MinHeight = 0, IsChecked = eintraege.Contains("an") };
                h.IsCheckedChanged += (_, _) => Geaendert(id, "aendert");
                c = h;
                break;
            case "auswahl":
                var a = new ComboBox { ItemsSource = eintraege, SelectedIndex = eintraege.Length > 0 ? 0 : -1, PlaceholderText = hinweis, FontSize = schrift, HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 0 };
                a.SelectionChanged += (_, _) => Geaendert(id, "aendert");
                c = a;
                break;
            case "liste":
                _listen[id] = [.. eintraege.Select(e => new Zeile(e))];
                var l = new ListBox { ItemsSource = _listen[id].ToList(), FontSize = schrift };
                l.SelectionChanged += (_, _) => Geaendert(id, "aendert");
                l.DoubleTapped += (_, _) => { if (l.SelectedItem is not null) Melde(id, "doppelklick"); };
                c = l;
                break;
            case "bild":
                c = new Image { Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly };
                break;
            case "rahmen":
                c = new Border { BorderBrush = Pinsel("#80808080"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), IsHitTestVisible = false };
                break;
            default:
                c = new TextBlock { Text = text, FontSize = schrift, FontWeight = stark ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
                break;
        }
        if (farbe.Length > 0 && c is TextBlock t) t.Foreground = Pinsel(farbe);
        // Ganze Fläche ausfüllen, die der Entwurf vorsieht
        if (c is not TextBlock) { c.HorizontalAlignment = HorizontalAlignment.Stretch; c.VerticalAlignment = VerticalAlignment.Stretch; }
        c.Name = id;
        _elemente[id] = c;
        if (merken) _merken.Add(id);
        return c;
    }

    static IBrush Pinsel(string farbe) => new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(farbe));

    /// <summary>Aktueller Wert eines Elements, so wie ihn {name} einsetzt. Null, wenn es das Element nicht gibt.</summary>
    public string? Wert(string id)
    {
        if (id.EndsWith(".anzahl", StringComparison.Ordinal)) return _listen.TryGetValue(id[..^7], out var l) ? l.Count.ToString(Kern.De) : null;
        if (MenueText.TryGetValue(id, out var m)) return m;
        return _elemente.GetValueOrDefault(id) switch
        {
            TextBox t => t.Text ?? "",
            TextBlock t => t.Text ?? "",
            CheckBox h => h.IsChecked == true ? "ja" : "nein",
            Button { Content: TextBlock t } => t.Text ?? "",
            ComboBox a => a.SelectedItem as string ?? "",
            ListBox l => l.SelectedItem?.ToString() ?? "",
            Image => _bilder.TryGetValue(id, out var b) && b.Dateien.Count > 0 ? Path.GetFileName(b.Dateien[b.Nr]) : "",
            null => null,
            _ => "",
        };
    }

    public string Fuellen(string vorlage) => Kern.Fuellen(vorlage, Wert);

    void Setze(string id, string wert)
    {
        wert = Kern.Kurz(wert);
        switch (_elemente[id])
        {
            case TextBox t: t.Text = wert; t.CaretIndex = wert.Length; break;
            case TextBlock t: t.Text = wert; break;
            case CheckBox h: h.IsChecked = wert is "ja" or "an" or "1"; break;
            case Button { Content: TextBlock t }: t.Text = wert; break;
            case ComboBox a: a.SelectedItem = (a.ItemsSource as string[])?.FirstOrDefault(x => x == wert); break;
            case ListBox l: l.SelectedItem = _listen[id].FirstOrDefault(z => z.ToString() == wert); break;
        }
    }

    /// <summary>Zeigt die Liste neu. Eine Suche bleibt dabei wirksam, bis ihr Suchfeld leer ist.</summary>
    void Zeige(string id, Zeile? wahl = null)
    {
        var l = (ListBox)_elemente[id];
        var alle = _listen[id];
        if (_suche.TryGetValue(id, out var s) && (s.Text.Length == 0 || Fuellen(s.Vorlage).Trim().Length == 0)) { _suche.Remove(id); s = default; }
        l.ItemsSource = s.Text is null ? alle.ToList() : alle.Where(z => z.ToString()!.Contains(s.Text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        l.SelectedItem = wahl;
    }

    // ---------------- Regeln ----------------

    public void Wenn(string id, string ereignis, Func<bool> wenn, Func<Task> dann)
    {
        var k = id + "|" + ereignis;
        if (!_regeln.TryGetValue(k, out var l)) _regeln[k] = l = [];
        l.Add((wenn, dann));
    }

    public bool Gilt(string links, string art, string rechts) => Kern.Gilt(Fuellen(links), art, Fuellen(rechts));

    /// <summary>Etwas ist passiert. Erst werden alle Bedingungen geprüft, dann laufen die passenden Regeln nacheinander.</summary>
    public async void Melde(string id, string ereignis)
    {
        try
        {
            if (ereignis != "start") _kette = 0;
            if (!_regeln.TryGetValue(id + "|" + ereignis, out var l)) return;
            foreach (var r in l.Where(r => r.Wenn()).ToList()) await r.Dann();
        }
        catch (Exception e) { await Meldung(e is FormatException or IOException or UnauthorizedAccessException ? e.Message : "Das hat nicht geklappt: " + e.Message); }
    }

    /// <summary>Was Regeln selbst ändern, löst keine weiteren Regeln aus. So entsteht nie eine Endlosschleife.</summary>
    void Geaendert(string id, string ereignis)
    {
        MerkenBald(id);
        if (!_selbst) Melde(id, ereignis);
    }

    /// <summary>Führt einen Schritt aus. False heißt: Die Person hat Nein gesagt oder abgebrochen, die restlichen Schritte entfallen.</summary>
    public async Task<bool> Tun(string tat, string ziel = "", string wert = "")
    {
        var text = Fuellen(wert);
        switch (tat)
        {
            case "frage": return await Frage(text);
            case "meldung": await Meldung(text); return true;
            case "fenster": Oeffnen(ziel); return true;
            case "schliessen": Schliessen(ziel); return true;
            case "oeffnen": return await DateiOeffnen(ziel);
            case "sichern": return await DateiSichern(ziel, text);
            case "bild": return await BildOeffnen(ziel);
            case "kopieren":
                if (Vorschau is not null) Vorschau("meldung", "Kopiert: " + text);
                else if (Vorn()?.Clipboard is { } ablage) await ablage.SetTextAsync(text);
                return true;
        }
        _selbst = true;
        try
        {
            var c = _elemente[ziel];
            switch (tat)
            {
                case "setze": Setze(ziel, text); break;
                case "anhaengen": Setze(ziel, Wert(ziel) + text); break;
                case "zeichenweg": var w = Wert(ziel) ?? ""; Setze(ziel, w.Length == 0 ? "" : w[..(w.Length > 1 && char.IsLowSurrogate(w[^1]) ? ^2 : ^1)]); break;
                case "rechne": Setze(ziel, Kern.Rechne(text)); break;
                case "leeren": if (_listen.TryGetValue(ziel, out var leer)) { leer.Clear(); Zeige(ziel); } else Setze(ziel, ""); _form.Remove(ziel); break;
                case "dazu":
                    if (_listen[ziel].Count >= Kern.MaxZeilen) throw new FormatException("Die Liste ist voll.");
                    var neu = new Zeile(text.ReplaceLineEndings(" "));
                    _listen[ziel].Add(neu);
                    Zeige(ziel, neu);
                    break;
                case "aendern" or "entfernen":
                    if (((ListBox)c).SelectedItem is not Zeile alt) throw new FormatException("Wähl zuerst einen Eintrag in der Liste.");
                    var i = _listen[ziel].IndexOf(alt);
                    if (tat == "entfernen") { _listen[ziel].RemoveAt(i); Zeige(ziel); }
                    else { var z = new Zeile(text.ReplaceLineEndings(" ")); _listen[ziel][i] = z; Zeige(ziel, z); }
                    break;
                case "suchen": _suche[ziel] = (wert, text.Trim()); Zeige(ziel); break;
                case "sortieren": _listen[ziel].Sort((a, b) => string.Compare(a.ToString(), b.ToString(), Kern.De, System.Globalization.CompareOptions.IgnoreCase)); Zeige(ziel); break;
                case "weiter" or "zurueck": Blaettern(ziel, tat == "weiter" ? 1 : -1); break;
                case "groesse": var b = (Image)c; b.Stretch = b.Stretch == Stretch.Uniform ? Stretch.None : Stretch.Uniform; break;
                case "zeigen": c.IsVisible = true; break;
                case "verstecken": c.IsVisible = false; break;
                case "an": c.IsEnabled = true; break;
                case "aus": c.IsEnabled = false; break;
                case "fokus": c.Focus(); break;
                default: throw new FormatException($"Unbekannter Schritt „{tat}“.");
            }
            if (tat is "leeren" or "dazu" or "aendern" or "entfernen" or "sortieren") MerkenBald(ziel);
            // Hat die Regel das Suchfeld geleert, zeigt die Liste wieder alles
            foreach (var l in _suche.Where(s => Fuellen(s.Value.Vorlage).Trim().Length == 0).Select(s => s.Key).ToList()) Zeige(l, ((ListBox)_elemente[l]).SelectedItem as Zeile);
            return true;
        }
        finally { _selbst = false; }
    }

    // ---------------- Bilder und Dateien ----------------

    static readonly string[] BildArten = [".png", ".jpg", ".jpeg", ".bmp", ".gif", ".webp"];

    async Task<bool> BildOeffnen(string id)
    {
        if (Vorschau is not null) { Vorschau("meldung", "Bilder öffnen geht im gestarteten Programm."); return false; }
        if (Vorn() is not { } w || BildWahl is null || await BildWahl(w, BildArten) is not { } pfad) return false;
        BildZeigen(id, pfad);
        return true;
    }

    /// <summary>Zeigt ein Bild. „Weiter“ und „Zurück“ blättern danach durch den Ordner.</summary>
    public void BildZeigen(string id, string pfad)
    {
        var alle = Directory.GetFiles(Path.GetDirectoryName(pfad)!).Where(x => BildArten.Contains(Path.GetExtension(x).ToLowerInvariant())).Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        var nr = alle.FindIndex(x => string.Equals(x, pfad, StringComparison.OrdinalIgnoreCase));
        if (nr < 0) throw new FormatException("Diese Datei ist kein Bild, das sich anzeigen lässt.");
        Laden(id, alle, nr);
    }

    void Blaettern(string id, int schritt)
    {
        if (!_bilder.TryGetValue(id, out var b) || b.Dateien.Count == 0) throw new FormatException("Öffne zuerst ein Bild.");
        Laden(id, b.Dateien, (b.Nr + schritt + b.Dateien.Count) % b.Dateien.Count);
    }

    void Laden(string id, List<string> dateien, int nr)
    {
        // Die Stelle wandert auch bei einem kaputten Bild weiter, sonst käme man nie daran vorbei
        _bilder[id] = (dateien, nr);
        var name = Path.GetFileName(dateien[nr]);
        Bitmap neu;
        try
        {
            if (new FileInfo(dateien[nr]).Length > 200_000_000) throw new FormatException($"„{name}“ ist zu groß.");
            using var s = File.OpenRead(dateien[nr]);
            neu = new Bitmap(s);
        }
        catch (Exception e) when (e is not FormatException) { throw new FormatException($"„{name}“ lässt sich nicht anzeigen.", e); }
        var bild = (Image)_elemente[id];
        var alt = bild.Source as Bitmap;
        bild.Source = neu;
        alt?.Dispose();
    }

    async Task<bool> DateiOeffnen(string id)
    {
        if (Vorschau is not null) { Vorschau("meldung", "Dateien öffnen geht im gestarteten Programm."); return false; }
        if (Vorn() is not { } w || TextWahl is null) return false;
        await using var s = await TextWahl(w);
        if (s is null) return false;
        var puffer = new byte[4 * Kern.MaxText + 4];
        var n = await s.ReadAtLeastAsync(puffer, puffer.Length, false);
        var (text, form) = Textform.Lesen(puffer[..n]);
        if (n == puffer.Length || text.Length > Kern.MaxText) throw new FormatException("Die Datei ist zu groß.");
        Setze(id, text);
        _form[id] = form;
        return true;
    }

    async Task<bool> DateiSichern(string id, string vorschlag)
    {
        if (Vorschau is not null) { Vorschau("meldung", "Dateien speichern geht im gestarteten Programm."); return false; }
        if (Vorn() is not { } w || Ablage is null) return false;
        await using var s = await Ablage(w, vorschlag.Length > 0 ? vorschlag : name);
        if (s is null) return false;
        var inhalt = _listen.TryGetValue(id, out var l) ? string.Join(Environment.NewLine, l) : Wert(id) ?? "";
        var (bytes, gleich) = _form.GetValueOrDefault(id, Textform.Neu).Schreiben(inhalt);
        if (s.CanSeek) s.SetLength(0);
        await s.WriteAsync(bytes);
        await s.FlushAsync();
        if (!gleich) { _form.Remove(id); await Meldung("Der Text enthält Zeichen, die das alte Dateiformat nicht kennt. Er ist deshalb als UTF-8 gespeichert."); }
        return true;
    }

    // ---------------- Werte merken ----------------

    string? Datei => ordner is null ? null : Path.Combine(ordner, "daten.json");

    void MerkenBald(string id)
    {
        if (Datei is null || !_merken.Contains(id) || _liest) return;
        _geaendert = true;
        if (_uhr is null) { _uhr = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) }; _uhr.Tick += (_, _) => _ = MerkenJetzt(); }
        _uhr.Stop();
        _uhr.Start();
    }

    bool _liest;

    /// <summary>Schreibt alle gemerkten Werte in einem Zug, aber nur nach einer eigenen Änderung. Bricht etwas ab, bleibt die alte Datei heil.
    /// Über eine Datei, die dieses Programm nicht gelesen hat oder die inzwischen jemand anders geändert hat, schreibt es nie.</summary>
    public async Task MerkenJetzt()
    {
        _uhr?.Stop();
        if (Datei is not { } datei || !_geaendert || _ungelesen || !_speichernGeht) return;
        try
        {
            var o = new JsonObject();
            foreach (var id in _merken.Order()) o[id] = _listen.TryGetValue(id, out var l) ? new JsonArray([.. l.Select(z => (JsonNode?)z.ToString())]) : Wert(id);
            Directory.CreateDirectory(Path.GetDirectoryName(datei)!);
            var neu = o.ToJsonString();
            if (neu == _stand) { _geaendert = false; return; }
            if ((File.Exists(datei) ? File.ReadAllText(datei) : null) is { } da && da != _stand && da != neu)
            {
                // T-0825m: freier Name auch bei zwei Fenstern in derselben Sekunde; CreateNew ersetzt nie eine vorhandene Datei
                var zeit = DateTime.Now.ToString("yyyyMMdd-HHmmss"); var inhalt = new System.Text.UTF8Encoding(false).GetBytes(neu); string weg;
                for (var i = 1; ; i++)
                {
                    weg = Path.Combine(ordner!, $"daten-zweites-fenster-{zeit}{(i == 1 ? "" : "-" + i)}.json");
                    try { using var f = new FileStream(weg, FileMode.CreateNew, FileAccess.Write); f.Write(inhalt, 0, inhalt.Length); break; }
                    catch (IOException) when (i < 1000 && File.Exists(weg)) { }
                }
                _ungelesen = true;
                await Meldung($"Ein anderes Fenster dieses Programms hat inzwischen gespeichert. Das bleibt erhalten. Deine Eingaben von hier liegen in „{Path.GetFileName(weg)}“. Schließ dieses Fenster und starte das Programm neu.");
                return;
            }
            File.WriteAllText(datei + ".neu", neu);
            File.Move(datei + ".neu", datei, true);
            (_stand, _geaendert) = (neu, false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _speichernGeht = false;
            await Meldung("Deine Daten lassen sich nicht speichern: " + e.Message);
            _speichernGeht = true;
        }
    }

    /// <summary>Holt die gemerkten Werte zurück. Ist die Datei gesperrt, versucht es das Programm kurz weiter und speichert danach nichts. Eine kaputte Datei wird zur Seite gelegt. Die Antwort ist eine Meldung oder null.</summary>
    public string? Laden()
    {
        if (Datei is not { } datei || _merken.Count == 0) return null;
        for (var i = 0; ; i++)
        {
            try { return LadenEinmal(datei); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                if (i < 10) { Thread.Sleep(100); continue; }
                _ungelesen = true;
                return "Deine gespeicherten Daten lassen sich gerade nicht lesen. Sie bleiben unverändert. Schließ das Programm und starte es gleich noch einmal. Was du jetzt einträgst, wird nicht gespeichert.\n\n" + e.Message;
            }
        }
    }

    string? LadenEinmal(string datei)
    {
        string inhalt;
        try { inhalt = File.ReadAllText(datei); }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return null; }
        _selbst = _liest = true;
        try
        {
            var o = JsonNode.Parse(inhalt)!.AsObject();
            foreach (var id in _merken)
            {
                if (o[id] is JsonArray l && _listen.TryGetValue(id, out var liste)) { liste.Clear(); liste.AddRange(l.Take(Kern.MaxZeilen).Select(z => new Zeile(z?.ToString() ?? ""))); Zeige(id); }
                else if (o[id] is JsonValue v && !_listen.ContainsKey(id)) Setze(id, v.ToString());
            }
            _stand = inhalt;
            return null;
        }
        catch (Exception e) when (e is System.Text.Json.JsonException or InvalidOperationException or NullReferenceException)
        {
            var weg = Path.Combine(ordner!, $"daten-kaputt-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            File.Move(datei, weg, true);
            return $"Die gespeicherten Daten sind beschädigt. Sie liegen jetzt in „{Path.GetFileName(weg)}“, das Programm beginnt leer.";
        }
        finally { _selbst = _liest = false; }
    }

    // ---------------- Fenster ----------------

    Window? Vorn() => _offen.Values.FirstOrDefault(w => w.IsActive) ?? _offen.Values.LastOrDefault();

    /// <summary>Öffnet ein Fenster. Öffnen sich Fenster ohne Zutun der Person immer wieder gegenseitig, ist nach <see cref="MaxKette"/> Schluss.</summary>
    public void Oeffnen(string id)
    {
        if (Environment.TickCount64 - _ketteSeit > 2000) _kette = 0;
        _ketteSeit = Environment.TickCount64;
        if (++_kette > MaxKette)
        {
            if (_kette == MaxKette + 1) _ = Meldung("Hier öffnen sich Fenster immer wieder gegenseitig. Das Programm hat damit aufgehört.");
            return;
        }
        if (Vorschau is not null) { Vorschau("fenster", id); return; }
        Fensterbau(id).Show();
    }

    public Window Fensterbau(string id)
    {
        if (_offen.TryGetValue(id, out var da)) { da.Activate(); return da; }
        var f = Fenster[id];
        var g = f.Groesse;
        var w = new Window { Title = f.Titel, Content = f.Ganz, SizeToContent = SizeToContent.Manual, Width = g.B, Height = g.H, MinWidth = g.MinB, MinHeight = g.MinH, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        // Die Menüleiste kommt zur Höhe dazu, damit die Fläche so groß ist wie im Entwurf
        w.Opened += (_, _) => { var leiste = f.Ganz.Bounds.Height - f.Bounds.Height; if (leiste > 0) { w.MinHeight = g.MinH + leiste; w.Height = g.H + leiste; } Melde(id, "start"); };
        Tasten(w, id);
        w.Closing += (_, _) => _ = MerkenJetzt();
        w.Closed += (_, _) => { w.Content = null; _offen.Remove(id); };
        return _offen[id] = w;
    }

    void Schliessen(string id)
    {
        if (Vorschau is not null) { Vorschau("schliessen", id); return; }
        if (_offen.TryGetValue(id, out var w)) w.Close();
    }

    internal void Taste(Flaeche f, string id, string taste)
    {
        if (taste.Length == 0) return;
        if (!_tasten.TryGetValue(f.Id, out var l)) _tasten[f.Id] = l = [];
        l.Add((id, taste));
    }

    /// <summary>„Strg+S“, „F5“, „Enter“ oder „Entf“. Einzelne Zeichen wie „7“ oder „+“ laufen über die Texteingabe, damit jede Tastatur passt.</summary>
    public static KeyGesture? Geste(string taste)
    {
        if (taste.Length < 2) return null;
        var t = taste.Split('+');
        var m = KeyModifiers.None;
        foreach (var x in t[..^1]) m |= x switch { "Strg" => KeyModifiers.Control, "Alt" => KeyModifiers.Alt, _ => KeyModifiers.Shift };
        var name = t[^1] switch { "Entf" => "Delete", "Enter" => "Return", "Esc" => "Escape", "Links" => "Left", "Rechts" => "Right", "Rück" => "Back", [>= '0' and <= '9'] => "D" + t[^1], var x => x };
        return Enum.TryParse<Key>(name, out var k) ? new KeyGesture(k, m) : null;
    }

    public void Tasten(InputElement wo, string fenster)
    {
        if (!_tasten.TryGetValue(fenster, out var l)) return;
        void Los(string id, RoutedEventArgs e) { e.Handled = true; if (_elemente.GetValueOrDefault(id) is null or { IsEffectivelyEnabled: true, IsVisible: true }) Melde(id, "klick"); }
        var gesten = l.Select(t => (t.Id, G: Geste(t.Taste))).Where(t => t.G is not null).ToList();
        wo.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (gesten.FirstOrDefault(t => t.G!.Matches(e)) is { Id: not null } t) Los(t.Id, e); }, RoutingStrategies.Tunnel);
        wo.AddHandler(InputElement.TextInputEvent, (_, e) => { if (l.FirstOrDefault(t => t.Taste.Length == 1 && t.Taste == e.Text) is { Id: not null } t) Los(t.Id, e); }, RoutingStrategies.Tunnel);
    }

    // ---------------- Meldungen ----------------

    public async Task Meldung(string text)
    {
        if (Vorschau is not null) { Vorschau("meldung", text); return; }
        await Dialog(text, false);
    }

    async Task<bool> Frage(string text)
    {
        if (Vorschau is not null) { Vorschau("meldung", text + " (Die Vorschau antwortet mit Ja.)"); return true; }
        return await Dialog(text, true);
    }

    async Task<bool> Dialog(string text, bool frage)
    {
        if (Vorn() is not { IsVisible: true } w) { await Console.Error.WriteLineAsync(text); return false; }
        var ok = new Button { Name = "dialog_ja", Content = frage ? "Ja" : "Gut", IsDefault = true, IsCancel = !frage, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
        var knoepfe = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { ok } };
        var d = new Window { Title = name, SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = 520, MinWidth = 280, CanResize = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        ok.Click += (_, _) => d.Close(true);
        if (frage)
        {
            var nein = new Button { Name = "dialog_nein", Content = "Nein", IsCancel = true, MinWidth = 90, HorizontalContentAlignment = HorizontalAlignment.Center };
            nein.Click += (_, _) => d.Close(false);
            knoepfe.Children.Add(nein);
        }
        d.Content = new StackPanel { Margin = new Thickness(20), Spacing = 18, Children = { new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 14 }, knoepfe } };
        d.Opened += (_, _) => ok.Focus();
        return await d.ShowDialog<bool?>(w) == true;
    }
}

/// <summary>Startet das fertige Programm.</summary>
public sealed class Anwendung : Application
{
    static Func<string, Programmlauf> _bauen = _ => throw new InvalidOperationException();
    static string _ordner = "", _akzent = "", _thema = "";
    static bool _selbsttest;

    /// <param name="args">„--daten Ordner“ speichert dort statt im Benutzerordner. „--selbsttest“ öffnet jedes Fenster kurz, prüft die Anordnung und beendet sich.</param>
    public static int Los(string[] args, string kennung, string thema, string akzent, Func<string, Programmlauf> bauen)
    {
        var i = Array.IndexOf(args, "--daten");
        _ordner = i >= 0 && i + 1 < args.Length ? Path.GetFullPath(args[i + 1]) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), kennung + "-daten");
        (_bauen, _thema, _akzent, _selbsttest) = (bauen, thema, akzent, args.Contains("--selbsttest"));
        return AppBuilder.Configure<Anwendung>().UsePlatformDetect().StartWithClassicDesktopLifetime([]);
    }

    public override void Initialize()
    {
        var f = new FluentTheme();
        foreach (var v in new[] { ThemeVariant.Light, ThemeVariant.Dark }) f.Palettes[v] = new ColorPaletteResources { Accent = Color.Parse(_akzent) };
        Styles.Add(f);
        RequestedThemeVariant = _thema switch { "hell" => ThemeVariant.Light, "dunkel" => ThemeVariant.Dark, _ => ThemeVariant.Default };
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d)
        {
            var p = _bauen(_ordner);
            d.ShutdownMode = ShutdownMode.OnMainWindowClose;
            if (p.Merkt && !_selbsttest && !Sperren(_ordner))
            {
                d.MainWindow = SchonOffen(p.Name);
                base.OnFrameworkInitializationCompleted();
                return;
            }
            var fehler = p.Laden();
            d.MainWindow = p.Fensterbau(p.Fenster.Keys.First());
            if (fehler is not null) d.MainWindow.Opened += (_, _) => _ = p.Meldung(fehler);
            if (_selbsttest) d.MainWindow.Opened += async (_, _) => await Selbsttest(p, d);
        }
        base.OnFrameworkInitializationCompleted();
    }

    static FileStream? _sperre;

    /// <summary>Ein Programm mit gemerkten Werten läuft je Datenordner nur einmal. Die Sperre endet mit dem Programm, auch nach einem Absturz.</summary>
    public static bool Sperren(string ordner)
    {
        try
        {
            Directory.CreateDirectory(ordner);
            _sperre = new FileStream(Path.Combine(ordner, "offen.sperre"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (IOException e) when ((e.HResult & 0xFFFF) is 32 or 33 or 11 or 35) { return false; }
        // Lässt sich der Ordner gar nicht beschreiben, meldet das später das Speichern
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine(e.Message); return true; }
    }

    static Window SchonOffen(string name)
    {
        var w = new Window { Title = name, SizeToContent = SizeToContent.WidthAndHeight, MaxWidth = 460, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        var ok = new Button { Content = "Gut", IsDefault = true, IsCancel = true, MinWidth = 90, HorizontalAlignment = HorizontalAlignment.Right, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Click += (_, _) => w.Close();
        w.Content = new StackPanel { Margin = new Thickness(20), Spacing = 18, Children = { new TextBlock { Text = $"„{name}“ ist schon offen. Du findest es in der Taskleiste.", TextWrapping = TextWrapping.Wrap, FontSize = 14 }, ok } };
        return w;
    }

    static async Task Selbsttest(Programmlauf p, IClassicDesktopStyleApplicationLifetime d)
    {
        foreach (var id in p.Fenster.Keys.Skip(1)) p.Oeffnen(id);
        await Task.Delay(1200);
        var elemente = p.Fenster.Values.SelectMany(f => f.Children).ToList();
        var falsch = elemente.Where(c => c.IsVisible && c is not Image { Source: null } && (c.Bounds.Width <= 0 || c.Bounds.Height <= 0)).Select(c => c.Name).ToList();
        Console.WriteLine(falsch.Count == 0 ? $"Selbsttest gut: {p.Fenster.Count} Fenster, {elemente.Count} Elemente" : "Selbsttest falsch: " + string.Join(", ", falsch));
        d.Shutdown(falsch.Count == 0 ? 0 : 1);
    }
}
