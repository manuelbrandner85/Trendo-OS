using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0781 STUDIO-SCIENCE-01 „Naturwissenschaft“: Periodensystem mit eigenen Elementdaten, Molmasse, Reaktionsgleichungen ausgleichen,
/// Physik-Formeln mit Einheiten und Dimensionsprüfung, Rechnen mit Einheiten – alles wird als Eintrag im Laborheft (Dokument) gesammelt.
/// Messreihen auswerten (Statistik, Regression) bleibt im vorhandenen Programm „Messdaten & Auswertung“ (SPEC-05); die Fehlerfortpflanzung von dort rechnet hier mit.</summary>
public partial class MainWindow
{
    public const string NaturKey = "naturwissenschaft-programm", NaturStudio = "STUDIO-SCIENCE-01";
    /// <summary>Gewähltes Element und gewählter Laborheft-Eintrag (nur Ansicht).</summary>
    readonly Dictionary<string, int> _nwElement = [], _nwSel = [];

    static readonly (string Id, string Label)[] NwModi = [("pse", "Periodensystem"), ("molmasse", "Molmasse"), ("reaktion", "Reaktionen ausgleichen"), ("stoffmengen", "Stoffmengen"), ("physik", "Physik-Formeln"), ("einheiten", "Einheiten")];

    static readonly Dictionary<string, string> NwFarbe = new()
    {
        ["Alkalimetall"] = "#7A2E2E", ["Erdalkalimetall"] = "#7A4A1E", ["Übergangsmetall"] = "#3F4A5E", ["Lanthanoid"] = "#7A3A66", ["Actinoid"] = "#52283F",
        ["Metall"] = "#1F5A66", ["Halbmetall"] = "#5C6420", ["Nichtmetall"] = "#256B3C", ["Halogen"] = "#8A6A10", ["Edelgas"] = "#51379A",
    };

    static JsonObject NwEintrag(string art, string eingabe, string formel = "", string gesucht = "", string ziel = "", string quelle = "") =>
        new() { ["art"] = art, ["eingabe"] = eingabe, ["formel"] = formel, ["gesucht"] = gesucht, ["ziel"] = ziel, ["quelle"] = quelle };

    static JsonObject NwDoc(string title, string modus, params JsonObject[] e) => new()
    {
        ["title"] = title, ["modus"] = modus, ["faerben"] = "kategorie", ["molEingabe"] = "H2SO4", ["rxEingabe"] = "CH4 + O2 -> CO2 + H2O", ["einEingabe"] = "100 km/h in m/s",
        ["phFormel"] = "freier-fall", ["phGesucht"] = "t", ["phWerte"] = "h = 20 ± 0,1 m", ["phZiel"] = "", ["eintraege"] = new JsonArray([.. e]),
    };

    private void InitNaturwissenschaft() => RegisterProgram(FachTabs, new ProgramSpec(NaturKey, NaturStudio, "Naturwissenschaft")
    {
        Sentence = "Periodensystem, Molmasse, Reaktionsgleichungen ausgleichen und Physik-Formeln mit Einheiten – mit Rechenweg, Dimensionsprüfung und Probe, gesammelt im Laborheft.",
        Folder = "Naturwissenschaft",
        FillHeight = true, BandAnteil = 0.14,
        Templates =
        [
            new("leer", "Leeres Laborheft", "Mit dem Periodensystem anfangen", () => NwDoc("", "pse")),
            new("elemente", "Beispiel: Elemente", "Periodensystem nach Atomradius gefärbt, zwei Steckbriefe und eine Notiz", () =>
            {
                var d = NwDoc("Elemente vergleichen", "pse", NwEintrag("element", "Na"), NwEintrag("element", "Cl"), NwEintrag("notiz", "Innerhalb einer Periode werden die Atome von links nach rechts kleiner, innerhalb einer Gruppe nach unten größer."));
                d["faerben"] = "radius"; return d;
            }),
            new("chemie", "Beispiel: Chemie", "Molmassen und ausgeglichene Reaktionen", () => NwDoc("Chemie", "reaktion",
                NwEintrag("molmasse", "CuSO4·5H2O"), NwEintrag("reaktion", "Fe + O2 -> Fe2O3"), NwEintrag("reaktion", "C3H8 + O2 -> CO2 + H2O"))),
            new("physik", "Beispiel: Physik", "Freier Fall mit Messunsicherheit, Marathon-Tempo, Einheiten", () => NwDoc("Physik", "physik",
                NwEintrag("physik", "h = 20 ± 0,1 m", "freier-fall", "t"), NwEintrag("physik", "s = 42,195 km; t = 2,5 h", "geschwindigkeit", "v", "km/h"), NwEintrag("einheiten", "2 kWh in MJ"))),
        ],
        Ribbon =
        [
            ("Rechnen", [
                new ProgramCmd("nw-run-laborheft", "Ins Laborheft", d => NwRechnen(d), Primary: true, Tip: "Rechnet die Eingabe der gewählten Ansicht (oder nimmt den Steckbrief des gewählten Elements) und legt sie im Laborheft ab."),
            ]),
            ("Ansicht", [.. NwModi.Select(m => new ProgramCmd("nw-modus-" + m.Id, m.Label, d => NwModus(d, m.Id)))]),
            ("Periodensystem", [
                .. NwFaerbungen.Select(f => new ProgramCmd("nw-farbe-" + f.Id, f.Id switch { "kategorie" => "Nach Art färben", "en" => "Nach Elektronegativität", "masse" => "Nach Atommasse", _ => "Nach " + f.Label }, d => { d.Set("faerben", f.Id, "Färbung"); NwModus(d, "pse"); }, Level: 1)), // in „Einfach“ über „Färben nach“ in der Tabelle
            ]),
            ("Bearbeiten", [
                new ProgramCmd("nw-loeschen", "Eintrag löschen", d => NwLoeschen(d, NwAuswahl(d)), Tip: "Entfernt den gewählten Laborheft-Eintrag (Entf).") { NoKi = true },
                new ProgramCmd("nw-notiz", "Notiz schreiben", d => NwNotiz(d), Tip: "Legt eine Notiz ins Laborheft.") { NoKi = true },
                new ProgramCmd("nw-hoch", "Eintrag nach oben", d => NwVerschieben(d, -1), Level: 1) { NoKi = true },
                new ProgramCmd("nw-runter", "Eintrag nach unten", d => NwVerschieben(d, 1), Level: 1) { NoKi = true },
            ]),
            ("Messwerte", [
                new ProgramCmd("nw-messwerte", "Messreihe auswerten …", d => Show(SK), Level: 1, Tip: "Öffnet „Messdaten & Auswertung“: Statistik, Ausgleichsgerade, Tests."),
            ]),
        ],
        GroupLevels = new() { ["Messwerte"] = 1 },
        Exports =
        [
            new("pdf", "Laborheft als PDF", ".pdf", (d, f) => { Rechenblatt.Pdf(f, NwTitel(d), NwBlatt(d)); return f; }),
            new("csv", "Ergebnisse als Tabelle (.csv)", ".csv", (d, f) => { AtomicFile.WriteAllBytes(f, [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(NwCsv(d))]); return f; }),
            new("md", "Markdown (.md)", ".md", (d, f) => { AtomicFile.WriteAllText(f, Rechenblatt.Markdown(NwTitel(d), NwBlatt(d))); return f; }),
            new("elemente", "Periodensystem als Tabelle (.csv)", ".csv", (d, f) => { AtomicFile.WriteAllBytes(f, [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(Elemente.Csv())]); return f; }),
        ],
        SimpleExports = 2,
        KiActions = [NwKiRechnung],
        KiLocked = ["eintraege"],
        KiHint = "Für jede Rechnung nimmst du genau EINEN Schritt „natur.rechnung“ (keine Menübefehle, kein „dokument.setzen“). Eine Textaufgabe übersetzt du so: „art“ ist molmasse (eingabe = Summenformel wie H2SO4), reaktion (eingabe wie Fe + O2 -> Fe2O3, ohne Faktoren), "
               + "einheiten (eingabe wie 100 km/h in m/s) oder physik (formel = Kennung aus der Formelsammlung, gesucht = Zeichen der gesuchten Größe, eingabe = bekannte Werte wie „s = 42,195 km; t = 2,5 h“, optional ziel = Einheit des Ergebnisses). "
               + "Formeln: " + string.Join(", ", Formelsammlung.Alle.Select(f => $"{f.Id} ({f.Gleichung})")) + ". Gib NUR die Aufgabe an, nie das Ergebnis und nie Faktoren einer Reaktion – das rechnet das Programm. "
               + "Beispiel für „Molmasse von Schwefelsäure“: {\"steps\":[{\"action\":\"natur.rechnung\",\"args\":{\"art\":\"molmasse\",\"eingabe\":\"H2SO4\"}}]}",
        Workspace = NwWorkspace,
        Status = NwStatus,
        Help = "Das Periodensystem ist die Hauptfläche: Element anklicken (oder mit den Pfeiltasten wandern), rechts stehen Steckbrief, Isotope und häufige Verbindungen. „Färben nach“ zeigt Art, Gruppe, Aggregatzustand bei jeder Temperatur und Messwerte; graue Felder heißen „unbekannt“. "
             + "Oben wechselst du zu den Rechnern. Molmasse: Summenformel eintippen (Klammern und ·5H2O gehen). Reaktionen: Stoffe mit Pfeil (H2 + O2 -> H2O). Stoffmengen: Mengen dazu eintragen. "
             + "Physik: Formel wählen, gesuchte Größe wählen, bekannte Werte mit Einheit eintragen („h = 20 ± 0,1 m“) – Trendo rechnet in SI, prüft die Einheiten und gibt die Unsicherheit an. "
             + "Enter oder „Ins Laborheft“ legt das Ergebnis ab, dazu gehören auch Notizen; Export als PDF oder Tabelle.",
    }, "chemie", "physik", "naturwissenschaft", "periodensystem", "element", "molmasse", "molare masse", "reaktionsgleichung", "ausgleichen", "stöchiometrie", "formelsammlung", "einheiten", "umrechnen", "dimension", "si-einheiten");

    static string NwTitel(ProgramDocument d) => d.Text("title") is { Length: > 0 } t ? t : "Laborheft";
    public int NwAuswahl(ProgramDocument d) { var n = d.List("eintraege").Count; return n == 0 ? -1 : Math.Clamp(_nwSel.GetValueOrDefault(d.Id, n - 1), 0, n - 1); }

    void NwModus(ProgramDocument d, string m) { if (d.Text("modus") != m) d.Set("modus", m, "Ansicht"); }

    /// <summary>Eintrag aus der aktuellen Ansicht: was jetzt in den Feldern steht.</summary>
    JsonObject NwAusAnsicht(ProgramDocument d, Element el) => d.Text("modus", "pse") switch
    {
        "molmasse" => NwEintrag("molmasse", d.Text("molEingabe")),
        "reaktion" => NwEintrag("reaktion", d.Text("rxEingabe")),
        "einheiten" => NwEintrag("einheiten", d.Text("einEingabe")),
        "stoffmengen" => NwMengenEintrag(d),
        "physik" => NwEintrag("physik", d.Text("phWerte"), d.Text("phFormel"), d.Text("phGesucht"), d.Text("phZiel")),
        _ => NwEintrag("element", el.Symbol),
    };

    public void NwRechnen(ProgramDocument d)
    {
        var e = NwAusAnsicht(d, NwElement(d));
        var b = NwRechne(e);
        if (b.Fehler is { } f) throw new ArgumentException(f);
        NwInsHeft(d, e);
        Melde(NaturKey, d, MhKurz(b.Aufgabe + ": " + b.Ergebnis) + (b.Proben.Count == 0 || b.Proben.All(p => p.Ok) ? "" : " – Achtung: Probe nicht bestanden."));
    }

    void NwLoeschen(ProgramDocument d, int i)
    {
        if (i < 0) throw new ArgumentException("Das Laborheft ist noch leer.");
        d.Edit("Eintrag löschen", x => ((JsonArray)x["eintraege"]!).RemoveAt(i));
        _nwSel[d.Id] = Math.Max(0, i - 1);
    }

    /// <summary>Werte wie „h = 20 ± 0,1 m; t = 2,5 h“ lesen.</summary>
    public static Dictionary<string, GroesseEingabe> NwWerte(string text)
    {
        var r = new Dictionary<string, GroesseEingabe>(StringComparer.Ordinal);
        if (text is { Length: > 2000 }) throw new FormatException("Die Angaben sind zu lang (höchstens 2000 Zeichen).");
        foreach (var teil in (text ?? "").Split([';', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var m = Regex.Match(teil, @"^\s*([^\s=]+)\s*=\s*([-−]?[\d.,]+(?:[eE][-+]?\d+)?)\s*(?:(?:±|\+-|\+/-)\s*([\d.,]+(?:[eE][-+]?\d+)?))?\s*(.*)$");
            if (!m.Success) throw new FormatException($"„{teil}“ nicht verstanden – schreib z. B. „h = 20 m“ oder „h = 20 ± 0,1 m“.");
            r[m.Groups[1].Value] = new GroesseEingabe(m.Groups[2].Value.Replace('−', '-'), m.Groups[4].Value.Trim(), m.Groups[3].Value);
        }
        return r;
    }

    static readonly CultureInfo NwDe = CultureInfo.GetCultureInfo("de-DE");

    /// <summary>Einen Eintrag rechnen – immer frisch aus dem Kern.</summary>
    public static BlattEintrag NwRechne(JsonNode? e)
    {
        if (Defekt(e)) return new BlattEintrag("Beschädigt", "Beschädigter Eintrag", [], "", "", [], EintragDefekt);
        using var zeit = Rechenzeit.Grenze(Rechenzeit.Standard); // T-0781: nie einfrieren
        var art = Js(e?["art"]); var ein = Js(e?["eingabe"]);
        try
        {
            switch (art)
            {
                case "molmasse":
                    {
                        var m = Chemie.Molmasse(ein);
                        var summeAnteile = m.Zeilen.Sum(z => z.Anteil); var zeilen = m.Zeilen.Sum(z => z.Beitrag);
                        var ok1 = Math.Abs(summeAnteile - 1) < 1e-9; var ok2 = Math.Abs(zeilen - m.Summe) < 1e-9;
                        return new BlattEintrag("Molmasse", "Molare Masse von " + Chemie.Schoen(m.Formel.Text), Chemie.MolmasseWeg(m), $"M = {Chemie.G(m.Summe)} g/mol" + (m.Geschaetzt ? " (mit Massenzahl eines radioaktiven Elements)" : ""), "",
                            [new Probe(ok2, $"{(ok2 ? "✓" : "✗")} Gegenrechnung: Beiträge der Zeilen ergeben zusammen {Chemie.G(zeilen)} g/mol."), new Probe(ok1, $"{(ok1 ? "✓" : "✗")} Massenanteile ergeben zusammen {(summeAnteile * 100).ToString("0.00", NwDe)} %.")]);
                    }
                case "reaktion":
                    {
                        var r = Chemie.Ausgleichen(ein);
                        return new BlattEintrag("Reaktion ausgleichen", "Gleiche aus: " + ein, r.Schritte, r.Gleichung, "", r.Proben);
                    }
                case "stoffmengen": return Stoffmengen.Rechne(ein, NwMengen(e?["mengen"])).Blatt;
                case "notiz": return new BlattEintrag("Notiz", "Notiz", [], ein.Trim().Length == 0 ? "(leer)" : ein, "", []);
                case "einheiten":
                    {
                        var r = Einheiten.Ausrechnen(ein);
                        return new BlattEintrag("Einheiten", "Rechne: " + ein, r.Schritte, r.Text, "", r.Proben);
                    }
                case "physik":
                    {
                        var f = Formelsammlung.Finde(Js(e?["formel"])) ?? throw new ArgumentException("Bitte eine Formel wählen.");
                        var r = Formelsammlung.Rechne(f.Id, Js(e?["gesucht"]), NwWerte(ein), Js(e?["ziel"]) is { Length: > 0 } z ? z : null);
                        return new BlattEintrag("Physik: " + f.Name, $"{f.Name} ({f.Gleichung}): gesucht {r.Gesucht}, gegeben {ein}", r.Schritte, r.Text, "", r.Proben);
                    }
                case "element":
                    {
                        var el = Elemente.Finde(ein) ?? throw new ArgumentException($"„{ein}“ ist kein Element.");
                        var m = Chemie.Molmasse(el.Symbol);
                        var ok = Math.Abs(m.Summe - el.Masse) < 1e-12;
                        return new BlattEintrag("Element", $"{el.Name} ({el.Symbol})", [
                            new("Ordnungszahl, Periode, Gruppe, Block", $"Z = {el.Z}, Periode {el.Periode}, {(el.Gruppe is { } g ? "Gruppe " + g : "Lanthanoide/Actinoide")}, {el.Block}-Block"),
                            new("Art und Zustand bei 25 °C", $"{el.KategorieText}, {el.Zustand}"),
                            new("Atommasse", $"{el.MasseText} g/mol" + (el.MasseGeschaetzt ? " (Massenzahl des langlebigsten bekannten Isotops)" : " (IUPAC/CIAAW, gekürzt)")),
                            new("Elektronegativität (Pauling)", el.EnText ?? "keine gesicherte Angabe"),
                            new(el.Z is 6 or 33 ? "Schmelzpunkt, Sublimation" : "Schmelzpunkt, Siedepunkt", $"{NwGrad(ElementDaten.Werte(el.Z).Schmelz)}, {NwGrad(ElementDaten.Werte(el.Z).Siede)}"),
                            new("Elektronenkonfiguration", el.KonfigurationText),
                        ], $"{el.Name}: {el.MasseText} g/mol", "", [new Probe(ok, $"{(ok ? "✓" : "✗")} Molmasse des Elements aus der Formel „{el.Symbol}“ = Atommasse der Tabelle.")]);
                    }
                default: throw new ArgumentException("Unbekannte Art des Eintrags.");
            }
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException or DivideByZeroException or OverflowException or KeyNotFoundException or OperationCanceledException)
        {
            return new BlattEintrag(art, ein.Length <= 300 ? ein : ein[..300] + " …", [], "", "", [], ex.Message.Length <= 500 ? ex.Message : ex.Message[..500] + " …"); // im Dokument bleibt der Text vollständig
        }
    }

    static string NwGrad(double? kelvin) => kelvin is { } k ? (k - 273.15).ToString("#,##0.#", NwDe) + " °C" : "unbekannt";

    IEnumerable<BlattEintrag> NwBlatt(ProgramDocument d) => d.List("eintraege").Select(NwRechne);

    string NwCsv(ProgramDocument d)
    {
        var sb = new StringBuilder("Nr.;Art;Aufgabe;Ergebnis;Probe\r\n");
        var i = 0;
        foreach (var b in NwBlatt(d))
            sb.Append(++i).Append(';').Append(ExportZelle.Csv(b.Art)).Append(';').Append(ExportZelle.Csv(b.Aufgabe)).Append(';').Append(ExportZelle.Csv(b.Fehler ?? b.Ergebnis)).Append(';').Append(b.Fehler is not null ? "nicht gerechnet" : b.Art == "Notiz" ? "" : b.Proben.All(p => p.Ok) ? "bestanden" : "NICHT bestanden").Append("\r\n");
        return sb.ToString();
    }

    // ---------- KI-Fachaktion ----------

    ProgramKiAction NwKiRechnung => new(new AssistAction("natur.rechnung", "Textaufgabe ins Laborheft rechnen", ["textaufgabe"], // wie beim Mathe-Helfer: nur über die KI
        [new AssistParam("art", "Art", AssistKind.Choice, ["molmasse", "reaktion", "einheiten", "physik"], Words: ["art"]),
         new AssistParam("eingabe", "Aufgabe (Formel, Reaktion, Einheiten-Rechnung oder bekannte Werte)"),
         new AssistParam("formel", "Formel der Formelsammlung (nur Physik)", AssistKind.Choice, [.. Formelsammlung.Alle.Select(f => f.Id)], Required: false, Words: ["formel"]),
         new AssistParam("gesucht", "gesuchte Größe (nur Physik)", Required: false, Words: ["gesucht"]),
         new AssistParam("ziel", "Einheit des Ergebnisses", Required: false, Words: ["in"])]),
        (d, a) =>
        {
            var art = (a.GetValueOrDefault("art") ?? "").Trim().ToLowerInvariant();
            var ein = (a.GetValueOrDefault("eingabe") ?? "").Trim();
            if (art == "reaktion" && Regex.IsMatch(ein, @"(^|[+>=→⇌⟶]\s*)\d+\s*[A-Z(\[]")) throw new InvalidOperationException("Die KI hat schon Faktoren vor die Stoffe geschrieben – ausgeglichen wird nur im Programm. Bitte die Reaktion ohne Faktoren angeben.");
            var e = NwEintrag(art, ein, a.GetValueOrDefault("formel") ?? "", a.GetValueOrDefault("gesucht") ?? "", a.GetValueOrDefault("ziel") ?? "", "KI: Textaufgabe");
            var b = NwRechne(e);
            if (b.Fehler is { } f) throw new InvalidOperationException($"Das versteht das Programm nicht ({art}: „{ein}“): {f}");
            d.Edit("Rechnung aus Textaufgabe", x => ((JsonArray)(x["eintraege"] ??= new JsonArray())).Add(e));
            _nwSel[d.Id] = d.List("eintraege").Count - 1;
        },
        (d, created) => [])
    {
        OnApplyNote = "Gerechnet hat das Programm, nicht die KI – „Ja, behalten“ übernimmt den Eintrag ins Laborheft (ein Rückgängig-Schritt).",
    };
}
