// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Stores captured ranges, mutable wrapping state and measured drawing fragments.</summary>
public partial class TextBlock
{
    /// <summary>Identifies an effective text or embedded-object range in the combined content.</summary>
    /// <param name="start">The range start.</param>
    /// <param name="end">The range end.</param>
    /// <param name="style">The effective font and brush.</param>
    /// <param name="container">The embedded visual container.</param>
    /// <param name="child">The captured embedded child.</param>
    private sealed class InlineLayoutRange(int start, int end, InlineLayoutStyle style, InlineUIContainer? container, UIElement? child)
    {
        /// <summary>Gets the range start.</summary>
        internal int Start { get; } = start;

        /// <summary>Gets or sets the end, extended when equal appearance is coalesced.</summary>
        internal int End { get; set; } = end;

        /// <summary>Gets the effective font and brush.</summary>
        internal InlineLayoutStyle Style { get; } = style;

        /// <summary>Gets the embedded visual container.</summary>
        internal InlineUIContainer? Container { get; } = container;

        /// <summary>Gets the captured embedded child.</summary>
        internal UIElement? Child { get; } = child;
    }

    /// <summary>Holds one paragraph's immutable input and evolving word boundaries.</summary>
    /// <param name="text">The paragraph's complete source text.</param>
    /// <param name="width">The available line width.</param>
    /// <param name="ranges">The effective appearance ranges.</param>
    /// <param name="defaultStyle">The blank line appearance.</param>
    /// <param name="lines">The unpublished formatted lines.</param>
    private sealed class InlineParagraphLayout(string text, double width, List<InlineLayoutRange> ranges, InlineLayoutStyle defaultStyle, List<InlineLayoutLine> lines)
    {
        /// <summary>Gets the complete paragraph source.</summary>
        internal string Text { get; } = text;

        /// <summary>Gets the available line width.</summary>
        internal double Width { get; } = width;

        /// <summary>Gets the captured appearance ranges.</summary>
        internal List<InlineLayoutRange> Ranges { get; } = ranges;

        /// <summary>Gets the blank line appearance.</summary>
        internal InlineLayoutStyle DefaultStyle { get; } = defaultStyle;

        /// <summary>Gets the unpublished formatted lines.</summary>
        internal List<InlineLayoutLine> Lines { get; } = lines;

        /// <summary>Gets or sets the first unconsumed grapheme boundary.</summary>
        internal int LineStart { get; set; }

        /// <summary>Gets or sets the last permitted word boundary.</summary>
        internal int LastBreak { get; set; }
    }

    /// <summary>Stores measured fragments sharing a common line baseline.</summary>
    private sealed class InlineLayoutLine
    {
        /// <summary>Gets the measured fragments.</summary>
        internal List<InlineLayoutFragment> Fragments { get; } = [];

        /// <summary>Gets or sets the top of the line.</summary>
        internal double Y { get; set; }

        /// <summary>Gets or sets the line advance width.</summary>
        internal double Width { get; set; }

        /// <summary>Gets or sets the shared baseline.</summary>
        internal double Baseline { get; set; }

        /// <summary>Gets or sets the line's total ascent and descent.</summary>
        internal double Height { get; set; }
    }

    /// <summary>Captures the effective font and brush, independent of logical inline boundaries.</summary>
    /// <param name="Family">The effective font family.</param>
    /// <param name="Style">The effective font style.</param>
    /// <param name="Weight">The effective font weight.</param>
    /// <param name="Stretch">The effective font stretch.</param>
    /// <param name="Size">The effective font size.</param>
    /// <param name="Foreground">The effective brush.</param>
    /// <param name="Background">The nearest character background, independent of the host fill.</param>
    private sealed record InlineLayoutStyle(FontFamily Family, FontStyle Style, FontWeight Weight, FontStretch Stretch, double Size, Brush Foreground, Brush? Background)
    {
        /// <summary>Gets the complete requested typeface.</summary>
        internal Typeface Typeface { get; } = new(Family, Style, Weight, Stretch);
    }

    /// <summary>Stores one measured text or visual fragment at its line advance.</summary>
    /// <param name="Text">The drawable text, when present.</param>
    /// <param name="Container">The embedded visual container, when present.</param>
    /// <param name="Child">The captured embedded child.</param>
    /// <param name="Size">The measured fragment size.</param>
    /// <param name="Baseline">The baseline relative to the fragment top.</param>
    /// <param name="X">The advance relative to the line start.</param>
    /// <param name="Background">The captured character background.</param>
    private sealed record InlineLayoutFragment(FormattedText? Text, InlineUIContainer? Container, UIElement? Child, Size Size, double Baseline, double X, Brush? Background);
}
