// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows.Markup;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Groups several bitmap effects. Bitmap effects are retired, so the group is recorded but not applied.</summary>
[ContentProperty("Children")]
public sealed class BitmapEffectGroup : BitmapEffect
{
    /// <summary>Identifies the Children dependency property.</summary>
    public static readonly DependencyProperty ChildrenProperty = DependencyProperty.Register(
        nameof(Children),
        typeof(BitmapEffectCollection),
        typeof(BitmapEffectGroup),
        new(null));

    /// <summary>Initializes a new instance of the <see cref="BitmapEffectGroup"/> class with no effects.</summary>
    public BitmapEffectGroup()
    {
        SetValue(ChildrenProperty, new BitmapEffectCollection());
    }

    /// <summary>Gets or sets the effects in the group.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2305", Justification = "Preserves the WPF public setter of the effect collection.")]
    public BitmapEffectCollection Children
    {
        get => (BitmapEffectCollection)GetValue(ChildrenProperty);
        set => SetValue(ChildrenProperty, value);
    }

    /// <summary>Creates a copy of this group that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new BitmapEffectGroup Clone() => (BitmapEffectGroup)base.Clone();

    /// <summary>Creates a copy of this group that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new BitmapEffectGroup CloneCurrentValue() => (BitmapEffectGroup)base.CloneCurrentValue();

    /// <summary>Creates a new group for the freezable infrastructure.</summary>
    /// <returns>A new group.</returns>
    protected override Freezable CreateInstanceCore() => new BitmapEffectGroup();

    /// <summary>Creates the unmanaged effect. No unmanaged effects run on this platform, so there is none.</summary>
    /// <returns>Always null.</returns>
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2310", Justification = "Overrides the obsolete WPF bitmap effect hook that the canonical API requires.")]
    protected override SafeHandle CreateUnmanagedEffect() => null;

    /// <summary>Pushes the property state to the unmanaged effect. There is no unmanaged effect, so nothing is pushed.</summary>
    /// <param name="unmanagedEffect">The unmanaged effect handle.</param>
    [Obsolete("BitmapEffects are deprecated and no longer function. Consider using Effects where appropriate instead.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2310", Justification = "Overrides the obsolete WPF bitmap effect hook that the canonical API requires.")]
    protected override void UpdateUnmanagedPropertyState(SafeHandle unmanagedEffect)
    {
        _ = unmanagedEffect;
    }
}

#nullable restore annotations
