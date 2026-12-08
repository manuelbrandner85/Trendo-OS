using Trendo.Core;
using Trendo.Core.Entwickeln.Server;

namespace Trendo.Core.Tests;

/// <summary>Ersatz für Docker: ein Node-Skript mit den Ausgabeformen von Docker Compose. Auf dem Entwicklungsrechner gibt es kein Docker.</summary>
public static class DockerErsatz
{
    const string Skript = """
        const fs = require("fs"), path = require("path"); const a = process.argv.slice(2), z = path.join(__dirname, "zustand.json");
        fs.appendFileSync(path.join(__dirname, "aufrufe.txt"), JSON.stringify({ a, geheim: process.env.DATENBANK_PASSWORT ? "da" : "", env: Object.keys(process.env) }) + "\n");
        const s = fs.existsSync(z) ? JSON.parse(fs.readFileSync(z)) : { laeuft: false, daten: true }; const sichern = () => fs.writeFileSync(z, JSON.stringify(s));
        if (fs.existsSync(path.join(__dirname, "aus"))) { console.error("Cannot connect to the Docker daemon at npipe:////./pipe/dockerDesktopLinuxEngine. Is the docker daemon running?"); process.exit(1); }
        if (a[0] === "stats") { console.log(JSON.stringify({ CPUPerc: "0.15%", MemPerc: "4.20%", MemUsage: "21.5MiB / 512MiB", Name: "notizen-datenbank-1", NetIO: "1.2kB / 800B" })); process.exit(0); }
        // „docker ps“: Container des Projekts mit dem Ordner, aus dem sie gestartet wurden. Die Datei „fremd“ stellt Container eines anderen Ordners nach.
        if (a[0] === "ps") { const name = a[a.indexOf("--filter") + 1].split("=")[2], f = path.join(__dirname, "fremd"); if (fs.existsSync(f)) console.log("ordner=" + fs.readFileSync(f, "utf8")); else if (!s.weg && s.ordner && s.projekt === name) console.log("ordner=" + s.ordner); process.exit(0); }
        const datei = a[a.indexOf("-f") + 1], b = a.slice(a.indexOf("-f") + 2);
        if (!fs.existsSync(datei)) { console.error("no configuration file provided: not found"); process.exit(14); }
        if (fs.readFileSync(datei, "utf8").includes("DATENBANK_PASSWORT") && !process.env.DATENBANK_PASSWORT) { console.error("error while interpolating services.datenbank.environment.POSTGRES_PASSWORD: required variable DATENBANK_PASSWORT is missing a value: fehlt"); process.exit(1); }
        switch (b[0]) {
          case "config": break;
          case "up": s.laeuft = true; s.weg = false; s.daten = true; s.ordner = path.dirname(datei); s.projekt = a[a.indexOf("-p") + 1]; sichern(); console.error(" Container notizen-datenbank-1  Healthy"); break;
          case "stop": s.laeuft = false; sichern(); break;
          case "down": s.weg = true; fs.copyFileSync(datei, path.join(__dirname, "down.yaml")); if (b.includes("--volumes")) s.daten = false; sichern(); break;
          case "ps": if (!s.weg) { console.log(JSON.stringify({ ID: "abc", Name: "notizen-datenbank-1", Service: "datenbank", State: s.laeuft ? "running" : "exited", Health: s.laeuft ? "healthy" : "", ExitCode: s.laeuft ? 0 : 137, Status: "Up 5 seconds (healthy)" })); } break;
          case "logs": console.log("database system is ready to accept connections, password=" + process.env.DATENBANK_PASSWORT); break;
          case "restart": break;
          default: console.error("unknown docker command: compose " + b[0]); process.exit(1);
        }
        """;
    /// <summary>null, wenn Node.js fehlt.</summary>
    public static (SvMotorDa Motor, string Ordner)? Neu(string ordner) { Directory.CreateDirectory(ordner); if (Cli.Find("node") is not { } node) return null; var f = Path.Combine(ordner, "docker.js"); File.WriteAllText(f, Skript); return (new SvMotorDa(node, [f], "Docker"), ordner); }
}
