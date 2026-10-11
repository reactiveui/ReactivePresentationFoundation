// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a thickness value using an easing curve.</summary>
public class EasingThicknessKeyFrame : ThicknessKeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingThicknessKeyFrame),
        new((object?)null));

    /// <summary>Initializes a new instance of the <see cref="EasingThicknessKeyFrame"/> class.</summary>
    public EasingThicknessKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingThicknessKeyFrame(Thickness value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingThicknessKeyFrame(Thickness value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingThicknessKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingThicknessKeyFrame(Thickness value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingThicknessKeyFrame();

    /// <inheritdoc/>
    protected override Thickness InterpolateValueCore(Thickness baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
        if (keyFrameProgress.CompareTo(0D) == 0)
        {
            return baseValue;
        }

        return keyFrameProgress.CompareTo(1D) == 0
            ? Value
            : new Thickness(
                baseValue.Left + ((Value.Left - baseValue.Left) * keyFrameProgress),
                baseValue.Top + ((Value.Top - baseValue.Top) * keyFrameProgress),
                baseValue.Right + ((Value.Right - baseValue.Right) * keyFrameProgress),
                baseValue.Bottom + ((Value.Bottom - baseValue.Bottom) * keyFrameProgress));
    }
}
