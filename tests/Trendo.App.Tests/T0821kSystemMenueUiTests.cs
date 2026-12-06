using Avalonia.Controls;
using Avalonia.LogicalTree;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core.Programs;
using Trendo.Core.Sys.Geraete;
using Trendo.Core.Sys.Sichern;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;

namespace Trendo.App.Tests;

/// <summary>T-0821k K8: Je neuem System-Studio (Speicher, Autostart, Ereignisse, Bluetooth, Drucker &amp; Scanner, Fernzugriff, Dateien synchronisieren,
/// Sicherung &amp; Wiederherstellen) ein Fach-UI-Test im Standardzustand – Knopfleiste aus, nur die Menüleiste wie in Windows-Programmen. Die Hauptaktion
/// muss über das Menü erreichbar sein und echt arbeiten. Das System ist überall ein Ersatz im Speicher bzw. ein eigener Ordner %TEMP%\t0821k-menue-*.</summary>
[Collection("Claude")]
public class T0821kSystemMenue_Ui
{
    static async Task Until(Func<bool> ok, int ms = 20000, string? what = null) { for (var i = 0; i < ms / 20 && !ok(); i++) { Dispatcher.UIThread.RunJobs(); await Task.Delay(20); } Assert.True(ok(), what ?? "Bedingung nicht erreicht"); }
    static List<MenuCmd> Flat(IEnumerable<MenuCmd> items) => [.. items.SelectMany(c => c.Sub is { } s ? Flat(s).Prepend(c) : [c])];
    static string Daten() => Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "t0821k-menue-" + Guid.NewGuid().ToString("N")[..10])).FullName;
    static void Weg(string dir) { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    /// <summary>Programm im Standardzustand öffnen (Knopfleiste aus) und ein leeres Dokument anlegen.</summary>
    static ProgramDocument Oeffnen(MainWindow w, string key)
    {
        w.Width = 1600; w.Height = 1100;
        w.Show(key); Settle(); RealClick(w, w.Find<Button>("prog-tpl-leer")); Settle();
        var band = w.ActivePageRoot!.GetLogicalDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "prog-ribbon");
        Assert.False(band is { IsEffectivelyVisible: true }, key + ": Knopfleiste ist im Standardzustand sichtbar");
        return w.ProgramActive(key)!;
    }

    /// <summary>Den Menüeintrag des Befehls in der sichtbaren Menüleiste suchen und auslösen (wie ein Klick im Menü).</summary>
    static void Menue(MainWindow w, string key, string befehl)
    {
        Assert.True(w.ActiveMenuBar() is { IsEffectivelyVisible: true }, key + ": keine sichtbare Menüleiste");
        var eintraege = w.ActiveMenuBar() is { Tag: IEnumerable<MenuTop> m } ? m.SelectMany(t => Flat(t.Items)).Where(c => !c.IsSeparator).ToList() : [];
        var e = eintraege.FirstOrDefault(c => c.Id == "prog-cmd-" + befehl) ?? throw new Xunit.Sdk.XunitException($"{key}: „{befehl}“ fehlt im Menü ({eintraege.Count} Einträge)");
        Assert.True(e.Enabled?.Invoke() ?? true, $"{key}: Menüeintrag „{e.Label}“ ist gesperrt");
        e.Run!(); Settle();
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Speicher aufräumen: Knopfleiste aus → Menü „Ordner einlesen …“ liest einen Testordner ein (groß, doppelt)")]
    public async Task Speicher_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var dir = Daten();
        try
        {
            File.WriteAllBytes(Path.Combine(dir, "gross.bin"), new byte[2 * 1024 * 1024]);
            var gleich = new byte[200 * 1024]; gleich[7] = 42; // über der Grenze für doppelte Dateien (100 KB)
            File.WriteAllBytes(Path.Combine(dir, "a.bin"), gleich); File.WriteAllBytes(Path.Combine(dir, "b.bin"), gleich);
            MainWindow.FolderPickOverride = _ => dir;
            var d = Oeffnen(w, MainWindow.SpeicherKey);
            w.DcEinstellung(d, "gross", "1");
            Menue(w, MainWindow.SpeicherKey, "dc-ordner");
            await Until(() => MainWindow.DcBuch(d).Dateien >= 3 && !w.DcLaeuft(d), what: w.ProgramMessage(MainWindow.SpeicherKey));
            Assert.Contains(MainWindow.DcBuch(d).Gross, x => x.Pfad.EndsWith("gross.bin", StringComparison.Ordinal));
            Assert.Single(MainWindow.DcBuch(d).Doppelt);
        }
        finally { MainWindow.FolderPickOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Autostart: Knopfleiste aus → Menü „Einlesen“ liest die Einträge (Ersatz-System, nichts geschrieben)")]
    public async Task Autostart_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var f = T0821aAufraeumen_Ui.AutostartBeispiel();
        MainWindow.AutostartSystemOverride = () => f; MainWindow.SysJetztOverride = () => T0821aAufraeumen_Ui.Jetzt;
        try
        {
            var d = Oeffnen(w, MainWindow.AutostartKey);
            Menue(w, MainWindow.AutostartKey, "as-einlesen");
            await Until(() => MainWindow.AsBuch(d).Eintraege.Count == 4, what: w.ProgramMessage(MainWindow.AutostartKey));
            Assert.Equal(0, f.Schreibzugriffe);
        }
        finally { MainWindow.AutostartSystemOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Ereignisse: Knopfleiste aus → Menü „Protokolle lesen“ liest System, Anwendung und Setup (Ersatz)")]
    public async Task Ereignisse_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var q = T0821aAufraeumen_Ui.EreignisBeispiel();
        MainWindow.EreignisQuelleOverride = () => q; MainWindow.SysJetztOverride = () => T0821aAufraeumen_Ui.Jetzt;
        try
        {
            var d = Oeffnen(w, MainWindow.EreignisKey);
            Menue(w, MainWindow.EreignisKey, "ev-einlesen");
            await Until(() => MainWindow.EvBuch(d).Eintraege.Count == 6, what: w.ProgramMessage(MainWindow.EreignisKey));
            Assert.Contains(MainWindow.EvBuch(d).Eintraege, e => e.Id == 41);
        }
        finally { MainWindow.EreignisQuelleOverride = null; MainWindow.SysJetztOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Bluetooth: Knopfleiste aus → Menü „Geräte lesen“ liest die gekoppelten Geräte (Ersatz)")]
    public async Task Bluetooth_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var bt = new T0821bGeraete_Ui.FakeBt(); MainWindow.BluetoothSystemOverride = bt;
        try
        {
            var d = Oeffnen(w, MainWindow.BluetoothKey);
            Menue(w, MainWindow.BluetoothKey, "bt-lesen");
            await Until(() => w.GtLetzterLauf is { IsCompleted: true } && MainWindow.BtBuchVon(d).Geraete.Count == 1, what: w.ProgramMessage(MainWindow.BluetoothKey));
            Assert.Equal("Kopfhörer Beispiel", MainWindow.BtBuchVon(d).Geraete[0].Name);
            Assert.Equal(["lesen"], bt.Aufrufe);
        }
        finally { MainWindow.BluetoothSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Drucker & Scanner: Knopfleiste aus → Menü „Drucker lesen“ liest Drucker, Warteschlange und Scanner (Ersatz)")]
    public async Task Druck_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var ds = new T0821bGeraete_Ui.FakeDruck(); MainWindow.DruckSystemOverride = ds;
        try
        {
            var d = Oeffnen(w, MainWindow.DruckScanKey);
            Menue(w, MainWindow.DruckScanKey, "ds-lesen");
            await Until(() => w.GtLetzterLauf is { IsCompleted: true } && MainWindow.DsBuchVon(d).Drucker.Count == 2, what: w.ProgramMessage(MainWindow.DruckScanKey));
            Assert.Single(MainWindow.DsBuchVon(d).Scanner);
            Assert.Equal(["lesen"], ds.Aufrufe);
        }
        finally { MainWindow.DruckSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Fernzugriff: Knopfleiste aus → Menü „Verbinden …“ zeigt die Vorschau (startet nichts) → Ja startet ssh (Ersatz)")]
    public async Task Fernzugriff_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var fz = new T0821bGeraete_Ui.FakeFern(); MainWindow.FernSystemOverride = fz;
        try
        {
            var d = Oeffnen(w, MainWindow.FernKey);
            d.Edit("Testverbindung", x => { foreach (var (k, v) in Fernzugriff.Json(new FzBuch { Profile = [new FzProfil { Id = "a", Name = "Pi", Art = "ssh", Host = "192.168.178.30", Port = 22, Benutzer = "pi" }] })) x[k] = v?.DeepClone(); });
            w.Show(MainWindow.FernKey); Settle();
            Menue(w, MainWindow.FernKey, "fz-verbinden");
            Assert.NotNull(w.TryFind<Border>("fz-plan"));
            Assert.Empty(fz.Starts);
            var ja = w.Find<Button>("fz-plan-ja"); ja.BringIntoView(); Settle(); RealClick(w, ja); Settle();
            await Until(() => w.GtLetzterLauf is { IsCompleted: true } && fz.Starts.Count == 1);
            Assert.Contains("pi@192.168.178.30", fz.Starts[0].Argumente);
        }
        finally { MainWindow.FernSystemOverride = null; w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Dateien synchronisieren: Knopfleiste aus → Menü „Vergleichen“ zeigt die Vorschau und ändert nichts")]
    public async Task Abgleich_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var dir = Daten(); MainWindow.PapierkorbOverride = new OrdnerPapierkorb(Path.Combine(dir, "korb")); // Testmodus verlangt einen Ersatz-Papierkorb
        try
        {
            var l = Directory.CreateDirectory(Path.Combine(dir, "Links")).FullName; var r = Directory.CreateDirectory(Path.Combine(dir, "Rechts")).FullName;
            File.WriteAllText(Path.Combine(l, "Brief.txt"), "Hallo");
            var d = Oeffnen(w, MainWindow.AbgleichKey);
            w.FsSetzeOrdner(d, true, l); w.FsSetzeOrdner(d, false, r); w.Show(MainWindow.AbgleichKey); Settle();
            Menue(w, MainWindow.AbgleichKey, "fs-vergleichen");
            await Until(() => w.FsPlan(d) is not null, what: w.ProgramMessage(MainWindow.AbgleichKey));
            Assert.Contains(w.FsPlan(d)!.Zeilen, z => z.Pfad == "Brief.txt");
            Assert.False(File.Exists(Path.Combine(r, "Brief.txt"))); // nur Vorschau
        }
        finally { MainWindow.PapierkorbOverride = null; w.Close(); Weg(dir); }
    }

    [AvaloniaFact(DisplayName = "T-0821k K8 Sicherung & Wiederherstellen: Knopfleiste aus → Menü „Jetzt sichern“ schreibt einen Stand ins Ziel")]
    public async Task Sicherung_menue()
    {
        var (w, _, _) = Ui.Open(knopfleiste: false); var dir = Daten();
        try
        {
            var q = Directory.CreateDirectory(Path.Combine(dir, "Fotos")).FullName; var z = Directory.CreateDirectory(Path.Combine(dir, "Ziel")).FullName;
            File.WriteAllText(Path.Combine(q, "Urlaub.txt"), "Inhalt");
            var d = Oeffnen(w, MainWindow.SicherungKey);
            w.SbQuelleDazu(d, q); w.SbSetzeZiel(d, z); w.Show(MainWindow.SicherungKey); Settle();
            Menue(w, MainWindow.SicherungKey, "sb-jetzt");
            await Until(() => w.SbLauf is { IsCompleted: true } && Sicherung.Staende(MainWindow.SbAktiv(d)!).Count == 1, 60000, w.ProgramMessage(MainWindow.SicherungKey));
            Assert.True(File.Exists(Path.Combine(q, "Urlaub.txt"))); // Quelle unverändert
        }
        finally { w.Close(); Weg(dir); }
    }
}
