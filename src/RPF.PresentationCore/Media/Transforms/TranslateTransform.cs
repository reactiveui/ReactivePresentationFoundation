// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Moves points by a horizontal and a vertical offset.</summary>
public sealed class TranslateTransform : Transform
{
    /// <summary>Identifies the X dependency property.</summary>
    public static readonly DependencyProperty XProperty = DependencyProperty.Register(
        nameof(X),
        typeof(double),
        typeof(TranslateTransform),
        new(0D));

    /// <summary>Identifies the Y dependency property.</summary>
    public static readonly DependencyProperty YProperty = DependencyProperty.Register(
        nameof(Y),
        typeof(double),
        typeof(TranslateTransform),
        new(0D));

    /// <summary>Initializes a new instance of the <see cref="TranslateTransform"/> class with no offset.</summary>
    public TranslateTransform()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TranslateTransform"/> class with an offset.</summary>
    /// <param name="offsetX">The horizontal offset.</param>
    /// <param name="offsetY">The vertical offset.</param>
    public TranslateTransform(double offsetX, double offsetY)
    {
        X = offsetX;
        Y = offsetY;
    }

    /// <summary>Gets or sets the horizontal offset.</summary>
    public double X { get => (double)GetValue(XProperty)!; set => SetValue(XProperty, value); }

    /// <summary>Gets or sets the vertical offset.</summary>
    public double Y { get => (double)GetValue(YProperty)!; set => SetValue(YProperty, value); }

    /// <summary>Gets the matrix that represents this translation.</summary>
    public override Matrix Value => new(1, 0, 0, 1, X, Y);

    /// <inheritdoc/>
    internal override bool IsIdentity => X == 0 && Y == 0 && CanFreeze;

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new TranslateTransform Clone() => (TranslateTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new TranslateTransform CloneCurrentValue() => (TranslateTransform)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new TranslateTransform();
}
