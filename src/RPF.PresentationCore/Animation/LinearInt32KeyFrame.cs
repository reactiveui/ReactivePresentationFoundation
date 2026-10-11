// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a int using a linear curve.</summary>
public class LinearInt32KeyFrame : Int32KeyFrame
{
    /// <summary>The half-unit adjustment before truncating displacement.</summary>
    private const double Half = 0.5D;

    /// <summary>Initializes a new instance of the <see cref="LinearInt32KeyFrame"/> class.</summary>
    public LinearInt32KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public LinearInt32KeyFrame(int value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="LinearInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public LinearInt32KeyFrame(int value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new LinearInt32KeyFrame();

    /// <inheritdoc/>
    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        if (keyFrameProgress.CompareTo(1D) == 0)
        {
            return Value;
        }

        double addend = Value - baseValue;
        addend *= keyFrameProgress;
        addend += addend > 0D ? Half : -Half;
        return baseValue + (int)addend;
    }
}
