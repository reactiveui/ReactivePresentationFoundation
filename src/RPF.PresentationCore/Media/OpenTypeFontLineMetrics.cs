// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Stores the WPF-compatible line ascent and descent in font design units.</summary>
/// <param name="Ascent">The nonnegative distance above the baseline.</param>
/// <param name="Descent">The nonnegative distance below the baseline.</param>
/// <remarks>
/// A complete OS/2 table selects typographic metrics when USE_TYPO_METRICS is set,
/// or Windows metrics otherwise. Missing or short OS/2 tables and zero Windows
/// metrics fall back to hhea. Typographic zeroes do not trigger fallback. Line gaps
/// and the OS/2 version are ignored.
/// </remarks>
internal readonly record struct OpenTypeFontLineMetrics(int Ascent, int Descent)
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The horizontal header table tag.</summary>
    private const uint HorizontalHeaderTag = 0x68686561;

    /// <summary>The OS/2 length needed to read the Windows line metrics.</summary>
    private const int Os2Length = 78;

    /// <summary>The required horizontal header length.</summary>
    private const int HorizontalHeaderLength = 36;

    /// <summary>The OS/2 fsSelection offset.</summary>
    private const int SelectionOffset = 62;

    /// <summary>The OS/2 sTypoAscender offset.</summary>
    private const int TypoAscentOffset = 68;

    /// <summary>The OS/2 sTypoDescender offset.</summary>
    private const int TypoDescentOffset = 70;

    /// <summary>The OS/2 usWinAscent offset.</summary>
    private const int WinAscentOffset = 74;

    /// <summary>The OS/2 usWinDescent offset.</summary>
    private const int WinDescentOffset = 76;

    /// <summary>The hhea ascender offset.</summary>
    private const int HorizontalAscentOffset = 4;

    /// <summary>The hhea descender offset.</summary>
    private const int HorizontalDescentOffset = 6;

    /// <summary>The OS/2 fsSelection USE_TYPO_METRICS flag.</summary>
    private const ushort UseTypoMetrics = 0x0080;

    /// <summary>Reads the line metrics selected by WPF from a standalone SFNT font.</summary>
    /// <param name="data">The complete font data.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The unscaled ascent and descent.</returns>
    /// <exception cref="InvalidDataException">The font directory or required horizontal header is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported.</exception>
    internal static OpenTypeFontLineMetrics Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (tables.TryGetValue(Os2Tag, out var os2Range) && os2Range.Length >= Os2Length)
        {
            var os2 = OpenTypeFontMetrics.GetTable(data, tables, Os2Tag, Os2Length);
            if ((U16(os2, SelectionOffset) & UseTypoMetrics) != 0)
            {
                return new(Math.Max((int)I16(os2, TypoAscentOffset), 0), Math.Max(-I16(os2, TypoDescentOffset), 0));
            }

            var ascent = U16(os2, WinAscentOffset);
            var descent = Math.Abs((int)I16(os2, WinDescentOffset));
            if (ascent != 0 || descent != 0)
            {
                return new(ascent, descent);
            }
        }

        var hhea = OpenTypeFontMetrics.GetTable(data, tables, HorizontalHeaderTag, HorizontalHeaderLength);
        return new(U16(hhea, HorizontalAscentOffset), Math.Abs((int)I16(hhea, HorizontalDescentOffset)));
    }

    /// <summary>Reads an unsigned big-endian word at a validated table offset.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The unsigned word.</returns>
    private static ushort U16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt16BigEndian(data[offset..]);

    /// <summary>Reads a signed big-endian word at a validated table offset.</summary>
    /// <param name="data">The table bytes.</param>
    /// <param name="offset">The byte offset.</param>
    /// <returns>The signed word.</returns>
    private static short I16(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadInt16BigEndian(data[offset..]);
}
