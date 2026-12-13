using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Trendo.Core;
using Trendo.Core.Pod;
using Trendo.Core.Programs;
using IoPath = System.IO.Path;

namespace Trendo.App;

/// <summary>Print on Demand: eigenes Printful-Konto verbinden, Katalog, echte Mockups, Produkt anlegen. Designs liegen dafür kurz im eigenen Netlify-Konto. Bestellungen löst dieser Teil nicht aus.</summary>
public partial class MainWindow
{
    const string PfKey = PodTestRun.PrintfulKey, NfKey = PodTestRun.NetlifyKey, // T-0753 N7: Schlüsselnamen nur in PodTestRun
         NfSite = "pod-netlify-site", NfUrl = "pod-netlify-url";
    static readonly HttpFetch PodHttp = new(new HttpClient { Timeout = TimeSpan.FromMinutes(3) });
    IReadOnlyList<PfProduct> _pfCatalog = [];
    PfProduct? _pfProduct;
    IReadOnlyList<PfVariant> _pfVariants = [];
    IReadOnlyList<PfPlacement> _pfPlacements = [];
    readonly HashSet<int> _pfChosen = [];
    string _pfPlacement = "", _pfSearch = "";
    bool _pfBusy;
    DateTime _pfLastMockup = DateTime.MinValue;
    readonly List<Bitmap> _pfMockupImages = [];
    string _pfLastPngHash = "", _pfMockupHash = "", _pfName = "", _pfPrice = "";

    /// <summary>Für Tests: Netz, Wartezeit und Ausgabe der Druckdatei nachbilden.</summary>
    public IWebSend? PodWebOverride { get; set; }
    public Func<TimeSpan, CancellationToken, Task>? PodDelayOverride { get; set; }
    public Func<ProgramDocument, byte[]>? PodPngOverride { get; set; }
    public TimeSpan PodMockupGap { get; set; } = TimeSpan.FromSeconds(30);
    public IReadOnlyList<string> PodMockupUrls { get; private set; } = [];
    public long? PodLastProduct { get; private set; }

    IWebSend PodWeb => PodWebOverride ?? PodHttp;
    Task PodWait(TimeSpan t, CancellationToken ct = default) => (PodDelayOverride ?? Task.Delay)(t, ct);
    string? PodSecret(string key) { try { return _core.Secrets.Get(key) is { Length: > 0 } v ? v : null; } catch (Exception e) when (e is IOException or InvalidOperationException or UnauthorizedAccessException) { return null; } }
    public bool PodPrintfulOn => PodSecret(PfKey) is not null;
    public bool PodNetlifyOn => PodSecret(NfKey) is not null;

    void PodSay(string text) { _progMsg[PodKey] = text; Show(PodKey); }

    /// <summary>Führt eine Aktion aus, zeigt Fehler verständlich und sperrt Doppelklicks.</summary>
    async Task<bool> PodRun(Func<Task> work)
    {
        if (_pfBusy) return false;
        _pfBusy = true;
        try { await work(); return true; }
        catch (PodServiceException e) { _progMsg[PodKey] = e.Message; return false; }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or IOException) { _progMsg[PodKey] = "Keine Verbindung. Ist das Internet erreichbar?"; return false; }
        finally { _pfBusy = false; Show(PodKey); }
    }

    /// <summary>Prüft den Schlüssel und speichert ihn nur, wenn er gilt.</summary>
    public Task<bool> PodPrintfulConnect(string token) => PodRun(async () =>
    {
        token = token.Trim();
        if (token.Length == 0) throw new PodServiceException("Füge zuerst deinen Printful-Schlüssel ein.");
        await new PrintfulClient(PodWeb, token).CheckAsync();
        _core.Secrets.Set(PfKey, token);
        _core.Audit.Append(Principal.LocalOwner.Name, "pod.printful", "verbunden");
        _progMsg[PodKey] = "Printful ist verbunden.";
    });

    public void PodPrintfulDisconnect()
    {
        _core.Secrets.Delete(PfKey);
        _pfCatalog = []; _pfProduct = null; _pfVariants = []; _pfPlacements = []; _pfChosen.Clear(); PodMockupUrls = []; _pfMockupImages.Clear();
        _core.Audit.Append(Principal.LocalOwner.Name, "pod.printful", "getrennt");
        Show(PodKey);
    }

    public Task<bool> PodNetlifyConnect(string token) => PodRun(async () =>
    {
        token = token.Trim();
        if (token.Length == 0) throw new PodServiceException("Füge zuerst deinen Netlify-Schlüssel ein.");
        var (id, url) = await new NetlifyDesignHost(PodWeb, token).CreateSiteAsync();
        _core.Secrets.Set(NfKey, token); _core.Secrets.Set(NfSite, id); _core.Secrets.Set(NfUrl, url);
        _core.Audit.Append(Principal.LocalOwner.Name, "pod.netlify", "verbunden");
        _progMsg[PodKey] = "Design-Ablage ist eingerichtet.";
    });

    PrintfulClient Pf() => new(PodWeb, PodSecret(PfKey) ?? throw new PodServiceException("Verbinde zuerst dein Printful-Konto."));

    public Task<bool> PodLoadCatalog() => PodRun(async () => { _pfCatalog = await Pf().CatalogAsync(); _progMsg[PodKey] = $"{_pfCatalog.Count} Produkte geladen."; });

    public Task<bool> PodChooseProduct(PfProduct p) => PodRun(async () =>
    {
        var c = Pf();
        var variants = await c.VariantsAsync(p.Id);
        var placements = await c.PlacementsAsync(p.Id);
        _pfProduct = p; _pfVariants = variants; _pfPlacements = placements; _pfChosen.Clear(); PodMockupUrls = []; _pfMockupImages.Clear();
        _pfPlacement = placements.FirstOrDefault()?.Key ?? "";
        if (variants.FirstOrDefault(v => v.InStock) is { } first) _pfChosen.Add(first.Id);
        _progMsg[PodKey] = "";
    });

    public void PodToggleVariant(int id) { if (!_pfChosen.Remove(id)) _pfChosen.Add(id); Show(PodKey); }

    byte[] PodPng(ProgramDocument d)
    {
        if (PodPngOverride is { } fake) return fake(d);
        var f = IoPath.Combine(IoPath.GetTempPath(), "trendo-pod-" + Guid.NewGuid().ToString("N") + ".png");
        try { PodExportPng(d, f); return File.ReadAllBytes(f); }
        finally { try { File.Delete(f); } catch (IOException) { } }
    }

    /// <summary>Stellt das Design unter einer nicht erratbaren Adresse bereit.</summary>
    async Task<(NetlifyDesignHost Host, string Site, string Url)> PodUpload(ProgramDocument d)
    {
        if (PodSecret(NfKey) is not { } token || PodSecret(NfSite) is not { } site || PodSecret(NfUrl) is not { } baseUrl)
            throw new PodServiceException("Richte zuerst die Design-Ablage ein.");
        var host = new NetlifyDesignHost(PodWeb, token);
        var name = NetlifyDesignHost.RandomName();
        var png = PodPng(d);
        _pfLastPngHash = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(png));
        try { await host.DeployAsync(site, NetlifyDesignHost.Zip([(name, png)]), PodWait); }
        catch (PodServiceException) { await PodClearQuiet(host, site); throw; }
        _core.Audit.Append(Principal.LocalOwner.Name, "pod.netlify", "design bereitgestellt");
        return (host, site, baseUrl.TrimEnd('/') + "/" + name);
    }

    /// <summary>Leert die Ablage. Ein Fehler dabei darf das Ergebnis der eigentlichen Aktion nicht verfälschen, deshalb gibt es nur einen Hinweis.</summary>
    async Task PodClearQuiet(NetlifyDesignHost host, string site)
    {
        try { await host.DeployAsync(site, NetlifyDesignHost.Zip([]), PodWait); }
        catch (Exception e) when (e is PodServiceException or HttpRequestException or TaskCanceledException or IOException) { _progMsg[PodKey] = (_progMsg.GetValueOrDefault(PodKey) ?? "") + " Die Design-Ablage konnte nicht geleert werden, das wird beim nächsten Mal nachgeholt."; }
    }

    /// <summary>Schließt ein noch offenes Produkt ab. Solange Printful die Datei nicht hat, darf die Ablage nicht überschrieben werden.</summary>
    async Task PodSettlePending()
    {
        var pending = new PodPendingStore(_core.DataRoot);
        if (pending.Get() is not { } p) return;
        var state = await Pf().ProductFilesStateAsync(p.ProductId);
        if (state == PfFileState.Waiting) throw new PodServiceException("Printful verarbeitet noch die letzte Datei. Versuche es gleich noch einmal.");
        if (state == PfFileState.Ready) new PodShopStore(_core.DataRoot).Add(p.Item);
        if (PodSecret(NfKey) is { } token && PodSecret(NfSite) is { } site) await PodClearQuiet(new NetlifyDesignHost(PodWeb, token), site);
        pending.Clear();
        if (state == PfFileState.Failed) throw new PodServiceException("Printful konnte die Datei des letzten Produkts nicht verarbeiten. Es wurde nicht in den Shop übernommen.");
    }

    /// <summary>Erzeugt echte Mockups bei Printful und leert danach die Ablage.</summary>
    public Task<bool> PodMakeMockups(ProgramDocument d) => PodRun(async () =>
    {
        if (_pfProduct is not { } product || _pfChosen.Count == 0) throw new PodServiceException("Wähle zuerst Produkt und Variante.");
        var left = PodMockupGap - (DateTime.UtcNow - _pfLastMockup);
        if (left > TimeSpan.Zero) throw new PodServiceException($"Printful erlaubt nur wenige Mockups pro Minute. Noch {Math.Ceiling(left.TotalSeconds)} Sekunden.");
        await PodSettlePending();
        var (host, site, url) = await PodUpload(d);
        try
        {
            var c = Pf();
            _pfLastMockup = DateTime.UtcNow;
            var task = await c.StartMockupAsync(product.Id, _pfChosen, _pfPlacement, url);
            for (var i = 0; i < 40 && !task.Done && !task.Failed; i++) { await PodWait(TimeSpan.FromSeconds(3), default); task = await c.MockupAsync(task.Key); }
            if (task.Failed) throw new PodServiceException("Printful konnte kein Mockup erzeugen: " + (task.Error ?? "unbekannter Grund"));
            if (!task.Done) throw new PodServiceException("Printful braucht zu lange. Versuche es gleich noch einmal.");
            PodMockupUrls = task.Urls;
            _pfMockupHash = _pfLastPngHash;
            _pfMockupImages.Clear();
            foreach (var u in task.Urls.Take(6))
            {
                var r = await PodWeb.SendAsync("GET", u, new Dictionary<string, string>());
                if (!r.Ok) continue;
                try { using var ms = new MemoryStream(r.Body); _pfMockupImages.Add(Bitmap.DecodeToWidth(ms, 420)); }
                catch (Exception e) when (e is ArgumentException or InvalidOperationException or NullReferenceException) { }
            }
            _progMsg[PodKey] = $"{task.Urls.Count} Mockups erzeugt.";
        }
        finally { await PodClearQuiet(host, site); }
    });

    /// <summary>Legt das Design als Produkt im eigenen Printful-Bestand an. Bestellt nichts. Die Ablage wird erst geleert, wenn Printful die Datei übernommen hat.</summary>
    public Task<bool> PodCreateProduct(ProgramDocument d, string name, decimal retail) => PodRun(async () =>
    {
        if (_pfProduct is null || _pfChosen.Count == 0) throw new PodServiceException("Wähle zuerst Produkt und Variante.");
        if (string.IsNullOrWhiteSpace(name)) throw new PodServiceException("Gib dem Produkt einen Namen.");
        if (retail <= 0) throw new PodServiceException("Gib einen Verkaufspreis an.");
        if (retail != Math.Round(retail, 2)) throw new PodServiceException("Der Preis darf höchstens zwei Nachkommastellen haben.");
        await PodSettlePending();
        PodLastProduct = null;
        var (host, site, url) = await PodUpload(d);
        var c = Pf();
        var image = _pfMockupHash == _pfLastPngHash ? PodMockupUrls.FirstOrDefault() : null; // nie das Mockup eines älteren Designs zeigen
        var clear = true;
        try
        {
            var created = await c.CreateProductAsync(name.Trim(), _pfChosen.Select(id => (id, retail)), url, _pfPlacement, image);
            PodLastProduct = created;
            clear = false; // Printful hat das Produkt, holt die Datei aber erst noch ab
            _core.Audit.Append(Principal.LocalOwner.Name, "pod.printful", "produkt angelegt");
            var state = PfFileState.Waiting;
            for (var i = 0; i < 24 && state == PfFileState.Waiting; i++)
            {
                try { state = await c.ProductFilesStateAsync(created); } catch (PodServiceException) { break; }
                if (state == PfFileState.Waiting) await PodWait(TimeSpan.FromSeconds(5), default);
            }
            IReadOnlyList<PodShopVariant> variants = [];
            try { variants = await c.ProductVariantsAsync(created); } catch (PodServiceException) { state = PfFileState.Waiting; }
            var item = new PodShopItem(Guid.NewGuid().ToString("N"), name.Trim(), retail, image ?? "", created, [.. variants]);
            if (state == PfFileState.Ready) { new PodShopStore(_core.DataRoot).Add(item); clear = true; _progMsg[PodKey] = "Produkt ist bei Printful angelegt und im Shop."; _pfName = ""; _pfPrice = ""; }
            else if (state == PfFileState.Failed) { clear = true; throw new PodServiceException("Printful konnte die Datei nicht verarbeiten. Das Produkt wurde nicht in den Shop übernommen."); }
            else { new PodPendingStore(_core.DataRoot).Set(new(created, item)); _progMsg[PodKey] = "Produkt ist angelegt, Printful verarbeitet die Datei noch. Es erscheint danach im Shop."; }
        }
        finally { if (clear) await PodClearQuiet(host, site); }
    });

    void PodNetlifyDisconnect()
    {
        foreach (var k in new[] { NfKey, NfSite, NfUrl }) _core.Secrets.Delete(k);
        _core.Audit.Append(Principal.LocalOwner.Name, "pod.netlify", "getrennt");
        Show(PodKey);
    }

    static decimal PodParsePrice(string? text) { try { return Finance.ParseAmount(text ?? ""); } catch (Exception e) when (e is FormatException or OverflowException) { return 0m; } }

    /// <summary>Feld für einen Zugangsschlüssel. Feste Breite, damit ein langer Schlüssel das Studio nicht aus dem Bild schiebt.</summary>
    TextBox PodSecretBox(string name, string hint) => new() { Name = name, PasswordChar = '•', PlaceholderText = hint, TextWrapping = TextWrapping.NoWrap, HorizontalAlignment = HorizontalAlignment.Stretch };

    /// <summary>Schlüssel holen, einfügen, verbinden: untereinander statt nebeneinander, so bleibt alles sichtbar, auch in schmalen Bereichen.</summary>
    static Control PodKeyRow(Button get, TextBox box, Button connect) => new StackPanel { Spacing = 6, MaxWidth = 460, HorizontalAlignment = HorizontalAlignment.Left, Children = { get, box, connect } };

    Button PodBtn(string name, string text, Func<Task> act, bool accent = false)
    {
        var b = new Button { Name = name, Content = text, Padding = new Thickness(10, 4), IsEnabled = !_pfBusy };
        if (accent) b.Classes.Add("accent");
        b.Click += async (_, _) => await act();
        return b;
    }

    Control PodPrintfulPanel(ProgramDocument d)
    {
        var sp = new StackPanel { Name = "pod-printful", Spacing = 6, Margin = new Thickness(0, 12, 0, 0) };
        sp.Children.Add(H("Printful anbinden", 13));
        if (!PodPrintfulOn)
        {
            sp.Children.Add(P("Mit deinem eigenen Printful-Konto siehst du echte Produkte und Mockups. Der Schlüssel liegt verschlüsselt in Trendo.", Muted, 11));
            var token = PodSecretBox("pod-pf-token", "Printful-Schlüssel einfügen");
            sp.Children.Add(PodKeyRow(PodBtn("pod-pf-get", "Schlüssel bei Printful holen", () => { Launch(PrintfulClient.TokenPage); return Task.CompletedTask; }), token, PodBtn("pod-pf-connect", "Verbinden", () => PodPrintfulConnect(token.Text ?? ""), true)));
            return sp;
        }
        sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { new TextBlock { Name = "pod-pf-state", Text = "✓ Printful verbunden", Foreground = SchriftFarbe("#3DDC84"), FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, PodBtn("pod-pf-load", _pfCatalog.Count == 0 ? "Katalog laden" : "Katalog neu laden", PodLoadCatalog), PodBtn("pod-pf-off", "Trennen", () => { PodPrintfulDisconnect(); return Task.CompletedTask; }) } });

        if (!PodNetlifyOn)
        {
            sp.Children.Add(P("Printful holt Designs nur von einer Internetadresse ab. Dafür liegt das Design kurz in deinem eigenen Netlify-Konto unter einem nicht erratbaren Namen und wird danach aus der Ablage genommen.", Muted, 11));
            var token = PodSecretBox("pod-nf-token", "Netlify-Schlüssel einfügen");
            sp.Children.Add(PodKeyRow(PodBtn("pod-nf-get", "Schlüssel bei Netlify holen", () => { Launch(NetlifyDesignHost.TokenPage); return Task.CompletedTask; }), token, PodBtn("pod-nf-connect", "Ablage einrichten", () => PodNetlifyConnect(token.Text ?? ""), true)));
        }

        else sp.Children.Add(PodBtn("pod-nf-off", "Design-Ablage trennen", () => { PodNetlifyDisconnect(); return Task.CompletedTask; }));

        if (_pfCatalog.Count > 0)
        {
            var search = new TextBox { Name = "pod-pf-search", Text = _pfSearch, PlaceholderText = "Produkt suchen", MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left };
            search.LostFocus += (_, _) => { if ((search.Text ?? "") != _pfSearch) { _pfSearch = search.Text ?? ""; Show(PodKey); } };
            sp.Children.Add(search);
            var grid = new WrapPanel { Name = "pod-pf-catalog" };
            foreach (var p in _pfCatalog.Where(x => _pfSearch.Length == 0 || x.Title.Contains(_pfSearch, StringComparison.OrdinalIgnoreCase) || x.Type.Contains(_pfSearch, StringComparison.OrdinalIgnoreCase)).Take(24))
            {
                var pick = p;
                var b = PodBtn("pod-pf-prod-" + p.Id, p.Title, () => PodChooseProduct(pick));
                if (_pfProduct?.Id == p.Id) b.Classes.Add("accent");
                b.Margin = new Thickness(0, 0, 6, 6);
                grid.Children.Add(b);
            }
            sp.Children.Add(grid);
        }

        if (_pfProduct is { } chosen)
        {
            sp.Children.Add(H(chosen.Title, 13));
            if (_pfPlacements.Count > 0)
            {
                var place = new ComboBox { Name = "pod-pf-placement", ItemsSource = _pfPlacements.Select(x => x.Label).ToList(), SelectedIndex = Math.Max(0, _pfPlacements.ToList().FindIndex(x => x.Key == _pfPlacement)) };
                place.SelectionChanged += (_, _) => { if (place.SelectedIndex >= 0) _pfPlacement = _pfPlacements[place.SelectedIndex].Key; };
                sp.Children.Add(place);
            }
            var variants = new WrapPanel { Name = "pod-pf-variants" };
            foreach (var v in _pfVariants.Take(40))
            {
                var id = v.Id;
                var cb = new CheckBox { Name = "pod-pf-var-" + v.Id, IsChecked = _pfChosen.Contains(v.Id), IsEnabled = v.InStock, Content = $"{v.Size} {v.Color} · {v.Price:0.00}", FontSize = 11, Margin = new Thickness(0, 0, 10, 2) };
                cb.IsCheckedChanged += (_, _) => { if ((cb.IsChecked == true) != _pfChosen.Contains(id)) PodToggleVariant(id); };
                variants.Children.Add(cb);
            }
            sp.Children.Add(variants);
            sp.Children.Add(PodBtn("pod-pf-mockup", "Mockups erzeugen", () => PodMakeMockups(d), true));
            if (_pfMockupImages.Count > 0)
            {
                var shots = new WrapPanel { Name = "pod-pf-shots" };
                foreach (var img in _pfMockupImages) shots.Children.Add(new Image { Source = img, Width = 200, Margin = new Thickness(0, 0, 8, 8) });
                sp.Children.Add(shots);
            }
            var name = new TextBox { Name = "pod-pf-name", Text = _pfName, PlaceholderText = "Name des Produkts", MinWidth = 240 };
            var price = new TextBox { Name = "pod-pf-price", Text = _pfPrice, PlaceholderText = "Verkaufspreis mit Versand", Width = 170 };
            name.TextChanged += (_, _) => _pfName = name.Text ?? "";
            price.TextChanged += (_, _) => _pfPrice = price.Text ?? "";
            sp.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { name, price, PodBtn("pod-pf-create", "Als Produkt anlegen", () => PodCreateProduct(d, name.Text ?? "", PodParsePrice(price.Text))) } });
            sp.Children.Add(P("Das Anlegen bestellt nichts und kostet nichts. Kosten entstehen erst bei einer von dir bestätigten Bestellung.", Muted, 11));
        }
        return sp;
    }
}
