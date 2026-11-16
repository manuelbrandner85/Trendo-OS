using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Trendo.Core;

namespace Trendo.App;

/// <summary>B4 (T-0706): Freigaben in den Kern. Eine Wirkung mit Folgen (installieren, laden, Programm starten, Daten nach außen geben …)
/// läuft nur so: Anfrage im <see cref="ApprovalGate"/> → eigene Rückfrage an die Person (was genau passiert, „Abbrechen“ vorbelegt) →
/// Freigabe durch die angemeldete Person (<see cref="CurrentPrincipal"/>, Rollenprüfung im Kern) → Ausführung über den Kern-Dienst mit
/// genau dieser Freigabe (<c>ApprovalGate.Execute</c>, einmalig, im Protokoll). Ein Klick auf den Aktionsknopf allein führt nichts aus.</summary>
public partial class MainWindow
{
    /// <summary>Was Trendo gleich tun will – Inhalt der Rückfrage. Action/Target binden die Freigabe im Kern.</summary>
    public sealed record Wirkung(string Action, string Target, string Title, string Text, string YesLabel, string? Preview = null);

    /// <summary>Tests: ersetzt den Rückfrage-Dialog (die Antwort der Person). Ohne ausdrückliches Ja (false) wird nichts ausgeführt.</summary>
    public Func<Wirkung, Task<bool>>? FreigabeConfirm { get; set; }
    /// <summary>Zuletzt gestellte Rückfrage und zugehörige Anfrage (für Tests und Anzeige).</summary>
    public Wirkung? LastWirkung { get; private set; }
    public ApprovalRequest? LastFreigabe { get; private set; }

    /// <summary>B4: die angemeldete Person mit ihrer Rolle aus dem Profil. Kinderprofil = Rolle Benutzer – der Kern lehnt dessen Freigaben ab.</summary>
    public Principal CurrentPrincipal => Principal.ForProfile(_settings.Child);
    /// <summary>Darf die angemeldete Person Wirkungen freigeben? (Anzeige; durchgesetzt wird es im Kern.)</summary>
    public bool CanApprove => Rbac.Has(CurrentPrincipal, Permission.ApproveAction);

    /// <summary>Hinweis, wenn ein Kinderprofil etwas freigeben müsste.</summary>
    public const string NurErwachsene = "Frag einen Erwachsenen – das geht nur in einem Erwachsenen-Profil. Es wurde nichts geändert.";

    /// <summary>Anfrage anlegen, Person fragen, bei Ja freigeben. Gibt die Id der erteilten Freigabe zurück, sonst null (nichts passiert).</summary>
    internal Task<string?> FreigabeAsync(Wirkung w) =>
        FreigabeAsync(w, () => _core.Approvals.Request(CurrentPrincipal, w.Action, w.Title, w.Target, preview: w.Preview));

    /// <summary>Wie oben, aber die Anfrage legt ein Kern-Dienst an (z. B. ein Ablauf mit Probelauf als Vorschau).</summary>
    internal async Task<string?> FreigabeAsync(Wirkung w, Func<ApprovalRequest> request)
    {
        LastWirkung = w;
        ApprovalRequest r;
        try { r = request(); }
        catch (UnauthorizedAccessException) { Toast(NurErwachsene); return null; }
        LastFreigabe = r;
        if (!CanApprove)
        {
            // Kinderprofil: gar nicht erst fragen – der Kern würde die Freigabe ohnehin ablehnen
            Zurueckziehen(r.Id);
            _core.Audit.Append(CurrentPrincipal.Name, "freigabe.nicht.erlaubt", $"{w.Action} {w.Target}");
            Toast(NurErwachsene); return null;
        }
        bool yes;
        try { yes = await (FreigabeConfirm ?? FreigabeDialog)(w); }
        catch (Exception ex) when (ex is InvalidOperationException or OperationCanceledException) { yes = false; }
        if (!yes)
        {
            try { _core.Approvals.Deny(r.Id, CurrentPrincipal); } // „Abbrechen“ der Person = Ablehnung im Protokoll
            catch (ApprovalException) { } // Not-Stopp o. Ä. hat sie schon verworfen
            _core.Audit.Append(CurrentPrincipal.Name, "freigabe.nein", $"{w.Action} {w.Target}");
            return null;
        }
        return FreigabeErteilen(r.Id) ? r.Id : null;
    }

    /// <summary>„Ja“ auf eine sichtbare Rückfrage-Karte der Seite selbst (die Karte nennt die Wirkung und bietet „Später“/„Abbrechen“).
    /// Nur aus dem Ja-Knopf einer solchen Karte aufrufen – Aktionsknöpfe ohne eigene Rückfrage nehmen <see cref="FreigabeAsync(Wirkung)"/>.
    /// Die erlaubten Aufrufer stehen im Architekturtest (FreigabenKernTests).</summary>
    internal string? FreigabeAusRueckfrage(Wirkung w)
    {
        LastWirkung = w;
        ApprovalRequest r;
        try { r = _core.Approvals.Request(CurrentPrincipal, w.Action, w.Title, w.Target, preview: w.Preview); }
        catch (UnauthorizedAccessException) { Toast(NurErwachsene); return null; }
        LastFreigabe = r;
        return FreigabeErteilen(r.Id) ? r.Id : null;
    }

    /// <summary>Dauerfreigabe, die die Person selbst als Einstellung gesetzt hat (z. B. „Freie Modelle automatisch laden“). Gilt nur in einem
    /// Erwachsenen-Profil; ein Kinderprofil lädt nichts automatisch (Kern lehnt ab, Anfrage wird zurückgezogen). Steht im Protokoll.</summary>
    internal bool FreigabeAusEinstellung(string id, string setting)
    {
        if (!CanApprove) { Zurueckziehen(id); return false; }
        try { _core.Approvals.Approve(id, CurrentPrincipal); }
        catch (Exception ex) when (ex is ApprovalException or UnauthorizedAccessException) { return false; }
        _core.Audit.Append(CurrentPrincipal.Name, "freigabe.einstellung", $"{id} {setting}");
        return true;
    }

    /// <summary>Offene Anfrage zurückziehen (Kinderprofil, das selbst angefragt hat). Fremde Anfragen bleiben offen und verfallen nach Ablauf.</summary>
    void Zurueckziehen(string id)
    {
        try { _core.Approvals.Withdraw(id, CurrentPrincipal); }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Freigabe einer offenen Anfrage durch die angemeldete Person – nur aus einem eigenen Entscheidungsschritt aufrufen
    /// (Rückfrage, Seite „Freigaben“, zweiter Knopf nach „anfragen“). Kinderprofil oder Not-Stopp: false, nichts freigegeben.</summary>
    internal bool FreigabeErteilen(string id)
    {
        try { _core.Approvals.Approve(id, CurrentPrincipal); return true; }
        catch (UnauthorizedAccessException)
        {
            Zurueckziehen(id); // Anfrage nicht offen liegen lassen
            Toast(NurErwachsene); return false;
        }
        catch (ApprovalException ex) { Toast(ex.Message); return false; }
    }

    /// <summary>Rückfrage in einem eigenen Fenster wie beim App-Center: „Abbrechen“ ist vorbelegt, Esc und Schließen lehnen ab.</summary>
    async Task<bool> FreigabeDialog(Wirkung w)
    {
        var dlg = new Window { Title = w.Title, Width = 480, SizeToContent = SizeToContent.Height, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var yes = new Button { Name = "freigabe-ja", Content = w.YesLabel, Background = Accent };
        var no = new Button { Name = "freigabe-nein", Content = "Abbrechen", IsDefault = true, IsCancel = true };
        yes.Click += (_, _) => dlg.Close(true);
        no.Click += (_, _) => dlg.Close(false);
        dlg.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Escape) { e.Handled = true; dlg.Close(false); } };
        var body = new StackPanel { Margin = new Thickness(16), Spacing = 10, Children = {
            new TextBlock { Text = w.Title, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap },
            new TextBlock { Name = "freigabe-text", Text = w.Text, TextWrapping = TextWrapping.Wrap } } };
        if (w.Preview is { Length: > 0 } pv)
            body.Children.Add(new SelectableTextBlock { Name = "freigabe-vorschau", Text = pv.Length > 1500 ? pv[..1500] + " …" : pv, FontSize = 11, TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { no, yes } });
        dlg.Content = body;
        dlg.Opened += (_, _) => no.Focus();
        return await dlg.ShowDialog<bool>(this);
    }

    /// <summary>Aktionsname für „KI-Modell laden“.</summary>
    public const string KiPullAction = "ki.pull";

    /// <summary>Rückfrage-Text für „KI-Modell laden“ (Größe, Lizenz, Herkunft).</summary>
    internal static Wirkung KiPullWirkung(string target, string name, double sizeGb, string license) => new(KiPullAction, target, $"KI „{name}“ laden?",
        $"KI-Modell: {name}\nGröße: etwa {sizeGb:0.0} GB\nLizenz: {license}\nWoher: offizielle Quelle, Prüfsumme wird kontrolliert.\n\nTrendo lädt das Modell auf diesen PC. Entfernen kannst du es jederzeit in der KI-Bibliothek.", "Laden");

    /// <summary>Rückfrage-Text für „Zusatzprogramm einrichten“ aus dem Katalog (Name, Lizenz, Größe, Herkunft).</summary>
    internal static Wirkung InstallWirkung(Component c, string wozu) => new(DependencyManager.InstallAction, c.Id, $"„{c.Name}“ einrichten?",
        $"Programm: {c.Name}\nWofür: {wozu}\nLizenz: {c.License}{(c.ApproxMb > 0 ? $"\nGröße: etwa {c.ApproxMb} MB" : "")}\nWoher: offizielle Quelle, Prüfsumme wird kontrolliert.\n\nTrendo lädt das Programm und richtet es auf diesem PC ein.", "Einrichten");

    /// <summary>Wie <see cref="InstallMitFreigabe"/>, aber mit der Fortschrittsanzeige der Komponenten-Seite (InstallOne). null = abgelehnt.</summary>
    internal async Task<bool?> InstallOneMitFreigabe(Component c, string wozu, bool refresh = true) =>
        await FreigabeAsync(InstallWirkung(c, wozu)) is { } id ? await InstallOne(c, refresh, id) : null;

    /// <summary>Zusatzprogramm nach eigener Rückfrage einrichten – Ausführung nur über den Kern mit genau dieser Freigabe.
    /// null = abgelehnt bzw. nicht erlaubt (nichts geändert); sonst Ergebnis der Installation.</summary>
    internal async Task<bool?> InstallMitFreigabe(Component c, string wozu, Action? starting = null, Action<string>? progress = null)
    {
        if (await FreigabeAsync(InstallWirkung(c, wozu)) is not { } id) return null;
        if (!_deps.HasConsent) _deps.GiveConsent(CurrentPrincipal);
        starting?.Invoke();
        if (_opt.Isolated) { _core.Approvals.Execute(id, DependencyManager.InstallAction, c.Id, () => false); return false; } // Testmodus: Freigabe einlösen, nichts installieren
        return await Task.Run(() => _deps.InstallApprovedAsync(_core.Approvals, id, CurrentPrincipal, c, progress));
    }
}
