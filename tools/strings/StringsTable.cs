using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Pegasus.Tools;

/// <summary>
/// The strings table, content/i18n/strings.csv, in Godot's CSV translation format: the key, `_en`
/// (the English the row was translated from; Godot skips columns that start with "_"), then one
/// column per language. A shown string's key is its English; a Yarn line's key is its `#line:` ID.
/// This finds every string the game shows: Yarn lines and the quoted text of Yarn commands,
/// scene and resource text (<see cref="Properties"/>), and literals in C# `Tr("...")` and
/// `Key("...")` calls. <see cref="Refresh"/> tags new Yarn lines and rebuilds the rows;
/// <see cref="Check"/> is what tests/StringsTests asserts. Dev-only places are left out.
/// </summary>
public static class StringsTable
{
    public const string TablePath = "content/i18n/strings.csv";
    public static readonly string[] Languages = { "ja", "zh_Hant" };
    private const string English = "_en";

    /// <summary>Scene and resource properties that hold text the player reads.</summary>
    public static readonly string[] Properties =
        { "text", "tooltip_text", "placeholder_text", "Prompt", "Label", "Title", "Spot", "DisplayName", "Subtitle", "Description", "Text", "Verb", "Outcome", "Blurb", "metadata/title" };

    private static readonly string[] SkippedDirs = { "addons", ".godot", ".git", "tests", "tools", "bin", "obj", "dev", "sandbox" };
    private const string SkippedYarn = "sandbox.yarn";

    /// <summary>A string the game shows. Story text (Yarn lines and content resources) sorts after the interface
    /// in the table.</summary>
    public sealed record Source(string Key, string English, string File, bool Story);

    public sealed class Row
    {
        public required string Key { get; init; }
        public string En { get; set; } = "";
        public Dictionary<string, string> Text { get; } = new();
        public string Get(string language) => Text.TryGetValue(language, out var t) ? t : "";
        public bool Translated => Text.Values.Any(t => !Blank(t));
    }

    /// <summary>No translation: empty, or only spaces (an ideographic space included), which shows nothing.</summary>
    public static bool Blank(string text) => string.IsNullOrWhiteSpace(text);

    // ---- Yarn ----

    /// <summary>A line or choice in a .yarn file: its index in the file, the node, the text before any tags, and its ID.</summary>
    public sealed record YarnLine(int Index, string Node, string Text, string? Id);

    public static List<YarnLine> YarnLines(IReadOnlyList<string> lines)
    {
        var found = new List<YarnLine>();
        var node = "";
        var body = false;
        for (var i = 0; i < lines.Count; i++)
        {
            var t = lines[i].Trim();
            if (!body)
            {
                if (t.StartsWith("title:")) node = t["title:".Length..].Trim();
                else if (t == "---") body = true;
                continue;
            }
            if (t == "===") { body = false; continue; }
            if (t == "" || t.StartsWith("//") || t.StartsWith("<<")) continue;
            if (t.StartsWith("->") || t.StartsWith("=>")) t = t[2..].Trim();
            var cut = TextEnd(t);
            var tags = t[cut..];
            var comment = tags.IndexOf("//", StringComparison.Ordinal);
            if (comment >= 0) tags = tags[..comment];
            var id = Regex.Matches(tags, @"#line:(\S+)").Select(m => m.Groups[1].Value).FirstOrDefault();
            found.Add(new YarnLine(i, node, t[..cut].TrimEnd(), id));
        }
        return found;
    }

    /// <summary>Where a line's text ends: at its first hashtag, inline &lt;&lt;condition&gt;&gt; or // comment.</summary>
    private static int TextEnd(string t)
    {
        for (var i = 0; i < t.Length; i++)
        {
            if (t[i] == '#' && (i == 0 || char.IsWhiteSpace(t[i - 1]))) return i;
            if (t[i] == '<' && i + 1 < t.Length && t[i + 1] == '<') return i;
            if (t[i] == '/' && i + 1 < t.Length && t[i + 1] == '/') return i;
        }
        return t.Length;
    }

    /// <summary>The quoted text a Yarn command shows (&lt;&lt;end_game "..."&gt;&gt;); it is interface text, keyed by its English.</summary>
    private static IEnumerable<string> YarnCommandText(string text) =>
        Regex.Matches(text, @"<<\w+\s+""((?:[^""\\]|\\.)*)""").Select(m => Unescape(m.Groups[1].Value));

    /// <summary>Gives every untagged line in <paramref name="lines"/> a `#line:Node-N` tag, N one past the node's highest.</summary>
    public static int TagLines(List<string> lines, HashSet<string> taken)
    {
        var tagged = 0;
        foreach (var line in YarnLines(lines).Where(l => l.Id == null))
        {
            var n = 1 + taken.Select(id => Regex.Match(id, $@"^{Regex.Escape(line.Node)}-(\d+)$"))
                .Where(m => m.Success).Select(m => int.Parse(m.Groups[1].Value)).DefaultIfEmpty(0).Max();
            var id = $"{line.Node}-{n}";
            taken.Add(id);
            // Before a trailing comment, which would swallow it.
            var raw = lines[line.Index].TrimEnd();
            var comment = Regex.Match(raw, @"\s//.*$");
            lines[line.Index] = comment.Success ? $"{raw[..comment.Index]} #line:{id}{raw[comment.Index..]}" : $"{raw} #line:{id}";
            tagged++;
        }
        return tagged;
    }

    // ---- Sources ----

    private static IEnumerable<string> Files(string root, string extension) =>
        Directory.EnumerateFiles(root, "*" + extension, SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(root, f).Replace('\\', '/'))
            .Where(f => !f.Split('/').Any(SkippedDirs.Contains) && Path.GetFileName(f) != SkippedYarn)
            .OrderBy(f => f, StringComparer.Ordinal);

    /// <summary>Words or a template ("{0}/{1}"); a bare key name or number is the same in every language.</summary>
    private static bool HasWords(string s) => s.Any(char.IsLetter) || Regex.IsMatch(s, @"\{\d+\}");

    /// <summary>Every string the game shows, in table order (interface first, Yarn lines last), each key once.</summary>
    public static List<Source> Sources(string root)
    {
        var found = new List<Source>();
        foreach (var file in Files(root, ".cs"))
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(root, file)), @"\b(?:Tr|Key)\(\s*""((?:[^""\\]|\\.)*)"""))
                found.Add(new Source(Unescape(m.Groups[1].Value), Unescape(m.Groups[1].Value), file, false));
        var pattern = $@"^(?:{string.Join("|", Properties)}) = ""((?:[^""\\]|\\.)*)""";
        foreach (var file in Files(root, ".tscn").Concat(Files(root, ".tres")).OrderBy(f => f, StringComparer.Ordinal))
        {
            var story = file.EndsWith(".tres") && file.StartsWith("content/");
            // A node whose text the code sets turns auto-translate off; its text is only a placeholder.
            foreach (var block in Regex.Split(File.ReadAllText(Path.Combine(root, file)), @"^(?=\[)", RegexOptions.Multiline)
                         .Where(b => !Regex.IsMatch(b, @"^auto_translate_mode = 2$", RegexOptions.Multiline)))
                foreach (Match m in Regex.Matches(block, pattern, RegexOptions.Multiline))
                    found.Add(new Source(Unescape(m.Groups[1].Value), Unescape(m.Groups[1].Value), file, story));
        }
        var yarns = Files(root, ".yarn").ToList();
        foreach (var file in yarns)
            foreach (var text in YarnCommandText(File.ReadAllText(Path.Combine(root, file))))
                found.Add(new Source(text, text, file, false));
        foreach (var file in yarns)
            foreach (var line in YarnLines(File.ReadAllLines(Path.Combine(root, file))).Where(l => l.Id != null))
                found.Add(new Source("line:" + line.Id, line.Text, file, true));
        // A key seen in the interface anywhere is interface text, even if a story file shares it.
        var ui = found.Where(s => !s.Story).Select(s => s.Key).ToHashSet();
        return found.Where(s => HasWords(s.English)).GroupBy(s => s.Key)
            .Select(g => g.First() with { Story = !ui.Contains(g.Key) })
            .OrderBy(s => s.Story).ToList(); // the interface first, then content, then Yarn lines
    }

    /// <summary>Unescapes a quoted string as Godot resources and C# write it.</summary>
    private static string Unescape(string s) => Regex.Replace(s, @"\\(u[0-9a-fA-F]{4}|.)", m => m.Groups[1].Value switch
    {
        "n" => "\n",
        "t" => "\t",
        "r" => "\r",
        var u when u.Length == 5 => ((char)Convert.ToInt32(u[1..], 16)).ToString(),
        var c => c,
    });

    // ---- The table ----

    public static List<Row> Read(string path)
    {
        var rows = new List<Row>();
        if (!File.Exists(path)) return rows;
        var records = ParseCsv(File.ReadAllText(path));
        if (records.Count == 0) return rows;
        var header = records[0];
        foreach (var r in records.Skip(1).Where(r => r.Count > 0 && r[0] != ""))
        {
            var row = new Row { Key = r[0] };
            for (var c = 1; c < header.Count; c++)
            {
                var value = c < r.Count ? r[c] : "";
                if (header[c] == English) row.En = value; else row.Text[header[c]] = value;
            }
            rows.Add(row);
        }
        return rows;
    }

    public static void Write(string path, IEnumerable<Row> rows)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(",", new[] { "keys", English }.Concat(Languages))).Append('\n');
        foreach (var row in rows)
            sb.Append(string.Join(",", new[] { row.Key, row.En }.Concat(Languages.Select(row.Get)).Select(Quote))).Append('\n');
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, sb.ToString());
    }

    private static string Quote(string field) =>
        field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 || field != field.Trim()
            ? "\"" + field.Replace("\"", "\"\"") + "\""
            : field;

    private static List<List<string>> ParseCsv(string text)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"') field.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { record.Add(field.ToString()); field.Clear(); }
            else if (c == '\n')
            {
                record.Add(field.ToString().TrimEnd('\r'));
                field.Clear();
                records.Add(record);
                record = new List<string>();
            }
            else field.Append(c);
        }
        if (field.Length > 0 || record.Count > 0) { record.Add(field.ToString()); records.Add(record); }
        return records;
    }

    // ---- Refresh and check ----

    /// <summary>Tags new Yarn lines, then rewrites the table in source order: new strings get a row,
    /// rows nothing shows any more are dropped, and translations carry over by key. A row's `_en`
    /// moves to the new English only while it has no translation, so a changed line stays flagged.</summary>
    public static string Refresh(string root)
    {
        var log = new StringBuilder();
        var tablePath = Path.Combine(root, TablePath);
        var old = Read(tablePath);
        var yarns = Files(root, ".yarn").ToList();
        var taken = yarns.SelectMany(f => YarnLines(File.ReadAllLines(Path.Combine(root, f))))
            .Select(l => l.Id).OfType<string>()
            .Concat(old.Where(r => r.Key.StartsWith("line:")).Select(r => r.Key["line:".Length..]))
            .ToHashSet();
        foreach (var file in yarns)
        {
            var path = Path.Combine(root, file);
            var lines = File.ReadAllLines(path).ToList();
            var tagged = TagLines(lines, taken);
            if (tagged == 0) continue;
            File.WriteAllText(path, string.Join("\n", lines) + "\n");
            log.AppendLine($"Tagged {tagged} line(s) in {file}");
        }

        var byKey = old.ToDictionary(r => r.Key);
        var rows = new List<Row>();
        var added = 0;
        foreach (var source in Sources(root))
        {
            if (byKey.TryGetValue(source.Key, out var row))
            {
                if (!row.Translated) row.En = source.English;
            }
            else
            {
                row = new Row { Key = source.Key, En = source.English };
                added++;
            }
            rows.Add(row);
        }
        var keys = rows.Select(r => r.Key).ToHashSet();
        foreach (var dead in old.Where(r => !keys.Contains(r.Key)))
            log.AppendLine($"Dropped {(dead.Translated ? "a translated" : "an untranslated")} row: {dead.Key} \"{dead.En}\"");
        Write(tablePath, rows);
        log.AppendLine($"{TablePath}: {rows.Count} rows, {added} new.");
        foreach (var language in Languages)
            log.AppendLine($"  {language}: {rows.Count(r => Blank(r.Get(language)))} to translate.");
        return log.ToString();
    }

    /// <summary>What is wrong with the table, an error each: every string the game shows needs every language.</summary>
    public static List<string> Check(string root)
    {
        var errors = new List<string>();
        var tablePath = Path.Combine(root, TablePath);
        if (!File.Exists(tablePath)) return new List<string> { $"No {TablePath}: run `dotnet run --project tools/strings`." };

        foreach (var file in Files(root, ".cs"))
            if (Regex.IsMatch(File.ReadAllText(Path.Combine(root, file)), @"\b(?:Tr|Key)\(\s*[$@]"))
                errors.Add($"{file}: Tr and Key take a plain literal; build text from a template, Tr(\"Day {{0}}\", day).");
        var ids = new Dictionary<string, string>();
        foreach (var file in Files(root, ".yarn"))
            foreach (var line in YarnLines(File.ReadAllLines(Path.Combine(root, file))))
            {
                if (line.Id == null) errors.Add($"{file}:{line.Index + 1}: no #line: tag on \"{line.Text}\"; run `dotnet run --project tools/strings`.");
                else if (!ids.TryAdd(line.Id, file)) errors.Add($"{file}:{line.Index + 1}: line ID {line.Id} is also used in {ids[line.Id]}.");
            }

        var rows = Read(tablePath);
        var byKey = new Dictionary<string, Row>();
        foreach (var row in rows)
            if (!byKey.TryAdd(row.Key, row)) errors.Add($"{TablePath}: the key \"{row.Key}\" has two rows.");
        var sources = Sources(root);
        var shown = sources.Select(s => s.Key).ToHashSet();
        foreach (var s in sources.Where(s => !byKey.ContainsKey(s.Key)))
            errors.Add($"{s.File}: \"{s.Key}\" has no row; run `dotnet run --project tools/strings`.");
        foreach (var row in rows.Where(r => !shown.Contains(r.Key)))
            errors.Add($"{TablePath}: nothing shows \"{row.Key}\" any more; run `dotnet run --project tools/strings`.");

        foreach (var s in sources.Where(s => byKey.ContainsKey(s.Key)))
        {
            var row = byKey[s.Key];
            if (row.Translated && row.En != s.English)
                errors.Add($"{TablePath}: \"{s.Key}\" changed since it was translated (now \"{s.English}\", was \"{row.En}\"); update the translations and its _en.");
            foreach (var language in Languages)
            {
                var text = row.Get(language);
                if (Blank(text))
                {
                    errors.Add($"{s.File}: \"{s.Key}\" has no {language}.");
                    continue;
                }
                if (!Placeholders(text).SetEquals(Placeholders(s.English)))
                    errors.Add($"{TablePath}: the {language} of \"{s.Key}\" must keep the placeholders {string.Join(" ", Placeholders(s.English))}.");
                var speaker = Speaker(s.English);
                if (s.Key.StartsWith("line:") && speaker != null && !text.StartsWith(speaker))
                    errors.Add($"{TablePath}: the {language} of {s.Key} must start with \"{speaker}\", in English, so the game finds who speaks.");
                if (s.Key.StartsWith("line:") && speaker == null && text.Contains(':'))
                    errors.Add($"{TablePath}: the {language} of {s.Key} has an ASCII colon, which Yarn reads as a speaker; use a full-width ：.");
            }
        }
        return errors;
    }

    // Doubled braces are literal to string.Format, so "{{0}}" is no placeholder.
    internal static HashSet<string> Placeholders(string s) => Regex.Matches(s.Replace("{{", "").Replace("}}", ""), @"\{\d+\}").Select(m => m.Value).ToHashSet();

    /// <summary>A Yarn line's "Name: " prefix, which Yarn reads as the speaker.</summary>
    private static string? Speaker(string line)
    {
        var m = Regex.Match(line, @"^([^:<>#{}\[\]]+?):\s");
        return m.Success ? m.Value : null;
    }
}
