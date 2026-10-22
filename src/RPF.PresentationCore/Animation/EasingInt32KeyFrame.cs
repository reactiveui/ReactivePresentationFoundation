// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Interpolates a int using a easing curve.</summary>
public class EasingInt32KeyFrame : Int32KeyFrame
{
    /// <summary>Identifies the interpolation curve dependency property.</summary>
    public static readonly DependencyProperty EasingFunctionProperty = DependencyProperty.Register(
        nameof(EasingFunction),
        typeof(IEasingFunction),
        typeof(EasingInt32KeyFrame),
        new((object?)null));

    /// <summary>The half-unit adjustment before truncating displacement.</summary>
    private const double Half = 0.5D;

    /// <summary>Initializes a new instance of the <see cref="EasingInt32KeyFrame"/> class.</summary>
    public EasingInt32KeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    public EasingInt32KeyFrame(int value)
        : base(value)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    public EasingInt32KeyFrame(int value, KeyTime keyTime)
        : base(value, keyTime)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="EasingInt32KeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    /// <param name="easingFunction">The interpolation curve.</param>
    public EasingInt32KeyFrame(int value, KeyTime keyTime, IEasingFunction? easingFunction)
        : base(value, keyTime) => EasingFunction = easingFunction;

    /// <summary>Gets or sets the interpolation curve.</summary>
    public IEasingFunction? EasingFunction
    {
        get => (IEasingFunction?)GetValue(EasingFunctionProperty);
        set => SetValue(EasingFunctionProperty, value);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new EasingInt32KeyFrame();

    /// <inheritdoc/>
    protected override int InterpolateValueCore(int baseValue, double keyFrameProgress)
    {
        keyFrameProgress = EasingFunction?.Ease(keyFrameProgress) ?? keyFrameProgress;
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
