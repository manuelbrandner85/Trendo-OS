using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Trendo.App;
using Trendo.Core;
using Trendo.Core.Kreativ;
using Trendo.Core.Shell;
using Trendo.Core.Sys;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Lauf = Trendo.App.Tests.T0828bFotos_Ui.Lauf;

namespace Trendo.App.Tests;

/// <summary>T-0828e: Befunde der Abnahme von „Fotos verwalten“ an der Oberfläche – Ablehnen ohne Papierkorb, gesperrte Seitendateien, schnelles Blättern,
/// fehlende Ordner und Fotos, unerwartete Fehler. Fotos erzeugt der Test selbst; der echte Papierkorb wird nie benutzt.</summary>
[Collection("Claude")]
public class T0828eFotosFix_Ui
{
    static readonly string Nein = "Auf diesem Laufwerk gibt es keinen Papierkorb. Trendo löscht dort nichts.";
    /// <summary>ERSETZT: ein Laufwerk ohne Papierkorb – läuft durch den echten Helfer, nur die Windows-Stelle meldet „keiner da“.</summary>
    static void OhnePapierkorb(string p) => RecycleBin.Move(p, Trendo.Core.Principal.LocalOwner, Protokoll, x => throw new NoRecycleBinException(x));
    static readonly AuditLog Protokoll = new(Path.Combine(Path.GetTempPath(), "trendo-t0828e-audit-" + Environment.ProcessId, "audit.jsonl"));

    // ---------- 1 ----------

    [Fact(DisplayName = "T-0828e Papierkorb-Helfer: ohne Papierkorb bleibt die Datei und die Meldung sagt es; andere Gründe ebenso")]
    public void Helfer()
    {
        var f = Path.Combine(Path.GetTempPath(), "trendo-t0828e-" + Guid.NewGuid().ToString("N")[..8] + ".txt"); File.WriteAllText(f, "x");
        try
        {
            Assert.Equal(Nein, Assert.Throws<IOException>(() => OhnePapierkorb(f)).Message); Assert.True(File.Exists(f)); Assert.Equal(Nein, FriendlyError.Say(new IOException(Nein)));
            Assert.Equal("Der Papierkorb ist auf „Dateien sofort löschen“ gestellt. Trendo löscht dort nichts.", Assert.Throws<IOException>(() => RecycleBin.Move(f, Principal.LocalOwner, Protokoll, x => throw new NoRecycleBinException(x, "der Papierkorb ist auf „Dateien sofort löschen“ gestellt"))).Message);
        }
        finally { File.Delete(f); }
    }

    [AvaloniaFact(DisplayName = "T-0828e Fotos auf einem Laufwerk ohne Papierkorb: „Ja“ löscht nichts, meldet es klar und behauptet nichts vom Papierkorb")]
    public void Fotos_ohne_Papierkorb()
    {
        using var t = new Lauf().Auf(); t.W.TrashOverride = OhnePapierkorb; t.Klick("berg2.jpg"); t.Taste(PhysicalKey.Digit2); var f = t.F("berg2.jpg");
        t.Tap("fv-trash"); t.Tap("fv-trash-yes"); Assert.True(File.Exists(f) && File.Exists(f + ".xmp")); Assert.Equal(12, t.R.Count); Assert.Contains(Nein, t.Text("fv-note")); Assert.DoesNotContain("liegt im", t.Text("fv-note"));
    }

    [AvaloniaFact(DisplayName = "T-0828e Papierkorb nimmt auch „foto.xmp“ mit, außer eine RAW-Datei braucht sie noch")]
    public void Lightroom_im_Papierkorb()
    {
        using var t = new Lauf(); var alpen = Path.Combine(t.Dir, "Alpen"); foreach (var n in new[] { "berg0", "berg1" }) File.WriteAllText(Path.Combine(alpen, n + ".xmp"), "<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"/>"); File.WriteAllText(Path.Combine(alpen, "berg1.cr2"), "roh");
        t.Auf(); var weg = new List<string>(); t.W.TrashOverride = f => { weg.Add(Path.GetFileName(f)); File.Delete(f); };
        t.Klick("berg0.jpg"); t.Klick("berg1.jpg", RawInputModifiers.Control); t.Tap("fv-trash"); t.Tap("fv-trash-yes"); Assert.Equal(["berg0.jpg", "berg0.xmp", "berg1.jpg"], weg.Order()); Assert.True(File.Exists(Path.Combine(alpen, "berg1.xmp")));
    }

    [AvaloniaFact(DisplayName = "T-0828e Doppelte im Fotoalbum: scheitert eine Kopie, gehen die übrigen trotzdem, und Liste und Meldung stimmen")]
    public void Doppelte_teilweise()
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1100;
        try
        {
            void Click(string name) { var b = V<Control>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Control>(w, name)); Settle(); }
            var dir = Path.Combine(root, "Fotos"); Directory.CreateDirectory(Path.Combine(dir, "Kopien"));
            foreach (var i in new[] { 1, 2 }) { var f = Path.Combine(dir, $"b{i}.jpg"); File.WriteAllBytes(f, T0828bFotos_Ui.Bild(i, 320, 240)); File.SetCreationTime(f, new DateTime(2020, 1, 1)); File.Copy(f, Path.Combine(dir, "Kopien", $"b{i} Kopie.jpg")); File.SetCreationTime(Path.Combine(dir, "Kopien", $"b{i} Kopie.jpg"), new DateTime(2021, 1, 1)); }
            w.TrashOverride = p => { if (p.EndsWith("b1 Kopie.jpg", StringComparison.Ordinal)) OhnePapierkorb(p); File.Delete(p); }; w.PhotoFoldersOverride = [dir]; w.Show("medien"); Settle();
            T0828bFotos_Ui.Bis(() => w.PhotosLoaded.Count == 4, "Fotos"); Click("photo-nav-dups"); Click("photo-dups-find"); Click("photo-dups-trash"); Click("photo-dups-yes");
            Assert.True(File.Exists(Path.Combine(dir, "Kopien", "b1 Kopie.jpg"))); Assert.Equal(3, w.PhotosLoaded.Count); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("1 Kopien im Papierkorb. „b1 Kopie.jpg“ bleibt, wo es ist. " + Nein)); Assert.Contains("1 Kopien", w.Find<TextBlock>("photo-dups-sum").Text);
        }
        finally { w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0828e Trendo Musik: Lied auf einem Laufwerk ohne Papierkorb bleibt in der Liste, mit klarer Meldung statt Absturz")]
    public void Musik_ohne_Papierkorb()
    {
        var (w, _, root) = Ui.Open(); MainWindow.SongRecycleOverride = OhnePapierkorb;
        try
        {
            Directory.CreateDirectory(root); var f = Path.Combine(root, "lied.mp3"); File.WriteAllText(f, "ID3"); var lib = new SongLibrary(w.Core.DataRoot); var s = lib.Add(new MusicSong { Title = "Sommer", Style = "Pop", Seconds = 30, File = f });
            w.Show("musik-studio"); Settle(); w.MsSongActions(s).First(a => a.Id == "delete").Run(); Settle();
            Assert.True(File.Exists(f)); Assert.Single(lib.All()); Assert.Contains(w.GetLogicalTexts(), x => x.Contains("„Sommer“ ist noch da. " + Nein));
        }
        finally { MainWindow.SongRecycleOverride = null; w.Close(); }
    }

    // ---------- Zusatz: Kinderprofil ----------

    static (MainWindow W, string Root) Profil(bool kind)
    {
        var root = Path.Combine(Path.GetTempPath(), "trendo-ui-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(root); new UserSettings { SetupDone = true, Child = kind, Name = kind ? "Kind" : "Erika Muster" }.Save(root);
        var w = new MainWindow(new TrendoCore(root, new InMemorySecretStore(), new FakeLauncher(), offline: true), new AppOptions(root, null, 0, true, Isolated: true), new Probe("browser")) { Width = 1600, Height = 1100 }; w.FreigabeConfirm = _ => Task.FromResult(true); w.Show(); Settle(); return (w, root);
    }

    [AvaloniaTheory(DisplayName = "T-0828e Papierkorb und Kinderprofil: außerhalb der Freigabe bleibt jede Datei (Doppelte, einzelnes Foto, Speicherkarte); Erwachsene wie bisher")]
    [InlineData(true), InlineData(false)]
    public void Kinderprofil(bool kind)
    {
        var (w, root) = Profil(kind); var weg = new List<string>(); w.TrashOverride = weg.Add;
        try
        {
            void Click(string name) { var b = V<Control>(w, name); b.BringIntoView(); Settle(); RealClick(w, V<Control>(w, name)); Settle(); }
            var dir = Path.Combine(root, "Fotos"); Directory.CreateDirectory(dir); var a = Path.Combine(dir, "a.jpg"); File.WriteAllBytes(a, T0828bFotos_Ui.Bild(1, 320, 240)); File.SetCreationTime(a, new DateTime(2020, 1, 1)); var b2 = Path.Combine(dir, "a Kopie.jpg"); File.Copy(a, b2); File.SetCreationTime(b2, new DateTime(2021, 1, 1));
            w.PhotoFoldersOverride = [dir]; w.Show("medien"); Settle(); T0828bFotos_Ui.Bis(() => w.PhotosLoaded.Count == 2, "Fotos"); Click("photo-nav-dups"); Click("photo-dups-find"); Click("photo-dups-trash"); Click("photo-dups-yes");
            Assert.Equal(kind ? [] : [b2], weg); Assert.Equal(kind ? 2 : 1, w.PhotosLoaded.Count); if (kind) Assert.Contains(w.GetLogicalTexts(), x => x.Contains("0 Kopien im Papierkorb. „a Kopie.jpg“ bleibt, wo es ist. " + Rbac.NurErwachseneOrt));
            weg.Clear(); w.PhotoOpenForPreview(a); w.Show("medien"); Settle(); Click("photo-trash"); Click("photo-trash-yes"); Assert.Equal(kind ? [] : [a], weg); if (kind) Assert.Contains(w.PhotosLoaded, p => p.Path == a);
            weg.Clear(); w.DiskSelect(new DiskMap.Node(a, "a.jpg", false)); w.DiskTrash(true); Settle(); Assert.Equal(kind ? [] : [a], weg); Assert.True(File.Exists(a));
            Assert.Equal(kind ? 3 : 0, w.Core.Audit.ReadAll().Count(e => e.Action == "rbac.denied")); // jede Ablehnung steht im Protokoll
        }
        finally { w.Close(); }
    }

    [Fact(DisplayName = "T-0828e Papierkorb zentral: Kind löscht Eigenes im Datenordner von Trendo und in der Freigabe, sonst nichts – auch nicht über eine Verknüpfung dorthin")]
    public void Kind_Eigenes()
    {
        if (!OperatingSystem.IsWindows()) { Assert.Skip("Übersprungen – legt eine Junction an, nur unter Windows; für Linux gilt Kinderprofil_Linux."); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0828e-" + Guid.NewGuid().ToString("N")[..8]); string N(string r) { var f = Path.Combine(dir, r); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, "x"); return f; }
        var kind = Principal.ForProfile(true); var weg = new List<string>(); var eigen = Path.Combine(dir, "daten"); var lied = N(Path.Combine("daten", "lied.mp3")); var fremd = N(Path.Combine("fremd", "x.mp3")); var frei = N(Path.Combine("frei", "y.mp3"));
        using var p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{Path.Combine(eigen, "link")}\" \"{Path.Combine(dir, "fremd")}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!; p.WaitForExit(10000);
        try
        {
            RecycleBin.Move(lied, kind, Protokoll, weg.Add, own: eigen); Assert.Throws<UnauthorizedAccessException>(() => RecycleBin.Move(fremd, kind, Protokoll, weg.Add, own: eigen)); Assert.Throws<UnauthorizedAccessException>(() => RecycleBin.Move(lied, kind, Protokoll, weg.Add));
            Assert.Throws<UnauthorizedAccessException>(() => RecycleBin.Move(Path.Combine(eigen, "link", "x.mp3"), kind, Protokoll, weg.Add, own: eigen));
            using (ChildWrite.TestScope(Path.Combine(dir, "frei"))) RecycleBin.Move(frei, kind, Protokoll, weg.Add); RecycleBin.Move(fremd, Principal.LocalOwner, Protokoll, weg.Add); Assert.Equal([lied, frei, fremd], weg);
        }
        finally { Directory.Delete(Path.Combine(eigen, "link")); Directory.Delete(dir, true); }
    }

    // ---------- 2, 6 ----------

    [AvaloniaFact(DisplayName = "T-0828e Sterne per Taste bei 251 fremden Schlagwörtern, Strg+Z: Seitendatei danach Byte für Byte wie vorher")]
    public void Sterne_und_zurueck()
    {
        using var t = new Lauf(); var f = Path.Combine(t.Dir, "Alpen", "berg0.jpg"); var worte = string.Concat(Enumerable.Range(0, 250).Select(i => $"<rdf:li>Wort {i}</rdf:li>")) + $"<rdf:li>{new string('L', 120)}</rdf:li>";
        File.WriteAllText(f + ".xmp", $"<x:xmpmeta xmlns:x=\"adobe:ns:meta/\"><rdf:RDF xmlns:rdf=\"http://www.w3.org/1999/02/22-rdf-syntax-ns#\"><rdf:Description rdf:about=\"\" xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:subject><rdf:Bag>{worte}</rdf:Bag></dc:subject></rdf:Description></rdf:RDF></x:xmpmeta>");
        var alt = File.ReadAllText(f + ".xmp"); t.Auf(); t.Klick("berg0.jpg"); t.Taste(PhysicalKey.Digit5); Assert.Contains(worte, File.ReadAllText(f + ".xmp")); Assert.Equal(5, PhotoXmp.Read(f).Rating);
        t.Taste(PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(alt, File.ReadAllText(f + ".xmp")); Assert.Equal(251, t.P("berg0.jpg").Mark.Keywords.Count); Assert.Equal(0, t.P("berg0.jpg").Mark.Rating);
    }

    [AvaloniaFact(DisplayName = "T-0828e Gesperrte Seitendateien: 12 Fotos bewerten hält die Seite nicht an, die Meldung nennt die Ursache, die Anzeige kehrt zum echten Stand zurück")]
    public void Gesperrt()
    {
        using var t = new Lauf().Auf(); t.Klick("berg0.jpg"); t.Taste(PhysicalKey.A, RawInputModifiers.Control); t.Taste(PhysicalKey.Digit1); t.Klick("berg0.jpg"); t.Taste(PhysicalKey.A, RawInputModifiers.Control);
        var offen = t.W.FotosGeladen.Select(p => new FileStream(p.Path + ".xmp", FileMode.Open, FileAccess.Read, FileShare.ReadWrite)).ToList(); t.Warten = false; var sw = Stopwatch.StartNew();
        try
        {
            t.Taste(PhysicalKey.Digit5); var halt = sw.ElapsedMilliseconds; Assert.Equal(5, t.P("berg0.jpg").Mark.Rating); // sofort zu sehen
            Assert.True(halt < 1500, $"Oberfläche {halt} ms blockiert"); t.Warten = true; t.Ruhe(); TestContext.Current.TestOutputHelper!.WriteLine($"Oberfläche {halt} ms, gesamt {sw.ElapsedMilliseconds} ms"); Assert.True(sw.ElapsedMilliseconds < 8000, $"{sw.ElapsedMilliseconds} ms");
        }
        finally { offen.ForEach(o => o.Dispose()); }
        Assert.Contains("12 Fotos nicht gespeichert", t.Text("fv-note")); Assert.Contains("anderen Programm geöffnet", t.Text("fv-note")); Assert.All(t.W.FotosGeladen, p => Assert.Equal(1, p.Mark.Rating));
        File.SetAttributes(t.F("berg0.jpg") + ".xmp", FileAttributes.ReadOnly); t.Klick("berg0.jpg"); t.Taste(PhysicalKey.Digit5); Assert.Contains("schreibgeschützt", t.Text("fv-note")); Assert.Equal(1, t.P("berg0.jpg").Mark.Rating); File.SetAttributes(t.F("berg0.jpg") + ".xmp", FileAttributes.Normal);
        t.Taste(PhysicalKey.Digit5); Assert.Equal(5, PhotoXmp.Read(t.F("berg0.jpg")).Rating); t.Taste(PhysicalKey.Z, RawInputModifiers.Control); Assert.Equal(1, PhotoXmp.Read(t.F("berg0.jpg")).Rating);
    }

    [AvaloniaFact(DisplayName = "T-0828e Schnelle Eingaben hintereinander: keine geht verloren, Strg+Z nimmt sie in richtiger Reihenfolge zurück")]
    public void Schnell_hintereinander()
    {
        using var t = new Lauf().Auf(); t.Klick("berg0.jpg"); var f = t.F("berg0.jpg"); t.Warten = false;
        foreach (var k in new[] { PhysicalKey.Digit1, PhysicalKey.Digit2, PhysicalKey.Digit3, PhysicalKey.Digit8, PhysicalKey.Digit5 }) t.Taste(k);
        t.Taste(PhysicalKey.Z, RawInputModifiers.Control); t.Taste(PhysicalKey.Z, RawInputModifiers.Control); t.Warten = true; t.Ruhe(); Assert.Equal((3, ""), (PhotoXmp.Read(f).Rating, PhotoXmp.Read(f).Label)); Assert.Equal(3, t.P("berg0.jpg").Mark.Rating);
        for (var i = 0; i < 3; i++) t.Taste(PhysicalKey.Z, RawInputModifiers.Control);
        Assert.False(File.Exists(f + ".xmp")); Assert.False(t.W.Find<Button>("fv-undo").IsVisible);
    }

    // ---------- 7 ----------

    [AvaloniaFact(DisplayName = "T-0828e Lupe: elfmal schnell weiter lädt höchstens ein Foto zugleich und am Ende das richtige")]
    public void Schnell_blaettern()
    {
        using var t = new Lauf().Auf(); int laufend = 0, hoechstens = 0, gesamt = 0; var zuletzt = "";
        MainWindow.FotosDecodeOverride = (p, kante) => { var n = Interlocked.Increment(ref laufend); lock (t) { hoechstens = Math.Max(hoechstens, n); gesamt++; zuletzt = p; } Thread.Sleep(150); try { return FotoBilder.Decode(p, kante); } finally { Interlocked.Decrement(ref laufend); } };
        try
        {
            t.Klick(t.R.Photos[0].Name); t.Taste(PhysicalKey.Enter); for (var i = 0; i < 11; i++) t.Taste(PhysicalKey.ArrowRight);
            T0828bFotos_Ui.Bis(() => t.W.FotosLupe is { HasImage: true }, "letztes Foto"); Assert.Equal(1, hoechstens); Assert.True(gesamt <= 6, $"{gesamt} Dekodierungen"); Assert.Equal(t.R.Photos[^1].Path, zuletzt); Assert.Contains("12 von 12", t.Text("fv-lupe-text"));
        }
        finally { MainWindow.FotosDecodeOverride = null; }
    }

    // ---------- 8, 9 ----------

    [AvaloniaFact(DisplayName = "T-0828e Gesperrtes Foto und verschwundener Ordner: Hinweis mit Anzahl und Grund, Eintrag lässt sich herausnehmen")]
    public void Fehlendes()
    {
        using var t = new Lauf(); var zu = Path.Combine(t.Dir, "Alpen", "berg0.jpg"); var stick = Path.Combine(Path.GetDirectoryName(t.Dir)!, "Stick"); Directory.CreateDirectory(stick); File.Copy(zu, Path.Combine(stick, "s.jpg"));
        using (new FileStream(zu, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { t.Auf(); Assert.Equal(11, t.R.Count); Assert.Contains("1 Foto fehlt hier (in einem anderen Programm geöffnet): „berg0.jpg“", t.Text("fv-problems-text")); }
        t.Tap("fv-reload"); t.Da(); Assert.Equal(12, t.R.Count); Assert.Null(t.W.TryFind<Border>("fv-problems"));
        var d = t.W.ProgramActive("fotos-verwalten-programm")!; d.Edit("Stick", x => ((System.Text.Json.Nodes.JsonArray)x["folders"]!).Add(stick)); t.W.Show("fotos-verwalten-programm"); t.Da(); Assert.Equal(13, t.R.Count);
        Directory.Delete(stick, true); t.Tap("fv-reload"); t.Da(); Assert.Equal(12, t.R.Count); Assert.Contains("Nicht erreichbar: „" + stick, t.Text("fv-problems-text"));
        t.Tap("fv-missing-remove-0"); t.Da(); Assert.Null(t.W.TryFind<Border>("fv-problems")); Assert.Equal(12, t.R.Count); Assert.Single(d.List("folders"));
    }

    [Fact(DisplayName = "T-0828e Linux, echte Verknüpfungen: Ein Kind löscht über einen verlinkten Ordner nichts Fremdes; die Verknüpfung selbst und eigene Lieder gehen")]
    public void Kinderprofil_Linux()
    {
        if (!OperatingSystem.IsLinux()) { Assert.Skip("Übersprungen – nur unter Linux prüfbar (echte symbolische Verknüpfungen)."); return; }
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0828e-linux-" + Guid.NewGuid().ToString("N")); var eigen = Path.Combine(dir, "eigen"); var fremd = Path.Combine(dir, "fremd"); Directory.CreateDirectory(eigen); Directory.CreateDirectory(fremd);
        try
        {
            File.WriteAllText(Path.Combine(fremd, "x.mp3"), "x"); var lied = Path.Combine(eigen, "lied.mp3"); File.WriteAllText(lied, "x"); var link = Path.Combine(eigen, "link"); Directory.CreateSymbolicLink(link, fremd); Directory.CreateSymbolicLink(Path.Combine(dir, "heim"), eigen);
            var kind = Principal.ForProfile(true); var weg = new List<string>(); void Lösche(string p, string own) => RecycleBin.Move(p, kind, Protokoll, weg.Add, own: own);
            Assert.Throws<UnauthorizedAccessException>(() => Lösche(Path.Combine(link, "x.mp3"), eigen)); Assert.Empty(weg);
            Lösche(lied, eigen); Lösche(link, eigen); Lösche(Path.Combine(dir, "heim", "lied.mp3"), Path.Combine(dir, "heim")); Assert.Equal([lied, link, Path.Combine(dir, "heim", "lied.mp3")], weg);
        }
        finally { Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "T-0828e Verknüpfter Ordner im Fotoordner: Fotobibliothek und Medien lassen ihn aus und sagen, wie man ihn dazunimmt")]
    public void Verknuepfter_Ordner()
    {
        using var t = new Lauf(); var woanders = Path.Combine(Path.GetDirectoryName(t.Dir)!, "woanders"); Directory.CreateDirectory(woanders); File.Copy(Path.Combine(t.Dir, "Alpen", "berg0.jpg"), Path.Combine(woanders, "fremd.jpg")); var link = Path.Combine(t.Dir, "link");
        using (var p = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{link}\" \"{woanders}\"") { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true })!) p.WaitForExit(10000);
        try
        {
            const string hinweis = "Verknüpfter Ordner übersprungen. Füge ihn direkt als Ordner hinzu, wenn du ihn sehen willst: „link“";
            t.Auf(); Assert.Equal(12, t.R.Count); Assert.Equal(hinweis, t.Text("fv-problems-text"));
            t.W.PhotoFoldersOverride = [t.Dir]; t.W.Show("medien"); T0828bFotos_Ui.Bis(() => t.W.PhotosLoaded.Count == 12, "Medien"); Assert.Contains(hinweis, t.W.GetLogicalTexts());
        }
        finally { Directory.Delete(link); }
    }

    [AvaloniaFact(DisplayName = "T-0828e Alle Ordner weg: statt einer leeren Seite steht da, was fehlt")]
    public void Alles_weg()
    {
        BrauchtDenPc.Wenn("Fotoordner im laufenden Betrieb umbenennen; auf dem GitHub-Rechner hält Windows den frisch beschriebenen Ordner noch fest (Zugriff verweigert, Lauf 1 und 2)."); // T-0831
        using var t = new Lauf().Auf(); var weg = t.Dir + " weg"; Directory.Move(t.Dir, weg); t.Tap("fv-reload"); Assert.Contains(t.Dir, t.Text("fv-problems-text")); Directory.Move(weg, t.Dir); t.Tap("fv-reload"); t.Da(); Assert.Equal(12, t.R.Count);
    }

    // ---------- 10 ----------

    [AvaloniaTheory(DisplayName = "T-0828e Ähnliche suchen: unerwarteter Fehler bei einem oder allen Fotos beendet die Suche mit Meldung, der Knopf ist wieder frei")]
    [InlineData(false), InlineData(true)]
    public void Aehnliche_Fehler(bool alle)
    {
        using var t = new Lauf().Auf(); MainWindow.FotosPrintOverride = p => alle || p.EndsWith("berg1.jpg", StringComparison.Ordinal) ? throw new NotSupportedException("unbekanntes Format") : FotoBilder.Print(p);
        try
        {
            t.Tap("fv-view-aehnlich"); t.Tap("fv-similar-go"); T0828bFotos_Ui.Bis(() => !t.W.FotosBeschaeftigt, "Suche beendet"); Assert.Equal("Ähnliche suchen", V<Button>(t.W, "fv-similar-go").Content);
            Assert.Equal(alle ? 0 : 1, t.W.FotosGruppen); Assert.Contains(alle ? "12 Fotos ließen sich nicht vergleichen" : "1 Foto ließ sich nicht vergleichen", t.Text("fv-note"));
        }
        finally { MainWindow.FotosPrintOverride = null; }
    }

    // ---------- Niedrig ----------

    static PhotoItem Item(string f) => new() { Path = f, Taken = DateTime.Now, Ticks = 1 };

    [AvaloniaFact(DisplayName = "T-0828e Vorschaubilder: doppelte Anforderung derselben Kachel zählt einmal; gesperrte Bilder kommen nach „Neu einlesen“")]
    public void Vorschau_Zaehler()
    {
        var dir = Path.Combine(Path.GetTempPath(), "trendo-t0828e-" + Guid.NewGuid().ToString("N")[..8]); Directory.CreateDirectory(dir);
        try
        {
            var f = Path.Combine(dir, "a.jpg"); File.WriteAllBytes(f, T0828bFotos_Ui.Bild(1, 400, 300)); UiThread.Remember(); using var pics = new FotoBilder(); var k = new FotoKachel(); var p = Item(f);
            using (new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { k.Bind(0, p, 170, pics); T0828bFotos_Ui.Bis(() => pics.Waiting == 0, "gesperrt"); } Assert.False(k.HasImage); Assert.Equal(0, pics.InUse);
            k.Clear(pics); k.Bind(0, p, 170, pics); Settle(); Assert.False(k.HasImage); k.Clear(pics); pics.ForgetFailed();
            k.Bind(0, p, 170, pics); k.Clear(pics); k.Bind(0, p, 170, pics); T0828bFotos_Ui.Bis(() => k.HasImage, "Vorschaubild"); Assert.Equal(1, pics.InUse); k.Clear(pics); Assert.Equal(0, pics.InUse);
        }
        finally { Directory.Delete(dir, true); }
    }

    [AvaloniaFact(DisplayName = "T-0828e Einrichtung: ihre Desktop-Symbole sind ein eigener Schritt; „Rückgängig“ nimmt nur sie weg, nichts davor")]
    public void Einrichtung_Rueckgaengig()
    {
        var (w, _, _) = Ui.Open();
        try
        {
            w.Settings.SetupDone = false; w.Settings.Interests = [Interests.All[0].Id]; w.Settings.DesktopIcons.Clear(); var vorher = w.Settings.DesktopIcons.ToList();
            w.FinishSetup(); Settle(); Assert.True(w.Settings.SetupDone); Assert.NotEmpty(w.Settings.DesktopIcons); Assert.True(w.DesktopCanUndo); w.DesktopUndo(); Assert.Equal(vorher, w.Settings.DesktopIcons); w.DesktopRedo(); Assert.NotEmpty(w.Settings.DesktopIcons);
        }
        finally { w.Close(); }
    }
}
