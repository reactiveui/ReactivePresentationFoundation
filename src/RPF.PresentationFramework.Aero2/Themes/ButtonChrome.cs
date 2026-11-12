// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Represents the button chrome.</summary>
public sealed class ButtonChrome : Decorator
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(ButtonChrome));

    /// <summary>Identifies the border brush dependency property.</summary>
    public static readonly DependencyProperty BorderBrushProperty = DependencyProperty.Register(nameof(BorderBrush), typeof(Brush), typeof(ButtonChrome));

    /// <summary>Identifies the render defaulted dependency property.</summary>
    public static readonly DependencyProperty RenderDefaultedProperty = DependencyProperty.Register(nameof(RenderDefaulted), typeof(bool), typeof(ButtonChrome));

    /// <summary>Identifies the render mouse over dependency property.</summary>
    public static readonly DependencyProperty RenderMouseOverProperty = DependencyProperty.Register(nameof(RenderMouseOver), typeof(bool), typeof(ButtonChrome));

    /// <summary>Identifies the render pressed dependency property.</summary>
    public static readonly DependencyProperty RenderPressedProperty = DependencyProperty.Register(nameof(RenderPressed), typeof(bool), typeof(ButtonChrome));

    /// <summary>Identifies the round corners dependency property.</summary>
    public static readonly DependencyProperty RoundCornersProperty = DependencyProperty.Register(nameof(RoundCorners), typeof(bool), typeof(ButtonChrome));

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

    /// <summary>Gets or sets a value indicating whether render defaulted applies.</summary>
    public bool RenderDefaulted
    {
        get => (bool)GetValue(RenderDefaultedProperty);
        set => SetValue(RenderDefaultedProperty, value);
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

    /// <summary>Gets or sets a value indicating whether round corners applies.</summary>
    public bool RoundCorners
    {
        get => (bool)GetValue(RoundCornersProperty);
        set => SetValue(RoundCornersProperty, value);
    }
}
