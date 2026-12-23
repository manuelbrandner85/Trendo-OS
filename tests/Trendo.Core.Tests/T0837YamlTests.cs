using Trendo.Core.Entwickeln.Server;
using Trendo.Core.Haus;
using Xunit;
using YamlDotNet.RepresentationModel;

namespace Trendo.Core.Tests;

/// <summary>T-0837: YamlDotNet vor 18.1.2 stürzte bei einer Liste, die sich selbst als Schlüssel enthält, unabfangbar ab (GHSA-r5w3-c3gf-w53h). Mit der alten Fassung bricht hier der ganze Testlauf ab.</summary>
public class T0837YamlTests
{
    [Theory(DisplayName = "T-0837 Sicherheit: YAML mit sich selbst enthaltendem Schlüssel beendet Trendo nicht – Baustein, Haus und Server")]
    [InlineData("? &a [*a]\n: x\n")] [InlineData("? &a {k: *a}\n: x\n")] [InlineData("services:\n  ? &a [*a]\n  : x\n")]
    public void Selbstbezug(string yaml)
    {
        void Ruhig(Action a) { try { a(); } catch (Exception e) when (e is InvalidDataException or YamlDotNet.Core.YamlException) { } } // ablehnen ist erlaubt, abstürzen nicht
        Ruhig(() => new YamlStream().Load(new StringReader(yaml)));
        Ruhig(() => HeimYaml.Lesen(Heimautomation.Lesen(Heimautomation.Beispiel()), yaml));
        Ruhig(() => ServerCompose.Lesen(yaml));
    }
}
