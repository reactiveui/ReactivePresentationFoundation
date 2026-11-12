// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the classic border decorator.</summary>
public sealed class ClassicBorderDecorator : Decorator
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(ClassicBorderDecorator));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(nameof(BorderBrush), typeof(Brush), typeof(ClassicBorderDecorator));

    /// <summary>Identifies the border style dependency property.</summary>
    public static readonly DependencyProperty BorderStyleProperty = DependencyProperty.Register(nameof(BorderStyle), typeof(ClassicBorderStyle), typeof(ClassicBorderDecorator));

    /// <summary>Identifies the border thickness dependency property.</summary>
    public static readonly DependencyProperty BorderThicknessProperty = DependencyProperty.Register(nameof(BorderThickness), typeof(Thickness), typeof(ClassicBorderDecorator));

    /// <summary>Gets the classic border brush.</summary>
    public static Brush ClassicBorderBrush { get; }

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

    /// <summary>Gets or sets the border style.</summary>
    public ClassicBorderStyle BorderStyle
    {
        get => (ClassicBorderStyle)GetValue(BorderStyleProperty);
        set => SetValue(BorderStyleProperty, value);
    }

    /// <summary>Gets or sets the border thickness.</summary>
    public Thickness BorderThickness
    {
        get => (Thickness)GetValue(BorderThicknessProperty);
        set => SetValue(BorderThicknessProperty, value);
    }
}
