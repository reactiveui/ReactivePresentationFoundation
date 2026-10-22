// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a float using a linear curve.</summary>
public class LinearSingleKeyFrame : SingleKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="LinearSingleKeyFrame"/> class.</summary>
    public LinearSingleKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearSingleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearSingleKeyFrame(float value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearSingleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearSingleKeyFrame(float value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearSingleKeyFrame();

    /// <inheritdoc/>
    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0 ? Value : baseValue + (float)((Value - baseValue) * keyFrameProgress);
    }
}
