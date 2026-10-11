// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a rectangle using a spline curve.</summary>
public class SplineRectKeyFrame : RectKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineRectKeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>Initializes a new instance of the <see cref="SplineRectKeyFrame"/> class.</summary>
    public SplineRectKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineRectKeyFrame(Rect value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineRectKeyFrame(Rect value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineRectKeyFrame(Rect value, KeyTime keyTime, KeySpline keySpline)
        : base(value, keyTime)
    {
        ArgumentNullException.ThrowIfNull(keySpline);
        KeySpline = keySpline;
    }

    /// <summary>Gets or sets the interpolation curve.</summary>
    public KeySpline KeySpline
    {
        get => (KeySpline)GetValue(KeySplineProperty);
        set => SetValue(KeySplineProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new SplineRectKeyFrame();

    /// <inheritdoc/>
    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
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
            baseValue.X + ((Value.X - baseValue.X) * progress),
            baseValue.Y + ((Value.Y - baseValue.Y) * progress),
            baseValue.Width + ((Value.Width - baseValue.Width) * progress),
            baseValue.Height + ((Value.Height - baseValue.Height) * progress));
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
