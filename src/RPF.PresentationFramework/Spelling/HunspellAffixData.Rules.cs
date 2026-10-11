// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Spelling;

/// <content>The <c>BREAK</c>, <c>COMPOUNDRULE</c> and <c>PHONE</c> settings.</content>
internal sealed partial class HunspellAffixData
{
    /// <summary>The number of fields of a <c>PHONE</c> line that holds a rule: the keyword, the rule and its replacement.</summary>
    private const int PhoneFields = 3;

    /// <summary>The break patterns of a dictionary that has no <c>BREAK</c> line: a hyphen inside a word, at its start and at its end.</summary>
    private static readonly string[] DefaultBreaks = ["-", "^-", "-$"];

    /// <summary>The break patterns the file lists.</summary>
    private readonly List<string> _breaks = [];

    /// <summary>The rules of the phonetic table in the order of the file.</summary>
    private readonly List<(string Rule, string Replacement)> _phoneRules = [];

    /// <summary>Whether the file has a <c>BREAK</c> line.</summary>
    private bool _breakConfigured;

    /// <summary>Whether the file has a <c>COMPOUNDRULE</c> line.</summary>
    private bool _compoundRuleConfigured;

    /// <summary>Gets the patterns at which a word that is not in the list is broken into parts that are checked on their own.</summary>
    internal string[] BreakPatterns { get; private set; } = DefaultBreaks;

    /// <summary>Gets the rules that the parts of a compound word follow, which are written as flags.</summary>
    internal List<HunspellCompoundRule> CompoundRules { get; } = [];

    /// <summary>Gets the phonetic table, or null when the file has none.</summary>
    internal HunspellPhoneTable? Phone { get; private set; }

    /// <summary>Adds the value of a <c>BREAK</c> line. The first line gives the number of patterns when its value is a number, and <c>BREAK 0</c> turns breaking off.</summary>
    /// <param name="value">The value.</param>
    internal void AddBreak(string value)
    {
        var first = !_breakConfigured;
        _breakConfigured = true;
        if (first && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            BreakPatterns = [];
            return;
        }

        _breaks.Add(value);
        BreakPatterns = [.. _breaks];
    }

    /// <summary>Adds the value of a <c>COMPOUNDRULE</c> line. The first line gives the number of rules when its value is a number.</summary>
    /// <param name="value">The value.</param>
    internal void AddCompoundRule(string value)
    {
        var first = !_compoundRuleConfigured;
        _compoundRuleConfigured = true;
        if (first && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out _))
        {
            return;
        }

        if (HunspellCompoundRule.Parse(value, this) is { } rule)
        {
            CompoundRules.Add(rule);
        }
    }

    /// <summary>Adds a <c>PHONE</c> line that holds a rule; the line that only gives the number of rules has one value and is skipped.</summary>
    /// <param name="fields">The fields of the line, with the keyword first.</param>
    internal void AddPhoneRule(string[] fields)
    {
        if (fields.Length < PhoneFields)
        {
            return;
        }

        _phoneRules.Add((fields[1], fields[PhoneFields - 1]));
    }

    /// <summary>Builds the phonetic table once the file has been read.</summary>
    internal void PreparePhone()
    {
        if (_phoneRules.Count > 0)
        {
            Phone = new(_phoneRules);
        }
    }
}
