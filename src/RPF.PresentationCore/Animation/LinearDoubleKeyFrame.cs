// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a double using a linear curve.</summary>
public class LinearDoubleKeyFrame : DoubleKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearDoubleKeyFrame"/> class.</summary>
    public LinearDoubleKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearDoubleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearDoubleKeyFrame(double value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearDoubleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearDoubleKeyFrame(double value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearDoubleKeyFrame();

    /// <inheritdoc/>
    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0 ? Value : baseValue + ((Value - baseValue) * keyFrameProgress);
    }
}
