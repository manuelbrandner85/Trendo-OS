using Avalonia.Threading;
using Trendo.App;

namespace Trendo.App.Tests;

/// <summary>T-0817 (Testtempo): Hilfe für Tests, die nacheinander sehr viele Seiten öffnen (Rundgänge über alle Seiten).
/// Gemessen: Jede Seite öffnet ein eigenes Schreibtisch-Fenster, und Trendo schließt absichtlich keines still (WindowManager). Nach 180 Seiten
/// lagen 36 000 Elemente im Baum (vorher 850) und 660 MB im Speicher; dieselbe Seite „tabelle“ brauchte am Ende 6,1 s statt 0,17 s
/// (Aufbau + Layout aller offenen Fenster). Ein Rundgang wurde so quadratisch langsam (184 Seiten: 632 s).
/// <see cref="Zeige"/> schließt vor jeder Seite die Fenster der vorigen Seiten über denselben Weg wie das ×-Feld (<see cref="MainWindow.CloseWindow"/>)
/// und öffnet dann die Seite wie bisher mit <see cref="MainWindow.Show"/> – die Seite wird genauso gebaut wie in einem frisch gestarteten Trendo
/// (Zustand im Hauptfenster bleibt, nur die Fenster der anderen Seiten sind zu). Was der jeweilige Test danach prüft, bleibt unverändert.</summary>
public static class Rundgang
{
    /// <summary>Alle Schreibtisch-Fenster schließen (wie ×), danach Aufräumarbeit des Oberflächen-Threads abarbeiten.</summary>
    public static void FensterSchliessen(MainWindow w)
    {
        foreach (var id in w.Windows.TaskOrder.Select(x => x.Id).ToList()) w.CloseWindow(id);
        Dispatcher.UIThread.RunJobs();
    }

    /// <summary>Fenster der vorigen Seiten schließen, dann <paramref name="key"/> wie bisher öffnen.</summary>
    public static void Zeige(MainWindow w, string key)
    {
        FensterSchliessen(w);
        w.Show(key);
    }
}
