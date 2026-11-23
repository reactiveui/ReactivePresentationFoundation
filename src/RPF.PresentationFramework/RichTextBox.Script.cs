// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Draws subscript and superscript text, which the shaping of RPF does not take from the font features.</summary>
public partial class RichTextBox
{
    /// <summary>Defines the number of thirds of the size at which subscript and superscript text is drawn.</summary>
    private const double ScriptSizeThirds = 2;

    /// <summary>Defines the divisor of the thirds.</summary>
    private const double Thirds = 3;

    /// <summary>Gets the font size at which an element is measured and drawn, which is smaller for subscript and superscript text.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>The font size.</returns>
    private static double ScriptFontSize(Documents.TextElement element) =>
        IsScript(element) ? element.FontSize * ScriptSizeThirds / Thirds : element.FontSize;

    /// <summary>Gets how far subscript text is lowered, so that its baseline is below the baseline of normal text, and zero for the other text.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>The shift down in device independent pixels.</returns>
    private static double ScriptDrop(Documents.TextElement element) =>
        element.GetValue(Documents.Typography.VariantsProperty) is FontVariants.Subscript ? element.FontSize - ScriptFontSize(element) : 0;

    /// <summary>Gets whether an element is drawn as subscript or superscript.</summary>
    /// <param name="element">The text element.</param>
    /// <returns>Whether the font variant of the element is a script variant.</returns>
    private static bool IsScript(Documents.TextElement element) =>
        element.GetValue(Documents.Typography.VariantsProperty) is FontVariants.Subscript or FontVariants.Superscript;
}
