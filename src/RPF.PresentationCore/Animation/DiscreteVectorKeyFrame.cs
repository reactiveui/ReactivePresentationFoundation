// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a vector using a discrete curve.</summary>
public class DiscreteVectorKeyFrame : VectorKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteVectorKeyFrame"/> class.</summary>
    public DiscreteVectorKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteVectorKeyFrame(Vector value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteVectorKeyFrame(Vector value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteVectorKeyFrame();

    /// <inheritdoc/>
    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
