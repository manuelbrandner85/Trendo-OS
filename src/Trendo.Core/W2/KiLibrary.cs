namespace Trendo.Core;

/// <summary>Arten von KI in der KI-Bibliothek (Vorgabe 2026-10-26: „chat ki, bild ki, video ki, sound, musik ki … alles schön kategorisiert“).</summary>
public enum KiKind { Chat, Denken, Code, BildVerstehen, Uebersetzen, Wissen, BildErzeugen, BildVerbessern, Video, SpracheZuText, TextZuSprache, Musik, Modell3D, Geraeusche }

/// <summary>Womit Trendo ein Modell ausführt. Jede Laufzeit ist ein freies Programm, das Trendo selbst in „TrendoWerkzeuge“ einrichtet.</summary>
public enum KiRuntime { Ollama, StableDiffusionCpp, WhisperCpp, Piper, RealEsrgan, Python, AceStep, Uv, TripoSR, MMAudio, MusikAnalyse, Spuren, VideoPruefung, Stimme, PluginHost, Noten, Ifc, ScanNetz, Objekte, Dokumente }

/// <summary>Eine Laufzeit: offizielles GitHub-Projekt mit fest gewählter Veröffentlichung (Tag, Datei, SHA-256, Größe), Hauptprogramm im ZIP.
/// Ollama und Python kommen aus dem Vollpaket (<see cref="Tag"/> leer).</summary>
public sealed record KiRuntimeInfo(KiRuntime Id, string Name, string Repo, string License, string WhatItDoes, string Tag, string Asset, string Sha256, long Bytes, string Exe, string? Url = null)
{
    public bool FromVollpaket => Tag.Length == 0;
    /// <summary>GitHub-Veröffentlichung, oder die im offiziellen README des Projekts verlinkte Adresse (<see cref="Url"/>).</summary>
    public string DownloadUrl => Url ?? $"https://github.com/{Repo}/releases/download/{Tag}/{Asset}";
    /// <summary>7z-Pakete entpackt Trendo mit dem mitgelieferten 7-Zip, ZIP selbst.</summary>
    public bool Is7z => Asset.EndsWith(".7z", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Eine herunterladbare Datei eines Modells (offizielle Quelle, Größe in Bytes laut Anbieter).
/// T-0739 (X-05): <paramref name="Sha256"/> ist die feste Prüfsumme aus offizieller Quelle, <paramref name="ShaSource"/> sagt woher.
/// Ohne bekannte Summe bleibt beides leer – Trendo zeigt das ehrlich als „ohne Prüfsumme“ und rät nichts.</summary>
public sealed record KiFile(string Url, string FileName, long Bytes, string? Sha256 = null, string? ShaSource = null)
{
    public bool HasSha => Sha256 is { Length: 64 };
}

/// <summary>Ein Modell der KI-Bibliothek. Bei Ollama ist <see cref="Tag"/> der Name in der Ollama-Bibliothek, sonst steckt der Download in <see cref="Files"/>.</summary>
public sealed record KiLibraryModel(string Id, KiKind Kind, KiRuntime Runtime, string Name, string Tag, double SizeGb, int MinRamGb, string License,
    string GoodFor, string HowTo, IReadOnlyList<KiFile> Files, bool Ready = true, KiImageGen? Image = null)
{
    /// <summary>Freie Lizenz ohne Zusatzbedingungen: Trendo darf ohne eigene Lizenz-Rückfrage laden (sonst zeigt Trendo die Bedingungen vorher).</summary>
    public bool OpenLicense => License is "Apache-2.0" or "MIT" or "CC0-1.0" or "BSD-3-Clause";
    public long Bytes => Files.Count > 0 ? Files.Sum(f => f.Bytes) : (long)(SizeGb * (1L << 30));

    /// <summary>T-0739 (X-05): Wie die geladenen Dateien geprüft werden – ehrlich je Modell. <c>Fixed</c> = jede Datei hat eine feste SHA-256 im Katalog.</summary>
    public (bool Fixed, string Text) Checksum =>
        Runtime == KiRuntime.Ollama ? (false, "Prüfsumme: Ollama kontrolliert jede Schicht selbst (SHA-256 der Ollama-Bibliothek)")
        : Files.Count > 0 && Files.All(f => f.HasSha) ? (true, "Prüfsumme: SHA-256 je Datei fest im Katalog")
        : Files.Count > 0 ? (false, Files.Any(f => f.HasSha) ? "teilweise ohne Prüfsumme – nur Größe wird geprüft" : "ohne Prüfsumme – nur Größe wird geprüft")
        : KiLibrary.RuntimeInfo(Runtime).Sha256.Length == 64 ? (true, "Prüfsumme: Programmpaket mit fester SHA-256")
        : (false, "ohne Prüfsumme – lädt seine Modelle beim ersten Start selbst");
}

/// <summary>T-0790: Wie stable-diffusion.cpp ein Bildmodell lädt. <c>SingleFile</c> = alles in einer Datei (<c>-m</c>, SD/SDXL Turbo);
/// <c>Flux2</c> = Diffusionsmodell, Text-Encoder (Qwen3) und VAE getrennt (<c>--diffusion-model</c>, <c>--llm</c>, <c>--vae</c>) – Reihenfolge in <see cref="KiLibraryModel.Files"/>.</summary>
public enum KiImageLayout { SingleFile, Flux2 }

/// <summary>T-0790: Startdaten eines Bildmodells aus dem Katalog – statt <c>m.Id == "sdxl-turbo"</c>-Abfragen an jeder Stelle.
/// <paramref name="Size"/> ist die Grundgröße (Fläche Size²), <paramref name="Auto"/> sagt, ob Trendo das Modell selbst wählen darf;
/// <paramref name="LicenseNotice"/> steht beim Einrichten und Erzeugen sichtbar da (Stability-Modelle).</summary>
public sealed record KiImageGen(KiImageLayout Layout, int Steps, int Size, double Cfg, bool Auto, bool OffloadToCpu = false, string? LicenseNotice = null);

/// <summary>KI-Bibliothek: kostenlose Modelle nach Arten sortiert, jeweils mit Laufzeit, Lizenz, Größe, Speicherbedarf und Bedienhinweis.
/// Alle Adressen sind offizielle Quellen (Ollama-Bibliothek, Hugging Face der Hersteller, GitHub der Projekte), geprüft am 26.10.2026.</summary>
public static class KiLibrary
{
    public static readonly IReadOnlyDictionary<KiKind, (string Name, string Icon, string Description)> Kinds = new Dictionary<KiKind, (string, string, string)>
    {
        [KiKind.Chat] = ("Chat & Schreiben", "chat", "Fragen stellen, Texte schreiben, zusammenfassen und umformulieren."),
        [KiKind.Denken] = ("Nachdenken & Rechnen", "brain", "Löst knifflige Aufgaben Schritt für Schritt: Mathe, Logik, Planung."),
        [KiKind.Code] = ("Programmieren", "code", "Schreibt, erklärt und repariert Code in vielen Sprachen."),
        [KiKind.BildVerstehen] = ("Bilder verstehen", "eye", "Beschreibt Fotos, liest Schilder und Diagramme, beantwortet Fragen zum Bild."),
        [KiKind.Uebersetzen] = ("Übersetzen", "translate", "Übersetzt Texte zwischen vielen Sprachen, auf deinem PC."),
        [KiKind.Wissen] = ("Wissen & Suche", "book", "Macht deine Dokumente durchsuchbar nach Bedeutung, nicht nur nach Wörtern."),
        [KiKind.BildErzeugen] = ("Bilder erzeugen", "image", "Malt Bilder aus einer Beschreibung, z. B. „Leuchtturm bei Sonnenuntergang“."),
        [KiKind.BildVerbessern] = ("Bilder verbessern", "sparkles", "Vergrößert Fotos ohne Unschärfe (4-fach) und frischt alte Bilder auf."),
        [KiKind.Video] = ("Videos erzeugen", "video", "Erzeugt kurze Videoclips aus einer Beschreibung. Braucht eine starke Grafikkarte."),
        [KiKind.SpracheZuText] = ("Sprache zu Text", "microphone", "Schreibt Gesprochenes mit: Diktate, Interviews, Videos mit Untertiteln."),
        [KiKind.TextZuSprache] = ("Vorlesen", "speaker", "Liest Texte mit natürlicher deutscher Stimme vor und speichert sie als Audiodatei."),
        [KiKind.Musik] = ("Musik", "music", "Komponiert Musikstücke aus einer Beschreibung und Liedtext."),
        [KiKind.Modell3D] = ("3D aus Bild", "cube", "Macht aus einem Foto eines Gegenstands ein 3D-Modell (GLB) – zum Weiterbearbeiten im 3D-Studio und in Blender."),
        [KiKind.Geraeusche] = ("Geräusche & Effekte", "speaker", "Erzeugt Geräusche aus einer Beschreibung („Regen auf einem Blechdach“) oder passend zu einem Video."),
    };

    public static readonly IReadOnlyList<KiRuntimeInfo> Runtimes =
    [
        new(KiRuntime.Ollama, "Ollama", "ollama/ollama", "MIT", "Führt Sprach- und Bildverstehens-Modelle aus.", "", "", "", 0, "ollama/ollama.exe"),
        new(KiRuntime.StableDiffusionCpp, "stable-diffusion.cpp", "leejet/stable-diffusion.cpp", "MIT", "Erzeugt Bilder und Videos aus Text, mit Grafikkarte (Vulkan) oder Prozessor.",
            "master-1015-e41fbcf", "sd-master-e41fbcf-bin-win-vulkan-x64.zip", "259ceeb62f1069190d24c85ea1c4549d2d61deb0ef712510dbe98d79ce93a38b", 29_744_345, "sd-cli.exe"),
        new(KiRuntime.WhisperCpp, "whisper.cpp", "ggml-org/whisper.cpp", "MIT", "Wandelt Sprache in Text, offline.",
            "b5454", "whisper-bin-x64.zip", "6ba69e3482d7826214f90a6a9c84ca07782aec1e1d0c6a7c30c994fd5d816ccb", 8_928_640, "Release/whisper-cli.exe"),
        new(KiRuntime.Piper, "Piper", "rhasspy/piper", "MIT", "Liest Text mit natürlichen Stimmen vor, offline und schnell.",
            "2023.11.14-2", "piper_windows_amd64.zip", "f3c58906402b24f3a96d92145f58acba6d86c9b5db896d207f78dc80811efcea", 22_477_236, "piper/piper.exe"),
        new(KiRuntime.RealEsrgan, "Real-ESRGAN (ncnn)", "xinntao/Real-ESRGAN", "BSD-3-Clause", "Vergrößert Bilder 4-fach mit KI, Modelle sind enthalten.",
            "v0.2.5.0", "realesrgan-ncnn-vulkan-20220424-windows.zip", "abc02804e17982a3be33675e4d471e91ea374e65b70167abc09e31acb412802d", 45_474_481, "realesrgan-ncnn-vulkan.exe"),
        new(KiRuntime.Python, "Python", "python/cpython", "PSF-2.0", "Laufzeit für große Modelle wie Musik-KI (im Vollpaket).", "", "", "", 0, "python/python.exe"),
        // Offizielles Windows-Komplettpaket von ACE-Step 1.5 (verlinkt im README von github.com/ace-step/ACE-Step-1.5): Python, PyTorch und CUDA sind dabei,
        // die Modelle (ca. 10 GB) lädt ACE-Step beim ersten Start selbst von Hugging Face. Trendo spricht mit dem lokalen Server über die REST-API.
        new(KiRuntime.AceStep, "ACE-Step 1.5", "ace-step/ACE-Step-1.5", "MIT", "Erzeugt ganze Lieder mit Gesang aus Stil und Liedtext, auf deinem PC.",
            "portable-2026-02-17", "ACE-Step-1.5.7z", "25402adb2a852a8792d0b562af7e9c7c5f84f35503542e0586fb6c033193e486", 2_403_883_448, "python_embeded/python.exe", "https://files.acemusic.ai/acemusic/win/ACE-Step-1.5.7z"),
        // Paket E (0.9.49): uv richtet Python-KIs in eigenen Umgebungen ein (siehe KiPyApps)
        new(KiRuntime.Uv, "uv (Python-Umgebungen)", "astral-sh/uv", "MIT / Apache-2.0", "Richtet Python-KIs in eigenen, getrennten Umgebungen ein – ohne Admin, ohne Systemänderung.",
            "0.13.6", "uv-x86_64-pc-windows-msvc.zip", "a2a8820d5eea32f08ef467ef3b7f66883a9b076d5737a2fc2fbb5f458d1bb50f", 15_239_500, "uv.exe"),
        new(KiRuntime.TripoSR, "TripoSR", "VAST-AI-Research/TripoSR", "MIT", "Erzeugt in Sekunden ein 3D-Modell aus einem einzigen Foto.",
            "107cefdc244c39106fa830359024f6a2f1c78871", "", "", 0, "env/Scripts/python.exe"),
        new(KiRuntime.MMAudio, "MMAudio", "hkchengrex/MMAudio", "MIT (Programm) · CC BY-NC 4.0 (Modelle)", "Erzeugt Geräusche aus Text oder passend zu einem Video.",
            "974010a026c731054592d8f777218bd9d85a6c24", "", "", 0, "env/Scripts/python.exe"),
        // Trendo Musik M5: Song-Analyse mit librosa (nur ein PyPI-Paket, kein GitHub-Quellcode)
        new(KiRuntime.MusikAnalyse, "Song-Analyse (librosa)", "librosa/librosa", "ISC", "Erkennt Tonart, Tempo, Takt, Akkorde und Tonumfang eines Lieds – lokal.",
            "librosa-0.11.0", "", "", 0, "env/Scripts/python.exe"),
        // KI-Musikvideo G (04.11.2026): Artefakt-Prüfung mit MediaPipe (Google, Apache-2.0) – Körper, Hände, Gesichter, Bildsprünge, Lippen
        new(KiRuntime.VideoPruefung, "Video-Prüfung (MediaPipe)", "google-ai-edge/mediapipe", "Apache-2.0", "Prüft KI-Videos auf Fehlbildungen (zusätzliche Arme, Hände, Gesichter), Bildsprünge und passende Lippen – lokal.",
            "mediapipe-0.10.35", "", "", 0, "env/Scripts/python.exe"),
        // Trendo Musik (03.11.2026): Spuren trennen mit Demucs (Meta, MIT) – PyPI-Paket auf fester Fassung, Modell htdemucs (80 MB)
        new(KiRuntime.Spuren, "Spuren trennen (Demucs)", "facebookresearch/demucs", "MIT", "Trennt ein Lied in Gesang, Schlagzeug, Bass und Rest – lokal.",
            "demucs-4.0.1", "", "", 0, "env/Scripts/python.exe"),
        // Trendo Musik M6 (04.11.2026): eigene Stimme lernen und Gesang darin singen lassen – Applio (RVC, MIT), fester Stand; nur mit Mikrofon-Aufnahmen der eigenen Stimme
        new(KiRuntime.Stimme, "Eigene Stimme (Applio/RVC)", "IAHispano/Applio", "MIT", "Lernt deine eigene Stimme aus Mikrofon-Aufnahmen und singt Gesang in deiner Stimme – lokal.",
            "140404bda545cbb3a7c438bf2c77209d11cee242", "", "", 0, "env/Scripts/python.exe"),
        // Paket 01 S4-06 (07.11.2026): Plugin-Host – Pedalboard (Spotify, GPL-3.0) als eigenes Programm; lädt VST3 nur abgeschottet und nur freigegeben
        new(KiRuntime.PluginHost, "Plugin-Host (Pedalboard)", "spotify/pedalboard", "GPL-3.0", "Lädt freigegebene VST3-Plugins abgeschottet und schickt Ton durch sie – lokal, offline.",
            "pedalboard-0.9.26", "", "", 0, "env/Scripts/python.exe"),
        // Alle Studios, Runde 1 (08.11.2026): mehrstimmige Noten mit basic-pitch (Spotify, Apache-2.0), ONNX-Modell ohne TensorFlow – echt geprüft
        new(KiRuntime.Noten, "Noten erkennen (basic-pitch)", "spotify/basic-pitch", "Apache-2.0", "Erkennt Noten aus Aufnahmen – auch Akkorde und mehrere Stimmen – lokal.",
            "basic-pitch-0.4.0", "", "", 0, "env/Scripts/python.exe"),
        // Alle Studios, Runde 3 (08.11.2026): Grundriss als IFC4 (BIM) – IfcOpenShell (LGPL-3.0) als eigener Prozess, kein KI-Modell; echt geprüft (Wandvolumen nachgemessen)
        new(KiRuntime.Ifc, "IFC-Austausch (IfcOpenShell)", "IfcOpenShell/IfcOpenShell", "LGPL-3.0", "Speichert Grundrisse als IFC (BIM) für Architekten- und CAD-Programme und prüft IFC-Dateien – lokal.",
            "ifcopenshell-0.9.0.post1", "", "", 0, "env/Scripts/python.exe"),
        // Alle Studios, Runde 2 (08.11.2026): Scan-Netze glätten (Taubin) und vereinfachen (Quadric) mit Open3D (MIT) – kein KI-Modell, echt geprüft
        new(KiRuntime.ScanNetz, "Scan-Netze (Open3D)", "isl-org/Open3D", "MIT", "Glättet gescannte 3D-Modelle ohne Schrumpfen und vereinfacht sie für Web und Spiele – lokal.",
            "open3d-0.20.0", "", "", 0, "env/Scripts/python.exe"),
        // Alle Studios, Runde 7 (08.11.2026): Objekte erkennen und zählen – YOLOX-S (Megvii, Apache-2.0) als ONNX mit onnxruntime, auf dem Prozessor
        new(KiRuntime.Objekte, "Objekte erkennen (YOLOX)", "Megvii-BaseDetection/YOLOX", "Apache-2.0", "Erkennt und zählt Personen, Fahrzeuge, Tiere und Gegenstände (80 Arten) im Kamerabild – lokal, ohne Cloud.",
            "yolox-s-0.1.1rc0", "", "", 0, "env/Scripts/python.exe"),
        // Alle Studios, Runde 8 (08.11.2026): Word/PDF/PowerPoint/Excel → Markdown für die Wissensablage – markitdown 0.1.9 (Microsoft, MIT), kein KI-Modell
        new(KiRuntime.Dokumente, "Dokumente umwandeln (markitdown)", "microsoft/markitdown", "MIT", "Wandelt Word, PDF, PowerPoint, Excel und HTML in Text um, damit sie im Wissen durchsuchbar sind – lokal.",
            "markitdown-0.1.9", "", "", 0, "env/Scripts/python.exe"),
    ];

    const string Hf = "https://huggingface.co/";
    /// <summary>T-0739: Herkunft der festen Prüfsummen. Hugging Face speichert große Dateien als Git-LFS-Objekt – dessen Kennung ist die SHA-256 der Datei
    /// (abgefragt über die offizielle API „paths-info“, Größe stimmte jeweils mit dem Katalog überein).</summary>
    const string HfLfs = "Hugging Face, SHA-256 des Git-LFS-Objekts (API paths-info, abgefragt am 17.11.2026)";
    /// <summary>Kleine Begleitdateien liegen bei Hugging Face ohne LFS (nur Git-SHA-1): SHA-256 selbst aus der offiziellen Datei berechnet.</summary>
    const string HfSmall = "selbst berechnet aus der offiziellen Datei bei Hugging Face (rhasspy/piper-voices, Stand 4a409e3c, 17.11.2026)";
    static KiLibraryModel O(string id, KiKind k, string name, string tag, double gb, int ram, string lic, string good) =>
        new(id, k, KiRuntime.Ollama, name, tag, gb, ram, lic, good, "Nach dem Laden in der Trendo KI unter „Modell“ auswählbar.", []);

    public static readonly IReadOnlyList<KiLibraryModel> Models =
    [
        // Chat & Schreiben
        O("qwen2.5-0.5b", KiKind.Chat, "Qwen 2.5 – Mini", "qwen2.5:0.5b", 0.4, 4, "Apache-2.0", "sehr schnell, einfache Fragen, läuft überall"),
        O("qwen3-4b", KiKind.Chat, "Qwen 3 – 4B", "qwen3:4b", 2.5, 8, "Apache-2.0", "gutes Deutsch, Alltag, Briefe"),
        O("qwen3-8b", KiKind.Chat, "Qwen 3 – 8B", "qwen3:8b", 5.2, 16, "Apache-2.0", "starkes Deutsch, längere Texte"),
        O("granite3.3-8b", KiKind.Chat, "IBM Granite 3.3 – 8B", "granite3.3:8b", 4.9, 16, "Apache-2.0", "sachliche Texte, Zusammenfassungen"),
        O("mistral-7b", KiKind.Chat, "Mistral 7B", "mistral:7b", 4.1, 16, "Apache-2.0", "europäisches Modell, längere Texte"),
        O("gemma3-4b", KiKind.Chat, "Google Gemma 3 – 4B", "gemma3:4b", 3.3, 8, "Gemma Terms", "kurze, genaue Antworten"),
        O("llama3.2-3b", KiKind.Chat, "Llama 3.2 – 3B", "llama3.2:3b", 2.0, 8, "Llama 3.2 Community", "Texte, Zusammenfassungen"),
        // Nachdenken
        O("phi4-mini", KiKind.Denken, "Microsoft Phi-4 mini", "phi4-mini", 2.5, 8, "MIT", "Mathe und Logik, sparsam"),
        O("deepseek-r1-8b", KiKind.Denken, "DeepSeek R1 – 8B", "deepseek-r1:8b", 5.2, 16, "MIT", "denkt Schritt für Schritt, zeigt den Lösungsweg"),
        // Programmieren
        O("qwen2.5-coder-3b", KiKind.Code, "Qwen 2.5 Coder – 3B", "qwen2.5-coder:3b", 1.9, 8, "Qwen Research", "Code-Hilfe auf schwächeren PCs"),
        O("qwen2.5-coder-7b", KiKind.Code, "Qwen 2.5 Coder – 7B", "qwen2.5-coder:7b", 4.7, 16, "Apache-2.0", "Programmieren in allen gängigen Sprachen"),
        // T-0662: hat im Z6-Prüflauf alle Web-Aufgaben bestanden (RTX 5070, 12 GB); braucht eine Grafikkarte mit etwa 10 GB oder viel Arbeitsspeicher
        O("qwen2.5-coder-14b", KiKind.Code, "Qwen 2.5 Coder – 14B", "qwen2.5-coder:14b", 9.0, 16, "Apache-2.0", "Webseiten bauen im Studio „Webseite bauen“ (geprüft) und größere Programme"),
        // Bilder verstehen
        O("qwen2.5vl-7b", KiKind.BildVerstehen, "Qwen 2.5 VL – 7B", "qwen2.5vl:7b", 6.0, 16, "Apache-2.0", "Fotos beschreiben, Texte in Bildern lesen"),
        O("gemma3-4b-vision", KiKind.BildVerstehen, "Google Gemma 3 – 4B (sieht Bilder)", "gemma3:4b", 3.3, 8, "Gemma Terms", "Bilder beschreiben auf schwächeren PCs"),
        O("llama3.2-vision", KiKind.BildVerstehen, "Llama 3.2 Vision – 11B", "llama3.2-vision", 7.8, 16, "Llama 3.2 Community", "genaue Bildbeschreibungen"),
        // Übersetzen
        O("translategemma-4b", KiKind.Uebersetzen, "TranslateGemma – 4B", "translategemma:4b", 3.3, 8, "Gemma Terms", "Übersetzungen in 55 Sprachen"),
        O("qwen3-8b-translate", KiKind.Uebersetzen, "Qwen 3 – 8B", "qwen3:8b", 5.2, 16, "Apache-2.0", "Übersetzen mit Stil (Briefe, Fachtexte)"),
        // Wissen
        O("nomic-embed-text", KiKind.Wissen, "Nomic Embed Text", "nomic-embed-text", 0.3, 4, "Apache-2.0", "Dokumente nach Bedeutung durchsuchen"),
        O("bge-m3", KiKind.Wissen, "BGE-M3 (mehrsprachig)", "bge-m3", 1.2, 8, "MIT", "Suche in deutschen und gemischtsprachigen Dokumenten"),
        // Bilder erzeugen
        // T-0790 (Freigabe 26.11.2026): FLUX.2 [klein] 4B ist die erste Wahl. Lizenz an der Modellkarte nachgelesen am 28.11.2026:
        // huggingface.co/black-forest-labs/FLUX.2-klein-4B → „license: apache-2.0“ (Ausgabe kommerziell frei); das Repack Comfy-Org/Flux-2-Klein-4B
        // (Stand 5b3abca5) ebenfalls apache-2.0, nicht zugangsbeschränkt. NIE die 9B-Fassung (FLUX Non-Commercial License).
        // Laufzeit: stable-diffusion.cpp kann FLUX.2 klein seit „add support for flux2 klein (#1193)“ vom 17.01.2026; die hinterlegte Fassung
        // master-1015-e41fbcf (25.10.2026) ist neuer. Argumente laut docs/flux2.md genau dieser Fassung: --diffusion-model, --vae, --llm (Qwen3 4B),
        // --cfg-scale 1.0, --steps 4, --offload-to-cpu. Modellkarte: 1024 × 1024, rund 13 GB Grafikspeicher – mit --offload-to-cpu reichen 12 GB
        // (gemessen 28.11.2026 auf der RTX 5070: höchstens 10,1 GB belegt, 1024 × 1024 in 19 s; die Gewichte liegen dabei im Arbeitsspeicher).
        new("flux2-klein-4b", KiKind.BildErzeugen, KiRuntime.StableDiffusionCpp, "FLUX.2 klein 4B (beste Wahl)", "", 15.0, 24, "Apache-2.0",
            "fotoechte und gemalte Bilder, 1024 × 1024, frei nutzbar auch für Verkauf",
            "Beschreibung eintippen, „Bild erzeugen“ – 4 Schritte, mit Grafikkarte (ab 12 GB) etwa 20 Sekunden. Rund 15 GB liegen dabei im Arbeitsspeicher. " +
            "Ohne passende Grafikkarte rechnet der Prozessor – dann dauert ein Bild rund eine Viertelstunde; Trendo sagt das beim Malen und lässt dich abbrechen.",
            [new(Hf + "Comfy-Org/Flux-2-Klein-4B/resolve/main/split_files/diffusion_models/flux-2-klein-4b.safetensors", "flux-2-klein-4b.safetensors", 7_751_105_712,
                "ec3d4e733a771f61c052fb4856c48b336c55eaf2c65487c2a1faeb9bbda7a343", HfLfsFlux2),
             new(Hf + "Comfy-Org/Flux-2-Klein-4B/resolve/main/split_files/text_encoders/qwen_3_4b.safetensors", "qwen_3_4b.safetensors", 8_044_982_048,
                "6c671498573ac2f7a5501502ccce8d2b08ea6ca2f661c458e708f36b36edfc5a", HfLfsFlux2),
             new(Hf + "Comfy-Org/Flux-2-Klein-4B/resolve/main/split_files/vae/flux2-vae.safetensors", "flux2-vae.safetensors", 336_211_292,
                "868fe7b343cc8f3a19dbcfcafbc3d5f888802be3f89bd81b65b3621a066ce8f3", HfLfsFlux2)],
            Image: new(KiImageLayout.Flux2, Steps: 4, Size: 1024, Cfg: 1.0, Auto: true, OffloadToCpu: true)),
        // SD/SDXL Turbo bleiben wählbar, aber nie automatisch (T-0790): Stability AI Community License mit Umsatzgrenze, Registrierung und Hinweispflicht
        new("sd-turbo", KiKind.BildErzeugen, KiRuntime.StableDiffusionCpp, "SD Turbo (schnell, Lizenz mit Auflagen)", "", 5.2, 8, "Stability AI Community",
            "Bild in wenigen Sekunden, 512 × 512", "Nur nach eigener Lizenzprüfung: einrichten, dann „Für Bilder zulassen“. Trendo nutzt es nur, wenn FLUX.2 klein fehlt.",
            [new(Hf + "stabilityai/sd-turbo/resolve/main/sd_turbo.safetensors", "sd_turbo.safetensors", 5_214_561_328,
                "3f067a1b943cf162f2b8f8588f6cf5824bd5b4c7d1d88d87164b9ca123616549", HfLfs)],
            Image: new(KiImageLayout.SingleFile, Steps: 1, Size: 512, Cfg: 1.0, Auto: false, LicenseNotice: StabilityNotice)),
        new("sdxl-turbo", KiKind.BildErzeugen, KiRuntime.StableDiffusionCpp, "SDXL Turbo (Lizenz mit Auflagen)", "", 6.9, 16, "Stability AI Community",
            "detailreichere Bilder, 1024 × 1024", "Nur nach eigener Lizenzprüfung: einrichten, dann „Für Bilder zulassen“. Trendo nutzt es nur, wenn FLUX.2 klein fehlt.",
            [new(Hf + "stabilityai/sdxl-turbo/resolve/main/sd_xl_turbo_1.0_fp16.safetensors", "sd_xl_turbo_1.0_fp16.safetensors", 6_938_081_905,
                "e869ac7d6942cb327d68d5ed83a40447aadf20e0c3358d98b2cc9e270db0da26", HfLfs)],
            Image: new(KiImageLayout.SingleFile, Steps: 4, Size: 1024, Cfg: 1.0, Auto: false, LicenseNotice: StabilityNotice)),
        // Bilder verbessern
        new("realesrgan-x4", KiKind.BildVerbessern, KiRuntime.RealEsrgan, "Real-ESRGAN 4× (Fotos und Zeichnungen)", "", 0.05, 4, "BSD-3-Clause",
            "Fotos und Grafiken 4-fach vergrößern", "Bild wählen, „Vergrößern“. Die Modelle stecken schon im Programm.", []),
        // Video
        new("wan2.1-t2v-1.3b", KiKind.Video, KiRuntime.StableDiffusionCpp, "Wan 2.1 – Text zu Video (1,3B)", "", 8.5, 16, "Apache-2.0",
            "kurze Clips (ca. 5 s, 832 × 480)", "Beschreibung eintippen, „Video erzeugen“. Braucht eine Grafikkarte mit mind. 8 GB.",
            [new(Hf + "Comfy-Org/Wan_2.1_ComfyUI_repackaged/resolve/main/split_files/diffusion_models/wan2.1_t2v_1.3B_fp16.safetensors", "wan2.1_t2v_1.3B_fp16.safetensors", 2_838_303_560,
                "be531024cd9018cb5b48c40cfbb6a6191645b1c792eb8bf4f8c1c6e10f924dc5", HfLfs),
             new(Hf + "city96/umt5-xxl-encoder-gguf/resolve/main/umt5-xxl-encoder-Q8_0.gguf", "umt5-xxl-encoder-Q8_0.gguf", 6_043_068_256,
                "2521d4de0bf9e1cc6549866463ceae85e4ec3239bc6063f7488810be39033bbc", HfLfs),
             new(Hf + "Comfy-Org/Wan_2.1_ComfyUI_repackaged/resolve/main/split_files/vae/wan_2.1_vae.safetensors", "wan_2.1_vae.safetensors", 253_815_318,
                "2fc39d31359a4b0a64f55876d8ff7fa8d780956ae2cb13463b0223e15148976b", HfLfs)]),
        // KI-Musikvideo C (04.11.2026): Wan 2.2 (Alibaba, Apache-2.0) über stable-diffusion.cpp – Größen laut Hugging Face
        new("wan2.2-szenen", KiKind.Video, KiRuntime.StableDiffusionCpp, "Wan 2.2 – Filmszenen fürs Musikvideo (5B)", "", 11.7, 16, "Apache-2.0",
            "echte Filmszenen aus Drehbuch und Figurenbild (bis 5 s, 1280 × 704)", "Wird von Trendo Musik im Reiter „Musikvideo“ genutzt. Braucht eine Grafikkarte mit mind. 8 GB.",
            [new(Hf + "QuantStack/Wan2.2-TI2V-5B-GGUF/resolve/main/Wan2.2-TI2V-5B-Q6_K.gguf", "Wan2.2-TI2V-5B-Q6_K.gguf", 4_211_683_680,
                "355f6bee35c4c6cbd0f275112619fe8ac6f7b9b067b885723667b3bde29497c3", HfLfs),
             new(Hf + "city96/umt5-xxl-encoder-gguf/resolve/main/umt5-xxl-encoder-Q8_0.gguf", "umt5-xxl-encoder-Q8_0.gguf", 6_043_068_256,
                "2521d4de0bf9e1cc6549866463ceae85e4ec3239bc6063f7488810be39033bbc", HfLfs),
             new(Hf + "Comfy-Org/Wan-2.2/resolve/main/split_files/vae/wan2.2_vae.safetensors", "wan2.2_vae.safetensors", 1_409_400_960,
                "e40321bd36b9709991dae2530eb4ac303dd168276980d3e9bc4b6e2b75fed156", HfLfs)]),
        new("wan2.2-singen", KiKind.Video, KiRuntime.StableDiffusionCpp, "Wan 2.2 S2V – Figur singt zur Stimme (14B)", "", 13.7, 32, "Apache-2.0",
            "Sängerin oder Sänger singt sichtbar zum Lied – Mund, Mimik und Körper folgen der Gesangsspur", "Wird von Trendo Musik genutzt (zusätzlich zu „Filmszenen“). Rechnet langsam auf 12 GB Grafikspeicher (Teile im Arbeitsspeicher).",
            [new(Hf + "QuantStack/Wan2.2-S2V-14B-GGUF/resolve/main/Wan2.2-S2V-14B-Q4_K_M.gguf", "Wan2.2-S2V-14B-Q4_K_M.gguf", 13_861_697_120,
                "6a96e304e6d39c7e1d8d2c973f1e5cdd4aa1785dd9a29fdd8274f4a9cb037324", HfLfs),
             new(Hf + "Comfy-Org/Wan-2.2/resolve/main/split_files/audio_encoders/wav2vec2_large_english_fp16.safetensors", "wav2vec2_large_english_fp16.safetensors", 630_997_322,
                "f0017a43ea57ef6b3d4866be607844bbd8cada6d30966f7d70044ed0d63d3f9e", HfLfs),
             new(Hf + "Comfy-Org/Wan-2.2/resolve/main/split_files/vae/wan_2.1_vae.safetensors", "wan_2.1_vae.safetensors", 253_815_318,
                "2fc39d31359a4b0a64f55876d8ff7fa8d780956ae2cb13463b0223e15148976b", HfLfs)]),
        new("video-pruefung", KiKind.Video, KiRuntime.VideoPruefung, "Artefakt-Prüfung für KI-Videos (MediaPipe)", "", 0.4, 4, "Apache-2.0",
            "findet zusätzliche Arme, Hände oder Gesichter, Bildsprünge und unpassende Lippen", "Wird von Trendo Musik bei jeder Einstellung genutzt – fehlerhafte werden neu erzeugt.",
            // MediaPipe-Modelle (Google, Apache-2.0) liegen in Trendos eigener Ablage, weil die KI-Bibliothek nur Hugging Face und GitHub zulässt
            [new(Vollpaket.OnlineBase + "pose_landmarker_full.task", "pose_landmarker_full.task", 9_398_198),
             new(Vollpaket.OnlineBase + "hand_landmarker.task", "hand_landmarker.task", 7_819_105),
             new(Vollpaket.OnlineBase + "face_landmarker.task", "face_landmarker.task", 3_758_596)]),
        // Sprache zu Text
        new("whisper-base", KiKind.SpracheZuText, KiRuntime.WhisperCpp, "Whisper Base (schnell)", "", 0.14, 4, "MIT",
            "Diktate und klare Aufnahmen", "Audio- oder Videodatei wählen, „Mitschreiben“.",
            [new(Hf + "ggerganov/whisper.cpp/resolve/main/ggml-base.bin", "ggml-base.bin", 147_951_465,
                "60ed5bc3dd14eea856493d334349b405782ddcaf0028d4b5df4088345fba2efe", HfLfs)]),
        new("whisper-small", KiKind.SpracheZuText, KiRuntime.WhisperCpp, "Whisper Small (genauer)", "", 0.45, 8, "MIT",
            "Interviews, Dialekt, Hintergrundgeräusche", "Audio- oder Videodatei wählen, „Mitschreiben“.",
            [new(Hf + "ggerganov/whisper.cpp/resolve/main/ggml-small.bin", "ggml-small.bin", 487_601_967,
                "1be3a9b2063867b937e64e2ec7483364a79917e157fa98c5d94b5c1fffea987b", HfLfs)]),
        new("whisper-large-v3-turbo", KiKind.SpracheZuText, KiRuntime.WhisperCpp, "Whisper Large v3 Turbo (beste Qualität)", "", 1.5, 8, "MIT",
            "beste Erkennung, auch Untertitel für Videos", "Audio- oder Videodatei wählen, „Mitschreiben“.",
            [new(Hf + "ggerganov/whisper.cpp/resolve/main/ggml-large-v3-turbo.bin", "ggml-large-v3-turbo.bin", 1_624_555_275,
                "1fc70f774d38eb169993ac391eea357ef47c88757ef72ee5943879b7e8e2bc69", HfLfs)]),
        // Vorlesen
        new("piper-thorsten", KiKind.TextZuSprache, KiRuntime.Piper, "Deutsche Stimme „Thorsten“ (hohe Qualität)", "", 0.11, 4, "Datensatz CC0, Grundstimme lessac (eigene Bedingungen)",
            "natürliche Männerstimme", "Text eingeben oder Datei wählen, „Vorlesen“ oder „Als Audio speichern“.",
            [new(Hf + "rhasspy/piper-voices/resolve/main/de/de_DE/thorsten/high/de_DE-thorsten-high.onnx", "de_DE-thorsten-high.onnx", 113_895_201,
                "9df1c43c61149ef9b39e618e2b861fbe41e1fcea9390b2dac62e8761573ea4f1", HfLfs),
             new(Hf + "rhasspy/piper-voices/resolve/main/de/de_DE/thorsten/high/de_DE-thorsten-high.onnx.json", "de_DE-thorsten-high.onnx.json", 4_875,
                "6de734444e4c3f9e33b7ebe2746dbc19b71e85f613e79c65acf623200b99a76a", HfSmall)]),
        new("piper-eva", KiKind.TextZuSprache, KiRuntime.Piper, "Deutsche Stimme „Eva“ (klein)", "", 0.02, 4, "M-AILABS-Datensatz (eigene Bedingungen)",
            "Frauenstimme, sehr sparsam", "Text eingeben, „Vorlesen“.",
            [new(Hf + "rhasspy/piper-voices/resolve/main/de/de_DE/eva_k/x_low/de_DE-eva_k-x_low.onnx", "de_DE-eva_k-x_low.onnx", 20_628_813,
                "e88cf290fbfb768bf111330d2e8a46e376b0d85e3423a28bfebbc863a260dad8", HfLfs),
             new(Hf + "rhasspy/piper-voices/resolve/main/de/de_DE/eva_k/x_low/de_DE-eva_k-x_low.onnx.json", "de_DE-eva_k-x_low.onnx.json", 4_158,
                "ef14b3dcb279ab4b18422a7a132877bee7a148821bd91152fb7ae9c4b3d79625", HfSmall)]),
        // Musik
        new("ace-step", KiKind.Musik, KiRuntime.AceStep, "ACE-Step 1.5 (Lieder mit Gesang)", "", 12.0, 16, "MIT",
            "ganze Lieder mit Gesang, 10 s bis 10 min, viele Stile und Sprachen",
            "Stil beschreiben (z. B. „fröhlicher Pop mit Klavier“), auf Wunsch Liedtext eingeben, Länge wählen, „Musik erzeugen“. Beim ersten Mal lädt ACE-Step seine Modelle (ca. 10 GB). Am besten mit einer NVIDIA-Grafikkarte ab 6 GB.", []),
        // 3D aus Bild (Paket E, Wunsch 02.11.2026). TRELLIS.2 läuft laut Microsoft nur unter Linux mit 24 GB Grafikspeicher – darum TripoSR.
        new("triposr", KiKind.Modell3D, KiRuntime.TripoSR, "TripoSR (Foto → 3D-Modell)", "", 6.5, 16, "MIT",
            "Gegenstände, Figuren und Möbel aus einem Foto als 3D-Modell, in Sekunden",
            "Foto wählen (ein Gegenstand, ruhiger Hintergrund), „3D-Modell erzeugen“. Trendo stellt den Hintergrund frei; das Ergebnis (GLB) öffnest du im 3D-Studio oder in Blender. Ehrlich: eine gute Grundform mit weichen Details zum Weiterbearbeiten, kein fertiges fotoreales Modell. Beim ersten Mal lädt TripoSR sein Modell (ca. 1,7 GB). Am besten mit einer NVIDIA-Grafikkarte ab 6 GB.", []),
        // Geräusche (Paket E): MMAudio – Modelle nur für nicht-kommerzielle Zwecke (CC BY-NC 4.0), das zeigt Trendo vor dem Laden
        new("mmaudio", KiKind.Geraeusche, KiRuntime.MMAudio, "MMAudio (Geräusche aus Text oder Video)", "", 10.0, 16, "CC-BY-NC-4.0 (nur nicht-kommerziell)",
            "Geräusche und Atmosphären bis 10 s, auch passend zu einem Video",
            "Geräusch beschreiben (z. B. „Regen auf einem Blechdach, entfernter Donner“), Länge wählen, „Geräusch erzeugen“ – oder ein Video wählen, dann passt der Ton zum Bild. Beim ersten Mal lädt MMAudio seine Modelle (ca. 6 GB). Nur für private, nicht-kommerzielle Zwecke.", []),
        // Trendo Musik M5 (03.11.2026): Song-Analyse – kein KI-Modell, sondern Signalanalyse (librosa, ISC)
        new("musik-analyse", KiKind.Musik, KiRuntime.MusikAnalyse, "Song-Analyse (Tonart, Tempo, Akkorde, Tonumfang)", "", 0.3, 4, "ISC",
            "jedes Lied untersuchen: Tonart, BPM, Takt, Akkordfolge, höchster und tiefster Ton",
            "In Trendo Musik bei einem Lied „Analysieren“ – oder eine eigene Audiodatei wählen. Takt und Akkorde sind Schätzungen aus dem Klang; der Tonumfang ist der der Gesangsmelodie.", []),
        // Trendo Musik (03.11.2026, echt geprüft auf der RTX 5070: 3:26 Minuten in 24 s, Spuren ergeben zusammen wieder das Original)
        new("musik-spuren", KiKind.Musik, KiRuntime.Spuren, "Spuren trennen (Gesang, Schlagzeug, Bass, Rest)", "", 3.0, 8, "MIT",
            "Begleitung ohne Gesang (Karaoke), Gesang allein, einzelne Instrumente zum Üben oder Remixen",
            "In Trendo Musik bei einem Lied „Spuren trennen“. Beim ersten Mal lädt Demucs sein Modell (80 MB). Mit NVIDIA-Grafikkarte in Sekunden, sonst einige Minuten. Fremde Lieder nur privat nutzen.", []),
        new("musik-stimme", KiKind.Musik, KiRuntime.Stimme, "Eigene Stimme (lernen und singen lassen)", "", 6.0, 16, "MIT",
            "Deine Cover in deiner eigenen Stimme – nur deine Stimme, live mit dem Mikrofon aufgenommen",
            "In Trendo Musik → Cover-Werkstatt → „Meine Stimme“: einige Minuten singen oder vorlesen, dann lernt Trendo deine Stimme (mit NVIDIA-Grafikkarte etwa 30–40 Minuten). Fremde Stimmen lernt Trendo nicht.", []),
        // Paket 01 S4-06 (07.11.2026): Plugin-Host – kein KI-Modell; GPL-3.0 (eigenes Programm, nicht in Trendo eingebaut)
        new("plugin-host", KiKind.Musik, KiRuntime.PluginHost, "Plugin-Host für VST3 (abgeschottet)", "", 0.15, 4, "GPL-3.0",
            "Effekt-Plugins (VST3) auf eine Tonaufnahme anwenden – jedes Plugin erst prüfen und freigeben",
            "Im Audioeditor unter „Plugins“: Plugin prüfen, Herkunft angeben, freigeben, dann „Auf Ton anwenden“. Plugins laufen in einem abgeschotteten Prozess ohne Schreibrechte auf deine Dateien.", []),
        // Alle Studios, Runde 1 (08.11.2026): basic-pitch – kleines Netz (ONNX, im Paket), läuft auf dem Prozessor
        new("musik-noten", KiKind.Musik, KiRuntime.Noten, "Noten erkennen, auch Akkorde (basic-pitch)", "", 0.25, 4, "Apache-2.0",
            "aus Gesang, Klavier oder Gitarre MIDI-Noten machen – auch mehrstimmig",
            "In Trendo Musik bei getrennten Spuren „MIDI“ – mit basic-pitch werden auch Akkorde erkannt; ohne bleibt die einstimmige Erkennung. Läuft ohne Grafikkarte in Sekunden.", []),
    ];

    public static IEnumerable<KiLibraryModel> OfKind(KiKind k) => Models.Where(m => m.Kind == k);
    public static KiRuntimeInfo RuntimeInfo(KiRuntime r) => Runtimes.First(x => x.Id == r);

    /// <summary>T-0790: Prüfsummen-Herkunft der FLUX.2-klein-Dateien (Hugging Face API „tree“ von Comfy-Org/Flux-2-Klein-4B, LFS-Kennung = SHA-256).</summary>
    const string HfLfsFlux2 = "Hugging Face, SHA-256 des Git-LFS-Objekts (API tree von Comfy-Org/Flux-2-Klein-4B, Stand 5b3abca5, abgefragt am 28.11.2026)";

    /// <summary>T-0790: Lizenzhinweis für SD/SDXL Turbo – steht beim Einrichten, beim Zulassen und bei jedem Erzeugen sichtbar da.
    /// Inhalt nach LICENSE.md von stabilityai/sdxl-turbo (Stability AI Community License, „Last Updated: July 5, 2024“), nachgelesen am 28.11.2026:
    /// Umsatzgrenze 1 Mio. USD, Registrierung bei geschäftlicher Nutzung, „Powered by Stability AI“ bei Weitergabe des Modells, abgeleiteter Werke oder
    /// darauf beruhender Produkte; erzeugte Bilder zählen laut Begriffsbestimmung nicht als „Derivative Works“. Bewusst vorsichtig formuliert.</summary>
    public const string StabilityNotice = "Lizenzhinweis: Dieses Modell steht unter der Stability AI Community License (Stand 05.07.2024). Kostenlos ist es nur bis 1 Million US-Dollar Jahresumsatz; " +
        "wer es geschäftlich nutzt, muss sich bei Stability AI registrieren (stability.ai/community-license). Wer das Modell, ein daraus abgeleitetes Modell oder ein Produkt, " +
        "das darauf beruht, weitergibt, muss unter anderem „Powered by Stability AI“ angeben. Erzeugte Bilder zählen laut Lizenz nicht als abgeleitete Werke. " +
        "Bitte selbst prüfen, ob die Lizenz zu deiner Nutzung passt – ohne diese Auflagen nutzbar ist FLUX.2 klein (Apache-2.0).";

    /// <summary>T-0790: Reihenfolge der Bild-KI. Zuerst die Modelle, die Trendo selbst wählen darf (FLUX.2 klein); SDXL/SD Turbo nur, wenn die Person
    /// sie ausdrücklich zugelassen hat (<paramref name="allowed"/>) – automatisch nie.</summary>
    public static IEnumerable<KiLibraryModel> ImageModels(Func<string, bool> allowed) =>
        OfKind(KiKind.BildErzeugen).Where(m => m.Image is { Auto: true })
            .Concat(OfKind(KiKind.BildErzeugen).Where(m => m.Image is { Auto: false } && allowed(m.Id)));

    /// <summary>T-0790: Argumente für sd-cli aus den Modelldaten. FLUX.2 klein genau nach docs/flux2.md der hinterlegten Fassung
    /// (--diffusion-model, --vae, --llm, --cfg-scale 1.0, --steps 4, --offload-to-cpu; ohne Ausschlussliste, die bei cfg 1.0 nicht wirkt);
    /// SD/SDXL Turbo wie bisher mit einer Datei (-m).</summary>
    public static IReadOnlyList<string> ImageArgs(KiLibraryModel m, Func<KiFile, string> file, string prompt, string output, int w, int h,
        int? seed = null, string? negative = null, bool vaeTiling = false)
    {
        var g = m.Image ?? throw new ArgumentException($"{m.Id} ist kein Bildmodell.", nameof(m));
        static string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var a = new List<string>();
        if (g.Layout == KiImageLayout.Flux2)
            a.AddRange(["--diffusion-model", file(m.Files[0]), "--vae", file(m.Files[2]), "--llm", file(m.Files[1]), "-p", prompt, "-o", output,
                "--cfg-scale", g.Cfg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), "--steps", I(g.Steps), "-W", I(w), "-H", I(h)]);
        else
        {
            a.AddRange(["-m", file(m.Files[0]), "-p", prompt]);
            if (negative is not null) a.AddRange(["-n", negative]);
            a.AddRange(["-o", output, "--steps", I(g.Steps), "--cfg-scale", g.Cfg.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), "-W", I(w), "-H", I(h)]);
        }
        if (seed is { } s) a.AddRange(["--seed", I(s)]);
        if (vaeTiling && g.Layout == KiImageLayout.SingleFile) a.Add("--vae-tiling");
        if (g.OffloadToCpu) a.Add("--offload-to-cpu");
        return a;
    }
}
