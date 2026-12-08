using System.Globalization;
using System.Text;

namespace Trendo.Core.Entwickeln.Konsole;

/// <summary>T-0825a STUDIO-CLI-01: erzeugt aus dem Bauplan lesbare Projekte in C#, Python und Rust ohne fremde Pakete, dazu Tab-Vervollständigung und Anleitung.</summary>
public static class KonsolenCode
{
    static string Quelle(string name) { using var s = typeof(KonsolenCode).Assembly.GetManifestResourceStream("Trendo.Core.Entwickeln." + name) ?? throw new InvalidOperationException("Die Laufzeit fehlt in Trendo."); using var r = new StreamReader(s, Encoding.UTF8); return r.ReadToEnd().ReplaceLineEndings("\n"); }

    /// <summary>Alle Dateien des Projekts in der gewählten Sprache.</summary>
    public static SortedDictionary<string, string> Projekt(KbBuch b, string sprache)
    {
        if (Konsolenbuch.Struktur(b) is { } kaputt) throw new InvalidDataException(kaputt); Konsolenbuch.Bereit(b); var d = new SortedDictionary<string, string>(StringComparer.Ordinal) { ["LIESMICH.md"] = Anleitung(b, sprache), [$"vervollstaendigung/{b.Name}.ps1"] = PowerShell(b), [$"vervollstaendigung/{b.Name}.bash"] = Bash(b) };
        switch (sprache)
        {
            case "csharp":
                d["Program.cs"] = CSharp(b); d["Werkzeug.cs"] = Quelle("Werkzeug.cs").Replace("namespace Trendo.Core.Entwickeln.Konsole.Laufzeit;", "namespace Laufzeit;"); d[".gitignore"] = "bin/\nobj/\n*.user\n.env\n";
                d[b.Name + ".csproj"] = $"""
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <OutputType>Exe</OutputType>
                        <TargetFramework>net10.0</TargetFramework>
                        <AssemblyName>{EwText.MsBuild(b.Name)}</AssemblyName>
                        <RootNamespace>Laufzeit</RootNamespace>
                        <Version>{EwText.MsBuild(b.Version)}</Version>
                        <Description>{EwText.MsBuild(b.Hilfe)}</Description>
                        <Nullable>enable</Nullable>
                        <ImplicitUsings>enable</ImplicitUsings>
                        <InvariantGlobalization>true</InvariantGlobalization>
                      </PropertyGroup>
                    </Project>

                    """.ReplaceLineEndings("\n"); break;
            case "python": d["__main__.py"] = Python(b); d["werkzeug.py"] = Quelle("werkzeug.py"); d["test_faelle.py"] = PythonTest(b); d[".gitignore"] = "__pycache__/\n*.pyz\n.env\n"; break;
            case "rust":
                d["src/main.rs"] = Rust(b); d["src/werkzeug.rs"] = Quelle("werkzeug.rs"); d["tests/faelle.rs"] = RustTest(b); d[".gitignore"] = "/target\n.env\n"; d["Cargo.toml"] = $"[package]\nname = {EwText.Toml(b.Name)}\nversion = {EwText.Toml(b.Version)}\nedition = \"2021\"\ndescription = {EwText.Toml(b.Hilfe)}\npublish = false\n\n[dependencies]\n\n[profile.release]\nstrip = true\n"; break;
            default: throw new ArgumentException("Diese Sprache gibt es nicht.");
        }
        return d;
    }

    /// <summary>Python-Programm als eine Datei (.pyz), die jedes Python ab 3.9 startet.</summary>
    /// <summary>Python-Programm und Laufzeit in einer einzigen Datei.</summary>
    public static string EineDatei(KbBuch b) { var d = Projekt(b, "python"); var m = d["__main__.py"]; var i = m.IndexOf("from werkzeug import", StringComparison.Ordinal); var ab = m.IndexOf('\n', i); var doc = m[..m.IndexOf("import sys", StringComparison.Ordinal)]; return doc + "import sys\n" + d["werkzeug.py"][d["werkzeug.py"].IndexOf("import math", StringComparison.Ordinal)..].TrimEnd() + "\n" + m[ab..]; }
    public static byte[] Pyz(KbBuch b) { var d = Projekt(b, "python"); return [.. "#!/usr/bin/env python3\n"u8, .. EwDateien.Zip(new Dictionary<string, string> { ["__main__.py"] = d["__main__.py"], ["werkzeug.py"] = d["werkzeug.py"] })]; }

    // ---------------- Befehle als Funktionen ----------------

    /// <summary>Befehl mit Funktionsname, Kinder vor den Eltern.</summary>
    static List<(KbBefehl B, string Name)> Funktionen(KbBuch b)
    {
        var l = new List<(KbBefehl, string)>(); var da = new HashSet<string>(); foreach (var x in b.Befehle.Where(x => x.Schritte.Count > 0)) { var n = "befehl_" + string.Join("_", Konsolenbuch.Kette(b, x).Skip(1).Select(y => y.Name)).Replace('-', '_'); n = n.TrimEnd('_'); var f = n; for (var i = 2; !da.Add(f); i++) f = $"{n}_{i}"; l.Add((x, f)); } return l;
    }
    static string Gross(string n) => string.Concat(n.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(t => char.ToUpperInvariant(t[0]) + t[1..]));
    static string Zahl(double v) => ((decimal)v).ToString("0.0##########################", CultureInfo.InvariantCulture);

    /// <summary>Ein Baustein als Aufruf: Name der Funktion und ihre Argumente. Fehler = kann in Rust scheitern.</summary>
    static (string Name, string[] Args, bool Fehler) Aufruf(KbSchritt s, string sprache, Func<string, string> t)
    {
        string J(bool b) => sprache == "python" ? b ? "True" : "False" : b ? "true" : "false"; string F() => KbFormel.Lesen(s.A).Code(sprache);
        return s.Art switch
        {
            "drucke" or "melde" => (s.Art, [t(s.A)], false), "jede" or "setze" or "haenge" => (s.Art, [t(s.Ziel), t(s.A)], false), "rechne" or "entferne" => (s.Art, [t(s.Ziel), F()], true), "kuerze" => (s.Art, [t(s.Ziel), F()], false), "lies" => (s.Art, [t(s.Ziel), t(s.A), J(s.An)], true),
            "schreibe" => (s.Art, [t(s.Ziel), t(s.A)], true), "filtere" => (s.Art, [t(s.Ziel), t(s.A), J(s.An)], false), "ersetze" => (s.Art, [t(s.Ziel), t(s.A), t(s.B)], false), "sortiere" => (s.Art, [t(s.Ziel), J(s.An)], false), "worte" => (s.Art, [t(s.Ziel), t(s.A)], false), _ => ("beende", [int.Parse(s.B, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture), t(s.A)], true),
        };
    }

    static string CSharp(KbBuch b)
    {
        var s = new StringBuilder("using Laufzeit;\n\n"); var f = Funktionen(b); var t = EwText.CSharp; var v = new Dictionary<string, string>(); var i = 0;
        foreach (var x in b.Befehle) v[x.Id] = i++ == 0 ? "wurzel" : "befehl" + (i - 1).ToString(CultureInfo.InvariantCulture);
        foreach (var x in b.Befehle)
        {
            var w = x == b.Befehle[0]; var tun = f.FirstOrDefault(y => y.B == x).Name; s.Append($"var {v[x.Id]} = new Befehl({t(w ? b.Name : x.Name)}, {t(w ? b.Hilfe : x.Hilfe)}, {(tun is null ? "null" : "Befehle." + Gross(tun))});\n");
            foreach (var k in x.Teile) { var e = Extras(k, t, "true", (n, y) => $"{char.ToUpperInvariant(n[0])}{n[1..]} = {y}", l => "[" + string.Join(", ", l) + "]"); s.Append($"{v[x.Id]}.Teile.Add(new({t(k.Art)}, {t(k.Name)}, {t(k.Kurz)}, {t(k.Typ)}, {t(k.Hilfe)}){(e.Count == 0 ? "" : $" {{ {string.Join(", ", e)} }}")});\n"); }
        }
        foreach (var x in b.Befehle.Skip(1)) s.Append($"{v[x.Eltern]}.Unter.Add({v[x.Id]});\n");
        s.Append($"\nusing var aus = new BufferedStream(Console.OpenStandardOutput());\nusing var fehler = Console.OpenStandardError();\nreturn new Programm({t(b.Version)}, wurzel).Start(args, aus, fehler);\n\nstatic class Befehle\n{{\n");
        foreach (var (x, n) in f)
        {
            s.Append($"    public static void {Gross(n)}(Lauf l)\n    {{\n"); foreach (var k in x.Schritte) { var (a, p, _) = Aufruf(k, "csharp", t); s.Append("        ").Append(k.Wenn.Length == 0 ? "" : $"if (l.Ist({t(k.WennName)}, {t(k.Wenn)}, {t(k.WennWert)})) ").Append($"l.{Gross(a)}({string.Join(", ", p)});\n"); } s.Append("    }\n"); if (n != f[^1].Name) s.Append('\n');
        }
        return s.Append("}\n").ToString();
    }

    static List<string> Extras(KbTeil k, Func<string, string> t, string ja, Func<string, string, string> setze, Func<IEnumerable<string>, string> liste)
    {
        var e = new List<string>(); if (k.Pflicht) e.Add(setze("pflicht", ja)); if (k.Mehrfach) e.Add(setze("mehrfach", ja)); if (k.Vorgabe.Length > 0) e.Add(setze("vorgabe", t(k.Vorgabe))); if (k.Umgebung.Length > 0) e.Add(setze("umgebung", t(k.Umgebung))); if (k.Typ == "wahl") e.Add(setze("werte", liste(k.Werte.Select(t))));
        if (k.Typ is "ganz" or "zahl") { if (k.Min is { } a) e.Add(setze("min", Zahl(a))); if (k.Max is { } z) e.Add(setze("max", Zahl(z))); } return e;
    }

    static string Python(KbBuch b)
    {
        var t = EwText.Python; var f = Funktionen(b); var hilf = new[] { "teile", "rest", "wurzel", "boden", "rund" }.Where(h => f.Any(x => x.B.Schritte.Any(y => y.Art is "rechne" or "entferne" or "kuerze" && KbFormel.Lesen(y.A).Code("python").Contains(h + "(", StringComparison.Ordinal)))); var namen = new[] { "Befehl", "Programm" }.Concat(b.Befehle.Any(x => x.Teile.Count > 0) ? ["Teil"] : []).Concat(hilf.Order(StringComparer.Ordinal));
        var s = new StringBuilder($"\"\"\"{b.Name}: erzeugt mit Trendo, Python ab 3.9, ohne fremde Pakete.\"\"\"\n\nimport sys\n\nfrom werkzeug import {string.Join(", ", namen)}\n\n\n");
        foreach (var (x, n) in f) { s.Append($"def {n}(l):\n"); foreach (var k in x.Schritte) { var (a, p, _) = Aufruf(k, "python", t); var z = $"l.{a}({string.Join(", ", p)})\n"; s.Append(k.Wenn.Length == 0 ? "    " + z : $"    if l.ist({t(k.WennName)}, {t(k.Wenn)}, {t(k.WennWert)}):\n        {z}"); } s.Append("\n\n"); }
        void Eins(KbBefehl x, string ein)
        {
            var w = x == b.Befehle[0]; var tun = f.FirstOrDefault(y => y.B == x).Name ?? "None"; s.Append($"Befehl({t(w ? b.Name : x.Name)}, {t(w ? b.Hilfe : x.Hilfe)}, {tun}"); var u = Konsolenbuch.Unter(b, x.Id);
            if (x.Teile.Count > 0) { s.Append(", teile=[\n"); foreach (var k in x.Teile) s.Append($"{ein}    Teil({string.Join(", ", new[] { t(k.Art), t(k.Name), t(k.Kurz), t(k.Typ), t(k.Hilfe) }.Concat(Extras(k, t, "True", (n, y) => $"{n}={y}", l => "[" + string.Join(", ", l) + "]")))}),\n"); s.Append(ein + "]"); }
            if (u.Count > 0) { s.Append(", unter=[\n"); foreach (var y in u) { s.Append(ein + "    "); Eins(y, ein + "    "); s.Append(",\n"); } s.Append(ein + "]"); } s.Append(')');
        }
        s.Append("hauptbefehl = "); Eins(b.Befehle[0], ""); return s.Append($"\n\nif __name__ == \"__main__\":\n    code = Programm({t(b.Version)}, hauptbefehl).start(sys.argv[1:], sys.stdout.buffer, sys.stderr.buffer)\n    try:\n        sys.stdout.buffer.flush()\n    except OSError:\n        code = 0  # Die Ausgabe wurde vorher geschlossen, zum Beispiel hinter \"head\".\n    sys.exit(code)\n").ToString();
    }

    /// <summary>Funktionsaufruf, umbrochen wie rustfmt: in einer Zeile, sonst ein Argument je Zeile.</summary>
    static string Ruf(string ein, string kopf, IReadOnlyList<string> args, string ende)
    {
        var innen = string.Join(", ", args); var z = $"{ein}{kopf}({innen}){ende}"; return args.Count < 2 || innen.Length <= 60 && z.EnumerateRunes().Count() <= 100 ? z + "\n" : $"{ein}{kopf}(\n{string.Concat(args.Select(a => $"{ein}    {a},\n"))}{ein}){ende}\n";
    }

    static string Rust(KbBuch b)
    {
        var t = EwText.Rust; var f = Funktionen(b); var formeln = string.Concat(f.SelectMany(x => x.B.Schritte).Where(y => y.Art is "rechne" or "entferne" or "kuerze").Select(y => " " + KbFormel.Lesen(y.A).Code("rust"))); var hilf = new[] { "betrag", "boden", "rest", "rund", "teile", "wurzel" }.Where(h => System.Text.RegularExpressions.Regex.IsMatch(formeln, $@"(?<![.\w]){h}\("));
        var v = new Dictionary<string, string>(); var i = 0; foreach (var x in b.Befehle) v[x.Id] = i++ == 0 ? "wurzel" : "b" + (i - 1).ToString(CultureInfo.InvariantCulture); var mitTeil = b.Befehle.Any(x => x.Teile.Count > 0);
        var namen = hilf.Concat(["Befehl"]).Concat(f.Count > 0 ? ["Ergebnis", "Lauf"] : []).Concat(["Programm"]).Concat(mitTeil ? ["Teil"] : []).OrderBy(n => char.IsUpper(n[0]) ? 1 : 0).ThenBy(n => n, StringComparer.Ordinal).ToList(); var use = $"use werkzeug::{{{string.Join(", ", namen)}}};";
        var s = new StringBuilder($"//! {b.Name}: erzeugt mit Trendo, ohne fremde Pakete.\n#![allow(\n    clippy::approx_constant,\n    clippy::eq_op,\n    clippy::erasing_op,\n    clippy::identity_op\n)]\n\nmod werkzeug;\n\nuse std::io::Write;\n{use}\n");
        foreach (var (x, n) in f)
        {
            /* lange Rechnungen bleiben in einer Zeile lesbar */ s.Append(x.Schritte.Any(y => y.Art is "rechne" or "entferne" or "kuerze" && KbFormel.Lesen(y.A).Code("rust").Length > 60) ? "\n#[rustfmt::skip]" : "").Append($"\nfn {n}(l: &mut Lauf) -> Ergebnis<()> {{\n"); for (var j = 0; j < x.Schritte.Count; j++) { var k = x.Schritte[j]; var (a, p, fehler) = Aufruf(k, "rust", t); var z = fehler ? "?;" : ";"; if (k.Wenn.Length == 0) { s.Append(Ruf("    ", "l." + a, p, z)); continue; } s.Append($"    if l.ist({t(k.WennName)}, {t(k.Wenn)}, {t(k.WennWert)})? {{\n").Append(Ruf("        ", "l." + a, p, z)).Append("    }\n"); } s.Append("    Ok(())\n}\n");
        }
        s.Append("\nfn befehle() -> Befehl {\n"); var mutieren = b.Befehle.Where(x => x.Teile.Count > 0 || Konsolenbuch.Unter(b, x.Id).Count > 0).ToHashSet();
        foreach (var x in b.Befehle)
        {
            var w = x == b.Befehle[0]; var tun = f.FirstOrDefault(y => y.B == x).Name; s.Append(Ruf("    ", $"let {(mutieren.Contains(x) ? "mut " : "")}{v[x.Id]} = Befehl::neu", [t(w ? b.Name : x.Name), t(w ? b.Hilfe : x.Hilfe), tun is null ? "None" : $"Some({tun})"], ";"));
            foreach (var k in x.Teile) { var e = Extras(k, t, "true", (n, y) => n switch { "pflicht" or "mehrfach" => $"t.{n} = {y};", "min" or "max" => $"t.{n} = Some({y});", "werte" => $"t.werte = {y};", _ => $"t.{n} = {y}.into();" }, l => l.ToList() is var q && string.Join(", ", q.Select(y => y + ".into()")) is var eins && eins.Length <= 60 ? $"vec![{eins}]" : $"vec![\n{string.Concat(q.Select(y => $"        {y}.into(),\n"))}    ]"); s.Append(Ruf("    ", $"let {(e.Count > 0 ? "mut " : "")}t = Teil::neu", [t(k.Art), t(k.Name), t(k.Kurz), t(k.Typ), t(k.Hilfe)], ";")); foreach (var y in e) s.Append($"    {y}\n"); s.Append($"    {v[x.Id]}.teile.push(t);\n"); }
        }
        // Kinder zuerst einhängen, gleiche Reihenfolge wie im Bauplan
        foreach (var x in b.Befehle.OrderByDescending(x => Konsolenbuch.Kette(b, x).Count)) if (x != b.Befehle[0]) s.Append($"    {v[x.Eltern]}.unter.push({v[x.Id]});\n");
        return s.Append($"    wurzel\n}}\n\nfn main() {{\n    let args: Vec<String> = std::env::args_os()\n        .skip(1)\n        .map(|a| a.to_string_lossy().into_owned())\n        .collect();\n    let programm = Programm {{\n        version: {t(b.Version)}.into(),\n        wurzel: befehle(),\n    }};\n    let mut aus = std::io::BufWriter::new(std::io::stdout());\n    let code = programm.start(&args, &mut aus, &mut std::io::stderr());\n    let _ = aus.flush();\n    std::process::exit(code);\n}}\n").ToString();
    }

    // ---------------- Testfälle im Projekt ----------------

    static string PythonTest(KbBuch b)
    {
        var t = EwText.Python; var s = new StringBuilder("\"\"\"Gespeicherte Testfälle. Start: python -m unittest\"\"\"\n\nimport os\nimport subprocess\nimport sys\nimport tempfile\nimport unittest\n\nHIER = os.path.dirname(os.path.abspath(__file__))\nFAELLE = [\n");
        foreach (var f in b.Faelle) s.Append($"    ({t(f.Name)}, [{string.Join(", ", Konsolenbuch.Aufrufe(b, f.Aufrufe).Select(a => "[" + string.Join(", ", a.Select(t)) + "]"))}], {{{string.Join(", ", f.Dateien.Select(d => $"{t(d.Name)}: {t(d.Inhalt)}"))}}}, {f.Exit}, {t(f.Ausgabe)}, {t(f.Fehler)}),\n");
        return s.Append("]\n\n\nclass Faelle(unittest.TestCase):\n    def test_faelle(self):\n        for name, aufrufe, dateien, code, ausgabe, fehler in FAELLE:\n            with self.subTest(name), tempfile.TemporaryDirectory() as ordner:\n                for datei, inhalt in dateien.items():\n                    ziel = os.path.join(ordner, datei)\n                    os.makedirs(os.path.dirname(ziel), exist_ok=True)\n                    with open(ziel, \"wb\") as f:\n                        f.write(inhalt.encode(\"utf-8\"))\n                aus, err, exitcode = b\"\", b\"\", None\n                umgebung = {**os.environ, \"WERKZEUG_NUR_ORDNER\": ordner}\n                for args in aufrufe:\n                    p = subprocess.run([sys.executable, HIER, *args], cwd=ordner, env=umgebung, capture_output=True, timeout=30)\n                    aus, err, exitcode = aus + p.stdout, err + p.stderr, p.returncode\n                self.assertEqual((exitcode, aus.decode(\"utf-8\"), err.decode(\"utf-8\")), (code, ausgabe, fehler))\n\n\nif __name__ == \"__main__\":\n    unittest.main()\n").ToString();
    }
    static string RustTest(KbBuch b)
    {
        var t = EwText.Rust; var s = new StringBuilder("//! Gespeicherte Testfälle. Start: cargo test\n\nuse std::process::Command;\n\ntype Fall = (\n    &'static str,\n    &'static [&'static [&'static str]],\n    &'static [(&'static str, &'static str)],\n    i32,\n    &'static str,\n    &'static str,\n);\n\n#[rustfmt::skip]\nconst FAELLE: &[Fall] = &[\n");
        foreach (var f in b.Faelle) s.Append($"    ({t(f.Name)}, &[{string.Join(", ", Konsolenbuch.Aufrufe(b, f.Aufrufe).Select(a => "&[" + string.Join(", ", a.Select(t)) + "]"))}], &[{string.Join(", ", f.Dateien.Select(d => $"({t(d.Name)}, {t(d.Inhalt)})"))}], {f.Exit}, {t(f.Ausgabe)}, {t(f.Fehler)}),\n");
        return s.Append($"];\n\n#[test]\nfn faelle() {{\n    for (nr, (name, aufrufe, dateien, code, ausgabe, fehler)) in FAELLE.iter().enumerate() {{\n        let ordner = std::path::Path::new(env!(\"CARGO_TARGET_TMPDIR\")).join(format!(\"fall-{{nr}}\"));\n        let _ = std::fs::remove_dir_all(&ordner);\n        std::fs::create_dir_all(&ordner).unwrap();\n        for (datei, inhalt) in *dateien {{\n            let ziel = ordner.join(datei);\n            std::fs::create_dir_all(ziel.parent().unwrap()).unwrap();\n            std::fs::write(ziel, inhalt).unwrap();\n        }}\n        let (mut aus, mut err, mut exit) = (String::new(), String::new(), None);\n        for args in *aufrufe {{\n            let mut befehl = Command::new(env!(\"CARGO_BIN_EXE_{b.Name}\"));\n            befehl.env(\"WERKZEUG_NUR_ORDNER\", &ordner);\n            let p = befehl.args(*args).current_dir(&ordner).output().unwrap();\n            aus += &String::from_utf8_lossy(&p.stdout);\n            err += &String::from_utf8_lossy(&p.stderr);\n            exit = p.status.code();\n        }}\n        let soll = (Some(*code), ausgabe.to_string(), fehler.to_string());\n        assert_eq!((exit, aus, err), soll, \"{{name}}\");\n    }}\n}}\n").ToString();
    }

    // ---------------- Vervollständigung und Anleitung ----------------

    /// <summary>Je Befehlsweg die Vorschläge: Unterbefehle, Optionen und bei Auswahl-Optionen die erlaubten Werte.</summary>
    static IEnumerable<(string Weg, List<(string Wort, string Hilfe)> Vorschlaege, List<(string Option, List<string> Werte)> Werte)> Wege(KbBuch b) => b.Befehle.Select(x =>
    {
        var k = Konsolenbuch.Kette(b, x); var opt = k.SelectMany(y => y.Teile).Where(t => t.Art != "argument").ToList(); var l = Konsolenbuch.Unter(b, x.Id).Select(u => (u.Name, u.Hilfe)).Concat(opt.Select(t => ("--" + t.Name, t.Hilfe))).ToList(); if (opt.All(t => t.Name != "help")) l.Add(("--help", "Zeigt diese Hilfe"));
        return (string.Join(" ", k.Skip(1).Select(y => y.Name)), l, opt.Where(t => t.Typ == "wahl").SelectMany(t => new[] { ("--" + t.Name, t.Werte) }.Concat(t.Kurz.Length > 0 ? [("-" + t.Kurz, t.Werte)] : [])).ToList());
    });
    static string MitWert(KbBuch b, Func<string, string> t, string trenn) => string.Join(trenn, b.Befehle.SelectMany(x => x.Teile).Where(y => y.Art == "option").SelectMany(y => y.Kurz.Length > 0 ? new[] { "--" + y.Name, "-" + y.Kurz } : ["--" + y.Name]).Distinct().Select(t));

    public static string PowerShell(KbBuch b)
    {
        var t = EwText.PowerShell; var s = new StringBuilder((char)0xFEFF + $"# Tab-Vervollständigung für {b.Name}. Laden: . .\\{b.Name}.ps1\n# Dauerhaft: diese Zeile mit vollem Pfad in die Datei $PROFILE schreiben.\nRegister-ArgumentCompleter -Native -CommandName {t(b.Name)} -ScriptBlock {{\n    param($wort, $ast, $stelle)\n    $vorschlaege = @{{\n");
        foreach (var (weg, l, _) in Wege(b)) s.Append($"        {t(weg)} = @({string.Join(", ", l.Select(x => $"@({t(x.Wort)}, {t(x.Hilfe.Trim().Length == 0 ? x.Wort : x.Hilfe)})"))})\n"); s.Append("    }\n    $werte = @{\n"); foreach (var (weg, _, w) in Wege(b)) foreach (var (o, l) in w.DistinctBy(x => x.Option, StringComparer.OrdinalIgnoreCase)) s.Append($"        {t((weg + " " + o).Trim())} = @({string.Join(", ", l.Select(t))})\n");

        return s.Append($"    }}\n    $mitWert = @({MitWert(b, t, ", ")})\n    $weg = ''\n    $letztes = ''\n    foreach ($teil in @($ast.CommandElements | Select-Object -Skip 1)) {{\n        if ($teil.Extent.EndOffset -ge $stelle -and $wort) {{ break }}\n        $text = [string]$teil\n        $neu = \"$weg $text\".Trim()\n        if ($mitWert -cnotcontains $letztes -and $vorschlaege.ContainsKey($neu)) {{ $weg = $neu }}\n        $letztes = $text\n    }}\n    $schluessel = \"$weg $letztes\".Trim()\n    if ($werte.ContainsKey($schluessel)) {{ $liste = @($werte[$schluessel] | ForEach-Object {{ , @($_, $_) }}) }}\n    elseif ($mitWert -ccontains $letztes) {{ return }}\n    else {{ $liste = $vorschlaege[$weg] }}\n    foreach ($v in $liste) {{\n        if ($v[0].StartsWith($wort.Trim(\"'\"), [StringComparison]::OrdinalIgnoreCase)) {{\n            $ein = if ($v[0] -match '^[\\w.-]+$') {{ $v[0] }} else {{ \"'\" + [System.Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($v[0]) + \"'\" }}\n            [System.Management.Automation.CompletionResult]::new($ein, $v[0], 'ParameterValue', $v[1])\n        }}\n    }}\n}}\n").ToString();
    }

    public static string Bash(KbBuch b)
    {
        var t = EwText.Bash; var fn = "_" + b.Name.Replace('-', '_') + "_vorschlag"; var s = new StringBuilder($"# Tab-Vervollständigung für {b.Name}. Laden: source {b.Name}.bash\n{fn}() {{\n    local wort=\"${{COMP_WORDS[COMP_CWORD]}}\" letztes=\"\" weg=\"\" w neu i\n    local -a liste=()\n    for ((i = 1; i < COMP_CWORD; i++)); do\n        w=\"${{COMP_WORDS[i]}}\"\n        neu=\"${{weg:+$weg }}$w\"\n        case \"$letztes\" in\n            {(MitWert(b, t, " | ") is { Length: > 0 } m ? m : "'-'")}) ;;\n            *)\n                case \"$neu\" in\n                    {string.Join(" | ", Wege(b).Select(w => t(w.Weg)))}) weg=\"$neu\" ;;\n                esac\n                ;;\n        esac\n        letztes=\"$w\"\n    done\n    case \"${{weg:+$weg }}$letztes\" in\n");
        foreach (var (weg, _, w) in Wege(b)) foreach (var (o, l) in w) s.Append($"        {t((weg + " " + o).Trim())}) liste=({string.Join(" ", l.Select(t))}) ;;\n"); s.Append($"        *)\n            case \"$letztes\" in\n                {(MitWert(b, t, " | ") is { Length: > 0 } n ? n : "'-'")}) return ;;\n            esac\n            case \"$weg\" in\n"); foreach (var (weg, l, _) in Wege(b)) s.Append($"                {t(weg)}) liste=({string.Join(" ", l.Select(x => t(x.Wort)))}) ;;\n");
        return s.Append($"            esac\n            ;;\n    esac\n    COMPREPLY=()\n    for w in \"${{liste[@]}}\"; do\n        [[ \"$w\" == \"$wort\"* ]] && COMPREPLY+=(\"$(printf '%q' \"$w\")\")\n    done\n}}\ncomplete -o default -F {fn} {b.Name}\n").ToString();
    }

    public static string Anleitung(KbBuch b, string sprache)
    {
        var m = EwText.Markdown; var s = new StringBuilder($"# {b.Name}\n\n{m(b.Hilfe)}\n\nVersion {b.Version}\n\n## Starten\n\n```\n{sprache switch { "csharp" => $"dotnet run -- --help\ndotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true", "python" => "python . --help\npython -m unittest", _ => "cargo run -- --help\ncargo test\ncargo build --release" }}\n```\n\n{sprache switch { "csharp" => "Zum Bauen brauchst du das .NET SDK 10.", "python" => "Du brauchst Python ab 3.9, sonst nichts.", _ => "Zum Bauen brauchst du Rust (cargo)." }}\n\n## Befehle\n");
        foreach (var x in b.Befehle.Where(x => Konsolenbuch.Unter(b, x.Id).Count == 0 || x.Teile.Count > 0))
        {
            s.Append($"\n### `{Konsolenbuch.Weg(b, x)}`\n\n"); if (x != b.Befehle[0] && x.Hilfe.Length > 0) s.Append(m(x.Hilfe)).Append("\n\n"); if (x.Teile.Count == 0) continue; s.Append("| Angabe | Typ | Bedeutung | Vorgabe |\n|---|---|---|---|\n");
            foreach (var t in x.Teile) s.Append($"| {(t.Art == "argument" ? $"`{t.Name}`" : (t.Kurz.Length > 0 ? $"`-{t.Kurz}`, " : "") + $"`--{t.Name}`")} | {(t.Art is "schalter" or "zaehler" ? Konsolenbuch.Arten.First(a => a.Id == t.Art).Name : Konsolenbuch.Typen.First(a => a.Id == t.Typ).Name)}{(t.Pflicht ? ", Pflicht" : "")}{(t.Mehrfach ? ", mehrfach" : "")} | {m(t.Hilfe)}{(t.Typ == "wahl" ? " Erlaubt: " + m(string.Join(", ", t.Werte)) : "")}{(t.Umgebung.Length > 0 ? " Umgebungsvariable " + m(t.Umgebung) : "")} | {m(t.Vorgabe)} |\n");
        }
        return s.Append($"\n## Exitcodes\n\n| Code | Bedeutung |\n|---|---|\n| 0 | Alles gut |\n| 1 | Fehler bei der Arbeit, zum Beispiel eine fehlende Datei |\n| 2 | Falsch aufgerufen |\n{string.Concat(b.Befehle.SelectMany(x => x.Schritte).Where(x => x.Art == "ende" && x.B is not ("0" or "1" or "2")).Select(x => x.B).Distinct().Order(StringComparer.Ordinal).Select(c => $"| {c} | Vom Programm festgelegt |\n"))}\nErgebnisse stehen in der Ausgabe, Fehler im Fehlerkanal. Zahlen haben einen Punkt als Komma und höchstens sechs Nachkommastellen.\n\n## Tab-Vervollständigung\n\nPowerShell: `. .\\vervollstaendigung\\{b.Name}.ps1`, Bash: `source vervollstaendigung/{b.Name}.bash`\n").ToString();
    }
}
