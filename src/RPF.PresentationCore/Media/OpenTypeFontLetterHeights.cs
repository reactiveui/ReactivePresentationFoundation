// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Reads unscaled capital and lowercase letter heights.</summary>
internal static class OpenTypeFontLetterHeights
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The earliest OS/2 version containing letter heights.</summary>
    private const int LetterHeightVersion = 2;

    /// <summary>The minimum OS/2 version 2 table length.</summary>
    private const int LetterHeightTableSize = 96;

    /// <summary>The offset of sxHeight in the OS/2 table.</summary>
    private const int XHeightOffset = 86;

    /// <summary>The offset of sCapHeight in the OS/2 table.</summary>
    private const int CapsHeightOffset = 88;

    /// <summary>The common denominator for WPF's height thresholds.</summary>
    private const int HeightScale = 10;

    /// <summary>The upper x-height threshold numerator.</summary>
    private const int XHeightMaximum = 9;

    /// <summary>The default capital height numerator.</summary>
    private const int DefaultCapsHeight = 7;

    /// <summary>The divisor for the default x-height.</summary>
    private const int DefaultXHeightDivisor = 2;

    /// <summary>Reads the capital height independently of the lowercase height.</summary>
    /// <param name="data">The complete standalone font.</param>
    /// <param name="metrics">The previously parsed font metrics.</param>
    /// <param name="readYMax">Reads a mapped glyph's maximum y coordinate.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The capital height in design units.</returns>
    internal static int ReadCapsHeight(ReadOnlySpan<byte> data, OpenTypeFontMetrics metrics, Func<ushort, int> readYMax, int directoryOffset = 0) =>
        ReadHeight(data, metrics, readYMax, CapsHeightOffset, 'H', isCaps: true, directoryOffset);

    /// <summary>Reads the lowercase height independently of the capital height.</summary>
    /// <param name="data">The complete standalone font.</param>
    /// <param name="metrics">The previously parsed font metrics.</param>
    /// <param name="readYMax">Reads a mapped glyph's maximum y coordinate.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The lowercase height in design units.</returns>
    internal static int ReadXHeight(ReadOnlySpan<byte> data, OpenTypeFontMetrics metrics, Func<ushort, int> readYMax, int directoryOffset = 0) =>
        ReadHeight(data, metrics, readYMax, XHeightOffset, 'x', isCaps: false, directoryOffset);

    /// <summary>Resolves a metadata value, mapped glyph, or WPF default.</summary>
    /// <param name="data">The complete standalone font.</param>
    /// <param name="metrics">The previously parsed font metrics.</param>
    /// <param name="readYMax">Reads a mapped glyph's maximum y coordinate.</param>
    /// <param name="offset">The OS/2 height field offset.</param>
    /// <param name="character">The fallback character.</param>
    /// <param name="isCaps">Whether to use the capital-height thresholds.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The resolved height in design units.</returns>
    private static int ReadHeight(ReadOnlySpan<byte> data, OpenTypeFontMetrics metrics, Func<ushort, int> readYMax, int offset, char character, bool isCaps, int directoryOffset)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        ArgumentNullException.ThrowIfNull(readYMax);
        var units = metrics.UnitsPerEm;
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (tables.TryGetValue(Os2Tag, out var range) && range.Length >= LetterHeightTableSize)
        {
            var table = data.Slice(range.Offset, range.Length);
            if (BinaryPrimitives.ReadUInt16BigEndian(table) >= LetterHeightVersion)
            {
                var value = BinaryPrimitives.ReadInt16BigEndian(table[offset..]);
                if (IsAcceptable(value, units, isCaps))
                {
                    return value;
                }
            }
        }

        // WPF derives letter heights from a Unicode cmap when OS/2 does not supply them.
        var glyph = metrics.UsesSymbolMap ? (ushort)0 : metrics.MapCharacter(character);
        if (glyph != 0)
        {
            var value = readYMax(glyph);
            if (IsAcceptable(value, units, isCaps))
            {
                return value;
            }
        }

        return isCaps ? (DefaultCapsHeight * units) / HeightScale : units / DefaultXHeightDivisor;
    }

    /// <summary>Checks the WPF range for an OS/2 or glyph-derived height.</summary>
    /// <param name="value">The candidate height in design units.</param>
    /// <param name="units">The units per em.</param>
    /// <param name="isCaps">Whether to use the capital-height thresholds.</param>
    /// <returns>Whether the candidate is accepted.</returns>
    private static bool IsAcceptable(int value, int units, bool isCaps) =>
        (long)value * HeightScale > units && (isCaps ? value <= units : (long)value * HeightScale < XHeightMaximum * units);
}
