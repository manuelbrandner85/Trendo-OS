using System.Net;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829d: „Zusammen spielen“ – ein Quiz auf mehreren Geräten im selben Heimnetz. Dieser PC zeigt Frage, Auflösung und Bestenliste; die anderen öffnen eine Adresse im Browser
/// und geben Code und Namen ein. Nichts geht ins Internet, es werden keine Namen gespeichert, und das Spiel endet mit „Beenden“, mit dem Dokument oder mit Trendo.
/// Regeln: <see cref="QuizLive"/>, Netz: <see cref="QuizLiveServer"/>.</summary>
public partial class MainWindow
{
    QuizLiveServer? _qlServer;
    string _qlDoc = "", _qlStand = "";
    DispatcherTimer? _qlTakt;
    bool _qlHaken;
    ProgressBar? _qlBalken;
    /// <summary>T-0829d2: Netzwerkadressen für die Auswahl; Tests setzen eigene.</summary>
    internal Func<IReadOnlyList<(string Name, IPAddress Ip)>>? QuizLiveNetze { get; set; }
    IReadOnlyList<(string Name, IPAddress Ip)> QuizNetze() => QuizLiveNetze?.Invoke() ?? (_opt.Isolated ? [("Test", IPAddress.Loopback)] : ShareServer.LanAddresses());
    /// <summary>Laufendes gemeinsames Spiel (Tests und Anzeige).</summary>
    public QuizLiveServer? QuizLiveJetzt => _qlServer;

    /// <summary>Gemeinsames Spiel starten: Quiz prüfen, fragen, dann im Heimnetz öffnen.</summary>
    public async Task QuizLiveStarten(ProgramDocument d)
    {
        Quiz q;
        try { q = QuizReady(d); if (_qlServer is not null) throw new InvalidOperationException("Es läuft schon ein gemeinsames Spiel. Beende es zuerst."); }
        catch (InvalidOperationException e) { ProgramRun(QuizKey, () => throw e); return; }
        var netze = QuizNetze();
        if (netze.Count == 0) { ProgramRun(QuizKey, () => throw new InvalidOperationException("Dieser PC ist mit keinem Heimnetz verbunden. Verbinde ihn mit dem WLAN oder einem Netzwerkkabel.")); return; }
        var ip = netze[0].Ip;
        var id = await FreigabeAsync(new Wirkung("quiz.live", d.Title, "Quiz im Heimnetz öffnen?",
            $"Geräte im selben WLAN können über http://{ip} mitspielen, solange das Spiel läuft. Sie brauchen den Code und sehen nur die Fragen. Nichts geht ins Internet.{(netze.Count > 1 ? " Dieser PC hat mehrere Netzwerkadressen – nach dem Öffnen kannst du eine andere wählen." : "")}\n\nFragt Windows nach, wähle „Private Netzwerke“.", "Spiel öffnen"));
        if (id is null) { _progMsg[QuizKey] = CanApprove ? "Nicht geöffnet. Das Quiz kannst du auch allein spielen." : NurErwachsene; Show(QuizKey); return; }
        ProgramRun(QuizKey, () =>
        {
            // T-0829d2: Während der Rückfrage kann schon ein Spiel gestartet, das Dokument geschlossen oder das Quiz geändert worden sein
            if (_qlServer is not null) throw new InvalidOperationException("Es läuft schon ein gemeinsames Spiel. Beende es zuerst.");
            if (ProgramDocs(QuizKey).All(x => x.Id != d.Id)) throw new InvalidOperationException("Das Quiz ist nicht mehr offen – es wurde kein Spiel gestartet.");
            q = QuizReady(d); QuizStopPlay(d);
            _qlServer = _core.Approvals.Execute(id, "quiz.live", d.Title, () => new QuizLiveServer(new QuizLive(q), ip)); _qlDoc = d.Id; _qlStand = "";
            if (!_qlHaken) { _qlHaken = true; Closed += (_, _) => QuizLiveZu(); }
            _qlTakt ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            _qlTakt.Tick -= QuizLiveTakt; _qlTakt.Tick += QuizLiveTakt; _qlTakt.Start();
            _progMsg[QuizKey] = "Das Spiel ist offen. Alle öffnen die Adresse und geben den Code ein.";
        });
    }

    void QuizLiveTakt(object? s, EventArgs e) => QuizLivePruefen();

    /// <summary>Takt des gemeinsamen Spiels: abgelaufene Zeit auflösen, Anzeige bei Änderungen neu zeichnen, Spiel beenden, wenn das Dokument geschlossen wurde.</summary>
    public void QuizLivePruefen()
    {
        if (_qlServer is not { } srv) return;
        if (ProgramDocs(QuizKey).All(x => x.Id != _qlDoc)) { QuizLiveZu(); return; }
        srv.Spiel.Pruefen();
        if (_qlBalken is { } b && srv.Spiel.Rest is { } r) b.Value = r;
        if (QuizLiveBild(srv.Spiel) == _qlStand || ProgramActive(QuizKey)?.Id != _qlDoc || ActivePageRoot?.GetVisualDescendants().OfType<Control>().Any(c => c.Name == "quiz-live") != true) return;
        Show(QuizKey);
    }
    static string QuizLiveBild(QuizLive l) => $"{l.Stand}|{l.Position}|{l.AnzahlSpieler}|{l.AnzahlAntworten}";

    /// <summary>T-0829d2: andere Netzwerkadresse für dasselbe Spiel – nur, solange noch niemand da ist (beigetretene Geräte verlören sonst die Verbindung).</summary>
    public void QuizLiveAdresse(IPAddress ip)
    {
        if (_qlServer is not { } alt || alt.Adresse.Equals(ip)) return;
        if (alt.Spiel.Stand != QuizLive.Phase.Warten || alt.Spiel.AnzahlSpieler > 0) throw new InvalidOperationException("Die Adresse lässt sich nur ändern, solange noch niemand dabei ist.");
        QuizLiveServer neu; try { neu = new QuizLiveServer(alt.Spiel, ip); } catch (System.Net.Sockets.SocketException) { throw new InvalidOperationException("Diese Adresse lässt sich gerade nicht öffnen. Die bisherige gilt weiter."); }
        alt.Dispose(); _qlServer = neu;
    }

    void QuizLiveZu() { _qlTakt?.Stop(); _qlServer?.Dispose(); _qlServer = null; _qlDoc = ""; _qlBalken = null; }

    /// <summary>Anzeige auf diesem PC – <c>null</c>, wenn zu diesem Dokument kein Spiel läuft.</summary>
    Control? QuizLiveFlaeche(ProgramDocument d)
    {
        if (_qlServer is not { } srv || _qlDoc != d.Id) return null;
        var l = srv.Spiel; _qlStand = QuizLiveBild(l); _qlBalken = null;
        TextBlock T(string t, double g, IBrush? f = null, bool fett = false, string? name = null) => new() { Name = name, Text = t, FontSize = g, Foreground = f ?? Text, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
        Button B(string name, string text, Action go, bool haupt = false)
        {
            var b = new Button { Name = name, Content = text, Padding = new Thickness(20, 10), Margin = new Thickness(5), FontSize = 14, Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1) };
            if (haupt) QuietGold(b); b.Click += (_, _) => ProgramRun(QuizKey, go); return b;
        }
        var ende = B("quiz-live-ende", "Spiel beenden", () => { QuizLiveZu(); _progMsg[QuizKey] = "Das gemeinsame Spiel ist beendet."; });
        var sp = new StackPanel { Spacing = 14, MaxWidth = 1000, Margin = new Thickness(24, 20), HorizontalAlignment = HorizontalAlignment.Stretch };
        var unten = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        switch (l.Stand)
        {
            case QuizLive.Phase.Warten:
                sp.Children.Add(T(l.Quiz.Titel, 24, fett: true));
                sp.Children.Add(T("Öffne auf deinem Handy, Tablet oder PC im selben WLAN diese Adresse:", 14, Muted));
                sp.Children.Add(new SelectableTextBlock { Name = "quiz-live-adresse", Text = srv.Url, FontSize = 30, FontWeight = FontWeight.SemiBold, Foreground = Text, HorizontalAlignment = HorizontalAlignment.Center });
                sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 34, HorizontalAlignment = HorizontalAlignment.Center, Children = {
                    new Border { Background = Brushes.White, Padding = new Thickness(8), CornerRadius = new CornerRadius(8), Child = new Viewbox { Width = 170, Height = 170, Child = QrView(srv.Url) } }.Also(b => AutomationProperties.SetName(b, "QR-Code mit der Adresse")),
                    new StackPanel { VerticalAlignment = VerticalAlignment.Center, Spacing = 4, Children = { T("Code", 14, Muted), T(l.Code[..3] + " " + l.Code[3..], 46, QzGold, true, "quiz-live-code") } } } });
                var namen = l.Namen;
                if (namen.Count == 0 && QuizNetze() is { Count: > 1 } netze)
                {
                    var wahl = new ComboBox { Name = "quiz-live-netz", MinWidth = 300, HorizontalAlignment = HorizontalAlignment.Center, ItemsSource = netze.Select(x => $"{x.Ip}  ({x.Name})").ToList(), SelectedIndex = netze.ToList().FindIndex(x => x.Ip.Equals(srv.Adresse)) };
                    AutomationProperties.SetName(wahl, "Netzwerkadresse wählen"); ToolTip.SetTip(wahl, "Wähle die Adresse aus dem WLAN oder Kabelnetz, in dem auch die anderen Geräte sind.");
                    wahl.SelectionChanged += (_, _) => { if (wahl.SelectedIndex >= 0 && wahl.SelectedIndex < netze.Count) ProgramRun(QuizKey, () => QuizLiveAdresse(netze[wahl.SelectedIndex].Ip)); };
                    sp.Children.Add(T("Klappt es mit dieser Adresse nicht? Nimm eine andere:", 13, Muted)); sp.Children.Add(wahl);
                }
                sp.Children.Add(T(namen.Count == 0 ? "Noch niemand da." : namen.Count == 1 ? "1 Person ist dabei" : $"{namen.Count} Personen sind dabei", 14, Muted, name: "quiz-live-anzahl"));
                var w = new WrapPanel { Name = "quiz-live-namen", HorizontalAlignment = HorizontalAlignment.Center };
                foreach (var n in namen) w.Children.Add(new Border { Margin = new Thickness(4), Padding = new Thickness(12, 6), CornerRadius = new CornerRadius(8), BorderBrush = QzLinie, BorderThickness = new Thickness(1), Child = new TextBlock { Text = n, FontSize = 15, Foreground = Text } });
                sp.Children.Add(w);
                unten.Children.Add(B("quiz-live-los", "Spiel starten", l.Starten, true).Also(b => b.IsEnabled = namen.Count > 0));
                break;
            case QuizLive.Phase.Frage or QuizLive.Phase.Aufloesung:
            {
                var f = l.Aktuell; var auf = l.Stand == QuizLive.Phase.Aufloesung;
                sp.Children.Add(T($"Frage {l.Position + 1} von {l.Reihenfolge.Count}", 13, Muted));
                if (l.Rest is { } r) sp.Children.Add(_qlBalken = new ProgressBar { Name = "quiz-live-zeit", Minimum = 0, Maximum = l.Quiz.ZeitFuer(f), Value = r, Height = 8, Foreground = QzGold });
                sp.Children.Add(T(f.Typ == "luecke" ? auf ? QuizKit.MitLoesung(f.Text) : QuizKit.LueckenText(f.Text) : f.Text, 28, fett: true, name: "quiz-live-frage"));
                if (QuizBildAnsicht(l.Quiz, f.Bild, 900) is { } bm) sp.Children.Add(new Image { Source = bm, MaxHeight = 240, StretchDirection = StretchDirection.DownOnly }.Also(x => AutomationProperties.SetName(x, f.BildText ?? "Bild zur Frage")));
                if (QuizKit.HatAntwortwahl(f.Typ) || f.Typ == "reihenfolge" && !auf)
                {
                    var folge = l.AntwortFolge; var zahl = QuizKit.HatAntwortwahl(f.Typ) ? l.Verteilung() : []; var grid = new UniformGrid { Columns = f.Typ == "reihenfolge" ? 1 : 2 };
                    for (var k = 0; k < folge.Count; k++)
                    {
                        var a = f.Antworten[folge[k]]; var richtig = auf && a.Richtig;
                        var zeile = new DockPanel { Children = { QuizForm(k, 24).Also(x => x.Margin = new Thickness(2, 0, 12, 0)) } };
                        if (auf) { var z = new TextBlock { Name = $"quiz-live-zahl-{k}", Text = (richtig ? "✓  " : "") + zahl[k], FontSize = 20, FontWeight = FontWeight.Bold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center }; DockPanel.SetDock(z, Avalonia.Controls.Dock.Right); zeile.Children.Add(z); }
                        var inhalt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = QuizKit.AntwortName(f, folge[k], folge), FontSize = 18, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap } } };
                        if (QuizBildAnsicht(l.Quiz, a.Bild, 500) is { } ab) inhalt.Children.Insert(0, new Image { Source = ab, Height = 90 });
                        zeile.Children.Add(inhalt);
                        grid.Children.Add(new Border { Margin = new Thickness(5), Padding = new Thickness(12, 12), MinHeight = 64, CornerRadius = new CornerRadius(8), Background = Brush.Parse(QuizFormen.Zu(k).Farbe), BorderBrush = richtig ? Text : Brushes.Transparent, BorderThickness = new Thickness(3), Opacity = !auf || richtig || f.Typ == "umfrage" ? 1 : 0.55, Child = zeile });
                    }
                    sp.Children.Add(grid);
                }
                if (auf)
                {
                    if (f.Typ is "luecke" or "zuordnen" or "reihenfolge" or "schieber") sp.Children.Add(T("Richtig ist: " + QuizKit.Loesung(f, QuizFolge(l.Quiz, f, l.Seed)), 17, QzGut, name: "quiz-live-loesung"));
                    if (f.Erklaerung.Trim().Length > 0) sp.Children.Add(T(f.Erklaerung, 14, Muted));
                    sp.Children.Add(QuizLiveListe(l, 5));
                    unten.Children.Add(B("quiz-live-weiter", l.Position + 1 < l.Reihenfolge.Count ? "Nächste Frage" : "Endstand zeigen", l.Weiter, true));
                }
                else
                {
                    sp.Children.Add(T($"{l.AnzahlAntworten} von {l.AnzahlSpieler} haben geantwortet", 15, Muted, name: "quiz-live-antworten"));
                    unten.Children.Add(B("quiz-live-aufloesen", "Auflösen", l.Aufloesen, true));
                }
                break;
            }
            default:
                sp.Children.Add(T(l.Quiz.Fragen.All(f => f.Typ == "umfrage") ? "Danke fürs Mitmachen" : "Endstand", 26, fett: true));
                sp.Children.Add(QuizLiveListe(l, 60));
                break;
        }
        unten.Children.Add(ende); sp.Children.Add(unten);
        return new Border { Name = "quiz-live", CornerRadius = new CornerRadius(10), Background = QzFlaeche, BorderBrush = QzLinie, BorderThickness = new Thickness(1), Child = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp } };
    }

    Control QuizLiveListe(QuizLive l, int hoechstens)
    {
        var sp = new StackPanel { Name = "quiz-live-liste", Spacing = 4, Width = 460, HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var (platz, name, punkte) in l.Bestenliste().Take(hoechstens))
            sp.Children.Add(new Border { Padding = new Thickness(12, 7), CornerRadius = new CornerRadius(7), Background = Brush.Parse(platz == 1 ? C("#3A2F1A", "#F3E9C9") : C("#26211B", "#F6F3EC")), Child = new Grid { ColumnDefinitions = new ColumnDefinitions("36,*,Auto"), Children = {
                new TextBlock { Text = platz + ".", Foreground = QzGold, FontWeight = FontWeight.Bold, FontSize = 15 }, Pos(new TextBlock { Text = name, Foreground = Text, FontSize = 15, TextTrimming = TextTrimming.CharacterEllipsis }, 1), Pos(new TextBlock { Text = punkte.ToString("0.##"), Foreground = Text, FontSize = 15 }, 2) } } });
        return sp;
    }
}
