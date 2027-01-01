// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Windows.Documents;
using System.Windows.Media;
using MS.Internal.Text;
using TextEffectSnapshot = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

namespace System.Windows.Controls;

/// <content>Fingerprints what each column band of a paginated layout shows, so that the paginator can tell the pages that an edit changed from those that it only moved.</content>
public partial class RichTextBox
{
    /// <summary>The divisor that finds the middle between two band indexes.</summary>
    private const int BinaryStep = 2;

    /// <summary>Tracks a single layout while its band fingerprints are computed.</summary>
    internal interface IBandFingerprints
    {
        /// <summary>Gets the hashes, valid after the last slice.</summary>
        ulong[] Result { get; }

        /// <summary>Continues a comparison on the same bands.</summary>
        /// <param name="slabs">The ordered bands.</param>
        /// <param name="deadline">When to yield to the dispatcher.</param>
        /// <returns>Whether all hashes are available.</returns>
        bool Advance(ReadOnlySpan<FlowSlab> slabs, long deadline);
    }

    /// <summary>Starts hashing the text and boxes of a stable layout.</summary>
    /// <param name="count">The number of bands.</param>
    /// <param name="firstBand">The first band requiring a new hash.</param>
    /// <returns>The resumable hash pass, or null when no layout remains.</returns>
    internal IBandFingerprints? BeginBandFingerprints(int count, int firstBand) =>
        _continuableLayout?.Layout is { } layout ? new StyleMemo(layout, count, firstBand) : null;

    /// <summary>Finds the band that holds a vertical position: the last band that starts at or above it.</summary>
    /// <param name="slabs">The bands.</param>
    /// <param name="firstBand">The first band that is looked at.</param>
    /// <param name="y">The vertical position.</param>
    /// <returns>The index of the band.</returns>
    private static int FindBand(ReadOnlySpan<FlowSlab> slabs, int firstBand, double y)
    {
        var low = firstBand;
        var high = slabs.Length - 1;
        while (low < high)
        {
            var middle = low + ((high - low + 1) / BinaryStep);
            if (slabs[middle].Top <= y)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    /// <summary>Hashes one drawn piece of text with its position inside its band.</summary>
    /// <param name="chunk">The piece.</param>
    /// <param name="bandTop">The top of the band that shows it.</param>
    /// <param name="styles">The hash of the style of the piece before, which is reused when this piece has the same style.</param>
    /// <returns>The hash.</returns>
    private static ulong HashChunk(RichChunk chunk, double bandTop, StyleMemo styles)
    {
        var print = FlowFingerprint.Start();
        print.Add(chunk.Text);
        print.Add(chunk.X);
        print.Add(chunk.Y - bandTop);
        print.Add(chunk.Width);
        print.Add(chunk.Height);
        print.Add(chunk.LineOriginX);
        print.Add((long)styles.Get(chunk));
        return FlowFingerprint.Finish(print.Value);
    }

    /// <summary>Hashes the style of a piece of text: the font, the colors, the options of the run, the effects and the decorations.</summary>
    /// <param name="chunk">The piece.</param>
    /// <returns>The hash.</returns>
    private static ulong HashStyle(RichChunk chunk)
    {
        var print = FlowFingerprint.Start();
        print.Add(chunk.FontSize);
        print.Add(chunk.Face.GetHashCode());
        print.Add(chunk.Foreground);
        var options = chunk.Options;
        print.Add(options.Language);
        print.Add(options.Features);
        print.Add((long)options.Variants);
        print.Add(options.DisplayPixelsPerDip);
        print.Add(options.Numbers is null ? 0L : 1L);
        print.Add(options.Culture.Name);
        var effects = chunk.Effects;
        print.Add(effects.Length);
        for (var index = 0; index < effects.Length; index++)
        {
            var effect = effects[index];
            print.Add((long)effect.End - effect.Start);
            print.Add(effect.Foreground);
            print.Add(effect.Transform is null ? 0L : 1L);
            print.Add(effect.Clip is null ? 0L : 1L);
        }

        print.Add(GetInlineBackground(chunk.Element));
        for (TextElement? element = chunk.Element; element is not null; element = element.DecorationParent)
        {
            if (element.TextDecorations is not { } decorations)
            {
                continue;
            }

            print.Add(element.Foreground);
            foreach (var decoration in decorations)
            {
                print.Add((long)decoration.Location);
            }
        }

        return FlowFingerprint.Finish(print.Value);
    }

    /// <summary>Adds the visible decoration of one box to one overlapping band.</summary>
    /// <param name="box">The decorated box.</param>
    /// <param name="slabs">The ordered bands.</param>
    /// <param name="band">The band receiving this decoration.</param>
    /// <param name="result">The accumulated band hashes.</param>
    private static void HashBox(FlowBlockBox box, ReadOnlySpan<FlowSlab> slabs, int band, ulong[] result)
    {
        var bounds = box.Bounds;
        var print = FlowFingerprint.Start();
        print.Add((long)box.Kind);
        print.Add(bounds.X);
        print.Add(bounds.Y - slabs[band].Top);
        print.Add(bounds.Width);
        print.Add(bounds.Height);
        print.Add(box.Border);
        print.Add(box.Padding);
        print.Add(box.Background);
        print.Add(box.BorderBrush);
        if (box.Marker is { } marker)
        {
            print.Add((long)marker.Style);
            print.Add(marker.Text);
            print.Add(marker.Bounds.X);
            print.Add(marker.Bounds.Y - slabs[band].Top);
            print.Add(marker.Bounds.Width);
            print.Add(marker.Bounds.Height);
        }

        result[band] += FlowFingerprint.Finish(print.Value);
    }

    /// <summary>Remembers the hash of the style of the last piece of text, because neighbouring pieces mostly share their style.</summary>
    /// <param name="layout">The retained layout.</param>
    /// <param name="count">Number of bands in the layout.</param>
    /// <param name="firstBand">First band to recompute.</param>
    private sealed class StyleMemo(RichLayout layout, int count, int firstBand) : IBandFingerprints
    {
        /// <summary>Maximum number of text chunks processed between budget checks.</summary>
        private const int BatchSize = 64;

        /// <summary>Index of the next text chunk.</summary>
        private int _nextChunk;

        /// <summary>The parent containing the next box.</summary>
        private FlowBlockBox? _parent;

        /// <summary>Index of the next sibling to visit.</summary>
        private int _nextBox;

        /// <summary>Ancestor positions retained only for layouts with nested boxes.</summary>
        private Stack<(FlowBlockBox Parent, int Next)>? _ancestors;

        /// <summary>The decorated box whose overlapping bands are being hashed.</summary>
        private FlowBlockBox? _decoration;

        /// <summary>The next band overlapped by the current decoration.</summary>
        private int _nextBand;

        /// <summary>Stores the element of the last piece.</summary>
        private TextElement? _element;

        /// <summary>Stores the typeface of the last piece.</summary>
        private Typeface? _face;

        /// <summary>Stores the foreground of the last piece.</summary>
        private Brush? _foreground;

        /// <summary>Stores the text options of the last piece.</summary>
        private RunTextOptions? _options;

        /// <summary>Stores the effects of the last piece.</summary>
        private TextEffectSnapshot[]? _effects;

        /// <summary>Stores the bits of the font size of the last piece.</summary>
        private long _fontBits;

        /// <summary>Stores the hash of the style of the last piece.</summary>
        private ulong _hash;

        /// <inheritdoc/>
        public ulong[] Result { get; } = new ulong[count];

        /// <inheritdoc/>
        public bool Advance(ReadOnlySpan<FlowSlab> slabs, long deadline)
        {
            if (firstBand >= slabs.Length)
            {
                return true;
            }

            var lowest = slabs[firstBand].Top;
            while (_nextChunk < layout.Chunks.Count)
            {
                HashBatch(slabs, lowest);
                if (deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                {
                    return false;
                }
            }

            if (layout.Root is not { } root)
            {
                return true;
            }

            _parent ??= root;
            while (StepBox(slabs, lowest))
            {
                if (deadline != long.MaxValue && Stopwatch.GetTimestamp() >= deadline)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Gets the hash of the style of a piece.</summary>
        /// <param name="chunk">The piece.</param>
        /// <returns>The hash.</returns>
        internal ulong Get(RichChunk chunk)
        {
            if (IsSameStyle(chunk))
            {
                return _hash;
            }

            _element = chunk.Element;
            _face = chunk.Face;
            _foreground = chunk.Foreground;
            _options = chunk.Options;
            _effects = chunk.Effects;
            _fontBits = BitConverter.DoubleToInt64Bits(chunk.FontSize);
            _hash = HashStyle(chunk);
            return _hash;
        }

        /// <summary>Visits one box, returns to its parent, or paints one band of a decoration.</summary>
        /// <param name="slabs">The ordered bands.</param>
        /// <param name="lowest">The top of the first changed band.</param>
        /// <returns>Whether a traversal step was taken.</returns>
        private bool StepBox(ReadOnlySpan<FlowSlab> slabs, double lowest)
        {
            if (_decoration is { } box)
            {
                HashBox(box, slabs, _nextBand, Result);
                _nextBand++;
                if (_nextBand >= slabs.Length || slabs[_nextBand].Top >= box.Bounds.Bottom)
                {
                    _decoration = null;
                }

                return true;
            }

            var parent = _parent!;
            if (_nextBox < parent.Children.Count)
            {
                var child = parent.Children[_nextBox];
                _nextBox++;
                VisitChild(parent, child, slabs, lowest);
                return true;
            }

            if (_ancestors is null || !_ancestors.TryPop(out var ancestor))
            {
                return false;
            }

            (_parent, _nextBox) = ancestor;
            return true;
        }

        /// <summary>Schedules the decoration before the children and remembers where the next sibling starts.</summary>
        /// <param name="parent">The parent of this box.</param>
        /// <param name="child">The box being visited.</param>
        /// <param name="slabs">The ordered bands.</param>
        /// <param name="lowest">The top of the first changed band.</param>
        private void VisitChild(FlowBlockBox parent, FlowBlockBox child, ReadOnlySpan<FlowSlab> slabs, double lowest)
        {
            if (child.MarginBounds.Bottom < lowest)
            {
                return;
            }

            if (child.Background is not null || child.BorderBrush is not null || child.Marker is not null || child.Child is not null)
            {
                _decoration = child;
                _nextBand = FindBand(slabs, firstBand, child.Bounds.Y);
            }

            if (child.Children.Count != 0)
            {
                (_ancestors ??= new()).Push((parent, _nextBox));
                _parent = child;
                _nextBox = 0;
            }
        }

        /// <summary>Hashes text in document order, retaining the previous style across batches.</summary>
        /// <param name="slabs">The ordered bands.</param>
        /// <param name="lowest">The top of the first changed band.</param>
        private void HashBatch(ReadOnlySpan<FlowSlab> slabs, double lowest)
        {
            var chunks = layout.Chunks;
            var end = _nextChunk + Math.Min(BatchSize, chunks.Count - _nextChunk);
            while (_nextChunk < end)
            {
                var chunk = chunks[_nextChunk];
                _nextChunk++;
                var middle = chunk.Y + (chunk.Height * HalfLine);
                if (middle < lowest)
                {
                    continue;
                }

                var band = FindBand(slabs, firstBand, middle);
                Result[band] += HashChunk(chunk, slabs[band].Top, this);
            }
        }

        /// <summary>Gets whether a piece has the style of the last piece.</summary>
        /// <param name="chunk">The piece.</param>
        /// <returns>True when the objects that make up the style are those of the last piece.</returns>
        private bool IsSameStyle(RichChunk chunk) =>
            _element is not null
            && ReferenceEquals(_element, chunk.Element)
            && ReferenceEquals(_face, chunk.Face)
            && ReferenceEquals(_foreground, chunk.Foreground)
            && ReferenceEquals(_options, chunk.Options)
            && _fontBits == BitConverter.DoubleToInt64Bits(chunk.FontSize)
            && HasSameEffects(chunk.Effects);

        /// <summary>Gets whether effects are those of the last piece.</summary>
        /// <param name="effects">The effects of a piece.</param>
        /// <returns>True when both are the same array or both are empty.</returns>
        private bool HasSameEffects(TextEffectSnapshot[] effects) => ReferenceEquals(_effects, effects) || (effects.Length == 0 && _effects?.Length == 0);
    }
}
