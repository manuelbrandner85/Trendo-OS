using System.Globalization;
using System.Text;

namespace Trendo.Core.Entwickeln.Desktop;

/// <summary>T-0825a: aus dem Entwurf ein vollständiges C#-Projekt mit Avalonia. Entwurf, Vorschau und fertiges Programm benutzen dieselbe Laufzeit (Fensterlauf.cs).</summary>
public static class DesktopCode
{
    public const string Eigenes = "Eigenes.cs";
    public const string Muster = """
        using Fensterlauf;

        namespace Programm;

        /// <summary>Eigener Code. Eine Regel mit „Eigenen Code ausführen“ ruft die Methode auf.</summary>
        public static class Eigenes
        {
            public static void Begruessen(Programmlauf p)
            {
                // Wert eines Elements lesen: p.Wert("feld"). Einen Schritt ausführen: p.Tun("setze", "text", "Hallo")
                _ = p.Meldung("Hallo aus dem eigenen Code!");
            }
        }

        """;
    static string Quelle(string n) { using var s = typeof(DesktopCode).Assembly.GetManifestResourceStream("Trendo.Core.Entwickeln." + n) ?? throw new InvalidOperationException(n + " fehlt."); using var r = new StreamReader(s); return r.ReadToEnd().ReplaceLineEndings("\n"); }
    static string T(string t) => EwText.CSharp(t);
    static string B(bool b) => b ? "true" : "false";
    static string Z(int n) => n.ToString(CultureInfo.InvariantCulture);

    /// <summary>Alle Dateien des Projekts. Mit Fehlern in der Prüfung entsteht keins.</summary>
    public static Dictionary<string, string> Dateien(PaBuch b)
    {
        if (Desktopbuch.Pruefen(b).FirstOrDefault(x => x.Fehler) is { } f) throw new InvalidOperationException(f.Text);
        var d = new Dictionary<string, string>
        {
            [b.Kennung + ".csproj"] = $"""
                <Project Sdk="Microsoft.NET.Sdk">
                  <PropertyGroup>
                    <OutputType>WinExe</OutputType>
                    <TargetFramework>{DevTemplates.Tfm}</TargetFramework>
                    <Nullable>enable</Nullable>
                    <ImplicitUsings>enable</ImplicitUsings>
                    <RootNamespace>Programm</RootNamespace>
                    <AssemblyName>{b.Kennung}</AssemblyName>
                    <Version>{b.Version}</Version>
                    <Product>{EwText.MsBuild(b.Name)}</Product>
                    <AssemblyTitle>{EwText.MsBuild(b.Name)}</AssemblyTitle>
                    <Company>{EwText.MsBuild(b.Autor.Trim().Length > 0 ? b.Autor : b.Name)}</Company>
                    <PathMap>$(MSBuildProjectDirectory)=/_/</PathMap>
                  </PropertyGroup>
                  <ItemGroup>
                    <PackageReference Include="Avalonia" Version="{DevTemplates.AvaloniaVersion}" />
                    <PackageReference Include="Avalonia.Desktop" Version="{DevTemplates.AvaloniaVersion}" />
                    <PackageReference Include="Avalonia.Themes.Fluent" Version="{DevTemplates.AvaloniaVersion}" />
                  </ItemGroup>
                </Project>

                """,
            ["Program.cs"] = $$"""
                using Fensterlauf;

                namespace Programm;

                static class Program
                {
                    [STAThread]
                    static int Main(string[] args) => Anwendung.Los(args, {{T(b.Kennung)}}, {{T(b.Thema)}}, {{T(b.Akzent)}}, Bauen);

                    public static Programmlauf Bauen(string? datenordner)
                    {
                        var p = new Programmlauf({{T(b.Name)}}, {{T(b.Akzent)}}, {{T(Desktopbuch.AkzentSchrift(b.Akzent))}}, datenordner);
                {{string.Concat(b.Fenster.Select(x => $"        Fenster_{x.Id}.Bauen(p);\n"))}}        Dialoge.Anschliessen(p);
                        return p;
                    }
                }

                """,
        };
        foreach (var x in b.Fenster) d[$"Fenster_{x.Id}.cs"] = Fenster(b, x);
        if (Desktopbuch.EigenerCode(b)) d[Eigenes] = b.Code.ReplaceLineEndings("\n");
        d["Fensterlauf.cs"] = Quelle("Fensterlauf.cs"); d["Kern.cs"] = Quelle("Kern.cs"); d["Dialoge.cs"] = Quelle("Dialoge.cs"); d[".gitignore"] = "bin/\nobj/\n*.user\n";
        d["README.md"] = $"""
            # {EwText.Markdown(b.Name)}

            Desktop-Programm in C# mit Avalonia, erstellt mit Trendo. Version {b.Version}.

            - Starten: `dotnet run`
            - Fertige EXE bauen: `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true`
            - Fenster kurz prüfen: `dotnet run -- --selbsttest`
            - Daten in einem anderen Ordner: `dotnet run -- --daten Ordner`

            Jedes Fenster steht mit seinen Regeln in einer eigenen Datei `Fenster_….cs`. `Fensterlauf.cs`, `Kern.cs` und `Dialoge.cs` sind die gemeinsame Laufzeit.
            Gemerkte Werte liegen unverschlüsselt in `%LOCALAPPDATA%\{b.Kennung}-daten\daten.json`.

            Fremder Baustein: Avalonia (MIT). Beim ersten Bauen lädt .NET das Paket von nuget.org.

            """.ReplaceLineEndings("\n");
        return d;
    }

    static string Fenster(PaBuch b, PaFenster f)
    {
        var s = new StringBuilder($"using Fensterlauf;\n\nnamespace Programm;\n\nstatic class Fenster_{f.Id}\n{{\n    public static void Bauen(Programmlauf p)\n    {{\n        var f = p.Neu({T(f.Id)}, {T(f.Titel)}, {Z(f.B)}, {Z(f.H)}, {Z(f.MinB)}, {Z(f.MinH)});\n");
        foreach (var m in f.Menue) s.Append($"        f.Menue({T(m.Id)}, {T(m.Gruppe)}, {T(m.Text)}, {T(m.Taste)});\n");
        foreach (var e in f.Elemente)
        {
            s.Append($"        f.Dazu({T(e.Art)}, {T(e.Id)}, {T(e.Text)}, {Z(e.X)}, {Z(e.Y)}, {Z(e.B)}, {Z(e.H)}, {T(e.Anker)}"); void P(string n, string w, bool da) { if (da) s.Append($", {n}: {w}"); }
            P("name", T(e.Name), e.Name.Length > 0); P("hinweis", T(e.Hinweis), e.Hinweis.Length > 0); P("taste", T(e.Taste), e.Taste.Length > 0); P("schrift", Z(e.Schrift), e.Schrift != 14); P("stark", B(e.Stark), e.Stark); P("farbe", T(e.Farbe), e.Farbe.Length > 0); P("eintraege", "[" + string.Join(", ", e.Eintraege.Select(T)) + "]", e.Eintraege.Count > 0); P("merken", B(e.Merken), e.Merken); s.Append(");\n");
        }
        s.Append("        f.Fertig();\n"); var ids = f.Elemente.Select(e => e.Id).Concat(f.Menue.Select(m => m.Id)).Append(f.Id).ToHashSet();
        foreach (var r in b.Regeln.Where(r => ids.Contains(r.Element) && r.Dann.Count > 0))
        {
            s.Append($"\n        p.Wenn({T(r.Element)}, {T(r.Ereignis)}, () => {(r.Bedingung.Length == 0 ? "true" : $"p.Gilt({T(r.Links)}, {T(r.Bedingung)}, {T(r.Rechts)})")}, async () =>\n        {{\n");
            foreach (var x in r.Dann) s.Append(x.Tat == "code" ? $"            Eigenes.{x.Wert}(p);\n" : $"            if (!await p.Tun({T(x.Tat)}, {T(x.Ziel)}, {T(x.Wert)})) return;\n"); if (r.Dann.All(x => x.Tat == "code")) s.Append("            await Task.CompletedTask;\n"); s.Append("        });\n");
        }
        return s.Append("    }\n}\n").ToString();
    }
}

public sealed record PaFehler(string Datei, int Zeile, string Text);
/// <summary>Leere Exe: nicht gebaut, dann stehen die Gründe in Fehler oder Meldung.</summary>
public sealed record PaBau(string Exe, List<PaFehler> Fehler, string Meldung) { public bool Ok => Exe.Length > 0; }

public static class DesktopBau
{
    static readonly Dictionary<string, string?> Netz = new() { ["DOTNET_CLI_UI_LANGUAGE"] = "de", ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["AVALONIA_TELEMETRY_OPTOUT"] = "1", ["DOTNET_SKIP_FIRST_TIME_EXPERIENCE"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1" };
    public static string? Fehlt() => DevBuild.HasDotNetSdk() ? null : "Zum Bauen fehlt das .NET SDK. Installiere es kostenlos von dotnet.microsoft.com/download und starte Trendo neu. Entwurf, Vorschau und Projekt-Export gehen ohne.";

    /// <summary>Schreibt das Projekt in den leeren Ordner und baut es. Dabei läuft nur der Compiler, nie das Programm selbst.</summary>
    public static async Task<PaBau> Bauen(PaBuch b, string ordner, bool paket, CancellationToken ct)
    {
        if (Fehlt() is { } f) throw new InvalidOperationException(f); EwDateien.Ordner(ordner, DesktopCode.Dateien(b)); var aus = Path.Combine(ordner, "ausgabe");
        string[] a = paket ? ["publish", b.Kennung + ".csproj", "-c", "Release", "-r", DevBuild.Rid(), "--self-contained", "true", "-p:PublishSingleFile=true", "-p:IncludeNativeLibrariesForSelfExtract=true", "-p:EnableCompressionInSingleFile=true", "-p:DebugType=none"] : ["build", b.Kennung + ".csproj", "-c", "Release", "-p:DebugType=none"];
        var r = await EwProzess.Lauf(Cli.Find("dotnet")!, [.. a, "-o", aus, "--nologo", "-v", "q", "-nodeReuse:false", "-p:UseSharedCompilation=false"], ordner, TimeSpan.FromMinutes(10), ct, Netz).ConfigureAwait(false);
        if (r.Ok) return new(Path.Combine(aus, b.Kennung + (OperatingSystem.IsWindows() ? ".exe" : "")), [], "");
        var l = DevBuild.Problems(r.Alles, ordner).Where(p => p.Error).Select(p => new PaFehler(Path.GetFileName(p.File), p.Line, p.Message)).Distinct().Take(50).ToList(); return new("", l, r.ZeitUm ? ".NET hat zu lange gebraucht." : l.Count > 0 ? l.Count == 1 ? "Im Code ist ein Fehler." : $"Im Code sind {l.Count} Fehler." : ".NET meldet einen Fehler:\n" + (r.Alles.Length > 1500 ? r.Alles[..1500] + " …" : r.Alles));
    }
    /// <summary>Startet das gebaute Programm sichtbar mit einem eigenen Datenordner und wartet, bis es zu ist.</summary>
    public static Task<EwProzess.Ergebnis> Starten(string exe, string daten, CancellationToken ct, bool selbsttest = false, Action<int>? gestartet = null) { Directory.CreateDirectory(daten); return EwProzess.Lauf(exe, selbsttest ? ["--daten", daten, "--selbsttest"] : ["--daten", daten], daten, selbsttest ? TimeSpan.FromMinutes(1) : TimeSpan.FromHours(12), ct, fenster: true, gestartet: gestartet); }
}

public static class DesktopVorlagen
{
    static PaElement E(string art, string id, string text, int x, int y, int b, int h, string anker = "lo", string name = "", string hinweis = "", string taste = "", int schrift = 14, bool stark = false, bool merken = false, params string[] eintraege) => new() { Art = art, Id = id, Text = text, X = x, Y = y, B = b, H = h, Anker = anker, Name = name, Hinweis = hinweis, Taste = taste, Schrift = schrift, Stark = stark, Merken = merken, Eintraege = [.. eintraege] };
    static void R(PaBuch b, string element, string ereignis, (string L, string Art, string R)? wenn, params (string Tat, string Ziel, string Wert)[] dann) => b.Regeln.Add(new() { Id = "regel" + (b.Regeln.Count + 1).ToString(CultureInfo.InvariantCulture), Element = element, Ereignis = ereignis, Links = wenn?.L ?? "", Bedingung = wenn?.Art ?? "", Rechts = wenn?.R ?? "", Dann = [.. dann.Select(d => new PaSchritt { Tat = d.Tat, Ziel = d.Ziel, Wert = d.Wert })] });
    static PaBuch Neu(string name, params PaFenster[] f) => new() { Name = name, Kennung = EwText.Kennung(name), Autor = "Erika Muster", Fenster = [.. f], AktivSchritt = f[0].Id };

    public static PaBuch Vorlage(string id)
    {
        PaBuch b;
        switch (id)
        {
            case "notizen":
                b = Neu("Notizen",
                    new PaFenster { Id = "haupt", Titel = "Notizen", B = 640, H = 440, MinB = 380, MinH = 260, Menue = [new() { Id = "m_oeffnen", Gruppe = "Datei", Text = "Öffnen …", Taste = "Strg+O" }, new() { Id = "m_speichern", Gruppe = "Datei", Text = "Speichern unter …", Taste = "Strg+S" }, new() { Id = "m_datum", Gruppe = "Einfügen", Text = "Datum und Uhrzeit", Taste = "F5" }, new() { Id = "m_ueber", Gruppe = "Hilfe", Text = "Über Notizen" }], Elemente = [E("textfeld", "notiz", "", 16, 16, 608, 376, "lrou", "Notiz", "Schreib hier los", merken: true), E("text", "stand", "Deine Notiz wird von selbst gemerkt.", 16, 400, 460, 24, "lru", schrift: 13)] },
                    new PaFenster { Id = "ueber", Titel = "Über Notizen", B = 360, H = 180, MinB = 360, MinH = 180, Elemente = [E("text", "titel", "Notizen", 24, 20, 312, 32, schrift: 20, stark: true), E("text", "info", "Ein kleines Programm für schnelle Notizen.", 24, 60, 312, 40), E("knopf", "zu", "Schließen", 224, 124, 112, 34, "ru", taste: "Esc", stark: true)] });
                R(b, "m_oeffnen", "klick", null, ("oeffnen", "notiz", ""), ("setze", "stand", "Datei geöffnet um {uhrzeit}.")); R(b, "m_speichern", "klick", ("{notiz}", "gefuellt", ""), ("sichern", "notiz", "Notiz {datum}"), ("setze", "stand", "Gespeichert um {uhrzeit}.")); R(b, "m_speichern", "klick", ("{notiz}", "leer", ""), ("meldung", "", "Es gibt noch nichts zu speichern.")); R(b, "m_datum", "klick", null, ("anhaengen", "notiz", "{datum} {uhrzeit} "), ("fokus", "notiz", "")); R(b, "m_ueber", "klick", null, ("fenster", "ueber", "")); R(b, "zu", "klick", null, ("schliessen", "ueber", "")); return b;
            case "liste":
                b = Neu("Meine Liste", new PaFenster { Id = "haupt", Titel = "Meine Liste", B = 560, H = 440, MinB = 480, MinH = 320, Elemente = [E("text", "t_suche", "Suchen", 16, 16, 70, 32), E("feld", "suche", "", 92, 16, 452, 32, "lro", "Suchen", "Teil des Namens"), E("liste", "liste", "", 16, 60, 528, 268, "lrou", "Einträge", merken: true, eintraege: ["Äpfel", "Brot", "Milch"]), E("text", "t_neu", "Eintrag", 16, 340, 70, 32, "lu"), E("feld", "eintrag", "", 92, 340, 320, 32, "lru", "Eintrag", "Neuer Eintrag"), E("knopf", "dazu", "Eintragen", 424, 340, 120, 32, "ru", stark: true), E("knopf", "aendern", "Ändern", 16, 392, 100, 32, "lu"), E("knopf", "weg", "Entfernen", 124, 392, 100, 32, "lu", taste: "Strg+Entf"), E("knopf", "sortieren", "Sortieren", 232, 392, 100, 32, "lu"), E("text", "anzahl", "3 Einträge", 432, 392, 112, 32, "ru")] });
                foreach (var (el, er) in new[] { ("dazu", "klick"), ("eintrag", "eingabe") }) R(b, el, er, ("{eintrag}", "gefuellt", ""), ("dazu", "liste", "{eintrag}"), ("leeren", "eintrag", ""), ("leeren", "suche", ""), ("setze", "anzahl", "{liste.anzahl} Einträge"), ("fokus", "eintrag", "")); R(b, "dazu", "klick", ("{eintrag}", "leer", ""), ("meldung", "", "Schreib zuerst etwas in das Feld „Eintrag“."));
                R(b, "suche", "aendert", null, ("suchen", "liste", "{suche}")); R(b, "liste", "aendert", ("{liste}", "gefuellt", ""), ("setze", "eintrag", "{liste}")); foreach (var k in new[] { "aendern", "weg" }) R(b, k, "klick", ("{liste}", "leer", ""), ("meldung", "", "Wähl zuerst einen Eintrag in der Liste."));
                R(b, "aendern", "klick", ("{liste}", "gefuellt", ""), ("aendern", "liste", "{eintrag}"), ("leeren", "suche", "")); R(b, "weg", "klick", ("{liste}", "gefuellt", ""), ("frage", "", "„{liste}“ wirklich entfernen?"), ("entfernen", "liste", ""), ("leeren", "eintrag", ""), ("leeren", "suche", ""), ("setze", "anzahl", "{liste.anzahl} Einträge")); R(b, "sortieren", "klick", null, ("sortieren", "liste", ""), ("leeren", "suche", "")); R(b, "haupt", "start", null, ("setze", "anzahl", "{liste.anzahl} Einträge")); return b;
            case "rechner":
                var f = new PaFenster { Id = "haupt", Titel = "Rechner", B = 320, H = 420, MinB = 320, MinH = 420, Elemente = [E("text", "verlauf", "", 16, 12, 288, 24, "", schrift: 13), E("text", "anzeige", "", 16, 40, 288, 44, "", schrift: 28, stark: true)] }; b = Neu("Rechner", f); string[] t = ["C", "(", ")", "÷", "7", "8", "9", "×", "4", "5", "6", "−", "1", "2", "3", "+", "0", ",", "%", "="];
                for (var i = 0; i < t.Length; i++)
                {
                    var k = "k" + (i + 1).ToString(CultureInfo.InvariantCulture); f.Elemente.Add(E("knopf", k, t[i], 16 + i % 4 * 74, 96 + i / 4 * 52, 66, 44, "", t[i] switch { "C" => "Alles löschen", "÷" => "Geteilt durch", "×" => "Mal", "−" => "Minus", "+" => "Plus", "=" => "Ausrechnen", "," => "Komma", _ => "" }, taste: t[i] switch { "C" => "Esc", "÷" => "/", "×" => "*", "−" => "-", "=" => "Enter", _ => t[i] }, schrift: 18, stark: t[i] == "="));
                    if (t[i] == "C") R(b, k, "klick", null, ("leeren", "anzeige", ""), ("leeren", "verlauf", "")); else if (t[i] == "=") R(b, k, "klick", ("{anzeige}", "gefuellt", ""), ("rechne", "anzeige", "{anzeige}"), ("setze", "verlauf", "Ergebnis"));
                    else if ("÷×−+%".Contains(t[i], StringComparison.Ordinal)) R(b, k, "klick", null, ("anhaengen", "anzeige", t[i]), ("leeren", "verlauf", "")); else { R(b, k, "klick", ("{verlauf}", "leer", ""), ("anhaengen", "anzeige", t[i])); R(b, k, "klick", ("{verlauf}", "gefuellt", ""), ("setze", "anzeige", t[i]), ("leeren", "verlauf", "")); }
                }
                f.Elemente.Add(E("knopf", "rueck", "Letztes Zeichen löschen", 16, 364, 288, 40, "", taste: "Rück")); R(b, "rueck", "klick", null, ("zeichenweg", "anzeige", ""), ("leeren", "verlauf", "")); return b;
            case "bilder":
                b = Neu("Bildbetrachter", new PaFenster { Id = "haupt", Titel = "Bildbetrachter", B = 760, H = 520, MinB = 560, MinH = 320, Elemente = [E("bild", "bild", "", 16, 16, 728, 412, "lrou", "Bild"), E("text", "titel", "Öffne ein Bild. Danach blätterst du durch den Ordner.", 16, 436, 728, 24, "lru"), E("knopf", "oeffnen", "Bild öffnen", 16, 472, 130, 34, "lu", taste: "Strg+O", stark: true), E("knopf", "zurueck", "Zurück", 154, 472, 100, 34, "lu", taste: "Links"), E("knopf", "weiter", "Weiter", 262, 472, 100, 34, "lu", taste: "Rechts"), E("knopf", "groesse", "Originalgröße", 370, 472, 140, 34, "lu", taste: "Strg+1")] });
                foreach (var (k, tat) in new[] { ("oeffnen", "bild"), ("zurueck", "zurueck"), ("weiter", "weiter") }) R(b, k, "klick", null, (tat, "bild", ""), ("setze", "titel", "{bild}")); R(b, "groesse", "klick", ("{groesse}", "gleich", "Originalgröße"), ("groesse", "bild", ""), ("setze", "groesse", "Einpassen")); R(b, "groesse", "klick", ("{groesse}", "gleich", "Einpassen"), ("groesse", "bild", ""), ("setze", "groesse", "Originalgröße")); return b;
            default: b = Neu("Mein Programm", new PaFenster { Id = "haupt", Titel = "Mein Programm" }); b.Autor = ""; return b;
        }
    }
}
