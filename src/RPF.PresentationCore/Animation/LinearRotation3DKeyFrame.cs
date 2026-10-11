// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a three-dimensional rotation using a linear curve.</summary>
public class LinearRotation3DKeyFrame : Rotation3DKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearRotation3DKeyFrame"/> class.</summary>
    public LinearRotation3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearRotation3DKeyFrame();

    /// <inheritdoc/>
    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new QuaternionRotation3D(Quaternion.Slerp(baseValue.InternalQuaternion, Value.InternalQuaternion, keyFrameProgress));
    }
}
