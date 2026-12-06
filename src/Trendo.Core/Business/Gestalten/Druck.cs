using System.Globalization;
using System.Text.Json.Nodes;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Trendo.Core.Kreativ;
using Trendo.Core.Sys;

namespace Trendo.Core.Business.Gestalten;

/// <summary>Ein Befund der Druckprüfung (Preflight): Seite, Stufe („Fehler“ oder „Hinweis“), Satz für die Person und die betroffene Form (leer = ganze Seite).</summary>
public sealed record DruckBefund(string Seite, string Stufe, string Text, string Form = "");

/// <summary>T-0820b STUDIO-PRINT-01 „Flyer &amp; Visitenkarten“ (Clean-Room, Vorbild in der Bedienung: Layout-Programme wie Affinity und InDesign, Randwarnung wie bei Canva).
/// Ein Dokument = ein Drucksache mit Vorder- und optional Rückseite. Jede Seite ist eine Zeichenfläche des gemeinsamen Vektor-Kerns (<see cref="VectorKit"/>)
/// in der Größe Endformat + Beschnitt rundum; 1 Punkt der Zeichenfläche = 0,1 mm (<see cref="E"/>). Hilfslinien für Endformat und Sicherheitsabstand,
/// Druckprüfung (Text im Sicherheitsabstand, Fläche nicht in den Beschnitt gezogen, Bildauflösung, kleine Schrift), Druck-PDF mit BleedBox/TrimBox und Schnittmarken.
/// Werte der Druckereien (Recherche 06.12.2026, siehe docs/programme/flyer-programm/FEATURE_MATRIX.md): Beschnitt 2–3 mm, Sicherheitsabstand 3–4 mm, 300 dpi, PDF/X mit FOGRA39/51.</summary>
public static class DruckKit
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    /// <summary>Punkte der Zeichenfläche je Millimeter.</summary>
    public const double E = 10;
    /// <summary>PDF-Punkte je Millimeter.</summary>
    public const double Pt = 72 / 25.4;
    public const double MinDpi = 300, SchlechtDpi = 150, MinSchriftPt = 6;
    /// <summary>Länge der Schnittmarken und Abstand zum Endformat (mm) – außerhalb des Beschnitts, damit sie nie im Druckbild stehen.</summary>
    public const double MarkeLaenge = 5, MarkeAbstand = 2;
    public const int MaxFormen = 400;

    public sealed record Format(string Id, string Name, double B, double H);

    /// <summary>Endformate (Breite × Höhe in mm, Grundlage; „quer“ tauscht sie). Visitenkarte 85 × 55 mm wie bei deutschen Druckereien, DIN lang = ein Drittel A4.</summary>
    public static readonly IReadOnlyList<Format> Formate =
    [
        new("visitenkarte", "Visitenkarte 85 × 55 mm", 85, 55),
        new("din-lang", "DIN lang 99 × 210 mm", 99, 210),
        new("a6", "A6 105 × 148 mm", 105, 148),
        new("a5", "A5 148 × 210 mm", 148, 210),
        new("a4", "A4 210 × 297 mm", 210, 297),
    ];

    public static readonly string[] Seiten = ["vorne", "hinten"];
    public static string SeitenName(string s) => s == "hinten" ? "Rückseite" : "Vorderseite";

    public const string CmykHinweis = "Bildschirme zeigen RGB, Druckmaschinen drucken CMYK (Cyan, Magenta, Gelb, Schwarz). Leuchtende Farben – vor allem Grün, Blau und Orange – "
        + "werden im Druck oft matter. Trendo legt die Farben im PDF wahlweise als RGB ab (die Druckerei wandelt um) oder rechnet sie einfach in CMYK um. "
        + "Diese einfache Umrechnung nutzt kein Farbprofil (z. B. FOGRA39 oder FOGRA51) und ist darum nicht farbverbindlich. Bilder bleiben RGB. "
        + "Für farbgenaue Drucke: Probedruck bestellen oder die Vorgaben deiner Druckerei prüfen.";

    // ---------- Dokument ----------

    public static Format FormatVon(JsonObject d) => Formate.FirstOrDefault(f => f.Id == S(d, "format")) ?? Formate[0];
    public static bool Quer(JsonObject d) => d["quer"]?.GetValue<bool>() ?? false;
    public static double Beschnitt(JsonObject d) => N(d, "beschnitt", 3);
    public static double Sicher(JsonObject d) => N(d, "sicher", 3);
    public static bool Rueckseite(JsonObject d) => d["rueckseite"]?.GetValue<bool>() ?? true;
    public static bool Cmyk(JsonObject d) => d["cmyk"]?.GetValue<bool>() ?? false;
    public static bool Schnittmarken(JsonObject d) => d["schnittmarken"]?.GetValue<bool>() ?? true;
    public static IEnumerable<string> AktiveSeiten(JsonObject d) => Rueckseite(d) ? Seiten : ["vorne"];

    /// <summary>Endformat in mm (Breite, Höhe) – „quer“ dreht das Format gegenüber der Grundlage (Visitenkarte liegt, Flyer stehen).</summary>
    public static (double B, double H) Endformat(JsonObject d)
    {
        var f = FormatVon(d);
        return Quer(d) ? (f.H, f.B) : (f.B, f.H);
    }

    /// <summary>Größe der Zeichenfläche (Endformat + Beschnitt rundum) in Punkten.</summary>
    public static (double W, double H) Flaeche(JsonObject d)
    {
        var (b, h) = Endformat(d); var be = Beschnitt(d);
        return ((b + 2 * be) * E, (h + 2 * be) * E);
    }

    /// <summary>Rechteck in Punkten der Zeichenfläche: X, Y, Breite, Höhe.</summary>
    public readonly record struct Box(double X, double Y, double W, double H)
    {
        public double R => X + W; public double U => Y + H;
        public bool Contains(Box o, double tol = 0.01) => o.X >= X - tol && o.Y >= Y - tol && o.R <= R + tol && o.U <= U + tol;
    }

    /// <summary>Endformat (Schnittkante) auf der Zeichenfläche.</summary>
    public static Box Schnitt(JsonObject d) { var (w, h) = Flaeche(d); var be = Beschnitt(d) * E; return new(be, be, w - 2 * be, h - 2 * be); }
    /// <summary>Sicherheitsbereich: Texte und Logos gehören hier hinein.</summary>
    public static Box Sicherheit(JsonObject d) { var s = Schnitt(d); var m = Sicher(d) * E; return new(s.X + m, s.Y + m, Math.Max(0, s.W - 2 * m), Math.Max(0, s.H - 2 * m)); }

    public static JsonObject Neu() => Neu("visitenkarte");

    public static JsonObject Neu(string format, bool quer = false)
    {
        if (Formate.All(f => f.Id != format)) throw new ArgumentException("Dieses Format kennt Trendo nicht.");
        var d = new JsonObject { ["format"] = format, ["quer"] = quer, ["beschnitt"] = 3.0, ["sicher"] = 3.0, ["rueckseite"] = true, ["cmyk"] = false, ["schnittmarken"] = true };
        var (w, h) = Flaeche(d);
        foreach (var s in Seiten) d[s] = VectorKit.ToJson(new VDoc { W = w, H = h, Background = "#FFFFFF" });
        return d;
    }

    /// <summary>Eine Seite als Zeichenfläche – immer in der Größe, die Format und Beschnitt verlangen.</summary>
    public static VDoc Seite(JsonObject d, string seite)
    {
        var (w, h) = Flaeche(d);
        var v = VectorKit.FromJson(d[Pruef(seite)], w, h, "#FFFFFF");
        v.W = w; v.H = h;
        return v;
    }

    public static void SetzeSeite(JsonObject d, string seite, VDoc v)
    {
        if (v.Shapes.Count > MaxFormen) throw new InvalidOperationException($"Höchstens {MaxFormen} Formen je Seite.");
        var (w, h) = Flaeche(d); v.W = w; v.H = h;
        d[Pruef(seite)] = VectorKit.ToJson(v);
    }

    static string Pruef(string seite) => Seiten.Contains(seite) ? seite : throw new ArgumentException("Seite ist „vorne“ oder „hinten“.");

    /// <summary>Format wechseln: Formen behalten ihre Lage zur linken oberen Schnittkante; was nicht mehr passt, meldet die Druckprüfung.</summary>
    public static void SetzeFormat(JsonObject d, string format, bool quer)
    {
        if (Formate.All(f => f.Id != format)) throw new ArgumentException("Dieses Format kennt Trendo nicht.");
        var seiten = Seiten.ToDictionary(s => s, s => Seite(d, s));
        d["format"] = format; d["quer"] = quer;
        foreach (var (s, v) in seiten) SetzeSeite(d, s, v);
    }

    /// <summary>Beschnitt ändern (0 bis 5 mm): alle Formen rücken mit, damit sie zur Schnittkante gleich liegen.</summary>
    public static void SetzeBeschnitt(JsonObject d, double mm)
    {
        if (double.IsNaN(mm) || mm < 0 || mm > 5) throw new ArgumentException("Beschnitt zwischen 0 und 5 mm.");
        var delta = (mm - Beschnitt(d)) * E;
        var seiten = Seiten.ToDictionary(s => s, s => Seite(d, s));
        d["beschnitt"] = mm;
        foreach (var (s, v) in seiten) { foreach (var f in v.Shapes) { f.X += delta; f.Y += delta; } SetzeSeite(d, s, v); }
    }

    public static void SetzeSicher(JsonObject d, double mm)
    {
        if (double.IsNaN(mm) || mm < 0 || mm > 15) throw new ArgumentException("Sicherheitsabstand zwischen 0 und 15 mm.");
        d["sicher"] = mm;
    }

    // ---------- Druckprüfung ----------

    /// <summary>Druckprüfung aller aktiven Seiten. Prüft: Text und Bilder im Sicherheitsabstand, Flächen am Rand ohne Beschnitt, Bildauflösung unter 300 dpi,
    /// Schrift unter 6 pt, Formen ganz außerhalb, leere Seite.</summary>
    public static List<DruckBefund> Pruefen(JsonObject d)
    {
        var res = new List<DruckBefund>();
        var schnitt = Schnitt(d); var sicher = Sicherheit(d); var (fw, fh) = Flaeche(d);
        var voll = new Box(0, 0, fw, fh);
        foreach (var seite in AktiveSeiten(d))
        {
            var v = Seite(d, seite); var name = SeitenName(seite);
            if (v.Shapes.Count == 0) { res.Add(new(seite, "Hinweis", $"{name}: noch leer.")); continue; }
            foreach (var s in v.Shapes)
            {
                var (x, y, w, h) = VectorKit.Bounds(s); var b = new Box(x, y, w, h);
                var label = s.Kind == "text" ? $"Text „{Kurz(s.Text)}“" : s.Kind == "image" ? $"Bild „{(s.Name.Length > 0 ? s.Name : s.Id)}“" : $"Form „{(s.Name.Length > 0 ? s.Name : s.Id)}“";
                if (b.R <= schnitt.X || b.U <= schnitt.Y || b.X >= schnitt.R || b.Y >= schnitt.U) { res.Add(new(seite, "Hinweis", $"{name}: {label} liegt ganz außerhalb des Endformats und wird abgeschnitten.", s.Id)); continue; }
                var inhalt = s.Kind is "text" or "image" && !(s.Kind == "image" && Flaechig(b, schnitt));
                if (inhalt && !sicher.Contains(b)) res.Add(new(seite, s.Kind == "text" ? "Fehler" : "Hinweis", $"{name}: {label} reicht in den Sicherheitsabstand ({Mm(Sicher(d))} mm) – beim Schneiden kann er angeschnitten werden.", s.Id));
                if (!inhalt || s.Kind == "image")
                {
                    // Fläche berührt die Schnittkante, reicht aber nicht bis zum Rand des Beschnitts → weißer Rand („Blitzer“)
                    var tol = 0.5 * E;
                    var kanten = new[] { (Math.Abs(b.X - schnitt.X) < tol || b.X < schnitt.X) && b.X > voll.X + 0.01,
                                         (Math.Abs(b.Y - schnitt.Y) < tol || b.Y < schnitt.Y) && b.Y > voll.Y + 0.01,
                                         (Math.Abs(b.R - schnitt.R) < tol || b.R > schnitt.R) && b.R < voll.R - 0.01,
                                         (Math.Abs(b.U - schnitt.U) < tol || b.U > schnitt.U) && b.U < voll.U - 0.01 };
                    if (Beschnitt(d) > 0 && kanten.Any(k => k) && s.Fill.Length > 0 && s.Kind != "text")
                        res.Add(new(seite, "Fehler", $"{name}: {label} geht bis an die Schnittkante, aber nicht ganz in den Beschnitt – es kann ein weißer Rand entstehen. Zieh sie bis an den äußeren Rand.", s.Id));
                }
                if (s.Kind == "image" && VectorKit.DataUri(s.Image) is { } bytes && Pixel(bytes) is { } px)
                {
                    var dpi = Math.Min(px.W / (w / E / 25.4), px.H / (h / E / 25.4));
                    if (dpi < MinDpi) res.Add(new(seite, dpi < SchlechtDpi ? "Fehler" : "Hinweis", $"{name}: {label} hat nur {Math.Round(dpi).ToString(De)} dpi – für den Druck sind {MinDpi:0} dpi gut. Bild kleiner ziehen oder ein größeres nehmen.", s.Id));
                }
                if (s.Kind == "text")
                {
                    var pt = s.FontSize * s.Scale / E * Pt;
                    if (pt < MinSchriftPt) res.Add(new(seite, "Hinweis", $"{name}: {label} ist mit {pt.ToString("0.#", De)} pt sehr klein – unter {MinSchriftPt} pt wird Schrift im Druck schwer lesbar.", s.Id));
                }
            }
        }
        return res;
    }

    static bool Flaechig(Box b, Box schnitt) => b.W >= schnitt.W * 0.9 || b.H >= schnitt.H * 0.9;
    static string Kurz(string t) { t = (t ?? "").Replace('\n', ' ').Trim(); return t.Length > 28 ? t[..28] + "…" : t; }
    static string Mm(double v) => v.ToString("0.#", De);

    /// <summary>Pixelmaße eines PNG/JPEG aus den Kopfdaten (ohne Fremdbibliothek), sonst null.</summary>
    public static (int W, int H)? Pixel(byte[] b)
    {
        if (b.Length > 24 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
            return ((b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23]);
        if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8)
        {
            var i = 2;
            while (i + 9 < b.Length)
            {
                if (b[i] != 0xFF) { i++; continue; }
                var m = b[i + 1];
                if (m is >= 0xC0 and <= 0xCF && m is not 0xC4 and not 0xC8 and not 0xCC) return ((b[i + 7] << 8) | b[i + 8], (b[i + 5] << 8) | b[i + 6]);
                if (m is 0xD8 or 0x01 || m is >= 0xD0 and <= 0xD7) { i += 2; continue; }
                i += 2 + ((b[i + 2] << 8) | b[i + 3]);
            }
        }
        return null;
    }

    // ---------- Druck-PDF ----------

    /// <summary>Druck-PDF: je aktiver Seite eine PDF-Seite. MediaBox = Endformat + Beschnitt (+ Rand für Schnittmarken), BleedBox = Endformat + Beschnitt, TrimBox = Endformat.
    /// Formen als Vektoren, Texte als Text, Bilder eingebettet. Schnittmarken außerhalb des Beschnitts. Wahlweise Farben einfach in CMYK umgerechnet (ohne Farbprofil).</summary>
    public static byte[] Pdf(JsonObject d, string titel = "")
    {
        PdfTools.EnsureFonts();
        using var doc = new PdfDocument();
        doc.Info.Title = titel.Length > 0 ? titel : FormatVon(d).Name; doc.Info.Creator = "";
        doc.Info.Subject = $"Druckdaten {FormatVon(d).Name}{(Quer(d) ? " quer" : "")}, Beschnitt {Mm(Beschnitt(d))} mm";
        if (Cmyk(d)) doc.Options.ColorMode = PdfColorMode.Cmyk;
        var (b, h) = Endformat(d); var be = Beschnitt(d);
        var rand = Schnittmarken(d) ? Math.Max(be, MarkeAbstand + MarkeLaenge) + 1 : be;
        foreach (var seite in AktiveSeiten(d))
        {
            var page = doc.AddPage();
            page.Width = XUnit.FromMillimeter(b + 2 * rand); page.Height = XUnit.FromMillimeter(h + 2 * rand);
            var pw = page.Width.Point; var ph = page.Height.Point;
            // PDF-Koordinaten: Ursprung unten links
            page.TrimBox = new PdfRectangle(new XPoint(rand * Pt, rand * Pt), new XPoint(pw - rand * Pt, ph - rand * Pt));
            page.BleedBox = new PdfRectangle(new XPoint((rand - be) * Pt, (rand - be) * Pt), new XPoint(pw - (rand - be) * Pt, ph - (rand - be) * Pt));
            using var g = XGraphics.FromPdfPage(page);
            var v = Seite(d, seite);
            var st = g.Save();
            g.TranslateTransform((rand - be) * Pt, (rand - be) * Pt);
            g.IntersectClip(new XRect(0, 0, (b + 2 * be) * Pt, (h + 2 * be) * Pt));
            g.ScaleTransform(Pt / E);
            VectorKit.Draw(g, v);
            g.Restore(st);
            if (Schnittmarken(d)) Marken(g, rand, b, h, be);
        }
        using var ms = new MemoryStream();
        doc.Save(ms, false);
        return ms.ToArray();
    }

    /// <summary>Schnittmarken an allen vier Ecken: Verlängerung der Schnittkanten, beginnend außerhalb des Beschnitts.</summary>
    static void Marken(XGraphics g, double rand, double b, double h, double be)
    {
        var pen = new XPen(XColors.Black, 0.25);
        var start = Math.Max(be, MarkeAbstand);
        double X(double mm) => (rand + mm) * Pt; double Y(double mm) => (rand + mm) * Pt;
        foreach (var (cx, sx) in new[] { (0.0, -1.0), (b, 1.0) })
            foreach (var (cy, sy) in new[] { (0.0, -1.0), (h, 1.0) })
            {
                g.DrawLine(pen, X(cx + sx * start), Y(cy), X(cx + sx * (start + MarkeLaenge)), Y(cy)); // waagerecht in Höhe der Schnittkante
                g.DrawLine(pen, X(cx), Y(cy + sy * start), X(cx), Y(cy + sy * (start + MarkeLaenge))); // senkrecht
            }
    }

    // ---------- Text einsetzen (KI-Fachaktion und Vorlagen) ----------

    /// <summary>Text als Formen in den Sicherheitsbereich einer Seite setzen: Überschrift groß, Text normal, Kontakt klein unten. Zeilen werden nach Breite umbrochen.
    /// Liefert die Kennungen der neuen Formen. Vorhandene Formen bleiben.</summary>
    public static List<string> TextEinsetzen(JsonObject d, string seite, string titel, string text, string kontakt, string farbe = "#1F2937")
    {
        if (!VectorKit.IsColor(farbe)) farbe = "#1F2937";
        var v = Seite(d, seite); var ids = new List<string>();
        // Innenabstand: Text klebt nicht auf der Sicherheitslinie (Bildschirm-Schriften setzen Zeilen etwas höher als das PDF)
        var sl = Sicherheit(d); var pad = Math.Max(1.5 * E, Math.Min(sl.W, sl.H) * 0.03);
        var sb = new Box(sl.X + pad, sl.Y + pad, Math.Max(10 * E, sl.W - 2 * pad), Math.Max(10 * E, sl.H - 2 * pad));
        var basis = Math.Clamp(Math.Min(sb.W, sb.H) / 14, 28, 55); // Schriftgröße in Punkten der Fläche: Visitenkarte 3,5 mm ≈ 10 pt, ab A6 höchstens 5,5 mm ≈ 15,6 pt
        var y = sb.Y;
        void Satz(string t, double size, bool bold, string id, bool unten = false)
        {
            t = (t ?? "").Replace("\r", "").Trim();
            if (t.Length == 0) return;
            var lines = Umbruch(t, sb.W, size, bold);
            var hoehe = size * (VectorKit.TextBase + (lines.Count - 1) * VectorKit.TextLine) + size * 0.3;
            var s = VectorKit.New("text", sb.X, unten ? sb.U - hoehe : y, sb.W, hoehe, VectorKit.NextId(v, id), farbe);
            s.Text = string.Join("\n", lines); s.FontSize = size; s.Bold = bold; s.Name = id; s.W = sb.W; s.H = hoehe; // New() schätzt die Breite aus „Text“ – hier gilt der Satzspiegel
            v.Shapes.Add(s); ids.Add(s.Id);
            if (!unten) y += hoehe + size * 0.4;
        }
        Satz(titel, basis * 1.7, true, "titel");
        Satz(text, basis, false, "text");
        Satz(kontakt, basis * 0.85, false, "kontakt", unten: true);
        SetzeSeite(d, seite, v);
        return ids;
    }

    /// <summary>Wortumbruch nach geschätzter Breite (Durchschnittsbreite je Zeichen wie im Vektor-Kern).</summary>
    public static List<string> Umbruch(string text, double breite, double size, bool bold)
    {
        var proZeichen = size * (bold ? 0.6 : 0.55);
        var max = Math.Max(4, (int)(breite / proZeichen));
        var res = new List<string>();
        foreach (var absatz in text.Split('\n'))
        {
            var zeile = "";
            foreach (var wort in absatz.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (zeile.Length == 0) zeile = wort;
                else if (zeile.Length + 1 + wort.Length <= max) zeile += " " + wort;
                else { res.Add(zeile); zeile = wort; }
            }
            res.Add(zeile);
        }
        return res;
    }

    // ---------- Beispiele ----------

    /// <summary>Beispiel Visitenkarte (neutraler Name): farbiges Band bis in den Beschnitt, Name, Beruf, Kontakt; Rückseite mit Fläche über alles.</summary>
    public static JsonObject BeispielVisitenkarte()
    {
        var d = Neu("visitenkarte");
        var (w, h) = Flaeche(d); var sb = Sicherheit(d);
        var v = Seite(d, "vorne");
        var band = VectorKit.New("rect", 0, 0, 14 * E + Beschnitt(d) * E, h, "band", "#1E3A5F"); band.Name = "Band";
        v.Shapes.Add(band);
        SetzeSeite(d, "vorne", v);
        var links = 14 * E + Beschnitt(d) * E + 4 * E;
        var text = Seite(d, "vorne");
        void T(string id, string t, double y, double size, bool bold, string farbe)
        {
            var s = VectorKit.New("text", links, y, sb.R - links, size * 1.3, id, farbe); s.Text = t; s.FontSize = size; s.Bold = bold; s.Name = id;
            s.W = sb.R - links; s.H = size * (VectorKit.TextBase + (t.Split('\n').Length - 1) * VectorKit.TextLine) + size * 0.3; text.Shapes.Add(s);
        }
        T("name", "Erika Muster", sb.Y + 2 * E, 44, true, "#111827");
        T("beruf", "Grafikdesign und Druck", sb.Y + 8 * E, 30, false, "#374151");
        T("kontakt", "Musterstraße 1 · 12345 Musterstadt\n0123 456789 · erika@example.org", sb.U - 9 * E, 26, false, "#374151");
        SetzeSeite(d, "vorne", text);
        var r = Seite(d, "hinten");
        var flaeche = VectorKit.New("rect", 0, 0, w, h, "flaeche", "#1E3A5F"); flaeche.Name = "Hintergrund";
        r.Shapes.Add(flaeche);
        var m = VectorKit.New("text", sb.X, sb.Y + sb.H / 2 - 30, sb.W, 60, "motto", "#F5F5F4"); m.Text = "Gestaltung, die man anfassen kann."; m.FontSize = 32; m.Anchor = "middle"; m.Name = "Motto"; m.W = sb.W; m.H = 32 * 1.2;
        r.Shapes.Add(m);
        SetzeSeite(d, "hinten", r);
        return d;
    }

    /// <summary>Beispiel Flyer A5: Kopffläche bis in den Beschnitt, Überschrift, Text, Kontakt; ohne Rückseite.</summary>
    public static JsonObject BeispielFlyer()
    {
        var d = Neu("a5"); d["rueckseite"] = false;
        var (w, _) = Flaeche(d);
        var v = Seite(d, "vorne");
        var kopf = VectorKit.New("rect", 0, 0, w, 60 * E, "kopf", "#7C2D12"); kopf.Name = "Kopffläche";
        v.Shapes.Add(kopf);
        SetzeSeite(d, "vorne", v);
        TextEinsetzen(d, "vorne", "Sommerfest im Stadtteil", "Samstag, 14 bis 20 Uhr auf dem Marktplatz. Musik, Essen aus der Nachbarschaft und ein Flohmarkt für Kinder. Der Eintritt ist frei.",
            "Veranstalter: Nachbarschaftsverein Musterstadt · info@example.org");
        var t = Seite(d, "vorne");
        if (t.Shapes.FirstOrDefault(s => s.Name == "titel") is { } titel) { titel.Fill = "#FFF7ED"; titel.Y = 18 * E; }
        if (t.Shapes.FirstOrDefault(s => s.Name == "text") is { } txt) txt.Y = 70 * E;
        SetzeSeite(d, "vorne", t);
        return d;
    }

    /// <summary>Für die KI-Kette: Prüfung nach jeder KI-Änderung – Einstellungen (Format, Beschnitt, Farbmodus) ändert nur die Person.</summary>
    public static string? KiCheck(JsonObject vorher, JsonObject nachher)
    {
        foreach (var k in new[] { "format", "quer", "beschnitt", "sicher", "cmyk", "schnittmarken", "rueckseite" })
            if ((vorher[k]?.ToJsonString() ?? "") != (nachher[k]?.ToJsonString() ?? "")) return "Format, Beschnitt und Farbeinstellungen ändert nur die Person selbst.";
        return null;
    }

    static string S(JsonObject d, string k) => d[k] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";
    static double N(JsonObject d, string k, double def) => d[k] is JsonValue v && v.TryGetValue<double>(out var x) && !double.IsNaN(x) ? x : def;
}
