using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Trendo.Core;
using Trendo.Core.Bibliothek;
using Trendo.Core.DreiD;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0824b (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Materialien &amp; Texturen“ (STUDIO-MATERIAL-01) als Programm der Hülle. Vier Ansichten: Schichten, Foto, Karten, Fotoreal.
/// Kern: <see cref="MaterialKern"/>, <see cref="MaterialRechner"/>, <see cref="MaterialFoto"/>, <see cref="MaterialAusgabe"/>. Vorbilder nur nach Arbeitsweise: Substance Designer, Material Maker, Materialize.
/// Abgrenzung: Die 3D-Bibliothek sucht fremde Materialien, hier entstehen eigene.</summary>
public partial class MainWindow
{
    public const string MatKey = "material-programm", MatStudio = "STUDIO-MATERIAL-01";
    public static readonly string[] MtModes = ["Schichten", "Foto", "Karten", "Fotoreal"];
    static readonly string[] MtEcken = ["Links oben", "Rechts oben", "Rechts unten", "Links unten"], MtVerband = ["Kreuzfuge", "Halber Versatz", "Drittelversatz"];
    static readonly (string Id, string Name)[] MtFormen = [("wand", "Wand im Freien"), ("boden", "Boden im Zimmer"), ("kugel", "Kugel"), ("platte", "Musterplatte"), ("modell", "Eigenes Modell")];
    readonly Dictionary<string, int> _mtMode = [], _mtEcke = [];
    readonly Dictionary<string, string> _mtSel = [], _mtFoto = [];
    string _mtNeu = "schmutz", _mtForm = "wand"; bool _mtFein;
    (string Schluessel, MatKarten K, List<MatPruefung> P)? _mtKarten; (string Schluessel, Bitmap B, Bitmap Flach)? _mtBild; (string Name, RgbBild B)? _mtFotoBild; (string Name, Mesh M)? _mtModell;

    private void InitMaterialien() => RegisterProgram(FachTabs, MtSpec(), "material", "materialien", "textur", "texturen", "pbr", "normal map", "ziegel", "holzstruktur", "putz", "stoff", "metall", "rost", "kachel", "nahtlos", "substance");

    public static MatProjekt MtProjekt(ProgramDocument d) => MaterialKern.Lesen(d.Data);
    public int MtModeOf(ProgramDocument d) => _mtMode.GetValueOrDefault(d.Id);
    public void MtSetMode(ProgramDocument d, int m) => _mtMode[d.Id] = Math.Clamp(m, 0, MtModes.Length - 1);
    public string? MtFotoDatei(ProgramDocument d) => _mtFoto.GetValueOrDefault(d.Id);
    MatEbene? MtEbene(ProgramDocument d, MatProjekt p) => p.Ebenen.FirstOrDefault(e => e.Id == _mtSel.GetValueOrDefault(d.Id)) ?? p.Ebenen.FirstOrDefault();
    void MtAendern(ProgramDocument d, string label, Action<MatProjekt> f) { var p = MtProjekt(d); f(p); if (MaterialKern.Problem(p) is { } g) throw new ArgumentException(g); GeldSetzen(d, label, MaterialKern.Json(p)); }
    static double MtZahl(string s, string was) => double.TryParse((s ?? "").Replace("mm", "").Replace("cm", "").Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var v) ? v : throw new ArgumentException($"{was}: bitte eine Zahl eintragen.");
    static string MtText(double v) => v.ToString("0.###", CultureInfo.GetCultureInfo("de-DE"));

    // ---------------- Rechnen: Anzeige, Prüfung und Export gehen denselben Weg ----------------

    MatKarten MtRechnen(MatProjekt p, int px, CancellationToken ct = default)
    {
        switch (p.Quelle)
        {
            case "foto":
                if (!p.Bilder.TryGetValue("foto", out var n)) throw new InvalidOperationException("Lade zuerst ein Foto."); var c = _mtFotoBild; if (c?.Name != n) _mtFotoBild = c = (n, DdFoto(File.ReadAllBytes(DdDatei(n)))); return MaterialFoto.Rechnen(c.Value.B, p, px, ct);
            case "karten": return MaterialAusgabe.AusKarten(p.Bilder.Where(b => b.Key != "foto").ToDictionary(b => b.Key, b => DdFoto(File.ReadAllBytes(DdDatei(b.Value)), 4096)), p, px);
            default: if (p.Ebenen.All(e => !e.An)) throw new InvalidOperationException("Füg zuerst eine Schicht hinzu."); return MaterialRechner.Rechnen(p, px, ct);
        }
    }
    static string MtSchluessel(MatProjekt p) { var j = MaterialKern.Json(p); foreach (var k in new[] { "name", "herkunft", "vorschau", "px", "modell", "modellCm" }) j.Remove(k); return j.ToJsonString(); }

    /// <summary>Karten für Anzeige und Prüfung mit 1024 Bildpunkten, nur neu gerechnet nach einer Änderung. null = noch nichts da, Text sagt warum.</summary>
    public (MatKarten? K, List<MatPruefung> P, string? Grund) MtKarten(MatProjekt p)
    {
        var s = MtSchluessel(p); if (_mtKarten is { } c && c.Schluessel == s) return (c.K, c.P, null);
        try { var k = MtRechnen(p, 1024); var t = MaterialRechner.Pruefen(k); _mtKarten = (s, k, t); return (k, t, null); }
        catch (Exception e) when (e is InvalidOperationException or InvalidDataException or IOException or ArgumentException) { return (null, [], e.Message); }
    }
    Mesh? MtNetz(MatProjekt p)
    {
        if (p.Modell.Length == 0) return null; if (_mtModell is { } m && m.Name == p.Modell) return m.M;
        var n = Mesh3D.ReadMeshFile(DdDatei(p.Modell)); _mtModell = (p.Modell, n); return n;
    }
    MatKarten MtFertig(ProgramDocument d, CancellationToken ct = default) { var p = MtProjekt(d); return MtRechnen(p, p.Px, ct); }

    // ---------------- Befehle ----------------

    public void MtNeu(ProgramDocument d, string? art = null)
    {
        var a = art ?? _mtNeu; var name = "";
        MtAendern(d, "Schicht hinzugefügt", p => { if (p.Ebenen.Count == 0 && !MaterialKern.IstGrund(a)) a = "ziegel"; var e = MaterialKern.Anfuegen(p, a); if (MaterialKern.IstGrund(a)) p.Quelle = "ebenen"; _mtSel[d.Id] = e.Id; name = e.Name; });
        _mtMode[d.Id] = 0; _progMsg[MatKey] = $"„{name}“ hinzugefügt.";
    }
    public void MtEbeneTun(ProgramDocument d, string was) => MtAendern(d, was switch { "weg" => "Schicht gelöscht", "kopie" => "Schicht kopiert", _ => "Schicht verschoben" }, p =>
    {
        var e = MtEbene(d, p) ?? throw new InvalidOperationException("Es gibt noch keine Schicht."); var i = p.Ebenen.IndexOf(e);
        switch (was)
        {
            case "weg": p.Ebenen.RemoveAt(i); break;
            case "kopie": var k = MaterialKern.Anfuegen(p, e.Art); p.Ebenen.Remove(k); var q = MtProjekt(d).Ebenen[i]; q.Id = k.Id; p.Ebenen.Insert(i + 1, q); _mtSel[d.Id] = q.Id; break;
            case "hoch": if (i + 1 < p.Ebenen.Count) (p.Ebenen[i], p.Ebenen[i + 1]) = (p.Ebenen[i + 1], p.Ebenen[i]); break;
            default: if (i > 0) (p.Ebenen[i], p.Ebenen[i - 1]) = (p.Ebenen[i - 1], p.Ebenen[i]); break;
        }
    });
    public void MtFeld(ProgramDocument d, string feld, string wert) => MtAendern(d, "Schicht geändert", p =>
    {
        var e = MtEbene(d, p) ?? throw new InvalidOperationException("Wähl zuerst eine Schicht.");
        switch (feld)
        {
            case "name": e.Name = HbText(wert, 60); break; case "an": e.An = wert == "1"; break; case "farbe": e.Farbe = wert.Trim(); break; case "farbe2": e.Farbe2 = wert.Trim(); break;
            case "g": e.Groesse = MtZahl(wert, "Größe"); break; case "h": e.Groesse2 = MtZahl(wert, "Zweites Maß"); break; case "f": e.Fuge = MtZahl(wert, "Fuge"); break; case "t": e.Tiefe = MtZahl(wert, "Relief"); break;
            case "r": e.Rauheit = MtZahl(wert, "Rauheit"); break; case "s": e.Streuung = MtZahl(wert, "Unterschiede"); break; case "m": e.Menge = MtZahl(wert, "Menge"); break; case "v": e.Verband = int.Parse(wert, CultureInfo.InvariantCulture); break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void MtEinstellung(ProgramDocument d, string feld, string wert) => MtAendern(d, "Material geändert", p =>
    {
        switch (feld)
        {
            case "name": p.Name = HbText(wert, 60); break; case "cm": p.Cm = MtZahl(wert, "Kachel"); break; case "px": p.Px = int.Parse(wert, CultureInfo.InvariantCulture); break; case "herkunft": p.Herkunft = HbText(wert, 500); break; case "saat": p.Saat = (p.Saat + 1) % 1_000_000; break;
            case "vorschau": p.Vorschau = wert; break; case "modellcm": p.ModellCm = MtZahl(wert, "Modellgröße"); break; case "relief": p.ReliefMm = MtZahl(wert, "Relief"); break; case "quelle": p.Quelle = wert; break;
            case "f-licht": p.Foto.Licht = MtZahl(wert, "Lichtausgleich"); break; case "f-relief": p.Foto.Relief = MtZahl(wert, "Relief"); break; case "f-rau": p.Foto.Rauheit = MtZahl(wert, "Rauheit"); break; case "f-hell": p.Foto.Hell = wert == "1"; break; case "f-metall": p.Foto.Metall = wert == "1"; break;
            default: throw new ArgumentException("Unbekanntes Feld.");
        }
    });
    public void MtEckeSetzen(ProgramDocument d, int i, double x, double y)
    {
        MtAendern(d, "Ecke gesetzt", p => { p.Foto.Ecken[i] = new() { X = Math.Round(Math.Clamp(x, 0, 1), 4), Y = Math.Round(Math.Clamp(y, 0, 1), 4) }; MaterialFoto.Homographie([.. p.Foto.Ecken.Select(e => (e.X * 1000, e.Y * 1000))]); });
        _mtEcke[d.Id] = (i + 1) % 4;
    }

    static readonly string[] MtBildEnd = [".png", ".jpg", ".jpeg", ".webp", ".bmp"], MtModellEnd = [".glb", ".obj", ".stl"];
    public void MtFotoLaden(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(MatKey, "Foto einlesen")) return; var b = GtBytesDatei(datei, MtBildEnd, 80_000_000); var bild = DdFoto(b); var n = DdAblegen(b, Path.GetExtension(datei)); _mtFotoBild = (n, bild);
        MtAendern(d, "Foto eingelesen", p => { p.Bilder["foto"] = n; p.Quelle = "foto"; p.Foto.Ecken = new MatFoto().Ecken; }); _mtMode[d.Id] = 1; _mtEcke[d.Id] = 0; _progMsg[MatKey] = "Foto eingelesen. Deine Schichten bleiben erhalten. Klick jetzt die vier Ecken einer ebenen Fläche an.";
    }
    /// <summary>Kartensatz einlesen. Vorhandene Schichten und das Foto bleiben im Dokument.</summary>
    public void MtKartenLaden(ProgramDocument d, IReadOnlyList<string> dateien)
    {
        if (NurPersonSperre(MatKey, "Karten einlesen")) return; if (dateien.Count > 24) throw new InvalidOperationException("Bitte höchstens 24 Bilder auf einmal."); var neu = new Dictionary<string, string>(); var offen = new List<string>(); var bilder = new Dictionary<string, RgbBild>();
        foreach (var f in dateien) { if (MaterialAusgabe.Rolle(f) is not { } r || neu.ContainsKey(r)) { offen.Add(Path.GetFileName(f)); continue; } var b = GtBytesDatei(f, MtBildEnd, 200_000_000); bilder[r] = DdFoto(b, 4096); /* größer wird keine Karte gerechnet */ neu[r] = DdAblegen(b, Path.GetExtension(f)); }
        var probe = MtProjekt(d); MaterialAusgabe.AusKarten(bilder, probe, 64); // prüft Farbe und Seitenverhältnis, bevor sich etwas ändert
        MtAendern(d, "Karten eingelesen", p => { var foto = p.Bilder.GetValueOrDefault("foto"); p.Bilder = neu; if (foto is not null) p.Bilder["foto"] = foto; p.Quelle = "karten"; }); _mtMode[d.Id] = 2;
        _progMsg[MatKey] = $"{(neu.Count == 1 ? "1 Karte" : neu.Count + " Karten")} eingelesen." + (offen.Count > 0 ? $" Nicht zugeordnet: {string.Join(", ", offen.Take(3))}." : "") + " Trag rechts Herkunft und Lizenz ein.";
    }
    public void MtModellLaden(ProgramDocument d, string datei)
    {
        if (NurPersonSperre(MatKey, "Modell einlesen")) return; var b = GtBytesDatei(datei, MtModellEnd, 200_000_000); var n = DdAblegen(b, Path.GetExtension(datei)); var m = Mesh3D.ReadMeshFile(DdDatei(n)); if (m.Triangles == 0) throw new InvalidDataException("Im Modell ist keine Fläche."); _mtModell = (n, m);
        MtAendern(d, "Modell eingelesen", p => { p.Modell = n; p.Vorschau = "modell"; }); _progMsg[MatKey] = "Modell eingelesen. Es dient nur zur Vorschau und kommt in keinen Export.";
    }
    async Task MtWaehlen(ProgramDocument d, string was)
    {
        if (NurPersonSperre(MatKey, was switch { "foto" => "Foto einlesen", "modell" => "Modell einlesen", _ => "Karten einlesen" })) return; string[] M(string[] e) => [.. e.Select(x => "*" + x)];
        if (was == "karten") { if (await PickFolderPath("Ordner mit den Karten") is { } o && Trendo.Core.Business.SichererPfad.LokalerOrdner(o) is { } ok) ProgramRun(MatKey, () => MtKartenLaden(d, [.. Directory.EnumerateFiles(ok).Where(f => MtBildEnd.Contains(Path.GetExtension(f).ToLowerInvariant())).Take(25)])); return; }
        if (await PickMediaFile("mt-" + was, was == "foto" ? "Foto einer ebenen Fläche" : "3D-Modell", M(was == "foto" ? MtBildEnd : MtModellEnd)) is { } f) ProgramRun(MatKey, () => { if (was == "foto") MtFotoLaden(d, f); else MtModellLaden(d, f); });
    }

    JsonObject MtSzene(ProgramDocument d, string ordner, CancellationToken ct)
    {
        var p = MtProjekt(d); var k = MtRechnen(p, Math.Max(2048, p.Px), ct); void W(string n, byte[] b) { ct.ThrowIfCancellationRequested(); File.WriteAllBytes(Path.Combine(ordner, n + ".png"), b); }
        W("farbe", PngSchreiber.Bytes8(k.N, k.N, 3, k.Farbe)); W("normal", PngSchreiber.Bytes8(k.N, k.N, 3, k.Normal)); W("rauheit", PngSchreiber.Bytes8(k.N, k.N, 1, k.Rauheit)); W("metall", PngSchreiber.Bytes8(k.N, k.N, 1, k.Metall)); W("hoehe", PngSchreiber.Grau16(k.N, k.N, k.Hoehe));
        return new JsonObject { ["karten"] = new JsonObject([.. new[] { "farbe", "normal", "rauheit", "metall", "hoehe" }.Select(n => KeyValuePair.Create(n, (JsonNode?)Path.Combine(ordner, n + ".png")))]), ["name"] = MaterialAusgabe.Name(p), ["cm"] = p.Cm, ["relief"] = k.ReliefMm, ["stoff"] = p.Quelle == "ebenen" && p.Ebenen.Any(e => e.An && e.Art == "stoff") };
    }

    /// <summary>Fotoreales Bild mit Blender (Cycles): Vorschau 1000 × 625, fertig 1920 × 1200.</summary>
    public Task MtFotoreal(ProgramDocument d)
    {
        _mtMode[d.Id] = 3; var p = MtProjekt(d); if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); if (_mtForm == "modell" && p.Modell.Length == 0) throw new InvalidOperationException("Lade zuerst ein eigenes Modell.");
        var (form, fein, o) = (_mtForm, _mtFein, DdZwischen()); var ziel = Path.Combine(_core.DataRoot, "cache", "foto", $"material-{DateTime.Now:yyyyMMdd-HHmmss-fff}.png"); Directory.CreateDirectory(Path.GetDirectoryName(ziel)!);
        return DdRechnen(MatKey, "Blender rechnet das Bild …", ct => { var s = MtSzene(d, o, ct); s["form"] = form; s["w"] = fein ? 1920 : 1000; s["h"] = fein ? 1200 : 625; s["samples"] = fein ? 512 : 96; s["out"] = ziel; if (form == "modell") { s["modell"] = DdDatei(p.Modell); s["modellCm"] = p.ModellCm; } return (s, ["trendo_material.py"]); },
            () => { if (!File.Exists(ziel)) throw new InvalidDataException("Blender hat kein Bild geschrieben."); _mtFoto[d.Id] = ziel; return "Das Bild ist fertig. Speichern: Export „Fotoreales Bild“."; }, () => Directory.Delete(o, true));
    }
    string MtFotoExport(ProgramDocument d, string f) => _mtFoto.TryGetValue(d.Id, out var q) && File.Exists(q) ? RzAtomic(f, t => File.Copy(q, t, true)) : throw new InvalidOperationException("Rechne zuerst unter „Fotoreal“ ein Bild.");

    async Task<string> MtBlendExport(ProgramDocument d, string f)
    {
        if (!DdBlenderDa) throw new InvalidOperationException(DdOhneBlender); if (DdBlenderErsatz is null && _opt.Isolated) throw new InvalidOperationException("Im abgeschotteten Testmodus startet Trendo kein Blender."); var o = DdZwischen(); var neu = Path.Combine(o, "material.blend");
        try
        {
            var s = await Task.Run(() => MtSzene(d, o, default)); s["form"] = "kugel"; s["blend"] = neu;
            if (DdBlenderErsatz is { } e) await e(s, new Progress<double>(), default); else await BlenderLauf.Starten(ModelConverter.FindBlender()!, s, [DdSkript("trendo_material.py")]);
            var b = await File.ReadAllBytesAsync(neu); DdPfadeWeg(b, o, "material.blend"); return RzAtomic(f, t => File.WriteAllBytes(t, b));
        }
        finally { try { Directory.Delete(o, true); } catch (IOException) { /* eigener Zwischenordner */ } }
    }
    ProgramExport MtExport(string id, string label, string ext, Func<MatProjekt, MatKarten, byte[]> f) => new(id, label, ext, (d, z) => { var b = f(MtProjekt(d), MtFertig(d)); return RzAtomic(z, t => File.WriteAllBytes(t, b)); })
    { WriteAsync = async (d, z) => { var p = MtProjekt(d); var b = await Task.Run(() => f(p, MtRechnen(p, p.Px))); return RzAtomic(z, t => File.WriteAllBytes(t, b)); } };

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction MtKi => new(new AssistAction("schicht.anlegen", "Eine Schicht zum Material hinzufügen: art und Farbe", ["schicht", "material", "textur", "ziegel", "holz", "putz", "beton", "stoff", "metall", "rost", "schmutz", "flecken", "abrieb", "fliesen", "anlegen"],
        [new AssistParam("art", "Schicht", AssistKind.Choice, [.. MaterialKern.Arten.Select(a => a.Id)]), new AssistParam("farbe", "Farbe als #RRGGBB, ohne Angabe die übliche Farbe", Required: false)]),
        (d, a) =>
        {
            var art = (a.GetValueOrDefault("art") ?? "").Trim().ToLowerInvariant() switch { "fliesen" => "ziegel", "beton" => "putz", var s => s }; var f = a.GetValueOrDefault("farbe")?.Trim(); var n = "";
            MtAendern(d, "Schicht hinzugefügt (KI)", p => n = MaterialKern.Art(MaterialKern.Anfuegen(p, art, string.IsNullOrEmpty(f) ? null : f).Art).Name); _progMsg[MatKey] = $"KI: „{n}“ hinzugefügt.";
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommt die Schicht oben dazu. Vorhandene Schichten bleiben. Ein Rückgängig-Schritt nimmt sie zurück." };

    /// <summary>Die KI darf genau hinten anfügen, sonst nichts.</summary>
    public static string? MtKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = MaterialKern.Lesen(vorher); var b = MaterialKern.Lesen(nachher); b.Ebenen = [.. b.Ebenen.Take(a.Ebenen.Count)];
        return MaterialKern.Json(a).ToJsonString() == MaterialKern.Json(b).ToJsonString() ? null : "Die KI darf nur eine Schicht hinzufügen. Alles andere änderst du selbst.";
    }
    /// <summary>Die KI sieht Maße und Schichten mit ihren eingebauten Namen. Eigene Namen, Kennungen, Herkunft und Dateien bleiben weg.</summary>
    public static JsonObject MtKiView(JsonObject d)
    {
        MatProjekt p; try { p = MaterialKern.Lesen(d); } catch (InvalidDataException) { return []; }
        return new() { ["cm"] = p.Cm, ["quelle"] = p.Quelle, ["ebenen"] = new JsonArray([.. p.Ebenen.Select((e, i) => (JsonNode)new JsonObject { ["nr"] = i + 1, ["art"] = e.Art, ["name"] = MaterialKern.Art(e.Art).Name, ["farbe"] = e.Farbe, ["an"] = e.An })]) };
    }

    ProgramSpec MtSpec() => new(MatKey, MatStudio, "Materialien & Texturen")
    {
        Sentence = "Eigene Materialien aus Schichten oder einem Foto bauen, nahtlos kacheln, prüfen und für Blender, Unreal und Godot ausgeben.", Folder = "Materialien", FillHeight = true,
        Templates = [new("leer", "Leeres Material", "Schichten, Foto oder Karten", () => MaterialKern.Json(MaterialKern.Vorlage("leer"))), .. MaterialKern.Vorlagen.Select(v => new ProgramTemplate(v.Id, v.Name, v.Satz, () => MaterialKern.Json(MaterialKern.Vorlage(v.Id))))],
        GroupLevels = new() { ["Schicht"] = 0, ["Einlesen"] = 0, ["Fotoreal"] = 0, ["Ansicht"] = 0 },
        Ribbon =
        [
            ("Schicht", [
                new ProgramCmd("mt-neu", "Schicht hinzufügen", d => MtNeu(d), Primary: true, Tip: "Fügt die links gewählte Schicht oben an") { NoKi = true },
                new ProgramCmd("mt-kopie", "Schicht kopieren", d => MtEbeneTun(d, "kopie"), Level: 1) { NoKi = true },
                new ProgramCmd("mt-hoch", "Schicht nach oben", d => MtEbeneTun(d, "hoch"), Level: 1) { NoKi = true },
                new ProgramCmd("mt-runter", "Schicht nach unten", d => MtEbeneTun(d, "runter"), Level: 1) { NoKi = true },
                new ProgramCmd("mt-weg", "Schicht löschen", d => MtEbeneTun(d, "weg"), Level: 1) { NoKi = true },
                new ProgramCmd("mt-variante", "Andere Variante", d => MtEinstellung(d, "saat", ""), Tip: "Gleiches Material, andere Zufallsverteilung", Level: 1) { NoKi = true }]),
            ("Einlesen", [
                new ProgramCmd("mt-foto", "Foto einlesen …", d => _ = MtWaehlen(d, "foto"), Tip: "Material aus einem eigenen Foto") { NurPerson = true },
                new ProgramCmd("mt-karten", "Karten einlesen …", d => _ = MtWaehlen(d, "karten"), Tip: "Ordner mit Farbe, Normalen, Rauheit", Level: 1) { NurPerson = true },
                new ProgramCmd("mt-modell", "Modell einlesen …", d => _ = MtWaehlen(d, "modell"), Tip: "GLB, OBJ oder STL für die Vorschau", Level: 1) { NurPerson = true }]),
            ("Fotoreal", [
                new ProgramCmd("mt-rechnen", "Fotoreal rechnen", d => _ = MtFotoreal(d), Tip: "Bild mit Blender (F5)") { NoKi = true },
                new ProgramCmd("mt-stopp", "Berechnung abbrechen", _ => DdAbbrechen(MatKey), Level: 1) { NoKi = true }]),
            ("Ansicht", [.. MtModes.Select((n, i) => new ProgramCmd("mt-v-" + i, n, d => MtSetMode(d, i)) { NoKi = true })]),
        ],
        MainStep = d => { var p = MtProjekt(d); return p.Quelle == "ebenen" && p.Ebenen.Count == 0 ? "mt-neu" : MtModeOf(d) == 3 ? "mt-rechnen" : "mt-v-3"; },
        PrimaryExport = "png", SimpleExports = 2, SimplePrefer = ["mt-neu", "mt-foto", "mt-rechnen", "mt-v-2"],
        Exports =
        [
            MtExport("png", "Alle Karten (PNG im ZIP)", ".zip", MaterialAusgabe.PngSatz), MtExport("glb", "GLB mit Material", ".glb", MaterialAusgabe.Glb), MtExport("unreal", "Für Unreal (ORM, DirectX)", ".zip", MaterialAusgabe.Unreal), MtExport("godot", "Für Godot 4", ".zip", MaterialAusgabe.Godot),
            new("blend", "Für Blender (.blend)", ".blend", (d, f) => Task.Run(() => MtBlendExport(d, f)).GetAwaiter().GetResult()) { WriteAsync = MtBlendExport }, new("bild", "Fotoreales Bild (PNG)", ".png", MtFotoExport),
        ],
        KiActions = [MtKi], KiCheck = MtKiCheck, KiView = MtKiView, KiNurSicht = true, KiLocked = ["name", "cm", "saat", "px", "quelle", "ebenen", "foto", "bilder", "reliefMm", "herkunft", "vorschau", "modell", "modellCm"],
        KiHint = "Mit „schicht.anlegen“ fügst du GENAU EINE Schicht hinzu. art ist eine von: " + string.Join(", ", MaterialKern.Arten.Select(a => $"{a.Id} ({a.Name})")) + ". farbe ist optional und immer #RRGGBB. Das ist der einzige Schritt: kein „dokument.setzen“ davor oder danach, alle übrigen Werte setzt Trendo selbst. Vorhandenes änderst du nicht.",
        Menus = d => [new("Fotoreal", [new("mt-key-f5", "Fotoreal rechnen", () => ProgramRun(MatKey, () => _ = MtFotoreal(d)), "F5")])],
        FirstStep = new("Ziegelschicht anlegen", "Beginne mit Ziegeln, ändere sie oder wähl links eine andere Grundschicht. Ein Foto geht auch.", d => MtNeu(d, MaterialKern.IstGrund(_mtNeu) ? null : "ziegel"), d => { var p = MtProjekt(d); return p.Quelle == "ebenen" && p.Ebenen.Count == 0; }) { Befehl = "mt-neu" }, FirstStepStreifen = true,
        Workspace = MtWorkspace, DataCheck = d => MtProjekt(d), Properties = MtProperties,
        Status = d => { var p = MtProjekt(d); var (k, t, g) = MtKarten(p); return k is null ? g ?? "" : $"{MtText(p.Cm)} × {MtText(p.Cm)} cm · {p.Px} px · " + (t.Any(x => x.Gut == false) ? "Prüfung: " + t.First(x => x.Gut == false).Was : "Prüfung bestanden"); },
        Help = "Eine Kachel ist quadratisch und so groß wie rechts eingestellt. Muster werden auf ganze Zahlen gerundet, damit alle Kanten passen. Schichten liegen von unten nach oben; Schmutz sammelt sich in Vertiefungen, Abrieb an Kanten. "
             + "Beim Foto klickst du vier Ecken einer ebenen Fläche an. " + MaterialFoto.Hinweis + " Die eingebaute Vorschau ist eine schnelle Näherung. Fotoreal rechnet Blender. Normalen gibt es für OpenGL (Blender, Godot) und DirectX (Unreal).",
    };

    // ---------------- Arbeitsfläche ----------------

    Control MtWorkspace(ProgramDocument d)
    {
        var p = MtProjekt(d); var m = MtModeOf(d); var kopf = GtAnsichten(MatKey, "mt", MtModes, m, i => MtSetMode(d, i));
        var grid = GtRahmen("mt-work", MatKey, "mt", kopf, m switch { 1 => MtFotoView(d, p), 2 => MtKartenView(d, p), 3 => MtRealView(d, p), _ => MtSchichtView(d, p) });
        BueroFileDrop(grid, MatKey, BueroExt([.. MtBildEnd, .. MtModellEnd]), "ein Foto, einen Kartensatz oder ein Modell", (doc, f) => ProgramRun(MatKey, () => { if (MtModellEnd.Contains(Path.GetExtension(f[0]).ToLowerInvariant())) MtModellLaden(doc, f[0]); else if (f.Count > 1) MtKartenLaden(doc, f); else MtFotoLaden(doc, f[0]); }));
        return grid;
    }
    Control MtF(string n, string l, string w, Action<string> c, double b = 100) => GeldBeschriftet(l, GeldFeld(MatKey, n, w, l, c, b));
    Control MtHaken(string n, string l, bool an, Action<bool> s) { var c = new CheckBox { Name = n, Content = l, IsChecked = an, Margin = new Thickness(0, 0, Raster.A12, 0) }; AutomationProperties.SetName(c, l); c.IsCheckedChanged += (_, _) => ProgramRun(MatKey, () => s(c.IsChecked == true)); return c; }

    /// <summary>Regler 0 … 1: ändert das Dokument erst beim Loslassen oder nach einer Taste, also ein Rückgängig-Schritt.</summary>
    Control MtRegler(string key, string name, string label, double wert, double min, double max, Action<double> setzen, Func<double, string>? text = null)
    {
        text ??= v => v.ToString("0.00", CultureInfo.GetCultureInfo("de-DE")); var t = new TextBlock { Text = $"{label}: {text(wert)}", Foreground = Text, FontSize = Schrift.Text }; var s = new Slider { Name = name, Minimum = min, Maximum = max, Value = wert, Width = 190, HorizontalAlignment = HorizontalAlignment.Left, SmallChange = (max - min) / 100, LargeChange = (max - min) / 10 }; AutomationProperties.SetName(s, label); var stand = wert;
        void Fertig() { if (Math.Abs(s.Value - stand) < 1e-9) return; stand = s.Value; ProgramRun(key, () => setzen(Math.Round(s.Value, 3))); }
        s.PropertyChanged += (_, e) => { if (e.Property == Slider.ValueProperty) t.Text = $"{label}: {text(s.Value)}"; }; s.AddHandler(PointerReleasedEvent, (_, _) => Fertig(), Avalonia.Interactivity.RoutingStrategies.Tunnel | Avalonia.Interactivity.RoutingStrategies.Bubble, true); s.KeyUp += (_, _) => Fertig(); s.LostFocus += (_, _) => Fertig();
        return new StackPanel { Margin = new Thickness(0, 0, Raster.A12, 0), Children = { t, s } };
    }
    Control MtFarbe(string name, string label, string wert, Action<string> setzen)
    {
        var probe = new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(Raster.EckeKlein), BorderBrush = GeldLinie, BorderThickness = new Thickness(1), Background = new Avalonia.Media.Immutable.ImmutableSolidColorBrush(Color.Parse(wert)), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, Raster.A12, 8) };
        return new StackPanel { Orientation = Orientation.Horizontal, Children = { MtF(name, label, wert, setzen, 92), probe } };
    }

    /// <summary>Große Vorschau mit Auswahl der Form, darunter die Prüfung.</summary>
    Control MtVorschau(ProgramDocument d, MatProjekt p, int hoehe = 400)
    {
        var sp = new StackPanel { Name = "mt-vorschau", Spacing = Raster.A8 }; var (k, pr, grund) = MtKarten(p); if (k is null) { sp.Children.Add(P(grund ?? "", Muted)); return sp; }
        var form = p.Vorschau == "modell" && p.Modell.Length == 0 ? "kugel" : p.Vorschau;
        sp.Children.Add(HbWahl("mt-form", "Vorschau auf", [.. MaterialVorschau.Formen.Select(f => f.Name)], Array.FindIndex(MaterialVorschau.Formen, f => f.Id == p.Vorschau), i => ProgramRun(MatKey, () => { if (MaterialVorschau.Formen[i].Id == "modell" && p.Modell.Length == 0) throw new InvalidOperationException("Lade zuerst über „Einlesen“ ein eigenes Modell."); MtEinstellung(d, "vorschau", MaterialVorschau.Formen[i].Id); }), 170));
        try
        {
            var s = MtSchluessel(p) + form + p.Modell + p.ModellCm; if (_mtBild is not { } c || c.Schluessel != s) { var g = 480; _mtBild = c = (s, DdBitmap(g, g, MaterialVorschau.Bild(k, form, g, form == "modell" ? MtNetz(p) : null, p.ModellCm)), DdBitmap(g, g, MaterialVorschau.Bild(k, form == "kacheln" ? "kugel" : "kacheln", g))); }
            var im = new Image { Name = "mt-bild", Source = c.B, Height = hoehe, Stretch = Stretch.Uniform, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(im, $"Vorschau von „{p.Name}“"); var fl = new Image { Name = "mt-bild-2", Source = c.Flach, Height = hoehe, Stretch = Stretch.Uniform }; AutomationProperties.SetName(fl, form == "kacheln" ? "Dasselbe Material auf der Kugel" : "Neun Kacheln nebeneinander"); Border Rahmen(Image x) => new() { Child = x, CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true, Margin = new Thickness(0, 0, Raster.A12, Raster.A12) }; sp.Children.Add(new WrapPanel { Children = { Rahmen(im), Rahmen(fl) } });
        }
        catch (Exception e) when (e is IOException or InvalidDataException or InvalidOperationException) { sp.Children.Add(P(e.Message, K4Warn)); }
        sp.Children.Add(P("Schnelle Näherung. Fotoreal wird es unter „Fotoreal“.", Muted)); foreach (var q in pr.Where(x => x.Gut != true)) sp.Children.Add(GtZeile("mt-p-" + q.Was, q.Was + ": " + q.Text, q.Gut)); if (pr.All(x => x.Gut == true)) sp.Children.Add(GtZeile("mt-p-ok", "Nahtlos, alle Werte liegen im Bereich echter Stoffe.", true));
        return sp;
    }

    Control MtSchichtView(ProgramDocument d, MatProjekt p)
    {
        var sel = MtEbene(d, p); var left = new StackPanel { Name = "mt-liste", Spacing = 2 };
        left.Children.Add(HbWahl("mt-art", "Neue Schicht", [.. MaterialKern.Arten.Select(a => a.Name)], Array.FindIndex(MaterialKern.Arten, a => a.Id == _mtNeu), i => _mtNeu = MaterialKern.Arten[i].Id, 220)); left.Children.Add(new WrapPanel { Margin = new Thickness(0, 0, 0, Raster.A8), Children = { GeldKnopf("mt-add", "Schicht hinzufügen", () => ProgramRun(MatKey, () => MtNeu(d))) } });
        left.Children.Add(H($"Schichten ({p.Ebenen.Count})", Schrift.Zwischentitel)); if (p.Quelle != "ebenen") { left.Children.Add(P(p.Quelle == "foto" ? "Gerade gilt das Foto." : "Gerade gelten die eingelesenen Karten.", Muted)); left.Children.Add(new WrapPanel { Children = { GeldKnopf("mt-q-ebenen", "Schichten verwenden", () => ProgramRun(MatKey, () => MtEinstellung(d, "quelle", "ebenen"))) } }); }
        for (var i = p.Ebenen.Count - 1; i >= 0; i--)
        {
            var e = p.Ebenen[i]; var id = e.Id; var unter = (e.An ? "" : "Ausgeblendet · ") + MaterialKern.Art(e.Art).Satz; if (i > 0 && MaterialKern.IstGrund(e.Art)) unter += " · verdeckt alles darunter";
            left.Children.Add(GtListenZeile("mt-item-" + i, e.Name, unter, e.Id == sel?.Id, false, $"{e.Name}, {unter}", () => { _mtSel[d.Id] = id; Show(MatKey); }).Also(r => r.ContextMenu = BueroMenu(MatKey, "mt-item-menu-" + i, () => _mtSel[d.Id] = id, ("mt-m-kopie", "Kopieren", () => MtEbeneTun(d, "kopie"), true), ("mt-m-hoch", "Nach oben", () => MtEbeneTun(d, "hoch"), true), ("mt-m-runter", "Nach unten", () => MtEbeneTun(d, "runter"), true), ("mt-m-weg", "Löschen", () => MtEbeneTun(d, "weg"), true))));
        }
        if (sel is not null) left.Children.Add(MtDetail(d, p, sel)); return GtZweiSpalten("mt", left, MtVorschau(d, p, 460), 400);
    }

    Control MtDetail(ProgramDocument d, MatProjekt p, MatEbene e)
    {
        var sp = new StackPanel { Name = "mt-detail", Spacing = 4, Margin = new Thickness(0, Raster.A12, 0, 0) }; void F(string f, string w) => MtFeld(d, f, w); string I(double v) => v.ToString(CultureInfo.InvariantCulture); sp.Children.Add(H(e.Name, Schrift.Zwischentitel)); var masse = new WrapPanel(); var regler = new WrapPanel(); var farben = new WrapPanel();
        foreach (var f in MaterialKern.Art(e.Art).Felder)
        {
            var t = f.Split(':', 2); string L(string sonst) => t.Length > 1 ? t[1] : sonst;
            switch (t[0])
            {
                case "1": farben.Children.Add(MtFarbe("mt-f-farbe", L("Farbe"), e.Farbe, v => F("farbe", v))); break; case "2": farben.Children.Add(MtFarbe("mt-f-farbe2", L("Zweite Farbe"), e.Farbe2, v => F("farbe2", v))); break;
                case "g": masse.Children.Add(MtF("mt-f-g", L("Größe mm"), MtText(e.Groesse), v => F("g", v), 112)); break; case "h": masse.Children.Add(MtF("mt-f-h", L("Höhe mm"), MtText(e.Groesse2), v => F("h", v), 112)); break;
                case "f": masse.Children.Add(MtF("mt-f-f", "Fuge mm", MtText(e.Fuge), v => F("f", v), 80)); break; case "t": masse.Children.Add(MtF("mt-f-t", "Relief mm", MtText(e.Tiefe), v => F("t", v), 80)); break;
                case "m": regler.Children.Add(MtRegler(MatKey, "mt-f-m", "Menge", e.Menge, 0, 1, v => F("m", I(v)))); break; case "r": regler.Children.Add(MtRegler(MatKey, "mt-f-r", "Rauheit", e.Rauheit, .02, 1, v => F("r", I(v)))); break; case "s": regler.Children.Add(MtRegler(MatKey, "mt-f-s", "Unterschiede", e.Streuung, 0, 1, v => F("s", I(v)))); break;
                case "v": masse.Children.Add(HbWahl("mt-f-v", "Verband", MtVerband, e.Verband, i => ProgramRun(MatKey, () => F("v", i.ToString(CultureInfo.InvariantCulture))), 140)); break;
            }
        }
        sp.Children.Add(farben); if (e.Art == "metall") sp.Children.Add(HbWahl("mt-metall", "Echte Metallfarbe", [.. MaterialKern.Metalle.Select(m => m.Name)], Array.FindIndex(MaterialKern.Metalle, m => m.Farbe == e.Farbe), i => ProgramRun(MatKey, () => F("farbe", MaterialKern.Metalle[i].Farbe)), 160));
        sp.Children.Add(masse); if (MaterialKern.RasterText(p, e) is { Length: > 0 } r) sp.Children.Add(new TextBlock { Name = "mt-raster", Text = r, Foreground = Muted, FontSize = Schrift.Hilfe, TextWrapping = TextWrapping.Wrap }); sp.Children.Add(regler); sp.Children.Add(MtHaken("mt-f-an", "Sichtbar", e.An, v => F("an", v ? "1" : "0"))); return sp;
    }

    Control MtFotoView(ProgramDocument d, MatProjekt p)
    {
        var left = new StackPanel { Name = "mt-foto", Spacing = Raster.A8 }; left.Children.Add(new WrapPanel { Children = { GeldKnopf("mt-b-foto", "Foto einlesen …", () => _ = MtWaehlen(d, "foto")) } });
        if (!p.Bilder.TryGetValue("foto", out var n)) { left.Children.Add(P("Fotografier eine ebene Fläche möglichst gerade und ohne harten Schatten. Danach klickst du vier Ecken an.", Muted)); return GtZweiSpalten("mt", left, MtVorschau(d, p), 480); }
        if (p.Quelle != "foto") left.Children.Add(new WrapPanel { Children = { GeldKnopf("mt-q-foto", "Foto verwenden", () => ProgramRun(MatKey, () => MtEinstellung(d, "quelle", "foto"))) } });
        try
        {
            if (_mtFotoBild is not { } c || c.Name != n) _mtFotoBild = c = (n, DdFoto(File.ReadAllBytes(DdDatei(n)))); const double W = 440; var h = W * c.B.H / c.B.B; var ecke = _mtEcke.GetValueOrDefault(d.Id); var cv = new Canvas { Name = "mt-ecken", Width = W, Height = h, Background = new ImageBrush(MtKlein(c.Name, c.B)) { Stretch = Stretch.Fill }, Focusable = true }; AutomationProperties.SetName(cv, $"Foto, nächster Klick setzt: {MtEcken[ecke]}");
            cv.Children.Add(new Avalonia.Controls.Shapes.Polygon { Points = [.. p.Foto.Ecken.Select(e => new Point(e.X * W, e.Y * h))], Stroke = Accent, StrokeThickness = 2, IsHitTestVisible = false }); for (var i = 0; i < 4; i++) { var q = new Border { Width = 22, Height = 22, CornerRadius = new CornerRadius(11), Background = i == ecke ? Accent : HbAbfall, BorderBrush = Accent, BorderThickness = new Thickness(1), IsHitTestVisible = false, Child = new TextBlock { Text = (i + 1).ToString(), FontSize = Schrift.Hilfe, Foreground = i == ecke ? HbDunkel : Text, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }; Canvas.SetLeft(q, Math.Clamp(p.Foto.Ecken[i].X * W - 11, 0, W - 22)); Canvas.SetTop(q, Math.Clamp(p.Foto.Ecken[i].Y * h - 11, 0, h - 22)); cv.Children.Add(q); }
            cv.PointerPressed += (_, e) => { var q = e.GetPosition(cv); ProgramRun(MatKey, () => MtEckeSetzen(d, ecke, q.X / W, q.Y / h)); };
            left.Children.Add(HbWahl("mt-ecke", "Nächste Ecke", MtEcken, ecke, i => { _mtEcke[d.Id] = i; Show(MatKey); }, 160)); left.Children.Add(cv); var ec = p.Foto.Ecken[ecke]; void S(double x, double y) => MtEckeSetzen(d, ecke, x, y);
            left.Children.Add(new WrapPanel { Children = { MtF("mt-ecke-x", "Von links %", MtText(ec.X * 100), v => S(MtZahl(v, "Von links") / 100, ec.Y), 90), MtF("mt-ecke-y", "Von oben %", MtText(ec.Y * 100), v => S(ec.X, MtZahl(v, "Von oben") / 100), 90) } });
        }
        catch (Exception e) when (e is IOException or InvalidDataException) { left.Children.Add(P(e.Message, K4Warn)); }
        string I(double v) => v.ToString(CultureInfo.InvariantCulture); left.Children.Add(new WrapPanel { Children = { MtRegler(MatKey, "mt-f-licht", "Licht ausgleichen", p.Foto.Licht, 0, 1, v => MtEinstellung(d, "f-licht", I(v))), MtRegler(MatKey, "mt-f-rau", "Rauheit", p.Foto.Rauheit, .02, 1, v => MtEinstellung(d, "f-rau", I(v))), MtF("mt-f-relief", "Relief mm", MtText(p.Foto.Relief), v => MtEinstellung(d, "f-relief", v), 90) } });
        left.Children.Add(new WrapPanel { Children = { MtHaken("mt-f-hell", "Hell liegt oben", p.Foto.Hell, v => MtEinstellung(d, "f-hell", v ? "1" : "0")), MtHaken("mt-f-metall", "Blankes Metall", p.Foto.Metall, v => MtEinstellung(d, "f-metall", v ? "1" : "0")) } }); left.Children.Add(P(MaterialFoto.Hinweis, Muted)); return GtZweiSpalten("mt", left, MtVorschau(d, p), 480);
    }
    (string Name, Bitmap B)? _mtKlein;
    Bitmap MtKlein(string n, RgbBild b)
    {
        if (_mtKlein is { } k && k.Name == n) return k.B; var f = Math.Max(1, Math.Max(b.B, b.H) / 1000); int w = b.B / f, h = b.H / f; var px = new byte[w * h * 3]; for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) Array.Copy(b.Px, (y * f * b.B + x * f) * 3, px, (y * w + x) * 3, 3); var m = DdBitmap(w, h, px); _mtKlein = (n, m); return m;
    }

    Control MtKartenView(ProgramDocument d, MatProjekt p)
    {
        var left = new StackPanel { Name = "mt-pruefung", Spacing = 4 }; left.Children.Add(H("Prüfung", Schrift.Zwischentitel)); var right = new StackPanel { Name = "mt-karten", Spacing = Raster.A8 }; var (k, pr, grund) = MtKarten(p);
        foreach (var q in pr) left.Children.Add(GtZeile("mt-k-" + q.Was, q.Was + ": " + q.Text, q.Gut)); foreach (var h in k?.Hinweise ?? []) left.Children.Add(P(h, Muted));
        left.Children.Add(new WrapPanel { Margin = new Thickness(0, Raster.A8, 0, 0), Children = { GeldKnopf("mt-b-karten", "Karten einlesen …", () => _ = MtWaehlen(d, "karten"), "Ordner mit Farbe, Normalen, Rauheit, Metall, Höhe") } }); if (p.Quelle == "karten") left.Children.Add(MtF("mt-relief", "Relief der Höhenkarte mm", MtText(p.ReliefMm), v => MtEinstellung(d, "relief", v), 160)); else if (p.Bilder.ContainsKey("farbe")) left.Children.Add(new WrapPanel { Children = { GeldKnopf("mt-q-karten", "Eingelesene Karten verwenden", () => ProgramRun(MatKey, () => MtEinstellung(d, "quelle", "karten"))) } });
        left.Children.Add(P("Grenzen: Nichtmetalle sRGB 30 bis 240, blankes Metall ab 0,5 linear, Metall ist 0 oder 1.", Muted)); if (k is null) { right.Children.Add(P(grund ?? "", Muted)); return GtZweiSpalten("mt", left, right, 340); }
        var wp = new WrapPanel(); byte[] G(Func<int, byte> f) { var b = new byte[k.N * k.N * 3]; for (var i = 0; i < k.N * k.N; i++) b[i * 3] = b[i * 3 + 1] = b[i * 3 + 2] = f(i); return b; }
        foreach (var (n, b) in new (string, Func<byte[]>)[] { ("Farbe", () => k.Farbe), ("Normalen (OpenGL)", () => k.Normal), ("Rauheit", () => G(i => k.Rauheit[i])), ("Metall", () => G(i => k.Metall[i])), ("Höhe", () => G(i => (byte)(k.Hoehe[i] * 255))), ("Verdeckung", () => G(i => k.Ao[i])) })
        {
            const int g = 256; var q = b(); var kl = new byte[g * g * 3]; var f = k.N / g; for (var y = 0; y < g; y++) for (var x = 0; x < g; x++) for (var c = 0; c < 3; c++) { var s = 0; for (var j = 0; j < f; j++) for (var i = 0; i < f; i++) s += q[((y * f + j) * k.N + x * f + i) * 3 + c]; kl[(y * g + x) * 3 + c] = (byte)(s / (f * f)); }
            var im = new Image { Source = DdBitmap(g, g, kl), Width = 250, Height = 250 }; AutomationProperties.SetName(im, "Karte " + n); wp.Children.Add(new StackPanel { Margin = new Thickness(0, 0, Raster.A12, Raster.A12), Children = { new TextBlock { Text = n, Foreground = Text, FontSize = Schrift.Text }, im } });
        }
        right.Children.Add(wp); return GtZweiSpalten("mt", left, right, 340);
    }

    Control MtRealView(ProgramDocument d, MatProjekt p)
    {
        var left = new StackPanel { Name = "mt-real", Spacing = Raster.A8 }; left.Children.Add(HbWahl("mt-szene", "Ansicht", [.. MtFormen.Select(f => f.Name)], Array.FindIndex(MtFormen, f => f.Id == _mtForm), i => _mtForm = MtFormen[i].Id, 200)); left.Children.Add(HbWahl("mt-fein", "Qualität", ["Vorschau (Sekunden)", "Fertig, 1920 × 1200"], _mtFein ? 1 : 0, i => _mtFein = i == 1, 200));
        if (!DdBlenderDa) left.Children.Add(P(DdOhneBlender, K4Warn)); else if (DdFortschritt(MatKey, "mt") is { } f) left.Children.Add(f); else left.Children.Add(new WrapPanel { Children = { GeldKnopf("mt-b-rechnen", "Fotoreal rechnen", () => ProgramRun(MatKey, () => _ = MtFotoreal(d)), "F5") } });
        left.Children.Add(P("Blender rechnet mit echtem Relief aus der Höhenkarte, Sonne und Himmel oder Studiolicht. Die Belichtung wird gemessen.", Muted)); var right = new StackPanel { Name = "mt-real-bild", Spacing = Raster.A8 };
        if (MtFotoDatei(d) is { } q && BibBitmap(q) is { } b) { var im = new Image { Name = "mt-foto-bild", Source = b, Stretch = Stretch.Uniform, StretchDirection = StretchDirection.DownOnly, HorizontalAlignment = HorizontalAlignment.Left }; AutomationProperties.SetName(im, "Fotoreales Bild des Materials"); right.Children.Add(im); } else right.Children.Add(P("Noch kein Bild gerechnet.", Muted));
        return GtZweiSpalten("mt", left, right, 340);
    }

    Control MtProperties(ProgramDocument d)
    {
        var p = MtProjekt(d); var sp = new StackPanel { Spacing = 6 }; sp.Children.Add(H("Material", Schrift.Zwischentitel)); sp.Children.Add(MtF("mt-e-name", "Name", p.Name, v => MtEinstellung(d, "name", v), 220)); sp.Children.Add(MtF("mt-e-cm", "Kachel in cm", MtText(p.Cm), v => MtEinstellung(d, "cm", v), 110));
        sp.Children.Add(HbWahl("mt-e-px", "Auflösung im Export", [.. MaterialKern.Aufloesungen.Select(a => $"{a} × {a}")], Array.IndexOf(MaterialKern.Aufloesungen, p.Px), i => ProgramRun(MatKey, () => MtEinstellung(d, "px", MaterialKern.Aufloesungen[i].ToString(CultureInfo.InvariantCulture))), 150)); sp.Children.Add(P($"{MtText(p.Px / p.Cm)} Bildpunkte je cm", Muted));
        if (p.Modell.Length > 0) sp.Children.Add(MtF("mt-e-modell", "Modell: größte Kante cm", MtText(p.ModellCm), v => MtEinstellung(d, "modellcm", v), 150)); sp.Children.Add(GeldBeschriftet("Herkunft und Lizenz", GeldFeld(MatKey, "mt-e-herkunft", p.Herkunft, "Herkunft und Lizenz", v => MtEinstellung(d, "herkunft", v), 220, multi: true))); sp.Children.Add(P("Steht in jedem Export.", Muted)); return sp;
    }
}
