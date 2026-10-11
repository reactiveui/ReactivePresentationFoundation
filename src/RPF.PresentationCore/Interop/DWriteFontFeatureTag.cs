// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 DWriteFontFeatureTag.h.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;

namespace MS.Internal.Text.TextInterface;

#nullable disable

/// <summary>Identifies the OpenType typographic features supplied by a font.</summary>
[SuppressMessage("Style", "RCS1154", Justification = "Preserves the pinned WPF native header declaration order.")]
internal enum DWriteFontFeatureTag
{
    /// <summary>Identifies the AlternativeFractions feature.</summary>
    AlternativeFractions = 0x6372_6661,

    /// <summary>Identifies the PetiteCapitalsFromCapitals feature.</summary>
    PetiteCapitalsFromCapitals = 0x6370_3263,

    /// <summary>Identifies the SmallCapitalsFromCapitals feature.</summary>
    SmallCapitalsFromCapitals = 0x6373_3263,

    /// <summary>Identifies the ContextualAlternates feature.</summary>
    ContextualAlternates = 0x746c_6163,

    /// <summary>Identifies the CaseSensitiveForms feature.</summary>
    CaseSensitiveForms = 0x6573_6163,

    /// <summary>Identifies the GlyphCompositionDecomposition feature.</summary>
    GlyphCompositionDecomposition = 0x706d_6363,

    /// <summary>Identifies the ContextualLigatures feature.</summary>
    ContextualLigatures = 0x6769_6c63,

    /// <summary>Identifies the CapitalSpacing feature.</summary>
    CapitalSpacing = 0x7073_7063,

    /// <summary>Identifies the ContextualSwash feature.</summary>
    ContextualSwash = 0x6877_7363,

    /// <summary>Identifies the CursivePositioning feature.</summary>
    CursivePositioning = 0x7372_7563,

    /// <summary>Identifies the Default feature.</summary>
    Default = 0x746c_6664,

    /// <summary>Identifies the DiscretionaryLigatures feature.</summary>
    DiscretionaryLigatures = 0x6769_6c64,

    /// <summary>Identifies the ExpertForms feature.</summary>
    ExpertForms = 0x7470_7865,

    /// <summary>Identifies the Fractions feature.</summary>
    Fractions = 0x6361_7266,

    /// <summary>Identifies the FullWidth feature.</summary>
    FullWidth = 0x6469_7766,

    /// <summary>Identifies the HalfForms feature.</summary>
    HalfForms = 0x666c_6168,

    /// <summary>Identifies the HalantForms feature.</summary>
    HalantForms = 0x6e6c_6168,

    /// <summary>Identifies the AlternateHalfWidth feature.</summary>
    AlternateHalfWidth = 0x746c_6168,

    /// <summary>Identifies the HistoricalForms feature.</summary>
    HistoricalForms = 0x7473_6968,

    /// <summary>Identifies the HorizontalKanaAlternates feature.</summary>
    HorizontalKanaAlternates = 0x616e_6b68,

    /// <summary>Identifies the HistoricalLigatures feature.</summary>
    HistoricalLigatures = 0x6769_6c68,

    /// <summary>Identifies the HalfWidth feature.</summary>
    HalfWidth = 0x6469_7768,

    /// <summary>Identifies the HojoKanjiForms feature.</summary>
    HojoKanjiForms = 0x6f6a_6f68,

    /// <summary>Identifies the JIS04Forms feature.</summary>
    JIS04Forms = 0x3430_706a,

    /// <summary>Identifies the JIS78Forms feature.</summary>
    JIS78Forms = 0x3837_706a,

    /// <summary>Identifies the JIS83Forms feature.</summary>
    JIS83Forms = 0x3338_706a,

    /// <summary>Identifies the JIS90Forms feature.</summary>
    JIS90Forms = 0x3039_706a,

    /// <summary>Identifies the Kerning feature.</summary>
    Kerning = 0x6e72_656b,

    /// <summary>Identifies the StandardLigatures feature.</summary>
    StandardLigatures = 0x6167_696c,

    /// <summary>Identifies the LiningFigures feature.</summary>
    LiningFigures = 0x6d75_6e6c,

    /// <summary>Identifies the LocalizedForms feature.</summary>
    LocalizedForms = 0x6c63_6f6c,

    /// <summary>Identifies the MarkPositioning feature.</summary>
    MarkPositioning = 0x6b72_616d,

    /// <summary>Identifies the MathematicalGreek feature.</summary>
    MathematicalGreek = 0x6b72_676d,

    /// <summary>Identifies the MarkToMarkPositioning feature.</summary>
    MarkToMarkPositioning = 0x6b6d_6b6d,

    /// <summary>Identifies the AlternateAnnotationForms feature.</summary>
    AlternateAnnotationForms = 0x746c_616e,

    /// <summary>Identifies the NLCKanjiForms feature.</summary>
    NLCKanjiForms = 0x6b63_6c6e,

    /// <summary>Identifies the OldStyleFigures feature.</summary>
    OldStyleFigures = 0x6d75_6e6f,

    /// <summary>Identifies the Ordinals feature.</summary>
    Ordinals = 0x6e64_726f,

    /// <summary>Identifies the ProportionalAlternateWidth feature.</summary>
    ProportionalAlternateWidth = 0x746c_6170,

    /// <summary>Identifies the PetiteCapitals feature.</summary>
    PetiteCapitals = 0x7061_6370,

    /// <summary>Identifies the ProportionalFigures feature.</summary>
    ProportionalFigures = 0x6d75_6e70,

    /// <summary>Identifies the ProportionalWidths feature.</summary>
    ProportionalWidths = 0x6469_7770,

    /// <summary>Identifies the QuarterWidths feature.</summary>
    QuarterWidths = 0x6469_7771,

    /// <summary>Identifies the RequiredLigatures feature.</summary>
    RequiredLigatures = 0x6769_6c72,

    /// <summary>Identifies the RubyNotationForms feature.</summary>
    RubyNotationForms = 0x7962_7572,

    /// <summary>Identifies the StylisticAlternates feature.</summary>
    StylisticAlternates = 0x746c_6173,

    /// <summary>Identifies the ScientificInferiors feature.</summary>
    ScientificInferiors = 0x666e_6973,

    /// <summary>Identifies the SmallCapitals feature.</summary>
    SmallCapitals = 0x7063_6d73,

    /// <summary>Identifies the SimplifiedForms feature.</summary>
    SimplifiedForms = 0x6c70_6d73,

    /// <summary>Identifies the StylisticSet1 feature.</summary>
    StylisticSet1 = 0x3130_7373,

    /// <summary>Identifies the StylisticSet2 feature.</summary>
    StylisticSet2 = 0x3230_7373,

    /// <summary>Identifies the StylisticSet3 feature.</summary>
    StylisticSet3 = 0x3330_7373,

    /// <summary>Identifies the StylisticSet4 feature.</summary>
    StylisticSet4 = 0x3430_7373,

    /// <summary>Identifies the StylisticSet5 feature.</summary>
    StylisticSet5 = 0x3530_7373,

    /// <summary>Identifies the StylisticSet6 feature.</summary>
    StylisticSet6 = 0x3630_7373,

    /// <summary>Identifies the StylisticSet7 feature.</summary>
    StylisticSet7 = 0x3730_7373,

    /// <summary>Identifies the StylisticSet8 feature.</summary>
    StylisticSet8 = 0x3830_7373,

    /// <summary>Identifies the StylisticSet9 feature.</summary>
    StylisticSet9 = 0x3930_7373,

    /// <summary>Identifies the StylisticSet10 feature.</summary>
    StylisticSet10 = 0x3031_7373,

    /// <summary>Identifies the StylisticSet11 feature.</summary>
    StylisticSet11 = 0x3131_7373,

    /// <summary>Identifies the StylisticSet12 feature.</summary>
    StylisticSet12 = 0x3231_7373,

    /// <summary>Identifies the StylisticSet13 feature.</summary>
    StylisticSet13 = 0x3331_7373,

    /// <summary>Identifies the StylisticSet14 feature.</summary>
    StylisticSet14 = 0x3431_7373,

    /// <summary>Identifies the StylisticSet15 feature.</summary>
    StylisticSet15 = 0x3531_7373,

    /// <summary>Identifies the StylisticSet16 feature.</summary>
    StylisticSet16 = 0x3631_7373,

    /// <summary>Identifies the StylisticSet17 feature.</summary>
    StylisticSet17 = 0x3731_7373,

    /// <summary>Identifies the StylisticSet18 feature.</summary>
    StylisticSet18 = 0x3831_7373,

    /// <summary>Identifies the StylisticSet19 feature.</summary>
    StylisticSet19 = 0x3931_7373,

    /// <summary>Identifies the StylisticSet20 feature.</summary>
    StylisticSet20 = 0x3032_7373,

    /// <summary>Identifies the Subscript feature.</summary>
    Subscript = 0x7362_7573,

    /// <summary>Identifies the Superscript feature.</summary>
    Superscript = 0x7370_7573,

    /// <summary>Identifies the Swash feature.</summary>
    Swash = 0x6873_7773,

    /// <summary>Identifies the Titling feature.</summary>
    Titling = 0x6c74_6974,

    /// <summary>Identifies the TraditionalNameForms feature.</summary>
    TraditionalNameForms = 0x6d61_6e74,

    /// <summary>Identifies the TabularFigures feature.</summary>
    TabularFigures = 0x6d75_6e74,

    /// <summary>Identifies the TraditionalForms feature.</summary>
    TraditionalForms = 0x6461_7274,

    /// <summary>Identifies the ThirdWidths feature.</summary>
    ThirdWidths = 0x6469_7774,

    /// <summary>Identifies the Unicase feature.</summary>
    Unicase = 0x6369_6e75,

    /// <summary>Identifies the SlashedZero feature.</summary>
    SlashedZero = 0x6f72_657a,
}
