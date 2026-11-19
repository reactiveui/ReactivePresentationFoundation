// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows;

/// <summary>Supplies current system-font defaults to unformatted framework roots.</summary>
public partial class FrameworkElement
{
    /// <summary>Initializes inherited font coercion shared by all framework elements.</summary>
    private static void InitializeSystemFontMetadata()
    {
        Documents.TextElement.FontFamilyProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontFamily,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            static (owner, value) => UseSystemFont(owner, Documents.TextElement.FontFamilyProperty, value) ? SystemFonts.MessageFontFamily : value));
        Documents.TextElement.FontSizeProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontSize,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            static (owner, value) => UseSystemFont(owner, Documents.TextElement.FontSizeProperty, value) ? SystemFonts.MessageFontSize : value));
        Documents.TextElement.FontStyleProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontStyle,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            static (owner, value) => UseSystemFont(owner, Documents.TextElement.FontStyleProperty, value) ? SystemFonts.MessageFontStyle : value));
        Documents.TextElement.FontWeightProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(
            SystemFonts.MessageFontWeight,
            FrameworkPropertyMetadataOptions.Inherits,
            propertyChangedCallback: null,
            static (owner, value) => UseSystemFont(owner, Documents.TextElement.FontWeightProperty, value) ? SystemFonts.MessageFontWeight : value));
    }

    /// <summary>Determines whether a root still uses the default source for a system-font property.</summary>
    /// <param name="owner">The framework element.</param>
    /// <param name="property">The inherited font identity.</param>
    /// <param name="value">The current effective font value.</param>
    /// <returns>Whether current system metrics should supply the default.</returns>
    private static bool UseSystemFont(DependencyObject owner, DependencyProperty property, object? value) => owner is FrameworkElement element &&
        Equals(value, property.DefaultMetadata.DefaultValue) &&
        element.Parent is null && element.ParentVisual is null && !element.HasNonDefaultValueSource(property);
}
