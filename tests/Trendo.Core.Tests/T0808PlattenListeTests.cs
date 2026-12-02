using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0808 Punkt 2: die zentrale Liste <see cref="ClaudeActions.PlattenKnoepfe"/> – unabhängig von der Beschriftung, ohne tote Einträge.</summary>
public class T0808PlattenListe
{
    [Fact(DisplayName = "T-0808 Punkt 3: Kennzeichnung bleibt bei der Beschriftung unabhängig – ein Knopf mit leerer oder Symbol-Beschriftung („🗑“) fragt trotzdem")]
    public void Kennzeichnung_unabhaengig_von_der_Beschriftung()
    {
        foreach (var name in new[] { "ve-exp-del-0", "ms-delete", "ms-menu-3-delete", "ov-delete", "photos-apply-yes", "nb-rename", "web-sprache-weg-en", "ca-claude-revert", "backup-one-yes", "fb-delete", "ca-tree-delete" })
            foreach (var label in new[] { "", "🗑", "OK", "Weiter" })
            {
                Assert.True(ClaudeActions.NeedsConsent(label, name, undoableDocument: true), $"{name} „{label}“ fragt nicht");
                Assert.True(ClaudeActions.Risky(label, name), $"{name} „{label}“ nicht als Wirkung markiert");
            }
        // keine Plattenwirkung: fragt nicht zusätzlich (Bedienung bleibt flüssig)
        Assert.False(ClaudeActions.NeedsConsent("Abspielen", "ve-exp-play-0", true));
        Assert.False(ClaudeActions.NeedsConsent("Umbenennen", "proj-rename-go", true)); // nur der Anzeigename, der Ordner bleibt
        Assert.False(ClaudeActions.NeedsConsent("Ebene löschen", "anim-delete", true)); // im Dokument, rückgängig machbar
        Assert.Null(ClaudeActions.DiskEffectText("ve-exp-play-0"));
        Assert.Equal("ein exportiertes Video in den Papierkorb legen", ClaudeActions.DiskEffectText("ve-exp-del-2"));
    }

    [Fact(DisplayName = "T-0808 Korrektur M1–M4, S1, S2, S4: nachgetragene Knöpfe fragen; Spiegel im Systemmenü („menu-…“) wie sein Knopf; reine Nachfrage-Knöpfe nicht doppelt")]
    public void Korrektur_nachgetragen()
    {
        foreach (var name in new[] { "fb-mi-paste", "fb-mi-trash", "fb-area-paste", "fb-item-trash", "ren-apply", "ren-undo", "photo-apply", "zip-conflict-replace", "suite-rename-ok",
            "fb-undo", "fb-redo", "fb-mi-undo", "fb-mi-redo", "fb-mi-history-2", "letter-discard-0", "office-discard-text-1", "wd-discard-0", "prog-discard-x", "backup-restore-yes-1", "q-restore-0",
            "photos-apply-yes", "photos-undo", "dlsort-apply", "trash-yes", "rs-end", "wiz-img-write", "menu-ve-exp-del-0", "menu-fb-delete", "menu-ca-tree-delete" })
            foreach (var label in new[] { "", "OK", "Übernehmen" })
                Assert.True(ClaudeActions.NeedsConsent(label, name, undoableDocument: true), $"{name} „{label}“ fragt nicht");
        Assert.Equal("ein exportiertes Video in den Papierkorb legen", ClaudeActions.DiskEffectText("menu-ve-exp-del-0"));
        // S2: der erste Klick fragt nur nach (Oberfläche), die Wirkung hat erst der zweite Knopf – keine doppelte Rückfrage an Claude
        Assert.False(ClaudeActions.DiskEffect("photos-apply")); Assert.False(ClaudeActions.DiskEffect("disk-trash"));
        Assert.True(ClaudeActions.DiskEffect("disk-trash-yes"));
        // *-discard-* trifft nur Verwerfen-Knöpfe, nichts Harmloses (kein „discard“ ohne Bindestrich-Nummer)
        Assert.False(ClaudeActions.DiskEffect("discard")); Assert.False(ClaudeActions.DiskEffect("menu-prog-save"));
    }

    [Fact(DisplayName = "T-0808 Punkt 2: jeder Eintrag der zentralen Liste gibt es im Quelltext (keine toten Einträge) und hat eine Wirkung in Alltagswörtern")]
    public void Liste_ohne_tote_Eintraege()
    {
        var app = string.Join("\n", T0808PlattenWaechter.AppSources().Values);
        foreach (var p in ClaudeActions.PlattenKnoepfe)
        {
            var fest = p.Muster.Split('*')[0].TrimEnd('-');
            // zusammengesetzte Namen („zip-conflict-“ + „replace“, „{präfix}-discard-{k}“): Anfang und letztes Stück getrennt
            var teil = p.Muster.Split('*').OrderByDescending(x => x.Length).First().Trim('-');
            var cut = teil.LastIndexOf('-');
            var da = fest.Length > 0 ? app.Contains('"' + fest, StringComparison.Ordinal) : app.Contains(teil, StringComparison.Ordinal);
            if (!da && cut > 0) da = app.Contains('"' + teil[..(cut + 1)] + '"', StringComparison.Ordinal) && app.Contains('"' + teil[(cut + 1)..] + '"', StringComparison.Ordinal);
            Assert.True(da, $"„{p.Muster}“ kommt in src/Trendo.App nicht vor");
            Assert.True(p.Wirkung.Length > 8 && char.IsLower(p.Wirkung[0]), $"„{p.Muster}“: Wirkung „{p.Wirkung}“ muss hinter „Claude möchte …“ passen (klein anfangen)");
        }
        Assert.Equal(ClaudeActions.PlattenKnoepfe.Count, ClaudeActions.PlattenKnoepfe.Select(p => p.Muster).Distinct().Count());
    }

    [Fact(DisplayName = "T-0808 Punkt 4 (Entscheidung): für jede Stelle der Liste fragt die gemeinsame Regel von Brücke und Plan-Weg – mit jeder Beschriftung, im Dokument und außerhalb")]
    public void Jede_Stelle_fragt()
    {
        foreach (var p in ClaudeActions.PlattenKnoepfe)
        {
            var name = p.Muster.Replace("*", "3", StringComparison.Ordinal);
            foreach (var label in new[] { "", "OK", "Ja", "🗑", "Weiter" })
                foreach (var doc in new[] { true, false })
                    Assert.True(ClaudeActions.NeedsConsent(label, name, doc), $"{name} „{label}“ (Dokument {doc}) fragt nicht");
            Assert.True(ClaudeActions.Risky("", name), name + " im Plan nicht als Wirkung markiert");
            Assert.Equal(p.Wirkung, ClaudeActions.DiskEffectText(name));
        }
        // Dateibaum (T-0806) bleibt
        Assert.Equal("eine Datei im Projekt löschen", ClaudeActions.DiskEffectText("ca-tree-delete"));
        Assert.True(ClaudeActions.DiskEffect("ce-tree-name-ok"));
        Assert.False(ClaudeActions.DiskEffect(null)); Assert.False(ClaudeActions.DiskEffect("")); Assert.False(ClaudeActions.DiskEffect("fb-delete-x y"));
    }

    [Fact(DisplayName = "T-0808 Runde 2 (S2): „trash-yes“ leert den Papierkorb von Windows (System), nicht den von Trendo – der Text sagt das")]
    public void Papierkorb_Text()
    {
        var t = ClaudeActions.DiskEffectText("trash-yes")!;
        Assert.Contains("Papierkorb von Windows", t); Assert.Contains("endgültig", t); Assert.DoesNotContain("von Trendo", t);
    }
}
