// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Animation;

/// <summary>Defines a point value at a specified animation time.</summary>
public abstract class PointKeyFrame : Freezable, IKeyFrame
{
    /// <summary>Identifies the key time dependency property.</summary>
    public static readonly DependencyProperty KeyTimeProperty = DependencyProperty.Register(
        nameof(KeyTime),
        typeof(KeyTime),
        typeof(PointKeyFrame),
        new(KeyTime.Uniform));

    /// <summary>Identifies the target value dependency property.</summary>
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value),
        typeof(Point),
        typeof(PointKeyFrame),
        new(default(Point)));

    /// <summary>Initializes a new instance of the <see cref="PointKeyFrame"/> class.</summary>
    protected PointKeyFrame()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    protected PointKeyFrame(Point value) => Value = value;

    /// <summary>Initializes a new instance of the <see cref="PointKeyFrame"/> class.</summary>
    /// <param name="value">The target value.</param>
    /// <param name="keyTime">The target time.</param>
    protected PointKeyFrame(Point value, KeyTime keyTime)
        : this(value) => KeyTime = keyTime;

    /// <summary>Gets or sets the target time.</summary>
    public KeyTime KeyTime
    {
        get => (KeyTime)GetValue(KeyTimeProperty);
        set => SetValue(KeyTimeProperty, value);
    }

    /// <summary>Gets or sets the target value.</summary>
    public Point Value
    {
        get => (Point)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    object IKeyFrame.Value
    {
        get => Value;
        set => Value = (Point)value;
    }

    /// <summary>Interpolates from a base value to the target value.</summary>
    /// <param name="baseValue">The starting value.</param>
    /// <param name="keyFrameProgress">The normalized progress.</param>
    /// <returns>The interpolated value.</returns>
    public Point InterpolateValue(Point baseValue, double keyFrameProgress)
    {
        ReadPreamble();
        if (keyFrameProgress < 0D || keyFrameProgress > 1D)
        {
            throw new ArgumentOutOfRangeException(nameof(keyFrameProgress));
        }

        return InterpolateValueCore(baseValue, keyFrameProgress);
    }

    /// <summary>Interpolates the value using the key frame's curve.</summary>
    /// <param name="baseValue">The starting value.</param>
    /// <param name="keyFrameProgress">The normalized progress.</param>
    /// <returns>The interpolated value.</returns>
    protected abstract Point InterpolateValueCore(Point baseValue, double keyFrameProgress);
}
