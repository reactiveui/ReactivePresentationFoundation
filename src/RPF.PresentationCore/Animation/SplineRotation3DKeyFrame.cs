// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a three-dimensional rotation using a spline curve.</summary>
public class SplineRotation3DKeyFrame : Rotation3DKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty KeySplineProperty = DependencyProperty.Register(
        nameof(KeySpline),
        typeof(KeySpline),
        typeof(SplineRotation3DKeyFrame),
        new(CreateDefaultSpline()));

    /// <summary>Initializes a new instance of the <see cref="SplineRotation3DKeyFrame"/> class.</summary>
    public SplineRotation3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public SplineRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public SplineRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplineRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="keySpline">The interpolation curve.</param>
    public SplineRotation3DKeyFrame(Rotation3D value, KeyTime keyTime, KeySpline keySpline)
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
    protected override Freezable CreateInstanceCore() => new SplineRotation3DKeyFrame();

    /// <inheritdoc/>
    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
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
        return new QuaternionRotation3D(Quaternion.Slerp(baseValue.InternalQuaternion, Value.InternalQuaternion, progress));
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
