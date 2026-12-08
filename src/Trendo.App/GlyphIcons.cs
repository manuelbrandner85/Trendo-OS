using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;

namespace Trendo.App;

/// <summary>D3 (Vorgabe 13.11.2026 „nicht KI-generiert“): Knöpfe, die nur aus einem Zeichen bestehen (▶, ✕, ☰ …), bekommen automatisch ein
/// ruhiges Linien-Symbol statt des Sonderzeichens – überall, auch in künftigem Code. Die Pfade sind schlichte eigene Formen im 24er-Raster.
/// Ohne eigenen Namen/Hinweis bekommt der Knopf beides aus der Tabelle (wechselt mit dem Zeichen); das Zeichen bleibt über <see cref="GetGlyph"/> abrufbar.</summary>
public static class GlyphIcons
{
    public sealed record Glyph(string Path, string Name);

    static Glyph G(string path, string name) => new(path, name);

    public static readonly IReadOnlyDictionary<string, Glyph> Map = new Dictionary<string, Glyph>
    {
        ["▶"] = G("M8,5V19L19,12Z", "Abspielen"), ["⏵"] = G("M8,5V19L19,12Z", "Abspielen"), ["⏯"] = G("M3,5V19L11,12ZM14,5H17V19H14ZM19,5H22V19H19Z", "Abspielen oder Pause"),
        ["⏸"] = G("M6,5H10V19H6ZM14,5H18V19H14Z", "Pause"), ["■"] = G("M6,6H18V18H6Z", "Stopp"), ["⏹"] = G("M6,6H18V18H6Z", "Stopp"),
        ["⏮"] = G("M6,6H8V18H6ZM9.5,12L18,18V6Z", "Zum Anfang"), ["⏭"] = G("M16,6H18V18H16ZM6,6V18L14.5,12Z", "Zum Ende"),
        ["⏪"] = G("M11,6V18L2.5,12ZM20.5,6V18L12,12Z", "Zurück"), ["⏩"] = G("M13,6V18L21.5,12ZM3.5,6V18L12,12Z", "Vor"),
        ["◀"] = G("M16,5V19L5,12Z", "Zurück"), ["⏴"] = G("M16,5V19L5,12Z", "Zurück"),
        ["✕"] = G("M6.4,5L5,6.4L10.6,12L5,17.6L6.4,19L12,13.4L17.6,19L19,17.6L13.4,12L19,6.4L17.6,5L12,10.6Z", "Schließen"),
        ["✗"] = G("M6.4,5L5,6.4L10.6,12L5,17.6L6.4,19L12,13.4L17.6,19L19,17.6L13.4,12L19,6.4L17.6,5L12,10.6Z", "Nein"),
        ["✖"] = G("M6.4,5L5,6.4L10.6,12L5,17.6L6.4,19L12,13.4L17.6,19L19,17.6L13.4,12L19,6.4L17.6,5L12,10.6Z", "Schließen"),
        ["✓"] = G("M9,16.2L4.8,12L3.4,13.4L9,19L21,7L19.6,5.6Z", "Bestätigen"), ["✔"] = G("M9,16.2L4.8,12L3.4,13.4L9,19L21,7L19.6,5.6Z", "Bestätigen"),
        ["☰"] = G("M3,6H21V8H3ZM3,11H21V13H3ZM3,16H21V18H3Z", "Menü"),
        ["▲"] = G("M7.4,15.4L12,10.8L16.6,15.4L18,14L12,8L6,14Z", "Nach oben"), ["▼"] = G("M7.4,8.6L12,13.2L16.6,8.6L18,10L12,16L6,10Z", "Nach unten"),
        ["↑"] = G("M11,20V7.8L5.4,13.4L4,12L12,4L20,12L18.6,13.4L13,7.8V20Z", "Nach oben"), ["↓"] = G("M13,4V16.2L18.6,10.6L20,12L12,20L4,12L5.4,10.6L11,16.2V4Z", "Nach unten"),
        ["←"] = G("M20,11V13H7.8L13.4,18.6L12,20L4,12L12,4L13.4,5.4L7.8,11Z", "Zurück"), ["→"] = G("M4,11V13H16.2L10.6,18.6L12,20L20,12L12,4L10.6,5.4L16.2,11Z", "Weiter"),
        ["‹"] = G("M15.4,7.4L14,6L8,12L14,18L15.4,16.6L10.8,12Z", "Zurück"), ["›"] = G("M8.6,16.6L10,18L16,12L10,6L8.6,7.4L13.2,12Z", "Weiter"),
        ["↻"] = G("M17.7,6.3A8,8 0 1,0 19.7,14H17.6A6,6 0 1,1 16.2,7.8L13,11H20V4Z", "Neu laden"), ["⟳"] = G("M17.7,6.3A8,8 0 1,0 19.7,14H17.6A6,6 0 1,1 16.2,7.8L13,11H20V4Z", "Neu laden"),
        ["↺"] = G("M6.3,6.3A8,8 0 1,1 4.3,14H6.4A6,6 0 1,0 7.8,7.8L11,11H4V4Z", "Rückgängig"),
        ["★"] = G("M12,3L14.6,9.2L21,9.6L16,13.8L17.6,20L12,16.6L6.4,20L8,13.8L3,9.6L9.4,9.2Z", "Favorit"),
        ["☆"] = G("M12,3L14.6,9.2L21,9.6L16,13.8L17.6,20L12,16.6L6.4,20L8,13.8L3,9.6L9.4,9.2ZM12,7.2L10.6,10.9L6.8,11.1L9.8,13.6L8.8,17.3L12,15.3L15.2,17.3L14.2,13.6L17.2,11.1L13.4,10.9Z", "Favorit"),
        ["🗑"] = G("M9,3V4H4V6H20V4H15V3ZM6,7V19A2,2 0 0,0 8,21H16A2,2 0 0,0 18,19V7ZM9,9H11V18H9ZM13,9H15V18H13Z", "Löschen"),
        ["✎"] = G("M3,17.2V21H6.8L17.8,10L14,6.2ZM20.7,7.1A1,1 0 0,0 20.7,5.7L18.3,3.3A1,1 0 0,0 16.9,3.3L15,5.2L18.8,9Z", "Bearbeiten"),
        ["✏"] = G("M3,17.2V21H6.8L17.8,10L14,6.2ZM20.7,7.1A1,1 0 0,0 20.7,5.7L18.3,3.3A1,1 0 0,0 16.9,3.3L15,5.2L18.8,9Z", "Bearbeiten"),
        ["⧉"] = G("M8,3H19A2,2 0 0,1 21,5V16H19V5H8ZM5,7H15A2,2 0 0,1 17,9V19A2,2 0 0,1 15,21H5A2,2 0 0,1 3,19V9A2,2 0 0,1 5,7ZM5,9V19H15V9Z", "Kopieren"),
        ["✂"] = G("M6,3A3,3 0 1,0 8.8,7.2L11,9.4L9.4,11L8.8,10.8A3,3 0 1,0 10.2,12.2L12,10.4L19,17.4H21V16L8.8,3.8A3,3 0 0,0 6,3ZM6,5A1,1 0 1,1 6,7A1,1 0 1,1 6,5ZM6,13A1,1 0 1,1 6,15A1,1 0 1,1 6,13ZM15,9L21,3H19L13.6,8.4Z", "Schneiden"),
        ["🔊"] = G("M3,9V15H7L12,20V4L7,9ZM14,7.2V9.3A3,3 0 0,1 14,14.7V16.8A5,5 0 0,0 14,7.2Z", "Lautstärke"), ["🔇"] = G("M3,9V15H7L12,20V4L7,9ZM15.6,9L14.2,10.4L15.8,12L14.2,13.6L15.6,15L17.2,13.4L18.8,15L20.2,13.6L18.6,12L20.2,10.4L18.8,9L17.2,10.6Z", "Ton aus"),
        ["⌫"] = G("M9,5H21V19H9L3,12ZM12.4,8L11,9.4L13.6,12L11,14.6L12.4,16L15,13.4L17.6,16L19,14.6L16.4,12L19,9.4L17.6,8L15,10.6Z", "Löschen"),
        ["⤢"] = G("M14,3H21V10H19V6.4L14.4,11L13,9.6L17.6,5H14ZM3,14H5V17.6L9.6,13L11,14.4L6.4,19H10V21H3Z", "Vergrößern"),
        ["⤡"] = G("M14,3H21V10H19V6.4L14.4,11L13,9.6L17.6,5H14ZM3,14H5V17.6L9.6,13L11,14.4L6.4,19H10V21H3Z", "Vergrößern"),
        ["⚙"] = G("M12,8A4,4 0 1,0 12,16A4,4 0 1,0 12,8ZM10.5,2H13.5L14,4.6L16.2,5.5L18.4,4L20.5,6.1L19,8.3L19.9,10.5L22,11V13L19.9,13.5L19,15.7L20.5,17.9L18.4,20L16.2,18.5L14,19.4L13.5,22H10.5L10,19.4L7.8,18.5L5.6,20L3.5,17.9L5,15.7L4.1,13.5L2,13V11L4.1,10.5L5,8.3L3.5,6.1L5.6,4L7.8,5.5L10,4.6Z", "Einstellungen"),
        ["🔍"] = G("M9.5,3A6.5,6.5 0 0,1 14.8,13.3L20.6,19.1L19.1,20.6L13.3,14.8A6.5,6.5 0 1,1 9.5,3ZM9.5,5A4.5,4.5 0 1,0 9.5,14A4.5,4.5 0 1,0 9.5,5Z", "Suchen"),
        ["📁"] = G("M3,5H10L12,7H21V19H3Z", "Ordner"), ["📂"] = G("M3,5H10L12,7H21V9H6L3,19ZM6.5,11H23L19.5,19H3.5Z", "Ordner öffnen"),
        ["💾"] = G("M5,3H17L21,7V21H3V3ZM6,5V9H15V5ZM12,13A3,3 0 1,0 12,19A3,3 0 1,0 12,13Z", "Speichern"),
        ["⬇"] = G("M11,4H13V15.2L17.6,10.6L19,12L12,19L5,12L6.4,10.6L11,15.2Z", "Herunterladen"), ["⬆"] = G("M13,20H11V8.8L6.4,13.4L5,12L12,5L19,12L17.6,13.4L13,8.8Z", "Hochladen"),
        ["⏏"] = G("M12,5L5,14H19ZM5,16H19V19H5Z", "Auswerfen"),
        ["●"] = G("M12,6A6,6 0 1,0 12,18A6,6 0 1,0 12,6Z", ""), ["⏺"] = G("M12,6A6,6 0 1,0 12,18A6,6 0 1,0 12,6Z", "Aufnahme"),
        // T-0816c (D3, freigegeben 04.12.2026): die häufigsten farbigen Emoji, die allein als Knopf- oder Kachelsymbol stehen, werden ebenfalls
        // einfarbige Linien-Symbole (eigene schlichte Formen im 24er-Raster bzw. die vorhandenen MDI-Formen). Nutzerinhalte (Chat, Emoji-Auswahl,
        // Avatare, Medien-Kategorien) sind keine Knopfsymbole und bleiben unberührt.
        ["📄"] = G(DocPath, "Dokument"), ["📕"] = G(DocPath, "Dokument"), ["📖"] = G("M3,5C5,4 8,4 11,6V20C8,18 5,18 3,19ZM21,5C19,4 16,4 13,6V20C16,18 19,18 21,19Z", "Lesen"),
        ["🔒"] = G("M12,2A5,5 0 0,0 7,7V10H5V22H19V10H17V7A5,5 0 0,0 12,2ZM12,4A3,3 0 0,1 15,7V10H9V7A3,3 0 0,1 12,4ZM11,14H13V18H11Z", "Gesperrt"),
        ["🔓"] = G("M5,10H19V22H5ZM11,14V18H13V14ZM7,7A5,5 0 0,1 17,7H15A3,3 0 0,0 9,7V10H7Z", "Entsperrt"),
        ["🖼"] = G(PicturePath, "Bild"), ["♪"] = G(NotePath, "Musik"), ["♫"] = G(NotePath, "Musik"), ["🎵"] = G(NotePath, "Musik"),
        ["⛶"] = G("M3,3H9V5H5V9H3ZM15,3H21V9H19V5H15ZM3,15H5V19H9V21H3ZM19,15H21V21H15V19H19Z", "Vollbild"),
        ["👁"] = G("M12,5C7,5 3,8.5 1.5,12C3,15.5 7,19 12,19C17,19 21,15.5 22.5,12C21,8.5 17,5 12,5ZM12,7C15.6,7 18.6,9.2 20.3,12C18.6,14.8 15.6,17 12,17C8.4,17 5.4,14.8 3.7,12C5.4,9.2 8.4,7 12,7ZM12,9A3,3 0 1,0 12,15A3,3 0 1,0 12,9Z", "Ansehen"),
        ["📎"] = G("M16.5,6V17.5A4,4 0 0,1 8.5,17.5V5A2.5,2.5 0 0,1 13.5,5V15.5A1,1 0 0,1 11.5,15.5V6H10V15.5A2.5,2.5 0 0,0 15,15.5V5A4,4 0 0,0 7,5V17.5A5.5,5.5 0 0,0 18,17.5V6Z", "Anhängen"),
        ["✳"] = G(Mdi.StarFourPoints, "KI"), ["✨"] = G(Mdi.StarFourPoints, "KI"), ["✦"] = G(Mdi.StarFourPoints, "KI"),
        ["🎨"] = G(Mdi.Palette, "Farben"),
        ["📋"] = G("M9,2H15V4H19V22H5V4H9ZM7,6V20H17V6H15V8H9V6Z", "Einfügen"),
        ["📅"] = G("M7,2H9V4H15V2H17V4H20V21H4V4H7ZM6,9V19H18V9ZM8,11H11V14H8Z", "Kalender"),
        ["📺"] = G("M3,5H21V18H3ZM5,7V16H19V7ZM8,20H16V22H8Z", "Fernsehen"),
        ["💬"] = G("M4,3H20V17H8L4,21ZM6,5V16.2L7.2,15H18V5Z", "Nachricht"),
        ["⏱"] = G(ClockPath, "Zeit"), ["⏰"] = G(ClockPath, "Wecker"), ["🕘"] = G(ClockPath, "Zuletzt benutzt"),
        ["🖥"] = G("M2,4H22V17H14V19H17V21H7V19H10V17H2ZM4,6V15H20V6Z", "Bildschirm"),
        ["⚡"] = G("M11,2L4,14H11L9,22L20,9H13L15,2Z", "Schnell"),
        ["📊"] = G("M4,20V10H8V20ZM10,20V4H14V20ZM16,20V13H20V20Z", "Diagramm"), ["📈"] = G(Mdi.ChartLine, "Verlauf"),
        ["🗜"] = G("M3,4H21V8H3ZM4,9H20V20H4ZM6,11V18H18V11ZM10,12H14V14H10Z", "Archiv"),
        ["🔁"] = G("M17.7,6.3A8,8 0 1,0 19.7,14H17.6A6,6 0 1,1 16.2,7.8L13,11H20V4Z", "Wiederholen"),
        ["🎮"] = G(Mdi.GamepadVariant, "Spiel"),
        ["🎬"] = G(FilmPath, "Film"), ["🎞"] = G(FilmPath, "Film"),
        ["🌐"] = G(Mdi.Web, "Internet"),
        ["🖨"] = G("M7,3H17V8H7ZM4,9H20V17H17V21H7V17H4ZM9,14V19H15V14Z", "Drucken"),
        ["🔧"] = G(Mdi.Tools, "Werkzeuge"), ["🛡"] = G(Mdi.ShieldCheck, "Schutz"),
        ["📽"] = G("M3,4H21V6H20V15H13V17.6L16,20.6L14.6,22L12,19.4L9.4,22L8,20.6L11,17.6V15H4V6H3ZM6,6V13H18V6Z", "Präsentation"),
        ["👤"] = G(Mdi.AccountCircleOutline, "Person"), ["🎚"] = G(Mdi.Tune, "Regler"),
        ["🔎"] = G("M9.5,3A6.5,6.5 0 0,1 14.8,13.3L20.6,19.1L19.1,20.6L13.3,14.8A6.5,6.5 0 1,1 9.5,3ZM9.5,5A4.5,4.5 0 1,0 9.5,14A4.5,4.5 0 1,0 9.5,5Z", "Suchen"),
        ["📥"] = G("M11,4H13V15.2L17.6,10.6L19,12L12,19L5,12L6.4,10.6L11,15.2Z", "Herunterladen"),
        ["🎙"] = G("M12,2A3,3 0 0,1 15,5V11A3,3 0 0,1 9,11V5A3,3 0 0,1 12,2ZM5,11H7A5,5 0 0,0 17,11H19A7,7 0 0,1 13,17.9V21H11V17.9A7,7 0 0,1 5,11Z", "Mikrofon"),
        ["🤖"] = G(Mdi.Robot, "KI-Helfer"),
        ["⏷"] = G("M7.4,8.6L12,13.2L16.6,8.6L18,10L12,16L6,10Z", "Aufklappen"),
        ["🗂"] = G("M3,5H10L12,7H21V19H3Z", "Ordnen"), ["➕"] = G("M11,4H13V11H20V13H13V20H11V13H4V11H11Z", "Neu"),
        ["🖍"] = G("M3,17.2V21H6.8L17.8,10L14,6.2ZM20.7,7.1A1,1 0 0,0 20.7,5.7L18.3,3.3A1,1 0 0,0 16.9,3.3L15.1,5.1L18.9,8.9Z", "Markieren"),
        ["🔗"] = G("M10,7H7A5,5 0 0,0 7,17H10V15H7A3,3 0 0,1 7,9H10ZM14,7V9H17A3,3 0 0,1 17,15H14V17H17A5,5 0 0,0 17,7ZM8,11V13H16V11Z", "Link"),
        ["☺"] = G("M12,2A10,10 0 1,0 12,22A10,10 0 1,0 12,2ZM12,4A8,8 0 1,1 12,20A8,8 0 1,1 12,4ZM8.5,8A1.5,1.5 0 1,0 8.5,11A1.5,1.5 0 1,0 8.5,8ZM15.5,8A1.5,1.5 0 1,0 15.5,11A1.5,1.5 0 1,0 15.5,8ZM7,14H9A3,3 0 0,0 15,14H17A5,5 0 0,1 7,14Z", "Freundlich"),
        ["🎩"] = G("M7,3H17V15H7ZM2,16H22V19H2Z", "Förmlich"),
        ["🔌"] = G("M9,2V7H7V12A5,5 0 0,0 11,16.9V22H13V16.9A5,5 0 0,0 17,12V7H15V2H13V7H11V2Z", "Stecker"),
        ["💽"] = G("M3,6H21V18H3ZM5,8V16H19V8ZM15,11H17V13H15Z", "Laufwerk"),
        ["❚❚"] = G("M6,5H10V19H6ZM14,5H18V19H14Z", "Pause"), ["➡"] = G(Mdi.ArrowRight, "Weiter"), ["➜"] = G(Mdi.ArrowRight, "Weiter"),
        ["💧"] = G("M12,3C12,3 6,10 6,14A6,6 0 0,0 18,14C18,10 12,3 12,3Z", "Wasserzeichen"),
        ["📇"] = G("M3,5H21V19H3ZM5,7V17H19V7ZM7,9H11V13H7ZM13,9H17V10.6H13ZM13,12H17V13.6H13Z", "Karte"),
        ["🏷"] = G("M3,3H11L21,13L13,21L3,11ZM7,6A1.5,1.5 0 1,0 7,9A1.5,1.5 0 1,0 7,6Z", "Etikett"),
        ["♿"] = G("M12,2A2,2 0 1,0 12,6A2,2 0 1,0 12,2ZM4,7H20V9H14V22H12V16H11V22H9V9H4Z", "Barrierefreiheit"),
        ["❄"] = G(Mdi.Pin, "Fixieren"),
        ["📍"] = G("M12,2A7,7 0 0,0 5,9C5,14 12,22 12,22C12,22 19,14 19,9A7,7 0 0,0 12,2ZM12,6.5A2.5,2.5 0 1,1 12,11.5A2.5,2.5 0 1,1 12,6.5Z", "Ort"),
        ["📡"] = G(Mdi.Wifi, "Empfang"),
        ["🚚"] = G("M3,6H15V15H3ZM15,9H19L22,12V15H15ZM6,15A2,2 0 1,0 6,19A2,2 0 1,0 6,15ZM18,15A2,2 0 1,0 18,19A2,2 0 1,0 18,15Z", "Lieferung"),
        ["🧪"] = G("M9,2H15V4H14V9L19,19A2,2 0 0,1 17,22H7A2,2 0 0,1 5,19L10,9V4H9Z", "Test"),
        ["🧩"] = G(Mdi.Apps, "Erweiterung"), ["🐙"] = G(Mdi.CodeBraces, "Quellcode"),
    };

    const string DocPath = "M5,2H14L20,8V22H5ZM7,4V20H18V9H13V4ZM9,12H16V13.6H9ZM9,15.5H16V17.1H9Z";
    const string PicturePath = "M3,4H21V20H3ZM5,6V18H19V6ZM6,17L10,12L13,15L15,13L18,17ZM15.5,8A1.5,1.5 0 1,0 15.5,11A1.5,1.5 0 1,0 15.5,8Z";
    const string NotePath = "M12,3V13.6A4,4 0 1,0 14,17V7H18V3Z";
    const string ClockPath = "M12,2A10,10 0 1,0 12,22A10,10 0 1,0 12,2ZM12,4A8,8 0 1,1 12,20A8,8 0 1,1 12,4ZM11,7V13L16,16L17,14.3L13,12V7Z";
    const string FilmPath = "M3,5H21V19H3ZM5,7V9H7V7ZM17,7V9H19V7ZM5,11V13H7V11ZM17,11V13H19V11ZM5,15V17H7V15ZM17,15V17H19V15ZM9,7V17H15V7Z";

    /// <summary>T-0816c (D3): Symbol zu einem Zeichen – ein einfarbiges Linien-Symbol, wenn es in <see cref="Map"/> steht, sonst das Zeichen selbst.
    /// Mit <paramref name="owner"/> folgt die Farbe der Schriftfarbe des Knopfs (auch beim Überfahren und im Hell-Thema).</summary>
    public static Control Symbol(string glyph, double size, IBrush? fill = null, Avalonia.Controls.Primitives.TemplatedControl? owner = null)
    {
        if (!Map.TryGetValue(glyph.Replace("️", "").Trim(), out var g))
            return new TextBlock { Text = glyph, FontSize = size, HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center, Foreground = fill };
        var p = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(g.Path), Stretch = Stretch.Uniform, Width = size, Height = size,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        if (owner is not null) p[!Shape.FillProperty] = owner[!Avalonia.Controls.Primitives.TemplatedControl.ForegroundProperty];
        else p.Fill = fill ?? Brushes.Gray;
        AutomationProperties.SetName(p, g.Name);
        return p;
    }

    /// <summary>T-0700: Ausrichtungs-Symbole (vier Zeilen, je nach Ausrichtung eingerückt) – statt Dreiecken, die nach „Abspielen“ oder „Zurück“ aussehen.</summary>
    public static readonly IReadOnlyDictionary<string, string> AlignPaths = new Dictionary<string, string>
    {
        ["links"] = "M3,5H21V7H3ZM3,9H14V11H3ZM3,13H21V15H3ZM3,17H14V19H3Z",
        ["mitte"] = "M3,5H21V7H3ZM7,9H17V11H7ZM3,13H21V15H3ZM7,17H17V19H7Z",
        ["rechts"] = "M3,5H21V7H3ZM10,9H21V11H10ZM3,13H21V15H3ZM10,17H21V19H10Z",
        ["block"] = "M3,5H21V7H3ZM3,9H21V11H3ZM3,13H21V15H3ZM3,17H21V19H3Z",
    };

    /// <summary>Ausrichtungs-Symbol in der Schriftfarbe von <paramref name="owner"/> (links, mitte, rechts, block).</summary>
    public static Avalonia.Controls.Shapes.Path AlignIcon(string kind, Avalonia.Controls.Primitives.TemplatedControl owner, double size = 15) =>
        new() { Name = "align-icon-" + kind, Data = Geometry.Parse(AlignPaths[kind]), Stretch = Stretch.Uniform, Width = size, Height = size,
            [!Shape.FillProperty] = owner[!Avalonia.Controls.Primitives.TemplatedControl.ForegroundProperty] };

    static bool _on;

    /// <summary>V-05 (T-0684): Zeichen, die je nach Stelle etwas anderes bedeuten – das Dreieck ist „Abspielen“ in einer Abspiel-Leiste,
    /// aber „Weiter“ beim Blättern. Für sie rät die Tabelle nicht: Das Wort hängt vom Namen des Knopfs ab, sonst gibt es keines.</summary>
    static readonly HashSet<string> Ambiguous = ["▶", "⏵", "◀", "⏴"];

    static bool Has(string? name, params string[] parts) => name is not null && parts.Any(p => name.Contains(p, StringComparison.OrdinalIgnoreCase));

    /// <summary>Wort zu einem Zeichen an dieser Stelle. Leer, wenn das Zeichen mehrdeutig ist und der Name des Knopfs nichts verrät –
    /// ein falsches Wort ist schlimmer als keines.</summary>
    public static string NameFor(string glyph, string? buttonName)
    {
        if (!Map.TryGetValue(glyph, out var g)) return "";
        if (!Ambiguous.Contains(glyph)) return g.Name;
        if (glyph is "▶" or "⏵")
            return Has(buttonName, "next", "forward", "fwd", "weiter", "right") ? "Weiter" : Has(buttonName, "play", "abspiel", "preview", "listen") ? "Abspielen" : "";
        return Has(buttonName, "prev", "back", "zurueck", "left") ? "Zurück" : "";
    }

    /// <summary>Ursprüngliches Zeichen eines Symbol-Knopfs (für Claude, Suche und Tests – der Inhalt ist dann ein Linien-Symbol).</summary>
    public static readonly AttachedProperty<string?> GlyphProperty = AvaloniaProperty.RegisterAttached<Button, string?>("Glyph", typeof(GlyphIcons));
    /// <summary>Name und Hinweis stammen von hier (und dürfen beim nächsten Zeichenwechsel mitwechseln).</summary>
    static readonly AttachedProperty<int> AutoNamedProperty = AvaloniaProperty.RegisterAttached<Button, int>("AutoNamed", typeof(GlyphIcons)); // 1 = Name, 2 = Hinweis
    public static string? GetGlyph(Button b) => b.GetValue(GlyphProperty);

    /// <summary>Einmal beim Start: jeder Knopf, dessen Inhalt nur ein bekanntes Zeichen ist, zeigt stattdessen das Linien-Symbol in seiner Schriftfarbe.</summary>
    public static void Enable()
    {
        if (_on) return;
        _on = true;
        ContentControl.ContentProperty.Changed.AddClassHandler<Button>((b, e) =>
        {
            if (e.NewValue is not string s) { if (e.NewValue is not Avalonia.Controls.Shapes.Path) b.SetValue(GlyphProperty, null); return; }
            if (!Map.TryGetValue(s.Trim(), out var g)) { b.SetValue(GlyphProperty, null); return; }
            var size = Math.Max(10, (double.IsNaN(b.FontSize) || b.FontSize <= 0 ? 13 : b.FontSize) * 1.05);
            var path = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(g.Path), Stretch = Stretch.Uniform, Width = size, Height = size, Opacity = b.IsEffectivelyEnabled ? 1 : 0.4,
                [!Shape.FillProperty] = b[!Avalonia.Controls.Primitives.TemplatedControl.ForegroundProperty] };
            b.SetValue(GlyphProperty, s.Trim());
            // Name und Hinweis nur setzen, wenn der Knopf keine eigenen hat – und bei jedem Zeichenwechsel nachziehen, solange sie von hier stammen
            var word = NameFor(s.Trim(), b.Name); // V-05: mehrdeutige Zeichen nicht raten
            if (word.Length > 0)
            {
                var auto = b.GetValue(AutoNamedProperty);
                if ((auto & 1) != 0 || string.IsNullOrEmpty(AutomationProperties.GetName(b))) { AutomationProperties.SetName(b, word); auto |= 1; }
                if ((auto & 2) != 0 || ToolTip.GetTip(b) is null) { ToolTip.SetTip(b, word); auto |= 2; }
                b.SetValue(AutoNamedProperty, auto);
            }
            Trendo.App.UiThread.Post(() => { if (Equals(b.Content, e.NewValue) && !b.GetValue(SimpleWords.EigenesProperty)) b.Content = path; });
        });
        // gesperrte Symbol-Knöpfe sichtbar blass (die Vorlage färbt nur Text, nicht das Symbol)
        Avalonia.Input.InputElement.IsEffectivelyEnabledProperty.Changed.AddClassHandler<Button>((b, _) =>
        {
            if (b.Content is Avalonia.Controls.Shapes.Path p && b.GetValue(GlyphProperty) is not null) p.Opacity = b.IsEffectivelyEnabled ? 1 : 0.4;
        });
    }
}
