// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes attached formatting accessors for arbitrary dependency objects.</summary>
public abstract partial class TextElement
{
    /// <summary>Gets the attached font weight from the specified element.</summary>
    /// <param name="element">The element whose font weight is read.</param>
    /// <returns>The element's effective attached font weight.</returns>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
#nullable disable annotations
    public static FontWeight GetFontWeight(DependencyObject element)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontWeight)element.GetValue(FontWeightProperty)!;
    }

    /// <summary>Sets the attached font weight on the specified element.</summary>
    /// <param name="element">The element whose font weight is assigned.</param>
    /// <param name="value">The attached font weight.</param>
    /// <exception cref="ArgumentNullException">The element is null.</exception>
#nullable disable annotations
    public static void SetFontWeight(DependencyObject element, FontWeight value)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontWeightProperty, value);
    }

#nullable disable annotations
    /// <summary>Gets the effective attached font style.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <returns>The effective font style.</returns>
    public static FontStyle GetFontStyle(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontStyle)element.GetValue(FontStyleProperty)!;
    }

    /// <summary>Sets the attached font style.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <param name="value">The assigned font style.</param>
    public static void SetFontStyle(DependencyObject element, FontStyle value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontStyleProperty, value);
    }

    /// <summary>Gets the effective attached font stretch.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <returns>The effective font stretch.</returns>
    public static FontStretch GetFontStretch(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontStretch)element.GetValue(FontStretchProperty)!;
    }

    /// <summary>Sets the attached font stretch.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <param name="value">The assigned font stretch.</param>
    public static void SetFontStretch(DependencyObject element, FontStretch value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontStretchProperty, value);
    }

    /// <summary>Gets the effective attached font size.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <returns>The effective font size in device-independent units.</returns>
    [TypeConverter(typeof(FontSizeConverter))]
    public static double GetFontSize(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(FontSizeProperty)!;
    }

    /// <summary>Sets the attached font size.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <param name="value">The assigned font size in device-independent units.</param>
    public static void SetFontSize(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontSizeProperty, value);
    }

    /// <summary>Gets the effective attached font family.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <returns>The effective font family.</returns>
    public static FontFamily GetFontFamily(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (FontFamily)element.GetValue(FontFamilyProperty)!;
    }

    /// <summary>Sets the attached font family.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <param name="value">The assigned non-null font family.</param>
    public static void SetFontFamily(DependencyObject element, FontFamily value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(FontFamilyProperty, value);
    }

    /// <summary>Gets the effective attached foreground brush.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <returns>The effective brush, which may be null.</returns>
    public static Brush GetForeground(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (Brush)element.GetValue(ForegroundProperty)!;
    }

    /// <summary>Sets the attached foreground brush.</summary>
    /// <param name="element">The target dependency object.</param>
    /// <param name="value">The assigned brush, which may be null.</param>
    public static void SetForeground(DependencyObject element, Brush value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(ForegroundProperty, value);
    }
#nullable restore annotations
}
