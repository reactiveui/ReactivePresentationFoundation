// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a point using a linear curve.</summary>
public class LinearPointKeyFrame : PointKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearPointKeyFrame"/> class.</summary>
    public LinearPointKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearPointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearPointKeyFrame(Point value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearPointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearPointKeyFrame(Point value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearPointKeyFrame();

    /// <inheritdoc/>
    protected override Point InterpolateValueCore(Point baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Point(baseValue.X + ((Value.X - baseValue.X) * keyFrameProgress), baseValue.Y + ((Value.Y - baseValue.Y) * keyFrameProgress));
    }
}
