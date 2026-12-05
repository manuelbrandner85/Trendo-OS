using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Cad;
using Trendo.Core.Print3D;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>T-0819 Profi-Ausbau: Druck-Warteschlange je Drucker (nächster Auftrag erst nach „Platte ist frei“), Kalibrierung (Abläufe am Drucker über den
/// dokumentierten LAN-Befehl und eigene Testdrucke über den normalen Vorbereiten-Weg, Ergebnis als Notiz) und die Rückfrage bei neuer Drucker-Adresse.</summary>
public partial class MainWindow
{
    // ───────────── Warteschlange ─────────────
    public IReadOnlyList<PrintQueue.Job> PrintQueueJobs => Printer is { } p ? PrintQueue.For(PrintDir, p.Serial) : [];

    /// <summary>Die aktuelle, vorbereitete Druckdatei hinten an die Warteschlange des gewählten Druckers stellen.</summary>
    public void QueueAdd()
    {
        if (Printer is not { } p) { PrintSay("Erst einen Drucker eintragen."); return; }
        if (PrintFile is not { } f || !f.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase)) { PrintSay("In die Warteschlange kommen vorbereitete Dateien: erst „Für den Drucker vorbereiten“."); return; }
        try
        {
            var j = PrintQueue.Add(PrintDir, p.Serial, f);
            _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.warteschlange.neu", $"{p.Name}: {j.Name}");
            PrintSay($"„{j.Name}“ steht in der Warteschlange von „{p.Name}“ (Platz {PrintQueueJobs.Count}).");
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { PrintSay("Einreihen ging nicht: " + FriendlyError.Say(e)); }
        PrintRefresh();
    }

    public void QueueMove(string id, int delta)
    {
        try { if (!PrintQueue.Move(PrintDir, id, delta)) PrintSay(delta < 0 ? "Steht schon ganz vorn." : "Steht schon ganz hinten."); }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { PrintSay("Verschieben ging nicht: " + FriendlyError.Say(e)); }
        PrintRefresh();
        // ganz oben ist „nach oben“ gesperrt (ganz unten „nach unten“) – dann bleibt der Fokus beim anderen Pfeil desselben Auftrags
        if (!FocusByName((delta < 0 ? "print-queue-up-" : "print-queue-down-") + id)) FocusByName((delta < 0 ? "print-queue-down-" : "print-queue-up-") + id);
    }

    public void QueueRemove(string id)
    {
        try { if (PrintQueue.Remove(PrintDir, id)) { _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.warteschlange.weg", id); PrintSay("Auftrag aus der Warteschlange genommen."); } }
        catch (Exception e) when (e is InvalidOperationException or IOException or UnauthorizedAccessException) { PrintSay(FriendlyError.Say(e)); }
        PrintRefresh();
        FocusByName("print-queue-add");
    }

    /// <summary>Die Person bestätigt „Platte ist frei“ – erst dann startet der nächste Auftrag. Nie automatisch.</summary>
    public async Task QueuePlateFreeAndStart()
    {
        if (Printer is not { } p) return;
        var c = _fleet.GetValueOrDefault(p.Serial) ?? _bambu;
        // ein Auftrag, der beim Schließen von Trendo noch lief und inzwischen fertig ist, ist damit erledigt
        if (c?.Status.State is "FINISH" or "FAILED" or "IDLE" && PrintQueue.For(PrintDir, p.Serial).Any(j => j.State == "laeuft"))
            try { PrintQueue.Finish(PrintDir, p.Serial); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { PrintSay(FriendlyError.Say(e)); return; }
        try { PrintQueue.ConfirmPlateFree(PrintDir, p.Serial); }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { PrintSay(FriendlyError.Say(e)); return; }
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.platte.frei", p.Name);
        if (PrintQueue.Blocker(PrintDir, p.Serial, c?.Status, c is { Connected: true }) is { } why) { PrintSay("Platte als frei gemerkt. " + why); PrintRefresh(); return; }
        var job = PrintQueue.Next(PrintDir, p.Serial)!;
        PrintSay($"Platte frei – „{job.Name}“ wird übertragen …"); PrintRefresh();
        PrintQueue.MarkStarted(PrintDir, job.Id);
        if (!await UploadAndStart(c!, p, job.File, PrintUploadOverride)) { PrintQueue.Revert(PrintDir, job.Id); }
        else _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.warteschlange.start", $"{p.Name}: {job.Name}");
        PrintRefresh();
    }

    Control QueueCard()
    {
        var p = Printer!;
        var jobs = PrintQueue.For(PrintDir, p.Serial);
        var free = PrintQueue.IsPlateFree(PrintDir, p.Serial);
        var sp = new StackPanel { Name = "print-queue", Spacing = 6, Children = { H("Warteschlange", 14) } };
        var ready = PrintFile?.EndsWith(".gcode.3mf", StringComparison.OrdinalIgnoreCase) == true;
        var add = new Button { Name = "print-queue-add", Content = "Druckfertige Datei einreihen", IsEnabled = ready };
        AutomationProperties.SetName(add, $"Druckfertige Datei in die Warteschlange von {p.Name} einreihen");
        if (!ready) ToolTip.SetTip(add, "Erst „Für den Drucker vorbereiten“");
        add.Click += (_, _) => QueueAdd();
        sp.Children.Add(add);
        if (jobs.Count == 0) sp.Children.Add(P($"Leer. Hier reihst du mehrere Drucke für „{p.Name}“ hintereinander ein.", Muted, 12));
        foreach (var (j, i) in jobs.Select((j, i) => (j, i)))
        {
            var id = j.Id; var running = j.State == "laeuft";
            // T-0819 Sichtprüfung: Knöpfe mit kurzem Wort unter dem Namen – die linke Spalte ist schmal, Name und Zustand bleiben lesbar
            Button Small(string name, string text, string label, bool enabled, Action a)
            {
                var b = new Button { Name = name, Content = text, Padding = new Thickness(8, 2), FontSize = 12, IsEnabled = enabled, Margin = new Thickness(0, 0, 4, 0) };
                AutomationProperties.SetName(b, label); ToolTip.SetTip(b, label); b.Click += (_, _) => a(); return b;
            }
            var tools = new WrapPanel { Children = {
                Small("print-queue-up-" + id, "Hoch", $"{j.Name} nach oben", !running && i > 0, () => QueueMove(id, -1)),
                Small("print-queue-down-" + id, "Runter", $"{j.Name} nach unten", !running && i < jobs.Count - 1, () => QueueMove(id, 1)),
                Small("print-queue-del-" + id, "Entfernen", $"{j.Name} aus der Warteschlange nehmen", !running, () => QueueRemove(id)) } };
            var label = new TextBlock { Text = $"{i + 1}. {j.Name}", Foreground = Text, FontSize = 12.5, FontWeight = running ? FontWeight.SemiBold : FontWeight.Normal, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            var state = new TextBlock { Text = running ? "druckt" : "wartet", Foreground = running ? Accent : Muted, FontSize = 11.5, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(6, 1, 0, 0) };
            var row = new StackPanel { Name = "print-queue-job-" + id, Spacing = 3, Margin = new Thickness(0, 2, 0, 4), Children = { new DockPanel { Children = { Dk(state, Avalonia.Controls.Dock.Right), label } }, tools } };
            AutomationProperties.SetName(row, $"Platz {i + 1}: {j.Name}, {(running ? "druckt gerade" : "wartet")}");
            sp.Children.Add(row);
        }
        if (jobs.Count > 0)
        {
            var plate = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = {
                new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(5), Background = free ? Brush.Parse("#2FBF71") : Brush.Parse("#F5A524"), VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Name = "print-queue-plate", Text = free ? "Druckplatte als frei bestätigt" : "Druckplatte belegt oder nicht geprüft", Foreground = Text, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } };
            sp.Children.Add(plate);
            var next = new Button { Name = "print-queue-next", Content = new TextBlock { Text = "Platte ist frei – nächsten Druck starten", TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }, Background = Accent, Foreground = OnAccent, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, IsEnabled = jobs.Any(j => j.State == "wartet") };
            AutomationProperties.SetName(next, "Ich habe die Druckplatte abgeräumt: nächsten Druck aus der Warteschlange starten");
            next.Click += (_, _) => _ = QueuePlateFreeAndStart();
            sp.Children.Add(next);
            sp.Children.Add(P("Trendo startet nie von selbst auf eine belegte Platte. Erst abräumen, dann hier bestätigen – der Drucker heizt danach auf und bewegt sich.", Muted, 11.5));
        }
        return sp;
    }

    // ───────────── Kalibrierung ─────────────
    string? _prCalAsk; string _prCalKind = "masswuerfel";
    public IReadOnlyList<BambuCalibration.Note> CalibrationNotes => BambuCalibration.Load(PrintDir);

    /// <summary>Kalibrierung am verbundenen Drucker starten (nach Bestätigung). Speichert eine Notiz, ob der Drucker reagiert hat.</summary>
    public async Task RunCalibration(string routineId)
    {
        _prCalAsk = null;
        if (Printer is not { } p) return;
        if (BambuCalibration.For(PrintModel).FirstOrDefault(r => r.Id == routineId) is not { } r) { PrintSay("Diese Kalibrierung kann dein Drucker nicht."); PrintRefresh(); return; }
        if (_bambu is not { Connected: true } c) { PrintSay("Erst mit dem Drucker verbinden."); PrintRefresh(); return; }
        if (c.Status.State is "RUNNING" or "PAUSE" or "PREPARE") { PrintSay("Der Drucker druckt gerade – Kalibrieren geht erst danach."); PrintRefresh(); return; }
        var before = c.Status;
        var ok = await PrinterDo(r.Title, x => x.Calibrate(r.Option), (s, _) => s.State != before.State || s.Stage != before.Stage);
        try { BambuCalibration.Add(PrintDir, p.Serial, p.Name, r.Id, ok ? "Gestartet, der Drucker hat begonnen." : "Gesendet, der Drucker hat nicht reagiert.", ""); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { PrintSay("Notiz nicht gespeichert: " + FriendlyError.Say(e)); }
        if (!ok) PrintSay($"⚠ {r.Title}: Der Drucker hat nicht reagiert. Ist der Entwicklermodus an? Sonst am Drucker selbst: Einstellungen ▸ Kalibrierung.");
        PrintRefresh();
    }

    /// <summary>Testdruck erzeugen und auf die Platte legen – danach wie jedes Modell „Für den Drucker vorbereiten“ und drucken.</summary>
    public void CalibrationTestPrint(string id)
    {
        try
        {
            var dir = Path.Combine(PrintDir, "kalibrierung"); Directory.CreateDirectory(dir);
            var t = BambuCalibration.TestPrints.First(x => x.Id == id);
            var file = Path.Combine(dir, $"{t.Title.Replace(' ', '-').ToLowerInvariant()}.stl");
            PrintPrep.WriteStlMm(BambuCalibration.Model(id, PrintSettings.Material), file);
            _prTower = id == "temperaturturm" ? (file, BambuCalibration.TowerTemps(PrintSettings.Material)) : null;
            _prCalKind = id;
            Open3dPrint(file);
            PrintSay($"„{t.Title}“ liegt auf der Platte. {t.What} Jetzt „Drucken“ – Trendo bereitet ihn wie jedes Modell vor."
                + (_prTower is { } tw ? $" Temperaturen von unten nach oben: {string.Join(", ", tw.Temps.Select(x => x + " °C"))}." : ""));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { PrintSay("Testdruck ging nicht: " + FriendlyError.Say(e)); }
    }

    (string File, IReadOnlyList<int> Temps)? _prTower;

    /// <summary>Nach dem Vorbereiten des Temperaturturms die Temperatur je Stufe in die Druckdatei schreiben. false = nicht möglich (Meldung gesetzt).</summary>
    bool ApplyTowerIfNeeded(string sourceFile, string out3mf)
    {
        if (_prTower is not { } tw || !string.Equals(Path.GetFullPath(tw.File), Path.GetFullPath(sourceFile), StringComparison.OrdinalIgnoreCase)) return true;
        if (_prChanged) { PrintSay("Der Temperaturturm wurde gedreht oder in der Größe verändert – die Stufen passen dann nicht mehr zu den Temperaturen. Bitte neu „Auf die Platte“."); return false; }
        try
        {
            var n = BambuCalibration.ApplyTowerTemperatures(out3mf, tw.Temps);
            PrintSay($"✓ Temperaturturm druckfertig: {n} Stufen mit {string.Join(", ", tw.Temps.Take(n).Select(x => x + " °C"))} (von unten nach oben).");
            return true;
        }
        catch (Exception e) when (e is InvalidDataException or IOException or UnauthorizedAccessException) { PrintSay("Temperaturen ließen sich nicht setzen: " + e.Message); return false; }
    }

    /// <summary>Ergebnis des Maßwürfels auswerten und als Notiz speichern.</summary>
    public string SaveCubeResult(double x, double y, double z, string remark)
    {
        if (Printer is not { } p) throw new InvalidOperationException("Erst einen Drucker eintragen.");
        var r = BambuCalibration.CubeResult(x, y, z);
        var de = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        var text = $"X {x.ToString("0.00", de)} mm ({r.X.ToString("+0.##;-0.##;0", de)} %), Y {y.ToString("0.00", de)} mm ({r.Y.ToString("+0.##;-0.##;0", de)} %), Z {z.ToString("0.00", de)} mm ({r.Z.ToString("+0.##;-0.##;0", de)} %). {r.Text}";
        BambuCalibration.Add(PrintDir, p.Serial, p.Name, "masswuerfel", text, remark);
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.kalibrierung.notiz", $"{p.Name}: Maßwürfel");
        return text;
    }

    public void SaveCalibrationNote(string kind, string result, string remark)
    {
        if (Printer is not { } p) throw new InvalidOperationException("Erst einen Drucker eintragen.");
        if (result.Trim().Length == 0 && remark.Trim().Length == 0) throw new ArgumentException("Bitte ein Ergebnis wählen oder eine Notiz schreiben.");
        BambuCalibration.Add(PrintDir, p.Serial, p.Name, kind, result, remark);
        _core.Audit.Append(Principal.LocalOwner.Name, "3ddruck.kalibrierung.notiz", $"{p.Name}: {kind}");
    }

    Control CalibrationCard()
    {
        var p = Printer!;
        var sp = new StackPanel { Name = "print-calibration", Spacing = 8, Children = { H("Kalibrieren", 14) } };
        sp.Children.Add(P($"Am Drucker ({PrintModel}) – der Drucker misst selbst. Braucht „Nur LAN“ und Entwicklermodus.", Muted, 12));
        foreach (var r in BambuCalibration.For(PrintModel))
        {
            var id = r.Id;
            var box = new StackPanel { Name = "print-cal-" + id, Spacing = 2 };
            box.Children.Add(new TextBlock { Text = r.Title, Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold });
            box.Children.Add(P(r.What, Text, 12));
            box.Children.Add(P("Vorher: " + r.Before, Muted, 11.5));
            if (_prCalAsk == id)
            {
                var yes = new Button { Name = "print-cal-yes", Content = "Ja, Platte ist leer – starten", Background = Accent, Foreground = OnAccent };
                yes.Click += (_, _) => _ = RunCalibration(id);
                var no = new Button { Name = "print-cal-no", Content = "Abbrechen", Margin = new Thickness(6, 0, 0, 0) };
                no.Click += (_, _) => { _prCalAsk = null; PrintRefresh(); FocusByName("print-cal-start-" + id); };
                box.Children.Add(new Border { Background = Brush.Parse("#33F59E0B"), CornerRadius = new CornerRadius(8), Padding = new Thickness(8), Child = new StackPanel { Spacing = 6, Children = {
                    P("Der Drucker fährt jetzt seine Achsen und kann heizen. Nichts auf der Platte, Hände weg vom Druckraum.", Text, 12),
                    new WrapPanel { Children = { yes, no } } } } });
            }
            else
            {
                var start = new Button { Name = "print-cal-start-" + id, Content = "Starten …", IsEnabled = _bambu is { Connected: true }, Margin = new Thickness(0, 2, 0, 0) };
                AutomationProperties.SetName(start, r.Title + " starten");
                if (_bambu is not { Connected: true }) ToolTip.SetTip(start, "Erst mit dem Drucker verbinden");
                start.Click += (_, _) => { _prCalAsk = id; PrintRefresh(); FocusByName("print-cal-no"); };
                box.Children.Add(start);
            }
            sp.Children.Add(new Border { CornerRadius = new CornerRadius(8), Background = Brush.Parse("#141E2E"), Padding = new Thickness(10), Child = box });
        }
        sp.Children.Add(P("Fluss kalibrieren und Vibration gibt es zusätzlich beim Drucken: in der Bestätigung „Vor dem Druck prüft der Drucker selbst“.", Muted, 11.5));
        // Testdrucke
        sp.Children.Add(H("Testdrucke", 13));
        foreach (var t in BambuCalibration.TestPrints)
        {
            var id = t.Id;
            var go = new Button { Name = "print-cal-test-" + id, Content = "Auf die Platte", Padding = new Thickness(8, 2) };
            AutomationProperties.SetName(go, $"Testdruck {t.Title} auf die Platte legen");
            go.Click += (_, _) => CalibrationTestPrint(id);
            sp.Children.Add(new DockPanel { Children = { Dk(go, Avalonia.Controls.Dock.Right), new StackPanel { Spacing = 1, Children = { new TextBlock { Text = t.Title, Foreground = Text, FontSize = 12.5, FontWeight = FontWeight.SemiBold }, P(t.What, Muted, 11.5) } } } });
        }
        // Ergebnis eintragen
        sp.Children.Add(H("Ergebnis eintragen", 13));
        var kinds = BambuCalibration.TestPrints.Select(t => t.Id).Concat(BambuCalibration.For(PrintModel).Select(r => r.Id)).ToList();
        string KindName(string k) => BambuCalibration.TestPrints.FirstOrDefault(t => t.Id == k)?.Title ?? BambuCalibration.For(PrintModel).FirstOrDefault(r => r.Id == k)?.Title ?? k;
        var kind = new ComboBox { Name = "print-cal-kind", ItemsSource = kinds.Select(KindName).ToList(), SelectedIndex = Math.Max(0, kinds.IndexOf(_prCalKind)), MinWidth = 200 };
        AutomationProperties.SetName(kind, "Wofür ist das Ergebnis?");
        kind.SelectionChanged += (_, _) => { if (kind.SelectedIndex >= 0 && kinds[kind.SelectedIndex] != _prCalKind) { _prCalKind = kinds[kind.SelectedIndex]; PrintRefresh(); } };
        sp.Children.Add(kind);
        if (BambuCalibration.TestPrints.FirstOrDefault(t => t.Id == _prCalKind) is { } tp) sp.Children.Add(P(tp.HowToRead, Muted, 11.5));
        var remark = new TextBox { Name = "print-cal-remark", PlaceholderText = "Notiz (z. B. Spule, Raumtemperatur)", AcceptsReturn = false, MaxLength = 2000 };
        AutomationProperties.SetName(remark, "Notiz zur Kalibrierung");
        Control? input = null; Func<string>? read = null;
        switch (_prCalKind)
        {
            case "masswuerfel":
                TextBox M(string axis) { var b = new TextBox { Name = "print-cal-cube-" + axis.ToLowerInvariant(), PlaceholderText = axis + " mm", Width = 74 }; AutomationProperties.SetName(b, $"Gemessen {axis} in Millimetern"); return b; }
                var bx = M("X"); var by = M("Y"); var bz = M("Z");
                input = new WrapPanel { Children = { bx, new Border { Width = 4 }, by, new Border { Width = 4 }, bz } };
                read = () =>
                {
                    double N(TextBox b) => double.TryParse((b.Text ?? "").Replace('.', ','), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.GetCultureInfo("de-DE"), out var v) ? v : double.NaN;
                    return SaveCubeResult(N(bx), N(by), N(bz), remark.Text ?? "");
                };
                break;
            case "spalttest":
                var gaps = BambuCalibration.Gaps.Select(g => $"frei ab {g.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))} mm").Append("kein Stift beweglich").ToList();
                var gap = new ComboBox { Name = "print-cal-gap", ItemsSource = gaps, PlaceholderText = "Ergebnis wählen", MinWidth = 200 };
                AutomationProperties.SetName(gap, "Ab welchem Spalt bewegt sich der Stift frei?");
                input = gap; read = () => { if (gap.SelectedItem is not string g) throw new ArgumentException("Bitte wählen, ab welchem Spalt sich der Stift bewegt."); SaveCalibrationNote("spalttest", g, remark.Text ?? ""); return g; };
                break;
            case "temperaturturm":
                var temps = BambuCalibration.TowerTemps(PrintSettings.Material).Select((t, i) => $"Stufe {i + 1}: {t} °C").ToList();
                var best = new ComboBox { Name = "print-cal-temp", ItemsSource = temps, PlaceholderText = "Beste Stufe wählen", MinWidth = 200 };
                AutomationProperties.SetName(best, "Beste Stufe des Temperaturturms");
                input = best; read = () => { if (best.SelectedItem is not string b) throw new ArgumentException("Bitte die beste Stufe wählen."); SaveCalibrationNote("temperaturturm", "Beste Stufe – " + b, remark.Text ?? ""); return b; };
                break;
            default:
                read = () => { SaveCalibrationNote(_prCalKind, "", remark.Text ?? ""); return "Notiz"; };
                break;
        }
        if (input is not null) sp.Children.Add(input);
        sp.Children.Add(remark);
        var save = new Button { Name = "print-cal-save", Content = "Ergebnis speichern", Background = Accent, Foreground = OnAccent };
        save.Click += (_, _) =>
        {
            try { var r = read!(); PrintSay("✓ Gespeichert: " + r); PrintRefresh(); FocusByName("print-cal-save"); }
            catch (Exception e) when (e is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException) { PrintSay(FriendlyError.Say(e)); }
        };
        sp.Children.Add(save);
        var notes = BambuCalibration.Load(PrintDir).Where(n => n.PrinterSerial == p.Serial).TakeLast(5).Reverse().ToList();
        if (notes.Count > 0)
        {
            var list = new StackPanel { Name = "print-cal-notes", Spacing = 2, Children = { new TextBlock { Text = "Letzte Ergebnisse", Foreground = Muted, FontSize = 11.5 } } };
            foreach (var n in notes) list.Children.Add(P($"{n.At.LocalDateTime:dd.MM. HH:mm} · {KindName(n.Kind)} · {n.Result}" + (n.Remark.Length > 0 ? $" · {n.Remark}" : ""), Text, 11.5));
            sp.Children.Add(list);
        }
        return sp;
    }

    // ───────────── neue Adresse eines Druckers ─────────────
    Control? IpOfferCard()
    {
        if (Printer is not { } p || _prIpOffers.FirstOrDefault(o => o.Serial == p.Serial) is not { } o) return null;
        var yes = new Button { Name = "print-ip-accept", Content = "Ja, Adresse übernehmen", Background = Accent, Foreground = OnAccent };
        yes.Click += async (_, _) => { yes.IsEnabled = false; await AcceptPrinterIp(o.Serial); FocusByName("print-connect"); };
        var no = new Button { Name = "print-ip-reject", Content = "Nein", Margin = new Thickness(6, 0, 0, 0) };
        no.Click += (_, _) => { RejectPrinterIp(o.Serial); FocusByName("print-connect"); };
        var card = new Border { Name = "print-ip-offer", CornerRadius = new CornerRadius(8), Background = Brush.Parse("#33F59E0B"), Padding = new Thickness(10), Child = new StackPanel { Spacing = 6, Children = {
            new TextBlock { Text = $"„{o.Name}“ hat jetzt die Adresse {o.NewIp} – übernehmen?", Foreground = Text, FontSize = 13, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            P($"Bisher: {o.OldIp}. Die Suche im Heimnetz hat diese Seriennummer unter der neuen Adresse gefunden. Bitte am Druckerbildschirm nachsehen (Einstellungen ▸ Netzwerk), ob dort {o.NewIp} steht. Übernimm sie nur dann – ein anderes Gerät könnte sich sonst als dein Drucker ausgeben.", Muted, 12),
            new WrapPanel { Children = { yes, no } } } } };
        AutomationProperties.SetName(card, $"{o.Name} hat jetzt die Adresse {o.NewIp}. Übernehmen?");
        return card;
    }
}
