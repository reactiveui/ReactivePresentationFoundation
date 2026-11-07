// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Stores the synthesized vertical ascent and descent in font design units.</summary>
/// <param name="Ascent">The nonnegative synthesized ascent.</param>
/// <param name="Descent">The nonnegative synthesized descent.</param>
/// <remarks>
/// WPF selects OS/2 typographic metrics when the typographic ascent is nonnegative,
/// regardless of fsSelection. A negative typographic ascent selects Windows metrics;
/// an absent or short OS/2 table selects hhea instead.
/// </remarks>
internal readonly record struct OpenTypeFontVerticalFallback(int Ascent, int Descent)
{
    /// <summary>The OS/2 table tag.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The horizontal header table tag.</summary>
    private const uint HorizontalHeaderTag = 0x68686561;

    /// <summary>The OS/2 length needed to read Windows metrics.</summary>
    private const int Os2Length = 78;

    /// <summary>The required horizontal header length.</summary>
    private const int HorizontalHeaderLength = 36;

    /// <summary>The OS/2 typographic ascent offset.</summary>
    private const int TypoAscentOffset = 68;

    /// <summary>The OS/2 typographic descent offset.</summary>
    private const int TypoDescentOffset = 70;

    /// <summary>The OS/2 Windows ascent offset.</summary>
    private const int WinAscentOffset = 74;

    /// <summary>The OS/2 Windows descent offset.</summary>
    private const int WinDescentOffset = 76;

    /// <summary>The horizontal header ascent offset.</summary>
    private const int HorizontalAscentOffset = 4;

    /// <summary>The horizontal header descent offset.</summary>
    private const int HorizontalDescentOffset = 6;

    /// <summary>Reads the metrics WPF uses for synthesized vertical data.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The unscaled synthesized ascent and descent.</returns>
    /// <exception cref="InvalidDataException">The directory or required horizontal header is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported.</exception>
    internal static OpenTypeFontVerticalFallback Parse(ReadOnlySpan<byte> data, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        if (tables.TryGetValue(Os2Tag, out var range) && range.Length >= Os2Length)
        {
            var os2 = OpenTypeFontMetrics.GetTable(data, tables, Os2Tag, Os2Length);
            var ascent = I16(os2, TypoAscentOffset);
            return ascent >= 0
                ? new(ascent, Math.Min(Math.Abs((int)I16(os2, TypoDescentOffset)), short.MaxValue))
                : new(Math.Min((int)U16(os2, WinAscentOffset), short.MaxValue), Math.Min(Math.Abs((int)I16(os2, WinDescentOffset)), short.MaxValue));
        }

        var hhea = OpenTypeFontMetrics.GetTable(data, tables, HorizontalHeaderTag, HorizontalHeaderLength);
        return new(Math.Min((int)U16(hhea, HorizontalAscentOffset), short.MaxValue), Math.Max((int)I16(hhea, HorizontalDescentOffset), 0));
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
