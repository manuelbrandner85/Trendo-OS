using System.Text.Json;

namespace Trendo.Core;

/// <summary>Persönliche Einstellungen aus der Ersteinrichtung (settings.json im Benutzerdatenordner).</summary>
public sealed class UserSettings
{
    /// <summary>SYS-13-P20: Dateiformat-Version; ältere Dateien werden beim Laden angehoben.</summary>
    public int FormatVersion { get; set; } = Sys.Quality.SettingsFormat;
    public string Name { get; set; } = "";
    /// <summary>B1: Profilbild – „emoji:🦊“ oder „bild“ (liegt als profil/bild.png im Datenordner).</summary>
    public string Avatar { get; set; } = "emoji:🙂";
    /// <summary>B3: gewählte Interessen (siehe <see cref="Interests"/>).</summary>
    public List<string> Interests { get; set; } = [];
    /// <summary>B7: Kinderprofil – einfache Bedienung, Installieren nur durch Erwachsene.</summary>
    public bool Child { get; set; }
    /// <summary>B5: Handy-Zugang beim Start automatisch einschalten (nur wenn ein Handy verbunden ist).</summary>
    public bool PhoneAutoStart { get; set; } = true;
    /// <summary>B8: Dokumente und Bilder aus Windows in der Trendo-Suche finden (nichts wird kopiert).</summary>
    public bool SearchWindowsFolders { get; set; }
    public string Language { get; set; } = "de-DE";
    public string ProjectsFolder { get; set; } = "";
    public string Theme { get; set; } = "dunkel";          // dunkel | hell | kontrast | system (wie Windows)
    public string Accent { get; set; } = "#C9A227";
    /// <summary>Wunsch 02.11.2026: Bedienstil – trendo (eigen), windows, mac, linux. Nachempfunden, keine fremden Symbole, Schriften oder Logos.</summary>
    public string Style { get; set; } = "trendo";
    public static readonly string[] Styles = ["trendo", "windows", "mac", "linux"]; // Gold (Wunsch 02.11.2026: Gold statt Blau)
    /// <summary>Stand des Aussehens: ab 2 ist Gold die Vorgabe – frühere Vorgabe Blau wird einmalig umgestellt.</summary>
    public int LookVersion { get; set; }
    public string Wallpaper { get; set; } = "graphit"; // T-0816 (D4): ruhiger Standard, die bisherigen Hintergründe bleiben wählbar
    public bool WallpaperByTime { get; set; }
    /// <summary>Akzentfarbe folgt dem Hintergrund (Orbit, Abendrot und Bergsee → Blau, Morgen → Bernstein, Polarlicht → Türkis, Wellen → Violett).</summary>
    public bool AccentFromWallpaper { get; set; }
    public bool ReduceMotion { get; set; }
    /// <summary>T-0107 Leistungsprofil: auto (Raspberry Pi/ARM → sparsam), hoch (alle Effekte), sparsam (ohne Unschärfe, Schatten und Animationen).</summary>
    public string PowerProfile { get; set; } = "auto";
    public static readonly string[] PowerProfiles = ["auto", "hoch", "sparsam"];
    public bool IsLowPower(bool arm) => PowerProfile == "sparsam" || (PowerProfile is not "hoch" && arm);
    /// <summary>SYS-12: Mindestschriftgröße in pt (0 = wie gestaltet), Leichte Sprache, Farbblind-Symbole, leise Meldungen, einfacher Modus, Fensterplatz.</summary>
    public int FontMin { get; set; }
    /// <summary>Alle Studios, Runde 10: gut lesbare Schrift („“ = Standard, „atkinson“).</summary>
    public string ReadFont { get; set; } = "";
    public bool EasyLanguage { get; set; }
    public bool ColorBlind { get; set; }
    public string NotifyStyle { get; set; } = "normal";
    /// <summary>Größere Knöpfe (Bedienhilfe). Hieß früher „Einfacher Modus“; die Wahl „Einfach“ ist seit T-0616 allein die Bedienstufe <see cref="Level"/>.</summary>
    public bool SimpleMode { get; set; }
    /// <summary>E3 (T-0616): Dokumente der Programme werden nach jeder Änderung selbst gespeichert (Versionen sichern frühere Stände).</summary>
    public bool AutoSave { get; set; } = true;
    /// <summary>E12 (T-0616): Teile des Desktops, die „Einfach“ ausblendet, die die Person aber selbst wieder eingeblendet hat.</summary>
    public List<string> ShownTiles { get; set; } = [];
    /// <summary>E5 (T-0616): zuletzt bearbeitetes Dokument je Programm (Seite → Datei) für „Weitermachen“.</summary>
    public Dictionary<string, string> LastProgramDoc { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Masterprompt 131: Bedienstufe der Programme – einfach | erweitert | profi (siehe <see cref="Programs.UserLevel"/>).
    /// Seit 04.11.2026 (Nutzerwunsch „Einfach zuerst“) starten neue Nutzer mit „einfach“; eine gespeicherte Wahl bleibt erhalten.</summary>
    public string Level { get; set; } = "einfach";
    /// <summary>Vorschläge, zu denen „Nein“ gesagt wurde (oder die erledigt sind) – erscheinen nicht wieder.</summary>
    public List<string> DismissedSuggestions { get; set; } = [];
    /// <summary>Posteingang: lokal gemerkte Nachrichten (IMAP-UID) – auf dem Server ändert sich nichts.</summary>
    public List<long> MailFlagged { get; set; } = [];
    /// <summary>Fotoalbum: zusätzliche Ordner mit Fotos (neben „Bilder“ und dem Projektordner).</summary>
    public List<string> PhotoFolders { get; set; } = [];
    public int[]? WindowRect { get; set; }
    /// <summary>Startmenü: angeheftete Studios (IDs) und zuletzt benutzte Seiten (neueste zuerst).</summary>
    public List<string> PinnedStudios { get; set; } = [];
    /// <summary>Paket F (Profi-Rahmen): eingeklappte Bereiche je Programm, z. B. „bildbearbeitung:werkzeuge“.</summary>
    public List<string> HiddenPanels { get; set; } = [];
    /// <summary>T-0822 (Wunsch 06.12.2026 „oben nur die Leisten wie bei Windows“): Knopfleiste (Menüband mit Gruppen-Knöpfen) unter der Menüleiste der Programme.
    /// Standard aus – alle Befehle stehen in der Menüleiste; unter „Ansicht ▸ Knopfleiste anzeigen“ lässt sie sich wieder einschalten.</summary>
    public bool Knopfleiste { get; set; }
    /// <summary>T-0816b (D6): Studios (IDs), in denen die KI-Zeile eingeklappt ist – je Studio gemerkt.</summary>
    public List<string> KiZeileEingeklappt { get; set; } = [];
    /// <summary>T-0816c (D3, freigegeben 04.12.2026): Symbole in Leiste und Desktop-Kacheln – „schlicht“ (Linien-Symbole auf Graphit, Standard,
    /// auch für bestehende Einstellungen ohne diesen Eintrag) oder „foto“ (die bisherigen Foto-Symbole, Entscheidung S3 vom 13.11.2026).</summary>
    public string Symbole { get; set; } = "schlicht";
    /// <summary>Wunsch 27.10.2026: Symbole auf dem Desktop (Studio-IDs oder „page:Seite“). Standard: leer – der Desktop ist aufgeräumt.</summary>
    public List<string> DesktopIcons { get; set; } = [];
    /// <summary>T-0828c: Anordnung und Aussehen der Desktop-Symbole (Raster, freie Plätze, Ordner, eigene Namen, Größen). Standard = der bisherige Desktop.</summary>
    public Shell.DesktopLook DesktopLook { get => _desktopLook; set => _desktopLook = value ?? new(); }
    private Shell.DesktopLook _desktopLook = new();
    public List<string> RecentPages { get; set; } = [];
    /// <summary>T-0201: zuletzt gewählte Dateien je Seite (neueste zuerst).</summary>
    public Dictionary<string, List<string>> RecentFiles { get; set; } = [];
    public List<string> StudioPacks { get; set; } = [];
    public List<string> HiddenTiles { get; set; } = [];
    public List<string> DockOrder { get; set; } = [];
    public List<string> TileOrder { get; set; } = [];
    public List<string> WidgetOrder { get; set; } = [];

    /// <summary>Sortiert nach gespeicherter Reihenfolge; Unbekanntes behält die Standardposition am Ende.</summary>
    public static List<T> Ordered<T>(IEnumerable<T> items, Func<T, string> id, IList<string> order) =>
        items.Select((x, i) => (x, i)).OrderBy(t => order.IndexOf(id(t.x)) is var k && k >= 0 ? k : order.Count + t.i).Select(t => t.x).ToList();

    /// <summary>Verschiebt ein Element um eine Position (−1 = nach vorn, +1 = nach hinten) und speichert die vollständige Reihenfolge.</summary>
    public static List<string> Move(IList<string> current, string item, int delta)
    {
        var l = current.ToList(); var i = l.IndexOf(item); var j = i + delta;
        if (i < 0 || j < 0 || j >= l.Count) return l;
        (l[i], l[j]) = (l[j], l[i]); return l;
    }
    public List<string> SeenHints { get; set; } = [];
    public bool AutoUpdate { get; set; } = true;
    /// <summary>U3: wann ein geladenes Update installiert wird – „sofort“, „start“ (beim nächsten Start) oder „nacht“.</summary>
    public string UpdateWhen { get; set; } = "sofort";
    /// <summary>Stand der Update-Regel: 1 = „sofort mit Countdown“ ist eingestellt (Wunsch 01.11.2026); ältere Einstellungen werden einmal umgestellt.</summary>
    public int UpdatePolicy { get; set; }
    public int UpdateHour { get; set; } = 3;
    /// <summary>U4: zuletzt gesehene Version (für „Was ist neu?“).</summary>
    public string LastSeenVersion { get; set; } = "";
    public int BackupEveryHours { get; set; } = 24;
    public bool SetupDone { get; set; }
    /// <summary>Bis zu welchem Schritt die Ersteinrichtung erledigt ist – nach einem Neustart geht es dort weiter, statt alles neu zu fragen.</summary>
    public int SetupStep { get; set; }
    /// <summary>Beim Start von Trendo nach PIN/Passwort fragen (abschaltbar unter „Personen“; bei mehreren Personen wird immer gewählt).</summary>
    public bool LockOnStart { get; set; } = true;
    /// <summary>SYS-12: Anzeigegröße (1,0 = normal; 1,15 = groß; 1,3 = sehr groß).</summary>
    /// <summary>STUDIO-LETTER-01: Absender wird für den nächsten Brief gemerkt.</summary>
    public string SenderStreet { get; set; } = "";
    public string SenderCity { get; set; } = "";
    public string SenderContact { get; set; } = "";
    /// <summary>Briefe F4: Bild der eigenen Unterschrift (PNG/JPEG), wird unter den Gruß gesetzt.</summary>
    public string LetterSignature { get; set; } = "";
    /// <summary>Geld F3: eigenes Logo (PNG/JPG/SVG) oben rechts auf Rechnungen.</summary>
    public string InvoiceLogo { get; set; } = "";
    /// <summary>Kleinunternehmer nach § 19 UStG (Rechnungen ohne MwSt, Shop-Preise ohne MwSt).</summary>
    public bool SmallBusiness { get; set; } = true;
    public double UiScale { get; set; } = 1.0;
    /// <summary>P4 (13.11.2026): Dichte der Bedienelemente – „normal“ oder „kompakt“ (weniger Innenabstand, wie in Explorer oder Outlook).</summary>
    public string Density { get; set; } = "normal";
    public static readonly double[] UiScales = [1.0, 1.15, 1.3];
    public static double ClampScale(double v) => UiScales.OrderBy(x => Math.Abs(x - v)).First();

    public static readonly string[] Themes = ["dunkel", "hell", "kontrast", "system"];
    public static readonly string[] Wallpapers = ["graphit", "gold-orbit", "orbit", "abendrot", "bergsee-nacht", "polarlicht", "wellen", "morgen"];

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
    public static string PathIn(string dataRoot) => Path.Combine(dataRoot, "settings.json");

    public static UserSettings Load(string dataRoot)
    {
        try { if (File.Exists(PathIn(dataRoot)) && System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(PathIn(dataRoot))) is System.Text.Json.Nodes.JsonObject o) { var s = Sys.Quality.MigrateSettings(o).Deserialize<UserSettings>() ?? new(); s.DesktopIcons ??= []; s.DesktopLook.Repair(); return s; } }
        catch (Exception e) when (e is JsonException or InvalidOperationException or FormatException) { /* defekte Datei: Standardwerte, Datei bleibt zur Prüfung liegen */ }
        return new();
    }

    public void Save(string dataRoot)
    {
        if (!Themes.Contains(Theme)) throw new ArgumentException("unbekanntes Design");
        var tmp = PathIn(dataRoot) + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(this, Json));
        SafeFile.Move(tmp, PathIn(dataRoot));
    }

    public static string DefaultProjectsFolder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Trendo OS");

    /// <summary>Tageszeit-Wechsel: Morgen 6–10, Tag 10–17, Abend 17–21, Nacht 21–6.</summary>
    public static string WallpaperFor(DateTime t) => t.Hour switch
    {
        >= 6 and < 10 => "morgen", >= 10 and < 17 => "wellen", >= 17 and < 21 => "bergsee-nacht", _ => "polarlicht",
    };

    public static string AccentFor(string wallpaper) => wallpaper switch
    {
        "graphit" or "gold-orbit" => "#C9A227", "morgen" => "#F59E0B", "polarlicht" => "#22C3A6", "wellen" => "#8B5CF6", _ => "#2F86F6",
    };

    /// <summary>Farbe, die gerade gilt: passend zum Hintergrund oder selbst gewählt.</summary>
    public string EffectiveAccent(DateTime now) => AccentFromWallpaper ? AccentFor(CurrentWallpaper(now)) : Accent;

    public string CurrentWallpaper(DateTime now) => WallpaperByTime ? WallpaperFor(now) : (Wallpapers.Contains(Wallpaper) ? Wallpaper : "graphit");
}
