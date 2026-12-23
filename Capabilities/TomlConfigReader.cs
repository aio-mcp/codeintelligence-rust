using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace AioMcp.Plugins.CodeIntelligence.Rust.Capabilities
{
    /// <summary>
    /// Lightweight TOML reader for Cargo manifests and configuration files such as <c>Cargo.toml</c>,
    /// <c>rust-toolchain.toml</c> and <c>clippy.toml</c>.
    /// Supports comments, tables, dotted keys, arrays (including multiline arrays), inline
    /// tables, quoted strings, booleans and numbers without external dependencies.
    /// </summary>
    internal static class TomlConfigReader
    {
        internal static JsonObject ParseFile(string path) => Parse(File.ReadAllText(path));

        internal static JsonObject Parse(string text)
        {
            var root = new JsonObject();
            var current = root;
            foreach (var line in ReadLogicalLines(text))
            {
                if (line.StartsWith("[[", StringComparison.Ordinal) && line.EndsWith("]]", StringComparison.Ordinal))
                {
                    var section = line[2..^2].Trim();
                    current = EnsureArrayTable(root, section);
                    continue;
                }

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    current = EnsureTable(root, line[1..^1].Trim());
                    continue;
                }

                var equals = FindTopLevelEquals(line);
                if (equals <= 0)
                {
                    continue;
                }

                var key = line[..equals].Trim();
                var value = line[(equals + 1)..].Trim();
                if (key.Length == 0)
                {
                    continue;
                }

                SetPath(current, key, ParseValue(value));
            }

            return root;
        }

        private static JsonObject EnsureTable(JsonObject root, string path)
        {
            var current = root;
            foreach (var segment in SplitKey(path))
            {
                if (current[segment] is not JsonObject next)
                {
                    next = new JsonObject();
                    current[segment] = next;
                }

                current = next;
            }

            return current;
        }

        private static JsonObject EnsureArrayTable(JsonObject root, string path)
        {
            var parts = SplitKey(path).ToList();
            var current = root;
            for (var i = 0; i < parts.Count - 1; i++)
            {
                if (current[parts[i]] is not JsonObject next)
                {
                    next = new JsonObject();
                    current[parts[i]] = next;
                }

                current = next;
            }

            var last = parts[^1];
            if (current[last] is not JsonArray array)
            {
                array = new JsonArray();
                current[last] = array;
            }

            var item = new JsonObject();
            array.Add(item);
            return item;
        }

        private static void SetPath(JsonObject target, string keyPath, JsonNode? value)
        {
            var parts = SplitKey(keyPath).ToList();
            var current = target;
            for (var i = 0; i < parts.Count - 1; i++)
            {
                if (current[parts[i]] is not JsonObject next)
                {
                    next = new JsonObject();
                    current[parts[i]] = next;
                }

                current = next;
            }

            current[parts[^1]] = value;
        }

        private static IEnumerable<string> SplitKey(string key)
        {
            var builder = new StringBuilder();
            var quote = '\0';
            foreach (var c in key)
            {
                if (quote != '\0')
                {
                    if (c == quote)
                    {
                        quote = '\0';
                    }
                    else
                    {
                        builder.Append(c);
                    }
                }
                else if (c is '"' or '\'')
                {
                    quote = c;
                }
                else if (c == '.')
                {
                    var part = builder.ToString().Trim();
                    builder.Clear();
                    if (part.Length > 0)
                    {
                        yield return part;
                    }
                }
                else
                {
                    builder.Append(c);
                }
            }

            var last = builder.ToString().Trim();
            if (last.Length > 0)
            {
                yield return last;
            }
        }

        private static List<string> ReadLogicalLines(string text)
        {
            var result = new List<string>();
            var rawLines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            StringBuilder? pending = null;
            var depth = 0;
            var quote = '\0';
            var triple = false;

            foreach (var rawLine in rawLines)
            {
                var line = StripComment(rawLine).Trim();
                if (line.Length == 0 && pending is null)
                {
                    continue;
                }

                if (pending is null)
                {
                    pending = new StringBuilder();
                    depth = 0;
                    quote = '\0';
                    triple = false;
                }
                else
                {
                    pending.Append(' ');
                }

                pending.Append(line);
                UpdateState(line, ref depth, ref quote, ref triple);
                if (depth <= 0 && quote == '\0')
                {
                    result.Add(pending.ToString());
                    pending = null;
                }
            }

            if (pending is not null && pending.Length > 0)
            {
                result.Add(pending.ToString());
            }

            return result;
        }

        private static string StripComment(string line)
        {
            var quote = '\0';
            var escaped = false;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (quote != '\0')
                {
                    if (c == '\\' && quote == '"')
                    {
                        escaped = true;
                    }
                    else if (c == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (c is '"' or '\'')
                {
                    quote = c;
                }
                else if (c == '#')
                {
                    return line[..i];
                }
            }

            return line;
        }

        private static void UpdateState(string line, ref int depth, ref char quote, ref bool triple)
        {
            var escaped = false;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (quote != '\0')
                {
                    if (triple && i + 2 < line.Length && c == quote && line[i + 1] == quote && line[i + 2] == quote)
                    {
                        quote = '\0';
                        triple = false;
                        i += 2;
                    }
                    else if (!triple && c == quote)
                    {
                        quote = '\0';
                    }
                    else if (c == '\\' && quote == '"')
                    {
                        escaped = true;
                    }

                    continue;
                }

                if (c is '"' or '\'')
                {
                    quote = c;
                    triple = i + 2 < line.Length && line[i + 1] == c && line[i + 2] == c;
                    if (triple)
                    {
                        i += 2;
                    }

                    continue;
                }

                if (c is '[' or '{')
                {
                    depth++;
                }
                else if (c is ']' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                }
            }
        }

        private static int FindTopLevelEquals(string line)
        {
            var quote = '\0';
            var depth = 0;
            var escaped = false;
            for (var i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (escaped)
                {
                    escaped = false;
                    continue;
                }

                if (quote != '\0')
                {
                    if (c == '\\' && quote == '"')
                    {
                        escaped = true;
                    }
                    else if (c == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (c is '"' or '\'')
                {
                    quote = c;
                }
                else if (c is '[' or '{')
                {
                    depth++;
                }
                else if (c is ']' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                }
                else if (c == '=' && depth == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        private static JsonNode? ParseValue(string value)
        {
            var trimmed = value.Trim();
            if (trimmed.Length == 0)
            {
                return JsonValue.Create("");
            }

            if (trimmed.StartsWith("\"\"\"", StringComparison.Ordinal) && trimmed.EndsWith("\"\"\"", StringComparison.Ordinal) && trimmed.Length >= 6)
            {
                return JsonValue.Create(UnescapeBasic(trimmed[3..^3]));
            }

            if (trimmed.StartsWith("'''", StringComparison.Ordinal) && trimmed.EndsWith("'''", StringComparison.Ordinal) && trimmed.Length >= 6)
            {
                return JsonValue.Create(trimmed[3..^3]);
            }

            if (trimmed.StartsWith('"') && trimmed.EndsWith('"') && trimmed.Length >= 2)
            {
                return JsonValue.Create(UnescapeBasic(trimmed[1..^1]));
            }

            if (trimmed.StartsWith('\'') && trimmed.EndsWith('\'') && trimmed.Length >= 2)
            {
                return JsonValue.Create(trimmed[1..^1]);
            }

            if (trimmed.StartsWith('[') && trimmed.EndsWith(']'))
            {
                var array = new JsonArray();
                foreach (var item in SplitTopLevel(trimmed[1..^1]))
                {
                    if (!string.IsNullOrWhiteSpace(item))
                    {
                        array.Add(ParseValue(item));
                    }
                }

                return array;
            }

            if (trimmed.StartsWith('{') && trimmed.EndsWith('}'))
            {
                var table = new JsonObject();
                foreach (var item in SplitTopLevel(trimmed[1..^1]))
                {
                    var equals = FindTopLevelEquals(item);
                    if (equals > 0)
                    {
                        table[item[..equals].Trim().Trim('"', '\'')] = ParseValue(item[(equals + 1)..]);
                    }
                }

                return table;
            }

            if (trimmed.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                return JsonValue.Create(true);
            }

            if (trimmed.Equals("false", StringComparison.OrdinalIgnoreCase))
            {
                return JsonValue.Create(false);
            }

            if (long.TryParse(trimmed.Replace("_", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
            {
                return integer is >= int.MinValue and <= int.MaxValue
                    ? JsonValue.Create((int)integer)
                    : JsonValue.Create(integer);
            }

            if (double.TryParse(trimmed.Replace("_", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var real))
            {
                return JsonValue.Create(real);
            }

            return JsonValue.Create(trimmed);
        }

        private static List<string> SplitTopLevel(string text)
        {
            var items = new List<string>();
            var builder = new StringBuilder();
            var depth = 0;
            var quote = '\0';
            var escaped = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (escaped)
                {
                    builder.Append(c);
                    escaped = false;
                    continue;
                }

                if (quote != '\0')
                {
                    builder.Append(c);
                    if (c == '\\' && quote == '"')
                    {
                        escaped = true;
                    }
                    else if (c == quote)
                    {
                        quote = '\0';
                    }

                    continue;
                }

                if (c is '"' or '\'')
                {
                    quote = c;
                    builder.Append(c);
                }
                else if (c is '[' or '{')
                {
                    depth++;
                    builder.Append(c);
                }
                else if (c is ']' or '}')
                {
                    depth = Math.Max(0, depth - 1);
                    builder.Append(c);
                }
                else if (c == ',' && depth == 0)
                {
                    items.Add(builder.ToString().Trim());
                    builder.Clear();
                }
                else
                {
                    builder.Append(c);
                }
            }

            if (builder.Length > 0)
            {
                items.Add(builder.ToString().Trim());
            }

            return items;
        }

        private static string UnescapeBasic(string value)
        {
            var builder = new StringBuilder(value.Length);
            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                if (c != '\\' || i + 1 >= value.Length)
                {
                    builder.Append(c);
                    continue;
                }

                var next = value[++i];
                builder.Append(next switch
                {
                    'n' => '\n',
                    'r' => '\r',
                    't' => '\t',
                    '"' => '"',
                    '\\' => '\\',
                    _ => next
                });
            }

            return builder.ToString();
        }
    }
}
