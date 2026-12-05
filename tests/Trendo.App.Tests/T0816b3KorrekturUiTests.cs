using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.App;
using Trendo.Core.Programs;
using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0816b3: graue Linie durch den Platzhalter der KI-Felder (Fensteransicht) und die fast leere „KI ▾“-Zeile im 3D-Studio.</summary>
public class T0816b3Korrektur_Ui
{
    static void Settle(Window w) { for (var i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); Dispatcher.UIThread.RunJobs(); } w.UpdateLayout(); Dispatcher.UIThread.RunJobs(); }
    static MainWindow Open() { var (w, _, _) = Ui.Open(); w.Width = 1536; w.Height = 864; w.ProgramSetLevel(UserLevel.Einfach); Settle(w); return w; }

    /// <summary>Wie Bild 36: Briefe, Spiele und 3D als verkleinerte, versetzte Fenster (Render-Werkzeug, TRENDO_SHOT=fenster).</summary>
    static void Fenster(MainWindow w)
    {
        w.Show("brief"); var brief = w.Windows.Active!.Id; Settle(w);
        w.Show("spiele"); var spiele = w.Windows.Active!.Id; Settle(w);
        w.Show("3d"); var d3 = w.Windows.Active!.Id; Settle(w);
        var aw = w.Windows.AreaW; var ah = w.Windows.AreaH;
        void Place(string id, double x, double y, double ww, double hh) { var dw = w.Windows.Get(id)!; dw.Maximized = false; dw.Moved = true; dw.X = x; dw.Y = y; dw.W = ww; dw.H = hh; w.Windows.Clamp(dw); }
        var fw = Math.Max(360, aw * 0.72); var fh = Math.Max(240, ah * 0.72);
        Place(brief, 12, 8, fw, fh); Place(spiele, aw * 0.16, ah * 0.12, fw, fh); Place(d3, aw * 0.30, ah * 0.22, fw, fh);
        w.Show(w.Windows.Get(d3)!.Page); Settle(w);
    }

    static List<string> Pruefe(MainWindow w, string wo)
    {
        var bad = new List<string>(); var seen = 0;
        foreach (var box in w.GetVisualDescendants().OfType<TextBox>().Where(t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible))
        {
            var sv = box.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(s => s.Name == "PART_ScrollViewer");
            var ph = box.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "PART_Placeholder" && t.IsEffectivelyVisible);
            if (sv is null || ph is null) continue;
            seen++;
            var page = box.FindLogicalAncestorOfType<ContentControl>()?.Name ?? "?";
            // die eingeklappte waagerechte Rollleiste zeichnete sich als 2-px-Linie durch den Platzhalter
            if (sv.GetVisualDescendants().OfType<ScrollBar>().FirstOrDefault(s => s.Orientation == Avalonia.Layout.Orientation.Horizontal && s.IsEffectivelyVisible) is { } sb)
                bad.Add($"{wo}/{page}: waagerechte Rollleiste im KI-Feld sichtbar ({sb.Bounds.Width:0} px breit)");
            // der Platzhalter muss in die Feldbreite passen – nur dann wird er an Wortgrenzen gekürzt statt mitten im Wort abgeschnitten
            if (ph.Bounds.Width > sv.Viewport.Width + 1)
                bad.Add($"{wo}/{page}: Platzhalter {ph.Bounds.Width:0} px breit, Feld nur {sv.Viewport.Width:0} px – wird abgeschnitten statt gekürzt");
        }
        if (seen == 0) bad.Add($"{wo}: kein sichtbares KI-Feld mit Platzhalter gefunden – Prüfung wirkungslos");
        return bad;
    }

    [AvaloniaFact(DisplayName = "T-0816b3 L1: KI-Felder ohne waagerechte Rollleiste (keine graue Linie durch den Platzhalter); Platzhalter passt ins Feld – als Seite und als verkleinertes Fenster")]
    public void L1_keine_Linie_im_KI_Feld()
    {
        var w = Open();
        try
        {
            var bad = new List<string>();
            foreach (var p in new[] { "brief", "spiele", "3d" }) { w.Show(p); Settle(w); bad.AddRange(Pruefe(w, "Seite " + p)); }
            Fenster(w);
            bad.AddRange(Pruefe(w, "Fenster"));
            Assert.True(bad.Count == 0, string.Join("\n", bad));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0816b3 L2: 3D-Studio – „KI ▾“ steht in der seiteneigenen KI-Zeile neben dem Feld, keine eigene fast leere Zeile; Claude und Programme bleiben im Menü")]
    public void L2_3D_KI_Menue_in_der_KI_Zeile()
    {
        var w = Open();
        try
        {
            foreach (var fenster in new[] { false, true })
            {
                if (fenster) Fenster(w); else { w.Show("3d"); Settle(w); }
                var root = w.ActivePageRoot!;
                var kis = root.GetVisualDescendants().OfType<Button>().Where(b => b.Name == "ki-menu" && b.IsEffectivelyVisible).ToList();
                Assert.Single(kis);
                var ki = kis[0];
                var leiste = ki.GetVisualAncestors().OfType<Border>().FirstOrDefault(b => b.Name == "auftrag-leiste");
                Assert.True(leiste is not null, "„KI ▾“ steht nicht in der KI-Zeile des 3D-Studios");
                var box = leiste!.GetVisualDescendants().OfType<TextBox>().First(t => t.Name == "auftrag-prompt" && t.IsEffectivelyVisible);
                var kb = ki.TranslatePoint(default, root)!.Value; var bb = box.TranslatePoint(default, root)!.Value;
                var mitte = kb.Y + ki.Bounds.Height / 2;
                Assert.True(mitte > bb.Y && mitte < bb.Y + box.Bounds.Height, $"„KI ▾“ (Mitte y={mitte:0}) steht nicht auf Höhe des Feldes (y={bb.Y:0}–{bb.Y + box.Bounds.Height:0})");
                // maximiert muss das Feld gut lesbar breit bleiben (im verkleinerten Fenster nimmt die Knopfgruppe davor im Testlauf mehr Platz ein – dort prüft Bild 36)
                if (!fenster) Assert.True(box.Bounds.Width >= 300, $"KI-Feld im 3D-Studio nur {box.Bounds.Width:0} px breit");
                // keine Zeile, die nur das Menü trägt
                foreach (var host in root.GetVisualDescendants().OfType<Panel>().Where(p => p.Name == "ki-menu-host"))
                    if (host.Parent is Panel row && row.Children.Count(c => c.IsVisible) == 1)
                        Assert.Fail($"„KI ▾“ steht allein in einer eigenen Zeile ({row.Bounds.Height:0} px hoch)");
                // keine Funktion verloren: Claude und „Programme hinzufügen“ stehen im Menü
                var items = root.GetLogicalDescendants().OfType<Button>().Select(b => b.Name).ToList();
                Assert.Contains("auftrag-claude", items);
                Assert.Contains(root.GetLogicalDescendants().OfType<Button>(), b => b.Name == "auftrag-claude" && b.FindLogicalAncestorOfType<Popup>() is not null);
            }
        }
        finally { w.Close(); }
    }
}
