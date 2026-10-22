// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a three-dimensional rotation using an easing curve.</summary>
public class EasingRotation3DKeyFrame : Rotation3DKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingRotation3DKeyFrame),
        new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="EasingRotation3DKeyFrame"/> class.</summary>
    public EasingRotation3DKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingRotation3DKeyFrame(Rotation3D value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingRotation3DKeyFrame(Rotation3D value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingRotation3DKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingRotation3DKeyFrame(Rotation3D value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingRotation3DKeyFrame();

    /// <inheritdoc/>
    protected override Rotation3D InterpolateValueCore(Rotation3D baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new QuaternionRotation3D(Quaternion.Slerp(baseValue.InternalQuaternion, Value.InternalQuaternion, keyFrameProgress));
    }
}
