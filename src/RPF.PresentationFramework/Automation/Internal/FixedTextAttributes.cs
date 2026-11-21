// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/TextRangeAdaptor.cs.
using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Text;
using System.Windows.Documents;
using System.Windows.Media;

namespace MS.Internal.Automation;

/// <summary>
/// The text attributes that a text run of a fixed page answers for UI Automation: the values that <c>FixedSOMTextRun.SetRTFProperties</c> gives its flow element,
/// and the defaults of a flow element for every other attribute.
/// </summary>
internal static class FixedTextAttributes
{
    /// <summary>The number of points in an inch.</summary>
    private const double PointsPerInch = 72.0;

    /// <summary>The number of device independent pixels in an inch.</summary>
    private const double PixelsPerInch = 96.0;

    /// <summary>The family name that is reported when a run has none.</summary>
    private const string DefaultFamilyName = "Global User Interface";

    /// <summary>The number of bits that the red value of a colour is moved to the left.</summary>
    private const int RedShift = 16;

    /// <summary>The number of bits that the green value of a colour is moved to the left.</summary>
    private const int GreenShift = 8;

    /// <summary>The value of a colour or a length that is not set.</summary>
    private const int NoColor = 0;

    /// <summary>The attributes with the function that gets the value of each for a text run.</summary>
    private static readonly Dictionary<AutomationTextAttribute, Func<Glyphs, FixedPage, object>> Getters = new()
    {
        [TextPatternIdentifiers.AnimationStyleAttribute] = static (_, _) => AnimationStyle.None,
        [TextPatternIdentifiers.BackgroundColorAttribute] = static (_, _) => NoColor,
        [TextPatternIdentifiers.BulletStyleAttribute] = static (_, _) => BulletStyle.None,
        [TextPatternIdentifiers.CapStyleAttribute] = static (_, _) => CapStyle.None,
        [TextPatternIdentifiers.CultureAttribute] = static (glyphs, _) => GetCulture(glyphs),
        [TextPatternIdentifiers.FontNameAttribute] = static (glyphs, _) => GetFontName(glyphs),
        [TextPatternIdentifiers.FontSizeAttribute] = static (glyphs, page) => ToPoints(glyphs.FontRenderingEmSize * FixedSomTextRun.GetScale(glyphs, page)),
        [TextPatternIdentifiers.FontWeightAttribute] = static (glyphs, _) => glyphs.ToGlyphRun()?.GlyphTypeface.Weight.ToOpenTypeWeight() ?? FontWeights.Normal.ToOpenTypeWeight(),
        [TextPatternIdentifiers.ForegroundColorAttribute] = static (glyphs, _) => ColorFromBrush(glyphs.Fill),
        [TextPatternIdentifiers.HorizontalTextAlignmentAttribute] = static (_, _) => HorizontalTextAlignment.Left,
        [TextPatternIdentifiers.IndentationFirstLineAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.IndentationLeadingAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.IndentationTrailingAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.IsHiddenAttribute] = static (_, _) => false,
        [TextPatternIdentifiers.IsItalicAttribute] = static (glyphs, _) => IsItalic(glyphs),
        [TextPatternIdentifiers.IsReadOnlyAttribute] = static (_, _) => true,
        [TextPatternIdentifiers.IsSubscriptAttribute] = static (_, _) => false,
        [TextPatternIdentifiers.IsSuperscriptAttribute] = static (_, _) => false,
        [TextPatternIdentifiers.MarginBottomAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.MarginLeadingAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.MarginTopAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.MarginTrailingAttribute] = static (_, _) => 0.0,
        [TextPatternIdentifiers.OutlineStylesAttribute] = static (_, _) => OutlineStyles.None,
        [TextPatternIdentifiers.OverlineColorAttribute] = static (_, _) => NoColor,
        [TextPatternIdentifiers.OverlineStyleAttribute] = static (_, _) => TextDecorationLineStyle.None,
        [TextPatternIdentifiers.StrikethroughColorAttribute] = static (_, _) => NoColor,
        [TextPatternIdentifiers.StrikethroughStyleAttribute] = static (_, _) => TextDecorationLineStyle.None,
        [TextPatternIdentifiers.TextFlowDirectionsAttribute] = static (glyphs, _) => (glyphs.BidiLevel & 1) == 0 ? FlowDirections.Default : FlowDirections.RightToLeft,
        [TextPatternIdentifiers.UnderlineColorAttribute] = static (_, _) => NoColor,
        [TextPatternIdentifiers.UnderlineStyleAttribute] = static (_, _) => TextDecorationLineStyle.None,
    };

    /// <summary>Gets the value of an attribute for a text run.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="run">The text run.</param>
    /// <param name="page">The page that holds the run.</param>
    /// <param name="value">Receives the value.</param>
    /// <returns>True when fixed text answers the attribute.</returns>
    internal static bool TryGetValue(AutomationTextAttribute attribute, FixedTextRun run, FixedPage page, out object value)
    {
        if (run.Glyphs is not { } glyphs || !Getters.TryGetValue(attribute, out var getter))
        {
            value = AutomationElementIdentifiers.NotSupported;
            return false;
        }

        value = getter(glyphs, page);
        return true;
    }

    /// <summary>Gets the language identifier of the culture of a glyph element.</summary>
    /// <param name="glyphs">The element.</param>
    /// <returns>The identifier.</returns>
    private static int GetCulture(Glyphs glyphs) => glyphs.Language.GetEquivalentCulture().LCID;

    /// <summary>Gets the name of the font family of a glyph element: the name of its font in the culture of the element, else in English.</summary>
    /// <param name="glyphs">The element.</param>
    /// <returns>The name.</returns>
    private static string GetFontName(Glyphs glyphs)
    {
        if (glyphs.ToGlyphRun()?.GlyphTypeface.FamilyNames is not { } names)
        {
            return DefaultFamilyName;
        }

        return names.TryGetValue(glyphs.Language.GetEquivalentCulture(), out var name) || names.TryGetValue(CultureInfo.GetCultureInfo("en-US"), out name) ? name : DefaultFamilyName;
    }

    /// <summary>Gets whether the font of a glyph element is italic or oblique.</summary>
    /// <param name="glyphs">The element.</param>
    /// <returns>True for an italic or oblique face.</returns>
    private static bool IsItalic(Glyphs glyphs) =>
        glyphs.ToGlyphRun()?.GlyphTypeface.Style is { } style && (style == FontStyles.Italic || style == FontStyles.Oblique);

    /// <summary>Converts device independent pixels to points.</summary>
    /// <param name="length">The length in pixels.</param>
    /// <returns>The length in points; zero for a length that is not a number.</returns>
    private static double ToPoints(double length) => double.IsNaN(length) ? 0 : length * PointsPerInch / PixelsPerInch;

    /// <summary>Converts a brush to the colour value of UI Automation.</summary>
    /// <param name="brush">The brush.</param>
    /// <returns>The red, green and blue values of a solid colour brush in one number; black for any other brush.</returns>
    private static int ColorFromBrush(Brush? brush)
    {
        var color = brush is SolidColorBrush solid ? solid.Color : Colors.Black;
        return (color.R << RedShift) + (color.G << GreenShift) + color.B;
    }
}
