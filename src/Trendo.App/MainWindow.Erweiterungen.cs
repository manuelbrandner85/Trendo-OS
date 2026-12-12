using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Browser;
using Trendo.Core.Entwickeln.Geraete;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825b (Etappe 0.9.142 „Entwickeln“): das Studio „Browser-Erweiterungen“ (STUDIO-BROWSEREXT-01). Kern: <see cref="ErwPlan"/>, <see cref="ErwExport"/>, <see cref="ErwPruefung"/>, <see cref="ErwTest"/>.
/// Vorbilder nur nach Arbeitsweise: WXT, Plasmo, Extensionizr. Gestartet wird eine Erweiterung nur in Edge oder Chrome mit eigenem leerem Profil.</summary>
public partial class MainWindow
{
    public const string ErwKey = "erweiterung-programm", ErwStudio = "STUDIO-BROWSEREXT-01";
    public static readonly string[] ErwModes = ["Bausteine", "Fenster und Menüs", "Seiten und Rechte", "Eigener Code", "Fertigstellen"];
    static readonly GappArt ErwArt = new(ErwKey, ErwStudio, "ew", "Browser-Erweiterungen");

    /// <summary>Was in einem Dokument gerade gewählt ist (nicht gespeichert).</summary>
    public sealed class ErwSicht
    {
        public int Modus; public string Teil = "", Datei = "manifest.json", Browser = ""; public bool Vorher, Probiert; public string? Geprueft, Ordner;
        /// <summary>Offene Frage vor dem Start: was (test, zeigen) und für welchen Stand.</summary>
        public (string Was, string Stand)? Frage;
    }
    readonly Dictionary<string, ErwSicht> _ewSicht = [];
    /// <summary>Ersatz für den Browserlauf in Tests: Browser, Ordner der Erweiterung, sichtbar, Schritte.</summary>
    public Func<string, string, bool, IReadOnlyList<(string Adresse, string Js)>, CancellationToken, Task<WebsitePreview.ErweiterungLauf>>? ErwBrowserLauf { get; set; }
    /// <summary>Installierte Browser. Tests setzen einen Ersatz.</summary>
    public Func<List<(string Id, string Name, string Pfad)>>? ErwBrowserSuche { get; set; }
    List<(string Id, string Name, string Pfad)>? _ewBrowser;
    List<(string Id, string Name, string Pfad)> ErwBrowser() => ErwBrowserSuche?.Invoke() ?? (_ewBrowser ??= WebsitePreview.ErweiterungsBrowser());

    private void InitErweiterungen() => RegisterProgram(FachTabs, ErwSpec(), "erweiterung", "browser-erweiterung", "browser-erweiterungen", "chrome erweiterung", "edge add-on", "firefox add-on", "addon", "extension", "manifest v3", "plugin für den browser");

    public static ErwPlan ErwPlanVon(ProgramDocument d) => ErwPlan.Aus(d.Data);
    public ErwSicht ErwS(ProgramDocument d) { if (!_ewSicht.TryGetValue(d.Id, out var s)) _ewSicht[d.Id] = s = new(); return s; }

    // ---------------- Ändern ----------------

    /// <summary>Eine Änderung = ein Rückgängig-Schritt. Wird die Erweiterung dadurch ungültig, bleibt alles, wie es war.</summary>
    public void ErwAendern(ProgramDocument d, string label, Action<ErwPlan> change)
    {
        var p = ErwPlanVon(d); change(p); if (p.Problem() is { } x) throw new ArgumentException(x); GeldSetzen(d, label, p.Json());
    }
    static string ErwZeile(string t, int max = 200) => GappText(t, max).Replace('\n', ' ');
    ErwTeil? ErwTeilVon(ProgramDocument d, ErwPlan p) { var v = ErwS(d); var t = p.TeilOf(v.Teil) ?? p.Teile.FirstOrDefault(); v.Teil = t?.Id ?? ""; return t; }
    public void ErwTeilNeu(ProgramDocument d, string art)
    {
        var id = ""; ErwAendern(d, "Baustein hinzugefügt", p => { id = p.NeueId(); p.Teile.Add(new() { Id = id, Art = art, Suche = art switch { "ausblenden" => ".hinweis", "lesbar" => "", _ => "Suppe" }, Ersatz = art == "ersetzen" ? "Eintopf" : "" }); }); var v = ErwS(d); (v.Modus, v.Teil, v.Vorher) = (0, id, false);
    }
    public void ErwTeilWeg(ProgramDocument d) { var n = ""; ErwAendern(d, "Baustein gelöscht", p => { var t = ErwTeilVon(d, p) ?? throw new InvalidOperationException("Es gibt keinen Baustein zum Löschen."); n = t.Satz; p.Teile.Remove(t); }); ErwS(d).Teil = ""; _progMsg[ErwKey] = $"Gelöscht: {n}. Strg+Z holt den Baustein zurück."; }
    public void ErwTeilHoch(ProgramDocument d) => ErwAendern(d, "Baustein verschoben", p => { var t = ErwTeilVon(d, p); var i = t is null ? 0 : p.Teile.IndexOf(t); if (i < 1) throw new InvalidOperationException("Dieser Baustein steht schon ganz oben."); p.Teile.RemoveAt(i); p.Teile.Insert(i - 1, t!); });
    public void ErwTeilFeld(ProgramDocument d, string feld, string wert) => ErwAendern(d, "Baustein geändert", p =>
    {
        var t = ErwTeilVon(d, p) ?? throw new InvalidOperationException("Wähl zuerst links einen Baustein.");
        switch (feld) { case "suche": t.Suche = ErwZeile(wert); break; case "ersatz": t.Ersatz = ErwZeile(wert); break; case "ganz": t.Ganz = wert == "1"; break; case "gross": t.Gross = wert == "1"; break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });
    public void ErwFeld(ProgramDocument d, string feld, string wert) => ErwAendern(d, "Erweiterung geändert", p =>
    {
        var an = wert == "1"; switch (feld)
        {
            case "name": p.Name = ErwZeile(wert).Trim(); break; case "beschreibung": p.Beschreibung = ErwZeile(wert).Trim(); break; case "version": p.Version = wert.Trim(); break; case "gecko": p.Gecko = wert.Trim().ToLowerInvariant(); break; case "farbe": p.Farbe = wert.Trim().ToLowerInvariant(); break; case "symbol": p.Symbol = wert; break;
            case "wo": p.Wo = wert; break; case "seiten": p.Seiten = [.. wert.Split('\n', ',', ';', ' ').Select(ErwPlan.SeiteAus).Where(s => s != "").Distinct()]; break; case "test": p.Test = GappText(wert, 4000); break; case "kuerzel": p.Kuerzel = wert.Trim(); break;
            case "merken": p.Merken = an; break; case "notiz": p.Notiz = an; break; case "popup": p.Popup = an; break; case "leiste": p.Leiste = an; break; case "kontext": p.Kontext = an; break; case "optionen": p.Optionen = an; break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    /// <summary>Eigener Code, live beim Tippen übernommen. „erst“ legt den Rückgängig-Schritt an, der Rest gehört dazu.</summary>
    public void ErwCode(ProgramDocument d, bool css, string text, bool erst)
    {
        text = GappText(text.Replace("\t", "  "), ErwPlan.MaxCode); if (erst) { ErwAendern(d, "Eigener Code", p => { if (css) p.Css = text; else p.Js = text; }); return; }
        var p = ErwPlanVon(d); if (css) p.Css = text; else p.Js = text; var neu = p.Json(); d.EditMeta(_ => { foreach (var (k, w) in neu.ToList()) d.Data[k] = w?.DeepClone(); }); EwVertraut(d);
    }

    // ---------------- Im Browser ----------------

    public const string ErwOhneBrowser = "Auf diesem PC ist weder Edge noch Chrome zu finden. Nächster Schritt: „Als Ordner ablegen“ und den Ordner in deinem Browser laden.";
    (string Id, string Name, string Pfad) ErwGewaehlt(ErwSicht v) { var l = ErwBrowser(); return l.Count == 0 ? throw new InvalidOperationException(ErwOhneBrowser) : l.FirstOrDefault(b => b.Id == v.Browser) is { Id: not null } b ? b : l[0]; }
    /// <summary>„test“ prüft unsichtbar, „zeigen“ öffnet ein Fenster zum Ausprobieren. Beides mit leerem Profil und nur gegen die Testseite auf diesem PC.</summary>
    public void ErwStart(ProgramDocument d, string was)
    {
        if (!DarfAusfuehrenStill("erweiterung.browser", out var warum)) throw new InvalidOperationException(warum); var v = ErwS(d); ErwGewaehlt(v); var p = ErwPlanVon(d); ErwExport.Dateien(p, "chrome", true); v.Modus = 4;
        if (EwVertraut(d)) { ErwLauf(d, p, was); return; }
        if (KiActing) throw new InvalidOperationException("Dieses Projekt kam aus einer Datei. Prüfen und starten macht beim ersten Mal nur die Person selbst."); v.Frage = (was, EwStand(d));
    }
    /// <summary>Antwort auf die Frage vor dem ersten Start eines Projekts aus einer Datei. Nur die Person.</summary>
    public void ErwFrage(ProgramDocument d, bool ja)
    {
        if (NurPersonSperre(ErwKey, "Frage vor dem Start beantworten")) return; EwErwachsen(); var v = ErwS(d); if (v.Frage is not { } f) return; v.Frage = null; if (!ja) return; var p = ErwPlanVon(d);
        if (EwStand(d) is var jetzt && jetzt != f.Stand) { v.Frage = (f.Was, jetzt); _progMsg[ErwKey] = "Die Erweiterung hat sich seit der Frage geändert. Sieh sie dir noch einmal an und bestätige dann."; return; }
        EwNeu(d); EwVertraut(d); ErwLauf(d, p, f.Was);
    }
    /// <summary>Was die Testseite im Browser zeigt: je Absatz sichtbar (+) oder versteckt (-) und der Text, am Ende die Zahl der hervorgehobenen Stellen.</summary>
    public const string ErwLesen = "([...document.querySelectorAll('[data-z]')].map(e=>(getComputedStyle(e).display==='none'?'-':'+')+(e.querySelector('input')?.value??e.textContent)).join('\\n')+'\\n'+(CSS.highlights?.get('erweiterung')?.size??0))";
    public static string ErwSoll(ErwPlan p, bool nachher = true) { var l = ErwTest.Bau(p, nachher); return string.Join("\n", l.Select(a => (a.Weg ? "-" : "+") + a.Text)) + "\n" + l.Sum(a => a.Stellen.Count); }
    /// <summary>Wartet, bis die Seite so aussieht wie erwartet, höchstens fünf Sekunden. Danach gilt, was da ist.</summary>
    public static string ErwWarte(string soll) => $"(()=>{{if(location.protocol!=='http:'||document.readyState!=='complete')return '';const w={ErwLesen};return w==={JsonSerializer.Serialize(soll)}||performance.now()>5000?w:''}})()";

    /// <summary>Startet genau den übergebenen, schon geprüften Stand, nicht das Dokument.</summary>
    void ErwLauf(ProgramDocument d, ErwPlan p, string was)
    {
        var v = ErwS(d); var b = ErwGewaehlt(v); var zeigen = was == "zeigen"; var ganz = ErwTest.Ganz(p); var soll = ErwSoll(p); v.Probiert = true;
        var s = new List<(string, string)> { ("/index.html", zeigen ? "" : ganz ? ErwWarte(soll) : "document.readyState==='complete'&&performance.now()>1500?'da':''") };
        if (!zeigen)
        {
            foreach (var f in new[] { (p.Popup, "popup.html"), (p.Leiste, "leiste.html"), (p.Optionen, "optionen.html") }.Where(f => f.Item1)) s.Add((f.Item2, "location.protocol==='chrome-extension:'&&document.body?.dataset.fertig==='1'?'ok':''"));
            if (p.Notiz && (p.Popup || p.Leiste)) s.Add((p.Popup ? "popup.html" : "leiste.html", "(async()=>{if(document.body?.dataset.fertig!=='1')return '';await Speicher.notieren('https://example.com/a#b','Test','Hallo');return await Speicher.notiz('https://example.com/a')==='Hallo'?'ok':''})()"));
        }
        _ = DdArbeit(d, ErwKey, zeigen ? $"{b.Name} ist mit leerem Profil offen. Schließ das Fenster, wenn du fertig bist." : $"Die Erweiterung läuft gerade unsichtbar in {b.Name}.", async ct =>
        {
            var o = DdZwischen(); try
            {
                var erw = Path.Combine(o, "erweiterung"); var seite = Path.Combine(o, "seite"); await Task.Run(() => { ErwSchreiben(erw, ErwExport.Dateien(p, b.Id, true)); Directory.CreateDirectory(seite); File.WriteAllText(Path.Combine(seite, "index.html"), ErwTest.Html(p)); }, ct);
                var r = ErwBrowserLauf is { } ersatz ? await ersatz(b.Pfad, erw, zeigen, s, ct) : await WebsitePreview.ErweiterungAsync(b.Pfad, erw, seite, zeigen, s, ct); if (zeigen) return $"{b.Name} ist zu. Das leere Profil ist gelöscht.";
                string m; if (r.Fehler.Count > 0) m = "Fehler im Browser: " + r.Fehler[0]; else if (ganz && r.Werte[0] != soll) m = "Auf der Testseite sieht es anders aus als in der Vorschau. Probier es mit „Im Browser ausprobieren“ selbst an."; else if (r.Werte.FindIndex(1, w => w == "") is >= 0 and var i) m = $"Die Seite {s[i].Item1} der Erweiterung startet nicht.";
                else m = $"Geprüft in {b.Name}: " + (!p.Inhalt() ? "Die Erweiterung lädt" : ganz ? "Die Bausteine wirken wie in der Vorschau" : "Die Erweiterung läuft auf der Testseite ohne Fehler") + (s.Count > 1 ? ", ihre Fenster öffnen sich." : "."); v.Geprueft = m; return m;
            }
            finally { DdWeg(o); }
        }, offen: true);
    }
    static void ErwSchreiben(string ordner, SortedDictionary<string, byte[]> dateien) { foreach (var (n, b) in dateien) { var f = Path.Combine(ordner, n.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, b); } }
    /// <summary>Je Browser ein Ordner zum Laden. Vorhandenes wird nie überschrieben.</summary>
    public void ErwOrdner(ProgramDocument d)
    {
        EwErwachsen(); var p = ErwPlanVon(d); var alle = ErwExport.Browser.Select(b => (b.Id, D: ErwExport.Dateien(p, b.Id))).ToList(); var w = WorkFolder("Browser-Erweiterungen"); var n = DevStudio.SafeName(d.Title) + " – Ordner"; var o = Path.Combine(w, n); for (var i = 2; Directory.Exists(o) || File.Exists(o); i++) o = Path.Combine(w, $"{n} {i}");
        foreach (var (id, dat) in alle) ErwSchreiben(Path.Combine(o, id), dat); var v = ErwS(d); (v.Ordner, v.Modus) = (Path.GetFileName(o), 4); _progMsg[ErwKey] = $"Abgelegt: „{v.Ordner}“ im Ordner „{Path.GetFileName(w)}“, darin je ein Ordner für Chrome, Edge und Firefox.";
    }

    // ---------------- KI ----------------

    static ProgramKiAction ErwKiTeil(MainWindow w) => new(new AssistAction("baustein.hinzufuegen", "Seitenhelfer ergänzen", [], // ohne Stichwörter: auch kurze Aufträge gehen an die KI statt an den Wort-Planer
        [new AssistParam("art", "Art"), new AssistParam("suche", "Suche", Required: false), new AssistParam("ersatz", "Ersatz", Required: false), new AssistParam("ganz", "Nur ganze Wörter", Required: false), new AssistParam("gross", "Groß und klein beachten", Required: false)]),
        (d, a) => { string V(string k) => ErwZeile(a.GetValueOrDefault(k) ?? ""); bool J(string k) => !(V(k).Trim().ToLowerInvariant() is "false" or "nein" or "0"); var satz = ""; w.ErwAendern(d, "Baustein hinzugefügt (KI)", p => satz = p.TeilDazu(V("art"), V("suche"), V("ersatz"), J("ganz"), J("gross"))); w._progMsg[ErwKey] = "KI: " + satz; },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Baustein dazu. Rechte und Seiten bleiben, wie sie sind. Ein Rückgängig-Schritt nimmt ihn zurück." };
    public static string? ErwKiCheck(JsonObject vorher, JsonObject nachher) { var b = ErwPlan.Aus(nachher); return b.Problem() ?? (ErwPlan.NurEinTeil(ErwPlan.Aus(vorher), b) ? null : "Die KI darf nur einen Baustein hinzufügen. Alles andere änderst du selbst."); }
    /// <summary>Claude baut alles um. Zugriff auf alle Seiten gibt nur die Person, und Claudes Code muss ohne jeden Hinweis durch die Prüfung.</summary>
    string? ErwClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = ErwPlan.Aus(vorher); var b = ErwPlan.Aus(nachher); if (b.Problem() is { } p) return p; if (a.Kennung != b.Kennung) return "Die Kennung legt die Vorlage fest."; if (b.Wo == "alle" && a.Wo != "alle") return "Zugriff auf alle Seiten gibt nur die Person selbst.";
        if (b.Wo == "liste" && b.Seiten.FirstOrDefault(s => ErwPruefung.GanzeEndung(s) && !(a.Wo == "liste" && a.Seiten.Contains(s))) is { } weit) return $"„{weit}“ trifft fast alle Seiten mit dieser Endung. Das trägt nur die Person selbst ein.";
        if ((a.Js, a.Css) != (b.Js, b.Css) && ErwPruefung.Code(b).FirstOrDefault() is { } f) return $"Zeile {f.Zeile}: {f.Text} Solchen Code baut Claude nicht ein."; return null;
    }

    // ---------------- Programm ----------------

    ProgramSpec ErwSpec()
    {
        ProgramCmd C(string id, string label, Action<ProgramDocument> a, string? tip = null, int stufe = 1, bool haupt = false) => new("ew-" + id, label, a, Primary: haupt, Tip: tip, Level: stufe) { NoKi = true };
        ProgramExport Zip(string id, string name) => new(id, $"Erweiterung für {name} (ZIP)", ".zip", (d, f) => { EwErwachsen(); var z = PixelSpielZip(ErwExport.Dateien(ErwPlanVon(d), id)); return RzAtomic(f, t => File.WriteAllBytes(t, z)); });
        return new(ErwKey, ErwStudio, ErwArt.Name)
        {
            Sentence = "Kleine Helfer für Webseiten bauen, auf einer Testseite prüfen und für Chrome, Edge und Firefox weitergeben.", Folder = "Browser-Erweiterungen", FillHeight = true, GroupLevels = new() { ["Erweiterung"] = 0, ["Baustein"] = 0, ["Ansicht"] = 0 },
            Templates = [.. ErwVorlagen.Alle.Select(v => new ProgramTemplate(v.Id, v.Name, v.Hinweis, () => ErwVorlagen.Neu(v.Id, BizJson.NewId("ew")).Json()))],
            Ribbon =
            [
                ("Erweiterung", [
                    C("test", "Automatisch prüfen", d => ErwStart(d, "test"), "Lädt die Erweiterung unsichtbar in Edge oder Chrome und vergleicht die Testseite (F5)", 0, true), C("zeigen", "Im Browser ausprobieren", d => ErwStart(d, "zeigen"), "Öffnet Edge oder Chrome mit leerem Profil. Dein eigener Browser bleibt unberührt", 0),
                    C("ordner", "Als Ordner ablegen", ErwOrdner, "Je Browser ein Ordner zum Laden"), C("fertig", "Fertigstellen", d => ErwS(d).Modus = 4, "Name, Symbol, Version und Prüfungen", 0), C("stop", "Browser beenden", _ => { if (DdLaeuft(ErwKey)) DdAbbrechen(ErwKey); else _progMsg[ErwKey] = "Gerade läuft nichts."; }),
                ]),
                ("Baustein", [.. ErwPlan.Arten.Select((a, i) => C("b-" + a.Id, a.Name, d => ErwTeilNeu(d, a.Id), a.Hinweis, i < 3 ? 0 : 1)), C("hoch", "Baustein nach oben", ErwTeilHoch), C("weg", "Baustein löschen", ErwTeilWeg)]),
                ("Ansicht", [.. ErwModes.Take(4).Select((n, i) => C("v-" + i, n, d => ErwS(d).Modus = i, null, 0))]),
            ],
            MainStep = _ => "ew-test",
            Exports = SkEigeneNamen([.. ErwExport.Browser.Select(b => Zip(b.Id, b.Name)), new("liste", "Store-Checkliste (Text)", ".md", (d, f) => { var t0 = ErwExport.Checkliste(ErwPlanVon(d)); return RzAtomic(f, t => File.WriteAllText(t, t0, new System.Text.UTF8Encoding(false))); })], (_, _) => null),
            SimpleExports = 3, SimplePrefer = ["ew-test", "ew-zeigen", "ew-b-ersetzen", "ew-fertig"],
            KiActions = [ErwKiTeil(this)], KiCheck = KiOderClaude(ErwKiCheck, ErwClaudeCheck), KiDarfSichern = true, KiLocked = ["kennung"],
            KiHint = "Mit „baustein.hinzufuegen“ fügst du GENAU EINEN Baustein hinzu. art ist eins von: ersetzen, hervorheben, ausblenden, lesbar. Beispiele: art=ersetzen, suche=Sale, ersatz=Angebot; art=hervorheben, suche=Termin; art=ausblenden, suche=.werbung (Klasse mit Punkt, Kennung mit #). ganz und gross sind true oder false. Auf welchen Seiten er läuft, legt die Person fest, frage nicht danach. „baustein.hinzufuegen“ ist der einzige Schritt.",
            Menus = d => [new("Erweiterung", [new("ew-key-test", "Automatisch prüfen", () => ProgramRun(ErwKey, () => ErwStart(d, "test")), "F5")])],
            FirstStep = new("Automatisch prüfen", "Trendo lädt die Erweiterung einmal unsichtbar im Browser. Danach baust du sie um.", d => ErwStart(d, "test"), d => !ErwS(d).Probiert && ErwS(d).Frage is null) { Befehl = "ew-test" }, FirstStepStreifen = true,
            Workspace = ErwWorkspace, DataCheck = d => { if (ErwPlanVon(d).Problem() is { } x) throw new BizDatenException(x); }, Properties = ErwProperties,
            Status = d => { var p = ErwPlanVon(d); var r = ErwPruefung.Rechte(p); return $"{(p.Teile.Count == 1 ? "1 Baustein" : p.Teile.Count + " Bausteine")} · Rechte {ErwPruefung.Ampel[r.Count == 0 ? 0 : r.Max(x => x.Ampel)]}" + (p.Hinweise() is { Count: > 0 } h ? " · " + h[0] : ""); },
            Help = "Bausteine: links die Liste, in der Mitte die Testseite, rechts die Einstellungen. Eine Auswahl wie .hinweis meint alle Teile der Webseite mit dieser Klasse, #banner eine Kennung. Du findest sie im Browser mit Rechtsklick und „Untersuchen“. "
                 + "Seiten und Rechte: Am sichersten ist „Nur nach einem Klick“. „Automatisch prüfen“ und „Im Browser ausprobieren“ benutzen ein leeres Profil und nur die Testseite auf diesem PC. Dein eigener Browser mit Verlauf und Anmeldungen bleibt unberührt. "
                 + "Firefox startet Trendo nicht. Lade dort den abgelegten Ordner selbst. Die Prüfung des eigenen Codes sucht bekannte Muster und ersetzt keinen Blick in den Code. Veröffentlichen machst du selbst, die Schritte stehen in der Store-Checkliste.",
        };
    }

    // ---------------- Ansichten ----------------

    static readonly IBrush ErwWeiss = new ImmutableSolidColorBrush(Color.Parse("#ffffff")), ErwTinte = new ImmutableSolidColorBrush(Color.Parse("#1c1b1a")), ErwLeise = new ImmutableSolidColorBrush(Color.Parse("#5b5752")), ErwGelb = new ImmutableSolidColorBrush(Color.Parse("#ffe066")), ErwKasten = new ImmutableSolidColorBrush(Color.Parse("#f4e3c1")), ErwLeiste = new ImmutableSolidColorBrush(Color.Parse("#e8e5e0")), ErwRand = new ImmutableSolidColorBrush(Color.Parse("#85807a"));
    static readonly FontFamily ErwCodeSchrift = new("Cascadia Code, Consolas, monospace");

    Control ErwWorkspace(ProgramDocument d)
    {
        EwVertraut(d); var p = ErwPlanVon(d); var v = ErwS(d); Control inhalt = p.Problem() is { } x ? P("Diese Erweiterung lässt sich nicht anzeigen: " + x + " Strg+Z nimmt die letzte Änderung zurück.", Text) : v.Modus switch { 1 => ErwFensterView(d, p), 2 => ErwRechteView(d, p), 3 => ErwCodeView(d, p), 4 => ErwFertigView(d, p), _ => ErwTeileView(d, p) };
        var g = WorkSurface.Mark(GtRahmen("ew-work", ErwKey, "ew", GtAnsichten(ErwKey, "ew", ErwModes, v.Modus, i => v.Modus = i), inhalt), "Bausteine für Webseiten, Rechte-Ampel, Testseite mit Vorher und Nachher und erzeugter Code (wie WXT und Extensionizr)"); DdStreifen(g, ErwKey, "ew", false); return g;
    }
    static Image ErwSymbol(ErwPlan p, double g) { var b = new Image { Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(AppSymbole.Png(new AppPlan { Farbe = p.Farbe, Symbol = p.Symbol }, 96, 96, 0.66))), Width = g, Height = g }; AutomationProperties.SetName(b, "Symbol der Erweiterung"); return b; }
    static TextBlock ErwT(string t, double g = 14, IBrush? f = null, bool fett = false) => new() { Text = t, FontSize = g, Foreground = f ?? ErwTinte, TextWrapping = TextWrapping.Wrap, FontWeight = fett ? FontWeight.SemiBold : FontWeight.Normal };

    /// <summary>Ein Browserfenster mit der Testseite.</summary>
    Control ErwSeite(ErwPlan p, bool vorher)
    {
        var l = new StackPanel { Name = "ew-seite", Margin = new Thickness(24, 18), Spacing = 10, MaxWidth = 620 }; var lesbar = !vorher && p.Teile.Any(t => t.Art == "lesbar");
        foreach (var a in ErwTest.Bau(p, !vorher).Where(a => !a.Weg))
        {
            if (a.Art == "feld") { l.Children.Add(new Border { BorderBrush = ErwRand, BorderThickness = new Thickness(1), Padding = new Thickness(8, 5), Width = 220, HorizontalAlignment = HorizontalAlignment.Left, Child = ErwT(a.Text) }); continue; }
            var t = ErwT("", a.Art == "titel" ? 24 : 15, null, a.Art == "titel"); if (lesbar && a.Art == "text") t.LineHeight = 26; var i = 0; foreach (var (von, lang) in a.Stellen.OrderBy(s => s.Von)) { if (von < i) continue; t.Inlines!.Add(new Run(a.Text[i..von])); t.Inlines.Add(new Run(a.Text.Substring(von, lang)) { Background = ErwGelb }); i = von + lang; } t.Inlines!.Add(new Run(a.Text[i..]));
            l.Children.Add(a.Klasse == "" ? t : new Border { Background = ErwKasten, Padding = new Thickness(10, 8), Child = t });
        }
        var kopf = new DockPanel { Margin = new Thickness(10, 6) }; var s = ErwSymbol(p, 22); DockPanel.SetDock(s, Avalonia.Controls.Dock.Right); kopf.Children.Add(s); kopf.Children.Add(new Border { Background = ErwWeiss, CornerRadius = new CornerRadius(11), Padding = new Thickness(12, 3), Margin = new Thickness(0, 0, 10, 0), Child = ErwT(p.Wo == "liste" && p.Seiten.Count > 0 ? p.Seiten[0] : "Testseite", 13, ErwLeise) });
        var g = new Grid { RowDefinitions = new("Auto,*") }; g.Children.Add(new Border { Background = ErwLeiste, Child = kopf }); var r = PgRollen(l); Grid.SetRow(r, 1); g.Children.Add(r); return new Border { Background = ErwWeiss, CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true, Child = g };
    }

    Control ErwTeileView(ProgramDocument d, ErwPlan p)
    {
        var v = ErwS(d); var t = ErwTeilVon(d, p); var gr = new Grid { ColumnDefinitions = new("220,8,*,8,244") }; var links = new Grid { RowDefinitions = new("Auto,*") };
        links.Children.Add(GappWahl(ErwArt, "neu", "Hinzufügen", ErwPlan.Arten.Select(a => (a.Id, a.Name)), "", id => ErwTeilNeu(d, id), 190, "Baustein wählen")); Control li = p.Teile.Count == 0 ? P("Noch kein Baustein. Wähl oben einen aus.", Muted) : GappListe(ErwArt, "teile", "Bausteine", [.. p.Teile.Select(x => (x.Id, x.Satz))], v.Teil, id => v.Teil = id); Grid.SetRow(li, 1); links.Children.Add(li); gr.Children.Add(PgKarte(links, 0));
        var m = new Grid { RowDefinitions = new("Auto,*,Auto") }; m.Children.Add(GappWahl(ErwArt, "stand", "Testseite", [("1", "Mit der Erweiterung"), ("0", "Ohne die Erweiterung")], v.Vorher ? "0" : "1", x => v.Vorher = x == "0", 200)); var s = ErwSeite(p, v.Vorher); Grid.SetRow(s, 1); m.Children.Add(s);
        if (!ErwTest.Ganz(p)) { var h = P("Eigener Code und schwierige Auswahlen zeigen sich erst im echten Browser.", Muted); Grid.SetRow(h, 2); m.Children.Add(h); } gr.Children.Add(PgKarte(m, 2));
        var r = new StackPanel { Spacing = 2 }; if (t is not null)
        {
            r.Children.Add(H(ErwPlan.Arten.First(a => a.Id == t.Art).Name, Schrift.Zwischentitel)); void F(string n, string w) => ErwTeilFeld(d, n, w);
            if (t.Art == "lesbar") r.Children.Add(P("Mehr Abstand zwischen den Zeilen, kürzere Zeilen und keine Bewegung.", Muted)); else r.Children.Add(GappF(ErwArt, "t-suche", t.Art == "ausblenden" ? "Auswahl, zum Beispiel .hinweis" : "Wort auf der Seite", t.Suche, w => F("suche", w))); if (t.Art == "ersetzen") r.Children.Add(GappF(ErwArt, "t-ersatz", "Dafür einsetzen (leer = entfernen)", t.Ersatz, w => F("ersatz", w)));
            if (t.Art is "ersetzen" or "hervorheben") { r.Children.Add(GappHaken(ErwArt, "t-ganz", "Nur ganze Wörter", t.Ganz, x => F("ganz", x ? "1" : "0"))); r.Children.Add(GappHaken(ErwArt, "t-gross", "Groß und klein beachten", t.Gross, x => F("gross", x ? "1" : "0"))); }
            r.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GappKnopf(ErwArt, "t-weg", "Baustein löschen", () => ErwTeilWeg(d)) } });
        }
        r.Children.Add(H("Text der Testseite", Schrift.Zwischentitel)); var tf = GappF(ErwArt, "test-text", "Je Zeile ein Absatz. „# “ davor macht eine Überschrift, „.hinweis “ eine Klasse, „> “ ein Feld.", p.Test, w => ErwFeld(d, "test", w), 220, true); ErwUmbruch(tf); r.Children.Add(tf); gr.Children.Add(PgKarte(PgRollen(r), 4)); return gr;
    }
    static void ErwUmbruch(Control c) { if (c is StackPanel { Children: [TextBlock t, ..] }) t.TextWrapping = TextWrapping.Wrap; }

    Control ErwFensterView(ProgramDocument d, ErwPlan p)
    {
        var l = new StackPanel { Spacing = 6 }; void K(string n, string label, bool an, string satz) { l.Children.Add(GappHaken(ErwArt, "f-" + n, label, an, x => ErwFeld(d, n, x ? "1" : "0"))); var h = P(satz, Muted); h.Margin = new Thickness(28, -6, 0, 4); l.Children.Add(h); }
        l.Children.Add(H("Was sie kann", Schrift.Zwischentitel)); K("merken", "Seite merken", p.Merken, "Eine Merkliste mit Titel und Adresse."); K("notiz", "Notiz zur Seite", p.Notiz, "Zu jeder Seite ein eigener Text.");
        l.Children.Add(H("Wo man sie bedient", Schrift.Zwischentitel)); K("popup", "Kleines Fenster am Symbol", p.Popup, "Öffnet sich beim Klick auf das Symbol."); K("leiste", "Seitenleiste", p.Leiste, "Bleibt neben der Webseite offen."); K("kontext", "Rechtsklick-Menü", p.Kontext, "Einträge im Menü der Webseite."); K("optionen", "Einstellungen", p.Optionen, "Bausteine einzeln abschalten, Daten löschen.");
        l.Children.Add(GappF(ErwArt, "kuerzel", "Tastenkürzel, etwa Alt+Shift+E", p.Kuerzel, w => ErwFeld(d, "kuerzel", w), 260));
        var f = new StackPanel { Name = "ew-popup", Width = 340, Margin = new Thickness(16), Spacing = 8, Children = { ErwT(p.Name, 18, null, true), ErwT("Titel der offenen Webseite", 14, ErwLeise) } }; var klick = p.Inhalt() && p.Wo == "klick"; void Knopf(string t, bool haupt = false) => f.Children.Add(new Border { BorderBrush = ErwRand, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(12, 7), HorizontalAlignment = HorizontalAlignment.Left, Background = haupt ? ErwTinte : ErwWeiss, Child = ErwT(t, 14, haupt ? ErwWeiss : null) });
        if (p.Teile.Count > 0 && !klick) f.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(3), Background = ErwTinte, Child = new Avalonia.Controls.Shapes.Path { Name = "ew-popup-haken", Data = Geometry.Parse("M3,8 L6.5,11.5 L13,4.5"), Stroke = ErwWeiss, StrokeThickness = 2 } }, ErwT("Bausteine an") } }); if (klick) Knopf("Auf dieser Seite anwenden", true); if (p.Merken) Knopf("Seite merken"); if (p.Notiz) { f.Children.Add(ErwT("Notiz zu dieser Seite")); f.Children.Add(new Border { BorderBrush = ErwRand, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Height = 90 }); } if (p.Merken) { f.Children.Add(ErwT("Gemerkte Seiten", 14, null, true)); f.Children.Add(ErwT("Noch keine.", 14, ErwLeise)); } if (p.Leiste) Knopf("Seitenleiste öffnen"); if (p.Optionen) Knopf("Einstellungen");
        var r = new StackPanel { Spacing = Raster.A12, Children = { H("So sieht das kleine Fenster aus", Schrift.Zwischentitel) } }; r.Children.Add(p.Popup ? new Border { Background = ErwWeiss, CornerRadius = new CornerRadius(8), HorizontalAlignment = HorizontalAlignment.Left, Child = f } : P("Das kleine Fenster ist aus. " + (p.Leiste ? "Das Symbol öffnet die Seitenleiste." : klick ? "Das Symbol wendet die Bausteine sofort an." : p.Teile.Count > 0 ? "Das Symbol schaltet die Bausteine aus und an." : "Das Symbol macht nichts."), Text)); r.Children.Add(P("Einträge im Rechtsklick-Menü: " + (!p.Kontext ? "keine." : string.Join(", ", new[] { p.Merken ? "Seite merken" : "", p.Notiz ? "Auswahl als Notiz sichern" : "", klick ? "Auf dieser Seite anwenden" : p.Teile.Count > 0 ? "Bausteine aus oder an" : "" }.Where(x => x != "").DefaultIfEmpty("keine")) + "."), Muted));
        return ErwZwei(l, r);
    }
    static Control ErwZwei(Control l, Control r, string spalten = "340,8,*") { var g = new Grid { ColumnDefinitions = new(spalten) }; var a = PgKarte(PgRollen(l), 0); var b = PgKarte(PgRollen(r), 2); a.Padding = b.Padding = new Thickness(Raster.A16, Raster.A12); g.Children.Add(a); g.Children.Add(b); return g; }

    Control ErwRechteView(ProgramDocument d, ErwPlan p)
    {
        var l = new StackPanel { Spacing = 4, Children = { H("Wo die Bausteine laufen", Schrift.Zwischentitel), GappWahl(ErwArt, "wo", "Start", ErwPlan.Orte, p.Wo, w => ErwFeld(d, "wo", w), 290) } };
        if (p.Wo == "liste") l.Children.Add(GappF(ErwArt, "seiten", "Seiten, je Zeile eine, zum Beispiel beispiel.de", string.Join("\n", p.Seiten), w => ErwFeld(d, "seiten", w), 290, true)); if (p.Wo == "liste") l.Children.Add(P("„beispiel.de“ gilt genau für diese Adresse, „*.beispiel.de“ auch für www.beispiel.de und andere davor.", Muted));
        if (p.Wo == "alle") l.Children.Add(GtZeile("ew-warnung", "Achtung: Die Erweiterung kann dann auf jeder Seite alles lesen und ändern, auch beim Online-Banking und in E-Mails. Stores prüfen das besonders streng.", false)); if (p.Wo == "klick") l.Children.Add(P("Die sicherste Wahl. Die Erweiterung sieht eine Seite erst, wenn du auf das Symbol klickst.", Muted));
        var r = new StackPanel { Spacing = 6, Children = { H("Rechte", Schrift.Zwischentitel) } }; var re = ErwPruefung.Rechte(p); if (re.Count == 0) r.Children.Add(GtZeile("ew-recht-0", "Die Erweiterung braucht keine Rechte.", true));
        for (var i = 0; i < re.Count; i++) { var x = re[i]; var z = new Grid { Name = $"ew-recht-{i}", ColumnDefinitions = new("64,*"), Margin = new Thickness(0, 2, 0, 6) }; z.Children.Add(new TextBlock { Text = char.ToUpperInvariant(ErwPruefung.Ampel[x.Ampel][0]) + ErwPruefung.Ampel[x.Ampel][1..], Foreground = x.Ampel switch { 0 => K4Good, 1 => K4Warn, _ => K4Bad }, FontWeight = FontWeight.SemiBold, FontSize = Schrift.Text }); var t = new StackPanel { Children = { new TextBlock { Text = x.Id, Foreground = Text, FontWeight = FontWeight.SemiBold, FontSize = Schrift.Text }, P(x.Darf + " " + x.Warum, Text) } }; Grid.SetColumn(t, 1); z.Children.Add(t); r.Children.Add(z); }
        r.Children.Add(P("Keine Rechte für Verlauf, Anmeldungen, Zwischenablage oder Programme auf dem PC.", Muted)); return ErwZwei(l, r);
    }

    Control ErwCodeView(ProgramDocument d, ErwPlan p)
    {
        var v = ErwS(d); var funde = new StackPanel { Name = "ew-funde", Spacing = 2 }; void Funde() { funde.Children.Clear(); var q = ErwPlanVon(d); var l = ErwPruefung.Code(q); if (l.Count == 0) funde.Children.Add(GtZeile("ew-fund-0", q.Js.Trim() == "" && q.Css.Trim() == "" ? "Noch kein eigener Code." : "Die grobe Prüfung findet nichts.", true)); for (var i = 0; i < l.Count; i++) funde.Children.Add(GtZeile($"ew-fund-{i}", $"{(l[i].Css ? "CSS" : "JavaScript")}, Zeile {l[i].Zeile}: {l[i].Text}{(l[i].Rot ? " So startet und exportiert Trendo nicht." : "")}", false, l[i].Rot ? K4Bad : null)); }
        Control Feld(string name, string label, bool css, double hoch)
        {
            var erst = true; var t = new TextBox { Name = name, Text = css ? p.Css : p.Js, AcceptsReturn = true, AcceptsTab = false, TextWrapping = TextWrapping.NoWrap, FontFamily = ErwCodeSchrift, FontSize = 13, Height = hoch, MaxLength = ErwPlan.MaxCode, PlaceholderText = css ? "Aussehen, zum Beispiel h1 { color: #7a4b12; }" : "Läuft auf der Webseite, zum Beispiel document.title = 'Neu';" }; AutomationProperties.SetName(t, label);
            t.TextChanged += (_, _) => { var q = ErwPlanVon(d); var neu = t.Text ?? ""; if (neu.ReplaceLineEndings("\n") == (css ? q.Css : q.Js)) return; try { ErwCode(d, css, neu, erst); erst = false; Funde(); } catch (ArgumentException e) { _progMsg[ErwKey] = e.Message; Show(ErwKey); } }; return GeldBeschriftet(label, t);
        }
        Funde(); var l = new StackPanel { Spacing = 4, Children = { Feld("ew-js", "JavaScript", false, 260), Feld("ew-css", "CSS", true, 130), funde } };
        SortedDictionary<string, byte[]>? dat = null; var grund = ""; try { dat = ErwExport.Dateien(p, "chrome"); } catch (InvalidOperationException e) { grund = e.Message; }
        var r = new Grid { RowDefinitions = new("Auto,*") }; if (dat is null) r.Children.Add(P(grund, K4Warn)); else { var namen = dat.Keys.Where(k => !k.EndsWith(".png", StringComparison.Ordinal)).ToList(); if (!namen.Contains(v.Datei)) v.Datei = "manifest.json"; r.Children.Add(GappWahl(ErwArt, "datei", "Fertige Datei ansehen (Chrome)", namen.Select(n => (n, n)), v.Datei, n => v.Datei = n, 220)); var t = new TextBox { Name = "ew-datei-text", Text = System.Text.Encoding.UTF8.GetString(dat[v.Datei]), IsReadOnly = true, AcceptsReturn = true, FontFamily = ErwCodeSchrift, FontSize = 13, TextWrapping = TextWrapping.NoWrap }; AutomationProperties.SetName(t, "Inhalt von " + v.Datei); Grid.SetRow(t, 1); r.Children.Add(t); }
        var g = new Grid { ColumnDefinitions = new("*,8,*") }; g.Children.Add(PgKarte(PgRollen(l), 0)); g.Children.Add(PgKarte(r, 2)); return g;
    }

    Control ErwFertigView(ProgramDocument d, ErwPlan p)
    {
        var v = ErwS(d); void F(string n, string w) => ErwFeld(d, n, w); var l = new StackPanel { Spacing = 2, Children = { H("Angaben", Schrift.Zwischentitel), ErwSymbol(p, 64).Also(x => { x.HorizontalAlignment = HorizontalAlignment.Left; x.Margin = new Thickness(0, Raster.A8); }), GappF(ErwArt, "a-name", "Name", p.Name, w => F("name", w), 280), GappF(ErwArt, "a-beschreibung", "Beschreibung für den Store, bis 132 Zeichen", p.Beschreibung, w => F("beschreibung", w), 280) } };
        l.Children.Add(new WrapPanel { Children = { GappWahl(ErwArt, "a-symbol", "Symbol", AppSymbole.Alle.Select(s => (s.Id, s.Name)), p.Symbol, w => F("symbol", w)), GappF(ErwArt, "a-farbe", "Farbe", p.Farbe, w => F("farbe", w), 110) } }); l.Children.Add(GappF(ErwArt, "a-version", "Version", p.Version, w => F("version", w), 110)); l.Children.Add(GappF(ErwArt, "a-gecko", "Kennung für Firefox, etwa app@muster.de", p.Gecko, w => F("gecko", w), 280));
        var r = new StackPanel { Spacing = 4 }; if (v.Frage is { } fr) r.Children.Add(GeldKarte(new StackPanel { Spacing = Raster.A8, Children = { P("Dieses Projekt kam aus einer Datei." + (p.Js.Trim() != "" ? " Es enthält eigenen Code, den du unter „Eigener Code“ ansehen kannst." : "") + " Starte es nur, wenn du weißt, woher es stammt.", Text), new WrapPanel { Children = { GappKnopf(ErwArt, "frage-ja", fr.Was == "test" ? "Prüfen" : "Starten", () => ErwFrage(d, true)), GappKnopf(ErwArt, "frage-nein", "Nicht jetzt", () => ErwFrage(d, false)) } } } }, "ew-frage"));
        r.Children.Add(H("Prüfung", Schrift.Zwischentitel)); var hi = p.Hinweise(); if (hi.Count == 0) r.Children.Add(GtZeile("ew-hinweis-0", "Es fehlt nichts.", true)); for (var i = 0; i < hi.Count; i++) r.Children.Add(GtZeile($"ew-hinweis-{i}", hi[i], false)); foreach (var f in ErwPruefung.Code(p).Take(5)) r.Children.Add(GtZeile("ew-code", $"{(f.Css ? "CSS" : "JavaScript")}, Zeile {f.Zeile}: {f.Text}", false));
        r.Children.Add(H("Im Browser", Schrift.Zwischentitel)); var br = ErwBrowser(); if (br.Count == 0) r.Children.Add(GtZeile("ew-browser-stand", ErwOhneBrowser, false)); else { if (br.Count > 1) r.Children.Add(GappWahl(ErwArt, "browser", "Browser", br.Select(b => (b.Id, b.Name)), ErwGewaehlt(v).Id, b => v.Browser = b, 130)); r.Children.Add(GtZeile("ew-browser-stand", v.Geprueft ?? "Noch nicht im Browser geprüft.", v.Geprueft is null ? null : v.Geprueft.StartsWith("Geprüft", StringComparison.Ordinal))); }
        r.Children.Add(P("Beide Wege nehmen ein leeres Profil. Dein eigener Browser bleibt unberührt. Die Testkopie darf zusätzlich auf die Testseite dieses PCs, der Export nicht.", Muted)); r.Children.Add(H("Selbst laden", Schrift.Zwischentitel)); if (v.Ordner is { } o) r.Children.Add(GtZeile("ew-ordner-stand", $"Abgelegt: {o}", true)); foreach (var b in ErwExport.Browser) r.Children.Add(P($"{b.Name}: {ErwExport.Laden(b.Id)}", Text)); r.Children.Add(P(ErwExport.NeueFassung, Text)); r.Children.Add(P("Trendo veröffentlicht nichts. Die Schritte für die Stores stehen in der Store-Checkliste.", Muted)); return ErwZwei(l, r, "330,8,*");
    }

    Control ErwProperties(ProgramDocument d)
    {
        var p = ErwPlanVon(d); var sp = new StackPanel { Spacing = 6, Children = { H("Erweiterung", Schrift.Zwischentitel), GappF(ErwArt, "e-name", "Name", p.Name, w => ErwFeld(d, "name", w)), GappF(ErwArt, "e-farbe", "Farbe", p.Farbe, w => ErwFeld(d, "farbe", w), 110), GappWahl(ErwArt, "e-symbol", "Symbol", AppSymbole.Alle.Select(s => (s.Id, s.Name)), p.Symbol, w => ErwFeld(d, "symbol", w)) } };
        foreach (var h in p.Hinweise().Take(5)) sp.Children.Add(P(h, K4Warn)); return sp;
    }
}
