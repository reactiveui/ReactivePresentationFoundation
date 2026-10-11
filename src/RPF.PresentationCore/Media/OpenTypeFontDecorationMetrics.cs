// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace System.Windows.Media;

/// <summary>Stores default-instance decoration metrics in font design units.</summary>
/// <param name="UnderlinePosition">The signed underline position.</param>
/// <param name="UnderlineThickness">The effective underline thickness.</param>
/// <param name="StrikethroughPosition">The signed strikethrough position.</param>
/// <param name="StrikethroughThickness">The effective strikethrough thickness.</param>
internal readonly record struct OpenTypeFontDecorationMetrics(int UnderlinePosition, int UnderlineThickness, int StrikethroughPosition, int StrikethroughThickness)
{
    /// <summary>The tag of the PostScript table.</summary>
    private const uint PostTag = 0x706F7374;

    /// <summary>The tag of the OS/2 table.</summary>
    private const uint Os2Tag = 0x4F532F32;

    /// <summary>The length of the common PostScript table header.</summary>
    private const int PostHeaderLength = 32;

    /// <summary>The length required for OS/2 decoration metrics.</summary>
    private const int Os2MinimumLength = 78;

    /// <summary>The offset of the underline position in the PostScript table.</summary>
    private const int UnderlinePositionOffset = 8;

    /// <summary>The offset of the underline thickness in the PostScript table.</summary>
    private const int UnderlineThicknessOffset = 10;

    /// <summary>The offset of the strikethrough thickness in the OS/2 table.</summary>
    private const int StrikethroughThicknessOffset = 26;

    /// <summary>The offset of the strikethrough position in the OS/2 table.</summary>
    private const int StrikethroughPositionOffset = 28;

    /// <summary>The denominator of the synthesized underline position.</summary>
    private const int UnderlinePositionDivisor = 10;

    /// <summary>The denominator of the synthesized underline thickness.</summary>
    private const int UnderlineThicknessDivisor = 14;

    /// <summary>The denominator of the synthesized strikethrough position.</summary>
    private const int StrikethroughPositionDivisor = 3;

    /// <summary>Half the underline-position divisor, for midpoint rounding.</summary>
    private const int UnderlinePositionRounding = 5;

    /// <summary>Half the underline-thickness divisor, for midpoint rounding.</summary>
    private const int UnderlineThicknessRounding = 7;

    /// <summary>Reads decoration metrics and applies WPF-compatible fallbacks.</summary>
    /// <param name="data">The complete standalone SFNT font.</param>
    /// <param name="unitsPerEm">The font design scale.</param>
    /// <param name="directoryOffset">The selected SFNT directory offset in the font bytes.</param>
    /// <returns>The effective decoration metrics in design units.</returns>
    /// <exception cref="InvalidDataException">The font table directory is malformed.</exception>
    /// <exception cref="NotSupportedException">The font container is unsupported.</exception>
    internal static OpenTypeFontDecorationMetrics Parse(ReadOnlySpan<byte> data, ushort unitsPerEm, int directoryOffset = 0)
    {
        var tables = OpenTypeFontMetrics.ReadDirectory(data, directoryOffset);
        var underlinePosition = -((unitsPerEm + UnderlinePositionRounding) / UnderlinePositionDivisor);
        var underlineThickness = (unitsPerEm + UnderlineThicknessRounding) / UnderlineThicknessDivisor;
        if (tables.TryGetValue(PostTag, out var postRange) && postRange.Length >= PostHeaderLength)
        {
            var post = data.Slice(postRange.Offset, postRange.Length);
            underlinePosition = BinaryPrimitives.ReadInt16BigEndian(post[UnderlinePositionOffset..]);
            var thickness = BinaryPrimitives.ReadUInt16BigEndian(post[UnderlineThicknessOffset..]);
            if (thickness != 0)
            {
                underlineThickness = thickness;
            }
        }

        var strikethroughPosition = unitsPerEm / StrikethroughPositionDivisor;
        var strikethroughThickness = underlineThickness;
        if (tables.TryGetValue(Os2Tag, out var os2Range) && os2Range.Length >= Os2MinimumLength)
        {
            var os2 = data.Slice(os2Range.Offset, os2Range.Length);
            strikethroughPosition = BinaryPrimitives.ReadInt16BigEndian(os2[StrikethroughPositionOffset..]);
            var thickness = BinaryPrimitives.ReadUInt16BigEndian(os2[StrikethroughThicknessOffset..]);
            if (thickness != 0)
            {
                strikethroughThickness = thickness;
            }
        }

        return new(underlinePosition, underlineThickness, strikethroughPosition, strikethroughThickness);
    }
}
