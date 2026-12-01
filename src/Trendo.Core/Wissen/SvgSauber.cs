using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Trendo.Core.Wissen;

/// <summary>T-0798: SVG für den Kurs-Export bereinigen (Erlaubnisliste). Bleibt eine Vektorgrafik, damit Bilder in der Kurs-Webseite scharf und klein bleiben;
/// Rastern bräuchte einen SVG-Renderer im Kern (neue Abhängigkeit) und würde Text und Linien unscharf machen.
/// Erlaubt sind nur Elemente und Attribute zum Zeichnen. Weg fallen: Skripte, Ereignis-Attribute (on…), foreignObject, Animationen (können Verweise umsetzen),
/// Links (a wird ausgepackt), alle Verweise außer „#id“ im selben Bild und eingebetteten Rasterbildern (data:image/png|jpeg|gif|webp), CSS mit @import,
/// externem url(…), expression(…), javascript: oder Escape-Zeichen.</summary>
public static partial class SvgSauber
{
    public const string SvgNs = "http://www.w3.org/2000/svg";
    const string XlinkNs = "http://www.w3.org/1999/xlink";

    static readonly HashSet<string> Elemente = new(StringComparer.Ordinal)
    {
        "svg", "g", "defs", "symbol", "use", "title", "desc", "switch",
        "path", "rect", "circle", "ellipse", "line", "polyline", "polygon",
        "text", "tspan", "textPath",
        "linearGradient", "radialGradient", "stop", "pattern", "clipPath", "mask", "marker", "image", "style",
        "filter", "feGaussianBlur", "feOffset", "feBlend", "feColorMatrix", "feComposite", "feFlood", "feMerge", "feMergeNode", "feMorphology", "feDropShadow",
        "feComponentTransfer", "feFuncR", "feFuncG", "feFuncB", "feFuncA",
    };

    /// <summary>Werden samt Inhalt ausgelassen. Alles andere, was nicht erlaubt ist, auch – nur „a“ wird ausgepackt (Inhalt bleibt sichtbar).</summary>
    static readonly HashSet<string> Auspacken = new(StringComparer.Ordinal) { "a" };

    static readonly HashSet<string> Attribute = new(StringComparer.Ordinal)
    {
        "id", "class", "style", "x", "y", "width", "height", "viewBox", "preserveAspectRatio", "version", "baseProfile",
        "d", "pathLength", "cx", "cy", "r", "rx", "ry", "x1", "y1", "x2", "y2", "points", "transform",
        "fill", "fill-opacity", "fill-rule", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin", "stroke-miterlimit", "stroke-dasharray",
        "stroke-dashoffset", "stroke-opacity", "opacity", "color", "display", "visibility", "overflow", "vector-effect", "paint-order", "shape-rendering",
        "font-family", "font-size", "font-weight", "font-style", "font-variant", "text-anchor", "dominant-baseline", "alignment-baseline", "baseline-shift",
        "letter-spacing", "word-spacing", "text-decoration", "writing-mode", "dx", "dy", "rotate", "textLength", "lengthAdjust", "startOffset", "method", "spacing",
        "offset", "stop-color", "stop-opacity", "gradientUnits", "gradientTransform", "spreadMethod", "fx", "fy", "fr",
        "patternUnits", "patternContentUnits", "patternTransform", "clipPathUnits", "clip-path", "clip-rule", "mask", "maskUnits", "maskContentUnits",
        "marker-start", "marker-mid", "marker-end", "markerWidth", "markerHeight", "markerUnits", "refX", "refY", "orient",
        "filter", "filterUnits", "primitiveUnits", "in", "in2", "result", "stdDeviation", "mode", "operator", "k1", "k2", "k3", "k4", "values", "type",
        "tableValues", "slope", "intercept", "amplitude", "exponent", "flood-color", "flood-opacity", "radius", "lang", "media",
        "href", // nur geprüft, siehe Verweis()
    };

    /// <summary>T-0801: Attribute, die keinen Verweis tragen können – ein Backslash darin bleibt erhalten.</summary>
    static readonly HashSet<string> BackslashErlaubt = new(StringComparer.Ordinal) { "id", "class", "font-family" };

    [GeneratedRegex(@"^data:image/(png|jpeg|gif|webp);base64,[A-Za-z0-9+/=\s]*$", RegexOptions.IgnoreCase)] private static partial Regex RasterDaten();
    [GeneratedRegex(@"url\(\s*(['""]?)(.*?)\1\s*\)", RegexOptions.IgnoreCase | RegexOptions.Singleline)] private static partial Regex CssUrl();
    [GeneratedRegex(@"@import[^;]*;?", RegexOptions.IgnoreCase)] private static partial Regex CssImport();
    [GeneratedRegex(@"javascript:|vbscript:|expression\s*\(|behavior\s*:|-moz-binding|data:text", RegexOptions.IgnoreCase)] private static partial Regex Gefaehrlich();
    [GeneratedRegex(@"[\s\u0000-\u001f]+")] private static partial Regex Leer();

    /// <summary>Bereinigtes SVG als Text oder null, wenn die Datei kein lesbares SVG ist. <paramref name="entfernt"/> zählt auf, was weggefallen ist.</summary>
    public static string? Bereinige(string svg, out List<string> entfernt)
    {
        entfernt = [];
        XDocument doc;
        try
        {
            var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 64L * 1024 * 1024 };
            using var r = XmlReader.Create(new StringReader(svg), settings);
            doc = XDocument.Load(r);
        }
        catch (XmlException) { return null; }
        if (doc.Root is not { } root || root.Name.LocalName != "svg" || (root.Name.NamespaceName is not (SvgNs or ""))) return null;
        var liste = entfernt;
        var neu = Element(root, liste);
        if (neu is not XElement wurzel) return null;
        if (wurzel.Attribute(XNamespace.Xmlns + "xlink") is null && wurzel.DescendantsAndSelf().Attributes().Any(x => x.Name.NamespaceName == XlinkNs)) wurzel.SetAttributeValue(XNamespace.Xmlns + "xlink", XlinkNs);
        var sb = new StringBuilder();
        using (var w = XmlWriter.Create(sb, new XmlWriterSettings { OmitXmlDeclaration = true, Indent = false }))
            new XDocument(wurzel).Save(w);
        return sb.ToString();
    }

    public static byte[]? Bereinige(byte[] daten, out List<string> entfernt)
    {
        string text;
        try { text = new UTF8Encoding(false, true).GetString(daten).TrimStart('﻿'); }
        catch (DecoderFallbackException) { entfernt = []; return null; }
        return Bereinige(text, out entfernt) is { } s ? new UTF8Encoding(false).GetBytes(s) : null;
    }

    static IEnumerable<XNode> Kinder(XElement e, List<string> entfernt)
    {
        foreach (var n in e.Nodes())
        {
            switch (n)
            {
                case XElement k:
                    if (Element(k, entfernt) is { } x) yield return x;
                    else if (k.Name.NamespaceName is SvgNs or "" && Auspacken.Contains(k.Name.LocalName))
                        foreach (var kk in Kinder(k, entfernt)) yield return kk;
                    break;
                case XText t when e.Name.LocalName == "style":
                    var css = Css(t.Value, entfernt);
                    if (css.Length > 0) yield return new XText(css);
                    break;
                case XText t: yield return new XText(t.Value); break; // auch CDATA als einfacher Text
                default: break; // Kommentare, Verarbeitungsanweisungen weg
            }
        }
    }

    static XElement? Element(XElement e, List<string> entfernt)
    {
        var name = e.Name.LocalName;
        if (e.Name.NamespaceName is not (SvgNs or "") || !Elemente.Contains(name))
        {
            if (!(e.Name.NamespaceName is SvgNs or "" && Auspacken.Contains(name))) entfernt.Add("Element " + name);
            else entfernt.Add("Link " + name + " (Inhalt bleibt)");
            return null;
        }
        var neu = new XElement(XName.Get(name, SvgNs));
        foreach (var a in e.Attributes())
        {
            if (a.IsNamespaceDeclaration) { if (a.Value is SvgNs or XlinkNs) neu.SetAttributeValue(a.Name, a.Value); continue; } // Reihenfolge wie im Original
            var an = a.Name.LocalName; var ans = a.Name.NamespaceName;
            var istHref = an == "href" && (ans is "" or XlinkNs);
            if (ans == XNamespace.Xml.NamespaceName && an == "space") { neu.SetAttributeValue(a.Name, a.Value); continue; }
            if (!(ans == "" && Attribute.Contains(an)) && !istHref) { entfernt.Add($"Attribut {an} an {name}"); continue; }
            if (istHref)
            {
                if (Verweis(name, a.Value) is { } ok) neu.SetAttributeValue(ans == XlinkNs ? XName.Get("href", XlinkNs) : "href", ok);
                else
                {
                    entfernt.Add($"Verweis an {name}");
                    if (name is "use" or "image" or "textPath") return null; // zeigt ohne Ziel nichts – ganz weg
                }
                continue;
            }
            // T-0798 K1 (K6): CSS-Escapes auch in Darstellungsattributen ablehnen (fill="u\72l(http://…)" ergäbe url(http://…))
            // T-0801: ausgenommen sind Namen und Schriftnamen (id, class, font-family) – sie verweisen nie nach außen, ein „\“ darin ist harmlos
            // (z. B. font-family="Font\ Name", id="a\b"). Skript-Wörter und url(…) nach außen prüft die Zeile darunter weiter für alle Attribute.
            if (an != "style" && !BackslashErlaubt.Contains(an) && a.Value.Contains('\\')) { entfernt.Add($"Attribut {an} an {name} (Escape)"); continue; }
            var wert = an == "style" ? Css(a.Value, entfernt) : a.Value;
            if (Gefaehrlich().IsMatch(Leer().Replace(wert, "")) || (an != "style" && !UrlsIntern(wert))) { entfernt.Add($"Attribut {an} an {name}"); continue; }
            if (wert.Length > 0) neu.SetAttributeValue(an, wert);
        }
        foreach (var k in Kinder(e, entfernt)) neu.Add(k);
        return neu;
    }

    /// <summary>Erlaubter Verweis: „#id“ im selben Bild; bei image zusätzlich eingebettete Rasterbilder.</summary>
    static string? Verweis(string element, string wert)
    {
        var v = Leer().Replace(wert, "");
        if (v.StartsWith('#') && v.Length > 1 && !v.Contains('(') && !v.Contains(':')) return v;
        if (element == "image" && RasterDaten().IsMatch(wert.Trim())) return wert.Trim();
        return null;
    }

    static bool UrlsIntern(string wert)
    {
        var alle = Regex.Count(wert, @"url\(", RegexOptions.IgnoreCase);
        var ms = CssUrl().Matches(wert);
        return ms.Count == alle && ms.All(m => Leer().Replace(m.Groups[2].Value, "").StartsWith('#'));
    }

    /// <summary>CSS (style-Element und style-Attribut): @import weg, url(…) nur „#id“ oder Rasterbild-Daten, sonst „none“;
    /// gefährliche Wörter oder CSS-Escapes (\6a = j …, damit ließe sich alles verstecken) → die ganze Regel fällt weg.</summary>
    static string Css(string css, List<string> entfernt)
    {
        if (css.Contains('\\') || Gefaehrlich().IsMatch(Leer().Replace(css, "")))
        {
            entfernt.Add("CSS mit Skript-Verweis oder Escape");
            return "";
        }
        var ohne = CssImport().Replace(css, m => { entfernt.Add("CSS @import"); return ""; });
        return CssUrl().Replace(ohne, m =>
        {
            var ziel = Leer().Replace(m.Groups[2].Value, "");
            if (ziel.StartsWith('#') || RasterDaten().IsMatch(m.Groups[2].Value.Trim())) return m.Value;
            entfernt.Add("CSS url() nach außen");
            return "none";
        });
    }
}
