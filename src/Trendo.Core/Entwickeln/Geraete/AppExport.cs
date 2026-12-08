using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Trendo.Core.Entwickeln.Geraete;

/// <summary>T-0825b: macht aus einem <see cref="AppPlan"/> ein vollständiges Kotlin-Projekt und eine Web-App, die ohne Internet läuft. Versionen geprüft am 08.12.2026 (developer.android.com, gradle.org).</summary>
public static class AppExport
{
    /// <summary>Wahr, wenn der Gradle-Starter diese Fassung ganz geladen und entpackt hat. Erst danach legt er die Datei „….zip.ok“ an.</summary>
    public static bool GradleDa(string heim) { try { var o = Path.Combine(heim, "wrapper", "dists", $"gradle-{Gradle}-bin"); return Directory.Exists(o) && Directory.EnumerateDirectories(o).Any(h => File.Exists(Path.Combine(h, $"gradle-{Gradle}-bin.zip.ok"))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; } }
    public const string Agp = "9.5.3", Gradle = "9.6.0", GradleSumme = "bbaeb2fef8710818cf0e261201dab964c572f92b942812df0c3620d62a529a01", WrapperSumme = "497c8c2a7e5031f6aa847f88104aa80a93532ec32ee17bdb8d1d2f67a194a9c7";
    public const int MinSdk = 26, Sdk = 36;

    static byte[] Roh(string name) { using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Trendo.Core.Geraete." + name) ?? throw new InvalidOperationException($"Der Baustein {name} fehlt in Trendo."); var b = new byte[s.Length]; s.ReadExactly(b); return b; }
    static string Vorlage(string name) => Encoding.UTF8.GetString(Roh(name)).TrimStart('\uFEFF').ReplaceLineEndings("\n");
    static byte[] U(string s) => new UTF8Encoding(false).GetBytes(s.ReplaceLineEndings("\n"));

    // ---------------- Maskieren ----------------

    public static string KotlinText(string s)
    {
        var b = new StringBuilder("\""); foreach (var c in s) b.Append(c switch { '"' => "\\\"", '\\' => "\\\\", '$' => "\\$", '\n' => "\\n", _ => c < ' ' || c == 0x7f || c is >= '\u2028' and <= '\u202e' || char.IsSurrogate(c) ? $"\\u{(int)c:x4}" : c.ToString() }); return b.Append('"').ToString();
    }
    public static string Xml(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
    /// <summary>Text für strings.xml: Android hat eigene Regeln für Anführungszeichen, \ sowie @ und ? am Anfang.</summary>
    public static string AndroidText(string s) { var t = s.ReplaceLineEndings(" ").Trim().Replace("\\", "\\\\").Replace("'", "\\'").Replace("\"", "\\\""); if (t.StartsWith('@') || t.StartsWith('?')) t = "\\" + t; return t.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;"); }
    /// <summary>JSON für eine Skriptdatei: &lt;, &gt;, &amp; und Zeilentrenner sind maskiert.</summary>
    static string Js(JsonNode n) => n.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.Default });
    public static string Markdown(string s) => string.Concat(s.Select(c => "\\`*_{}[]<>#|!".Contains(c) ? "\\" + c : c.ToString()));

    // ---------------- Web-App ----------------

    public static JsonObject WebPlan(AppPlan p) => new()
    {
        ["name"] = p.Name, ["paket"] = p.Paket, ["geraet"] = p.Geraet,
        ["werte"] = new JsonArray([.. p.Werte.Select(w => new JsonObject { ["id"] = w.Id, ["art"] = w.Art, ["start"] = w.Start, ["merken"] = w.Merken })]),
        ["listen"] = new JsonArray([.. p.Listen.Select(l => new JsonObject { ["id"] = l.Id, ["felder"] = new JsonArray([.. l.Felder.Select(f => (JsonNode)f)]), ["merken"] = l.Merken, ["start"] = new JsonArray([.. l.Start.Select(z => new JsonArray([.. z.Select(f => (JsonNode)f)]))]) })]),
        ["bilder"] = new JsonArray([.. p.Bilder.Select(b => new JsonObject { ["id"] = b.Id, ["name"] = b.Name, ["datei"] = $"bild-{b.Id}.jpg" })]),
        ["seiten"] = new JsonArray([.. p.Seiten.Select(s => new JsonObject { ["id"] = s.Id, ["name"] = s.Name, ["wach"] = s.Wach, ["teile"] = new JsonArray([.. s.Teile.Select(t => new JsonObject { ["id"] = t.Id, ["art"] = t.Art, ["text"] = t.Text, ["ziel"] = t.Ziel, ["zahl"] = t.Zahl, ["neben"] = t.Neben, ["haupt"] = t.Haupt })]) })]),
        ["regeln"] = new JsonArray([.. p.Regeln.Select(r => new JsonObject { ["wenn"] = r.Wenn, ["ziel"] = r.Ziel, ["fallsWert"] = r.FallsWert, ["fallsOp"] = r.FallsOp, ["fallsZu"] = r.FallsZu, ["dann"] = new JsonArray([.. r.Dann.Select(t => new JsonObject { ["was"] = t.Was, ["ziel"] = t.Ziel, ["text"] = t.Text })]) })]),
    };

    public static SortedDictionary<string, byte[]> Web(AppPlan p)
    {
        Pruefe(p); if (p.Geraet == "uhr") throw new InvalidOperationException("Uhren haben keinen Browser. Nimm das Kotlin-Projekt."); var tv = p.Geraet == "tv"; var h = AppFarben.Fuer(p, false); var d = AppFarben.Fuer(p, true);
        string Farben(string css, string vorn, AppFarben f) => css.Replace(vorn + "_GRUND", f.Grund).Replace(vorn + "_FLAECHE", f.Flaeche).Replace(vorn + "_TEXT", f.Text).Replace(vorn + "_LEISE", f.Leise).Replace(vorn + "_RAND", f.Rand).Replace(vorn + "_AKZENT", f.Akzent).Replace(vorn + "_AUF", f.AufAkzent);
        var r = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["index.html"] = U(Vorlage("web.html").Replace("KLASSE", tv ? " class=\"tv\"" : "").Replace("FARBE", h.Akzent).Replace("NAME", Xml(p.Name))), ["app.css"] = U(Farben(Farben(Vorlage("web.css"), "HELL", h), "DUNKEL", d)), ["app.js"] = U(Vorlage("web.js")), ["lauf.js"] = U(Vorlage("lauf.js")),
            ["plan.js"] = U("globalThis.PLAN = " + Js(WebPlan(p)) + ";\n"), ["symbol-192.png"] = AppSymbole.Png(p, 192, 192, 0.6), ["symbol-512.png"] = AppSymbole.Png(p, 512, 512, 0.6), ["symbol-maske-512.png"] = AppSymbole.Png(p, 512, 512, 0.45),
            ["manifest.webmanifest"] = U(Js(new JsonObject
            {
                ["name"] = p.Name, ["short_name"] = p.Name, ["id"] = "./?app=" + p.Paket, ["lang"] = "de", ["start_url"] = "./index.html", ["scope"] = "./", ["display"] = tv ? "fullscreen" : "standalone", ["background_color"] = h.Grund, ["theme_color"] = h.Akzent,
                ["icons"] = new JsonArray(new JsonObject { ["src"] = "symbol-192.png", ["sizes"] = "192x192", ["type"] = "image/png" }, new JsonObject { ["src"] = "symbol-512.png", ["sizes"] = "512x512", ["type"] = "image/png" }, new JsonObject { ["src"] = "symbol-maske-512.png", ["sizes"] = "512x512", ["type"] = "image/png", ["purpose"] = "maskable" }),
            }) + "\n"),
        };
        foreach (var b in p.Bilder) r[$"bild-{b.Id}.jpg"] = b.Bytes()!;
        var summe = Convert.ToHexString(SHA256.HashData([.. r.SelectMany(x => SHA256.HashData(x.Value))]))[..12].ToLowerInvariant(); var vorn = p.Paket + "@";
        r["sw.js"] = U(Vorlage("sw.js").Replace("SUMME", vorn + summe).Replace("VORNE", vorn).Replace("DATEILISTE", Js(new JsonArray([.. r.Keys.Select(k => (JsonNode)k)]))));
        r["LIESMICH.txt"] = U($"""
            {p.Name} {p.Version} als Web-App
            {(tv ? "Für Fernseher mit Browser. Bedienung mit dem Steuerkreuz, OK wählt, Zurück geht zurück." : "Für Handy, Tablet und PC.")}

            So kommt sie auf das Gerät:
            1. Lade alle Dateien auf eine eigene Internetseite mit https://.
            2. Öffne die Adresse auf dem Gerät.
            3. Wähle im Browser „Installieren“ oder „Zum Startbildschirm hinzufügen“.
            Danach startet die App auch ohne Internet.

            Zum Ansehen am PC reicht ein Doppelklick auf index.html. Installieren und der Betrieb ohne Internet gehen nur über https://.
            Eingaben bleiben im Browser des Geräts. Die App schickt nichts ins Internet.
            {Herkunft(p)}
            """);
        return r;
    }

    // ---------------- Kotlin-Projekt ----------------

    static void Pruefe(AppPlan p) { if (p.Problem() is { } x) throw new InvalidOperationException(x); }
    static string Herkunft(AppPlan p) => p.Bilder.Count == 0 ? "" : "Bilder: " + string.Join("; ", p.Bilder.Select(b => b.Name + (b.Herkunft == "" ? "" : " (" + b.Herkunft + ")"))).ReplaceLineEndings(" ");

    /// <summary>Plan.kt: gut lesbare Daten. Jede Seite und Regel ist eine eigene Funktion, damit auch große Apps übersetzt werden können.</summary>
    static string PlanKt(AppPlan p)
    {
        string K(string s) => KotlinText(s); string B(bool b) => b ? "true" : "false"; var s = new StringBuilder($"// Inhalt und Regeln der App. Hier änderst du Texte, Knöpfe und Verhalten.\npackage {p.Paket}\n\nconst val GERAET = {K(p.Geraet)}\n\n");
        s.Append(p.Bilder.Count == 0 ? "val BILDER: Map<String, Bild> = emptyMap()\n\n" : "val BILDER: Map<String, Bild> = linkedMapOf(\n" + string.Concat(p.Bilder.Select(b => $"    {K(b.Id)} to Bild({K(b.Name)}, R.drawable.bild_{b.Id}),\n")) + ")\n\n");
        s.Append("val PLAN = Plan(\n    werte = listOf(" + (p.Werte.Count == 0 ? "" : "\n" + string.Concat(p.Werte.Select(w => $"        Wert({K(w.Id)}, {K(w.Art)}, {K(w.Start)}, merken = {B(w.Merken)}),\n")) + "    ") + "),\n    listen = listOf(" + string.Join(", ", p.Listen.Select(l => $"liste_{l.Id}()")) + $"),\n    seiten = listOf({string.Join(", ", p.Seiten.Select(x => $"seite_{x.Id}()"))}),\n    regeln = listOf({string.Join(", ", p.Regeln.Select(x => $"regel_{x.Id}()"))}),\n)\n");
        foreach (var l in p.Listen) s.Append($"\nprivate fun liste_{l.Id}() = Liste({K(l.Id)}, listOf({string.Join(", ", l.Felder.Select(K))}), merken = {B(l.Merken)}, start = listOf(" + (l.Start.Count == 0 ? "" : "\n" + string.Concat(l.Start.Select(z => $"    listOf({string.Join(", ", z.Select(K))}),\n"))) + "))\n");
        foreach (var x in p.Seiten) s.Append($"\nprivate fun seite_{x.Id}() = Seite({K(x.Id)}, {K(x.Name)}, wach = {B(x.Wach)}, teile = listOf(" + (x.Teile.Count == 0 ? "" : "\n" + string.Concat(x.Teile.Select(t => $"    Teil({K(t.Id)}, {K(t.Art)}, {K(t.Text)}{(t.Ziel == "" ? "" : ", ziel = " + K(t.Ziel))}{(t.Zahl == 0 ? "" : $", zahl = {t.Zahl}")}{(t.Neben ? ", neben = true" : "")}{(t.Haupt ? ", haupt = true" : "")}),\n"))) + "))\n");
        foreach (var r in p.Regeln) s.Append($"\n// {Kommentar(p.RegelText(r))}\nprivate fun regel_{r.Id}() = Regel({K(r.Wenn)}, {K(r.Ziel)}, {(r.FallsWert == "" ? "null" : $"Falls({K(r.FallsWert)}, {K(r.FallsOp)}, {K(r.FallsZu)})")}, listOf(\n" + string.Concat(r.Dann.Select(t => $"    Tat({K(t.Was)}{(t.Ziel == "" ? "" : ", ziel = " + K(t.Ziel))}{(t.Text == "" ? "" : ", text = " + K(t.Text))}),\n")) + "))\n");
        return s.ToString();
    }
    static string Kommentar(string s) => new([.. s.Select(c => char.IsControl(c) || c is '\u2028' or '\u2029' or '\\' ? ' ' : c)]);

    /// <summary>Spielt die App einmal nach festem Zufall durch. Der mitgelieferte Test verlangt in Kotlin genau dasselbe Ergebnis.</summary>
    static string TestKt(AppPlan p)
    {
        var (folge, soll) = Probe(p, 7, 40); return $$"""
            package {{p.Paket}}

            import org.junit.Assert.assertEquals
            import org.junit.Test

            /** Bedient die App wie im Trendo-Studio und vergleicht das Ergebnis. Nach eigenen Änderungen an Plan.kt gehört der Sollwert angepasst. */
            class RegelTest {
                @Test
                fun regelnWieImStudio() {
                    val lauf = Lauf(PLAN) { if (it == "heute") "08.12.2026" else "14:05" }
                    for (z in FOLGE.split('\n')) bediene(lauf, z)
                    assertEquals(SOLL, zustand(lauf))
                }

                private fun bediene(lauf: Lauf, zeile: String) {
                    val t = zeile.split('\t')
                    when (t[0]) {
                        "start" -> lauf.starten()
                        "tippen" -> lauf.tippen(t[1])
                        "zeile" -> lauf.zeileTippen(t[1], t[2].toInt())
                        "eingabe" -> lauf.eingabe(t[1], t[2])
                        "takt" -> lauf.takt(t[1].toLong())
                        else -> lauf.zurueck()
                    }
                }

                private fun zustand(lauf: Lauf) = lauf.seite + "\n" + lauf.wirkung.joinToString("\n") + "\n" + PLAN.seiten.flatMap { it.teile }.joinToString("\n") { lauf.fuelle(it.text) } + "\n" + lauf.sichern(1)

                private companion object {
                    const val FOLGE = {{KotlinText(folge)}}
                    const val SOLL = {{KotlinText(soll)}}
                }
            }

            """;
    }
    static readonly string[] Eingaben = ["", "Brot", "12,5", "-3", "0", "abc", "{heute}", "a|b", "99999999", "0,01", "ja", "Ä \\n\"$x\" 😀"];
    /// <summary>Zufällige, aber immer gleiche Bedienfolge und der Zustand danach. Grundlage für den Vergleich von C#, JavaScript und Kotlin.</summary>
    public static (string Folge, string Soll) Probe(AppPlan p, int start, int schritte)
    {
        var w = (uint)start; int Z(int n) { w = w * 1103515245 + 12345; return (int)((w >> 16) % (uint)n); }
        var l = new AppLauf(p, k => k == "heute" ? "08.12.2026" : "14:05"); var f = new List<string> { "start" }; l.Starten();
        for (var i = 0; i < schritte; i++)
        {
            var teile = p.SeiteOf(l.Seite)!.Teile.Where(t => AppFokus.Waehlbar(t.Art)).ToList(); var a = Z(10); var t = teile.Count == 0 ? null : teile[Z(teile.Count)];
            if (t?.Art == "knopf" && a < 8) { f.Add($"tippen\t{t.Id}"); l.Tippen(t.Id); }
            else if (t?.Art == "liste" && a < 8) { var n = Z(Math.Max(1, l.Listen[t.Ziel].Count)); f.Add($"zeile\t{t.Id}\t{n}"); l.ZeileTippen(t.Id, n); }
            else if (t?.Art is "eingabe" or "zahlfeld" or "schalter" && a < 9) { var x = t.Art == "schalter" ? Z(2) == 0 ? "ja" : "nein" : Eingaben[Z(Eingaben.Length)]; f.Add($"eingabe\t{t.Ziel}\t{x}"); l.Eingabe(t.Ziel, x); }
            else if (a == 9) { f.Add("zurueck"); l.Zurueck(); }
            else { var n = 1 + Z(90); f.Add($"takt\t{n}"); l.Takt(n); }
        }
        return (string.Join("\n", f), Zustand(p, l));
    }
    public static string Zustand(AppPlan p, AppLauf l) => l.Seite + "\n" + string.Join("\n", l.Wirkung) + "\n" + string.Join("\n", p.Seiten.SelectMany(s => s.Teile).Select(t => l.Fuelle(t.Text))) + "\n" + l.Sichern(1);

    /// <summary>Rechte der Android-App mit Begründung. Mehr gibt es nicht, auch kein Internet-Recht.</summary>
    public static List<(string Recht, string Warum)> Rechte(AppPlan p) => p.Nutzt("vibrieren") ? [("android.permission.VIBRATE", "Die App vibriert kurz. Android fragt dafür nicht nach.")] : [];

    /// <param name="banner">Bild 320 × 180 für die Startseite des Fernsehers. Ohne eigenes Bild kommt das Symbol auf die App-Farbe.</param>
    public static SortedDictionary<string, byte[]> Kotlin(AppPlan p, byte[]? banner = null)
    {
        Pruefe(p); var r = new SortedDictionary<string, byte[]>(StringComparer.Ordinal); var tv = p.Geraet == "tv"; var uhr = p.Geraet == "uhr"; var quelle = "app/src/main/kotlin/" + p.Paket.Replace('.', '/') + "/"; const string res = "app/src/main/res/";
        var jar = Roh("gradle-wrapper.jar"); if (!Convert.ToHexString(SHA256.HashData(jar)).Equals(WrapperSumme, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Der Gradle-Starter in Trendo ist beschädigt. Das Projekt wurde nicht erstellt.");
        r["gradle/wrapper/gradle-wrapper.jar"] = jar; r["gradlew"] = U(Vorlage("gradlew")); r["gradlew.bat"] = Roh("gradlew.bat");
        r["gradle/wrapper/gradle-wrapper.properties"] = U($"distributionBase=GRADLE_USER_HOME\ndistributionPath=wrapper/dists\ndistributionSha256Sum={GradleSumme}\ndistributionUrl=https\\://services.gradle.org/distributions/gradle-{Gradle}-bin.zip\nnetworkTimeout=10000\nvalidateDistributionUrl=true\nzipStoreBase=GRADLE_USER_HOME\nzipStorePath=wrapper/dists\n");
        r["settings.gradle.kts"] = U("pluginManagement {\n    repositories {\n        google()\n        mavenCentral()\n        gradlePluginPortal()\n    }\n}\ndependencyResolutionManagement {\n    repositoriesMode.set(RepositoriesMode.FAIL_ON_PROJECT_REPOS)\n    repositories {\n        google()\n        mavenCentral()\n    }\n}\nrootProject.name = " + KotlinText(p.Paket.Split('.')[^1]) + "\ninclude(\":app\")\n");
        r["build.gradle.kts"] = U($"plugins {{\n    id(\"com.android.application\") version \"{Agp}\" apply false\n}}\n"); r["gradle.properties"] = U("org.gradle.jvmargs=-Xmx2g -Dfile.encoding=UTF-8\nandroid.useAndroidX=true\n");
        r[".gitignore"] = U(".gradle/\nbuild/\nlocal.properties\n.idea/\n*.iml\n# Schlüssel gehören nie in ein Repository\nkeystore.properties\n*.jks\n*.keystore\n");
        r["keystore.properties.beispiel"] = U("# Kopiere diese Datei als keystore.properties und trag dort deine Werte ein. Gib keystore.properties nie weiter.\nstoreFile=/pfad/zu/deinem/schluessel.jks\nstorePassword=HIER_EINTRAGEN\nkeyAlias=HIER_EINTRAGEN\nkeyPassword=HIER_EINTRAGEN\n");
        r["app/build.gradle.kts"] = U($$"""
            import java.util.Properties

            plugins {
                id("com.android.application")
            }

            // Signatur für den Store: nur wenn keystore.properties da ist. Ohne die Datei entsteht eine Test-App.
            val schluessel = Properties().apply { rootProject.file("keystore.properties").takeIf { it.exists() }?.reader()?.use { load(it) } }

            android {
                namespace = "{{p.Paket}}"
                compileSdk = {{Sdk}}

                defaultConfig {
                    applicationId = "{{p.Paket}}"
                    minSdk = {{MinSdk}}
                    targetSdk = {{Sdk}}
                    versionCode = {{p.Code}}
                    versionName = "{{p.Version}}"
                }
                signingConfigs {
                    if (schluessel.isNotEmpty()) create("release") {
                        storeFile = rootProject.file(schluessel.getProperty("storeFile"))
                        storePassword = schluessel.getProperty("storePassword")
                        keyAlias = schluessel.getProperty("keyAlias")
                        keyPassword = schluessel.getProperty("keyPassword")
                    }
                }
                buildTypes {
                    release {
                        isMinifyEnabled = true
                        isShrinkResources = true
                        proguardFiles(getDefaultProguardFile("proguard-android-optimize.txt"))
                        signingConfig = signingConfigs.findByName("release")
                    }
                }
                compileOptions {
                    sourceCompatibility = JavaVersion.VERSION_17
                    targetCompatibility = JavaVersion.VERSION_17
                }
            }

            dependencies {
                testImplementation("junit:junit:4.13.2")
            }

            """);
        var rechte = string.Concat(Rechte(p).Select(x => $"    <!-- {x.Warum} -->\n    <uses-permission android:name=\"{x.Recht}\" />\n"));
        r["app/src/main/AndroidManifest.xml"] = U("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\">\n" + rechte
            + (tv ? "    <uses-feature android:name=\"android.software.leanback\" android:required=\"true\" />\n    <uses-feature android:name=\"android.hardware.touchscreen\" android:required=\"false\" />\n" : uhr ? "    <uses-feature android:name=\"android.hardware.type.watch\" />\n" : "")
            + $"    <application android:allowBackup=\"false\" android:icon=\"@mipmap/ic_launcher\" android:label=\"@string/app_name\" android:supportsRtl=\"true\" android:theme=\"@style/App\"{(tv ? " android:banner=\"@drawable/banner\"" : "")}{(uhr ? "" : " android:enableOnBackInvokedCallback=\"true\"")}>\n"
            + (uhr ? "        <meta-data android:name=\"com.google.android.wearable.standalone\" android:value=\"true\" />\n" : "")
            + "        <activity android:name=\".MainActivity\" android:exported=\"true\" android:windowSoftInputMode=\"adjustResize\" android:configChanges=\"orientation|screenSize|smallestScreenSize|screenLayout|keyboard|keyboardHidden|navigation|uiMode|density|fontScale|locale|layoutDirection\">\n            <intent-filter>\n                <action android:name=\"android.intent.action.MAIN\" />\n"
            + $"                <category android:name=\"android.intent.category.{(tv ? "LEANBACK_LAUNCHER" : "LAUNCHER")}\" />\n            </intent-filter>\n        </activity>\n    </application>\n</manifest>\n");
        r[quelle + "Plan.kt"] = U(PlanKt(p)); r[quelle + "Lauf.kt"] = U(Vorlage("Lauf.kt").Replace("package PAKET", "package " + p.Paket)); r[quelle.Replace("/main/", "/test/") + "RegelTest.kt"] = U(TestKt(p));
        r[quelle + "MainActivity.kt"] = U(string.Join("\n", Vorlage("MainActivity.kt").Replace("package PAKET", "package " + p.Paket).Split('\n').Where(z => z.IndexOf(" // wenn:", StringComparison.Ordinal) is var i && (i < 0 || p.Nutzt(z[(i + 9)..]))).Select(z => z.IndexOf(" // wenn:", StringComparison.Ordinal) is >= 0 and var i ? z[..i] : z)));
        string Farben(AppFarben f) => "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n" + string.Concat(new[] { ("grund", f.Grund), ("flaeche", f.Flaeche), ("text", f.Text), ("leise", f.Leise), ("rand", f.Rand), ("akzent", f.Akzent), ("auf_akzent", f.AufAkzent) }.Select(x => $"    <color name=\"{x.Item1}\">{x.Item2}</color>\n")) + "</resources>\n";
        string Thema(bool dunkel) => $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources xmlns:tools=\"http://schemas.android.com/tools\">\n    <style name=\"App\" parent=\"@android:style/Theme.Material{(dunkel ? "" : ".Light")}.NoActionBar\">\n        <item name=\"android:colorAccent\">@color/akzent</item>\n        <item name=\"android:windowBackground\">@color/grund</item>\n        <item name=\"android:statusBarColor\">@color/grund</item>\n        <item name=\"android:navigationBarColor\">@color/grund</item>\n        <item name=\"android:windowLightStatusBar\">{(dunkel ? "false" : "true")}</item>\n        <item name=\"android:windowLightNavigationBar\" tools:targetApi=\"27\">{(dunkel ? "false" : "true")}</item>\n{(uhr ? "        <item name=\"android:windowSwipeToDismiss\">false</item>\n" : "")}    </style>\n</resources>\n";
        r[res + "values/farben.xml"] = U(Farben(AppFarben.Fuer(p, false))); r[res + "values/thema.xml"] = U(Thema(tv || uhr)); if (!tv && !uhr) { r[res + "values-night/farben.xml"] = U(Farben(AppFarben.Fuer(p, true))); r[res + "values-night/thema.xml"] = U(Thema(true)); }
        r[res + "values/texte.xml"] = U($"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n    <string name=\"app_name\" formatted=\"false\">{AndroidText(p.Name)}</string>\n    <color name=\"symbol_grund\">{p.Farbe}</color>\n</resources>\n");
        r[res + "drawable/symbol.xml"] = U($"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<vector xmlns:android=\"http://schemas.android.com/apk/res/android\" android:width=\"108dp\" android:height=\"108dp\" android:viewportWidth=\"108\" android:viewportHeight=\"108\">\n    <group android:scaleX=\"2\" android:scaleY=\"2\" android:translateX=\"30\" android:translateY=\"30\">\n        <path android:fillColor=\"{(AppFarben.Kontrast(p.Farbe, "#ffffff") >= 3 ? "#ffffff" : "#141312")}\" android:fillType=\"evenOdd\" android:pathData=\"{AppSymbole.Pfad(p.Symbol)}\" />\n    </group>\n</vector>\n");
        r[res + "mipmap-anydpi/ic_launcher.xml"] = U("<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<adaptive-icon xmlns:android=\"http://schemas.android.com/apk/res/android\">\n    <background android:drawable=\"@color/symbol_grund\" />\n    <foreground android:drawable=\"@drawable/symbol\" />\n    <monochrome android:drawable=\"@drawable/symbol\" />\n</adaptive-icon>\n");
        if (tv) r[res + "drawable-xhdpi/banner.png"] = banner ?? AppSymbole.Png(p, 320, 180, 0.5); foreach (var b in p.Bilder) r[res + $"drawable-nodpi/bild_{b.Id}.jpg"] = b.Bytes()!;
        r["LIESMICH.md"] = U($"""
            # {Markdown(p.Name)} {p.Version}

            Android-Projekt in Kotlin für {(tv ? "Fernseher mit Android TV oder Google TV" : uhr ? "Uhren mit Wear OS" : "Handys und Tablets")} ab Android 8. Die App nutzt nur Android selbst, keine weiteren Bibliotheken.

            ## Bauen

            - **Am PC:** Ordner in Android Studio öffnen und „Run“ drücken. Oder im Ordner `gradlew.bat assembleDebug` (Windows) beziehungsweise `sh gradlew assembleDebug` starten. Nötig sind Java 17 oder neuer und das Android-SDK {Sdk}.
            - **Ohne Android-SDK:** Lade das Projekt in ein eigenes GitHub-Repository. Unter „Actions“ baut der Ablauf „Android“ die App und legt die Test-APK als Download ab.

            **Neue Test-APK über die alte:** Jeder PC und jeder Lauf bei GitHub unterschreibt Test-APKs mit einem eigenen Testschlüssel. Android ersetzt eine App nur, wenn der Schlüssel gleich ist. Meldet das Gerät „App nicht installiert“, musst du die alte Fassung zuerst deinstallieren. Dabei gehen die in der App gespeicherten Daten verloren. Baue Test-APKs darum immer am selben PC. Für echte Nutzer unterschreibst du in Android Studio mit deinem eigenen Schlüssel und hebst ihn gut auf. Er gehört nicht in dieses Projekt.

            Beim ersten Bau lädt Gradle {Gradle} sich selbst und das Android-Gradle-Plugin {Agp} von gradle.org und Google. Die Prüfsumme von Gradle steht in `gradle/wrapper/gradle-wrapper.properties`.

            ## Aufbau

            - `Plan.kt`: Seiten, Texte, Listen und Regeln. Hier änderst du die App.
            - `Lauf.kt`: führt die Regeln aus. `MainActivity.kt`: zeigt die Seiten.
            - `RegelTest.kt`: bedient die App wie im Trendo-Studio und vergleicht das Ergebnis.

            ## Rechte

            {(Rechte(p).Count == 0 ? "Die App braucht keine Rechte." : string.Join("\n", Rechte(p).Select(x => $"- `{x.Recht}`: {x.Warum}")))} Eingaben bleiben auf dem Gerät und werden nicht in die Google-Sicherung übernommen.
            {(p.Regeln.Any(x => x.Wenn == "takt") ? "\nEin laufender Timer rechnet nach dem Wiederöffnen richtig weiter. Solange die App geschlossen ist, meldet sie sich nicht.\n" : "")}
            Gradle-Starter (`gradlew`, `gradlew.bat`, `gradle-wrapper.jar`): Apache-Lizenz 2.0, gradle.org. {Markdown(Herkunft(p))}
            """);
        r["STORE-CHECKLISTE.md"] = U(Checkliste(p)); r[".github/workflows/android.yml"] = U(Ablauf(".", "android"));
        return r;
    }

    /// <summary>GitHub-Ablauf: prüft, testet und baut die Test-APK. Aktionen sind auf feste Stände gesetzt, Rechte nur zum Lesen.</summary>
    public static string Ablauf(string ordner, string name) => $$"""
        name: Android
        on:
          push:
          workflow_dispatch:
        permissions:
          contents: read
        jobs:
          bauen:
            runs-on: ubuntu-latest
            timeout-minutes: 20
            defaults:
              run:
                working-directory: {{ordner}}
            steps:
              - uses: actions/checkout@3d3c42e5aac5ba805825da76410c181273ba90b1 # v7.0.1
                with:
                  persist-credentials: false
              - uses: actions/setup-java@d1374f8ac74474200d16ef8ecee22c7ae7a51880 # v6.3.0
                with:
                  distribution: temurin
                  java-version: '21'
              - run: sh gradlew --no-daemon --console=plain testDebugUnitTest lintDebug assembleDebug
              - uses: actions/upload-artifact@cf430e030ddbb5b0abf93d22962f4752f3646cd9 # v7.0.2
                with:
                  name: {{name}}-test-apk
                  path: {{(ordner == "." ? "" : ordner + "/")}}app/build/outputs/apk/debug/*.apk
                  if-no-files-found: error
                  retention-days: 7

        """;

    public static string Checkliste(AppPlan p) => $"""
        # Vor dem Veröffentlichen im Google Play Store

        Trendo veröffentlicht nichts. Diese Schritte machst du selbst.

        - [ ] App-Kennung prüfen: `{p.Paket}`. Sie lässt sich nach der ersten Veröffentlichung nie mehr ändern.{(p.Paket.StartsWith("app.beispiel.", StringComparison.Ordinal) ? " **Das ist noch das Beispiel, bitte ändern.**" : "")}
        - [ ] Version {p.Version}, Store-Nummer {p.Code}. Die Store-Nummer muss bei jeder neuen Fassung steigen.
        - [ ] Eigenen Schlüssel anlegen: Android Studio, „Build“, „Generate Signed App Bundle“. Schlüssel und Passwort sicher aufbewahren, nie hochladen. Danach `keystore.properties` nach dem Beispiel ausfüllen.
        - [ ] App-Bundle bauen: `gradlew.bat bundleRelease`. Die Datei liegt unter `app/build/outputs/bundle/release`.
        - [ ] Auf einem echten Gerät testen: {(p.Geraet == "tv" ? "jede Seite nur mit der Fernbedienung, Schrift aus drei Metern lesbar" : p.Geraet == "uhr" ? "runde und eckige Uhr, Krone, Wischen nach rechts" : "hell, dunkel, große Schrift, gedreht, Tablet, TalkBack")}.
        - [ ] Entwicklerkonto bei Google Play (einmalige Gebühr, Ausweisprüfung). Neue private Konten brauchen vorher einen geschlossenen Test; die aktuelle Zahl der Tester steht in der Play Console.
        - [ ] Symbol 512 × 512, {(p.Geraet == "tv" ? "Banner 1280 × 720 und Bildschirmfotos vom Fernseher" : p.Geraet == "uhr" ? "quadratische Bildschirmfotos der Uhr" : "Vorstellungsbild 1024 × 500 und mindestens zwei Bildschirmfotos")}, Kurz- und Langbeschreibung.
        - [ ] Datensicherheit: Die App schickt nichts ins Internet und sammelt keine Daten. Eine Datenschutzerklärung mit eigener Adresse verlangt der Store trotzdem.
        - [ ] Altersfreigabe und Zielgruppe ausfüllen. Bei Verkauf an Verbraucher Impressum und Händlerangaben eintragen.
        - [ ] Zielversion: Dieses Projekt zielt auf API {Sdk}. Google Play verlangt seit 31.08.2026 mindestens API {(p.Geraet == "tv" ? "34 für Fernseher" : p.Geraet == "uhr" ? "35 für Uhren" : "36 für Handys")} (Stand 08.12.2026).
        {(p.Bilder.Count > 0 ? "- [ ] Rechte an allen Bildern klären.\n" : "")}
        """;
}
