// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace GtkSidebarOrdering;

/// <summary>Wraps the native ordering with an application shortcut block.</summary>
/// <param name="nativeComparison">Existing native comparison callback.</param>
internal sealed class OrderingPolicy(Comparison<Row> nativeComparison)
{
    /// <summary>Compares rows without changing native comparisons within a section.</summary>
    /// <param name="left">First row.</param>
    /// <param name="right">Second row.</param>
    /// <returns>The ordering sign.</returns>
    internal int Compare(Row left, Row right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        int terminal = left.ConnectToServer.CompareTo(right.ConnectToServer);
        if (terminal != 0)
        {
            return terminal;
        }

        int section = left.Section.CompareTo(right.Section);
        if (section != 0)
        {
            return section;
        }

        // Only application shortcuts in Computer participate in the new block.
        bool leftCustom = left.Section == Section.Computer && left.IsApplication;
        bool rightCustom = right.Section == Section.Computer && right.IsApplication;
        int ownership = leftCustom.CompareTo(rightCustom);
        if (ownership != 0)
        {
            return ownership;
        }

        return leftCustom ? left.InsertionIndex.CompareTo(right.InsertionIndex) : nativeComparison(left, right);
    }
}
