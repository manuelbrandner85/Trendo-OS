using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>Claude ist nie weg (Wunsch 02.11.2026): Ist das Abo-Kontingent aufgebraucht, übernimmt sofort eine kostenlose KI – zuerst die stärksten Internet-KIs
/// mit kostenlosem Konto, dann die KI auf dem PC –, und sobald das Abo wieder frei ist, geht die nächste Nachricht wieder an Claude. Welche KI gerade arbeitet,
/// steht immer oben im Chat und unter jeder Antwort. Dazu die kostenlosen Medien-KIs der KI-Bibliothek als Werkzeuge (Claude bestellt sie, oder per Knopf).</summary>
public partial class MainWindow
{
    public ClaudeLimit CLimit => new(_core.DataRoot);
    /// <summary>Für Tests: Ersatz-KI nachbilden (Auftrag, Anweisungen → Antwort).</summary>
    public static Func<string, string, CancellationToken, Task<KiAnswer>>? ClaudeFallbackOverride { get; set; }
    /// <summary>Für Tests: KI-Werkzeug nachbilden (Art, Eingabe, Zieldatei → geklappt).</summary>
    public static Func<string, string, string, Task<bool>>? KiToolOverride { get; set; }
    /// <summary>Für Tests: Diktat nachbilden (liefert den erkannten Text).</summary>
    public static Func<Task<string?>>? DictateOverride { get; set; }
    public const string ClaudeKi = "Claude (dein Abo)";
    /// <summary>T-0613: gespeicherte Chats tragen noch den früheren Namen „✳ Claude (dein Abo)“.</summary>
    public static bool IsClaudeKi(string? ki) => ki is ClaudeKi or "✳ Claude (dein Abo)";

    /// <summary>Anzeigename einer KI: Internet-KIs mit 🌐, KI auf dem PC mit 💻.</summary>
    static string KiLabel(KiAnswer a, IReadOnlyList<IKiBackend> backends)
    {
        var remote = backends.FirstOrDefault(b => b.Name == a.Backend) is IRemoteKiBackend;
        return $"{(remote ? "🌐" : "💻")} {a.Backend}{(a.Model is { Length: > 0 } m ? " · " + m : "")} ({(remote ? "kostenlos im Internet" : "auf diesem PC")})";
    }

    /// <summary>Ersatz-KI ohne Claude: Internet-KIs zuerst, dann die KI auf dem PC; Änderungen wie beim Trendo-Agenten (vollständige Dateien im Projekt).</summary>
    async Task<(string Text, string Ki, IReadOnlyList<AgentChange> Changes, string? Error)> ClaudeFallbackRun(string prompt, string system, string folder, CancellationToken ct)
    {
        var all = DefaultKiBackends().Where(b => b is not IMainKiBackend).OrderBy(b => b is IRemoteKiBackend ? 0 : 1).ToList();
        KiAnswer a;
        var ask = ClaudeFallback.Prompt(prompt, system, folder);
        if (ClaudeFallbackOverride is { } o) a = await o(ask, system, ct);
        else
        {
            var core = new IntelligenceCore(_core.DataRoot, _core.Audit, () => all);
            a = await core.AskAsync(new KiRequest(ask, "Du bist die Ersatz-KI im Claude-Bereich von Trendo OS. Antworte auf Deutsch.", UseKnowledge: false, AllowRemote: true), ct);
        }
        if (!a.Ok) return ("", "–", [], "Auch keine Ersatz-KI hat geantwortet: " + a.Text + " – richte auf der KI-Seite eine kostenlose Internet-KI ein oder lade eine KI für diesen PC.");
        var changes = TrendoAgent.ParseChanges(a.Text, folder);
        if (changes.Count > 0) TrendoAgent.Apply(folder, changes);
        var tools = ClaudeTools.Parse(ClaudeFallback.ToolText(a.Text)).Select(t => $"[[trendo:{t.Kind} | {t.Input} | {t.File}]]");
        var summary = ClaudeFallback.Summary(a.Text);
        return (summary + (tools.Any() ? "\n" + string.Join("\n", tools) : ""), KiLabel(a, all), changes, null);
    }

    /// <summary>Entwurf eines KI-Werkzeugs (Wunsch 02.11.2026: „vorher anzeigen, erst mit Freigabe“): liegt außerhalb des Projekts, bis du ihn übernimmst.</summary>
    public sealed record ClaudeDraft(string Kind, string Input, string File, string Path, string Folder, string ChatId);
    /// <summary>Entwürfe, die auf Freigabe warten (öffentlich für Tests).</summary>
    public IReadOnlyList<ClaudeDraft> ClaudeDrafts => ActiveChatUi()?.Drafts ?? [];
    string DraftRoot(string chatId) => System.IO.Path.Combine(_core.DataRoot, "claude-chats", "entwurf", chatId);

    /// <summary>Werkzeug-Bestellungen ausführen (Claude oder Ersatz-KI): jede Datei entsteht als Entwurf und wartet auf deine Freigabe.</summary>
    /// <param name="ct">T-0792 (N9): Abbruch des Claude-Laufs (■ „Anhalten“) – beendet auch eine laufende Bild-KI.</param>
    /// <param name="say">T-0792 (N9): Statuszeile im Chat für die Warnung „keine Grafikkarte“.</param>
    async Task<List<ClaudeChats.Step>> ClaudeRunTools(ClaudeDock dock, string chatId, string answer, string folder, CancellationToken ct = default, Action<string>? say = null)
    {
        var steps = new List<ClaudeChats.Step>();
        foreach (var call in ClaudeTools.Parse(answer))
        {
            if (ct.IsCancellationRequested) break; // angehalten: keine weiteren Werkzeuge
            var (ok, msg) = await KiToolRun(call.Kind, call.Input, folder, call.File, DraftRoot(chatId), ct, say);
            var taken = false;
            if (ok && _chatUis.TryGetValue(dock, out var ui))
            {
                ui.Drafts.Add(new ClaudeDraft(call.Kind, call.Input, call.File, System.IO.Path.Combine(DraftRoot(chatId), call.File.Replace('/', System.IO.Path.DirectorySeparatorChar)), folder, chatId));
                // das Übernehmen arbeitet über das aktive Fenster: nur wenn das der Lauf ist, sonst bleibt die Karte stehen
                if (ClaudeNoClicks && Windows.Active?.Id is { } activeId && _claudeDocks.TryGetValue(activeId, out var activeDock) && ReferenceEquals(activeDock, dock)) { await ClaudeDraftDecide(ui.Drafts.Count - 1, "ok"); taken = true; }
            }
            steps.Add(new ClaudeChats.Step(ok ? $"{ClaudeTools.Kinds[call.Kind].Label}: {call.File}" + (taken ? "" : " – Entwurf wartet auf deine Freigabe") + (msg.Length > 0 ? " ⚠ " + msg : "") : msg, false, !ok));
        }
        return steps;
    }

    /// <summary>Entwurf übernehmen (ins Projekt), neu erzeugen oder verwerfen (öffentlich für Tests über das aktive Fenster).</summary>
    public async Task ClaudeDraftDecide(int index, string what)
    {
        if (Windows.Active?.Id is not { } id || !_claudeDocks.TryGetValue(id, out var dock) || !_chatUis.TryGetValue(dock, out var ui) || index < 0 || index >= ui.Drafts.Count) return;
        var d = ui.Drafts[index];
        var label = ClaudeTools.Kinds[d.Kind].Label;
        switch (what)
        {
            case "ok":
            {
                var target = System.IO.Path.Combine(d.Folder, d.File.Replace('/', System.IO.Path.DirectorySeparatorChar));
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
                if (File.Exists(d.Path)) File.Move(d.Path, target, true);
                ui.Drafts.RemoveAt(index);
                CChats.Add(ChatStudio(dock), d.ChatId, new ClaudeChats.Msg("assistant", $"✓ {label} übernommen: {d.File}", [new ClaudeChats.Step($"{label}: {d.File}", true)], DateTimeOffset.Now, [d.File + " (neu)"], 0, null, null, "KI-Bibliothek (auf diesem PC)"));
                _core.Audit.Append(Principal.LocalOwner.Name, "claude.entwurf.ok", d.File);
                RenderChat(dock);
                if (StudioFormat.PreviewKind(target) != "none") ShowPreview(dock, target);
                await ClaudeShowInStudio(dock, d.Folder, [d.File]);
                return;
            }
            case "neu":
                ui.Drafts[index] = d; ui.Running = true; RenderChat(dock);
                var (ok, msg) = await KiToolRun(d.Kind, d.Input, d.Folder, d.File, DraftRoot(d.ChatId));
                ui.Running = false; if (!ok || msg.Length > 0) _claudeMsg = msg; // T-0790: auch den Lizenzhinweis zeigen
                _core.Audit.Append(Principal.LocalOwner.Name, "claude.entwurf.neu", d.File);
                RenderChat(dock); return;
            default:
                try { if (File.Exists(d.Path)) File.Delete(d.Path); } catch (IOException) { } // eigener Entwurf von Trendo, noch nicht im Projekt
                ui.Drafts.RemoveAt(index);
                _core.Audit.Append(Principal.LocalOwner.Name, "claude.entwurf.verworfen", d.File);
                RenderChat(dock); return;
        }
    }

    /// <summary>Karte eines Entwurfs wie bei ChatGPT: ansehen bzw. anhören, dann übernehmen, neu erzeugen oder verwerfen.</summary>
    Control DraftCard(ClaudeDraft d, int i)
    {
        var label = ClaudeTools.Kinds[d.Kind].Label;
        var sp = new StackPanel { Spacing = 8 };
        sp.Children.Add(new TextBlock { Text = $"Entwurf · {label} · {d.File}", Foreground = ClaudeFg, FontWeight = FontWeight.SemiBold, FontSize = 13 });
        var ext = System.IO.Path.GetExtension(d.Path).ToLowerInvariant();
        if (ext is ".png" or ".jpg" or ".jpeg" or ".webp" && File.Exists(d.Path))
            try { using var fs = File.OpenRead(d.Path); sp.Children.Add(new Image { Name = $"claude-draft-image-{i}", Source = new Avalonia.Media.Imaging.Bitmap(fs), MaxHeight = 320, HorizontalAlignment = HorizontalAlignment.Left }); }
            catch (Exception e) when (e is IOException or ArgumentException or InvalidOperationException or NullReferenceException) { sp.Children.Add(new TextBlock { Text = "Vorschau nicht möglich.", Foreground = ClaudeMuted }); }
        else if (ext == ".txt" && File.Exists(d.Path)) sp.Children.Add(new SelectableTextBlock { Text = File.ReadAllText(d.Path), Foreground = ClaudeFg, TextWrapping = TextWrapping.Wrap, MaxHeight = 200 });
        else
        {
            var play = new Button { Name = $"claude-draft-play-{i}", Content = ext is ".webm" or ".mp4" ? "Ansehen" : "Anhören", Background = ClaudeItem, Foreground = ClaudeFg, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 5), BorderThickness = new Thickness(0), HorizontalAlignment = HorizontalAlignment.Left };
            play.Click += (_, _) => { if (!_opt.Isolated) Launch(d.Path); };
            sp.Children.Add(play);
        }
        var row = new WrapPanel();
        Button B(string name, string text, bool primary, string what)
        {
            var b = new Button { Name = name, Content = text, Background = primary ? ClaudeAccent : ClaudeItem, Foreground = primary ? Brushes.White : ClaudeFg, CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 5), Margin = new Thickness(0, 0, 6, 0), BorderThickness = new Thickness(0) };
            b.Click += async (_, _) => await ClaudeDraftDecide(i, what); row.Children.Add(b); return b;
        }
        B($"claude-draft-ok-{i}", "✓ Übernehmen", true, "ok"); B($"claude-draft-again-{i}", "Neu erzeugen", false, "neu"); B($"claude-draft-no-{i}", "✕ Verwerfen", false, "no");
        sp.Children.Add(row);
        return new Border { Name = $"claude-draft-{i}", Background = Brush.Parse("#14FFFFFF"), BorderBrush = ClaudeAccent, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10), Child = sp };
    }

    /// <summary>Ein kostenloses KI-Werkzeug der KI-Bibliothek ausführen (auf dem PC). Fehlt das Modell, sagt Trendo, wo es sich einrichten lässt.</summary>
    /// <param name="ct">T-0792 (N9): Abbruch – beendet nur den eigenen sd-cli-Prozess (bisher nur bei „bild“ ausgewertet).</param>
    /// <param name="say">T-0792 (N9): Warnung „keine Grafikkarte“ mit Dauer für die Statuszeile des Aufrufers.</param>
    public async Task<(bool Ok, string Msg)> KiToolRun(string kind, string input, string folder, string file, string? outRoot = null, CancellationToken ct = default, Action<string>? say = null)
    {
        if (!ClaudeTools.Kinds.TryGetValue(kind, out var info)) return (false, $"Unbekanntes Werkzeug „{kind}“.");
        var root = outRoot ?? folder; // Entwürfe entstehen außerhalb des Projekts
        var target = Path.GetFullPath(Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar)));
        if (!target.StartsWith(Path.GetFullPath(root), StringComparison.OrdinalIgnoreCase)) return (false, "Zieldatei liegt nicht im Projekt.");
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        string Src() => Path.GetFullPath(Path.Combine(folder, input.Replace('/', Path.DirectorySeparatorChar)));
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.werkzeug", $"{kind} {Path.GetFileName(target)}");
        if (KiToolOverride is { } o) return await o(kind, input, target) ? (true, "") : (false, $"{info.Label} hat nicht geklappt.");
        // Testmodus: nur mit ersetztem Werkzeug (sd-cli, übrige Programme bzw. Musik-KI)
        if (_opt.Isolated && !(kind == "bild" ? SdRunOverride is not null : kind == "musik" ? AceClientOverride is not null : KiToolRunOverride is not null)) return (false, $"Testmodus: {info.Label} wird nicht ausgeführt.");
        // T-0792 Korrektur 2 (N3): ■ „Anhalten“ wirkt auch, solange der Auftrag in der Warteschlange der Grafikkarte steht
        IDisposable? gpu = null;
        try { gpu = kind is "bild" or "video" or "verbessern" or "musik" ? await GpuSlot(kind, info.Label, ct) : null; }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { return (false, $"{info.Label}: angehalten – es wurde kein Entwurf erzeugt."); }
        using var gpuSlot = gpu;
        var store = KiStore;
        // T-0790: Bilder nur mit FLUX.2 klein oder einem ausdrücklich zugelassenen SD/SDXL Turbo – nie automatisch mit Lizenz-Auflagen
        var m = info.Kind == KiKind.BildErzeugen ? store.ImageModel() : KiLibrary.Models.FirstOrDefault(x => x.Kind == info.Kind && store.ModelReady(x) && store.RuntimeReady(x.Runtime));
        if (m is null) return (false, $"Für „{info.Label}“ ist noch keine kostenlose KI eingerichtet – in der KI-Bibliothek mit einem Klick (KI → Bibliothek).");
        var exe = store.RuntimeExe(m.Runtime); string F(int i) => store.ModelFile(m, m.Files[i]);
        Cli.Result r;
        switch (kind)
        {
            case "bild":
                // T-0792 (N9): wie die anderen Bild-Wege – Zeilen-Rückmeldung, Warnung ohne Grafikkarte, Abbruch über den Claude-Lauf
                r = await SdRunMitHinweis(m, exe, KiLibrary.ImageArgs(m, f => store.ModelFile(m, f), input, target, m.Image!.Size, m.Image.Size), target, m.Image.Size, m.Image.Size, 1, say ?? (_ => { }), ct);
                if (r.Exit == Cli.Cancelled) { try { if (File.Exists(target)) File.Delete(target); } catch (IOException) { } return (false, $"{info.Label}: angehalten – es wurde kein Entwurf erzeugt."); }
                break;
            // T-0792 (M1): auch Video, Verbessern, Vorlesen und Mitschreiben lassen sich über ■ „Anhalten“ beenden (eigener Prozessbaum)
            case "video":
                r = await ToolRunAsync(exe, ["-M", "vid_gen", "--diffusion-model", F(0), "--t5xxl", F(1), "--vae", F(2), "-p", input, "--cfg-scale", "6.0", "--sampling-method", "euler", "-W", "832", "-H", "480", "--video-frames", "33", "--flow-shift", "3.0", "--offload-to-cpu", "-o", target], null, ct); break;
            case "verbessern":
                if (!File.Exists(Src())) return (false, $"Bild „{input}“ gibt es im Projekt nicht.");
                r = await ToolRunAsync(exe, ["-i", Src(), "-o", target, "-n", "realesrgan-x4plus"], null, ct); break;
            case "vorlesen":
                r = await ToolRunAsync(exe, ["--model", F(0), "--output_file", target], input, ct); break;
            case "mitschreiben":
                if (!File.Exists(Src())) return (false, $"Aufnahme „{input}“ gibt es im Projekt nicht.");
                var outBase = Path.ChangeExtension(target, null);
                r = await ToolRunAsync(exe, ["-m", F(0), "-f", Src(), "-l", "de", "-otxt", "-of", outBase], null, ct);
                if (r.Exit == Cli.Cancelled) TryDelete(outBase + ".txt");
                if (r.Ok && File.Exists(outBase + ".txt") && !File.Exists(target)) File.Move(outBase + ".txt", target);
                break;
            case "musik":
                string? aceTask = null;
                try
                {
                    if (!await EnsureAceServer(_ => { })) return (false, "Die Musik-KI ließ sich nicht starten.");
                    var client = AceClient; var task = aceTask = await client.SubmitAsync(new AceStepClient.Song(input, "", 60, "de"), ct);
                    for (var t0 = DateTime.UtcNow; DateTime.UtcNow - t0 < TimeSpan.FromMinutes(30); await Task.Delay(AceClientOverride is null ? 3000 : 10, ct))
                    {
                        var st = await client.QueryAsync(task, ct);
                        if (st.Status == 2) return (false, "Musik: " + (st.Error ?? "Erzeugen fehlgeschlagen."));
                        if (st.Status == 1 && st.AudioUrl is { } url) { await client.DownloadAsync(url, target, ct); return (true, ""); }
                    }
                    return (false, "Musik: dauert ungewöhnlich lange.");
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    // T-0792 (M1): angehalten – nicht weiter warten, halbe Datei weg. Läuft sonst kein Lied, beendet Trendo seinen eigenen
                    // Musik-Server, damit das angefangene Stück nicht weiterrechnet (er startet beim nächsten Lied von selbst neu); nie einen fremden Prozess.
                    TryDelete(target);
                    var stopped = false;
                    // T-0796: Eine Probe zählt nur, solange sie die Grafikkarte hält (GpuQueue: ein Platz) – hier hält Claude-Musik selbst den Platz,
                    // eine Probe-Abfrage wäre also immer 0 (entfernt). StopOwnAce prüft die Probe ohnehin noch einmal.
                    if (_msRunning.Count == 0 && _aceServer is { HasExited: false }) { StopOwnAce("Claude-Musik angehalten"); stopped = _aceServer is null; } // nur wenn sonst niemand den Server nutzt
                    // T-0794 (2): ACE-Step 1.5 hat keinen Endpunkt zum Abbrechen eines Generierungsauftrags – weder in der hinterlegten Fassung
                    // portable-2026-02-17 (7378a4e) noch im neueren Stand 55476ee vom 28.08.2026. Aufträge kennen nur die Status 0 = wartet/läuft,
                    // 1 = fertig, 2 = fehlgeschlagen (docs/en/API.md, Abschnitt 3). /v1/training/stop betrifft nur das Training, nicht die Musikerzeugung.
                    // Läuft der Server für andere weiter, rechnet das schon abgeschickte Stück also zu Ende – das sagt Trendo ehrlich.
                    return (false, $"{info.Label}: angehalten – es wurde kein Entwurf erzeugt." + (aceTask is not null && !stopped
                        ? " Die Musik-KI rechnet das schon begonnene Stück im Hintergrund noch zu Ende (ein einzelner Auftrag lässt sich dort nicht abbrechen); Trendo übernimmt es nicht." : ""));
                }
                catch (Exception e) when (e is HttpRequestException or InvalidOperationException or IOException or TaskCanceledException or System.Text.Json.JsonException) { return (false, "Musik: " + e.Message); }
            default: return (false, "Unbekanntes Werkzeug.");
        }
        if (r.Exit == Cli.Cancelled) { TryDelete(target); return (false, $"{info.Label}: angehalten – es wurde kein Entwurf erzeugt."); } // T-0792 (M1): halbe Ausgabe weg
        // T-0790: Bei Erfolg mit einem zugelassenen SD/SDXL Turbo kommt der Lizenzhinweis als Meldung zurück (sonst leer)
        return r.Ok && File.Exists(target) ? (true, kind == "bild" && m.Image?.LicenseNotice is { } lic ? lic : "") : (false, $"{info.Label} hat nicht geklappt: " + Short(string.IsNullOrWhiteSpace(r.Err) ? r.Out : r.Err));
    }

    /// <summary>Werkzeugleiste über dem Eingabefeld: Bild, Video, Verbessern, Musik, Vorlesen, Diktieren – kostenlos auf dem PC.</summary>
    Control ClaudeToolBar(ClaudeDock dock)
    {
        var row = new WrapPanel { Name = "claude-tools", Margin = new Thickness(24, 0, 24, 4) };
        void B(string kind, string label, string tip, Func<Task> a)
        {
            var b = new Button { Name = "claude-tool-" + kind, Content = label, FontSize = 12, Padding = new Thickness(10, 3), Margin = new Thickness(0, 0, 6, 4), CornerRadius = new CornerRadius(12), Background = ClaudeItem, Foreground = ClaudeFg, BorderThickness = new Thickness(0) };
            ToolTip.SetTip(b, tip); b.Click += async (_, _) => await a(); row.Children.Add(b);
        }
        B("bild", "Bild", "Bild aus dem Text im Eingabefeld erzeugen (kostenlos, auf dem PC)", () => ClaudeToolButton(dock, "bild"));
        B("video", "Video", "Kurzes Video aus dem Text im Eingabefeld (starke Grafikkarte nötig)", () => ClaudeToolButton(dock, "video"));
        B("verbessern", "Verbessern", "Ein Bild wählen und 4-fach vergrößern", () => ClaudeToolButton(dock, "verbessern"));
        B("musik", "Musik", "Musikstück nach der Beschreibung im Eingabefeld", () => ClaudeToolButton(dock, "musik"));
        B("vorlesen", "Vorlesen", "Claudes letzte Antwort vorlesen", () => ClaudeToolButton(dock, "vorlesen"));
        B("diktieren", "Diktieren", "Sprechen statt tippen – auf dem PC erkannt, ohne Cloud", () => ClaudeDictate(dock));
        B("freihaendig", "Freihändig", "Freihändig sprechen: Trendo hört zu, schickt nach einer kurzen Pause ab und liest Claudes Antwort vor – bis du es wieder ausschaltest", () => ClaudeHandsFreeToggle(dock));
        return row;
    }

    /// <summary>Werkzeug per Knopf (öffentlich für Tests über das aktive Fenster).</summary>
    public Task ClaudeToolButton(string kind) => Windows.Active?.Id is { } id && _claudeDocks.TryGetValue(id, out var d) ? ClaudeToolButton(d, kind) : Task.CompletedTask;

    async Task ClaudeToolButton(ClaudeDock dock, string kind)
    {
        if (!_chatUis.TryGetValue(dock, out var ui) || ui.Running) return;
        var studio = ChatStudio(dock); var chats = CChats;
        var chat = ui.ChatId is { } cid ? chats.Get(studio, cid) : null;
        string input;
        if (kind == "vorlesen") input = chat?.Messages.LastOrDefault(m => m.Role == "assistant")?.Text is { Length: > 0 } t ? ClaudeTools.Strip(t) : "";
        else if (kind == "verbessern")
        {
            var got = PickOverride is { } fake ? await fake(new PickRequest("claude-tool-verbessern", false, false, ["png", "jpg", "jpeg", "webp"])) : null;
            if (got is null && PickOverride is null) got = (await PickOpenFiles(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = "Bild zum Verbessern" })).Select(f => Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(f)).OfType<string>().ToArray();
            input = got is { Length: > 0 } ? got[0] : "";
        }
        else input = ui.Input.Text?.Trim() ?? "";
        if (input.Length == 0) { ui.Input.PlaceholderText = kind == "vorlesen" ? "Noch keine Antwort zum Vorlesen." : "Beschreib zuerst hier, was entstehen soll – dann noch einmal auf den Knopf."; ui.Input.Focus(); return; }
        if (chat is null) { chat = chats.Create(studio, ClaudeChats.TitleOf(kind == "vorlesen" ? "Vorlesen" : input), ClaudeChatRoot(dock.Studio), ClaudeStudioProjectFolder(dock)); ui.ChatId = chat.Id; }
        var label = ClaudeTools.Kinds[kind].Label;
        if (kind == "verbessern") { var dst = Path.Combine(chat.Folder, "anhang", Path.GetFileName(input)); Directory.CreateDirectory(Path.GetDirectoryName(dst)!); if (!File.Exists(dst)) File.Copy(input, dst); input = "anhang/" + Path.GetFileName(dst); }
        var file = $"medien/{kind}-{DateTime.Now:yyyyMMdd-HHmmss}{ClaudeTools.Kinds[kind].Ext}";
        chats.Add(studio, chat.Id, new ClaudeChats.Msg("user", (kind is "bild" or "video" or "musik" ? $"{label}: " : "") + (kind == "vorlesen" ? "Letzte Antwort vorlesen" : input), [], DateTimeOffset.Now));
        // T-0792 (N9): Abbruch über den vorhandenen Knopf ■ „Anhalten“ (Senden-Knopf bei leerem Feld) – dazu bekommt der Werkzeuglauf ein eigenes Token
        ui.Input.Text = ""; ui.Running = true; var toolCts = ui.Cts = new CancellationTokenSource();
        ui.Send.Content = "■"; ToolTip.SetTip(ui.Send, "Anhalten"); Avalonia.Automation.AutomationProperties.SetName(ui.Send, "Anhalten");
        RenderChatList(dock); RenderChat(dock);
        var status = new TextBlock { Name = "claude-tool-status", Text = $"{label} … (kostenlos auf diesem PC)", Foreground = ClaudeAccent, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        ui.Log.Children.Add(NieKuerzen(status));
        var (ok, msg) = await KiToolRun(kind, input, chat.Folder, file, DraftRoot(chat.Id), toolCts.Token, t => { status.Text = t + " Zum Anhalten: ■ neben dem Eingabefeld."; status.Foreground = SchriftFarbe("#FACC15"); });
        ui.Running = false; if (ReferenceEquals(ui.Cts, toolCts)) ui.Cts = null; toolCts.Dispose();
        ui.Send.Content = "↑"; ToolTip.SetTip(ui.Send, "Senden (Enter) · neue Zeile mit Umschalt+Enter"); Avalonia.Automation.AutomationProperties.SetName(ui.Send, "Senden");
        var draft = Path.Combine(DraftRoot(chat.Id), file.Replace('/', Path.DirectorySeparatorChar));
        if (ok) ui.Drafts.Add(new ClaudeDraft(kind, input, file, draft, chat.Folder, chat.Id));
        chats.Add(studio, chat.Id, new ClaudeChats.Msg("assistant", ok ? $"{label}: Entwurf fertig – sieh ihn dir an und übernimm ihn, wenn er passt." + (msg.Length > 0 ? " ⚠ " + msg : "") : "⚠ " + msg, [], DateTimeOffset.Now, null, 0, null, null, "KI-Bibliothek (auf diesem PC)"));
        RenderChatList(dock); RenderChat(dock);
        if (ok && kind == "vorlesen" && !_opt.Isolated) Launch(draft); // vorlesen: gleich anhören
    }

    /// <summary>Diktieren: einmal klicken startet die Aufnahme (Mikrofon, FFmpeg), noch einmal klicken beendet sie – der erkannte Text steht dann im Eingabefeld.</summary>
    Process? _dictation; string? _dictationFile;
    public Task ClaudeDictate() => Windows.Active?.Id is { } id && _claudeDocks.TryGetValue(id, out var d) ? ClaudeDictate(d) : Task.CompletedTask;
    async Task ClaudeDictate(ClaudeDock dock)
    {
        if (!_chatUis.TryGetValue(dock, out var ui)) return;
        var btn = dock.Panel.GetLogicalDescendantsOf<Button>().FirstOrDefault(b => b.Name == "claude-tool-diktieren");
        if (DictateOverride is { } o) { if (await o() is { Length: > 0 } t) ui.Input.Text = ((ui.Input.Text ?? "") + " " + t).Trim(); return; }
        if (_opt.Isolated) { ui.Input.PlaceholderText = "Testmodus: Diktieren nimmt nichts auf."; return; }
        if (_dictation is null)
        {
            if (FfmpegPath is not { } ff) { ui.Input.PlaceholderText = "Zum Diktieren braucht Trendo FFmpeg (unter „Programme“ einrichten)."; return; }
            var mic = DesktopCapture.Devices(ff).Microphones.FirstOrDefault();
            if (mic is null) { ui.Input.PlaceholderText = "Kein Mikrofon gefunden."; return; }
            _dictationFile = Path.Combine(Path.GetTempPath(), "trendo-diktat-" + Guid.NewGuid().ToString("N") + ".wav");
            var psi = new ProcessStartInfo(ff) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardError = true };
            foreach (var a in new[] { "-hide_banner", "-y", "-f", "dshow", "-i", "audio=" + mic.Id, "-ac", "1", "-ar", "16000", "-c:a", "pcm_s16le", _dictationFile }) psi.ArgumentList.Add(a);
            _dictation = Process.Start(psi); _dictation?.BeginErrorReadLine();
            if (btn is not null) btn.Content = "Fertig";
            ui.Input.PlaceholderText = "Ich höre zu … zum Beenden auf „Fertig“ klicken.";
            return;
        }
        try { _dictation.StandardInput.Write('q'); _dictation.StandardInput.Flush(); await _dictation.WaitForExitAsync(new CancellationTokenSource(5000).Token); } catch (Exception e) when (e is IOException or InvalidOperationException or OperationCanceledException) { try { _dictation.Kill(); } catch (InvalidOperationException) { } }
        _dictation = null; if (btn is not null) btn.Content = "Diktieren";
        if (_dictationFile is not { } wav || !File.Exists(wav)) { ui.Input.PlaceholderText = "Die Aufnahme hat nicht geklappt."; return; }
        ui.Input.PlaceholderText = "Wird erkannt …";
        var tmp = Path.Combine(Path.GetTempPath(), "trendo-diktat-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tmp); File.Move(wav, Path.Combine(tmp, "diktat.wav"));
        var (ok, msg) = await KiToolRun("mitschreiben", "diktat.wav", tmp, "diktat.txt");
        var txt = Path.Combine(tmp, "diktat.txt");
        if (ok && File.Exists(txt)) ui.Input.Text = ((ui.Input.Text ?? "") + " " + File.ReadAllText(txt).Trim()).Trim();
        else ui.Input.PlaceholderText = msg;
        try { Directory.Delete(tmp, true); } catch (IOException) { }
    }
}
