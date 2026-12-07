using System.Diagnostics;

namespace Trendo.Core;

/// <summary>Wie eine Komponente zum Nutzer kommt.</summary>
public enum DeliveryMode
{
    /// <summary>Im Setup.exe enthalten.</summary>
    Bundled,
    /// <summary>Nach einmaliger Zustimmung automatisch pro Benutzer installiert (winget --scope user, ohne Admin).</summary>
    AutoUser,
    /// <summary>Nach Zustimmung automatisch installiert, Windows fragt jedoch nach Administratorrechten (Herstellerinstaller nur systemweit).</summary>
    AutoElevated,
    /// <summary>Nicht weitergebbar oder kontogebunden – Ein-Klick öffnet den offiziellen Installer/Download.</summary>
    Guided,
    /// <summary>Auf dieser Plattform nicht nötig.</summary>
    NotNeeded,
    /// <summary>Mitgeliefert im Trendo-Vollpaket (T-0222): beim Setup ohne Internet und ohne Admin eingerichtet.</summary>
    Included,
}

public sealed record Component(
    string Id, string Name, string Purpose, string License, DeliveryMode Mode, string Reason,
    string? WingetId = null, int ApproxMb = 0, string? OfficialUrl = null, string[]? Tools = null, string[]? DetectPaths = null,
    string? PostInstall = null, string? PortableZip = null, string? PortableSha256 = null);

/// <summary>Katalog aller Abhängigkeiten (Quelle für Zustimmungsbildschirm, THIRD_PARTY und Tests).</summary>
public static class DependencyCatalog
{
    public const string LocalModel = "qwen2.5:0.5b";
    public const string LargeModel = "qwen2.5:7b"; // Apache-2.0; ersetzt 3B (Qwen Research License, nicht für den Verkauf), Entscheidung E8 vom 13.11.2026

    public static readonly IReadOnlyList<Component> All =
    [
        new("dotnet", ".NET 10 Runtime", "Laufzeit der App", "MIT", DeliveryMode.Bundled, "Self-contained im Setup enthalten"),
        new("avalonia", "Avalonia UI + SkiaSharp + HarfBuzzSharp", "Oberfläche", "MIT / BSD-3-Clause", DeliveryMode.Bundled, "NuGet-Bibliotheken, frei weitergebbar"),
        new("inter", "Schrift Inter", "UI-Schrift", "SIL OFL 1.1", DeliveryMode.Bundled, "Avalonia.Fonts.Inter, frei weitergebbar"),
        new("velopack", "Velopack", "Installer/Updater", "MIT", DeliveryMode.Bundled, "Bestandteil von Setup.exe"),
        new("yamldotnet", "YamlDotNet", "Spezifikation lesen", "MIT", DeliveryMode.Bundled, "NuGet-Bibliothek"),
        new("sqlite", "Microsoft.Data.Sqlite", "Offline-Kartenpakete (MBTiles) lesen", "MIT", DeliveryMode.Bundled, "NuGet-Bibliothek"),
        new("pdfsharp", "PDFsharp 6.2.4", "Trendo PDF – zusammenfügen, teilen, drehen, Passwort, Anmerkungen, Formulare", "MIT", DeliveryMode.Bundled, "NuGet-Bibliothek, letzte MIT-Fassung (ab 6.5 AGPL)"),
        new("wecantspell", "WeCantSpell.Hunspell 7.0.1", "Trendo Text – Rechtschreibprüfung (Wörterbuch aus dem LibreOffice-Paket im Vollpaket)", "MPL 1.1 / GPL 2.0 / LGPL 2.1 (genutzt unter MPL 1.1)", DeliveryMode.Bundled, "NuGet-Bibliothek, unverändert"),
        new("pdftoimage", "PDFtoImage 5.2.1 + PDFium", "Trendo PDF – Seiten anzeigen, Text suchen, Lesezeichen", "MIT / Apache-2.0", DeliveryMode.Bundled, "NuGet-Bibliothek mit PDFium (bblanchon), frei weitergebbar"),
        new("wallpaper", "Hintergrund (KI-generiert) + Trendo-Logo (eigener Entwurf)", "Desktop", "Eigenes Projekt-Asset (KI-generiert)", DeliveryMode.Bundled, "Für Trendo OS erstellt"),
        new("webview2", "Microsoft Edge WebView2", "—", "Microsoft", DeliveryMode.NotNeeded, "Trendo OS nutzt keine Web-Ansichten; nicht erforderlich"),
        new("ollama", "Ollama (lokale KI-Laufzeit)", "Trendo KI Assistent offline", "MIT", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Ollama.Ollama", 1100, "https://ollama.com/download", ["ollama"], [@"%LOCALAPPDATA%\Programs\Ollama\ollama.exe"]),
        new("model", $"KI-Modell Qwen2.5 0.5B ({LocalModel})", "Lokales Sprachmodell", "Apache-2.0", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", null, 400, "https://ollama.com/library/qwen2.5", ["model"], null, $"ollama pull {LocalModel}"),
        new("model-7b", $"KI-Modell Qwen2.5 7B ({LargeModel}, optional)", "Größeres lokales Sprachmodell, besseres Deutsch", "Apache-2.0", DeliveryMode.AutoUser,
            "Gewichte ~4,7 GB, nur nach Zustimmung über Ollama geladen; empfohlen ab 16 GB RAM", null, 4700, "https://ollama.com/library/qwen2.5:7b", ["model-7b"], null, $"ollama pull {LargeModel}"),
        new("git", "Git für Windows", "Web & App Studio, Versionierung", "GPL-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Git.Git", 350, "https://git-scm.com", ["git"], [@"%LOCALAPPDATA%\Programs\Git\cmd\git.exe", @"%ProgramFiles%\Git\cmd\git.exe"]),
        new("gh", "GitHub CLI", "GitHub anbinden – Projekte als Repo hochladen (alle Studios)", "MIT", DeliveryMode.AutoUser, "Nur nach Zustimmung aus der offiziellen Quelle; anmelden macht jeder selbst im Browser",
            "GitHub.cli", 45, "https://cli.github.com", ["gh"], [@"%ProgramFiles%\GitHub CLI\gh.exe", @"%LOCALAPPDATA%\Programs\GitHub CLI\gh.exe"]),
        new("python", "Python 3.13", "Automatisierung, Hilfswerkzeuge", "PSF-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Python.Python.3.13", 120, "https://python.org", ["python"], [@"%LOCALAPPDATA%\Programs\Python\Python313\python.exe", @"%ProgramFiles%\Python313\python.exe"]),
        new("mpv", "mpv Player", "Medien Studio – Wiedergabe", "GPL-2.0-or-later", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "shinchiro.mpv", 60, "https://mpv.io", ["mpv"], [@"%LOCALAPPDATA%\Programs\mpv\mpv.exe", @"%ProgramFiles%\MPV Player\mpv.exe", @"%ProgramFiles%\mpv\mpv.exe"]),
        new("sumatra", "SumatraPDF", "PDF-Ansicht (Basispaket)", "GPL-3.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "SumatraPDF.SumatraPDF", 15, "https://www.sumatrapdfreader.org", ["sumatrapdf"], [@"%LOCALAPPDATA%\SumatraPDF\SumatraPDF.exe", @"%ProgramFiles%\SumatraPDF\SumatraPDF.exe"]),
        new("7zip", "7-Zip", "Archive ZIP/7z (Basispaket)", "LGPL-2.1 + unRAR-Einschränkung", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "7zip.7zip", 6, "https://www.7-zip.org", ["7z"], [@"%ProgramFiles%\7-Zip\7z.exe"]),
        new("libreoffice", "LibreOffice", "Office Studio", "MPL-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "TheDocumentFoundation.LibreOffice", 350, "https://libreoffice.org", ["libreoffice"], [@"%ProgramFiles%\LibreOffice\program\soffice.exe"]),
        new("ffmpeg", "FFmpeg", "Medien-Studio: umwandeln, schneiden, Ton herausholen", "LGPL-2.1-or-later / GPL (Build)", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "Gyan.FFmpeg", 100, "https://ffmpeg.org", ["ffmpeg"], [@"%LOCALAPPDATA%\Microsoft\WinGet\Links\ffmpeg.exe"]),
        new("adb", "Android Platform-Tools (adb)", "Handy per Kabel oder WLAN verbinden", "Apache-2.0", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Google.PlatformTools", 15, "https://developer.android.com/tools/releases/platform-tools", ["adb"],
            [@"%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe", @"%LOCALAPPDATA%\Microsoft\WinGet\Links\adb.exe",
             @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Google.PlatformTools*\platform-tools\adb.exe",
             @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Genymobile.scrcpy*\*\adb.exe",
             "/usr/bin/adb", "/usr/local/bin/adb", "/usr/lib/android-sdk/platform-tools/adb"]),
        new("scrcpy", "scrcpy", "Handy-Bildschirm auf dem PC zeigen", "Apache-2.0", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Genymobile.scrcpy", 10, "https://github.com/Genymobile/scrcpy", ["scrcpy"],
            [@"%LOCALAPPDATA%\Microsoft\WinGet\Links\scrcpy.exe",
             @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Genymobile.scrcpy*\scrcpy.exe",
             @"%LOCALAPPDATA%\Microsoft\WinGet\Packages\Genymobile.scrcpy*\*\scrcpy.exe",
             "/usr/bin/scrcpy", "/usr/local/bin/scrcpy"]),
        new("blender", "Blender", "3D Studio", "GPL-3.0-or-later", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "BlenderFoundation.Blender", 400, "https://blender.org", ["blender"], [@"%ProgramFiles%\Blender Foundation\*\blender.exe"]),
        new("colmap", "COLMAP", "Gegenstände aus Fotos als 3D-Modell rechnen", "BSD-3-Clause", DeliveryMode.Included,
            "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            null, 122, "https://github.com/colmap/colmap/releases/tag/4.2.1", ["colmap"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\colmap\bin\colmap.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\colmap\*\bin\colmap.exe", @"%ProgramFiles%\COLMAP\bin\colmap.exe", "/usr/bin/colmap", "/usr/local/bin/colmap"],
            null, "https://github.com/colmap/colmap/releases/download/4.2.1/colmap-x64-windows-nocuda.zip", "c493d88cb4a43f21afba42cb55bf786e5434a0420e73db0ba1454c5d8b3686ae"),
        new("f3d", "f3d", "3D-Modelle – Vorschaubild jeder 3D-Datei (glTF, OBJ, STL, FBX, USD …)", "BSD-3-Clause", DeliveryMode.AutoUser,
            "Klein und portabel – offizieller Download mit fester Prüfsumme, ohne Admin (Alle Studios, Runde 1)",
            null, 66, "https://github.com/f3d-app/f3d/releases/tag/v4.0.1", ["f3d-console"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\f3d\*\bin\f3d-console.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\f3d\bin\f3d-console.exe", "/usr/bin/f3d", "/usr/local/bin/f3d"], null,
            "https://github.com/f3d-app/f3d/releases/download/v4.0.1/F3D-4.0.1-Windows-x86_64.zip", "7c36b7abc2929dafb7d93fc132354d69dbc1ea05c6bf858e7c70d75676ca56f8"),
        new("typst", "typst", "Texte & Tabellen – Briefe und Rechnungen als PDF setzen", "Apache-2.0", DeliveryMode.AutoUser,
            "Klein und portabel – offizieller Download mit fester Prüfsumme, ohne Admin (Alle Studios, Runde 2)",
            null, 22, "https://github.com/typst/typst/releases/tag/v0.15.1", ["typst"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\typst\*\typst.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\typst\typst.exe", "/usr/bin/typst", "/usr/local/bin/typst"], null,
            "https://github.com/typst/typst/releases/download/v0.15.1/typst-x86_64-pc-windows-msvc.zip", "19ce3551153c2fe7ee9fa2f95208310c8f4d3209fedb699e0333faf8913f6736"),
        new("arduino-cli", "arduino-cli", "Mikrocontroller – Arduino-Programme übersetzen und hochladen", "GPL-3.0", DeliveryMode.AutoUser,
            "Klein und portabel – offizieller Download mit fester Prüfsumme, ohne Admin; getrenntes Programm, liegt Trendo nie bei (T-0823b)",
            null, 20, "https://github.com/arduino/arduino-cli/releases/tag/v1.6.0", ["arduino-cli"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\arduino-cli\*\arduino-cli.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\arduino-cli\arduino-cli.exe", "/usr/bin/arduino-cli", "/usr/local/bin/arduino-cli"], null,
            "https://github.com/arduino/arduino-cli/releases/download/v1.6.0/arduino-cli_1.6.0_Windows_64bit.zip", "2769b9b282ce597db9679d8ec14d726d57004ca4205ef4d7a795bf36b6cdc9d8"),
        new("mediamtx", "mediamtx", "Live streamen – eigener Sendeserver (RTSP/HLS), zuerst nur auf diesem Rechner", "MIT", DeliveryMode.AutoUser,
            "Klein und portabel – offizieller Download mit fester Prüfsumme, ohne Admin (Alle Studios, Runde 2)",
            null, 29, "https://github.com/bluenviron/mediamtx/releases/tag/v1.21.3", ["mediamtx"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\mediamtx\mediamtx.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\mediamtx\*\mediamtx.exe", "/usr/bin/mediamtx", "/usr/local/bin/mediamtx"], null,
            "https://github.com/bluenviron/mediamtx/releases/download/v1.21.3/mediamtx_v1.21.3_windows_amd64.zip", "b2f5246b07cb72961df03b8d5e8cad43dc657bcf3f49a87bb031bdf22721af74"),
        new("streamlink", "streamlink", "TV & Live – Livestreams von Das Erste und arte im Trendo-Player", "BSD-2-Clause", DeliveryMode.AutoUser,
            "Portabel mit eigenem Python – offizieller Download mit fester Prüfsumme, ohne Admin (Alle Studios, Runde 2)",
            null, 85, "https://github.com/streamlink/windows-builds/releases/tag/8.6.3-1", ["streamlink"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\streamlink\*\bin\streamlink.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\streamlink\bin\streamlink.exe", "/usr/bin/streamlink", "/usr/local/bin/streamlink"], null,
            "https://github.com/streamlink/windows-builds/releases/download/8.6.3-1/streamlink-8.6.3-1-py315-x86_64.zip", "3b1f1470d4b135080a8107ca2917379ca3ff5acadbcdc215568b79eea1450497"),
        new("assimp", "assimp", "3D-Modelle – Dateien umwandeln (FBX, DAE, 3DS, OBJ … → GLB)", "BSD-3-Clause", DeliveryMode.AutoUser,
            "Klein – offizieller Download mit fester Prüfsumme, ohne Admin; läuft in eigenem Prozess (Alle Studios, Runde 1)",
            null, 18, "https://github.com/assimp/assimp/releases/tag/v6.0.5", [],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\assimp\Release\assimp-vc143-mt.dll", @"%LOCALAPPDATA%\TrendoWerkzeuge\assimp\*\assimp-vc143-mt.dll", "/usr/lib/x86_64-linux-gnu/libassimp.so.6", "/usr/lib/libassimp.so.6"], null,
            "https://github.com/assimp/assimp/releases/download/v6.0.5/windows-x64-v6.0.5.zip", "1ab3ac83e75e64bf3fb2b67e43c3b8436b49e25a212aa0c65813415a098d7c41"),
        new("gltf-validator", "glTF-Validator (Khronos)", "3D-Modelle ansehen – 3D-Modelle offiziell prüfen (glTF/GLB)", "Apache-2.0", DeliveryMode.AutoUser,
            "Klein – offizieller Download mit fester Prüfsumme, ohne Admin (Alle Studios, Runde 5)",
            null, 3, "https://github.com/KhronosGroup/glTF-Validator/releases/tag/2.0.0-dev.3.10", ["gltf_validator"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\gltf-validator\gltf_validator.exe", @"%LOCALAPPDATA%\TrendoWerkzeuge\gltf-validator\*\gltf_validator.exe", "/usr/bin/gltf_validator", "/usr/local/bin/gltf_validator"], null,
            "https://github.com/KhronosGroup/glTF-Validator/releases/download/2.0.0-dev.3.10/gltf_validator-2.0.0-dev.3.10-win64.zip", "c5068f51205deedc28acc3529ee7e11ee60e853454f673093398eba80142202c"),
        new("meshroom", "Meshroom", "Gegenstände aus Fotos als 3D-Modell rechnen (Alternative)", "MPL-2.0", DeliveryMode.Guided,
            "Kein zuverlässiges winget-Paket. Nur der offizielle Download, danach erkennt Trendo das Programm",
            null, 1500, "https://github.com/alicevision/Meshroom/releases", ["meshroom_batch"],
            [@"%LOCALAPPDATA%\Programs\Meshroom\meshroom_batch.exe", @"%ProgramFiles%\Meshroom\meshroom_batch.exe", "/usr/bin/meshroom_batch", "/usr/local/bin/meshroom_batch"]),
        new("krita", "Krita", "Medien Studio – Grafik", "GPL-3.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "KDE.Krita", 200, "https://krita.org", ["krita"], [@"%ProgramFiles%\Krita (x64)\bin\krita.exe"]),
        new("inkscape", "Inkscape", "Medien Studio – Vektor", "GPL-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "Inkscape.Inkscape", 200, "https://inkscape.org", ["inkscape"], [@"%ProgramFiles%\Inkscape\bin\inkscape.exe"]),
        new("kdenlive", "Kdenlive", "Medien Studio – Video", "GPL-3.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "KDE.Kdenlive", 300, "https://kdenlive.org", ["kdenlive"], [@"%LOCALAPPDATA%\Programs\kdenlive\bin\kdenlive.exe", @"%ProgramFiles%\kdenlive\bin\kdenlive.exe"]),
        new("audacity", "Audacity", "Medien Studio – Audio", "GPL-3.0-or-later", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "Audacity.Audacity", 100, "https://audacityteam.org", ["audacity"], [@"%ProgramFiles%\Audacity\Audacity.exe"]),
        new("qpdf", "qpdf", "Office – PDF zusammenfügen/teilen", "Apache-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", null, 25, "https://github.com/qpdf/qpdf/releases/tag/v12.4.2", ["qpdf"],
            [@"%LOCALAPPDATA%\TrendoWerkzeuge\qpdf\qpdf-*\bin\qpdf.exe", "/usr/bin/qpdf"], null,
            "https://github.com/qpdf/qpdf/releases/download/v12.4.2/qpdf-12.4.2-msvc64.zip", "db87077e683630c1217e0e8f9a20a9749d952ab676e881c3689187763a5de25d"),
        new("tesseract", "Tesseract OCR", "Letter Studio – Texterkennung", "Apache-2.0", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin", "UB-Mannheim.TesseractOCR", 100, "https://github.com/UB-Mannheim/tesseract", ["tesseract"], [@"%ProgramFiles%\Tesseract-OCR\tesseract.exe"]),
        new("vscode", "VSCodium (freie Fassung von VS Code)", "Web & App Studio – Code bearbeiten", "MIT", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "Microsoft.VisualStudioCode", 100, "https://code.visualstudio.com", ["code"], [@"%LOCALAPPDATA%\Programs\Microsoft VS Code\Code.exe", @"%ProgramFiles%\Microsoft VS Code\Code.exe"]),
        new("obs", "OBS Studio", "Sendung & Stream – aufnehmen und streamen", "GPL-2.0-or-later", DeliveryMode.Included, "Mitgeliefert im Trendo-Vollpaket – ohne Internet, ohne Admin",
            "OBSProject.OBSStudio", 150, "https://obsproject.com", ["obs"], [@"%ProgramFiles%\obs-studio\bin\64bit\obs64.exe"]),
        new("unreal", "Unreal Engine", "Game Studio", "Epic EULA (nicht weitergebbar)", DeliveryMode.Guided,
            "Nur über Epic Games Launcher mit Epic-Konto erlaubt – keine automatische Installation", null, 0, "https://www.unrealengine.com/download", ["unreal"], [@"%ProgramFiles%\Epic Games\UE_*\Engine\Binaries\Win64\UnrealEditor.exe"]),
        new("chrome", "Google Chrome (optional)", "Browser", "Google-Lizenz (proprietär)", DeliveryMode.Guided, "Proprietär – nur offizieller Download", null, 0, "https://www.google.com/chrome/"),
        new("claudecode", "Claude Code", "KI-Programmieragent", "Konto/Berechtigung erforderlich", DeliveryMode.Guided, "Kontogebunden – nur offizieller Zugang", null, 0, "https://claude.com/claude-code"),
        new("tor", "Tor Browser", "Recherche (read-only)", "BSD-3-Clause u. a.", DeliveryMode.Guided, "Sicherheits-QA ausstehend – nur offizielle Quelle", null, 0, "https://www.torproject.org/download/"),
        new("chromium", "Chromium", "Browser (Linux-Edition)", "BSD-3-Clause", DeliveryMode.NotNeeded, "Windows: Microsoft Edge ist vorhanden; in der Linux-Edition enthalten"),
    ];

    public static Component Get(string id) => All.First(c => c.Id == id);
}

public interface IProcessRunner
{
    /// <summary>Startet ein Programm und liefert ExitCode + Ausgabe; meldet Fortschrittszeilen.</summary>
    Task<(int Exit, string Output)> RunAsync(string file, string args, Action<string>? line = null, CancellationToken ct = default);
}

public sealed class RealProcessRunner : IProcessRunner
{
    public Task<(int, string)> RunAsync(string file, string args, Action<string>? line = null, CancellationToken ct = default)
        => RunInAsync(file, args, Path.GetTempPath(), line, ct);

    /// <summary>Wie <see cref="RunAsync"/>, aber mit Arbeitsordner. Meshroom findet seine Bibliotheken nur neben der Programmdatei.</summary>
    public async Task<(int, string)> RunInAsync(string file, string args, string? workDir, Action<string>? line = null, CancellationToken ct = default)
    {
        var psi = new ProcessStartInfo(file, args) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = string.IsNullOrEmpty(workDir) ? Path.GetTempPath() : workDir }; // nie im Programmordner: hält sonst Updates auf
        using var p = Process.Start(psi)!;
        var sb = new System.Text.StringBuilder();
        void On(object _, DataReceivedEventArgs e) { if (e.Data is null) return; lock (sb) sb.AppendLine(e.Data); line?.Invoke(e.Data); }
        p.OutputDataReceived += On; p.ErrorDataReceived += On; p.BeginOutputReadLine(); p.BeginErrorReadLine();
        try { await p.WaitForExitAsync(ct); }
        catch (OperationCanceledException) { try { p.Kill(entireProcessTree: true); } catch { } throw; }
        return (p.ExitCode, sb.ToString());
    }
}

/// <summary>Erkennt und installiert Abhängigkeiten. Installation nur nach Zustimmung des Owners, jede Aktion im Audit-Log.</summary>
public sealed class DependencyManager(AuditLog audit, IProcessRunner runner, Func<string, string>? expand = null, Func<string, bool>? fileExists = null)
{
    private readonly Func<string, string> _expand = expand ?? (p => ExpandPath(p, DataLocation.Instance()));

    /// <summary>Korrektur 2 (N-c): Die festen Katalogpfade „%LOCALAPPDATA%\TrendoWerkzeuge\…“ zeigen in einer Prüf-Instanz in deren Werkzeugordner
    /// (<see cref="DataLocation.ToolsRootIn"/>). Ohne Instanz bleibt es genau bei Environment.ExpandEnvironmentVariables.</summary>
    public static string ExpandPath(string path, string? instance)
    {
        const string prefix = @"%LOCALAPPDATA%\TrendoWerkzeuge";
        if (instance is not null && path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && (path.Length == prefix.Length || path[prefix.Length] is '\\' or '/'))
            path = DataLocation.ToolsRootIn(instance) + path[prefix.Length..];
        return Environment.ExpandEnvironmentVariables(path);
    }
    private readonly Func<string, bool> _exists = fileExists ?? FileExistsGlob;
    private readonly bool _customExists = fileExists is not null;
    public string? ConsentFile { get; init; }
    public IProcessRunner Runner { get; set; } = runner;

    public string? ToolsFile { get; init; }
    private Dictionary<string, string> LoadTools() => ToolsFile is not null && File.Exists(ToolsFile)
        ? System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(ToolsFile)) ?? [] : [];
    /// <summary>Gespeicherter (automatisch konfigurierter) Pfad eines bereits vorhandenen Programms.</summary>
    public string? Integrated(string id) => LoadTools().GetValueOrDefault(id);
    public void Integrate(string id, string path)
    {
        if (ToolsFile is null) return;
        var t = LoadTools(); if (t.GetValueOrDefault(id) == path) return;
        t[id] = path; File.WriteAllText(ToolsFile, System.Text.Json.JsonSerializer.Serialize(t, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        audit.Append("app", "deps.integrated", $"{id} → {System.IO.Path.GetFileName(path)}");
    }
    public bool Exists(string p) => _exists(p);
    public string? FileVersion(string p) { try { return System.Diagnostics.FileVersionInfo.GetVersionInfo(p).FileVersion; } catch { return null; } }

    /// <summary>PATH und Registry „App Paths“ (HKCU/HKLM) – findet auch Installationen an ungewöhnlichen Orten.</summary>
    public string? FindOnSystem(Component c)
    {
        if (!StudioTools.Verify.TryGetValue(c.Id, out var v)) return null;
        foreach (var d in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(System.IO.Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        { var f = System.IO.Path.Combine(d, v.Exe); if (_exists(f)) return f; }
        if (OperatingSystem.IsWindows())
            foreach (var hive in new[] { Microsoft.Win32.Registry.CurrentUser, Microsoft.Win32.Registry.LocalMachine })
                if (hive.OpenSubKey($@"Software\Microsoft\Windows\CurrentVersion\App Paths\{v.Exe}")?.GetValue(null) is string p && _exists(p.Trim('"'))) return p.Trim('"');
        return null;
    }

    public bool HasConsent => ConsentFile is not null && File.Exists(ConsentFile);

    public void GiveConsent(Principal by)
    {
        Rbac.Demand(by, Permission.ApproveAction);
        if (ConsentFile is null) throw new InvalidOperationException("Kein Speicherort für Zustimmung");
        File.WriteAllText(ConsentFile, $"Zustimmung Lizenzen {DateTimeOffset.Now:o} durch {by.Name}\n");
        audit.Append(by.Name, "deps.consent", string.Join(",", DependencyCatalog.All.Where(c => c.Mode is DeliveryMode.AutoUser or DeliveryMode.AutoElevated).Select(c => c.Id)));
    }

    public bool IsInstalled(Component c)
    {
        if (c.Mode is DeliveryMode.Bundled or DeliveryMode.NotNeeded) return true;
        if (c.Id == "model") return ModelPresent;
        if (Vollpaket.IncludedPath(ToolsRoot, c.Id) is { } ip && _exists(ip)) return true;
        if (c.Id == "model-7b") return HasModel(DependencyCatalog.LargeModel);
        return Detect(c).Any(p => _exists(_expand(p)));
    }

    /// <summary>Modell vorhanden, wenn Ollama-Manifest existiert (echte Prüfung im Dateisystem).</summary>
    public bool ModelPresent => HasModel(DependencyCatalog.LocalModel);

    public bool HasModel(string model)
    {
        var name = model.Split(':');
        var manifest = Path.Combine(_expand("%USERPROFILE%"), ".ollama", "models", "manifests", "registry.ollama.ai", "library", name[0], name[1]);
        return _exists(manifest) || _exists(Path.Combine(ToolsRoot, "model", "manifests", "registry.ollama.ai", "library", name[0], name[1]));
    }

    /// <summary>Ziel für Portable-Werkzeuge (Benutzerordner, kein Admin) – bewusst außerhalb von %LOCALAPPDATA%\\TrendoOS, das Setup/Rückfall komplett ersetzt.</summary>
    public string ToolsRoot { get; set; } = DataLocation.ToolsRoot();

    /// <summary>Ordner „Programme“ des Vollpakets, falls gefunden (siehe <see cref="Vollpaket.Locate"/>).</summary>
    public string? VollpaketDir { get; set; }
    /// <summary>Vom Host gesetzt: lädt ein Paket des Online-Vollpakets (Paket-Id, Fortschritt) und liefert den Ordner mit manifest.json und Paket – oder null.</summary>
    public Func<string, Action<string>?, CancellationToken, Task<string?>>? FetchVollpaketPackage { get; set; }
    /// <summary>Offline: mitgelieferte Programme nur aus dem Vollpaket, nie aus dem Internet.</summary>
    public bool Offline { get; set; }

    /// <summary>Vom Host gesetzt: sucht das Vollpaket, wenn es beim Einrichten noch nicht bekannt ist. In Tests nie gesetzt.</summary>
    public Func<string?>? LocateVollpaket { get; set; }

    public string? ResolvePath(Component c) => Vollpaket.IncludedPath(ToolsRoot, c.Id) is { } ip && c.Id != "model" && _exists(ip) ? ip : Detect(c).Select(_expand).Where(_exists).Select(p => p.Contains('*') ? ResolveGlob(p) ?? (_customExists ? p : null) : p).FirstOrDefault(p => p is not null);

    /// <summary>Bekannte Orte plus die Ablage von winget im Benutzerordner (Links und Pakete) – dort landen Programme, die ohne Vollpaket
    /// aus der offiziellen Quelle nachgeladen wurden.</summary>
    static IEnumerable<string> Detect(Component c)
    {
        foreach (var p in c.DetectPaths ?? []) yield return p;
        if (c.WingetId is null || c.Tools is null) yield break;
        foreach (var t in c.Tools)
        {
            yield return $@"%LOCALAPPDATA%\Microsoft\WinGet\Links\{t}.exe";
            yield return $@"%LOCALAPPDATA%\Microsoft\WinGet\Packages\{c.WingetId}_*\{t}.exe";
            yield return $@"%LOCALAPPDATA%\Microsoft\WinGet\Packages\{c.WingetId}_*\*\{t}.exe";
        }
    }

    /// <summary>B4 (T-0706): Aktionsname im Freigabe-Tor für „Zusatzprogramm installieren“. Ziel ist die Komponenten-Id.</summary>
    public const string InstallAction = "deps.install";

    /// <summary>B4 (T-0706): Installieren nur mit einer gültigen, einmaligen Freigabe genau dieser Komponente.
    /// Ohne Freigabe, nach Not-Stopp, abgelaufen, schon benutzt oder für ein anderes Ziel: <see cref="ApprovalException"/>, es wird nichts installiert.</summary>
    public Task<bool> InstallApprovedAsync(ApprovalGate gate, string approvalId, Principal by, Component c, Action<string>? progress = null, CancellationToken ct = default) =>
        gate.Execute(approvalId, InstallAction, c.Id, () => InstallAsync(by, c, progress, ct));

    /// <summary>Installiert automatisch (AutoUser/AutoElevated). Guided/Bundled werfen.</summary>
    public async Task<bool> InstallAsync(Principal by, Component c, Action<string>? progress = null, CancellationToken ct = default)
    {
        Rbac.DemandSoftware(by, "deps.install " + c.Id, audit); // T-0764: eigenes Recht „Programme verwalten“, im Protokoll
        if (!HasConsent) throw new InvalidOperationException("Lizenz-Zustimmung fehlt");
        if (c.Mode is not (DeliveryMode.AutoUser or DeliveryMode.AutoElevated or DeliveryMode.Included)) throw new InvalidOperationException($"{c.Name} wird nicht automatisch installiert ({c.Mode})");
        if (IsInstalled(c)) { progress?.Invoke($"{c.Name}: bereits vorhanden – nichts geändert"); return true; }
        audit.Append(by.Name, "deps.install.start", c.Id);
        (int exit, string output) r;
        if (c.Mode == DeliveryMode.Included)
        {
            // Mitgeliefert: aus dem Vollpaket (USB/Ordner) – sonst dasselbe geprüfte Paket aus dem Online-Vollpaket, zuletzt aus der offiziellen Quelle
            var pkg = Vollpaket.Included[c.Id].Package;
            VollpaketDir ??= LocateVollpaket?.Invoke();
            var entry = VollpaketDir is { } dir ? Vollpaket.Load(dir)?.FirstOrDefault(e => e.Id == pkg) : null;
            var srcDir = VollpaketDir;
            string? onlineDir = null;
            if (entry is null && !Offline && FetchVollpaketPackage is { } fetch)
            {
                progress?.Invoke($"{c.Name} wird aus dem Trendo-Vollpaket im Internet geladen …");
                onlineDir = await fetch(pkg, progress, ct);
                if (onlineDir is not null && Vollpaket.Load(onlineDir)?.FirstOrDefault(e => e.Id == pkg) is { } oe)
                {
                    entry = oe; srcDir = onlineDir;
                    audit.Append(by.Name, "deps.install.vollpaket-online", c.Id);
                }
            }
            if (entry is null && c.WingetId is { } wid && !Offline)
            {
                // Ohne Vollpaket (nur die Setup-Datei bekommen): aus der offiziellen Quelle über winget nachladen – nach Zustimmung, mit Protokoll
                progress?.Invoke($"Kein Vollpaket gefunden – {c.Name} wird aus der offiziellen Quelle geladen …");
                audit.Append(by.Name, "deps.install.online", c.Id);
                r = await Runner.RunAsync("winget", $"install --id {wid} -e --silent --accept-package-agreements --accept-source-agreements --disable-interactivity", progress, ct);
                if (r.exit != 0) r = (r.exit, $"{c.Name} ließ sich nicht laden ({r.output.Trim()}). Mit Internet erneut versuchen – oder das Trendo-Vollpaket (Ordner „Programme“) anschließen.");
            }
            else if (entry is null) r = (1, "Vollpaket nicht gefunden – bitte den Trendo-USB-Stick oder den Ordner mit „Programme“ anschließen.");
            else
                try { Vollpaket.InstallPackage(by, srcDir!, entry, ToolsRoot, audit); r = (0, ""); progress?.Invoke($"{c.Name}: aus dem Vollpaket eingerichtet"); }
                catch (Exception e) when (e is InvalidOperationException or IOException or InvalidDataException or UnauthorizedAccessException) { r = (1, e.Message); }
                finally { if (onlineDir is not null) try { File.Delete(Path.Combine(onlineDir, entry.File)); } catch (IOException) { } } // geladenes Paket nicht liegen lassen
            if (r.exit != 0) progress?.Invoke(r.output);
        }
        else if (c.PostInstall is { } cmd)
        {
            var ollama = ResolvePath(DependencyCatalog.Get("ollama")) ?? throw new InvalidOperationException("Ollama fehlt – zuerst Ollama installieren");
            // Modell-Download braucht den lokalen Dienst: falls nicht aktiv, „ollama serve“ starten (nur 127.0.0.1)
            if (!await OllamaUp())
            {
                try { var psi = new System.Diagnostics.ProcessStartInfo(ollama, "serve") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(ollama)! }; Vollpaket.ConfigureOllama(psi, ToolsRoot); System.Diagnostics.Process.Start(psi); audit.Append("app", "ki.runtime_started", "ollama serve"); }
                catch { }
                for (var i = 0; i < 30 && !await OllamaUp(); i++) await Task.Delay(500, ct);
            }
            r = await Runner.RunAsync(ollama, cmd["ollama ".Length..], progress, ct);
        }
        else if (c.PortableZip is { } url && c.PortableSha256 is { } sha)
        {
            // Portable: Download mit Windows-eigenem curl.exe (Core bleibt ohne Netzbibliothek), Prüfsumme fest, Entpacken nur in den Benutzerordner
            var tmp = Path.Combine(Path.GetTempPath(), $"trendo-dl-{c.Id}-{Guid.NewGuid():N}.zip");
            try
            {
                r = await Runner.RunAsync(OperatingSystem.IsWindows() ? "curl.exe" : "curl", $"-L --fail --silent --show-error -o \"{tmp}\" {url}", progress, ct);
                if (r.exit == 0) { global::Trendo.Core.Sys.Software.InstallPortable(by, tmp, sha, ToolsRoot, c.Id, audit); progress?.Invoke($"{c.Name}: Prüfsumme stimmt, entpackt"); }
            }
            catch (InvalidOperationException e) { r = (1, e.Message); progress?.Invoke(e.Message); }
            finally { try { File.Delete(tmp); } catch (IOException) { } }
        }
        else
        {
            // mpv, adb und scrcpy sind portable Pakete. winget lehnt dort „--scope user“ ab und legt sie schon im Benutzerordner ab.
            var scope = c.Mode == DeliveryMode.AutoUser && c.Id is not ("mpv" or "adb" or "scrcpy") ? " --scope user" : "";
            r = await Runner.RunAsync("winget", $"install --id {c.WingetId} -e --silent{scope} --accept-package-agreements --accept-source-agreements --disable-interactivity", progress, ct);
        }
        var ok = r.exit == 0 && IsInstalled(c);
        audit.Append(by.Name, ok ? "deps.install.ok" : "deps.install.fail", $"{c.Id} exit={r.exit}");
        return ok;
    }

    /// <summary>Prüft, ob der lokale Ollama-Dienst antwortet (reiner TCP-Test auf 127.0.0.1:11434).</summary>
    /// <summary>Vom Host gesetzt (App prüft 127.0.0.1:11434); Core selbst hat keine Netz-Abhängigkeit.</summary>
    public Func<Task<bool>> OllamaUp { get; set; } = () => Task.FromResult(true);

    private static string? ResolveGlob(string p)
    {
        if (!p.Contains('*')) return File.Exists(p) ? p : null;
        var parts = p.Split(Path.DirectorySeparatorChar, '/');
        IEnumerable<string> cur = [parts[0] + Path.DirectorySeparatorChar];
        foreach (var part in parts.Skip(1))
            cur = cur.SelectMany(d => !Directory.Exists(d) ? [] : part.Contains('*')
                ? Directory.EnumerateFileSystemEntries(d, part) : [Path.Combine(d, part)]);
        return cur.FirstOrDefault(File.Exists);
    }
    private static bool FileExistsGlob(string p) => ResolveGlob(p) is not null;
}
