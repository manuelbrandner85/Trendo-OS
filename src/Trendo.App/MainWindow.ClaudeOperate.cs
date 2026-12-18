using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Trendo.Core;

namespace Trendo.App;

/// <summary>Claude kennt und bedient jedes Programm (Wunsch 02.11.2026): Trendo liest die offene Seite (Überschriften, Markierung, Felder, Auswahllisten, Knöpfe) und gibt sie
/// Claude mit; Claude kann Felder ausfüllen, Einträge wählen und Knöpfe drücken – erst nach „Ausführen“, Knöpfe mit Wirkung nach außen deutlich markiert.
/// Dazu „✳ Claude fragen“ per Rechtsklick auf alles im Programm und Claude im Menüband jedes Fachprogramms.</summary>
public partial class MainWindow
{
    // ───────────── Claude kennt jedes Programm ─────────────
    (string Page, string Text)? _lastTextSel; // zuletzt markierter Text in einem Eingabefeld (bleibt, auch wenn der Fokus in den Chat wandert)

    void InitClaudeOperate()
    {
        void Remember(object? src)
        {
            if (src is TextBox tb && !InsideClaude(tb) && tb.PasswordChar == default && tb.SelectedText is { Length: > 0 } s) _lastTextSel = (CurrentView, s);
        }
        AddHandler(PointerReleasedEvent, (_, e) => Remember(e.Source), RoutingStrategies.Tunnel | RoutingStrategies.Bubble, true);
        AddHandler(KeyUpEvent, (_, e) => Remember(e.Source), RoutingStrategies.Bubble, true);
        AddHandler(ContextRequestedEvent, OnClaudeContext, RoutingStrategies.Tunnel);
    }

    static bool InsideClaude(Control c) => c.GetSelfAndLogicalAncestors().OfType<Control>().Any(a => a.Name is "claude-dock" or "auftrag-leiste" or "command-palette" or "toast-host" or "claude-plan");

    /// <summary>Was auf der offenen Seite steht – Felder, Auswahllisten, Knöpfe, sichtbare Texte, Markierung (öffentlich für Tests). Geheimnisfelder bleiben draußen.</summary>
    public ClaudeActions.Page? ClaudeReadPage(string page)
    {
        if (ActivePageRoot is not { } root) return null;
        var all = PageControls(root).Where(c => c.IsVisible && !InsideClaude(c)).ToList(); // T-0802: Elemente in ausgeblendeten Bereichen (z. B. anderer Reiter) bleiben sichtbar für Claude, ausführbar erst, wenn bedienbar
        var fields = new List<ClaudeActions.Field>(); var choices = new List<ClaudeActions.Choice>(); var buttons = new List<ClaudeActions.Button>(); var texts = new List<string>();
        var menus = new List<ClaudeActions.Button>();
        var tree = root.GetLogicalDescendants().ToHashSet(); // was im Baum der Seite hängt (Menüleiste); Aufklapp-Menüs eines Knopfs hängen dort nicht
        foreach (var c in all)
            switch (c)
            {
                case TextBox tb when tb.Name is { Length: > 0 } n && ClaudeFrei(tb) && !tb.IsReadOnly && !ClaudePfadfeld(tb) && tb.PasswordChar == default: // T-0813 Korrektur 4: Pfadfelder nie als Feld anbieten
                {
                    var label = tb.PlaceholderText ?? Avalonia.Automation.AutomationProperties.GetName(tb) ?? n;
                    if (ClaudeActions.Secret(label, n)) break;
                    fields.Add(new(n, label, tb.Text ?? "")); break;
                }
                case ComboBox cb when cb.Name is { Length: > 0 } n && ClaudeFrei(cb):
                {
                    var opts = cb.Items.Select(ItemText).Where(x => x.Length > 0).Take(40).ToList();
                    if (opts.Count > 0) choices.Add(new(n, Avalonia.Automation.AutomationProperties.GetName(cb) ?? (ToolTip.GetTip(cb) as string) ?? n, cb.SelectedItem is { } si ? ItemText(si) : null, opts));
                    break;
                }
                case Button b when b.Name is { Length: > 0 } n && ClaudeFrei(b) && !n.StartsWith("claude-", StringComparison.Ordinal) && !n.StartsWith("auftrag-", StringComparison.Ordinal) && n is not ("btn-help" or "ki-menu"):
                {
                    var label = ButtonText(b);
                    if (label.Length is > 0 and <= 60) buttons.Add(new(n, label));
                    break;
                }
                // T-0800: Einträge eines Überlauf-Menüs (MenuFlyout, z. B. „Mehr ▾“) wie Knöpfe – PageControls liefert sie nur unter einem bedienbaren
                // Öffner und Eltern-Eintrag (T-0799 M1), damit gilt im Plan-Weg dieselbe Sperr-Regel wie in der MCP-Brücke.
                // Korrekturrunde 1: nur Aufklapp-Menüs von Knöpfen – die Menüleiste der Hülle spiegelt die Knöpfe nur (die Knöpfe selbst stehen schon
                // in der Liste). Beschriftung sauber (MenuLabel), Menüeinträge hinter den Knöpfen, damit die Liste für Claude nicht von Menüs verdrängt wird.
                case MenuItem mi when (!tree.Contains(mi) || mi.Parent is ContextMenu { Tag: ClaudeKontext }) && mi.Name is { Length: > 0 } n && ClaudeFrei(mi) && !n.StartsWith("claude-", StringComparison.Ordinal) && MenuLabel(mi) is { Length: > 0 and <= 60 } label:
                    menus.Add(new(n, label));
                    break;
                // T-0802 Korrekturrunde 1 (M1): eingeklappte Bereiche – Claude kann sie auf- und zuklappen, damit ihr Inhalt bedienbar wird
                case Expander ex when ex.Name is { Length: > 0 } n && ClaudeFrei(ex) && !n.StartsWith("claude-", StringComparison.Ordinal):
                    buttons.Add(new(n, (ex.IsExpanded ? "Zuklappen: " : "Aufklappen: ") + (ex.Header as string ?? (ex.Header as TextBlock)?.Text ?? n)));
                    break;
                case TextBlock t when t.Text is { Length: >= 3 and <= 160 } s && t.FindLogicalAncestorOfType<Button>() is null && texts.Count < 40 && !texts.Contains(s):
                    texts.Add(s); break;
            }
        fields.AddRange(ClaudeExtraFields(page)); // Programm-eigene Inhalte, die keine Eingabefelder sind (z. B. Level in „Spiele bauen“)
        fields.AddRange(ClaudeMusicFields(page)); // Trendo Musik: Claude als Produzent (Text, Stil, Mastering-Ziel)
        var program = Windows.Active?.Title is { Length: > 0 } wt ? wt : StudioCatalog.NameOf(ModuleOf(page) ?? "", page);
        var title = ClaudeFocus(page) ?? (Programs.ContainsKey(page) && ProgramActive(page) is { } doc ? "Dokument „" + doc.Title + "“" : "");
        var sel = ClaudeSelection(page) ?? (_lastTextSel is { } ls && ls.Page == page ? ls.Text : null);
        return new(program, title, sel, texts, fields, choices, buttons.Concat(menus).GroupBy(b => b.Name).Select(g => g.First()).ToList());
    }

    /// <summary>T-0802: sichtbar heißt – das Element und alle logischen Eltern sind sichtbar (eine ausgeblendete Elternfläche blendet auch ihre Knöpfe aus).
    /// Korrekturrunde 1 (M1): auch ein eingeklappter Expander und ein nicht gewählter Reiter (TabItem) blenden ihren Inhalt aus – sie setzen kein
    /// IsVisible. Hängt das Element im visuellen Baum, muss es außerdem wirklich sichtbar sein (IsEffectivelyVisible).</summary>
    /// <remarks>T-0822: Die ausgeschaltete Knopfleiste (<see cref="BandOffClass"/>) zählt nicht als ausgeblendet – ihre Befehle stehen in der Menüleiste und
    /// bleiben für Claude und die Menü-Spiegel der Bedienstile bedienbar. Ausgeblendete Knöpfe innerhalb der Leiste bleiben ausgeblendet.</remarks>
    public static bool ClaudeSichtbar(Control c)
    {
        var band = false;
        foreach (var a in c.GetSelfAndLogicalAncestors().OfType<Control>())
        {
            if (!ReferenceEquals(a, c) && a.Classes.Contains(BandOffClass)) { band = true; continue; }
            if (!a.IsVisible) return false;
            if (!ReferenceEquals(a, c) && a is Expander { IsExpanded: false } or TabItem { IsSelected: false }) return false;
        }
        return band || !c.IsAttachedToVisualTree() || c.IsEffectivelyVisible;
    }

    /// <summary>T-0802: bedienbar heißt – sichtbar (<see cref="ClaudeSichtbar"/>), selbst und alle logischen Eltern nicht gesperrt; ein Menüeintrag, der im
    /// Systemstil einen Knopf spiegelt (<see cref="OsSpiegel"/>), nur wenn auch dieser Knopf bedienbar ist. Gilt für Plan-Weg, Seitenlesen und Brücke.</summary>
    public static bool ClaudeBedienbar(Control c) => ClaudeSichtbar(c) && ClaudeFrei(c) && (c is not MenuItem { Tag: OsSpiegel s } || ClaudeSichtbar(s.Knopf));

    /// <summary>T-0802: frei heißt – nicht gesperrt, weder selbst noch über eine logische Elternfläche, bei einem Menüspiegel auch der Knopf nicht.
    /// Seitenlesen listet nur freie Elemente (gesperrt = auch für Claude tabu); Elemente in einem ausgeblendeten Bereich (z. B. einem anderen Reiter)
    /// bleiben in der Liste, damit Claude erst den Reiter wählen kann – ausgeführt wird ein Schritt aber nur, wenn er dann <see cref="ClaudeBedienbar"/> ist.</summary>
    public static bool ClaudeFrei(Control c) =>
        c.IsEffectivelyEnabled && c.GetSelfAndLogicalAncestors().OfType<InputElement>().All(a => a.IsEnabled)
        && (c is not MenuItem { Tag: OsSpiegel s } || ClaudeFrei(s.Knopf));

    /// <summary>Alle Elemente der Seite – auch die in Aufklapp-Menüs (Flyout) von Knöpfen, die erst beim Aufklappen sichtbar werden.</summary>
    static IEnumerable<Control> PageControls(Control root)
    {
        foreach (var c in root.GetLogicalDescendants().OfType<Control>())
        {
            yield return c;
            // T-0799 Korrekturrunde 2 (M1): Inhalt eines Aufklapp-Menüs nur, wenn der Öffner selbst bedienbar ist (sichtbar und nicht gesperrt) –
            // sonst umginge Claude eine Sperre der Oberfläche (z. B. in „Einfach“ ausgeblendete Knöpfe)
            if (c is Button { Flyout: not null } opener && !(opener.IsEffectivelyVisible && opener.IsEffectivelyEnabled)) continue;
            if (c is Button { Flyout: Flyout { Content: Control fc } })
                foreach (var f in fc.GetSelfAndLogicalDescendants().OfType<Control>()) yield return f;
            // T-0799 K3: auch Einträge eines Überlauf-Menüs (MenuFlyout, z. B. „Mehr ▾“ im App-Baukasten) – über Name oder Beschriftung auslösbar,
            // ohne dass das Menü offen sein muss
            if (c is Button { Flyout: MenuFlyout mf })
                foreach (var mi in MenuEintraege(mf.Items)) yield return mi;
            // T-0806: Rechtsklick-Menüs mit Kennzeichen (Brief-Felder, Dateibaum) – nur, wenn das Element, an dem das Menü hängt, sichtbar und frei ist
            if (c.ContextMenu is { Tag: ClaudeKontext } cm && c.IsEffectivelyVisible && c.IsEffectivelyEnabled)
                foreach (var mi in MenuEintraege(cm.Items)) yield return mi;
        }
        // Untermenüs nur unter einem sichtbaren, nicht gesperrten Eltern-Eintrag
        static IEnumerable<MenuItem> MenuEintraege(System.Collections.IEnumerable items)
        {
            foreach (var mi in items.OfType<MenuItem>())
            {
                if (!mi.IsVisible) continue;
                yield return mi;
                if (mi.IsEnabled) foreach (var k in MenuEintraege(mi.Items)) yield return k;
            }
        }
    }

    /// <summary>Pause zwischen zwei Bedien-Schritten, damit man sieht, wo Claude arbeitet (Tests: 0).</summary>
    public static int ClaudeStepDelay { get; set; } = 350;

    /// <summary>Claude zeigt, wo es arbeitet: das Element leuchtet kurz mit Gold-Blau-Kante auf.</summary>
    void ClaudeFlash(Control c)
    {
        if (c is TemplatedControl tc)
        {
            var (brush, thick) = (tc.BorderBrush, tc.BorderThickness);
            tc.BorderBrush = GlassEdge; tc.BorderThickness = new Thickness(2.5);
            DispatcherTimer.RunOnce(() => { tc.BorderBrush = brush; tc.BorderThickness = thick; }, TimeSpan.FromMilliseconds(1300));
        }
        else if (c is Border b)
        {
            var (brush, thick) = (b.BorderBrush, b.BorderThickness);
            b.BorderBrush = GlassEdge; b.BorderThickness = new Thickness(2.5);
            DispatcherTimer.RunOnce(() => { b.BorderBrush = brush; b.BorderThickness = thick; }, TimeSpan.FromMilliseconds(1300));
        }
        c.BringIntoView();
        _claudeFlashed = c.Name;
    }
    string? _claudeFlashed;
    /// <summary>Für Tests: zuletzt aufgeleuchtetes Element.</summary>
    public string? ClaudeLastFlashed => _claudeFlashed;

    /// <summary>Genauere Leser für die wichtigsten Programme: was gerade offen bzw. ausgewählt ist (Kalendertag, PDF-Seite, Postfach, 3D-Szene, Programm-Dokument).</summary>
    public string? ClaudeFocus(string page)
    {
        static string Cut(string s, int n) => s.Length > n ? s[..n] + "…" : s;
        switch (page)
        {
            case "pdf" when PdfPath is { } pp: return $"PDF „{Path.GetFileName(pp)}“, Seite {PdfPage + 1} von {PdfPages}";
            case "kalender": return $"Kalender, {CalDay.ToString("dddd, dd.MM.yyyy", De)}, Ansicht {CalMode}" + (CalSelected is { } cs ? $", Termin ausgewählt ({cs})" : "");
            case "posteingang" when Inbox.Count > 0:
                return $"Posteingang mit {Inbox.Count} Mails; neueste: " + string.Join(" · ", Inbox.OrderByDescending(m => m.Date).Take(5).Select(m => $"{Cut(m.From, 30)}: „{Cut(m.Subject, 60)}“" + (m.Seen ? "" : " (ungelesen)")));
            case "3d": return Claude3DFocus(); // Szene mit Maßen, Materialien, Licht, Kamera und wie Claude sie ändert (MainWindow.Claude3D.cs)
        }
        if (page == GK && ClaudeGameFocus() is { } gf) return gf; // Level in voller Länge für Claude
        if (ClaudeMusicFocus(page) is { } mf) return mf; // Trendo Musik (Produzent) und Live streamen (Regie)
        if (Programs.TryGetValue(page, out var spec) && ProgramActive(page) is { } d)
        {
            var parts = d.Data.Select(kv => kv.Value is System.Text.Json.Nodes.JsonArray a ? $"{kv.Key}: {a.Count}" : null).OfType<string>().Take(10).ToList();
            return $"{spec.Title}: Dokument „{d.Title}“" + (parts.Count > 0 ? " (" + string.Join(", ", parts) + ")" : "") + (d.Dirty ? ", ungespeichert" : "");
        }
        return null;
    }

    /// <summary>T-0800 Korrekturrunde 1: lesbare Beschriftung eines Menüeintrags für Claude und die Risiko-/Zustimmungsprüfung – nie „Avalonia.Controls.Grid“,
    /// nie Zugriffs-Unterstriche. Menüleiste der Hülle: Beschriftung des Befehls (<see cref="MenuTag"/>, dieselbe wie am Knopf); sonst der Text aus dem
    /// Kopf (Zeichenkette, AccessText/TextBlock, erstes Textfeld eines Rasters mit Kürzel), ohne „_“-Zugriffszeichen („__“ bleibt „_“).</summary>
    public static string MenuLabel(MenuItem m)
    {
        if (m.Tag is MenuTag t) return t.Cmd.Label;
        var raw = m.Header switch
        {
            string s => s,
            TextBlock tb => tb.Text, // auch AccessText
            Panel p => p.Children.OfType<TextBlock>().FirstOrDefault()?.Text,
            ContentControl { Content: string cs } => cs,
            _ => null,
        } ?? "";
        return raw.Replace("__", "\u0001", StringComparison.Ordinal).Replace("_", "", StringComparison.Ordinal).Replace('\u0001', '_').Trim();
    }

    static string ItemText(object? o) => o switch
    {
        null => "",
        string s => s,
        ContentControl cc => cc.Content as string ?? (cc.Content as TextBlock)?.Text ?? (cc is Button gb && GlyphIcons.GetGlyph(gb) is { } g ? g : null) ?? Avalonia.Automation.AutomationProperties.GetName(cc) ?? cc.Content?.ToString() ?? "", // T-0823i: Einträge mit mehreren Texten (Tage der Terminbuchung) unter ihrem Vorlesenamen
        TextBlock tb => tb.Text ?? "",
        _ => o.ToString() ?? "",
    };

    // ───────────── Claude bedient jedes Programm ─────────────
    sealed record ClaudePlan(string Page, ClaudeActions.Page State, IReadOnlyList<ClaudeActions.Step> Steps, string ChatId)
    {
        /// <summary>T-0813 Korrektur 1 (S2): Plattenwirkung, die die Plan-Karte je Schritt gezeigt hat (Ziel + Text) – nur diese deckt „Ausführen“ ab.
        /// Korrektur 2: je Schritt ersetzt statt angehängt – beim Neuzeichnen zählt nur, was die Karte zuletzt zeigt.</summary>
        public Dictionary<int, string> Gezeigt { get; } = [];
    }

    /// <summary>Plan-Karte im Chat: was Claude im Programm tun möchte – „Ausführen“ oder „Nein“.</summary>
    Control PlanCard(ClaudeDock dock, ChatUi ui, ClaudePlan plan)
    {
        var sp = new StackPanel { Spacing = 6 };
        sp.Children.Add(new TextBlock { Text = $"Claude möchte in „{plan.State.Program}“:", Foreground = CGold, FontSize = 14, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var risky = false;
        for (var i = 0; i < plan.Steps.Count; i++)
        {
            var s = plan.Steps[i]; var r = ClaudeActions.StepRisky(s, plan.State); risky |= r;
            var pv = ClaudeExtraPreview(plan.Page, s) ?? ClaudeMusicPreview(plan.Page, s);
            var pjKarte = s.Kind == "klick" ? PlatteJetzt(s.Target, plan.Page) : null; // T-0813 Korrektur 1 (S2): Seite des Plans, gemerkt für die Prüfung beim Ausführen
            if (pjKarte is not null) plan.Gezeigt[i] = s.Target + " | " + pjKarte; else plan.Gezeigt.Remove(i);
            sp.Children.Add(new TextBlock { Name = $"claude-plan-step-{i}", Text = $"{i + 1}. {ClaudeActions.Describe(s, plan.State)}" + (s.Kind == "klick" && (pjKarte ?? (ClaudeActions.DiskEffectText(s.Target) is { } pw0 ? CodeTreeConsentText(s.Target) ?? pw0 : null)) is { } pw ? $"  ⚠ ändert Dateien: {pw}" : r ? "  ⚠ wirkt nach außen" : ""), /* T-0808: Plattenwirkung in Alltagswörtern */ Foreground = r ? SchriftFarbe("#FFF8B26A") : ClaudeFg, FontSize = 13, TextWrapping = TextWrapping.Wrap });
            if (pv is not null) sp.Children.Add(pv);
        }
        if (risky) sp.Children.Add(new TextBlock { Text = "⚠ Darunter ist etwas, das nach außen wirkt oder sich nicht zurücknehmen lässt (z. B. senden, löschen, kaufen). Es passiert nur, wenn du „Ausführen“ klickst.", Foreground = SchriftFarbe("#FFF8B26A"), FontSize = 12, TextWrapping = TextWrapping.Wrap });
        var run = new Button { Name = "claude-plan-run", Content = risky ? "Ausführen – ich bin einverstanden" : "Ausführen", FontSize = 12.5, Padding = new Thickness(12, 4), Margin = new Thickness(0, 4, 6, 0), Background = ClaudeAccent, Foreground = Brushes.White, CornerRadius = new CornerRadius(8), BorderThickness = new Thickness(0) };
        var no = new Button { Name = "claude-plan-no", Content = "✕ Nein", FontSize = 12.5, Padding = new Thickness(12, 4), Margin = new Thickness(0, 4, 0, 0), Background = Brushes.Transparent, Foreground = ClaudeFg, BorderBrush = GlassEdge, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8) };
        run.Click += async (_, _) => await ClaudeRunPlan(dock, bestaetigt: true);
        no.Click += (_, _) => { ui.Plan = null; CChats.Add(ChatStudio(dock), plan.ChatId, new ClaudeChats.Msg("assistant", "✕ Nicht ausgeführt – im Programm hat sich nichts geändert.", [], DateTimeOffset.Now)); RenderChat(dock); };
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { run, no } });
        return Appear(CGlass(sp, name: "claude-plan"));
    }

    public bool ClaudePlanPending() => ActiveChatUi()?.Plan is not null;
    public Task ClaudeRunPlan() => Windows.Active?.Id is { } id && _claudeDocks.TryGetValue(id, out var d) ? ClaudeRunPlan(d, bestaetigt: true) : Task.CompletedTask; // wie „Ausführen“

    /// <summary>Plan ausführen: Schritt für Schritt auf der Seite (Felder füllen, wählen, klicken). Bei Fachprogrammen danach „Behalten/Verwerfen“ im Programm.</summary>
    async Task ClaudeRunPlan(ClaudeDock dock, bool bestaetigt = false)
    {
        if (!_chatUis.TryGetValue(dock, out var ui) || ui.Plan is not { } plan) return;
        ui.Plan = null;
        if (KiStepPreReject(plan.Page) is { } refusal) // T-0782 (H1b): Plan-Zeilen nie in Programmen nur mit lokaler KI – T-0784: dieselbe Vorab-Ablehnung wie im Wächter, einmal vorab mit EINER Protokollzeile (der Wächter je Schritt protokolliert nichts dazu)
        {
            _core.Audit.Append(Principal.LocalOwner.Name, "claude.plan.lokal", plan.Page);
            CChats.Add(ChatStudio(dock), plan.ChatId, new ClaudeChats.Msg("assistant", "✕ Nicht ausgeführt: " + refusal, [], DateTimeOffset.Now));
            RenderChat(dock); return;
        }
        if (CurrentView != plan.Page) Show(plan.Page);
        var doc = Programs.ContainsKey(plan.Page) ? ProgramActive(plan.Page) : null;
        if (doc is not null) ClaudeChangeBegin(plan.Page, doc);
        var opMark = doc?.Remember(); // T-0728: dieser Plan wird EIN Rückgängig-Schritt
        var before = doc?.Data.ToJsonString();
        var done = new List<string>(); var failed = new List<string>();
        string? stopped = null; var schritt = -1;
        foreach (var s in plan.Steps)
        {
            schritt++;
            // T-0821i Nachtrag (Befund 3): der Plan gehört zu plan.Page – ist inzwischen eine andere Seite offen, endet er (nie Schritte auf der falschen Seite)
            if (CurrentView != plan.Page) { failed.Add(ClaudeActions.Describe(s, plan.State) + " – die Seite wurde gewechselt"); stopped = $"Abgebrochen: Offen ist nicht mehr „{plan.Page}“."; break; }
            var root = ActivePageRoot;
            var target = root is null ? null : PageControls(root).FirstOrDefault(c => c.Name == s.Target && !InsideClaude(c));
            var text = ClaudeActions.Describe(s, plan.State);
            // T-0802: gesperrt oder ausgeblendet – auch nur über eine Elternfläche oder den gespiegelten Knopf – heißt „nicht bedienbar“, nie „erledigt“
            if (target is not null && !ClaudeBedienbar(target)) { failed.Add(text + " – nicht bedienbar (gesperrt oder ausgeblendet)"); continue; }
            // T-0821i (Befund 1): auch nach „Ausführen“ – Befehle nur für die Person (NurPerson) und Speichern/Exporte bei KiNurSicht löst der Plan nicht aus
            if (s.Kind == "klick" && ClaudeNurPerson(CurrentView, target, s.Target) is { } nurPerson) { _core.Audit.Append(Principal.LocalOwner.Name, "claude.nur-person", $"{CurrentView} {s.Target}"); failed.Add(text + " – " + nurPerson); continue; } // T-0821i Nachtrag (Befund 3): die offene Seite zählt
            if (target is not null) { ClaudeFlash(target); if (ClaudeStepDelay > 0) await Task.Delay(ClaudeStepDelay); } // Claude zeigt, wo es arbeitet
            // T-0780 (3. Gegenprüfung): jeder Plan-Schritt durch denselben Wächter wie die MCP-Brücke (Quellen-Sperre, Zitatprüfung, gesperrte Felder) – Verstoß: zurück und Plan endet
            // T-0813 Korrektur 1 (S2): Plattenwirkung direkt vor dem Klick neu prüfen (frühere Schritte können Titel, Ort oder Auswahl geändert haben).
            // Deckt „Ausführen“ genau diese Wirkung nicht ab (nicht auf der Plan-Karte gezeigt oder Plan ohne Klick), fragt die Zustimmungskarte – Nein beendet den Plan.
            if (s.Kind == "klick" && PlatteJetzt(s.Target, plan.Page) is { } pj && !(bestaetigt && plan.Gezeigt.TryGetValue(schritt, out var gz) && gz == s.Target + " | " + pj))
            {
                // T-0813 Korrektur 2: nach „Ja“ noch einmal vergleichen – hat sich das Ziel während der Rückfrage geändert (z. B. Titel, Ort), erneut fragen; nach drei Runden abbrechen
                var zugestimmt = pj; var nein = false; var runden = 0;
                while (true)
                {
                    if (!await BridgeConsent(new BridgeRun { Dock = dock, Folder = "", Page = plan.Page, ChatId = plan.ChatId }, $"{zugestimmt} (Schritt „{text}“)", platte: true))
                    { failed.Add(text + " – nicht bestätigt, nichts geändert"); stopped = "Nicht bestätigt: Der Nutzer möchte das nicht."; nein = true; break; }
                    var jetzt = PlatteJetzt(s.Target, plan.Page);
                    if (jetzt is null || jetzt == zugestimmt) break;
                    if (++runden >= 3) { failed.Add(text + " – das Ziel hat sich während der Rückfrage geändert, nichts geändert"); stopped = "Abgebrochen: Das Ziel hat sich während der Rückfrage mehrmals geändert."; nein = true; break; }
                    zugestimmt = jetzt;
                }
                if (nein) break;
            }
            var ok = false; var nichtBedienbar = false; var seiteWeg = false; string? nurPersonSpaet = null;
            var why = await KiStepGuarded(plan.Page, async () =>
            {
                // T-0802 Korrekturrunde 1 (K1): während der Anzeige-Pause kann sich die Seite ändern – direkt vor dem Klick noch einmal prüfen
                if (target is not null && !ClaudeBedienbar(target)) { nichtBedienbar = true; return; }
                // T-0821i Nachtrag (Befund 3): direkt vor dem Auslösen noch einmal – Seite gewechselt oder Element „nur für die Person“
                if (CurrentView != plan.Page) { seiteWeg = true; return; }
                if (s.Kind == "klick" && ClaudeNurPerson(CurrentView, target, s.Target) is { } np2) { nurPersonSpaet = np2; _core.Audit.Append(Principal.LocalOwner.Name, "claude.nur-person", $"{CurrentView} {s.Target}"); return; }
                switch (s.Kind, target)
                {
                    case ("klick", Expander ex): ex.IsExpanded = !ex.IsExpanded; ok = true; break; // T-0802 Korrekturrunde 1 (M1): Bereich auf-/zuklappen
                    case ("feld", TextBox tb) when tb.IsEffectivelyEnabled && !tb.IsReadOnly && !ClaudePfadfeld(tb): tb.Focus(); tb.Text = s.Value; ok = true; break; // T-0813 Korrektur 4: wie die Brücke – nie in schreibgeschützte oder Pfadfelder // wie getippt – beim Verlassen übernimmt das Programm
                    case ("wahl", ComboBox cb) when cb.IsEffectivelyEnabled && cb.Items.FirstOrDefault(i => ItemText(i).Equals(s.Value, StringComparison.OrdinalIgnoreCase)) is { } item: cb.SelectedItem = item; ok = true; break;
                    case ("klick", Button b) when b.IsEffectivelyEnabled: b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); ok = true; break;
                    case ("klick", MenuItem m) when m.IsEffectivelyEnabled: m.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent)); ok = true; break; // T-0800: Überlauf-Menü (nur unter bedienbarem Öffner gefunden)
                    default: ok = ClaudeApplyExtra(plan.Page, s) || ClaudeMusicApply(plan.Page, s); break;
                }
                await _ui.InvokeAsync(() => { }, DispatcherPriority.Background); // Seite zeichnet sich nach jedem Schritt neu
            });
            if (why is not null) { failed.Add(text + " – zurückgenommen: " + why); stopped = why; break; }
            if (seiteWeg) { failed.Add(text + " – die Seite wurde gewechselt"); stopped = $"Abgebrochen: Offen ist nicht mehr „{plan.Page}“."; break; }
            if (nurPersonSpaet is not null) { failed.Add(text + " – " + nurPersonSpaet); continue; }
            if (nichtBedienbar) { failed.Add(text + " – nicht bedienbar (gesperrt oder ausgeblendet)"); continue; }
            if (ok) done.Add(text); else failed.Add(text);
        }
        if (doc is not null)
        {
            if (doc.Data.ToJsonString() != before) { ClaudeChangeAfter(plan.Page, doc); if (opMark is { } om) doc.Squash(om, ClaudeUndoLabel); _progMsg[plan.Page] = ClaudeNoClicks ? "Claude hat im Programm gearbeitet." : "Claude hat im Programm gearbeitet – oben vergleichen, behalten oder verwerfen."; }
            else _claudeChanges.Remove(plan.Page);
        }
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.bedient", $"{plan.Page} · {done.Count} Schritte" + (plan.Steps.Any(s => ClaudeActions.StepRisky(s, plan.State)) ? " · mit Wirkung nach außen" : ""));
        var msg = "Im Programm erledigt:\n" + string.Join("\n", done.Select(d => "- " + d)) + (failed.Count > 0 ? "\n\n⚠ Nicht möglich (Element nicht mehr da oder gesperrt):\n" + string.Join("\n", failed.Select(f => "- " + f)) : "")
            + (stopped is not null ? "\n\nDer Plan wurde an dieser Stelle beendet." : "");
        if (stopped is not null) _core.Audit.Append(Principal.LocalOwner.Name, "claude.plan.zurueckgerollt", $"{plan.Page} {stopped}");
        CChats.Add(ChatStudio(dock), plan.ChatId, new ClaudeChats.Msg("assistant", msg, [], DateTimeOffset.Now));
        if (CurrentView == plan.Page) Show(plan.Page);
        RenderChat(dock);
    }

    // ───────────── Rechtsklick „✳ Claude fragen“ ─────────────
    /// <summary>Rechtsklick irgendwo im Programm: „✳ Claude fragen“ – in vorhandene Menüs eingefügt, sonst als eigenes kleines Menü. Eingabefelder behalten ihr Menü (dort: Strg+Umschalt+A).</summary>
    void OnClaudeContext(object? sender, ContextRequestedEventArgs e)
    {
        if (e.Source is not Control src || InsideClaude(src) || src.FindLogicalAncestorOfType<TextBox>(true) is not null) return;
        var studio = ClaudeBelongs(CurrentView) ? ClaudeStudioOf(CurrentView) : null;
        var what = ClaudeTargetText(src);
        if (what is null) return;
        MenuItem Item() { var mi = new MenuItem { Name = "claude-context-ask", Header = "Claude fragen", Tag = what }; mi.Click += (s, _) => ClaudeContextAsk((s as MenuItem)?.Tag as string ?? what, studio); return mi; }
        // vorhandenes Menü (eigenes oder eines Elternteils) um den Eintrag ergänzen
        foreach (var c in src.GetSelfAndLogicalAncestors().OfType<Control>())
        {
            if (c.ContextMenu is { } cm) { if (!cm.Items.OfType<MenuItem>().Any(m => m.Name == "claude-context-ask")) cm.Items.Insert(0, Item()); else ((MenuItem)cm.Items.OfType<MenuItem>().First(m => m.Name == "claude-context-ask")).Tag = what; return; }
            if (c.ContextFlyout is MenuFlyout mf) { foreach (var old in mf.Items.OfType<MenuItem>().Where(m => m.Name == "claude-context-ask").ToList()) mf.Items.Remove(old); mf.Items.Insert(0, Item()); return; }
            if (c == ActivePageRoot) break;
        }
        var menu = new ContextMenu { Items = { Item() } };
        menu.Open(src);
        e.Handled = true;
    }

    /// <summary>Was mit Rechtsklick gemeint ist: Text, Listeneintrag, Zelle, Knopf, Bild.</summary>
    static string? ClaudeTargetText(Control src)
    {
        foreach (var c in src.GetSelfAndLogicalAncestors().OfType<Control>().Take(6))
        {
            switch (c)
            {
                case TextBlock t when t.Text is { Length: > 0 } s: return Cut(s);
                case Image img: return "ein Bild" + (ToolTip.GetTip(img) is string tip ? $" ({tip})" : "");
                case ListBoxItem or TreeViewItem or Button or Border:
                    var texts = c.GetLogicalDescendants().OfType<TextBlock>().Select(x => x.Text).Where(x => x is { Length: > 0 }).Take(6).ToList();
                    if (texts.Count > 0) return Cut(string.Join(" · ", texts!));
                    break;
            }
        }
        return null;
        static string Cut(string s) => s.Length > 800 ? s[..800] + " …" : s;
    }

    /// <summary>„✳ Claude fragen“ zu einem Element (öffentlich für Tests): Claude öffnet sich für das Studio der Seite – oder allgemein – mit dem Element im Eingabefeld.</summary>
    public bool ClaudeContextAsk(string what, string? studio = null)
    {
        studio ??= ClaudeBelongs(CurrentView) ? ClaudeStudioOf(CurrentView) : null;
        _core.Audit.Append(Principal.LocalOwner.Name, "claude.rechtsklick", CurrentView);
        var text = $"Zu „{what}“:\n\n";
        if (studio is null)
        {
            if (Windows.Active?.Id is not { } id) return false;
            if (!_claudeDocks.ContainsKey(id)) ClaudeDockToggle(null, text);
            return _claudeDocks.ContainsKey(id);
        }
        return ClaudeOpenFor(studio, text) is not null;
    }
}
