// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable annotations

namespace System.Windows.Media;

/// <summary>Scales points about a center point.</summary>
public sealed class ScaleTransform : Transform
{
    /// <summary>Identifies the CenterX dependency property.</summary>
    public static readonly DependencyProperty CenterXProperty = DependencyProperty.Register(
        nameof(CenterX),
        typeof(double),
        typeof(ScaleTransform),
        new(0D));

    /// <summary>Identifies the CenterY dependency property.</summary>
    public static readonly DependencyProperty CenterYProperty = DependencyProperty.Register(
        nameof(CenterY),
        typeof(double),
        typeof(ScaleTransform),
        new(0D));

    /// <summary>Identifies the ScaleX dependency property.</summary>
    public static readonly DependencyProperty ScaleXProperty = DependencyProperty.Register(
        nameof(ScaleX),
        typeof(double),
        typeof(ScaleTransform),
        new(1D));

    /// <summary>Identifies the ScaleY dependency property.</summary>
    public static readonly DependencyProperty ScaleYProperty = DependencyProperty.Register(
        nameof(ScaleY),
        typeof(double),
        typeof(ScaleTransform),
        new(1D));

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform"/> class with no scaling.</summary>
    public ScaleTransform()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform"/> class with scale factors about the origin.</summary>
    /// <param name="scaleX">The horizontal scale factor.</param>
    /// <param name="scaleY">The vertical scale factor.</param>
    public ScaleTransform(double scaleX, double scaleY)
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
    }

    /// <summary>Initializes a new instance of the <see cref="ScaleTransform"/> class with scale factors about a center.</summary>
    /// <param name="scaleX">The horizontal scale factor.</param>
    /// <param name="scaleY">The vertical scale factor.</param>
    /// <param name="centerX">The horizontal center of scaling.</param>
    /// <param name="centerY">The vertical center of scaling.</param>
    public ScaleTransform(double scaleX, double scaleY, double centerX, double centerY)
    {
        ScaleX = scaleX;
        ScaleY = scaleY;
        CenterX = centerX;
        CenterY = centerY;
    }

    /// <summary>Gets or sets the horizontal center of scaling.</summary>
    public double CenterX { get => (double)GetValue(CenterXProperty)!; set => SetValue(CenterXProperty, value); }

    /// <summary>Gets or sets the vertical center of scaling.</summary>
    public double CenterY { get => (double)GetValue(CenterYProperty)!; set => SetValue(CenterYProperty, value); }

    /// <summary>Gets or sets the horizontal scale factor.</summary>
    public double ScaleX { get => (double)GetValue(ScaleXProperty)!; set => SetValue(ScaleXProperty, value); }

    /// <summary>Gets or sets the vertical scale factor.</summary>
    public double ScaleY { get => (double)GetValue(ScaleYProperty)!; set => SetValue(ScaleYProperty, value); }

    /// <summary>Gets the matrix that represents this scaling.</summary>
    public override Matrix Value
    {
        get
        {
            var matrix = Matrix.Identity;
            matrix.ScaleAt(ScaleX, ScaleY, CenterX, CenterY);
            return matrix;
        }
    }

    /// <inheritdoc/>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Correctness", "SST1473", Justification = "WPF requires exact unit scale identity to preserve nonidentity transforms in serialization.")]
    internal override bool IsIdentity => ScaleX == 1 && ScaleY == 1 && CanFreeze;

    /// <summary>Creates a mutable deep copy of this transformation with base values.</summary>
    /// <returns>The independent copy.</returns>
    public new ScaleTransform Clone() => (ScaleTransform)base.Clone();

    /// <summary>Creates a mutable deep copy of this transformation with current values.</summary>
    /// <returns>The independent copy.</returns>
    public new ScaleTransform CloneCurrentValue() => (ScaleTransform)base.CloneCurrentValue();

    /// <summary>Creates a new empty instance of this transformation.</summary>
    /// <returns>The new instance.</returns>
    protected override Freezable CreateInstanceCore() => new ScaleTransform();
}
