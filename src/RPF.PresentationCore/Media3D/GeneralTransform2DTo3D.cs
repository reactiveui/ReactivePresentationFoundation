// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Maps points of a two-dimensional visual hosted on a mesh into three-dimensional space.</summary>
public class GeneralTransform2DTo3D : Freezable
{
    /// <summary>Stores the vertex count of a triangle step.</summary>
    private const int SecondVertex = 1;

    /// <summary>Stores the third vertex offset.</summary>
    private const int ThirdVertex = 2;

    /// <summary>Stores the number of vertices per triangle.</summary>
    private const int VerticesPerTriangle = 3;

    /// <summary>Stores the mapping from the caller's space to visual coordinates.</summary>
    private GeneralTransform? _transform2D;

    /// <summary>Stores the mesh carrying the visual.</summary>
    private MeshGeometry3D? _mesh;

    /// <summary>Stores the bounds of the hosted visual.</summary>
    private Rect _visualBounds;

    /// <summary>Stores the matrix that maps the surface into the coordinates of the ancestor.</summary>
    private Matrix3D _toAncestor = Matrix3D.Identity;

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform2DTo3D"/> class for cloning.</summary>
    internal GeneralTransform2DTo3D()
    {
    }

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform2DTo3D"/> class from the current visual state.</summary>
    /// <param name="transform2D">The mapping from the caller's space to visual coordinates.</param>
    /// <param name="mesh">The mesh carrying the visual.</param>
    /// <param name="visualBounds">The bounds of the hosted visual.</param>
    internal GeneralTransform2DTo3D(GeneralTransform transform2D, MeshGeometry3D mesh, Rect visualBounds)
    {
        _transform2D = transform2D;
        _mesh = mesh;
        _visualBounds = visualBounds;
    }

    /// <summary>Initializes a new instance of the <see cref="GeneralTransform2DTo3D"/> class that ends in the coordinates of a three-dimensional ancestor.</summary>
    /// <param name="transform2D">The mapping from the caller's space to visual coordinates.</param>
    /// <param name="mesh">The mesh carrying the visual.</param>
    /// <param name="visualBounds">The bounds of the hosted visual.</param>
    /// <param name="toAncestor">The matrix that maps the mesh into the coordinates of the ancestor.</param>
    internal GeneralTransform2DTo3D(GeneralTransform transform2D, MeshGeometry3D mesh, Rect visualBounds, Matrix3D toAncestor)
        : this(transform2D, mesh, visualBounds) => _toAncestor = toAncestor;

    /// <summary>Attempts to map a two-dimensional point onto the mesh.</summary>
    /// <param name="inPoint">The input point.</param>
    /// <param name="result">The mapped point.</param>
    /// <returns>Whether the point lies on the textured mesh.</returns>
    public bool TryTransform(Point inPoint, out Point3D result)
    {
        result = default;
        if (_transform2D is null || _mesh is null || _visualBounds.IsEmpty || _visualBounds.Width <= 0 || _visualBounds.Height <= 0)
        {
            return false;
        }

        if (!_transform2D.TryTransform(inPoint, out var local))
        {
            return false;
        }

        var uv = new Point((local.X - _visualBounds.X) / _visualBounds.Width, (local.Y - _visualBounds.Y) / _visualBounds.Height);
        if (!TryMapTexturePoint(_mesh, uv, out result))
        {
            return false;
        }

        result = _toAncestor.Transform(result);
        return true;
    }

    /// <summary>Maps a two-dimensional point onto the mesh.</summary>
    /// <param name="point">The input point.</param>
    /// <returns>The mapped point.</returns>
    public Point3D Transform(Point point) => TryTransform(point, out var result)
        ? result
        : throw new InvalidOperationException("The transformation could not be performed.");

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new GeneralTransform2DTo3D();

    /// <inheritdoc/>
    protected override void CloneCore(Freezable sourceFreezable)
    {
        base.CloneCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void CloneCurrentValueCore(Freezable sourceFreezable)
    {
        base.CloneCurrentValueCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetAsFrozenCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3D)sourceFreezable);
    }

    /// <inheritdoc/>
    protected override void GetCurrentValueAsFrozenCore(Freezable sourceFreezable)
    {
        base.GetCurrentValueAsFrozenCore(sourceFreezable);
        CopyState((GeneralTransform2DTo3D)sourceFreezable);
    }

    /// <summary>Finds the triangle containing a texture coordinate and interpolates its position.</summary>
    /// <param name="mesh">The textured mesh.</param>
    /// <param name="uv">The texture coordinate.</param>
    /// <param name="result">The interpolated position.</param>
    /// <returns>Whether a triangle contains the coordinate.</returns>
    private static bool TryMapTexturePoint(MeshGeometry3D mesh, Point uv, out Point3D result)
    {
        result = default;
        var positions = mesh.Positions;
        var textures = mesh.TextureCoordinates;
        var indices = mesh.TriangleIndices;
        var count = indices.Count > 0 ? indices.Count : positions.Count;
        for (var i = 0; i + ThirdVertex < count; i += VerticesPerTriangle)
        {
            var a = indices.Count > 0 ? indices[i] : i;
            var b = indices.Count > 0 ? indices[i + SecondVertex] : i + SecondVertex;
            var c = indices.Count > 0 ? indices[i + ThirdVertex] : i + ThirdVertex;
            if (!IsValid(a, b, c, positions.Count, textures.Count))
            {
                continue;
            }

            if (TryBarycentric(uv, textures[a], textures[b], textures[c], out var wa, out var wb, out var wc))
            {
                result = new(
                    (positions[a].X * wa) + (positions[b].X * wb) + (positions[c].X * wc),
                    (positions[a].Y * wa) + (positions[b].Y * wb) + (positions[c].Y * wc),
                    (positions[a].Z * wa) + (positions[b].Z * wb) + (positions[c].Z * wc));
                return true;
            }
        }

        return false;
    }

    /// <summary>Checks that three vertex indices address positions and texture coordinates.</summary>
    /// <param name="a">The first index.</param>
    /// <param name="b">The second index.</param>
    /// <param name="c">The third index.</param>
    /// <param name="positionCount">The position count.</param>
    /// <param name="textureCount">The texture coordinate count.</param>
    /// <returns>Whether all indices are in range.</returns>
    private static bool IsValid(int a, int b, int c, int positionCount, int textureCount)
    {
        var max = Math.Max(a, Math.Max(b, c));
        var min = Math.Min(a, Math.Min(b, c));
        return min >= 0 && max < positionCount && max < textureCount;
    }

    /// <summary>Computes barycentric weights of a point in a triangle.</summary>
    /// <param name="p">The point.</param>
    /// <param name="a">The first vertex.</param>
    /// <param name="b">The second vertex.</param>
    /// <param name="c">The third vertex.</param>
    /// <param name="wa">The weight of the first vertex.</param>
    /// <param name="wb">The weight of the second vertex.</param>
    /// <param name="wc">The weight of the third vertex.</param>
    /// <returns>Whether the point is inside or on the triangle.</returns>
    private static bool TryBarycentric(Point p, Point a, Point b, Point c, out double wa, out double wb, out double wc)
    {
        const double Tolerance = 1e-9;
        var denominator = ((b.Y - c.Y) * (a.X - c.X)) + ((c.X - b.X) * (a.Y - c.Y));
        wa = 0;
        wb = 0;
        wc = 0;
        if (Math.Abs(denominator) < Tolerance)
        {
            return false;
        }

        wa = (((b.Y - c.Y) * (p.X - c.X)) + ((c.X - b.X) * (p.Y - c.Y))) / denominator;
        wb = (((c.Y - a.Y) * (p.X - c.X)) + ((a.X - c.X) * (p.Y - c.Y))) / denominator;
        wc = 1 - wa - wb;
        return wa >= -Tolerance && wb >= -Tolerance && wc >= -Tolerance;
    }

    /// <summary>Copies the mapping snapshot.</summary>
    /// <param name="source">The source transform.</param>
    private void CopyState(GeneralTransform2DTo3D source)
    {
        _transform2D = source._transform2D;
        _mesh = source._mesh;
        _visualBounds = source._visualBounds;
        _toAncestor = source._toAncestor;
    }
}
