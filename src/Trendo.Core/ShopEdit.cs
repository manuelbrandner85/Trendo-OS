using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Trendo.Core;

// T-0753 (STUDIO-ONLINE-BUSINESS-01): Artikel, Kunden und Bestellungen ändern und löschen, Artikelbilder, Varianten,
// Rückgängig für diese Stammdaten und CSV im Shopify-Spaltensatz (Artikel und Kunden ein/aus, Bestellungen aus).

/// <summary>Ergebnis eines CSV-Imports: neu angelegt, aktualisiert und Hinweise (z. B. doppelte Artikelnummern).</summary>
public sealed record ShopImport(int Added, int Updated, IReadOnlyList<string> Warnings, int Skipped = 0, int Unchanged = 0);

public sealed partial class Shop
{
    /// <summary>Trenner zwischen Artikel und Variante in Bestellzeilen: „Shirt – M“.</summary>
    public const string VariantSep = " – ";
    public static readonly string[] ImageTypes = [".png", ".jpg", ".jpeg", ".webp"];
    const long MaxImageBytes = 10 * 1024 * 1024;
    const int UndoDepth = 20;

    string IdeaDir => Path.GetDirectoryName(Products.FilePath)!;
    /// <summary>Ordner der Artikelbilder dieser Geschäftsidee.</summary>
    public string ImageDir => Path.Combine(IdeaDir, "bilder");

    public static string Label(Product p, ItemVariant v) => p.Name + VariantSep + v.Name;

    /// <summary>Artikel (und Variante, sonst −1) zu einer Bezeichnung aus einer Bestellzeile.</summary>
    public static (int Product, int Variant) FindItem(List<Product> prods, string label)
    {
        var i = prods.FindIndex(p => p.Name == label);
        if (i >= 0) return (i, -1);
        for (var k = 0; k < prods.Count; k++)
            if (prods[k].Variants is { } vs && label.StartsWith(prods[k].Name + VariantSep, StringComparison.Ordinal))
                for (var j = 0; j < vs.Count; j++) if (Label(prods[k], vs[j]) == label) return (k, j);
        return (-1, -1);
    }

    /// <summary>T-0753 M-C: vergibt fehlende feste Kennungen (Altdaten). Liefert, ob sich etwas geändert hat.</summary>
    internal static bool EnsureIds(List<Product> prods)
    {
        var changed = false;
        for (var i = 0; i < prods.Count; i++) if (prods[i].Id.Length == 0) { prods[i] = prods[i] with { Id = Guid.NewGuid().ToString("N")[..12] }; changed = true; }
        return changed;
    }

    /// <summary>T-0753 M-C: Artikel und Variante einer Zeile – mit fester Kennung über diese (Umbenennen egal, Neuanlage gleichen Namens zählt nicht),
    /// bei Altdaten über die Bezeichnung. (−1, −1), wenn es ihn nicht (mehr) in dieser Form gibt.</summary>
    internal static (int Product, int Variant) Resolve(List<Product> prods, string label, string itemId, string variant, DateTime? at = null)
    {
        int i, v;
        if (itemId.Length > 0)
        {
            i = prods.FindIndex(p => p.Id == itemId);
            if (i < 0) return (-1, -1);
            v = variant.Length == 0 ? -1 : prods[i].Variants?.FindIndex(x => x.Name == variant) ?? -1;
            if (variant.Length > 0 && v < 0) return (-1, -1);
        }
        else (i, v) = LegacyFind(prods, label, at);
        return i < 0 || (v < 0 && prods[i].Variants is { Count: > 0 }) ? (-1, -1) : (i, v);
    }

    /// <summary>T-0753 N-g: Altzeile ohne Kennung über die Bezeichnung – aber nicht, wenn der Name doppelt vergeben ist oder der Artikel erst nach dem Beleg angelegt wurde.</summary>
    static (int Product, int Variant) LegacyFind(List<Product> prods, string label, DateTime? at)
    {
        var (i, v) = FindItem(prods, label);
        if (i < 0) return (-1, -1);
        var same = v < 0 ? prods.Count(p => p.Name == label) : prods.Count(p => p.Variants?.Any(x => Label(p, x) == label) == true);
        if (same > 1) return (-1, -1);
        if (at is { } t && prods[i].Created is { } c && c > t) return (-1, -1);
        return (i, v);
    }

    /// <summary>Bezeichnungen der Zeilen, die beim letzten Storno ohne Bestandsänderung blieben (Artikel gelöscht).</summary>
    public List<string> LastNotRestocked { get; } = [];

    /// <summary>Bestand ändern (nicht unter 0); bei einer Variante wird die Summe des Artikels nachgeführt.</summary>
    internal static void AddStockAt(List<Product> prods, int i, int v, int delta)
    {
        if (i < 0) throw new InvalidOperationException("Diesen Artikel gibt es nicht mehr.");
        if (v < 0) { prods[i] = prods[i] with { Stock = Math.Max(0, prods[i].Stock + delta) }; return; }
        var vs = new List<ItemVariant>(prods[i].Variants!);
        vs[v] = vs[v] with { Stock = Math.Max(0, vs[v].Stock + delta) };
        prods[i] = prods[i] with { Variants = vs, Stock = vs.Sum(x => x.Stock) };
    }

    /// <summary>T-0753 M-C: Altzeilen ohne Kennung (Bons, nicht stornierte Bestellungen) bekommen vor Umbenennen, Löschen oder Import die Kennung
    /// des heute gleichnamigen Artikels – danach hängen sie fest an ihm. Text, Menge und Preis des Belegs bleiben unverändert.</summary>
    void StampLegacy(List<Product> prods)
    {
        if (EnsureIds(prods)) Products.Save(prods);
        (string, string) Tag(string label, DateTime at) { var (i, v) = LegacyFind(prods, label, at); return i < 0 ? ("", "") : (prods[i].Id, v >= 0 ? prods[i].Variants![v].Name : ""); }
        var sales = CashSales.All(); var sChanged = false;
        for (var k = 0; k < sales.Count; k++)
        {
            var at = sales[k].At;
            if (!sales[k].Cancelled && sales[k].Lines.Any(l => !l.IsDiscount && l.ItemId.Length == 0 && Tag(l.Product, at).Item1.Length > 0))
            { sales[k] = sales[k] with { Lines = sales[k].Lines.Select(l => l.IsDiscount || l.ItemId.Length > 0 || Tag(l.Product, at) is not { Item1.Length: > 0 } t ? l : l with { ItemId = t.Item1, Variant = t.Item2 }).ToList() }; sChanged = true; }
        }
        if (sChanged) CashSales.Save(sales);
        var orders = OrderList.All(); var oChanged = false;
        for (var k = 0; k < orders.Count; k++)
        {
            var at = orders[k].Date.ToDateTime(TimeOnly.MaxValue);
            if (orders[k].Status != "storniert" && orders[k].StockOut is not null && orders[k].Lines.Any(l => l.ItemId.Length == 0 && Tag(l.Product, at).Item1.Length > 0))
            { orders[k] = orders[k] with { Lines = orders[k].Lines.Select(l => l.ItemId.Length > 0 || Tag(l.Product, at) is not { Item1.Length: > 0 } t ? l : l with { ItemId = t.Item1, Variant = t.Item2 }).ToList() }; oChanged = true; }
        }
        if (oChanged) OrderList.Save(orders);
    }

    /// <summary>Ein verkaufbarer Eintrag: Artikel ohne Varianten oder eine Variante (Bezeichnung „Artikel – Variante“).</summary>
    public sealed record SaleItem(string Label, Product Product, ItemVariant? Variant)
    {
        public double Price => Variant?.Price ?? Product.Price;
        public int Stock => Variant?.Stock ?? Product.Stock;
        public string Sku => Variant?.Sku ?? Product.Sku;
    }

    /// <summary>Für Kasse und Bestellungen: jede Variante einzeln, Artikel ohne Varianten mit Namen.</summary>
    public List<SaleItem> SaleItems() => Products.All().SelectMany(p => p.Variants is { Count: > 0 } vs ? vs.Select(v => new SaleItem(Label(p, v), p, v)) : [new SaleItem(p.Name, p, null)]).ToList();

    /// <summary>Scanner/Eingabe: genaue Artikelnummer (auch einer Variante), sonst genaue Bezeichnung (Groß/klein egal).</summary>
    public SaleItem? FindSaleItem(string input)
    {
        var q = input.Trim(); if (q.Length == 0) return null;
        var items = SaleItems();
        return items.FirstOrDefault(x => x.Sku.Length > 0 && string.Equals(x.Sku, q, StringComparison.OrdinalIgnoreCase))
            ?? items.FirstOrDefault(x => string.Equals(x.Label, q, StringComparison.CurrentCultureIgnoreCase));
    }

    /// <summary>Was sich bestellen lässt: Artikel ohne Varianten mit Namen, sonst jede Variante einzeln.</summary>
    public List<string> OrderableItems() => Products.All().SelectMany(p => p.Variants is { Count: > 0 } vs ? vs.Select(v => Label(p, v)) : [p.Name]).ToList();

    /// <summary>Pfad des lokalen Artikelbilds oder null (kein Bild, Adresse im Netz oder Datei fehlt).</summary>
    public string? ImagePath(Product p)
    {
        if (p.Image.Length == 0 || p.Image.Contains("://", StringComparison.Ordinal)) return null;
        var f = Path.Combine(ImageDir, Path.GetFileName(p.Image));
        return File.Exists(f) ? f : null;
    }

    /// <summary>Kopiert ein Bild in den Bilderordner der Idee und liefert den Dateinamen, der im Artikel steht.
    /// So bleibt das Bild erhalten, auch wenn die Ursprungsdatei verschoben wird.</summary>
    public string ImportImage(string source)
    {
        if (!File.Exists(source)) throw new ArgumentException("Die Bilddatei gibt es nicht.");
        var ext = Path.GetExtension(source).ToLowerInvariant();
        if (!ImageTypes.Contains(ext)) throw new ArgumentException("Bitte ein Bild als PNG, JPEG oder WebP wählen.");
        if (new FileInfo(source).Length > MaxImageBytes) throw new ArgumentException("Das Bild ist größer als 10 MB.");
        var bytes = File.ReadAllBytes(source);
        if (bytes.Length == 0) throw new ArgumentException("Die Bilddatei ist leer.");
        var name = Convert.ToHexString(SHA256.HashData(bytes))[..12].ToLowerInvariant() + "-" + DevStudio.SafeName(Path.GetFileNameWithoutExtension(source)) + ext;
        var target = Path.Combine(ImageDir, name);
        if (!File.Exists(target)) AtomicFile.WriteAllBytes(target, bytes);
        return name;
    }

    // ---------- Rückgängig (T-0753 M-D): je Schritt nur die Dateien, die sich wirklich geändert haben, und je Datei ein Fingerabdruck „danach“ ----------
    // Ablage: rueckgaengig/index.json (klein: Bezeichnung, Fingerabdrücke) und je Schritt eine Datei mit dem Stand vorher der geänderten Dateien.
    // Wurde seitdem an einer der Dateien etwas geändert (verkauft, geliefert, bezahlt), wird Rückgängig abgelehnt.
    sealed record UndoEntry(string Step, string What, Dictionary<string, string> After);
    string UndoDir => Path.Combine(IdeaDir, "rueckgaengig");
    string UndoIndex => Path.Combine(UndoDir, "index.json");
    // T-0753 M-G: auch die Lagerbewegungen – ein Storno, das nur Bons/Bestellungen und Bewegungen ändert, sperrt Rückgängig
    string[] Files => [Products.FilePath, Customers.FilePath, OrderList.FilePath, CashSales.FilePath, Moves.FilePath];
    static string? ReadOrNull(string f) => File.Exists(f) ? File.ReadAllText(f) : null;
    /// <summary>T-0753 H-1: Fingerabdruck ist der Inhalt (SHA-256) – unabhängig von der Schreibzeit (auch FAT/exFAT), damit mehrere Rückgängig-Schritte hintereinander gehen.</summary>
    static string Print(byte[]? bytes) => bytes is null ? "-" : Convert.ToHexString(SHA256.HashData(bytes));
    static byte[]? ReadBytes(string f) => File.Exists(f) ? File.ReadAllBytes(f) : null;
    List<UndoEntry> LoadUndo() { try { return File.Exists(UndoIndex) ? JsonSerializer.Deserialize<List<UndoEntry>>(File.ReadAllText(UndoIndex)) ?? [] : []; } catch (JsonException) { return []; } }
    void SaveUndo(List<UndoEntry> l)
    {
        AtomicFile.WriteAllText(UndoIndex, JsonSerializer.Serialize(l));
        var keep = l.Select(e => e.Step).ToHashSet();
        foreach (var f in Directory.EnumerateFiles(UndoDir, "s-*.json")) if (!keep.Contains(Path.GetFileName(f))) File.Delete(f);
    }

    /// <summary>Führt eine Änderung der Stammdaten aus und merkt den Stand davor – nur der Dateien, die sie wirklich ändert.</summary>
    T Undoable<T>(string what, Func<T> change)
    {
        var before = Files.ToDictionary(f => f, ReadBytes);
        var r = change();
        var changed = new Dictionary<string, string?>(); var after = new Dictionary<string, string>();
        foreach (var f in Files)
        {
            var now = ReadBytes(f); var was = before[f]; var name = Path.GetFileName(f);
            after[name] = Print(now); // T-0753 M-G: Fingerabdruck „danach“ über alle Dateien (Inhalt, nicht Schreibzeit – H-1 bleibt)
            if (now is null && was is null || now is not null && was is not null && now.AsSpan().SequenceEqual(was)) continue; // unverändert: nicht sichern
            changed[name] = was is null ? null : Encoding.UTF8.GetString(was);
        }
        if (changed.Count == 0) return r;
        Directory.CreateDirectory(UndoDir);
        var old = Path.Combine(IdeaDir, "rueckgaengig.json"); if (File.Exists(old)) File.Delete(old); // Ablage der Vorversion, wird nicht mehr gelesen
        var step = $"s-{DateTime.UtcNow.Ticks}-{Guid.NewGuid().ToString("N")[..6]}.json";
        AtomicFile.WriteAllText(Path.Combine(UndoDir, step), JsonSerializer.Serialize(changed));
        var l = LoadUndo(); l.Add(new(step, what, after));
        if (l.Count > UndoDepth) l.RemoveRange(0, l.Count - UndoDepth);
        SaveUndo(l);
        return r;
    }

    /// <summary>Was „Rückgängig“ zurücknehmen würde, oder null.</summary>
    public string? UndoLabel => LoadUndo() is { Count: > 0 } l ? l[^1].What : null;

    /// <summary>Nimmt die letzte Änderung an Artikeln, Kunden oder Bestellungen zurück. Wurde seitdem verkauft, geliefert oder bezahlt,
    /// lehnt es ab – sonst passten Bestand, Bons und Buchungen nicht mehr zusammen.</summary>
    public string Undo()
    {
        var l = LoadUndo();
        if (l.Count == 0) throw new InvalidOperationException("Es gibt nichts rückgängig zu machen.");
        var e = l[^1];
        if (Files.Any(f => e.After.TryGetValue(Path.GetFileName(f), out var p) && p != Print(ReadBytes(f))))
        { SaveUndo([]); throw new InvalidOperationException("Seitdem wurde verkauft, geliefert oder bezahlt – „Rückgängig“ ist dafür nicht mehr möglich."); }
        var stepFile = Path.Combine(UndoDir, e.Step);
        var before = File.Exists(stepFile) ? JsonSerializer.Deserialize<Dictionary<string, string?>>(File.ReadAllText(stepFile)) ?? [] : throw new InvalidOperationException("Der gemerkte Stand fehlt – „Rückgängig“ ist nicht mehr möglich.");
        foreach (var f in Files)
            if (before.TryGetValue(Path.GetFileName(f), out var text))
            { if (text is not null) AtomicFile.WriteAllText(f, text); else if (File.Exists(f)) File.Delete(f); }
        l.RemoveAt(l.Count - 1);
        SaveUndo(l);
        return e.What;
    }

    // ---------- Artikel ----------
    static void CheckProduct(Product p, IEnumerable<Product> others, string? oldName = null)
    {
        if (string.IsNullOrWhiteSpace(p.Name)) throw new ArgumentException("Bitte einen Artikelnamen eintragen.");
        if (p.Name.Contains(VariantSep, StringComparison.Ordinal) && p.Name != oldName) throw new ArgumentException($"Der Name darf „{VariantSep.Trim()}“ nicht enthalten, das trennt die Variante.");
        if (p.Price < 0 || p.Variants?.Any(v => v.Price < 0) == true) throw new ArgumentException("Der Preis darf nicht negativ sein.");
        if (p.Stock < 0 || p.Variants?.Any(v => v.Stock < 0) == true) throw new ArgumentException("Der Bestand darf nicht negativ sein.");
        var list = others.ToList();
        if (list.Any(x => x.Name == p.Name)) throw new ArgumentException($"Den Artikel „{p.Name}“ gibt es schon.");
        if (p.Variants is { } vs)
        {
            if (vs.Any(v => string.IsNullOrWhiteSpace(v.Name))) throw new ArgumentException("Jede Variante braucht einen Namen.");
            if (vs.GroupBy(v => v.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } dup) throw new ArgumentException($"Die Variante „{dup.Key}“ steht doppelt da.");
        }
        var skus = list.SelectMany(Skus).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var own = Skus(p).ToList();
        if (own.GroupBy(s => s, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } d2) throw new ArgumentException($"Die Artikelnummer „{d2.Key}“ steht doppelt da.");
        if (own.FirstOrDefault(skus.Contains) is { } taken) throw new ArgumentException($"Die Artikelnummer „{taken}“ hat schon ein anderer Artikel.");
    }
    static IEnumerable<string> Skus(Product p) => new[] { p.Sku }.Concat(p.Variants?.Select(v => v.Sku) ?? []).Where(s => s.Length > 0);

    /// <summary>Hat ein Artikel Varianten, ist sein Bestand die Summe und sein Preis der der ersten Variante (für Kasse und Listen).</summary>
    static Product Normalize(Product p)
    {
        p = p with { Name = p.Name.Trim(), Sku = SalesStats.CheckSku(p.Sku), Description = p.Description.Trim(), Created = p.Id.Length > 0 ? p.Created : DateTime.Now, Id = p.Id.Length > 0 ? p.Id : Guid.NewGuid().ToString("N")[..12] };
        if (p.Variants is not { Count: > 0 } vs) return p with { Variants = null };
        vs = vs.Select(v => v with { Name = v.Name.Trim(), Sku = SalesStats.CheckSku(v.Sku) }).ToList();
        return p with { Variants = vs, Stock = vs.Sum(v => v.Stock), Price = vs[0].Price };
    }

    public Product AddProduct(Product p) => Undoable($"Artikel „{p.Name.Trim()}“ anlegen", () =>
    {
        p = Normalize(p); var all = Products.All(); CheckProduct(p, all);
        all.Add(p); Products.Save(all); return p;
    });

    /// <summary>T-0753 M2/M-A/M-B/M-C: Zeilen, die noch an diesem Artikel hängen – vorgemerkte Bestellungen, alle nicht stornierten Lieferungen
    /// (auch bezahlte) und gültige Bons, über die feste Kennung –, müssen nach der Änderung ihre Variante bzw. „ohne Variante“ behalten.
    /// Vorher <see cref="StampLegacy"/> aufrufen. Liefert die Meldung oder null.</summary>
    /// <summary>T-0753 M-D: alle Zeilen, die an Artikeln hängen, einmal geladen und nach Kennung gruppiert.</summary>
    ILookup<string, (string Product, string Variant, bool Open)> LiveLines() =>
        OrderList.All().Where(o => o.Status != "storniert" && o.StockOut is not null)
                .SelectMany(o => o.Lines.Select(l => (l.ItemId, Line: (l.Product, l.Variant, Open: o.StockOut == false))))
            .Concat(CashSales.All().Where(x => !x.Cancelled).SelectMany(x => x.Lines.Where(l => !l.IsDiscount).Select(l => (l.ItemId, Line: (l.Product, l.Variant, Open: false)))))
            .Where(x => x.ItemId.Length > 0).ToLookup(x => x.ItemId, x => x.Line);

    string? LockViolation(Product old, Product changed, ILookup<string, (string Product, string Variant, bool Open)>? live = null)
    {
        var names = changed.Variants is { Count: > 0 } nv ? nv.Select(v => v.Name).ToHashSet() : null;
        live ??= LiveLines();
        foreach (var (label, variant, open) in live[old.Id].Distinct())
        {
            if (variant.Length > 0 ? names?.Contains(variant) == true : names is null) continue;
            if (open) return $"„{label}“ ist noch für eine offene Bestellung vorgemerkt – erst liefern oder stornieren.";
            if (variant.Length == 0) return $"„{old.Name}“ wurde schon ohne Variante verkauft oder geliefert – Varianten lassen sich nicht nachträglich hinzufügen. Lege dafür einen neuen Artikel an."; // N-d
            return $"„{Label(old, new ItemVariant(variant, 0, 0))}“ steht in einer Lieferung oder auf einem Bon – diese Variante bitte nicht umbenennen oder entfernen (für Neues eine weitere Variante oder einen neuen Artikel anlegen).";
        }
        return null;
    }

    /// <summary>Ändert einen Artikel. Bei neuem Namen tragen Bestellungen den neuen Namen (ihr Preis bleibt der festgehaltene); Bons bleiben wie ausgegeben
    /// und finden den Artikel über die feste Kennung (M-C). Gesperrt ist, was <see cref="LockViolation"/> meldet. Alte Namen mit „ – “ bleiben änderbar (N2).</summary>
    public Product UpdateProduct(string name, Product changed) => Undoable($"Artikel „{name}“ ändern", () =>
    {
        var all = Products.All(); var i = all.FindIndex(p => p.Name == name);
        if (i < 0) throw new ArgumentException($"Den Artikel „{name}“ gibt es nicht.");
        StampLegacy(all);
        changed = Normalize(changed with { Id = all[i].Id, Created = all[i].Created });
        CheckProduct(changed, all.Where((_, k) => k != i), name);
        if (LockViolation(all[i], changed) is { } why) throw new InvalidOperationException(why);
        if (changed.Name != name)
        {
            string Map(string label) => label == name ? changed.Name : label.StartsWith(name + VariantSep, StringComparison.Ordinal) ? changed.Name + label[name.Length..] : label;
            var orders = OrderList.All();
            for (var k = 0; k < orders.Count; k++)
                if (orders[k].Status != "storniert" && orders[k].StockOut is not null && orders[k].Lines.Any(l => l.ItemId == changed.Id && Map(l.Product) != l.Product))
                    orders[k] = orders[k] with { Lines = orders[k].Lines.Select(l => l.ItemId == changed.Id ? l with { Product = Map(l.Product) } : l).ToList() };
            OrderList.Save(orders);
        }
        all[i] = changed; Products.Save(all); return changed;
    });

    /// <summary>Löscht einen Artikel. Alte Bons und Lieferungen hängen vorher fest an ihm (Kennung) – ein später gleichnamig angelegter Artikel
    /// bekommt deshalb beim Storno keinen Bestand; das Storno meldet dann „Bestand nicht zurückgebucht“ (M-C).</summary>
    public void RemoveProduct(string name) => Undoable($"Artikel „{name}“ löschen", () =>
    {
        var all = Products.All(); var i = all.FindIndex(p => p.Name == name);
        if (i < 0) throw new ArgumentException($"Den Artikel „{name}“ gibt es nicht.");
        if (Reserved(name) > 0) throw new InvalidOperationException($"„{name}“ ist noch für eine offene Bestellung vorgemerkt – erst liefern oder stornieren.");
        StampLegacy(all);
        all.RemoveAt(i); Products.Save(all); return true;
    });

    // ---------- Kunden ----------
    public BizContact AddCustomer(BizContact c) => Undoable($"Kunde „{c.Name.Trim()}“ anlegen", () =>
    {
        c = c with { Name = c.Name.Trim() }; var all = Customers.All();
        if (c.Name.Length == 0) throw new ArgumentException("Bitte den Namen eintragen.");
        if (all.Any(x => x.Name == c.Name)) throw new ArgumentException("Diesen Kunden gibt es schon.");
        all.Add(c); Customers.Save(all); return c;
    });

    /// <summary>Ändert einen Kunden; ein neuer Name wird in seine Bestellungen übernommen (geschriebene Rechnungen bleiben unverändert).</summary>
    public BizContact UpdateCustomer(string name, BizContact changed) => Undoable($"Kunde „{name}“ ändern", () =>
    {
        changed = changed with { Name = changed.Name.Trim() };
        var all = Customers.All(); var i = all.FindIndex(c => c.Name == name);
        if (i < 0) throw new ArgumentException($"Den Kunden „{name}“ gibt es nicht.");
        if (changed.Name.Length == 0) throw new ArgumentException("Bitte den Namen eintragen.");
        if (changed.Name != name && all.Any(c => c.Name == changed.Name)) throw new ArgumentException($"Den Kunden „{changed.Name}“ gibt es schon.");
        if (changed.Name != name)
        {
            var orders = OrderList.All();
            if (orders.Any(o => o.Customer == name)) OrderList.Save(orders.Select(o => o.Customer == name ? o with { Customer = changed.Name } : o).ToList());
        }
        all[i] = changed; Customers.Save(all); return changed;
    });

    public void RemoveCustomer(string name) => Undoable($"Kunde „{name}“ löschen", () =>
    {
        var all = Customers.All(); var i = all.FindIndex(c => c.Name == name);
        if (i < 0) throw new ArgumentException($"Den Kunden „{name}“ gibt es nicht.");
        if (OrderList.All().Any(o => o.Customer == name)) throw new InvalidOperationException($"„{name}“ hat Bestellungen – Kunden mit Bestellungen bleiben für die Buchhaltung erhalten.");
        all.RemoveAt(i); Customers.Save(all); return true;
    });

    // ---------- Bestellungen ----------
    public ShopOrder PlaceOrder(string customer, DateOnly date, params (string Product, decimal Qty)[] lines) => Undoable($"Bestellung für „{customer}“ eintragen", () => AddOrder(customer, date, lines));

    /// <summary>Ändert eine Bestellung, solange sie offen ist (nicht geliefert, ohne Rechnung, ohne Zahlung). Preise werden neu festgehalten.</summary>
    public ShopOrder UpdateOrder(string orderId, string customer, params (string Product, decimal Qty)[] lines) => Undoable("Bestellung ändern", () =>
    {
        var orders = OrderList.All(); var i = orders.FindIndex(o => o.Id == orderId);
        if (i < 0) throw new InvalidOperationException("Diese Bestellung gibt es nicht.");
        var o = orders[i];
        if (o.Status != "offen" || o.StockOut != false || o.InvoiceNumber.Length > 0 || o.Payments is not { Count: 0 })
            throw new InvalidOperationException("Nur offene Bestellungen ohne Lieferung, Rechnung und Zahlung lassen sich ändern.");
        if (Customers.All().All(c => c.Name != customer)) throw new ArgumentException("Bitte einen Kunden wählen.");
        if (lines.Length == 0 || lines.Any(l => l.Qty <= 0)) throw new ArgumentException("Bitte mindestens einen Artikel mit Menge eintragen.");
        var prods = Products.All(); var res = new List<OrderLine>();
        foreach (var (name, qty) in lines)
        {
            var (pi, v) = FindItem(prods, name); if (pi < 0) throw new ArgumentException($"Den Artikel „{name}“ gibt es nicht.");
            if (EnsureIds(prods)) Products.Save(prods);
            res.Add(new(name, qty, (decimal)(v >= 0 ? prods[pi].Variants![v].Price : prods[pi].Price), prods[pi].Id, v >= 0 ? prods[pi].Variants![v].Name : ""));
        }
        orders[i] = o with { Customer = customer, Lines = res }; OrderList.Save(orders); return orders[i];
    });

    // ---------- CSV im Shopify-Format ----------
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>Spalten des Shopify-Produkt-CSV (Namen laut Shopify-Hilfe „Using CSV files to import and export products“, Stand November 2026).</summary>
    public static readonly string[] ProductColumns = ["Title", "URL handle", "Description", "Vendor", "Type", "Tags", "Published on online store", "Status", "SKU",
        "Option1 name", "Option1 value", "Price", "Cost per item", "Charge tax", "Inventory tracker", "Inventory quantity", "Continue selling when out of stock",
        "Requires shipping", "Fulfillment service", "Product image URL", "Image position"];
    /// <summary>Spalten des Shopify-Kunden-CSV (Vorlage laut Shopify-Hilfe „Importing and exporting customers“).</summary>
    public static readonly string[] CustomerColumns = ["First Name", "Last Name", "Email", "Accepts Email Marketing", "Default Address Company", "Default Address Address1",
        "Default Address Address2", "Default Address City", "Default Address Province Code", "Default Address Country Code", "Default Address Zip", "Default Address Phone",
        "Phone", "Accepts SMS Marketing", "Accepts WhatsApp Marketing", "Total Spent", "Total Orders", "Note", "Tax Exempt", "Tags"];
    /// <summary>Spalten wie im Shopify-Bestellexport (Auswahl), eine Zeile je Bestellposition.</summary>
    public static readonly string[] OrderColumns = ["Name", "Email", "Financial Status", "Fulfillment Status", "Currency", "Subtotal", "Total", "Created at",
        "Lineitem quantity", "Lineitem name", "Lineitem price", "Lineitem sku", "Billing Name", "Id"];

    /// <summary>T-0753 M3: jede Zelle wird gegen Formel-Einschleusung entschärft (OWASP, <see cref="Kreativ.ClassifierBatch.Safe"/>; reine Zahlen bleiben).</summary>
    static string Cell(string raw) { var s = raw.StartsWith('\'') ? "'" + raw : Kreativ.ClassifierBatch.Safe(raw); return s.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
    static string Row(IEnumerable<string> cells) => string.Join(',', cells.Select(Cell)) + "\n";
    static string Num(double d) => Geld.Runden(d).ToString("0.00", Inv);

    /// <summary>„Kaffee Bohne süß“ → „kaffee-bohne-suess“ (Shopify-Handle).</summary>
    public static string Handle(string name)
    {
        var s = name.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
        s = Regex.Replace(s, "[^a-z0-9]+", "-").Trim('-');
        return s.Length == 0 ? "artikel" : s;
    }

    /// <summary>Artikel als Shopify-CSV (UTF-8, Komma, LF). Lokale Bilder werden in <c>bilder/</c> neben die Datei kopiert und relativ eingetragen –
    /// Shopify selbst nimmt nur öffentliche https-Adressen, diese Bilder musst du dort hochladen.</summary>
    public string ExportProductsCsv(string file)
    {
        var sb = new StringBuilder(Row(ProductColumns));
        var used = new HashSet<string>();
        var dir = Path.GetDirectoryName(Path.GetFullPath(file))!;
        foreach (var p in Products.All())
        {
            var h = Handle(p.Name); var n = 2; while (!used.Add(h)) h = Handle(p.Name) + "-" + n++;
            var img = p.Image.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? p.Image : "";
            if (img.Length == 0 && ImagePath(p) is { } local)
            {
                Directory.CreateDirectory(Path.Combine(dir, "bilder"));
                var target = Path.GetFullPath(Path.Combine(dir, "bilder", Path.GetFileName(local)));
                if (!string.Equals(target, Path.GetFullPath(local), StringComparison.OrdinalIgnoreCase)) File.Copy(local, target, true); // T-0753 N5: Ziel im Ideenordner
                img = "bilder/" + Path.GetFileName(local);
            }
            var body = WebUtility.HtmlEncode(p.Description).Replace("\r\n", "\n").Replace("\n", "<br>");
            var variants = p.Variants is { Count: > 0 } vs ? vs.Select(v => (Opt: "Variante", Val: v.Name, v.Sku, v.Price, v.Stock)).ToList() : [("Title", "Default Title", p.Sku, p.Price, p.Stock)];
            for (var k = 0; k < variants.Count; k++)
            {
                var (opt, val, sku, price, stock) = variants[k];
                var first = k == 0;
                sb.Append(Row([first ? p.Name : "", h, first ? body : "", first ? p.Supplier : "", "", "", first ? "true" : "", first ? "active" : "", sku,
                    first ? opt : "", val, Num(price), first && p.Cost > 0 ? Num(p.Cost) : "", "true", "shopify", stock.ToString(Inv), "false", "true", "manual",
                    first ? img : "", first && img.Length > 0 ? "1" : ""]));
            }
        }
        AtomicFile.WriteAllText(file, sb.ToString());
        return file;
    }

    /// <summary>Liest CSV nach RFC 4180 (Komma oder – bei deutschen Tabellen – Semikolon, Felder in Anführungszeichen mit Zeilenumbruch).</summary>
    public static List<string[]> ParseCsv(string text, char? trenner = null)
    {
        if (text.Length > 0 && text[0] == '﻿') text = text[1..];
        var firstLine = text.Split('\n', 2)[0];
        var sep = trenner ?? (firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ';' : ',');
        var rows = new List<string[]>(); var row = new List<string>(); var cell = new StringBuilder(); var q = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (q)
            {
                if (c == '"') { if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; } else q = false; }
                else cell.Append(c);
            }
            else if (c == '"') q = true;
            else if (c == sep) { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;
                row.Add(cell.ToString()); cell.Clear();
                if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]);
                row.Clear();
            }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); if (row.Count > 1 || row[0].Length > 0) rows.Add([.. row]); }
        return rows;
    }

    /// <summary>Spaltenzugriff mit den neuen und den älteren Shopify-Namen (z. B. „Price“ und „Variant Price“).</summary>
    sealed class Cols(string[] header)
    {
        readonly Dictionary<string, int> _i = header.Select((h, i) => (h.Trim(), i)).GroupBy(x => x.Item1, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().i, StringComparer.OrdinalIgnoreCase);
        public bool Has(params string[] names) => names.Any(_i.ContainsKey);
        public string Get(string[] row, params string[] names)
        {
            foreach (var n in names) if (_i.TryGetValue(n, out var i) && i < row.Length) return Unsafe(row[i].Trim());
            return "";
        }
    }

    /// <summary>T-0753 N4: relativer Pfad, der unterhalb von <paramref name="dir"/> bleibt – sonst null (keine absoluten Pfade, kein „../“).</summary>
    static string? Inside(string dir, string rel)
    {
        if (Path.IsPathRooted(rel) || rel.Contains(':')) return null;
        var root = Path.GetFullPath(dir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    /// <summary>Hochkomma der Entschärfung beim Einlesen wieder abnehmen („'=1+1“ → „=1+1“ als Text).</summary>
    static string Unsafe(string s) => s.Length > 1 && s[0] == '\'' && s[1] is '=' or '+' or '-' or '@' or '\t' or '\r' or '\'' ? s[1..] : s; // N-a: auch verdoppeltes Hochkomma

    /// <summary>T-0753 N-b: 12,50 · 12.50 · 1.000,00 (deutsch) · 1,000.00 (englisch) · 1 000. „1.000“ und „1,000“ ohne Dezimalteil sind nicht eindeutig.</summary>
    public static double ParseNum(string s, string what, int line)
    {
        if (s.Length == 0) return 0;
        var t = Regex.Replace(s.Replace("€", ""), "[\\s\u00A0\u202F]", "");
        string Hint() => $"Zeile {line}: „{s}“ ist nicht eindeutig ({what}) – bitte ohne Tausenderpunkt, z. B. 1000 oder 12,50.";
        if (Regex.IsMatch(t, "^[+-]?\\d{1,3}[.,]\\d{3}$")) throw new ArgumentException(Hint());
        if (Regex.IsMatch(t, "^[+-]?\\d{1,3}(\\.\\d{3})+,\\d+$")) t = t.Replace(".", "").Replace(',', '.'); // 1.000,00
        else if (Regex.IsMatch(t, "^[+-]?\\d{1,3}(,\\d{3})+\\.\\d+$")) t = t.Replace(",", ""); // 1,000.00
        else if (Regex.IsMatch(t, "^[+-]?\\d+,\\d+$")) t = t.Replace(',', '.'); // 12,50
        else if (!Regex.IsMatch(t, "^[+-]?(\\d+(\\.\\d+)?|\\.\\d+)$")) throw new ArgumentException($"Zeile {line}: „{s}“ ist keine Zahl ({what}) – bitte z. B. 1000 oder 12,50.");
        return double.Parse(t, NumberStyles.Float, Inv);
    }

    static string PlainText(string html) => WebUtility.HtmlDecode(Regex.Replace(Regex.Replace(html, "<br\\s*/?>|</p>", "\n", RegexOptions.IgnoreCase), "<[^>]+>", "")).Trim();

    /// <summary>Artikel aus einem Shopify-CSV (neue oder ältere Spaltennamen). Gleicher Name → der Artikel wird aktualisiert, sonst neu angelegt.
    /// Doppelte Artikelnummern werden gemeldet und beim zweiten Vorkommen weggelassen. Alles wird in einem Schritt gespeichert und lässt sich rückgängig machen.</summary>
    public ShopImport ImportProductsCsv(string file)
    {
        var rows = ParseCsv(File.ReadAllText(file, Encoding.UTF8));
        if (rows.Count == 0) throw new ArgumentException("Die Datei ist leer.");
        var c = new Cols(rows[0]);
        if (!c.Has("Title")) throw new ArgumentException("Das ist keine Artikelliste im Shopify-Format: die Spalte „Title“ fehlt.");
        var dir = Path.GetDirectoryName(Path.GetFullPath(file))!;
        var groups = new List<(string Handle, List<(string[] Row, int Line)> Rows)>();
        for (var r = 1; r < rows.Count; r++)
        {
            var h = c.Get(rows[r], "URL handle", "Handle"); var title = c.Get(rows[r], "Title");
            if (h.Length == 0) h = title.Length > 0 ? "#" + r : "";
            if (h.Length == 0) continue;
            if (groups.Count > 0 && groups[^1].Handle == h) groups[^1].Rows.Add((rows[r], r + 1));
            else if (groups.FindIndex(g => g.Handle == h) is var gi and >= 0) groups[gi].Rows.Add((rows[r], r + 1));
            else groups.Add((h, [(rows[r], r + 1)]));
        }
        var warnings = new List<string>();
        var parsed = new List<CsvItem>();
        var hasDesc = c.Has("Description", "Body (HTML)"); var hasVendor = c.Has("Vendor"); var hasOptions = c.Has("Option1 value", "Option1 Value");
        var seenSku = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string? Sku(string s, int line) { if (s.Length == 0) return null; try { s = SalesStats.CheckSku(s); } catch (ArgumentException e) { warnings.Add($"Zeile {line}: {e.Message} – ohne Nummer übernommen."); return null; } if (seenSku.Add(s)) return s; warnings.Add($"Zeile {line}: Artikelnummer „{s}“ kommt doppelt vor – beim zweiten Mal weggelassen."); return null; }
        // T-0753 M-F: eine leere Zelle heißt „behalten“ (null), 0 gilt nur, wenn „0“ dasteht
        double? Num(string cell, string what, int line) => cell.Length == 0 ? null : ParseNum(cell, what, line);
        foreach (var (_, g) in groups)
        {
            var (head, line0) = g.FirstOrDefault(x => c.Get(x.Row, "Title").Length > 0);
            if (head is null) { warnings.Add($"Zeile {g[0].Line}: Variante ohne Artikelzeile mit „Title“ – übersprungen."); continue; }
            var name = c.Get(head, "Title").Replace(VariantSep, " - ");
            var vars = new List<CsvVariant>();
            var image = "";
            foreach (var (row, line) in g)
            {
                var img = c.Get(row, "Product image URL", "Image Src");
                if (image.Length == 0 && img.Length > 0)
                {
                    if (img.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) image = img;
                    else if (img.Contains("://", StringComparison.Ordinal)) warnings.Add($"Zeile {line}: Bild „{img}“ nicht gefunden – nur https-Adressen oder Dateien neben der CSV.");
                    else if (Inside(dir, img) is not { } local) warnings.Add($"Zeile {line}: Bild „{img}“ liegt außerhalb des CSV-Ordners – ohne Bild übernommen.");
                    else if (File.Exists(local)) image = ImportImage(local);
                    else warnings.Add($"Zeile {line}: Bild „{img}“ nicht gefunden – ohne Bild übernommen.");
                }
                var val = c.Get(row, "Option1 value", "Option1 Value");
                var price = Num(c.Get(row, "Price", "Variant Price"), "Preis", line);
                var qty = Num(c.Get(row, "Inventory quantity", "Variant Inventory Qty"), "Bestand", line);
                var sku = Sku(c.Get(row, "SKU", "Variant SKU"), line);
                if (row != head && val.Length == 0 && price is null && qty is null && sku is null) continue; // reine Bildzeile
                vars.Add(new(val.Length == 0 ? "Default Title" : val, price, qty is { } q ? (int)Math.Max(0, q) : null, sku));
            }
            var single = vars.Count == 1 && vars[0].Name == "Default Title";
            parsed.Add(new(name, hasVendor ? c.Get(head, "Vendor") : null, Num(c.Get(head, "Cost per item"), "Einkaufspreis", line0),
                hasDesc ? PlainText(c.Get(head, "Description", "Body (HTML)")) : null, image, single || !hasOptions ? null : vars, single || !hasOptions ? vars.FirstOrDefault() : null, line0));
        }
        var added = 0; var updated = 0; var skipped = 0; var unchanged = 0;
        Undoable($"{parsed.Count} Artikel aus CSV laden", () =>
        {
            var all = Products.All();
            StampLegacy(all); // T-0753 M-C
            var live = LiveLines(); // T-0753 M-D: einmal laden statt je Artikel
            var index = all.Select((x, k) => (x.Name, k)).GroupBy(x => x.Name).ToDictionary(g => g.Key, g => g.First().k);
            foreach (var item in parsed)
            {
                var i = index.TryGetValue(item.Name.Trim(), out var hit) ? hit : -1;
                var keep = i >= 0 ? all[i] : null;
                Product p;
                try { p = Normalize(keep is null ? Create(item) : Merge(keep, item, warnings)); }
                catch (ArgumentException e) { warnings.Add($"„{item.Name}“ nicht übernommen: {e.Message}"); skipped++; continue; }
                var others = all.Where((_, k) => k != i).ToList();
                var taken = others.SelectMany(Skus).ToHashSet(StringComparer.OrdinalIgnoreCase);
                if (Skus(p).FirstOrDefault(taken.Contains) is { } t) { warnings.Add($"„{p.Name}“: Artikelnummer „{t}“ hat schon „{others.First(o => Skus(o).Contains(t, StringComparer.OrdinalIgnoreCase)).Name}“ – ohne Nummer übernommen."); p = p with { Sku = taken.Contains(p.Sku) ? "" : p.Sku, Variants = p.Variants?.Select(v => taken.Contains(v.Sku) ? v with { Sku = "" } : v).ToList() }; }
                if (i >= 0 && LockViolation(all[i], p, live) is { } why) { warnings.Add($"„{p.Name}“ nicht aktualisiert: {why}"); skipped++; continue; } // T-0753 M-A
                try { CheckProduct(p, all.Where((_, k) => k != i), i >= 0 ? all[i].Name : null); } // T-0753 N-f: z. B. negativer Preis
                catch (ArgumentException e) { warnings.Add($"„{p.Name}“ nicht übernommen: {e.Message}"); skipped++; continue; }
                if (i >= 0 && JsonSerializer.Serialize(p) == JsonSerializer.Serialize(all[i])) { unchanged++; continue; } // nichts geändert
                if (i >= 0) { all[i] = p; updated++; } else { index[p.Name] = all.Count; all.Add(p); added++; }
            }
            Products.Save(all); return true;
        });
        return new(added, updated, warnings, skipped, unchanged);
    }

    /// <summary>Eine Zeile bzw. Variante aus der CSV; null heißt „Zelle leer oder Spalte fehlt – behalten“ (T-0753 M-E/M-F).</summary>
    sealed record CsvVariant(string Name, double? Price, int? Qty, string? Sku);
    sealed record CsvItem(string Name, string? Vendor, double? Cost, string? Description, string Image, List<CsvVariant>? Variants, CsvVariant? Single, int Line);

    /// <summary>Neuer Artikel aus der CSV: ohne Preis wird nichts angelegt (sonst stünde er still für 0 € in der Kasse).</summary>
    static Product Create(CsvItem it)
    {
        if (it.Variants is { Count: > 0 } vs)
        {
            if (vs.FirstOrDefault(v => v.Price is null) is { } np) throw new ArgumentException($"Zeile {it.Line}: Variante „{np.Name}“ ohne Preis.");
            var list = vs.Select(v => new ItemVariant(v.Name, v.Price!.Value, v.Qty ?? 0, v.Sku ?? "")).ToList();
            return new Product(it.Name, it.Vendor ?? "", it.Cost ?? 0, list[0].Price, list.Sum(v => v.Stock), 0, 0, "", it.Description ?? "", it.Image, list);
        }
        if (it.Single?.Price is not { } price) throw new ArgumentException($"Zeile {it.Line}: ohne Preis – ein neuer Artikel braucht einen Preis.");
        return new Product(it.Name, it.Vendor ?? "", it.Cost ?? 0, price, it.Single.Qty ?? 0, 0, 0, it.Single.Sku ?? "", it.Description ?? "", it.Image);
    }

    /// <summary>T-0753 M-E/M-F/N-h: Import über einen bestehenden Artikel – nur gefüllte Zellen ersetzen den Wert (die Beschreibung darf geleert werden).
    /// Varianten werden nach Namen ohne Groß-/Kleinschreibung zusammengeführt, ihr bisheriger Name bleibt; Varianten, die die CSV nicht mehr nennt,
    /// fallen weg und werden gemeldet. Ohne Variantenzeilen bleiben vorhandene Varianten; ein Preis gilt dann für alle, ihr Bestand bleibt.</summary>
    static Product Merge(Product keep, CsvItem it, List<string> warnings)
    {
        var r = keep with
        {
            Supplier = it.Vendor ?? keep.Supplier, Cost = it.Cost ?? keep.Cost, Description = it.Description ?? keep.Description,
            Image = it.Image.Length > 0 ? it.Image : keep.Image,
        };
        if (it.Variants is { Count: > 0 } csv)
        {
            var vs = csv.Select(v => keep.Variants?.FirstOrDefault(o => string.Equals(o.Name, v.Name, StringComparison.CurrentCultureIgnoreCase)) is { } o
                ? new ItemVariant(o.Name, v.Price ?? o.Price, v.Qty ?? o.Stock, v.Sku ?? o.Sku)
                : new ItemVariant(v.Name, v.Price ?? throw new ArgumentException($"Zeile {it.Line}: neue Variante „{v.Name}“ ohne Preis."), v.Qty ?? 0, v.Sku ?? "")).ToList();
            foreach (var gone in keep.Variants?.Where(o => !vs.Any(v => v.Name == o.Name)) ?? [])
                warnings.Add($"„{keep.Name}“: Variante „{gone.Name}“ (Bestand {gone.Stock}) steht nicht mehr in der CSV und wurde entfernt.");
            return r with { Variants = vs, Stock = vs.Sum(v => v.Stock), Price = vs[0].Price, Sku = "" };
        }
        var one = it.Single ?? new CsvVariant("Default Title", null, null, null);
        if (keep.Variants is { Count: > 0 } kv)
        {
            if (one.Qty is not null) warnings.Add($"„{keep.Name}“: Bestand ohne Variante lässt sich keiner Variante zuordnen – Bestand der Varianten bleibt.");
            var vs = kv.Select(v => one.Price is { } np ? v with { Price = np } : v).ToList();
            return r with { Variants = vs, Price = vs[0].Price, Stock = vs.Sum(v => v.Stock) };
        }
        return r with { Price = one.Price ?? keep.Price, Stock = one.Qty ?? keep.Stock, Sku = one.Sku ?? keep.Sku };
    }

    /// <summary>Kunden als Shopify-Kunden-CSV. „Straße, PLZ Ort“ wird in Adresse, PLZ und Ort aufgeteilt, das Land ist DE.</summary>
    public string ExportCustomersCsv(string file)
    {
        var sb = new StringBuilder(Row(CustomerColumns));
        var orders = Orders();
        foreach (var k in Customers.All())
        {
            var sp = k.Name.LastIndexOf(' ');
            var (first, last) = sp > 0 ? (k.Name[..sp], k.Name[(sp + 1)..]) : (k.Name, "");
            var (street, zip, city) = SplitAddress(k.Address);
            var mine = orders.Where(o => o.Customer == k.Name && o.Status != "storniert").ToList();
            sb.Append(Row([first, last, k.Email, "no", k.Company, street, "", city, "", street.Length + city.Length > 0 ? "DE" : "", zip, "", "", "no", "no",
                mine.Sum(o => o.Paid).ToString("0.00", Inv), mine.Count.ToString(Inv), k.Notes, "no", k.Stage]));
        }
        AtomicFile.WriteAllText(file, sb.ToString());
        return file;
    }

    /// <summary>„Hauptstraße 1, 10115 Berlin“ → (Hauptstraße 1, 10115, Berlin).</summary>
    public static (string Street, string Zip, string City) SplitAddress(string a)
    {
        var parts = a.Split(',', 2, StringSplitOptions.TrimEntries);
        if (parts.Length < 2) return (a.Trim(), "", "");
        var m = Regex.Match(parts[1], "^(\\d{4,5})\\s+(.+)$");
        return m.Success ? (parts[0], m.Groups[1].Value, m.Groups[2].Value) : (parts[0], "", parts[1]);
    }

    /// <summary>Kunden aus einem Shopify-Kunden-CSV (auch ältere Spalten „Address1“, „City“, „Zip“, „Company“). Gleicher Name → aktualisiert.</summary>
    public ShopImport ImportCustomersCsv(string file)
    {
        var rows = ParseCsv(File.ReadAllText(file, Encoding.UTF8));
        if (rows.Count == 0) throw new ArgumentException("Die Datei ist leer.");
        var c = new Cols(rows[0]);
        if (!c.Has("First Name", "Last Name", "Email")) throw new ArgumentException("Das ist keine Kundenliste im Shopify-Format: „First Name“, „Last Name“ und „Email“ fehlen.");
        var warnings = new List<string>(); var list = new List<BizContact>();
        for (var r = 1; r < rows.Count; r++)
        {
            var row = rows[r];
            var name = $"{c.Get(row, "First Name")} {c.Get(row, "Last Name")}".Trim();
            var mail = c.Get(row, "Email");
            if (name.Length == 0) name = mail;
            if (name.Length == 0) { warnings.Add($"Zeile {r + 1}: ohne Namen und E-Mail – übersprungen."); continue; }
            var street = string.Join(" ", new[] { c.Get(row, "Default Address Address1", "Address1"), c.Get(row, "Default Address Address2", "Address2") }.Where(x => x.Length > 0));
            var zipCity = $"{c.Get(row, "Default Address Zip", "Zip")} {c.Get(row, "Default Address City", "City")}".Trim();
            var addr = string.Join(", ", new[] { street, zipCity }.Where(x => x.Length > 0));
            var stage = c.Get(row, "Tags") is var t && t is "Interessent" or "Angebot" or "Kunde" ? t : "Kunde";
            list.Add(new BizContact(name, c.Get(row, "Default Address Company", "Company"), mail, stage, null, 0, c.Get(row, "Note"), addr));
        }
        var added = 0; var updated = 0;
        Undoable($"{list.Count} Kunden aus CSV laden", () =>
        {
            var all = Customers.All();
            foreach (var k in list)
            {
                var i = all.FindIndex(x => x.Name == k.Name);
                if (i >= 0) { all[i] = k with { Next = all[i].Next, Value = all[i].Value }; updated++; } else { all.Add(k); added++; }
            }
            Customers.Save(all); return true;
        });
        return new(added, updated, warnings);
    }

    /// <summary>Bestellungen wie im Shopify-Bestellexport, eine Zeile je Position; Beträge brutto laut Rechnung, sonst netto.</summary>
    public string ExportOrdersCsv(string file)
    {
        var sb = new StringBuilder(Row(OrderColumns));
        var cust = Customers.All(); var prods = Products.All();
        foreach (var o in Orders().OrderBy(o => o.Date))
        {
            var mail = cust.FirstOrDefault(k => k.Name == o.Customer)?.Email ?? "";
            var fin = o.Status switch { "storniert" => "voided", "erstattet" => "refunded", "bezahlt" => "paid", "teilbezahlt" => "partially_paid", _ => "pending" };
            var ful = o.StockOut == true ? "fulfilled" : "unfulfilled";
            var total = o.InvoiceGross > 0 ? o.InvoiceGross : o.Net;
            for (var k = 0; k < o.Lines.Count; k++)
            {
                var l = o.Lines[k]; var (pi, v) = FindItem(prods, l.Product);
                var sku = pi < 0 ? "" : v >= 0 ? prods[pi].Variants![v].Sku : prods[pi].Sku;
                var first = k == 0;
                sb.Append(Row(["#" + o.Id, first ? mail : "", first ? fin : "", first ? ful : "", "EUR", first ? o.Net.ToString("0.00", Inv) : "", first ? total.ToString("0.00", Inv) : "",
                    o.Date.ToString("yyyy-MM-dd", Inv) + " 00:00:00 +0100", l.Qty.ToString("0.##", Inv), l.Product, l.PriceNet.ToString("0.00", Inv), sku, o.Customer, o.Id]));
            }
        }
        AtomicFile.WriteAllText(file, sb.ToString());
        return file;
    }
}

public sealed partial class Shop
{
    /// <summary>Artikel, die erst nach der Bestellung gedruckt werden (aus „Print on Demand“): kein Lagerbestand nötig.</summary>
    public static bool MadeToOrder(Product p) => p.Supplier.StartsWith("Print on Demand", StringComparison.Ordinal);

    static double Net(decimal gross, bool smallBusiness) => (double)(smallBusiness ? gross : Math.Round(gross / (1 + LegalRates.VatStandard / 100m), 2, MidpointRounding.AwayFromZero));

    /// <summary>T-0753: Ein Produkt aus dem POD-Shop (Printful/Printify) als Artikel übernehmen – mit Varianten, Bild-Adresse und Preis
    /// (der POD-Preis ist brutto inkl. Versand, der Artikel speichert netto). Gibt es den Artikel schon, wird er aktualisiert.</summary>
    public Product TakeOverPod(Pod.PodShopItem item, bool smallBusiness)
    {
        var net = Net(item.Price, smallBusiness);
        var old = Products.All().FirstOrDefault(x => x.Name == item.Name);
        // T-0753 M4: eigene Angaben (Beschreibung, Einkaufspreis, Artikelnummer, Nummern und Bestand der Varianten) bleiben beim Aktualisieren erhalten
        var vars = item.Variants.Count > 1 || item.Variants is [{ Name.Length: > 0 }]
            ? item.Variants.Select(v => old?.Variants?.FirstOrDefault(o => o.Name == v.Name) is { } ov ? ov with { Price = net } : new ItemVariant(v.Name, net, 0)).ToList() : null;
        var p = new Product(item.Name, "Print on Demand · " + (item.Provider == "printify" ? "Printify" : "Printful"), old?.Cost ?? 0, net, old?.Stock ?? 0, old?.LeadDays ?? 0, old?.DailySales ?? 0, old?.Sku ?? "",
            old?.Description is { Length: > 0 } desc ? desc : "Wird nach deiner Bestellung gedruckt und versandt.",
            item.Image.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? item.Image : old?.Image ?? "", vars);
        return old is null ? AddProduct(p) : UpdateProduct(p.Name, p);
    }

    /// <summary>T-0753: Einen eigenen Entwurf aus dem Studio „Print on Demand“ als Artikel übernehmen: die Druckdatei wird das Artikelbild.</summary>
    public Product TakeOverDesign(string title, decimal gross, string description, string? pngFile, bool smallBusiness)
    {
        var name = title.Trim().Replace(VariantSep, " - ");
        var img = pngFile is not null && File.Exists(pngFile) ? ImportImage(pngFile) : "";
        var old = Products.All().FirstOrDefault(x => x.Name == name);
        var p = new Product(name, "Print on Demand · eigener Entwurf", old?.Cost ?? 0, Net(gross, smallBusiness), 0, 0, 0, old?.Sku ?? "",
            description.Trim().Length > 0 ? description.Trim() : "Wird nach deiner Bestellung gedruckt und versandt.", img.Length > 0 ? img : old?.Image ?? "", old?.Variants);
        return old is null ? AddProduct(p) : UpdateProduct(name, p);
    }
}
