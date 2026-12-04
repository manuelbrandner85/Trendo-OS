using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813: Gemeinsame Prüfhilfe für die Zustimmung Ende-zu-Ende. Ein Bereich wird so geprüft wie im echten Lauf:
/// Claude-Bereich (Dock) offen, Claude ruft über die echte MCP-Brücke ein Werkzeug auf, die Zustimmungskarte erscheint im Claude-Bereich
/// (keine nachgebildete Zustimmung über <c>ClaudeConsentOverride</c>), die Person drückt „Nein“ bzw. „Ja, machen“ auf der Karte.
/// Danach wird die Platte verglichen: <see cref="Snap"/> hält Pfade und SHA-256 aller Dateien fest („Nein“ → byte-gleich).
/// Ersetzt bleibt nur Claude selbst (die Brücke wird im Test direkt aufgerufen, kein Abo-Lauf).</summary>
internal static class PlatteE2E
{
    /// <summary>Claude-Bereich auf der Seite öffnen und die Brücke so anlegen, dass Rückfragen als echte Karte erscheinen.</summary>
    public static async Task<TrendoMcp> Bridge(MainWindow w, string page, string folder)
    {
        MainWindow.ClaudeStatusOverride = () => Task.FromResult(new ClaudeCode.Status(true, true, "claude.ai", "max", @"C:\x\claude.exe"));
        var check = w.ClaudeCheck(true); while (!check.IsCompleted) { Settle(); await Task.Delay(10); } await check;
        w.Show(page); Settle();
        if (w.Windows.Active?.Id is not { } id0 || !w.ClaudeDockOpen(id0)) w.ClaudeDockToggle(w.ClaudeStudioOf(page));
        w.Show(page); Settle();
        if (w.Windows.Active?.Id is { } wid && w.ClaudeDockIsMax(wid)) w.Find<Button>("claude-dock-max").Press();
        w.Show(page); Settle();
        Directory.CreateDirectory(folder);
        return w.ClaudeBridgeForTest(folder, page, withDock: true);
    }

    public static void End() => MainWindow.ClaudeStatusOverride = null;

    /// <summary>Antwort eines Brücken-Aufrufs und alle Karten, die dabei erschienen (Text).</summary>
    public sealed record Antwort(bool Failed, string Text, List<string> Karten)
    {
        /// <summary>Die Karte zur Plattenwirkung (nicht die einmalige Seiten-Freigabe für private Seiten).</summary>
        public string Karte => Karten.LastOrDefault(k => !k.Contains("mit privaten Inhalten", StringComparison.Ordinal)) ?? "";
    }

    /// <summary>Werkzeug über die echte Brücke aufrufen. Jede Karte beantwortet die Person: die Seiten-Freigabe („mit privaten Inhalten öffnen“) immer mit Ja,
    /// alle anderen mit <paramref name="ja"/>. Nach dem Ende darf keine Karte mehr stehen.</summary>
    public static async Task<Antwort> Rufe(MainWindow w, TrendoMcp m, string tool, JsonObject args, bool ja)
    {
        var t = m.HandleAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 1, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args } });
        var seen = new HashSet<TextBlock>(); var cards = new List<string>();
        for (var i = 0; i < 3000 && !t.IsCompleted; i++)
        {
            Settle(); await Task.Delay(2);
            var card = w.GetLogicalDescendants().OfType<TextBlock>().FirstOrDefault(x => x.Name == "claude-consent-text" && !seen.Contains(x));
            if (card is null) continue;
            seen.Add(card); cards.Add(card.Text ?? "");
            var box = card.GetLogicalAncestors().OfType<Control>().First(c => c.Name == "claude-consent");
            var yes = (card.Text ?? "").Contains("mit privaten Inhalten", StringComparison.Ordinal) || ja;
            // Beleg (nur auf Wunsch): Bild der stehenden Karte, benannt nach dem Element
            if (!yes && Environment.GetEnvironmentVariable("TRENDO_T0813_SHOT") is { Length: > 0 } dir && args["ziel"] is { } ziel)
            { Directory.CreateDirectory(dir); w.CaptureRenderedFrame()?.Save(Path.Combine(dir, "karte-" + (string)ziel! + ".png")); }
            box.GetLogicalDescendants().OfType<Button>().First(b => b.Name == (yes ? "claude-consent-yes" : "claude-consent-no")).Press();
        }
        Assert.True(t.IsCompleted, $"{tool}: Schritt endete nicht");
        Settle();
        var r = (await t)!["result"]!.AsObject();
        Assert.DoesNotContain(w.GetLogicalDescendants().OfType<Control>(), c => c.Name == "claude-consent"); // Karte weg
        return new((bool)r["isError"]!, (string)r["content"]![0]!["text"]!, cards);
    }

    public static Task<Antwort> Klick(MainWindow w, TrendoMcp m, string ziel, bool ja) => Rufe(w, m, "klicken", new JsonObject { ["ziel"] = ziel }, ja);
    public static Task<Antwort> Feld(MainWindow w, TrendoMcp m, string ziel, string wert) => Rufe(w, m, "feld_setzen", new JsonObject { ["ziel"] = ziel, ["wert"] = wert }, false);

    /// <summary>„Nein“: Claude drückt, die Person lehnt auf der Karte ab – Werkzeug meldet „Nicht bestätigt“, die Karte nennt die Wirkung, auf der Platte bleibt alles byte-gleich.</summary>
    public static async Task<Antwort> Nein(MainWindow w, TrendoMcp m, string ziel, string wirkung, params string[] wurzeln)
    {
        var vorher = Snap(wurzeln);
        var a = await Klick(w, m, ziel, ja: false);
        Assert.True(a.Failed, $"{ziel}: lief ohne Zustimmung – {a.Text}");
        Assert.Contains("Nicht bestätigt", a.Text);
        Assert.True(a.Karte.Length > 0, $"{ziel}: keine Zustimmungskarte erschienen");
        Assert.True(a.Karte.Contains(wirkung, StringComparison.Ordinal), $"{ziel}: Karte nennt „{wirkung}“ nicht: {a.Karte}");
        Assert.StartsWith("⚠ Claude möchte", a.Karte);
        Assert.Contains("Das ändert Dateien auf deinem PC.", a.Karte);
        Assert.Equal(vorher, Snap(wurzeln));
        return a;
    }

    /// <summary>„Ja, machen“: dieselbe Karte, die Person stimmt zu – das Werkzeug meldet Erfolg.</summary>
    public static async Task<Antwort> Ja(MainWindow w, TrendoMcp m, string ziel, string wirkung)
    {
        var a = await Klick(w, m, ziel, ja: true);
        Assert.False(a.Failed, $"{ziel}: {a.Text}");
        Assert.True(a.Karte.Contains(wirkung, StringComparison.Ordinal), $"{ziel}: Karte nennt „{wirkung}“ nicht: {a.Karte}");
        return a;
    }

    /// <summary>Stand der Platte: jede Datei mit relativem Pfad und SHA-256, jeder Ordner; fehlende Wurzel als „fehlt“.</summary>
    public static string Snap(params string[] wurzeln)
    {
        var l = new List<string>();
        foreach (var r in wurzeln)
        {
            if (File.Exists(r)) { l.Add($"{r}|{Hash(r)}"); continue; }
            if (!Directory.Exists(r)) { l.Add(r + "|fehlt"); continue; }
            foreach (var d in Directory.EnumerateDirectories(r, "*", SearchOption.AllDirectories)) l.Add(Path.GetRelativePath(r, d) + "/");
            foreach (var f in Directory.EnumerateFiles(r, "*", SearchOption.AllDirectories)) l.Add(Path.GetRelativePath(r, f) + "|" + Hash(f));
        }
        l.Sort(StringComparer.Ordinal);
        return string.Join("\n", l);
    }

    static string Hash(string f) { using var s = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); return Convert.ToHexString(SHA256.HashData(s)); }
}
