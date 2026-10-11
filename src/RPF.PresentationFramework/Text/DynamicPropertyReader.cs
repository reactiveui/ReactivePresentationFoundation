// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Text/DynamicPropertyReader.cs.
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Media;

namespace MS.Internal.Text;

/// <summary>Reads the text options of an element that the text formatter needs: its language, its number substitution and its metrics mode.</summary>
internal static class DynamicPropertyReader
{
    /// <summary>The language tag of the default value of <c>FrameworkElement.Language</c>, which no element asked for.</summary>
    private const string DefaultLanguageTag = "en-us";

    /// <summary>The culture used when no part of the language tag is recognized.</summary>
    private static readonly CultureInfo DefaultCulture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>Gets the specific culture of the language of an element.</summary>
    /// <param name="element">The element or content element.</param>
    /// <returns>The culture of <c>FrameworkElement.Language</c>, or en-US when no part of its tag is recognized.</returns>
    internal static CultureInfo GetCultureInfo(DependencyObject element)
    {
        try
        {
            return GetLanguage(element).GetSpecificCulture();
        }
        catch (InvalidOperationException)
        {
            return DefaultCulture;
        }
    }

    /// <summary>Gets the language tag that selects language specific glyph forms and fallback fonts, or null when the element has the default language.</summary>
    /// <param name="element">The element or content element.</param>
    /// <returns>The IETF language tag, or null when the language is the default one, which shapes like the language of the system.</returns>
    internal static string? GetShapingLanguage(DependencyObject element)
    {
        var tag = GetLanguage(element).IetfLanguageTag;
        return tag.Length == 0 || string.Equals(tag, DefaultLanguageTag, StringComparison.OrdinalIgnoreCase) ? null : tag;
    }

    /// <summary>Gets the number substitution an element asks for through the attached <see cref="NumberSubstitution"/> properties.</summary>
    /// <param name="element">The element or content element.</param>
    /// <returns>A new number substitution with the culture source, culture override and method of the element.</returns>
    internal static NumberSubstitution GetNumberSubstitution(DependencyObject element) => new()
    {
        CultureSource = (NumberCultureSource)element.GetValue(NumberSubstitution.CultureSourceProperty),
        CultureOverride = (CultureInfo)element.GetValue(NumberSubstitution.CultureOverrideProperty),
        Substitution = (NumberSubstitutionMethod)element.GetValue(NumberSubstitution.SubstitutionProperty),
    };

    /// <summary>Gets the number substitution of an element, or null when it has the default one, which formats like the digits of the culture of the text.</summary>
    /// <param name="element">The element or content element.</param>
    /// <returns>The substitution, or null.</returns>
    internal static NumberSubstitution? GetNumberSubstitutionOrNull(DependencyObject element)
    {
        var substitution = GetNumberSubstitution(element);
        return substitution.CultureSource == NumberCultureSource.Text
            && substitution.CultureOverride is null
            && substitution.Substitution == NumberSubstitutionMethod.AsCulture
            ? null
            : substitution;
    }

    /// <summary>Gets the display scale the text of an element is measured at in display mode, or zero in ideal mode.</summary>
    /// <param name="element">The element whose <see cref="TextOptions.TextFormattingModeProperty"/> and device scale are read.</param>
    /// <returns>The pixels per device-independent unit when the mode is <see cref="TextFormattingMode.Display"/>, otherwise zero.</returns>
    internal static double GetDisplayPixelsPerDip(UIElement element) =>
        TextOptions.GetTextFormattingMode(element) == TextFormattingMode.Display ? VisualTreeHelper.GetDpi(element).PixelsPerDip : 0;

    /// <summary>Gets the display scale an element or content element is measured at in display mode, or zero in ideal mode.</summary>
    /// <param name="element">The element or content element whose <see cref="TextOptions.TextFormattingModeProperty"/> is read.</param>
    /// <param name="hostPixelsPerDip">The device scale of the host that shows the element.</param>
    /// <returns>The scale of the host when the mode is <see cref="TextFormattingMode.Display"/>, otherwise zero.</returns>
    internal static double GetDisplayPixelsPerDip(DependencyObject element, double hostPixelsPerDip) =>
        TextOptions.GetTextFormattingMode(element) == TextFormattingMode.Display ? hostPixelsPerDip : 0;

    /// <summary>Reads the language of an element or content element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The language.</returns>
    private static XmlLanguage GetLanguage(DependencyObject element) =>
        (XmlLanguage)element.GetValue(element is FrameworkContentElement ? FrameworkContentElement.LanguageProperty : FrameworkElement.LanguageProperty);
}
