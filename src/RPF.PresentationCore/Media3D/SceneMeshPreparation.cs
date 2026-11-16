// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;
#if NET9_0_OR_GREATER
using ThreadLock = System.Threading.Lock;
#endif

namespace System.Windows.Media.Media3D;

/// <summary>Creates independently revised immutable mesh packets only when mesh data changes.</summary>
internal sealed class SceneMeshPreparation
{
    /// <summary>Defines the number of indices in a triangle.</summary>
    private const int VerticesPerTriangle = 3;

    /// <summary>Stores the Caches value.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D, SceneMeshPreparation> Caches = new();

    /// <summary>Stores the id value.</summary>
    private readonly ulong _id;

#if NET9_0_OR_GREATER
    /// <summary>Stores the gate value.</summary>
    private readonly ThreadLock _gate = new();
#else
    /// <summary>Stores the gate value.</summary>
    private readonly object _gate = new();
#endif

    /// <summary>Retains the weak subscription handle for the cache lifetime.</summary>
    private WeakSceneSubscription? _subscription;

    /// <summary>Stores the revision value.</summary>
    private ulong _revision = 1;

    /// <summary>Stores the snapshot value.</summary>
    private ViewportMeshResource? _snapshot;

    /// <summary>Initializes a new instance of the <see cref="SceneMeshPreparation"/> class.</summary>
    /// <param name="mesh">The mesh value.</param>
    private SceneMeshPreparation(MeshGeometry3D mesh)
    {
        _id = SceneResourceIdentity.Get(mesh);
    }

    /// <summary>Stores the Get value.</summary>
    /// <param name="mesh">The mesh value.</param>
    /// <returns>The computed value.</returns>
    internal static ViewportMeshResource Get(MeshGeometry3D mesh)
    {
        var cache = Caches.GetValue(mesh, static source => new(source));
        var snapshot = cache.Prepare(mesh);
        GC.KeepAlive(cache._subscription);
        return snapshot;
    }

    /// <summary>Stores the ToFloat value.</summary>
    /// <param name="value">The value to inspect.</param>
    /// <returns>The computed value.</returns>
    internal static float ToFloat(double value)
    {
        if (!double.IsFinite(value) || value < -float.MaxValue || value > float.MaxValue)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Native mesh attributes must fit a finite float32 value.");
        }

        return (float)value;
    }

    /// <summary>Stores the CreateIndices value.</summary>
    /// <param name="supplied">The supplied value.</param>
    /// <param name="vertexCount">The vertex count value.</param>
    /// <returns>The computed value.</returns>
    private static uint[] CreateIndices(Int32Collection? supplied, int vertexCount)
    {
        var count = supplied is { Count: > 0 } ? supplied.Count : vertexCount / VerticesPerTriangle * VerticesPerTriangle;
        if (count % VerticesPerTriangle != 0)
        {
            throw new ArgumentException("The native triangle index count must be divisible by three.");
        }

        var indices = new uint[count];
        for (var index = 0; index < count; index++)
        {
            var vertex = supplied is { Count: > 0 } ? supplied[index] : index;
            if ((uint)vertex >= (uint)vertexCount)
            {
                throw new ArgumentException("A native triangle index refers to a missing vertex.");
            }

            indices[index] = (uint)vertex;
        }

        return indices;
    }

    /// <summary>Stores the CreateVertex value.</summary>
    /// <param name="position">The camera or light position.</param>
    /// <param name="normal">The normal value.</param>
    /// <param name="coordinate">The coordinate value.</param>
    /// <returns>The computed value.</returns>
    private static ViewportVertex CreateVertex(Point3D position, Vector3D normal, Point coordinate) => new(
        ToFloat(position.X),
        ToFloat(position.Y),
        ToFloat(position.Z),
        ToFloat(normal.X),
        ToFloat(normal.Y),
        ToFloat(normal.Z),
        ToFloat(coordinate.X),
        ToFloat(coordinate.Y));

    /// <summary>Copies validated mesh attributes into immutable native vertices.</summary>
    /// <param name="positions">The positions.</param>
    /// <param name="normals">Optional explicit normals.</param>
    /// <param name="coordinates">Optional explicit texture coordinates.</param>
    /// <param name="count">The validated vertex count.</param>
    /// <returns>The immutable native vertex buffer.</returns>
    private static ViewportVertex[] CreateVertices(Point3DCollection? positions, Vector3DCollection? normals, PointCollection? coordinates, int count)
    {
        var vertices = new ViewportVertex[count];
        var explicitNormals = normals is { Count: > 0 };
        var explicitCoordinates = coordinates is { Count: > 0 };
        for (var index = 0; index < count; index++)
        {
            vertices[index] = CreateVertex(positions![index], explicitNormals && index < normals!.Count ? normals[index] : default, explicitCoordinates ? coordinates![index] : default);
        }

        return vertices;
    }

    /// <summary>Generates WPF-style equally weighted vertex normals and overlays supplied normals.</summary>
    /// <param name="vertices">The validated vertex buffer.</param>
    /// <param name="indices">The validated triangle indices.</param>
    /// <param name="supplied">The optional supplied normals.</param>
    private static void PrepareNormals(ViewportVertex[] vertices, uint[] indices, Vector3DCollection? supplied)
    {
        if (supplied is null || supplied.Count < vertices.Length)
        {
            var sums = new Vector3D[vertices.Length];
            for (var index = 0; index < indices.Length; index += VerticesPerTriangle)
            {
                var first = (int)indices[index];
                var second = (int)indices[index + 1];
                var third = (int)indices[index + VerticesPerTriangle - 1];
                var a = vertices[first];
                var b = vertices[second];
                var c = vertices[third];
                var edge1 = new Vector3D(b.X - (double)a.X, b.Y - (double)a.Y, b.Z - (double)a.Z);
                var edge2 = new Vector3D(c.X - (double)a.X, c.Y - (double)a.Y, c.Z - (double)a.Z);
                var normal = Unit(Vector3D.CrossProduct(edge1, edge2));
                sums[first] += normal;
                sums[second] += normal;
                sums[third] += normal;
            }

            for (var index = 0; index < vertices.Length; index++)
            {
                var normal = Unit(sums[index]);
                vertices[index] = vertices[index] with { NormalX = ToFloat(normal.X), NormalY = ToFloat(normal.Y), NormalZ = ToFloat(normal.Z) };
            }
        }

        for (var index = 0; index < Math.Min(supplied?.Count ?? 0, vertices.Length); index++)
        {
            var normal = supplied![index];
            vertices[index] = vertices[index] with { NormalX = ToFloat(normal.X), NormalY = ToFloat(normal.Y), NormalZ = ToFloat(normal.Z) };
        }
    }

    /// <summary>Normalizes a nonzero vector and leaves degenerate normals at zero.</summary>
    /// <param name="value">The vector.</param>
    /// <returns>The unit or zero vector.</returns>
    private static Vector3D Unit(Vector3D value)
    {
        if (value.X != 0 || value.Y != 0 || value.Z != 0)
        {
            value.Normalize();
        }

        return value;
    }

    /// <summary>Stores the Invalidate value.</summary>
    private void Invalidate()
    {
        lock (_gate)
        {
            _revision = checked(_revision + 1);
            _snapshot = null;
        }
    }

    /// <summary>Stores the Prepare value.</summary>
    /// <param name="mesh">The mesh value.</param>
    /// <returns>The computed value.</returns>
    private ViewportMeshResource Prepare(MeshGeometry3D mesh)
    {
        _subscription ??= WeakSceneSubscription.Create(mesh, this, static cache => cache.Invalidate());
        lock (_gate)
        {
            if (_snapshot is not null)
            {
                return _snapshot;
            }

            var positions = mesh.Positions;
            var normals = mesh.Normals;
            var coordinates = mesh.TextureCoordinates;
            var count = positions?.Count ?? 0;
            if (coordinates is { Count: > 0 } && coordinates.Count != count)
            {
                throw new ArgumentException("An explicit UV collection must match the position count.");
            }

            var vertices = CreateVertices(positions, normals, coordinates, count);
            var indices = CreateIndices(mesh.TriangleIndices, count);
            PrepareNormals(vertices, indices, normals);
            _snapshot = new(_id, _revision, vertices, indices, 0);
            return _snapshot;
        }
    }
}
