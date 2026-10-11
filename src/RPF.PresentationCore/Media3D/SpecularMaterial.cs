// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines a SpecularMaterial surface response.</summary>
public sealed class SpecularMaterial : Material
{
    /// <summary>Identifies the Brush dependency property.</summary>
    public static readonly DependencyProperty BrushProperty = DependencyProperty.Register(
        nameof(Brush),
        typeof(Brush),
        typeof(SpecularMaterial),
        new(null));

    /// <summary>Identifies the Color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(SpecularMaterial),
        new(Color.FromRgb(255, 255, 255)));

    /// <summary>Identifies the SpecularPower dependency property.</summary>
    public static readonly DependencyProperty SpecularPowerProperty = DependencyProperty.Register(
        nameof(SpecularPower),
        typeof(double),
        typeof(SpecularMaterial),
        new(40.0));

    /// <summary>Initializes a new instance of the <see cref="SpecularMaterial"/> class.</summary>
    public SpecularMaterial()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SpecularMaterial"/> class.</summary>
    /// <param name="brush">The shared paint resource.</param>
    /// <param name="specularPower">The specular power value.</param>
    public SpecularMaterial(Brush brush, double specularPower)
    {
        Brush = brush;
        SpecularPower = specularPower;
    }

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

    /// <summary>Gets or sets the SpecularPower value.</summary>
    public double SpecularPower
    {
        get => (double)GetValue(SpecularPowerProperty)!;
        set => SetValue(SpecularPowerProperty, value);
    }

    /// <inheritdoc/>
    internal override Brush? ResourceBrush => Brush;

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new SpecularMaterial Clone() => (SpecularMaterial)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new SpecularMaterial CloneCurrentValue() => (SpecularMaterial)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SpecularMaterial();
}
