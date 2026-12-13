using System.Text.Json;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829b2 (Sicherheit, STUDIO-MODELS-01): Welche Quelle darf gefragt werden? Nur eine, die in diesem Dokument angehakt ist. Geht sie ins Internet, muss die Person sie außerdem
/// auf diesem PC für dieses Dokument angehakt haben – was in einer Datei steht, zählt nicht als Zustimmung, denn die Datei kann von jemand anderem kommen.
/// Die Freigabe liegt im Datenordner, nicht im Dokument; im Dokument steht nur ein zufälliges Kennzeichen.</summary>
public partial class MainWindow
{
    const string ModelsTokenField = "modelleKennung";
    string ModelsReleaseFile => Path.Combine(_core.DataRoot, "modelle-freigaben.json");
    HashSet<string>? _modelsReleased;

    HashSet<string> ModelsReleased()
    {
        if (_modelsReleased is { } have) return have;
        try { return _modelsReleased = File.Exists(ModelsReleaseFile) ? JsonSerializer.Deserialize<HashSet<string>>(File.ReadAllText(ModelsReleaseFile)) ?? [] : []; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return _modelsReleased = []; } // im Zweifel nicht freigegeben
    }

    /// <summary>Die Quelle zu einem Schlüssel „Name|Modell“: nur bei genau gleichem Namen.</summary>
    static IKiBackend? ModelsBackend(IEnumerable<IKiBackend> all, string key) => all.FirstOrDefault(b => key.IndexOf('|') is var i and >= 0 && b.Name == key[..i]);

    /// <summary>Kennung der Freigabe: Dokument, Schlüssel und Adresse der Quelle. Zeigt der Name später woandershin, gilt sie nicht mehr.</summary>
    static string? ModelsReleaseId(ProgramDocument d, string key, IKiBackend b) => Js(d.Meta[ModelsTokenField]) is { Length: > 0 } token
        ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new[] { token, key, b.BaseUrl }))) : null;

    bool ModelsMayAsk(ProgramDocument d, string key, IKiBackend b) => ModelsPicked(d).Contains(key) && (b is not IRemoteKiBackend || ModelsReleaseId(d, key, b) is { } id && ModelsReleased().Contains(id));

    /// <summary>Angehakte Quellen im Internet, denen die Freigabe auf diesem PC fehlt.</summary>
    List<string> ModelsUnreleased(ProgramDocument d, IEnumerable<string> keys, IReadOnlyList<IKiBackend> all) => [.. keys.Where(k => ModelsBackend(all, k) is IRemoteKiBackend b && !ModelsMayAsk(d, k, b))];

    /// <summary>Die Person hakt eine Quelle im Internet an oder ab.</summary>
    void ModelsRelease(ProgramDocument d, string key, IKiBackend b, bool on)
    {
        if (on && Js(d.Meta[ModelsTokenField]).Length == 0) d.EditMeta(m => m[ModelsTokenField] = Guid.NewGuid().ToString("N"));
        if (ModelsReleaseId(d, key, b) is not { } id) return;
        var next = new HashSet<string>(ModelsReleased()); if (!(on ? next.Add(id) : next.Remove(id))) return;
        _modelsReleased = next; // gilt sofort, auch wenn die Platte gerade nicht mitspielt
        AtomicFile.WriteAllText(ModelsReleaseFile, JsonSerializer.Serialize(next));
        _core.Audit.Append(CurrentPrincipal.Name, on ? "models.online-freigabe" : "models.online-ende", ModelsLabel(key));
    }

    /// <summary>Ein Dienst, der sonst von selbst auf andere Modelle ausweicht, hier auf das angehakte Modell beschränkt: Die anderen hat niemand ausgewählt.</summary>
    sealed class ModelsPinned(IKiBackend inner, string model) : IRemoteKiBackend, IStreamingKiBackend
    {
        public string Name => inner.Name; public string BaseUrl => inner.BaseUrl;
        public Task<bool> IsUpAsync(CancellationToken ct = default) => inner.IsUpAsync(ct);
        public async Task<IReadOnlyList<string>> ModelsAsync(CancellationToken ct = default) => [.. (await inner.ModelsAsync(ct)).Where(m => m == model)];
        public Task<string> ChatAsync(string m, IReadOnlyList<KiMessage> messages, CancellationToken ct = default) => inner.ChatAsync(m, messages, ct);
        public Task<string> ChatStreamAsync(string m, IReadOnlyList<KiMessage> messages, Action<string> onDelta, CancellationToken ct = default) =>
            inner is IStreamingKiBackend s ? s.ChatStreamAsync(m, messages, onDelta, ct) : inner.ChatAsync(m, messages, ct);
    }

    static string ModelsUnreleasedText(IReadOnlyList<string> keys) => $"Noch nicht freigegeben: {string.Join(", ", keys.Select(ModelsLabel))}. "
        + (keys.Count == 1 ? "Diese KI läuft" : "Diese KIs laufen") + " im Internet. Es wurde nichts gesendet. Hake sie bei den Modellen an, wenn sie deine Fragen und ihren bisherigen Gesprächsverlauf bekommen darf.";
}
