// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Blurs a bitmap. Bitmap effects are retired, so the blur is recorded but not applied.</summary>
public sealed class BlurBitmapEffect : BitmapEffect
{
    /// <summary>Identifies the KernelType dependency property.</summary>
    public static readonly DependencyProperty KernelTypeProperty = DependencyProperty.Register(
        nameof(KernelType),
        typeof(KernelType),
        typeof(BlurBitmapEffect),
        new(KernelType.Gaussian));

    /// <summary>Identifies the Radius dependency property.</summary>
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius),
        typeof(double),
        typeof(BlurBitmapEffect),
        new(DefaultRadius));

    /// <summary>The blur radius used when none is set.</summary>
    private const double DefaultRadius = 5;

    /// <summary>Gets or sets the kernel that the blur uses.</summary>
    public KernelType KernelType
    {
        get => (KernelType)GetValue(KernelTypeProperty);
        set => SetValue(KernelTypeProperty, value);
    }

    /// <summary>Gets or sets the blur radius.</summary>
    public double Radius
    {
        get => (double)GetValue(RadiusProperty);
        set => SetValue(RadiusProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new BlurBitmapEffect Clone() => (BlurBitmapEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new BlurBitmapEffect CloneCurrentValue() => (BlurBitmapEffect)base.CloneCurrentValue();

    /// <summary>Creates a new blur effect for the freezable infrastructure.</summary>
    /// <returns>A new blur effect.</returns>
    protected override Freezable CreateInstanceCore() => new BlurBitmapEffect();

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
