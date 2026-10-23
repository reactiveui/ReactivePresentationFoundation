// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>Moves mesh vertices into world space and then clip space.</summary>
internal static class VertexStage
{
    /// <summary>Applies the world and view-projection matrices to every vertex of a mesh instance.</summary>
    /// <param name="draw">The instance and its resources.</param>
    /// <param name="viewProjection">The row-major view-projection matrix.</param>
    /// <returns>The transformed vertices.</returns>
    internal static ClipVertex[] Transform(in DrawItem draw, double[] viewProjection)
    {
        var floats = draw.Mesh.Vertices;
        var world = draw.Instance.World;
        var inverse = draw.Instance.Inverse;
        var result = new ClipVertex[draw.Mesh.VertexCount];
        for (var i = 0; i < result.Length; i++)
        {
            var vertex = floats.AsSpan(i * MeshResource.FloatsPerVertex, MeshResource.FloatsPerVertex);
            var position = TransformPoint(world, vertex[MeshResource.PositionX], vertex[MeshResource.PositionY], vertex[MeshResource.PositionZ]);
            var normal = TransformNormal(inverse, vertex[MeshResource.NormalX], vertex[MeshResource.NormalY], vertex[MeshResource.NormalZ]);
            result[i] = new(ToClip(viewProjection, position), new((float)position.X, (float)position.Y, (float)position.Z), normal, new(vertex[MeshResource.TextureU], vertex[MeshResource.TextureV]));
        }

        return result;
    }

    /// <summary>Transforms a point by an affine row-major matrix, treating the point as a row vector.</summary>
    /// <param name="matrix">The matrix.</param>
    /// <param name="x">The x coordinate.</param>
    /// <param name="y">The y coordinate.</param>
    /// <param name="z">The z coordinate.</param>
    /// <returns>The transformed point.</returns>
    private static (double X, double Y, double Z) TransformPoint(double[] matrix, double x, double y, double z) => (
        (x * matrix[0]) + (y * matrix[4]) + (z * matrix[8]) + matrix[12],
        (x * matrix[1]) + (y * matrix[5]) + (z * matrix[9]) + matrix[13],
        (x * matrix[2]) + (y * matrix[6]) + (z * matrix[10]) + matrix[14]);

    /// <summary>Carries a normal into world space with the inverse of the world matrix.</summary>
    /// <param name="inverse">The inverse of the world matrix, row-major.</param>
    /// <param name="x">The normal's x component.</param>
    /// <param name="y">The normal's y component.</param>
    /// <param name="z">The normal's z component.</param>
    /// <returns>The transformed normal, not normalized.</returns>
    private static Vector3 TransformNormal(double[] inverse, double x, double y, double z) => new(
        (float)((inverse[0] * x) + (inverse[1] * y) + (inverse[2] * z)),
        (float)((inverse[4] * x) + (inverse[5] * y) + (inverse[6] * z)),
        (float)((inverse[8] * x) + (inverse[9] * y) + (inverse[10] * z)));

    /// <summary>Projects a world position to clip space.</summary>
    /// <param name="matrix">The row-major view-projection matrix.</param>
    /// <param name="p">The world position.</param>
    /// <returns>The clip-space position.</returns>
    private static Vector4 ToClip(double[] matrix, (double X, double Y, double Z) p) => new(
        (float)((p.X * matrix[0]) + (p.Y * matrix[4]) + (p.Z * matrix[8]) + matrix[12]),
        (float)((p.X * matrix[1]) + (p.Y * matrix[5]) + (p.Z * matrix[9]) + matrix[13]),
        (float)((p.X * matrix[2]) + (p.Y * matrix[6]) + (p.Z * matrix[10]) + matrix[14]),
        (float)((p.X * matrix[3]) + (p.Y * matrix[7]) + (p.Z * matrix[11]) + matrix[15]));
}
