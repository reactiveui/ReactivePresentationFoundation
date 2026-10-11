// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Supplies current system-font defaults to unformatted framework roots.</summary>
public partial class FrameworkElement
{
    /// <summary>Gives the roots of the presentation sources of the current thread the system font of the desktop again, after the desktop changed it.</summary>
    internal static void RefreshSystemFonts()
    {
        foreach (var item in PresentationSource.CurrentSources)
        {
            if (item is not PresentationSource { RootVisual: FrameworkElement root } || !root.CheckAccess())
            {
                continue;
            }

            root.CoerceSystemFonts();
        }
    }

    /// <summary>Gives a root that sets no font family of its own the family of the message font of the desktop.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="value">The effective value so far.</param>
    /// <returns>The system font family for a root that uses the default; otherwise the value.</returns>
    internal static object? CoerceSystemFontFamily(DependencyObject owner, object? value) =>
        UseSystemFont(owner, Documents.TextElement.FontFamilyProperty, value) ? SystemFonts.MessageFontFamily : value;

    /// <summary>Gives a root that sets no font size of its own the size of the message font of the desktop.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="value">The effective value so far.</param>
    /// <returns>The system font size for a root that uses the default; otherwise the value.</returns>
    internal static object? CoerceSystemFontSize(DependencyObject owner, object? value) =>
        UseSystemFont(owner, Documents.TextElement.FontSizeProperty, value) ? SystemFonts.MessageFontSize : value;

    /// <summary>Gives a root that sets no font style of its own the style of the message font of the desktop.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="value">The effective value so far.</param>
    /// <returns>The system font style for a root that uses the default; otherwise the value.</returns>
    internal static object? CoerceSystemFontStyle(DependencyObject owner, object? value) =>
        UseSystemFont(owner, Documents.TextElement.FontStyleProperty, value) ? SystemFonts.MessageFontStyle : value;

    /// <summary>Gives a root that sets no font weight of its own the weight of the message font of the desktop.</summary>
    /// <param name="owner">The element.</param>
    /// <param name="value">The effective value so far.</param>
    /// <returns>The system font weight for a root that uses the default; otherwise the value.</returns>
    internal static object? CoerceSystemFontWeight(DependencyObject owner, object? value) =>
        UseSystemFont(owner, Documents.TextElement.FontWeightProperty, value) ? SystemFonts.MessageFontWeight : value;

    /// <summary>Takes the system font of the desktop as the default font of this root, unless the root has a font of its own.</summary>
    internal void CoerceSystemFonts()
    {
        CoerceValue(Documents.TextElement.FontFamilyProperty);
        CoerceValue(Documents.TextElement.FontSizeProperty);
        CoerceValue(Documents.TextElement.FontStyleProperty);
        CoerceValue(Documents.TextElement.FontWeightProperty);
    }

    /// <summary>Initializes inherited font coercion shared by all framework elements.</summary>
    private static void InitializeSystemFontMetadata()
    {
        Documents.TextElement.FontFamilyProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontFamily,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            CoerceSystemFontFamily));
        Documents.TextElement.FontSizeProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontSize,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            CoerceSystemFontSize));
        Documents.TextElement.FontStyleProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontStyle,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            CoerceSystemFontStyle));
        Documents.TextElement.FontWeightProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontWeight,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            CoerceSystemFontWeight));
    }

    /// <summary>Determines whether a root still uses the default source for a system-font property.</summary>
    /// <param name="owner">The framework element.</param>
    /// <param name="property">The inherited font identity.</param>
    /// <param name="value">The current effective font value.</param>
    /// <returns>Whether current system metrics should supply the default.</returns>
    private static bool UseSystemFont(DependencyObject owner, DependencyProperty property, object? value) => owner is FrameworkElement element &&
        Equals(value, property.DefaultMetadata.DefaultValue) &&
        element.Parent is null && element.ParentVisual is null && element.ReadValueSource(property, out _) == BaseValueSourceInternal.Default;
}
