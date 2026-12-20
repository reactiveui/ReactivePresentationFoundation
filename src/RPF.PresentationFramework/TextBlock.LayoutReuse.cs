// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Text;

namespace System.Windows.Controls;

/// <content>
/// Keeps the last two accepted inline layouts, one for the width the text block is measured at and one for the width it is arranged at, so that laying out
/// unchanged content at one of those widths formats nothing. Any committed change of the content or of a property of the text block retires them.
/// </content>
public partial class TextBlock
{
    /// <summary>The layout accepted last.</summary>
    private KeptInlineLayout? _keptInlineLayout;

    /// <summary>The layout accepted before the last one.</summary>
    private KeptInlineLayout? _previousKeptInlineLayout;

    /// <summary>Gets whether the lines of a layout do not depend on the width: they are not wrapped and the alignment does not move them.</summary>
    private bool IsInlineLayoutWidthIndependent =>
        TextWrapping == TextWrapping.NoWrap && TextAlignment is TextAlignment.Left or TextAlignment.Justify;

    /// <summary>Compares two lines laid out from the same content by every value that drawing, arrangement and hit testing read.</summary>
    /// <param name="left">The first line.</param>
    /// <param name="right">The second line.</param>
    /// <returns>Whether the lines are placed alike.</returns>
    private static bool AreInlineLinesAlike(InlineLayoutLine left, InlineLayoutLine right)
    {
        if ((left.Start, left.End, left.StartsParagraph, left.RightToLeft, left.Y, left.Width, left.Baseline, left.Height, left.Offset, left.Fragments.Count) !=
            (right.Start, right.End, right.StartsParagraph, right.RightToLeft, right.Y, right.Width, right.Baseline, right.Height, right.Offset, right.Fragments.Count))
        {
            return false;
        }

        for (var index = 0; index < left.Fragments.Count; index++)
        {
            if (!AreInlineFragmentsAlike(left.Fragments[index], right.Fragments[index]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Compares two fragments formatted from the same content by their extent, placement and appearance.</summary>
    /// <param name="first">The first fragment.</param>
    /// <param name="second">The second fragment.</param>
    /// <returns>Whether the fragments are placed alike.</returns>
    private static bool AreInlineFragmentsAlike(InlineLayoutFragment first, InlineLayoutFragment second) =>
        (first.Start, first.End, first.Level, first.Alignment, first.X, first.Size, first.Baseline, first.BaselineDisplacement, first.Text is null, first.Decorations.Count) ==
        (second.Start, second.End, second.Level, second.Alignment, second.X, second.Size, second.Baseline, second.BaselineDisplacement, second.Text is null, second.Decorations.Count) &&
        ReferenceEquals(first.Background, second.Background);

    /// <summary>Gets whether any line holds an embedded element, whose measurement a kept layout cannot vouch for.</summary>
    /// <param name="lines">The accepted lines.</param>
    /// <returns>Whether a fragment has a container or a child.</returns>
    private static bool HasInlineElements(List<InlineLayoutLine> lines)
    {
        for (var lineIndex = 0; lineIndex < lines.Count; lineIndex++)
        {
            var fragments = lines[lineIndex].Fragments;
            for (var index = 0; index < fragments.Count; index++)
            {
                if (fragments[index].Container is not null || fragments[index].Child is not null)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>Publishes a kept layout of the unchanged content at the same width, instead of formatting it again.</summary>
    /// <param name="width">The available width.</param>
    /// <param name="size">The kept extent, when a layout was reused.</param>
    /// <returns>Whether a kept layout was published and is still current.</returns>
    private bool TryReuseInlineLayout(double width, out Size size)
    {
        var kept = FindKeptInlineLayout(width);
        if (kept is null)
        {
            size = default;
            return false;
        }

        size = kept.Size;
        if (_inlineFormattingPhase == InlineFormattingPhase.Measure)
        {
            _inlineHasParagraphEllipses = false;
        }

        if (ReferenceEquals(kept.Lines, _inlineLines) && _inlineContentPadding == kept.Padding && ReferenceEquals(_inlineContentBackground, kept.Background))
        {
            return true;
        }

        var generation = ++_inlineLayoutGeneration;
        return CommitInlineDrawing(kept.Lines, kept.Padding, kept.Background, kept.Revision, generation);
    }

    /// <summary>Finds a kept layout of the current content for a width, and makes it the one accepted last.</summary>
    /// <param name="width">The available width.</param>
    /// <returns>The kept layout, or null when the content, the width, the measurer or the display scale differ.</returns>
    private KeptInlineLayout? FindKeptInlineLayout(double width)
    {
        if (_keptInlineLayout is null || double.IsNaN(width))
        {
            return null;
        }

        var measurer = TextServices.Measurer;
        var widthBits = BitConverter.DoubleToInt64Bits(width);
        var kept = _keptInlineLayout;
        if (!kept.Matches(_inlineLayoutRevision, widthBits, measurer))
        {
            kept = _previousKeptInlineLayout;
            if (kept is null || !kept.Matches(_inlineLayoutRevision, widthBits, measurer))
            {
                return null;
            }

            _previousKeptInlineLayout = _keptInlineLayout;
            _keptInlineLayout = kept;
        }

        return BitConverter.DoubleToInt64Bits(DynamicPropertyReader.GetDisplayPixelsPerDip(this)) == BitConverter.DoubleToInt64Bits(kept.PixelsPerDip) ? kept : null;
    }

    /// <summary>Publishes a formatted layout and keeps it; lines placed alike to those of the kept layout of the same content are published as those.</summary>
    /// <param name="width">The available width.</param>
    /// <param name="layout">The formatted lines and their extent.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The current layout invocation.</param>
    /// <param name="measurer">The measurer the lines were formatted with.</param>
    /// <param name="pixelsPerDip">The display scale the lines were formatted at.</param>
    /// <returns>Whether render invalidation callbacks preserved the layout.</returns>
    private bool CommitInlineLayout(double width, in AcceptedInlineLayout layout, ulong revision, ulong generation, ITextMeasurer? measurer, double pixelsPerDip)
    {
        var lines = ShareAlikeInlineLines(layout.Lines, revision, measurer, pixelsPerDip);
        if (!CommitInlineDrawing(lines, layout.Padding, layout.Background, revision, generation))
        {
            return false;
        }

        if (TextTrimming != TextTrimming.None || HasInlineElements(lines))
        {
            // Trimming depends on the arranged height and embedded elements on their own measurement, so such layouts are not kept.
            _keptInlineLayout = null;
            _previousKeptInlineLayout = null;
            return true;
        }

        var widthIndependent = IsInlineLayoutWidthIndependent;
        _previousKeptInlineLayout = !widthIndependent && _keptInlineLayout is { WidthIndependent: false } last && last.Revision == revision ? last : null;
        _keptInlineLayout = new(revision, BitConverter.DoubleToInt64Bits(width), widthIndependent, layout with { Lines = lines }) { Measurer = measurer, PixelsPerDip = pixelsPerDip };
        return true;
    }

    /// <summary>Returns the lines of the kept layout of the same content when they are placed alike, so that publishing them changes nothing that was drawn.</summary>
    /// <param name="lines">The lines just formatted.</param>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="measurer">The measurer the lines were formatted with.</param>
    /// <param name="pixelsPerDip">The display scale the lines were formatted at.</param>
    /// <returns>The kept lines placed alike, or the lines just formatted.</returns>
    private List<InlineLayoutLine> ShareAlikeInlineLines(List<InlineLayoutLine> lines, ulong revision, ITextMeasurer? measurer, double pixelsPerDip)
    {
        if (_keptInlineLayout is not { } kept || kept.Revision != revision || !ReferenceEquals(kept.Measurer, measurer) ||
            BitConverter.DoubleToInt64Bits(kept.PixelsPerDip) != BitConverter.DoubleToInt64Bits(pixelsPerDip))
        {
            return lines;
        }

        var keptLines = kept.Lines;
        if (keptLines.Count != lines.Count)
        {
            return lines;
        }

        for (var index = 0; index < lines.Count; index++)
        {
            if (!AreInlineLinesAlike(keptLines[index], lines[index]))
            {
                return lines;
            }
        }

        return keptLines;
    }

    /// <summary>The lines, inset, fill and extent of an accepted layout.</summary>
    /// <param name="Lines">The accepted lines.</param>
    /// <param name="Padding">The accepted content inset.</param>
    /// <param name="Background">The accepted host fill.</param>
    /// <param name="Size">The padded extent.</param>
    private readonly record struct AcceptedInlineLayout(List<InlineLayoutLine> Lines, Thickness Padding, Brush? Background, Size Size);

    /// <summary>An accepted layout and what it was formatted from.</summary>
    private sealed class KeptInlineLayout
    {
        /// <summary>The bits of the available width.</summary>
        private readonly long _widthBits;

        /// <summary>Initializes a new instance of the <see cref="KeptInlineLayout"/> class.</summary>
        /// <param name="revision">The source revision.</param>
        /// <param name="widthBits">The bits of the available width.</param>
        /// <param name="widthIndependent">Whether the lines are the same at any width.</param>
        /// <param name="layout">The accepted lines and their extent.</param>
        internal KeptInlineLayout(ulong revision, long widthBits, bool widthIndependent, in AcceptedInlineLayout layout)
        {
            Revision = revision;
            _widthBits = widthBits;
            WidthIndependent = widthIndependent;
            Lines = layout.Lines;
            Padding = layout.Padding;
            Background = layout.Background;
            Size = layout.Size;
        }

        /// <summary>Gets the source revision.</summary>
        internal ulong Revision { get; }

        /// <summary>Gets a value indicating whether the lines are the same at any width.</summary>
        internal bool WidthIndependent { get; }

        /// <summary>Gets the measurer.</summary>
        internal ITextMeasurer? Measurer { get; init; }

        /// <summary>Gets the display scale.</summary>
        internal double PixelsPerDip { get; init; }

        /// <summary>Gets the accepted lines.</summary>
        internal List<InlineLayoutLine> Lines { get; }

        /// <summary>Gets the accepted content inset.</summary>
        internal Thickness Padding { get; }

        /// <summary>Gets the accepted host fill.</summary>
        internal Brush? Background { get; }

        /// <summary>Gets the padded extent.</summary>
        internal Size Size { get; }

        /// <summary>Gets whether the layout belongs to the content and the width.</summary>
        /// <param name="revision">The current source revision.</param>
        /// <param name="widthBits">The bits of the available width.</param>
        /// <param name="measurer">The current measurer.</param>
        /// <returns>Whether the layout can be published again.</returns>
        internal bool Matches(ulong revision, long widthBits, ITextMeasurer? measurer) =>
            revision == Revision && (WidthIndependent || widthBits == _widthBits) && ReferenceEquals(measurer, Measurer);
    }
}
