using System.Globalization;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace Trendo.Core.Office;

/// <summary>T-0228 Stufe B (C1): Trendo Tabelle öffnet und speichert XLSX (Excel/Calc), liest ODS (LibreOffice) und tauscht CSV aus.
/// Formeln werden in XLSX englisch gespeichert, wie es das Format verlangt, und beim Öffnen wieder deutsch angezeigt.</summary>
public static class SheetFiles
{
    public static readonly string[] Extensions = [".xlsx", ".ods", ".csv"];
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");
    static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    static readonly XNamespace R = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    static readonly XNamespace Pr = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>Öffnet die Datei und hängt den Importbericht an (T-0682): was die Datei enthält, das Trendo Tabelle nicht hält.</summary>
    public static SheetDoc Open(string path) { var d = Read(path); d.Import = ImportCheck.For(path); return d; }

    static SheetDoc Read(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".xlsx" => ReadXlsx(path),
        ".ods" => ReadOds(path),
        ".csv" or ".txt" => ReadCsv(path),
        var e => throw new ArgumentException($"Das Format {e} kann Trendo Tabelle (noch) nicht öffnen."),
    };

    public static void Save(SheetDoc doc, string path)
    {
        var tmp = path + ".trendo-tmp";
        switch (Path.GetExtension(path).ToLowerInvariant())
        {
            case ".xlsx": WriteXlsx(doc, tmp); break;
            case ".csv": WriteCsv(doc, doc.Sheets[0], tmp); break;
            default: throw new ArgumentException("Speichern geht als .xlsx oder .csv (ODS kann Trendo Tabelle lesen).");
        }
        SafeFile.Move(tmp, path);
    }

    // ---------- XLSX schreiben ----------
    static string NumFmtCode(NumFmt f) => SheetStyles.Writer.TrendoCode(f);

    public static void WriteXlsx(SheetDoc doc, string path)
    {
        var looks = new SheetStyles.Writer(doc);
        var dxfFills = new List<string>();
        int Dxf(string fill) { var f = fill.ToUpperInvariant(); var i = dxfFills.IndexOf(f); if (i >= 0) return i; dxfFills.Add(f); return dxfFills.Count - 1; }
        var strings = new List<string>(); var stringIndex = new Dictionary<string, int>();
        int Style(Cell c) => looks.Style(c);
        int Str(string s) { if (!stringIndex.TryGetValue(s, out var i)) { stringIndex[s] = i = strings.Count; strings.Add(s); } return i; }

        var calc = new SheetCalc(doc);
        var sheetXml = new List<string>();
        foreach (var sh in doc.Sheets)
        {
            var sb = new StringBuilder();
            sb.Append($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><worksheet xmlns=\"{S}\" xmlns:r=\"{R}\">");
            if (sh.MaxRow >= 0) sb.Append($"<dimension ref=\"A1:{Addr.Name(sh.MaxRow, Math.Max(0, sh.MaxCol))}\"/>");
            if (sh.FreezeRows > 0 || sh.FreezeCols > 0)
                sb.Append($"<sheetViews><sheetView workbookViewId=\"0\"><pane{(sh.FreezeCols > 0 ? $" xSplit=\"{sh.FreezeCols}\"" : "")}{(sh.FreezeRows > 0 ? $" ySplit=\"{sh.FreezeRows}\"" : "")} topLeftCell=\"{Addr.Name(sh.FreezeRows, sh.FreezeCols)}\" activePane=\"{(sh.FreezeRows > 0 && sh.FreezeCols > 0 ? "bottomRight" : sh.FreezeRows > 0 ? "bottomLeft" : "topRight")}\" state=\"frozen\"/></sheetView></sheetViews>");
            if (sh.ColWidths.Count > 0)
            {
                sb.Append("<cols>");
                foreach (var (c, w) in sh.ColWidths.OrderBy(x => x.Key)) sb.Append($"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{w.ToString(CultureInfo.InvariantCulture)}\" customWidth=\"1\"/>");
                sb.Append("</cols>");
            }
            sb.Append("<sheetData>");
            var byRow = sh.Cells.Where(kv => !kv.Value.IsEmpty).GroupBy(kv => kv.Key.Row).ToDictionary(g => g.Key, g => g.OrderBy(kv => kv.Key.Col).ToList());
            foreach (var rowKey in byRow.Keys.Concat(sh.RowHeights.Keys).Distinct().Order())
            {
                var height = sh.RowHeights.TryGetValue(rowKey, out var ht) ? $" ht=\"{ht.ToString("R", CultureInfo.InvariantCulture)}\" customHeight=\"1\"" : "";
                sb.Append($"<row r=\"{rowKey + 1}\"{(sh.HiddenRows.Contains(rowKey) ? " hidden=\"1\"" : "")}{height}>");
                foreach (var ((r, c), cell) in byRow.GetValueOrDefault(rowKey) ?? [])
                {
                    var s = Style(cell); var sAttr = s > 0 ? $" s=\"{s}\"" : ""; var a = Addr.Name(r, c);
                    var v = calc.Value(sh, r, c);
                    if (cell.IsFormula)
                    {
                        var f = SecurityElement.Escape(Formula.ToExcelSafe(cell.Raw[1..]));
                        sb.Append(v.Kind switch
                        {
                            CellValue.K.Number => $"<c r=\"{a}\"{sAttr}><f>{f}</f><v>{v.Number.ToString("R", CultureInfo.InvariantCulture)}</v></c>",
                            CellValue.K.Bool => $"<c r=\"{a}\"{sAttr} t=\"b\"><f>{f}</f><v>{(v.Number != 0 ? 1 : 0)}</v></c>",
                            CellValue.K.Error => $"<c r=\"{a}\"{sAttr} t=\"e\"><f>{f}</f><v>{SecurityElement.Escape(Formula.ErrorToExcel(v.Text))}</v></c>",
                            _ => $"<c r=\"{a}\"{sAttr} t=\"str\"><f>{f}</f><v>{SecurityElement.Escape(v.Text)}</v></c>",
                        });
                    }
                    else sb.Append(v.Kind switch
                    {
                        CellValue.K.Empty => $"<c r=\"{a}\"{sAttr}/>",
                        CellValue.K.Number => $"<c r=\"{a}\"{sAttr}><v>{v.Number.ToString("R", CultureInfo.InvariantCulture)}</v></c>",
                        CellValue.K.Bool => $"<c r=\"{a}\"{sAttr} t=\"b\"><v>{(v.Number != 0 ? 1 : 0)}</v></c>",
                        _ => $"<c r=\"{a}\"{sAttr} t=\"s\"><v>{Str(cell.Raw.StartsWith('\'') ? cell.Raw[1..] : cell.Raw)}</v></c>",
                    });
                }
                sb.Append("</row>");
            }
            sb.Append("</sheetData>");
            if (sh.Protected) sb.Append("<sheetProtection sheet=\"1\" objects=\"1\" scenarios=\"1\"/>");
            if (sh.HiddenRows.Count > 0 && sh.MaxRow >= 0) sb.Append($"<autoFilter ref=\"A1:{Addr.Name(sh.MaxRow, Math.Max(0, sh.MaxCol))}\"/>");
            if (sh.Merges.Count > 0) sb.Append($"<mergeCells count=\"{sh.Merges.Count}\">{string.Concat(sh.Merges.Select(m => $"<mergeCell ref=\"{m.Name}\"/>"))}</mergeCells>");
            var prio = 1;
            foreach (var cr in sh.CondRules) sb.Append(CondXml(cr, prio++, Dxf));
            if (sh.Validations.Count > 0)
            {
                sb.Append($"<dataValidations count=\"{sh.Validations.Count}\">");
                foreach (var v in sh.Validations)
                    sb.Append($"<dataValidation type=\"list\" allowBlank=\"1\" showInputMessage=\"1\" showErrorMessage=\"1\" sqref=\"{v.Range}\"><formula1>{XmlText("\"" + string.Join(',', v.Items.Select(i => i.Replace(",", " ").Replace("\"", "'"))) + "\"")}</formula1></dataValidation>");
                sb.Append("</dataValidations>");
            }
            sb.Append("<pageMargins left=\"0.7\" right=\"0.7\" top=\"0.75\" bottom=\"0.75\" header=\"0.3\" footer=\"0.3\"/>");
            if (sh.Charts.Count > 0) sb.Append("<drawing r:id=\"rId1\"/>");
            if (sh.Cells.Any(kv => kv.Value.Note is { Length: > 0 })) sb.Append("<legacyDrawing r:id=\"rId3\"/>");
            sb.Append("</worksheet>");
            sheetXml.Add(sb.ToString());
        }

        var st = new StringBuilder(looks.StylesXml(dxfFills));

        var chartParts = ChartParts(doc, calc);
        chartParts.AddRange(NoteParts(doc));
        chartParts.AddRange(SheetRels(doc));
        using var fs = File.Create(path);
        using var z = new ZipArchive(fs, ZipArchiveMode.Create);
        void Add(string name, string content) { using var w = new StreamWriter(z.CreateEntry(name, CompressionLevel.Optimal).Open(), new UTF8Encoding(false)); w.Write(content); }
        Add("[Content_Types].xml", "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/><Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            string.Concat(doc.Sheets.Select((_, i) => $"<Override PartName=\"/xl/worksheets/sheet{i + 1}.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>")) +
            "<Default Extension=\"vml\" ContentType=\"application/vnd.openxmlformats-officedocument.vmlDrawing\"/>" +
            string.Concat(chartParts.Where(p => !p.Name.Contains("_rels") && !p.Name.EndsWith(".vml", StringComparison.Ordinal)).Select(p => $"<Override PartName=\"/{p.Name}\" ContentType=\"{(p.Name.Contains("/comments") ? "application/vnd.openxmlformats-officedocument.spreadsheetml.comments+xml" : p.Name.Contains("/drawings/") ? "application/vnd.openxmlformats-officedocument.drawing+xml" : "application/vnd.openxmlformats-officedocument.drawingml.chart+xml")}\"/>")) +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "<Override PartName=\"/xl/sharedStrings.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml\"/>" +
            "<Override PartName=\"/docProps/core.xml\" ContentType=\"application/vnd.openxmlformats-package.core-properties+xml\"/></Types>");
        Add("_rels/.rels", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{Pr}\"><Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument\" Target=\"xl/workbook.xml\"/><Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties\" Target=\"docProps/core.xml\"/></Relationships>");
        // Autor leer lassen: Trendo ist das Werkzeug, nicht der Verfasser (Vorgabe 2026-10-27)
        Add("docProps/core.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><cp:coreProperties xmlns:cp=\"http://schemas.openxmlformats.org/package/2006/metadata/core-properties\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\" xmlns:dcterms=\"http://purl.org/dc/terms/\" xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\"><dc:creator></dc:creator><dcterms:created xsi:type=\"dcterms:W3CDTF\">{DateTime.UtcNow:yyyy-MM-ddTHH:mm:ssZ}</dcterms:created></cp:coreProperties>");
        Add("xl/workbook.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><workbook xmlns=\"{S}\" xmlns:r=\"{R}\"><sheets>" +
            string.Concat(doc.Sheets.Select((s, i) => $"<sheet name=\"{SecurityElement.Escape(s.Name)}\" sheetId=\"{i + 1}\" r:id=\"rId{i + 1}\"/>")) + "</sheets></workbook>");
        Add("xl/_rels/workbook.xml.rels", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{Pr}\">" +
            string.Concat(doc.Sheets.Select((_, i) => $"<Relationship Id=\"rId{i + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet\" Target=\"worksheets/sheet{i + 1}.xml\"/>")) +
            $"<Relationship Id=\"rId{doc.Sheets.Count + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles\" Target=\"styles.xml\"/>" +
            $"<Relationship Id=\"rId{doc.Sheets.Count + 2}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/sharedStrings\" Target=\"sharedStrings.xml\"/></Relationships>");
        for (var i = 0; i < sheetXml.Count; i++) Add($"xl/worksheets/sheet{i + 1}.xml", sheetXml[i]);
        foreach (var (name, content) in chartParts) Add(name, content);
        Add("xl/styles.xml", st.ToString());
        Add("xl/sharedStrings.xml", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><sst xmlns=\"{S}\" count=\"{strings.Count}\" uniqueCount=\"{strings.Count}\">" +
            string.Concat(strings.Select(s => $"<si><t xml:space=\"preserve\">{SecurityElement.Escape(s)}</t></si>")) + "</sst>");
    }

    // ---------- Diagramme in XLSX (E2): echte DrawingML-Diagramme, die Excel und LibreOffice anzeigen ----------
    const string C = "http://schemas.openxmlformats.org/drawingml/2006/chart", A = "http://schemas.openxmlformats.org/drawingml/2006/main", Xdr = "http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing";

    static string XmlText(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    static string Ref(Sheet s, int r1, int c1, int r2, int c2) =>
        $"'{s.Name.Replace("'", "''")}'!${Addr.Col(c1)}${r1 + 1}" + (r1 == r2 && c1 == c2 ? "" : $":${Addr.Col(c2)}${r2 + 1}");

    static List<(string Name, string Content)> ChartParts(SheetDoc doc, SheetCalc calc)
    {
        var parts = new List<(string, string)>(); var dn = 0; var cn = 0;
        for (var si = 0; si < doc.Sheets.Count; si++)
        {
            var sh = doc.Sheets[si]; if (sh.Charts.Count == 0) continue;
            dn++;
            var dr = new StringBuilder($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><xdr:wsDr xmlns:xdr=\"{Xdr}\" xmlns:a=\"{A}\" xmlns:r=\"{R}\" xmlns:c=\"{C}\">");
            var drRels = new StringBuilder($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{Pr}\">");
            var col = Math.Max(0, sh.MaxCol) + 2;
            for (var k = 0; k < sh.Charts.Count; k++)
            {
                var ch = sh.Charts[k]; cn++;
                var row = 1 + k * 17;
                dr.Append($"<xdr:twoCellAnchor><xdr:from><xdr:col>{col}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>{row}</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:from><xdr:to><xdr:col>{col + 8}</xdr:col><xdr:colOff>0</xdr:colOff><xdr:row>{row + 15}</xdr:row><xdr:rowOff>0</xdr:rowOff></xdr:to>");
                dr.Append($"<xdr:graphicFrame macro=\"\"><xdr:nvGraphicFramePr><xdr:cNvPr id=\"{k + 2}\" name=\"{SecurityElement.Escape(ch.Title)}\"/><xdr:cNvGraphicFramePr/></xdr:nvGraphicFramePr><xdr:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"0\" cy=\"0\"/></xdr:xfrm>");
                dr.Append($"<a:graphic><a:graphicData uri=\"{C}\"><c:chart r:id=\"rId{k + 1}\"/></a:graphicData></a:graphic></xdr:graphicFrame><xdr:clientData/></xdr:twoCellAnchor>");
                drRels.Append($"<Relationship Id=\"rId{k + 1}\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/chart\" Target=\"../charts/chart{cn}.xml\"/>");
                parts.Add(($"xl/charts/chart{cn}.xml", ChartXml(sh, calc, ch)));
            }
            dr.Append("</xdr:wsDr>"); drRels.Append("</Relationships>");
            parts.Add(($"xl/drawings/drawing{dn}.xml", dr.ToString()));
            parts.Add(($"xl/drawings/_rels/drawing{dn}.xml.rels", drRels.ToString()));
        }
        return parts;
    }

    internal static string ChartXml(Sheet sh, SheetCalc calc, SheetChart ch)
    {
        var lay = ChartData.Analyze(sh, calc, ch.Range);
        var sb = new StringBuilder($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><c:chartSpace xmlns:c=\"{C}\" xmlns:a=\"{A}\" xmlns:r=\"{R}\"><c:chart>");
        sb.Append($"<c:title><c:tx><c:rich><a:bodyPr/><a:p><a:r><a:t>{SecurityElement.Escape(ch.Title)}</a:t></a:r></a:p></c:rich></c:tx><c:overlay val=\"0\"/></c:title><c:autoTitleDeleted val=\"0\"/><c:plotArea><c:layout/>");
        sb.Append(ch.Kind switch
        {
            ChartKind.Kreis => "<c:pieChart><c:varyColors val=\"1\"/>",
            ChartKind.Linie => "<c:lineChart><c:grouping val=\"standard\"/><c:varyColors val=\"0\"/>",
            _ => "<c:barChart><c:barDir val=\"col\"/><c:grouping val=\"clustered\"/><c:varyColors val=\"0\"/>",
        });
        var cols = ch.Kind == ChartKind.Kreis ? lay.SeriesCols.Take(1) : lay.SeriesCols;
        var i = 0;
        foreach (var c in cols)
        {
            sb.Append($"<c:ser><c:idx val=\"{i}\"/><c:order val=\"{i}\"/>");
            sb.Append(lay.Header ? $"<c:tx><c:strRef><c:f>{XmlText(Ref(sh, lay.Top, c, lay.Top, c))}</c:f></c:strRef></c:tx>" : $"<c:tx><c:v>Reihe {Addr.Col(c)}</c:v></c:tx>");
            if (ch.Colors?.ElementAtOrDefault(i) is { Length: >= 7 } color) sb.Append($"<c:spPr><a:solidFill><a:srgbClr val=\"{color.TrimStart('#').ToUpperInvariant()[^6..]}\"/></a:solidFill></c:spPr>");
            if (ch.Kind == ChartKind.Linie) sb.Append("<c:marker><c:symbol val=\"circle\"/></c:marker>");
            if (lay.LabelCol) sb.Append($"<c:cat><c:strRef><c:f>{XmlText(Ref(sh, lay.First, lay.Left, lay.Bottom, lay.Left))}</c:f></c:strRef></c:cat>");
            sb.Append($"<c:val><c:numRef><c:f>{XmlText(Ref(sh, lay.First, c, lay.Bottom, c))}</c:f></c:numRef></c:val>");
            if (ch.Kind == ChartKind.Linie) sb.Append("<c:smooth val=\"0\"/>");
            sb.Append("</c:ser>"); i++;
        }
        if (ch.Kind == ChartKind.Kreis) sb.Append("<c:firstSliceAng val=\"0\"/></c:pieChart>");
        else
        {
            sb.Append(ch.Kind == ChartKind.Linie ? "<c:marker val=\"1\"/><c:axId val=\"1001\"/><c:axId val=\"1002\"/></c:lineChart>" : "<c:axId val=\"1001\"/><c:axId val=\"1002\"/></c:barChart>");
            sb.Append($"<c:catAx><c:axId val=\"1001\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"b\"/>{AxisTitle(ch.XTitle)}<c:crossAx val=\"1002\"/></c:catAx>");
            sb.Append($"<c:valAx><c:axId val=\"1002\"/><c:scaling><c:orientation val=\"minMax\"/></c:scaling><c:delete val=\"0\"/><c:axPos val=\"l\"/><c:majorGridlines/>{AxisTitle(ch.YTitle)}<c:crossAx val=\"1001\"/></c:valAx>");
        }
        sb.Append("</c:plotArea>");
        if (ch.Legend != "none") sb.Append($"<c:legend><c:legendPos val=\"{(ch.Legend is "r" or "l" or "t" or "tr" ? ch.Legend : "b")}\"/><c:overlay val=\"0\"/></c:legend>");
        sb.Append("<c:plotVisOnly val=\"1\"/></c:chart></c:chartSpace>");
        return sb.ToString();
    }

    static string AxisTitle(string? t) => string.IsNullOrEmpty(t) ? "" : $"<c:title><c:tx><c:rich><a:bodyPr/><a:p><a:r><a:t>{SecurityElement.Escape(t)}</a:t></a:r></a:p></c:rich></c:tx><c:overlay val=\"0\"/></c:title>";

    /// <summary>Diagramme eines Blatts lesen: Art, Titel und den Bereich aus allen Bezügen (Kopf, Beschriftung, Werte).</summary>
    static void ReadCharts(ExtraParts parts, string sheetPath, XElement ws, Sheet sh)
    {
        static string Dir(string file) { var i = file.LastIndexOf('/'); return i < 0 ? "" : file[..i]; }
        static string Resolve(string baseFile, string target)
        {
            if (target.StartsWith('/')) return target[1..];
            var parts = Dir(baseFile).Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
            foreach (var seg in target.Split('/')) { if (seg == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); } else if (seg != ".") parts.Add(seg); }
            return string.Join('/', parts);
        }
        static string RelsOf(string file) => $"{Dir(file)}/_rels/{file[(file.LastIndexOf('/') + 1)..]}.rels";
        XNamespace c = C;
        var did = (string?)ws.Element(S + "drawing")?.Attribute(R + "id"); if (did is null) return;
        var drTarget = RelTargets(parts.Load(RelsOf(sheetPath))).GetValueOrDefault(did); if (drTarget is null) return;
        var drPath = Resolve(sheetPath, drTarget); var drawing = parts.Load(drPath); if (drawing is null) return;
        var drRels = RelTargets(parts.Load(RelsOf(drPath)));
        foreach (var chartEl in drawing.Descendants(c + "chart"))
        {
            parts.CountAnchor();
            var target = drRels.GetValueOrDefault((string?)chartEl.Attribute(R + "id") ?? NoId); if (target is null) continue;
            var chartPath = Resolve(drPath, target);
            if (!parts.Charts.TryGetValue(chartPath, out var chart)) parts.Charts[chartPath] = chart = ParseChart(parts.Load(chartPath));
            if (chart is not null) sh.Charts.Add(chart);
        }
    }

    /// <summary>Art, Titel und Bereich eines Diagramms; null, wenn es nichts Darstellbares enthält.</summary>
    static SheetChart? ParseChart(XDocument? chart)
    {
        XNamespace c = C, a = A;
        if (chart?.Root is null) return null;
        var plot = chart.Root.Descendants(c + "plotArea").FirstOrDefault(); if (plot is null) return null;
        var kind = plot.Elements().Any(e => e.Name.LocalName is "pieChart" or "pie3DChart" or "doughnutChart") ? ChartKind.Kreis
            : plot.Elements().Any(e => e.Name.LocalName is "lineChart" or "line3DChart" or "scatterChart" or "areaChart") ? ChartKind.Linie : ChartKind.Balken;
        int t = int.MaxValue, l = int.MaxValue, b = -1, rr = -1;
        foreach (var f in plot.Outermost(c + "f").Select(x => x.Value))
        {
            var bang = f.LastIndexOf('!'); var body = (bang >= 0 ? f[(bang + 1)..] : f).Replace("$", "").Trim('(', ')');
            var ends = body.Split(':');
            if (!Addr.TryParse(ends[0], out var p1) || !Addr.TryParse(ends[^1], out var p2)) continue;
            t = Math.Min(t, Math.Min(p1.Row, p2.Row)); l = Math.Min(l, Math.Min(p1.Col, p2.Col)); b = Math.Max(b, Math.Max(p1.Row, p2.Row)); rr = Math.Max(rr, Math.Max(p1.Col, p2.Col));
        }
        if (b < 0) return null;
        var titleEl = chart.Root.Element(c + "chart")?.Element(c + "title");
        var title = titleEl is null ? "" : string.Concat(titleEl.Outermost(a + "t").Select(x => x.Value));
        // T-0701: Achsentitel, Reihenfarben und Legende bleiben erhalten
        string? Axis(string ax) => plot.Element(c + ax)?.Element(c + "title") is { } at ? string.Concat(at.Outermost(a + "t").Select(x => x.Value)) is { Length: > 0 } s ? s : null : null;
        var colors = plot.Elements().Where(e => e.Name.LocalName.EndsWith("Chart", StringComparison.Ordinal)).SelectMany(e => e.Elements(c + "ser"))
            .Select(s => (string?)s.Element(c + "spPr")?.Element(a + "solidFill")?.Element(a + "srgbClr")?.Attribute("val") is { Length: 6 } v ? "#" + v.ToUpperInvariant() : null).ToList();
        var legendEl = chart.Root.Element(c + "chart")?.Element(c + "legend");
        var legend = legendEl is null ? "none" : (string?)legendEl.Element(c + "legendPos")?.Attribute("val") is { } lp && lp != "b" ? lp : null;
        return new SheetChart(kind, $"{Addr.Name(t, l)}:{Addr.Name(b, rr)}", title.Length > 0 ? title : "Diagramm", Axis("catAx") ?? Axis("dateAx"), Axis("valAx"),
            colors.Any(x => x is not null) ? colors : null, legend);
    }

    const string NoId = "\0"; // Beziehung oder Verweis ohne Id: passen wie bisher zueinander
    const int MaxPartName = ushort.MaxValue; // länger kann ein Name im ZIP-Verzeichnis nicht sein

    /// <summary>Beziehungen nach Id; bei doppelter Id gilt die erste. Überlange Ziele können auf nichts zeigen und zählen wie fehlende, damit sie nicht je Verweis verarbeitet werden.</summary>
    static Dictionary<string, string?> RelTargets(XDocument? rels)
    {
        var map = new Dictionary<string, string?>();
        foreach (var rel in rels?.Root?.Elements(Pr + "Relationship") ?? [])
            map.TryAdd((string?)rel.Attribute("Id") ?? NoId, rel.Attribute("Target")?.Value is { Length: <= MaxPartName } target ? target : null);
        return map;
    }

    /// <summary>Gemeinsame Rechnung einer Mappe für alles, was Blätter zusätzlich lesen (Notizen, Zeichnungen, Diagramme).
    /// Viele Blätter dürfen auf dieselbe Nebendatei zeigen; die ZIP-Prüfung zählt sie aber nur einmal.</summary>
    sealed class ExtraParts(ZipArchive zip)
    {
        long _bytes; int _anchors;
        /// <summary>Gelesene Diagramme je Ziel: Eine Mappe enthält höchstens so viele davon, wie sie Einträge hat.</summary>
        public Dictionary<string, SheetChart?> Charts { get; } = [];
        /// <summary>Eine Grenze wurde überschritten. Dann ist die Datei präpariert und wird abgelehnt, statt still ohne Beigaben zu öffnen.</summary>
        public bool Over { get; private set; }

        public ZipArchiveEntry? Entry(string name)
        {
            if (zip.GetEntry(name) is not { } e) return null;
            Spend(e.Length);
            return e;
        }

        /// <summary>Bucht Arbeit, die einem nochmaligen Lesen entspricht.</summary>
        public void Spend(long bytes)
        {
            _bytes += bytes;
            if (_bytes > OfficeZip.MaxTotalBytes) throw Fail($"Notizen, Listen und Diagramme wären zusammen über {OfficeZip.MaxTotalBytes / 1048576} MB groß.");
        }

        public XDocument? Load(string name) => Entry(name)?.LoadXml();

        public void CountAnchor()
        {
            if (++_anchors > OfficeZip.MaxEntries) throw Fail($"zu viele Diagramme (erlaubt {OfficeZip.MaxEntries}).");
        }

        InvalidDataException Fail(string why) { Over = true; return OfficeZip.Bad(why); }
    }

    // ---------- E5/E6/E9 in XLSX ----------
    static string Inv(double d) => d.ToString("R", CultureInfo.InvariantCulture);

    static string CondXml(CondRule r, int prio, Func<string, int> dxf)
    {
        var body = r.Kind switch
        {
            CondKind.Farbskala => $"<cfRule type=\"colorScale\" priority=\"{prio}\"><colorScale><cfvo type=\"min\"/><cfvo type=\"percentile\" val=\"50\"/><cfvo type=\"max\"/><color rgb=\"FFF8696B\"/><color rgb=\"FFFFEB84\"/><color rgb=\"FF63BE7B\"/></colorScale></cfRule>",
            CondKind.Datenbalken => $"<cfRule type=\"dataBar\" priority=\"{prio}\"><dataBar><cfvo type=\"min\"/><cfvo type=\"max\"/><color rgb=\"{Argb(r.Fill)}\"/></dataBar></cfRule>",
            _ when r.Op == CondOp.Enthaelt => $"<cfRule type=\"containsText\" dxfId=\"{dxf(r.Fill)}\" priority=\"{prio}\" operator=\"containsText\" text=\"{SecurityElement.Escape(r.Text ?? "")}\"><formula>NOT(ISERROR(SEARCH(\"{XmlText((r.Text ?? "").Replace("\"", "\"\""))}\",{Addr.Name(Addr.Range(r.Range.Contains(':') ? r.Range : r.Range + ":" + r.Range).Top, Addr.Range(r.Range.Contains(':') ? r.Range : r.Range + ":" + r.Range).Left)})))</formula></cfRule>",
            _ => $"<cfRule type=\"cellIs\" dxfId=\"{dxf(r.Fill)}\" priority=\"{prio}\" operator=\"{r.Op switch { CondOp.Groesser => "greaterThan", CondOp.Kleiner => "lessThan", CondOp.Zwischen => "between", _ => "equal" }}\"><formula>{Inv(r.V1)}</formula>{(r.Op == CondOp.Zwischen ? $"<formula>{Inv(r.V2)}</formula>" : "")}</cfRule>",
        };
        return $"<conditionalFormatting sqref=\"{r.Range}\">{body}</conditionalFormatting>";
    }

    static string Argb(string hex) { var h = hex.TrimStart('#').ToUpperInvariant(); return h.Length == 6 ? "FF" + h : h; }

    /// <summary>Notizen: comments{n}.xml (Inhalt, ohne Autorname) und vmlDrawing{n}.vml (damit Excel die Notiz-Markierung zeigt).</summary>
    static List<(string Name, string Content)> NoteParts(SheetDoc doc)
    {
        var parts = new List<(string, string)>(); var n = 0;
        for (var si = 0; si < doc.Sheets.Count; si++)
        {
            var notes = doc.Sheets[si].Cells.Where(kv => kv.Value.Note is { Length: > 0 }).OrderBy(kv => kv.Key.Row).ThenBy(kv => kv.Key.Col).ToList();
            if (notes.Count == 0) continue;
            n++;
            var cm = new StringBuilder($"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><comments xmlns=\"{S}\"><authors><author></author></authors><commentList>");
            foreach (var ((r, c), cell) in notes) cm.Append($"<comment ref=\"{Addr.Name(r, c)}\" authorId=\"0\"><text><r><t xml:space=\"preserve\">{SecurityElement.Escape(cell.Note)}</t></r></text></comment>");
            cm.Append("</commentList></comments>");
            parts.Add(($"xl/comments{n}.xml", cm.ToString()));
            var vml = new StringBuilder("<xml xmlns:v=\"urn:schemas-microsoft-com:vml\" xmlns:o=\"urn:schemas-microsoft-com:office:office\" xmlns:x=\"urn:schemas-microsoft-com:office:excel\">");
            vml.Append($"<o:shapelayout v:ext=\"edit\"><o:idmap v:ext=\"edit\" data=\"{n}\"/></o:shapelayout><v:shapetype id=\"_x0000_t202\" coordsize=\"21600,21600\" o:spt=\"202\" path=\"m,l,21600r21600,l21600,xe\"><v:stroke joinstyle=\"miter\"/><v:path gradientshapeok=\"t\" o:connecttype=\"rect\"/></v:shapetype>");
            var k = 0;
            foreach (var ((r, c), _) in notes)
                vml.Append($"<v:shape id=\"_x0000_s{n * 1024 + 1 + k++}\" type=\"#_x0000_t202\" style=\"position:absolute;margin-left:60pt;margin-top:2pt;width:120pt;height:60pt;z-index:{k};visibility:hidden\" fillcolor=\"#ffffe1\" o:insetmode=\"auto\"><v:fill color2=\"#ffffe1\"/><v:shadow on=\"t\" color=\"black\" obscured=\"t\"/><v:path o:connecttype=\"none\"/><v:textbox style=\"mso-direction-alt:auto\"><div style=\"text-align:left\"></div></v:textbox><x:ClientData ObjectType=\"Note\"><x:MoveWithCells/><x:SizeWithCells/><x:Anchor>{c + 1}, 15, {r}, 2, {c + 3}, 15, {r + 4}, 16</x:Anchor><x:AutoFill>False</x:AutoFill><x:Row>{r}</x:Row><x:Column>{c}</x:Column></x:ClientData></v:shape>");
            vml.Append("</xml>");
            parts.Add(($"xl/drawings/vmlDrawing{n}.vml", vml.ToString()));
        }
        return parts;
    }

    /// <summary>Beziehungen je Blatt: rId1 Diagramme, rId2 Notizen, rId3 Notiz-Zeichnung (VML).</summary>
    static List<(string Name, string Content)> SheetRels(SheetDoc doc)
    {
        var parts = new List<(string, string)>(); var dn = 0; var nn = 0;
        for (var si = 0; si < doc.Sheets.Count; si++)
        {
            var sh = doc.Sheets[si]; var rels = new StringBuilder();
            if (sh.Charts.Count > 0) rels.Append($"<Relationship Id=\"rId1\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing\" Target=\"../drawings/drawing{++dn}.xml\"/>");
            if (sh.Cells.Any(kv => kv.Value.Note is { Length: > 0 }))
            {
                nn++;
                rels.Append($"<Relationship Id=\"rId2\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/comments\" Target=\"../comments{nn}.xml\"/>");
                rels.Append($"<Relationship Id=\"rId3\" Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/vmlDrawing\" Target=\"../drawings/vmlDrawing{nn}.vml\"/>");
            }
            if (rels.Length > 0) parts.Add(($"xl/worksheets/_rels/sheet{si + 1}.xml.rels", $"<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?><Relationships xmlns=\"{Pr}\">{rels}</Relationships>"));
        }
        return parts;
    }

    static string SheetRelsPath(string sheetPath) { var i = sheetPath.LastIndexOf('/'); return $"{sheetPath[..i]}/_rels/{sheetPath[(i + 1)..]}.rels"; }

    static string ResolvePath(string baseFile, string target)
    {
        if (target.StartsWith('/')) return target[1..];
        var parts = baseFile[..baseFile.LastIndexOf('/')].Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        foreach (var seg in target.Split('/')) { if (seg == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); } else if (seg != ".") parts.Add(seg); }
        return string.Join('/', parts);
    }

    /// <summary>Blattschutz, bedingte Formate, Auswahllisten und Notizen lesen.</summary>
    static void ReadExtras(ExtraParts parts, string sheetPath, XElement ws, Sheet sh, List<string?> dxfFills)
    {
        if (ws.Element(S + "sheetProtection") is { } prot && (string?)prot.Attribute("sheet") is "1" or "true") sh.Protected = true;
        foreach (var cf in ws.Elements(S + "conditionalFormatting"))
        {
            var range = ((string?)cf.Attribute("sqref") ?? "").Split(' ')[0]; if (range.Length == 0) continue;
            foreach (var rule in cf.Elements(S + "cfRule"))
            {
                var type = (string?)rule.Attribute("type"); var fill = (int?)rule.Attribute("dxfId") is int di && di < dxfFills.Count ? dxfFills[di] ?? "#FFFDE2E2" : "#FFFDE2E2";
                var formulas = rule.Elements(S + "formula").Select(f => double.TryParse(f.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : (double?)null).ToList();
                switch (type)
                {
                    case "colorScale": sh.CondRules.Add(new CondRule(range, CondKind.Farbskala)); break;
                    case "dataBar":
                        var col = (string?)rule.Descendants(S + "color").FirstOrDefault()?.Attribute("rgb");
                        sh.CondRules.Add(new CondRule(range, CondKind.Datenbalken, Fill: col is { Length: >= 6 } ? "#" + col.ToUpperInvariant() : "#FF63A0F0")); break;
                    case "containsText": sh.CondRules.Add(new CondRule(range, CondKind.Regel, CondOp.Enthaelt, Fill: fill, Text: (string?)rule.Attribute("text"))); break;
                    case "cellIs" when formulas.Count > 0 && formulas[0] is double v1:
                        var op = (string?)rule.Attribute("operator") switch { "greaterThan" => CondOp.Groesser, "lessThan" => CondOp.Kleiner, "between" => CondOp.Zwischen, "equal" => CondOp.Gleich, _ => (CondOp?)null };
                        if (op is { } o) sh.CondRules.Add(new CondRule(range, CondKind.Regel, o, v1, formulas.ElementAtOrDefault(1) ?? 0, fill));
                        break;
                }
            }
        }
        foreach (var dv in ws.Element(S + "dataValidations")?.Elements(S + "dataValidation") ?? [])
        {
            var f1 = dv.Element(S + "formula1")?.Value ?? "";
            if ((string?)dv.Attribute("type") != "list" || f1.Length < 2 || f1[0] != '"') continue;
            var items = f1.Trim('"').Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList(); // einmal zerlegen, alle Bereiche teilen sich die Liste
            foreach (var range in ((string?)dv.Attribute("sqref") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                parts.Spend(f1.Length + range.Length); // jeder Bereich kostet beim Anzeigen und Speichern die ganze Liste
                sh.Validations.Add(new ValidationRule(range, items));
            }
        }
        var rels = parts.Load(SheetRelsPath(sheetPath)); if (rels is null) return;
        var target = rels.Root?.Elements(Pr + "Relationship").FirstOrDefault(r => ((string?)r.Attribute("Type"))?.EndsWith("/comments", StringComparison.Ordinal) == true)?.Attribute("Target")?.Value;
        if (target is null || parts.Entry(ResolvePath(sheetPath, target)) is not { } ce) return;
        var notes = new List<(int Row, int Col, string Text)>(); // erst nach fehlerfreiem Lesen übernehmen: kaputte Notizdatei = keine Notizen
        ce.ReadXml(x =>
        {
            MoveToRoot(x);
            var listDone = false;
            ForEachChild(x, list =>
            {
                if (listDone || !IsS(list, "commentList")) { list.Skip(); return; }
                listDone = true;
                ForEachChild(list, cm =>
                {
                    if (!IsS(cm, "comment")) { cm.Skip(); return; }
                    var known = Addr.TryParse(cm.GetAttribute("ref") ?? "", out var rc);
                    var text = AllTexts(cm); // liest verschachtelte <t> nur einmal, statt sie je Ebene erneut zu kopieren
                    if (known) notes.Add((rc.Row, rc.Col, text));
                });
            });
        });
        foreach (var n in notes) sh.GetOrAdd(n.Row, n.Col).Note = n.Text;
    }

    // ---------- XLSX lesen ----------
    /// <summary>T-0701: Trendos Format plus – wenn es nicht genau Trendos eigenes ist – der Code, der unverändert erhalten bleibt.</summary>
    static (NumFmt, string?) NumFormat(int id, string? custom)
    {
        if (custom is null)
        {
            if (id is 0 or 3 or 4 or 10 or 49) return (FromNumFmt(id, null), null);
            return (FromNumFmt(id, null), SheetNumberFormat.Builtin.GetValueOrDefault(id));
        }
        foreach (var f in new[] { NumFmt.Euro, NumFmt.Datum, NumFmt.DatumZeit }) if (custom == NumFmtCode(f)) return (f, null);
        if (SheetNumberFormat.BuiltinId(custom) is int b and (0 or 3 or 4 or 10 or 49)) return (FromNumFmt(b, null), null);
        return (FromNumFmt(id, custom), custom);
    }

    static NumFmt FromNumFmt(int id, string? code)
    {
        switch (id)
        {
            case 0: return NumFmt.Standard;
            case 1 or 3 or 37 or 38: return NumFmt.Ganzzahl;
            case 2 or 4 or 39 or 40: return NumFmt.Zahl;
            case 9 or 10: return NumFmt.Prozent;
            case >= 14 and <= 17: return NumFmt.Datum;
            case 22: return NumFmt.DatumZeit;
            case 49: return NumFmt.Text;
        }
        if (code is null) return NumFmt.Standard;
        var c = code.ToUpperInvariant();
        if (c.Contains('€') || c.Contains("EUR")) return NumFmt.Euro;
        if (c.Contains('%')) return NumFmt.Prozent;
        if (c.Contains("YY") || c.Contains("JJ")) return c.Contains("HH") || c.Contains("H:") ? NumFmt.DatumZeit : NumFmt.Datum;
        if (c == "@") return NumFmt.Text;
        if (c.Contains("0.00") || c.Contains("0,00")) return NumFmt.Zahl;
        if (c.Contains("#,##0") || c == "0") return NumFmt.Ganzzahl;
        return NumFmt.Standard;
    }

    public static SheetDoc ReadXlsx(string path)
    {
        using var z = OfficeZip.OpenRead(path);
        XDocument? Load(string name) { var e = z.GetEntry(name); if (e is null) return null; return e.LoadXml(); }
        var wb = Load("xl/workbook.xml") ?? throw new InvalidDataException("Keine Excel-Mappe (workbook.xml fehlt).");
        var rels = Load("xl/_rels/workbook.xml.rels");
        var shared = z.GetEntry("xl/sharedStrings.xml") is { } sharedEntry ? ReadSharedStrings(sharedEntry) : [];
        var stDoc = Load("xl/styles.xml");
        var dxfFills = stDoc?.Root?.Element(S + "dxfs")?.Elements(S + "dxf").Select(d => (string?)(d.Descendants(S + "bgColor").FirstOrDefault() ?? d.Descendants(S + "fgColor").FirstOrDefault())?.Attribute("rgb") is { Length: >= 6 } rgb ? "#" + rgb.ToUpperInvariant() : null).ToList() ?? [];
        var relTargets = RelTargets(rels);
        var doc = new SheetDoc(); doc.Sheets.Clear();
        // T-0701: Farben aus dem Design der Mappe (theme) werden feste Farben
        var themeTarget = rels?.Root?.Elements(Pr + "Relationship").FirstOrDefault(r => ((string?)r.Attribute("Type"))?.EndsWith("/theme", StringComparison.Ordinal) == true)?.Attribute("Target")?.Value;
        XDocument? theme = null;
        if (themeTarget is { Length: <= MaxPartName }) { try { theme = Load(themeTarget.StartsWith('/') ? themeTarget[1..] : "xl/" + themeTarget); } catch (System.Xml.XmlException) { } }
        var xfs = SheetStyles.ReadLooks(stDoc, SheetStyles.ThemeColors(theme), doc, NumFormat);

        var escaped = new string?[shared.Count]; // jeder gemeinsame Text wird nur einmal auf Zahl/Datum geprüft, auch wenn er tausendfach vorkommt
        string EscapedShared(int idx) { var text = shared[idx]; return escaped[idx] ??= Escape(text); }

        var sharedF = new Dictionary<string, (string Raw, int Row, int Col)>();
        void ReadCell(XmlReader x, Sheet sh)
        {
            var (r, ci) = Addr.Parse(x.GetAttribute("r")!);
            var t = x.GetAttribute("t") ?? "n";
            var style = x.GetAttribute("s") is { } sa && XmlConvert.ToInt32(sa) is var si && si < xfs.Count ? xfs[si] : SheetStyles.Look.None;
            string? v = null, f = null, fType = null, fSi = null; TextParts inline = default;
            if (x.IsEmptyElement) x.Read();
            else
            {
                var depth = x.Depth; x.Read();
                while (x.Depth > depth)
                {
                    if (IsS(x, "t")) inline.Add(ElementText(x));
                    else if (x.Depth == depth + 1 && v is null && IsS(x, "v")) v = ElementText(x);
                    else if (x.Depth == depth + 1 && f is null && IsS(x, "f")) { fType = x.GetAttribute("t"); fSi = x.GetAttribute("si"); f = ElementText(x); }
                    else x.Read();
                }
                x.Read();
            }
            string raw;
            // T-0701: gemeinsame Formel – die erste Zelle trägt sie, die Folgezellen nur die Nummer; dort wird sie wie beim Kopieren verschoben
            if (fType == "shared" && fSi is not null && string.IsNullOrEmpty(f) && sharedF.TryGetValue(fSi, out var master)) raw = Formula.CopyRefs(master.Raw, r - master.Row, ci - master.Col);
            else if (!string.IsNullOrEmpty(f))
            {
                raw = "=" + Formula.FromExcelSafe(f);
                if (fType == "shared" && fSi is not null) sharedF[fSi] = (raw, r, ci);
            }
            else raw = t switch
            {
                "s" => int.TryParse(v, out var idx) && idx < shared.Count ? EscapedShared(idx) : "",
                "inlineStr" => Escape(inline.ToString()),
                "b" => v == "1" ? "WAHR" : "FALSCH",
                "e" => "'" + (v ?? ""),
                "str" => Escape(v ?? ""),
                _ => v is null ? "" : NumberRaw(double.Parse(v, CultureInfo.InvariantCulture), style.Fmt),
            };
            if (raw.Length == 0 && !style.Any) return;
            var cell = sh.GetOrAdd(r, ci);
            style.Apply(cell); cell.Raw = raw;
        }

        void ReadRow(XmlReader x, Sheet sh)
        {
            if (x.GetAttribute("hidden") is "1" or "true" && x.GetAttribute("r") is { } hr) sh.HiddenRows.Add(XmlConvert.ToInt32(hr) - 1);
            if (x.GetAttribute("customHeight") is "1" or "true" && x.GetAttribute("r") is { } hr2 && double.TryParse(x.GetAttribute("ht"), NumberStyles.Float, CultureInfo.InvariantCulture, out var ht) && ht >= 0)
                sh.RowHeights[XmlConvert.ToInt32(hr2) - 1] = Math.Round(ht, 2);
            ForEachChild(x, c => { if (IsS(c, "c")) ReadCell(c, sh); else c.Skip(); });
        }

        long sheetBytes = 0; var seenParts = new HashSet<string>(); var extras = new ExtraParts(z);
        foreach (var sheetEl in wb.Root!.Element(S + "sheets")!.Elements(S + "sheet"))
        {
            // Viele Blätter dürfen auf denselben Eintrag zeigen; die ZIP-Prüfung zählt ihn aber nur einmal.
            if (doc.Sheets.Count >= OfficeZip.MaxEntries) throw OfficeZip.Bad($"zu viele Blätter (erlaubt {OfficeZip.MaxEntries}).");
            var name = (string)sheetEl.Attribute("name")!;
            var rid = (string?)sheetEl.Attribute(R + "id");
            var target = relTargets.GetValueOrDefault(rid ?? NoId) ?? "worksheets/sheet1.xml";
            target = target.StartsWith('/') ? target[1..] : "xl/" + target;
            var sh = new Sheet(name); doc.Sheets.Add(sh);
            if (z.GetEntry(target) is not { } sheetPart) continue;
            sheetBytes += sheetPart.Length;
            if (sheetBytes > OfficeZip.MaxTotalBytes) throw OfficeZip.Bad($"die Blätter wären zusammen über {OfficeZip.MaxTotalBytes / 1048576} MB groß.");
            var firstUse = seenParts.Add(target);
            sharedF.Clear();
            var ws = ReadWorksheet(sheetPart, x => ReadRow(x, sh));
            foreach (var mc in ws.Element(S + "mergeCells")?.Elements(S + "mergeCell") ?? [])
                if (((string?)mc.Attribute("ref"))?.Split(':') is [var a1, var b1] && Addr.TryParse(a1, out var p1) && Addr.TryParse(b1, out var p2) && sh.Merges.Count < OfficeZip.MaxEntries)
                    sh.Merges.Add(new MergeRange(Math.Min(p1.Row, p2.Row), Math.Min(p1.Col, p2.Col), Math.Max(p1.Row, p2.Row), Math.Max(p1.Col, p2.Col)));
            if (ws.Element(S + "sheetViews")?.Element(S + "sheetView")?.Element(S + "pane") is { } pane && (string?)pane.Attribute("state") is "frozen" or "frozenSplit")
            { sh.FreezeRows = (int?)(double?)pane.Attribute("ySplit") ?? 0; sh.FreezeCols = (int?)(double?)pane.Attribute("xSplit") ?? 0; }
            if (firstUse)
            {
                try { ReadExtras(extras, target, ws, sh, dxfFills); } catch (Exception e) when (!extras.Over && e is System.Xml.XmlException or InvalidDataException or ArgumentException or FormatException) { }
                try { ReadCharts(extras, target, ws, sh); } catch (Exception e) when (!extras.Over && e is System.Xml.XmlException or InvalidDataException or ArgumentException) { } // Diagramme sind Beigabe – Zellen trotzdem lesen
            }
            var colsLeft = Addr.MaxCols; // echte Spaltenangaben überschneiden sich nicht
            foreach (var col in ws.Element(S + "cols")?.Elements(S + "col") ?? [])
            {
                var min = (int)col.Attribute("min")! - 1; var max = Math.Min(Math.Min((int)col.Attribute("max")! - 1, min + 200), Addr.MaxCols - 1);
                if (double.TryParse((string?)col.Attribute("width"), NumberStyles.Float, CultureInfo.InvariantCulture, out var w) && (string?)col.Attribute("customWidth") is "1" or "true")
                    for (var c = min; c <= max && colsLeft > 0; c++, colsLeft--) sh.ColWidths[c] = Math.Round(w, 2);
            }
        }
        if (doc.Sheets.Count == 0) doc.Sheets.Add(new Sheet("Tabelle1"));
        return doc;
    }

    static bool IsS(XmlReader x, string name) => x.NodeType == XmlNodeType.Element && x.LocalName == name && x.NamespaceURI == S.NamespaceName;

    /// <summary>Sammelt Textstücke in linearer Zeit: Eine präparierte Datei mit Hunderttausenden Stücken darf nicht durch wiederholtes Kopieren alles anhalten (T-0255).</summary>
    struct TextParts
    {
        string? _first; StringBuilder? _more;
        public void Add(string part) { if (_first is null) _first = part; else (_more ??= new StringBuilder(_first)).Append(part); }
        public override readonly string ToString() => _more?.ToString() ?? _first ?? "";
    }

    /// <summary>Text eines Elements samt Unterelementen; der Leser steht danach hinter dem Element.</summary>
    static string ElementText(XmlReader x)
    {
        if (x.IsEmptyElement) { x.Read(); return ""; }
        var depth = x.Depth; TextParts text = default; x.Read();
        while (x.Depth > depth)
        {
            if (x.NodeType is XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace) text.Add(x.Value);
            x.Read();
        }
        x.Read();
        return text.ToString();
    }

    /// <summary>Zum Wurzelelement gehen; eine Datei ohne Wurzel ist wie beim XDocument ein XML-Fehler.</summary>
    static void MoveToRoot(XmlReader x)
    {
        if (x.MoveToContent() != XmlNodeType.Element) throw new XmlException("Die Datei enthält kein Wurzelelement.");
    }

    /// <summary>Ruft <paramref name="child"/> für jedes direkte Unterelement auf; es muss den Leser hinter das Unterelement bewegen.</summary>
    static void ForEachChild(XmlReader x, Action<XmlReader> child)
    {
        if (x.IsEmptyElement) { x.Read(); return; }
        var depth = x.Depth; x.Read();
        while (x.Depth > depth)
        {
            if (x.NodeType == XmlNodeType.Element) child(x);
            else x.Read();
        }
        x.Read();
    }

    /// <summary>Gemeinsame Texte als Datenstrom lesen – in großen Mappen ist das die längste Liste.</summary>
    static List<string> ReadSharedStrings(ZipArchiveEntry entry)
    {
        var list = new List<string>();
        entry.ReadXml(x =>
        {
            MoveToRoot(x);
            ForEachChild(x, si =>
            {
                if (IsS(si, "si")) list.Add(AllTexts(si));
                else si.Skip();
            });
        });
        return list;
    }

    /// <summary>Alle &lt;t&gt;-Texte unterhalb des aktuellen Elements aneinander, in Dokumentreihenfolge (auch Rich-Text-Abschnitte).</summary>
    static string AllTexts(XmlReader x)
    {
        if (x.IsEmptyElement) { x.Read(); return ""; }
        var depth = x.Depth; TextParts text = default; x.Read();
        while (x.Depth > depth)
        {
            if (IsS(x, "t")) text.Add(ElementText(x));
            else x.Read();
        }
        x.Read();
        return text.ToString();
    }

    /// <summary>Tabellenblatt lesen: Zeilen gehen als Datenstrom direkt ins Blatt, nur die übrigen Abschnitte (Fenster, Spalten, Regeln) landen als XML im Rückgabewert.</summary>
    static XElement ReadWorksheet(ZipArchiveEntry entry, Action<XmlReader> readRow)
    {
        XElement? root = null;
        entry.ReadXml(x =>
        {
            MoveToRoot(x);
            var ws = root = new XElement(XName.Get(x.LocalName, x.NamespaceURI));
            var dataDone = false;
            var limited = new OfficeZip.ShallowReader(x, OfficeZip.NodesOf(entry.Archive)); // Die Knoten aller Abschnitte und Teile zählen zusammen
            ForEachChild(x, part =>
            {
                if (!IsS(part, "sheetData")) { ws.Add(XNode.ReadFrom(limited)); return; }
                if (dataDone) { part.Skip(); return; }
                dataDone = true;
                ForEachChild(part, row => { if (IsS(row, "row")) readRow(row); else row.Skip(); });
            });
        });
        return root!;
    }

    /// <summary>Text, der wie eine Zahl, Formel oder ein Datum aussieht, bleibt Text („'“ davor, wie in Calc).</summary>
    static string Escape(string text) =>
        text.Length > 0 && (text[0] is '=' or '\'' || SheetCalc.Literal(text).Value.Kind != CellValue.K.Text) ? "'" + text : text;

    /// <summary>Zahl so ablegen, wie man sie eintippen würde: Datum als „27.10.2026“, sonst deutsch mit voller Genauigkeit.</summary>
    static string NumberRaw(double d, NumFmt f)
    {
        if (f is NumFmt.Datum or NumFmt.DatumZeit && d is > 0 and < 2958466)
        {
            var dt = SheetFormat.FromSerial(d);
            if (f == NumFmt.Datum && dt.TimeOfDay == TimeSpan.Zero) return dt.ToString("dd.MM.yyyy", De);
            if (f == NumFmt.DatumZeit && dt.Second == 0) return dt.ToString("dd.MM.yyyy HH:mm", De);
        }
        return d.ToString("R", De);
    }

    // ---------- ODS lesen ----------
    static readonly XNamespace Office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    static readonly XNamespace Table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    static readonly XNamespace TextNs = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";

    /// <summary>Höchstzahl der Zellen, die eine ODS-Datei samt Wiederholungen erzeugen darf.</summary>
    public const int MaxOdsCells = 20_000_000;

    public static SheetDoc ReadOds(string path, int maxCells = MaxOdsCells)
    {
        using var z = OfficeZip.OpenRead(path);
        var e = z.GetEntry("content.xml") ?? throw new InvalidDataException("Keine ODS-Datei (content.xml fehlt).");
        XDocument x; x = e.LoadXml();
        var doc = new SheetDoc(); doc.Sheets.Clear();
        var looks = OdsLooks(x);
        static InvalidDataException TooManyCells(int max) => OfficeZip.Bad($"zu viele Zellen (erlaubt {max:N0}).");
        long created = 0, visited = 0; // „visited“ zählt auch leere und abgeschnittene Zellen: Auch sie kosten Zeit
        foreach (var t in x.Descendants(Table + "table"))
        {
            var sh = new Sheet((string?)t.Attribute(Table + "name") ?? $"Tabelle{doc.Sheets.Count + 1}"); doc.Sheets.Add(sh);
            var r = 0;
            foreach (var row in t.Descendants(Table + "table-row"))
            {
                if (r >= Addr.MaxRows) break; // alles Weitere läge ohnehin außerhalb des Blatts
                var rowRep = Math.Min((int?)row.Attribute(Table + "number-rows-repeated") ?? 1, 10_000);
                var cells = row.Elements().Where(c => c.Name == Table + "table-cell" || c.Name == Table + "covered-table-cell").ToList();
                var hasContent = cells.Any(c => c.Attribute(Office + "value-type") is not null || c.Attribute(Table + "formula") is not null);
                if (!hasContent) { r += rowRep; continue; }
                // Jede Zelle einmal auswerten: Wiederholte Zeilen teilen sich den Text, statt ihn je Wiederholung neu anzulegen
                var parsed = cells.Select(c => (Rep: Math.Min((int?)c.Attribute(Table + "number-columns-repeated") ?? 1, 1024), Raw: OdsRaw(c, out var f), Fmt: f, El: c)).ToList();
                for (var rr = 0; rr < rowRep; rr++, r++)
                {
                    var col = 0;
                    foreach (var (rep, raw, fmt, el) in parsed)
                    {
                        // T-0701: verbundene Zellen, Notiz und Aussehen der Zelle
                        var cs = (int?)el.Attribute(Table + "number-columns-spanned") ?? 1; var rs = (int?)el.Attribute(Table + "number-rows-spanned") ?? 1;
                        if ((cs > 1 || rs > 1) && r < Addr.MaxRows && col < Addr.MaxCols && sh.Merges.Count < OfficeZip.MaxEntries)
                            sh.Merges.Add(new MergeRange(r, col, Math.Min(Addr.MaxRows - 1, r + Math.Max(1, rs) - 1), Math.Min(Addr.MaxCols - 1, col + Math.Max(1, cs) - 1)));
                        var note = el.Element(Office + "annotation") is { } an ? string.Join("\n", an.Elements(TextNs + "p").Select(p => p.Value)) : null;
                        var look = (string?)el.Attribute(Table + "style-name") is { } sn && looks.TryGetValue(sn, out var lk) ? lk : null;
                        if (raw.Length == 0 && note is null && look is null) { col += rep; visited++; if (visited > maxCells * 4L) throw TooManyCells(maxCells); continue; }
                        visited += rep;
                        if (visited > maxCells * 4L) throw TooManyCells(maxCells);
                        for (var k = 0; k < rep; k++, col++)
                            if (r < Addr.MaxRows && col < Addr.MaxCols)
                            {
                                if (++created > maxCells) throw TooManyCells(maxCells);
                                var cell = sh.GetOrAdd(r, col); look?.Apply(cell); cell.Raw = raw; cell.Format = fmt; if (note is not null) cell.Note = note;
                            }
                    }
                }
            }
        }
        if (doc.Sheets.Count == 0) doc.Sheets.Add(new Sheet("Tabelle1"));
        return doc;
    }

    static readonly XNamespace StyleNs = "urn:oasis:names:tc:opendocument:xmlns:style:1.0", FoNs = "urn:oasis:names:tc:opendocument:xmlns:xsl-fo-compatible:1.0";

    /// <summary>T-0701: Diese Angaben der Zellvorlagen liest Trendo aus ODS (die Importprüfung meldet nur, was darüber hinausgeht).</summary>
    internal static readonly HashSet<string> OdsTextKnown = ["font-weight", "font-style", "text-underline-style", "text-underline-type", "text-underline-width", "text-underline-color", "text-underline-mode",
        "text-line-through-style", "text-line-through-type", "text-line-through-mode", "color", "font-size", "font-name", "font-family", "font-family-generic", "font-pitch", "font-charset", "font-style-name",
        "use-window-font-color", "language", "country", "script", "hyphenate"];
    internal static readonly HashSet<string> OdsCellKnown = ["background-color", "wrap-option", "vertical-align", "border", "border-left", "border-right", "border-top", "border-bottom", "rotation-angle", "shrink-to-fit",
        "cell-protect", "print-content", "text-align-source", "repeat-content", "direction", "glyph-orientation-vertical", "padding", "diagonal-bl-tr", "diagonal-tl-br", "rotation-align", "writing-mode"];

    /// <summary>Automatische Zellvorlagen einer ODS-Datei als Aussehen (Schrift, Füllung, Ausrichtung, Umbruch, Rahmen, Drehung).</summary>
    static Dictionary<string, SheetStyles.Look> OdsLooks(XDocument x)
    {
        var res = new Dictionary<string, SheetStyles.Look>();
        foreach (var st in x.Root?.Element(Office + "automatic-styles")?.Elements(StyleNs + "style") ?? [])
        {
            if ((string?)st.Attribute(StyleNs + "family") != "table-cell" || (string?)st.Attribute(StyleNs + "name") is not { } name) continue;
            var tp = st.Element(StyleNs + "text-properties"); var cp = st.Element(StyleNs + "table-cell-properties"); var pp = st.Element(StyleNs + "paragraph-properties");
            string? A(XElement? e, XNamespace ns, string n) => (string?)e?.Attribute(ns + n);
            double? Pt(string? v) => v is not null && v.EndsWith("pt", StringComparison.Ordinal) && double.TryParse(v[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : null;
            string? Hex(string? v) => v is { Length: 7 } && v[0] == '#' ? v.ToUpperInvariant() : null;
            BorderLine? Line(string? v)
            {
                if (v is null || v == "none") return null;
                var parts = v.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var w = parts.Select(p => p.EndsWith("pt", StringComparison.Ordinal) ? Pt(p) : p.EndsWith("cm", StringComparison.Ordinal) && double.TryParse(p[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var cm) ? cm * 72 / 2.54 : p.EndsWith("mm", StringComparison.Ordinal) && double.TryParse(p[..^2], NumberStyles.Float, CultureInfo.InvariantCulture, out var mm) ? mm * 72 / 25.4 : null).FirstOrDefault(d => d is not null) ?? 0.75;
                var kind = parts.FirstOrDefault(p => p is "solid" or "dashed" or "dotted" or "double") ?? "solid";
                var style = kind switch { "dashed" => "dashed", "dotted" => "dotted", "double" => "double", _ => w >= 2.2 ? "thick" : w >= 1.1 ? "medium" : "thin" };
                var col = Hex(parts.FirstOrDefault(p => p.StartsWith('#')));
                return new BorderLine(style, col is "#000000" ? null : col);
            }
            var all = Line(A(cp, FoNs, "border"));
            var cb = new CellBorders(Line(A(cp, FoNs, "border-left")) ?? all, Line(A(cp, FoNs, "border-right")) ?? all, Line(A(cp, FoNs, "border-top")) ?? all, Line(A(cp, FoNs, "border-bottom")) ?? all);
            var thinAll = new[] { cb.Left, cb.Right, cb.Top, cb.Bottom }.All(b => b is { Style: "thin", Color: null });
            var size = Pt(A(tp, FoNs, "font-size"));
            var fontName = A(tp, StyleNs, "font-name");
            var under = A(tp, StyleNs, "text-underline-style");
            var color = Hex(A(tp, FoNs, "color"));
            var align = A(pp, FoNs, "text-align") switch { "center" => "center", "end" or "right" => "right", "justify" => "justify", "left" => "left", _ => null };
            var valign = A(cp, StyleNs, "vertical-align") switch { "top" => "top", "middle" => "center", _ => null };
            var rot = int.TryParse(A(cp, StyleNs, "rotation-angle"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var ra) && ra is > 0 and <= 90 ? ra : 0;
            var look = new SheetStyles.Look(NumFmt.Standard, null, A(tp, FoNs, "font-weight") is "bold" or "700" or "800" or "900", A(tp, FoNs, "font-style") is "italic" or "oblique",
                under is null or "none" ? null : A(tp, StyleNs, "text-underline-type") == "double" ? "double" : "single", A(tp, StyleNs, "text-line-through-style") is { } lt && lt != "none",
                color is "#000000" ? null : color, size is { } s && s != 10 ? s : null, fontName, Hex(A(cp, FoNs, "background-color")), thinAll, thinAll || !cb.Any ? null : cb,
                align, valign, A(cp, FoNs, "wrap-option") == "wrap", 0, rot, A(cp, StyleNs, "shrink-to-fit") == "true", false);
            if (look.Any) res[name] = look;
        }
        return res;
    }

    static string OdsRaw(XElement c, out NumFmt fmt)
    {
        fmt = NumFmt.Standard;
        var type = (string?)c.Attribute(Office + "value-type");
        if ((string?)c.Attribute(Table + "formula") is { } f && Formula.FromOds(f) is { } de) return "=" + de;
        switch (type)
        {
            case "float": return NumberRaw(double.Parse((string)c.Attribute(Office + "value")!, CultureInfo.InvariantCulture), fmt);
            case "currency": fmt = NumFmt.Euro; return NumberRaw(double.Parse((string)c.Attribute(Office + "value")!, CultureInfo.InvariantCulture), fmt);
            case "percentage": fmt = NumFmt.Prozent; return NumberRaw(double.Parse((string)c.Attribute(Office + "value")!, CultureInfo.InvariantCulture), fmt);
            case "boolean": return (string?)c.Attribute(Office + "boolean-value") == "true" ? "WAHR" : "FALSCH";
            case "date":
                var dv = (string)c.Attribute(Office + "date-value")!;
                if (DateTime.TryParse(dv, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) { fmt = d.TimeOfDay == TimeSpan.Zero ? NumFmt.Datum : NumFmt.DatumZeit; return NumberRaw(SheetFormat.ToSerial(d), fmt); }
                return dv;
            case null: return "";
            default: return Escape(string.Join("\n", c.Elements(TextNs + "p").Select(p => p.Value)));
        }
    }

    // ---------- CSV ----------
    // Ohne Rückverfolgung und höchstens an den letzten 4096 Zeichen einer Zeile: eine Zeile mit einer Million Leerzeichen hielt das Öffnen sonst minutenlang an
    const int CsvMusterZeichen = 4096;
    static readonly Regex KommaZahl = new(@"(^|\s)[+\-−]?([0-9]{1,3}(\.[0-9]{3})+|[0-9]+),[0-9]+(\s*(€|%|EUR))?$", RegexOptions.NonBacktracking | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex SpalteZahl = new(@", *[+\-]?[0-9]+(\.[0-9]+)?$", RegexOptions.NonBacktracking | RegexOptions.CultureInvariant);
    /// <summary>Stelle des nächsten dieser Zeichen ab <paramref name="ab"/>, sonst das Textende.</summary>
    static int Bis(string text, int ab, ReadOnlySpan<char> zeichen) => text.AsSpan(ab).IndexOfAny(zeichen) is >= 0 and var k ? ab + k : text.Length;
    static string Zeilenende(string x) { var s = x.AsSpan().TrimEnd(); return (s.Length > CsvMusterZeichen ? s[^CsvMusterZeichen..] : s).ToString(); }
    static bool KommaMitAbstand(string x) { for (var i = x.IndexOf(','); i >= 0; i = x.IndexOf(',', i + 1)) if (i + 1 >= x.Length || x[i + 1] != ' ') return false; return true; }

    /// <summary>T-0829c6: Trennzeichen einer CSV-Datei, '\0' bei nur einer Spalte. Entschieden wird an bis zu 200 Zeilen, Text in Anführungszeichen zählt nicht mit.
    /// Ein Komma trennt nur, wenn es weder Dezimalkomma (19,99) noch Teil eines Textes ist (Müller, Hans).</summary>
    internal static char CsvTrenner(string text)
    {
        if (text.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && text.Length > 4 && text[4] is not ('\r' or '\n')) return text[4];
        // Zeilen ohne den Inhalt von Anführungszeichen; \u0001 steht für einen solchen Inhalt
        var zeilen = new List<string>(); var z = new StringBuilder(); var zitat = false;
        for (var i = 0; i < text.Length && zeilen.Count < 200; i++)
        {
            var ch = text[i];
            if (zitat) { if (ch == '"') { if (i + 1 < text.Length && text[i + 1] == '"') i++; else zitat = false; } else i = Bis(text, i, ['"']) - 1; continue; }
            if (ch == '"' && (z.Length == 0 || z[^1] is ';' or '\t' or ',' || z[^1] == ' ' && z.Length > 1 && z[^2] == ',')) { zitat = true; z.Append('\u0001'); continue; }
            if (ch == '\r') continue;
            if (ch == '\n') { if (z.ToString().Trim(' ').Length > 0) zeilen.Add(z.ToString()); z.Clear(); continue; }
            var weiter = Bis(text, i + 1, ['"', '\r', '\n']); var lang = weiter - i;
            if (lang > 2 * CsvMusterZeichen && text.AsSpan(i, lang).IndexOfAny(';', '\t', ',') < 0) z.Append(ch).Append(text, weiter - CsvMusterZeichen, CsvMusterZeichen); else z.Append(text, i, lang); // lange Zelle: Anfang und Ende genügen
            i = weiter - 1;
        }
        if (zeilen.Count < 200 && z.ToString().Trim(' ').Length > 0) zeilen.Add(z.ToString()); if (zeilen.Count == 0) return '\0';

        double Anteil(char t) => zeilen.Count(x => x.Contains(t)) / (double)zeilen.Count;
        var best = new[] { ';', '\t' }.Select(t => (T: t, A: Anteil(t), N: zeilen.Sum(x => x.Count(y => y == t)))).OrderByDescending(x => x.A).ThenByDescending(x => x.N).First();
        if (best.A >= 0.5) return best.T;
        // T-0829c7: langer Vorspann, wenige Buchungen – mindestens zwei Zeilen hintereinander mit gleich vielen Semikolons oder Tabulatoren sind eine Tabelle
        bool Gewoehnlich(string x) => KommaZahl.IsMatch(Zeilenende(x)) && x.Count(y => y == ',') == 1 || KommaMitAbstand(x);
        int Lauf(char t)
        {
            int laengster = 0, lauf = 0, vorher = 0;
            foreach (var x in zeilen) { var n = t == ',' && Gewoehnlich(x) ? 0 : x.Count(y => y == t); lauf = n == 0 ? 0 : n == vorher ? lauf + 1 : 1; vorher = n; laengster = Math.Max(laengster, lauf); }
            return laengster;
        }
        var (semikolon, tabulator) = (Lauf(';'), Lauf('\t')); if (Math.Max(semikolon, tabulator) is >= 2 and var l && l * 2 > Lauf(',')) return tabulator > semikolon ? '\t' : ';';
        var mit = zeilen.Where(x => x.Contains(',')).ToList(); if (mit.Count * 2 < zeilen.Count) return best.N > 0 && mit.Count == 0 && zeilen[0].Contains(best.T) ? best.T : '\0';
        if (mit.Any(x => x.Contains("\u0001,") || x.Contains(",\u0001"))) return ',';
        // jedes Komma steht in einer Zahl: „19,99“, „1.234,50 €“, „Brot 2,50“
        if (mit.Any(x => KommaZahl.IsMatch(Zeilenende(x))) && mit.All(Gewoehnlich)) return '\0'; // auch gemischt mit „Müller, Hans“
        // nach jedem Komma ein Leerzeichen: Fließtext, außer alle Zeilen sind gleich gebaut und haben mehr als zwei Spalten oder Zahlen
        if (mit.All(x => KommaMitAbstand(x)))
        {
            var gleich = zeilen.Count > 1 && zeilen.Select(x => x.Count(y => y == ',')).Distinct().ToList() is [var n] && (n >= 2 || zeilen.Any(x => SpalteZahl.IsMatch(Zeilenende(x))));
            return gleich ? ',' : '\0';
        }
        return ',';
    }

    /// <summary>T-0829c8: Beschädigtes UTF-8 ohne Kennung: gibt es mehr gültige Mehrbytefolgen als kaputte Stellen, ist es trotzdem UTF-8 und nicht Windows-1252.</summary>
    static bool UeberwiegendUtf8(ReadOnlySpan<byte> b)
    {
        int gut = 0, kaputt = 0;
        while (b.IndexOfAnyExceptInRange((byte)0, (byte)127) is >= 0 and var i)
        {
            b = b[i..]; if (Rune.DecodeFromUtf8(b, out _, out var n) == System.Buffers.OperationStatus.Done) gut++; else kaputt++;
            b = b[n..];
        }
        return gut > kaputt;
    }

    public static SheetDoc ReadCsv(string path)
    {
        // T-0829c7: UTF-8, UTF-16 mit Kennung, sonst Windows-1252 – so speichern ältere deutsche Programme. Beschädigtes UTF-8 mit Kennung wird trotzdem gelesen
        var bytes = File.ReadAllBytes(path); string text; try { var (t, art) = Sys.TextFileCodec.Decode(bytes); text = art.Encoding.StartsWith("ANSI", StringComparison.Ordinal) && UeberwiegendUtf8(bytes) ? Encoding.UTF8.GetString(bytes) : t; } catch (DecoderFallbackException) { text = File.ReadAllText(path, Encoding.UTF8); }
        var sep = CsvTrenner(text);
        if (text.StartsWith("sep=", StringComparison.OrdinalIgnoreCase) && text.Length > 4) text = text.IndexOf('\n') is >= 0 and var ende ? text[(ende + 1)..] : ""; // Hinweiszeile anderer Tabellenprogramme
        var doc = new SheetDoc(); var sh = doc.Sheets[0]; sh.Name = Path.GetFileNameWithoutExtension(path) is { Length: > 0 and <= 31 } n && n.IndexOfAny(['[', ']', '*', '?', '/', '\\', ':']) < 0 ? n : "Tabelle1";
        int r = 0, c = 0; var cell = new StringBuilder(); var quoted = false; var felder = new List<int>();
        void Put() { if (cell.Length > 0) sh.Set(r, c, cell[0] == '=' ? "'" + cell : cell.ToString()); cell.Clear(); }
        for (var i = 0; i < text.Length; i++)
        {
            var ch = text[i];
            if (quoted) { if (ch == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else quoted = false; } else { var ende = Bis(text, i, ['"']); cell.Append(text, i, ende - i); i = ende - 1; } continue; }
            if (ch == '"' && cell.Length == 0) { quoted = true; continue; }
            if (ch == sep && sep != '\0') { Put(); c++; continue; }
            if (ch == '\r') continue;
            if (ch == '\n') { Put(); felder.Add(c + 1); r++; c = 0; if (r >= Addr.MaxRows) break; continue; }
            var weiter = sep == '\0' ? Bis(text, i + 1, ['\r', '\n']) : Bis(text, i + 1, [sep, '\r', '\n']); cell.Append(text, i, weiter - i); i = weiter - 1;
        }
        Put(); felder.Add(c + 1); CsvSpalten.Anwenden(sh, felder); // T-0829c9: je Spalte, ob 01067 Text ist oder 05 eine Menge
        return doc;
    }

    /// <summary>T-0829c6: Zellen ohne eigenes Zahlenformat mit allen Stellen, sonst wie angezeigt. Getippte Nummern über 15 Stellen bleiben, wie sie dastehen – als Zahl verlören sie Ziffern.</summary>
    static string CsvText(SheetCalc calc, Sheet sh, int r, int c)
    {
        var zelle = sh.Get(r, c); var v = calc.Value(sh, r, c);
        if (!v.IsNumber || zelle is { Format: not NumFmt.Standard } || zelle?.NumCode is { Length: > 0 } code && code is not ("General" or "Standard")) return calc.Display(sh, r, c);
        return zelle?.Raw.Trim() is { Length: > 15 } raw && raw.TrimStart('-').All(char.IsAsciiDigit) ? raw : SheetFormat.Voll(v.Number);
    }

    /// <summary>CSV wie Excel auf Deutsch: Semikolon, UTF-8 mit BOM, angezeigte Werte (Formeln als Ergebnis).</summary>
    public static void WriteCsv(SheetDoc doc, Sheet sh, string path)
    {
        var calc = new SheetCalc(doc); var sb = new StringBuilder();
        for (var r = 0; r <= sh.MaxRow; r++)
        {
            var parts = new List<string>();
            for (var c = 0; c <= sh.MaxCol; c++)
            {
                var v = CsvText(calc, sh, r, c);
                parts.Add(v.IndexOfAny([';', '"', '\n', '\r', '\t']) >= 0 || sh.MaxCol == 0 && v.Contains(',') && !calc.Value(sh, r, c).IsNumber ? "\"" + v.Replace("\"", "\"\"") + "\"" : v);
            }
            sb.Append(string.Join(';', parts)).Append("\r\n");
        }
        File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
    }
}
