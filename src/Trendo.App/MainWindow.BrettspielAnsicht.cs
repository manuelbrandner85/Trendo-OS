using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core.Cad;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Brett;

namespace Trendo.App;

/// <summary>T-0824c: Ansichten von „Brettspiele entwerfen“.</summary>
public partial class MainWindow
{
    static readonly (string Id, string Name)[] BgFarben = [("#F7F2E6", "Creme"), ("#EBDDBD", "Sand"), ("#FBF7EC", "Elfenbein"), ("#FFFFFF", "Weiß"), ("#BFD8C2", "Hellgrün"), ("#C5D3E8", "Hellblau"), ("#E9BFB0", "Hellrot"), ("#E4B94A", "Gold"), ("#D9C7E3", "Flieder"), ("#1E3A5F", "Nachtblau"), ("#24523B", "Tannengrün"), ("#6B1F2A", "Weinrot"), ("#1F2937", "Anthrazit"), ("#8A6A12", "Altgold"), ("#C9B37A", "Messing")];
    static readonly string[] BgFiguren = ["#B91C1C", "#1D4ED8", "#15803D", "#A16207", "#7E22CE", "#0E7490", "#BE185D", "#1F2937"];

    Control BgF(string n, string label, string wert, Action<string> set, double w = 80, bool multi = false) => GeldBeschriftet(label, GeldFeld(BrettKey, n, wert, label, set, w, multi));
    Control BgMm(string n, string label, double wert, Action<double> set, double w = 80) => BgF(n, label + " (mm)", Brettspiel.Mm(wert), t => set(SkZahl(t, label)), w);
    Control BgW(string n, string label, IReadOnlyList<(string Id, string Name)> l, string wert, Action<string> set, double w = 150) => SkWahl(BrettKey, n, label, l, wert, set, w);
    Control BgFarbe(string n, string label, string wert, Action<string> set) => BgW(n, label, BgFarben.Any(f => f.Id.Equals(wert, StringComparison.OrdinalIgnoreCase)) ? BgFarben : [.. BgFarben, (wert, "Eigene Farbe " + wert)], BgFarben.FirstOrDefault(f => f.Id.Equals(wert, StringComparison.OrdinalIgnoreCase)).Id ?? wert, set, 130);
    static StackPanel BgS(params Control[] c) { var s = new StackPanel { Spacing = Raster.A8 }; s.Children.AddRange(c); return s; }
    static WrapPanel BgR(params Control[] c) { var s = new WrapPanel(); s.Children.AddRange(c); return s; }
    static BrettCanvas BgBild(string name, string label, BrettBild v, double hoehe = 640, bool papier = false) { var c = new BrettCanvas { Name = name, Bild = v, MaxHeight = hoehe, Papier = papier, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top }; AutomationProperties.SetName(c, label); return c; }
    static string BgP(double p) => (p * 100).ToString("0.0", Brettspiel.De) + " %";
    static string BgZ(double v, string f = "0.0") => double.IsFinite(v) ? v.ToString(f, Brettspiel.De) : "–";

    Control BgWorkspace(ProgramDocument d)
    {
        var b = BgBuch(d); var root = new StackPanel { Name = "bg-work", [WorkSurface.KindProperty] = "Spielplan in Millimetern, Kartenvorlage mit Tabelle, Testpartie, Simulation und Druckbogen (wie nanDECK)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(BrettKey, "bg", Brettspiel.Ansichten, b.Ansicht, a => BgZeige(d, a)));
        try { root.Children.Add(b.Ansicht switch { "karten" => BgKarten(d, b), "regeln" => BgRegeln(d, b), "chancen" => BgChancen(d, b), "partie" => BgPartie(d, b), "simulation" => BgSimulation(d, b), "druck" => BgDruck(d, b), "schachtel" => BgSchachtel(d, b), "teile" => BgTeile(d, b), _ => BgPlan(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "bg-fehler")); }
        BueroFileDrop(root, BrettKey, f => Path.GetExtension(f).ToLowerInvariant() is ".csv" or ".svg", "Kartentabellen (CSV) und Symbole (SVG)", (doc, files) => { foreach (var f in files) ProgramRun(BrettKey, () => BgEinlesen(doc, f)); }); return root;
    }

    // ---------------- Plan ----------------

    Control BgPlan(ProgramDocument d, BrettBuch b)
    {
        var p = b.Plan; var v = BrettZeichnen.Plan(b); var c = BgBild("bg-plan", "Spielplan, Pfeile wandern, Enter setzt oder wählt, Entf entfernt", v); var f = Brettspiel.Feld(b); c.Focusable = true; c.Zelle = p.Mass; c.Zellen = [.. Brettspiel.Zellen(p).Select(z => (z.X, z.Y))]; c.Belegt = p.Felder.Select(z => (z.X, z.Y)).ToHashSet(); c.Marke = _bgMarke.GetValueOrDefault(d.Id, f is null ? c.Zellen.Count > 0 ? c.Zellen[0] : (p.B / 2, p.H / 2) : (f.X, f.Y)); c.MarkeNeu = m => _bgMarke[d.Id] = m; if (f is not null) c.Wahl = BrettZeichnen.FeldUmriss(p, f, 0);
        void Tun(Action a) { var fokus = c.IsFocused; ProgramRun(BrettKey, a); if (fokus) HausFokus("bg-plan"); } c.Klick = (x, y, um) => Tun(() => BgKlick(d, x, y, um)); c.Ziehen = (a, e) => Tun(() => BgZiehen(d, a, e)); c.Entfernen = () => Tun(() => BgFeldWeg(d));
        var r = BgS(H("Plan"), BgR(BgMm("bg-p-b", "Breite", p.B, x => BgMass(d, q => q.B = x)), BgMm("bg-p-h", "Höhe", p.H, x => BgMass(d, q => q.H = x))), BgR(BgW("bg-p-raster", "Raster", Brettspiel.Raster, p.Raster, x => BgMass(d, q => q.Raster = x), 125), BgMm("bg-p-mass", "Feld", p.Mass, x => BgMass(d, q => q.Mass = x), 70)), BgFarbe("bg-p-farbe", "Grundfarbe", p.Farbe, x => BgTun(d, "Grundfarbe", q => q.Plan.Farbe = x)));
        if (f is null) r.Children.Add(P(p.Felder.Count == 0 ? "Klick auf den Plan, um das erste Feld zu setzen." : "Klick ein Feld an, um es zu bearbeiten."));
        else
        {
            r.Children.Add(H(f.Nr > 0 ? $"Feld {f.Nr}" : "Feld abseits der Strecke")); r.Children.Add(BgF("bg-f-text", "Text auf dem Feld", f.Text, t => BgFeld(d, "Feldtext", x => x.Text = t.Trim()), 220)); r.Children.Add(BgW("bg-f-wirkung", "Wirkung", Brettspiel.Wirkungen, f.Wirkung, w => BgFeld(d, "Wirkung", x => { x.Wirkung = w; x.Wert = w is "vor" or "zurueck" or "aussetzen" or "punkte" ? 1 : 0; }), 190));
            if (f.Wirkung is "vor" or "zurueck" or "aussetzen" or "punkte") r.Children.Add(BgF("bg-f-wert", Brettspiel.Wirkungen.First(w => w.Id == f.Wirkung).Name, SkT(f.Wert), t => BgFeld(d, "Wert", x => x.Wert = SkGanz(t, "Wert")))); r.Children.Add(BgFarbe("bg-f-farbe", "Feldfarbe", f.Farbe, x => BgFeld(d, "Feldfarbe", q => q.Farbe = x)));
            r.Children.Add(SkHaken("bg-f-strecke", "Gehört zur Laufstrecke", f.Nr > 0, _ => ProgramRun(BrettKey, () => BgTun(d, "Laufstrecke", q => Brettspiel.Nummer(q, f.Id))))); r.Children.Add(BgR(GeldKnopf("bg-f-weg", "Weg verbinden", () => ProgramRun(BrettKey, () => BgWegStart(d))), GeldKnopf("bg-f-entfernen", "Entfernen", () => ProgramRun(BrettKey, () => BgFeldWeg(d)))));
        }
        var links = BgS(c); foreach (var w in v.Warnungen.Take(4)) links.Children.Add(HausZeile(w, K4Warn)); return SkSpalten("*,12,270", GeldKarte(links), GeldKarte(r, "bg-eigenschaften"));
    }
    /// <summary>Planmaß ändern. Felder werden nicht still verschoben oder gelöscht.</summary>
    static void BgMass(ProgramDocument d, Action<BrettPlan> f) => BgTun(d, "Planmaß", b => { var (r, m) = (b.Plan.Raster, b.Plan.Mass); f(b.Plan); if (b.Plan.Felder.Count > 0 && (b.Plan.Raster != r || b.Plan.Mass != m)) throw new InvalidOperationException("Raster und Feldgröße gehen nur auf einem leeren Plan. Nimm „Plan leeren“, Strg+Z holt ihn zurück."); });

    // ---------------- Karten ----------------

    Control BgKarten(ProgramDocument d, BrettBuch b)
    {
        if (Brettspiel.Serie(b) is not { } s) return P("Noch keine Serie. Leg Karten an oder zieh eine Tabelle (CSV) hierher.", null, Schrift.Text); var i = s.Karten.Count == 0 ? -1 : Math.Clamp(b.AktivKarte, 0, s.Karten.Count - 1);
        var li = BgS(H("Serien"), SkListe(BrettKey, "bg-serien", "Serien", [.. b.Serien.Select(x => (x.Id, x.Name, $"{x.Karten.Sum(k => k.Anzahl)} Stück, {Brettspiel.Mm(x.B)} × {Brettspiel.Mm(x.H)} mm"))], s.Id, id => BgTun(d, "Serie gewählt", x => { x.AktivSerie = id; x.AktivKarte = x.AktivElement = 0; }), 200), H("Inhalt"), SkListe(BrettKey, "bg-kartenliste", "Karten der Serie", [.. s.Karten.Select((k, n) => (SkT(n), BrettPartie.Titel(s, n), $"{k.Anzahl} ×"))], SkT(i), id => BgTun(d, "Karte gewählt", x => x.AktivKarte = int.Parse(id)), 330));
        var rueck = _bgRueck.Contains(d.Id); var v = BrettZeichnen.Teil(b, s, i, rueck, 0, true); var mitte = BgS(BgBild("bg-karte-bild", "Vorschau " + s.Name, v, 420), SkHaken("bg-rueck", "Rückseite zeigen", rueck, an => ProgramRun(BrettKey, () => { if (an) _bgRueck.Add(d.Id); else _bgRueck.Remove(d.Id); }))); foreach (var w in v.Warnungen) mitte.Children.Add(P(w, K4Warn));
        var r = BgS(); if (i >= 0) { var k = s.Karten[i]; var w = BgR(); for (var n = 0; n < s.Spalten.Count; n++) { var m = n; w.Children.Add(BgF("bg-w-" + m, s.Spalten[m], k.Werte[m], t => BgSerie(d, s.Spalten[m], x => x.Karten[i].Werte[m] = t.Trim()), m == 1 ? 300 : 150, m == 1)); } w.Children.Add(BgF("bg-anzahl", "Anzahl", SkT(k.Anzahl), t => BgSerie(d, "Anzahl", x => x.Karten[i].Anzahl = SkGanz(t, "Anzahl")), 70)); r.Children.Add(H("Diese Karte")); r.Children.Add(w); }
        r.Children.Add(H("Serie")); r.Children.Add(BgR(BgF("bg-s-name", "Name", s.Name, t => BgSerie(d, "Name", x => x.Name = HausName(t)), 150), BgW("bg-s-form", "Form", Brettspiel.Formen, s.Form, t => BgSerie(d, "Form", x => x.Form = t), 110), BgMm("bg-s-b", "Breite", s.B, x => BgSerie(d, "Breite", q => q.B = x)), BgMm("bg-s-h", "Höhe", s.H, x => BgSerie(d, "Höhe", q => q.H = x)), BgMm("bg-s-ecke", "Ecken", s.Ecke, x => BgSerie(d, "Ecken", q => q.Ecke = x))));
        r.Children.Add(BgR(BgFarbe("bg-s-farbe", "Vorderseite", s.Farbe, x => BgSerie(d, "Farbe", q => q.Farbe = x)), BgFarbe("bg-s-rueck", "Rückseite", s.Rueckfarbe, x => BgSerie(d, "Farbe", q => q.Rueckfarbe = x)), BgF("bg-s-ruecktext", "Text hinten", s.Rueckseite, t => BgSerie(d, "Rückseite", x => x.Rueckseite = t.Trim()), 130), BgF("bg-s-rueckbild", "Symbol hinten", s.Ruecksymbol, t => BgSerie(d, "Rückseite", x => x.Ruecksymbol = t.Trim()), 110)));
        r.Children.Add(BgF("bg-s-spalten", "Spalten, mit Komma getrennt", string.Join(", ", s.Spalten), t => BgSerie(d, "Spalten", x => { var neu = t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(); var weg = x.Spalten.Where(a => !neu.Contains(a) && x.Karten.Any(k => Brettspiel.Wert(x, k, a).Length > 0)).ToList(); if (weg.Count > 0) _progMsg[BrettKey] = $"Spalte {string.Join(", ", weg)} mit Inhalt entfernt. Strg+Z holt sie zurück."; foreach (var k in x.Karten) k.Werte = [.. neu.Select(a => Brettspiel.Wert(x, k, a))]; x.Spalten = neu; }), 420)); if (s.Spalten.Contains("Wirkung")) r.Children.Add(P("Wirkung: " + string.Join(", ", Brettspiel.Wirkungen.Where(y => y.Id.Length > 0).Select(y => y.Id)) + ". Der Wert sagt, wie viel.")); r.Children.Add(P("Symbole: " + string.Join(", ", b.Symbole.Select(y => y.Name).Concat(BrettZeichnen.Symbole.Select(y => y.Name)))));
        var e = Math.Clamp(b.AktivElement, 0, Math.Max(0, s.Elemente.Count - 1)); var vo = BgR(); if (s.Elemente.Count > 0)
        {
            var q = s.Elemente[e]; void El(string l, Action<BrettElement> f) => BgSerie(d, l, x => f(x.Elemente[e])); vo.Children.Add(BgW("bg-e-wahl", "Teil der Vorlage", [.. s.Elemente.Select((x, n) => (SkT(n), $"{n + 1}. {(x.Art == "text" ? "Text" : x.Art == "symbol" ? "Symbol" : "Fläche")} {(x.Inhalt.Length > 14 ? x.Inhalt[..14] + "…" : x.Inhalt)}"))], SkT(e), t => BgTun(d, "Teil gewählt", x => x.AktivElement = int.Parse(t)), 190)); if (q.Art != "flaeche") vo.Children.Add(BgF("bg-e-inhalt", "Inhalt", q.Inhalt, t => El("Inhalt", x => x.Inhalt = t), 150));
            vo.Children.Add(BgMm("bg-e-x", "Links", q.X, t => El("Lage", x => x.X = t))); vo.Children.Add(BgMm("bg-e-y", "Oben", q.Y, t => El("Lage", x => x.Y = t))); vo.Children.Add(BgMm("bg-e-b", "Breite", q.B, t => El("Maß", x => x.B = t))); vo.Children.Add(BgMm("bg-e-h", "Höhe", q.H, t => El("Maß", x => x.H = t))); vo.Children.Add(BgFarbe("bg-e-farbe", "Farbe", q.Farbe, t => El("Farbe", x => x.Farbe = t)));
            if (q.Art == "text") { vo.Children.Add(BgF("bg-e-pt", "Schrift (Punkt)", HausText(q.Pt), t => El("Schrift", x => x.Pt = SkZahl(t, "Schrift")), 90)); vo.Children.Add(SkHaken("bg-e-fett", "Fett", q.Fett, an => ProgramRun(BrettKey, () => El("Fett", x => x.Fett = an)))); vo.Children.Add(SkHaken("bg-e-mitte", "Zentriert", q.Mitte, an => ProgramRun(BrettKey, () => El("Zentriert", x => x.Mitte = an)))); }
        }
        r.Children.Add(H("Vorlage")); r.Children.Add(vo); r.Children.Add(BgR([.. new[] { ("text", "Text dazu"), ("symbol", "Symbol dazu"), ("flaeche", "Fläche dazu") }.Select(a => GeldKnopf("bg-e-neu-" + a.Item1, a.Item2, () => ProgramRun(BrettKey, () => BgTun(d, a.Item2, x => { var t = BgDa(Brettspiel.Serie(x)); t.Elemente.Add(new() { Art = a.Item1, Inhalt = a.Item1 == "text" ? "Text" : a.Item1 == "symbol" ? "stern" : "", B = Math.Min(20, t.B - 10 > 1 ? t.B - 10 : 5), H = 10 }); x.AktivElement = t.Elemente.Count - 1; })))), GeldKnopf("bg-e-weg", "Teil entfernen", () => ProgramRun(BrettKey, () => BgTun(d, "Teil entfernt", x => { var t = BgDa(Brettspiel.Serie(x)); if (t.Elemente.Count == 0) throw new InvalidOperationException("Die Vorlage ist leer."); t.Elemente.RemoveAt(Math.Clamp(x.AktivElement, 0, t.Elemente.Count - 1)); x.AktivElement = 0; })))]));
        return SkSpalten("220,12,300,12,*", GeldKarte(li), GeldKarte(mitte), GeldKarte(r));
    }

    // ---------------- Regelheft ----------------

    Control BgRegeln(ProgramDocument d, BrettBuch b)
    {
        var i = b.Regelheft.Count == 0 ? -1 : Math.Clamp(b.AktivKapitel, 0, b.Regelheft.Count - 1); var l = Brettspiel.RegelLuecken(b); var li = BgS(H("Kapitel"), SkListe(BrettKey, "bg-kapitelliste", "Kapitel", [.. b.Regelheft.Select((k, n) => (SkT(n), k.Titel.Length > 0 ? k.Titel : "Ohne Titel", k.Text.Trim().Length == 0 ? "leer" : $"{k.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length} Wörter"))], SkT(i), id => BgTun(d, "Kapitel gewählt", x => x.AktivKapitel = int.Parse(id)), 400), GeldKnopf("bg-k-neu", "Nächstes Kapitel", () => ProgramRun(BrettKey, () => BgKapitel(d))));
        var r = BgS(BgR(BgF("bg-r-von", "Personen von", SkT(b.SpielerVon), t => BgTun(d, "Personen", x => x.SpielerVon = SkGanz(t, "Personen")), 90), BgF("bg-r-bis", "bis", SkT(b.SpielerBis), t => BgTun(d, "Personen", x => x.SpielerBis = SkGanz(t, "Personen")), 60), BgF("bg-r-minuten", "Minuten", SkT(b.Minuten), t => BgTun(d, "Dauer", x => x.Minuten = SkGanz(t, "Minuten")), 70), BgF("bg-r-alter", "Ab Jahren", SkT(b.Alter), t => BgTun(d, "Alter", x => x.Alter = SkGanz(t, "Alter")), 70)));
        if (i >= 0)
        {
            var k = b.Regelheft[i]; r.Children.Add(BgF("bg-k-titel", "Überschrift", k.Titel, t => BgTun(d, "Überschrift", x => x.Regelheft[i].Titel = t.Trim()), 320)); var erst = true; var t2 = new TextBox { Name = "bg-k-text", Text = k.Text, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 280, MaxHeight = 460, MaxLength = 20000, PlaceholderText = Brettspiel.Kapitel.First(x => x.Id == k.Art).Hilfe }; AutomationProperties.SetName(t2, "Regeltext");
            // Jede Taste steht sofort im Dokument, damit beim Wechseln oder Schließen nichts verloren geht; das Tippen ist zusammen ein Rückgängig-Schritt
            t2.TextChanged += (_, _) => { var neu = t2.Text ?? ""; if (neu == k.Text) return; k.Text = neu; void Setze(System.Text.Json.Nodes.JsonObject x) { var h = x[BgRegelheftFeld]!.AsArray()[i]!.AsObject(); h[BgTextFeld] = neu; } if (erst) { erst = false; d.Edit("Regeltext", Setze); } else d.EditMeta(_ => Setze(d.Data)); }; r.Children.Add(t2);
        }
        else r.Children.Add(P("Noch kein Kapitel. „Nächstes Kapitel“ legt die Pflichtteile der Reihe nach an.", null, Schrift.Text));
        r.Children.Add(HausZeile(l.Count == 0 ? "Das Regelheft ist vollständig." : l.Count == 1 ? "Eine Lücke:" : $"{l.Count} Lücken:", l.Count == 0 ? K4Good : K4Warn, "bg-luecken", true)); foreach (var x in l) r.Children.Add(P(x)); r.Children.Add(BgF("bg-notiz", "Private Notiz, kommt nicht ins Heft und nicht zur KI", b.Notiz, t => BgTun(d, "Notiz", x => x.Notiz = t), 420, true)); return SkSpalten("250,12,*", GeldKarte(li), GeldKarte(r));
    }
    static readonly string BgRegelheftFeld = Brettspiel.Json(new BrettBuch()).First(k => k.Key.Equals("Regelheft", StringComparison.OrdinalIgnoreCase)).Key, BgTextFeld = Trendo.Core.Business.BizJson.To(new BrettKapitel()).First(k => k.Key.Equals("Text", StringComparison.OrdinalIgnoreCase)).Key;

    // ---------------- Chancen ----------------

    Control BgChancen(ProgramDocument d, BrettBuch b)
    {
        var q = b.Frage; void F(string l, Action<BrettFrage> f) => BgTun(d, l, x => f(x.Frage)); var v = Wuerfel.Lesen(q.Wuerfel).Rechnen(); var bal = new BrettBalken { Name = "bg-verteilung", Height = 210, Werte = [.. v.Anzahl.Keys.Select(k => (SkT(k), v.Genau(k), 0d, 0d, k >= q.Mindestens))] }; AutomationProperties.SetName(bal, "Verteilung von " + q.Wuerfel);
        var w = BgS(H("Würfel"), BgR(BgF("bg-q-wuerfel", "Würfel", q.Wuerfel, t => F("Würfel", x => x.Wuerfel = t.Trim()), 160), BgF("bg-q-min", "Mindestens", SkT(q.Mindestens), t => F("Mindestens", x => x.Mindestens = SkGanz(t, "Mindestens")))), bal, HausZeile($"Mindestens {q.Mindestens}: {BgP(v.Mindestens(q.Mindestens))} · genau {q.Mindestens}: {BgP(v.Genau(q.Mindestens))}", null, "bg-q-ergebnis", true), P($"Mittelwert {BgZ(v.Mittel, "0.00")}, Streuung {BgZ(v.Streuung, "0.00")}. Beispiele: 2W6+1, 4W6b3 (beste drei), 1W{{0,1,1,2}} (eigene Seiten)."));
        var n = q.Ziehen; double M(int k) => Chance.Mindestens(q.Gesamt, q.Treffer, n, k, q.Zurueck); var s = BgS(H("Beutel und Kartenstapel"), BgR(BgF("bg-q-gesamt", "Teile insgesamt", SkT(q.Gesamt), t => F("Inhalt", x => x.Gesamt = SkGanz(t, "Teile")), 110), BgF("bg-q-treffer", "davon Treffer", SkT(q.Treffer), t => F("Treffer", x => x.Treffer = SkGanz(t, "Treffer")), 100), BgF("bg-q-ziehen", "Ziehen", SkT(q.Ziehen), t => F("Ziehen", x => x.Ziehen = SkGanz(t, "Ziehen"))), BgF("bg-q-gut", "Mindestens Treffer", SkT(q.Gut), t => F("Treffer", x => x.Gut = SkGanz(t, "Treffer")), 130), SkHaken("bg-q-zurueck", "Nach jedem Zug zurücklegen", q.Zurueck, an => ProgramRun(BrettKey, () => F("Zurücklegen", x => x.Zurueck = an)))));
        s.Children.Add(HausZeile($"Mindestens {(q.Gut == 1 ? "1 Treffer" : q.Gut + " Treffer")}: {BgP(M(q.Gut))}", null, "bg-q-stapel", true)); s.Children.Add(P(q.Treffer == 0 ? "Ohne Treffer im Beutel kommt nie einer." : $"Der erste Treffer kommt im Schnitt beim {BgZ(Chance.BisTreffer(q.Gesamt, q.Treffer, q.Zurueck), "0.##")}. Zug.")); var bis = Math.Min(Math.Min(n, q.Zurueck ? n : q.Treffer), 12); var ba = new BrettBalken { Name = "bg-stapel", Height = 190, Werte = [.. Enumerable.Range(0, bis + 1).Select(k => (SkT(k), Chance.Genau(q.Gesamt, q.Treffer, n, k, q.Zurueck), 0d, 0d, k >= q.Gut))] }; AutomationProperties.SetName(ba, "Anzahl Treffer"); s.Children.Add(ba); s.Children.Add(P("Balken: genau so viele Treffer."));
        var f2 = BgS(H("So rechnet Trendo")); foreach (var x in Brettspiel.Quellen) f2.Children.Add(P($"{x.Was}: {x.Wert} ({x.Quelle}, {x.Stand})")); return BgS(SkSpalten("*,12,*", GeldKarte(w), GeldKarte(s)), GeldKarte(f2));
    }

    // ---------------- Testpartie ----------------

    Control BgPartie(ProgramDocument d, BrettBuch b)
    {
        var namen = BgF("bg-g-namen", "Wer spielt? Namen mit Komma", string.Join(", ", b.Partie.Spieler), t => { BgTun(d, "Mitspielende", x => { var l = t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList(); if (l.Count < 2) throw new InvalidOperationException("Eine Partie braucht mindestens zwei Namen."); if (l.Count != x.Partie.Spieler.Count) x.Partie.Zuege.Clear(); x.Partie.Spieler = l; }); }, 240); if (b.Partie.Spieler.Count < 2) return GeldKarte(BgS(namen, P("Trag Namen ein oder starte gleich. Alle spielen an diesem PC.", null, Schrift.Text), GeldKnopf("bg-g-start", "Neue Testpartie", () => ProgramRun(BrettKey, () => BgPartieStart(d)))));
        var p = BrettPartie.Stand(b); var v = BrettZeichnen.Plan(b); var m = b.Plan.Mass; var sym = BrettZeichnen.Symbol(b, "figur")!;
        foreach (var g in Enumerable.Range(0, p.Spieler).Where(i => p.Ort[i].Length > 0).GroupBy(i => p.Ort[i])) { var f = b.Plan.Felder.First(x => x.Id == g.Key); var l = g.ToList(); var gr = m * 0.29; for (var k = 0; k < l.Count; k++) { var x = f.X + (k - (l.Count - 1) / 2.0) * m * Math.Min(0.23, 0.8 / l.Count) - gr / 2; var y = f.Y + m * 0.19; // eine Reihe unter dem Feldtext, damit er lesbar bleibt
            v.Formen.Add(new BrettFlaeche([.. sym.Select(r => (IReadOnlyList<(double X, double Y)>)[.. r.Select(q => (x + q.X * gr / 100, y + q.Y * gr / 100))])], BgFiguren[l[k]], "#FFFFFF", 0.4)); } }
        var c = BgBild("bg-partie-plan", "Spielplan der Testpartie, Klick setzt die Figur", v); c.Focusable = true; c.Zelle = m; c.Zellen = []; c.Marke = _bgMarke.GetValueOrDefault(d.Id, (b.Plan.B / 2, b.Plan.H / 2)); c.MarkeNeu = x => _bgMarke[d.Id] = x; c.Klick = (x, y, _) => ProgramRun(BrettKey, () => { if (Brettspiel.FeldBei(b.Plan, x, y) is { } f) BgZug(d, "setzen", f.Id); });
        var r = BgS(namen, HausZeile(p.Vorbei ? p.Sieger.Count == 1 ? $"{b.Partie.Spieler[p.Sieger[0]]} hat gewonnen" : "Gleichstand" : $"{b.Partie.Spieler[p.Dran]} ist dran, Runde {p.Runde}", p.Vorbei ? K4Good : null, "bg-g-dran", true));
        for (var i = 0; i < p.Spieler; i++) r.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Background = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(BgFiguren[i])), BorderBrush = Brushes.White, BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center }, HausZeile($"{b.Partie.Spieler[i]}: {(p.Nr[i] > 0 ? "Feld " + p.Nr[i] : p.Ort[i].Length > 0 ? "abseits der Strecke" : "neben dem Start")}, {(p.Punkte[i] == 1 ? "1 Punkt" : p.Punkte[i] + " Punkte")}{(p.Hand[i].Count > 0 ? $", {p.Hand[i].Count} auf der Hand" : "")}") } });
        if (!p.Vorbei)
        {
            r.Children.Add(BgR(GeldKnopf("bg-g-wurf", $"Würfeln ({b.Regeln.Wuerfel})", () => ProgramRun(BrettKey, () => BgZug(d, "wurf")), "Würfeln, ziehen und Feld ausführen"), GeldKnopf("bg-g-weiter", "Zug beenden", () => ProgramRun(BrettKey, () => BgZug(d, "weiter"))))); r.Children.Add(BgR(GeldKnopf("bg-g-plus", "+1 Punkt", () => ProgramRun(BrettKey, () => BgZug(d, "punkte", "", 1))), GeldKnopf("bg-g-minus", "−1 Punkt", () => ProgramRun(BrettKey, () => BgZug(d, "punkte", "", -1)))));
            if (Brettspiel.Serie(b) is { } s) { r.Children.Add(BgW("bg-g-stapel", "Stapel oder Beutel", [.. b.Serien.Select(x => (x.Id, $"{x.Name} ({p.Uebrig(x.Id)})"))], s.Id, id => BgTun(d, "Stapel gewählt", x => x.AktivSerie = id), 200)); r.Children.Add(GeldKnopf("bg-g-ziehen", "Auf die Hand ziehen", () => ProgramRun(BrettKey, () => BgZug(d, "ziehen", s.Id)))); }
            if (p.Hand[p.Dran].Count > 0)
            {
                var auf = _bgHand.Contains(d.Id); r.Children.Add(SkHaken("bg-g-hand", $"Hand von {b.Partie.Spieler[p.Dran]} aufdecken", auf, an => ProgramRun(BrettKey, () => { if (an) _bgHand.Add(d.Id); else _bgHand.Remove(d.Id); }))); if (auf) r.Children.Add(BgW("bg-g-legen", "Karte ablegen", [.. p.Hand[p.Dran].Select((k, i) => (SkT(i), BrettPartie.Titel(b.Serien.First(x => x.Id == k.Serie), k.Zeile)))], "", i => BgZug(d, "legen", "", int.Parse(i)), 200));
            }
        }
        r.Children.Add(BgR(GeldKnopf("bg-g-zurueck", "Zug zurück", () => ProgramRun(BrettKey, () => BgZurueck(d))), GeldKnopf("bg-g-neu", "Neue Partie", () => ProgramRun(BrettKey, () => BgPartieStart(d))))); r.Children.Add(H("Zugprotokoll")); var pl = new ListBox { Name = "bg-protokoll", MaxHeight = 190, Background = Brushes.Transparent, Padding = new Thickness(0), ItemsSource = p.Protokoll.AsEnumerable().Reverse().Select((t, i) => new TextBlock { Text = $"{p.Protokoll.Count - i}. {t}", TextWrapping = TextWrapping.Wrap }).ToList() }; ScrollViewer.SetHorizontalScrollBarVisibility(pl, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); AutomationProperties.SetName(pl, "Zugprotokoll, neueste oben"); r.Children.Add(pl); return SkSpalten("*,12,300", GeldKarte(BgS(c, P("Klick auf ein Feld setzt die Figur der Person, die dran ist."))), GeldKarte(r));
    }

    // ---------------- Simulation ----------------

    Control BgSimulation(ProgramDocument d, BrettBuch b)
    {
        var g = b.Regeln; void R(string l, Action<BrettRegeln> f) => BgTun(d, l, x => f(x.Regeln)); Control H2(string n, string l, bool an, Action<BrettRegeln, bool> f) => SkHaken(n, l, an, v => ProgramRun(BrettKey, () => R(l, x => f(x, v))));
        var li = BgS(H("Regeln als Bausteine"), BgW("bg-b-ende", "Wer gewinnt?", Brettspiel.Enden, g.Ende, v => R("Ende", x => x.Ende = v), 320), BgR(BgF("bg-b-wuerfel", "Würfel je Zug", g.Wuerfel, t => R("Würfel", x => x.Wuerfel = t.Trim()), 110)));
        if (g.Ende == "punkte") li.Children.Add(BgF("bg-b-punkte", "Punkte zum Sieg", SkT(g.Punkte), t => R("Punkte", x => x.Punkte = SkGanz(t, "Punkte")), 110)); if (g.Ende == "runden") li.Children.Add(BgF("bg-b-runden", "Runden", SkT(g.Runden), t => R("Runden", x => x.Runden = SkGanz(t, "Runden"))));
        li.Children.Add(H2("bg-b-genau", "Das Ziel muss genau getroffen werden", g.Genau, (x, v) => x.Genau = v)); li.Children.Add(H2("bg-b-schlagen", "Besetztes Feld: die andere Figur geht zurück", g.Schlagen, (x, v) => x.Schlagen = v)); li.Children.Add(H2("bg-b-nochmal", "Höchster Wurf: noch einmal würfeln", g.Nochmal, (x, v) => x.Nochmal = v)); li.Children.Add(BgW("bg-b-karten", "Ereigniskarten", [("", "keine"), .. b.Serien.Select(s => (s.Id, s.Name))], g.Kartenserie, v => R("Ereigniskarten", x => x.Kartenserie = v), 220));
        li.Children.Add(BgF("bg-b-frei", "Andere Regeln, eine je Zeile", g.Freitext, t => R("Andere Regeln", x => x.Freitext = t), 320, true)); li.Children.Add(H("Rechnen")); li.Children.Add(BgR(BgF("bg-b-spieler", "Personen", SkT(b.Frage.Spieler), t => BgTun(d, "Personen", x => x.Frage.Spieler = SkGanz(t, "Personen")), 70), BgF("bg-b-partien", "Partien", SkT(b.Frage.Partien), t => BgTun(d, "Partien", x => x.Frage.Partien = SkGanz(t, "Partien"))), BgF("bg-b-saat", "Saat", SkT(b.Frage.Saat), t => BgTun(d, "Saat", x => x.Frage.Saat = SkGanz(t, "Saat")), 70), BgF("bg-b-sek", "Sekunden je Zug", HausText(g.Sekunden), t => R("Sekunden", x => x.Sekunden = SkZahl(t, "Sekunden")), 110))); li.Children.Add(GeldKnopf("bg-b-los", "Partien simulieren", () => _ = BgSimulieren(d)));
        var r = BgS(H("Ergebnis")); if (BgErgebnis(d) is { } s)
        {
            var bal = new BrettBalken { Name = "bg-siege", Height = 230, Werte = [.. s.Plaetze.Select((p, i) => ($"Platz {i + 1}", p.Anteil, p.Von, p.Bis, true))] }; AutomationProperties.SetName(bal, "Siegchance je Sitzplatz"); r.Children.Add(P("Siegchance nach Sitzreihenfolge, Platz 1 beginnt. Der Strich zeigt den 95-%-Bereich.")); r.Children.Add(bal); foreach (var (p, i) in s.Plaetze.Select((p, i) => (p, i))) r.Children.Add(HausZeile($"Platz {i + 1}: {BgP(p.Anteil)} (zwischen {BgP(p.Von)} und {BgP(p.Bis)})", null, "bg-platz-" + i));
            r.Children.Add(HausZeile($"Schluss: im Mittel in Runde {BgZ(s.Runden)}, Streuung {BgZ(s.Streuung)}, Median {BgZ(s.Median, "0.#")}", null, "bg-dauer", true)); r.Children.Add(P($"9 von 10 Partien enden in Runde {BgZ(s.Fruehe, "0")} bis {BgZ(s.Spaete, "0")}. Geschätzt {BgZ(s.Minuten, "0")} Minuten: gezählt sind nur gespielte Züge, je {HausText(g.Sekunden)} Sekunden.")); if (s.Gleichstand > 0) r.Children.Add(P($"Gleichstand: {BgP((double)s.Gleichstand / s.Partien)} der Partien.")); if (s.Offen > 0) r.Children.Add(HausZeile($"{BgP((double)s.Offen / s.Partien)} der Partien hatten nach {BrettPartie.RundenGrenze} Runden kein Ende.", K4Bad, "bg-offen"));
        }
        else r.Children.Add(P("Noch nicht gerechnet. Gleiche Saat ergibt immer dasselbe Ergebnis.", null, Schrift.Text));
        var n = BrettPartie.NichtSimuliert(b); r.Children.Add(H("Das rechnet die Simulation nicht")); r.Children.Add(P(n.Count == 0 ? "Alle eingetragenen Regeln sind enthalten." : "Diese Punkte fehlen im Ergebnis:")); foreach (var x in n) r.Children.Add(HausZeile(x, K4Warn)); return SkSpalten("370,12,*", GeldKarte(li), GeldKarte(r));
    }

    // ---------------- Druck, Schachtel, 3D ----------------

    Control BgPapier(ProgramDocument d, BrettBuch b) => BgW("bg-d-papier", "Papier", [.. BrettDruck.Papiere.Select(p => (p.Key, p.Value.Name))], b.Druck.Papier, v => BgTun(d, "Papier", x => x.Druck.Papier = v), 80);

    Control BgDruck(ProgramDocument d, BrettBuch b)
    {
        if (Brettspiel.Serie(b) is not { } s) return P("Noch nichts zu drucken. Leg Karten, Plättchen oder Marker an.", null, Schrift.Text); var li = BgS(H("Druckbogen"), BgW("bg-d-serie", "Serie", [.. b.Serien.Select(x => (x.Id, x.Name))], s.Id, id => BgTun(d, "Serie gewählt", x => { x.AktivSerie = id; x.AktivKarte = 0; }), 220), BgR(BgPapier(d, b), BgMm("bg-d-be", "Beschnitt", b.Druck.Beschnitt, x => BgTun(d, "Beschnitt", q => q.Druck.Beschnitt = x), 90)), SkHaken("bg-d-rueck", "Rückseiten mitdrucken", b.Druck.Rueckseiten, an => ProgramRun(BrettKey, () => BgTun(d, "Rückseiten", x => x.Druck.Rueckseiten = an))));
        if (b.Druck.Rueckseiten) li.Children.Add(BgW("bg-d-duplex", "Im Druckdialog: wenden über", [("lang", "lange Kante"), ("kurz", "kurze Kante")], b.Druck.Duplex, v => BgTun(d, "Duplex", x => x.Druck.Duplex = v), 160)); List<BrettDruck.Seite> l; try { l = BrettDruck.Bogen(b, s); } catch (InvalidOperationException e) { li.Children.Add(P(e.Message, K4Warn)); return SkSpalten("270,12,*", GeldKarte(li), P("")); }
        var g = BrettDruck.Raster(b.Druck.Papier, s.B, s.H, b.Druck.Beschnitt); var blatt = b.Druck.Rueckseiten ? l.Count / 2 : l.Count; li.Children.Add(HausZeile($"{(g.Anzahl == 1 ? "1 Teil" : g.Anzahl + " Teile")} je Blatt, {(blatt == 1 ? "1 Blatt" : blatt + " Blätter")}", null, "bg-d-info", true)); li.Children.Add(P("Druck mit 100 % ohne Anpassen. Die Linie unten muss 100 mm lang sein.")); if (b.Druck.Beschnitt == 0) li.Children.Add(P("Ohne Beschnitt liegen die Karten Kante an Kante, ein Schnitt trennt zwei.")); foreach (var w in l[0].Bild.Warnungen.Take(5)) li.Children.Add(P(w, K4Warn));
        var i = Math.Clamp(_bgSeite.GetValueOrDefault(d.Id), 0, l.Count - 1); void Seite(int n) => ProgramRun(BrettKey, () => _bgSeite[d.Id] = Math.Clamp(n, 0, l.Count - 1)); return SkSpalten("270,12,*", GeldKarte(li), GeldKarte(BgS(BgR(GeldKnopf("bg-d-vor", "Vorige Seite", () => Seite(i - 1)), GeldKnopf("bg-d-nach", "Nächste Seite", () => Seite(i + 1)), HausZeile($"Seite {i + 1} von {l.Count}{(b.Druck.Rueckseiten ? i % 2 == 0 ? ", Vorderseite" : ", Rückseite" : "")}", null, "bg-d-seite")), BgBild("bg-bogen", "Druckbogen", l[i].Bild, 640, true))));
    }

    Control BgSchachtel(ProgramDocument d, BrettBuch b)
    {
        var c = b.Schachtel; void S(string l, Action<BrettSchachtel> f) => BgTun(d, l, x => f(x.Schachtel)); var falt = c.Art == "falt"; var n = BrettDruck.Schachtel(c); var li = BgS(H("Schachtel"), BgW("bg-c-art", "Art", [("stuelp", "Boden mit Deckel"), ("falt", "Kartenschachtel")], c.Art, v => S("Art", x => x.Art = v)), BgR(BgMm("bg-c-l", falt ? "Breite innen" : "Länge innen", c.L, v => S("Maß", x => x.L = v), 130), BgMm("bg-c-b", falt ? "Tiefe innen" : "Breite innen", c.B, v => S("Maß", x => x.B = v), 130), BgMm("bg-c-h", "Höhe innen", c.H, v => S("Maß", x => x.H = v), 130), BgMm("bg-c-d", "Pappe", c.Dicke, v => S("Pappe", x => x.Dicke = v), 90)));
        if (!falt) li.Children.Add(BgMm("bg-c-deckel", "Deckelhöhe", c.Deckel, v => S("Deckel", x => x.Deckel = v), 110)); if (Brettspiel.Serie(b) is { } s) li.Children.Add(GeldKnopf("bg-c-serie", $"Maß für „{(s.Name.Length > 18 ? s.Name[..18] + "…" : s.Name)}“", () => ProgramRun(BrettKey, () => BgTun(d, "Schachtel", x => BrettDruck.AusSerie(x, Brettspiel.Serie(x)!))), "2 mm Luft, 0,3 mm je Karte")); li.Children.Add(P("Schwarz schneiden, rot gestrichelt falten. Der Deckel hat 0,5 mm Luft je Seite."));
        var r = BgR(); foreach (var (name, v) in n) r.Children.Add(new StackPanel { Margin = new Thickness(0, 0, 20, 8), Spacing = 4, Children = { HausZeile($"{name}: Zuschnitt {Brettspiel.Mm(v.B)} × {Brettspiel.Mm(v.H)} mm", null, null, true), new Border { Width = 430, Child = BgBild("bg-netz-" + name.ToLowerInvariant(), name, v, 480) } } }); return SkSpalten("300,12,*", GeldKarte(li), GeldKarte(r));
    }

    Control BgTeile(ProgramDocument d, BrettBuch b)
    {
        var t = b.Teil; void T(string l, Action<BrettTeil> f) => BgTun(d, l, x => f(x.Teil)); var li = BgS(H("3D-Teil"), BgW("bg-t-art", "Teil", BrettTeile.Arten, t.Art, v => T("Teil", x => { x.Art = v; (x.H, x.B, x.Wand) = v switch { "kegel" => (28, 16, 1.6), "turm" => (30, 18, 1.6), "scheibe" => (4, 20, 1.6), "fuss" => (8, 20, 0.8), _ => (25, 16, 1.6) }; }), 210)); var r = BgR(BgMm("bg-t-h", "Höhe", t.H, v => T("Höhe", x => x.H = v)));
        if (t.Art == "einsatz") foreach (var x in new[] { BgMm("bg-t-l", "Länge", t.L, v => T("Länge", x => x.L = v)), BgMm("bg-t-t", "Breite", t.T, v => T("Breite", x => x.T = v)), BgMm("bg-t-wand", "Wand", t.Wand, v => T("Wand", x => x.Wand = v)), BgF("bg-t-sp", "Fächer längs", SkT(t.Spalten), v => T("Fächer", x => x.Spalten = SkGanz(v, "Fächer")), 100), BgF("bg-t-re", "Fächer quer", SkT(t.Reihen), v => T("Fächer", x => x.Reihen = SkGanz(v, "Fächer")), 100) }) r.Children.Add(x); else r.Children.Add(BgMm("bg-t-b", "Durchmesser", t.B, v => T("Durchmesser", x => x.B = v), 120)); if (t.Art == "fuss") r.Children.Add(BgMm("bg-t-schlitz", "Schlitz", t.Wand, v => T("Schlitz", x => x.Wand = v)));
        li.Children.Add(r); var k = BrettTeile.Bauen(t); li.Children.Add(HausZeile($"Volumen {BgZ(k.Volume() / 1000, "0.0")} cm³, bei PLA massiv etwa {BgZ(k.Volume() / 1000 * 1.24, "0")} g", null, "bg-t-info")); li.Children.Add(GeldKnopf("bg-t-druck", "An den 3D-Druck geben", () => ProgramRun(BrettKey, () => BgDrucken3d(d)), "Speichert 3MF und öffnet die Seite 3D-Druck")); li.Children.Add(P("Figuren stehen auf der flachen Seite und drucken ohne Stützen unter dem Fuß. Den Kopf prüft die Seite 3D-Druck."));
        var m = new MeshView { Name = "bg-3d", Model = CadExport.ToMesh([("#C9B37A", k)]), Height = 480 }; AutomationProperties.SetName(m, "3D-Ansicht"); return SkSpalten("300,12,*", GeldKarte(li), GeldKarte(m));
    }
}
