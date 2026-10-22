// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a decimal using a spline curve.</summary>
public class SplineDecimalKeyFrame : DecimalKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineDecimalKeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>Initializes a new instance of the <see cref="SplineDecimalKeyFrame"/> class.</summary>
    public SplineDecimalKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineDecimalKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineDecimalKeyFrame(decimal value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineDecimalKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineDecimalKeyFrame(decimal value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineDecimalKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineDecimalKeyFrame(decimal value, KeyTime keyTime, KeySpline keySpline)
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
    protected override Freezable CreateInstanceCore() => new SplineDecimalKeyFrame();

    /// <inheritdoc/>
    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0 ? Value : baseValue + ((Value - baseValue) * (decimal)KeySpline.GetSplineProgress(keyFrameProgress));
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
