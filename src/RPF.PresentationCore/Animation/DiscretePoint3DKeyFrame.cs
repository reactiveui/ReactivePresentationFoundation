// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a point using a discrete curve.</summary>
public class DiscretePoint3DKeyFrame : Point3DKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscretePoint3DKeyFrame"/> class.</summary>
    public DiscretePoint3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscretePoint3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscretePoint3DKeyFrame(Point3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscretePoint3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscretePoint3DKeyFrame(Point3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscretePoint3DKeyFrame();

    /// <inheritdoc/>
    protected override Point3D InterpolateValueCore(Point3D baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
