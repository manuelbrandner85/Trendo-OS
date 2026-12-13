using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0829f (STUDIO-IMAGEAI-01): „Bilder mit KI“ als Arbeitsfläche – links der Verlauf, in der Mitte das große Bild mit der Beschreibung darunter, rechts die Einstellungen
/// und alles, womit das gezeigte Bild entstanden ist. Gemalt wird nur mit der eingerichteten Bild-KI auf diesem PC; ein Lauf gehört fest zu seinem Dokument.</summary>
public partial class MainWindow
{
    // ---------------- gemeinsam mit „Recherche mit Quellen“ ----------------

    readonly Dictionary<string, (string Dok, string Text)> _bkDokMeldung = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Meldung, die nur zu einem Dokument gehört: in einem anderen Reiter desselben Programms steht sie nicht.</summary>
    void DokMeldung(string key, ProgramDocument d, string text) { _progMsg[key] = text; _progErr.Remove(key); _bkDokMeldung[key] = (d.Id, text); }
    /// <summary>Vor dem Zeichnen: eine Meldung zu einem anderen Dokument wegnehmen.</summary>
    void FremdeMeldungWeg(string key, ProgramDocument? d) { if (_bkDokMeldung.TryGetValue(key, out var m) && m.Dok != d?.Id) { _bkDokMeldung.Remove(key); if (_progMsg.GetValueOrDefault(key) == m.Text) _progMsg.Remove(key); } }

    bool DokOffen(string key, ProgramDocument d) => ProgramDocs(key).Contains(d);

    /// <summary>Seite neu zeichnen, ohne der Person das Feld wegzunehmen: Cursor und Feld bleiben, ein gerade gedrückter Knopf wirkt noch.</summary>
    void SeiteNeu(string key) => NachKlick(() =>
    {
        if (CurrentView != key) return;
        EingabenFuersSichern(false); // was gerade getippt ist, gehört ins Dokument, bevor die Felder neu entstehen (gezeichnet wird gleich)
        var (name, cursor) = FocusManager?.GetFocusedElement() is TextBox { Name: { Length: > 0 } n } t ? (n, t.CaretIndex) : ("", 0);
        Show(key);
        if (name.Length > 0) UiThread.Post(() => { if (CurrentView == key && this.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(x => x.Name == name) is { } b) { b.Focus(); b.CaretIndex = Math.Min(cursor, b.Text?.Length ?? 0); } });
    });

    /// <summary>Feld, das in ein Textfeld des Dokuments schreibt. Eine Eingabe am Stück ist ein Rückgängig-Schritt.</summary>
    TextBox DokFeld(string key, ProgramDocument d, string feld, string name, string label, string hint, bool multi = false)
    {
        long schritt = 0;
        var t = BueroBox(name, d.Text(feld), hint, v => { schritt = d.EditWeiter(label, x => x[feld] = v, schritt); ProgramGeaendert(key, d); }, multi);
        AutomationProperties.SetName(t, label); t.FontSize = Schrift.Text;
        return t;
    }

    // ---------------- Lauf ----------------

    /// <summary>Ein laufender Auftrag. Er hält fest, zu welchem Dokument er gehört.</summary>
    sealed class ImgLauf(ProgramDocument dok, int anzahl, CancellationTokenSource cts)
    {
        public readonly ProgramDocument Dok = dok; public readonly int Anzahl = anzahl; public readonly CancellationTokenSource Cts = cts;
        public int Nummer; public ImageAiKit.Progress Stand = new(); public bool Cpu, CpuOk, Stoppt; public int Wartet;
        public string Text => Stoppt ? "Wird abgebrochen …" : Wartet > 0 ? $"Wartet, bis die Grafikkarte frei ist ({Wartet} vorher)" : (Anzahl > 1 ? $"Bild {Nummer + 1} von {Anzahl} · " : "") + Stand.Text;
        /// <summary>Gesamtanteil – null, solange sd-cli noch keinen Schritt gemeldet hat.</summary>
        public double? Anteil => Wartet > 0 || Stand.Share is not { } s ? null : (Nummer + s) / Anzahl;
    }
    ImgLauf? _imgLauf;
    /// <summary>Anzeige des Fortschritts in der offenen Seite (ohne sie neu zu bauen).</summary>
    Action? _imgFortschritt;

    /// <summary>Ein Malauftrag mit allem, was das Ergebnis bestimmt.</summary>
    sealed record ImgAuftrag(string Prompt, string Style, string Negative, int Seed, int Count, int W, int H, string? Base = null);

    static int ImgSeed(ProgramDocument d) => int.TryParse(d.Text("seed"), NumberStyles.None, CultureInfo.InvariantCulture, out var s) ? s : 42;
    static int ImgAnzahl(ProgramDocument d) => int.TryParse(d.Text("count"), out var c) ? Math.Clamp(c, 1, 4) : 2;
    /// <summary>Bild, an dem weitergearbeitet wird – nur ein eigenes aus diesem Dokument.</summary>
    string? ImgBasis(ProgramDocument d) => d.Text("base") is { Length: > 0 } b ? ImgList(d).FirstOrDefault(p => p.Equals(b, StringComparison.OrdinalIgnoreCase)) : null;

    /// <summary>Malt mit den Einstellungen des Dokuments.</summary>
    public Task<int> ImgGenerate(ProgramDocument d)
    {
        if (CurrentView == ImgAiKey) EingabenFuersSichern(); // was gerade im Feld steht, gilt
        if (_imgLauf is null && d.Flag("random")) d.Track(x => x["seed"] = ImageAiKit.RollSeed().ToString(CultureInfo.InvariantCulture)); // der neue Startwert steht danach im Feld
        var basis = ImgBasis(d);
        var (w, h) = basis is not null && ImageAiKit.PngSize(basis) is { } size ? size : ImageAiKit.Size(d.Text("format"), (ImageAiOverride is null ? CoverModel() : null)?.Model.Image?.Size ?? 1024); // T-0790: Grundgröße aus den Modelldaten
        return ImgMalen(d, basis is null ? new(d.Text("prompt"), d.Text("style"), d.Text("negative"), ImgSeed(d), ImgAnzahl(d), w, h) : new(d.Text("change"), "ohne", "", ImgSeed(d), ImgAnzahl(d), w, h, basis));
    }

    async Task<int> ImgMalen(ProgramDocument d, ImgAuftrag a)
    {
        int Nein(string why) { DokMeldung(ImgAiKey, d, why); SeiteNeu(ImgAiKey); return 0; }
        if (_imgLauf is { } other) return Nein(other.Dok == d ? "Es wird schon gemalt – einen Moment." : $"In „{other.Dok.Title}“ wird gerade gemalt. Warte, bis das fertig ist, oder brich es dort ab.");
        if (ImageAiKit.Blocked(a.Prompt) is { } why) return Nein(a.Base is not null && a.Prompt.Trim().Length == 0 ? "Beschreibe, was sich am Bild ändern soll." : why);
        if (ImageAiKit.TooLong(a.Negative, "Der Text, was nicht ins Bild soll,") is { } zuLang) return Nein(zuLang);
        var cm = ImageAiOverride is null ? CoverModel() : null;
        if (ImgAiMissing() is { } miss) return Nein(miss.Long);
        if (ImageAiOverride is null && cm is null) return Nein("Die Bild-KI ist noch nicht eingerichtet.");
        if (a.Base is not null && cm is { } ed && !ImageAiKit.CanEdit(ed.Model)) return Nein(ImgKannNichtAendern(ed.Model));
        if (!ImgDirOk(d.Text("dir"))) d.Set("dir", Guid.NewGuid().ToString("N"), "Bildordner"); // ältere Dokumente: Ordner einmal festlegen
        var dir = ImgDir(d);
        using var cts = new CancellationTokenSource(); var lauf = _imgLauf = new(d, a.Count, cts); var made = 0; string? fehler = null; ImgAiLastLog = ""; var abgebrochen = false;
        bool Da() => DokOffen(ImgAiKey, d);
        void Melden() { if (_imgLauf == lauf) _imgFortschritt?.Invoke(); }
        DokMeldung(ImgAiKey, d, "Es wird gemalt …"); SeiteNeu(ImgAiKey);
        try
        {
            Directory.CreateDirectory(dir);
            for (var i = 0; i < a.Count && !cts.IsCancellationRequested; i++)
            {
                lauf.Nummer = i; lauf.Stand = new(); if (i > 0) Melden();
                var seed = ImageAiKit.Seed(a.Seed, i); // gleicher Startwert = gleiche Bilder
                var png = ImgFrei(dir, seed); bool ok;
                using (await GpuSlot("bild", "Bild mit KI", cts.Token, n => _ui.Post(() => { if (lauf.Wartet == n) return; lauf.Wartet = n; Melden(); })))
                {
                    lauf.Wartet = 0; Melden();
                    if (ImageAiOverride is { } o) ok = await o(ImageAiKit.FullPrompt(a.Prompt, a.Style), seed, png, a.W, a.H);
                    else
                    {
                        // T-0790 (M2): Ausgabe zeilenweise lesen – findet sd-cli keine Grafikkarte, sagt Trendo das sofort mit geschätzter Dauer;
                        // „Abbrechen“ beendet nur den eigenen sd-cli-Prozess (samt Unterprozessen). Trendo setzt dabei keine Treiber-Umgebung.
                        var rest = a.Count - i; var stand = lauf.Stand;
                        void Line(string l)
                        {
                            bool neu; lock (stand) neu = stand.Feed(l);
                            if (neu) _ui.Post(Melden);
                            if (lauf.Cpu || !ImageAiKit.RunsOnCpu(l)) return;
                            lauf.Cpu = true;
                            _core.Audit.Append(Principal.LocalOwner.Name, "bild-ki.prozessor", cm!.Value.Model.Id);
                            _ui.Post(() => { if (_imgLauf != lauf || !Da()) return; DokMeldung(ImgAiKey, d, ImageAiKit.CpuNotice(cm.Value.Model, a.W, a.H, rest)); SeiteNeu(ImgAiKey); });
                        }
                        var args = ImageModelArgs(cm!.Value.Model, a.Prompt, a.Style, a.Negative, png, a.W, a.H, seed);
                        if (a.Base is { } b) args = ImageAiKit.WithReference(args, b);
                        var r = await SdRun(cm.Value.Exe, args, Line, cts.Token);
                        ImgAiLog(cm.Value.Exe, args, r);
                        // zweiter Versuch sparsam mit Grafikspeicher – nicht nach „Abbrechen“ und nicht nach einer Stunde ohne Ergebnis
                        if (r.Exit != Cli.Cancelled && r.Exit != -2 && (!r.Ok || !File.Exists(png)) && !args.Contains("--offload-to-cpu")) { r = await SdRun(cm.Value.Exe, [.. args, "--offload-to-cpu"], Line, cts.Token); ImgAiLog(cm.Value.Exe, [.. args, "--offload-to-cpu"], r); }
                        if (r.Exit == Cli.Cancelled) { TryDelete(png); break; }
                        if (r.Exit == -2) { TryDelete(png); fehler = "Die Bild-KI war nach einer Stunde nicht fertig und wurde beendet. Ein kleineres Format oder weniger Bilder gehen schneller."; break; }
                        ok = r.Ok;
                        if (!ok || !File.Exists(png)) fehler = "Die Bild-KI hat kein Bild geliefert. " + ImageAiKit.ErrorHint(r.Err + "\n" + r.Out);
                    }
                }
                if (!ok || !File.Exists(png)) { TryDelete(png); fehler ??= "Die Bild-KI hat kein Bild geliefert. Ist die Grafikkarte gerade mit etwas anderem beschäftigt?"; break; }
                ImageAiKit.WriteProvenance(png, new("stable-diffusion.cpp", cm?.Model.Id ?? "test", a.Prompt, a.Style, a.Negative, seed, a.W, a.H, DateTime.UtcNow, "", License: cm?.Model.License, BasedOn: a.Base is { } g ? Path.GetFileName(g) : null));
                if (!Da()) break; // Dokument ist zu: nichts mehr hineinschreiben
                made++; _imgEigene.Add(png); d.Edit("Bild gemalt", x => { if (x["images"] is not JsonArray l) x["images"] = l = []; l.Add(png); });
                _imgWahl[d.Id] = png;
                if (i + 1 < a.Count) SeiteNeu(ImgAiKey);
            }
            abgebrochen = cts.IsCancellationRequested;
        }
        catch (OperationCanceledException) { abgebrochen = true; }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception) { fehler = FriendlyError.Say(ex); }
        finally { _imgLauf = null; }
        if (abgebrochen) _core.Audit.Append(Principal.LocalOwner.Name, "bild-ki.abgebrochen", $"{made} Bilder");
        else if (made > 0) _core.Audit.Append(Principal.LocalOwner.Name, "bild-ki.malen", $"{made} Bilder");
        if (_ddZu || !Da()) { if (!_ddZu) SeiteNeu(ImgAiKey); return made; } // geschlossenes Dokument: keine Erfolgsmeldung
        static string Stueck(int n) => n == 1 ? "1 Bild" : n + " Bilder";
        var text = abgebrochen ? made == 0 ? "Abgebrochen. Es wurde kein Bild gemalt." : $"Abgebrochen – {Stueck(made)} von {a.Count} fertig."
            : fehler is not null ? (made > 0 ? $"{Stueck(made)} von {a.Count} fertig. " : "") + fehler
            : $"✓ {Stueck(made)} fertig. Neben jedem Bild liegt der Herkunftsnachweis." + (cm?.Model.Image?.LicenseNotice is { } lic ? " " + lic : "");
        var hier = CurrentView == ImgAiKey && ProgramActive(ImgAiKey) == d;
        if (hier) DokMeldung(ImgAiKey, d, text); else Toast($"„{d.Title}“: {text}", ("Öffnen", () => { if (ProgramDocs(ImgAiKey).IndexOf(d) is var at and >= 0) { EingabenFuersSichern(); _progActive[ImgAiKey] = at; Show(ImgAiKey); } }));
        SeiteNeu(ImgAiKey);
        return made;
    }

    static string ImgKannNichtAendern(KiLibraryModel m) => $"Mit {m.Name} lässt sich ein vorhandenes Bild nicht ändern. Das geht mit FLUX.2 klein aus der KI-Bibliothek.";

    /// <summary>Freier Dateiname im Bildordner – auch bei mehreren Bildern in derselben Sekunde mit demselben Startwert.</summary>
    static string ImgFrei(string dir, int seed)
    {
        var stem = Path.Combine(dir, $"bild-{DateTime.Now:yyyyMMdd-HHmmss}-{seed}"); var f = stem + ".png";
        for (var n = 2; File.Exists(f); n++) f = $"{stem}-{n}.png";
        return f;
    }

    /// <summary>T-0790: Malen abbrechen – beendet nur den eigenen sd-cli-Prozess.</summary>
    public void ImgCancel() { if (_imgLauf is not { } l) return; l.Stoppt = true; l.Cts.Cancel(); }
    /// <summary>„Weiterlaufen lassen“, obwohl nur der Prozessor malt: Der Hinweis ist für die Person und verschwindet auf ihren Klick.</summary>
    internal void ImgCpuWeiter() { if (NurPersonSperre(ImgAiKey, "Weiterlaufen lassen")) return; if (_imgLauf is { } l) l.CpuOk = true; Show(ImgAiKey); }
    void ImgStopp() { if (_imgLauf is not { } l) return; ImgCancel(); DokMeldung(ImgAiKey, l.Dok, "Wird abgebrochen …"); SeiteNeu(ImgAiKey); }
    /// <summary>Dokument oder Trendo schließt: ein Lauf dazu endet.</summary>
    void ImgDokumentZu(ProgramDocument? d) { if (_imgLauf is { } l && (d is null || l.Dok == d)) ImgCancel(); if (d is not null) _imgWahl.Remove(d.Id); }

    /// <summary>Bilder, die Trendo selbst gemalt hat: Wird eins während eines KI-Schritts fertig, gehört es trotzdem in den Verlauf.</summary>
    readonly HashSet<string> _imgEigene = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Jede Änderung durch eine KI: Am Verlauf kommen nur von Trendo gemalte Bilder dazu, und es fallen nur Einträge weg, deren Datei nicht mehr da ist. An welchem Bild gearbeitet wird, legt die Person fest.
    /// Modell, Startwert und Herkunft stehen im Nachweis neben dem Bild, nicht im Dokument.</summary>
    string? ImgKiCheck(JsonObject vorher, JsonObject nachher)
    {
        static List<string> L(JsonObject o) => [.. (o["images"] as JsonArray ?? []).Select(Js)];
        static bool Verschwunden(string p) => KreativSafe.LocalPath(p) && !File.Exists(p);
        var (a, b) = (L(vorher), L(nachher)); var (ba, bb) = (Js(vorher["base"]), Js(nachher["base"]));
        if (!a.Where(p => b.Contains(p) || !Verschwunden(p)).SequenceEqual(b.Where(p => a.Contains(p) || !_imgEigene.Contains(p)))) return "Den Verlauf der Bilder ändert die KI nicht – neue Bilder entstehen nur durch „Bilder malen“.";
        return ba == bb || bb.Length == 0 && Verschwunden(ba) ? null : "An welchem Bild weitergearbeitet wird, legt nur die Person fest.";
    }

    // ---------------- Auswahl und Aktionen am Bild ----------------

    readonly Dictionary<string, string> _imgWahl = [];
    readonly HashSet<string> _imgMehr = [];
    bool _imgErweitert;
    const int ImgSeite = 60;

    /// <summary>Das gezeigte Bild: das angeklickte, sonst das neueste.</summary>
    string? ImgGewaehlt(ProgramDocument d, List<string>? list = null)
    {
        list ??= ImgList(d);
        return _imgWahl.TryGetValue(d.Id, out var p) && list.Contains(p) ? p : list.LastOrDefault();
    }

    void ImgWaehle(ProgramDocument d, int schritt)
    {
        var l = ImgList(d); if (l.Count == 0) return; l.Reverse();
        var at = Math.Clamp(l.IndexOf(ImgGewaehlt(d) ?? "") + schritt, 0, l.Count - 1);
        _imgWahl[d.Id] = l[at]; _imgFokus = "img-thumb-" + at; Show(ImgAiKey);
    }
    string? _imgFokus;

    (string Png, ImageAiKit.Provenance P) ImgMitNachweis(ProgramDocument d)
    {
        var png = ImgGewaehlt(d) ?? throw new InvalidOperationException("Noch kein Bild gemalt.");
        return (png, ImageAiKit.ReadProvenance(png) ?? throw new InvalidOperationException("Zu diesem Bild gibt es keinen lesbaren Nachweis. Seine Einstellungen sind nicht bekannt."));
    }

    /// <summary>Noch einmal malen: mit gleichem Startwert (dasselbe Bild) oder mit neuen Startwerten (Varianten).</summary>
    public Task<int> ImgNochmal(ProgramDocument d, bool varianten)
    {
        ImgAuftrag? a = null;
        ProgramRun(ImgAiKey, () =>
        {
            var (_, p) = ImgMitNachweis(d); string? basis = null;
            if (p.BasedOn is { Length: > 0 } b) basis = ImgList(d).FirstOrDefault(x => Path.GetFileName(x).Equals(b, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException("Das Ausgangsbild dazu ist nicht mehr da. Ohne es lässt sich dieses Bild nicht noch einmal malen.");
            var (w, h) = p.Width is >= 64 and <= 2048 && p.Height is >= 64 and <= 2048 ? (p.Width / 64 * 64, p.Height / 64 * 64) : ImageAiKit.Size(d.Text("format"), 1024);
            a = new(p.Prompt, p.Style, p.Negative, varianten ? ImageAiKit.RollSeed() : p.Seed, varianten ? ImgAnzahl(d) : 1, w, h, basis);
        });
        return a is null ? Task.FromResult(0) : ImgMalen(d, a);
    }

    /// <summary>Einstellungen des gezeigten Bildes in die Felder holen.</summary>
    public void ImgUebernehmen(ProgramDocument d) => ProgramRun(ImgAiKey, () =>
    {
        var (_, p) = ImgMitNachweis(d); if (p.BasedOn is { Length: > 0 }) throw new InvalidOperationException("Dieses Bild ist aus einem anderen entstanden. „Noch einmal“ und „Varianten“ nutzen seine Einstellungen direkt.");
        d.Edit("Einstellungen übernommen", x => { x["prompt"] = p.Prompt; x["style"] = p.Style; x["negative"] = p.Negative; x["seed"] = p.Seed.ToString(CultureInfo.InvariantCulture); x["format"] = ImageAiKit.FormatOf(p.Width, p.Height); x["random"] = false; x["base"] = ""; });
        DokMeldung(ImgAiKey, d, "Beschreibung und Einstellungen dieses Bildes stehen jetzt in den Feldern.");
    });

    public void ImgWeiter(ProgramDocument d) => ProgramRun(ImgAiKey, () =>
    {
        if (NurPersonSperre(ImgAiKey, "Weiterarbeiten an einem Bild")) return;
        var png = ImgGewaehlt(d) ?? throw new InvalidOperationException("Noch kein Bild gemalt.");
        if (ImageAiOverride is null && CoverModel() is { } cm && !ImageAiKit.CanEdit(cm.Model)) throw new InvalidOperationException(ImgKannNichtAendern(cm.Model));
        if (ImageAiKit.PngSize(png) is null) throw new InvalidOperationException("Dieses Bild lässt sich nicht lesen.");
        d.Edit("An Bild weiterarbeiten", x => { x["base"] = png; x["change"] = ""; }); _imgFokus = "img-prompt";
        DokMeldung(ImgAiKey, d, "Schreib unten, was sich an diesem Bild ändern soll. Das Original bleibt erhalten.");
    });

    public static Action<string>? ImgRecycleOverride { get; set; }
    public void ImgLoeschen(ProgramDocument d) => ProgramRun(ImgAiKey, () =>
    {
        var png = ImgGewaehlt(d) ?? throw new InvalidOperationException("Noch kein Bild gemalt."); if (_imgLauf?.Dok == d) throw new InvalidOperationException("Solange gemalt wird, bleiben alle Bilder liegen.");
        var l = ImgList(d); l.Reverse(); var at = l.IndexOf(png);
        RecycleBin.Move(png, CurrentPrincipal, _core.Audit, ImgRecycleOverride, own: _core.DataRoot);
        var rest = ""; try { if (File.Exists(png + ".json")) RecycleBin.Move(png + ".json", CurrentPrincipal, _core.Audit, ImgRecycleOverride, own: _core.DataRoot); } catch (IOException) { rest = " Der Nachweis dazu blieb im Bildordner liegen."; }
        d.Edit("Bild gelöscht", x => { if (x["images"] is JsonArray a) foreach (var n in a.Where(n => Js(n).Equals(png, StringComparison.OrdinalIgnoreCase)).ToList()) a.Remove(n); if (Js(x["base"]).Equals(png, StringComparison.OrdinalIgnoreCase)) x["base"] = ""; });
        l.RemoveAt(at); if (l.Count > 0) _imgWahl[d.Id] = l[Math.Min(at, l.Count - 1)]; else _imgWahl.Remove(d.Id);
        DokMeldung(ImgAiKey, d, "Das Bild liegt im Papierkorb." + rest);
    });

    void ImgGross(ProgramDocument d) { if (ImgGewaehlt(d) is { } p) { PhotoOpenForPreview(p); _mediaTab = "fotos"; Show("medien"); } }

    IEnumerable<MenuTop> ImgMenus(ProgramDocument d)
    {
        var da = ImgGewaehlt(d) is not null; var frei = _imgLauf is null;
        return
        [
            new("Malen", [new("img-key-go", "Bilder malen", () => _ = ImgGenerate(d), "Strg+Enter", () => frei), new("img-key-stop", "Malen abbrechen", ImgStopp, "", () => _imgLauf?.Dok == d)]),
            new("Bild",
            [
                new("img-key-again", "Noch einmal malen", () => _ = ImgNochmal(d, false), "", () => da && frei), new("img-key-vary", "Varianten malen", () => _ = ImgNochmal(d, true), "", () => da && frei),
                new("img-key-edit", "Weiterarbeiten", () => ImgWeiter(d), "", () => da), new("img-key-take", "Einstellungen übernehmen", () => ImgUebernehmen(d), "", () => da),
                MenuCmd.Separator, new("img-key-big", "Groß ansehen", () => ImgGross(d), "", () => da), new("img-key-delete", "In den Papierkorb", () => ImgLoeschen(d), "", () => da && _imgLauf?.Dok != d),
            ]),
        ];
    }

    // ---------------- Vorschaubilder ----------------

    readonly SemaphoreSlim _imgLesen = new(2);

    /// <summary>T-0829f2: Entpackte Bilder, begrenzt nach Speicher statt nach Anzahl – ein großes Bild wiegt so viel wie 40 kleine. Das am längsten nicht gebrauchte geht zuerst und wird sofort freigegeben,
    /// aber nie eins, das gerade zu sehen ist.</summary>
    internal sealed class ImgSpeicher(long grenze)
    {
        sealed class Eintrag { public required Bitmap Bild; public long Bytes, Zuletzt; public readonly List<WeakReference<Image>> Zeigt = []; }
        readonly Dictionary<(string, int), Eintrag> _l = []; long _uhr;
        public long Bytes { get; private set; }
        public int Anzahl => _l.Count;
        public Bitmap? Zeigen((string, int) k, Image wo)
        {
            if (!_l.TryGetValue(k, out var e)) return null;
            e.Zuletzt = ++_uhr; e.Zeigt.RemoveAll(w => !w.TryGetTarget(out var i) || i == wo || !ReferenceEquals(i.Source, e.Bild)); e.Zeigt.Add(new(wo)); wo.Source = e.Bild; return e.Bild;
        }
        public void Merken((string, int) k, Bitmap b, Image wo)
        {
            if (_l.ContainsKey(k)) b.Dispose(); // inzwischen hat ein anderer Platz dasselbe Bild gelesen
            else { var e = new Eintrag { Bild = b, Bytes = 4L * b.PixelSize.Width * b.PixelSize.Height }; _l[k] = e; Bytes += e.Bytes; }
            Zeigen(k, wo);
            foreach (var (alt, e) in _l.OrderBy(x => x.Value.Zuletzt).ToList())
            {
                if (Bytes <= grenze) return; if (alt == k) continue;
                var bilder = e.Zeigt.Select(w => w.TryGetTarget(out var i) && ReferenceEquals(i.Source, e.Bild) ? i : null).OfType<Image>().ToList();
                if (bilder.Exists(i => i.IsAttachedToVisualTree())) continue; // wird gerade gezeigt
                foreach (var i in bilder) i.Source = null; // abgelöste Seite; kommt sie zurück, lädt sie das Bild neu
                _l.Remove(alt); Bytes -= e.Bytes; e.Bild.Dispose();
            }
        }
    }
    internal const long ImgVorschauGrenze = 96L << 20;
    internal readonly ImgSpeicher ImgVorschau = new(ImgVorschauGrenze);

    /// <summary>Bild im Hintergrund lesen. Der Kopf wird vorher geprüft: zu große oder kaputte Dateien werden nie entpackt, stattdessen steht ein Hinweis da.</summary>
    Panel ImgBild(string datei, int breite, string name, string sprechen)
    {
        var bild = new Image { Name = name, Stretch = Stretch.Uniform, StretchDirection = breite > 400 ? StretchDirection.DownOnly : StretchDirection.Both }; AutomationProperties.SetName(bild, sprechen);
        var text = T29Text(name + "-text", "", T29Muted); text.HorizontalAlignment = HorizontalAlignment.Center; text.VerticalAlignment = VerticalAlignment.Center; text.TextAlignment = TextAlignment.Center;
        var k = (datei, breite);
        var laedt = false; if (ImgVorschau.Zeigen(k, bild) is null) _ = Lesen();
        bild.AttachedToVisualTree += (_, _) => { if (bild.Source is null && !laedt && string.IsNullOrEmpty(text.Text) && ImgVorschau.Zeigen(k, bild) is null) _ = Lesen(); };
        return new Panel { Children = { text, bild } };
        async Task Lesen()
        {
            laedt = true; text.Text = "Lädt …"; Bitmap? b = null; await _imgLesen.WaitAsync();
            try
            {
                b = await Task.Run(() =>
                {
                    if (Verknuepfung.Lesen(datei) != Verknuepfung.Art.Daten || ImageAiKit.PngSize(datei) is not { } g) return null;
                    try { using var fs = File.OpenRead(datei); return Bitmap.DecodeToWidth(fs, Math.Min(breite, g.W)); }
                    catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or NotSupportedException) { return null; }
                });
            }
            finally { _imgLesen.Release(); }
            laedt = false; if (b is null) { text.Text = "Nicht lesbar"; return; }
            ImgVorschau.Merken(k, b, bild); text.Text = "";
        }
    }

    // ---------------- Oberfläche ----------------

    Control ImgAiWorkspace(ProgramDocument d)
    {
        _imgFortschritt = null;
        var list = ImgList(d); list.Reverse(); var sel = ImgGewaehlt(d); var lauf = _imgLauf; var hier = lauf?.Dok == d;
        var verlauf = ImgVerlauf(d, list, sel); var mitte = ImgMitte(d, sel, lauf, hier); var rechts = ImgRechts(d, sel);
        var grid = new Grid { Name = "img-workspace", Children = { verlauf, mitte, rechts } };
        var outer = new ScrollViewer { Name = "img-scroll", Content = grid, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        bool? schmal = null;
        void Arrange(Size s)
        {
            var n = s.Width < 860; if (n) mitte.Height = Math.Max(420, s.Height - 8); if (schmal == n) return; schmal = n;
            outer.VerticalScrollBarVisibility = n ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            grid.ColumnDefinitions = new ColumnDefinitions(n ? "*" : "196,8,*,8,288"); grid.RowDefinitions = new RowDefinitions(n ? "Auto,8,Auto,8,Auto" : "*"); grid.Margin = new Thickness(0, 0, n ? 12 : 0, 0);
            if (!n) mitte.Height = double.NaN; verlauf.MaxHeight = n ? 260 : double.PositiveInfinity;
            void At(Control c, int col, int row) { Grid.SetColumn(c, n ? 0 : col); Grid.SetRow(c, n ? row : 0); }
            At(mitte, 2, 0); At(verlauf, 0, 2); At(rechts, 4, 4);
        }
        Arrange(new(1200, 700)); outer.SizeChanged += (_, e) => Arrange(e.NewSize);
        T29Refocus(outer, ImgAiKey, d, () => { var f = _imgFokus; _imgFokus = null; return f; });
        return WorkSurface.Mark(outer, "Großes Bild mit Beschreibung, Verlauf aller Bilder und Einstellungen (wie Fooocus)");
    }

    static TextBlock ImgKopf(string t) => new() { Text = t, Foreground = Text, FontSize = Schrift.Zwischentitel, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };

    Border ImgVerlauf(ProgramDocument d, List<string> list, string? sel)
    {
        var gallery = new WrapPanel { Name = "img-gallery" }; var alle = _imgMehr.Contains(d.Id); var zeigen = alle ? list : list.Take(ImgSeite).ToList();
        for (var i = 0; i < zeigen.Count; i++)
        {
            var p = zeigen[i]; var on = p == sel; var wort = $"Bild {list.Count - i}" + (on ? ", wird gezeigt" : "");
            var b = new Button { Name = "img-thumb-" + i, Width = 78, Height = 78, Padding = new Thickness(0), Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true, Background = T29Inner,
                BorderBrush = on ? PickedRim() : Edge, BorderThickness = new Thickness(on ? 2 : 1), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Content = ImgBild(p, 160, "img-thumb-bild-" + i, wort) };
            AutomationProperties.SetName(b, wort); ToolTip.SetTip(b, wort); var at = i;
            b.Click += (_, _) => { _imgWahl[d.Id] = p; _imgFokus = "img-thumb-" + at; Show(ImgAiKey); };
            gallery.Children.Add(b);
        }
        // Pfeiltasten blättern, Entf legt in den Papierkorb
        gallery.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            var step = e.Key switch { Key.Right => 1, Key.Left => -1, Key.Down => 2, Key.Up => -2, _ => 0 };
            if (step != 0) ImgWaehle(d, step); else if (e.Key == Key.Delete) ImgLoeschen(d); else return; e.Handled = true;
        }, RoutingStrategies.Tunnel);
        var sp = new StackPanel { Spacing = Raster.A8 };
        if (list.Count == 0) sp.Children.Add(T29Text("img-empty", "Hier sammelt sich jedes gemalte Bild mit seinen Einstellungen."));
        sp.Children.Add(gallery);
        if (list.Count > zeigen.Count) sp.Children.Add(T29Btn("img-more", $"{list.Count - zeigen.Count} ältere zeigen", () => { _imgMehr.Add(d.Id); Show(ImgAiKey); }));
        if (d.List("images").Count - list.Count is var fehlt and > 0)
        {
            sp.Children.Add(T29Text("img-missing", fehlt == 1 ? "⚠ 1 Bild liegt nicht mehr im Bildordner dieses Dokuments." : $"⚠ {fehlt} Bilder liegen nicht mehr im Bildordner dieses Dokuments.", T29Warn));
            sp.Children.Add(T29Btn("img-missing-drop", "Einträge entfernen", () => ProgramRun(ImgAiKey, () => d.Edit("Fehlende Bilder entfernt", x => { var ok = ImgList(d); x["images"] = new JsonArray([.. ok.Select(p => (JsonNode)p)]); })), "Nimmt nur die Einträge aus der Liste, es wird keine Datei gelöscht"));
        }
        var kopf = ImgKopf(list.Count == 0 ? "Verlauf" : $"Verlauf ({list.Count})"); kopf.Margin = new Thickness(0, 0, 0, Raster.A8); DockPanel.SetDock(kopf, Avalonia.Controls.Dock.Top);
        return T29Pane(new DockPanel { Children = { kopf, new ScrollViewer { Content = sp, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } }, "img-history");
    }

    Border ImgMitte(ProgramDocument d, string? sel, ImgLauf? lauf, bool hier)
    {
        var unten = new StackPanel { Spacing = Raster.A8, Margin = new Thickness(0, Raster.A8, Raster.A8, 0) }; DockPanel.SetDock(unten, Avalonia.Controls.Dock.Bottom);
        var missing = ImgAiMissing(); var cm = ImageAiOverride is null ? CoverModel() : null; var basis = ImgBasis(d);

        // große Bildfläche
        Control gross;
        if (sel is not null)
        {
            var nr = ImgList(d).IndexOf(sel) + 1; gross = ImgBild(sel, 1536, "img-big", $"Bild {nr}");
            var tun = new WrapPanel { Name = "img-actions", HorizontalAlignment = HorizontalAlignment.Center };
            void Tun(string name, string label, Action click, string tip, bool an = true, string? gesprochen = null) { var b = T29Btn(name, label, click, tip); b.Margin = new Thickness(0, 0, 6, 6); b.Padding = new Thickness(10, 0); b.IsEnabled = an; if (gesprochen is not null) AutomationProperties.SetName(b, gesprochen); tun.Children.Add(b); }
            Tun("img-vary", "Varianten", () => _ = ImgNochmal(d, true), "Gleiche Beschreibung, neue Startwerte", lauf is null); Tun("img-again", "Noch einmal", () => _ = ImgNochmal(d, false), "Gleiche Beschreibung, gleicher Startwert: mit derselben Bild-KI entsteht dasselbe Bild", lauf is null);
            Tun("img-continue", "Weiterarbeiten", () => ImgWeiter(d), "Beschreiben, was sich an diesem Bild ändern soll"); Tun("img-take", "Übernehmen", () => ImgUebernehmen(d), "Beschreibung, Stil, Format und Startwert dieses Bilds in die Felder holen", gesprochen: "Einstellungen dieses Bilds übernehmen");
            Tun("img-open", "Groß", () => ImgGross(d), "In der Fotoansicht öffnen", gesprochen: "Groß ansehen"); Tun("img-save", "Exportieren", () => ProgramExportByName(ImgAiKey, d, "png"), "Dieses Bild mit seinem Nachweis speichern"); Tun("img-delete", "Löschen", () => ImgLoeschen(d), "In den Papierkorb legen", !hier);
            unten.Children.Add(tun);
        }
        else
        {
            var leer = new StackPanel { Name = "img-start", Spacing = Raster.A8, MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var kopf = ImgKopf(missing is null ? "Beschreib unten dein erstes Bild" : missing.Value.Short); kopf.TextAlignment = TextAlignment.Center; kopf.TextWrapping = TextWrapping.Wrap; leer.Children.Add(kopf);
            var t = T29Text("img-start-text", missing is null ? "Es entsteht auf diesem PC und wird nirgends hochgeladen." : missing.Value.Long, null, Schrift.Text); t.TextAlignment = TextAlignment.Center; leer.Children.Add(t);
            if (missing is not null) { var b = T29Btn("img-setup-now", "Bild-KI einrichten", () => Show("ki-bibliothek"), "Öffnet die KI-Bibliothek"); b.HorizontalAlignment = HorizontalAlignment.Center; leer.Children.Add(b); }
            gross = new ScrollViewer { Content = leer, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalContentAlignment = VerticalAlignment.Center };
        }

        // T-0790 (M2): ohne Grafikkarte deutlich fragen – weiterlaufen lassen oder abbrechen
        if (hier && lauf!.Cpu && !lauf.CpuOk && !lauf.Stoppt && cm is { } cpuM)
        {
            var (cw, ch) = ImageAiKit.Size(d.Text("format"), cpuM.Model.Image?.Size ?? 1024); var t = NieKuerzen(T29Text("img-cpu-text", ImageAiKit.CpuNotice(cpuM.Model, cw, ch, 1), T29Warn, Schrift.Text));
            unten.Children.Add(new Border { Name = "img-cpu", Background = T29Inner, BorderBrush = T29Warn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.EckeKlein), Padding = new Thickness(Raster.A12, Raster.A8), Child = new StackPanel { Spacing = Raster.A8, Children = { t,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = Raster.A8, Children = { T29Btn("img-cpu-continue", "Weiterlaufen lassen", ImgCpuWeiter), T29Btn("img-cpu-cancel", "Abbrechen", ImgStopp) } } } } });
        }
        if (cm is { Model.Image.LicenseNotice: { } lic } lm) unten.Children.Add(NieKuerzen(T29Text("img-license", $"⚠ {lm.Model.Name}: {lic}", T29Warn))); // T-0790: zugelassenes SD/SDXL Turbo

        // Beschreibung
        var feld = new StackPanel { Name = "img-card", Spacing = Raster.A8 };
        if (basis is not null)
        {
            var zu = T29IconBtn("img-base-off", "Nicht an diesem Bild weiterarbeiten", T29Cross, () => ProgramRun(ImgAiKey, () => d.Set("base", "", "Weiterarbeiten beendet")));
            var mini = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true, Background = T29Inner, Child = ImgBild(basis, 160, "img-base-bild", "Ausgangsbild") };
            var wort = T29Text("img-base", "Du arbeitest an diesem Bild weiter. Das Original bleibt erhalten.", Text, Schrift.Text); wort.VerticalAlignment = VerticalAlignment.Center;
            feld.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = Raster.A8, Children = { mini, Pos(wort, 1), Pos(zu, 2) } });
        }
        var box = basis is null ? DokFeld(ImgAiKey, d, "prompt", "img-prompt", "Beschreibung", "Was soll auf dem Bild sein? z. B. ein alter Leuchtturm bei Sonnenuntergang", true) : DokFeld(ImgAiKey, d, "change", "img-prompt", "Änderung", "Was soll sich ändern? z. B. es ist Nacht und der Leuchtturm leuchtet", true);
        box.MinHeight = 62; box.MaxHeight = 130; ToolTip.SetTip(box, "Strg+Eingabetaste malt");
        box.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Control) { e.Handled = true; _ = ImgGenerate(d); } }, RoutingStrategies.Tunnel);
        var warn = T29Text("img-blocked", "", T29Warn);
        void Pruefen() { var w = (box.Text ?? "").Trim().Length == 0 ? null : ImageAiKit.Blocked(box.Text!); warn.Text = w is null ? "" : "⚠ " + w; warn.IsVisible = w is not null; }
        box.TextChanged += (_, _) => Pruefen(); Pruefen();
        feld.Children.Add(box); feld.Children.Add(warn);

        var go = T29Btn("img-go", basis is not null ? "Änderung malen" : "Bilder malen", () => _ = ImgGenerate(d), "Strg+Eingabetaste"); go.FontWeight = FontWeight.SemiBold; go.IsVisible = !hier; go.IsEnabled = lauf is null; go.Padding = new Thickness(Raster.A24, 0);
        if (lauf is null && missing is null) { go.Classes.Add("accent"); go.Classes.Add("haupt"); }
        var stop = T29Btn("img-cancel", "Abbrechen", ImgStopp, "Fertige Bilder bleiben erhalten"); stop.IsVisible = hier; stop.IsEnabled = !(lauf?.Stoppt ?? false);
        var balken = new ProgressBar { Name = "img-progress", Minimum = 0, Maximum = 1, Height = 6, MinWidth = 60, Foreground = T29Gold, VerticalAlignment = VerticalAlignment.Center, IsVisible = hier }; AutomationProperties.SetName(balken, "Fortschritt beim Malen");
        var stand = T29Text("img-status", "", hier ? Text : T29Muted, Schrift.Hilfe); stand.VerticalAlignment = VerticalAlignment.Center;
        void Zeigen() { if (lauf is null) return; stand.Text = lauf.Text; balken.IsIndeterminate = lauf.Anteil is null; balken.Value = lauf.Anteil ?? 0; }
        if (hier) { Zeigen(); _imgFortschritt = Zeigen; }
        else if (lauf is not null) stand.Text = $"In „{KreativSafe.Cut(lauf.Dok.Title, 40)}“ wird gerade gemalt.";
        else stand.Text = basis is not null ? "Malt " + (ImgAnzahl(d) == 1 ? "eine Fassung" : ImgAnzahl(d) + " Fassungen") + " in der Größe des Originals" : $"{ImgAnzahl(d)} × {ImageAiKit.Formats.FirstOrDefault(f => f.Id == d.Text("format")).Label ?? ImageAiKit.Formats[0].Label} · {(ImageAiKit.Styles.FirstOrDefault(s => s.Id == d.Text("style")) ?? ImageAiKit.Styles[0]).Label}";
        feld.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,Auto"), ColumnSpacing = Raster.A12, Children = { new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Children = { stand, balken } }, Pos(go, 1), Pos(stop, 2) } });
        unten.Children.Add(feld);

        return T29Pane(new DockPanel { Children = { unten, new Border { Name = "img-stage", Margin = new Thickness(0, 0, Raster.A8, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), ClipToBounds = true, Background = T29Inner, MinHeight = 120, Child = gross } } }, "img-center");
    }

    Border ImgRechts(ProgramDocument d, string? sel)
    {
        var sp = new StackPanel { Name = "img-settings", Spacing = Raster.A12, Margin = new Thickness(0, 0, Raster.A12, 0) };
        var basis = ImgBasis(d) is not null; var cm = ImageAiOverride is null ? CoverModel() : null;
        sp.Children.Add(ImgKopf("Einstellungen"));
        if (basis) sp.Children.Add(T29Text(null, "Beim Weiterarbeiten gelten Größe und Stil des Ausgangsbilds."));
        var stil = BueroCombo(ImgAiKey, "img-style", ImageAiKit.Styles.Select(s => (s.Id, s.Label)), d.Text("style"), v => d.Set("style", v, "Stil")); stil.HorizontalAlignment = HorizontalAlignment.Stretch; stil.FontSize = Schrift.Text; stil.IsEnabled = !basis; AutomationProperties.SetName(stil, "Stil");
        sp.Children.Add(ImgFeld("Stil", stil));
        var format = new WrapPanel(); var fid = ImageAiKit.Formats.Any(f => f.Id == d.Text("format")) ? d.Text("format") : ImageAiKit.Formats[0].Id;
        foreach (var f in ImageAiKit.Formats)
        {
            var id = f.Id; var b = ArenaToggle("img-format-" + id, f.Label, id == fid, f.Label, () => ProgramRun(ImgAiKey, () => d.Set("format", id, "Format"))); b.IsEnabled = !basis; if (basis) b.Opacity = 0.5; b.Margin = new Thickness(0, 0, 6, 6);
            // kleines Rechteck im echten Seitenverhältnis
            var m = 14.0 / Math.Max(f.W, f.H); b.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new Border { Width = f.W * m, Height = f.H * m, BorderBrush = T29Muted, BorderThickness = new Thickness(1.4), CornerRadius = new CornerRadius(2), VerticalAlignment = VerticalAlignment.Center }, new TextBlock { Text = f.Label, VerticalAlignment = VerticalAlignment.Center } } };
            format.Children.Add(b);
        }
        sp.Children.Add(ImgFeld("Format", format));
        var zahl = new WrapPanel(); for (var i = 1; i <= 4; i++) { var n = i; var b = ArenaToggle("img-count-" + i, i.ToString(De), ImgAnzahl(d) == i, i == 1 ? "Ein Bild" : i + " Bilder", () => ProgramRun(ImgAiKey, () => d.Set("count", n.ToString(CultureInfo.InvariantCulture), "Anzahl"))); b.MinWidth = 40; b.Margin = new Thickness(0, 0, 6, 0); AutomationProperties.SetName(b, i == 1 ? "Ein Bild malen" : i + " Bilder malen"); zahl.Children.Add(b); }
        sp.Children.Add(ImgFeld("Wie viele Bilder?", zahl));

        // Erweitertes: eingeklappt
        var erw = new StackPanel { Spacing = Raster.A12 };
        var seed = DokFeld(ImgAiKey, d, "seed", "img-p-seed", "Startwert", "Ganze Zahl"); var seedWarn = T29Text("img-seed-hint", "", T29Warn); seed.IsEnabled = !d.Flag("random");
        void SeedPruefen() { var ok = int.TryParse(seed.Text, NumberStyles.None, CultureInfo.InvariantCulture, out _); seedWarn.Text = ok ? "" : "Bitte eine ganze Zahl von 0 bis 2147483647. Sonst gilt 42."; seedWarn.IsVisible = !ok; }
        seed.TextChanged += (_, _) => SeedPruefen(); SeedPruefen();
        var wuerfel = T29Btn("img-seed-roll", "Würfeln", () => ProgramRun(ImgAiKey, () => d.Edit("Startwert gewürfelt", x => { x["seed"] = ImageAiKit.RollSeed().ToString(CultureInfo.InvariantCulture); x["random"] = false; })), "Neuen Startwert auswürfeln");
        erw.Children.Add(ImgFeld("Startwert (gleich = gleiches Bild)", new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = Raster.A8, Children = { seed, Pos(wuerfel, 1) } })); erw.Children.Add(seedWarn);
        var immer = new CheckBox { Name = "img-random", Content = new TextBlock { Text = "Jedes Mal einen neuen Startwert", TextWrapping = TextWrapping.Wrap, FontSize = Schrift.Text }, IsChecked = d.Flag("random") }; AutomationProperties.SetName(immer, "Jedes Mal einen neuen Startwert");
        immer.IsCheckedChanged += (_, _) => ProgramRun(ImgAiKey, () => d.Set("random", immer.IsChecked == true, "Neuer Startwert")); erw.Children.Add(immer);
        var neg = DokFeld(ImgAiKey, d, "negative", "img-p-negative", "Nicht im Bild", "z. B. Menschen, Text", true); neg.MinHeight = 54; neg.IsEnabled = !basis; erw.Children.Add(ImgFeld("Nicht im Bild", neg));
        if (cm is { } c && ImageAiKit.CanEdit(c.Model)) erw.Children.Add(T29Text("img-negative-hint", "FLUX.2 klein wertet dieses Feld nicht aus. Beschreib lieber oben, was stattdessen zu sehen sein soll.", T29Warn));
        var ex = T29Expander(new Expander { Name = "img-advanced", Header = "Erweitert", IsExpanded = _imgErweitert, HorizontalAlignment = HorizontalAlignment.Stretch, Content = erw }); ex.PropertyChanged += (_, e) => { if (e.Property == Expander.IsExpandedProperty) _imgErweitert = ex.IsExpanded; };
        sp.Children.Add(ex);

        if (sel is not null)
        {
            sp.Children.Add(T29Line()); sp.Children.Add(ImgKopf("Dieses Bild")); var tab = new StackPanel { Name = "img-info", Spacing = 6 }; sp.Children.Add(tab);
            void Zeile(string k, string v) { if (v.Length == 0) return; tab.Children.Add(new StackPanel { Children = { T29Text(null, k), new SelectableTextBlock { Text = v, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap } } }); }
            if (ImageAiKit.ReadProvenance(sel) is { } p)
            {
                Zeile(p.BasedOn is { Length: > 0 } ? "Änderung" : "Beschreibung", p.Prompt); if (p.BasedOn is { Length: > 0 } b) Zeile("Entstanden aus", b);
                Zeile("Stil", p.BasedOn is { Length: > 0 } ? "" : (ImageAiKit.Styles.FirstOrDefault(s => s.Id == p.Style) ?? ImageAiKit.Styles[^1]).Label); Zeile("Nicht im Bild", p.Negative); Zeile("Größe", $"{p.Width} × {p.Height}"); Zeile("Startwert", p.Seed.ToString(CultureInfo.InvariantCulture));
                Zeile("Bild-KI", KiLibrary.Models.FirstOrDefault(m => m.Id == p.Model)?.Name ?? p.Model); Zeile("Gemalt am", p.CreatedUtc.ToLocalTime().ToString("dd.MM.yyyy HH:mm", De)); Zeile("Lizenz des Modells", p.License ?? "");
            }
            else tab.Children.Add(T29Text("img-info-missing", "Zu diesem Bild gibt es keinen lesbaren Nachweis. Seine Einstellungen sind nicht bekannt.", T29Warn));
        }
        sp.Children.Add(T29Line());
        sp.Children.Add(T29Text("img-rules", "Keine echten Personen, keine fremden Marken, Logos oder bekannte Figuren. Kennzeichne KI-Bilder, wenn du sie veröffentlichst."));
        return T29Pane(new ScrollViewer { Content = sp, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }, "img-side");
    }

    static StackPanel ImgFeld(string label, Control c) => new() { Spacing = 4, Children = { T29Text(null, label), c } };
}
