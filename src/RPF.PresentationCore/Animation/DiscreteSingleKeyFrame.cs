// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a float using a discrete curve.</summary>
public class DiscreteSingleKeyFrame : SingleKeyFrame
{
    /// <summary>Initializes a new instance of the <see cref="DiscreteSingleKeyFrame"/> class.</summary>
    public DiscreteSingleKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteSingleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public DiscreteSingleKeyFrame(float value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="DiscreteSingleKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public DiscreteSingleKeyFrame(float value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new DiscreteSingleKeyFrame();

    /// <inheritdoc/>
    protected override float InterpolateValueCore(float baseValue, double keyFrameProgress) => keyFrameProgress < 1D ? baseValue : Value;
}
