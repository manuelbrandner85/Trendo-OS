using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Lernen;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829d: Arbeitsfläche der Nachhilfe im Aufbau bekannter Lernprogramme: links der Lernpfad mit dem Stand je Thema, in der Mitte EINE große Aufgabe, in der man direkt antwortet –
/// mit sofortiger Rückmeldung, gestuften Hinweisen und Lösungsweg. Angefangene Antworten und Entwürfe eigener Übungen stehen mit jedem Zeichen im Dokument (Begleitdaten).
/// Es gibt keine Uhr, keine Ranglisten und keine Punktabzüge zu sehen.</summary>
public partial class MainWindow
{
    const string NhFlaechenArt = "Übungsfläche mit Lernpfad (wie in einem Lernprogramm)";
    readonly Dictionary<string, double> _nhRolle = [];
    /// <summary>Dokument, dessen Antwortfeld nach dem nächsten Aufbau den Cursor bekommt.</summary>
    string _nhFokus = "";
    bool _nhSpricht, _nhHoert;

    static IBrush TutorStufeBrush(string s) => s switch { "gemeistert" => QzGold, "sicher" => QzGut, "vertraut" => Brush.Parse(C("#93C5FD", "#1D4ED8")), "versucht" => QzWarn, _ => Muted };

    // ---------- Entwürfe: jedes Zeichen steht im Dokument ----------

    string TutorEntwurf(ProgramDocument d, string feld) => Nachhilfe.Entwurf(d, feld);
    void TutorEntwurfSetzen(ProgramDocument d, string feld, string text)
    {
        if (d.ReadOnly || Nachhilfe.Entwurf(d, feld) == text) return;
        var neu = !d.Dirty; Nachhilfe.EntwurfSetzen(d, feld, text);
        if (AssistQuiet > 0) return;
        if (neu && ActivePageRoot is { } seite) PaintSaveState(seite, TutorKey, d);
        ProgramSaveSoon();
    }
    /// <summary>Feld, dessen Text mit jedem Zeichen als Entwurf im Dokument steht; angemeldet für den zentralen Weg der Programmhülle.</summary>
    void TutorLaufend(TextBox t, ProgramDocument d, string feld)
    {
        void Uebernehmen() => TutorEntwurfSetzen(d, feld, t.Text ?? "");
        t.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) Uebernehmen(); };
        OffeneEingaben.Anmelden(t, _ => Uebernehmen());
    }
    TextBox TutorFeld(ProgramDocument d, string name, string feld, string hint)
    {
        var t = new TextBox { Name = name, Text = TutorEntwurf(d, feld), PlaceholderText = hint, MaxLength = 4000, TextWrapping = TextWrapping.Wrap, MaxHeight = 130 };
        AutomationProperties.SetName(t, hint); ToolTip.SetTip(t, hint);
        TutorLaufend(t, d, feld);
        return t;
    }

    Button TutorKnopf(string name, string text, Action go, bool haupt = false, string? tip = null, bool an = true)
    {
        var b = new Button { Name = name, Content = text, Padding = new Thickness(haupt ? 22 : 14, 9), FontSize = 14, Margin = new Thickness(0, 0, 8, 8), Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1), IsEnabled = an };
        if (haupt) QuietGold(b); if (tip is not null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => ProgramRun(TutorKey, go); return b;
    }

    // ---------- Aufbau ----------

    Control TutorWorkspace(ProgramDocument d)
    {
        var grid = new Grid { Name = "nh-flaeche", ColumnDefinitions = new ColumnDefinitions("286,12,*") };
        grid.Children.Add(TutorPfad(d));
        grid.Children.Add(Pos(TutorMitte(d), 2));
        BueroFileDrop(grid, TutorKey, BueroExt(".csv", ".tsv", ".txt"), "CSV-Dateien mit Übungen", (doc, files) => { foreach (var f in files) TutorImport(doc, f); });
        grid.KeyDown += (_, e) => // Ziffern wählen eine Antwort, solange man nicht schreibt
        {
            var k = e.Key is >= Key.D1 and <= Key.D9 ? e.Key - Key.D1 : e.Key is >= Key.NumPad1 and <= Key.NumPad9 ? e.Key - Key.NumPad1 : -1;
            if (k < 0 || e.KeyModifiers != KeyModifiers.None || e.Source is TextBox) return;
            if (grid.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "nh-wahl-" + k && b.IsEffectivelyEnabled) is null) return;
            var w = Nachhilfe.Auswahl(Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d)); e.Handled = true; ProgramRun(TutorKey, () => TutorAntwort(d, w[k]));
        };
        grid.AttachedToVisualTree += (_, _) =>
        {
            if (_nhFokus != d.Id) return;
            _nhFokus = "";
            _ui.Post(() =>
            {
                foreach (var n in new[] { "nh-eingabe", "nh-weiter", "nh-wahl-0" })
                    if (grid.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == n && c.IsEffectivelyVisible && c.IsEffectivelyEnabled && c is not TextBox { IsReadOnly: true }) is { } c) { c.Focus(); if (c is TextBox t) t.SelectAll(); break; }
            }, DispatcherPriority.Input);
        };
        return WorkSurface.Mark(EinstellungenRechts(grid), NhFlaechenArt);
    }

    // ---------- links: Lernpfad ----------

    Control TutorPfad(ProgramDocument d)
    {
        var fach = Nachhilfe.FachOf(d); var pfad = Nachhilfe.Pfad(fach, Nachhilfe.KlasseOf(d)); var proz = Nachhilfe.Fortschritt(d);
        var oben = new StackPanel { Spacing = 6, Margin = new Thickness(2, 0, 10, 10) };
        if (ProgramLevel == UserLevel.Einfach) oben.Children.Add(TutorFachBox(d)); // Einfach: keine Eigenschaften-Spalte – Fach und Klasse stehen dann hier
        oben.Children.Add(H($"{Nachhilfe.Faecher.First(f => f.Id == fach).Name}, Klasse {Nachhilfe.KlasseOf(d)}", 15));
        var balken = new ProgressBar { Name = "nh-fortschritt", Minimum = 0, Maximum = 100, Value = proz, Height = 8, Foreground = QzGold }; AutomationProperties.SetName(balken, $"Fortschritt: {proz} Prozent");
        oben.Children.Add(balken); oben.Children.Add(P($"{proz} % dieses Lernpfads sitzen sicher", Muted, 11.5));
        var nochmal = Nachhilfe.NochmalAnzahl(d);
        if (nochmal > 0) oben.Children.Add(TutorKnopf("nh-nochmal", nochmal == 1 ? "1 Aufgabe nochmal üben" : $"{nochmal} Aufgaben nochmal üben", () => TutorRetry(d), tip: "Aufgaben, die nicht auf Anhieb geklappt haben.").Also(b => { b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 4, 0, 0); b.FontSize = 13; b.Padding = new Thickness(10, 7); }));

        var left = new StackPanel { Name = "nh-pfad", Margin = new Thickness(0, 0, 10, 8) };
        for (var i = 0; i < pfad.Count; i++)
        {
            var t = pfad[i]; var st = Nachhilfe.Stand(d, t); var on = d.Text("thema") == t.Id; var due = st.Faellig is { } f && f <= DateTime.Today; var farbe = TutorStufeBrush(st.Stufe);
            var punkt = new Panel { Width = 26, Children = {
                new Rectangle { Width = 2, Fill = QzLinie, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, i == 0 ? 20 : 0, 0, 0), VerticalAlignment = VerticalAlignment.Stretch, IsVisible = pfad.Count > 1 }.Also(r => { if (i == pfad.Count - 1) { r.VerticalAlignment = VerticalAlignment.Top; r.Height = 20; } }),
                new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 9, 0, 0), BorderThickness = new Thickness(2), BorderBrush = st.Stufe == "neu" ? QzLinie : farbe, Background = QzFlaeche,
                    Child = new TextBlock { Text = st.Stufe switch { "gemeistert" => "★", "sicher" => "✓", "vertraut" => "●", "versucht" => "○", _ => "" }, FontSize = 11, Foreground = farbe, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } } };
            var b = new Button { Name = "nh-thema-" + i, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(10, 7), Margin = new Thickness(4, 2, 0, 2), CornerRadius = new CornerRadius(8),
                Background = on ? Brush.Parse(C("#2A2318", "#F3E9C9")) : Brushes.Transparent, BorderBrush = on ? QzGold : Brushes.Transparent, BorderThickness = new Thickness(1),
                Content = new StackPanel { Spacing = 1, Children = {
                    new TextBlock { Text = t.Titel, Foreground = Text, FontSize = 13.5, FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = Nachhilfe.StufeName(st.Stufe) + (st.Faellig is { } ff ? due ? " · heute wiederholen" : $" · wieder am {ff:dd.MM.}" : ""), Foreground = due ? QzWarn : on && st.Stufe == "neu" ? Text : farbe, FontSize = 11.5, TextWrapping = TextWrapping.Wrap } } } };
            AutomationProperties.SetName(b, $"{t.Titel}, {Nachhilfe.StufeName(st.Stufe)}" + (due ? ", heute wiederholen" : "") + (on ? ", gewählt" : ""));
            ToolTip.SetTip(b, $"{t.Einfuehrung}\nKlasse {t.VonKlasse} bis {t.BisKlasse}");
            b.Click += (_, _) => ProgramRun(TutorKey, () => { Nachhilfe.ThemaWaehlen(d, t.Id); _nhFeedback.Remove(d.Id); _nhKi.Remove(d.Id); });
            b.ContextMenu = BueroMenu(TutorKey, "nh-thema-menu", null,
                ("nh-ctx-practice", "Dieses Thema üben", () => { Nachhilfe.ThemaWaehlen(d, t.Id); TutorNext(d); }, true),
                ("nh-ctx-sheet", "Arbeitsblatt dazu (Export)", () => { Nachhilfe.ThemaWaehlen(d, t.Id); _progMsg[TutorKey] = "Oben unter „Exportieren“ das Arbeitsblatt als ODT oder DOCX speichern."; }, true));
            var zeile = new Grid { ColumnDefinitions = new ColumnDefinitions("26,*") }; zeile.Children.Add(punkt); zeile.Children.Add(Pos(b, 1)); left.Children.Add(zeile);
        }
        if (pfad.Count == 0) left.Children.Add(P("Für diese Klasse gibt es in diesem Fach noch keine Themen – wähle eine andere Klasse.", Muted, 12));
        var roll = new ScrollViewer { Name = "nh-pfad-roll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = left, Offset = new Vector(0, _nhRolle.GetValueOrDefault(d.Id)) };
        roll.ScrollChanged += (_, _) => { if (roll.IsAttachedToVisualTree()) _nhRolle[d.Id] = roll.Offset.Y; };
        var dock = new DockPanel(); dock.Children.Add(oben.Also(o => DockPanel.SetDock(o, Avalonia.Controls.Dock.Top))); dock.Children.Add(roll);
        return dock;
    }

    // ---------- Mitte: eine große Aufgabe ----------

    Control TutorMitte(ProgramDocument d)
    {
        var center = new StackPanel { Name = "nh-mitte", Spacing = 12, MaxWidth = 900, Margin = new Thickness(0, 0, 10, 8) };
        var thema = Nachhilfe.AktuellesThema(d); var test = Nachhilfe.EinstufungAufgabe(d);
        if (thema is not null && test is null) center.Children.Add(TutorKarte(new StackPanel { Spacing = 4, Children = { H(thema.Titel, 18), P(thema.Einfuehrung, Muted, 13) } }, "nh-thema-karte", new Thickness(20, 12)));
        center.Children.Add(TutorKarte(test is not null ? TutorTest(d, test) : Nachhilfe.Uebung(d) is { } u ? TutorAufgabe(d, u) : TutorLeer(d, thema), "nh-uebung", new Thickness(28, 22)));
        center.Children.Add(TutorKi(d, test is not null));
        return new ScrollViewer { Name = "nh-mitte-roll", HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = center };
    }

    static Border TutorKarte(Control c, string name, Thickness rand) => new() { Name = name, Padding = rand, CornerRadius = new CornerRadius(12), Background = QzFlaeche, BorderBrush = QzLinie, BorderThickness = new Thickness(1), Child = c };

    Control TutorLeer(ProgramDocument d, Nachhilfe.Thema? thema)
    {
        var sp = new StackPanel { Name = "nh-leer", Spacing = 12, MinHeight = 230, VerticalAlignment = VerticalAlignment.Center };
        if (Nachhilfe.EinstufungText(d) is { Length: > 0 } fertig) sp.Children.Add(new TextBlock { Name = "nh-einst-ergebnis", Text = fertig, Foreground = Text, FontSize = 18, TextWrapping = TextWrapping.Wrap });
        else sp.Children.Add(new TextBlock { Text = thema is null ? "Wähle links ein Thema." : "Bereit? Dann hol dir die erste Aufgabe.", Foreground = Text, FontSize = 22, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(P("Eine Runde hat fünf Aufgaben. Du hast so viel Zeit, wie du brauchst, und Hinweise gibt es jederzeit.", Muted, 13.5));
        var reihe = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        if (thema is not null) reihe.Children.Add(TutorKnopf("nh-start", "Aufgabe holen", () => TutorNext(d), true));
        if (Nachhilfe.Pfad(Nachhilfe.FachOf(d), Nachhilfe.KlasseOf(d)).Count > 1) reihe.Children.Add(TutorKnopf("nh-einst-los", "Wo fange ich am besten an?", () => TutorEinstufung(d), tip: "Kurze Einstufung: je zwei Aufgaben aus bis zu sechs Themen. Danach schlägt Trendo dir einen Startpunkt vor."));
        sp.Children.Add(reihe); return sp;
    }

    /// <summary>Kopfzeile der Aufgabe: links wo man steht, rechts „Vorlesen“.</summary>
    Control TutorKopf(ProgramDocument d, JsonObject u, Control links)
    {
        var vor = new Button { Name = "nh-vorlesen", Content = _nhSpricht ? "Liest vor …" : "Vorlesen", Padding = new Thickness(12, 5), FontSize = 12.5, Background = Brushes.Transparent, Foreground = Text, BorderBrush = QzLinie, BorderThickness = new Thickness(1), IsEnabled = !_nhSpricht };
        ToolTip.SetTip(vor, "Liest die Aufgabe mit einer Stimme auf diesem PC vor."); vor.Click += (_, _) => _ = TutorVorlesen(d);
        var k = new DockPanel { Children = { vor.Also(b => DockPanel.SetDock(b, Avalonia.Controls.Dock.Right)), links } }; return k;
    }

    /// <summary>Antwort geben: bei Auswahl-Aufgaben große Knöpfe, sonst ein großes Feld.</summary>
    void TutorAntwortFeld(ProgramDocument d, JsonObject u, StackPanel sp, bool fertig, out bool knoepfe)
    {
        var wahl = Nachhilfe.Auswahl(u); knoepfe = wahl.Count > 0; var feld = Nachhilfe.AntwortFeld(u);
        if (knoepfe)
        {
            var versucht = (u["eingaben"] as JsonArray ?? []).Select(x => x.AsText()).ToHashSet(); var richtig = fertig ? (u["antworten"] as JsonArray)?.FirstOrDefault().AsText() : null;
            var g = new UniformGrid { Name = "nh-wahl", Columns = wahl.Count <= 3 && wahl.All(w => w.Length < 22) ? wahl.Count : 2, Margin = new Thickness(-5, 0) };
            for (var i = 0; i < wahl.Count; i++)
            {
                var w = wahl[i]; var gut = fertig && w == richtig; var schon = !gut && versucht.Contains(w);
                var b = new Button { Name = "nh-wahl-" + i, Margin = new Thickness(5), MinHeight = 62, Padding = new Thickness(14, 10), CornerRadius = new CornerRadius(10), HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
                    Background = Brush.Parse(C("#26211B", "#F6F3EC")), BorderBrush = gut ? QzGut : schon ? QzWarn : QzLinie, BorderThickness = new Thickness(2), IsEnabled = !fertig && !schon, Content = new TextBlock { Text = (gut ? "✓  " : "") + w, FontSize = 18, Foreground = Text, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center } };
                AutomationProperties.SetName(b, w + (gut ? ", richtig" : schon ? ", schon versucht" : "")); if (schon) ToolTip.SetTip(b, "Das hast du schon versucht.");
                b.Click += (_, _) => ProgramRun(TutorKey, () => TutorAntwort(d, w)); g.Children.Add(b);
            }
            sp.Children.Add(g); return;
        }
        var input = new TextBox { Name = "nh-eingabe", Text = TutorEntwurf(d, feld), PlaceholderText = "Deine Antwort", FontSize = 24, Height = 56, MaxLength = 400, IsReadOnly = fertig, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(14, 8) };
        AutomationProperties.SetName(input, "Deine Antwort");
        if (!fertig) TutorLaufend(input, d, feld);
        input.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; ProgramRun(TutorKey, () => { if (fertig) TutorNext(d); else TutorCheck(d); }); } };
        var zeile = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto") };
        zeile.Children.Add(input);
        if (u["einheit"].AsText() is { Length: > 0 } eh) zeile.Children.Add(Pos(new TextBlock { Text = eh, FontSize = 20, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) }, 1));
        if (!fertig) zeile.Children.Add(Pos(TutorKnopf("nh-sprechen", _nhHoert ? "Hört zu …" : "Sprechen", () => _ = TutorSprechen(d), tip: "Antwort sagen statt tippen. Die Aufnahme wird auf diesem PC in Text umgewandelt.", an: !_nhHoert).Also(b => b.Margin = new Thickness(10, 0, 0, 0)), 2));
        // linksbündig, höchstens 640 breit, in schmalen Fenstern so breit wie die Karte
        sp.Children.Add(new Grid { ColumnDefinitions = { new ColumnDefinition(1, GridUnitType.Star) { MaxWidth = 640 } }, Children = { zeile } });
    }

    Control TutorFrage(JsonObject u)
    {
        var t = u["frage"].AsText() ?? ""; return new SelectableTextBlock { Name = "nh-frage", Text = t, Foreground = Text, FontSize = t.Length > 160 ? 20 : t.Length > 60 ? 24 : 32, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 14) };
    }

    Control TutorAufgabe(ProgramDocument d, JsonObject u)
    {
        var card = new StackPanel { Spacing = 10, MinHeight = 230 }; var gezeigt = u["loesungGezeigt"].AsBool(); var done = u["geloest"].AsBool() || gezeigt;
        var st = Nachhilfe.ThemaById(u["thema"].AsText()) is { } th ? Nachhilfe.Stand(d, th) : null;
        // Runde: fünf Punkte, gefüllt = geschafft; nach der fünften Aufgabe beginnt die Zählung neu
        var inRunde = st?.InRunde ?? 0; if (done && inRunde == 0) inRunde = Nachhilfe.RundeLaenge; var nr = done ? inRunde : inRunde + 1;
        var runde = new StackPanel { Name = "nh-runde", Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        for (var i = 0; i < Nachhilfe.RundeLaenge; i++) runde.Children.Add(new Ellipse { Width = 12, Height = 12, Fill = i < inRunde ? QzGold : Brushes.Transparent, Stroke = i == nr - 1 ? Text : i < inRunde ? QzGold : QzLinie, StrokeThickness = 2 });
        runde.Children.Add(new TextBlock { Text = $"Aufgabe {nr} von {Nachhilfe.RundeLaenge}" + u["quelle"].AsText() switch { "ki" => " · von der KI erzeugt", "eigen" => " · eigene Übung", "nochmal" => " · nochmal üben", _ => "" }, Foreground = Muted, FontSize = 12.5, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
        AutomationProperties.SetName(runde, $"Aufgabe {nr} von {Nachhilfe.RundeLaenge} in dieser Runde");
        card.Children.Add(TutorKopf(d, u, runde)); card.Children.Add(TutorFrage(u));
        TutorAntwortFeld(d, u, card, done, out var knoepfe);

        if (_nhFeedback.TryGetValue(d.Id, out var fb))
        {
            var farbe = fb.Ok ? QzGut : gezeigt ? QzLinie : QzWarn;
            card.Children.Add(new Border { Padding = new Thickness(14, 10), CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(4, 0, 0, 0), BorderBrush = farbe, Background = Brush.Parse(C("#14100C", "#F6F3EC")),
                Child = new SelectableTextBlock { Name = "nh-rueckmeldung", Text = (fb.Ok ? "✓ " : "") + fb.Text, Foreground = fb.Ok ? QzGut : Text, FontSize = 15.5, TextWrapping = TextWrapping.Wrap } }.Also(b => AutomationProperties.SetLiveSetting(b, AutomationLiveSetting.Polite)));
        }
        var alle = (u["hinweise"] as JsonArray ?? []).Select(x => x.AsText() ?? "").Where(x => x.Length > 0).ToList(); var shown = Math.Min((int)ProgramDocument.ToNumber(u["hinweiseGezeigt"]), alle.Count);
        for (var h = 0; h < shown; h++) card.Children.Add(new TextBlock { Name = "nh-hinweis-" + h, Text = $"💡 Hinweis {h + 1}: {alle[h]}", Foreground = Text, FontSize = 14.5, TextWrapping = TextWrapping.Wrap });

        var versuche = Nachhilfe.VersucheEcht(d); // M6: auch nach Strg+Z
        var reihe = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        if (done) reihe.Children.Add(TutorKnopf("nh-weiter", "Weiter", () => TutorNext(d), true, "Nächste Aufgabe (Eingabetaste)"));
        else
        {
            if (!knoepfe) reihe.Children.Add(TutorKnopf("nh-pruefen", "Prüfen", () => TutorCheck(d), true, "Antwort prüfen (Eingabetaste)"));
            reihe.Children.Add(TutorKnopf("nh-hinweis", alle.Count > 0 && shown < alle.Count && shown > 0 ? "Noch ein Hinweis" : "Hinweis", () => TutorHint(d), tip: "Ein Denkanstoß – die Lösung verrät er nicht.", an: shown < alle.Count));
        }
        var darf = !d.Flag("sokratisch") || versuche > 0 || done;
        if (!gezeigt || !_nhFeedback.ContainsKey(d.Id)) reihe.Children.Add(TutorKnopf("nh-loesung", "Lösungsweg zeigen", () => TutorSolution(d), tip: darf ? "Zeigt die Lösung mit Rechenweg." : "Erst nach deinem ersten Versuch.", an: darf));
        card.Children.Add(reihe);
        if (!done && !knoepfe && (u["eingaben"] as JsonArray)?.LastOrDefault().AsText() is { Length: > 0 } zuletzt) card.Children.Add(P($"Schon probiert: {(zuletzt.Length > 60 ? zuletzt[..60] + " …" : zuletzt)}", Muted, 12));
        return card;
    }

    // ---------- Einstufung ----------

    Control TutorTest(ProgramDocument d, JsonObject a)
    {
        var (nr, von) = Nachhilfe.EinstufungStand(d); var sp = new StackPanel { Name = "nh-einstufung", Spacing = 10, MinHeight = 230 };
        sp.Children.Add(TutorKopf(d, a, new TextBlock { Text = $"Einstufung: Aufgabe {nr} von {von}", Foreground = Muted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center }));
        var bar = new ProgressBar { Name = "nh-einst-balken", Minimum = 0, Maximum = von, Value = nr - 1, Height = 6, Foreground = QzGold }; AutomationProperties.SetName(bar, $"Aufgabe {nr} von {von}"); sp.Children.Add(bar);
        if (_nhFeedback.TryGetValue(d.Id, out var fb)) sp.Children.Add(new TextBlock { Name = "nh-rueckmeldung", Text = (fb.Ok ? "✓ " : "") + fb.Text, Foreground = fb.Ok ? QzGut : Muted, FontSize = 13.5, TextWrapping = TextWrapping.Wrap });
        sp.Children.Add(TutorFrage(a)); TutorAntwortFeld(d, a, sp, false, out var knoepfe);
        var reihe = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
        if (!knoepfe) reihe.Children.Add(TutorKnopf("nh-pruefen", "Antworten", () => TutorCheck(d), true));
        reihe.Children.Add(TutorKnopf("nh-weissnicht", "Weiß ich noch nicht", () => TutorAntwort(d, null), tip: "Ganz in Ordnung. Daran erkennt Trendo, wo du anfangen kannst."));
        reihe.Children.Add(TutorKnopf("nh-einst-ende", "Einstufung beenden", () => { Nachhilfe.EinstufungBeenden(d); _nhFeedback.Remove(d.Id); _progMsg[TutorKey] = "Einstufung beendet. Wähle links ein Thema."; }));
        sp.Children.Add(reihe); sp.Children.Add(P("Das ist kein Test mit Note. Es zählt nicht für deinen Fortschritt.", Muted, 12)); return sp;
    }

    void TutorEinstufung(ProgramDocument d)
    {
        Nachhilfe.EinstufungStarten(d, TutorRng()); _nhFeedback.Remove(d.Id); _nhKi.Remove(d.Id); _nhFokus = d.Id;
        _progMsg[TutorKey] = "Einstufung: Antworte, was du weißt. „Weiß ich noch nicht“ ist völlig in Ordnung.";
    }

    /// <summary>Antwort geben – in der Einstufung oder in der Übung; <c>null</c> = „Weiß ich noch nicht“ (nur Einstufung).</summary>
    void TutorAntwort(ProgramDocument d, string? antwort)
    {
        if (Nachhilfe.EinstufungAufgabe(d) is { } a)
        {
            var r = Nachhilfe.EinstufungAntwort(d, antwort); _nhFokus = d.Id;
            if (!r.Zaehlt) { _nhFeedback[d.Id] = (r.Rueckmeldung, false); _progMsg[TutorKey] = r.Rueckmeldung; return; }
            Nachhilfe.EntwurfSetzen(d, Nachhilfe.AntwortFeld(a), "");
            if (Nachhilfe.EinstufungLaeuft(d)) _nhFeedback[d.Id] = (r.Rueckmeldung, r.Richtig); else _nhFeedback.Remove(d.Id);
            _progMsg[TutorKey] = r.Rueckmeldung; return;
        }
        var (ok, msg) = Nachhilfe.Pruefen(d, antwort ?? "");
        _nhFeedback[d.Id] = (msg, ok); _nhFokus = d.Id;
        var st = Nachhilfe.AktuellesThema(d) is { } t ? Nachhilfe.Stand(d, t) : null;
        _progMsg[TutorKey] = ok ? "✓ Richtig!" + (st is { InRunde: 0, Faellig: { } f } ? $" Runde fertig – nächste Wiederholung am {f:dd.MM.yyyy}." : "") : msg;
    }

    void TutorRetry(ProgramDocument d)
    {
        if (Nachhilfe.NochmalUeben(d) is null) { _progMsg[TutorKey] = "Hier wartet nichts: Alle Aufgaben haben zuletzt auf Anhieb geklappt."; return; }
        _nhFeedback.Remove(d.Id); _nhKi.Remove(d.Id); _nhFokus = d.Id;
        _progMsg[TutorKey] = "Diese Aufgabe hattest du schon mal. Klappt sie jetzt auf Anhieb, ist sie erledigt.";
    }

    // ---------- Vorlesen und Sprechen (nur auf diesem PC) ----------

    /// <summary>Aufgabe vorlesen. Ohne eingerichtete Stimme steht in der Meldung, wo man sie lädt.</summary>
    public async Task TutorVorlesen(ProgramDocument d)
    {
        if (_nhSpricht) return;
        var u = Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d);
        if (u is null) { _progMsg[TutorKey] = "Hol dir zuerst eine Aufgabe, dann lese ich sie vor."; Show(TutorKey); return; }
        if (SpeakOverride is null && (!KiStore.RuntimeReady(KiRuntime.Piper) || !KiLibrary.Models.Any(m => m.Kind == KiKind.TextZuSprache && KiStore.ModelReady(m))))
        { _progMsg[TutorKey] = "Zum Vorlesen fehlt noch eine Stimme auf diesem PC. Du findest sie in der KI-Bibliothek unter „Text zu Sprache“."; Show(TutorKey); return; }
        _nhSpricht = true; _progMsg[TutorKey] = "Die Aufgabe wird vorgelesen."; Show(TutorKey);
        try { await Speak(Nachhilfe.Vorlesetext(u["frage"].AsText() ?? ""), CancellationToken.None); }
        catch (Exception e) when (e is IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { _progMsg[TutorKey] = "Vorlesen ging gerade nicht: " + e.Message; }
        finally { _nhSpricht = false; if (CurrentView == TutorKey) Show(TutorKey); }
    }

    /// <summary>Antwort sprechen: Der erkannte Text landet im Antwortfeld – geprüft wird erst, wenn man „Prüfen“ wählt, damit ein Hörfehler nicht als Versuch zählt.</summary>
    public async Task TutorSprechen(ProgramDocument d)
    {
        if (_nhHoert) return;
        var u = Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d); if (u is null) return;
        _nhHoert = true; _progMsg[TutorKey] = "Ich höre zu. Sag deine Antwort und mach dann eine kurze Pause."; Show(TutorKey);
        try
        {
            var gehoert = await ListenOnce(CancellationToken.None);
            if (gehoert is null) { _progMsg[TutorKey] = "Zum Sprechen braucht dieser PC ein Mikrofon und FFmpeg (unter „Programme“ einrichten). Tippen geht immer."; return; }
            var text = Nachhilfe.AusSprache(u, gehoert);
            if (text.Length == 0) { _progMsg[TutorKey] = "Ich habe nichts verstanden. Versuch es noch einmal oder tippe die Antwort."; return; }
            if (Nachhilfe.AntwortFeld(u) != Nachhilfe.AntwortFeld(Nachhilfe.EinstufungAufgabe(d) ?? Nachhilfe.Uebung(d))) { _progMsg[TutorKey] = "Inzwischen ist eine andere Aufgabe offen. Sag die Antwort bitte noch einmal."; return; }
            TutorEntwurfSetzen(d, Nachhilfe.AntwortFeld(u), text); _nhFokus = d.Id; _progMsg[TutorKey] = $"Verstanden: {text}. Stimmt das? Dann „Prüfen“.";
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or System.ComponentModel.Win32Exception) { _progMsg[TutorKey] = "Zuhören ging gerade nicht: " + e.Message; }
        finally { _nhHoert = false; if (CurrentView == TutorKey) Show(TutorKey); }
    }

    // ---------- KI-Lernhilfe ----------

    Control TutorKi(ProgramDocument d, bool test)
    {
        var q = new TextBox { Name = "nh-ki-frage", Text = TutorEntwurf(d, "ki"), PlaceholderText = test ? "In der Einstufung hilft die KI nicht mit." : "Frag die KI, z. B. „Wie fange ich an?“", IsEnabled = !test, MaxLength = 1000 };
        AutomationProperties.SetName(q, "Frage an die KI");
        TutorLaufend(q, d, "ki");
        q.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; _ = TutorAskAsync(d, q.Text ?? ""); } };
        var ask = new Button { Name = "nh-ki-fragen", Content = _nhBusy ? "Denkt nach …" : "KI fragen", Padding = new Thickness(12, 6), IsEnabled = !_nhBusy && !test };
        ask.Click += (_, _) => _ = TutorAskAsync(d, q.Text ?? "");
        var ki = new StackPanel { Spacing = 6, Children = {
            new DockPanel { Children = { new Border { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Margin = new Thickness(8, 0, 0, 0), Child = ask }, q } },
            new TextBlock { Text = "Die KI läuft nur auf diesem PC und verrät keine Lösung. Sie kann sich irren.", Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap } } };
        if (!test && _nhKi.GetValueOrDefault(d.Id) is { Length: > 0 } kt) ki.Children.Insert(1, new SelectableTextBlock { Name = "nh-ki-antwort", Text = kt, Foreground = Text, FontSize = 14, TextWrapping = TextWrapping.Wrap });
        return TutorKarte(ki, "nh-ki", new Thickness(20, 12));
    }

    // ---------- rechts: Fach und Klasse, Wiederholungsplan, eigene Übungen ----------

    Control TutorProperties(ProgramDocument d)
    {
        var sp = new StackPanel { Spacing = 8 };
        sp.Children.Add(H("Fach und Klasse", 13));
        sp.Children.Add(TutorFachBox(d));
        sp.Children.Add(P(d.Flag("sokratisch") ? "Sokratischer Modus: an – Lösungsweg erst nach einem Versuch." + (_roleChild ? " (Kinderprofil: bleibt an)" : "") : "Sokratischer Modus: aus.", Muted, 11.5));
        TutorPlanAndOwn(d, sp);
        return sp;
    }

    /// <summary>Fach und Klasse wählen – in „Einfach“ (ohne Eigenschaften-Spalte) steht das über dem Lernpfad, sonst in den Eigenschaften.
    /// Gibt es ein Fach in der gewählten Klasse noch nicht, springt die Klasse auf die nächste passende und die Meldung sagt es.</summary>
    Control TutorFachBox(ProgramDocument d)
    {
        var fach = new ComboBox { Name = "nh-fach", ItemsSource = Nachhilfe.Faecher.Select(f => f.Name).ToList(), SelectedIndex = Math.Max(0, Nachhilfe.Faecher.ToList().FindIndex(f => f.Id == Nachhilfe.FachOf(d))), HorizontalAlignment = HorizontalAlignment.Stretch };
        var klasse = new ComboBox { Name = "nh-klasse", ItemsSource = Enumerable.Range(1, 13).Select(k => $"Klasse {k}").ToList(), SelectedIndex = Nachhilfe.KlasseOf(d) - 1, HorizontalAlignment = HorizontalAlignment.Stretch };
        AutomationProperties.SetName(fach, "Fach"); AutomationProperties.SetName(klasse, "Klasse");
        void Apply()
        {
            if (fach.SelectedIndex < 0 || klasse.SelectedIndex < 0) return;
            ProgramRun(TutorKey, () =>
            {
                var f = Nachhilfe.Faecher[fach.SelectedIndex]; var k = klasse.SelectedIndex + 1; if (f.Id == Nachhilfe.FachOf(d) && k == Nachhilfe.KlasseOf(d)) return;
                var passend = f.Id == Nachhilfe.FachOf(d) ? k : Nachhilfe.PassendeKlasse(f.Id, k);
                Nachhilfe.FachWaehlen(d, f.Id, passend); _nhFeedback.Remove(d.Id); _nhKi.Remove(d.Id);
                if (passend != k) _progMsg[TutorKey] = $"{f.Name} gibt es hier noch nicht für Klasse {k}. Eingestellt ist jetzt Klasse {passend}.";
            });
        }
        fach.SelectionChanged += (_, _) => Apply(); klasse.SelectionChanged += (_, _) => Apply();
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*") }; g.Children.Add(fach); g.Children.Add(Pos(klasse, 2)); return g;
    }

    void TutorPlanAndOwn(ProgramDocument d, StackPanel sp)
    {
        sp.Children.Add(H("Wiederholungsplan", 13));
        var plan = Nachhilfe.Wiederholungsplan(d);
        if (plan.Count == 0) sp.Children.Add(P("Nach der ersten Runde (5 Übungen) plant Trendo hier, wann jedes Thema wiederholt wird – wer sicher ist, wiederholt seltener.", Muted, 11.5));
        var pi = 0;
        foreach (var p in plan.Take(8))
            sp.Children.Add(new TextBlock { Name = "nh-plan-" + pi++, Text = $"{(p.Faellig <= DateTime.Today ? "heute" : p.Faellig!.Value.ToString("dd.MM.yyyy"))} · {p.Thema.Titel} · {Nachhilfe.StufeName(p.Stufe)}", Foreground = p.Faellig <= DateTime.Today ? QzWarn : Text, FontSize = 12, TextWrapping = TextWrapping.Wrap });

        sp.Children.Add(H("Eigene Übung", 13));
        sp.Children.Add(TutorFeld(d, "nh-eigen-frage", "eigen-frage", "Frage")); sp.Children.Add(TutorFeld(d, "nh-eigen-antwort", "eigen-antwort", "Antwort (mehrere mit | trennen)"));
        sp.Children.Add(TutorFeld(d, "nh-eigen-erklaerung", "eigen-erklaerung", "Lösungsweg (optional)")); sp.Children.Add(TutorFeld(d, "nh-eigen-hinweis", "eigen-hinweis", "Hinweis ohne Lösung (optional)"));
        sp.Children.Add(TutorKnopf("nh-eigen-anlegen", "Übung anlegen", () =>
        {
            var t = Nachhilfe.AktuellesThema(d) ?? throw new InvalidOperationException("Wähle zuerst ein Thema im Lernpfad.");
            string E(string f) => TutorEntwurf(d, "eigen-" + f);
            Nachhilfe.UebungAnlegen(d, t.Id, E("frage"), E("antwort"), E("erklaerung"), E("hinweis") is { Length: > 0 } h ? [h] : [], "eigen");
            foreach (var f in new[] { "frage", "antwort", "erklaerung", "hinweis" }) Nachhilfe.EntwurfSetzen(d, "eigen-" + f, "");
            _nhFeedback.Remove(d.Id); _nhFokus = d.Id; _progMsg[TutorKey] = "Übung angelegt und geöffnet.";
        }).Also(b => { b.FontSize = 13; b.Padding = new Thickness(12, 6); }));
        var own = Nachhilfe.AktuellesThema(d) is { } th ? Nachhilfe.Eigene(d, th.Id) : [];
        if (own.Count > 0) sp.Children.Add(P(own.Count == 1 ? "1 eigene Übung in diesem Thema." : $"{own.Count} eigene Übungen in diesem Thema.", Muted, 11.5));
    }
}
