using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>CORE-03: 12 KI-Rollen, Team-Abläufe, Aufgaben je Projekt, Speichern nur mit Freigabe.</summary>
public partial class MainWindow
{
    private AgentCenter? _agents;
    public AgentCenter Agents => _agents ??= new AgentCenter(_core.DataRoot, _core.Audit, _core.Approvals, _core.Projects);
    private string _agentRole = "planer", _agentMsg = ""; private string? _agentProject; private bool _agentBusy;
    /// <summary>Wunsch 03.11.2026: Rollen gehören fest zu einem Studio – hier gewählt (leer = allgemeine Rollen).</summary>
    private string? _agentStudio; private bool _agentNewRole;
    /// <summary>Team des Studios (Profi-Team und eigene Rollen) als Claude-Code-Agenten in den Projektordner legen.</summary>
    int ClaudeTeamExport(string folder, string studio) => StudioAgentsExport.Write(folder, Agents.RolesFor(studio), StudioCatalog.For(studio)?.Name ?? studio);

    /// <summary>„👥 Team“ im Studio: „KI einsetzen“ mit dem Team dieses Studios öffnen.</summary>
    public void AgentsForStudio(string? studioId)
    {
        _agentStudio = studioId;
        if (studioId is not null && Agents.RolesFor(studioId) is { Count: > 0 } rs) _agentRole = rs[0].Id;
        Show("ki-rollen");
    }

    private void InitCore03()
    {
        _showMap["ki-rollen"] = AgentsView; KiTabs.Add(("ki-rollen", "Rollen"));
        AgentCenter.StudioName = id => StudioCatalog.For(id)?.Name;
        StudioPages["CORE-03"] = "ki-rollen";
        ExtraPages.Add(("KI-Rollen und Teams", "ki-rollen", ["agent", "rolle", "team", "planer", "texter", "claude code"]));
    }

    public async Task RunAgentAsync(string goal, string? team = null)
    {
        _agentBusy = true;
        try
        {
            if (team is not null) { var r = await Agents.RunTeamAsync(team, goal, Intel, _agentProject, KiModelName); _agentMsg = r.All(t => t.State == AgentTaskState.Fertig) ? $"Team fertig: {r.Count} Schritte." : "Team abgebrochen: " + r[^1].Result; }
            else { var t = await Agents.RunAsync(Agents.Create(_agentRole, goal, _agentProject), Intel, KiModelName); _agentMsg = t.State == AgentTaskState.Fertig ? "Fertig." : t.Result; }
        }
        catch (Exception ex) { _agentMsg = "Hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex); }
        _agentBusy = false;
    }

    private Control AgentsView()
    {
        var sp = new StackPanel { Spacing = 6, Children = { P("Wähle ein Studio – dort arbeitet sein Profi-Team mit. Jede Rolle gehört fest zu einem Studio und hat einen klaren Auftrag. Dateien schreibt eine Rolle nur nach deiner Freigabe.") } };
        var studios = StudioCatalog.ById.Where(kv => StudioTeams.For(kv.Key) is not null || Agents.CustomRoles().Any(r => r.Studio == kv.Key)).OrderBy(kv => kv.Value.Name).ToList();
        var studioBox = new ComboBox { Name = "agent-studio", MinWidth = 260, ItemsSource = new[] { "Allgemeine Rollen (kein Studio)" }.Concat(studios.Select(kv => kv.Value.Name)).ToArray(),
            SelectedIndex = _agentStudio is null ? 0 : 1 + studios.FindIndex(kv => kv.Key == _agentStudio) };
        studioBox.SelectionChanged += (_, _) => { var i = studioBox.SelectedIndex; var ns = i <= 0 ? null : studios[i - 1].Key; if (ns != _agentStudio) AgentsForStudio(ns); }; // nur echte Wechsel
        var newRole = Act("agent-role-new", "+ Eigene Rolle", () => { _agentNewRole = !_agentNewRole; if (!_agentNewRole) LinkClose(AgentRoleLink); Show("ki-rollen"); }); // T-0717: Schließen verwirft den Entwurf (wie vorher)
        foreach (var lk in new[] { AgentGoalLink, AgentRoleLink }) if (LinkRecoveryCard(lk) is { } acard) sp.Children.Add(acard); // T-0717: nicht abgeschickter Auftrag / nicht angelegte Rolle
        sp.Children.Add(new WrapPanel { Children = { studioBox, Spacer(newRole) } });
        if (_agentNewRole) sp.Children.Add(AgentNewRoleCard(studios));
        var roleList = _agentStudio is null ? AgentCenter.Roles.ToList() : Agents.RolesFor(_agentStudio).ToList();
        if (roleList.All(r => r.Id != _agentRole) && roleList.Count > 0) _agentRole = roleList[0].Id;
        if (_agentStudio is { } sid && StudioTeams.For(sid) is { } team0)
            sp.Children.Add(P($"{team0.Name} im Studio „{StudioCatalog.For(sid)?.Name}“: {string.Join(" → ", team0.Roles.Select(r => r.Name))}", Text, 12.5));
        var roles = new WrapPanel();
        foreach (var r in roleList)
        {
            // I2 (07.11.2026): Rollen als Karten mit Anfangsbuchstaben-Abzeichen, Auftrag und Schreibrecht
            var on = _agentRole == r.Id;
            var b = new Button { Name = "role-" + r.Id, Width = 196, Height = 92, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(12),
                HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch, Background = on ? Brush.Parse("#33C9A227") : TileBg, BorderBrush = on ? Accent : EdgeLit, BorderThickness = new Thickness(on ? 2 : 1),
                Content = new StackPanel { Spacing = 3, Children = {
                    new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = {
                        new Border { Width = 26, Height = 26, CornerRadius = new CornerRadius(13), Background = on ? Accent : Brush.Parse("#2AFFFFFF"),
                            Child = new TextBlock { Text = r.Name.Length > 0 ? r.Name[..1].ToUpperInvariant() : "?", Foreground = Brushes.White, FontWeight = FontWeight.Bold, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } },
                        new TextBlock { Text = (r.Id.StartsWith("eigen.") ? "• " : "") + r.Name, Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis } } },
                    new TextBlock { Text = r.Does, Foreground = Muted, FontSize = 10.5, TextWrapping = TextWrapping.Wrap, MaxHeight = 28, TextTrimming = TextTrimming.CharacterEllipsis },
                    new TextBlock { Text = r.MayWriteFiles ? "darf nach Freigabe speichern" : "nur Vorschläge", Foreground = r.MayWriteFiles ? SchriftFarbe("#FACC15") : Muted, FontSize = 9.5 } } } };
            Hover(b);
            ToolTip.SetTip(b, r.Does + (r.Studio is { } rs ? $" · gehört zu „{StudioCatalog.For(rs)?.Name}“" : ""));
            b.Click += (_, _) => { _agentRole = r.Id; Show("ki-rollen"); };
            roles.Children.Add(b);
        }
        sp.Children.Add(roles);
        var cur = roleList.FirstOrDefault(r => r.Id == _agentRole) ?? Agents.RoleOf(_agentRole);
        sp.Children.Add(P($"{cur.Name}: {cur.Does}{(cur.MayWriteFiles ? " · darf nach Freigabe Dateien speichern" : " · schreibt keine Dateien")}", Text, 12));
        if (cur.Id.StartsWith("eigen.")) sp.Children.Add(Act("agent-role-del", "Eigene Rolle entfernen", () => { Agents.RemoveCustomRole(cur.Id); _agentMsg = $"Rolle „{cur.Name}“ entfernt."; Show("ki-rollen"); }));
        var projects = _core.Projects.List();
        var proj = new ComboBox { Name = "agent-project", MinWidth = 220, PlaceholderText = "Projekt (optional)" };
        proj.Items.Add("(kein Projekt)"); foreach (var p in projects) proj.Items.Add(p.Name);
        proj.SelectedIndex = _agentProject is null ? 0 : 1 + projects.ToList().FindIndex(p => p.Id == _agentProject);
        proj.SelectionChanged += (_, _) => _agentProject = proj.SelectedIndex <= 0 ? null : projects[proj.SelectedIndex - 1].Id;
        var goal = new TextBox { Name = "agent-goal", PlaceholderText = "Was soll erledigt werden?", AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 54 };
        var go = new Button { Name = "agent-run", Content = "Rolle starten", Background = Accent, IsEnabled = !_agentBusy };
        var gl = AgentGoalLink; LinkForm(gl, "auftrag", ("goal", goal)); // T-0717: Auftrag als Entwurf (Rückgängig, Notsicherung, Karte)
        go.Click += async (_, _) => { if (string.IsNullOrWhiteSpace(goal.Text)) { _agentMsg = "Bitte zuerst ein Ziel eintragen."; Show("ki-rollen"); return; } go.IsEnabled = false; var g = goal.Text; LinkClose(gl); await RunAgentAsync(g); Show("ki-rollen"); };
        var teams = new WrapPanel();
        List<(string Id, string Name, string[] Roles)> teamList = _agentStudio is { } ts && AgentCenter.Team(AgentCenter.TeamId(ts)) is { } st ? [st] : [.. AgentCenter.Teams];
        foreach (var (id, name, rs) in teamList)
        {
            var b = new Button { Name = "team-" + id, Content = $"Team: {name}", Margin = new Thickness(0, 0, 6, 6), IsEnabled = !_agentBusy };
            ToolTip.SetTip(b, string.Join(" → ", AgentCenter.Stages(rs).Select(st => string.Join(" + ", st.Select(x => Agents.RoleOf(x).Name)))) + " · jede Rolle arbeitet mit Dateien im Projekt und gibt ihr Ergebnis als Datei weiter; Prüfer können zurückgeben");
            // T-0698: Team arbeitet mit Werkzeugen und Datei-Übergabe (statt Textkette), Stopp jederzeit
            b.Click += async (_, _) => { if (string.IsNullOrWhiteSpace(goal.Text)) { _agentMsg = "Bitte zuerst ein Ziel eintragen."; Show("ki-rollen"); return; } b.IsEnabled = false; var g = goal.Text; LinkClose(gl); var run = RunTeamFilesAsync(g, id); Show("ki-rollen"); await run; Show("ki-rollen"); };
            teams.Children.Add(b);
        }
        sp.Children.Add(proj); sp.Children.Add(goal);
        var (gUndo, gRedo) = LinkButtons(gl); // T-0717: neben „Rolle starten“ (keine eigene Zeile – „Einfach“ zeigt so weiter Auftrag und Start direkt)
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { go, gUndo, gRedo } });
        sp.Children.Add(teams);
        if (AgentRunning)
        {
            // T-0698: Stopp jederzeit
            sp.Children.Add(Act("agent-stop", "■ Stopp", () => { StopAgent(); _agentMsg = "Wird angehalten … Was erarbeitet ist, bleibt."; Show("ki-rollen"); }));
            if (AgentLive is { } live && TeamLive is null) sp.Children.Add(P($"Läuft: {live.AgentName} · Schritt {live.Steps} · {live.Log.LastOrDefault()?.Text}", Muted, 11.5));
        }
        sp.Children.Add(new TextBlock { Name = "agent-msg", Text = _agentMsg, Foreground = Text, TextWrapping = TextWrapping.Wrap });
        // T-0741: Fortschritt je Rolle (live, nach Stopp und nach Neustart sichtbar), Freigabe-Frage, Zwischenstand speichern, fortsetzen
        if ((TeamLive is { } tl && (tl.ProjectId == (_agentProject ?? "ki-team") || AgentRunning) ? tl : Agents.TeamRuns(_agentProject ?? "ki-team", 1).FirstOrDefault()) is { } teamRun)
            sp.Children.Add(TeamProgressCard(teamRun));
        sp.Children.Add(H("Aufgaben", 14));
        var tasks = Agents.Tasks(_agentProject).Take(15).ToList();
        if (tasks.Count == 0) sp.Children.Add(P("Noch keine Aufgaben."));
        var i = 0;
        foreach (var t in tasks)
        {
            var n = i++;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            AgentRole role; try { role = Agents.RoleOf(t.RoleId); } catch (InvalidOperationException) { role = new(t.RoleId, "Entfernte Rolle", "", "", false); }
            if (t.ProjectId is not null && role.MayWriteFiles && t.State == AgentTaskState.Fertig)
            {
                var save = new Button { Name = $"agent-save-{n}", Content = "Im Projekt speichern …", Padding = new Thickness(8, 2) };
                save.Click += (_, _) => { var r = Agents.RequestSave(t, $"{role.Id}-{t.Id}.md"); _agentMsg = "Freigabe angefragt – unter „Freigaben“ bestätigen."; Show("ki-rollen"); };
                row.Children.Add(save);
            }
            if (t.State == AgentTaskState.WartetAufFreigabe)
            {
                var ex = new Button { Name = $"agent-exec-{n}", Content = "Speichern (nach Freigabe)", Padding = new Thickness(8, 2) };
                ex.Click += (_, _) => { try { Agents.ExecuteSave(t, $"{role.Id}-{t.Id}.md"); _agentMsg = "Gespeichert."; } catch (ApprovalException) { _agentMsg = "Noch nicht freigegeben. Öffne „Freigaben“."; } Show("ki-rollen"); };
                row.Children.Add(ex);
            }
            if (t.ProjectId is not null && t.State is AgentTaskState.Fertig or AgentTaskState.Gespeichert)
            {
                var gb = new Button { Name = $"agent-claude-{n}", Content = "An Claude Code übergeben", Padding = new Thickness(8, 2) };
                ToolTip.SetTip(gb, "Legt einen Auftrag im Projekt ab – Claude Code arbeitet ihn im Claude-Chat des Studios ab.");
                gb.Click += (_, _) => { _agentMsg = $"Auftrag abgelegt: {Agents.ExportClaudeCodeJob(t)}. Im Claude-Chat des Studios kannst du Claude bitten, ihn abzuarbeiten."; Show("ki-rollen"); };
                row.Children.Add(gb);
            }
            if (t.State == AgentTaskState.Fehler && t.TeamId is { } runId && Agents.CanResume(runId))
            {
                // Alle Studios, Runde 3: abgebrochenen Team-Lauf ab der ersten nicht fertigen Rolle fortsetzen (fertige Ergebnisse bleiben)
                var rb = new Button { Name = $"agent-resume-{n}", Content = "Team-Lauf fortsetzen", Padding = new Thickness(8, 2) };
                ToolTip.SetTip(rb, "Fertige Rollen bleiben – weiter geht es mit dieser Rolle und dem letzten fertigen Ergebnis.");
                rb.Click += async (_, _) =>
                {
                    _agentMsg = "Team-Lauf wird fortgesetzt …"; Show("ki-rollen");
                    try { var r = await Agents.ResumeTeamAsync(runId, Intel, KiModelName); _agentMsg = r.All(x => x.State == AgentTaskState.Fertig) ? $"Team fertig: {r.Count} Rollen." : "Wieder nicht geklappt – die KI antwortet nicht. Später erneut fortsetzen."; }
                    catch (InvalidOperationException e) { _agentMsg = e.Message; }
                    Show("ki-rollen");
                };
                row.Children.Add(rb);
            }
            var del = new Button { Name = $"agent-del-{n}", Content = "Entfernen", Padding = new Thickness(8, 2) };
            del.Click += (_, _) => { Agents.Remove(t.Id); Show("ki-rollen"); };
            row.Children.Add(del);
            var state = t.State switch { AgentTaskState.Fertig => "fertig", AgentTaskState.Fehler => "nicht geklappt", AgentTaskState.Laeuft => "läuft", AgentTaskState.WartetAufFreigabe => "wartet auf Freigabe", AgentTaskState.Gespeichert => $"gespeichert als {t.SavedAs}", _ => "neu" };
            sp.Children.Add(WCard(new StackPanel { Spacing = 3, Children = {
                new TextBlock { Text = $"{role.Name}: {t.Goal}", Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                P($"{state} · {t.Created:dd.MM. HH:mm}{(t.TeamId is null ? "" : " · Team")}{(role.Shape is { Count: > 0 } ? (t.Data is null ? " · Antwortform ungeprüft" : " · ✓ Antwortform geprüft") : "")}", null, 10.5),
                new SelectableTextBlock { Name = $"agent-result-{n}", Text = t.Result.Length > 600 ? t.Result[..600] + " …" : t.Result, Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap },
                row } }));
        }
        return KiPage("KI-Rollen", sp);

        static Control Spacer(Control c) { c.Margin = new Thickness(8, 0, 0, 0); return c; }
    }

    /// <summary>T-0741: Karte „Team-Fortschritt“ – je Rolle wartet/arbeitet/fertig/Fehler/gestoppt mit Zwischenergebnis und Übergabe-Datei;
    /// offene Freigabe (z. B. „im Internet nachlesen“) mit Ja/Nein; nach dem Lauf „Zwischenstand speichern“ und „Team-Lauf fortsetzen“.</summary>
    Control TeamProgressCard(AgentTeamState st)
    {
        var running = AgentRunning && TeamLive?.Id == st.Id && st.State == AgentRunState.Laeuft;
        var box = new StackPanel { Name = "team-progress", Spacing = 4 };
        box.Children.Add(H($"Team „{st.TeamName}“", 14));
        box.Children.Add(P(st.Goal, Text, 12));
        box.Children.Add(new TextBlock { Name = "team-state", Text = running ? "läuft" : $"{AgentCenter.StateLabel(st.State)} · {st.Started:dd.MM. HH:mm}" + (st.Returns > 0 ? $" · Prüfer hat {st.Returns}× zurückgegeben" : ""),
            Foreground = st.State switch { AgentRunState.Fertig => OkBrush, AgentRunState.Fehler => ErrBrush, AgentRunState.Laeuft => Text, _ => WarnBrush }, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        if (running && AgentAsking is { } ask)
        {
            var yes = new Button { Name = "team-approve-yes", Content = "Zustimmen", Padding = new Thickness(10, 3) };
            var no = new Button { Name = "team-approve-no", Content = "Ablehnen", Padding = new Thickness(10, 3), Margin = new Thickness(6, 0, 0, 0) };
            yes.Click += (_, _) => { AnswerAgentApproval(true); Show("ki-rollen"); };
            no.Click += (_, _) => { AnswerAgentApproval(false); Show("ki-rollen"); };
            box.Children.Add(new Border { Name = "team-approve", Padding = new Thickness(10, 8), CornerRadius = new CornerRadius(8), BorderBrush = WarnBrush, BorderThickness = new Thickness(1),
                Child = new StackPanel { Spacing = 4, Children = { P("Eine Rolle braucht deine Zustimmung:", Text, 12), P(ask.Description, Text, 12), P(ask.Preview ?? "", Muted, 11), new StackPanel { Orientation = Orientation.Horizontal, Children = { yes, no } } } } });
        }
        var i = 0;
        List<TeamRoleProgress> roles; lock (st) roles = [.. st.Roles];
        foreach (var r in roles)
        {
            var n = i++;
            var (icon, brush) = r.Status switch
            {
                TeamRoleStatus.Arbeitet => ("▶", (IBrush)Accent), TeamRoleStatus.Fertig => ("✓", OkBrush), TeamRoleStatus.Fehler => ("✕", ErrBrush), TeamRoleStatus.Gestoppt => ("■", WarnBrush), _ => ("○", Muted),
            };
            var head = new TextBlock { Name = $"team-role-{n}", Text = $"{icon} {r.Name} – {AgentCenter.StatusText(r.Status)}" + (r.Steps > 0 ? $" · {r.Steps} Schritte" : "") + (r.Rounds > 1 ? $" · Runde {r.Rounds}" : ""),
                Foreground = brush, FontSize = 12.5, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
            ToolTip.SetTip(head, "Werkzeuge: " + string.Join(", ", r.Tools.Select(AgentTools.Label)));
            var col = new StackPanel { Spacing = 1, Children = { head } };
            if (r.Note.Length > 0) col.Children.Add(new SelectableTextBlock { Name = $"team-role-note-{n}", Text = r.Note, Foreground = Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, MaxHeight = 60 });
            if (r.File is { } f) col.Children.Add(new SelectableTextBlock { Name = $"team-role-file-{n}", Text = "Übergabe-Datei: " + f, Foreground = Muted, FontSize = 10.5 });
            box.Children.Add(new Border { Padding = new Thickness(10, 4), BorderBrush = r.Status == TeamRoleStatus.Arbeitet ? Accent : EdgeLit, BorderThickness = new Thickness(r.Status == TeamRoleStatus.Arbeitet ? 2 : 1, 0, 0, 0), Child = col });
        }
        if (!running)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            row.Children.Add(Act("team-snapshot", "Zwischenstand speichern", () => { SaveTeamSnapshot(st.Id); Show("ki-rollen"); }));
            if (!AgentRunning && Agents.CanResumeTeam(st.Id))
            {
                var rb = new Button { Name = "team-resume", Content = "Team-Lauf fortsetzen", Padding = new Thickness(8, 2) };
                ToolTip.SetTip(rb, "Fertige Rollen und ihre Dateien bleiben – weiter geht es mit der offenen Rolle.");
                rb.Click += async (_, _) => { rb.IsEnabled = false; _agentMsg = "Team-Lauf wird fortgesetzt …"; var t = ResumeTeamFilesAsync(st.Id); Show("ki-rollen"); await t; Show("ki-rollen"); };
                row.Children.Add(rb);
            }
            if (st.Snapshot is { } snap) row.Children.Add(P("Gespeichert: " + snap, Muted, 11));
            box.Children.Add(row);
        }
        return WCard(box);
    }

    /// <summary>Eigene Rolle anlegen – das Studio ist Pflicht (Wunsch 03.11.2026).</summary>
    Control AgentNewRoleCard(List<KeyValuePair<string, StudioInfo>> studios)
    {
        var all = StudioCatalog.ById.OrderBy(kv => kv.Value.Name).ToList();
        var name = new TextBox { Name = "agent-role-name", Watermark = "Name, z. B. Steuerberater-Vorprüfer" };
        var does = new TextBox { Name = "agent-role-does", Watermark = "Was tut die Rolle? (ein Satz)" };
        var focus = new TextBox { Name = "agent-role-focus", Watermark = "Worauf achtet sie besonders? (optional)" };
        var studio = new ComboBox { Name = "agent-role-studio", MinWidth = 240, PlaceholderText = "Studio wählen (Pflicht)", ItemsSource = all.Select(kv => kv.Value.Name).ToArray(),
            SelectedIndex = _agentStudio is null ? -1 : all.FindIndex(kv => kv.Key == _agentStudio) };
        var write = new CheckBox { Name = "agent-role-write", Content = "Darf nach Freigabe Dateien im Projekt speichern", Foreground = Text };
        var save = Act("agent-role-save", "Rolle anlegen", () =>
        {
            try
            {
                var sid = studio.SelectedIndex < 0 ? "" : all[studio.SelectedIndex].Key;
                var r = Agents.AddCustomRole(name.Text ?? "", does.Text ?? "", focus.Text ?? "", sid, write.IsChecked == true, id => StudioCatalog.For(id)?.Name);
                _agentNewRole = false; LinkClose(AgentRoleLink); _agentStudio = sid; _agentRole = r.Id; _agentMsg = $"✓ Rolle „{r.Name}“ gehört jetzt zum Studio „{StudioCatalog.For(sid)?.Name}“.";
            }
            catch (ArgumentException ex) { _agentMsg = ex.Message; }
            Show("ki-rollen");
        }, true);
        var rl = AgentRoleLink; LinkForm(rl, "neu", ("name", name), ("does", does), ("focus", focus)); // T-0717: neue Rolle als Entwurf
        return WCard(new StackPanel { Name = "agent-role-card", Spacing = 6, Children = { H("Eigene Rolle", 14), LinkUndoRow(rl), name, does, focus, studio, write, save } });
    }
}
