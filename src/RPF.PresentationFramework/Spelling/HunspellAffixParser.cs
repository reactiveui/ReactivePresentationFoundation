// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;

namespace RPF.Presentation.Spelling;

/// <summary>Reads Hunspell affix files.</summary>
internal static class HunspellAffixParser
{
    /// <summary>The marker of a line that starts a rule group.</summary>
    private const string PrefixKeyword = "PFX";

    /// <summary>The marker of a line that starts or adds to a suffix rule group.</summary>
    private const string SuffixKeyword = "SFX";

    /// <summary>The character that starts the flags that follow an added text.</summary>
    private const char ContinuationSeparator = '/';

    /// <summary>The marker of an empty text in a rule.</summary>
    private const string EmptyText = "0";

    /// <summary>The marker of a group that combines with groups of the other kind.</summary>
    private const string CrossProductYes = "Y";

    /// <summary>The number of fields of the line that starts a rule group.</summary>
    private const int GroupHeaderFields = 4;

    /// <summary>The index of the field that holds the text a rule strips.</summary>
    private const int StripField = 2;

    /// <summary>The index of the field that holds the text a rule adds.</summary>
    private const int AddField = 3;

    /// <summary>The index of the field that holds the condition of a rule.</summary>
    private const int ConditionField = 4;

    /// <summary>The number of fields of a replacement line.</summary>
    private const int ReplacementFields = 3;

    /// <summary>The characters that separate the fields of a line.</summary>
    private static readonly char[] Separators = [' ', '\t'];

    /// <summary>Reads an affix file.</summary>
    /// <param name="bytes">The content of the file.</param>
    /// <returns>The data, or null when the file asks for an encoding this runtime has no support for.</returns>
    internal static HunspellAffixData? Parse(ReadOnlySpan<byte> bytes)
    {
        var encoding = ResolveEncoding(DetectEncodingName(bytes));
        if (encoding is null)
        {
            return null;
        }

        var data = new HunspellAffixData { Encoding = encoding };
        var groups = new Dictionary<string, bool>(StringComparer.Ordinal);
        var mapHeaderRead = false;
        var text = encoding.GetString(bytes).TrimStart('\uFEFF');
        foreach (var rawLine in text.Split('\n'))
        {
            var fields = rawLine.Trim().Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length > 0 && fields[0][0] != '#')
            {
                if (IsMapHeader(fields, mapHeaderRead))
                {
                    mapHeaderRead = true;
                    continue;
                }

                ApplyLine(data, fields, groups);
            }
        }

        data.PrepareConversions();
        data.PreparePhone();
        return data;
    }

    /// <summary>Checks for the count line that starts a MAP table.</summary>
    /// <param name="fields">The fields of the line.</param>
    /// <param name="headerRead">Whether the table header has already been read.</param>
    /// <returns>Whether the line is the MAP header.</returns>
    private static bool IsMapHeader(string[] fields, bool headerRead) =>
        !headerRead && fields.Length > 1 && fields[0] == "MAP" && int.TryParse(fields[1], out _);

    /// <summary>Finds the encoding a file asks for with its <c>SET</c> line.</summary>
    /// <param name="bytes">The content of the file.</param>
    /// <returns>The name of the encoding, or null when the file does not say.</returns>
    private static string? DetectEncodingName(ReadOnlySpan<byte> bytes)
    {
        foreach (var rawLine in Encoding.Latin1.GetString(bytes).Split('\n'))
        {
            var fields = rawLine.Trim().Split(Separators, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length > 1 && fields[0] == "SET")
            {
                return fields[1];
            }
        }

        return null;
    }

    /// <summary>Finds the encoding with a name from an affix file.</summary>
    /// <param name="name">The name, or null for the default.</param>
    /// <returns>The encoding, or null when this runtime does not have it.</returns>
    private static Encoding? ResolveEncoding(string? name)
    {
        if (name is null)
        {
            return Encoding.Latin1;
        }

        var normalized = name.ToUpperInvariant();
        if (normalized is "UTF-8" or "UTF8")
        {
            return new UTF8Encoding(false);
        }

        normalized = normalized.Replace("ISO8859-", "ISO-8859-", StringComparison.Ordinal).Replace("MICROSOFT-CP", "WINDOWS-", StringComparison.Ordinal);
        try
        {
            return Encoding.GetEncoding(normalized);
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Applies one line of the affix file.</summary>
    /// <param name="data">The data that collects the settings.</param>
    /// <param name="fields">The fields of the line.</param>
    /// <param name="groups">The groups that were started, by kind and flag, with whether they combine with the other kind.</param>
    private static void ApplyLine(HunspellAffixData data, string[] fields, Dictionary<string, bool> groups)
    {
        var keyword = fields[0];
        if (keyword is PrefixKeyword or SuffixKeyword)
        {
            ApplyRuleLine(data, fields, groups);
            return;
        }

        if (data.SetSwitch(keyword))
        {
            return;
        }

        if (fields.Length < ReplacementFields - 1)
        {
            return;
        }

        var value = fields[1];
        if (data.SetFlagOption(keyword, value) || data.SetNumber(keyword, value))
        {
            return;
        }

        ApplySetting(data, fields, keyword, value);
    }

    /// <summary>Applies a line that sets an option that is no flag.</summary>
    /// <param name="data">The data that collects the settings.</param>
    /// <param name="fields">The fields of the line.</param>
    /// <param name="keyword">The option.</param>
    /// <param name="value">The first value of the option.</param>
    private static void ApplySetting(HunspellAffixData data, string[] fields, string keyword, string value)
    {
        if (keyword is "ICONV" or "OCONV")
        {
            AddConversion(data, fields, keyword, value);
            return;
        }

        if (keyword == "REP")
        {
            AddReplacement(data, fields);
            return;
        }

        if (keyword == "MAP")
        {
            HunspellMapParser.Add(data.RelatedMaps, value);
            return;
        }

        if (keyword == "FLAG")
        {
            data.SetFlagFormat(ParseFlagFormat(value));
            return;
        }

        if (keyword == "COMPOUNDMIN")
        {
            data.SetCompoundMin(value);
            return;
        }

        if (keyword == "LANG")
        {
            data.Culture = ResolveCulture(value);
            data.SetLanguageCode(value);
            return;
        }

        ApplyRuleSetting(data, fields, keyword, value);
    }

    /// <summary>Applies a line that sets the break points, the compound rules or the phonetic table.</summary>
    /// <param name="data">The data that collects the settings.</param>
    /// <param name="fields">The fields of the line.</param>
    /// <param name="keyword">The option.</param>
    /// <param name="value">The first value of the option.</param>
    private static void ApplyRuleSetting(HunspellAffixData data, string[] fields, string keyword, string value)
    {
        if (keyword == "BREAK")
        {
            data.AddBreak(value);
            return;
        }

        if (keyword == "COMPOUNDRULE")
        {
            data.AddCompoundRule(value);
            return;
        }

        if (keyword == "PHONE")
        {
            data.AddPhoneRule(fields);
            return;
        }

        if (keyword == "COMPOUNDSYLLABLE")
        {
            data.SetCompoundSyllable(fields);
            return;
        }

        if (keyword == "SYLLABLENUM")
        {
            data.SetSyllableNumbering();
            return;
        }

        if (keyword == "CHECKCOMPOUNDPATTERN")
        {
            data.AddCompoundPattern(fields);
            return;
        }

        ApplyTextSetting(data, keyword, value);
    }

    /// <summary>Adds one input or output conversion with its word-boundary markers.</summary>
    /// <param name="data">The dictionary settings.</param>
    /// <param name="fields">The fields of the conversion line.</param>
    /// <param name="keyword">The conversion kind.</param>
    /// <param name="value">The pattern.</param>
    private static void AddConversion(HunspellAffixData data, string[] fields, string keyword, string value)
    {
        if (fields.Length < ReplacementFields)
        {
            return;
        }

        var pattern = value.AsSpan();
        var atStart = pattern[0] == '_';
        if (atStart)
        {
            pattern = pattern[1..];
        }

        var atEnd = !pattern.IsEmpty && pattern[^1] == '_';
        if (atEnd)
        {
            pattern = pattern[..^1];
        }

        if (pattern.IsEmpty)
        {
            return;
        }

        var conversions = keyword == "ICONV" ? data.InputConversions : data.OutputConversions;
        conversions.Add((pattern.ToString().Replace('_', ' '), fields[ReplacementFields - 1].Replace('_', ' '), atStart, atEnd));
    }

    /// <summary>Applies a line that sets a text option.</summary>
    /// <param name="data">The data that collects the settings.</param>
    /// <param name="keyword">The option.</param>
    /// <param name="value">The value of the option.</param>
    private static void ApplyTextSetting(HunspellAffixData data, string keyword, string value)
    {
        if (keyword == "TRY")
        {
            data.TryCharacters = value;
            return;
        }

        if (keyword == "KEY")
        {
            data.KeyboardRows = value;
            return;
        }

        if (keyword != "WORDCHARS")
        {
            return;
        }

        data.WordCharacters = value;
    }

    /// <summary>Adds the replacement pattern of a <c>REP</c> line; the line that only counts them is skipped.</summary>
    /// <param name="data">The data that collects the settings.</param>
    /// <param name="fields">The fields of the line.</param>
    private static void AddReplacement(HunspellAffixData data, string[] fields)
    {
        if (fields.Length < ReplacementFields)
        {
            return;
        }

        data.Replacements.Add((fields[1], fields[ReplacementFields - 1].Replace('_', ' ')));
    }

    /// <summary>Reads the format of flags that the <c>FLAG</c> option names.</summary>
    /// <param name="value">The value of the option.</param>
    /// <returns>The format.</returns>
    private static HunspellAffixData.FlagFormat ParseFlagFormat(string value) => value.ToUpperInvariant() switch
    {
        "LONG" => HunspellAffixData.FlagFormat.Long,
        "NUM" => HunspellAffixData.FlagFormat.Number,
        _ => HunspellAffixData.FlagFormat.Character,
    };

    /// <summary>Finds the culture for a language code of an affix file.</summary>
    /// <param name="code">The code, such as <c>tr_TR</c>.</param>
    /// <returns>The culture, or the invariant culture when there is none.</returns>
    private static CultureInfo ResolveCulture(string code)
    {
        try
        {
            return CultureInfo.GetCultureInfo(code.Replace('_', '-'));
        }
        catch (CultureNotFoundException)
        {
            return CultureInfo.InvariantCulture;
        }
    }

    /// <summary>Applies a line of a prefix or suffix group.</summary>
    /// <param name="data">The data that collects the rules.</param>
    /// <param name="fields">The fields of the line.</param>
    /// <param name="groups">The groups that were started.</param>
    private static void ApplyRuleLine(HunspellAffixData data, string[] fields, Dictionary<string, bool> groups)
    {
        if (fields.Length < GroupHeaderFields)
        {
            return;
        }

        var isPrefix = fields[0] == PrefixKeyword;
        var groupKey = fields[0] + fields[1];
        if (!groups.ContainsKey(groupKey))
        {
            groups[groupKey] = string.Equals(fields[StripField], CrossProductYes, StringComparison.OrdinalIgnoreCase);
            return;
        }

        var strip = fields[StripField] == EmptyText ? string.Empty : fields[StripField];
        var add = fields[AddField];
        var continuation = Array.Empty<int>();
        var slash = add.IndexOf(ContinuationSeparator, StringComparison.Ordinal);
        if (slash >= 0)
        {
            continuation = data.ParseFlags(add[(slash + 1)..]);
            add = add[..slash];
        }

        add = add == EmptyText ? string.Empty : add;
        var condition = fields.Length > ConditionField ? fields[ConditionField] : ".";
        var flags = data.ParseFlags(fields[1]);
        if (flags.Length == 0)
        {
            return;
        }

        data.AddRule(new(flags[0], isPrefix, groups[groupKey], strip, add, AffixCondition.Parse(condition), continuation));
    }
}
