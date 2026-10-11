// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a double using a discrete curve.</summary>
public class DiscreteDoubleKeyFrame : DoubleKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteDoubleKeyFrame"/> class.</summary>
    public DiscreteDoubleKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteDoubleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteDoubleKeyFrame(double value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteDoubleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteDoubleKeyFrame(double value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteDoubleKeyFrame();

    /// <inheritdoc/>
    protected override double InterpolateValueCore(double baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
