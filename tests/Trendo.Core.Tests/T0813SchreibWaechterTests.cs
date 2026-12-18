using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0813 Korrekturrunde 1 (M1): Ergänzung zum Plattenwächter <see cref="T0808PlattenWaechter"/> – der erkennt Löschen und Verschieben, aber kein
/// Überschreiben durch SCHREIBEN. Dieser Scan sucht Knopf-Handler (dieselben Muster wie T-0808: <c>new Button { Name = … }</c> mit Click, <c>Act("…", …)</c>,
/// Kontextmenü-Tupel), die selbst oder eine Ebene tief (eindeutige App-Methode) eine Datei SCHREIBEN (<c>File.WriteAll…</c>, <c>File.Create/Open…</c>,
/// <c>AtomicFile.WriteAll…</c>, <c>TextFileCodec.Save</c>, <c>File.Copy</c>) – und zwar an einen Ort, den jemand EINGETIPPT hat (<c>Need(feld, …)</c>,
/// <c>Typed(…)</c>, <c>feld.Text</c>). Genau solche Knöpfe können über die Brücke eine vorhandene Datei irgendwo ersetzen.
/// <para>Jeder Fund muss gekennzeichnet sein: zentrale Liste (<see cref="ClaudeActions.PlattenKnoepfe"/>), zustandsabhängige Rückfrage
/// (<see cref="Zustand"/> = <c>MainWindow.PlatteJetzt</c>) oder <see cref="Ausnahmen"/> mit Grund.</para>
/// <para>Ehrlich, was er NICHT sieht: Schreiben an einen festen Namen (Titel + Endung, Exporte – dafür gilt der Laufzeit-Wächter
/// <c>T0813ExportZiele_Ui</c> über alle Exporte), Aufrufketten tiefer als eine App-Methode, Kern-Methoden, die intern schreiben, und Orte aus der
/// Dateiauswahl (die wählt die Person). Er ersetzt keine Durchsicht.</para></summary>
public class T0813SchreibWaechter(ITestOutputHelper log)
{
    static readonly Regex Write = new(@"(?<![\w.])(File\.(WriteAll\w*|AppendAll\w*|Create|Open|OpenWrite|Copy)|AtomicFile\.WriteAll\w*|TextFileCodec\.Save)\s*\(");
    static readonly Regex Typed = new(@"(?<![\w.])(Need\(\s*\w+|Typed\(|\b\w+\.Text\b(?![\w(]))"); // Feldtext, nicht d.Text("schlüssel") des Dokuments
    /// <summary>Export-Einträge <c>new("name", "Beschriftung", ".endung", …)</c> schreiben an Titel + Endung – dafür gilt der Laufzeit-Wächter T0813ExportZiele_Ui.</summary>
    static readonly Regex ExportArgs = new(@"^\(\s*""[^""]+""\s*,\s*""[^""]*""\s*,\s*""\.[a-z0-9.]+""");

    /// <summary>Knöpfe, deren Plattenwirkung vom Zustand abhängt und die <c>MainWindow.PlatteJetzt</c> prüft (Karte nennt Ort und Namen).</summary>
    internal static readonly Dictionary<string, string> Zustand = new()
    {
        ["ed-save"] = "Editor: fragt, wenn Claude den Text geändert hat (T-0813 Korrektur 1, M2)",
        ["ed-saveas"] = "Editor: fragt, wenn Claude den Text geändert hat (T-0813 Korrektur 1, M2)",
        // prog-saveas sieht der Scan nicht (Menüeintrag mit Delegat a.SaveAs) – abgedeckt durch PlatteJetzt und T0813Luecken_Ui (Runde 1, L1)
    };

    /// <summary>Geprüfte Funde ohne Rückfrage – je mit Grund (von Hand nachgesehen, T-0813 Korrektur 1).</summary>
    internal static readonly Dictionary<string, string> Ausnahmen = new()
    {
        ["inv-create"] = "Rechnung: Money.WriteInvoice bricht ab, wenn es die Rechnungsnummer schon gibt; danach wird nur die eben angelegte Datei um das Logo ergänzt",
        ["er-create"] = "E-Rechnung: schreibt die eigenen Angaben (feste Einstellungsdatei) und die XML neben die eben neu angelegte Rechnung (Nummer ist neu, sonst Abbruch)",
        ["web-fontsource-holen"] = "Schrift laden: schreibt in einen neuen Ordner unter %TEMP% mit Zufallsnamen, danach in die eigene Medienbibliothek",
        ["letter-design-photo-set"] = "Brief-Foto (T-0830, LetterBildEigen): liest das eingetippte Bild nur und kopiert es in den eigenen Datenordner briefe/bilder/<Prüfsumme>/ – geschrieben wird nur, wenn es die Datei dort noch nicht gibt; gleicher Name heißt gleicher Inhalt, nichts wird ersetzt",
    };

    /// <summary>Selbstschutz im Schreibweg: freier Name (<c>FreierStamm</c>, <c>ExportSchreiben</c>, Zählschleife „solange es die Datei gibt“) oder Abbruch, wenn es die Datei schon gibt.
    /// Solche Knöpfe ersetzen keine vorhandene Datei und brauchen keine Rückfrage – fällt der Schutz weg, wird der Fund OFFEN.</summary>
    internal static readonly Regex Schutz = new(@"FreierStamm\(|ExportSchreiben\(|for \(var \w+ = 2; File\.Exists\(|if \(File\.Exists\(\w+\)\) throw");
    const string Selbst = " · schützt selbst (freier Name / Abbruch)";

    static List<(string Name, string Ort, string Warum)> Scan()
    {
        var app = T0808PlattenWaechter.Load("Trendo.App");
        var am = T0808PlattenWaechter.Methods(app);
        // eine Ebene: eindeutige App-Methode, die selbst schreibt (z. B. EditorSave) – der eingetippte Ort kommt dann als Argument aus dem Handler
        // je Schreib-Methode: welche Parameter fließen ins ZIEL des Schreibaufrufs (nur dann zählt ein eingetipptes Argument an genau dieser Stelle)
        var schreiber = am.Where(kv => kv.Value.Count == 1 && !kv.Value[0].Ui && Write.IsMatch(kv.Value[0].Body)).ToDictionary(kv => kv.Key, kv =>
        {
            var me = kv.Value[0];
            var ps = Args(me.Params, generics: true).Select(p => Regex.Match(p.Split('=')[0], @"(\w+)\s*$").Groups[1].Value).ToList();
            var ziele = string.Join(" ", Write.Matches(me.Body).Select(m => Aufgeloest(me.Body, ErstesArg(me.Body, m.Index + m.Length - 1))));
            return Enumerable.Range(0, ps.Count).Where(i => ps[i].Length > 0 && Regex.IsMatch(ziele, @"(?<![\w.])" + Regex.Escape(ps[i]) + @"\b")).ToList();
        });
        string? Why(string body)
        {
            // nur das ZIEL zählt (erstes Argument des Schreibaufrufs, lokale Variablen aufgelöst) – eingetippter INHALT an festem Ort ist kein Überschreiben fremder Dateien
            var direkt = Write.Matches(body).Where(m => Typed.IsMatch(Aufgeloest(body, ErstesArg(body, m.Index + m.Length - 1)))).Select(m => m.Groups[1].Value).Distinct().ToList();
            if (direkt.Count > 0) return string.Join(",", direkt) + (Schutz.IsMatch(body) ? Selbst : "");
            var via = T0808PlattenWaechter.Call.Matches(body).Where(m => schreiber.ContainsKey(m.Groups[1].Value))
                .Where(m =>
                {
                    var p = m.Index + m.Length - 1; var args = Args(body[(p + 1)..T0808PlattenWaechter.Close(body, p)]);
                    return schreiber[m.Groups[1].Value].Any(i => i < args.Count && Typed.IsMatch(Aufgeloest(body, args[i])));
                })
                .Select(m => m.Groups[1].Value).Distinct().ToList();
            return via.Count > 0 ? "über " + string.Join(",", via) + (via.All(v => Schutz.IsMatch(am[v][0].Body)) ? Selbst : "") : null;
        }
        static int Line(string t, int i) => t.Take(i).Count(c => c == '\n') + 1;
        static string Pattern(string lit) => Regex.Replace(lit.TrimStart('$').Trim('"'), @"\{[^}]*\}", "*");
        var found = new List<(string, string, string)>();
        foreach (var (f, t) in app)
        {
            foreach (Match m in T0808PlattenWaechter.Ctrl.Matches(t))
            {
                var seg = t.Substring(m.Index + m.Length, Math.Min(8000, t.Length - m.Index - m.Length));
                var h = Regex.Match(seg, @"\b" + Regex.Escape(m.Groups[1].Value) + @"\.(Click|IsCheckedChanged)\s*\+=\s*");
                if (h.Success && Why(T0808PlattenWaechter.Block(seg, h.Index + h.Length)) is { } w) found.Add((Pattern(m.Groups[2].Value), $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
            foreach (Match m in T0808PlattenWaechter.Helper.Matches(t))
            {
                if (T0808PlattenWaechter.KeinHelfer.Contains(m.Groups[1].Value)) continue;
                var p = t.IndexOf('(', m.Index); var args = t[p..(T0808PlattenWaechter.Close(t, p) + 1)];
                if (ExportArgs.IsMatch(args)) continue;
                if (Why(args) is { } w) found.Add((Pattern(m.Groups[2].Value), $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
            foreach (Match m in T0808PlattenWaechter.Tuple.Matches(t))
            {
                var tup = t[m.Index..(T0808PlattenWaechter.Close(t, m.Index) + 1)];
                if (Why(tup) is { } w) found.Add(("*-" + m.Groups[1].Value, $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
        }
        return found.Where(x => Regex.IsMatch(x.Item1, @"^[a-z0-9*][a-z0-9*-]*$")).ToList();
    }

    /// <summary>Argumentliste (ohne Klammern) an Kommas der obersten Ebene getrennt.</summary>
    internal static List<string> Args(string s, bool generics = false)
    {
        var r = new List<string>(); int d = 0, start = 0; var str = false;
        for (var k = 0; k < s.Length; k++)
        {
            var c = s[k];
            if (c == '"' && (k == 0 || s[k - 1] != '\\')) str = !str;
            if (str) continue;
            if (c is '(' or '[' or '{' || (generics && c == '<')) d++;
            else if (c is ')' or ']' or '}' || (generics && c == '>')) d--;
            else if (c == ',' && d == 0) { r.Add(s[start..k]); start = k + 1; }
        }
        if (s.Trim().Length > 0) r.Add(s[start..]);
        return r;
    }

    /// <summary>Erstes Argument eines Aufrufs; <paramref name="p"/> zeigt auf die öffnende Klammer.</summary>
    internal static string ErstesArg(string t, int p)
    {
        int d = 0, k = p + 1;
        for (; k < t.Length; k++)
        {
            var c = t[k];
            if (c is '(' or '[' or '{') d++;
            else if (c is ')' or ']' or '}') { if (d-- == 0) break; }
            else if (c == ',' && d == 0) break;
        }
        return t[(p + 1)..Math.Min(k, t.Length)];
    }

    /// <summary>Ausdruck mit aufgelösten lokalen Variablen (<c>var f = …;</c>, <c>f = …;</c>, Tupel <c>var (a, f) = …;</c>), bis zu drei Ebenen.</summary>
    internal static string Aufgeloest(string body, string expr, int tiefe = 3)
    {
        var sb = new System.Text.StringBuilder(expr);
        foreach (var id in Regex.Matches(expr, @"(?<![\w.""])([a-z_]\w*)\b(?!\s*\()").Select(m => m.Groups[1].Value).Distinct())
        {
            var a = Regex.Match(body, @"(?:\bvar\s+|[,(]\s*(?:var\s+)?|[;{]\s*)" + Regex.Escape(id) + @"\s*\)?\s*=(?!=)\s*([^;]+);");
            if (a.Success) sb.Append(" ⟵ ").Append(tiefe > 0 ? Aufgeloest(body, a.Groups[1].Value, tiefe - 1) : a.Groups[1].Value);
        }
        return sb.ToString();
    }

    [Fact(DisplayName = "T-0813 Korrektur 1 (M1) Wächter: jeder Knopf, der an einen EINGETIPPTEN Ort schreibt (vorhandene Datei ersetzen), fragt – Liste, zustandsabhängige Rückfrage oder Ausnahme mit Grund")]
    public void Schreibende_Knoepfe_mit_eingetipptem_Ort_sind_gekennzeichnet()
    {
        var found = Scan();
        foreach (var x in found) log.WriteLine($"{x.Name} · {x.Ort} · {x.Warum} · " + (x.Warum.EndsWith(Selbst) ? "ok" : T0808PlattenWaechter.Marked(x.Name) ? "Liste" : Zustand.ContainsKey(x.Name) ? "Zustand" : Ausnahmen.TryGetValue(x.Name, out var g) ? "Ausnahme: " + g : "OFFEN"));
        var offen = found.Where(x => !x.Warum.EndsWith(Selbst) && !T0808PlattenWaechter.Marked(x.Name) && !Zustand.ContainsKey(x.Name) && !Ausnahmen.ContainsKey(x.Name)).ToList();
        Assert.True(offen.Count == 0, "Knopf schreibt an einen eingetippten Ort ohne Rückfrage: " + string.Join("; ", offen.Select(x => $"{x.Name} ({x.Ort}: {x.Warum})")));
        Assert.True(found.Count > 0, "Scan findet nichts – Muster prüfen");
    }

    [Fact(DisplayName = "T-0813 Korrektur 1 (M1): Einträge „Zustand“ und „Ausnahmen“ gibt es noch im Quelltext (sonst stille Lücken)")]
    public void Eintraege_gibt_es_noch()
    {
        var found = Scan().Select(x => x.Name).ToHashSet();
        var tot = Zustand.Keys.Concat(Ausnahmen.Keys).Where(k => !found.Contains(k)).ToList();
        Assert.True(tot.Count == 0, "nicht mehr gefunden: " + string.Join(", ", tot));
    }
}
