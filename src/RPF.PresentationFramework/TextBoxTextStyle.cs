// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/TextProperties.cs.
using System.Globalization;
using System.Windows.Documents;
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace System.Windows.Controls;

/// <summary>
/// Captures the text properties of a text box (typeface, size, typography, number substitution and language) and measures and draws text with them,
/// through the services a text block uses.
/// </summary>
internal sealed class TextBoxTextStyle
{
    /// <summary>Initializes a new instance of the <see cref="TextBoxTextStyle"/> class from the current property values of a text box.</summary>
    /// <param name="box">The text box.</param>
    internal TextBoxTextStyle(TextBox box)
    {
        Typeface = new(box.FontFamily, box.FontStyle, box.FontWeight, box.FontStretch);
        Size = box.FontSize;
        Features = TypographyFeatures.Compile(box);
        Culture = GetCulture(box);
        Numbers = new(NumberSubstitution.GetCultureSource(box), NumberSubstitution.GetCultureOverride(box), NumberSubstitution.GetSubstitution(box));
    }

    /// <summary>Gets the requested typeface.</summary>
    internal Typeface Typeface { get; }

    /// <summary>Gets the font size.</summary>
    internal double Size { get; }

    /// <summary>Gets the OpenType features compiled from the typography properties, or null for the defaults of the font.</summary>
    internal string? Features { get; }

    /// <summary>Gets the culture of the language of the text.</summary>
    internal CultureInfo Culture { get; }

    /// <summary>Gets the number substitution of the text.</summary>
    internal NumberSubstitution Numbers { get; }

    /// <summary>Gets the characters of a text as they are shown, with the digits the number substitution asks for.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The shown text, which has the length of the text.</returns>
    internal string Display(string text) => DigitSubstitution.Apply(text, Culture, Numbers);

    /// <summary>Measures a run of text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The advance width.</returns>
    internal double Measure(ReadOnlySpan<char> text) => text.IsEmpty ? 0 : TextRunServices.Measure(Display(text.ToString()), Size, Typeface, new(null, Features)).Width;

    /// <summary>Draws a run of text with its brush, and the decorations of the text box when there are any.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    /// <param name="text">The text.</param>
    /// <param name="brush">The foreground brush.</param>
    /// <param name="origin">The top left corner of the text.</param>
    /// <param name="rightToLeft">Whether the run is shaped from right to left, or null to let the backend choose.</param>
    /// <param name="decorations">The decorations, or null.</param>
    internal void Draw(DrawingContext drawingContext, string text, Brush brush, Point origin, bool? rightToLeft, TextDecorationCollection? decorations)
    {
        if (text.Length == 0)
        {
            return;
        }

        var formatted = new FormattedText(Display(text), Culture, FlowDirection.LeftToRight, Typeface, Size, brush)
        {
            ShapingOptions = new(rightToLeft, Features),
        };
        if (decorations is { Count: > 0 })
        {
            formatted.SetTextDecorations(decorations);
        }

        drawingContext.DrawText(formatted, origin);
    }

    /// <summary>Gets the culture of the language of an element.</summary>
    /// <param name="box">The element.</param>
    /// <returns>The specific culture, or the invariant culture when the language has none.</returns>
    private static CultureInfo GetCulture(TextBox box)
    {
        try
        {
            return box.Language.GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            return CultureInfo.InvariantCulture;
        }
    }
}
