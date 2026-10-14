// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines a DiffuseMaterial surface response.</summary>
public sealed class DiffuseMaterial : Material
{
    /// <summary>Identifies the Brush dependency property.</summary>
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
        nameof(Brush),
        typeof(Brush),
        typeof(DiffuseMaterial),
        new(null));

    /// <summary>Identifies the Color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(DiffuseMaterial),
        new(Color.FromRgb(255, 255, 255)));

    /// <summary>Identifies the AmbientColor dependency property.</summary>
    public static readonly DependencyProperty AmbientColorProperty = DependencyProperty.Register(
        nameof(AmbientColor),
        typeof(Color),
        typeof(DiffuseMaterial),
        new(Color.FromRgb(255, 255, 255)));

    /// <summary>Initializes a new instance of the <see cref="DiffuseMaterial"/> class.</summary>
    public DiffuseMaterial()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiffuseMaterial"/> class.</summary>
    /// <param name="brush">The shared paint resource.</param>
    public DiffuseMaterial(Brush brush) => Brush = brush;

    /// <summary>Gets or sets the Brush value.</summary>
    public Brush Brush
    {
        get => (Brush)GetValue(BrushProperty)!;
        set => SetValue(BrushProperty, value);
    }

    /// <summary>Gets or sets the Color value.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty)!;
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Gets or sets the AmbientColor value.</summary>
    public Color AmbientColor
    {
        get => (Color)GetValue(AmbientColorProperty)!;
        set => SetValue(AmbientColorProperty, value);
    }

    /// <inheritdoc/>
    internal override Brush? ResourceBrush => Brush;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new DiffuseMaterial Clone() => (DiffuseMaterial)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new DiffuseMaterial CloneCurrentValue() => (DiffuseMaterial)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiffuseMaterial();
}
