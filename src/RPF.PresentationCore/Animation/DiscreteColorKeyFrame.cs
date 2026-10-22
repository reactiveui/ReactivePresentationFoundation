// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a color using a discrete curve.</summary>
public class DiscreteColorKeyFrame : ColorKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteColorKeyFrame"/> class.</summary>
    public DiscreteColorKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteColorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteColorKeyFrame(Color value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteColorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteColorKeyFrame(Color value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteColorKeyFrame();

    /// <inheritdoc/>
    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
