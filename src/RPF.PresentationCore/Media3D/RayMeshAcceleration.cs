// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if NET9_0_OR_GREATER
using ThreadLock = System.Threading.Lock;
#endif

namespace System.Windows.Media.Media3D;

/// <summary>Caches geometry and a balanced triangle hierarchy independently of cameras and scene instances.</summary>
internal sealed class RayMeshAcceleration
{
    /// <summary>The number of indices and vertices in a triangle.</summary>
    private const int VerticesPerTriangle = 3;

    /// <summary>The offset of a triangle's third vertex.</summary>
    private const int ThirdVertexOffset = 2;

    /// <summary>The index of the Z-axis centroid comparer.</summary>
    private const int ZAxis = 2;

    /// <summary>The maximum number of triangles in a leaf node.</summary>
    private const int LeafTriangleLimit = 8;

    /// <summary>The number of children in each internal node.</summary>
    private const int ChildrenPerNode = 2;

    /// <summary>The stack capacity, exceeding the depth of a balanced tree indexed by integers.</summary>
    private const int TraversalStackCapacity = 64;

    /// <summary>The weak-key cache of geometry acceleration structures.</summary>
    private static readonly Runtime.CompilerServices.ConditionalWeakTable<MeshGeometry3D, RayMeshAcceleration> Caches = new();

    /// <summary>The centroid comparers for each spatial axis.</summary>
    private static readonly IComparer<RayTriangle>[] Comparers =
    [
        Comparer<RayTriangle>.Create(static (a, b) => a.Center.X.CompareTo(b.Center.X)),
        Comparer<RayTriangle>.Create(static (a, b) => a.Center.Y.CompareTo(b.Center.Y)),
        Comparer<RayTriangle>.Create(static (a, b) => a.Center.Z.CompareTo(b.Center.Z)),
    ];

#if NET9_0_OR_GREATER
    /// <summary>Serializes geometry cache rebuilding and queries.</summary>
    private readonly ThreadLock _gate = new();
#else
    /// <summary>Serializes geometry cache rebuilding and queries.</summary>
    private readonly object _gate = new();
#endif

    /// <summary>References the source mesh without extending its lifetime.</summary>
    private readonly WeakReference<MeshGeometry3D> _source;

    /// <summary>The currently observed vertex collection.</summary>
    private Point3DCollection? _positions;

    /// <summary>The currently observed index collection.</summary>
    private Int32Collection? _indices;

    /// <summary>The disposable observer for the current vertex collection.</summary>
    private WeakSceneSubscription? _positionSubscription;

    /// <summary>The disposable observer for the current index collection.</summary>
    private WeakSceneSubscription? _indexSubscription;

    /// <summary>The copied mesh-local vertices.</summary>
    private Point3D[] _points = [];

    /// <summary>The valid triangles, partitioned into hierarchy ranges.</summary>
    private RayTriangle[] _triangles = [];

    /// <summary>The balanced hierarchy nodes.</summary>
    private RayBoundsNode[] _nodes = [];

    /// <summary>Whether observed geometry changes require rebuilding.</summary>
    private bool _dirty = true;

    /// <summary>Initializes a new instance of the <see cref="RayMeshAcceleration"/> class.</summary>
    /// <param name="mesh">The source mesh.</param>
    private RayMeshAcceleration(MeshGeometry3D mesh)
    {
        _source = new(mesh);
    }

    /// <summary>Gets the acceleration cache associated with a mesh.</summary>
    /// <param name="mesh">The mesh to query.</param>
    /// <returns>The mesh's weak-key cache.</returns>
    internal static RayMeshAcceleration Get(MeshGeometry3D mesh) => Caches.GetValue(mesh, Create);

    /// <summary>Adds all material-visible intersections with a mesh instance.</summary>
    /// <param name="mesh">The source mesh.</param>
    /// <param name="visual">The containing visual.</param>
    /// <param name="model">The intersected model instance.</param>
    /// <param name="world">The mesh-to-query-root transform.</param>
    /// <param name="rootOrigin">The origin in query-root coordinates.</param>
    /// <param name="rootDirection">The normalized direction in query-root coordinates.</param>
    /// <param name="results">The destination for intersections.</param>
    internal void Intersect(
        MeshGeometry3D mesh,
        Visual3D visual,
        GeometryModel3D model,
        Matrix3D world,
        Point3D rootOrigin,
        Vector3D rootDirection,
        List<RayMeshGeometry3DHitTestResult> results)
    {
        lock (_gate)
        {
            if (_dirty)
            {
                Rebuild(mesh);
            }

            if (_nodes.Length == 0 || !world.IsAffine || !SceneMath.IsFinite(world))
            {
                return;
            }

            var query = new MeshQuery(mesh, visual, model, world, rootOrigin, rootDirection, results);
            if (!world.HasInverse)
            {
                var rootSpace = new RaySpace(rootOrigin, rootDirection, false, false);
                foreach (ref readonly var triangle in _triangles.AsSpan())
                {
                    IntersectTriangle(in query, in triangle, in rootSpace);
                }

                return;
            }

            var inverse = world;
            inverse.Invert();
            var space = new RaySpace(inverse.Transform(rootOrigin), inverse.Transform(rootDirection), true, world.Determinant < 0);
            Traverse(in query, in space);
        }
    }

    /// <summary>Creates a fully constructed cache before observing mutable source resources.</summary>
    /// <param name="mesh">The source mesh.</param>
    /// <returns>The cache with its source and collection observations initialized.</returns>
    private static RayMeshAcceleration Create(MeshGeometry3D mesh)
    {
        var cache = new RayMeshAcceleration(mesh);
        cache.ObserveCollections(mesh);

        // The source retains the weak-owner event handler; no detachable mesh observer is needed.
        _ = WeakSceneSubscription.Create(mesh, cache, static owner => owner.ObserveSource());
        return cache;
    }

    /// <summary>Refreshes collection observations when the source mesh changes.</summary>
    private void ObserveSource()
    {
        if (!_source.TryGetTarget(out var mesh))
        {
            return;
        }

        ObserveCollections(mesh);
    }

    /// <summary>Replaces weak-owner observations of changed collection identities.</summary>
    /// <param name="mesh">The source whose collections are observed.</param>
    private void ObserveCollections(MeshGeometry3D mesh)
    {
        if (!ReferenceEquals(_positions, mesh.Positions))
        {
            _positionSubscription?.Dispose();
            _positions = mesh.Positions;
            _positionSubscription = WeakSceneSubscription.Create(_positions, this, static cache => cache._dirty = true);
            _dirty = true;
        }

        if (!ReferenceEquals(_indices, mesh.TriangleIndices))
        {
            _indexSubscription?.Dispose();
            _indices = mesh.TriangleIndices;
            _indexSubscription = WeakSceneSubscription.Create(_indices, this, static cache => cache._dirty = true);
            _dirty = true;
        }
    }

    /// <summary>Copies current geometry and rebuilds its balanced hierarchy.</summary>
    /// <param name="mesh">The source mesh.</param>
    private void Rebuild(MeshGeometry3D mesh)
    {
        ObserveCollections(mesh);
        var count = _positions?.Count ?? 0;
        if (_points.Length != count)
        {
            _points = new Point3D[count];
        }

        _positions?.CopyTo(_points, 0);
        var indexed = _indices is { Count: > 0 };
        var triangleCount = indexed ? _indices!.Count / VerticesPerTriangle : count / VerticesPerTriangle;
        var triangles = new List<RayTriangle>(triangleCount);
        for (var order = 0; order < triangleCount; order++)
        {
            AddTriangle(triangles, order, indexed);
        }

        _triangles = triangles.ToArray();
        var nodes = new List<RayBoundsNode>(Math.Max(1, _triangles.Length * ChildrenPerNode));
        if (_triangles.Length > 0)
        {
            _ = Build(nodes, 0, _triangles.Length);
        }

        _nodes = nodes.ToArray();
        _dirty = false;
    }

    /// <summary>Adds a finite triangle whose vertex indices are in range.</summary>
    /// <param name="triangles">The destination collection.</param>
    /// <param name="order">The triangle's source order.</param>
    /// <param name="indexed">Whether the mesh has explicit indices.</param>
    private void AddTriangle(List<RayTriangle> triangles, int order, bool indexed)
    {
        var start = order * VerticesPerTriangle;
        var a = indexed ? _indices![start] : start;
        var b = indexed ? _indices![start + 1] : start + 1;
        var c = indexed ? _indices![start + ThirdVertexOffset] : start + ThirdVertexOffset;
        if ((uint)a >= (uint)_points.Length || (uint)b >= (uint)_points.Length || (uint)c >= (uint)_points.Length)
        {
            return;
        }

        var first = _points[a];
        var second = _points[b];
        var third = _points[c];
        if (!SceneMath.IsFinite(first) || !SceneMath.IsFinite(second) || !SceneMath.IsFinite(third))
        {
            return;
        }

        var bounds = Rect3D.Empty;
        bounds.Union(first);
        bounds.Union(second);
        bounds.Union(third);
        var center = new Point3D(
            (first.X / VerticesPerTriangle) + (second.X / VerticesPerTriangle) + (third.X / VerticesPerTriangle),
            (first.Y / VerticesPerTriangle) + (second.Y / VerticesPerTriangle) + (third.Y / VerticesPerTriangle),
            (first.Z / VerticesPerTriangle) + (second.Z / VerticesPerTriangle) + (third.Z / VerticesPerTriangle));
        triangles.Add(new(a, b, c, order, bounds, center));
    }

    /// <summary>Partitions a triangle range into balanced leaf and internal nodes.</summary>
    /// <param name="nodes">The destination node collection.</param>
    /// <param name="start">The first triangle index.</param>
    /// <param name="count">The triangle count.</param>
    /// <returns>The created node's index.</returns>
    private int Build(List<RayBoundsNode> nodes, int start, int count)
    {
        var index = nodes.Count;
        var bounds = Rect3D.Empty;
        for (var i = start; i < start + count; i++)
        {
            bounds.Union(_triangles[i].Bounds);
        }

        nodes.Add(new(bounds, start, count, -1, -1));
        if (count <= LeafTriangleLimit)
        {
            return index;
        }

        var axis = bounds.SizeY >= bounds.SizeZ ? 1 : ZAxis;
        if (bounds.SizeX >= bounds.SizeY && bounds.SizeX >= bounds.SizeZ)
        {
            axis = 0;
        }

        Array.Sort(_triangles, start, count, Comparers[axis]);
        var half = count / ChildrenPerNode;
        var left = Build(nodes, start, half);
        var right = Build(nodes, start + half, count - half);
        nodes[index] = new(bounds, start, 0, left, right);
        return index;
    }

    /// <summary>Visits intersected hierarchy nodes using bounded temporary storage.</summary>
    /// <param name="query">The mesh instance and result destination.</param>
    /// <param name="space">The ray transformed to mesh-local coordinates.</param>
    private void Traverse(in MeshQuery query, in RaySpace space)
    {
        Span<int> stack = stackalloc int[TraversalStackCapacity];
        var pending = 1;
        stack[0] = 0;
        while (pending > 0)
        {
            pending--;
            var node = _nodes[stack[pending]];
            if (!RayIntersectionMath.Bounds(space.Origin, space.Direction, node.Bounds))
            {
                continue;
            }

            if (node.Count == 0)
            {
                stack[pending] = node.Left;
                pending++;
                stack[pending] = node.Right;
                pending++;
                continue;
            }

            for (var index = node.Start; index < node.Start + node.Count; index++)
            {
                IntersectTriangle(in query, in _triangles[index], in space);
            }
        }
    }

    /// <summary>Adds one material-visible triangle intersection.</summary>
    /// <param name="query">The mesh instance and result destination.</param>
    /// <param name="triangle">The triangle to intersect.</param>
    /// <param name="space">The ray coordinates and transform orientation.</param>
    private void IntersectTriangle(in MeshQuery query, in RayTriangle triangle, in RaySpace space)
    {
        var a = _points[triangle.A];
        var b = _points[triangle.B];
        var c = _points[triangle.C];
        var first = space.Local ? a : query.World.Transform(a);
        var second = space.Local ? b : query.World.Transform(b);
        var third = space.Local ? c : query.World.Transform(c);
        if (!RayIntersectionMath.Triangle(space.Origin, space.Direction, first, second, third, out var intersection))
        {
            return;
        }

        var front = space.Reflected ? !intersection.Front : intersection.Front;
        if (front ? query.Model.Material is null : query.Model.BackMaterial is null)
        {
            return;
        }

        var weight1 = 1 - intersection.U - intersection.V;
        var localPoint = new Point3D(
            (a.X * weight1) + (b.X * intersection.U) + (c.X * intersection.V),
            (a.Y * weight1) + (b.Y * intersection.U) + (c.Y * intersection.V),
            (a.Z * weight1) + (b.Z * intersection.U) + (c.Z * intersection.V));
        var rootPoint = query.RootOrigin + (query.RootDirection * intersection.Distance);
        query.Results.Add(new(query.Visual, query.Model, query.Mesh, in triangle, localPoint, rootPoint, in intersection));
    }

    /// <summary>Stores a mesh instance and the query's root-space ray.</summary>
    /// <param name="Mesh">The intersected mesh.</param>
    /// <param name="Visual">The containing visual.</param>
    /// <param name="Model">The intersected model instance.</param>
    /// <param name="World">The mesh-to-query-root transform.</param>
    /// <param name="RootOrigin">The root-space origin.</param>
    /// <param name="RootDirection">The normalized root-space direction.</param>
    /// <param name="Results">The intersection destination.</param>
    private readonly record struct MeshQuery(
        MeshGeometry3D Mesh,
        Visual3D Visual,
        GeometryModel3D Model,
        Matrix3D World,
        Point3D RootOrigin,
        Vector3D RootDirection,
        List<RayMeshGeometry3DHitTestResult> Results);

    /// <summary>Stores ray coordinates and triangle-facing adjustments.</summary>
    /// <param name="Origin">The origin in the intersection coordinate space.</param>
    /// <param name="Direction">The unnormalized direction in that space.</param>
    /// <param name="Local">Whether vertices remain in mesh-local coordinates.</param>
    /// <param name="Reflected">Whether the world transform reverses triangle orientation.</param>
    private readonly record struct RaySpace(Point3D Origin, Vector3D Direction, bool Local, bool Reflected);
}
