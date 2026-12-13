using System.Text.Json;
using Trendo.Core;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829b2 (Sicherheit, STUDIO-MODELS-01): Welche Quelle darf gefragt werden? Nur eine, die in diesem Dokument angehakt ist. Geht sie ins Internet, muss die Person sie außerdem
/// auf diesem PC für dieses Dokument angehakt haben – was in einer Datei steht, zählt nicht als Zustimmung, denn die Datei kann von jemand anderem kommen.
/// Die Freigabe liegt im Datenordner, nicht im Dokument; im Dokument steht nur ein zufälliges Kennzeichen. Sie gilt nur an dem Platz, an dem das Dokument liegt: Eine Kopie fragt neu.</summary>
public partial class MainWindow
{
    const string ModelsTokenField = "modelleKennung";
    string ModelsReleaseFile => Path.Combine(_core.DataRoot, "modelle-freigaben.json");
    /// <param name="Id">Dokument, Modell und Adresse der Quelle (<see cref="ModelsReleaseId"/>).</param>
    /// <param name="Ort">Datei, für die sie gilt, oder „neu:…“ für ein noch nie gespeichertes Dokument.</param>
    sealed record ModelsRelease1(string Id, string Ort)
    {
        public bool An(string ort) => string.Equals(Ort, ort, StringComparison.OrdinalIgnoreCase);
    }
    List<ModelsRelease1>? _modelsReleased;

    List<ModelsRelease1> ModelsReleased()
    {
        if (_modelsReleased is { } have) return have;
        try { return _modelsReleased = File.Exists(ModelsReleaseFile) ? [.. (JsonSerializer.Deserialize<List<ModelsRelease1>>(File.ReadAllText(ModelsReleaseFile)) ?? []).Where(r => r is { Id: not null, Ort: not null })] : []; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return _modelsReleased = []; } // im Zweifel nicht freigegeben
    }

    /// <summary>Die Quelle zu einem Schlüssel „Name|Modell“: nur bei genau gleichem Namen.</summary>
    static IKiBackend? ModelsBackend(IEnumerable<IKiBackend> all, string key) => all.FirstOrDefault(b => key.IndexOf('|') is var i and >= 0 && b.Name == key[..i]);

    /// <summary>Kennung der Freigabe: Dokument, Schlüssel und Adresse der Quelle. Zeigt der Name später woandershin, gilt sie nicht mehr.</summary>
    static string? ModelsReleaseId(ProgramDocument d, string key, IKiBackend b) => Js(d.Meta[ModelsTokenField]) is { Length: > 0 } token
        ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new[] { token, key, b.BaseUrl }))) : null;

    /// <summary>Platz des Dokuments: seine Datei; ohne Datei seine Kennung, die auch die Notsicherung im Namen trägt.</summary>
    static string ModelsOrt(ProgramDocument d) => d.Path is { } p ? Path.GetFullPath(p) : "neu:" + d.Id;

    bool ModelsMayAsk(ProgramDocument d, string key, IKiBackend b) => ModelsPicked(d).Contains(key)
        && (b is not IRemoteKiBackend || ModelsReleaseId(d, key, b) is { } id && ModelsReleased().Any(r => r.Id == id && r.An(ModelsOrt(d))));

    /// <summary>Angehakte Quellen im Internet, denen die Freigabe auf diesem PC fehlt.</summary>
    List<string> ModelsUnreleased(ProgramDocument d, IEnumerable<string> keys, IReadOnlyList<IKiBackend> all) => [.. keys.Where(k => ModelsBackend(all, k) is IRemoteKiBackend b && !ModelsMayAsk(d, k, b))];

    /// <summary>Die Person hakt eine Quelle im Internet an oder ab.</summary>
    void ModelsRelease(ProgramDocument d, string key, IKiBackend b, bool on)
    {
        if (on && Js(d.Meta[ModelsTokenField]).Length == 0) d.EditMeta(m => m[ModelsTokenField] = Guid.NewGuid().ToString("N"));
        if (ModelsReleaseId(d, key, b) is not { } id) return;
        var ort = ModelsOrt(d); var all = ModelsReleased(); if (all.Any(r => r.Id == id && r.An(ort)) == on) return;
        ModelsReleaseSet(on ? [.. all, new(id, ort)] : [.. all.Where(r => r.Id != id || !r.An(ort))]);
        _core.Audit.Append(CurrentPrincipal.Name, on ? "models.online-freigabe" : "models.online-ende", ModelsLabel(key));
    }

    void ModelsReleaseSet(List<ModelsRelease1> next)
    {
        _modelsReleased = next; // gilt sofort, auch wenn die Platte gerade nicht mitspielt
        AtomicFile.WriteAllText(ModelsReleaseFile, JsonSerializer.Serialize(next));
    }

    /// <summary>Ein Dokument liegt jetzt in einer anderen Datei. Beim ersten Speichern und wenn die Datei nur ihren Namen ändert, zieht die Freigabe mit um;
    /// „Speichern unter“ ergibt eine Kopie, sie braucht einen neuen Haken. Was für eine überschriebene Datei galt, endet.</summary>
    void ModelsGespeichert(string? alt, ProgramDocument d, bool umbenannt)
    {
        var neu = ModelsOrt(d); var von = alt is null ? "neu:" + d.Id : umbenannt ? Path.GetFullPath(alt) : null;
        ModelsUmzug(r => von is not null && r.An(von) ? neu : r.An(neu) ? null : r.Ort);
    }

    /// <summary>Trendo hat eine Datei oder einen Ordner umbenannt oder verschoben: Freigaben der Dokumente darin gelten am neuen Platz weiter.</summary>
    void ModelsVerschoben(string von, string nach)
    {
        von = Path.TrimEndingDirectorySeparator(Path.GetFullPath(von)); nach = Path.TrimEndingDirectorySeparator(Path.GetFullPath(nach));
        static bool In(string p, string o) => p.StartsWith(o + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
        ModelsUmzug(r => r.An(von) || In(r.Ort, von) ? nach + r.Ort[von.Length..] : r.An(nach) || In(r.Ort, nach) ? null : r.Ort);
    }

    /// <summary>Platz jeder Freigabe neu bestimmen (null = endet). Scheitert das Schreiben, stört das weder Speichern noch Verschieben: Nach dem nächsten Start fragt Trendo dann noch einmal.</summary>
    void ModelsUmzug(Func<ModelsRelease1, string?> ort)
    {
        var all = ModelsReleased(); List<ModelsRelease1> next = [.. all.Select(r => (r, Neu: ort(r))).Where(x => x.Neu is not null).Select(x => x.r with { Ort = x.Neu! }).Distinct()];
        if (next.SequenceEqual(all)) return;
        try { ModelsReleaseSet(next); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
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

    static string ModelsUnreleasedText(IReadOnlyList<string> keys) => $"Nichts gesendet – erst unten bei den Modellen anhaken (Internet, noch nicht freigegeben): {string.Join(", ", keys.Select(ModelsLabel))}";
}
