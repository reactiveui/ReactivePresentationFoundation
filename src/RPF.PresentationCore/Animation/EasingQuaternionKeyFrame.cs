// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media.Media3D;

namespace System.Windows.Media.Animation;

/// <summary>Interpolates a quaternion using an easing curve.</summary>
public class EasingQuaternionKeyFrame : QuaternionKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingQuaternionKeyFrame),
        new((object?)null));

    /// <summary>Identifies whether interpolation follows the shortest arc.</summary>
    public static readonly DependencyProperty UseShortestPathProperty = DependencyProperty.Register(nameof(UseShortestPath), typeof(bool), typeof(EasingQuaternionKeyFrame), new(true));

    /// <summary>Initializes a new instance of the <see cref="EasingQuaternionKeyFrame"/> class.</summary>
    public EasingQuaternionKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingQuaternionKeyFrame(Quaternion value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingQuaternionKeyFrame(Quaternion value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingQuaternionKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingQuaternionKeyFrame(Quaternion value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets whether interpolation follows the shortest arc.</summary>
    public bool UseShortestPath
    {
        get => (bool)GetValue(UseShortestPathProperty)!;
        set => SetValue(UseShortestPathProperty, value);
    }

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingQuaternionKeyFrame();

    /// <inheritdoc/>
    protected override Quaternion InterpolateValueCore(Quaternion baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : Quaternion.Slerp(baseValue, Value, keyFrameProgress, UseShortestPath);
    }
}
