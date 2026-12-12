using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Trendo.Core.Entwickeln.Addon;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a: Ansichten von „Plugins &amp; Add-ons bauen“.</summary>
public partial class MainWindow
{
    Control AdF(string n, string label, string wert, Action<string> set, double w = 130) => GeldBeschriftet(label, GeldFeld(AddonKey, n, wert, label, set, w));

    Control AdWorkspace(ProgramDocument d)
    {
        var b = AdBuchVon(d); var root = new StackPanel { Name = "ad-work", [WorkSurface.KindProperty] = "Programm und Angaben, Befehle aus Bausteinen, Einstellungen, Code und echte Probe (wie Yeoman, Blender Extensions)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(AddonKey, "ad", Addonbuch.Ansichten, b.Ansicht, a => AdZeige(d, a)));
        if (EwFremd(d, AddonKey, "ad", "unter „Code“") is { } fremd) root.Children.Add(fremd); if (DdFortschritt(AddonKey, "ad") is { } fort) root.Children.Add(fort);
        try { root.Children.Add(b.Ansicht switch { "befehle" => AdBefehleSicht(d, b), "einstellungen" => AdEinstellungenSicht(d, b), "code" => AdCodeSicht(d, b), "pruefung" => AdPruefungSicht(d, b), _ => AdAngabenSicht(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "ad-fehler")); }
        return root;
    }

    Control AdAngabenSicht(ProgramDocument d, AdBuch b)
    {
        void T(string l, Action<AdBuch> f) => AdTun(d, l, f); var z = Addonbuch.Ziel(b);
        var a = BgS(H("Programm"), BgR(SkWahl(AddonKey, "ad-ziel", "Für welches Programm?", [.. Addonbuch.Ziele.Select(x => (x.Id, x.Name))], b.Ziel, t => AdZiel(d, t), 170), AdF("ad-ab", $"Läuft ab {z.Name}", b.Ab, t => T("Kleinste Version", x => x.Ab = t.Trim()), 90)));
        if (b.Ziel == "blender") ((Panel)a.Children[1]).Children.Add(AdF("ad-bis", "Nicht mehr ab (leer = offen)", b.Bis, t => T("Größte Version", x => x.Bis = t.Trim()), 90));
        var k = BgS(H("Angaben"), BgR(AdF("ad-name", "Name", b.Name, t => T("Name", x => { var alt = Addonbuch.KennungAus(x); x.Name = t.Trim(); if (x.Kennung.Length == 0 || x.Kennung == alt) x.Kennung = Addonbuch.KennungAus(x); }), 220), AdF("ad-version", "Version", b.Version, t => T("Version", x => x.Version = t.Trim()), 80), AdF("ad-autor", "Von wem?", b.Autor, t => T("Autor", x => x.Autor = t.Trim()), 190), AdF("ad-satz", "Was macht es? Ein Satz", b.Satz, t => T("Beschreibung", x => x.Satz = t.Trim()), 420)),
            BgR(SkWahl(AddonKey, "ad-lizenz", "Lizenz", Addonbuch.Lizenzen, b.Lizenz, t => T("Lizenz", x => x.Lizenz = t), 170), AdF("ad-webseite", "Webseite (freiwillig)", b.Webseite, t => T("Webseite", x => x.Webseite = t.Trim()), 260), AdF("ad-kennung", "Kennung, bleibt in jeder Version gleich", b.Kennung, t => T("Kennung", x => x.Kennung = t.Trim()), 260)));
        var v = BgS(H("So sieht es aus"), P(z.Knopf, null, Schrift.Text)); var kn = b.Befehle.Where(x => x.Knopf).ToList(); if (kn.Count == 0) v.Children.Add(P("Noch kein sichtbarer Befehl.")); else foreach (var x in kn.Take(12)) v.Children.Add(HausZeile(x.Name + (x.Taste.Length > 0 && b.Ziel != "obsidian" ? "   " + x.Taste : ""), null, "ad-schau-" + x.Id)); if (kn.Count > 12) v.Children.Add(P($"und {kn.Count - 12} weitere"));
        v.Children.Add(H("So kommt es ins Programm")); v.Children.Add(P(z.Einbau, null, Schrift.Text)); return SkSpalten("3*,12,2*", BgS(GeldKarte(a), GeldKarte(k)), GeldKarte(v));
    }

    Control AdBefehleSicht(ProgramDocument d, AdBuch b)
    {
        var z = Addonbuch.Ziel(b); var x = b.Befehle.FirstOrDefault(y => y.Id == b.AktivBefehl); string Was(AdBefehl y) => y.Baustein == Addonbuch.Code ? "Eigener Code" : Addonbuch.Baustein(b, y.Baustein)!.Name; var l = BgS(H("Befehle")); if (b.Befehle.Count == 0) l.Children.Add(P("Noch keine. Wähl unten einen Baustein.", null, Schrift.Text)); else l.Children.Add(SkListe(AddonKey, "ad-befehle", "Befehle", [.. b.Befehle.Select(y => (y.Id, y.Name, string.Join(", ", new[] { Was(y) == y.Name ? "" : Was(y), y.Taste }.Where(t => t.Length > 0))))], x?.Id ?? "", id => AdTun(d, "Befehl gewählt", y => y.AktivBefehl = id), 340));
        l.Children.Add(SkWahl(AddonKey, "ad-dazu", "Befehl dazu", [("", "Baustein wählen …"), .. z.Bausteine.Select(y => (y.Id, y.Name)), (Addonbuch.Code, "Eigener Code")], "", t => { if (t.Length > 0) AdNeuerBefehl(d, t); }, 230)); if (x is null) return SkSpalten("270,12,*", GeldKarte(l), GeldKarte(P("Wähl links einen Befehl oder leg einen an.", null, Schrift.Text)));
        void T(string n, Action<AdBefehl> f) => AdTun(d, n, y => f(AdB(y))); var v = Addonbuch.Baustein(b, x.Baustein); var r = BgS(H(Was(x))); if (v is not null) r.Children.Add(P(v.Hilfe, null, Schrift.Text)); r.Children.Add(BgR(AdF("ad-b-name", "Name im Programm", x.Name, t => T("Befehlsname", y => y.Name = t.Trim()), 240), AdF("ad-b-taste", "Taste, zum Beispiel Strg+Alt+T", x.Taste, t => T("Taste", y => y.Taste = t.Trim()), 170), SkHaken("ad-b-knopf", "Sichtbar: " + z.Knopf, x.Knopf, an => ProgramRun(AddonKey, () => T("Knopf", y => y.Knopf = an)))));
        if (v is null) { var i = b.Befehle.IndexOf(x); r.Children.Add(EwText(d, "ad-b-code", $"{z.Sprache}-Code", x.Code, (o, t) => o["befehle"]![i]!["code"] = t, 260, 60_000, code: true)); r.Children.Add(P("Eigener Code darf im Programm alles, was du auch darfst. Claude kann dein Add-on hier ausprobieren. Einem Add-on von einem anderen PC vertraust nur du selbst.")); }
        else if (v.Felder.Length > 0)
        {
            var w = BgR(); foreach (var f in v.Felder) { var wert = x.Werte.GetValueOrDefault(f.Id) ?? ""; if (f.Typ == "wahl" && f.Wahl!.Contains(wert)) w.Children.Add(SkWahl(AddonKey, "ad-w-" + f.Id, f.Name, [.. f.Wahl!.Select(y => (y, y))], wert, t => T(f.Name, y => y.Werte[f.Id] = t), 150)); else if (f.Id == "text") { var i = b.Befehle.IndexOf(x); r.Children.Add(EwText(d, "ad-w-text", f.Name, wert, (o, t) => o["befehle"]![i]!["werte"]!["text"] = t, 90, 2000)); } else w.Children.Add(AdF("ad-w-" + f.Id, f.Name, wert, t => T(f.Name, y => y.Werte[f.Id] = t.Trim()), f.Typ == "text" ? 200 : 120)); }
            r.Children.Add(w); if (b.Einstellungen.Count > 0) r.Children.Add(P("Statt eines festen Werts geht auch eine Einstellung: " + string.Join(", ", b.Einstellungen.Take(8).Select(e => "{" + e.Id + "}"))));
        }
        r.Children.Add(BgR(GeldKnopf("ad-b-weg", "Befehl entfernen", () => ProgramRun(AddonKey, () => AdBefehlWeg(d))))); foreach (var p in Addonbuch.Pruefen(b).Where(p => p.Ansicht == "befehle" && p.Teil == x.Id).Take(4)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return SkSpalten("270,12,*", GeldKarte(l), GeldKarte(r));
    }

    Control AdEinstellungenSicht(ProgramDocument d, AdBuch b)
    {
        var e = b.Einstellungen.FirstOrDefault(x => x.Id == b.AktivTeil); void T(string n, Action<AdEinstellung> f) => AdTun(d, n, y => f(AdE(y))); var l = BgS(H("Einstellungen")); if (b.Einstellungen.Count == 0) l.Children.Add(P("Noch keine. Einstellungen sind Werte, die Nutzer selbst ändern.", null, Schrift.Text)); else l.Children.Add(SkListe(AddonKey, "ad-einst", "Einstellungen", [.. b.Einstellungen.Select(x => (x.Id, x.Name, "{" + x.Id + "}, " + Addonbuch.Typen.First(t => t.Id == x.Typ).Name))], e?.Id ?? "", id => AdTun(d, "Einstellung gewählt", x => x.AktivTeil = id), 340));
        l.Children.Add(BgR(GeldKnopf("ad-b-einstellung", "Einstellung dazu", () => ProgramRun(AddonKey, () => AdNeueEinstellung(d))))); if (e is null) return SkSpalten("270,12,*", GeldKarte(l), GeldKarte(P("Wähl links eine Einstellung oder leg eine an.", null, Schrift.Text)));
        void Neu(string t) => AdTun(d, "Name der Einstellung", y => { var x = AdE(y); x.Name = t.Trim(); if (y.Befehle.Any(c => c.Code.Contains(x.Id, StringComparison.Ordinal) || c.Werte.Values.Any(w => w.Contains("{" + x.Id + "}", StringComparison.Ordinal)))) return; x.Id = ""; x.Id = Addonbuch.NeueId(x.Name, y.Einstellungen.Select(c => c.Id), "wert"); y.AktivTeil = x.Id; });
        var r = BgS(H("{" + e.Id + "}"), BgR(AdF("ad-e-name", "Name", e.Name, Neu, 220), SkWahl(AddonKey, "ad-e-typ", "Art", Addonbuch.Typen, e.Typ, t => T("Art", x => { x.Typ = t; if (t == "zahl" && !Addonbuch.Zahl(x.Wert, out _)) x.Wert = "1"; if (t == "schalter") x.Wert = "ja"; if (t == "wahl") { x.Wahl = ["eins", "zwei"]; x.Wert = "eins"; } else x.Wahl = []; }), 140)));
        if (e.Typ == "schalter") r.Children.Add(SkHaken("ad-e-an", "Am Anfang an", e.Wert == "ja", an => ProgramRun(AddonKey, () => T("Vorgabe", x => x.Wert = an ? "ja" : "nein")))); else if (e.Typ == "wahl") { r.Children.Add(BgR(AdF("ad-e-wahl", "Auswahl, mit Komma getrennt", string.Join(", ", e.Wahl), t => T("Auswahl", x => { x.Wahl = [.. t.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Distinct()]; if (!x.Wahl.Contains(x.Wert)) x.Wert = x.Wahl.FirstOrDefault() ?? ""; }), 280))); if (e.Wahl.Contains(e.Wert)) r.Children.Add(SkWahl(AddonKey, "ad-e-vorgabe", "Am Anfang gilt", [.. e.Wahl.Select(x => (x, x))], e.Wert, t => T("Vorgabe", x => x.Wert = t), 170)); } else r.Children.Add(AdF("ad-e-wert", "Am Anfang gilt", e.Wert, t => T("Vorgabe", x => x.Wert = t), 220));
        r.Children.Add(P($"Im Feld eines Befehls schreibst du {{{e.Id}}}, im eigenen Code einstellung(\"{e.Id}\").")); r.Children.Add(BgR(GeldKnopf("ad-e-weg", "Einstellung entfernen", () => ProgramRun(AddonKey, () => AdEinstellungWeg(d))))); foreach (var p in Addonbuch.Pruefen(b).Where(p => p.Ansicht == "einstellungen" && p.Teil == e.Id).Take(4)) r.Children.Add(HausZeile(p.Text, p.Fehler ? K4Bad : K4Warn)); return SkSpalten("270,12,*", GeldKarte(l), GeldKarte(r));
    }

    Control AdCodeSicht(ProgramDocument d, AdBuch b)
    {
        // Auch bei einem unfertigen oder fremden Add-on soll der eigene Code sichtbar sein, bevor jemand vertraut
        Dictionary<string, string> l; var f = Addonbuch.Pruefen(b).FirstOrDefault(x => x.Fehler); if (f is null) l = AddonCode.Dateien(b); else l = b.Befehle.Where(x => x.Baustein == Addonbuch.Code).ToDictionary(x => $"eigen_{x.Id}{Addonbuch.Ziel(b).Endung}", x => x.Code);
        var r = BgS(); if (f is not null) r.Children.Add(HausZeile("Noch nicht fertig: " + f.Text, K4Warn, "ad-unfertig")); if (l.Count == 0) return GeldKarte(r); var an = l.ContainsKey(b.AktivDatei) ? b.AktivDatei : l.Keys.OrderByDescending(x => x.StartsWith("eigen_", StringComparison.Ordinal)).First();
        r.Children.Add(SkSpalten("270,12,*", BgS(H("Dateien"), SkListe(AddonKey, "ad-dateien", "Dateien", [.. l.Select(x => (x.Key, x.Key, $"{x.Value.Count(c => c == '\n')} Zeilen"))], an, id => AdTun(d, "Datei gewählt", x => x.AktivDatei = id), 420)), BgS(H(an), EwLesen("ad-quelle", "Inhalt von " + an, l[an], 300, 560)))); return GeldKarte(r);
    }

    Control AdPruefungSicht(ProgramDocument d, AdBuch b)
    {
        var l = Addonbuch.Pruefen(b); var f = l.Count(x => x.Fehler); var z = Addonbuch.Ziel(b); var a = BgS(H("Angaben"), HausZeile(f == 0 ? $"Die Angaben passen zu den Regeln von {z.Name}." : f == 1 ? "Eine Sache fehlt noch." : $"{f} Dinge fehlen noch.", f == 0 ? K4Good : K4Bad, "ad-ergebnis", true)); if (l.Count > 0) a.Children.Add(SkListe(AddonKey, "ad-befunde", "Befunde", [.. l.Take(100).Select((x, i) => (SkT(i), x.Text, x.Fehler ? "muss behoben werden" : "Hinweis"))], "", id => AdSpringe(d, l[int.Parse(id, CultureInfo.InvariantCulture)]), 300)); a.Children.Add(H($"Regeln von {z.Name}")); a.Children.Add(P(z.Regeln, null, Schrift.Text)); a.Children.Add(P($"Stand {z.Stand}, Quelle: {z.Quelle}"));
        var r = BgS(H("Probe")); if (AdFehlt(b) is { } w) r.Children.Add(HausZeile(w, K4Warn, "ad-werkzeug"));
        if (AdErgebnis(d, b) is { } p)
        {
            r.Children.Add(HausZeile(p.Ok ? "Läuft in " + p.Wo : "Noch nicht in Ordnung, geprüft in " + p.Wo, p.Ok ? K4Good : K4Bad, "ad-probe", true)); if (p.Fehler.Length > 0) r.Children.Add(EwLesen("ad-probefehler", "Fehlermeldung", p.Fehler, 60, 220)); if (AddonProbe.Ort(p.Fehler + string.Concat(p.Befehle.Where(x => !x.Ok).Select(x => "\n" + x.Text))) is { } ort && b.Befehle.FirstOrDefault(x => x.Id == ort.Befehl) is { } wo) r.Children.Add(BgR(GeldKnopf("ad-b-stelle", $"Zeile {ort.Zeile} in „{wo.Name}“ zeigen", () => ProgramRun(AddonKey, () => AdStelle(d, ort.Befehl, ort.Zeile)))));
            foreach (var x in p.Befehle.Take(40)) { var n = b.Befehle.FirstOrDefault(y => y.Id == x.Id)?.Name ?? x.Id; r.Children.Add(HausZeile(n + (x.Ok ? x.Geaendert ? ": hat die Testdaten geändert" : x.Text.Length > 0 ? ": " + x.Text.Split('\n')[0] : ": läuft, ändert nichts" : ": Fehler"), x.Ok ? K4Good : K4Bad)); if (!x.Ok && x.Text.Length > 0) r.Children.Add(EwLesen("ad-meldung-" + x.Id, "Fehler in " + n, x.Text, 50, 160)); }
        }
        else r.Children.Add(P(b.Ziel == "obsidian" ? "Trendo führt jeden Befehl gegen einen Nachbau der Obsidian-Schnittstelle aus. In Obsidian selbst probierst du das Add-on danach einmal." : $"{z.Name} öffnet sich in einem neuen Fenster mit leerem Profil, installiert das Paket und führt jeden Befehl einmal aus. Deine Einstellungen bleiben unberührt.", null, Schrift.Text));
        r.Children.Add(BgR(GeldKnopf("ad-b-probieren", "Echt ausprobieren", () => ProgramRun(AddonKey, () => _ = AdProbieren(d))))); return SkSpalten("*,12,*", GeldKarte(a), GeldKarte(r));
    }
    /// <summary>Springt in den eigenen Code und markiert die gemeldete Zeile.</summary>
    void AdStelle(ProgramDocument d, string befehl, int zeile)
    {
        AdTun(d, "Fehlerstelle gezeigt", b => (b.Ansicht, b.AktivBefehl) = ("befehle", befehl)); UiThread.Post(() => { if (CurrentView != AddonKey || this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(x => x.Name == "ad-b-code") is not { } t) return; var text = t.Text ?? ""; var von = 0; for (var i = 1; i < zeile && text.IndexOf('\n', von) is var n and >= 0; i++) von = n + 1; var bis = text.IndexOf('\n', von); t.Focus(); t.CaretIndex = von; (t.SelectionStart, t.SelectionEnd) = (von, bis < 0 ? text.Length : bis); });
    }
}
