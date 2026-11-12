// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the scroll chrome.</summary>
public sealed class ScrollChrome : FrameworkElement
{
    /// <summary>Identifies the has outer border dependency property.</summary>
    public static readonly DependencyProperty HasOuterBorderProperty = DependencyProperty.Register(nameof(HasOuterBorder), typeof(bool), typeof(ScrollChrome));

    /// <summary>Identifies the padding dependency property.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(nameof(Padding), typeof(Thickness), typeof(ScrollChrome));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(nameof(RenderMouseOver), typeof(bool), typeof(ScrollChrome));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(nameof(RenderPressed), typeof(bool), typeof(ScrollChrome));

    /// <summary>Identifies the scroll glyph dependency property.</summary>
    public static readonly DependencyProperty ScrollGlyphProperty = DependencyProperty.RegisterAttached(nameof(ScrollGlyph), typeof(ScrollGlyph), typeof(ScrollChrome));

    /// <summary>Identifies the theme color dependency property.</summary>
    public static readonly DependencyProperty ThemeColorProperty = DependencyProperty.Register(nameof(ThemeColor), typeof(ThemeColor), typeof(ScrollChrome));

    /// <summary>Gets or sets a value indicating whether has outer border applies.</summary>
    public bool HasOuterBorder
    {
        get => (bool)GetValue(HasOuterBorderProperty);
        set => SetValue(HasOuterBorderProperty, value);
    }

    /// <summary>Gets or sets the padding.</summary>
    public Thickness Padding
    {
        get => (Thickness)GetValue(PaddingProperty);
        set => SetValue(PaddingProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether render mouse over applies.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether render pressed applies.</summary>
    public bool RenderPressed
    {
        get => (bool)GetValue(RenderPressedProperty);
        set => SetValue(RenderPressedProperty, value);
    }

    /// <summary>Gets or sets the theme color.</summary>
    public ThemeColor ThemeColor
    {
        get => (ThemeColor)GetValue(ThemeColorProperty);
        set => SetValue(ThemeColorProperty, value);
    }

    /// <summary>Gets the scroll glyph.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The scroll glyph.</returns>
    public static ScrollGlyph GetScrollGlyph(DependencyObject element) =>
        (ScrollGlyph)((element ?? throw new ArgumentNullException(nameof(element))).GetValue(ScrollGlyphProperty));

    /// <summary>Sets the scroll glyph.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetScrollGlyph(DependencyObject element, ScrollGlyph value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(ScrollGlyphProperty, value);
}
