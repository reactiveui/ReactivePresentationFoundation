// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;

namespace System.Windows.Media.Effects;

#nullable disable annotations

/// <summary>Adds a glow around a bitmap. Bitmap effects are retired, so the glow is recorded but not applied.</summary>
public sealed class OuterGlowBitmapEffect : BitmapEffect
{
    /// <summary>Identifies the GlowColor dependency property.</summary>
    public static readonly DependencyProperty GlowColorProperty = DependencyProperty.Register(
        nameof(GlowColor),
        typeof(Color),
        typeof(OuterGlowBitmapEffect),
        new(Colors.Red));

    /// <summary>Identifies the GlowSize dependency property.</summary>
    public static readonly DependencyProperty GlowSizeProperty = DependencyProperty.Register(
        nameof(GlowSize),
        typeof(double),
        typeof(OuterGlowBitmapEffect),
        new(DefaultGlowSize));

    /// <summary>Identifies the Noise dependency property.</summary>
    public static readonly DependencyProperty NoiseProperty = DependencyProperty.Register(
        nameof(Noise),
        typeof(double),
        typeof(OuterGlowBitmapEffect),
        new(DefaultNoise));

    /// <summary>Identifies the Opacity dependency property.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(OuterGlowBitmapEffect),
        new(DefaultOpacity));

    /// <summary>The glow size used when none is set.</summary>
    private const double DefaultGlowSize = 5;

    /// <summary>The noise used when none is set.</summary>
    private const double DefaultNoise = 0;

    /// <summary>The opacity used when none is set.</summary>
    private const double DefaultOpacity = 1;

    /// <summary>Gets or sets the colour of the glow.</summary>
    public Color GlowColor
    {
        get => (Color)GetValue(GlowColorProperty);
        set => SetValue(GlowColorProperty, value);
    }

    /// <summary>Gets or sets the size of the glow.</summary>
    public double GlowSize
    {
        get => (double)GetValue(GlowSizeProperty);
        set => SetValue(GlowSizeProperty, value);
    }

    /// <summary>Gets or sets the noise of the glow.</summary>
    public double Noise
    {
        get => (double)GetValue(NoiseProperty);
        set => SetValue(NoiseProperty, value);
    }

    /// <summary>Gets or sets the opacity of the glow.</summary>
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new OuterGlowBitmapEffect Clone() => (OuterGlowBitmapEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new OuterGlowBitmapEffect CloneCurrentValue() => (OuterGlowBitmapEffect)base.CloneCurrentValue();

    /// <summary>Creates a new outer glow effect for the freezable infrastructure.</summary>
    /// <returns>A new outer glow effect.</returns>
    protected override Freezable CreateInstanceCore() => new OuterGlowBitmapEffect();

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
