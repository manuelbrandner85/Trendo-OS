using System.Text;
using System.Text.Json;

namespace Trendo.Core.Sys;

/// <summary>T-0830c: Viele Dateien umbenennen oder verschieben, ganz oder gar nicht. Alles läuft über Zwischennamen, damit auch ein Tausch klappt. Scheitert ein Schritt (Datei in einem anderen Programm offen,
/// Ordner gesperrt), geht alles wieder zurück. Vor dem ersten Schritt steht ein Protokoll auf der Platte; stürzt Trendo oder der PC mittendrin ab, setzt <see cref="Aufraeumen"/> beim nächsten Mal alles zurück.</summary>
internal static class Umbenennung
{
    enum Wo { Alt, Zwischen, Neu }
    sealed class Datei { public required string Alt { get; init; } public required string Zwischen { get; init; } public required string Neu { get; init; } [System.Text.Json.Serialization.JsonIgnore] public Wo Wo { get; set; } }
    /// <param name="Zurueck">Es wird gerade zurückgenommen: <paramref name="Merkdatei"/> gilt danach nicht mehr. Sonst gilt sie erst danach.</param>
    sealed record Kopf(bool Zurueck, string Merkdatei, List<Datei> Dateien);
    const string Endung = ".umbenennung";

    /// <summary>Nur für Tests: läuft vor jedem Verschieben.</summary>
    [ThreadStatic] internal static Action<string, string>? VorSchritt;

    /// <param name="merkdatei">Rückgängig-Datei: beim Umbenennen schon geschrieben (verschwindet, wenn alles zurückgeht), beim Rückgängigmachen die, die danach erledigt ist.</param>
    public static void Ausfuehren(IReadOnlyList<Move> plan, string ordner, string merkdatei, bool zurueck)
    {
        var l = plan.Select(m => new Datei { Alt = Path.GetFullPath(m.From), Zwischen = Path.GetFullPath(m.From) + ".trendo-" + Guid.NewGuid().ToString("N")[..8], Neu = Path.GetFullPath(m.To) }).ToList();
        Directory.CreateDirectory(ordner); var protokoll = Path.Combine(ordner, Guid.NewGuid().ToString("N") + Endung); var angelegt = new List<string>(); string gerade = "";
        using (var fs = new FileStream(protokoll, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) // offen, solange es läuft: ein zweites Trendo räumt dann nicht dazwischen auf
        {
            Schreiben(fs, JsonSerializer.Serialize(new Kopf(zurueck, merkdatei, l)));
            try
            {
                foreach (var d in l) { gerade = d.Alt; Schieben(d.Alt, d.Zwischen); d.Wo = Wo.Zwischen; }
                Schreiben(fs, "2");
                foreach (var d in l) { gerade = d.Alt; Ordner(Path.GetDirectoryName(d.Neu)!, angelegt); Schieben(d.Zwischen, d.Neu); d.Wo = Wo.Neu; }
                Schreiben(fs, "3");
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                var rest = Zurueckrollen(l, fs); foreach (var o in Enumerable.Reverse(angelegt)) try { Directory.Delete(o); } catch (Exception x) when (x is IOException or UnauthorizedAccessException) { } // nur leere
                fs.Dispose(); if (rest.Count == 0) { if (!zurueck) Weg(merkdatei); Weg(protokoll); }
                throw new IOException(Meldung(gerade, e, rest, zurueck), e);
            }
        }
        if (zurueck) Weg(merkdatei); Weg(protokoll);
    }

    static string Meldung(string datei, Exception e, List<Datei> rest, bool zurueck)
    {
        var grund = (e.HResult & 0xFFFF) is 32 or 33 ? $"„{Path.GetFileName(datei)}“ ist gerade in einem anderen Programm geöffnet." : e is UnauthorizedAccessException ? $"„{Path.GetFileName(datei)}“ lässt sich nicht umbenennen, dafür fehlt die Berechtigung."
            : (e.HResult & 0xFFFF) is 39 or 112 ? "Auf dem Laufwerk ist kein Platz mehr." : $"„{Path.GetFileName(datei)}“ ließ sich nicht umbenennen.";
        return rest.Count == 0 ? $"{grund} Deshalb wurde nichts {(zurueck ? "zurückgesetzt" : "geändert")}, alle Dateien sind, wo sie vorher waren. Schließe die Datei dort und versuche es noch einmal."
            : $"{grund} {(rest.Count == 1 ? "Eine Datei" : $"{rest.Count} Dateien")} ließ{(rest.Count == 1 ? "" : "en")} sich noch nicht zurückbenennen, z. B. „{Path.GetFileName(Ist(rest[0]))}“. Schließe das andere Programm; beim nächsten Start bringt Trendo sie an ihren alten Platz.";
    }

    static string Ist(Datei d) => d.Wo switch { Wo.Alt => d.Alt, Wo.Zwischen => d.Zwischen, _ => d.Neu };
    static void Schieben(string von, string nach) { VorSchritt?.Invoke(von, nach); File.Move(von, nach); }
    static void Schreiben(FileStream fs, string zeile) { fs.Write(Encoding.UTF8.GetBytes(zeile + "\n")); fs.Flush(true); }
    static void Weg(string f) { try { File.Delete(f); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    static void Ordner(string d, List<string> angelegt)
    {
        var neu = new Stack<string>(); for (var o = d; o is { Length: > 0 } && !Directory.Exists(o); o = Path.GetDirectoryName(o)) neu.Push(o);
        Directory.CreateDirectory(d); angelegt.AddRange(neu);
    }

    /// <summary>Alles an den alten Platz. Was noch gesperrt ist, kommt als Rest zurück; vorher wird etwa eine Sekunde lang nachgefasst (Virenprüfung, Vorschau im Explorer).</summary>
    /// <remarks>Bei einer Namenskette (a→b→c) heißt eine zurückgebrachte Datei wie das Ziel einer anderen; am Namen allein ist der Stand dann nicht zu erkennen. Deshalb geht jede über ihren Zwischennamen,
    /// und kurz vor dem letzten Schritt steht sie als „A“ im Protokoll: Gibt es den Zwischennamen noch, gilt er, sonst das Protokoll (T-0830d).</remarks>
    static List<Datei> Zurueckrollen(List<Datei> alle, FileStream fs)
    {
        for (var versuch = 0; ; versuch++)
        {
            bool weiter;
            do
            {
                weiter = false;
                foreach (var d in alle.Where(d => d.Wo != Wo.Alt).Reverse().ToList())
                    if (!File.Exists(d.Alt) || d.Wo == Wo.Neu && d.Neu.Equals(d.Alt, StringComparison.OrdinalIgnoreCase)) weiter |= Versuch(d, d.Alt, Wo.Alt); // auch nur andere Großschreibung
                if (!weiter && alle.FirstOrDefault(d => d.Wo == Wo.Neu && alle.Any(x => x != d && x.Wo != Wo.Alt && x.Alt.Equals(d.Neu, StringComparison.OrdinalIgnoreCase))) is { } kreis) weiter = Versuch(kreis, kreis.Zwischen, Wo.Zwischen); // Tausch
            } while (weiter);
            var rest = alle.Where(d => d.Wo != Wo.Alt).ToList(); if (rest.Count == 0 || versuch == 10) return rest;
            Thread.Sleep(100);
        }
        bool Versuch(Datei d, string ziel, Wo wo)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(ziel)!); if (d.Wo == Wo.Neu) { Schieben(d.Neu, d.Zwischen); d.Wo = Wo.Zwischen; }
                if (wo == Wo.Alt) { Schreiben(fs, "A" + alle.IndexOf(d)); Schieben(d.Zwischen, d.Alt); d.Wo = Wo.Alt; }
                return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>Unterbrochenes Umbenennen zurücksetzen (Programmstart und vor dem nächsten Umbenennen). Liefert die Zahl der zurückgesetzten Dateien; was noch gesperrt ist, bleibt für das nächste Mal.</summary>
    public static int Aufraeumen(string ordner, Action<string, string> erlaubt)
    {
        var n = 0; if (!Directory.Exists(ordner)) return 0;
        foreach (var f in Directory.GetFiles(ordner, "*" + Endung))
            try
            {
                using var fs = new FileStream(f, FileMode.Open, FileAccess.ReadWrite, FileShare.None); // läuft in einem anderen Fenster noch: gesperrt
                string[] z; using (var r = new StreamReader(fs, leaveOpen: true)) z = r.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
                Kopf? k = null; try { k = z.Length > 0 ? JsonSerializer.Deserialize<Kopf>(z[0]) : null; } catch (JsonException) { } // abgeschnitten: Es war noch nichts umbenannt
                if (k is null) { fs.Dispose(); File.Delete(f); continue; }
                if (z.Contains("3")) { if (k.Zurueck) Weg(k.Merkdatei); fs.Dispose(); File.Delete(f); continue; }
                var zurueck = z.Where(x => x[0] == 'A').ToHashSet(); for (var i = 0; i < k.Dateien.Count; i++) { var d = k.Dateien[i]; d.Wo = File.Exists(d.Zwischen) ? Wo.Zwischen : z.Contains("2") && !zurueck.Contains("A" + i) && File.Exists(d.Neu) ? Wo.Neu : Wo.Alt; }
                fs.Seek(0, SeekOrigin.End); Schreiben(fs, ""); // eine abgeschnittene Zeile beenden
                foreach (var d in k.Dateien.Where(d => d.Wo != Wo.Alt)) erlaubt(Ist(d), d.Alt);
                var offen = k.Dateien.Count(d => d.Wo != Wo.Alt); var rest = Zurueckrollen(k.Dateien, fs); n += offen - rest.Count;
                if (rest.Count == 0) { if (!k.Zurueck) Weg(k.Merkdatei); fs.Dispose(); File.Delete(f); }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
        return n;
    }
}
