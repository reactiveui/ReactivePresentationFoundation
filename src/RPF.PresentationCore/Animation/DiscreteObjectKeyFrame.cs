// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
namespace System.Windows.Media.Animation;

/// <summary>Interpolates an object using a discrete curve.</summary>
public class DiscreteObjectKeyFrame : ObjectKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteObjectKeyFrame"/> class.</summary>
    public DiscreteObjectKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteObjectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteObjectKeyFrame(object value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteObjectKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteObjectKeyFrame(object value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteObjectKeyFrame();

    /// <inheritdoc/>
    protected override object InterpolateValueCore(object baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
