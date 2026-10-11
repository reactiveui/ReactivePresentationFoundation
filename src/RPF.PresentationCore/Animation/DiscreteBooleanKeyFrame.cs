// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a bool using a discrete curve.</summary>
public class DiscreteBooleanKeyFrame : BooleanKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteBooleanKeyFrame"/> class.</summary>
    public DiscreteBooleanKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteBooleanKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteBooleanKeyFrame(bool value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteBooleanKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteBooleanKeyFrame(bool value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteBooleanKeyFrame();

    /// <inheritdoc/>
    protected override bool InterpolateValueCore(bool baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
