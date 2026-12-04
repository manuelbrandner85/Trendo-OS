using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Trendo.App;
using Trendo.Core;
using Xunit;
using static Trendo.App.Tests.StartMenu_Ui;
using Path = System.IO.Path;

namespace Trendo.App.Tests;

/// <summary>T-0813 Korrekturrunde 3 (M1): Im Editor ändert Claude nur das Format (Zeilenende, Kodierung, BOM) und drückt „Speichern“ –
/// auch das schreibt die Datei anders, die Karte muss kommen. Ändert die Person das Format selbst, bleibt Speichern ohne Rückfrage.
/// Echter Claude-Weg (Brücke, echte Karte), echte Dateien im Testordner.</summary>
[Collection("Claude")]
public class T0813Korrektur3_Ui
{
    static readonly byte[] Crlf = "Zeile1\r\nZeile2\r\n"u8.ToArray();

    static async Task<(MainWindow W, TrendoMcp M, string User, string Datei)> Oeffne(byte[] inhalt)
    {
        var (w, _, root) = Ui.Open(); w.Width = 1600; w.Height = 1000;
        var user = Path.Combine(root, "nutzer"); Directory.CreateDirectory(user);
        var datei = Path.Combine(user, "notiz.txt"); File.WriteAllBytes(datei, inhalt);
        w.EditorOpen(datei); w.Show("editor"); Settle();
        var m = await PlatteE2E.Bridge(w, "editor", Path.Combine(root, "bruecke"));
        return (w, m, user, datei);
    }

    static async Task Waehle(MainWindow w, TrendoMcp m, string ziel, string eintrag)
    {
        var r = await PlatteE2E.Rufe(w, m, "auswaehlen", new System.Text.Json.Nodes.JsonObject { ["ziel"] = ziel, ["eintrag"] = eintrag }, false);
        Assert.False(r.Failed, ziel + ": " + r.Text);
        Assert.Empty(r.Karten);
    }

    [AvaloniaTheory(DisplayName = "T-0813 K3 M1 Editor: Claude ändert nur das Format (Zeilenende, Kodierung) und drückt „Speichern“ – Karte nennt die Datei, „Nein“ lässt sie byte-gleich, „Ja“ schreibt das neue Format")]
    [InlineData("ed-eol", "CR")]
    [InlineData("ed-enc", "UTF-16 LE")]
    public async Task Claude_format_change_asks(string feld, string eintrag)
    {
        var (w, m, user, datei) = await Oeffne(Crlf);
        try
        {
            await Waehle(w, m, feld, eintrag);
            var nein = await PlatteE2E.Nein(w, m, "ed-save", "notiz.txt", user);
            Assert.Contains("Claude geändert", nein.Karte);
            Assert.Equal(Crlf, File.ReadAllBytes(datei));
            await PlatteE2E.Ja(w, m, "ed-save", "notiz.txt");
            var neu = File.ReadAllBytes(datei);
            Assert.NotEqual(Crlf, neu);
            if (feld == "ed-eol") Assert.Equal("Zeile1\rZeile2\r"u8.ToArray(), neu);
            else Assert.Equal(new byte[] { 0xFF, 0xFE }, neu[..2]); // UTF-16 LE mit BOM
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K3 M1 Editor: Claude schaltet nur die BOM ein und drückt „Speichern“ – Karte, „Nein“ lässt die Datei byte-gleich")]
    public async Task Claude_bom_change_asks()
    {
        var (w, m, user, datei) = await Oeffne(Crlf);
        try
        {
            Assert.False(w.Find<CheckBox>("ed-bom").IsChecked);
            var k = await PlatteE2E.Klick(w, m, "ed-bom", ja: false);
            Assert.False(k.Failed, k.Text); Assert.Empty(k.Karten);
            Assert.True(w.Find<CheckBox>("ed-bom").IsChecked);
            var nein = await PlatteE2E.Nein(w, m, "ed-save", "notiz.txt", user);
            Assert.Contains("Claude geändert", nein.Karte);
            Assert.Equal(Crlf, File.ReadAllBytes(datei));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K3 M1 Editor: Die Person ändert das Format selbst (Zeilenende LF) – Claudes „Speichern“ fragt nicht und schreibt LF")]
    public async Task Person_format_change_no_card()
    {
        var (w, m, _, datei) = await Oeffne(Crlf);
        try
        {
            w.Find<ComboBox>("ed-eol").SelectedItem = "LF"; Settle(); // wie mit der Hand
            var r = await PlatteE2E.Klick(w, m, "ed-save", ja: false);
            Assert.False(r.Failed, r.Text); Assert.Empty(r.Karten);
            Assert.Equal("Zeile1\nZeile2\n"u8.ToArray(), File.ReadAllBytes(datei));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }

    [AvaloniaFact(DisplayName = "T-0813 K3 M1 Editor: Claude stellt Text mit Kyrillisch und Emoji auf ANSI und speichert – Karte; nach „Ja“ bricht Speichern mit Meldung ab, die Datei bleibt byte-gleich (kein stiller Rückfall, kein Datenverlust)")]
    public async Task Claude_ansi_with_unsupported_chars()
    {
        var inhalt = "Привет 😀\r\nZeile2\r\n"u8.ToArray();
        var (w, m, user, datei) = await Oeffne(inhalt);
        try
        {
            await Waehle(w, m, "ed-enc", "ANSI (Windows-1252)");
            Assert.Equal("ANSI (Windows-1252)", w.Find<ComboBox>("ed-enc").SelectedItem);
            await PlatteE2E.Nein(w, m, "ed-save", "notiz.txt", user);
            Assert.Equal(inhalt, File.ReadAllBytes(datei));
            var ja = await PlatteE2E.Klick(w, m, "ed-save", ja: true);
            Assert.Contains(ja.Karten, k => k.Contains("notiz.txt", StringComparison.Ordinal));
            Assert.Equal(inhalt, File.ReadAllBytes(datei)); // Speichern lehnt ab: „Zeichen, die es in ANSI nicht gibt“
            Assert.Contains("ANSI", ja.Text + " " + string.Join(" ", w.GetLogicalDescendants().OfType<TextBlock>().Select(t => t.Text)));
        }
        finally { PlatteE2E.End(); w.Close(); }
    }
}
