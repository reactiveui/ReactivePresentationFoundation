// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations
using System.Windows.Media.Animation;

namespace System.Windows.Media;

/// <summary>Describes resources applied to a range of text positions.</summary>
[Localizability(LocalizationCategory.None, Readability = Readability.Unreadable)]
public sealed class TextEffect : Animatable
{
    /// <summary>Identifies the Clip dependency property.</summary>
    public static readonly DependencyProperty ClipProperty = DependencyProperty.Register(nameof(Clip), typeof(Geometry), typeof(TextEffect), new((object)null));

    /// <summary>Identifies the Foreground dependency property.</summary>
    public static readonly DependencyProperty ForegroundProperty = DependencyProperty.Register(nameof(Foreground), typeof(Brush), typeof(TextEffect), new((object)null));

    /// <summary>Identifies the PositionCount dependency property.</summary>
    public static readonly DependencyProperty PositionCountProperty = DependencyProperty.Register(
        nameof(PositionCount),
        typeof(int),
        typeof(TextEffect),
        new(0),
        static value => value is int count && count >= 0);

    /// <summary>Identifies the PositionStart dependency property.</summary>
    public static readonly DependencyProperty PositionStartProperty = DependencyProperty.Register(
        nameof(PositionStart),
        typeof(int),
        typeof(TextEffect),
        new(0),
        static value => value is int start && start >= 0);

    /// <summary>Identifies the Transform dependency property.</summary>
    public static readonly DependencyProperty TransformProperty = DependencyProperty.Register(nameof(Transform), typeof(Transform), typeof(TextEffect), new((object)null));

    /// <summary>Initializes a new instance of the <see cref="TextEffect"/> class.</summary>
    public TextEffect()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TextEffect"/> class with resources and a text range.</summary>
    /// <param name="transform">The optional text transform.</param>
    /// <param name="foreground">The optional foreground brush.</param>
    /// <param name="clip">The optional clipping geometry.</param>
    /// <param name="positionStart">The nonnegative starting text position.</param>
    /// <param name="positionCount">The nonnegative number of text positions.</param>
    public TextEffect(Transform transform, Brush foreground, Geometry clip, int positionStart, int positionCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(positionCount);
        Transform = transform;
        Foreground = foreground;
        Clip = clip;
        PositionStart = positionStart;
        PositionCount = positionCount;
    }

    /// <summary>Gets or sets the optional clipping geometry.</summary>
    public Geometry Clip
    {
        get => (Geometry)GetValue(ClipProperty);
        set => SetValue(ClipProperty, value);
    }

    /// <summary>Gets or sets the optional foreground brush.</summary>
    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    /// <summary>Gets or sets the nonnegative number of text positions.</summary>
    public int PositionCount
    {
        get => (int)GetValue(PositionCountProperty)!;
        set => SetValue(PositionCountProperty, value);
    }

    /// <summary>Gets or sets the nonnegative starting text position.</summary>
    public int PositionStart
    {
        get => (int)GetValue(PositionStartProperty)!;
        set => SetValue(PositionStartProperty, value);
    }

    /// <summary>Gets or sets the optional text transform.</summary>
    public Transform Transform
    {
        get => (Transform)GetValue(TransformProperty);
        set => SetValue(TransformProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new TextEffect Clone() => (TextEffect)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TextEffect CloneCurrentValue() => (TextEffect)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TextEffect();
}

#nullable restore annotations
