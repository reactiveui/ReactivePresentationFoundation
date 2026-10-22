// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a thickness value using a linear curve.</summary>
public class LinearThicknessKeyFrame : ThicknessKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearThicknessKeyFrame"/> class.</summary>
    public LinearThicknessKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearThicknessKeyFrame(Thickness value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearThicknessKeyFrame();

    /// <inheritdoc/>
    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Thickness(
                baseValue.Left + ((Value.Left - baseValue.Left) * keyFrameProgress),
                baseValue.Top + ((Value.Top - baseValue.Top) * keyFrameProgress),
                baseValue.Right + ((Value.Right - baseValue.Right) * keyFrameProgress),
                baseValue.Bottom + ((Value.Bottom - baseValue.Bottom) * keyFrameProgress));
    }
}
