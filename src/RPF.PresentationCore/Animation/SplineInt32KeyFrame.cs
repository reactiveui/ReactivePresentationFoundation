// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a int using a spline curve.</summary>
public class SplineInt32KeyFrame : Int32KeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineInt32KeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>The half-unit adjustment before truncating displacement.</summary>
    private const double Half = 0.5D;

    /// <summary>Initializes a new instance of the <see cref="SplineInt32KeyFrame"/> class.</summary>
    public SplineInt32KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineInt32KeyFrame(int value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineInt32KeyFrame(int value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineInt32KeyFrame(int value, KeyTime keyTime, KeySpline keySpline)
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
    protected override Freezable CreateInstanceCore() => new SplineInt32KeyFrame();

    /// <inheritdoc/>
    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        if (keyFrameProgress.CompareTo(1D) == 0)
        {
            return Value;
        }

        double addend = Value - baseValue;
        addend *= KeySpline.GetSplineProgress(keyFrameProgress);
        addend += addend > 0D ? Half : -Half;
        return baseValue + (int)addend;
    }

    /// <summary>Creates the shared frozen metadata spline.</summary>
    /// <returns>The default prototype.</returns>
    private static KeySpline CreateDefaultSpline()
    {
        KeySpline spline = new();
        spline.Freeze();
        return spline;
    }
}
