// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using RPF.Media;

using InlineTextEffect = System.Windows.Controls.TextEffectRenderSupport.TextEffectSnapshot;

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

        /// <summary>Gets or sets the effective font and brush.</summary>
        internal InlineLayoutStyle Style { get; set; } = style;

        /// <summary>Gets the embedded visual container.</summary>
        internal InlineUIContainer? Container { get; } = container;

        /// <summary>Gets the captured embedded child.</summary>
        internal UIElement? Child { get; } = child;

        /// <summary>Gets the ordered effects shared by every glyph in this range.</summary>
        internal InlineTextEffect[] Effects { get; init; } = [];

        /// <summary>Gets decoration scopes independently of the coalesced glyph appearance.</summary>
        internal List<InlineDecorationSlice> Decorations { get; } = [];

        /// <summary>Gets physical leaf ownership without splitting equal shaped appearance.</summary>
        internal List<InlineContentSlice> Content { get; } = [];
    }

    /// <summary>Groups a visible fragment with its lazily shaped decoration advances.</summary>
    /// <param name="start">The first visible UTF-16 offset.</param>
    /// <param name="end">The exclusive visible end.</param>
    /// <param name="text">The formatted glyph text, if any.</param>
    /// <param name="style">The captured effective font.</param>
    /// <param name="width">The measured fragment width.</param>
    private sealed class InlineDecorationLayoutContext(int start, int end, FormattedText? text, InlineLayoutStyle style, double width)
    {
        /// <summary>Gets the visible start.</summary>
        internal int Start { get; } = start;

        /// <summary>Gets the visible end.</summary>
        internal int End { get; } = end;

        /// <summary>Gets the formatted glyph text.</summary>
        internal FormattedText? Text { get; } = text;

        /// <summary>Gets the captured font style.</summary>
        internal InlineLayoutStyle Style { get; } = style;

        /// <summary>Gets the measured width.</summary>
        internal double Width { get; } = width;

        /// <summary>Gets or sets the lazily shaped complete run.</summary>
        internal IReadOnlyList<TextCluster>? Clusters { get; set; }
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
        /// <summary>Gets the first source offset on the uncollapsed line.</summary>
        internal int Start { get; init; }

        /// <summary>Gets the exclusive source end on the uncollapsed line.</summary>
        internal int End { get; init; }

        /// <summary>Gets or sets a value indicating whether the line is the first of its paragraph; any other line starts where its paragraph was wrapped.</summary>
        internal bool StartsParagraph { get; set; }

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

        /// <summary>Gets a value indicating whether the paragraph of the line runs from right to left, so that its glyph boxes are drawn mirrored.</summary>
        internal bool RightToLeft { get; init; }

        /// <summary>Gets or sets the alignment offset of the line's leading edge.</summary>
        internal double Offset { get; set; }
    }

    /// <summary>Captures the effective font and brush, independent of logical inline boundaries.</summary>
    /// <param name="Family">The effective font family.</param>
    /// <param name="Style">The effective font style.</param>
    /// <param name="Weight">The effective font weight.</param>
    /// <param name="Stretch">The effective font stretch.</param>
    /// <param name="Size">The effective font size.</param>
    /// <param name="Foreground">The effective brush.</param>
    /// <param name="Background">The nearest character background, independent of the host fill.</param>
    /// <param name="Alignment">The effective alignment after resolving enclosing inline scopes.</param>
    private sealed record InlineLayoutStyle(
        FontFamily Family,
        FontStyle Style,
        FontWeight Weight,
        FontStretch Stretch,
        double Size,
        Brush Foreground,
        Brush? Background,
        BaselineAlignment Alignment = BaselineAlignment.Baseline)
    {
        /// <summary>Gets the complete requested typeface.</summary>
        internal Typeface Typeface { get; } = new(Family, Style, Weight, Stretch);

        /// <summary>Gets the OpenType features compiled from the typography properties, or null for the defaults of the font.</summary>
        internal string? Features { get; init; }

        /// <summary>Gets the paragraph flow direction, which only the host appearance carries.</summary>
        internal FlowDirection Direction { get; init; }

        /// <summary>Gets the paragraph alignment, which only the host appearance carries.</summary>
        internal TextAlignment ParagraphAlignment { get; init; }

        /// <summary>Gets the culture of the language of the text, which selects fallback fonts and the digits of its number substitution.</summary>
        internal Globalization.CultureInfo Culture { get; init; } = Globalization.CultureInfo.CurrentCulture;

        /// <summary>Gets the number substitution of the text, or null for the one of its culture.</summary>
        internal NumberSubstitution? Numbers { get; init; }

        /// <summary>Gets the language tag that selects language specific glyph forms, or null for the default language.</summary>
        internal string? Language { get; init; }

        /// <summary>Gets the display scale of the host when its text is measured in display mode, or zero for ideal metrics.</summary>
        internal double DisplayPixelsPerDip { get; init; }

        /// <summary>Gets a value indicating whether the host hyphenates the words that do not fit on a line.</summary>
        internal bool IsHyphenationEnabled { get; init; }

        /// <summary>Gets the shaping options of a run with this appearance.</summary>
        /// <param name="rightToLeft">The direction of the run, or null to let the backend choose.</param>
        /// <returns>The direction, features, language and metrics mode.</returns>
        internal TextShapingOptions GetShapingOptions(bool? rightToLeft) =>
            new(rightToLeft, Features) { Language = Language, DisplayPixelsPerDip = DisplayPixelsPerDip };

        /// <summary>Applies the number substitution of the text to a piece of it; the substitution keeps the length of the text.</summary>
        /// <param name="text">The piece of the text.</param>
        /// <returns>The characters that are measured and drawn.</returns>
        internal string ShapeText(string text) => DigitSubstitution.Apply(text, Culture, Numbers);
    }

    /// <summary>Stores one measured text or visual fragment at its line advance.</summary>
    /// <param name="Text">The drawable text, when present.</param>
    /// <param name="Container">The embedded visual container, when present.</param>
    /// <param name="Child">The captured embedded child.</param>
    /// <param name="Size">The measured fragment size.</param>
    /// <param name="Baseline">The baseline relative to the fragment top.</param>
    /// <param name="X">The advance relative to the line start.</param>
    /// <param name="Background">The captured character background.</param>
    private sealed record InlineLayoutFragment(FormattedText? Text, InlineUIContainer? Container, UIElement? Child, Size Size, double Baseline, double X, Brush? Background)
    {
        /// <summary>Gets the first source UTF-16 offset represented by this fragment.</summary>
        internal int Start { get; init; }

        /// <summary>Gets the exclusive source UTF-16 offset represented by this fragment.</summary>
        internal int End { get; init; }

        /// <summary>Gets the physical leaf scopes represented by this shaped fragment.</summary>
        internal InlineContentSlice[] Content { get; init; } = [];

        /// <summary>Gets the effective alignment captured with the shaped range.</summary>
        internal BaselineAlignment Alignment { get; init; }

        /// <summary>Gets the captured effects enclosing this fragment's glyph drawing.</summary>
        internal InlineTextEffect[] Effects { get; init; } = [];

        /// <summary>Gets the displacement from the line baseline, including ideal-unit baseline rounding.</summary>
        internal double BaselineDisplacement { get; init; }

        /// <summary>Gets the ordered decoration strokes mapped to this fragment's advances.</summary>
        internal List<InlineLayoutDecoration> Decorations { get; init; } = [];

        /// <summary>Gets the bidirectional embedding level of the fragment.</summary>
        internal byte Level { get; init; }

        /// <summary>Gets a value indicating whether the fragment is shaped and read from right to left.</summary>
        internal bool IsRightToLeft => (Level & 1) != 0;
    }

    /// <summary>Captures a decoration's values and the brush belonging to its defining scope.</summary>
    /// <param name="Location">The requested location.</param>
    /// <param name="Pen">The independent explicit pen, if supplied.</param>
    /// <param name="Offset">The requested offset.</param>
    /// <param name="OffsetUnit">The offset unit.</param>
    /// <param name="ThicknessUnit">The thickness unit.</param>
    /// <param name="Foreground">The defining scope's foreground.</param>
    private sealed record InlineDecoration(TextDecorationLocation Location, Pen? Pen, double Offset, TextDecorationUnit OffsetUnit, TextDecorationUnit ThicknessUnit, Brush Foreground);

    /// <summary>Preserves the logical extent of one ordered decoration collection.</summary>
    /// <param name="Start">The first UTF-16 offset.</param>
    /// <param name="End">The exclusive UTF-16 end.</param>
    /// <param name="Decorations">The outer-to-inner decorations.</param>
    private sealed record InlineDecorationSlice(int Start, int End, InlineDecoration[] Decorations);

    /// <summary>Retains a physical inline's visible source extent independently of glyph appearance.</summary>
    /// <param name="Start">The first UTF-16 offset.</param>
    /// <param name="End">The exclusive UTF-16 end.</param>
    /// <param name="Element">The physical leaf.</param>
    private sealed record InlineContentSlice(int Start, int End, Inline Element);

    /// <summary>Stores one fully resolved decoration without changing glyph shaping ranges.</summary>
    /// <param name="X">The fragment-relative horizontal start.</param>
    /// <param name="Width">The horizontal extent.</param>
    /// <param name="Y">The fragment-top-relative stroke center.</param>
    /// <param name="Thickness">The resolved stroke thickness.</param>
    /// <param name="Decoration">The captured drawing resources.</param>
    private sealed record InlineLayoutDecoration(double X, double Width, double Y, double Thickness, InlineDecoration Decoration);
}
