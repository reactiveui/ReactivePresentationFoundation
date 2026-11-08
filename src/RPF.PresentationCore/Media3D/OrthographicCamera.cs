// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Media.Media3D;

/// <summary>Projects a scene without perspective foreshortening.</summary>
public sealed class OrthographicCamera : ProjectionCamera
{
    /// <summary>Identifies the Width dependency property.</summary>
    public static readonly DependencyProperty WidthProperty = DependencyProperty.Register(
        nameof(Width),
        typeof(double),
        typeof(OrthographicCamera),
        new(2.0));

    /// <summary>Defines the width of normalized horizontal clip space.</summary>
    private const double ClipSpaceWidth = 2;

    /// <summary>Initializes a new instance of the <see cref="OrthographicCamera"/> class.</summary>
    public OrthographicCamera()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="OrthographicCamera"/> class.</summary>
    /// <param name="position">The camera or light position.</param>
    /// <param name="lookDirection">The camera forward direction.</param>
    /// <param name="upDirection">The camera up direction.</param>
    /// <param name="width">The horizontal viewing width.</param>
    public OrthographicCamera(Point3D position, Vector3D lookDirection, Vector3D upDirection, double width)
    {
        Position = position;
        LookDirection = lookDirection;
        UpDirection = upDirection;
        Width = width;
    }

    /// <summary>Gets or sets the Width value.</summary>
    public double Width
    {
        get => (double)GetValue(WidthProperty)!;
        set => SetValue(WidthProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new OrthographicCamera Clone() => (OrthographicCamera)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent mutable copy.</returns>
    public new OrthographicCamera CloneCurrentValue() => (OrthographicCamera)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override bool TryGetMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        projection = Matrix3D.Identity;
        var width = Width;
        if (!TryGetView(out view) || !double.IsFinite(aspectRatio) || aspectRatio <= 0 || !double.IsFinite(width) || width <= 0 || !HasValidClipPlanes(true))
        {
            return false;
        }

        var far = FarPlaneDistance;

        // An infinite orthographic far plane collapses depth; native preparation must choose a finite scene-dependent far plane.
        if (!double.IsFinite(far))
        {
            return false;
        }

        projection = CreateProjection(ClipSpaceWidth / width, ClipSpaceWidth * aspectRatio / width);
        return true;
    }

    /// <inheritdoc/>
    internal override void GetCoordinateMatrices(double aspectRatio, out Matrix3D view, out Matrix3D projection)
    {
        view = GetCoordinateView();
        var width = Width;
        var height = width / aspectRatio;
        projection = CreateProjection(ClipSpaceWidth / width, ClipSpaceWidth / height);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new OrthographicCamera();

    /// <summary>Builds the orthographic projection with the current camera values.</summary>
    /// <param name="horizontalScale">The horizontal projection scale.</param>
    /// <param name="verticalScale">The vertical projection scale.</param>
    /// <returns>The projection matrix.</returns>
    private Matrix3D CreateProjection(double horizontalScale, double verticalScale)
    {
        var near = NearPlaneDistance;
        var depthScale = 1 / (near - FarPlaneDistance);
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
            0,
            0,
            0,
            near * depthScale,
            1);
    }
}
