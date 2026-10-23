// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Viewport.Rust.Software;

/// <summary>An uploaded indexed triangle mesh whose data the context owns.</summary>
internal sealed class MeshResource : IDisposable
{
    /// <summary>The floats per vertex: position, normal and texture coordinates.</summary>
    internal const int FloatsPerVertex = 8;

    /// <summary>The offset of the position's x component within a vertex.</summary>
    internal const int PositionX = 0;

    /// <summary>The offset of the position's y component within a vertex.</summary>
    internal const int PositionY = 1;

    /// <summary>The offset of the position's z component within a vertex.</summary>
    internal const int PositionZ = 2;

    /// <summary>The offset of the normal's x component within a vertex.</summary>
    internal const int NormalX = 3;

    /// <summary>The offset of the normal's y component within a vertex.</summary>
    internal const int NormalY = 4;

    /// <summary>The offset of the normal's z component within a vertex.</summary>
    internal const int NormalZ = 5;

    /// <summary>The offset of the horizontal texture coordinate within a vertex.</summary>
    internal const int TextureU = 6;

    /// <summary>The offset of the vertical texture coordinate within a vertex.</summary>
    internal const int TextureV = 7;

    /// <summary>The number of indices per triangle.</summary>
    private const uint TriangleIndices = 3;

    /// <summary>The budget charge for the mesh data.</summary>
    private readonly BudgetCharge _charge;

    /// <summary>Initializes a new instance of the <see cref="MeshResource"/> class.</summary>
    /// <param name="revision">The revision of the upload.</param>
    /// <param name="normalMode">Zero to use the supplied normals, one to shade each face flat.</param>
    /// <param name="vertices">The vertex floats, eight per vertex.</param>
    /// <param name="indices">The triangle indices.</param>
    /// <param name="charge">The budget charge for the data.</param>
    internal MeshResource(ulong revision, uint normalMode, float[] vertices, uint[] indices, BudgetCharge charge)
    {
        Revision = revision;
        NormalMode = normalMode;
        Vertices = vertices;
        Indices = indices;
        _charge = charge;
    }

    /// <summary>Gets the revision of the upload.</summary>
    internal ulong Revision { get; }

    /// <summary>Gets the normal mode: zero for supplied normals, one for flat shading.</summary>
    internal uint NormalMode { get; }

    /// <summary>Gets the vertex floats, eight per vertex.</summary>
    internal float[] Vertices { get; }

    /// <summary>Gets the triangle indices.</summary>
    internal uint[] Indices { get; }

    /// <summary>Gets the vertex count.</summary>
    internal int VertexCount => Vertices.Length / FloatsPerVertex;

    /// <inheritdoc />
    public void Dispose() => _charge.Dispose();

    /// <summary>Copies a validated mesh out of caller memory.</summary>
    /// <param name="description">The upload record.</param>
    /// <param name="limits">The context limits.</param>
    /// <param name="budget">The budget to charge.</param>
    /// <returns>The mesh.</returns>
    /// <exception cref="ViewportStatusException">The mesh is invalid or too large.</exception>
    internal static MeshResource Create(NativeMesh description, NativeContext limits, ViewportBudget budget)
    {
        ViewportValidation.RequireHeader<NativeMesh>(description.Header);
        ViewportStatusException.Require(
            description.VertexCount != 0 && description.VertexCount <= limits.MaxVerticesPerMesh
            && description.IndexCount != 0 && description.IndexCount <= limits.MaxIndicesPerMesh
            && description.IndexCount % TriangleIndices == 0 && description.NormalMode <= 1,
            ViewportStatus.InvalidArgument);
        var vertices = ViewportValidation.ReadArray<ViewportVertex>(description.Vertices, description.VertexCount, description.VertexStride, sizeof(float));
        var indices = ViewportValidation.ReadArray<uint>(description.Indices, description.IndexCount, sizeof(uint), sizeof(uint));
        var floats = CopyValidatedVertices(vertices, description.NormalMode);
        foreach (var index in indices)
        {
            ViewportStatusException.Require(index < description.VertexCount, ViewportStatus.InvalidArgument);
        }

        var charge = budget.Reserve(((ulong)vertices.Length * NativeAbi.VertexBytes) + ((ulong)indices.Length * sizeof(uint)));
        return new(description.Revision, description.NormalMode, floats, indices.ToArray(), charge);
    }

    /// <summary>Validates vertices and copies them into a flat float array.</summary>
    /// <param name="vertices">The caller's vertices.</param>
    /// <param name="normalMode">The normal mode.</param>
    /// <returns>The flat vertex floats.</returns>
    private static float[] CopyValidatedVertices(ReadOnlySpan<ViewportVertex> vertices, uint normalMode)
    {
        var floats = new float[vertices.Length * FloatsPerVertex];
        for (var i = 0; i < vertices.Length; i++)
        {
            var v = vertices[i];
            ViewportValidation.RequireFinite(v.X, v.Y, v.Z, v.NormalX, v.NormalY, v.NormalZ, v.U, v.V);
            ViewportStatusException.Require(normalMode != 0 || v.NormalX is not 0 || v.NormalY is not 0 || v.NormalZ is not 0, ViewportStatus.InvalidArgument);
            var target = floats.AsSpan(i * FloatsPerVertex, FloatsPerVertex);
            target[PositionX] = v.X;
            target[PositionY] = v.Y;
            target[PositionZ] = v.Z;
            target[NormalX] = v.NormalX;
            target[NormalY] = v.NormalY;
            target[NormalZ] = v.NormalZ;
            target[TextureU] = v.U;
            target[TextureV] = v.V;
        }

        return floats;
    }
}
