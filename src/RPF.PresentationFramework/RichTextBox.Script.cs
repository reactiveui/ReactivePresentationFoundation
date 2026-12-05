// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Draws subscript and superscript text: the font features of the text select the script glyphs, and text whose font has none is drawn smaller.</summary>
public partial class RichTextBox
{
    /// <summary>Gets how far subscript text is lowered below the baseline of normal text, and zero for other text and for text drawn with script glyphs.</summary>
    /// <param name="chunk">The drawn partition of text.</param>
    /// <returns>The shift down in device independent pixels.</returns>
    private static double ScriptDrop(RichChunk chunk) =>
        chunk.Element.GetValue(Documents.Typography.VariantsProperty) is FontVariants.Subscript ? chunk.Element.FontSize - chunk.FontSize : 0;
}
