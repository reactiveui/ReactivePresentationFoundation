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
    /// <summary>The weak invalidation callback shared by retained resources.</summary>
    private EventHandler? _resourceChanged;

    /// <summary>The retired bitmap effect state.</summary>
    private BitmapEffect? _bitmapEffect;

    /// <summary>The retired bitmap effect input state.</summary>
    private BitmapEffectInput? _bitmapEffectInput;

    /// <summary>Tracks WPF's persistent legacy effect data, including an explicitly cleared input.</summary>
    private bool _hasLegacyEffectState;

    /// <summary>The retained effect.</summary>
    private Effect? _effect;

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
        get
        {
            VerifyAccess();
            return field;
        }

        set
        {
            VerifyVisualWriteAccess();
            if (!double.IsNaN(value) && EqualityComparer<double>.Default.Equals(field, value))
            {
                return;
            }

            field = value;
            InvalidateVisualResource();
        }
    } = 1;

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
        get => ReadResource(field)!;
        set => SetResource(ref field, value);
    }

    /// <summary>Gets or sets the retired bitmap effect state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 ContainerVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffect BitmapEffect
#nullable restore annotations
    {
        get => ReadResource(_bitmapEffect)!;
        set => SetBitmapEffect(value);
    }

    /// <summary>Gets or sets the retired bitmap effect input state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 ContainerVisual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    public BitmapEffectInput BitmapEffectInput
#nullable restore annotations
    {
        get => ReadResource(_bitmapEffectInput)!;
        set => SetBitmapEffectInput(value);
    }

    /// <summary>Gets or sets the subtree effect.</summary>
#nullable disable annotations
    public Effect Effect
#nullable restore annotations
    {
        get => ReadResource(_effect)!;
        set => SetEffect(value);
    }

    /// <summary>Gets or sets the guidelines for horizontal coordinates.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public DoubleCollection XSnappingGuidelines
#nullable restore annotations
    {
        get => ReadResource(field)!;
        set => SetResource(ref field, value);
    }

    /// <summary>Gets or sets the guidelines for vertical coordinates.</summary>
    [DefaultValue(null)]
#nullable disable annotations
    public DoubleCollection YSnappingGuidelines
#nullable restore annotations
    {
        get => ReadResource(field)!;
        set => SetResource(ref field, value);
    }

    /// <summary>Gets or sets the local transform applied before the parent offset.</summary>
#nullable disable annotations
    public Transform Transform
#nullable restore annotations
    {
        get => LocalTransform!;
        set => LocalTransform = value;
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

    /// <summary>Gets the weak rendering-resource callback after construction.</summary>
    private EventHandler ResourceChanged
    {
        get
        {
            if (_resourceChanged is { } callback)
            {
                return callback;
            }

            var weak = new WeakReference<ContainerVisual>(this);
            _resourceChanged = (sender, _) => OnResourceChanged(weak, sender);
            return _resourceChanged;
        }
    }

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

    /// <summary>Reports the canonical failure when legacy and modern effects are mixed.</summary>
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF v10.0.13 Visual effect property setters throw System.Exception when legacy and modern effects are mixed.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF v10.0.13 Visual effect property setters throw System.Exception when legacy and modern effects are mixed.")]
    private static void ThrowMixedEffects() => throw new Exception("BitmapEffect and Effect cannot be combined on a Visual.");

    /// <summary>Invalidates the weak owner when a retained resource changes.</summary>
    /// <param name="weak">The resource owner's weak reference.</param>
    /// <param name="sender">The changed resource.</param>
    private static void OnResourceChanged(WeakReference<ContainerVisual> weak, object? sender)
    {
        if (!weak.TryGetTarget(out var owner))
        {
            return;
        }

        if (sender is Effects.Effect or System.Windows.Media.CacheMode or DoubleCollection)
        {
            owner.InvalidateVisualBoundsResource();
        }
        else
        {
            owner.InvalidateVisualResource();
        }
    }

    /// <summary>Retains a modern effect while preserving WPF's legacy-state exclusion.</summary>
    /// <param name="value">The modern effect to assign.</param>
    private void SetEffect(Effect? value)
    {
        VerifyVisualWriteAccess();
        value?.VerifyAccess();
        if (!_hasLegacyEffectState)
        {
            SetResource(ref _effect, value);
            return;
        }

        if (value is null)
        {
            return;
        }

        ThrowMixedEffects();
    }

    /// <summary>Retains legacy effect state and atomically clears its input when an effect is removed.</summary>
    /// <param name="value">The legacy effect to assign.</param>
    private void SetBitmapEffect(BitmapEffect? value)
    {
        VerifyVisualWriteAccess();
        value?.VerifyAccess();
        ValidateLegacyEffect(value);
        if (ReferenceEquals(_bitmapEffect, value))
        {
            return;
        }

        if (value is null)
        {
            _ = ReplaceResource(ref _bitmapEffectInput, null);
        }

        _hasLegacyEffectState = value is not null;
        _ = ReplaceResource(ref _bitmapEffect, value);
        InvalidateVisualResource();
    }

    /// <summary>Retains legacy input state, including WPF's persistent state after clearing an input.</summary>
    /// <param name="value">The legacy input to assign.</param>
    private void SetBitmapEffectInput(BitmapEffectInput? value)
    {
        VerifyVisualWriteAccess();
        value?.VerifyAccess();
        ValidateLegacyEffect(value);
        if (ReferenceEquals(_bitmapEffectInput, value))
        {
            return;
        }

        _hasLegacyEffectState = true;
        _ = ReplaceResource(ref _bitmapEffectInput, value);
        InvalidateVisualResource();
    }

    /// <summary>Rejects nonnull legacy state while a modern effect is retained.</summary>
    /// <param name="value">The optional legacy resource.</param>
    private void ValidateLegacyEffect(Freezable? value)
    {
        if (_hasLegacyEffectState || _effect is null || value is null)
        {
            return;
        }

        ThrowMixedEffects();
    }

    /// <summary>Reads a rendering resource on the owner's dispatcher.</summary>
    /// <typeparam name="T">The retained resource type.</typeparam>
    /// <param name="resource">The retained resource.</param>
    /// <returns>The resource after verifying owner-thread access.</returns>
    private T? ReadResource<T>(T? resource)
        where T : Freezable
    {
        VerifyAccess();
        return resource;
    }

    /// <summary>Replaces a retained resource and observes subsequent mutable resource changes.</summary>
    /// <typeparam name="T">The retained resource type.</typeparam>
    /// <param name="field">The retained field.</param>
    /// <param name="value">The replacement resource.</param>
    private void SetResource<T>(ref T? field, T? value)
        where T : Freezable
    {
        VerifyVisualWriteAccess();
        if (!ReplaceResource(ref field, value))
        {
            return;
        }

        InvalidateVisualBoundsResource();
    }

    /// <summary>Replaces subscriptions and a resource field without publishing an intermediate state.</summary>
    /// <typeparam name="T">The freezable rendering resource type.</typeparam>
    /// <param name="field">The currently retained resource field.</param>
    /// <param name="value">The replacement resource to retain.</param>
    /// <returns>Whether the reference identity changed.</returns>
    private bool ReplaceResource<T>(ref T? field, T? value)
        where T : Freezable
    {
        if (ReferenceEquals(field, value))
        {
            return false;
        }

        value?.VerifyAccess();
        if (value is { IsFrozen: false })
        {
            value.Changed += ResourceChanged;
        }

        var previous = field;
        field = value;
        if (previous is not { IsFrozen: false })
        {
            return true;
        }

        previous.Changed -= _resourceChanged;
        return true;
    }
}
