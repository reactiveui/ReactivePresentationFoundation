// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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

    /// <summary>
    /// Hashes what the bands of the layout that this text box built in slices show: the drawn text and the backgrounds, borders and markers of the boxes,
    /// with positions relative to the top of the band.
    /// </summary>
    /// <param name="slabs">The bands, in document order.</param>
    /// <param name="firstBand">The index of the first band to hash; the hashes of the bands before it are zero.</param>
    /// <returns>One hash for each band, or null when this text box kept no layout.</returns>
    internal ulong[]? ComputeBandFingerprints(ReadOnlySpan<FlowSlab> slabs, int firstBand)
    {
        if (_continuableLayout?.Layout is not { } layout)
        {
            return null;
        }

        var result = new ulong[slabs.Length];
        if (firstBand >= slabs.Length)
        {
            return result;
        }

        var lowest = slabs[firstBand].Top;
        var chunks = layout.Chunks;
        var styles = new StyleMemo();
        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var middle = chunk.Y + (chunk.Height * HalfLine);
            if (middle < lowest)
            {
                continue;
            }

            var band = FindBand(slabs, firstBand, middle);
            result[band] += HashChunk(chunk, slabs[band].Top, styles);
        }

        if (layout.Root is { } root)
        {
            HashBoxes(root, slabs, firstBand, lowest, result);
        }

        return result;
    }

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

    /// <summary>Hashes the boxes that draw something into the bands they overlap.</summary>
    /// <param name="box">The box; its children are visited too.</param>
    /// <param name="slabs">The bands.</param>
    /// <param name="firstBand">The first band that is hashed.</param>
    /// <param name="lowest">The top of the first band that is hashed.</param>
    /// <param name="result">Receives the sum of the hashes for each band.</param>
    private static void HashBoxes(FlowBlockBox box, ReadOnlySpan<FlowSlab> slabs, int firstBand, double lowest, ulong[] result)
    {
        var children = box.Children;
        for (var index = 0; index < children.Count; index++)
        {
            var child = children[index];
            var area = child.MarginBounds;
            if (area.Bottom < lowest)
            {
                continue;
            }

            if (child.Background is not null || child.BorderBrush is not null || child.Marker is not null || child.Child is not null)
            {
                HashBox(child, slabs, firstBand, result);
            }

            HashBoxes(child, slabs, firstBand, lowest, result);
        }
    }

    /// <summary>Hashes one box that draws something into every band that it overlaps.</summary>
    /// <param name="box">The box.</param>
    /// <param name="slabs">The bands.</param>
    /// <param name="firstBand">The first band that is hashed.</param>
    /// <param name="result">Receives the sum of the hashes for each band.</param>
    private static void HashBox(FlowBlockBox box, ReadOnlySpan<FlowSlab> slabs, int firstBand, ulong[] result)
    {
        var bounds = box.Bounds;
        var first = FindBand(slabs, firstBand, bounds.Y);
        for (var band = first; band < slabs.Length && (band == first || slabs[band].Top < bounds.Bottom); band++)
        {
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
    }

    /// <summary>Remembers the hash of the style of the last piece of text, because neighbouring pieces mostly share their style.</summary>
    private sealed class StyleMemo
    {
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
