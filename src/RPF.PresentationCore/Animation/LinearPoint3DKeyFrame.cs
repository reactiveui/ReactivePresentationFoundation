// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a point using a linear curve.</summary>
public class LinearPoint3DKeyFrame : Point3DKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearPoint3DKeyFrame"/> class.</summary>
    public LinearPoint3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearPoint3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearPoint3DKeyFrame(Point3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearPoint3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearPoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearPoint3DKeyFrame();

    /// <inheritdoc/>
    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new(baseValue.X + ((Value.X - baseValue.X) * keyFrameProgress), baseValue.Y + ((Value.Y - baseValue.Y) * keyFrameProgress), baseValue.Z + ((Value.Z - baseValue.Z) * keyFrameProgress));
    }
}
