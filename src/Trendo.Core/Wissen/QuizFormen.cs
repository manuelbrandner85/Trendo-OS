namespace Trendo.Core.Wissen;

/// <summary>T-0829d: Form und Farbe je Antwortfläche (Editor, Spiel, Webseite). Die Antwort ist nie nur an der Farbe zu erkennen: jede Fläche hat eine eigene Form.
/// Eigene Auswahl (Formen als einfache Vielecke auf 24 × 24); weiße Schrift hat auf jeder Farbe mindestens 4,5 : 1 Kontrast (Test).</summary>
public static class QuizFormen
{
    public sealed record Form(string Name, string Farbe, string Pfad);
    public static readonly IReadOnlyList<Form> Alle =
    [
        new("Kreis", "#0F6B66", "M12,2 A10,10 0 1 1 11.99,2 Z"),
        new("Dreieck", "#8A3B12", "M12,2 L23,21 L1,21 Z"),
        new("Quadrat", "#3D4C9E", "M3,3 L21,3 L21,21 L3,21 Z"),
        new("Stern", "#7B2F6E", "M12,1 L15.2,8.6 L23.4,9.3 L17.2,14.7 L19.1,22.7 L12,18.4 L4.9,22.7 L6.8,14.7 L0.6,9.3 L8.8,8.6 Z"),
        new("Raute", "#4F6214", "M12,1 L23,12 L12,23 L1,12 Z"),
        new("Sechseck", "#1F5F8B", "M6,2 L18,2 L24,12 L18,22 L6,22 L0,12 Z"),
        new("Kreuz", "#8C2F3C", "M8.5,2 L15.5,2 L15.5,8.5 L22,8.5 L22,15.5 L15.5,15.5 L15.5,22 L8.5,22 L8.5,15.5 L2,15.5 L2,8.5 L8.5,8.5 Z"),
        new("Pfeil", "#5B4A8A", "M2,9 L12,9 L12,3 L23,12 L12,21 L12,15 L2,15 Z"),
        new("Halbkreis", "#2F6B3C", "M1,17 A11,11 0 0 1 23,17 Z"),
        new("Fünfeck", "#6B5320", "M12,1 L23,9.5 L19,22 L5,22 L1,9.5 Z"),
    ];
    public static Form Zu(int i) => Alle[((i % Alle.Count) + Alle.Count) % Alle.Count];
}
