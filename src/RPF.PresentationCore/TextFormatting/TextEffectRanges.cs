// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/TextStore.cs.

namespace System.Windows.Media.TextFormatting;

/// <summary>Splits a stretch of text at the boundaries of the text effects that cover it, so that each part has one set of active effects.</summary>
internal static class TextEffectRanges
{
    /// <summary>Splits a stretch of text.</summary>
    /// <param name="effects">The text effects of the run.</param>
    /// <param name="first">The text effect index of the first character of the stretch.</param>
    /// <param name="length">The number of characters of the stretch.</param>
    /// <returns>The parts in order with the effects active in each, which is null for a part that no effect covers.</returns>
    internal static List<(int Start, int Length, TextEffect[]? Active)> Split(TextEffectCollection effects, long first, int length)
    {
        var end = first + length;
        List<long> bounds = [first, end];
        foreach (var effect in effects)
        {
            AddBound(bounds, effect.PositionStart, first, end);
            AddBound(bounds, (long)effect.PositionStart + effect.PositionCount, first, end);
        }

        bounds.Sort();
        List<(int Start, int Length, TextEffect[]? Active)> parts = [];
        for (var index = 0; index + 1 < bounds.Count; index++)
        {
            if (bounds[index] == bounds[index + 1])
            {
                continue;
            }

            parts.Add(((int)(bounds[index] - first), (int)(bounds[index + 1] - bounds[index]), GetActive(effects, bounds[index])));
        }

        return parts;
    }

    /// <summary>Adds a boundary that lies inside the stretch.</summary>
    /// <param name="bounds">The boundaries.</param>
    /// <param name="position">The candidate position.</param>
    /// <param name="first">The start of the stretch.</param>
    /// <param name="end">The end of the stretch.</param>
    private static void AddBound(List<long> bounds, long position, long first, long end)
    {
        if (position <= first || position >= end)
        {
            return;
        }

        bounds.Add(position);
    }

    /// <summary>Collects the effects that cover a position, in the order of the collection.</summary>
    /// <param name="effects">The text effects.</param>
    /// <param name="position">The text effect index.</param>
    /// <returns>The active effects, or null when there are none.</returns>
    private static TextEffect[]? GetActive(TextEffectCollection effects, long position)
    {
        List<TextEffect>? active = null;
        foreach (var effect in effects)
        {
            if (position >= effect.PositionStart && position < (long)effect.PositionStart + effect.PositionCount)
            {
                (active ??= []).Add(effect);
            }
        }

        return active?.ToArray();
    }
}
