using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Trendo.Core.Programs;
using Trendo.Core.Wissen;

namespace Trendo.App;

/// <summary>T-0829c2: Gemeinsames von Mathe-Helfer und Naturwissenschaft – Meldungen je Dokument, Schutz gekürzt gezeigter Texte, mehrdeutiger Punkt in Zahlen, beschädigte Einträge.</summary>
public partial class MainWindow
{
    // ---------- Meldungen gehören zu ihrem Dokument ----------
    /// <summary>Letzte Meldung je Dokument. Die Hülle hat nur EINE Meldung je Programm; hier steht, zu welchem Dokument sie gehört.</summary>
    readonly Dictionary<string, string> _dokMeldung = [];
    /// <summary>Was die Hülle zuletzt zeigte und in welchem Dokument das war.</summary>
    readonly Dictionary<string, (string Doc, string Text)> _dokGezeigt = [];

    /// <summary>Meldung zu einem Dokument. Ist es gerade nicht offen gewählt, erscheint sie erst, wenn man es wieder wählt; zu einem geschlossenen Dokument erscheint nichts.</summary>
    void Melde(string key, ProgramDocument d, string text)
    {
        if (!ProgramDocs(key).Contains(d)) return;
        _dokMeldung[d.Id] = text; if (ProgramActive(key) != d) return;
        _progMsg[key] = text; _progErr.Remove(key); _dokGezeigt[key] = (d.Id, text);
    }

    /// <summary>Beim Aufbau der Arbeitsfläche und nach dem Schließen: Steht in der Kopfzeile noch die Meldung eines anderen Dokuments, wird sie durch die eigene (oder keine) ersetzt.</summary>
    void MeldungPruefen(string key, ProgramDocument? d)
    {
        var jetzt = _progMsg.GetValueOrDefault(key) ?? ""; var bekannt = _dokGezeigt.TryGetValue(key, out var alt);
        if (bekannt && alt.Doc != d?.Id && ReferenceEquals(alt.Text, jetzt) && jetzt.Length > 0)
        {
            var neu = d is null ? "" : _dokMeldung.GetValueOrDefault(d.Id, ""); if (neu.Length == 0) _progMsg.Remove(key); else _progMsg[key] = neu;
            _progErr.Remove(key); if (d is null) _dokGezeigt.Remove(key); else _dokGezeigt[key] = (d.Id, neu);
            _ui.Post(() => { if (CurrentView == key) Show(key); }); return; // die Kopfzeile wird von der Hülle gebaut: noch vor dem nächsten Bild neu
        }
        if (d is null) return;
        if (jetzt.Length == 0) _dokMeldung.Remove(d.Id); else _dokMeldung[d.Id] = jetzt;
        _dokGezeigt[key] = (d.Id, jetzt);
    }

    /// <summary>Nach dem Schließen des letzten Dokuments baut niemand mehr die Arbeitsfläche – dann räumt das Ablösen die Meldung weg.</summary>
    void MeldungBeimAbloesen(string key, Control flaeche) => flaeche.DetachedFromVisualTree += (_, _) => _ui.Post(() => { if (ProgramActive(key) is null) MeldungPruefen(key, null); });

    // ---------- Gekürzt gezeigte Texte ----------
    /// <summary>Höchstens so lange Texte lassen sich auf Wunsch ganz in ein Feld laden; darüber hielte allein das Anzeigen die Oberfläche an.</summary>
    const int FeldGanzMax = 50_000;

    /// <summary>Text in ein Feld setzen. Ist er länger, als das Feld fasst, zeigt es den Anfang und ist gesperrt, bis die Person ausdrücklich den ganzen Text lädt oder neu schreibt –
    /// ein getipptes Zeichen kann den nicht gezeigten Rest so nie verwerfen.</summary>
    /// <param name="vorNeu">Für Felder, deren Eingabe sonst kein eigener Rückgängig-Schritt ist: legt vor dem Leeren einen an, damit der alte Text zurückgeholt werden kann.</param>
    static void FeldFuellen(TextBox t, string text, bool nurLesen, Action? vorNeu = null)
    {
        var max = t.MaxLength; t.IsReadOnly = nurLesen;
        if (text.Length <= max) { t.Text = text; return; }
        t.Text = text[..max]; t.IsReadOnly = true; t.Classes.Add("gekuerzt"); ToolTip.SetTip(t, $"Gezeigt ist der Anfang. Der ganze Text hat {text.Length:#,##0} Zeichen und bleibt vollständig gespeichert." + (nurLesen ? "" : text.Length <= FeldGanzMax ? " Der Stift rechts lädt ihn ganz." : " Der Stift rechts leert das Feld für einen neuen Text."));
        if (nurLesen) return; var ganz = text.Length <= FeldGanzMax; var was = ganz ? "Gekürzt gezeigt: ganz bearbeiten" : "Gekürzt gezeigt: neu schreiben";
        var b = new Button { Name = t.Name + "-ganz", Content = "✎", FontSize = 13, Width = 26, Height = 24, MinWidth = 0, MinHeight = 0, Padding = new Thickness(0), Margin = new Thickness(2), VerticalAlignment = VerticalAlignment.Top, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center }; // T-0829c3: nur so breit wie ein Zeichen, damit auch schmale Felder lesbar bleiben
        ToolTip.SetTip(b, was + ". " + (ganz ? "Lädt den ganzen Text in das Feld." : "Der Text ist zu lang für das Feld. Leert das Feld für einen neuen Text; Rückgängig (Strg+Z) holt den bisherigen zurück.")); AutomationProperties.SetName(b, was + " – " + (AutomationProperties.GetName(t) ?? t.PlaceholderText ?? "Text"));
        b.Click += (_, _) =>
        {
            if (!ganz) { vorNeu?.Invoke(); StrgZWeiter(t); } t.Classes.Remove("gekuerzt"); ToolTip.SetTip(t, null); t.InnerRightContent = null; t.IsReadOnly = false; t.MaxLength = ganz ? Math.Max(max, text.Length) : max; t.Text = ganz ? text : ""; t.Focus(); t.CaretIndex = t.Text.Length;
        };
        t.InnerRightContent = b;
    }

    /// <summary>T-0829c3: Ein Textfeld verbraucht Strg+Z auch dann, wenn es selbst nichts mehr zurückzunehmen hat. Nach „neu schreiben“ geht der Tastendruck dann an das Programm, das den bisherigen Text zurückholt.</summary>
    static void StrgZWeiter(TextBox t)
    {
        t.IsUndoEnabled = false; t.IsUndoEnabled = true; // der gekürzte Anfang soll nicht als eigene Eingabe zurückkommen
        t.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.Z || e.KeyModifiers != KeyModifiers.Control || t.CanUndo && !string.IsNullOrEmpty(t.Text) || t.Parent is not Interactive hoeher) return;
            e.Handled = true; hoeher.RaiseEvent(new KeyEventArgs { RoutedEvent = KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control, Source = hoeher });
        }, RoutingStrategies.Tunnel);
    }

    /// <summary>T-0829c3: Ruft <paramref name="tun"/> jedes Mal, wenn der gerade angelegte Schritt zurückgenommen (wahr) oder wiederholt (falsch) wird.</summary>
    static void BeimZuruecknehmen(ProgramDocument d, Action<bool> tun)
    {
        var nr = d.TopStep; d.Stepped += (_, s) => { if (s.From != nr) return; nr = s.To; tun(s.Undo); };
    }

    // ---------- Mehrdeutiger Punkt („1.000“) ----------
    /// <summary>Sagt, wie ein Punkt in einer Zahl gelesen wurde, und bietet die andere Lesart mit einem Klick an. Unsichtbar, wenn nichts mehrdeutig ist.</summary>
    sealed class Lesart : StackPanel
    {
        readonly TextBlock _satz; readonly Button _knopf; readonly Func<string> _text;
        public Lesart(string name, string key, MainWindow w, Func<string> text, Action<string>? setzen)
        {
            Name = name; Spacing = 4; _text = text; _satz = P("", MhWarn, 12); _satz.Name = name + "-satz";
            _knopf = new Button { Name = name + "-knopf", FontSize = 12, Padding = new Thickness(10, 3), HorizontalAlignment = HorizontalAlignment.Left };
            _knopf.Click += (_, _) => w.ProgramRun(key, () => setzen!(Schreibweise.AlsTausend(_text()))); Children.Add(_satz); if (setzen is not null) Children.Add(_knopf); Neu();
        }
        public void Neu() { var t = _text(); _satz.Text = Schreibweise.Satz(t); _knopf.Content = Schreibweise.Knopf(t); IsVisible = _satz.Text.Length > 0; }
    }

    // ---------- Beschädigte Einträge ----------
    const string EintragDefekt = "In der Datei steht hier nichts Lesbares. Er bleibt unverändert gespeichert, bis du ihn löschst.";
    static bool Defekt(JsonNode? n) => n is not JsonObject;
}
