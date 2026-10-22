// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a long using a linear curve.</summary>
public class LinearInt64KeyFrame : Int64KeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearInt64KeyFrame"/> class.</summary>
    public LinearInt64KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearInt64KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearInt64KeyFrame(long value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearInt64KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearInt64KeyFrame(long value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearInt64KeyFrame();

    /// <inheritdoc/>
    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        return Int64AnimationOperations.Interpolate(baseValue, Value, keyFrameProgress);
    }
}
