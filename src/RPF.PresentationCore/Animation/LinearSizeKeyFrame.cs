// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a size using a linear curve.</summary>
public class LinearSizeKeyFrame : SizeKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearSizeKeyFrame"/> class.</summary>
    public LinearSizeKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearSizeKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearSizeKeyFrame(Size value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearSizeKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearSizeKeyFrame(Size value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearSizeKeyFrame();

    /// <inheritdoc/>
    protected override Size InterpolateValueCore(Size baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : (Size)((Vector)baseValue + (((Vector)Value - (Vector)baseValue) * keyFrameProgress));
    }
}
