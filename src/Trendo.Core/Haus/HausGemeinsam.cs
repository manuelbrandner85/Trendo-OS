using System.Globalization;
using System.Text.RegularExpressions;
using Trendo.Core.Sys.Geraete;

namespace Trendo.Core.Haus;

// T-0823a (Etappe 0.9.140 „Technik“): gemeinsame Bausteine der Studios Heimautomation, Heizung & Energie und Netzwerk planen.

/// <summary>Formel oder Richtwert mit Herkunft und Stand – steht so im Programm und im Bericht.</summary>
public sealed record FachQuelle(string Was, string Wert, string Quelle, string Stand);

/// <summary>Zahlen aus deutscher oder englischer Schreibweise. „1.234“ ist nicht eindeutig (Tausend oder Komma) und wird abgelehnt statt geraten.</summary>
public static class HausZahl
{
    static readonly CultureInfo De = CultureInfo.GetCultureInfo("de-DE");

    public static double Lesen(string? text, string was, double min, double max)
    {
        var s = (text ?? "").Trim().Replace(" ", "").Replace(" ", "").Replace('−', '-');
        double v;
        if (Regex.IsMatch(s, @"^[-+]?[1-9][0-9]{0,2}\.[0-9]{3}$")) throw new ArgumentException($"{was}: „{s}“ ist nicht eindeutig – bitte {s.Replace(".", "")} oder {s.Replace('.', ',')} schreiben.");
        if (Regex.IsMatch(s, @"^[-+]?[0-9]{1,15}([.,][0-9]{1,10})?$")) v = double.Parse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        else if (Regex.IsMatch(s, @"^[-+]?[0-9]{1,3}(\.[0-9]{3}){1,4}(,[0-9]{1,10})?$")) v = double.Parse(s.Replace(".", "").Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture);
        else throw new ArgumentException($"{was}: bitte eine Zahl eintragen, z. B. 12,5.");
        if (v < min || v > max) throw new ArgumentException($"{was}: erlaubt sind {Text(min)} bis {Text(max)}.");
        return v;
    }

    public static int Ganz(string? text, string was, int min, int max) =>
        int.TryParse((text ?? "").Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n >= min && n <= max ? n : throw new ArgumentException($"{was}: bitte eine ganze Zahl von {min} bis {max}.");

    public static string Text(double v, int stellen = 2) => Math.Round(v, stellen, MidpointRounding.AwayFromZero).ToString("#,##0." + new string('#', stellen), De);
    /// <summary>Wert für Eingabefelder und CSV: ohne Tausenderpunkt, damit er wieder eindeutig gelesen wird.</summary>
    public static string Feld(double v, int stellen = 3) => Math.Round(v, stellen, MidpointRounding.AwayFromZero).ToString("0." + new string('#', stellen), De);
}

/// <summary>CSV-Zeilen mit Kopf: Trennzeichen erkannt, Spalten über mehrere Namen gefunden, Zeilennummer für Meldungen.</summary>
public sealed class HausCsv
{
    readonly List<string> _kopf;
    public List<(int Nr, List<string> Felder)> Zeilen { get; } = [];

    public HausCsv(string text, int maxZeilen = 100_000)
    {
        var l = (text ?? "").TrimStart('﻿').ReplaceLineEndings("\n").Split('\n');
        var k = Array.FindIndex(l, x => x.Trim().Length > 0);
        if (k < 0) throw new InvalidDataException("Die Datei ist leer.");
        var sep = l[k].Contains('\t') && !l[k].Contains(';') ? '\t' : GeraeteCsv.Trenner(l[k]);
        _kopf = GeraeteCsv.Feld(l[k], sep).Select(x => x.Trim().ToLowerInvariant()).ToList();
        for (var i = k + 1; i < l.Length; i++)
        {
            if (l[i].Trim().Length == 0) continue;
            if (Zeilen.Count >= maxZeilen) throw new InvalidDataException($"Mehr als {maxZeilen} Zeilen – bitte die Datei teilen.");
            Zeilen.Add((i + 1, GeraeteCsv.Feld(l[i], sep).Select(x => Business.ExportZelle.Zurueck(x.Trim())).ToList()));
        }
    }

    public int Spalte(params string[] namen) => _kopf.FindIndex(k => namen.Contains(k));
    public static string Wert(List<string> z, int i) => i >= 0 && i < z.Count ? z[i] : "";
}
