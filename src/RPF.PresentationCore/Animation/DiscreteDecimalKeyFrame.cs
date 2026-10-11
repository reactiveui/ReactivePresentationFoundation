// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a decimal using a discrete curve.</summary>
public class DiscreteDecimalKeyFrame : DecimalKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteDecimalKeyFrame"/> class.</summary>
    public DiscreteDecimalKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteDecimalKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteDecimalKeyFrame(decimal value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteDecimalKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteDecimalKeyFrame(decimal value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteDecimalKeyFrame();

    /// <inheritdoc/>
    protected override decimal InterpolateValueCore(decimal baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
