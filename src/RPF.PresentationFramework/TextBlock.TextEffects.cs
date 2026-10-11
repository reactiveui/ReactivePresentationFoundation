// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

using InlineTextEffect = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;
using InlineTextEffectRange = System.Windows.Controls.TextEffectRenderSupport.TextEffectRange;

namespace System.Windows.Controls;

/// <summary>Captures leaf-scoped text effects and divides appearance ranges before shaping.</summary>
public partial class TextBlock
{
    /// <summary>Resolves the last non-null foreground in the collection's painting order.</summary>
    /// <param name="foreground">The leaf's normal foreground.</param>
    /// <param name="effects">The ordered active effects.</param>
    /// <returns>The brush used exclusively by the glyphs.</returns>
    private static Brush ResolveInlineEffectForeground(Brush foreground, InlineTextEffect[] effects) => TextEffectRenderSupport.ResolveForeground(foreground, effects);

    /// <summary>Partitions the source at effect boundaries before measurement and shaping.</summary>
    /// <param name="start">The appended UTF-16 start.</param>
    /// <param name="end">The appended UTF-16 end.</param>
    /// <param name="style">The effective appearance.</param>
    /// <param name="container">The embedded visual container.</param>
    /// <param name="ranges">The captured glyph ranges.</param>
    /// <param name="decorations">The independent decoration scopes.</param>
    /// <param name="effectRange">The absolute symbol start and captured leaf effects.</param>
    private static void AppendInlineEffectRanges(
        int start,
        int end,
        InlineLayoutStyle style,
        InlineUIContainer? container,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] decorations,
        InlineTextEffectRange? effectRange)
    {
        if (effectRange is null || effectRange.Effects.Length == 0)
        {
            AppendInlineEffectRange(start, end, style, container, ranges, decorations, []);
            return;
        }

        List<int> boundaries = [start, end];
        foreach (var effect in effectRange.Effects)
        {
            if (effect.End <= effect.Start)
            {
                continue;
            }

            AddInlineEffectBoundary(boundaries, start, end, (long)effect.Start - effectRange.Position + start);
            AddInlineEffectBoundary(boundaries, start, end, (long)effect.End - effectRange.Position + start);
        }

        boundaries.Sort();
        for (var index = 1; index < boundaries.Count; index++)
        {
            var segmentStart = boundaries[index - 1];
            var segmentEnd = boundaries[index];
            if (segmentEnd <= segmentStart)
            {
                continue;
            }

            var effects = GetActiveInlineEffects(effectRange, segmentStart - start);
            AppendInlineEffectRange(segmentStart, segmentEnd, style, container, ranges, decorations, effects);
        }
    }

    /// <summary>Appends a uniform glyph range without allocating partition edges for ordinary text.</summary>
    /// <param name="start">The visible range start.</param>
    /// <param name="end">The exclusive visible end.</param>
    /// <param name="style">The captured appearance.</param>
    /// <param name="container">The embedded container, if any.</param>
    /// <param name="ranges">The captured glyph ranges.</param>
    /// <param name="decorations">The independent decoration scopes.</param>
    /// <param name="effects">The ordered active effects.</param>
    private static void AppendInlineEffectRange(
        int start,
        int end,
        InlineLayoutStyle style,
        InlineUIContainer? container,
        List<InlineLayoutRange> ranges,
        InlineDecoration[] decorations,
        InlineTextEffect[] effects)
    {
        if (CanCoalesceInlineEffectRange(ranges, container, style, effects))
        {
            ranges[^1].End = end;
            AppendLayoutDecorationSlice(ranges[^1], start, end, decorations);
            return;
        }

        var range = new InlineLayoutRange(start, end, style, container, container?.Child) { Effects = effects };
        AppendLayoutDecorationSlice(range, start, end, decorations);
        ranges.Add(range);
    }

    /// <summary>Preserves shaping across adjacent leaves with identical active effect identities.</summary>
    /// <param name="ranges">The existing glyph ranges.</param>
    /// <param name="container">The embedded container, if any.</param>
    /// <param name="style">The appended appearance.</param>
    /// <param name="effects">The appended ordered effects.</param>
    /// <returns>Whether the previous range can contain the appended glyphs.</returns>
    private static bool CanCoalesceInlineEffectRange(List<InlineLayoutRange> ranges, InlineUIContainer? container, InlineLayoutStyle style, InlineTextEffect[] effects) =>
        container is null && ranges.Count > 0 && ranges[^1] is { Container: null } previous && previous.Style == style && previous.Effects.AsSpan().SequenceEqual(effects);

    /// <summary>Adds an effect edge only when it divides the current leaf's content.</summary>
    /// <param name="boundaries">The visible partition edges.</param>
    /// <param name="start">The leaf start.</param>
    /// <param name="end">The leaf end.</param>
    /// <param name="boundary">The source edge mapped to the combined UTF-16 content.</param>
    private static void AddInlineEffectBoundary(List<int> boundaries, int start, int end, long boundary)
    {
        if (boundary <= start || boundary >= end)
        {
            return;
        }

        boundaries.Add((int)boundary);
    }

    /// <summary>Retains active entries, including duplicate references, in collection order.</summary>
    /// <param name="range">The leaf's captured effects and absolute symbol start.</param>
    /// <param name="offset">The UTF-16 offset within the leaf.</param>
    /// <returns>The effects covering this half-open segment.</returns>
    private static InlineTextEffect[] GetActiveInlineEffects(InlineTextEffectRange? range, int offset) => TextEffectRenderSupport.GetActive(range, offset);
}
