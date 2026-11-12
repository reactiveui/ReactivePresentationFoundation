// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the bullet chrome.</summary>
public sealed class BulletChrome : FrameworkElement
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(BulletChrome));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(nameof(BorderBrush), typeof(Brush), typeof(BulletChrome));

    /// <summary>Identifies the border thickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(nameof(BorderThickness), typeof(Thickness), typeof(BulletChrome));

    /// <summary>Identifies the is checked dependency property.</summary>
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked), typeof(bool?), typeof(BulletChrome));

    /// <summary>Identifies the is round dependency property.</summary>
    public static readonly DependencyProperty IsRoundProperty = DependencyProperty.Register(nameof(IsRound), typeof(bool), typeof(BulletChrome));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(nameof(RenderMouseOver), typeof(bool), typeof(BulletChrome));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(nameof(RenderPressed), typeof(bool), typeof(BulletChrome));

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

    /// <summary>Gets or sets the is checked.</summary>
    public bool? IsChecked
    {
        get => (bool?)GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether is round applies.</summary>
    public bool IsRound
    {
        get => (bool)GetValue(IsRoundProperty);
        set => SetValue(IsRoundProperty, value);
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
}
