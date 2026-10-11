// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Translates three-dimensional coordinates.</summary>
public sealed class TranslateTransform3D : AffineTransform3D
{
    /// <summary>Identifies the OffsetX dependency property.</summary>
    public static readonly DependencyProperty OffsetXProperty = DependencyProperty.Register(
        nameof(OffsetX),
        typeof(double),
        typeof(TranslateTransform3D),
        new(0.0));

    /// <summary>Identifies the OffsetY dependency property.</summary>
    public static readonly DependencyProperty OffsetYProperty = DependencyProperty.Register(
        nameof(OffsetY),
        typeof(double),
        typeof(TranslateTransform3D),
        new(0.0));

    /// <summary>Identifies the OffsetZ dependency property.</summary>
    public static readonly DependencyProperty OffsetZProperty = DependencyProperty.Register(
        nameof(OffsetZ),
        typeof(double),
        typeof(TranslateTransform3D),
        new(0.0));

    /// <summary>Initializes a new instance of the <see cref="TranslateTransform3D"/> class.</summary>
    public TranslateTransform3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="TranslateTransform3D"/> class.</summary>
    /// <param name="offsetX">The offset x value.</param>
    /// <param name="offsetY">The offset y value.</param>
    /// <param name="offsetZ">The offset z value.</param>
    public TranslateTransform3D(double offsetX, double offsetY, double offsetZ)
    {
        OffsetX = offsetX;
        OffsetY = offsetY;
        OffsetZ = offsetZ;
    }

    /// <summary>Initializes a new instance of the <see cref="TranslateTransform3D"/> class.</summary>
    /// <param name="offset">The translation vector.</param>
    public TranslateTransform3D(Vector3D offset)
        : this(offset.X, offset.Y, offset.Z)
    {
    }

    /// <summary>Gets or sets the OffsetX value.</summary>
    public double OffsetX
    {
        get => (double)GetValue(OffsetXProperty)!;
        set => SetValue(OffsetXProperty, value);
    }

    /// <summary>Gets or sets the OffsetY value.</summary>
    public double OffsetY
    {
        get => (double)GetValue(OffsetYProperty)!;
        set => SetValue(OffsetYProperty, value);
    }

    /// <summary>Gets or sets the OffsetZ value.</summary>
    public double OffsetZ
    {
        get => (double)GetValue(OffsetZProperty)!;
        set => SetValue(OffsetZProperty, value);
    }

    /// <inheritdoc/>
    public override Matrix3D Value
    {
        get
        {
            var matrix = Matrix3D.Identity;
            matrix.Translate(new(OffsetX, OffsetY, OffsetZ));
            return matrix;
        }
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new TranslateTransform3D Clone() => (TranslateTransform3D)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new TranslateTransform3D CloneCurrentValue() => (TranslateTransform3D)base.CloneCurrentValue();

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new TranslateTransform3D();
}
