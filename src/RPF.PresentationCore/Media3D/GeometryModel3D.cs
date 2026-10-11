// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Associates geometry with front and back materials.</summary>
public sealed class GeometryModel3D : Model3D
{
    /// <summary>Identifies the Geometry dependency property.</summary>
    public static readonly DependencyProperty GeometryProperty = DependencyProperty.Register(
        nameof(Geometry),
        typeof(Geometry3D),
        typeof(GeometryModel3D),
        new(null));

    /// <summary>Identifies the Material dependency property.</summary>
    public static readonly DependencyProperty MaterialProperty = DependencyProperty.Register(
        nameof(Material),
        typeof(Material),
        typeof(GeometryModel3D),
        new(null));

    /// <summary>Identifies the BackMaterial dependency property.</summary>
    public static readonly DependencyProperty BackMaterialProperty = DependencyProperty.Register(
        nameof(BackMaterial),
        typeof(Material),
        typeof(GeometryModel3D),
        new(null));

    /// <summary>Initializes a new instance of the <see cref="GeometryModel3D"/> class.</summary>
    public GeometryModel3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeometryModel3D"/> class.</summary>
    /// <param name="geometry">The shared geometry resource.</param>
    /// <param name="material">The shared front-face material.</param>
    public GeometryModel3D(Geometry3D geometry, Material material)
    {
        Geometry = geometry;
        Material = material;
    }

    /// <summary>Gets or sets the Geometry value.</summary>
    public Geometry3D Geometry
    {
        get => (Geometry3D)GetValue(GeometryProperty)!;
        set => SetValue(GeometryProperty, value);
    }

    /// <summary>Gets or sets the Material value.</summary>
    public Material Material
    {
        get => (Material)GetValue(MaterialProperty)!;
        set => SetValue(MaterialProperty, value);
    }

    /// <summary>Gets or sets the BackMaterial value.</summary>
    public Material BackMaterial
    {
        get => (Material)GetValue(BackMaterialProperty)!;
        set => SetValue(BackMaterialProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeometryModel3D Clone() => (GeometryModel3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new GeometryModel3D CloneCurrentValue() => (GeometryModel3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect3D GetBoundsCore() => Geometry?.Bounds ?? Rect3D.Empty;

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeometryModel3D();
}
