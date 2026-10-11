// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Spelling;

/// <summary>Reads the related-character groups of a Hunspell MAP table.</summary>
internal static class HunspellMapParser
{
    /// <summary>The width of a supplementary Unicode scalar in UTF-16.</summary>
    private const int PairWidth = 2;

    /// <summary>Adds a group, ignoring malformed or trivial groups.</summary>
    /// <param name="maps">The groups to update.</param>
    /// <param name="value">The group as written in the affix file.</param>
    internal static void Add(List<string[]> maps, string value)
    {
        var parts = new List<string>();
        for (var index = 0; index < value.Length;)
        {
            var length = LengthOfPart(value, index);
            if (length == 0)
            {
                return;
            }

            var parenthesized = value[index] == '(';
            parts.Add(parenthesized ? value[(index + 1)..(index + length - 1)] : value[index..(index + length)]);
            index += length;
        }

        if (parts.Count <= 1)
        {
            return;
        }

        maps.Add([.. parts]);
    }

    /// <summary>Finds the length of a group member, including parentheses when present.</summary>
    /// <param name="value">The source group.</param>
    /// <param name="index">The member's first character.</param>
    /// <returns>The number of UTF-16 units, or zero for malformed parentheses.</returns>
    private static int LengthOfPart(string value, int index)
    {
        if (value[index] != '(')
        {
            return char.IsSurrogatePair(value, index) ? PairWidth : 1;
        }

        var close = value.IndexOf(')', index + 1);
        return close <= index + 1 ? 0 : close - index + 1;
    }
}
