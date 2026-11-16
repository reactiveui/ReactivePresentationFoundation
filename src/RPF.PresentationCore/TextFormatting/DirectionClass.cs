// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/UnicodeClasses.cs.
namespace RPF.Media;

/// <summary>The bidirectional character classes, numbered as in WPF.</summary>
internal enum DirectionClass
{
    /// <summary>A strong left-to-right character.</summary>
    Left = 0,

    /// <summary>A strong right-to-left character.</summary>
    Right = 1,

    /// <summary>An Arabic number.</summary>
    ArabicNumber = 2,

    /// <summary>A European number.</summary>
    EuropeanNumber = 3,

    /// <summary>An Arabic letter.</summary>
    ArabicLetter = 4,

    /// <summary>A European number separator.</summary>
    EuropeanSeparator = 5,

    /// <summary>A common number separator.</summary>
    CommonSeparator = 6,

    /// <summary>A European number terminator.</summary>
    EuropeanTerminator = 7,

    /// <summary>A nonspacing mark.</summary>
    NonSpacingMark = 8,

    /// <summary>A boundary neutral, removed from the analysis.</summary>
    BoundaryNeutral = 9,

    /// <summary>The generic neutral used internally.</summary>
    GenericNeutral = 10,

    /// <summary>A paragraph separator.</summary>
    ParagraphSeparator = 11,

    /// <summary>The left-to-right embedding control.</summary>
    LeftToRightEmbedding = 12,

    /// <summary>The left-to-right override control.</summary>
    LeftToRightOverride = 13,

    /// <summary>The right-to-left embedding control.</summary>
    RightToLeftEmbedding = 14,

    /// <summary>The right-to-left override control.</summary>
    RightToLeftOverride = 15,

    /// <summary>The pop directional formatting control.</summary>
    PopDirectionalFormat = 16,

    /// <summary>A segment separator such as a tab.</summary>
    SegmentSeparator = 17,

    /// <summary>White space.</summary>
    WhiteSpace = 18,

    /// <summary>Any other neutral.</summary>
    OtherNeutral = 19,
}
