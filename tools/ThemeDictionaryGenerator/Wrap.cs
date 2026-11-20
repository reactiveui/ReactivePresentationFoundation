using System.Text;

namespace ThemeDictionaryGenerator;

internal sealed partial class Generator
{
    private const int MaxLine = 180;
    private const string Step = "    ";

    /// <summary>Gets how many lines a statement takes once it is written.</summary>
    internal static int WrapLineCount(string statement)
    {
        var expanded = new StringBuilder();
        var inToken = false;
        foreach (var c in statement)
        {
            if (c == '\u0001')
            {
                inToken = true;
                _ = expanded.Append("ConstantNameXX");
            }
            else if (c == '\u0002')
            {
                inToken = false;
            }
            else if (!inToken)
            {
                _ = expanded.Append(c);
            }
        }

        return Wrap(expanded.ToString(), Step + Step).Count;
    }

    /// <summary>Breaks a statement that is too long at the commas of its outermost argument list or initializer.</summary>
    private static List<string> Wrap(string statement, string indent)
    {
        var result = new List<string>();
        WrapInto(result, statement, indent);
        return result;
    }

    private static void WrapInto(List<string> result, string text, string indent)
    {
        if (indent.Length + text.Length <= MaxLine)
        {
            result.Add(indent + text);
            return;
        }

        var (open, close, brace) = FindGroup(text);
        if (open < 0)
        {
            result.Add(indent + text);
            return;
        }

        var head = text[..(open + (brace ? 0 : 1))].TrimEnd();
        var inner = text[(open + 1)..close];
        var tail = text[(close + (brace ? 0 : 0))..];
        var args = SplitArguments(inner).Select(static a => a.Trim()).Where(static a => a.Length > 0).ToList();
        if (args.Count == 0)
        {
            result.Add(indent + text);
            return;
        }

        if (brace)
        {
            WrapInto(result, head, indent);
            result.Add(indent + "{");
            for (var i = 0; i < args.Count; i++)
            {
                WrapInto(result, args[i] + (i < args.Count - 1 ? "," : string.Empty), indent + Step);
            }

            WrapInto(result, tail, indent);
            return;
        }

        WrapInto(result, head, indent);
        for (var i = 0; i < args.Count; i++)
        {
            WrapInto(result, args[i] + (i < args.Count - 1 ? "," : tail), indent + Step);
        }
    }

    private static List<string> SplitArguments(string text)
    {
        var parts = new List<string>();
        var depth = 0;
        var quote = '\0';
        var start = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0')
            {
                if (c == '\\')
                {
                    i++;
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
            else if (c is '(' or '{' or '[')
            {
                depth++;
            }
            else if (c is ')' or '}' or ']')
            {
                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }

        parts.Add(text[start..]);
        return parts;
    }

    /// <summary>Finds the first group of parentheses or braces of the text that holds the most of it.</summary>
    private static (int Open, int Close, bool Brace) FindGroup(string text)
    {
        var best = (Open: -1, Close: -1, Brace: false);
        var bestLength = 0;
        var depth = 0;
        var quote = '\0';
        var stack = new Stack<int>();
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quote != '\0')
            {
                if (c == '\\')
                {
                    i++;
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
            else if (c is '(' or '{')
            {
                stack.Push(i);
                depth++;
            }
            else if (c is ')' or '}')
            {
                if (stack.Count == 0)
                {
                    continue;
                }

                var open = stack.Pop();
                depth--;
                if (depth == 0 && i - open > bestLength)
                {
                    bestLength = i - open;
                    best = (open, i, c == '}');
                }
            }
        }

        _ = new StringBuilder();
        return best;
    }
}
