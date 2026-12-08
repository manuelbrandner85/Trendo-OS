using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Diagnostics;
using SkiaSharp;
using Trendo.Core;
using Trendo.Core.Entwickeln.Geraete;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0825b: „Fertigstellen“ der Studios „Android-Apps“ und „TV- &amp; Uhr-Apps“: Angaben für den Store, Rechte, Web-App im echten Browser prüfen, Test-App bauen.
/// Gebaut wird nur, was Trendo selbst aus dem Plan erzeugt. Geladen wird nur nach einem Ja der Person; Claude baut ohne Netz.</summary>
public partial class MainWindow
{
    /// <summary>Android-SDK und Java auf diesem PC. Tests setzen einen Ersatz; abgeschottet sucht Trendo nicht.</summary>
    public Func<(string Sdk, string Java)?>? GappSdkSuche { get; set; }
    /// <summary>Ersatz für den Gradle-Lauf in Tests: Java, Argumente, Projektordner, Ausgabezeilen. Antwort: Ausstiegscode.</summary>
    public Func<string, IReadOnlyList<string>, string, Action<string>, CancellationToken, Task<int>>? GappGradle { get; set; }
    /// <summary>Liegt das passende Gradle schon auf dem PC? Tests setzen einen Ersatz.</summary>
    public Func<bool>? GappGradleDa { get; set; }
    (DateTime Wann, (string, string)? Was) _gaSdk;

    (string Sdk, string Java)? GappSdk()
    {
        if (GappSdkSuche is { } s) return s(); if (_opt.Isolated) return null; if (DateTime.UtcNow - _gaSdk.Wann < TimeSpan.FromSeconds(30)) return _gaSdk.Was;
        static string? E(string n) => Environment.GetEnvironmentVariable(n) is { Length: > 0 } w ? w : null; string P(Environment.SpecialFolder f, params string[] t) => Path.Combine([Environment.GetFolderPath(f), .. t]);
        var sdk = new[] { E("ANDROID_HOME"), E("ANDROID_SDK_ROOT"), P(Environment.SpecialFolder.LocalApplicationData, "Android", "Sdk") }.FirstOrDefault(o => o is not null && Directory.Exists(Path.Combine(o, "platforms")));
        var java = new[] { P(Environment.SpecialFolder.ProgramFiles, "Android", "Android Studio", "jbr"), E("JAVA_HOME") }.Where(o => o is not null).Select(o => Path.Combine(o!, "bin", "java.exe")).Concat((E("PATH") ?? "").Split(Path.PathSeparator).Where(o => o.Length > 0 && Path.IsPathFullyQualified(o)).Select(o => Path.Combine(o, "java.exe"))).FirstOrDefault(File.Exists);
        _gaSdk = (DateTime.UtcNow, sdk is null || java is null ? null : (sdk, java)); return _gaSdk.Was;
    }
    /// <summary>T-0825k: Vorhanden heißt vollständig. Gradle ist ganz entpackt, und mit genau diesen Fassungen ist schon einmal ein Bau fertig geworden. Ein abgebrochener Download zählt nicht.</summary>
    bool GappGradleVorhanden() => GappGradleDa?.Invoke() ?? (EwBuch.Kennt(GappBauteile) && AppExport.GradleDa(Environment.GetEnvironmentVariable("GRADLE_USER_HOME") is { Length: > 0 } h ? h : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".gradle")));
    static string GappBauteile => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes($"android-bauteile {AppExport.Gradle} {AppExport.Agp}")));

    /// <summary>Alle Dateien des Kotlin-Projekts. Für den Fernseher gehört ein Banner mit dem Namen dazu.</summary>
    public static SortedDictionary<string, byte[]> GappKotlin(AppPlan p) => AppExport.Kotlin(p, p.Geraet == "tv" ? GappBanner(p) : null);
    static byte[] GappBanner(AppPlan p)
    {
        using var b = new SKBitmap(new SKImageInfo(320, 180, SKColorType.Rgba8888, SKAlphaType.Opaque)); using var c = new SKCanvas(b); c.Clear(SKColor.Parse(p.Farbe)); using var s = SKBitmap.Decode(AppSymbole.Png(p, 96, 96, 0.8)); c.DrawBitmap(s, 112, 18);
        using var typ = SKTypeface.FromFamilyName("Segoe UI", SKFontStyle.Bold); using var f = new SKFont(typ, 30); while (f.Size > 12 && f.MeasureText(p.Name) > 288) f.Size -= 1; using var farbe = new SKPaint { IsAntialias = true, Color = SKColor.Parse(AppFarben.Kontrast(p.Farbe, "#ffffff") >= 3 ? "#ffffff" : "#141312") };
        c.DrawText(p.Name, 160, 152, SKTextAlign.Center, f, farbe); c.Flush(); using var e = b.Encode(SKEncodedImageFormat.Png, 100); return e.ToArray();
    }

    // ---------------- Web-App im Browser ----------------

    /// <summary>Öffnet die Web-App unsichtbar mit leerem Profil, schaltet den Server ab und lädt neu. Läuft sie dann noch, geht sie wirklich ohne Internet.</summary>
    public Task GappWebPruefen(ProgramDocument d) => GappWebPruefen(d, GappVon(d));
    Task GappWebPruefen(ProgramDocument d, GappArt g, AppPlan? frei = null)
    {
        if (!DarfAusfuehrenStill("geraete.browser", out var warum)) throw new InvalidOperationException(warum); var p = frei ?? GappPlan(d); if (p.Geraet == "uhr") throw new InvalidOperationException("Uhren haben keinen Browser für Web-Apps. Probier die App hier im Studio aus."); if (p.Problem() is { } x) throw new InvalidOperationException(x);
        GappS(d).Modus = 4; if (frei is null && GappFragen(d, p, "web", false)) return Task.CompletedTask;
        return DdArbeit(d, g.Key, "Die Web-App läuft gerade unsichtbar im Browser.", async ct =>
        {
            var o = DdZwischen(); try
            {
                await Task.Run(() => { foreach (var (n, b) in AppExport.Web(p)) { var f = Path.Combine(o, n.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, b); } }, ct); var fehler = new List<string>();
                var (gut, browser, w) = await WebsitePreview.PlayAsync(o, [
                    new("until", "globalThis.lauf && document.getElementById('app').children.length > 0", 8000), new("eval", "navigator.serviceWorker.ready.then(() => { window.__bereit = 1; }); window.__alt = 1", 0), new("until", "window.__bereit", 10000), new("install", "", 0),
                    new("stop", "", 0), new("eval", "location.reload()", 0), new("until", "!window.__alt && globalThis.lauf && document.getElementById('app').children.length > 0", 10000)], p.Geraet == "tv" ? 960 : 412, p.Geraet == "tv" ? 540 : 915, fehler, 60, ct);
                if (!gut) throw new InvalidOperationException(browser); var offline = w[^1] == "true"; var start = w[0] == "true"; var install = w[3];
                var m = !start ? "Die Web-App startet im Browser nicht." : !offline ? "Die Web-App startet, läuft ohne Verbindung aber nicht weiter." : fehler.Count > 0 ? "Die Web-App läuft, meldet aber einen Fehler: " + fehler[0] : $"Geprüft in {(browser.StartsWith("msedge", StringComparison.OrdinalIgnoreCase) ? "Edge" : "Chrome")}: Die Web-App startet und läuft ohne Verbindung weiter." + (install == "" ? " Sie lässt sich installieren." : " Ob sie sich installieren lässt, konnte der Browser hier nicht bestätigen (" + install + ").");
                GappS(d).Geprueft = m; return m;
            }
            finally { DdWeg(o); }
        }, offen: true);
    }

    // ---------------- Test-App (APK) ----------------

    public const string GappOhneSdk = "Auf diesem PC fehlt das Android-SDK. Nächster Schritt: „Kotlin-Projekt (ZIP)“ exportieren und bei GitHub hochladen, dort baut der mitgelieferte Ablauf die APK. Eine neue Test-APK von dort ersetzt die alte eventuell nicht, und beim Deinstallieren gehen die Daten der App verloren. Die Anleitung liegt im Projekt.";
    void GappApk(ProgramDocument d, GappArt g)
    {
        if (!DarfAusfuehrenStill("geraete.apk", out var warum)) throw new InvalidOperationException(warum); GappS(d).Modus = 4; if (GappSdk() is null) { _progMsg[g.Key] = GappOhneSdk; return; } var p = GappPlan(d); if (p.Problem() is { } x) throw new InvalidOperationException(x);
        var laden = !GappGradleVorhanden(); if (GappFragen(d, p, "apk", laden)) return; GappBauen(d, g, p, !KiActing || laden);
    }
    public void GappApk(ProgramDocument d) => GappApk(d, GappVon(d));
    /// <summary>Antwort auf die Frage vor dem ersten Bau. Nur die Person.</summary>
    public void GappFrage(ProgramDocument d, bool ja)
    {
        var g = GappVon(d); if (NurPersonSperre(g.Key, "Frage vor dem Start beantworten")) return; EwErwachsen(); var v = GappS(d); if (v.Frage is not { } f) return; v.Frage = null; if (!ja) return;
        var p = GappPlan(d); if (EwStand(d) is var jetzt && jetzt != f.Stand) { v.Frage = (f.Was, jetzt); _progMsg[g.Key] = "Die App hat sich seit der Frage geändert. Sieh sie dir noch einmal an und bestätige dann."; return; }
        EwNeu(d); EwVertraut(d); if (f.Was == "web") _ = GappWebPruefen(d, g, p); else if (GappSdk() is null) _progMsg[g.Key] = GappOhneSdk; else GappBauen(d, g, p, true);
    }
    /// <summary>Wahr, wenn vor dem Start erst die Person gefragt wird: Das Projekt ist fremd (<see cref="EwVertraut"/>), oder Gradle muss laden. Claude lädt bei eigenen Projekten selbst (Nutzerentscheidung vom 08.12.2026), bei fremden bekommt es eine Absage.</summary>
    bool GappFragen(ProgramDocument d, AppPlan p, string was, bool laden)
    {
        var stand = EwStand(d); var fremd = !EwVertraut(d); if (!fremd && (!laden || KiActing)) return false;
        if (KiActing) throw new InvalidOperationException("Dieses Projekt kam aus einer Datei. Bauen und prüfen startet beim ersten Mal nur die Person selbst.");
        GappS(d).Frage = (was, stand); return true;
    }

    /// <summary>Baut genau den übergebenen, schon geprüften Stand, nicht das Dokument.</summary>
    void GappBauen(ProgramDocument d, GappArt g, AppPlan p, bool netz)
    {
        var (sdk, java) = GappSdk()!.Value; var ziel = WorkFolder(g.Key == AndroidKey ? "Android-Apps" : "TV- und Uhr-Apps"); var titel = DevStudio.SafeName(d.Title); GappS(d).Apk = null;
        _ = DdArbeit(d, g.Key, netz && !GappGradleVorhanden() ? $"Trendo baut die Test-App. Gradle {AppExport.Gradle} lädt dazu sich selbst und die Android-Bauteile aus dem Internet, zusammen mehrere hundert MB." : "Trendo baut die Test-App. Das kann einige Minuten dauern.", async ct =>
        {
            var o = DdZwischen(); try
            {
                await Task.Run(() => { foreach (var (n, b) in GappKotlin(p)) { var f = Path.Combine(o, n.Replace('/', Path.DirectorySeparatorChar)); Directory.CreateDirectory(Path.GetDirectoryName(f)!); File.WriteAllBytes(f, b); } }, ct);
                List<string> args = ["-classpath", Path.Combine(o, "gradle", "wrapper", "gradle-wrapper.jar"), "org.gradle.wrapper.GradleWrapperMain", "testDebugUnitTest", "assembleDebug", "--no-daemon", "--console=plain", "-Pandroid.overridePathCheck=true"]; if (!netz) args.AddRange(["--offline", "-Pandroid.builder.sdkDownload=false"]);
                var zeilen = new List<string>(); var zeigen = DdZeilen(g.Key, GappZeile); void Zeile(string z) { zeigen(z); lock (zeilen) { zeilen.Add(z); if (zeilen.Count > 400) zeilen.RemoveAt(0); } } int code;
                if (GappGradle is { } ersatz) code = await ersatz(java, args, o, Zeile, ct);
                else { using var job = new ProcessJob(); code = (await Cli.RunStreamAsync(java, args, o, Zeile, ct, 45 * 60_000, id => { using var q = Process.GetProcessById(id); job.Add(q); }, new Dictionary<string, string> { ["ANDROID_HOME"] = sdk })).Exit; }
                ct.ThrowIfCancellationRequested(); if (code != 0) { string t; lock (zeilen) t = GappBauFehler(zeilen, o); return "Die Test-App ließ sich nicht bauen: " + t; }
                var apk = Directory.EnumerateFiles(Path.Combine(o, "app", "build", "outputs", "apk", "debug"), "*.apk").FirstOrDefault() ?? throw new InvalidOperationException("Gradle war fertig, aber es liegt keine APK da.");
                Directory.CreateDirectory(ziel); var f = Path.Combine(ziel, titel + " – Test-App.apk"); for (var n = 2; File.Exists(f); n++) f = Path.Combine(ziel, $"{titel} – Test-App {n}.apk"); File.Copy(apk, f); GappS(d).Apk = Path.GetFileName(f); EwBuch.Merken(GappBauteile);
                return $"Fertig: „{Path.GetFileName(f)}“ liegt im Ordner „{Path.GetFileName(ziel)}“. Sie ist nur zum Testen unterschrieben. Ersetzt sie eine ältere Test-App nicht, kam die von einem anderen PC oder von GitHub. Beim Deinstallieren gehen deren Daten verloren.";
            }
            finally { DdWeg(o); }
        }, offen: true);
    }
    /// <summary>Aus der Ausgabe von Gradle nur, was es lädt oder gerade baut.</summary>
    static string? GappZeile(string z) { z = z.Trim(); var m = System.Text.RegularExpressions.Regex.Match(z, @"^(Download(?:ing)?|> Task|Preparing ""Install|Installing)\s+([^""]{1,200})", System.Text.RegularExpressions.RegexOptions.NonBacktracking); return !m.Success ? null : m.Groups[1].Value switch { "> Task" => "Schritt " + PgText(m.Groups[2].Value.Split(' ')[0], 80), "Download" or "Downloading" => "Lädt " + PgText(m.Groups[2].Value.Split(' ')[0].Split('/')[^1], 80), _ => "Lädt " + PgText(m.Groups[2].Value.Split(" in ")[0], 80) }; }
    /// <summary>Die Zeile, die den Fehler erklärt, ohne Pfade dieses PCs.</summary>
    public static string GappBauFehler(IReadOnlyList<string> zeilen, string ordner)
    {
        if (zeilen.Any(z => z.Contains("licences have not been accepted", StringComparison.OrdinalIgnoreCase) || z.Contains("licenses have not been accepted", StringComparison.OrdinalIgnoreCase))) return "Die Lizenz des Android-SDK ist noch nicht angenommen. Das machst nur du selbst: Öffne in Android Studio den SDK Manager und nimm sie dort an.";
        var i = zeilen.ToList().FindIndex(z => z.StartsWith("* What went wrong", StringComparison.Ordinal)); var t = zeilen.FirstOrDefault(z => z.StartsWith("e: ", StringComparison.Ordinal)) ?? (i >= 0 ? string.Join(" ", zeilen.Skip(i + 1).Take(2)) : zeilen.LastOrDefault(z => z.Trim().Length > 0)) ?? "Gradle hat keinen Grund genannt.";
        t = t.Replace(ordner, "Projekt", StringComparison.OrdinalIgnoreCase).Replace(ordner.Replace('\\', '/'), "Projekt", StringComparison.OrdinalIgnoreCase); return PgText(System.Text.RegularExpressions.Regex.Replace(t, @"(?:file:/+)?[A-Za-z]:[\\/][^\s'""]+", "(Pfad)"), 300);
    }

    // ---------------- Ansicht „Fertigstellen“ ----------------

    Control GappFertigView(ProgramDocument d, GappArt g, AppPlan p)
    {
        var v = GappS(d); var l = new StackPanel { Spacing = 2 }; void F(string n, string w) => GappAppFeld(d, n, w); l.Children.Add(H("Angaben zur App", Schrift.Zwischentitel));
        var bild = new Image { Source = new Avalonia.Media.Imaging.Bitmap(new MemoryStream(AppSymbole.Png(p, 192, 192, 0.6))), Width = 72, Height = 72, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Avalonia.Thickness(0, Raster.A8) }; AutomationProperties.SetName(bild, "Symbol der App"); l.Children.Add(bild);
        l.Children.Add(GappF(g, "a-name", "Name unter dem Symbol", p.Name, w => F("name", w), 280)); l.Children.Add(new WrapPanel { Children = { GappWahl(g, "a-symbol", "Symbol", AppSymbole.Alle.Select(s => (s.Id, s.Name)), p.Symbol, w => F("symbol", w)), GappF(g, "a-farbe", "Farbe", p.Farbe, w => F("farbe", w), 110) } });
        l.Children.Add(GappF(g, "a-paket", "App-Kennung, zum Beispiel de.muster.einkauf", p.Paket, w => F("paket", w), 280)); l.Children.Add(new WrapPanel { Children = { GappF(g, "a-version", "Version", p.Version, w => F("version", w), 110), GappF(g, "a-code", "Nummer für den Store", $"{p.Code}", w => F("code", w), 130) } }); l.Children.Add(P("Die Nummer für den Store steigt bei jeder neuen Fassung um mindestens 1.", Muted));

        var r = new StackPanel { Spacing = 4 };
        if (v.Frage is { } fr)
        {
            var fremd = !EwVertraut(d); var laden = fr.Was == "apk" && !GappGradleVorhanden();
            r.Children.Add(GeldKarte(new StackPanel { Spacing = Raster.A8, Children = { P((fremd ? "Dieses Projekt kam aus einer Datei. Starte es nur, wenn du weißt, woher es stammt. " : "") + (laden ? $"Beim ersten Bau lädt Gradle {AppExport.Gradle} sich selbst und die Android-Bauteile aus dem Internet, zusammen mehrere hundert MB. Die Prüfsumme von Gradle ist im Projekt hinterlegt. Jetzt laden und bauen?" : fr.Was == "web" ? "Jetzt im Browser prüfen?" : "Jetzt bauen?"), Text), new WrapPanel { Children = { GappKnopf(g, "bau-ja", fr.Was == "web" ? "Prüfen" : laden ? "Laden und bauen" : "Bauen", () => GappFrage(d, true)), GappKnopf(g, "bau-nein", "Nicht jetzt", () => GappFrage(d, false)) } } } }, g.Px + "-frage"));
        }
        r.Children.Add(H("Rechte", Schrift.Zwischentitel)); var re = AppExport.Rechte(p); if (re.Count == 0) r.Children.Add(GtZeile(g.Px + "-recht-0", "Die App braucht keine Rechte. Sie schickt nichts ins Internet, Daten bleiben auf dem Gerät.", true)); for (var i = 0; i < re.Count; i++) r.Children.Add(GtZeile($"{g.Px}-recht-{i}", $"{re[i].Recht.Split('.')[^1]}: {re[i].Warum}", true));
        r.Children.Add(H("Prüfung", Schrift.Zwischentitel)); var hi = p.Hinweise(); if (hi.Count == 0) r.Children.Add(GtZeile(g.Px + "-hinweis-0", "Jeder Knopf macht etwas, jede Seite ist erreichbar.", true)); for (var i = 0; i < Math.Min(8, hi.Count); i++) r.Children.Add(GtZeile($"{g.Px}-hinweis-{i}", hi[i], false));
        if (p.Paket.StartsWith("app.beispiel.", StringComparison.Ordinal)) r.Children.Add(GtZeile(g.Px + "-paket", "Die App-Kennung ist noch das Beispiel. Vor dem Veröffentlichen ändern, danach geht es nie mehr.", null));
        if (p.Bilder.Count > 0) r.Children.Add(GtZeile(g.Px + "-bilder", p.Bilder.All(b => b.Herkunft.Trim() != "") ? "Bei allen Bildern steht die Herkunft." : "Bei einem Bild fehlt die Herkunft.", p.Bilder.All(b => b.Herkunft.Trim() != "")));
        r.Children.Add(H("Weitergeben", Schrift.Zwischentitel));
        if (p.Geraet != "uhr") r.Children.Add(GtZeile(g.Px + "-web", v.Geprueft ?? (p.Geraet == "tv" ? "Web-App: läuft im Browser des Fernsehers, auch ohne Verbindung." : "Web-App: auf eine Seite mit https legen, im Browser öffnen, „Installieren“ wählen. Läuft auch ohne Verbindung."), v.Geprueft is null ? null : v.Geprueft.StartsWith("Geprüft", StringComparison.Ordinal)));
        r.Children.Add(GtZeile(g.Px + "-apk-stand", v.Apk is { } apk ? $"Test-App gebaut: {apk}" : GappSdk() is not null ? "Das Android-SDK ist da. „Test-App bauen (APK)“ macht daraus eine installierbare Datei." : GappOhneSdk, v.Apk is null ? null : true)); r.Children.Add(P("Trendo veröffentlicht nichts. Der Schlüssel für den Store entsteht in Android Studio und bleibt bei dir. Die Schritte stehen in der Store-Checkliste.", Muted));
        var gr = new Grid { ColumnDefinitions = new("330,8,*") }; var a = PgKarte(PgRollen(l), 0); var b2 = PgKarte(PgRollen(r), 2); a.Padding = b2.Padding = new Avalonia.Thickness(Raster.A16, Raster.A12); gr.Children.Add(a); gr.Children.Add(b2); return gr;
    }
}
