using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.AcroForms;
using PdfSharp.Pdf.Advanced;
using PdfSharp.Pdf.IO;
using Trendo.Core.Kreativ;

namespace Trendo.Core.Sys;

/// <summary>Formularfeld mit allem, was das Ausfüllen braucht: Art (Text, Ankreuzfeld, Auswahl, Liste, Optionsfeld, Unterschrift, Knopf), Wert,
/// Pflicht, schreibgeschützt, Auswahlmöglichkeiten, Lage (Seite 0-basiert, Punkte von links/oben), Hinweistext (/TU), Höchstlänge, mehrzeilig.</summary>
public sealed record FormField(string Name, string Kind, string Value, bool Required, bool ReadOnly, IReadOnlyList<string> Options,
    int Page, double X, double YTop, double W, double H, string Label = "", int MaxLength = 0, bool Multiline = false);

/// <summary>Neues Formularfeld (für „Formular vorbereiten“ und Tests): Art „text“, „haken“, „auswahl“ oder „optionen“.</summary>
public sealed record FormFieldSpec(string Name, string Kind, int Page, double X, double YTop, double W, double H, bool Required = false, IReadOnlyList<string>? Options = null, string Label = "");

/// <summary>Etwas frei auf die Seite setzen – für Formulare ohne Felder: „text“, „datum“, „haken“, „kreuz“ oder „bild“ (Unterschrift).
/// Lage in Punkten von links/oben; <paramref name="Size"/> = Schriftgröße bzw. Kantenlänge, <paramref name="W"/> = Bildbreite.</summary>
public sealed record FormOverlay(string Kind, int Page, double X, double YTop, string Text = "", double Size = 11, string? Image = null, double W = 150);

public sealed record FormFillResult(int Filled, IReadOnlyList<string> Unknown, IReadOnlyList<string> MissingRequired, int Overlays, bool Flattened);

/// <summary>STUDIO-FORMS-01 Formulare ausfüllen (T-0672): AcroForm-Felder lesen und füllen (Text, Ankreuzfeld, Auswahl, Liste, Optionsfeld),
/// frei setzen für Formulare ohne Felder, Unterschrift als Bild, Datum und Häkchen, Pflichtfeld-Prüfung und Glätten beim Export.
/// Clean-Room nach dem Bedienkonzept von Adobe Fill &amp; Sign, Xodo und PDF-XChange – mit PDFsharp 6.2.4 (MIT). Das Original bleibt immer unverändert.</summary>
public static class PdfFormular
{
    static PdfFormular() => PdfTools.EnsureFonts();

    static IEnumerable<PdfAcroField> Terminal(PdfAcroField.PdfAcroFieldCollection fields)
    {
        for (var i = 0; i < fields.Count; i++)
        {
            var f = fields[i];
            // Optionsfelder und mehrfach sichtbare Ankreuzfelder haben Widgets als Kinder (ohne eigenen Namen) – sie sind trotzdem ein Feld
            if (f.HasKids && f is not PdfRadioButtonField && !(f is PdfCheckBoxField && KidsAreWidgets(f)) && !KidsAreWidgets(f))
            { foreach (var k in Terminal(f.Fields)) yield return k; continue; }
            yield return f;
        }
    }

    /// <summary>T-0829e4: alle Felder mit vollem Namen („kunde.ort“) – der letzte Teil allein ist in verschachtelten Formularen nicht eindeutig.</summary>
    internal static IEnumerable<(PdfAcroField Feld, string Name)> Felder(PdfDocument d) => Terminal(d.AcroForm.Fields).Select(f => (f, VollerName(f)));

    static string VollerName(PdfAcroField f)
    {
        var teile = new List<string>(); PdfDictionary? x = f;
        for (var tiefe = 0; x is not null && tiefe < 50; tiefe++) { if (x.Elements.ContainsKey("/T") && x.Elements.GetString("/T") is { Length: > 0 } t) teile.Insert(0, t); x = Deref(x.Elements["/Parent"]); }
        return string.Join(".", teile);
    }

    /// <summary>T-0829e4: Werte den vollen Feldnamen zuordnen. Ein kurzer Name („ort“) gilt nur, wenn er genau ein Feld meint; was nicht passt oder mehrdeutig ist, steht in <paramref name="unbekannt"/>.</summary>
    public static Dictionary<string, string> Zuordnen(IEnumerable<string> namen, IReadOnlyDictionary<string, string> values, List<string>? unbekannt = null)
    {
        var alle = namen.ToHashSet(StringComparer.Ordinal); var res = values.Where(kv => alle.Contains(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.Ordinal);
        foreach (var (k, v) in values)
        {
            if (alle.Contains(k)) continue;
            var treffer = k.Length == 0 ? [] : alle.Where(n => n.EndsWith("." + k, StringComparison.Ordinal)).Take(2).ToList();
            if (treffer.Count == 1) res.TryAdd(treffer[0], v); else unbekannt?.Add(k);
        }
        return res;
    }

    /// <summary>Wert aus der Zeit, als nur der letzte Teil des Feldnamens gespeichert wurde. Damals galt er für alle Felder dieses Namens. <paramref name="Felder"/> = Felder, die ihn jetzt nicht
    /// bekommen; leer = es gibt kein solches Feld mehr. <paramref name="NurHier"/> = das Feld, das den Wert als einziges behält.</summary>
    public sealed record AlterWert(string Name, string Wert, IReadOnlyList<string> Felder, string? NurHier)
    {
        /// <summary>T-0829e6: das Feld war früher bewusst geleert.</summary>
        public bool Geleert => Wert.Trim().Length == 0;
        public string Satz(string anzeige) => Geleert ? (NurHier is not null ? $"Das Feld „{Name}“ war früher geleert. Jetzt ist nur „{NurHier}“ leer, in {Liste()} steht wieder der Wert aus der Vorlage."
                : $"Das Feld „{Name}“ war früher geleert. Jetzt steht in {Liste()} wieder der Wert aus der Vorlage.")
            : NurHier is not null ? $"„{anzeige}“ steht jetzt nur im Feld „{NurHier}“, nicht in {Liste()}."
            : Felder.Count > 0 ? $"„{anzeige}“ (Feld „{Name}“) ist nicht eingetragen. Möglich sind: {Liste()}." : $"„{anzeige}“ ist nicht eingetragen: Das Feld „{Name}“ gibt es in diesem Formular nicht.";
        string Liste() => string.Join(", ", Felder);
    }

    /// <summary>T-0829e5: Werte, die mit <see cref="Zuordnen"/> nicht oder nur in einem Teil der früheren Felder ankommen. <paramref name="alt"/> = der Stand stammt aus der Zeit der kurzen Namen.
    /// T-0829e6: auch ein früher bewusst geleertes Feld – sonst stünde still wieder die Vorbelegung der Datei drin. Es fehlt nur, wenn laut <paramref name="inDatei"/> (Werte der Datei)
    /// alle betroffenen Felder ohnehin leer sind oder es kein solches Feld mehr gibt; ohne <paramref name="inDatei"/> wird es immer gemeldet.</summary>
    public static List<AlterWert> NichtZugeordnet(IEnumerable<string> namen, IReadOnlyDictionary<string, string> values, bool alt, IReadOnlyDictionary<string, string>? inDatei = null)
    {
        var alle = namen.ToHashSet(StringComparer.Ordinal); var res = new List<AlterWert>();
        foreach (var (k, v) in values)
        {
            var da = alle.Contains(k); if (da && !alt) continue;
            var lang = k.Length == 0 ? [] : alle.Where(n => n.EndsWith("." + k, StringComparison.Ordinal)).ToList(); if (da && lang.Count == 0 || !da && lang.Count == 1) continue;
            var offen = lang.Where(n => !values.ContainsKey(n)).ToList(); if (lang.Count > 0 && offen.Count == 0) continue; // inzwischen überall etwas eingetragen
            if (v.Trim().Length == 0 && (offen.Count == 0 || inDatei is not null && offen.All(n => inDatei.GetValueOrDefault(n, "").Trim().Length == 0))) continue; // leer bleibt leer: nichts geht verloren
            res.Add(new(k, v, offen, da ? k : null));
        }
        return res;
    }

    static bool KidsAreWidgets(PdfAcroField f) =>
        f.Elements.GetObject("/Kids") is PdfArray a && a.Elements.Count > 0 && a.Elements.All(e => Deref(e) is PdfDictionary k && !k.Elements.ContainsKey("/T"));

    static bool HasForm(PdfDocument d) => d.Internals.Catalog.Elements.ContainsKey("/AcroForm");

    static PdfDictionary? Deref(PdfItem? e) => (e as PdfReference)?.Value as PdfDictionary ?? e as PdfDictionary;

    static List<PdfDictionary> Widgets(PdfAcroField f) =>
        f.Elements.GetObject("/Kids") is PdfArray a && KidsAreWidgets(f) ? [.. a.Elements.Select(Deref).OfType<PdfDictionary>()] : [f];

    internal static string KindOf(PdfAcroField f) => f switch
    {
        PdfTextField => "Text",
        PdfCheckBoxField => "Ankreuzfeld",
        PdfRadioButtonField => "Optionsfeld",
        PdfComboBoxField => "Auswahl",
        PdfListBoxField => "Liste",
        PdfSignatureField => "Unterschrift",
        PdfPushButtonField => "Knopf",
        _ => f.Elements.GetName("/FT") switch { "/Tx" => "Text", "/Ch" => "Auswahl", "/Sig" => "Unterschrift", _ => "Sonstiges" },
    };

    static string Str(PdfItem? i) => i switch { PdfString s => s.Value, PdfName n => n.Value.TrimStart('/'), PdfReference r => Str(r.Value), _ => "" };

    static List<string> ChoiceOptions(PdfAcroField f)
    {
        if (f.Elements.GetObject("/Opt") is not PdfArray a) return [];
        return [.. a.Elements.Select(e => e is PdfArray pair && pair.Elements.Count >= 2 ? Str(pair.Elements[1]) : Str(e is PdfReference r ? r.Value : e))];
    }

    static List<string> RadioOptions(PdfAcroField f)
    {
        var list = new List<string>();
        foreach (var w in Widgets(f))
            if ((w.Elements.GetObject("/AP") as PdfDictionary)?.Elements.GetObject("/N") is PdfDictionary n)
                foreach (var k in n.Elements.Keys) if (k != "/Off" && !list.Contains(k.TrimStart('/'))) list.Add(k.TrimStart('/'));
        return list;
    }

    static string CheckOn(PdfAcroField f) => RadioOptions(f).FirstOrDefault() ?? "Yes";

    static (int Page, double X, double YTop, double W, double H) Place(PdfDocument d, PdfDictionary widget)
    {
        var page = -1;
        if (widget.Elements.GetReference("/P") is { } pr) for (var i = 0; i < d.PageCount; i++) if (ReferenceEquals(d.Pages[i].Reference, pr) || d.Pages[i].Reference?.ObjectID == pr.ObjectID) { page = i; break; }
        if (page < 0)
            for (var i = 0; i < d.PageCount && page < 0; i++)
                if (d.Pages[i].Elements.GetObject("/Annots") is PdfArray an && an.Elements.Any(e => ReferenceEquals(Deref(e), widget))) page = i;
        if (page < 0 || widget.Elements.GetObject("/Rect") is not PdfArray r || r.Elements.Count < 4) return (Math.Max(page, 0), 0, 0, 0, 0);
        double N(int k) => r.Elements[k] switch { PdfReal x => x.Value, PdfInteger x => x.Value, _ => 0 };
        double x1 = Math.Min(N(0), N(2)), x2 = Math.Max(N(0), N(2)), y1 = Math.Min(N(1), N(3)), y2 = Math.Max(N(1), N(3));
        var (x, y, w, h) = PdfTools.Angezeigt(d.Pages[page], x1, y1, x2, y2); return (page, x, y, w, h); // T-0829e4: wie angezeigt, auch gedreht oder zugeschnitten
    }

    internal static string Wert(PdfAcroField f) => f switch
    {
        PdfTextField t => t.Text ?? "",
        PdfCheckBoxField c => c.Checked ? "ja" : "nein",
        PdfRadioButtonField => Str(f.Elements["/V"]) is var v && v != "Off" ? v : "",
        _ => Str(f.Elements["/V"]),
    };

    /// <summary>Alle ausfüllbaren Felder mit Lage und Pflicht-Angabe. Ohne Formular: leere Liste.</summary>
    public static List<FormField> Fields(string path, string? password = null)
    {
        using var d = PdfOeffner.Open(path, PdfDocumentOpenMode.Import, password);
        var list = new List<FormField>();
        if (!HasForm(d)) return list;
        foreach (var (f, name) in Felder(d))
        {
            var kind = KindOf(f); var (page, x, y, w, h) = Place(d, Widgets(f)[0]); var value = Wert(f);
            var opts = kind is "Auswahl" or "Liste" ? ChoiceOptions(f) : kind == "Optionsfeld" ? RadioOptions(f) : [];
            var flags = (int)f.Flags;
            list.Add(new FormField(name, kind, value, (flags & 2) != 0, f.ReadOnly, opts, page, Math.Round(x, 2), Math.Round(y, 2), Math.Round(w, 2), Math.Round(h, 2),
                f.Elements.GetString("/TU"), f.Elements.GetInteger("/MaxLen"), f is PdfTextField tf && tf.MultiLine));
        }
        return list;
    }

    static bool Yes(string v) => v.Trim().ToLowerInvariant() is "ja" or "x" or "1" or "true" or "on" or "yes" or "✓";

    /// <summary>Pflichtfelder, die leer bleiben würden (Wert aus <paramref name="values"/>, sonst der Wert in der Datei). Ankreuzfeld „nein“ zählt als leer.</summary>
    public static List<string> MissingRequired(IEnumerable<FormField> fields, IReadOnlyDictionary<string, string> values)
    {
        var liste = fields.ToList(); values = Zuordnen(liste.Select(f => f.Name), values);
        return [.. liste.Where(f => f.Required && !f.ReadOnly).Where(f =>
        {
            var v = values.TryGetValue(f.Name, out var nv) ? nv : f.Value;
            return f.Kind == "Ankreuzfeld" ? !Yes(v) : string.IsNullOrWhiteSpace(v);
        }).Select(f => f.Name)];
    }

    /// <summary>Ausfüllen, frei Gesetztes zeichnen und als neue Datei speichern; <paramref name="flatten"/> = Felder fest in die Seite einbrennen (glätten),
    /// danach ist nichts mehr änderbar. Pflichtfelder werden nur gemeldet, nicht erzwungen – das Programm fragt vorher.</summary>
    public static FormFillResult Fill(string input, string output, IReadOnlyDictionary<string, string> values, IReadOnlyList<FormOverlay>? overlays = null, bool flatten = false, AuditLog? audit = null)
    {
        if (string.Equals(Path.GetFullPath(input), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Das Ergebnis braucht einen neuen Dateinamen – die Vorlage wird nie überschrieben.");
        var fields = Fields(input); var unknown = new List<string>(); values = Zuordnen(fields.Select(f => f.Name), values, unknown);
        var missing = MissingRequired(fields, values);
        var filled = 0; var ov = overlays ?? [];
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
        try
        {
            using (var d = PdfOeffner.Open(input, PdfDocumentOpenMode.Modify))
            {
                if (HasForm(d))
                {
                    foreach (var (f, name) in Felder(d))
                    {
                        if (!values.TryGetValue(name, out var v) || f.ReadOnly) continue;
                        Set(f, v, name); filled++;
                    }
                    d.AcroForm.Elements["/NeedAppearances"] = new PdfBoolean(!flatten);
                }
                foreach (var o in ov) Draw(d, o);
                foreach (var p in d.Pages.Cast<PdfPage>())
                    if (p.Elements.GetObject("/Resources") is null) p.Elements["/Resources"] = new PdfDictionary(d);
                d.Save(output);
            }
            // PDFsharp zeichnet das Aussehen der Textfelder erst beim Speichern – darum erst danach glätten
            if (flatten)
                using (var d = PdfOeffner.Open(output, PdfDocumentOpenMode.Modify))
                {
                    if (HasForm(d)) { FlattenForm(d); d.Save(output); }
                }
        }
        catch { try { File.Delete(output); } catch (IOException) { } throw; }
        audit?.Append("app", "pdf.form.fill", $"{filled} Felder, {ov.Count} gesetzt{(flatten ? ", geglättet" : "")} → {Path.GetFileName(output)}"); // nie die Werte
        return new(filled, unknown, missing, ov.Count, flatten);
    }

    /// <summary>Glätten: Das Aussehen jedes Felds (/AP, bei Knöpfen der gewählte Zustand) wird als Form-XObject fest in den Seiteninhalt gezeichnet,
    /// danach verschwinden Widgets und Formular. Felder ohne Aussehen, aber mit Wert, werden als Text an ihre Stelle geschrieben.</summary>
    static void FlattenForm(PdfDocument d)
    {
        var fallback = new Dictionary<int, Feldtext>(); // nach Objektnummer – PDFsharp hält Felder und Widgets teils als getrennte Objekte
        foreach (var f in Terminal(d.AcroForm.Fields))
        {
            var text = f switch { PdfTextField t => t.Text ?? "", PdfComboBoxField or PdfListBoxField => Anzeige(f), _ => "" };
            if (text.Length > 0) foreach (var w in Widgets(f)) if (w.Reference is { } r) fallback[r.ObjectNumber] = Feldtext.Von(d, f, w, text);
        }
        var n = 0;
        for (var i = 0; i < d.PageCount; i++)
        {
            var page = d.Pages[i];
            if (page.Elements.GetObject("/Annots") is not PdfArray annots) continue;
            var keep = new List<PdfItem>(); var ops = new StringBuilder(); var texts = new List<(double X, double Y, double W, double H, Feldtext Text)>();
            foreach (var item in annots.Elements)
            {
                var w = Deref(item);
                if (w is null || w.Elements.GetName("/Subtype") != "/Widget") { keep.Add(item); continue; }
                if ((w.Elements.GetInteger("/F") & 2) != 0) continue; // versteckt
                if (w.Elements.GetObject("/Rect") is not PdfArray r || r.Elements.Count < 4) continue;
                double R(int k) => r.Elements[k] switch { PdfReal x => x.Value, PdfInteger x => x.Value, _ => 0 };
                double x1 = Math.Min(R(0), R(2)), x2 = Math.Max(R(0), R(2)), y1 = Math.Min(R(1), R(3)), y2 = Math.Max(R(1), R(3));
                var normal = (w.Elements.GetObject("/AP") as PdfDictionary)?.Elements.GetObject("/N") as PdfDictionary;
                if (normal is not null && normal.Stream is null) normal = normal.Elements.GetObject(w.Elements.GetName("/AS") is { Length: > 0 } st ? st : "/Off") as PdfDictionary;
                var text = w.Reference is { } wr ? fallback.GetValueOrDefault(wr.ObjectNumber) : null; var matrix = normal?.Elements.GetObject("/Matrix") as PdfArray;
                // T-0829e5: PDFsharp zeichnet Textfelder immer einzeilig, links, in Courier und ungedreht – darum selbst schreiben, mit Schrift, Ausrichtung und Zeilen des Felds
                if (normal?.Stream is not null && text is not { Selbst: true })
                {
                    if (normal.Reference is null) d.Internals.AddObject(normal);
                    var bb = normal.Elements.GetObject("/BBox") as PdfArray;
                    double B(int k, double def) => bb is not null && bb.Elements.Count > k ? bb.Elements[k] switch { PdfReal x => x.Value, PdfInteger x => x.Value, _ => def } : def;
                    double bx = B(0, 0), by = B(1, 0), bw = Math.Max(0.01, B(2, x2 - x1) - bx), bh = Math.Max(0.01, B(3, y2 - y1) - by);
                    if (matrix is { Elements.Count: 6 }) // das Aussehen bringt eine eigene Drehung mit: ihr Kasten zählt, nicht der ungedrehte
                    {
                        double M(int k) => matrix.Elements[k] switch { PdfReal x => x.Value, PdfInteger x => x.Value, _ => 0 };
                        var ecken = new[] { (bx, by), (bx + bw, by), (bx, by + bh), (bx + bw, by + bh) }.Select(e => (X: M(0) * e.Item1 + M(2) * e.Item2 + M(4), Y: M(1) * e.Item1 + M(3) * e.Item2 + M(5))).ToList();
                        bx = ecken.Min(e => e.X); by = ecken.Min(e => e.Y); bw = Math.Max(0.01, ecken.Max(e => e.X) - bx); bh = Math.Max(0.01, ecken.Max(e => e.Y) - by);
                    }
                    double sx = (x2 - x1) / bw, sy = (y2 - y1) / bh;
                    var name = "/TrFlat" + n++;
                    var res = page.Elements.GetObject("/Resources") as PdfDictionary ?? (PdfDictionary)(page.Elements["/Resources"] = new PdfDictionary(d));
                    if (res.Elements.GetObject("/XObject") is not PdfDictionary xo) { xo = new PdfDictionary(d); res.Elements["/XObject"] = xo; }
                    xo.Elements[name] = normal.Reference;
                    string F(double v) => v.ToString("0.####", CultureInfo.InvariantCulture);
                    ops.Append(CultureInfo.InvariantCulture, $"q {F(sx)} 0 0 {F(sy)} {F(x1 - bx * sx)} {F(y1 - by * sy)} cm {name} Do Q\n");
                }
                else if (text is not null) { var (x, y, b, h) = PdfTools.Angezeigt(page, x1, y1, x2, y2); texts.Add((x, y, b, h, text)); }
            }
            if (keep.Count == 0) page.Elements.Remove("/Annots"); else { annots.Elements.Clear(); foreach (var k in keep) annots.Elements.Add(k); }
            if (ops.Length > 0)
            {
                page.Contents.PrependContent().CreateStream(Encoding.ASCII.GetBytes("q\n"));
                page.Contents.AppendContent().CreateStream(Encoding.ASCII.GetBytes("Q\n" + ops));
            }
            if (texts.Count > 0)
                PdfTools.AufSeite(page, (g, _, _) => { foreach (var (x, y, w, h, t) in texts) t.Zeichnen(g, x, y, w, h); });
        }
        d.Internals.Catalog.Elements.Remove("/AcroForm");
    }

    /// <summary>Angezeigter Text einer Auswahl: /V hält den Exportwert, zu sehen ist die Beschriftung.</summary>
    static string Anzeige(PdfAcroField f)
    {
        var v = Str(f.Elements["/V"]); var namen = ChoiceOptions(f); for (var i = 0; i < namen.Count; i++) if (ExportValue(f, i) == v) return namen[i]; return v;
    }

    /// <summary>T-0829e5: Text eines Felds mit dem, was das Formular dafür vorgibt: Schriftart, -größe und -farbe (/DA), Ausrichtung (/Q), mehrzeilig, Kästchen je Zeichen, Kennwort.</summary>
    sealed record Feldtext(string Text, bool Selbst, string Familie, bool Fett, bool Kursiv, double Groesse, XColor Farbe, int Richtung, bool Mehrzeilig, int Kaestchen)
    {
        public static Feldtext Von(PdfDocument d, PdfAcroField f, PdfDictionary widget, string text)
        {
            var form = d.AcroForm; PdfItem? Erbe(string k) { PdfDictionary? x = widget; for (var t = 0; x is not null && t < 50; t++, x = Deref(x.Elements["/Parent"])) if (x.Elements[k] is { } e) return e; return form.Elements[k]; }
            static double Zahl(string s) => double.TryParse(s, CultureInfo.InvariantCulture, out var z) ? z : 0;
            var da = Str(Erbe("/DA")); var tf = Regex.Match(da, @"/(\S+)\s+([\d.]+)\s+Tf"); var schrift = tf.Success ? Uri.UnescapeDataString(tf.Groups[1].Value.Replace('#', '%')) : "Helv";
            var eintrag = Deref(((Deref(Erbe("/DR"))?.Elements.GetObject("/Font") as PdfDictionary)?.Elements["/" + (tf.Success ? tf.Groups[1].Value : "Helv")])); var (fam, fett, kursiv) = Schriftart(eintrag?.Elements.GetName("/BaseFont") is { Length: > 1 } b ? b.TrimStart('/') : schrift);
            const string Z = @"([\d.]+)\s+"; var farbe = XColors.Black;
            if (Regex.Match(da, $"{Z}{Z}{Z}{Z}k\\b") is { Success: true } k) farbe = XColor.FromCmyk(Zahl(k.Groups[1].Value), Zahl(k.Groups[2].Value), Zahl(k.Groups[3].Value), Zahl(k.Groups[4].Value));
            else if (Regex.Match(da, $"{Z}{Z}{Z}rg\\b") is { Success: true } r) { byte B(int i) => (byte)Math.Round(Math.Clamp(Zahl(r.Groups[i].Value), 0, 1) * 255); farbe = XColor.FromArgb(255, B(1), B(2), B(3)); }
            else if (Regex.Match(da, $"{Z}g\\b") is { Success: true } g) { var v = (byte)Math.Round(Math.Clamp(Zahl(g.Groups[1].Value), 0, 1) * 255); farbe = XColor.FromArgb(255, v, v, v); }
            var ff = f is PdfTextField && Erbe("/Ff") is { } e ? e is PdfInteger i1 ? i1.Value : (e as PdfReference)?.Value is PdfIntegerObject i2 ? i2.Value : 0 : 0;
            var max = Erbe("/MaxLen") is PdfInteger m ? m.Value : 0; var mehr = (ff & (1 << 12)) != 0; text = text.Replace("\r\n", "\n").Replace('\r', '\n');
            return new((ff & (1 << 13)) != 0 ? new string('*', text.Length) : text, f is PdfTextField, fam, fett, kursiv, Math.Min(Zahl(tf.Groups[2].Value), 72), farbe, Erbe("/Q") is PdfInteger q ? q.Value : 0, mehr || text.Contains('\n'), (ff & (1 << 24)) != 0 && !mehr && max > 1 ? max : 0);
        }

        static (string, bool, bool) Schriftart(string name)
        {
            name = Regex.Replace(name, "^[A-Z]{6}\\+", ""); var fett = Regex.IsMatch(name, "Bold|Bd|Black|^HeB|^CoB|^TiB"); var kursiv = Regex.IsMatch(name, "Italic|Oblique|^(He|Co)(Bo)?O|^Ti(Bo?)?I"); var fam = Regex.Split(name, "[-,]")[0];
            return (Regex.IsMatch(fam, "^(Helv|Arial|He(Bo|Ob|BO)$)") ? "Arial" : Regex.IsMatch(fam, "^(Times|Ti(Ro|Bo|It|BI)$)") ? "Times New Roman" : Regex.IsMatch(fam, "^Cour|^Co(Bo|Ob|BO)$") ? "Courier New" : Regex.Replace(fam, "(?<=[a-z])(?=[A-Z])|(MT|PS)$", m => m.Length > 0 ? "" : " "), fett, kursiv);
        }

        public void Zeichnen(XGraphics g, double x, double y, double w, double h)
        {
            var fam = new[] { Familie, "Arial", "Segoe UI Symbol" }.FirstOrDefault(s => Text.EnumerateRunes().All(r => r.Value < 32 || PdfTools.HatZeichen(s, r.Value))) ?? Familie; var stil = (Fett ? XFontStyleEx.Bold : 0) | (Kursiv ? XFontStyleEx.Italic : 0);
            var innen = Math.Max(1, w - 4); var gr = Groesse > 0 ? Groesse : Mehrzeilig ? 12 : Math.Clamp(h * 0.6, 6, 12); XFont font; List<string> zeilen;
            for (; ; gr = Math.Max(4, gr - 0.5)) // passt der Text nicht ins Feld, wird er kleiner – nichts wird abgeschnitten
            {
                font = new XFont(fam, gr, stil); zeilen = Mehrzeilig ? Umbruch(g, font, innen) : [Text];
                if (gr <= 4 || (Mehrzeilig ? zeilen.Count * font.GetHeight() <= h + 1 : Kaestchen > 0 || g.MeasureString(Text, font).Width <= innen)) break;
            }
            var farbe = new XSolidBrush(Farbe);
            if (Kaestchen > 0) { var i = 0; foreach (var r in Text.EnumerateRunes()) g.DrawString(r.ToString(), font, farbe, new XRect(x + w / Kaestchen * i++, y, w / Kaestchen, h), XStringFormats.Center); return; }
            var lh = Mehrzeilig ? font.GetHeight() : h; var lage = (Richtung, Mehrzeilig) switch { (1, true) => XStringFormats.TopCenter, (2, true) => XStringFormats.TopRight, (_, true) => XStringFormats.TopLeft, (1, _) => XStringFormats.Center, (2, _) => XStringFormats.CenterRight, _ => XStringFormats.CenterLeft };
            for (var i = 0; i < zeilen.Count; i++) if (zeilen[i].Length > 0) g.DrawString(zeilen[i], font, farbe, new XRect(x + 2, y + (Mehrzeilig ? 1 : 0) + i * lh, innen, lh), lage);
        }

        List<string> Umbruch(XGraphics g, XFont font, double breite)
        {
            bool Passt(string s) => g.MeasureString(s, font).Width <= breite; var res = new List<string>();
            foreach (var absatz in Text.Split('\n'))
            {
                var zeile = "";
                foreach (var wort in Regex.Split(absatz, "(?<= )"))
                {
                    if (Passt((zeile + wort).TrimEnd())) { zeile += wort; continue; }
                    if (zeile.Length > 0) res.Add(zeile.TrimEnd()); zeile = "";
                    foreach (var r in wort.EnumerateRunes()) { if (zeile.Length > 0 && !Passt((zeile + r).TrimEnd())) { res.Add(zeile); zeile = ""; } zeile += r; } // Wort breiter als das Feld
                }
                res.Add(zeile.TrimEnd());
            }
            return res;
        }
    }

    internal static void Set(PdfAcroField f, string v, string name)
    {
        switch (f)
        {
            case PdfTextField t:
                var max = t.MaxLength; t.Text = max > 0 && v.Length > max ? v[..max] : v; break;
            case PdfCheckBoxField c:
                if (KidsAreWidgets(c)) SetStates(c, Yes(v) ? CheckOn(c) : null); else c.Checked = Yes(v);
                break;
            case PdfRadioButtonField:
                var opts = RadioOptions(f);
                var pick = opts.FirstOrDefault(o => string.Equals(o, v.Trim(), StringComparison.OrdinalIgnoreCase));
                if (v.Trim().Length > 0 && pick is null) throw new ArgumentException($"„{v}“ gibt es im Feld „{name}“ nicht. Möglich: {string.Join(", ", opts)}");
                SetStates(f, pick); break;
            case PdfComboBoxField or PdfListBoxField:
                var list = ChoiceOptions(f); var i = list.FindIndex(o => string.Equals(o, v.Trim(), StringComparison.OrdinalIgnoreCase));
                if (i < 0 && v.Trim().Length > 0 && (f is PdfListBoxField || ((int)f.Flags & (1 << 18)) == 0)) throw new ArgumentException($"„{v}“ gibt es im Feld „{name}“ nicht. Möglich: {string.Join(", ", list)}");
                var neu = i >= 0 ? ExportValue(f, i) : v.Trim(); if (f is PdfComboBoxField && neu != Str(f.Elements["/V"])) foreach (var w in Widgets(f)) w.Elements.Remove("/AP"); // das alte Bild zeigte sonst weiter den alten Wert
                f.Elements["/V"] = new PdfString(neu, PdfStringEncoding.Unicode);
                if (i >= 0) f.Elements["/I"] = new PdfArray(f.Owner, new PdfInteger(i)); else f.Elements.Remove("/I");
                break;
            case PdfSignatureField or PdfPushButtonField: break;
            default: f.Value = new PdfString(v, PdfStringEncoding.Unicode); break;
        }
    }

    static string ExportValue(PdfAcroField f, int i) =>
        f.Elements.GetObject("/Opt") is PdfArray a && i < a.Elements.Count && a.Elements[i] is PdfArray pair && pair.Elements.Count >= 1 ? Str(pair.Elements[0]) : ChoiceOptions(f)[i];

    /// <summary>Zustand eines Optionsfelds bzw. Ankreuzfelds mit Widget-Kindern: /V am Feld, /AS je Widget (gewählt oder /Off).</summary>
    static void SetStates(PdfAcroField f, string? on)
    {
        f.Elements["/V"] = new PdfName("/" + (on ?? "Off"));
        foreach (var w in Widgets(f))
        {
            var has = on is not null && (w.Elements.GetObject("/AP") as PdfDictionary)?.Elements.GetObject("/N") is PdfDictionary n && n.Elements.ContainsKey("/" + on);
            w.Elements["/AS"] = new PdfName(has ? "/" + on : "/Off");
        }
    }

    static void Draw(PdfDocument d, FormOverlay o)
    {
        if (o.Page < 0 || o.Page >= d.PageCount) throw new ArgumentException("Diese Seite gibt es nicht.");
        PdfTools.AufSeite(d.Pages[o.Page], (g, _, _) => Draw(g, o)); // T-0829e2 (W3): Klickstelle gilt für die angezeigte Seite, auch gedreht oder zugeschnitten
    }

    static void Draw(XGraphics g, FormOverlay o)
    {
        var ink = new XSolidBrush(XColor.FromArgb(255, 12, 30, 80));
        switch (o.Kind)
        {
            case "text" or "datum":
                var text = o.Kind == "datum" && string.IsNullOrWhiteSpace(o.Text) ? DateTime.Now.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) : o.Text;
                if (string.IsNullOrWhiteSpace(text)) return;
                var font = new XFont("Arial", Math.Clamp(o.Size, 5, 48));
                var lh = font.GetHeight(); var y = o.YTop + lh * 0.8;
                foreach (var line in text.Replace("\r", "").Split('\n')) { g.DrawString(line, font, ink, o.X, y); y += lh; }
                break;
            case "haken":
                var s = Math.Clamp(o.Size, 4, 60);
                g.DrawLines(new XPen(XColor.FromArgb(255, 12, 30, 80), Math.Max(1.2, s / 7)) { LineCap = XLineCap.Round, LineJoin = XLineJoin.Round },
                    [new XPoint(o.X, o.YTop + s * 0.55), new XPoint(o.X + s * 0.38, o.YTop + s * 0.92), new XPoint(o.X + s, o.YTop + s * 0.08)]);
                break;
            case "kreuz":
                var k = Math.Clamp(o.Size, 4, 60); var pen = new XPen(XColor.FromArgb(255, 12, 30, 80), Math.Max(1.2, k / 7)) { LineCap = XLineCap.Round };
                g.DrawLine(pen, o.X, o.YTop, o.X + k, o.YTop + k); g.DrawLine(pen, o.X + k, o.YTop, o.X, o.YTop + k);
                break;
            case "bild":
                if (o.Image is null || !File.Exists(o.Image)) throw new ArgumentException("Das Bild der Unterschrift fehlt.");
                var (iw, ih) = XrPlus.ImageSize(File.ReadAllBytes(o.Image));
                if (iw <= 0 || ih <= 0) throw new ArgumentException("Bitte ein PNG- oder JPG-Bild.");
                using (var img = Sys.PdfOeffner.Bild(o.Image)) g.DrawImage(img, o.X, o.YTop, o.W, o.W * ih / iw);
                break;
            default: throw new ArgumentException("Unbekannte Art: " + o.Kind);
        }
    }

    // ---------- Formular vorbereiten (Felder anlegen) ----------

    /// <summary>Formularfelder in eine PDF einfügen (wie „Formular vorbereiten“ in Acrobat): Textfeld, Ankreuzfeld, Auswahl, Optionsfeld.
    /// Lage in Punkten von links/oben. Gibt die Zahl der neuen Felder zurück.</summary>
    public static int AddFields(string input, string output, IReadOnlyList<FormFieldSpec> specs, AuditLog? audit = null)
    {
        if (specs.Count == 0) throw new ArgumentException("Keine Felder angegeben.");
        if (specs.GroupBy(s => s.Name).Any(g => g.Count() > 1 && g.First().Kind != "optionen")) throw new ArgumentException("Jeder Feldname darf nur einmal vorkommen.");
        if (string.Equals(Path.GetFullPath(input), Path.GetFullPath(output), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Das Ergebnis braucht einen neuen Dateinamen – die Vorlage wird nie überschrieben.");
        var existing = Fields(input).Select(f => f.Name).ToHashSet();
        if (specs.FirstOrDefault(s => existing.Contains(s.Name)) is { } dup) throw new ArgumentException($"Das Feld „{dup.Name}“ gibt es schon.");
        try
        {
            using var d = PdfOeffner.Open(input, PdfDocumentOpenMode.Modify);
            var cat = d.Internals.Catalog;
            PdfDictionary form;
            if (cat.Elements.GetObject("/AcroForm") is PdfDictionary f0) form = f0;
            else { form = new PdfDictionary(d); d.Internals.AddObject(form); cat.Elements["/AcroForm"] = form.Reference; }
            if (form.Elements.GetObject("/Fields") is not PdfArray fieldsArr) { fieldsArr = new PdfArray(d); form.Elements["/Fields"] = fieldsArr; }
            var helv = new PdfDictionary(d);
            helv.Elements["/Type"] = new PdfName("/Font"); helv.Elements["/Subtype"] = new PdfName("/Type1"); helv.Elements["/BaseFont"] = new PdfName("/Helvetica"); helv.Elements["/Encoding"] = new PdfName("/WinAnsiEncoding");
            d.Internals.AddObject(helv);
            if (form.Elements.GetObject("/DR") is not PdfDictionary dr) { dr = new PdfDictionary(d); form.Elements["/DR"] = dr; }
            if (dr.Elements.GetObject("/Font") is not PdfDictionary fonts) { fonts = new PdfDictionary(d); dr.Elements["/Font"] = fonts; }
            if (!fonts.Elements.ContainsKey("/Helv")) fonts.Elements["/Helv"] = helv.Reference;
            if (!form.Elements.ContainsKey("/DA")) form.Elements["/DA"] = new PdfString("/Helv 0 Tf 0 g");

            var radios = new Dictionary<string, PdfDictionary>();
            foreach (var s in specs)
            {
                if (s.Page < 0 || s.Page >= d.PageCount) throw new ArgumentException($"Seite {s.Page + 1} gibt es nicht.");
                var page = d.Pages[s.Page]; var lage = PdfTools.Lage(page); var dreh = PdfTools.Drehung(page); // T-0829e4: Lage gilt für die angezeigte Seite
                var (e1, e2) = (PdfTools.Punkt(page, s.X, lage.H - s.YTop - s.H), PdfTools.Punkt(page, s.X + s.W, lage.H - s.YTop));
                var rect = Nums(d, Math.Min(e1.X, e2.X), Math.Min(e1.Y, e2.Y), Math.Max(e1.X, e2.X), Math.Max(e1.Y, e2.Y));
                PdfDictionary Aussehen(string on, bool haken)
                {
                    var ap = Appearance(d, s.W, s.H, on, haken); if (dreh == 0) return ap;
                    foreach (var z in ((PdfDictionary)ap.Elements["/N"]!).Elements.Values) Deref(z)!.Elements["/Matrix"] = Nums(d, lage.M.A, lage.M.B, lage.M.C, lage.M.D, 0, 0);
                    return ap;
                }
                PdfDictionary W()
                {
                    var w = new PdfDictionary(d);
                    w.Elements["/Type"] = new PdfName("/Annot"); w.Elements["/Subtype"] = new PdfName("/Widget");
                    w.Elements["/Rect"] = rect; w.Elements["/P"] = page.Reference; w.Elements["/F"] = new PdfInteger(4);
                    w.Elements["/MK"] = new PdfDictionary(d); ((PdfDictionary)w.Elements["/MK"]!).Elements["/BC"] = Nums(d, 0.45, 0.45, 0.45); if (dreh != 0) ((PdfDictionary)w.Elements["/MK"]!).Elements["/R"] = new PdfInteger(dreh);
                    d.Internals.AddObject(w); Annots(page).Elements.Add(w.Reference!); return w;
                }
                switch (s.Kind)
                {
                    case "text":
                    {
                        var w = W(); w.Elements["/FT"] = new PdfName("/Tx"); Name(w, s); w.Elements["/DA"] = new PdfString("/Helv 10 Tf 0 g"); w.Elements["/V"] = new PdfString("");
                        if (s.Required) w.Elements["/Ff"] = new PdfInteger(2);
                        fieldsArr.Elements.Add(w.Reference!); break;
                    }
                    case "haken":
                    {
                        var w = W(); w.Elements["/FT"] = new PdfName("/Btn"); Name(w, s); w.Elements["/V"] = new PdfName("/Off"); w.Elements["/AS"] = new PdfName("/Off");
                        w.Elements["/AP"] = Aussehen("Ja", true); w.Elements["/DA"] = new PdfString("/ZaDb 0 Tf 0 g");
                        if (s.Required) w.Elements["/Ff"] = new PdfInteger(2);
                        fieldsArr.Elements.Add(w.Reference!); break;
                    }
                    case "auswahl":
                    {
                        if (s.Options is not { Count: > 0 }) throw new ArgumentException($"Das Auswahlfeld „{s.Name}“ braucht Einträge.");
                        var w = W(); w.Elements["/FT"] = new PdfName("/Ch"); Name(w, s); w.Elements["/DA"] = new PdfString("/Helv 10 Tf 0 g");
                        w.Elements["/Ff"] = new PdfInteger((1 << 17) | (s.Required ? 2 : 0));
                        var opt = new PdfArray(d); foreach (var o in s.Options) opt.Elements.Add(new PdfString(o, PdfStringEncoding.Unicode));
                        w.Elements["/Opt"] = opt; w.Elements["/V"] = new PdfString("");
                        fieldsArr.Elements.Add(w.Reference!); break;
                    }
                    case "optionen":
                    {
                        if (s.Options is not { Count: 1 }) throw new ArgumentException($"Jeder Knopf des Optionsfelds „{s.Name}“ braucht genau einen Wert (Options mit einem Eintrag).");
                        if (!radios.TryGetValue(s.Name, out var parent))
                        {
                            parent = new PdfDictionary(d); parent.Elements["/FT"] = new PdfName("/Btn"); Name(parent, s);
                            parent.Elements["/Ff"] = new PdfInteger((1 << 15) | (1 << 14) | (s.Required ? 2 : 0)); parent.Elements["/V"] = new PdfName("/Off");
                            parent.Elements["/Kids"] = new PdfArray(d); d.Internals.AddObject(parent); radios[s.Name] = parent; fieldsArr.Elements.Add(parent.Reference!);
                        }
                        var on = Regex.Replace(s.Options[0], @"[^A-Za-z0-9_\-]", "_");
                        var w = W(); w.Elements["/Parent"] = parent.Reference; w.Elements["/AS"] = new PdfName("/Off"); w.Elements["/AP"] = Aussehen(on, false);
                        ((PdfArray)parent.Elements["/Kids"]!).Elements.Add(w.Reference!); break;
                    }
                    default: throw new ArgumentException("Unbekannte Feldart: " + s.Kind + " (text, haken, auswahl, optionen)");
                }
            }
            d.Save(output);
        }
        catch { try { File.Delete(output); } catch (IOException) { } throw; }
        audit?.Append("app", "pdf.form.prepare", $"{specs.Count} Felder → {Path.GetFileName(output)}");
        return specs.Count;
    }

    static void Name(PdfDictionary w, FormFieldSpec s)
    {
        w.Elements["/T"] = new PdfString(s.Name, PdfStringEncoding.Unicode);
        if (s.Label.Length > 0) w.Elements["/TU"] = new PdfString(s.Label, PdfStringEncoding.Unicode);
    }

    static PdfArray Annots(PdfPage page)
    {
        if (page.Elements.GetObject("/Annots") is PdfArray a) return a;
        var arr = new PdfArray(page.Owner); page.Elements["/Annots"] = arr; return arr;
    }

    static PdfArray Nums(PdfDocument d, params double[] v) { var a = new PdfArray(d); foreach (var x in v) a.Elements.Add(new PdfReal(Math.Round(x, 3))); return a; }

    /// <summary>Aussehen „an“ (Häkchen bzw. Punkt) und „aus“ (leer) für Ankreuz- und Optionsfelder.</summary>
    static PdfDictionary Appearance(PdfDocument d, double w, double h, string on, bool check)
    {
        PdfDictionary Xo(string ops)
        {
            var x = new PdfDictionary(d);
            x.Elements["/Type"] = new PdfName("/XObject"); x.Elements["/Subtype"] = new PdfName("/Form"); x.Elements["/BBox"] = Nums(d, 0, 0, w, h);
            x.Elements["/Resources"] = new PdfDictionary(d);
            x.CreateStream(Encoding.ASCII.GetBytes(ops)); d.Internals.AddObject(x); return x;
        }
        string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        var box = $"0.45 G 0.8 w 0.5 0.5 {F(w - 1)} {F(h - 1)} re S ";
        var mark = check
            ? $"0 0 0.35 RG {F(Math.Max(1, h / 8))} w 1 J 1 j {F(w * 0.2)} {F(h * 0.5)} m {F(w * 0.42)} {F(h * 0.22)} l {F(w * 0.82)} {F(h * 0.8)} l S"
            : $"0 0 0.35 rg {Circle(w / 2, h / 2, Math.Min(w, h) * 0.25)} f";
        var n = new PdfDictionary(d);
        n.Elements["/" + on] = Xo(box + mark).Reference; n.Elements["/Off"] = Xo(box).Reference;
        var ap = new PdfDictionary(d); ap.Elements["/N"] = n; return ap;
    }

    static string Circle(double cx, double cy, double r)
    {
        var k = r * 0.5523; string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        return $"{F(cx + r)} {F(cy)} m {F(cx + r)} {F(cy + k)} {F(cx + k)} {F(cy + r)} {F(cx)} {F(cy + r)} c {F(cx - k)} {F(cy + r)} {F(cx - r)} {F(cy + k)} {F(cx - r)} {F(cy)} c " +
               $"{F(cx - r)} {F(cy - k)} {F(cx - k)} {F(cy - r)} {F(cx)} {F(cy - r)} c {F(cx + k)} {F(cy - r)} {F(cx + r)} {F(cy - k)} {F(cx + r)} {F(cy)} c";
    }
}

/// <summary>„Meine Angaben“ für Formulare: Name, Anschrift, Geburtsdaten, Kontakt, Bankverbindung. Wird nur lokal im Geheimnisspeicher von Trendo abgelegt
/// (nie in Dokumente, Protokolle oder das Projekt). Die IBAN wird nur maskiert angezeigt; in Dokumenten steht statt der IBAN der Platzhalter „@profil:iban“,
/// erst beim Export wird er ersetzt.</summary>
public sealed class FormProfile
{
    public const string SecretKey = "formulare.meine-angaben";
    public const string Ref = "@profil:";
    /// <summary>Schlüssel und Anzeigename – in dieser Reihenfolge im Programm.</summary>
    public static readonly (string Key, string Name)[] Keys =
    [
        ("anrede", "Anrede"), ("titel", "Titel"), ("vorname", "Vorname"), ("nachname", "Nachname"), ("geburtsname", "Geburtsname"), ("geburtsdatum", "Geburtsdatum"), ("geburtsort", "Geburtsort"),
        ("staatsangehoerigkeit", "Staatsangehörigkeit"), ("strasse", "Straße"), ("hausnummer", "Hausnummer"), ("plz", "PLZ"), ("ort", "Ort"), ("land", "Land"),
        ("telefon", "Telefon"), ("email", "E-Mail"), ("iban", "IBAN"), ("bic", "BIC"), ("bank", "Bank"), ("steuerid", "Steuer-ID"),
    ];
    /// <summary>Diese Angaben stehen nie im Dokument, nur als Platzhalter.</summary>
    public static readonly string[] Sensitive = ["iban", "steuerid"];

    public Dictionary<string, string> Values { get; } = new(StringComparer.Ordinal);
    public string this[string key] { get => Values.GetValueOrDefault(key, ""); set { if (string.IsNullOrWhiteSpace(value)) Values.Remove(key); else Values[key] = value.Trim(); } }

    public static FormProfile Load(ISecretStore store)
    {
        var p = new FormProfile();
        try
        {
            if (store.Get(SecretKey) is { Length: > 0 } json && JsonSerializer.Deserialize<Dictionary<string, string>>(json) is { } d)
                foreach (var (k, v) in d) if (Keys.Any(x => x.Key == k)) p[k] = v;
        }
        catch (JsonException) { /* beschädigt: leer beginnen */ }
        return p;
    }

    public void Save(ISecretStore store) => store.Set(SecretKey, JsonSerializer.Serialize(Values));

    /// <summary>IBAN prüfen (Länge, Ländercode, Prüfziffer nach ISO 13616, mod 97).</summary>
    public static bool IbanValid(string? iban)
    {
        var s = Regex.Replace(iban ?? "", @"\s", "").ToUpperInvariant();
        if (s.Length is < 15 or > 34 || !Regex.IsMatch(s, "^[A-Z]{2}[0-9]{2}[A-Z0-9]+$")) return false;
        if (s.StartsWith("DE", StringComparison.Ordinal) && s.Length != 22) return false;
        var r = s[4..] + s[..4]; var mod = 0;
        foreach (var c in r) { var v = char.IsDigit(c) ? c - '0' : c - 'A' + 10; mod = v >= 10 ? (mod * 100 + v) % 97 : (mod * 10 + v) % 97; }
        return mod == 1;
    }

    /// <summary>Maskiert zum Anzeigen: Ländercode, Prüfziffer und die letzten 4 Zeichen, dazwischen Punkte – z. B. „DE89 •••• •••• •••• •• 3000“.</summary>
    public static string Mask(string? value)
    {
        var s = Regex.Replace(value ?? "", @"\s", "");
        if (s.Length <= 8) return new string('•', s.Length);
        var mid = s.Length - 8; var sb = new StringBuilder(s[..4]);
        for (var i = 0; i < mid; i++) { if (i % 4 == 0) sb.Append(' '); sb.Append('•'); }
        return sb.Append(' ').Append(s[^4..]).ToString();
    }

    static string Norm(string s)
    {
        var t = s.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        return Regex.Replace(t, "[^a-z0-9]", "");
    }

    /// <summary>Regeln: Schlüssel(n) des Profils ← Teile im Feldnamen. Reihenfolge zählt (Geburtsort vor Ort, Vorname vor Name …).</summary>
    static readonly (string[] Keys, string[] Contains, string[] Exact)[] Rules =
    [
        (["plz", "ort"], ["plzort", "plzundort", "plzwohnort", "postleitzahlundort", "postleitzahlort"], []),
        (["strasse", "hausnummer"], ["strasseundhausnummer", "strassehausnummer", "strassehausnr", "strasseundhausnr", "strassenr", "anschrift", "address", "adresse"], []),
        (["vorname", "nachname"], ["vornameundname", "vornamenachname", "vollername", "fullname", "nameundvorname", "namevorname"], []),
        (["geburtsort"], ["geburtsort", "placeofbirth", "birthplace"], []),
        (["geburtsname"], ["geburtsname", "maidenname", "birthname"], []),
        (["geburtsdatum"], ["geburtsdatum", "geburtstag", "gebdatum", "gebdat", "dateofbirth", "birthdate", "birthday", "dob"], ["geboren", "geboram"]),
        (["staatsangehoerigkeit"], ["staatsangehoerigkeit", "nationalitaet", "nationality", "citizenship"], []),
        (["vorname"], ["vorname", "firstname", "givenname", "rufname"], []),
        (["nachname"], ["nachname", "familienname", "lastname", "surname", "zuname", "familyname"], ["name"]),
        (["hausnummer"], ["hausnummer", "hausnr", "housenumber"], ["nr", "hnr"]),
        (["strasse"], ["strasse", "street"], ["str"]),
        (["plz"], ["postleitzahl", "zipcode", "postalcode", "postcode"], ["plz", "zip"]),
        (["ort"], ["wohnort", "stadt", "city", "town", "gemeinde"], ["ort"]),
        (["land"], ["country", "wohnland"], ["land", "staat"]),
        (["telefon"], ["telefon", "phone", "mobil", "handy"], ["tel", "telnr"]),
        (["email"], ["email", "mail"], []),
        (["iban"], ["iban"], []),
        (["bic"], ["bic", "swift"], []),
        (["bank"], ["kreditinstitut", "bankname", "geldinstitut"], ["bank"]),
        (["steuerid"], ["steuerid", "steueridentifikationsnummer", "identifikationsnummer", "taxid"], []),
        (["anrede"], ["anrede", "salutation"], []),
        (["titel"], ["akademischergrad", "doktorgrad"], ["titel"]),
    ];

    /// <summary>Welche Angaben passen zu einem Feld (nach Feldname und Hinweistext)? Leer = keine Zuordnung. Mehrere Schlüssel werden zusammengesetzt
    /// (z. B. „PLZ, Ort“ → „12345 Musterstadt“).</summary>
    public static string[] Match(string fieldName, string label = "")
    {
        // Name und Hinweistext getrennt prüfen; die genauere Zuordnung (mehr Angaben, z. B. „Straße und Hausnummer“) gewinnt
        string[] best = [];
        foreach (var raw in new[] { fieldName, label })
        {
            if (string.IsNullOrWhiteSpace(raw)) continue;
            var hit = MatchOne(raw);
            if (hit.Length > best.Length) best = hit;
        }
        return best;
    }

    static string[] MatchOne(string raw)
    {
        {
            // Teile hinter Punkten (verschachtelte Namen „antrag.person.vorname“) zählen einzeln, das letzte zuerst
            var parts = raw.Split('.', '/', '[').Reverse().Select(Norm).Where(p => p.Length > 0).ToList();
            foreach (var n in parts)
                foreach (var (keys, contains, exact) in Rules)
                    if (exact.Contains(n) || contains.Any(n.Contains)) return keys;
        }
        return [];
    }

    /// <summary>Text, der ins Feld käme (ohne Platzhalter). Fehlt eine nötige Angabe, ist das Ergebnis leer.</summary>
    public string Value(string[] keys)
    {
        if (keys.Length == 0 || keys.Any(k => this[k].Length == 0)) return "";
        return keys switch
        {
            ["plz", "ort"] => $"{this["plz"]} {this["ort"]}",
            ["strasse", "hausnummer"] => $"{this["strasse"]} {this["hausnummer"]}",
            ["vorname", "nachname"] => $"{this["vorname"]} {this["nachname"]}",
            _ => this[keys[0]],
        };
    }

    /// <summary>Vorschläge für leere Felder: Feldname → Eintrag fürs Dokument. Für Text, Auswahl und Liste; heikle Angaben (IBAN, Steuer-ID) als Platzhalter.
    /// Auswahlfelder bekommen nur einen Vorschlag, wenn der Wert zu einer Auswahl passt.</summary>
    public Dictionary<string, string> Suggest(IEnumerable<FormField> fields, IReadOnlyDictionary<string, string>? current = null)
    {
        var res = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var f in fields.Where(f => !f.ReadOnly && f.Kind is "Text" or "Auswahl" or "Liste"))
        {
            var have = current is not null && current.TryGetValue(f.Name, out var c) ? c : f.Value;
            if (!string.IsNullOrWhiteSpace(have)) continue;
            var keys = Match(f.Name, f.Label); var v = Value(keys);
            if (v.Length == 0) continue;
            if (f.Kind != "Text") { var opt = f.Options.FirstOrDefault(o => string.Equals(o, v, StringComparison.OrdinalIgnoreCase)); if (opt is null) continue; v = opt; }
            else if (keys.Length == 1 && Sensitive.Contains(keys[0])) v = Ref + keys[0];
            if (f.MaxLength > 0 && !v.StartsWith(Ref, StringComparison.Ordinal) && v.Length > f.MaxLength) continue; // passt nicht – lieber nicht vorschlagen
            res[f.Name] = v;
        }
        return res;
    }

    /// <summary>Platzhalter („@profil:iban“) durch die echten Angaben ersetzen – nur für den Export. Fehlt die Angabe, bleibt das Feld leer.</summary>
    public Dictionary<string, string> Resolve(IReadOnlyDictionary<string, string> values) =>
        values.ToDictionary(kv => kv.Key, kv => kv.Value.StartsWith(Ref, StringComparison.Ordinal) ? this[kv.Value[Ref.Length..]] : kv.Value, StringComparer.Ordinal);

    /// <summary>Zum Anzeigen: Platzhalter werden maskiert gezeigt.</summary>
    public string Display(string value) => value.StartsWith(Ref, StringComparison.Ordinal) ? "Aus „Meine Angaben“: " + Mask(this[value[Ref.Length..]]) : value;
}
