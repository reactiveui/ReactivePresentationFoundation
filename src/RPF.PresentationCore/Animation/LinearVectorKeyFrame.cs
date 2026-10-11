// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a vector using a linear curve.</summary>
public class LinearVectorKeyFrame : VectorKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearVectorKeyFrame"/> class.</summary>
    public LinearVectorKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearVectorKeyFrame(Vector value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearVectorKeyFrame(Vector value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearVectorKeyFrame();

    /// <inheritdoc/>
    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Vector(baseValue.X + ((Value.X - baseValue.X) * keyFrameProgress), baseValue.Y + ((Value.Y - baseValue.Y) * keyFrameProgress));
    }
}
