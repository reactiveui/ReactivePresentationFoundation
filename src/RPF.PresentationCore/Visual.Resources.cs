// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Media.Effects;

namespace System.Windows.Media;

/// <summary>Retains the rendering resources and hints that a visual shares with its derived types.</summary>
public partial class Visual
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

    /// <summary>Gets or sets the DPI scale applied when this visual is a root.</summary>
    internal DpiScale RootDpi { get; set; } = new(1.0, 1.0);

    /// <summary>Gets the opacity multiplier applied to the subtree.</summary>
    protected internal double VisualOpacity
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set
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

    /// <summary>Gets the bitmap caching policy.</summary>
#nullable disable annotations
    protected internal CacheMode VisualCacheMode
#nullable restore annotations
    {
        get => ReadResource(field)!;
        protected set => SetResource(ref field, value);
    }

    /// <summary>Gets the retired bitmap effect state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 Visual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    protected internal BitmapEffect VisualBitmapEffect
#nullable restore annotations
    {
        get => ReadResource(_bitmapEffect)!;
        protected set => SetBitmapEffect(value);
    }

    /// <summary>Gets the retired bitmap effect input state.</summary>
    [SuppressMessage("Design", "SST2310", Justification = "The pinned WPF v10.0.13 Visual contract requires this obsolete property.")]
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
#nullable disable annotations
    protected internal BitmapEffectInput VisualBitmapEffectInput
#nullable restore annotations
    {
        get => ReadResource(_bitmapEffectInput)!;
        protected set => SetBitmapEffectInput(value);
    }

    /// <summary>Gets the subtree effect.</summary>
#nullable disable annotations
    protected internal Effect VisualEffect
#nullable restore annotations
    {
        get => ReadResource(_effect)!;
        protected set => SetEffect(value);
    }

    /// <summary>Gets the guidelines for horizontal coordinates.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF Visual.VisualXSnappingGuidelines has a protected setter.")]
#nullable disable annotations
    protected internal DoubleCollection VisualXSnappingGuidelines
#nullable restore annotations
    {
        get => ReadResource(field)!;
        protected set => SetResource(ref field, value);
    }

    /// <summary>Gets the guidelines for vertical coordinates.</summary>
    [SuppressMessage("Design", "SST2305", Justification = "WPF Visual.VisualYSnappingGuidelines has a protected setter.")]
#nullable disable annotations
    protected internal DoubleCollection VisualYSnappingGuidelines
#nullable restore annotations
    {
        get => ReadResource(field)!;
        protected set => SetResource(ref field, value);
    }

    /// <summary>Gets the transform applied before the parent offset.</summary>
#nullable disable annotations
    protected internal Transform VisualTransform
#nullable restore annotations
    {
        get => LocalTransform!;
        protected set => LocalTransform = value;
    }

    /// <summary>Gets the clip applied to scrollable content.</summary>
    protected internal Rect? VisualScrollableAreaClip
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set
        {
            VerifyVisualWriteAccess();
            if (field == value)
            {
                return;
            }

            field = value;
            InvalidateVisualBoundsResource();
        }
    }

    /// <summary>Gets the edge rendering mode.</summary>
    protected internal EdgeMode VisualEdgeMode
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetHint(ref field, value);
    }

    /// <summary>Gets the bitmap scaling mode.</summary>
    protected internal BitmapScalingMode VisualBitmapScalingMode
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetHint(ref field, value);
    }

    /// <summary>Gets the ClearType hint.</summary>
    protected internal ClearTypeHint VisualClearTypeHint
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetHint(ref field, value);
    }

    /// <summary>Gets the text hinting mode.</summary>
    protected internal TextHintingMode VisualTextHintingMode
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetHint(ref field, value);
    }

    /// <summary>Gets the text rendering mode.</summary>
    protected internal TextRenderingMode VisualTextRenderingMode
    {
        get
        {
            VerifyAccess();
            return field;
        }

        protected set => SetHint(ref field, value);
    }

    /// <summary>Gets the weak rendering-resource callback after construction.</summary>
    private EventHandler ResourceChanged
    {
        get
        {
            if (_resourceChanged is { } callback)
            {
                return callback;
            }

            var weak = new WeakReference<Visual>(this);
            _resourceChanged = (sender, _) => OnResourceChanged(weak, sender);
            return _resourceChanged;
        }
    }

    /// <summary>Notifies the subtree that the root DPI changed.</summary>
    /// <param name="oldDpi">The previous DPI scale.</param>
    /// <param name="newDpi">The new DPI scale.</param>
    internal void RaiseDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
        OnDpiChanged(oldDpi, newDpi);
        var count = VisualChildrenCount;
        for (var i = 0; i < count; i++)
        {
            GetVisualChild(i)?.RaiseDpiChanged(oldDpi, newDpi);
        }
    }

    /// <summary>Called when the DPI of the owning root changes.</summary>
    /// <param name="oldDpi">The previous DPI scale.</param>
    /// <param name="newDpi">The new DPI scale.</param>
    protected virtual void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
    {
    }

    /// <summary>Reports the canonical failure when legacy and modern effects are mixed.</summary>
    [SuppressMessage("Design", "CA2201", Justification = "Pinned WPF v10.0.13 Visual effect property setters throw System.Exception when legacy and modern effects are mixed.")]
    [SuppressMessage("Design", "SST2409", Justification = "Pinned WPF v10.0.13 Visual effect property setters throw System.Exception when legacy and modern effects are mixed.")]
    private static void ThrowMixedEffects() => throw new Exception("BitmapEffect and Effect cannot be combined on a Visual.");

    /// <summary>Invalidates the weak owner when a retained resource changes.</summary>
    /// <param name="weak">The resource owner's weak reference.</param>
    /// <param name="sender">The changed resource.</param>
    private static void OnResourceChanged(WeakReference<Visual> weak, object? sender)
    {
        if (!weak.TryGetTarget(out var owner))
        {
            return;
        }

        if (sender is Effect or CacheMode or DoubleCollection)
        {
            owner.InvalidateVisualBoundsResource();
        }
        else
        {
            owner.InvalidateVisualResource();
        }
    }

    /// <summary>Stores a rendering hint and invalidates the visual when it changes.</summary>
    /// <typeparam name="T">The hint type.</typeparam>
    /// <param name="field">The retained hint.</param>
    /// <param name="value">The new hint.</param>
    private void SetHint<T>(ref T field, T value)
        where T : struct, Enum
    {
        VerifyVisualWriteAccess();
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        InvalidateVisualResource();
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
