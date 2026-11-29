using System.Net.Http.Headers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Trendo.Core;

namespace Trendo.App;

/// <summary>KI-Bibliothek (Vorgabe 2026-10-26): kostenlose KI nach Arten sortiert (Chat, Bild, Video, Sprache, Vorlesen, Musik …),
/// laden mit einem Klick und direkt in Trendo ausprobieren. Laufzeiten und Modelle kommen nur von den offiziellen Quellen, mit Größen-
/// und Prüfsummenkontrolle, und liegen in „TrendoWerkzeuge/ki“ (geht bei der Deinstallation mit).</summary>
public partial class MainWindow
{
    private KiKind _kiLibKind = KiKind.Chat;
    private string? _kiTry;
    private string _kiLibMsg = "";
    private string? _kiResult;
    /// <summary>Für Tests: ersetzt den Download (Adresse, Dateiname) → (lokale Datei, erwartete SHA-256 oder null).</summary>
    public Func<string, string, Task<(string File, string? Sha256)>>? KiDownloadOverride { get; set; }
    /// <summary>Für Tests: ersetzt das Ausführen einer KI-Laufzeit.</summary>
    public Func<string, IReadOnlyList<string>, string?, Task<Cli.Result>>? KiRunOverride { get; set; }
    /// <summary>T-0792 (N9): laufendes „Ausprobieren“ eines Bildmodells (Abbrechen) und die Warnung „keine Grafikkarte“.</summary>
    CancellationTokenSource? _kiTryCts; string _kiTryCpu = ""; string? _kiTryModel; // T-0792 N2: Kasten nur beim laufenden Modell
    /// <summary>Für Tests: ersetzt das Laden über Ollama (Modell, Fortschritt) → (fertig, letzter Zustand).</summary>
    public Func<string, Action<OllamaPullStep>, Task<(bool Ok, string Last)>>? OllamaPullOverride { get; set; }
    public KiLibraryStore KiStore => new(_deps.ToolsRoot);

    private void InitKiLibrary()
    {
        _showMap["ki-bibliothek"] = KiLibraryView; KiTabs.Add(("ki-bibliothek", "KI-Bibliothek"));
        PageModules["ki-bibliothek"] = "X-05"; // Freie KI-Quellen und Modelle
        ExtraPages.Add(("KI-Bibliothek", "ki-bibliothek", ["bild ki", "video ki", "musik", "sprache", "vorlesen", "diktat", "whisper", "stable diffusion", "modelle", "kostenlos"]));
    }

    public void KiLibraryShow(KiKind kind, string? tryId = null) { _kiLibKind = kind; _kiTry = tryId; _kiResult = null; Show("ki-bibliothek"); }

    private Control KiLibraryView()
    {
        var sp = new StackPanel { Spacing = 8 };
        sp.Children.Add(P("Kostenlose KI für alles – sie läuft auf deinem PC, ohne Konto und ohne Kosten. Wähle eine Art, lade ein Modell mit einem Klick und probiere es gleich hier aus.", Text, 13));
        var kinds = new WrapPanel();
        foreach (var (k, (name, _, _)) in KiLibrary.Kinds)
        {
            var kk = k; var on = k == _kiLibKind;
            var b = new Button { Name = "kilib-kind-" + k, Content = $"{name} ({KiLibrary.OfKind(k).Count()})", Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(12, 6), CornerRadius = new CornerRadius(16),
                Background = on ? Accent : Brush.Parse("#22FFFFFF"), Foreground = on ? Brushes.White : Text };
            b.Click += (_, _) => KiLibraryShow(kk);
            kinds.Children.Add(b);
        }
        sp.Children.Add(kinds);
        var (kindName, _, kindDesc) = KiLibrary.Kinds[_kiLibKind];
        sp.Children.Add(H(kindName, 15));
        sp.Children.Add(P(kindDesc, null, 12));
        if (_kiLibKind is KiKind.Chat or KiKind.Denken) sp.Children.Add(KiStandardLine("kilib-standard")); // T-0703
        if (_kiLibMsg.Length > 0) sp.Children.Add(new TextBlock { Name = "kilib-msg", Text = _kiLibMsg, Foreground = Accent, TextWrapping = TextWrapping.Wrap });

        var store = KiStore;
        var have = LastScan.TryGetValue("ollama", out var ol) && ol.Up ? ol.Models : [];
        var hw = new HardwareInfo(TotalRam, null, 0);
        var standard = _kiLibKind is KiKind.Chat or KiKind.Denken ? KiModelName : null;
        var runtimes = KiLibrary.OfKind(_kiLibKind).Select(m => m.Runtime).Distinct().Select(KiLibrary.RuntimeInfo);
        foreach (var rt in runtimes)
        {
            var ready = rt.Id == KiRuntime.Ollama ? ol.Up : store.RuntimeReady(rt.Id);
            if (ready && rt.Id != KiRuntime.Ollama && !rt.FromVollpaket)
            {
                var rid = rt.Id;
                sp.Children.Add(Row(P($"{rt.Name} ist eingerichtet ({store.RuntimeDir(rid)}).", Text, 11), ConfirmRemoveButton("rt:" + rid, "kilib-rt-remove-" + rid.ToString().ToLowerInvariant(), "ki-bibliothek", () =>
                {
                    try { _kiLibMsg = store.RemoveRuntime(rid, _core.Audit) ? $"{rt.Name} wurde entfernt. Modelle, die es brauchen, laden es beim nächsten Mal neu." : $"{rt.Name} war nicht eingerichtet."; }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _kiLibMsg = $"{rt.Name} ist gerade in Benutzung: {ex.Message}"; }
                    return Task.CompletedTask;
                })));
            }
            sp.Children.Add(P($"Läuft mit {rt.Name} ({rt.License}): {rt.WhatItDoes} " +
                (ready ? "✓ eingerichtet." : rt.FromVollpaket ? (rt.Id == KiRuntime.Ollama ? "Startet automatisch, sobald die Trendo KI läuft." : "Kommt aus dem Vollpaket.") : $"Wird beim ersten Laden mit eingerichtet ({rt.Bytes / (1 << 20)} MB, {(rt.Url is null ? $"offizielle GitHub-Seite {rt.Repo}" : $"offizielles Paket {new Uri(rt.Url).Host}, verlinkt auf github.com/{rt.Repo}")})."), null, 11));
        }
        if (!ol.Up && KiLibrary.OfKind(_kiLibKind).Any(m => m.Runtime == KiRuntime.Ollama)) sp.Children.Add(OllamaHint("ki-bibliothek"));
        // T-0684 (V-06/V-16): Gilt für alle Modelle dieser Art derselbe Satz „So geht's“, steht er einmal über der Liste – nicht auf jeder Karte
        var sameHowTo = KiLibrary.OfKind(_kiLibKind).Select(m => m.HowTo).Distinct().Count() == 1 && KiLibrary.OfKind(_kiLibKind).Count() > 1;
        if (sameHowTo) { var how = P("So geht's: " + KiLibrary.OfKind(_kiLibKind).First().HowTo, null, 11); how.Name = "kilib-howto"; sp.Children.Add(how); }
        foreach (var m in KiLibrary.OfKind(_kiLibKind))
        {
            var fits = hw.RamBytes <= 0 || hw.RamBytes >= m.MinRamGb * 1024L * 1024 * 1024 * 0.9;
            var got = m.Runtime == KiRuntime.Ollama ? have.Contains(m.Tag) : store.ModelReady(m);
            var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
            if (!m.Ready)
            {
                buttons.Children.Add(new Button { Name = "kilib-get-" + m.Id, Content = "Kommt in einer nächsten Stufe", IsEnabled = false });
            }
            else if (got)
            {
                if (m.Runtime == KiRuntime.Ollama)
                {
                    var open = new Button { Name = "kilib-use-" + m.Id, Content = "In der Trendo KI nutzen" }; open.Click += (_, _) => Show("ki"); buttons.Children.Add(open);
                    var tag = m.Tag;
                    buttons.Children.Add(ConfirmRemoveButton("ollama:" + tag, "kilib-remove-" + m.Id, "ki-bibliothek", async () =>
                    {
                        if (!DarfSoftware("ki.delete " + tag, "ki-bibliothek")) { _kiLibMsg = Rbac.NurErwachseneSoftware; return; } // T-0764: Kinderprofil entfernt keine KI
                        var ok = await new OllamaBackend().DeleteAsync(tag);
                        _core.Audit.Append(CurrentPrincipal.Name, ok ? "ki.model.remove" : "ki.model.remove.failed", tag);
                        _kiLibMsg = ok ? $"{m.Name} wurde entfernt." : $"{m.Name} ließ sich nicht entfernen (läuft Ollama?).";
                        await ScanSourcesAsync();
                    }));
                }
                else
                {
                    var t = new Button { Name = "kilib-try-" + m.Id, Content = "Ausprobieren", Background = Accent }; t.Click += (_, _) => KiLibraryShow(m.Kind, m.Id); buttons.Children.Add(t);
                    if (m.Image is { Auto: false }) buttons.Children.Add(ImageAllowButton(m)); // T-0790: SD/SDXL Turbo nur ausdrücklich
                    if (m.Files.Count > 0) buttons.Children.Add(RemoveKiButton(m));
                }
            }
            else
            {
                var label = m.OpenLicense ? "Laden" : $"Bedingungen „{m.License}“ annehmen & laden";
                var get = new Button { Name = "kilib-get-" + m.Id, Content = fits ? label : $"braucht {m.MinRamGb} GB Arbeitsspeicher", IsEnabled = fits && !_depBusy && !_core.Offline && (m.Runtime != KiRuntime.Ollama || ol.Up) };
                if (!get.IsEnabled) ToolTip.SetTip(get, !fits ? $"Braucht {m.MinRamGb} GB Arbeitsspeicher." : _core.Offline ? "Im Offline-Modus wird nichts geladen." : _depBusy ? "Gerade wird etwas eingerichtet – bitte kurz warten." : "Zuerst muss Ollama laufen – siehe Hinweis oben.");
                get.Click += async (_, _) => await KiLibraryInstall(m);
                buttons.Children.Add(get);
            }
            var info = new StackPanel { Children = {
                new TextBlock { Text = m.Name + (got ? "  ✓" : "") + (got && m.Runtime == KiRuntime.Ollama && m.Kind is KiKind.Chat or KiKind.Denken && m.Tag == standard ? " · Standard" : ""), Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold },
                P($"{m.GoodFor} · {(m.Bytes >= 1L << 30 ? $"{m.Bytes / (double)(1L << 30):0.0} GB" : $"{Math.Max(1, m.Bytes / (1 << 20))} MB")} · {(fits ? "passt zu deinem PC" : $"braucht {m.MinRamGb} GB Arbeitsspeicher")} · Lizenz: {m.License}", fits ? null : Brush.Parse("#FACC15"), 10.5),
            } };
            if (!sameHowTo) info.Children.Add(P("So geht's: " + m.HowTo, null, 10.5));
            // T-0739 (X-05): ehrlich je Modell, ob die Dateien eine feste Prüfsumme haben
            var (fixedSha, shaText) = m.Checksum;
            // „Einfach“ (V10: höchstens 400 Wörter je Ansicht): kurzer Satz, der volle Text steht im Hinweis beim Darüberfahren
            var simple = ProgramLevel == Trendo.Core.Programs.UserLevel.Einfach;
            var shaShort = fixedSha ? "Prüfsumme fest" : m.Runtime == KiRuntime.Ollama ? "Ollama-Prüfsumme" : "ohne Prüfsumme";
            var shaLine = P((fixedSha ? "✓ " : "⚠ ") + (simple ? shaShort : shaText), fixedSha ? null : Brush.Parse("#FACC15"), 10.5); shaLine.Name = "kilib-sha-" + m.Id;
            var shaTip = m.Files.FirstOrDefault(f => f.HasSha)?.ShaSource is { } shaSrc ? "Herkunft: " + shaSrc : null;
            if (simple || shaTip is not null) ToolTip.SetTip(shaLine, simple ? shaText + (shaTip is null ? "" : "\n" + shaTip) : shaTip);
            info.Children.Add(shaLine);
            // T-0790: Lizenz-Auflagen (SD/SDXL Turbo) stehen deutlich auf der Karte – schon vor dem Einrichten
            if (m.Image?.LicenseNotice is { } lic)
            {
                var allowed = got && store.ImageAllowed(m.Id);
                var l = P("⚠ " + lic + (got ? allowed ? " – Du hast es für Bilder zugelassen; Trendo nimmt es nur, wenn FLUX.2 klein fehlt." : " – Liegt bereit, wird aber nicht genutzt, solange du es nicht zulässt." : ""),
                    Brush.Parse("#FACC15"), 10.5);
                l.Name = "kilib-license-" + m.Id; info.Children.Add(NieKuerzen(l));
            }
            else if (m.Image is { Auto: true }) { var l = P("✓ Frei nutzbar, auch für Verkauf (Lizenz Apache-2.0) – Trendo nimmt dieses Modell zuerst.", null, 10.5); l.Name = "kilib-license-" + m.Id; info.Children.Add(l); }
            sp.Children.Add(WCard(new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Children = { info, Pos(buttons, 1) } }));
            if (_kiTry == m.Id && got) sp.Children.Add(KiTryPanel(m));
        }
        return KiPage("KI-Bibliothek", sp);
    }

    /// <summary>T-0790: SD/SDXL Turbo für Bilder zulassen oder sperren. Zweistufig: erst der Klick, dann „Lizenz geprüft – zulassen“ –
    /// so ist es eine ausdrückliche Wahl mit dem Lizenzhinweis direkt daneben. Die Modelldateien bleiben unberührt.</summary>
    private Button ImageAllowButton(KiLibraryModel m)
    {
        var store = KiStore; var on = store.ImageAllowed(m.Id);
        var key = "allow:" + m.Id; var armed = _confirmRemove.Contains(key);
        var b = new Button { Name = "kilib-allow-" + m.Id, Content = on ? "Für Bilder sperren" : armed ? "Lizenz geprüft – zulassen" : "Für Bilder zulassen",
            Background = armed ? Brush.Parse("#B45309") : Brushes.Transparent };
        ToolTip.SetTip(b, KiLibrary.StabilityNotice);
        b.Click += (_, _) =>
        {
            if (!on && !_confirmRemove.Remove(key)) { _confirmRemove.Add(key); _kiLibMsg = $"{m.Name}: {KiLibrary.StabilityNotice} Zum Zulassen noch einmal klicken."; Show("ki-bibliothek"); return; }
            try
            {
                store.SetImageAllowed(CurrentPrincipal, m, !on, _core.Audit);
                _kiLibMsg = on ? $"{m.Name} ist für Bilder gesperrt. Die Dateien bleiben liegen." : $"{m.Name} ist für Bilder zugelassen – Trendo nimmt es nur, wenn FLUX.2 klein fehlt. {KiLibrary.StabilityNotice}";
            }
            catch (UnauthorizedAccessException ex) { _kiLibMsg = ex.Message; }
            catch (IOException ex) { _kiLibMsg = $"{m.Name}: {ex.Message}"; }
            Show("ki-bibliothek");
        };
        return b;
    }

    private Button RemoveKiButton(KiLibraryModel m)
    {
        var key = "ki:" + m.Id; var armed = _confirmRemove.Contains(key);
        var b = new Button { Name = "kilib-remove-" + m.Id, Content = armed ? "Wirklich entfernen?" : "Entfernen", Background = armed ? Brush.Parse("#B91C1C") : Brushes.Transparent };
        b.Click += (_, _) =>
        {
            if (!_confirmRemove.Remove(key)) { _confirmRemove.Add(key); Show("ki-bibliothek"); return; }
            try { KiStore.RemoveModel(m, _core.Audit); _kiLibMsg = $"{m.Name} wurde entfernt."; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { _kiLibMsg = $"{m.Name} ist gerade in Benutzung: {ex.Message}"; }
            if (_kiTry == m.Id) _kiTry = null;
            Show("ki-bibliothek");
        };
        return b;
    }

    /// <summary>Laden: Ollama-Modell über Ollama, sonst Laufzeit (falls nötig) und Modelldateien von den offiziellen Quellen.
    /// B4 (T-0706): Der Klick allein lädt nichts – erst die eigene Rückfrage (Größe, Lizenz, Herkunft) und das Ja der angemeldeten Person.
    /// Freigabe und Ergebnis landen im Audit-Log.</summary>
    public async Task KiLibraryInstall(KiLibraryModel m)
    {
        if (_depBusy || !m.Ready) return;
        if (await FreigabeAsync(KiPullWirkung(m.Id, m.Name, m.Bytes / (double)(1L << 30), m.License, m.Image?.LicenseNotice)) is not { } approvalId)
        { _kiLibMsg = $"{m.Name}: abgebrochen – es wurde nichts geladen."; Show("ki-bibliothek"); return; }
        if (m.Runtime == KiRuntime.Ollama) // T-0703: Freigabe gilt für m.Id – vorher prüfte Execute gegen m.Tag und blockierte jedes Laden über Ollama
        {
            // T-0703: vorher Speicherplatz prüfen (Modell + 5 GB Reserve), dann mit Fortschritt laden; Ollama prüft jede Schicht gegen ihre SHA-256
            var free = FreeBytesForModels?.Invoke() ?? FreeBytes(_deps.ToolsRoot);
            if (free < m.Bytes + 5L * (1 << 30))
            {
                _kiLibMsg = $"Zu wenig Speicherplatz für {m.Name}: gebraucht {m.Bytes / (double)(1L << 30):0.0} GB + 5 GB Reserve, frei {free / (double)(1L << 30):0.0} GB.";
                _core.Audit.Append(Principal.LocalOwner.Name, "ki.model.pull.skip", $"{m.Tag} Speicher");
                Show("ki-bibliothek"); return;
            }
            _depBusy = true; _kiLibMsg = $"{m.Name} wird geladen …"; Show("ki-bibliothek");
            var log = Path.Combine(_core.DataRoot, "ki", "laden", m.Tag.Replace(':', '_') + ".log");
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(log)!);
                File.WriteAllText(log, $"{DateTimeOffset.Now:o} Laden {m.Tag} ({m.License}) aus der Ollama-Bibliothek (registry.ollama.ai)\n");
                var lastPct = -1; string? bigDigest = null; long bigTotal = 0;
                void Step(OllamaPullStep s)
                {
                    if (s.Total > bigTotal) { bigTotal = s.Total; bigDigest = s.Digest; }
                    var pct = s.Percent;
                    if (s.Total > 0 && pct == lastPct) return;
                    lastPct = pct;
                    try { File.AppendAllText(log, $"{DateTimeOffset.Now:HH:mm:ss} {s.Status}{(s.Total > 0 ? $" {pct} % ({s.Completed / (double)(1L << 20):0} von {s.Total / (double)(1L << 20):0} MB)" : "")}\n"); }
                    catch (IOException) { }
                    var text = s.Total > 0 ? $"{m.Name} wird geladen … {pct} % ({s.Completed / (double)(1L << 30):0.0} von {s.Total / (double)(1L << 30):0.0} GB)"
                        : s.Status.StartsWith("verifying", StringComparison.Ordinal) ? $"{m.Name}: Prüfsumme wird kontrolliert …" : $"{m.Name}: {s.Status} …";
                    _ui.Post(() => { if (!_depBusy) return; _kiLibMsg = text; if (CurrentView == "ki-bibliothek") Show("ki-bibliothek"); }); // nach dem Ende keine alte Zwischenmeldung mehr
                }
                var ok = await _core.Approvals.Execute(approvalId, "ki.pull", m.Id, async () =>
                {
                    var (done, last) = OllamaPullOverride is { } o ? await o(m.Tag, Step) : await new OllamaBackend().PullStreamAsync(m.Tag, Step);
                    File.AppendAllText(log, $"{DateTimeOffset.Now:HH:mm:ss} Ende: {last}\n");
                    return done;
                });
                _core.Audit.Append(Principal.LocalOwner.Name, ok ? "ki.model.pull.ok" : "ki.model.pull.fail", $"{m.Tag} {m.License} quelle=registry.ollama.ai{(bigDigest is null ? "" : " gewichte=" + bigDigest)} {bigTotal}B");
                if (ok && m.Kind == KiKind.BildVerstehen) _viVlmChecked = false; // „Bilder erkennen“ sucht das Bildmodell neu (sonst erst nach Neustart)
                _kiLibMsg = ok ? $"{m.Name} ist jetzt da und in Trendo nutzbar (Prüfsumme von Ollama kontrolliert)." : $"{m.Name} konnte nicht geladen werden – Internet prüfen und erneut versuchen.";
            }
            catch (IOException ex) { _kiLibMsg = $"{m.Name} konnte nicht geladen werden: {ex.Message}"; }
            finally { _depBusy = false; }
            await ScanSourcesAsync(); Show("ki-bibliothek");
            return;
        }
        _depBusy = true;
        BeginSetupOverlay($"{m.Name} wird eingerichtet");
        var store = KiStore;
        try
        {
            // B4 (T-0706): Laden und Einrichten laufen im Freigabe-Tor – ohne gültige Freigabe ApprovalException, Not-Stopp bricht zwischen den Dateien ab
            await _core.Approvals.Execute(approvalId, KiPullAction, m.Id, async () =>
            {
            if (KiPyApps.For(m.Runtime) is { } pyApp)
            {
                await KiPyInstallCore(m, pyApp); // im Freigabe-Tor dieser Seite
                _core.Audit.Append(CurrentPrincipal.Name, "ki.library.install", $"{m.Id} {m.License}");
                _kiLibMsg = $"{m.Name} ist eingerichtet. Mit „Ausprobieren“ kannst du es gleich testen."; _kiTry = m.Id;
                return true;
            }
            var rt = KiLibrary.RuntimeInfo(m.Runtime);
            var steps = m.Files.Count + (store.RuntimeReady(m.Runtime) || rt.FromVollpaket ? 0 : 1); var step = 0;
            if (!rt.FromVollpaket && !store.RuntimeReady(m.Runtime))
            {
                SetupOverlayProgress(step, steps, $"{rt.Name} wird geladen …");
                var (zip, _) = await KiDownload(rt.DownloadUrl, rt.Asset, rt.Bytes, step, steps);
                SetupOverlayProgress(step, steps, $"{rt.Name} wird entpackt …");
                try { await Task.Run(() => store.InstallRuntime(CurrentPrincipal, m.Runtime, zip, _core.Audit, Extract7z)); } finally { TryDelete(zip); }
                step++;
            }
            else if (rt.FromVollpaket && !store.RuntimeReady(m.Runtime)) throw new InvalidOperationException($"{rt.Name} fehlt noch – bitte unter „Programme“ aus dem Vollpaket einrichten.");
            foreach (var f in m.Files)
            {
                SetupToken.ThrowIfCancellationRequested();
                if (_core.Approvals.Halted) throw new ApprovalException("Not-Stopp ist aktiv – Laden angehalten.");
                // T-0739: mit fester Katalog-Summe auch die SHA-256 der vorhandenen Datei. Gegenprüfung: Das dauert bei 13,8 GB Minuten – darum im
                // Hintergrund mit Fortschrittsanzeige, und „Abbrechen“ greift auch mitten im Rechnen (Token wird zwischen den 1-MB-Blöcken geprüft)
                if (File.Exists(store.ModelFile(m, f)))
                {
                    SetupOverlayProgress(step, steps, $"{f.FileName} wird geprüft … (SHA-256 der vorhandenen Datei)");
                    KiFileCheckStepForTests = SetupOverlayStepText;
                }
                var ct = SetupToken;
                if (await Task.Run(() => { KiFileCheckThreadForTests = Environment.CurrentManagedThreadId; return store.ModelFileOk(m, f, ct); }, ct)) { step++; continue; }
                SetupOverlayProgress(step, steps, $"{f.FileName} wird geladen …");
                var (file, sha) = await KiDownload(f.Url, f.FileName, f.Bytes, step, steps);
                try { await Task.Run(() => store.InstallModelFile(CurrentPrincipal, m, f, file, sha, _core.Audit)); } finally { TryDelete(file); }
                step++;
            }
            SetupOverlayProgress(steps, steps, "Fertig ✓");
            _core.Audit.Append(CurrentPrincipal.Name, "ki.library.install", $"{m.Id} {m.License}");
            _kiLibMsg = $"{m.Name} ist eingerichtet. Mit „Ausprobieren“ kannst du es gleich testen."; _kiTry = m.Id;
            return true;
            });
        }
        catch (OperationCanceledException) when (SetupCancelRequested) { _kiLibMsg = $"{m.Name}: Laden abgebrochen."; }
        catch (ApprovalException ex) { _kiLibMsg = $"{m.Name}: nicht geladen – {ex.Message}"; }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or IOException or UnauthorizedAccessException or TaskCanceledException or InvalidDataException)
        {
            _core.Audit.Append(Principal.LocalOwner.Name, "ki.library.failed", $"{m.Id}: {ex.Message}");
            _kiLibMsg = $"{m.Name}: Laden hat nicht geklappt – {ex.Message}";
        }
        finally { _depBusy = false; EndSetupOverlay(); }
        Show("ki-bibliothek");
    }

    /// <summary>Gegenprüfung T-0739: Faden, auf dem zuletzt eine vorhandene Modelldatei gegen die Katalog-Summe geprüft wurde, und die Anzeige dabei –
    /// für den Test, dass das Hashen großer Dateien nicht den Oberflächen-Faden blockiert.</summary>
    public int KiFileCheckThreadForTests { get; private set; }
    public string KiFileCheckStepForTests { get; private set; } = "";

    static void TryDelete(string f) { try { if (File.Exists(f)) File.Delete(f); } catch (IOException) { } catch (UnauthorizedAccessException) { } }

    /// <summary>Erlaubte Download-Server: GitHub und Hugging Face (inkl. deren Download-Spiegel), nur HTTPS auf Port 443.</summary>
    internal static bool KiHostAllowed(Uri u) =>
        u.Scheme == Uri.UriSchemeHttps && u.Port == 443 &&
        (GitHubHosts.Contains(u.Host, StringComparer.OrdinalIgnoreCase) || u.Host.Equals("huggingface.co", StringComparison.OrdinalIgnoreCase) || u.Host.EndsWith(".hf.co", StringComparison.OrdinalIgnoreCase)
         || u.Host.Equals("files.acemusic.ai", StringComparison.OrdinalIgnoreCase) // offizielles ACE-Step-Paket, im README des Projekts verlinkt
         || KiSourceSetups.VendorHosts.Contains(u.Host, StringComparer.OrdinalIgnoreCase) // offizielle Installer der Hersteller (z. B. LM Studio)
         || u.Host.Equals("pkgs.tailscale.com", StringComparison.OrdinalIgnoreCase) // offizielles Tailscale-Setup für den Handy-Zugang unterwegs
         || WebApps.TelegramHosts.Contains(u.Host, StringComparer.OrdinalIgnoreCase)); // offizielles Telegram-Setup (telegram.org leitet auf updates.tdesktop.com)

    /// <summary>7z mit dem mitgelieferten 7-Zip entpacken (ohne Shell, Ausgabe nur in den Zielordner).</summary>
    private void Extract7z(string archive, string target)
    {
        var seven = Path.Combine(_deps.ToolsRoot, "7zip", "7z.exe");
        if (!File.Exists(seven)) // selbst nachgebaut (04.11.2026): ohne 7-Zip entpackt Trendo .7z selbst
        {
            try { Archive7z.Extract(archive, target); return; }
            catch (Exception e) when (e is InvalidDataException or IOException or SharpCompress.Common.ArchiveException or NotSupportedException) { throw new InvalidOperationException("Entpacken fehlgeschlagen: " + Trendo.Core.FriendlyError.Say(e)); }
        }
        var r = Cli.Run(seven, ["x", archive, "-o" + target, "-y", "-bso0", "-bsp0", "-snl-"], timeoutMs: 3_600_000);
        if (!r.Ok) throw new InvalidOperationException("Entpacken fehlgeschlagen: " + Short(r.Err.Length > 0 ? r.Err : r.Out));
    }

    /// <summary>Lädt eine Datei mit eigenen Weiterleitungen (nur erlaubte Server), Größenkontrolle und Fortschritt. Hugging Face nennt bei großen
    /// Dateien die SHA-256 im Kopf „X-Linked-Etag“ – die wird zurückgegeben und danach geprüft.</summary>
    /// <summary>Lesen mit Abbruch: bei „Abbrechen“ wird die halbe Datei gelöscht.</summary>
    static async Task<int> ReadOrDelete(Stream src, byte[] buf, CancellationToken ct, string partial)
    {
        try { return await src.ReadAsync(buf, ct); }
        catch (OperationCanceledException) { try { File.Delete(partial); } catch (IOException) { } throw; }
    }

    private async Task<(string File, string? Sha256)> KiDownload(string url, string fileName, long bytes, int step, int steps)
    {
        if (KiDownloadOverride is not null) return await KiDownloadOverride(url, fileName);
        var u = new Uri(url); string? sha = null;
        HttpResponseMessage? res = null;
        for (var i = 0; i < 8; i++)
        {
            if (!KiHostAllowed(u)) throw new InvalidOperationException("Unerwartete Download-Adresse: " + u.Host);
            var req = new HttpRequestMessage(HttpMethod.Get, u);
            req.Headers.UserAgent.Add(new ProductInfoHeaderValue("TrendoOS", "1.0"));
            res = await GitHubHttp.SendAsync(req, HttpCompletionOption.ResponseHeadersRead);
            if (res.Headers.TryGetValues("X-Linked-Etag", out var et) && et.FirstOrDefault()?.Trim('"') is { Length: 64 } e && e.All(Uri.IsHexDigit)) sha ??= e.ToLowerInvariant();
            if ((int)res.StatusCode is >= 300 and < 400 && res.Headers.Location is { } loc) { u = loc.IsAbsoluteUri ? loc : new Uri(u, loc); res.Dispose(); res = null; continue; }
            res.EnsureSuccessStatusCode();
            break;
        }
        if (res is null) throw new InvalidOperationException("Zu viele Weiterleitungen.");
        // Herstellerseiten nennen die Größe vorher nicht: dann gilt die Angabe des Servers (höchstens 8 GB)
        if (bytes <= 0) bytes = res.Content.Headers.ContentLength is long len and > 0 ? len : 8L << 30;
        using (res)
        {
            var file = Path.Combine(_deps.ToolsRoot, "ki", ".laden", Guid.NewGuid().ToString("N") + "-" + Path.GetFileName(fileName));
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            await using var src = await res.Content.ReadAsStreamAsync();
            await using (var dst = File.Create(file))
            {
                var buf = new byte[1 << 20]; long done = 0; int n; var last = DateTime.UtcNow;
                var ct = SetupToken;
                while ((n = await ReadOrDelete(src, buf, ct, file)) > 0)
                {
                    done += n;
                    if (done > bytes) throw new InvalidOperationException($"{fileName} ist größer als angegeben.");
                    await dst.WriteAsync(buf.AsMemory(0, n));
                    if ((DateTime.UtcNow - last).TotalMilliseconds > 300)
                    {
                        last = DateTime.UtcNow; var d = done;
                        _ui.Post(() => SetupOverlayProgress(step, steps, $"{fileName}: {d / (1 << 20):N0} von {bytes / (1 << 20):N0} MB"));
                    }
                }
            }
            return (file, sha);
        }
    }

    // ---------- Ausprobieren: jede Art direkt in Trendo ----------

    private string KiOutFolder => WorkFolder("KI-Ergebnisse");

    private Control KiTryPanel(KiLibraryModel m)
    {
        var sp = new StackPanel { Name = "kilib-panel", Spacing = 6 };
        var store = KiStore;
        var exe = store.RuntimeExe(m.Runtime);
        string F(int i) => store.ModelFile(m, m.Files[i]);
        string Out(string ext) => Path.Combine(KiOutFolder, $"{m.Id}-{DateTime.Now:yyyyMMdd-HHmmss}{ext}");
        var status = new TextBlock { Name = "kilib-status", Foreground = Text, TextWrapping = TextWrapping.Wrap, Text = _kiResult is null ? "" : "Ergebnis: " + _kiResult };
        async Task Run(Button b, IReadOnlyList<string> args, string? stdin, string resultFile, string busy)
        {
            b.IsEnabled = false; status.Text = busy;
            var r = KiRunOverride is not null ? await KiRunOverride(exe, args, stdin) : await Task.Run(() => RunWithInput(exe, args, stdin));
            _core.Audit.Append(Principal.LocalOwner.Name, "ki.library.run", $"{m.Id} exit={r.Exit}");
            if (r.Ok && File.Exists(resultFile)) { _kiResult = resultFile; _kiLibMsg = "Fertig. Gespeichert unter: " + resultFile; }
            else _kiLibMsg = "Hat nicht geklappt: " + Short(string.IsNullOrWhiteSpace(r.Err) ? r.Out : r.Err);
            Show("ki-bibliothek");
        }
        TextBox Prompt(string watermark) => new() { Name = "kilib-prompt", PlaceholderText = watermark, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 60 };
        switch (m.Kind)
        {
            case KiKind.BildErzeugen:
            {
                var p = Prompt("Beschreibe dein Bild, z. B. „ein Leuchtturm bei Sonnenuntergang, Ölgemälde“");
                var go = new Button { Name = "kilib-run", Content = "Bild erzeugen", Background = Accent, IsEnabled = _kiTryCts is null };
                go.Click += async (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(p.Text)) { status.Text = "Bitte zuerst beschreiben, was zu sehen sein soll."; return; }
                    if (_kiTryCts is not null) return;
                    // T-0790: Schritte, Größe und Dateien aus den Modelldaten (FLUX.2 klein: 4 Schritte, 1024 × 1024, drei Dateien).
                    // N2 (Gegenprüfung): „Ausprobieren“ startet genau das angeklickte Modell, auch ein nicht zugelassenes SD/SDXL Turbo – das ist eine
                    // ausdrückliche Einzelwahl der Person, der Lizenzhinweis steht direkt darüber (kilib-try-license). Keine automatische Wahl.
                    var o = Out(".png"); var size = m.Image?.Size ?? 512;
                    var args = KiLibrary.ImageArgs(m, f => store.ModelFile(m, f), p.Text!, o, size, size);
                    const string busy = "Das Bild entsteht … (je nach PC einige Sekunden bis Minuten)";
                    if (KiRunOverride is not null && SdRunOverride is null) { await Run(go, args, null, o, busy); return; } // ältere Tests: Lauf ersetzt
                    // T-0792 (N9): wie die anderen Bild-Wege – Warnung ohne Grafikkarte, „Abbrechen“ beendet nur den eigenen sd-cli-Prozess
                    var cts = _kiTryCts = new CancellationTokenSource(); _kiTryCpu = ""; _kiTryModel = m.Id; _kiLibMsg = busy; Show("ki-bibliothek");
                    try
                    {
                        var r = await SdRunMitHinweis(m, exe, args, o, size, size, 1, t => { _kiTryCpu = t; if (CurrentView == "ki-bibliothek") Show("ki-bibliothek"); }, cts.Token);
                        _core.Audit.Append(Principal.LocalOwner.Name, "ki.library.run", $"{m.Id} exit={r.Exit}");
                        if (r.Exit == Cli.Cancelled) { TryDelete(o); _kiLibMsg = "Abgebrochen – es wurde kein Bild erzeugt."; }
                        else if (r.Ok && File.Exists(o)) { _kiResult = o; _kiLibMsg = "Fertig. Gespeichert unter: " + o; }
                        else _kiLibMsg = "Hat nicht geklappt: " + Short(string.IsNullOrWhiteSpace(r.Err) ? r.Out : r.Err);
                    }
                    finally { if (ReferenceEquals(_kiTryCts, cts)) { _kiTryCts = null; _kiTryCpu = ""; _kiTryModel = null; } cts.Dispose(); Show("ki-bibliothek"); }
                };
                if (_kiTryCts is not null && _kiTryModel == m.Id)
                {
                    // T-0792 (N9): Warnung und „Abbrechen“ in einem Kasten (Warnfarbe aus dem Theme)
                    var stop = new Button { Name = "kilib-cancel", Content = "Abbrechen", VerticalAlignment = VerticalAlignment.Center };
                    stop.Click += (_, _) => { _kiTryCts?.Cancel(); _kiLibMsg = "Wird abgebrochen …"; Show("ki-bibliothek"); };
                    var t = NieKuerzen(new TextBlock { Name = "kilib-cpu-text", Text = _kiTryCpu.Length > 0 ? _kiTryCpu : "Das Bild entsteht …", TextWrapping = TextWrapping.Wrap,
                        Foreground = _kiTryCpu.Length > 0 ? Brush.Parse("#FACC15") : Text, VerticalAlignment = VerticalAlignment.Center });
                    var row = new DockPanel { Name = "kilib-cpu", LastChildFill = true }; DockPanel.SetDock(stop, Avalonia.Controls.Dock.Right); row.Children.Add(stop); row.Children.Add(t);
                    sp.Children.Add(row);
                }
                if (m.Image?.LicenseNotice is { } lic) { var l = P("⚠ " + lic, Brush.Parse("#FACC15"), 11.5); l.Name = "kilib-try-license"; sp.Children.Add(NieKuerzen(l)); }
                sp.Children.Add(p); sp.Children.Add(go);
                break;
            }
            case KiKind.Video when m.Id is "wan2.2-singen" or "video-pruefung" or "wan2.2-szenen":
                sp.Children.Add(P("Wird von Trendo Musik im Reiter „Musikvideo“ genutzt (Drehbuch → Filmszenen → Prüfung).", Text, 12));
                sp.Children.Add(Nav2("Trendo Musik öffnen", "musik-studio"));
                break;
            case KiKind.Video:
            {
                var p = Prompt("Beschreibe die Szene, z. B. „eine Katze läuft durch hohes Gras, Zeitlupe“");
                var go = new Button { Name = "kilib-run", Content = "Video erzeugen", Background = Accent };
                go.Click += async (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(p.Text)) { status.Text = "Bitte zuerst die Szene beschreiben."; return; }
                    var o = Out(".webm");
                    await Run(go, ["-M", "vid_gen", "--diffusion-model", F(0), "--t5xxl", F(1), "--vae", F(2), "-p", p.Text!, "--cfg-scale", "6.0", "--sampling-method", "euler",
                        "-W", "832", "-H", "480", "--video-frames", "33", "--flow-shift", "3.0", "--offload-to-cpu", "-o", o], null, o, "Das Video entsteht … das kann einige Minuten dauern.");
                };
                sp.Children.Add(p); sp.Children.Add(go);
                break;
            }
            case KiKind.BildVerbessern:
            {
                var go = new Button { Name = "kilib-run", Content = "Bild wählen und 4-fach vergrößern", Background = Accent };
                go.Click += async (_, _) =>
                {
                    var src = await PickMedia("kilib-image", ["*.png", "*.jpg", "*.jpeg", "*.webp"]);
                    if (src is null) return;
                    var o = Out(".png");
                    await Run(go, ["-i", src, "-o", o, "-n", "realesrgan-x4plus"], null, o, "Das Bild wird vergrößert …");
                };
                sp.Children.Add(go);
                break;
            }
            case KiKind.SpracheZuText:
            {
                var go = new Button { Name = "kilib-run", Content = "Audio- oder Videodatei wählen und mitschreiben", Background = Accent };
                go.Click += async (_, _) =>
                {
                    var src = await PickMedia("kilib-audio", ["*.wav", "*.mp3", "*.m4a", "*.ogg", "*.flac", "*.mp4", "*.mkv", "*.webm"]);
                    if (src is null) return;
                    var wav = src;
                    if (!src.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                    {
                        if (FfmpegPath is not { } ff) { status.Text = "Für dieses Format braucht Trendo FFmpeg (unter „Programme“ einrichten)."; return; }
                        wav = Path.Combine(Path.GetTempPath(), "trendo-whisper-" + Guid.NewGuid().ToString("N") + ".wav");
                        status.Text = "Ton wird vorbereitet …";
                        var c = await Task.Run(() => Cli.Run(ff, ["-y", "-i", src, "-ar", "16000", "-ac", "1", "-c:a", "pcm_s16le", wav], timeoutMs: 600_000));
                        if (!c.Ok) { status.Text = "Ton konnte nicht vorbereitet werden: " + Short(c.Err); return; }
                    }
                    var o = Out("");
                    await Run(go, ["-m", F(0), "-f", wav, "-l", "de", "-otxt", "-of", o], null, o + ".txt", "Wird mitgeschrieben …");
                    if (!ReferenceEquals(wav, src)) TryDelete(wav);
                };
                sp.Children.Add(go);
                break;
            }
            case KiKind.Musik:
                sp.Children.Add(MusicTryPanel(m, status));
                break;
            case KiKind.Modell3D:
                sp.Children.Add(KiTry3D(m, status, Out));
                break;
            case KiKind.Geraeusche:
                sp.Children.Add(KiTrySound(m, status, Out));
                break;
            case KiKind.TextZuSprache:
            {
                var p = Prompt("Text zum Vorlesen eingeben");
                var go = new Button { Name = "kilib-run", Content = "Vorlesen (als Audio speichern)", Background = Accent };
                go.Click += async (_, _) =>
                {
                    if (string.IsNullOrWhiteSpace(p.Text)) { status.Text = "Bitte zuerst einen Text eingeben."; return; }
                    var o = Out(".wav");
                    await Run(go, ["--model", F(0), "--output_file", o], p.Text, o, "Die Stimme spricht ein …");
                    if (File.Exists(o)) Launch(o);
                };
                sp.Children.Add(p); sp.Children.Add(go);
                break;
            }
        }
        sp.Children.Add(status);
        if (_kiResult is { } res && File.Exists(res))
        {
            if (res.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) || res.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
            {
                var play = new Button { Name = "kilib-play-result", Content = "Anhören", Background = Accent }; play.Click += (_, _) => Launch(res);
                sp.Children.Add(play);
            }
            if (res.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                try { sp.Children.Add(new Image { Name = "kilib-image-result", Source = new Bitmap(res), MaxHeight = 360, HorizontalAlignment = HorizontalAlignment.Left }); } catch (Exception ex) when (ex is IOException or ArgumentException or InvalidOperationException) { }
            else if (res.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
                sp.Children.Add(new TextBox { Name = "kilib-text-result", Text = File.ReadAllText(res), IsReadOnly = true, TextWrapping = TextWrapping.Wrap, MaxHeight = 300 });
            if (res.EndsWith(".glb", StringComparison.OrdinalIgnoreCase))
            {
                var to3d = new Button { Name = "kilib-open-3d", Content = "Im 3D-Studio öffnen", Background = Accent };
                to3d.Click += (_, _) => { Show("3d"); Import3DFile(res); };
                sp.Children.Add(to3d);
            }
            var open = new Button { Name = "kilib-open-result", Content = "Ergebnis öffnen" }; open.Click += (_, _) => Launch(res);
            var folder = new Button { Name = "kilib-open-folder", Content = "Ordner „KI-Ergebnisse“" }; folder.Click += (_, _) => Launch(KiOutFolder);
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { open, folder } });
        }
        return WCard(sp);
    }

    private async Task<string?> PickMedia(string id, string[] patterns)
    {
        var req = new PickRequest(id, false, false, [.. patterns.Select(p => p.TrimStart('*'))]);
        if (PickOverride is { } fake) return (await fake(req)) is [var f, ..] ? f : null;
        var got = await PickOpenFiles(new FilePickerOpenOptions { Title = "Datei wählen", FileTypeFilter = [new FilePickerFileType("Dateien") { Patterns = patterns }] });
        return got.Select(f => f.TryGetLocalPath()).OfType<string>().FirstOrDefault();
    }

    /// <summary>Programm ohne Shell starten, optional Text über die Standardeingabe (Piper liest so). Zeitlimit 30 Minuten (Video).</summary>
    private static Cli.Result RunWithInput(string exe, IReadOnlyList<string> args, string? stdin)
    {
        if (stdin is null) return Cli.Run(exe, args, Path.GetDirectoryName(exe), 1_800_000);
        var psi = new System.Diagnostics.ProcessStartInfo(exe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, WorkingDirectory = Path.GetDirectoryName(exe)! };
        foreach (var a in args) psi.ArgumentList.Add(a);
        psi.StandardInputEncoding = new System.Text.UTF8Encoding(false);
        try
        {
            using var p = System.Diagnostics.Process.Start(psi)!;
            var o = p.StandardOutput.ReadToEndAsync(); var e = p.StandardError.ReadToEndAsync();
            p.StandardInput.Write(stdin); p.StandardInput.Close();
            if (!p.WaitForExit(600_000)) { try { p.Kill(true); } catch (InvalidOperationException) { } return new(-2, "", "Zeitüberschreitung"); }
            p.WaitForExit();
            return new(p.ExitCode, o.Result, e.Result);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException) { return new(-1, "", ex.Message); }
    }
}
