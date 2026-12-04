// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/DynamicPropertyReader.cs.
using System.Globalization;
using System.Windows.Media.TextFormatting;
using RPF.Media;

namespace MS.Internal.Text;

/// <summary>
/// Captures the text options of one run of flow content (its language, number substitution and metrics mode) and measures, shapes and draws the text of the
/// run with them, through the helpers that <c>TextBlock</c> uses.
/// </summary>
internal sealed class RunTextOptions
{
    /// <summary>The options of a run that asks for nothing: ideal metrics, the default language and the digits as typed.</summary>
    internal static readonly RunTextOptions Ideal = new();

    /// <summary>The culture of the language of the run, or null for the culture of the current thread.</summary>
    private readonly CultureInfo? _culture;

    /// <summary>Initializes a new instance of the <see cref="RunTextOptions"/> class from the current property values of an element.</summary>
    /// <param name="element">The text element or text container whose options are read.</param>
    /// <param name="hostPixelsPerDip">The device scale of the host, which is the scale of the run when it is measured in display mode.</param>
    internal RunTextOptions(DependencyObject element, double hostPixelsPerDip)
    {
        _culture = DynamicPropertyReader.GetCultureInfo(element);
        Language = DynamicPropertyReader.GetShapingLanguage(element);
        Numbers = DynamicPropertyReader.GetNumberSubstitutionOrNull(element);
        DisplayPixelsPerDip = DynamicPropertyReader.GetDisplayPixelsPerDip(element, hostPixelsPerDip);
    }

    /// <summary>Initializes a new instance of the <see cref="RunTextOptions"/> class that asks for nothing.</summary>
    private RunTextOptions()
    {
    }

    /// <summary>Gets the culture of the language of the run.</summary>
    internal CultureInfo Culture => _culture ?? CultureInfo.CurrentCulture;

    /// <summary>Gets the language tag that is handed to the shaper, or null for the default language.</summary>
    internal string? Language { get; }

    /// <summary>Gets the number substitution of the run, or null for the digits as typed.</summary>
    internal NumberSubstitution? Numbers { get; }

    /// <summary>Gets the display scale of the run in <see cref="TextFormattingMode.Display"/> mode, or zero in ideal mode.</summary>
    internal double DisplayPixelsPerDip { get; }

    /// <summary>Gets the characters of a text as they are measured and drawn, with the digits the number substitution asks for.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The shown text, which has the length of the text.</returns>
    internal string Display(string text) => Numbers is null ? text : DigitSubstitution.Apply(text, Culture, Numbers);

    /// <summary>Gets the shaping options of a run with these options.</summary>
    /// <param name="rightToLeft">The direction of the run, or null to let the backend choose.</param>
    /// <param name="features">The OpenType features, or null for the defaults of the font.</param>
    /// <returns>The direction, features, language and metrics mode.</returns>
    internal TextShapingOptions GetShapingOptions(bool? rightToLeft = null, string? features = null) =>
        new(rightToLeft, features) { Language = Language, DisplayPixelsPerDip = DisplayPixelsPerDip };

    /// <summary>Measures a piece of text; the height of the piece is rounded to whole device pixels in display mode.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <returns>The size of the text.</returns>
    internal Size Measure(string text, double fontSize, Typeface typeface)
    {
        var size = TextRunServices.Measure(Display(text), fontSize, typeface, GetShapingOptions());
        return DisplayPixelsPerDip > 0 ? new(size.Width, DisplayMetrics.RoundToPixels(size.Height, DisplayPixelsPerDip)) : size;
    }

    /// <summary>Shapes a piece of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="typeface">The font face.</param>
    /// <returns>The positioned UTF-16 clusters.</returns>
    internal IReadOnlyList<TextCluster> Shape(string text, double fontSize, Typeface typeface) =>
        TextRunServices.Shape(Display(text), fontSize, typeface, GetShapingOptions());

    /// <summary>Creates the formatted text that draws a piece of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The brush of the text.</param>
    /// <returns>The formatted text, whose shaping options and metrics mode are the ones of the run.</returns>
    internal FormattedText CreateFormattedText(string text, Typeface typeface, double fontSize, Brush foreground)
    {
        var formatted = new FormattedText(Display(text), Culture, FlowDirection.LeftToRight, typeface, fontSize, foreground)
        {
            ShapingOptions = GetShapingOptions(),
        };
        if (DisplayPixelsPerDip > 0)
        {
            formatted.SetElementMetrics(TextFormattingMode.Display, DisplayPixelsPerDip);
        }

        return formatted;
    }
}
