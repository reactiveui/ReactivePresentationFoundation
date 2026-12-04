// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.TextFormatting;

namespace System.Windows.Media;

/// <content>The text options of the element that owns the text: the metrics mode and the digits of the number substitution.</content>
public partial class FormattedText
{
    /// <summary>Gets the metrics mode of the text.</summary>
    internal TextFormattingMode FormattingMode => _formattingMode;

    /// <summary>Gets the characters that are measured and drawn for the whole text: the digits of its number substitution, or the text itself.</summary>
    /// <returns>The text with the digits of the number substitution of the base style.</returns>
    internal string GetPlainShapedText() => ShapeText(Text, _baseStyle);

    /// <summary>Sets the metrics mode and the display scale of the element that owns the text.</summary>
    /// <param name="mode">The mode.</param>
    /// <param name="pixelsPerDip">The display scale of the element.</param>
    internal void SetElementMetrics(TextFormattingMode mode, double pixelsPerDip)
    {
        _pixelsPerDip = pixelsPerDip;
        SetFormattingMode(mode);
    }

    /// <summary>Applies the number substitution of a style to a piece of the text; the substitution keeps the length of the text.</summary>
    /// <param name="text">The piece of the text.</param>
    /// <param name="style">The style of the piece.</param>
    /// <returns>The piece with the digits of the number substitution, or the piece itself.</returns>
    private static string ShapeText(string text, Style style) => DigitSubstitution.Apply(text, style.Culture, style.Numbers);

    /// <summary>Sets the metrics mode of the text.</summary>
    /// <param name="mode">The mode.</param>
    private void SetFormattingMode(TextFormattingMode mode)
    {
        _formattingMode = mode;
        ApplyFormattingMode();
    }

    /// <summary>Makes the shaping options of a text in display mode follow the display scale.</summary>
    private void ApplyFormattingMode()
    {
        if (_formattingMode == TextFormattingMode.Display)
        {
            ShapingOptions = ShapingOptions with { DisplayPixelsPerDip = _pixelsPerDip };
        }
    }

    /// <summary>Makes a number substitution of the whole text part of the base style, so that the text stays plain.</summary>
    /// <param name="wasPlain">Whether every character had the base style before the substitution.</param>
    private void AdoptWholeTextStyle(bool wasPlain)
    {
        if (wasPlain && _styles.Length > 0)
        {
            _baseStyle = _styles[0];
        }
    }
}
