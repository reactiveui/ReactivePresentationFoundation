// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Projects points and bounds from a three-dimensional visual into a two-dimensional ancestor.</summary>
public class GeneralTransform3DTo2D : Freezable
{
    /// <summary>Stores the mapping into homogeneous viewport coordinates.</summary>
    private Matrix3D _projection;

    /// <summary>Stores the affine mapping from the viewport to the ancestor.</summary>
    private Matrix? _viewportToAncestor;

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform3DTo2D"/> class for cloning.</summary>
    internal GeneralTransform3DTo2D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform3DTo2D"/> class from the current visual state.</summary>
    /// <param name="projection">The mapping into homogeneous viewport coordinates.</param>
    /// <param name="viewportToAncestor">The affine mapping to the ancestor.</param>
    internal GeneralTransform3DTo2D(Matrix3D projection, Matrix viewportToAncestor)
    {
        _projection = projection;
        _viewportToAncestor = viewportToAncestor;
    }

    /// <summary>Attempts to project a point into the ancestor's coordinates.</summary>
    /// <param name="inPoint">The input point.</param>
    /// <param name="result">The projected point.</param>
    /// <returns>Whether the transform could be applied.</returns>
    public bool TryTransform(Point3D inPoint, out Point result)
    {
        result = default;
        if (_viewportToAncestor is not { } viewportToAncestor)
        {
            return false;
        }

        if (_projection.IsAffine)
        {
            var affine = _projection.Transform(inPoint);
            result = viewportToAncestor.Transform(new Point(affine.X, affine.Y));
        }
        else
        {
            var projected = _projection.Transform(new Point4D(inPoint.X, inPoint.Y, inPoint.Z, 1));
            result = viewportToAncestor.Transform(new Point(projected.X / projected.W, projected.Y / projected.W));
        }

        return true;
    }

    /// <summary>Projects a point into the ancestor's coordinates.</summary>
    /// <param name="point">The input point.</param>
    /// <returns>The projected point.</returns>
    public Point Transform(Point3D point) => TryTransform(point, out var result)
        ? result
        : throw new InvalidOperationException("The transformation could not be performed.");

    /// <summary>Returns the two-dimensional bounds of the projection after depth clipping.</summary>
    /// <param name="rect3D">The input bounds.</param>
    /// <returns>The projected bounds.</returns>
    public Rect TransformBounds(Rect3D rect3D)
    {
        if (_viewportToAncestor is not { } viewportToAncestor)
        {
            return Rect.Empty;
        }

        var bounds = ProjectedBounds.Project(rect3D, _projection);
        if (bounds.IsEmpty || (viewportToAncestor.M12 == 0 && viewportToAncestor.M21 == 0))
        {
            bounds.Transform(viewportToAncestor);
            return bounds;
        }

        var topLeft = viewportToAncestor.Transform(bounds.TopLeft);
        var topRight = viewportToAncestor.Transform(bounds.TopRight);
        var bottomLeft = viewportToAncestor.Transform(bounds.BottomLeft);
        var bottomRight = viewportToAncestor.Transform(bounds.BottomRight);
        var left = Math.Min(Math.Min(topLeft.X, topRight.X), Math.Min(bottomLeft.X, bottomRight.X));
        var top = Math.Min(Math.Min(topLeft.Y, topRight.Y), Math.Min(bottomLeft.Y, bottomRight.Y));
        var right = Math.Max(Math.Max(topLeft.X, topRight.X), Math.Max(bottomLeft.X, bottomRight.X));
        var bottom = Math.Max(Math.Max(topLeft.Y, topRight.Y), Math.Max(bottomLeft.Y, bottomRight.Y));
        return new(left, top, right - left, bottom - top);
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransform3DTo2D();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyProjection((GeneralTransform3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyProjection((GeneralTransform3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyProjection((GeneralTransform3DTo2D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyProjection((GeneralTransform3DTo2D)sourceFreezable);
    }

    /// <summary>Copies the projection and affine mapping snapshots.</summary>
    /// <param name="source">The source of the projection snapshot.</param>
    private void CopyProjection(GeneralTransform3DTo2D source)
    {
        _projection = source._projection;
        _viewportToAncestor = source._viewportToAncestor;
    }
}
