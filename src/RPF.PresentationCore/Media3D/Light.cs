// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines the color of a scene light.</summary>
public abstract class Light : Model3D
{
    /// <summary>Identifies the Color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(Light),
        new(Color.FromRgb(255, 255, 255)));

    /// <summary>Initializes a new instance of the <see cref="Light"/> class.</summary>
    internal Light()
    {
    }

    /// <summary>Gets or sets the Color value.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty)!;
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Light Clone() => (Light)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new Light CloneCurrentValue() => (Light)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect3D GetBoundsCore() => Rect3D.Empty;
}
