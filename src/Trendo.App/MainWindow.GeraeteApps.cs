using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using SkiaSharp;
using Trendo.Core.Business;
using Trendo.Core.Entwickeln.Geraete;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825b (Etappe 0.9.142 „Entwickeln“): die Studios „Android-Apps“ (STUDIO-ANDROID-01) und „TV- &amp; Uhr-Apps“ (STUDIO-TVWATCH-01) teilen sich Plan, Oberfläche und Export.
/// Fünf Ansichten: Bildschirme, Verhalten, Daten, Ausprobieren, Fertigstellen (MainWindow.GeraeteBau.cs). Kern: <see cref="AppPlan"/>, <see cref="AppLauf"/>, <see cref="AppExport"/>.
/// Vorbilder nur nach Arbeitsweise: Android Studio, Kodular, Compose for TV, Wear OS. Abgrenzung: „Apps zusammenklicken“ (X-03) baut Werkzeuge für Trendo selbst, „Webseite bauen“ (CORE-07) Internetseiten.</summary>
public partial class MainWindow
{
    public const string AndroidKey = "android-programm", AndroidStudio = "STUDIO-ANDROID-01", TvUhrKey = "tvuhr-programm", TvUhrStudio = "STUDIO-TVWATCH-01";
    public static readonly string[] GappModes = ["Bildschirme", "Verhalten", "Daten", "Ausprobieren", "Fertigstellen"];
    sealed record GappArt(string Key, string Studio, string Px, string Name);
    static readonly GappArt GappAndroid = new(AndroidKey, AndroidStudio, "an", "Android-Apps"), GappTv = new(TvUhrKey, TvUhrStudio, "tu", "TV- & Uhr-Apps");

    /// <summary>Was in einem Dokument gerade gewählt ist (nicht gespeichert).</summary>
    public sealed class GappSicht
    {
        public int Modus; public string Seite = "", Teil = "", Regel = "", Daten = "", Groesse = ""; public bool Dunkel, Weg, Probiert, Fokus; /// <summary>Offene Frage vor dem Start: was (apk, web) und für welchen Stand.</summary>
        public (string Was, string Stand)? Frage; public double Schrift = 1; public List<string> Verlauf = [];
        public (string Plan, AppLauf Lauf)? Lauf; public (byte[] Jpeg, string Name, string Herkunft)? Bild; public string? Apk, Geprueft;
    }
    readonly Dictionary<string, GappSicht> _gaSicht = []; string _gaListe = "";

    private void InitAndroidApps() => RegisterProgram(FachTabs, GappSpec(GappAndroid), "android", "android app", "android-apps", "handy app", "app bauen", "apk", "kotlin", "pwa", "web-app", "app ohne code", "smartphone app");
    private void InitTvUhrApps() => RegisterProgram(FachTabs, GappSpec(GappTv), "tv app", "fernseher app", "android tv", "google tv", "uhr app", "smartwatch", "wear os", "tv- und uhr-apps", "bilderrahmen tv", "wearable");

    // ---------------- Zustand ----------------

    public static AppPlan GappPlan(ProgramDocument d) => AppPlan.Aus(d.Data);
    public GappSicht GappS(ProgramDocument d) { if (!_gaSicht.TryGetValue(d.Id, out var s)) _gaSicht[d.Id] = s = new(); return s; }
    AppSeite GappSeite(ProgramDocument d, AppPlan p) { var v = GappS(d); var s = p.SeiteOf(v.Seite) ?? p.Seiten[0]; v.Seite = s.Id; if (s.Teile.All(t => t.Id != v.Teil)) v.Teil = ""; return s; }
    AppRegel? GappRegel(ProgramDocument d, AppPlan p) => p.Regeln.FirstOrDefault(r => r.Id == GappS(d).Regel) ?? p.Regeln.FirstOrDefault();
    static GappArt GappVon(ProgramDocument d) => d.Studio == TvUhrStudio ? GappTv : GappAndroid;

    /// <summary>Eine Änderung = ein Rückgängig-Schritt. Wird die App dadurch ungültig, bleibt alles, wie es war.</summary>
    public void GappAendern(ProgramDocument d, string label, Action<AppPlan> change)
    {
        var p = GappPlan(d); change(p); if (p.Problem() is { } x) throw new ArgumentException(x); GeldSetzen(d, label, p.Json());
    }
    static string GappText(string? t, int max = AppPlan.MaxText) { var s = new string([.. (t ?? "").ReplaceLineEndings("\n").Where(c => c == '\n' || !char.IsControl(c))]); return s.Length <= max ? s : char.IsHighSurrogate(s[max - 1]) ? s[..(max - 1)] : s[..max]; }

    // ---------------- Befehle ----------------

    public void GappSeiteNeu(ProgramDocument d)
    { var id = ""; GappAendern(d, "Seite angelegt", p => { id = p.Neu("s"); var n = p.Seiten.Count + 1; p.Seiten.Add(new() { Id = id, Name = $"Seite {n}", Teile = [new() { Id = p.Neu("t"), Art = "titel", Text = $"Seite {n}" }] }); }); var v = GappS(d); (v.Modus, v.Seite, v.Teil) = (0, id, ""); _progMsg[GappVon(d).Key] = "Neue Seite angelegt. Ein Knopf mit der Folge „Seite öffnen“ führt dorthin."; }
    public void GappSeiteWeg(ProgramDocument d)
    { var n = ""; var r = 0; GappAendern(d, "Seite gelöscht", p => { var s = GappSeite(d, p); n = s.Name; r = p.SeiteWeg(s.Id); }); GappS(d).Seite = ""; _progMsg[GappVon(d).Key] = $"„{n}“ gelöscht{GappRegelnDazu(r)}. Strg+Z holt alles zurück."; }
    static string GappRegelnDazu(int r) => r == 0 ? "" : r == 1 ? ", dazu 1 Regel" : $", dazu {r} Regeln";
    public void GappSeiteFeld(ProgramDocument d, string feld, string wert) => GappAendern(d, "Seite geändert", p =>
    {
        var s = GappSeite(d, p); var i = p.Seiten.IndexOf(s);
        switch (feld) { case "name": s.Name = GappText(wert, 40).Replace('\n', ' ').Trim(); break; case "wach": s.Wach = wert == "1"; break; case "frueher": if (i > 0) { p.Seiten.RemoveAt(i); p.Seiten.Insert(i - 1, s); } break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });
    public void GappTeilNeu(ProgramDocument d, string art)
    { var v = GappS(d); var id = ""; GappAendern(d, "Teil hinzugefügt", p => id = AppBau.TeilDazu(p, GappSeite(d, p).Id, art, v.Teil)); (v.Modus, v.Teil) = (0, id); if (art == "knopf") _progMsg[GappVon(d).Key] = "Knopf hinzugefügt. Was er macht, stellst du rechts mit „Regel für diesen Knopf“ ein."; }
    public void GappTeilWeg(ProgramDocument d, string? id = null)
    { var n = ""; var r = 0; GappAendern(d, "Teil gelöscht", p => { GappSeite(d, p); var t = p.TeilOf(id ?? GappS(d).Teil) ?? throw new InvalidOperationException("Wähl zuerst ein Teil auf dem Bildschirm."); n = t.Kurz; r = p.TeilWeg(t.Id); }); GappS(d).Teil = ""; _progMsg[GappVon(d).Key] = $"„{n}“ gelöscht{GappRegelnDazu(r)}. Strg+Z holt alles zurück."; }
    public void GappTeilRuecken(ProgramDocument d, int weite, string? id = null) { if (weite == 0) return; GappAendern(d, "Teil verschoben", p => { GappSeite(d, p); AppBau.TeilRuecken(p, id ?? GappS(d).Teil, weite); }); }
    public void GappTeilFeld(ProgramDocument d, string feld, string wert) => GappAendern(d, "Teil geändert", p =>
    {
        GappSeite(d, p); var t = p.TeilOf(GappS(d).Teil) ?? throw new InvalidOperationException("Wähl zuerst ein Teil auf dem Bildschirm.");
        switch (feld) { case "text": t.Text = GappText(wert); break; case "ziel": t.Ziel = wert; break; case "zahl": t.Zahl = PgZahl(wert, "Zahl"); break; case "neben": t.Neben = wert == "1"; break; case "haupt": t.Haupt = wert == "1"; break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });
    public void GappRegelNeu(ProgramDocument d, string? knopf = null)
    {
        var id = ""; GappAendern(d, "Regel angelegt", p =>
        {
            id = p.Neu("r"); knopf ??= p.TeilOf(GappS(d).Teil) is { Art: "knopf" } k ? k.Id : p.Seiten.SelectMany(s => s.Teile).FirstOrDefault(t => t.Art == "knopf" && !p.Regeln.Any(r => r.Wenn == "tippen" && r.Ziel == t.Id))?.Id ?? p.Seiten.SelectMany(s => s.Teile).FirstOrDefault(t => t.Art == "knopf")?.Id;
            p.Regeln.Add(new() { Id = id, Wenn = knopf is null ? "start" : "tippen", Ziel = knopf ?? "", Dann = [new() { Was = "meldung", Text = "Hallo" }] });
        });
        var v = GappS(d); (v.Modus, v.Regel) = (1, id);
    }
    public void GappRegelWeg(ProgramDocument d) { GappAendern(d, "Regel gelöscht", p => p.Regeln.Remove(GappRegel(d, p) ?? throw new InvalidOperationException("Es gibt keine Regel zum Löschen."))); GappS(d).Regel = ""; _progMsg[GappVon(d).Key] = "Regel gelöscht. Strg+Z holt sie zurück."; }
    public void GappRegelFeld(ProgramDocument d, string feld, string wert, int nr = 0) => GappAendern(d, "Regel geändert", p =>
    {
        var r = GappRegel(d, p) ?? throw new InvalidOperationException("Wähl zuerst eine Regel.");
        switch (feld)
        {
            case "wenn": r.Wenn = wert; r.Ziel = AppPlan.Ausloeser.First(a => a.Id == wert).Ziel == "" ? "" : p.AusloeserZiele(wert).Select(z => z.Id).FirstOrDefault() ?? throw new InvalidOperationException("Dafür fehlt noch etwas Passendes. Leg zuerst einen Knopf, eine Liste oder einen Wert an."); break;
            case "ziel": r.Ziel = wert; break; case "falls": r.FallsWert = wert; break; case "op": r.FallsOp = wert; break; case "zu": r.FallsZu = GappText(wert); break;
            case "was":
            {
                var t = r.Dann[nr]; var x = AppPlan.Taten.First(q => q.Id == wert); var da = p.Ziele(x.Ziel).Select(z => z.Id).ToList(); if (x.Ziel != "" && da.Count == 0) throw new InvalidOperationException($"Für „{x.Name}“ fehlt noch etwas Passendes. Leg es unter „Daten“ an.");
                t.Was = wert; t.Ziel = x.Ziel == "" ? "" : da.Contains(t.Ziel) ? t.Ziel : da[0]; if (!x.Text) t.Text = ""; else if (x.Ziel == "zahl" && AppLauf.Zahl(t.Text) is null && !t.Text.Contains('{')) t.Text = "1"; else if (wert == "oeffnen" && !AppLauf.AdresseGut(t.Text)) t.Text = "https://example.org"; else if (wert != "setze" && t.Text == "") t.Text = "Text"; break;
            }
            case "tziel": r.Dann[nr].Ziel = wert; break; case "text": r.Dann[nr].Text = GappText(wert); break;
            case "dazu": r.Dann.Add(new() { Was = "meldung", Text = "Hallo" }); break; case "weg": r.Dann.RemoveAt(nr); break;
            case "frueher": { var i = p.Regeln.IndexOf(r); if (i > 0) { p.Regeln.RemoveAt(i); p.Regeln.Insert(i - 1, r); } break; }
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void GappDatenNeu(ProgramDocument d, string art)
    { var id = ""; GappAendern(d, art == "liste" ? "Liste angelegt" : "Wert angelegt", p => id = art == "liste" ? AppBau.ListeDazu(p) : AppBau.WertDazu(p, art, art == "janein" ? "schalter" : art)); var v = GappS(d); (v.Modus, v.Daten) = (2, id); }
    public void GappDatenWeg(ProgramDocument d) { var id = GappS(d).Daten; GappAendern(d, "Daten gelöscht", p => AppBau.DatenWeg(p, id)); GappS(d).Daten = ""; _progMsg[GappVon(d).Key] = "Gelöscht. Strg+Z holt es zurück."; }
    public void GappDatenFeld(ProgramDocument d, string feld, string wert)
    {
        var v = GappS(d); if (feld == "herkunft" && NurPersonSperre(GappVon(d).Key, "Herkunft eines Bildes ändern")) return; var neu = v.Daten;
        GappAendern(d, "Daten geändert", p =>
        {
            if (feld == "name") { if (p.BildOf(v.Daten) is { } b) b.Name = GappText(wert, 60).Replace('\n', ' ').Trim(); else neu = AppBau.Umbenennen(p, v.Daten, wert); return; }
            if (p.BildOf(v.Daten) is { } q && feld == "herkunft") { q.Herkunft = GappText(wert, 200); return; }
            if (p.WertOf(v.Daten) is { } w) { if (feld == "start") w.Start = w.Art == "zahl" && AppLauf.Zahl(wert) is { } z ? AppLauf.ZahlText(z) : GappText(wert); else if (feld == "merken") w.Merken = wert == "1"; else throw new ArgumentException("Unbekanntes Feld."); return; }
            var l = p.ListeOf(v.Daten) ?? throw new InvalidOperationException("Wähl zuerst links einen Eintrag.");
            switch (feld) { case "spalten": AppBau.SpaltenSetzen(l, GappText(wert, 200)); break; case "zeilen": l.Start = AppBau.ZeilenAus(l, GappText(wert, 60_000)); break; case "merken": l.Merken = wert == "1"; break; default: throw new ArgumentException("Unbekanntes Feld."); }
        });
        v.Daten = neu;
    }
    public void GappAppFeld(ProgramDocument d, string feld, string wert) => GappAendern(d, "App geändert", p =>
    {
        switch (feld)
        {
            case "name": p.Name = GappText(wert, 40).Replace('\n', ' ').Trim(); break; case "paket": p.Paket = wert.Trim(); break; case "version": p.Version = wert.Trim(); break; case "code": p.Code = PgZahl(wert, "Nummer für den Store"); break;
            case "farbe": { var f = wert.Trim().ToLowerInvariant(); p.Farbe = f.StartsWith('#') ? f : "#" + f; break; } case "symbol": p.Symbol = wert; break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void GappProbieren(ProgramDocument d) { var v = GappS(d); (v.Modus, v.Lauf, v.Probiert, v.Fokus) = (3, null, true, true); v.Verlauf.Clear(); }

    // ---------------- Bilder ----------------

    static readonly string[] GappBildarten = [".jpg", ".jpeg", ".png", ".webp"];
    /// <summary>Bild neu kodieren: höchstens 1920 Bildpunkte, JPEG unter 700 KB. Aufnahmeort, Datum und Kameraname fallen dabei weg.</summary>
    public static byte[] GappJpeg(byte[] datei)
    {
        var b = DdFoto(datei, 1920); using var bmp = new SKBitmap(new SKImageInfo(b.B, b.H, SKColorType.Rgba8888, SKAlphaType.Opaque)); var px = bmp.GetPixelSpan(); for (var i = 0; i < b.B * b.H; i++) { px[i * 4] = b.Px[i * 3]; px[i * 4 + 1] = b.Px[i * 3 + 1]; px[i * 4 + 2] = b.Px[i * 3 + 2]; px[i * 4 + 3] = 255; }
        foreach (var q in new[] { 86, 76, 64, 50, 35 }) { using var j = bmp.Encode(SKEncodedImageFormat.Jpeg, q); if (j.Size <= AppPlan.MaxBildBytes) return j.ToArray(); }
        throw new InvalidDataException("Das Bild lässt sich nicht klein genug speichern.");
    }
    public void GappBildLesen(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(GappVon(d).Key, "Bild einlesen")) return; if (GappPlan(d).Geraet == "uhr") throw new InvalidOperationException("Uhr-Apps zeigen keine Bilder. Nimm eine Fernseher- oder Handy-App.");
        var v = GappS(d); v.Bild = (GappJpeg(GtBytesDatei(datei, GappBildarten, 40_000_000)), PgText(Path.GetFileNameWithoutExtension(datei), 60), ""); v.Modus = 2; _progMsg.Remove(GappVon(d).Key);
    }
    public void GappBildFertig(ProgramDocument d)
    {
        if (NurPersonSperre(GappVon(d).Key, "Bild einlesen")) return; var v = GappS(d); if (v.Bild is not { } b) return; if (b.Herkunft.Trim() == "") throw new ArgumentException("Trag ein, woher das Bild stammt, zum Beispiel „selbst fotografiert“ oder Name und Lizenz.");
        var id = ""; GappAendern(d, "Bild eingelesen", p => { id = p.Neu("b"); p.Bilder.Add(new() { Id = id, Name = b.Name, Herkunft = b.Herkunft.Trim(), Daten = Convert.ToBase64String(b.Jpeg) }); }); (v.Bild, v.Daten) = (null, id); _progMsg[GappVon(d).Key] = "Bild eingelesen. Aufnahmeort und Kameradaten sind nicht mehr enthalten.";
    }
    async Task GappBildWaehlen(ProgramDocument d, GappArt g) { if (NurPersonSperre(g.Key, "Bild einlesen")) return; if (await PickMediaFile(g.Px + "-bild", "Bild", ["*.jpg", "*.jpeg", "*.png", "*.webp"]) is { } f) ProgramRun(g.Key, () => GappBildLesen(d, f)); }

    // ---------------- KI ----------------

    ProgramKiAction GappKiKnopf(GappArt g) => new(new AssistAction("knopf.anlegen", "Bedienteil ergänzen",
        [], // ohne Stichwörter und ohne „Knopf“ im Namen: auch kurze Aufträge gehen an die KI statt an den Wort-Planer, der nur Rückfragen stellen könnte
        [new AssistParam("text", "Beschriftung"), new AssistParam("tat", "Folge"),
         new AssistParam("ziel", "Ziel", Required: false), new AssistParam("wert", "Wert", Required: false), new AssistParam("seite", "Seite", Required: false)]),
        (d, a) =>
        {
            string V(string k) => GappText(a.GetValueOrDefault(k) ?? "").Trim(); var satz = ""; GappAendern(d, "Knopf hinzugefügt (KI)", p => satz = AppBau.KnopfDazu(p, V("text"), V("tat"), V("ziel"), V("wert"), V("seite"))); _progMsg[g.Key] = "KI: " + satz;
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt der Knopf dazu. Alles andere in der App bleibt, wie es ist. Ein Rückgängig-Schritt nimmt ihn zurück." };
    public static string? GappKiCheck(JsonObject vorher, JsonObject nachher) => AppBau.NurEinKnopf(AppPlan.Aus(vorher), AppPlan.Aus(nachher)) ? null : "Die KI darf nur einen Knopf hinzufügen. Alles andere änderst du selbst.";
    /// <summary>Claude baut alles um, außer Kennung, Gerät und eingelesenen Bildern samt Herkunft.</summary>
    string? GappClaudeCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = AppPlan.Aus(vorher); var b = AppPlan.Aus(nachher); if (b.Problem() is { } p) return p; if ((a.Kennung, a.Geraet) != (b.Kennung, b.Geraet)) return "Kennung und Gerät legt die Vorlage fest.";
        if (b.Bilder.Any(x => a.BildOf(x.Id) is not { } alt || (alt.Daten, alt.Herkunft, alt.Name) != (x.Daten, x.Herkunft, x.Name))) return KiHerkunft;
        return null;
    }
    /// <summary>Der Plan ohne Bilddaten und ohne Dateinamen eingelesener Bilder.</summary>
    static JsonObject GappKiView(JsonObject data)
    {
        var p = AppPlan.Aus(data); foreach (var b in p.Bilder) { b.Daten = ""; b.Herkunft = ""; b.Name = "Bild " + b.Id; } var o = p.Json();
        o["daten"] = new JsonArray([.. p.Werte.Select(w => (JsonNode)$"{w.Id} ({AppPlan.WertArten.First(a => a.Id == w.Art).Name})"), .. p.Listen.Select(l => (JsonNode)$"{l.Id} (Liste: {string.Join(", ", l.Felder)})")]); o["regelsaetze"] = new JsonArray([.. p.Regeln.Select(r => (JsonNode)p.RegelText(r))]); return o;
    }

    // ---------------- Programm ----------------

    ProgramSpec GappSpec(GappArt g)
    {
        var an = g == GappAndroid; string N(string n) => g.Px + "-" + n; ProgramCmd C(string id, string label, Action<ProgramDocument> a, string? tip = null, int stufe = 1, bool haupt = false) => new(N(id), label, a, Primary: haupt, Tip: tip, Level: stufe) { NoKi = true };
        return new(g.Key, g.Studio, g.Name)
        {
            Sentence = an ? "Bildschirme zusammenklicken, sofort ausprobieren und als Kotlin-Projekt oder installierbare Web-App weitergeben." : "Apps für Fernseher und Uhr bauen, mit Steuerkreuz oder Krone ausprobieren und als Kotlin-Projekt weitergeben.",
            Folder = an ? "Android-Apps" : "TV- und Uhr-Apps", FillHeight = true, GroupLevels = new() { ["App"] = 0, ["Seite"] = 0, ["Daten"] = 0, ["Ansicht"] = 0 },
            Templates = [.. AppVorlagen.Alle.Where(v => v.Geraet == "handy" == an).Select(v => new ProgramTemplate(v.Id, v.Name, v.Hinweis, () => AppVorlagen.Neu(v.Id, BizJson.NewId("ap")).Json()))],
            Ribbon =
            [
                ("App", [
                    C("probe", "Ausprobieren", GappProbieren, "Die App startet von vorn (F5)", 0, true), C("fertig", "Fertigstellen", d => GappS(d).Modus = 4, "Name, Symbol, Version, Rechte und Prüfungen", 0),
                    C("pruefen", "Web-App im Browser prüfen", d => _ = GappWebPruefen(d, g), "Öffnet die Web-App unsichtbar in Edge oder Chrome und lädt sie ohne Server noch einmal"),
                    C("apk", "Test-App bauen (APK)", d => GappApk(d, g), "Braucht das Android-SDK auf diesem PC"), C("stop", "Bau oder Prüfung abbrechen", _ => { if (DdLaeuft(g.Key)) DdAbbrechen(g.Key); else _progMsg[g.Key] = "Gerade läuft nichts."; }),
                ]),
                ("Seite", [
                    C("seite", "Neue Seite", GappSeiteNeu, null, 0), C("regel", "Regel hinzufügen", d => GappRegelNeu(d), "Wenn …, dann …", 0), C("hoch", "Teil nach oben", d => GappTeilRuecken(d, -1)), C("runter", "Teil nach unten", d => GappTeilRuecken(d, 1)), C("teil-weg", "Teil löschen", d => GappTeilWeg(d)),
                    C("seite-weg", "Seite löschen", GappSeiteWeg), C("regel-weg", "Regel löschen", GappRegelWeg),
                ]),
                ("Daten", [
                    C("zahl", "Neue Zahl", d => GappDatenNeu(d, "zahl")), C("text", "Neuer Text", d => GappDatenNeu(d, "text")), C("janein", "Neues Ja oder Nein", d => GappDatenNeu(d, "janein")), C("liste", "Neue Liste", d => GappDatenNeu(d, "liste")), C("daten-weg", "Eintrag löschen", GappDatenWeg),
                    new ProgramCmd(N("bild"), "Bild einlesen …", d => _ = GappBildWaehlen(d, g), Tip: "JPG, PNG oder WebP. Aufnahmeort und Kameradaten werden entfernt", Level: 1) { NurPerson = true },
                ]),
                ("Ansicht", [.. GappModes.Take(3).Select((n, i) => C("v-" + i, n, d => GappS(d).Modus = i, null, 0))]),
            ],
            MainStep = d => N(GappS(d).Modus switch { 3 => "fertig", 4 => GappSdk() is not null ? "apk" : GappPlan(d).Geraet == "uhr" ? "probe" : "pruefen", _ => "probe" }),
            Exports = SkEigeneNamen(
            [
                new("kotlin", "Kotlin-Projekt (ZIP)", ".zip", (d, f) => { EwErwachsen(); var z = PixelSpielZip(GappKotlin(GappPlan(d))); return RzAtomic(f, t => File.WriteAllBytes(t, z)); }),
                new("web", "Web-App (ZIP)", ".zip", (d, f) => { EwErwachsen(); var p = GappPlan(d); if (p.Geraet == "uhr") throw new InvalidOperationException("Uhren haben keinen Browser für Web-Apps. Nimm das Kotlin-Projekt."); var z = PixelSpielZip(AppExport.Web(p)); return RzAtomic(f, t => File.WriteAllBytes(t, z)); }),
                new("liste", "Store-Checkliste (Text)", ".md", (d, f) => { var t0 = AppExport.Checkliste(GappPlan(d)); return RzAtomic(f, t => File.WriteAllText(t, t0, new System.Text.UTF8Encoding(false))); }),
            ], (_, _) => null),
            SimpleExports = 2, SimplePrefer = [N("probe"), N("seite"), N("regel"), N("fertig")],
            KiActions = [GappKiKnopf(g)], KiCheck = KiOderClaude(GappKiCheck, GappClaudeCheck), KiView = GappKiView, KiNurSicht = true, KiDarfSichern = true, KiLocked = ["kennung", "geraet", "bilder"],
            KiHint = "Mit „knopf.anlegen“ fügst du GENAU EINEN Knopf hinzu: text (Beschriftung), tat (Folge), dazu ziel, wert und seite, wenn sie gebraucht werden. Beispiele: text=+5, tat=plus, ziel=punkte, wert=5 oder text=Alles weg, tat=liste_leeren, ziel=einkauf. Nimm nur Ziele aus „daten“. Erlaubte Folgen (tat): " + string.Join(", ", AppPlan.Taten.Where(t => !t.Id.StartsWith("zeile_", StringComparison.Ordinal)).Select(t => $"{t.Id} = {t.Name}")) + ". „knopf.anlegen“ ist der einzige Schritt.",
            Menus = d => [new("App", [new(N("key-probe"), "Ausprobieren", () => ProgramRun(g.Key, () => GappProbieren(d)), "F5")])],
            FirstStep = new("Ausprobieren", "Bedien die App einmal. Danach baust du sie um.", GappProbieren, d => !GappS(d).Probiert && GappS(d).Modus != 3) { Befehl = N("probe") }, FirstStepStreifen = true,
            Workspace = d => GappWorkspace(d, g), DataCheck = d => { var p = GappPlan(d); if (p.Problem() is { } x) throw new BizDatenException(x); if (p.Geraet == "handy" != an) throw new BizDatenException(an ? "Das ist eine App für Fernseher oder Uhr. Öffne sie in „TV- & Uhr-Apps“." : "Das ist eine Handy-App. Öffne sie in „Android-Apps“."); },
            Properties = d => GappProperties(d, g),
            Status = d => { var p = GappPlan(d); return $"{AppPlan.Geraete.First(x => x.Id == p.Geraet).Name} · {(p.Seiten.Count == 1 ? "1 Seite" : p.Seiten.Count + " Seiten")} · {(p.Regeln.Count == 1 ? "1 Regel" : p.Regeln.Count + " Regeln")}" + (p.Hinweise() is { Count: > 0 } h ? " · " + h[0] : ""); },
            Help = "Bildschirme: links die Seiten, in der Mitte die App in echter Größe, rechts das gewählte Teil. Ziehen oder Alt mit Pfeiltasten verschiebt ein Teil, Entf löscht es. Verhalten: Wenn, falls, dann, ganz ohne Code. "
                 + "In Texten stehen Werte in geschweiften Klammern, zum Beispiel {betrag}. Mit .geld oder .zeit dahinter wird eine Zahl als Betrag oder Uhrzeit gezeigt, bei Listen gibt es .anzahl, .offen und .summe2. "
                 + (an ? "Fertigstellen: Name, Symbol und Version. " : "Ausprobieren: Beim Fernseher steuern nur Pfeiltasten, Eingabetaste und Esc, wie eine Fernbedienung. Bei der Uhr ist das Mausrad die Krone. Der Fokusweg zeigt, in welcher Reihenfolge das Steuerkreuz alles erreicht. ")
                 + "Eine fertige APK baut Trendo, wenn das Android-SDK auf dem PC liegt. Sonst baut sie GitHub oder Android Studio aus dem Kotlin-Projekt; der Weg steht in der Datei LIESMICH.md.",
        };
    }
    static byte[] PixelSpielZip(SortedDictionary<string, byte[]> dateien) => Trendo.Core.Spiele.Pixel.PixelExport.Zip(dateien);

    // ---------------- Arbeitsfläche ----------------

    Control GappWorkspace(ProgramDocument d, GappArt g)
    {
        EwVertraut(d); var p = GappPlan(d); var v = GappS(d); Control inhalt;
        if (p.Problem() is { } x) inhalt = P("Diese App lässt sich nicht anzeigen: " + x + " Strg+Z nimmt die letzte Änderung zurück.", Text);
        else inhalt = v.Modus switch { 1 => GappRegelnView(d, g, p), 2 => GappDatenView(d, g, p), 3 => GappProbeView(d, g, p), 4 => GappFertigView(d, g, p), _ => GappSeitenView(d, g, p) };
        var grid = WorkSurface.Mark(GtRahmen(g.Px + "-work", g.Key, g.Px, GtAnsichten(g.Key, g.Px, GappModes, v.Modus, i => { if (i == 3) GappProbieren(d); else v.Modus = i; }), inhalt),
            g.Px == "an" ? "Bildschirme in echten Gerätegrößen, Wenn-Dann-Regeln, Daten und bedienbare App (wie Android Studio und Kodular)"
                         : "Fernseher mit Steuerkreuz und Fokusweg, runde und eckige Uhr mit Krone, Wenn-Dann-Regeln (wie Compose for TV und Wear OS)"); DdStreifen(grid, g.Key, g.Px, false);
        BueroFileDrop(grid, g.Key, BueroExt(GappBildarten), "ein Bild", (doc, files) => GappBildLesen(doc, files[0])); return grid;
    }

    Control GappF(GappArt g, string name, string label, string wert, Action<string> commit, double breite = 220, bool multi = false) => GeldBeschriftet(label, GeldFeld(g.Key, g.Px + "-" + name, wert, label, commit, breite, multi));
    Control GappWahl(GappArt g, string name, string label, IEnumerable<(string Id, string Name)> liste, string aktiv, Action<string> setzen, double breite = 150, string? platz = null)
    { var l = liste.ToList(); return HbWahl(g.Px + "-" + name, label, [.. l.Select(x => x.Name.ReplaceLineEndings(" "))], l.FindIndex(x => x.Id == aktiv), i => ProgramRun(g.Key, () => setzen(l[i].Id)), breite, platz); }
    Control GappHaken(GappArt g, string name, string label, bool an, Action<bool> setzen)
    { var c = new CheckBox { Name = g.Px + "-" + name, Content = new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap }, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, label); c.IsCheckedChanged += (_, _) => ProgramRun(g.Key, () => setzen(c.IsChecked == true)); return c; }
    Button GappKnopf(GappArt g, string name, string label, Action click, string? tip = null) { var b = GeldKnopf(g.Px + "-" + name, label, () => ProgramRun(g.Key, click), tip); b.Margin = new Thickness(0, 0, Raster.A8, Raster.A8); return b; }
    /// <summary>Liste, in der die Pfeiltasten wandern und die Wahl sofort gilt.</summary>
    ListBox GappListe(GappArt g, string name, string label, IReadOnlyList<(string Id, string Text)> zeilen, string aktiv, Action<string> wahl)
    {
        name = g.Px + "-" + name; var l = new ListBox { Name = name, Background = Brushes.Transparent, ItemsSource = zeilen.Select(z => { var i = new ListBoxItem { Content = new TextBlock { Text = z.Text.ReplaceLineEndings(" "), TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text, Foreground = Text }, Padding = new Thickness(Raster.A8, 5) }; AutomationProperties.SetName(i, z.Text); return i; }).ToList() };
        ScrollViewer.SetHorizontalScrollBarVisibility(l, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); AutomationProperties.SetName(l, label); var nr = zeilen.ToList().FindIndex(z => z.Id == aktiv); l.SelectedIndex = nr;
        l.AttachedToVisualTree += (_, _) => { if (l.SelectedIndex >= 0) l.ScrollIntoView(l.SelectedIndex); if (_gaListe == name) { _gaListe = ""; UiThread.Post(() => (l.ContainerFromIndex(Math.Max(0, l.SelectedIndex)) ?? l).Focus(NavigationMethod.Directional)); } };
        l.SelectionChanged += (_, _) => { if (l.SelectedIndex < 0 || l.SelectedIndex == nr) return; nr = l.SelectedIndex; _gaListe = name; wahl(zeilen[nr].Id); Show(g.Key); }; return l;
    }

    /// <summary>Gerät, hell oder dunkel und Schriftgröße. Gilt für Bauen und Ausprobieren.</summary>
    WrapPanel GappGeraetLeiste(GappArt g, AppPlan p, GappSicht v)
    {
        var gr = GeraetSchirm.Groessen.Where(x => x.Geraet == p.Geraet).ToList(); var w = new WrapPanel(); if (gr.Count > 1) w.Children.Add(GappWahl(g, "groesse", "Gerät", gr.Select(x => (x.Id, x.Name)), gr.Any(x => x.Id == v.Groesse) ? v.Groesse : gr[0].Id, id => v.Groesse = id, 210));
        if (p.Geraet == "handy") w.Children.Add(GappWahl(g, "hell", "Farben", [("0", "Hell"), ("1", "Dunkel")], v.Dunkel ? "1" : "0", x => v.Dunkel = x == "1", 90)); w.Children.Add(GappWahl(g, "schrift", "Schrift", [("1", "Normal"), ("1.3", "Groß, 130 %"), ("2", "Sehr groß, 200 %")], v.Schrift switch { 1.3 => "1.3", 2 => "2", _ => "1" }, x => v.Schrift = double.Parse(x, System.Globalization.CultureInfo.InvariantCulture), 130)); return w;
    }

    Control GappSeitenView(ProgramDocument d, GappArt g, AppPlan p)
    {
        var v = GappS(d); var s = GappSeite(d, p); var t = s.Teile.FirstOrDefault(x => x.Id == v.Teil); var gr = new Grid { ColumnDefinitions = new("176,8,*,8,244") };
        var links = new Grid { RowDefinitions = new("*,Auto") }; links.Children.Add(GappListe(g, "seiten", "Seiten", [.. p.Seiten.Select(x => (x.Id, x.Name))], s.Id, id => { v.Seite = id; v.Teil = ""; }));
        var lu = new StackPanel { Children = { GappF(g, "s-name", "Name der Seite", s.Name, w => GappSeiteFeld(d, "name", w), 154), GappHaken(g, "s-wach", "Bildschirm bleibt an", s.Wach, an => GappSeiteFeld(d, "wach", an ? "1" : "0")) } }; if (p.Seiten.IndexOf(s) > 0) lu.Children.Add(GappKnopf(g, "s-frueher", "Weiter nach vorn", () => GappSeiteFeld(d, "frueher", ""), "Die erste Seite ist die Startseite")); Grid.SetRow(lu, 1); links.Children.Add(lu); gr.Children.Add(PgKarte(links, 0));

        var mitte = new Grid { RowDefinitions = new("Auto,*") }; var oben = GappGeraetLeiste(g, p, v); oben.Children.Insert(0, GappWahl(g, "teil-neu", "Hinzufügen", AppBau.TeilArten(p.Geraet).Select(a => (a.Id, a.Name)), "", a => GappTeilNeu(d, a), 140, "Teil wählen")); mitte.Children.Add(oben);
        var f = new GeraetSchirm(p, null, s.Id, v.Groesse, v.Dunkel, v.Schrift, v.Teil, p.Geraet == "tv" && v.Weg) { Name = g.Px + "-flaeche", Gewaehlt = id => { v.Teil = id; v.Fokus = true; Show(g.Key); }, Verschoben = (id, n) => ProgramRun(g.Key, () => { v.Teil = id; v.Fokus = true; GappTeilRuecken(d, n, id); }), Loeschen = id => ProgramRun(g.Key, () => GappTeilWeg(d, id)) };
        if (v.Fokus) { v.Fokus = false; f.AttachedToVisualTree += (_, _) => UiThread.Post(() => f.Focus()); } Grid.SetRow(f, 1); mitte.Children.Add(f); gr.Children.Add(PgKarte(mitte, 2));

        var r = new StackPanel { Name = g.Px + "-teil", Spacing = 2 };
        if (t is null) r.Children.Add(P(s.Teile.Count == 0 ? "Die Seite ist leer. Füg oben in der Mitte ein Teil hinzu." : "Klick auf dem Bildschirm ein Teil an. Hier änderst du dann Text und Verhalten.", Muted));
        else
        {
            var a = AppPlan.TeilArten.First(x => x.Id == t.Art); r.Children.Add(H(a.Name, Schrift.Zwischentitel));
            if (t.Art != "diashow") r.Children.Add(GappF(g, "t-text", t.Art switch { "liste" => "Text, wenn die Liste leer ist", "bild" => "Bildbeschreibung", "knopf" => "Beschriftung", "eingabe" or "zahlfeld" or "schalter" or "fortschritt" => "Beschriftung", _ => "Text" }, t.Text, w => GappTeilFeld(d, "text", w), 218, t.Art is "text" or "titel"));
            if (a.Ziel != "") r.Children.Add(GappWahl(g, "t-ziel", a.Ziel switch { "liste" => "Liste", "bild" => "Bild", _ => "Wert" }, p.Ziele(a.Ziel), t.Ziel, w => GappTeilFeld(d, "ziel", w), 200));
            if (t.Art is "diashow" or "fortschritt") r.Children.Add(GappF(g, "t-zahl", t.Art == "diashow" ? "Sekunden je Bild" : "Voll bei", $"{t.Zahl}", w => GappTeilFeld(d, "zahl", w), 100));
            if (t.Art == "knopf") r.Children.Add(GappHaken(g, "t-haupt", "Wichtigster Knopf", t.Haupt, an => GappTeilFeld(d, "haupt", an ? "1" : "0")));
            if (t.Art is not ("liste" or "bild" or "diashow" or "titel") && s.Teile.IndexOf(t) > 0) r.Children.Add(GappHaken(g, "t-neben", "Neben dem Teil davor", t.Neben, an => GappTeilFeld(d, "neben", an ? "1" : "0")));
            if (t.Art == "knopf") { var n = 0; foreach (var q in p.Regeln.Where(q => q.Wenn == "tippen" && q.Ziel == t.Id)) { r.Children.Add(P(p.RegelText(q), Muted)); n++; } if (n == 0) r.Children.Add(P("Der Knopf macht noch nichts.", K4Warn)); r.Children.Add(GappKnopf(g, "t-regel", n == 0 ? "Regel für diesen Knopf" : "Regel ansehen", () => { if (p.Regeln.FirstOrDefault(q => q.Wenn == "tippen" && q.Ziel == t.Id) is { } q) { v.Regel = q.Id; v.Modus = 1; } else GappRegelNeu(d, t.Id); })); }
            r.Children.Add(GappWerteHilfe(g, p));
        }
        gr.Children.Add(PgKarte(PgRollen(r), 4)); return gr;
    }
    Control GappWerteHilfe(GappArt g, AppPlan p)
    {
        var l = p.Werte.Select(w => "{" + w.Id + "}").Concat(p.Listen.Select(x => "{" + x.Id + ".anzahl}")).Append("{heute}").Append("{uhrzeit}").ToList(); var t = P("Werte im Text: " + string.Join("  ", l.Take(12)) + (l.Count > 12 ? " …" : ""), Muted); t.Name = g.Px + "-werte"; t.Margin = new Thickness(0, Raster.A8, 0, 0); return t;
    }

    Control GappRegelnView(ProgramDocument d, GappArt g, AppPlan p)
    {
        var r = GappRegel(d, p); var gr = new Grid { RowDefinitions = new("*,8,Auto") }; gr.Children.Add(PgKarte(GappListe(g, "regeln", "Regeln", [.. p.Regeln.Select((x, i) => (x.Id, $"{i + 1}. {p.RegelText(x)}"))], r?.Id ?? "", id => GappS(d).Regel = id), 0)); var sp = new StackPanel { Name = g.Px + "-regel-detail" };
        if (r is null) sp.Children.Add(P("Noch keine Regel. „Regel hinzufügen“ legt eine an.", Muted));
        else
        {
            void F(string n, string w, int nr = 0) => GappRegelFeld(d, n, w, nr); var a = AppPlan.Ausloeser.First(x => x.Id == r.Wenn);
            var wenn = new WrapPanel { Children = { GappWahl(g, "r-wenn", "Wenn", AppPlan.Ausloeser.Select(x => (x.Id, x.Name)), r.Wenn, w => F("wenn", w), 220) } }; if (a.Ziel != "") wenn.Children.Add(GappWahl(g, "r-ziel", a.Ziel switch { "knopf" => "Knopf", "liste" => "Liste", "seite" => "Seite", _ => "Wert" }, p.AusloeserZiele(r.Wenn), r.Ziel, w => F("ziel", w), 170));
            var pruefbar = p.Werte.Select(w => (w.Id, w.Id)).Concat(p.Listen.Select(l => (l.Id + ".anzahl", l.Id + ": Anzahl"))).ToList(); if (r.FallsWert != "" && pruefbar.All(x => x.Item1 != r.FallsWert)) pruefbar.Add((r.FallsWert, r.FallsWert));
            wenn.Children.Add(GappWahl(g, "r-falls", "Nur falls", new[] { ("", "Immer") }.Concat(pruefbar), r.FallsWert, w => F("falls", w), 130)); if (r.FallsWert != "") { wenn.Children.Add(GappWahl(g, "r-op", "Vergleich", AppPlan.Vergleiche, r.FallsOp, w => F("op", w), 150)); if (r.FallsOp is not ("leer" or "nichtleer")) wenn.Children.Add(GappF(g, "r-zu", "Vergleichswert", r.FallsZu, w => F("zu", w), 110)); }
            sp.Children.Add(wenn);
            for (var i = 0; i < r.Dann.Count; i++)
            {
                var t = r.Dann[i]; var nr = i; var x = AppPlan.Taten.First(q => q.Id == t.Was); var z = new WrapPanel { Children = { GappWahl(g, $"r-was-{i}", i == 0 ? "Dann" : "Und dann", AppPlan.Taten.Select(q => (q.Id, q.Name)), t.Was, w => F("was", w, nr), 220) } };
                if (x.Ziel != "") z.Children.Add(GappWahl(g, $"r-tziel-{i}", x.Ziel switch { "liste" => "Liste", "seite" => "Seite", _ => "Wert" }, p.Ziele(x.Ziel), t.Ziel, w => F("tziel", w, nr), 140));
                if (x.Text) z.Children.Add(GappF(g, $"r-text-{i}", t.Was switch { "oeffnen" => "Adresse mit https://", "liste_dazu" or "zeile_aendern" => "Spalten, getrennt mit |", "meldung" => "Text", "setze" => "Neuer Wert", _ => "Zahl oder {wert}" }, t.Text, w => F("text", w, nr), x.Ziel == "zahl" ? 120 : 260));
                if (r.Dann.Count > 1) z.Children.Add(GeldBeschriftet(" ", GappKnopf(g, $"r-weg-{i}", "Entfernen", () => F("weg", "", nr)))); sp.Children.Add(z);
            }
            var u = new WrapPanel(); if (r.Dann.Count < AppPlan.MaxTaten) u.Children.Add(GappKnopf(g, "r-dazu", "Weitere Folge", () => F("dazu", ""))); if (p.Regeln.IndexOf(r) > 0) u.Children.Add(GappKnopf(g, "r-frueher", "Regel früher", () => F("frueher", ""), "Regeln laufen von oben nach unten")); sp.Children.Add(u); sp.Children.Add(GappWerteHilfe(g, p));
        }
        var unten = GeldKarte(new ScrollViewer { Content = sp, MaxHeight = 280 }); unten.Padding = new Thickness(Raster.A12, Raster.A8); Grid.SetRow(unten, 2); gr.Children.Add(unten); return gr;
    }

    Control GappDatenView(ProgramDocument d, GappArt g, AppPlan p)
    {
        var v = GappS(d); if (v.Bild is { } neu)
            return GeldKarte(new StackPanel { Name = g.Px + "-bild-neu", Spacing = Raster.A8, MaxWidth = 520, HorizontalAlignment = HorizontalAlignment.Left, Children = {
                new Image { Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(neu.Jpeg)), MaxHeight = 260, HorizontalAlignment = HorizontalAlignment.Left }.Also(i => AutomationProperties.SetName(i, "Vorschau")), GappF(g, "bild-name", "Name", neu.Name, w => v.Bild = neu with { Name = PgText(w, 60) }, 300), GappF(g, "bild-herkunft", "Woher stammt das Bild?", neu.Herkunft, w => v.Bild = neu with { Herkunft = PgText(w, 200) }, 420),
                new WrapPanel { Children = { GappKnopf(g, "bild-ja", "Bild übernehmen", () => GappBildFertig(d)), GappKnopf(g, "bild-nein", "Abbrechen", () => v.Bild = null) } } } });
        var alle = p.Werte.Select(w => (w.Id, $"{w.Id} · {AppPlan.WertArten.First(a => a.Id == w.Art).Name}")).Concat(p.Listen.Select(l => (l.Id, $"{l.Id} · Liste"))).Concat(p.Bilder.Select(b => (b.Id, $"{b.Name} · Bild"))).ToList(); if (alle.All(x => x.Id != v.Daten)) v.Daten = alle.FirstOrDefault().Id ?? "";
        var links = new Grid { RowDefinitions = new("Auto,*") }; links.Children.Add(GappWahl(g, "daten-neu", "Hinzufügen", AppPlan.WertArten.Append(("liste", "Liste")), "", a => GappDatenNeu(d, a), 200, "Art wählen")); var li = GappListe(g, "daten", "Werte, Listen und Bilder", alle, v.Daten, id => v.Daten = id); Grid.SetRow(li, 1); links.Children.Add(li);
        var r = new StackPanel { Name = g.Px + "-daten-detail", Spacing = 2, MaxWidth = 620, HorizontalAlignment = HorizontalAlignment.Left }; void F(string n, string w) => GappDatenFeld(d, n, w);
        if (p.WertOf(v.Daten) is { } wert)
        {
            r.Children.Add(GappF(g, "d-name", "Name", wert.Id, w => F("name", w))); r.Children.Add(wert.Art == "janein" ? GappWahl(g, "d-start", "Am Anfang", [("ja", "Ja"), ("nein", "Nein")], wert.Start, w => F("start", w), 100) : GappF(g, "d-start", "Am Anfang", wert.Start, w => F("start", w)));
            r.Children.Add(GappHaken(g, "d-merken", "Auf dem Gerät merken", wert.Merken, an => F("merken", an ? "1" : "0")));
        }
        else if (p.ListeOf(v.Daten) is { } l)
        {
            r.Children.Add(GappF(g, "d-name", "Name", l.Id, w => F("name", w))); r.Children.Add(GappF(g, "d-spalten", "Spalten, getrennt mit Komma (höchstens 4)", string.Join(", ", l.Felder), w => F("spalten", w), 360)); var z = GeldFeld(g.Key, g.Px + "-d-zeilen", AppBau.ZeilenText(l), "Zeilen am Anfang", w => F("zeilen", w), 520, true); z.MinHeight = 140; z.MaxHeight = 320;
            r.Children.Add(GeldBeschriftet($"Zeilen am Anfang, eine je Eintrag{(l.Felder.Count > 1 ? ", Spalten mit | trennen" : "")}", z)); r.Children.Add(GappHaken(g, "d-merken", "Auf dem Gerät merken", l.Merken, an => F("merken", an ? "1" : "0")));
        }
        else if (p.BildOf(v.Daten) is { } b)
        {
            r.Children.Add(new Image { Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(b.Bytes()!)), MaxHeight = 240, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, Raster.A8) }.Also(i => AutomationProperties.SetName(i, b.Name))); r.Children.Add(GappF(g, "d-name", "Name", b.Name, w => F("name", w), 300)); r.Children.Add(GappF(g, "d-herkunft", "Herkunft", b.Herkunft, w => F("herkunft", w), 420));
        }
        else r.Children.Add(P("Noch keine Daten. Werte merken sich Zahlen und Texte, Listen sammeln Einträge.", Muted));
        if (v.Daten != "") { if (AppBau.Gebraucht(p, v.Daten) is { Count: > 0 } ge) r.Children.Add(P("Gebraucht von: " + string.Join(", ", ge.Take(6)) + (ge.Count > 6 ? " …" : ""), Muted)); else r.Children.Add(new WrapPanel { Children = { GappKnopf(g, "d-weg", "Löschen", () => GappDatenWeg(d)) } }); }
        var gr = new Grid { ColumnDefinitions = new("250,8,*") }; gr.Children.Add(PgKarte(links, 0)); var re = PgKarte(PgRollen(r), 2); re.Padding = new Thickness(Raster.A16, Raster.A12); gr.Children.Add(re); return gr;
    }

    Control GappProbeView(ProgramDocument d, GappArt g, AppPlan p)
    {
        var v = GappS(d); var plan = p.Json().ToJsonString(); if (v.Lauf is not { } lauf || lauf.Plan != plan) { var l = new AppLauf(p); l.Starten(); v.Lauf = lauf = (plan, l); v.Verlauf.Clear(); GappMerken(v, [.. l.Wirkung]); l.Wirkung.Clear(); }
        var s = new GeraetSchirm(p, lauf.Lauf, "", v.Groesse, v.Dunkel, v.Schrift, fokusweg: p.Geraet == "tv" && v.Weg) { Name = g.Px + "-app" }; var werte = new StackPanel { Name = g.Px + "-jetzt", Spacing = 4 }; var verlauf = new TextBlock { Name = g.Px + "-verlauf", TextWrapping = TextWrapping.Wrap, Foreground = Text, FontSize = Schrift.Text }; AutomationProperties.SetLiveSetting(verlauf, AutomationLiveSetting.Polite);
        void Neu()
        {
            werte.Children.Clear(); foreach (var w in p.Werte.Take(14)) werte.Children.Add(P($"{w.Id}: {(lauf.Lauf.Werte[w.Id] is { Length: > 0 } x ? PgText(x, 60) : "leer")}", Text)); foreach (var l in p.Listen) werte.Children.Add(P($"{l.Id}: {(lauf.Lauf.Listen[l.Id].Count is var n && n == 1 ? "1 Zeile" : n + " Zeilen")}", Text)); if (p.Werte.Count + p.Listen.Count == 0) werte.Children.Add(P("Diese App merkt sich nichts.", Muted));
            if (lauf.Lauf.Timer) werte.Children.Add(P("Der Timer läuft.", Text)); verlauf.Text = v.Verlauf.Count == 0 ? "Noch nichts. Bedien die App links." : string.Join("\n", v.Verlauf.AsEnumerable().Reverse().Take(6));
        }
        s.Geschehen = w => { GappMerken(v, w); Neu(); }; Neu(); if (v.Fokus) { v.Fokus = false; s.AttachedToVisualTree += (_, _) => s.ErsterFokus(); }
        var r = new StackPanel { Spacing = Raster.A8 }; r.Children.Add(new WrapPanel { Children = { GappKnopf(g, "neu", "Von vorn", () => GappProbieren(d)), GappKnopf(g, "zurueck", "Zurück", s.Zurueck, "Wie die Zurück-Taste am Gerät (Esc)") } });
        if (p.Geraet == "tv")
        {
            Button K(string n, string z, string sagt, int x, int y) { var b = GeldKnopf(g.Px + "-k-" + n, z, () => s.Kreuz(n), sagt); b.Focusable = false; b.Width = 76; b.Height = 40; b.Margin = new Thickness(2); b.Padding = default; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.VerticalContentAlignment = VerticalAlignment.Center; AutomationProperties.SetName(b, sagt); Grid.SetColumn(b, x); Grid.SetRow(b, y); return b; }
            r.Children.Add(new Grid { Name = g.Px + "-kreuz", ColumnDefinitions = new("Auto,Auto,Auto"), RowDefinitions = new("Auto,Auto,Auto"), HorizontalAlignment = HorizontalAlignment.Left, Children = { K("hoch", "Hoch", "Hoch", 1, 0), K("links", "Links", "Links", 0, 1), K("ok", "OK", "OK", 1, 1), K("rechts", "Rechts", "Rechts", 2, 1), K("runter", "Runter", "Runter", 1, 2) } });
            r.Children.Add(GappHaken(g, "weg", "Fokusweg zeigen", v.Weg, an => v.Weg = an)); var fehlt = AppFokus.Unerreichbar(AppFokus.Zeilen(p.SeiteOf(lauf.Lauf.Seite)!, l => lauf.Lauf.Listen[l].Count)); r.Children.Add(GtZeile(g.Px + "-weg-gut", fehlt.Count == 0 ? "Das Steuerkreuz erreicht alles auf dieser Seite." : "Nicht erreichbar: " + string.Join(", ", fehlt), fehlt.Count == 0));
        }
        if (p.Geraet == "uhr") r.Children.Add(new WrapPanel { Children = { GappKnopfStill(g, "krone-hoch", "Krone hoch", () => s.Krone(-1)), GappKnopfStill(g, "krone-runter", "Krone runter", () => s.Krone(1)) } });
        r.Children.Add(H("Was passiert", Schrift.Zwischentitel)); r.Children.Add(verlauf); r.Children.Add(H("Werte jetzt", Schrift.Zwischentitel)); r.Children.Add(werte);
        var mitte = new Grid { RowDefinitions = new("Auto,*") }; mitte.Children.Add(GappGeraetLeiste(g, p, v)); Grid.SetRow(s, 1); mitte.Children.Add(s); var gr = new Grid { ColumnDefinitions = new("*,8,264") }; gr.Children.Add(PgKarte(mitte, 0)); gr.Children.Add(PgKarte(PgRollen(r), 2)); return gr;
    }
    static Button GappKnopfStill(GappArt g, string name, string label, Action a) { var b = GeldKnopf(g.Px + "-" + name, label, a); b.Margin = new Thickness(0, 0, Raster.A8, Raster.A8); return b; }
    /// <summary>Im Studio wird nichts geöffnet und nichts vibriert. Es steht nur da, was die App am Gerät tun würde.</summary>
    static void GappMerken(GappSicht v, IReadOnlyList<string> wirkung)
    { foreach (var w in wirkung) v.Verlauf.Add(w.StartsWith("meldung:", StringComparison.Ordinal) ? "Meldung: " + w[8..] : w.StartsWith("oeffnen:", StringComparison.Ordinal) ? "Öffnet am Gerät: " + w[8..] : w == "vibrieren" ? "Das Gerät vibriert kurz." : "Zurück auf der ersten Seite beendet die App."); if (v.Verlauf.Count > 50) v.Verlauf.RemoveRange(0, v.Verlauf.Count - 50); }

    Control GappProperties(ProgramDocument d, GappArt g)
    {
        var p = GappPlan(d); var sp = new StackPanel { Spacing = 6 }; sp.Children.Add(H("App", Schrift.Zwischentitel)); sp.Children.Add(GappF(g, "e-name", "Name", p.Name, w => GappAppFeld(d, "name", w))); sp.Children.Add(GappF(g, "e-farbe", "Farbe", p.Farbe, w => GappAppFeld(d, "farbe", w), 110));
        sp.Children.Add(GappWahl(g, "e-symbol", "Symbol", AppSymbole.Alle.Select(s => (s.Id, s.Name)), p.Symbol, w => GappAppFeld(d, "symbol", w))); foreach (var h in p.Hinweise().Take(5)) sp.Children.Add(P(h, K4Warn)); return sp;
    }
}
