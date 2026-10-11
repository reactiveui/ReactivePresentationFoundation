// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a byte using a discrete curve.</summary>
public class DiscreteByteKeyFrame : ByteKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteByteKeyFrame"/> class.</summary>
    public DiscreteByteKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteByteKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteByteKeyFrame(byte value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteByteKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteByteKeyFrame(byte value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteByteKeyFrame();

    /// <inheritdoc/>
    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
