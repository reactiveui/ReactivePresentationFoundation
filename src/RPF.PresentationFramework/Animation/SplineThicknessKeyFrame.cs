// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a thickness value using a spline curve.</summary>
public class SplineThicknessKeyFrame : ThicknessKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineThicknessKeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>Initializes a new instance of the <see cref="SplineThicknessKeyFrame"/> class.</summary>
    public SplineThicknessKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineThicknessKeyFrame(Thickness value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineThicknessKeyFrame(Thickness value, KeyTime keyTime, KeySpline keySpline)
        : base(value, keyTime)
    {
        ArgumentNullException.ThrowIfNull(keySpline);
        KeySpline = keySpline;
    }

    /// <summary>Gets or sets the interpolation curve.</summary>
    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetValue(KeySplineProperty, value);
        }
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SplineThicknessKeyFrame();

    /// <inheritdoc/>
    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        if (keyFrameProgress.CompareTo(1D) == 0)
        {
            return Value;
        }

        var progress = KeySpline.GetSplineProgress(keyFrameProgress);
        return new(
            baseValue.Left + ((Value.Left - baseValue.Left) * progress),
            baseValue.Top + ((Value.Top - baseValue.Top) * progress),
            baseValue.Right + ((Value.Right - baseValue.Right) * progress),
            baseValue.Bottom + ((Value.Bottom - baseValue.Bottom) * progress));
    }

    /// <summary>Creates the shared frozen metadata spline.</summary>
    /// <returns>The default prototype.</returns>
    private static KeySpline CreateDefaultSpline()
    {
        var spline = new KeySpline();
        spline.Freeze();
        return spline;
    }
}
