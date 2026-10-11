// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>One parsed glyph specification, stored by value in the list of parsed glyphs so that parsing allocates no object per glyph.</summary>
internal record struct ParsedGlyph
{
    /// <summary>Gets or sets the glyph index.</summary>
    internal ushort GlyphIndex { get; set; }

    /// <summary>Gets or sets the advance in hundredths of an em.</summary>
    internal double Advance { get; set; }

    /// <summary>Gets or sets the horizontal offset in hundredths of an em.</summary>
    internal double OffsetX { get; set; }

    /// <summary>Gets or sets the vertical offset in hundredths of an em.</summary>
    internal double OffsetY { get; set; }
}
