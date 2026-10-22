// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a three-dimensional rotation using a discrete curve.</summary>
public class DiscreteRotation3DKeyFrame : Rotation3DKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteRotation3DKeyFrame"/> class.</summary>
    public DiscreteRotation3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteRotation3DKeyFrame();

    /// <inheritdoc/>
    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
