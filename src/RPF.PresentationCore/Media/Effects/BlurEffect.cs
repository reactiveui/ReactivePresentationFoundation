// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Effects;

/// <summary>Blurs the content that the effect is applied to.</summary>
public sealed class BlurEffect : Effect
{
    /// <summary>Identifies the Radius dependency property.</summary>
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.Register(
        nameof(Radius),
        typeof(double),
        typeof(BlurEffect),
        new(DefaultRadius));

    /// <summary>Identifies the KernelType dependency property.</summary>
    public static readonly DependencyProperty KernelTypeProperty = DependencyProperty.Register(
        nameof(KernelType),
        typeof(KernelType),
        typeof(BlurEffect),
        new(KernelType.Gaussian));

    /// <summary>Identifies the RenderingBias dependency property.</summary>
    public static readonly DependencyProperty RenderingBiasProperty = DependencyProperty.Register(
        nameof(RenderingBias),
        typeof(RenderingBias),
        typeof(BlurEffect),
        new(RenderingBias.Performance));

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

    /// <summary>Gets or sets whether the blur favours performance or quality.</summary>
    public RenderingBias RenderingBias
    {
        get => (RenderingBias)GetValue(RenderingBiasProperty);
        set => SetValue(RenderingBiasProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new BlurEffect Clone() => (BlurEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new BlurEffect CloneCurrentValue() => (BlurEffect)base.CloneCurrentValue();

    /// <summary>Gets the content bounds grown by the blur radius.</summary>
    /// <param name="contentBounds">The bounds of the content.</param>
    /// <returns>The bounds that the blurred content covers.</returns>
    internal override Rect GetRenderBounds(Rect contentBounds) => Rect.Inflate(contentBounds, Radius, Radius);

    /// <summary>Creates a new blur effect for the freezable infrastructure.</summary>
    /// <returns>A new blur effect.</returns>
    protected override Freezable CreateInstanceCore() => new BlurEffect();
}
