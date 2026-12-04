// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace System.Windows.Media.TextFormatting;

/// <summary>The breaker of last resort: every cluster boundary of the run is a boundary, as for a system that has no dictionary for the script.</summary>
internal sealed class ClusterComplexScriptBreaker : IComplexScriptBreaker
{
    /// <summary>Gets the only instance.</summary>
    internal static ClusterComplexScriptBreaker Instance { get; } = new();

    /// <inheritdoc/>
    public bool TryFindBoundaries(ReadOnlySpan<char> text, List<int> boundaries)
    {
        var position = StringInfo.GetNextTextElementLength(text);
        while (position > 0 && position < text.Length)
        {
            boundaries.Add(position);
            position += StringInfo.GetNextTextElementLength(text[position..]);
        }

        return true;
    }
}
