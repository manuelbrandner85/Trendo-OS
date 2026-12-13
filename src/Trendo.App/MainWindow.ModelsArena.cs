using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829b (STUDIO-MODELS-01): „KI-Modelle vergleichen“ als Arbeitsfläche – unten eine Eingabe, darüber die Antworten nebeneinander (laufend, während sie entstehen),
/// blind oder offen, Abstimmung mit Auflösung, links der Verlauf, eigene Rangliste. Gefragt wird nur über den gemeinsamen KI-Kern; Modelle auf diesem PC nacheinander.</summary>
public partial class MainWindow
{
    // ---------------- Zustand ----------------

    /// <summary>Laufende Frage: Stellen so, wie sie gezeigt werden (0 = A).</summary>
    sealed class ArenaLive(ProgramDocument doc, int? at, string question, string image, IReadOnlyList<string> names, bool blind, bool follow)
    {
        public readonly ProgramDocument Doc = doc; public readonly int? At = at;
        public readonly string Question = question, Image = image; public readonly bool Blind = blind, Follow = follow;
        public readonly IReadOnlyList<string> Names = names;
        public readonly StringBuilder[] Texts = [.. names.Select(_ => new StringBuilder())];
        public readonly string[] States = [.. names.Select(_ => "wartet")];
        public readonly TextBlock?[] Bodies = new TextBlock?[names.Count], Heads = new TextBlock?[names.Count];
        public bool Posted;
    }

    CancellationTokenSource? _arenaCts; ArenaLive? _arenaLive; ProgramDocument? _arenaDoc;
    /// <summary>Dokument, zu dem die laufende Frage oder Fragenreihe gehört; null, solange nur Modelle gesucht werden.</summary>
    ProgramDocument? _modelsRunDoc;
    /// <summary>Ist dieses Dokument gerade belegt? Ein anderes Dokument bleibt bedienbar, nur fragen kann immer bloß eins.</summary>
    bool ArenaBusy(ProgramDocument d) => _modelsBusy && (_modelsRunDoc is null || ReferenceEquals(_modelsRunDoc, d));
    string ArenaBusyText(ProgramDocument d) => _modelsRunDoc is { } r && !ReferenceEquals(r, d) ? $"In „{r.Title}“ antworten gerade KIs – einen Moment, oder dort „Abbrechen“ drücken." : "Es wird schon gefragt – einen Moment.";
    /// <summary>Gezeigtes Gespräch (erste Runde); null = das neueste, -1 = leere neue Frage.</summary>
    int? _arenaAt;
    string _arenaView = "chat"; bool _arenaFollow, _arenaSourcesOpen, _arenaToRound, _arenaBlindRank; string? _arenaFocus; string _arenaImage = "";

    /// <summary>Läuft gerade eine Frage?</summary>
    public bool ModelsAsking => _arenaCts is not null;
    /// <summary>Laufende Frage abbrechen: Es wird nichts übernommen, die Frage bleibt im Feld.</summary>
    public void ModelsAskCancel() => _arenaCts?.Cancel();
    /// <summary>Läuft gerade eine Fragenreihe?</summary>
    public bool ModelsBatchRunning => _modelsCts is not null;

    static bool ModelsOpen(ProgramDocument d) => d.Flag("open");
    /// <summary>Sterne zusätzlich zur Stimme: alte Vergleiche behalten sie, neue beginnen ohne.</summary>
    static bool ModelsStars(ProgramDocument d) => !d.Data.ContainsKey("starsOn") || d.Flag("starsOn");
    static string ModelsLabel(string key) => key.IndexOf('|') is var i and >= 0 ? key[..i] + " · " + key[(i + 1)..] : key;

    static KiBackendsShared.Tuning? ModelsTuning(ProgramDocument d, string key)
    {
        if (d.Data["tuning"] is not JsonObject all || all[key] is not JsonObject o) return null;
        double? t = double.TryParse(Js(o["temp"]).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v is >= 0 and <= 2 ? v : null;
        int? n = int.TryParse(Js(o["len"]), out var l) && l is >= 16 and <= 32000 ? l : null;
        return t is null && n is null ? null : new(t, n);
    }

    // ---------------- Fragen ----------------

    /// <summary>Eine Frage an genau ein Modell über den gemeinsamen Kern. Passt ein Modell auf diesem PC nicht neben die schon geladenen dieses Vergleichs, kommen die vorher aus dem Grafikspeicher.</summary>
    async Task<KiAnswer> ModelsAskOne(ProgramDocument d, string key, IKiBackend b, string question, IReadOnlyList<(string Question, string Answer)> history, KiAttachment? image, Action<string>? onText, CancellationToken ct)
    {
        var model = key[(key.IndexOf('|') + 1)..]; var remote = b is IRemoteKiBackend;
        if (b is IModelMemoryBackend mem && ModelsMayAsk(d, key, b))
        {
            var ours = ModelsPicked(d).Where(k => k.StartsWith(b.Name + "|", StringComparison.Ordinal)).Select(k => k[(k.IndexOf('|') + 1)..]).ToHashSet();
            var loaded = await mem.LoadedAsync(ct);
            if (loaded.Any(l => l.Name != model && ours.Contains(l.Name)) && loaded.All(l => l.Name != model))
                foreach (var off in ModelArena.UnloadBefore(model, await mem.SizeAsync(model, ct), loaded, ours, VramGb)) await mem.UnloadAsync(off, ct);
        }
        if (!ModelsMayAsk(d, key, b)) throw new InvalidOperationException("Diese KI ist nicht ausgewählt oder nicht freigegeben."); // letzte Sperre vor dem Senden, egal auf welchem Weg
        KiBackendsShared.Tune = remote ? null : ModelsTuning(d, key); // gilt nur in diesem Ablauf
        var system = d.Text("system").Trim();
        var core = new IntelligenceCore(_core.DataRoot, _core.Audit, () => [b is IKiFailoverBackend ? new ModelsPinned(b, model) : b]); // derselbe Kern wie überall, auf diese eine Quelle beschränkt
        return await core.AskAsync(new KiRequest(remote ? ModelArena.WithHistory(history, question) : question, system.Length > 0 ? system : IntelligenceCore.DefaultSystem, model,
            History: remote || history.Count == 0 ? null : [.. history.SelectMany(h => new[] { new KiMessage("user", h.Question), new KiMessage("assistant", h.Answer) })],
            UseKnowledge: false, AllowRemote: true, Attachments: image is null ? null : [image], OnText: onText), ct);
    }

    /// <summary>Seite neu zeichnen; während eines Klicks oder offenen Menüs erst danach.</summary>
    void ModelsRedraw() { if (T29Busy()) T29Later(() => T29Redraw(ModelsKey)); else T29Redraw(ModelsKey); }

    /// <summary>Stellt die Frage nacheinander an jedes gewählte Modell – in der gemischten Reihenfolge, in der die Antworten stehen, damit auch das Tempo nichts verrät.
    /// Rückgabe: hat mindestens eine KI geantwortet?</summary>
    public async Task<bool> ModelsAsk(ProgramDocument d)
    {
        bool No(string why) { _progMsg[ModelsKey] = why; ModelsRedraw(); return false; }
        if (_modelsBusy) return No(ArenaBusyText(d));
        var q = d.Text("question").Trim();
        if (q.Length == 0) { _arenaFocus = "models-question"; return No("Schreib zuerst eine Frage."); }
        var rounds = ModelsRounds(d); var last = ArenaShown(d, rounds).End;
        var follow = _arenaFollow && last >= 0 && rounds[last].Answers.Count > 0;
        // Nachfrage: nur an KIs, die jetzt ausgewählt sind; null = nicht mehr ausgewählt
        var chosen = ModelsPicked(d); var picked = follow ? ModelArena.StillPicked(rounds[last], chosen, ModelsLabel) : chosen;
        if (follow && picked.Any(k => k is null) && (!rounds[last].Revealed || picked.All(k => k is null)))
        {
            // blind: alle oder keine – eine einzelne Absage verriete, hinter welchem Buchstaben die fehlende KI steckt
            _arenaSourcesOpen = true; return No(ArenaMissingText(rounds[last], chosen) + (rounds[last].Revealed ? "" : " Damit der Vergleich blind bleibt, wurde keine gefragt."));
        }
        if (picked.Count == 0) { _arenaSourcesOpen = true; return No("Wähle zuerst die KI-Quellen aus: oben „Modelle suchen“, dann zwei anhaken."); }
        var backends = ModelsBackends();
        if (ModelsUnreleased(d, picked.OfType<string>(), backends) is { Count: > 0 } closed) { _arenaSourcesOpen = true; return No(ModelsUnreleasedText(closed)); }
        KiAttachment? image = null;
        if (_arenaImage.Length > 0)
        {
            try { image = KiAttachments.Load(_arenaImage, null, AttachmentToPng); }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException) { return No(ex is InvalidOperationException ? ex.Message : "Das Bild lässt sich nicht öffnen."); }
        }
        // Nachfrage: jede KI bleibt an ihrer Stelle; war das Gespräch schon aufgelöst, ist auch die Nachfrage offen
        var open = follow ? rounds[last].Revealed : ModelsOpen(d);
        var order = follow ? rounds[last].Order : open ? Enumerable.Range(0, picked.Count).ToList() : ModelCompare.RandomOrder(picked.Count); // je Frage neu ausgelost und mit der Runde gespeichert
        string Label(int i) => picked[i] is { } k ? ModelsLabel(k) : rounds[last].Answers[i].Source;
        var live = new ArenaLive(d, follow ? last : null, q, image?.Name ?? "", [.. order.Select(Label)], !open, follow);
        var anchor = follow ? d.List("rounds")[last] : null; // letzte Runde des gezeigten Gesprächs: dahinter gehört die Nachfrage
        var answers = new ModelCompare.Answer[picked.Count];
        string Who(int p) => open ? live.Names[p] : "Antwort " + ModelCompare.Letter(p);
        var cts = _arenaCts = new CancellationTokenSource();
        _modelsBusy = true; _modelsRunDoc = d; _arenaLive = live; _arenaDoc = d; _arenaView = "chat"; _arenaSourcesOpen = false; _arenaToRound = true;
        try
        {
            for (var p = 0; p < order.Count; p++)
            {
                var pos = p; var key = picked[order[p]]; var label = Label(order[p]);
                live.States[p] = "denkt nach"; T29Say(ModelsKey, d, $"{Who(p)} entsteht ({p + 1} von {order.Count}) …"); ModelsRedraw();
                ModelCompare.Answer Fail(string why) => new(label, why, 0, false);
                if (key is null)
                {
                    answers[order[p]] = Fail("Nicht mehr ausgewählt – diese KI wurde nicht gefragt.");
                    lock (live) { live.Texts[p].Clear().Append(answers[order[p]].Text); live.States[p] = "nicht gefragt"; }
                    continue;
                }
                var b = ModelsBackend(backends, key); var model = key[(key.IndexOf('|') + 1)..];
                try
                {
                    if (b is null) answers[order[p]] = Fail("Diese Quelle ist nicht mehr eingerichtet.");
                    else if (!await b.IsUpAsync(cts.Token) || !(await b.ModelsAsync(cts.Token)).Contains(model)) answers[order[p]] = Fail("Quelle oder Modell gerade nicht erreichbar.");
                    else if (image is not null && (b is IRemoteKiBackend || !KiAttachments.IsVisionModel(model))) answers[order[p]] = Fail(b is IRemoteKiBackend ? "Bilder bleiben auf diesem PC – diese Quelle bekommt sie nicht." : "Dieses Modell kann keine Bilder ansehen.");
                    else
                    {
                        using var name = KiActivityHub.Label(open ? "Vergleich" : ArenaSecret + ModelCompare.Letter(p)); // blind: die Fortschrittsanzeige nennt kein Modell
                        var a = await ModelsAskOne(d, key, b, q, follow ? ModelArena.History(rounds, last, label, b is IRemoteKiBackend) : [], image, t => ArenaText(live, pos, t), cts.Token);
                        cts.Token.ThrowIfCancellationRequested();
                        answers[order[p]] = a.Ok && a.Model is { } used && used != model ? Fail($"Es hat ein anderes Modell geantwortet ({used}).") : new(label, a.Text, Math.Round(a.Took.TotalSeconds, 2), a.Ok) { Online = b is IRemoteKiBackend };
                    }
                }
                catch (OperationCanceledException) when (!cts.IsCancellationRequested) { answers[order[p]] = Fail(ModelBatch.TimedOut); } // die Quelle war zu langsam, niemand hat abgebrochen
                catch (Exception ex) when (ex is not OperationCanceledException) { answers[order[p]] = Fail("Fehler: " + KreativSafe.Cut(Trendo.Core.FriendlyError.Say(ex), 200)); }
                cts.Token.ThrowIfCancellationRequested();
                lock (live) { live.Texts[p].Clear().Append(answers[order[p]].Ok || open ? answers[order[p]].Text : "Keine Antwort."); live.States[p] = answers[order[p]].Ok ? "fertig" : "keine Antwort"; }
            }
            var round = new ModelCompare.Round(q, answers, order, new int[answers.Length], open) { Open = open, Follow = follow, Image = live.Image };
            var at = -1;
            d.Edit("Frage gestellt", x =>
            {
                if (x["rounds"] is not JsonArray a) x["rounds"] = a = [];
                at = a.Count;
                if (follow)
                {
                    var i = a.IndexOf(anchor); if (i < 0 && last < a.Count && a[last] is JsonObject o && Js(o["q"]) == rounds[last].Question) i = last; // Stand inzwischen neu geladen
                    if (i >= 0) at = i + 1; else round = round with { Follow = false }; // Gespräch gibt es nicht mehr: eigene Frage
                }
                a.Insert(at, RoundJson(round)); x["question"] = "";
            });
            if (ReferenceEquals(_arenaDoc, d)) { _arenaAt = at; _arenaImage = ""; }
            var ok = answers.Count(a => a.Ok);
            T29Say(ModelsKey, d, ok == 0 ? "Keine Quelle hat geantwortet. Unter „KI-Quellen“ siehst du, was fehlt."
                : $"{ok} von {answers.Length} Antworten da." + (ok < 2 ? " Zum Abstimmen braucht es mindestens zwei." : open ? " Welche ist besser?" : " Stimm ab – danach siehst du, welche KI was geschrieben hat."));
            return ok > 0;
        }
        catch (OperationCanceledException) { if (!T29Gone(ModelsKey, d)) T29Say(ModelsKey, d, "Abgebrochen. Die Frage steht noch im Feld, es wurde nichts übernommen."); return false; }
        finally { _modelsBusy = false; _modelsRunDoc = null; _arenaCts = null; _arenaLive = null; cts.Dispose(); if (ReferenceEquals(_arenaDoc, d)) { _arenaToRound = true; if (T29Writing() is null) _arenaFocus = "models-question"; } ModelsRedraw(); }
    }

    /// <summary>Kennzeichen verdeckter Fragen in der Fortschrittsanzeige (siehe RefreshKiProgress).</summary>
    const string ArenaSecret = "Blindvergleich: Antwort ";

    /// <summary>Welche KIs dieses Gesprächs nicht mehr ausgewählt sind – alphabetisch, ohne Buchstaben, damit verdeckte Runden verdeckt bleiben.</summary>
    static string ArenaMissingText(ModelCompare.Round round, IReadOnlyCollection<string> picked)
    {
        var gone = round.Answers.Where((_, i) => ModelArena.StillPicked(round, picked, ModelsLabel)[i] is null).Select(a => KreativSafe.Cut(a.Source, 80)).Distinct().Order(StringComparer.CurrentCulture).ToList();
        return $"Nicht mehr ausgewählt: {string.Join(", ", gone)}. Hake {(gone.Count == 1 ? "diese KI" : "diese KIs")} bei den Modellen wieder an (fehlt sie dort: „Modelle suchen“) oder stell eine neue Frage.";
    }

    /// <summary>Neues Stück einer Antwort – gebündelt auf die Oberfläche, egal auf welchem Faden es ankommt. Leer = die Quelle beginnt von vorn.</summary>
    void ArenaText(ArenaLive live, int position, string piece)
    {
        lock (live)
        {
            if (piece.Length == 0) { live.Texts[position].Clear(); return; }
            live.Texts[position].Append(piece); live.States[position] = "schreibt";
            if (live.Posted) return; live.Posted = true;
        }
        _ui.Post(() => { lock (live) live.Posted = false; if (ReferenceEquals(_arenaLive, live)) ArenaPaint(live); });
    }

    static void ArenaPaint(ArenaLive live)
    {
        lock (live)
            for (var p = 0; p < live.Names.Count; p++)
            {
                if (live.Bodies[p] is { } t) { t.Text = live.Texts[p].Length > 0 ? live.Texts[p].ToString() : live.States[p] == "wartet" ? "Kommt als Nächstes dran." : "Denkt nach …"; t.Foreground = live.Texts[p].Length > 0 ? Text : T29Muted; }
                if (live.Heads[p] is { } h) h.Text = live.States[p];
            }
    }

    // ---------------- Abstimmen ----------------

    /// <summary>Stimme für das gezeigte Gespräch (Stelle 0 = A, sonst <see cref="ModelCompare.VoteTie"/>/<see cref="ModelCompare.VoteBad"/>). Deckt das ganze Gespräch auf.</summary>
    public void ModelsVote(ProgramDocument d, int round, int choice)
    {
        var rs = ModelsRounds(d);
        if (round < 0 || round >= rs.Count) throw new InvalidOperationException("Diese Frage gibt es nicht.");
        var end = ModelArena.End(rs, round); var voted = ModelArena.Vote(rs[end], choice);
        ArenaStore(d, rs, end, voted, "Abgestimmt");
        _progMsg[ModelsKey] = ModelArena.VoteText(voted) + (voted.Open ? "." : ". Die Namen stehen jetzt über den Antworten.");
        _arenaFollow = false;
    }

    /// <summary>Runde ablegen und die davor im selben Gespräch mit aufdecken.</summary>
    static void ArenaStore(ProgramDocument d, List<ModelCompare.Round> rs, int end, ModelCompare.Round round, string label) => d.Edit(label, x =>
    {
        if (x["rounds"] is not JsonArray a) return;
        a[end] = RoundJson(round);
        for (var i = ModelArena.Start(rs, end); i < end; i++) if (!rs[i].Revealed) a[i] = RoundJson(rs[i] with { Revealed = true });
    });

    void ArenaVote(ProgramDocument d, int choice)
    {
        var rs = ModelsRounds(d); var (_, end) = ArenaShown(d, rs); if (end < 0) throw new InvalidOperationException("Stell zuerst eine Frage.");
        ModelsVote(d, end, choice);
    }

    public void ModelsDeleteChat(ProgramDocument d)
    {
        if (ArenaBusy(d)) throw new InvalidOperationException("Gerade wird gefragt – erst „Abbrechen“ drücken.");
        var rs = ModelsRounds(d); var (start, end) = ArenaShown(d, rs);
        if (start < 0) throw new InvalidOperationException("Hier ist nichts zu löschen.");
        d.Edit("Vergleich gelöscht", x => { if (x["rounds"] is JsonArray a) for (var i = end; i >= start; i--) a.RemoveAt(i); });
        _arenaAt = null; _progMsg[ModelsKey] = "Vergleich gelöscht. Strg+Z holt ihn zurück.";
    }

    /// <summary>Bereich wechseln: chat (Vergleichen), rang (Rangliste), reihe (Fragenreihe), einst (Einstellungen).</summary>
    public void ModelsShow(string view) { _arenaView = view; ModelsRedraw(); }

    void ArenaNew(ProgramDocument d) { _arenaView = "chat"; _arenaAt = -1; _arenaFollow = false; _arenaFocus = "models-question"; ModelsRedraw(); }

    /// <summary>Gezeigtes Gespräch: erste und letzte Runde, (-1, -1) für eine leere neue Frage.</summary>
    (int Start, int End) ArenaShown(ProgramDocument d, List<ModelCompare.Round> rounds)
    {
        if (!ReferenceEquals(_arenaDoc, d)) { _arenaDoc = d; _arenaAt = _arenaLive is { } l && ReferenceEquals(l.Doc, d) ? l.At : null; _arenaFollow = false; _arenaImage = ""; _arenaView = d.List("rounds").Count == 0 && d.Text("question").Length == 0 && d.Text("series").Length > 0 ? "reihe" : "chat"; }
        if (rounds.Count == 0 || _arenaAt == -1) return (-1, -1);
        var at = _arenaAt is { } i && i < rounds.Count ? i : rounds.Count - 1;
        return (ModelArena.Start(rounds, at), ModelArena.End(rounds, at));
    }

    IEnumerable<MenuTop> ModelsMenus(ProgramDocument d)
    {
        var rs = ModelsRounds(d); var (_, end) = ArenaShown(d, rs); var can = end >= 0 && !ArenaBusy(d) && ModelArena.CanVote(rs[end]);
        var vote = new List<MenuCmd>();
        for (var p = 0; p < (end >= 0 ? Math.Min(6, rs[end].Order.Count) : 2); p++) { var pos = p; vote.Add(new("models-key-vote-" + p, $"{ModelCompare.Letter(p)} ist besser", () => ProgramRun(ModelsKey, () => ArenaVote(d, pos)), "Alt+" + (p + 1), () => can && rs[end].Answers[rs[end].Order[pos]].Ok)); }
        vote.Add(new("models-key-tie", "Gleich gut", () => ProgramRun(ModelsKey, () => ArenaVote(d, ModelCompare.VoteTie)), "Alt+0", () => can));
        vote.Add(new("models-key-bad", "Alle schlecht", () => ProgramRun(ModelsKey, () => ArenaVote(d, ModelCompare.VoteBad)), "Alt+9", () => can));
        return
        [
            new("Abstimmen", vote),
            new("Bereich", [
                new("models-key-chat", "Vergleichen", () => ModelsShow("chat"), Checked: () => _arenaView == "chat"),
                new("models-key-rank", "Rangliste", () => ModelsShow("rang"), Checked: () => _arenaView == "rang"),
                new("models-key-batch", "Fragenreihe", () => ModelsShow("reihe"), Checked: () => _arenaView == "reihe"),
                new("models-key-settings", "Einstellungen", () => ModelsShow("einst"), Checked: () => _arenaView == "einst"),
            ]),
        ];
    }

    // ---------------- Arbeitsfläche ----------------

    sealed record ArenaChat(int Start, string Title, string Sub);

    Control ModelsWorkspace(ProgramDocument d)
    {
        var rounds = ModelsRounds(d); var shown = ArenaShown(d, rounds);
        var side = ArenaSide(d, rounds, shown.Start); var main = _arenaView switch { "rang" => ArenaRanking(rounds), "reihe" => ArenaBatch(d), "einst" => ArenaSettings(d), _ => ArenaChatView(d, rounds, shown) };
        var grid = new Grid { Name = "models-workspace", Children = { side, main } };
        bool? narrow = null;
        void Arrange(double w)
        {
            var n = w < 820; if (narrow == n) return; narrow = n;
            grid.ColumnDefinitions = new ColumnDefinitions(n ? "*" : "230,16,*"); grid.RowDefinitions = new RowDefinitions(n ? "Auto,12,*" : "*");
            Grid.SetColumn(main, n ? 0 : 2); Grid.SetRow(main, n ? 2 : 0);
            side.MaxHeight = n ? 190 : double.PositiveInfinity;
        }
        Arrange(1200); grid.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
        T29Refocus(grid, ModelsKey, d, () => { var f = _arenaFocus; _arenaFocus = null; return f; });
        return WorkSurface.Mark(grid, "Antworten mehrerer KIs nebeneinander mit Abstimmung, Verlauf und Rangliste (wie Chatbot Arena)");
    }

    Border ArenaSide(ProgramDocument d, List<ModelCompare.Round> rounds, int shownStart)
    {
        var nav = new StackPanel { Spacing = 2 };
        foreach (var (id, label) in new[] { ("chat", "Vergleichen"), ("rang", "Rangliste"), ("reihe", "Fragenreihe"), ("einst", "Einstellungen") })
        {
            var on = _arenaView == id; var v = id;
            var b = T29Btn("models-view-" + id, label, () => ModelsShow(v)); b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Left;
            b.Background = on ? T29Inner : Brushes.Transparent; b.BorderBrush = on ? PickedRim() : Brushes.Transparent; b.BorderThickness = new Thickness(1); b.FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal;
            if (on) AutomationProperties.SetItemStatus(b, "ausgewählt");
            nav.Children.Add(b);
        }
        var chats = new List<ArenaChat>();
        for (var i = 0; i < rounds.Count; i = ModelArena.End(rounds, i) + 1)
        {
            var end = ModelArena.End(rounds, i); var more = end - i;
            chats.Insert(0, new(i, KreativSafe.Cut(rounds[i].Question.ReplaceLineEndings(" "), 90), ModelArena.VoteText(rounds[end]) + (more == 0 ? "" : more == 1 ? " · 1 Nachfrage" : $" · {more} Nachfragen")));
        }
        var list = T29List(new ListBox { Name = "models-history", ItemsSource = chats, Background = Brushes.Transparent, BorderThickness = new Thickness(0), Padding = new Thickness(0), SelectedItem = chats.FirstOrDefault(c => c.Start == shownStart && (!ArenaBusy(d) || _arenaLive is null)) });
        AutomationProperties.SetName(list, "Verlauf der Vergleiche");
        list.ItemTemplate = new FuncDataTemplate<ArenaChat>((c, _) => c is null ? new Panel() : new StackPanel { Children = {
            new TextBlock { Text = c.Title.Length > 0 ? c.Title : "(ohne Text)", Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis },
            new TextBlock { Text = c.Sub, Foreground = T29Muted, FontSize = Schrift.Hilfe, TextTrimming = TextTrimming.CharacterEllipsis } } });
        list.SelectionChanged += (_, _) => { if (list.SelectedItem is ArenaChat c && c.Start != shownStart && !ArenaBusy(d)) { _arenaAt = c.Start; _arenaView = "chat"; _arenaFollow = false; _arenaToRound = true; _arenaFocus = "models-history"; _ui.Post(ModelsRedraw); } };
        list.IsEnabled = !ReferenceEquals(_arenaLive?.Doc, d);
        var fresh = T29Wide(T29Btn("models-new", "Neue Frage", () => ArenaNew(d), "Beginnt einen neuen Vergleich; die bisherigen bleiben im Verlauf"), !ArenaBusy(d));
        var head = new StackPanel { Spacing = Raster.A8, Children = { nav, fresh, T29Text(null, chats.Count == 0 ? "Verlauf: noch leer" : "Verlauf", T29Muted) } };
        // alles zusammen rollt: in niedrigen Fenstern bliebe dem Verlauf unter den Knöpfen sonst keine Höhe
        return T29Pane(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = new StackPanel { Spacing = Raster.A8, Children = { head, list } } }, "models-side");
    }

    Control ArenaChatView(ProgramDocument d, List<ModelCompare.Round> rounds, (int Start, int End) shown)
    {
        var chat = new StackPanel { Name = "models-chat", Spacing = Raster.A16, Margin = new Thickness(0, 0, Raster.A16, 0) }; Control? focus = null;
        var live = _arenaLive is { } l && ReferenceEquals(l.Doc, d) ? l : null;
        if (shown.Start >= 0 && (live is null || live.Follow)) for (var r = shown.Start; r <= shown.End; r++) chat.Children.Add(focus = ArenaRound(d, rounds[r], r, r == shown.End));
        if (live is not null) chat.Children.Add(focus = ArenaLiveRound(live));
        var picked = ModelsPicked(d);
        if (chat.Children.Count == 0)
            chat.Children.Add(new StackPanel { Name = "models-empty", Spacing = Raster.A8, MaxWidth = 560, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 48, 0, 0), Children = {
                T29Text(null, "Welche KI antwortet besser?", Text, Schrift.Abschnitt, true),
                T29Text(null, (picked.Count < 2 ? "Hak oben mindestens zwei Modelle an und stell unten eine Frage. " : "Stell unten eine Frage. ") + (ModelsOpen(d) ? "Die Namen stehen gleich über den Antworten." : "Du siehst die Antworten als A und B, erst nach deiner Stimme auch die Namen."), T29Muted, Schrift.Text) } });
        var sv = new ScrollViewer { Name = "models-scroll", Content = chat, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        if (_arenaToRound && focus is { } f)
        {
            _arenaToRound = false;
            sv.AttachedToVisualTree += (_, _) => UiThread.Post(() => { if (sv.IsAttachedToVisualTree() && f.TranslatePoint(default, chat) is { } at) sv.Offset = new Vector(0, at.Y); }, Avalonia.Threading.DispatcherPriority.Background);
        }
        var g = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), Children = { ArenaSources(d, false) } };
        Grid.SetRow(sv, 1); sv.Margin = new Thickness(0, Raster.A12); g.Children.Add(sv);
        var below = new StackPanel { Spacing = Raster.A8, Margin = new Thickness(0, 0, Raster.A8, 0) };
        if (live is null && shown.End >= 0 && ModelArena.CanVote(rounds[shown.End])) below.Children.Add(ArenaVoteBar(d, rounds[shown.End], shown.End));
        below.Children.Add(ArenaComposer(d, rounds, shown, picked.Count)); Grid.SetRow(below, 2); g.Children.Add(below);
        return T29Pane(g, "models-main");
    }

    static Control ArenaQuestion(string q, string image) => new Border { HorizontalAlignment = HorizontalAlignment.Right, MaxWidth = 640, Background = T29Inner, BorderBrush = Edge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(Raster.Ecke), Padding = new Thickness(Raster.A12, Raster.A8),
        Child = new StackPanel { Spacing = 4, Children = { new SelectableTextBlock { Text = q, Foreground = Text, FontSize = Schrift.Text, TextWrapping = TextWrapping.Wrap }, new TextBlock { Text = "Mit Bild: " + image, IsVisible = image.Length > 0, Foreground = T29Muted, FontSize = Schrift.Hilfe } } } };

    /// <summary>Antworten nebeneinander; wird es schmal, untereinander.</summary>
    static Grid ArenaColumns(IReadOnlyList<Control> cells)
    {
        var g = new Grid { ColumnSpacing = Raster.A12, RowSpacing = Raster.A12 }; foreach (var c in cells) g.Children.Add(c); var had = 0;
        void Arrange(double w)
        {
            var n = Math.Clamp((int)(w / 260), 1, Math.Max(1, cells.Count)); if (n == had) return; had = n;
            g.ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", n))); g.RowDefinitions = new RowDefinitions(string.Join(",", Enumerable.Repeat("Auto", Math.Max(1, (cells.Count + n - 1) / n))));
            for (var i = 0; i < cells.Count; i++) { Grid.SetColumn(cells[i], i % n); Grid.SetRow(cells[i], i / n); }
        }
        Arrange(Math.Min(4, cells.Count) * 260); g.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
        return g;
    }

    static Border ArenaCard(Control child, bool best = false) => new() { Background = T29Inner, BorderBrush = best ? T29Good : Edge, BorderThickness = new Thickness(best ? 2 : 1), CornerRadius = new CornerRadius(Raster.Ecke), Padding = new Thickness(Raster.A12), Child = child };

    StackPanel ArenaRound(ProgramDocument d, ModelCompare.Round round, int r, bool newest)
    {
        var reselect = false;
        var sp = new StackPanel { Name = "models-round-" + r, Spacing = Raster.A12, Children = { ArenaQuestion(round.Question, round.Image) } };
        if (round.Order.Count == 0) { sp.Children.Add(T29Text(null, "⚠ Die Antworten dieser Runde sind beschädigt und lassen sich nicht zeigen.", T29Warn)); return sp; }
        var stars = ModelsStars(d) || round.Stars.Any(s => s > 0); var cells = new List<Control>();
        for (var p = 0; p < round.Order.Count; p++)
        {
            var i = round.Order[p]; var a = round.Answers[i]; var pos = p; var best = round.Revealed && round.Vote == i;
            var col = new StackPanel { Spacing = Raster.A8 };
            col.Children.Add(new TextBlock { Name = $"models-head-{r}-{p}", Text = $"Antwort {ModelCompare.Letter(p)}" + (round.Revealed ? " – " + a.Source : ""), Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
            if (best) col.Children.Add(T29Text(null, "✓ Deine Wahl", T29Good, bold: true));
            col.Children.Add(a.Ok ? new SelectableTextBlock { Name = $"models-text-{r}-{p}", Text = KreativSafe.Cut(a.Text.Trim(), 12000), Foreground = Text, FontSize = Schrift.Text, LineHeight = 20, TextWrapping = TextWrapping.Wrap }
                : T29Text($"models-text-{r}-{p}", "⚠ Keine Antwort" + (round.Revealed ? ": " + a.Text : "."), T29Warn, Schrift.Text));
            if (!a.Ok && round.Revealed && newest && ModelArena.StillPicked(round, ModelsPicked(d), ModelsLabel)[i] is null && !ArenaBusy(d) && !reselect)
            { reselect = true; col.Children.Add(T29Btn("models-round-reselect", "Wieder auswählen …", () => { _arenaSourcesOpen = true; ModelsRedraw(); }, "Öffnet die Auswahl der Modelle")); }
            // Dauer und Tempo könnten das Modell verraten – sie stehen erst nach der Auflösung da
            if (a.Ok && round.Revealed) col.Children.Add(T29Text($"models-time-{r}-{p}", $"{a.Seconds.ToString("0.0", De)} s · {ModelCompare.Words(a.Text)} Wörter · {ModelCompare.WordsPerSecond(a).ToString("0.0", De)} Wörter/s"));
            if (a.Ok && stars)
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 }; var have = round.Stars[i];
                for (var n = 1; n <= 5; n++)
                {
                    var val = n; var star = new Button { Name = $"models-star-{r}-{p}-{n}", Content = n <= have ? "★" : "☆", Padding = new Thickness(6, 2), IsEnabled = !round.Revealed && !ArenaBusy(d), FontSize = Schrift.Zwischentitel, Foreground = n <= have ? T29Gold : T29Muted, Background = Brushes.Transparent, BorderThickness = new Thickness(0) };
                    ToolTip.SetTip(star, $"{n} von 5 Sternen"); AutomationProperties.SetName(star, $"Antwort {ModelCompare.Letter(p)}: {n} von 5 Sternen");
                    star.Click += (_, _) => ProgramRun(ModelsKey, () => ModelsRate(d, r, pos, val)); row.Children.Add(star);
                }
                col.Children.Add(row);
            }
            cells.Add(ArenaCard(col, best));
        }
        sp.Children.Add(ArenaColumns(cells));
        if (stars && !round.Revealed) { var rev = T29Btn("models-reveal-" + r, "Nach Sternen aufdecken", () => ProgramRun(ModelsKey, () => ModelsReveal(d, r)), ModelCompare.CanReveal(round) ? "Zeigt die Namen ohne Stimme" : "Gib zuerst jeder Antwort Sterne"); rev.IsEnabled = ModelCompare.CanReveal(round) && !ArenaBusy(d); sp.Children.Add(rev); }
        if (round.Vote is not null) sp.Children.Add(T29Text("models-vote-" + r, ModelArena.VoteText(round), Text, bold: true));
        return sp;
    }

    StackPanel ArenaLiveRound(ArenaLive live)
    {
        var cells = new List<Control>();
        for (var p = 0; p < live.Names.Count; p++)
        {
            var body = live.Bodies[p] = new TextBlock { Name = "models-live-" + p, FontSize = Schrift.Text, LineHeight = 20, TextWrapping = TextWrapping.Wrap };
            var state = live.Heads[p] = T29Text("models-live-state-" + p, "");
            cells.Add(ArenaCard(new StackPanel { Spacing = Raster.A8, Children = { new TextBlock { Name = "models-live-head-" + p, Text = "Antwort " + ModelCompare.Letter(p) + (live.Blind ? "" : " – " + live.Names[p]), Foreground = Text, FontSize = Schrift.Text, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }, state, body } }));
        }
        ArenaPaint(live);
        return new StackPanel { Name = "models-live", Spacing = Raster.A12, Children = { ArenaQuestion(live.Question, live.Image), ArenaColumns(cells) } };
    }

    Border ArenaVoteBar(ProgramDocument d, ModelCompare.Round round, int index)
    {
        var row = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center }; var many = ModelArena.Answered(round) > 2;
        void Add(string name, string label, int choice, string keys) { var b = T29Btn(name, label, () => ProgramRun(ModelsKey, () => ModelsVote(d, index, choice)), keys); b.Margin = new Thickness(4); row.Children.Add(b); }
        for (var p = 0; p < round.Order.Count; p++) if (round.Answers[round.Order[p]].Ok) Add("models-vote-" + ModelCompare.Letter(p).ToLowerInvariant(), ModelCompare.Letter(p) + " ist besser", p, "Alt+" + (p + 1));
        Add("models-vote-tie", "Gleich gut", ModelCompare.VoteTie, "Alt+0"); Add("models-vote-bad", many ? "Alle schlecht" : "Beide schlecht", ModelCompare.VoteBad, "Alt+9");
        return new Border { Name = "models-vote", Child = row };
    }

    ToggleButton ArenaToggle(string name, string label, bool on, string tip, Action click)
    {
        var b = new ToggleButton { Name = name, Content = label, IsChecked = on, FontSize = Schrift.Hilfe, Height = Raster.Knopf, Padding = new Thickness(Raster.A12, 0), CornerRadius = new CornerRadius(Raster.EckeKlein), VerticalContentAlignment = VerticalAlignment.Center,
            BorderThickness = new Thickness(1) };
        // Auswahl als Rand und fette Schrift statt goldener Füllung – Gold bleibt der Hauptaktion
        foreach (var part in new[] { ":checked", ":unchecked", ":checked:pointerover", ":unchecked:pointerover", ":checked:pressed", ":unchecked:pressed" })
        {
            var st = new Avalonia.Styling.Style(x => { var y = Avalonia.Styling.Selectors.OfType<ToggleButton>(x); foreach (var c in part.Split(':', StringSplitOptions.RemoveEmptyEntries)) y = Avalonia.Styling.Selectors.Class(y, ":" + c); return Avalonia.Styling.Selectors.OfType<ContentPresenter>(Avalonia.Styling.Selectors.Template(y)); });
            var picked = part.StartsWith(":checked", StringComparison.Ordinal);
            st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.BackgroundProperty, picked ? T29Inner : Brushes.Transparent)); st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.ForegroundProperty, picked ? Text : T29Muted)); st.Setters.Add(new Avalonia.Styling.Setter(ContentPresenter.BorderBrushProperty, picked ? PickedRim() : Edge));
            b.Styles.Add(st);
        }
        ToolTip.SetTip(b, tip); AutomationProperties.SetName(b, label); b.Click += (_, _) => click();
        return b;
    }

    Border ArenaComposer(ProgramDocument d, List<ModelCompare.Round> rounds, (int Start, int End) shown, int picked)
    {
        var busy = ArenaBusy(d); var mine = _arenaCts is not null && ReferenceEquals(_modelsRunDoc, d); var canFollow = shown.End >= 0 && rounds[shown.End].Answers.Any(a => a.Ok); if (!canFollow) _arenaFollow = false;
        var box = new TextBox { Name = "models-question", Text = d.Text("question"), PlaceholderText = _arenaFollow ? "Nachfrage zum Gespräch" : "Frage an alle gewählten KIs", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 52, MaxHeight = 140, IsEnabled = !mine }; var typing = new T29Stay();
        AutomationProperties.SetName(box, "Deine Frage"); ToolTip.SetTip(box, "Eingabetaste stellt die Frage, Umschalt+Eingabetaste beginnt eine neue Zeile");
        T29Open(box, () => { if ((box.Text ?? "") != d.Text("question")) T29Live(d, typing, "Frage getippt", x => x["question"] = box.Text ?? ""); });
        box.AddHandler(InputElement.KeyDownEvent, (_, e) => { if (e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.None) { e.Handled = true; _ = ModelsAsk(d); } }, RoutingStrategies.Tunnel);
        var left = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
        void Put(Control c) { c.Margin = new Thickness(0, 0, 6, 0); left.Children.Add(c); }
        var open = ModelsOpen(d);
        void Mode(bool o) { if (o != ModelsOpen(d)) ProgramRun(ModelsKey, () => d.Set("open", o, o ? "Offen vergleichen" : "Blind vergleichen")); else ModelsRedraw(); }
        Put(ArenaToggle("models-blind", "Blind", !open, "Die Namen erscheinen erst nach deiner Stimme", () => Mode(false)));
        Put(ArenaToggle("models-open", "Offen", open, "Die Namen stehen gleich über den Antworten", () => Mode(true)));
        if (canFollow) Put(ArenaToggle("models-follow", "Nachfrage", _arenaFollow, "Die nächste Frage gehört zum gezeigten Gespräch; jede KI kennt ihre bisherigen Antworten", () => { _arenaFollow = !_arenaFollow; _arenaFocus = "models-question"; ModelsRedraw(); }));
        Put(T29Btn("models-image", _arenaImage.Length > 0 ? "Bild: " + KreativSafe.Cut(Path.GetFileName(_arenaImage), 24) + " entfernen" : "Bild anhängen …", () => _ = ArenaPickImage(d), "Nur für diese Frage und nur für Bildmodelle auf diesem PC"));
        foreach (var c in left.Children) c.IsEnabled = !busy;
        Button go;
        if (mine) go = T29Btn("models-go-stop", "Abbrechen", ModelsAskCancel, "Es wird nichts übernommen, die Frage bleibt stehen");
        else { go = T29Btn("models-go-ask", "Frage stellen", () => _ = ModelsAsk(d), "Eingabetaste"); go.IsEnabled = !_modelsBusy; go.FontWeight = FontWeight.SemiBold; if (picked > 0 && go.IsEnabled) { go.Classes.Add("accent"); go.Classes.Add("haupt"); } }
        var bar = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { left, Pos(go, 1) } };
        var sp = new StackPanel { Spacing = Raster.A8, Children = { box, bar } }; if (_modelsBusy && !busy) sp.Children.Add(T29Text("models-elsewhere", ArenaBusyText(d)));
        return new Border { Name = "models-composer", Child = sp };
    }

    async Task ArenaPickImage(ProgramDocument d)
    {
        if (_arenaImage.Length > 0) { _arenaImage = ""; ModelsRedraw(); return; }
        if (await PickMediaFile("models-image", "Bild zur Frage", [.. KiAttachments.ImageExtensions.Select(e => "*" + e)]) is not { } f || !ReferenceEquals(_arenaDoc, d)) return; // inzwischen ein anderes Dokument vorn: nicht dort anhängen
        ProgramRun(ModelsKey, () => { if (!KreativSafe.LocalFile(f, KiAttachments.MaxImageBytes) || !KiAttachments.IsImage(f)) throw new ArgumentException("Bitte ein Bild auf diesem Rechner (PNG oder JPG, höchstens 15 MB)."); _arenaImage = f; _progMsg[ModelsKey] = "Das Bild geht mit der nächsten Frage mit – nur an Bildmodelle auf diesem PC."; });
    }

    /// <summary>Modelle wählen: eine Zeile, solange gewählt ist; aufgeklappt alle gefundenen zum Anhaken und was fehlt – mit dem Weg, es zu beheben.</summary>
    Control ArenaSources(ProgramDocument d, bool batch)
    {
        var picked = ModelsPicked(d); var backends = ModelsBackends(); var closed = ModelsUnreleased(d, picked, backends); var wide = _arenaSourcesOpen || picked.Count == 0 || closed.Count > 0;
        var sp = new StackPanel { Name = "models-sources", Spacing = Raster.A8, Margin = new Thickness(0, 0, Raster.A8, 0) };
        var find = T29Btn("models-go-find", _modelsBusy && _modelsRunDoc is null ? "Sucht …" : "Modelle suchen", () => _ = ModelsFind(), "Fragt jede eingerichtete KI-Quelle nach ihren Modellen"); find.IsEnabled = !_modelsBusy;
        if (picked.Count == 0 && find.IsEnabled) { find.Classes.Add("accent"); find.Classes.Add("haupt"); }
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { find } };
        if (picked.Count > 0) { var t = T29Btn("models-go-sources", wide ? "Fertig" : "Ändern", () => { _arenaSourcesOpen = !wide; ModelsRedraw(); }, "Modelle an- oder abhaken"); t.IsEnabled = !ArenaBusy(d); right.Children.Add(t); find.IsVisible = wide; }
        DockPanel.SetDock(right, Avalonia.Controls.Dock.Right);
        sp.Children.Add(new DockPanel { Children = { right, new TextBlock { Name = "models-picked", Text = picked.Count == 0 ? "Keine Modelle gewählt" : (picked.Count == 1 ? "1 Modell: " : $"{picked.Count} Modelle: ") + string.Join(", ", picked.Select(ModelsLabel)), Foreground = Text, FontSize = Schrift.Text, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } } });
        if (!wide) return sp;
        var shown = (_modelsFound ?? []).ToList();
        foreach (var k in picked.Where(k => shown.All(s => s.Key != k))) shown.Add((k, ModelsLabel(k), ModelsBackend(backends, k) is IRemoteKiBackend)); // gewählt, aber noch nicht neu gesucht
        if (shown.Count == 0) sp.Children.Add(T29Text("models-none", _modelsFound is null ? "„Modelle suchen“ zeigt die KIs auf diesem PC und deine verbundenen Zugänge." : "Keine KI gefunden. Richte zuerst eine KI auf diesem PC ein oder verbinde Claude mit deinem Zugang.", T29Muted, Schrift.Text));
        var boxes = new WrapPanel();
        for (var i = 0; i < shown.Count; i++)
        {
            var (key, label, _) = shown[i]; var remote = shown[i].Remote || ModelsBackend(backends, key) is IRemoteKiBackend;
            var cb = new CheckBox { Name = "models-src-" + i, Content = label + (remote ? " (Internet)" : ""), IsChecked = picked.Contains(key) && !closed.Contains(key), IsEnabled = !ArenaBusy(d), Margin = new Thickness(0, 0, 16, 0) };
            if (remote) ToolTip.SetTip(cb, "Deine Fragen, die Anweisung und der bisherige Verlauf mit dieser KI gehen ins Internet");
            cb.IsCheckedChanged += (_, _) => ProgramRun(ModelsKey, () =>
            {
                _arenaSourcesOpen = true; var on = cb.IsChecked == true;
                if (ModelsBackend(ModelsBackends(), key) is IRemoteKiBackend net)
                {
                    if (on && !remote) return; // war beim Zeichnen noch eine KI auf diesem PC: neu zeigen, nicht still freigeben
                    if (on && NurPersonSperre(ModelsKey, "KI im Internet auswählen")) return;
                    ModelsRelease(d, key, net, on);
                }
                if (ModelsPicked(d).Contains(key) == on) return;
                d.Edit("Quellen", x =>
                {
                    var cur = (x["sources"] as JsonArray)?.Select(Js).ToList() ?? [];
                    if (cb.IsChecked == true) { if (!cur.Contains(key)) cur.Add(key); } else cur.Remove(key);
                    x["sources"] = new JsonArray(cur.Select(c => (JsonNode)c).ToArray());
                });
            });
            boxes.Children.Add(cb);
        }
        sp.Children.Add(new ScrollViewer { Content = boxes, MaxHeight = 132, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        if (closed.Count > 0) sp.Children.Add(T29Text("models-release", $"Im Dokument eingetragen, aber auf diesem PC nicht freigegeben: {string.Join(", ", closed.Select(ModelsLabel))}. Erst nach dem Anhaken geht etwas ins Internet.", T29Warn));
        foreach (var m in _modelsMissing) sp.Children.Add(T29Text(null, "⚠ " + m, T29Warn));
        if (_modelsMissing.Count > 0 || _modelsFound is { Count: 0 }) sp.Children.Add(T29Btn("models-go-setup", "KI-Quellen einrichten", () => Show("ki-quellen"), "Eine KI auf diesem PC einrichten oder Claude verbinden"));
        if (picked.Count == 1 && !batch) sp.Children.Add(T29Text(null, "Für einen Vergleich fehlt noch ein zweites Modell.", T29Muted));
        return sp;
    }

    static ScrollViewer ArenaScroll(Control c) => new() { Content = new Border { Padding = new Thickness(0, 0, Raster.A16, 0), Child = c }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };

    Control ArenaBatch(ProgramDocument d) => T29Pane(ArenaScroll(new StackPanel { Spacing = Raster.A16, Children = { ArenaSources(d, true), ModelsBatchCard(d) } }), "models-main");

    /// <summary>Tabelle mit Kopfzeile; die erste Spalte ist breit.</summary>
    static Grid ArenaTable(string name, string[] head, IEnumerable<string[]> rows, string columns)
    {
        var g = new Grid { Name = name, ColumnDefinitions = new ColumnDefinitions(columns) }; var r = 0;
        foreach (var cells in rows.Prepend(head))
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            for (var c = 0; c < cells.Length; c++) { var t = new TextBlock { Text = cells[c], Foreground = r == 0 ? T29Muted : Text, FontSize = r == 0 ? Schrift.Hilfe : Schrift.Text, Margin = new Thickness(0, 4, 8, 4), TextTrimming = TextTrimming.CharacterEllipsis }; Grid.SetColumn(t, c); Grid.SetRow(t, r); g.Children.Add(t); }
            r++;
        }
        return g;
    }

    Control ArenaRanking(List<ModelCompare.Round> rounds)
    {
        var sp = new StackPanel { Name = "models-ranking", Spacing = Raster.A12 }; var ranks = ModelArena.Ranking(rounds, _arenaBlindRank);
        var only = new CheckBox { Name = "models-rank-blind", Content = "Nur Blindstimmen zählen", IsChecked = _arenaBlindRank }; only.IsCheckedChanged += (_, _) => { _arenaBlindRank = only.IsChecked == true; ModelsRedraw(); };
        DockPanel.SetDock(only, Avalonia.Controls.Dock.Right);
        sp.Children.Add(new DockPanel { Children = { only, T29Text(null, "Rangliste aus deinen Stimmen", Text, Schrift.Zwischentitel, true) } });
        if (ranks.Count == 0) sp.Children.Add(T29Text("models-rank-empty", _arenaBlindRank ? "Noch keine Blindstimme in diesem Vergleich." : "Noch keine Stimme. Stell eine Frage und wähl die bessere Antwort – dann entsteht hier die Rangliste.", T29Muted, Schrift.Text));
        else
        {
            sp.Children.Add(ArenaTable("models-rank-table", ["Platz", "KI", "Punkte", "Vergleiche", "Besser", "Gleich", "Schlechter", "Dauer"], ranks.Select((r, i) => new[] { (i + 1).ToString(De), r.Source, r.Points.ToString(De) + (r.Early ? " *" : ""), r.Duels.ToString(De), r.Wins.ToString(De), r.Ties.ToString(De), r.Losses.ToString(De), r.AvgSeconds.ToString("0.0", De) + " s" }), "50,3*,*,*,*,*,*,*"));
            if (ranks.Any(r => r.Early)) sp.Children.Add(T29Text("models-rank-early", $"* Noch unsicher: weniger als {ModelArena.EnoughDuels} Vergleiche."));
            sp.Children.Add(T29Text(null, "1000 Punkte sind der Durchschnitt. Wer 400 Punkte mehr hat, gewinnt etwa zehnmal so oft. Fragen ohne brauchbare Antwort („schlecht“) zählen nicht als Vergleich."));
        }
        var table = ModelCompare.Table(rounds);
        if (table.Any(t => t.Rated > 0))
        {
            sp.Children.Add(T29Line()); sp.Children.Add(T29Text(null, "Sterne", Text, Schrift.Zwischentitel, true));
            sp.Children.Add(ArenaTable("models-table", ["Quelle", "Sterne", "Siege", "Bewertet", "Dauer", "Wörter/s"], table.Select(t => new[] { t.Source, t.Rated > 0 ? t.AvgStars.ToString("0.0#", De) : "–", t.Wins.ToString(De), t.Rated.ToString(De), t.AvgSeconds.ToString("0.0", De) + " s", t.AvgWordsPerSecond.ToString("0.0", De) }), "3*,*,*,*,*,*"));
            sp.Children.Add(T29Text(null, "Sterne = Schnitt deiner Bewertungen; Sieg = beste Bewertung einer Frage (Gleichstand zählt für alle)."));
        }
        return T29Pane(ArenaScroll(sp), "models-main");
    }

    Control ArenaSettings(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "models-settings", Spacing = Raster.A8, MaxWidth = 680, HorizontalAlignment = HorizontalAlignment.Left };
        void Field(string label, Control c, string? hint = null) { sp.Children.Add(T29Text(null, label, Text, Schrift.Text)); AutomationProperties.SetName(c, label); sp.Children.Add(c); if (hint is not null) sp.Children.Add(T29Text(null, hint)); }
        Field("Anweisung an alle KIs", T29Box(d, "system", "models-p-system", "z. B. Antworte kurz und auf Deutsch.", "Anweisung geändert", true), "Alle bekommen dieselbe Frage und dieselbe Anweisung.");
        var stars = new CheckBox { Name = "models-p-stars", Content = "Antworten zusätzlich mit Sternen bewerten", IsChecked = ModelsStars(d) };
        stars.IsCheckedChanged += (_, _) => { if ((stars.IsChecked == true) != ModelsStars(d)) ProgramRun(ModelsKey, () => d.Set("starsOn", stars.IsChecked == true, "Sterne")); };
        sp.Children.Add(stars);
        sp.Children.Add(T29Text("models-order", "Wer A und wer B ist, wird bei jeder Blindfrage neu ausgelost."));
        sp.Children.Add(T29Line()); sp.Children.Add(T29Text(null, "Je Modell auf diesem PC", Text, Schrift.Zwischentitel, true));
        var keys = ModelsPicked(d).Where(k => !(_modelsFound ?? []).Any(f => f.Key == k && f.Remote)).ToList();
        sp.Children.Add(T29Text(null, keys.Count == 0 ? "Noch kein Modell gewählt." : "Leer = Vorgabe des Modells. Claude hat diese Regler nicht."));
        for (var i = 0; i < keys.Count; i++)
        {
            var key = keys[i]; var have = (d.Data["tuning"] as JsonObject)?[key] as JsonObject;
            (TextBox Box, TextBlock Hint) Box(string id, string field, string label, Func<string, string?> bad)
            {
                var f = T29Field(d, ModelsKey, $"models-{id}-{i}", () => field + ":" + key, Js(have?[field]), label, label, v => v.Length > 0 ? bad(v) : null, (x, v) =>
                {
                    if (x["tuning"] is not JsonObject all) { if (v.Length == 0) return; x["tuning"] = all = []; }
                    if (all[key] is not JsonObject o) { if (v.Length == 0) return; all[key] = o = []; }
                    o[field] = v;
                });
                f.Box.Width = 130; AutomationProperties.SetName(f.Box, $"{label} für {ModelsLabel(key)}"); return f;
            }
            var (temp, tempHint) = Box("temp", "temp", "Temperatur", v => double.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && n is >= 0 and <= 2 ? null : "Die Temperatur liegt zwischen 0 und 2. 0 antwortet immer gleich, höhere Werte freier.");
            var (len, lenHint) = Box("len", "len", "Höchstlänge", v => int.TryParse(v, out var n) && n is >= 16 and <= 32000 ? null : "Die Höchstlänge liegt zwischen 16 und 32000 Wortteilen.");
            ToolTip.SetTip(temp, "0 bis 2: 0 antwortet immer gleich, höhere Werte freier"); ToolTip.SetTip(len, "In Wortteilen; 100 sind grob 70 Wörter");
            sp.Children.Add(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto,8,Auto"), Children = { new TextBlock { Text = ModelsLabel(key), Foreground = Text, FontSize = Schrift.Text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }, Pos(temp, 1), Pos(len, 3) } }); sp.Children.Add(tempHint); sp.Children.Add(lenHint);
        }
        sp.Children.Add(T29Line());
        sp.Children.Add(T29Text(null, "Die Dauer hängt auch von deinem Rechner ab. Modelle auf diesem PC antworten nacheinander; passt das nächste nicht mehr in den Grafikspeicher, nimmt Trendo das vorige heraus."));
        return T29Pane(ArenaScroll(sp), "models-main");
    }
}
