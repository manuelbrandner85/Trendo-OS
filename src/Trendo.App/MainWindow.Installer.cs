using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Entwickeln;
using Trendo.Core.Entwickeln.Setup;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Sichern;

namespace Trendo.App;

/// <summary>T-0825a (Etappe 0.9.142 „Entwickeln“): Studio „Installer bauen“ (STUDIO-INSTALLER-01). Vom fertigen Programmordner zum geprüften Setup. Kern: <see cref="Setupbuch"/>, <see cref="SetupBau"/>.
/// Gebaut wird immer aus einer Kopie. Trendo installiert das Setup nie selbst und startet das Programm der Person nicht.</summary>
public partial class MainWindow
{
    public const string InstallerKey = "installer-programm";
    public const string InstallerStudio = "STUDIO-INSTALLER-01";

    private void InitInstaller() => RegisterProgram(FachTabs, IbSpec(), "installer", "setup bauen", "setup.exe", "installationsprogramm", "inno setup", "velopack", "msi", "portable version", "programm weitergeben", "smartscreen");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, (string Fuer, string Ohne, IbInventar? Inv, string Problem)> _ibInv = []; readonly HashSet<string> _ibGleich = []; readonly Dictionary<string, (string Fuer, List<IbBefund> L)> _ibSuche = []; readonly Dictionary<string, (string Fuer, IbFertig F)> _ibBau = [];
    static string IbStempel(IbBuch b) => EwVertrauen.Stand("ib", Setupbuch.Json(b));
    public static IbBuch IbBuchVon(ProgramDocument d) => Setupbuch.Lesen(d.Data);
    static void IbTun(ProgramDocument d, string label, Action<IbBuch> f) { var b = IbBuchVon(d); f(b); if (Setupbuch.Struktur(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, Setupbuch.Json(b)); }
    public void IbZeige(ProgramDocument d, string a) => IbTun(d, "Ansicht", b => b.Ansicht = a);
    const string IbLiest = "Trendo liest den Programmordner …";
    static string IbFuer(IbBuch b) => b.Ordner + "\n" + b.Haupt;
    bool IbOffen(ProgramDocument d, IbBuch b) => b.Ordner.Length > 0 && EwVertraut(d) && !(_ibInv.TryGetValue(d.Id, out var c) && c.Fuer == IbFuer(b));
    /// <summary>Dateiliste des Programmordners. Einmal gelesen, bis sich Ordner oder Hauptprogramm ändern oder „Neu einlesen“ kommt. Bei fremden Projekten liest Trendo den Ordner nicht.
    /// T-0825k B14: Gelesen wird im Hintergrund, mit „Abbrechen“. Bis dahin gibt es hier null.</summary>
    IbInventar? IbInventarVon(ProgramDocument d, IbBuch b)
    {
        if (b.Ordner.Length == 0 || !EwVertraut(d)) return null;
        if (IbOffen(d, b)) { if (!DdLaeuft(InstallerKey) && _ibGleich.Add(d.Id)) UiThread.Post(() => { _ibGleich.Remove(d.Id); if (!_ddZu && !DdLaeuft(InstallerKey) && ProgramActive(InstallerKey) == d && IbOffen(d, IbBuchVon(d))) _ = IbEinlesen(d, null); }); return null; }
        var c = _ibInv[d.Id]; var ohne = string.Join("\n", b.Ohne); if (c.Inv is not null && c.Ohne != ohne) _ibInv[d.Id] = c = c with { Ohne = ohne, Inv = Setupbuch.Auswahl(c.Inv, b.Ohne) }; return c.Inv;
    }
    /// <summary>Liest im Hintergrund und merkt sich das Ergebnis, auch einen Fehler oder Abbruch. Sonst finge die Ansicht sofort wieder an.</summary>
    async Task<IbInventar?> IbLesen(ProgramDocument d, IbBuch b, CancellationToken ct)
    {
        void Merk(IbInventar? i, string p) => _ibInv[d.Id] = (IbFuer(b), string.Join("\n", b.Ohne), i, p);
        try { var i = await Task.Run(() => Setupbuch.Einlesen(b, ct), ct); Merk(i, ""); return i; }
        catch (OperationCanceledException) { Merk(null, "Das Einlesen wurde abgebrochen. Nimm „Ordner neu einlesen“."); throw; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { Merk(null, e.Message); return null; }
    }
    Task IbEinlesen(ProgramDocument d, string? fertig) { var vorher = _progMsg.GetValueOrDefault(InstallerKey) ?? ""; return DdArbeit(d, InstallerKey, IbLiest, async ct => { var b = IbBuchVon(d); var i = await IbLesen(d, b, ct); return i is null && b.Ordner.Length > 0 ? IbBefunde(d, b, out _)[0].Text : fertig ?? (CurrentView.Equals(InstallerKey, StringComparison.OrdinalIgnoreCase) ? vorher : ""); }, offen: true); }
    List<IbBefund> IbBefunde(ProgramDocument d, IbBuch b, out bool gruendlich)
    {
        var inv = IbInventarVon(d, b); if (IbOffen(d, b)) { gruendlich = false; return [new(true, IbLiest, "programm")]; } List<IbBefund> l = inv is null && b.Ordner.Length > 0 && _ibInv.TryGetValue(d.Id, out var c) && c.Problem.Length > 0 ? [new(true, EwOhnePfad(c.Problem, b.Ordner), "programm")] : Setupbuch.Pruefen(b, inv); gruendlich = inv is not null && _ibSuche.TryGetValue(d.Id, out var s) && s.Fuer == inv.Stand; if (gruendlich) l.AddRange(_ibSuche[d.Id].L); return [.. l.OrderByDescending(x => x.Fehler)];
    }
    IbFertig? IbGebaut(ProgramDocument d, IbBuch b) => _ibBau.TryGetValue(d.Id, out var f) && f.Fuer == IbStempel(b) && File.Exists(f.F.Setup) && IbInventarVon(d, b)?.Stand == f.F.Stand ? f.F : null;

    // ---------------- Programm und Dateien ----------------

    /// <summary>Den Ordner wählt nur die Person: Damit entscheidet sie, was Trendo liest und verpackt.</summary>
    public void IbOrdner(ProgramDocument d, string pfad)
    {
        if (NurPersonSperre(InstallerKey, "Programmordner wählen")) return; KindOrdner(pfad, "Installer: Programmordner"); if (SicherPfade.OrdnerProblem(pfad, false, out var voll) is { } g) throw new ArgumentException(g); if (Path.GetPathRoot(voll) == voll || Path.TrimEndingDirectorySeparator(voll).Equals(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Das ist kein Programmordner. Wähl nur den Ordner mit deinem fertigen Programm."); IbOrdnerSetzen(d, voll);
    }
    void IbOrdnerSetzen(ProgramDocument d, string voll) { EwPruefeVertrauen(d); _ = DdArbeit(d, InstallerKey, IbLiest, ct => IbOrdnerLesen(d, voll, ct), offen: true); }
    async Task<string> IbOrdnerLesen(ProgramDocument d, string voll, CancellationToken ct)
    {
        var alt = IbBuchVon(d); var b = IbBuchVon(d); b.Ordner = voll; await Task.Run(() => { if (b.Haupt.Length > 0 && !File.Exists(Path.Combine(voll, b.Haupt))) b.Haupt = ""; Setupbuch.Erkennen(b, ct); }, ct); ct.ThrowIfCancellationRequested();
        static string N(string jetzt, string vorher, string neu) => jetzt == vorher ? neu : jetzt; // inzwischen Getipptes bleibt
        IbTun(d, "Programmordner", x => (x.Ordner, x.Haupt, x.Name, x.Version, x.Herausgeber, x.Kennung, x.Ansicht) = (voll, b.Haupt, N(x.Name, alt.Name, b.Name), N(x.Version, alt.Version, b.Version), N(x.Herausgeber, alt.Herausgeber, b.Herausgeber), N(x.Kennung, alt.Kennung, b.Kennung), "programm"));
        var n = IbBuchVon(d); if (await IbLesen(d, n, ct) is null) return IbBefunde(d, n, out _)[0].Text; return n.Haupt.Length == 0 ? "In diesem Ordner liegt keine EXE. Wähl den Ordner mit dem fertig gebauten Programm." : $"„{Path.GetFileName(n.Haupt)}“ gefunden. Prüf Name, Version und Herausgeber.";
    }
    async Task IbWaehleOrdner(ProgramDocument d) { if (NurPersonSperre(InstallerKey, "Programmordner wählen")) return; if (await PickFolderPath("Ordner mit deinem fertigen Programm") is { } f) ProgramRun(InstallerKey, () => IbOrdner(d, f)); }
    async Task IbWaehleSymbol(ProgramDocument d) { if (NurPersonSperre(InstallerKey, "Symbol wählen")) return; if (await PickMediaFile("ib-symbol", "Symbol (ICO oder PNG)", ["*.ico", "*.png"]) is { } f) ProgramRun(InstallerKey, () => IbSymbol(d, f)); }
    public void IbSymbol(ProgramDocument d, string datei)
    {
        if (new FileInfo(datei).Length > 10_000_000) throw new InvalidDataException("Das Bild ist zu groß (höchstens 10 MB)."); var b = File.ReadAllBytes(datei); if (!Path.GetExtension(datei).Equals(".ico", StringComparison.OrdinalIgnoreCase)) b = IbIco(b); if (b.Length > 1_000_000) throw new InvalidDataException("Das Symbol ist zu groß (höchstens 1 MB)."); IbTun(d, "Symbol", x => x.Symbol = Convert.ToBase64String(b)); _progMsg[InstallerKey] = "Symbol übernommen.";
    }
    static byte[] IbIco(byte[] png)
    {
        using var codec = SKCodec.Create(new MemoryStream(png)) ?? throw new InvalidDataException("Das ist kein lesbares Bild."); if ((long)codec.Info.Width * codec.Info.Height > 40_000_000) throw new InvalidDataException("Das Bild ist zu groß."); using var bild = SKBitmap.Decode(codec) ?? throw new InvalidDataException("Das ist kein lesbares Bild."); if (bild.Width < 48 || bild.Height < 48) throw new InvalidDataException("Das Bild ist zu klein. Nimm mindestens 48 × 48 Punkte, besser 256 × 256.");
        using var i = SKImage.FromBitmap(bild); (int, byte[]) Klein(int px) { using var z = new SKBitmap(px, px); using (var c = new SKCanvas(z)) { c.Clear(SKColors.Transparent); var f = (float)px / Math.Max(bild.Width, bild.Height); c.DrawImage(i, SKRect.Create((px - bild.Width * f) / 2, (px - bild.Height * f) / 2, bild.Width * f, bild.Height * f), new SKSamplingOptions(SKCubicResampler.Mitchell)); } using var e = SKImage.FromBitmap(z); using var p = e.Encode(SKEncodedImageFormat.Png, 100); return (px, p.ToArray()); }
        return VectorKit.Ico([.. new[] { 16, 24, 32, 48, 64, 128, 256 }.Select(Klein)]);
    }
    void IbWechsel(ProgramDocument d)
    {
        var rel = IbBuchVon(d).AktivDatei; if (rel.Length == 0) throw new InvalidOperationException("Wähl zuerst eine Datei in der Liste."); if (IbOffen(d, IbBuchVon(d))) throw new InvalidOperationException("Trendo liest den Programmordner noch. Versuch es gleich noch einmal."); var dabei = IbInventarVon(d, IbBuchVon(d))?.Dateien.FirstOrDefault(x => x.Rel == rel)?.Dabei ?? throw new InvalidOperationException("Diese Datei gibt es im Programmordner nicht mehr.");
        IbTun(d, dabei ? "Datei weggelassen" : "Datei aufgenommen", b => { if (dabei) b.Ohne.Add(rel); else { b.Ohne.Remove(rel); if (b.Ohne.Any(o => o.StartsWith("*.", StringComparison.Ordinal) ? rel.EndsWith(o[1..], StringComparison.OrdinalIgnoreCase) : rel.StartsWith(o + "/", StringComparison.OrdinalIgnoreCase))) throw new InvalidOperationException("Diese Datei fällt unter eine Regel im Feld „Weglassen“. Ändere sie dort."); } }); _progMsg[InstallerKey] = dabei ? $"„{rel}“ kommt nicht ins Setup." : $"„{rel}“ kommt ins Setup.";
    }
    void IbSpringe(ProgramDocument d, IbBefund f) => IbTun(d, "Befund gezeigt", b => (b.Ansicht, b.AktivDatei) = (f.Ansicht, f.Datei.Length > 0 ? f.Datei : b.AktivDatei));

    // ---------------- Prüfen und bauen ----------------

    public Task IbPruefen(ProgramDocument d)
    {
        EwPruefeVertrauen(d); IbZeige(d, "pruefung"); var b = IbBuchVon(d); if (b.Ordner.Length == 0) { _progMsg[InstallerKey] = IbBefunde(d, b, out _)[0].Text; return Task.CompletedTask; }
        return DdArbeit(d, InstallerKey, "Trendo liest jede Datei …", async ct => { if (await IbLesen(d, b, ct) is not { } inv) return IbBefunde(d, b, out _)[0].Text; var l = await Task.Run(() => Setupbuch.Durchsuchen(b, inv, ct), ct); _ibSuche[d.Id] = (inv.Stand, l); var n = Setupbuch.Pruefen(b, inv).Concat(l).Count(x => x.Fehler); return n == 0 ? "Geprüft. Du kannst das Setup bauen." : n == 1 ? "Geprüft. Eine Sache muss noch weg." : $"Geprüft. {n} Dinge müssen noch weg."; }, offen: true);
    }
    public Task IbBauen(ProgramDocument d)
    {
        EwPruefeVertrauen(d); IbZeige(d, "bauen"); var b = IbBuchVon(d); if (!IbOffen(d, b) && IbBefunde(d, b, out _).FirstOrDefault(x => x.Fehler) is { } f) { IbSpringe(d, f); throw new InvalidOperationException(f.Text); } var o = Path.Combine(EwOrdner(d), "setup");
        return DdArbeit(d, InstallerKey, "Trendo prüft die Dateien und baut das Setup …", async ct =>
        {
            try { var r = await Task.Run(() => SetupBau.Bauen(b, o, ct), ct); lock (_ibBau) _ibBau[d.Id] = (IbStempel(b), r); } catch (InvalidOperationException e) { throw new InvalidOperationException(EwOhnePfad(e.Message, o, b.Ordner), e); }
            await IbLesen(d, b, ct); return "Das Setup ist fertig und geprüft. Speichere es mit „Setup (EXE)“.";
        }, offen: true);
    }
    /// <summary>Ein schon gebautes Setup wird wiederverwendet, solange Angaben und Dateien gleich sind.</summary>
    async Task<IbFertig> IbFuerExport(ProgramDocument d, string o, CancellationToken ct) { var b = IbBuchVon(d); lock (_ibBau) if (_ibBau.TryGetValue(d.Id, out var f) && f.Fuer == IbStempel(b) && File.Exists(f.F.Setup) && Setupbuch.Einlesen(b).Stand == f.F.Stand) return f.F; return await SetupBau.Bauen(b, Path.Combine(o, "setup"), ct).ConfigureAwait(false); }

    /// <summary>Beispiel zum Ausprobieren: Trendo baut ein kleines Notizzettel-Programm in seinen eigenen Datenordner.</summary>
    string IbBeispielOrdner => Path.Combine(_core.DataRoot, "entwickeln", "beispiel-zettel");
    public Task IbBeispiel(ProgramDocument d)
    {
        EwPruefeVertrauen(d); var o = IbBeispielOrdner; return DdArbeit(d, InstallerKey, "Trendo baut das Beispielprogramm …", async ct =>
        {
            if (!File.Exists(Path.Combine(o, "Zettel.exe"))) await Task.Run(() => SetupBau.Beispiel(o, null, ct), ct); var b = IbBuchVon(d); if (b.Ordner.Length > 0 && b.Ordner != o) IbTun(d, "Beispielprogramm", x => (x.Name, x.Version, x.Herausgeber, x.Kennung, x.Haupt) = ("", "1.0.0", "", "", "")); await IbOrdnerLesen(d, o, ct); return "Das Beispielprogramm „Zettel“ ist da. Prüf es und bau daraus ein Setup.";
        }, offen: true);
    }

    // ---------------- KI ----------------

    ProgramKiAction IbKiNeuerungen => new(new AssistAction("neuerungen.schreiben", "Neuerungen schreiben", ["neuerungen", "änderungen", "versionshinweise", "geändert", "fass", "schreib"], [new AssistParam("punkte", "Was sich für Nutzer geändert hat, kurze Sätze, getrennt durch |", Max: 3000, Multiline: true)]),
        (d, a) => { var l = IbPunkte(a.GetValueOrDefault("punkte") ?? ""); IbTun(d, "Neuerungen von der KI", b => { var kopf = $"## Version {b.Version}\n\n"; var neu = string.Join("\n", l.Select(x => "- " + x)) + "\n"; b.Neuerungen = kopf + neu + (b.Neuerungen.StartsWith(kopf, StringComparison.Ordinal) ? b.Neuerungen[kopf.Length..] : b.Neuerungen.Length > 0 ? "\n" + b.Neuerungen : ""); b.Ansicht = "installation"; }); _progMsg[InstallerKey] = $"KI: {(l.Count == 1 ? "1 Punkt" : l.Count + " Punkte")} in den Neuerungen. Lies sie durch, bevor du das Setup weitergibst."; }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Neuerungen dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus." };
    public static List<string> IbPunkte(string t) { var l = t.Split(t.Contains('|') ? ['|'] : new[] { '\n' }, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => new string([.. x.TrimStart('-', '*', '•', '#', ' ').Where(c => !char.IsControl(c))]).Trim()).Where(x => x.Length > 1).Select(x => x.Length > 300 ? x[..300] : x).Distinct().Take(20).ToList(); return l.Count > 0 ? l : throw new InvalidOperationException("Die KI hat keine Neuerungen geliefert. Nichts übernommen."); }
    /// <summary>Lokale KIs: Es dürfen nur Neuerungen dazukommen. Alles andere bleibt, auch die älteren Neuerungen.</summary>
    public static string? IbKiCheck(JsonObject vorher, JsonObject nachher) { var a = Setupbuch.Lesen(vorher); var b = Setupbuch.Lesen(nachher); var kopf = $"## Version {a.Version}\n\n"; var gut = b.Neuerungen.EndsWith(a.Neuerungen, StringComparison.Ordinal) || a.Neuerungen.StartsWith(kopf, StringComparison.Ordinal) && b.Neuerungen.StartsWith(kopf, StringComparison.Ordinal) && b.Neuerungen.EndsWith(a.Neuerungen[kopf.Length..], StringComparison.Ordinal); (b.Neuerungen, b.Ansicht, b.AktivDatei) = (a.Neuerungen, a.Ansicht, a.AktivDatei); return gut && Setupbuch.Json(a).ToJsonString() == Setupbuch.Json(b).ToJsonString() ? null : "Die KI darf in „Installer bauen“ nur Neuerungen dazuschreiben."; }
    /// <summary>Claude wählt keinen Ordner auf dem PC. Einzige Ausnahme ist das eingebaute Beispielprogramm.</summary>
    string? IbClaudeCheck(JsonObject vorher, JsonObject nachher) { var a = Setupbuch.Lesen(vorher); var b = Setupbuch.Lesen(nachher); return a.Ordner != b.Ordner && b.Ordner != IbBeispielOrdner ? "Den Programmordner wählt nur die Person." : a.V != b.V ? "Die Fassung des Dokuments bleibt, wie sie ist." : a.Lizenz != b.Lizenz ? "Den Lizenztext schreibt nur die Person." : null; }
    /// <summary>KIs sehen vom Programmordner nur den letzten Teil, nie den Weg dorthin, und das Symbol nicht als Datenblock.</summary>
    public static JsonObject IbKiSicht(JsonObject d) { var x = d.DeepClone().AsObject(); if (x["ordner"]?.ToString() is { Length: > 0 } o) x["ordner"] = Path.GetFileName(Path.TrimEndingDirectorySeparator(o)); if (x["symbol"]?.ToString() is { Length: > 0 }) x["symbol"] = "vorhanden"; return x; }

    // ---------------- Programm ----------------

    static IbBuch IbVorlage() => new() { Name = "Zettel", Version = "1.2.0", Herausgeber = "Erika Muster", Kennung = "ErikaMuster.Zettel", Beschreibung = "Merkt sich, was du schreibst.", Desktop = true, Lizenz = "Du darfst dieses Programm kostenlos benutzen und weitergeben.\nEs gibt keine Gewähr.\n", Neuerungen = "## Version 1.2.0\n\n- Das Fenster merkt sich deinen Text\n" };

    ProgramSpec IbSpec() => new(InstallerKey, InstallerStudio, "Installer bauen")
    {
        Sentence = "Aus einem fertigen Programmordner ein geprüftes Setup, ein portables ZIP oder ein Inno-Setup-Projekt machen.", Folder = "Installer", FillHeight = true, ScrollWorkspace = true,
        GroupLevels = new() { ["Programm"] = 0, ["Setup"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["ib-ordner", "ib-beispiel", "ib-pruefen", "ib-bauen"],
        Templates = [new("leer", "Neues Setup", "Für dein eigenes Programm", () => Setupbuch.Json(new())), new("beispiel", "Notizzettel", "Angaben zum Beispielprogramm, zum Ausprobieren", () => Setupbuch.Json(IbVorlage()))],
        Ribbon =
        [
            ("Programm", [new ProgramCmd("ib-ordner", "Programmordner wählen", d => _ = IbWaehleOrdner(d), Tip: "Der Ordner mit der fertigen EXE") { NurPerson = true }, new ProgramCmd("ib-beispiel", "Beispielprogramm nehmen", d => _ = IbBeispiel(d), Tip: "Ein kleiner Notizzettel zum Ausprobieren") { NoKi = true }, new ProgramCmd("ib-symbol", "Symbol wählen", d => _ = IbWaehleSymbol(d), Tip: "ICO oder PNG") { NurPerson = true }, new ProgramCmd("ib-einlesen", "Ordner neu einlesen", d => { EwPruefeVertrauen(d); if (IbBuchVon(d).Ordner.Length == 0) throw new InvalidOperationException("Wähl zuerst den Programmordner."); _ = IbEinlesen(d, "Ordner neu eingelesen."); }, Level: 1) { NoKi = true }, new ProgramCmd("ib-weglassen", "Datei weglassen oder aufnehmen", d => IbWechsel(d), Level: 1) { NoKi = true }]),
            ("Setup", [new ProgramCmd("ib-pruefen", "Prüfen", d => _ = IbPruefen(d), Tip: "Sucht fehlende Dateien, Zugangsdaten und Benutzerpfade") { NoKi = true }, new ProgramCmd("ib-bauen", "Setup bauen", d => _ = IbBauen(d), Tip: "Baut und vergleicht jede Datei. Installiert nichts.") { NoKi = true }, EwVertrauenCmd(InstallerKey, "ib")]),
            ("Ansehen", [.. Setupbuch.Ansichten.Select(a => new ProgramCmd("ib-v-" + a.Id, a.Name, d => IbZeige(d, a.Id)) { NoKi = true })]),
        ],
        MainStep = d => { var b = IbBuchVon(d); if (b.Ordner.Length == 0) return "ib-ordner"; var f = IbBefunde(d, b, out var g).Any(x => x.Fehler); return f || !g ? "ib-pruefen" : "ib-bauen"; },
        Exports = SkEigeneNamen([EwBauExport("setup", "Setup (EXE)", ".exe", InstallerKey, async (d, o, ct) => await File.ReadAllBytesAsync((await IbFuerExport(d, o, ct).ConfigureAwait(false)).Setup, ct).ConfigureAwait(false)), EwBauExport("portabel", "Portables Programm (ZIP)", ".zip", InstallerKey, (d, _, ct) => Task.FromResult(SetupBau.Portabel(IbBuchVon(d), ct))), EwBauExport("inno", "Inno-Setup-Projekt (ZIP)", ".zip", InstallerKey, (d, _, ct) => Task.FromResult(SetupBau.InnoProjekt(IbBuchVon(d), ct))),
            EwBauExport("update", "Update-Dateien (ZIP)", ".zip", InstallerKey, async (d, o, ct) => SetupBau.Updates(IbBuchVon(d), await IbFuerExport(d, o, ct).ConfigureAwait(false), ct)), EwBauExport("summen", "Prüfsummen (TXT)", ".txt", InstallerKey, async (d, o, ct) => Encoding.UTF8.GetBytes(string.Concat((await IbFuerExport(d, o, ct).ConfigureAwait(false)).Summen.Select(s => $"{s.Sha} *{s.Name}\n"))))], (d, n) => n == "setup" ? "Setup " + IbBuchVon(d).Version : null),
        SimpleExports = 3, KiActions = [IbKiNeuerungen], KiCheck = KiOderClaude(IbKiCheck, IbClaudeCheck), KiLocked = ["v", "symbol", "lizenz"], KiView = IbKiSicht, KiNurSicht = true, KiDarfSichern = true,
        KiHint = "In „Installer bauen“ schreibst du mit „neuerungen.schreiben“ die Neuerungen. Dein Plan hat immer genau einen Schritt. Beispiel: punkte „Das Programm startet schneller|Es gibt jetzt dunkle Farben|Der Fehler beim Speichern ist behoben“. Schreib nur, was im Auftrag steht, und erfinde nichts dazu. Nimm nie „dokument.setzen“.",
        FirstStep = new("Programmordner wählen", "Nimm den Ordner mit deiner fertigen EXE. Trendo liest Name und Version daraus.", d => _ = IbWaehleOrdner(d), d => IbBuchVon(d).Ordner.Length == 0) { Befehl = "ib-ordner" }, FirstStepStreifen = true,
        Workspace = IbWorkspace, DataCheck = d => IbBuchVon(d),
        Status = d => { var b = IbBuchVon(d); var inv = IbInventarVon(d, b); return $"{(b.Name.Length == 0 ? "Noch kein Programm" : b.Name + " " + b.Version)}{(inv is null ? "" : $" · {inv.Dabei.Count()} Dateien · {IbGroesse(inv.Groesse)}")}{(IbGebaut(d, b) is null ? "" : " · Setup gebaut")}"; },
        Help = "Wähl den Ordner, in dem dein Programm fertig gebaut liegt. Trendo liest Name, Version und Herausgeber aus der EXE. Unter „Dateien“ lässt du weg, was niemand braucht. „Prüfen“ liest jede Datei und sucht fehlende Teile, Zugangsdaten und deinen Benutzernamen. "
             + "„Setup bauen“ erzeugt mit dem Werkzeug vpk ein Setup, das ohne Administrator nur für die angemeldete Person installiert und sich in den Windows-Einstellungen wieder entfernen lässt. Danach vergleicht Trendo jede Datei im Setup mit dem Original. Trendo installiert nichts. "
             + "Beim Aktualisieren ersetzt dieses Setup den ganzen Programmordner. Daten, die dein Programm neben der EXE speichert, sind danach weg. Sie gehören nach %AppData%. Die Kennung bleibt über alle Versionen gleich, die Versionsnummer steigt. Ohne Signatur warnt Windows beim ersten Start. Das Inno-Setup-Projekt zeigt beim Installieren den Lizenztext. Das schnelle Setup zeigt ihn nicht an, er liegt dort als LIZENZ.txt dabei.",
    };
    static string IbGroesse(long n) => n >= 10 << 20 ? $"{n >> 20} MB" : n >= 1 << 20 ? (n / 1048576.0).ToString("0.0", CultureInfo.GetCultureInfo("de-DE")) + " MB" : $"{Math.Max(1, n >> 10)} KB";
}
