// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a point using a discrete curve.</summary>
public class DiscretePointKeyFrame : PointKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscretePointKeyFrame"/> class.</summary>
    public DiscretePointKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscretePointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscretePointKeyFrame(Point value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscretePointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscretePointKeyFrame(Point value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscretePointKeyFrame();

    /// <inheritdoc/>
    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
