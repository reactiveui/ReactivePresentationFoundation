// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a long using a easing curve.</summary>
public class EasingInt64KeyFrame : Int64KeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingInt64KeyFrame),
        new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="EasingInt64KeyFrame"/> class.</summary>
    public EasingInt64KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt64KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingInt64KeyFrame(long value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt64KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingInt64KeyFrame(long value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt64KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingInt64KeyFrame(long value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingInt64KeyFrame();

    /// <inheritdoc/>
    protected override long InterpolateValueCore(long baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
        return Int64AnimationOperations.Interpolate(baseValue, Value, keyFrameProgress);
    }
}
