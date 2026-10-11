// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides attached properties controlling text formatting, rendering, and hinting.</summary>
public static class TextOptions
{
    /// <summary>Identifies the TextFormattingMode attached property.</summary>
    public static readonly DependencyProperty TextFormattingModeProperty = DependencyProperty.RegisterAttached(
        nameof(TextFormattingMode),
        typeof(TextFormattingMode),
        typeof(TextOptions),
        new FrameworkPropertyMetadata(
            TextFormattingMode.Ideal,
            FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
        static value => value is TextFormattingMode.Ideal or TextFormattingMode.Display);

    /// <summary>Identifies the TextRenderingMode attached property.</summary>
    public static readonly DependencyProperty TextRenderingModeProperty = DependencyProperty.RegisterAttached(
        nameof(TextRenderingMode),
        typeof(TextRenderingMode),
        typeof(TextOptions),
        new FrameworkPropertyMetadata(TextRenderingMode.Auto, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.Inherits),
        static value => value is TextRenderingMode.Auto or TextRenderingMode.Aliased or TextRenderingMode.Grayscale or TextRenderingMode.ClearType);

    /// <summary>Identifies the TextHintingMode attached property.</summary>
    public static readonly DependencyProperty TextHintingModeProperty = MS.Internal.Media.TextOptionsInternal.TextHintingModeProperty.AddOwner(typeof(TextOptions));

    /// <summary>Gets the TextFormattingMode value from an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The effective text option value.</returns>
    public static TextFormattingMode GetTextFormattingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (TextFormattingMode)element.GetValue(TextFormattingModeProperty);
    }

    /// <summary>Sets the TextFormattingMode value on an element.</summary>
    /// <param name="element">The element to update.</param>
    /// <param name="value">The text option value.</param>
    public static void SetTextFormattingMode(DependencyObject element, TextFormattingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextFormattingModeProperty, value);
    }

    /// <summary>Gets the TextRenderingMode value from an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The effective text option value.</returns>
    public static TextRenderingMode GetTextRenderingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (TextRenderingMode)element.GetValue(TextRenderingModeProperty);
    }

    /// <summary>Sets the TextRenderingMode value on an element.</summary>
    /// <param name="element">The element to update.</param>
    /// <param name="value">The text option value.</param>
    public static void SetTextRenderingMode(DependencyObject element, TextRenderingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextRenderingModeProperty, value);
    }

    /// <summary>Gets the TextHintingMode value from an element.</summary>
    /// <param name="element">The element to read.</param>
    /// <returns>The effective text option value.</returns>
    public static TextHintingMode GetTextHintingMode(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (TextHintingMode)element.GetValue(TextHintingModeProperty);
    }

    /// <summary>Sets the TextHintingMode value on an element.</summary>
    /// <param name="element">The element to update.</param>
    /// <param name="value">The text option value.</param>
    public static void SetTextHintingMode(DependencyObject element, TextHintingMode value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(TextHintingModeProperty, value);
    }
}
