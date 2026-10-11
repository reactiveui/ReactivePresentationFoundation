// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Adds a bevel to a bitmap. Bitmap effects are retired, so the bevel is recorded but not applied.</summary>
public sealed class BevelBitmapEffect : BitmapEffect
{
    /// <summary>Identifies the BevelWidth dependency property.</summary>
    public static readonly DependencyProperty BevelWidthProperty = DependencyProperty.Register(
        nameof(BevelWidth),
        typeof(double),
        typeof(BevelBitmapEffect),
        new(DefaultBevelWidth));

    /// <summary>Identifies the EdgeProfile dependency property.</summary>
    public static readonly DependencyProperty EdgeProfileProperty = DependencyProperty.Register(
        nameof(EdgeProfile),
        typeof(EdgeProfile),
        typeof(BevelBitmapEffect),
        new(EdgeProfile.Linear));

    /// <summary>Identifies the LightAngle dependency property.</summary>
    public static readonly DependencyProperty LightAngleProperty = DependencyProperty.Register(
        nameof(LightAngle),
        typeof(double),
        typeof(BevelBitmapEffect),
        new(DefaultLightAngle));

    /// <summary>Identifies the Relief dependency property.</summary>
    public static readonly DependencyProperty ReliefProperty = DependencyProperty.Register(
        nameof(Relief),
        typeof(double),
        typeof(BevelBitmapEffect),
        new(DefaultRelief));

    /// <summary>Identifies the Smoothness dependency property.</summary>
    public static readonly DependencyProperty SmoothnessProperty = DependencyProperty.Register(
        nameof(Smoothness),
        typeof(double),
        typeof(BevelBitmapEffect),
        new(DefaultSmoothness));

    /// <summary>The bevel width used when none is set.</summary>
    private const double DefaultBevelWidth = 2;

    /// <summary>The light angle, in degrees, used when none is set.</summary>
    private const double DefaultLightAngle = 315;

    /// <summary>The relief used when none is set.</summary>
    private const double DefaultRelief = 0.3;

    /// <summary>The smoothness used when none is set.</summary>
    private const double DefaultSmoothness = 0.2;

    /// <summary>Gets or sets the width of the bevel.</summary>
    public double BevelWidth
    {
        get => (double)GetValue(BevelWidthProperty);
        set => SetValue(BevelWidthProperty, value);
    }

    /// <summary>Gets or sets the profile of the bevel edge.</summary>
    public EdgeProfile EdgeProfile
    {
        get => (EdgeProfile)GetValue(EdgeProfileProperty);
        set => SetValue(EdgeProfileProperty, value);
    }

    /// <summary>Gets or sets the angle of the light, in degrees.</summary>
    public double LightAngle
    {
        get => (double)GetValue(LightAngleProperty);
        set => SetValue(LightAngleProperty, value);
    }

    /// <summary>Gets or sets the relief of the bevel.</summary>
    public double Relief
    {
        get => (double)GetValue(ReliefProperty);
        set => SetValue(ReliefProperty, value);
    }

    /// <summary>Gets or sets the smoothness of the bevel.</summary>
    public double Smoothness
    {
        get => (double)GetValue(SmoothnessProperty);
        set => SetValue(SmoothnessProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new BevelBitmapEffect Clone() => (BevelBitmapEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new BevelBitmapEffect CloneCurrentValue() => (BevelBitmapEffect)base.CloneCurrentValue();

    /// <summary>Creates a new bevel effect for the freezable infrastructure.</summary>
    /// <returns>A new bevel effect.</returns>
    protected override Freezable CreateInstanceCore() => new BevelBitmapEffect();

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
