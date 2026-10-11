// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Performs synchronous, nearest-first ray queries over authoritative managed scene data.</summary>
internal static class SceneHitTester
{
    /// <summary>The scale from viewport fractions to normalized device coordinates.</summary>
    private const double DeviceCoordinateScale = 2;

    /// <summary>Queries a visual subtree in the root visual's coordinates.</summary>
    /// <param name="root">The query root.</param>
    /// <param name="ray">The root-space ray and distance limit.</param>
    /// <param name="filter">The optional visual traversal callback.</param>
    /// <returns>Intersections ordered by increasing root-space distance.</returns>
    internal static List<RayMeshGeometry3DHitTestResult> Query(Visual3D root, RayHitTestParameters ray, HitTestFilterCallback? filter)
    {
        root.VerifyAccess();
        var results = new List<RayMeshGeometry3DHitTestResult>();
        if (!TryDirection(ray, out var direction))
        {
            return results;
        }

        var context = new QueryContext(ray.Origin, direction, filter, results, new HashSet<Model3D>(ReferenceEqualityComparer.Instance));
        _ = VisitVisual(root, Matrix3D.Identity, false, in context);
        _ = results.RemoveAll(result => result.DistanceToRayOrigin > ray.MaximumDistance);
        Sort(results);
        return results;
    }

    /// <summary>Queries a viewport's children in viewport scene coordinates.</summary>
    /// <param name="viewport">The owning viewport.</param>
    /// <param name="ray">The scene-space ray and distance limit.</param>
    /// <param name="filter">The optional visual traversal callback.</param>
    /// <returns>Intersections ordered by increasing scene-space distance.</returns>
    internal static List<RayMeshGeometry3DHitTestResult> Query(Viewport3DVisual viewport, RayHitTestParameters ray, HitTestFilterCallback? filter)
    {
        viewport.VerifyAccess();
        var results = new List<RayMeshGeometry3DHitTestResult>();
        if (!TryDirection(ray, out var direction))
        {
            return results;
        }

        var context = new QueryContext(ray.Origin, direction, filter, results, new HashSet<Model3D>(ReferenceEqualityComparer.Instance));
        var children = new Visual3D[viewport.Children.Count];
        viewport.Children.CopyTo(children, 0);
        _ = VisitChildren(children, Matrix3D.Identity, in context);
        _ = results.RemoveAll(result => result.DistanceToRayOrigin > ray.MaximumDistance);
        Sort(results);
        return results;
    }

    /// <summary>Delivers ordered results until the callback requests a stop.</summary>
    /// <param name="results">The ordered intersections.</param>
    /// <param name="callback">The result callback.</param>
    internal static void Deliver(List<RayMeshGeometry3DHitTestResult> results, HitTestResultCallback callback)
    {
        foreach (var result in results)
        {
            var behavior = callback(result);
            if (behavior == HitTestResultBehavior.Stop)
            {
                return;
            }

            if (behavior != HitTestResultBehavior.Continue)
            {
                throw new ArgumentOutOfRangeException(nameof(callback), "The result callback returned an undefined behavior.");
            }
        }
    }

    /// <summary>Unprojects a viewport point into a bounded scene-space ray.</summary>
    /// <param name="viewport">The viewport and camera to use.</param>
    /// <param name="point">The point in viewport coordinates.</param>
    /// <param name="ray">The unprojected ray, when available.</param>
    /// <returns>Whether the point and camera define a valid ray.</returns>
    internal static bool TryCreateRay(Viewport3DVisual viewport, Point point, out RayHitTestParameters ray)
    {
        ray = null!;
        var rectangle = viewport.Viewport;
        if (!Viewport3DVisual.HasDrawableArea(rectangle) || !rectangle.Contains(point) || viewport.Camera is not { } camera)
        {
            return false;
        }

        var bounds = GetSceneBounds(viewport);
        if (!SceneCameraPreparation.TryGetMatrices(camera, rectangle.Width / rectangle.Height, bounds, out var view, out var projection))
        {
            return false;
        }

        view.Append(projection);
        if (!view.HasInverse)
        {
            return false;
        }

        view.Invert();
        return TryUnproject(view, rectangle, point, out ray);
    }

    /// <summary>Combines the transformed bounds of the viewport's three-dimensional descendants.</summary>
    /// <param name="viewport">The viewport whose children contribute bounds.</param>
    /// <returns>The scene-space bounds.</returns>
    internal static Rect3D GetSceneBounds(Viewport3DVisual viewport)
    {
        var bounds = Rect3D.Empty;
        foreach (var child in viewport.Children)
        {
            var childBounds = VisualTreeHelper.GetDescendantBounds(child);
            if (child.Transform is { } transform)
            {
                childBounds = transform.TransformBounds(childBounds);
            }

            bounds.Union(childBounds);
        }

        return bounds;
    }

    /// <summary>Validates and normalizes the root-space ray direction.</summary>
    /// <param name="ray">The supplied ray.</param>
    /// <param name="direction">The normalized direction.</param>
    /// <returns>Whether the origin and normalized direction are finite and nonzero.</returns>
    private static bool TryDirection(RayHitTestParameters ray, out Vector3D direction)
    {
        ArgumentNullException.ThrowIfNull(ray);
        direction = ray.Direction;
        if (!SceneMath.IsFinite(ray.Origin) || !SceneMath.IsFinite(direction) || direction.LengthSquared == 0)
        {
            return false;
        }

        direction.Normalize();
        return SceneMath.IsFinite(direction);
    }

    /// <summary>Orders intersections by increasing root-space distance.</summary>
    /// <param name="results">The intersections to order.</param>
    private static void Sort(List<RayMeshGeometry3DHitTestResult> results) => results.Sort(static (a, b) => a.DistanceToRayOrigin.CompareTo(b.DistanceToRayOrigin));

    /// <summary>Visits a visual while applying filter decisions and composing transforms.</summary>
    /// <param name="visual">The visual to visit.</param>
    /// <param name="parent">The parent-to-query-root transform.</param>
    /// <param name="includeTransform">Whether the visual's own transform participates.</param>
    /// <param name="context">The ray, callbacks, results, and current model path.</param>
    /// <returns>Whether traversal should continue.</returns>
    private static bool VisitVisual(Visual3D visual, Matrix3D parent, bool includeTransform, in QueryContext context)
    {
        var children = SnapshotChildren(visual);
        var behavior = context.Filter?.Invoke(visual) ?? HitTestFilterBehavior.Continue;
        if (behavior == HitTestFilterBehavior.Stop)
        {
            return false;
        }

        if (behavior == HitTestFilterBehavior.ContinueSkipSelfAndChildren)
        {
            return true;
        }

        ValidateFilterBehavior(behavior, context.Filter);
        var world = includeTransform && visual.Transform is { } transform ? transform.Value : Matrix3D.Identity;
        world.Append(parent);
        if (behavior != HitTestFilterBehavior.ContinueSkipSelf && visual.Model is { } model)
        {
            VisitModel(model, visual, world, in context);
        }

        return behavior == HitTestFilterBehavior.ContinueSkipChildren || VisitChildren(children, world, in context);
    }

    /// <summary>Captures child identities before a visual filter can mutate the tree.</summary>
    /// <param name="visual">The parent visual.</param>
    /// <returns>The children in their current visual order.</returns>
    private static Visual3D[] SnapshotChildren(Visual3D visual)
    {
        var children = new Visual3D[visual.ChildCount];
        for (var index = 0; index < children.Length; index++)
        {
            children[index] = visual.ChildAt(index);
        }

        return children;
    }

    /// <summary>Rejects callback values that do not name a supported traversal mode.</summary>
    /// <param name="behavior">The callback's returned behavior.</param>
    /// <param name="filter">The callback whose value is being validated.</param>
    private static void ValidateFilterBehavior(HitTestFilterBehavior behavior, HitTestFilterCallback? filter)
    {
        if (behavior is HitTestFilterBehavior.Continue or HitTestFilterBehavior.ContinueSkipSelf or HitTestFilterBehavior.ContinueSkipChildren)
        {
            return;
        }

        throw new ArgumentOutOfRangeException(nameof(filter));
    }

    /// <summary>Visits snapshotted child visuals in their original traversal order.</summary>
    /// <param name="children">The child snapshot.</param>
    /// <param name="world">The parent-to-query-root transform.</param>
    /// <param name="context">The shared query state.</param>
    /// <returns>Whether every child allowed continued traversal.</returns>
    private static bool VisitChildren(Visual3D[] children, Matrix3D world, in QueryContext context)
    {
        foreach (var child in children)
        {
            if (!VisitVisual(child, world, true, in context))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Visits a model instance while detecting cycles on the current path.</summary>
    /// <param name="model">The model to visit.</param>
    /// <param name="visual">The stable visual identity containing the model.</param>
    /// <param name="parent">The parent-to-query-root transform.</param>
    /// <param name="context">The shared query state.</param>
    private static void VisitModel(Model3D model, Visual3D visual, Matrix3D parent, in QueryContext context)
    {
        if (!context.Path.Add(model))
        {
            throw new InvalidOperationException("A cyclic model graph cannot be hit tested.");
        }

        try
        {
            var world = model.Transform?.Value ?? Matrix3D.Identity;
            world.Append(parent);
            if (model is GeometryModel3D { Geometry: MeshGeometry3D mesh } geometry)
            {
                RayMeshAcceleration.Get(mesh).Intersect(mesh, visual, geometry, world, context.Origin, context.Direction, context.Results);
            }
            else if (model is Model3DGroup { Children: { } children })
            {
                foreach (var child in children)
                {
                    VisitModel(child, visual, world, in context);
                }
            }
        }
        finally
        {
            _ = context.Path.Remove(model);
        }
    }

    /// <summary>Transforms clip-space endpoints into a finite origin and nonzero direction.</summary>
    /// <param name="inverse">The inverse combined view and projection transform.</param>
    /// <param name="rectangle">The viewport rectangle.</param>
    /// <param name="point">The point to unproject.</param>
    /// <param name="ray">The unprojected ray, when valid.</param>
    /// <returns>Whether the endpoints define a valid ray.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1007", Justification = "Canonical Rect by readonly reference would copy defensively for each mutable accessor call.")]
    private static bool TryUnproject(Matrix3D inverse, Rect rectangle, Point point, out RayHitTestParameters ray)
    {
        ray = null!;
        var x = ((DeviceCoordinateScale * (point.X - rectangle.X)) / rectangle.Width) - 1;
        var y = 1 - ((DeviceCoordinateScale * (point.Y - rectangle.Y)) / rectangle.Height);
        var near = inverse.Transform(new Point4D(x, y, 0, 1));
        var far = inverse.Transform(new Point4D(x, y, 1, 1));
        if (near.W == 0 || !double.IsFinite(near.W))
        {
            return false;
        }

        var origin = new Point3D(near.X / near.W, near.Y / near.W, near.Z / near.W);
        var direction = far.W == 0 ? new Vector3D(far.X, far.Y, far.Z) : new Point3D(far.X / far.W, far.Y / far.W, far.Z / far.W) - origin;
        if (!SceneMath.IsFinite(origin) || !SceneMath.IsFinite(direction) || direction.LengthSquared == 0)
        {
            return false;
        }

        ray = new(origin, direction) { MaximumDistance = far.W == 0 ? double.PositiveInfinity : direction.Length };
        return true;
    }

    /// <summary>Stores the ray and synchronous visual traversal state.</summary>
    /// <param name="Origin">The query-root origin.</param>
    /// <param name="Direction">The normalized query-root direction.</param>
    /// <param name="Filter">The optional visual filter.</param>
    /// <param name="Results">The intersection destination.</param>
    /// <param name="Path">The reference-identity set for the current model path.</param>
    private readonly record struct QueryContext(
        Point3D Origin,
        Vector3D Direction,
        HitTestFilterCallback? Filter,
        List<RayMeshGeometry3DHitTestResult> Results,
        HashSet<Model3D> Path);
}
