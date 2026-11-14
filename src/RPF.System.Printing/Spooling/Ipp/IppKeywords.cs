// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>The keywords and enumeration values of IPP that the print system translates to and from print ticket settings.</summary>
internal static class IppKeywords
{
    /// <summary>The orientation value for portrait.</summary>
    internal const int Portrait = 3;

    /// <summary>The orientation value for landscape.</summary>
    internal const int Landscape = 4;

    /// <summary>The orientation value for reverse landscape.</summary>
    internal const int ReverseLandscape = 5;

    /// <summary>The orientation value for reverse portrait.</summary>
    internal const int ReversePortrait = 6;

    /// <summary>The print quality value for draft.</summary>
    internal const int Draft = 3;

    /// <summary>The print quality value for normal.</summary>
    internal const int Normal = 4;

    /// <summary>The print quality value for high.</summary>
    internal const int High = 5;

    /// <summary>The duplex modes, by their IPP keywords.</summary>
    private static readonly (string Keyword, Duplexing Value)[] Sides =
    [
        ("one-sided", Duplexing.OneSided),
        ("two-sided-long-edge", Duplexing.TwoSidedLongEdge),
        ("two-sided-short-edge", Duplexing.TwoSidedShortEdge),
    ];

    /// <summary>The color modes, by their IPP keywords. IPP calls gray printing monochrome and black-and-white printing bi-level.</summary>
    private static readonly (string Keyword, OutputColor Value)[] Colors =
    [
        ("color", OutputColor.Color),
        ("monochrome", OutputColor.Grayscale),
        ("bi-level", OutputColor.Monochrome),
    ];

    /// <summary>The collation modes, by their IPP keywords.</summary>
    private static readonly (string Keyword, Collation Value)[] Collations =
    [
        ("separate-documents-collated-copies", Collation.Collated),
        ("separate-documents-uncollated-copies", Collation.Uncollated),
    ];

    /// <summary>The orientations, by their IPP values.</summary>
    private static readonly (int Number, PageOrientation Value)[] Orientations =
    [
        (Portrait, PageOrientation.Portrait),
        (Landscape, PageOrientation.Landscape),
        (ReverseLandscape, PageOrientation.ReverseLandscape),
        (ReversePortrait, PageOrientation.ReversePortrait),
    ];

    /// <summary>The print qualities, by their IPP values.</summary>
    private static readonly (int Number, OutputQuality Value)[] Qualities =
    [
        (Draft, OutputQuality.Draft),
        (Normal, OutputQuality.Normal),
        (High, OutputQuality.High),
    ];

    /// <summary>Translates a duplex keyword.</summary>
    /// <param name="keyword">The IPP keyword.</param>
    /// <returns>The duplex mode; null for a keyword the print system does not know.</returns>
    internal static Duplexing? ToDuplexing(object? keyword) => Find(Sides, keyword);

    /// <summary>Translates a color mode keyword.</summary>
    /// <param name="keyword">The IPP keyword.</param>
    /// <returns>The color mode; null for a keyword the print system does not know.</returns>
    internal static OutputColor? ToOutputColor(object? keyword) => Find(Colors, keyword);

    /// <summary>Translates a collation keyword.</summary>
    /// <param name="keyword">The IPP keyword.</param>
    /// <returns>The collation mode; null for a keyword the print system does not know.</returns>
    internal static Collation? ToCollation(object? keyword) => Find(Collations, keyword);

    /// <summary>Translates an orientation value.</summary>
    /// <param name="number">The IPP value.</param>
    /// <returns>The orientation; null for a value the print system does not know.</returns>
    internal static PageOrientation? ToOrientation(object? number) => Find(Orientations, number);

    /// <summary>Translates a print quality value.</summary>
    /// <param name="number">The IPP value.</param>
    /// <returns>The quality; null for a value the print system does not know.</returns>
    internal static OutputQuality? ToQuality(object? number) => Find(Qualities, number);

    /// <summary>Gets the IPP keyword of a duplex mode.</summary>
    /// <param name="value">The duplex mode.</param>
    /// <returns>The keyword; null when IPP has none.</returns>
    internal static string? FromDuplexing(Duplexing? value) => Key(Sides, value);

    /// <summary>Gets the IPP keyword of a color mode.</summary>
    /// <param name="value">The color mode.</param>
    /// <returns>The keyword; null when IPP has none.</returns>
    internal static string? FromOutputColor(OutputColor? value) => Key(Colors, value);

    /// <summary>Gets the IPP keyword of a collation mode.</summary>
    /// <param name="value">The collation mode.</param>
    /// <returns>The keyword; null when IPP has none.</returns>
    internal static string? FromCollation(Collation? value) => Key(Collations, value);

    /// <summary>Gets the IPP value of an orientation.</summary>
    /// <param name="value">The orientation.</param>
    /// <returns>The value; null when IPP has none.</returns>
    internal static int? FromOrientation(PageOrientation? value) => Key(Orientations, value) is var number and not 0 ? number : null;

    /// <summary>Gets the IPP value of a print quality.</summary>
    /// <param name="value">The quality.</param>
    /// <returns>The value; null when IPP has none.</returns>
    internal static int? FromQuality(OutputQuality? value) => Key(Qualities, value) is var number and not 0 ? number : null;

    /// <summary>Finds the setting an IPP keyword or value stands for.</summary>
    /// <typeparam name="TKey">The type of the IPP keyword or value.</typeparam>
    /// <typeparam name="TValue">The type of the setting.</typeparam>
    /// <param name="table">The translation table.</param>
    /// <param name="key">The IPP keyword or value.</param>
    /// <returns>The setting; null when the table does not hold the key.</returns>
    private static TValue? Find<TKey, TValue>((TKey Key, TValue Value)[] table, object? key)
        where TKey : IEquatable<TKey>
        where TValue : struct
    {
        foreach (var entry in table)
        {
            if (key is TKey typed && entry.Key.Equals(typed))
            {
                return entry.Value;
            }
        }

        return null;
    }

    /// <summary>Finds the IPP keyword or value of a setting.</summary>
    /// <typeparam name="TKey">The type of the IPP keyword or value.</typeparam>
    /// <typeparam name="TValue">The type of the setting.</typeparam>
    /// <param name="table">The translation table.</param>
    /// <param name="value">The setting.</param>
    /// <returns>The keyword or value; the default of its type when the table does not hold the setting.</returns>
    private static TKey? Key<TKey, TValue>((TKey Key, TValue Value)[] table, TValue? value)
        where TValue : struct, Enum
    {
        foreach (var entry in table)
        {
            if (value is { } known && EqualityComparer<TValue>.Default.Equals(entry.Value, known))
            {
                return entry.Key;
            }
        }

        return default;
    }
}
