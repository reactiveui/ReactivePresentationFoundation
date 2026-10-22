// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a vector using an easing curve.</summary>
public class EasingVectorKeyFrame : VectorKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingVectorKeyFrame),
        new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="EasingVectorKeyFrame"/> class.</summary>
    public EasingVectorKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingVectorKeyFrame(Vector value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingVectorKeyFrame(Vector value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingVectorKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingVectorKeyFrame(Vector value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingVectorKeyFrame();

    /// <inheritdoc/>
    protected override Vector InterpolateValueCore(Vector baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Vector(baseValue.X + ((Value.X - baseValue.X) * keyFrameProgress), baseValue.Y + ((Value.Y - baseValue.Y) * keyFrameProgress));
    }
}
