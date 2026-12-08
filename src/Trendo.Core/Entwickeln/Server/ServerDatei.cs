using System.Text;
using System.Text.RegularExpressions;

namespace Trendo.Core.Entwickeln.Server;

/// <summary>T-0825c: Dockerfile (Vorlagen, Prüfung) und die Dateien des Projektordners. Vorlagen laufen ohne Fremdpakete und ohne root.</summary>
public static partial class ServerDatei
{
    public static string Vorlage(string art) => art switch
    {
        "node" => "FROM node:24-alpine\nWORKDIR /app\nCOPY --chown=node:node . .\nENV NODE_ENV=production\nEXPOSE 3000\nUSER node\nCMD [\"node\", \"server.js\"]\n",
        "python" => "FROM python:3.14-alpine\nWORKDIR /app\nRUN adduser -D -u 1000 app\nCOPY --chown=app:app . .\nENV PYTHONUNBUFFERED=1\nEXPOSE 3000\nUSER app\nCMD [\"python\", \"server.py\"]\n",
        _ => throw new ArgumentException("Für diesen Baustein gibt es keine Vorlage."),
    };

    const string NodeApp = """
        // Kleiner Webdienst ohne Fremdpakete. Hier beginnt deine App.
        const http = require("node:http");
        const port = Number(process.env.PORT || 3000);
        const server = http.createServer((req, res) => {
          if (req.url === "/gesund") { res.writeHead(200, { "Content-Type": "text/plain; charset=utf-8" }); return res.end("ok"); }
          if (req.url !== "/") { res.writeHead(404, { "Content-Type": "text/plain; charset=utf-8" }); return res.end("Nicht gefunden"); }
          res.writeHead(200, { "Content-Type": "text/html; charset=utf-8", "X-Content-Type-Options": "nosniff" });
          res.end("<!doctype html><html lang=\"de\"><meta charset=\"utf-8\"><title>Meine App</title><h1>Die App läuft</h1></html>");
        });
        server.listen(port, process.env.HOST || "0.0.0.0", () => console.log("Bereit auf Port " + port));
        for (const s of ["SIGTERM", "SIGINT"]) process.on(s, () => server.close(() => process.exit(0)));
        """;
    const string NodeGesund = """
        // Zustandsprüfung für Docker: endet mit 0, wenn die App antwortet.
        require("node:http").get({ host: "127.0.0.1", port: process.env.PORT || 3000, path: "/gesund", timeout: 3000 }, r => process.exit(r.statusCode === 200 ? 0 : 1)).on("error", () => process.exit(1));
        """;
    const string PyApp = """
        # Kleiner Webdienst ohne Fremdpakete. Hier beginnt deine App.
        import os
        import signal
        import threading
        from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer


        class App(BaseHTTPRequestHandler):
            def antwort(self, code, art, text):
                daten = text.encode("utf-8")
                self.send_response(code)
                self.send_header("Content-Type", art + "; charset=utf-8")
                self.send_header("Content-Length", str(len(daten)))
                self.send_header("X-Content-Type-Options", "nosniff")
                self.end_headers()
                self.wfile.write(daten)

            def do_GET(self):
                if self.path == "/gesund":
                    self.antwort(200, "text/plain", "ok")
                elif self.path == "/":
                    self.antwort(200, "text/html", '<!doctype html><html lang="de"><meta charset="utf-8"><title>Meine App</title><h1>Die App läuft</h1></html>')
                else:
                    self.antwort(404, "text/plain", "Nicht gefunden")


        if __name__ == "__main__":
            port = int(os.environ.get("PORT", "3000"))
            server = ThreadingHTTPServer((os.environ.get("HOST", "0.0.0.0"), port), App)
            signal.signal(signal.SIGTERM, lambda *_: threading.Thread(target=server.shutdown).start())
            print(f"Bereit auf Port {port}", flush=True)
            server.serve_forever()
        """;
    const string PyGesund = """
        # Zustandsprüfung für Docker: endet mit 0, wenn die App antwortet.
        import os
        import sys
        import urllib.request

        try:
            with urllib.request.urlopen(f"http://127.0.0.1:{os.environ.get('PORT', '3000')}/gesund", timeout=3) as r:
                sys.exit(0 if r.status == 200 else 1)
        except OSError:
            sys.exit(1)
        """;

    // ---------------- Dockerfile ----------------

    public sealed record Zeile(int Nr, string Befehl, string Rest);
    /// <summary>Anweisungen mit zusammengezogenen Fortsetzungszeilen und übersprungenen Heredocs. Der Text selbst bleibt immer unverändert.</summary>
    public static List<Zeile> Anweisungen(string text)
    {
        var l = new List<Zeile>(); var z = text.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < z.Length; i++)
        {
            var t = z[i].Trim(); if (t.Length == 0 || t[0] == '#') continue; var nr = i + 1; var s = new StringBuilder(); while (true) { var c = z[i].Trim(); if (c.StartsWith('#') && s.Length > 0) { if (++i >= z.Length) break; continue; } if (c.EndsWith('\\')) { s.Append(c[..^1]).Append(' '); if (++i >= z.Length) break; continue; } s.Append(c); break; }
            var g = s.ToString(); var k = g.IndexOfAny([' ', '\t']); l.Add(new(nr, (k < 0 ? g : g[..k]).ToUpperInvariant(), k < 0 ? "" : g[(k + 1)..].Trim())); foreach (Match h in Heredoc().Matches(g)) while (++i < z.Length && z[i].Trim() != h.Groups[1].Value) { }
        }
        return l;
    }
    [GeneratedRegex(@"<<-?[""']?([A-Za-z_][A-Za-z0-9_]*)[""']?")] private static partial Regex Heredoc();
    static readonly HashSet<string> Befehle = ["FROM", "RUN", "CMD", "LABEL", "MAINTAINER", "EXPOSE", "ENV", "ADD", "COPY", "ENTRYPOINT", "VOLUME", "USER", "WORKDIR", "ARG", "ONBUILD", "STOPSIGNAL", "HEALTHCHECK", "SHELL"];
    static List<Zeile> LetzteStufe(string text) { var l = Anweisungen(text); var i = l.FindLastIndex(x => x.Befehl == "FROM"); return i < 0 ? l : l[i..]; }
    public static bool OhneRoot(string text) => LetzteStufe(text) is var l && (l.LastOrDefault(x => x.Befehl == "USER")?.Rest.Split(':')[0].Trim() is { Length: > 0 } u ? u is not ("root" or "0") : l.FirstOrDefault(x => x.Befehl == "FROM")?.Rest.Contains("nonroot", StringComparison.Ordinal) == true);
    public static bool HatPruefung(string text) => LetzteStufe(text).LastOrDefault(x => x.Befehl == "HEALTHCHECK") is { } h && !h.Rest.Equals("NONE", StringComparison.OrdinalIgnoreCase);
    public static string? DateiFehler(string text) { var l = Anweisungen(text); if (l.FirstOrDefault(x => x.Befehl != "ARG")?.Befehl != "FROM") return "Ein Dockerfile beginnt mit FROM."; return l.FirstOrDefault(x => !Befehle.Contains(x.Befehl)) is { } u ? $"Zeile {u.Nr}: „{(u.Befehl.Length > 30 ? u.Befehl[..30] : u.Befehl)}“ ist kein Dockerfile-Befehl." : null; }

    public static List<(bool Schwer, string Text, string Rat)> Pruefen(string text)
    {
        var r = new List<(bool, string, string)>(); if (DateiFehler(text) is { } f) { r.Add((true, "Dockerfile: " + f, "Korrigiere die Zeile.")); return r; } var l = Anweisungen(text); var stufen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var x in l.Where(x => x.Befehl == "FROM")) { var t = x.Rest.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(q => !q.StartsWith("--", StringComparison.Ordinal)).ToList(); if (t.Count == 0) continue; if (!stufen.Contains(t[0]) && t[0] != "scratch" && !t[0].Contains('$') && ServerPlan.Marke(t[0]) is "" or "latest" && !stufen.Contains(t[0]) && t[0] != "scratch") r.Add((false, $"Dockerfile Zeile {x.Nr}: {t[0]} hat keine feste Version.", "Nenne eine Version.")); if (t.Count > 2) stufen.Add(t[2]); }
        foreach (var x in l.Where(x => x.Befehl is "ENV" or "ARG")) foreach (Match m in Regex.Matches(x.Rest, @"([A-Za-z_][A-Za-z0-9_]*)(?:=|\s+)(""[^""]*""|\S+)")) if (ServerGeheim.IstGeheim(m.Groups[1].Value, m.Groups[2].Value.Trim('"'))) r.Add((true, $"Dockerfile Zeile {x.Nr}: {m.Groups[1].Value} steht im Klartext und bleibt im Abbild lesbar.", "Gib den Wert erst beim Start mit."));
        foreach (var x in l.Where(x => x.Befehl == "ADD" && x.Rest.Contains("http", StringComparison.OrdinalIgnoreCase))) r.Add((false, $"Dockerfile Zeile {x.Nr}: ADD lädt eine Datei aus dem Internet, ohne sie zu prüfen.", "Leg die Datei ins Projekt oder nimm ADD --checksum.")); foreach (var x in l.Where(x => x.Befehl == "RUN" && Regex.IsMatch(x.Rest, @"(curl|wget)[^|;&]*\|\s*(sudo\s+)?(ba|z|a)?sh\b"))) r.Add((true, $"Dockerfile Zeile {x.Nr}: Ein Skript aus dem Internet wird ungeprüft ausgeführt.", "Lade eine feste Version und prüfe ihre Prüfsumme."));
        return r;
    }

    // ---------------- Projektordner ----------------

    /// <summary>Trendo schreibt nur in Unterordner des Projekts.</summary>
    public static string? OrdnerFehler(SvDienst d) { var k = d.Kontext.Replace('\\', '/').TrimEnd('/'); return k.StartsWith("./", StringComparison.Ordinal) && k[2..].Split('/').All(t => t.Length > 0 && t is not ("." or "..") && SauberesStueck().IsMatch(t)) && (d.Dockerdatei.Length == 0 || SauberesStueck().IsMatch(d.Dockerdatei) && d.Dockerdatei != "..") ? null : $"{d.Name}: Der Ordner mit dem Dockerfile liegt im Projekt, zum Beispiel ./app."; }
    [GeneratedRegex(@"\A[A-Za-z0-9_][A-Za-z0-9._-]{0,60}(?<!\.)\z")] private static partial Regex SauberesStueck();

    /// <summary>Alle Dateien des Projekts. „Verwaltet“ heißt: Trendo schreibt sie bei jeder Änderung neu. Der Rest entsteht nur, wenn er fehlt.</summary>
    public static List<(string Pfad, string Text, bool Verwaltet)> Dateien(SvBuch b, string? projekt = null)
    {
        var yaml = ServerCompose.Schreiben(b, projekt); var l = new List<(string, string, bool)> { ("compose.yaml", "# Erzeugt mit Trendo OS. Passwörter stehen nicht hier, sondern in der Umgebung oder in .env.\n" + yaml, true) }; var namen = ServerGeheim.Namen(yaml);
        l.Add((".env.example", "# Kopiere diese Datei nach .env und trag eigene Werte ein. .env nie weitergeben.\n" + string.Concat(namen.Select(n => n + "=\n")), true)); l.Add((".gitignore", ".env\n*.env\n!.env.example\n", true));
        foreach (var d in b.Dienste)
        {
            if (d.DockerText.Length > 0) { var o = d.Kontext.Replace('\\', '/')[2..].TrimEnd('/') + "/"; l.Add((o + (d.Dockerdatei.Length > 0 ? d.Dockerdatei : "Dockerfile"), d.DockerText, true)); l.Add((o + ".dockerignore", ".env\n.git\nnode_modules\n__pycache__\n", false)); if (d.Art == "node") { l.Add((o + "server.js", NodeApp + "\n", false)); l.Add((o + "gesund.js", NodeGesund + "\n", false)); } else if (d.Art == "python") { l.Add((o + "server.py", PyApp + "\n", false)); l.Add((o + "gesund.py", PyGesund + "\n", false)); } }
            if (d.Art == "web") foreach (var q in d.Ordner.Where(q => q.Roh.Length == 0 && q.Ziel == "/usr/share/nginx/html" && q.Quelle.StartsWith("./", StringComparison.Ordinal) && SauberesStueck().IsMatch(q.Quelle[2..]))) l.Add((q.Quelle[2..] + "/index.html", "<!doctype html>\n<html lang=\"de\">\n<meta charset=\"utf-8\">\n<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n<title>Meine Seite</title>\n<h1>Der Webserver läuft</h1>\n<p>Ersetze diese Datei durch deine Seite.</p>\n</html>\n", false));
        }
        l.Add(("LIESMICH.md", $"# {b.Projekt}\n\n1. Docker Desktop oder Podman installieren.\n{(namen.Count > 0 ? "2. `.env.example` nach `.env` kopieren und die Werte eintragen.\n3." : "2.")} Im Ordner `docker compose up -d` ausführen.\n\nStoppen: `docker compose stop`. Entfernen ohne Datenverlust: `docker compose down`.\n`docker compose down -v` löscht auch alle gespeicherten Daten.\n", true)); return [.. l.DistinctBy(x => x.Item1.ToLowerInvariant())];
    }
}
