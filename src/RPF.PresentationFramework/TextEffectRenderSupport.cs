// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Controls;

/// <summary>Shares accepted live effect resources and retained drawing stack handling between text hosts.</summary>
internal static class TextEffectRenderSupport
{
    /// <summary>Resolves the glyph foreground in collection painting order.</summary>
    /// <param name="foreground">The normal text foreground.</param>
    /// <param name="effects">The ordered active effects.</param>
    /// <returns>The final non-null foreground.</returns>
    internal static Brush ResolveForeground(Brush foreground, TextEffectSnapshot[] effects)
    {
        foreach (var effect in effects)
        {
            foreground = effect.Foreground ?? foreground;
        }

        return foreground;
    }

    /// <summary>Retains matching entries, including duplicate identities, in collection order.</summary>
    /// <param name="range">The leaf's captured effects.</param>
    /// <param name="offset">The UTF-16 offset within the leaf.</param>
    /// <returns>The ordered active effect snapshots.</returns>
    internal static TextEffectSnapshot[] GetActive(TextEffectRange? range, int offset)
    {
        if (range is null || range.Effects.Length == 0)
        {
            return [];
        }

        var position = (long)range.Position + offset;
        List<TextEffectSnapshot> active = [];
        foreach (var effect in range.Effects)
        {
            if (position >= effect.Start && position < effect.End)
            {
                active.Add(effect);
            }
        }

        return [.. active];
    }

    /// <summary>Paints glyphs inside ordered effects, stopping when a callback supersedes their source.</summary>
    /// <param name="context">The recording target.</param>
    /// <param name="text">The shaped text with resolved foreground.</param>
    /// <param name="effects">The ordered active effect snapshots.</param>
    /// <param name="origin">The text origin in the current drawing coordinates.</param>
    /// <param name="isCurrent">The publication authority check.</param>
    /// <returns>Whether this snapshot still owns publication.</returns>
    internal static bool DrawText(DrawingContext context, FormattedText text, TextEffectSnapshot[] effects, Point origin, Func<bool> isCurrent)
    {
        var pushes = 0;
        try
        {
            foreach (var effect in effects)
            {
                if (!isCurrent())
                {
                    return false;
                }

                if (effect.Transform is { } transform)
                {
                    PushResource(context, transform, null, ref pushes);
                    if (!isCurrent())
                    {
                        return false;
                    }
                }

                if (effect.Clip is { } clip)
                {
                    PushResource(context, null, clip, ref pushes);
                }
            }

            if (!isCurrent())
            {
                return false;
            }

            context.DrawText(text, origin);
        }
        finally
        {
            for (var index = 0; index < pushes; index++)
            {
                context.Pop();
            }
        }

        return isCurrent();
    }

    /// <summary>Counts retained scopes even when an override throws after committing a push.</summary>
    /// <param name="drawingContext">The recording target.</param>
    /// <param name="transform">The transform to push, if any.</param>
    /// <param name="clip">The clip to push when no transform is supplied.</param>
    /// <param name="pushes">The caller's count of retained scopes.</param>
    internal static void PushResource(DrawingContext drawingContext, Transform? transform, Geometry? clip, ref int pushes)
    {
        var firstCommand = drawingContext.Commands.Count;
        try
        {
            if (transform is not null)
            {
                drawingContext.PushTransform(transform);
            }
            else
            {
                drawingContext.PushClip(clip!);
            }
        }
        finally
        {
            for (var index = firstCommand; index < drawingContext.Commands.Count; index++)
            {
                if (IsInlineEffectPush(drawingContext.Commands[index], transform, clip))
                {
                    pushes++;
                    break;
                }
            }
        }
    }

    /// <summary>Identifies the retained transition belonging to the requested captured resource.</summary>
    /// <param name="command">The recorded command.</param>
    /// <param name="transform">The requested transform.</param>
    /// <param name="clip">The requested clip.</param>
    /// <returns>Whether this is the effect's committed push.</returns>
    private static bool IsInlineEffectPush(DrawCommand command, Transform? transform, Geometry? clip) => transform is not null
        ? command is RPF.Presentation.TransformDrawCommand retainedTransform && ReferenceEquals(retainedTransform.Transform, transform)
        : command is ClipDrawCommand retainedClip && ReferenceEquals(retainedClip.Geometry, clip);

    /// <summary>Retains accepted effect ranges and the live identities of their drawing resources.</summary>
    /// <param name="start">The absolute first symbol position.</param>
    /// <param name="end">The exclusive end computed by the text formatter's integer arithmetic.</param>
    /// <param name="transform">The captured transform.</param>
    /// <param name="clip">The captured clip.</param>
    /// <param name="foreground">The captured glyph foreground.</param>
    internal sealed class TextEffectSnapshot(int start, int end, Transform? transform, Geometry? clip, Brush? foreground)
    {
        /// <summary>Gets the first effect position.</summary>
        internal int Start { get; } = start;

        /// <summary>Gets the exclusive effect end.</summary>
        internal int End { get; } = end;

        /// <summary>Gets the accepted live transform resource.</summary>
        internal Transform? Transform { get; } = transform;

        /// <summary>Gets the accepted live clip resource.</summary>
        internal Geometry? Clip { get; } = clip;

        /// <summary>Gets the accepted live foreground resource.</summary>
        internal Brush? Foreground { get; } = foreground;
    }

    /// <summary>Tracks invisible element edges independently of the visible UTF-16 projection.</summary>
    internal sealed class TextEffectCapture
    {
        /// <summary>Shares snapshots when adjacent leaf collections reference the same effect.</summary>
        private readonly Dictionary<TextEffect, TextEffectSnapshot> _effects = [with(comparer: ReferenceEqualityComparer.Instance)];

        /// <summary>Gets or sets the current absolute text-container symbol position.</summary>
        internal int Position { get; set; }

        /// <summary>Captures membership and ranges without cloning accepted live drawing resources.</summary>
        /// <param name="collection">The leaf's non-inherited collection.</param>
        /// <returns>The captured absolute source range.</returns>
        internal TextEffectRange Capture(TextEffectCollection? collection)
        {
            var position = Position;
            if (collection is null || collection.Count == 0)
            {
                return new(position, []);
            }

            var entries = new TextEffect[collection.Count];
            collection.CopyTo(entries, 0);
            var effects = new TextEffectSnapshot[entries.Length];
            for (var index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                if (_effects.TryGetValue(entry, out var existing))
                {
                    effects[index] = existing;
                    continue;
                }

                var start = entry.PositionStart;
                var end = unchecked(start + entry.PositionCount);
                var transform = entry.Transform;
                var clip = entry.Clip;
                var foreground = entry.Foreground;
                var identity = ReferenceEquals(transform, Transform.Identity);
                ref var effect = ref CollectionsMarshal.GetValueRefOrAddDefault(_effects, entry, out _);
                effect ??= new(start, end, identity ? null : transform, clip, foreground);

                effects[index] = effect;
            }

            return new(position, effects);
        }
    }

    /// <summary>Associates one leaf's own collection with the absolute text-container position.</summary>
    /// <param name="Position">The first content symbol, including preceding element edges.</param>
    /// <param name="Effects">The collection's ordered effect snapshots.</param>
    internal sealed record TextEffectRange(int Position, TextEffectSnapshot[] Effects);
}
