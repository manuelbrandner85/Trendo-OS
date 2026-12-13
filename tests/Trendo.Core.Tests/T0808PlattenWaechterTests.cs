using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;
using Xunit.Abstractions;

namespace Trendo.Core.Tests;

/// <summary>T-0808 Punkt 3: Wächter gegen neue Knöpfe mit Wirkung auf der Platte ohne Kennzeichnung.
/// <para>So arbeitet er (Quelltext-Scan von <c>src/Trendo.App</c>, ohne Ausführen):</para>
/// <list type="number">
/// <item>Plattenwirkung heißt: <c>File.Delete/Move/Replace</c>, <c>Directory.Delete/Move</c>, <c>SafeFile.Move</c>, <c>RecycleBin.Move</c>,
/// <c>FileSystem.Delete…</c>, <c>SHFileOperation</c>, <c>SystemRecycle</c>, <c>File.Copy(…, true)</c> (überschreiben), dazu Kern-Methoden mit einem
/// Verb wie Delete/Remove/Trash/Rename/Purge/Quarantine/Uninstall im Namen, die selbst so etwas tun, und Aufrufe wie <c>Files.Trash</c>,
/// <c>CodeTreeOps.Delete</c>, <c>Wissen.Trash</c>, <c>PhotoOrganizer.Run</c>, <c>Songs.Remove</c>. Zeilen mit tmp/temp/.part/cache/lock zählen nicht (Zwischendateien).</item>
/// <item>Ein Knopf zählt, wenn sein Klick-Handler das direkt tut oder eine App-Methode aufruft, die es direkt tut (eine Ebene tief).</item>
/// <item>Knöpfe: <c>var x = new Button/MenuItem/CheckBox { Name = "…" }</c> mit <c>x.Click</c>/<c>IsCheckedChanged</c>, Hilfsaufrufe <c>Act("…", …)</c>, <c>Btn</c>, <c>B</c>,
/// <c>MenuCmd</c> … mit Lambda oder Methodengruppe, und Einträge <c>("id", "Text", () =&gt; …)</c> für Kontextmenüs.</item>
/// </list>
/// <para>Jeder Fund muss in der zentralen Liste <see cref="ClaudeActions.PlattenKnoepfe"/> stehen (bzw. im Dateibaum-Muster) – oder hier unter
/// <see cref="Ausnahmen"/>/<see cref="Intern"/> mit Grund (geprüft: nur eigene Zwischendateien, Ausgaben oder Rückgängig-Kopien von Trendo).</para>
/// <para>Stufe 2 (T-0808 Korrektur S3): Kern-Methoden mit Plattenwirkung werden über ihren Methodenkörper bestimmt (nicht über Verben im Namen); App-Aufrufe
/// werden über <c>Klasse.Methode(</c> oder den deklarierten Typ des Empfängers (<c>SongLibrary Songs =&gt;</c>) zugeordnet. Kern-Methoden, die nur Trendo-eigene
/// Dateien anfassen (Speichern über Zwischendatei, Rückgängig-Stände, Ausgaben), stehen mit Grund in <see cref="KernIntern"/>.</para>
/// <para>Grenzen (ehrlich): Aufrufketten tiefer als eine App-Methode bzw. eine Kern-Methode, Empfänger ohne eindeutig deklarierten Typ (z. B. lokale Variablen),
/// mehrfach definierte Methodennamen außerhalb ihrer Datei, Knöpfe ohne Namen (Brücke fragt bei ihnen immer, T-0808 M1), zur Laufzeit zusammengesetzte Namen
/// („zip-conflict-“ + id) und Handler, die erst zur Laufzeit entstehen. Er ersetzt keine Durchsicht, er hält nur den Stand fest und meldet Neues.</para></summary>
public class T0808PlattenWaechter(ITestOutputHelper log)
{
    static string Repo() { var d = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(d, "Trendo.sln"))) d = Path.GetDirectoryName(d)!; return d; }
    internal static Dictionary<string, string> AppSources() => Load("Trendo.App");
    internal static Dictionary<string, string> Load(string sub) => Directory.EnumerateFiles(Path.Combine(Repo(), "src", sub), "*.cs", SearchOption.AllDirectories)
        .Where(f => !f.Split(Path.DirectorySeparatorChar).Any(p => p is "obj" or "bin")).OrderBy(f => f, StringComparer.Ordinal)
        .ToDictionary(f => Path.GetRelativePath(Repo(), f).Replace('\\', '/'), f => File.ReadAllText(f).Replace("\r\n", "\n"));

    static readonly Regex Disk = new(@"(?<![\w.])(File\.Delete|Directory\.Delete|File\.Move|Directory\.Move|File\.Replace|SafeFile\.Move|SafeFile\.MoveDirectory|RecycleBin\.Move|FileSystem\.Delete\w*)\s*\(|(File|Directory)Info\([^;\n]*\)\.(Delete|MoveTo)\(|SystemRecycle|SHFileOperation|(?<![\w.])File\.Copy\([^;\n]*,\s*(true|overwrite:\s*true)\s*\)");
    static readonly Regex TempLine = new(@"(?i)(tmp|temp|\.part\b|partfile|probe|lock|scratch|staging|partial|cache)");
    static readonly Regex Qual = new(@"(?<![\w.])(Files\.(Trash|Rename|DeletePermanently|Paste|MoveAny|Restore)|CodeTreeOps\.(Delete|Rename)|Wissen\.Trash|CreationSuite\.Rename|Renamer\.(Apply|Undo)|Archives\.(Unpack\w*|Pack)|PhotoOrganizer\.Run|Songs\.(Remove|Rename)|_core\.Projects\.Rename)\s*\(");
    static readonly Regex Verb = new("(?i)(delete|remove|trash|rename|move|purge|empty|clear|restore|reset|drop|quarantine|revert|discard|nuke|wipe|uninstall|recycle)");
    static readonly HashSet<string> Mehrdeutig = ["Remove", "Clear", "Move", "Drop", "Restore", "Revert", "Empty", "Rename", "Delete"]; // auch Listen/Dokumente – nur über Qual
    static readonly Regex Head = new(@"^[ \t]*(?:(?:public|private|internal|protected|static|async|override|partial|unsafe|readonly|new|virtual|sealed)[ \t]+)*([\w.]+(?:<[^>\n]*>)?(?:\[\])?\??)[ \t]+(\w+)(?:<[^>\n]*>)?[ \t]*\(", RegexOptions.Multiline);
    static readonly HashSet<string> Keyword = ["if", "for", "foreach", "while", "switch", "using", "lock", "catch", "return", "new", "await", "nameof", "typeof", "else", "var"];
    static readonly Regex UiType = new(@"^(Control|Border|StackPanel|Grid|Panel|DockPanel|WrapPanel|Button|ScrollViewer|ContextMenu|TextBlock|Window|MenuFlyout)\b");
    internal static readonly Regex Call = new(@"(?<![\w.])(\w+)\s*\(");
    static readonly Regex DotCall = new(@"\.(\w+)\s*\(");
    static readonly Regex Ident = new(@"(?<![\w.])([A-Z]\w+)\b(?!\s*[(.<])");
    const string Lit = @"(\$?""(?:[^""\\]|\\.)*"")";
    internal static readonly Regex Ctrl = new(@"(\w+)\s*=\s*new\s+(?:Button|MenuItem|CheckBox|ToggleButton|ToggleSwitch|RadioButton)\s*\{[^{}]*?\bName\s*=\s*" + Lit);
    internal static readonly Regex Helper = new(@"(?<![\w.])(?:new\s+)?(\w+)\s*\(\s*" + Lit + @"\s*,");
    internal static readonly Regex Tuple = new(@"(?<=[\[,]\s*)\(\s*""([a-z0-9-]+)""\s*,\s*[^;\n]*?=>");
    internal static readonly HashSet<string> KeinHelfer = ["Name", "nameof", "Show", "Equals", "StartsWith", "EndsWith", "Append", "Combine", "Text", "Set", "Contains", "H", "Get", "Say", "Toast", "Replace", "Add", "Split", "Join", "Format", "WriteLine", "IndexOf", "Parse", "Find", "TryFind", "Fail", "Section", "Card", "Box", "RibbonGroup", "AmpelCard", "Try", "ProgramRun", "Run", "Line", "Dk", "Pos"];

    /// <summary>App-Methoden mit Plattenwirkung, die nur Trendo-eigene Dateien betreffen (geprüft in T-0808, Grund steht dabei).</summary>
    internal static readonly Dictionary<string, string> Intern = new()
    {
        ["AddGitHubPrograms"] = "Programm entfernen – Software-Regel T-0764 fragt", ["AddItems"] = "Programm entfernen – Software-Regel T-0764", ["IncludedExtras"] = "Programm entfernen – Software-Regel T-0764",
        ["KiSourceRemove"] = "KI-Quelle entfernen – Software-Regel T-0764", ["RemoveWebApp"] = "Web-App entfernen – Software-Regel T-0764", ["AddSourcePrograms"] = "räumt beim Aufbau ungenutzte Quell-Ordner von Trendo auf",
        ["AnimVideo"] = "eigener Zwischenordner", ["CvMappe"] = "eigener Zwischenordner", ["PdfMakeSearchable"] = "eigener Zwischenordner", ["PdfOcrPage"] = "eigener Zwischenordner", ["ScanSearchablePdf"] = "eigener Zwischenordner",
        ["FilmPdf"] = "eigene Zwischendatei", ["FilmRender"] = "halbe eigene Ausgabe bei Abbruch", ["FoSample"] = "eigene Zwischendateien", ["ImgZip"] = "ersetzt die eigene ZIP-Ausgabe", ["PageImages"] = "eigene Vorschaubilder",
        ["PodPng"] = "eigene Zwischendatei", ["PodToShop"] = "eigene Zwischendatei", ["PodcLoudness"] = "eigene Zwischendateien", ["VisionDescribe"] = "eigene Kopie", ["WebDesignAiSketch"] = "eigene Zwischendatei",
        ["WebDesignSketchImage"] = "eigener Zwischenordner", ["WebDesignVariantPreviews"] = "eigene Vorschau-Ordner", ["RunAsync"] = "eigener Prüf-Ordner (Webdesign-Prüfung)", ["MsAnalyse"] = "eigene Zwischendatei",
        ["MsImport"] = "halbe eigene Kopie bei Fehler", ["KiToolRun"] = "halbe eigene Ausgabe bei Abbruch", ["TryDelete"] = "eigene Zwischendateien", ["AuPluginRun"] = "eigener Zwischenordner", ["CkTest"] = "eigene Testergebnisse",
        ["CodeRunInBackground"] = "eigene Testergebnisse", ["CaClaudeChangeRun"] = "eigene Sicherungskopie von Trendo", ["StartElevatedAsync"] = "eigene Ergebnisdatei", ["Ensure"] = "eigene Zwischendatei (mpv)",
        ["ResetMeters"] = "eigene Pegel-Dateien", ["UpdatesOnStart"] = "eigene Fensterdatei", ["DisposeAsync"] = "eigene Brücken-Einstellung", ["StartAsync"] = "halb empfangene Dateien bei Abbruch", ["Undo"] = "halb empfangene Dateien bei Abbruch",
        ["LibEnsureMgba"] = "eigenes Archiv nach dem Entpacken", ["LibDeleteTree"] = "lädt ein freies Spiel frisch (eigener Ordner)", ["MixamoCleanProfiles"] = "eigene alte Browser-Profile", ["GitHubCancelInstaller"] = "eigenes heruntergeladenes Installationsprogramm",
        ["GitHubConfirmInstaller"] = "eigenes heruntergeladenes Installationsprogramm", ["GitHubDownload"] = "eigene Downloads", ["GitHubInstall"] = "eigenes Installationsprogramm nach dem Lauf – Installation fragt (T-0764)",
        ["ExtAnswer"] = "eigene Wartedatei", ["ExtCatalogInstall"] = "eigene Wartedatei", ["ExtCatalogInstallNow"] = "eigene Wartedatei", ["ReplaceBackup"] = "Aktualisierung – eigene Reste", ["RollbackTo"] = "Aktualisierung – eigene Fassung",
        ["SourceEnsureRuntime"] = "Laufzeit einrichten – Software-Regel", ["SourceSetup"] = "Programm einrichten – Software-Regel", ["ConsoleInstall"] = "Werkzeug einrichten (eigener Ordner)", ["ConsoleCopySkills"] = "eigene Vorlagen",
        ["BibImport"] = "eigene umgewandelte Zwischendatei", ["WebDesignAssetImport"] = "eigener Download-Ordner",
        ["ArtPortfolio"] = "ersetzt die eigene Portfolio-Ausgabe", ["MsMakeCover"] = "ersetzt das eigene alte Cover", ["MsMakeSound"] = "legt eigene Ausgabe ab", ["MsMakeSpeech"] = "legt eigene Ausgabe ab",
        ["MsOwnVoiceRecord"] = "legt die neue Aufnahme ab", ["AuRecord"] = "legt die neue Aufnahme ab", ["AuRecordFinish"] = "legt die neue Aufnahme ab", ["AssetFetch"] = "legt den Download ab", ["ArchPhotoSave"] = "neue Datei mit Zeitstempel",
        ["MixamoToGodot"] = "eigene Ausgabedatei mixamo.glb", ["InitImageAi"] = "Export an einen gewählten Ort (Speichern unter)", ["InitVideoAi"] = "Export an einen gewählten Ort (Speichern unter)",
        ["EditCopySubs"] = "Untertitel neben den eigenen Export", ["EditSubtitles"] = "eigene Untertitel-Datei", ["ScanUseGoodPhotos"] = "eigene Arbeitskopien",
        ["ScanEdit"] = "Bearbeitung mit Sicherung „modell-vorher“ (Rückgängig)", ["ScanUndo"] = "Rückgängig der eigenen Bearbeitung", ["MsUnderstand"] = "eigene Zwischendatei",
        ["ProgramAutoSave"] = "Wiederherstellung von Trendo", ["ProgramRescue"] = "Wiederherstellung von Trendo (rettet, löscht nichts)", ["DocAttach"] = "Begleitdatei folgt dem Dokument", ["OfficeMigrateOld"] = "Umzug alter Wiederherstellungsdateien",
        ["OfficeReclaimMigration"] = "Umzug alter Wiederherstellungsdateien", ["ClaudeRelocateSidecars"] = "Begleitdateien folgen dem Dokument", ["ClaudeDropWorkFiles"] = "Arbeitskopien in Claudes Ordner (Schutz lebender Personen)",
        ["KiFilesStepped"] = "Rückgängig/Wiederholen der KI-Schritte", ["KiMoveAside"] = "Rückgängig der KI-Schritte (zur Seite legen)", ["Apply"] = "leere Ordner nach KI-Schritt", ["LockedField"] = "leere Ordner nach KI-Schritt",
        ["CodeAiClaudeAccept"] = "eigene Sicherungskopie von Trendo nach „Behalten“",
        ["PodKittlSet"] = "Einstellungsmerker", ["PodPrintifyConnect"] = "Einstellungsmerker", ["PodPrintifyDisconnect"] = "Einstellungsmerker", ["PodPrintifySetManual"] = "Einstellungsmerker",
        ["Move"] = "der Papierkorb-Helfer selbst (RecycleBin)",
        ["VsAxeAsync"] = "eigener Prüf-Ordner im Temp (axe-Prüfung der Verkaufsseite, T-0820b)",
        // T-0824: gerechnet wird in cache/dreid im Datenordner, gelöscht werden nur diese eigenen Zwischenordner; Exporte gehen über RzAtomic an den Ort, den die Person bestätigt (T-0813)
        ["DdWeg"] = "eigener Zwischenordner (Blender, FFmpeg, Einlesen)", ["SkTeilWeg"] = "eigene unvollständige Tondatei",
        ["DdBlendExport"] = "Export an einen gewählten Ort (Speichern unter)",
        ["MtFotoExport"] = "Export an einen gewählten Ort (Speichern unter)", ["FgFotoExport"] = "Export an einen gewählten Ort (Speichern unter)", ["RgKopie"] = "Export an einen gewählten Ort (Speichern unter)", ["SkPaket"] = "Export an einen gewählten Ort; gelöscht wird nur die eigene Zwischendatei",
        // T-0825i: gebaut wird in cache/dreid im Datenordner, gelöscht wird nur dort
        ["IbBauen"] = "baut das Setup im eigenen Zwischenordner, der Programmordner der Person wird nur gelesen", ["IbFuerExport"] = "baut im eigenen Zwischenordner; die fertige Datei geht über RzAtomic an einen freien Namen",
        ["KbEcht"] = "baut im eigenen Zwischenordner, startet im Übungsordner; Aufrufe nach draußen startet keine KI (KbKiDraussen)",
        ["PgServer"] = "legt eine neue Datei in den Ordner des eigenen Servers (File.Move ohne Ersetzen), gelöscht wird nur die eigene Teildatei",
        // T-0829e: Ergebnisse entstehen im eigenen Zwischenordner und erscheinen per File.Move ohne Ersetzen unter freiem Namen; gelöscht wird nur, was derselbe Lauf eben angelegt hat
        ["PwArbeiten"] = "neue Datei unter freiem Namen in „Ergebnisse“ (File.Move ohne Ersetzen), bei Abbruch nur eigene Dateien weg",
        ["PwKopie"] = "Ergebnis an einen gewählten Ort (Speichern unter)",
        ["ConLetterPdfNow"] = "neue Datei unter freiem Namen im Verträge-Ordner (File.Move ohne Ersetzen)", ["ConDocKopieren"] = "Kopie unter freiem Namen im Verträge-Ordner (File.Move ohne Ersetzen), das Original bleibt",
        ["GsStart"] = "legt eine von Hand geänderte spielserver.js im Ordner des eigenen Servers unter freiem Namen beiseite (File.Move ohne Ersetzen), eine eigene index.html bleibt (T-0825k B3)",
    };

    /// <summary>T-0808 S3: Kern-Methoden mit Plattenwirkung nur auf Trendo-eigenen Dateien (Speichern über Zwischendatei, Wiederherstellung, Downloads …).
    /// „Klasse.*“ gilt für die ganze Klasse.</summary>
    /// T-0808 Korrekturrunde 2 (S1): je Eintrag ein Grund; Klassen-Platzhalter „Klasse.*“ nur für reine Trendo-Speicher-/Sperrklassen.
    internal static readonly Dictionary<string, string> KernIntern = new()
    {
        ["AtomicFile.*"] = "reine Trendo-Speicher-/Sperrklasse (Zwischendatei, Protokoll, Sperre)",
        ["CrashLog.*"] = "reine Trendo-Speicher-/Sperrklasse (Zwischendatei, Protokoll, Sperre)",
        ["ProfileLock.*"] = "reine Trendo-Speicher-/Sperrklasse (Zwischendatei, Protokoll, Sperre)",
        ["TempDir.*"] = "reine Trendo-Speicher-/Sperrklasse (Zwischendatei, Protokoll, Sperre)",
        ["MpvSafe.*"] = "reine Trendo-Speicher-/Sperrklasse (Zwischendatei, Protokoll, Sperre)",
        ["CodeTreeOps.RescueText"] = "Rettung ungespeicherter Änderungen beim Ersetzen (T-0810): legt nur neu an (CreateNew, nie überschreiben) und löscht nur die eben selbst angelegte Teildatei, wenn das Schreiben scheitert",
        ["FolderSnapshot.Restore"] = "Sicherungskopie für Rückgängig des KI-Agenten (Trendo-Ordner)",
        ["FolderSnapshot.Take"] = "Sicherungskopie für Rückgängig des KI-Agenten (Trendo-Ordner)",
        ["ExtensionResultUndo.Undo"] = "Rückgängig eines Erweiterungs-Ergebnisses (nur von Trendo angelegte Dateien)",
        ["RechnungsBuchStore.RohSetzen"] = "Rückgängig-/Wiederholen-Stände des Rechnungsbuchs (Trendo-Datenordner)",
        ["Shop.ExportProductsCsv"] = "Rückgängig-Stände des Shop-Editors (Trendo-Datenordner)",
        ["Shop.SaveUndo"] = "Rückgängig-Stände des Shop-Editors (Trendo-Datenordner)",
        ["Shop.Undo"] = "Rückgängig-Stände des Shop-Editors (Trendo-Datenordner)",
        ["Shop.Undoable"] = "Rückgängig-Stände des Shop-Editors (Trendo-Datenordner)",
        ["WebDesignStates.Delete"] = "Stände/Varianten des Webdesigns für Rückgängig (Projektordner .stände)",
        ["WebDesignStates.DeleteVariant"] = "Stände/Varianten des Webdesigns für Rückgängig (Projektordner .stände)",
        ["WebDesignStates.Prune"] = "Stände/Varianten des Webdesigns für Rückgängig (Projektordner .stände)",
        ["WebDesignStates.Restore"] = "Stände/Varianten des Webdesigns für Rückgängig (Projektordner .stände)",
        ["WebDesignStates.WriteAtomic"] = "Stände/Varianten des Webdesigns für Rückgängig (Projektordner .stände)",
        ["SelfHealer.Restore"] = "Selbstheilung stellt Trendo-eigene Dateien wieder her",
        ["SelfHealer.Run"] = "Selbstheilung stellt Trendo-eigene Dateien wieder her",
        ["RunStore.Save"] = "Sicherung .bak der eigenen Laufliste",
        ["RunStore.TryRollback"] = "Sicherung .bak der eigenen Laufliste",
        ["SichereDatei.Schreiben"] = "Sicherung .bak beim Speichern",
        ["ProgramDocument.KeepVersion"] = "Wiederherstellungs-/Versionsdateien von Trendo",
        ["ProgramDocument.TryDelete"] = "Wiederherstellungs-/Versionsdateien von Trendo",
        ["ProgramLocks.TryDelete"] = "eigene Sperrdateien",
        ["PlanPhoto.Render"] = "ersetzt das eigene Vorschaufoto im Cache",
        ["Foley.Pack"] = "packt in einen eigenen Ausgabeordner",
        ["SitePage.Publish"] = "Veröffentlichung in den eigenen Seitenordner",
        ["CodeLernen.Testen"] = "eigener Testordner",
        ["ClaudeWeb.SkillPackage"] = "eigenes Skill-Paket (Zwischendatei)",
        ["CleanRoom.RunTestsAsync"] = "eigener Testordner",
        ["ExtensionCatalog.BuildLocal"] = "eigener Katalog-Zwischenordner",
        ["FreePort.RunAsync"] = "eigene Laufzeit-Kopie des Spiels",
        ["FreePort.Distribute"] = "verteilt mitgelieferte Laufzeit-Dateien",
        ["GameAssets.Add"] = "legt Asset-Kopien im Projekt ab bzw. eigene Downloads",
        ["GameAssets.DownloadGodot"] = "legt Asset-Kopien im Projekt ab bzw. eigene Downloads",
        ["MixamoBlender.Prep"] = "eigene Zwischendatei",
        ["MixamoUnreal.Stage"] = "bereitgestellte Kopie im Unreal-Projekt (eigene Dateien)",
        ["MixamoUnreal.Unstage"] = "bereitgestellte Kopie im Unreal-Projekt (eigene Dateien)",
        ["GameStudio.Copy"] = "schreibt das eigene Browser-Spiel",
        ["GameStudio.Save"] = "schreibt das eigene Browser-Spiel",
        ["GameRelease.CopyDir"] = "eigene Ausgabe beim Packen",
        ["GameRelease.Zip"] = "eigene Ausgabe beim Packen",
        ["GameRuns.Prune"] = "eigene Spielstände/Läufe",
        ["GameRuns.Save"] = "eigene Spielstände/Läufe",
        ["UnrealGame.CopyAnimalPacks"] = "kopiert mitgelieferte Pakete ins Unreal-Projekt",
        ["UnrealGame.CopyAnimals"] = "kopiert mitgelieferte Pakete ins Unreal-Projekt",
        ["UnrealGame.CopyClothes"] = "kopiert mitgelieferte Pakete ins Unreal-Projekt",
        ["UnrealNature.CopyTo"] = "kopiert mitgelieferte Pakete ins Unreal-Projekt",
        ["UnrealPackage.Zip"] = "eigene ZIP-Ausgabe",
        ["CaseStore.AddAttachment"] = "legt eine Kopie im Vorgang ab (Original bleibt)",
        ["CaseStore.AddIncoming"] = "legt eine Kopie im Vorgang ab (Original bleibt)",
        ["ExternalApps.Plan"] = "kopiert eigene Szenen-Vorlagen für OBS",
        ["PdfFormular.AddFields"] = "schreibt das Ergebnis in eine eigene Ausgabedatei (Original bleibt)",
        ["PdfFormular.Fill"] = "schreibt das Ergebnis in eine eigene Ausgabedatei (Original bleibt)",
        ["PdfTools.Compress"] = "schreibt in eine Ausgabedatei mit freiem Namen (PdfTools.Free/PwOut, Beside, DocScan.Unique), das Original bleibt",
        ["PdfTools.EditCopy"] = "schreibt in eine Ausgabedatei mit freiem Namen (PdfTools.Free/PwOut, Beside, DocScan.Unique), das Original bleibt",
        ["PdfTools.OcrSearchableAsync"] = "schreibt in eine Ausgabedatei mit freiem Namen (PdfTools.Free/PwOut, Beside, DocScan.Unique), das Original bleibt",
        ["PodShopStore.All"] = "Sicherung .kaputt einer unlesbaren eigenen Datei",
        ["PodOrderStore.All"] = "Sicherung .kaputt einer unlesbaren eigenen Datei",
        ["PodPendingStore.Clear"] = "eigene Warteliste",
        ["VideoEnhance.Enhance"] = "eigene Zwischendateien",
        ["VideoEnhance.TryDelete"] = "eigene Zwischendateien",
        ["VideoEdit.ExportAsync"] = "eigener Zwischenordner beim Export",
        ["VideoProxy.MakeAll"] = "eigene Vorschau-Kopien",
        ["Multicam.Sync"] = "eigene Zwischendatei",
        ["WebDesign.CopyImages"] = "Sicherung .bak bzw. Bilder/Schriften in den eigenen Export",
        ["WebDesign.ExportAssets"] = "Sicherung .bak bzw. Bilder/Schriften in den eigenen Export",
        ["WebDesign.Save"] = "Sicherung .bak bzw. Bilder/Schriften in den eigenen Export",
        ["WebDesignExport.BackupForeign"] = "eigener Exportordner (fremde Dateien werden vorher gesichert)",
        ["WebDesignExport.CopyBundle"] = "eigener Exportordner (fremde Dateien werden vorher gesichert)",
        ["WebDesignExport.DataScripts"] = "eigener Exportordner (fremde Dateien werden vorher gesichert)",
        ["WebDesignExport.RestoreForeign"] = "eigener Exportordner (fremde Dateien werden vorher gesichert)",
        ["WebDesignModel.Scripts"] = "Skripte in den eigenen Export",
        ["WebsiteMedia.CopyFrame"] = "Medien-Kopien im Website-Projekt",
        ["WebsiteMedia.Place"] = "Medien-Kopien im Website-Projekt",
        ["WebsiteModels.CopyCompanions"] = "Modell-Kopien im Website-Projekt",
        ["WebsiteModels.CopyShipped"] = "Modell-Kopien im Website-Projekt",
        ["WebsiteModels.Take"] = "Modell-Kopien im Website-Projekt",
        ["WebsiteStudio.Build"] = "eigener Build-Ordner",
        ["WebDesignAssets.Save"] = "Speichern über Zwischendatei (SafeFile)",
        ["WebDesignCms.Save"] = "Speichern über Zwischendatei (SafeFile)",
        ["WebDesignComponents.Save"] = "Speichern über Zwischendatei (SafeFile)",
        ["WebDesignTokens.Save"] = "Speichern über Zwischendatei (SafeFile)",
        ["WebDesignI18n.Texts"] = "eigene Übersetzungs-Zwischendatei",
        ["WebDesignI18n.AdoptProposal"] = "übernimmt einen Vorschlag; die Vorschlagsdatei ist danach überflüssig",
        ["WebDesignI18n.Block"] = "eigene Übersetzungs-Zwischendatei",
        ["WebDesignSite.WriteRaw"] = "Speichern über Zwischendatei (SafeFile)",
        ["WorkflowTaskPlan.Create"] = "eigene Aufgabenplanungs-Datei",
        ["WorkflowEngine.Lease"] = "eigene Sperrdatei des Ablaufs",
        ["WorkflowEngine.Load"] = "eigene Ablaufliste (Sicherung einer unlesbaren Datei)",
        ["WorkflowEngine.Release"] = "eigene Sperrdatei des Ablaufs",
        ["WorkflowEngine.RunLeasedAsync"] = "verschiebt/benennt Nutzerdateien – abgesichert durch die Ablauf-Freigabe (ApprovalGate) und den Knopf „Ausführen“ (wf-run-*, in der Liste)",
        ["AgentCenter.RunForWorkflowAsync"] = "kopiert die Auslöser-Datei in den eigenen Lauf-Ordner",
        ["ForensicsLab.Add"] = "legt eine Beweis-Kopie im Labor ab (Original bleibt)",
        ["Ooxml.StripOfficeMeta"] = "schreibt die Kopie „…-ohne-metadaten“ neben die Datei (ersetzt nur eine frühere solche Kopie), das Original bleibt",
        ["DocVersions.ExportPackage"] = "eigenes Paket (Zwischendatei)",
        ["BusinessLaunch.Backup"] = "eigene Ausgaben (Site, Paket, Sicherung)",
        ["BusinessLaunch.BuildSite"] = "eigene Ausgaben (Site, Paket, Sicherung)",
        ["BusinessLaunch.Package"] = "eigene Ausgaben (Site, Paket, Sicherung)",
        ["FinanceExtra.TaxExport"] = "eigene Zwischendatei beim Export",
        ["Ledger.RecoveryNoteSeen"] = "eigener Hinweis-Merker",
        ["ModelConverter.ToGlb"] = "eigene Zwischendatei",
        ["MediaFields.Write"] = "kopiert die Quelle als neue Fassung „medien/v<n>/…“ ins Projekt, das Original bleibt",
        ["StudioAgentsExport.Write"] = "eigene Zwischendatei",
        ["StudioMcp.EnsureProjectConfig"] = "Sicherung .kaputt der eigenen Konfiguration",
        ["GameForge.ExportSkills"] = "kopiert mitgelieferte Skills",
        ["DevBuild.CopyProject"] = "eigener Build-Ordner",
        ["DevBuild.FreshOut"] = "eigener Build-Ordner",
        ["CodeKiChange.Write"] = "eigene Zwischendatei",
        ["LicenseFetchAdapter.Commit"] = "eigener Lizenz-Zwischenordner",
        ["LicenseFetchAdapter.SideEffect"] = "eigener Lizenz-Zwischenordner",
        ["DataLocation.MigrateLegacy"] = "kein Knopf: einmaliger Umzug des alten Datenordners beim Start; verschiebt nur, wenn am Ziel nichts liegt",
        ["ClaudeDocs.Write"] = "Speichern über Zwischendatei",
        ["ResearchDesk.SetKeep"] = "verschiebt Funde zwischen „behalten“ und Zwischenablage der Sitzung (Trendo-Ordner)",
        ["VoiceBank.Delete"] = "entfernt beim Lernen nur die gerade angelegte, fehlgeschlagene Stimme",
        ["BlenderLink.DropRecovery"] = "eigene Wiederherstellungsdateien",
        ["BlenderLink.OpenOrphan"] = "eigene Wiederherstellungsdateien",
        ["BlenderLink.TakeRecovery"] = "eigene Wiederherstellungsdateien",
        ["PhoneTransfer.ReceiveAsync"] = "halb empfangene Dateien bei Abbruch",
        ["PhoneTransfer.Defuse"] = "entschärft empfangene ausführbare Dateien (Umbenennen der eigenen Ablage)",
        ["GameLibrary.DownloadAsync"] = "eigener Download",
        ["FreeModels.Download"] = "eigene Downloads/Kopien",
        ["FreeModels.Pickup"] = "eigene Downloads/Kopien",
        ["AssetLibrary.AddLocal"] = "legt eine Kopie in der eigenen Bibliothek ab",
        ["AssetLibrary.Download"] = "eigener Download",
        ["KiModel.SelectAuto"] = "eigene Auswahl-Datei",
        ["MailStore.TryDelete"] = "eigene Zwischendatei",
        ["GitHubApps.Install"] = "Programm einrichten – Software-Regel T-0764",
        ["DependencyManager.InstallAsync"] = "Programm einrichten – Software-Regel T-0764",
        ["KiLibraryStore.InstallModelFile"] = "KI-Modelle einrichten – Software-Regel T-0764",
        ["KiLibraryStore.InstallRuntime"] = "KI-Modelle einrichten – Software-Regel T-0764",
        ["KiLibraryStore.Reject"] = "KI-Modelle einrichten – Software-Regel T-0764",
        ["Software.InstallPortable"] = "Programm einrichten – Software-Regel T-0764",
        ["Software.SetStartupEnabled"] = "Autostart-Verknüpfung (Einstellung)",
        ["Software.Writable"] = "Schreibprobe",
        ["ExtensionStore.SetEnabled"] = "Schalter-Datei",
        ["ExtensionStore.RevokeRights"] = "Rechte-Datei",
        ["ExtensionStore.PurgeLegacyCache"] = "alter Zwischenspeicher",
        ["WebDesignMods.Install"] = "Mod einrichten – Software-Regel",
        ["WebDesignMods.Prepare"] = "eigener Prüf-Ordner",
        ["WebPublishing.ToFolder"] = "nur mit Freigabe (ApprovalGate, approvalId)",
        ["TileConsent.Revoke"] = "Einstellung (Kartenkacheln)",
        ["ExtensionSandbox.DefineDataApi"] = "eigener Datenordner der Erweiterung",
        ["McuCli.BauenAsync"] = "eigener, zufällig benannter Zwischenordner trendo-mcu-… im Temp (T-0823b); wirken tut mc-plan-ja (gekennzeichnet)",
        ["IntelligenceCore.ClearHistory"] = "(Knopf ask-history-clear steht in der Liste)",
    };

    /// <summary>Knöpfe, die der Scan meldet, die aber keine Nutzerdateien anfassen (geprüft in T-0808, Grund steht dabei).</summary>
    internal static readonly Dictionary<string, string> Ausnahmen = new()
    {
        // T-0819 3D-Druck: nur Trendos eigene Dateien im Datenordner 3d-druck, keine Dateien der Person
        ["print-prepare"] = "schreibt nur die eigene Ausgabe (.gcode.3mf) und Zwischendateien im Trendo-Ordner 3d-druck",
        ["print-go"] = "bereitet vor wie „print-prepare“ (eigene Ausgabe im Trendo-Ordner); gedruckt wird erst nach der Bestätigungskarte",
        ["print-cert-reset"] = "löscht nur Trendos gemerkten Zertifikat-Fingerabdruck des Druckers (3d-druck/zertifikat-*.txt); Erklärung steht daneben",
        ["print-fleet-del-*"] = "entfernt nur Trendos eigene Druckerdaten (Eintrag, Zugangscode, Zertifikat-Pin, drucker.json), keine Dateien der Person",
        ["print-queue-del-*"] = "nimmt einen Auftrag aus der Warteschlange und löscht nur Trendos eigene Kopie (3d-druck/warteschlange/<id>), die Originaldatei bleibt",
        ["print-queue-next"] = "startet erst nach „Platte ist frei“; danach löscht Trendo nur die eigene Kopie des fertigen Auftrags (3d-druck/warteschlange/<id>)",
        ["print-cal-test-*"] = "schreibt nur ein neues Testmodell in Trendos Ordner 3d-druck/kalibrierung",
        ["print-ip-accept"] = "ändert nur Trendos eigene Druckerdaten (drucker.json, Druckerliste) nach ausdrücklicher Bestätigung",
        ["prog-recover-yes"] = "übernimmt die gerettete Fassung ins Dokument, die Rettungsdatei ist danach überflüssig",
        ["prog-recover"] = "Karte, die Knöpfe darin sind einzeln geprüft",
        ["prog-rescue-*"] = "rettet eine beschädigte Datei als Kopie, löscht nichts",
        ["prog-tab-close-*"] = "schließt einen Reiter (Wiederherstellung von Trendo)",
        ["claude-chat-del-no"] = "Nein – nichts passiert",
        ["fb-nuke-no"] = "Abbrechen – nichts passiert",
        ["ext-ask-no"] = "Nein – nur eigene Wartedatei",
        ["ms-stem-get-*"] = "legt die getrennte Spur als neues Lied an (eigene Ausgabe)",
        ["ms-stem-save"] = "speichert die Mischung als neues Lied; danach fällt nur die eigene Notsicherung weg",
        ["vollpaket-install"] = "Installation – Software-Regel T-0764 und Freigabe",
        ["disk-trash"] = "schaltet nur die Rückfrage scharf; gelöscht wird erst mit „disk-trash-yes“ (gekennzeichnet)",
        ["photos-apply"] = "erster Klick fragt nur nach; ausgeführt wird mit „photos-apply-yes“ (gekennzeichnet)",
        ["zip-unpack"] = "entpackt nur in neue Dateien; gibt es sie schon, fragt Trendo – „Ersetzen“ ist gekennzeichnet (zip-conflict-replace)",
        ["zip-pack"] = "legt eine neue ZIP-Datei an; gibt es sie schon, fragt Trendo – „Ersetzen“ ist gekennzeichnet (zip-conflict-replace)",
        ["builder-page-del"] = "Seite im Dokument des Seitenbaukastens, rückgängig machbar (Namensgleichheit mit Notebook.DeletePage)",
        ["delete"] = "Eintrag des Dateibaum-Menüs, heißt dort „<präfix>-tree-delete“ – Dateibaum-Muster (T-0806)",
        ["ms-ctx-*"] = "Kontextmenü eines Lieds; der Eintrag „Löschen“ heißt „ms-ctx-*-delete“ und ist gekennzeichnet",
        ["ms-rename-ok"] = "ändert nur den Titel in der Liederliste, die Datei bleibt",
        ["proj-rename-go"] = "ändert nur den Anzeigenamen des Projekts, der Ordner bleibt",
        ["new-odt"] = "löscht nur die eigene Zwischendatei (DOCX vor ODT)",
        ["png"] = "Export „Neuestes Bild“ an den im Dialog gewählten Ort (Speichern unter)",
        ["mp4"] = "Export „Neuestes Video“ an den im Dialog gewählten Ort (Speichern unter)",
    };

    internal sealed record Methode(string Datei, string Body, bool Ui, string Klasse, string Params = "");
    static readonly Regex ClassDecl = new(@"\b(?:class|record|struct)\s+(\w+)");
    static readonly Regex PropDecl = new(@"(?:public|private|internal|protected|readonly|static)\s+(?:(?:readonly|static|required)\s+)*([A-Z]\w+)\??\s+(_?[A-Za-z]\w*)\s*(?:=>|\{\s*get|=(?!=)|;)");
    static readonly Regex InstCall = new(@"(?<![\w])(?:_core\.)?(_?[A-Za-z]\w*)\.(\w+)\s*\(");
    static readonly Regex StaticCall = new(@"(?<![\w.])([A-Z]\w+)\.(\w+)\s*\(");
    internal sealed record Fund(string Name, string Ort, string Warum);

    internal static string Block(string t, int j)
    {
        var n = t.Length;
        while (j < n && char.IsWhiteSpace(t[j])) j++;
        if (j + 1 < n && t[j] == '=' && t[j + 1] == '>') j += 2;
        while (j < n && char.IsWhiteSpace(t[j])) j++;
        if (j < n && t[j] == '{')
        {
            var d = 0;
            for (var k = j; k < n; k++) { if (t[k] == '{') d++; else if (t[k] == '}' && --d == 0) return t[j..(k + 1)]; }
            return t[j..];
        }
        var depth = 0;
        for (var k = j; k < n; k++)
        {
            var c = t[k];
            if (c is '(' or '{' or '[') depth++;
            else if (c is ')' or '}' or ']') { if (--depth < 0) return t[j..k]; }
            else if (c is ';' or ',' && depth == 0) return t[j..k];
        }
        return t[j..];
    }
    internal static int Close(string t, int i) { var d = 0; for (var k = i; k < t.Length; k++) { if (t[k] == '(') d++; else if (t[k] == ')' && --d == 0) return k; } return t.Length - 1; }

    static List<string> Hits(string body)
    {
        var l = new List<string>();
        foreach (Match m in Disk.Matches(body))
        {
            var s = body.LastIndexOf('\n', Math.Max(0, m.Index - 1)) + 1; var e = body.IndexOf('\n', m.Index + m.Length); if (e < 0) e = body.Length;
            if (!TempLine.IsMatch(body[s..e])) l.Add(m.Value.TrimEnd('('));
        }
        return l;
    }

    internal static Dictionary<string, List<Methode>> Methods(Dictionary<string, string> src)
    {
        var all = new Dictionary<string, List<Methode>>();
        foreach (var (f, t) in src)
        {
            // Typen mit ihrem Block (innerster Typ, der die Methode umschließt – verschachtelte Records ohne Körper zählen nicht)
            var classes = new List<(int Start, int End, string Value)>();
            foreach (Match c in ClassDecl.Matches(t))
            {
                var b = t.IndexOf('{', c.Index); var semi = t.IndexOf(';', c.Index);
                if (b < 0 || (semi >= 0 && semi < b)) continue;
                var d = 0; var end = t.Length;
                for (var q = b; q < t.Length; q++) { if (t[q] == '{') d++; else if (t[q] == '}' && --d == 0) { end = q; break; } }
                classes.Add((b, end, c.Groups[1].Value));
            }
            foreach (Match m in Head.Matches(t))
            {
                var name = m.Groups[2].Value; if (Keyword.Contains(name)) continue;
                var e = Close(t, m.Index + m.Length - 1) + 1; var k = e;
                while (k < t.Length && char.IsWhiteSpace(t[k])) k++;
                if (k >= t.Length || !(t[k] == '{' || (t[k] == '=' && k + 1 < t.Length && t[k + 1] == '>'))) continue;
                var klasse = classes.Where(c => c.Start < m.Index && m.Index < c.End).OrderByDescending(c => c.Start).FirstOrDefault().Value ?? "";
                (all.TryGetValue(name, out var l) ? l : all[name] = []).Add(new(f, Block(t, k), UiType.IsMatch(m.Groups[1].Value), klasse, t[(m.Index + m.Length)..(e - 1)]));
            }
        }
        return all;
    }

    /// <summary>Alle Knöpfe mit Plattenwirkung laut Scan (ohne Ausnahmen/Intern).</summary>
    internal static List<Fund> Scan()
    {
        var app = Load("Trendo.App"); var core = Load("Trendo.Core");
        var cm = Methods(core); var am = Methods(app);
        // T-0808 Korrektur S3, Stufe 2: Kern-Methoden mit Plattenwirkung über ihren Körper (File/Directory.Delete/Move/Replace, SafeFile, Papierkorb,
        // File.Copy überschreibend) – nicht über Verben im Namen. Eine Ebene innerhalb des Kerns (Aufruf einer solchen Methode derselben Klasse oder Klasse.Methode).
        var coreDirect = cm.SelectMany(kv => kv.Value.Where(x => x.Klasse.Length > 0 && x.Klasse != kv.Key && Hits(x.Body).Count > 0).Select(x => (x.Klasse, Name: kv.Key))).ToHashSet();
        var coreBody = new HashSet<(string Klasse, string Name)>(coreDirect);
        coreBody.RemoveWhere(c => KernIntern.ContainsKey(c.Klasse + "." + c.Name) || KernIntern.ContainsKey(c.Klasse + ".*"));
        // Stufe 1 (zusätzlich, Aufrufe ohne bekannten Typ): Verb im Namen und die Plattenwirkung direkt im eigenen Körper
        var verbDisk = coreDirect.Where(coreBody.Contains).Select(c => c.Name).Where(n => Verb.IsMatch(n) && !Mehrdeutig.Contains(n)).ToHashSet();
        // Instanz-Aufrufe „x.Name(“: Typ von x über Deklarationen von Eigenschaften/Feldern in App und Kern („SongLibrary Songs =>“, „FileBrowser Files“);
        // mehrdeutige Namen (verschiedene Typen) zählen nicht
        var types = new Dictionary<string, HashSet<string>>();
        foreach (var t in app.Values.Concat(core.Values))
            foreach (Match m in PropDecl.Matches(t)) (types.TryGetValue(m.Groups[2].Value, out var h) ? h : types[m.Groups[2].Value] = []).Add(m.Groups[1].Value);
        string? TypeOf(string recv) => types.TryGetValue(recv, out var h) && h.Count == 1 ? h.First() : null;
        List<string> Effect(string body) => [.. Hits(body),
            .. StaticCall.Matches(body).Where(m => coreBody.Contains((m.Groups[1].Value, m.Groups[2].Value))).Select(m => m.Groups[1].Value + "." + m.Groups[2].Value),
            .. DotCall.Matches(body).Select(m => m.Groups[1].Value).Where(verbDisk.Contains).Select(n => "." + n), // zusätzlich: Verb im Namen (Stufe 1)
            .. InstCall.Matches(body).Where(m => TypeOf(m.Groups[1].Value) is { } ty && coreBody.Contains((ty, m.Groups[2].Value))).Select(m => TypeOf(m.Groups[1].Value) + "." + m.Groups[2].Value),
            .. Qual.Matches(body).Select(m => m.Groups[1].Value)];
        // direkte Methoden: eindeutig definiert, keine Oberflächen-Bauer, nicht als intern geprüft
        var direct = am.Where(kv => kv.Value.Count == 1 && !kv.Value[0].Ui && !Intern.ContainsKey(kv.Key) && Effect(kv.Value[0].Body).Count > 0).Select(kv => kv.Key).ToHashSet();
        var disk = new HashSet<string>(direct);
        foreach (var (n, l) in am)
            if (l.Count == 1 && !l[0].Ui && !Intern.ContainsKey(n) && Call.Matches(l[0].Body).Any(m => direct.Contains(m.Groups[1].Value))) disk.Add(n);
        // mehrfach definierte Namen (lokale Funktionen wie „Commit“): die Definition in derselben Datei zählt, wenn sie dort eindeutig ist (eine Ebene)
        var perFile = am.SelectMany(kv => kv.Value.Where(x => !x.Ui && !Intern.ContainsKey(kv.Key)).GroupBy(x => x.Datei).Where(g => g.Count() == 1 && Effect(g.First().Body).Count > 0).Select(g => (g.Key, kv.Key))).ToHashSet();
        string? Why(string body, string file)
        {
            var e = Effect(body);
            var via = Call.Matches(body).Select(m => m.Groups[1].Value).Concat(Ident.Matches(body).Select(m => m.Groups[1].Value)).Where(n => disk.Contains(n) || perFile.Contains((file, n))).Distinct().ToList();
            return e.Count + via.Count == 0 ? null : string.Join(",", e.Concat(via).Distinct());
        }
        static int Line(string t, int i) => t.Take(i).Count(c => c == '\n') + 1;
        static string Pattern(string lit) => Regex.Replace(lit.TrimStart('$').Trim('"'), @"\{[^}]*\}", "*");
        var found = new List<Fund>();
        foreach (var (f, t) in app)
        {
            foreach (Match m in Ctrl.Matches(t))
            {
                var seg = t.Substring(m.Index + m.Length, Math.Min(8000, t.Length - m.Index - m.Length));
                var h = Regex.Match(seg, @"\b" + Regex.Escape(m.Groups[1].Value) + @"\.(Click|IsCheckedChanged)\s*\+=\s*");
                if (h.Success && Why(Block(seg, h.Index + h.Length), f) is { } w) found.Add(new(Pattern(m.Groups[2].Value), $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
            foreach (Match m in Helper.Matches(t))
            {
                if (KeinHelfer.Contains(m.Groups[1].Value)) continue;
                var p = t.IndexOf('(', m.Index); var args = t[p..(Close(t, p) + 1)];
                if (Why(args, f) is { } w) found.Add(new(Pattern(m.Groups[2].Value), $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
            foreach (Match m in Tuple.Matches(t))
            {
                var p = m.Index; var tup = t[p..(Close(t, p) + 1)];
                if (Why(tup, f) is { } w) found.Add(new("*-" + m.Groups[1].Value, $"{Path.GetFileName(f)}:{Line(t, m.Index)}", w));
            }
        }
        // nur Namen, die wie Element-Namen aussehen (Kleinbuchstaben, Ziffern, Bindestrich, *) – Beschriftungen von Abschnitten und Karten sind keine Knöpfe
        return found.Where(x => Regex.IsMatch(x.Name, @"^[a-z0-9*][a-z0-9*-]*$")).ToList();
    }

    /// <summary>Gekennzeichnet? Neu: <c>ClaudeActions.DiskEffect</c> (zentrale Liste). Alter Stand ohne diese Methode: nur das Dateibaum-Muster von T-0806.</summary>
    internal static bool Marked(string pattern)
    {
        var de = typeof(ClaudeActions).GetMethod("DiskEffect", BindingFlags.Public | BindingFlags.Static);
        bool Is(string n) => de is not null ? (bool)de.Invoke(null, [n])! : ClaudeActions.FileOperation(n);
        if (pattern.StartsWith("*-", StringComparison.Ordinal)) // Kontextmenü-Eintrag („id“ hinter einem Präfix)
        {
            var list = typeof(ClaudeActions).GetField("PlattenKnoepfe", BindingFlags.Public | BindingFlags.Static)?.GetValue(null) as System.Collections.IEnumerable;
            return list?.Cast<object>().Select(o => (string)o.GetType().GetProperty("Muster")!.GetValue(o)!).Any(mu => mu.EndsWith(pattern[1..], StringComparison.Ordinal) && Is(mu.Replace("*", "1", StringComparison.Ordinal))) == true;
        }
        var s = pattern.Replace("*", "1", StringComparison.Ordinal);
        return Is(s) || Is(s + "-1") || Is(s + "1");
    }

    static bool Excepted(string pattern) => Ausnahmen.ContainsKey(pattern);

    /// <summary>T-0809 (Gegenprüfung H2): Einträge des Dateibaum-Menüs (<c>CodeTreeHook</c> in MainWindow.Kontextmenues.cs) heißen dort
    /// „&lt;präfix&gt;-tree-&lt;id&gt;“. Sie gelten nur dann als gekennzeichnet, wenn sie aus genau dieser Datei stammen UND „*-tree-&lt;id&gt;“ in der
    /// zentralen Liste steht – keine globale Ausnahme für das Wort (ein „undo“ anderswo bleibt rot).</summary>
    internal static bool BaumEintrag(Fund f) => f.Ort.StartsWith("MainWindow.Kontextmenues.cs:", StringComparison.Ordinal) && Marked("*-tree-" + f.Name);

    [Fact(DisplayName = "T-0808 Punkt 3 Wächter: jeder Knopf, der auf der Platte löscht, verschiebt, umbenennt oder überschreibt, steht in der zentralen Liste (oder ist mit Grund als intern geprüft)")]
    public void Neue_Plattenknoepfe_sind_gekennzeichnet()
    {
        var found = Scan();
        Assert.True(found.Count >= 30, "Der Scan findet zu wenig – Muster kaputt? " + found.Count);
        var bad = found.Where(f => !Excepted(f.Name) && !Marked(f.Name) && !BaumEintrag(f)).Select(f => $"{f.Name} ({f.Ort}: {f.Warum})").Distinct().OrderBy(x => x, StringComparer.Ordinal).ToList();
        Assert.True(bad.Count == 0, $"{bad.Count} Knöpfe mit Wirkung auf der Platte ohne Kennzeichnung in ClaudeActions.PlattenKnoepfe:\n" + string.Join("\n", bad));
    }

    [Fact(DisplayName = "T-0808 Punkt 1: Bestandsaufnahme – alle Funde des Scans mit Ort, Wirkung und Einordnung (gekennzeichnet, Ausnahme mit Grund) in die Testausgabe")]
    public void Bestandsaufnahme()
    {
        var found = Scan();
        foreach (var g in found.GroupBy(f => f.Name).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var f = g.First();
            var te = typeof(ClaudeActions).GetMethod("DiskEffectText", BindingFlags.Public | BindingFlags.Static);
            string? T(string n) => te?.Invoke(null, [n]) as string;
            var art = Marked(g.Key) ? "gekennzeichnet: " + (T(g.Key.Replace("*", "1", StringComparison.Ordinal)) ?? T(g.Key.Replace("*", "1", StringComparison.Ordinal) + "-1") ?? "Kontextmenü-Eintrag")
                : Ausnahmen.TryGetValue(g.Key, out var why) ? "Ausnahme: " + why : "UNGEKENNZEICHNET";
            log.WriteLine($"{g.Key} | {string.Join(", ", g.Select(x => x.Ort).Distinct())} | {f.Warum} | {art}");
        }
        log.WriteLine($"{found.Select(f => f.Name).Distinct().Count()} Knöpfe, {Intern.Count} interne Methoden geprüft");
        Assert.NotEmpty(found);
    }

    [Fact(DisplayName = "T-0808 Korrekturrunde 2 (S1): interne Kern-Stellen haben je Eintrag einen Grund; Klassen-Platzhalter nur für reine Speicherklassen; Abläufe, Datenordner, PDF, Office, Medien nicht pauschal")]
    public void KernIntern_mit_Grund()
    {
        string[] speicher = ["AtomicFile", "CrashLog", "TempDir", "ProfileLock", "MpvSafe"];
        foreach (var (k, grund) in KernIntern)
        {
            Assert.True(grund.Length >= 10, $"{k}: Grund fehlt");
            if (k.EndsWith(".*", StringComparison.Ordinal)) Assert.Contains(k[..^2], speicher);
        }
        foreach (var klasse in new[] { "WorkflowEngine", "DataLocation", "PdfTools", "Ooxml", "MediaFields" }) Assert.False(KernIntern.ContainsKey(klasse + ".*"), klasse + " pauschal ausgenommen");
        Assert.Contains("ApprovalGate", KernIntern["WorkflowEngine.RunLeasedAsync"]);
        Assert.True(ClaudeActions.DiskEffect("wf-run-0"), "Ablauf ausführen (verschiebt/benennt Nutzerdateien) nicht in der Liste");
        Assert.False(ClaudeActions.DiskEffect("wf-dry-0")); // Probelauf ändert nichts
    }

    [Fact(DisplayName = "T-0808 Punkt 3: die Ausnahmen und internen Stellen des Wächters gibt es noch (sonst wären sie stille Lücken)")]
    public void Ausnahmen_gibt_es_noch()
    {
        var app = string.Join("\n", Load("Trendo.App").Values);
        foreach (var m in Intern.Keys) Assert.True(Regex.IsMatch(app, @"\b" + Regex.Escape(m) + @"\s*\("), $"interne Methode {m} gibt es nicht mehr – aus T0808PlattenWaechter.Intern streichen");
        foreach (var a in Ausnahmen.Keys) Assert.True(app.Contains(a.Split('*')[0].TrimEnd('-'), StringComparison.Ordinal), $"Ausnahme {a} gibt es nicht mehr");
    }
}
