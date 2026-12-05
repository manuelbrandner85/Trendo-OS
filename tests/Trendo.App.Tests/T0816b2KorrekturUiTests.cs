using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0816b Korrekturrunde nach der Gegenprüfung: Lesbarkeit gewählter Reiter, eingeklappte KI-Zeile, Startmenü, Titel einmal, Vorschläge.</summary>
public class T0816b2Korrektur_Ui
{
    static void Settle(Window w) { for (var i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } w.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
    static (MainWindow W, string Root) Open() { var (w, _, r) = Ui.Open(); w.Width = 1536; w.Height = 864; Settle(w); return (w, r); }
    static void Studio(MainWindow w, string id) { w.Show(w.PageForStudio(id)!); Settle(w); }

    /// <summary>Sichtbare Fläche hinter einem Element: halbdurchsichtige Schichten werden auf die nächste deckende Fläche gerechnet (unabhängig vom App-Code).</summary>
    internal static Color Flaeche(Control c)
    {
        var layers = new List<Color>();
        foreach (var a in c.GetVisualAncestors().OfType<Control>().Prepend(c))
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, Avalonia.Controls.Presenters.ContentPresenter cp => cp.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is not ISolidColorBrush s) continue;
            var col = s.Color; var alpha = col.A / 255.0 * s.Opacity * a.Opacity;
            if (alpha <= 0.01) continue;
            layers.Add(Color.FromArgb((byte)Math.Round(alpha * 255), col.R, col.G, col.B));
            if (alpha >= 0.99) break;
        }
        layers.Reverse();
        double r = 0, g = 0, bl = 0;
        foreach (var l in layers) { var al = l.A / 255.0; r = r * (1 - al) + l.R * al; g = g * (1 - al) + l.G * al; bl = bl * (1 - al) + l.B * al; }
        return Color.FromRgb((byte)Math.Round(r), (byte)Math.Round(g), (byte)Math.Round(bl));
    }
    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    [AvaloniaFact(DisplayName = "T-0816b2 H1: gewählter Reiter und gewählte Einträge (ruhiges Gold) sind lesbar – Kontrast mindestens 4,5 : 1")]
    public void H1_ruhiges_Gold_lesbar()
    {
        var (w, _) = Open();
        var bad = new List<string>(); var seen = 0;
        foreach (var go in new Action[] { () => Studio(w, "CORE-08"), () => { w.Show("settings"); Settle(w); }, () => { w.Show("downloads"); Settle(w); } })
        {
            go();
            foreach (var b in w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.Background is ISolidColorBrush { Color.A: > 0 } sb && (sb.Color.A < 230 || sb.Opacity < 0.9) && sb.Color.R > sb.Color.B + 60 && sb.Color.G > sb.Color.B + 30))
                foreach (var t in b.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && (t.Text ?? "").Any(char.IsLetter)))
                {
                    if (t.Foreground is not ISolidColorBrush { Color: var f }) continue;
                    seen++;
                    var bg = Flaeche(t); var k = A11y.Contrast(Hex(f), Hex(bg));
                    if (k < 4.5) bad.Add($"{b.Name}: „{t.Text}“ {Hex(f)} auf {Hex(bg)} = {k:0.00} : 1");
                }
        }
        Assert.True(seen > 0, "kein ruhig-goldener Knopf gefunden – Prüfung wirkungslos");
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct()));
    }

    static Border? Leiste(MainWindow w) => w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
    static T Logisch<T>(MainWindow w, string name) where T : Control => w.ActivePageRoot!.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);

    [AvaloniaFact(DisplayName = "T-0816b2 H2: eingeklappte KI-Zeile klappt von selbst auf, sobald der Assistent etwas zeigt oder ein Hinweis erscheint – und bleibt so gemerkt")]
    public void H2_eingeklappt_klappt_bei_Auftrag_auf()
    {
        var (w, _) = Open();
        w.KiBarSetCollapsed("CORE-08", true);
        Studio(w, "CORE-08");
        Assert.Null(Leiste(w));
        Logisch<ContentControl>(w, "assist-host").Content = new TextBlock { Text = "Rückfrage: Welches Format soll das Video haben?" };
        Settle(w);
        Assert.NotNull(Leiste(w));
        Assert.False(w.KiBarCollapsed("CORE-08"), "aufgeklappt, aber nicht gemerkt");
        // zweiter Weg: ein Hinweis unter der Zeile (Detail) erscheint
        w.KiBarSetCollapsed("CORE-08", true);
        Studio(w, "CORE-08");
        Assert.Null(Leiste(w));
        Logisch<TextBlock>(w, "auftrag-detail").IsVisible = true;
        Settle(w);
        Assert.NotNull(Leiste(w));
    }

    [AvaloniaFact(DisplayName = "T-0816b2 H2: läuft bei eingeklappter Zeile etwas, zeigt der Knopf „KI-Zeile“ in der Titelleiste einen Punkt und den Stand")]
    public void H2_Punkt_am_Knopf()
    {
        var (w, _) = Open();
        w.KiBarSetCollapsed("CORE-08", true);
        Studio(w, "CORE-08");
        var id = w.Windows.Active!.Id;
        var dot = w.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().First(e => e.Name == "win-ki-punkt-" + id);
        Assert.False(dot.IsVisible);
        Logisch<TextBlock>(w, "auftrag-status").Text = "Läuft: Schritt 1 von 3";
        Settle(w);
        Assert.True(dot.IsEffectivelyVisible, "kein Punkt am Knopf, obwohl ein Auftrag läuft");
        var btn = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "win-ki-" + id);
        Assert.Contains("Läuft: Schritt 1 von 3", ToolTip.GetTip(btn) as string ?? "");
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N10: Einklappen gilt je Studio – ein anderes Studio behält seine KI-Zeile")]
    public void N10_Zustand_je_Studio()
    {
        var (w, _) = Open();
        Studio(w, "CORE-08");
        StartMenu_Ui.RealClick(w, w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().First(b => b.Name == "auftrag-einklappen" && b.IsEffectivelyVisible));
        Settle(w);
        Assert.True(w.KiBarCollapsed("CORE-08"));
        string? other = null;
        foreach (var s in w.Studios.Select(s => s.Id).Where(i => i != "CORE-08"))
        {
            if (w.PageForStudio(s) is not { } pg || pg is "3d" or "dateien" or "studios") continue;
            w.Show(pg); Settle(w);
            if (Leiste(w) is not null) { other = s; break; }
        }
        Assert.True(other is not null, "kein weiteres Studio mit KI-Zeile gefunden");
        Assert.False(w.KiBarCollapsed(other!));
        Studio(w, "CORE-08");
        Assert.Null(Leiste(w));
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N8/N10: Mac und GNOME – eigene Knopfhöhen bleiben; Einklappen lässt nur Titel und Fensterknöpfe stehen, Ausklappen bringt Feld und „Los“ zurück")]
    public void N10_Mac_und_GNOME_einklappen()
    {
        var (w, _) = Open();
        MainWindow cur = w;
        try
        {
            foreach (var style in new[] { "mac", "linux" })
            {
                cur.Show("settings"); Settle(cur); cur.Find<Button>("style-" + style).Press(); Settle(cur);
                cur = cur.ReopenedAs ?? cur; cur.Width = 1536; cur.Height = 864; Settle(cur);
                Assert.Equal(style, MainWindow.StyleNow);
                Studio(cur, "CORE-08");
                // N8: Original-Höhen des Stils bleiben (keine erzwungene Trendo-Höhe), der Rahmen einer Zeile ist trotzdem einheitlich
                Assert.True(double.IsNaN(Logisch<Button>(cur, "media-batch-open").Height), style + ": Trendo-Knopfhöhe erzwungen");
                Assert.True(Logisch<Button>(cur, "media-batch-pick").BorderThickness.Top > 0, style + ": „Dateien wählen …“ ohne Rahmen neben gerahmten Knöpfen");
                var head = cur.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
                Assert.Contains(head.GetVisualDescendants().OfType<TextBox>(), t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
                StartMenu_Ui.RealClick(cur, head.GetVisualDescendants().OfType<Button>().First(b => b.Name == "auftrag-einklappen" && b.IsEffectivelyVisible));
                Settle(cur);
                head = cur.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible); // bleibt die Titelleiste
                Assert.DoesNotContain(head.GetVisualDescendants().OfType<TextBox>(), t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
                Assert.DoesNotContain(head.GetVisualDescendants().OfType<Button>(), b => b.Name == "auftrag-pruefen" && b.IsEffectivelyVisible);
                Assert.True(cur.KiBarCollapsed("CORE-08"), style + ": nicht gemerkt");
                StartMenu_Ui.RealClick(cur, head.GetVisualDescendants().OfType<Button>().First(b => b.Name == "auftrag-einklappen" && b.IsEffectivelyVisible));
                Settle(cur);
                head = cur.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
                Assert.Contains(head.GetVisualDescendants().OfType<TextBox>(), t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
                Assert.Contains(head.GetVisualDescendants().OfType<Button>(), b => b.Name == "auftrag-pruefen" && b.IsEffectivelyVisible);
            }
        }
        finally
        {
            try { cur.Show("settings"); Settle(cur); cur.Find<Button>("style-trendo").Press(); Settle(cur); (cur.ReopenedAs ?? cur).Close(); } catch (InvalidOperationException) { }
        }
    }

    [AvaloniaFact(DisplayName = "T-0816b2 M1: Startmenü ist voll deckend (Alpha 255, keine Deckkraft unter 1) – im dunklen und im hellen Thema")]
    public void M1_Startmenue_deckend()
    {
        var (w, _) = Open();
        MainWindow cur = w;
        try
        {
            foreach (var theme in new[] { "dunkel", "hell" })
            {
                if (theme == "hell") { cur.Show("settings"); Settle(cur); cur.Find<Button>("theme-hell").Press(); Settle(cur); cur = cur.ReopenedAs ?? cur; Settle(cur); }
                cur.Show("start"); Settle(cur);
                cur.ToggleStartMenu(); Settle(cur);
                var menu = cur.GetVisualDescendants().OfType<Border>().First(b => b.Name == "start-menu" && b.IsEffectivelyVisible);
                var bg = Assert.IsAssignableFrom<ISolidColorBrush>(menu.Background);
                Assert.True(bg.Color.A == 255 && bg.Opacity >= 0.999 && menu.Opacity >= 0.999, $"{theme}: Startmenü {bg.Color} Deckkraft {bg.Opacity} – scheint durch");
                cur.ToggleStartMenu(); Settle(cur);
            }
        }
        finally
        {
            try { cur.Show("settings"); Settle(cur); cur.Find<Button>("theme-dunkel").Press(); Settle(cur); (cur.ReopenedAs ?? cur).Close(); } catch (InvalidOperationException) { }
        }
    }

    [AvaloniaFact(DisplayName = "T-0816b2 M3/N4/N10: Hover-Knöpfe im Startmenü – unsichtbar nicht antippbar und ohne Platzbedarf, beim Überfahren da, beim Verlassen wieder weg")]
    public void M3_Hover_Knoepfe()
    {
        var (w, _) = Open();
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        var toggle = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-pintoggle-CORE-05");
        var row = toggle.GetVisualAncestors().OfType<Control>().First(a => a.Name?.StartsWith("sm-row-") == true);
        var item = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-az-CORE-05");
        row.BringIntoView(); Settle(w);
        Assert.Equal(0, toggle.Opacity);
        Assert.False(toggle.IsHitTestVisible, "unsichtbarer Knopf ist antippbar (Touch)");
        Assert.True(item.Bounds.Width >= row.Bounds.Width - 1, $"Name hat nur {item.Bounds.Width:0} von {row.Bounds.Width:0} px – unsichtbare Knöpfe kosten Breite");
        var p = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), w)!.Value;
        w.MouseMove(p); Settle(w);
        Assert.Equal(1, toggle.Opacity);
        Assert.True(toggle.IsHitTestVisible);
        w.MouseMove(new Point(2, 2)); Settle(w);
        Assert.Equal(0, toggle.Opacity);
        Assert.False(toggle.IsHitTestVisible);
        // Tastatur: Fokus auf der Zeile zeigt die Knöpfe ebenfalls
        item.Focus(NavigationMethod.Tab); Settle(w);
        Assert.Equal(1, toggle.Opacity);
    }

    [AvaloniaFact(DisplayName = "T-0816b2 M3: Nach „An Start anheften“ über das Kontextmenü bleibt der Tastaturfokus auf demselben Eintrag")]
    public void M3_Fokus_bleibt_nach_Anheften()
    {
        var (w, _) = Open();
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        var item = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-az-CORE-05");
        item.BringIntoView(); item.Focus(NavigationMethod.Tab); Settle(w);
        var pin = item.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == "sm-ctx-pin-CORE-05");
        pin.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(MenuItem.ClickEvent));
        Settle(w);
        Assert.NotNull(w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "sm-pin-CORE-05")); // wirklich angeheftet (Liste neu gebaut)
        Assert.Equal("sm-az-CORE-05", (w.FocusManager?.GetFocusedElement() as Control)?.Name);
    }

    [AvaloniaFact(DisplayName = "T-0816b2 M5/N10: Vorschläge unter dem KI-Feld – Pfeil runter wählt, Pfeil hoch und Esc führen zurück ins Feld, Fensterwechsel schließt die Liste")]
    public void M5_Vorschlaege_Tastatur_und_Fensterwechsel()
    {
        var (w, _) = Open();
        Studio(w, "CORE-08");
        var box = w.ActivePageRoot!.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
        var pop = w.ActivePageRoot!.GetLogicalDescendants().OfType<Avalonia.Controls.Primitives.Popup>().First(p => p.Name == "auftrag-chips-popup");
        box.Focus(NavigationMethod.Tab); Settle(w);
        if (!pop.IsOpen) Assert.Skip("dieses Studio bietet keine Vorschläge – Voraussetzung fehlt");
        void Key1(Key k, PhysicalKey ph) { w.KeyPress(k, RawInputModifiers.None, ph, null); w.KeyRelease(k, RawInputModifiers.None, ph, null); Settle(w); }
        Key1(Key.Down, PhysicalKey.ArrowDown);
        var focused = w.FocusManager?.GetFocusedElement() as Control;
        Assert.True(focused is Button && focused.GetVisualAncestors().OfType<Control>().Any(a => ReferenceEquals(a, pop.Child)) || focused?.GetLogicalAncestors().Any(a => ReferenceEquals(a, pop.Child)) == true, "Pfeil runter wählt keinen Vorschlag: " + focused?.GetType().Name);
        Key1(Key.Up, PhysicalKey.ArrowUp);
        Assert.Same(box, w.FocusManager?.GetFocusedElement());
        Assert.True(pop.IsOpen, "Pfeil hoch soll die Liste offen lassen");
        Key1(Key.Down, PhysicalKey.ArrowDown);
        Key1(Key.Escape, PhysicalKey.Escape);
        Assert.Same(box, w.FocusManager?.GetFocusedElement());
        Assert.False(pop.IsOpen, "Esc schließt die Liste nicht");
        // Feld verlassen und wieder betreten öffnet die Liste erneut (Vorschläge stehen nur bei leerem Feld), dann in ein anderes Fenster wechseln
        w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().First(b => b.Name == "ki-menu" && b.IsEffectivelyVisible).Focus(NavigationMethod.Tab); Settle(w);
        Assert.False(pop.IsOpen);
        box.Focus(NavigationMethod.Tab); Settle(w);
        Assert.True(pop.IsOpen, "Liste nach erneutem Betreten des Felds nicht wieder offen");
        w.Show("settings"); Settle(w);
        Assert.False(pop.IsOpen, "Vorschläge bleiben nach dem Fensterwechsel offen stehen");
    }

    [AvaloniaFact(DisplayName = "T-0816b2 M2: KI-Feld wächst beim Schreiben bis drei Zeilen und kehrt danach auf eine Zeile zurück; Platzhalter nur an Wortgrenzen gekürzt")]
    public void M2_KI_Feld_waechst()
    {
        var (w, _) = Open();
        Studio(w, "CORE-08");
        var box = w.ActivePageRoot!.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
        var h0 = box.Bounds.Height;
        Assert.InRange(h0, 27, 33);
        box.Focus(NavigationMethod.Tab); Settle(w);
        box.Text = "Erste Zeile\nZweite Zeile\nDritte Zeile"; Settle(w);
        Assert.True(box.Bounds.Height > h0 + 20, $"Feld wächst nicht ({box.Bounds.Height:0} px)");
        Assert.True(box.Bounds.Height <= 3 * 32 - 24 + 1, $"Feld wächst über drei Zeilen ({box.Bounds.Height:0} px)");
        box.Text = ""; w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().First(b => b.Name == "ki-menu" && b.IsEffectivelyVisible).Focus(NavigationMethod.Tab); Settle(w);
        Assert.InRange(box.Bounds.Height, 27, 33);
        var ph = box.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "PART_Placeholder");
        if (ph is not null) Assert.Equal(TextTrimming.WordEllipsis, ph.TextTrimming);
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N1/N2: Clipliste – „Aneinanderhängen“ ganz lesbar; Medien-Stapelzeile mit einheitlichem Rahmen; „Los“ und „KI ▾“ gleich breit und hoch")]
    public void N1_N2_Knopfzeilen_einheitlich()
    {
        var (w, _) = Open();
        Studio(w, "CORE-08");
        var root = w.ActivePageRoot!;
        var concat = root.GetVisualDescendants().OfType<Button>().First(b => b.Name == "media-concat" && b.IsEffectivelyVisible);
        var text = concat.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "Aneinanderhängen");
        var probe = new TextBlock { Text = text.Text, FontSize = text.FontSize, FontWeight = text.FontWeight, FontFamily = text.FontFamily }; probe.Measure(Size.Infinity);
        Assert.True(text.Bounds.Width + 0.5 >= probe.DesiredSize.Width, $"„Aneinanderhängen“ abgeschnitten: {text.Bounds.Width:0} von {probe.DesiredSize.Width:0} px");
        var batch = new[] { "media-batch-pick", "media-batch-outpick", "media-batch-open" }.Select(n => root.GetVisualDescendants().OfType<Button>().First(b => b.Name == n && b.IsEffectivelyVisible)).ToList();
        foreach (var b in batch) Assert.True(b.BorderThickness.Top > 0 && b.BorderBrush is ISolidColorBrush { Color.A: > 0 }, b.Name + " ohne Rahmen – Zeile uneinheitlich");
        Assert.Single(batch.Select(b => Math.Round(b.Bounds.Height)).Distinct());
        var los = root.GetVisualDescendants().OfType<Button>().First(b => b.Name == "auftrag-pruefen" && b.IsEffectivelyVisible);
        var ki = root.GetVisualDescendants().OfType<Button>().First(b => b.Name == "ki-menu" && b.IsEffectivelyVisible);
        Assert.Equal(Math.Round(los.Bounds.Height), Math.Round(ki.Bounds.Height));
        Assert.Equal(Math.Round(los.Bounds.Width), Math.Round(ki.Bounds.Width));
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N2: 3D-Ansicht – Moduswahl („Objekt“, „Bearbeiten“) und Anfasser-Leiste überdecken sich nicht")]
    public void N2_3D_Leisten_ueberlappen_nicht()
    {
        var (w, _) = Open();
        foreach (var width in new[] { 1536.0, 1100.0 })
        {
            w.Width = width; Settle(w);
            w.Show("3d"); Settle(w);
            var mode = w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Where(b => b.Name is "3d-mode-object" or "3d-mode-edit" && b.IsEffectivelyVisible).ToList();
            var giz = w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("3d-gizmo-", StringComparison.Ordinal) == true && b.IsEffectivelyVisible).ToList();
            if (mode.Count == 0 || giz.Count == 0) Assert.Skip("3D-Ansicht ohne Moduswahl in diesem Lauf");
            Rect R(Control c) => new(c.TranslatePoint(default, w)!.Value, c.TranslatePoint(new Point(c.Bounds.Width, c.Bounds.Height), w)!.Value); // beide Ecken umrechnen (die Ansicht kann skaliert sein)
            foreach (var m in mode) foreach (var g in giz)
                Assert.False(R(m).Intersects(R(g)), $"{width}: {m.Name} {R(m)} überdeckt {g.Name} {R(g)}");
            Assert.False(R(mode[0]).Intersects(R(mode[1])), $"Objekt {R(mode[0])} und Bearbeiten {R(mode[1])} überdecken sich; Breite {mode[0].Width}/{mode[0].MinWidth}/{mode[0].Margin} Eltern {mode[0].GetVisualParent()?.GetType().Name}");
        }
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N3: Kopfzeile nur mit „Mehr“/„?“ entfällt – beide stehen rechts in der KI-Zeile (Einstellungen, Downloads)")]
    public void N3_fast_leere_Kopfzeile_entfaellt()
    {
        var (w, _) = Open();
        foreach (var page in new[] { "settings", "downloads" })
        {
            w.Show(page); Settle(w);
            var help = w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "btn-help" && b.IsEffectivelyVisible);
            Assert.True(help is not null, page + ": „?“ fehlt");
            var bar = help!.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Name == "auftrag-leiste");
            if (Leiste(w) is null) Assert.Skip(page + ": ohne KI-Zeile in diesem Lauf");
            Assert.True(bar is not null, page + ": „?“ steht in einer eigenen Kopfzeile statt in der KI-Zeile");
        }
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N5: ohne eingetragenen Namen zeigt der Avatar das Konto-Symbol, nie ein erfundenes „T“")]
    public void N5_Avatar_ohne_Namen()
    {
        var (w, _) = Open();
        w.Show("start"); Settle(w);
        var user = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "btn-user");
        Assert.DoesNotContain(user.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "T");
        Assert.Contains(user.GetVisualDescendants().OfType<Control>(), c => c.Name == "user-initial-symbol");
    }

    [AvaloniaFact(DisplayName = "T-0816b2 N4: Startmenü – Überschrift der Liste und Bereichsauswahl heißen nicht beide „Alle“; „Angeheftet“ ohne große Lücke zu den Kacheln")]
    public void N4_Startmenue_Ueberschriften()
    {
        var (w, _) = Open();
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        var menu = w.GetVisualDescendants().OfType<Border>().First(b => b.Name == "start-menu" && b.IsEffectivelyVisible);
        Assert.DoesNotContain(menu.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Alle" && t.GetVisualAncestors().OfType<ComboBox>().Any() == false);
        w.ToggleStartMenu(); Settle(w);
        w.PinStudio("CORE-05"); w.ToggleStartMenu(); Settle(w);
        var head = menu.GetVisualDescendants().OfType<TextBlock>().First(t => t.Text == "Angeheftet" && t.IsEffectivelyVisible);
        var tile = menu.GetVisualDescendants().OfType<Control>().First(c => c.Name == "sm-pin-CORE-05" && c.IsEffectivelyVisible);
        var icon = tile.GetVisualDescendants().OfType<Border>().First(b => b.IsEffectivelyVisible && b.Width > 0);
        var gap = icon.TranslatePoint(default, w)!.Value.Y - head.TranslatePoint(new Point(0, head.Bounds.Height), w)!.Value.Y;
        Assert.True(gap <= 18, $"Lücke zwischen „Angeheftet“ und den Kacheln {gap:0} px (Ziel 16 aus dem Raster, plus Zeilenhöhe der Überschrift; vorher 25)");
    }
}
