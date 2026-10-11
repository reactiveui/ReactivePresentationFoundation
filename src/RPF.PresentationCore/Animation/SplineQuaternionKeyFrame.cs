// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a quaternion using a spline curve.</summary>
public class SplineQuaternionKeyFrame : QuaternionKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineQuaternionKeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>Identifies whether interpolation follows the shortest arc.</summary>
    public static readonly DependencyProperty UseShortestPathProperty = DependencyProperty.Register(nameof(UseShortestPath), typeof(bool), typeof(SplineQuaternionKeyFrame), new(true));

    /// <summary>Initializes a new instance of the <see cref="SplineQuaternionKeyFrame"/> class.</summary>
    public SplineQuaternionKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineQuaternionKeyFrame(Quaternion value, KeyTime keyTime, KeySpline keySpline)
        : base(value, keyTime)
    {
        ArgumentNullException.ThrowIfNull(keySpline);
        KeySpline = keySpline;
    }

    /// <summary>Gets or sets whether interpolation follows the shortest arc.</summary>
    public bool UseShortestPath
    {
        get => (bool)GetValue(UseShortestPathProperty)!;
        set => SetValue(UseShortestPathProperty, value);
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
    protected override Freezable CreateInstanceCore() => new SplineQuaternionKeyFrame();

    /// <inheritdoc/>
    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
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
        return Quaternion.Slerp(baseValue, Value, progress, UseShortestPath);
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
