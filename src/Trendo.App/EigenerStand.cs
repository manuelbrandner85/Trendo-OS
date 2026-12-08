using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;

namespace Trendo.App;

/// <summary>T-0825b: Welche Projektstände in diesem Programmlauf in Trendo entstanden sind oder von der Person freigegeben wurden. Nur die darf Claude bauen und starten.
/// Alles von der Platte (geöffnet, wiederhergestellt, nach einem Neustart) ist fremd, bis die Person zustimmt. Der Fingerabdruck deckt den ganzen Plan ab, nichts wird weggelassen.</summary>
public sealed class EigenerStand
{
    readonly HashSet<string> _bekannt = [];
    public static string Von(JsonObject plan) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(plan.ToJsonString())));
    public bool Kennt(string stand) { lock (_bekannt) return _bekannt.Contains(stand); }
    public void Merke(string stand) { lock (_bekannt) _bekannt.Add(stand); }
    /// <summary>Eine in Trendo gemachte Änderung bleibt eigen, wenn der Stand davor eigen war.</summary>
    public void Weiter(JsonObject vorher, JsonObject nachher) { if (Kennt(Von(vorher))) Merke(Von(nachher)); }
}
