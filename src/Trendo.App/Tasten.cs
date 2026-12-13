using Avalonia.Input;

namespace Trendo.App;

/// <summary>T-0831: Tastenkürzel und Zeichen auseinanderhalten.</summary>
public static class Tasten
{
    /// <summary>Strg ohne Alt. Windows meldet AltGr als Strg+Alt – „@“, „€“, „\“ oder „[“ sind Zeichen und dürfen nie ein Strg-Kürzel auslösen.</summary>
    public static bool Strg(KeyModifiers m) => m.HasFlag(KeyModifiers.Control) && !m.HasFlag(KeyModifiers.Alt);
}
