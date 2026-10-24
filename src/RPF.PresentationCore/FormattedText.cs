// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Describes text with a font face and brush.</summary>
public class FormattedText
{
    /// <summary>Initializes a new instance of the <see cref = "FormattedText"/> class.</summary>
    /// <param name = "textToFormat">The textToFormat value.</param>
    /// <param name = "culture">The culture value.</param>
    /// <param name = "flowDirection">The flowDirection value.</param>
    /// <param name = "typeface">The typeface value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "foreground">The foreground value.</param>
    public FormattedText(string textToFormat, Globalization.CultureInfo culture, FlowDirection flowDirection, Typeface typeface, double fontSize, Brush foreground)
    {
        ArgumentNullException.ThrowIfNull(textToFormat);
        ArgumentNullException.ThrowIfNull(culture);
        ArgumentNullException.ThrowIfNull(typeface);
        ArgumentNullException.ThrowIfNull(foreground);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(fontSize);
        if (!double.IsFinite(fontSize))
        {
            throw new ArgumentOutOfRangeException(nameof(fontSize));
        }

        Text = textToFormat;
        Culture = culture;
        FlowDirection = flowDirection;
        Typeface = typeface;
        FontSize = fontSize;
        Foreground = foreground;
    }

    /// <summary>Initializes a new instance of the <see cref="FormattedText"/> class.</summary>
    /// <param name="textToFormat">The text to format.</param>
    /// <param name="culture">The text culture.</param>
    /// <param name="flowDirection">The text flow direction.</param>
    /// <param name="typeface">The font face.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="pixelsPerDip">The pixels-per-device-independent-pixel scale.</param>
    public FormattedText(
        string textToFormat,
        Globalization.CultureInfo culture,
        FlowDirection flowDirection,
        Typeface typeface,
        double fontSize,
        Brush foreground,
        double pixelsPerDip)
        : this(textToFormat, culture, flowDirection, typeface, fontSize, foreground)
    {
        ValidatePixelsPerDip(pixelsPerDip);
    }

    /// <summary>Gets the text.</summary>
    public string Text { get; }

    /// <summary>Gets the culture.</summary>
    public Globalization.CultureInfo Culture { get; }

    /// <summary>Gets the flow direction.</summary>
    public FlowDirection FlowDirection { get; }

    /// <summary>Gets the font face.</summary>
    public Typeface Typeface { get; }

    /// <summary>Gets the font size.</summary>
    public double FontSize { get; }

    /// <summary>Gets the foreground.</summary>
    public Brush Foreground { get; }

    /// <summary>Gets the measured width.</summary>
    public double Width => TextServices.MeasureFormatted(Text, FontSize, Typeface).Width;

    /// <summary>Gets the measured height.</summary>
    public double Height => TextServices.MeasureFormatted(Text, FontSize, Typeface).Height;

    /// <summary>Gets the distance from the line's top to its baseline.</summary>
    public double Baseline => TextServices.MeasureBaseline(Text, FontSize, Typeface);

    /// <summary>Validates a display scale.</summary>
    /// <param name="pixelsPerDip">The display scale.</param>
    private static void ValidatePixelsPerDip(double pixelsPerDip)
    {
        if (pixelsPerDip > 0 && double.IsFinite(pixelsPerDip))
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(pixelsPerDip));
    }
}
