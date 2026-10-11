// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Adds a shadow behind a bitmap. Bitmap effects are retired, so the shadow is recorded but not applied.</summary>
public sealed class DropShadowBitmapEffect : BitmapEffect
{
    /// <summary>Identifies the Color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(DropShadowBitmapEffect),
        new(Colors.Black));

    /// <summary>Identifies the Direction dependency property.</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(double),
        typeof(DropShadowBitmapEffect),
        new(DefaultDirection));

    /// <summary>Identifies the Noise dependency property.</summary>
    public static readonly DependencyProperty NoiseProperty = DependencyProperty.Register(
        nameof(Noise),
        typeof(double),
        typeof(DropShadowBitmapEffect),
        new(DefaultNoise));

    /// <summary>Identifies the Opacity dependency property.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(DropShadowBitmapEffect),
        new(DefaultOpacity));

    /// <summary>Identifies the ShadowDepth dependency property.</summary>
    public static readonly DependencyProperty ShadowDepthProperty = DependencyProperty.Register(
        nameof(ShadowDepth),
        typeof(double),
        typeof(DropShadowBitmapEffect),
        new(DefaultShadowDepth));

    /// <summary>Identifies the Softness dependency property.</summary>
    public static readonly DependencyProperty SoftnessProperty = DependencyProperty.Register(
        nameof(Softness),
        typeof(double),
        typeof(DropShadowBitmapEffect),
        new(DefaultSoftness));

    /// <summary>The direction of the shadow, in degrees, used when none is set.</summary>
    private const double DefaultDirection = 315;

    /// <summary>The noise used when none is set.</summary>
    private const double DefaultNoise = 0;

    /// <summary>The opacity used when none is set.</summary>
    private const double DefaultOpacity = 1;

    /// <summary>The shadow depth used when none is set.</summary>
    private const double DefaultShadowDepth = 5;

    /// <summary>The softness used when none is set.</summary>
    private const double DefaultSoftness = 0.5;

    /// <summary>Gets or sets the colour of the shadow.</summary>
    public Color Color
    {
        get => (Color)GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>Gets or sets the direction of the shadow, in degrees.</summary>
    public double Direction
    {
        get => (double)GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>Gets or sets the noise of the shadow.</summary>
    public double Noise
    {
        get => (double)GetValue(NoiseProperty);
        set => SetValue(NoiseProperty, value);
    }

    /// <summary>Gets or sets the opacity of the shadow.</summary>
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    /// <summary>Gets or sets the distance between the bitmap and the shadow.</summary>
    public double ShadowDepth
    {
        get => (double)GetValue(ShadowDepthProperty);
        set => SetValue(ShadowDepthProperty, value);
    }

    /// <summary>Gets or sets the softness of the shadow edge.</summary>
    public double Softness
    {
        get => (double)GetValue(SoftnessProperty);
        set => SetValue(SoftnessProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new DropShadowBitmapEffect Clone() => (DropShadowBitmapEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new DropShadowBitmapEffect CloneCurrentValue() => (DropShadowBitmapEffect)base.CloneCurrentValue();

    /// <summary>Creates a new drop shadow effect for the freezable infrastructure.</summary>
    /// <returns>A new drop shadow effect.</returns>
    protected override Freezable CreateInstanceCore() => new DropShadowBitmapEffect();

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
