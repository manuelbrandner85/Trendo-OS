using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Trendo.Core.Arch;

namespace Trendo.Core.DreiD;

/// <summary>T-0824b: ein Blender-Lauf der 3D-Studios. Startet nur Trendos eigene Skripte mit geprüfter SHA-256, meldet den Fortschritt und beendet beim Abbruch genau den selbst gestarteten Prozess.</summary>
public static class BlenderLauf
{
    /// <param name="skripte">Hauptskript zuerst, dann Module: Pfad und SHA-256. Der Modulname ist der Dateiname.</param>
    public static async Task Starten(string blender, JsonObject szene, IReadOnlyList<(string Pfad, string Sha)> skripte, IProgress<double>? fortschritt = null, TimeSpan? zeit = null, CancellationToken ct = default)
    {
        if (skripte.Count == 0) throw new InvalidOperationException("Es fehlt das Blender-Skript.");
        var expr = BlenderScript.Expr(skripte[0].Pfad, skripte[0].Sha, skripte.Skip(1).Select(s => (Path.GetFileNameWithoutExtension(s.Pfad), s.Pfad, s.Sha)));
        var json = Path.Combine(Path.GetTempPath(), $"trendo-3d-{Guid.NewGuid():N}.json"); await File.WriteAllTextAsync(json, szene.ToJsonString(), ct);
        try
        {
            var psi = new ProcessStartInfo(blender) { RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8 };
            foreach (var a in new[] { "-b", "--factory-startup", "--python-expr", expr, "--", json }) psi.ArgumentList.Add(a);
            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Blender ließ sich nicht starten.");
            string? fehler = null; var ok = false; var leser = new Leser(); using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct); cts.CancelAfter(zeit ?? TimeSpan.FromMinutes(20));
            var err = Leeren(proc.StandardError, cts.Token);
            try
            {
                while (await proc.StandardOutput.ReadLineAsync(cts.Token) is { } z)
                {
                    if (z.StartsWith("TRENDO_FEHLER", StringComparison.Ordinal)) fehler = z["TRENDO_FEHLER".Length..].Trim(); else if (z.StartsWith("TRENDO_OK", StringComparison.Ordinal)) ok = true; else if (leser.Zeile(z) is { } v) fortschritt?.Report(v);
                }
                await proc.WaitForExitAsync(cts.Token); await err;
            }
            catch (OperationCanceledException) { try { proc.Kill(true); } catch (InvalidOperationException) { /* schon beendet */ } if (ct.IsCancellationRequested) throw; throw new TimeoutException("Blender braucht zu lange und wurde beendet."); }
            if (fehler is not null) throw new InvalidDataException("Blender: " + fehler);
            if (!ok) throw new InvalidDataException("Blender hat die Aufgabe nicht beendet.");
        }
        finally { try { File.Delete(json); } catch (IOException) { /* Rest im Temp-Ordner, enthält nur die Szene */ } }
    }
    static async Task Leeren(StreamReader r, CancellationToken ct) { while (await r.ReadLineAsync(ct) is not null) { } }

    /// <summary>Fortschritt 0 … 1: bis 0,42 die Vorbereitung, dann die Samples. Bei Filmen zählt „TRENDO_BILD 3/120“.</summary>
    public sealed class Leser
    {
        bool _final; int _bild, _bilder = 1;
        public double? Zeile(string z)
        {
            if (z.StartsWith("TRENDO_FORTSCHRITT", StringComparison.Ordinal)) return double.TryParse(z["TRENDO_FORTSCHRITT".Length..].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? Math.Clamp(v, 0, 1) : null;
            if (z.StartsWith("TRENDO_PHASE final", StringComparison.Ordinal)) { _final = true; return null; }
            if (z.StartsWith("TRENDO_BILD", StringComparison.Ordinal)) { var t = z["TRENDO_BILD".Length..].Trim().Split('/'); if (t.Length == 2 && int.TryParse(t[0], out var a) && int.TryParse(t[1], out var b) && b > 0) { (_bild, _bilder) = (Math.Clamp(a - 1, 0, b), b); return .42 + .58 * _bild / _bilder; } return null; }
            return _final && PlanPhoto.Progress(z) is { } p ? Math.Min(1, .42 + .58 * (_bild + p) / _bilder) : null;
        }
    }

    /// <summary>Blender schreibt den vollen Speicherort in die .blend-Datei. Dieser Pfad (mit dem Benutzernamen) wird durch den bloßen Dateinamen ersetzt, die Länge bleibt gleich.</summary>
    public static int PfadeEntfernen(byte[] blend, string ordner, string ersatz)
    {
        var n = 0; foreach (var o in new[] { ordner.TrimEnd('\\', '/'), ordner.TrimEnd('\\', '/').Replace('\\', '/') }.Distinct())
        {
            var such = Encoding.UTF8.GetBytes(o); var neu = Encoding.UTF8.GetBytes("//" + ersatz); if (such.Length < 3) continue;
            for (var i = blend.AsSpan().IndexOf(such); i >= 0;) { var e = i; while (e < blend.Length && blend[e] != 0 && e - i < 1024) e++; blend.AsSpan(i, e - i).Clear(); if (neu.Length < e - i) neu.CopyTo(blend.AsSpan(i)); n++; var r = blend.AsSpan(e).IndexOf(such); i = r < 0 ? -1 : e + r; }
        }
        return n;
    }
}
