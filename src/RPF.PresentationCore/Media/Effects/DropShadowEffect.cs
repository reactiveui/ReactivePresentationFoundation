// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Media/Effects/DropShadowEffect.cs.
namespace System.Windows.Media.Effects;

/// <summary>Adds a blurred shadow behind the content that the effect is applied to.</summary>
public sealed class DropShadowEffect : Effect
{
    /// <summary>Identifies the BlurRadius dependency property.</summary>
    public static readonly DependencyProperty BlurRadiusProperty = DependencyProperty.Register(
        nameof(BlurRadius),
        typeof(double),
        typeof(DropShadowEffect),
        new(DefaultBlurRadius));

    /// <summary>Identifies the Color dependency property.</summary>
    public static readonly DependencyProperty ColorProperty = DependencyProperty.Register(
        nameof(Color),
        typeof(Color),
        typeof(DropShadowEffect),
        new(Colors.Black));

    /// <summary>Identifies the Direction dependency property.</summary>
    public static readonly DependencyProperty DirectionProperty = DependencyProperty.Register(
        nameof(Direction),
        typeof(double),
        typeof(DropShadowEffect),
        new(DefaultDirection));

    /// <summary>Identifies the Opacity dependency property.</summary>
    public static readonly DependencyProperty OpacityProperty = DependencyProperty.Register(
        nameof(Opacity),
        typeof(double),
        typeof(DropShadowEffect),
        new(DefaultOpacity));

    /// <summary>Identifies the RenderingBias dependency property.</summary>
    public static readonly DependencyProperty RenderingBiasProperty = DependencyProperty.Register(
        nameof(RenderingBias),
        typeof(RenderingBias),
        typeof(DropShadowEffect),
        new(RenderingBias.Performance));

    /// <summary>Identifies the ShadowDepth dependency property.</summary>
    public static readonly DependencyProperty ShadowDepthProperty = DependencyProperty.Register(
        nameof(ShadowDepth),
        typeof(double),
        typeof(DropShadowEffect),
        new(DefaultShadowDepth));

    /// <summary>The blur radius used when none is set.</summary>
    private const double DefaultBlurRadius = 5;

    /// <summary>The direction of the shadow, in degrees, used when none is set.</summary>
    private const double DefaultDirection = 315;

    /// <summary>The opacity used when none is set.</summary>
    private const double DefaultOpacity = 1;

    /// <summary>The shadow depth used when none is set.</summary>
    private const double DefaultShadowDepth = 5;

    /// <summary>The number of degrees in half a turn.</summary>
    private const double HalfTurnDegrees = 180;

    /// <summary>Gets or sets the blur radius of the shadow.</summary>
    public double BlurRadius
    {
        get => (double)GetValue(BlurRadiusProperty);
        set => SetValue(BlurRadiusProperty, value);
    }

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

    /// <summary>Gets or sets the opacity of the shadow.</summary>
    public double Opacity
    {
        get => (double)GetValue(OpacityProperty);
        set => SetValue(OpacityProperty, value);
    }

    /// <summary>Gets or sets whether the shadow favours performance or quality.</summary>
    public RenderingBias RenderingBias
    {
        get => (RenderingBias)GetValue(RenderingBiasProperty);
        set => SetValue(RenderingBiasProperty, value);
    }

    /// <summary>Gets or sets the distance between the content and the shadow.</summary>
    public double ShadowDepth
    {
        get => (double)GetValue(ShadowDepthProperty);
        set => SetValue(ShadowDepthProperty, value);
    }

    /// <summary>Creates a copy of this effect that shares no mutable state with it.</summary>
    /// <returns>The copy.</returns>
    public new DropShadowEffect Clone() => (DropShadowEffect)base.Clone();

    /// <summary>Creates a copy of this effect that carries the current values of its properties.</summary>
    /// <returns>The copy.</returns>
    public new DropShadowEffect CloneCurrentValue() => (DropShadowEffect)base.CloneCurrentValue();

    /// <summary>Gets the content bounds grown by the blur radius and extended towards the shadow.</summary>
    /// <param name="contentBounds">The bounds of the content.</param>
    /// <returns>The bounds that the content and its shadow cover.</returns>
    internal override Rect GetRenderBounds(Rect contentBounds)
    {
        var radius = BlurRadius;
        var direction = Math.PI / HalfTurnDegrees * Direction;
        var offsetX = ShadowDepth * Math.Cos(direction);
        var offsetY = ShadowDepth * Math.Sin(direction);
        var left = contentBounds.Left - radius;
        var top = contentBounds.Top - radius;
        var right = contentBounds.Right + radius;
        var bottom = contentBounds.Bottom + radius;
        if (offsetX >= 0)
        {
            right += offsetX;
        }
        else
        {
            left += offsetX;
        }

        if (offsetY >= 0)
        {
            top -= offsetY;
        }
        else
        {
            bottom -= offsetY;
        }

        return new(new Point(left, top), new Point(right, bottom));
    }

    /// <summary>Creates a new drop shadow effect for the freezable infrastructure.</summary>
    /// <returns>A new drop shadow effect.</returns>
    protected override Freezable CreateInstanceCore() => new DropShadowEffect();
}
