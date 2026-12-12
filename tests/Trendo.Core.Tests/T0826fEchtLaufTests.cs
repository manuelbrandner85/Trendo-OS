using System.Diagnostics;
using Xunit;

namespace Trendo.Core.Tests;

/// <summary>T-0826f: <see cref="EchtLauf"/> – Zeitgrenze nach Arbeit statt nach Uhr. Ein hängendes Programm wird erkannt und beendet, ein
/// arbeitendes läuft weiter, die Obergrenze greift, und Unterprozesse bleiben nie liegen.</summary>
public class T0826f_EchtLauf
{
    static string Node() { if (Cli.Find("node") is { } n) return n; Ueberspringen.Weil("Node.js fehlt auf diesem PC."); return ""; }

    [Fact(DisplayName = "T-0826f EchtLauf: Programm tut nichts mehr (wartet ewig) – nach der Ruhezeit beendet, Meldung „keine Arbeit“, rot")]
    public void Idle_process_is_stopped()
    {
        var sw = Stopwatch.StartNew();
        var r = EchtLauf.Run(Node(), ["-e", "console.log('los'); setInterval(() => {}, 1000);"], idle: TimeSpan.FromSeconds(3), max: TimeSpan.FromMinutes(2));
        Assert.False(r.Ok);
        Assert.Contains("keine Arbeit", r.Abbruch);
        Assert.Contains("los", r.Out);
        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(60), $"erst nach {sw.Elapsed} beendet");
    }

    [Fact(DisplayName = "T-0826f EchtLauf: Programm rechnet länger als die Ruhezeit – läuft bis zum Ende weiter und gilt als erfolgreich")]
    public void Working_process_is_not_stopped()
    {
        var r = EchtLauf.Run(Node(), ["-e", "const t = Date.now(); let x = 0; while (Date.now() - t < 6000) x++; console.log('fertig', x > 0);"], idle: TimeSpan.FromSeconds(2), max: TimeSpan.FromMinutes(2));
        Assert.True(r.Ok, r.Text);
        Assert.Contains("fertig true", r.Out);
        Assert.True(r.Dauer > TimeSpan.FromSeconds(5), r.Text);
        Assert.True(r.Rechenzeit > TimeSpan.FromSeconds(3), r.Text); // die Arbeit ist als Rechenzeit sichtbar
    }

    [Fact(DisplayName = "T-0826f EchtLauf: Programm arbeitet ohne Ende – die Obergrenze beendet es, Meldung „Obergrenze“, rot")]
    public void Max_limit_applies()
    {
        var r = EchtLauf.Run(Node(), ["-e", "let x = 0; for (;;) x++;"], idle: TimeSpan.FromSeconds(30), max: TimeSpan.FromSeconds(4));
        Assert.False(r.Ok);
        Assert.Contains("Obergrenze", r.Abbruch);
    }

    [Fact(DisplayName = "T-0826f EchtLauf: Unterprozesse eines beendeten Programms (wie Chrome-Hilfsprozesse) bleiben nicht liegen")]
    public void Children_are_cleaned_up()
    {
        var node = Node();
        var r = EchtLauf.Run(node, ["-e", "const c = require('child_process').spawn(process.execPath, ['-e', 'setInterval(() => {}, 1000)'], { stdio: 'ignore' }); console.log(c.pid); setTimeout(() => process.exit(0), 500);"],
            idle: TimeSpan.FromSeconds(30), max: TimeSpan.FromMinutes(2));
        Assert.True(r.Ok, r.Text);
        var child = int.Parse(r.Out.Trim());
        bool alive;
        try { using var p = Process.GetProcessById(child); alive = !p.HasExited && p.ProcessName.StartsWith("node", StringComparison.OrdinalIgnoreCase); }
        catch (ArgumentException) { alive = false; }
        Assert.False(alive, $"Unterprozess {child} läuft noch");
    }
}
