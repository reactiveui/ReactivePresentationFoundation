using System.Text;

namespace ThemeDictionaryGenerator;

/// <summary>A parsed markup extension such as {Binding Path=IsChecked, RelativeSource={RelativeSource Self}}.</summary>
internal sealed class MarkupExtensionText
{
    public string Name { get; init; } = string.Empty;

    public List<string> Positional { get; } = [];

    public Dictionary<string, string> Named { get; } = new(StringComparer.Ordinal);

    public static bool IsMarkup(string text) => text.Length > 1 && text[0] == '{' && text[1] != '}' && text[^1] == '}';

    public static MarkupExtensionText Parse(string text)
    {
        var inner = text[1..^1].Trim();
        var space = inner.IndexOfAny([' ', '\t', '\r', '\n']);
        var name = space < 0 ? inner : inner[..space];
        var rest = space < 0 ? string.Empty : inner[(space + 1)..].Trim();
        var ext = new MarkupExtensionText { Name = name };
        foreach (var part in SplitTopLevel(rest, ','))
        {
            var trimmed = part.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            var eq = IndexOfTopLevel(trimmed, '=');
            if (eq > 0 && !trimmed.StartsWith('{'))
            {
                ext.Named[trimmed[..eq].Trim()] = Unquote(trimmed[(eq + 1)..].Trim());
            }
            else
            {
                ext.Positional.Add(Unquote(trimmed));
            }
        }

        return ext;
    }

    public static string Unquote(string value) =>
        value.Length >= 2 && (value[0] == '\'' && value[^1] == '\'' || value[0] == '"' && value[^1] == '"') ? value[1..^1] : value;

    public static List<string> SplitTopLevel(string text, char separator)
    {
        var parts = new List<string>();
        var depth = 0;
        var quote = '\0';
        var sb = new StringBuilder();
        foreach (var c in text)
        {
            if (quote != '\0')
            {
                if (c == quote)
                {
                    quote = '\0';
                }
            }
            else if (c is '\'' or '"')
            {
                quote = c;
            }
            else if (c == '{')
            {
                depth++;
            }
            else if (c == '}')
            {
                depth--;
            }
            else if (c == separator && depth == 0)
            {
                parts.Add(sb.ToString());
                _ = sb.Clear();
                continue;
            }

            _ = sb.Append(c);
        }

        parts.Add(sb.ToString());
        return parts;
    }

    public static int IndexOfTopLevel(string text, char c)
    {
        var depth = 0;
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '{')
            {
                depth++;
            }
            else if (text[i] == '}')
            {
                depth--;
            }
            else if (text[i] == c && depth == 0)
            {
                return i;
            }
        }

        return -1;
    }

    public string? Get(string name, int positionalIndex = -1)
    {
        if (Named.TryGetValue(name, out var value))
        {
            return value;
        }

        return positionalIndex >= 0 && positionalIndex < Positional.Count ? Positional[positionalIndex] : null;
    }
}
