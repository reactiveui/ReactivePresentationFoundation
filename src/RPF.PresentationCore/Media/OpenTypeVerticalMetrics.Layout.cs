// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the raw vertical metric layouts.</summary>
internal sealed partial class OpenTypeVerticalMetrics
{
    /// <summary>The vhea table tag.</summary>
    private const uint VheaTag = 0x76686561;

    /// <summary>The vmtx table tag.</summary>
    private const uint VmtxTag = 0x766D7478;

    /// <summary>The maxp table tag.</summary>
    private const uint MaxpTag = 0x6D617870;

    /// <summary>The vertical-header version 1.0 identifier.</summary>
    private const uint VersionOne = 0x00010000;

    /// <summary>The vertical-header version 1.1 identifier, as encoded by OpenType.</summary>
    private const uint VersionOnePointOne = 0x00011000;

    /// <summary>The size of an SFNT word.</summary>
    private const int WordSize = 2;

    /// <summary>The complete vertical-header length.</summary>
    private const int HeaderLength = 36;

    /// <summary>The long vertical metric record length.</summary>
    private const int MetricRecordLength = 4;

    /// <summary>The maxp version and glyph-count prefix length.</summary>
    private const int MaximumProfilePrefixLength = 6;

    /// <summary>The required length of a TrueType maximum profile.</summary>
    private const int TrueTypeMaximumProfileLength = 32;

    /// <summary>The maxp glyph-count offset.</summary>
    private const int GlyphCountOffset = 4;

    /// <summary>The vertical ascent field offset.</summary>
    private const int AscentOffset = 4;

    /// <summary>The vertical descent field offset.</summary>
    private const int DescentOffset = 6;

    /// <summary>The version-dependent line-gap field offset.</summary>
    private const int LineGapOffset = 8;

    /// <summary>The declared maximum advance height offset.</summary>
    private const int AdvanceMaxOffset = 10;

    /// <summary>The declared minimum top bearing offset.</summary>
    private const int MinimumTopOffset = 12;

    /// <summary>The declared minimum bottom bearing offset.</summary>
    private const int MinimumBottomOffset = 14;

    /// <summary>The declared maximum vertical extent offset.</summary>
    private const int MaximumExtentOffset = 16;

    /// <summary>The first reserved word offset.</summary>
    private const int ReservedStart = 24;

    /// <summary>The zero-valued metric-data format offset.</summary>
    private const int MetricFormatOffset = 32;

    /// <summary>The long vertical metric count offset.</summary>
    private const int MetricCountOffset = 34;

    /// <summary>Stores raw vhea fields without platform metric interpretation.</summary>
    /// <param name="Version">The exact OpenType version identifier.</param>
    /// <param name="Ascent">The version-dependent signed ascent.</param>
    /// <param name="Descent">The version-dependent signed descent.</param>
    /// <param name="LineGap">Zero for version 1.0; the signed typographic gap for version 1.1.</param>
    /// <param name="AdvanceHeightMax">The declared maximum design-unit advance height.</param>
    /// <param name="MinTopSideBearing">The declared minimum signed top bearing.</param>
    /// <param name="MinBottomSideBearing">The declared minimum signed bottom bearing.</param>
    /// <param name="YMaxExtent">The declared maximum signed vertical extent.</param>
    internal readonly record struct VerticalHeader(
        uint Version,
        short Ascent,
        short Descent,
        short LineGap,
        ushort AdvanceHeightMax,
        short MinTopSideBearing,
        short MinBottomSideBearing,
        short YMaxExtent);
}
