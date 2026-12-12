using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using SkiaSharp;
using Trendo.Core.Business;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Entwickeln.Spielserver;
using Trendo.Core.Spiele.Pixel;

namespace Trendo.App;

/// <summary>T-0824a (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Pixel-Spiele“ (STUDIO-PIXELGAME-01) als Programm der Hülle. Sechs Ansichten: Zeichnen, Karte, Figuren, Regeln, Spielen, Klänge (MainWindow.PixelKlang.cs).
/// Kern: <see cref="PixelSpiel"/> (Daten), <see cref="PixelLauf"/> (Ablauf), <see cref="PixelExport"/>. Vorbilder nur nach Arbeitsweise: GB Studio, Aseprite, PICO-8, TIC-80.
/// Abgrenzung: „Spiele bauen“ (CORE-06) macht 3D- und Engine-Spiele, das Künstlerstudio malt große Bilder.</summary>
public partial class MainWindow
{
    public const string PixelKey = "pixelspiel-programm";
    public const string PixelStudio = "STUDIO-PIXELGAME-01";
    public static readonly string[] PgModes = ["Zeichnen", "Karte", "Figuren", "Regeln", "Spielen", "Klänge"];

    /// <summary>Was in einem Dokument gerade gewählt ist (nicht gespeichert).</summary>
    public sealed class PgSicht
    {
        public int Modus, Bild, Ebene, Level, SpielLevel; public string BildId = "", KachelId = "", ArtId = "", RegelId = "", Setze = "";
        public char Farbe = '0'; public bool SpiegelX, SpiegelY, Haut = true, Hinten, Kollision, Gespielt, Fokus; public double Zoom = 32; public Vector Rolle; public (int, int) ZeigerBild, ZeigerKarte;
        public (string Summe, int Level, PixelSpielFlaeche Flaeche)? Lauf; public (string Summe, byte[] Band)? Weg; public PixelTon Ton = new();
        public (string Name, Pixmap? Png, byte[]? Karte, string Ordner, int W, int H, string Herkunft)? Einlesen;
    }
    readonly Dictionary<string, PgSicht> _pgSicht = []; string _pgWerkzeug = "stift"; CancellationTokenSource? _pgStop;
    /// <summary>Controller; Tests setzen einen Ersatz. Im abgeschotteten Modus keiner.</summary>
    public Func<int>? PgController { get; set; }
    readonly PixelController _pgPad = new();

    private void InitPixelspiel() => RegisterProgram(KreativTabs, PgSpec(), "pixel", "pixelspiel", "pixel-spiele", "pixelart", "retro spiel", "sprite", "sprites", "jump n run", "jump and run", "plattformspiel", "8 bit", "spiel ohne code", "kachelkarte", "tiled");

    // ---------------- Zustand ----------------

    public static PixelSpiel PgSpiel(ProgramDocument d) => PixelSpiel.Aus(d.Data);
    static void PgPruefeDaten(ProgramDocument d) { if (PgSpiel(d).Problem() is { } p) throw new BizDatenException(p); }
    public PgSicht PgS(ProgramDocument d) { if (!_pgSicht.TryGetValue(d.Id, out var s)) _pgSicht[d.Id] = s = new(); return s; }
    PixelBild PgBild(ProgramDocument d, PixelSpiel s) { var v = PgS(d); var b = s.BildOf(v.BildId) ?? s.BildOf(s.Spieler.Bild) ?? s.Bilder[0]; v.BildId = b.Id; v.Bild = Math.Clamp(v.Bild, 0, b.Bilder.Count - 1); v.Ebene = Math.Clamp(v.Ebene, 0, b.Ebenen.Count - 1); if (PixelSpiel.Zeichen.IndexOf(v.Farbe) > s.Farben.Count) v.Farbe = '0'; return b; }
    PixelLevel PgLevel(ProgramDocument d, PixelSpiel s) { var v = PgS(d); v.Level = Math.Clamp(v.Level, 0, s.Level.Count - 1); return s.Level[v.Level]; }
    PixelKachel? PgKachel(ProgramDocument d, PixelSpiel s) => s.Kacheln.FirstOrDefault(k => k.Id == PgS(d).KachelId) ?? s.Kacheln.FirstOrDefault();
    PixelArt? PgArt(ProgramDocument d, PixelSpiel s) => s.ArtOf(PgS(d).ArtId);
    PixelRegel? PgRegel(ProgramDocument d, PixelSpiel s) => s.Regeln.FirstOrDefault(r => r.Id == PgS(d).RegelId) ?? s.Regeln.FirstOrDefault();

    /// <summary>Eine Änderung = ein Rückgängig-Schritt. Wird das Spiel dadurch ungültig, bleibt alles, wie es war.</summary>
    public void PgAendern(ProgramDocument d, string label, Action<PixelSpiel> change)
    {
        var s = PgSpiel(d); change(s);
        if (s.Problem() is { } p) throw new ArgumentException(p);
        GeldSetzen(d, label, s.Json());
    }
    static string PgText(string? t, int max) { var s = new string([.. (t ?? "").Select(c => char.IsControl(c) ? ' ' : c)]).Trim(); return s.Length > max ? s[..max] : s; }
    static int PgZahl(string? t, string was) => int.TryParse((t ?? "").Trim(), out var n) ? n : throw new ArgumentException($"{was}: bitte eine ganze Zahl eintragen.");

    // ---------------- Befehle: Zeichnen ----------------

    public void PgBildNeu(ProgramDocument d, int w = 16, int h = 16)
    { var id = BizJson.NewId("b"); PgAendern(d, "Bild angelegt", s => s.Bilder.Add(PixelBild.Leer(id, $"Bild {s.Bilder.Count + 1}", w, h))); var v = PgS(d); (v.Modus, v.BildId, v.Bild, v.Ebene) = (0, id, 0, 0); }
    public void PgBildKopie(ProgramDocument d)
    { var id = BizJson.NewId("b"); PgAendern(d, "Bild kopiert", s => { var k = BizJson.Clone(PgBild(d, s)); k.Id = id; k.Name = PgText(k.Name, 34) + " Kopie"; s.Bilder.Add(k); }); PgS(d).BildId = id; PgS(d).Modus = 0; }
    public void PgBildWeg(ProgramDocument d) { var n = ""; PgAendern(d, "Bild gelöscht", s => { var b = PgBild(d, s); n = b.Name; PixelMalen.BildLoeschen(s, b.Id); }); PgS(d).BildId = ""; _progMsg[PixelKey] = $"„{n}“ gelöscht. Strg+Z holt es zurück."; }
    public void PgBildTat(ProgramDocument d, string label, Action<PixelBild> tat) { PgAendern(d, label, s => tat(PgBild(d, s))); PgS(d).Modus = 0; }
    public void PgGemalt(ProgramDocument d, char[] feld, bool tastatur)
    { var v = PgS(d); v.Fokus = tastatur; PgAendern(d, "Gezeichnet", s => PgBild(d, s).Bilder[v.Bild][v.Ebene] = new(feld)); }
    public void PgFarbe(ProgramDocument d, string hex, bool neu)
    {
        var f = PgText(hex, 9).ToLowerInvariant(); if (!f.StartsWith('#')) f = "#" + f; var v = PgS(d);
        PgAendern(d, neu ? "Farbe hinzugefügt" : "Farbe geändert", s => { if (neu) s.Farben.Add(f); else s.Farben[PixelSpiel.Zeichen.IndexOf(v.Farbe) - 1] = f; if (neu) v.Farbe = PixelSpiel.Zeichen[Math.Min(s.Farben.Count, PixelSpiel.MaxFarben)]; });
        if (!neu) _progMsg[PixelKey] = "Farbe geändert. Sie ändert sich in allen Bildern des Spiels.";
    }

    // ---------------- Befehle: Karte ----------------

    public void PgKarteGemalt(ProgramDocument d, char[] feld, bool tastatur)
    { var v = PgS(d); v.Fokus = tastatur; PgAendern(d, "Karte gemalt", s => { var l = PgLevel(d, s); var z = PixelKarteFlaeche.Zeilen(feld, l.W); if (v.Hinten) l.Hinten = z; else l.Boden = z; }); }
    public void PgSetzen(ProgramDocument d, int x, int y, bool weg)
    {
        var v = PgS(d); v.Fokus = true; v.ZeigerKarte = (x, y);
        if (v.Setze == "start") { PgAendern(d, "Startpunkt gesetzt", s => { var l = PgLevel(d, s); (l.StartX, l.StartY) = (x, y); }); return; }
        PgAendern(d, weg ? "Figur entfernt" : "Figur gesetzt", s => { var l = PgLevel(d, s); l.Objekte.RemoveAll(o => o.X == x && o.Y == y); if (!weg) l.Objekte.Add(new() { Art = v.Setze, X = x, Y = y }); });
    }
    public void PgLevelNeu(ProgramDocument d, bool kopie = false) { PgAendern(d, kopie ? "Level kopiert" : "Level angelegt", s => PixelMalen.LevelNeu(s, kopie ? PgLevel(d, s) : null)); var v = PgS(d); v.Level = int.MaxValue; v.Modus = 1; v.Rolle = default; }
    public void PgLevelWeg(ProgramDocument d) { PgAendern(d, "Level gelöscht", s => { if (s.Level.Count == 1) throw new InvalidOperationException("Das letzte Level bleibt."); s.Level.Remove(PgLevel(d, s)); }); PgS(d).Modus = 1; _progMsg[PixelKey] = "Level gelöscht. Strg+Z holt es zurück."; }
    public void PgLevelFeld(ProgramDocument d, string feld, string wert) => PgAendern(d, "Level geändert", s =>
    {
        var l = PgLevel(d, s); var weg = 0;
        switch (feld)
        {
            case "name": l.Name = PgText(wert, 40); break;
            case "breite": weg = PixelMalen.LevelGroesse(l, PgZahl(wert, "Breite"), l.H, false); break;
            case "hoehe": weg = PixelMalen.LevelGroesse(l, l.W, PgZahl(wert, "Höhe"), s.Ansicht != "oben"); break;
            case "himmel": l.Himmel = wert; break;
            case "frueher": { var i = s.Level.IndexOf(l); if (i > 0) { (s.Level[i - 1], s.Level[i]) = (s.Level[i], s.Level[i - 1]); PgS(d).Level = i - 1; } break; }
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
        if (weg > 0) _progMsg[PixelKey] = weg == 1 ? "1 Figur lag außerhalb der neuen Karte und ist weg. Strg+Z holt sie zurück." : $"{weg} Figuren lagen außerhalb der neuen Karte und sind weg. Strg+Z holt sie zurück.";
    });
    public void PgKachelNeu(ProgramDocument d)
    {
        var id = BizJson.NewId("k");
        PgAendern(d, "Kachel angelegt", s => { var b = PgBild(d, s); if (b.W != 16 || b.H != 16) { b = PixelBild.Leer(BizJson.NewId("b"), "Neue Kachel", 16, 16); s.Bilder.Add(b); } s.Kacheln.Add(new() { Id = id, Name = b.Name, Z = s.NeuesZeichen().ToString(), Bild = b.Id, Art = "fest" }); });
        var v = PgS(d); (v.KachelId, v.Setze, v.Modus) = (id, "", 1); _progMsg[PixelKey] = "Kachel mit dem gewählten Bild angelegt. Unten stellst du Bild und Eigenschaft ein.";
    }
    public void PgKachelFeld(ProgramDocument d, string feld, string wert) => PgAendern(d, "Kachel geändert", s =>
    {
        var k = PgKachel(d, s) ?? throw new InvalidOperationException("Wähl zuerst eine Kachel.");
        switch (feld) { case "name": k.Name = PgText(wert, 40); break; case "art": k.Art = wert; break; case "bild": k.Bild = wert; break; case "weg": PixelMalen.KachelLoeschen(s, k.Id); _progMsg[PixelKey] = $"„{k.Name}“ gelöscht, auch von allen Karten. Strg+Z holt sie zurück."; break; default: throw new ArgumentException("Unbekanntes Feld."); }
    });

    // ---------------- Befehle: Figuren und Regeln ----------------

    public void PgArtNeu(ProgramDocument d)
    { var id = BizJson.NewId("a"); PgAendern(d, "Figur angelegt", s => s.Arten.Add(new() { Id = id, Name = $"Figur {s.Arten.Count + 1}", Bild = PgBild(d, s).Id })); var v = PgS(d); (v.ArtId, v.Modus) = (id, 2); }
    public void PgArtWeg(ProgramDocument d)
    {
        var n = ""; var r = 0; PgAendern(d, "Figur gelöscht", s => { var a = PgArt(d, s) ?? throw new InvalidOperationException("Die Spielfigur bleibt. Wähl eine andere Figur."); n = a.Name; r = PixelMalen.ArtLoeschen(s, a.Id); });
        PgS(d).ArtId = ""; PgS(d).Setze = ""; _progMsg[PixelKey] = $"„{n}“ gelöscht" + (r == 0 ? "" : r == 1 ? ", dazu 1 Regel" : $", dazu {r} Regeln") + ". Strg+Z holt alles zurück.";
    }
    public void PgArtFeld(ProgramDocument d, string feld, string wert) => PgAendern(d, "Figur geändert", s =>
    {
        var a = PgArt(d, s) ?? throw new InvalidOperationException("Wähl zuerst eine Figur.");
        switch (feld)
        {
            case "name": a.Name = PgText(wert, 40); a.Fremd = false; break; case "bild": a.Bild = wert; break; case "verhalten": a.Verhalten = wert; if (wert != "steht") a.Fest = false; break;
            case "tempo": a.Tempo = PgZahl(wert, "Tempo"); break; case "leben": a.Leben = PgZahl(wert, "Leben"); break; case "fest": a.Fest = wert == "1"; break;
            case "feuert": a.Feuert = wert; break; case "takt": a.Takt = PgZahl(wert, "Schusspause"); break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void PgSpielerFeld(ProgramDocument d, string feld, string wert) => PgAendern(d, "Spielfigur geändert", s =>
    {
        var a = s.Spieler;
        switch (feld)
        {
            case "bild": a.Bild = wert; break; case "lauf": a.BildLauf = wert; break; case "sprungbild": a.BildSprung = wert; break; case "tempo": a.Tempo = PgZahl(wert, "Tempo"); break; case "sprung": a.Sprung = PgZahl(wert, "Sprunghöhe"); break;
            case "leben": a.Leben = PgZahl(wert, "Leben"); break; case "schuss": a.Schuss = wert; break; case "takt": a.Takt = PgZahl(wert, "Schusspause"); break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void PgRegelNeu(ProgramDocument d)
    {
        var id = BizJson.NewId("r"); PgAendern(d, "Regel angelegt", s => s.Regeln.Add(s.Arten.FirstOrDefault(a => a.Verhalten != "schuss") is { } a ? new() { Id = id, Wenn = "beruehrt", Art = a.Id, Dann = [new() { Was = "punkte", N = 10 }] } : new() { Id = id, Wenn = "start", Dann = [new() { Was = "text", Text = "Los geht’s!" }] }));
        var v = PgS(d); (v.RegelId, v.Modus) = (id, 3);
    }
    public void PgRegelWeg(ProgramDocument d) { PgAendern(d, "Regel gelöscht", s => s.Regeln.Remove(PgRegel(d, s) ?? throw new InvalidOperationException("Es gibt keine Regel zum Löschen."))); PgS(d).RegelId = ""; _progMsg[PixelKey] = "Regel gelöscht. Strg+Z holt sie zurück."; }
    public void PgRegelFeld(ProgramDocument d, string feld, string wert, int nr = 0) => PgAendern(d, "Regel geändert", s =>
    {
        var r = PgRegel(d, s) ?? throw new InvalidOperationException("Wähl zuerst eine Regel."); string Erste() => s.Arten.FirstOrDefault()?.Id ?? throw new InvalidOperationException("Leg zuerst eine Figur an.");
        switch (feld)
        {
            case "wenn": r.Wenn = wert; var a = PixelSpiel.Ausloeser.First(x => x.Id == wert); r.Art = !a.Mit ? "" : r.Art != "" ? r.Art : Erste(); if (wert is not ("beruehrt" or "springt" or "trifft")) { r.Dann.RemoveAll(t => PixelSpiel.Taten.First(x => x.Id == t.Was).Objekt); if (r.Dann.Count == 0) r.Dann.Add(new() { Was = "punkte", N = 10 }); } break;
            case "art": r.Art = wert; break; case "n": r.N = PgZahl(wert, "Zahl"); break; case "und": r.UndArt = wert; break; case "undn": r.UndN = PgZahl(wert, "Anzahl"); break;
            case "was": { var t = r.Dann[nr]; t.Was = wert; var x = PixelSpiel.Taten.First(q => q.Id == wert); t.Art = !x.Mit ? "" : t.Art != "" ? t.Art : Erste(); t.N = 1; if (wert == "text" && t.Text == "") t.Text = "Text"; break; }
            case "tart": r.Dann[nr].Art = wert; break; case "tn": r.Dann[nr].N = PgZahl(wert, "Zahl"); break; case "text": r.Dann[nr].Text = PgText(wert, 90); break;
            case "dazu": r.Dann.Add(new() { Was = "punkte", N = 10 }); break; case "weg": r.Dann.RemoveAt(nr); break; default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });

    // ---------------- Spielen und prüfen ----------------

    /// <summary>T-0825m/n: Godot-Ordner eines Spiels. Er hängt an Kennung und Datei, damit eine Kopie nie den Ordner des Originals überschreibt.</summary>
    internal string PgGodotOrdner(ProgramDocument d) => Path.Combine(_core.DataRoot, "programme", "pixel-godot", Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(PgSpiel(d).Kennung + "|" + (d.Path is { } pf ? Path.GetFullPath(pf).ToUpperInvariant() : d.Id))))[..16].ToLowerInvariant());
    /// <summary>Legt das Godot-Projekt im eigenen Datenordner ab und startet es sichtbar im gefundenen Godot. Geladen wird nichts.</summary>
    public void PgGodot(ProgramDocument d)
    {
        if (!DarfAusfuehrenStill("pixelspiel.godot", out _)) throw new InvalidOperationException(NurErwachseneEngine);
        if (LibGodot() is not { } exe) throw new InvalidOperationException("Godot 4 ist auf diesem PC nicht eingerichtet. Richte es unter „Programme“ ein. Spielen geht hier auch ohne Godot.");
        var s = PgSpiel(d); var dir = PgGodotOrdner(d);
        foreach (var (name, inhalt) in PixelExport.Godot(s)) { var f = Path.Combine(dir, name); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, inhalt); }
        if (!LibStart(exe, Trendo.Core.ConsolePort.GameLibrary.PlayArgs(dir), dir)) throw new InvalidOperationException("Godot ließ sich nicht starten.");
        _progMsg[PixelKey] = "Das Spiel startet in einem eigenen Godot-Fenster. Zum Weiterbauen in Godot nimm „Datei, Exportieren, Godot-Projekt“.";
    }
    public void PgSpielen(ProgramDocument d) { var v = PgS(d); v.Modus = 4; v.Gespielt = true; v.Lauf = null; v.SpielLevel = 0; }
    public void PgAbHier(ProgramDocument d) { var l = Math.Clamp(PgS(d).Level, 0, PgSpiel(d).Level.Count - 1); PgSpielen(d); PgS(d).SpielLevel = l; }
    int PgTasten() => PgController?.Invoke() ?? (_opt.Isolated ? 0 : _pgPad.Tasten());

    /// <summary>Trendo sucht selbst einen Weg zum Ziel. Nichts gefunden heißt nicht, dass es keinen gibt – so steht es auch da.</summary>
    public async Task PgPruefen(ProgramDocument d)
    {
        var s = PgSpiel(d); var daten = PixelBau.Daten(s); var summe = s.SpielSumme(); using var stop = new CancellationTokenSource();
        await GtLauf(PixelKey, "Trendo spielt dein Spiel durch. Das dauert höchstens eine Minute.", async () =>
        {
            _pgStop = stop;
            try
            {
                var e = await Task.Run(() => PixelBot.Suche(daten, maxMs: 60_000, ct: stop.Token));
                if (e.Geschafft) { PgS(d).Weg = (summe, e.Band); _progMsg[PixelKey] = $"Das Spiel ist schaffbar: Ziel nach {Math.Max(1, e.Band.Length / 60)} Sekunden. Unter „Spielen“ kannst du den Weg ansehen."; }
                else _progMsg[PixelKey] = $"Trendo hat in „{s.Level[Math.Min(e.Level, s.Level.Count - 1)].Name}“ keinen Weg zum Ziel gefunden. Das heißt nicht, dass es keinen gibt. Spiel die Stelle selbst.";
            }
            catch (OperationCanceledException) { _progMsg[PixelKey] = "Prüfung abgebrochen."; }
            finally { _pgStop = null; }
        });
    }
    public void PgStop() { if (_pgStop is { } c) c.Cancel(); else _progMsg[PixelKey] = "Gerade läuft keine Prüfung."; }

    // ---------------- Einlesen ----------------

    static Pixmap PgPng(byte[] b)
    {
        using var q = SKBitmap.Decode(b, new SKImageInfo(PixelImport.PngMasse(b).W, PixelImport.PngMasse(b).H, SKColorType.Rgba8888, SKAlphaType.Unpremul)) ?? throw new InvalidDataException("Das PNG lässt sich nicht lesen.");
        return new(q.Width, q.Height, (byte[])q.Bytes.Clone());
    }
    static string[] PgEndungen => [".png", ".tmx", ".tmj", ".json"];
    /// <summary>Liest die Datei und fragt erst nach Bildgröße und Herkunft. Am Spiel ändert sich noch nichts.</summary>
    public void PgEinlesen(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(PixelKey, "Datei einlesen")) return;
        var png = Path.GetExtension(datei).Equals(".png", StringComparison.OrdinalIgnoreCase); var b = GtBytesDatei(datei, PgEndungen, png ? PixelImport.MaxBildBytes : PixelImport.MaxKarteBytes); var v = PgS(d);
        var p = png ? PixelImport.Png(b, PgPng) : null; int g = p is null ? 16 : PixelSpiel.Groessen.Where(x => p.W % x == 0 && p.H % x == 0).DefaultIfEmpty(16).OrderBy(x => Math.Abs(x - Math.Min(p.W, p.H))).First();
        v.Einlesen = (PgText(Path.GetFileNameWithoutExtension(datei), 40), p, png ? null : b, Path.GetDirectoryName(Path.GetFullPath(datei))!, g, g, ""); v.Modus = png ? 0 : 1; _progMsg.Remove(PixelKey);
    }
    public void PgEinlesenFertig(ProgramDocument d)
    {
        if (NurPersonSperre(PixelKey, "Datei einlesen")) return;
        var v = PgS(d); if (v.Einlesen is not { } e) return; var h = new List<string>(); var id = "";
        if (e.Herkunft.Trim().Length == 0) throw new ArgumentException("Trag ein, woher die Bilder stammen, zum Beispiel „selbst gezeichnet“ oder Name und Lizenz.");
        PgAendern(d, e.Png is null ? "Karte eingelesen" : "Bild eingelesen", s =>
        {
            if (e.Png is { } p) { (var b, h) = PixelImport.Bild(s, p, e.Name, e.W, e.H, e.Herkunft); id = b.Id; }
            else (_, h) = PixelImport.Tiled(s, e.Karte!, e.Name, n => Path.Combine(e.Ordner, n) is var f && File.Exists(f) ? GtBytesDatei(f, [".png", ".tsx", ".tsj", ".json", ".xml"], PixelImport.MaxBildBytes) : null, e.Herkunft, PgPng);
        });
        v.Einlesen = null; if (id != "") (v.BildId, v.Bild, v.Ebene) = (id, 0, 0); else { v.Level = int.MaxValue; v.Rolle = default; }
        _progMsg[PixelKey] = (id != "" ? $"„{e.Name}“ ist als neues Bild dazugekommen." : $"„{e.Name}“ ist als neues Level dazugekommen.") + (h.Count > 0 ? " " + string.Join(" ", h) : "");
    }
    async Task PgEinlesenWaehlen(ProgramDocument d, bool png)
    {
        if (NurPersonSperre(PixelKey, "Datei einlesen")) return;
        if (await PickMediaFile(png ? "pg-png" : "pg-tiled", png ? "Bild (PNG)" : "Karte aus Tiled", png ? ["*.png"] : ["*.tmx", "*.tmj", "*.json"]) is { } f) ProgramRun(PixelKey, () => PgEinlesen(d, f));
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction PgKiRegel => new(new AssistAction("regel.anlegen", "Eine Spielregel hinzufügen: wenn (Auslöser) und dann (Folge)",
        ["regel", "wenn", "dann", "punkte", "berührt", "gewonnen", "verloren", "spiel", "leben", "figur"],
        [new AssistParam("wenn", "Auslöser: " + string.Join(", ", PixelSpiel.Ausloeser.Select(a => a.Id))), new AssistParam("dann", "Folge: " + string.Join(", ", PixelSpiel.Taten.Select(a => a.Id))),
         new AssistParam("figur", "Figur beim Auslöser, Name aus „figuren“", Required: false), new AssistParam("zahl", "Zahl beim Auslöser (punkte, zeit, takt)", Required: false),
         new AssistParam("folge_figur", "Figur der Folge (entfernen, erzeugen, verbrauchen)", Required: false), new AssistParam("folge_zahl", "Zahl der Folge, z. B. Punkte", Required: false), new AssistParam("text", "Text bei der Folge text", Required: false)]),
        (d, a) =>
        {
            string V(string k) => a.GetValueOrDefault(k) ?? ""; var satz = "";
            PgAendern(d, "Regel hinzugefügt (KI)", s => { var r = PixelMalen.RegelAusWorten(s, V("wenn"), V("figur"), V("zahl"), V("dann"), V("folge_figur"), V("folge_zahl"), PgText(V("text"), 90)); s.Regeln.Add(r); satz = s.RegelText(r); });
            _progMsg[PixelKey] = "KI: " + satz;
        },
        (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Regel dazu. Alles andere im Spiel bleibt, wie es ist. Ein Rückgängig-Schritt nimmt sie zurück." };

    /// <summary>Nach jeder KI-Änderung: Es darf nur hinten genau eine Regel dazugekommen sein.</summary>
    public static string? PgKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = PixelSpiel.Aus(vorher); var b = PixelSpiel.Aus(nachher); var n = b.Regeln.Count - a.Regeln.Count; b.Regeln = [.. b.Regeln.Take(a.Regeln.Count)];
        return n is 0 or 1 && a.Summe() == b.Summe() ? null : "Die KI darf nur eine Regel hinzufügen. Bilder, Karten, Figuren und vorhandene Regeln änderst du selbst.";
    }
    /// <summary>Die KI sieht Figuren und Regeln, keine Bildpunkte. Namen aus eingelesenen Dateien und Texte im Spiel bleiben draußen: Sie könnten Anweisungen enthalten.</summary>
    static JsonObject PgKiView(JsonObject data)
    {
        var s = PixelSpiel.Aus(data).FuerKi();
        return new() { ["ansicht"] = PixelSpiel.Ansichten.First(a => a.Id == s.Ansicht).Name, ["figuren"] = new JsonArray([.. s.Arten.Select(a => (JsonNode)$"{a.Name} ({PixelSpiel.Verhalten.First(v => v.Id == a.Verhalten).Name})")]), ["regelsaetze"] = new JsonArray([.. s.Regeln.Select(r => (JsonNode)s.RegelText(r))]), ["level_anzahl"] = s.Level.Count };
    }

    ProgramSpec PgSpec() => new(PixelKey, PixelStudio, "Pixel-Spiele")
    {
        Sentence = "Figuren zeichnen, Level malen, Regeln zusammenklicken und sofort spielen. Weitergeben als eine HTML-Datei oder Godot-Projekt.",
        Folder = "Pixel-Spiele", FillHeight = true,
        GroupLevels = new() { ["Spiel"] = 0, ["Bild"] = 0, ["Karte und Figuren"] = 0, ["Klang"] = 0, ["Ansicht"] = 0 },
        Templates = [.. PixelVorlagen.Alle.Select(v => new ProgramTemplate(v.Id, v.Name, v.Hinweis, () => PixelVorlagen.Neu(v.Id, BizJson.NewId("px")).Json()))],
        Tools = [.. new[] { ("stift", "✎", "B"), ("radierer", "⌫", "E"), ("fuellen", "◧", "G"), ("linie", "╱", "L"), ("rechteck", "▭", "R"), ("pipette", "⊙", "I"), ("schieben", "✥", "V") }.Select(t =>
        { var n = PixelMalen.Werkzeuge.First(w => w.Id == t.Item1).Name; return new ProgramTool("pg-w-" + t.Item1, t.Item2, n, $"{n} ({t.Item3}), gilt beim Zeichnen und auf der Karte", d => { _pgWerkzeug = t.Item1; if (PgS(d).Modus > 1) PgS(d).Modus = 0; }, () => _pgWerkzeug == t.Item1) { Shortcut = t.Item3 }; })],
        Ribbon =
        [
            ("Spiel", [
                new ProgramCmd("pg-spielen", "Spielen", PgSpielen, Primary: true, Tip: "Von vorn spielen (F5)") { NoKi = true },
                new ProgramCmd("pg-regel", "Regel hinzufügen", PgRegelNeu, Tip: "Wenn …, dann …") { NoKi = true },
                new ProgramCmd("pg-regel-weg", "Regel löschen", PgRegelWeg, Level: 1) { NoKi = true },
                new ProgramCmd("pg-pruefen", "Ist es schaffbar?", d => GtLetzterLauf = PgPruefen(d), Tip: "Trendo sucht selbst einen Weg zum Ziel", Level: 1) { NoKi = true },
                new ProgramCmd("pg-godot", "In Godot spielen", PgGodot, Tip: "Startet das Spiel in dem Godot, das auf diesem PC eingerichtet ist", Level: 1) { NoKi = true }, // T-0824k: Claude darf starten, die lokale KI nicht
                new ProgramCmd("pg-bestenliste", "Bestenliste ein oder aus", PgBestenliste, Tip: "Die HTML-Datei meldet Punkte an den Spiele-Server", Level: 1) { NoKi = true },
                new ProgramCmd("pg-server", "Auf den Spiele-Server legen", d => PgServer(d), Tip: "Legt das Spiel in den Ordner des laufenden Servers und öffnet es im Browser", Level: 1) { NoKi = true },
                new ProgramCmd("pg-stop", "Prüfung abbrechen", _ => PgStop(), Level: 1) { NoKi = true },
            ]),
            ("Bild", [
                new ProgramCmd("pg-bild", "Neues Bild", d => PgBildNeu(d), Tip: "16 × 16 Bildpunkte") { NoKi = true },
                new ProgramCmd("pg-bild-gross", "Neues großes Bild", d => PgBildNeu(d, 32, 32), Tip: "32 × 32 Bildpunkte, zum Beispiel für einen Boss", Level: 1) { NoKi = true },
                new ProgramCmd("pg-kopie", "Bild kopieren", PgBildKopie, Level: 1) { NoKi = true },
                new ProgramCmd("pg-spiegeln", "Waagerecht spiegeln", d => PgBildTat(d, "Bild gespiegelt", b => PixelMalen.Drehen(b, "waagerecht")), Level: 1) { NoKi = true },
                new ProgramCmd("pg-kippen", "Senkrecht spiegeln", d => PgBildTat(d, "Bild gespiegelt", b => PixelMalen.Drehen(b, "senkrecht")), Level: 1) { NoKi = true },
                new ProgramCmd("pg-drehen", "Nach rechts drehen", d => PgBildTat(d, "Bild gedreht", b => PixelMalen.Drehen(b, "rechts")), Level: 1) { NoKi = true },
                new ProgramCmd("pg-bild-weg", "Bild löschen", PgBildWeg, Level: 1) { NoKi = true },
                new ProgramCmd("pg-png", "PNG einlesen …", d => _ = PgEinlesenWaehlen(d, true), Tip: "Ein Bild oder ein Bilderbogen kommt als neues Bild dazu", Level: 1) { NurPerson = true },
            ]),
            ("Karte und Figuren", [
                new ProgramCmd("pg-level", "Neues Level", d => PgLevelNeu(d)) { NoKi = true },
                new ProgramCmd("pg-level-kopie", "Level kopieren", d => PgLevelNeu(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("pg-level-weg", "Level löschen", PgLevelWeg, Level: 1) { NoKi = true },
                new ProgramCmd("pg-kachel", "Neue Kachel", PgKachelNeu, Tip: "Aus dem Bild, das unter „Zeichnen“ gewählt ist", Level: 1) { NoKi = true },
                new ProgramCmd("pg-kachel-weg", "Kachel löschen", d => PgKachelFeld(d, "weg", ""), Level: 1) { NoKi = true },
                new ProgramCmd("pg-figur", "Neue Figur", PgArtNeu, Level: 1) { NoKi = true },
                new ProgramCmd("pg-figur-weg", "Figur löschen", PgArtWeg, Level: 1) { NoKi = true },
                new ProgramCmd("pg-tiled", "Karte aus Tiled einlesen …", d => _ = PgEinlesenWaehlen(d, false), Tip: "TMX oder TMJ kommt als neues Level dazu", Level: 1) { NurPerson = true },
            ]),
            ("Klang", [
                new ProgramCmd("pg-v-5", "Klänge", d => PgS(d).Modus = 5, Tip: "Welcher Klang zu welchem Ereignis gehört") { NoKi = true },
                new ProgramCmd("pg-ton", "Ton ein oder aus", PgTonSchalten, Tip: "Gilt im Studio und als Anfang in HTML und Godot", Level: 1) { NoKi = true },
                new ProgramCmd("pg-ton-studio", "Klänge aus „Spiel-Sound & Musik“", d => _ = PgTonStudio(d), Tip: "Aus dem Klangprojekt, das dort geöffnet ist", Level: 1) { NurPerson = true },
                new ProgramCmd("pg-ton-paket", "Klangpaket einlesen …", d => _ = PgTonWaehlen(d), Tip: "ZIP-Datei aus „Spiel-Sound & Musik“", Level: 1) { NurPerson = true },
                new ProgramCmd("pg-ton-leeren", "Unbenutzte Klänge entfernen", PgTonAufraeumen, Level: 1) { NoKi = true },
            ]),
            ("Ansicht", [.. PgModes.Take(4).Select((n, i) => new ProgramCmd("pg-v-" + i, n, d => PgS(d).Modus = i) { NoKi = true })]),
        ],
        MainStep = d => PgS(d).Modus == 4 ? "pg-v-1" : "pg-spielen",
        Exports =
        [
            new("html", "Spiel als eine HTML-Datei", ".html", (d, f) => { var h = PixelExport.Html(PgSpiel(d)); return RzAtomic(f, t => File.WriteAllText(t, h, new System.Text.UTF8Encoding(false))); }),
            new("godot", "Godot-Projekt (ZIP)", ".zip", (d, f) => { var z = PixelExport.Zip(PixelExport.Godot(PgSpiel(d))); return RzAtomic(f, t => File.WriteAllBytes(t, z)); }),
            new("bogen", "Bilderbogen (PNG und JSON)", ".png", (d, f) =>
            {
                var (png, json) = PixelExport.Bogen(PgSpiel(d), Path.GetFileName(f)); RzAtomic(Path.ChangeExtension(f, ".json"), t => File.WriteAllText(t, json, new System.Text.UTF8Encoding(false)));
                return RzAtomic(f, t => File.WriteAllBytes(t, png));
            }) { Targets = (_, f) => [f, Path.ChangeExtension(f, ".json")] },
        ],
        SimpleExports = 2, SimplePrefer = ["pg-spielen", "pg-regel", "pg-bild", "pg-level"],
        KiActions = [PgKiRegel], KiCheck = KiOderClaude(PgKiCheck, PgClaudeCheck), KiView = PgKiView, KiNurSicht = true, KiDarfSichern = true, ToolsVisible = d => PgS(d).Modus <= 1, // eine Arbeitsdatei in Claudes Ordner trüge fremde Namen mit
        KiLocked = ["kennung"],
        KiHint = "Mit „regel.anlegen“ fügst du GENAU EINE Regel hinzu: wenn (Auslöser) und dann (Folge), dazu figur, zahl, folge_figur, folge_zahl oder text, wenn sie gebraucht werden. "
               + "Beispiel: wenn=beruehrt, figur=Münze, dann=punkte, folge_zahl=10. Nimm nur Figuren aus „figuren“. Bilder und Karten malt die Person. „regel.anlegen“ ist der einzige Schritt.",
        Menus = d => [new("Spiel", [new("pg-key-spielen", "Spielen", () => ProgramRun(PixelKey, () => PgSpielen(d)), "F5"), new("pg-key-hier", "Ab diesem Level spielen", () => ProgramRun(PixelKey, () => PgAbHier(d)), "Umschalt+F5")])],
        FirstStep = new("Spielen", "Probier das Spiel einmal aus. Danach baust du es um.", PgSpielen, d => !PgS(d).Gespielt && PgS(d).Modus != 4) { Befehl = "pg-spielen" }, FirstStepStreifen = true,
        Workspace = PgWorkspace, DataCheck = PgPruefeDaten, Properties = PgProperties,
        Status = d => { var s = PgSpiel(d); return $"{(s.Level.Count == 1 ? "1 Level" : s.Level.Count + " Level")} · {(s.Bilder.Count == 1 ? "1 Bild" : s.Bilder.Count + " Bilder")} · {(s.Regeln.Count == 1 ? "1 Regel" : s.Regeln.Count + " Regeln")}" + (s.Hinweise() is { Count: > 0 } h ? " · " + h[0] : ""); },
        Help = "Zeichnen: links ein Bild wählen, rechts Farbe, Ebene und Einzelbild. Linke Maustaste malt, rechte radiert. Mit der Tastatur bewegen die Pfeile den Zeiger, die Eingabetaste malt, Entf radiert. "
             + "Karte: „Vorn“ trägt und versperrt, „Hinten“ ist nur Bild. Figuren und der Startpunkt stehen in der Liste links. Regeln bestehen aus Wenn und Dann, ganz ohne Code. "
             + "Spielen: Pfeiltasten oder WASD, Leertaste ist A, X ist B, P hält an, Esc beendet. Ein Controller geht auch, gelesen werden Steuerkreuz und linker Stick. "
             + "Klänge: Jedes Spiel klingt sofort mit eigenen Klängen. Andere holst du aus „Spiel-Sound & Musik“. Beim Spielen schaltet M den Ton aus und an, auch in der HTML-Datei und in Godot. Dieselben Tasten ergeben immer denselben Verlauf, im Studio, in der HTML-Datei und in Godot.",
    };

    // ---------------- Arbeitsfläche ----------------

    Control PgWorkspace(ProgramDocument d)
    {
        var s = PgSpiel(d); var v = PgS(d); Control inhalt;
        if (s.Problem() is { } p) inhalt = P("Dieses Spiel lässt sich nicht anzeigen: " + p + " Strg+Z nimmt die letzte Änderung zurück.", Text);
        else if (v.Einlesen is { } e) inhalt = PgEinlesenView(d, e);
        else inhalt = v.Modus switch { 1 => PgKarteView(d, s), 2 => PgFigurenView(d, s), 3 => PgRegelnView(d, s), 4 => PgSpielView(d, s), 5 => PgKlangView(d, s), _ => PgZeichnenView(d, s) };
        var grid = WorkSurface.Mark(GtRahmen("pg-work", PixelKey, "pg", GtAnsichten(PixelKey, "pg", PgModes, v.Modus, i => { if (i == 4) PgSpielen(d); else v.Modus = i; }), inhalt), "Sprite-Zeichner mit Ebenen, Kachelkarte, Wenn-Dann-Regeln und Spielfläche (wie GB Studio und Aseprite)");
        BueroFileDrop(grid, PixelKey, BueroExt([.. PgEndungen, ".zip"]), "ein PNG, eine Tiled-Karte oder ein Klangpaket", (doc, files) => { if (Path.GetExtension(files[0]).Equals(".zip", StringComparison.OrdinalIgnoreCase)) _ = PgTonPaket(doc, files[0]); else PgEinlesen(doc, files[0]); });
        return grid;
    }

    Control PgF(string name, string label, string wert, Action<string> commit, double breite = 80) => GeldBeschriftet(label, GeldFeld(PixelKey, name, wert, label, commit, breite));
    Control PgWahl(string name, string label, IEnumerable<(string Id, string Name)> liste, string aktiv, Action<string> setzen, double breite = 150)
    { var l = liste.ToList(); return HbWahl(name, label, [.. l.Select(x => x.Name)], l.FindIndex(x => x.Id == aktiv), i => ProgramRun(PixelKey, () => setzen(l[i].Id)), breite); }
    Control PgHaken(string name, string label, bool an, Action<bool> setzen)
    { var c = new CheckBox { Name = name, Content = label, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, label); c.IsCheckedChanged += (_, _) => ProgramRun(PixelKey, () => setzen(c.IsChecked == true)); return c; }
    Button PgKnopf(string name, string label, Action click, string? tip = null) => GeldKnopf(name, label, () => ProgramRun(PixelKey, click), tip);
    static IEnumerable<(string, string)> PgBilder(PixelSpiel s, bool leer = false) => (leer ? new[] { ("", "Keins") } : []).Concat(s.Bilder.Select(b => (b.Id, b.Name)));
    static IEnumerable<(string, string)> PgArten(PixelSpiel s, string? leer = null, bool schuss = false) => (leer is null ? [] : new[] { ("", leer) }).Concat(s.Arten.Where(a => !schuss || a.Verhalten == "schuss").Select(a => (a.Id, a.Name)));

    /// <summary>Liste mit kleinen Bildern: Pfeiltasten wandern, die Wahl gilt sofort.</summary>
    ListBox PgListe(string name, string label, PixelSpiel s, IReadOnlyList<(string Id, string Name, PixelBild? Bild)> zeilen, string aktiv, Action<string> wahl)
    {
        // Namen, die gekürzt gleich aussehen, bekommen rechts ihre Nummer
        static string Anfang(string t) { t = string.Join(' ', t.Normalize(System.Text.NormalizationForm.FormKC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant(); return t.Length > 14 ? t[..7] + "…" : t; } // neben der Nummer bleiben rund acht Zeichen sichtbar
        var gleich = zeilen.GroupBy(z => Anfang(z.Name)).Where(g => g.Count() > 1).SelectMany(g => g.Select((z, i) => (z.Id, Nr: i + 1))).ToDictionary(x => x.Id, x => x.Nr);
        var l = new ListBox { Name = name, Background = Brushes.Transparent, ItemsSource = zeilen.Select(z =>
        {
            var doppelt = gleich.TryGetValue(z.Id, out var nummer);
            var sp = new DockPanel(); if (z.Bild is { } b) { var bi = PixelGrafik.Bildchen(s, b); bi.Margin = new Thickness(0, 0, Raster.A8, 0); sp.Children.Add(bi); }
            if (doppelt) { var n = new TextBlock { Text = $"Nr. {nummer}", FontSize = Schrift.Hilfe, Foreground = Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(Raster.A4, 0, 0, 0) }; DockPanel.SetDock(n, Avalonia.Controls.Dock.Right); sp.Children.Add(n); }
            sp.Children.Add(new TextBlock { Text = z.Name.ReplaceLineEndings(" "), FontSize = Schrift.Text, Foreground = Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            var i = new ListBoxItem { Content = sp, Padding = new Thickness(Raster.A8, 3) }; ToolTip.SetTip(i, z.Name); AutomationProperties.SetName(i, doppelt ? $"{z.Name}, Nr. {nummer}" : z.Name); return i;
        }).ToList() };
        ScrollViewer.SetHorizontalScrollBarVisibility(l, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); AutomationProperties.SetName(l, label); var nr = zeilen.ToList().FindIndex(z => z.Id == aktiv); l.SelectedIndex = nr;
        l.AttachedToVisualTree += (_, _) => { if (l.SelectedIndex >= 0) l.ScrollIntoView(l.SelectedIndex); if (_pgListe == name) { _pgListe = ""; UiThread.Post(() => (l.ContainerFromIndex(Math.Max(0, l.SelectedIndex)) ?? l).Focus(NavigationMethod.Directional)); } };
        l.SelectionChanged += (_, _) => { if (l.SelectedIndex < 0 || l.SelectedIndex == nr) return; nr = l.SelectedIndex; _pgListe = name; wahl(zeilen[nr].Id); Show(PixelKey); };
        return l;
    }
    string _pgListe = "";
    static Border PgKarte(Control c, int spalte) { var b = GeldKarte(c); b.Padding = new Thickness(Raster.A8); Grid.SetColumn(b, spalte); return b; }
    static ScrollViewer PgRollen(Control c) => new() { Content = c, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    void PgFokus(PgSicht v, Control c) { if (!v.Fokus) return; v.Fokus = false; c.AttachedToVisualTree += (_, _) => UiThread.Post(() => c.Focus()); }

    Control PgZeichnenView(ProgramDocument d, PixelSpiel s)
    {
        var v = PgS(d); var b = PgBild(d, s); var g = new Grid { ColumnDefinitions = new("170,8,*,8,224") };
        g.Children.Add(PgKarte(PgListe("pg-bilder", "Bilder", s, [.. s.Bilder.Select(x => (x.Id, x.Name, (PixelBild?)x))], b.Id, id => { v.BildId = id; v.Bild = v.Ebene = 0; }), 0));
        var fl = new PixelBildFlaeche(b, v.Bild, v.Ebene, v.Haut) { Name = "pg-flaeche", Spiel = s, Werkzeug = _pgWerkzeug, Farbe = v.Farbe, SpiegelX = v.SpiegelX, SpiegelY = v.SpiegelY, Zeiger = v.ZeigerBild, Fertig = (f, t) => ProgramRun(PixelKey, () => PgGemalt(d, f, t)), ZeigerBewegt = (x, y) => v.ZeigerBild = (x, y) };
        fl.Aufgenommen = c => { if (c != '.') v.Farbe = c; _pgWerkzeug = "stift"; Show(PixelKey); }; AutomationProperties.SetName(fl, $"Zeichenfläche {b.Name}, {b.W} mal {b.H} Bildpunkte"); PgFokus(v, fl);
        // Einzelbilder als Filmstreifen unter der Fläche
        var film = new ListBox { Name = "pg-film", Background = Brushes.Transparent, ItemsPanel = new Avalonia.Controls.Templates.FuncTemplate<Panel?>(() => new StackPanel { Orientation = Orientation.Horizontal }), ItemsSource = b.Bilder.Select((_, i) => { var it = new ListBoxItem { Padding = new Thickness(4), Content = new StackPanel { Children = { PixelGrafik.Bildchen(s, b, 32, i), new TextBlock { Text = $"{i + 1}", FontSize = Schrift.Hilfe, Foreground = Text, HorizontalAlignment = HorizontalAlignment.Center } } } }; AutomationProperties.SetName(it, $"Einzelbild {i + 1}"); return it; }).ToList(), SelectedIndex = v.Bild };
        ScrollViewer.SetHorizontalScrollBarVisibility(film, Avalonia.Controls.Primitives.ScrollBarVisibility.Auto); AutomationProperties.SetName(film, "Einzelbilder"); film.SelectionChanged += (_, _) => { if (film.SelectedIndex >= 0 && film.SelectedIndex != v.Bild) { v.Bild = film.SelectedIndex; Show(PixelKey); } };
        var filmZeile = new WrapPanel { Children = {
            PgKnopf("pg-film-neu", "Einzelbild dazu", () => { PgBildTat(d, "Einzelbild hinzugefügt", x => PixelMalen.BildDazu(x, v.Bild)); v.Bild++; }, "Kopiert das gewählte Einzelbild dahinter"),
            PgKnopf("pg-film-vor", "Nach vorn", () => PgBildTat(d, "Einzelbild verschoben", x => v.Bild = PixelMalen.BildTauschen(x, v.Bild, -1))), PgKnopf("pg-film-weg", "Entfernen", () => PgBildTat(d, "Einzelbild entfernt", x => PixelMalen.BildWeg(x, v.Bild))),
            PgHaken("pg-haut", "Voriges Bild durchscheinen", v.Haut, an => v.Haut = an) } };
        var mitte = new Grid { RowDefinitions = new("*,Auto,Auto") }; mitte.Children.Add(fl); Grid.SetRow(film, 1); mitte.Children.Add(film); Grid.SetRow(filmZeile, 2); mitte.Children.Add(filmZeile); g.Children.Add(PgKarte(mitte, 2));

        var r = new StackPanel { Spacing = Raster.A8 };
        var pal = new PixelPalette(s.Farben, v.Farbe) { Name = "pg-palette", HorizontalAlignment = HorizontalAlignment.Left }; pal.Gewaehlt = c => { v.Farbe = c; _pgListe = "pg-palette"; if (_pgWerkzeug is "radierer" or "pipette" or "schieben") _pgWerkzeug = "stift"; Show(PixelKey); };
        if (_pgListe == "pg-palette") { _pgListe = ""; pal.AttachedToVisualTree += (_, _) => UiThread.Post(() => pal.Focus()); }
        r.Children.Add(pal);
        r.Children.Add(new WrapPanel { Children = { PgF("pg-hex", "Farbe", s.Farben[Math.Max(0, PixelSpiel.Zeichen.IndexOf(v.Farbe) - 1)], w => PgFarbe(d, w, false), 90), GeldBeschriftet(" ", PgKnopf("pg-farbe-neu", "Farbe dazu", () => PgFarbe(d, "#808080", true), "Hängt Grau an, dann links den Wert ändern")) } });
        r.Children.Add(PgHaken("pg-spx", "Links und rechts gleich", v.SpiegelX, an => v.SpiegelX = an)); r.Children.Add(PgHaken("pg-spy", "Oben und unten gleich", v.SpiegelY, an => v.SpiegelY = an));
        var eb = new ListBox { Name = "pg-ebenen", Background = Brushes.Transparent, ItemsSource = b.Ebenen.Select((e, i) => (e, i)).Reverse().Select(x => new ListBoxItem { Content = x.e.Name + (x.e.Sichtbar ? "" : " (aus)"), Padding = new Thickness(Raster.A8, 3) }).ToList(), SelectedIndex = b.Ebenen.Count - 1 - v.Ebene };
        AutomationProperties.SetName(eb, "Ebenen, oberste zuerst"); eb.SelectionChanged += (_, _) => { if (eb.SelectedIndex >= 0 && b.Ebenen.Count - 1 - eb.SelectedIndex is var n && n != v.Ebene) { v.Ebene = n; Show(PixelKey); } };
        r.Children.Add(H("Ebenen", Schrift.Zwischentitel)); r.Children.Add(eb);
        Button K(string n, string l, Action a) { var k = PgKnopf(n, l, a); k.Margin = new Thickness(0, 0, 6, 6); k.Padding = new Thickness(Raster.A8, 4); return k; }
        r.Children.Add(new WrapPanel { Children = { K("pg-eb-neu", "Neu", () => PgBildTat(d, "Ebene hinzugefügt", x => { PixelMalen.EbeneDazu(x); v.Ebene = x.Ebenen.Count - 1; })), K("pg-eb-aus", "Ein/Aus", () => PgBildTat(d, "Ebene ein- oder ausgeblendet", x => x.Ebenen[v.Ebene].Sichtbar ^= true)),
            K("pg-eb-hoch", "Höher", () => PgBildTat(d, "Ebene verschoben", x => v.Ebene = PixelMalen.EbeneTauschen(x, v.Ebene, 1))), K("pg-eb-weg", "Löschen", () => PgBildTat(d, "Ebene gelöscht", x => PixelMalen.EbeneWeg(x, v.Ebene))) } });
        r.Children.Add(PgF("pg-b-name", "Name", b.Name, w => PgBildTat(d, "Bild umbenannt", x => x.Name = PgText(w, 40)), 190));
        r.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { PgF("pg-b-fps", "Bilder je Sekunde", $"{b.Fps}", w => PgBildTat(d, "Tempo geändert", x => x.Fps = PgZahl(w, "Bilder je Sekunde"))), new PixelVorschau(s, b) } });
        if (b.Herkunft != "") r.Children.Add(P("Herkunft: " + b.Herkunft, Muted));
        g.Children.Add(PgKarte(PgRollen(r), 4)); return g;
    }

    Control PgKarteView(ProgramDocument d, PixelSpiel s)
    {
        var v = PgS(d); var l = PgLevel(d, s); var k = PgKachel(d, s); var g = new Grid { ColumnDefinitions = new("210,8,*") };
        var zeilen = new List<(string, string, PixelBild?)> { ("start", "Startpunkt", s.BildOf(s.Spieler.Bild)) }; zeilen.AddRange(s.Kacheln.Select(x => ("k:" + x.Id, x.Name, s.BildOf(x.Bild)))); zeilen.AddRange(s.Arten.Where(a => a.Verhalten != "schuss").Select(x => ("a:" + x.Id, "Figur: " + x.Name, s.BildOf(x.Bild))));
        var links = new Grid { RowDefinitions = new("*,Auto") };
        links.Children.Add(PgListe("pg-bausteine", "Startpunkt, Kacheln und Figuren", s, zeilen, v.Setze == "start" ? "start" : v.Setze != "" ? "a:" + v.Setze : "k:" + k?.Id, id =>
        { if (id == "start") v.Setze = id; else if (id[0] == 'a') v.Setze = id[2..]; else { v.Setze = ""; v.KachelId = id[2..]; } if (_pgWerkzeug is "radierer" or "pipette" or "schieben") _pgWerkzeug = "stift"; }));
        if (v.Setze == "" && k is not null)
        {
            var kp = new StackPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { PgF("pg-k-name", "Kachel", k.Name, w => PgKachelFeld(d, "name", w), 180), PgWahl("pg-k-art", "Eigenschaft", PixelSpiel.KachelArten, k.Art, w => PgKachelFeld(d, "art", w), 180), PgWahl("pg-k-bild", "Bild", s.Bilder.Where(b => b.W == 16 && b.H == 16).Select(b => (b.Id, b.Name)), k.Bild, w => PgKachelFeld(d, "bild", w), 180) } };
            Grid.SetRow(kp, 1); links.Children.Add(kp);
        }
        g.Children.Add(PgKarte(links, 0));
        var fl = new PixelKarteFlaeche(s, l, v.Hinten, v.Zoom) { Name = "pg-karte", Spiel = s, Werkzeug = _pgWerkzeug, Farbe = k?.Z[0] ?? '.', Setze = v.Setze, Kollision = v.Kollision, Zeiger = (Math.Min(v.ZeigerKarte.Item1, l.W - 1), Math.Min(v.ZeigerKarte.Item2, l.H - 1)), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            Fertig = (f, t) => ProgramRun(PixelKey, () => PgKarteGemalt(d, f, t)), ZeigerBewegt = (x, y) => v.ZeigerKarte = (x, y), Gesetzt = (x, y, weg) => ProgramRun(PixelKey, () => PgSetzen(d, x, y, weg)) };
        fl.Aufgenommen = c => { if (s.Kacheln.FirstOrDefault(x => x.Z[0] == c) is { } n) v.KachelId = n.Id; _pgWerkzeug = "stift"; Show(PixelKey); }; AutomationProperties.SetName(fl, $"Karte {l.Name}, {l.W} mal {l.H} Felder"); PgFokus(v, fl);
        var sv = new ScrollViewer { Name = "pg-karte-rollen", Content = fl, AllowAutoHide = false, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto }; // Balken mit eigenem Platz: Sonst liegt er über der letzten Reihe und fängt dort den Klick ab (T-0825i)
        var ziel = v.Rolle; sv.Loaded += (_, _) => { sv.Offset = ziel; sv.ScrollChanged += (_, _) => v.Rolle = sv.Offset; };
        var kopf = new WrapPanel { Children = {
            PgWahl("pg-level", "Level", s.Level.Select((x, i) => ($"{i}", $"{i + 1}. {x.Name}")), $"{v.Level}", w => { v.Level = int.Parse(w); v.Rolle = default; }, 160), PgWahl("pg-schicht", "Malen auf", [("v", "Vorn"), ("h", "Hinten")], v.Hinten ? "h" : "v", w => v.Hinten = w == "h", 90),
            PgWahl("pg-zoom", "Größe", [("16", "Klein"), ("32", "Mittel"), ("48", "Groß")], $"{v.Zoom:0}", w => { v.Rolle *= double.Parse(w) / v.Zoom; v.Zoom = double.Parse(w); }, 90), GeldBeschriftet(" ", PgHaken("pg-kollision", "Kollision zeigen", v.Kollision, an => v.Kollision = an)),
            GeldBeschriftet(" ", PgKnopf("pg-hier", "Ab hier spielen", () => PgAbHier(d), "Dieses Level spielen (Umschalt+F5)")) } };
        var rechts = new Grid { RowDefinitions = new("Auto,Auto,*") }; rechts.Children.Add(kopf);
        if (v.Kollision) { var t = P("Blau versperrt, Grün trägt nur von oben, Rot kostet Leben.", Muted); Grid.SetRow(t, 1); rechts.Children.Add(t); }
        Grid.SetRow(sv, 2); rechts.Children.Add(sv); g.Children.Add(PgKarte(rechts, 2)); return g;
    }

    Control PgFigurenView(ProgramDocument d, PixelSpiel s)
    {
        var v = PgS(d); var a = PgArt(d, s); var g = new Grid { ColumnDefinitions = new("230,8,*") };
        g.Children.Add(PgKarte(PgListe("pg-figuren", "Figuren", s, [("", "Spielfigur", s.BildOf(s.Spieler.Bild)), .. s.Arten.Select(x => (x.Id, x.Name, s.BildOf(x.Bild)))], a?.Id ?? "", id => v.ArtId = id), 0));
        var r = new StackPanel { Name = "pg-figur", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) };
        if (a is null)
        {
            var f = s.Spieler; void F(string n, string w) => PgSpielerFeld(d, n, w); r.Children.Add(H("Spielfigur", Schrift.Zwischentitel));
            r.Children.Add(new WrapPanel { Children = { new PixelVorschau(s, s.BildOf(f.BildLauf) ?? s.BildOf(f.Bild)!) { Margin = new Thickness(0, 0, 16, 8) }, PgWahl("pg-s-bild", "Bild", PgBilder(s), f.Bild, w => F("bild", w)), PgWahl("pg-s-lauf", "Bild beim Laufen", PgBilder(s, true), f.BildLauf, w => F("lauf", w)), PgWahl("pg-s-sprung", "Bild beim Springen", PgBilder(s, true), f.BildSprung, w => F("sprungbild", w)) } });
            var z = new WrapPanel { Children = { PgF("pg-s-leben", "Leben (1 bis 9)", $"{f.Leben}", w => F("leben", w), 110), PgF("pg-s-tempo", "Tempo (Bildpunkte je Sekunde)", $"{f.Tempo}", w => F("tempo", w), 190) } };
            if (s.Ansicht == "seite") z.Children.Add(PgF("pg-s-hoch", "Sprunghöhe (Bildpunkte)", $"{f.Sprung}", w => F("sprung", w), 160)); r.Children.Add(z);
            r.Children.Add(new WrapPanel { Children = { PgWahl("pg-s-schuss", "Verschießt", PgArten(s, "Nichts", true), f.Schuss, w => F("schuss", w)), PgF("pg-s-takt", "Schusspause (Zehntelsekunden)", $"{f.Takt}", w => F("takt", w), 190) } });
            r.Children.Add(P("Ein Feld der Karte hat 16 Bildpunkte.", Muted));
        }
        else
        {
            void F(string n, string w) => PgArtFeld(d, n, w); r.Children.Add(H(a.Name, Schrift.Zwischentitel));
            r.Children.Add(new WrapPanel { Children = { new PixelVorschau(s, s.BildOf(a.Bild)!) { Margin = new Thickness(0, 0, 16, 8) }, PgF("pg-a-name", "Name", a.Name, w => F("name", w), 170), PgWahl("pg-a-bild", "Bild", PgBilder(s), a.Bild, w => F("bild", w)), PgWahl("pg-a-verhalten", "Verhalten", PixelSpiel.Verhalten, a.Verhalten, w => F("verhalten", w), 230) } });
            r.Children.Add(new WrapPanel { Children = { PgF("pg-a-tempo", "Tempo (Bildpunkte je Sekunde)", $"{a.Tempo}", w => F("tempo", w), 190), PgF("pg-a-leben", "Leben (1 bis 99)", $"{a.Leben}", w => F("leben", w), 110) } });
            if (a.Verhalten == "steht") r.Children.Add(PgHaken("pg-a-fest", "Versperrt den Weg", a.Fest, an => F("fest", an ? "1" : "0")));
            if (a.Verhalten != "schuss") r.Children.Add(new WrapPanel { Children = { PgWahl("pg-a-feuert", "Verschießt", PgArten(s, "Nichts", true), a.Feuert, w => F("feuert", w)), PgF("pg-a-takt", "Schusspause (Zehntelsekunden)", $"{a.Takt}", w => F("takt", w), 190) } });
            r.Children.Add(H("Regeln mit dieser Figur", Schrift.Zwischentitel)); var regeln = s.Regeln.Where(x => x.Art == a.Id || x.UndArt == a.Id || x.Dann.Any(t => t.Art == a.Id)).ToList();
            if (regeln.Count == 0) r.Children.Add(P("Noch keine.", Muted)); foreach (var x in regeln.Take(12)) r.Children.Add(P(s.RegelText(x), Text));
        }
        g.Children.Add(PgKarte(PgRollen(r), 2)); return g;
    }

    Control PgRegelnView(ProgramDocument d, PixelSpiel s)
    {
        var v = PgS(d); var r = PgRegel(d, s); var g = new Grid { RowDefinitions = new("*,8,Auto") };
        var liste = new ListBox { Name = "pg-regeln", Background = Brushes.Transparent, ItemsSource = s.Regeln.Select((x, i) => new ListBoxItem { Content = new TextBlock { Text = $"{i + 1}. {s.RegelText(x)}", TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text }, Padding = new Thickness(Raster.A8, 5) }).ToList(), SelectedIndex = r is null ? -1 : s.Regeln.IndexOf(r) };
        ScrollViewer.SetHorizontalScrollBarVisibility(liste, Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled); AutomationProperties.SetName(liste, "Spielregeln");
        liste.AttachedToVisualTree += (_, _) => { if (liste.SelectedIndex >= 0) liste.ScrollIntoView(liste.SelectedIndex); if (_pgListe == "pg-regeln") { _pgListe = ""; UiThread.Post(() => (liste.ContainerFromIndex(Math.Max(0, liste.SelectedIndex)) ?? liste).Focus(NavigationMethod.Directional)); } };
        liste.SelectionChanged += (_, _) => { if (liste.SelectedIndex >= 0 && s.Regeln[liste.SelectedIndex].Id is var id && id != r?.Id) { v.RegelId = id; _pgListe = "pg-regeln"; Show(PixelKey); } };
        g.Children.Add(PgKarte(liste, 0)); var sp = new StackPanel { Name = "pg-regel-detail", Margin = new Thickness(Raster.A8, 0) };
        if (r is null) sp.Children.Add(P("Noch keine Regel. „Regel hinzufügen“ legt eine an.", Muted));
        else
        {
            void F(string n, string w, int nr = 0) => PgRegelFeld(d, n, w, nr); var a = PixelSpiel.Ausloeser.First(x => x.Id == r.Wenn);
            var wenn = new WrapPanel { Children = { PgWahl("pg-r-wenn", "Wenn", PixelSpiel.Ausloeser.Select(x => (x.Id, x.Name.TrimEnd(':'))), r.Wenn, w => F("wenn", w), 240) } };
            if (a.Mit) wenn.Children.Add(PgWahl("pg-r-art", "Figur", PgArten(s), r.Art, w => F("art", w))); if (a.Zahl) wenn.Children.Add(PgF("pg-r-n", "Zahl", $"{r.N}", w => F("n", w)));
            wenn.Children.Add(PgWahl("pg-r-und", "Und der Spieler hat", PgArten(s, "Egal"), r.UndArt, w => F("und", w))); if (r.UndArt != "") wenn.Children.Add(PgF("pg-r-undn", "Anzahl", $"{r.UndN}", w => F("undn", w))); sp.Children.Add(wenn);
            for (var i = 0; i < r.Dann.Count; i++)
            {
                var t = r.Dann[i]; var nr = i; var x = PixelSpiel.Taten.First(q => q.Id == t.Was);
                var z = new WrapPanel { Children = { PgWahl($"pg-r-was-{i}", i == 0 ? "Dann" : "Und dann", PixelSpiel.Taten.Where(q => !q.Objekt || r.Wenn is "beruehrt" or "springt" or "trifft").Select(q => (q.Id, q.Name)), t.Was, w => F("was", w, nr), 270) } };
                if (x.Mit) z.Children.Add(PgWahl($"pg-r-tart-{i}", "Figur", PgArten(s), t.Art, w => F("tart", w, nr))); if (x.Zahl) z.Children.Add(PgF($"pg-r-tn-{i}", "Zahl", $"{t.N}", w => F("tn", w, nr))); if (t.Was == "text") z.Children.Add(PgF($"pg-r-text-{i}", "Text", t.Text, w => F("text", w, nr), 300));
                if (r.Dann.Count > 1) z.Children.Add(GeldBeschriftet(" ", PgKnopf($"pg-r-weg-{i}", "Entfernen", () => F("weg", "", nr)))); sp.Children.Add(z);
            }
            if (r.Dann.Count < PixelSpiel.MaxTaten) sp.Children.Add(new WrapPanel { Children = { PgKnopf("pg-r-dazu", "Weitere Folge", () => F("dazu", "")) } });
        }
        var unten = GeldKarte(new ScrollViewer { Content = sp, MaxHeight = 260 }); unten.Padding = new Thickness(Raster.A8); Grid.SetRow(unten, 2); g.Children.Add(unten); return g;
    }

    Control PgSpielView(ProgramDocument d, PixelSpiel s)
    {
        var v = PgS(d); var summe = s.SpielSumme(); v.Ton = s.Ton;
        if (v.Lauf is not { } l || l.Summe != summe || l.Level != v.SpielLevel)
        {
            var f = new PixelSpielFlaeche(PixelBau.Daten(s), v.SpielLevel) { Name = "pg-spiel", Controller = PgTasten, Ton = k => PgTonSpiele(v.Ton, k), TonTaste = () => ProgramRun(PixelKey, () => PgTonSchalten(d)), Verlassen = PgTonZu, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            f.Schluss = () => { v.Modus = 1; Show(PixelKey); }; v.Lauf = l = (summe, v.SpielLevel, f);
        }
        if (l.Flaeche.Parent is Panel alt) alt.Children.Remove(l.Flaeche); // dieselbe Spielfläche behalten, sonst finge das Spiel bei jeder Meldung neu an
        var kopf = new WrapPanel { Children = {
            PgWahl("pg-s-level", "Ab Level", s.Level.Select((x, i) => ($"{i}", $"{i + 1}. {x.Name}")), $"{v.SpielLevel}", w => v.SpielLevel = int.Parse(w), 170),
            GeldBeschriftet(" ", GeldKnopf("pg-neustart", "Neu starten", () => { l.Flaeche.NeuStarten(); l.Flaeche.Focus(); })), GeldBeschriftet(" ", GeldKnopf("pg-pause", "Pause", () => { l.Flaeche.Anhalten(); l.Flaeche.Focus(); }, "Anhalten und weiterspielen (P)")), GeldBeschriftet(" ", PgKnopf("pg-ton-knopf", s.Ton.Aus ? "Ton an" : "Ton aus", () => PgTonSchalten(d))) } };
        if (v.Weg is { } weg && weg.Summe == summe) kopf.Children.Add(GeldBeschriftet(" ", PgKnopf("pg-weg", "Gefundenen Weg ansehen", () => PgWegZeigen(d))));
        var g = new Grid { RowDefinitions = new("Auto,*,Auto") }; g.Children.Add(kopf); Grid.SetRow(l.Flaeche, 1); g.Children.Add(l.Flaeche);
        var t = P("Pfeiltasten oder WASD, Leertaste = A, X = B, P = Pause, M = Ton, Esc = zurück. " + (_pgPad.Da ? "Controller verbunden." : "Controller geht auch."), Muted); Grid.SetRow(t, 2); g.Children.Add(t);
        return PgKarte(g, 0);
    }
    public void PgWegZeigen(ProgramDocument d)
    {
        var v = PgS(d); var s = PgSpiel(d); if (v.Weg is not { } w || w.Summe != s.SpielSumme()) throw new InvalidOperationException("Das Spiel hat sich geändert. Lass es noch einmal prüfen.");
        PgSpielen(d); Show(PixelKey); v.Lauf!.Value.Flaeche.BandAb(w.Band);
    }

    Control PgEinlesenView(ProgramDocument d, (string Name, Pixmap? Png, byte[]? Karte, string Ordner, int W, int H, string Herkunft) e)
    {
        var v = PgS(d); var sp = new StackPanel { Name = "pg-einlesen", Spacing = Raster.A8, Margin = new Thickness(Raster.A8) };
        sp.Children.Add(H(e.Png is null ? $"Karte „{e.Name}“ einlesen" : $"Bild „{e.Name}“ einlesen", Schrift.Zwischentitel));
        sp.Children.Add(P(e.Png is { } p ? $"{p.W} × {p.H} Bildpunkte. Es kommt als neues Bild dazu, vorhandene Bilder bleiben. Farben werden an die Palette angepasst, sobald sie voll ist." : "Die Karte kommt als neues Level dazu, vorhandene Level bleiben. Das Kachelbild muss im selben Ordner liegen.", Text));
        if (e.Png is not null)
        {
            var gr = PixelSpiel.Groessen.Select(x => ($"{x}", $"{x}")).ToList();
            sp.Children.Add(new WrapPanel { Children = { PgWahl("pg-ein-w", "Breite je Einzelbild", gr, $"{e.W}", w => v.Einlesen = v.Einlesen!.Value with { W = int.Parse(w) }), PgWahl("pg-ein-h", "Höhe je Einzelbild", gr, $"{e.H}", w => v.Einlesen = v.Einlesen!.Value with { H = int.Parse(w) }) } });
        }
        var t = new TextBox { Name = "pg-ein-herkunft", Text = e.Herkunft, Width = 420, MaxLength = 200, PlaceholderText = "z. B. selbst gezeichnet", HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(t, "Herkunft und Lizenz"); t.TextChanged += (_, _) => { if (v.Einlesen is not { } x || (t.Text ?? "") == x.Herkunft) return; if (NurPersonSperre(PixelKey, "Herkunft angeben")) t.Text = x.Herkunft; else v.Einlesen = x with { Herkunft = t.Text ?? "" }; };
        sp.Children.Add(GeldBeschriftet("Herkunft und Lizenz (steht später in jedem Export)", t)); var ja = PgKnopf("pg-ein-ja", "Übernehmen", () => PgEinlesenFertig(d)); ja.Classes.Add("haupt");
        sp.Children.Add(new WrapPanel { Children = { ja, PgKnopf("pg-ein-nein", "Abbrechen", () => v.Einlesen = null) } }); return PgKarte(sp, 0);
    }

    public void PgBestenliste(ProgramDocument d)
    {
        var an = false; PgAendern(d, "Bestenliste geschaltet", s => an = s.Bestenliste = !s.Bestenliste);
        _progMsg[PixelKey] = an ? "Die Bestenliste ist an. Leg das Spiel jetzt auf den Spiele-Server." : "Die Bestenliste ist aus. Die HTML-Datei geht nicht ins Netz.";
    }
    /// <summary>T-0825i: Legt das Spiel unter eigenem Namen in den Ordner des laufenden Servers. Ersetzt nie eine Datei; dasselbe Spiel landet nicht doppelt dort.</summary>
    public string PgServer(ProgramDocument d)
    {
        EwErwachsen(); var s = PgSpiel(d); if (!s.Bestenliste) throw new InvalidOperationException("Schalte zuerst im Menü „Spiel“ die Bestenliste ein.");
        var offen = ProgramDocs(SpielserverKey); var g = offen.Where(x => GsServer(x) is not null).OrderByDescending(x => x == ProgramActive(SpielserverKey)).FirstOrDefault() ?? throw new InvalidOperationException("Starte zuerst im Studio „Spiele-Server & Bestenlisten“ den Server.");
        GsDarf(g); var b = GsLies(g); var laeuft = GsServer(g)!; var listen = laeuft.Buch.Einstellungen.Listen; var l = listen.FirstOrDefault(x => x.Id == b.Aktiv && x.Hoeher) ?? listen.FirstOrDefault(x => x.Hoeher) ?? throw new InvalidOperationException("Der Server braucht eine Bestenliste, bei der mehr Punkte besser sind.");
        var name = SpielserverPlan.SeitenName(s.Name); var www = Path.Combine(WorkFolder("Spiele-Server"), _gsLauf[g.Id].Kennung, "www"); Directory.CreateDirectory(www); var inhalt = new System.Text.UTF8Encoding(false).GetBytes(PixelExport.Html(s, l.Id)); string datei;
        for (var i = 1; ; i++)
        {
            datei = i == 1 ? name + ".html" : $"{name} {i}.html"; var f = Path.Combine(www, datei);
            if (File.Exists(f)) { if (new FileInfo(f).Length == inhalt.Length && File.ReadAllBytes(f).AsSpan().SequenceEqual(inhalt)) break; if (i == 999) throw new IOException("Im Ordner des Servers liegen schon zu viele Spiele mit diesem Namen."); continue; }
            if (Directory.Exists(f)) continue; var teil = Path.Combine(www, "." + Guid.NewGuid().ToString("N") + ".teil"); try { File.WriteAllBytes(teil, inhalt); File.Move(teil, f, false); break; } finally { File.Delete(teil); }
        }
        var adresse = $"http://127.0.0.1:{laeuft.Port}/{Uri.EscapeDataString(datei)}"; if (!_opt.Isolated) Launch(adresse); var hoch = s.Regeln.SelectMany(r => r.Dann).Where(t => t.Was == "punkte").Select(t => t.N).DefaultIfEmpty(0).Max(); var eng = l.Max < hoch * 10L || l.JeSekunde > 0 && l.JeSekunde < hoch;
        _progMsg[PixelKey] = $"„{datei}“ liegt auf dem Server und öffnet sich im Browser. Bestenliste: {l.Name}." + (eng ? $" Sie lässt höchstens {l.Max.ToString("N0", GsDe)} Punkte{(l.JeSekunde > 0 ? $" und {l.JeSekunde.ToString("N0", GsDe)} je Sekunde" : "")} zu. Für dieses Spiel ist das knapp, leg dort besser eine neue Bestenliste an." : ""); return adresse;
    }

    Control PgProperties(ProgramDocument d)
    {
        var s = PgSpiel(d); var l = PgLevel(d, s); var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(H("Spiel", Schrift.Zwischentitel)); sp.Children.Add(PgF("pg-e-name", "Name", s.Name, w => PgAendern(d, "Spiel umbenannt", x => x.Name = PgText(w, 60)), 220));
        sp.Children.Add(PgWahl("pg-e-ansicht", "Ansicht", PixelSpiel.Ansichten, s.Ansicht, w => PgAendern(d, "Ansicht geändert", x => x.Ansicht = w), 220));
        sp.Children.Add(PgHaken("pg-e-bestenliste", "Bestenliste vom Spiele-Server", s.Bestenliste, _ => PgBestenliste(d)));
        if (s.Bestenliste) { sp.Children.Add(P("Gilt für die HTML-Datei. Das Spiel meldet dann Name und Punkte an den Server.", Muted)); sp.Children.Add(new WrapPanel { Children = { PgKnopf("pg-e-server", "Auf den Server legen", () => PgServer(d)) } }); }
        sp.Children.Add(H("Level " + (PgS(d).Level + 1), Schrift.Zwischentitel)); sp.Children.Add(PgF("pg-l-name", "Name", l.Name, w => PgLevelFeld(d, "name", w), 220));
        sp.Children.Add(new WrapPanel { Children = { PgF("pg-l-w", "Breite (Felder)", $"{l.W}", w => PgLevelFeld(d, "breite", w), 100), PgF("pg-l-h", "Höhe (Felder)", $"{l.H}", w => PgLevelFeld(d, "hoehe", w), 100) } });
        sp.Children.Add(GeldBeschriftet("Hintergrundfarbe", new PixelPalette(s.Farben, l.Himmel[0]) { Name = "pg-l-himmel", HorizontalAlignment = HorizontalAlignment.Left, Gewaehlt = c => ProgramRun(PixelKey, () => PgLevelFeld(d, "himmel", c.ToString())) }));
        if (PgS(d).Level > 0) sp.Children.Add(new WrapPanel { Children = { PgKnopf("pg-l-frueher", "Level früher", () => PgLevelFeld(d, "frueher", "")) } });
        foreach (var h in s.Hinweise().Take(5)) sp.Children.Add(P(h, K4Warn)); return sp;
    }
}
