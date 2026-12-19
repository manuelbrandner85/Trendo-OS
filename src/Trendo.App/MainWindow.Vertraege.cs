using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;
using Trendo.Core.Buero;
using Trendo.Core.Programs;
using Path = System.IO.Path;

namespace Trendo.App;

/// <summary>STUDIO-CONTRACTS-01 Verträge-Ordner (T-0671): Verträge wie in einer Vertragsverwaltung – Ampel nach Kündigungsfrist, Kosten im Überblick,
/// Erinnerung als Kalenderdatei, Kündigungsschreiben an „Briefe schreiben“. Nichts wird versendet.</summary>
public partial class MainWindow
{
    /// <summary>Tests: „heute“ für Fristen und Ampel.</summary>
    public static Func<DateTime>? ConNowOverride { get; set; }
    static DateTime ConNow => (ConNowOverride?.Invoke() ?? DateTime.Now).Date;
    static readonly CultureInfo ConDe = CultureInfo.GetCultureInfo("de-DE");

    public static VertragsOrdner ConOf(ProgramDocument d) => VertragsOrdner.FromJson(d.Data["ordner"]);
    public void ConChange(ProgramDocument d, string label, Action<VertragsOrdner> change)
    {
        var o = VertragsOrdner.Streng(d.Data["ordner"]); change(o); var j = o.ToJson(); // T-0829e2 (W6): nie auf unlesbaren Daten weiterschreiben
        d.Edit(label, x => x["ordner"] = j);
    }
    static JsonObject ConDoc(VertragsOrdner o) => new() { ["ordner"] = o.ToJson(), ["sel"] = o.Vertraege.FirstOrDefault()?.Id ?? "", ["filter"] = "" };
    public static Vertrag? ConSelected(ProgramDocument d) { var o = ConOf(d); return o.Vertraege.FirstOrDefault(v => v.Id == d.Text("sel")) ?? o.Vertraege.FirstOrDefault(); }

    private void InitVertraege() => RegisterProgram(FachTabs, new ProgramSpec(ConKey, "STUDIO-CONTRACTS-01", "Verträge-Ordner")
    {
        Sentence = "Alle Verträge an einem Ort – wann du spätestens kündigen musst, was sie im Monat und Jahr kosten, Erinnerung im Kalender und Kündigung als Brief-Entwurf.",
        Folder = "Verträge",
        FillHeight = true, BandAnteil = 0.14,
        DataCheck = d => VertragsOrdner.DatenPruefen(d.Data), KiCheck = ConKiCheck,
        GroupLevels = new() { ["Vertrag"] = 0, ["Fristen"] = 0, ["Kündigen"] = 0 },
        Templates =
        [
            new("leer", "Leerer Ordner", "Verträge selbst eintragen", () => ConDoc(new VertragsOrdner())),
            new("beispiel", "Beispiel: Haushalt", "Handy, Versicherung, Streaming, Fitness", () => ConDoc(Vertraege.Beispiel(ConNow))),
        ],
        Ribbon =
        [
            ("Vertrag", [
                new ProgramCmd("con-add", "＋ Vertrag", d => ConAdd(d), Primary: true),
                new ProgramCmd("con-doc", "Dokument anhängen …", d => _ = ConPickDocument(d), Tip: "Vertrag, Rechnung oder Bestätigung als PDF oder Foto."),
                new ProgramCmd("con-del", "Löschen", d => ConDelete(d), Level: 1),
            ]),
            ("Fristen", [
                new ProgramCmd("con-ics", "Erinnerungen (Kalender)", d => ConIcsNow(d), Tip: "Kalenderdatei mit jedem letzten Kündigungstag – Erinnerung vorher. Doppelklick übernimmt sie in den Kalender."),
            ]),
            ("Kündigen", [
                new ProgramCmd("con-letter", "Kündigung schreiben", d => ConToLetter(d), Tip: "Entwurf in „Briefe schreiben“ – mit Kundennummer und Datum. Versendet wird nichts."),
                new ProgramCmd("con-letter-pdf", "Kündigung als PDF", d => ConLetterPdfNow(d)),
                new ProgramCmd("con-done", "Als gekündigt markieren", d => ConMarkCancelled(d), Tip: "Erst wenn die Bestätigung des Anbieters da ist."),
            ]),
        ],
        Exports =
        [
            new("ics", "Erinnerungen (.ics)", ".ics", (d, f) => { File.WriteAllText(f, Vertraege.Ics(ConOf(d).Vertraege, ConNow, ConOf(d).VorlaufTage), new UTF8Encoding(false)); return f; }),
            new("csv", "Übersicht (CSV)", ".csv", (d, f) => { File.WriteAllText(f, Vertraege.Csv(ConOf(d).Vertraege, ConNow), new UTF8Encoding(true)); return f; }),
            new("kuendigung", "Kündigungsschreiben (PDF)", ".pdf", (d, f) => { LetterPdf.Write(ConLetterDraft(d), f); return f; }),
        ],
        SimpleExports = 2,
        // T-0702 (V-02): leerer Ordner – erster Vertrag
        FirstStepStreifen = true, FirstStep = new("Ersten Vertrag eintragen", "Trag einen Vertrag ein, z. B. Handy oder Versicherung – Trendo rechnet aus, bis wann du spätestens kündigen musst.",
            d => ConAdd(d), d => ConOf(d).Vertraege.Count == 0) { Befehl = "con-add" },
        Workspace = ConWorkspace,
        Status = d =>
        {
            var o = ConOf(d); var k = Vertraege.Kosten(o.Vertraege, ConNow);
            var red = o.Vertraege.Count(v => Vertraege.Stand(v, ConNow).Ampel == "rot");
            return $"{o.Vertraege.Count} Verträge · {ConEuro(k.Monat)} im Monat · {ConEuro(k.Jahr)} im Jahr" + (red > 0 ? $" · {red} jetzt kündigen" : "");
        },
        Help = "Links alle Verträge mit Ampel: rot = höchstens 14 Tage bis zum letzten Kündigungstag, gelb = bis 60 Tage, grün = noch Zeit. In der Mitte Zeitstrahl oder Kalender und die Kosten je Monat, rechts der gewählte Vertrag mit Beginn, Mindestdauer, Verlängerung, Kündigungsfrist, Dokumenten und Kündigungsschreiben. "
             + "Die Frist wird rückwärts vom Vertragsende gerechnet (Ende 30.06., 3 Monate → bis 31.03.). Bis zu diesem Tag muss die Kündigung beim Anbieter angekommen sein, also rechtzeitig vorher abschicken. Zahltage sind aus Beginn und Zahlweise gerechnet, mit deinem Konto ist nichts verbunden. „Erinnerungen“ legt eine Kalenderdatei an, „Kündigung schreiben“ öffnet den Brief-Entwurf. Trendo kündigt und versendet nichts – keine Rechtsberatung.",
    }, "verträge", "vertrag", "kündigen", "kündigung", "kündigungsfrist", "abo", "abos", "laufzeit", "fixkosten", "versicherung", "handyvertrag", "vertragsverwaltung");

    /// <summary>T-0829e2 (B4): Dokumentpfade trägt nur die Person ein; und ein KI-Schritt darf den Ordner nie unlesbar machen.</summary>
    string? ConKiCheck(JsonObject vorher, JsonObject nachher)
    {
        try { return PfadKiCheck(VertragsOrdner.FromJson(vorher["ordner"]).Vertraege.SelectMany(v => v.Dokumente), VertragsOrdner.Streng(nachher["ordner"]).Vertraege.SelectMany(v => v.Dokumente)); }
        catch (Trendo.Core.Business.BizDatenException e) { return e.Message; }
    }

    // ---------- Befehle ----------

    public Vertrag ConAdd(ProgramDocument d)
    {
        var v = new Vertrag { Id = NewId("v"), Name = "Neuer Vertrag", Beginn = Vertraege.Iso(ConNow), Kategorie = "Sonstiges" };
        ConChange(d, "Vertrag", o => o.Vertraege.Insert(0, v)); d.Data["sel"] = v.Id; d.Data["ansicht"] = "vertrag"; d.Data.Remove("suche"); _conSuche.AddOrUpdate(d, ""); d.Data["filter"] = "";
        _progMsg[ConKey] = "Neuer Vertrag – im Bereich „Vertrag“ Anbieter, Beginn, Vertragsdauer und Kündigungsfrist eintragen.";
        return v;
    }

    void ConDelete(ProgramDocument d)
    {
        var v = ConSelected(d) ?? throw new InvalidOperationException("Es ist kein Vertrag gewählt.");
        ConChange(d, "Vertrag gelöscht", o => o.Vertraege.RemoveAll(x => x.Id == v.Id)); d.Data["sel"] = ConOf(d).Vertraege.FirstOrDefault()?.Id ?? "";
        _progMsg[ConKey] = $"„{v.Name}“ gelöscht – Rückgängig holt ihn zurück.";
    }

    async Task ConPickDocument(ProgramDocument d)
    {
        var id = ConSelected(d)?.Id; // gilt für den Vertrag, bei dem die Auswahl geöffnet wurde
        var f = await PickMediaFile("con-doc", "Dokument zum Vertrag", ["*.pdf", "*.png", "*.jpg", "*.jpeg"]);
        if (f is null) return; PfadErlauben([f]); // selbst gewählt, auch von einem Netzlaufwerk
        if (ProgramDocs(ConKey).Contains(d)) ProgramRun(ConKey, () => ConAttach(d, f, id));
    }

    public void ConAttach(ProgramDocument d, string file, string? id = null)
    {
        var v = (id is null ? ConSelected(d) : ConOf(d).Vertraege.FirstOrDefault(x => x.Id == id)) ?? throw new InvalidOperationException(id is null ? "Erst einen Vertrag wählen." : "Den Vertrag gibt es nicht mehr.");
        PfadPruefen(file); if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht.", file);
        ConChange(d, "Dokument", o => { var x = o.Vertraege.First(y => y.Id == v.Id); if (!x.Dokumente.Contains(file)) x.Dokumente.Add(file); });
        _progMsg[ConKey] = $"„{Path.GetFileName(file)}“ an „{v.Name}“ angehängt.";
    }

    /// <summary>T-0829e (CON-10): Dokument in den Vertragsordner kopieren – das Original bleibt, wo es ist; der Vertrag zeigt danach auf die Kopie.</summary>
    public async Task ConDocKopieren(ProgramDocument d, string id, string file)
    {
        void Melden(string t) { if (!ProgramDocs(ConKey).Contains(d) || ProgramActive(ConKey) != d) return; _progMsg[ConKey] = t; if (CurrentView == ConKey) Show(ConKey); }
        try
        {
            var v = ConOf(d).Vertraege.FirstOrDefault(x => x.Id == id) ?? throw new InvalidOperationException("Den Vertrag gibt es nicht mehr.");
            PfadPruefen(file); if (!File.Exists(file)) throw new FileNotFoundException("Die Datei gibt es nicht mehr.", file);
            if (Verknuepfung.Ist(file)) throw new InvalidOperationException("Das ist eine Verknüpfung auf eine andere Datei – bitte die Datei selbst anhängen.");
            var name = DevStudio.SafeName(v.Name.Trim().Length > 0 ? v.Name.Trim() : "Vertrag"); if (name.Length > 60) name = name[..60].Trim();
            var dir = Path.Combine(WorkFolder("Verträge"), "Dokumente", name); UserFile(Path.Combine(dir, Path.GetFileName(file))); /* Kinderprofil: keine Programme ablegen */ _progMsg[ConKey] = $"„{Path.GetFileName(file)}“ wird kopiert …";
            var ziel = await Task.Run(() =>
            {
                Directory.CreateDirectory(dir); var z = ExportFrei(Path.Combine(dir, Path.GetFileName(file)));
                using var t = AtomicFile.Zwischen(z); File.Copy(file, t.Path, false); File.Move(t.Path, z, false); return z;
            });
            _pfadTrendo.Add(ziel);
            if (!ProgramDocs(ConKey).Contains(d)) return; // geschlossen, während kopiert wurde: die Kopie bleibt liegen, der Vertrag behält das Original
            EingabenUebernehmen(true);
            if (ConOf(d).Vertraege.FirstOrDefault(x => x.Id == id)?.Dokumente.Contains(file) != true) { Melden($"Kopiert nach {ziel} – der Vertrag zeigt nicht mehr auf dieses Dokument."); return; }
            ConChange(d, "Dokument in den Ordner kopiert", o => { var l = o.Vertraege.First(x => x.Id == id).Dokumente; l[l.IndexOf(file)] = ziel; });
            Melden($"Kopiert nach {ziel} – das Original bleibt, wo es ist.");
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException) { Melden(FriendlyError.From(e).Sentence); }
    }

    public string ConIcsNow(ProgramDocument d)
    {
        var o = ConOf(d); var ics = Vertraege.Ics(o.Vertraege, ConNow, o.VorlaufTage);
        var f = ExportFrei(Path.Combine(WorkFolder("Verträge"), $"Kündigungsfristen {ConNow:yyyy-MM-dd}.ics"));
        AtomicFile.WriteAllText(f, ics);
        var n = ics.Split("\r\n").Count(l => l == "BEGIN:VEVENT");
        _core.Audit.Append(Principal.LocalOwner.Name, "contracts.calendar", $"{n} Fristen");
        _progMsg[ConKey] = $"{n} Fristen als Kalenderdatei mit Erinnerung {o.VorlaufTage} Tage vorher: {f} – Doppelklick übernimmt sie in deinen Kalender.";
        NotifyFileResult(_progMsg[ConKey]);
        return f;
    }

    LetterDraft ConLetterDraft(ProgramDocument d)
    {
        var v = ConSelected(d) ?? throw new InvalidOperationException("Erst einen Vertrag wählen.");
        return Vertraege.Kuendigung(v, ConNow, NewLetter());
    }

    /// <summary>Kündigung als Entwurf an „Briefe schreiben“ übergeben (dessen Kern und Oberfläche) – dort prüfen, unterschreiben, selbst abschicken.</summary>
    /// <remarks>T-0829e2: Ein offener, nicht gespeicherter Entwurf wird nie ohne Rückfrage ersetzt. Ohne Frage geht es nur bei leerem Brief oder wenn dort noch unverändert die letzte Übergabe von hier steht.</remarks>
    public void ConToLetter(ProgramDocument d) => ConToLetter(d, false);
    string? _conBrief; (ProgramDocument D, string Id)? _conBriefFrage;

    /// <summary>Rückfrage über der Arbeitsfläche: offenen Briefentwurf ersetzen oder behalten.</summary>
    Control? ConBriefFrage(ProgramDocument d)
    {
        if (_conBriefFrage is not { } q || q.D != d) return null; if (ConSelected(d)?.Id != q.Id) { _conBriefFrage = null; return null; }
        return BriefFrage(ConKey, "con", "die Kündigung", () => ConToLetter(d, true), () => _conBriefFrage = null);
    }

    /// <summary>Liegt in „Briefe schreiben“ ein nicht gespeicherter Entwurf, der nicht unverändert die letzte Übergabe (<paramref name="letzte"/>) ist?</summary>
    bool BriefOffen(string? letzte) => !_letterSaved && LetterWorth(Letter) && LetterState().ToJsonString() != letzte;

    /// <summary>T-0829e4: dieselbe Rückfrage für alle Programme, die einen Brief übergeben (Verträge, Bewerbung).</summary>
    Border BriefFrage(string key, string vor, string was, Action ersetzen, Action behalten)
    {
        var betreff = Letter.Subject.Trim(); if (betreff.Length > 80) betreff = betreff[..80] + " …";
        var ja = KrBtn(vor + "-letter-ja", "Entwurf ersetzen", () => { if (!NurPersonSperre(key, "Entwurf ersetzen")) ersetzen(); }, true, key); var nein = KrBtn(vor + "-letter-nein", "Entwurf behalten", () => { behalten(); _progMsg[key] = "Der Entwurf bleibt, wie er ist."; }, key: key);
        ja.Margin = nein.Margin = new Thickness(0, 6, 6, 0);
        return new Border { Name = vor + "-letter-frage", BorderBrush = BueroWarn, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(12, 8), Margin = new Thickness(0, 0, 0, 8), Child = new StackPanel { Children = {
            new TextBlock { Foreground = Text, FontSize = 13, TextWrapping = TextWrapping.Wrap, Text = $"In „Briefe schreiben“ liegt ein Entwurf, der noch nicht gespeichert ist{(betreff.Length > 0 ? $": „{betreff}“" : "")}. Soll {was} ihn ersetzen?" }, new WrapPanel { Children = { ja, nein } } } } };
    }

    void ConToLetter(ProgramDocument d, bool ersetzen)
    {
        var v = ConSelected(d)!; var draft = ConLetterDraft(d); _conBriefFrage = null;
        if (!ersetzen && BriefOffen(_conBrief))
        {
            _conBriefFrage = (d, v.Id); _progMsg[ConKey] = "In „Briefe schreiben“ liegt noch ein Entwurf. Soll die Kündigung ihn ersetzen?"; return;
        }
        LetterCommit("Text geschrieben"); // der bisherige Brief bleibt über Rückgängig erreichbar
        _letter = draft; _letterGallery = false; _letterSaved = false; _letterStep = 3;
        LetterCommit("Kündigung übernommen"); _conBrief = LetterState().ToJsonString();
        _letterMsg = $"Kündigung „{v.Name}“ aus dem Verträge-Ordner übernommen – Anschrift prüfen, unterschreiben, selbst abschicken (am besten per Einschreiben). Trendo versendet nichts.";
        _progMsg[ConKey] = "Kündigung an „Briefe schreiben“ übergeben.";
        Trendo.App.UiThread.Post(() => Show("brief")); // nach dem Neuzeichnen des Programms (ProgramRun) wechseln
    }

    public string ConLetterPdfNow(ProgramDocument d)
    {
        var v = ConSelected(d) ?? throw new InvalidOperationException("Erst einen Vertrag wählen.");
        var stem = DevStudio.SafeName("Kündigung " + v.Name); var dir = WorkFolder("Verträge");
        var f = Path.Combine(dir, stem + ".pdf"); for (var n = 2; File.Exists(f); n++) f = Path.Combine(dir, $"{stem} ({n}).pdf");
        using (var z = AtomicFile.Zwischen(f)) { LetterPdf.Write(ConLetterDraft(d), z.Path); File.Move(z.Path, f, false); }
        _progMsg[ConKey] = $"Kündigungsschreiben als PDF: {f} – ausdrucken, unterschreiben, selbst abschicken.";
        NotifyFileResult(_progMsg[ConKey]);
        return f;
    }

    public void ConMarkCancelled(ProgramDocument d)
    {
        var v = ConSelected(d) ?? throw new InvalidOperationException("Erst einen Vertrag wählen.");
        var s = Vertraege.Stand(v, ConNow);
        if (s.Ende is not { } end) throw new InvalidOperationException("Für diesen Vertrag lässt sich kein Ende berechnen – Beginn und Vertragsdauer prüfen.");
        ConChange(d, "Gekündigt", o => o.Vertraege.First(x => x.Id == v.Id).GekuendigtZum = Vertraege.Iso(end));
        _progMsg[ConKey] = $"„{v.Name}“ als gekündigt zum {Vertraege.Text(end)} markiert – zählt danach nicht mehr bei den Kosten.";
    }
}
