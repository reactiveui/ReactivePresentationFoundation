// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Effects;

namespace System.Windows.Media;

/// <summary>Contains retained visual children and their shared rendering state.</summary>
public class ContainerVisual : Visual
{
    /// <summary>Gets the collection of visual children and empty slots.</summary>
    public VisualCollection Children
    {
        get
        {
            VerifyAccess();
            return field ??= new(this);
        }
    }

    /// <summary>Gets this visual's physical parent.</summary>
#nullable disable annotations
    public DependencyObject Parent
#nullable restore annotations
    {
        get
        {
            VerifyAccess();
            return VisualTreeHelper.GetParent(this)!;
        }
    }

    /// <summary>Gets or sets the local geometry clip.</summary>
#nullable disable annotations
    public Geometry Clip
#nullable restore annotations
    {
        get => VisualClip!;
        set => VisualClip = value;
    }

    /// <summary>Gets or sets the opacity multiplier applied to the subtree.</summary>
    public double Opacity
    {
        get => VisualOpacity;
        set => VisualOpacity = value;
    }

    /// <summary>Gets or sets the alpha brush applied to the subtree.</summary>
#nullable disable annotations
    public Brush OpacityMask
#nullable restore annotations
    {
        get => VisualOpacityMask;
        set => VisualOpacityMask = value;
    }

    /// <summary>Gets or sets the bitmap caching policy.</summary>
#nullable disable annotations
    public CacheMode CacheMode
#nullable restore annotations
    {
        get => VisualCacheMode;
        set => VisualCacheMode = value;
    }

    /// <summary>Gets or sets the retired bitmap effect state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 ContainerVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffect BitmapEffect
#nullable restore annotations
    {
        get => VisualBitmapEffect;
        set => VisualBitmapEffect = value;
    }

    /// <summary>Gets or sets the retired bitmap effect input state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 ContainerVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffectInput BitmapEffectInput
#nullable restore annotations
    {
        get => VisualBitmapEffectInput;
        set => VisualBitmapEffectInput = value;
    }

    /// <summary>Gets or sets the subtree effect.</summary>
#nullable disable annotations
    public Effect Effect
#nullable restore annotations
    {
        get => VisualEffect;
        set => VisualEffect = value;
    }

    /// <summary>Gets or sets the guidelines for horizontal coordinates.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public DoubleCollection XSnappingGuidelines
#nullable restore annotations
    {
        get => VisualXSnappingGuidelines;
        set => VisualXSnappingGuidelines = value;
    }

    /// <summary>Gets or sets the guidelines for vertical coordinates.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public DoubleCollection YSnappingGuidelines
#nullable restore annotations
    {
        get => VisualYSnappingGuidelines;
        set => VisualYSnappingGuidelines = value;
    }

    /// <summary>Gets or sets the local transform applied before the parent offset.</summary>
#nullable disable annotations
    public Transform Transform
#nullable restore annotations
    {
        get => VisualTransform;
        set => VisualTransform = value;
    }

    /// <summary>Gets or sets the translation relative to the parent.</summary>
    public Vector Offset
    {
        get => VisualOffset;
        set => VisualOffset = value;
    }

    /// <summary>Gets the local content bounds before the visual's transform and offset.</summary>
    public Rect ContentBounds => VisualTreeHelper.GetContentBounds(this);

    /// <summary>Gets the local content and descendant bounds.</summary>
    public Rect DescendantBounds => VisualTreeHelper.GetDescendantBounds(this);

    /// <summary>Gets the number of declared child slots.</summary>
    protected sealed override int VisualChildrenCount => Children.Count;

    /// <summary>Gets the foremost visual intersecting a local point.</summary>
    /// <param name="point">The point in local coordinates.</param>
    /// <returns>The nearest hit, or null when the subtree has no hit.</returns>
#nullable disable annotations
    public HitTestResult HitTest(Point point) => VisualTreeHelper.HitTest(this, point);
#nullable restore annotations

    /// <summary>Enumerates hits in the retained subtree.</summary>
    /// <param name="filterCallback">The optional subtree filter.</param>
    /// <param name="resultCallback">The result callback.</param>
    /// <param name="hitTestParameters">The hit-test parameters.</param>
#nullable disable annotations
    public void HitTest(HitTestFilterCallback filterCallback, HitTestResultCallback resultCallback, HitTestParameters hitTestParameters)
#nullable restore annotations
        => VisualTreeHelper.HitTest(this, filterCallback, resultCallback, hitTestParameters);

    /// <summary>Returns the declared child at an index, including an empty slot.</summary>
    /// <param name="index">The zero-based slot index.</param>
    /// <returns>The visual at that index.</returns>
#nullable disable annotations
    protected sealed override Visual GetVisualChild(int index) => Children[index];
#nullable restore annotations
}
