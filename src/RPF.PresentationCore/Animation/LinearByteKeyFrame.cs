// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a byte using a linear curve.</summary>
public class LinearByteKeyFrame : ByteKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearByteKeyFrame"/> class.</summary>
    public LinearByteKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearByteKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearByteKeyFrame(byte value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearByteKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearByteKeyFrame(byte value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearByteKeyFrame();

    /// <inheritdoc/>
    protected override byte InterpolateValueCore(byte baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0 ? Value : ByteAnimationOperations.Interpolate(baseValue, Value, keyFrameProgress);
    }
}
