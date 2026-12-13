using System.Text.RegularExpressions;

namespace Trendo.Core.Wissen;

/// <summary>T-0829d: Bilder in Fragen und Antworten. Ein Bild steckt als data:-Adresse (PNG, JPEG oder WebP) im Quiz selbst – nie als Dateipfad oder Internet-Adresse.
/// Verkleinern übernimmt die Oberfläche; hier stehen Grenzen, Prüfung und Ablage.</summary>
public static partial class QuizBild
{
    /// <summary>Längste Seite nach dem Verkleinern und höchste Größe je Bild im Quiz.</summary>
    public const int MaxSeite = 1000, MaxZeichen = 700_000;
    /// <summary>Höchste Größe aller Bilder eines Quiz – darüber wird ein weiteres abgelehnt.</summary>
    public const int MaxGesamt = 12_000_000;

    [GeneratedRegex(@"^data:image/(png|jpeg|webp);base64,[A-Za-z0-9+/]+={0,2}$")] private static partial Regex Data();
    public static bool Gueltig(string? daten) => daten is { Length: > 30 } && daten.Length <= MaxZeichen && Data().IsMatch(daten);

    public static byte[] Bytes(string daten)
    {
        if (!Gueltig(daten)) throw new InvalidDataException("Das Bild ist beschädigt.");
        byte[] b; try { b = Convert.FromBase64String(daten[(daten.IndexOf(',') + 1)..]); } catch (FormatException) { throw new InvalidDataException("Das Bild ist beschädigt."); }
        // kleine PNG-Datei mit riesigen Abmessungen: vor dem Entpacken ablehnen
        if (b.Length > 24 && b[0] == 0x89 && b[1] == 'P' && (long)System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(16)) * System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(20)) > 8_000_000) throw new InvalidDataException("Das Bild hat zu viele Bildpunkte.");
        return b;
    }

    /// <summary>Bild ablegen und Kennung zurückgeben; dasselbe Bild liegt nur einmal im Quiz.</summary>
    public static string Ablegen(Quiz q, string daten)
    {
        if (!Gueltig(daten)) throw new InvalidDataException("Dieses Bild lässt sich nicht ins Quiz übernehmen.");
        q.Bilder ??= [];
        foreach (var (id, d) in q.Bilder) if (d == daten) return id;
        if (q.Bilder.Values.Sum(v => (long)v.Length) + daten.Length > MaxGesamt) throw new InvalidOperationException("Das Quiz hat schon sehr viele Bilder. Entferne ein Bild oder nimm ein zweites Quiz.");
        var n = 1; while (q.Bilder.ContainsKey("b" + n)) n++;
        q.Bilder["b" + n] = daten; return "b" + n;
    }

    /// <summary>Bilder entfernen, die keine Frage mehr benutzt.</summary>
    public static void Aufraeumen(Quiz q)
    {
        if (q.Bilder is null) return;
        var used = q.Fragen.SelectMany(f => f.Antworten.Select(a => a.Bild).Append(f.Bild)).Where(b => b is not null).ToHashSet();
        foreach (var id in q.Bilder.Keys.Where(k => !used.Contains(k)).ToList()) q.Bilder.Remove(id);
        if (q.Bilder.Count == 0) q.Bilder = null;
    }
}
