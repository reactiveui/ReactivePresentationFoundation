// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a quaternion using a linear curve.</summary>
public class LinearQuaternionKeyFrame : QuaternionKeyFrame
{
    /// <summary>Identifies whether interpolation follows the shortest arc.</summary>
    public static readonly DependencyProperty UseShortestPathProperty = DependencyProperty.Register(nameof(UseShortestPath), typeof(bool), typeof(LinearQuaternionKeyFrame), new(true));

    /// <summary>Initializes a new instance of the <see cref="LinearQuaternionKeyFrame"/> class.</summary>
    public LinearQuaternionKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Gets or sets whether interpolation follows the shortest arc.</summary>
    public bool UseShortestPath
    {
        get => (bool)GetValue(UseShortestPathProperty)!;
        set => SetValue(UseShortestPathProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearQuaternionKeyFrame();

    /// <inheritdoc/>
    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : Quaternion.Slerp(baseValue, Value, keyFrameProgress, UseShortestPath);
    }
}
