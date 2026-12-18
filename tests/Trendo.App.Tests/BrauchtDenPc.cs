using Xunit;

namespace Trendo.App.Tests;

/// <summary>T-0831: Tests, die auf dem GitHub-Rechner aus Umgebungsgründen nicht aussagekräftig laufen können (kein echter Bildschirm,
/// geteilte virtuelle CPU, andere Shell des Windows-Servers). Nur dort – erkannt an TRENDO_TESTRECHNER=github-runner, das ausschließlich
/// .github/workflows/tests.yml setzt – meldet der Test „übersprungen“ mit dem Grund „Braucht den PC – …“. Auf dem PC läuft er unverändert
/// mit denselben Grenzen. Die Abschlussübersicht des GitHub-Laufs listet jeden dieser Tests unter „Braucht den PC“.</summary>
public static class BrauchtDenPc
{
    public static bool AufGitHub => Environment.GetEnvironmentVariable("TRENDO_TESTRECHNER") == "github-runner";

    public static void Wenn(string grund)
    {
        if (AufGitHub) Assert.Skip("Braucht den PC – " + grund);
    }
}
