// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Hosts a two-dimensional visual on a three-dimensional surface.</summary>
[ContentProperty("Visual")]
public sealed partial class Viewport2DVisual3D : Visual3D
{
    /// <summary>Identifies the <see cref="Visual"/> dependency property.</summary>
    public static readonly DependencyProperty VisualProperty = DependencyProperty.Register(
        nameof(Visual),
        typeof(Visual),
        typeof(Viewport2DVisual3D),
        new(null, static (owner, args) => ((Viewport2DVisual3D)owner).OnVisualChanged(args.OldValue as Visual, args.NewValue as Visual)));

    /// <summary>Identifies the <see cref="Geometry"/> dependency property.</summary>
    public static readonly DependencyProperty GeometryProperty = DependencyProperty.Register(
        nameof(Geometry),
        typeof(Geometry3D),
        typeof(Viewport2DVisual3D),
        new(null, static (owner, _) => ((Viewport2DVisual3D)owner).OnGeometryChanged()));

    /// <summary>Identifies the <see cref="Material"/> dependency property.</summary>
    public static readonly DependencyProperty MaterialProperty = DependencyProperty.Register(
        nameof(Material),
        typeof(Material),
        typeof(Viewport2DVisual3D),
        new(null, static (owner, _) => ((Viewport2DVisual3D)owner).GenerateMaterial()));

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

    /// <summary>Stores the model that carries the geometry and the generated material.</summary>
    private readonly GeometryModel3D _model = new() { CanBeInheritanceContext = false };

    /// <summary>Stores the source that renders the hosted visual into the texture of the host material.</summary>
    private VisualTextureSource? _textureSource;

    /// <summary>Stores the handler that reacts to changes of the hosted visual.</summary>
    private EventHandler? _hostedInvalidated;

    /// <summary>Initializes a new instance of the <see cref="Viewport2DVisual3D"/> class.</summary>
    public Viewport2DVisual3D() => Visual3DModel = _model;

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

    /// <summary>Gets the number of hosted two-dimensional visuals, which is zero or one.</summary>
    internal int HostedChildrenCount => Visual is null ? 0 : 1;

    /// <summary>Gets the source that renders the hosted visual into the texture of the host material.</summary>
    private VisualTextureSource TextureSource => _textureSource ??= new(this);

    /// <summary>Gets the handler that reacts to changes of the hosted visual.</summary>
    private EventHandler HostedInvalidated => _hostedInvalidated ??= OnHostedInvalidated;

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

    /// <summary>Measures and arranges the hosted element at its desired size once, as a detached root, when it has no valid layout yet.</summary>
    internal void EnsureHostedLayout()
    {
        if (Visual is not UIElement { ParentVisual: null } element || (element.IsMeasureValid && element.IsArrangeValid))
        {
            return;
        }

        element.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        element.Arrange(new(element.DesiredSize));
    }

    /// <summary>Gets the bounds of the hosted visual that the texture coordinates span, in the coordinates of its parent.</summary>
    /// <returns>The bounds, or an empty rectangle without a hosted visual.</returns>
    internal Rect GetHostedBounds()
    {
        EnsureHostedLayout();
        return Visual is { } visual ? VisualInkBounds.GetOuterBounds(visual) : Rect.Empty;
    }

    /// <inheritdoc/>
    internal override void OnAncestorChanged()
    {
        base.OnAncestorChanged();
        RefreshHostedVisibility();
    }

    /// <inheritdoc/>
    protected internal override void OnVisualParentChanged(DependencyObject? oldParent)
    {
        base.OnVisualParentChanged(oldParent);
        RefreshHostedVisibility();
    }

    /// <summary>Lets a framework element take the inherited values of its new surface, or lose those of the old one.</summary>
    /// <param name="visual">The visual whose host changed.</param>
    private static void RefreshHostedContext(Visual visual)
    {
        if (visual is not IVisualParentContext context)
        {
            return;
        }

        context.RefreshVisualAncestorContext();
    }

    /// <summary>Reacts to a change of the hosted visual: releases the old one, takes the new one and renders it again.</summary>
    /// <param name="oldVisual">The previously hosted visual.</param>
    /// <param name="newVisual">The visual to host.</param>
    private void OnVisualChanged(Visual? oldVisual, Visual? newVisual)
    {
        if (ReferenceEquals(oldVisual, newVisual))
        {
            return;
        }

        if (newVisual is not null && (newVisual.ParentVisual is not null || newVisual.Host3D is not null))
        {
            throw new ArgumentException("The visual already has a parent.", nameof(newVisual));
        }

        if (oldVisual is not null)
        {
            oldVisual.Invalidated -= HostedInvalidated;
            oldVisual.SetHost3D(null);
            RefreshHostedContext(oldVisual);
            UIElement.UpdateIsVisibleSubtree(oldVisual);
        }

        if (newVisual is not null)
        {
            newVisual.SetHost3D(this);
            newVisual.Invalidated += HostedInvalidated;
            EnsureHostedLayout();
            RefreshHostedContext(newVisual);
            UIElement.UpdateIsVisibleSubtree(newVisual);
        }

        OnHostedInvalidated(this, EventArgs.Empty);
    }

    /// <summary>Reconciles the effective visibility of the hosted visual with that of the viewport that shows this surface.</summary>
    private void RefreshHostedVisibility()
    {
        if (Visual is not { } hosted)
        {
            return;
        }

        UIElement.UpdateIsVisibleSubtree(hosted);
    }

    /// <summary>Renders the hosted visual again at the next frame.</summary>
    /// <param name="sender">The hosted visual.</param>
    /// <param name="e">The event data.</param>
    private void OnHostedInvalidated(object? sender, EventArgs e)
    {
        TextureSource.Invalidate();
        InvalidateScene();
    }

    /// <summary>Applies a new surface geometry to the model.</summary>
    private void OnGeometryChanged()
    {
        _model.SetValue(GeometryModel3D.GeometryProperty, Geometry);
        OnHostedInvalidated(this, EventArgs.Empty);
    }

    /// <summary>Copies the material, as WPF does, and makes the host material paint with the hosted visual.</summary>
    /// <exception cref="ArgumentException">A material group is the host material, or several materials are.</exception>
    private void GenerateMaterial()
    {
        var original = Material;
        var copy = original?.CloneCurrentValue();
        var hosts = original is null || copy is null ? 0 : RegisterHostMaterials(original, copy);
        _model.SetValue(GeometryModel3D.MaterialProperty, copy);
        if (hosts > 1)
        {
            throw new ArgumentException("Only one material of a Viewport2DVisual3D can be the visual host material.", nameof(Material));
        }

        OnHostedInvalidated(this, EventArgs.Empty);
    }

    /// <summary>Finds the materials marked as hosts and makes their copies paint with the hosted visual.</summary>
    /// <param name="original">The material the application set.</param>
    /// <param name="copy">The copy that is rendered.</param>
    /// <returns>The number of host materials.</returns>
    private int RegisterHostMaterials(Material original, Material copy)
    {
        if (original is not MaterialGroup group)
        {
            if (!GetIsVisualHostMaterial(original))
            {
                return 0;
            }

            VisualTextureSource.Register(copy, TextureSource);
            return 1;
        }

        if (GetIsVisualHostMaterial(group))
        {
            throw new ArgumentException("A material group cannot be the visual host material.", nameof(Material));
        }

        var count = 0;
        if (group.Children is not { } children || ((MaterialGroup)copy).Children is not { } copies)
        {
            return count;
        }

        for (var index = 0; index < children.Count; index++)
        {
            count += RegisterHostMaterials(children[index], copies[index]);
        }

        return count;
    }
}
