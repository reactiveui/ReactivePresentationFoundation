// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Captures leaf-scoped text effects and divides appearance ranges before shaping.</summary>
public partial class TextBlock
{
    /// <summary>Resolves the last non-null foreground in the collection's painting order.</summary>
    /// <param name="foreground">The leaf's normal foreground.</param>
    /// <param name="effects">The ordered active effects.</param>
    /// <returns>The brush used exclusively by the glyphs.</returns>
    private static Brush ResolveInlineEffectForeground(Brush foreground, InlineTextEffect[] effects)
    {
        foreach (var effect in effects)
        {
            foreground = effect.Foreground ?? foreground;
        }

        return foreground;
    }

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
    private static InlineTextEffect[] GetActiveInlineEffects(InlineTextEffectRange? range, int offset)
    {
        if (range is null || range.Effects.Length == 0)
        {
            return [];
        }

        var position = (long)range.Position + offset;
        List<InlineTextEffect> active = [];
        foreach (var effect in range.Effects)
        {
            if (position >= effect.Start && position < effect.End)
            {
                active.Add(effect);
            }
        }

        return [.. active];
    }

    /// <summary>Stores immutable resource snapshots without imposing value equality on effects.</summary>
    /// <param name="start">The absolute first symbol position.</param>
    /// <param name="end">The exclusive end computed by the text formatter's integer arithmetic.</param>
    /// <param name="transform">The captured transform.</param>
    /// <param name="clip">The captured clip.</param>
    /// <param name="foreground">The captured glyph foreground.</param>
    private sealed class InlineTextEffect(int start, int end, Transform? transform, Geometry? clip, Brush? foreground)
    {
        /// <summary>Gets the first effect position.</summary>
        internal int Start { get; } = start;

        /// <summary>Gets the exclusive effect end.</summary>
        internal int End { get; } = end;

        /// <summary>Gets the transform snapshot.</summary>
        internal Transform? Transform { get; } = transform;

        /// <summary>Gets the clip snapshot.</summary>
        internal Geometry? Clip { get; } = clip;

        /// <summary>Gets the foreground snapshot.</summary>
        internal Brush? Foreground { get; } = foreground;
    }

    /// <summary>Tracks invisible element edges independently of the visible UTF-16 projection.</summary>
    private sealed class InlineTextEffectCapture
    {
        /// <summary>Shares snapshots when adjacent leaf collections reference the same effect.</summary>
        private readonly Dictionary<TextEffect, InlineTextEffect> _effects = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Gets or sets the current absolute text-container symbol position.</summary>
        internal int Position { get; set; }

        /// <summary>Copies collection membership before cloning resources that can invoke callbacks.</summary>
        /// <param name="collection">The leaf's non-inherited collection.</param>
        /// <returns>The captured absolute source range.</returns>
        internal InlineTextEffectRange Capture(TextEffectCollection? collection)
        {
            var position = Position;
            if (collection is null || collection.Count == 0)
            {
                return new(position, []);
            }

            var entries = new TextEffect[collection.Count];
            collection.CopyTo(entries, 0);
            var effects = new InlineTextEffect[entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                ref var effect = ref CollectionsMarshal.GetValueRefOrAddDefault(_effects, entry, out _);
                if (effect is null)
                {
                    var identity = ReferenceEquals(entry.Transform, Transform.Identity);
                    var snapshot = entry.CloneCurrentValue();
                    effect = new(snapshot.PositionStart, unchecked(snapshot.PositionStart + snapshot.PositionCount), identity ? null : snapshot.Transform, snapshot.Clip, snapshot.Foreground);
                }

                effects[index] = effect;
            }

            return new(position, effects);
        }
    }

    /// <summary>Associates one leaf's own collection with the absolute text-container position.</summary>
    /// <param name="Position">The first content symbol, including preceding element edges.</param>
    /// <param name="Effects">The collection's ordered effect snapshots.</param>
    private sealed record InlineTextEffectRange(int Position, InlineTextEffect[] Effects);
}
