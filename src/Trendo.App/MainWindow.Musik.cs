using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Musik-KI (Stufe 2 der KI-Bibliothek): ACE-Step 1.5 läuft als lokaler Server (nur 127.0.0.1), Trendo startet ihn bei Bedarf,
/// gibt Stil und Liedtext ab und holt das fertige Lied in den Ordner „KI-Ergebnisse“. Der Server endet mit Trendo.</summary>
public partial class MainWindow
{
    private Process? _aceServer;
    private static readonly HttpClient AceHttp = new() { Timeout = TimeSpan.FromMinutes(2) };
    /// <summary>Für Tests: ersetzt den lokalen Server.</summary>
    public AceStepClient? AceClientOverride { get; set; }
    private AceStepClient AceClient => AceClientOverride ?? new AceStepClient(AceHttp);
    /// <summary>T-0792 Korrektur 2 (N1): laufende Musik-Läufe aus „Ausprobieren“ der KI-Bibliothek. ■ „Anhalten“ im Claude-Weg beendet den eigenen
    /// Musik-Server nur, wenn weder Trendo Musik noch die KI-Bibliothek ihn gerade nutzt.</summary>
    int _aceLibRuns;
    /// <summary>T-0794 Korrektur (M2), Tests: Start des Musik-Servers ersetzen (eigenes harmloses Programm statt ACE-Step).</summary>
    public Func<ProcessStartInfo, Process?>? AceServerStartOverride { get; set; }
    internal int AceLibRuns => Volatile.Read(ref _aceLibRuns);
    /// <summary>Messung des Grafikspeichers (für Tests austauschbar).</summary>
    public Func<(double FreeGb, double TotalGb)?> GpuMemoryProbe { get; set; } = SystemMetrics.GpuMemory;

    /// <summary>Server starten (falls nicht schon da) und warten, bis er antwortet. Beim ersten Mal lädt ACE-Step seine Modelle – das dauert.</summary>
    /// <summary>Welches Modell Trendos eigener Musik-Server geladen hat.</summary>
    private string _aceModel = AceStepClient.TurboModel;
    public string AceModel => _aceModel;

    /// <summary>Trendos eigenen Musik-Server (ACE-Step) bereitstellen: läuft er schon mit dem passenden Modell, sofort fertig; sonst mit dem gewünschten
    /// Modell (neu) starten und warten, bis er antwortet. Alle Aufrufer halten dabei GpuSlot("musik"). T-0796: der frühere Schalter „probe“ entfiel –
    /// er wurde nach dem Entfernen der unerreichbaren Ablehnung nicht mehr ausgewertet.</summary>
    /// <param name="ct">T-0794 Korrektur (M2): Abbruch während des Hochfahrens (nur „Ausprobieren“ gibt eins mit; ohne verhält sich alles wie bisher).</param>
    private async Task<bool> EnsureAceServer(Action<string> say, string model = AceStepClient.TurboModel, CancellationToken ct = default)
    {
        var client = AceClient;
        if (AceClientOverride is not null && AceServerStartOverride is null) { var ok = await client.HealthyAsync(); if (ok) _aceModel = model; return ok; }
        // anderes Modell nötig (M10): Trendos eigenen Server mit dem anderen Modell neu starten – beide zugleich passen nicht in den Grafikspeicher.
        // T-0796: Alle Aufrufer halten dabei GpuSlot("musik") (Trendo Musik, Claude-Musik, Probe), und eine Probe zählt nur, solange sie den
        // einzigen Platz hält – ein Neustart unter einer laufenden Probe kann hier also nicht vorkommen (frühere Ablehnung war unerreichbar, entfernt).
        if (model != _aceModel && _aceServer is { HasExited: false } old)
        {
            say(model == AceStepClient.BaseModel ? "Musik-KI lädt das Grundmodell (für Verlängern) …" : "Musik-KI lädt wieder das schnelle Modell …");
            try { old.Kill(true); await old.WaitForExitAsync(); } catch (InvalidOperationException) { }
            _aceServer = null; await Task.Delay(1500);
        }
        if (await client.HealthyAsync())
        {
            if (model == _aceModel || _aceServer is not null) return true;
            say("Die Musik-KI läuft schon außerhalb von Trendo – zum Umschalten bitte dort beenden."); return model == AceStepClient.TurboModel;
        }
        _aceModel = model;
        var dir = KiStore.RuntimeDir(KiRuntime.AceStep);
        var (file, args) = AceStepClient.ServerCommand(dir);
        if (!File.Exists(file)) { say("ACE-Step ist noch nicht eingerichtet."); return false; }
        if (_aceServer is null || _aceServer.HasExited)
        {
            var psi = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dir, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var a in args) psi.ArgumentList.Add(a);
            foreach (var (k, v) in AceStepClient.ServerEnvironment(model)) psi.Environment[k] = v;
            var log = Path.Combine(KiStore.Root, "acestep-server.log");
            _aceServer = AceServerStartOverride is { } so ? so(psi) : Process.Start(psi);
            if (_aceServer is null) { say("ACE-Step konnte nicht gestartet werden."); return false; }
            void Log(string? l) { if (l is null) return; try { File.AppendAllText(log, l + Environment.NewLine); } catch (IOException) { } }
            _aceServer.OutputDataReceived += (_, e) => Log(e.Data); _aceServer.ErrorDataReceived += (_, e) => Log(e.Data);
            _aceServer.BeginOutputReadLine(); _aceServer.BeginErrorReadLine();
            Closed += (_, _) => { try { if (_aceServer is { HasExited: false }) _aceServer.Kill(true); } catch (InvalidOperationException) { } };
            _core.Audit.Append(Principal.LocalOwner.Name, "ki.musik.server", $"pid={_aceServer.Id}");
        }
        var start = DateTime.UtcNow;
        while (DateTime.UtcNow - start < TimeSpan.FromMinutes(40))
        {
            if (_aceServer.HasExited) { say("ACE-Step wurde beendet. Einzelheiten: ki/acestep-server.log im Trendo-Werkzeugordner."); return false; }
            if (await client.HealthyAsync(ct)) return true;
            say($"ACE-Step startet … {(int)(DateTime.UtcNow - start).TotalMinutes} min (beim ersten Mal werden die Modelle geladen, ca. 10 GB)");
            await Task.Delay(3000, ct);
        }
        say("ACE-Step antwortet nicht. Bitte später erneut versuchen.");
        return false;
    }

    /// <summary>Längen wie bei ACE-Step möglich (bis 10 Minuten).</summary>
    internal static readonly (string Label, int Seconds)[] MusicLengths =
        [("30 Sekunden", 30), ("1 Minute", 60), ("2 Minuten", 120), ("3 Minuten", 180), ("4 Minuten", 240), ("5 Minuten", 300), ("8 Minuten", 480), ("10 Minuten", 600)];
    /// <summary>Wartezeit wächst mit der Länge: 30 Minuten Grundzeit plus 6 Minuten je Liedminute.</summary>
    internal static TimeSpan MusicTimeout(int seconds) => TimeSpan.FromMinutes(30 + 6 * seconds / 60.0);

    private Control MusicTryPanel(KiLibraryModel m, TextBlock status)
    {
        var sp = new StackPanel { Spacing = 6 };
        var style = new TextBox { Name = "kilib-prompt", PlaceholderText = "Stil beschreiben, z. B. „fröhlicher Pop mit Klavier und warmer Frauenstimme, 120 BPM“", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 50 };
        var lyrics = new TextBox { Name = "kilib-lyrics", PlaceholderText = "Liedtext (optional). Leer = instrumental.\n[Verse]\n…\n[Chorus]\n…", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110 };
        var len = new ComboBox { Name = "kilib-length", ItemsSource = MusicLengths.Select(x => x.Label).ToArray(), SelectedIndex = 1, Width = 150 };
        ToolTip.SetTip(len, "ACE-Step erzeugt Lieder bis 10 Minuten. Lange Lieder brauchen deutlich länger und mehr Grafikspeicher.");
        var lang = new ComboBox { Name = "kilib-language", ItemsSource = AceStepClient.Languages.Select(x => x.Name).ToArray(), SelectedIndex = 0, Width = 160 };
        ToolTip.SetTip(lang, "Sprache des Gesangs – ACE-Step singt in 50 Sprachen.");
        var go = new Button { Name = "kilib-run", Content = "Musik erzeugen", Background = Accent };
        // T-0794 (1): die Probe reiht sich wie Trendo Musik in die Grafikkarten-Warteschlange ein und lässt sich abbrechen
        var stop = new Button { Name = "kilib-music-cancel", Content = "Abbrechen", IsVisible = false };
        CancellationTokenSource? probeCts = null;
        stop.Click += (_, _) => { probeCts?.Cancel(); status.Text = "Wird abgebrochen …"; };
        var warned = false;
        go.Click += async (_, _) =>
        {
            if (string.IsNullOrWhiteSpace(style.Text)) { status.Text = "Bitte zuerst den Stil beschreiben."; return; }
            // Grafikspeicher prüfen: ist er voll, erst verständlich warnen; zweiter Klick startet trotzdem
            if (!warned && AceStepClient.VramAdvice(await Task.Run(GpuMemoryProbe)) is { } advice)
            {
                warned = true; status.Text = advice; go.Content = "Trotzdem erzeugen (langsam)";
                _core.Audit.Append(Principal.LocalOwner.Name, "ki.musik.vram", "zu wenig frei");
                return;
            }
            go.IsEnabled = false;
            var seconds = MusicLengths[Math.Clamp(len.SelectedIndex, 0, MusicLengths.Length - 1)].Seconds;
            var song = new AceStepClient.Song(style.Text!, lyrics.Text ?? "", seconds, AceStepClient.Languages[Math.Clamp(lang.SelectedIndex, 0, AceStepClient.Languages.Length - 1)].Code);
            var cts = probeCts = new CancellationTokenSource(); var ct = cts.Token; stop.IsVisible = true;
            IDisposable? gpu = null; var counted = false; string? task = null; Process? before = null; var ensured = false;
            void Say(string t) { if (!ct.IsCancellationRequested) status.Text = t; } // nach „Abbrechen“ überschreibt nichts mehr „Wird abgebrochen …“
            try
            {
                Say("Wartet auf die Grafikkarte …");
                gpu = await GpuSlot("musik", "Musik ausprobieren", ct, ahead => _ui.Post(() => Say($"Wartet auf die Grafikkarte – {ahead} Auftrag/Aufträge vorher …")));
                // T-0794 Korrektur (M1): erst jetzt zählt die Probe als Nutzer des Musik-Servers – solange sie nur in der Schlange wartet, darf ein
                // anderer Auftrag, der vorher dran ist, den Server wie bisher beenden (Grafikspeicher freiräumen, Grundmodell wechseln)
                Interlocked.Increment(ref _aceLibRuns); counted = true;
                before = _aceServer; ensured = true;
                var ready = await EnsureAceServer(Say, ct: ct);
                if (!ready) { go.IsEnabled = true; return; }
                var client = AceClient;
                Say("Das Lied entsteht …");
                task = await client.SubmitAsync(song, ct);
                _core.Audit.Append(Principal.LocalOwner.Name, "ki.musik.start", $"{seconds}s {song.Language}");
                var t0 = DateTime.UtcNow;
                while (true)
                {
                    await Task.Delay(AceClientOverride is null ? 3000 : 10, ct);
                    var st = await client.QueryAsync(task, ct);
                    if (st.Status == 2) throw new InvalidOperationException(st.Error ?? "Erzeugen fehlgeschlagen.");
                    if (st.Status == 1 && st.AudioUrl is { } url)
                    {
                        var o = Path.Combine(KiOutFolder, $"musik-{DateTime.Now:yyyyMMdd-HHmmss}.mp3");
                        await client.DownloadAsync(url, o, ct);
                        _kiResult = o; _kiLibMsg = "Fertig. Gespeichert unter: " + o;
                        _core.Audit.Append(Principal.LocalOwner.Name, "ki.musik.done", Path.GetFileName(o));
                        Show("ki-bibliothek");
                        return;
                    }
                    Say($"Das Lied entsteht … {(int)(DateTime.UtcNow - t0).TotalSeconds} s");
                    if (DateTime.UtcNow - t0 > MusicTimeout(seconds)) throw new InvalidOperationException("Das dauert ungewöhnlich lange – bitte erneut versuchen.");
                }
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                // ACE-Step kennt keinen Abbruch einzelner Aufträge (siehe KiToolRun „musik“) – ehrlich sagen, was weiterläuft; nur wenn wirklich
                // ein Auftrag abgeschickt wurde (T-0794 Korrektur N4)
                status.Text = task is null ? "Abgebrochen – es wurde kein Stück abgeschickt."
                    : "Abgebrochen – Trendo übernimmt das Stück nicht. Die Musik-KI rechnet es im Hintergrund noch zu Ende (ein einzelner Auftrag lässt sich dort nicht abbrechen).";
                go.IsEnabled = true;
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or IOException or TaskCanceledException or System.Text.Json.JsonException)
            {
                status.Text = "Hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex);
                go.IsEnabled = true;
            }
            finally
            {
                if (counted) Interlocked.Decrement(ref _aceLibRuns); // vor dem Freigeben der Grafikkarte, damit der nächste Auftrag den Server wieder beenden darf
                // T-0794 Korrektur (M2): abgebrochen, während der eigens gestartete Server noch hochfuhr – diesen eigenen Prozess beenden, wenn sonst
                // niemand ihn nutzt (Trendo Musik, andere Probe); fremde Prozesse nie
                var started = ensured && _aceServer is { } now && !ReferenceEquals(now, before); // Server eigens für diese Probe gestartet
                if (ct.IsCancellationRequested && task is null && started && _msRunning.Count == 0 && AceLibRuns == 0)
                    StopOwnAce("Probe beim Start der Musik-KI abgebrochen");
                gpu?.Dispose();
                stop.IsVisible = false; if (ReferenceEquals(probeCts, cts)) probeCts = null; cts.Dispose();
            }
        };
        sp.Children.Add(style); sp.Children.Add(lyrics);
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = "Länge:", Foreground = Text, VerticalAlignment = VerticalAlignment.Center }, len, new TextBlock { Text = "Sprache:", Foreground = Text, VerticalAlignment = VerticalAlignment.Center }, lang, go, stop } });
        return sp;
    }
}
