using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Mods;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.App;

/// <summary>T-0824a (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Mods für eigene Spiele“ (STUDIO-MODS-01). Nur für Spiele aus „Pixel-Spiele“ und Browserspiele aus „Spiele bauen“.
/// Kern: <see cref="ModWerk"/> (anwenden, prüfen, vergleichen) und <see cref="ModPaket"/> (Paketdatei, nur Daten). Das Originalspiel wird nie geändert.
/// Vorbilder nur nach Arbeitsweise: Mod Organizer 2, Vortex, mod.io, Steam Workshop. Kein Hochladen, keine fremden Spiele.</summary>
public partial class MainWindow
{
    public const string ModsKey = "mods-programm";
    public const string ModsStudio = "STUDIO-MODS-01";
    public static readonly string[] MoModes = ["Mods", "Inhalt", "Prüfen", "Spielen"];

    /// <summary>Was in einem Dokument gerade gewählt ist (nicht gespeichert).</summary>
    public sealed class MoSicht
    {
        public int Modus, Quelle; public string ModId = "", Schluessel = "", Art = ""; public bool Geprueft;
        public (string Stand, PixelSpielFlaeche? Pixel, PlatformSim? Sim)? Lauf; public Mod? Wartet; public (string Ziel, string Name, byte[] Png, string Quelle, string Lizenz)? Png;
    }
    readonly Dictionary<string, MoSicht> _moSicht = []; string _moListe = "";

    private void InitMods() => RegisterProgram(KreativTabs, MoSpec(), "mod", "mods", "modding", "spiel verändern", "spiel erweitern", "ladereihenfolge", "mod paket", "trendomod", "erweiterung für spiel");

    // ---------------- Zustand ----------------

    public static ModWerk MoWerk(ProgramDocument d) => ModWerk.Aus(d.Data);
    static void MoPruefeDaten(ProgramDocument d) { if (MoWerk(d).Problem() is { } p) throw new BizDatenException(p); }
    public MoSicht MoS(ProgramDocument d) { if (!_moSicht.TryGetValue(d.Id, out var s)) _moSicht[d.Id] = s = new(); return s; }
    Mod? MoMod(ProgramDocument d, ModWerk w) { var v = MoS(d); var m = w.ModOf(v.ModId) ?? w.Mods.FirstOrDefault(); v.ModId = m?.Id ?? ""; return m; }
    Mod MoMuss(ProgramDocument d, ModWerk w) => MoMod(d, w) ?? throw new InvalidOperationException("Leg zuerst einen Mod an.");

    /// <summary>Eine Änderung = ein Rückgängig-Schritt. Passt die Form danach nicht, bleibt alles, wie es war.</summary>
    public void MoAendern(ProgramDocument d, string label, Action<ModWerk> change)
    {
        var w = MoWerk(d); change(w);
        if (w.Problem() is { } p) throw new ArgumentException(p);
        GeldSetzen(d, label, w.Json());
    }

    // ---------------- Spiel wählen ----------------

    public sealed record MoQuelle(string Name, string Wo, Func<ModSpiel> Laden);
    static ModSpiel MoLade(string studio, ProgramDocument q) => studio == PixelStudio ? ModWerk.AusPixel(PgSpiel(q)) : ModWerk.AusSpiele(q.Data);
    /// <summary>Eigene Spiele: offene Dokumente beider Programme und die zuletzt gespeicherten Dateien. Gelesen wird erst bei der Auswahl.</summary>
    public List<MoQuelle> MoQuellen()
    {
        var l = new List<MoQuelle>();
        foreach (var (key, studio, name) in new[] { (PixelKey, PixelStudio, "Pixel-Spiele"), (GK, "CORE-06", "Spiele bauen") })
        {
            var offen = ProgramDocs(key); foreach (var q in offen) l.Add(new(key == GK && q.Text("title") is { Length: > 0 } t ? t : key == PixelKey ? PgText(q.Data["name"]?.ToString(), 60) : q.Title, name + ", geöffnet", () => MoLade(studio, q)));
            foreach (var f in ProgRecent.Get(studio).Where(f => offen.All(q => !string.Equals(q.Path, f, StringComparison.OrdinalIgnoreCase)))) l.Add(new(Path.GetFileNameWithoutExtension(f), name + ", gespeichert", () => MoLade(studio, ProgramDocument.Load(f, studio))));
        }
        return l;
    }
    public void MoSpielWaehlen(ProgramDocument d, MoQuelle q)
    {
        if (MoWerk(d).Mods.Count > 0) throw new InvalidOperationException("Diese Werkbank gehört schon zu einem Spiel. Öffne für ein anderes Spiel ein neues Dokument.");
        var s = q.Laden(); MoAendern(d, "Spiel gewählt", w => { w.Spiel = s; ModBau.Neu(w); }); d.Title = "Mods für " + s.Name; MoS(d).Modus = 1;
        _progMsg[ModsKey] = $"„{s.Name}“ ist gewählt, der erste Mod ist angelegt. Das Spiel selbst bleibt, wie es ist.";
    }
    void MoSpielNehmen(ProgramDocument d) { var l = MoQuellen(); if (l.Count == 0) throw new InvalidOperationException("Bau oder öffne zuerst ein Spiel in „Pixel-Spiele“ oder „Spiele bauen“."); MoSpielWaehlen(d, l[Math.Clamp(MoS(d).Quelle, 0, l.Count - 1)]); }
    public void MoNeuLaden(ProgramDocument d)
    {
        var w = MoWerk(d); if (w.Spiel.Daten is null) throw new InvalidOperationException("Wähl zuerst ein Spiel."); ModSpiel? neu = null;
        foreach (var q in MoQuellen()) try { var s = q.Laden(); if (s.Art == w.Spiel.Art && s.Kennung == w.Spiel.Kennung) { neu = s; break; } } catch (Exception e) when (e is ArgumentException or InvalidDataException or IOException or InvalidOperationException) { continue; } // Spiele ohne Mod-Möglichkeit überspringen
        if (neu is null) throw new InvalidOperationException($"„{w.Spiel.Name}“ ist nicht geöffnet und nicht unter den zuletzt benutzten Dateien. Öffne es im Programm und versuch es noch einmal.");
        MoAendern(d, "Original neu geladen", x => x.Spiel = neu); var p = MoWerk(d).Probleme(); _progMsg[ModsKey] = p.Count == 0 ? "Das Original ist auf dem neuesten Stand. Alle eingeschalteten Mods passen." : "Das Original ist auf dem neuesten Stand. " + p[0];
    }

    // ---------------- Mods ----------------

    public void MoNeu(ProgramDocument d) { var id = ""; MoAendern(d, "Mod angelegt", w => id = ModBau.Neu(w).Id); var v = MoS(d); (v.ModId, v.Modus) = (id, 0); }
    public void MoWeg(ProgramDocument d) { var n = ""; MoAendern(d, "Mod gelöscht", w => { var m = MoMuss(d, w); n = m.Name; w.Mods.Remove(m); foreach (var k in w.Vorrang.Where(x => x.Value == m.Id).Select(x => x.Key).ToList()) w.Vorrang.Remove(k); }); MoS(d).ModId = ""; _progMsg[ModsKey] = $"„{n}“ gelöscht. Strg+Z holt ihn zurück."; }
    public void MoSchalten(ProgramDocument d) { var an = false; var n = ""; MoAendern(d, "Mod geschaltet", w => { var m = MoMuss(d, w); an = m.An = !m.An; n = m.Name; }); _progMsg[ModsKey] = $"„{n}“ ist {(an ? "eingeschaltet" : "ausgeschaltet")}."; }
    public void MoSchieben(ProgramDocument d, int um) => MoAendern(d, "Reihenfolge geändert", w => { var i = w.Mods.IndexOf(MoMuss(d, w)); var z = i + um; if (z < 0 || z >= w.Mods.Count) throw new InvalidOperationException(um < 0 ? "Der Mod steht schon ganz vorn." : "Der Mod steht schon ganz hinten."); (w.Mods[i], w.Mods[z]) = (w.Mods[z], w.Mods[i]); });
    public void MoOrdnen(ProgramDocument d) { var anders = false; MoAendern(d, "Reihenfolge geordnet", w => anders = w.Ordnen()); _progMsg[ModsKey] = anders ? "Benötigte Mods stehen jetzt vor den Mods, die sie brauchen." : "Die Reihenfolge passt schon."; }
    public void MoFeld(ProgramDocument d, string feld, string wert) => MoAendern(d, "Mod geändert", w =>
    {
        var m = MoMuss(d, w);
        switch (feld)
        {
            case "name": m.Name = PgText(wert, 60); break; case "version": m.Version = PgText(wert, 20); break; case "autor": m.Autor = PgText(wert, 60); break; case "lizenz": m.Lizenz = PgText(wert, 200); break;
            case "text": m.Text = wert.Replace("\r\n", "\n").Replace('\t', ' ').Trim() is var t && t.Length > 1000 ? t[..1000] : t; break;
            case "braucht": { var q = w.ModOf(wert) ?? throw new ArgumentException("Diesen Mod gibt es nicht."); if (m.Braucht.All(b => b.Id != q.Id)) m.Braucht.Add(new() { Id = q.Id, Name = q.Name, Ab = q.Version }); break; }
            case "brauchtweg": m.Braucht.RemoveAll(b => b.Id == wert); break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void MoVorrang(ProgramDocument d, string schluessel, string modId) => MoAendern(d, "Gewinner gewählt", w => { if (modId == "") w.Vorrang.Remove(schluessel); else w.Vorrang[schluessel] = modId; });

    // ---------------- Inhalt ----------------

    public void MoWert(ProgramDocument d, string id, string wert) => MoAendern(d, "Wert geändert", w => ModBau.Wert(w, MoMuss(d, w), id, PgZahl(wert, "Wert")));
    public void MoFigur(ProgramDocument d, string id, string feld, string wert) => MoAendern(d, "Figur geändert", w => ModBau.Figur(w, MoMuss(d, w), id, a =>
    { switch (feld) { case "name": a.Name = PgText(wert, 40); break; case "tempo": a.Tempo = PgZahl(wert, "Tempo"); break; case "leben": a.Leben = PgZahl(wert, "Leben"); break; case "verhalten": a.Verhalten = wert; if (wert != "steht") a.Fest = false; break; default: throw new ArgumentException("Unbekanntes Feld."); } }));
    public void MoHerkunft(ProgramDocument d, string schluessel, string feld, string wert) => MoAendern(d, "Herkunft geändert", w => { var e = MoMuss(d, w).Eintraege.First(x => x.Schluessel == schluessel); if (feld == "quelle") e.Quelle = PgText(wert, 200); else e.Lizenz = PgText(wert, 200); });
    public void MoVerwerfen(ProgramDocument d)
    { var n = ""; MoAendern(d, "Änderung verworfen", w => { var m = MoMuss(d, w); var e = m.Eintraege.FirstOrDefault(x => x.Schluessel == MoS(d).Schluessel) ?? throw new InvalidOperationException("Wähl unter „Inhalt“ einen Eintrag, den dieser Mod ändert."); n = PgText(e.Name, 60); m.Eintraege.Remove(e); }); _progMsg[ModsKey] = $"„{n}“ ist nicht mehr im Mod. Strg+Z holt die Änderung zurück."; }

    public void MoPng(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(ModsKey, "Bild einlesen")) return;
        var w = MoWerk(d); MoMuss(d, w); var v = MoS(d); if (!v.Schluessel.StartsWith("bild:", StringComparison.Ordinal)) throw new InvalidOperationException("Wähl unter „Inhalt“ zuerst das Bild, das ersetzt werden soll.");
        var b = GtBytesDatei(datei, [".png"], ModPaket.MaxBild); PixelImport.PngMasse(b); v.Png = (v.Schluessel[5..], PgText(Path.GetFileNameWithoutExtension(datei), 40), b, "", ""); v.Modus = 1; _progMsg.Remove(ModsKey);
    }
    public void MoPngFertig(ProgramDocument d)
    {
        if (NurPersonSperre(ModsKey, "Bild einlesen")) return;
        var v = MoS(d); if (v.Png is not { } p) return; var h = new List<string>(); MoAendern(d, "Bild ersetzt", w => h = ModBau.Bild(w, MoMuss(d, w), p.Ziel, p.Png, p.Quelle, p.Lizenz, PgPng));
        v.Png = null; _progMsg[ModsKey] = "Das Bild ist im Mod ersetzt. Im Original bleibt das alte." + (h.Count > 0 ? " " + string.Join(" ", h) : "");
    }
    async Task MoPngWaehlen(ProgramDocument d)
    { if (NurPersonSperre(ModsKey, "Bild einlesen")) return; if (await PickMediaFile("mo-png", "Bild (PNG)", ["*.png"]) is { } f) ProgramRun(ModsKey, () => MoPng(d, f)); }

    /// <summary>Öffnet das Spiel mit diesem Mod als eigenes Dokument im Ursprungsprogramm. Das Original bleibt zu.</summary>
    public void MoArbeitskopie(ProgramDocument d)
    {
        var w = MoWerk(d); var m = MoMuss(d, w); var daten = w.Anwenden(m, true); var id = BizJson.NewId("kopie"); var pixel = w.Spiel.Art == "pixel"; var key = pixel ? PixelKey : GK; var stand = w.Stand(m);
        if (!pixel) { ModWerk.BilderAblegen(daten, Path.Combine(_core.DataRoot, "programme", "mod-bilder", id)); daten["modArbeit"] = id; } else { daten["kennung"] = id; daten["name"] = PgText(w.Spiel.Name, 60); }
        MoAendern(d, "Arbeitskopie geöffnet", x => { var q = x.ModOf(m.Id)!; (q.Arbeit, q.ArbeitStand) = (id, stand); });
        var neu = ProgramNew(key, "leer"); neu.Title = PgText("Arbeitskopie " + m.Name, 80); GeldSetzen(neu, "Arbeitskopie", daten);
        _progMsg[key] = $"Arbeitskopie für den Mod „{m.Name}“. Ändere, was du willst. Danach im Programm „Mods für eigene Spiele“ auf „Änderungen übernehmen“."; _progMsg[ModsKey] = "Die Arbeitskopie ist offen. Nach dem Umbauen hier „Änderungen übernehmen“ wählen."; Show(key);
    }
    public void MoUebernehmen(ProgramDocument d)
    {
        var w = MoWerk(d); var m = MoMuss(d, w); if (m.Arbeit == "") throw new InvalidOperationException("Öffne zuerst eine Arbeitskopie und ändere darin etwas.");
        var q = w.Spiel.Art == "pixel" ? ProgramDocs(PixelKey).FirstOrDefault(x => x.Data["kennung"]?.ToString() == m.Arbeit) : ProgramDocs(GK).FirstOrDefault(x => x.Data["modArbeit"]?.ToString() == m.Arbeit);
        if (q is null) throw new InvalidOperationException("Die Arbeitskopie ist nicht mehr offen. Öffne sie wieder oder leg eine neue an.");
        if (w.Stand(m) != m.ArbeitStand) throw new InvalidOperationException("Das Spiel oder ein Mod davor hat sich seit der Arbeitskopie geändert. Leg eine neue Arbeitskopie an, sonst gingen diese Änderungen verloren.");
        var h = new List<string>(); var n = 0; MoAendern(d, "Änderungen übernommen", x => { var z = x.ModOf(m.Id)!; h = x.Uebernehmen(z, q.Data); n = z.Eintraege.Count; }); MoS(d).Modus = 1; MoS(d).Art = "geaendert";
        _progMsg[ModsKey] = (n == 0 ? "In der Arbeitskopie ist nichts anders als im Spiel. Der Mod ist leer." : n == 1 ? "Übernommen. Der Mod ändert 1 Inhalt." : $"Übernommen. Der Mod ändert {n} Inhalte.") + (h.Count > 0 ? " " + string.Join(" ", h) : "");
    }

    // ---------------- Pakete ----------------

    /// <summary>Liest ein Paket. Gibt es den Mod schon, fragt Trendo erst. Neue Mods kommen ausgeschaltet dazu.</summary>
    public void MoEinlesen(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(ModsKey, "Mod-Paket einlesen")) return;
        var w = MoWerk(d); if (w.Spiel.Daten is null) throw new InvalidOperationException("Wähl zuerst das Spiel, zu dem der Mod gehört.");
        var m = ModPaket.Lade(GtBytesDatei(datei, [ModPaket.Endung], ModPaket.MaxPaket), w.Spiel, PgPng); var v = MoS(d); v.Modus = 0;
        if (w.ModOf(m.Id) is not null) { v.Wartet = m; _progMsg.Remove(ModsKey); return; }
        MoAendern(d, "Mod eingelesen", x => x.Mods.Add(m)); v.ModId = m.Id; _progMsg[ModsKey] = $"„{m.Name}“ {m.Version} ist eingelesen und noch ausgeschaltet. Sieh dir den Inhalt an und schalte ihn ein.";
    }
    public void MoErsetzen(ProgramDocument d)
    {
        if (NurPersonSperre(ModsKey, "Mod ersetzen")) return;
        var v = MoS(d); if (v.Wartet is not { } m) return; MoAendern(d, "Mod ersetzt", x => { var i = x.Mods.FindIndex(q => q.Id == m.Id); if (i < 0) x.Mods.Add(m); else x.Mods[i] = m; });
        v.Wartet = null; v.ModId = m.Id; _progMsg[ModsKey] = $"„{m.Name}“ ist durch Version {m.Version} ersetzt und ausgeschaltet. Strg+Z holt die alte Fassung zurück.";
    }
    async Task MoEinlesenWaehlen(ProgramDocument d)
    { if (NurPersonSperre(ModsKey, "Mod-Paket einlesen")) return; if (await PickMediaFile("mo-paket", "Mod-Paket aus Trendo", ["*" + ModPaket.Endung]) is { } f) ProgramRun(ModsKey, () => MoEinlesen(d, f)); }

    // ---------------- Spielen und weitergeben ----------------

    static void MoBereit(ModWerk w) { if (w.Spiel.Daten is null) throw new InvalidOperationException("Wähl zuerst ein Spiel."); if (w.Probleme() is { Count: > 0 } p) throw new InvalidOperationException(p[0]); }
    public void MoSpielen(ProgramDocument d)
    {
        var w = MoWerk(d); MoBereit(w); if (w.Spiel.Art == "spiele" && w.Spiel.Daten!["browser"]?.ToString() != "plattform") throw new InvalidOperationException("Diese Spielart läuft nur im Browser. Nimm „Datei, Exportieren, Spiel mit Mods (ZIP)“ und öffne darin index.html.");
        var v = MoS(d); v.Lauf = null; v.Modus = 3; v.Geprueft = true;
    }
    /// <summary>Dateien des Spiels mit eingebauten Mods. Das Original wird nur gelesen.</summary>
    static byte[] MoSpielZip(ModWerk w)
    {
        MoBereit(w); foreach (var m in w.Mods.Where(m => m.An)) ModPaket.LizenzPflicht(m); var utf = new System.Text.UTF8Encoding(false);
        if (w.Spiel.Art == "pixel") return PixelExport.Zip([new("MODS.txt", utf.GetBytes(w.ModListe())), new("spiel.html", utf.GetBytes(MoHtml(w)))]);
        using var tmp = TempDir.Create("trendo-mod-"); var ordner = w.BaueSpiele(tmp.Path); return File.ReadAllBytes(GameStudio.Export(ordner, Path.Combine(tmp.Path, "zip")));
    }
    static string MoHtml(ModWerk w)
    {
        MoBereit(w); foreach (var m in w.Mods.Where(m => m.An)) ModPaket.LizenzPflicht(m);
        return w.Spiel.Art == "pixel" ? PixelExport.Html(PixelSpiel.Aus(w.Anwenden())) : throw new InvalidOperationException("Eine einzelne HTML-Datei gibt es nur für Pixel-Spiele. Nimm „Spiel mit Mods (ZIP)“.");
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction MoKiWert => new(new AssistAction("mod.wert", "Im gewählten Mod einen Wert oder eine Figur ändern",
        ["mod", "leben", "tempo", "sprung", "schneller", "langsamer", "leichter", "schwerer", "zeit", "figur"],
        [new AssistParam("ziel", "Name aus „werte“ oder „figuren“"), new AssistParam("zahl", "Neuer Wert als ganze Zahl"), new AssistParam("feld", "Nur bei Figuren: tempo oder leben", Required: false)]),
        (d, a) =>
        {
            string V(string k) => (a.GetValueOrDefault(k) ?? "").Trim().Trim('„', '“', '"'); var ziel = V("ziel"); var w = MoWerk(d); var m = MoMuss(d, w); var e = ModWerk.Inhalte(w.Spiel.Art, w.Anwenden(m, true)).Where(x => x.Art is "wert" or "art").ToList();
            var t = e.FirstOrDefault(x => MoKiName(w, x).Equals(ziel, StringComparison.OrdinalIgnoreCase)) ?? e.FirstOrDefault(x => x.Name.Equals(ziel, StringComparison.OrdinalIgnoreCase)) ?? e.FirstOrDefault(x => x.Art == "wert" && x.Ziel.Equals(ziel, StringComparison.OrdinalIgnoreCase)) ?? throw new ArgumentException($"„{PgText(ziel, 60)}“ gibt es in diesem Spiel nicht.");
            if (t.Art == "wert") MoWert(d, t.Ziel, V("zahl")); else if (V("feld").ToLowerInvariant() is "tempo" or "leben") MoFigur(d, t.Ziel, V("feld").ToLowerInvariant(), V("zahl")); else throw new ArgumentException("Bei einer Figur geht nur tempo oder leben.");
            _progMsg[ModsKey] = $"KI: {t.Name}{(t.Art == "art" ? ", " + (V("feld").ToLowerInvariant() == "tempo" ? "Tempo" : "Leben") : "")} ist im Mod „{m.Name}“ jetzt {V("zahl")}.";
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ ändert sich der Mod. Das Originalspiel bleibt, wie es ist. Ein Rückgängig-Schritt nimmt alles zurück." };

    /// <summary>Nach jeder KI-Änderung: Nur ein Wert oder Tempo und Leben einer Figur in genau einem Mod dürfen anders sein.</summary>
    public static string? MoKiCheck(JsonObject vorher, JsonObject nachher)
    {
        const string nein = "Die KI darf im Mod nur einen Wert oder Tempo und Leben einer Figur ändern. Alles andere machst du selbst."; var a = ModWerk.Aus(vorher); var b = ModWerk.Aus(nachher); if (a.Mods.Count != b.Mods.Count) return nein; var n = 0;
        for (var i = 0; i < a.Mods.Count; i++)
            foreach (var e in b.Mods[i].Eintraege.ToList())
            {
                var alt = a.Mods[i].Eintraege.FirstOrDefault(x => x.Schluessel == e.Schluessel); if (alt is not null && alt.Inhalt.ToJsonString() == e.Inhalt.ToJsonString()) continue;
                if (e.Art is not ("wert" or "art") || ++n > 1) return nein;
                if (e.Art == "art") { var basis = alt ?? ModWerk.Inhalte(a.Spiel.Art, a.Anwenden(a.Mods[i])).FirstOrDefault(x => x.Schluessel == e.Schluessel); if (basis is null) return nein; var x = basis.Inhalt.DeepClone().AsObject(); var y = e.Inhalt.DeepClone().AsObject(); foreach (var k in new[] { "tempo", "leben" }) { x.Remove(k); y.Remove(k); } if (x.ToJsonString() != y.ToJsonString()) return nein; }
                if (alt is null) b.Mods[i].Eintraege.Remove(e); else e.Inhalt = alt.Inhalt.DeepClone().AsObject();
            }
        return a.Json().ToJsonString() == b.Json().ToJsonString() ? null : nein;
    }
    static string MoKiName(ModWerk w, ModEintrag x) => w.Spiel.Art == "pixel" && PixelSpiel.Aus(w.Spiel.Daten) is var s && s.ArtOf(x.Ziel) is { } a ? s.KiName(a) : x.Name;
    /// <summary>Die KI sieht keine Namen aus eingelesenen Mods: Sie könnten Anweisungen enthalten.</summary>
    static JsonObject MoKiView(JsonObject data)
    {
        var w = ModWerk.Aus(data); var o = new JsonObject { ["modliste"] = new JsonArray([.. w.Mods.Select((m, i) => (JsonNode)$"{(m.Fremd ? $"Eingelesener Mod {i + 1}" : m.Name)} {m.Version}{(m.An ? "" : ", aus")}")]) }; if (w.Spiel.Daten is null) return o;
        var e = w.Original(); o["werte"] = new JsonArray([.. e.Where(x => x.Art == "wert").Select(x => (JsonNode)$"{x.Name}: {x.Inhalt["wert"]}")]); o["figuren"] = new JsonArray([.. e.Where(x => x.Art == "art").Select(x => (JsonNode)$"{MoKiName(w, x)}: tempo {x.Inhalt["tempo"]}, leben {x.Inhalt["leben"]}")]); return o;
    }

    ProgramSpec MoSpec() => new(ModsKey, ModsStudio, "Mods für eigene Spiele")
    {
        Sentence = "Eigene Spiele mit Mods verändern, ordnen, testen und als Paket weitergeben. Das Original bleibt, wie es ist.",
        Folder = "Mods", FillHeight = true, GroupLevels = new() { ["Mod"] = 0, ["Inhalt"] = 0, ["Ansicht"] = 0 },
        Templates = [new ProgramTemplate("leer", "Eigenes Spiel", "Ein Spiel aus „Pixel-Spiele“ oder „Spiele bauen“ wählen", () => new ModWerk().Json()), new ProgramTemplate("beispiel", "Beispiel", "Hüpfspiel mit zwei fertigen Mods zum Ausprobieren", () => ModBau.Beispiel().Json())],
        Ribbon =
        [
            ("Mod", [
                new ProgramCmd("mo-spiel-nehmen", "Dieses Spiel nehmen", MoSpielNehmen, Tip: "Das links gewählte eigene Spiel", Primary: true) { NoKi = true },
                new ProgramCmd("mo-spielen", "Mit Mods spielen", MoSpielen, Tip: "Alle eingeschalteten Mods (F5)") { NoKi = true },
                new ProgramCmd("mo-neu", "Neuer Mod", MoNeu) { NoKi = true },
                new ProgramCmd("mo-schalten", "Ein- oder ausschalten", MoSchalten, Level: 1) { NoKi = true },
                new ProgramCmd("mo-hoch", "Früher laden", d => MoSchieben(d, -1), Level: 1) { NoKi = true },
                new ProgramCmd("mo-runter", "Später laden", d => MoSchieben(d, 1), Tip: "Der spätere Mod gewinnt", Level: 1) { NoKi = true },
                new ProgramCmd("mo-ordnen", "Reihenfolge ordnen", MoOrdnen, Tip: "Benötigte Mods nach vorn", Level: 1) { NoKi = true },
                new ProgramCmd("mo-weg", "Mod löschen", MoWeg, Level: 1) { NoKi = true },
                new ProgramCmd("mo-paket", "Mod-Paket einlesen …", d => _ = MoEinlesenWaehlen(d), Tip: "Eine .trendomod-Datei für dieses Spiel", Level: 1) { NurPerson = true },
            ]),
            ("Inhalt", [
                new ProgramCmd("mo-kopie", "Arbeitskopie öffnen", MoArbeitskopie, Tip: "Spiel mit diesem Mod im Ursprungsprogramm umbauen") { NoKi = true },
                new ProgramCmd("mo-holen", "Änderungen übernehmen", MoUebernehmen, Tip: "Alles, was in der Arbeitskopie anders ist, kommt in den Mod") { NoKi = true },
                new ProgramCmd("mo-verwerfen", "Änderung verwerfen", MoVerwerfen, Level: 1) { NoKi = true },
                new ProgramCmd("mo-png", "Bild durch PNG ersetzen …", d => _ = MoPngWaehlen(d), Level: 1) { NurPerson = true },
                new ProgramCmd("mo-original", "Original neu laden", MoNeuLaden, Tip: "Wenn du das Spiel inzwischen weitergebaut hast", Level: 1) { NoKi = true },
            ]),
            ("Ansicht", [.. MoModes.Take(3).Select((n, i) => new ProgramCmd("mo-v-" + i, n, d => MoS(d).Modus = i) { NoKi = true })]),
        ],
        MainStep = d => { var w = MoWerk(d); var m = w.Mods; return w.Spiel.Daten is null ? "mo-spiel-nehmen" : m.Count == 0 ? "mo-neu" : m.Any(x => x.Eintraege.Count > 0) ? MoS(d).Modus == 3 ? "mo-v-0" : "mo-spielen" : m.Any(x => x.Arbeit != "") ? "mo-holen" : "mo-kopie"; },
        Exports = SkEigeneNamen(
        [
            new("paket", "Mod als Paket", ModPaket.Endung, (d, f) => { var w = MoWerk(d); var b = ModPaket.Schreibe(w.Spiel, MoMuss(d, w)); return RzAtomic(f, t => File.WriteAllBytes(t, b)); }),
            new("zip", "Spiel mit Mods (ZIP)", ".zip", (d, f) => { var b = MoSpielZip(MoWerk(d)); return RzAtomic(f, t => File.WriteAllBytes(t, b)); }),
            new("html", "Pixel-Spiel mit Mods (HTML)", ".html", (d, f) => { var h = MoHtml(MoWerk(d)); return RzAtomic(f, t => File.WriteAllText(t, h, new System.Text.UTF8Encoding(false))); }),
        ], (d, n) => n == "paket" ? SkStueck("Mod ", MoMuss(d, MoWerk(d)).Id, MoWerk(d).Mods.Select(m => (m.Id, m.Name))) : null),
        SimpleExports = 2, SimplePrefer = ["mo-spiel-nehmen", "mo-spielen", "mo-neu", "mo-kopie", "mo-holen"],
        KiActions = [MoKiWert], KiCheck = KiOderClaude(MoKiCheck, MoClaudeCheck), KiView = MoKiView, KiNurSicht = true, KiDarfSichern = true,
        KiHint = "Mit „mod.wert“ änderst du GENAU EINEN Wert im gewählten Mod: ziel (Name aus „werte“ oder „figuren“) und zahl. Bei Figuren dazu feld=tempo oder feld=leben. Beispiel: ziel=Leben der Spielfigur, zahl=5. Das Originalspiel bleibt. „mod.wert“ ist der einzige Schritt.",
        Menus = d => [new("Spiel", [new("mo-key-spielen", "Mit Mods spielen", () => ProgramRun(ModsKey, () => MoSpielen(d)), "F5")])],
        FirstStep = new("Mit Mods spielen", "Spiel einmal mit den eingeschalteten Mods.", MoSpielen, d => !MoS(d).Geprueft && MoS(d).Modus != 3 && MoWerk(d).Mods.Any(m => m.Eintraege.Count > 0)) { Befehl = "mo-spielen" }, FirstStepStreifen = true,
        Workspace = MoWorkspace, DataCheck = MoPruefeDaten,
        Status = d => { var w = MoWerk(d); if (w.Spiel.Daten is null) return "Noch kein Spiel gewählt"; int an = w.Mods.Count(m => m.An), k = w.Konflikte().Count, p = w.Probleme().Count; return $"{w.Spiel.Name} · {an} von {(w.Mods.Count == 1 ? "1 Mod" : w.Mods.Count + " Mods")} an · {(k == 0 ? "keine Überschneidung" : k == 1 ? "1 Überschneidung" : k + " Überschneidungen")}{(p == 0 ? "" : p == 1 ? " · 1 Problem" : $" · {p} Probleme")}"; },
        Help = "Wähl ein eigenes Spiel aus „Pixel-Spiele“ oder ein Browserspiel aus „Spiele bauen“. Trendo arbeitet mit einer Kopie. "
             + "Werte und Figuren änderst du unter „Inhalt“. Für Bilder, Karten und Regeln öffnest du eine Arbeitskopie, baust im gewohnten Programm um und übernimmst die Änderungen. "
             + "Mods laden von oben nach unten. Ändern zwei denselben Inhalt, gewinnt der untere, außer du wählst unter „Prüfen“ einen anderen. "
             + "Ein Mod-Paket enthält nur Daten und Bilder mit Prüfsummen, nie Programme. Fremde Pakete kommen ausgeschaltet dazu. Trendo lädt nichts hoch. "
             + "Bei „Spiele bauen“ gehen Level, Bilder und Werte, bei Pixel-Spielen auch Figuren und Regeln. Ein Mod löscht nichts aus dem Spiel.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control MoWorkspace(ProgramDocument d)
    {
        var w = MoWerk(d); var v = MoS(d); Control inhalt;
        if (w.Problem() is { } p) inhalt = P("Diese Werkbank lässt sich nicht anzeigen: " + p + " Strg+Z nimmt die letzte Änderung zurück.", Text);
        else if (w.Spiel.Daten is null) inhalt = MoSpielView(d);
        else if (v.Wartet is { } m) inhalt = MoWartetView(d, w, m);
        else if (v.Png is { } q) inhalt = MoPngView(d, q);
        else inhalt = v.Modus switch { 1 => MoInhaltView(d, w), 2 => MoPruefenView(d, w), 3 => MoLaufView(d, w), _ => MoModsView(d, w) };
        Control kopf = w.Spiel.Daten is null ? new Panel() : GtAnsichten(ModsKey, "mo", MoModes, v.Modus, i => { if (i == 3) MoSpielen(d); else v.Modus = i; });
        var grid = WorkSurface.Mark(GtRahmen("mo-work", ModsKey, "mo", kopf, inhalt), "Mod-Liste mit Ladereihenfolge, Vergleich mit dem Original und Testspiel (wie Mod Organizer und Vortex)");
        BueroFileDrop(grid, ModsKey, BueroExt(ModPaket.Endung, ".png"), "ein Mod-Paket oder ein PNG", (doc, files) => { if (Path.GetExtension(files[0]).Equals(".png", StringComparison.OrdinalIgnoreCase)) MoPng(doc, files[0]); else MoEinlesen(doc, files[0]); });
        return grid;
    }

    Control MoF(string name, string label, string wert, Action<string> commit, double breite = 80, bool mehr = false) => GeldBeschriftet(label, GeldFeld(ModsKey, name, wert, label, commit, breite, mehr));
    Control MoWahl(string name, string label, IEnumerable<(string Id, string Name)> liste, string aktiv, Action<string> setzen, double breite = 190, string? platzhalter = null)
    { var l = liste.ToList(); return HbWahl(name, label, [.. l.Select(x => x.Name)], l.FindIndex(x => x.Id == aktiv), i => ProgramRun(ModsKey, () => setzen(l[i].Id)), breite, platzhalter); }
    Button MoKnopf(string name, string label, Action click, string? tip = null) => GeldKnopf(name, label, () => ProgramRun(ModsKey, click), tip);

    /// <summary>Liste mit zwei Textzeilen: Pfeiltasten wandern, die Wahl gilt sofort.</summary>
    ListBox MoListe(string name, string label, IReadOnlyList<(string Id, string Name, string Unter)> zeilen, string aktiv, Action<string> wahl)
    {
        var l = new ListBox { Name = name, Background = Brushes.Transparent, ItemsSource = zeilen.Select(z => // gewählte Zeile: helle Schrift auf Gold
        {
            var sp = new StackPanel { Children = { new TextBlock { Text = z.Name, FontSize = Schrift.Text, Foreground = Text, TextWrapping = TextWrapping.Wrap } } }; if (z.Unter != "") sp.Children.Add(new TextBlock { Text = z.Unter, FontSize = Schrift.Hilfe, Foreground = z.Id == aktiv ? Text : Muted, TextWrapping = TextWrapping.Wrap });
            var i = new ListBoxItem { Content = sp, Padding = new Thickness(Raster.A8, 4) }; AutomationProperties.SetName(i, z.Unter == "" ? z.Name : z.Name + ", " + z.Unter); return i;
        }).ToList() };
        ScrollViewer.SetHorizontalScrollBarVisibility(l, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); AutomationProperties.SetName(l, label); var nr = zeilen.ToList().FindIndex(z => z.Id == aktiv); l.SelectedIndex = nr;
        l.AttachedToVisualTree += (_, _) => { if (l.SelectedIndex >= 0) l.ScrollIntoView(l.SelectedIndex); if (_moListe == name) { _moListe = ""; UiThread.Post(() => (l.ContainerFromIndex(Math.Max(0, l.SelectedIndex)) ?? l).Focus(NavigationMethod.Directional)); } };
        l.SelectionChanged += (_, _) => { if (l.SelectedIndex < 0 || l.SelectedIndex == nr) return; nr = l.SelectedIndex; _moListe = name; wahl(zeilen[nr].Id); Show(ModsKey); };
        return l;
    }

    Control MoSpielView(ProgramDocument d)
    {
        var v = MoS(d); var l = MoQuellen(); v.Quelle = Math.Clamp(v.Quelle, 0, Math.Max(0, l.Count - 1)); var g = new Grid { ColumnDefinitions = new("300,8,*") }; var r = new StackPanel { Name = "mo-spielwahl", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) };
        g.Children.Add(PgKarte(l.Count == 0 ? P("Noch kein eigenes Spiel da.", Muted) : MoListe("mo-quellen", "Eigene Spiele", [.. l.Select((q, i) => ($"{i}", q.Name, q.Wo))], $"{v.Quelle}", id => v.Quelle = int.Parse(id)), 0));
        r.Children.Add(H("Welches Spiel willst du verändern?", Schrift.Zwischentitel));
        if (l.Count == 0) { r.Children.Add(P("Bau oder öffne zuerst ein Spiel in „Pixel-Spiele“ oder „Spiele bauen“. Danach steht es hier.", Text)); r.Children.Add(new WrapPanel { Children = { MoKnopf("mo-zu-pixel", "Pixel-Spiele öffnen", () => Show(PixelKey)), MoKnopf("mo-zu-spiele", "Spiele bauen öffnen", () => Show(GK)) } }); }
        else
            try
            {
                var s = l[v.Quelle].Laden(); var e = ModWerk.Inhalte(s.Art, s.Daten!); r.Children.Add(H(s.Name, Schrift.Zwischentitel)); r.Children.Add(P("Das kann ein Mod ändern:", Text));
                foreach (var (id, name) in ModWerk.Arten) if (e.Count(x => x.Art == id) is > 0 and var n) r.Children.Add(P($"{n} × {name}" + (id == "wert" ? ": " + string.Join(", ", e.Where(x => x.Art == id).Select(x => x.Name)) : ""), Muted));
                if (s.Art == "spiele") r.Children.Add(P("Regeln, Texte, Töne und Animationen bleiben bei Spielen aus „Spiele bauen“ wie im Original.", Muted));
                var ja = MoKnopf("mo-nehmen", "Dieses Spiel nehmen", () => MoSpielNehmen(d)); ja.Classes.Add("haupt"); r.Children.Add(new WrapPanel { Children = { ja } });
            }
            catch (Exception x) when (x is ArgumentException or InvalidDataException or IOException or InvalidOperationException or UnauthorizedAccessException) { r.Children.Add(P(x.Message, K4Warn)); }
        g.Children.Add(PgKarte(PgRollen(r), 2)); return g;
    }

    Control MoModsView(ProgramDocument d, ModWerk w)
    {
        var m = MoMod(d, w); var v = MoS(d); var g = new Grid { ColumnDefinitions = new("300,8,*") }; var r = new StackPanel { Name = "mo-mod", Margin = new Thickness(Raster.A8) };
        static string Zahl(int n) => n == 1 ? "1 Inhalt" : $"{n} Inhalte";
        var links = new DockPanel(); var fuss = P("Geladen wird von oben nach unten. Der untere Mod gewinnt.", Muted); DockPanel.SetDock(fuss, Avalonia.Controls.Dock.Bottom); links.Children.Add(fuss);
        links.Children.Add(w.Mods.Count == 0 ? P("Noch kein Mod. „Neuer Mod“ legt einen an.", Muted) : MoListe("mo-mods", "Mods in Ladereihenfolge", [.. w.Mods.Select((x, i) => (x.Id, $"{i + 1}. {x.Name}", $"{x.Version} · {Zahl(x.Eintraege.Count)} · {(x.An ? "an" : "aus")}"))], m?.Id ?? "", id => v.ModId = id)); g.Children.Add(PgKarte(links, 0));
        if (m is not null)
        {
            void F(string f, string t) => MoFeld(d, f, t);
            r.Children.Add(new WrapPanel { Children = { MoKnopf("mo-b-schalten", m.An ? "Ausschalten" : "Einschalten", () => MoSchalten(d)), MoKnopf("mo-b-hoch", "Früher laden", () => MoSchieben(d, -1)), MoKnopf("mo-b-runter", "Später laden", () => MoSchieben(d, 1)) }, Margin = new Thickness(0, 0, 0, Raster.A12) });
            r.Children.Add(new WrapPanel { Children = { MoF("mo-name", "Name", m.Name, t => F("name", t), 260), MoF("mo-version", "Version", m.Version, t => F("version", t), 90), MoF("mo-autor", "Autor (freiwillig)", m.Autor, t => F("autor", t), 180) } });
            r.Children.Add(MoF("mo-text", "Beschreibung", m.Text, t => F("text", t), 480, true)); r.Children.Add(MoF("mo-lizenz", "Lizenz", m.Lizenz, t => F("lizenz", t), 480));
            r.Children.Add(H("Braucht diese Mods", Schrift.Zwischentitel));
            for (var i = 0; i < m.Braucht.Count; i++) { var b = m.Braucht[i]; r.Children.Add(new WrapPanel { Children = { new TextBlock { Text = $"{w.ModOf(b.Id)?.Name ?? b.Name} ab {b.Ab}", FontSize = Schrift.Text, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, Raster.A12, 0) }, MoKnopf($"mo-braucht-weg-{i}", "Entfernen", () => F("brauchtweg", b.Id)) }, Margin = new Thickness(0, 4) }); }
            var frei = w.Mods.Where(x => x != m && m.Braucht.All(b => b.Id != x.Id)).Select(x => (x.Id, x.Name)).ToList(); if (m.Braucht.Count == 0) r.Children.Add(P("Keine.", Muted)); r.Children.Add(frei.Count > 0 ? MoWahl("mo-braucht", "Hinzufügen", frei, "", id => F("braucht", id), 260, "Mod auswählen …") : P(w.Mods.Count == 1 ? "Es gibt keinen anderen Mod. Leg einen zweiten an oder lies ein Paket ein, dann kannst du ihn hier auswählen." : "Alle anderen Mods stehen schon in der Liste.", Muted));
            if (m.Fremd) r.Children.Add(P("Aus einer Paketdatei eingelesen.", Muted));
        }
        g.Children.Add(PgKarte(PgRollen(r), 2)); return g;
    }

    Control MoInhaltView(ProgramDocument d, ModWerk w)
    {
        var v = MoS(d); if (MoMod(d, w) is not { } m) return PgKarte(P("Noch kein Mod. „Neuer Mod“ legt einen an.", Text), 0);
        var orig = w.Original(); var alle = orig.ToDictionary(e => e.Schluessel); var neu = m.Eintraege.Where(e => !alle.ContainsKey(e.Schluessel)).ToList(); var meins = m.Eintraege.ToDictionary(e => e.Schluessel);
        var arten = new List<(string, string)> { ("", "Alles im Spiel"), ("geaendert", "Nur was der Mod ändert") }; arten.AddRange(ModWerk.Arten.Where(a => orig.Concat(neu).Any(e => e.Art == a.Id)).Select(a => (a.Id, a.Name)));
        var zeilen = orig.Select(e => meins.GetValueOrDefault(e.Schluessel) ?? e).Concat(neu).Where(e => v.Art == "" || v.Art == e.Art || v.Art == "geaendert" && meins.ContainsKey(e.Schluessel)).OrderByDescending(e => meins.ContainsKey(e.Schluessel)).ToList();
        var e = zeilen.FirstOrDefault(x => x.Schluessel == v.Schluessel) ?? zeilen.FirstOrDefault(); v.Schluessel = e?.Schluessel ?? "";
        var g = new Grid { ColumnDefinitions = new("320,8,*") }; var links = new DockPanel(); var kopf = new StackPanel { Children = { MoWahl("mo-i-mod", "Mod", w.Mods.Select(x => (x.Id, x.Name)), m.Id, id => v.ModId = id, 290), MoWahl("mo-i-art", "Anzeigen", arten, v.Art, a => v.Art = a, 290) } }; DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top); links.Children.Add(kopf);
        links.Children.Add(zeilen.Count == 0 ? P("Der Mod ändert noch nichts.", Muted) : MoListe("mo-inhalte", "Inhalte", [.. zeilen.Select(x => (x.Schluessel, x.Name, ModWerk.ArtName(x.Art) + (!meins.ContainsKey(x.Schluessel) ? "" : alle.ContainsKey(x.Schluessel) ? " · geändert" : " · neu")))], v.Schluessel, id => v.Schluessel = id)); g.Children.Add(PgKarte(links, 0));
        var r = new StackPanel { Name = "mo-eintrag", Margin = new Thickness(Raster.A8), Spacing = 6 };
        if (e is null) r.Children.Add(P("Ändere Werte und Figuren unter „Alles im Spiel“. Für Bilder, Karten und Regeln gibt es „Arbeitskopie öffnen“.", Text));
        else
        {
            var drin = meins.ContainsKey(e.Schluessel); r.Children.Add(H(e.Name, Schrift.Zwischentitel));
            if (e.Art == "wert") { var x = ModWerk.Werte(w.Spiel.Art).First(q => q.Id == e.Ziel); r.Children.Add(MoF("mo-wert", $"Im Mod ({x.Min} bis {x.Max})", $"{e.Inhalt["wert"]}", t => MoWert(d, e.Ziel, t), 160)); }
            else if (e.Art == "art")
            {
                void F(string f, string t) => MoFigur(d, e.Ziel, f, t); var a = BizJson.From<PixelArt>(e.Inhalt); r.Children.Add(new WrapPanel { Children = { MoF("mo-f-name", "Name", a.Name, t => F("name", t), 170), MoF("mo-f-tempo", "Tempo (0 bis 240)", $"{a.Tempo}", t => F("tempo", t), 130), MoF("mo-f-leben", "Leben (1 bis 99)", $"{a.Leben}", t => F("leben", t), 130) } });
                r.Children.Add(MoWahl("mo-f-verhalten", "Verhalten", PixelSpiel.Verhalten, a.Verhalten, t => F("verhalten", t), 240));
            }
            if (MoBild(w, alle.GetValueOrDefault(e.Schluessel), drin ? e : null) is { } bild) r.Children.Add(bild);
            if (drin)
            {
                var vgl = w.Vergleich(e); r.Children.Add(H(alle.ContainsKey(e.Schluessel) ? "Gegenüber dem Original" : "Neu im Spiel", Schrift.Zwischentitel)); var t = new StackPanel { Name = "mo-vergleich", Spacing = 2 };
                foreach (var (f, vor, nach) in vgl) t.Children.Add(P(vor == "" ? $"{f}: {nach}" : $"{f}: {vor} → {nach}", Text)); if (vgl.Count == 0) t.Children.Add(P(e.Art == "bild" ? "Andere Bildpunkte." : "Kein Unterschied.", Text)); r.Children.Add(t);
                if (e.Art == "bild") r.Children.Add(new WrapPanel { Children = { MoF("mo-quelle", "Quelle (leer = selbst gemacht)", e.Quelle, x => MoHerkunft(d, e.Schluessel, "quelle", x), 260), MoF("mo-elizenz", "Lizenz des Bildes", e.Lizenz, x => MoHerkunft(d, e.Schluessel, "lizenz", x), 220) } });
                r.Children.Add(new WrapPanel { Children = { MoKnopf("mo-b-verwerfen", "Änderung verwerfen", () => MoVerwerfen(d)) } });
            }
            else if (e.Art is not ("wert" or "art")) r.Children.Add(P(e.Art == "bild" ? "Dieser Mod ändert das Bild nicht. Ersetze es durch ein PNG oder zeichne es in einer Arbeitskopie um." : "Dieser Mod ändert das nicht. Öffne eine Arbeitskopie, um es umzubauen.", Muted));
            if (e.Art == "bild") r.Children.Add(new WrapPanel { Children = { GeldKnopf("mo-b-png", "Durch PNG ersetzen …", () => _ = MoPngWaehlen(d)) } });
            if (e.Art is not ("wert" or "art")) r.Children.Add(new WrapPanel { Children = { MoKnopf("mo-b-kopie", "Arbeitskopie öffnen", () => MoArbeitskopie(d)), MoKnopf("mo-b-holen", "Änderungen übernehmen", () => MoUebernehmen(d)) } });
        }
        g.Children.Add(PgKarte(PgRollen(r), 2)); return g;
    }

    /// <summary>Vorher und Nachher als Bild für Bilder und Level.</summary>
    static Control? MoBild(ModWerk w, ModEintrag? alt, ModEintrag? neu)
    {
        Control? Eins(ModEintrag? e, bool mitMod)
        {
            if (e is null) return null;
            if (w.Spiel.Art == "pixel" && e.Art == "bild") { var b = BizJson.From<ModBild>(e.Inhalt); var s = new PixelSpiel { Farben = b.Farben }; return PixelGrafik.Bildchen(s, b.Bild, 96); }
            if (w.Spiel.Art == "pixel" && e.Art == "level")
            {
                PixelSpiel s; try { s = PixelSpiel.Aus(mitMod ? w.Anwenden(w.Mods.First(m => m.Eintraege.Any(x => ReferenceEquals(x, e))), true) : w.Spiel.Daten); } catch (ArgumentException x) { return P(x.Message, K4Warn); }
                var l = s.Level.First(x => x.Id == e.Ziel); return new PixelKarteFlaeche(s, l, false, Math.Clamp(560.0 / l.W, 4, 12)) { Spiel = s, Werkzeug = "stift", Farbe = '.', IsHitTestVisible = false, Focusable = false };
            }
            if (e.Art == "level") { var l = BizJson.From<ModSpieleLevel>(e.Inhalt); return new ModKarte(l.Zeilen, GameDesign.View(w.Spiel.Daten!) == "oben"); }
            if (e.Art == "bild" && e.Inhalt["png"]?.ToString() is { Length: > 0 } p) { using var ms = new MemoryStream(Convert.FromBase64String(p)); return new Image { Source = new Avalonia.Media.Imaging.Bitmap(ms), Width = 96, Height = 96, Stretch = Stretch.Uniform }; }
            return null;
        }
        Control? a = Eins(alt, false), b = Eins(neu, true); if (a is null && b is null) return null; var breit = (alt ?? neu)!.Art == "level"; Panel r = breit ? new StackPanel { Name = "mo-bilder" } : new WrapPanel { Name = "mo-bilder" };
        foreach (var (titel, c) in new[] { ("Original", a), ("Mit Mod", b) }) if (c is not null) { c.HorizontalAlignment = HorizontalAlignment.Left; AutomationProperties.SetName(c, titel); r.Children.Add(GeldBeschriftet(titel, breit ? new ScrollViewer { Content = c, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, MaxHeight = 200 } : c)); }
        return r;
    }

    Control MoPruefenView(ProgramDocument d, ModWerk w)
    {
        var r = new StackPanel { Name = "mo-pruefen", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) }; var p = w.Probleme(); var k = w.Konflikte();
        r.Children.Add(H("Passt alles zusammen?", Schrift.Zwischentitel)); if (p.Count == 0) r.Children.Add(P("Ja. Alle eingeschalteten Mods passen zum Spiel.", Text)); foreach (var x in p) r.Children.Add(P(x, K4Warn));
        if (p.Any(x => x.Contains("Reihenfolge ordnen", StringComparison.Ordinal))) r.Children.Add(new WrapPanel { Children = { MoKnopf("mo-b-ordnen", "Reihenfolge ordnen", () => MoOrdnen(d)) } });
        r.Children.Add(H("Überschneidungen", Schrift.Zwischentitel)); r.Children.Add(P(k.Count == 0 ? "Keine. Jeder Inhalt wird höchstens von einem Mod geändert." : "Diese Inhalte ändern mehrere Mods. Es gilt immer nur eine Fassung.", Text));
        for (var i = 0; i < Math.Min(k.Count, 20); i++)
        { var x = k[i]; var wahl = new List<(string, string)> { ("", $"Der untere Mod: {x.Mods[^1].Name}") }; wahl.AddRange(x.Mods.Select(m => (m.Id, "Immer: " + m.Name))); r.Children.Add(MoWahl($"mo-konflikt-{i}", $"{ModWerk.ArtName(x.Art)} „{PgText(x.Name, 60)}“, es gilt:", wahl, w.Vorrang.TryGetValue(x.Schluessel, out var id) && x.Mods.Any(m => m.Id == id) ? id : "", t => MoVorrang(d, x.Schluessel, t), 340)); }
        if (k.Count > 20) r.Children.Add(P($"Dazu {k.Count - 20} weitere.", Muted));
        return PgKarte(PgRollen(r), 0);
    }

    Control MoLaufView(ProgramDocument d, ModWerk w)
    {
        var v = MoS(d); JsonObject daten; try { MoBereit(w); daten = w.Anwenden(); } catch (InvalidOperationException e) { return PgKarte(P(e.Message, K4Warn), 0); }
        var stand = daten.ToJsonString(); var an = w.Mods.Where(m => m.An).Select(m => m.Name).ToList(); var text = an.Count == 0 ? "Kein Mod ist eingeschaltet. Du spielst das Original." : "Eingeschaltet: " + string.Join(", ", an) + "."; var g = new Grid { RowDefinitions = new("Auto,*,Auto") }; Control spiel; string tasten; Action neu;
        if (w.Spiel.Art == "pixel")
        {
            if (v.Lauf is not { Pixel: { } f } l || l.Stand != stand) { var ps = PixelSpiel.Aus(daten); f = new PixelSpielFlaeche(PixelBau.Daten(ps)) { Name = "mo-spiel", Controller = PgTasten, Ton = k => PgTonSpiele(ps.Ton, k), TonTaste = () => ps.Ton.Aus = !ps.Ton.Aus, Verlassen = PgTonZu, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Schluss = () => { v.Modus = 0; Show(ModsKey); } }; v.Lauf = (stand, f, null); }
            if (f.Parent is Panel alt) alt.Children.Remove(f); spiel = f; neu = () => { f.NeuStarten(); f.Focus(); }; tasten = "Pfeiltasten oder WASD, Leertaste = A, X = B, P = Pause, M = Ton, Esc = zurück.";
        }
        else
        {
            if (v.Lauf is not { Sim: { } s } l || l.Stand != stand)
            {
                var e = GameDesign.SettingsOf(daten); if (GameStudio.CheckPlatform(e.Level, e.View == "oben").FirstOrDefault(x => x.StartsWith("Kein", StringComparison.Ordinal)) is { } fehlt) return PgKarte(P(fehlt, K4Warn), 0);
                s = new PlatformSim(e.Level, e.Speed, e.Lives, e.Props, e.TimeLimit, e.Rules, [.. e.MoreLevels.Select(x => (IReadOnlyList<string>)x)], e.Abilities, e.Texts, e.Weapon, e.View); v.Lauf = (stand, null, s);
            }
            spiel = new PlaytestCanvas { Name = "mo-spiel", Sim = s, Height = 360, HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Top, Stop = () => { v.Modus = 0; Show(ModsKey); } }; neu = () => { v.Lauf = (stand, null, s.Restart()); Show(ModsKey); };
            tasten = "Pfeiltasten oder WASD, Leertaste springt, X greift an, Esc = zurück. Eigene Bilder siehst du im fertigen Spiel.";
        }
        g.Children.Add(new WrapPanel { Children = { GeldKnopf("mo-neustart", "Neu starten", neu), new TextBlock { Name = "mo-lauf-mods", Text = text, FontSize = Schrift.Text, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap } }, Margin = new Thickness(0, 0, 0, Raster.A8) });
        Grid.SetRow(spiel, 1); g.Children.Add(spiel); var t = P(tasten, Muted); Grid.SetRow(t, 2); g.Children.Add(t); return PgKarte(g, 0);
    }

    Control MoWartetView(ProgramDocument d, ModWerk w, Mod m)
    {
        var v = MoS(d); var alt = w.ModOf(m.Id); var sp = new StackPanel { Name = "mo-wartet", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) }; sp.Children.Add(H($"„{m.Name}“ gibt es hier schon", Schrift.Zwischentitel));
        sp.Children.Add(P($"Vorhanden ist Version {alt?.Version}, im Paket steckt Version {m.Version}. Beim Ersetzen geht deine Fassung aus der Liste. Strg+Z holt sie zurück.", Text));
        var ja = MoKnopf("mo-ersetzen", "Durch das Paket ersetzen", () => MoErsetzen(d)); ja.Classes.Add("haupt"); sp.Children.Add(new WrapPanel { Children = { ja, MoKnopf("mo-behalten", "Vorhandenen behalten", () => v.Wartet = null) } }); return PgKarte(sp, 0);
    }
    Control MoPngView(ProgramDocument d, (string Ziel, string Name, byte[] Png, string Quelle, string Lizenz) q)
    {
        var v = MoS(d); var (b, h) = PixelImport.PngMasse(q.Png); var sp = new StackPanel { Name = "mo-einlesen", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) }; sp.Children.Add(H($"Bild „{q.Name}“ in den Mod übernehmen", Schrift.Zwischentitel)); sp.Children.Add(P($"{b} × {h} Bildpunkte. Es ersetzt das gewählte Bild nur im Mod.", Text));
        TextBox T(string name, string label, string wert, Func<string> alt, Action<string> setzen) { var t = new TextBox { Name = name, Text = wert, Width = 420, MaxLength = 200, PlaceholderText = label, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(t, label); t.TextChanged += (_, _) => { if ((t.Text ?? "") == alt()) return; if (NurPersonSperre(ModsKey, "Quelle und Lizenz angeben")) t.Text = alt(); else setzen(t.Text ?? ""); }; return t; }
        sp.Children.Add(GeldBeschriftet("Quelle", T("mo-ein-quelle", "z. B. selbst gemacht", q.Quelle, () => v.Png?.Quelle ?? "", x => v.Png = v.Png is { } p ? p with { Quelle = x } : null))); sp.Children.Add(GeldBeschriftet("Lizenz", T("mo-ein-lizenz", "z. B. eigene Rechte oder CC0", q.Lizenz, () => v.Png?.Lizenz ?? "", x => v.Png = v.Png is { } p ? p with { Lizenz = x } : null)));
        var ja = MoKnopf("mo-ein-ja", "Übernehmen", () => MoPngFertig(d)); ja.Classes.Add("haupt"); sp.Children.Add(new WrapPanel { Children = { ja, MoKnopf("mo-ein-nein", "Abbrechen", () => v.Png = null) } }); return PgKarte(sp, 0);
    }
}

/// <summary>Kleine Ansicht eines Levels aus „Spiele bauen“, gezeichnet wie im Level-Editor.</summary>
sealed class ModKarte : Control
{
    readonly IReadOnlyList<string> _z; readonly bool _oben; readonly double _g;
    public ModKarte(IReadOnlyList<string> zeilen, bool oben) { _z = zeilen; _oben = oben; var w = Math.Max(1, zeilen.Max(z => z.Length)); _g = Math.Clamp(560.0 / w, 5, 12); Width = w * _g; Height = zeilen.Count * _g; }
    public override void Render(DrawingContext c)
    {
        c.FillRectangle(LevelCanvas.Sky, new Rect(Bounds.Size));
        for (var y = 0; y < _z.Count; y++) for (var x = 0; x < _z[y].Length; x++) if (_z[y][x] != '.') LevelCanvas.DrawTile(c, _z[y][x], new Rect(x * _g, y * _g, _g, _g), !_oben && (y == 0 || x >= _z[y - 1].Length || _z[y - 1][x] != '#'), _oben);
    }
}
