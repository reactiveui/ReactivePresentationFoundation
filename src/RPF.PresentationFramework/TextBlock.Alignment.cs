// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextBlock.cs.
using RPF.Media;

namespace System.Windows.Controls;

/// <content>
/// Places the fragments of each line: visual order by level, alignment within the content width and justification. Positions are measured from the
/// leading edge of the paragraph, which is the right edge on screen in a right-to-left text block, since such an element is mirrored as in WPF.
/// </content>
public partial class TextBlock
{
    /// <summary>The divisor that centers a line.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Gets the offset of a line within the content width, as WPF's <c>CalcContentOffset</c> and the line alignment of the formatter give it.</summary>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <param name="width">The content width.</param>
    /// <param name="lineWidth">The width of the line.</param>
    /// <returns>The offset of the leading edge of the line, which may be negative when the line overflows.</returns>
    private static double GetInlineAlignmentOffset(TextAlignment alignment, double width, double lineWidth)
    {
        return !double.IsFinite(width) ? 0 : alignment switch
        {
            TextAlignment.Right => width - lineWidth,
            TextAlignment.Center => (width - lineWidth) / CenterDivisor,
            _ => 0,
        };
    }

    /// <summary>Gets whether a fragment advances towards increasing local coordinates, which is the case when its direction matches the mirroring of its line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fragment">The fragment.</param>
    /// <returns>Whether the logical start of the fragment is at its left edge.</returns>
    private static bool IsInlineFragmentForward(InlineLayoutLine line, InlineLayoutFragment fragment) => fragment.IsRightToLeft == line.RightToLeft;

    /// <summary>Gets the local position of the logical start of a fragment.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The position relative to the content area.</returns>
    private static double GetInlineFragmentLeadingX(InlineLayoutLine line, InlineLayoutFragment fragment) =>
        IsInlineFragmentForward(line, fragment) ? fragment.X : fragment.X + fragment.Size.Width;

    /// <summary>Gets the local position of the logical end of a fragment.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fragment">The fragment.</param>
    /// <returns>The position relative to the content area.</returns>
    private static double GetInlineFragmentTrailingX(InlineLayoutLine line, InlineLayoutFragment fragment) =>
        IsInlineFragmentForward(line, fragment) ? fragment.X + fragment.Size.Width : fragment.X;

    /// <summary>Converts between a fragment-relative local position and the coordinates of its glyph box, which is drawn mirrored in a right-to-left line.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fragment">The fragment.</param>
    /// <param name="x">The position relative to the fragment.</param>
    /// <returns>The position in the other space.</returns>
    private static double ToInlineFragmentBox(InlineLayoutLine line, InlineLayoutFragment fragment, double x) =>
        line.RightToLeft ? fragment.Size.Width - x : x;

    /// <summary>Gets whether a fragment is white space inside its line, where justification adds space.</summary>
    /// <param name="line">The line.</param>
    /// <param name="fragment">The fragment.</param>
    /// <returns>Whether the fragment is interior white space.</returns>
    private static bool IsInlineJustificationSpace(InlineLayoutLine line, InlineLayoutFragment fragment) =>
        fragment.Text is { } text && fragment.Start > line.Start && fragment.End < line.End && text.Text.AsSpan().IndexOfAnyExcept(' ', '\u3000') < 0;

    /// <summary>Widens the interior spaces of a line so that it fills the content width, as WPF justifies Latin text.</summary>
    /// <param name="line">The line.</param>
    /// <param name="width">The content width.</param>
    private static void JustifyInlineLine(InlineLayoutLine line, double width)
    {
        var spaces = 0;
        foreach (var fragment in line.Fragments)
        {
            spaces += IsInlineJustificationSpace(line, fragment) ? fragment.End - fragment.Start : 0;
            if (fragment.Start == fragment.End)
            {
                return;
            }
        }

        var extra = width - line.Width;
        if (spaces == 0 || extra <= 0)
        {
            return;
        }

        var perSpace = extra / spaces;
        for (var index = 0; index < line.Fragments.Count; index++)
        {
            var fragment = line.Fragments[index];
            if (IsInlineJustificationSpace(line, fragment))
            {
                line.Fragments[index] = fragment with { Size = new(fragment.Size.Width + (perSpace * (fragment.End - fragment.Start)), fragment.Size.Height) };
            }
        }
    }

    /// <summary>Assigns positions from the leading edge in visual order: rule L2 of the bidirectional algorithm, reversed for a right-to-left paragraph.</summary>
    /// <param name="line">The line.</param>
    /// <param name="offset">The alignment offset of the leading edge.</param>
    private static void PlaceInlineFragments(InlineLayoutLine line, double offset)
    {
        var levels = new byte[line.Fragments.Count];
        for (var index = 0; index < levels.Length; index++)
        {
            levels[index] = line.Fragments[index].Level;
        }

        var order = Bidi.GetVisualOrder(levels);
        var x = offset;
        var width = 0.0;
        for (var index = 0; index < order.Length; index++)
        {
            var logical = order[line.RightToLeft ? order.Length - 1 - index : index];
            var fragment = line.Fragments[logical];
            line.Fragments[logical] = fragment with { X = x };
            x += fragment.Size.Width;
            width += fragment.Size.Width;
        }

        line.Width = width;
        line.Offset = offset;
    }

    /// <summary>Gets whether a line needs no placement beyond the logical order it was built in.</summary>
    /// <param name="line">The line.</param>
    /// <param name="alignment">The paragraph alignment.</param>
    /// <returns>Whether every fragment is at level zero in a left-aligned left-to-right line.</returns>
    private static bool IsInlineLineInLogicalPlace(InlineLayoutLine line, TextAlignment alignment) =>
        alignment == TextAlignment.Left && !line.RightToLeft && line.Fragments.TrueForAll(static fragment => fragment.Level == 0);

    /// <summary>Places every line after formatting: justification, visual order and alignment within the content width.</summary>
    /// <param name="width">The content width, which is infinite while measuring without a constraint.</param>
    /// <param name="lines">The formatted lines.</param>
    /// <param name="alignment">The paragraph alignment.</param>
    private static void ArrangeInlineLines(double width, List<InlineLayoutLine> lines, TextAlignment alignment)
    {
        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];
            if (IsInlineLineInLogicalPlace(line, alignment))
            {
                continue;
            }

            var lastOfParagraph = index + 1 == lines.Count || lines[index + 1].StartsParagraph;
            if (alignment == TextAlignment.Justify && !lastOfParagraph && double.IsFinite(width))
            {
                JustifyInlineLine(line, width);
            }

            var natural = 0.0;
            foreach (var fragment in line.Fragments)
            {
                natural += fragment.Size.Width;
            }

            PlaceInlineFragments(line, GetInlineAlignmentOffset(alignment, width, natural));
        }
    }
}
