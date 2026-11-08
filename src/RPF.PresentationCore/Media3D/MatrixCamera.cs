// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Defines camera view and projection matrices explicitly.</summary>
public sealed class MatrixCamera : Camera
{
    /// <summary>Identifies the ViewMatrix dependency property.</summary>
    public static readonly DependencyProperty ViewMatrixProperty = DependencyProperty.Register(
        nameof(ViewMatrix),
        typeof(Matrix3D),
        typeof(MatrixCamera),
        new(Matrix3D.Identity));

    /// <summary>Identifies the ProjectionMatrix dependency property.</summary>
    public static readonly DependencyProperty ProjectionMatrixProperty = DependencyProperty.Register(
        nameof(ProjectionMatrix),
        typeof(Matrix3D),
        typeof(MatrixCamera),
        new(Matrix3D.Identity));

    /// <summary>Initializes a new instance of the <see cref="MatrixCamera"/> class.</summary>
    public MatrixCamera()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="MatrixCamera"/> class.</summary>
    /// <param name="viewMatrix">The view matrix value.</param>
    /// <param name="projectionMatrix">The projection matrix value.</param>
    public MatrixCamera(Matrix3D viewMatrix, Matrix3D projectionMatrix)
    {
        ViewMatrix = viewMatrix;
        ProjectionMatrix = projectionMatrix;
    }

    /// <summary>Gets or sets the ViewMatrix value.</summary>
    public Matrix3D ViewMatrix
    {
        get => (Matrix3D)GetValue(ViewMatrixProperty)!;
        set => SetValue(ViewMatrixProperty, value);
    }

    /// <summary>Gets or sets the ProjectionMatrix value.</summary>
    public Matrix3D ProjectionMatrix
    {
        get => (Matrix3D)GetValue(ProjectionMatrixProperty)!;
        set => SetValue(ProjectionMatrixProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new MatrixCamera Clone() => (MatrixCamera)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new MatrixCamera CloneCurrentValue() => (MatrixCamera)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override bool TryGetMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        view = ViewMatrix;
        projection = ProjectionMatrix;
        return SceneMath.IsFinite(view) && SceneMath.IsFinite(projection) && ApplyTransform(ref view);
    }

    /// <inheritdoc/>
    internal override void GetCoordinateMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        view = ViewMatrix;
        ApplyCoordinateTransform(ref view);
        projection = ProjectionMatrix;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new MatrixCamera();
}
