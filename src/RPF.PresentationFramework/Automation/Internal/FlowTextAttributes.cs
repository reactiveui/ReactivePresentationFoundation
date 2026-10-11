// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;

namespace MS.Internal.Automation;

/// <summary>The values that the text properties of an element give the text attributes of the UI Automation text pattern.</summary>
internal static class FlowTextAttributes
{
    /// <summary>The number of points in an inch.</summary>
    private const double PointsPerInch = 72.0;

    /// <summary>The number of device independent pixels in an inch.</summary>
    private const double PixelsPerInch = 96.0;

    /// <summary>The family name that is reported when a font family has no name.</summary>
    private const string DefaultFamilyName = "Global User Interface";

    /// <summary>The number of bits that the red value of a colour is moved to the left.</summary>
    private const int RedShift = 16;

    /// <summary>The number of bits that the green value of a colour is moved to the left.</summary>
    private const int GreenShift = 8;

    /// <summary>The attributes with the function that gets the value of each from the properties of an element.</summary>
    private static readonly Dictionary<AutomationTextAttribute, Func<DependencyObject, object>> Getters = new()
    {
        [TextPatternIdentifiers.AnimationStyleAttribute] = static source => GetAnimationStyle(source.GetValue(TextElement.TextEffectsProperty)),
        [TextPatternIdentifiers.BackgroundColorAttribute] = static source => ColorFromBrush(source.GetValue(TextElement.BackgroundProperty)),
        [TextPatternIdentifiers.BulletStyleAttribute] = static source => GetBulletStyle(source),
        [TextPatternIdentifiers.CapStyleAttribute] = static source => GetCapStyle(source.GetValue(Typography.CapitalsProperty)),
        [TextPatternIdentifiers.CultureAttribute] = static source => GetCulture(source.GetValue(FrameworkElement.LanguageProperty)),
        [TextPatternIdentifiers.FontNameAttribute] = static source => GetFontName(source.GetValue(TextElement.FontFamilyProperty) as FontFamily, source),
        [TextPatternIdentifiers.FontSizeAttribute] = static source => ToPoints(source.GetValue(TextElement.FontSizeProperty) is double size ? size : 0),
        [TextPatternIdentifiers.FontWeightAttribute] = static source => GetFontWeight(source.GetValue(TextElement.FontWeightProperty)),
        [TextPatternIdentifiers.ForegroundColorAttribute] = static source => ColorFromBrush(source.GetValue(TextElement.ForegroundProperty)),
        [TextPatternIdentifiers.HorizontalTextAlignmentAttribute] = static source => GetAlignment(source.GetValue(Block.TextAlignmentProperty)),
        [TextPatternIdentifiers.IndentationFirstLineAttribute] = static source => ToPoints(source.GetValue(Paragraph.TextIndentProperty) is double indent ? indent : 0),
        [TextPatternIdentifiers.IndentationLeadingAttribute] = static source => GetThickness(source.GetValue(Block.PaddingProperty), true),
        [TextPatternIdentifiers.IndentationTrailingAttribute] = static source => GetThickness(source.GetValue(Block.PaddingProperty), false),
        [TextPatternIdentifiers.IsHiddenAttribute] = static _ => false,
        [TextPatternIdentifiers.IsItalicAttribute] = static source => source.GetValue(TextElement.FontStyleProperty) is FontStyle style && (style == FontStyles.Italic || style == FontStyles.Oblique),
        [TextPatternIdentifiers.IsSubscriptAttribute] = static source => source.GetValue(Typography.VariantsProperty) is FontVariants.Subscript,
        [TextPatternIdentifiers.IsSuperscriptAttribute] = static source => source.GetValue(Typography.VariantsProperty) is FontVariants.Superscript,
        [TextPatternIdentifiers.MarginBottomAttribute] = static source => GetMargin(source, MarginSide.Bottom),
        [TextPatternIdentifiers.MarginLeadingAttribute] = static source => GetMargin(source, MarginSide.Leading),
        [TextPatternIdentifiers.MarginTopAttribute] = static source => GetMargin(source, MarginSide.Top),
        [TextPatternIdentifiers.MarginTrailingAttribute] = static source => GetMargin(source, MarginSide.Trailing),
        [TextPatternIdentifiers.OutlineStylesAttribute] = static _ => OutlineStyles.None,
        [TextPatternIdentifiers.OverlineColorAttribute] = static source => GetDecorationColor(source, TextDecorationLocation.OverLine),
        [TextPatternIdentifiers.OverlineStyleAttribute] = static source => GetDecorationStyle(source, TextDecorationLocation.OverLine),
        [TextPatternIdentifiers.StrikethroughColorAttribute] = static source => GetDecorationColor(source, TextDecorationLocation.Strikethrough),
        [TextPatternIdentifiers.StrikethroughStyleAttribute] = static source => GetDecorationStyle(source, TextDecorationLocation.Strikethrough),
        [TextPatternIdentifiers.TextFlowDirectionsAttribute] = static source => GetFlowDirections(source.GetValue(FrameworkElement.FlowDirectionProperty)),
        [TextPatternIdentifiers.UnderlineColorAttribute] = static source => GetDecorationColor(source, TextDecorationLocation.Underline),
        [TextPatternIdentifiers.UnderlineStyleAttribute] = static source => GetDecorationStyle(source, TextDecorationLocation.Underline),
    };

    /// <summary>The sides of a margin.</summary>
    private enum MarginSide
    {
        /// <summary>The top.</summary>
        Top,

        /// <summary>The bottom.</summary>
        Bottom,

        /// <summary>The leading edge.</summary>
        Leading,

        /// <summary>The trailing edge.</summary>
        Trailing,
    }

    /// <summary>Gets whether the text pattern answers an attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>True when the attribute has a value.</returns>
    internal static bool IsSupported(AutomationTextAttribute attribute) => ReferenceEquals(attribute, TextPatternIdentifiers.IsReadOnlyAttribute) || Getters.ContainsKey(attribute);

    /// <summary>Gets the value of an attribute for an element.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="source">The element whose properties format the text.</param>
    /// <param name="isReadOnly">Whether the text cannot be changed.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>True when the text pattern answers the attribute.</returns>
    internal static bool TryGetValue(AutomationTextAttribute attribute, DependencyObject source, bool isReadOnly, out object value)
    {
        if (ReferenceEquals(attribute, TextPatternIdentifiers.IsReadOnlyAttribute))
        {
            value = isReadOnly;
            return true;
        }

        if (Getters.TryGetValue(attribute, out var getter))
        {
            value = getter(source);
            return true;
        }

        value = AutomationElementIdentifiers.NotSupported;
        return false;
    }

    /// <summary>Converts a brush to the colour value of UI Automation.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The red, green and blue values of a solid colour brush in one number; black for any other brush.</returns>
    private static int ColorFromBrush(object? brush)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : Colors.Black;
        return (color.R << RedShift) + (color.G << GreenShift) + color.B;
    }

    /// <summary>Converts device independent pixels to points.</summary>
    /// <param name="length">The length in pixels.</param>
    /// <returns>The length in points; zero for a length that is not a number.</returns>
    private static double ToPoints(double length) => double.IsNaN(length) ? 0 : length * PointsPerInch / PixelsPerInch;

    /// <summary>Gets the bullet style of a marker style.</summary>
    /// <param name="marker">The marker style of the list.</param>
    /// <returns>The bullet style.</returns>
    private static BulletStyle GetMarkerBullet(object? marker) => marker switch
    {
        TextMarkerStyle.None => BulletStyle.None,
        TextMarkerStyle.Disc => BulletStyle.FilledRoundBullet,
        TextMarkerStyle.Circle => BulletStyle.HollowRoundBullet,
        TextMarkerStyle.Square => BulletStyle.HollowSquareBullet,
        TextMarkerStyle.Box => BulletStyle.FilledSquareBullet,
        TextMarkerStyle => BulletStyle.Other,
        _ => BulletStyle.None,
    };

    /// <summary>Gets the capital style of a font capitals setting.</summary>
    /// <param name="capitals">The setting.</param>
    /// <returns>The style.</returns>
    private static CapStyle GetCapStyle(object? capitals) => capitals switch
    {
        FontCapitals.Normal => CapStyle.None,
        FontCapitals.AllSmallCaps => CapStyle.AllCap,
        FontCapitals.SmallCaps => CapStyle.SmallCap,
        FontCapitals.AllPetiteCaps => CapStyle.AllPetiteCaps,
        FontCapitals.PetiteCaps => CapStyle.PetiteCaps,
        FontCapitals.Unicase => CapStyle.Unicase,
        FontCapitals.Titling => CapStyle.Titling,
        _ => CapStyle.Other,
    };

    /// <summary>Gets the language identifier of a language.</summary>
    /// <param name="language">The language.</param>
    /// <returns>The identifier of the culture of the language; the identifier of the invariant culture when there is none.</returns>
    private static int GetCulture(object? language) => language is XmlLanguage xml ? xml.GetEquivalentCulture().LCID : CultureInfo.InvariantCulture.LCID;

    /// <summary>Gets the name of a font family.</summary>
    /// <param name="family">The family.</param>
    /// <param name="source">The element whose language chooses among the family maps.</param>
    /// <returns>The name that the family was made from, else the target of the first family map that fits the language, else a default name.</returns>
    private static string GetFontName(FontFamily? family, DependencyObject source)
    {
        if (family?.Source is { } name)
        {
            return name;
        }

        var language = source.GetValue(FrameworkElement.LanguageProperty) as XmlLanguage;
        if (family?.FamilyMaps is { } maps)
        {
            foreach (var map in maps)
            {
                if (map.Language is null || (language is not null && Includes(map.Language, language)))
                {
                    return map.Target;
                }
            }
        }

        return DefaultFamilyName;
    }

    /// <summary>Gets the horizontal alignment of a text alignment.</summary>
    /// <param name="alignment">The alignment.</param>
    /// <returns>The alignment of UI Automation; left for any other value.</returns>
    private static HorizontalTextAlignment GetAlignment(object? alignment) => alignment switch
    {
        TextAlignment.Right => HorizontalTextAlignment.Right,
        TextAlignment.Center => HorizontalTextAlignment.Centered,
        TextAlignment.Justify => HorizontalTextAlignment.Justified,
        _ => HorizontalTextAlignment.Left,
    };

    /// <summary>Gets the padding of a block on one side, in points.</summary>
    /// <param name="padding">The padding.</param>
    /// <param name="leading">True for the left side, false for the right side.</param>
    /// <returns>The length in points; zero for a padding that has no valid lengths.</returns>
    private static double GetThickness(object? padding, bool leading) =>
        padding is Thickness thickness && IsValid(thickness) ? ToPoints(leading ? thickness.Left : thickness.Right) : 0;

    /// <summary>Gets a margin of an element in points.</summary>
    /// <param name="source">The element.</param>
    /// <param name="side">The side.</param>
    /// <returns>The length in points; zero for a margin that has no valid lengths.</returns>
    private static double GetMargin(DependencyObject source, MarginSide side) => source.GetValue(FrameworkElement.MarginProperty) is Thickness margin && IsValid(margin)
        ? ToPoints(side switch
        {
            MarginSide.Top => margin.Top,
            MarginSide.Bottom => margin.Bottom,
            MarginSide.Leading => margin.Left,
            _ => margin.Right,
        })
        : 0;

    /// <summary>Gets the animation style of the text effects of an element.</summary>
    /// <param name="effects">The text effects.</param>
    /// <returns>Other when there are effects, else none.</returns>
    private static AnimationStyle GetAnimationStyle(object? effects) => effects is TextEffectCollection { Count: > 0 } ? AnimationStyle.Other : AnimationStyle.None;

    /// <summary>Gets the OpenType weight of a font weight.</summary>
    /// <param name="weight">The weight.</param>
    /// <returns>The weight from 1 to 999.</returns>
    private static int GetFontWeight(object? weight) => weight is FontWeight value ? value.ToOpenTypeWeight() : FontWeights.Normal.ToOpenTypeWeight();

    /// <summary>Gets the flow direction of UI Automation.</summary>
    /// <param name="direction">The flow direction of the element.</param>
    /// <returns>Right to left for a right-to-left element, else the default.</returns>
    private static FlowDirections GetFlowDirections(object? direction) => direction is FlowDirection.RightToLeft ? FlowDirections.RightToLeft : FlowDirections.Default;

    /// <summary>Gets whether a range of languages includes a language: the language itself, and the languages that it is the prefix of.</summary>
    /// <param name="range">The range of languages of a family map.</param>
    /// <param name="language">The language of the text.</param>
    /// <returns>True when the range includes the language.</returns>
    private static bool Includes(XmlLanguage range, XmlLanguage language)
    {
        var prefix = range.IetfLanguageTag;
        var tag = language.IetfLanguageTag;
        return prefix.Length == 0 || (tag.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && (tag.Length == prefix.Length || tag[prefix.Length] == '-'));
    }

    /// <summary>Gets whether every length of a thickness is a finite number that is not negative.</summary>
    /// <param name="thickness">The thickness.</param>
    /// <returns>True when the thickness is valid.</returns>
    private static bool IsValid(Thickness thickness) =>
        double.IsFinite(thickness.Left) && double.IsFinite(thickness.Top) && double.IsFinite(thickness.Right) && double.IsFinite(thickness.Bottom)
        && thickness.Left >= 0 && thickness.Top >= 0 && thickness.Right >= 0 && thickness.Bottom >= 0;

    /// <summary>Gets the colour of the first text decoration at a location.</summary>
    /// <param name="source">The element.</param>
    /// <param name="location">The location.</param>
    /// <returns>The colour value; zero when there is none.</returns>
    private static int GetDecorationColor(DependencyObject source, TextDecorationLocation location)
    {
        for (var element = source; element is not null; element = (element as TextElement)?.DecorationParent)
        {
            if (element.GetValue(Inline.TextDecorationsProperty) is not TextDecorationCollection decorations)
            {
                continue;
            }

            foreach (var decoration in decorations)
            {
                if (decoration.Location == location && decoration.Pen is { } pen)
                {
                    return ColorFromBrush(pen.Brush);
                }
            }
        }

        return 0;
    }

    /// <summary>Gets the bullet style of the list that holds an element.</summary>
    /// <param name="source">The element.</param>
    /// <returns>The style of the marker of the nearest list; none for text outside a list.</returns>
    private static BulletStyle GetBulletStyle(DependencyObject source)
    {
        for (var element = source as TextElement; element is not null; element = element.Parent as TextElement)
        {
            if (element is ListItem { Parent: List list })
            {
                return GetMarkerBullet(list.GetValue(List.MarkerStyleProperty));
            }
        }

        return BulletStyle.None;
    }

    /// <summary>Gets the line style of the text decorations at a location.</summary>
    /// <param name="source">The element.</param>
    /// <param name="location">The location.</param>
    /// <returns>None, a single or a dashed line, or other for more than one decoration.</returns>
    private static TextDecorationLineStyle GetDecorationStyle(DependencyObject source, TextDecorationLocation location)
    {
        var style = TextDecorationLineStyle.None;
        for (var element = source; element is not null; element = (element as TextElement)?.DecorationParent)
        {
            if (element.GetValue(Inline.TextDecorationsProperty) is not TextDecorationCollection decorations)
            {
                continue;
            }

            foreach (var decoration in decorations)
            {
                if (decoration.Location != location)
                {
                    continue;
                }

                if (style != TextDecorationLineStyle.None)
                {
                    return TextDecorationLineStyle.Other;
                }

                style = decoration.Pen?.DashStyle?.Dashes.Count > 1 ? TextDecorationLineStyle.Dash : TextDecorationLineStyle.Single;
            }
        }

        return style;
    }
}
