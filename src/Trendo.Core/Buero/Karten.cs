using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Buero;

// ===================== STUDIO-CARDS-01 Karten & Einladungen (T-0671) =====================
// Clean-Room nach dem Bedienkonzept von Canva, Greetings Island und Paperless Post: Vorlage wählen, Seiten der Karte gestalten,
// Gästeliste mit Zu- und Absagen, Serienkarten mit Namen, Druck-PDF mit Beschnitt, Schnitt- und Falzmarken.

/// <summary>Kartenformat: Endformat <see cref="W"/> × <see cref="H"/> mm. Klappkarten werden senkrecht gefalzt – der Druckbogen ist doppelt so breit.</summary>
public sealed record KartenFormat(string Id, string Name, double W, double H, bool Klapp, string Hint)
{
    public double FlatW => Klapp ? 2 * W : W;
}

/// <summary>Ein Element der Kartenseite. Ohne <see cref="Art"/> ist es ein Text; „form“ ist eine Form, ein Ornament oder ein freies Bild aus dem Vektor-Kern.
/// Karten von vor T-0829a kennen nur Text, Höhe und Ausrichtung – <see cref="X"/> und <see cref="Breite"/> fehlen dort, der Text steht dann wie bisher mit 8 mm Rand.</summary>
public sealed class KartenText
{
    public string Text { get; set; } = "";
    public string Schrift { get; set; } = "Georgia";
    /// <summary>Schriftgröße in Punkt.</summary>
    public double Groesse { get; set; } = 14;
    public string Farbe { get; set; } = "#1F2937";
    /// <summary>mitte, links oder rechts.</summary>
    public string Ausrichtung { get; set; } = "mitte";
    /// <summary>Oberkante des Textes als Anteil der Seitenhöhe (0 = oben, 1 = unten).</summary>
    public double Y { get; set; } = 0.4;
    public bool Fett { get; set; }
    public bool Kursiv { get; set; }
    // ---- T-0829a: frei gestalten ----
    public string Id { get; set; } = "";
    public string Art { get; set; } = "";
    /// <summary>Linke Kante und Breite des Textkastens als Anteil der Seitenbreite; leer = 8 mm Rand links und rechts.</summary>
    public double? X { get; set; }
    public double? Breite { get; set; }
    public double Drehung { get; set; }
    public double Deckkraft { get; set; } = 1;
    /// <summary>Zeilenabstand als Vielfaches der Schriftgröße; 0 = 1,25.</summary>
    public double Zeilenabstand { get; set; }
    public string Gruppe { get; set; } = "";
    public bool Gesperrt { get; set; }
    public bool Ausgeblendet { get; set; }
    /// <summary>Form oder Bild (Art „form“) in Zehntelmillimetern, geschrieben vom Vektor-Kern.</summary>
    public JsonObject? Form { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool IstForm => Art == "form" && Form is not null;
}

public sealed class KartenSeite
{
    /// <summary>Hintergrundfarbe als Hex; leer = Grundfarbe der Karte.</summary>
    public string Hintergrund { get; set; } = "";
    public string Bild { get; set; } = "";
    /// <summary>fuellen (ganze Seite bis in den Beschnitt), oben (obere Hälfte) oder mitte (eingepasst).</summary>
    public string BildModus { get; set; } = "fuellen";
    /// <summary>Alle Elemente der Seite von unten nach oben (Texte, Formen, freie Bilder).</summary>
    public List<KartenText> Texte { get; set; } = [];
}

/// <summary>Gast mit Antwort (RSVP): offen, zugesagt, abgesagt oder vielleicht; <see cref="Personen"/> = wie viele kommen mit dieser Einladung.</summary>
public sealed class Gast
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Gruppe { get; set; } = "";
    public int Personen { get; set; } = 1;
    public string Status { get; set; } = "offen";
    public string Essen { get; set; } = "";
    public string Notiz { get; set; } = "";
    /// <summary>Straße und Ort für den Umschlag, eine Angabe je Zeile.</summary>
    public string Anschrift { get; set; } = "";
}

public sealed class Karte
{
    public string Format { get; set; } = "a6";
    public string Anlass { get; set; } = "geburtstag";
    public string Hintergrund { get; set; } = "#FFFFFF";
    public string Akzent { get; set; } = "#B45309";
    public KartenSeite Vorne { get; set; } = new();
    public KartenSeite InnenLinks { get; set; } = new();
    public KartenSeite InnenRechts { get; set; } = new();
    public KartenSeite Hinten { get; set; } = new();
    /// <summary>Datum und Ort der Feier, Antwort bis – setzen die Platzhalter {Datum}, {Ort}, {AntwortBis}.</summary>
    public string Datum { get; set; } = "";
    public string Ort { get; set; } = "";
    public string AntwortBis { get; set; } = "";
    public double Beschnitt { get; set; } = 3;
    public bool Marken { get; set; } = true;
    public List<Gast> Gaeste { get; set; } = [];
    /// <summary>Umschlag: Format (leer = passend zur Karte) und Absender oben links.</summary>
    public string Umschlag { get; set; } = "";
    public string Absender { get; set; } = "";

    static readonly JsonSerializerOptions O = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        TypeInfoResolver = new System.Text.Json.Serialization.Metadata.DefaultJsonTypeInfoResolver { Modifiers = { Schlank } } };
    /// <summary>T-0829a2: Angaben, die erst seit T-0829a existieren, stehen nur in der Datei, wenn sie vom Standard abweichen – eine Karte von früher bleibt beim Speichern, wie sie war.</summary>
    static void Schlank(System.Text.Json.Serialization.Metadata.JsonTypeInfo t)
    {
        string[] neu = t.Type == typeof(KartenText) ? ["id", "art", "drehung", "deckkraft", "zeilenabstand", "gruppe", "gesperrt", "ausgeblendet"] : t.Type == typeof(Gast) ? ["anschrift"] : t.Type == typeof(Karte) ? ["umschlag", "absender"] : [];
        foreach (var p in t.Properties.Where(p => neu.Contains(p.Name))) { var deckkraft = p.Name == "deckkraft"; p.ShouldSerialize = (_, v) => deckkraft ? v is not 1.0 : v is not (null or "" or 0.0 or false); }
    }
    public JsonObject ToJson() => JsonSerializer.SerializeToNode(this, O)!.AsObject();
    public static Karte FromJson(JsonNode? n)
    {
        if (n is not JsonObject o) return new();
        try { return o.Deserialize<Karte>(O) ?? new(); } catch (JsonException) { return new(); }
    }
    public Karte Copy() => FromJson(ToJson());

    public KartenSeite Seite(string id) => id switch { "vorne" => Vorne, "innen-links" => InnenLinks, "innen-rechts" => InnenRechts, "hinten" => Hinten, _ => throw new ArgumentException("Diese Kartenseite gibt es nicht: " + id) };
}

public static class KartenKit
{
    public static readonly KartenFormat[] Formate =
    [
        new("a6", "Klappkarte A6", 105, 148, true, "105 × 148 mm gefalzt, Bogen A5 quer"),
        new("a5", "Klappkarte A5", 148, 210, true, "148 × 210 mm gefalzt, Bogen A4 quer"),
        new("postkarte", "Postkarte", 148, 105, false, "148 × 105 mm, Vorder- und Rückseite"),
        new("quadrat", "Quadratische Klappkarte", 145, 145, true, "145 × 145 mm gefalzt"),
    ];
    public static KartenFormat Format(string id) => Formate.FirstOrDefault(f => f.Id == id) ?? throw new ArgumentException("Unbekanntes Kartenformat: " + id);

    /// <summary>Gängige Umschläge in mm (T-0829a).</summary>
    public static readonly (string Id, string Name, double W, double H)[] Umschlaege = [("c6", "C6 (162 × 114 mm)", 162, 114), ("dl", "DIN lang (220 × 110 mm)", 220, 110), ("c5", "C5 (229 × 162 mm)", 229, 162), ("quadrat", "Quadratisch (155 × 155 mm)", 155, 155)];
    /// <summary>Gewählter Umschlag, sonst der zur Karte passende.</summary>
    public static (string Id, string Name, double W, double H) Umschlag(Karte k)
    {
        var id = Umschlaege.Any(u => u.Id == k.Umschlag) ? k.Umschlag : k.Format switch { "a5" => "c5", "quadrat" => "quadrat", _ => "c6" };
        return Umschlaege.First(u => u.Id == id);
    }

    public static readonly string[] Schriften = ["Georgia", "Segoe Script", "Segoe Print", "Garamond", "Calibri", "Arial", "Bahnschrift", "Times New Roman", "Comic Sans MS"];

    /// <summary>Seiten der Karte in Leserichtung: Klappkarte vorne, innen links, innen rechts, hinten; Postkarte vorne und hinten.</summary>
    public static List<(string Id, string Name)> Seiten(Karte k) => Format(k.Format).Klapp
        ? [("vorne", "Vorderseite"), ("innen-links", "Innen links"), ("innen-rechts", "Innen rechts"), ("hinten", "Rückseite")]
        : [("vorne", "Vorderseite"), ("hinten", "Rückseite")];

    /// <summary>Druckbögen: Klappkarte außen (Rückseite links, Vorderseite rechts – nach dem Falzen liegt vorne oben) und innen; Postkarte je Seite ein Bogen.</summary>
    public static List<(string Name, string[] Panels)> Boegen(Karte k) => Format(k.Format).Klapp
        ? [("Außenseite", ["hinten", "vorne"]), ("Innenseite", ["innen-links", "innen-rechts"])]
        : [("Vorderseite", ["vorne"]), ("Rückseite", ["hinten"])];

    /// <summary>Platzhalter füllen: {Name}, {Personen}, {Datum}, {Ort}, {AntwortBis}.</summary>
    public static string Fill(string text, Karte k, Gast? g)
    {
        var t = (text ?? "").Replace("{Datum}", k.Datum.Trim()).Replace("{Ort}", k.Ort.Trim()).Replace("{AntwortBis}", k.AntwortBis.Trim());
        return g is null ? t : t.Replace("{Name}", g.Name.Trim()).Replace("{Personen}", g.Personen.ToString(CultureInfo.InvariantCulture));
    }
    public static bool HasNamePlaceholder(Karte k) => Seiten(k).Any(s => k.Seite(s.Id).Texte.Any(t => t.Text.Contains("{Name}")));

    /// <summary>Für jede Person auf der Gästeliste (ohne Absagen) eine eigene Karte mit eingesetztem Namen.</summary>
    public static List<(Gast Gast, Karte Karte)> Serie(Karte k, bool auchAbgesagt = false)
    {
        if (k.Gaeste.Count == 0) throw new InvalidOperationException("Die Gästeliste ist leer – erst Gäste eintragen.");
        if (!HasNamePlaceholder(k)) throw new InvalidOperationException("Für Serienkarten braucht ein Text den Platzhalter {Name}, z. B. „Liebe(r) {Name},“.");
        var res = new List<(Gast, Karte)>();
        foreach (var g in k.Gaeste.Where(g => g.Name.Trim().Length > 0 && (auchAbgesagt || g.Status != "abgesagt")))
        {
            var c = k.Copy(); c.Gaeste = [];
            foreach (var (id, _) in Seiten(c)) foreach (var t in c.Seite(id).Texte) t.Text = Fill(t.Text, k, g);
            res.Add((g, c));
        }
        return res;
    }

    // ===================== Seite ↔ Zeichenfläche (T-0829a) =====================
    // Fläche, Miniaturen und Druck-PDF zeichnen dasselbe Vektor-Dokument. Einheit: 0,1 mm im Endformat der Seite.

    /// <summary>Einheiten der Zeichenfläche je Punkt Schriftgröße.</summary>
    public const double PtE = 254 / 72.0;
    const double RandE = 80;

    static readonly System.Collections.Concurrent.ConcurrentDictionary<(string, bool, bool), double> Oberlaenge = new();
    /// <summary>Abstand Oberkante → Grundlinie der Schrift gegenüber dem festen Maß des Vektor-Kerns; hält alte Karten im Druck genau an ihrer Stelle.</summary>
    static double Versatz(VShape s) => s.FontSize * (Oberlaenge.GetOrAdd((s.Font, s.Bold, s.Italic), _ =>
    {
        var m = VectorKit.FontOf(new VShape { Kind = "text", Font = s.Font, Bold = s.Bold, Italic = s.Italic, FontSize = 10, Wrap = true }).Metrics;
        return m.UnitsPerEm > 0 ? (double)m.Ascent / m.UnitsPerEm : VectorKit.TextBase;
    }) - VectorKit.TextBase);

    /// <summary>Kartenseite als Vektor-Dokument; mit Platzhaltern gefüllt gezeigt, der Originaltext bleibt in der Form stehen.</summary>
    public static VDoc SeiteDoc(Karte k, string page, Gast? g = null)
    {
        var f = Format(k.Format); var s = k.Seite(page); var bg = Bg(k, s);
        var d = new VDoc { W = f.W * 10, H = f.H * 10, Background = IsHex(bg) ? bg.Trim().ToUpperInvariant() : "#FFFFFF" };
        for (var i = 0; i < s.Texte.Count; i++)
        {
            var t = s.Texte[i];
            VShape v;
            if (t.IstForm) v = VectorKit.ShapeFrom((JsonObject)t.Form!.DeepClone());
            else
            {
                v = new VShape
                {
                    Kind = "text", Text = t.Text, Font = Schriften.Contains(t.Schrift) ? t.Schrift : "Arial", FontSize = Math.Clamp(t.Groesse, 4, 120) * PtE, Fill = IsHex(t.Farbe) ? t.Farbe.Trim() : "#1F2937",
                    Bold = t.Fett, Italic = t.Kursiv, Wrap = true, LineH = t.Zeilenabstand > 0 ? t.Zeilenabstand : 1.25, Anchor = t.Ausrichtung switch { "links" => "start", "rechts" => "end", _ => "middle" },
                    X = t.X is { } x ? x * d.W : RandE, W = t.Breite is { } b ? Math.Clamp(b * d.W, 20, 4 * d.W) : d.W - 2 * RandE,
                };
                v.H = v.FontSize * v.LineH;
                v.Y = (t.X is null ? Math.Clamp(t.Y, 0, 1) : Math.Clamp(t.Y, -1, 2)) * d.H + Versatz(v);
                v.Shown = Anzeige(t.Text, k, g);
                VectorKit.FitWrapped(v);
            }
            v.Id = t.Id; v.Rot = t.Drehung; v.Opacity = Math.Clamp(t.Deckkraft, 0, 1); v.Group = t.Gruppe; v.Locked = t.Gesperrt; v.Hidden = t.Ausgeblendet;
            if (v.Id.Length == 0 || d.Find(v.Id) is not null) { var n = i + 1; while (d.Find("e" + n) is not null || s.Texte.Any(x => x.Id == "e" + n)) n++; v.Id = "e" + n; }
            d.Shapes.Add(v);
        }
        return d;
    }

    /// <summary>Text mit eingesetzten Angaben; leer, wenn nichts einzusetzen ist.</summary>
    public static string Anzeige(string text, Karte k, Gast? g = null) { var f = Fill(text, k, g); return f == text ? "" : f; }

    /// <summary>Geändertes Vektor-Dokument zurück in die Kartenseite schreiben (Reihenfolge = Ebenen von unten nach oben).</summary>
    public static void SeiteSetzen(Karte k, string page, VDoc d)
    {
        var s = k.Seite(page); var list = new List<KartenText>();
        foreach (var v in d.Shapes)
        {
            var t = new KartenText { Id = v.Id, Drehung = Math.Round(v.Rot, 2), Deckkraft = Math.Round(v.Opacity, 3), Gruppe = v.Group, Gesperrt = v.Locked, Ausgeblendet = v.Hidden };
            if (v.Kind != "text")
            {
                var c = v.Clone(); c.Rot = 0; c.Opacity = 1; c.Group = ""; c.Locked = c.Hidden = false; c.Tracks = [];
                t.Art = "form"; t.Form = VectorKit.ShapeJson(c); t.Text = "";
            }
            else
            {
                var old = s.Texte.FirstOrDefault(x => x.Id == v.Id && x.Id.Length > 0);
                t.Text = v.Text; t.Groesse = Math.Round(Math.Clamp(v.FontSize * v.Scale / PtE, 4, 120), 2); t.Farbe = IsHex(v.Fill) ? v.Fill.ToUpperInvariant() : "#1F2937"; t.Fett = v.Bold; t.Kursiv = v.Italic;
                t.Schrift = old is not null && !Schriften.Contains(old.Schrift) && v.Font == "Arial" ? old.Schrift : v.Font;
                t.Ausrichtung = v.Anchor switch { "start" => "links", "end" => "rechts", _ => "mitte" };
                t.Zeilenabstand = Math.Abs(VectorKit.LineOf(v) - 1.25) < 0.001 ? 0 : Math.Round(VectorKit.LineOf(v), 3);
                t.Y = Math.Round((v.Y - Versatz(v)) / d.H, 5);
                var frei = Math.Abs(v.X - RandE) > 0.5 || Math.Abs(v.W - (d.W - 2 * RandE)) > 0.5 || t.Y is < 0 or > 1;
                if (frei) { t.X = Math.Round(v.X / d.W, 5); t.Breite = Math.Round(v.W / d.W, 5); }
            }
            list.Add(t);
        }
        s.Texte = list;
    }

    /// <summary>Format wechseln: Texte sitzen als Anteil der Seite und wandern mit, Formen und Bilder werden im Verhältnis angepasst.</summary>
    public static void FormatWechseln(Karte k, string neu)
    {
        var a = Format(k.Format); var b = Format(neu);
        if (a.Id == b.Id) return;
        double sx = b.W / a.W, sy = b.H / a.H, sc = Math.Min(sx, sy);
        foreach (var s in new[] { k.Vorne, k.InnenLinks, k.InnenRechts, k.Hinten })
            foreach (var t in s.Texte.Where(t => t.IstForm))
            {
                var v = VectorKit.ShapeFrom(t.Form!);
                // Rahmen über die ganze Seite folgen Breite und Höhe, alles andere behält sein Seitenverhältnis
                var voll = v.W > a.W * 10 * 0.8 && v.H > a.H * 10 * 0.8;
                double w = v.W * (voll ? sx : sc), h = v.H * (voll ? sy : sc), cx = v.Cx * sx, cy = v.Cy * sy;
                VectorKit.Resize(v, cx - w / 2, cy - h / 2, w, h);
                t.Form = VectorKit.ShapeJson(v);
            }
        k.Format = neu;
    }

    /// <summary>Hintergrundbild der Seite: sichtbarer Ausschnitt und Lage des ganzen Bildes in Zehntelmillimetern ab der linken oberen Ecke des Endformats.</summary>
    public static ((double X, double Y, double W, double H) Feld, (double X, double Y, double W, double H) Bild) Bildlage(Karte k, string page, double iw, double ih)
    {
        var f = Format(k.Format); var s = k.Seite(page); double w = f.W * 10, h = f.H * 10, b = Math.Clamp(k.Beschnitt, 0, 10) * 10;
        var panels = Boegen(k).First(x => x.Panels.Contains(page)).Panels; var i = Array.IndexOf(panels, page);
        double bl = i == 0 ? b : 0, br = i == panels.Length - 1 ? b : 0;
        var a = s.BildModus switch
        {
            "oben" => (X: -bl, Y: -b, W: w + bl + br, H: b + h * 0.55),
            "mitte" => (X: w * 0.15, Y: h * 0.15, W: w * 0.7, H: h * 0.5),
            _ => (X: -bl, Y: -b, W: w + bl + br, H: h + 2 * b),
        };
        double sx = a.W / Math.Max(1, iw), sy = a.H / Math.Max(1, ih), sc = s.BildModus == "mitte" ? Math.Min(sx, sy) : Math.Max(sx, sy);
        double dw = iw * sc, dh = ih * sc;
        return (a, (a.X + (a.W - dw) / 2, a.Y + (a.H - dh) / 2, dw, dh));
    }

    static string Bg(Karte k, KartenSeite s) => s.Hintergrund.Trim().Length > 0 ? s.Hintergrund : k.Hintergrund;

    static (double R, double G, double B) Rgb(string hex)
    {
        var h = (hex ?? "").Trim().TrimStart('#');
        if (h.Length != 6 || !int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v)) return (1, 1, 1);
        return (((v >> 16) & 255) / 255.0, ((v >> 8) & 255) / 255.0, (v & 255) / 255.0);
    }
    public static bool IsHex(string s) => (s ?? "").Trim() is { Length: 7 } t && t[0] == '#' && int.TryParse(t[1..], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _);
    static double Lum(string hex)
    {
        static double C(double c) => c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        var (r, g, b) = Rgb(hex); return 0.2126 * C(r) + 0.7152 * C(g) + 0.0722 * C(b);
    }
    /// <summary>Kontrast nach WCAG (1 bis 21).</summary>
    public static double Kontrast(string a, string b) { var (x, y) = (Lum(a), Lum(b)); return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05); }

    /// <summary>Prüfung vor dem Druck: Text zu klein oder unlesbar auf dem Hintergrund, Text am Rand, Bild zu klein für 300 dpi, fehlendes Bild, fehlende Angaben.</summary>
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> Breiten = new();
    /// <summary>Pixelbreite eines eingebetteten Bildes – gemerkt, denn die Prüfung läuft bei jeder Änderung und soll das Bild nicht jedes Mal ganz lesen.</summary>
    static int Breite(byte[] bytes)
    {
        var k = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)); if (Breiten.TryGetValue(k, out var w)) return w;
        using var ms = new MemoryStream(bytes); using var img = Sys.PdfOeffner.Bild(ms); if (Breiten.Count > 500) Breiten.Clear(); return Breiten[k] = img.PixelWidth;
    }

    public static List<CvFinding> Pruefen(Karte k)
    {
        var f = new List<CvFinding>(); var fmt = Format(k.Format);
        foreach (var (id, name) in Seiten(k))
        {
            var s = k.Seite(id); var doc = SeiteDoc(k, id);
            foreach (var (v, i) in doc.Shapes.Select((v, i) => (v, i)).Where(x => x.v.Kind == "image" && !x.v.Hidden))
            {
                if (VectorKit.DataUri(v.Image) is not { } bytes) { f.Add(new(true, name, "Ein Bild auf der Karte fehlt – neu einfügen.")); continue; }
                try { var dpi = Breite(bytes) / (v.W / 254); if (dpi < 150) f.Add(new(false, name, $"Ein eingesetztes Bild hat für diese Größe nur etwa {dpi:0} dpi – im Druck wirkt es unscharf (gut ab 300 dpi).")); }
                catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or NotSupportedException) { f.Add(new(true, name, "Ein Bild auf der Karte lässt sich nicht lesen – bitte löschen und neu einsetzen.") { Luecke = true }); }
            }
            foreach (var (t, nr) in s.Texte.Select((t, i) => (t, i)).Where(x => !x.t.IstForm && !x.t.Ausgeblendet && x.t.Text.Trim().Length > 0))
            {
                var kasten = VectorKit.Bounds(doc.Shapes[nr]);
                var aufFlaeche = doc.Shapes.Take(nr).Any(v => !v.Hidden && v.Kind != "text" && (v.Kind == "image" || v.Fill.Length > 0) && VectorKit.Bounds(v) is var b && b.X < kasten.X + kasten.W && b.X + b.W > kasten.X && b.Y < kasten.Y + kasten.H && b.Y + b.H > kasten.Y);
                var first = t.Text.Trim().Split('\n')[0];
                if (t.Groesse < 7) f.Add(new(false, name, $"„{first}“ ist mit {t.Groesse:0} pt sehr klein – im Druck ab 8 pt gut lesbar."));
                if (s.Bild.Length == 0 && !aufFlaeche && Kontrast(t.Farbe, Bg(k, s)) < 3) f.Add(new(false, name, $"„{first}“ hebt sich kaum vom Hintergrund ab – dunklere oder hellere Schrift wählen."));
                if (t.Y is < 0.03 or > 0.92 || kasten.Y + kasten.H > doc.H - 20 || t.X is not null && (kasten.X < 20 || kasten.X + kasten.W > doc.W - 20)) f.Add(new(false, name, $"„{first}“ steht sehr nah am Rand – beim Schneiden kann er angeschnitten werden."));
                var gesetzt = Anzeige(t.Text, k) is { Length: > 0 } ein ? ein : t.Text; CvCheck.Zeichen(f, [gesetzt], doc.Shapes[nr].Font, name);
                if (Sys.Schriftsatz.HatEmoji([gesetzt], doc.Shapes[nr].Font)) f.Add(new(false, name, $"„{first}“: Emojis werden im Druck einfarbig."));
                if (!Schriften.Contains(t.Schrift)) f.Add(new(false, name, $"Schrift „{t.Schrift}“ ist nicht in der Liste – im PDF wird ersatzweise Arial genommen."));
            }
            if (s.Bild.Length > 0)
            {
                if (Dokumentdatei.Grund(s.Bild, Business.SichererPfad.BildEndungen, out var datei) is { } grund) { f.Add(new(true, name, $"Das Bild „{Path.GetFileName(s.Bild)}“ wird nicht geöffnet: {grund}") { Luecke = true }); continue; }
                if (!File.Exists(datei)) { f.Add(new(true, name, $"Das Bild „{Path.GetFileName(s.Bild)}“ fehlt – neu einfügen.") { Luecke = true }); continue; }
                if (CvSatz.BildMass(s.Bild) is not { W: > 0 and var pixel }) f.Add(new(true, name, $"Das Bild „{Path.GetFileName(s.Bild)}“ lässt sich nicht lesen – ein anderes JPG oder PNG wählen.") { Luecke = true });
                else
                {
                    var wmm = s.BildModus == "mitte" ? fmt.W * 0.7 : fmt.W + (s.BildModus == "fuellen" ? 2 * k.Beschnitt : 0);
                    var dpi = pixel / (wmm / 25.4);
                    if (dpi < 150) f.Add(new(false, name, $"Das Bild hat für diese Größe nur etwa {dpi:0} dpi – im Druck wirkt es unscharf (gut ab 300 dpi)."));
                }
            }
        }
        var all = string.Join("\n", Seiten(k).SelectMany(s => k.Seite(s.Id).Texte.Select(t => t.Text)));
        if (all.Contains("{Datum}") && k.Datum.Trim().Length == 0) f.Add(new(true, "Angaben", "Die Karte nennt {Datum}, aber das Datum ist leer."));
        if (all.Contains("{Ort}") && k.Ort.Trim().Length == 0) f.Add(new(true, "Angaben", "Die Karte nennt {Ort}, aber der Ort ist leer."));
        if (all.Contains("{AntwortBis}") && k.AntwortBis.Trim().Length == 0) f.Add(new(true, "Angaben", "Die Karte nennt {AntwortBis}, aber „Antwort bis“ ist leer."));
        if (!fmt.Klapp && (k.InnenLinks.Texte.Count > 0 || k.InnenRechts.Texte.Count > 0 || k.InnenLinks.Bild.Length > 0 || k.InnenRechts.Bild.Length > 0))
            f.Add(new(false, "Format", "Eine Postkarte hat keine Innenseiten – deren Texte und Bilder werden nicht gedruckt. Auf die Rückseite übertragen oder Klappkarte wählen."));
        if (k.Beschnitt is < 0 or > 10) f.Add(new(true, "Druck", "Der Beschnitt muss zwischen 0 und 10 mm liegen (üblich sind 3 mm)."));
        return f;
    }
}

/// <summary>Vorlagen für Geburtstag, Hochzeit, Einladung, Danke und Weihnachten – eigene Gestaltung (Farben, Schriften, Texte), keine fremden Grafiken.</summary>
public static class KartenVorlagen
{
    public static readonly (string Id, string Name, string Hint)[] Alle =
    [
        ("geburtstag", "Geburtstag", "Warme Farben, Schreibschrift"),
        ("hochzeit", "Hochzeit", "Creme und Gold, mit Antwort bis"),
        ("einladung", "Einladung zur Feier", "Dunkel mit Gelb – Datum, Ort, Antwort"),
        ("danke", "Danke", "Frisches Grün, persönlich mit Namen"),
        ("weihnachten", "Weihnachten", "Dunkelrot und Gold"),
    ];

    static KartenText T(string text, double y, double pt, string font, string color, bool bold = false, bool italic = false, string align = "mitte") =>
        new() { Text = text, Y = y, Groesse = pt, Schrift = font, Farbe = color, Fett = bold, Kursiv = italic, Ausrichtung = align };

    public static Karte Neu(string id, string format = "a6")
    {
        KartenKit.Format(format);
        var k = new Karte { Format = format, Anlass = id };
        var post = !KartenKit.Format(format).Klapp;
        switch (id)
        {
            case "geburtstag":
                k.Hintergrund = "#FFF4E0"; k.Akzent = "#E8590C";
                k.Vorne.Texte = [T("Alles Gute", 0.30, 30, "Segoe Script", "#E8590C", true), T("zum Geburtstag!", 0.48, 20, "Georgia", "#7C2D12")];
                k.InnenRechts.Texte = [T("Liebe(r) {Name},", 0.22, 14, "Segoe Script", "#7C2D12"), T("zu deinem Geburtstag wünsche ich dir Gesundheit, viel Freude und ein wunderbares neues Lebensjahr.", 0.36, 11.5, "Georgia", "#1F2937")];
                k.Hinten.Texte = [T("Mit herzlichen Grüßen", 0.8, 9, "Georgia", "#7C2D12")];
                break;
            case "hochzeit":
                k.Hintergrund = "#FBF8F3"; k.Akzent = "#B08D57"; k.Datum = "12.06.2027"; k.Ort = "Gut Beispielhof, Musterstadt"; k.AntwortBis = "01.05.2027";
                k.Vorne.Texte = [T("Wir heiraten", 0.32, 28, "Segoe Script", "#8A6A35"), T("{Datum}", 0.52, 14, "Georgia", "#5B4636")];
                k.InnenLinks.Texte = [T("Liebe(r) {Name},", 0.3, 15, "Segoe Script", "#8A6A35")];
                k.InnenRechts.Texte = [T("wir laden dich herzlich zu unserer Hochzeit ein.", 0.2, 12, "Georgia", "#1F2937", italic: true),
                    T("am {Datum}\n{Ort}", 0.42, 12, "Georgia", "#5B4636", true), T("Bitte gib uns bis {AntwortBis} Bescheid, ob du kommst.", 0.7, 10, "Georgia", "#5B4636")];
                break;
            case "einladung":
                k.Hintergrund = "#1E293B"; k.Akzent = "#FACC15"; k.Datum = "Samstag, 20.03.2027, 19 Uhr"; k.Ort = "Gemeindesaal Musterstadt"; k.AntwortBis = "10.03.2027";
                k.Vorne.Texte = [T("Einladung", 0.30, 30, "Bahnschrift", "#FACC15", true), T("Wir feiern – und du bist dabei!", 0.52, 13, "Bahnschrift", "#F8FAFC")];
                k.InnenRechts.Hintergrund = "#FFFFFF";
                k.InnenRechts.Texte = [T("Hallo {Name},", 0.18, 14, "Bahnschrift", "#1E293B", true), T("wann: {Datum}\nwo: {Ort}", 0.34, 12, "Bahnschrift", "#1E293B"),
                    T("Bitte sag bis {AntwortBis} zu oder ab.", 0.66, 10.5, "Bahnschrift", "#475569")];
                break;
            case "danke":
                k.Hintergrund = "#F0FDF4"; k.Akzent = "#15803D";
                k.Vorne.Texte = [T("Danke!", 0.36, 36, "Segoe Script", "#15803D", true)];
                k.InnenRechts.Texte = [T("Liebe(r) {Name},", 0.22, 14, "Segoe Script", "#166534"), T("vielen Dank, dass du an mich gedacht hast. Ich habe mich sehr gefreut!", 0.36, 11.5, "Georgia", "#1F2937")];
                break;
            case "weihnachten":
                k.Hintergrund = "#7F1D1D"; k.Akzent = "#FDE68A";
                k.Vorne.Texte = [T("Frohe", 0.28, 26, "Segoe Script", "#FDE68A"), T("Weihnachten", 0.42, 30, "Georgia", "#FDE68A", true)];
                k.InnenRechts.Hintergrund = "#FFFBEB";
                k.InnenRechts.Texte = [T("Liebe(r) {Name},", 0.22, 14, "Segoe Script", "#7F1D1D"), T("wir wünschen dir ein friedliches Weihnachtsfest und ein gesundes neues Jahr.", 0.36, 11.5, "Georgia", "#1F2937")];
                break;
            default: throw new ArgumentException("Unbekannte Vorlage: " + id);
        }
        if (post)
        {
            // Postkarte: Innentexte wandern auf die Rückseite
            if (k.InnenRechts.Texte.Count > 0 || k.InnenLinks.Texte.Count > 0)
            {
                k.Hinten.Hintergrund = k.InnenRechts.Hintergrund;
                k.Hinten.Texte = [.. k.InnenLinks.Texte, .. k.InnenRechts.Texte];
                k.InnenLinks = new(); k.InnenRechts = new();
            }
        }
        return k;
    }

    /// <summary>Andere Vorlage auf eine bestehende Karte: Gestaltung neu, Format, Gäste, Angaben und Druckeinstellungen bleiben.</summary>
    public static Karte Anwenden(Karte k, string id)
    {
        var n = Neu(id, k.Format);
        if (k.Datum.Trim().Length > 0) n.Datum = k.Datum;
        if (k.Ort.Trim().Length > 0) n.Ort = k.Ort;
        if (k.AntwortBis.Trim().Length > 0) n.AntwortBis = k.AntwortBis;
        n.Gaeste = k.Gaeste; n.Beschnitt = k.Beschnitt; n.Marken = k.Marken; n.Umschlag = k.Umschlag; n.Absender = k.Absender;
        return n;
    }
}

/// <summary>T-0829a (KA-13): eigene Rahmen und Ornamente aus Pfaden – frei umfärbbar, scharf in jeder Größe, keine fremden Grafiken.</summary>
public static class KartenZier
{
    public static readonly (string Id, string Name)[] Alle =
        [("rahmen", "Rahmen"), ("doppelrahmen", "Doppelrahmen"), ("ecken", "Schmuckecken"), ("zweig", "Zweig"), ("herz", "Herz"), ("trenner", "Zierlinie"), ("flocke", "Schneeflocke"), ("konfetti", "Konfetti")];

    /// <summary>Formen des Ornaments für eine Seite von <paramref name="w"/> × <paramref name="h"/> Einheiten (0,1 mm); mehrteilige sind gruppiert. Rahmen gehören nach unten, alles andere nach oben.</summary>
    public static List<VShape> Neu(string id, double w, double h, string farbe)
    {
        var res = new List<VShape>(); var n = 0; var key = Guid.NewGuid().ToString("N")[..6];
        VShape Add(VShape s) { s.Id = $"{id}-{key}-{++n}"; s.Name = Alle.First(a => a.Id == id).Name; res.Add(s); return s; }
        void Rahmen(double rand, double dicke) => Add(new VShape { Kind = "rect", X = rand, Y = rand, W = w - 2 * rand, H = h - 2 * rand, Fill = "", Stroke = farbe, StrokeW = dicke });
        void Pfad(bool zu, double dicke, params VNode[] p) { var s = new VShape { Kind = "path", X = 0, Y = 0, W = 1, H = 1, Closed = zu, Nodes = [.. p], Fill = zu ? farbe : "", Stroke = zu ? "" : farbe, StrokeW = zu ? 0 : dicke }; Add(s); VectorKit.Normalize(s); }
        static VNode C(double x, double y) => VNode.Corner(x, y);
        double mx = w / 2, my = h / 2, g = Math.Min(w, h);
        switch (id)
        {
            case "rahmen": Rahmen(60, 6); break;
            case "doppelrahmen": Rahmen(50, 10); Rahmen(72, 3); break;
            case "ecken":
                foreach (var (x, y, sx, sy) in new[] { (60.0, 60.0, 1, 1), (w - 60, 60.0, -1, 1), (w - 60, h - 60, -1, -1), (60.0, h - 60, 1, -1) })
                {
                    var l = g * 0.17;
                    Pfad(false, 6, C(x, y + sy * l), C(x, y), C(x + sx * l, y));
                    Pfad(false, 4, new(x + sx * 18, y + sy * l * 0.75, x + sx * 18, y + sy * l * 0.75, x + sx * 18, y + sy * l * 0.3), new(x + sx * l * 0.75, y + sy * 18, x + sx * l * 0.3, y + sy * 18, x + sx * l * 0.75, y + sy * 18));
                }
                break;
            case "zweig":
            {
                var l = g * 0.55; var x0 = mx - l / 2;
                Pfad(false, 5, new(x0, my, x0, my, x0 + l / 3, my - l * 0.09), new(x0 + l, my, x0 + l * 2 / 3, my + l * 0.09, x0 + l, my));
                for (var i = 1; i < 8; i++)
                {
                    var t = i / 8.0; var x = x0 + l * t; var y = my - l * 0.052 * Math.Sin(2 * Math.PI * t); var up = i % 2 == 0 ? -1 : 1; var b = l * 0.12;
                    Pfad(true, 0, new(x, y, x + b * 0.45, y + up * b * 0.05, x, y + up * b * 0.55), new(x + b * 0.75, y + up * b, x + b * 0.2, y + up * b, x + b * 0.85, y + up * b * 0.45));
                }
                break;
            }
            case "herz":
            {
                var r = g * 0.11; var y = my - r * 0.5;
                Pfad(true, 0, new(mx, y, mx - r * 0.25, y - r * 0.75, mx + r * 0.25, y - r * 0.75), new(mx + r * 1.2, y + r * 0.1, mx + r * 1.2, y - r * 0.7, mx + r * 1.2, y + r * 0.85), new(mx, y + r * 1.75, mx + r * 0.35, y + r * 1.35, mx - r * 0.35, y + r * 1.35), new(mx - r * 1.2, y + r * 0.1, mx - r * 1.2, y + r * 0.85, mx - r * 1.2, y - r * 0.7));
                break;
            }
            case "trenner":
            {
                var l = w * 0.26; var r = g * 0.018;
                Pfad(false, 4, C(mx - r * 2.2 - l, my), C(mx - r * 2.2, my)); Pfad(false, 4, C(mx + r * 2.2, my), C(mx + r * 2.2 + l, my));
                Pfad(true, 0, C(mx, my - r), C(mx + r, my), C(mx, my + r), C(mx - r, my));
                break;
            }
            case "flocke":
            {
                var r = g * 0.12;
                for (var i = 0; i < 6; i++)
                {
                    var a = i * Math.PI / 3; (double, double) P(double d, double off) => (mx + d * Math.Cos(a) - off * Math.Sin(a), my + d * Math.Sin(a) + off * Math.Cos(a));
                    VNode N((double X, double Y) p) => C(p.X, p.Y);
                    Pfad(false, 6, C(mx, my), N(P(r, 0)));
                    Pfad(false, 5, N(P(r * 0.82, r * 0.22)), N(P(r * 0.6, 0)), N(P(r * 0.82, -r * 0.22)));
                }
                break;
            }
            case "konfetti":
            {
                // feste Streuung statt Zufall: dieselbe Karte sieht immer gleich aus
                string[] farben = [farbe, "#F5C542", "#5FA8D3", "#E0607E", "#6BBF8A"];
                for (var i = 0; i < 26; i++)
                {
                    double x = w * (0.06 + 0.88 * (i * 0.754878 % 1)), y = h * (0.03 + 0.2 * (i * 0.569840 % 1)), r = g * (0.012 + 0.008 * (i % 3));
                    Add(i % 2 == 0 ? new VShape { Kind = "ellipse", X = x - r / 2, Y = y - r / 2, W = r, H = r, Fill = farben[i % farben.Length] } : new VShape { Kind = "rect", X = x - r / 2, Y = y - r / 4, W = r * 1.4, H = r * 0.55, Rot = i * 47 % 180, Fill = farben[i % farben.Length] });
                }
                break;
            }
            default: throw new ArgumentException("Unbekanntes Ornament: " + id);
        }
        if (res.Count > 1) foreach (var s in res) s.Group = "gruppe-" + key;
        return res;
    }
}

/// <summary>Gästeliste mit Zu- und Absagen, Zählung, CSV hin und zurück.</summary>
public static class Gaeste
{
    public static readonly (string Id, string Name)[] Status = [("offen", "Offen"), ("zugesagt", "Zugesagt"), ("vielleicht", "Vielleicht"), ("abgesagt", "Abgesagt")];
    public static string StatusName(string id) => Status.FirstOrDefault(s => s.Id == id).Name ?? id;
    public static string ParseStatus(string s) => (s ?? "").Trim().ToLowerInvariant() switch
    {
        "ja" or "zugesagt" or "zusage" or "kommt" or "yes" => "zugesagt",
        "nein" or "abgesagt" or "absage" or "kommt nicht" or "no" => "abgesagt",
        "vielleicht" or "unsicher" or "maybe" => "vielleicht",
        _ => "offen",
    };

    public sealed record Stand(int Eingeladen, int Zusagen, int Absagen, int Vielleicht, int Offen, int PersonenZugesagt, int PersonenMoeglich);
    public static Stand Zaehlen(IEnumerable<Gast> list)
    {
        var l = list.ToList();
        return new(l.Count, l.Count(g => g.Status == "zugesagt"), l.Count(g => g.Status == "abgesagt"), l.Count(g => g.Status == "vielleicht"), l.Count(g => g.Status == "offen"),
            l.Where(g => g.Status == "zugesagt").Sum(g => Math.Max(1, g.Personen)), l.Where(g => g.Status is "zugesagt" or "vielleicht" or "offen").Sum(g => Math.Max(1, g.Personen)));
    }

    /// <summary>Schnell eintragen: eine Person je Zeile, z. B. „Familie Muster, 4“ oder „Erika Muster; erika@example.org“.</summary>
    public static List<Gast> ParseLines(string text)
    {
        var res = new List<Gast>();
        foreach (var raw in (text ?? "").Replace("\r", "").Split('\n'))
        {
            var parts = raw.Split([',', ';'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) continue;
            var g = new Gast { Id = "g" + Guid.NewGuid().ToString("N")[..8], Name = parts[0] };
            foreach (var p in parts.Skip(1))
            {
                if (int.TryParse(p, out var n) && n is >= 1 and <= 50) g.Personen = n;
                else if (p.Contains('@')) g.Email = p;
                else if (ParseStatus(p) != "offen") g.Status = ParseStatus(p);
                else g.Gruppe = p;
            }
            res.Add(g);
        }
        return res;
    }

    // T-0829a2: Namen und Notizen kommen auch von Gästen – kein Text wird in der Tabelle zur Formel (FromCsv nimmt das Entschärfen zurück)
    static string Q(string s) => Business.ExportZelle.Csv(s);
    public static string Csv(IEnumerable<Gast> list)
    {
        var sb = new StringBuilder("Name;E-Mail;Gruppe;Personen;Antwort;Essen;Notiz;Anschrift\r\n");
        foreach (var g in list) sb.Append(string.Join(";", Q(g.Name), Q(g.Email), Q(g.Gruppe), g.Personen.ToString(CultureInfo.InvariantCulture), Q(StatusName(g.Status)), Q(g.Essen), Q(g.Notiz), Q(g.Anschrift.Replace("\r", "").Replace("\n", ", ")))).Append("\r\n");
        return sb.ToString();
    }

    /// <summary>Zeilen mit Feldern; in Anführungszeichen darf ein Feld Trenner und Zeilenumbrüche enthalten. Fehlt das schließende Zeichen, endet das Feld mit seiner Zeile.</summary>
    static List<List<string>> Zeilen(string text, char sep)
    {
        var res = new List<List<string>>(); var zeile = new List<string>(); var cur = new StringBuilder(); var offen = -1; // Stelle des öffnenden Zeichens
        for (var i = 0; i <= text.Length; i++)
        {
            var c = i < text.Length ? text[i] : '\n';
            if (offen >= 0 && i == text.Length) { i = offen; offen = -2; cur.Clear(); continue; } // nie geschlossen: dieses Feld noch einmal, jetzt bis zum Zeilenende
            if (offen >= 0) { if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { cur.Append('"'); i++; } else if (c == '"') offen = -1; else cur.Append(c); }
            else if (c == '"' && cur.Length == 0 && offen == -1) offen = i;
            else if (c == sep || c == '\n') { zeile.Add(cur.ToString()); cur.Clear(); if (c == '\n') { if (zeile.Any(f => f.Trim().Length > 0)) res.Add(zeile); zeile = []; if (offen == -2) offen = -1; } }
            else cur.Append(c);
        }
        return res;
    }

    /// <summary>CSV lesen (Trenner ; oder , – erste Zeile mit Spaltennamen; „Name“ ist Pflicht).</summary>
    public static List<Gast> FromCsv(string text)
    {
        var t = (text ?? "").TrimStart('﻿').Replace("\r\n", "\n").Replace('\r', '\n').TrimStart('\n');
        if (t.Trim().Length == 0) return [];
        var erste = t.Split('\n', 2)[0]; var zeilen = Zeilen(t, erste.Count(c => c == ';') >= erste.Count(c => c == ',') ? ';' : ',');
        var head = zeilen[0].Select(h => h.Trim().ToLowerInvariant()).ToList();
        int Col(params string[] names) => head.FindIndex(h => names.Contains(h));
        var cName = Col("name", "gast", "vorname nachname"); if (cName < 0) throw new InvalidDataException("In der ersten Zeile fehlt die Spalte „Name“.");
        int cMail = Col("e-mail", "email", "mail"), cGrp = Col("gruppe", "tisch"), cN = Col("personen", "anzahl"), cSt = Col("antwort", "status", "rsvp"), cEss = Col("essen", "menü", "menu"), cNote = Col("notiz", "bemerkung"), cAdr = Col("anschrift", "adresse");
        string At(List<string> f, int i) => i >= 0 && i < f.Count ? Business.ExportZelle.Zurueck(f[i].Trim()) : "";
        var res = new List<Gast>();
        foreach (var f in zeilen.Skip(1))
        {
            if (At(f, cName).Length == 0) continue;
            res.Add(new Gast { Id = "g" + Guid.NewGuid().ToString("N")[..8], Name = At(f, cName), Email = At(f, cMail), Gruppe = At(f, cGrp), Personen = int.TryParse(At(f, cN), out var n) && n >= 1 ? n : 1,
                Status = ParseStatus(At(f, cSt)), Essen = At(f, cEss), Notiz = At(f, cNote), Anschrift = At(f, cAdr).Replace(", ", "\n") });
        }
        return res;
    }
}

/// <summary>Druck-PDF: je Druckbogen eine Seite mit Beschnitt (Hintergrund und Bilder laufen hinaus), Schnittmarken an den Ecken, Falzmarke an der Mitte,
/// TrimBox/BleedBox für die Druckerei. Gezeichnet mit PDFsharp (MIT).</summary>
public static class KartenPdf
{
    const double Mm = 72 / 25.4;
    /// <summary>Rand außerhalb des Beschnitts für die Marken (mm).</summary>
    public const double Slug = 10;

    static XColor C(string hex)
    {
        var h = (hex ?? "").Trim().TrimStart('#');
        return h.Length == 6 && int.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v) ? XColor.FromArgb((v >> 16) & 255, (v >> 8) & 255, v & 255) : XColors.White;
    }

    /// <summary>Seitengröße eines Bogens in mm (Endformat + Beschnitt + Markenrand).</summary>
    public static (double W, double H) PageSize(Karte k)
    {
        var f = KartenKit.Format(k.Format); var o = k.Beschnitt + (k.Marken ? Slug : 0);
        return (f.FlatW + 2 * o, f.H + 2 * o);
    }

    /// <summary>Eine Karte (oder eine Serie, je Gast ein Satz Bögen) in ein PDF. Gibt die Seitenzahl zurück.</summary>
    public static int Write(Karte k, string path, Gast? gast = null) => Write([(gast, k)], k, path);
    public static int WriteSerie(Karte k, string path) => Write([.. KartenKit.Serie(k).Select(x => ((Gast?)x.Gast, x.Karte))], k, path);

    static int Write(IReadOnlyList<(Gast? Gast, Karte Karte)> cards, Karte master, string path)
    {
        if (master.Beschnitt is < 0 or > 10) throw new ArgumentException("Der Beschnitt muss zwischen 0 und 10 mm liegen.");
        Sys.PdfTools.EnsureFonts();
        foreach (var (gast, k) in cards) // auch Namen aus der Gästeliste: lieber gar kein PDF als eins mit Kästchen oder verdrehter Schrift
            foreach (var v in KartenKit.Boegen(k).SelectMany(b => b.Item2).SelectMany(p => KartenKit.SeiteDoc(k, p, gast).Shapes).Where(v => v.Kind == "text" && !v.Hidden)) Druckbar(VectorKit.Lines(v), v.Font, gast);
        using var doc = new PdfDocument(); doc.Info.Title = "Karte – " + master.Anlass;
        foreach (var (gast, k) in cards)
        {
            var f = KartenKit.Format(k.Format); var b = k.Beschnitt; var o = b + (k.Marken ? Slug : 0);
            var (pw, ph) = PageSize(k);
            foreach (var (_, panels) in KartenKit.Boegen(k))
            {
                var page = doc.AddPage(); page.Width = XUnit.FromMillimeter(pw); page.Height = XUnit.FromMillimeter(ph);
                page.TrimBox = new PdfRectangle(new XRect(o * Mm, o * Mm, f.FlatW * Mm, f.H * Mm));
                page.BleedBox = new PdfRectangle(new XRect((o - b) * Mm, (o - b) * Mm, (f.FlatW + 2 * b) * Mm, (f.H + 2 * b) * Mm));
                using var g = XGraphics.FromPdfPage(page);
                for (var i = 0; i < panels.Length; i++)
                {
                    var s = k.Seite(panels[i]);
                    // Feld der Seite im Endformat, außen um den Beschnitt erweitert
                    double x0 = o + i * f.W, y0 = o, w = f.W, h = f.H;
                    double bx0 = x0 - (i == 0 ? b : 0), bx1 = x0 + w + (i == panels.Length - 1 ? b : 0);
                    var bleed = new XRect(bx0 * Mm, (y0 - b) * Mm, (bx1 - bx0) * Mm, (h + 2 * b) * Mm);
                    g.DrawRectangle(new XSolidBrush(C(s.Hintergrund.Trim().Length > 0 ? s.Hintergrund : k.Hintergrund)), bleed);
                    if (s.Bild.Length > 0 && Dokumentdatei.Bild(s.Bild) is { } datei && File.Exists(datei)) Image(g, k, panels[i], datei, x0, y0);
                    // Texte, Formen und freie Bilder: dasselbe Dokument wie auf der Arbeitsfläche, am Beschnitt abgeschnitten
                    var d = KartenKit.SeiteDoc(k, panels[i], gast); d.Background = "transparent";
                    var state = g.Save();
                    g.IntersectClip(bleed); g.TranslateTransform(x0 * Mm, y0 * Mm); g.ScaleTransform(Mm / 10);
                    VectorKit.Draw(g, d);
                    g.Restore(state);
                }
                if (k.Marken) Marks(g, f, o, b, panels.Length > 1);
            }
        }
        var n = doc.PageCount;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        doc.Save(path);
        return n;
    }

    static void Druckbar(IReadOnlyCollection<string> texte, string schrift, Gast? gast)
    {
        var f = new List<CvFinding>(); CvCheck.Zeichen(f, texte, schrift, ""); if (f.Count > 0) throw new InvalidDataException("Noch nicht ausgegeben: " + (gast is null ? "" : $"„{gast.Name.Trim()}“: ") + f[0].Text);
    }

    static void Image(XGraphics g, Karte k, string page, string datei, double x0, double y0)
    {
        try
        {
            using var img = Sys.PdfOeffner.Bild(datei);
            var (a, b) = KartenKit.Bildlage(k, page, img.PixelWidth, img.PixelHeight);
            XRect R((double X, double Y, double W, double H) r) => new((x0 + r.X / 10) * Mm, (y0 + r.Y / 10) * Mm, r.W / 10 * Mm, r.H / 10 * Mm);
            var state = g.Save();
            g.IntersectClip(R(a)); g.DrawImage(img, R(b));
            g.Restore(state);
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or ArgumentException or NotSupportedException) { }
    }

    /// <summary>Umschläge für alle Gäste ohne Absage: Absender oben links, Name und Anschrift im Lesefeld rechts unten. Gibt die Seitenzahl zurück.</summary>
    public static int WriteUmschlaege(Karte k, string path)
    {
        var gaeste = k.Gaeste.Where(g => g.Name.Trim().Length > 0 && g.Status != "abgesagt").ToList();
        if (gaeste.Count == 0) throw new InvalidOperationException("Für Umschläge braucht es Gäste – erst die Gästeliste füllen.");
        var f = KartenKit.Umschlag(k); Sys.PdfTools.EnsureFonts();
        using var doc = new PdfDocument(); doc.Info.Title = "Umschläge – " + f.Name;
        var klein = new XFont("Arial", 8); var gross = new XFont("Arial", 12);
        foreach (var gast in gaeste) Druckbar([k.Absender, gast.Name, gast.Anschrift], "Arial", gast);
        static IEnumerable<string> Zeilen(string t) => Sys.Schriftsatz.Setzbar(t.Replace("\r", "")).Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
        foreach (var gast in gaeste)
        {
            var page = doc.AddPage(); page.Width = XUnit.FromMillimeter(f.W); page.Height = XUnit.FromMillimeter(f.H);
            using var g = XGraphics.FromPdfPage(page);
            var y = 10.0;
            foreach (var l in Zeilen(k.Absender)) { Sys.Schriftsatz.Zeichne(g, l, klein, XBrushes.Black, 10 * Mm, (y + SatzPdf.Anstieg(klein)) * Mm); y += 3.8; }
            var x = f.W * 0.5; y = f.H * 0.52;
            foreach (var l in Zeilen(gast.Name + "\n" + gast.Anschrift)) { Sys.Schriftsatz.Zeichne(g, l, gross, XBrushes.Black, x * Mm, (y + SatzPdf.Anstieg(gross)) * Mm); y += 6; }
        }
        var n = doc.PageCount;
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        doc.Save(path);
        return n;
    }

    /// <summary>Schnittmarken an den vier Ecken des Endformats (außerhalb des Beschnitts) und Falzmarke (gestrichelt) oben und unten an der Mitte.</summary>
    static void Marks(XGraphics g, KartenFormat f, double o, double b, bool fold)
    {
        var pen = new XPen(XColors.Black, 0.25 * Mm); var len = Slug - 3;
        double l = o, r = o + f.FlatW, t = o, btm = o + f.H; var gap = b + 1;
        foreach (var x in new[] { l, r })
        {
            g.DrawLine(pen, x * Mm, (t - gap) * Mm, x * Mm, (t - gap - len) * Mm);
            g.DrawLine(pen, x * Mm, (btm + gap) * Mm, x * Mm, (btm + gap + len) * Mm);
        }
        foreach (var y in new[] { t, btm })
        {
            g.DrawLine(pen, (l - gap) * Mm, y * Mm, (l - gap - len) * Mm, y * Mm);
            g.DrawLine(pen, (r + gap) * Mm, y * Mm, (r + gap + len) * Mm, y * Mm);
        }
        if (fold)
        {
            var dash = new XPen(XColors.Black, 0.25 * Mm) { DashStyle = XDashStyle.Dash }; var x = o + f.W;
            g.DrawLine(dash, x * Mm, (t - gap) * Mm, x * Mm, (t - gap - len) * Mm);
            g.DrawLine(dash, x * Mm, (btm + gap) * Mm, x * Mm, (btm + gap + len) * Mm);
        }
    }
}
