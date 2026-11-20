// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>A position between two characters of the text of a fixed document: a page, a glyph element of the page and an offset in its Unicode string.</summary>
/// <param name="Page">The index of the page in the document or document sequence.</param>
/// <param name="Run">The index of the text run on the page.</param>
/// <param name="Offset">The number of characters before the position in the run.</param>
internal readonly record struct FixedTextPosition(int Page, int Run, int Offset) : IComparable<FixedTextPosition>
{
    /// <summary>Compares two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when the first position is before the second.</returns>
    public static bool operator <(FixedTextPosition left, FixedTextPosition right) => left.CompareTo(right) < 0;

    /// <summary>Compares two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when the first position is after the second.</returns>
    public static bool operator >(FixedTextPosition left, FixedTextPosition right) => left.CompareTo(right) > 0;

    /// <summary>Compares two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when the first position is not after the second.</returns>
    public static bool operator <=(FixedTextPosition left, FixedTextPosition right) => left.CompareTo(right) <= 0;

    /// <summary>Compares two positions.</summary>
    /// <param name="left">The first position.</param>
    /// <param name="right">The second position.</param>
    /// <returns>True when the first position is not before the second.</returns>
    public static bool operator >=(FixedTextPosition left, FixedTextPosition right) => left.CompareTo(right) >= 0;

    /// <inheritdoc/>
    public int CompareTo(FixedTextPosition other)
    {
        var page = Page.CompareTo(other.Page);
        if (page != 0)
        {
            return page;
        }

        var run = Run.CompareTo(other.Run);
        return run != 0 ? run : Offset.CompareTo(other.Offset);
    }
}
