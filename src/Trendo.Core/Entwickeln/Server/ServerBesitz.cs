using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Trendo.Core.Entwickeln.Server;

/// <summary>T-0825k: Welche Datei gehört zu welcher Kennung? An der Kennung hängen Container, Daten und Passwörter. Eine kopierte oder fremde Datei darf sie deshalb nicht übernehmen.
/// Dazu merkt sich die Liste den festen Projektnamen in Docker (er bleibt beim Umbenennen) und den Stand, den dieser Plan zuletzt gestartet hat.</summary>
public sealed class ServerBesitz(string datei)
{
    public sealed class Eintrag { public string Pfad { get; set; } = ""; public string Projekt { get; set; } = ""; public string Lauf { get; set; } = ""; public List<string> Staende { get; set; } = []; }
    const int MaxStaende = 200; Dictionary<string, Eintrag>? _da;
    Dictionary<string, Eintrag> Da
    {
        get
        {
            if (_da is not null) return _da; if (!File.Exists(datei)) return _da = [];
            try { return _da = JsonSerializer.Deserialize<Dictionary<string, Eintrag>>(File.ReadAllText(datei)) ?? []; }
            catch (JsonException e) { throw new InvalidOperationException($"Die Liste der Server-Projekte ({Path.GetFileName(datei)}) ist beschädigt. Benenne sie um und versuch es noch einmal.", e); }
        }
    }
    public static string Sha(string t) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(t)));
    public Eintrag? Von(string kennung) => Da.GetValueOrDefault(kennung);
    public bool Kennt(string kennung, string stand) => Von(kennung)?.Staende.Contains(stand[..16]) == true;
    public void Merken(string kennung, string pfad, string stand)
    {
        stand = stand[..16]; var e = Von(kennung); if (e is not null && e.Pfad == pfad && e.Staende.Count > 0 && e.Staende[^1] == stand) return; e ??= Da[kennung] = new(); e.Pfad = pfad; e.Staende.Remove(stand); e.Staende.Add(stand); if (e.Staende.Count > MaxStaende) e.Staende.RemoveAt(0); Schreiben();
    }
    public void Aendern(string kennung, Action<Eintrag> f) { if (Von(kennung) is not { } e) Da[kennung] = e = new(); f(e); Schreiben(); }
    void Schreiben() { Directory.CreateDirectory(Path.GetDirectoryName(datei)!); AtomicFile.WriteAllText(datei, JsonSerializer.Serialize(Da)); }
}
