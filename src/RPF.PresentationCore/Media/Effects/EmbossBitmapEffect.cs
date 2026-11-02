// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Embosses a bitmap. Bitmap effects are retired, so the emboss is recorded but not applied.</summary>
public sealed class EmbossBitmapEffect : BitmapEffect
{
    /// <summary>Identifies the LightAngle dependency property.</summary>
    public static readonly DependencyProperty LightAngleProperty = DependencyProperty.Register(
        nameof(LightAngle),
        typeof(double),
        typeof(EmbossBitmapEffect),
        new(DefaultLightAngle));

    /// <summary>Identifies the Relief dependency property.</summary>
    public static readonly DependencyProperty ReliefProperty = DependencyProperty.Register(
        nameof(Relief),
        typeof(double),
        typeof(EmbossBitmapEffect),
        new(DefaultRelief));

    /// <summary>The light angle, in degrees, used when none is set.</summary>
    private const double DefaultLightAngle = 315;

    /// <summary>The relief used when none is set.</summary>
    private const double DefaultRelief = 0.3;

    /// <summary>Gets or sets the angle of the light, in degrees.</summary>
    public double LightAngle
    {
        get => (double)GetValue(LightAngleProperty);
        set => SetValue(LightAngleProperty, value);
    }

    /// <summary>Gets or sets the relief of the emboss.</summary>
    public double Relief
    {
        get => (double)GetValue(ReliefProperty);
        set => SetValue(ReliefProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new EmbossBitmapEffect Clone() => (EmbossBitmapEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new EmbossBitmapEffect CloneCurrentValue() => (EmbossBitmapEffect)base.CloneCurrentValue();

    /// <summary>Creates a new emboss effect for the freezable infrastructure.</summary>
    /// <returns>A new emboss effect.</returns>
    protected override Freezable CreateInstanceCore() => new EmbossBitmapEffect();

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
