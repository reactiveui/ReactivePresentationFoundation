// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Projects a scene using a horizontal field of view.</summary>
public sealed class PerspectiveCamera : ProjectionCamera
{
    /// <summary>Identifies the FieldOfView dependency property.</summary>
    public static readonly DependencyProperty FieldOfViewProperty = DependencyProperty.Register(
        nameof(FieldOfView),
        typeof(double),
        typeof(PerspectiveCamera),
        new(45.0));

    /// <summary>Limits a valid horizontal field of view to a half turn.</summary>
    private const double MaximumFieldOfViewDegrees = 180;

    /// <summary>Converts a horizontal half-angle in degrees into radians.</summary>
    private const double FullTurnDegrees = 360;

    /// <summary>Initializes a new instance of the <see cref="PerspectiveCamera"/> class.</summary>
    public PerspectiveCamera()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="PerspectiveCamera"/> class.</summary>
    /// <param name="position">The camera or light position.</param>
    /// <param name="lookDirection">The camera forward direction.</param>
    /// <param name="upDirection">The camera up direction.</param>
    /// <param name="fieldOfView">The horizontal field of view in degrees.</param>
    public PerspectiveCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double fieldOfView)
    {
        Position = position;
        LookDirection = lookDirection;
        UpDirection = upDirection;
        FieldOfView = fieldOfView;
    }

    /// <summary>Gets or sets the FieldOfView value.</summary>
    public double FieldOfView
    {
        get => (double)GetValue(FieldOfViewProperty)!;
        set => SetValue(FieldOfViewProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PerspectiveCamera Clone() => (PerspectiveCamera)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new PerspectiveCamera CloneCurrentValue() => (PerspectiveCamera)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override bool TryGetMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        projection = Matrix3D.Identity;
        var fieldOfView = FieldOfView;
        if (!TryGetView(out view)
            || !double.IsFinite(aspectRatio)
            || aspectRatio <= 0
            || !double.IsFinite(fieldOfView)
            || fieldOfView <= 0
            || fieldOfView >= MaximumFieldOfViewDegrees
            || !HasValidClipPlanes(true))
        {
            return false;
        }

        var horizontalScale = 1 / Math.Tan(fieldOfView * Math.PI / FullTurnDegrees);
        projection = CreateProjection(horizontalScale, horizontalScale * aspectRatio);
        return true;
    }

    /// <inheritdoc/>
    internal override void GetCoordinateMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        view = GetCoordinateView();
        const double half = 0.5;
        var halfAngle = FieldOfView * (Math.PI / MaximumFieldOfViewDegrees) * half;
        var halfWidthDepthRatio = Math.Tan(halfAngle);
        projection = CreateProjection(1 / halfWidthDepthRatio, aspectRatio / halfWidthDepthRatio);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new PerspectiveCamera();

    /// <summary>Builds the perspective projection with the current camera values.</summary>
    /// <param name="horizontalScale">The horizontal projection scale.</param>
    /// <param name="verticalScale">The vertical projection scale.</param>
    /// <returns>The projection matrix.</returns>
    private Matrix3D CreateProjection(double horizontalScale, double verticalScale)
    {
        var near = NearPlaneDistance;
        var far = FarPlaneDistance;
        var depthScale = double.IsPositiveInfinity(far) ? -1 : far / (near - far);
        return new(
            horizontalScale,
            0,
            0,
            0,
            0,
            verticalScale,
            0,
            0,
            0,
            0,
            depthScale,
            -1,
            0,
            0,
            near * depthScale,
            0);
    }
}
