// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.TextFormatting;

/// <summary>Associates a glyph run with a range of text source characters.</summary>
public sealed class IndexedGlyphRun
{
    /// <summary>Initializes a new instance of the <see cref="IndexedGlyphRun"/> class.</summary>
    /// <param name="textSourceCharacterIndex">The index of the first character in the text source.</param>
    /// <param name="textSourceCharacterLength">The number of text source characters.</param>
    /// <param name="glyphRun">The associated glyph run.</param>
    internal IndexedGlyphRun(int textSourceCharacterIndex, int textSourceCharacterLength, GlyphRun glyphRun)
    {
        TextSourceCharacterIndex = textSourceCharacterIndex;
        TextSourceLength = textSourceCharacterLength;
        GlyphRun = glyphRun;
    }

    /// <summary>Gets the index of the first character in the text source.</summary>
    public int TextSourceCharacterIndex { get; }

    /// <summary>Gets the number of characters in the text source range.</summary>
    public int TextSourceLength { get; }

    /// <summary>Gets the associated glyph run.</summary>
    public GlyphRun GlyphRun { get; }
}
