// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/LineServicesRun.cs.

using System.Globalization;
using System.Text;

namespace System.Windows.Media.TextFormatting;

/// <summary>Compiles the typography properties of a run into the OpenType feature list a shaper accepts, as WPF compiles them for DirectWrite.</summary>
/// <remarks>
/// As in WPF, a feature is only added to turn it on: a property that is off adds nothing, so it does not switch off a feature the shaper applies by default.
/// </remarks>
internal static class RunFeatures
{
    /// <summary>The features of the default typography, which are the defaults of the shaper and need no feature list.</summary>
    private const string DefaultFeatures = "calt,clig,kern,liga";

    /// <summary>The switches and their feature tags, in the order WPF adds them.</summary>
    private static readonly (string Tag, Func<TextRunTypographyProperties, bool> IsOn)[] Switches =
    [
        ("cpsp", static p => p.CapitalSpacing), ("case", static p => p.CaseSensitiveForms), ("calt", static p => p.ContextualAlternates),
        ("clig", static p => p.ContextualLigatures), ("dlig", static p => p.DiscretionaryLigatures), ("hist", static p => p.HistoricalForms),
        ("hlig", static p => p.HistoricalLigatures), ("kern", static p => p.Kerning), ("mgrk", static p => p.MathematicalGreek),
        ("zero", static p => p.SlashedZero), ("liga", static p => p.StandardLigatures), ("ss01", static p => p.StylisticSet1),
        ("ss10", static p => p.StylisticSet10), ("ss11", static p => p.StylisticSet11), ("ss12", static p => p.StylisticSet12),
        ("ss13", static p => p.StylisticSet13), ("ss14", static p => p.StylisticSet14), ("ss15", static p => p.StylisticSet15),
        ("ss16", static p => p.StylisticSet16), ("ss17", static p => p.StylisticSet17), ("ss18", static p => p.StylisticSet18),
        ("ss19", static p => p.StylisticSet19), ("ss02", static p => p.StylisticSet2), ("ss20", static p => p.StylisticSet20),
        ("ss03", static p => p.StylisticSet3), ("ss04", static p => p.StylisticSet4), ("ss05", static p => p.StylisticSet5),
        ("ss06", static p => p.StylisticSet6), ("ss07", static p => p.StylisticSet7), ("ss08", static p => p.StylisticSet8),
        ("ss09", static p => p.StylisticSet9), ("expt", static p => p.EastAsianExpertForms),
    ];

    /// <summary>The alternates and their feature tags.</summary>
    private static readonly (string Tag, Func<TextRunTypographyProperties, int> Value)[] Alternates =
    [
        ("nalt", static p => p.AnnotationAlternates), ("cswh", static p => p.ContextualSwashes),
        ("salt", static p => p.StylisticAlternates), ("swsh", static p => p.StandardSwashes),
    ];

    /// <summary>Compiles the typography of a run.</summary>
    /// <param name="properties">The typography properties, or null.</param>
    /// <returns>The comma-separated features, or null when the typography is the default one.</returns>
    internal static string? Compile(TextRunTypographyProperties? properties)
    {
        if (properties is null)
        {
            return null;
        }

        StringBuilder builder = new();
        foreach (var (tag, isOn) in Switches)
        {
            if (isOn(properties))
            {
                Append(builder, tag);
            }
        }

        foreach (var (tag, value) in Alternates)
        {
            if (value(properties) is var number and > 0)
            {
                Append(builder, $"{tag}={number.ToString(CultureInfo.InvariantCulture)}");
            }
        }

        Append(builder, GetCapitals(properties.Capitals));
        Append(builder, GetEastAsianLanguage(properties.EastAsianLanguage));
        Append(builder, GetFraction(properties.Fraction));
        Append(builder, GetNumerals(properties.NumeralAlignment, properties.NumeralStyle));
        Append(builder, GetVariants(properties.Variants));
        Append(builder, GetEastAsianWidths(properties.EastAsianWidths));
        var features = builder.ToString();
        return string.Equals(features, DefaultFeatures, StringComparison.Ordinal) ? null : features;
    }

    /// <summary>Appends features to the list.</summary>
    /// <param name="builder">The list.</param>
    /// <param name="features">The features, or null.</param>
    private static void Append(StringBuilder builder, string? features)
    {
        if (string.IsNullOrEmpty(features))
        {
            return;
        }

        _ = builder.Length == 0 ? builder.Append(features) : builder.Append(',').Append(features);
    }

    /// <summary>Gets the features of a capitals value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetCapitals(FontCapitals value) => value switch
    {
        FontCapitals.AllPetiteCaps => "pcap,c2pc",
        FontCapitals.AllSmallCaps => "smcp,c2sc",
        FontCapitals.PetiteCaps => "pcap",
        FontCapitals.SmallCaps => "smcp",
        FontCapitals.Titling => "titl",
        FontCapitals.Unicase => "unic",
        _ => null,
    };

    /// <summary>Gets the features of an East Asian language value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetEastAsianLanguage(FontEastAsianLanguage value) => value switch
    {
        FontEastAsianLanguage.Simplified => "smpl",
        FontEastAsianLanguage.Traditional => "trad",
        FontEastAsianLanguage.TraditionalNames => "tnam",
        FontEastAsianLanguage.NlcKanji => "nlck",
        FontEastAsianLanguage.HojoKanji => "hojo",
        FontEastAsianLanguage.Jis78 => "jp78",
        FontEastAsianLanguage.Jis83 => "jp83",
        FontEastAsianLanguage.Jis90 => "jp90",
        FontEastAsianLanguage.Jis04 => "jp04",
        _ => null,
    };

    /// <summary>Gets the features of a fraction value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetFraction(FontFraction value) => value switch
    {
        FontFraction.Stacked => "afrc",
        FontFraction.Slashed => "frac",
        _ => null,
    };

    /// <summary>Gets the features of the numeral alignment and style.</summary>
    /// <param name="alignment">The numeral alignment.</param>
    /// <param name="style">The numeral style.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetNumerals(FontNumeralAlignment alignment, FontNumeralStyle style)
    {
        var first = alignment switch
        {
            FontNumeralAlignment.Proportional => "pnum",
            FontNumeralAlignment.Tabular => "tnum",
            _ => null,
        };
        var second = style switch
        {
            FontNumeralStyle.Lining => "lnum",
            FontNumeralStyle.OldStyle => "onum",
            _ => null,
        };
        return first is null || second is null ? first ?? second : $"{first},{second}";
    }

    /// <summary>Gets the features of a variants value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetVariants(FontVariants value) => value switch
    {
        FontVariants.Inferior => "sinf",
        FontVariants.Ordinal => "ordn",
        FontVariants.Ruby => "ruby",
        FontVariants.Subscript => "subs",
        FontVariants.Superscript => "sups",
        _ => null,
    };

    /// <summary>Gets the features of an East Asian widths value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The features, or null.</returns>
    private static string? GetEastAsianWidths(FontEastAsianWidths value) => value switch
    {
        FontEastAsianWidths.Proportional => "pwid,palt",
        FontEastAsianWidths.Full => "fwid",
        FontEastAsianWidths.Half => "hwid,halt",
        FontEastAsianWidths.Third => "twid",
        FontEastAsianWidths.Quarter => "qwid",
        _ => null,
    };
}
