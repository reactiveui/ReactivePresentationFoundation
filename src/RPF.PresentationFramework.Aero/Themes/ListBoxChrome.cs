// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the list box chrome.</summary>
public sealed class ListBoxChrome : Decorator
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(ListBoxChrome));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(nameof(BorderBrush), typeof(Brush), typeof(ListBoxChrome));

    /// <summary>Identifies the border thickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(nameof(BorderThickness), typeof(Thickness), typeof(ListBoxChrome));

    /// <summary>Identifies the render focused dependency property.</summary>
    public static readonly DependencyProperty RenderFocusedProperty = DependencyProperty.Register(nameof(RenderFocused), typeof(bool), typeof(ListBoxChrome));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(nameof(RenderMouseOver), typeof(bool), typeof(ListBoxChrome));

    /// <summary>Gets or sets the background.</summary>
    public Brush Background
    {
        get => (Brush)GetValue(BackgroundProperty);
        set => SetValue(BackgroundProperty, value);
    }

    /// <summary>Gets or sets the border brush.</summary>
    public Brush BorderBrush
    {
        get => (Brush)GetValue(BorderBrushProperty);
        set => SetValue(BorderBrushProperty, value);
    }

    /// <summary>Gets or sets the border thickness.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether render focused applies.</summary>
    public bool RenderFocused
    {
        get => (bool)GetValue(RenderFocusedProperty);
        set => SetValue(RenderFocusedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether render mouse over applies.</summary>
    public bool RenderMouseOver
    {
        get => (bool)GetValue(RenderMouseOverProperty);
        set => SetValue(RenderMouseOverProperty, value);
    }
}
