using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Media;
using Trendo.Core.Programs;
using Trendo.Core.Spiele.Klang;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using static Trendo.App.Tests.T0824cHilfe;

namespace Trendo.App.Tests;

/// <summary>T-0824c: gemeinsame Handgriffe der UI-Tests beider Studios.</summary>
static class T0824cHilfe
{
    internal sealed class FixedKi(Func<string, string> reply) : IKiBackend
    {
        public string Name => "Ersatz-KI"; public string BaseUrl => "http://127.0.0.1:9";
        public readonly List<string> Alles = [];
        public Task<bool> IsUpAsync(CancellationToken ct = default) => Task.FromResult(true);
        public Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<string>>(["ersatz"]);
        public Task<string> ChatAsync(string model, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) { Alles.AddRange(messages.Select(m => m.Content)); return Task.FromResult(reply(messages[^1].Content)); }
    }

    internal static string Plan(string action, JsonObject args) => new JsonObject { ["steps"] = new JsonArray(new JsonObject { ["action"] = action, ["args"] = args }) }.ToJsonString();
    internal static async Task Until(Func<bool> ok, int ms = 20000, Func<string>? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what?.Invoke() ?? "Bedingung nicht erreicht"); }
    internal static void Tap(MainWindow w, string name) { while (w.TryFind<Button>("toast-close") is { IsEffectivelyVisible: true } c) RealClick(w, c); var b = w.Find<Button>(name); b.BringIntoView(); Settle(); Assert.True(b.IsEffectivelyEnabled, name + " ist gesperrt"); RealClick(w, b); Settle(); }
    internal static void Tippe(MainWindow w, string name, string text) { var t = w.Find<TextBox>(name); t.BringIntoView(); t.Focus(); Settle(); t.Text = text; Settle(); w.Find<TextBox>("auftrag-prompt").Focus(); Settle(); }
    internal static void Taste(MainWindow w, Key k, PhysicalKey p, RawInputModifiers m = RawInputModifiers.None) { w.KeyPress(k, m, p, null); w.KeyRelease(k, m, p, null); Settle(); }
    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];

    internal static ProgramDocument Open(MainWindow w, string key, string tpl = "leer")
    {
        w.Width = 1600; w.Height = 1100; w.ProgramSetLevel(UserLevel.Profi);
        w.Show(key); Settle(); if (w.TryFind<Button>("prog-tpl-" + tpl) is { } t) RealClick(w, t); else { w.ProgramNew(key, tpl); w.Show(key); } Settle(); return w.ProgramActive(key)!;
    }

    internal static async Task<string> Exportiere(MainWindow w, string key, string name)
    {
        Tap(w, "prog-export-" + name); await Until(() => w.ProgramMessage(key).StartsWith("Exportiert: ", StringComparison.Ordinal), 60000, () => name + ": " + w.ProgramMessage(key));
        var f = w.ProgramMessage(key)["Exportiert: ".Length..].Trim(); Assert.True(new FileInfo(f) is { Exists: true, Length: > 40 }, f); w.Show(key); Settle(); return f;
    }

    /// <summary>Befehl über die sichtbare Menüleiste auslösen; die Knopfleiste ist aus.</summary>
    internal static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.False(w.TryFind<Control>("prog-ribbon") is { IsEffectivelyVisible: true }, "Knopfleiste sichtbar"); Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine Menüleiste");
        var alle = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? m.SelectMany(t => Flat(t.Items)).Where(c => !c.IsSeparator).ToList() : [];
        var e = alle.FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"{key}: „{befehl}“ fehlt im Menü");
        Assert.True(e.Enabled?.Invoke() ?? true, befehl + " gesperrt"); e.Run!(); Settle();
    }

    internal static async Task<string> Ask(MainWindow w, string key, string prompt, int ms = 10000, bool real = false)
    {
        var audits = w.Core.Audit.ReadAll().Count; bool NoPlan() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.ki.ohneplan" or "assist.ki.fehler" && a.Detail.StartsWith(key));
        bool Planned() => w.Core.Audit.ReadAll().Skip(audits).Any(a => a.Action is "assist.plan" or "assist.hinweis" or "assist.rechte" && a.Detail.StartsWith(key));
        bool Done() => NoPlan() || Planned() && w.AssistLastKey == key && w.AssistLast?.Phase is "vorschau" or "fehler" or "verworfen" or "fragen";
        w.Find<TextBox>("auftrag-prompt").Text = prompt; Tap(w, "auftrag-pruefen");
        for (var i = 0; i < ms / 20 && !Done(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); }
        Assert.True(Done(), $"Phase „{w.AssistLast?.Phase}“ – {w.AssistLast?.Message} | {string.Join(" | ", w.AssistLog)}");
        if (real && NoPlan()) return "ohne-plan"; Assert.False(NoPlan(), $"kein Plan: {w.AssistLastKiAnswer}"); return w.AssistLast!.Value.Phase;
    }

    /// <summary>KI-Fachaktion mit ersetzter KI: Vorschau ändert nichts, „Ja, behalten“ ist ein Schritt, Rückgängig stellt alles her, Geheimes geht nicht an die KI.</summary>
    internal static async Task KiLauf(MainWindow w, string key, string antwort, string prompt, Action<JsonObject> notiz, Action<ProgramDocument> check, string vorlage = "beispiel", bool geheim = true)
    {
        var ki = new FixedKi(_ => antwort); w.KiBackendsOverride = () => [ki]; var d = Open(w, key, vorlage); notiz(d.Data); w.Show(key); Settle(); var vor = d.Data.ToJsonString(); var h = d.History.Count;
        var ph = await Ask(w, key, prompt); Assert.True(ph == "vorschau", ph + ": " + w.AssistLast?.Message); Assert.Equal(vor, d.Data.ToJsonString()); Assert.NotEmpty(ki.Alles); Assert.DoesNotContain(ki.Alles, t => t.Contains("GEHEIM-77"));
        Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler"); Assert.True(w.AssistLast!.Value.Phase == "fertig", w.AssistLast.Value.Message); check(d); if (geheim) Assert.Contains("GEHEIM-77", d.Data.ToJsonString()); Assert.Equal(h + 1, d.History.Count);
        Tap(w, "assist-undo"); Assert.Equal(vor, d.Data.ToJsonString());
    }
    internal static void Setze(JsonObject ziel, JsonObject neu) { ziel.Clear(); foreach (var (k, v) in neu) ziel[k] = v?.DeepClone(); }

    /// <summary>Echtlauf mit der lokalen KI, Rohantwort im Beleg. Nur mit TRENDO_T0824C_ECHT=&lt;Belegordner&gt;.</summary>
    internal static async Task Echt(string key, string titel, string datei, string prompt, Func<ProgramDocument, string> check, string vorlage = "beispiel", string schalter = "TRENDO_T0824C_ECHT", string aufgabe = "T-0824c")
    {
        if (Environment.GetEnvironmentVariable(schalter) is not { Length: > 0 } beleg) { Assert.Skip($"Echtlauf nur mit {schalter}=<Belegordner> (braucht Ollama mit Modell auf diesem PC)."); return; }
        Directory.CreateDirectory(beleg); var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0; var log = new StringBuilder(); void L(string s) { log.AppendLine(s); } bool? gut = null;
        try
        {
            w.KiBackendsOverride = () => [new OllamaBackend()]; Ui.UseRealModels(w); w.Intel.LocalFirstAnswerTimeout = TimeSpan.FromMinutes(8); _ = w.InstalledModels; Assert.Equal("ollama-api", w.LastModelScan?.Source);
            if (Environment.GetEnvironmentVariable("TRENDO_ASSIST_MODELL") is { Length: > 0 } own) KiModel.Select(w.Core.DataRoot, own, w.Core.Audit);
            L($"# {aufgabe} ECHT: lokale KI in „{titel}“"); L(""); L($"Datum: {DateTime.Now:yyyy-MM-dd HH:mm} · Ollama 127.0.0.1:11434 · Modell: {w.KiModelChoice.Model}"); L("");
            for (var v = 0; v < 2 && gut is null; v++)
            {
                var d = Open(w, key, vorlage); var vor = d.Data.ToJsonString(); var h = d.History.Count; var sw = System.Diagnostics.Stopwatch.StartNew(); var phase = await Ask(w, key, prompt, 400_000, true);
                L($"- Auftrag: {prompt}"); L($"- Nach {sw.Elapsed.TotalSeconds:F0} s: {phase} – {w.AssistLast?.Message}"); L($"- KI-Antwort (roh): `{(w.AssistLastKiAnswer ?? "").Replace("`", "'").ReplaceLineEndings(" ")}`"); Assert.Equal(vor, d.Data.ToJsonString());
                if (phase != "vorschau") { L("- KEINE Vorschau"); L(""); if (phase is "fragen" or "fehler") Tap(w, "assist-close"); continue; }
                Tap(w, "assist-apply"); await Until(() => w.AssistLast?.Phase is "fertig" or "fehler", 60000); gut = w.AssistLast!.Value.Phase == "fertig" && d.History.Count == h + 1; L($"- Nach „Ja, behalten“: {w.AssistLast.Value.Phase}. {(gut.Value ? check(d) : w.AssistLast.Value.Message)}");
                Tap(w, "assist-undo"); L($"- Rückgängig, Dokument wie vorher: {vor == d.Data.ToJsonString()}"); L($"- Ergebnis: {(gut.Value ? "bestanden" : "NICHT bestanden")}");
            }
        }
        catch (Exception e) { L("FEHLER: " + e.Message); throw; }
        finally { File.WriteAllText(Path.Combine(beleg, datei), log.ToString().Replace(Environment.UserName, "<user>"), new UTF8Encoding(false)); MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.VramOverride = null; w.InstalledModelsOverride = null; w.Close(); }
        Assert.True(gut);
    }
}

/// <summary>T-0824c „Spiel-Sound &amp; Musik“ vom Klick bis zur Datei. Es wird nichts abgespielt: Die Tonquelle landet im Test und wird als Samples gelesen.</summary>
[Collection("Claude")]
public class T0824cKlang_Ui
{
    const string SK = MainWindow.KlangKey;
    static float[] Lies(IPcmSource q, double sek) { var f = new float[(int)(q.Rate * sek) * q.Channels]; var n = 0; int g; while (n < f.Length && (g = q.Read(f, n, f.Length - n)) > 0) n += g; return f[..n]; }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 Menüleiste: Knopfleiste aus → jede Klangart, Varianten, Ereignis, Musik und alle Ansichten über das Menü; goldener Hauptschritt ist der nächste Schritt")]
    public void Menue_alles()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false);
        try
        {
            w.Width = 1600; w.Height = 1100; w.Show(SK); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle(); var d = w.ProgramActive(SK)!;
            foreach (var a in KlangErzeuger.Arten) { Menue(w, SK, "sk-neu-" + a.Id); Assert.Equal(a.Id, MainWindow.SkBuch(d).Klaenge[^1].Art); Assert.NotNull(w.TryFind<KlangWelle>("sk-welle")); }
            Menue(w, SK, "sk-varianten"); Assert.Equal(KlangErzeuger.Arten.Length + 4, MainWindow.SkBuch(d).Klaenge.Count); Menue(w, SK, "sk-ereignis"); Assert.Single(MainWindow.SkBuch(d).Ereignisse);
            Menue(w, SK, "sk-abschnitt"); Menue(w, SK, "sk-abschnitt-kopie"); Assert.Equal([0, 25], MainWindow.SkBuch(d).Musik.Abschnitte.Select(a => a.AbLage)); Menue(w, SK, "sk-spur"); Assert.Equal(3, MainWindow.SkBuch(d).Musik.Spuren.Count);
            foreach (var a in new[] { "ereignisse", "musik", "mischpult", "probelauf", "lizenzen", "klaenge" }) { Menue(w, SK, "sk-" + a); Assert.Equal(a, MainWindow.SkBuch(d).Ansicht); Assert.Null(w.TryFind<Control>("sk-fehler")); }
            Menue(w, SK, "sk-spur-weg"); Menue(w, SK, "sk-abschnitt-weg"); Menue(w, SK, "sk-ereignis-weg"); Menue(w, SK, "sk-weg"); var b = MainWindow.SkBuch(d); Assert.Equal((2, 1, 0, KlangErzeuger.Arten.Length + 3), (b.Musik.Spuren.Count, b.Musik.Abschnitte.Count, b.Ereignisse.Count, b.Klaenge.Count));
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 Klang: erster Schritt, Regler per Taste ist ein Rückgängig-Schritt, Würfeln ändert die Samples, Liste mit Pfeiltasten, Anhören liefert genau die gerechneten Samples; falsche Saat ändert nichts")]
    public void Klang_regler()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, SK); Tap(w, "prog-first-step"); KlangDef K() => MainWindow.SkBuch(d).Klaenge[0]; Assert.Equal("sprung", K().Art); var alt = KlangErzeuger.Rechnen(K()).Data[0]; var h = d.History.Count;
            w.Find<Slider>("sk-r-ton").Focus(); Settle(); Taste(w, Key.Right, PhysicalKey.ArrowRight); Assert.Equal(0.5, K().Ton); Assert.Equal(h + 1, d.History.Count); Assert.True(w.Find<Slider>("sk-r-ton").IsFocused); Tap(w, "prog-undo"); Assert.Equal(0, K().Ton);
            Tap(w, "sk-k-wuerfeln"); Assert.NotEqual(alt, KlangErzeuger.Rechnen(K()).Data[0]); var vor = d.Data.ToJsonString(); Tippe(w, "sk-saat", "viele"); Assert.Equal(vor, d.Data.ToJsonString()); Assert.Contains("Saat", w.ProgramMessage(SK));
            Tap(w, "sk-k-hoeren"); Assert.Contains("Testmodus", w.ProgramMessage(SK)); IPcmSource? q = null; w.SkTonOverride = x => q = x; Tap(w, "sk-k-hoeren"); var soll = KlangErzeuger.Rechnen(K()); var ist = Lies(q!, 10); Assert.Equal(soll.Length * soll.Data.Length, ist.Length); Assert.Equal(soll.Data[0][1000], ist[1000 * soll.Data.Length]);
            Tap(w, "sk-k-varianten"); var l = w.Find<ListBox>("sk-liste"); Assert.Equal(5, l.Items.Count); ((ListBoxItem)l.SelectedItem!).Focus(NavigationMethod.Tab); Settle(); var ab = l.SelectedIndex; Taste(w, ab == 4 ? Key.Up : Key.Down, ab == 4 ? PhysicalKey.ArrowUp : PhysicalKey.ArrowDown);
            Assert.Equal(MainWindow.SkBuch(d).Klaenge[ab == 4 ? 3 : ab + 1].Id, MainWindow.SkBuch(d).AktivKlang);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 Musik: Klick und Ziehen im Raster, Pfeile und Enter, kürzere Takte melden verlorene Noten; Probelauf live mit Lage-Regler und Ereignis; Durchrechnen zeigt Lautheit und Protokoll")]
    public async Task Musik_und_probelauf()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            var d = Open(w, SK, "beispiel"); w.SkZeige(d, "musik"); w.Show(SK); Settle(); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-abschnitt"); KlangAbschnitt A() => MainWindow.SkBuch(d).Musik.Abschnitte[^1]; Assert.Empty(A().Noten);
            NotenCanvas C() => w.Find<NotenCanvas>("sk-raster"); Point P(int z, int s) => C().TranslatePoint(C().Mitte(z, s), w)!.Value; C().BringIntoView(); Settle();
            w.MouseDown(P(5, 4), MouseButton.Left); w.MouseMove(P(5, 7)); w.MouseUp(P(5, 7), MouseButton.Left); Settle(); var n = Assert.Single(A().Noten); Assert.Equal((C().Zeilen[5].Ton, 4, 4), (n.Ton, n.Start, n.Laenge));
            Assert.True(C().IsFocused); Taste(w, Key.Enter, PhysicalKey.Enter); Assert.Empty(A().Noten); Taste(w, Key.End, PhysicalKey.End); Taste(w, Key.Down, PhysicalKey.ArrowDown); Taste(w, Key.Enter, PhysicalKey.Enter); Assert.Equal(C().Spalten - 1, Assert.Single(A().Noten).Start);
            Tippe(w, "sk-a-takte", "1"); Assert.Equal(1, A().Takte); Assert.Empty(A().Noten); Assert.Contains("1 Note", w.ProgramMessage(SK)); var vor = d.Data.ToJsonString(); Tippe(w, "sk-a-takte", "99"); Assert.Equal(vor, d.Data.ToJsonString()); Tap(w, "prog-undo"); Assert.Single(A().Noten);

            w.SkZeige(d, "probelauf"); w.Show(SK); Settle(); IPcmSource? q = null; w.SkTonOverride = x => q = x; Tap(w, "sk-live"); await Until(() => w.SkMotor is not null, what: () => w.ProgramMessage(SK)); Assert.Same(w.SkMotor, q);
            var s = w.Find<Slider>("sk-lage"); s.Value = 90; Settle(); Assert.Equal(90, w.SkMotor!.Lage); Tap(w, "sk-los-0"); var ton = Lies(q!, 3); Assert.Contains(ton, v => Math.Abs(v) > 0.01); Assert.Contains(w.SkMotor.Protokoll, m => m.Text.Contains("Sprung")); Tap(w, "sk-live"); Assert.Null(w.SkMotor);
            Tap(w, "sk-k-rechnen"); await Until(() => w.SkErgebnis(d) is not null, 60000, () => w.ProgramMessage(SK)); Settle(); Assert.Contains("LUFS", w.Find<TextBlock>("sk-e-mess").Text); Assert.Equal(w.SkErgebnis(d)!.Protokoll.Count, w.Find<ListBox>("sk-protokoll").Items.Count);
            var vorher = MainWindow.SkBuch(d).Ablauf.Count; Tippe(w, "sk-p-zeit", "4,5"); Tap(w, "sk-p-dazu"); Assert.Equal(vorher + 1, MainWindow.SkBuch(d).Ablauf.Count); Tap(w, "sk-p-weg"); Assert.Contains("Wähl zuerst", w.ProgramMessage(SK)); w.Find<ListBox>("sk-ablauf").SelectedIndex = 0; Tap(w, "sk-p-weg"); Assert.Equal(vorher, MainWindow.SkBuch(d).Ablauf.Count);
        }
        finally { w.Close(); }
    }

    /// <summary>Weder Benutzername noch Benutzerordner in einer Datei des Pakets, auch nicht in WAV und OGG.</summary>
    static void Sauber(IEnumerable<KeyValuePair<string, byte[]>> dateien) { Assert.NotEmpty(dateien); Assert.All(dateien, x => { var t = Encoding.Latin1.GetString(x.Value); Assert.False(t.Replace((char)92, (char)47).Contains("/Users/", StringComparison.OrdinalIgnoreCase) || t.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase), x.Key); }); }

    [AvaloniaFact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 Dateien: alle Exporte vom Klick bis zur Datei; Aufnahme ohne Lizenz sperrt das Paket, mit Lizenz steht sie in lizenzen.csv; MIDI hin und zurück; Mikrofon-Ersatz wird ein Klang, KI darf nicht aufnehmen")]
    public async Task Dateien()
    {
        var (w, _, root) = Ui.Open();
        try
        {
            var d = Open(w, SK, "beispiel"); var ff = Cli.Find("ffmpeg") is not null;
            var zips = new HashSet<string>(); foreach (var n in new[] { "paket", "godot", "unreal" }) { var z0 = await Exportiere(w, SK, n); Assert.True(zips.Add(z0), z0); var i = SpielklangPaket.Lesen(z0); Sauber(i.Dateien); Assert.Equal(MainWindow.SkBuch(d).Klaenge.Count, i.Plan["klaenge"]!.AsArray().Count); if (n != "paket") Assert.Contains(i.Dateien.Keys, k => k.EndsWith(n == "godot" ? ".gd" : ".py", StringComparison.Ordinal)); }
            if (ff) { var og = SpielklangPaket.Lesen(await Exportiere(w, SK, "ogg-paket")).Dateien; Sauber(og); Assert.Contains(og.Keys, k => k.EndsWith(".ogg", StringComparison.Ordinal)); Assert.Equal("OggS"u8.ToArray(), File.ReadAllBytes(await Exportiere(w, SK, "ogg"))[..4]); }
            var wav = AudioFile.ReadWav(File.ReadAllBytes(await Exportiere(w, SK, "wav"))); Assert.Equal(KlangErzeuger.Rechnen(SpielKlang.AktiverKlang(MainWindow.SkBuch(d))!).Length, wav.Length); Assert.Equal(MainWindow.SkBuch(d).Dauer, AudioFile.ReadWav(File.ReadAllBytes(await Exportiere(w, SK, "probelauf"))).Seconds, 2);
            var mid = await Exportiere(w, SK, "midi"); await Exportiere(w, SK, "lizenzen"); w.PickOverride = _ => Task.FromResult<string[]?>([mid]); var abs = MainWindow.SkBuch(d).Musik.Abschnitte.Count; var soll = Noten(MainWindow.SkBuch(d), 0); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-midi"); await Until(() => MainWindow.SkBuch(d).Musik.Abschnitte.Count == abs + 1, what: () => w.ProgramMessage(SK)); Assert.Equal(soll, Noten(MainWindow.SkBuch(d), abs));

            var f = Path.Combine(root, "Vogelruf.wav"); File.WriteAllBytes(f, SpielklangPaket.Wav(KlangErzeuger.Rechnen(MainWindow.SkBuch(d).Klaenge[0]), false)); w.PickOverride = _ => Task.FromResult<string[]?>([f]); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-datei"); await Until(() => MainWindow.SkBuch(d).Klaenge.Any(k => k.Art == "datei"), what: () => w.ProgramMessage(SK));
            w.Show(SK); Settle(); Tap(w, "prog-export-paket"); await Until(() => w.ProgramMessage(SK).Contains("Vogelruf"), what: () => w.ProgramMessage(SK)); w.SkZeige(d, "lizenzen"); w.Show(SK); Settle(); w.Find<ComboBox>("sk-l-art-0").SelectedIndex = Array.FindIndex(SpielKlang.Lizenzen, l => l.Id == "ccby"); Settle(); Tippe(w, "sk-l-wer-0", "Erika Muster"); Tippe(w, "sk-l-wo-0", "https://example.org/vogel"); Tippe(w, "sk-l-wann-0", "07.12.2026"); Assert.Equal("Vollständig.", w.Find<TextBlock>("sk-l-stand-0").Text);
            var z = await Exportiere(w, SK, "paket"); using (var zip = ZipFile.OpenRead(z)) { using var r = new StreamReader(zip.Entries.Single(e => e.Name.Equals("lizenzen.csv", StringComparison.OrdinalIgnoreCase)).Open()); var t = r.ReadToEnd(); Assert.Contains("Erika Muster", t); Assert.DoesNotContain(root, t); }

            BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-aufnehmen"); Assert.DoesNotContain(MainWindow.SkBuch(d).Klaenge, k => k.Lizenz == "eigen");
            if (ff) { w.MicInputOverride = () => ["-re", "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=44100:duration=600"]; w.Show(SK); BueroAusbau_Ui.Cmd(w, "prog-cmd-sk-aufnehmen"); Assert.NotNull(w.TryFind<Control>("sk-rec")); await Task.Delay(1500); Tap(w, "sk-rec-ende"); var k = MainWindow.SkBuch(d).Klaenge.SingleOrDefault(x => x.Lizenz == "eigen"); Assert.True(k is not null, w.ProgramMessage(SK)); Assert.Contains(KlangErzeuger.Rechnen(k).Data[0], v => Math.Abs(v) > 0.01); }
        }
        finally { w.Close(); }
        static string Noten(KlangBuch b, int i) => string.Join(" ", b.Musik.Abschnitte[i].Noten.Where(n => n.Spur == SpielKlang.AktiveSpur(b)!.Id).OrderBy(n => n.Start).ThenBy(n => n.Ton).Select(n => $"{n.Ton}:{n.Start}:{n.Laenge}"));
    }

    [AvaloniaTheory(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 KI „klang.anlegen“: Vorschau ändert nichts, Ja ist ein Schritt, Rückgängig; Notiz geht nicht an die KI; auch mit Befehlsnamen als Art")]
    [InlineData("schritte", "holz")] [InlineData("sk-neu-schritte", "Holz")]
    public async Task Ki(string art, string sorte)
    {
        var (w, _, _) = Ui.Open(); MainWindow.AssistStepDelayMs = 0;
        try
        {
            await KiLauf(w, SK, Plan("klang.anlegen", new() { ["name"] = "Schritte Keller", ["art"] = art, ["sorte"] = sorte, ["varianten"] = 4, ["tonhoehe"] = "-3" }), "Leg Schritte für den Keller an, vier Varianten", j => { var b = SpielKlang.Lesen(j); b.Notiz = "GEHEIM-77"; Setze(j, SpielKlang.Json(b)); },
                d => { var b = MainWindow.SkBuch(d); var e = b.Ereignisse.Single(x => x.Name == "Schritte Keller"); Assert.Equal(4, e.Varianten.Count); var k = SpielKlang.Klang(b, e.Varianten[0].Klang)!; Assert.Equal(("schritte", "holz", -3d), (k.Art, k.Sorte, k.Ton)); });
        }
        finally { MainWindow.AssistStepDelayMs = 140; w.KiBackendsOverride = null; w.InstalledModelsOverride = null; w.Close(); }
    }

    [Fact(DisplayName = "T-0824c STUDIO-GAMEAUDIO-01 KiCheck: nur neue erzeugte Klänge und Ereignisse; Änderungen, Löschen und Aufnahmen abgelehnt; Notiz, Pfade und Urheber fehlen in der KI-Sicht")]
    public void Ki_check()
    {
        static KlangBuch B() { var b = SpielKlang.Lesen(SpielKlang.Json(Basis)); b.Notiz = "privat"; return b; }
        var a = SpielKlang.Json(B()); var n = B(); SpielKlang.NeuesEreignis(n, "Neu", "effekte", [SpielKlang.NeuerKlang(n, "muenze").Id]); Assert.Null(MainWindow.SkKiCheck(a, SpielKlang.Json(n)));
        n = B(); n.Klaenge[0].Ton = 5; Assert.NotNull(MainWindow.SkKiCheck(a, SpielKlang.Json(n))); n = B(); n.Ereignisse.RemoveAt(0); n.Ablauf.Clear(); Assert.NotNull(MainWindow.SkKiCheck(a, SpielKlang.Json(n))); n = B(); n.Notiz = ""; Assert.NotNull(MainWindow.SkKiCheck(a, SpielKlang.Json(n)));
        Assert.DoesNotContain("privat", MainWindow.SkKiSicht(a).ToJsonString());
    }
    static readonly KlangBuch Basis = SpielKlang.BeispielBuch();

    [AvaloniaFact(DisplayName = "T-0824c (STUDIO-GAMEAUDIO-01) ECHT: lokale KI (Ollama) legt Schritte an (nur mit TRENDO_T0824C_ECHT)")]
    public Task Real_local_ki() => Echt(SK, "Spiel-Sound & Musik", "echtlauf-lokale-ki-klang.md", "Leg ein Ereignis „Schritte Keller“ an: Schritte auf Stein mit vier Varianten.", d => { var b = MainWindow.SkBuch(d); var e = b.Ereignisse[^1]; var k = SpielKlang.Klang(b, e.Varianten[0].Klang)!; return $"Ereignis „{e.Name}“, {e.Varianten.Count} Klänge, Art {k.Art}, Sorte {k.Sorte}"; });
}
