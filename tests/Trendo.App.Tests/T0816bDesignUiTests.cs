using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0816b (Design-Etappe B, freigegeben 04.12.2026): D5 Schriftstufen, D8 4/8-Raster, D6 schlanker Fensterkopf, D7 ruhigeres Startmenü.
/// Die Prüfungen arbeiten nur über Namen, Größen und den echten Eingabeweg – sie laufen auch gegen den Stand vor der Etappe (dort rot).</summary>
public class T0816bDesign_Ui
{
    static readonly double[] Stufen = [12, 13, 15, 18, 24, 32];
    static readonly double[] KnopfHoehen = [28, 32, 40];

    static void Settle(Window w) { for (var i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } w.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }

    static void ShowStudio(MainWindow w, string studio)
    {
        var page = w.PageForStudio(studio) ?? throw new InvalidOperationException("keine Seite für " + studio);
        w.Show(page); Settle(w);
    }

    /// <summary>Text mit Buchstaben (keine reinen Zeichen wie „✓“, „›“ oder Symbolschrift).</summary>
    static bool Wort(string? t) => t is { Length: > 0 } && t.Count(char.IsLetter) >= 2;

    /// <summary>Liegt das Element in Leiste, Dock, Titelleiste oder einer Zähler-Plakette (dort ist die Leistenstufe 11 erlaubt)?</summary>
    static bool InLeiste(Control c) => c.GetVisualAncestors().OfType<Control>().Prepend(c).Any(a => a.Name is { } n &&
        (n.StartsWith("dock", StringComparison.Ordinal) || n.StartsWith("task", StringComparison.Ordinal) || n.StartsWith("tb-", StringComparison.Ordinal) || n.StartsWith("win-title", StringComparison.Ordinal) || n.StartsWith("os-bar", StringComparison.Ordinal) || n.Contains("badge", StringComparison.Ordinal) || n.Contains("leiste", StringComparison.Ordinal) && !n.StartsWith("auftrag", StringComparison.Ordinal)));

    static double Breite(string text, double size, TextBlock like) { var p = new TextBlock { Text = text, FontSize = size, FontWeight = like.FontWeight, FontFamily = like.FontFamily }; p.Measure(Size.Infinity); return p.DesiredSize.Width; }

    static List<string> Schriftfehler(MainWindow w, string wo, Control root)
    {
        var bad = new List<string>();
        foreach (var t in root.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && Wort(t.Text) && t.Bounds.Width > 0))
        {
            var s = Math.Round(t.FontSize, 2);
            if (Stufen.Contains(s)) continue;
            if (s == 11 && InLeiste(t)) continue;
            // T-0816b2 (N6): einzige Ausnahme – ein einzelnes Wort unter einem Leistensymbol, das mit 11 px nicht unter das Symbol passt, steht mit 10 px statt abgeschnitten
            if (s == MainWindow.UeberlangesWort && InLeiste(t) && !(t.Text ?? "").Contains(' ') && Breite(t.Text!, 11, t) > MainWindow.DockItemWidth - 2) continue;
            bad.Add($"{wo}: „{t.Text}“ {s} px ({t.GetVisualAncestors().OfType<Control>().FirstOrDefault(a => a.Name is { Length: > 0 })?.Name})");
        }
        return bad;
    }

    [AvaloniaFact(DisplayName = "T-0816b D5: Hülle, Startmenü und Einstellungen nutzen nur die sechs Schriftstufen (12/13/15/18/24/32), 11 nur in Leiste und Dock")]
    public void D5_Schriftstufen_in_der_Huelle()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        var bad = new List<string>();
        w.Show("start"); Settle(w);
        bad.AddRange(Schriftfehler(w, "Startseite", w));
        w.ToggleStartMenu(); Settle(w);
        Assert.True(w.StartMenuOpen);
        bad.AddRange(Schriftfehler(w, "Startmenü", w.Find<Border>("start-menu")));
        w.ToggleStartMenu(); Settle(w);
        w.Show("settings"); Settle(w);
        bad.AddRange(Schriftfehler(w, "Einstellungen", w.ActivePageRoot!));
        Assert.True(bad.Count == 0, bad.Count + " Texte außerhalb der Skala:" + Environment.NewLine + string.Join(Environment.NewLine, bad.Distinct().Take(40)));
    }

    /// <summary>Reiner Textknopf einer Werkzeugzeile – unabhängig vom App-Code nachgebaut.</summary>
    static bool TextKnopf(Button b)
    {
        if (!b.IsEffectivelyVisible || b.Bounds.Height <= 0 || b.Bounds.Height > 44) return false;
        if (Math.Abs(b.Bounds.Width - b.Bounds.Height) < 1) return false;
        if (b.Name is { } n && (n.StartsWith("win-") || n.StartsWith("dock") || n.StartsWith("task") || n.StartsWith("sm-"))) return false;
        return b.Content switch
        {
            string s => Wort(s),
            TextBlock t => Wort(t.Text) && t.TextWrapping == Avalonia.Media.TextWrapping.NoWrap,
            StackPanel { Orientation: Orientation.Horizontal } sp => sp.Children.OfType<TextBlock>().Any(t => Wort(t.Text) && t.TextWrapping == Avalonia.Media.TextWrapping.NoWrap) && !sp.GetLogicalDescendants().Any(d => d is Image),
            _ => false,
        };
    }

    static List<string> Zeilenfehler(string wo, Control root, out int zeilen)
    {
        var bad = new List<string>(); zeilen = 0;
        foreach (var p in root.GetVisualDescendants().OfType<Panel>().Where(p => p.IsEffectivelyVisible && p is StackPanel { Orientation: Orientation.Horizontal } or WrapPanel { Orientation: Orientation.Horizontal }))
        {
            var btns = p.Children.OfType<Button>().Where(TextKnopf).ToList();
            // Auswahllisten und einzeilige Felder derselben Zeile zählen mit (Beleg 27: „Herunterladen“ neben „3 gleichzeitig“)
            var felder = p.Children.OfType<Control>().Where(c => c.IsEffectivelyVisible && c.Bounds.Height is > 0 and <= 44 && (c is ComboBox || c is TextBox { AcceptsReturn: false, TextWrapping: Avalonia.Media.TextWrapping.NoWrap })).ToList();
            if (btns.Count == 0 || btns.Count + felder.Count < 2) continue;
            zeilen++;
            var alle = btns.Cast<Control>().Concat(felder).ToList();
            var hs = alle.Select(b => Math.Round(b.Bounds.Height)).Distinct().ToList();
            if (hs.Count > 1 || !KnopfHoehen.Contains(hs[0]))
                bad.Add($"{wo}: Zeile {string.Join(" | ", alle.Select(b => $"{(b is Button bb ? Ui0(bb) : b.Name ?? b.GetType().Name)}={Math.Round(b.Bounds.Height)}"))}");
        }
        return bad;
    }
    static string Ui0(Button b) => b.Content is string s ? s : b.Name ?? b.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault()?.Text ?? "?";

    [AvaloniaFact(DisplayName = "T-0816b D8: In jeder Knopfzeile (Medien, Downloads, Einstellungen) haben alle Textknöpfe (und Auswahllisten daneben) dieselbe Höhe aus 28/32/40")]
    public void D8_eine_Knopfhoehe_je_Zeile()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        var bad = new List<string>(); var rows = 0;
        ShowStudio(w, "CORE-08");
        bad.AddRange(Zeilenfehler("Medien", w.ActivePageRoot!, out var z1)); rows += z1;
        foreach (var page in new[] { "downloads", "settings" })
        {
            w.Show(page); Settle(w);
            bad.AddRange(Zeilenfehler(page, w.ActivePageRoot!, out var z)); rows += z;
        }
        Assert.True(rows >= 4, "zu wenige Knopfzeilen gefunden – Prüfung wäre wirkungslos: " + rows);
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Take(30)));
    }

    [AvaloniaFact(DisplayName = "T-0816b D6: Der Seitenname steht nur einmal (Titelleiste des aktiven Fensters) – nicht noch einmal im Inhalt (Medien, Einstellungen, Briefe, 3D)")]
    public void D6_Titel_nur_einmal()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        var bad = new List<string>();
        // T-0816b2 (M4): Titel aus dem aktiven Fenster lesen (vorher konnte die erste Titelleiste eines anderen Fensters getroffen werden); dazu Briefe und 3D mit eigenem Kopf
        foreach (var go in new Action[] { () => ShowStudio(w, "CORE-08"), () => { w.Show("settings"); Settle(w); }, () => { w.Show("brief"); Settle(w); }, () => { w.Show("3d"); Settle(w); } })
        {
            go();
            var id = w.Windows.Active!.Id;
            var title = w.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "win-titletext-" + id).Text!;
            Assert.False(string.IsNullOrWhiteSpace(title), "aktives Fenster ohne Titel");
            var inBody = w.ActivePageRoot!.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && string.Equals(t.Text, title, StringComparison.CurrentCultureIgnoreCase)).ToList();
            if (inBody.Count > 0) bad.Add($"„{title}“ steht {inBody.Count}× zusätzlich im Inhalt ({string.Join(", ", inBody.Select(t => t.Name ?? t.FontSize.ToString()))})");
        }
        Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad));
    }

    [AvaloniaFact(DisplayName = "T-0816b D6: KI-Zeile ist einzeilig und höchstens 36 px hoch; ihre Knöpfe (Los, KI-Menü) bleiben")]
    public void D6_KI_Zeile_kompakt()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        ShowStudio(w, "CORE-08");
        var bar = w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
        Assert.True(bar.Bounds.Height <= 36.5, $"KI-Zeile {bar.Bounds.Height:0} px hoch (Ziel höchstens 36)");
        Assert.Contains(bar.GetVisualDescendants().OfType<Button>(), b => b.Name == "auftrag-pruefen" && b.IsEffectivelyVisible);
        Assert.Contains(bar.GetVisualDescendants().OfType<Control>(), b => b.Name == "ki-menu" && b.IsEffectivelyVisible);
        Assert.Contains(bar.GetVisualDescendants().OfType<TextBox>(), b => b.IsEffectivelyVisible);
    }

    [AvaloniaFact(DisplayName = "T-0816b D6: KI-Zeile einklappen gibt Platz frei, bleibt nach Neustart eingeklappt und kommt über die Titelleiste vollständig zurück")]
    public void D6_KI_Zeile_einklappbar_und_gemerkt()
    {
        var (w, l, root) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        ShowStudio(w, "CORE-08");
        var fold = w.ActivePageRoot!.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "auftrag-einklappen" && b.IsEffectivelyVisible);
        Assert.NotNull(fold);
        var before = w.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible).Bounds.Height;
        StartMenu_Ui.RealClick(w, fold!);
        Settle(w);
        Assert.DoesNotContain(w.ActivePageRoot!.GetVisualDescendants().OfType<Border>(), b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
        var show = w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name?.StartsWith("win-ki-") == true && b.IsEffectivelyVisible);
        Assert.NotNull(show);
        Assert.False(string.IsNullOrEmpty(Avalonia.Automation.AutomationProperties.GetName(show!)), "Knopf „KI-Zeile“ ohne Namen für Bildschirmleser");
        Assert.True(before > 0);
        // gemerkt: in den Einstellungen gespeichert und nach einem Neustart wieder eingeklappt
        using (var doc = JsonDocument.Parse(File.ReadAllText(UserSettings.PathIn(root))))
            Assert.Contains(doc.RootElement.GetProperty("KiZeileEingeklappt").EnumerateArray(), e => e.GetString() == "CORE-08");
        w.Close();
        var w2 = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), l, offline: false), new AppOptions(root, null, 0, false, Isolated: true), new Probe("browser")) { Width = 1536, Height = 864 };
        w2.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Erweitert);
        w2.Show(); Dispatcher.UIThread.RunJobs();
        ShowStudio(w2, "CORE-08");
        Assert.DoesNotContain(w2.ActivePageRoot!.GetVisualDescendants().OfType<Border>(), b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
        var show2 = w2.GetVisualDescendants().OfType<Button>().First(b => b.Name?.StartsWith("win-ki-") == true && b.IsEffectivelyVisible);
        StartMenu_Ui.RealClick(w2, show2);
        Settle(w2);
        var bar = w2.ActivePageRoot!.GetVisualDescendants().OfType<Border>().First(b => b.Name == "auftrag-leiste" && b.IsEffectivelyVisible);
        Assert.Contains(bar.GetVisualDescendants().OfType<Button>(), b => b.Name == "auftrag-pruefen" && b.IsEffectivelyVisible);
        Assert.Contains(bar.GetVisualDescendants().OfType<Control>(), b => b.Name == "ki-menu" && b.IsEffectivelyVisible);
        Assert.DoesNotContain(w2.GetVisualDescendants().OfType<Button>(), b => b.Name?.StartsWith("win-ki-") == true && b.IsEffectivelyVisible);
        w2.Close();
    }

    /// <summary>Stand vor T-0816b (aee6d038c, gleicher Lauf): Reiter des Medien-Studios 288 px unter der Titelleiste (Testfenster 1536 × 864, Stufe Erweitert, mit Erst-Hinweis).</summary>
    const double VorherReiterAbstand = 288;

    [AvaloniaFact(DisplayName = "T-0816b D6: Der Inhalt eines Studio-Fensters beginnt mindestens 60 px höher als vorher (Kopf ohne Karte, KI-Zeile einzeilig)")]
    public void D6_mehr_Platz_fuer_Inhalt()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        ShowStudio(w, "CORE-08");
        var body = w.ActivePageRoot!;
        // erste Arbeitsfläche unter dem Kopf: die Unterreiter des Studios (Videoschnitt, Bildbearbeitung …)
        var tab = body.GetVisualDescendants().OfType<Button>().First(b => b.Name?.Contains("-tab-") == true && b.IsEffectivelyVisible);
        var bar = w.GetVisualDescendants().OfType<Border>().First(b => b.Name?.StartsWith("win-title-") == true && b.IsEffectivelyVisible);
        // Abstand von der Oberkante der Titelleiste bis zu den Reitern – unabhängig davon, wo das Fenster steht
        var y = tab.TranslatePoint(new Point(0, 0), w)!.Value.Y - bar.TranslatePoint(new Point(0, 0), w)!.Value.Y;
        TestContext.Current.TestOutputHelper?.WriteLine($"Messung D6: Reiter {y:0} px unter der Titelleiste (vorher {VorherReiterAbstand}), gewonnen {VorherReiterAbstand - y:0} px");
        Assert.True(y <= VorherReiterAbstand - 60, $"Reiter beginnen {y:0} px unter der Titelleiste (vorher {VorherReiterAbstand})");
    }

    [AvaloniaFact(DisplayName = "T-0816b D7: Startmenü höchstens 760 px breit und vollständig über der Leiste")]
    public void D7_Breite_und_Lage()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        var sm = w.Find<Border>("start-menu");
        Assert.True(sm.Bounds.Width is >= 600 and <= 761, $"Breite {sm.Bounds.Width:0}");
        var bottom = sm.TranslatePoint(new Point(0, sm.Bounds.Height), w)!.Value.Y;
        var dock = w.GetVisualDescendants().OfType<Control>().First(c => c.Name == "dock-bar" && c.IsEffectivelyVisible);
        var dockTop = dock.TranslatePoint(new Point(0, 0), w)!.Value.Y;
        Assert.True(bottom <= dockTop + 0.5, $"Unterkante {bottom:0} reicht über die Leiste ({dockTop:0})");
    }

    [AvaloniaFact(DisplayName = "T-0816b D7: „Anheften“ und „Auf den Desktop“ erscheinen erst beim Überfahren – und stehen im Kontextmenü (Umschalt+F10)")]
    public void D7_Aktionen_beim_Ueberfahren_und_im_Kontextmenue()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        var toggle = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-pintoggle-CORE-05");
        var desk = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-desk-CORE-05");
        Assert.Equal(0, toggle.Opacity);
        Assert.Equal(0, desk.Opacity);
        Assert.False(toggle.IsTabStop); // nicht drei Tabstopps je Zeile – die Tastatur nimmt das Kontextmenü
        var row = toggle.GetVisualAncestors().OfType<Control>().First(a => a.Name?.StartsWith("sm-row-") == true);
        row.BringIntoView(); Settle(w);
        var p = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), w)!.Value;
        w.MouseMove(p); Settle(w);
        Assert.Equal(1, toggle.Opacity);
        Assert.Equal(1, desk.Opacity);
        // Tastatur: Eintrag fokussieren, Umschalt+F10 öffnet das Kontextmenü mit Anheften und Desktop
        var item = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-az-CORE-05");
        Assert.NotNull(item.ContextMenu);
        var names = item.ContextMenu!.Items.OfType<MenuItem>().Select(m => m.Name).ToList();
        Assert.Contains("sm-ctx-pin-CORE-05", names);
        Assert.Contains("sm-ctx-desk-CORE-05", names);
        item.Focus(); Settle(w);
        w.Key(PhysicalKey.F10, RawInputModifiers.Shift); Settle(w);
        Assert.True(item.ContextMenu.IsOpen, "Umschalt+F10 öffnet kein Kontextmenü");
        item.ContextMenu.Close();
    }

    [AvaloniaFact(DisplayName = "T-0816b D7: „Angeheftet“ steht als Raster oben, darunter „Alle“; Profil heißt in jedem Stil gleich und ohne Personennamen")]
    public void D7_Raster_oben_und_einheitlicher_Profilname()
    {
        var (w, _, _) = Ui.Open();
        w.Width = 1536; w.Height = 864;
        w.Show("start"); Settle(w);
        w.ToggleStartMenu(); Settle(w);
        // zwei Studios über den Knopf der Liste anheften (bleibt der Weg der Maus; die Tastatur nimmt das Kontextmenü)
        foreach (var id in new[] { "CORE-05", "CORE-08" })
            if (w.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "sm-pin-" + id) is null) { w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-pintoggle-" + id).Press(); Settle(w); }
        var pins = w.GetVisualDescendants().OfType<Control>().First(c => c.Name == "sm-pins" && c.IsEffectivelyVisible);
        var first = w.GetVisualDescendants().OfType<Button>().First(b => b.Name == "sm-az-CORE-05");
        Assert.True(pins.TranslatePoint(default, w)!.Value.Y < first.TranslatePoint(default, w)!.Value.Y, "„Angeheftet“ steht nicht über der Liste");
        var tiles = pins.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("sm-pin-") == true && b.IsEffectivelyVisible).ToList();
        Assert.True(tiles.Count >= 2);
        Assert.True(tiles.Select(t => Math.Round(t.TranslatePoint(default, w)!.Value.Y)).Distinct().Count() < tiles.Count, "Angeheftete stehen nicht als Raster nebeneinander");
        var trendoName = w.Find<TextBlock>("sm-profile-name").Text;
        Assert.Equal("Mein Profil", trendoName);
        w.ToggleStartMenu(); Settle(w);
        MainWindow? ws = null;
        try
        {
            w.Show("settings"); Settle(w); w.Find<Button>("style-windows").Press(); Settle(w);
            ws = w.ReopenedAs ?? w; Settle(ws);
            Assert.Equal("windows", MainWindow.StyleNow);
            ws.Find<Button>("os-toggle-start").Press(); Settle(ws);
            Assert.Equal(trendoName, ws.GetVisualDescendants().OfType<TextBlock>().First(t => t.Name == "os-profile-name").Text);
        }
        finally
        {
            // Stil zurück auf Trendo (der Stil gilt prozessweit für die anderen Tests)
            try { var back = ws ?? w; back.Show("settings"); Settle(back); back.Find<Button>("style-trendo").Press(); Settle(back); (back.ReopenedAs ?? back).Close(); } catch (InvalidOperationException) { }
        }
    }
}
