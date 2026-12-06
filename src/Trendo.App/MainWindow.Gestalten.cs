using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core.Business.Gestalten;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820b: Gemeinsames der Gestalten-Studios „Verkaufsseiten“ und „Newsletter gestalten“ – Farben aus einem Logo, Felder, Modusleiste, Befundliste.</summary>
public partial class MainWindow
{
    /// <summary>Markenfarben aus einer Logo-Datei: SVG über den Vektor-Kern, PNG/JPEG über die Bildpunkte (verkleinert auf höchstens 160 Pixel).</summary>
    public static (string Haupt, string Akzent) GestaltenFarbenAusDatei(string file)
    {
        if (!KreativSafe.LocalFile(file, KreativSafe.MaxImageBytes)) throw new InvalidOperationException("Wähle ein Logo (SVG, PNG oder JPEG) auf diesem Rechner.");
        var ext = Path.GetExtension(file).ToLowerInvariant();
        (string, string)? r;
        if (ext == ".svg") r = GestaltenKit.FarbenAusVektor(VectorKit.FromSvg(File.ReadAllText(file)).Doc);
        else if (ext is ".png" or ".jpg" or ".jpeg")
        {
            using var bmp = SkiaSharp.SKBitmap.Decode(file) ?? throw new InvalidDataException("Das Bild ließ sich nicht lesen.");
            var k = Math.Min(1.0, 160.0 / Math.Max(bmp.Width, bmp.Height));
            using var small = k < 1 ? bmp.Resize(new SkiaSharp.SKImageInfo(Math.Max(1, (int)(bmp.Width * k)), Math.Max(1, (int)(bmp.Height * k))), new SkiaSharp.SKSamplingOptions(SkiaSharp.SKFilterMode.Linear)) : bmp.Copy();
            var px = new List<(byte, byte, byte, byte)>(small.Width * small.Height);
            for (var y = 0; y < small.Height; y++) for (var x = 0; x < small.Width; x++) { var c = small.GetPixel(x, y); px.Add((c.Red, c.Green, c.Blue, c.Alpha)); }
            r = GestaltenKit.FarbenAusBildpunkten(px);
        }
        else throw new InvalidDataException("Farben lassen sich aus SVG, PNG und JPEG lesen.");
        return r ?? throw new InvalidDataException("Im Logo steht keine kräftige Farbe – nur Schwarz, Weiß oder Grau. Trag die Farben rechts von Hand ein.");
    }

    /// <summary>Markenfarben aus einem in „Logos &amp; Marken“ offenen Logo (das aktive zuerst).</summary>
    public (string Haupt, string Akzent, string Name)? GestaltenFarbenAusOffenemLogo()
    {
        var docs = ProgramDocs(LogoKey).ToList();
        if (ProgramActive(LogoKey) is { } a) { docs.Remove(a); docs.Insert(0, a); }
        foreach (var l in docs)
            if (GestaltenKit.FarbenAusVektor(LogoVec(l)) is { } f) return (f.Haupt, f.Akzent, l.Text("name") is { Length: > 0 } n ? n : l.Title);
        return null;
    }

    /// <summary>Textfeld mit Übernahme beim Verlassen und mit Enter (einzeilig). Name für Screenreader = Beschriftung.</summary>
    TextBox GsField(string key, string name, string value, string label, Action<string> set, bool multi = false, double? width = null, int minHeight = 70)
    {
        var shown = value;
        var t = new TextBox { Name = name, Text = value, PlaceholderText = label, AcceptsReturn = multi, TextWrapping = multi ? TextWrapping.Wrap : TextWrapping.NoWrap, MinHeight = multi ? minHeight : 0 };
        AutomationProperties.SetName(t, label);
        if (width is { } w) { t.Width = w; t.HorizontalAlignment = HorizontalAlignment.Left; }
        void Commit() { var now = t.Text ?? ""; if (now == shown) return; shown = now; ProgramRun(key, () => set(now)); }
        t.LostFocus += (_, _) => Commit(); OnEnter(t, Commit);
        return t;
    }

    static Control GsLabeled(string label, Control c) => new StackPanel { Spacing = 2, Margin = new Thickness(0, 0, 0, 4), Children = { new TextBlock { Text = label, Foreground = Muted, FontSize = 11, TextWrapping = TextWrapping.Wrap }, c } }; // T-0820k (K9): umbrechen statt abschneiden

    /// <summary>Umschalter oben (Bearbeiten, Vorschau …) im Stil der übrigen Programme.</summary>
    WrapPanel GsModes(string key, string prefix, string[] modes, int mode, Action<int> set)
    {
        var bar = new WrapPanel { Name = prefix + "-modes", Margin = new Thickness(0, 0, 0, 8) };
        for (var i = 0; i < modes.Length; i++)
        {
            var ii = i;
            var b = new Button { Name = prefix + "-mode-" + i, Content = modes[i], Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 0),
                Background = i == mode ? Brush.Parse("#3AD4A017") : Brush.Parse("#151A22"), BorderBrush = i == mode ? Accent : Brush.Parse("#22FFFFFF"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14) };
            AutomationProperties.SetName(b, modes[i] + (i == mode ? " (gewählt)" : ""));
            b.Click += (_, _) => { set(ii); Show(key); };
            bar.Children.Add(b);
        }
        return bar;
    }

    /// <summary>Befunde der Prüfung als Liste (Fehler rot, Hinweise gelb); ohne Befund eine grüne Zeile.</summary>
    static StackPanel GsFindings(string prefix, IReadOnlyList<GestaltBefund> befunde, string ok)
    {
        var list = new StackPanel { Name = prefix + "-befunde", Spacing = 3 };
        if (befunde.Count == 0) list.Children.Add(new TextBlock { Name = prefix + "-befund-ok", Text = ok, Foreground = K4Good, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        for (var i = 0; i < befunde.Count && i < 30; i++)
            list.Children.Add(new TextBlock { Name = prefix + "-befund-" + i, Text = (befunde[i].Stufe == "Fehler" ? "Fehler: " : "Hinweis: ") + befunde[i].Text, Foreground = befunde[i].Stufe == "Fehler" ? K4Bad : K4Warn, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        return list;
    }

    static IBrush GsBrush(string hex) => new SolidColorBrush(Color.Parse(GestaltenKit.IstFarbe(hex) ? hex : "#FFFFFF"));
}
