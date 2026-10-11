// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Produces successively larger parabolic bounces.</summary>
public class BounceEase : EasingFunctionBase
{
    /// <summary>Identifies the number of bounces.</summary>
    public static readonly DependencyProperty BouncesProperty = DependencyProperty.Register(nameof(Bounces), typeof(int), typeof(BounceEase), new(3));

    /// <summary>Identifies the ratio between successive bounce sizes.</summary>
    public static readonly DependencyProperty BouncinessProperty = DependencyProperty.Register(nameof(Bounciness), typeof(double), typeof(BounceEase), new(2D));

    /// <summary>The MinimumRatio coefficient used to evaluate the curve.</summary>
    private const double MinimumRatio = 1.001;

    /// <summary>The Half coefficient used to evaluate the curve.</summary>
    private const double Half = 0.5;

    /// <summary>Gets or sets the number of bounces.</summary>
    public int Bounces
    {
        get => (int)GetValue(BouncesProperty)!;
        set => SetValue(BouncesProperty, value);
    }

    /// <summary>Gets or sets the ratio between successive bounce sizes.</summary>
    public double Bounciness
    {
        get => (double)GetValue(BouncinessProperty)!;
        set => SetValue(BouncinessProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new BounceEase();

    /// <inheritdoc/>
    protected override double EaseInCore(double normalizedTime)
    {
        var count = Math.Max(0, Bounces);
        var ratio = Bounciness;
        if (ratio <= 1)
        {
            ratio = MinimumRatio;
        }

        // Geometrically increasing intervals end halfway through the final parabola.
        var finalWidth = Math.Pow(ratio, count);
        var duration = ((1 - finalWidth) / (1 - ratio)) + (finalWidth * Half);
        var time = normalizedTime * duration;
        var interval = Math.Floor(Math.Log(1 - (time * (1 - ratio))) / Math.Log(ratio));
        var start = (1 - Math.Pow(ratio, interval)) / (1 - ratio);
        var end = (1 - Math.Pow(ratio, interval + 1)) / (1 - ratio);
        var middle = (start + end) * Half;
        var radius = middle - start;
        var height = Math.Pow(1 / ratio, count - interval);
        var offset = time - middle;
        return height - (height * offset * offset / (radius * radius));
    }
}
