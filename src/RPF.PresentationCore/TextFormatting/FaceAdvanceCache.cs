// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace System.Windows.Media.TextFormatting;

/// <summary>Looks up the glyph and advance of code points of one face.</summary>
internal sealed class FaceAdvanceCache
{
    /// <summary>The nominal character map.</summary>
    private readonly IDictionary<int, ushort> _characterMap;

    /// <summary>The advance widths in em.</summary>
    private readonly IDictionary<ushort, double> _advanceWidths;

    /// <summary>The advances read so far, shared by concurrent formatters. Hits avoid the single cold-write lock.</summary>
    private readonly ConcurrentDictionary<ushort, double> _advances = new(concurrencyLevel: 1, capacity: 0);

    /// <summary>Initializes a new instance of the <see cref="FaceAdvanceCache"/> class.</summary>
    /// <param name="face">The face.</param>
    internal FaceAdvanceCache(GlyphTypeface face)
    {
        _characterMap = face.CharacterToGlyphMap;
        _advanceWidths = face.AdvanceWidths;
        Kerning = face.FontData.ReadKerning();
    }

    /// <summary>Gets horizontal adjustment pairs in design units.</summary>
    internal OpenTypeKerning Kerning { get; }

    /// <summary>Determines whether the face has a glyph for a code point.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>Whether the character map contains the code point.</returns>
    internal bool HasGlyph(int codePoint) => _characterMap.ContainsKey(codePoint);

    /// <summary>Gets the glyph that shows a code point.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns>The glyph index, or the missing glyph.</returns>
    internal ushort GetGlyph(int codePoint) => _characterMap.TryGetValue(codePoint, out var glyph) ? glyph : (ushort)0;

    /// <summary>Gets the advance of a glyph.</summary>
    /// <param name="glyph">The glyph index.</param>
    /// <returns>The advance in em.</returns>
    internal double GetAdvance(ushort glyph)
    {
        if (_advances.TryGetValue(glyph, out var advance))
        {
            return advance;
        }

        advance = _advanceWidths.TryGetValue(glyph, out var width) ? width : 0;

        // The metrics are immutable; competing misses may read the same width without a value-factory allocation.
        return _advances.GetOrAdd(glyph, advance);
    }
}
