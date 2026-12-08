using System.Text.Json.Nodes;
using Avalonia.Controls;
using Trendo.Core;
using Trendo.Core.Cad;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Brett;

namespace Trendo.App;

/// <summary>T-0824c (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Brettspiele entwerfen“ (STUDIO-BOARDGAME-01). Plan in Millimetern, Karten aus Vorlage und Tabelle, Regelheft, Chancen, Testpartie, Simulation, Druckbogen, Schachtel und 3D-Teile.
/// Kern: <see cref="Brettspiel"/>; Ansichten: MainWindow.BrettspielAnsicht.cs.</summary>
public partial class MainWindow
{
    public const string BrettKey = "brettspiel-programm";
    public const string BrettStudio = "STUDIO-BOARDGAME-01";

    private void InitBrettspiel() => RegisterProgram(FachTabs, BgSpec(), "brettspiel", "brettspiele", "kartenspiel entwerfen", "spielkarten", "spielplan", "würfelspiel", "regelheft", "spielfiguren", "nandeck", "component studio", "tabletop", "würfelwahrscheinlichkeit");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, (BrettPartie.Simulation S, string Stand)> _bgSim = []; readonly Dictionary<string, (double X, double Y)> _bgMarke = []; readonly Dictionary<string, int> _bgSeite = []; readonly HashSet<string> _bgHand = [], _bgWeg = [], _bgRueck = [];
    public BrettPartie.Simulation? BgErgebnis(ProgramDocument d) => _bgSim.TryGetValue(d.Id, out var s) && s.Stand == BgStand(BgBuch(d)) ? s.S : null;
    /// <summary>Alles, was das Ergebnis der Simulation bestimmt. Ändert es sich, verschwindet das alte Ergebnis.</summary>
    static string BgStand(BrettBuch b) { var x = new BrettBuch { Plan = b.Plan, Regeln = b.Regeln, Serien = b.Serien }; (x.Frage.Spieler, x.Frage.Partien, x.Frage.Saat) = (b.Frage.Spieler, b.Frage.Partien, b.Frage.Saat); return Brettspiel.Json(x).ToJsonString(); }

    public static BrettBuch BgBuch(ProgramDocument d) => Brettspiel.Lesen(d.Data);
    static T BgAendern<T>(ProgramDocument d, string label, Func<BrettBuch, T> f) { var b = BgBuch(d); var r = f(b); if (Brettspiel.Problem(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, Brettspiel.Json(b)); return r; }
    static void BgTun(ProgramDocument d, string label, Action<BrettBuch> f) => BgAendern(d, label, b => { f(b); return 0; });
    static BrettSerie BgDa(BrettSerie? s) => s ?? throw new InvalidOperationException("Leg zuerst Karten, Plättchen oder Marker an.");
    static BrettFeld BgDa(BrettFeld? f) => f ?? throw new InvalidOperationException("Wähl zuerst ein Feld auf dem Plan.");
    static void BgSerie(ProgramDocument d, string label, Action<BrettSerie> f) => BgTun(d, label, b => f(BgDa(Brettspiel.Serie(b))));
    static void BgFeld(ProgramDocument d, string label, Action<BrettFeld> f) => BgTun(d, label, b => f(BgDa(Brettspiel.Feld(b))));
    public void BgZeige(ProgramDocument d, string a) => BgTun(d, "Ansicht", b => b.Ansicht = a);

    // ---------------- Plan ----------------

    public void BgStrecke(ProgramDocument d)
    {
        var n = BgAendern(d, "Laufstrecke angelegt", b => { b.Ansicht = "plan"; if (b.Plan.Raster == "ohne") b.Plan.Raster = "quadrat"; var n = Math.Min(40, Brettspiel.Zellen(b.Plan).Count); Brettspiel.StreckeAnlegen(b, n); return n; }); _progMsg[BrettKey] = $"Laufstrecke mit {n} Feldern angelegt. Klick ein Feld an und gib ihm eine Wirkung.";
    }
    void BgNeuesFeld(ProgramDocument d)
    {
        BgTun(d, "Feld angelegt", b => { b.Ansicht = "plan"; var p = b.Plan; var m = p.Mass; IEnumerable<(double X, double Y)> z = p.Raster == "ohne" ? from y in Enumerable.Range(0, (int)(p.H / m)) from x in Enumerable.Range(0, (int)(p.B / m)) select ((x + 0.5) * m, (y + 0.5) * m) : Brettspiel.Zellen(p).Select(c => (c.X, c.Y)); var frei = z.Where(c => Brettspiel.FeldBei(p, c.X, c.Y) is null).Take(1).ToList(); if (frei.Count == 0) throw new InvalidOperationException("Auf dem Plan ist kein Platz mehr."); Brettspiel.NeuesFeld(b, frei[0].X, frei[0].Y); }); HausFokus("bg-f-text");
    }
    /// <summary>Klick auf den Plan: Feld wählen, leere Stelle belegen, mit Umschalt oder nach „Weg verbinden“ einen Weg setzen oder lösen.</summary>
    void BgKlick(ProgramDocument d, double x, double y, bool um)
    {
        var b = BgBuch(d); var f = Brettspiel.FeldBei(b.Plan, x, y); if (f is null) { BgTun(d, "Feld angelegt", c => Brettspiel.NeuesFeld(c, x, y)); _progMsg[BrettKey] = "Feld angelegt. Rechts bekommt es Text und Wirkung."; return; }
        if ((um | _bgWeg.Remove(d.Id)) && Brettspiel.Feld(b) is { } von && von.Id != f.Id) { var an = BgAendern(d, "Weg", c => Brettspiel.WegUmschalten(c, von.Id, f.Id)); _progMsg[BrettKey] = an ? "Weg verbunden." : "Weg gelöst."; } else if (b.AktivFeld != f.Id) BgTun(d, "Feld gewählt", c => c.AktivFeld = f.Id);
    }
    void BgZiehen(ProgramDocument d, (double X, double Y) von, (double X, double Y) nach) => BgTun(d, "Feld verschoben", b =>
    {
        var f = Brettspiel.FeldBei(b.Plan, von.X, von.Y); if (f is null) return; b.Plan.Felder.Remove(f); BrettFeld n; try { n = Brettspiel.NeuesFeld(b, nach.X, nach.Y); } catch (InvalidOperationException) { throw new InvalidOperationException("Dort liegt schon ein Feld."); } b.Plan.Felder.Remove(n); (f.X, f.Y) = (n.X, n.Y); b.Plan.Felder.Add(f); b.AktivFeld = f.Id;
    });
    void BgWegStart(ProgramDocument d) { BgZeige(d, "plan"); BgDa(Brettspiel.Feld(BgBuch(d))); _bgWeg.Add(d.Id); _progMsg[BrettKey] = "Klick jetzt das zweite Feld an. Ein vorhandener Weg wird dabei gelöst."; }
    void BgFeldWeg(ProgramDocument d) { BgTun(d, "Feld entfernt", b => Brettspiel.FeldWeg(b, BgDa(Brettspiel.Feld(b)).Id)); _progMsg[BrettKey] = "Feld entfernt. Strg+Z holt es zurück."; }
    void BgLeeren(ProgramDocument d) { BgTun(d, "Plan geleert", b => { b.Ansicht = "plan"; b.Plan.Felder.Clear(); b.Plan.Wege.Clear(); b.AktivFeld = ""; }); _progMsg[BrettKey] = "Plan geleert. Strg+Z holt alles zurück."; }

    // ---------------- Karten ----------------

    public void BgNeueSerie(ProgramDocument d, string art) { var s = BgAendern(d, "Serie angelegt", b => { b.Ansicht = "karten"; return Brettspiel.NeueSerie(b, art); }); _progMsg[BrettKey] = $"„{s.Name}“ angelegt. Füll die erste Karte aus oder lies eine Tabelle ein."; HausFokus("bg-w-0"); }
    void BgNeueKarte(ProgramDocument d) { BgTun(d, "Karte angelegt", b => { b.Ansicht = "karten"; var s = BgDa(Brettspiel.Serie(b)); s.Karten.Add(new() { Werte = [.. s.Spalten.Select(_ => "")] }); b.AktivKarte = s.Karten.Count - 1; }); HausFokus("bg-w-0"); }
    void BgKarteWeg(ProgramDocument d) => BgTun(d, "Karte entfernt", b => { var s = BgDa(Brettspiel.Serie(b)); if (b.AktivKarte < 0 || b.AktivKarte >= s.Karten.Count) throw new InvalidOperationException("Wähl zuerst eine Karte."); s.Karten.RemoveAt(b.AktivKarte); b.AktivKarte = Math.Max(0, b.AktivKarte - 1); });
    void BgSerieWeg(ProgramDocument d) { var n = BgAendern(d, "Serie entfernt", b => { var s = BgDa(Brettspiel.Serie(b)); if (b.Partie.Zuege.Any(z => z.Ziel == s.Id)) throw new InvalidOperationException("Die laufende Testpartie benutzt diese Serie. Starte zuerst eine neue Partie."); b.Serien.Remove(s); if (b.Regeln.Kartenserie == s.Id) b.Regeln.Kartenserie = ""; b.AktivSerie = ""; b.AktivKarte = 0; return s.Name; }); _progMsg[BrettKey] = $"„{n}“ entfernt. Strg+Z holt die Serie zurück."; }
    async Task BgPickCsv(ProgramDocument d) { if (NurPersonSperre(BrettKey, "Tabelle einlesen")) return; if (await PickMediaFile("bg-csv", "Kartentabelle", ["*.csv", "*.txt"]) is { } f) ProgramRun(BrettKey, () => BgEinlesen(d, f)); }
    async Task BgPickSymbol(ProgramDocument d) { if (NurPersonSperre(BrettKey, "Symbol einlesen")) return; if (await PickMediaFile("bg-symbol", "Symbol", ["*.svg"]) is { } f) ProgramRun(BrettKey, () => BgEinlesen(d, f)); }
    public void BgEinlesen(ProgramDocument d, string f)
    {
        var name = Path.GetFileNameWithoutExtension(f); if (Path.GetExtension(f).Equals(".svg", StringComparison.OrdinalIgnoreCase)) { var svg = GtTextDatei(f, [".svg"], 500_000); var y = BgAendern(d, "Symbol eingelesen", b => { b.Ansicht = "karten"; var y = BrettZeichnen.SvgLesen(svg, Brettspiel.FreierName([.. b.Symbole.Select(s => s.Name), .. BrettZeichnen.Symbole.SelectMany(s => new[] { s.Id, s.Name })], name.Length > 34 ? name[..34] : name)); b.Symbole.Add(y); return y; }); _progMsg[BrettKey] = $"Symbol „{y.Name}“ ist da. Schreib den Namen in die Spalte Symbol."; return; }
        var csv = GtTextDatei(f, [".csv", ".txt"], 2_000_000); var (s, fehler) = BgAendern(d, "Tabelle eingelesen", b => { b.Ansicht = "karten"; return Brettspiel.CsvEinlesen(b, csv, name); }); _progMsg[BrettKey] = $"„{s.Name}“ mit {(s.Karten.Count == 1 ? "1 Karte" : s.Karten.Count + " Karten")} als neue Serie angelegt." + (fehler.Count == 0 ? "" : $" Ausgelassen: {string.Join(" ", fehler.Take(3))}{(fehler.Count > 3 ? $" und {fehler.Count - 3} weitere" : "")}");
    }

    // ---------------- Regelheft ----------------

    public void BgKapitel(ProgramDocument d)
    {
        var k = BgAendern(d, "Kapitel angelegt", b => { b.Ansicht = "regeln"; var t = Brettspiel.Kapitel.FirstOrDefault(x => x.Pflicht && b.Regelheft.All(r => r.Art != x.Id)); if (t.Id is null) t = Brettspiel.Kapitel[^1]; var n = new BrettKapitel { Art = t.Id, Titel = t.Name, Text = t.Id == "material" ? Brettspiel.Material(b) : "" }; b.Regelheft.Add(n); b.AktivKapitel = b.Regelheft.Count - 1; return t; }); _progMsg[BrettKey] = $"„{k.Name}“ angelegt. {k.Hilfe}"; HausFokus("bg-k-text");
    }
    void BgMaterial(ProgramDocument d) { BgTun(d, "Material", b => { b.Ansicht = "regeln"; var k = b.Regelheft.FirstOrDefault(x => x.Art == "material"); if (k is null) b.Regelheft.Add(k = new() { Art = "material", Titel = "Material" }); k.Text = Brettspiel.Material(b); b.AktivKapitel = b.Regelheft.IndexOf(k); }); _progMsg[BrettKey] = "Materialliste aus dem Projekt übernommen. Strg+Z holt den alten Text zurück."; }
    void BgKapitelWeg(ProgramDocument d) => BgTun(d, "Kapitel entfernt", b => { if (b.AktivKapitel < 0 || b.AktivKapitel >= b.Regelheft.Count) throw new InvalidOperationException("Wähl zuerst ein Kapitel."); b.Regelheft.RemoveAt(b.AktivKapitel); b.AktivKapitel = Math.Max(0, b.AktivKapitel - 1); });

    // ---------------- Partie und Simulation ----------------

    public void BgPartieStart(ProgramDocument d)
    {
        var n = BgAendern(d, "Testpartie gestartet", b => { b.Ansicht = "partie"; var n = b.Partie.Spieler.Count >= 2 ? b.Partie.Spieler.Count : Math.Max(2, b.SpielerVon); if (b.Partie.Spieler.Count < 2) b.Partie.Spieler = [.. Enumerable.Range(1, n).Select(i => "Person " + i)]; b.Partie.Saat = Random.Shared.Next(1, 100000); b.Partie.Zuege.Clear(); BrettPartie.Stand(b); return n; }); _bgHand.Remove(d.Id); _progMsg[BrettKey] = $"Neue Partie für {n} Personen an diesem PC. {BgBuch(d).Partie.Spieler[0]} beginnt.";
    }
    public void BgZug(ProgramDocument d, string art, string ziel = "", int wert = 0, int wer = -1)
    {
        var p = BgAendern(d, "Zug", b => { b.Ansicht = "partie"; if (b.Partie.Spieler.Count < 2) throw new InvalidOperationException("Starte zuerst eine Testpartie."); if (b.Partie.Zuege.Count >= Brettspiel.MaxZuege) throw new InvalidOperationException("Die Partie hat 5000 Züge erreicht. Starte eine neue."); b.Partie.Zuege.Add(new() { Art = art, Ziel = ziel, Wert = wert, Spieler = wer }); return BrettPartie.Stand(b); }); if (art is "wurf" or "weiter") _bgHand.Remove(d.Id); _progMsg[BrettKey] = p.Protokoll[^1];
    }
    public void BgZurueck(ProgramDocument d) { BgTun(d, "Zug zurückgenommen", b => { b.Ansicht = "partie"; if (b.Partie.Zuege.Count == 0) throw new InvalidOperationException("Es gibt keinen Zug zum Zurücknehmen."); b.Partie.Zuege.RemoveAt(b.Partie.Zuege.Count - 1); }); _bgHand.Remove(d.Id); _progMsg[BrettKey] = "Letzter Zug zurückgenommen."; }

    public async Task BgSimulieren(ProgramDocument d)
    {
        BgZeige(d, "simulation"); var b = BgBuch(d); _progMsg[BrettKey] = "Partien werden gerechnet …"; Show(BrettKey);
        try { var s = await Task.Run(() => BrettPartie.Simulieren(b, b.Frage.Spieler, b.Frage.Partien, b.Frage.Saat)); DdErgebnis(BrettKey, () => { _bgSim[d.Id] = (s, BgStand(b)); _progMsg[BrettKey] = $"{s.Partien.ToString("N0", Brettspiel.De)} Partien gerechnet."; }); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException) { DdErgebnis(BrettKey, () => throw e); }
    }

    // ---------------- Druck und 3D ----------------

    static List<BrettDruck.Seite> BgNetze(BrettBuch b, bool kacheln) => [.. BrettDruck.Schachtel(b.Schachtel).SelectMany(n => kacheln ? BrettDruck.Kacheln(n.Bild, b.Druck.Papier, n.Name) : [BrettDruck.Ganz(n.Bild, 0, false)])];
    static string BgPdf(string f, IReadOnlyList<BrettDruck.Seite> s, string titel) => RzAtomic(f, t => File.WriteAllBytes(t, BrettDruck.Pdf(s, titel)));
    /// <summary>PNG mit 300 dpi aus demselben PDF, das auch gedruckt wird.</summary>
    static string BgPng(string f, BrettBild v, string titel) => RzAtomic(f, t =>
    {
        var dir = Directory.CreateTempSubdirectory("trendo-brett-"); try { var p = Path.Combine(dir.FullName, "bild.pdf"); File.WriteAllBytes(p, BrettDruck.Pdf([new(v)], titel)); PdfView.SavePng(p, 0, 300, t); } finally { dir.Delete(true); }
    });
    static string Bg3mf(ProgramDocument d, string f) { var t = BgBuch(d).Teil; return RzAtomic(f, x => CadExport.Write3mf([(BrettTeile.Arten.First(a => a.Id == t.Art).Name, "#C9B37A", BrettTeile.Bauen(t))], x)); }
    /// <summary>3D-Teil als 3MF speichern und auf der Seite 3D-Druck öffnen. Gedruckt wird erst dort.</summary>
    public void BgDrucken3d(ProgramDocument d)
    {
        if (AssistQuiet > 0) throw new InvalidOperationException("Das Teil gibt nur die Person an den 3D-Druck."); var t = BgBuch(d).Teil; var o = Path.Combine(WorkFolder("3D"), "Brettspiel"); Directory.CreateDirectory(o); var n = BrettTeile.Arten.First(a => a.Id == t.Art).Name; var f = Path.Combine(o, n + ".3mf"); for (var i = 2; File.Exists(f); i++) f = Path.Combine(o, $"{n} {i}.3mf"); Bg3mf(d, f); Open3dPrint(f);
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction BgKiKarten => new(new AssistAction("karten.anlegen", "Neue Kartenserie anlegen", ["karte", "karten", "kartenserie", "ereigniskarten", "plättchen", "marker", "serie", "anlegen", "mach", "schreib"],
        [new AssistParam("name", "Name der Serie"), new AssistParam("karten", "Alle Karten in einem Text, je Karte „Titel: Text“, getrennt durch |", Max: 20000, Multiline: true), new AssistParam("symbol", "Ein Symbol für alle: " + string.Join(", ", BrettZeichnen.Symbole.Select(s => s.Id)), Required: false, Default: "stern"), new AssistParam("anzahl", "Wie oft jede Karte vorkommt, 1 bis 20", Required: false, Default: "1")]),
        (d, a) =>
        {
            string W(string k) => (a.GetValueOrDefault(k) ?? "").Trim(); var b = BgBuch(d); var karten = BgKartenAus(W("karten")).Distinct().ToList(); if (karten.Count == 0) throw new InvalidOperationException("Die KI hat keine Karten geliefert. Nichts übernommen."); if (karten.Count > 100) throw new InvalidOperationException("Die KI hat mehr als 100 Karten geliefert. Nichts übernommen.");
            var n = W("anzahl").Length == 0 ? 1 : int.TryParse(W("anzahl"), out var v) && v is >= 1 and <= 20 ? v : throw new InvalidOperationException("Die KI hat keine passende Anzahl geliefert. Nichts übernommen."); var sy = BrettZeichnen.Symbol(b, W("symbol")) is null ? "stern" : W("symbol"); var name = W("name").Length == 0 ? "Karten" : W("name"); var s = Brettspiel.NeueSerie(b, "karte", name.Length > 50 ? name[..50] : name);
            var wirkt = karten.Any(k => k.Wirkung.Length > 0); s.Spalten = wirkt ? ["Titel", "Text", "Symbol", "Wirkung", "Wert"] : ["Titel", "Text", "Symbol"]; s.Karten = [.. karten.Select(k => { var bild = k.Symbol.Length > 0 && BrettZeichnen.Symbol(b, k.Symbol) is not null ? k.Symbol : sy; return new BrettKarte { Anzahl = n, Werte = wirkt ? [k.Titel, k.Text, bild, k.Wirkung, SkT(k.Wert)] : [k.Titel, k.Text, bild] }; })]; b.Ansicht = "karten"; if (Brettspiel.Problem(b) is { } p) throw new InvalidOperationException(p + " Nichts übernommen."); GeldSetzen(d, "Karten von der KI", Brettspiel.Json(b)); _progMsg[BrettKey] = $"KI: „{s.Name}“ mit {(karten.Count == 1 ? "1 Karte" : karten.Count + " Karten")} angelegt. Lies die Texte durch.";
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Serie dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus." };

    public readonly record struct BgKiKarte(string Titel, string Text, string Symbol = "", string Wirkung = "", int Wert = 0);
    [System.Text.RegularExpressions.GeneratedRegex(@"[\s,;|]*\b(Titel|Text|Symbol|Wirkung|Wert|Anzahl)\s*:", System.Text.RegularExpressions.RegexOptions.IgnoreCase)] private static partial System.Text.RegularExpressions.Regex BgFeldname();

    /// <summary>Liest „Titel: Text“ je Karte, getrennt durch |, Zeile oder ;. Kleine Modelle schreiben auch die Feldnamen aus („Titel: Regen|Text: …|Wirkung: zurueck|Wert: 2“) oder liefern eine JSON-Liste; beides ergibt dieselben Karten.</summary>
    public static List<BgKiKarte> BgKartenAus(string t)
    {
        if (t.StartsWith('[')) try { if (JsonNode.Parse(t) is JsonArray j) t = string.Join("|", j.Select(x => x is JsonObject o ? o.Any(k => k.Key.Equals("titel", StringComparison.OrdinalIgnoreCase)) ? string.Join("|", o.OrderBy(k => k.Key.Equals("titel", StringComparison.OrdinalIgnoreCase) ? 0 : 1).Select(k => $"{k.Key}: {k.Value}")) : string.Join(": ", o.Select(k => k.Value?.ToString())) : x?.ToString())); } catch (System.Text.Json.JsonException) { t = t.Trim('[', ']'); }
        static string Kurz(string x, int n) => x.Length > n ? x[..n] : x; static string Putz(string x) => x.Trim('"', '-', '•', '*', ' ', ',', '|', ';', '\n', '\r'); var l = new List<BgKiKarte>(); var felder = BgFeldname().Matches(t);
        if (felder.Any(m => m.Groups[1].Value.Equals("Titel", StringComparison.OrdinalIgnoreCase)))
        {
            for (var i = 0; i < felder.Count; i++)
            {
                var ab = felder[i].Index + felder[i].Length; var w = Putz(t[ab..(i + 1 < felder.Count ? felder[i + 1].Index : t.Length)]); var f = felder[i].Groups[1].Value.ToLowerInvariant(); if (f == "titel") { l.Add(new(Kurz(w, 100), "")); continue; } if (l.Count == 0) continue;
                l[^1] = f switch { "text" => l[^1] with { Text = Kurz(w, 800) }, "symbol" => l[^1] with { Symbol = w }, "wirkung" => l[^1] with { Wirkung = w.ToLowerInvariant().Replace("ü", "ue") }, "wert" => l[^1] with { Wert = int.TryParse(w, out var n) ? n : 0 }, _ => l[^1] };
            }
            return [.. l.Where(k => k.Titel.Length > 0).Select(k => BgSatz(k.Wirkung, k.Wert) is { } z ? k with { Text = k.Text.Contains(z, StringComparison.OrdinalIgnoreCase) ? k.Text : (k.Text + " " + z).Trim() } : k with { Wirkung = "", Wert = 0 })];
        }
        var teile = t.Split(t.Contains('|') ? ['|'] : t.Contains('\n') ? ['\n'] : new[] { ';' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return [.. teile.Select(Putz).Where(x => x.Length > 0).Select(x => { var i = x.IndexOf(':'); return i > 0 ? new BgKiKarte(Kurz(x[..i].Trim(), 100), Kurz(x[(i + 1)..].Trim(), 900)) : new BgKiKarte(Kurz(x, 100), ""); })];
    }
    /// <summary>Was die Karte bewirkt, als Satz für den Kartentext. Sonst stünde die Wirkung nur in der Tabelle und nicht auf der gedruckten Karte.</summary>
    static string? BgSatz(string w, int n) => w == "nochmal" ? "Würfle noch einmal." : n is < 1 or > 20 ? null : w switch { "vor" => n == 1 ? "Zieh 1 Feld vor." : $"Zieh {n} Felder vor.", "zurueck" => n == 1 ? "Geh 1 Feld zurück." : $"Geh {n} Felder zurück.", "aussetzen" => n == 1 ? "Setz 1 Runde aus." : $"Setz {n} Runden aus.", "punkte" => n == 1 ? "Du bekommst 1 Punkt." : $"Du bekommst {n} Punkte.", _ => null };
    /// <summary>Nach jeder KI-Änderung: Es darf nur eine neue Serie dazukommen.</summary>
    public static string? BgKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Brettspiel.Lesen(vorher); var b = Brettspiel.Lesen(nachher); var alt = a.Serien.Select(s => s.Id).ToHashSet(); b.Serien.RemoveAll(s => !alt.Contains(s.Id)); (b.Ansicht, b.AktivSerie, b.AktivKarte, b.AktivElement) = (a.Ansicht, a.AktivSerie, a.AktivKarte, a.AktivElement); return Brettspiel.Json(a).ToJsonString() == Brettspiel.Json(b).ToJsonString() ? null : "Die KI darf in „Brettspiele entwerfen“ nur neue Kartenserien anlegen. Vorhandenes bleibt.";
    }
    /// <summary>Sicht für KI-Dienste: ohne Notiz, ohne Namen der Mitspielenden und ohne Texte aus eingelesenen Tabellen und Symboldateien.</summary>
    public static JsonObject BgKiSicht(JsonObject d)
    {
        var b = Brettspiel.Lesen(d); b.Notiz = ""; b.Partie.Spieler = [.. b.Partie.Spieler.Select((_, i) => "Person " + (i + 1))];
        foreach (var (s, i) in b.Serien.Select((s, i) => (s, i)).Where(x => x.s.Fremd)) { s.Name = $"Tabelle {i + 1}"; s.Rueckseite = ""; s.Spalten = [.. s.Spalten.Select((_, n) => $"Spalte {n + 1}")]; s.Elemente = []; foreach (var k in s.Karten) k.Werte = [.. k.Werte.Select(_ => "")]; }
        foreach (var (y, i) in b.Symbole.Select((y, i) => (y, i))) { var neu = $"Eigenes Symbol {i + 1}"; foreach (var k in b.Serien.SelectMany(s => s.Karten)) k.Werte = [.. k.Werte.Select(v => v == y.Name ? neu : v)]; foreach (var s in b.Serien) { if (s.Ruecksymbol == y.Name) s.Ruecksymbol = neu; foreach (var e in s.Elemente) if (e.Inhalt == y.Name) e.Inhalt = neu; } y.Name = neu; }
        return Brettspiel.Json(b);
    }

    // ---------------- Programm ----------------

    ProgramSpec BgSpec() => new(BrettKey, BrettStudio, "Brettspiele entwerfen")
    {
        Sentence = "Spielplan, Karten und Regeln entwerfen, am PC ausprobieren und in Originalgröße drucken.", Folder = "Brettspiele", ScrollWorkspace = true,
        GroupLevels = new() { ["Plan"] = 0, ["Karten"] = 0, ["Regelheft"] = 0, ["Spielen"] = 0, ["Schachtel und Teile"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["bg-strecke", "bg-karten", "bg-kapitel", "bg-partie-start", "bg-simulieren"],
        Templates = [new("leer", "Neues Brettspiel", "Leerer Plan, 277 × 190 mm", () => { var b = new BrettBuch(); b.Plan.Mass = 30; return Brettspiel.Json(b); }), new("beispiel", "Beispiel: Wegspiel", "Laufstrecke, Wegkarten, Münzen und Regelheft", () => Brettspiel.Json(Brettspiel.BeispielBuch()))],
        Ribbon =
        [
            ("Plan", [
                new ProgramCmd("bg-strecke", "Laufstrecke anlegen", d => BgStrecke(d), Tip: "Bis zu 40 Felder als Schlangenlinie auf den leeren Plan") { NoKi = true }, new ProgramCmd("bg-feld", "Feld anlegen", d => BgNeuesFeld(d)) { NoKi = true }, new ProgramCmd("bg-weg", "Weg verbinden", d => BgWegStart(d), Tip: "Vom gewählten Feld zum nächsten Klick") { NoKi = true },
                new ProgramCmd("bg-nummer", "In die Laufstrecke oder heraus", d => BgTun(d, "Laufstrecke", b => Brettspiel.Nummer(b, BgDa(Brettspiel.Feld(b)).Id)), Level: 1) { NoKi = true }, new ProgramCmd("bg-feld-weg", "Feld entfernen", d => BgFeldWeg(d), Level: 1) { NoKi = true }, new ProgramCmd("bg-leeren", "Plan leeren", d => BgLeeren(d), Level: 1) { NoKi = true },
            ]),
            ("Karten", [
                new ProgramCmd("bg-karten", "Karten anlegen", d => BgNeueSerie(d, "karte"), Tip: "63 × 88 mm") { NoKi = true }, new ProgramCmd("bg-plaettchen", "Plättchen anlegen", d => BgNeueSerie(d, "plaettchen"), Tip: "Sechseck, 40 mm breit") { NoKi = true }, new ProgramCmd("bg-marker", "Marker anlegen", d => BgNeueSerie(d, "marker"), Tip: "Rund, 22 mm") { NoKi = true },
                new ProgramCmd("bg-karte", "Karte dazu", d => BgNeueKarte(d)) { NoKi = true }, new ProgramCmd("bg-karte-weg", "Karte entfernen", d => BgKarteWeg(d), Level: 1) { NoKi = true }, new ProgramCmd("bg-serie-weg", "Serie entfernen", d => BgSerieWeg(d), Level: 1) { NoKi = true },
                new ProgramCmd("bg-csv", "Tabelle einlesen …", d => _ = BgPickCsv(d), Tip: "CSV als neue Serie mit der gewählten Vorlage") { NurPerson = true }, new ProgramCmd("bg-symbol", "Symbol einlesen …", d => _ = BgPickSymbol(d), Level: 1, Tip: "SVG mit Flächen") { NurPerson = true },
            ]),
            ("Regelheft", [new ProgramCmd("bg-kapitel", "Nächstes Kapitel", d => BgKapitel(d), Tip: "Legt das nächste fehlende Pflichtkapitel an") { NoKi = true }, new ProgramCmd("bg-material", "Materialliste übernehmen", d => BgMaterial(d), Level: 1) { NoKi = true }, new ProgramCmd("bg-kapitel-weg", "Kapitel entfernen", d => BgKapitelWeg(d), Level: 1) { NoKi = true }]),
            ("Spielen", [new ProgramCmd("bg-partie-start", "Neue Testpartie", d => BgPartieStart(d)) { NoKi = true }, new ProgramCmd("bg-wurf", "Würfeln und ziehen", d => BgZug(d, "wurf")) { NoKi = true }, new ProgramCmd("bg-zurueck", "Zug zurücknehmen", d => BgZurueck(d)) { NoKi = true }, new ProgramCmd("bg-simulieren", "Partien simulieren", d => _ = BgSimulieren(d)) { NoKi = true }]),
            ("Schachtel und Teile", [new ProgramCmd("bg-schachtel-serie", "Schachtel für gewählte Serie", d => BgTun(d, "Schachtel", b => { b.Ansicht = "schachtel"; BrettDruck.AusSerie(b, BgDa(Brettspiel.Serie(b))); }), Level: 1) { NoKi = true }, new ProgramCmd("bg-3d", "Teil an den 3D-Druck geben", d => BgDrucken3d(d), Level: 1, Tip: "Speichert 3MF und öffnet die Seite 3D-Druck") { NoKi = true, NurPerson = true }]),
            ("Ansehen", [.. Brettspiel.Ansichten.Select(a => new ProgramCmd("bg-v-" + a.Id, a.Name, d => BgZeige(d, a.Id)) { NoKi = true })]),
        ],
        MainStep = d => { var b = BgBuch(d); return b.Plan.Felder.Count == 0 && b.Serien.Count == 0 ? "bg-strecke" : b.Serien.Count == 0 ? "bg-karten" : Brettspiel.Kapitel.Any(k => k.Pflicht && b.Regelheft.All(r => r.Art != k.Id)) ? "bg-kapitel" : b.Ansicht == "simulation" ? "bg-simulieren" : b.Partie.Spieler.Count < 2 ? "bg-partie-start" : b.Ansicht == "partie" ? BrettPartie.Stand(b).Vorbei ? "bg-partie-start" : "bg-wurf" : "bg-simulieren"; },
        Exports = SkEigeneNamen(
        [
            SkSpaeter("bogen", "Druckbogen der Serie (PDF)", ".pdf", (d, f) => { var b = BgBuch(d); var s = BgDa(Brettspiel.Serie(b)); return BgPdf(f, BrettDruck.Bogen(b, s), s.Name); }), SkSpaeter("alles", "Druckbogen aller Serien (PDF)", ".pdf", (d, f) => { var b = BgBuch(d); var l = b.Serien.Where(s => s.Karten.Sum(k => k.Anzahl) > 0).ToList(); BgDa(l.FirstOrDefault()); return BgPdf(f, [.. l.SelectMany(s => BrettDruck.Bogen(b, s))], d.Title); }),
            SkSpaeter("plan-blaetter", "Spielplan auf Blättern (PDF)", ".pdf", (d, f) => { var b = BgBuch(d); return BgPdf(f, BrettDruck.Kacheln(BrettZeichnen.Plan(b), b.Druck.Papier, "Spielplan"), d.Title); }), new("regelheft", "Regelheft (PDF)", ".pdf", (d, f) => { var b = BgBuch(d); if (b.Regelheft.All(k => k.Text.Trim().Length == 0)) throw new InvalidOperationException("Das Regelheft ist noch leer."); return RzAtomic(f, t => BrettDruck.Regelheft(b, d.Title, t)); }),
            SkSpaeter("plan", "Spielplan in einem Stück (PDF)", ".pdf", (d, f) => { var b = BgBuch(d); return BgPdf(f, [BrettDruck.Ganz(BrettZeichnen.Plan(b, b.Druck.Beschnitt), b.Druck.Beschnitt, true)], d.Title); }), new("schachtel", "Schachtel in einem Stück (PDF)", ".pdf", (d, f) => BgPdf(f, BgNetze(BgBuch(d), false), "Schachtel")), new("schachtel-blaetter", "Schachtel auf Blättern (PDF)", ".pdf", (d, f) => BgPdf(f, BgNetze(BgBuch(d), true), "Schachtel")),
            SkSpaeter("karte-png", "Gewählte Karte (PNG)", ".png", (d, f) => { var b = BgBuch(d); var s = BgDa(Brettspiel.Serie(b)); if (s.Karten.Count == 0) throw new InvalidOperationException("Die Serie hat keine Karte."); return BgPng(f, BrettZeichnen.Teil(b, s, Math.Clamp(b.AktivKarte, 0, s.Karten.Count - 1), false), s.Name); }), SkSpaeter("plan-png", "Spielplan (PNG)", ".png", (d, f) => BgPng(f, BrettZeichnen.Plan(BgBuch(d)), d.Title)),
            new("csv", "Serie als Tabelle (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + Brettspiel.Csv(BgDa(Brettspiel.Serie(BgBuch(d))))); return f; }), SkSpaeter("stl", "3D-Teil (STL)", ".stl", (d, f) => { var t = BrettTeile.Bauen(BgBuch(d).Teil); return RzAtomic(f, x => CadExport.WriteStl([t], x)); }), SkSpaeter("3mf", "3D-Teil (3MF)", ".3mf", Bg3mf),
        ], (d, n) => { var b = BgBuch(d); return n switch { "bogen" => "Druckbogen " + Brettspiel.Serie(b)?.Name, "karte-png" when Brettspiel.Serie(b) is { } s => $"{s.Name} {Math.Clamp(b.AktivKarte, 0, Math.Max(0, s.Karten.Count - 1)) + 1}", "csv" => "Tabelle " + Brettspiel.Serie(b)?.Name, "stl" or "3mf" => BrettTeile.Arten.First(a => a.Id == b.Teil.Art).Name, _ => null }; }),
        SimpleExports = 4, KiActions = [BgKiKarten], KiCheck = KiOderClaude(BgKiCheck, BgClaudeCheck), KiLocked = ["notiz"], KiView = BgKiSicht, KiNurSicht = true, KiDarfSichern = true, KiSichtExporte = ["bogen", "csv", "plan"],
        KiHint = "In „Brettspiele entwerfen“ legst du mit „karten.anlegen“ genau eine neue Kartenserie an. Dein Plan hat immer genau einen Schritt: name, karten (alle Karten in einem Text, zum Beispiel „Regen: Geh 2 Felder zurück.|Sonne: Zieh 1 Feld vor.“), symbol, anzahl (wie oft jede Karte vorkommt). Jede Karte steht genau einmal in „karten“, auch wenn sie mehrfach gebraucht wird: „sechs Karten, jede zweimal“ heißt sechs Karten im Text und anzahl 2. Nimm nie „dokument.setzen“ und nicht einen Schritt je Karte. Schreib eigene Texte, keine Karten, Namen oder Regeln bekannter Spiele. Vorhandenes änderst du nicht.",
        FirstStep = new("Spielplan anlegen", "Trendo legt eine Laufstrecke mit Start und Ziel an. Für ein reines Kartenspiel nimm „Karten anlegen“.", d => BgStrecke(d), d => { var b = BgBuch(d); return b.Plan.Felder.Count == 0 && b.Serien.Count == 0; }) { Befehl = "bg-strecke" }, FirstStepStreifen = true,
        Workspace = BgWorkspace, DataCheck = d => BgBuch(d),
        Status = d => { var b = BgBuch(d); var (f, k, l) = (b.Plan.Felder.Count, b.Serien.Sum(s => s.Karten.Sum(x => x.Anzahl)), Brettspiel.RegelLuecken(b).Count); return $"{(f == 1 ? "1 Feld" : f + " Felder")} · {(k == 1 ? "1 Karte oder Teil" : k + " Karten und Teile")} · {(l == 0 ? "Regelheft vollständig" : l == 1 ? "1 Lücke im Regelheft" : l + " Lücken im Regelheft")}"; },
        Help = "Auf dem Plan setzt ein Klick auf eine leere Stelle ein Feld, Ziehen verschiebt es. Umschalt und Klick verbindet das gewählte Feld mit einem anderen. Pfeile wandern, Enter setzt oder wählt, Entf entfernt. "
             + "Karten bestehen aus einer Vorlage und einer Tabelle: {Titel} in der Vorlage holt den Text aus der Spalte Titel. Die Spalten „Wirkung“ und „Wert“ gelten in Testpartie und Simulation. "
             + "Die Simulation rechnet nur Regeln, die sich als Bausteine beschreiben lassen, und nennt den Rest. Druck die Bögen mit 100 % und miss die Linie von 100 mm nach. Bei Duplexdruck wähl im Druckdialog dieselbe Kante wie hier.",
    };
}
