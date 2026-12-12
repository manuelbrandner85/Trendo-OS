using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Trendo.Core;
using Xunit;

namespace Trendo.App.Tests;

public class CORE11_Ui
{
    [AvaloniaFact(DisplayName = "CORE-11 UI: Schutz-Seite über System erreichbar, Sichern, Ordner prüfen")]
    public void Security_page()
    {
        var (w, _, root) = Ui.Open();
        w.Show("system");
        Assert.Equal("CORE-11", MainWindow.StudioPages.First(kv => kv.Value == "schutz").Key);
        w.Show("schutz");
        var s1 = w.Find<TextBlock>("sec-score").Text;
        w.Find<Button>("sec-fix-backup").Press();
        Assert.NotEqual(s1, w.Find<TextBlock>("sec-score").Text);
        var d = Path.Combine(root, "pr"); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "a.txt"), "password=geheimnis");
        w.Find<TextBox>("sec-folder").Text = d;
        w.Find<Button>("sec-scan").Press();
        for (var t0826d = System.Diagnostics.Stopwatch.StartNew(); (w.LastPrivacy.Count == 0) && t0826d.Elapsed < TimeSpan.FromSeconds(60);) { Thread.Sleep(20); W2Ui.Settle(); } // T-0826d: Obergrenze als Zeit (60 s) statt fester Durchläufe – unter Last dauerte ein Durchlauf länger
        Assert.Single(w.LastPrivacy);
        Assert.Contains("1 Fundstelle", w.Find<TextBlock>("sec-msg").Text);
    }
}

public class X02_Ui
{
    [AvaloniaFact(DisplayName = "X-02 UI: Beim Start automatisch geprüft, Seite zeigt Ergebnis, erneut prüfen")]
    public void Heal_page()
    {
        var (w, _, _) = Ui.Open();
        w.StartupHeal!.Wait(5000); W2Ui.Settle();
        Assert.NotEmpty(w.LastHeal);
        w.Show("heilung");
        Assert.NotEqual("Noch nicht geprüft.", w.Find<TextBlock>("heal-summary").Text);
        w.Find<Button>("heal-run").Press();
        Assert.Equal("heilung", w.CurrentView); // G3: eigene Seite ohne fremde Systemreiter
        Assert.NotEqual("Noch nicht geprüft.", w.Find<TextBlock>("heal-summary").Text);
    }
}

public sealed class FakePkg : IPackageBackend
{
    public List<string> Done { get; } = [];
    public string Name => "Test-Paketverwaltung"; public string Exe => "x";
    public Task<IReadOnlyList<PackageInfo>> SearchAsync(string q, CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PackageInfo>>([new("VLC", "VideoLAN.VLC", "3.0")]);
    /// <summary>T-0755: Die Ersatz-Paketverwaltung merkt sich, was installiert ist – Trendo prüft nach jedem Lauf nach.</summary>
    public List<PackageInfo> Installed { get; } = [new("Git", "Git.Git", "2.45")];
    public Task<IReadOnlyList<PackageInfo>> InstalledAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PackageInfo>>([.. Installed]);
    public Task<IReadOnlyList<PackageInfo>> UpgradesAsync(CancellationToken ct = default) => Task.FromResult<IReadOnlyList<PackageInfo>>([new("Git", "Git.Git", "2.45", "2.47")]);
    public Task<(bool Ok, string Log)> InstallAsync(string id, Action<string>? l = null, CancellationToken ct = default) { Done.Add("i " + id); if (!Installed.Any(p => p.Id == id)) Installed.Add(new(id, id, "")); return Task.FromResult((true, "")); }
    public Task<(bool Ok, string Log)> UpgradeAsync(string id, Action<string>? l = null, CancellationToken ct = default) { Done.Add("u " + id); var i = Installed.FindIndex(p => p.Id == id); if (i >= 0) Installed[i] = Installed[i] with { Version = "2.47" }; return Task.FromResult((true, "")); }
    public Task<(bool Ok, string Log)> UninstallAsync(string id, Action<string>? l = null, CancellationToken ct = default) { Done.Add("x " + id); Installed.RemoveAll(p => p.Id == id); return Task.FromResult((true, "")); }
}

public class SYS04_Ui
{
    [AvaloniaFact(DisplayName = "SYS-04 UI: Suchen, installieren, Updates anzeigen und aktualisieren, entfernen")]
    public async Task AppCenter_page()
    {
        var (w, _, _) = Ui.Open();
        var pkg = new FakePkg(); w.AppBackendOverride = pkg;
        w.AppConfirm = _ => Task.FromResult(true); // T-0681: Trendo fragt vor jeder Änderung – hier stimmt der Mensch zu (Ablehnen: T0681_Ui)
        w.Show("appcenter");
        await w.AppSearchAsync("vlc"); w.Show("appcenter");
        w.Find<Button>("appc-hit-install-0").Press(); W2Ui.Settle();
        Assert.Contains("VLC: installiert", w.Find<TextBlock>("appc-msg").Text);
        await w.AppLoadAsync(); w.Show("appcenter");
        w.Find<Button>("appc-upd-upgrade-0").Press(); W2Ui.Settle();
        w.Find<Button>("appc-inst-uninstall-0").Press(); W2Ui.Settle();
        Assert.Equal(["i VideoLAN.VLC", "u Git.Git", "x Git.Git"], pkg.Done);
    }
}

public class SYS07_Ui
{
    static string FakeSys(string root)
    {
        var s = Path.Combine(root, "sys");
        void W(string p, string v) { var f = Path.Combine(s, p); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, v); }
        W("bus/usb/devices/1-2/product", "HD Webcam"); W("bus/usb/devices/1-2/bDeviceClass", "0e"); W("class/net/eth0/operstate", "up");
        return s;
    }
    [AvaloniaFact(DisplayName = "SYS-07 UI: Geräte suchen zeigt Gruppen")]
    public async Task Devices_page()
    {
        var (w, _, root) = Ui.Open();
        w.DeviceSysRootOverride = FakeSys(root);
        w.Show("geraete");
        await w.ScanDevicesAsync(); w.Show("geraete");
        Assert.Contains("Geräte gefunden", w.Find<TextBlock>("dev-msg").Text);
        Assert.NotNull(w.TryFind<StackPanel>("dev-group-Kamera"));
    }
}

public class SYS06_Ui
{
    [AvaloniaFact(DisplayName = "SYS-06 Freigabe-Gate: ohne Zustimmung keine Freigabe, Anfrage abgelehnt")]
    public async Task Share_denied_without_consent()
    {
        var (w, _, root) = Ui.Open();
        var d = Path.Combine(root, "teilen-nein"); Directory.CreateDirectory(d);
        (string F, TimeSpan T)? asked = null;
        w.ShareConfirm = (f, t) => { asked = (f, t); return Task.FromResult(false); };
        var ok = await w.StartShareAsync(d, TimeSpan.FromHours(4), System.Net.IPAddress.Loopback);
        Assert.False(ok);
        Assert.Null(w.ActiveShare);
        Assert.Equal(ApprovalState.Denied, w.LastShareRequest!.State);
        Assert.Equal((d, TimeSpan.FromHours(4)), asked);
        w.Show("teilen"); Dispatcher.UIThread.RunJobs();
        Assert.Equal("Freigabe abgelehnt", w.Find<TextBlock>("share-msg").Text);
        w.Close();
    }

    static (MainWindow W, Window Dlg, Task<bool> Task, string Dir) OpenDialog(string sub)
    {
        var (w, _, root) = Ui.Open();
        var d = Path.Combine(root, sub); Directory.CreateDirectory(d);
        var task = w.StartShareAsync(d, TimeSpan.FromHours(1), System.Net.IPAddress.Loopback);
        Dispatcher.UIThread.RunJobs();
        return (w, w.OwnedWindows.Single(), task, d);
    }
    static Button DlgButton(Window dlg, string name) => dlg.GetLogicalDescendants().OfType<Button>().First(b => b.Name == name);

    [AvaloniaFact(DisplayName = "SYS-06 Freigabe-Dialog: nennt Ordner und Dauer, Esc lehnt ab")]
    public async Task Share_dialog_escape_denies()
    {
        var (w, dlg, task, d) = OpenDialog("teilen-esc");
        var text = dlg.GetLogicalDescendants().OfType<TextBlock>().First(t => t.Name == "share-confirm-text").Text!;
        Assert.Contains(d, text); Assert.Contains("1 Stunde", text);
        var deny = DlgButton(dlg, "share-confirm-deny");
        Assert.True(deny.IsDefault); Assert.True(deny.IsCancel);
        dlg.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.False(await task);
        Assert.Null(w.ActiveShare);
        Assert.Equal(ApprovalState.Denied, w.LastShareRequest!.State);
        w.Close();
    }

    [AvaloniaFact(DisplayName = "SYS-06 Freigabe-Dialog: Klick auf „Ablehnen“ lehnt ab")]
    public async Task Share_dialog_deny_click()
    {
        var (w, dlg, task, _) = OpenDialog("teilen-nein-klick");
        DlgButton(dlg, "share-confirm-deny").Press();
        Assert.False(await task);
        Assert.Null(w.ActiveShare);
        Assert.Equal(ApprovalState.Denied, w.LastShareRequest!.State);
        w.Close();
    }

    [AvaloniaFact(DisplayName = "SYS-06 Freigabe-Dialog: Fenster schließen (X) lehnt ab")]
    public async Task Share_dialog_close_denies()
    {
        var (w, dlg, task, _) = OpenDialog("teilen-x");
        dlg.Close(); Dispatcher.UIThread.RunJobs();
        Assert.False(await task);
        Assert.Null(w.ActiveShare);
        Assert.Equal(ApprovalState.Denied, w.LastShareRequest!.State);
        w.Close();
    }

    [AvaloniaFact(DisplayName = "SYS-06 Freigabe-Dialog: Klick auf „Erlauben“ startet die Freigabe; Schließen des Hauptfensters beendet sie")]
    public async Task Share_dialog_allow_click_and_close_stops()
    {
        var (w, dlg, task, _) = OpenDialog("teilen-ja");
        DlgButton(dlg, "share-confirm-allow").Press();
        Assert.True(await task);
        Assert.NotNull(w.ActiveShare);
        Assert.Equal(ApprovalState.Executed, w.LastShareRequest!.State);
        var url = w.ActiveShare!.Url;
        var closed = false; w.Closed += (_, _) => closed = true;
        w.Close();
        for (var i = 0; i < 100 && !closed; i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(10); }
        Assert.True(closed, "Hauptfenster wurde nach dem Beenden der Freigabe nicht geschlossen");
        Assert.Null(w.ActiveShare);
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        await Assert.ThrowsAnyAsync<Exception>(() => http.GetStringAsync(url));
    }

    [AvaloniaFact(DisplayName = "SYS-06 UI: Ordner teilen, Datei echt per HTTP laden, falsches Token abgelehnt, beenden")]
    public async Task Share_page()
    {
        var (w, _, root) = Ui.Open();
        var d = Path.Combine(root, "teilen"); Directory.CreateDirectory(d); File.WriteAllText(Path.Combine(d, "hallo.txt"), "Hallo Handy");
        w.ShareAddressOverride = System.Net.IPAddress.Loopback;
        w.ShareConfirm = (_, _) => Task.FromResult(true); // Mensch stimmt zu
        w.Show("teilen");
        await w.StartShareAsync(d, TimeSpan.FromHours(1), System.Net.IPAddress.Loopback); w.Show("teilen");
        var url = w.Find<SelectableTextBlock>("share-url").Text!;
        using var http = new HttpClient();
        Assert.Contains("hallo.txt", await http.GetStringAsync(url));
        Assert.Equal("Hallo Handy", await http.GetStringAsync(url + "hallo.txt"));
        Assert.Equal(System.Net.HttpStatusCode.NotFound, (await http.GetAsync(url.Replace(w.ActiveShare!.Share.Token, "0000"))).StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.MethodNotAllowed, (await http.PostAsync(url + "hallo.txt", new StringContent("x"))).StatusCode);
        Assert.Equal(1, w.ActiveShare.Share.Downloads);
        w.Find<Button>("share-stop").Press(); await Task.Delay(100); W2Ui.Settle();
        Assert.Null(w.ActiveShare);
    }
}

public class SYS09_Ui
{
    [AvaloniaFact(DisplayName = "SYS-09 UI: Kontakt anlegen, Entwurf prüfen und im Mailprogramm öffnen (nichts wird gesendet)")]
    public void Mail_page()
    {
        var (w, l, root) = Ui.Open();
        MainWindow.MailDraftFolder = Path.Combine(root, "entwuerfe");
        w.Show("post");
        w.Find<TextBox>("contact-name").Text = "Anna"; w.Find<TextBox>("contact-email").Text = "anna@example.de";
        w.Find<Button>("contact-add").Press();
        Assert.Single(w.Mail.Contacts());
        w.Find<Button>("mail-open").Press();
        Assert.Contains("Empfänger fehlt", w.Find<TextBlock>("mail-msg").Text);
        w.Find<ComboBox>("mail-pick").SelectedIndex = 0;
        w.Find<TextBox>("mail-subject").Text = "Treffen"; w.Find<TextBox>("mail-body").Text = "Hallo!";
        w.Find<Button>("mail-open").Press();
        Assert.True(File.Exists(w.LastDraftFile));
        Assert.Contains("To: anna@example.de", File.ReadAllText(w.LastDraftFile!));
        Assert.Contains(w.LastDraftFile!, l.Opened);
    }
}

public class SPEC12_Ui
{
    [AvaloniaFact(DisplayName = "SPEC-12 UI: Prüfsumme vergleichen, Fall anlegen, Beweis sichern, Bericht")]
    public void Forensics_page()
    {
        var (w, _, root) = Ui.Open();
        var f = Path.Combine(root, "setup.exe"); File.WriteAllText(f, "abc");
        w.Show("forensik");
        w.Find<TextBox>("for-file").Text = f; w.Find<TextBox>("for-expected").Text = "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD";
        w.Find<Button>("for-hash").Press();
        for (var i = 0; i < 50 && !w.Find<SelectableTextBlock>("for-hash-out").Text!.Contains("Stimmt"); i++) { Thread.Sleep(20); W2Ui.Settle(); }
        Assert.Contains("✓ Stimmt überein", w.Find<SelectableTextBlock>("for-hash-out").Text);
        w.Find<TextBox>("for-case-title").Text = "Fall 1"; w.Find<Button>("for-case-new").Press();
        w.Find<TextBox>("for-add-file-0").Text = f; w.Find<Button>("for-add-0").Press();
        Assert.Contains("Gesichert", w.Find<TextBlock>("for-msg").Text);
        w.Find<Button>("for-verify-0").Press();
        Assert.Contains("✓ Alles unverändert", w.Find<TextBlock>("for-msg").Text);
        Assert.NotNull(w.TryFind<TextBlock>("for-ports"));
    }
}

public class SYS08_Ui
{
    [AvaloniaFact(DisplayName = "SYS-08 UI: Seite im Lesemodus lesen, .onion wird nicht abgerufen, Sitzung beenden")]
    public async Task Research_page()
    {
        var (w, _, _) = Ui.Open();
        var calls = 0;
        w.ReaderFetchOverride = u => { calls++; return Task.FromResult(("text/html", "<title>Hallo</title><p>Inhalt</p><a href='/b'>B</a>", u)); };
        w.Show("recherche");
        await w.ReadUrlAsync("example.org"); w.Show("recherche");
        Assert.Contains("Inhalt", w.Find<SelectableTextBlock>("rs-text").Text);
        await w.ReadUrlAsync("http://abcdefghij.onion"); w.Show("recherche");
        Assert.Equal(1, calls); Assert.NotNull(w.TryFind<Button>("rs-tor"));
        Assert.Single(w.Desk.SessionSources());
        w.Find<Button>("rs-end").Press();
        Assert.Empty(w.Desk.SessionSources());
    }
}
