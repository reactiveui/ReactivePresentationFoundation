// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Hosts a two-dimensional visual on a three-dimensional surface.</summary>
[ContentProperty("Visual")]
public sealed class Viewport2DVisual3D : Visual3D
{
    /// <summary>Identifies the <see cref="Visual"/> dependency property.</summary>
    public static readonly DependencyProperty VisualProperty = DependencyProperty.Register(
        nameof(Visual),
        typeof(Visual),
        typeof(Viewport2DVisual3D),
        new(null));

    /// <summary>Identifies the <see cref="Geometry"/> dependency property.</summary>
    public static readonly DependencyProperty GeometryProperty = DependencyProperty.Register(
        nameof(Geometry),
        typeof(Geometry3D),
        typeof(Viewport2DVisual3D),
        new(null, static (owner, _) => ((Viewport2DVisual3D)owner).UpdateModel()));

    /// <summary>Identifies the <see cref="Material"/> dependency property.</summary>
    public static readonly DependencyProperty MaterialProperty = DependencyProperty.Register(
        nameof(Material),
        typeof(Material),
        typeof(Viewport2DVisual3D),
        new(null, static (owner, _) => ((Viewport2DVisual3D)owner).UpdateModel()));

    /// <summary>Identifies the IsVisualHostMaterial attached dependency property.</summary>
    public static readonly DependencyProperty IsVisualHostMaterialProperty = DependencyProperty.RegisterAttached(
        "IsVisualHostMaterial",
        typeof(bool),
        typeof(Viewport2DVisual3D),
        new(false));

    /// <summary>Identifies the <see cref="CacheMode"/> dependency property.</summary>
    public static readonly DependencyProperty CacheModeProperty = DependencyProperty.Register(
        nameof(CacheMode),
        typeof(CacheMode),
        typeof(Viewport2DVisual3D),
        new(null));

    /// <summary>Gets or sets the hosted two-dimensional visual.</summary>
    public Visual? Visual
    {
        get => (Visual?)GetValue(VisualProperty);
        set => SetValue(VisualProperty, value);
    }

    /// <summary>Gets or sets the surface geometry.</summary>
    public Geometry3D? Geometry
    {
        get => (Geometry3D?)GetValue(GeometryProperty);
        set => SetValue(GeometryProperty, value);
    }

    /// <summary>Gets or sets the surface material.</summary>
    public Material? Material
    {
        get => (Material?)GetValue(MaterialProperty);
        set => SetValue(MaterialProperty, value);
    }

    /// <summary>Gets or sets the caching behaviour of the hosted visual.</summary>
    public CacheMode? CacheMode
    {
        get => (CacheMode?)GetValue(CacheModeProperty);
        set => SetValue(CacheModeProperty, value);
    }

    /// <summary>Sets whether a material hosts the visual.</summary>
    /// <param name="element">The material.</param>
    /// <param name="value">Whether it hosts the visual.</param>
    public static void SetIsVisualHostMaterial(Material element, bool value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(IsVisualHostMaterialProperty, value);
    }

    /// <summary>Gets whether a material hosts the visual.</summary>
    /// <param name="element">The material.</param>
    /// <returns>Whether it hosts the visual.</returns>
    public static bool GetIsVisualHostMaterial(Material element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(IsVisualHostMaterialProperty)!;
    }

    /// <summary>Rebuilds the rendered model from the geometry and material.</summary>
    private void UpdateModel() =>
        Visual3DModel = Geometry is { } geometry && Material is { } material ? new GeometryModel3D(geometry, material) : null;
}
