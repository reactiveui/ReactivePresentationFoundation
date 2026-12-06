// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
namespace System.Windows.Documents;

/// <summary>The text of one <see cref="Glyphs"/> element of a fixed page, or of a part of it, in reading order.</summary>
/// <param name="Node">The node that identifies the element on its page.</param>
/// <param name="Element">The element: a glyph run, or an image that stands for one embedded object in the text.</param>
/// <param name="Text">The characters of the run; a run that the flow text separates from the next one ends in a space.</param>
/// <param name="Break">What separates the text of the run from the text of the run before it.</param>
/// <param name="Line">The index of the line of the run on its page, in reading order.</param>
/// <param name="Paragraph">The index of the paragraph of the run on its page, in reading order.</param>
/// <param name="StartIndex">The index in the Unicode string of the element of the first character of the run.</param>
/// <param name="TrailingSpace">Whether the last character of the text is the space that the flow text adds and not a character of the element.</param>
/// <param name="NavigateUri">The hyperlink destination of the element, resolved as a link; null when the element is not a link.</param>
internal sealed record FixedTextRun(
    FixedNode Node,
    UIElement Element,
    string Text,
    FixedTextBreak Break = FixedTextBreak.Paragraph,
    int Line = 0,
    int Paragraph = 0,
    int StartIndex = 0,
    bool TrailingSpace = false,
    Uri? NavigateUri = null)
{
    /// <summary>Gets the glyph run element of the run, or null for an image.</summary>
    internal Glyphs? Glyphs => Element as Glyphs;

    /// <summary>Gets the number of characters of the run that belong to the element.</summary>
    internal int GlyphLength => TrailingSpace ? Text.Length - 1 : Text.Length;
}
