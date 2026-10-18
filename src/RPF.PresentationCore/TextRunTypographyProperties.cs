// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v10.0.13 TextRunTypographyProperties.cs.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Diagnostics.CodeAnalysis;
using MS.Internal.Text.TextInterface;

namespace System.Windows.Media.TextFormatting;

#nullable disable

/// <summary>Describes the typography features to apply to a text run during OpenType layout.</summary>
public abstract class TextRunTypographyProperties
{
    /// <summary>Stores the cached native typography features.</summary>
    private DWriteFontFeature[] _features;

    /// <summary>Gets whether common readability ligatures are enabled.</summary>
    public abstract bool StandardLigatures { get; }

    /// <summary>Gets whether ligatures selected by surrounding context are enabled.</summary>
    public abstract bool ContextualLigatures { get; }

    /// <summary>Gets whether discretionary readability ligatures are enabled.</summary>
    public abstract bool DiscretionaryLigatures { get; }

    /// <summary>Gets whether historical ligature forms are enabled.</summary>
    public abstract bool HistoricalLigatures { get; }

    /// <summary>Gets whether alternate forms selected by surrounding context are enabled.</summary>
    public abstract bool ContextualAlternates { get; }

    /// <summary>Gets whether historical glyph forms are enabled.</summary>
    public abstract bool HistoricalForms { get; }

    /// <summary>Gets whether kerning adjustments are enabled.</summary>
    public abstract bool Kerning { get; }

    /// <summary>Gets whether spacing adjustments for capital letters are enabled.</summary>
    public abstract bool CapitalSpacing { get; }

    /// <summary>Gets whether punctuation forms follow the surrounding letter case.</summary>
    public abstract bool CaseSensitiveForms { get; }

    /// <summary>Gets whether the first font stylistic set is enabled.</summary>
    public abstract bool StylisticSet1 { get; }

    /// <summary>Gets whether the second font stylistic set is enabled.</summary>
    public abstract bool StylisticSet2 { get; }

    /// <summary>Gets whether the third font stylistic set is enabled.</summary>
    public abstract bool StylisticSet3 { get; }

    /// <summary>Gets whether the fourth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet4 { get; }

    /// <summary>Gets whether the fifth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet5 { get; }

    /// <summary>Gets whether the sixth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet6 { get; }

    /// <summary>Gets whether the seventh font stylistic set is enabled.</summary>
    public abstract bool StylisticSet7 { get; }

    /// <summary>Gets whether the eighth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet8 { get; }

    /// <summary>Gets whether the ninth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet9 { get; }

    /// <summary>Gets whether the tenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet10 { get; }

    /// <summary>Gets whether the eleventh font stylistic set is enabled.</summary>
    public abstract bool StylisticSet11 { get; }

    /// <summary>Gets whether the twelfth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet12 { get; }

    /// <summary>Gets whether the thirteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet13 { get; }

    /// <summary>Gets whether the fourteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet14 { get; }

    /// <summary>Gets whether the fifteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet15 { get; }

    /// <summary>Gets whether the sixteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet16 { get; }

    /// <summary>Gets whether the seventeenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet17 { get; }

    /// <summary>Gets whether the eighteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet18 { get; }

    /// <summary>Gets whether the nineteenth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet19 { get; }

    /// <summary>Gets whether the twentieth font stylistic set is enabled.</summary>
    public abstract bool StylisticSet20 { get; }

    /// <summary>Gets whether a slashed form replaces the nominal zero.</summary>
    public abstract bool SlashedZero { get; }

    /// <summary>Gets whether mathematical Greek forms replace regular forms.</summary>
    public abstract bool MathematicalGreek { get; }

    /// <summary>Gets whether preferred expert forms in East Asian fonts are enabled.</summary>
    public abstract bool EastAsianExpertForms { get; }

    /// <summary>Gets the typographic variant used for the text run.</summary>
    public abstract FontVariants Variants { get; }

    /// <summary>Gets the capital letter forms used for the text run.</summary>
    public abstract FontCapitals Capitals { get; }

    /// <summary>Gets the fractional numeral forms used for the text run.</summary>
    public abstract FontFraction Fraction { get; }

    /// <summary>Gets the numeral style used for the text run.</summary>
    public abstract FontNumeralStyle NumeralStyle { get; }

    /// <summary>Gets the numeral alignment used for the text run.</summary>
    public abstract FontNumeralAlignment NumeralAlignment { get; }

    /// <summary>Gets the glyph width style used in East Asian fonts.</summary>
    public abstract FontEastAsianWidths EastAsianWidths { get; }

    /// <summary>Gets the writing system and language forms used in East Asian fonts.</summary>
    public abstract FontEastAsianLanguage EastAsianLanguage { get; }

    /// <summary>Gets the index selecting standard swash forms.</summary>
    public abstract int StandardSwashes { get; }

    /// <summary>Gets the index selecting contextual swash forms.</summary>
    public abstract int ContextualSwashes { get; }

    /// <summary>Gets the index selecting alternate stylistic forms.</summary>
    public abstract int StylisticAlternates { get; }

    /// <summary>Gets the index selecting alternate annotation forms.</summary>
    public abstract int AnnotationAlternates { get; }

    /// <summary>Gets or sets the cached native feature array.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "The canonical internal cache intentionally permits replacing the shared feature array.")]
    internal DWriteFontFeature[] CachedFeatureSet
    {
        get => _features;
        set => _features = value;
    }

    /// <summary>Clears cached features after a typography property changes.</summary>
    protected void OnPropertiesChanged() => _features = null;
}
