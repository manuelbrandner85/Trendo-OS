using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trendo.Core.Kreativ;

/// <summary>T-0829f: Verlauf und echter Fortschritt für „Bilder mit KI“ – Einstellungen aus dem Herkunftsnachweis zurückholen, neue Startwerte,
/// Schritte aus der Ausgabe von sd-cli und das Weiterarbeiten an einem schon gemalten Bild.</summary>
public static partial class ImageAiKit
{
    /// <summary>Größer darf kein Bild sein, das die Galerie entpackt (Kantenlänge).</summary>
    public const int MaxSide = 4096;

    /// <summary>So lang dürfen Beschreibung und „Nicht im Bild“ sein. Darüber lehnt Trendo ab und sagt es – gekürzt wird nie.</summary>
    public const int MaxPrompt = 4000;
    static readonly System.Globalization.CultureInfo Deutsch = System.Globalization.CultureInfo.GetCultureInfo("de-DE");
    public static string? TooLong(string text, string was) => text.Length <= MaxPrompt ? null : $"{was} ist zu lang: {text.Length.ToString("N0", Deutsch)} Zeichen, höchstens {MaxPrompt.ToString("N0", Deutsch)}. Es wurde nichts gekürzt und nichts gemalt.";

    /// <summary>Liest den Herkunftsnachweis neben einem Bild. Fremde oder kaputte Nachweise ergeben null; Texte bleiben ganz (die Datei darf höchstens 256 KB haben).</summary>
    public static Provenance? ReadProvenance(string png)
    {
        try
        {
            var f = png + ".json";
            if (!KreativSafe.LocalFile(f, 256 * 1024) || Verknuepfung.Lesen(f) != Verknuepfung.Art.Daten) return null;
            var p = JsonSerializer.Deserialize<Provenance>(File.ReadAllText(f), new JsonSerializerOptions { MaxDepth = 8 });
            if (p?.Prompt is null) return null;
            return p with
            {
                Generator = p.Generator ?? "", Model = p.Model ?? "", Negative = p.Negative ?? "", Style = Styles.Any(s => s.Id == p.Style) ? p.Style : "ohne",
                Seed = p.Seed & int.MaxValue, Sha256 = p.Sha256 ?? "",
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or NotSupportedException) { return null; }
    }

    /// <summary>Das Format, dessen Seitenverhältnis am nächsten liegt.</summary>
    public static string FormatOf(int w, int h) => w <= 0 || h <= 0 ? "quadrat" : Formats.MinBy(f => Math.Abs(Math.Log((double)w / h) - Math.Log((double)f.W / f.H))).Id;

    /// <summary>Neuer Startwert: jeder Wert gleich wahrscheinlich.</summary>
    public static int RollSeed() => RandomNumberGenerator.GetInt32(0, int.MaxValue);

    /// <summary>Breite und Höhe aus dem Kopf einer PNG-Datei, ohne sie zu entpacken; null = kein PNG oder größer als <see cref="MaxSide"/>.</summary>
    public static (int W, int H)? PngSize(string file)
    {
        try
        {
            Span<byte> b = stackalloc byte[24]; using var fs = File.OpenRead(file);
            if (fs.ReadAtLeast(b, 24, false) < 24 || !b[..8].SequenceEqual((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]) || !b[12..16].SequenceEqual("IHDR"u8)) return null;
            int w = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(b[16..]), h = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(b[20..]);
            return w is > 0 and <= MaxSide && h is > 0 and <= MaxSide ? (w, h) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>Kann dieses Modell ein vorhandenes Bild nach einer Anweisung ändern? Belegt ist das in docs/flux2.md der hinterlegten Fassung
    /// master-1015-e41fbcf nur für FLUX.2 (<c>-r Bild -p "Anweisung" --sampling-method euler</c>).</summary>
    public static bool CanEdit(KiLibraryModel m) => m.Image?.Layout == KiImageLayout.Flux2;

    /// <summary>Argumente um das Ausgangsbild ergänzen.</summary>
    public static IReadOnlyList<string> WithReference(IReadOnlyList<string> args, string png) => [.. args, "-r", png, "--sampling-method", "euler"];

    /// <summary>Fortschritt aus der Ausgabe von sd-cli. Gezählt werden nur die Malschritte zwischen „generating image“ und „sampling completed“ –
    /// die Balken für Laden („GB/s“) und Entpacken sind keine Schritte.</summary>
    public sealed partial class Progress
    {
        public enum Phase { Laden, Malen, Fertigstellen }
        public Phase Now { get; private set; }
        public int Step { get; private set; }
        public int Total { get; private set; }

        [GeneratedRegex(@"\|\s*(\d{1,4})/(\d{1,4})\s+-\s+[\d.,]+\s*(?:s/it|it/s)", RegexOptions.CultureInvariant)]
        private static partial Regex StepRx();

        /// <summary>Eine Zeile einspeisen; true = es gibt etwas Neues zu zeigen.</summary>
        public bool Feed(string? line)
        {
            if (string.IsNullOrEmpty(line) || line.Length > 2000) return false;
            if (line.Contains("generating image", StringComparison.OrdinalIgnoreCase)) { if (Now == Phase.Malen) return false; (Now, Step) = (Phase.Malen, 0); return true; }
            if (Now == Phase.Malen && line.Contains("sampling completed", StringComparison.OrdinalIgnoreCase)) { Now = Phase.Fertigstellen; return true; }
            if (Now != Phase.Malen || StepRx().Match(line) is not { Success: true } m) return false;
            int step = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture), total = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (total == 0 || step > total || (step, total) == (Step, Total)) return false;
            (Step, Total) = (step, total); return true;
        }

        public string Text => Now switch { Phase.Laden => "Das Modell wird geladen", Phase.Fertigstellen => "Das Bild wird fertiggestellt", _ => Total > 0 ? $"Schritt {Step} von {Total}" : "Das Malen beginnt" };
        /// <summary>Anteil der Malschritte, null solange keiner bekannt ist.</summary>
        public double? Share => Now == Phase.Laden ? null : Now == Phase.Fertigstellen ? 1 : Total > 0 ? (double)Step / Total : null;
    }
}
