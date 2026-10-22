// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a rectangle using a linear curve.</summary>
public class LinearRectKeyFrame : RectKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearRectKeyFrame"/> class.</summary>
    public LinearRectKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearRectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearRectKeyFrame(Rect value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearRectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearRectKeyFrame(Rect value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearRectKeyFrame();

    /// <inheritdoc/>
    protected override Rect InterpolateValueCore(Rect baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Rect(
                baseValue.X + ((Value.X - baseValue.X) * keyFrameProgress),
                baseValue.Y + ((Value.Y - baseValue.Y) * keyFrameProgress),
                baseValue.Width + ((Value.Width - baseValue.Width) * keyFrameProgress),
                baseValue.Height + ((Value.Height - baseValue.Height) * keyFrameProgress));
    }
}
