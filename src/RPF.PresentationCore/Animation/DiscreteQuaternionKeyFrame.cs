// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a quaternion using a discrete curve.</summary>
public class DiscreteQuaternionKeyFrame : QuaternionKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteQuaternionKeyFrame"/> class.</summary>
    public DiscreteQuaternionKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteQuaternionKeyFrame();

    /// <inheritdoc/>
    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
