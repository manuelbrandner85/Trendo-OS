using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0821b (Etappe 0.9.139 „System“): gemeinsame Bausteine der Studios Bluetooth, Drucker &amp; Scanner und Fernzugriff.
/// Lesen ist frei. Jede Änderung am System läuft als Plan: „Vorschau“ zeigt die genaue Liste, den Rückweg und – wenn nötig – dass Windows Verwalterrechte will;
/// erst „Ja, ausführen“ startet sie. Kinderprofile und Nicht-Verwalter sehen alles, ändern aber nichts (Rechte-Kern <see cref="GeraeteRechte"/>, wie T-0764).
/// Im abgeschotteten Modus (Tests, Bilder) berührt Trendo das echte System nie – nur der Test-Ersatz über die Override-Eigenschaften.</summary>
public partial class MainWindow
{
    /// <summary>Wartender Plan je Programm: was gezeigt wird und was „Ja“ ausführt.</summary>
    readonly Dictionary<string, (SysPlan Plan, Func<Task<SysErgebnis>> Run, GtBezug? Bezug)> _gtPlan = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>T-0823k: Woran eine Vorschau hängt. <paramref name="Stand"/> beschreibt alles, was sie gezeigt hat; ändert es sich, gilt sie nicht mehr.</summary>
    public sealed record GtBezug(string Dokument, Func<string> Stand, string Gezeigt);
    GtBezug GtAn(ProgramDocument d, Func<string> stand) => new(d.Id, stand, stand());
    bool GtFremd(string key, GtBezug? b) => b is not null && ProgramActive(key)?.Id != b.Dokument;
    static bool GtVeraltet(GtBezug? b) => b is not null && b.Stand() != b.Gezeigt;
    /// <summary>Läuft gerade eine Systemabfrage oder ein Eingriff? (je Programm, gegen doppelte Läufe)</summary>
    readonly HashSet<string> _gtBusy = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Tests: der zuletzt gestartete Lauf (lesen, ausführen) – zum Abwarten.</summary>
    public Task GtLetzterLauf { get; private set; } = Task.CompletedTask;

    public bool GtBusy(string key) => _gtBusy.Contains(key);
    public SysPlan? GtPlan(string key) => _gtPlan.TryGetValue(key, out var p) ? p.Plan : null;

    /// <summary>Darf das angemeldete Profil hier etwas ändern? Nein → Satz für die Person, Protokoll „rbac.denied“, false.</summary>
    bool GtDarf(string key, string was)
    {
        try { GeraeteRechte.Pruefen(CurrentPrincipal, was, _core.Audit); return true; }
        catch (UnauthorizedAccessException e) { _gtPlan.Remove(key); _progMsg[key] = e.Message; Show(key); return false; }
    }

    /// <summary>Knöpfe mit Wirkung am System – stehen so in <see cref="ClaudeActions.PlattenKnoepfe"/>. Die Plan-Karte nimmt ihren Namen aus dieser Liste
    /// (ein neues Studio mit anderem Präfix fällt sofort auf); die Import-Knöpfe entstehen in der Programm-Hülle als „prog-cmd-“ + Befehl.</summary>
    internal static readonly string[] GtSystemKnoepfe = ["bt-plan-ja", "ds-plan-ja", "fz-plan-ja", "mc-plan-ja", "prog-cmd-fz-import", "prog-cmd-bt-import", "prog-cmd-ds-bild", "hs-plan-ja"]; // hs: T-0823a Heimautomation

    /// <summary>Lehre aus T-0821a: Eingriffe am System (koppeln, entkoppeln, Standarddrucker, Testseite, Auftrag abbrechen, scannen, verbinden) und Importe
    /// löst nur die Person aus – nie Claude oder die KI-Bedienung, auch nicht mit Zustimmungskarte. Läuft gerade ein KI-Schritt: Satz, Protokoll, nichts passiert.</summary>
    bool GtKiSperre(string key, string was)
    {
        if (!KiActing) return false;
        _core.Audit.Append(CurrentPrincipal.Name, "geraete.ki-abgelehnt", GeraeteRechte.Einzeilig(was, 120));
        _progMsg[key] = $"„{GeraeteRechte.Einzeilig(was, 80)}“ löst nur die Person selbst aus – Claude und die KI drücken hier nicht. Es wurde nichts geändert.";
        Show(key);
        return true;
    }

    /// <summary>Plan als Vorschau zeigen (noch nichts ausführen). Ohne Recht: Ablehnung statt Plan.</summary>
    public bool GtPlanZeigen(string key, SysPlan plan, Func<Task<SysErgebnis>> run, GtBezug? bezug = null)
    {
        if (!GtDarf(key, plan.Titel)) return false;
        _gtPlan[key] = (plan, run, bezug);
        _progMsg[key] = "Vorschau: " + plan.Titel + " – bitte prüfen und „Ja, ausführen“ oder „Nein“.";
        Show(key);
        return true;
    }

    public void GtPlanVerwerfen(string key)
    {
        if (_gtPlan.Remove(key, out var p)) _progMsg[key] = $"Nicht ausgeführt: {p.Plan.Titel}. Es wurde nichts geändert.";
        Show(key);
    }

    /// <summary>„Ja, ausführen“: Rechte noch einmal prüfen (das Profil kann gewechselt haben), dann den Eingriff starten. Ergebnis als Satz; braucht Windows
    /// Verwalterrechte, nennt die Meldung den Windows-Weg – Trendo stuft nichts still hoch.</summary>
    public Task GtPlanAusfuehren(string key)
    {
        if (GtKiSperre(key, _gtPlan.TryGetValue(key, out var w) ? w.Plan.Titel : "Plan ausführen")) return Task.CompletedTask; // der Plan bleibt für die Person stehen
        if (_gtPlan.TryGetValue(key, out w) && GtFremd(key, w.Bezug)) { _progMsg[key] = $"Die Vorschau „{w.Plan.Titel}“ gehört zu einem anderen Projekt. Es wurde nichts ausgeführt."; Show(key); return Task.CompletedTask; }
        if (!_gtPlan.Remove(key, out var p)) return Task.CompletedTask;
        if (GtVeraltet(p.Bezug)) { _progMsg[key] = $"Seit der Vorschau „{p.Plan.Titel}“ hat sich etwas geändert. Es wurde nichts ausgeführt, starte die Vorschau noch einmal."; Show(key); return Task.CompletedTask; }
        if (!GtDarf(key, p.Plan.Titel)) return Task.CompletedTask;
        return GtLetzterLauf = GtLauf(key, "Wird ausgeführt: " + p.Plan.Titel + " …", async () =>
        {
            SysErgebnis r;
            try { r = await p.Run(); }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or InvalidDataException or TimeoutException or System.ComponentModel.Win32Exception)
            { r = new SysErgebnis(false, GtFehler(ex)); }
            _core.Audit.Append(CurrentPrincipal.Name, "geraete." + p.Plan.Art, (r.Ok ? "ok " : "nein ") + GeraeteRechte.Einzeilig(p.Plan.Ziel, 80));
            _progMsg[key] = (r.Ok ? "Erledigt: " : "Nicht geklappt: ") + r.Meldung
                + (!r.Ok && (r.VerwalterNoetig || p.Plan.BrauchtVerwalter) && p.Plan.WindowsWeg is not null ? " Über „Windows-Einstellungen öffnen“ geht es mit Verwalterrechten." : "");
        });
    }

    /// <summary>Startet Windows ein Programm nicht (fehlt, beschädigt, falsche Bauart, gesperrt), sagt es das nur in Fachsprache.</summary>
    static string GtFehler(Exception ex) => ex is System.ComponentModel.Win32Exception { NativeErrorCode: 2 or 3 or 193 or 216 or 225 or 1260 or 4551 } ? "Ein benötigtes Programm ließ sich nicht starten. Vielleicht ist die Datei beschädigt oder ein Virenschutz hält sie auf." : FriendlyError.Say(ex);

    /// <summary>Hintergrund-Lauf mit „läuft“-Anzeige; Fehler werden zum Satz, nie zum Absturz.</summary>
    async Task GtLauf(string key, string meldung, Func<Task> arbeit)
    {
        if (!_gtBusy.Add(key)) { _progMsg[key] = "Es läuft gerade schon etwas – bitte kurz warten."; Show(key); return; }
        _progMsg[key] = meldung; Show(key);
        try { await arbeit(); }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or UnauthorizedAccessException or InvalidDataException or TimeoutException or OperationCanceledException or System.Text.Json.JsonException or System.ComponentModel.Win32Exception or NotSupportedException)
        { _progMsg[key] = GtFehler(ex); }
        finally { _gtBusy.Remove(key); Show(key); }
    }

    /// <summary>Windows-eigenen Weg öffnen (Einstellungsseite). Im abgeschotteten Modus nur die Meldung, nie ein echter Start.</summary>
    public void GtWindowsWeg(string key, string uri)
    {
        if (!uri.StartsWith("ms-settings:", StringComparison.Ordinal)) throw new ArgumentException("Nur Windows-Einstellungsseiten.");
        if (NurPersonSperre(key, "Windows-Einstellungen öffnen")) return; // T-0821i Nachtrag (Befund 4): öffnet ein fremdes Fenster – nur die Person
        if (!_opt.Isolated) Launch(uri);
        _progMsg[key] = "Windows-Einstellungen geöffnet (" + uri + ").";
        Show(key);
    }

    /// <summary>Plan-Karte über der Arbeitsfläche: Titel, Schritte, Rückweg, Verwalter-Hinweis, „Ja, ausführen“ und „Nein“.</summary>
    Control? GtPlanKarte(string key, string prefix)
    {
        if (!_gtPlan.TryGetValue(key, out var p) || GtFremd(key, p.Bezug)) return null;
        var sp = new StackPanel { Spacing = 4 };
        if (GtVeraltet(p.Bezug))
        {
            sp.Children.Add(new TextBlock { Name = prefix + "-plan-alt", Text = $"Seit der Vorschau „{p.Plan.Titel}“ hat sich etwas geändert. Starte sie noch einmal.", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(new WrapPanel { Children = { GeldKnopf(prefix + "-plan-nein", "Vorschau schließen", () => GtPlanVerwerfen(key), "Nichts ändern (Esc)") } });
            return GeldKarte(sp, prefix + "-plan").Also(k => k.Margin = new Thickness(0, 0, 0, Raster.A8));
        }
        sp.Children.Add(new TextBlock { Text = "Vorschau: " + p.Plan.Titel, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var liste = new StackPanel { Name = prefix + "-plan-schritte", Spacing = 2 };
        var i = 0;
        foreach (var s in p.Plan.Schritte) liste.Children.Add(new TextBlock { Text = $"{++i}. {s}", Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(liste);
        if (p.Plan.Rueckweg.Length > 0) sp.Children.Add(new TextBlock { Name = prefix + "-plan-rueckweg", Text = "Rückweg: " + p.Plan.Rueckweg, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        if (p.Plan.BrauchtVerwalter) sp.Children.Add(new TextBlock { Text = "Dafür will Windows Verwalterrechte. Trendo fragt sie nicht still an – nimm dafür den Windows-Weg.", Foreground = K4Warn, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap });
        var knoepfe = new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0) };
        var ja = PlatteZiel(GeldKnopf(GtSystemKnoepfe.First(n => n == prefix + "-plan-ja"), "Ja, ausführen", () => _ = GtPlanAusfuehren(key), "Führt genau die Schritte oben aus (Eingabetaste)"), p.Plan.Titel);
        ja.BorderBrush = Accent; ja.BorderThickness = new Thickness(1);
        knoepfe.Children.Add(ja);
        knoepfe.Children.Add(GeldKnopf(prefix + "-plan-nein", "Nein", () => GtPlanVerwerfen(key), "Nichts ändern (Esc)"));
        if (p.Plan.WindowsWeg is { } weg) knoepfe.Children.Add(GeldKnopf(prefix + "-plan-windows", "Stattdessen in Windows erledigen", () => ProgramRun(key, () => GtWindowsWeg(key, weg)), "Öffnet die passende Seite der Windows-Einstellungen"));
        sp.Children.Add(knoepfe);
        var karte = GeldKarte(sp, prefix + "-plan");
        karte.BorderBrush = Accent; karte.Margin = new Thickness(0, 0, 0, Raster.A8);
        AutomationProperties.SetName(karte, "Vorschau: " + p.Plan.Vorschau());
        karte.KeyDown += (_, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Escape) { GtPlanVerwerfen(key); e.Handled = true; }
            else if (e.Key == Avalonia.Input.Key.Enter) { _ = GtPlanAusfuehren(key); e.Handled = true; }
        };
        return karte;
    }

    /// <summary>Kopf mit Zeitstand der letzten Lesung und „Lesen“-Knopf-Zustand.</summary>
    static string GtStandText(string iso) => iso.Length == 0 ? "Noch nicht gelesen." : "Stand " + GeraeteZeit.Text(iso);

    /// <summary>Text einer Importdatei lesen: Pfad geprüft (kein Netz-/Gerätepfad), Endung, Größe; UTF-8 oder UTF-16 mit BOM.</summary>
    static string GtTextDatei(string f, string[] endungen, long max)
    {
        if (SichererPfad.Grund(f, null, out var voll) is { } g) throw new InvalidOperationException(g);
        if (!endungen.Contains(Path.GetExtension(voll).ToLowerInvariant())) throw new InvalidOperationException($"„{Path.GetFileName(voll)}“ hat die falsche Endung – erwartet: {string.Join(", ", endungen)}.");
        if (!File.Exists(voll)) throw new FileNotFoundException("Die Datei gibt es nicht (mehr).", voll);
        if (new FileInfo(voll).Length > max) throw new InvalidDataException($"Die Datei ist größer als {max / 1024} KB.");
        using var r = new StreamReader(voll, new System.Text.UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        return r.ReadToEnd();
    }

    static byte[] GtBytesDatei(string f, string[] endungen, long max)
    {
        if (SichererPfad.Grund(f, null, out var voll) is { } g) throw new InvalidOperationException(g);
        if (!endungen.Contains(Path.GetExtension(voll).ToLowerInvariant())) throw new InvalidOperationException($"„{Path.GetFileName(voll)}“ hat die falsche Endung – erwartet: {string.Join(", ", endungen)}.");
        if (!File.Exists(voll)) throw new FileNotFoundException("Die Datei gibt es nicht (mehr).", voll);
        if (new FileInfo(voll).Length > max) throw new InvalidDataException($"Die Datei ist größer als {max / 1024} KB.");
        return File.ReadAllBytes(voll);
    }

    /// <summary>Zeile mit Zustandspunkt (grün/gelb/grau) und Text – Farbe nie allein: der Text sagt es auch.</summary>
    static Control GtZeile(string name, string text, bool? ok, IBrush? farbe = null)
    {
        var punkt = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A8, 0),
            Background = ok switch { true => GtGut, false => K4Warn, _ => Muted } };
        var tb = new TextBlock { Text = text, Foreground = farbe ?? Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
        var dp = new DockPanel { Name = name, Margin = new Thickness(0, 2) };
        DockPanel.SetDock(punkt, Avalonia.Controls.Dock.Left);
        dp.Children.Add(punkt); dp.Children.Add(tb);
        AutomationProperties.SetName(dp, (ok switch { true => "In Ordnung: ", false => "Problem: ", _ => "" }) + text);
        return dp;
    }

    static readonly IBrush GtGutDunkel = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse("#6FBF73"));
    static IBrush GtGut => ThemeIsLight ? TextGut : GtGutDunkel;

    /// <summary>Kopfleiste mit Ansichts-Knöpfen (wie in Spesen) – Name je Ansicht für Bildschirmleser.</summary>
    WrapPanel GtAnsichten(string key, string prefix, string[] namen, int aktiv, Action<int> waehlen, Func<int, string>? text = null)
    {
        var bar = new WrapPanel { Name = prefix + "-modes", Margin = new Thickness(0, 0, 0, Raster.A8) };
        for (var i = 0; i < namen.Length; i++)
        {
            var ii = i;
            var btn = new Button { Name = prefix + "-mode-" + i, Content = text?.Invoke(i) ?? namen[i], Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 0),
                Background = i == aktiv ? GeldWahl : Brushes.Transparent, BorderBrush = i == aktiv ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(btn, namen[i]);
            btn.Click += (_, _) => { waehlen(ii); Show(key); };
            bar.Children.Add(btn);
        }
        if (GtBusy(key)) bar.Children.Add(new TextBlock { Name = prefix + "-busy", Text = "Läuft …", Foreground = Muted, FontSize = Schrift.Hilfe, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A8, 0) });
        return bar;
    }

    /// <summary>Arbeitsfläche aus Kopf (Ansichten), optionaler Plan-Karte und Inhalt.</summary>
    Grid GtRahmen(string name, string key, string prefix, Control kopf, Control inhalt)
    {
        var grid = new Grid { Name = name, RowDefinitions = new RowDefinitions("Auto,Auto,*"), Margin = new Thickness(4, 0, 10, 4) };
        grid.Children.Add(kopf);
        if (GtPlanKarte(key, prefix) is { } plan) { Grid.SetRow(plan, 1); grid.Children.Add(plan); }
        Grid.SetRow(inhalt, 2); grid.Children.Add(inhalt);
        return grid;
    }

    /// <summary>Zwei Spalten: Liste links (Karte), Details rechts (Karte).</summary>
    static Grid GtZweiSpalten(string prefix, Control links, Control rechts, int breite = 320)
    {
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions($"{breite},12,*") };
        grid.Children.Add(GeldKarte(new ScrollViewer { Content = links, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, prefix + "-liste-karte"));
        var rc = GeldKarte(new ScrollViewer { Content = rechts, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }, prefix + "-detail-karte");
        Grid.SetColumn(rc, 2); grid.Children.Add(rc);
        return grid;
    }

    /// <summary>Zeile in einer Liste links (wählbar, mit Rechtsklick-Menü).</summary>
    Button GtListenZeile(string name, string titel, string unter, bool gewaehlt, bool warn, string screenreader, Action waehlen)
    {
        var row = new Button
        {
            Name = name, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(Raster.A8, 5),
            Background = gewaehlt ? GeldWahl : Brushes.Transparent, BorderBrush = gewaehlt ? Accent : Brushes.Transparent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein),
            Content = new StackPanel { Spacing = 1, Children = {
                new TextBlock { Text = titel, Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
                new TextBlock { Text = unter, Foreground = warn ? K4Warn : Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } },
        };
        AutomationProperties.SetName(row, screenreader);
        row.Click += (_, _) => waehlen();
        return row;
    }
}
