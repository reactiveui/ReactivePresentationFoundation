// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Defines the versioned binary metadata layouts consumed by the reader.</summary>
internal sealed partial class OpenTypeFontMetadata
{
    /// <summary>The size of an SFNT word.</summary>
    private const int WordSize = 2;

    /// <summary>The required head table length.</summary>
    private const int HeadLength = 54;

    /// <summary>The required hhea table length.</summary>
    private const int HorizontalHeaderLength = 36;

    /// <summary>The common post header length.</summary>
    private const int PostHeaderLength = 32;

    /// <summary>The shortest recognized legacy version-0 OS/2 table.</summary>
    private const int LegacyOs2Length = 68;

    /// <summary>The complete Microsoft version-0 OS/2 length.</summary>
    private const int Os2VersionZeroLength = 78;

    /// <summary>The version-1 OS/2 minimum length.</summary>
    private const int Os2VersionOneLength = 86;

    /// <summary>The version-2 through version-4 OS/2 minimum length.</summary>
    private const int Os2VersionTwoLength = 96;

    /// <summary>The version-5 OS/2 minimum length.</summary>
    private const int Os2VersionFiveLength = 100;

    /// <summary>The first OS/2 version containing x-height and cap height.</summary>
    private const ushort Os2LetterHeightVersion = 2;

    /// <summary>The third OS/2 layout version.</summary>
    private const ushort Os2VersionThree = 3;

    /// <summary>The fourth OS/2 layout version.</summary>
    private const ushort Os2VersionFour = 4;

    /// <summary>The OS/2 version adding optical-size bounds.</summary>
    private const ushort Os2OpticalSizeVersion = 5;

    /// <summary>The head fontRevision offset.</summary>
    private const int FontRevisionOffset = 4;

    /// <summary>The head magic-number offset.</summary>
    private const int HeadMagicOffset = 12;

    /// <summary>The head unitsPerEm offset.</summary>
    private const int UnitsPerEmOffset = 18;

    /// <summary>The minimum supported design scale.</summary>
    private const int MinimumUnitsPerEm = 16;

    /// <summary>The maximum supported design scale.</summary>
    private const int MaximumUnitsPerEm = 16_384;

    /// <summary>The head macStyle offset.</summary>
    private const int MacStyleOffset = 44;

    /// <summary>The hhea ascender offset.</summary>
    private const int AscentOffset = 4;

    /// <summary>The hhea descender offset.</summary>
    private const int DescentOffset = 6;

    /// <summary>The hhea lineGap offset.</summary>
    private const int LineGapOffset = 8;

    /// <summary>The hhea metricDataFormat offset.</summary>
    private const int MetricFormatOffset = 32;

    /// <summary>The OS/2 usWeightClass offset.</summary>
    private const int WeightOffset = 4;

    /// <summary>The OS/2 usWidthClass offset.</summary>
    private const int WidthOffset = 6;

    /// <summary>The OS/2 fsType offset.</summary>
    private const int EmbeddingOffset = 8;

    /// <summary>The OS/2 yStrikeoutSize offset.</summary>
    private const int StrikeoutSizeOffset = 26;

    /// <summary>The OS/2 yStrikeoutPosition offset.</summary>
    private const int StrikeoutPositionOffset = 28;

    /// <summary>The OS/2 fsSelection offset.</summary>
    private const int SelectionOffset = 62;

    /// <summary>The OS/2 sTypoAscender offset.</summary>
    private const int TypoAscentOffset = 68;

    /// <summary>The OS/2 sTypoDescender offset.</summary>
    private const int TypoDescentOffset = 70;

    /// <summary>The OS/2 sTypoLineGap offset.</summary>
    private const int TypoLineGapOffset = 72;

    /// <summary>The OS/2 usWinAscent offset.</summary>
    private const int WinAscentOffset = 74;

    /// <summary>The OS/2 usWinDescent offset.</summary>
    private const int WinDescentOffset = 76;

    /// <summary>The OS/2 sxHeight offset.</summary>
    private const int XHeightOffset = 86;

    /// <summary>The OS/2 sCapHeight offset.</summary>
    private const int CapHeightOffset = 88;

    /// <summary>The OS/2 usLowerOpticalPointSize offset.</summary>
    private const int LowerOpticalOffset = 96;

    /// <summary>The OS/2 usUpperOpticalPointSize offset.</summary>
    private const int UpperOpticalOffset = 98;

    /// <summary>The post italicAngle offset.</summary>
    private const int ItalicAngleOffset = 4;

    /// <summary>The post underlinePosition offset.</summary>
    private const int UnderlinePositionOffset = 8;

    /// <summary>The post underlineThickness offset.</summary>
    private const int UnderlineThicknessOffset = 10;

    /// <summary>The post isFixedPitch offset.</summary>
    private const int FixedPitchOffset = 12;
}
