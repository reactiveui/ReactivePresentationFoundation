using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ThemeDictionaryGenerator;

/// <summary>A method of the generated class.</summary>
internal sealed class MethodW(string name, string returnType, string summary)
{
    private int _counter;

    public string Name { get; } = name;

    public string ReturnType { get; set; } = returnType;

    public string Summary { get; } = summary;

    public List<(string Type, string Name, string Doc)> Params { get; } = [];

    public List<string> Lines { get; } = [];

    public int Statements { get; private set; }

    public bool UsesInstance { get; set; }

    public List<MethodW> Calls { get; } = [];

    public bool IsInstance { get; set; }

    public int Counter
    {
        get => _counter;
        set => _counter = value;
    }

    public string NewVar(string prefix) => prefix + (++_counter).ToString(CultureInfo.InvariantCulture);

    public void Add(string line)
    {
        Lines.Add(line);
        Statements += Generator.WrapLineCount(line);
    }

    public void Call(MethodW callee) => Calls.Add(callee);
}

/// <summary>Collects the literals of the generated code so that repeated ones become constants.</summary>
internal sealed partial class Interner
{
    private const char Start = '\u0001';
    private const char End = '\u0002';
    private static readonly Regex Token = TokenRegex();

    private readonly Dictionary<string, int> _stringIndex = new(StringComparer.Ordinal);
    private readonly List<string> _strings = [];
    private readonly Dictionary<string, int> _numberIndex = new(StringComparer.Ordinal);
    private readonly List<(string Kind, double Value)> _numbers = [];

    [GeneratedRegex("\u0001([SN])(\\d+)\u0002")]
    private static partial Regex TokenRegex();

    public string Str(string value)
    {
        if (!_stringIndex.TryGetValue(value, out var index))
        {
            index = _strings.Count;
            _strings.Add(value);
            _stringIndex[value] = index;
        }

        return $"{Start}S{index}{End}";
    }

    public string Num(double value, string kind)
    {
        var key = kind + value.ToString("R", CultureInfo.InvariantCulture);
        if (!_numberIndex.TryGetValue(key, out var index))
        {
            index = _numbers.Count;
            _numbers.Add((kind, value));
            _numberIndex[key] = index;
        }

        return $"{Start}N{index}{End}";
    }

    /// <summary>Counts the uses of each literal in the code.</summary>
    public int[] CountStrings(IEnumerable<string> lines)
    {
        var counts = new int[_strings.Count];
        foreach (var line in lines)
        {
            foreach (Match m in Token.Matches(line))
            {
                if (m.Groups[1].Value == "S")
                {
                    counts[int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)]++;
                }
            }
        }

        return counts;
    }

    /// <summary>Resolves the tokens of a line to literals or constant names.</summary>
    public string Resolve(string line, ConstantTable table) =>
        line.IndexOf(Start, StringComparison.Ordinal) < 0
            ? line
            : Token.Replace(line, m => m.Groups[1].Value == "S"
                ? table.StringUse(int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture))
                : table.NumberUse(int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture)));

    public ConstantTable BuildTable(IEnumerable<string> lines)
    {
        var counts = CountStrings(lines);
        return new ConstantTable(this, counts);
    }

    public HashSet<string> ResourceKeys { get; } = new(StringComparer.Ordinal);

    public Func<string, bool>? ForceConstant { get; set; }

    internal string StringAt(int index) => _strings[index];

    internal (string Kind, double Value) NumberAt(int index) => _numbers[index];

    internal int NumberCount => _numbers.Count;

    internal int StringCount => _strings.Count;
}

/// <summary>Maps the literals to constant names.</summary>
internal sealed class ConstantTable
{
    private const int MinimumUses = 3;
    private const int LongText = 100;
    private const int ChunkLength = 90;
    private readonly Interner _interner;
    private readonly int[] _counts;
    private readonly Dictionary<int, string> _stringConstants = [];
    private readonly Dictionary<int, string> _numberConstants = [];
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);

    public ConstantTable(Interner interner, int[] counts)
    {
        _interner = interner;
        _counts = counts;
        for (var i = 0; i < counts.Length; i++)
        {
            if (counts[i] >= MinimumUses || interner.StringAt(i).Length > LongText || (interner.ForceConstant?.Invoke(interner.StringAt(i)) ?? false))
            {
                var text = interner.StringAt(i);
                // Keep valid XAML keys intact in their own scope, including long names
                // that would otherwise be truncated or acquire a numeric suffix.
                _stringConstants[i] = interner.ResourceKeys.Contains(text) && text.Length > 0
                    && text != "ResourceKeys" && char.IsAsciiLetterUpper(text[0])
                    && text.All(static c => char.IsAsciiLetterOrDigit(c) || c == '_')
                    ? "ResourceKeys." + text
                    : Unique(StringName(text, i));
            }
        }

        for (var i = 0; i < interner.NumberCount; i++)
        {
            var (kind, value) = interner.NumberAt(i);
            if (!IsTrivial(kind, value))
            {
                _numberConstants[i] = Unique(NumberName(kind, value));
            }
        }
    }

    public IEnumerable<(string Name, string Type, string Value, string Doc, bool IsResourceKey)> Constants()
    {
        foreach (var (index, name) in _stringConstants.OrderBy(p => p.Key))
        {
            var text = _interner.StringAt(index);
            if (name.StartsWith("ResourceKeys.", StringComparison.Ordinal))
            {
                yield return (text, "string", $"nameof({text})", $"The resource key {text}.", true);
            }
            else
            {
                yield return (name, "string", QuoteLong(text), StringDoc(text, index), false);
            }
        }

        foreach (var (index, name) in _numberConstants.OrderBy(p => p.Key))
        {
            var (kind, value) = _interner.NumberAt(index);
            yield return (name, kind, NumberLiteral(kind, value), $"The number {NumberText(value)} as {(kind == "int" ? "an integer" : "a " + kind)} value.", false);
        }
    }

    public string StringUse(int index) => _stringConstants.TryGetValue(index, out var name) ? name : Quote(_interner.StringAt(index));

    public string NumberUse(int index)
    {
        if (_numberConstants.TryGetValue(index, out var name))
        {
            return name;
        }

        var (kind, value) = _interner.NumberAt(index);
        return NumberLiteral(kind, value);
    }

    public static string QuoteLong(string text)
    {
        if (text.Length <= LongText)
        {
            return Quote(text);
        }

        var parts = new List<string>();
        var start = 0;
        while (start < text.Length)
        {
            var end = Math.Min(start + ChunkLength, text.Length);
            var space = end < text.Length ? text.LastIndexOf(' ', end - 1, end - start) : -1;
            if (space > start)
            {
                end = space + 1;
            }

            parts.Add(Quote(text[start..end]));
            start = end;
        }

        return string.Join(" +\n", parts);
    }

    public static string Quote(string text)
    {
        var sb = new StringBuilder("\"");
        foreach (var c in text)
        {
            switch (c)
            {
                case '\\': _ = sb.Append("\\\\"); break;
                case '"': _ = sb.Append("\\\""); break;
                case '\n': _ = sb.Append("\\n"); break;
                case '\r': _ = sb.Append("\\r"); break;
                case '\t': _ = sb.Append("\\t"); break;
                default:
                    if (c < 0x20 || c > 0x7e)
                    {
                        _ = sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        _ = sb.Append(c);
                    }

                    break;
            }
        }

        return sb.Append('"').ToString();
    }

    private static bool IsTrivial(string kind, double value) =>
        value == 0 || value == 1 || value == -1;

    private static string NumberLiteral(string kind, double value)
    {
        var text = NumberText(value);
        return kind switch
        {
            "double" => text.Contains('.', StringComparison.Ordinal) || text.Contains('E', StringComparison.Ordinal) ? text : text + ".0",
            "float" => (text.Contains('.', StringComparison.Ordinal) ? text : text + ".0") + "f",
            _ => text,
        };
    }

    private static string NumberText(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    private string Unique(string name)
    {
        var candidate = name;
        var n = 2;
        while (!_names.Add(candidate))
        {
            candidate = name + n.ToString(CultureInfo.InvariantCulture);
            n++;
        }

        return candidate;
    }

    private static string NumberName(string kind, double value)
    {
        var text = NumberText(value).Replace("-", "Minus", StringComparison.Ordinal).Replace(".", "_", StringComparison.Ordinal).Replace("+", string.Empty, StringComparison.Ordinal);
        return char.ToUpperInvariant(kind[0]) + kind[1..] + text;
    }

    private static string StringName(string text, int index)
    {
        var sb = new StringBuilder();
        var upper = true;
        foreach (var c in text)
        {
            if (c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                _ = sb.Append(upper ? char.ToUpperInvariant(c) : c);
                upper = false;
            }
            else if (c == '_')
            {
                _ = sb.Append('_');
                upper = true;
            }
            else
            {
                upper = true;
            }

            if (sb.Length >= 28)
            {
                break;
            }
        }

        return sb.Length == 0 || text.Any(c => c > 0x7e) ? "Text" + index.ToString(CultureInfo.InvariantCulture) : "Text" + sb;
    }

    private static string StringDoc(string text, int index)
    {
        var safe = text.All(c => c is >= ' ' and <= '~' && c is not '<' and not '>' and not '&') && text.Length > 0 && text.Length <= 80 && text.Count(char.IsLetter) * 2 >= text.Length;
        return safe ? $"The text {text}." : $"The text value number {index.ToString(CultureInfo.InvariantCulture)}.";
    }
}
