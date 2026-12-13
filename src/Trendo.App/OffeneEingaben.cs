using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Trendo.Core.Programs;

namespace Trendo.App;

/// <summary>T-0829a2: EIN Weg für Text, der noch in einem offenen Eingabefeld steht. Jede Fläche, die ein Feld öffnet, meldet es hier an, solange es sichtbar ist.
/// Die Programmhülle ruft <see cref="Uebernehmen"/> vor allem, was den Stand des Dokuments braucht: Speichern, Autosichern, Export, Rückgängig, Wiederholen, Dokumentwechsel, Schließen.</summary>
public static class OffeneEingaben
{
    sealed record Feld(Control Wo, Action<bool> Tun, Action? Verwerfen, bool Darin);
    sealed class Liste { public readonly List<Feld> Felder = []; public bool Laeuft; }
    static readonly ConditionalWeakTable<TopLevel, Liste> Fenster = [];

    /// <summary>Feld anmelden, solange es im Fenster hängt. <paramref name="uebernehmen"/> schreibt Getipptes ins Dokument; <c>true</c> = das Feld danach schließen, <c>false</c> = offen lassen, der Cursor bleibt.
    /// Passt die Eingabe nicht, wirft es wie jeder Befehl. <paramref name="verwerfen"/> setzt das Feld auf den Stand des Dokuments zurück (Person schließt trotzdem).</summary>
    /// <param name="darin">T-0830: Das Feld liegt mitten in einer Fläche (Zelle, Folie, Zeitleiste) und wäre nach einem Neuzeichnen weg. Solange der Cursor darin steht, zeichnet die Hülle deshalb nicht neu.</param>
    public static void Anmelden(Control feld, Action<bool> uebernehmen, Action? verwerfen = null, bool darin = false)
    {
        TopLevel? top = null;
        void An() { if (top is null && (top = TopLevel.GetTopLevel(feld)) is not null) Fenster.GetOrCreateValue(top).Felder.Add(new(feld, uebernehmen, verwerfen, darin)); }
        feld.AttachedToVisualTree += (_, _) => An();
        feld.DetachedFromVisualTree += (_, _) => { if (top is not null && Fenster.TryGetValue(top, out var l)) l.Felder.RemoveAll(x => x.Wo == feld); top = null; };
        An();
    }

    /// <summary>Alles Getippte dieses Fensters übernehmen. Eine Eingabe, die nicht passt, hält die übrigen nicht auf; das erste gescheiterte Feld kommt zurück.</summary>
    public static (Control? Feld, Exception? Fehler) Uebernehmen(TopLevel fenster, bool schliessen)
    {
        if (!Fenster.TryGetValue(fenster, out var l) || l.Laeuft || l.Felder.Count == 0) return default;
        (Control?, Exception?) erster = default; l.Laeuft = true;
        try
        {
            foreach (var x in l.Felder.ToList()) if (l.Felder.Contains(x)) // ein Feld kann beim Übernehmen andere ablösen
                try { Gewaehlt(x.Wo); Schreiben(x.Wo, () => x.Tun(schliessen), fenster as MainWindow); } catch (Exception e) when (AlsMeldung(e)) { if (erster.Item1 is null) erster = (x.Wo, e); }
        }
        finally { l.Laeuft = false; }
        return erster;
    }

    /// <summary>T-0829f6: Wie <see cref="Uebernehmen"/> ohne zu schließen, nennt aber jedes Feld, dessen Text nicht passt.</summary>
    public static List<(Control Feld, Exception Fehler)> Unpassende(TopLevel fenster)
    {
        var r = new List<(Control, Exception)>(); if (!Fenster.TryGetValue(fenster, out var l) || l.Laeuft) return r;
        l.Laeuft = true;
        try { foreach (var x in l.Felder.ToList()) if (l.Felder.Contains(x)) try { x.Tun(false); } catch (Exception e) when (AlsMeldung(e)) { r.Add((x.Wo, e)); } }
        finally { l.Laeuft = false; }
        return r;
    }

    public static bool Kennt(TopLevel fenster, Control feld) => Fenster.TryGetValue(fenster, out var l) && l.Felder.Any(x => x.Wo == feld);
    internal static bool CursorDarin(TopLevel fenster) => Fenster.TryGetValue(fenster, out var l) && l.Felder.Any(x => x.Darin && x.Wo.IsFocused);
    public static void Verwerfen(TopLevel fenster) { if (Fenster.TryGetValue(fenster, out var l)) foreach (var x in l.Felder.ToList()) x.Verwerfen?.Invoke(); }
    /// <summary>Nur dieses eine Feld verwerfen.</summary>
    public static void Verwerfen(TopLevel fenster, Control feld) { if (Fenster.TryGetValue(fenster, out var l)) foreach (var x in l.Felder.Where(x => x.Wo == feld).ToList()) x.Verwerfen?.Invoke(); }

    /// <summary>Fehler, die ein Befehl als Satz meldet (siehe <c>ProgramRun</c>); alles andere ist ein Programmfehler.</summary>
    public static bool AlsMeldung(Exception ex) => ex is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException or InvalidDataException or FormatException or KeyNotFoundException
        or OverflowException or System.Text.Json.JsonException or System.Text.RegularExpressions.RegexMatchTimeoutException; // T-0820k (K6): zu große Zahl, kaputte JSON-Datei → Meldung statt Absturz

    // T-0830: Was stand im Feld, als der Cursor hineinkam? Nur wer etwas geändert hat, wird beim Wechsel oder Sichern überhaupt angefasst.
    static readonly ConditionalWeakTable<TextBox, string> Anfang = [];
    static readonly bool Merkt = Merke();
    static bool Merke() { InputElement.GotFocusEvent.AddClassHandler<TextBox>((t, _) => { Anfang.AddOrUpdate(t, t.Text ?? ""); if (_kurz == 0) Sitzungen.Remove(t); }); InputElement.LostFocusEvent.AddClassHandler<TextBox>((t, _) => { Gewaehlt(t); Vorher(t); }); return true; } // Klassen-Handler laufen vor denen des Feldes
    /// <summary>Einen selbst getippten oder eingefügten Netzpfad hat die Person gewählt; er gilt, bevor das Feld ihn ins Dokument schreibt.</summary>
    internal static void Gewaehlt(Control c) { if (c is TextBox t && Getippt(t)) Trendo.Core.Buero.Fremdpfad.Vertrauen(t.Text); }
    internal static bool Getippt(TextBox t) => Merkt && t.PasswordChar == default && !t.IsReadOnly && Anfang.TryGetValue(t, out var a) && a != (t.Text ?? "");

    // ---------- T-0830c: Eine Eingabe ist ein Rückgängig-Schritt, gleich wie oft unterwegs gesichert wurde, und Escape nimmt auch das Gesicherte zurück ----------
    /// <summary>Die Rückgängig-Liste, in die die Felder einer Seite schreiben. <c>Oben</c>: Kennung des obersten Schritts; <c>Zusammen</c>: alles nach dieser Kennung wird ein Schritt; <c>Zurueck</c>: obersten Schritt verwerfen.</summary>
    internal sealed record Schritte(object Ziel, Func<object?> Oben, Action<object?> Zusammen, Action Zurueck);
    sealed class Sitzung { public required Schritte S; public object? Vor, Nach; public bool Ende; }
    static readonly ConditionalWeakTable<Control, Sitzung> Sitzungen = [];
    static readonly ConditionalWeakTable<Control, string> Urspruenge = [];
    /// <summary>Was vor der Eingabe dastand. Ein Feld, das mit Escape verwirft, meldet das beim Öffnen; nach einem Neuzeichnen gilt weiter der Wert vom ersten Öffnen.</summary>
    internal static void Ursprung(Control feld, string text) => Urspruenge.AddOrUpdate(feld, text);
    internal static string Ursprung(Control feld) => Urspruenge.TryGetValue(feld, out var t) ? t : "";
    static int _kurz;
    static bool Gleich(object? a, object? b) => ReferenceEquals(a, b) || a is long x && b is long y && x == y;

    /// <summary>T-0830d: Was ein Feld mit gemeinsamem Anschluss zuletzt übernommen hat.</summary>
    internal sealed class FeldStand
    {
        /// <summary>Übernommener Text, und der Text vor dieser Eingabe.</summary>
        public string Gilt = "", Anfang = "";
        /// <summary>Geleert und bisher nur zwischengesichert: beim Verlassen noch einmal übernehmen, erst dann darf ein Eintrag wegfallen (T-0830c).</summary>
        public bool Leer;
        /// <summary>Das Feld gibt es nicht mehr und auch kein neues dafür: jetzt endgültig übernehmen.</summary>
        public Action? Zuletzt;
        public Control? Neu;
    }
    internal static readonly ConditionalWeakTable<Control, FeldStand> Staende = [];
    internal static bool IstKurz => _kurz > 0;
    /// <summary>Hat die Person in diesem Feld etwas geändert, seit sie hineingeklickt hat?</summary>
    internal static bool Begonnen(TextBox t) => Getippt(t) || Sitzungen.TryGetValue(t, out _);
    /// <summary>Die Person hat das Feld verlassen oder mit Enter bestätigt: Dahinter geht eine spätere Ablehnung nicht mehr zurück.</summary>
    internal static void Bestaetigt(Control feld) { if (Sitzungen.TryGetValue(feld, out var x)) x.Vor = x.Nach; if (Staende.TryGetValue(feld, out var s)) s.Anfang = s.Gilt; }

    static (Control Feld, Sitzung S, MainWindow? Fenster)? _gerade;
    /// <summary>Was diese Eingabe unterwegs schon gesichert hat, wieder aus dem Dokument nehmen.</summary>
    static void Zuruecknehmen(Control feld, Sitzung x, MainWindow? fenster)
    {
        if (Gleich(x.Vor, x.Nach) || !Gleich(x.S.Oben(), x.Nach)) return;
        x.S.Zusammen(x.Vor); if (!Gleich(x.S.Oben(), x.Vor)) x.S.Zurueck();
        x.Vor = x.Nach = x.S.Oben(); if (Staende.TryGetValue(feld, out var s)) (s.Gilt, s.Leer) = (s.Anfang, false);
        fenster?.EingabeZurueckgenommen();
    }
    /// <summary>Für Befehle, die mehr ändern als das getippte Feld (ein größeres Beet rückt in den Garten hinein): vom Stand vor der Eingabe aus rechnen, nicht vom zwischengesicherten.</summary>
    internal static void VonVorn() { if (_gerade is { } g) Zuruecknehmen(g.Feld, g.S, g.Fenster); }

    /// <summary>Alles, was <paramref name="tun"/> für dieses Feld ins Dokument schreibt, gehört zu derselben Eingabe wie das, was seit dem Hineinklicken schon gesichert wurde.</summary>
    internal static void Schreiben(Control feld, Action tun, MainWindow? fenster = null)
    {
        fenster ??= TopLevel.GetTopLevel(feld) as MainWindow;
        if (!Sitzungen.TryGetValue(feld, out var x))
        {
            if (fenster?.EingabeSchritte() is not { } s) { tun(); return; }
            Sitzungen.Add(feld, x = new() { S = s }); x.Vor = x.Nach = s.Oben(); // schon vorher anlegen: Zeichnet „tun“ die Seite neu, geht dieselbe Sitzung auf das neue Feld über
        }
        var vor = x.S.Oben(); if (!Gleich(x.Nach, vor)) x.Vor = x.Nach = vor; // dazwischen kam etwas anderes: neuer Schritt
        var davor = _gerade; _gerade = (feld, x, fenster);
        try { tun(); }
        catch (Exception e) when (AlsMeldung(e)) { Zuruecknehmen(feld, x, fenster); throw; } // T-0830d: „7“ war schon gesichert, „75“ passt nicht: Im Dokument gilt wieder der Wert von vorher
        finally { _gerade = davor; if (!Gleich(x.S.Oben(), vor)) { x.S.Zusammen(x.Vor); x.Nach = x.S.Oben(); } }
    }

    /// <summary>Escape in einem Feld, das die Eingabe verwirft: auch zurücknehmen, was das Autosichern davon schon übernommen hat. Vor dem Schließen des Feldes aufrufen.
    /// Hat inzwischen etwas anderes das Dokument geändert, wird nur der Wert dieses Feldes zurückgesetzt. <c>true</c> = das Dokument hat sich geändert.</summary>
    internal static bool Zurueck(TextBox feld)
    {
        if (!Sitzungen.TryGetValue(feld, out var x) || Gleich(x.Vor, x.Nach)) return false;
        if (Gleich(x.S.Oben(), x.Nach)) { Sitzungen.Remove(feld); x.S.Zusammen(x.Vor); if (!Gleich(x.S.Oben(), x.Vor)) x.S.Zurueck(); return true; }
        if (TopLevel.GetTopLevel(feld) is not { } top || !Fenster.TryGetValue(top, out var l) || l.Felder.FirstOrDefault(f => f.Wo == feld) is not { } ich) return false;
        feld.Text = Ursprung(feld); try { Schreiben(feld, () => ich.Tun(false)); } catch (Exception e) when (AlsMeldung(e)) { }
        Sitzungen.Remove(feld); return true;
    }

    /// <summary>Der Cursor verlässt das Feld nur für einen Augenblick (übernehmen, neu zeichnen): Die Eingabe geht weiter.</summary>
    internal static void Kurz(Action tun) { _kurz++; try { tun(); } finally { _kurz--; } }
    /// <summary>Die Seite wurde neu gezeichnet; <paramref name="neu"/> ist jetzt das Feld.</summary>
    internal static void Weiter(Control alt, Control neu)
    {
        if (alt == neu) return;
        if (Sitzungen.TryGetValue(alt, out var x)) Sitzungen.AddOrUpdate(neu, x); if (Urspruenge.TryGetValue(alt, out var u)) Urspruenge.AddOrUpdate(neu, u);
        if (!Staende.TryGetValue(alt, out var a) || a.Neu == neu || !Staende.TryGetValue(neu, out var b)) return;
        a.Neu = neu; b.Anfang = a.Anfang; if (alt is TextBox { Text: var t } && (t ?? "") == a.Gilt && ((neu as TextBox)?.Text ?? "") == a.Gilt) (b.Gilt, b.Leer) = (a.Gilt, a.Leer); // „3,“ ist übernommen, auch wenn das Dokument dafür „3“ zeigt
    }

    // Viele Felder übernehmen selbst, wenn der Cursor sie verlässt oder mit der Eingabetaste: davor und danach nachsehen
    internal static void Vorher(Control feld) { if (_kurz == 0 && Sitzungen.TryGetValue(feld, out var x)) x.Ende = Gleich(x.S.Oben(), x.Nach); }
    internal static void Nachher(Control feld)
    {
        if (_kurz > 0 || !Sitzungen.TryGetValue(feld, out var x) || !x.Ende) return;
        x.Ende = false; if (Gleich(x.S.Oben(), x.Nach)) return;
        x.S.Zusammen(x.Vor); x.Nach = x.S.Oben();
    }

    /// <summary>Es wird gerade nur zwischengesichert, die Person tippt noch: Ein geleertes Feld darf seinen Eintrag jetzt nicht entfernen, sonst gehörte das Feld danach zum nächsten. Entfernt wird beim Verlassen.</summary>
    internal static bool Zwischen { get; set; }

    /// <summary>Ist der Fokus nur kurz in einem Menü? Dann bleibt das Feld offen; der gewählte Befehl übernimmt selbst.</summary>
    public static bool FokusImMenue(Control feld) => TopLevel.GetTopLevel(feld)?.FocusManager?.GetFocusedElement() is ContextMenu or MenuItem or MenuFlyoutPresenter;
}

public partial class MainWindow
{
    /// <summary>Was in einem Textfeld steht und wo der Cursor ist – um es nach dem Neuzeichnen der Seite genauso wiederherzustellen.</summary>
    sealed record EingabeStand(TextBox Feld, string Text, int Cursor, int Von, int Bis, bool Fokus, string Key, string? Dokument, int Nr = 0);
    EingabeStand? EingabeMerken(Control? c) => c is TextBox { Name.Length: > 0 } t ? new(t, t.Text ?? "", t.CaretIndex, t.SelectionStart, t.SelectionEnd, t.IsFocused, CurrentView, ProgramActive(CurrentView)?.Id, Math.Max(0, GleicheFelder(t).IndexOf(t))) : null;
    /// <summary>Alle Felder der Seite mit demselben Namen. Das Textfeld in einem Zahlenfeld mit Pfeilen hat keinen eigenen; es zählt der Name des Zahlenfelds (T-0830c).</summary>
    List<TextBox> GleicheFelder(TextBox wie)
    {
        var aussen = wie.TemplatedParent as Control; var name = (aussen ?? wie).Name; if (name is null or "") return [];
        return ActivePageRoot?.GetLogicalDescendants().OfType<Control>().Where(c => c.Name == name)
            .Select(c => aussen is null ? c as TextBox : c.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == wie.Name)).OfType<TextBox>().ToList() ?? [];
    }

    /// <summary>Dasselbe Feld auf der neu gezeichneten Seite wieder so hinstellen wie gemerkt (nur im selben Dokument).</summary>
    void EingabeZurueck(EingabeStand? m, bool mitText)
    {
        if (m is null || CurrentView != m.Key || ProgramActive(m.Key)?.Id != m.Dokument || ActivePageRoot is null) return;
        TextBox? t = null;
        bool Hin()
        {
            if (CurrentView != m.Key || ProgramActive(m.Key)?.Id != m.Dokument) return true; // T-0830d: inzwischen ist ein anderes Dokument offen, dort hat der Text nichts verloren
            if (t is null || !t.IsAttachedToVisualTree()) // noch nicht gefunden, oder die Seite wurde inzwischen noch einmal gezeichnet
            {
                var gleich = GleicheFelder(m.Feld); if (gleich.Count == 0) return false; t = gleich[Math.Min(m.Nr, gleich.Count - 1)]; // T-0830: bei Zeilen mit gleichem Feldnamen dieselbe Zeile
                if (mitText && t.Text != m.Text) t.Text = m.Text;
            }
            if (!m.Fokus) return true;
            if (!t.IsFocused) OffeneEingaben.Kurz(() => t.Focus()); OffeneEingaben.Weiter(m.Feld, t);
            var n = t.Text?.Length ?? 0; t.SelectionStart = Math.Min(m.Von, n); t.SelectionEnd = Math.Min(m.Bis, n); if (m.Von == m.Bis) t.CaretIndex = Math.Min(m.Cursor, n);
            return t.IsFocused;
        }
        if (!Hin()) _ui.Post(() => Hin(), Avalonia.Threading.DispatcherPriority.Loaded); // die neue Seite hängt erst nach dem Anordnen im Fenster
        // T-0830c: Manche Programme holen den Cursor nach jedem Zeichnen auf ihre Fläche (Messwerte, Folie, Zeichnung). Wer gerade schreibt, behält ihn.
        if (m.Fokus) _ui.Post(() => { if (t is not { IsFocused: true } && FocusManager?.GetFocusedElement() is not (TextBox or MenuItem)) Hin(); }, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>Rückfrage „Trotzdem schließen?“ je Programm: eine Eingabe passt nicht und ginge beim Schließen verloren. <c>Was</c> = Dokument-Kennung oder „fenster“.</summary>
    readonly Dictionary<string, (string Was, string Satz, Action Weiter, EingabeStand? Feld)> _eingabeFrage = [];
    int _eingabeLauf, _befehl; string? _eingabeNeu; bool _eingabeAus, _abloesen; EingabeStand? _eingabeSchlecht;

    /// <summary>Offene Eingaben übernehmen. Solange das läuft, reicht <see cref="ProgramRun"/> Fehler durch, statt sie zu melden und die Seite neu zu zeichnen.
    /// <paramref name="verlassen"/>: auch das Feld mit dem Cursor, das erst beim Verlassen übernimmt.</summary>
    (EingabeStand? Feld, Exception? Fehler) EingabenLauf(bool schliessen, bool verlassen)
    {
        if (_eingabeLauf > 0 || _eingabeAus) return default;
        _eingabeLauf++;
        try
        {
            var (feld, fehler) = OffeneEingaben.Uebernehmen(this, schliessen);
            if (fehler is not null) return (EingabeMerken(feld), fehler);
            return verlassen ? FeldVerlassen() : default;
        }
        finally { _eingabeLauf--; }
    }

    /// <summary>Viele Programme haben Felder, die erst beim Verlassen übernehmen. Vor Speichern, Export, Neu, Öffnen und Schließen nimmt die Hülle den Cursor deshalb kurz heraus.</summary>
    (EingabeStand?, Exception?) FeldVerlassen()
    {
        if (FocusManager is not { } fm || fm.GetFocusedElement() is not TextBox t || OffeneEingaben.Kennt(this, t) || ActivePageRoot is not { } seite || !seite.IsVisualAncestorOf(t)) return default;
        var m = EingabeMerken(t);
        try { OffeneEingaben.Kurz(() => OffeneEingaben.Schreiben(t, () => fm.Focus(null), this)); } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { return (m, e); }
        if (m is not null && t.IsAttachedToVisualTree() && !t.IsFocused) { OffeneEingaben.Kurz(() => t.Focus()); t.SelectionStart = m.Von; t.SelectionEnd = m.Bis; if (m.Von == m.Bis) t.CaretIndex = m.Cursor; }
        return default;
    }

    /// <summary>T-0830c: die Rückgängig-Liste der Seite, die gerade vorn ist.</summary>
    internal OffeneEingaben.Schritte? EingabeSchritte()
    {
        static OffeneEingaben.Schritte Liste<T>(List<T> l, Action<T> zurueck, Func<T, T, T?>? zusammen = null) where T : class => new(l, () => l.Count > 0 ? l[^1] : null, seit =>
        {
            var i = seit is null ? -1 : l.FindLastIndex(x => ReferenceEquals(x, seit)); if (seit is not null && i < 0 || l.Count - i < 3) return;
            var (erster, letzter) = (l[i + 1], l[^1]); l.RemoveRange(i + 1, l.Count - i - 1); if ((zusammen is null ? erster : zusammen(erster, letzter)) is { } eins) l.Add(eins);
        }, () => { if (l.Count == 0) return; var x = l[^1]; l.RemoveAt(l.Count - 1); zurueck(x); });
        switch (CurrentView)
        {
            case "tabelle": return Liste(_shUndo, x => { SheetDocument = x; AfterDocSwap(); });
            case "praesentation": return Liste(_dkUndo, x => { var (seite, sel) = (DeckIndex, _dkSel); Deck = x; AfterDeckSwap(); DeckIndex = Math.Min(seite, Deck.Slides.Count - 1); _dkSel = sel < CurrentSlide.Shapes.Count ? sel : -1; });
            case DePage: return Liste(_deUndo, DeskVerwerfen, (a, b) => a.Before == b.After ? null : b with { Before = a.Before });
            case "baukasten":
                var slot = BuilderLink; var doc = slot.Link.Doc;
                return new(doc, () => { if (!System.Text.Json.Nodes.JsonNode.DeepEquals(slot.Get()?["daten"], slot.Link.State?["daten"])) LinkCommitJetzt(slot, "Geändert"); return doc.TopStep; }, seit => doc.Zusammenfassen((long)seit!), () => { if (doc.SchrittVerwerfen()) slot.Apply(slot.Link.State); });
            default: return Programs.ContainsKey(CurrentView) && ProgramActive(CurrentView) is { } d ? new(d, () => d.TopStep, seit => d.Zusammenfassen((long)seit!), () => { d.SchrittVerwerfen(); ProgramGeaendert(CurrentView, d); }) : null;
        }
    }

    // ---------- T-0830: alles, was ein Feld ausblendet oder ersetzt (Fenster minimieren, wechseln, schließen, andere Seite) ----------
    int _zeigt; bool _taste; long _letzteTaste;

    /// <summary>Der Cursor steht in einem Feld mit Getipptem, das sich nicht selbst angemeldet hat: Cursor kurz herausnehmen – das Feld übernimmt dann wie bei einem Klick daneben. Gilt für jede Seite, nicht nur für Programme der Hülle.</summary>
    (EingabeStand? Feld, Exception? Fehler) GetipptesUebernehmen(bool zurueck)
    {
        if (_eingabeLauf > 0 || _eingabeAus || FocusManager is not { } fm || fm.GetFocusedElement() is not TextBox t || !OffeneEingaben.Getippt(t) || OffeneEingaben.Kennt(this, t) || !t.IsEffectivelyVisible) return default;
        var m = EingabeMerken(t); _eingabeLauf++;
        Exception? fehler = null; var text = t.Text; var (von, bis, cursor) = (t.SelectionStart, t.SelectionEnd, t.CaretIndex);
        try { OffeneEingaben.Kurz(() => OffeneEingaben.Schreiben(t, () => fm.Focus(null), this)); } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { fehler = e; } finally { _eingabeLauf--; }
        if (zurueck && t.IsAttachedToVisualTree() && !t.IsFocused)
        {
            OffeneEingaben.Kurz(() => t.Focus()); if (t.Text != text) t.Text = text; // setzt das Feld Halbfertiges zurück („3,“), schreibt die Person trotzdem weiter, wo sie war
            t.SelectionStart = von; t.SelectionEnd = bis; if (von == bis) t.CaretIndex = cursor;
        }
        else if (zurueck && fehler is null && !t.IsAttachedToVisualTree()) EingabeZurueck(m, false); // T-0830c: Beim Übernehmen hat das Programm seine Eigenschaften neu gebaut, das Feld gibt es nur noch als neues
        return fehler is null ? default : (m, fehler);
    }

    /// <summary>Takt der Hülle (Autosichern, Notsicherung): nicht mitten im Wort. Wer gerade tippt, wird erst nach einer Sekunde Pause übernommen; alles andere wird sofort gesichert.</summary>
    void EingabenTakt(Action sichern)
    {
        if (Environment.TickCount64 - _letzteTaste >= 1000 || FocusManager?.GetFocusedElement() is not TextBox t || !OffeneEingaben.Getippt(t)) { _ruhe?.Stop(); sichern(); return; }
        _mittenImWort = true; try { sichern(); } finally { _mittenImWort = false; }
        if (_ruhe is null) { _ruhe = new() { Interval = TimeSpan.FromSeconds(1) }; _ruhe.Tick += (_, _) => { if (Environment.TickCount64 - _letzteTaste < 1000) return; _ruhe.Stop(); _nachRuhe?.Invoke(); }; }
        _nachRuhe = sichern; _ruhe.Stop(); _ruhe.Start();
    }
    bool _mittenImWort; Avalonia.Threading.DispatcherTimer? _ruhe; Action? _nachRuhe;

    /// <summary>Gleich verschwindet das vordere Fenster oder seine Seite: alles Getippte übernehmen und die Seite noch einmal zeichnen, solange sie vorn ist. Was nicht passt, bleibt im Feld stehen.</summary>
    (EingabeStand? Feld, Exception? Fehler) EingabenVorWechsel(bool zeichnen = true)
    {
        if (_zeigt > 0 || _fensterBau || _eingabeLauf > 0 || _eingabeAus || _abloesen) return default;
        var erst = EingabenLauf(true, false); var dann = GetipptesUebernehmen(false);
        if (zeichnen && _befehl == 0 && _eingabeNeu is { } key) { _eingabeNeu = null; if (key == CurrentView) { _zeigt++; try { Zeigen(key, System.Diagnostics.Stopwatch.StartNew()); } finally { _zeigt--; } } }
        return erst.Fehler is not null ? erst : dann;
    }

    /// <summary>Ein Feld übernimmt gerade, oder die Fenster werden neu geordnet: jetzt nicht neu zeichnen, sondern danach. Ein inzwischen minimiertes Fenster bleibt unten.</summary>
    bool ZeigenSpaeter(string key)
    {
        if (_eingabeLauf > 0 && key == CurrentView) { _eingabeNeu = key; return true; }
        if (!_fensterBau) return false;
        _ui.Post(() => { if (Windows.Stack.FirstOrDefault(w => w.Page == key) is not { Minimized: true }) Show(key); });
        return true;
    }

    /// <summary>Vor dem Zeichnen einer Seite: Getipptes der bisherigen Seite übernehmen. Zeichnet sich dieselbe Seite von selbst neu (etwas wurde im Hintergrund fertig), kommt der Cursor danach zurück.
    /// Drückt die Person gerade eine Taste in diesem Feld, hat das Feld selbst schon reagiert.</summary>
    EingabeStand? EingabeVorZeigen(string key)
    {
        if (_zeigt > 0 || _eingabeLauf > 0 || FocusManager?.GetFocusedElement() is not TextBox t) return null;
        if (key != CurrentView) { if (!_enter) EingabenVorWechsel(); return null; }
        if (_taste || Environment.TickCount64 - _letzteTaste < 300 || _befehl > 0 || _abloesen || !OffeneEingaben.Getippt(t) || OffeneEingaben.Kennt(this, t)) return null;
        var m = EingabeMerken(t); EingabenVorWechsel(false); _eingabeNeu = null; return m;
    }
    bool _enter;

    /// <summary>Programmfenster schließen: Getipptes übernehmen. Passt eine Angabe nicht, kommt einmal die Rückfrage; noch einmal Schließen schließt ohne sie.</summary>
    bool EingabeHaeltFenster(string id)
    {
        if (Windows.Active is not { } a || a.Id != id) { EingabenVorWechsel(); return false; }
        var key = CurrentView; var (feld, fehler) = EingabenVorWechsel(false); _eingabeNeu = null;
        if (!Programs.ContainsKey(key)) return false;
        if (_eingabeFrage.TryGetValue(key, out var f) && f.Was == "programmfenster") { if (!AntwortGilt()) { if (_klickAbgelehnt) EingabeZurueck(_klickFeld, true); return true; } _eingabeFrage.Remove(key); return false; } // T-0829f6: der zweite Klick eines Doppelklicks ist keine Antwort
        var satz = fehler is not null ? Trendo.Core.FriendlyError.From(fehler).Sentence : _klickAbgelehnt ? _progErr.GetValueOrDefault(key).Error?.Sentence : null; feld ??= _klickFeld; // T-0830d: Schon das Drücken auf „Schließen“ nahm den Cursor aus dem Feld, und dabei wurde der Text abgelehnt
        if (satz is null) { _eingabeFrage.Remove(key); return false; }
        _eingabeFrage[key] = ("programmfenster", satz, () => EingabeOhne(() => CloseWindow(id)), feld); FrageGestellt(); Show(key); EingabeZurueck(feld, true);
        return true;
    }

    /// <summary>Offene Eingaben dieses Fensters übernehmen – vor Speichern, Export, Rückgängig, Schließen … (<see cref="OffeneEingaben"/>). Passt eine nicht, wirft das den Fehler: der Befehl darf dann nicht laufen.</summary>
    void EingabenUebernehmen(bool schliessen, bool verlassen = false)
    {
        var (feld, fehler) = EingabenLauf(schliessen, verlassen);
        if (fehler is not null) Ablehnen(feld, fehler);
        EingabeZeigen();
    }

    /// <summary>Vor jedem anderen Befehl. Eine neue falsche Eingabe hält ihn auf. Wurde sie schon gemeldet und die Person macht woanders weiter (andere Schrift, neuer Eintrag), läuft der Befehl, und der Text bleibt zum Verbessern stehen –
    /// Speichern, Export und Schließen fragen selbst noch einmal nach.</summary>
    EingabeStand? EingabenVorBefehl()
    {
        var (feld, fehler) = EingabenLauf(true, false); if (fehler is null) return null;
        if (feld is not null && (Gemeldet(feld) || !feld.Fokus && feld.Feld != _eingabeFrisch)) return feld;
        Ablehnen(feld, fehler); return null;
    }

    /// <summary>Vor Rückgängig und Wiederholen: auch das Feld, das erst beim Verlassen übernimmt. Eine schon gemeldete falsche Eingabe hält nichts mehr auf.</summary>
    void EingabenVorRueckgaengig() { var (feld, fehler) = EingabenLauf(true, true); if (fehler is not null && !(feld is not null && Gemeldet(feld))) Ablehnen(feld, fehler); }

    /// <summary>Der Befehl läuft nicht. Der Cursor gehört in das Feld, das die Meldung meint (T-0830).</summary>
    void Ablehnen(EingabeStand? feld, Exception fehler) { _eingabeSchlecht = feld is null ? null : feld with { Fokus = true }; _gemeldet = feld; ExceptionDispatchInfo.Throw(fehler); }
    EingabeStand? _gemeldet;
    bool Gemeldet(EingabeStand f) => _gemeldet is { } g && (g.Feld.Name, g.Nr, g.Text, g.Key, g.Dokument) == (f.Feld.Name, f.Nr, f.Text, f.Key, f.Dokument);
    TextBox? _eingabeFrisch;

    /// <summary>Für Autosichern, Menü und Pausen beim Tippen: übernimmt still, was passt. Was nicht passt, bleibt unverändert im Feld stehen und hält das Sichern des übrigen Stands nicht auf.</summary>
    void EingabenFuersSichern(bool zeigen = true)
    {
        Exception? fehler; OffeneEingaben.Zwischen = true;
        try
        {
            fehler = EingabenLauf(false, false).Fehler;
            if (!_mittenImWort && !InSicherung(FocusManager?.GetFocusedElement())) GetipptesUebernehmen(true); // T-0830: auch Felder, die erst beim Verlassen übernehmen
        }
        finally { OffeneEingaben.Zwischen = false; }
        if (zeigen && (fehler is null || _zurueckgenommen) && !_mittenImWort && !OffeneEingaben.CursorDarin(this)) EingabeZeigen();
    }

    /// <summary>T-0830c: Programme, die jede übernommene Angabe sofort in ihre Datei schreiben (Anlagen-Monitor, Baukasten), legen halb Getipptes von selbst in die Notsicherung. In die Datei kommt es erst mit Enter oder beim Verlassen.</summary>
    bool InSicherung(object? feld) => feld is TextBox { Name.Length: > 0 } t && _liveSlots.Keys.Select(k => _slots[k]).Any(s => s.Page == CurrentView && LiveInputs(s).ContainsKey(t.Name));

    /// <summary>Hat ein Feld beim Übernehmen einen Befehl ausgeführt, die Seite jetzt einmal neu zeichnen (innerhalb eines Befehls macht der es selbst). Der Cursor bleibt, wo er war.</summary>
    void EingabeZeigen()
    {
        if (_befehl > 0 || _eingabeNeu is not { } key) return;
        _eingabeNeu = null; _zurueckgenommen = false; _progErr.Remove(key); if (key != CurrentView) return;
        // T-0830d: Wer gerade tippt, merkt davon nichts: sein Text („“, „3,“) bleibt stehen, auch wenn das Dokument dafür „0“ oder „3“ zeigt
        var m = EingabeMerken(FocusManager?.GetFocusedElement() as Control); var tippt = m is not null && OffeneEingaben.Begonnen(m.Feld);
        _traegt = tippt ? m!.Feld : null; try { Show(key); } finally { _traegt = null; }
        EingabeZurueck(m, tippt);
        if (tippt && OffeneEingaben.Staende.TryGetValue(m!.Feld, out var s)) _ui.Post(() => { if (s.Neu is null && !m.Feld.IsAttachedToVisualTree()) s.Zuletzt?.Invoke(); }, Avalonia.Threading.DispatcherPriority.Background); // das Feld gibt es auf der neuen Seite nicht mehr
    }
    TextBox? _traegt; bool _zurueckgenommen;
    internal bool Traegt(TextBox t) => _traegt == t;
    /// <summary>Eine abgelehnte Eingabe ist wieder aus dem Dokument genommen: Die Fläche zeigt noch den Zwischenstand.</summary>
    internal void EingabeZurueckgenommen() { if (!Programs.ContainsKey(CurrentView)) return; _zurueckgenommen = true; _eingabeNeu ??= CurrentView; }

    /// <summary>Der Cursor verlässt ein Feld: übernehmen. Neu gezeichnet wird erst nach dem Klick, der ihn weggeholt hat – sonst ginge der ins Leere. Passt der Text nicht: Meldung, und der Text bleibt zum Verbessern stehen.</summary>
    void EingabeVerlassen(TextBox feld, Action uebernehmen)
    {
        var key = CurrentView; Exception? fehler = null; _eingabeLauf++;
        try { OffeneEingaben.Schreiben(feld, uebernehmen, this); } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { fehler = e; } finally { _eingabeLauf--; }
        var zurueck = fehler is not null && _zurueckgenommen; _zurueckgenommen = false; if (zurueck && _eingabeLauf == 0) _eingabeNeu = null; // gezeichnet wird gleich zusammen mit der Meldung
        if (fehler is not null) _eingabeFrisch = feld; else OffeneEingaben.Bestaetigt(feld);
        if (_eingabeLauf > 0 || _befehl > 0) return; // der laufende Befehl meldet und zeichnet selbst
        if (fehler is null && _eingabeNeu is null && _gemeldet is { } g && g.Key == key && g.Feld.Name == feld.Name && _progErr.ContainsKey(key)) { _gemeldet = null; _eingabeNeu = key; } // T-0830d: verbessert, auch auf den alten Wert zurück: die Meldung dazu verschwindet
        if (fehler is null) { if (_eingabeNeu is not null) NachKlick(EingabeZeigen); return; }
        if (!Programs.ContainsKey(key)) { Toast(Trendo.Core.FriendlyError.From(fehler).Sentence); return; } // T-0830: Seiten außerhalb der Hülle haben keine Meldungszeile; der Text bleibt im Feld
        NachKlick(() =>
        {
            if (!feld.IsAttachedToVisualTree() || CurrentView != key || !zurueck && _progErr.TryGetValue(key, out var da) && da.Error.Sentence == Trendo.Core.FriendlyError.From(fehler).Sentence) return; // schon gemeldet
            var m = EingabeMerken(FocusManager?.GetFocusedElement() as Control); _gemeldet = EingabeMerken(feld); _eingabeFrisch = null; _nurMelden = true; try { ProgramRun(key, () => ExceptionDispatchInfo.Throw(fehler)); } finally { _nurMelden = false; } EingabeZurueck(m, false); // wer woanders weiterschreibt, behält dort den Cursor
        });
    }

    /// <summary>Ein Feld wird mit noch nicht übernommenem Text abgelöst (die Seite wechselt, ohne dass es den Cursor verloren hat). Passt er nicht: Meldung merken und, wenn dasselbe Dokument sichtbar bleibt, den Text ins neue Feld stellen.</summary>
    void EingabeAbloesen(TextBox feld, string? dokument, bool fokus, Action uebernehmen)
    {
        var key = CurrentView; var m = new EingabeStand(feld, feld.Text ?? "", feld.CaretIndex, feld.SelectionStart, feld.SelectionEnd, fokus, key, dokument);
        var tun = uebernehmen; uebernehmen = () => OffeneEingaben.Schreiben(feld, tun, this);
        if (_eingabeLauf > 0) { try { uebernehmen(); } catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { } return; }
        _abloesen = true; _eingabeSchlecht = null; bool schlecht; _abloesenDok = ProgramActive(key)?.Id == dokument ? null : ProgramDocs(key).FirstOrDefault(x => x.Id == dokument)?.Title;
        try { uebernehmen(); }
        catch (Exception e) when (OffeneEingaben.AlsMeldung(e)) { if (!_eingabeSchlechtAbgeloest) Toast(Trendo.Core.FriendlyError.From(e).Sentence); } // Seiten außerhalb der Hülle; in der Hülle steht die Meldung schon
        finally { _abloesen = false; _abloesenDok = null; schlecht = _eingabeSchlechtAbgeloest; _eingabeSchlechtAbgeloest = false; }
        if (schlecht) { _zurueckOffen++; _ui.Post(() => { _zurueckOffen--; EingabeZurueck(m, true); }); }
    }
    bool _eingabeSchlechtAbgeloest; string? _abloesenDok;

    /// <summary>T-0830: Die Meldung gehört zu einem Dokument, das gleich nicht mehr vorn ist: Sie nennt es beim Namen.</summary>
    static Trendo.Core.FriendlyError FehlerIn(Trendo.Core.FriendlyError f, string titel) => f.Sentence.StartsWith("In „", StringComparison.Ordinal) ? f : f with { Sentence = $"In „{titel}“ wurde eine Angabe nicht übernommen: {f.Sentence}" };
    void ReiterWechsel(string key, int index)
    {
        EingabenFuersSichern();
        if (index != _progActive.GetValueOrDefault(key) && ProgramActive(key) is { } alt && _progErr.TryGetValue(key, out var e) && _progMsg.GetValueOrDefault(key) == e.Error.Sentence) { var f = FehlerIn(e.Error, alt.Title); _progErr[key] = (f, null); _progMsg[key] = f.Sentence; }
        _progActive[key] = index; Show(key);
    }

    /// <summary>Dokument schließen. Passt eine offene Eingabe nicht, kommt erst eine Rückfrage; die zweite Aufforderung schließt ohne sie.</summary>
    void ProgramZu(string key, ProgramDocument d)
    {
        void Zu() { EingabenUebernehmen(true, true); ProgramKeep(key, d); ProgramClose(key, ProgramDocs(key).IndexOf(d)); }
        void Trotzdem() => EingabeOhne(() => ProgramRun(key, Zu));
        if (_eingabeFrage.TryGetValue(key, out var f) && f.Was == d.Id) { if (AntwortGilt()) Trotzdem(); } else ProgramLauf(key, Zu, (d.Id, Trotzdem));
    }

    /// <summary>Übernehmen, was inzwischen passt, den Rest verwerfen, dann weiter.</summary>
    void EingabeOhne(Action weiter)
    {
        foreach (var (k, f) in _eingabeFrage) MeldungWeg(k, f.Satz); // T-0829f5: die Frage ist beantwortet
        _eingabeFrage.Clear(); _ = EingabenLauf(true, true); OffeneEingaben.Verwerfen(this); _eingabeAus = true;
        try { weiter(); } finally { _eingabeAus = false; }
    }

    /// <summary>Karte zur Rückfrage. Die Knöpfe nehmen den Cursor nicht aus dem Feld, sonst wirkte schon das Drücken wie „verlassen“; mit der Tastatur schließt dieselbe Taste noch einmal.</summary>
    Control? EingabeKarte(string key, Func<string, string, Control[], Control> karte)
    {
        if (!_eingabeFrage.TryGetValue(key, out var f)) return null;
        Button K(string name, string text, Action tun, bool haupt) { var b = new Button { Name = name, Content = text, Focusable = false, Padding = new Thickness(12, 4), Margin = new Thickness(0, 0, 6, 4) }; if (haupt) { b.Background = Accent; b.Foreground = OnAccent; } b.Click += (_, _) => { if (haupt || AntwortGilt()) tun(); }; return b; }
        return karte("prog-eingabe", f.Was == "umbau" ? $"{f.Satz} Der Text steht noch im Feld. Für diese Wahl baut Trendo die Oberfläche neu auf; dabei ginge er verloren, alles andere wird gesichert. Dieselbe Wahl noch einmal geht ohne ihn weiter." : $"{f.Satz} Wenn du jetzt schließt, geht diese eine Angabe verloren; alles andere wird gesichert. {(f.Was is "fenster" or "programmfenster" ? "Noch einmal Schließen" : "Noch einmal Strg+W")} schließt trotzdem.",
            [K("prog-eingabe-bleiben", "Text verbessern", () => { _eingabeFrage.Remove(key); var m = f.Feld is { } x ? EingabeMerken(ActivePageRoot?.GetLogicalDescendants().OfType<TextBox>().FirstOrDefault(t => t.Name == x.Feld.Name)) : null; OffeneEingaben.Verwerfen(this); Show(key); EingabeZurueck(m is null ? null : m with { Fokus = true }, true); }, true),
             K("prog-eingabe-zu", f.Was == "umbau" ? "Ohne diesen Text weiter" : "Trotzdem schließen", f.Weiter, false)]);
    }

    /// <summary>Trendo wird geschlossen: offene Eingaben übernehmen. <c>true</c> = noch nicht schließen, eine Angabe passt nicht und die Person wurde noch nicht gefragt. Windows und das Programm selbst hält das nie auf.</summary>
    internal bool EingabeVorSchliessen(WindowCloseReason grund, bool programm)
    {
        var (feld, fehler) = EingabenLauf(false, true); _eingabeNeu = null; var key = CurrentView;
        foreach (var k in _liveSlots.Keys) if (_slots[k].Page == key) LiveSync(_slots[k]); // T-0830c: eben übernommen und in der Datei – die Notsicherung dieser Eingabe entfällt, sonst böte der nächste Start sie noch einmal an
        if (fehler is null || programm || grund is WindowCloseReason.OSShutdown or WindowCloseReason.ApplicationShutdown || !Programs.ContainsKey(key) || !MayClose(programm) || _eingabeFrage.TryGetValue(key, out var f) && f.Was == "fenster" && AntwortGilt()) return false;
        ProgramAutosaveAll(); var satz = Trendo.Core.FriendlyError.From(fehler).Sentence;
        _eingabeFrage[key] = ("fenster", satz, () => EingabeOhne(Close), feld); FrageGestellt(); Show(key); EingabeZurueck(feld, true);
        return true;
    }
    protected override void OnClosing(WindowClosingEventArgs e) { if (!e.Cancel && SchliessenHaelt(e.CloseReason, e.IsProgrammatic)) { e.Cancel = true; return; } base.OnClosing(e); }

    /// <summary>Geändert, ohne die Seite neu zu zeichnen: Speicherstand anzeigen und bald von selbst speichern.</summary>
    void ProgramGeaendert(string key, ProgramDocument d)
    {
        if (!d.Dirty) return;
        if (CurrentView == key && ProgramActive(key) == d && ActivePageRoot is { } root) PaintSaveState(root, key, d);
        ProgramSaveSoon();
    }

    // Der erste Klick nach dem Schreiben: Das Drücken der Maus schließt das Feld. Würde dabei der gedrückte Knopf neu gebaut, ginge der Klick ins Leere – deshalb erst nach dem Loslassen neu bauen.
    bool _zeigerUnten, _klickAbgelehnt; EingabeStand? _klickFeld; Action? _nachKlick;
    void InitEingaben()
    {
        InitAntworten();
        AddHandler(KeyDownEvent, (_, e) => { _taste = true; _enter = e.Key == Key.Enter; _letzteTaste = Environment.TickCount64; _ui.Post(() => _taste = _enter = false, Avalonia.Threading.DispatcherPriority.Send); }, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, (_, _) => _taste = _enter = false, RoutingStrategies.Bubble, true);
        // T-0830: Was die Person selbst hineinzieht, eintippt oder einfügt, darf im Netz liegen; nur Pfade aus fremden Dokumenten nicht
        AddHandler(DragDrop.DropEvent, (_, e) => { foreach (var f in e.DataTransfer.TryGetFiles() ?? []) Trendo.Core.Buero.Fremdpfad.Vertrauen(Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(f)); }, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Enter && e.Source is TextBox t) { OffeneEingaben.Gewaehlt(t); OffeneEingaben.Vorher(t); } }, RoutingStrategies.Tunnel, true);
        AddHandler(KeyDownEvent, (_, e) => { if (e.Key == Key.Enter && e.Source is TextBox t) OffeneEingaben.Nachher(t); }, RoutingStrategies.Bubble, true);
        AddHandler(LostFocusEvent, (_, e) => { if (e.Source is TextBox t) OffeneEingaben.Nachher(t); }, RoutingStrategies.Bubble, true);
        // Speichern, Drucken, Öffnen, Neu und Schließen per Taste auf Seiten außerhalb der Hülle (Briefe, CAD, Tabelle, Präsentation …): erst das Getippte
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Alt) || e.Key is not (Key.S or Key.P or Key.O or Key.N or Key.W or Key.E) || Programs.ContainsKey(CurrentView)) return;
            var fehler = EingabenLauf(false, false).Fehler ?? GetipptesUebernehmen(true).Fehler;
            if (fehler is not null) { e.Handled = true; Toast(Trendo.Core.FriendlyError.From(fehler).Sentence); }
            else if (_eingabeNeu is not null) _ui.Post(() => { if (!OffeneEingaben.CursorDarin(this)) EingabeZeigen(); });
        }, RoutingStrategies.Tunnel, true);
        AddHandler(LostFocusEvent, (_, _) => { if (_eingabeNeu is not null && _eingabeLauf == 0 && _befehl == 0 && _zeigt == 0) NachKlick(EingabeZeigen); }, RoutingStrategies.Bubble, true);
        AddHandler(TextInputEvent, (_, _) => _letzteTaste = Environment.TickCount64, RoutingStrategies.Tunnel, true);
        AddHandler(PointerPressedEvent, (_, _) => { _zeigerUnten = true; _klickAbgelehnt = false; _klickFeld = FocusManager?.GetFocusedElement() is TextBox t ? EingabeMerken(t) : null; }, RoutingStrategies.Tunnel, true);
        AddHandler(PointerReleasedEvent, (_, _) =>
        {
            _zeigerUnten = false; if (_nachKlick is not { } a) return;
            _nachKlick = null; UiThread.Post(a);
        }, RoutingStrategies.Tunnel, true);
    }

    /// <summary>Sofort ausführen; ist gerade eine Maustaste gedrückt, erst nach dem Klick (nur der letzte Auftrag zählt).</summary>
    void NachKlick(Action a) { if (_zeigerUnten) _nachKlick = a; else a(); }

    static readonly ConditionalWeakTable<TextBox, Action<string>> BueroAnzeigen = [];
    /// <summary>Anzeige eines <see cref="BueroBox"/>-Felds nachziehen, wenn derselbe Wert woanders geändert wurde – zählt nicht als Eingabe.</summary>
    static void BueroSetzen(TextBox t, string wert) { if (!t.IsFocused && BueroAnzeigen.TryGetValue(t, out var f)) f(wert); }
}
