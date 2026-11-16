// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

using System.Windows.Documents;
using System.Windows.Media;

namespace System.Windows.Controls;

/// <summary>Attached typography accessors, alignment, hyphenation and point mapping for <see cref="TextBlock"/>.</summary>
public partial class TextBlock
{
    /// <summary>Identifies the property that aligns the content horizontally.</summary>
    public static readonly DependencyProperty TextAlignmentProperty = Block.TextAlignmentProperty.AddOwner(typeof(TextBlock));

    /// <summary>Identifies the property that enables automatic hyphenation.</summary>
    public static readonly DependencyProperty IsHyphenationEnabledProperty = Block.IsHyphenationEnabledProperty.AddOwner(typeof(TextBlock));

    /// <summary>Fraction of a cluster width at which the caret flips to the following cluster.</summary>
    private const double ClusterMidpoint = 0.5;

    /// <summary>Gets or sets the horizontal alignment of the content.</summary>
    public TextAlignment TextAlignment
    {
        get => (TextAlignment)GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Gets or sets whether words are hyphenated automatically.</summary>
    public bool IsHyphenationEnabled
    {
        get => (bool)GetValue(IsHyphenationEnabledProperty);
        set => SetValue(IsHyphenationEnabledProperty, value);
    }

    /// <summary>Gets the line-break condition before the text block when it is embedded in text.</summary>
    public LineBreakCondition BreakBefore => LineBreakCondition.BreakDesired;

    /// <summary>Gets the line-break condition after the text block when it is embedded in text.</summary>
    public LineBreakCondition BreakAfter => LineBreakCondition.BreakDesired;

    /// <summary>Gets the font family of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The font family.</returns>
    public static FontFamily GetFontFamily(DependencyObject element) => TextElement.GetFontFamily(element);

    /// <summary>Sets the font family of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The font family.</param>
    public static void SetFontFamily(DependencyObject element, FontFamily value) => TextElement.SetFontFamily(element, value);

    /// <summary>Gets the font size of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The font size.</returns>
    public static double GetFontSize(DependencyObject element) => TextElement.GetFontSize(element);

    /// <summary>Sets the font size of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The font size.</param>
    public static void SetFontSize(DependencyObject element, double value) => TextElement.SetFontSize(element, value);

    /// <summary>Gets the font stretch of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The font stretch.</returns>
    public static FontStretch GetFontStretch(DependencyObject element) => TextElement.GetFontStretch(element);

    /// <summary>Sets the font stretch of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The font stretch.</param>
    public static void SetFontStretch(DependencyObject element, FontStretch value) => TextElement.SetFontStretch(element, value);

    /// <summary>Gets the font style of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The font style.</returns>
    public static FontStyle GetFontStyle(DependencyObject element) => TextElement.GetFontStyle(element);

    /// <summary>Sets the font style of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The font style.</param>
    public static void SetFontStyle(DependencyObject element, FontStyle value) => TextElement.SetFontStyle(element, value);

    /// <summary>Gets the font weight of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The font weight.</returns>
    public static FontWeight GetFontWeight(DependencyObject element) => TextElement.GetFontWeight(element);

    /// <summary>Sets the font weight of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The font weight.</param>
    public static void SetFontWeight(DependencyObject element, FontWeight value) => TextElement.SetFontWeight(element, value);

    /// <summary>Gets the foreground brush of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The foreground brush.</returns>
    public static Brush GetForeground(DependencyObject element) => TextElement.GetForeground(element);

    /// <summary>Sets the foreground brush of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The foreground brush.</param>
    public static void SetForeground(DependencyObject element, Brush value) => TextElement.SetForeground(element, value);

    /// <summary>Gets the text alignment of an element.</summary>
    /// <param name="element">The element to query.</param>
    /// <returns>The alignment.</returns>
    public static TextAlignment GetTextAlignment(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (TextAlignment)element.GetValue(TextAlignmentProperty);
    }

    /// <summary>Sets the text alignment of an element.</summary>
    /// <param name="element">The element to change.</param>
    /// <param name="value">The alignment.</param>
    public static void SetTextAlignment(DependencyObject element, TextAlignment value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextAlignmentProperty, value);
    }

    /// <summary>Maps a point to the nearest text position in the last arranged layout.</summary>
    /// <param name="point">The point relative to this text block.</param>
    /// <param name="snapToText">Whether a point outside the text snaps to the nearest position instead of returning null.</param>
    /// <returns>The text position, or null when none applies.</returns>
    public TextPointer GetPositionFromPoint(Point point, bool snapToText)
    {
        if (!IsContentHostLayoutValid || double.IsNaN(point.X) || double.IsNaN(point.Y))
        {
            return null;
        }

        var line = FindLineAt(point.Y - _inlineContentPadding.Top, snapToText);
        if (line is null)
        {
            return null;
        }

        var offset = FindSourceOffset(line, point.X - _inlineContentPadding.Left, snapToText);
        return offset is { } found ? TextPointerAtSourceOffset(found) : null;
    }

    /// <summary>Finds the source offset nearest a horizontal coordinate on a line.</summary>
    /// <param name="line">The line to search.</param>
    /// <param name="x">The horizontal coordinate relative to the content area.</param>
    /// <param name="snap">Whether to clamp to the line ends.</param>
    /// <returns>The source offset, or null when the point is not on text.</returns>
    private static int? FindSourceOffset(InlineLayoutLine line, double x, bool snap)
    {
        foreach (var fragment in line.Fragments)
        {
            if (fragment.Text is { } text && x >= fragment.X && x <= fragment.X + fragment.Size.Width)
            {
                return fragment.Start + FindClusterOffset(line, fragment, text, x - fragment.X);
            }
        }

        if (!snap)
        {
            return null;
        }

        return x < 0 ? line.Start : line.End;
    }

    /// <summary>Finds the caret offset within shaped text nearest a horizontal coordinate.</summary>
    /// <param name="line">The line of the fragment.</param>
    /// <param name="fragment">The fragment.</param>
    /// <param name="text">The fragment text.</param>
    /// <param name="x">The fragment-relative coordinate.</param>
    /// <returns>The offset within the fragment text.</returns>
    private static int FindClusterOffset(InlineLayoutLine line, InlineLayoutFragment fragment, FormattedText text, double x)
    {
        var box = ToInlineFragmentBox(line, fragment, x);
        var clusters = RPF.Media.TextRunServices.Shape(text.Text, text.FontSize, text.Typeface, text.ShapingOptions);
        if (fragment.IsRightToLeft)
        {
            return FindRightToLeftClusterOffset(clusters, box, fragment.Size.Width, text.Text.Length);
        }

        var offset = 0;
        foreach (var cluster in clusters)
        {
            if (box < cluster.X + (cluster.Width * ClusterMidpoint))
            {
                return cluster.Start;
            }

            offset = cluster.Start + cluster.Length;
        }

        return offset;
    }

    /// <summary>Finds the caret offset in right-to-left shaped text, whose logical start is at the right of the glyph box.</summary>
    /// <param name="clusters">The clusters of the text.</param>
    /// <param name="box">The coordinate in the glyph box.</param>
    /// <param name="width">The width of the box.</param>
    /// <param name="length">The length of the text.</param>
    /// <returns>The offset within the text.</returns>
    private static int FindRightToLeftClusterOffset(IReadOnlyList<TextCluster> clusters, double box, double width, int length)
    {
        foreach (var cluster in clusters)
        {
            if (box >= cluster.X && box <= cluster.X + cluster.Width)
            {
                return box > cluster.X + (cluster.Width * ClusterMidpoint) ? cluster.Start : cluster.Start + cluster.Length;
            }
        }

        return box > width * ClusterMidpoint ? 0 : length;
    }

    /// <summary>Finds the laid-out line containing a vertical coordinate.</summary>
    /// <param name="y">The vertical coordinate relative to the content area.</param>
    /// <param name="snap">Whether to return the nearest line when none contains the coordinate.</param>
    /// <returns>The line, or null.</returns>
    private InlineLayoutLine FindLineAt(double y, bool snap)
    {
        foreach (var line in _inlineLines)
        {
            if (y >= line.Y && y < line.Y + line.Height)
            {
                return line;
            }
        }

        if (!snap || _inlineLines.Count == 0)
        {
            return null;
        }

        return y < 0 ? _inlineLines[0] : _inlineLines[^1];
    }

    /// <summary>Converts a text offset in the projected source into a text pointer.</summary>
    /// <param name="offset">The count of text characters from the content start.</param>
    /// <returns>The pointer at that character offset.</returns>
    private TextPointer TextPointerAtSourceOffset(int offset)
    {
        var pointer = ContentStart;
        var remaining = offset;
        while (pointer is not null)
        {
            if (pointer.GetPointerContext(LogicalDirection.Forward) == TextPointerContext.Text)
            {
                var length = pointer.GetTextRunLength(LogicalDirection.Forward);
                if (remaining <= length)
                {
                    return pointer.GetPositionAtOffset(remaining);
                }

                remaining -= length;
            }

            pointer = pointer.GetNextContextPosition(LogicalDirection.Forward);
        }

        return ContentEnd;
    }
}
