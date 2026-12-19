// Rendert die Oberfläche headless mit Skia in eine PNG (Design-Vergleich ohne Windows-PC).
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Trendo.App;
using Trendo.Core;

var outPath = args.Length > 0 ? args[0] : "render.png";
int w = args.Length > 1 ? int.Parse(args[1]) : 1536, h = args.Length > 2 ? int.Parse(args[2]) : 1024;
var shot = Environment.GetEnvironmentVariable("TRENDO_SHOT");
AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).WithInterFont().SetupWithoutStarting();
if (DateTime.TryParse(Environment.GetEnvironmentVariable("TRENDO_BK_JETZT"), System.Globalization.CultureInfo.InvariantCulture, out var bkJetzt)) MainWindow.BookingNowOverride = () => bkJetzt; // T-0823i: feste Uhr der Terminbuchung
if (Environment.GetEnvironmentVariable("TRENDO_LEISTE_AUDIT") is { Length: > 0 }) // T-0816 (D1, D9): Leisten aller Stile mit echter Schrift prüfen – 1366 × 768 und 1920 × 1080, Größe 100/130 %, Startseite und zehn Fenster
{
    var found = new List<string>(); var cases = 0;
    foreach (var style in new[] { "trendo", "windows", "mac", "linux" })
        foreach (var (aw, ah) in new[] { (1366, 768), (1920, 1080) })
            foreach (var k in new[] { 1.0, 1.3 })
                foreach (var scene in style == "trendo" ? new[] { "Startseite", "Startseite ohne Web-Apps", "zehn Fenster" } : ["Startseite", "zehn Fenster"])
                {
                    var ar = Path.Combine(Path.GetTempPath(), "trendo-leiste-audit-" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(ar);
                    var us = UserSettings.Load(ar); us.SetupDone = true; us.Style = style; us.UiScale = k; us.ReduceMotion = true;
                    us.PinnedStudios = [.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(10)]; us.ProjectsFolder = Path.Combine(ar, "Projekte"); us.Save(ar);
                    var acore = new TrendoCore(ar, new InMemorySecretStore(), new NoopL());
                    if (style == "trendo" && scene != "Startseite ohne Web-Apps") foreach (var app in WebApps.Catalog.Take(5)) WebApps.Install(ar, app.Id, acore.Audit, Principal.LocalOwner);
                    var awin = new MainWindow(acore, new AppOptions(ar, null, 0, Isolated: true), new DefaultToolProbe()) { Width = aw, Height = ah, WindowState = Avalonia.Controls.WindowState.Normal };
                    awin.Show();
                    void Settle() { for (var i = 0; i < 12; i++) { Dispatcher.UIThread.RunJobs(); awin.UpdateLayout(); } }
                    Settle();
                    if (scene.StartsWith("Startseite", StringComparison.Ordinal)) awin.Show("start");
                    else foreach (var page in new[] { "brief", "spiele", "3d", "settings", "werkzeuge", "office", "downloads", "medien", "ki", "projects" }) { awin.Show(page); Dispatcher.UIThread.RunJobs(); }
                    Settle();
                    found.AddRange(awin.ShellAudit(true, $"{style} {aw}x{ah} {k * 100:0} % {scene}: "));
                    cases++;
                    awin.Close();
                    try { Directory.Delete(ar, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine($"Prüfordner bleibt liegen ({ar}): {e.Message}"); }
                }
    File.WriteAllLines(outPath, found);
    Console.WriteLine($"OK {found.Count} Befunde in {cases} Fällen → {outPath}");
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_KOPF_AUDIT") is { Length: > 0 } kopfListe) // T-0820i: Kopfzeile der Programme mit echter Schrift – 1600 × 1000, „Professionell“, Vorlage mit dem längsten Namen
{
    string[] kopfKeys = kopfListe == "1"
        ? [MainWindow.MahnKey, MainWindow.SpesenKey, MainWindow.PreisKey, MainWindow.FlyKey, MainWindow.VsKey, MainWindow.NlKey, MainWindow.SocialKey, MainWindow.PhotoKey, MainWindow.BookingKey]
        : kopfListe.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var found = new List<string>(); var cases = 0;
    var ar = Path.Combine(Path.GetTempPath(), "trendo-kopf-audit-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(ar);
    var us = UserSettings.Load(ar); us.SetupDone = true; us.ReduceMotion = true; us.ProjectsFolder = Path.Combine(ar, "Projekte"); us.Save(ar);
    var kcore = new TrendoCore(ar, new InMemorySecretStore(), new NoopL());
    var kwin = new MainWindow(kcore, new AppOptions(ar, null, 0, Isolated: true), new DefaultToolProbe()) { Width = 1600, Height = 1000, WindowState = Avalonia.Controls.WindowState.Normal };
    kwin.Show();
    void KSettle() { for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); kwin.UpdateLayout(); Thread.Sleep(20); } }
    kwin.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Profi);
    // T-0833b: geprüft wird, ob der Hinweis passt – nicht, ob er nach 4 s verschwindet. Unter Last brauchten Öffnen und Auslegen länger, der Hinweis war dann schon weg
    // („Hinweis in der Kopfzeile fehlt“). Deshalb steht er hier, bis das Programm wieder geschlossen ist.
    MainWindow.PassingNoteHold = TimeSpan.FromMinutes(10);
    foreach (var key in kopfKeys)
    {
        var tpl = MainWindow.Programs[key].Templates.Where(t => t.Id != "leer").OrderByDescending(t => t.Name.Length).Select(t => t.Id).FirstOrDefault() ?? "leer";
        kwin.ProgramNew(key, tpl); kwin.Show(key); KSettle();
        found.AddRange(kwin.HeadAudit($"{key} ({tpl}): "));
        if (Environment.GetEnvironmentVariable("TRENDO_KOPF_BILD") is { Length: > 0 } kb) { Directory.CreateDirectory(kb); kwin.CaptureRenderedFrame()?.Save(Path.Combine(kb, key + ".png")); }
        cases++;
        kwin.ProgramClose(key, 0); KSettle();
    }
    kwin.Close();
    try { Directory.Delete(ar, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine($"Prüfordner bleibt liegen ({ar}): {e.Message}"); }
    File.WriteAllLines(outPath, found);
    Console.WriteLine($"OK {found.Count} Befunde in {cases} Fällen → {outPath}");
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_T0822B_BILDER") is { Length: > 0 } t22bDir) // T-0822b: Programme ohne Hülle – vorher (Knopfleiste an) und nachher (aus, Standard), Einfach/Professionell
{
    Directory.CreateDirectory(t22bDir);
    var seiten = (Environment.GetEnvironmentVariable("TRENDO_T0822B_SEITEN") ?? "text,brief,posteingang,tabelle,praesentation,cad").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var baender = (Environment.GetEnvironmentVariable("TRENDO_T0822B_BAND") ?? "an,aus").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    var lines = new List<string> { "bild\tsichtbare_knoepfe_der_knopfleiste\tmenueeintraege" };
    var ar = Path.Combine(Path.GetTempPath(), "trendo-t0822b-" + Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(ar);
    var us = UserSettings.Load(ar); us.SetupDone = true; us.ReduceMotion = true; us.ProjectsFolder = Path.Combine(ar, "Projekte"); us.Save(ar);
    var tcore = new TrendoCore(ar, new InMemorySecretStore(), new NoopL());
    var twin = new MainWindow(tcore, new AppOptions(ar, null, 0, Isolated: true), new DefaultToolProbe()) { Width = w, Height = h, WindowState = Avalonia.Controls.WindowState.Normal };
    twin.Show();
    void BSettle() { for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); twin.UpdateLayout(); Thread.Sleep(15); } }
    foreach (var level in new[] { Trendo.Core.Programs.UserLevel.Einfach, Trendo.Core.Programs.UserLevel.Profi })
        foreach (var key in seiten)
            foreach (var bandWort in baender)
            {
                var band = bandWort == "an";
                twin.ProgramSetLevel(level); twin.ProgramBand = band;
                twin.Show(key); twin.PageBandPrepare(key); twin.Show(key);
                if (twin.Windows.Active is { Maximized: false } aw2) { twin.Windows.ToggleMaximize(aw2.Id); twin.Show(key); }
                BSettle();
                var name = $"{key}-{Trendo.Core.Programs.UserLevel.Id(level)}-{(band ? "vorher-knopfleiste" : "nachher-menueleiste")}";
                var proot = twin.ActivePageRoot!;
                var bandButtons = MainWindow.PageBandControls(key, proot).SelectMany(c => c.GetLogicalDescendants().OfType<Button>().Prepend(c as Button).OfType<Button>()).Distinct().Count(b => b.IsEffectivelyVisible && !MainWindow.IsBandKeep(b) && Avalonia.VisualTree.VisualExtensions.IsAttachedToVisualTree(b));
                var menuItems = twin.ActiveMenuBar() is { Tag: IEnumerable<Trendo.Core.Programs.MenuTop> m } ? m.SelectMany(t => Trendo.Core.Programs.ProgramMenu.Flat(t.Items)).Count(c => !c.IsSeparator) : 0;
                lines.Add($"{name}.png\t{bandButtons}\t{menuItems}");
                twin.CaptureRenderedFrame()?.Save(Path.Combine(t22bDir, name + ".png"));
            }
    twin.Close();
    try { Directory.Delete(ar, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine($"Prüfordner bleibt liegen ({ar}): {e.Message}"); }
    File.WriteAllLines(Path.Combine(t22bDir, "messung.tsv"), lines);
    Console.WriteLine($"OK {lines.Count - 1} Bilder → {t22bDir}");
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_T0822_BILDER") is { Length: > 0 } t22Dir) // T-0822: vorher (Knopfleiste an) und nachher (aus, Standard) – vier Programme, Einfach/Professionell, Trendo- und Windows-Stil
{
    Directory.CreateDirectory(t22Dir);
    string[] t22Keys = [MainWindow.CvKey, MainWindow.ArtKey, MainWindow.SpesenKey, MainWindow.BookingKey];
    var lines = new List<string> { "bild\tarbeitsflaeche_oben_px\tarbeitsflaeche_hoehe_px\tsichtbare_knoepfe_der_knopfleiste\tmenueeintraege\tbefunde" };
    foreach (var style in new[] { "trendo", "windows" })
    {
        var ar = Path.Combine(Path.GetTempPath(), "trendo-t0822-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ar);
        var us = UserSettings.Load(ar); us.SetupDone = true; us.ReduceMotion = true; us.Style = style; us.ProjectsFolder = Path.Combine(ar, "Projekte"); us.Save(ar);
        var tcore = new TrendoCore(ar, new InMemorySecretStore(), new NoopL());
        var twin = new MainWindow(tcore, new AppOptions(ar, null, 0, Isolated: true), new DefaultToolProbe()) { Width = w, Height = h, WindowState = Avalonia.Controls.WindowState.Normal };
        twin.Show();
        void TSettle() { for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); twin.UpdateLayout(); Thread.Sleep(15); } }
        foreach (var level in style == "trendo" ? new[] { Trendo.Core.Programs.UserLevel.Einfach, Trendo.Core.Programs.UserLevel.Profi } : [Trendo.Core.Programs.UserLevel.Profi])
            foreach (var key in t22Keys)
                foreach (var band in new[] { true, false })
                {
                    twin.ProgramSetLevel(level); twin.ProgramBand = band;
                    while (twin.ProgramDocs(key).Count > 0) twin.ProgramClose(key, 0);
                    var tpl = MainWindow.Programs[key].Templates.FirstOrDefault(t => t.Id != "leer")?.Id ?? "leer";
                    twin.Show(key); twin.ProgramNew(key, tpl); twin.Show(key);
                    if (twin.Windows.Active is { Maximized: false } aw2) { twin.Windows.ToggleMaximize(aw2.Id); twin.Show(key); }
                    TSettle();
                    var name = $"{style}-{key.Replace("-programm", "")}-{Trendo.Core.Programs.UserLevel.Id(level)}-{(band ? "vorher-knopfleiste" : "nachher-menueleiste")}";
                    var proot = twin.ActivePageRoot!;
                    var ws = proot.GetLogicalDescendants().OfType<Border>().First(b => b.Name == "prog-workspace");
                    var top = ws.TranslatePoint(new Point(0, 0), twin)?.Y ?? double.NaN;
                    var bandButtons = proot.GetLogicalDescendants().OfType<Control>().Where(c => c.Name is "prog-ribbon" or "prog-toolbar").SelectMany(c => c.GetLogicalDescendants().OfType<Button>()).Count(b => b.IsEffectivelyVisible && Avalonia.VisualTree.VisualExtensions.IsAttachedToVisualTree(b));
                    var menuItems = twin.ActiveMenuBar() is { Tag: IEnumerable<Trendo.Core.Programs.MenuTop> m } ? m.SelectMany(t => Trendo.Core.Programs.ProgramMenu.Flat(t.Items)).Count(c => !c.IsSeparator) : 0;
                    var befunde = twin.HeadAudit().Where(b => !b.Contains("Hinweis in der Kopfzeile fehlt")).ToList(); // der flüchtige Hinweis „Vorlage … geöffnet.“ ist nach 4 s weg – das ist gewollt
                    lines.Add($"{name}.png\t{top:0}\t{ws.Bounds.Height:0}\t{bandButtons}\t{menuItems}\t{(befunde.Count == 0 ? "keine" : string.Join(" | ", befunde))}");
                    twin.CaptureRenderedFrame()?.Save(Path.Combine(t22Dir, name + ".png"));
                    twin.ProgramClose(key, 0); TSettle();
                }
        twin.Close();
        try { Directory.Delete(ar, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Console.Error.WriteLine($"Prüfordner bleibt liegen ({ar}): {e.Message}"); }
    }
    File.WriteAllLines(Path.Combine(t22Dir, "messung.tsv"), lines);
    Console.WriteLine($"OK {lines.Count - 1} Bilder → {t22Dir}");
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_LOGO") is { Length: > 0 } logoDir) // Logo C „Gold-Orbit“: Emblem aus der Vorlage, PNGs und trendo.ico
{
    Directory.CreateDirectory(logoDir);
    var emblemFile = Path.Combine(logoDir, "trendo-emblem.png");
    // 1. Emblem aus der fotorealistischen Vorlage ausschneiden (TRENDO_LOGO_SRC, sonst die Vorlage im Repo)
    var src = Environment.GetEnvironmentVariable("TRENDO_LOGO_SRC") is { Length: > 0 } s0 ? s0 : Path.Combine(logoDir, "..", "..", "..", "..", "docs", "design", "logo-vorschlaege", "gold-orbit-vorlage.png");
    if (File.Exists(src))
    {
        using var source = new Avalonia.Media.Imaging.Bitmap(src);
        var cut = TrendoLogo.EmblemFrom(source); var cw = TrendoLogo.SourceCrop.Width; var chh = TrendoLogo.SourceCrop.Height;
        cut.Measure(new Avalonia.Size(cw, chh)); cut.Arrange(new Avalonia.Rect(0, 0, cw, chh));
        using var eb = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(cw, chh)); eb.Render(cut); eb.Save(emblemFile);
    }
    using var emblem = File.Exists(emblemFile) ? new Avalonia.Media.Imaging.Bitmap(emblemFile) : null;
    byte[] Png(int px)
    {
        var box = new Avalonia.Controls.Viewbox { Width = px, Height = px, Child = TrendoLogo.Build(emblem: emblem) };
        box.Measure(new Avalonia.Size(px, px)); box.Arrange(new Avalonia.Rect(0, 0, px, px));
        using var bmp = new Avalonia.Media.Imaging.RenderTargetBitmap(new PixelSize(px, px));
        bmp.Render(box);
        using var ms = new MemoryStream(); bmp.Save(ms); return ms.ToArray();
    }
    foreach (var px in new[] { 32, 256, 512 }) File.WriteAllBytes(Path.Combine(logoDir, $"trendo-{px}.png"), Png(px));
    int[] icoSizes = [16, 24, 32, 48, 64, 128, 256];
    var pngs = icoSizes.Select(Png).ToList();
    using (var ico = new BinaryWriter(File.Create(Path.Combine(logoDir, "trendo.ico"))))
    {
        ico.Write((ushort)0); ico.Write((ushort)1); ico.Write((ushort)icoSizes.Length);
        var offset = 6 + 16 * icoSizes.Length;
        for (var i = 0; i < icoSizes.Length; i++)
        {
            var s = icoSizes[i] >= 256 ? (byte)0 : (byte)icoSizes[i];
            ico.Write(s); ico.Write(s); ico.Write((byte)0); ico.Write((byte)0); ico.Write((ushort)1); ico.Write((ushort)32);
            ico.Write(pngs[i].Length); ico.Write(offset); offset += pngs[i].Length;
        }
        foreach (var p in pngs) ico.Write(p);
    }
    Console.WriteLine("Logo geschrieben: " + logoDir);
    return;
}
var root = Environment.GetEnvironmentVariable("TRENDO_RENDER_ROOT") ?? Path.Combine(Path.GetTempPath(), "trendo-render");
if (Directory.Exists(root)) Directory.Delete(root, true);
if (shot is "brief" or "fenster" or "seite")
{
    Directory.CreateDirectory(root);
    var prepared = UserSettings.Load(root);
    prepared.SetupDone = true;
    foreach (var hint in MainWindow.HelpTexts.Keys) if (!prepared.SeenHints.Contains(hint)) prepared.SeenHints.Add(hint);
    if (shot == "seite") prepared.ReduceMotion = true;
    if (Environment.GetEnvironmentVariable("TRENDO_READFONT") is { Length: > 0 } rf) prepared.ReadFont = rf; // Alle Studios, Runde 10
    if (shot == "brief")
    {
        prepared.Name = "Erika Muster"; prepared.SenderStreet = "Hauptstraße 1"; prepared.SenderCity = "10115 Berlin"; prepared.SenderContact = "erika@example.de";
        prepared.ProjectsFolder = Path.Combine(root, "projekte");
    }
    prepared.Save(root);
    if (Environment.GetEnvironmentVariable("TRENDO_PIN_HINT") is { Length: > 0 }) new PersonStore(root).Add("Kind", "emoji:🐻", child: true); // T-0713: Kinderprofil neben Profil ohne PIN
}
if (Environment.GetEnvironmentVariable("TRENDO_PHONE_DEMO") is { Length: > 0 }) { var pa = new Trendo.Core.PhoneAccess(root); pa.Redeem(pa.NewOffer().Secret, "Beispiel-Handy"); } // T-0767: ein gekoppeltes Handy zeigen
var core = new TrendoCore(root, new InMemorySecretStore(), new NoopL());
if (args.Length > 4) new UserSettings { Theme = args[4], SetupDone = true, Wallpaper = args.Length > 5 ? args[5] : "abendrot" }.Save(root);
if (Environment.GetEnvironmentVariable("TRENDO_STYLE") is { Length: > 0 } stilWahl) { var us0 = UserSettings.Load(root); us0.SetupDone = true; us0.Style = stilWahl; us0.Save(root); } // Bedienstil (trendo, windows, mac, linux) zeigen
if (Environment.GetEnvironmentVariable("TRENDO_SYMBOLE") is { Length: > 0 } symWahl) { var us1 = UserSettings.Load(root); us1.SetupDone = true; us1.Symbole = symWahl; us1.Save(root); } // T-0816c (D3): „schlicht“ oder „foto“
if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_DESK"), out var deskN) && deskN > 0) { var us2 = UserSettings.Load(root); us2.SetupDone = true; us2.DesktopIcons = [.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(deskN)]; us2.Save(root); } // T-0816c: Desktop-Kacheln zeigen
if (Environment.GetEnvironmentVariable("TRENDO_DEMO_CASE") is not null)
{
    var us = UserSettings.Load(root); us.SetupDone = true; us.ProjectsFolder = Path.Combine(root, "projekte"); us.Theme = args.Length > 4 ? args[4] : "dunkel"; us.Save(root);
}
if (Environment.GetEnvironmentVariable("TRENDO_TV_DEMO") is { Length: > 0 }) // TV & Live mit erfundenen Beispiel-Sendern rendern
{
    var lib = new Trendo.Core.Tv.TvLibrary(root);
    var src = lib.AddSource("Beispiel", "url", "https://tv.example/liste.m3u");
    var sb = new System.Text.StringBuilder("#EXTM3U\n");
    string[] groups = ["Nachrichten", "Unterhaltung", "Sport", "Kinder", "Doku"];
    for (var i = 1; i <= 24; i++) sb.Append($"#EXTINF:-1 tvg-id=\"k{i}\" tvg-chno=\"{i}\" group-title=\"{groups[i % 5]}\",Kanal {i} {groups[i % 5]}\nhttps://tv.example/{i}.m3u8\n");
    foreach (var (f, g) in new[] { ("Der lange Weg", "Abenteuer"), ("Sternenstaub", "Science-Fiction"), ("Kleine Freunde", "Familie"), ("Nordlicht", "Drama"), ("Die Brücke", "Thriller"), ("Sommerwind", "Komödie"), ("Tiefsee", "Doku"), ("Gipfelsturm", "Abenteuer") })
        sb.Append($"#EXTINF:-1 group-title=\"{g}\",{f}\nhttps://tv.example/movie/u/p/{f.Length}.mkv\n");
    foreach (var s in new[] { "Hafenkommissarin", "Bergdoktorin", "Zeitreisende" }) for (var st = 1; st <= 2; st++) for (var e = 1; e <= 4; e++)
        sb.Append($"#EXTINF:-1 group-title=\"Serien\",{s} S0{st} E0{e}\nhttps://tv.example/series/u/p/{s.Length}{st}{e}.mkv\n");
    lib.StorePlaylist(src.Id, sb.ToString());
    var now = DateTime.UtcNow; var progs = new List<Trendo.Core.Tv.TvProgramme>();
    string[] titles = ["Tagesbericht", "Quizabend", "Fußball live", "Abenteuer im Wald", "Wildes Afrika", "Wetter", "Talk um acht", "Spätnachrichten"];
    for (var i = 1; i <= 24; i++) { var t = now.Date.AddHours(now.Hour - 1).AddMinutes(-(i * 7 % 30)); for (var k = 0; k < 6; k++) { progs.Add(new($"k{i}", t, t.AddMinutes(45 + i % 4 * 15), titles[(i + k) % titles.Length], "Beispielsendung")); t = t.AddMinutes(45 + i % 4 * 15); } }
    lib.StoreEpg(src.Id, progs);
}
// Vorschaubilder und Katalog-Lauf schreiben nie in die echten Dokumente: Projektordner liegt im eigenen Temp-Ordner
{ var us = UserSettings.Load(root); if (string.IsNullOrEmpty(us.ProjectsFolder)) { us.ProjectsFolder = Path.Combine(root, "Projekte"); us.Save(root); } }
// T-0816: Leiste unter Last zeigen – Größe (TRENDO_UI_SCALE=1.3), angeheftete Studios (TRENDO_LEISTE_PINS=10), Web-Apps (TRENDO_LEISTE_WEBAPPS=5)
if (Environment.GetEnvironmentVariable("TRENDO_UI_SCALE") is { Length: > 0 } uiScale && double.TryParse(uiScale, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var uiScaleV))
{ var us = UserSettings.Load(root); us.UiScale = uiScaleV; us.Save(root); }
if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_LEISTE_PINS"), out var leistePins) && leistePins > 0)
{ var us = UserSettings.Load(root); us.PinnedStudios = [.. StudioCatalog.ById.Keys.Where(StudioCatalog.InOverview).Take(leistePins)]; us.Save(root); }
if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_LEISTE_WEBAPPS"), out var leisteApps) && leisteApps > 0)
    foreach (var app in WebApps.Catalog.Take(leisteApps)) WebApps.Install(root, app.Id, core.Audit, Principal.LocalOwner);
// T-0816b (D6): KI-Zeile des Studios eingeklappt zeigen (TRENDO_KI_EINGEKLAPPT=1 zusammen mit TRENDO_STUDIO)
if (Environment.GetEnvironmentVariable("TRENDO_KI_EINGEKLAPPT") is { Length: > 0 } && Environment.GetEnvironmentVariable("TRENDO_STUDIO") is { Length: > 0 } kiSid)
{ var us = UserSettings.Load(root); if (!us.KiZeileEingeklappt.Contains(kiSid)) us.KiZeileEingeklappt.Add(kiSid); us.Save(root); }
// Immer Testmodus: Katalog und Bilder landen im öffentlichen Repository – nie echte Ordner des Nutzers lesen (z. B. „Zuletzt benutzt“ aus Dokumente).
var win = new MainWindow(core, new AppOptions(root, null, 0, Page: args.Length > 3 ? args[3] : null, Query: Environment.GetEnvironmentVariable("TRENDO_QUERY"), Isolated: true), new DefaultToolProbe()) { Width = w, Height = h, WindowState = Avalonia.Controls.WindowState.Normal };
if (Environment.GetEnvironmentVariable("TRENDO_AUTOSAVE") is { Length: > 0 }) win.AutoSaveDocs = true; // T-0686: Speicherstand so zeigen, wie ihn Nutzer sehen (im Render-Lauf ist das automatische Speichern sonst aus)
if (Environment.GetEnvironmentVariable("TRENDO_GAME_LEVELS") is { Length: > 0 }) // Spiele bauen: Level-Reiter, Ebenen, Hintergrund und Figur-Animationen zeigen
{
    var gd = win.ProgramNew("spiele-programm", "retro-plattform"); win.GameSection = "Level";
    win.GameRenameLevel(gd, 0, "Wiese"); win.GameAddLevel(gd); win.GameRenameLevel(gd, 1, "Höhle"); win.GameLevelIndex = 0;
    gd.Edit("Hintergrund", x => x["decor"] = new System.Text.Json.Nodes.JsonArray("..w.......w.........w.....", "......m.........w.........", "..............t.......t...", ".....t....b.........b....."));
    win.GameLayer = Environment.GetEnvironmentVariable("TRENDO_GAME_LEVELS") == "hintergrund" ? "hintergrund" : "spiel";
    if (Environment.GetEnvironmentVariable("TRENDO_LEVEL") is { Length: > 0 } glv) win.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Of(glv));
    if (Environment.GetEnvironmentVariable("TRENDO_GAME_VIEW") == "oben") { win.GameSetView(gd, "oben"); gd.Set("level", new System.Text.Json.Nodes.JsonArray([.. Trendo.Core.Programs.GameDesign.DefaultTopDown.Select(r => (System.Text.Json.Nodes.JsonNode)r)]), "Level"); } // T-0690: Blick von oben
    if (Environment.GetEnvironmentVariable("TRENDO_GAME_LEVELS") is "produktion" or "test") { win.GameSection = Environment.GetEnvironmentVariable("TRENDO_GAME_LEVELS") == "test" ? "Test" : "Produktion"; gd.Edit("Notiz", x => Trendo.Core.Programs.GamePro.AddNote(x, 1, 18, 8, "Gegner kommt zu früh", true)); }
    win.Show("spiele-programm");
}
if (Environment.GetEnvironmentVariable("TRENDO_3D_DEMO") is { Length: > 0 } demo3d) // 3D-Modelle erstellen: Beispiel-Lampe mit Gruppe, Chrom und Glas, Anfasser, Arbeitsschritt
{ win.Show("3d"); win.Studio3DAddShape("cylinder"); win.Studio3DAddShape("sphere"); win.Studio3DAddShape("cube"); var ps = win.Studio3DParts; ps[0].Sx = 14; ps[0].Sy = 14; ps[0].Sz = 2; ps[0].X = 0; ps[0].Z = 1; ps[1].Sx = 18; ps[1].Sy = 18; ps[1].Sz = 14; ps[1].X = 0; ps[1].Z = 24; ps[2].Sx = 2; ps[2].Sy = 2; ps[2].Sz = 16; ps[2].X = 0; ps[2].Z = 10; ps[2].Name = "Stange"; ps[0].Name = "Fuß"; ps[1].Name = "Schirm";
  foreach (var i3 in new[] { 0, 1, 2 }) { win.Studio3DSelect(i3); win.Studio3DSetGroup("Lampe"); win.Studio3DSetMaterial(i3 == 1 ? "glas" : "chrom"); } win.Studio3DSelect(0); win.Studio3DStep = demo3d; if (demo3d == "rotate") { win.Studio3DGizmoMode = "rotate"; win.Studio3DStep = "modell"; } win.Show("3d"); }
if (Environment.GetEnvironmentVariable("TRENDO_XR_EYE") is { Length: > 0 }) { win.Show("xr"); win.XrFile = Trendo.Core.XrSample.Write(Path.Combine(root, "beispiel.glb")); win.XrEye = true; win.Show("xr"); } // Modell-Pruefer aus Augenhoehe
if (Environment.GetEnvironmentVariable("TRENDO_N8N_PRO") is { Length: > 0 }) { win.WfPro = true; win.Show("ablaeufe"); } // Abläufe Profi: n8n-Agenten-Arbeitsplatz
if (Environment.GetEnvironmentVariable("TRENDO_EXT_DEMO") is { Length: > 0 } extDemo) // T-0766: Funktions-Erweiterung (Rechte, Werkstatt, Knopf im Studio „Projekte“)
{
    var xs = new Trendo.Core.ExtensionStore(core.DataRoot); xs.Install(Trendo.Core.ExtensionModuleSample.Write(Path.Combine(root, "beispiel-quelle")));
    if (extDemo != "offen") xs.GrantRights(Trendo.Core.ExtensionModuleSample.Id);
    win.ExtWorkshopNew("Zentrierte Tabelle"); win.ExtWorkshopBuild();
    if (extDemo == "projekt") { var pid = core.Projects.CreateNamed("Kunden").Id; core.Projects.WriteFile(pid, "kunden.csv", "Name,Ort\nErika Muster,Köln\n"); win.ProjectSelected = pid; win.Show("projects"); }
    else win.Show("erweiterungen");
}
if (Environment.GetEnvironmentVariable("TRENDO_GAME_ENGINES") is { Length: > 0 }) { win.EngineProbeOverride = win.EngineDetect; var ed = win.ProgramNew("spiele-programm", Environment.GetEnvironmentVariable("TRENDO_GAME_ENGINES") == "openworld" ? "openworld" : "retro-plattform"); win.GameSection = "Bauen"; win.Show("spiele-programm"); } // Spiele: Engines (Unreal, Unity, Godot, Blender) im Bereich Bauen
if (Environment.GetEnvironmentVariable("TRENDO_3D_ENGINE") is { Length: > 0 }) { win.Show("3d"); } // 3D: Knöpfe „Für Engine“
if (Environment.GetEnvironmentVariable("TRENDO_SCAN_COVERAGE") is { Length: > 0 }) // S4: Abdeckung beim Einscannen (Würfel, Kameras schräg rundum mit Lücke)
{ var sd = Directory.CreateDirectory(Path.Combine(root, "scan-beispiel")).FullName;
  File.WriteAllText(Path.Combine(sd, "modell.obj"), "v -50 -50 0\nv 50 -50 0\nv 50 50 0\nv -50 50 0\nv -50 -50 100\nv 50 -50 100\nv 50 50 100\nv -50 50 100\nf 1 2 3\nf 1 3 4\nf 5 6 7\nf 5 7 8\nf 1 2 6\nf 1 6 5\nf 2 3 7\nf 2 7 6\nf 3 4 8\nf 3 8 7\nf 4 1 5\nf 4 5 8\n");
  File.WriteAllText(Path.Combine(sd, "kameras.json"), "[" + string.Join(",", Enumerable.Range(0, 12).Select(i => i * 30).Where(d => d is not (150 or 180)).Select(d => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{{\"name\":\"f{d}.jpg\",\"x\":{200 * Math.Cos(d * Math.PI / 180)},\"y\":{200 * Math.Sin(d * Math.PI / 180)},\"z\":200}}"))) + "]");
  win.Show("scan3d"); win.ScanSetModel(Path.Combine(sd, "modell.obj")); }
if (Environment.GetEnvironmentVariable("TRENDO_GAME_BOARD") is { Length: > 0 }) // S2: Spiele-Dashboard mit Vorschau und Aufgaben-Board
{ var gb = win.ProgramNew("spiele-programm", Trendo.Core.Programs.GameDesign.Templates.First(t => t.Scale == "aa").Id);
  gb.Edit("Aufgaben", x => { Trendo.Core.Programs.GameBoard.Add(x, "Boss-Arena bauen", "eigene"); Trendo.Core.Programs.GameBoard.Seed(x); Trendo.Core.Programs.GameBoard.Move(x, 0, 1); Trendo.Core.Programs.GameBoard.Move(x, 1, 2); });
  win.GameSection = "Übersicht"; win.Show("spiele-programm"); }
if (Environment.GetEnvironmentVariable("TRENDO_BIG_DEMO") is { Length: > 0 }) // T-0743: Großprojekt-Kette – erledigte Karte mit Ergebnis und Vorschau, übergebene Karte, Karte mit Studio
{ var (bp, bb) = BigBoards.Create(core.Projects, "Hofladen Flyer", "Flyer für den Wochenmarkt"); var bk = MainWindow.BigProgramFor("Bücher schreiben"); var pw = MainWindow.BigProgramFor("PDF-Werkstatt");
  BoardCard B(string t, string? k) => new() { Title = t, Detail = t, Program = k, Studio = k is null ? null : MainWindow.Programs[k].Studio };
  var b1 = B("Flyer-Text schreiben", bk); var b2 = B("Flyer als PDF mit Seitenzahlen", pw); var b3 = B("Aushang drucken", pw); bb.Cards.AddRange([b1, b2, b3]);
  var bf = Path.Combine(root, "flyer.txt"); File.WriteAllText(bf, "Hofladen am Feldrand\n\nFrische Eier, Kartoffeln und Honig.\nGeöffnet Freitag und Samstag.");
  BigBoardHandoff.HandOver(core.Projects, bp.Id, bb, b1, b1.Studio!, "Bücher schreiben"); BigBoardHandoff.Return(core.Projects, bp.Id, b1, b1.Studio!, bf, "Bücher schreiben"); BigBoardHandoff.HandOver(core.Projects, bp.Id, bb, b2, b2.Studio!, "PDF-Werkstatt");
  BigBoards.Save(core.Projects, bp.Id, bb); win.BigProject = bp.Id; win.BigCard = Environment.GetEnvironmentVariable("TRENDO_BIG_DEMO") == "offen" ? b3.Id : b1.Id; win.Show("produktion"); }
if (Environment.GetEnvironmentVariable("TRENDO_PROG_TPL") is { Length: > 0 } progTpl && progTpl.Split(':') is [var tplKey, var tplId]) { win.ProgramNew(tplKey, tplId); win.Show(tplKey); } // beliebiges Studio-Programm mit Vorlage zeigen (Schlüssel:Vorlage)
if (Environment.GetEnvironmentVariable("TRENDO_PF_DEMO") is { Length: > 0 }) // T-0820c: Produktfotos mit zwei echt verarbeiteten Fotos (Randfüllung, Amazon) – vorher/nachher sichtbar
{
    var pfDoc = win.ProgramNew(MainWindow.PhotoKey, "leer"); var pfDir = Path.Combine(root, "produktfotos"); Directory.CreateDirectory(pfDir);
    string PfFoto(string name, SkiaSharp.SKColor farbe, bool vase)
    {
        using var bmp = new SkiaSharp.SKBitmap(1200, 800);
        using (var cv = new SkiaSharp.SKCanvas(bmp))
        {
            using var bg = new SkiaSharp.SKPaint { Shader = SkiaSharp.SKShader.CreateLinearGradient(new(0, 0), new(0, 800), [new SkiaSharp.SKColor(236, 235, 230), new SkiaSharp.SKColor(222, 221, 216)], SkiaSharp.SKShaderTileMode.Clamp) };
            cv.DrawRect(0, 0, 1200, 800, bg);
            using var p = new SkiaSharp.SKPaint { Color = farbe, IsAntialias = true };
            if (vase) { cv.DrawOval(new SkiaSharp.SKRect(470, 330, 730, 640), p); cv.DrawRect(new SkiaSharp.SKRect(550, 200, 650, 360), p); }
            else
            {
                cv.DrawRoundRect(new SkiaSharp.SKRect(456, 240, 696, 600), 22, 22, p);
                using var h = new SkiaSharp.SKPaint { Color = farbe, IsAntialias = true, Style = SkiaSharp.SKPaintStyle.Stroke, StrokeWidth = 32 };
                cv.DrawOval(new SkiaSharp.SKRect(660, 320, 792, 496), h);
            }
        }
        var f = Path.Combine(pfDir, name);
        using var img = SkiaSharp.SKImage.FromBitmap(bmp); using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 92);
        File.WriteAllBytes(f, data.ToArray()); return f;
    }
    win.PhotoAdd(pfDoc, [PfFoto("Tasse Rot.jpg", new SkiaSharp.SKColor(176, 38, 46), false), PfFoto("Vase Blau.jpg", new SkiaSharp.SKColor(38, 78, 140), true)]);
    win.PhotoProcessAll(pfDoc);
    var pfBis = DateTime.UtcNow.AddSeconds(90);
    while (MainWindow.PhotoOf(pfDoc).Bilder.Any(b => b.Status == "offen") && DateTime.UtcNow < pfBis) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    for (var i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    win.Show(MainWindow.PhotoKey);
}
if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_BK_WOCHE"), out var bkWoche) && win.ProgramActive(MainWindow.BookingKey) is { } bkDoc) // T-0820c: Terminbuchung n Wochen weiter (freie Zeiten sichtbar)
{ win.BookingGo(bkDoc, bkWoche); win.Show(MainWindow.BookingKey); }
void T0821cWarten(Func<Task?> lauf) { var bis = DateTime.UtcNow.AddSeconds(60); while (lauf() is { IsCompleted: false } && DateTime.UtcNow < bis) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } for (var k = 0; k < 5; k++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
void T0821cDatei(string f, string inhalt, DateTime zeit) { Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllText(f, inhalt); File.SetLastWriteTimeUtc(f, zeit); }
if (Environment.GetEnvironmentVariable("TRENDO_FS_DEMO") is { Length: > 0 } fsDemo) // T-0821c: Dateien synchronisieren mit echten Ordnern im Render-Temp – Vergleich (und auf Wunsch der Plan)
{
    MainWindow.PapierkorbOverride = new Trendo.Core.Sys.Sichern.OrdnerPapierkorb(Path.Combine(root, "papierkorb"));
    var l = Path.Combine(root, "abgleich", "Arbeit"); var r = Path.Combine(root, "abgleich", "USB-Stick"); var alt = new DateTime(2026, 11, 20, 9, 0, 0, DateTimeKind.Utc); var neu = new DateTime(2026, 12, 5, 16, 30, 0, DateTimeKind.Utc);
    foreach (var n in new[] { "Angebote\\Angebot Müller.docx", "Angebote\\Angebot Schäfer.docx", "Rechnungen\\2026-11.pdf", "Notizen.txt", "Fotos\\Baustelle 1.jpg" }) { T0821cDatei(Path.Combine(l, n), "Inhalt " + n, alt); T0821cDatei(Path.Combine(r, n), "Inhalt " + n, alt); }
    T0821cDatei(Path.Combine(l, "Rechnungen\\2026-12.pdf"), "neue Rechnung", neu);
    T0821cDatei(Path.Combine(l, "Notizen.txt"), "Notizen – heute ergänzt", neu);
    T0821cDatei(Path.Combine(l, "Angebote\\Angebot Schäfer.docx"), "links geändert", neu); T0821cDatei(Path.Combine(r, "Angebote\\Angebot Schäfer.docx"), "rechts auch geändert", neu.AddHours(2));
    File.Delete(Path.Combine(l, "Fotos\\Baustelle 1.jpg"));
    T0821cDatei(Path.Combine(r, "Fotos\\Baustelle 2.jpg"), "nur rechts", neu);
    var fsDoc = win.ProgramNew(MainWindow.AbgleichKey, "leer");
    win.FsSetzeOrdner(fsDoc, true, l); win.FsSetzeOrdner(fsDoc, false, r);
    if (fsDemo == "verschoben") File.Move(Path.Combine(l, "Rechnungen", "2026-11.pdf"), Path.Combine(l, "Angebote", "Rechnung November.pdf")); // T-0825d: rechts nur verschieben
    if (fsDemo == "zweiseitig") win.FsFeld(fsDoc, "art", "Zweiseitig");
    if (fsDemo == "unlesbar") // T-0821k W2: „Angebote“ links simuliert „Zugriff verweigert“ – kein Löschvorschlag darunter, Hinweis sichtbar
        MainWindow.AbgleichLeserOverride = (wurzel, f, h, ct) =>
        {
            var e = Trendo.Core.Sys.Sichern.Abgleich.EinlesenMitFehlern(wurzel, f, h, ct);
            if (!string.Equals(wurzel, l, StringComparison.OrdinalIgnoreCase)) return e;
            foreach (var k in e.Dateien.Keys.Where(k => k.StartsWith("Angebote\\", StringComparison.OrdinalIgnoreCase)).ToList()) e.Dateien.Remove(k);
            e.Unlesbar.Add("Angebote"); h.Add($"Ordner nicht lesbar, übersprungen: {Path.Combine(wurzel, "Angebote")} (Zugriff verweigert)");
            return e;
        };
    win.FsVergleichen(fsDoc); T0821cWarten(() => win.FsLauf);
    if (fsDemo is "plan" or "verschoben") win.FsFragen(fsDoc);
    win.Show(MainWindow.AbgleichKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_DS_DEMO") is { Length: > 0 } dsDemo) // T-0821c: Sicherung mit echten Ordnern im Render-Temp – Stand anlegen, prüfen, öffnen, Plan
{
    MainWindow.PapierkorbOverride = new Trendo.Core.Sys.Sichern.OrdnerPapierkorb(Path.Combine(root, "papierkorb"));
    var q = Path.Combine(root, "sicherung", "Dokumente"); var z = Path.Combine(root, "sicherung", "USB-Platte"); var t0 = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
    foreach (var n in new[] { "Steuer\\Steuer 2025.pdf", "Steuer\\Belege Übersicht.xlsx", "Verträge\\Mietvertrag.pdf", "Verträge\\Handy.pdf", "Lebenslauf.docx", "Rezepte\\Käsespätzle.txt" }) T0821cDatei(Path.Combine(q, n), "Inhalt von " + n + new string('x', 4000), t0);
    Directory.CreateDirectory(z);
    var dsDoc = win.ProgramNew(MainWindow.SicherungKey, "leer");
    win.SbQuelleDazu(dsDoc, q); win.SbSetzeZiel(dsDoc, z);
    if (dsDemo == "passwort") // T-0821k W4: verschlüsselt, Wiederholung passt nicht → Meldung, kein Stand
    {
        win.SbFeld(dsDoc, "verschluesselt", "1"); win.SbPasswort("Pferd-Batterie-Heftklammer 9"); win.SbPasswortWiederholen("Pferd-Batterie-Heftklammer 8");
        win.Show(MainWindow.SicherungKey); for (var k = 0; k < 5; k++) Dispatcher.UIThread.RunJobs();
        static IEnumerable<Trendo.Core.Programs.MenuCmd> Flach(IEnumerable<Trendo.Core.Programs.MenuCmd> l) => l.SelectMany(c => c.Sub is { } s ? Flach(s).Prepend(c) : [c]);
        var leiste = win.ActivePageRoot?.GetLogicalDescendants().OfType<Avalonia.Controls.Menu>().FirstOrDefault(m => m.Tag is IEnumerable<Trendo.Core.Programs.MenuTop>);
        if (leiste?.Tag is IEnumerable<Trendo.Core.Programs.MenuTop> oben && oben.SelectMany(t => Flach(t.Items)).FirstOrDefault(c => c.Id == "prog-cmd-sb-jetzt") is { Run: { } jetzt }) jetzt(); // wie ein Klick im Menü
        else Console.Error.WriteLine("Render: Menüeintrag „Jetzt sichern“ nicht gefunden");
    }
    else if (dsDemo != "leer")
    {
        if (dsDemo == "geaendert") { win.SbFeld(dsDoc, "geaendert", "1"); win.SbSichern(dsDoc); T0821cWarten(() => win.SbLauf); T0821cDatei(Path.Combine(q, "Lebenslauf.docx"), "neu", t0.AddDays(2)); Thread.Sleep(1100); } // T-0825d: zweiter Stand schreibt nur Geändertes
        win.SbSichern(dsDoc); T0821cWarten(() => win.SbLauf);
        if (dsDemo is "pruefen" or "offen" or "plan") { var st = Trendo.Core.Sys.Sichern.Sicherung.Staende(MainWindow.SbAktiv(dsDoc)!); win.SbPruefen(dsDoc, st[0]); T0821cWarten(() => win.SbLauf);
            if (dsDemo is "offen" or "plan") { win.SbOeffnen(dsDoc, st[0]); T0821cWarten(() => win.SbLauf);
                if (dsDemo == "plan") { File.WriteAllText(Path.Combine(q, "Lebenslauf.docx"), "heute geändert"); File.Delete(Path.Combine(q, "Verträge\\Handy.pdf")); win.SbPlanen(dsDoc, true, null); T0821cWarten(() => win.SbLauf); } } }
    }
    win.Show(MainWindow.SicherungKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_GA_DEMO") is { Length: > 0 } gaDemo) { var gd = win.ProgramNew(MainWindow.GartenKey, "beispiel"); if (gaDemo == "folge") win.GaFolgejahr(gd); win.GaZeige(gd, gaDemo); win.Show(MainWindow.GartenKey); } // T-0823c: Ansicht plan, folge, aufgaben, mengen, pflanzen
if (Environment.GetEnvironmentVariable("TRENDO_RE_DEMO") is { Length: > 0 } reDemo) // T-0823c: Ansicht raum, einkauf, ablauf, quellen oder Arbeit wie a-fliesen; Preise sind Beispielzahlen
{
    var rd = win.ProgramNew(MainWindow.RenoKey, "beispiel"); var rb = MainWindow.ReBuch(rd); foreach (var x in rb.Raeume.SelectMany(r => r.Arbeiten).SelectMany(x => x.Packungen)) x.Preis = 20;
    if (reDemo.StartsWith("a-", StringComparison.Ordinal)) { rb.Aktiv = rb.Raeume.First(r => r.Arbeiten.Any(x => x.Id == reDemo)).Id; rb.AktiveArbeit = reDemo; } else rb.Ansicht = reDemo;
    foreach (var (k, v) in Trendo.Core.Haus.Renovieren.Json(rb)) rd.Data[k] = v?.DeepClone(); win.Show(MainWindow.RenoKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_SK_DEMO") is { Length: > 0 } skDemo) // T-0824c: Ansicht klaenge, ereignisse, musik, mischpult, probelauf, lizenzen; probelauf ist durchgerechnet
{
    var kd = win.ProgramNew(MainWindow.KlangKey, "beispiel"); win.SkZeige(kd, skDemo); win.Show(MainWindow.KlangKey);
    if (skDemo == "probelauf") { var lauf = win.SkRechnen(kd); while (!lauf.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
}
if (Environment.GetEnvironmentVariable("TRENDO_BG_DEMO") is { Length: > 0 } bgDemo) // T-0824c: Ansicht plan, karten, regeln, chancen, partie, simulation, druck, schachtel, teile
{
    var bd = win.ProgramNew(MainWindow.BrettKey, "beispiel"); if (bgDemo == "partie") { win.BgPartieStart(bd); for (var i = 0; i < 7; i++) win.BgZug(bd, "wurf"); for (var i = 0; i < 2; i++) { win.BgZug(bd, "setzen", MainWindow.BgBuch(bd).Plan.Felder.First(f => f.Nr == 9).Id); win.BgZug(bd, "weiter"); } }
    win.BgZeige(bd, bgDemo); win.Show(MainWindow.BrettKey); if (bgDemo == "simulation") { var lauf = win.BgSimulieren(bd); while (!lauf.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
}
if (Environment.GetEnvironmentVariable("TRENDO_KB_DEMO") is { Length: > 0 } kbDemo) // T-0825a: Ansicht des Studios Kommandozeilen-Programme; probe ist in Trendo durchgerechnet
{
    var kd = win.ProgramNew(MainWindow.KonsoleKey, Environment.GetEnvironmentVariable("TRENDO_PROGTPL") ?? "beispiel"); if (kbDemo == "probe") win.KbProbe(kd); win.KbZeige(kd, kbDemo); win.Show(MainWindow.KonsoleKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_IB_DEMO") is { Length: > 0 } ibDemo) // T-0825a: Ansicht des Studios Installer bauen mit dem Beispielprogramm; „bauen“ baut das Setup wirklich
{
    void Warte(Task t) { while (!t.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    var id = win.ProgramNew(MainWindow.InstallerKey, Environment.GetEnvironmentVariable("TRENDO_PROGTPL") ?? "beispiel"); win.Show(MainWindow.InstallerKey); Warte(win.IbBeispiel(id)); if (ibDemo is "pruefung" or "bauen") Warte(win.IbPruefen(id)); if (ibDemo == "bauen") Warte(win.IbBauen(id)); win.IbZeige(id, ibDemo); win.Show(MainWindow.InstallerKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_AD_DEMO") is { Length: > 0 } adDemo) // T-0825a: Ansicht des Studios Plugins & Add-ons bauen; „pruefung“ probiert die Befehle wirklich aus
{
    var ad = win.ProgramNew(MainWindow.AddonKey, Environment.GetEnvironmentVariable("TRENDO_PROGTPL") ?? "blender"); win.Show(MainWindow.AddonKey); if (adDemo == "pruefung") { var lauf = win.AdProbieren(ad); while (!lauf.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } } win.AdZeige(ad, adDemo); win.Show(MainWindow.AddonKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_PA_DEMO") is { Length: > 0 } paDemo) // T-0825a: Ansicht des Studios Desktop-Programme
{
    var pa = win.ProgramNew(MainWindow.DesktopappKey, Environment.GetEnvironmentVariable("TRENDO_PROGTPL") ?? "liste"); win.Show(MainWindow.DesktopappKey); var paBuch = MainWindow.PaBuchVon(pa); pa.Edit("Demo", x => { x["aktivTeil"] = paBuch.Fenster[0].Elemente.LastOrDefault()?.Id ?? ""; x["aktivFall"] = paBuch.Regeln.FirstOrDefault()?.Id ?? ""; }); if (paDemo == "pruefung") { var lauf = win.PaStarten(pa, true); while (!lauf.IsCompleted) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } } win.PaZeige(pa, paDemo); win.Show(MainWindow.DesktopappKey);
}
if (Environment.GetEnvironmentVariable("TRENDO_ENTWICKELN_DEMO") is { Length: > 0 } ewDemo) // T-0825c: <Programm>|<Ansicht> auf der Beispielvorlage, z. B. server-programm|liste
{
    var ew = ewDemo.Split('|'); win.ProgramNew(ew[0], "beispiel").Edit("Ansicht", x => x["ansicht"] = ew[1]); if (ewDemo == "chatbot-programm|gespraech" && win.ProgramActive(ew[0]) is { } cbDoc) { win.CbStart(cbDoc); win.CbSag(cbDoc, "1"); win.CbSag(cbDoc, "Wann habt ihr samstags offen?"); win.CbSag(cbDoc, "Verkauft ihr Boote?"); } win.Show(ew[0]);
}
if (Environment.GetEnvironmentVariable("TRENDO_KILIB_KIND") is { Length: > 0 } kiKind && Enum.TryParse<KiKind>(kiKind, out var kiK)) win.KiLibraryShow(kiK); // T-0790: KI-Bibliothek mit einer Art zeigen (z. B. BildErzeugen)
if (Environment.GetEnvironmentVariable("TRENDO_TV_TAB") is { Length: > 0 } tvTab) { win.TvTabForTests = tvTab; win.Show("tv"); }
if (Environment.GetEnvironmentVariable("TRENDO_TV_LEGAL") is { } tvLegal) { win.TvTabForTests = "mediathek"; win.Show("tv"); var lt = win.TvLegalSearchAsync(tvLegal, tvLegal.Length == 0 ? "Filme" : "Alle", null); var lw = DateTime.UtcNow; while (!lt.IsCompleted && DateTime.UtcNow - lw < TimeSpan.FromSeconds(40)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); } win.Show("tv"); } // Mediatheken mit echter Suche zeigen
win.Show();
if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_LEISTE_OPEN"), out var leisteOpen) && leisteOpen > 0) // T-0816: so viele Fenster öffnen (Leiste mit laufenden Programmen)
{
    foreach (var page in new[] { "brief", "spiele", "3d", "settings", "werkzeuge", "office", "downloads", "medien", "ki", "projects", "system", "apps" }.Take(leisteOpen))
    { win.Show(page); for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); } }
}
if (Environment.GetEnvironmentVariable("TRENDO_LEISTE_HOVER") is { Length: > 0 } leisteHover) { for (var i = 0; i < 5; i++) Dispatcher.UIThread.RunJobs(); win.DockHoverForTests(leisteHover); } // T-0816: Maus über einem Leisten-Eintrag
if (Environment.GetEnvironmentVariable("TRENDO_AUDIO_PRO") is { Length: > 0 } auMode) // Audio: Mehrspur-Projekt oder Spektral-Retusche mit erzeugten Tönen
{
    var ad = Path.Combine(root, "audio-beispiel"); Directory.CreateDirectory(ad);
    string Ton(string n, double sec, params (double Hz, float Amp, double From, double To)[] t)
    {
        var len = (int)(sec * 44100); var x = new float[len];
        for (var i = 0; i < len; i++) { var tt = i / 44100.0; foreach (var (hz, amp, from, to) in t) if (tt >= from && tt < to) x[i] += amp * (float)(Math.Sin(2 * Math.PI * hz * tt) * (0.6 + 0.4 * Math.Sin(2 * Math.PI * 3 * tt))); }
        var f = Path.Combine(ad, n); Trendo.Core.Media.AudioFile.WriteWav(new Trendo.Core.Media.AudioBuf(44100, [x, (float[])x.Clone()]), f); return f;
    }
    if (auMode == "multi")
    {
        win.ProgramNew("ton", "mehrspur"); var md = win.ProgramActive("ton")!;
        md.Edit("Beispiel", x => { Trendo.Core.Media.AudioMulti.AddTrack(x, Ton("Sprecherin.wav", 8, (220, 0.4f, 0, 8)), 0.5); var m = Trendo.Core.Media.AudioMulti.AddTrack(x, Ton("Musikbett.wav", 10, (440, 0.25f, 0, 10), (660, 0.15f, 0, 10)), 0);
            var g = Trendo.Core.Media.AudioMulti.AddTrack(x, Ton("Türklingel.wav", 1.5, (1200, 0.5f, 0, 1.5)), 4); Trendo.Core.Media.AudioMulti.SetTrack(x, m.Id, gainDb: -12, pan: -0.3); Trendo.Core.Media.AudioMulti.SetTrack(x, g.Id, pan: 0.6, solo: false); });
        win.AuSel = (3, 3);
    }
    else
    {
        win.ProgramNew("ton", "leer"); win.AuOpen(Ton("Interview.wav", 6, (200, 0.3f, 0, 6), (400, 0.15f, 0, 6), (3000, 0.25f, 2, 3.2)));
        win.AuSpectro = true; win.AuSel = (1.9, 3.3); win.AuFreq = (2400, 3800);
    }
    win.Show("ton");
}
if (Environment.GetEnvironmentVariable("TRENDO_LIVE_STUDIO") is { Length: > 0 }) // Live streamen wie OBS: Studio mit Szenen, Tonmischer, Probelauf, Sendeplan
{
    win.BcMode = "studio"; win.LiveSetPlan("00:00 Gleich geht's los – Begrüßung / 02:00 Kamera – Thema vorstellen / 10:00 Bildschirm – Demo");
}
if (Environment.GetEnvironmentVariable("TRENDO_R11") is { Length: > 0 } r11) // Alle Studios, Runde 11: Lesemodus mit Artikel (HTML-Datei) oder Anweisungs-Test mit der echten KI
{
    void R11Pump(Func<bool> done, int seconds) { var t0 = DateTime.UtcNow; while (!done() && DateTime.UtcNow - t0 < TimeSpan.FromSeconds(seconds)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); } Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }
    T Named<T>(string name) where T : Avalonia.Controls.Control => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(win).OfType<T>().First(c => c.Name == name);
    void Click(string name) => Named<Avalonia.Controls.Button>(name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
    if (r11 == "chat") // echter Lauf durch den Claude-Bereich der App, genau wie aus der Eingabezeile des Studios
    {
        var chatExe = Environment.GetEnvironmentVariable("TRENDO_BRIDGE_CLAUDE")!;
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new Trendo.Core.ClaudeCode.Status(true, true, "claude.ai", "real", chatExe));
        MainWindow.ClaudeRunOverride = (a, d, line, ct) =>
        {
            var chatPsi = new System.Diagnostics.ProcessStartInfo(chatExe) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8, WorkingDirectory = d };
            foreach (var x in a) chatPsi.ArgumentList.Add(x);
            File.WriteAllText(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\args.txt", string.Join("\n", a.Where(z => !z.Contains('\n') && !z.Contains("bruecke") || z.StartsWith("--"))));
            return MainWindow.ClaudeRunProcess(chatPsi, d, l => { lock (typeof(MainWindow)) File.AppendAllText(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\lauf.jsonl", l + "\n"); line(l); }, ct);
        };
        Directory.CreateDirectory(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR")!);
        win.ClaudeNoClicks = true;
        var check = win.ClaudeCheck(); R11Pump(() => check.IsCompleted, 20);
        var chatPage = Environment.GetEnvironmentVariable("TRENDO_BRIDGE_PAGE") ?? "spiele-programm";
        if (Environment.GetEnvironmentVariable("TRENDO_BRIDGE_BLENDER") is { Length: > 0 } realBlender)
            win.Render3DOverride = (spec, png) => Task.Run(() => { var (r, _) = Trendo.Core.Studio3DPro.Render(realBlender, spec, png); return r.Ok && File.Exists(png); });
        win.Show(chatPage); R11Pump(() => false, 1);
        Console.WriteLine("BEREIT " + win.ClaudeTakesStudioPrompts);
        var send = win.ClaudeFromStudioBar(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_STUDIO") ?? "CORE-06", Environment.GetEnvironmentVariable("TRENDO_BRIDGE_PROMPT")!); R11Pump(() => send.IsCompleted, 800);
        Console.WriteLine("CHAT_FERTIG " + send.IsCompleted + " " + (send.IsCompletedSuccessfully ? send.Result.ToString() : send.Exception?.ToString()));
        Console.WriteLine("OFFENE_FRAGEN plan=" + win.ClaudePlanPending() + " aenderung=" + win.ClaudeChangePending("spiele-programm"));
        if (win.ClaudeChatCurrent() is { } cc) File.WriteAllText(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\antwort.txt", string.Join("\n---\n", cc.Messages.Select(m => m.Role + ": " + m.Text)));
        if (MainWindow.Programs.ContainsKey(chatPage) && win.ProgramActive(chatPage) is { } chatDoc) File.WriteAllText(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\dokument.json", chatDoc.Data.ToJsonString());
        if (chatPage == "brief" && win.ClaudeChatCurrent() is { } briefChat && File.Exists(Path.Combine(briefChat.Folder, "Brief.json"))) File.Copy(Path.Combine(briefChat.Folder, "Brief.json"), Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\dokument.json", true);
        if (chatPage == "3d") File.WriteAllText(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR") + "\\dokument.json", win.Studio3DSceneJson);
        R11Pump(() => false, 1);
    }
    else
    if (r11 == "bruecke") // echter Lauf: Claude Code bedient das offene Trendo über die Werkzeuge
    {
        var runDir = Environment.GetEnvironmentVariable("TRENDO_BRIDGE_DIR")!; Directory.CreateDirectory(runDir);
        var page = Environment.GetEnvironmentVariable("TRENDO_BRIDGE_PAGE") ?? "spiele-programm";
        win.Show(page); R11Pump(() => false, 1);
        var hostTask = Trendo.Api.ClaudeBridgeHost.StartAsync(win.ClaudeBridgeForTest(runDir, page)); R11Pump(() => hostTask.IsCompleted, 20);
        if (Environment.GetEnvironmentVariable("TRENDO_BRIDGE_SHOT") is { Length: > 0 })
        {
            var bridgeShot = win.ClaudeBridgeForTest(runDir, page).Tools.First(t => t.Name == "bild_ansehen").Run([]);
            R11Pump(() => bridgeShot.IsCompleted, 20);
            Console.WriteLine(bridgeShot.IsFaulted ? "SHOT_FEHLER " + bridgeShot.Exception : $"SHOT {bridgeShot.Result.Error} {bridgeShot.Result.Text} {bridgeShot.Result.Png?.Length}");
        }
        var cfg = Path.Combine(runDir, "bruecke.json"); File.WriteAllText(cfg, hostTask.Result.ConfigJson());
        var level = Environment.GetEnvironmentVariable("TRENDO_BRIDGE_LEVEL") == "voll" ? Trendo.Core.ClaudeCode.Level.Voll : Trendo.Core.ClaudeCode.Level.Sicher;
        var cliArgs = Trendo.Core.ClaudeCode.Args(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_PROMPT")!, Trendo.Core.ClaudeCode.Phase.Chat, null, "Du arbeitest im Trendo-Programm." + Trendo.Core.TrendoMcp.HandsFreeRule, "sonnet", level);
        var psi = new System.Diagnostics.ProcessStartInfo(Environment.GetEnvironmentVariable("TRENDO_BRIDGE_CLAUDE")!) { WorkingDirectory = runDir, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true, UseShellExecute = false, CreateNoWindow = true };
        foreach (var x in cliArgs) psi.ArgumentList.Add(x);
        psi.ArgumentList.Add("--allowedTools"); psi.ArgumentList.Add(Trendo.Core.TrendoMcp.AllowedTools); psi.ArgumentList.Add("--mcp-config"); psi.ArgumentList.Add(cfg);
        using var proc = System.Diagnostics.Process.Start(psi)!; proc.StandardInput.Close();
        using var log = new StreamWriter(Path.Combine(runDir, "lauf.jsonl"));
        proc.OutputDataReceived += (_, e) => { if (e.Data is { } l) lock (log) log.WriteLine(l); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data is { } l) lock (log) log.WriteLine("STDERR " + l); };
        proc.BeginOutputReadLine(); proc.BeginErrorReadLine();
        R11Pump(() => proc.HasExited, 780);
        if (!proc.HasExited) proc.Kill(true);
        Console.WriteLine("CLAUDE_EXIT " + (proc.HasExited ? proc.ExitCode : -1));
        if (win.ProgramActive(page) is { } finalDoc) File.WriteAllText(Path.Combine(runDir, "dokument.json"), finalDoc.Data.ToJsonString());
        R11Pump(() => false, 1);
    }
    else
    if (r11 == "statik") { typeof(MainWindow).GetField("_frame3d", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(win, true); win.ProgramNew("technik", "rahmen"); win.Show("technik"); R11Pump(() => false, 1); }
    else
    if (r11 == "fraesen") { typeof(MainWindow).GetField("_cncStock", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(win, true); win.ProgramNew("cnc", "leer"); win.Show("cnc"); R11Pump(() => false, 1); }
    else
    if (r11 == "kleidung") { win.ProgramNew("mode-programm", "tshirt"); win.Show("mode-programm"); R11Pump(() => false, 1); }
    else if (r11 == "gedaechtnis")
    {
        win.KiMemory.SetEnabled(true);
        foreach (var fact in new[] { "Heißt Erika Muster", "Wohnt in Köln", "Arbeitet als Tischlerin", "Wunsch: immer kurz" }) win.KiMemory.Add(fact);
        win.Show("ki-fragen"); R11Pump(() => false, 1);
        Click("ask-mem-open"); R11Pump(() => false, 1);
    }
    else if (r11 == "prompt")
    {
        var alt = win.Prompts.Save(null, "Biene", "Test", "Erzähl mir etwas über die {{Thema}}.");
        win.Prompts.Save(alt.Id, "Biene", "Test", "Antworte ausschließlich mit einem gültigen JSON-Objekt der Form {\"text\":\"...\"} ohne Codeblock. Der Text: ein Satz über die {{Thema}}, höchstens zehn Wörter.");
        win.Show("ki-vorlagen"); R11Pump(() => false, 1);
        Click("prompt-" + alt.Id); R11Pump(() => false, 1);
        Named<Avalonia.Controls.TextBox>("pvar-Thema").Text = "Biene";
        Named<Avalonia.Controls.TextBox>("ptest-checks").Text = "enthält: Biene\nhöchstens 25 Wörter\nist JSON";
        Click("ptest-run"); R11Pump(() => win.LastPromptTest.Count > 0, 500); R11Pump(() => false, 1);
        foreach (var v in win.LastPromptTest) Console.WriteLine($"{v.Label}: {v.Passed}/{v.Runs.Count} beantwortet {v.Runs.Count(x => x.Answered)}");
    }
    else
    {
        var html = File.ReadAllText(r11);
        win.ReaderFetchOverride = u => Task.FromResult(("text/html", html, u));
        var rt = win.ReadUrlAsync("https://example.org/artikel"); R11Pump(() => rt.IsCompleted, 20);
        win.Show("recherche"); R11Pump(() => false, 1);
    }
}
if (Environment.GetEnvironmentVariable("TRENDO_TV_VIDEOS") is { } tvVid) // Video-Plattformen mit echter Suche (z. B. "peertube:musik")
{
    var parts = tvVid.Split(':', 2); win.TvTabForTests = "videos"; win.TvVideoSelect(parts[0].Length > 0 ? parts[0] : "peertube");
    var vt = win.TvVideoSearchAsync("", parts.Length > 1 ? parts[1] : "alle"); var vw = DateTime.UtcNow;
    while ((!vt.IsCompleted || win.TvVideoResults?.Any(v => v.Thumbnail is not null) == true && DateTime.UtcNow - vw < TimeSpan.FromSeconds(8)) && DateTime.UtcNow - vw < TimeSpan.FromSeconds(40)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); }
    win.Show("tv");
}
if (Environment.GetEnvironmentVariable("TRENDO_OS_OPEN") is { Length: > 0 } osOpen) // Bedienstil zeigen: Startmenü/Launchpad/Übersicht, Spotlight, Widgets, Dateimanager
{
    var fh = win.Files.Home; var dk = win.Files.KnownFolders();
    foreach (var (n, t) in new[] { ("Bericht Quartal.txt", "Umsatz"), ("Urlaubsfoto.png", ""), ("Rechnung 2026-11.pdf", "%PDF"), ("Präsentation.pptx", "") }) File.WriteAllText(Path.Combine(dk.First(k => k.Id == "dokumente").Path, n), t);
    Directory.CreateDirectory(Path.Combine(dk.First(k => k.Id == "dokumente").Path, "Projekte")); Directory.CreateDirectory(Path.Combine(dk.First(k => k.Id == "dokumente").Path, "Steuern"));
    switch (osOpen)
    {
        case "dateien": win.FilesGo(dk.First(k => k.Id == "dokumente").Path); break;
        case "pc": win.FilesGo(MainWindow.PcPlace); break;
        case "tabs": win.FilesGo(dk.First(k => k.Id == "dokumente").Path); win.FilesNewTab(dk.First(k => k.Id == "bilder").Path); win.FilesNewTab(Path.Combine(dk.First(k => k.Id == "dokumente").Path, "Projekte")); win.FilesSelectTab(0); break;
        case "widgets": win.ToggleOsWidgets(); break;
        case "uhr": win.Toast("Export fertig: Urlaubsvideo.mp4"); win.ToggleOsCal(); break;
        case "schnell": win.ToggleOsQuick(); break;
        default: win.OpenOsLauncher(osOpen); break;
    }
}
if (Environment.GetEnvironmentVariable("TRENDO_KATALOG") is { Length: > 0 } repoArg) // Masterprompt 131: Programmkatalog und Produktionspakete aus dem Repository erzeugen
{
    var repo = Path.GetFullPath(repoArg); var outDir = Path.Combine(repo, "docs", "programme");
    var trxDir = Environment.GetEnvironmentVariable("TRENDO_KATALOG_TRX");
    var trx = trxDir is { Length: > 0 } && Directory.Exists(trxDir) ? Directory.GetFiles(trxDir, "*.trx", SearchOption.AllDirectories) : [];
    var outcomes = trx.Length > 0 ? Trendo.Core.Programs.ProgramCatalog.ReadTrx(trx) : null;
    var req = File.ReadAllLines(Path.Combine(repo, "requirements.yaml")); var types = Trendo.Core.Programs.ProgramCatalog.CoreTypes(repo);
    // T-0687: Allgemeine Einrichtungs-Typen sagen nichts über das Fach. Ihre Quelldateien (z. B. die Liste aller Zusatzprogramme) brachten dem
    // 3D-Programm fremde Formate (.docx, .mp3, .pdf) und Abhängigkeiten (LibreOffice, OBS …) ein.
    foreach (var infra in new[] { "DependencyCatalog", "DependencyManager", "DependencyChecks", "StudioTools", "DesktopPlatform", "Vollpaket", "ExternalApps", "DataLocation", "ProgramGuide" }) types.Remove(infra);
    // T-0687: Tests je Test zuordnen statt je Datei. Abschnitt eines Tests = von seinem Namen bis zum nächsten; davor steht der Kopf der Klasse.
    // Vorher zählte nur wörtlich Show("seite"); Tests mit „const string K = "buch-programm"; w.Show(K)“ fielen durch (16 Programme mit „Tests: []“),
    // und eine Datei, die eine Seite irgendwo öffnet, gab alle ihre Tests an dieses Programm.
    var katalogTestName = new System.Text.RegularExpressions.Regex("DisplayName = \"((?:[^\"\\\\]|\\\\.)*)\"");
    var katalogTests = new List<(string Head, List<(string Name, string Body)> Tests)>();
    foreach (var tf in Directory.EnumerateFiles(Path.Combine(repo, "tests"), "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}")).OrderBy(f => f, StringComparer.Ordinal))
    {
        var tt = File.ReadAllText(tf); var tm = katalogTestName.Matches(tt); if (tm.Count == 0) continue;
        var tl = new List<(string Name, string Body)>();
        for (var i = 0; i < tm.Count; i++) tl.Add((System.Text.RegularExpressions.Regex.Unescape(tm[i].Groups[1].Value), tt[tm[i].Index..(i + 1 < tm.Count ? tm[i + 1].Index : tt.Length)]));
        katalogTests.Add((tt[..tm[0].Index], tl));
    }
    // Kennungen der Seiten als öffentliche Konstanten des Programms (z. B. ArtKey = "kuenstler-programm"); Tests benutzen sie als MainWindow.ArtKey.
    // Nur eindeutige Namen – kurze Namen wie „K“ gibt es in vielen Dateien mit verschiedenen Werten.
    var katalogAppKeys = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
    foreach (var af in Directory.EnumerateFiles(Path.Combine(repo, "src", "Trendo.App"), "*.cs", SearchOption.TopDirectoryOnly))
        foreach (System.Text.RegularExpressions.Match km in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(af), "\\b(\\w+Key) = \"([a-z0-9]+(?:-[a-z0-9]+)*)\"[;,]"))
            (katalogAppKeys.TryGetValue(km.Groups[1].Value, out var ks) ? ks : katalogAppKeys[km.Groups[1].Value] = []).Add(km.Groups[2].Value);
    List<string> KatalogTestsOf(Trendo.Core.Programs.ProgramEntry pe)
    {
        var pid = System.Text.RegularExpressions.Regex.Escape(pe.Id); var pst = System.Text.RegularExpressions.Regex.Escape(pe.Studio);
        var keyNames = katalogAppKeys.Where(k => k.Value.Count == 1 && k.Value.Contains(pe.Id)).Select(k => System.Text.RegularExpressions.Regex.Escape(k.Key)).ToList();
        var viaConst = keyNames.Count == 0 ? "" : $"|MainWindow\\.({string.Join("|", keyNames)})\\b";
        var opens = new System.Text.RegularExpressions.Regex($"Show\\(\"{pid}\"\\)|\\w+ = \"{pid}\"[;,]|StudioPages\\[\"{pst}\"\\]" + viaConst);
        var named = new System.Text.RegularExpressions.Regex($"(^|[^A-Z0-9-]){pst}([^0-9]|$)");
        var names = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var (head, tests) in katalogTests)
        {
            var whole = opens.IsMatch(head);
            foreach (var (name, body) in tests) if (whole || named.IsMatch(name) || opens.IsMatch(body)) names.Add(name);
        }
        return names.ToList();
    }
    var entries = new List<Trendo.Core.Programs.ProgramEntry>();
    // T-0828a: Katalog in der Stufe „Professionell“ prüfen – „Einfach“ (Standard neuer Nutzer) blendet Flächen wie die Bereiche von „Spiele bauen“ aus
    win.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Profi);
    var runtimeEntries = win.ProgramCatalogRuntime().ToList();
    // T-0771: veraltete Programmnamen in den Vorbild-Analysen sofort melden (0.9.110 fiel das erst im Volltest auf) – vor dem langen Durchlauf und am Ende noch einmal
    var staleNames = Trendo.Core.Programs.ProgramCatalog.StaleAnalysisNames(repo, runtimeEntries.Select(x => x.Name));
    if (staleNames.Count > 0) Console.Error.WriteLine(Trendo.Core.Programs.ProgramCatalog.StaleAnalysisMessage(staleNames));
    foreach (var e in runtimeEntries)
    {
        var (ui, tools) = win.ProgramCatalogInspect(e.Id);
        double? warm = null; // A1: Öffnungszeit warm messen (zweites Öffnen, wie im Seiten-Prüflauf)
        // Gemessen 04.11.2026 (dotnet-trace): im Prüflauf zeichnet Skia das ganze Bild auf dem Prozessor – das war mehr als die Hälfte der Zeit und im echten Betrieb
        // Sache der Grafikkarte. Darum zählt hier: Seite bauen + anordnen (Median aus 5), ohne das Zeichnen.
        try
        {
            win.Show(e.Id); Dispatcher.UIThread.RunJobs(); win.UpdateLayout();
            var ts = new List<double>();
            for (var r = 0; r < 5; r++) { var sw = System.Diagnostics.Stopwatch.StartNew(); win.Show(e.Id); win.UpdateLayout(); ts.Add(sw.Elapsed.TotalMilliseconds); Dispatcher.UIThread.RunJobs(); }
            ts.Sort(); warm = Math.Round(ts[2]);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or ArgumentException) { }
        foreach (var old in win.Windows.Stack.Reverse().Skip(3).ToList()) win.CloseWindow(old.Id);
        var full = Trendo.Core.Programs.ProgramCatalog.Enrich(e with { WarmMs = warm, Type = ui, Tools = e.Tools.Count > 0 ? e.Tools : tools, Ui = ui.Concat(e.Shell ? ["Menüband", "Eigenschaften", "Statusleiste", "Dokument-Reiter"] : []).ToList() }, repo, req, types);
        // T-0687: Tests je Test; Programme der Programm-Hülle, die sich eine Quelldatei mit anderen teilen, nennen nur ihre eigenen Exportformate
        // (die Formate der ganzen Datei gehören nicht einem Programm); entfernte Studios gelten nicht mehr als geprüft.
        var sharedFile = e.Shell && full.SourceFiles.Sum(sf => System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(repo, sf)), @"new ProgramSpec\(").Count) > 1;
        var katalogTestsOfFull = KatalogTestsOf(full);
        // T-0777: Teststand aus Belegen – Register nur mit gültigem Rohbeleg, dazu die Ergebnisse des eingelesenen TRX-Laufs für genau diese Tests
        full = full with { Status = Trendo.Core.Programs.ProgramCatalog.Status(req, full.Studio, repo, katalogTestsOfFull, outcomes) };
        full = full with
        {
            Tests = katalogTestsOfFull,
            Formats = sharedFile ? e.Formats.Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList() : full.Formats,
            Status = Trendo.App.StudioCatalog.Removed.Contains(full.Studio) ? "Studio entfernt, nicht mehr angeboten – kein gültiger Prüfstand (Register: " + full.Status + ")" : full.Status,
        };
        entries.Add(full);
        var dir = Path.Combine(outDir, full.Id); Directory.CreateDirectory(dir);
        foreach (var (name, text) in Trendo.Core.Programs.ProgramCatalog.Docs(full, outcomes, trx.Length > 0 ? string.Join(", ", trx.Select(Path.GetFileName)) : null)) // nur Dateinamen: keine Pfade mit Benutzer- oder Rechnernamen
            File.WriteAllText(Path.Combine(dir, name), text.Replace("\r\n", "\n"));
    }
    foreach (var stale in Directory.GetDirectories(outDir).Where(d => !entries.Any(x => x.Id == Path.GetFileName(d)))) Directory.Delete(stale, true);
    File.WriteAllText(Path.Combine(outDir, "katalog.json"), Trendo.Core.Programs.ProgramCatalog.ToJson(entries));
    File.WriteAllText(Path.Combine(outDir, "KATALOG.md"), Trendo.Core.Programs.ProgramCatalog.Markdown(entries));
    Console.WriteLine($"Programmkatalog: {entries.Count} Programme → {outDir}" + (outcomes is null ? "" : $" ({outcomes.Count} Testergebnisse)"));
    if (staleNames.Count > 0) { Console.Error.WriteLine(Trendo.Core.Programs.ProgramCatalog.StaleAnalysisMessage(staleNames)); Environment.ExitCode = 3; }
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_PDF") is { Length: > 0 } pdf) { var copy = Path.Combine(root, Path.GetFileName(pdf)); File.Copy(pdf, copy, true); win.OpenPdf(copy); if (Environment.GetEnvironmentVariable("TRENDO_PDF_ORDNEN") is { Length: > 0 }) { win.PdfOrgStart(); if (win.PdfPages > 1) { win.PdfOrgSelect(1); win.PdfOrgMove([1], 0); } } win.Show("pdf"); for (var i = 0; i < 40; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(25); } win.Show("pdf"); for (var i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(25); } } // T-0223/T-0303: Trendo PDF rendern (optional Seiten ordnen)
if (Environment.GetEnvironmentVariable("TRENDO_SHEET") is { Length: > 0 } mappe) { win.SheetNew(mappe); if (Enum.TryParse<Trendo.Core.Office.ChartKind>(Environment.GetEnvironmentVariable("TRENDO_SHEET_CHART"), out var chartKind)) { win.SheetSelect("A1:C7"); win.SheetInsertChart(chartKind); } if (Environment.GetEnvironmentVariable("TRENDO_SHEET_EXTRAS") == "1") { win.SheetSelect("C2:C7"); win.SheetAddCond(Trendo.Core.Office.CondKind.Datenbalken); win.SheetSelect("C9:C11"); win.SheetAddCond(Trendo.Core.Office.CondKind.Farbskala); win.SheetSelect("B2:B7"); win.SheetAddCond(Trendo.Core.Office.CondKind.Regel, Trendo.Core.Office.CondOp.Enthaelt, text: "Einnahme"); win.SheetSetValidation("Einnahme; Ausgabe"); win.SheetSelect("A2"); win.SheetSetNote("Netto, ohne Weihnachtsgeld"); } win.SheetSelect("C2:C7"); if (Environment.GetEnvironmentVariable("TRENDO_SHEET_PDF") is { Length: > 0 } sheetPdf) win.SheetExportPdf(sheetPdf); win.Show("tabelle"); } // T-0228: Trendo Tabelle mit Vorlage rendern
if (Environment.GetEnvironmentVariable("TRENDO_DECK") is { Length: > 0 } deck) { win.DeckNew(deck); if (Environment.GetEnvironmentVariable("TRENDO_DECK_SLIDE") is { } ds && int.TryParse(ds, out var dsi)) win.DeckGo(dsi); if (Environment.GetEnvironmentVariable("TRENDO_DECK_PNG") is { Length: > 0 } pngDir) win.DeckExportImages(pngDir); win.Show("praesentation"); } // T-0229: Trendo Präsentation mit Vorlage rendern
if (Environment.GetEnvironmentVariable("TRENDO_TEXT") is { Length: > 0 } vorlage) { win.TextNew(vorlage); if (Environment.GetEnvironmentVariable("TRENDO_TEXT_RIBBON") is { Length: > 0 } rib) { win.TextRibbon = rib; win.TextSetPage(pg => { pg.Watermark = "ENTWURF"; pg.Header = "Erika Muster"; pg.PageNumbers = true; pg.Design = "klassisch"; }); win.TextSelect(1, 0, 5); win.TextAddMark(Trendo.Core.Office.MarkKind.Comment, "Bitte prüfen"); win.TextSelect(1, 6, 0); win.TextAddMark(Trendo.Core.Office.MarkKind.Footnote, "Quelle"); win.TextInsertToc(); }
    if (Environment.GetEnvironmentVariable("TRENDO_TEXT_LISTE") is { Length: > 0 }) // F3: mehrstufige Liste (erfundene Einkaufsliste)
    {
        Trendo.Core.Office.Para L(string t, Trendo.Core.Office.ListKind k, int lvl = 0) => new(t) { List = k, ListLevel = lvl };
        var (nb, bu) = (Trendo.Core.Office.ListKind.Number, Trendo.Core.Office.ListKind.Bullet);
        win.TextDocument.Blocks.Clear();
        win.TextDocument.Blocks.AddRange([new Trendo.Core.Office.Para("Einkauf fürs Wochenende", Trendo.Core.Office.ParaStyle.Heading1),
            L("Obst", nb), L("Äpfel", bu, 1), L("Birnen", bu, 1), L("die roten", bu, 2), L("Gemüse", nb), L("Möhren", nb, 1), L("Lauch", nb, 1), L("dünn", nb, 2), L("dick", nb, 2), L("Brot vom Bäcker", nb),
            new Trendo.Core.Office.Para("Mit Tab rückt ein Punkt eine Ebene tiefer, mit Umschalt+Tab wieder höher.")]);
        win.TextSelect(7, 2, 0);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_TEXT_LOOK") is { Length: > 0 }) // Pilot 0.9.47: Schrift, Farbe, Hervorhebung, Zeilenabstand sichtbar
    {
        var paras = win.TextDocument.Blocks.Select((b, i) => (b, i)).Where(x => x.b is Trendo.Core.Office.Para { Text.Length: > 12 }).Select(x => x.i).Take(3).ToList();
        if (paras.Count > 0) { win.TextSelect(paras[0], 0, 6); win.TextSetInk(Trendo.Core.Office.MarkKind.Color, "#B8860B"); win.TextSelect(paras[0], 0, 6); win.TextSetInk(Trendo.Core.Office.MarkKind.Font, "Georgia"); }
        if (paras.Count > 1) { win.TextSelect(paras[1], 0, 8); win.TextSetInk(Trendo.Core.Office.MarkKind.Highlight, "#FFF59D"); win.TextSetParagraph(lineSpacing: 1.5, firstLineCm: 1.25); }
        if (paras.Count > 2) { win.TextSelect(paras[2], 0, 10); win.TextSetInk(Trendo.Core.Office.MarkKind.Color, "#C00000"); }
    }
    win.TextSelect(1, 0, 0); win.Show("text"); } // T-0223: Trendo Text mit Vorlage rendern
if (shot == "claude") // Claude im Studio-Fenster (Testmodus: claude.ai wird nicht geladen)
{
    win.Show("baukasten"); win.ClaudeDockToggle("X-03", null);
}
else if (shot == "claude-chat") // 0.9.37: Claude-Chat mit schöner Antwort, Gedächtnis und Gutachten (Claude nachgebildet, nichts wird gestartet)
{
    static string Jc(object o) => System.Text.Json.JsonSerializer.Serialize(o);
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    MainWindow.ClaudeRunOverride = (_, dir, line, _) =>
    {
        File.WriteAllText(Path.Combine(dir, "index.html"), "<!doctype html><html lang=\"de\"><head><meta name=\"viewport\" content=\"width=device-width\"><title>Bäckerei</title></head><body><h1>Bäckerei Muster</h1></body></html>");
        line(Jc(new { type = "assistant", message = new { content = new object[] { new { type = "tool_use", name = "Write", input = new { file_path = Path.Combine(dir, "index.html"), content = "…" } } } } }));
        line(Jc(new { type = "user", message = new { content = new object[] { new { type = "tool_result", content = "ok", is_error = false } } } }));
        line(Jc(new { type = "assistant", message = new { content = new object[] { new { type = "text", text = "## Deine Startseite steht\n\nIch habe eine **klare Startseite** gebaut – mit Kopfbereich, Angebot und Öffnungszeiten.\n\n| Bereich | Inhalt |\n|---|---|\n| Kopf | Logo und Menü |\n| Angebot | 6 Karten mit Bildern |\n| Kontakt | Karte und Zeiten |\n\n```css\n/* Leitfarben */\n:root { --gold: #e8c26a; --blau: #5b8fe0; }\nh1 { font-size: 2.4rem; }\n```\n\n> Tipp: Bilder kannst du einfach in den Chat ziehen.\n\nMerken: Farben sind Dunkelblau und Gold" } } } }));
        line(Jc(new { type = "result", subtype = "success", is_error = false, result = "ok", session_id = "s1", num_turns = 1, usage = new { input_tokens = 2100, output_tokens = 640 } }));
        return Task.FromResult(0);
    };
    MainWindow.ReviewOverride = _ => Task.FromResult("Note: 8/10\nStärken:\n- Klarer Aufbau, gut lesbar\nSchwächen:\n- Öffnungszeiten auf dem Handy zu klein\nVerbesserungen:\n- Schrift der Zeiten auf 1,1 rem");
    void PumpChat(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    PumpChat(win.ClaudeCheck(true));
    var chatStudio = Environment.GetEnvironmentVariable("TRENDO_CLAUDE_STUDIO") is { Length: > 0 } cst ? cst : "CORE-07"; // Studio wählbar (z. B. CORE-06: Claude arbeitet im Programm „Spiele bauen“)
    win.Show(win.PageForStudio(chatStudio) ?? "dev"); win.ClaudeDockToggle(chatStudio, null); Dispatcher.UIThread.RunJobs();
    PumpChat(win.ClaudeChatSend("Baue eine Startseite für meine Bäckerei"));
    PumpChat(win.ClaudeReviewRun());
    for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    if (Environment.GetEnvironmentVariable("TRENDO_CLAUDE_GROSS") == "1")
        foreach (var b in win.GetLogicalDescendants().OfType<Button>().Where(b => b.Name is "claude-dock-max" or "claude-preview-close").ToList()) b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    if (Environment.GetEnvironmentVariable("TRENDO_CLAUDE_PANEL") is { Length: > 0 } panel)
        foreach (var b in win.GetLogicalDescendants().OfType<Button>().Where(b => b.Name == panel).ToList()) b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
}
else if (shot == "claude-programm") // 0.9.38: Claude hat ein Studio-Dokument geändert – Leiste zum Vergleichen, Behalten, Verwerfen (Claude nachgebildet)
{
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    MainWindow.ClaudeRunOverride = (_, dir, line, _) =>
    {
        if (Environment.GetEnvironmentVariable("TRENDO_CLAUDE_PLAN") == "1") // Claude bedient das Programm: Plan wartet auf „Ausführen“
        {
            line(System.Text.Json.JsonSerializer.Serialize(new { type = "result", subtype = "success", is_error = false, result = "Ich lege ein zweites Geschoss an und exportiere den Plan.\n[[trendo:klick | prog-new]]\n[[trendo:klick | prog-save]]\n[[trendo:klick | prog-close]]", session_id = "s1", num_turns = 1 }));
            return Task.FromResult(0);
        }
        var tdoc = Directory.GetFiles(dir, "*.tdoc").Single();
        var o = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(tdoc))!.AsObject();
        o["data"]!.AsObject()["claude"] = "hell";
        File.WriteAllText(tdoc, o.ToJsonString());
        line(System.Text.Json.JsonSerializer.Serialize(new { type = "result", subtype = "success", is_error = false, result = "Erledigt.\nVorschläge: Fenster größer | Boden in Eiche", session_id = "s1", num_turns = 1 }));
        return Task.FromResult(0);
    };
    void PumpProg(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    PumpProg(win.ClaudeCheck(true));
    var progPage = MainWindow.Programs.Keys.First(k => MainWindow.Programs[k].Studio == "SPEC-01");
    win.Show(progPage); win.ProgramNew(progPage);
    win.ClaudeDockToggle("SPEC-01", null); Dispatcher.UIThread.RunJobs();
    if (win.Windows.Active?.Id is { } pwid && win.ClaudeDockIsMax(pwid)) foreach (var mb in win.GetLogicalDescendants().OfType<Button>().Where(b => b.Name == "claude-dock-max").ToList()) mb.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    win.Show(progPage);
    PumpProg(win.ClaudeChatSend("Mach das Wohnzimmer hell"));
    win.Show(progPage);
    for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
}
else if (shot == "zustimmung") // T-0813: Claude will eine Notizbuchseite löschen – Zustimmungskarte nennt Seite und Abschnitt (echte Brücke, Karte bleibt offen)
{
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    void PumpZ(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    void Ruhe(int n) { for (var i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    PumpZ(win.ClaudeCheck(true));
    T Z<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    win.Show("notizbuch"); Ruhe(5);
    Z<TextBox>("nb-new-sec").Text = "Haushalt"; Z<Button>("nb-add-sec").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Ruhe(5);
    Z<TextBox>("nb-new-page").Text = "Einkauf"; Z<Button>("nb-add-page").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Ruhe(5);
    Z<TextBox>("nb-text").Text = "Milch, Brot, Äpfel"; Ruhe(50);
    win.Show("notizbuch"); win.ClaudeDockToggle(win.ClaudeStudioOf("notizbuch")); Ruhe(5);
    if (win.Windows.Active?.Id is { } zwid && win.ClaudeDockIsMax(zwid)) Z<Button>("claude-dock-max").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    win.Show("notizbuch"); Ruhe(5);
    var zdir = Path.Combine(root, "zustimmung-bruecke"); Directory.CreateDirectory(zdir);
    var bridge = win.ClaudeBridgeForTest(zdir, "notizbuch", withDock: true);
    _ = bridge.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = "klicken", ["arguments"] = new System.Text.Json.Nodes.JsonObject { ["ziel"] = "nb-del" } } });
    for (var i = 0; i < 500 && !win.GetLogicalDescendants().OfType<Control>().Any(c => c.Name == "claude-consent"); i++) Ruhe(1);
    Ruhe(20);
}
else if (shot == "zustimmung-tv") // T-0814: Claude will eine TV-Quelle entfernen – Karte nennt Quelle und Senderzahl (echte Brücke, Karte bleibt offen)
{
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    void PumpT(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    void RuheT(int n) { for (var i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    PumpT(win.ClaudeCheck(true));
    T Zt<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    var tsrc = win.Tv.AddSource("Meine Sender", "m3u", "https://example.invalid/liste.m3u");
    File.WriteAllLines(Path.Combine(root, "tv", tsrc.Id + ".m3u"), ["#EXTM3U", "#EXTINF:-1,Kanal Eins", "https://example.invalid/1", "#EXTINF:-1,Kanal Zwei", "https://example.invalid/2"]);
    win.Show("tv"); RuheT(5); Zt<Button>("tv-tab-quellen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); RuheT(5);
    win.Show("tv"); win.ClaudeDockToggle(win.ClaudeStudioOf("tv")); RuheT(5);
    if (win.Windows.Active?.Id is { } twid && win.ClaudeDockIsMax(twid)) Zt<Button>("claude-dock-max").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    win.Show("tv"); RuheT(5);
    var tdir = Path.Combine(root, "zustimmung-bruecke"); Directory.CreateDirectory(tdir);
    var tbridge = win.ClaudeBridgeForTest(tdir, "tv", withDock: true);
    System.Text.Json.Nodes.JsonObject Klick(string ziel) => new() { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = "klicken", ["arguments"] = new System.Text.Json.Nodes.JsonObject { ["ziel"] = ziel } } };
    PumpT(tbridge.HandleAsync(Klick("tv-src-remove-" + tsrc.Id))); RuheT(5); // erster Klick macht nur scharf – keine Karte
    _ = tbridge.HandleAsync(Klick("tv-src-remove-" + tsrc.Id));
    for (var i = 0; i < 500 && !win.GetLogicalDescendants().OfType<Control>().Any(c => c.Name == "claude-consent"); i++) RuheT(1);
    RuheT(20);
}
else if (shot == "zustimmung-dateien") // T-0815: Claude will in „Dateien“ das Verschieben zweier Rechnungen zurücknehmen – Karte nennt Schritt und Dateien (echte Brücke, Karte bleibt offen; mit TRENDO_STYLE=windows)
{
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    void PumpD(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    void RuheD(int n) { for (var i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    PumpD(win.ClaudeCheck(true));
    var dhome = win.Files.Home; var ddocs = win.Files.KnownFolders().First(k => k.Id == "dokumente").Path;
    var dsrc = Path.Combine(dhome, "Rechnungen"); Directory.CreateDirectory(dsrc);
    File.WriteAllText(Path.Combine(dsrc, "Rechnung-Mai.txt"), "12,50"); File.WriteAllText(Path.Combine(dsrc, "Rechnung-Juni.txt"), "8,20");
    win.Show("dateien"); RuheD(5);
    win.FilesGo(dsrc); RuheD(5); win.FilesSelectAll(); win.FilesCopy(true); win.FilesGo(ddocs); RuheD(5); win.FilesPaste(); RuheD(10); // die Person verschiebt beide Rechnungen
    win.Show("dateien"); win.ClaudeDockToggle(win.ClaudeStudioOf("dateien")); RuheD(5);
    if (win.Windows.Active?.Id is { } dwid && win.ClaudeDockIsMax(dwid)) win.GetLogicalDescendants().OfType<Button>().First(c => c.Name == "claude-dock-max").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    win.Show("dateien"); RuheD(5);
    var ddir = Path.Combine(root, "zustimmung-bruecke"); Directory.CreateDirectory(ddir);
    var dbridge = win.ClaudeBridgeForTest(ddir, "dateien", withDock: true);
    _ = dbridge.HandleAsync(new System.Text.Json.Nodes.JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new System.Text.Json.Nodes.JsonObject { ["name"] = "klicken", ["arguments"] = new System.Text.Json.Nodes.JsonObject { ["ziel"] = "fb-undo" } } });
    for (var i = 0; i < 500 && !win.GetLogicalDescendants().OfType<Control>().Any(c => c.Name == "claude-consent"); i++) RuheD(1);
    RuheD(20);
}
else if (shot == "notizbuch-seite") // T-0814 (Rest a): Notizbuchseite mit langem Titel – Titelfeld und Knöpfe „Umbenennen“, „Der KI als Wissen geben“, „Löschen“
{
    void RuheN(int n) { for (var i = 0; i < n; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
    T Zn<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    win.Show("notizbuch"); RuheN(5);
    Zn<TextBox>("nb-new-sec").Text = "Haushalt"; Zn<Button>("nb-add-sec").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); RuheN(5);
    Zn<TextBox>("nb-new-page").Text = "Einkaufsliste für das Wochenende mit Grillabend"; Zn<Button>("nb-add-page").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); RuheN(5);
    Zn<TextBox>("nb-text").Text = "Milch, Brot, Äpfel #einkauf"; RuheN(50);
    // mit offenem Claude-Bereich (dort trat die Überdeckung auf)
    MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", "claude"));
    var nbCheck = win.ClaudeCheck(true); while (!nbCheck.IsCompleted) RuheN(1);
    win.Show("notizbuch"); win.ClaudeDockToggle(win.ClaudeStudioOf("notizbuch")); RuheN(5);
    if (win.Windows.Active?.Id is { } nwid && win.ClaudeDockIsMax(nwid)) Zn<Button>("claude-dock-max").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    win.Show("notizbuch"); RuheN(20);
}
else if (shot?.StartsWith("neuerungen", StringComparison.Ordinal) == true) // Vollbild „Das ist neu“ nach einem Update (Folie als Zahl dahinter, sonst Begrüßung)
{
    win.NewsManualClock = true; win.ShowNews("0.9.28", File.ReadAllText(Path.Combine("installer", "neuerungen", "0.9.28.md")));
    if (int.TryParse(shot["neuerungen".Length..], out var folie)) win.NewsGo(folie);
}
else if (shot == "einrichtung") win.ShowSetupOverlay("Trendo OS richtet deine Programme ein", 12, 20, "Krita 5.2.9 wird eingerichtet …"); // Vollbild-Einrichtung
else if (shot == "startmenu")
{
    foreach (var id in new[] { "STUDIO-LETTER-01", "CORE-05", "CORE-08", "CORE-06", "CORE-02" }) win.PinStudio(id);
    win.Show("start"); win.OpenStartMenu();
}
else if (shot == "fenster")
{
    win.Show("brief"); var brief = win.Windows.Active!.Id;
    win.Show("spiele"); var spiele = win.Windows.Active!.Id;
    win.Show("3d"); var d3 = win.Windows.Active!.Id;
    for (var i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    win.UpdateLayout();
    var aw = win.Windows.AreaW; var ah = win.Windows.AreaH;
    if (aw > 400 && ah > 300)
    {
        void Place(string id, double x, double y, double ww, double hh)
        {
            var dw = win.Windows.Get(id); if (dw is null) return;
            dw.Maximized = false; dw.Moved = true; dw.X = x; dw.Y = y; dw.W = ww; dw.H = hh; win.Windows.Clamp(dw);
        }
        var ww = Math.Max(360, aw * 0.72); var hh = Math.Max(240, ah * 0.72);
        Place(brief, 12, 8, ww, hh);
        Place(spiele, aw * 0.16, ah * 0.12, ww, hh);
        Place(d3, aw * 0.30, ah * 0.22, ww, hh);
        win.Show(win.Windows.Get(d3)!.Page);
    }
}
else if (shot == "seite")
{
    var page = Environment.GetEnvironmentVariable("TRENDO_STUDIO") is { Length: > 0 } sid ? win.PageForStudio(sid) ?? "studios" : args.Length > 3 ? args[3] : "studios"; // Studio per Katalog-Id
    if (Environment.GetEnvironmentVariable("TRENDO_RECOVERY_DEMO") == "text") // T-0714: Wiederherstellen-Karte zeigen – eine ältere Sicherung in „wiederherstellen/“ wird übernommen und angeboten
    {
        var old = Path.Combine(root, "wiederherstellen"); Directory.CreateDirectory(old);
        Trendo.Core.Office.TextFiles.Save(new Trendo.Core.Office.TextDoc { Blocks = [new Trendo.Core.Office.Para("Kündigung zum 31.12.")] }, Path.Combine(old, "text.docx"));
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PDF_FORM") is { Length: > 0 }) // T-0714: PDF mit Formularfeldern offen (Formularwerte mit Rückgängig/Wiederholen)
    {
        var blank = Path.Combine(root, "leer.pdf"); var form = Path.Combine(root, "Antrag.pdf");
        Trendo.Core.Sys.PdfTools.NewBlank(blank);
        Trendo.Core.Sys.PdfFormular.AddFields(blank, form, [new("Name", "text", 0, 60, 100, 220, 20), new("Zustimmung", "haken", 0, 60, 140, 12, 12)]);
        win.OpenPdf(form);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_NACHBAU_DEMO") is { Length: > 0 }) // T-0762: Anforderungsliste mit Abgleich und Treffer nebeneinander
    {
        var dir = CleanRoom.Create(win.CleanFolder, "Notizen", "ein bekannter Notizblock");
        var doc = new CleanRoom.RequirementsDoc(dir);
        foreach (var (fn, src, link) in new[] { ("Notiz speichern", "Handbuch Kapitel 2", "2-Umsetzung/test_notiz.py#test_speichern"), ("Notiz löschen", "eigene Beobachtung", "2-Umsetzung/test_notiz.py#test_loeschen"), ("Suche über alle Notizen", "Video Bedienung 03:10", "") })
        { var r = doc.Add(fn, src); doc.Update(r.Id, x => x with { Link = link, Expected = fn + " wirkt sofort und bleibt nach Neustart", Check = "Test " + (link.Length > 0 ? link.Split('#')[1] : "fehlt") }); }
        var impl = Path.Combine(dir, "2-Umsetzung");
        File.WriteAllText(Path.Combine(impl, "notiz.py"), "def speichern(t):\n    return t.strip()\n\ndef loeschen(liste, i):\n    return liste\n");
        File.WriteAllText(Path.Combine(impl, "test_notiz.py"), "def test_speichern(): pass\n");
        var run = new DevBuild.TestRun([new("test_notiz.T.test_speichern", true, false, "", null, 0)]);
        doc.Change(l => CleanRoom.ReconcileAll(dir, l, run));
        var orig = Path.Combine(root, "vergleich"); Directory.CreateDirectory(orig);
        File.WriteAllText(Path.Combine(orig, "fremd.py"), "# fremd\ndef save(t):\n    return t.strip()\n\ndef remove(items, i):\n    return items\n");
        win.CleanOpen(dir); win.CleanCheck(orig);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_OSS_DEMO") is { Length: > 0 }) // T-0762: geholtes Projekt und wartender, nicht signierter Installer
    {
        var proj = Path.Combine(win.OssFolder, "beispiel_hallo"); Directory.CreateDirectory(proj);
        File.WriteAllText(Path.Combine(proj, "Hallo.csproj"), "<Project Sdk=\"Microsoft.NET.Sdk\"/>");
        File.WriteAllText(OpenSource.OriginFile(proj), "Quelle: https://github.com/beispiel/hallo.git\n");
        var inst = Path.Combine(root, "Tool-Setup-1.0.exe"); File.WriteAllBytes(inst, [.. "MZ"u8.ToArray(), .. System.Text.Encoding.ASCII.GetBytes("Inno Setup")]);
        win.GitHubFetchOverride = _ => Task.FromResult((new GitHubApps.Release("v1.0", "v1.0", [new GitHubApps.Asset("Tool-1.0.exe", "https://github.com/x", 10, null)]), (string?)inst));
        var t = win.GitHubInstall(new OssRepo("beispiel/tool", "Ein freies Werkzeug", "https://github.com/beispiel/tool", "https://github.com/beispiel/tool.git", 10, "MIT", "C#", DateTimeOffset.UtcNow));
        while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
        win.GitHubFetchOverride = null;
        if (win.SetupFinishShown) win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "setup-overlay-done").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (Environment.GetEnvironmentVariable("TRENDO_OSS_DEMO") is "start" or "gruen") // T-0762 N2/Z1 (gruen: alles signiert – trotzdem eigener Schritt): fertiges Programm mit unsignierter DLL – Karte „Erster Start“
        {
            win.GitHubCancelInstaller();
            var zip = Path.Combine(root, "dl.zip");
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            { using (var s1 = new StreamWriter(z.CreateEntry("werkzeug/werkzeug.exe").Open())) s1.Write("MZ"); using (var s2 = new StreamWriter(z.CreateEntry("werkzeug/helfer.dll").Open())) s2.Write("MZ"); }
            win.GitHubFetchOverride = _ => Task.FromResult<(GitHubApps.Release, string?)>((new GitHubApps.Release("v2.0", "", [new("werkzeug-windows-x64.zip", "https://github.com/beispiel/werkzeug/releases/download/v2.0/werkzeug-windows-x64.zip", new FileInfo(zip).Length, null)]), zip));
            win.GitHubSignatureOverride = f => Environment.GetEnvironmentVariable("TRENDO_OSS_DEMO") == "gruen" || f.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? new Trendo.Core.Sys.SignatureInfo(Trendo.Core.Sys.SigState.Gueltig, "Beispiel GmbH", "Gültig signiert (in der Datei).") : new Trendo.Core.Sys.SignatureInfo(Trendo.Core.Sys.SigState.Unsigniert, null, "Die Datei ist nicht signiert.");
            var t2 = win.GitHubInstall(new OssRepo("beispiel/werkzeug", "Ein freies Werkzeug", "https://github.com/beispiel/werkzeug", "https://github.com/beispiel/werkzeug.git", 10, "MIT", "C#", DateTimeOffset.UtcNow));
            while (!t2.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
            var chk = win.GitHubStartCheckTask; while (!chk.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); } // L1: Prüfung läuft im Hintergrund
            Dispatcher.UIThread.RunJobs();
            win.GitHubFetchOverride = null;
            if (win.SetupFinishShown) win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "setup-overlay-done").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_CODE_OSS_DEMO") is { Length: > 0 }) // T-0762 N3a: Rückfrage vor dem ersten Lauf eines Projekts aus „Open Source“
    {
        var proj = Path.Combine(win.OssFolder, "beispiel_py"); Directory.CreateDirectory(proj);
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n"); File.WriteAllText(Path.Combine(proj, "pyproject.toml"), "[project]\nname='x'\n");
        File.WriteAllText(OpenSource.OriginFile(proj), "Quelle: https://github.com/beispiel/py.git\n");
        win.OssOpenInCode(proj); win.CodeHintRun(OpenSource.BuildHints(proj)[0].Command);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PHONE_DEMO") == "lauf") win.PhoneRun.Start(); // T-0767: Aufzeichnung läuft
    if (Environment.GetEnvironmentVariable("TRENDO_PROG_DEMO") is { Length: > 0 }) // T-0764: eingerichtete Programme und Programm-Seite zeigen
    {
        var nz = Path.Combine(root, "werkzeuge", "notizblock"); Directory.CreateDirectory(nz); File.WriteAllBytes(Path.Combine(nz, "notizblock.exe"), new byte[3_400_000]);
        var zz = Path.Combine(root, "werkzeuge", "7zip"); Directory.CreateDirectory(zz); File.WriteAllBytes(Path.Combine(zz, "7z.exe"), new byte[1_800_000]);
        if (page == "prog-programm") win.OpenProgramPage(win.TrendoProgramme().First(e => e.Id == "notizblock"));
    }
    if (Environment.GetEnvironmentVariable("TRENDO_DEV_DEMO") is { Length: > 0 }) // T-0764: Geräte mit Problemgerät und eingestecktem Stick zeigen
    {
        win.DriveSourceOverride = () => [new("C:\\", DriveType.Fixed, "System", 1_000_000_000_000, 210_000_000_000, "NTFS"), new("E:\\", DriveType.Removable, "STICK", 32_000_000_000, 21_000_000_000, "FAT32")];
        win.DeviceRunnerOverride = new DemoPnp();
        win.ScanDevicesAsync().GetAwaiter().GetResult();
    }
    win.Show(page);
    if (win.Windows.Active is { Maximized: false } pageWin) win.Windows.ToggleMaximize(pageWin.Id);
    if (Environment.GetEnvironmentVariable("TRENDO_CHECKUP") == "1") // T-0763: „Alles prüfen“ mit Ergebnis zeigen
    { win.RunCheckupAsync().GetAwaiter().GetResult(); Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }
    win.Show(page);
    if (Environment.GetEnvironmentVariable("TRENDO_BUILDER_DEMO") is { Length: > 0 } builderDemo && page == "baukasten") // T-0765: App-Baukasten mit Vorlage „Einkaufsliste“ (liste | formular | text)
    {
        win.BuilderUseTemplate("einkaufsliste");
        if (builderDemo == "formular") { win.BuilderGoTo(1); win.BuilderSel = 2; win.Show(page); }
        else if (builderDemo == "text") win.BuilderEditInline(0);
        else { win.BuilderSel = 2; win.Show(page); }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_3D_DEMO") is "bearbeiten") // T-0691: Bearbeitungsmodus zeigen (Würfel, Flächen gewählt und extrudiert)
    {
        win.Studio3DAddShape("cube"); win.Studio3DEditMode(true); win.Studio3DSelectMode("flaeche");
        win.Studio3DMeshSelect("flaeche", 1); win.Studio3DMeshSelect("flaeche", 0, add: true); win.Studio3DMeshExtrude(4);
        win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_TEAM_STUDIO") is { Length: > 0 } teamStudio) win.AgentsForStudio(teamStudio); // Profi-Team eines Studios unter „KI einsetzen“
    if (Environment.GetEnvironmentVariable("TRENDO_OFFICE_OPEN") is { Length: > 0 } officeFile) // T-0701: fremde Office-Datei in Trendo Tabelle/Präsentation geöffnet zeigen (TRENDO_OFFICE_SELECT = Zellbereich bzw. Objekt-Nummer)
    {
        var sel = Environment.GetEnvironmentVariable("TRENDO_OFFICE_SELECT");
        if (Path.GetExtension(officeFile).ToLowerInvariant() is ".pptx" or ".odp") { win.DeckOpen(officeFile); if (int.TryParse(sel, out var si)) win.DeckSelect(si); win.Show("praesentation"); }
        else { win.SheetOpen(officeFile); if (sel is { Length: > 0 }) win.SheetSelect(sel); win.Show("tabelle"); }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_ICONS_DIR") is { Length: > 0 } iconDir) // Alle Studios, Runde 8: Reiter „Symbole“ mit Iconify-Daten aus einem Ordner (Name;Suche in TRENDO_ICONS_QUERY)
    {
        MainWindow.IconFetchOverride = u => Task.FromResult(File.ReadAllText(Path.Combine(iconDir, u[(u.LastIndexOf('/') + 1)..])));
        win.MediaTab = "symbole";
        var (pfx, query) = (Environment.GetEnvironmentVariable("TRENDO_ICONS_QUERY") ?? "mdi;home").Split(';') is [var a, var b] ? (a, b) : ("mdi", "home");
        var load = win.IconLoadSets(); while (!load.IsCompleted) Dispatcher.UIThread.RunJobs(); load.GetAwaiter().GetResult();
        var find = win.IconSearch(pfx, query); while (!find.IsCompleted) Dispatcher.UIThread.RunJobs(); find.GetAwaiter().GetResult();
        win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_DEMO") is { Length: > 0 }) // Trendo Musik mit erfundenen Beispielliedern (leere Dateien, nur zum Zeigen)
    {
        var lib = new SongLibrary(root); var dir = Path.Combine(root, "musik-demo"); Directory.CreateDirectory(dir);
        foreach (var (t, st, ly, sec, lang, sk, fav) in new[] {
            ("Sommer, nimm uns mit", "fröhlicher Pop, Akustikgitarre, Frauenstimme", "[Strophe]\nDie Straße glänzt im Abendlicht\nwir fahren los und halten nicht\n[Refrain]\nSommer, Sommer, nimm uns mit\nweit hinaus im gleichen Schritt", 184.0, "de", "neu", true),
            ("Sommer, nimm uns mit – Cover", "ruhige Jazz-Ballade, Klavier, Kontrabass", "[Strophe]\nDie Straße glänzt im Abendlicht", 184.0, "de", "cover", false),
            ("Bajo la luna", "Flamenco-Pop, spanische Gitarre", "[Verse]\nBajo la luna canto yo", 142.0, "es", "neu", false),
            ("Nachtfahrt", "Synthwave, instrumental, 110 BPM", "[Instrumental]", 600.0, "de", "neu", true) })
        {
            var f = Path.Combine(dir, t + ".mp3"); File.WriteAllBytes(f, [0x49, 0x44, 0x33]);
            var s = lib.Add(new MusicSong { Title = t, Style = st, Lyrics = ly, Seconds = sec, Language = lang, File = f, Kind = sk, Favorite = fav });
            win.MusicStudioSelect(s.Id);
        }
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_DEMO") == "fassungen") // Profi 26: Liedtext läuft mit, Raster, Fassungen
        {
            var all = lib.All(); var o = all.First(x => x.Title == "Sommer, nimm uns mit"); var cv = all.First(x => x.Kind == "cover");
            lib.Update(o.Id, x => { x.Bpm = 118; x.Key = "A minor"; x.TimeSignature = "4/4"; x.Mastered = true; });
            lib.Update(cv.Id, x => { x.ParentId = o.Id; x.Bpm = 84; x.Key = "C major"; });
            win.MusicStudioSelect(o.Id); win.MsPlayAt(lib.Get(o.Id)!, 0); win.MusicProgressForPreview(64, o.Seconds);
        }
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_DEMO") == "profi") win.MusicStudioProMode(true);
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_DEMO") == "genre") win.MusicStudioPickGenres(true, "Jazz-Ballade", "Smooth Jazz");
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_TAB") is { Length: > 0 } mtab) win.MsDetailTab(mtab);
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_PAGE") is { Length: > 0 } mpage) win.MsPage(mpage); // V1: Erstellen, Studio, Bibliothek, Stimmen
        if (Environment.GetEnvironmentVariable("TRENDO_MUSIK_GRID") is { Length: > 0 }) win.MsLibraryView(grid: true);
        win.Show("musik-studio");
        if (Environment.GetEnvironmentVariable("TRENDO_COVER_DEMO") is { Length: > 0 }) // Cover-Werkstatt mit erfundenem Lied und Bauplan
        {
            win.SongFactsFetchOverride = _ => Task.FromResult<string?>("{\"recordings\":[{\"id\":\"r1\",\"title\":\"Sommer, nimm uns mit\",\"length\":184000,\"first-release-date\":\"1961-05-02\",\"artist-credit\":[{\"name\":\"Erika Muster\"}],\"releases\":[{\"title\":\"Erste Platte\"}]}]}");
            win.SongAnalyseOverride = _ => Task.FromResult<string?>("{\"duration\":184,\"bpm\":118,\"key\":\"A minor\",\"key_confidence\":0.8,\"meter\":\"4/4\",\"chords\":[\"Am\",\"F\",\"C\",\"G\"],\"range\":{\"low\":\"A3\",\"high\":\"E5\",\"semitones\":19,\"voice\":\"Alt\"}}");
            win.SectionsOverride = _ => Task.FromResult<string?>("{\"bpm\":118,\"duration\":184,\"beats\":[],\"sections\":[{\"start\":0,\"end\":30,\"energy\":0.4},{\"start\":30,\"end\":60,\"energy\":0.9},{\"start\":60,\"end\":95,\"energy\":0.5},{\"start\":95,\"end\":130,\"energy\":0.9},{\"start\":130,\"end\":184,\"energy\":0.7}]}");
            win.MelodyOverride = _ => Task.FromResult<string?>("{\"hop\":0.05,\"midi\":[" + string.Join(",", Enumerable.Range(0, 1800).Select(i => i % 50 < 38 ? (62 + 6 * Math.Sin(i / 23.0) + 2 * Math.Sin(i / 5.0)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "null")) + "]}");
            win.MsCoverSearch("Erika Muster – Sommer, nimm uns mit").Wait(); win.MsCoverPick(0);
            var of = Path.Combine(dir, "original.mp3"); File.WriteAllBytes(of, [0x49, 0x44, 0x33]);
            win.MsCoverOriginal(of).Wait();
            win.CoverLyrics = string.Join((char)10, "[Strophe]", "Die Straße glänzt im Abendlicht", "wir fahren los und halten nicht", "[Refrain]", "Sommer, Sommer, nimm uns mit"); win.CoverVoice = "rocknroll56"; win.CoverGenre = "Rockabilly";
        }
        win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_SETUP_DEMO") is { Length: > 0 } sd) // Ersteinrichtung im Vollbild (Begrüßung mit Claude und Nutzungsart)
    {
        win.DrivesOverride = () => [("E:", "SanDisk Ultra", 64.0, true), ("F:", "Intenso", 16.0, true)];
        win.EnterSetupFullscreen(); if (sd is "stick" or "abbild" or "bereit") win.SetupUse("stick");
        if (sd is "abbild" or "bereit")
        {
            win.ImageManifest = new Trendo.Core.TrendoImage.Manifest(1, "0.9.71", 1_847_721_984, new string('0', 64), 32, [new("TrendoOS-Abbild.part00", new string('0', 64), 1_847_721_984)]);
            win.SetupPickDrive("E:");
            if (sd == "abbild") win.Show("einrichtung-abbild");
        }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_BRIEF_DEMO") is { Length: > 0 }) // Brief mit Beispieldaten, Tippfehler und gezeichneter Unterschrift (Schritt 3)
    {
        var l = win.Letter; l.SenderName = "Erika Muster"; l.SenderStreet = "Musterweg 1"; l.SenderCity = "12345 Musterstadt"; l.Recipient = "Beispiel Versicherung AG\nKundenservice\nHauptstraße 2\n54321 Beispielort";
        l.Subject = "Kündigung meines Vertrags 4711"; l.Body = "hiermit kündige ich meinen Vertrag fristgerecht zum 31.12.2026.\n\nBitte bestätigen Sie mir die Kündigung und das Vertragsende schriftlich. Vielen Dankee für Ihre Mühe.";
        var sig = Path.Combine(root, "unterschrift.png");
        File.WriteAllBytes(sig, Trendo.Core.LetterSignature.ToPng([[(10, 50), (25, 20), (35, 52), (50, 18), (62, 48), (80, 30), (95, 44), (110, 26), (130, 40), (150, 32)], [(20, 60), (160, 56)]])!);
        var dict = Path.Combine(Environment.CurrentDirectory, "artifacts", "vollpaket", "staging", "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de");
        var dst = Path.Combine(root, "werkzeuge", "libreoffice", "App", "libreoffice", "share", "extensions", "dict-de");
        if (File.Exists(Path.Combine(dict, "de_DE_frami.dic"))) { Directory.CreateDirectory(dst); foreach (var e in new[] { ".dic", ".aff" }) File.Copy(Path.Combine(dict, "de_DE_frami" + e), Path.Combine(dst, "de_DE_frami" + e), true); }
        l.SignatureFile = sig;
        var briefDesign = Environment.GetEnvironmentVariable("TRENDO_BRIEF_DEMO") ?? "";
        if (briefDesign.Length > 1) win.LetterSetDesign(briefDesign, tagline: "Kauffrau für Büromanagement"); // z. B. navy-gold
        win.LetterGoStep(3); win.LetterSpellNow();
        if (briefDesign.Length > 1) { for (var i = 0; i < 10; i++) Dispatcher.UIThread.RunJobs(); Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(win).OfType<Avalonia.Controls.Control>().FirstOrDefault(c => c.Name == "letter-design-gallery")?.BringIntoView(); }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_TABELLE_DEMO") is { Length: > 0 } tabDemo) // Ausgabenliste mit Autofilter bzw. Pivot (erfundene Beispielwerte)
    {
        win.SheetNew(); win.Show("tabelle");
        string[][] rows = [["Monat", "Kategorie", "Betrag"], ["Jan", "Miete", "800"], ["Jan", "Essen", "250,5"], ["Jan", "Auto", "95"], ["Feb", "Miete", "800"], ["Feb", "Essen", "199,5"], ["Feb", "Auto", "120"], ["Mär", "Miete", "800"], ["Mär", "Essen", "300"], ["Mär", "Freizeit", "60"]];
        for (var r = 0; r < rows.Length; r++) for (var c = 0; c < 3; c++) win.SheetSetCell($"{(char)('A' + c)}{r + 1}", rows[r][c]);
        win.SheetSelect("C2:C10"); win.SheetFormatSelection(Trendo.Core.Office.NumFmt.Euro); win.SheetSelect("B2");
        if (tabDemo == "af") { win.SheetToggleAutoFilter(); win.SheetSetColumnFilter(1, ["Essen", "Freizeit"]); }
        else if (tabDemo == "pivot") win.SheetShowPivotPanel();
        else win.SheetCreatePivot(1, 0, 2, Trendo.Core.Office.SheetPivot.Agg.Summe);
        win.Show("tabelle");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_DOCK_APPS") is { Length: > 0 } dockApps) // Leiste mit hinzugefügten Apps und ihren Original-Symbolen (holt sie echt vom Dienst)
    {
        foreach (var id in dockApps.Split(',')) { win.InstallWebApp(id); Task.Run(() => win.FetchWebAppIcon(id)).Wait(TimeSpan.FromSeconds(40)); }
        for (var i = 0; i < 20; i++) Dispatcher.UIThread.RunJobs();
        win.RefreshDockWebApps(); win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_CAL") is { Length: > 0 }) // Kalender-Woche mit erfundenen Beispielterminen
    {
        var mo = new DateTime(2026, 11, 2);
        foreach (var (d, hr, len, t, loc) in new[] { (0, 9.0, 1.0, "Teambesprechung", "Raum 2"), (0, 12.5, 1.0, "Mittagessen mit Erika", ""), (1, 10.0, 1.5, "Zahnarzt", "Praxis Muster"), (2, 8.5, 0.5, "Telefonat Vermieter", ""), (2, 14.0, 2.0, "Projekt-Workshop", "Online"), (2, 15.0, 1.0, "Paket abholen", "Post"), (3, 18.0, 1.5, "Sport", "Halle"), (4, 16.0, 1.0, "Kinder abholen", "Schule") })
            win.Cal.Add(new Trendo.Core.Sys.CalEvent(Guid.NewGuid().ToString("N"), mo.AddDays(d).AddHours(hr), mo.AddDays(d).AddHours(hr + len), t, loc));
        win.Cal.Add(new Trendo.Core.Sys.CalEvent("ganz", mo.AddDays(5), mo.AddDays(6), "Ausflug", AllDay: true));
        win.Cal.AddTodo(new Trendo.Core.Sys.TodoItem("st", "Steuererklärung abgeben", mo.AddDays(3), Priority: 1)); win.SuggestNow = () => mo.AddHours(8);
        win.CalDay = mo; win.CalMode = "woche"; win.CalSelected = win.Cal.All().First(e => e.Title == "Zahnarzt").Uid; win.Show("kalender");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_TODO") is { Length: > 0 }) // Aufgaben-Tafel mit erfundenen Beispielaufgaben
    {
        var td = new DateTime(2026, 11, 2);
        foreach (var (t, l, pr, due, st, n) in new[] { ("Steuererklärung abgeben", "Haushalt", 1, (DateTime?)td.AddDays(13), 0, "Belege im Ordner 2025"), ("Fahrrad zur Inspektion", "Haushalt", 2, null, 0, ""), ("Noten kopieren", "Chor", 2, td.AddDays(-2), 0, ""), ("Präsentation vorbereiten", "Arbeit", 1, td.AddDays(3), 1, "Folien 1–12, Zahlen vom Oktober"), ("Angebot vergleichen", "Arbeit", 2, td.AddDays(5), 1, ""), ("Geschenk für Erika", "Familie", 3, null, 2, ""), ("Arzttermin ausmachen", "Familie", 2, null, 2, "") })
            win.Cal.AddTodo(new Trendo.Core.Sys.TodoItem(Guid.NewGuid().ToString("N"), t, due, st == 2, pr, l, st == 1, n));
        win.TodoSelected = win.Cal.Todos().First(x => x.Title.StartsWith("Präsentation")).Uid; win.Show("aufgaben");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_SCHNITT") is { Length: > 0 } && Cli.Find("ffmpeg") is { } ffm) // Videoschnitt mit erzeugten Beispielmedien
    {
        var md = Path.Combine(root, "medien-beispiel"); Directory.CreateDirectory(md);
        string M(string n) => Path.Combine(md, n);
        Cli.Run(ffm, ["-y", "-loglevel", "error", "-f", "lavfi", "-i", "testsrc2=size=1280x720:rate=30:duration=8", "-f", "lavfi", "-i", "sine=frequency=330:duration=8", "-shortest", "-c:v", "libx264", "-pix_fmt", "yuv420p", "-c:a", "aac", M("ausflug.mp4")], md, 120000);
        Cli.Run(ffm, ["-y", "-loglevel", "error", "-f", "lavfi", "-i", "mandelbrot=size=1280x720:rate=30", "-t", "6", "-c:v", "libx264", "-pix_fmt", "yuv420p", M("abendhimmel.mp4")], md, 120000);
        Cli.Run(ffm, ["-y", "-loglevel", "error", "-f", "lavfi", "-i", "gradients=size=1280x720:seed=7", "-frames:v", "1", M("titelbild.png")], md, 120000);
        Cli.Run(ffm, ["-y", "-loglevel", "error", "-f", "lavfi", "-i", "sine=frequency=220:duration=20", M("musik.mp3")], md, 120000);
        win.ProgramNew("schnitt"); win.EditAdd(M("titelbild.png")); win.EditAdd(M("ausflug.mp4")); win.EditAdd(M("abendhimmel.mp4")); win.EditAdd(M("musik.mp3"), music: true);
        var doc = win.ProgramActive("schnitt")!; doc.Edit("Überblenden/Text", x => { Trendo.Core.Media.VideoEdit.SetClip(x, 0, 1, "Unser Ausflug"); Trendo.Core.Media.VideoEdit.SetClip(x, 1, 1.5, ""); }); doc.Set("playhead", 2.5); win.EditSelected = ("clips", 0); win.Show("schnitt");
        if (Environment.GetEnvironmentVariable("TRENDO_SCHNITT") == "look") // T-0695: fertiges Vorschaubild (Look, Titel) mit echtem FFmpeg abwarten
        {
            win.EditFfmpegPath = ffm;
            doc.Edit("Look", x => Trendo.Core.Media.VideoPro.SetFx(x, Trendo.Core.Media.VideoEdit.Clips(x)[0].Id, Trendo.Core.Media.VideoPro.Looks.First(l => l.Id == "warm").Fx));
            win.Show("schnitt"); var lw0 = DateTime.UtcNow;
            while ((win.EditLookTask is null || !win.EditLookTask.IsCompleted) && DateTime.UtcNow - lw0 < TimeSpan.FromSeconds(30)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); }
            win.Show("schnitt");
        }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_WF") is { Length: > 0 }) // Ablaufplan mit Vorlage
    {
        MainWindow.WorkflowHome = Path.Combine(root, "heim"); Directory.CreateDirectory(MainWindow.WorkflowHome);
        var wfl = win.Workflows.Add(WorkflowEngine.Templates[0].Make(MainWindow.WorkflowHome)); wfl.Steps.Add(new WfStep { Kind = StepKind.Zippen, From = Path.Combine(MainWindow.WorkflowHome, "Downloads"), To = Path.Combine(MainWindow.WorkflowHome, "archiv-{datum}.zip") }); win.Workflows.Update(wfl);
        win.WfSelected = wfl.Id; win.WfNode = 0; win.Show("ablaeufe");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_BILD") is { Length: > 0 } bildSrc && File.Exists(bildSrc)) // Bildbearbeitung mit Ebenen
    {
        win.ProgramNew("bild", "quadrat"); win.ImgAddImage(bildSrc);
        var bd = win.ProgramActive("bild")!; var bw = bd.Number("width"); var bh = bd.Number("height");
        bd.Edit("Beispiel", x =>
        {
            Trendo.Core.Media.ImageDoc.AddShape(x, "rect", bw * 0.06, bh * 0.74, bw * 0.88, bh * 0.18, "#CC0B1424");
            Trendo.Core.Media.ImageDoc.AddText(x, "Trendo OS 0.9.28", bw * 0.1, bh * 0.76, bh / 14, "#FACC15");
            var pl = Trendo.Core.Media.ImageDoc.AddPaint(x);
            Trendo.Core.Media.ImageDoc.AddStroke(pl, [.. Enumerable.Range(0, 40).Select(i => (bw * (0.1 + i * 0.02), bh * (0.12 + 0.03 * Math.Sin(i / 4.0))))], "#22C55E", bh / 90, false);
            x["selected"] = (string?)((System.Text.Json.Nodes.JsonObject)Trendo.Core.Media.ImageDoc.Layers(x)[0]!)["id"];
        });
        if (Environment.GetEnvironmentVariable("TRENDO_BILD_SEL") == "wand") { win.ImgTool = "select"; win.ImgSelMode = "wand"; win.ImgWandAt(bd, bw * 0.5, bh * 0.83); }
        win.Show("bild");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_DRUCK") is { Length: > 0 }) // 3D-Druck-Vorschau mit T-Stück (Überhang)
    {
        var tm = new Mesh(); Mesh3D.AddBox(tm, -1, 1, -1, 1, 0, 6); Mesh3D.AddBox(tm, -4.5, 4.5, -1, 1, 6, 7.5); // cm – STL wird in mm geschrieben
        var stl = Path.Combine(root, "t-stueck.stl"); Mesh3D.WriteStl(tm, stl);
        win.Open3dPrint(stl); if (Environment.GetEnvironmentVariable("TRENDO_DRUCK") == "auf") win.PrintAutoOrient(); win.Show("3d-druck");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_DRUCK_PROFI") is { Length: > 0 } profi) // T-0819: Warteschlange, Kalibrierung, Rückfrage neue Adresse (Ziel: TRENDO_DRUCK_ZIEL)
    {
        win.PrintPro = true;
        win.SavePrinter("Werkstatt", "127.0.0.2", "01S00C987654321", "abc12345", model: "X1 Carbon");
        foreach (var n in new[] { "Kabelhalter", "Deckel Gehäuse", "Zahnrad 40 Zähne" })
        {
            var g = Path.Combine(root, n + ".gcode.3mf");
            using (var z = System.IO.Compression.ZipFile.Open(g, System.IO.Compression.ZipArchiveMode.Create)) using (var sw = new StreamWriter(z.CreateEntry("Metadata/plate_1.gcode").Open())) sw.Write("G1 X1");
            win.Open3dPrint(g); win.QueueAdd();
        }
        if (profi.Contains("adresse"))
        {
            win.DiscoverOverride = () => Task.FromResult(new List<Trendo.Core.Print3D.BambuFound> { new("127.0.0.7", "01S00C987654321", "BL-P001", "Werkstatt", "lan", false) });
            var ft = win.FindPrinters(); while (!ft.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
        }
        win.Show("3d-druck");
        if (profi.Contains("kal")) Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(win).OfType<Button>().FirstOrDefault(b => b.Name == "print-cal-start-bett")?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        for (var i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); win.UpdateLayout(); }
        if (Environment.GetEnvironmentVariable("TRENDO_DRUCK_ZIEL") is { Length: > 0 } ziel)
            Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(win).OfType<Control>().FirstOrDefault(c => c.Name == ziel)?.BringIntoView();
    }
    if (Environment.GetEnvironmentVariable("TRENDO_DISK") is { Length: > 0 } diskDir) // Speicherplatz-Karte
    {
        var task = win.DiskScanAsync(diskDir); while (!task.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
        if (win.DiskAt?.Children.FirstOrDefault(c => c.IsDir) is { } firstDir) win.DiskSelect(firstDir);
        win.Show("ressourcen");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_BRIEF") is { Length: > 0 }) // Brief nach DIN 5008, zweiseitig, Empfänger aus dem Adressbuch
    {
        win.Mail.UpdateContact(new Trendo.Core.Contact("demo-e", "Max Beispiel", "", Street: "Ring 5", City: "80331 München", Company: "Beispiel AG"));
        var L = win.Letter; L.SenderName = "Erika Muster"; L.SenderStreet = "Hauptstraße 1"; L.SenderCity = "10115 Berlin"; L.SenderContact = "Tel. 030 123456 · erika@example.de";
        L.Recipient = Trendo.Core.Letters.RecipientOf(win.Mail.Contacts()[0]); L.Salutation = Trendo.Core.Letters.SalutationFor(win.Mail.Contacts()[0]); L.Place = "Berlin";
        L.Reference = "KD-4711"; L.YourMessage = "28.10.2026"; L.OurReference = "em/26"; L.Subject = "Angebot für die Gartengestaltung";
        L.Body = string.Join("\n\n", Enumerable.Range(1, 14).Select(i => $"Punkt {i}: Wir bedanken uns für Ihre Anfrage und bieten Ihnen die Leistung wie besprochen an. Die Arbeiten umfassen Planung, Material und Ausführung."));
        L.Attachments = "Leistungsbeschreibung\nPreisliste 2026"; L.Category = "anfrage";
        win.Show("brief");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_RECHERCHE") is { Length: > 0 }) // Recherche mit Markierungen (Beispielartikel, ohne Netz)
    {
        const string article = "<html><head><title>Wildbienen im Garten</title></head><body><h1>Wildbienen im Garten</h1>"
            + "<p>In Deutschland leben rund 560 Wildbienenarten. Anders als die Honigbiene leben die meisten von ihnen allein und bilden keine Völker.</p>"
            + "<p>Wildbienen bestäuben viele Wild- und Kulturpflanzen. Manche Arten sind auf wenige Pflanzen spezialisiert und verschwinden, wenn diese fehlen.</p>"
            + "<h2>Was hilft</h2><p>Etwa drei Viertel der Arten nisten im Boden. Sie brauchen offene, sonnige Bodenstellen ohne dichten Bewuchs.</p>"
            + "<p>Heimische Blühpflanzen von März bis Oktober sichern Nahrung über die ganze Saison. Ungefüllte Blüten sind besser als gefüllte, weil sie Pollen und Nektar bieten.</p>"
            + "<p>Totholz, markhaltige Stängel und Trockenmauern sind wertvolle Nistplätze. Ein aufgeräumter Garten ist für viele Arten dagegen ein Problem.</p></body></html>";
        win.ReaderFetchOverride = u => Task.FromResult(("text/html", article, u));
        var rt = win.ReadUrlAsync("https://www.example.org/wildbienen"); while (!rt.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); }
        var txt = win.ReaderShown!.Text; var url = win.ReaderUrl;
        void Mark(string part, string color, string note) { var i = txt.IndexOf(part, StringComparison.Ordinal); if (i >= 0) win.Desk.AddHighlight(url, win.ReaderShown!.Title, txt, i, part.Length, color, note); }
        Mark("Wildbienen bestäuben viele Wild- und Kulturpflanzen.", "gelb", "Kernaussage für den Vortrag");
        Mark("Etwa drei Viertel der Arten nisten im Boden.", "grün", "Zahl prüfen (zweite Quelle)");
        Mark("Ein aufgeräumter Garten ist für viele Arten dagegen ein Problem.", "rot", "");
        win.Show("recherche");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PLAN") is { Length: > 0 }) // Vorhaben als Zeitplan mit Abhängigkeiten
    {
        var pdir = CreationSuite.Create(win.SuiteFolder, "event", "Sommerfest im Verein", DateTime.Today.AddDays(-4));
        var st = CreationSuite.Steps(pdir);
        CreationSuite.SetState(pdir, st[0].Line, 2); CreationSuite.SetState(pdir, st[1].Line, 1);
        CreationSuite.SetAfter(pdir, 3, [2]); CreationSuite.SetAfter(pdir, 5, [3, 4]); CreationSuite.SetAfter(pdir, 6, [5]); CreationSuite.Reschedule(pdir);
        win.SuiteOpenForPreview(pdir, "zeitplan", 2);
        win.Show("vorhaben");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_KONTAKTE") is { Length: > 0 } abMode) // Adressbuch mit Beispielkontakten
    {
        var t = DateOnly.FromDateTime(DateTime.Today);
        (string N, string E, string M, string C, string City, int BdayIn, string[] G, bool Fav)[] people = [
            ("Erika Muster", "erika@example.de", "0160 1234567", "Muster GmbH", "10115 Berlin", 4, ["Familie"], true), ("Max Beispiel", "max@example.de", "0171 7654321", "Beispiel AG", "80331 München", 40, ["Arbeit"], false),
            ("Anna Schmidt", "anna@example.org", "0152 111222", "", "50667 Köln", 12, ["Verein"], true), ("Bernd Neumann", "", "0176 999888", "Neumann Holzbau", "20095 Hamburg", 200, ["Arbeit"], false),
            ("Clara Weber", "clara@example.net", "", "", "01067 Dresden", 25, ["Familie", "Verein"], false), ("David Fischer", "david@example.de", "0151 333444", "Praxis Fischer", "70173 Stuttgart", 90, [], false),
            ("Eva Hoffmann", "eva@example.de", "", "", "04109 Leipzig", 300, ["Verein"], false), ("Felix Wagner", "", "0172 555666", "", "90402 Nürnberg", 150, [], false),
            ("Greta Becker", "greta@example.de", "0163 777", "Café Becker", "28195 Bremen", 60, ["Arbeit"], false), ("Max Beispiel", "", "+49 171 7654321", "", "", 400, [], false) ];
        var k = 0;
        foreach (var x in people) { var b = t.AddDays(x.BdayIn); win.Mail.UpdateContact(new Trendo.Core.Contact($"demo{k++}", x.N, x.E, "", x.N.StartsWith("Erika") ? "Mag Rosen; ruft lieber abends an." : "", x.M, x.C, x.N.StartsWith("Erika") ? "Hauptstraße 1" : "", x.City, new DateOnly(1960 + k * 3, b.Month, b.Day), x.G.Length > 0 ? [.. x.G] : null, "", x.Fav, x.N.StartsWith("Erika") ? "https://example.de" : "")); }
        win.AddressSelectForPreview("demo0", abMode == "bearbeiten");
        win.Show("kontakte");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_MUSIK") is { Length: > 0 } musikMode) // Musikbibliothek mit Beispiel-Alben (eingebettete Cover), ein Titel läuft
    {
        static byte[] Syn(int n) => [(byte)(n >> 21 & 0x7F), (byte)(n >> 14 & 0x7F), (byte)(n >> 7 & 0x7F), (byte)(n & 0x7F)];
        static byte[] Fr(string id, byte[] d) => [.. System.Text.Encoding.ASCII.GetBytes(id), (byte)(d.Length >> 24), (byte)(d.Length >> 16), (byte)(d.Length >> 8), (byte)d.Length, 0, 0, .. d];
        static byte[] Cov(SkiaSharp.SKColor a, SkiaSharp.SKColor b, int seed)
        {
            using var bmp = new SkiaSharp.SKBitmap(300, 300); using (var cv = new SkiaSharp.SKCanvas(bmp))
            {
                using var bg = new SkiaSharp.SKPaint { Shader = SkiaSharp.SKShader.CreateLinearGradient(new(0, 0), new(300, 300), [a, b], SkiaSharp.SKShaderTileMode.Clamp) }; cv.DrawRect(0, 0, 300, 300, bg);
                var r = new Random(seed); using var ring = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(255, 255, 255, 70), IsStroke = true, StrokeWidth = 6, IsAntialias = true };
                for (var k = 0; k < 5; k++) cv.DrawCircle(r.Next(40, 260), r.Next(40, 260), r.Next(20, 120), ring);
            }
            using var ms = new MemoryStream(); bmp.Encode(ms, SkiaSharp.SKEncodedImageFormat.Png, 90); return ms.ToArray();
        }
        var mdir = Path.Combine(root, "beispielmusik");
        (string Artist, string Album, string[] Titles, SkiaSharp.SKColor A, SkiaSharp.SKColor B)[] albums = [
            ("Erika Muster", "Morgenlicht", ["Aufbruch", "Über den Feldern", "Kaffee am Fenster", "Lichtspiel"], new(0xf7, 0x9d, 0x5c), new(0x6a, 0x1b, 0x4d)),
            ("Das Hafenquartett", "Nordwind", ["Möwen", "Leuchtturm", "Ebbe"], new(0x13, 0x4e, 0x5e), new(0x71, 0xb2, 0x80)),
            ("Klangwerk", "Stadt bei Nacht", ["Neon", "Letzte Bahn", "Dächer", "Regen auf Glas", "Halb vier"], new(0x41, 0x29, 0x5a), new(0x2f, 0x80, 0xed)),
            ("Max Beispiel", "Holz & Saiten", ["Werkstatt", "Erste Saite"], new(0x8e, 0x5a, 0x2b), new(0x2b, 0x1a, 0x0e)),
            ("Klangwerk", "Frühe Aufnahmen", ["Probe 1", "Probe 2", "Garage"], new(0x37, 0x47, 0x4f), new(0xcf, 0xd8, 0xdc)) ];
        var seedN = 1;
        foreach (var al in albums)
        {
            var d = Directory.CreateDirectory(Path.Combine(mdir, al.Artist, al.Album)).FullName; var cover = Cov(al.A, al.B, seedN++);
            for (var t = 0; t < al.Titles.Length; t++)
            {
                byte[] frames = [.. Fr("TIT2", [3, .. System.Text.Encoding.UTF8.GetBytes(al.Titles[t])]), .. Fr("TPE1", [3, .. System.Text.Encoding.UTF8.GetBytes(al.Artist)]), .. Fr("TALB", [3, .. System.Text.Encoding.UTF8.GetBytes(al.Album)]),
                    .. Fr("TRCK", [0, .. System.Text.Encoding.ASCII.GetBytes((t + 1).ToString())]), .. Fr("TYER", [0, .. "2025"u8.ToArray()]), .. Fr("APIC", [0, .. "image/png"u8.ToArray(), 0, 3, 0, .. cover])];
                File.WriteAllBytes(Path.Combine(d, $"{t + 1:00}.mp3"), [.. "ID3"u8.ToArray(), 3, 0, 0, .. Syn(frames.Length), .. frames, .. new byte[200]]);
            }
        }
        if (musikMode == "gesperrt") File.WriteAllBytes(Path.Combine(mdir, "Klangwerk", "Stadt bei Nacht", "06.flac"), "fLaC"u8.ToArray()); // T-0731: Format ohne eingebaute Wiedergabe
        win.MusicFoldersOverride = [mdir]; if (musikMode != "gesperrt") win.AudioOverride = () => new PreviewAudio();
        win.Show("medien"); win.MediaTabForPreview("musik");
        var mt = win.MusicLoadAsync(); while (!mt.IsCompleted || win.MusicTracks.Count == 0) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
        var morgen = win.MusicTracks.Where(x => x.Album == "Morgenlicht").OrderBy(x => x.No).Select(x => x.Path).ToList();
        if (musikMode == "album") win.MusicViewForPreview("album:Erika Muster|Morgenlicht");
        if (musikMode == "gesperrt") win.MusicPlay([win.MusicTracks.First(x => x.Path.EndsWith(".flac")).Path]); else { win.MusicPlay(morgen, 1); win.MusicProgressForPreview(83, 214); }
        for (var i = 0; i < 50; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } win.Show("medien"); if (musikMode != "gesperrt") win.MusicProgressForPreview(83, 214); for (var i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_KASSE") is { Length: > 0 }) // Kasse mit Beispielartikeln, zwei Verkäufen und gefülltem Warenkorb
    {
        var k = win.Kasse;
        foreach (var (n, pr, st) in new[] { ("Filterkaffee", 2.2, 40), ("Cappuccino", 3.1, 40), ("Croissant", 1.9, 12), ("Apfelkuchen", 3.4, 8), ("Bio-Honig 500 g", 7.5, 6), ("Tee", 2.0, 30), ("Brezel", 1.2, 0), ("Kaffeebohnen 1 kg", 18.9, 4) })
            k.Shop.Products.Add(new Trendo.Core.Product(n, "", 0, pr, st, 0, 0));
        k.Checkout([("Cappuccino", 2), ("Croissant", 2)], "bar", 20, DateTime.Now.AddHours(-2), win.Money, true);
        k.Checkout([("Bio-Honig 500 g", 1), ("Filterkaffee", 1)], "karte", 0, DateTime.Now.AddHours(-1), win.Money, true);
        win.Show("verkaufen"); win.KasseRenderCart([("Cappuccino", 2), ("Apfelkuchen", 1)], "10");
        win.Show("verkaufen");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_SELL") is { Length: > 0 }) // T-0753: Online verkaufen, Reiter „Online & Artikel“ mit Artikeln (Bild, Varianten), Kunden und offener Bestellung
    {
        var sh = win.BizShop;
        var imgFile = Path.Combine(root, "artikelbild.png");
        var art = new Avalonia.Controls.Border { Width = 400, Height = 300, Background = new Avalonia.Media.LinearGradientBrush { StartPoint = new Avalonia.RelativePoint(0, 0, Avalonia.RelativeUnit.Relative), EndPoint = new Avalonia.RelativePoint(1, 1, Avalonia.RelativeUnit.Relative), GradientStops = { new(Avalonia.Media.Color.Parse("#2E4A3A"), 0), new(Avalonia.Media.Color.Parse("#C9A227"), 1) } },
            Child = new Avalonia.Controls.TextBlock { Text = "Wald", FontSize = 72, FontWeight = Avalonia.Media.FontWeight.Bold, Foreground = Avalonia.Media.Brushes.White, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center } };
        art.Measure(new Avalonia.Size(400, 300)); art.Arrange(new Avalonia.Rect(0, 0, 400, 300));
        using (var rtb = new Avalonia.Media.Imaging.RenderTargetBitmap(new Avalonia.PixelSize(400, 300))) { rtb.Render(art); rtb.Save(imgFile); }
        sh.AddCustomer(new Trendo.Core.BizContact("Erika Muster", "", "erika@example.org", "Kunde", null, 0, "", "Hauptstraße 1, 10115 Berlin"));
        sh.AddCustomer(new Trendo.Core.BizContact("Max Beispiel", "Beispiel GmbH", "max@example.org", "Interessent", null, 0, "", "Ringstraße 5, 80331 München"));
        sh.AddProduct(new Trendo.Core.Product("Shirt Wald", "", 0, 0, 0, 0, 0, "", "Bio-Baumwolle, Siebdruck", sh.ImportImage(imgFile), [new("M", 20, 3, "SW-M"), new("L", 22.5, 1, "SW-L")]));
        sh.AddProduct(new Trendo.Core.Product("Kaffeebohnen 1 kg", "Rösterei", 9, 18.9, 4, 0, 0, "4006381333931", "Ganze Bohne, mittlere Röstung"));
        sh.PlaceOrder("Erika Muster", DateOnly.FromDateTime(DateTime.Today), ("Shirt Wald – M", 2));
        win.Show("verkaufen");
        for (var i = 0; i < 10; i++) Dispatcher.UIThread.RunJobs();
        if (Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(win).OfType<Avalonia.Controls.Button>().FirstOrDefault(x => x.Name == "sell-tab-online") is { } tab) tab.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        for (var i = 0; i < 10; i++) Dispatcher.UIThread.RunJobs();
        page = "verkaufen";
    }
    if (Environment.GetEnvironmentVariable("TRENDO_FOTOS") is { Length: > 0 } fotoMode) // Fotoalbum mit erzeugten Beispielbildern (Verläufe, Horizont, Sonne)
    {
        var fdir = Path.Combine(root, "beispielfotos"); Directory.CreateDirectory(fdir); var rnd = new Random(11);
        (SkiaSharp.SKColor, SkiaSharp.SKColor)[] skies = [(new(0x1e, 0x3c, 0x72), new(0xf7, 0x9d, 0x5c)), (new(0x5b, 0x9b, 0xd5), new(0xe8, 0xf1, 0xf8)), (new(0x2c, 0x3e, 0x50), new(0xfd, 0x74, 0x6c)), (new(0x13, 0x4e, 0x5e), new(0x71, 0xb2, 0x80)), (new(0x41, 0x29, 0x5a), new(0x2f, 0x07, 0x43))];
        for (var k = 0; k < 26; k++)
        {
            using var bmp = new SkiaSharp.SKBitmap(640, 480); using (var cv = new SkiaSharp.SKCanvas(bmp))
            {
                var (top, bottom) = skies[rnd.Next(skies.Length)];
                using var sky = new SkiaSharp.SKPaint { Shader = SkiaSharp.SKShader.CreateLinearGradient(new(0, 0), new(0, 480), [top, bottom], SkiaSharp.SKShaderTileMode.Clamp) }; cv.DrawRect(0, 0, 640, 480, sky);
                using var sun = new SkiaSharp.SKPaint { Color = new SkiaSharp.SKColor(255, 236, 180, 220), IsAntialias = true }; cv.DrawCircle(rnd.Next(80, 560), rnd.Next(90, 230), rnd.Next(25, 60), sun);
                var hz = rnd.Next(260, 360); using var land = new SkiaSharp.SKPath(); land.MoveTo(0, hz);
                for (var x = 0; x <= 640; x += 40) land.LineTo(x, hz + (float)(Math.Sin(x / 90.0 + k) * 30 + rnd.Next(-12, 12)));
                land.LineTo(640, 480); land.LineTo(0, 480); land.Close();
                using var lp = new SkiaSharp.SKPaint { Shader = SkiaSharp.SKShader.CreateLinearGradient(new(0, hz), new(0, 480), [new SkiaSharp.SKColor(0x1b, 0x2a, 0x1f), new SkiaSharp.SKColor(0x0b, 0x12, 0x0e)], SkiaSharp.SKShaderTileMode.Clamp), IsAntialias = true }; cv.DrawPath(land, lp);
            }
            var file = Path.Combine(fdir, $"IMG_{2000 + k}.png"); using (var fs = File.Create(file)) bmp.Encode(fs, SkiaSharp.SKEncodedImageFormat.Png, 90);
            File.SetLastWriteTime(file, DateTime.Now.AddDays(-k * 3.3));
        }
        win.PhotoFoldersOverride = [fdir];
        var t = win.PhotosLoadAsync(); while (!t.IsCompleted || win.PhotosLoaded.Count == 0) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
        win.Albums.Create("Urlaub am See"); win.Albums.Add("Urlaub am See", win.PhotosLoaded.Take(6).Select(p => p.Path)); win.Albums.Add("Favoriten", win.PhotosLoaded.Skip(2).Take(3).Select(p => p.Path));
        if (fotoMode == "gross") win.PhotoOpenForPreview(win.PhotosLoaded[3].Path);
        win.Show("medien"); for (var i = 0; i < 60; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } win.Show("medien"); for (var i = 0; i < 30; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); }
    }
    if (Environment.GetEnvironmentVariable("TRENDO_GELD") is { Length: > 0 }) // Haushaltsbuch mit Beispielbuchungen (drei Monate)
    {
        var m0 = new DateOnly(DateTime.Today.Year, DateTime.Today.Month, 1); var rnd = new Random(3);
        for (var k = 0; k < 3; k++)
        {
            var m = m0.AddMonths(-k);
            win.Money.Add(new(m, "Arbeitgeber – Gehalt", 2850, "Einnahmen")); win.Money.Add(new(m, "Hausverwaltung – Miete", -890, "Wohnen"));
            win.Money.Add(new(m.AddDays(2), "Stadtwerke – Abschlag Strom", -78, "Wohnen")); win.Money.Add(new(m.AddDays(14), "Streamingdienst – Abo", -13.99m, "Freizeit"));
            win.Money.Add(new(m.AddDays(4), "Versicherung – Haftpflicht", -7.50m, "Versicherung")); win.Money.Add(new(m.AddDays(9), "Deutschlandticket", -58, "Mobilität"));
            foreach (var shop in new[] { "Rewe", "Edeka", "Wochenmarkt", "Bäckerei" }) win.Money.Add(new(m.AddDays(rnd.Next(0, 27)), shop + " – Einkauf", -Math.Round((decimal)(rnd.NextDouble() * 60 + 12), 2), "Lebensmittel"));
            win.Money.Add(new(m.AddDays(rnd.Next(0, 27)), "Apotheke am Markt", -14.90m, "Gesundheit")); win.Money.Add(new(m.AddDays(rnd.Next(0, 27)), "Kino – Erika Muster", -24, "Freizeit"));
        }
        win.Budgets.Set("Lebensmittel", 250); win.Budgets.Set("Freizeit", 60);
        win.Show("finanzen");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_TV") is { Length: > 0 }) // Programmführer als Raster mit Beispielsendern
    {
        var src = win.Tv.AddSource("Beispiel", "datei", "beispiel.m3u");
        string[] names = ["Trendo Eins", "Trendo Zwei", "Kino Plus", "Sport Live", "Kinderwelt", "Wissen TV", "Nachrichten 24", "Show Kanal"];
        win.Tv.StorePlaylist(src.Id, "#EXTM3U\n" + string.Concat(names.Select((n, i) => $"#EXTINF:-1 tvg-id=\"k{i}\" tvg-chno=\"{i + 1}\" group-title=\"Beispiel\",{n}\nhttps://example.invalid/{i}.ts\n")));
        var t0 = Trendo.Core.Tv.TvGuide.Start(DateTime.UtcNow, 0).AddHours(-1); var rnd = new Random(7); var progs = new List<Trendo.Core.Tv.TvProgramme>();
        string[][] shows = [["Morgenmagazin", "Nachrichten"], ["Der Fall Muster", "Krimi"], ["Abenteuer Alpen", "Dokumentation"], ["Großes Kino", "Spielfilm"], ["Bundesliga live", "Sport"], ["Sandmann", "Kinder"], ["Quiz am Abend", "Quiz"], ["Tagesschau", "Nachrichten"], ["Familie Muster", "Serie"], ["Talk um acht", "Talk"]];
        for (var i = 0; i < names.Length; i++) for (var t = t0.AddMinutes(-rnd.Next(0, 40)); t < t0.AddHours(30);) { var s = shows[rnd.Next(shows.Length)]; var len = new[] { 15, 30, 45, 60, 90, 105 }[rnd.Next(6)]; progs.Add(new($"k{i}", t, t.AddMinutes(len), s[0], "Beispielsendung mit Erika Muster.", s[1])); t = t.AddMinutes(len); }
        win.Tv.StoreEpg(src.Id, progs);
        var ch = win.Tv.Channels(); var pick = progs.First(p => p.Channel == "k1" && p.Start > DateTime.UtcNow);
        win.TvPlanRecording(ch[1], pick.Title, pick.Start, pick.Stop);
        win.TvReloadData(); win.TvTab = "guide"; win.Show("tv");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_BACKUPDEMO") is { Length: > 0 }) // Sicherung mit Zeitleiste
    {
        var b = win.BackupStore; var broot = Path.GetDirectoryName(b.Folder)!; Directory.CreateDirectory(Path.Combine(broot, "Projekte"));
        File.WriteAllText(Path.Combine(broot, "Projekte", "Brief an Erika Muster.txt"), "Liebe Erika,\nhier die erste Fassung.");
        File.WriteAllText(Path.Combine(broot, "Projekte", "Einkauf.txt"), "Milch, Brot");
        string Mk(DateTime t) { var f = b.Create(t); File.SetLastWriteTime(f, t); return f; }
        Mk(DateTime.Now.AddDays(-3)); Mk(DateTime.Now.AddDays(-1)); var z = Mk(DateTime.Now.AddHours(-2));
        File.WriteAllText(Path.Combine(broot, "Projekte", "Brief an Erika Muster.txt"), "Liebe Erika,\nhier die überarbeitete Fassung.");
        File.Delete(Path.Combine(broot, "Projekte", "Einkauf.txt")); File.WriteAllText(Path.Combine(broot, "Projekte", "Neu.txt"), "neu");
        win.BackupSelected = z; win.BackupFile = "Projekte/Brief an Erika Muster.txt"; win.Show("sicherung");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_3D_OBJ") is { Length: > 0 } obj3d && File.Exists(obj3d)) // T-0727: eigene Datei in „3D-Modelle erstellen“ einlesen (Bildvergleich vorher/nachher, große Netze)
    { win.Show("3d"); var imp = win.Import3DFileAsync(obj3d); while (!imp.IsCompleted) Avalonia.Threading.Dispatcher.UIThread.RunJobs(); imp.GetAwaiter().GetResult(); win.Show("3d"); Console.WriteLine($"3D-Datei eingelesen: {win.Studio3DParts.Count} Teile"); }
    if (Environment.GetEnvironmentVariable("TRENDO_3D") is { Length: > 0 }) { win.Show("3d"); foreach (var sh in new[] { "cube", "sphere", "cylinder", "torus" }) win.Studio3DAddShape(sh); win.Studio3DSelect(1); } // 3D-Modelle erstellen mit Arbeitsfläche
    if (Environment.GetEnvironmentVariable("TRENDO_PROGTPL") is not { Length: > 0 } && Environment.GetEnvironmentVariable("TRENDO_LEVEL") is { Length: > 0 } lvPage) { win.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Of(lvPage)); win.Show(page); } // T-0700: Stufe auch für Seiten ohne Vorlage
    if (page == "posteingang" && Environment.GetEnvironmentVariable("TRENDO_MAIL_COMPOSE") is { Length: > 0 }) { win.MailCompose(new Trendo.Core.MailDraft("kunde@example.org", "Angebot", "Guten Tag,\n\nanbei das Angebot.")); win.Show(page); } // T-0709: Schreibfenster zeigen (V-14: Speichern links oben)
    if (Environment.GetEnvironmentVariable("TRENDO_PROGTPL") is { Length: > 0 } tpl) { if (Environment.GetEnvironmentVariable("TRENDO_LEVEL") is { Length: > 0 } lv) win.ProgramSetLevel(Trendo.Core.Programs.UserLevel.Of(lv)); win.ProgramNew(page, tpl); if (Environment.GetEnvironmentVariable("TRENDO_GAMESEC") is { Length: > 0 } gs) win.GameSection = gs; if (Environment.GetEnvironmentVariable("TRENDO_CONSTEP") is { Length: > 0 } cs) win.ConsoleStep = cs; foreach (var (ev, key) in new[] { ("TRENDO_FP_TITLE", "fp_title"), ("TRENDO_FP_LICENSE", "fp_license"), ("TRENDO_FP_ELF", "fp_elf") }) if (Environment.GetEnvironmentVariable(ev) is { Length: > 0 } fv && win.ProgramActive(page) is { } fpd) fpd.Set(key, fv); win.Show(page); } // Programm mit Vorlage öffnen
    if (Environment.GetEnvironmentVariable("TRENDO_MELDUNG") is { Length: > 0 } meldung) // T-0825d: Meldung in der Kopfzeile des Programms zeigen
    {
        ((Dictionary<string, string>)typeof(MainWindow).GetField("_progMsg", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(win)!)[page] = meldung; if (Environment.GetEnvironmentVariable("TRENDO_MELDUNG_TITEL") is { Length: > 0 } voll) { win.ProgramNew(page, "leer").Title = voll; ((Dictionary<string, string>)typeof(MainWindow).GetField("_progMsg", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(win)!)[page] = meldung; } win.Show(page); // T-0825i: …_TITEL öffnet ein zweites Dokument, dann ist die Dokumentzeile voll
    }
    if (Environment.GetEnvironmentVariable("TRENDO_LAUF") is { Length: > 0 } laufFenster && win.ProgramActive(page) is { } laufDoc) // T-0825i: <Breite>|<Höhe>: kleines Fenster mit Knopfleiste, während im Hintergrund gebaut wird
    {
        win.ProgramBand = true; if (win.Windows.Active is { Maximized: true } vollbild) win.Windows.ToggleMaximize(vollbild.Id); var wh = laufFenster.Split('|'); (win.Windows.Active!.W, win.Windows.Active.H) = (double.Parse(wh[0]), double.Parse(wh[1])); win.Windows.Activate(win.Windows.Active.Id);
        typeof(MainWindow).GetMethod("DdArbeit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(win, [laufDoc, page, "Trendo baut die Test-App.", (Func<CancellationToken, Task<string>>)(async ct => { await Task.Delay(-1, ct); return ""; }), true]);
    }
    foreach (var knopf in (Environment.GetEnvironmentVariable("TRENDO_KNOPF") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)) { win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == knopf).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); for (var i = 0; i < 40; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(25); } } // T-0824k: Knöpfe der Reihe nach drücken (Name)
    if (Environment.GetEnvironmentVariable("TRENDO_TOOLS_OPEN") == "1" && win.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "prog-tools-more") is { } more) { more.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); } // T-0801: „Einfach“ mit „Mehr Werkzeuge“ (Kopfzeile prüfen)
    if (Environment.GetEnvironmentVariable("TRENDO_RZ_MODE") is { Length: > 0 } rzMode && win.ProgramActive(Trendo.App.MainWindow.RzKey) is { } rzDoc) { win.RzSetMode(rzDoc, int.Parse(rzMode)); win.Show(page); } // T-0787: Rezepte – Ansicht 0 Rezepte, 1 Wochenplan, 2 Einkaufsliste
    if (Environment.GetEnvironmentVariable("TRENDO_SP_MODE") is { Length: > 0 } spMode && win.ProgramActive(Trendo.App.MainWindow.SpesenKey) is { } spDoc) { win.SpSetMode(spDoc, int.Parse(spMode)); win.Show(page); } // T-0820a: Belege & Spesen – Ansicht 0 Belege, 1 Reisen, 2 Abrechnung
    if (Environment.GetEnvironmentVariable("TRENDO_GS_MODE") is { Length: > 0 } gsMode) { if (win.ProgramActive(Trendo.App.MainWindow.VsKey) is { } vsDoc) win.VsSetMode(vsDoc, int.Parse(gsMode)); if (win.ProgramActive(Trendo.App.MainWindow.NlKey) is { } nlDoc) win.NlSetMode(nlDoc, int.Parse(gsMode)); win.Show(page); } // T-0820b: Verkaufsseite (0 Bearbeiten, 1 Desktop, 2 Handy), Newsletter (0 Bearbeiten, 1 hell, 2 dunkel, 3 Handy, 4 Textfassung)
    if (Environment.GetEnvironmentVariable("TRENDO_HN_MODE") is { Length: > 0 } hnMode) // T-0823a: Haus & Netz – Ansicht 0 bis 4; „plan“ zeigt die Vorschau-Karte vor dem Schalten (nichts wird gesendet)
    {
        if (win.ProgramActive(Trendo.App.MainWindow.HeimKey) is { } hsDoc) { if (hnMode == "plan") win.GtPlanZeigen(Trendo.App.MainWindow.HeimKey, new Trendo.Core.Sys.Geraete.SysPlan("heim-schalten", "Licht Flur ausschalten", ["Trendo sendet einen Befehl an homeassistant.local: Licht Flur ausschalten."], "Den Gegenbefehl senden."), () => Task.FromResult(new Trendo.Core.Sys.Geraete.SysErgebnis(false, "Nur Vorschau."))); else win.HsSetMode(hsDoc, int.Parse(hnMode)); }
        if (hnMode != "plan" && win.ProgramActive(Trendo.App.MainWindow.HeizungKey) is { } hzDoc) win.HzSetMode(hzDoc, int.Parse(hnMode));
        if (hnMode != "plan" && win.ProgramActive(Trendo.App.MainWindow.NetzplanKey) is { } npDoc) win.NpSetMode(npDoc, int.Parse(hnMode));
        win.Show(page);
    }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_DREID_ANSICHT"), out var dreid)) // T-0824b: Ansicht 0 … 3 der drei 3D-Studios. Kein Blender.
    {
        if (win.ProgramActive(Trendo.App.MainWindow.MatKey) is { } mtDoc) { win.MtSetMode(mtDoc, dreid); win.Show(Trendo.App.MainWindow.MatKey); }
        if (win.ProgramActive(Trendo.App.MainWindow.RgKey) is { } rgDoc) { if (Environment.GetEnvironmentVariable("TRENDO_RUNDGANG_UHR") is { } rgU) win.RgEinstellung(rgDoc, "uhr", rgU); if (Environment.GetEnvironmentVariable("TRENDO_RUNDGANG_LAMPEN") == "1") win.RgLampen(rgDoc, true); win.RgSetMode(rgDoc, dreid); win.Show(Trendo.App.MainWindow.RgKey); }
        if (win.ProgramActive(Trendo.App.MainWindow.FigKey) is { } fgDoc) { if (Environment.GetEnvironmentVariable("TRENDO_FIGUR_EIGEN") == "1") win.FgUmwandeln(fgDoc); win.FgSetMode(fgDoc, dreid); if (double.TryParse(Environment.GetEnvironmentVariable("TRENDO_FIGUR_ZEIT"), System.Globalization.CultureInfo.InvariantCulture, out var fgT)) win.FgZeitSetzen(fgDoc, fgT); win.Show(Trendo.App.MainWindow.FigKey); }
    }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_TECHNIK_ANSICHT"), out var technik)) // T-0823b: Ansicht 0 … 3 von Werkstatt & Holzbau bzw. Mikrocontroller; 8 = Servo stört PWM an D9 (T-0823k), 9 = Pin-Konflikt. Kein arduino-cli, kein Board.
    {
        if (win.ProgramActive(Trendo.App.MainWindow.HolzKey) is { } hbDoc) { win.HbSetMode(hbDoc, technik); win.Show(Trendo.App.MainWindow.HolzKey); }
        if (win.ProgramActive(Trendo.App.MainWindow.McuKey) is { } mcDoc) { if (technik == 8) { var sp = new Trendo.Core.Technik.Mcu.McuProjekt(); Trendo.Core.Technik.Mcu.Mcu.Hinzu(sp, "servo"); Trendo.Core.Technik.Mcu.Mcu.Hinzu(sp, "led-dimmbar").Pins["Signal"] = "D9"; foreach (var (k, v) in Trendo.Core.Technik.Mcu.Mcu.Json(sp)) mcDoc.Data[k] = v?.DeepClone(); } if (technik == 9) win.McPinKlick(mcDoc, Trendo.App.MainWindow.McProjekt(mcDoc).Teile[1].Pins.Values.First()); win.McSetMode(mcDoc, technik >= 8 ? 0 : technik); win.Show(Trendo.App.MainWindow.McuKey); }
    }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_MODS_ANSICHT"), out var mods) && win.ProgramActive(Trendo.App.MainWindow.ModsKey) is { } moDoc) // T-0824a: Ansicht 0 … 3 von „Mods für eigene Spiele“
    {
        win.MoS(moDoc).ModId = "beispiel-nacht"; if (mods == 1) win.MoS(moDoc).Art = "geaendert"; if (mods == 3) win.MoSpielen(moDoc); else win.MoS(moDoc).Modus = mods; win.Show(Trendo.App.MainWindow.ModsKey);
        if (mods == 3) win.MoS(moDoc).Lauf!.Value.Pixel!.Schritte(150, 2);
    }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_PIXEL_ANSICHT"), out var pixel) && win.ProgramActive(Trendo.App.MainWindow.PixelKey) is { } pgDoc) // T-0824a: Ansicht 0 … 4 von Pixel-Spiele; T-0824i: 5 = Klänge, aus dem Beispiel von „Spiel-Sound & Musik“ übernommen
    {
        if (Environment.GetEnvironmentVariable("TRENDO_PIXEL_LISTE") == "1") win.PgBestenliste(pgDoc); // T-0825i: Bestenliste eingeschaltet
        if (pixel == 4) win.PgSpielen(pgDoc); else win.PgS(pgDoc).Modus = pixel; win.PgS(pgDoc).Kollision = Environment.GetEnvironmentVariable("TRENDO_PIXEL_KOLLISION") == "1"; win.Show(Trendo.App.MainWindow.PixelKey);
        if (pixel == 4) win.PgS(pgDoc).Lauf!.Value.Flaeche.Schritte(150, 2);
        if (pixel == 5) { win.ProgramNew(MainWindow.KlangKey, "beispiel"); var lauf = win.PgTonStudio(pgDoc); while (!lauf.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } win.Show(MainWindow.PixelKey); }
    }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_GERAETE_ANSICHT"), out var gapp)) // T-0825b: Ansicht 0 … 4 von Android-Apps und TV- & Uhr-Apps
        foreach (var gk in new[] { MainWindow.AndroidKey, MainWindow.TvUhrKey })
            if (win.ProgramActive(gk) is { } gd)
            {
                var gs = win.GappS(gd); gs.Dunkel = Environment.GetEnvironmentVariable("TRENDO_GERAETE_DUNKEL") == "1"; gs.Weg = Environment.GetEnvironmentVariable("TRENDO_GERAETE_WEG") == "1"; gs.Groesse = Environment.GetEnvironmentVariable("TRENDO_GERAETE_GROESSE") ?? ""; if (Environment.GetEnvironmentVariable("TRENDO_GERAETE_SCHRIFT") == "2") gs.Schrift = 2; gs.Teil = Environment.GetEnvironmentVariable("TRENDO_GERAETE_TEIL") ?? "";
                if (gapp == 3) win.GappProbieren(gd); else gs.Modus = gapp; win.Show(gk);
            }
    if (int.TryParse(Environment.GetEnvironmentVariable("TRENDO_ERW_ANSICHT"), out var erw) && win.ProgramActive(MainWindow.ErwKey) is { } ewDoc) // T-0825b: Ansicht 0 … 4 von Browser-Erweiterungen
    { win.ErwS(ewDoc).Modus = erw; win.Show(MainWindow.ErwKey); }
    if (Environment.GetEnvironmentVariable("TRENDO_GT_DEMO") is { Length: > 0 } gtDemo) // T-0821b: Geräte & Verbindung – Vorschau-Karten und Ansichten zeigen (nichts wird ausgeführt)
    {
        static Task<Trendo.Core.Sys.Geraete.SysErgebnis> NurZeigen() => Task.FromResult(new Trendo.Core.Sys.Geraete.SysErgebnis(false, "Nur Vorschau."));
        if (win.ProgramActive(Trendo.App.MainWindow.BluetoothKey) is { } btDoc)
        {
            var bb = Trendo.App.MainWindow.BtBuchVon(btDoc);
            if (gtDemo == "plan" && bb.Geraete.FirstOrDefault(g => !g.Gekoppelt) is { } bg) { win.BtWaehlen(btDoc, bg.Id); win.GtPlanZeigen(Trendo.App.MainWindow.BluetoothKey, Trendo.Core.Sys.Geraete.BluetoothStudio.PlanKoppeln(bg), NurZeigen); }
            if (gtDemo == "hilfe" && bb.Geraete.FirstOrDefault(g => g.Akku < 20) is { } bh) { win.BtWaehlen(btDoc, bh.Id); win.BtFehlersucheStarten(btDoc); }
        }
        if (win.ProgramActive(Trendo.App.MainWindow.DruckScanKey) is { } dsDoc)
        {
            var db = Trendo.App.MainWindow.DsBuchVon(dsDoc);
            if (gtDemo == "plan" && db.Drucker.FirstOrDefault(x => x.Auftraege.Count > 0) is { } dp) { win.DsSetMode(dsDoc, 2); win.GtPlanZeigen(Trendo.App.MainWindow.DruckScanKey, Trendo.Core.Sys.Geraete.DruckScan.PlanAbbrechen(dp, dp.Auftraege[0]), NurZeigen); }
            if (gtDemo == "hilfe") win.DsSetMode(dsDoc, 2);
            if (gtDemo == "scan") win.DsSetMode(dsDoc, 1);
        }
        if (win.ProgramActive(Trendo.App.MainWindow.FernKey) is { } fzDoc)
        {
            var fb = Trendo.App.MainWindow.FzBuchVon(fzDoc);
            if (gtDemo == "plan" && fb.Profile.FirstOrDefault() is { } fp)
                win.GtPlanZeigen(Trendo.App.MainWindow.FernKey, Trendo.Core.Sys.Geraete.Fernzugriff.PlanStart(fp, Trendo.Core.Sys.Geraete.Fernzugriff.Startbefehl(fp, @"C:\Windows\System32\mstsc.exe", @"C:\Beispiel\Fernzugriff\Verbindungen\" + Trendo.Core.Sys.Geraete.Fernzugriff.Alias(fp) + ".rdp")), NurZeigen);
            if (gtDemo == "pc")
            {
                fb.EigenerPc = new Trendo.Core.Sys.Geraete.FzEigenerPc { Zeit = Trendo.Core.Sys.Geraete.GeraeteZeit.JetztIso(), Edition = "Core", RdpMoeglich = false, Adressen = ["192.168.178.20"] };
                foreach (var kv in Trendo.Core.Sys.Geraete.Fernzugriff.Json(fb).ToList()) fzDoc.Data[kv.Key] = kv.Value?.DeepClone();
                win.FzSetMode(fzDoc, 1);
            }
        }
        win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_FLY_SIDE") is { Length: > 0 } flySide && win.ProgramActive(Trendo.App.MainWindow.FlyKey) is { } flyDoc) { win.FlySetSide(flyDoc, flySide); win.Show(page); } // T-0820b: Flyer – Seite „vorne“ oder „hinten“
    if (Environment.GetEnvironmentVariable("TRENDO_SYS_DEMO") is { Length: > 0 } sysDemo) RenderSysDemo.Zeigen(win, page, root, sysDemo); // T-0821a: Aufräum-Studios mit Beispieldaten (Testordner, Ersatz-Systeme – nichts am echten PC)
    if (Environment.GetEnvironmentVariable("TRENDO_DAY_WEEK") == "1") { win.DayWeek = true; win.Show(page); } // T-0728: Tagesplaner in der Wochenansicht
    if (Environment.GetEnvironmentVariable("TRENDO_STUDIO_FILTER") is { Length: > 0 } stFilter && page == "studios") // T-0820i: Übersicht „Studios“ auf einen Bereich gefiltert (z. B. business) – wie ein Klick auf den Bereichs-Chip
    {
        win.Show("studios"); for (var i = 0; i < 5; i++) Dispatcher.UIThread.RunJobs();
        if (win.GetLogicalDescendants().OfType<Button>().FirstOrDefault(b => b.Name == "studio-filter-" + stFilter) is { } chip) chip.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        else Console.Error.WriteLine("Bereich nicht gefunden: " + stFilter);
        if (Environment.GetEnvironmentVariable("TRENDO_STUDIO_ALLE") == "1") { for (var i = 0; i < 5; i++) Dispatcher.UIThread.RunJobs(); foreach (var mehr in win.GetLogicalDescendants().OfType<Button>().Where(b => b.Content is string s && s.Contains(": alle ", StringComparison.Ordinal)).ToList()) mehr.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); } // T-0825i: alle Karten des Bereichs
    }
    if (Environment.GetEnvironmentVariable("TRENDO_CODETREE_DEMO") is { Length: > 0 } ctDemo && page == "code") // T-0806: Dateibaum mit Rückfrage „Neue Datei“ (new) bzw. ungültigem Namen mit „Was tun“ (bad)
    {
        var proj = Path.Combine(root, "beispiel-projekt"); Directory.CreateDirectory(Path.Combine(proj, "src"));
        File.WriteAllText(Path.Combine(proj, "main.py"), "print('Hallo')\n"); File.WriteAllText(Path.Combine(proj, "src", "hilfe.py"), "x = 1\n");
        win.CodeOpenFolder(proj); win.Show(page);
        var ctTree = win.GetLogicalDescendants().OfType<Border>().First(b => b.Name == "ce-explorer");
        if (ctDemo == "konflikt") // T-0809: „main.py“ nach „src“ kopieren, wo es „main.py“ schon gibt – Rückfrage Ersetzen / Beide behalten / Abbrechen
        {
            File.WriteAllText(Path.Combine(proj, "src", "main.py"), "alt\n");
            win.GetLogicalDescendants().OfType<Button>().First(b => b.Name?.StartsWith("ce-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == "main.py").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Knoten wählen (öffnet die Datei)
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            ctTree = win.GetLogicalDescendants().OfType<Border>().First(b => b.Name == "ce-explorer");
            ctTree.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == "ce-tree-copy-to").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            win.GetLogicalDescendants().OfType<TextBox>().First(t => t.Name == "ce-tree-name").Text = "src";
            win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ce-tree-name-ok").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        else if (ctDemo == "mehrfach") // T-0810: drei Einträge mit Strg+Klick markiert (Dunkel-Gold), Rechtsklick-Menü zeigt die Anzahl
        {
            File.WriteAllText(Path.Combine(proj, "README.md"), "# Beispiel\n"); File.WriteAllText(Path.Combine(proj, "notizen.txt"), "Notizen\n");
            win.Show(page); Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            foreach (var f in new[] { "main.py", "README.md", "notizen.txt" }) win.CodeTreeClick("ce", Path.Combine(proj, f), Avalonia.Input.KeyModifiers.Control);
            win.Show(page);
        }
        else if (ctDemo == "fortschritt") // T-0810: großer Ordner wird kopiert – Fortschritt mit Einträgen, Bytes, aktueller Datei und „Abbrechen“
        {
            var daten = Path.Combine(proj, "daten"); Directory.CreateDirectory(daten);
            for (var i = 0; i < 40; i++) File.WriteAllBytes(Path.Combine(daten, $"messung-{i:000}.csv"), new byte[300_000]);
            win.Show(page); Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            var copied = 0;
            win.CodeTreeProgressDelay = TimeSpan.Zero;
            win.CodeTreeCopyPace = _ => { if (Interlocked.Increment(ref copied) > 13) Thread.Sleep(Timeout.Infinite); }; // nur für das Bild: bei Datei 14 anhalten (Hintergrund-Faden)
            win.GetLogicalDescendants().OfType<Button>().First(b => b.Name?.StartsWith("ce-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == "daten").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            ctTree = win.GetLogicalDescendants().OfType<Border>().First(b => b.Name == "ce-explorer");
            ctTree.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == "ce-tree-copy-to").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            win.GetLogicalDescendants().OfType<TextBox>().First(t => t.Name == "ce-tree-name").Text = "src";
            win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ce-tree-name-ok").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            for (var i = 0; i < 500 && !win.CodeTreeProgressText("ce").Contains("Kopiere 13 von", StringComparison.Ordinal); i++) { Thread.Sleep(10); Avalonia.Threading.Dispatcher.UIThread.RunJobs(); }
            win.Show(page);
        }
        else if (ctDemo is "rahmen" or "fokus" or "rahmen-name") // T-0811: Auswahlrahmen beim Aufziehen (rahmen) bzw. Fokusrahmen getrennt von der Markierung (fokus); T-0812: Rahmen neben dem Namen
        {
            foreach (var f in new[] { "README.md", "notizen.txt", "daten.csv", "test_main.py" }) File.WriteAllText(Path.Combine(proj, f), "x\n");
            win.Show(page); Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            Button CtNode(string rel) => win.GetLogicalDescendants().OfType<Button>().First(b => b.Name?.StartsWith("ce-node-", StringComparison.Ordinal) == true && ToolTip.GetTip(b) as string == rel);
            void CtPump() { for (var i = 0; i < 6; i++) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); } }
            CtPump();
            if (ctDemo == "rahmen") // im leeren Bereich unter dem letzten Eintrag drücken und bis „main.py“ hinaufziehen – Maustaste bleibt gedrückt
            {
                var last = win.GetLogicalDescendants().OfType<Button>().Last(b => b.Name?.StartsWith("ce-node-", StringComparison.Ordinal) == true);
                var from = last.TranslatePoint(new Point(150, last.Bounds.Height + 60), win)!.Value;
                var to = CtNode("main.py").TranslatePoint(new Point(30, 10), win)!.Value;
                win.MouseMove(from); win.MouseDown(from, Avalonia.Input.MouseButton.Left); CtPump();
                win.MouseMove(new Point((from.X + to.X) / 2, (from.Y + to.Y) / 2), Avalonia.Input.RawInputModifiers.LeftMouseButton); CtPump();
                win.MouseMove(to, Avalonia.Input.RawInputModifiers.LeftMouseButton); CtPump();
            }
            else if (ctDemo == "rahmen-name") // T-0812: im freien Bereich rechts neben „daten.csv“ drücken und bis neben „notizen.txt“ hinunterziehen – Maustaste bleibt gedrückt
            {
                Point Beside(string rel) { var b = CtNode(rel); var n = (Control)b.Content!; var r = n.TranslatePoint(new Point(n.Bounds.Width, 0), b)!.Value.X; return b.TranslatePoint(new Point(r + 30, b.Bounds.Height / 2), win)!.Value; }
                var from = Beside("daten.csv"); var to = Beside("notizen.txt");
                win.MouseMove(from); win.MouseDown(from, Avalonia.Input.MouseButton.Left); CtPump();
                win.MouseMove(new Point(from.X + 35, (from.Y + to.Y) / 2), Avalonia.Input.RawInputModifiers.LeftMouseButton); CtPump();
                win.MouseMove(to + new Point(70, 0), Avalonia.Input.RawInputModifiers.LeftMouseButton); CtPump();
            }
            else // README.md und test_main.py markiert (Strg+Klick), Fokus per Strg+Pfeil auf „daten.csv“ (nicht markiert): Fokusrahmen hell, Markierung Gold
            {
                win.CodeTreeClick("ce", Path.Combine(proj, "README.md"), Avalonia.Input.KeyModifiers.Control);
                win.CodeTreeClick("ce", Path.Combine(proj, "test_main.py"), Avalonia.Input.KeyModifiers.Control);
                CtNode("main.py").Focus(); CtPump();
                win.KeyPress(Avalonia.Input.Key.Up, Avalonia.Input.RawInputModifiers.Control, Avalonia.Input.PhysicalKey.None, null); CtPump();
            }
        }
        else ctTree.ContextMenu!.Items.OfType<MenuItem>().First(m => m.Name == "ce-tree-new-file").RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        if (ctDemo == "bad")
        {
            win.GetLogicalDescendants().OfType<TextBox>().First(t => t.Name == "ce-tree-name").Text = "con.py";
            win.GetLogicalDescendants().OfType<Button>().First(b => b.Name == "ce-tree-name-ok").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PROGDATA") is { Length: > 0 } progData && File.Exists(progData) && win.ProgramActive(page) is { } pdDoc
        && System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(progData).Replace("{root}", root.Replace("\\", "\\\\"))) is System.Text.Json.Nodes.JsonObject pdJson) // T-0699: Dokumentfelder setzen (z. B. echte Erkennungen, Szenen mit Bildern), um den Arbeitsstand im Bild zu prüfen
    {
        if (pdJson["_kopie"] is System.Text.Json.Nodes.JsonObject kp && kp["von"]?.ToString() is { } von && kp["nach"]?.ToString() is { } nach && Directory.Exists(von))
        { var to = Path.Combine(root, nach); Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(von)) File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true); }
        pdJson.Remove("_kopie");
        pdDoc.Edit("Stand", x => { foreach (var (k, v) in pdJson) x[k] = v?.DeepClone(); }); win.Show(page);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_FILM_DEMO") is { } filmDemo && win.ProgramActive("film-programm") is { } filmDoc) // T-0693: „Filme machen“, Schritt 3 – mit Einstellungen und (optional, durch ; getrennt) eigenen Bildern
    {
        if (Trendo.Core.Film.FilmCut.Shots(filmDoc.Data).Count == 0 && filmDemo != "leer") filmDoc.Set("script", Trendo.Core.Film.Fountain.InsertSuggestedShots(filmDoc.Text("script")), "Einstellungen vorgeschlagen");
        win.FilmStep = "shots";
        var filmFiles = filmDemo.Split(';', StringSplitOptions.RemoveEmptyEntries).Where(File.Exists).ToArray();
        if (filmFiles.Length > 0) { var imp = win.FilmImport(filmDoc, filmFiles); var t0 = DateTime.UtcNow; while (!imp.IsCompleted && DateTime.UtcNow - t0 < TimeSpan.FromSeconds(20)) { Avalonia.Threading.Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
        win.Show("film-programm");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_ART_DEMO") is { Length: > 0 } && win.ProgramActive(Trendo.App.MainWindow.ArtKey) is { } artDoc) // Künstlerstudio mit Beispielstrichen
    {
        win.ArtBrush = "tusche"; win.ArtColor = "#1F2937"; win.ArtSize = 8; win.ArtSmooth = 0;
        win.ArtPaint(artDoc, Enumerable.Range(0, 60).Select(i => (800 + 40 * Math.Sin(i / 9.0), 300.0 + i * 8, 1.0 - i / 80.0)));
        win.ArtBrush = "aquarell"; win.ArtColor = "#0EA5E9"; win.ArtSize = 60;
        win.ArtPaint(artDoc, Enumerable.Range(0, 40).Select(i => (760.0 + i * 3, 450.0 + i * 6, 1.0)));
        win.Show(Trendo.App.MainWindow.ArtKey);
    }
    if (Environment.GetEnvironmentVariable("TRENDO_POD_EXPORT") is { Length: > 0 } podFile) // Design-Editor: Beispiel-Entwurf, echte Druckdatei mit Skia
    {
        var pd = win.ProgramActive("pod-programm")!;
        win.PodAdd(pd, "ellipse"); win.PodAdd(pd, "text");
        pd.Edit("Beispiel", x => { var l = Trendo.Core.Pod.PodDesign.Items(x); l[0] = l[0] with { Fill = "#F5B83D", Y = 260, H = l[0].W }; l[1] = l[1] with { Text = "Waldliebe", Bold = true, Size = 130, Y = 700, Shadow = true }; Trendo.Core.Pod.PodDesign.Store(x, l); });
        win.PodExportPng(pd, podFile); win.Show("pod-programm");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_AUDIO") is { Length: > 0 } au) { win.AuOpen(au); win.AuSel = (20, 34); win.AuSpectro = Environment.GetEnvironmentVariable("TRENDO_AUDIO_SPEKTRO") is { Length: > 0 }; win.Show("ton"); } // Audio-Editor mit echter Datei zeigen
    if (Environment.GetEnvironmentVariable("TRENDO_GROSS") is { Length: > 0 } gross && File.Exists(gross)) // T-0770: große Datei öffnen – Zeit bis bearbeitbar und Speicher messen
    {
        var me = System.Diagnostics.Process.GetCurrentProcess();
        double Mb(long b) => Math.Round(b / 1048576.0);
        var swAll = System.Diagnostics.Stopwatch.StartNew();
        var ext = Path.GetExtension(gross).ToLowerInvariant();
        var shown = ext is ".docx" or ".odt" or ".txt" or ".md" ? "text" : ext is ".xlsx" or ".ods" or ".csv" ? "tabelle" : "bild";
        var sw1 = System.Diagnostics.Stopwatch.StartNew();
        if (shown == "bild") { win.Show("bild"); win.ImgAddImage(gross); } else win.OpenOfficeDoc(gross);
        var openMs = sw1.Elapsed.TotalMilliseconds;
        sw1.Restart(); win.Show(shown); win.UpdateLayout(); Dispatcher.UIThread.RunJobs(); var showMs = sw1.Elapsed.TotalMilliseconds;
        sw1.Restart();
        string edit;
        if (shown == "text") { win.TextSelect(0, 0, 5); win.TextToggle(Trendo.Core.Office.Fmt.Bold); edit = "erste 5 Zeichen fett"; }
        else if (shown == "tabelle") { win.SheetSetCell("A1", "geändert"); edit = "Zelle A1 geändert"; }
        else { win.ImgWandAt(win.ProgramActive("bild")!, 100, 100); edit = "Zauberstab-Auswahl bei 100/100"; }
        win.Show(shown); win.UpdateLayout(); Dispatcher.UIThread.RunJobs(); var editMs = sw1.Elapsed.TotalMilliseconds;
        me.Refresh();
        Console.WriteLine(FormattableString.Invariant($"GROSS datei={Path.GetFileName(gross)} programm={shown} oeffnen_ms={openMs:0} anzeigen_ms={showMs:0} bis_bearbeitbar_ms={openMs + showMs:0} bearbeiten_ms={editMs:0} ({edit}) gesamt_ms={swAll.Elapsed.TotalMilliseconds:0} ws_mb={Mb(me.WorkingSet64)} spitze_ws_mb={Mb(me.PeakWorkingSet64)} privat_mb={Mb(me.PrivateMemorySize64)}"));
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PROFIL") is { Length: > 0 } prof) // Öffnungszeit messen: jede Seite 40× öffnen (für dotnet-trace)
    {
        foreach (var pk in prof.Split(','))
        {
            win.Show(pk); Dispatcher.UIThread.RunJobs();
            var times = new List<double>();
            for (var r = 0; r < (Environment.GetEnvironmentVariable("TRENDO_PROFIL_N") is { } pn ? int.Parse(pn) : 7); r++) { var sw = System.Diagnostics.Stopwatch.StartNew(); win.Show(pk); win.UpdateLayout(); times.Add(sw.Elapsed.TotalMilliseconds); Dispatcher.UIThread.RunJobs(); }
            times.Sort();
            Console.WriteLine($"PROFIL {pk}: Median {times[times.Count / 2]:0} ms, schnellstes {times[0]:0}, langsamstes {times[^1]:0} ms");
        }
        return;
    }
    if (Environment.GetEnvironmentVariable("TRENDO_PROJ_DEMO") is { Length: > 0 }) // Projektmappe mit Beispielprojekt
    {
        var pr = win.Core.Projects.CreateNamed("Umzug Sommer 2026"); win.Core.Projects.CreateNamed("Gartenhaus bauen"); win.Core.Projects.CreateNamed("Fotobuch Italien");
        var tmpd = Path.Combine(Path.GetTempPath(), "trendo-projdemo"); Directory.CreateDirectory(tmpd);
        foreach (var (n, size) in new[] { ("Grundriss neue Wohnung.pdf", 820_000), ("Kistenliste.xlsx", 24_000), ("Termine Umzugsfirma.docx", 41_000), ("Wohnzimmer.jpg", 2_400_000) })
        { var f = Path.Combine(tmpd, n); File.WriteAllBytes(f, new byte[size]); win.Core.Projects.AddFile(pr.Id, f, n.EndsWith(".jpg") ? "Fotos" : null); }
        win.Core.Projects.SetNote(pr.Id, "Umzug am 15. August. Kartons bis Ende Juli packen, Nachsendeauftrag stellen.");
        win.ProjectSelected = pr.Id; win.Show("projects");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_CODE") is { Length: > 0 } cd) { win.CodeOpenFolder(cd); foreach (var f in (Environment.GetEnvironmentVariable("TRENDO_CODE_FILES") ?? "").Split(";", StringSplitOptions.RemoveEmptyEntries)) win.CodeOpenFile(Path.Combine(cd, f)); win.Show("code"); } // Code-Editor mit Projekt zeigen
    if (page == "architektur" && Environment.GetEnvironmentVariable("TRENDO_ARCH") is { Length: > 0 } arch) // Grundriss: Auswahl/3D/Werkzeug zeigen
    {
        var plan = Trendo.Core.Arch.FloorPlan.From(win.ProgramActive(page)!.Data);
        if (arch.Contains("raum")) win.ArchState.Selected = plan.Rooms[0].Id;
        if (arch.Contains("moebel")) win.ArchState.Tool = "moebel";
        if (arch.Contains("plus")) win.ArchEdit("Beispiel", pl => { pl.AddDimension(-12, 736, 884, 736, 70); pl.AddLabel(250, 300, "Fernsehecke"); });
        if (arch.Contains("bogen")) win.ArchEdit("Beispiel", pl => { pl.North = 30; var g = pl.AddArcWall(860, 100, 860, 600, -150); win.ArchState.Selected = pl.ArcWalls(g)[0].Id; });
        if (arch.Contains("3d")) win.ArchToggle3D();
        win.Show(page);
        if (arch.Contains("foto")) // Foto-Ansicht: echtes Blender (Cycles) im Hintergrund
        {
            win.ArchPhotoToggle(); win.ArchPhotoMode = arch.Contains("raum") ? "raum" : "vogel"; win.ArchPhotoFinal = arch.Contains("fertig");
            var t = win.ArchPhotoRender(); for (var i = 0; i < 6000 && !t.IsCompleted; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(50); }
            win.Show(page);
        }
        if (arch.Contains("nah")) // Nahansicht der 3D-Möbel
        {
            Pump(); var cv = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(win).OfType<CadView>().FirstOrDefault(c => c.Name == "arch-3d");
            if (cv is not null) { cv.Zoom = 2.4; cv.Pitch = 48; cv.Yaw = 25; cv.InvalidateVisual(); }
        }
    }
    if (page == "elektronik" && Environment.GetEnvironmentVariable("TRENDO_EK") is { Length: > 0 } ek) // Schaltung: Bauteil wählen, Simulation laufen lassen
    {
        var circ = Trendo.Core.Elektro.Circuit.From(win.ProgramActive(page)!.Data);
        win.CircuitState.Selected = circ.Parts.FirstOrDefault(x => x.Kind == ek)?.Id;
        for (var k = 0; k < 10; k++) win.CircuitAdvance(0.02);
        if (ek == "pcb") { win.CircuitState.Pcb = true; win.CircuitEdit("Platine", x => { Trendo.Core.Elektro.Pcb.AutoPlace(x); Trendo.Core.Elektro.Pcb.AutoRoute(x); }); }
        win.Show(page);
    }
    if (page == "karten" && Environment.GetEnvironmentVariable("TRENDO_MK") is { Length: > 0 }) // Karte: erste Spur auswählen
    {
        var md = Trendo.Core.Karten.MapDoc.From(win.ProgramActive(page)!.Data); win.MapSelect(md.Tracks.FirstOrDefault()?.Id);
    }
    if (page == "lernen" && Environment.GetEnvironmentVariable("TRENDO_LEARN") is { Length: > 0 } lm) // Karteikarten: Beispielstapel, Modus, aufgedeckt
    {
        win.Learn.Import("Englisch", "Hund;dog\nKatze;cat\nHaus;house\nBaum;tree\nApfel;apple\nBuch;book"); win.LearnMode = lm == "auf" ? "lernen" : lm; win.LearnDeck = "Englisch";
        if (lm == "auf") win.LearnReveal(); else win.Show(page);
    }
    if (page == "sendung" && Environment.GetEnvironmentVariable("TRENDO_BC") is { Length: > 0 } bcMode) // Sendeablauf mit Beispielablauf
    {
        win.Broadcast.Plan.Show = "Abendmagazin"; win.Broadcast.Plan.Start = DateTime.Now.AddMinutes(-3); win.Broadcast.Plan.SlotMinutes = 30;
        foreach (var (t, sec, n) in new[] { ("Begrüßung", 90, "Kamera 1"), ("Nachrichten", 300, "Einspieler"), ("Gast im Studio: Erika Muster", 600, "Kamera 2, Ansteckmikro"), ("Musik", 240, ""), ("Wetter", 120, "Grafik"), ("Verabschiedung", 60, "") }) win.Broadcast.Add(t, sec, n);
        win.BcMode = bcMode; win.Show(page);
    }
    if (page == "bib3d" && Environment.GetEnvironmentVariable("TRENDO_BIB") is { Length: > 0 } bibQ) // 3D-Bibliothek: echte Live-Suche (Internet)
    {
        var parts = bibQ.Split(':'); if (parts.Length > 1) win.BibKind = parts[0]; win.BibQuery = parts[^1];
        var t = win.BibSearch(); for (var i = 0; i < 600 && (!t.IsCompleted); i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(50); }
    }
    if (page == "xr" && Environment.GetEnvironmentVariable("TRENDO_XR") is { Length: > 0 } xrArg) // Modell-Prüfer mit Beispielmodell oder Datei
    {
        win.XrFile = File.Exists(xrArg) ? xrArg : Trendo.Core.XrSample.Write(Path.Combine(root, "beispiel-leseecke.glb")); win.Show(page);
    }
    if (page == "zwilling" && Environment.GetEnvironmentVariable("TRENDO_TWIN") is { Length: > 0 }) // Anlagen-Monitor mit Beispielanlagen
    {
        Trendo.Core.TwinDemo.Seed(win.Twin, DateTime.Now); win.TwinSelect("Kühlraum", "Temperatur");
    }
    if (Environment.GetEnvironmentVariable("TRENDO_RECOVERY_DEMO") == "e4" && page is "baukasten") // T-0716: Wiederherstellen-Karte eines sofort speichernden Programms zeigen (Fahrzeugbuch mit T-0720 entfernt)
    {
        var slot = win.BuilderLink;
        var st = slot.Get()!.AsObject(); st["ort"] = "0";
        st["eingaben"] = new System.Text.Json.Nodes.JsonObject { ["builder-text-0"] = "Willkommen bei uns" };
        var old = new Trendo.Core.Programs.ProgramLink("LINK-BAUKASTEN", page, null, "Meine Seite"); // ohne Sperre: wie nach einem Absturz
        old.Track(st); old.Autosave(Path.Combine(root, "programme", "sicherung"));
        win.Show(page);
    }
    if (page == "ki-bibliothek" && Enum.TryParse<KiKind>(Environment.GetEnvironmentVariable("TRENDO_KIKIND"), out var kind)) win.KiLibraryShow(kind); // Art der KI-Bibliothek
}
else if (shot == "brief")
{
    var us = UserSettings.Load(root);
    us.SetupDone = true; us.Name = "Erika Muster"; us.SenderStreet = "Hauptstraße 1"; us.SenderCity = "10115 Berlin"; us.SenderContact = "erika@example.de";
    us.ProjectsFolder = Path.Combine(root, "projekte"); us.Save(root);
    win.Show("brief");
    var d = win.Letter;
    d.SenderName = "Erika Muster"; d.SenderStreet = "Hauptstraße 1"; d.SenderCity = "10115 Berlin"; d.SenderContact = "erika@example.de";
    d.Place = "Berlin"; d.Recipient = "Fitness AG\nAm Park 2\n50667 Köln";
    d.Subject = "Kündigung der Mitgliedschaft 123"; d.Salutation = "Sehr geehrte Damen und Herren,";
    d.Body = "hiermit kündige ich die Mitgliedschaft 123 zum nächstmöglichen Zeitpunkt.\n\nBitte bestätigen Sie mir den Eingang und das Ende der Mitgliedschaft schriftlich.";
    d.Closing = "Mit freundlichen Grüßen";
    if (Environment.GetEnvironmentVariable("TRENDO_BRIEF_DESIGN") is { Length: > 0 } design) // 0.9.43: Bewerbung mit Design
    {
        d.Recipient = "Zahnarztpraxis Dr. Muster\nLindenweg 5\n10115 Berlin"; d.Subject = "Bewerbung als Zahnmedizinische Fachangestellte";
        d.Body = "mit großem Interesse habe ich Ihre Stellenanzeige gelesen. Als ausgebildete Zahnmedizinische Fachangestellte mit drei Jahren Erfahrung in Prophylaxe und Abrechnung möchte ich Ihr Team verstärken.\n\nÜber eine Einladung zu einem persönlichen Gespräch freue ich mich sehr.";
        win.LetterSetDesign(design, Environment.GetEnvironmentVariable("TRENDO_BRIEF_FARBE") ?? "#1F5FA8", "Zahnmedizinische Fachangestellte");
    }
    win.Show("brief");
    if (win.Windows.Active is { Maximized: false } briefWin) win.Windows.ToggleMaximize(briefWin.Id);
    win.Show("brief");
}
if (Environment.GetEnvironmentVariable("TRENDO_DEMO_CASE") is not null)
{
    var store = new CaseStore(Path.Combine(root, "projekte"), core.Audit);
    var lh = store.SaveLetterhead(new Letterhead("", "", "privat", "Erika Muster", "Hauptstraße 1", "10115 Berlin", "erika@example.de"), Principal.LocalOwner);
    var c = store.Create("Widerspruch Rentenbescheid", "behoerde", Principal.LocalOwner); c.LetterheadId = lh.Id; c.Procedure = "Widerspruchsverfahren"; c.ProcedureConfirmed = true;
    c.Facts.Add(new("Bescheid vom 03.09.2026 liegt vor.", FactKind.Tatsache, "Bescheid")); c.Facts.Add(new("Die Beitragszeiten 2019 fehlen vermutlich.", FactKind.Vermutung));
    c.Timeline.Add(new(new DateTime(2026, 9, 5), "Bescheid erhalten"));
    c.Draft.Recipient = "Deutsche Rentenversicherung\nRuhrstraße 2\n10709 Berlin"; c.Draft.Reference = "R-123/26"; c.Draft.Place = "Berlin";
    c.Draft.Subject = "Widerspruch gegen den Bescheid vom 03.09.2026, Az. R-123/26"; c.Draft.Body = "gegen den oben genannten Bescheid lege ich Widerspruch ein. Nach § 84 SGG ist die Frist gewahrt.\n\n[Sachverhalt]";
    c.Deadlines.AddRange(LetterKit.FindDeadlines("Gegen diesen Bescheid kann innerhalb eines Monats Widerspruch erhoben werden.", "e01", new DateTime(2026, 9, 5)));
    LetterKit.Compose(c, lh); store.Save(c, Principal.LocalOwner);
    win.OpenCase(c); win.Show(args.Length > 3 ? args[3] : "akte");
}
void Pump() { for (var n = 0; n < 8; n++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(20); } }
if (Environment.GetEnvironmentVariable("TRENDO_PAGE_PROMPT") == "1")
{
    core.Projects.Create("seitenprobe", "Seitenprobe");
    win.Show("baukasten");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Titel: Hofseite\nText: Willkommen im Hof";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Baukasten steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
    if (Find<TextBox>("builder-title").Text != "Hofseite")
        throw new InvalidOperationException("Das Formular zeigt „" + Find<TextBox>("builder-title").Text + "“ statt Hofseite.");
}
if (Environment.GetEnvironmentVariable("TRENDO_LEARN_PROMPT") == "1")
{
    core.Projects.Create("lernprobe", "Lernprobe");
    win.Show("lernen");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Stapel: Geografie\nFrage: Hauptstadt von Frankreich\nAntwort: Paris";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Lernen steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_ROOM_PROMPT") == "1")
{
    core.Projects.Create("raumprobe", "Raumprobe");
    win.Show("architektur");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Name: Wohnzimmer\nLaenge: 4\nBreite: 3";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Wohnung steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_MEDIA_PROMPT") == "1")
{
    var project = core.Projects.Create("medienprobe", "Medienprobe");
    var png = Mesh3D.RenderPng(new Scene3D { Name = "Quelle", Parts = [new Part3D { Shape = "cube", Sx = 8, Sy = 8, Sz = 8, Color = "#2F86F6" }] }, "front", 64, 48)
        ?? throw new InvalidOperationException("Keine Bildquelle.");
    var source = core.Projects.ResolveInProject(project.Id, "quelle.png");
    Directory.CreateDirectory(Path.GetDirectoryName(source)!);
    File.WriteAllBytes(source, png);
    win.Show("kreativ-medien");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Datei: quelle.png\nAufgabe: Bild";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 80 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Medien steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-detail").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_GAME_PROMPT") == "1")
{
    core.Projects.Create("spielprobe", "Spielprobe");
    win.Show("spiele");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Vorlage: Schlange\nName: Hofspiel";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Spiel steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_3D_PROMPT") == "1")
{
    core.Projects.Create("modellprobe", "Modellprobe");
    win.Show("3d");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Name: Klotz\nForm: Wuerfel\nBreite: 10\nTiefe: 10\nHoehe: 10\nFarbe: Blau";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("3D steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_SOFTWARE_PROMPT") == "1")
{
    core.Projects.Create("codeprobe", "Codeprobe");
    win.Show("dev");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Vorlage: Webseite\nName: Kerzenladen";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Software steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_BUSINESS_PROMPT") == "1")
{
    core.Projects.Create("ideeprobe", "Ideeprobe");
    win.Show("business");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Name: Kerzen\nProblem: Kerzen riechen im Flur zu schwach und halten nicht lange.\nZielgruppe: Haushalte\nLoesung: Duftkerzen aus Sojawachs mit langer Brenndauer im Glas.\nModell: Shop\nPreis: 20\nKosten: 5\nFix: 100\nMenge: 30\nStunden: 10\nStartgeld: 3000\nMitbewerber: 4\nKoennen: 4";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Geschäftsidee steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_MONEY_PROMPT") == "1")
{
    core.Projects.Create("geldprobe", "Geldprobe");
    win.Show("finanzen");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Verkaeufer: Anna Beispiel\nKaeufer: Bruno Beispiel\nPosition: Beratung | 2 | 10\nPosition: Fahrt | 1 | 5,50\nMwSt: 19\nDatum: 2026-10-22";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Rechnung steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_MAIL_PROMPT") == "1")
{
    core.Projects.Create("postprobe", "Postprobe");
    win.Show("post");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "An: a@b.de\nBetreff: Hallo\nText: Bitte um Rückruf.";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("E-Mail steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-vorschau").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_OFFICE_PROMPT") == "1")
{
    core.Projects.Create("tabellenprobe", "Tabellenprobe");
    win.Show("office");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Zelle: A1=Posten\nZelle: B1=Betrag\nZelle: A2=Papier\nZelle: B2=12,50\nZelle: A3=Stift\nZelle: B3=3,50\nZelle: A4=Summe\nZelle: B4=SUMME(B2:B3)";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Tabelle steht auf " + Find<TextBlock>("auftrag-status").Text + " / " + Find<TextBlock>("auftrag-detail").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_BRIEF_PROMPT") == "1")
{
    core.Projects.Create("briefprobe", "Briefprobe");
    win.Show("brief");
    Pump();
    T Find<T>(string name) where T : Control => win.GetLogicalDescendants().OfType<T>().First(c => c.Name == name);
    Find<TextBox>("auftrag-prompt").Text = "Absender: Anna Beispiel\nStrasse: Beispielweg 1\nOrt: 10115 Berlin\nEmpfaenger: Amt für Beispiel\nMusterstraße 2\n10115 Berlin\nBetreff: Auskunft zu den Unterlagen\nText: bitte senden sie mir die unterlagen zu.\nDatum: 2026-10-22";
    Find<Button>("auftrag-pruefen").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "Plan steht"; i++) Pump();
    Find<Button>("auftrag-los").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    for (var i = 0; i < 40 && Find<TextBlock>("auftrag-status").Text != "QA bestanden"; i++) Pump();
    if (Find<TextBlock>("auftrag-status").Text != "QA bestanden")
        throw new InvalidOperationException("Briefvorschau steht auf " + Find<TextBlock>("auftrag-status").Text);
}
if (Environment.GetEnvironmentVariable("TRENDO_PHONE_AUDIT_ALL") == "1") // jede App auf schmalem und großem Handy prüfen (echte Schrift)
{
    for (var i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); }
    var lines = new List<string>();
    foreach (var app in win.PhoneApps())
    {
        var pg = app.Id.StartsWith("page:") ? app.Id[5..] : win.StudioLaunchPage(app.Id);
        foreach (var pw in new[] { 360, 430 })
        {
            win.PresentPhoneForTests(pg);
            for (var i = 0; i < 3; i++) { Dispatcher.UIThread.RunJobs(); win.PhoneScreen(pw, 780, 1, false); }
            foreach (var b in win.PhoneOverflow(pw).Distinct().Take(5)) lines.Add($"{app.Name} [{pg}] @{pw}: {b}");
        }
    }
    File.WriteAllLines(outPath, lines);
    Console.WriteLine($"OK {lines.Count} Stellen → {outPath}");
    Directory.Delete(root, true);
    return;
}
if (Environment.GetEnvironmentVariable("TRENDO_PHONE") is { Length: > 0 } phoneApp) // Handy-App: genau das Bild, das das Handy bekommt (412 × 780, 2,6-fach)
{
    for (var i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); }
    win.PresentPhoneForTests(phoneApp); // Seitenschlüssel, z. B. „brief“
    for (var i = 0; i < 20; i++) { Dispatcher.UIThread.RunJobs(); win.PhoneScreen(412, 780, 2.6, false); Thread.Sleep(30); }
    File.WriteAllBytes(outPath, win.PhoneScreen(412, 780, double.TryParse(Environment.GetEnvironmentVariable("TRENDO_PHONE_SCALE"), System.Globalization.CultureInfo.InvariantCulture, out var psc) ? psc : 2.6, false)!.Png);
    if (Environment.GetEnvironmentVariable("TRENDO_PHONE_AUDIT") == "1") foreach (var b in win.PhoneOverflow(412)) Console.WriteLine("ÜBERLAUF " + b);
    if (Environment.GetEnvironmentVariable("TRENDO_PHONE_DEBUG") is { Length: > 0 } dbg)
    {
        var surf = win.GetLogicalDescendants().OfType<Control>().First(c => c.Name == "phone-surface");
        var target = Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(surf).OfType<Control>().First(c => c.Name == dbg);
        foreach (var v in Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(target).OfType<Control>())
            Console.WriteLine($"  KIND {v.GetType().Name} {v.Name} {v.Bounds} {(v is TextBlock tt ? tt.Text + " natural=" + MainWindow.NaturalWidth(tt) + " wrap=" + tt.TextWrapping + " trim=" + tt.TextTrimming + " desired=" + tt.DesiredSize : "")}");
        foreach (var v in Avalonia.VisualTree.VisualExtensions.GetSelfAndVisualAncestors(target).OfType<Control>().TakeWhile(c => c != surf))
            Console.WriteLine($"{v.GetType().Name} {v.Name} {v.Bounds} RT={v.RenderTransform} {(v is LayoutTransformControl l ? "LT=" + l.LayoutTransform : "")}");
    }
    Console.WriteLine($"OK {outPath}");
    Directory.Delete(root, true);
    return;
}
for (var i = 0; i < (Environment.GetEnvironmentVariable("TRENDO_TILES") == "1" ? 200 : 40); i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(50); } // Kartenkacheln brauchen etwas länger
// T-0816b: Bilder landen im öffentlichen Repository – der Prüfordner liegt unter dem Benutzerordner, sein Pfad wird im Bild ausgeblendet
{
    var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    var hide = new[] { root, Path.GetFullPath(root), Path.GetFullPath(root).Replace('\\', '/'), profile, profile.Replace('\\', '/') }.Where(p => p.Length > 3).Distinct().OrderByDescending(p => p.Length).ToArray();
    var masked = 0;
    foreach (var v in Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(win).ToList())
    {
        if (v is TextBlock { Text: { } tt } tb && hide.FirstOrDefault(p => tt.Contains(p, StringComparison.OrdinalIgnoreCase)) is { } hp) { tb.Text = tt.Replace(hp, "[Pfad ausgeblendet]", StringComparison.OrdinalIgnoreCase); masked++; }
        else if (v is TextBox { Text: { } bt } tbx && hide.FirstOrDefault(p => bt.Contains(p, StringComparison.OrdinalIgnoreCase)) is { } bp) { tbx.Text = bt.Replace(bp, "[Pfad ausgeblendet]", StringComparison.OrdinalIgnoreCase); masked++; }
    }
    if (masked > 0) { for (var i = 0; i < 5; i++) { Dispatcher.UIThread.RunJobs(); win.UpdateLayout(); } Console.WriteLine($"Pfade ausgeblendet: {masked}"); }
}
var frame = win.CaptureRenderedFrame();
Avalonia.Media.Imaging.Bitmap? composed = null;
if (Environment.GetEnvironmentVariable("TRENDO_MENU_OPEN") is { Length: > 0 } menuKey && frame is not null) // T-0710: Menü der Menüleiste aufgeklappt zeigen (Alt+Buchstabe), Klappliste ins Bild setzen
{
    win.MenuOpenTop(menuKey[0]);
    for (var i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(30); }
    var open = win.ActiveMenuBar()?.GetLogicalDescendants().OfType<MenuItem>().LastOrDefault(m => m.IsSubMenuOpen);
    var item = open?.Items.OfType<MenuItem>().FirstOrDefault();
    if (open is not null && item is not null && TopLevel.GetTopLevel(item) is { } pop && !ReferenceEquals(pop, win))
    {
        frame = win.CaptureRenderedFrame()!;
        var popFrame = pop.CaptureRenderedFrame();
        var at = open.Parent is MenuItem ? open.TranslatePoint(new Point(open.Bounds.Width, 0), win) : open.TranslatePoint(new Point(0, open.Bounds.Height), win);
        var rtb = new Avalonia.Media.Imaging.RenderTargetBitmap(frame.PixelSize, frame.Dpi);
        using (var dc = rtb.CreateDrawingContext())
        {
            dc.DrawImage(frame, new Rect(frame.Size));
            if (popFrame is not null && at is { } a) dc.DrawImage(popFrame, new Rect(a, popFrame.Size));
        }
        composed = rtb;
        Console.WriteLine($"Menü offen: {open.Name} an {at}");
    }
    else if (open is not null && item is not null) { composed = win.CaptureRenderedFrame(); Console.WriteLine("Menü offen (Überlagerung im Fenster): " + open.Name); }
    else Console.WriteLine($"Menü konnte nicht aufgeklappt gezeigt werden: open={open?.Name} item={item?.Name} top={(item is null ? null : TopLevel.GetTopLevel(item)?.GetType().Name)} bar={win.ActiveMenuBar()?.Name}");
}
if (Environment.GetEnvironmentVariable("TRENDO_DUMP") is { Length: > 0 } dump) // Lage benannter Bausteine ausgeben (Layout-Fehlersuche)
    foreach (var c in Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(win).OfType<Control>().Where(c => c.Name is { } n && dump.Split(',').Any(n.StartsWith)))
        Console.WriteLine($"{c.Name}: {c.Bounds} desired={c.DesiredSize} @ {c.TranslatePoint(new Point(0, 0), win)}");
if (composed is not null) composed.Save(outPath); else frame!.Save(outPath);
Console.WriteLine($"OK {outPath}");
foreach (var crash in CrashLog.List(root).Take(1)) Console.Error.WriteLine("ABSTURZ beim Rendern:" + Environment.NewLine + File.ReadAllText(crash));
win.GitHubCancelStart(); win.GitHubCancelInstaller(); // T-0762: gesperrte Dateien freigeben, bevor der Ordner gelöscht wird
Directory.Delete(root, true);
sealed class NoopL : IProcessLauncher { public void Open(string t) { } }

/// <summary>Stumme Tonausgabe für Vorschaubilder.</summary>
sealed class PreviewAudio : IAudioOut
{
    public event Action<double, double>? Progress { add { } remove { } }
    public event Action? Ended { add { } remove { } }
    public void Load(string file) { } public void SetPause(bool pause) { } public void Seek(double seconds) { } public void SetVolume(int percent) { } public void Stop() { } public void Dispose() { }
}
/// <summary>T-0764: Beispiel-Geräteliste für das Bild der Seite „Geräte“ (eine Kamera ohne Treiber, eine Netzwerkkarte).</summary>
sealed class DemoPnp : IProcessRunner
{
    public Task<(int Exit, string Output)> RunAsync(string file, string args, Action<string>? line = null, CancellationToken ct = default) =>
        Task.FromResult((0, "\"Class\",\"FriendlyName\",\"Status\",\"InstanceId\",\"Problem\"\n\"Camera\",\"USB-Kamera\",\"Error\",\"USB\\VID_1\\1\",\"CM_PROB_FAILED_INSTALL\"\n\"Net\",\"Ethernet-Adapter\",\"OK\",\"PCI\\VEN_8086&DEV_1533\\9\",\"CM_PROB_NONE\"\n\"Monitor\",\"Bildschirm\",\"OK\",\"DISPLAY\\X\\1\",\"CM_PROB_NONE\"\n"));
}

/// <summary>T-0821a: Beispieldaten für Speicher aufräumen, Autostart aufräumen und Systemprotokolle – nur Testordner im Render-Ordner und Ersatz-Systeme im Speicher.
/// TRENDO_SYS_DEMO=1 zeigt eingelesene Daten, =plan zusätzlich Plan und Vorschau mit Ja-Knopf.</summary>
static class RenderSysDemo
{
    static void Warte(Task t) { while (!t.IsCompleted) { Dispatcher.UIThread.RunJobs(); Thread.Sleep(10); } t.GetAwaiter().GetResult(); }

    public static void Zeigen(MainWindow win, string page, string root, string modus)
    {
        if (win.ProgramActive(page) is not { } d) return;
        if (page == MainWindow.SpeicherKey)
        {
            var sp = Path.Combine(root, "dateien-test", "speicher"); var o = Path.Combine(sp, "Eigene Dateien");
            void F(string rel, int kb, int tageAlt = 0) { var f = Path.Combine(o, rel); Directory.CreateDirectory(Path.GetDirectoryName(f)!); if (!File.Exists(f)) File.WriteAllBytes(f, new byte[kb * 1024]); if (tageAlt > 0) File.SetLastWriteTimeUtc(f, DateTime.UtcNow.AddDays(-tageAlt)); }
            F(@"Videos\Urlaub Gardasee 2024.mp4", 48_000, 900); F(@"Videos\Geburtstag Oma.mp4", 21_000); F(@"Downloads\Grafiktreiber-Setup.exe", 9_000, 400); F(@"Downloads\Handbuch Waschmaschine.pdf", 2_400);
            F(@"Fotos\2023\Strand.jpg", 6_100); F(@"Fotos\2023\Kopie\Strand.jpg", 6_100); F(@"Fotos\2024\Berge.jpg", 5_300); F(@"Dokumente\Steuer 2023.pdf", 1_800, 800); F(@"Dokumente\Archiv\Steuer 2023.pdf", 1_800, 800);
            F(@"Musik\Hörbuch Kapitel 1.mp3", 14_000, 1200); F(@"Spiele\Speicherstände\stand.sav", 3_000);
            var t = Path.Combine(sp, "temp"); Directory.CreateDirectory(t); var tf = Path.Combine(t, "setup-reste.tmp"); if (!File.Exists(tf)) File.WriteAllBytes(tf, new byte[700 * 1024]); File.SetLastWriteTimeUtc(tf, DateTime.UtcNow.AddDays(-60));
            win.DcEinstellung(d, "gross", "5"); Warte(win.DcEinlesen(d, o));
            if (modus == "plan") { win.DcPlanen(d, Path.Combine(o, @"Fotos\2023\Kopie\Strand.jpg"), "Doppelte Kopie"); win.DcPlanen(d, Path.Combine(o, @"Downloads\Grafiktreiber-Setup.exe"), "Alte Installationsdatei"); win.DcFragen(d); }
        }
        else if (page == MainWindow.AutostartKey)
        {
            MainWindow.AutostartSystemOverride = () => new DemoAutostart();
            Warte(win.AsEinlesen(d));
            var b = MainWindow.AsBuch(d);
            if (b.Eintraege.FirstOrDefault(e => e.Name == "Chat") is { } chat) win.AsWaehle(d, chat.Id);
            if (modus == "plan" && b.Eintraege.FirstOrDefault(e => e.Name == "Chat") is { } c2) { win.AsPlanen(d, c2.Id, true); win.AsFragen(d); }
        }
        else if (page == MainWindow.EreignisKey)
        {
            MainWindow.EreignisQuelleOverride = () => new DemoEreignisse();
            Warte(win.EvEinlesen(d));
        }
        win.Show(page);
    }

    sealed class DemoAutostart : Trendo.Core.Sys.Aufraeumen.IAutostartSystem
    {
        public IReadOnlyList<Trendo.Core.Sys.Aufraeumen.AutostartRoh> Lesen() =>
        [
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QHkcuRun, "Chat", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", "\"C:\\Programme\\Chat\\chat.exe\" --minimiert", @"C:\Programme\Chat\chat.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QHkcuRun, "Cloud-Speicher", @"HKCU\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Programme\Cloud\sync.exe /background", @"C:\Programme\Cloud\sync.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QStartordner, "Notizen.lnk", @"C:\Users\Beispiel\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup\Notizen.lnk", @"C:\Tools\notizen.exe", @"C:\Tools\notizen.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QHklmRun, "Druckerhelfer", @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Programme\Drucker\helfer.exe", @"C:\Programme\Drucker\helfer.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QHklmRun, "Alter Updater", @"HKLM\Software\Microsoft\Windows\CurrentVersion\Run", @"C:\Alt\updater.exe", @"C:\Alt\updater.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QAufgabe, "Wartung Beispiel", @"\Beispiel\Wartung", @"C:\Programme\Wartung\task.exe", @"C:\Programme\Wartung\task.exe", null, true),
            new(Trendo.Core.Sys.Aufraeumen.Autostart.QDienst, "Druckwarteschlange", @"HKLM\SYSTEM\CurrentControlSet\Services\Spooler", @"C:\Windows\System32\spoolsv.exe", @"C:\Windows\System32\spoolsv.exe", null, true),
        ];
        public Trendo.Core.Sys.SignatureInfo Signatur(string datei) => datei.Contains("System32", StringComparison.OrdinalIgnoreCase) ? new(Trendo.Core.Sys.SigState.Gueltig, "Microsoft Windows", "", ViaCatalog: true)
            : datei.Contains("Chat", StringComparison.Ordinal) || datei.Contains("Drucker", StringComparison.Ordinal) || datei.Contains("Cloud", StringComparison.Ordinal) ? new(Trendo.Core.Sys.SigState.Gueltig, "Beispiel Software GmbH", "")
            : new(Trendo.Core.Sys.SigState.Unsigniert, null, "");
        public bool Existiert(string datei) => !datei.StartsWith(@"C:\Alt", StringComparison.Ordinal);
        public byte[]? Freigabe(string bereich, string name) => null;
        public void FreigabeSetzen(string bereich, string name, byte[]? wert) => throw new InvalidOperationException("Render ändert nichts");
    }

    sealed class DemoEreignisse : Trendo.Core.Sys.Aufraeumen.IEreignisQuelle
    {
        static long _n;
        static Trendo.Core.Sys.Aufraeumen.Ereignis E(string p, double tage, int ebene, string quelle, int id, string text) => new()
        { Protokoll = p, Zeit = Trendo.Core.Sys.Aufraeumen.SysZeit.Iso(DateTimeOffset.Now.AddDays(-tage)), Ebene = ebene, Quelle = quelle, Id = id, Text = text, Datensatz = Interlocked.Increment(ref _n) };
        public IReadOnlyList<Trendo.Core.Sys.Aufraeumen.Ereignis> Lesen(string protokoll, DateTimeOffset seit, int max) => protokoll switch
        {
            "System" => [E("System", 0.4, 1, "Microsoft-Windows-Kernel-Power", 41, "Das System wurde neu gestartet, ohne dass es zuvor ordnungsgemäß heruntergefahren wurde."),
                E("System", 1.2, 2, "Microsoft-Windows-WER-SystemErrorReporting", 1001, "Der Computer wurde nach einem schwerwiegenden Fehler neu gestartet. Fehlerprüfcode: 0x0000009f."),
                E("System", 1.5, 2, "Service Control Manager", 7000, "Der Dienst „Beispiel-Update“ wurde aufgrund folgenden Fehlers nicht gestartet: Das System kann die angegebene Datei nicht finden."),
                E("System", 2.1, 3, "Microsoft-Windows-Time-Service", 129, "Die Zeitsynchronisierung hat keine Quelle erreicht."),
                E("System", 2.8, 2, "disk", 7, "Das Gerät \\Device\\Harddisk1\\DR1 hat einen fehlerhaften Block.")],
            "Application" => [E("Application", 0.7, 2, "Application Error", 1000, "Name der fehlerhaften Anwendung: spiel.exe, Version: 1.2.0.0. Ausnahmecode: 0xc0000005."),
                E("Application", 1.9, 2, "Application Hang", 1002, "Das Programm fotos.exe hat nicht mehr reagiert und wurde beendet."),
                E("Application", 2.2, 3, "Microsoft-Windows-Security-SPP", 8198, "Lizenzaktivierung fehlgeschlagen.")],
            "Setup" => [E("Setup", 3.0, 4, "Microsoft-Windows-Servicing", 2, "Das Paket wurde erfolgreich installiert.")],
            _ => [],
        };
        public IReadOnlyList<Trendo.Core.Sys.Aufraeumen.Ereignis> AusDatei(string evtx, int max) => throw new InvalidOperationException("Render liest keine EVTX");
        public string? ExportEvtx(string protokoll, DateTimeOffset seit, string ziel) => throw new InvalidOperationException("Render exportiert nicht");
    }
}
