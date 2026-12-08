using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Business;
using Trendo.Core.Media;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Klang;

namespace Trendo.App;

/// <summary>T-0824c (Etappe 0.9.141 „3D &amp; Spiele“): Studio „Spiel-Sound &amp; Musik“ (STUDIO-GAMEAUDIO-01). Klänge mit Reglern erzeugen, Ereignisse mit Varianten, Musik in Ebenen nach Spiellage, Mischpult, Probelauf, Lizenzen.
/// Ganze Lieder macht „Trendo Musik“, einzelne Aufnahmen schneidet „Audio bearbeiten“. Kern: <see cref="SpielKlang"/>; Ansichten: MainWindow.SpielklangAnsicht.cs.</summary>
public partial class MainWindow
{
    public const string KlangKey = "spielklang-programm";
    public const string KlangStudio = "STUDIO-GAMEAUDIO-01";
    static readonly (string Id, string Name)[] SkAnsichten = [("klaenge", "Klänge"), ("ereignisse", "Ereignisse"), ("musik", "Musik"), ("mischpult", "Mischpult"), ("probelauf", "Probelauf"), ("lizenzen", "Lizenzen")];

    private void InitSpielklang() => RegisterProgram(FachTabs, SkSpec(), "spiel-sound", "spielsound", "soundeffekt", "soundeffekte", "sfx", "spielmusik", "adaptive musik", "schritte sound", "münze sound", "fmod", "wwise", "sfxr", "lautheit spiel");

    // ---------------- Zustand ----------------

    readonly Dictionary<string, int> _skOktave = [], _skLage = []; readonly Dictionary<string, (int Z, int S, int L)> _skMarke = []; readonly Dictionary<string, KlangMotor.Ergebnis> _skErgebnis = []; readonly HashSet<string> _skAn = [];
    WinAudio? _skTon; KlangMotor? _skMotor; string _skMotorDok = ""; DispatcherTimer? _skUhr; MicRecorder? _skAufnahme; string _skAufnahmeDok = ""; TextBlock? _skLiveText, _skRecText;
    /// <summary>Tests: nimmt die Tonquelle entgegen, statt sie abzuspielen.</summary>
    public Action<IPcmSource>? SkTonOverride { get; set; }
    public KlangMotor? SkMotor => _skMotor;
    public KlangMotor.Ergebnis? SkErgebnis(ProgramDocument d) => _skErgebnis.GetValueOrDefault(d.Id);

    public static KlangBuch SkBuch(ProgramDocument d) => SpielKlang.Lesen(d.Data);
    static T SkAendern<T>(ProgramDocument d, string label, Func<KlangBuch, T> f) { var b = SkBuch(d); var r = f(b); if (SpielKlang.Problem(b) is { } p) throw new ArgumentException(p); GeldSetzen(d, label, SpielKlang.Json(b)); return r; }
    static void SkTun(ProgramDocument d, string label, Action<KlangBuch> f) => SkAendern(d, label, b => { f(b); return 0; });
    static void SkKlang(ProgramDocument d, string label, Action<KlangDef> f) => SkTun(d, label, b => f(SkDa(SpielKlang.AktiverKlang(b))));
    static void SkEreignis(ProgramDocument d, string label, Action<KlangEreignis> f) => SkTun(d, label, b => f(SpielKlang.AktivesEreignis(b) ?? throw new InvalidOperationException("Leg zuerst ein Ereignis an.")));
    static void SkAbschnitt(ProgramDocument d, string label, Action<KlangAbschnitt> f) => SkTun(d, label, b => f(SkDa(SpielKlang.AktiverAbschnitt(b))));
    static void SkSpur(ProgramDocument d, string label, Action<KlangSpur> f) => SkTun(d, label, b => f(SkDa(SpielKlang.AktiveSpur(b))));
    static KlangDef SkDa(KlangDef? k) => k ?? throw new InvalidOperationException("Leg zuerst einen Klang an.");
    static KlangAbschnitt SkDa(KlangAbschnitt? a) => a ?? throw new InvalidOperationException("Leg zuerst einen Musikabschnitt an.");
    static KlangSpur SkDa(KlangSpur? s) => s ?? throw new InvalidOperationException("Leg zuerst eine Spur an.");
    public void SkZeige(ProgramDocument d, string ansicht) => SkTun(d, "Ansicht", b => b.Ansicht = ansicht);

    // ---------------- Befehle ----------------

    public void SkNeu(ProgramDocument d, string art)
    {
        var k = SkAendern(d, "Klang erzeugt", b => { b.Ansicht = "klaenge"; return SpielKlang.NeuerKlang(b, art); });
        _progMsg[KlangKey] = $"„{k.Name}“ erzeugt. Stell ihn mit den Reglern ein oder würfle neu."; HausFokus("sk-r-ton");
    }

    void SkVarianten(ProgramDocument d)
    {
        var (k, e) = SkAendern(d, "Varianten", b =>
        {
            var k = SkDa(SpielKlang.AktiverKlang(b)); var neu = SpielKlang.Varianten(b, k, 4, k.Saat); var e = b.Ereignisse.FirstOrDefault(x => x.Varianten.Any(v => v.Klang == k.Id) && x.Varianten.Count <= 28);
            e?.Varianten.AddRange(neu.Select(n => new KlangVariante { Klang = n.Id })); return (k, e);
        });
        _progMsg[KlangKey] = $"4 Varianten von „{k.Name}“ angelegt" + (e is null ? "." : $" und dem Ereignis „{e.Name}“ zugeordnet.");
    }

    void SkKlangWeg(ProgramDocument d)
    {
        var n = SkAendern(d, "Klang entfernt", b => { var k = SkDa(SpielKlang.AktiverKlang(b)); SpielKlang.KlangWeg(b, k.Id); return k.Name; }); _progMsg[KlangKey] = $"„{n}“ entfernt. Strg+Z holt ihn zurück.";
    }

    void SkNeuesEreignis(ProgramDocument d)
    {
        var e = SkAendern(d, "Ereignis angelegt", b => { b.Ansicht = "ereignisse"; var k = SkDa(SpielKlang.AktiverKlang(b)); return SpielKlang.NeuesEreignis(b, k.Name, k.Schleife ? "umgebung" : "effekte", [k.Id]); });
        _progMsg[KlangKey] = $"Ereignis „{e.Name}“ angelegt. Das Spiel löst es unter diesem Namen aus."; HausFokus("sk-e-name");
    }

    void SkEreignisWeg(ProgramDocument d)
    {
        var n = SkAendern(d, "Ereignis entfernt", b => { var e = SpielKlang.AktivesEreignis(b) ?? throw new InvalidOperationException("Es gibt kein Ereignis."); SpielKlang.EreignisWeg(b, e.Id); return e.Name; }); _progMsg[KlangKey] = $"Ereignis „{n}“ entfernt. Strg+Z holt es zurück.";
    }

    void SkNeuerAbschnitt(ProgramDocument d, bool kopie)
    {
        var n = SkAendern(d, "Abschnitt angelegt", b =>
        {
            var m = b.Musik; b.Ansicht = "musik"; if (m.Abschnitte.Count >= SpielKlang.MaxAbschnitte) throw new InvalidOperationException($"Höchstens {SpielKlang.MaxAbschnitte} Abschnitte.");
            if (m.Spuren.Count == 0) { m.Spuren.Add(new() { Name = "Melodie", Instrument = "zupf" }); m.Spuren.Add(new() { Name = "Schlagzeug", Instrument = "schlagzeug", AbLage = 50 }); }
            var a = kopie ? BizJson.Clone(SkDa(SpielKlang.AktiverAbschnitt(b))) : new KlangAbschnitt(); a.Id = BizJson.NewId("a"); a.Name = SpielKlang.FreierName(m.Abschnitte.Select(x => x.Name), a.Name);
            a.AbLage = m.Abschnitte.Count == 0 ? 0 : Math.Min(100, m.Abschnitte.Max(x => x.AbLage) + 25); m.Abschnitte.Add(a); b.AktivAbschnitt = a.Id; return a;
        });
        _progMsg[KlangKey] = $"„{n.Name}“ angelegt, zu hören ab Lage {n.AbLage}."; HausFokus("sk-raster");
    }
    void SkAbschnittWeg(ProgramDocument d) => SkTun(d, "Abschnitt entfernt", b => { b.Musik.Abschnitte.Remove(SkDa(SpielKlang.AktiverAbschnitt(b))); b.AktivAbschnitt = ""; });
    void SkNeueSpur(ProgramDocument d) => SkTun(d, "Spur angelegt", b =>
    {
        b.Ansicht = "musik"; if (b.Musik.Abschnitte.Count == 0) throw new InvalidOperationException("Leg zuerst einen Musikabschnitt an."); if (b.Musik.Spuren.Count >= SpielKlang.MaxSpuren) throw new InvalidOperationException($"Höchstens {SpielKlang.MaxSpuren} Spuren.");
        var s = new KlangSpur { Name = SpielKlang.FreierName(b.Musik.Spuren.Select(x => x.Name), "Bass") }; b.Musik.Spuren.Add(s); b.AktivSpur = s.Id;
    });
    void SkSpurWeg(ProgramDocument d) => SkTun(d, "Spur entfernt", b => { var s = SkDa(SpielKlang.AktiveSpur(b)); if (b.Musik.Spuren.Count == 1 && b.Musik.Abschnitte.Count > 0) throw new InvalidOperationException("Die letzte Spur bleibt, solange es Abschnitte gibt."); SpielKlang.SpurWeg(b, s.Id); });

    // ---------------- Aufnahmen und Dateien ----------------

    /// <summary>WAV und MP3 liest Trendo selbst; OGG und FLAC wandelt FFmpeg im Hintergrund in eine WAV im Arbeitsordner.</summary>
    public Task SkEinlesen(ProgramDocument d, IReadOnlyList<string> dateien) => DdArbeit(d, KlangKey, dateien.Count == 1 ? "Die Aufnahme wird gelesen …" : "Die Aufnahmen werden gelesen …", async ct => { var m = ""; foreach (var f in dateien) m = await SkEinlesen(d, f, ct); return dateien.Count == 1 ? m : $"{dateien.Count} Aufnahmen eingelesen. Trag die Lizenzen ein, sonst kommen die Klänge in keinen Export."; }, true);
    async Task<string> SkEinlesen(ProgramDocument d, string file, CancellationToken ct)
    {
        if (SichererPfad.Grund(file, null, out var voll) is { } g) throw new InvalidOperationException(g);
        var ext = Path.GetExtension(voll).ToLowerInvariant(); if (!KlangErzeuger.AufnahmeEndungen.Contains(ext)) throw new InvalidOperationException("Trendo liest hier WAV, MP3, OGG und FLAC.");
        if (!File.Exists(voll) || new FileInfo(voll).Length > KlangErzeuger.MaxDatei) throw new InvalidOperationException("Die Datei fehlt oder ist größer als 100 MB.");
        var q = voll;
        if (ext is ".ogg" or ".flac")
        {
            var ff = FfmpegPath ?? throw new InvalidOperationException("Für OGG und FLAC braucht Trendo FFmpeg. Richte es unter „Programme“ ein oder nimm eine WAV-Datei."); q = SkAblage(Path.GetFileNameWithoutExtension(voll));
            var r = await Cli.RunStreamAsync(ff, ["-hide_banner", "-loglevel", "error", "-xerror", "-y", "-protocol_whitelist", "file", "-i", voll, "-t", "600", "-map_metadata", "-1", "-c:a", "pcm_s16le", q], null, null, ct, 120000); if (!r.Ok || !File.Exists(q) || ct.IsCancellationRequested) { SkTeilWeg(q); ct.ThrowIfCancellationRequested(); throw new InvalidOperationException($"„{Path.GetFileName(voll)}“ ist keine lesbare Tondatei oder unvollständig."); }
        }
        var g0 = await Task.Run(() => KlangErzeuger.Pruefen(q), ct); ct.ThrowIfCancellationRequested();
        var k = SkAendern(d, "Aufnahme eingelesen", b => { b.Ansicht = "lizenzen"; return KlangErzeuger.AusDatei(b, q, Path.GetFileNameWithoutExtension(voll), g0); });
        return $"„{k.Name}“ eingelesen. Trag die Lizenz ein, sonst kommt der Klang in keinen Export.";
    }

    static void SkTeilWeg(string f) { try { File.Delete(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { /* eigene Teildatei, noch in Benutzung */ } }
    string SkAblage(string name)
    {
        var o = Path.Combine(WorkFolder("Medien"), "Spielklang"); Directory.CreateDirectory(o); var n = string.Concat(name.Select(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' ? c : '_')).Trim(); if (n.Length is 0 or > 60) n = "Aufnahme";
        var f = Path.Combine(o, n + ".wav"); for (var i = 2; File.Exists(f); i++) f = Path.Combine(o, $"{n} {i}.wav"); return f;
    }

    async Task SkPick(ProgramDocument d) { if (NurPersonSperre(KlangKey, "Aufnahme einlesen")) return; if (await PickMediaFile("sk-datei", "Klang", [.. KlangErzeuger.AufnahmeEndungen.Select(e => "*" + e)]) is { } f) await SkEinlesen(d, [f]); }
    async Task SkPickMidi(ProgramDocument d) { if (NurPersonSperre(KlangKey, "MIDI einlesen")) return; if (await PickMediaFile("sk-midi", "MIDI-Datei", ["*.mid", "*.midi"]) is { } f) ProgramRun(KlangKey, () => SkMidi(d, f)); }
    public void SkMidi(ProgramDocument d, string f)
    {
        var by = GtBytesDatei(f, [".mid", ".midi"], 2_000_000); var (a, weg) = SkAendern(d, "MIDI eingelesen", b => { b.Ansicht = "musik"; return KlangNoten.MidiEinlesen(b, by, Path.GetFileNameWithoutExtension(f), SkDa(SpielKlang.AktiveSpur(b)).Id); });
        _progMsg[KlangKey] = $"„{a.Name}“ als neuer Abschnitt angelegt" + (weg == 0 ? "." : $", {(weg == 1 ? "1 Note passt" : weg + " Noten passen")} nicht ins Raster.");
    }

    /// <summary>Mikrofon starten oder beenden. Nur die Person löst das aus.</summary>
    public void SkAufnehmen(ProgramDocument d)
    {
        if (NurPersonSperre(KlangKey, "Aufnehmen oder Aufnahme beenden")) return;
        if (AssistQuiet > 0) throw new InvalidOperationException("Das Mikrofon startet nur die Person.");
        if (_skAufnahme is not null) { SkAufnahmeEnde(); return; }
        var ff = FfmpegPath ?? throw new InvalidOperationException("Zum Aufnehmen braucht Trendo FFmpeg. Richte es unter „Programme“ mit einem Klick ein."); string[] ein;
        if (MicInputOverride is { } o) ein = o();
        else if (_opt.Isolated) throw new InvalidOperationException("Testmodus: es wird nichts aufgenommen.");
        else if (DesktopCapture.Devices(ff).Microphones.FirstOrDefault() is { } mic) ein = MicRecorder.DshowInput(mic.Id);
        else throw new InvalidOperationException("Kein Mikrofon gefunden. Schließ eines an und versuch es noch einmal.");
        SkStopp(); _skAufnahme = MicRecorder.Start(ff, ["-t", SkAufnahmeMax.ToString(CultureInfo.InvariantCulture), .. ein], SkAblage("Aufnahme")); _skAufnahmeDok = d.Id; _progMsg[KlangKey] = $"Aufnahme läuft, höchstens {SkAufnahmeMax / 60} Minuten. „Aufnahme beenden“ legt sie als Klang ab. Beim Verlassen der Seite endet sie."; SkUhrAn();
    }
    /// <summary>Längste Aufnahme in Sekunden. FFmpeg hört dann von selbst auf.</summary>
    public int SkAufnahmeMax { get; set; } = 600;
    public bool SkNimmtAuf => _skAufnahme is not null;
    /// <summary>Beendet das Mikrofon und legt die Aufnahme in das Dokument, in dem sie begann, nie in ein anderes.</summary>
    void SkAufnahmeEnde()
    {
        if (_skAufnahme is not { } r) return; _skAufnahme = null; var wav = r.Stop(); var sek = r.Seconds; var err = r.Errors; r.Dispose(); if (wav is null || sek < 0.05) throw new InvalidOperationException("Es kam kein Ton an." + (err.Length > 0 ? " " + Short(err) : ""));
        var ziel = ProgramDocs(KlangKey).FirstOrDefault(x => x.Id == _skAufnahmeDok) ?? throw new InvalidOperationException($"Das Dokument zur Aufnahme ist nicht mehr offen. Die Datei „{Path.GetFileName(wav)}“ liegt im Ordner „Spielklang“ bei deinen Medien."); var k = SkAendern(ziel, "Aufnahme", b => { b.Ansicht = "klaenge"; var k = KlangErzeuger.AusDatei(b, wav, "Aufnahme"); k.Lizenz = "eigen"; return k; });
        _progMsg[KlangKey] = $"„{k.Name}“ aufgenommen, {HausText(Math.Round(sek, 1))} Sekunden.";
    }
    /// <summary>Dokument oder Trendo schließt: Mikrofon aus. Die Datei bleibt im Ordner „Spielklang“ liegen.</summary>
    void SkAufnahmeWeg() { var r = _skAufnahme!; _skAufnahme = null; var w = r.Stop(3000); r.Dispose(); _progMsg[KlangKey] = "Das Mikrofon ist aus." + (w is null ? "" : $" Die Aufnahme „{Path.GetFileName(w)}“ liegt im Ordner „Spielklang“ bei deinen Medien."); }
    /// <summary>T-0824m: Jeder Seitenwechsel läuft hier durch (<see cref="CurrentView"/>) und schaltet das Mikrofon sofort aus. Wechselt Claude die Seite, hört FFmpeg auch sofort auf;
    /// ins Dokument kommt die Aufnahme dann erst nach Claudes Schritt (<see cref="SkTick"/>), sonst zählte sie als Änderung von Claude.</summary>
    void SkSeiteWeg() { if (_skAufnahme is not { } r || CurrentView == KlangKey) return; if (KiActing) { r.Stop(); SkUhrAn(); } else DdErgebnis(KlangKey, SkAufnahmeEnde); }
    void SkUhrAn() { _skUhr ??= new(TimeSpan.FromMilliseconds(200), DispatcherPriority.Background, (_, _) => SkTick()); _skUhr.Start(); }

    // ---------------- Abspielen ----------------

    void SkSpiele(IPcmSource q)
    {
        if (SkTonOverride is { } o) { o(q); return; }
        if (_opt.Isolated) throw new InvalidOperationException("Testmodus: es wird kein Ton abgespielt.");
        if (_skTon is null) { _skTon = new WinAudio(); Closed += (_, _) => SkZu(); }
        try { _skTon.Load(q); } catch (AudioBlockedException e) { throw new InvalidOperationException(e.Message, e); }
    }
    void SkZu() { SkStopp(); _skTon?.Dispose(); _skTon = null; }
    /// <summary>Ton aus. Solange das Mikrofon läuft, bleibt die Uhr an: Sie ist der zweite Riegel, der es ausschaltet.</summary>
    public void SkStopp() { if (_skAufnahme is null) _skUhr?.Stop(); _skTon?.Stop(); _skMotor = null; _skMotorDok = ""; SkHoert = false; _skAn.Clear(); }
    /// <summary>„Anhören“ läuft, bis „Ton aus“, ein neuer Ton oder das Verlassen der Seite es beendet.</summary>
    public bool SkHoert { get; private set; }

    public void SkAnhoeren(ProgramDocument d)
    {
        var k = SkDa(SpielKlang.AktiverKlang(SkBuch(d))); var a = KlangErzeuger.Rechnen(k); SkStopp(); if (k.Schleife) a = new(a.Rate, [.. a.Data.Select(c => (float[])[.. c, .. c])]);
        SkSpiele(PcmSource.Aus(a)); SkHoert = true; SkUhrAn(); _progMsg[KlangKey] = k.Schleife ? $"„{k.Name}“ läuft zweimal, damit du die Naht hörst." : $"„{k.Name}“ wird abgespielt.";
    }

    /// <summary>Live-Probelauf starten oder beenden. Das Vorrechnen läuft im Hintergrund.</summary>
    public async Task SkLive(ProgramDocument d)
    {
        if (_skMotor is not null) { SkStopp(); _progMsg[KlangKey] = "Probelauf beendet."; Show(KlangKey); return; }
        var b = SkBuch(d); _progMsg[KlangKey] = "Klänge werden vorbereitet …"; Show(KlangKey); KlangMotor m;
        try { m = await Task.Run(() => new KlangMotor(b, b.Saat)); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { DdErgebnis(KlangKey, () => throw e); return; }
        if (CurrentView != KlangKey || _ddZu || !ProgramDocs(KlangKey).Contains(d)) { _progMsg[KlangKey] = "Der Probelauf wurde nicht gestartet, weil du die Seite verlassen hast."; DdNachher(KlangKey); return; }
        ProgramRun(KlangKey, () => { SkStopp(); m.Lage = _skLage.GetValueOrDefault(d.Id); SkSpiele(m); _skMotor = m; _skMotorDok = d.Id; _progMsg[KlangKey] = "Probelauf läuft. Zieh den Lage-Regler und löse Ereignisse aus."; });
        if (_skMotor is not null) SkUhrAn();
    }

    public void SkTick()
    {
        if (_skAufnahme is { } r && !KiActing && (CurrentView != KlangKey || !r.Running || r.Seconds >= SkAufnahmeMax)) DdErgebnis(KlangKey, SkAufnahmeEnde); // Seite verlassen oder Höchstdauer: Mikrofon aus
        if (CurrentView != KlangKey) { SkStopp(); return; } // Programm verlassen: Ton aus
        if (_skAufnahme is { } q && _skRecText is { } zeit) zeit.Text = SkAufnahmeText(q);
        if (_skMotor is not { } m) { if (_skAufnahme is null && !SkHoert) _skUhr?.Stop(); return; }
        if (_skLiveText is { } t) t.Text = SkLiveText(m);
    }
    static string SkAufnahmeText(MicRecorder r) => $"Mikrofon an. Aufnahme läuft seit {TimeSpan.FromSeconds(r.Seconds):m\\:ss}.";
    static string SkLiveText(KlangMotor m) => (m.Abschnitt.Length > 0 ? $"Musik: {m.Abschnitt} · " : "") + (m.AktiveStimmen == 1 ? "1 Stimme" : m.AktiveStimmen + " Stimmen") + string.Concat(m.Protokoll.TakeLast(4).Reverse().Select(p => "\n" + HausText(Math.Round(p.Zeit, 1)) + " s  " + p.Text));

    void SkLos(KlangBuch b, KlangEreignis e)
    {
        var m = _skMotor ?? throw new InvalidOperationException("Starte zuerst den Probelauf."); var schleife = e.Varianten.Any(v => SpielKlang.Klang(b, v.Klang)!.Schleife);
        if (schleife && _skAn.Remove(e.Id)) m.Stopp(e.Id); else if (m.Start(e.Id) && schleife) _skAn.Add(e.Id);
    }

    public async Task SkRechnen(ProgramDocument d)
    {
        SkZeige(d, "probelauf"); var b = SkBuch(d); _progMsg[KlangKey] = "Probelauf wird gerechnet …"; Show(KlangKey);
        try { var e = await Task.Run(() => KlangMotor.Probelauf(b)); DdErgebnis(KlangKey, () => { _skErgebnis[d.Id] = e; _progMsg[KlangKey] = $"Gerechnet: {SkDb(e.Lufs)} LUFS, Spitze {SkDb(e.Spitze)} dBTP."; }); }
        catch (Exception e) when (e is InvalidOperationException or IOException or ArgumentException) { DdErgebnis(KlangKey, () => throw e); }
    }
    static string SkDb(double v) => double.IsFinite(v) ? HausText(Math.Round(v, 1)).Replace("-", "−") : "unter −70";

    public void SkAngleichen(ProgramDocument d)
    {
        var (n, knapp) = SkAendern(d, "Lautheit angeglichen", b =>
        {
            b.Ansicht = "mischpult"; SkDa(SpielKlang.AktiverKlang(b)); var knapp = new List<string>(); foreach (var k in b.Klaenge) { var f = KlangErzeuger.Angleichen(k, b.ZielLufs); if (f > 0.1) knapp.Add($"{k.Name} ({HausText(Math.Round(f, 1))} LU)"); } return (b.Klaenge.Count, knapp);
        });
        _progMsg[KlangKey] = (n == 1 ? "1 Klang" : n + " Klänge") + " angeglichen." + (knapp.Count == 0 ? "" : $" Leiser als das Ziel, weil sonst die Spitze über −1 dBTP läge: {string.Join(", ", knapp.Take(4))}{(knapp.Count > 4 ? " …" : "")}.");
    }

    // ---------------- KI-Fachaktion ----------------

    ProgramKiAction SkKiKlang => new(new AssistAction("klang.anlegen", "Neue Klänge mit Ereignis anlegen", ["klang", "klänge", "sound", "geräusch", "schritte", "münze", "sprung", "tür", "wind", "motor", "treffer", "ereignis", "anlegen", "mach"],
        [new AssistParam("name", "Name des Ereignisses"), new AssistParam("art", "Klangart: " + string.Join(", ", KlangErzeuger.Arten.Select(a => a.Id))), new AssistParam("sorte", "Sorte, zum Beispiel holz, stein, kies, gras, schnee, metall, dumpf, knarren, zu, klopfen", Required: false, Default: ""),
         new AssistParam("varianten", "Anzahl Varianten 1 bis 8", Required: false, Default: "3"), new AssistParam("tonhoehe", "Halbtöne −24 bis 24", Required: false, Default: "0")]),
        (d, a) =>
        {
            string W(string k) => (a.GetValueOrDefault(k) ?? "").Trim(); static string Kurz(string t) => t.Length > 40 ? t[..40] : t;
            double Z(string k, double std, double min, double max) => W(k).Length == 0 ? std : double.TryParse(W(k).Replace(',', '.').Replace('−', '-'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v >= min && v <= max ? v : throw new InvalidOperationException($"Die KI hat für „{k}“ keine passende Zahl geliefert. Nichts übernommen.");
            var b = SkBuch(d); var art = SkArtAus(W("art")) ?? throw new InvalidOperationException($"„{Kurz(W("art"))}“ ist keine bekannte Klangart. Nichts übernommen."); var ka = KlangErzeuger.Art(art); var so = W("sorte").ToLowerInvariant();
            var sorte = ka.Sorten.Length == 0 ? "" : so.Length == 0 ? ka.Sorten[0].Id : ka.Sorten.FirstOrDefault(s => so.Contains(s.Id) || s.Name.ToLowerInvariant() == so).Id ?? throw new InvalidOperationException($"Für {ka.Name} gibt es diese Sorte nicht. Möglich: {string.Join(", ", ka.Sorten.Select(s => s.Name))}. Nichts übernommen.");
            var n = (int)Z("varianten", 3, 1, 8); var ton = Z("tonhoehe", 0, -24, 24); var name = W("name").Length == 0 ? ka.Name : W("name"); if (name.Length > 50) name = name[..50];
            var k = SpielKlang.NeuerKlang(b, art, sorte, null, name); k.Ton = ton; var alle = new List<string> { k.Id }; if (n > 1) alle.AddRange(SpielKlang.Varianten(b, k, n - 1, k.Saat).Select(x => x.Id));
            var e = SpielKlang.NeuesEreignis(b, name, k.Schleife ? "umgebung" : art == "auswahl" ? "oberflaeche" : "effekte", alle); b.Ansicht = "ereignisse"; if (SpielKlang.Problem(b) is { } p) throw new InvalidOperationException(p + " Nichts übernommen.");
            GeldSetzen(d, "Klänge von der KI", SpielKlang.Json(b)); _progMsg[KlangKey] = $"KI: Ereignis „{e.Name}“ mit {(n == 1 ? "1 Klang" : n + " Klängen")} angelegt. Hör es dir an und stell es nach.";
        }, (_, _) => []) { MakesFile = false, OnApplyNote = "Erst bei „Ja, behalten“ kommen die Klänge dazu. Ein Rückgängig-Schritt nimmt sie wieder heraus." };

    static string? SkArtAus(string t)
    {
        var s = t.ToLowerInvariant(); if (s.StartsWith("sk-neu-", StringComparison.Ordinal)) s = s[7..]; if (KlangErzeuger.Arten.FirstOrDefault(a => a.Id == s || a.Name.ToLowerInvariant() == s) is { } x) return x.Id; // kleine Modelle nehmen gern die Befehlsnamen
        return s switch { "schritt" or "fußschritte" or "fussschritte" => "schritte", "tür" or "door" => "tuer", "münze" or "coin" => "muenze", "jump" or "springen" => "sprung", "hit" or "schlag" => "treffer", "klick" or "menü" => "auswahl", "schuss" => "laser", "power-up" => "powerup", _ => null };
    }

    /// <summary>Nach jeder KI-Änderung: Es dürfen nur erzeugte Klänge und Ereignisse dazukommen.</summary>
    public static string? SkKiCheck(JsonObject vorher, JsonObject nachher)
    {
        var a = SpielKlang.Lesen(vorher); var b = SpielKlang.Lesen(nachher); var alt = a.Klaenge.Select(k => k.Id).Concat(a.Ereignisse.Select(e => e.Id)).ToHashSet(); if (b.Klaenge.Any(k => !alt.Contains(k.Id) && k.Art == "datei")) return "Aufnahmen liest nur die Person ein.";
        b.Klaenge.RemoveAll(k => !alt.Contains(k.Id)); b.Ereignisse.RemoveAll(e => !alt.Contains(e.Id)); (b.Ansicht, b.AktivKlang, b.AktivEreignis) = (a.Ansicht, a.AktivKlang, a.AktivEreignis);
        return SpielKlang.Json(a).ToJsonString() == SpielKlang.Json(b).ToJsonString() ? null : "Die KI darf in „Spiel-Sound & Musik“ nur neue Klänge und Ereignisse anlegen. Vorhandenes bleibt.";
    }

    /// <summary>Sicht für KI-Dienste: ohne Notiz, Dateipfade, Urheber, Quellen und ohne Namen, die aus Dateien stammen können (Aufnahmen, Ereignisse, MIDI-Abschnitte).</summary>
    public static JsonObject SkKiSicht(JsonObject d)
    {
        var b = SpielKlang.Lesen(d); b.Notiz = ""; foreach (var (k, i) in b.Klaenge.Select((k, i) => (k, i))) { k.Datei = k.Sha = k.Urheber = k.Quelle = k.Abruf = ""; if (k.Art == "datei") k.Name = $"Aufnahme {i + 1}"; }
        foreach (var (e, i) in b.Ereignisse.Select((e, i) => (e, i))) e.Name = $"Ereignis {i + 1}" + (SpielKlang.Klang(b, e.Varianten.FirstOrDefault()?.Klang ?? "") is { Art: not "datei" } k ? ", " + KlangErzeuger.Art(k.Art).Name : "");
        foreach (var (a, i) in b.Musik.Abschnitte.Select((a, i) => (a, i))) a.Name = $"Abschnitt {i + 1}";
        return SpielKlang.Json(b);
    }

    // ---------------- Programm ----------------

    string SkPaket(ProgramDocument d, string f, string ziel, bool ogg)
    {
        Func<byte[], int, byte[]>? o = null; if (ogg) { var ff = FfmpegPath ?? throw new InvalidOperationException("Für OGG braucht Trendo FFmpeg. Richte es unter „Programme“ ein oder nimm das Paket mit WAV."); o = (w, l) => SpielklangPaket.OggAus(ff, w, l); }
        var dateien = SpielklangPaket.Dateien(SkBuch(d), d.Title, ziel, o); return RzAtomic(f, t => { File.Delete(t); SpielklangPaket.Zip(dateien, t); SpielklangPaket.Lesen(t); });
    }
    static ProgramExport SkSpaeter(string id, string label, string ext, Func<ProgramDocument, string, string> f) => new(id, label, ext, f) { WriteAsync = (d, x) => Task.Run(() => f(d, x)) };
    /// <summary>Jeder Export bekommt einen eigenen Dateinamen („Titel – Druckbogen.pdf“), damit sich zwei PDF- oder ZIP-Exporte nicht überschreiben. <paramref name="name"/> nennt bei Exporten eines gewählten Stücks dessen Namen.</summary>
    static List<ProgramExport> SkEigeneNamen(IEnumerable<ProgramExport> l, Func<ProgramDocument, string, string?> name) => [.. l.Select(e =>
    {
        string Ziel(ProgramDocument d, string f)
        {
            string? n; try { n = name(d, e.Name); } catch (Exception x) when (x is InvalidOperationException or ArgumentException) { n = null; } var art = e.Label.Split(" (")[0]; var z = string.Concat((n is { Length: > 0 } ? n : art).Select(c => c < ' ' || "<>:\"/\\|?*".Contains(c) ? '_' : c)).Trim(' ', '.');
            return Path.Combine(Path.GetDirectoryName(f) ?? "", $"{Path.GetFileNameWithoutExtension(f)} – {(z.Length > 60 ? z[..60].TrimEnd(' ', '.') : z.Length == 0 ? art : z)}{e.Extension}");
        }
        return e with { Write = (d, f) => e.Write(d, Ziel(d, f)), WriteAsync = e.WriteAsync is { } a ? (d, f) => a(d, Ziel(d, f)) : null, Targets = (d, f) => e.TargetsFor(d, Ziel(d, f)) };
    })];
    /// <summary>T-0824m: Dateiname für ein gewähltes Stück. Heißen zwei Stücke gleich (Dateinamen unterscheiden weder Groß/Klein noch Sonderzeichen), kommt ein Teil der Kennung dazu.</summary>
    static string? SkStueck(string vor, string? id, IEnumerable<(string Id, string Name)> alle)
    {
        static string Kurz(string n) { var s = string.Concat(n.Select(c => c < ' ' || "<>:\"/\\|?*".Contains(c) ? '_' : c)).Trim(' ', '.').ToLowerInvariant(); return s.Length > 36 ? s[..36] : s; }
        var l = alle.ToList(); var i = l.FindIndex(x => x.Id == id); if (i < 0) return null; var n = l[i].Name;
        return l.Where((x, k) => k != i && Kurz(x.Name) == Kurz(n)).Any() ? $"{vor}{(n.Length > 36 ? n[..36] : n).Trim(' ', '.')} {(l[i].Id.Length > 8 ? l[i].Id[^8..] : l[i].Id)}" : vor + n;
    }
    static void SkLizenzPruefen(KlangDef k) { if (SpielKlang.LizenzFehlt(k) is { } l) throw new InvalidOperationException($"„{k.Name}“: {l}. Trag das unter „Lizenzen“ ein, dann geht der Export."); }
    static KlangDef SkOffen(ProgramDocument d) { var k = SkDa(SpielKlang.AktiverKlang(SkBuch(d))); SkLizenzPruefen(k); return k; }

    ProgramSpec SkSpec() => new(KlangKey, KlangStudio, "Spiel-Sound & Musik")
    {
        Sentence = "Geräusche für Spiele erzeugen, Musik bauen, die der Spiellage folgt, und alles fertig gemischt an die Engine geben.", Folder = "Spielklang", ScrollWorkspace = true,
        GroupLevels = new() { ["Erzeugen"] = 0, ["Klang"] = 0, ["Ereignis"] = 0, ["Musik"] = 0, ["Ansehen"] = 0 }, SimplePrefer = ["sk-neu-sprung", "sk-neu-schritte", "sk-ereignis", "sk-abschnitt", "sk-probelauf"],
        Templates =
        [
            new("leer", "Neues Klangprojekt", "Leer, du erzeugst den ersten Klang", () => SpielKlang.Json(new KlangBuch())),
            new("beispiel", "Beispiel: Abenteuerspiel", "Schritte, Münze, Wind und Musik in drei Stufen", () => SpielKlang.Json(SpielKlang.BeispielBuch())),
        ],
        Ribbon =
        [
            ("Erzeugen", [.. KlangErzeuger.Arten.Select(a => new ProgramCmd("sk-neu-" + a.Id, a.Name, d => SkNeu(d, a.Id), Level: a.Id is "sprung" or "muenze" or "treffer" or "schritte" or "wind" or "tuer" or "motor" ? 0 : 1) { NoKi = true })]),
            ("Klang", [
                new ProgramCmd("sk-anhoeren", "Anhören", d => SkAnhoeren(d), Tip: "Gewählten Klang abspielen (F5)") { NoKi = true },
                new ProgramCmd("sk-varianten", "4 Varianten", d => SkVarianten(d), Tip: "Vier leicht andere Geschwister mit fester Saat") { NoKi = true },
                new ProgramCmd("sk-datei", "Aufnahme einlesen …", d => _ = SkPick(d), Tip: "WAV, MP3, OGG oder FLAC") { NurPerson = true },
                new ProgramCmd("sk-aufnehmen", "Aufnehmen oder Aufnahme beenden", d => SkAufnehmen(d), Level: 1, Tip: "Mikrofon dieses PCs") { NoKi = true, NurPerson = true },
                new ProgramCmd("sk-weg", "Klang entfernen", d => SkKlangWeg(d), Level: 1) { NoKi = true },
            ]),
            ("Ereignis", [
                new ProgramCmd("sk-ereignis", "Ereignis anlegen", d => SkNeuesEreignis(d), Tip: "Macht den gewählten Klang im Spiel auslösbar") { NoKi = true },
                new ProgramCmd("sk-ereignis-weg", "Ereignis entfernen", d => SkEreignisWeg(d), Level: 1) { NoKi = true },
            ]),
            ("Musik", [
                new ProgramCmd("sk-abschnitt", "Abschnitt anlegen", d => SkNeuerAbschnitt(d, false)) { NoKi = true },
                new ProgramCmd("sk-abschnitt-kopie", "Abschnitt verdoppeln", d => SkNeuerAbschnitt(d, true), Level: 1) { NoKi = true },
                new ProgramCmd("sk-abschnitt-weg", "Abschnitt entfernen", d => SkAbschnittWeg(d), Level: 1) { NoKi = true },
                new ProgramCmd("sk-spur", "Spur anlegen", d => SkNeueSpur(d)) { NoKi = true },
                new ProgramCmd("sk-spur-weg", "Spur entfernen", d => SkSpurWeg(d), Level: 1) { NoKi = true },
                new ProgramCmd("sk-midi", "MIDI einlesen …", d => _ = SkPickMidi(d), Level: 1, Tip: "Als neuer Abschnitt auf der gewählten Spur") { NurPerson = true },
            ]),
            ("Ansehen", [
                .. SkAnsichten.Select(a => new ProgramCmd("sk-" + a.Id, a.Name, d => SkZeige(d, a.Id)) { NoKi = true }),
                new ProgramCmd("sk-angleichen", "Lautheit angleichen", d => SkAngleichen(d), Level: 1) { NoKi = true },
                new ProgramCmd("sk-rechnen", "Probelauf durchrechnen", d => _ = SkRechnen(d)) { NoKi = true },
            ]),
        ],
        MainStep = d => { var b = SkBuch(d); return b.Klaenge.Count == 0 ? "sk-neu-sprung" : b.Ereignisse.Count == 0 ? "sk-ereignis" : b.Musik.Abschnitte.Count == 0 ? "sk-abschnitt" : b.Ansicht == "probelauf" ? "sk-rechnen" : "sk-probelauf"; },
        Exports = SkEigeneNamen(
        [
            SkSpaeter("paket", "Klangpaket mit WAV (ZIP)", ".zip", (d, f) => SkPaket(d, f, "", false)), SkSpaeter("ogg-paket", "Klangpaket mit WAV und OGG (ZIP)", ".zip", (d, f) => SkPaket(d, f, "", true)),
            SkSpaeter("godot", "Für Godot (ZIP)", ".zip", (d, f) => SkPaket(d, f, "godot", false)), SkSpaeter("unreal", "Für Unreal (ZIP)", ".zip", (d, f) => SkPaket(d, f, "unreal", false)),
            new("wav", "Gewählter Klang (WAV)", ".wav", (d, f) => { var k = SkOffen(d); return RzAtomic(f, t => File.WriteAllBytes(t, SpielklangPaket.Wav(KlangErzeuger.Rechnen(k), k.Schleife))); }),
            new("ogg", "Gewählter Klang (OGG)", ".ogg", (d, f) =>
            {
                var k = SkOffen(d); var a = KlangErzeuger.Rechnen(k); var o = SpielklangPaket.OggAus(FfmpegPath ?? throw new InvalidOperationException("Für OGG braucht Trendo FFmpeg. Richte es unter „Programme“ ein."), SpielklangPaket.Wav(a, false), k.Schleife ? a.Length : 0); return RzAtomic(f, t => File.WriteAllBytes(t, o));
            }),
            SkSpaeter("probelauf", "Probelauf (WAV)", ".wav", (d, f) => { var b = SkBuch(d); b.Klaenge.ForEach(SkLizenzPruefen); var e = KlangMotor.Probelauf(b); return RzAtomic(f, t => File.WriteAllBytes(t, SpielklangPaket.Wav(e.Ton, false))); }),
            new("midi", "Gewählte Spur (MIDI)", ".mid", (d, f) => { var b = SkBuch(d); var m = KlangNoten.Midi(b.Musik, SkDa(SpielKlang.AktiverAbschnitt(b)), SkDa(SpielKlang.AktiveSpur(b))); return RzAtomic(f, t => File.WriteAllBytes(t, m)); }),
            new("lizenzen", "Lizenzliste (CSV)", ".csv", (d, f) => { AtomicFile.WriteAllText(f, "﻿" + SpielKlang.LizenzCsv(SkBuch(d))); return f; }),
        ], (d, n) => { var b = SkBuch(d); return n is "wav" or "ogg" ? SkStueck("Klang ", SpielKlang.AktiverKlang(b)?.Id, b.Klaenge.Select(k => (k.Id, k.Name))) : n == "midi" && SpielKlang.AktiverAbschnitt(b) is { } ab ? SkStueck("Spur ", ab.Id + SpielKlang.AktiveSpur(b)?.Id, b.Musik.Abschnitte.SelectMany(x => b.Musik.Spuren.Select(s => (x.Id + s.Id, b.Musik.Abschnitte.Count == 1 ? s.Name : $"{s.Name} {x.Name}")))) : null; }),
        SimpleExports = 4, KiActions = [SkKiKlang], KiCheck = KiOderClaude(SkKiCheck, SkClaudeCheck), KiLocked = ["notiz"], KiView = SkKiSicht, KiNurSicht = true, KiDarfSichern = true, KiSichtExporte = ["midi"],
        KiHint = "In „Spiel-Sound & Musik“ legst du mit „klang.anlegen“ genau ein neues Ereignis mit Klängen an: name, art (" + string.Join(", ", KlangErzeuger.Arten.Select(a => a.Id)) + "), sorte (schritte: holz, stein, kies, gras, schnee; treffer: dumpf, holz, metall; tuer: knarren, zu, klopfen), varianten 1 bis 8, tonhoehe in Halbtönen. Dein Plan hat immer genau einen Schritt: „varianten“ ist die Anzahl der Klänge, vier Varianten heißt varianten 4 in einem Schritt, nicht vier Schritte. Das Ereignis entsteht dabei von selbst, nimm nie „dokument.setzen“. Vorhandenes änderst du nicht. Das Mikrofon startet die Person.",
        Menus = d => [new("Klang", [new("sk-key-hoeren", "Anhören", () => ProgramRun(KlangKey, () => SkAnhoeren(d)), "F5"), new("sk-key-stopp", "Ton aus", () => ProgramRun(KlangKey, () => { SkStopp(); _progMsg[KlangKey] = "Ton aus."; }), "Umschalt+F5")])],
        FirstStep = new("Ersten Klang erzeugen", "Erzeug einen Sprung und stell ihn mit den Reglern ein. Danach machst du ein Ereignis daraus.", d => SkNeu(d, "sprung"), d => SkBuch(d).Klaenge.Count == 0) { Befehl = "sk-neu-sprung" }, FirstStepStreifen = true,
        Workspace = SkWorkspace, DataCheck = d => SkBuch(d),
        Status = d =>
        {
            var b = SkBuch(d); var l = b.Klaenge.Count(k => SpielKlang.LizenzFehlt(k) is not null);
            return $"{(b.Klaenge.Count == 1 ? "1 Klang" : b.Klaenge.Count + " Klänge")} · {(b.Ereignisse.Count == 1 ? "1 Ereignis" : b.Ereignisse.Count + " Ereignisse")} · {(b.Musik.Abschnitte.Count == 1 ? "1 Abschnitt" : b.Musik.Abschnitte.Count + " Abschnitte")}" + (l == 0 ? "" : l == 1 ? " · 1 Lizenz fehlt" : $" · {l} Lizenzen fehlen");
        },
        Help = "Erzeug Klänge mit Reglern. Gleiche Saat ergibt immer denselben Klang. Ein Ereignis ist das, was dein Spiel auslöst: Es wählt eine Variante und ändert Tonhöhe und Lautstärke in deinen Grenzen. "
             + "Musik besteht aus Abschnitten und Spuren. Beide haben eine Schwelle „ab Lage“: 0 ist ruhig, 100 ist höchste Spannung. Wechsel kommen am Schlag, am Takt oder am Ende des Abschnitts. Im Raster setzt ein Klick eine Note, Ziehen macht sie länger, die Pfeiltasten wandern und Enter setzt oder löscht. "
             + "Das Mischpult senkt die Musik, solange Sprache läuft. Ganze Lieder macht „Trendo Musik“. " + SpielKlang.Hinweis,
    };
}
