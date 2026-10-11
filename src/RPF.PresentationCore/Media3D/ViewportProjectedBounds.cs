// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Media3D;

/// <summary>Measures projected mesh bounds without preparing render resources or a frame target.</summary>
internal static class ViewportProjectedBounds
{
    /// <summary>Requires enough positions to form a triangle.</summary>
    private const int VerticesPerTriangle = 3;

    /// <summary>Measures the projected mesh bounds in the viewport's local coordinates.</summary>
    /// <param name="viewport">The viewport owning the 3D content.</param>
    /// <returns>The projected geometry bounds.</returns>
    internal static Rect Measure(Viewport3DVisual viewport)
    {
        var rectangle = viewport.Viewport;
        if (!Viewport3DVisual.HasDrawableArea(rectangle) || viewport.Camera is not { } camera)
        {
            return Rect.Empty;
        }

        List<(Rect3D Bounds, Matrix3D World)> meshes = [];
        var sceneBounds = CollectScene(viewport, meshes);

        if (meshes.Count == 0 || !SceneCameraPreparation.TryGetMatrices(camera, rectangle.Width / rectangle.Height, sceneBounds, out var view, out var projection))
        {
            return Rect.Empty;
        }

        var worldToViewport = view * projection * Visual3D.CreateViewportMapping(rectangle);
        var bounds = Rect.Empty;
        foreach (var (meshBounds, world) in meshes)
        {
            bounds.Union(ProjectedBounds.Project(meshBounds, world * worldToViewport));
        }

        return bounds;
    }

    /// <summary>Walks the retained scene without a call-stack depth limit.</summary>
    /// <param name="viewport">The viewport owning the scene.</param>
    /// <param name="meshes">The destination for mesh boxes with their transforms.</param>
    /// <returns>The combined world bounds used by camera preparation.</returns>
    private static Rect3D CollectScene(Viewport3DVisual viewport, List<(Rect3D Bounds, Matrix3D World)> meshes)
    {
        Stack<PendingNode> pending = new();
        HashSet<Model3D> modelPath = [with(comparer: ReferenceEqualityComparer.Instance)];
        var bounds = Rect3D.Empty;
        for (var index = viewport.Children.Count - 1; index >= 0; index--)
        {
            pending.Push(new(viewport.Children[index], Matrix3D.Identity, false));
        }

        while (pending.TryPop(out var entry))
        {
            if (entry.Node is Visual3D visual)
            {
                QueueVisual(visual, entry.Parent, pending);
                continue;
            }

            var model = (Model3D)entry.Node;
            if (entry.Leave)
            {
                _ = modelPath.Remove(model);
                continue;
            }

            if (!modelPath.Add(model))
            {
                continue;
            }

            pending.Push(new(model, default, true));
            CollectModel(model, entry.Parent, pending, meshes, ref bounds);
        }

        return bounds;
    }

    /// <summary>Queues a visual's model and descendants with the accumulated transform.</summary>
    /// <param name="visual">The retained visual.</param>
    /// <param name="parent">The parent-to-world transform.</param>
    /// <param name="pending">The work awaiting traversal.</param>
    private static void QueueVisual(Visual3D visual, Matrix3D parent, Stack<PendingNode> pending)
    {
        var world = (visual.Transform?.Value ?? Matrix3D.Identity) * parent;
        for (var index = visual.ChildCount - 1; index >= 0; index--)
        {
            pending.Push(new(visual.ChildAt(index), world, false));
        }

        if (visual.Model is not { } model)
        {
            return;
        }

        pending.Push(new(model, world, false));
    }

    /// <summary>Collects drawable mesh boxes without constructing native mesh or material data.</summary>
    /// <param name="model">The retained model.</param>
    /// <param name="parent">The parent-to-world transform.</param>
    /// <param name="pending">The work awaiting traversal.</param>
    /// <param name="meshes">The mesh boxes with their transforms.</param>
    /// <param name="sceneBounds">The combined world bounds used by camera preparation.</param>
    private static void CollectModel(Model3D model, Matrix3D parent, Stack<PendingNode> pending, List<(Rect3D Bounds, Matrix3D World)> meshes, ref Rect3D sceneBounds)
    {
        var world = (model.Transform?.Value ?? Matrix3D.Identity) * parent;
        if (!world.IsAffine || !SceneMath.IsFinite(world))
        {
            return;
        }

        if (model is Model3DGroup { Children: { } children })
        {
            for (var index = children.Count - 1; index >= 0; index--)
            {
                pending.Push(new(children[index], world, false));
            }
        }
        else if (model is GeometryModel3D geometry && TryGetMeshBounds(geometry, out var bounds))
        {
            meshes.Add((bounds, world));
            sceneBounds.Union(SceneMath.TransformBounds(bounds, world));
        }
    }

    /// <summary>Reads a mesh box only when the model has enough positions and a material.</summary>
    /// <param name="model">The retained geometry model.</param>
    /// <param name="bounds">The mesh bounds, when present.</param>
    /// <returns>Whether the model has a nonempty mesh box.</returns>
    private static bool TryGetMeshBounds(GeometryModel3D model, out Rect3D bounds)
    {
        bounds = Rect3D.Empty;
        if (model is { Material: null, BackMaterial: null } ||
            model.Geometry is not MeshGeometry3D { Positions.Count: >= VerticesPerTriangle } mesh)
        {
            return false;
        }

        bounds = mesh.Bounds;
        return !bounds.IsEmpty;
    }

    /// <summary>Stores traversal work and model path cleanup markers.</summary>
    /// <param name="Node">The visual or model being visited.</param>
    /// <param name="Parent">The parent-to-world transform.</param>
    /// <param name="Leave">Whether to retire the node from the active model path.</param>
    private readonly record struct PendingNode(DependencyObject Node, Matrix3D Parent, bool Leave);
}
