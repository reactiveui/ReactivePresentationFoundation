// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/TextProperties.cs.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using MS.Internal.Text;
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>
/// Captures the text properties of a text box (typeface, size, typography, number substitution, language and metrics mode) and measures and draws text with
/// them, through the services a text block uses.
/// </summary>
internal sealed class TextBoxTextStyle
{
    /// <summary>The line height relative to the font size that is used when no text backend is registered to report the line spacing of the font.</summary>
    private const double FallbackLineHeightRatio = 1.4;

    /// <summary>The text that stands for a line without text when the height of a line is measured.</summary>
    private const string LineProbe = " ";

    /// <summary>The formatted texts of the runs drawn recently, which this style keeps until a property it captures changes and the text box replaces it.</summary>
    private readonly TextBoxDrawnTexts _drawnTexts = new();

    /// <summary>Initializes a new instance of the <see cref="TextBoxTextStyle"/> class from the current property values of a text box.</summary>
    /// <param name="box">The text box.</param>
    internal TextBoxTextStyle(TextBox box)
    {
        Typeface = new(box.FontFamily, box.FontStyle, box.FontWeight, box.FontStretch);
        Size = box.FontSize;
        Features = TypographyFeatures.Compile(box);
        Culture = DynamicPropertyReader.GetCultureInfo(box);
        Language = DynamicPropertyReader.GetShapingLanguage(box);
        DisplayPixelsPerDip = DynamicPropertyReader.GetDisplayPixelsPerDip(box);
        Numbers = new(NumberSubstitution.GetCultureSource(box), NumberSubstitution.GetCultureOverride(box), NumberSubstitution.GetSubstitution(box));
        Measurer = TextServices.Measurer;
        LineHeight = MeasureLineHeight();
    }

    /// <summary>Gets the text measurement backend that was registered when the style was captured, which the line height was measured with.</summary>
    internal ITextMeasurer? Measurer { get; }

    /// <summary>Gets the requested typeface.</summary>
    internal Typeface Typeface { get; }

    /// <summary>Gets the font size.</summary>
    internal double Size { get; }

    /// <summary>Gets the OpenType features compiled from the typography properties, or null for the defaults of the font.</summary>
    internal string? Features { get; }

    /// <summary>Gets the culture of the language of the text.</summary>
    internal CultureInfo Culture { get; }

    /// <summary>Gets the language tag that is handed to the shaper, or null for the default language.</summary>
    internal string? Language { get; }

    /// <summary>Gets the display scale of the text in <see cref="TextFormattingMode.Display"/> mode, or zero in ideal mode.</summary>
    internal double DisplayPixelsPerDip { get; }

    /// <summary>Gets the number substitution of the text.</summary>
    internal NumberSubstitution Numbers { get; }

    /// <summary>Gets the height of a line: the line spacing of the typeface times the size, rounded to whole pixels in display mode.</summary>
    internal double LineHeight { get; }

    /// <summary>Determines whether the style still describes a text box: the backend and, in display mode, the display scale are the ones it was captured with.</summary>
    /// <param name="box">The text box.</param>
    /// <returns>True when the style can still be used.</returns>
    internal bool IsCurrent(TextBox box) =>
        ReferenceEquals(Measurer, TextServices.Measurer) && (DisplayPixelsPerDip <= 0 || Math.Abs(DisplayPixelsPerDip - DynamicPropertyReader.GetDisplayPixelsPerDip(box)) <= double.Epsilon);

    /// <summary>Gets the characters of a text as they are shown, with the digits the number substitution asks for.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The shown text, which has the length of the text.</returns>
    internal string Display(string text) => DigitSubstitution.Apply(text, Culture, Numbers);

    /// <summary>Gets the shaping options of a run of this style.</summary>
    /// <param name="rightToLeft">The direction of the run, or null to let the backend choose.</param>
    /// <returns>The direction, features, language and metrics mode.</returns>
    internal TextShapingOptions GetShapingOptions(bool? rightToLeft) => new(rightToLeft, Features) { Language = Language, DisplayPixelsPerDip = DisplayPixelsPerDip };

    /// <summary>Measures a run of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The advance width.</returns>
    internal double Measure(ReadOnlySpan<char> text) => text.IsEmpty ? 0 : TextRunServices.Measure(Display(text.ToString()), Size, Typeface, GetShapingOptions(null)).Width;

    /// <summary>Draws a run of text with its brush, and the decorations of the text box when there are any.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="text">The text.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="origin">The top left corner of the text.</param>
    /// <param name="rightToLeft">Whether the run is shaped from right to left, or null to let the backend choose.</param>
    /// <param name="decorations">The decorations, or null.</param>
    /// <remarks>
    /// The formatted text of a run is kept and drawn again while the run, its brush, direction and decorations stay the same, so that
    /// redrawing the unchanged lines of an edited text box formats no line again and the renderer keeps what it built for their glyph runs.
    /// </remarks>
    internal void Draw(DrawingContext drawingContext, ReadOnlySpan<char> text, Brush brush, Point origin, bool? rightToLeft, TextDecorationCollection? decorations)
    {
        if (text.IsEmpty)
        {
            return;
        }

        drawingContext.DrawText(_drawnTexts.Get(this, text, brush, rightToLeft, decorations, origin), origin);
    }

    /// <summary>Starts a drawing of the text box: the runs the previous drawing drew and this one does not draw again are dropped.</summary>
    internal void BeginDrawing() => _drawnTexts.BeginDrawing();

    /// <summary>Creates the formatted text of a run.</summary>
    /// <param name="text">The text.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="rightToLeft">Whether the run is shaped from right to left, or null to let the backend choose.</param>
    /// <param name="decorations">The decorations, or null.</param>
    /// <returns>The formatted text.</returns>
    internal FormattedText CreateFormattedText(string text, Brush brush, bool? rightToLeft, TextDecorationCollection? decorations)
    {
        var formatted = new FormattedText(Display(text), Culture, FlowDirection.LeftToRight, Typeface, Size, brush)
        {
            ShapingOptions = GetShapingOptions(rightToLeft),
        };
        if (DisplayPixelsPerDip > 0)
        {
            formatted.SetElementMetrics(TextFormattingMode.Display, DisplayPixelsPerDip);
        }

        if (decorations is { Count: > 0 })
        {
            formatted.SetTextDecorations(decorations);
        }

        return formatted;
    }

    /// <summary>Measures the height of a line: the line spacing of the typeface, as the text backend reports it for the size.</summary>
    /// <returns>The height, rounded to whole device pixels in display mode; a multiple of the size when no backend is registered or it reports no height.</returns>
    private double MeasureLineHeight()
    {
        var height = TextServices.Measurer is null ? 0 : TextRunServices.Measure(LineProbe, Size, Typeface, GetShapingOptions(null)).Height;
        return double.IsFinite(height) && height > 0 ? DisplayMetrics.RoundToPixels(height, DisplayPixelsPerDip) : Size * FallbackLineHeightRatio;
    }
}
