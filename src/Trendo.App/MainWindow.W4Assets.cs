using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>X-07: Freie Assets – Reiter „3D & Texturen“ im Medienbrowser (Poly Haven).</summary>
public partial class MainWindow
{
    public string AssetFolder => WorkFolder("Assets");
    private IReadOnlyList<AssetHit> _assetHits = [];
    private int _assetType = 2; private string _assetQuery = "";
    public Func<string, Task<string>> AssetGet { get; set; } = async url => await OssHttp.GetStringAsync(url);
    public Func<string, string, Task> AssetDownload { get; set; } = async (url, file) => { await using var s = await OssHttp.GetStreamAsync(url); await using var f = File.Create(file); await s.CopyToAsync(f); };

    private void InitW4Assets() => RegisterTab(KreativTabs, "assets", "Freie Bilder & Klänge", "X-07", AssetView, "asset", "textur", "hdri", "modell", "cc0", "kostenlos", "poly haven", "bilder", "fotos", "klänge", "geräusche", "sounds", "wikimedia", "commons", "medienbrowser");

    public async Task AssetSearch(int type, string q)
    {
        _assetType = type; _assetQuery = q; MediaTab = "3d";
        if (_core.Offline) { Say("Trendo ist offline. Die Suche braucht Internet.", "assets"); return; }
        try { _assetHits = FreeAssets.ParseList(await AssetGet(FreeAssets.ListUrl(FreeAssets.Types[type].Api)), q); _w45Msg = _assetHits.Count == 0 ? "Nichts gefunden. Versuch ein englisches Wort, z. B. „rock“." : ""; }
        catch (Exception ex) { _assetHits = []; _w45Msg = "Suche hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex); }
        Show("assets");
    }

    public async Task<string?> AssetFetch(AssetHit h)
    {
        var dir = Path.Combine(AssetFolder, DevStudio.SafeName(h.Id));
        try
        {
            var plan = FreeAssets.Plan(await AssetGet(FreeAssets.FilesUrl(h.Id)), h.Type);
            var fetched = new List<FreeAssets.FetchedFile>(); // T-0735: Lizenz- und Quellenbeleg je Datei
            foreach (var f in plan)
            {
                var target = Path.GetFullPath(Path.Combine(dir, f.RelPath));
                if (!target.StartsWith(Path.GetFullPath(dir) + Path.DirectorySeparatorChar)) throw new InvalidDataException("Unsicherer Pfad");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                // T-0715 (Hülle E3): erst als Zwischendatei laden und prüfen, dann unter den richtigen Namen schieben – ein Abbruch mitten im Laden
                // hinterlässt keine halbe Datei, die wie eine fertige aussieht
                var part = target + ".~" + Guid.NewGuid().ToString("N")[..8] + ".teil";
                try
                {
                    await AssetDownload(f.Url, part);
                    if (!FreeAssets.Md5Ok(part, f.Md5)) throw new InvalidDataException("Datei beschädigt: " + f.RelPath);
                    SafeFile.Move(part, target);
                    fetched.Add(new(f.RelPath, f.Url, new FileInfo(target).Length, FreeAssets.Sha256File(target), f.Md5));
                }
                finally { try { if (File.Exists(part)) File.Delete(part); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
            }
            FreeAssets.WriteLicense(dir, h.Id, h.Name);
            var (provText, provJson) = FreeAssets.Provenance(h.Id, h.Name, fetched, DateTimeOffset.Now);
            AtomicFile.WriteAllText(Path.Combine(dir, "HERKUNFT.txt"), provText); AtomicFile.WriteAllText(Path.Combine(dir, "herkunft.json"), provJson);
            _core.Audit.Append(Principal.LocalOwner.Name, "asset.fetch", $"{h.Id} {plan.Count} Dateien");
            Say($"„{h.Name}“ geladen ({plan.Count} Dateien, Lizenz CC0 liegt bei).", "assets");
            return dir;
        }
        catch (Exception ex) { Say("Laden hat nicht geklappt: " + Trendo.Core.FriendlyError.Say(ex), "assets"); return null; }
    }

    private Control AssetPolyHaven()
    {
        var sp = new StackPanel { Spacing = 8, Children = { P("Freie Modelle, Texturen und Himmel von Poly Haven (CC0).") } };
        var type = new ComboBox { Name = "asset-type", ItemsSource = FreeAssets.Types.Select(t => t.Label).ToList(), SelectedIndex = _assetType, Width = 160 };
        var q = new TextBox { Name = "asset-query", Text = _assetQuery, PlaceholderText = "z. B. rock, wood, sky", Width = 220 };
        sp.Children.Add(new WrapPanel { Children = { type, q, Act("asset-search", "Suchen", () => _ = AssetSearch(Math.Max(0, type.SelectedIndex), q.Text ?? ""), true) } });
        var i = 0;
        foreach (var h in _assetHits)
        {
            var hit = h;
            sp.Children.Add(Card(Row(new StackPanel { Children = { new TextBlock { Text = h.Name, Foreground = Text, FontSize = 12.5 }, P($"Poly Haven · CC0 · {string.Join(", ", h.Categories.Take(3))}", null, 10.5) } },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Children = {
                    Act($"asset-web-{i}", "Ansehen", () => Launch("https://polyhaven.com/a/" + hit.Id)), Act($"asset-get-{i}", "Laden", () => _ = AssetFetch(hit)) } })));
            i++;
        }
        sp.Children.Add(H("Weitere freie Quellen", 14));
        var j = 0;
        foreach (var s in FreeAssets.Sources)
        {
            var src = s;
            sp.Children.Add(Card(Row(new StackPanel { Children = { new TextBlock { Text = s.Name, Foreground = Text, FontSize = 12.5 }, P($"{s.What} · Lizenz: {s.License}", null, 10.5) } }, Act($"asset-src-{j++}", "Öffnen", () => LaunchWeb(src.Url)))));
        }
        sp.Children.Add(Act("asset-folder", "Assets-Ordner öffnen", () => Launch(AssetFolder)));
        return sp;
    }
}
