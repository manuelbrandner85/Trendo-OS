using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0820a (Etappe 0.9.138 „Business &amp; Geld“): Studio „Preise kalkulieren“ (STUDIO-PRICING-01) als Programm der Hülle.
/// Links die Eingaben in Blöcken (Material und Lohn, Zuschläge, Verkauf, Menge und Fixkosten, Marktpreis, Staffeln), in der Mitte das Kalkulationsschema,
/// rechts das Ergebnis mit Ampel (Deckungsbeitrags-Quote gegen die Mindestmarge), Rückwärtsrechnung, Staffelpreise, Gewinnschwelle mit Diagramm und Variantenvergleich.
/// Kern: <see cref="Kalkulation"/>; Ausgabe XLSX mit echten Formeln, CSV und PDF mit Diagramm. Vorbilder (nur Arbeitsweise): STREIT V.1, Addison Handwerk, MONEYTOU.</summary>
public partial class MainWindow
{
    public const string PreisKey = "preise-programm";
    public const string PreisStudio = "STUDIO-PRICING-01";

    private void InitPreise() => RegisterProgram(FachTabs, PrSpec(), "preis", "preise", "kalkulation", "kalkulieren", "zuschlagskalkulation", "selbstkosten", "deckungsbeitrag", "break-even", "gewinnschwelle", "staffelpreis", "marge", "angebotspreis", "stundensatz");

    // ---------------- Zustand ----------------

    public static KalkBuch PrBuch(ProgramDocument d) => Kalkulation.Lesen(d.Data);
    static void PrSpeichern(ProgramDocument d, KalkBuch b, string label) => GeldSetzen(d, label, Kalkulation.Json(b));
    public static KalkVariante? PrAktiv(ProgramDocument d) => Kalkulation.Aktive(PrBuch(d));

    void PrAendern(ProgramDocument d, string label, Action<KalkBuch, KalkVariante> change)
    {
        var b = PrBuch(d); var v = Kalkulation.Aktive(b) ?? throw new InvalidOperationException("Leg zuerst eine Variante an („Neue Variante“).");
        change(b, v); PrSpeichern(d, b, label);
    }

    // ---------------- Befehle ----------------

    /// <summary>Wert der aktiven Variante setzen. Unsinnige Werte (negativ, Skonto ≥ 50 %) werden mit einem Satz abgelehnt – nichts wird halb übernommen.</summary>
    public void PrFeld(ProgramDocument d, string feld, string wert)
    {
        var v0 = (wert ?? "").Trim();
        PrAendern(d, "Wert geändert", (_, v) =>
        {
            if (feld == "name") { if (v0.Length == 0) throw new ArgumentException("Die Variante braucht einen Namen."); v.Name = v0.Length > 80 ? v0[..80] : v0; return; }
            if (feld == "notiz") { v.Notiz = v0.Length > 1000 ? v0[..1000] : v0; return; }
            var n = v0.Length == 0 ? 0 : GeldBetrag(v0.Replace("%", "").Replace("€", ""), "Wert");
            switch (feld)
            {
                case "material": v.Material = n; break;
                case "materialgk": v.MaterialGk = n; break;
                case "stunden": v.Stunden = n; break;
                case "stundenlohn": v.Stundenlohn = n; break;
                case "fertigungsgk": v.FertigungsGk = n; break;
                case "verwaltungsgk": v.VerwaltungsGk = n; break;
                case "vertriebsgk": v.VertriebsGk = n; break;
                case "wagnis": v.Wagnis = n; break;
                case "gewinn": v.Gewinn = n; break;
                case "skonto": v.Skonto = n; break;
                case "rabatt": v.Rabatt = n; break;
                case "ust": v.Ust = n; break;
                case "fixkosten": v.Fixkosten = n; break;
                case "menge": v.Menge = n; break;
                case "marktpreis": v.Marktpreis = n; break;
                default: throw new ArgumentException("Unbekanntes Feld.");
            }
            if (Kalkulation.Problem(v) is { } p) throw new ArgumentException(p);
        });
    }

    public void PrMindestMarge(ProgramDocument d, string wert)
    {
        var b = PrBuch(d); var n = GeldBetrag((wert ?? "").Replace("%", ""), "Mindestmarge");
        if (n is < 0 or > 100) throw new ArgumentException("Mindestmarge: 0 bis 100 %.");
        b.MindestMarge = n; PrSpeichern(d, b, "Mindestmarge");
    }

    public KalkVariante PrNeueVariante(ProgramDocument d, bool kopie = false)
    {
        var b = PrBuch(d);
        if (b.Varianten.Count >= Kalkulation.MaxVarianten) throw new InvalidOperationException($"Höchstens {Kalkulation.MaxVarianten} Varianten je Kalkulation.");
        var akt = Kalkulation.Aktive(b);
        var v = kopie && akt is not null ? BizJson.Clone(akt) : Kalkulation.Standard("");
        v.Id = BizJson.NewId("v"); v.Name = kopie && akt is not null ? akt.Name + " (Kopie)" : $"Variante {(char)('A' + Math.Min(25, b.Varianten.Count))}";
        b.Varianten.Add(v); b.Aktiv = v.Id; PrSpeichern(d, b, kopie ? "Variante kopiert" : "Neue Variante");
        _progMsg[PreisKey] = kopie ? $"„{v.Name}“ angelegt – jetzt einzelne Werte ändern und unten vergleichen." : $"„{v.Name}“ angelegt – Material, Stunden und Zuschläge eintragen.";
        return v;
    }

    public void PrWaehle(ProgramDocument d, string id)
    {
        var b = PrBuch(d); if (b.Aktiv == id || b.Varianten.All(v => v.Id != id)) return;
        b.Aktiv = id; PrSpeichern(d, b, "Variante gewählt");
    }

    public void PrLoeschen(ProgramDocument d, string id)
    {
        var b = PrBuch(d); var v = b.Varianten.FirstOrDefault(x => x.Id == id); if (v is null) return;
        if (b.Varianten.Count == 1) throw new InvalidOperationException("Die letzte Variante bleibt – leg erst eine neue an.");
        b.Varianten.Remove(v); if (b.Aktiv == id) b.Aktiv = b.Varianten[0].Id;
        PrSpeichern(d, b, "Variante gelöscht");
        _progMsg[PreisKey] = $"„{v.Name}“ gelöscht – Strg+Z holt sie zurück.";
    }

    public void PrStaffel(ProgramDocument d, string ab, string nachlass)
    {
        var m = GeldBetrag(ab, "Ab Menge"); var n = GeldBetrag((nachlass ?? "").Replace("%", ""), "Nachlass");
        if (m < 2 || m != Math.Floor(m)) throw new ArgumentException("Ab Menge: ganze Zahl ab 2.");
        if (n is <= 0 or >= 90) throw new ArgumentException("Nachlass: über 0 und unter 90 %.");
        PrAendern(d, "Staffel", (_, v) =>
        {
            if (v.Staffel.Count >= 10 && v.Staffel.All(s => s.AbMenge != m)) throw new InvalidOperationException("Höchstens 10 Staffeln.");
            v.Staffel.RemoveAll(s => s.AbMenge == m); v.Staffel.Add(new() { AbMenge = m, Nachlass = n }); v.Staffel = [.. v.Staffel.OrderBy(s => s.AbMenge)];
        });
    }

    public void PrStaffelWeg(ProgramDocument d, decimal ab) => PrAendern(d, "Staffel entfernt", (_, v) => v.Staffel.RemoveAll(s => s.AbMenge == ab));

    /// <summary>Erster Schritt: typische Werte eintragen (Material 100 €, 2 Std. × 25 €) – alle Werte sind danach änderbar.</summary>
    public void PrBeispielwerte(ProgramDocument d)
    {
        PrAendern(d, "Beispielwerte", (_, v) => { v.Material = 100; v.Stunden = 2; v.Stundenlohn = 25; v.Fixkosten = 10000; v.Menge = 100; });
        _progMsg[PreisKey] = "Beispielwerte eingetragen – ersetze sie durch deine Zahlen. Das Schema rechnet sofort mit.";
    }

    // ---------------- KI-Fachaktion ----------------

    /// <summary>„Variante anlegen“: Die KI legt aus einer Beschreibung eine neue Variante mit Material, Arbeitszeit und Zuschlägen an; rechnen tut Trendo.
    /// Vorschau → „Ja, behalten“ → ein Rückgängig-Schritt. Bestehende Varianten bleiben unberührt.</summary>
    ProgramKiAction PrKiVariante => new(new AssistAction("variante.anlegen", "Neue Kalkulationsvariante anlegen (Zahlen ohne Einheit, Prozente als Zahl)",
        ["variante", "kalkulation", "kalkulier", "preis", "angebot", "rechne", "anlegen", "neue", "material", "stunden"],
        [new AssistParam("name", "Name der Variante"), new AssistParam("material", "Materialkosten je Stück in Euro"), new AssistParam("stunden", "Arbeitsstunden je Stück"),
         new AssistParam("stundenlohn", "Stundenlohn in Euro", Required: false, Default: "25"), new AssistParam("gewinn", "Gewinnzuschlag in Prozent", Required: false, Default: "10"),
         new AssistParam("menge", "Geplante Menge", Required: false, Default: "100"), new AssistParam("fixkosten", "Fixkosten im Zeitraum in Euro", Required: false, Default: "0"),
         new AssistParam("marktpreis", "Marktpreis netto in Euro (0 = keiner)", Required: false, Default: "0")]),
        (d, a) =>
        {
            decimal Z(string k, decimal def)
            {
                var s = (a.GetValueOrDefault(k) ?? "").Replace("€", "").Replace("%", "").Trim();
                if (s.Length == 0) return def;
                return BizJson.TryBetrag(s, out var v) ? v : throw new InvalidOperationException($"Die KI hat für „{k}“ keine Zahl geliefert („{s}“). Nichts übernommen.");
            }
            var name = (a.GetValueOrDefault("name") ?? "").Trim();
            if (name.Length == 0) throw new InvalidOperationException("Die KI hat keinen Namen für die Variante geliefert. Nichts übernommen.");
            var b = PrBuch(d);
            if (b.Varianten.Count >= Kalkulation.MaxVarianten) throw new InvalidOperationException($"Höchstens {Kalkulation.MaxVarianten} Varianten je Kalkulation.");
            var v = Kalkulation.Standard(name.Length > 80 ? name[..80] : name);
            v.Material = Z("material", 0); v.Stunden = Z("stunden", 0); v.Stundenlohn = Z("stundenlohn", 25); v.Gewinn = Z("gewinn", 10); v.Menge = Z("menge", 100); v.Fixkosten = Z("fixkosten", 0); v.Marktpreis = Z("marktpreis", 0);
            if (Kalkulation.Problem(v) is { } p) throw new InvalidOperationException("Die Werte der KI passen nicht: " + p + " Nichts übernommen.");
            if (v.Material + v.Stunden == 0) throw new InvalidOperationException("Die KI hat weder Material noch Arbeitszeit geliefert. Nichts übernommen.");
            b.Varianten.Add(v); b.Aktiv = v.Id; PrSpeichern(d, b, "Variante von der KI");
            var e = Kalkulation.Vorwaerts(v);
            _progMsg[PreisKey] = $"KI: Variante „{v.Name}“ – Trendo rechnet {BizJson.Euro(e.ListeNetto)} netto ({BizJson.Euro(e.Brutto)} brutto), Deckungsbeitrag {BizJson.Euro(e.Db)} je Stück. Zuschläge bitte mit deinen Werten prüfen.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Variante in die Kalkulation – ein Rückgängig-Schritt nimmt sie wieder heraus. Rechnen tut Trendo selbst." };

    /// <summary>Nach jeder KI-Änderung: bestehende Varianten und die Mindestmarge bleiben unverändert; neue Varianten müssen gültige Werte haben.</summary>
    public static string? PrKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = Kalkulation.Lesen(vorher); var b = Kalkulation.Lesen(nachher);
        if (a.MindestMarge != b.MindestMarge) return "Die Mindestmarge stellt nur die Person ein.";
        foreach (var v in a.Varianten)
        {
            var neu = b.Varianten.FirstOrDefault(x => x.Id == v.Id);
            if (neu is null || BizJson.To(neu).ToJsonString() != BizJson.To(v).ToJsonString()) return "Die KI darf in „Preise kalkulieren“ nur neue Varianten anlegen – bestehende bleiben, wie du sie eingetragen hast.";
        }
        foreach (var v in b.Varianten) if (Kalkulation.Problem(v) is { } p) return p;
        return null;
    }

    ProgramSpec PrSpec() => new(PreisKey, PreisStudio, "Preise kalkulieren")
    {
        Sentence = "Angebotspreise nach der Zuschlagskalkulation rechnen – Material, Lohn, Gemeinkosten, Wagnis und Gewinn, Skonto, Rabatt und Umsatzsteuer; dazu Rückwärtsrechnung vom Marktpreis, Staffelpreise, Deckungsbeitrag und Gewinnschwelle.",
        Folder = "Kalkulation",
        ScrollWorkspace = true,
        GroupLevels = new() { ["Varianten"] = 0, ["Rechnen"] = 1 },
        Templates =
        [
            new("leer", "Neue Kalkulation", "Eine Variante mit üblichen Zuschlägen", Kalkulation.Neu),
            new("beispiel", "Beispiel: Holztisch", "Zwei Varianten mit Staffeln und Marktpreis", Kalkulation.Beispiel),
        ],
        Ribbon =
        [
            ("Varianten", [
                new ProgramCmd("pr-neu", "Neue Variante", d => PrNeueVariante(d), Tip: "Leere Variante mit üblichen Zuschlägen (Strg+Umschalt+N)") { NoKi = true },
                new ProgramCmd("pr-kopie", "Variante kopieren", d => PrNeueVariante(d, true), Tip: "Gleiche Werte, um eine Sache zu ändern und zu vergleichen") { NoKi = true },
                new ProgramCmd("pr-del", "Variante löschen", d => { if (PrAktiv(d) is { } v) PrLoeschen(d, v.Id); }, Level: 1) { NoKi = true },
            ]),
            ("Rechnen", [
                new ProgramCmd("pr-beispiel", "Beispielwerte", d => PrBeispielwerte(d), Tip: "Typische Werte in die aktive Variante – zum Ausprobieren") { NoKi = true },
            ]),
        ],
        PrimaryExport = "xlsx",
        Exports =
        [
            new("xlsx", "Kalkulation als Tabelle (XLSX mit Formeln)", ".xlsx", (d, f) => RzAtomic(f, t => Kalkulation.Xlsx(PrBuch(d), t))),
            new("pdf", "Kalkulation mit Diagramm (PDF)", ".pdf", (d, f) => RzAtomic(f, t => Kalkulation.Pdf(PrBuch(d), t))),
            new("csv", "Kalkulation (CSV)", ".csv", (d, f) => RzAtomic(f, t => File.WriteAllText(t, Kalkulation.Csv(PrBuch(d)), new System.Text.UTF8Encoding(true)))),
        ],
        SimpleExports = 2,
        KiActions = [PrKiVariante],
        KiCheck = PrKiCheck,
        KiHint = "In „Preise kalkulieren“ legst du mit „variante.anlegen“ genau eine neue Variante an: name, material (Euro je Stück), stunden (je Stück), stundenlohn, gewinn (Prozent), menge, fixkosten, marktpreis – nur Zahlen. "
               + "Rechne keine Preise selbst aus, das macht Trendo. Bestehende Varianten und die Mindestmarge änderst du nicht.",
        Menus = d =>
        [
            new("Varianten",
            [
                new("pr-key-neu", "Neue Variante", () => ProgramRun(PreisKey, () => PrNeueVariante(d)), "Strg+Umschalt+N"),
                new("pr-key-kopie", "Variante kopieren", () => ProgramRun(PreisKey, () => PrNeueVariante(d, true)), "Strg+Umschalt+D"),
            ]),
        ],
        FirstStep = new("Beispielwerte eintragen", "Trag Material, Arbeitszeit und Zuschläge links ein – oder starte mit Beispielwerten und ersetze sie. Das Schema und die Gewinnschwelle rechnen sofort mit.",
            d => PrBeispielwerte(d), d => PrAktiv(d) is { Material: 0, Stunden: 0 }),
        Workspace = PrWorkspace, DataCheck = d => PrBuch(d), // T-0820k (K5)
        Properties = PrProperties,
        Status = d =>
        {
            var b = PrBuch(d); var v = Kalkulation.Aktive(b); if (v is null) return "Keine Variante";
            try { var e = Kalkulation.Vorwaerts(v); var be = Kalkulation.Gewinnschwelle(v); return $"{b.Varianten.Count} Variante(n) · „{v.Name}“: {BizJson.Euro(e.ListeNetto)} netto · DB {BizJson.Euro(e.Db)} je Stück ({BizJson.Num(be.DbQuote, "0.0")} %)" + (be.Menge is { } m ? $" · Gewinnschwelle {BizJson.Num(m, "0")} Stück" : ""); }
            catch (ArgumentException ex) { return ex.Message; }
        },
        Help = "Links trägst du die Werte der aktiven Variante ein: Material und Lohn je Stück, Zuschläge in Prozent (aus deinem Betriebsabrechnungsbogen oder den Vorjahreszahlen), Skonto, Rabatt und Umsatzsteuer. "
             + "Die Mitte zeigt das Schema wie im Lehrbuch: Materialkosten + Fertigungskosten = Herstellkosten, + Verwaltung und Vertrieb = Selbstkosten, + Wagnis und Gewinn = Barverkaufspreis; Skonto und Rabatt rechnet Trendo „im Hundert“ hinzu. "
             + "Deckungsbeitrag = Barverkaufspreis minus variable Kosten (Material und Lohn). Gewinnschwelle = Fixkosten geteilt durch den Deckungsbeitrag je Stück. Mit einem Marktpreis rechnet Trendo rückwärts, was am Ende übrig bleibt. "
             + "Varianten lassen sich kopieren und unten vergleichen. Die Tabelle (XLSX) enthält echte Formeln – Calc und Excel rechnen weiter, wenn du Zuschläge änderst. Keine Unternehmens- oder Steuerberatung.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control PrWorkspace(ProgramDocument d)
    {
        var b = PrBuch(d); var v = Kalkulation.Aktive(b);
        var root = new StackPanel { Name = "pr-work", [WorkSurface.KindProperty] = "Preis-Rechner mit Varianten und Aufschlüsselung", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) };
        // Variantenleiste
        var bar = new WrapPanel { Name = "pr-varianten" };
        for (var i = 0; i < b.Varianten.Count; i++)
        {
            var x = b.Varianten[i]; var xid = x.Id; var on = x.Id == v?.Id;
            var btn = new Button { Name = "pr-var-" + i, Content = x.Name, Padding = new Thickness(14, 5), Margin = new Thickness(0, 0, 6, 6),
                Background = on ? GeldWahl : Brushes.Transparent, BorderBrush = on ? Accent : GeldLinie, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein) };
            AutomationProperties.SetName(btn, "Variante " + x.Name + (on ? " (aktiv)" : ""));
            btn.Click += (_, _) => ProgramRun(PreisKey, () => PrWaehle(d, xid));
            btn.ContextMenu = BueroMenu(PreisKey, "pr-var-menu-" + i, () => PrWaehle(d, xid),
                ("pr-m-kopie", "Kopieren", () => PrNeueVariante(d, true), true),
                ("pr-m-del", "Löschen", () => PrLoeschen(d, xid), b.Varianten.Count > 1));
            bar.Children.Add(btn);
        }
        root.Children.Add(bar);
        if (v is null) { root.Children.Add(P("Keine Variante – oben „Neue Variante“.", Muted)); return root; }

        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("340,12,*,12,*") };
        var eing = PrEingaben(d, v);
        grid.Children.Add(GeldKarte(eing, "pr-eingaben-karte"));
        Control mitte, rechts;
        try
        {
            var e = Kalkulation.Vorwaerts(v);
            mitte = PrSchema(e);
            rechts = PrErgebnis(d, b, v, e);
        }
        catch (ArgumentException ex)
        {
            mitte = new TextBlock { Name = "pr-fehler", Text = ex.Message, Foreground = K4Bad, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap };
            rechts = P("Sobald die Werte stimmen, steht hier das Ergebnis.", Muted);
        }
        var mc = GeldKarte(mitte, "pr-schema-karte"); Grid.SetColumn(mc, 2); grid.Children.Add(mc);
        var rc = GeldKarte(rechts, "pr-ergebnis-karte"); Grid.SetColumn(rc, 4); grid.Children.Add(rc);
        root.Children.Add(grid);
        if (b.Varianten.Count > 1) root.Children.Add(GeldKarte(PrVergleich(b), "pr-vergleich-karte"));
        return root;
    }

    Control PrEingaben(ProgramDocument d, KalkVariante v)
    {
        var sp = new StackPanel { Name = "pr-eingaben", Spacing = 4 };
        Control F(string feld, string label, decimal wert, string einheit, double w = 90) =>
            GeldBeschriftet(label + (einheit.Length > 0 ? $" ({einheit})" : ""), GeldFeld(PreisKey, "pr-f-" + feld, BizJson.Num(wert, "0.##"), label, x => PrFeld(d, feld, x), w));
        sp.Children.Add(GeldBeschriftet("Name der Variante", GeldFeld(PreisKey, "pr-f-name", v.Name, "Name der Variante", x => PrFeld(d, "name", x), 260)));
        sp.Children.Add(H("Material und Lohn je Stück", Schrift.Text));
        sp.Children.Add(new WrapPanel { Children = { F("material", "Material", v.Material, "€"), F("materialgk", "Material-GK", v.MaterialGk, "%") } });
        sp.Children.Add(new WrapPanel { Children = { F("stunden", "Stunden", v.Stunden, "", 70), F("stundenlohn", "Stundenlohn", v.Stundenlohn, "€", 80), F("fertigungsgk", "Fertigungs-GK", v.FertigungsGk, "%", 70) } });
        sp.Children.Add(H("Zuschläge", Schrift.Text));
        sp.Children.Add(new WrapPanel { Children = { F("verwaltungsgk", "Verwaltung", v.VerwaltungsGk, "%", 70), F("vertriebsgk", "Vertrieb", v.VertriebsGk, "%", 70), F("wagnis", "Wagnis", v.Wagnis, "%", 70), F("gewinn", "Gewinn", v.Gewinn, "%", 70) } });
        sp.Children.Add(H("Verkauf", Schrift.Text));
        sp.Children.Add(new WrapPanel { Children = { F("skonto", "Skonto", v.Skonto, "%", 70), F("rabatt", "Rabatt", v.Rabatt, "%", 70), F("ust", "USt", v.Ust, "%", 70) } });
        sp.Children.Add(H("Menge, Fixkosten, Markt", Schrift.Text));
        sp.Children.Add(new WrapPanel { Children = { F("menge", "Geplante Menge", v.Menge, "Stück", 90), F("fixkosten", "Fixkosten", v.Fixkosten, "€", 100), F("marktpreis", "Marktpreis netto", v.Marktpreis, "€", 100) } });

        sp.Children.Add(H("Staffelpreise", Schrift.Text));
        foreach (var s in v.Staffel)
        {
            var ab = s.AbMenge;
            sp.Children.Add(new DockPanel { Children = {
                new Button { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Name = $"pr-staffel-weg-{ab:0}", Content = "Entfernen", Padding = new Thickness(8, 2) }.Also(bt => { AutomationProperties.SetName(bt, $"Staffel ab {ab:0} entfernen"); bt.Click += (_, _) => ProgramRun(PreisKey, () => PrStaffelWeg(d, ab)); }),
                new TextBlock { Text = $"ab {BizJson.Num(s.AbMenge, "0")} Stück: −{BizJson.Num(s.Nachlass)} %", Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center } } });
        }
        var abBox = new TextBox { Name = "pr-staffel-ab", PlaceholderText = "ab Stück", Width = 80 };
        var naBox = new TextBox { Name = "pr-staffel-nachlass", PlaceholderText = "Nachlass %", Width = 90 };
        AutomationProperties.SetName(abBox, "Staffel ab Menge"); AutomationProperties.SetName(naBox, "Staffel Nachlass in Prozent");
        var add = GeldKnopf("pr-staffel-add", "Staffel hinzufügen", () => ProgramRun(PreisKey, () => PrStaffel(d, abBox.Text ?? "", naBox.Text ?? "")));
        sp.Children.Add(new WrapPanel { Children = { abBox, new Border { Width = 6 }, naBox, new Border { Width = 6 }, add } });
        return sp;
    }

    static Control PrSchema(KalkErgebnis e)
    {
        var sp = new StackPanel { Name = "pr-schema", Spacing = 0 };
        sp.Children.Add(H("Kalkulationsschema je Stück", Schrift.Zwischentitel));
        var tab = new Grid { ColumnDefinitions = new ColumnDefinitions("*,44,96"), Margin = new Thickness(0, Raster.A8, 0, 0) };
        for (var i = 0; i < e.Zeilen.Count; i++)
        {
            var z = e.Zeilen[i];
            tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var w = z.Summe ? FontWeight.SemiBold : FontWeight.Normal;
            var t1 = new TextBlock { Text = z.Name, Foreground = z.Summe ? Text : Muted, FontSize = Schrift.Text, FontWeight = w, Margin = new Thickness(0, z.Summe ? 2 : 1, 0, z.Summe ? 4 : 1) };
            var t2 = new TextBlock { Text = z.Prozent is { } p ? BizJson.Num(p) + " %" : "", Foreground = Muted, FontSize = Schrift.Hilfe, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var t3 = new TextBlock { Name = "pr-z-" + i, Text = BizJson.Euro(z.Betrag), Foreground = Text, FontSize = Schrift.Text, FontWeight = w, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            foreach (var (c, col) in new[] { ((Control)t1, 0), (t2, 1), (t3, 2) }) { Grid.SetRow(c, i); Grid.SetColumn(c, col); tab.Children.Add(c); }
            if (z.Summe) { var line = new Border { Height = 1, Background = GeldLinie, VerticalAlignment = VerticalAlignment.Top }; Grid.SetRow(line, i); Grid.SetColumnSpan(line, 3); tab.Children.Add(line); }
        }
        sp.Children.Add(tab);
        sp.Children.Add(P(Kalkulation.Hinweis, Muted));
        return sp;
    }

    Control PrErgebnis(ProgramDocument d, KalkBuch b, KalkVariante v, KalkErgebnis e)
    {
        var sp = new StackPanel { Name = "pr-ergebnis", Spacing = Raster.A8 };
        var be = Kalkulation.Gewinnschwelle(v);
        var (farbe, wort) = e.Db <= 0 ? (K4Bad, "Kein Deckungsbeitrag – jedes Stück vergrößert den Verlust.") : be.DbQuote < b.MindestMarge ? (K4Warn, $"Deckungsbeitrag unter deiner Mindestmarge von {BizJson.Num(b.MindestMarge)} %.") : (K4Good, $"Deckungsbeitrag über deiner Mindestmarge von {BizJson.Num(b.MindestMarge)} %.");
        var kopf = new WrapPanel();
        kopf.Children.Add(GeldKennzahl("pr-k-netto", "Angebotspreis netto", BizJson.Euro(e.ListeNetto)));
        kopf.Children.Add(GeldKennzahl("pr-k-brutto", "Brutto", BizJson.Euro(e.Brutto)));
        kopf.Children.Add(GeldKennzahl("pr-k-db", "DB je Stück", BizJson.Euro(e.Db), farbe));
        kopf.Children.Add(GeldKennzahl("pr-k-quote", "DB-Quote", BizJson.Num(be.DbQuote, "0.0") + " %", farbe));
        sp.Children.Add(kopf);
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = {
            new Ellipse { Name = "pr-ampel", Width = 12, Height = 12, Fill = farbe, VerticalAlignment = VerticalAlignment.Center },
            new TextBlock { Name = "pr-ampel-text", Text = wort, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap, MaxWidth = 420 } } });

        sp.Children.Add(H("Gewinnschwelle", Schrift.Zwischentitel));
        sp.Children.Add(new TextBlock { Name = "pr-breakeven", Text = be.Menge is { } m ? $"ab {BizJson.Num(m, "0")} Stück (Umsatz {BizJson.Euro(be.Umsatz ?? 0)}) – bei {BizJson.Num(v.Menge, "0")} geplanten Stück " + (v.Menge >= m ? $"Gewinn {BizJson.Euro(v.Menge * e.Db - v.Fixkosten)}" : $"Verlust {BizJson.Euro(v.Fixkosten - v.Menge * e.Db)}") : "Ohne positiven Deckungsbeitrag gibt es keine Gewinnschwelle.",
            Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap });
        if (v.Fixkosten > 0 && e.Db > 0) sp.Children.Add(PrDiagramm(v, be));

        if (v.Marktpreis > 0)
        {
            var r = Kalkulation.Rueckwaerts(v, v.Marktpreis);
            sp.Children.Add(H("Rückwärts vom Marktpreis", Schrift.Zwischentitel));
            foreach (var z in r.Zeilen)
                sp.Children.Add(new DockPanel { Children = {
                    new TextBlock { [DockPanel.DockProperty] = Avalonia.Controls.Dock.Right, Text = BizJson.Euro(z.Betrag), Foreground = z.Summe ? (z == r.Zeilen[^1] ? (r.Lohnt ? K4Good : K4Bad) : Text) : Muted, FontSize = Schrift.Text, FontWeight = z.Summe ? FontWeight.SemiBold : FontWeight.Normal },
                    new TextBlock { Text = z.Name + (z.Prozent is { } p && z == r.Zeilen[^1] ? $" ({BizJson.Num(p, "0.0")} % der Selbstkosten)" : z.Prozent is { } q ? $" ({BizJson.Num(q)} %)" : ""), Foreground = z.Summe ? Text : Muted, FontSize = Schrift.Text } } });
        }

        var st = Kalkulation.Staffelpreise(v);
        if (st.Count > 1)
        {
            sp.Children.Add(H("Staffelpreise", Schrift.Zwischentitel));
            var tab = new Grid { Name = "pr-staffeln", ColumnDefinitions = new ColumnDefinitions("*,90,90,90") };
            var row = 0;
            void Z(string[] t, bool k = false)
            {
                tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                for (var c = 0; c < t.Length; c++) { var tb = new TextBlock { Text = t[c], Foreground = k ? Muted : Text, FontSize = k ? Schrift.Hilfe : Schrift.Text, HorizontalAlignment = c == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right }; Grid.SetRow(tb, row); Grid.SetColumn(tb, c); tab.Children.Add(tb); }
                row++;
            }
            Z(["ab Stück", "netto", "brutto", "DB"], true);
            foreach (var s in st) Z([BizJson.Num(s.AbMenge, "0") + (s.Nachlass > 0 ? $" (−{BizJson.Num(s.Nachlass)} %)" : ""), BizJson.Euro(s.Netto), BizJson.Euro(s.Brutto), BizJson.Euro(s.Db)]);
            sp.Children.Add(tab);
        }
        return sp;
    }

    /// <summary>Break-even-Diagramm: Erlöslinie (Gold) und Kostenlinie (grau) über der Menge, Gewinnschwelle gestrichelt. Werte aus <see cref="Kalkulation.Kurve"/>.</summary>
    static Control PrDiagramm(KalkVariante v, BreakEven be)
    {
        const double W = 420, H = 200, L = 8, T = 8;
        var k = Kalkulation.Kurve(v);
        var maxX = (double)k[^1].Menge; var maxY = (double)k.Max(p => Math.Max(p.Erloes, p.Kosten));
        if (maxX <= 0 || maxY <= 0) return new Border();
        Point Pt(decimal x, decimal y) => new(L + (double)x / maxX * W, T + H - (double)y / maxY * H);
        var c = new Canvas { Name = "pr-diagramm", Width = W + 2 * L, Height = H + 2 * T + 16 };
        c.Children.Add(new Line { StartPoint = new Point(L, T + H), EndPoint = new Point(L + W, T + H), Stroke = GeldLinie, StrokeThickness = 1 });
        c.Children.Add(new Line { StartPoint = new Point(L, T), EndPoint = new Point(L, T + H), Stroke = GeldLinie, StrokeThickness = 1 });
        c.Children.Add(new Polyline { Name = "pr-linie-kosten", Points = new AvaloniaList<Point>(k.Select(p => Pt(p.Menge, p.Kosten))), Stroke = Muted, StrokeThickness = 2 });
        c.Children.Add(new Polyline { Name = "pr-linie-erloes", Points = new AvaloniaList<Point>(k.Select(p => Pt(p.Menge, p.Erloes))), Stroke = Accent, StrokeThickness = 2 });
        if (be.Menge is { } m && (double)m <= maxX)
        {
            var x = L + (double)m / maxX * W;
            c.Children.Add(new Line { Name = "pr-linie-schwelle", StartPoint = new Point(x, T), EndPoint = new Point(x, T + H), Stroke = Text, StrokeThickness = 1, StrokeDashArray = [4, 3] });
            var lab = new TextBlock { Text = $"{BizJson.Num(m, "0")} Stück", Foreground = Text, FontSize = Schrift.Hilfe };
            Canvas.SetLeft(lab, Math.Min(x + 4, L + W - 70)); Canvas.SetTop(lab, T); c.Children.Add(lab);
        }
        var l1 = new TextBlock { Text = "Erlös", Foreground = TextAkzent /* T-0830e */, FontSize = Schrift.Hilfe }; Canvas.SetLeft(l1, L + W - 90); Canvas.SetTop(l1, T + H + 2); c.Children.Add(l1);
        var l2 = new TextBlock { Text = "Kosten", Foreground = Muted, FontSize = Schrift.Hilfe }; Canvas.SetLeft(l2, L + W - 44); Canvas.SetTop(l2, T + H + 2); c.Children.Add(l2);
        var l3 = new TextBlock { Text = "0", Foreground = Muted, FontSize = Schrift.Hilfe }; Canvas.SetLeft(l3, L); Canvas.SetTop(l3, T + H + 2); c.Children.Add(l3);
        AutomationProperties.SetName(c, $"Diagramm Gewinnschwelle: Erlös und Kosten bis {maxX:0} Stück" + (be.Menge is { } mm ? $", Schnittpunkt bei {mm:0} Stück" : ""));
        return new Viewbox { Child = c, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left }; // schmale Spalte: Diagramm verkleinert sich statt überzustehen
    }

    static Control PrVergleich(KalkBuch b)
    {
        var sp = new StackPanel { Name = "pr-vergleich", Spacing = 4 };
        sp.Children.Add(H("Vergleich der Varianten", Schrift.Zwischentitel));
        var tab = new Grid { ColumnDefinitions = new ColumnDefinitions("2*,*,*,*,*,*,*") };
        var rows = new List<string[]> { Kalkulation.VergleichKopf }; rows.AddRange(Kalkulation.Vergleich(b));
        for (var r = 0; r < rows.Count; r++)
        {
            tab.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < rows[r].Length; c++)
            {
                var tb = new TextBlock { Text = rows[r][c], Foreground = r == 0 ? Muted : Text, FontSize = r == 0 ? Schrift.Hilfe : Schrift.Text, HorizontalAlignment = c == 0 ? HorizontalAlignment.Left : HorizontalAlignment.Right, Margin = new Thickness(0, 2, 8, 2), TextTrimming = TextTrimming.CharacterEllipsis };
                Grid.SetRow(tb, r); Grid.SetColumn(tb, c); tab.Children.Add(tb);
            }
        }
        sp.Children.Add(tab);
        return sp;
    }

    Control PrProperties(ProgramDocument d)
    {
        var b = PrBuch(d); var v = Kalkulation.Aktive(b);
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Ampel", Schrift.Zwischentitel));
        sp.Children.Add(GeldBeschriftet("Mindestmarge (DB-Quote in %)", GeldFeld(PreisKey, "pr-mindestmarge", BizJson.Num(b.MindestMarge), "Mindestmarge in Prozent", x => PrMindestMarge(d, x), 80)));
        sp.Children.Add(P("Grün: Deckungsbeitrags-Quote mindestens so hoch wie die Mindestmarge. Gelb: positiv, aber darunter. Rot: kein Deckungsbeitrag.", Muted));
        if (v is not null) sp.Children.Add(GeldBeschriftet("Notiz zur Variante", GeldFeld(PreisKey, "pr-f-notiz", v.Notiz, "Notiz zur Variante", x => PrFeld(d, "notiz", x), 260, multi: true)));
        return sp;
    }
}

