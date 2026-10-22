// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a short using a discrete curve.</summary>
public class DiscreteInt16KeyFrame : Int16KeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteInt16KeyFrame"/> class.</summary>
    public DiscreteInt16KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteInt16KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteInt16KeyFrame(short value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteInt16KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteInt16KeyFrame(short value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteInt16KeyFrame();

    /// <inheritdoc/>
    protected override short InterpolateValueCore(short baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
