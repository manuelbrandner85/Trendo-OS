using Avalonia.Controls;
using Shape = Avalonia.Controls.Shapes.Path;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Sys;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0816 (Design-Etappe A, D2 + D13): Schrift auf Gold lesbar, Startseite ruhiger, Profil nur noch oben.</summary>
public class T0816Design_Ui
{
    /// <summary>Nächste deckende einfarbige Fläche hinter dem Element – unabhängig von CalmLook nachgebaut, damit der Test die Hilfe wirklich prüft.</summary>
    static Color? Behind(Control c)
    {
        foreach (var a in c.GetVisualAncestors().OfType<Control>().Take(8))
        {
            IBrush? b = a switch { Border x => x.Background, Panel p => p.Background, Avalonia.Controls.Primitives.TemplatedControl t => t.Background, _ => null };
            if (b is ISolidColorBrush { Color.A: > 0 } s) return s.Color;
            if (b is not null and not ISolidColorBrush) return null;
        }
        return null;
    }

    static bool Gold(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        if (c.A < 230 || max < 0.45 || max - min < 0.3 * max || max != r) return false;
        return 60 * ((g - b) / (max - min)) is >= 30 and <= 60;
    }

    static string Hex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

    [AvaloniaFact(DisplayName = "T-0816 D2: Schrift und Symbole auf Gold erreichen überall mindestens 4,5 : 1 (Startseite, Einstellungen, Projekte, Office, KI, Werkzeuge, Brief)")]
    public void Schrift_auf_Gold_ist_lesbar()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var bad = new List<string>();
            var seen = 0;
            foreach (var page in new[] { "start", "settings", "projects", "office", "ki", "werkzeuge", "brief" })
            {
                w.Show(page); Dispatcher.UIThread.RunJobs(); w.UpdateLayout();
                foreach (var c in w.GetVisualDescendants().OfType<Control>().Where(x => x is TextBlock or Shape && x.IsEffectivelyVisible))
                {
                    var fg = c is TextBlock t ? t.Foreground : ((Shape)c).Fill;
                    if (fg is not ISolidColorBrush { Color: var f } || f.A < 128 || (c is TextBlock tb && string.IsNullOrWhiteSpace(tb.Text))) continue;
                    if (Behind(c) is not { } bg || !Gold(bg)) continue;
                    seen++;
                    var k = A11y.Contrast(Hex(f), Hex(bg));
                    if (k < 4.5) bad.Add($"{page}: {(c is TextBlock x ? "„" + x.Text + "“" : "Symbol " + c.Name)} {Hex(f)} auf {Hex(bg)} = {k:0.00} : 1");
                }
            }
            Assert.True(seen > 0, "Keine Gold-Fläche gefunden – Prüfung wäre wirkungslos");
            Assert.True(bad.Count == 0, string.Join(Environment.NewLine, bad.Distinct().Take(40)));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 D13: keine Profilkarte unten links; das Profilsymbol oben öffnet die Einstellungen und nennt sich für Screenreader")]
    public void Profil_nur_oben()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Show("start"); Dispatcher.UIThread.RunJobs();
            Assert.Null(w.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "btn-owner"));
            var user = w.Find<Button>("btn-user");
            Assert.Contains("Profil", Avalonia.Automation.AutomationProperties.GetName(user) ?? "", StringComparison.Ordinal);
            user.Press();
            Assert.Equal("settings", w.CurrentView);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0816 D13: ohne Projekte keine leere Karte – nur ein einzelner ruhiger Knopf; der Desktop-Hinweis ist kurz und erklärt sich im Hinweis")]
    public void Leere_Startseite_dezent()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Show("start"); Dispatcher.UIThread.RunJobs();
            var first = w.Find<Button>("btn-first-project");
            var card = first.GetVisualAncestors().OfType<Border>().First(b => b.Name == "widget-projekte");
            Assert.True(card.Background is null or ISolidColorBrush { Color.A: 0 }, "leere Projektkarte hat keine Fläche mehr");
            Assert.DoesNotContain(card.GetVisualDescendants().OfType<TextBlock>(), t => t.IsEffectivelyVisible && t.Text == "Noch keine Projekte.");
            Assert.False(first.Background is ISolidColorBrush { Color: var g } && Gold(g), "Knopf ist ruhig, keine Goldfläche");
            var empty = w.GetVisualDescendants().OfType<Border>().First(b => b.Name == "desk-empty");
            var line = empty.GetVisualDescendants().OfType<TextBlock>().First();
            Assert.True(line.Text!.Length <= 40, $"Hinweis zu lang: {line.Text}");
            Assert.NotNull(ToolTip.GetTip(empty));
            w.Find<Button>("desk-add-hint").Press();
            Assert.Equal("desktop-symbole", w.CurrentView);
        }
        finally { w.Close(); }
    }
}
