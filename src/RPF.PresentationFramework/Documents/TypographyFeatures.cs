// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/TextFormatting/LineServicesRun.cs.
using System.Text;

namespace System.Windows.Documents;

/// <summary>Compiles the typography properties of an element into the OpenType features WPF passes to the shaper.</summary>
/// <remarks>
/// As in WPF's <c>CreateDWriteFontFeatures</c>, a feature is only added to enable it: a property set to false or its default adds nothing, so it does
/// not disable a feature the shaper applies by default (such as standard ligatures or kerning).
/// </remarks>
internal static class TypographyFeatures
{
    /// <summary>The features of the default typography values, which are the defaults of the shaper and need no feature list.</summary>
    private const string DefaultFeatures = "calt,clig,kern,liga";

    /// <summary>The Boolean properties and their feature tags, in WPF's order.</summary>
    private static readonly (DependencyProperty Property, string Tag)[] Switches =
    [
        (Typography.CapitalSpacingProperty, "cpsp"), (Typography.CaseSensitiveFormsProperty, "case"), (Typography.ContextualAlternatesProperty, "calt"),
        (Typography.ContextualLigaturesProperty, "clig"), (Typography.DiscretionaryLigaturesProperty, "dlig"), (Typography.HistoricalFormsProperty, "hist"),
        (Typography.HistoricalLigaturesProperty, "hlig"), (Typography.KerningProperty, "kern"), (Typography.MathematicalGreekProperty, "mgrk"),
        (Typography.SlashedZeroProperty, "zero"), (Typography.StandardLigaturesProperty, "liga"), (Typography.StylisticSet1Property, "ss01"),
        (Typography.StylisticSet10Property, "ss10"), (Typography.StylisticSet11Property, "ss11"), (Typography.StylisticSet12Property, "ss12"),
        (Typography.StylisticSet13Property, "ss13"), (Typography.StylisticSet14Property, "ss14"), (Typography.StylisticSet15Property, "ss15"),
        (Typography.StylisticSet16Property, "ss16"), (Typography.StylisticSet17Property, "ss17"), (Typography.StylisticSet18Property, "ss18"),
        (Typography.StylisticSet19Property, "ss19"), (Typography.StylisticSet2Property, "ss02"), (Typography.StylisticSet20Property, "ss20"),
        (Typography.StylisticSet3Property, "ss03"), (Typography.StylisticSet4Property, "ss04"), (Typography.StylisticSet5Property, "ss05"),
        (Typography.StylisticSet6Property, "ss06"), (Typography.StylisticSet7Property, "ss07"), (Typography.StylisticSet8Property, "ss08"),
        (Typography.StylisticSet9Property, "ss09"), (Typography.EastAsianExpertFormsProperty, "expt"),
    ];

    /// <summary>The integer properties that select an alternate, and their feature tags.</summary>
    private static readonly (DependencyProperty Property, string Tag)[] Alternates =
    [
        (Typography.AnnotationAlternatesProperty, "nalt"), (Typography.ContextualSwashesProperty, "cswh"),
        (Typography.StylisticAlternatesProperty, "salt"), (Typography.StandardSwashesProperty, "swsh"),
    ];

    /// <summary>Compiles the effective typography of an element.</summary>
    /// <param name="element">The element or text element.</param>
    /// <param name="includeVariants">Whether the font variants of the element, which select subscript and superscript glyphs, are compiled.</param>
    /// <returns>The comma-separated features, or null when they are those of the default typography.</returns>
    internal static string? Compile(DependencyObject element, bool includeVariants = true)
    {
        var builder = new StringBuilder();
        foreach (var (property, tag) in Switches)
        {
            if ((bool)element.GetValue(property)!)
            {
                Append(builder, tag);
            }
        }

        foreach (var (property, tag) in Alternates)
        {
            var value = (int)element.GetValue(property)!;
            if (value > 0)
            {
                Append(builder, $"{tag}={value.ToString(Globalization.CultureInfo.InvariantCulture)}");
            }
        }

        Append(builder, GetCapitals((FontCapitals)element.GetValue(Typography.CapitalsProperty)!));
        Append(builder, GetEastAsianLanguage((FontEastAsianLanguage)element.GetValue(Typography.EastAsianLanguageProperty)!));
        Append(builder, GetFraction((FontFraction)element.GetValue(Typography.FractionProperty)!));
        Append(builder, GetNumerals((FontNumeralAlignment)element.GetValue(Typography.NumeralAlignmentProperty)!, (FontNumeralStyle)element.GetValue(Typography.NumeralStyleProperty)!));
        Append(builder, includeVariants ? GetVariants((FontVariants)element.GetValue(Typography.VariantsProperty)!) : null);
        Append(builder, GetEastAsianWidths((FontEastAsianWidths)element.GetValue(Typography.EastAsianWidthsProperty)!));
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
