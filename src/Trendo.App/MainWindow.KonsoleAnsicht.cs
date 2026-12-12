using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Konsole;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825a: Ansichten von „Kommandozeilen-Programme“.</summary>
public partial class MainWindow
{
    Control KbF(string n, string label, string wert, Action<string> set, double w = 130) => GeldBeschriftet(label, GeldFeld(KonsoleKey, n, wert, label, set, w));
    Control KbW(string n, string label, IReadOnlyList<(string Id, string Name)> l, string wert, Action<string> set, double w = 150) => SkWahl(KonsoleKey, n, label, l, wert, set, w);
    Control KbH(string n, string label, bool an, Action<bool> set) => SkHaken(n, label, an, x => ProgramRun(KonsoleKey, () => set(x)));

    Control KbWorkspace(ProgramDocument d)
    {
        var b = KbBuchVon(d); var root = new FuellStapel { Fuellt = b.Ansicht is not ("probe" or "faelle" or "code"), Name = "kb-work", [WorkSurface.KindProperty] = "Befehlsbaum, Angaben, Bausteine, Probelauf mit Exitcode, Testfälle und Code in drei Sprachen (wie Click, Typer, clap)", Spacing = Raster.A12, Margin = new Thickness(4, 0, 10, 4) }; root.Children.Add(HausTabs(KonsoleKey, "kb", Konsolenbuch.Ansichten, b.Ansicht, a => KbZeige(d, a)));
        if (EwFremd(d, KonsoleKey, "kb", "unter „Code“") is { } fremd) root.Children.Add(fremd); if (DdFortschritt(KonsoleKey, "kb") is { } fort) root.Children.Add(fort);
        try { root.Children.Add(b.Ansicht switch { "probe" => KbProbeSicht(d, b), "faelle" => KbFaelleSicht(d, b), "code" => KbCodeSicht(d, b), _ => KbBefehleSicht(d, b) }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { root.Children.Add(HausZeile(e.Message, K4Bad, "kb-fehler")); }
        return root;
    }

    // ---------------- Befehle ----------------

    Control KbBefehleSicht(ProgramDocument d, KbBuch b)
    {
        var a = Konsolenbuch.Befehl(b); var w = b.Befehle[0]; var baum = new List<(string, string, string)>(); void Ast(KbBefehl x, int tief) { var u = Konsolenbuch.Unter(b, x.Id); baum.Add((x.Id, new string(' ', tief * 4) + (tief == 0 ? b.Name : x.Name), new string(' ', tief * 4) + (tief == 0 ? "Das Programm" : x.Hilfe))); foreach (var y in u) Ast(y, tief + 1); } Ast(w, 0);
        var links = BgS(H("Befehle"), SkListe(KonsoleKey, "kb-baum", "Befehle", baum, a.Id, id => KbTun(d, "Befehl gewählt", x => (x.AktivBefehl, x.AktivTeil, x.AktivSchritt) = (id, "", -1)), 420)); var bef = Konsolenbuch.Pruefen(b);
        links.Children.Add(HausZeile(bef.Count == 0 ? "Geprüft, alles in Ordnung." : bef.Count == 1 ? "Ein Hinweis:" : $"{bef.Count} Hinweise:", bef.Any(p => p.Fehler) ? K4Bad : bef.Count == 0 ? K4Good : K4Warn, "kb-befund", true)); if (bef.Count > 0) links.Children.Add(SkListe(KonsoleKey, "kb-befunde", "Hinweise", [.. bef.Take(60).Select((p, i) => (SkT(i), p.Text, p.Fehler ? "muss weg, bevor das Programm läuft" : "Empfehlung"))], "", id => KbSpringe(d, bef[int.Parse(id, CultureInfo.InvariantCulture)]), 220));

        var r = BgS(); var kopf = a == w
            ? BgR(KbF("kb-p-name", "Programmname", b.Name, t => KbTun(d, "Programmname", x => x.Name = t.Trim()), 170), KbF("kb-p-version", "Version", b.Version, t => KbTun(d, "Version", x => x.Version = t.Trim()), 80), KbW("kb-sprache", "Sprache zum Bauen", Konsolenbuch.Sprachen, b.Sprache, t => KbTun(d, "Sprache", x => x.Sprache = t), 110), KbF("kb-p-hilfe", "Was macht das Programm?", b.Hilfe, t => KbTun(d, "Erklärung", x => x.Hilfe = t.Trim()), 340))
            : BgR(KbF("kb-b-name", "Befehl heißt", a.Name, t => KbBefehlTun(d, "Befehlsname", x => x.Name = t.Trim()), 170), KbF("kb-b-hilfe", "Was macht er?", a.Hilfe, t => KbBefehlTun(d, "Erklärung", x => x.Hilfe = t.Trim()), 340));
        r.Children.Add(GeldKarte(BgS(H(a == w ? "Programm" : Konsolenbuch.Weg(b, a)), kopf)));

        var t0 = Konsolenbuch.Teil(b); var teile = BgS(H(a == w ? "Optionen für alle Befehle" : "Angaben und Optionen")); if (a.Teile.Count == 0) teile.Children.Add(P("Noch keine. Eine Angabe ist ein Wert ohne Namen, eine Option hat einen: --anzahl 5.", null, Schrift.Text));
        else teile.Children.Add(SkSpalten("230,12,*", SkListe(KonsoleKey, "kb-teile", "Angaben", [.. a.Teile.Select(t => (t.Id, t.Art == "argument" ? t.Name : "--" + t.Name, KbTeilInfo(t)))], t0?.Id ?? "", id => KbTun(d, "Angabe gewählt", x => x.AktivTeil = id), 260), t0 is null ? P("Wähl links eine Angabe.", null, Schrift.Text) : KbTeilSicht(d, t0)));
        teile.Children.Add(BgR(GeldKnopf("kb-b-angabe", "Angabe dazu", () => ProgramRun(KonsoleKey, () => KbNeueAngabe(d, "argument"))), GeldKnopf("kb-b-option", "Option dazu", () => ProgramRun(KonsoleKey, () => KbNeueAngabe(d, "option"))))); r.Children.Add(GeldKarte(teile));

        if (Konsolenbuch.Unter(b, a.Id).Count == 0)
        {
            var i = b.AktivSchritt; var s0 = a.Schritte.ElementAtOrDefault(i); var s = BgS(H("Was der Befehl macht")); if (a.Schritte.Count == 0) s.Children.Add(P("Noch nichts. Leg den ersten Baustein an.", null, Schrift.Text));
            else s.Children.Add(SkSpalten("300,12,*", SkListe(KonsoleKey, "kb-schritte", "Bausteine", [.. a.Schritte.Select((x, n) => (SkT(n), $"{n + 1}. {Konsolenbuch.Bausteine.First(y => y.Id == x.Art).Name}", KbSchrittInfo(x)))], SkT(i), id => KbTun(d, "Baustein gewählt", x => x.AktivSchritt = int.Parse(id, CultureInfo.InvariantCulture)), 360), s0 is null ? P("Wähl links einen Baustein.", null, Schrift.Text) : KbSchrittSicht(d, b, a, s0)));
            s.Children.Add(BgR(GeldKnopf("kb-b-baustein", "Baustein dazu", () => ProgramRun(KonsoleKey, () => KbNeuerBaustein(d))))); r.Children.Add(GeldKarte(s));
        }
        if (!bef.Any(p => p.Fehler)) r.Children.Add(GeldKarte(BgS(H("So sieht die Hilfe aus"), EwLesen("kb-hilfetext", "Hilfetext", Konsolenbuch.Hilfetext(b, a).TrimEnd())))); return SkSpalten("250,12,*", GeldKarte(new ScrollViewer { Content = links }), new ScrollViewer { Name = "kb-rechts", Content = r });
    }
    static string KbTeilInfo(KbTeil t) => string.Join(", ", new[] { Konsolenbuch.Arten.First(a => a.Id == t.Art).Name, t.Art is "argument" or "option" ? Konsolenbuch.Typen.First(a => a.Id == t.Typ).Name : "", t.Pflicht ? "Pflicht" : "", t.Vorgabe.Length > 0 ? "sonst " + t.Vorgabe : "" }.Where(x => x.Length > 0));
    static string KbSchrittInfo(KbSchritt s) { var t = string.Join(" · ", new[] { s.Ziel, s.A, s.B }.Where(x => x.Length > 0)).ReplaceLineEndings(" "); return (t.Length > 60 ? t[..60] + "…" : t) + (s.Wenn.Length == 0 ? "" : $" · nur wenn {s.WennName} {Konsolenbuch.Vergleiche.First(v => v.Id == s.Wenn).Name} {s.WennWert}".TrimEnd()); }

    Control KbTeilSicht(ProgramDocument d, KbTeil t)
    {
        void T(string l, Action<KbTeil> f) => KbTun(d, l, b => f(KbDa(Konsolenbuch.Teil(b)))); double? Zahl(string x, string l) => x.Trim().Length == 0 ? null : SkZahl(x, l); static string Z(double? x) => x is { } v ? v.ToString("0.######", CultureInfo.GetCultureInfo("de-DE")) : "";
        var mitWert = t.Art is "argument" or "option"; var r = BgR(KbF("kb-t-name", "Name", t.Name, x => T("Name", y => y.Name = x.Trim().TrimStart('-')), 130), KbF("kb-t-hilfe", "Erklärung", t.Hilfe, x => T("Erklärung", y => y.Hilfe = x.Trim()), 260), KbW("kb-t-art", "Art", Konsolenbuch.Arten, t.Art, x => T("Art", y => { y.Art = x; if (x is "schalter" or "zaehler") (y.Typ, y.Pflicht, y.Mehrfach, y.Vorgabe, y.Werte, y.Min, y.Max) = ("text", false, false, "", [], null, null); if (x == "argument") y.Kurz = ""; }), 170));
        if (t.Art != "argument") r.Children.Add(KbF("kb-t-kurz", "Kurz (1 Buchstabe)", t.Kurz, x => T("Kurzform", y => y.Kurz = x.Trim().TrimStart('-')), 60));
        if (mitWert)
        {
            r.Children.Add(KbW("kb-t-typ", "Was ist erlaubt?", Konsolenbuch.Typen, t.Typ, x => T("Typ", y => { y.Typ = x; if (x != "wahl") y.Werte = []; if (x is not ("ganz" or "zahl")) (y.Min, y.Max) = (null, null); if (x == "geheim") (y.Vorgabe, y.Mehrfach) = ("", false); }), 210));
            if (t.Typ == "wahl") r.Children.Add(KbF("kb-t-werte", "Auswahl, mit Komma getrennt", string.Join(", ", t.Werte), x => T("Auswahl", y => y.Werte = [.. x.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)]), 260)); if (t.Typ is "ganz" or "zahl") { r.Children.Add(KbF("kb-t-min", "Mindestens", Z(t.Min), x => T("Grenze", y => y.Min = Zahl(x, "Mindestens")), 90)); r.Children.Add(KbF("kb-t-max", "Höchstens", Z(t.Max), x => T("Grenze", y => y.Max = Zahl(x, "Höchstens")), 90)); }
            if (t.Typ != "geheim" && !t.Pflicht) r.Children.Add(KbF("kb-t-vorgabe", "Sonst gilt", t.Vorgabe, x => T("Vorgabe", y => y.Vorgabe = x), 130)); if (t.Art == "option") r.Children.Add(KbF("kb-t-umgebung", "Umgebungsvariable", t.Umgebung, x => T("Umgebungsvariable", y => y.Umgebung = x.Trim()), 180));
            r.Children.Add(KbH("kb-t-pflicht", "Pflicht", t.Pflicht, an => T("Pflicht", y => { y.Pflicht = an; if (an) y.Vorgabe = ""; }))); if (t.Typ != "geheim") r.Children.Add(KbH("kb-t-mehrfach", "Mehrere Werte", t.Mehrfach, an => T("Mehrere Werte", y => y.Mehrfach = an)));
        }
        return BgS(r, BgR(GeldKnopf("kb-b-angabe-weg", "Angabe entfernen", () => ProgramRun(KonsoleKey, () => KbAngabeWeg(d)))));
    }

    Control KbSchrittSicht(ProgramDocument d, KbBuch b, KbBefehl a, KbSchritt s)
    {
        void S(string l, Action<KbSchritt> f) => KbTun(d, l, x => f(KbSchrittVon(x))); var k = Konsolenbuch.Bausteine.First(x => x.Id == s.Art); static string Ohne(string l) => l.Length > 2 && l[1] == ':' ? l[2..] : l; var r = BgR(KbW("kb-s-art", "Baustein", [.. Konsolenbuch.Bausteine.Select(x => (x.Id, x.Name))], s.Art, t => S("Baustein", x => { x.Art = t; var n = Konsolenbuch.Bausteine.First(y => y.Id == t); if (n.Ziel.Length == 0) x.Ziel = ""; if (n.A.Length == 0) x.A = ""; if (n.B.Length == 0) x.B = t == "ende" ? x.B : ""; if (t == "ende" && x.B.Length == 0) x.B = "0"; if (n.An.Length == 0) x.An = false; }), 230));
        var i = a.Schritte.IndexOf(s); var bi = b.Befehle.IndexOf(a); void J(JsonObject x, string feld, string t) => x["befehle"]!.AsArray()[bi]!["schritte"]!.AsArray()[i]![feld] = t;
        if (k.Ziel.Length > 0) r.Children.Add(KbF("kb-s-ziel", Ohne(k.Ziel), s.Ziel, t => S("Baustein", x => x.Ziel = t.Trim()), 130)); if (k.B.Length > 0) r.Children.Add(KbF("kb-s-b", k.B, s.B, t => S("Baustein", x => x.B = t), 160)); if (k.An.Length > 0) r.Children.Add(KbH("kb-s-an", k.An, s.An, an => S("Baustein", x => x.An = an)));
        var p = BgS(r); if (k.A.Length > 0) p.Children.Add(k.A == "Text" || k.A.StartsWith("Text mit", StringComparison.Ordinal) ? EwText(d, "kb-s-a", k.A, s.A, (x, t) => J(x, "a", t), 60) : KbF("kb-s-a", Ohne(k.A), s.A, t => S("Baustein", x => x.A = t.Trim()), 360)); if (k.A.StartsWith("f:", StringComparison.Ordinal)) p.Children.Add(P("Erlaubt: " + KbFormel.Hilfe));
        var namen = Konsolenbuch.Kette(b, a).SelectMany(x => x.Teile.Select(t => t.Name)).Concat(a.Schritte.Take(i).Select(x => x.Ziel)).Where(x => x.Length > 0).Distinct().ToList(); if (namen.Count > 0) p.Children.Add(P("Werte: " + string.Join(", ", namen.Select(n => "{" + n + "}"))));
        var wenn = BgR(KbW("kb-s-wenn", "Nur ausführen", Konsolenbuch.Vergleiche, s.Wenn, t => S("Bedingung", x => { x.Wenn = t; if (t.Length == 0) (x.WennName, x.WennWert) = ("", ""); else if (x.WennName.Length == 0) x.WennName = namen.FirstOrDefault() ?? ""; if (t is "da" or "leer") x.WennWert = ""; }), 150)); if (s.Wenn.Length > 0) { wenn.Children.Insert(0, KbW("kb-s-wennname", "Wenn", [.. namen.Append(s.WennName).Where(n => n.Length > 0).Distinct().Select(n => (n, n))], s.WennName, t => S("Bedingung", x => x.WennName = t), 130)); if (s.Wenn is not ("da" or "leer")) wenn.Children.Add(KbF("kb-s-wennwert", "Vergleichswert", s.WennWert, t => S("Bedingung", x => x.WennWert = t), 130)); }
        p.Children.Add(wenn); p.Children.Add(BgR(GeldKnopf("kb-b-hoch", "Nach oben", () => ProgramRun(KonsoleKey, () => KbSchieben(d, -1))), GeldKnopf("kb-b-runter", "Nach unten", () => ProgramRun(KonsoleKey, () => KbSchieben(d, 1))), GeldKnopf("kb-b-baustein-weg", "Baustein entfernen", () => ProgramRun(KonsoleKey, () => KbBausteinWeg(d))))); return p;
    }

    // ---------------- Probelauf ----------------

    Control KbProbeSicht(ProgramDocument d, KbBuch b)
    {
        var feld = GeldFeld(KonsoleKey, "kb-aufruf", b.AktivAufruf, "Aufruf", t => KbTun(d, "Aufruf", x => x.AktivAufruf = t.Trim())); feld.FontFamily = EwMono; feld.MaxLength = 4000; feld.MinWidth = 380; var r = BgS(H("Aufruf"), BgR(GeldBeschriftet($"Nach „{b.Name}“", feld), KbW("kb-sprache", "Sprache zum Bauen", Konsolenbuch.Sprachen, b.Sprache, t => KbTun(d, "Sprache", x => x.Sprache = t), 110)),
            BgR(GeldKnopf("kb-b-probe", "Sofort ausprobieren", () => ProgramRun(KonsoleKey, () => KbProbe(d))), GeldKnopf("kb-b-echt", "Bauen und starten", () => ProgramRun(KonsoleKey, () => _ = KbEcht(d))), GeldKnopf("kb-b-merken", "Als Testfall merken", () => ProgramRun(KonsoleKey, () => KbMerken(d))))); if (KonsolenBau.Fehlt(b.Sprache) is { } fehlt) r.Children.Add(HausZeile(fehlt, K4Warn, "kb-werkzeug"));
        var e = BgS(); if (_kbProbe.TryGetValue(d.Id, out var s) && s.Fuer == KbStempel(b) + b.AktivAufruf)
        {
            var p = s.Proben[0]; e.Children.Add(HausZeile(p.ZeitUm ? $"{p.Womit}: nach 15 Sekunden beendet" : $"{p.Womit}: Exitcode {p.Exit}", p.Exit == 0 && !p.ZeitUm ? K4Good : K4Warn, "kb-exit", true)); e.Children.Add(GeldBeschriftet("Ausgabe", EwLesen("kb-ausgabe", "Ausgabe", p.Ausgabe, 120))); e.Children.Add(GeldBeschriftet("Fehlerkanal", EwLesen("kb-kanal", "Fehlerkanal", p.Fehler)));
            if (s.Proben.Count > 1) { var q = s.Proben[1]; var gleich = (p.Exit, p.Ausgabe, p.Fehler) == (q.Exit, q.Ausgabe, q.Fehler); e.Children.Add(HausZeile(q.ZuViel ? "Der Aufruf bewegt zu viel Text. Die Sofort-Probe kann das nicht vergleichen." : q.Draussen ? "Der Aufruf benutzt Dateien außerhalb des Übungsordners. Die Sofort-Probe kann das nicht vergleichen." : gleich ? "Die Sofort-Probe liefert genau dasselbe." : "Die Sofort-Probe liefert etwas anderes.", gleich ? K4Good : K4Warn, "kb-vergleich")); }
        }
        else e.Children.Add(P("Hier erscheinen Ausgabe, Fehlerkanal und Exitcode.", null, Schrift.Text));
        var o = EwOrdner(d); var da = Directory.EnumerateFiles(o, "*", SearchOption.AllDirectories).Take(100).Select(f => Path.GetRelativePath(o, f).Replace('\\', '/')).Order().ToList(); var f = BgS(H("Übungsordner"), P(da.Count == 0 ? "Leer. Was das Programm schreibt, landet hier und nirgends sonst auf deinem PC." : "Was das Programm hier schreibt, verschwindet beim Schließen.")); foreach (var n in da) { var i = new FileInfo(Path.Combine(o, n)); f.Children.Add(GeldBeschriftet($"{n}, {i.Length} Byte", EwLesen("kb-datei-" + da.IndexOf(n), n, i.Length > 20_000 ? "Zu lang zum Anzeigen." : File.ReadAllText(i.FullName), 40, 160))); if (da.IndexOf(n) == 7) break; }
        if (da.Count > 0) f.Children.Add(BgR(GeldKnopf("kb-b-leeren", "Übungsordner leeren", () => ProgramRun(KonsoleKey, () => KbLeeren(d))))); return BgS(GeldKarte(r), SkSpalten("3*,12,2*", GeldKarte(e), GeldKarte(f)));
    }

    // ---------------- Testfälle ----------------

    Control KbFaelleSicht(ProgramDocument d, KbBuch b)
    {
        var f = Konsolenbuch.Fall(b); var hat = _kbTest.TryGetValue(d.Id, out var t) && t.Fuer == KbTestStempel(b); if (f is null) return GeldKarte(BgS(H("Testfälle"), P("Ein Testfall merkt sich einen Aufruf und das richtige Ergebnis. So fällt sofort auf, wenn eine Änderung etwas kaputt macht.", null, Schrift.Text), BgR(GeldKnopf("kb-b-merken", "Aufruf aus dem Probelauf merken", () => ProgramRun(KonsoleKey, () => KbMerken(d))))));
        string Info(KbFall x) => hat && t.R.TryGetValue(x.Id, out var r) ? r.Fehler ?? "stimmt" : $"Exitcode {x.Exit}"; var links = BgS(H("Testfälle")); if (hat) { var n = t.R.Values.Count(x => x.Fehler is not null); links.Children.Add(HausZeile(KbTestSatz(t.Sprache, t.R), n == 0 ? K4Good : K4Bad, "kb-testsatz", true)); } links.Children.Add(SkListe(KonsoleKey, "kb-faelle", "Testfälle", [.. b.Faelle.Select(x => (x.Id, x.Name, Info(x)))], f.Id, id => KbTun(d, "Testfall gewählt", x => x.AktivFall = id), 420)); links.Children.Add(BgR(GeldKnopf("kb-b-tests", "Prüfen", () => ProgramRun(KonsoleKey, () => KbTests(d))), GeldKnopf("kb-b-alle", "In allen Sprachen", () => ProgramRun(KonsoleKey, () => _ = KbTestsEcht(d, true)))));
        var i = b.Faelle.IndexOf(f); JsonObject J(JsonObject x) => x["faelle"]!.AsArray()[i]!.AsObject(); void Neu() { if (hat) _kbTest.Remove(d.Id); }
        var r2 = BgS(H(f.Name), BgR(KbF("kb-f-name", "Name", f.Name, x => KbTun(d, "Name", y => KbDa(Konsolenbuch.Fall(y)).Name = x.Trim()), 260), KbF("kb-f-exit", "Exitcode", SkT(f.Exit), x => KbTun(d, "Exitcode", y => KbDa(Konsolenbuch.Fall(y)).Exit = SkGanz(x, "Exitcode")), 70)), EwText(d, "kb-f-aufrufe", "Aufrufe, einer je Zeile", f.Aufrufe, (x, s) => J(x)["aufrufe"] = s, 60, 4000, "", true, Neu));
        for (var n = 0; n < f.Dateien.Count; n++) { var m = n; r2.Children.Add(BgR(KbF("kb-f-datei-" + m, "Datei zu Beginn", f.Dateien[m].Name, x => KbTun(d, "Dateiname", y => { EwDateien.Unter("x", x.Trim()); KbDa(Konsolenbuch.Fall(y)).Dateien[m].Name = x.Trim(); }), 180), GeldKnopf("kb-f-datei-weg-" + m, "Datei entfernen", () => ProgramRun(KonsoleKey, () => KbTun(d, "Datei entfernt", y => KbDa(Konsolenbuch.Fall(y)).Dateien.RemoveAt(m)))))); r2.Children.Add(EwText(d, "kb-f-inhalt-" + m, "Inhalt von " + f.Dateien[m].Name, f.Dateien[m].Inhalt, (x, s) => J(x)["dateien"]!.AsArray()[m]!["inhalt"] = s, 60, 100_000, "", true, Neu)); }
        r2.Children.Add(BgR(GeldKnopf("kb-f-datei-neu", "Datei dazu", () => ProgramRun(KonsoleKey, () => KbTun(d, "Datei angelegt", y => { var l = KbDa(Konsolenbuch.Fall(y)).Dateien; var n = 1; while (l.Any(x => x.Name == $"datei{n}.txt")) n++; l.Add(new() { Name = $"datei{n}.txt", Inhalt = "Zeile\n" }); }))), GeldKnopf("kb-b-uebernehmen", "Heutiges Ergebnis übernehmen", () => ProgramRun(KonsoleKey, () => KbUebernehmen(d)), "Das heutige Ergebnis gilt dann als richtig"), GeldKnopf("kb-b-fall-weg", "Testfall entfernen", () => ProgramRun(KonsoleKey, () => KbFallWeg(d)))));
        r2.Children.Add(EwText(d, "kb-f-ausgabe", "Richtige Ausgabe", f.Ausgabe, (x, s) => J(x)["ausgabe"] = s, 90, 100_000, "", true, Neu)); r2.Children.Add(EwText(d, "kb-f-fehler", "Richtiger Fehlerkanal", f.Fehler, (x, s) => J(x)["fehler"] = s, 50, 100_000, "", true, Neu)); if (hat && t.R.TryGetValue(f.Id, out var q) && q.Fehler is { } ab) { r2.Children.Add(HausZeile($"{t.Sprache}: {ab}", K4Bad, "kb-abweichung", true)); r2.Children.Add(EwLesen("kb-ist", "Tatsächliche Ausgabe", q.P.Ausgabe + q.P.Fehler, 80)); } return SkSpalten("290,12,*", GeldKarte(links), GeldKarte(r2));
    }

    // ---------------- Code ----------------

    Control KbCodeSicht(ProgramDocument d, KbBuch b)
    {
        Konsolenbuch.Bereit(b); var p = KonsolenCode.Projekt(b, b.Sprache); var da = p.Keys.OrderBy(k => k is "Program.cs" or "__main__.py" or "src/main.rs" ? 0 : 1).ThenBy(k => k, StringComparer.Ordinal).ToList(); var an = _kbDatei.GetValueOrDefault(d.Id) is { } k2 && da.Contains(k2) ? k2 : da[0];
        var l = BgS(H("Projekt"), KbW("kb-sprache", "Sprache", Konsolenbuch.Sprachen, b.Sprache, t => KbTun(d, "Sprache", x => x.Sprache = t), 150), SkListe(KonsoleKey, "kb-dateien", "Dateien", [.. da.Select(n => (n, n, $"{p[n].Count(c => c == '\n')} Zeilen"))], an, n => { _kbDatei[d.Id] = n; _progMsg[KonsoleKey] = ""; }, 420), P("Der Code braucht keine fremden Pakete. In jeder Sprache verhält sich das Programm gleich."));
        return SkSpalten("250,12,*", GeldKarte(l), GeldKarte(BgS(H(an), EwLesen("kb-code", an, p[an], 300, 640))));
    }
}
