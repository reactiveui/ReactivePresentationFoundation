// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a color using a linear curve.</summary>
public class LinearColorKeyFrame : ColorKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearColorKeyFrame"/> class.</summary>
    public LinearColorKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearColorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearColorKeyFrame(Color value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearColorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearColorKeyFrame(Color value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearColorKeyFrame();

    /// <inheritdoc/>
    protected override Color InterpolateValueCore(Color baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : baseValue + ((Value - baseValue) * (float)keyFrameProgress);
    }
}
