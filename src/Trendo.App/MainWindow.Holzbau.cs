using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Technik.Holz;

namespace Trendo.App;

/// <summary>T-0823b (Etappe 0.9.140 „Technik“): Studio „Werkstatt &amp; Holzbau“ (STUDIO-WOODWORK-01) als Programm der Hülle. Vier Ansichten: Werkstück (Stückliste, 3D, Maße),
/// Zuschnitt (Lager, geprüfter Plan, Schnittfolge), Verbindungen (Bohrmaße mit Quelle) und Einkauf. Kern: <see cref="Holz"/>, <see cref="Saege"/>, <see cref="Verbinden"/>.
/// Vorbilder nur nach Arbeitsweise: CutList Optimizer, SketchList 3D, OpenCutList. Abgrenzung: Statik (SPEC-03) und Fräsen (SPEC-14) bleiben eigene Studios.</summary>
public partial class MainWindow
{
    public const string HolzKey = "holzbau-programm";
    public const string HolzStudio = "STUDIO-WOODWORK-01";
    public static readonly string[] HbModes = ["Werkstück", "Zuschnitt", "Verbindungen", "Einkauf"];
    static readonly string[] HbFaserNamen = ["längs", "quer", "egal"];
    readonly Dictionary<string, int> _hbMode = [], _hbTafel = [];
    readonly Dictionary<string, string> _hbSel = [], _hbVerb = [];
    string _hbArt = "regal", _hbB = "800", _hbH = "1800", _hbT = "300", _hbD = "18", _hbN = "3", _hbMat = "Fichte Leimholz", _hbBlick = "schraeg";
    (string Schluessel, ZuschnittPlan Plan, List<string> Fehler)? _hbPlan;
    static readonly IBrush HbHolz = new ImmutableSolidColorBrush(Color.Parse("#CDAA7D")), HbRest = new ImmutableSolidColorBrush(Color.Parse("#4A4033")), HbAbfall = new ImmutableSolidColorBrush(Color.Parse("#26231F")), HbDunkel = new ImmutableSolidColorBrush(Color.Parse("#2A1E10"));

    private void InitHolzbau() => RegisterProgram(FachTabs, HbSpec(), "holz", "holzbau", "werkstatt", "möbel bauen", "regal bauen", "tisch bauen", "zuschnitt", "zuschnittplan", "stückliste", "plattenzuschnitt", "dübel", "tischler", "schreiner", "säge");

    // ---------------- Zustand ----------------

    public static HolzProjekt HbProjekt(ProgramDocument d) => Holz.Lesen(d.Data);
    public int HbModeOf(ProgramDocument d) => _hbMode.GetValueOrDefault(d.Id);
    public void HbSetMode(ProgramDocument d, int m) => _hbMode[d.Id] = Math.Clamp(m, 0, HbModes.Length - 1);
    HolzTeil? HbTeil(ProgramDocument d, HolzProjekt p) => p.Teile.FirstOrDefault(t => t.Id == _hbSel.GetValueOrDefault(d.Id)) ?? p.Teile.FirstOrDefault();
    HolzVerbindung? HbVerb(ProgramDocument d, HolzProjekt p) => p.Verbindungen.FirstOrDefault(t => t.Id == _hbVerb.GetValueOrDefault(d.Id)) ?? p.Verbindungen.FirstOrDefault();

    void HbAendern(ProgramDocument d, string label, Action<HolzProjekt> change)
    {
        var p = HbProjekt(d); change(p);
        if (Holz.Problem(p) is { } g) throw new ArgumentException(g);
        GeldSetzen(d, label, Holz.Json(p));
    }

    /// <summary>Zuschnittplan samt unabhängiger Kontrolle – nur neu gerechnet, wenn sich das Werkstück geändert hat.</summary>
    public (ZuschnittPlan Plan, List<string> Fehler) HbPlan(HolzProjekt p)
    {
        var s = Holz.Json(p).ToJsonString();
        if (_hbPlan is { } c && c.Schluessel == s) return (c.Plan, c.Fehler);
        var plan = Saege.Rechnen(p); var f = Saege.Pruefen(p, plan); _hbPlan = (s, plan, f);
        return (plan, f);
    }

    /// <summary>Für Ausgaben: ein leerer oder unvollständiger Plan wird nicht als fertig geschrieben.</summary>
    ZuschnittPlan HbPlanFertig(HolzProjekt p)
    {
        if (p.Teile.Count == 0) throw new InvalidOperationException("Die Stückliste ist leer. Füg zuerst ein Möbel oder ein Teil hinzu.");
        var (plan, f) = HbPlan(p);
        return f.Count == 0 ? plan : throw new InvalidOperationException("Der Zuschnittplan ist noch nicht vollständig: " + string.Join(" ", plan.Fehlend.Concat(f).Take(2)));
    }

    static double HbZahl(string s, string was) => Holz.Zahl((s ?? "").Replace("mm", "").Replace("€", ""), was);
    static int HbGanz(string s, string was) { var v = HbZahl(s, was); return v == Math.Floor(v) && Math.Abs(v) < 1e6 ? (int)v : throw new ArgumentException($"{was}: bitte eine ganze Zahl eintragen."); }
    static string HbText(string s, int max) { var t = new string([.. (s ?? "").Select(c => char.IsControl(c) ? ' ' : c)]).Trim(); return t.Length > max ? t[..max] : t; }

    // ---------------- Befehle ----------------

    public void HbMoebel(ProgramDocument d)
    {
        var g = ""; int n = 0;
        HbAendern(d, "Möbel hinzugefügt", p => { var vor = p.Teile.Count; g = Holz.Anfuegen(p, _hbArt, HbZahl(_hbB, "Breite"), HbZahl(_hbH, "Höhe"), HbZahl(_hbT, "Tiefe"), HbZahl(_hbD, "Plattendicke"), HbGanz(_hbN, "Böden"), HbText(_hbMat, 60)); n = p.Teile.Skip(vor).Sum(t => t.Anzahl); _hbSel[d.Id] = p.Teile[vor].Id; });
        _hbMode[d.Id] = 0; _progMsg[HolzKey] = $"„{g}“ hinzugefügt: {n} Stücke. Weiter mit „Zuschnitt berechnen“.";
    }

    public void HbTeilNeu(ProgramDocument d, bool kopie = false)
    {
        HbAendern(d, kopie ? "Teil kopiert" : "Teil hinzugefügt", p =>
        {
            HolzTeil t;
            if (kopie) { t = Holz.Lesen(d.Data).Teile.FirstOrDefault(x => x.Id == HbTeil(d, p)?.Id) ?? throw new InvalidOperationException("Wähl zuerst ein Teil."); t.Name = HbText(t.Name + " Kopie", 80); t.Lagen.Clear(); }
            else t = new() { Name = $"Teil {p.Teile.Count + 1}", Material = p.Teile.LastOrDefault()?.Material ?? "Fichte Leimholz", L = 400, B = 200, D = p.Teile.LastOrDefault(x => x.Art == "platte")?.D ?? 18 };
            t.Id = BizJson.NewId("t"); p.Teile.Add(t); Holz.LagerErgaenzen(p, [t]); _hbSel[d.Id] = t.Id;
        });
        _hbMode[d.Id] = 0;
    }

    public void HbTeilWeg(ProgramDocument d)
    {
        var name = "";
        HbAendern(d, "Teil gelöscht", p => { var t = HbTeil(d, p) ?? throw new InvalidOperationException("Es gibt kein Teil zum Löschen."); name = t.Name; p.Teile.Remove(t); p.Verbindungen.RemoveAll(v => v.TeilA == t.Id || v.TeilB == t.Id); });
        _progMsg[HolzKey] = $"„{name}“ gelöscht. Strg+Z holt es zurück.";
    }

    public void HbTeilFeld(ProgramDocument d, string feld, string wert) => HbAendern(d, "Teil geändert", p =>
    {
        var t = HbTeil(d, p) ?? throw new InvalidOperationException("Wähl zuerst ein Teil."); var mass = false;
        switch (feld)
        {
            case "name": t.Name = HbText(wert, 80); break;
            case "material": t.Material = HbText(wert, 60); break;
            case "anzahl": t.Anzahl = HbGanz(wert, "Anzahl"); if (t.Lagen.Count > t.Anzahl) t.Lagen = t.Lagen[..Math.Max(0, t.Anzahl)]; break;
            case "l": t.L = HbZahl(wert, "Länge"); mass = true; break;
            case "b": t.B = HbZahl(wert, "Breite"); mass = true; break;
            case "d": t.D = HbZahl(wert, "Dicke"); mass = true; break;
            case "faser": t.Faser = Holz.Fasern[Math.Max(0, Array.IndexOf(HbFaserNamen, wert))]; break;
            case "art": t.Art = wert == "Leiste" ? "leiste" : "platte"; break;
            case "kl1": t.KanteL1 = wert == "1"; break;
            case "kl2": t.KanteL2 = wert == "1"; break;
            case "kb1": t.KanteB1 = wert == "1"; break;
            case "kb2": t.KanteB2 = wert == "1"; break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
        if (Holz.Problem(t) is { } g) throw new ArgumentException(g);
        Holz.LagerErgaenzen(p, [t]);
        if (mass && t.Lagen.Count > 0) _progMsg[HolzKey] = "Maß geändert. Die Nachbarteile passen sich nicht an, prüf die 3D-Ansicht.";
    });

    public void HbZuschnitt(ProgramDocument d)
    {
        var p = HbProjekt(d); if (p.Teile.Count == 0) throw new InvalidOperationException("Die Stückliste ist leer. Füg zuerst ein Möbel oder ein Teil hinzu.");
        var (plan, f) = HbPlan(p); _hbMode[d.Id] = 1; _hbTafel[d.Id] = 0;
        _progMsg[HolzKey] = f.Count == 0 ? $"Plan geprüft: {HbTafeln(plan.Tafeln.Count)}, {plan.Nutzung:P0} genutzt." : "Der Plan ist unvollständig: " + string.Join(" ", plan.Fehlend.Concat(f).Take(2));
    }
    static string HbTafeln(int n) => n == 1 ? "1 Platte oder Leiste" : $"{n} Platten und Leisten";

    public void HbLagerNeu(ProgramDocument d, bool leiste)
    {
        HbAendern(d, leiste ? "Leiste hinzugefügt" : "Platte hinzugefügt", p =>
        {
            var t = p.Teile.FirstOrDefault(x => x.Art == (leiste ? "leiste" : "platte")); var m = t?.Material ?? "Fichte Leimholz";
            p.Lager.Add(new() { Id = BizJson.NewId("l"), Name = leiste ? "Neue Leiste" : "Neue Platte", Art = leiste ? "leiste" : "platte", Material = m, L = 2000, B = leiste ? t?.B ?? 60 : 600, D = t?.D ?? (leiste ? 60 : 18), Anzahl = 1 });
        });
        _hbMode[d.Id] = 1;
    }

    public void HbLagerFeld(ProgramDocument d, string id, string feld, string wert) => HbAendern(d, "Lager geändert", p =>
    {
        var l = p.Lager.First(x => x.Id == id);
        switch (feld)
        {
            case "name": l.Name = HbText(wert, 80); break;
            case "material": l.Material = HbText(wert, 60); break;
            case "l": l.L = HbZahl(wert, "Länge"); break;
            case "b": l.B = HbZahl(wert, "Breite"); break;
            case "d": l.D = HbZahl(wert, "Dicke"); break;
            case "anzahl": l.Anzahl = HbGanz(wert, "Anzahl"); break;
            case "preis": l.Preis = GeldBetrag(wert.Replace("€", ""), "Preis"); break;
            case "weg": p.Lager.Remove(l); break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });

    public void HbReste(ProgramDocument d)
    {
        var n = 0; HbAendern(d, "Reste ins Lager", p => n = Saege.ResteInsLager(p, HbPlanFertig(p)));
        _hbMode[d.Id] = 1; _progMsg[HolzKey] = n == 0 ? "Keine brauchbaren Reste. Verbrauchte Vorräte sind abgezogen." : $"{(n == 1 ? "1 Rest liegt" : n + " Reste liegen")} jetzt im Lager. Der nächste Plan nimmt sie zuerst.";
    }

    public void HbVerbNeu(ProgramDocument d)
    {
        HbAendern(d, "Verbindung hinzugefügt", p =>
        {
            if (p.Teile.Count < 2) throw new InvalidOperationException("Für eine Verbindung brauchst du zwei Teile.");
            var v = new HolzVerbindung { Id = BizJson.NewId("v"), Name = $"Verbindung {p.Verbindungen.Count + 1}", TeilA = p.Teile[0].Id, TeilB = p.Teile[1].Id }; p.Verbindungen.Add(v); _hbVerb[d.Id] = v.Id;
        });
        _hbMode[d.Id] = 2;
    }

    public void HbVerbFeld(ProgramDocument d, string feld, string wert) => HbAendern(d, "Verbindung geändert", p =>
    {
        var v = HbVerb(d, p) ?? throw new InvalidOperationException("Wähl zuerst eine Verbindung.");
        switch (feld)
        {
            case "name": v.Name = HbText(wert, 80); break;
            case "art": v.Art = wert == "Schrauben" ? "schraube" : "duebel"; v.D = v.Laenge = v.Kern = 0; break;
            case "a": v.TeilA = wert; break;
            case "b": v.TeilB = wert; break;
            case "kante": v.Laengs = wert == "1"; break;
            case "stoesse": v.Stoesse = HbGanz(wert, "Anzahl Stöße"); break;
            case "d": v.D = HbZahl(wert, "Durchmesser"); break;
            case "laenge": v.Laenge = HbZahl(wert, "Länge"); break;
            case "kern": v.Kern = HbZahl(wert, "Kerndurchmesser"); break;
            case "hart": v.Hartholz = wert == "1"; break;
            case "rand": v.Rand = HbZahl(wert, "Randabstand"); break;
            case "abstand": v.Abstand = HbZahl(wert, "Lochabstand"); break;
            case "weg": p.Verbindungen.Remove(v); return;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
        Verbinden.Rechnen(p, v);
    });

    public void HbBeschlagNeu(ProgramDocument d) { HbAendern(d, "Beschlag hinzugefügt", p => p.Beschlaege.Add(new() { Id = BizJson.NewId("b"), Name = $"Beschlag {p.Beschlaege.Count + 1}" })); _hbMode[d.Id] = 3; }

    public void HbBeschlagFeld(ProgramDocument d, string id, string feld, string wert) => HbAendern(d, "Beschlag geändert", p =>
    {
        var b = p.Beschlaege.First(x => x.Id == id);
        switch (feld) { case "name": b.Name = HbText(wert, 80); break; case "anzahl": b.Anzahl = HbGanz(wert, "Anzahl"); break; case "preis": b.Preis = GeldBetrag(wert.Replace("€", ""), "Preis"); break; case "weg": p.Beschlaege.Remove(b); break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });

    public void HbEinstellung(ProgramDocument d, string feld, string wert) => HbAendern(d, "Einstellung geändert", p =>
    {
        switch (feld)
        {
            case "name": p.Name = HbText(wert, 80); break;
            case "notiz": p.Notiz = wert.Length > 2000 ? wert[..2000] : wert; break;
            case "blatt": p.Saegeblatt = HbZahl(wert, "Sägeblatt"); break;
            case "saum": p.Besaeumen = HbZahl(wert, "Besäumschnitt"); break;
            case "kante": p.KantenDicke = HbZahl(wert, "Kantendicke"); break;
            case "rest": p.RestMin = HbZahl(wert, "Brauchbarer Rest"); break;
            case "kpreis": p.KantenPreis = GeldBetrag(wert.Replace("€", ""), "Preis"); break;
            case "dpreis": p.DuebelPreis = GeldBetrag(wert.Replace("€", ""), "Preis"); break;
            case "spreis": p.SchraubenPreis = GeldBetrag(wert.Replace("€", ""), "Preis"); break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });

    public void HbImport(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(HolzKey, "Stückliste einlesen")) return;
        var neu = Holz.CsvLesen(GtTextDatei(datei, [".csv", ".txt"], 2_000_000));
        HbAendern(d, "Stückliste eingelesen", p => { p.Teile.AddRange(neu); Holz.LagerErgaenzen(p, neu); _hbSel[d.Id] = neu[0].Id; });
        _hbMode[d.Id] = 0; _progMsg[HolzKey] = $"Stückliste eingelesen: {(neu.Count == 1 ? "1 Teil" : neu.Count + " Teile")}, {neu.Sum(t => t.Anzahl)} Stück.";
    }

    async Task HbImportWaehlen(ProgramDocument d)
    {
        if (NurPersonSperre(HolzKey, "Stückliste einlesen")) return;
        if (await PickMediaFile("hb-import", "Stückliste (CSV)", ["*.csv", "*.txt"]) is { } f) ProgramRun(HolzKey, () => HbImport(d, f));
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction HbKiMoebel => new(new AssistAction("moebel.anlegen", "Ein Möbel als neue Gruppe hinzufügen: art regal, tisch oder kasten, Außenmaße in mm",
        ["möbel", "regal", "tisch", "kasten", "kiste", "schrank", "bauen", "holz", "brett", "anlegen"],
        [new AssistParam("art", "regal, tisch oder kasten"), new AssistParam("breite", "Breite in mm"), new AssistParam("hoehe", "Höhe in mm"), new AssistParam("tiefe", "Tiefe in mm"),
         new AssistParam("dicke", "Plattendicke in mm (ohne Angabe 18)", Required: false), new AssistParam("boeden", "Zahl der Böden zwischen oben und unten, nur beim Regal (ohne Angabe 3)", Required: false), new AssistParam("material", "Material, z. B. Fichte Leimholz", Required: false)]),
        (d, a) =>
        {
            string V(string k, string sonst) => a.GetValueOrDefault(k) is { } s && s.Trim().Length > 0 ? s.Trim() : sonst;
            var art = V("art", "").ToLowerInvariant() switch { "kiste" or "box" => "kasten", var s => s }; var g = "";
            HbAendern(d, "Möbel hinzugefügt (KI)", p => g = Holz.Anfuegen(p, art, HbZahl(V("breite", ""), "Breite"), HbZahl(V("hoehe", ""), "Höhe"), HbZahl(V("tiefe", ""), "Tiefe"), HbZahl(V("dicke", "18"), "Plattendicke"), art == "regal" ? HbGanz(V("boeden", "3"), "Böden") : 0, HbText(V("material", "Fichte Leimholz"), 60)));
            _progMsg[HolzKey] = $"KI: „{g}“ hinzugefügt.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt das Möbel dazu. Vorhandene Teile bleiben, wie sie sind. Ein Rückgängig-Schritt nimmt es zurück." };

    /// <summary>Nach jeder KI-Änderung: Vorhandenes bleibt unverändert, Neues kommt nur hinten dazu.</summary>
    public static string? HbKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Holz.Lesen(vorher); var b = Holz.Lesen(nachher);
        b.Teile = [.. b.Teile.Take(a.Teile.Count)]; b.Lager = [.. b.Lager.Take(a.Lager.Count)]; b.Verbindungen = [.. b.Verbindungen.Take(a.Verbindungen.Count)];
        return Holz.Json(a).ToJsonString() == Holz.Json(b).ToJsonString() ? null : "Die KI darf nur ein Möbel hinzufügen. Vorhandene Teile, Lager, Preise und Einstellungen änderst du selbst.";
    }

    static JsonObject HbKiView(JsonObject data) { var c = data.DeepClone().AsObject(); c.Remove("notiz"); return c; }

    ProgramSpec HbSpec() => new(HolzKey, HolzStudio, "Werkstatt & Holzbau")
    {
        Sentence = "Möbel aus Teilen planen, in 3D ansehen, Platten und Leisten sparsam zuschneiden, Bohrmaße und Einkaufsliste bekommen.",
        Folder = "Holzbau", FillHeight = true,
        GroupLevels = new() { ["Werkstück"] = 0, ["Zuschnitt"] = 0, ["Verbinden"] = 0, ["Ansicht"] = 0 },
        Templates =
        [
            new("leer", "Leeres Werkstück", "Eigene Teile oder CSV", Holz.Neu),
            new("regal", "Regal", "80 × 180 × 30 cm, drei Böden", () => Holz.Vorlage("regal")),
            new("tisch", "Tisch", "140 × 80 cm, vier Beine", () => Holz.Vorlage("tisch")),
            new("kasten", "Kasten", "60 × 40 × 35 cm, oben offen", () => Holz.Vorlage("kasten")),
        ],
        Ribbon =
        [
            ("Werkstück", [
                new ProgramCmd("hb-moebel", "Möbel hinzufügen", HbMoebel, Primary: true, Tip: "Regal, Tisch oder Kasten mit den Maßen links") { NoKi = true },
                new ProgramCmd("hb-teil", "Teil hinzufügen", d => HbTeilNeu(d), Tip: "Einzelnes Brett oder Leiste") { NoKi = true },
                new ProgramCmd("hb-kopie", "Teil kopieren", d => HbTeilNeu(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("hb-del", "Teil löschen", HbTeilWeg, Level: 1) { NoKi = true },
                new ProgramCmd("hb-import", "Stückliste einlesen …", d => _ = HbImportWaehlen(d), Tip: "CSV mit Name, Länge, Breite, Dicke", Level: 1) { NurPerson = true },
            ]),
            ("Zuschnitt", [
                new ProgramCmd("hb-zuschnitt", "Zuschnitt berechnen", HbZuschnitt, Tip: "Plan mit Sägeblatt, Besäumschnitt und Maserung (F5)") { NoKi = true },
                new ProgramCmd("hb-platte", "Platte ins Lager", d => HbLagerNeu(d, false), Level: 1) { NoKi = true },
                new ProgramCmd("hb-leiste", "Leiste ins Lager", d => HbLagerNeu(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("hb-reste", "Reste ins Lager", HbReste, Tip: "Nach dem Sägen: brauchbare Reste merken, Verbrauchtes abziehen", Level: 1) { NoKi = true },
            ]),
            ("Verbinden", [
                new ProgramCmd("hb-verb", "Verbindung hinzufügen", HbVerbNeu, Tip: "Dübel oder Schrauben mit Bohrmaßen", Level: 1) { NoKi = true },
                new ProgramCmd("hb-beschlag", "Beschlag hinzufügen", HbBeschlagNeu, Tip: "Scharniere, Griffe, Füße", Level: 1) { NoKi = true },
            ]),
            ("Ansicht", [
                new ProgramCmd("hb-v-teile", "Werkstück", d => HbSetMode(d, 0)) { NoKi = true },
                new ProgramCmd("hb-v-zuschnitt", "Zuschnitt", d => HbSetMode(d, 1)) { NoKi = true },
                new ProgramCmd("hb-v-verb", "Verbindungen", d => HbSetMode(d, 2)) { NoKi = true },
                new ProgramCmd("hb-v-einkauf", "Einkauf", d => HbSetMode(d, 3)) { NoKi = true },
            ]),
        ],
        MainStep = d => HbProjekt(d).Teile.Count == 0 ? "hb-moebel" : HbModeOf(d) == 0 ? "hb-zuschnitt" : HbModeOf(d) == 3 ? "hb-v-teile" : "hb-v-einkauf",
        PrimaryExport = "pdf",
        Exports =
        [
            new("pdf", "Werkstattplan (PDF)", ".pdf", (d, f) => { var p = HbProjekt(d); var plan = HbPlanFertig(p); return RzAtomic(f, t => File.WriteAllBytes(t, Holz.Pdf(p, plan))); }),
            new("csv", "Stückliste (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Holz.Csv(HbProjekt(d)), new System.Text.UTF8Encoding(true)))),
            new("einkauf", "Einkaufsliste (CSV)", ".csv", (d, f) => { var p = HbProjekt(d); var plan = HbPlanFertig(p); return RzAtomic(f, t => File.WriteAllText(t, Holz.EinkaufCsv(p, plan), new System.Text.UTF8Encoding(true))); }),
            new("dxf", "Zuschnitt (DXF)", ".dxf", (d, f) => { var p = HbProjekt(d); var plan = HbPlanFertig(p); return RzAtomic(f, t => File.WriteAllText(t, Holz.Dxf(p, plan), new System.Text.UTF8Encoding(false))); }),
        ],
        SimpleExports = 2,
        SimplePrefer = ["hb-moebel", "hb-teil", "hb-zuschnitt", "hb-v-einkauf"],
        KiActions = [HbKiMoebel], KiCheck = HbKiCheck, KiView = HbKiView,
        KiLocked = ["name", "teile", "lager", "verbindungen", "beschlaege", "saegeblatt", "besaeumen", "kantenDicke", "kantenPreis", "duebelPreis", "schraubenPreis", "restMin", "notiz"],
        KiHint = "Mit „moebel.anlegen“ fügst du GENAU EIN Möbel hinzu: art (regal, tisch, kasten), breite, hoehe, tiefe in Millimetern (80 cm = 800), dazu optional dicke, boeden (nur Regal) und material. "
               + "Teile, Zuschnitt und Bohrmaße rechnet Trendo. Nenn keine Preise und keine Tragkraft. „moebel.anlegen“ ist der einzige Schritt.",
        Menus = d => [new("Werkstück", [new("hb-key-plan", "Zuschnitt berechnen", () => ProgramRun(HolzKey, () => HbZuschnitt(d)), "F5"), new("hb-key-teil", "Teil hinzufügen", () => ProgramRun(HolzKey, () => HbTeilNeu(d)), "Strg+Umschalt+N")])],
        FirstStep = new("Möbel hinzufügen", "Stell links Art und Maße ein. Trendo legt alle Teile mit Kanten und Verbindungen an.", HbMoebel, d => HbProjekt(d).Teile.Count == 0) { Befehl = "hb-moebel" },
        Workspace = HbWorkspace, DataCheck = d => HbProjekt(d), Properties = HbProperties,
        Status = d =>
        {
            var p = HbProjekt(d); if (p.Teile.Count == 0) return "Noch keine Teile"; var (plan, f) = HbPlan(p); var n = p.Teile.Sum(t => t.Anzahl);
            return $"{(n == 1 ? "1 Stück" : n + " Stücke")} · {HbTafeln(plan.Tafeln.Count)} · {plan.Nutzung:P0} genutzt · " + (f.Count == 0 ? "Plan geprüft" : "Plan unvollständig");
        },
        Help = "Alle Maße in Millimetern. Die Stückliste nennt Fertigmaße; hat ein Teil Kantenumleimer, zieht Trendo dessen Dicke vom Zuschnittmaß ab. Die Maserung läuft bei Platten in Längsrichtung: „längs“ und „quer“ legen das Teil fest, „egal“ darf gedreht werden. "
             + "Der Zuschnittplan nutzt nur durchgehende Schnitte und wird nach dem Rechnen unabhängig geprüft. Anzahl 0 im Lager heißt: beliebig viele kaufen. „Reste ins Lager“ drückst du erst nach dem Sägen. "
             + "Bohrmaße nennen ihre Quelle. Preise trägst du selbst ein. " + Holz.Hinweis,
    };

    // ---------------- Arbeitsfläche ----------------

    Control HbWorkspace(ProgramDocument d)
    {
        var p = HbProjekt(d); var mode = HbModeOf(d);
        var kopf = GtAnsichten(HolzKey, "hb", HbModes, mode, i => HbSetMode(d, i));
        var grid = WorkSurface.Mark(GtRahmen("hb-work", HolzKey, "hb", kopf, mode switch { 1 => HbZuschnittView(d, p), 2 => HbVerbView(d, p), 3 => HbEinkaufView(d, p), _ => HbTeileView(d, p) }), "3D-Möbel mit Stückliste, Zuschnittplan und Bohrmaßen (wie CutList Optimizer)");
        BueroFileDrop(grid, HolzKey, BueroExt(".csv", ".txt"), "eine Stückliste (CSV)", (doc, files) => ProgramRun(HolzKey, () => HbImport(doc, files[0])));
        return grid;
    }

    // T-0830d: Zu Maß und Material eines Teils legt das Programm die passende Platte im Lager an. Vom Stand vor der Eingabe aus, sonst bliebe nach dem Autosichern auch eine Platte für die halbe Zahl liegen.
    Control HbF(string name, string label, string wert, Action<string> commit, double breite = 90) => GeldBeschriftet(label, GeldFeld(HolzKey, name, wert, label, v => { OffeneEingaben.VonVorn(); commit(v); }, breite));

    static Control HbWahl(string name, string label, IReadOnlyList<string> namen, int aktiv, Action<int> setzen, double breite = 130, string? platzhalter = null)
    {
        var c = new ComboBox { Name = name, ItemsSource = namen, SelectedIndex = aktiv, MinWidth = breite, PlaceholderText = platzhalter, PlaceholderForeground = Text };
        AutomationProperties.SetName(c, label);
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0 && c.SelectedIndex != aktiv) { aktiv = c.SelectedIndex; setzen(aktiv); } };
        return GeldBeschriftet(label, c);
    }

    Control HbHaken(string name, string label, bool an, Action<bool> setzen)
    {
        var c = new CheckBox { Name = name, Content = label, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, label);
        c.IsCheckedChanged += (_, _) => ProgramRun(HolzKey, () => setzen(c.IsChecked == true));
        return c;
    }

    Control HbTeileView(ProgramDocument d, HolzProjekt p)
    {
        var sel = HbTeil(d, p);
        var left = new StackPanel { Name = "hb-liste", Spacing = 2 };
        left.Children.Add(H("Neues Möbel", Schrift.Zwischentitel));
        Control Ein(string n, string l, string w, Action<string> s, double b = 82) { var t = new TextBox { Name = n, Text = w, Width = b, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(t, l); t.TextChanged += (_, _) => s(t.Text ?? ""); return GeldBeschriftet(l, t); }
        left.Children.Add(new WrapPanel { Children = {
            HbWahl("hb-n-art", "Art", [.. Holz.Moebel.Select(x => x.Name)], Array.FindIndex(Holz.Moebel, x => x.Id == _hbArt), i =>
            {
                _hbArt = Holz.Moebel[i].Id; (_hbB, _hbH, _hbT, _hbD) = _hbArt switch { "tisch" => ("1400", "750", "800", "27"), "kasten" => ("600", "350", "400", "18"), _ => ("800", "1800", "300", "18") }; Show(HolzKey);
            }, 110), Ein("hb-n-mat", "Material", _hbMat, v => _hbMat = v, 160),
            Ein("hb-n-b", "Breite mm", _hbB, v => _hbB = v), Ein("hb-n-h", "Höhe mm", _hbH, v => _hbH = v), Ein("hb-n-t", "Tiefe mm", _hbT, v => _hbT = v), Ein("hb-n-d", "Dicke mm", _hbD, v => _hbD = v) } });
        if (_hbArt == "regal") left.Children.Add(Ein("hb-n-n", "Böden zwischen oben und unten", _hbN, v => _hbN = v));
        left.Children.Add(new WrapPanel { Margin = new Thickness(0, 0, 0, Raster.A8), Children = { GeldKnopf("hb-n-add", "Möbel hinzufügen", () => ProgramRun(HolzKey, () => HbMoebel(d))) } });
        left.Children.Add(H($"Stückliste ({p.Teile.Sum(t => t.Anzahl)})", Schrift.Zwischentitel));
        if (p.Teile.Count == 0) left.Children.Add(P("Noch leer.", Muted));
        for (var i = 0; i < p.Teile.Count; i++)
        {
            var t = p.Teile[i]; var id = t.Id;
            if (t.Gruppe.Length > 0 && (i == 0 || p.Teile[i - 1].Gruppe != t.Gruppe)) left.Children.Add(new TextBlock { Text = t.Gruppe, Foreground = Muted, FontSize = Schrift.Hilfe, Margin = new Thickness(0, 4, 0, 0) });
            var unter = $"{Holz.Mm(t.L)} × {Holz.Mm(t.B)} × {Holz.Mm(t.D)} mm · Kante {Holz.KantenText(t)}";
            var row = GtListenZeile("hb-item-" + i, $"{t.Anzahl}× {t.Name}", unter, t.Id == sel?.Id, false, $"{t.Anzahl} mal {t.Name}, {unter}, Maserung {Holz.FaserName(t.Faser)}", () => { _hbSel[d.Id] = id; Show(HolzKey); });
            row.ContextMenu = BueroMenu(HolzKey, "hb-item-menu-" + i, () => _hbSel[d.Id] = id, ("hb-m-kopie", "Kopieren", () => HbTeilNeu(d, true), true), ("hb-m-del", "Löschen", () => HbTeilWeg(d), true));
            left.Children.Add(row);
        }
        var right = new StackPanel { Name = "hb-detail", Spacing = Raster.A8 };
        if (p.Teile.Count == 0) { right.Children.Add(P("Links Art und Maße wählen, dann „Möbel hinzufügen“.", Muted)); return GtZweiSpalten("hb", left, right, 340); }
        var blick = new WrapPanel();
        var view = new MeshView { Name = "hb-3d", Model = Holz.Netz(p, sel?.Id), Height = 300 }; view.SetView(_hbBlick);
        foreach (var (n, l) in new[] { ("schraeg", "Schräg"), ("vorne", "Vorne"), ("seite", "Seite"), ("oben", "Oben") }) blick.Children.Add(GeldKnopf("hb-blick-" + n, l, () => { _hbBlick = n; Show(HolzKey); }, "3D-Ansicht: " + l));
        AutomationProperties.SetName(view, "3D-Ansicht des Werkstücks, gewähltes Teil in Gold");
        right.Children.Add(blick); right.Children.Add(new Border { ClipToBounds = true, CornerRadius = new CornerRadius(Raster.EckeKlein), Child = view });
        if (sel is not null) right.Children.Add(HbTeilDetail(d, p, sel));
        right.Children.Add(H("Maße", Schrift.Zwischentitel)); right.Children.Add(HbMasse(p));
        return GtZweiSpalten("hb", left, right, 340);
    }

    Control HbTeilDetail(ProgramDocument d, HolzProjekt p, HolzTeil t)
    {
        var sp = new StackPanel { Spacing = 2 }; void F(string f, string w) => HbTeilFeld(d, f, w);
        sp.Children.Add(H(t.Name, Schrift.Zwischentitel));
        sp.Children.Add(new WrapPanel { Children = {
            HbF("hb-f-name", "Name", t.Name, v => F("name", v), 180), HbF("hb-f-anzahl", "Anzahl", t.Anzahl.ToString(), v => F("anzahl", v), 60),
            HbF("hb-f-l", "Länge mm", Holz.Mm(t.L), v => F("l", v)), HbF("hb-f-b", "Breite mm", Holz.Mm(t.B), v => F("b", v)), HbF("hb-f-d", "Dicke mm", Holz.Mm(t.D), v => F("d", v)),
            HbF("hb-f-material", "Material", t.Material, v => F("material", v), 180),
            HbWahl("hb-f-art", "Art", ["Platte", "Leiste"], t.Art == "leiste" ? 1 : 0, i => ProgramRun(HolzKey, () => F("art", i == 1 ? "Leiste" : "Platte")), 100),
            HbWahl("hb-f-faser", "Maserung", HbFaserNamen, Array.IndexOf(Holz.Fasern, t.Faser), i => ProgramRun(HolzKey, () => F("faser", HbFaserNamen[i])), 100) } });
        if (t.Art == "platte")
        {
            sp.Children.Add(new WrapPanel { Children = { HbHaken("hb-f-kl1", "Kante lang 1", t.KanteL1, v => F("kl1", v ? "1" : "0")), HbHaken("hb-f-kl2", "Kante lang 2", t.KanteL2, v => F("kl2", v ? "1" : "0")), HbHaken("hb-f-kb1", "Kante kurz 1", t.KanteB1, v => F("kb1", v ? "1" : "0")), HbHaken("hb-f-kb2", "Kante kurz 2", t.KanteB2, v => F("kb2", v ? "1" : "0")) } });
            var z = Holz.Zuschnitt(p, t); sp.Children.Add(new TextBlock { Name = "hb-zuschnittmass", Text = $"Zuschnittmaß: {Holz.Mm(z.L)} × {Holz.Mm(z.B)} mm", Foreground = Muted, FontSize = Schrift.Text });
        }
        return sp;
    }

    /// <summary>Maßzeichnung: Ansicht von vorn und von der Seite im selben Maßstab, mit Außenmaßen. Teile ohne feste Lage fehlen hier.</summary>
    static Control HbMasse(HolzProjekt p)
    {
        var a = Holz.Aufbau(p).Where(x => !x.Frei).ToList(); var (b, t, h) = Holz.Aussen(p);
        if (a.Count == 0) return P("Einzelne Teile haben keine feste Lage im Möbel. Ihre Maße stehen in der Stückliste.", Muted);
        const double W = 600, Hoehe = 250, L = 12, T = 24; var k = Math.Min((W - 160) / (b + t), Hoehe / h); var x0 = a.Min(q => q.X); var y0 = a.Min(q => q.Y); var z0 = a.Min(q => q.Z); var sx = L + b * k + 90;
        var c = new Canvas { Name = "hb-masse", Width = W, Height = h * k + T + 30 };
        void R(double x, double z, double w, double hh) { var r = new Rectangle { Width = Math.Max(1, w * k), Height = Math.Max(1, hh * k), Stroke = Text, StrokeThickness = 1, Fill = HbAbfall }; Canvas.SetLeft(r, x); Canvas.SetTop(r, T + (h - z - hh) * k); c.Children.Add(r); }
        foreach (var q in a.OrderByDescending(q => q.Y)) R(L + (q.X - x0) * k, q.Z - z0, q.Dx, q.Dz);
        foreach (var q in a.OrderByDescending(q => q.X)) R(sx + (q.Y - y0) * k, q.Z - z0, q.Dy, q.Dz);
        void Z(string s, double x, double y) { var tb = new TextBlock { Text = s, Foreground = Accent, FontSize = Schrift.Hilfe }; Canvas.SetLeft(tb, x); Canvas.SetTop(tb, y); c.Children.Add(tb); }
        Z("Vorn", L, 2); Z("Seite", sx, 2); Z($"{Holz.Mm(b)} mm breit", L, T + h * k + 6); Z($"{Holz.Mm(t)} mm tief", sx, T + h * k + 6); Z($"{Holz.Mm(h)} mm", L + b * k + 8, T + h * k / 2 - 8); Z("hoch", L + b * k + 8, T + h * k / 2 + 8);
        AutomationProperties.SetName(c, $"Maßzeichnung: {Holz.Mm(b)} breit, {Holz.Mm(t)} tief, {Holz.Mm(h)} hoch, Angaben in Millimetern");
        return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
    }

    Control HbZuschnittView(ProgramDocument d, HolzProjekt p)
    {
        var (plan, fehler) = HbPlan(p);
        var left = new StackPanel { Name = "hb-lager", Spacing = 4 };
        left.Children.Add(H("Säge", Schrift.Zwischentitel));
        left.Children.Add(new WrapPanel { Children = { HbF("hb-e-blatt", "Sägeblatt mm", Holz.Mm(p.Saegeblatt), v => HbEinstellung(d, "blatt", v)), HbF("hb-e-saum", "Besäumschnitt mm", Holz.Mm(p.Besaeumen), v => HbEinstellung(d, "saum", v), 110),
            HbF("hb-e-kante", "Kantendicke mm", Holz.Mm(p.KantenDicke), v => HbEinstellung(d, "kante", v), 100), HbF("hb-e-rest", "Rest brauchbar ab mm", Holz.Mm(p.RestMin), v => HbEinstellung(d, "rest", v), 130) } });
        left.Children.Add(H($"Lager ({p.Lager.Count})", Schrift.Zwischentitel));
        left.Children.Add(P("Anzahl 0 heißt: beliebig viele kaufen.", Muted));
        for (var i = 0; i < p.Lager.Count; i++)
        {
            var l = p.Lager[i]; var id = l.Id; void F(string f, string w) => HbLagerFeld(d, id, f, w);
            left.Children.Add(new Border { BorderBrush = GeldLinie, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 6, 0, 0), Child = new WrapPanel { Children = {
                HbF($"hb-l-{i}-name", l.Rest ? "Reststück" : l.Art == "leiste" ? "Leiste" : "Platte", l.Name, v => F("name", v), 260), HbF($"hb-l-{i}-mat", "Material", l.Material, v => F("material", v), 260),
                HbF($"hb-l-{i}-l", "Länge mm", Holz.Mm(l.L), v => F("l", v), 76), HbF($"hb-l-{i}-b", "Breite mm", Holz.Mm(l.B), v => F("b", v), 76), HbF($"hb-l-{i}-d", "Dicke mm", Holz.Mm(l.D), v => F("d", v), 76),
                HbF($"hb-l-{i}-n", "Anzahl", l.Anzahl.ToString(), v => F("anzahl", v), 60), HbF($"hb-l-{i}-p", "Preis je Stück €", BizJson.Num(l.Preis), v => F("preis", v), 100), GeldKnopf($"hb-l-{i}-weg", "Entfernen", () => ProgramRun(HolzKey, () => F("weg", ""))).Also(b => { b.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(b, $"„{l.Name}“ entfernen"); }) } } });
        }
        var right = new StackPanel { Name = "hb-plan-ansicht", Spacing = Raster.A8 };
        if (p.Teile.Count == 0) { right.Children.Add(P("Noch keine Teile in der Stückliste.", Muted)); return GtZweiSpalten("hb", left, right, 340); }
        right.Children.Add(GtZeile("hb-geprueft", fehler.Count == 0 ? "Geprüft: kein Teil überlappt, alle Teile sind dabei, jeder Schnitt geht durch." : "Der Plan ist unvollständig.", fehler.Count == 0));
        foreach (var f in plan.Fehlend.Concat(plan.Fehlend.Count > 0 ? [] : fehler).Take(6)) right.Children.Add(P(f, K4Warn));
        right.Children.Add(new WrapPanel { Children = { GeldKennzahl("hb-k-tafeln", "Platten und Leisten", plan.Tafeln.Count.ToString()), GeldKennzahl("hb-k-nutzung", "Genutzt", plan.Nutzung.ToString("P0")), GeldKennzahl("hb-k-kante", "Kante", Holz.Mm(Holz.KantenMeter(p)) + " m") } });
        if (plan.Tafeln.Count == 0) return GtZweiSpalten("hb", left, right, 340);
        var ix = Math.Clamp(_hbTafel.GetValueOrDefault(d.Id), 0, plan.Tafeln.Count - 1); var wahl = new WrapPanel();
        for (var i = 0; i < plan.Tafeln.Count; i++) { var ii = i; wahl.Children.Add(GeldKnopf("hb-tafel-" + i, $"{i + 1}", () => { _hbTafel[d.Id] = ii; Show(HolzKey); }, $"Nr. {i + 1}: {plan.Tafeln[i].Lager.Name}").Also(b => { b.Margin = new Thickness(0, 0, 4, 4); if (ii == ix) { b.BorderBrush = Accent; b.Background = GeldWahl; } AutomationProperties.SetName(b, $"Plan {ii + 1} zeigen"); })); }
        right.Children.Add(wahl);
        var t = plan.Tafeln[ix]; right.Children.Add(H($"{ix + 1}. {t.Lager.Name}: {Holz.Mm(t.Lager.L)} × {Holz.Mm(t.Lager.B)} mm, {t.Nutzung:P0} genutzt", Schrift.Text));
        right.Children.Add(HbTafelBild(p, t));
        right.Children.Add(P("Hell: Teile. Braun: brauchbarer Rest. Dunkel: Verschnitt. Goldene Linien: Schnitte. " + (t.Lager.Art == "platte" ? "Die Maserung läuft waagerecht." : ""), Muted));
        right.Children.Add(H("Schnittfolge", Schrift.Zwischentitel));
        right.Children.Add(P("Maße ab der Ecke links unten der ganzen Platte. Jeder Schnitt geht durch das Stück, das gerade auf der Säge liegt.", Muted));
        var folge = new StackPanel { Name = "hb-schnitte", Spacing = 1 };
        foreach (var s in Saege.Schnitte(p, t) ?? []) folge.Children.Add(new TextBlock { Text = $"{s.Nr}. {(s.Senkrecht ? "Quer" : "Längs")} bei {Holz.Mm(s.Pos)} mm, {Holz.Mm(s.Laenge)} mm lang", Foreground = Text, FontSize = Schrift.Text });
        right.Children.Add(folge);
        return GtZweiSpalten("hb", left, right, 340);
    }

    static Control HbTafelBild(HolzProjekt p, PlanTafel t)
    {
        const double W = 860; var k = W / t.Lager.L; var ky = t.Lager.Art == "leiste" ? Math.Max(k, 46 / t.Lager.B) : k; // Leisten sind sonst nur ein Strich
        var c = new Canvas { Name = "hb-tafel", Width = W, Height = t.Lager.B * ky, Background = HbAbfall, ClipToBounds = true };
        foreach (var r in t.Reste.Where(r => r.Brauchbar)) { var q = new Rectangle { Width = r.W * k, Height = r.H * ky, Fill = HbRest }; Canvas.SetLeft(q, r.X * k); Canvas.SetTop(q, (t.Lager.B - r.Y - r.H) * ky); c.Children.Add(q); }
        foreach (var s in t.Stuecke)
        {
            double w = s.W * k, h = s.H * ky; var mass = $"{Holz.Mm(s.W)} × {Holz.Mm(s.H)}";
            var tb = new TextBlock { Text = h >= 34 ? s.Name + "\n" + mass : s.Name + " " + mass, Foreground = HbDunkel, FontSize = Schrift.Hilfe, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var b = new Border { Width = Math.Max(1, w), Height = Math.Max(1, h), Background = HbHolz, BorderBrush = HbDunkel, BorderThickness = new Thickness(1), Child = new Viewbox { Child = tb, StretchDirection = StretchDirection.DownOnly, Margin = new Thickness(2) } };
            ToolTip.SetTip(b, $"{s.Name}: {mass} mm" + (s.Gedreht ? ", gedreht" : "")); Canvas.SetLeft(b, s.X * k); Canvas.SetTop(b, (t.Lager.B - s.Y - s.H) * ky); c.Children.Add(b);
        }
        foreach (var s in Saege.Schnitte(p, t) ?? [])
        {
            Point P(double x, double y) => new(x * k, (t.Lager.B - y) * ky);
            c.Children.Add(new Line { StartPoint = s.Senkrecht ? P(s.Pos, s.Von) : P(s.Von, s.Pos), EndPoint = s.Senkrecht ? P(s.Pos, s.Bis) : P(s.Bis, s.Pos), Stroke = Accent, StrokeThickness = 1, IsHitTestVisible = false });
        }
        AutomationProperties.SetName(c, $"Zuschnittplan mit {(t.Stuecke.Count == 1 ? "1 Stück" : t.Stuecke.Count + " Stücken")}: " + string.Join(", ", t.Stuecke.Take(12).Select(s => $"{s.Name} {Holz.Mm(s.W)} × {Holz.Mm(s.H)}")));
        return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left };
    }

    Control HbVerbView(ProgramDocument d, HolzProjekt p)
    {
        var v = HbVerb(d, p); var left = new StackPanel { Name = "hb-verbindungen", Spacing = 2 };
        left.Children.Add(H($"Verbindungen ({p.Verbindungen.Count})", Schrift.Zwischentitel));
        for (var i = 0; i < p.Verbindungen.Count; i++) { var x = p.Verbindungen[i]; var id = x.Id; left.Children.Add(GtListenZeile("hb-v-" + i, x.Name, $"{(x.Art == "duebel" ? "Dübel" : "Schrauben")} · {(x.Stoesse == 1 ? "1 Stoß" : x.Stoesse + " Stöße")}", x.Id == v?.Id, false, x.Name, () => { _hbVerb[d.Id] = id; Show(HolzKey); })); }
        left.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GeldKnopf("hb-v-add", "Verbindung hinzufügen", () => ProgramRun(HolzKey, () => HbVerbNeu(d))) } });
        var right = new StackPanel { Name = "hb-verb-detail", Spacing = Raster.A8 };
        if (v is null) { right.Children.Add(P("Noch keine Verbindung.", Muted)); return GtZweiSpalten("hb", left, right); }
        void F(string f, string w) => HbVerbFeld(d, f, w); var namen = p.Teile.Select(t => t.Name).ToList(); string Auto(double x) => x > 0 ? Holz.Mm(x) : "0";
        right.Children.Add(H(v.Name, Schrift.Zwischentitel));
        right.Children.Add(new WrapPanel { Children = { HbF("hb-vf-name", "Name", v.Name, w => F("name", w), 200), HbWahl("hb-vf-art", "Art", ["Dübel", "Schrauben"], v.Art == "schraube" ? 1 : 0, i => ProgramRun(HolzKey, () => F("art", i == 1 ? "Schrauben" : "Dübel")), 110),
            HbWahl("hb-vf-a", "Bohren in die Fläche von", namen, p.Teile.FindIndex(t => t.Id == v.TeilA), i => ProgramRun(HolzKey, () => F("a", p.Teile[i].Id)), 170), HbWahl("hb-vf-b", "Bohren in die Kante von", namen, p.Teile.FindIndex(t => t.Id == v.TeilB), i => ProgramRun(HolzKey, () => F("b", p.Teile[i].Id)), 170),
            HbWahl("hb-vf-kante", "An welcher Kante", ["kurze Seite (Stirn)", "lange Seite"], v.Laengs ? 1 : 0, i => ProgramRun(HolzKey, () => F("kante", i.ToString())), 160), HbF("hb-vf-n", "Anzahl Stöße", v.Stoesse.ToString(), w => F("stoesse", w)) } });
        var fein = new WrapPanel { Children = { HbF("hb-vf-d", "Durchmesser mm", Auto(v.D), w => F("d", w), 110), HbF("hb-vf-l", "Länge mm", Auto(v.Laenge), w => F("laenge", w)), HbF("hb-vf-rand", "Randabstand mm", Holz.Mm(v.Rand), w => F("rand", w), 110), HbF("hb-vf-abstand", "Lochabstand mm", Holz.Mm(v.Abstand), w => F("abstand", w), 110) } };
        if (v.Art == "schraube") { fein.Children.Add(HbF("hb-vf-kern", "Kern-Ø mm", Auto(v.Kern), w => F("kern", w))); fein.Children.Add(HbHaken("hb-vf-hart", "Hartholz", v.Hartholz, w => F("hart", w ? "1" : "0"))); }
        right.Children.Add(fein); right.Children.Add(P("0 heißt: Trendo schlägt den Wert vor.", Muted));
        try
        {
            var b = Verbinden.Rechnen(p, v); string Z(string was, double bohrer, double tiefe) => $"{was}: Bohrer {Holz.Mm(bohrer)} mm, {Holz.Mm(tiefe)} mm tief";
            right.Children.Add(new StackPanel { Name = "hb-bohrmass", Spacing = 2, Children = { H("Bohrmaße", Schrift.Zwischentitel), P(b.Mittel + $", {b.Positionen.Count} je Stoß", Text), P(v.Art == "schraube" ? $"Fläche: Bohrer {Holz.Mm(b.BohrerFlaeche)} mm, durchbohren ({Holz.Mm(b.TiefeFlaeche)} mm)" : Z("Fläche", b.BohrerFlaeche, b.TiefeFlaeche), Text), P(Z(v.Laengs ? "Längskante" : "Stirnseite", b.BohrerStirn, b.TiefeStirn), Text),
                P((v.Laengs ? "Lochmitten ab Ende der Längskante: " : "Lochmitten ab Vorderkante: ") + string.Join(" / ", b.Positionen.Select(Holz.Mm)) + " mm", Text) } });
            foreach (var w in b.Warnungen) right.Children.Add(P(w, K4Warn));
        }
        catch (ArgumentException e) { right.Children.Add(P(e.Message, K4Warn)); }
        right.Children.Add(new WrapPanel { Children = { GeldKnopf("hb-vf-weg", "Verbindung löschen", () => ProgramRun(HolzKey, () => F("weg", ""))) } });
        right.Children.Add(H("Woher die Regeln kommen", Schrift.Text));
        var q = new StackPanel { Name = "hb-quellen", Spacing = 4 }; foreach (var (regel, quelle) in Verbinden.Quellen) q.Children.Add(P($"{regel} Quelle: {quelle}.", Muted));
        right.Children.Add(q);
        return GtZweiSpalten("hb", left, right);
    }

    Control HbEinkaufView(ProgramDocument d, HolzProjekt p)
    {
        var left = new StackPanel { Name = "hb-beschlaege", Spacing = 4 };
        left.Children.Add(H("Deine Preise", Schrift.Zwischentitel));
        left.Children.Add(new WrapPanel { Children = { HbF("hb-p-kante", "Kante € je m", BizJson.Num(p.KantenPreis), v => HbEinstellung(d, "kpreis", v), 90), HbF("hb-p-duebel", "Dübel € je Stück", BizJson.Num(p.DuebelPreis), v => HbEinstellung(d, "dpreis", v), 100), HbF("hb-p-schraube", "Schraube € je Stück", BizJson.Num(p.SchraubenPreis), v => HbEinstellung(d, "spreis", v), 120) } });
        left.Children.Add(P("Preise für Platten und Leisten stehen unter „Zuschnitt“.", Muted));
        left.Children.Add(H($"Beschläge ({p.Beschlaege.Count})", Schrift.Zwischentitel));
        for (var i = 0; i < p.Beschlaege.Count; i++)
        {
            var b = p.Beschlaege[i]; var id = b.Id; void F(string f, string w) => HbBeschlagFeld(d, id, f, w);
            left.Children.Add(new WrapPanel { Children = { HbF($"hb-b-{i}-name", "Name", b.Name, v => F("name", v), 260), HbF($"hb-b-{i}-n", "Anzahl", b.Anzahl.ToString(), v => F("anzahl", v), 60), HbF($"hb-b-{i}-p", "Preis je Stück €", BizJson.Num(b.Preis), v => F("preis", v), 100), GeldKnopf($"hb-b-{i}-weg", "Entfernen", () => ProgramRun(HolzKey, () => F("weg", ""))).Also(x => { x.VerticalAlignment = VerticalAlignment.Center; AutomationProperties.SetName(x, $"„{b.Name}“ entfernen"); }) } });
        }
        left.Children.Add(new WrapPanel { Children = { GeldKnopf("hb-b-add", "Beschlag hinzufügen", () => ProgramRun(HolzKey, () => HbBeschlagNeu(d))) } });
        var right = new StackPanel { Name = "hb-einkauf", Spacing = Raster.A8 }; right.Children.Add(H("Einkaufsliste", Schrift.Zwischentitel));
        var (plan, fehler) = HbPlan(p); var liste = Verbinden.Einkauf(p, plan);
        if (fehler.Count > 0) right.Children.Add(P("Der Zuschnittplan ist unvollständig. Es fehlt Material in dieser Liste.", K4Warn));
        if (liste.Count == 0) { right.Children.Add(P("Noch nichts zu kaufen.", Muted)); return GtZweiSpalten("hb", left, right, 340); }
        var tab = new Grid { ColumnDefinitions = new ColumnDefinitions("*,120,110") };
        void Zeile(string a, string b, string c, bool fett = false) { var r = tab.RowDefinitions.Count; tab.RowDefinitions.Add(new(GridLength.Auto)); foreach (var (s, i) in new[] { (a, 0), (b, 1), (c, 2) }) { var tb = new TextBlock { Text = s, Foreground = r == 0 ? Muted : Text, FontSize = Schrift.Text, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 8, 3), HorizontalAlignment = i == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right }; Grid.SetRow(tb, r); Grid.SetColumn(tb, i); tab.Children.Add(tb); } }
        Zeile("Was", "Menge", "Preis"); foreach (var z in liste) Zeile(z.Was, z.Menge, z.Preis > 0 ? BizJson.Euro(z.Preis) : "kein Preis"); Zeile("Summe der eingetragenen Preise", "", BizJson.Euro(liste.Sum(z => z.Preis)), true);
        right.Children.Add(tab);
        return GtZweiSpalten("hb", left, right, 340);
    }

    Control HbProperties(ProgramDocument d)
    {
        var p = HbProjekt(d); var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Werkstück", Schrift.Zwischentitel));
        sp.Children.Add(HbF("hb-e-name", "Name", p.Name, v => HbEinstellung(d, "name", v), 240));
        sp.Children.Add(GeldBeschriftet("Notiz", GeldFeld(HolzKey, "hb-e-notiz", p.Notiz, "Notiz", v => HbEinstellung(d, "notiz", v), 240, multi: true)));
        sp.Children.Add(P(Holz.Hinweis, Muted));
        return sp;
    }
}
