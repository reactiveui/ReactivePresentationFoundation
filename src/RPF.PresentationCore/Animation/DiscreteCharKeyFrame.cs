// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a char using a discrete curve.</summary>
public class DiscreteCharKeyFrame : CharKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteCharKeyFrame"/> class.</summary>
    public DiscreteCharKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteCharKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteCharKeyFrame(char value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteCharKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteCharKeyFrame(char value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteCharKeyFrame();

    /// <inheritdoc/>
    protected override char InterpolateValueCore(char baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
